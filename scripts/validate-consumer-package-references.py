#!/usr/bin/env python3
"""Restore, build, and test package-only Conversations consumers."""

from __future__ import annotations

import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path
from xml.sax.saxutils import quoteattr
from xml.etree import ElementTree

from release_contract import EXACT_PACKAGE_IDS, ROOT, validate_semver

NUGET_ORG = "https://api.nuget.org/v3/index.json"


def package_version(package_directory: Path) -> str:
    """Read and prove the shared version from the exact local package inventory."""
    versions: dict[str, str] = {}
    package_paths = sorted(package_directory.glob("*.nupkg"))
    if len(package_paths) != len(EXACT_PACKAGE_IDS):
        raise ValueError(
            f"local consumer feed must contain exactly {len(EXACT_PACKAGE_IDS)} packages; "
            f"found {len(package_paths)}"
        )
    for package_path in package_paths:
        with zipfile.ZipFile(package_path) as archive:
            nuspecs = [name for name in archive.namelist() if name.endswith(".nuspec")]
            if len(nuspecs) != 1:
                raise ValueError(f"{package_path.name}: expected exactly one nuspec")
            root = ElementTree.fromstring(archive.read(nuspecs[0]))
            namespace = {"n": root.tag.split("}")[0].strip("{")} if root.tag.startswith("{") else {}
            id_path = ".//n:metadata/n:id" if namespace else ".//metadata/id"
            version_path = ".//n:metadata/n:version" if namespace else ".//metadata/version"
            id_element = root.find(id_path, namespace)
            version_element = root.find(version_path, namespace)
            if id_element is None or version_element is None or not id_element.text or not version_element.text:
                raise ValueError(f"{package_path.name}: id and version are required")
            package_id = id_element.text.strip()
            if package_id in versions:
                raise ValueError(f"local consumer feed contains duplicate package id: {package_id}")
            versions[package_id] = version_element.text.strip()
    if set(versions) != set(EXACT_PACKAGE_IDS):
        raise ValueError(f"local consumer feed does not equal the exact inventory: {sorted(versions)}")
    distinct = set(versions.values())
    if len(distinct) != 1:
        raise ValueError(f"local packages do not share one version: {sorted(distinct)}")
    return validate_semver(next(iter(distinct)))


def catalog_versions() -> dict[str, str]:
    """Read test-tool versions from the already producer-selected evaluated catalog."""
    result = subprocess.run([
        "dotnet", "msbuild", "src/Hexalith.Conversations.Testing/Hexalith.Conversations.Testing.csproj",
        "-nologo", "-noAutoResponse", "-verbosity:quiet", "-p:Configuration=Release", "-getItem:PackageVersion",
    ], cwd=ROOT, check=True, capture_output=True, text=True)
    items = json.loads(result.stdout)["Items"]["PackageVersion"]
    versions = {}
    for item in items:
        identity, version = item["Identity"], item["Version"]
        if identity in versions or not version or "$" in version:
            raise ValueError(f"evaluated Builds catalog has an invalid/duplicate package selection: {identity}")
        versions[identity] = version
    required = ("Microsoft.NET.Test.Sdk", "xunit.v3", "xunit.runner.visualstudio")
    missing = [package_id for package_id in required if package_id not in versions]
    if missing:
        raise ValueError(f"Builds catalog is missing test-tool versions: {missing}")
    return versions


def write_text(path: Path, content: str) -> None:
    """Write normalized temporary consumer input."""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8", newline="\n")


def write_nuget_config(root: Path, package_directory: Path, local_ids: tuple[str, ...] = EXACT_PACKAGE_IDS) -> Path:
    config = root / "NuGet.Config"
    package_source = quoteattr(str(package_directory))
    candidate_packages = "\n".join(f'      <package pattern="{package_id}" />' for package_id in local_ids)
    write_text(
        config,
        f"""<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local-conversations" value={package_source} />
    <add key="nuget.org" value="{NUGET_ORG}" protocolVersion="3" />
  </packageSources>
  <fallbackPackageFolders>
    <clear />
  </fallbackPackageFolders>
  <packageSourceMapping>
    <clear />
    <packageSource key="local-conversations">
{candidate_packages}
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
""",
    )
    return config


def write_public_consumer(root: Path, version: str) -> Path:
    project = root / "public-consumer" / "PublicConsumer.csproj"
    write_text(
        project,
        f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Hexalith.Conversations" Version="[{version}]" />
    <PackageReference Include="Hexalith.Conversations.Client" Version="[{version}]" />
    <PackageReference Include="Hexalith.Conversations.Contracts" Version="[{version}]" />
    <PackageReference Include="Hexalith.Conversations.EventStoreExtensions" Version="[{version}]" />
  </ItemGroup>
</Project>
""",
    )
    write_text(
        project.parent / "Program.cs",
        """using System.Reflection;
using Hexalith.Conversations;
using Hexalith.Conversations.Client;
using Hexalith.Conversations.Contracts;
using Hexalith.Conversations.EventStoreExtensions;

(Type Marker, string AssemblyName)[] publicPackageMarkers =
[
    (typeof(ConversationsAssemblyMarker), "Hexalith.Conversations"),
    (typeof(ClientAssemblyMarker), "Hexalith.Conversations.Client"),
    (typeof(ContractsAssemblyMarker), "Hexalith.Conversations.Contracts"),
    (typeof(ConversationsCatalogAdapters), "Hexalith.Conversations.EventStoreExtensions"),
];

foreach ((Type marker, string assemblyName) in publicPackageMarkers)
{
    if (marker.Assembly.GetName().Name != assemblyName)
    {
        throw new InvalidOperationException($"Expected {marker} to load from {assemblyName}.");
    }
}

string packageVersion = args.Single();
Version numericVersion = Version.Parse(packageVersion.Split('-')[0] + ".0");
foreach (Type marker in new[] { typeof(ContractsAssemblyMarker), typeof(ClientAssemblyMarker) })
{
    string? stamp = marker.Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
    string? fileVersion = marker.Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
    if (stamp?.Split('+')[0] != packageVersion || marker.Assembly.GetName().Version != numericVersion
        || fileVersion != numericVersion.ToString())
    {
        throw new InvalidOperationException($"{marker.Assembly.FullName}: file version '{fileVersion}', informational version '{stamp}', expected NuGet version '{packageVersion}'.");
    }
}

if (ConversationsCatalogAdapters.Create().Count == 0)
{
    throw new InvalidOperationException("The EventStore adapter package returned no adapters.");
}
""",
    )
    return project


def write_testing_consumer(root: Path, version: str, versions: dict[str, str]) -> Path:
    project = root / "testing-consumer" / "TestingConsumer.csproj"
    write_text(
        project,
        f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Hexalith.Conversations.Testing" Version="[{version}]" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="{versions['Microsoft.NET.Test.Sdk']}" />
    <PackageReference Include="xunit.v3" Version="{versions['xunit.v3']}" />
    <PackageReference Include="xunit.runner.visualstudio" Version="{versions['xunit.runner.visualstudio']}" PrivateAssets="all" />
  </ItemGroup>
</Project>
""",
    )
    write_text(
        project.parent / "PackageSmokeTests.cs",
        """using Hexalith.Conversations.Testing;

using Xunit;

public sealed class PackageSmokeTests
{
    [Fact]
    public void Testing_package_loads_without_source_projects()
    {
        Assert.Equal("Hexalith.Conversations.Testing", typeof(TestingAssemblyMarker).Assembly.GetName().Name);
    }
}
""",
    )
    return project


def assert_package_only(project: Path) -> None:
    text = project.read_text(encoding="utf-8")
    if "ProjectReference" in text:
        raise ValueError(f"temporary consumer contains a source reference: {project}")


MAPPING_ENVIRONMENT = {
    "custombeforedirectorybuildprops", "custombeforemicrosoftcommonprops", "customaftermicrosoftcommonprops",
    "custombeforedirectorybuildtargets", "customafterdirectorybuildtargets",
    "custombeforemicrosoftcommontargets", "customaftermicrosoftcommontargets", "managepackageversionscentrally",
    "aftermicrosoftnetsdktargets", "hexalith_source_mapping_hash", "configuration",
    "directorybuildpropspath", "directorybuildtargetspath", "directorypackagespropspath",
}
NUGET_ENVIRONMENT = {
    "restorepackagespath", "restorefallbackfolders", "restoreadditionalprojectfallbackfolders",
    "restoresources", "restoreadditionalprojectsources", "restoreconfigfile",
    "restorelockedmode", "restorepackageswithlockfile",
    "nuget_packages", "nuget_http_cache_path", "nuget_fallback_packages",
    "nuget_scratch", "nuget_plugins_cache_path",
}


def isolated_consumer_environment(parent: dict[str, str]) -> dict[str, str]:
    """Keep standalone consumers independent of the caller's imports and restore settings."""
    return {
        name: value for name, value in parent.items()
        if name.lower() not in MAPPING_ENVIRONMENT | NUGET_ENVIRONMENT
    }


def run_dotnet(arguments: list[str], working_directory: Path, environment: dict[str, str]) -> None:
    subprocess.run(["dotnet", *arguments], cwd=working_directory, env=environment, check=True)


def verify_candidate_packages(project: Path, packages: Path, candidate_feed: Path, version: str) -> None:
    candidate_feed = candidate_feed.resolve()
    assets = json.loads((project.parent / "obj/project.assets.json").read_bytes())
    if {Path(folder).resolve() for folder in assets["packageFolders"]} != {packages.resolve()}:
        raise ValueError(f"{project.name}: NuGet used package folders outside the isolated cache")

    candidate_ids = {package_id.lower() for package_id in EXACT_PACKAGE_IDS}
    references = ElementTree.parse(project).findall(".//PackageReference")
    expected = {reference.attrib["Include"].lower() for reference in references} & candidate_ids
    restored = set()
    for identity, library in assets["libraries"].items():
        package_id, resolved_version = identity.lower().rsplit("/", 1)
        if package_id in candidate_ids:
            relative_path = Path(package_id, version.lower())
            if (resolved_version != version.lower() or library["type"] != "package"
                    or Path(library["path"]) != relative_path):
                raise ValueError(f"{project.name}: unexpected candidate package {identity}")
            metadata = json.loads((packages / relative_path / ".nupkg.metadata").read_bytes())
            if Path(metadata["source"]).resolve() != candidate_feed:
                raise ValueError(f"{project.name}: {identity} did not come from the candidate feed")
            restored.add(package_id)
    if not expected or not expected <= restored:
        raise ValueError(f"{project.name}: missing candidate package(s) {sorted(expected - restored)}")


def validate_consumer(
    project: Path, config: Path, environment: dict[str, str], is_test_project: bool, candidate_feed: Path, version: str,
) -> None:
    assert_package_only(project)
    packages = project.parent / ".nuget/packages"
    environment = environment | {
        "NUGET_PACKAGES": str(packages),
        "NUGET_HTTP_CACHE_PATH": str(project.parent / ".nuget/http-cache"),
    }
    run_dotnet(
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
            "-p:NuGetAuditLevel=low",
        ],
        project.parent,
        environment,
    )
    verify_candidate_packages(project, packages, candidate_feed, version)
    run_dotnet(
        ["build", str(project), "--no-restore", "--configuration", "Release", "-warnaserror", "-noAutoResponse"],
        project.parent,
        environment,
    )
    assembly = project.parent / "bin" / "Release" / "net11.0" / f"{project.stem}.dll"
    runner_arguments = ["-parallelMode", "none", "-noLogo"] if is_test_project else [version]
    run_dotnet([str(assembly), *runner_arguments], project.parent, environment)


def main() -> int:
    parser = argparse.ArgumentParser(description="Validate package-only consumer restore and build.")
    parser.add_argument("package_directory", type=Path)
    parser.add_argument("--work-directory", type=Path)
    args = parser.parse_args()

    package_directory = args.package_directory.resolve()
    version = package_version(package_directory)
    versions = catalog_versions()

    temporary: tempfile.TemporaryDirectory[str] | None = None
    if args.work_directory is None:
        temporary = tempfile.TemporaryDirectory(prefix="hexalith-conversations-consumer-")
        work_directory = Path(temporary.name)
    else:
        work_directory = args.work_directory.resolve()
        if work_directory == Path(work_directory.anchor) or work_directory == ROOT:
            raise ValueError(f"unsafe consumer work directory: {work_directory}")
        if work_directory.exists():
            raise ValueError(f"consumer work directory must not already exist: {work_directory}")
        work_directory.mkdir(parents=True)

    try:
        # MSBuild and NuGet use the closest directory configuration files for both consumers.
        for name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"):
            write_text(work_directory / name, "<Project />\n")
        shutil.copyfile(ROOT / "global.json", work_directory / "global.json")
        config = write_nuget_config(work_directory, package_directory)
        environment = isolated_consumer_environment(os.environ.copy())
        environment["DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER"] = "1"
        environment["MSBUILDDISABLENODEREUSE"] = "1"
        consumers = (
            (write_public_consumer(work_directory, version), False),
            (write_testing_consumer(work_directory, version, versions), True),
        )
        for project, is_test_project in consumers:
            validate_consumer(project, config, environment, is_test_project, package_directory, version)
        subprocess.run(
            [sys.executable, str(ROOT / "scripts/validate-package-compatibility-discovery.py"),
             "--published-client-feed", str(package_directory), "--work-directory", str(work_directory / "published")],
            check=True,
        )
    finally:
        if temporary is not None:
            temporary.cleanup()

    print(f"Validated package-only public and testing consumers at {version}.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except subprocess.CalledProcessError as exc:
        print(f"Consumer validation failed with exit code {exc.returncode}.", file=sys.stderr)
        raise SystemExit(exc.returncode)
    except Exception as exc:  # noqa: BLE001 - command-line validation must report one concise failure.
        print(f"Consumer validation failed: {exc}", file=sys.stderr)
        raise SystemExit(1)
