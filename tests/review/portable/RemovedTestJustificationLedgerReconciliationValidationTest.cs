// <copyright file="RemovedTestJustificationLedgerReconciliationValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Story 5.2 (AC7) — validates the removed-test justification ledger reconciliation consumed by Story 5.3.
/// </summary>
[Collection(ReleaseEvidenceArtifactCollection.Name)]
public sealed class RemovedTestJustificationLedgerReconciliationValidationTest
{
    private const string JsonArtifactFileName = "removed-test-justification-ledger-reconciliation-v1.json";
    private const string MarkdownArtifactFileName = "removed-test-justification-ledger-reconciliation-v1.md";
    private const string AtRiskRegisterFileName = "at-risk-test-register-v1.json";
    private const string InventoryFileName = "consume-promote-keep-inventory-v1.json";
    private const string FinalConformanceFileName = "final-conformance-contract-diff-v1.json";
    private const string MembershipDecisionsFileName = "conformance-membership-decisions-v1.json";
    private const string ConformanceProjectPath = "tests/Hexalith.Conversations.Conformance.Tests/Hexalith.Conversations.Conformance.Tests.csproj";
    private const string PortableProjectPath = "tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj";
    private const string ServerNamespacePrefix = "Hexalith.Conversations.Server";
    private static readonly Regex UsingServerDirectiveRegex = new(
        @"(?m)^\s*(?:global\s+)?using\s+(?:static\s+|(?:[A-Za-z_][A-Za-z0-9_]*)\s*=\s*)?(?:global::)?(?<target>Hexalith\.Conversations\.Server(?:\.[A-Za-z_][A-Za-z0-9_]*)*)\s*;",
        RegexOptions.CultureInvariant);
    private static readonly Regex QualifiedServerReferenceRegex = new(
        @"(?<![A-Za-z0-9_])(?:global::)?(?<target>Hexalith\.Conversations\.Server(?:\.[A-Za-z_][A-Za-z0-9_]*)+)",
        RegexOptions.CultureInvariant);

    private static readonly string[] RequiredRootProperties =
    [
        "artifact",
        "version",
        "status",
        "story",
        "generatedAtUtc",
        "sourceArtifacts",
        "removedTests",
        "reexpressedNeverDeleteTests",
        "conformanceSuiteContinuity",
        "projectReferenceDisposition",
        "inventoryChangeLogReconciliation",
        "contractShapeImpact",
        "validation",
        "environmentLimitations",
        "story5Reference",
    ];

    private static readonly string[] StructuralDispositionSections =
    [
        "story21StructuralDispositions",
        "story22StructuralDispositions",
        "story23StructuralDispositions",
        "story24StructuralDispositions",
        "story25StructuralDispositions",
        "story26StructuralDispositions",
        "story27StructuralDispositions",
        "story33StructuralDispositions",
    ];

    /// <summary>The JSON and Markdown ledger exposed the required Story 5.3 fields and status.</summary>
    [Fact]
    public void JsonAndMarkdownArtifactsShouldExistAndExposeStoryFiveThreeFields()
    {
        using JsonDocument doc = LoadStoryArtifact();
        JsonElement root = doc.RootElement;
        string markdown = LoadMarkdownArtifact();

        foreach (string propertyName in RequiredRootProperties)
        {
            root.TryGetProperty(propertyName, out _).ShouldBeTrue($"Story 5.2 artifact must expose '{propertyName}' for Story 5.3.");
        }

        root.GetProperty("artifact").GetString().ShouldBe("removed-test-justification-ledger-reconciliation");
        root.GetProperty("version").GetString().ShouldBe("1");
        root.GetProperty("status").GetString().ShouldBe("pass-with-residual-coupling");
        root.GetProperty("story").GetString().ShouldBe("5.2");
        root.GetProperty("story5Reference").GetString().ShouldBe("Story 5.3");

        markdown.ShouldContain($"**Status:** {root.GetProperty("status").GetString()}");
        markdown.ShouldContain($"**Generated:** {root.GetProperty("generatedAtUtc").GetString()}");
        markdown.ShouldContain(JsonArtifactFileName);
        markdown.ShouldContain("Residual Server reference retained");
    }

    /// <summary>Required source pointers named durable files present in the repository.</summary>
    [Fact]
    public void SourceArtifactsShouldReferenceDurableRepositoryFiles()
    {
        using JsonDocument doc = LoadStoryArtifact();
        string root = FindRepositoryRoot();
        JsonElement sourceArtifacts = doc.RootElement.GetProperty("sourceArtifacts");

        string[] requiredSourceArtifactProperties =
        [
            "atRiskTestRegisterJson",
            "atRiskTestRegisterMarkdown",
            "consumePromoteKeepInventoryJson",
            "consumePromoteKeepInventoryMarkdown",
            "classificationChangeProcedure",
            "releaseBaselineMarkdown",
            "story51FinalEvidenceJson",
            "story51FinalEvidenceMarkdown",
        ];

        foreach (string propertyName in requiredSourceArtifactProperties)
        {
            string artifactPath = sourceArtifacts.GetProperty(propertyName).GetString() ?? string.Empty;
            artifactPath.ShouldNotBeNullOrWhiteSpace();
            Path.IsPathRooted(artifactPath).ShouldBeFalse($"Source artifact '{propertyName}' must be repository-relative.");
            GitFact<string> resolved = RepositoryLocator.ResolveContainedPath(root, artifactPath);
            resolved.IsSuccess.ShouldBeTrue($"Source artifact '{propertyName}' must stay contained within the repository at '{artifactPath}': {resolved.Code}: {resolved.Message}");
            File.Exists(resolved.Value!).ShouldBeTrue($"Source artifact '{propertyName}' must exist at '{artifactPath}'.");
        }
    }

    /// <summary>Each registered at-risk file reconciled to a classified, justified, green disposition with replacement evidence.</summary>
    [Fact]
    public void EveryAtRiskRegisterEntryShouldBeAccountedFor()
    {
        using JsonDocument storyDoc = LoadStoryArtifact();
        using JsonDocument registerDoc = LoadEvidenceArtifact(AtRiskRegisterFileName);

        Dictionary<string, string> registerClassifications = registerDoc.RootElement.GetProperty("tests")
            .EnumerateArray()
            .ToDictionary(
                entry => entry.GetProperty("file").GetString() ?? string.Empty,
                entry => entry.GetProperty("classification").GetString() ?? string.Empty,
                StringComparer.Ordinal);

        JsonElement removedTests = storyDoc.RootElement.GetProperty("removedTests");
        string[] reconciledEntries = removedTests
            .EnumerateArray()
            .Select(entry => entry.GetProperty("source").GetProperty("sourceFileOrAssertionGroup").GetString() ?? string.Empty)
            .ToArray();

        reconciledEntries.Length.ShouldBeGreaterThanOrEqualTo(registerClassifications.Count);
        foreach ((string registerEntry, string classification) in registerClassifications)
        {
            reconciledEntries.ShouldContain(registerEntry, $"At-risk register entry '{registerEntry}' must be represented in Story 5.2.");

            JsonElement reconciledEntry = removedTests.EnumerateArray()
                .Single(entry => string.Equals(
                    entry.GetProperty("source").GetProperty("sourceFileOrAssertionGroup").GetString(),
                    registerEntry,
                    StringComparison.Ordinal));

            reconciledEntry.GetProperty("classification").GetString().ShouldBe(classification);
        }

        foreach (JsonElement entry in removedTests.EnumerateArray())
        {
            entry.GetProperty("classification").GetString().ShouldNotBeNullOrWhiteSpace();
            entry.GetProperty("actualDisposition").GetString().ShouldNotBeNullOrWhiteSpace();
            entry.GetProperty("rationale").GetString().ShouldNotBeNullOrWhiteSpace();
            entry.GetProperty("replacementOrOffsetEvidence").GetString().ShouldNotBeNullOrWhiteSpace();
            entry.GetProperty("greenAfterChange").GetBoolean().ShouldBeTrue();
        }
    }

    /// <summary>Every structural section and its recorded dispositions reconciled to the register.</summary>
    [Fact]
    public void EveryStructuralDispositionSectionShouldBeAccountedFor()
    {
        using JsonDocument storyDoc = LoadStoryArtifact();
        using JsonDocument registerDoc = LoadEvidenceArtifact(AtRiskRegisterFileName);

        JsonElement sourceSections = storyDoc.RootElement.GetProperty("sourceArtifacts").GetProperty("structuralDispositionSections");
        JsonElement reconciledRows = storyDoc.RootElement.GetProperty("sourceArtifacts").GetProperty("structuralDispositions");

        foreach (string sectionName in StructuralDispositionSections)
        {
            int expectedCount = registerDoc.RootElement.GetProperty(sectionName).GetArrayLength();
            JsonElement sourceSection = sourceSections.EnumerateArray()
                .Single(section => string.Equals(section.GetProperty("name").GetString(), sectionName, StringComparison.Ordinal));

            sourceSection.GetProperty("count").GetInt32().ShouldBe(expectedCount);

            int reconciledCount = reconciledRows.EnumerateArray()
                .Count(row => string.Equals(row.GetProperty("section").GetString(), sectionName, StringComparison.Ordinal));

            reconciledCount.ShouldBe(expectedCount, $"All rows from '{sectionName}' must be represented.");
        }
    }

    /// <summary>Actual removals reconciled to owned dead/plumbing justifications and protected replacements and the governance safety net remained present.</summary>
    [Fact]
    public void ActualRemovalsShouldBeDeadPlumbingAndNeverDeleteRowsShouldStillExist()
    {
        using JsonDocument doc = LoadStoryArtifact();
        string root = FindRepositoryRoot();
        JsonElement artifact = doc.RootElement;

        JsonElement removedTests = artifact.GetProperty("removedTests");
        JsonElement actualRemovals = artifact.GetProperty("validation").GetProperty("actualRemovalCount");
        int actualRemovalCount = removedTests.EnumerateArray().Count(entry => entry.GetProperty("actuallyRemoved").GetBoolean());
        actualRemovals.GetInt32().ShouldBe(actualRemovalCount);
        actualRemovalCount.ShouldBeGreaterThan(0);

        foreach (JsonElement entry in removedTests.EnumerateArray().Where(entry => entry.GetProperty("actuallyRemoved").GetBoolean()))
        {
            string classification = entry.GetProperty("classification").GetString() ?? string.Empty;
            string disposition = entry.GetProperty("actualDisposition").GetString() ?? string.Empty;

            bool justified = classification.Contains("plumbing-only", StringComparison.Ordinal)
                || disposition.Contains("dead-plumbing", StringComparison.Ordinal)
                || disposition.Contains("plumbing-only", StringComparison.Ordinal);

            justified.ShouldBeTrue($"Actual removal '{entry.GetProperty("id").GetString()}' must be justified as dead/plumbing-only.");
            entry.GetProperty("owningStory").GetString().ShouldNotBeNullOrWhiteSpace();
        }

        JsonElement neverDeleteRows = artifact.GetProperty("reexpressedNeverDeleteTests");
        neverDeleteRows.GetArrayLength().ShouldBeGreaterThan(0);

        foreach (JsonElement row in neverDeleteRows.EnumerateArray())
        {
            row.GetProperty("presentInCurrentTree").GetBoolean().ShouldBeTrue();
            row.GetProperty("includedInConformanceProject").GetBoolean().ShouldBeTrue();

            string reExpression = row.GetProperty("reExpression").GetString() ?? string.Empty;
            GitFact<string> resolved = RepositoryLocator.ResolveContainedPath(root, reExpression);
            resolved.IsSuccess.ShouldBeTrue($"Re-expression '{reExpression}' must remain contained: {resolved.Code}: {resolved.Message}");
            File.Exists(resolved.Value!).ShouldBeTrue($"Re-expression '{reExpression}' must exist.");
        }

        GitFact<string> safetyNet = RepositoryLocator.ResolveContainedPath(
            root,
            "tests/Hexalith.Conversations.Conformance.Tests/GovernanceAuditPairingSafetyNetConformanceTest.cs");
        safetyNet.IsSuccess.ShouldBeTrue(safetyNet.Message);
        File.Exists(safetyNet.Value!).ShouldBeTrue("GovernanceAuditPairingSafetyNetConformanceTest must remain present.");
    }

    /// <summary>Fourteen distinct suite files agreed with the ledger, Story 5.1 results and historical 214/248/196 baseline facts.</summary>
    [Fact]
    public void ConformanceSuiteContinuityShouldMatchCurrentTreeAndStoryFiveOneEvidence()
    {
        using JsonDocument storyDoc = LoadStoryArtifact();
        using JsonDocument finalDoc = LoadEvidenceArtifact(FinalConformanceFileName);

        string root = FindRepositoryRoot();
        string[] currentSuiteClasses = Directory
            .EnumerateFiles(Path.Combine(root, "tests", "Hexalith.Conversations.Conformance.Tests"), "*ConformanceSuiteTest.cs", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => name is not null)
            .Select(name => name!)
            .Order(StringComparer.Ordinal)
            .ToArray();

        JsonElement continuity = storyDoc.RootElement.GetProperty("conformanceSuiteContinuity");
        string[] artifactSuiteClasses = continuity.GetProperty("currentVerification").GetProperty("suiteClassNames")
            .EnumerateArray()
            .Select(name => name.GetString() ?? string.Empty)
            .Order(StringComparer.Ordinal)
            .ToArray();

        artifactSuiteClasses.ShouldBe(currentSuiteClasses);
        artifactSuiteClasses.Length.ShouldBe(14);
        artifactSuiteClasses.Distinct(StringComparer.Ordinal).Count().ShouldBe(14);
        artifactSuiteClasses.ShouldAllBe(name => name.EndsWith("ConformanceSuiteTest", StringComparison.Ordinal));

        JsonElement finalConformance = finalDoc.RootElement.GetProperty("conformanceRun");
        continuity.GetProperty("story51FinalFacts").GetProperty("total").GetInt32().ShouldBe(finalConformance.GetProperty("total").GetInt32());
        continuity.GetProperty("story51FinalFacts").GetProperty("passed").GetInt32().ShouldBe(finalConformance.GetProperty("passed").GetInt32());
        continuity.GetProperty("baselineFacts").GetProperty("baselineSuiteTests").GetInt32().ShouldBe(214);
        continuity.GetProperty("baselineFacts").GetProperty("baselineProjectTests").GetInt32().ShouldBe(248);
        continuity.GetProperty("baselineFacts").GetProperty("exportedPublicContractTypes").GetInt32().ShouldBe(196);
    }

    /// <summary>The retained Server project reference, importing files and namespaces matched the justified residual coupling inventory plus append-only reviewed additions.</summary>
    [Fact]
    public void ProjectReferenceDispositionShouldMatchCurrentProjectAndServerUsingInventory()
    {
        using JsonDocument doc = LoadStoryArtifact();
        using JsonDocument decisionsDoc = LoadEvidenceArtifact(MembershipDecisionsFileName);
        string root = FindRepositoryRoot();
        JsonElement disposition = doc.RootElement.GetProperty("projectReferenceDisposition");

        string projectFile = RepositoryLocator.ReadAllText(Path.Combine(root, ConformanceProjectPath));
        projectFile.ShouldContain("src\\Hexalith.Conversations.Server\\Hexalith.Conversations.Server.csproj");
        disposition.GetProperty("decision").GetString().ShouldBe("retain-residual-coupling");
        disposition.GetProperty("currentReferenceState").GetString().ShouldBe("retained");

        string portableProjectFile = RepositoryLocator.ReadAllText(Path.Combine(root, PortableProjectPath));
        portableProjectFile.ShouldNotContain("Hexalith.Conversations.Server");

        Dictionary<string, string[]> liveServerUsingNamespaces = EnumerateSourceFiles(Path.Combine(root, "tests", "Hexalith.Conversations.Conformance.Tests"))
            .Select(path => new
            {
                File = Path.GetRelativePath(root, path).Replace('\\', '/'),
                Namespaces = ScanServerNamespaces(path),
            })
            .Where(item => item.Namespaces.Length > 0)
            .ToDictionary(item => item.File, item => item.Namespaces, StringComparer.Ordinal);

        string[] liveServerUsingFiles = liveServerUsingNamespaces.Keys.Order(StringComparer.Ordinal).ToArray();

        Dictionary<string, string[]> expectedCouplings = new(StringComparer.Ordinal);
        JsonElement residualCouplings = disposition.GetProperty("residualCouplingInventory");
        foreach (JsonElement row in residualCouplings.EnumerateArray())
        {
            string file = row.GetProperty("file").GetString() ?? string.Empty;
            file.ShouldNotBeNullOrWhiteSpace();
            string[] artifactNamespaces = row.GetProperty("namespaces")
                .EnumerateArray()
                .Select(ns => ns.GetString() ?? string.Empty)
                .Order(StringComparer.Ordinal)
                .ToArray();
            artifactNamespaces.ShouldNotBeEmpty();
            row.GetProperty("rationale").GetString().ShouldNotBeNullOrWhiteSpace();
            expectedCouplings.TryAdd(file, artifactNamespaces).ShouldBeTrue($"Duplicate frozen residual coupling entry '{file}'.");
        }

        expectedCouplings.Count.ShouldBe(13, "Frozen Story 5.2 residual coupling inventory must retain its exact 13 historical entries.");

        JsonElement couplingAdditions = decisionsDoc.RootElement.GetProperty("residualServerCouplingAdditions");
        foreach (JsonElement row in couplingAdditions.EnumerateArray())
        {
            string file = row.GetProperty("file").GetString() ?? string.Empty;
            file.ShouldNotBeNullOrWhiteSpace();
            row.GetProperty("tier").GetString().ShouldBe("module-internal", $"Added Server coupling '{file}' must remain in module-internal tier.");
            row.GetProperty("rationale").GetString().ShouldNotBeNullOrWhiteSpace();
            string[] additionNamespaces = row.GetProperty("namespaces")
                .EnumerateArray()
                .Select(ns => ns.GetString() ?? string.Empty)
                .Order(StringComparer.Ordinal)
                .ToArray();
            additionNamespaces.ShouldNotBeEmpty();
            expectedCouplings.TryAdd(file, additionNamespaces).ShouldBeTrue($"Duplicate or overlapping residual coupling addition '{file}'.");
        }

        string[] expectedFiles = expectedCouplings.Keys.Order(StringComparer.Ordinal).ToArray();
        expectedFiles.ShouldBe(liveServerUsingFiles, "Current Server-importing files must exactly match the 13 frozen Story 5.2 entries plus reviewed append-only coupling additions.");
        foreach ((string file, string[] expectedNamespaces) in expectedCouplings)
        {
            portableProjectFile.ShouldNotContain(Path.GetFileName(file), Case.Insensitive, $"Server-importing file '{file}' must not be linked into the portable tier.");
            expectedNamespaces.ShouldBe(liveServerUsingNamespaces[file], $"Residual coupling namespaces for '{file}' must match the current source imports.");
        }

        foreach (string portableDir in new[] { Path.Combine(root, "tests", "Hexalith.Conversations.Conformance.Portable.Tests"), Path.Combine(root, "tests", "review", "portable") })
        {
            foreach (string filePath in EnumerateSourceFiles(portableDir))
            {
                string[] serverNamespaces = ScanServerNamespaces(filePath);
                serverNamespaces.ShouldBeEmpty($"Portable source '{Path.GetRelativePath(root, filePath).Replace('\\', '/')}' must not reference Hexalith.Conversations.Server.");
            }
        }
    }

    private static IEnumerable<string> EnumerateSourceFiles(string directory)
        => Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(path =>
            {
                string relative = Path.GetRelativePath(directory, path).Replace('\\', '/');
                string[] parts = relative.Split('/', StringSplitOptions.RemoveEmptyEntries);
                return !parts.Any(static part => string.Equals(part, "bin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(part, "obj", StringComparison.OrdinalIgnoreCase));
            });

    private static string[] ScanServerNamespaces(string filePath)
    {
        string stripped = StripCommentsAndStrings(File.ReadAllText(filePath));
        HashSet<string> namespaces = new(StringComparer.Ordinal);
        foreach (Match match in UsingServerDirectiveRegex.Matches(stripped))
        {
            string full = match.Value;
            string target = match.Groups["target"].Value;
            bool isStaticOrAlias = full.Contains(" static ", StringComparison.Ordinal) || full.Contains('=', StringComparison.Ordinal);
            namespaces.Add(NormalizeServerNamespace(target, isTypeOrMemberTarget: isStaticOrAlias));
        }

        string withoutUsings = UsingServerDirectiveRegex.Replace(stripped, string.Empty);
        foreach (Match match in QualifiedServerReferenceRegex.Matches(withoutUsings))
        {
            namespaces.Add(NormalizeServerNamespace(match.Groups["target"].Value, isTypeOrMemberTarget: true));
        }

        return namespaces.Order(StringComparer.Ordinal).ToArray();
    }

    private static string NormalizeServerNamespace(string target, bool isTypeOrMemberTarget)
    {
        if (!isTypeOrMemberTarget || target == ServerNamespacePrefix)
        {
            return target;
        }

        string suffix = target[(ServerNamespacePrefix.Length + 1)..];
        string[] parts = suffix.Split('.');
        return parts.Length >= 2
            ? $"{ServerNamespacePrefix}.{parts[0]}"
            : target;
    }

    private static string StripCommentsAndStrings(string source)
    {
        StringBuilder output = new(source.Length);
        int i = 0;
        int length = source.Length;
        while (i < length)
        {
            char c = source[i];
            if (c == '/' && i + 1 < length && source[i + 1] == '/')
            {
                while (i < length && source[i] != '\n')
                {
                    i++;
                }

                continue;
            }

            if (c == '/' && i + 1 < length && source[i + 1] == '*')
            {
                i += 2;
                while (i + 1 < length && !(source[i] == '*' && source[i + 1] == '/'))
                {
                    if (source[i] == '\n')
                    {
                        output.Append('\n');
                    }

                    i++;
                }

                i = Math.Min(i + 2, length);
                continue;
            }

            if (c == '"' && i + 2 < length && source[i + 1] == '"' && source[i + 2] == '"')
            {
                int quotes = 0;
                while (i + quotes < length && source[i + quotes] == '"')
                {
                    quotes++;
                }

                i += quotes;
                string closer = new('"', quotes);
                int end = source.IndexOf(closer, i, StringComparison.Ordinal);
                int stop = end >= 0 ? end + quotes : length;
                for (int k = i; k < stop; k++)
                {
                    if (source[k] == '\n')
                    {
                        output.Append('\n');
                    }
                }

                i = stop;
                continue;
            }

            if ((c == '@' && i + 1 < length && source[i + 1] == '"')
                || ((c == '$' && i + 2 < length && source[i + 1] == '@' && source[i + 2] == '"')
                    || (c == '@' && i + 2 < length && source[i + 1] == '$' && source[i + 2] == '"')))
            {
                i += c == '@' && source[i + 1] == '"' ? 2 : 3;
                while (i < length)
                {
                    if (source[i] == '"')
                    {
                        if (i + 1 < length && source[i + 1] == '"')
                        {
                            i += 2;
                            continue;
                        }

                        i++;
                        break;
                    }

                    if (source[i] == '\n')
                    {
                        output.Append('\n');
                    }

                    i++;
                }

                continue;
            }

            if (c == '"')
            {
                i++;
                while (i < length)
                {
                    if (source[i] == '\\' && i + 1 < length)
                    {
                        i += 2;
                        continue;
                    }

                    if (source[i] == '"')
                    {
                        i++;
                        break;
                    }

                    if (source[i] == '\n')
                    {
                        output.Append('\n');
                    }

                    i++;
                }

                continue;
            }

            if (c == '\'')
            {
                i++;
                while (i < length)
                {
                    if (source[i] == '\\' && i + 1 < length)
                    {
                        i += 2;
                        continue;
                    }

                    if (source[i] == '\'')
                    {
                        i++;
                        break;
                    }

                    i++;
                }

                continue;
            }

            output.Append(c);
            i++;
        }

        return output.ToString();
    }

    /// <summary>Change-log IDs matched the inventory, no new change was required and contract impact was empty.</summary>
    [Fact]
    public void InventoryChangeLogAndContractShapeImpactShouldBePreserved()
    {
        using JsonDocument storyDoc = LoadStoryArtifact();
        using JsonDocument inventoryDoc = LoadEvidenceArtifact(InventoryFileName);

        JsonElement reconciliation = storyDoc.RootElement.GetProperty("inventoryChangeLogReconciliation");
        string[] sourceIds = inventoryDoc.RootElement.GetProperty("changeLog")
            .EnumerateArray()
            .Select(entry => entry.GetProperty("entryId").GetString() ?? string.Empty)
            .ToArray();

        string[] artifactIds = reconciliation.GetProperty("sourceChangeLogEntryIds")
            .EnumerateArray()
            .Select(entry => entry.GetString() ?? string.Empty)
            .ToArray();

        artifactIds.ShouldBe(sourceIds);
        reconciliation.GetProperty("newInventoryChangeRequired").GetBoolean().ShouldBeFalse();

        JsonElement contractShapeImpact = storyDoc.RootElement.GetProperty("contractShapeImpact");
        contractShapeImpact.GetProperty("expected").GetString().ShouldBe("none");
        contractShapeImpact.GetProperty("publicContractShapeBaselineDiff").GetString().ShouldBe("empty");
    }

    /// <summary>Ledger strings excluded local and generated/build evidence paths.</summary>
    [Fact]
    public void EvidenceShouldNotUseBuildArtifactsGeneratedOutputOrLocalPathsAsSourceOfTruth()
    {
        using JsonDocument doc = LoadStoryArtifact();
        List<(string Path, string Value)> strings = [];
        CollectStringValues(doc.RootElement, "$", strings);

        foreach ((string path, string value) in strings)
        {
            value.ShouldNotContain("/home/", Case.Insensitive, $"Evidence value at {path} must not cite a local absolute path.");
            value.ShouldNotContain("/tmp/", Case.Insensitive, $"Evidence value at {path} must not cite a local temporary path.");
            value.ShouldNotContain("C:\\", Case.Insensitive, $"Evidence value at {path} must not cite a local drive path.");
            value.ShouldNotContain("D:\\", Case.Insensitive, $"Evidence value at {path} must not cite a local drive path.");
            value.ShouldNotContain("bin/", Case.Insensitive, $"Evidence value at {path} must not cite build output as source-of-truth evidence.");
            value.ShouldNotContain("obj/", Case.Insensitive, $"Evidence value at {path} must not cite build output as source-of-truth evidence.");
            value.ShouldNotContain("/generated/", Case.Insensitive, $"Evidence value at {path} must not cite generated output as source-of-truth evidence.");
            value.ShouldNotContain("working directory", Case.Insensitive, $"Evidence value at {path} must not cite a mutable working directory as source-of-truth evidence.");
        }

        string markdown = LoadMarkdownArtifact();
        markdown.ShouldNotContain("/home/", Case.Insensitive);
        markdown.ShouldNotContain("/tmp/", Case.Insensitive);
        markdown.ShouldNotContain("bin/", Case.Insensitive);
        markdown.ShouldNotContain("obj/", Case.Insensitive);
    }

    private static JsonDocument LoadStoryArtifact()
    {
        string path = Path.Combine(ReleaseEvidenceDirectory(), JsonArtifactFileName);
        File.Exists(path).ShouldBeTrue($"Expected Story 5.2 JSON artifact at '{path}'.");
        return JsonDocument.Parse(RepositoryLocator.ReadAllText(path));
    }

    private static JsonDocument LoadEvidenceArtifact(string fileName)
        => JsonDocument.Parse(RepositoryLocator.ReadAllText(Path.Combine(ReleaseEvidenceDirectory(), fileName)));

    private static string LoadMarkdownArtifact()
    {
        string path = Path.Combine(ReleaseEvidenceDirectory(), MarkdownArtifactFileName);
        File.Exists(path).ShouldBeTrue($"Expected Story 5.2 Markdown artifact at '{path}'.");
        return RepositoryLocator.ReadAllText(path);
    }

    private static string ReleaseEvidenceDirectory()
        => Path.Combine(FindRepositoryRoot(), "docs", "release-evidence");

    private static string FindRepositoryRoot()
        => RepositoryLocator.FindRepositoryRoot();

    private static void CollectStringValues(JsonElement element, string path, List<(string Path, string Value)> values)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    CollectStringValues(property.Value, $"{path}.{property.Name}", values);
                }

                break;
            case JsonValueKind.Array:
                int index = 0;
                foreach (JsonElement item in element.EnumerateArray())
                {
                    CollectStringValues(item, $"{path}[{index}]", values);
                    index++;
                }

                break;
            case JsonValueKind.String:
                values.Add((path, element.GetString() ?? string.Empty));
                break;
        }
    }
}
