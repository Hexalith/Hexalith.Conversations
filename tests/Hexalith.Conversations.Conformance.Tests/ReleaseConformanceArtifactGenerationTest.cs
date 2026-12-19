// <copyright file="ReleaseConformanceArtifactGenerationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text.Json;

using Hexalith.Conversations.Contracts.Conformance;
using Hexalith.Conversations.Testing.Fixtures;

using Hexalith.Conversations.TestSupport;

using Shouldly;

using Xunit;


namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Verifies that <see cref="ReleaseConformanceArtifactBuilder"/> produces a valid, deterministic,
/// content-safe <see cref="ReleaseConformanceArtifactV1"/> from the CORE fixture conformance run result,
/// and generates the committed fixture artifact file.
/// </summary>
[Collection(ReleaseEvidenceArtifactCollection.Name)]
public sealed class ReleaseConformanceArtifactGenerationTest
{
    private static readonly JsonSerializerOptions WebOptions = new(JsonSerializerDefaults.Web);

    private static readonly DateTimeOffset FixedTime = new(2026, 5, 23, 10, 0, 0, TimeSpan.Zero);

    private static ReleaseConformanceArtifactV1 BuildFromCoreFixture(DateTimeOffset? at = null)
    {
        ConversationConformanceCoreSeedData fixture = ConversationConformanceCoreFixtures.Create();
        ConformanceRunResultV1 runResult = new AdopterConformanceSuite(fixture).Run();

        return new ReleaseConformanceArtifactBuilder(
            runResult,
            "ci-build-test-fixture",
            "test-runner",
            "test-env-local",
            "synthetic-dataset",
            "1032 tests",
            "release-manifest-stub",
            new FixedTimeProvider(at ?? FixedTime))
            .Build();
    }

    [Fact]
    public void BuilderShouldProduceValidArtifactFromCoreFixture()
    {
        ReleaseConformanceArtifactV1 artifact = BuildFromCoreFixture();

        IReadOnlyList<string> errors = ReleaseConformanceArtifactV1.ValidateArtifact(artifact);
        errors.ShouldBeEmpty($"Artifact validation errors: {string.Join(", ", errors)}");
    }

    [Fact]
    public void ArtifactShouldContainAllSevenRequiredGateEntries()
    {
        ReleaseConformanceArtifactV1 artifact = BuildFromCoreFixture();

        foreach (ReleaseGateId gate in ReleaseGateId.All)
        {
            artifact.GateResults.ShouldContain(
                r => r.GateId.Equals(gate),
                $"Artifact should contain gate result for '{gate.Value}'.");
        }
    }

    [Fact]
    public void OverallStatusShouldBeDeterministicAcrossRuns()
    {
        ReleaseConformanceArtifactV1 first = BuildFromCoreFixture();
        ReleaseConformanceArtifactV1 second = BuildFromCoreFixture();

        first.OverallStatus.ShouldBe(second.OverallStatus);
    }

    [Fact]
    public void AuditIntegrityGateShouldBePassWhenGovernancePreconditionIsReady()
    {
        // GovernancePrecondition check yields Ready outcome → audit-integrity gate should be pass
        ReleaseConformanceArtifactV1 artifact = BuildFromCoreFixture();

        ReleaseGateResultV1? auditGate = artifact.GateResults
            .SingleOrDefault(g => g.GateId.Equals(ReleaseGateId.AuditIntegrity));

        auditGate.ShouldNotBeNull();
        auditGate!.Status.ShouldBe(ReleaseGateStatus.Pass);
    }

    [Fact]
    public void TenantIsolationGateShouldBeUnknownAcceptedBecauseTenantBindingUsesUnknownOutcome()
    {
        // TenantBinding conformant check uses Unknown outcome (side-channel shape), not Ready → gate is unknown-accepted
        ReleaseConformanceArtifactV1 artifact = BuildFromCoreFixture();

        ReleaseGateResultV1? tenantGate = artifact.GateResults
            .SingleOrDefault(g => g.GateId.Equals(ReleaseGateId.TenantIsolation));

        tenantGate.ShouldNotBeNull();
        tenantGate!.Status.ShouldBe(ReleaseGateStatus.UnknownAccepted);
    }

    [Fact]
    public void ProviderPortabilityGateShouldAlwaysBeUnknownAcceptedWithNoAdopterMapping()
    {
        ReleaseConformanceArtifactV1 artifact = BuildFromCoreFixture();

        ReleaseGateResultV1? portabilityGate = artifact.GateResults
            .SingleOrDefault(g => g.GateId.Equals(ReleaseGateId.ProviderPortability));

        portabilityGate.ShouldNotBeNull();
        portabilityGate!.Status.ShouldBe(ReleaseGateStatus.UnknownAccepted);
    }

    [Fact]
    public void AllGateStatusesShouldBelongToTheClosedVocabulary()
    {
        ReleaseConformanceArtifactV1 artifact = BuildFromCoreFixture();

        artifact.GateResults.ShouldAllBe(r => ReleaseGateStatus.All.Contains(r.Status));
    }

    [Fact]
    public void ArtifactContentSafetyScanShouldPass()
    {
        string[] forbidden =
        [
            "EventStore",
            "snapshot",
            "provider payload",
            "raw exception",
            "C:\\",
            "D:\\",
        ];

        ReleaseConformanceArtifactV1 artifact = BuildFromCoreFixture();
        string json = JsonSerializer.Serialize(artifact, WebOptions);

        foreach (string fragment in forbidden)
        {
            json.ShouldNotContain(fragment, Case.Insensitive, $"Artifact JSON must not contain forbidden fragment '{fragment}'.");
        }
    }

    [Fact]
    public void BuilderShouldRejectNullConformanceRunResult()
        => Should.Throw<ArgumentNullException>(
            () => new ReleaseConformanceArtifactBuilder(
                null!,
                "ci-build-test-fixture",
                "test-runner",
                "test-env-local",
                "synthetic-dataset",
                "1032 tests",
                "release-manifest-stub",
                new FixedTimeProvider(FixedTime)));

    [Fact]
    public void BuilderShouldRejectNullSignerOrRunnerId()
        => Should.Throw<ArgumentNullException>(
            () => new ReleaseConformanceArtifactBuilder(
                new AdopterConformanceSuite(ConversationConformanceCoreFixtures.Create()).Run(),
                "ci-build-test-fixture",
                null!,
                "test-env-local",
                "synthetic-dataset",
                "1032 tests",
                "release-manifest-stub",
                new FixedTimeProvider(FixedTime)));

    [Fact]
    public void BuilderShouldBeFullyDeterministicWithSameInputs()
    {
        ReleaseConformanceArtifactV1 first = BuildFromCoreFixture(FixedTime);
        ReleaseConformanceArtifactV1 second = BuildFromCoreFixture(FixedTime);

        string firstJson = JsonSerializer.Serialize(first, WebOptions);
        string secondJson = JsonSerializer.Serialize(second, WebOptions);

        firstJson.ShouldBe(secondJson);
    }

    /// <summary>Validates private disk output against the immutable committed delivery.</summary>
    [Fact]
    public void GenerateAndSaveFixtureArtifactFile()
    {
        const string file = "release-conformance-artifact-v1-fixture.json";
        const string digest = "782e747fb586407a4772bb1682a25663901b133267f1b92369d553767413ca15";
        string root = RepositoryLocator.FindRepositoryRoot();
        ValidateDelivery(Path.Combine(root, "docs", "release-evidence", file), root, digest);
        DirectoryInfo scratch = ReleaseEvidenceArtifactCollection.CreateScratchDirectory();
        try
        {
            string output = Path.Combine(scratch.FullName, file);
            byte[] generated = JsonSerializer.SerializeToUtf8Bytes(BuildFromCoreFixture(), new JsonSerializerOptions(WebOptions) { WriteIndented = true, NewLine = "\n" });
            File.WriteAllBytes(output, generated);
            ValidateDelivery(output, scratch.FullName, digest);
            var invalid = System.Text.Json.Nodes.JsonNode.Parse(generated)!;
            invalid["buildHash"] = "";
            byte[] corrupt = JsonSerializer.SerializeToUtf8Bytes(invalid);
            File.WriteAllBytes(output, corrupt);
            Should.Throw<ArgumentException>(() => ValidateDelivery(output, scratch.FullName, EvidenceManifest.HashBytes(corrupt)));
            Should.Throw<ShouldAssertException>(() => ValidateDelivery(output, scratch.FullName, digest));
            File.Delete(output);
            Should.Throw<FileNotFoundException>(() => ValidateDelivery(output, scratch.FullName, digest));
        }
        finally
        {
            scratch.Delete(true);
        }
    }

    private static void ValidateDelivery(string path, string root, string digest)
    {
        byte[] bytes = RepositoryLocator.ReadAllBytes(path, root);
        EvidenceManifest.HashBytes(bytes).ShouldBe(digest);
        var parsed = JsonSerializer.Deserialize<ReleaseConformanceArtifactV1>(bytes, WebOptions);
        parsed.ShouldNotBeNull();
        ReleaseConformanceArtifactV1.ValidateArtifact(parsed).ShouldBeEmpty();
    }

    [Fact]
    public void FixtureArtifactRoundTripsInMemory()
    {
        ReleaseConformanceArtifactV1 artifact = BuildFromCoreFixture();
        string json = JsonSerializer.Serialize(artifact, new JsonSerializerOptions(WebOptions) { WriteIndented = true, NewLine = "\n" });
        ReleaseConformanceArtifactV1? parsed = JsonSerializer.Deserialize<ReleaseConformanceArtifactV1>(json, WebOptions);
        parsed.ShouldNotBeNull();
        IReadOnlyList<string> errors = ReleaseConformanceArtifactV1.ValidateArtifact(parsed!);
        errors.ShouldBeEmpty();
    }

    /// <summary>
    /// Simple test-time <see cref="TimeProvider"/> that always returns a fixed time.
    /// </summary>
    private sealed class FixedTimeProvider(DateTimeOffset time) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => time;
    }
}
