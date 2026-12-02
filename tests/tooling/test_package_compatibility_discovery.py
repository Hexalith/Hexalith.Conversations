"""Unit tests for the isolated package compatibility discovery verifier."""

from __future__ import annotations

import importlib.util
import json
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "scripts"
sys.path.insert(0, str(SCRIPTS))


def load_script_module(name: str, filename: str):
    spec = importlib.util.spec_from_file_location(name, SCRIPTS / filename)
    if spec is None or spec.loader is None:
        raise RuntimeError(f"Could not load script module: {filename}")
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


discovery = load_script_module(
    "validate_package_compatibility_discovery",
    "validate-package-compatibility-discovery.py",
)


class PackageCompatibilityDiscoveryTests(unittest.TestCase):
    def test_discovery_matrix_covers_required_boundaries_mixed_cases_and_210_wire_v1(self) -> None:
        cases = discovery.DISCOVERY_MATRIX
        self.assertEqual(len(cases), len({case.name for case in cases}))
        rebuilt = [case for case in cases if not case.published_client]
        by_pair = {(c.contracts_version, c.client_version): c for c in rebuilt}
        self.assertEqual(len(rebuilt), len(by_pair))
        self.assertEqual("mixed-supported-2.3.0-2.1.0", by_pair[("2.3.0", "2.1.0")].name)

        self.assertEqual(("supported", "2.0.0", ()), (by_pair[("2.0.0", "2.0.0")].expected_status, by_pair[("2.0.0", "2.0.0")].expected_current_version, by_pair[("2.0.0", "2.0.0")].expected_failing_fields))
        self.assertEqual(("supported", "2.1.0", ()), (by_pair[("2.1.0", "2.1.0")].expected_status, by_pair[("2.1.0", "2.1.0")].expected_current_version, by_pair[("2.1.0", "2.1.0")].expected_failing_fields))
        self.assertEqual(("supported", "2.3.0", ()), (by_pair[("2.3.0", "2.3.0")].expected_status, by_pair[("2.3.0", "2.3.0")].expected_current_version, by_pair[("2.3.0", "2.3.0")].expected_failing_fields))
        self.assertEqual(("supported", "2.3.0", ()), (by_pair[("2.3.0", "2.1.0")].expected_status, by_pair[("2.3.0", "2.1.0")].expected_current_version, by_pair[("2.3.0", "2.1.0")].expected_failing_fields))
        self.assertEqual(("deprecated", "2.3.0", ()), (by_pair[("2.3.0", "1.6.0")].expected_status, by_pair[("2.3.0", "1.6.0")].expected_current_version, by_pair[("2.3.0", "1.6.0")].expected_failing_fields))
        self.assertEqual(("unsupported", "2.3.0", ("clientPackageVersion",)), (by_pair[("2.3.0", "0.9.0")].expected_status, by_pair[("2.3.0", "0.9.0")].expected_current_version, by_pair[("2.3.0", "0.9.0")].expected_failing_fields))
        self.assertEqual(("unsupported", "2.3.0", ("contractsPackageVersion",)), (by_pair[("3.0.0", "2.3.0")].expected_status, by_pair[("3.0.0", "2.3.0")].expected_current_version, by_pair[("3.0.0", "2.3.0")].expected_failing_fields))
        self.assertEqual(("deprecated", "2.3.0", ()), (by_pair[("1.0.0", "1.0.0")].expected_status, by_pair[("1.0.0", "1.0.0")].expected_current_version, by_pair[("1.0.0", "1.0.0")].expected_failing_fields))
        self.assertEqual(("deprecated", "2.3.0", ()), (by_pair[("1.6.0", "1.6.0")].expected_status, by_pair[("1.6.0", "1.6.0")].expected_current_version, by_pair[("1.6.0", "1.6.0")].expected_failing_fields))
        self.assertEqual(("unsupported", "2.3.0", ("contractsPackageVersion", "clientPackageVersion")), (by_pair[("0.9.0", "0.9.0")].expected_status, by_pair[("0.9.0", "0.9.0")].expected_current_version, by_pair[("0.9.0", "0.9.0")].expected_failing_fields))
        self.assertEqual(("unsupported", "2.3.0", ("contractsPackageVersion", "clientPackageVersion")), (by_pair[("3.0.0", "3.0.0")].expected_status, by_pair[("3.0.0", "3.0.0")].expected_current_version, by_pair[("3.0.0", "3.0.0")].expected_failing_fields))
        self.assertEqual(
            ("unsupported", "2.3.0", ("contractsPackageVersion", "clientPackageVersion")),
            (
                by_pair[("2.2.4-story93.1", "2.2.4-story93.1")].expected_status,
                by_pair[("2.2.4-story93.1", "2.2.4-story93.1")].expected_current_version,
                by_pair[("2.2.4-story93.1", "2.2.4-story93.1")].expected_failing_fields,
            ),
        )

    def test_discovery_consumer_uses_exact_package_references_without_project_references(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            case = discovery.InstalledDiscoveryCase("mixed", "2.3.0", "2.1.0", "supported", "2.3.0")
            project = discovery.write_discovery_consumer(root, case)
            self.assertEqual((ROOT / "global.json").read_bytes(), (project.parent / "global.json").read_bytes())
            self.assertNotIn("ProjectReference", project.read_text(encoding="utf-8"))
            references = {
                element.attrib["Include"]: element.attrib["Version"]
                for element in ElementTree.parse(project).findall(".//PackageReference")
            }
            self.assertEqual(
                {
                    "Hexalith.Conversations.Contracts": "[2.3.0]",
                    "Hexalith.Conversations.Client": "[2.1.0]",
                },
                references,
            )

    @staticmethod
    def _write_assets(
        project: Path,
        packages: Path,
        package_folders: dict[str, object],
        resolved_versions: dict[str, str],
        source: Path | dict[str, Path | str],
    ) -> None:
        obj = project.parent / "obj"
        obj.mkdir(parents=True, exist_ok=True)
        libraries: dict[str, dict[str, str]] = {}
        for package_id, version in resolved_versions.items():
            lower_id = package_id.lower()
            meta_dir = packages / lower_id / version.lower()
            meta_dir.mkdir(parents=True, exist_ok=True)
            (meta_dir / ".nupkg.metadata").write_text(
                json.dumps({"source": str(source[package_id] if isinstance(source, dict) else source)}),
                encoding="utf-8",
            )
            libraries[f"{package_id}/{version}"] = {
                "type": "package",
                "path": f"{lower_id}/{version.lower()}",
            }
        (obj / "project.assets.json").write_text(
            json.dumps({"packageFolders": package_folders, "libraries": libraries}),
            encoding="utf-8",
        )

    def test_published_client_uses_nuget_org_with_candidate_contracts(self) -> None:
        case, = (case for case in discovery.DISCOVERY_MATRIX if case.published_client)
        self.assertEqual(
            discovery.InstalledDiscoveryCase("published-client-2.1.0-candidate-contracts", "2.3.0", "2.1.0", "supported", "2.3.0", (), True),
            case,
        )
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            project = discovery.write_discovery_consumer(root, case)
            packages = project.parent / ".nuget/packages"
            feed = root / "feed"
            versions = {discovery.CLIENT_ID: case.client_version, discovery.CONTRACTS_ID: case.contracts_version}
            sources = {discovery.CLIENT_ID: discovery.load_consumer_validator().NUGET_ORG, discovery.CONTRACTS_ID: feed}
            self._write_assets(project, packages, {str(packages): {}}, versions, sources)
            discovery.verify_installed_packages(project, packages, feed, versions, published_client=True)
            for package_id, wrong_source, diagnostic in (
                (discovery.CLIENT_ID, feed, "NuGet.org"),
                (discovery.CONTRACTS_ID, sources[discovery.CLIENT_ID], "candidate feed"),
            ):
                with self.subTest(package_id=package_id):
                    self._write_assets(project, packages, {str(packages): {}}, versions, sources | {package_id: wrong_source})
                    with self.assertRaisesRegex(ValueError, diagnostic):
                        discovery.verify_installed_packages(project, packages, feed, versions, published_client=True)

    def test_supplied_feed_qualifies_only_newer_stable_2x_without_repacking(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            feed = root / "release"
            for version in ("1.6.0", "2.0.0", "2.1.0", "2.1.1", "2.4.0", "2.4.0-preview.1", "3.0.0"):
                with (
                    self.subTest(version=version),
                    mock.patch.object(discovery.load_consumer_validator(), "package_version", return_value=version),
                    mock.patch.object(discovery, "pack_contracts_and_client") as pack,
                    mock.patch.object(discovery, "run_isolated_case") as qualify,
                ):
                    self.assertEqual(0, discovery.run_matrix(work_directory=root / version, published_client_feed=feed))
                    pack.assert_not_called()
                    if version in ("2.1.1", "2.4.0"):
                        qualify.assert_called_once()
                        self.assertEqual(feed, qualify.call_args.args[1])
                        self.assertEqual(discovery.published_client_case(version), qualify.call_args.args[3])
                    else:
                        qualify.assert_not_called()

    def test_verify_installed_packages_proves_single_version_and_rejects_leaks_and_extras(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            feed = root / "feed"
            foreign_feed = root / "foreign-feed"
            feed.mkdir()
            foreign_feed.mkdir()

            case = discovery.InstalledDiscoveryCase("single", "2.1.0", "2.1.0", "supported", "2.1.0")
            project = discovery.write_discovery_consumer(root, case)
            packages = project.parent / ".nuget" / "packages"
            expected = {
                "Hexalith.Conversations.Contracts": "2.1.0",
                "Hexalith.Conversations.Client": "2.1.0",
            }

            # Unresolved relative-style feed path must resolve cleanly and pass.
            self._write_assets(project, packages, {str(packages): {}}, expected, feed)
            discovery.verify_installed_packages(project, packages, feed / "." / ".."/ "feed", expected)

            # Reject cache leak outside isolated cache.
            self._write_assets(project, packages, {str(packages): {}, str(root / "leaked"): {}}, expected, feed)
            with self.assertRaisesRegex(ValueError, "outside the isolated cache"):
                discovery.verify_installed_packages(project, packages, feed, expected)

            # Reject unexpected extra candidate package in single-version case.
            with_extra = expected | {"Hexalith.Conversations": "2.1.0"}
            self._write_assets(project, packages, {str(packages): {}}, with_extra, feed)
            with self.assertRaisesRegex(ValueError, "unexpected candidate package"):
                discovery.verify_installed_packages(project, packages, feed, expected)

            # Reject version mismatch.
            mismatched = {"Hexalith.Conversations.Contracts": "2.1.0", "Hexalith.Conversations.Client": "2.3.0"}
            self._write_assets(project, packages, {str(packages): {}}, mismatched, feed)
            with self.assertRaisesRegex(ValueError, "unexpected candidate package"):
                discovery.verify_installed_packages(project, packages, feed, expected)

            # Reject package restored from foreign feed.
            self._write_assets(project, packages, {str(packages): {}}, expected, foreign_feed)
            with self.assertRaisesRegex(ValueError, "did not come from the candidate feed"):
                discovery.verify_installed_packages(project, packages, feed, expected)

    def test_verify_installed_packages_proves_mixed_versions_and_rejects_cache_or_feed_leaks(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            feed = root / "feed"
            foreign_feed = root / "foreign-feed"
            feed.mkdir()
            foreign_feed.mkdir()

            case = discovery.InstalledDiscoveryCase("mixed", "2.3.0", "2.1.0", "supported", "2.3.0")
            project = discovery.write_discovery_consumer(root, case)
            packages = project.parent / ".nuget" / "packages"
            expected = {
                "Hexalith.Conversations.Contracts": "2.3.0",
                "Hexalith.Conversations.Client": "2.1.0",
            }
            self._write_assets(project, packages, {str(packages): {}}, expected, feed)
            discovery.verify_installed_packages(project, packages, feed, expected)

            # Reject cache leak outside isolated cache.
            self._write_assets(project, packages, {str(packages): {}, str(root / "leaked-cache"): {}}, expected, feed)
            with self.assertRaisesRegex(ValueError, "outside the isolated cache"):
                discovery.verify_installed_packages(project, packages, feed, expected)

            # Reject version mismatch.
            self._write_assets(
                project,
                packages,
                {str(packages): {}},
                {"Hexalith.Conversations.Contracts": "2.3.0", "Hexalith.Conversations.Client": "2.3.0"},
                feed,
            )
            with self.assertRaisesRegex(ValueError, "unexpected candidate package"):
                discovery.verify_installed_packages(project, packages, feed, expected)

            # Reject package restored from a foreign feed.
            self._write_assets(project, packages, {str(packages): {}}, expected, foreign_feed)
            with self.assertRaisesRegex(ValueError, "did not come from the candidate feed"):
                discovery.verify_installed_packages(project, packages, feed, expected)
