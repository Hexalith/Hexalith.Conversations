// <copyright file="PublicContractShapeSnapshotGenerationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Reflection;
using System.Reflection.Emit;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

using Hexalith.Conversations.Contracts.Conformance;

using Shouldly;

using Xunit;

using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Story 1.1 (AC2) — captures the deterministic, diffable public contract-shape snapshot of the
/// <c>Hexalith.Conversations.Contracts</c> assembly and writes it to <c>docs/release-evidence/</c>.
/// </summary>
/// <remarks>
/// This mirrors <see cref="ReleaseConformanceArtifactGenerationTest"/>: reflect the exported public surface,
/// emit a stably-ordered JSON artifact, then re-read and re-validate it in the same pass so the committed file
/// is always a faithful round-trip. Story 5.1 re-runs this generator and diffs its output byte-for-byte against
/// the committed baseline; non-determinism here would manifest as false contract drift, so ordering is enforced
/// everywhere (types sorted by namespace then name; every member collection sorted by a stable signature key).
/// </remarks>
[Collection(ReleaseEvidenceArtifactCollection.Name)]
public sealed class PublicContractShapeSnapshotGenerationTest
{
    private const string ContractsAssemblyName = "Hexalith.Conversations.Contracts";
    private const string ContractsNamespacePrefix = "Hexalith.Conversations.Contracts";

    private static readonly JsonSerializerOptions SnapshotOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,

        // Generic type names (`IReadOnlyList<T>`) are pervasive here; relaxed encoding keeps the committed
        // evidence human-readable without affecting determinism (the encoder output is itself deterministic).
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // Object/record auto-generated members that obscure real contract-shape diffs. Deterministic but pure noise.
    private static readonly HashSet<string> SuppressedMethodNames =
    [
        "ToString",
        "GetHashCode",
        "Equals",
        "GetType",
    ];

    // The six release-gate behavior areas AC2 requires the snapshot to provably cover, each mapped to the
    // public Contracts namespaces/types that back its adopter-facing envelope (Dev Notes mapping).
    private static readonly ReleaseGateAreaCoverage[] ReleaseGateAreas =
    [
        new(
            "tenant-isolation",
            ["Hexalith.Conversations.Contracts.Identifiers", "Hexalith.Conversations.Contracts.Errors"],
            "TenantId plus tenant-scoped command/query fields and tenant-denial error codes."),
        new(
            "governance-audit",
            ["Hexalith.Conversations.Contracts.Governance"],
            "Governance commands/results and audit evidence envelopes."),
        new(
            "idempotency",
            ["Hexalith.Conversations.Contracts.Commands", "Hexalith.Conversations.Contracts.Results"],
            "Command metadata, command-accepted results, and idempotency error codes."),
        new(
            "redaction",
            ["Hexalith.Conversations.Contracts.Events", "Hexalith.Conversations.Contracts.Governance"],
            "Redaction domain events plus redaction command/result and projection envelopes."),
        new(
            "projection-freshness",
            ["Hexalith.Conversations.Contracts.Projections", "Hexalith.Conversations.Contracts.TrustStates"],
            "Projection freshness shapes and projection trust state."),
        new(
            "contract-validation",
            ["Hexalith.Conversations.Contracts.Versioning", "Hexalith.Conversations.Contracts.Conformance", "Hexalith.Conversations.Contracts.Errors"],
            "Schema versioning, conformance contract types, and the closed error-code vocabulary."),
    ];

    [Fact]
    public void SnapshotShouldCaptureExportedPublicTypesDeterministically()
    {
        PublicContractShapeSnapshotV1 first = BuildSnapshot();
        PublicContractShapeSnapshotV1 second = BuildSnapshot();

        first.Types.ShouldNotBeEmpty();
        JsonSerializer.Serialize(first, SnapshotOptions)
            .ShouldBe(JsonSerializer.Serialize(second, SnapshotOptions));
    }

    [Fact]
    public void CurrentSnapshotShouldMatchCommittedBaselineWithoutWriting()
    {
        string root = FindRepositoryRoot();
        string baselinePath = Path.Combine(root, "docs", "release-evidence", "public-contract-shape-bounded-read-v4.json");
        string committedBaseline = RepositoryLocator.ReadAllText(baselinePath);
        var baseline = JsonSerializer.Deserialize<PublicContractShapeSnapshotV1>(committedBaseline, SnapshotOptions)!;
        JsonSerializer.Serialize(baseline, SnapshotOptions).ShouldBe(committedBaseline,
            "Every baseline field must round-trip exactly before normalizing legacy parameter type names.");
        string currentSnapshot = JsonSerializer.Serialize(BuildSnapshot(), SnapshotOptions);

        currentSnapshot.ShouldBe(
            JsonSerializer.Serialize(NormalizeLegacyParameterTypes(baseline), SnapshotOptions),
            "The full live public contract shape differs from the reviewed additive bounded-read successor. "
            + "Review the member-level diff and obtain explicit approval instead of regenerating the baseline.");
    }

    [Fact]
    public void CurrentSuccessorShouldPreserveEveryPriorTypeAndMemberOutsideTheApprovedAdditions()
    {
        string priorPath = Path.Combine(FindRepositoryRoot(), "docs", "release-evidence", "public-contract-shape-story-9.2-v2.json");
        var prior = NormalizeLegacyParameterTypes(JsonSerializer.Deserialize<PublicContractShapeSnapshotV1>(RepositoryLocator.ReadAllText(priorPath), SnapshotOptions)!);
        PublicContractShapeSnapshotV1 current = BuildSnapshot();
        string[] addedTypes = ["ConversationAdvisoryMetadataResult", "ConversationResolutionMetadataResultV1", "ConversationResolutionMetadataV1",
            "ConversationResolutionScoringLabel", "GetConversationAdvisoryMetadataQuery", "GetConversationResolutionMetadataQuery"];
        string[] expandedTypes = ["CreateConversationCommand", "UpdateConversationMetadataCommand", "ConversationCreated", "ConversationMetadataUpdated"];
        var originalNames = prior.Types.Select(type => $"{type.Namespace}.{type.Name}").ToHashSet(StringComparer.Ordinal);
        current.Types.Where(type => !originalNames.Contains($"{type.Namespace}.{type.Name}"))
            .Select(type => $"{type.Namespace}.{type.Name}").Order(StringComparer.Ordinal)
            .ShouldBe(addedTypes.Select(name => $"Hexalith.Conversations.Contracts.Queries.{name}").Order(StringComparer.Ordinal));
        foreach (PublicTypeShape retained in prior.Types)
        {
            PublicTypeShape actual = current.Types.Single(type => type.Namespace == retained.Namespace && type.Name == retained.Name);
            if (expandedTypes.Contains(retained.Name, StringComparer.Ordinal))
            {
                actual.Properties!.Single(property => property.Name == "ResolutionScoringLabel").ShouldBe(new PropertyShape(
                    "ResolutionScoringLabel", "Hexalith.Conversations.Contracts.Queries.ConversationResolutionScoringLabel", true, true, false));
                actual = actual with { Properties = actual.Properties!.Where(property => property.Name != "ResolutionScoringLabel").ToArray() };
            }
            actual = WithoutApprovedBoundedReadMembers(actual);
            JsonSerializer.Serialize(actual, SnapshotOptions).ShouldBe(JsonSerializer.Serialize(retained, SnapshotOptions), retained.Name);
        }
        current.Types.Count.ShouldBe(prior.Types.Count + addedTypes.Length);
    }

    [Fact]
    public void BoundedReadSuccessorShouldPreserveV3ExceptExactlyFiveDescriptors()
    {
        AssertOnlyBoundedReadAdditions(ReadPriorBoundedReadSnapshot(), BuildSnapshot());
    }

    public static IEnumerable<object[]> BoundedReadDescriptorChanges()
    {
        foreach ((string type, string member) in new[]
        {
            ("ConversationDetailResult", "ReadPurpose"),
            ("GetConversationQuery", "AdvisoryMetadataOnly"),
            ("GetConversationQuery", "NativeMembershipOnly"),
        })
        {
            foreach (string change in new[] { "omitted", "name", "type", "read", "write", "static" })
                yield return [type, member, change];
        }
        foreach (string member in new[] { "NativeMembershipPurpose", "QueryType" })
        {
            foreach (string change in new[] { "omitted", "name", "type", "constant", "static" })
                yield return ["GetConversationQuery", member, change];
        }
    }

    [Theory]
    [MemberData(nameof(BoundedReadDescriptorChanges))]
    public void BoundedReadSuccessorShouldRejectOmittedOrChangedDescriptors(string typeName, string member, string change)
    {
        PublicContractShapeSnapshotV1 current = BuildSnapshot();
        PublicTypeShape original = current.Types.Single(type => type.Namespace == "Hexalith.Conversations.Contracts.Queries" && type.Name == typeName);
        bool isField = member is "NativeMembershipPurpose" or "QueryType";
        PublicTypeShape changed = isField ? original with
        {
            Fields = original.Fields!.Where(field => change != "omitted" || field.Name != member).Select(field => field.Name != member ? field : change switch
            {
                "name" => field with { Name = "Changed" + field.Name },
                "type" => field with { Type = "System.Object" },
                "constant" => field with { IsConstant = !field.IsConstant },
                "static" => field with { IsStatic = !field.IsStatic },
                _ => field,
            }).ToArray(),
        } : original with
        {
            Properties = original.Properties!.Where(property => change != "omitted" || property.Name != member).Select(property => property.Name != member ? property : change switch
            {
                "name" => property with { Name = "Changed" + property.Name },
                "type" => property with { Type = "System.Object" },
                "read" => property with { CanRead = !property.CanRead },
                "write" => property with { CanWrite = !property.CanWrite },
                "static" => property with { IsStatic = !property.IsStatic },
                _ => property,
            }).ToArray(),
        };
        PublicContractShapeSnapshotV1 tampered = ReplaceSnapshotType(current, original, changed);
        JsonSerializer.Serialize(tampered, SnapshotOptions).ShouldNotBe(JsonSerializer.Serialize(current, SnapshotOptions));
        Should.Throw<ShouldAssertException>(() => AssertOnlyBoundedReadAdditions(ReadPriorBoundedReadSnapshot(), tampered));
    }

    [Theory]
    [InlineData("extra-property")]
    [InlineData("extra-field")]
    [InlineData("extra-constructor")]
    [InlineData("extra-method")]
    [InlineData("duplicate-approved-property")]
    [InlineData("prior-property")]
    [InlineData("prior-constructor")]
    [InlineData("prior-method")]
    [InlineData("type-kind")]
    [InlineData("type-flag")]
    [InlineData("type-interface")]
    [InlineData("extra-type")]
    [InlineData("missing-type")]
    [InlineData("type-count")]
    [InlineData("header")]
    [InlineData("unrelated-type")]
    public void BoundedReadSuccessorShouldRejectEveryOtherSurfaceChange(string change)
    {
        PublicContractShapeSnapshotV1 current = BuildSnapshot();
        PublicTypeShape original = current.Types.Single(type => type.Namespace == "Hexalith.Conversations.Contracts.Queries" && type.Name == "ConversationDetailResult");
        PublicTypeShape changed = change switch
        {
            "extra-property" => original with { Properties = [.. original.Properties!, new("Unexpected", "System.String", true, true, false)] },
            "extra-field" => original with { Fields = [new("Unexpected", "System.String", true, true)] },
            "extra-constructor" => original with { Constructors = [.. original.Constructors!, new("(ctor)", null, [])] },
            "extra-method" => original with { Methods = [.. original.Methods!, new("Unexpected", "System.Void", [])] },
            "duplicate-approved-property" => original with { Properties = [.. original.Properties!, original.Properties!.Single(property => property.Name == "ReadPurpose")] },
            "prior-property" => original with { Properties = original.Properties!.Select(property => property.Name == "Details" ? property with { Type = "System.Object" } : property).ToArray() },
            "prior-constructor" => original with { Constructors = original.Constructors!.Select(method => method with { Parameters = method.Parameters.Select((parameter, index) => index == 0 ? parameter with { Type = "System.Object" } : parameter).ToArray() }).ToArray() },
            "prior-method" => original with { Methods = original.Methods!.Select(method => method.Name == "Deconstruct" ? method with { ReturnType = "System.Object" } : method).ToArray() },
            "type-kind" => original with { Kind = original.Kind == "class" ? "record" : "class" },
            "type-flag" => original with { IsSealed = !original.IsSealed },
            "type-interface" => original with { Interfaces = ["Changed.Interface"] },
            _ => original,
        };
        PublicContractShapeSnapshotV1 tampered = ReplaceSnapshotType(current, original, changed);
        if (change == "extra-type")
            tampered = current with { Types = [.. current.Types, original with { Name = "Unexpected" }], TypeCount = current.TypeCount + 1 };
        else if (change == "missing-type")
            tampered = current with { Types = current.Types.Where(type => type != original).ToArray(), TypeCount = current.TypeCount - 1 };
        else if (change == "type-count")
            tampered = current with { TypeCount = current.TypeCount + 1 };
        else if (change == "header")
            tampered = current with { Description = current.Description + " changed" };
        else if (change == "unrelated-type")
        {
            PublicTypeShape unrelated = current.Types.First(type => type.Namespace != "Hexalith.Conversations.Contracts.Queries");
            tampered = ReplaceSnapshotType(current, unrelated, unrelated with { IsAbstract = !unrelated.IsAbstract });
        }
        JsonSerializer.Serialize(tampered, SnapshotOptions).ShouldNotBe(JsonSerializer.Serialize(current, SnapshotOptions));
        Should.Throw<ShouldAssertException>(() => AssertOnlyBoundedReadAdditions(ReadPriorBoundedReadSnapshot(), tampered));
    }

    public static IEnumerable<object[]> FrozenApiArtifactCases()
    {
        yield return ["public-contract-shape-baseline-v1.json", "EBFC2F67E90ECC8A7734719C6E2673B6E8392AB2CAE9956A8E98B7BF769ACFCA"];
        yield return ["public-contract-shape-story-9.2-v2.json", "0160A2BE428C681D22C014AFA109FC80EB97706FE6F47367AC571B9A9A7595F8"];
        yield return ["public-contract-shape-story-6.4-v3.json", "EE61D0E210E5D43B9AE906E0ED422CD791D24722C5074C995BF14FEA3C5041EC"];
        yield return ["public-contract-shape-story-6.4-v3-review.json", "721EED2082089F61A7B4105BFBCA263FF9E3136180CA49C2703CE1F887127C62"];
    }

    [Theory]
    [MemberData(nameof(FrozenApiArtifactCases))]
    public void BoundedReadSuccessorShouldRetainEveryFrozenArtifactByte(string fileName, string expectedDigest)
    {
        AssertFrozenApiArtifact(RepositoryLocator.ReadAllBytes(Path.Combine(FindRepositoryRoot(), "docs", "release-evidence", fileName)), expectedDigest);
    }

    [Theory]
    [MemberData(nameof(FrozenApiArtifactCases))]
    public void FrozenApiArtifactGuardShouldRejectChangedBytes(string fileName, string expectedDigest)
    {
        byte[] changed = RepositoryLocator.ReadAllBytes(Path.Combine(FindRepositoryRoot(), "docs", "release-evidence", fileName));
        changed[changed.Length / 2] ^= 1;
        Should.Throw<ShouldAssertException>(() => AssertFrozenApiArtifact(changed, expectedDigest));
    }

    private static void AssertFrozenApiArtifact(byte[] bytes, string expectedDigest)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ShouldBe(expectedDigest);

    private static PublicContractShapeSnapshotV1 ReadPriorBoundedReadSnapshot()
        => NormalizeLegacyParameterTypes(JsonSerializer.Deserialize<PublicContractShapeSnapshotV1>(RepositoryLocator.ReadAllText(
            Path.Combine(FindRepositoryRoot(), "docs", "release-evidence", "public-contract-shape-story-6.4-v3.json")), SnapshotOptions)!);

    private static PublicContractShapeSnapshotV1 ReplaceSnapshotType(PublicContractShapeSnapshotV1 snapshot, PublicTypeShape original, PublicTypeShape changed)
        => snapshot with { Types = snapshot.Types.Select(type => type == original ? changed : type).ToArray() };

    private static void AssertOnlyBoundedReadAdditions(PublicContractShapeSnapshotV1 prior, PublicContractShapeSnapshotV1 current)
    {
        PublicContractShapeSnapshotV1 retained = current with { Types = current.Types.Select(WithoutApprovedBoundedReadMembers).ToArray() };
        JsonSerializer.Serialize(retained, SnapshotOptions).ShouldBe(JsonSerializer.Serialize(prior, SnapshotOptions),
            "Only the five explicitly approved complete bounded-read member descriptors may differ from v3.");
    }

    private static PublicTypeShape WithoutApprovedBoundedReadMembers(PublicTypeShape actual)
    {
        if (actual.Namespace == "Hexalith.Conversations.Contracts.Queries" && actual.Name == "ConversationDetailResult")
        {
            actual.Properties!.Count(property => property.Name == "ReadPurpose").ShouldBe(1);
            actual.Properties!.Single(property => property.Name == "ReadPurpose")
                .ShouldBe(new PropertyShape("ReadPurpose", "System.String", true, true, false));
            actual = actual with { Properties = actual.Properties!.Where(property => property.Name != "ReadPurpose").ToArray() };
        }
        if (actual.Namespace == "Hexalith.Conversations.Contracts.Queries" && actual.Name == "GetConversationQuery")
        {
            actual.Properties!.Count(property => property.Name == "AdvisoryMetadataOnly").ShouldBe(1);
            actual.Properties!.Count(property => property.Name == "NativeMembershipOnly").ShouldBe(1);
            actual.Properties!.Single(property => property.Name == "AdvisoryMetadataOnly")
                .ShouldBe(new PropertyShape("AdvisoryMetadataOnly", "System.Boolean", true, true, false));
            actual.Properties!.Single(property => property.Name == "NativeMembershipOnly")
                .ShouldBe(new PropertyShape("NativeMembershipOnly", "System.Boolean", true, true, false));
            actual.Fields.ShouldBe([
                new FieldShape("NativeMembershipPurpose", "System.String", true, true),
                new FieldShape("QueryType", "System.String", true, true)]);
            actual = actual with
            {
                Properties = actual.Properties!.Where(property => property.Name is not "AdvisoryMetadataOnly" and not "NativeMembershipOnly").ToArray(),
                Fields = null,
            };
        }
        return actual;
    }


    [Theory]
    [InlineData(typeof(long?), "System.Int64?&")]
    [InlineData(typeof(DateTimeOffset?), "System.DateTimeOffset?&")]
    [InlineData(typeof(TimeSpan?), "System.TimeSpan?&")]
    [InlineData(typeof(Uri), "System.Uri&")]
    [InlineData(typeof(IReadOnlyList<string>), "System.Collections.Generic.IReadOnlyList<System.String>&")]
    [InlineData(typeof(IReadOnlyDictionary<string, string>), "System.Collections.Generic.IReadOnlyDictionary<System.String, System.String>&")]
    [InlineData(typeof(long?[]), "System.Int64?[]&")]
    [InlineData(typeof(long[,]), "System.Int64[,]&")]
    public void ByReferenceTypeNamesShouldPreserveTheirSemanticElementShape(Type element, string expected)
    {
        FormatTypeName(element.MakeByRefType()).ShouldBe(expected);
    }

    [Theory]
    [InlineData("10.0.0.0")]
    [InlineData("11.0.0.0")]
    public void LegacyCoreLibraryVersionsShouldCompareAsTheSameParameterShape(string version)
    {
        string legacy = $"System.Nullable`1[[System.Int64, System.Private.CoreLib, Version={version}, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]&";
        NormalizeLegacyParameterType(legacy).ShouldBe(FormatTypeName(typeof(long?).MakeByRefType()));
        Type contracts = typeof(IReadOnlyList<ConformanceRunResultV1>).MakeByRefType();
        NormalizeLegacyParameterType(contracts.FullName!).ShouldBe(FormatTypeName(contracts));
    }

    [Fact]
    public void FrozenContractsIdentityShouldResolveByReferenceGenericParametersOnReleaseBuilds()
    {
        Type live = typeof(IReadOnlyList<ConformanceRunResultV1>).MakeByRefType();
        const string frozen = "Hexalith.Conversations.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";
        string legacy = live.FullName!.Replace(typeof(ConformanceRunResultV1).Assembly.FullName!, frozen, StringComparison.Ordinal);
        NormalizeLegacyParameterType(legacy).ShouldBe(FormatTypeName(live));
        string wrongToken = legacy.Replace("PublicKeyToken=null", "PublicKeyToken=0000000000000000", StringComparison.Ordinal);
        NormalizeLegacyParameterType(wrongToken).ShouldBe(wrongToken);
    }

    [Fact]
    public void LiveByReferenceTypesShouldPreserveForeignArgumentAssemblyIdentity()
    {
        AssemblyBuilder assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Foreign.ContractShapeControl"), AssemblyBuilderAccess.RunAndCollect);
        Type foreign = assembly.DefineDynamicModule("control")
            .DefineType(typeof(ConformanceRunResultV1).FullName!, TypeAttributes.Public).CreateType()!;
        foreign.FullName.ShouldBe(typeof(ConformanceRunResultV1).FullName);
        foreign.Assembly.ShouldNotBe(typeof(ConformanceRunResultV1).Assembly);
        Type[] genuineArguments = [typeof(ConformanceRunResultV1), typeof(ConformanceRunResultV1[]), typeof(IReadOnlyList<ConformanceRunResultV1>)];
        Type[] foreignArguments = [foreign, foreign.MakeArrayType(), typeof(IReadOnlyList<>).MakeGenericType(foreign)];
        for (int index = 0; index < genuineArguments.Length; index++)
        {
            Type genuine = typeof(IReadOnlyList<>).MakeGenericType(genuineArguments[index]).MakeByRefType();
            Type changed = typeof(IReadOnlyList<>).MakeGenericType(foreignArguments[index]).MakeByRefType();
            FormatTypeName(changed).ShouldNotBe(NormalizeLegacyParameterType(genuine.FullName!));
        }
    }

    [Theory]
    [InlineData(typeof(long?[]), "System.Int64?[]&")]
    [InlineData(typeof(long?[,]), "System.Int64?[,]&")]
    [InlineData(typeof(long?[][]), "System.Int64?[][]&")]
    [InlineData(typeof(IReadOnlyList<string>[]), "System.Collections.Generic.IReadOnlyList<System.String>[]&")]
    [InlineData(typeof(IReadOnlyList<string>[,]), "System.Collections.Generic.IReadOnlyList<System.String>[,]&")]
    public void LegacyByReferenceArraysShouldMatchLiveShapesWithoutLosingRank(Type element, string expected)
    {
        Type live = element.MakeByRefType();
        string legacy = live.FullName!.Replace(typeof(object).Assembly.FullName!,
            "System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e", StringComparison.Ordinal);
        FormatTypeName(live).ShouldBe(expected);
        NormalizeLegacyParameterType(legacy).ShouldBe(expected);
    }

    [Fact]
    public void NestedGenericByReferenceTypesShouldRetainDeclaringAndNestedNames()
    {
        Type keys = typeof(Dictionary<string, long>.KeyCollection).MakeByRefType();
        Type values = typeof(Dictionary<string, long>.ValueCollection).MakeByRefType();
        FormatTypeName(keys).ShouldBe("System.Collections.Generic.Dictionary<System.String, System.Int64>+KeyCollection&");
        FormatTypeName(values).ShouldBe("System.Collections.Generic.Dictionary<System.String, System.Int64>+ValueCollection&");
        FormatTypeName(keys).ShouldNotBe(FormatTypeName(values));
        NormalizeLegacyParameterType(keys.FullName!).ShouldBe(FormatTypeName(keys));
        NormalizeLegacyParameterType(values.FullName!).ShouldBe(FormatTypeName(values));
    }

    [Theory]
    [InlineData("invalid", "7cec85d7bea7798e")]
    [InlineData("65536.0.0.0", "7cec85d7bea7798e")]
    [InlineData("10.0.0.0", "not-hex")]
    public void MalformedLegacyAssemblyMetadataShouldRemainUnequal(string version, string token)
    {
        string legacy = $"System.Nullable`1[[System.Int64, System.Private.CoreLib, Version={version}, Culture=neutral, PublicKeyToken={token}]]&";
        NormalizeLegacyParameterType(legacy).ShouldBe(legacy);
        NormalizeLegacyParameterType(legacy).ShouldNotBe(FormatTypeName(typeof(long?).MakeByRefType()));
    }

    [Theory]
    [InlineData("element")]
    [InlineData("byref")]
    [InlineData("nullable")]
    [InlineData("name")]
    [InlineData("order")]
    [InlineData("generic-argument")]
    public void LegacyParameterComparisonShouldStillDetectContractDrift(string change)
    {
        const string legacy = "System.Nullable`1[[System.Int64, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]&";
        const string collection = "System.Collections.Generic.IReadOnlyList`1[[System.String, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]&";
        MethodShape baseline = new("Deconstruct", "System.Void", [new("count", legacy), new("labels", collection)]);
        ParameterShape first = baseline.Parameters[0];
        MethodShape changed = change switch
        {
            "element" => baseline with { Parameters = [first with { Type = legacy.Replace("System.Int64", "System.Int32", StringComparison.Ordinal) }, baseline.Parameters[1]] },
            "byref" => baseline with { Parameters = [first with { Type = legacy[..^1] }, baseline.Parameters[1]] },
            "nullable" => baseline with { Parameters = [first with { Type = "System.Int64&" }, baseline.Parameters[1]] },
            "name" => baseline with { Parameters = [first with { Name = "other" }, baseline.Parameters[1]] },
            "order" => baseline with { Parameters = baseline.Parameters.Reverse().ToArray() },
            _ => baseline with { Parameters = [first, baseline.Parameters[1] with { Type = collection.Replace("System.String", "System.Int64", StringComparison.Ordinal) }] },
        };
        JsonSerializer.Serialize(NormalizeLegacyMethodParameters(changed), SnapshotOptions)
            .ShouldNotBe(JsonSerializer.Serialize(NormalizeLegacyMethodParameters(baseline), SnapshotOptions));
    }

    [Theory]
    [InlineData("System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=0000000000000000")]
    [InlineData("System.Private.CoreLib, Version=10.0.0.0, Culture=fr, PublicKeyToken=7cec85d7bea7798e")]
    [InlineData("Other.Assembly, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e")]
    public void LegacyParameterNormalizationShouldRefuseOtherAssemblyIdentities(string assembly)
    {
        string legacy = $"System.Nullable`1[[System.Int64, {assembly}]]&";
        NormalizeLegacyParameterType(legacy).ShouldBe(legacy);
    }

    [Theory]
    [InlineData("version")]
    [InlineData("culture")]
    [InlineData("token")]
    public void LegacyContractAssemblyIdentityShouldRemainExact(string change)
    {
        string contracts = typeof(IReadOnlyList<ConformanceRunResultV1>).MakeByRefType().FullName!;
        AssemblyName assembly = typeof(ConformanceRunResultV1).Assembly.GetName();
        if (change == "version")
        {
            assembly.Version = new Version(999, 0, 0, 0);
        }
        else if (change == "culture")
        {
            assembly.CultureName = "fr";
        }
        else
        {
            assembly.SetPublicKeyToken(new byte[8]);
        }
        string changed = contracts.Replace(typeof(ConformanceRunResultV1).Assembly.FullName!, assembly.FullName!, StringComparison.Ordinal);
        changed.ShouldNotBe(contracts);
        NormalizeLegacyParameterType(changed).ShouldBe(changed);
    }

    [Fact]
    public void LegacyNormalizationShouldTouchOnlyParameterTypeSlots()
    {
        const string legacy = "System.Nullable`1[[System.Int64, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]&";
        PublicTypeShape type = new()
        {
            Namespace = "Contract", Name = "Probe", Kind = "class",
            Properties = [new("Value", legacy, true, true, false)],
            Constructors = [new("(ctor)", null, [new("value", legacy)])],
            Methods = [new("Probe", legacy, [new(legacy, legacy)])],
        };
        PublicContractShapeSnapshotV1 normalized = NormalizeLegacyParameterTypes(BuildSnapshot() with { Description = legacy, TypeCount = 1, Types = [type] });
        normalized.Description.ShouldBe(legacy);
        normalized.Types[0].Properties.ShouldBe(type.Properties);
        normalized.Types[0].Methods![0].ReturnType.ShouldBe(legacy);
        normalized.Types[0].Methods![0].Parameters[0].Name.ShouldBe(legacy);
        normalized.Types[0].Methods![0].Parameters[0].Type.ShouldBe("System.Int64?&");
        normalized.Types[0].Constructors![0].Parameters[0].Type.ShouldBe("System.Int64?&");
    }

    [Fact]
    public void SnapshotShouldCoverAllSixReleaseGateBehaviorAreas()
    {
        PublicContractShapeSnapshotV1 snapshot = BuildSnapshot();
        HashSet<string> capturedNamespaces = snapshot.Types.Select(t => t.Namespace).ToHashSet();

        snapshot.ReleaseGateAreaCoverage.Select(a => a.Area)
            .ShouldBe(["tenant-isolation", "governance-audit", "idempotency", "redaction", "projection-freshness", "contract-validation"]);

        foreach (ReleaseGateAreaCoverage area in snapshot.ReleaseGateAreaCoverage)
        {
            foreach (string ns in area.Namespaces)
            {
                capturedNamespaces.ShouldContain(ns, $"Release-gate area '{area.Area}' references namespace '{ns}' that the snapshot did not capture.");
            }
        }
    }

    [Fact]
    public void SnapshotShouldBeContentSafe()
    {
        // The captured surface must contain ONLY public Conversations contract type/member names — never
        // substrate mechanics or host paths. Mirrors the existing release-evidence content-safety scans.
        // The scan targets the reflected `Types` payload (the surface that could leak substrate names); the
        // self-describing header is human-authored prose that legitimately uses the word "snapshot" (as does
        // the story/AC text), so it is intentionally not part of the scanned surface.
        string[] forbidden =
        [
            "EventStore",
            "snapshot",
            "SignalR",
            "dispatcher",
            "repository",
            "provider payload",
            "raw exception",
            "C:\\",
            "D:\\",
        ];

        string typesJson = JsonSerializer.Serialize(BuildSnapshot().Types, SnapshotOptions);

        foreach (string fragment in forbidden)
        {
            typesJson.ShouldNotContain(fragment, Case.Insensitive, $"Captured contract surface must not contain forbidden fragment '{fragment}'.");
        }
    }

    [Fact]
    public void GenerateAndSaveContractShapeSnapshotFile()
    {
        // Round-trip in a unique temporary file; immutable release evidence is never a test output.
        PublicContractShapeSnapshotV1 snapshot = BuildSnapshot();
        string json = JsonSerializer.Serialize(snapshot, SnapshotOptions);

        string path = Path.Combine(Path.GetTempPath(), $"conversations-contract-shape-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, json);
            string readBack = File.ReadAllText(path);
            PublicContractShapeSnapshotV1? parsed = JsonSerializer.Deserialize<PublicContractShapeSnapshotV1>(readBack, SnapshotOptions);
            parsed.ShouldNotBeNull();
            parsed!.Types.Count.ShouldBe(snapshot.Types.Count);
            parsed.Assembly.ShouldBe(ContractsAssemblyName);

            // The temporary round-trip must preserve every captured public member exactly.
            JsonSerializer.Serialize(parsed, SnapshotOptions).ShouldBe(json);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static PublicContractShapeSnapshotV1 BuildSnapshot()
    {
        Assembly assembly = typeof(ConformanceRunResultV1).Assembly;
        assembly.GetName().Name.ShouldBe(ContractsAssemblyName);

        List<PublicTypeShape> types = assembly.GetExportedTypes()
            .Where(t => (t.Namespace ?? string.Empty).StartsWith(ContractsNamespacePrefix, StringComparison.Ordinal))
            .Select(DescribeType)
            .OrderBy(t => t.Namespace, StringComparer.Ordinal)
            .ThenBy(t => t.Name, StringComparer.Ordinal)
            .ToList();

        return new PublicContractShapeSnapshotV1
        {
            ArtifactKind = "public-contract-shape-baseline",
            Version = "v1",
            Assembly = ContractsAssemblyName,
            Description =
                "Deterministic snapshot of every exported public type and member of the "
                + "Hexalith.Conversations.Contracts assembly. FR-20 / Story 5.1 behavior-preservation baseline: "
                + "Story 5.1 re-runs the generator and diffs its output against this committed file. "
                + "Regenerate with: dotnet test tests/Hexalith.Conversations.Conformance.Tests "
                + "--filter \"FullyQualifiedName~PublicContractShapeSnapshotGenerationTest\". "
                + "Captured by reflection over the built assembly; types and members are sorted for byte-stable diffing. "
                + "Note: the Conversations closed vocabularies (e.g. ConversationErrorCode) use the smart-enum record "
                + "pattern, so their members appear as static properties rather than CLR enum members.",
            GeneratedBy = $"{nameof(PublicContractShapeSnapshotGenerationTest)}.{nameof(GenerateAndSaveContractShapeSnapshotFile)}",
            ReleaseGateAreaCoverage = ReleaseGateAreas,
            TypeCount = types.Count,
            Types = types,
        };
    }

    private static PublicTypeShape DescribeType(Type type)
    {
        string kind = ClassifyKind(type);

        IReadOnlyList<EnumMemberShape> enumMembers = [];
        IReadOnlyList<PropertyShape> properties = [];
        IReadOnlyList<FieldShape> fields = [];
        IReadOnlyList<MethodShape> constructors = [];
        IReadOnlyList<MethodShape> methods = [];

        if (type.IsEnum)
        {
            enumMembers = DescribeEnumMembers(type);
        }
        else
        {
            const BindingFlags memberFlags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            properties = type.GetProperties(memberFlags)
                .Select(p => new PropertyShape(
                    p.Name,
                    FormatTypeName(p.PropertyType),
                    p.GetMethod is { IsPublic: true },
                    p.SetMethod is { IsPublic: true },
                    p.GetMethod?.IsStatic == true || p.SetMethod?.IsStatic == true))
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ToList();

            fields = type.GetFields(memberFlags)
                .Where(f => !f.IsSpecialName && !f.Name.Contains('<', StringComparison.Ordinal))
                .Select(f => new FieldShape(f.Name, FormatTypeName(f.FieldType), f.IsLiteral, f.IsStatic))
                .OrderBy(f => f.Name, StringComparer.Ordinal)
                .ToList();

            constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(c => new MethodShape("(ctor)", null, DescribeParameters(c.GetParameters())))
                .OrderBy(SignatureKey, StringComparer.Ordinal)
                .ToList();

            methods = type.GetMethods(memberFlags)
                .Where(m => !m.IsSpecialName
                    && !m.Name.Contains('<', StringComparison.Ordinal)
                    && !SuppressedMethodNames.Contains(m.Name))
                .Select(m => new MethodShape(m.Name, FormatTypeName(m.ReturnType), DescribeParameters(m.GetParameters())))
                .OrderBy(SignatureKey, StringComparer.Ordinal)
                .ToList();
        }

        IReadOnlyList<string> interfaces = type.GetInterfaces()
            .Select(FormatTypeName)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();

        return new PublicTypeShape
        {
            Namespace = type.Namespace ?? string.Empty,
            Name = FormatSimpleName(type),
            Kind = kind,
            IsAbstract = type is { IsAbstract: true, IsInterface: false } && !type.IsSealed,
            IsSealed = type.IsSealed && !type.IsEnum && !type.IsValueType,
            BaseType = type.BaseType is { } bt && bt != typeof(object) && bt != typeof(ValueType) && bt != typeof(Enum)
                ? FormatTypeName(bt)
                : null,
            Interfaces = interfaces.Count > 0 ? interfaces : null,
            EnumUnderlyingType = type.IsEnum ? FormatTypeName(type.GetEnumUnderlyingType()) : null,
            EnumMembers = enumMembers.Count > 0 ? enumMembers : null,
            Properties = properties.Count > 0 ? properties : null,
            Fields = fields.Count > 0 ? fields : null,
            Constructors = constructors.Count > 0 ? constructors : null,
            Methods = methods.Count > 0 ? methods : null,
        };
    }

    private static IReadOnlyList<EnumMemberShape> DescribeEnumMembers(Type enumType)
    {
        string[] names = Enum.GetNames(enumType);
        Array values = Enum.GetValuesAsUnderlyingType(enumType);

        return names
            .Select((name, i) => new EnumMemberShape(name, Convert.ToString(values.GetValue(i), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty))
            .OrderBy(m => m.Value, StringComparer.Ordinal)
            .ThenBy(m => m.Name, StringComparer.Ordinal)
            .ToList();
    }

    private static IReadOnlyList<ParameterShape> DescribeParameters(ParameterInfo[] parameters)
        => parameters.Select(p => new ParameterShape(p.Name ?? string.Empty, FormatTypeName(p.ParameterType))).ToList();

    // Frozen baselines used Type.FullName for generic byref parameters, embedding CLR assembly versions.
    // Normalize only those parameter slots in memory; every other baseline field remains exact.
    private static PublicContractShapeSnapshotV1 NormalizeLegacyParameterTypes(PublicContractShapeSnapshotV1 snapshot)
        => snapshot with
        {
            Types = snapshot.Types.Select(type => type with
            {
                Constructors = type.Constructors?.Select(NormalizeLegacyMethodParameters).ToArray(),
                Methods = type.Methods?.Select(NormalizeLegacyMethodParameters).ToArray(),
            }).ToArray(),
        };

    private static MethodShape NormalizeLegacyMethodParameters(MethodShape method)
        => method with
        {
            Parameters = method.Parameters.Select(parameter => parameter with { Type = NormalizeLegacyParameterType(parameter.Type) }).ToArray(),
        };

    private static string NormalizeLegacyParameterType(string name)
    {
        if (!name.EndsWith('&') || !name.Contains("[[", StringComparison.Ordinal))
        {
            return name;
        }

        try
        {
            Type? type = Type.GetType(name, ResolveLegacyParameterAssembly,
                (assembly, typeName, ignoreCase) => (assembly ?? typeof(object).Assembly).GetType(typeName, false, ignoreCase), false);
            return type is { IsByRef: true } ? FormatTypeName(type) : name;
        }
        catch (Exception exception) when (exception is ArgumentException or FileLoadException)
        {
            return name; // Malformed or unresolved metadata stays unequal; it is never discarded.
        }
    }

    private static Assembly? ResolveLegacyParameterAssembly(AssemblyName requested)
    {
        Assembly core = typeof(object).Assembly;
        AssemblyName compatibleCore = core.GetName();
        compatibleCore.Version = requested.Version; // Runtime Version is the only relaxed identity field.
        if (requested.FullName == compatibleCore.FullName)
        {
            return core;
        }

        Assembly contracts = typeof(ConformanceRunResultV1).Assembly;
        AssemblyName frozenContracts = contracts.GetName();
        frozenContracts.Version = new Version(1, 0, 0, 0);
        return requested.FullName == contracts.FullName || requested.FullName == frozenContracts.FullName ? contracts : null;
    }

    private static bool HasAdmittedTypeIdentity(Type type)
    {
        if (type.HasElementType)
        {
            return HasAdmittedTypeIdentity(type.GetElementType()!);
        }

        return (type.Assembly == typeof(object).Assembly || type.Assembly == typeof(ConformanceRunResultV1).Assembly)
            && (!type.IsGenericType || type.GetGenericArguments().All(HasAdmittedTypeIdentity));
    }

    private static string SignatureKey(MethodShape method)
        => $"{method.Name}({string.Join(",", method.Parameters.Select(p => p.Type))})->{method.ReturnType}";

    private static string ClassifyKind(Type type)
    {
        if (type.IsEnum)
        {
            return "enum";
        }

        if (type.IsInterface)
        {
            return "interface";
        }

        bool isRecord = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy)
            .Any(m => string.Equals(m.Name, "<Clone>$", StringComparison.Ordinal));

        if (type.IsValueType)
        {
            return isRecord ? "record struct" : "struct";
        }

        return isRecord ? "record" : "class";
    }

    private static string FormatSimpleName(Type type)
    {
        if (!type.IsGenericType)
        {
            return type.Name;
        }

        string baseName = type.Name.Split('`')[0];
        string args = string.Join(", ", type.GetGenericArguments().Select(FormatTypeName));
        return $"{baseName}<{args}>";
    }

    private static string FormatTypeName(Type type)
    {
        if (type.IsGenericParameter)
        {
            return type.Name;
        }

        if (type.IsByRef)
        {
            Type element = type.GetElementType()!;
            Type innermost = element;
            while (innermost.HasElementType)
            {
                innermost = innermost.GetElementType()!;
            }

            // Simple byref names already omitted assembly qualification in the frozen snapshots.
            // Validate identities only when replacing the old CLR generic spelling, including arrays.
            if (innermost.IsGenericType && !HasAdmittedTypeIdentity(element))
            {
                return type.AssemblyQualifiedName
                    ?? throw new InvalidOperationException("Cannot preserve the assembly identity of this byref contract type.");
            }

            return FormatTypeName(element) + "&";
        }

        if (type.IsArray)
        {
            string rank = type.IsSZArray ? "[]" : type.GetArrayRank() == 1 ? "[*]" : "[" + new string(',', type.GetArrayRank() - 1) + "]";
            return FormatTypeName(type.GetElementType()!) + rank;
        }

        Type? nullableUnderlying = Nullable.GetUnderlyingType(type);
        if (nullableUnderlying is not null)
        {
            return FormatTypeName(nullableUnderlying) + "?";
        }

        if (type.IsGenericType)
        {
            Type definition = type.GetGenericTypeDefinition();
            if (definition.DeclaringType is { } declaring)
            {
                Type[] arguments = type.GetGenericArguments();
                int inherited = declaring.GetGenericArguments().Length;
                if (declaring.IsGenericTypeDefinition)
                {
                    declaring = declaring.MakeGenericType(arguments[..inherited]);
                }

                string ownName = definition.Name.Split('`')[0];
                string ownArguments = string.Join(", ", arguments.Skip(inherited).Select(FormatTypeName));
                return FormatTypeName(declaring) + "+" + ownName + (ownArguments.Length == 0 ? string.Empty : $"<{ownArguments}>");
            }

            string baseName = (definition.FullName ?? definition.Name).Split('`')[0];
            string args = string.Join(", ", type.GetGenericArguments().Select(FormatTypeName));
            return $"{baseName}<{args}>";
        }

        return type.FullName ?? type.Name;
    }

    private static string FindRepositoryRoot()
        => RepositoryLocator.FindRepositoryRoot();

    /// <summary>Root of the public contract-shape snapshot artifact.</summary>
    internal sealed record PublicContractShapeSnapshotV1
    {
        public required string ArtifactKind { get; init; }

        public required string Version { get; init; }

        public required string Assembly { get; init; }

        public required string Description { get; init; }

        public required string GeneratedBy { get; init; }

        public required IReadOnlyList<ReleaseGateAreaCoverage> ReleaseGateAreaCoverage { get; init; }

        public required int TypeCount { get; init; }

        public required IReadOnlyList<PublicTypeShape> Types { get; init; }
    }

    /// <summary>Maps a release-gate behavior area to the public namespaces that back its envelope.</summary>
    internal sealed record ReleaseGateAreaCoverage(string Area, IReadOnlyList<string> Namespaces, string Note);

    /// <summary>Deterministic description of one exported public type.</summary>
    internal sealed record PublicTypeShape
    {
        public required string Namespace { get; init; }

        public required string Name { get; init; }

        public required string Kind { get; init; }

        public bool IsAbstract { get; init; }

        public bool IsSealed { get; init; }

        public string? BaseType { get; init; }

        public IReadOnlyList<string>? Interfaces { get; init; }

        public string? EnumUnderlyingType { get; init; }

        public IReadOnlyList<EnumMemberShape>? EnumMembers { get; init; }

        public IReadOnlyList<PropertyShape>? Properties { get; init; }

        public IReadOnlyList<FieldShape>? Fields { get; init; }

        public IReadOnlyList<MethodShape>? Constructors { get; init; }

        public IReadOnlyList<MethodShape>? Methods { get; init; }
    }

    internal sealed record EnumMemberShape(string Name, string Value);

    internal sealed record PropertyShape(string Name, string Type, bool CanRead, bool CanWrite, bool IsStatic);

    internal sealed record FieldShape(string Name, string Type, bool IsConstant, bool IsStatic);

    internal sealed record MethodShape(string Name, string? ReturnType, IReadOnlyList<ParameterShape> Parameters);

    internal sealed record ParameterShape(string Name, string Type);
}
