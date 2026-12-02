#!/usr/bin/env python3
"""Pack real Contracts/Client .nupkg artifacts and verify isolated compatibility discovery."""

from __future__ import annotations

import argparse
import importlib.util
import json
import os
import shutil
import subprocess
import sys
import tempfile
from dataclasses import dataclass
from pathlib import Path
from xml.etree import ElementTree

from release_contract import EXACT_PACKAGE_IDS, ROOT, validate_semver

CONTRACTS_PROJECT = "src/Hexalith.Conversations.Contracts/Hexalith.Conversations.Contracts.csproj"
CLIENT_PROJECT = "src/Hexalith.Conversations.Client/Hexalith.Conversations.Client.csproj"
CONTRACTS_ID = "Hexalith.Conversations.Contracts"
CLIENT_ID = "Hexalith.Conversations.Client"
DEFAULT_ACTIVE_VERSION = "2.3.0"


@dataclass(frozen=True)
class InstalledDiscoveryCase:
    """One isolated installed-package compatibility verification case."""

    name: str
    contracts_version: str
    client_version: str
    expected_status: str
    expected_current_version: str
    expected_failing_fields: tuple[str, ...] = ()
    published_client: bool = False


BOTH_PACKAGE_FIELDS = ("contractsPackageVersion", "clientPackageVersion")


def published_client_case(version: str) -> InstalledDiscoveryCase:
    return InstalledDiscoveryCase(
        "published-client-2.1.0-candidate-contracts", version, "2.1.0", "supported", version,
        published_client=True,
    )


DISCOVERY_MATRIX: tuple[InstalledDiscoveryCase, ...] = (
    InstalledDiscoveryCase("supported-lower-2.0.0", "2.0.0", "2.0.0", "supported", "2.0.0"),
    InstalledDiscoveryCase("audited-2.1.0-wire-v1", "2.1.0", "2.1.0", "supported", "2.1.0"),
    InstalledDiscoveryCase("supported-default-2.3.0", "2.3.0", "2.3.0", "supported", "2.3.0"),
    InstalledDiscoveryCase("mixed-supported-2.3.0-2.1.0", "2.3.0", "2.1.0", "supported", "2.3.0"),
    InstalledDiscoveryCase("mixed-deprecated-2.3.0-1.6.0", "2.3.0", "1.6.0", "deprecated", "2.3.0"),
    InstalledDiscoveryCase(
        "mixed-unsupported-2.3.0-0.9.0",
        "2.3.0",
        "0.9.0",
        "unsupported",
        "2.3.0",
        ("clientPackageVersion",),
    ),
    InstalledDiscoveryCase(
        "mixed-unsupported-3.0.0-2.3.0",
        "3.0.0",
        "2.3.0",
        "unsupported",
        DEFAULT_ACTIVE_VERSION,
        ("contractsPackageVersion",),
    ),
    InstalledDiscoveryCase("deprecated-lower-1.0.0", "1.0.0", "1.0.0", "deprecated", DEFAULT_ACTIVE_VERSION),
    InstalledDiscoveryCase("deprecated-1.6.0", "1.6.0", "1.6.0", "deprecated", DEFAULT_ACTIVE_VERSION),
    InstalledDiscoveryCase(
        "unsupported-lower-0.9.0",
        "0.9.0",
        "0.9.0",
        "unsupported",
        DEFAULT_ACTIVE_VERSION,
        BOTH_PACKAGE_FIELDS,
    ),
    InstalledDiscoveryCase(
        "unsupported-upper-3.0.0",
        "3.0.0",
        "3.0.0",
        "unsupported",
        DEFAULT_ACTIVE_VERSION,
        BOTH_PACKAGE_FIELDS,
    ),
    InstalledDiscoveryCase(
        "unsupported-prerelease-2.2.4-story93.1",
        "2.2.4-story93.1",
        "2.2.4-story93.1",
        "unsupported",
        DEFAULT_ACTIVE_VERSION,
        BOTH_PACKAGE_FIELDS,
    ),
    published_client_case("2.3.0"),
)


def load_consumer_validator():
    """Load shared isolation and provenance helpers from validate-consumer-package-references.py."""
    module_name = "_hexalith_validate_consumer_package_references"
    existing = sys.modules.get(module_name)
    if existing is not None:
        return existing
    script_path = Path(__file__).resolve().with_name("validate-consumer-package-references.py")
    spec = importlib.util.spec_from_file_location(module_name, script_path)
    if spec is None or spec.loader is None:
        raise RuntimeError(f"Could not load consumer validator: {script_path}")
    module = importlib.util.module_from_spec(spec)
    sys.modules[module_name] = module
    spec.loader.exec_module(module)
    return module


def pack_contracts_and_client(
    version: str,
    feed_directory: Path,
    artifacts_directory: Path,
    build_environment: dict[str, str],
) -> None:
    """Build and pack real Contracts and Client packages at a concrete version without mutating src/ outputs."""
    validated = validate_semver(version)
    feed_directory.mkdir(parents=True, exist_ok=True)
    artifacts_directory.mkdir(parents=True, exist_ok=True)
    common_props = [
        "-c",
        "Release",
        "-o",
        str(feed_directory),
        "-noAutoResponse",
        "-m:1",
        "-nr:false",
        "-p:UseArtifactsOutput=true",
        f"-p:ArtifactsPath={artifacts_directory}",
        f"-p:Version={validated}",
        f"-p:PackageVersion={validated}",
        "-p:GeneratePackageOnBuild=false",
    ]
    subprocess.run(
        ["dotnet", "pack", CLIENT_PROJECT, *common_props],
        cwd=ROOT,
        env=build_environment,
        check=True,
    )
    subprocess.run(
        ["dotnet", "pack", CONTRACTS_PROJECT, "--no-restore", "--no-build", *common_props],
        cwd=ROOT,
        env=build_environment,
        check=True,
    )
    for package_id in (CONTRACTS_ID, CLIENT_ID):
        expected_package = feed_directory / f"{package_id}.{validated}.nupkg"
        if not expected_package.is_file():
            raise ValueError(f"Expected packed package is missing: {expected_package}")


def verify_installed_packages(
    project: Path,
    packages: Path,
    candidate_feed: Path,
    expected_versions: dict[str, str],
    published_client: bool = False,
) -> None:
    """Verify isolated package cache, exact versions, and provenance from the intended sources."""
    assets = json.loads((project.parent / "obj/project.assets.json").read_bytes())
    if {Path(folder).resolve() for folder in assets["packageFolders"]} != {packages.resolve()}:
        raise ValueError(f"{project.name}: NuGet used package folders outside the isolated cache")

    candidate_ids = {package_id.lower() for package_id in EXACT_PACKAGE_IDS}
    expected_lower = {package_id.lower(): version.lower() for package_id, version in expected_versions.items()}
    references = ElementTree.parse(project).findall(".//PackageReference")
    referenced = {reference.attrib["Include"].lower() for reference in references} & candidate_ids
    if referenced != set(expected_lower):
        raise ValueError(f"{project.name}: package references {sorted(referenced)} != {sorted(expected_lower)}")

    resolved_feed = candidate_feed.resolve()
    restored: set[str] = set()
    for identity, library in assets["libraries"].items():
        package_id, resolved_version = identity.lower().rsplit("/", 1)
        relative_path = Path(package_id, resolved_version)
        if package_id in candidate_ids:
            expected_version = expected_lower.get(package_id)
            if expected_version is None:
                raise ValueError(f"{project.name}: unexpected candidate package {identity}")
            if (
                resolved_version != expected_version
                or library["type"] != "package"
                or Path(library["path"]) != relative_path
            ):
                raise ValueError(f"{project.name}: unexpected candidate package {identity}")
            restored.add(package_id)
        metadata = json.loads((packages / relative_path / ".nupkg.metadata").read_bytes())
        if package_id not in candidate_ids or (package_id == CLIENT_ID.lower() and published_client):
            if metadata["source"] != load_consumer_validator().NUGET_ORG:
                raise ValueError(f"{project.name}: {identity} did not come from NuGet.org")
        elif Path(metadata["source"]).resolve() != resolved_feed:
            raise ValueError(f"{project.name}: {identity} did not come from the candidate feed")
    if restored != set(expected_lower):
        raise ValueError(f"{project.name}: missing candidate package(s) {sorted(set(expected_lower) - restored)}")


def consumer_program_source(case: InstalledDiscoveryCase) -> str:
    """Generate the isolated consumer Program.cs exercising installed package discovery and full matrix."""
    failing_fields_literal = ", ".join(f'"{field}"' for field in case.expected_failing_fields)
    return f"""using System.Globalization;
using System.Reflection;

using Hexalith.Conversations.Client;
using Hexalith.Conversations.Contracts;
using Hexalith.Conversations.Contracts.Commands;
using Hexalith.Conversations.Contracts.Errors;
using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Results;
using Hexalith.Conversations.Contracts.Versioning;

string expectedContractsVersion = "{case.contracts_version}";
string expectedClientVersion = "{case.client_version}";
string expectedInstalledStatus = "{case.expected_status}";
string expectedCurrentVersion = "{case.expected_current_version}";
string[] expectedFailingFields = [{failing_fields_literal}];

static void Require(bool condition, string message)
{{
    if (!condition)
    {{
        throw new InvalidOperationException(message);
    }}
}}

static bool MatchesStampedVersion(string? informationalVersion, string expectedBase)
    => !string.IsNullOrWhiteSpace(informationalVersion)
        && (string.Equals(informationalVersion, expectedBase, StringComparison.Ordinal)
            || informationalVersion.StartsWith(expectedBase + "+", StringComparison.Ordinal));

static void AssertSupported(ContractCompatibilityResult result, string label)
{{
    Require(result.Status == ContractCompatibilityStatus.Supported, $"{{label}}: expected supported, got {{result.Status}}.");
    Require(result.Error is null, $"{{label}}: expected null error.");
    Require(result.Remediations.Count == 0, $"{{label}}: expected empty remediations.");
}}

static void AssertDeprecated(ContractCompatibilityResult result, string label)
{{
    Require(result.Status == ContractCompatibilityStatus.Deprecated, $"{{label}}: expected deprecated, got {{result.Status}}.");
    Require(result.Error is null, $"{{label}}: expected null error.");
    Require(result.Remediations.Any(r => r.GuidanceCode == "upgrade-to-active-v1"), $"{{label}}: missing upgrade-to-active-v1 remediation.");
}}

static void AssertFieldDiagnostic(
    ConversationError error,
    string label,
    string expectedField,
    string expectedDiagnostic,
    string rawInput,
    int expectedFieldCount = 1)
{{
    Require(error.SafeFieldDiagnostics is not null
        && error.SafeFieldDiagnostics.Count == expectedFieldCount
        && error.SafeFieldDiagnostics.TryGetValue(expectedField, out string? diagnostic)
        && diagnostic == expectedDiagnostic,
        $"{{label}}: unexpected field diagnostics.");
    if (rawInput.Length > 0)
    {{
        Require(error.SafeFieldDiagnostics!.Values.All(value => !value.Contains(rawInput, StringComparison.Ordinal))
            && error.SafeMessage?.Contains(rawInput, StringComparison.Ordinal) == false
            && error.DeveloperGuidance?.Contains(rawInput, StringComparison.Ordinal) == false,
            $"{{label}}: raw input echoed in diagnostics.");
    }}
}}

static void AssertUnsupported(
    ContractCompatibilityResult result,
    string label,
    string expectedField,
    string expectedDiagnostic,
    string rawInput,
    int expectedFieldCount = 1)
{{
    Require(result.Status == ContractCompatibilityStatus.Unsupported, $"{{label}}: expected unsupported, got {{result.Status}}.");
    Require(result.Error is not null, $"{{label}}: expected typed error.");
    Require(result.Error!.Code == ConversationErrorCode.SchemaVersionUnsupported, $"{{label}}: wrong error code.");
    Require(result.Error.Category == ConversationErrorCategory.Versioning, $"{{label}}: wrong error category.");
    Require(result.Error.ClientAction == ConversationErrorClientAction.UseSupportedVersion, $"{{label}}: wrong client action.");
    AssertFieldDiagnostic(result.Error, label, expectedField, expectedDiagnostic, rawInput, expectedFieldCount);
    Require(result.Remediations.Any(r => r.GuidanceCode == "use-supported-v1-package"),
        $"{{label}}: missing use-supported-v1-package remediation.");
}}

static void AssertInvalid(
    ContractCompatibilityResult result,
    string label,
    string expectedField,
    string expectedDiagnostic,
    string expectedGuidance,
    string rawInput)
{{
    Require(result.Status == ContractCompatibilityStatus.Invalid, $"{{label}}: expected invalid, got {{result.Status}}.");
    Require(result.Error is not null, $"{{label}}: expected typed error.");
    Require(result.Error!.Code == ConversationErrorCode.SchemaVersionUnsupported, $"{{label}}: wrong error code.");
    AssertFieldDiagnostic(result.Error, label, expectedField, expectedDiagnostic, rawInput);
    Require(result.Remediations.Any(r => r.GuidanceCode == expectedGuidance),
        $"{{label}}: missing {{expectedGuidance}} remediation.");
}}

// 1. Check both assemblies against their exact restored versions, including prerelease stamps.
Assembly contractsAssembly = typeof(ContractsAssemblyMarker).Assembly;
Assembly clientAssembly = typeof(ClientAssemblyMarker).Assembly;
foreach ((Assembly assembly, string packageVersion) in new[] {{ (contractsAssembly, expectedContractsVersion), (clientAssembly, expectedClientVersion) }})
{{
    Version release = Version.Parse(packageVersion.Split('-', '+')[0] + ".0");
    Require(assembly.GetName().Version == release, $"{{assembly.GetName().Name}}: expected assembly version {{release}}.");
    Require(assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version == release.ToString(),
        $"{{assembly.GetName().Name}}: expected file version {{release}}.");
}}

string? contractsInfo = contractsAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
string? clientInfo = clientAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Require(MatchesStampedVersion(contractsInfo, expectedContractsVersion),
    $"Unexpected Contracts informational version '{{contractsInfo}}' (expected '{{expectedContractsVersion}}').");
Require(MatchesStampedVersion(clientInfo, expectedClientVersion),
    $"Unexpected Client informational version '{{clientInfo}}' (expected '{{expectedClientVersion}}').");

// 2. Verify ConversationContractCompatibility.Current resolution.
ContractCompatibilityMetadata current = ConversationContractCompatibility.Current;
Require(current.Status == ContractCompatibilityStatus.Supported, "Current status must be supported.");
Require(current.ContractsPackage.Version == expectedCurrentVersion,
    $"Current.ContractsPackage.Version was '{{current.ContractsPackage.Version}}', expected '{{expectedCurrentVersion}}'.");
Require(current.ClientPackage.Version == expectedCurrentVersion,
    $"Current.ClientPackage.Version was '{{current.ClientPackage.Version}}', expected '{{expectedCurrentVersion}}'.");

// 3. Evaluate actual installed package versions against wire v1.
ContractCompatibilityResult installedEvaluation = ConversationContractCompatibility.Evaluate(
    new ContractCompatibilityRequest(
        CommandSchemaVersion: "1",
        ProjectionSchemaVersion: "1",
        EventSchemaVersion: "1",
        ContractsPackageVersion: contractsInfo,
        ClientPackageVersion: clientInfo));

switch (expectedInstalledStatus)
{{
    case "supported":
        AssertSupported(installedEvaluation, "installed");
        break;
    case "deprecated":
        AssertDeprecated(installedEvaluation, "installed");
        break;
    case "unsupported":
        Require(expectedFailingFields.Length > 0, "installed: expectedFailingFields must be non-empty for unsupported cases.");
        Require(installedEvaluation.Error?.SafeFieldDiagnostics is not null, "installed: missing safe diagnostics.");
        Require(
            installedEvaluation.Error!.SafeFieldDiagnostics!.Keys.OrderBy(k => k, StringComparer.Ordinal)
                .SequenceEqual(expectedFailingFields.OrderBy(k => k, StringComparer.Ordinal), StringComparer.Ordinal),
            $"installed: diagnostic keys [{{string.Join(",", installedEvaluation.Error.SafeFieldDiagnostics.Keys)}}] != [{{string.Join(",", expectedFailingFields)}}].");
        foreach (string field in expectedFailingFields)
        {{
            string rawValue = field == "contractsPackageVersion" ? contractsInfo! : clientInfo!;
            AssertUnsupported(installedEvaluation, $"installed-{{field}}", field, "unsupported_package_version", rawValue, expectedFailingFields.Length);
        }}
        break;
    default:
        throw new InvalidOperationException($"Unexpected test status: {{expectedInstalledStatus}}");
}}

// 4. Verify full boundary matrix, audited 2.1.0 / wire-v1, pre-releases, mixed severities, malformed inputs, and schema "2".
foreach (string version in new[] {{ "2.0.0", "2.1.0", "2.3.0", "2.99.99", "2.3.0+abc" }})
{{
    AssertSupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest("1", "1", "1", version, version)), $"supported-both-{{version}}");
    AssertSupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ContractsPackageVersion: version)), $"supported-contracts-{{version}}");
    AssertSupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ClientPackageVersion: version)), $"supported-client-{{version}}");
}}

foreach (string version in new[] {{ "1.0.0", "1.6.0", "1.99.99", "1.6.0+abc" }})
{{
    AssertDeprecated(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest("1", "1", "1", version, version)), $"deprecated-both-{{version}}");
    AssertDeprecated(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ContractsPackageVersion: version)), $"deprecated-contracts-{{version}}");
    AssertDeprecated(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ClientPackageVersion: version)), $"deprecated-client-{{version}}");
}}

foreach (string version in new[] {{ "0.9.0", "0.99.99", "3.0.0", "3.1.0", "2.0.0-alpha.1", "2.2.4-story93.1", "2.3.1-preview.1", "1.5.0-rc.1", "2.3.0-rc.1+sha" }})
{{
    AssertUnsupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest("1", "1", "1", version, null)), $"unsupported-contracts-{{version}}", "contractsPackageVersion", "unsupported_package_version", version);
    AssertUnsupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest("1", "1", "1", null, version)), $"unsupported-client-{{version}}", "clientPackageVersion", "unsupported_package_version", version);
}}

AssertUnsupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(CommandSchemaVersion: "2", ContractsPackageVersion: "2.3.0", ClientPackageVersion: "2.3.0")), "schema-2-command", "commandSchemaVersion", "unsupported_schema_version", "2");
AssertUnsupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ProjectionSchemaVersion: "2", ContractsPackageVersion: "2.3.0", ClientPackageVersion: "2.3.0")), "schema-2-projection", "projectionSchemaVersion", "unsupported_schema_version", "2");
AssertUnsupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(EventSchemaVersion: "2", ContractsPackageVersion: "2.3.0", ClientPackageVersion: "2.3.0")), "schema-2-event", "eventSchemaVersion", "unsupported_schema_version", "2");
AssertUnsupported(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(CommandSchemaVersion: "2", ContractsPackageVersion: "2.1.0", ClientPackageVersion: "2.1.0")), "schema-2-210", "commandSchemaVersion", "unsupported_schema_version", "2");

AssertDeprecated(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ContractsPackageVersion: "2.3.0", ClientPackageVersion: "1.6.0")), "mixed-deprecated");
ContractCompatibilityResult mixedUnsupported = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ContractsPackageVersion: "2.3.0", ClientPackageVersion: "3.0.0"));
AssertUnsupported(mixedUnsupported, "mixed-unsupported", "clientPackageVersion", "unsupported_package_version", "3.0.0");
Require(!mixedUnsupported.Error!.SafeFieldDiagnostics!.ContainsKey("contractsPackageVersion"), "mixed-unsupported reported supported field.");

ContractCompatibilityResult mixedInvalid = ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ContractsPackageVersion: "2.3.0", ClientPackageVersion: "latest"));
AssertInvalid(mixedInvalid, "mixed-invalid", "clientPackageVersion", "invalid_semantic_version_required", "send-semantic-package-version", "latest");
Require(!mixedInvalid.Error!.SafeFieldDiagnostics!.ContainsKey("contractsPackageVersion"), "mixed-invalid reported supported field.");

foreach (string malformed in new[] {{ "", "1", "1.0", "latest", "02.0.0" }})
{{
    AssertInvalid(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(ContractsPackageVersion: malformed)), $"malformed-pkg-{{malformed}}", "contractsPackageVersion", "invalid_semantic_version_required", "send-semantic-package-version", malformed);
}}

foreach (string malformedSchema in new[] {{ "0", "-1", "latest" }})
{{
    AssertInvalid(ConversationContractCompatibility.Evaluate(new ContractCompatibilityRequest(CommandSchemaVersion: malformedSchema)), $"malformed-schema-{{malformedSchema}}", "commandSchemaVersion", "invalid_positive_integer_required", "send-positive-integer-schema-version", malformedSchema);
}}

// 5. Verify installed ConversationClient fails closed on unknown wire schema "2" before hitting transport.
using HttpClient httpClient = new(new ThrowingHandler()) {{ BaseAddress = new Uri("https://conversations.invalid/") }};
ConversationClient client = new(httpClient);
CreateConversationCommand schemaTwoCommand = new(
    new ConversationCommandMetadata(
        new SchemaVersion(2),
        new TenantId("t-discovery"),
        new PartyId("p-discovery"),
        "corr-discovery",
        null,
        "idem-discovery"),
    new BusinessReference("crm", "rec-1"));
ConversationClientResult<ConversationCreatedResult> clientResult = await client.CreateConversationAsync(schemaTwoCommand);
Require(!clientResult.IsSuccess && clientResult.Error is not null, "Client should reject schema 2 before transport.");
ConversationError clientError = clientResult.Error!.Errors.Single();
Require(clientError.Code == ConversationErrorCode.SchemaVersionUnsupported, "Client schema-2 error code mismatch.");
Require(clientError.Category == ConversationErrorCategory.Versioning, "Client schema-2 error category mismatch.");
Require(clientError.ClientAction == ConversationErrorClientAction.UseSupportedVersion, "Client schema-2 client action mismatch.");
AssertFieldDiagnostic(clientError, "schema-2-client", "commandSchemaVersion", "unsupported_schema_version", "2");
{"await PublishedClientProbe.VerifyAsync();" if case.published_client else ""}

Console.WriteLine($"PASS {{expectedContractsVersion}}/{{expectedClientVersion}} -> {{installedEvaluation.Status.Value}} (Current={{current.ContractsPackage.Version}})");

sealed class ThrowingHandler : HttpMessageHandler
{{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => throw new InvalidOperationException("Transport must not be invoked for unsupported schema version.");
}}
"""


PUBLISHED_CLIENT_PROBE = """using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Hexalith.Conversations.Client;
using Hexalith.Conversations.Contracts.Commands;
using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Results;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Contracts.Versioning;

sealed class PublishedClientProbe(ConversationCreatedResult response) : HttpMessageHandler
{
    public static async Task VerifyAsync()
    {
        ConversationCommandMetadata metadata = new(SchemaVersion.Current, new TenantId("t-discovery"),
            new PartyId("p-discovery"), "corr-discovery", null, "idem-discovery");
        ConversationCreatedResult expected = new(SchemaVersion.Current, metadata.TenantId,
            new ConversationId("conv-discovery"), metadata.CorrelationId, metadata.IdempotencyKey,
            new ReadModelVisibility(ProjectionTrustState.Rebuilding, "Read model is catching up."),
            ConversationCommandType.CreateConversationCommand);
        using HttpClient http = new(new PublishedClientProbe(expected)) { BaseAddress = new Uri("https://conversations.invalid/") };
        IConversationClient client = new ConversationClient(http);
        CreateConversationCommand command = new(metadata, new BusinessReference("crm", "rec-1"));
        ConversationClientResult<ConversationCreatedResult> result = await client.CreateConversationAsync(command);
        if (!result.IsSuccess || result.Value != expected)
        {
            throw new InvalidOperationException("Published Client 2.1.0 did not return the expected Contracts result.");
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Post || request.RequestUri?.AbsolutePath != "/api/v1/conversations" || request.Content is null)
        {
            throw new InvalidOperationException("Published Client 2.1.0 sent an unexpected request.");
        }
        JsonElement body = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        JsonElement metadata = body.GetProperty("metadata");
        JsonElement reference = body.GetProperty("businessReference");
        if (metadata.GetProperty("schemaVersion").GetInt32() != 1
            || metadata.GetProperty("tenantId").GetString() != "tenant:t-discovery"
            || metadata.GetProperty("actorPartyId").GetString() != "party:p-discovery"
            || metadata.GetProperty("correlationId").GetString() != "corr-discovery"
            || metadata.GetProperty("idempotencyKey").GetString() != "idem-discovery"
            || reference.GetProperty("system").GetString() != "crm" || reference.GetProperty("value").GetString() != "rec-1"
            || request.Headers.GetValues("X-Correlation-Id").Single() != "corr-discovery"
            || request.Headers.GetValues("Idempotency-Key").Single() != "idem-discovery")
        {
            throw new InvalidOperationException("Published Client 2.1.0 changed the v1 create command.");
        }
        return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(response) };
    }
}
"""


def write_discovery_consumer(root: Path, case: InstalledDiscoveryCase) -> Path:
    """Create a package-only discovery consumer referencing exact Contracts and Client versions."""
    validator = load_consumer_validator()
    project = root / case.name / "DiscoveryConsumer.csproj"
    validator.write_text(
        project,
        f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="{CONTRACTS_ID}" Version="[{case.contracts_version}]" />
    <PackageReference Include="{CLIENT_ID}" Version="[{case.client_version}]" />
  </ItemGroup>
</Project>
""",
    )
    validator.write_text(project.parent / "Program.cs", consumer_program_source(case))
    if case.published_client:
        validator.write_text(project.parent / "PublishedClientProbe.cs", PUBLISHED_CLIENT_PROBE)
    shutil.copyfile(ROOT / "global.json", project.parent / "global.json")
    return project


def run_isolated_case(
    work_directory: Path,
    feed_directory: Path,
    base_environment: dict[str, str],
    case: InstalledDiscoveryCase,
) -> None:
    """Restore, prove provenance, build, and execute one isolated discovery consumer."""
    validator = load_consumer_validator()
    project = write_discovery_consumer(work_directory, case)
    validator.assert_package_only(project)
    local_ids = (CONTRACTS_ID,) if case.published_client else (CONTRACTS_ID, CLIENT_ID)
    config = validator.write_nuget_config(project.parent, feed_directory, local_ids)

    packages = project.parent / ".nuget/packages"
    environment = base_environment | {
        "NUGET_PACKAGES": str(packages),
        "NUGET_HTTP_CACHE_PATH": str(project.parent / ".nuget/http-cache"),
    }
    validator.run_dotnet(
        [
            "restore",
            str(project),
            "-noAutoResponse",
            "-p:Configuration=Release",
            "--configfile",
            str(config),
            "--packages",
            str(packages),
            "-p:RestoreFallbackFolders=",
            "-p:RestoreAdditionalProjectFallbackFolders=",
            "-p:DisableImplicitNuGetFallbackFolder=true",
            "-p:NuGetAudit=true",
            "-p:NuGetAuditMode=all",
        ],
        project.parent,
        environment,
    )
    verify_installed_packages(
        project,
        packages,
        feed_directory,
        {CONTRACTS_ID: case.contracts_version, CLIENT_ID: case.client_version},
        published_client=case.published_client,
    )
    validator.run_dotnet(
        ["build", str(project), "--no-restore", "--configuration", "Release", "-warnaserror", "-noAutoResponse"],
        project.parent,
        environment,
    )
    assembly = project.parent / "bin" / "Release" / "net11.0" / f"{project.stem}.dll"
    validator.run_dotnet([str(assembly)], project.parent, environment)


def run_matrix(
    cases: tuple[InstalledDiscoveryCase, ...] = DISCOVERY_MATRIX,
    work_directory: Path | None = None,
    published_client_feed: Path | None = None,
) -> int:
    """Run the rebuilt matrix or qualify supplied release packages against the published Client."""
    validator = load_consumer_validator()
    if published_client_feed is not None:
        published_client_feed = published_client_feed.resolve()
        version = validator.package_version(published_client_feed)
        if "-" in version or not (2, 1, 0) < tuple(map(int, version.split("."))) < (3, 0, 0):
            return 0
        cases = (published_client_case(version),)
    temporary: tempfile.TemporaryDirectory[str] | None = None
    if work_directory is None:
        temporary = tempfile.TemporaryDirectory(prefix="hexalith-conversations-discovery-")
        resolved_work = Path(temporary.name).resolve()
    else:
        resolved_work = work_directory.resolve()
        if resolved_work == Path(resolved_work.anchor) or resolved_work == ROOT:
            raise ValueError(f"unsafe discovery work directory: {resolved_work}")
        if resolved_work.exists():
            raise ValueError(f"discovery work directory must not already exist: {resolved_work}")
        resolved_work.mkdir(parents=True)

    try:
        feed_directory = published_client_feed or resolved_work / "feed"
        consumers_root = resolved_work / "consumers"
        consumers_root.mkdir(parents=True, exist_ok=True)

        build_environment = os.environ.copy()
        build_environment["DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER"] = "1"
        build_environment["MSBUILDDISABLENODEREUSE"] = "1"

        if published_client_feed is None:
            versions = {case.contracts_version for case in cases} | {case.client_version for case in cases if not case.published_client}
            for version in sorted(versions):
                pack_contracts_and_client(version, feed_directory, resolved_work / "pack-artifacts" / version, build_environment)

        for name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"):
            validator.write_text(consumers_root / name, "<Project />\n")

        consumer_environment = validator.isolated_consumer_environment(os.environ.copy())
        consumer_environment["DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER"] = "1"
        consumer_environment["MSBUILDDISABLENODEREUSE"] = "1"

        for case in cases:
            run_isolated_case(consumers_root, feed_directory, consumer_environment, case)
    finally:
        if temporary is not None:
            temporary.cleanup()

    if published_client_feed is None:
        print(f"Validated {len(cases)} isolated installed-package discovery cases across {len(versions)} packed versions.")
    else:
        print(f"Validated supplied Contracts {version} with NuGet.org Client 2.1.0.")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Pack real Contracts/Client packages and verify isolated compatibility discovery."
    )
    parser.add_argument("--work-directory", type=Path)
    parser.add_argument("--published-client-feed", type=Path, help="Qualify newer stable 2.x Contracts from this supplied release feed.")
    args = parser.parse_args()
    return run_matrix(work_directory=args.work_directory, published_client_feed=args.published_client_feed)


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except subprocess.CalledProcessError as exc:
        print(f"Discovery compatibility validation failed with exit code {exc.returncode}.", file=sys.stderr)
        raise SystemExit(exc.returncode)
    except Exception as exc:  # noqa: BLE001 - command-line validation must report one concise failure.
        print(f"Discovery compatibility validation failed: {exc}", file=sys.stderr)
        raise SystemExit(1)
