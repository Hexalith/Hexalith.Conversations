// <copyright file="SmC2BaselineReconstructionValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text;
using System.Text.Json;

using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Validates the SM-C2 baseline's reconstruction provenance against the repository itself.
/// </summary>
/// <remarks>
/// The fixture was absent at the source commit. Re-evaluate the exact project overlay in
/// private storage and verify the source commit, EventStore gitlink and recorded commands.
/// </remarks>
[Collection(ReleaseEvidenceArtifactCollection.Name)]
public sealed class SmC2BaselineReconstructionValidationTest
{
    private const string BaselineJsonFileName = "sm-c2-hot-path-baseline-v1.json";
    private const string BaselineMarkdownFileName = "sm-c2-hot-path-baseline-v1.md";

    /// <summary>The evaluated reconstruction project references and all four recorded hot paths matched the workload manifest.</summary>
    [Fact]
    public void EvaluatedProjectGraphShouldMatchTheRecordedWorkloadManifest()
    {
        using JsonDocument document = LoadEvidence(BaselineJsonFileName);
        JsonElement reconstruction = document.RootElement.GetProperty("reconstruction");
        JsonElement workloadManifest = document.RootElement.GetProperty("workloadManifest");
        string projectPath = reconstruction.GetProperty("projectOverlay").GetProperty("path").GetString()!;
        byte[] recordedProject = ReadEvidenceBoundGitBlob(BaselineJsonFileName, projectPath);
        ComputeSha256(recordedProject).ShouldBe(reconstruction.GetProperty("projectOverlay").GetProperty("sha256").GetString());
        DirectoryInfo scratch = ReleaseEvidenceArtifactCollection.CreateScratchDirectory();
        string materializedRoot = scratch.FullName;
        try
        {
            var target = RepositoryLocator.ResolveContainedPath(materializedRoot, projectPath);
            target.IsSuccess.ShouldBeTrue(target.Message);
            string materializedProject = target.Value!;
            Directory.CreateDirectory(Path.GetDirectoryName(materializedProject)!);
            File.WriteAllBytes(materializedProject, recordedProject);
            // Keep the repository SDK policy, without importing build files from the temp directory's ancestors.
            File.WriteAllBytes(Path.Combine(materializedRoot, "global.json"),
                RepositoryLocator.ReadAllBytes(Path.Combine(FindRepositoryRoot(), "global.json")));
            string output = EvaluateProject(materializedRoot,
                "msbuild", "-nr:false", "-noAutoResponse",
                materializedProject,
                "-p:ImportDirectoryBuildProps=false",
                "-p:ImportDirectoryBuildTargets=false",
                "-p:ImportDirectoryPackagesProps=false",
                "-p:Configuration=Release",
                "-p:UseHexalithProjectReferences=true",
                $"-p:HexalithEventStoreRoot={Path.Combine(materializedRoot, "references", "Hexalith.EventStore")}",
                "-getItem:ProjectReference");
            using JsonDocument graph = ParseMsBuildJsonEnvelope(output);
            string[] evaluatedReferences =
            [
                .. graph.RootElement.GetProperty("Items")
                    .GetProperty("ProjectReference")
                    .EnumerateArray()
                    .Select(reference => reference.GetProperty("FullPath").GetString()!)
                    .Select(path => Path.GetRelativePath(materializedRoot, path).Replace('\\', '/'))
                    .Order(StringComparer.Ordinal),
            ];
            string[] recordedReferences =
            [
                .. workloadManifest.GetProperty("directProjectReferences")
                    .EnumerateArray()
                    .Select(reference => reference.GetString()!)
                    .Order(StringComparer.Ordinal),
            ];
            recordedReferences.ShouldBe(evaluatedReferences);
        }
        finally
        {
            scratch.Delete(recursive: true);
        }

        JsonElement commands = workloadManifest.GetProperty("commandPaths");
        commands.GetProperty("HP-LIST").GetString()
            .ShouldBe("ConversationQueryHandler.ListAsync -> ConversationProjectionReadStore.ListAsync");
        commands.GetProperty("HP-OPEN").GetString()
            .ShouldBe("ConversationQueryHandler.GetAsync -> ConversationProjectionReadStore.GetAsync -> hydration");
        commands.GetProperty("HP-CREATE").GetString()
            .ShouldBe("ConversationTenantAccessGuard -> CreateConversationBoundary.Dispatch -> ConversationAggregate.Handle");
        commands.GetProperty("HP-APPEND").GetString()
            .ShouldBe("ConversationTenantAccessGuard -> IdempotentConversationCommandExecutor (success/replay/conflict)");
    }

    /// <summary>Git proved the source commit, absent fixture, present project and pinned EventStore revision.</summary>
    [Fact]
    public void GitShouldConfirmTheFixtureIsAbsentAndTheBaselineSubmoduleIsPinned()
    {
        using JsonDocument document = LoadEvidence(BaselineJsonFileName);
        string sourceCommit = document.RootElement.GetProperty("sourceCommit").GetString()!;
        JsonElement reconstruction = document.RootElement.GetProperty("reconstruction");
        string fixtureRelativePath = reconstruction.GetProperty("fixtureOverlay").GetProperty("path").GetString()!;
        string projectRelativePath = reconstruction.GetProperty("projectOverlay").GetProperty("path").GetString()!;
        string baselineEventStoreCommit = reconstruction.GetProperty("baselineEventStoreCommit").GetString()!;

        AssertSourceTree(sourceCommit, fixtureRelativePath, projectRelativePath, baselineEventStoreCommit);
    }

    private static void AssertSourceTree(string sourceCommit, string fixtureRelativePath, string projectRelativePath, string baselineEventStoreCommit)
    {
        string repository = FindRepositoryRoot();
        GitFacts git = new();
        var revision = git.ResolveRevisionAsync(repository, sourceCommit, TestContext.Current.CancellationToken).GetAwaiter().GetResult();
        revision.IsSuccess.ShouldBeTrue(revision.Message);
        revision.Value.ShouldBe(sourceCommit);
        fixtureRelativePath.ShouldBe("tests/Hexalith.Conversations.IntegrationTests/Performance/SmC2HotPathBenchmark.cs");
        projectRelativePath.ShouldBe("tests/Hexalith.Conversations.IntegrationTests/Hexalith.Conversations.IntegrationTests.csproj");

        // Match literal tree paths so a malformed pathspec cannot establish fixture absence.
        var tree = git.ReadTreeAsync(repository, sourceCommit, TestContext.Current.CancellationToken).GetAwaiter().GetResult();
        tree.IsSuccess.ShouldBeTrue(tree.Message);
        IReadOnlyList<GitTreeEntry> entries = tree.Value!;
        entries.Any(entry => entry.Path == fixtureRelativePath || entry.Path.StartsWith(fixtureRelativePath + "/", StringComparison.Ordinal))
            .ShouldBeFalse("The original fixture must be absent in the resolved source tree.");
        GitTreeEntry project = entries.Single(entry => entry.Path == projectRelativePath);
        project.Type.ShouldBe("blob");
        project.Mode.ShouldBeOneOf("100644", "100755");
        GitTreeEntry eventStore = entries.Single(entry => entry.Path == "references/Hexalith.EventStore");
        eventStore.Mode.ShouldBe("160000");
        eventStore.Type.ShouldBe("commit");
        eventStore.ObjectId.ShouldBe(baselineEventStoreCommit);
    }

    /// <summary>The baseline note documented the missing fixture, reconstruction provenance and byte identity.</summary>
    [Fact]
    public void MarkdownShouldPresentTheReconstructionProvenance()
    {
        string markdown = RepositoryLocator.ReadAllText(
            Path.Combine(ReleaseEvidenceDirectory(), BaselineMarkdownFileName));

        markdown.ShouldContain("## Reconstruction provenance", Case.Sensitive);
        markdown.ShouldContain("does **not** exist at source commit", Case.Sensitive);
        markdown.ShouldContain("byte-identical to the post run", Case.Sensitive);
        markdown.ShouldContain("baseline gitlink", Case.Sensitive);
        markdown.ShouldContain("Residual limitation", Case.Insensitive);
    }

    private static byte[] ReadEvidenceBoundGitBlob(string evidenceFileName, string repositoryPath)
    {
        string evidencePath = $"docs/release-evidence/{evidenceFileName}";
        var history = GitFacts.CaptureText(FindRepositoryRoot(), ["log", "-1", "--format=%H", "HEAD", "--", ":(literal)" + evidencePath]);
        history.ExitCode.ShouldBe(0, history.Error);
        string evidenceRevision = history.Output.Trim();
        evidenceRevision.ShouldNotBeNullOrWhiteSpace(
            $"{evidencePath} has no committed provenance, so its historical overlay cannot be resolved");

        byte[] committedEvidence = ReviewEvidence.Blob(evidencePath, evidenceRevision);
        ComputeSha256(committedEvidence).ShouldBe(
            ComputeSha256(Path.Combine(FindRepositoryRoot(), evidencePath)),
            $"{evidencePath} differs from its evidence-bearing revision {evidenceRevision}");
        return ReviewEvidence.Blob(repositoryPath, evidenceRevision);
    }

    private static string EvaluateProject(string directory, params string[] arguments)
    {
        // The historical overlay must be evaluated without the current checkout's mapping imports.
        GitFacts runner = new("dotnet", includeGitPreamble: false)
        {
            ExcludedEnvironmentVariables =
            [
                "CustomBeforeDirectoryBuildProps", "CustomAfterDirectoryBuildProps",
                "CustomBeforeMicrosoftCommonProps", "CustomAfterMicrosoftCommonProps",
                "CustomBeforeMicrosoftCommonTargets", "CustomAfterMicrosoftCommonTargets", "BeforeMicrosoftNETSdkTargets",
                "CustomBeforeDirectoryBuildTargets", "CustomAfterDirectoryBuildTargets", "AfterMicrosoftNETSdkTargets",
                "DirectoryBuildPropsPath", "DirectoryBuildTargetsPath", "DirectoryPackagesPropsPath",
                "HEXALITH_SOURCE_MAPPING_HASH", "Configuration",
            ],
        };
        var result = runner.RunOrchestrationAsync(directory, arguments, TestContext.Current.CancellationToken,
            TimeSpan.FromSeconds(120)).GetAwaiter().GetResult();
        result.IsSuccess.ShouldBeTrue($"{result.Code}: {result.Message}");
        result.Value!.ExitCode.ShouldBe(0, Encoding.UTF8.GetString(result.Value.Stderr));
        return Encoding.UTF8.GetString(result.Value.Stdout);
    }

    private static JsonDocument ParseMsBuildJsonEnvelope(string output)
    {
        ReadOnlySpan<byte> remaining = Encoding.UTF8.GetBytes(output);
        int start;
        while ((start = remaining.IndexOf((byte)'{')) >= 0)
        {
            remaining = remaining[start..];
            Utf8JsonReader reader = new(remaining);
            try
            {
                JsonDocument candidate = JsonDocument.ParseValue(ref reader);
                if (candidate.RootElement.TryGetProperty("Items", out JsonElement items)
                    && items.ValueKind == JsonValueKind.Object
                    && items.TryGetProperty("ProjectReference", out JsonElement references)
                    && references.ValueKind == JsonValueKind.Array)
                {
                    return candidate;
                }

                candidate.Dispose();
                remaining = remaining[(int)reader.BytesConsumed..];
            }
            catch (JsonException)
            {
                // A notice may contain an unmatched brace before the graph.
                remaining = remaining[1..];
            }
        }

        throw new InvalidOperationException("MSBuild returned no Items.ProjectReference array.");
    }

    private static string ComputeSha256(string path)
        => EvidenceManifest.HashFile(path);

    private static string ComputeSha256(byte[] bytes)
        => EvidenceManifest.HashBytes(bytes);

    private static JsonDocument LoadEvidence(string fileName)
        => JsonDocument.Parse(RepositoryLocator.ReadAllText(Path.Combine(ReleaseEvidenceDirectory(), fileName)));

    private static string ReleaseEvidenceDirectory()
        => Path.Combine(FindRepositoryRoot(), "docs", "release-evidence");

    private static string FindRepositoryRoot()
        => RepositoryLocator.FindRepositoryRoot();
}
