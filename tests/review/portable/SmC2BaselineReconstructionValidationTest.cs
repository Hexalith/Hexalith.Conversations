// <copyright file="SmC2BaselineReconstructionValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Diagnostics;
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

    /// <summary>The evaluated reconstruction project references and recorded create/append paths matched the workload manifest.</summary>
    [Fact]
    public void EvaluatedProjectGraphShouldMatchTheRecordedWorkloadManifest()
    {
        using JsonDocument document = LoadEvidence(BaselineJsonFileName);
        JsonElement reconstruction = document.RootElement.GetProperty("reconstruction");
        JsonElement workloadManifest = document.RootElement.GetProperty("workloadManifest");
        string projectPath = reconstruction.GetProperty("projectOverlay").GetProperty("path").GetString()!;
        byte[] recordedProject = ReadEvidenceBoundGitBlob(BaselineJsonFileName, projectPath);
        ComputeSha256(recordedProject).ShouldBe(reconstruction.GetProperty("projectOverlay").GetProperty("sha256").GetString());
        string materializedRoot = Path.Combine(
            Path.GetTempPath(),
            $"hexalith-conversations-sm-c2-{Guid.NewGuid():N}");
        string materializedProject = Path.Combine(materializedRoot, projectPath);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(materializedProject)!);
            File.WriteAllBytes(materializedProject, recordedProject);
            string output = RunProcess(
                "dotnet",
                "msbuild",
                materializedProject,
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
            if (Directory.Exists(materializedRoot))
            {
                Directory.Delete(materializedRoot, recursive: true);
            }
        }

        workloadManifest.GetProperty("commandPaths").GetProperty("HP-CREATE").GetString()
            .ShouldBe("ConversationTenantAccessGuard -> CreateConversationBoundary.Dispatch -> ConversationAggregate.Handle");
        workloadManifest.GetProperty("commandPaths").GetProperty("HP-APPEND").GetString()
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

        RunGit("rev-parse", "--verify", $"{sourceCommit}^{{commit}}").ShouldBe(sourceCommit);

        int executedChecks = 0;

        // The fixture must be absent at the source commit: that absence is the whole reason a reconstruction
        // was permitted. If it were present, the artifact should have recorded a direct run instead.
        RunGit("ls-tree", "--full-tree", sourceCommit, "--", fixtureRelativePath).ShouldBeEmpty(
            "The original fixture must be absent in a successfully resolved source tree.");
        executedChecks++;

        TryRunGit(out _, "cat-file", "-e", $"{sourceCommit}:{projectRelativePath}").ShouldBeTrue(
            "the project overlay claims to replace a file that was not present at the source commit");
        executedChecks++;

        TryRunGit(out string eventStoreCommit, "rev-parse", $"{sourceCommit}:references/Hexalith.EventStore")
            .ShouldBeTrue("the baseline EventStore gitlink could not be resolved");
        eventStoreCommit.Trim().ShouldBe(baselineEventStoreCommit);
        executedChecks++;

        executedChecks.ShouldBe(3, "every git-backed reconstruction check must have executed");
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

    private static bool TryRunGit(out string standardOutput, params string[] arguments)
    {
        GitFact<GitCommandResult> fact = new GitFacts().RunAsync(FindRepositoryRoot(), arguments).GetAwaiter().GetResult();
        standardOutput = fact.IsSuccess ? System.Text.Encoding.UTF8.GetString(fact.Value!.Stdout) : string.Empty;
        return fact.IsSuccess && fact.Value!.ExitCode == 0;
    }

    private static string RunGit(params string[] arguments)
    {
        if (!TryRunGit(out string output, arguments))
        {
            throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed; reconstruction evidence cannot be skipped.");
        }

        return output.Trim();
    }

    private static byte[] ReadEvidenceBoundGitBlob(string evidenceFileName, string repositoryPath)
    {
        string evidencePath = $"docs/release-evidence/{evidenceFileName}";
        string evidenceRevision = RunGit("log", "-1", "--format=%H", "HEAD", "--", evidencePath);
        evidenceRevision.ShouldNotBeNullOrWhiteSpace(
            $"{evidencePath} has no committed provenance, so its historical overlay cannot be resolved");

        byte[] committedEvidence = RunGitBytes("show", $"{evidenceRevision}:{evidencePath}");
        ComputeSha256(committedEvidence).ShouldBe(
            ComputeSha256(Path.Combine(FindRepositoryRoot(), evidencePath)),
            $"{evidencePath} differs from its evidence-bearing revision {evidenceRevision}");
        return ReviewEvidence.Blob(repositoryPath, evidenceRevision);
    }

    private static byte[] RunGitBytes(params string[] arguments)
    {
        GitCommandResult process = GitFacts.Capture(FindRepositoryRoot(), arguments);
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed; reconstruction evidence cannot be skipped.");
        return process.Stdout;
    }

    private static string RunProcess(string executable, params string[] arguments)
    {
        ProcessStartInfo startInfo = new(executable)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = FindRepositoryRoot(),
        };
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"{executable} could not be started.");
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(milliseconds: 120_000))
        {
            process.Kill(entireProcessTree: true);
            throw new InvalidOperationException($"{executable} did not complete within 120 seconds.");
        }

        // The WaitForExit budget bounds the PARENT only. Persistent MSBuild worker nodes inherit these pipes
        // and keep them open after the parent exits, so an unbounded drain left the helper's total runtime
        // unbounded despite the 120-second wait (pass-10 review). Bound the drain too.
        if (!Task.WhenAll(outputTask, errorTask).Wait(millisecondsTimeout: 30_000))
        {
            throw new InvalidOperationException(
                $"{executable} exited but its output pipes did not close within 30 seconds; a persistent worker "
                + "node is still holding them open.");
        }

        string output = outputTask.GetAwaiter().GetResult();
        string error = errorTask.GetAwaiter().GetResult();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"{executable} {string.Join(' ', arguments)} failed with exit code {process.ExitCode}.{Environment.NewLine}{error}");
        }

        return output;
    }

    /// <summary>
    /// Extracts the MSBuild JSON envelope from output that may carry noise on either side. Taking the first
    /// <c>{</c> and parsing to end-of-stream failed whenever a preceding SDK or NuGet notice contained a
    /// brace, and whenever any line followed the envelope, replacing the intended project-graph diagnosis
    /// with an opaque parse error (pass-10 review).
    /// </summary>
    /// <param name="output">The raw process standard output.</param>
    /// <returns>The parsed JSON envelope.</returns>
    private static JsonDocument ParseMsBuildJsonEnvelope(string output)
    {
        int lastBrace = output.LastIndexOf('}');

        for (int start = output.IndexOf('{'); start >= 0 && start < lastBrace; start = output.IndexOf('{', start + 1))
        {
            try
            {
                return JsonDocument.Parse(output[start..(lastBrace + 1)]);
            }
            catch (JsonException)
            {
                // A brace inside a preceding notice is not the envelope; try the next candidate.
            }
        }

        throw new InvalidOperationException(
            $"MSBuild -getItem printed no parseable JSON envelope; the evaluated project graph cannot be "
            + $"verified.{Environment.NewLine}{output}");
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
