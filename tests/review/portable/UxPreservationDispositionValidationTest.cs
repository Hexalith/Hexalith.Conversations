// <copyright file="UxPreservationDispositionValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Conversations.TestSupport;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Validates the Story 8.1 preservation disposition against its canonical sources.
/// </summary>
public sealed class UxPreservationDispositionValidationTest
{
    /// <summary>
    /// Proves exact source derivation, rendering, inventory order, and non-activation read-only.
    /// </summary>
    [Fact]
    public async Task PreservedBundleShouldPassZeroGapVerification()
    {
        string[] paths = [SchemaPath, DispositionPath, MarkdownPath];
        var before = paths.ToDictionary(path => path, ReadBytes, StringComparer.Ordinal);
        DirectoryInfo temp = ReleaseEvidenceArtifactCollection.CreateScratchDirectory();
        try
        {
            // Stage the live predecessor pair and outputs alongside the archived verifier inputs.
            var clone = GitFacts.CaptureText(FindRoot(), ["clone", "--shared", "--no-checkout", "--no-recurse-submodules", ".", temp.FullName]);
            clone.ExitCode.ShouldBe(0, clone.Error);
            const string verifier = "_bmad/scripts/generate_ux_preservation_disposition.py";
            const string contract = "_bmad-output/planning-artifacts/v9/story-contracts/8.1.json";
            string[] inputs =
            [
                verifier, contract, SpecificationPath, MapPath, "_bmad/scripts/generate_story_record.py",
                "_bmad-output/planning-artifacts/v9-authority-bundle-v1.json",
                "docs/release-evidence/story-7.4-final-record-v2.json", "docs/release-evidence/story-7.4-final-record-v2.md",
                .. paths,
            ];
            foreach (string input in inputs)
            {
                string file = Path.Combine(temp.FullName, input);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllBytes(file, before.TryGetValue(input, out byte[]? bytes) ? bytes : ReadBytes(input));
            }

            GitFacts uv = new("uv", includeGitPreamble: false);
            var run = await uv.RunOrchestrationAsync(temp.FullName, ["run", "--frozen", "--project", FindRoot(), "python",
                verifier, "--repository", ".", "--contract", contract, "--output-schema", SchemaPath,
                "--output-json", DispositionPath, "--output-markdown", MarkdownPath, "--verify"],
                TestContext.Current.CancellationToken, TimeSpan.FromMinutes(2));
            run.IsSuccess.ShouldBeTrue($"{run.Code}: {run.Message}");
            run.Value!.ExitCode.ShouldBe(0, Encoding.UTF8.GetString(run.Value.Stderr));
            string output = Encoding.UTF8.GetString(run.Value.Stdout);
            output.ShouldContain("PASS:");
            output.ShouldContain("52 decisions, 28 acceptance criteria");
            foreach ((string path, byte[] bytes) in before)
            {
                RepositoryLocator.ReadAllBytes(Path.Combine(temp.FullName, path), temp.FullName).ShouldBe(bytes);
                ReadBytes(path).ShouldBe(bytes);
            }
        }
        finally
        {
            if (OperatingSystem.IsWindows())
            {
                foreach (FileInfo file in temp.EnumerateFiles("*", SearchOption.AllDirectories))
                {
                    if (file.IsReadOnly)
                    {
                        file.IsReadOnly = false;
                    }
                }
            }

            temp.Delete(true);
        }
    }

    private const string DispositionPath = "docs/release-evidence/ux-preservation-disposition-v1.json";
    private const string MarkdownPath = "docs/release-evidence/ux-preservation-disposition-v1.md";
    private const string SchemaPath = "docs/release-evidence/ux-preservation-disposition-v1.schema.json";
    private const string SpecificationPath = "_bmad-output/planning-artifacts/ux-design-specification.md";
    private const string MapPath = "_bmad-output/planning-artifacts/ux-requirement-map.md";
    private const string SpecPath = "_bmad-output/implementation-artifacts/spec-8-1-generate-the-versioned-ux-disposition-contract.md";
    private const string RecordPath = "docs/release-evidence/story-8.1-final-record-v2.json";
    private const string RecordMarkdownPath = "docs/release-evidence/story-8.1-final-record-v2.md";
    private const string Status = "preserved-not-activated";
    private static readonly HashSet<string> AllowedCandidatePaths = new(StringComparer.Ordinal)
    {
        SpecPath,
        "_bmad-output/implementation-artifacts/epic-8-context.md",
        "_bmad-output/implementation-artifacts/sprint-status.yaml",
        "_bmad/schemas/story-final-record-v2.schema.json",
        "_bmad/scripts/generate_story_record.py",
        "_bmad/scripts/generate_ux_preservation_disposition.py",
        "_bmad/scripts/tests/test_generate_story_record.py",
        "_bmad/scripts/tests/test_generate_ux_preservation_disposition.py",
        "docs/runbooks/story-final-record-generation.md",
        "tests/Hexalith.Conversations.Conformance.Tests/PlanningAuthorityV8ValidationTest.cs",
        "tests/Hexalith.Conversations.Conformance.Tests/UxPreservationDispositionValidationTest.cs",
        SchemaPath,
        DispositionPath,
        MarkdownPath,
        "docs/release-evidence/story-8.1-final-record-v2.json",
        "docs/release-evidence/story-8.1-final-record-v2.md",
    };

    /// <summary>
    /// Proves the two source paths, versions, and exact current byte digests.
    /// </summary>
    [Fact]
    public void SourcesShouldBindCanonicalPathsVersionsAndHashes()
    {
        using JsonDocument disposition = LoadJson(DispositionPath);
        JsonElement root = disposition.RootElement;
        root.GetProperty("schemaVersion").GetString().ShouldBe("hexalith.conversations.ux-preservation-disposition.v1");
        JsonElement.ArrayEnumerator sources = root.GetProperty("sources").EnumerateArray();
        JsonElement[] rows = sources.ToArray();
        rows.Length.ShouldBe(2);
        string[] paths = [SpecificationPath, MapPath];
        string[] versionKeys = ["preservationAuthorityVersion", "authorityVersion"];
        for (int index = 0; index < paths.Length; index++)
        {
            string source = Read(paths[index]);
            rows[index].GetProperty("path").GetString().ShouldBe(paths[index]);
            rows[index].GetProperty("sha256").GetString().ShouldBe(Sha256(ReadBytes(paths[index])));
            string version = Regex.Match(source, $@"^{versionKeys[index]}:\s*(\S+)$", RegexOptions.Multiline).Groups[1].Value;
            version.ShouldNotBeNullOrWhiteSpace();
            rows[index].GetProperty("version").GetString().ShouldBe(version);
        }

        using JsonDocument schema = LoadJson(SchemaPath);
        schema.RootElement.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        schema.RootElement.GetProperty("properties").GetProperty("decisions").GetProperty("items")
            .GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        schema.RootElement.GetProperty("properties").GetProperty("acceptanceCriteria").GetProperty("items")
            .GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        root.GetProperty("renderedMarkdownSha256").GetString().ShouldBe(Sha256(ReadBytes(MarkdownPath)));
    }

    /// <summary>
    /// Proves all 52 decisions have one row each, in canonical source order.
    /// </summary>
    [Fact]
    public void DecisionsShouldProjectTheFrozenInventory()
    {
        using JsonDocument disposition = LoadJson(DispositionPath);
        JsonElement[] rows = disposition.RootElement.GetProperty("decisions").EnumerateArray().ToArray();
        string[] expected = Enumerable.Range(1, 52).Select(number => $"UX-DR{number}").ToArray();
        Match[] source = Regex.Matches(Read(MapPath), @"^\| (UX-DR\d+) \| ([^|]+) \| ([^|]+) \| ([^|]+) \| ([^|]+) \|$", RegexOptions.Multiline)
            .Cast<Match>().ToArray();
        source.Select(match => match.Groups[1].Value).ShouldBe(expected);
        rows.Select(row => row.GetProperty("id").GetString()).ShouldBe(expected);
        for (int index = 0; index < rows.Length; index++)
        {
            AssertRow(rows[index], MapPath);
            rows[index].GetProperty("rationale").GetString().ShouldBe(source[index].Groups[3].Value.Trim());
            rows[index].GetProperty("evidenceOrControl").GetString().ShouldBe($"{MapPath}#ux-decision-inventory");
            AssertMapping(rows[index], source[index].Groups[5].Value.Trim());
        }
    }

    /// <summary>
    /// Proves all 28 acceptance criteria have one row each, in both sources' order.
    /// </summary>
    [Fact]
    public void AcceptanceCriteriaShouldProjectTheFrozenInventory()
    {
        using JsonDocument disposition = LoadJson(DispositionPath);
        JsonElement[] rows = disposition.RootElement.GetProperty("acceptanceCriteria").EnumerateArray().ToArray();
        string[] expected =
        [
            .. Enumerable.Range(1, 8).Select(number => $"AC-SAFE-{number:000}"),
            .. Enumerable.Range(1, 15).Select(number => $"AC-RESP-{number:000}"),
            "AC-A11Y-001", "AC-A11Y-002", "AC-LEAK-001", "AC-MOB-001", "AC-PERF-001",
        ];
        string[] map = Regex.Matches(Read(MapPath), @"^\| (AC-(?:SAFE|RESP|A11Y|LEAK|MOB|PERF)-\d{3}) \|", RegexOptions.Multiline)
            .Select(match => match.Groups[1].Value).ToArray();
        string[] source = Regex.Matches(Read(SpecificationPath), @"^- \*\*(AC-(?:SAFE|RESP|A11Y|LEAK|MOB|PERF)-\d{3}):\*\*", RegexOptions.Multiline)
            .Select(match => match.Groups[1].Value).ToArray();
        map.ShouldBe(expected);
        source.ShouldBe(expected);
        rows.Select(row => row.GetProperty("id").GetString()).ShouldBe(expected);
        Match[] requirements = Regex.Matches(Read(SpecificationPath), @"^- \*\*(AC-(?:SAFE|RESP|A11Y|LEAK|MOB|PERF)-\d{3}):\*\* (.+)$", RegexOptions.Multiline)
            .Cast<Match>().ToArray();
        Match[] mapRows = Regex.Matches(Read(MapPath), @"^\| (AC-(?:SAFE|RESP|A11Y|LEAK|MOB|PERF)-\d{3}) \| ([^|]+) \| ([^|]+) \| ([^|]+) \|$", RegexOptions.Multiline)
            .Cast<Match>().ToArray();
        mapRows.Select(match => match.Groups[1].Value).ShouldBe(expected);
        for (int index = 0; index < rows.Length; index++)
        {
            AssertRow(rows[index], SpecificationPath);
            rows[index].GetProperty("rationale").GetString().ShouldBe(requirements[index].Groups[2].Value);
            string heading = mapRows[index].Groups[2].Value.Trim().ToLowerInvariant().Replace(' ', '-');
            rows[index].GetProperty("evidenceOrControl").GetString().ShouldBe($"{SpecificationPath}#{heading}");
            AssertMapping(rows[index], mapRows[index].Groups[4].Value.Trim());
        }
    }

    /// <summary>
    /// Proves every disposition and historical reference remains non-activating.
    /// </summary>
    [Fact]
    public void DispositionsShouldRemainPreservedAndHistorical()
    {
        using JsonDocument disposition = LoadJson(DispositionPath);
        JsonElement root = disposition.RootElement;
        root.GetProperty("status").GetString().ShouldBe(Status);
        string banner = root.GetProperty("preservationBanner").GetString()!;
        banner.ShouldContain("not activated");
        banner.ShouldContain("non-current");
        Read(MarkdownPath).ShouldContain(banner);
        root.GetProperty("historicalProvenance").GetProperty("classification").GetString().ShouldBe("non-current");
        root.GetProperty("historicalProvenance").GetProperty("currentImplementationOwner").GetBoolean().ShouldBeFalse();
        foreach (JsonElement row in root.GetProperty("decisions").EnumerateArray().Concat(root.GetProperty("acceptanceCriteria").EnumerateArray()))
        {
            row.GetProperty("status").GetString().ShouldBe(Status);
            row.GetProperty("owner").GetString().ShouldBe("Stories 8.1-8.2 preservation contract");
            foreach (JsonElement mapping in row.GetProperty("historicalMappings").EnumerateArray())
            {
                mapping.GetProperty("classification").GetString().ShouldBe("historical-provenance");
                mapping.GetProperty("current").GetBoolean().ShouldBeFalse();
            }
        }
    }

    /// <summary>
    /// Proves the Story 8.1 candidate changes no production UI or runtime path.
    /// </summary>
    [Fact]
    public async Task CandidateShouldContainNoProductionUiChange()
    {
        string spec = Read(SpecPath);
        string baseline = Regex.Match(spec, @"^baseline_commit:\s*'?([0-9a-f]{40})'?\s*$", RegexOptions.Multiline).Groups[1].Value;
        baseline.Length.ShouldBe(40);
        byte[] json = ReadBytes(RecordPath);
        byte[] markdown = ReadBytes(RecordMarkdownPath);
        var head = await new GitFacts().ResolveRevisionAsync(FindRoot(), "HEAD", TestContext.Current.CancellationToken);
        head.IsSuccess.ShouldBeTrue(head.Message);
        ReviewEvidence.Blob(RecordPath, head.Value!).ShouldBe(json);
        ReviewEvidence.Blob(RecordMarkdownPath, head.Value!).ShouldBe(markdown);
        using JsonDocument record = JsonDocument.Parse(json);
        JsonElement root = record.RootElement;
        root.GetProperty("storyId").GetString().ShouldBe("8.1");
        JsonElement summary = root.GetProperty("summary");
        summary.GetProperty("required").GetInt32().ShouldBe(7);
        summary.GetProperty("passed").GetInt32().ShouldBe(7);
        foreach (string name in new[] { "failed", "blocked", "skipped", "notRun" })
        {
            summary.GetProperty(name).GetInt32().ShouldBe(0);
        }

        JsonElement[] scenarios = root.GetProperty("scenarios").EnumerateArray().ToArray();
        string[] requiredIds = ["AC-8.1-01", "AC-8.1-02", "AC-8.1-03", "AC-8.1-04", "AC-8.1-05", "AC-8.1-06", "AC-8.1-07"];
        scenarios.Select(row => row.GetProperty("scenarioId").GetString()!).Order(StringComparer.Ordinal)
            .ShouldBe(requiredIds);
        scenarios.All(row => row.GetProperty("result").GetString() == "PASS" && row.GetProperty("exitCode").GetInt32() == 0)
            .ShouldBeTrue("The recorded Story 8.1 scenarios must all pass.");
        string markdownSha256 = Sha256(markdown);
        root.GetProperty("renderedMarkdownSha256").GetString().ShouldBe(markdownSha256);
        root.GetProperty("outputs").GetProperty("markdown").GetProperty("sha256").GetString().ShouldBe(markdownSha256);
        string candidate = root.GetProperty("candidate").GetProperty("commit").GetString()!;
        Regex.IsMatch(candidate, @"\A[0-9a-f]{40}\z").ShouldBeTrue();
        candidate.ShouldNotBe(baseline);
        Git("merge-base", "--is-ancestor", candidate, head.Value!);
        Git("merge-base", "--is-ancestor", baseline, candidate);

        string[] committed = Git("diff", "--no-renames", "--name-only", "-z", baseline, candidate, "--")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);
        committed.ShouldNotBeEmpty();
        foreach (string path in committed)
        {
            AllowedCandidatePaths.Contains(path).ShouldBeTrue($"UX_PRODUCTION_CHANGE_FORBIDDEN: {path}");
        }
    }

    private static void AssertRow(JsonElement row, string sourcePath)
    {
        foreach (string field in new[] { "id", "status", "owner", "rationale", "sourcePath", "sourceSha256", "evidenceOrControl", "historicalMappings", "compatibility", "disclosureSafety" })
        {
            row.TryGetProperty(field, out _).ShouldBeTrue($"Missing required row field {field}.");
        }

        row.GetProperty("sourcePath").GetString().ShouldBe(sourcePath);
        row.GetProperty("sourceSha256").GetString().ShouldBe(Sha256(ReadBytes(sourcePath)));
        row.GetProperty("rationale").GetString().ShouldNotBeNullOrWhiteSpace();
        row.GetProperty("owner").GetString().ShouldNotBeNullOrWhiteSpace();
        row.GetProperty("compatibility").GetString().ShouldBe(sourcePath == MapPath
            ? "Preserved obligation; future activation requires separate authorization."
            : "Preserved acceptance obligation; no feature-delivery claim.");
        row.GetProperty("disclosureSafety").GetString().ShouldBe("No product disclosure or UI implementation is authorized.");
    }

    private static void AssertMapping(JsonElement row, string expected)
    {
        JsonElement[] mappings = row.GetProperty("historicalMappings").EnumerateArray().ToArray();
        mappings.Length.ShouldBe(1);
        mappings[0].GetProperty("reference").GetString().ShouldBe(expected);
        mappings[0].GetProperty("classification").GetString().ShouldBe("historical-provenance");
        mappings[0].GetProperty("current").GetBoolean().ShouldBeFalse();
    }

    private static JsonDocument LoadJson(string relativePath) => JsonDocument.Parse(ReadBytes(relativePath));

    private static string Read(string relativePath) => Encoding.UTF8.GetString(ReadBytes(relativePath));

    private static byte[] ReadBytes(string relativePath)
    {
        string root = FindRoot();
        if (relativePath is SpecificationPath or MapPath or SpecPath
            or "_bmad/scripts/generate_ux_preservation_disposition.py"
            or "_bmad/scripts/generate_story_record.py"
            or "_bmad-output/planning-artifacts/v9/story-contracts/8.1.json"
            or "_bmad-output/planning-artifacts/v9-authority-bundle-v1.json")
        {
            ReviewEvidence.AssertPathAbsent(root, relativePath);
            return ReviewEvidence.Blob(relativePath);
        }

        return RepositoryLocator.ReadAllBytes(Path.Combine(root, relativePath), root);
    }

    private static string Sha256(byte[] content) => EvidenceManifest.HashBytes(content);

    private static string FindRoot() => RepositoryLocator.FindRepositoryRoot();

    private static string Git(params string[] arguments)
    {
        var result = GitFacts.CaptureText(FindRoot(), arguments);
        result.ExitCode.ShouldBe(0, result.Error);
        return result.Output;
    }
}
