"""Product package inventory, payload, symbol, consumer and mapping contracts."""
from __future__ import annotations

from hashlib import sha256
import importlib.util
import io
import json
import os
import struct
import subprocess
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest import mock
from uuid import UUID
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "scripts"
sys.path.insert(0, str(SCRIPTS))
import release_contract

def load_script_module(name: str, filename: str):
    spec = importlib.util.spec_from_file_location(
        name,
        SCRIPTS / filename,
    )
    if spec is None or spec.loader is None:
        raise RuntimeError("Could not load release-source verifier")
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


validate_nuget_packages = load_script_module("validate_nuget_packages", "validate-nuget-packages.py")
validate_consumer_packages = load_script_module("validate_consumer_packages", "validate-consumer-package-references.py")

verify_published_symbols = load_script_module("verify_published_symbols", "verify-published-symbols.py")

CONSUMER_TEST_TOOLS = ("Microsoft.NET.Test.Sdk", "xunit.v3", "xunit.runner.visualstudio")


class PackageContractTests(unittest.TestCase):
    def test_exact_manifest_loads_and_unknown_inventory_is_rejected(self) -> None:
        packages = release_contract.load_manifest()
        self.assertEqual(release_contract.EXACT_PACKAGE_IDS, tuple(row.package_id for row in packages))

        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            for _, project in release_contract.EXACT_PACKAGES:
                path = root / project
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text("<Project />\n", encoding="utf-8")
            manifest = root / "tools" / "release-packages.json"
            manifest.parent.mkdir(parents=True)
            rows = [
                {"id": package_id, "project": project}
                for package_id, project in release_contract.EXACT_PACKAGES
            ]
            rows.append({"id": "Hexalith.Conversations.Unknown", "project": rows[0]["project"]})
            manifest.write_text(json.dumps({"packages": rows}), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "canonical five-package sequence"):
                release_contract.load_manifest(manifest, root)


    def test_invalid_archive_boundary_rejects_foreign_assembly(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            package = Path(temporary) / "Hexalith.Conversations.1.0.0.nupkg"
            nuspec = """<?xml version="1.0"?>
<package>
  <metadata>
    <id>Hexalith.Conversations</id>
    <version>1.0.0</version>
    <authors>Hexalith</authors>
    <description>test</description>
    <license type="expression">MIT</license>
    <readme>README.md</readme>
  </metadata>
</package>
"""
            with zipfile.ZipFile(package, "w") as archive:
                archive.writestr("Hexalith.Conversations.nuspec", nuspec)
                archive.writestr("README.md", "test")
                archive.writestr("lib/net11.0/Hexalith.Conversations.dll", b"assembly")
                archive.writestr("runtimes/linux-x64/lib/net11.0/Hexalith.Commons.Http.dll", b"foreign")
            with self.assertRaisesRegex(ValueError, "foreign assemblies"):
                validate_nuget_packages._metadata(package)


    def test_internal_dependencies_follow_candidate_version(self) -> None:
        boundary = {
            "Hexalith.Conversations.Contracts": "1.0.0",
            "Hexalith.EventStore.Client": "3.106.0",
        }
        self.assertEqual(
            {
                "Hexalith.Conversations.Contracts": "0.0.0-ci-test",
                "Hexalith.EventStore.Client": "3.106.0",
            },
            validate_nuget_packages._candidate_dependencies(boundary, "0.0.0-ci-test"),
        )


    def test_symbol_archive_requires_canonical_portable_pdb(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            symbol = Path(temporary) / "Hexalith.Conversations.1.0.0.snupkg"
            with zipfile.ZipFile(symbol, "w") as archive:
                archive.writestr("lib/net11.0/Hexalith.Conversations.pdb", b"not-portable")
            with self.assertRaisesRegex(ValueError, "not a Portable PDB"):
                validate_nuget_packages._validate_symbol_archive(symbol, "Hexalith.Conversations")


    def test_symbol_server_uses_portable_identity_and_requires_exact_bytes(self) -> None:
        guid = UUID("12345678-90ab-cdef-1234-567890abcdef")
        pdb_id = guid.bytes_le + b"\x12\x34\x56\x78"
        header = struct.pack("<4sHHII4sHHII8s", b"BSJB", 1, 1, 0, 4,
                             b"v1\0\0", 0, 1, 40, 32, b"#Pdb\0\0\0\0")
        trailing = bytes(12)
        portable_pdb = header + pdb_id + trailing
        checksum = sha256(header + bytes(20) + trailing).hexdigest()
        name = "Hexalith.Conversations.pdb"
        expected_url = ("https://symbols.nuget.org/download/symbols/hexalith.conversations.pdb/"
                        "1234567890abcdef1234567890abcdefFFFFFFFF/hexalith.conversations.pdb")
        def response(data: bytes, *, status: int = 200, length: int | None = None) -> io.BytesIO:
            body = io.BytesIO(data)
            body.status = status
            body.headers = {} if length is None else {"Content-Length": str(length)}
            return body

        with mock.patch.object(verify_published_symbols, "urlopen", return_value=response(portable_pdb)) as download:
            verify_published_symbols.verify_symbol(name, portable_pdb)
            request = download.call_args.args[0]
            self.assertEqual(expected_url, request.full_url)
            self.assertEqual(f"SHA256:{checksum}", request.get_header("Symbolchecksum"))
        with mock.patch.object(verify_published_symbols, "urlopen", return_value=response(portable_pdb + b"x")):
            with self.assertRaisesRegex(ValueError, "different bytes"):
                verify_published_symbols.verify_symbol(name, portable_pdb)
        for reply, expected_error in (
            (response(portable_pdb, status=206), "HTTP 206"),
            (response(portable_pdb, length=len(portable_pdb) + 1), "different content length"),
        ):
            with mock.patch.object(verify_published_symbols, "urlopen", return_value=reply):
                with self.assertRaisesRegex(ValueError, expected_error):
                    verify_published_symbols.verify_symbol(name, portable_pdb)
        with mock.patch.object(verify_published_symbols, "urlopen") as download:
            with self.assertRaisesRegex(ValueError, "portable PDB"):
                verify_published_symbols.verify_symbol(name, portable_pdb[:-1])
            download.assert_not_called()


    def test_published_symbol_probe_rejects_relabelled_archive_and_checks_other_assets(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            legacy_ids = release_contract.EXACT_PACKAGE_IDS[:4]
            for index, package_id in enumerate(legacy_ids):
                with zipfile.ZipFile(directory / f"{package_id}.1.0.0.snupkg", "w") as archive:
                    version = "1.0.1" if index == 0 else "1.0.0"
                    archive.writestr(f"{package_id}.nuspec", (
                        f"<package><metadata><id>{package_id}</id>"
                        f"<version>{version}</version></metadata></package>"
                    ))
                    archive.writestr(f"lib/net10.0/{package_id}.pdb", b"BSJB-fixture")
            with (
                mock.patch.object(sys, "argv", ["verify-published-symbols.py", str(directory), "1.0.0"]),
                mock.patch.object(verify_published_symbols, "verify_symbol") as query,
                mock.patch("sys.stdout"),
                mock.patch("sys.stderr", new_callable=io.StringIO) as errors,
            ):
                self.assertEqual(1, verify_published_symbols.main())
                self.assertIn(".nuspec identity", errors.getvalue())
                self.assertEqual(
                    [f"{package_id}.pdb" for package_id in legacy_ids[1:]],
                    [call.args[0] for call in query.call_args_list],
                )
            self.assertEqual(release_contract.EXACT_PACKAGE_IDS, verify_published_symbols.published_package_ids("2.0.0"))


    def test_public_consumer_execution_failure_is_blocking(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            project = root / "PublicConsumer.csproj"
            project.write_text("<Project />\n", encoding="utf-8")
            config = root / "NuGet.Config"
            config.write_text("<configuration />\n", encoding="utf-8")
            failure = subprocess.CalledProcessError(9, ["dotnet", "PublicConsumer.dll"])
            with (
                mock.patch.object(validate_consumer_packages, "run_dotnet", side_effect=[None, None, failure]) as run_dotnet,
                mock.patch.object(validate_consumer_packages, "verify_candidate_packages"),
            ):
                with self.assertRaises(subprocess.CalledProcessError) as raised:
                    validate_consumer_packages.validate_consumer(project, config, {}, False, root, "1.0.0")
            self.assertEqual(9, raised.exception.returncode)
            executed = run_dotnet.call_args_list[2].args[0]
            self.assertEqual([str(root / "bin/Release/net11.0/PublicConsumer.dll"), "1.0.0"], executed)


    def test_local_package_source_is_xml_attribute_escaped(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            package_source = root / 'feed & "quoted"'
            config = validate_consumer_packages.write_nuget_config(root / "consumer", package_source)
            document = ElementTree.parse(config)
            source = document.find(".//add[@key='local-conversations']")
            self.assertIsNotNone(source)
            self.assertEqual(str(package_source), source.attrib["value"])

    def test_consumers_reference_the_exact_five_candidate_packages(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            version = "2.1.0-candidate"
            public = validate_consumer_packages.write_public_consumer(root, version)
            testing = validate_consumer_packages.write_testing_consumer(root, version, {
                "Microsoft.NET.Test.Sdk": "18.12.0", "xunit.v3": "4.0.3", "xunit.runner.visualstudio": "4.0.1",
            })
            candidates = []
            for project in (public, testing):
                for reference in ElementTree.parse(project).findall(".//PackageReference"):
                    identity = reference.attrib["Include"]
                    if identity.startswith("Hexalith.Conversations"):
                        candidates.append(identity)
                        self.assertEqual(f"[{version}]", reference.attrib["Version"], identity)
            self.assertCountEqual(release_contract.EXACT_PACKAGE_IDS, candidates)

    @staticmethod
    def write_fixture_package(feed: Path, identity: str, version: str, dependencies: str = "") -> None:
        with zipfile.ZipFile(feed / f"{identity}.{version}.nupkg", "w") as archive:
            archive.writestr(f"{identity}.nuspec", (
                f"<package><metadata><id>{identity}</id><version>{version}</version>"
                f"<authors>Hexalith</authors><description>{feed.name}</description>"
                f"{dependencies}</metadata></package>"
            ))
            archive.writestr("lib/net11.0/_._", b"")

    def test_candidate_package_version_requires_supported_semver(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            for version, diagnostic in (
                ("1.0", "not a supported semantic version"),
                ("1.0.0-01", "padded numeric prerelease identifier"),
            ):
                with self.subTest(version=version):
                    feed = Path(temporary) / version
                    feed.mkdir()
                    for identity in release_contract.EXACT_PACKAGE_IDS:
                        self.write_fixture_package(feed, identity, version)
                    with self.assertRaisesRegex(ValueError, diagnostic):
                        validate_consumer_packages.package_version(feed)

    def test_candidate_package_verifier_rejects_unqualified_restore_assets(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            packages = root / "packages"
            candidate = root / "candidate"
            candidate.mkdir()
            candidate_alias = root / "candidate-alias"
            candidate_alias.symlink_to(candidate, target_is_directory=True)
            package_id = release_contract.EXACT_PACKAGE_IDS[0]
            version = "1.0.0"
            identity = f"{package_id}/{version}"
            relative_path = f"{package_id.lower()}/{version}"
            project = root / "Consumer.csproj"
            project.write_text(
                f'<Project><ItemGroup><PackageReference Include="{package_id}" />'
                '</ItemGroup></Project>', encoding="utf-8",
            )
            library = {"type": "package", "path": relative_path}
            assets_file = root / "obj/project.assets.json"
            metadata_file = packages / relative_path / ".nupkg.metadata"

            def write_restore_result(folders, libraries, source):
                validate_consumer_packages.write_text(assets_file, json.dumps({
                    "packageFolders": dict.fromkeys(map(str, folders), {}),
                    "libraries": libraries,
                }))
                validate_consumer_packages.write_text(metadata_file, json.dumps({"source": str(source)}))

            write_restore_result([packages], {identity: library}, candidate)
            validate_consumer_packages.verify_candidate_packages(project, packages, candidate_alias, version)
            for folders, libraries, source, diagnostic in (
                ([packages, root / "fallback"], {identity: library}, candidate, "outside the isolated cache"),
                ([packages], {identity: library}, root / "published", "did not come from the candidate feed"),
                ([packages], {f"{package_id}/2.0.0": library}, candidate, "unexpected candidate package"),
                ([packages], {identity: library | {"type": "project"}}, candidate, "unexpected candidate package"),
                ([packages], {identity: library | {"path": "other"}}, candidate, "unexpected candidate package"),
                ([packages], {}, candidate, "missing candidate package"),
            ):
                with self.subTest(folders=folders, libraries=libraries, source=source):
                    write_restore_result(folders, libraries, source)
                    with self.assertRaisesRegex(ValueError, diagnostic):
                        validate_consumer_packages.verify_candidate_packages(project, packages, candidate_alias, version)

    def config_with_local_published_feed(self, config: Path, published: Path) -> ElementTree.ElementTree:
        document = ElementTree.parse(config)
        published_source = document.find(".//packageSources/add[@key='nuget.org']")
        self.assertEqual("https://api.nuget.org/v3/index.json", published_source.attrib["value"])
        published_source.set("value", str(published))
        del published_source.attrib["protocolVersion"]
        return document

    def test_consumer_entry_point_restores_from_candidate_feed_into_two_empty_caches(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary).resolve()
            candidate, published = root / "candidate", root / "published"
            version = "1.0.0"
            dependency = "Hexalith.Conversations.PublishedDependency"
            test_tools = dict.fromkeys(CONSUMER_TEST_TOOLS, version)
            for feed, identities in (
                (candidate, release_contract.EXACT_PACKAGE_IDS),
                (published, (*release_contract.EXACT_PACKAGE_IDS, dependency, *test_tools)),
            ):
                feed.mkdir()
                for identity in identities:
                    dependencies = ""
                    if identity in release_contract.EXACT_PACKAGE_IDS:
                        dependencies = f'<dependencies><dependency id="{dependency}" version="[{version}]" /></dependencies>'
                    self.write_fixture_package(feed, identity, version, dependencies)

            write_config = validate_consumer_packages.write_nuget_config

            def use_local_published_feed(destination, packages):
                config = write_config(destination, packages)
                document = self.config_with_local_published_feed(config, published)
                candidate_patterns = document.findall(".//packageSourceMapping/packageSource[@key='local-conversations']/package")
                self.assertCountEqual(release_contract.EXACT_PACKAGE_IDS, [row.attrib["pattern"] for row in candidate_patterns])
                document.write(config, encoding="utf-8", xml_declaration=True)
                return config

            work = root / "consumers"
            ambient_packages = root / "ambient"
            seed = root / "Seed.csproj"
            seed.write_text(
                '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net11.0</TargetFramework>'
                '</PropertyGroup><ItemGroup><PackageReference Include="Hexalith.Conversations" Version="[1.0.0]" />'
                '</ItemGroup></Project>', encoding="utf-8",
            )
            run_dotnet = validate_consumer_packages.run_dotnet
            run_dotnet(
                ["restore", str(seed), "--source", str(published), "--packages", str(ambient_packages)],
                root, validate_consumer_packages.isolated_consumer_environment(os.environ.copy()),
            )
            cached_copy = ambient_packages / "hexalith.conversations/1.0.0/hexalith.conversations.1.0.0.nupkg"
            published_bytes = (published / "Hexalith.Conversations.1.0.0.nupkg").read_bytes()
            self.assertEqual(published_bytes, cached_copy.read_bytes())
            for extension in ("props", "targets"):
                (root / f"Directory.Build.{extension}").write_text(
                    f'<Project><Target Name="RejectAncestorBuild{extension}" BeforeTargets="CollectPackageReferences">'
                    f'<Error Text="Inherited Directory.Build.{extension}" /></Target></Project>',
                    encoding="utf-8",
                )
            (root / "Directory.Packages.props").write_text(
                '<Project><PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>'
                '</PropertyGroup></Project>',
                encoding="utf-8",
            )
            (root / "Directory.Build.rsp").write_text(
                f'-p:DirectoryBuildPropsPath="{root / "Directory.Build.props"}"\n',
                encoding="utf-8",
            )
            cache_paths = []
            restored_candidates = set()
            candidate_ids = {item.lower(): item for item in release_contract.EXACT_PACKAGE_IDS}

            def exercise_real_consumer(arguments, directory, environment):
                if arguments[0] == "build":
                    # Evaluate the build imports using the fixture package metadata.
                    run_dotnet([*arguments, "-target:CollectPackageReferences"], directory, environment)
                    return
                if arguments[0] != "restore":
                    return
                packages = Path(arguments[arguments.index("--packages") + 1])
                http_cache = Path(environment["NUGET_HTTP_CACHE_PATH"])
                self.assertEqual(packages, Path(environment["NUGET_PACKAGES"]))
                self.assertTrue(packages.is_relative_to(directory) and http_cache.is_relative_to(directory))
                self.assertFalse(packages.exists())
                self.assertFalse(http_cache.exists())
                cache_paths.append((packages, http_cache))
                run_dotnet(arguments, directory, environment)
                for metadata_path in packages.glob("*/*/.nupkg.metadata"):
                    package = metadata_path.parent
                    identity = package.parent.name
                    source = Path(json.loads(metadata_path.read_bytes())["source"])
                    expected_source = candidate if identity in candidate_ids else published
                    self.assertEqual(expected_source, source, identity)
                    if expected_source == candidate:
                        restored_candidates.add(identity)
                        self.assertEqual(
                            (candidate / f"{candidate_ids[identity]}.{version}.nupkg").read_bytes(),
                            (package / f"{identity}.{version}.nupkg").read_bytes(),
                        )
                self.assertTrue((packages / dependency.lower() / version / ".nupkg.metadata").is_file())

            with (
                mock.patch.dict(os.environ, {
                    "RestorePackagesPath": str(ambient_packages), "RestoreFallbackFolders": str(ambient_packages),
                    "RestoreAdditionalProjectFallbackFolders": str(ambient_packages),
                    "NUGET_FALLBACK_PACKAGES": str(ambient_packages), "NUGET_PACKAGES": str(ambient_packages),
                    "NUGET_HTTP_CACHE_PATH": str(ambient_packages),
                    "DirectoryBuildPropsPath": str(root / "Directory.Build.props"),
                    "directorybuildtargetspath": str(root / "Directory.Build.targets"),
                    "DIRECTORYPACKAGESPROPSPATH": str(root / "Directory.Packages.props"),
                }),
                mock.patch.object(sys, "argv", ["validate-consumer-package-references.py", str(candidate), "--work-directory", str(work)]),
                mock.patch.object(validate_consumer_packages, "catalog_versions", return_value=test_tools),
                mock.patch.object(validate_consumer_packages, "write_nuget_config", side_effect=use_local_published_feed),
                mock.patch.object(validate_consumer_packages, "run_dotnet", side_effect=exercise_real_consumer),
            ):
                self.assertEqual(0, validate_consumer_packages.main())
            self.assertEqual(2, len(cache_paths))
            self.assertEqual(4, len({path for pair in cache_paths for path in pair}))
            self.assertEqual(set(candidate_ids), restored_candidates)
            self.assertEqual(published_bytes, cached_copy.read_bytes())

    def test_consumer_entry_point_rejects_an_exact_version_from_the_wrong_feed_before_build(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            candidate, published = root / "candidate", root / "published"
            version = "1.0.0"
            test_tools = dict.fromkeys(CONSUMER_TEST_TOOLS, version)
            cases = {
                "Hexalith.Conversations": Path("public-consumer/PublicConsumer.csproj"),
                "Hexalith.Conversations.Testing": Path("testing-consumer/TestingConsumer.csproj"),
            }
            candidate.mkdir()
            published.mkdir()
            for identity in release_contract.EXACT_PACKAGE_IDS:
                self.write_fixture_package(candidate, identity, version)
            for identity in (*cases, *test_tools):
                self.write_fixture_package(published, identity, version)

            write_config = validate_consumer_packages.write_nuget_config
            run_dotnet = validate_consumer_packages.run_dotnet
            for misplaced_identity, relative_project in cases.items():
                with self.subTest(consumer=relative_project.name):
                    work = root / relative_project.stem
                    project = (work / relative_project).resolve()

                    def route_one_package_to_published_feed(destination, packages):
                        config = write_config(destination, packages)
                        document = self.config_with_local_published_feed(config, published)
                        mapping = document.find(".//packageSourceMapping/packageSource[@key='local-conversations']")
                        mapping.remove(mapping.find(f"./package[@pattern='{misplaced_identity}']"))
                        document.write(config, encoding="utf-8", xml_declaration=True)
                        return config

                    def restore_fixture_consumer(arguments, directory, environment):
                        if arguments[0] == "restore":
                            run_dotnet(arguments, directory, environment)
                        else:
                            # Only the preceding valid public consumer may reach its stubbed build and run.
                            self.assertNotEqual(project.parent, directory, "consumer proceeded beyond provenance verification")
                            self.assertEqual("public-consumer", directory.name)

                    with (
                        mock.patch.object(sys, "argv", ["validate-consumer-package-references.py", str(candidate), "--work-directory", str(work)]),
                        mock.patch.object(validate_consumer_packages, "catalog_versions", return_value=test_tools),
                        mock.patch.object(validate_consumer_packages, "write_nuget_config", side_effect=route_one_package_to_published_feed),
                        mock.patch.object(validate_consumer_packages, "run_dotnet", side_effect=restore_fixture_consumer),
                        self.assertRaises(ValueError) as failure,
                    ):
                        validate_consumer_packages.main()

                    self.assertEqual(
                        f"{project.name}: {misplaced_identity}/{version} did not come from the candidate feed",
                        str(failure.exception),
                    )
                    packages = project.parent / ".nuget/packages"
                    metadata = packages / misplaced_identity.lower() / version / ".nupkg.metadata"
                    self.assertEqual(published.resolve(), Path(json.loads(metadata.read_bytes())["source"]).resolve())

    def test_unmapped_build_refuses_every_ambient_configuration(self) -> None:
        # Use the real consumer XML with an inert catalog bootstrap so absent nested
        # checkouts cannot hide the consumer's explicit missing-mapping diagnostic.
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            for name in ("Directory.Build.props", "Directory.Packages.props", "global.json"):
                (root / name).write_bytes((ROOT / name).read_bytes())
            catalog = root / "references/Hexalith.Builds/Props/Directory.Packages.props"
            catalog.parent.mkdir(parents=True)
            catalog.write_text("<Project />", encoding="utf-8")
            project = root / "Hexalith.Conversations.Contracts.csproj"
            project.write_bytes((ROOT / "src/Hexalith.Conversations.Contracts/Hexalith.Conversations.Contracts.csproj").read_bytes())
            for configuration, ci in (("Debug", "false"), ("Release", "false"), ("Debug", "true")):
                result = subprocess.run(
                    ["dotnet", "msbuild", str(project), "-nologo", "-target:PrepareForBuild",
                     f"-p:Configuration={configuration}", f"-p:CI={ci}"],
                    cwd=root,
                    env=validate_consumer_packages.isolated_consumer_environment(os.environ.copy()),
                    check=False, capture_output=True, text=True,
                )
                self.assertNotEqual(0, result.returncode)
                self.assertIn("requires the Platform tool-selected source mapping", result.stdout + result.stderr)


    def test_standalone_consumers_remove_parent_mapping_imports(self) -> None:
        parent = {key: "parent-owned" for key in (
            "CustomBeforeDirectoryBuildProps", "CustomBeforeMicrosoftCommonProps", "CustomAfterMicrosoftCommonProps",
            "CustomBeforeDirectoryBuildTargets", "CustomAfterDirectoryBuildTargets",
            "CustomBeforeMicrosoftCommonTargets", "CustomAfterMicrosoftCommonTargets",
            "AfterMicrosoftNETSdkTargets", "HEXALITH_SOURCE_MAPPING_HASH",
            "Configuration", "DirectoryBuildPropsPath", "DirectoryBuildTargetsPath", "DirectoryPackagesPropsPath",
            "ManagePackageVersionsCentrally", "RestoreSources", "RestoreAdditionalProjectSources",
            "RestoreConfigFile", "RestoreLockedMode", "RestorePackagesWithLockFile", "NUGET_SCRATCH",
            "NUGET_PLUGINS_CACHE_PATH")}
        parent.update(PATH="/bin", NUGET_PACKAGES="cache", custombeforemicrosoftcommonprops="case-insensitive")
        isolated = validate_consumer_packages.isolated_consumer_environment(parent)
        self.assertEqual({"PATH": "/bin"}, isolated)
        self.assertEqual("parent-owned", parent["Configuration"])
        with tempfile.TemporaryDirectory() as temporary:
            project = validate_consumer_packages.write_public_consumer(Path(temporary), "1.0.0")
            with (
                mock.patch.object(validate_consumer_packages, "run_dotnet") as run,
                mock.patch.object(validate_consumer_packages, "verify_candidate_packages"),
            ):
                validate_consumer_packages.validate_consumer(
                    project, Path(temporary) / "NuGet.Config", isolated, False, Path(temporary), "1.0.0",
                )
            self.assertEqual(3, run.call_count)
            self.assertIn("-p:Configuration=Release", run.call_args_list[0].args[0])
            self.assertIn("-p:NuGetAuditLevel=low", run.call_args_list[0].args[0])
            self.assertEqual("Release", run.call_args_list[1].args[0][4])
            for call in run.call_args_list:
                self.assertEqual(isolated | {
                    "NUGET_PACKAGES": str(project.parent / ".nuget/packages"),
                    "NUGET_HTTP_CACHE_PATH": str(project.parent / ".nuget/http-cache"),
                }, call.args[2])


    def test_release_solution_and_projects_exclude_external_release_source_edges(self) -> None:
        solution = (ROOT / "Hexalith.Conversations.slnx").read_text(encoding="utf-8")
        self.assertNotIn("references/Hexalith.", solution)

        for project in [*ROOT.glob("src/**/*.csproj"), *ROOT.glob("tests/**/*.csproj")]:
            if project.is_relative_to(ROOT / "tests/fixtures/Hexalith.Conversations.MinimalModule"):
                # The frozen source edges are checked after conversion by the overlay tests.
                continue
            root = __import__("xml.etree.ElementTree", fromlist=["ElementTree"]).parse(project).getroot()
            for item_group in root.findall("ItemGroup"):
                for reference in item_group.findall("ProjectReference"):
                    include = reference.attrib.get("Include", "")
                    if "references\\Hexalith." in include or "$(Hexalith" in include:
                        self.assertEqual(
                            "'$(UseHexalithProjectReferences)' == 'true'",
                            item_group.attrib.get("Condition"),
                            f"external source edge is not Debug-only: {project}: {include}",
                        )

    def test_service_container_base_images_match_target_framework(self) -> None:
        projects = (
            ("src", "Hexalith.Conversations.Api"),
            ("src", "Hexalith.Conversations.Server"),
            ("tools", "Hexalith.Conversations.DeletionConformance"),
        )
        for directory, name in projects:
            with self.subTest(project=name):
                result = subprocess.run(
                    [
                        "dotnet",
                        "msbuild",
                        str(ROOT / directory / name / f"{name}.csproj"),
                        "-nologo",
                        "-target:ComputeContainerConfig",
                        "-getProperty:TargetFrameworkVersion,EnableSdkContainerSupport,"
                        "ContainerBaseRegistry,ContainerBaseName,ContainerBaseTag,ContainerUser",
                    ],
                    cwd=ROOT,
                    check=False,
                    capture_output=True,
                    text=True,
                    timeout=30,
                )
                self.assertEqual(0, result.returncode, result.stdout + result.stderr)
                properties = json.loads(result.stdout)["Properties"]
                self.assertEqual("true", properties["EnableSdkContainerSupport"].strip().lower())
                self.assertEqual("mcr.microsoft.com", properties["ContainerBaseRegistry"])
                self.assertEqual("dotnet/aspnet", properties["ContainerBaseName"])
                self.assertEqual("app", properties["ContainerUser"])
                target_version = properties["TargetFrameworkVersion"].lstrip("vV")
                version_parts = target_version.split(".")[:2]
                self.assertEqual(2, len(version_parts), f"unexpected framework version {target_version!r}")
                self.assertTrue(all(part.isdecimal() for part in version_parts), target_version)
                major_minor = ".".join(version_parts)
                base_tag = properties["ContainerBaseTag"]
                self.assertTrue(
                    base_tag == major_minor or base_tag.startswith(f"{major_minor}-"),
                    f"container tag {base_tag!r} does not match framework version {target_version!r}",
                )


if __name__ == "__main__":
    unittest.main()
