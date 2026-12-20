using System.Text.Json;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Verifies the historical baseline in the release-review lane.</summary>
public sealed partial class ReleaseBaselineValidationTest
{
    // AC1 — the 14 *ConformanceSuiteTest classes that make up the oracle, per the story statement.
    private static readonly string[] ExpectedSuiteClasses =
    [
        "AdopterConformanceSuiteTest",
        "BuyerAcceptanceConformanceSuiteTest",
        "ConformanceStatusConformanceSuiteTest",
        "ContractValidationConformanceSuiteTest",
        "EventSchemaEvolutionConformanceSuiteTest",
        "IdempotencyConformanceSuiteTest",
        "PlatformEvidenceSeparationConformanceSuiteTest",
        "ProviderPortabilityConformanceSuiteTest",
        "RedactionConformanceSuiteTest",
        "ReleaseScopeConformanceSuiteTest",
        "SecondAdopterConformanceSuiteTest",
        "TelemetryCardinalityConformanceSuiteTest",
        "TelemetryRedactionConformanceSuiteTest",
        "TenantIsolationConformanceSuiteTest",
    ];

    // --- AC1 / AC4: committed baseline record ---

    /// <summary>The v1 record described 14 all-passing suites and a green project with zero failures and skips.</summary>
    [Fact]
    public void CommittedBaselineRecordShouldExistAndDescribeAGreenAllPassOracle()
    {
        using JsonDocument doc = LoadCommittedJson("release-baseline-v1.json");
        JsonElement root = doc.RootElement;

        root.GetProperty("artifactKind").GetString().ShouldBe("release-conformance-baseline");
        root.GetProperty("version").GetString().ShouldBe("v1");

        JsonElement oracle = root.GetProperty("conformanceOracle");
        oracle.GetProperty("suiteClassCount").GetInt32().ShouldBe(14);
        oracle.GetProperty("conformanceSuiteResult").GetString().ShouldBe("all-pass");

        JsonElement projectTotal = root.GetProperty("projectTotalAtBaseline");
        projectTotal.GetProperty("failed").GetInt32().ShouldBe(0);
        projectTotal.GetProperty("skipped").GetInt32().ShouldBe(0);
        projectTotal.GetProperty("result").GetString().ShouldBe("green");
    }

    /// <summary>The baseline declared main and a lowercase 40-hex commit.</summary>
    [Fact]
    public void BaselineCommitShouldBeAFullFortyCharacterHexShaOnMain()
    {
        using JsonDocument doc = LoadCommittedJson("release-baseline-v1.json");
        JsonElement root = doc.RootElement;

        string? commit = root.GetProperty("baselineCommit").GetString();
        commit.ShouldNotBeNull();
        commit!.Length.ShouldBe(40);
        commit.ShouldAllBe(c => Uri.IsHexDigit(c) && !char.IsUpper(c));

        root.GetProperty("branch").GetString().ShouldBe("main");
    }

    /// <summary>Fourteen expected suite names agreed with discovered suites and release-baseline-v1.json.</summary>
    [Fact]
    public void BaselineEnumeratedSuiteClassesShouldMatchTheActualSuiteClassesInTheAssembly()
    {
        HashSet<string> actualSuiteClasses = DiscoverSuiteTestClassNames();
        actualSuiteClasses.Count.ShouldBe(14, "Exactly 14 *ConformanceSuiteTest classes must exist (FR-20: no suite silently added or dropped).");
        actualSuiteClasses.ShouldBe(ExpectedSuiteClasses.ToHashSet(), ignoreOrder: true);

        using JsonDocument doc = LoadCommittedJson("release-baseline-v1.json");
        IReadOnlyList<string> enumerated = doc.RootElement
            .GetProperty("conformanceOracle")
            .GetProperty("suiteClasses")
            .EnumerateArray()
            .Select(e => e.GetProperty("class").GetString()!)
            .ToList();

        enumerated.Count.ShouldBe(14);
        enumerated.ToHashSet().ShouldBe(actualSuiteClasses, ignoreOrder: true);

        foreach (string enumeratedClass in enumerated)
        {
            actualSuiteClasses.ShouldContain(enumeratedClass, $"Baseline enumerates suite class '{enumeratedClass}' that no longer exists in the assembly.");
        }
    }

    /// <summary>The union of public-only and internally coupled classifications covered the 14 baseline suites.</summary>
    [Fact]
    public void BaselineSurvivabilityClassificationShouldAccountForAllFourteenSuites()
    {
        using JsonDocument doc = LoadCommittedJson("release-baseline-v1.json");
        JsonElement survivability = doc.RootElement.GetProperty("oracleSurvivability");

        IEnumerable<string> publicSurfaceOnly = survivability.GetProperty("publicSurfaceOnly")
            .EnumerateArray().Select(e => e.GetString()!);
        IEnumerable<string> internallyCoupled = survivability.GetProperty("internallyCoupled")
            .EnumerateArray().Select(e => e.GetProperty("suite").GetString()!);

        HashSet<string> classified = publicSurfaceOnly.Concat(internallyCoupled).ToHashSet();
        classified.ShouldBe(ExpectedSuiteClasses.ToHashSet(), ignoreOrder: true);
    }

    private static HashSet<string> DiscoverSuiteTestClassNames()
        => ConformanceTierAssemblyInventory.SuiteClassNames().ToHashSet();
}
