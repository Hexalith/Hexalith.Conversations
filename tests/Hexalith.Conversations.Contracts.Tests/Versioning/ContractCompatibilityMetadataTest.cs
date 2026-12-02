// <copyright file="ContractCompatibilityMetadataTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Reflection;
using System.Text.Json;

using Hexalith.Conversations.Client;
using Hexalith.Conversations.Contracts.Errors;
using Hexalith.Conversations.Contracts.Versioning;

using Shouldly;

using Xunit;

namespace Hexalith.Conversations.Contracts.Tests.Versioning;

/// <summary>
/// Verifies adopter-facing contract compatibility metadata and safe version checks.
/// </summary>
public sealed class ContractCompatibilityMetadataTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void CurrentCompatibilityMetadataShouldExposeSupportedPackageAndContractVersions()
    {
        ContractCompatibilityMetadata metadata = ConversationContractCompatibility.Current;
        string? informationalVersion = typeof(ConversationContractCompatibility)
            .Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        string expectedVersion = ConversationContractCompatibility.ResolveActivePackageVersion(informationalVersion);

        metadata.SchemaVersion.ShouldBe(SchemaVersion.Current);
        metadata.Status.ShouldBe(ContractCompatibilityStatus.Supported);
        metadata.CommandContracts.ContractName.ShouldBe("commands");
        metadata.ProjectionContracts.ContractName.ShouldBe("projections");
        metadata.EventContracts.ContractName.ShouldBe("events");
        metadata.CommandContracts.ActiveSchemaVersion.ShouldBe(SchemaVersion.Current);
        metadata.ProjectionContracts.ActiveSchemaVersion.ShouldBe(SchemaVersion.Current);
        metadata.EventContracts.ActiveSchemaVersion.ShouldBe(SchemaVersion.Current);
        metadata.ContractsPackage.PackageId.ShouldBe("Hexalith.Conversations.Contracts");
        metadata.ClientPackage.PackageId.ShouldBe("Hexalith.Conversations.Client");
        metadata.ContractsPackage.Version.ShouldBe(expectedVersion);
        metadata.ClientPackage.Version.ShouldBe(expectedVersion);
        metadata.Remediations.ShouldBeEmpty();
        foreach (Assembly assembly in new[] { typeof(ConversationContractCompatibility).Assembly, typeof(ClientAssemblyMarker).Assembly })
        {
            string stamp = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
            Version releaseVersion = Version.Parse(stamp.Split('-', '+')[0] + ".0");
            assembly.GetName().Version.ShouldBe(releaseVersion);
            assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()!.Version.ShouldBe(releaseVersion.ToString());
        }
    }

    [Theory]
    [InlineData("2.0.0", "2.0.0")]
    [InlineData("2.0.1", "2.0.1")]
    [InlineData("2.1.0", "2.1.0")]
    [InlineData("2.1.0+abc123", "2.1.0")]
    [InlineData("2.3.0+sha.456", "2.3.0")]
    [InlineData("2.99.99+build.1", "2.99.99")]
    [InlineData(null, "2.3.0")]
    [InlineData("", "2.3.0")]
    [InlineData("1.0.0", "2.3.0")]
    [InlineData("1.0.1", "2.3.0")]
    [InlineData("1.0.0+localsha", "2.3.0")]
    [InlineData("1.6.0", "2.3.0")]
    [InlineData("1.6.0+abc", "2.3.0")]
    [InlineData("0.9.0", "2.3.0")]
    [InlineData("3.0.0", "2.3.0")]
    [InlineData("3.0.1", "2.3.0")]
    [InlineData("2.0.0-alpha.1", "2.3.0")]
    [InlineData("2.2.4-story93.1+sha", "2.3.0")]
    [InlineData("02.0.0", "2.3.0")]
    [InlineData("latest", "2.3.0")]
    public void ResolveActivePackageVersionShouldUseSupportedStampedVersionOrFallback(
        string? informationalVersion,
        string expected)
    {
        ConversationContractCompatibility.ResolveActivePackageVersion(informationalVersion)
            .ShouldBe(expected);
        ConversationContractCompatibility.ResolveActivePackageVersion(informationalVersion, "Hexalith.Conversations.Client")
            .ShouldBe(expected);
    }

    [Fact]
    public void ContractVersionInfoShouldRejectNullCompatibilityStatus()
        => Should.Throw<ArgumentNullException>(() => new ContractVersionInfo(
            "commands",
            SchemaVersion.Current,
            SchemaVersion.Current)
        {
            Status = null!,
        });

    [Fact]
    public void CompatibilityMetadataShouldRejectStatusRemediationMismatches()
    {
        ContractCompatibilityRemediation remediation = new(
            "upgrade-to-active-v1",
            new Uri("https://docs.hexalith.local/conversations/contracts/v1/compatibility"));

        Should.Throw<ArgumentException>(() => new ContractCompatibilityMetadata(
            SchemaVersion.Current,
            ContractCompatibilityStatus.Supported,
            ConversationContractCompatibility.Current.CommandContracts,
            ConversationContractCompatibility.Current.ProjectionContracts,
            ConversationContractCompatibility.Current.EventContracts,
            ConversationContractCompatibility.Current.ContractsPackage,
            ConversationContractCompatibility.Current.ClientPackage,
            [remediation]));

        Should.Throw<ArgumentException>(() => new ContractCompatibilityMetadata(
            SchemaVersion.Current,
            ContractCompatibilityStatus.Unsupported,
            ConversationContractCompatibility.Current.CommandContracts,
            ConversationContractCompatibility.Current.ProjectionContracts,
            ConversationContractCompatibility.Current.EventContracts,
            ConversationContractCompatibility.Current.ContractsPackage,
            ConversationContractCompatibility.Current.ClientPackage,
            []));
    }

    [Fact]
    public void CompatibilityResultShouldRejectUnsafeStatusRemediationAndErrorCombinations()
    {
        ContractCompatibilityRemediation remediation = new(
            "use-supported-v1-package",
            new Uri("https://docs.hexalith.local/conversations/contracts/v1/compatibility"));
        ConversationError error = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(CommandSchemaVersion: "2")).Error!;

        Should.Throw<ArgumentException>(() => new ContractCompatibilityResult(
            SchemaVersion.Current,
            ContractCompatibilityStatus.Supported,
            ConversationContractCompatibility.Current,
            [remediation]));

        Should.Throw<ArgumentException>(() => new ContractCompatibilityResult(
            SchemaVersion.Current,
            ContractCompatibilityStatus.Unsupported,
            ConversationContractCompatibility.Current,
            []));

        Should.Throw<ArgumentException>(() => new ContractCompatibilityResult(
            SchemaVersion.Current,
            ContractCompatibilityStatus.Unsupported,
            ConversationContractCompatibility.Current,
            [remediation]));

        Should.Throw<ArgumentException>(() => new ContractCompatibilityResult(
            SchemaVersion.Current,
            ContractCompatibilityStatus.Deprecated,
            ConversationContractCompatibility.Current,
            [remediation],
            error));
    }

    [Fact]
    public void CompatibilityResultShouldSnapshotRemediationInput()
    {
        ContractCompatibilityRemediation remediation = new(
            "upgrade-to-active-v1",
            new Uri("https://docs.hexalith.local/conversations/contracts/v1/compatibility"));
        List<ContractCompatibilityRemediation> input = [remediation];

        ContractCompatibilityResult result = new(
            SchemaVersion.Current,
            ContractCompatibilityStatus.Deprecated,
            ConversationContractCompatibility.Current,
            input);

        input.Clear();

        result.Remediations.ShouldHaveSingleItem();
    }

    [Fact]
    public void CompatibilityStatusShouldSerializeAsClosedVocabulary()
    {
        JsonSerializer.Serialize(ContractCompatibilityStatus.Supported, Options).ShouldBe("\"supported\"");
        JsonSerializer.Serialize(ContractCompatibilityStatus.Deprecated, Options).ShouldBe("\"deprecated\"");
        JsonSerializer.Serialize(ContractCompatibilityStatus.Unsupported, Options).ShouldBe("\"unsupported\"");
        JsonSerializer.Serialize(ContractCompatibilityStatus.Invalid, Options).ShouldBe("\"invalid\"");

        JsonSerializer.Deserialize<ContractCompatibilityStatus>("\"supported\"", Options)
            .ShouldBe(ContractCompatibilityStatus.Supported);
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<ContractCompatibilityStatus>("\"SUPPORTED\"", Options));
    }

    [Fact]
    public void CurrentVersionsShouldEvaluateAsSupported()
    {
        ContractCompatibilityMetadata active = ConversationContractCompatibility.Current;
        ContractCompatibilityResult result = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            CommandSchemaVersion: "1",
            ProjectionSchemaVersion: "1",
            EventSchemaVersion: "1",
            ContractsPackageVersion: active.ContractsPackage.Version,
            ClientPackageVersion: active.ClientPackage.Version));

        result.Status.ShouldBe(ContractCompatibilityStatus.Supported);
        result.Error.ShouldBeNull();
        result.Remediations.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("2.0.0")]
    [InlineData("2.0.1")]
    [InlineData("2.1.0")]
    [InlineData("2.3.0")]
    [InlineData("2.99.99")]
    [InlineData("2.3.0+abc")]
    [InlineData("2.1.0+build.001")]
    public void SupportedStableV1PackageBoundsShouldEvaluateAsSupported(string packageVersion)
    {
        ContractCompatibilityResult both = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            CommandSchemaVersion: "1",
            ProjectionSchemaVersion: "1",
            EventSchemaVersion: "1",
            ContractsPackageVersion: packageVersion,
            ClientPackageVersion: packageVersion));
        ContractCompatibilityResult contractsOnly = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            ContractsPackageVersion: packageVersion));
        ContractCompatibilityResult clientOnly = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            ClientPackageVersion: packageVersion));

        foreach (ContractCompatibilityResult result in new[] { both, contractsOnly, clientOnly })
        {
            result.Status.ShouldBe(ContractCompatibilityStatus.Supported);
            result.Error.ShouldBeNull();
            result.Remediations.ShouldBeEmpty();
        }
    }

    [Fact]
    public void Audited210WireV1ShouldEvaluateAsSupported()
    {
        ContractCompatibilityResult result = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            CommandSchemaVersion: "1",
            ProjectionSchemaVersion: "1",
            EventSchemaVersion: "1",
            ContractsPackageVersion: "2.1.0",
            ClientPackageVersion: "2.1.0"));

        result.Status.ShouldBe(ContractCompatibilityStatus.Supported);
        result.Error.ShouldBeNull();
        result.Remediations.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("1.0.0")]
    [InlineData("1.0.1")]
    [InlineData("1.6.0")]
    [InlineData("1.99.99")]
    [InlineData("1.6.0+abc")]
    public void DeprecatedPackageVersionsShouldReturnSafeRemediation(string packageVersion)
    {
        ContractCompatibilityResult both = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            CommandSchemaVersion: "1",
            ProjectionSchemaVersion: "1",
            EventSchemaVersion: "1",
            ContractsPackageVersion: packageVersion,
            ClientPackageVersion: packageVersion));
        ContractCompatibilityResult contractsOnly = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            ContractsPackageVersion: packageVersion));
        ContractCompatibilityResult clientOnly = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            ClientPackageVersion: packageVersion));

        foreach (ContractCompatibilityResult result in new[] { both, contractsOnly, clientOnly })
        {
            result.Status.ShouldBe(ContractCompatibilityStatus.Deprecated);
            result.Error.ShouldBeNull();
            result.Remediations.Select(r => r.GuidanceCode).ShouldContain("upgrade-to-active-v1");
            result.Remediations.All(r => r.DocumentationUri.IsAbsoluteUri).ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData("command")]
    [InlineData("projection")]
    [InlineData("event")]
    public void UnsupportedSchemaVersionsShouldReturnTypedCompatibilityResult(string surface)
    {
        ContractCompatibilityRequest request = surface switch
        {
            "command" => new ContractCompatibilityRequest(
                CommandSchemaVersion: "2",
                ContractsPackageVersion: "2.3.0",
                ClientPackageVersion: "2.3.0"),
            "projection" => new ContractCompatibilityRequest(
                ProjectionSchemaVersion: "2",
                ContractsPackageVersion: "2.3.0",
                ClientPackageVersion: "2.3.0"),
            _ => new ContractCompatibilityRequest(
                EventSchemaVersion: "2",
                ContractsPackageVersion: "2.3.0",
                ClientPackageVersion: "2.3.0"),
        };
        string expectedField = surface + "SchemaVersion";

        ContractCompatibilityResult result = ConversationContractCompatibility.Evaluate(request);

        result.Status.ShouldBe(ContractCompatibilityStatus.Unsupported);
        result.Error.ShouldNotBeNull();
        result.Error.Code.ShouldBe(ConversationErrorCode.SchemaVersionUnsupported);
        result.Error.Category.ShouldBe(ConversationErrorCategory.Versioning);
        result.Error.ClientAction.ShouldBe(ConversationErrorClientAction.UseSupportedVersion);
        result.Error.SafeFieldDiagnostics.ShouldNotBeNull();
        result.Error.SafeFieldDiagnostics.Keys.ShouldBe([expectedField]);
        result.Error.SafeFieldDiagnostics[expectedField].ShouldBe("unsupported_schema_version");
        AssertInputIsAbsent(result.Error, "2");
        result.Error.DeveloperGuidance.ShouldBe("Use the active v1 contracts package and client package.");
        result.Remediations.Select(r => r.GuidanceCode).ShouldContain("use-supported-v1-package");
    }

    [Theory]
    [InlineData("0.9.0")]
    [InlineData("0.99.99")]
    [InlineData("3.0.0")]
    [InlineData("3.0.1")]
    [InlineData("3.1.0")]
    [InlineData("2.0.0-alpha.1")]
    [InlineData("2.2.4-story93.1")]
    [InlineData("2.3.1-preview.1")]
    [InlineData("1.5.0-rc.1")]
    [InlineData("2.3.0-rc.1+sha")]
    public void UnsupportedAndPreReleasePackageVersionsShouldReturnTypedCompatibilityResult(string packageVersion)
    {
        ContractCompatibilityResult both = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            CommandSchemaVersion: "1",
            ProjectionSchemaVersion: "1",
            EventSchemaVersion: "1",
            ContractsPackageVersion: packageVersion,
            ClientPackageVersion: packageVersion));

        both.Status.ShouldBe(ContractCompatibilityStatus.Unsupported);
        both.Error.ShouldNotBeNull();
        both.Error.Code.ShouldBe(ConversationErrorCode.SchemaVersionUnsupported);
        both.Error.Category.ShouldBe(ConversationErrorCategory.Versioning);
        both.Error.ClientAction.ShouldBe(ConversationErrorClientAction.UseSupportedVersion);
        both.Error.SafeFieldDiagnostics.ShouldNotBeNull();
        both.Error.SafeFieldDiagnostics.Keys.ShouldBe(["contractsPackageVersion", "clientPackageVersion"], ignoreOrder: true);
        both.Error.SafeFieldDiagnostics["contractsPackageVersion"].ShouldBe("unsupported_package_version");
        both.Error.SafeFieldDiagnostics["clientPackageVersion"].ShouldBe("unsupported_package_version");
        AssertInputIsAbsent(both.Error, packageVersion);
        both.Remediations.Select(r => r.GuidanceCode).ShouldContain("use-supported-v1-package");

        ContractCompatibilityResult contractsOnly = ConversationContractCompatibility.Evaluate(
            new ContractCompatibilityRequest(ContractsPackageVersion: packageVersion));
        contractsOnly.Status.ShouldBe(ContractCompatibilityStatus.Unsupported);
        contractsOnly.Error!.SafeFieldDiagnostics!.Keys.ShouldBe(["contractsPackageVersion"]);
        contractsOnly.Error.SafeFieldDiagnostics["contractsPackageVersion"].ShouldBe("unsupported_package_version");
        AssertInputIsAbsent(contractsOnly.Error, packageVersion);

        ContractCompatibilityResult clientOnly = ConversationContractCompatibility.Evaluate(
            new ContractCompatibilityRequest(ClientPackageVersion: packageVersion));
        clientOnly.Status.ShouldBe(ContractCompatibilityStatus.Unsupported);
        clientOnly.Error!.SafeFieldDiagnostics!.Keys.ShouldBe(["clientPackageVersion"]);
        clientOnly.Error.SafeFieldDiagnostics["clientPackageVersion"].ShouldBe("unsupported_package_version");
        AssertInputIsAbsent(clientOnly.Error, packageVersion);
    }

    [Fact]
    public void MixedSeverityInputsShouldSelectHighestSeverityAndReportFailingFieldsOnly()
    {
        ContractCompatibilityResult deprecated = ConversationContractCompatibility.Evaluate(
            new ContractCompatibilityRequest(ContractsPackageVersion: "2.3.0", ClientPackageVersion: "1.6.0"));
        deprecated.Status.ShouldBe(ContractCompatibilityStatus.Deprecated);
        deprecated.Error.ShouldBeNull();
        deprecated.Remediations.Select(r => r.GuidanceCode).ShouldContain("upgrade-to-active-v1");

        ContractCompatibilityResult unsupported = ConversationContractCompatibility.Evaluate(
            new ContractCompatibilityRequest(ContractsPackageVersion: "2.3.0", ClientPackageVersion: "3.0.0"));
        unsupported.Status.ShouldBe(ContractCompatibilityStatus.Unsupported);
        unsupported.Error.ShouldNotBeNull();
        unsupported.Error.SafeFieldDiagnostics!.Keys.ShouldBe(["clientPackageVersion"]);
        unsupported.Error.SafeFieldDiagnostics["clientPackageVersion"].ShouldBe("unsupported_package_version");

        ContractCompatibilityResult unsupportedOverDeprecated = ConversationContractCompatibility.Evaluate(
            new ContractCompatibilityRequest(ContractsPackageVersion: "1.6.0", ClientPackageVersion: "3.0.0"));
        unsupportedOverDeprecated.Status.ShouldBe(ContractCompatibilityStatus.Unsupported);
        unsupportedOverDeprecated.Error.ShouldNotBeNull();
        unsupportedOverDeprecated.Error.SafeFieldDiagnostics!["contractsPackageVersion"].ShouldBe("deprecated_package_version");
        unsupportedOverDeprecated.Error.SafeFieldDiagnostics["clientPackageVersion"].ShouldBe("unsupported_package_version");

        ContractCompatibilityResult invalid = ConversationContractCompatibility.Evaluate(
            new ContractCompatibilityRequest(ContractsPackageVersion: "2.3.0", ClientPackageVersion: "latest"));
        invalid.Status.ShouldBe(ContractCompatibilityStatus.Invalid);
        invalid.Error.ShouldNotBeNull();
        invalid.Error.SafeFieldDiagnostics!.Keys.ShouldBe(["clientPackageVersion"]);
        invalid.Error.SafeFieldDiagnostics["clientPackageVersion"].ShouldBe("invalid_semantic_version_required");

        ContractCompatibilityResult invalidOverUnsupported = ConversationContractCompatibility.Evaluate(
            new ContractCompatibilityRequest(ContractsPackageVersion: "3.0.0", ClientPackageVersion: "02.0.0"));
        invalidOverUnsupported.Status.ShouldBe(ContractCompatibilityStatus.Invalid);
        invalidOverUnsupported.Error.ShouldNotBeNull();
        invalidOverUnsupported.Error.SafeFieldDiagnostics!["contractsPackageVersion"].ShouldBe("unsupported_package_version");
        invalidOverUnsupported.Error.SafeFieldDiagnostics["clientPackageVersion"].ShouldBe("invalid_semantic_version_required");
        invalidOverUnsupported.Remediations.Select(r => r.GuidanceCode).ShouldContain("send-semantic-package-version");
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.0")]
    [InlineData("latest")]
    public void MalformedSchemaVersionsShouldReturnInvalidCompatibilityResult(string requestedVersion)
    {
        ContractCompatibilityResult result = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            EventSchemaVersion: requestedVersion));

        result.Status.ShouldBe(ContractCompatibilityStatus.Invalid);
        result.Error.ShouldNotBeNull();
        result.Error.Code.ShouldBe(ConversationErrorCode.SchemaVersionUnsupported);
        result.Error.SafeFieldDiagnostics.ShouldNotBeNull();
        result.Error.SafeFieldDiagnostics.Keys.ShouldBe(["eventSchemaVersion"]);
        result.Error.SafeFieldDiagnostics["eventSchemaVersion"].ShouldBe("invalid_positive_integer_required");
        AssertInputIsAbsent(result.Error, requestedVersion);
        result.Remediations.Select(r => r.GuidanceCode).ShouldContain("send-positive-integer-schema-version");
    }

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("1.0")]
    [InlineData("latest")]
    [InlineData("02.0.0")]
    [InlineData("2.01.0")]
    [InlineData("2.0.01")]
    [InlineData("99999999999999999999.0.0")]
    [InlineData("2.99999999999999999999.0")]
    [InlineData("2.0.99999999999999999999")]
    [InlineData("2.0.0-01")]
    [InlineData("2.0.0-alpha.")]
    [InlineData("2.0.0+")]
    [InlineData("2.0.0-")]
    [InlineData("2.0.0\n")]
    public void MalformedPackageVersionsShouldReturnInvalidCompatibilityResult(string requestedVersion)
    {
        ContractCompatibilityResult result = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            ContractsPackageVersion: requestedVersion));

        result.Status.ShouldBe(ContractCompatibilityStatus.Invalid);
        result.Error.ShouldNotBeNull();
        result.Error.Code.ShouldBe(ConversationErrorCode.SchemaVersionUnsupported);
        result.Error.SafeFieldDiagnostics.ShouldNotBeNull();
        result.Error.SafeFieldDiagnostics.Keys.ShouldBe(["contractsPackageVersion"]);
        result.Error.SafeFieldDiagnostics["contractsPackageVersion"].ShouldBe("invalid_semantic_version_required");
        AssertInputIsAbsent(result.Error, requestedVersion);
        result.Remediations.ShouldNotBeEmpty();
        result.Remediations.Select(r => r.GuidanceCode).ShouldContain("send-semantic-package-version");
        result.Remediations.All(r => r.DocumentationUri.IsAbsoluteUri).ShouldBeTrue();

        Should.Throw<ArgumentException>(() => new ContractPackageVersionInfo("Hexalith.Conversations.Contracts", requestedVersion));
    }

    [Fact]
    public void SemanticVersionParserShouldFollowSemVer200PrecedenceAndMetadataRules()
    {
        ConversationContractCompatibility.TryParseSemanticVersion("2.3.0+abc", out var withMeta).ShouldBeTrue();
        ConversationContractCompatibility.TryParseSemanticVersion("2.3.0", out var plain).ShouldBeTrue();
        withMeta.ShouldBe(plain);
        withMeta.NormalizedWithoutMetadata.ShouldBe("2.3.0");

        ConversationContractCompatibility.TryParseSemanticVersion("2.3.0-rc.1+sha", out var preRelease).ShouldBeTrue();
        preRelease.IsPreRelease.ShouldBeTrue();
        preRelease.CompareTo(plain).ShouldBeLessThan(0);

        ConversationContractCompatibility.TryParseSemanticVersion("2.3.1", out var nextPatch).ShouldBeTrue();
        nextPatch.CompareTo(plain).ShouldBeGreaterThan(0);
        plain.CompareTo(nextPatch).ShouldBeLessThan(0);

        new ContractPackageVersionInfo("Hexalith.Conversations.Contracts", "2.3.0-rc.1+sha").Version.ShouldBe("2.3.0-rc.1+sha");
    }

    [Fact]
    public void AdditiveCompatibilityMetadataFieldsShouldBeIgnoredByContractDeserialization()
    {
        string json = """
            {
              "schemaVersion": 1,
              "status": "supported",
              "commandContracts": {
                "contractName": "commands",
                "activeSchemaVersion": 1,
                "minimumSupportedSchemaVersion": 1,
                "status": "supported"
              },
              "projectionContracts": {
                "contractName": "projections",
                "activeSchemaVersion": 1,
                "minimumSupportedSchemaVersion": 1,
                "status": "supported"
              },
              "eventContracts": {
                "contractName": "events",
                "activeSchemaVersion": 1,
                "minimumSupportedSchemaVersion": 1,
                "status": "supported"
              },
              "contractsPackage": {
                "packageId": "Hexalith.Conversations.Contracts",
                "version": "1.0.0"
              },
              "clientPackage": {
                "packageId": "Hexalith.Conversations.Client",
                "version": "1.0.0"
              },
              "remediations": [],
              "additiveV1Field": "ignored"
            }
            """;

        ContractCompatibilityMetadata? metadata = JsonSerializer.Deserialize<ContractCompatibilityMetadata>(json, Options);

        metadata.ShouldNotBeNull();
        metadata.Status.ShouldBe(ContractCompatibilityStatus.Supported);
        metadata.ContractsPackage.PackageId.ShouldBe("Hexalith.Conversations.Contracts");
    }

    [Fact]
    public void CompatibilityMetadataJsonShouldRemainContentSafe()
    {
        ContractCompatibilityResult result = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(
            CommandSchemaVersion: "2",
            ContractsPackageVersion: "3.0.0"));

        string json = JsonSerializer.Serialize(result, Options);

        string[] forbiddenFragments =
        [
            "EventStore",
            "stream",
            "snapshot",
            "envelope",
            "SignalR",
            "subscription",
            "server route",
            "displayName",
            "email",
            "phone",
            "provider payload",
            "raw exception",
            "D:\\",
            "C:\\",
        ];

        foreach (string forbidden in forbiddenFragments)
        {
            json.ShouldNotContain(forbidden, Case.Insensitive);
        }
    }

    private static void AssertInputIsAbsent(ConversationError error, string rawInput)
    {
        error.SafeFieldDiagnostics!.Values.ShouldNotContain(rawInput);
        if (rawInput.Length > 0)
        {
            error.SafeFieldDiagnostics.Values.ShouldAllBe(value => !value.Contains(rawInput, StringComparison.Ordinal));
            error.SafeMessage.ShouldNotBeNull().ShouldNotContain(rawInput);
            error.DeveloperGuidance.ShouldNotBeNull().ShouldNotContain(rawInput);
        }
    }
}
