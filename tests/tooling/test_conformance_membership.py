"""Stdlib unittest suite for scripts/verify-conformance-membership.py.

Runs without pytest or uv so .github/actions/after-unit-tests/action.yml executes it
directly in routine CI alongside the live Release product membership check.
"""

from __future__ import annotations

import copy
import csv
from datetime import datetime, timedelta, timezone
import importlib.util
import json
from pathlib import Path
import shutil
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest import mock
from uuid import UUID
import xml.etree.ElementTree as ET


ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / "scripts/verify-conformance-membership.py"
DECISIONS_PATH = ROOT / "docs/release-evidence/conformance-membership-decisions-v1.json"
CSV_PATH = ROOT / "_bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv"
TRX_NS = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"


def _load_verifier():
    spec = importlib.util.spec_from_file_location("_verify_conformance_membership_under_test", SCRIPT)
    assert spec is not None and spec.loader is not None
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


VERIFIER = _load_verifier()


def _synthetic_trx_xml(
    *,
    assembly_name: str,
    cases: list[tuple[str, str, str, str]],
    run_id: str,
    start_utc: datetime,
    finish_utc: datetime,
    code_base_dir: Path,
    summary_outcome: str = "Completed",
    override_counters: dict[str, str] | None = None,
    duplicate_test_id: bool = False,
) -> bytes:
    """Build a valid TRX document where each row is (test_name, class_name, method_name, outcome)."""
    ET.register_namespace("", TRX_NS)
    tag = lambda name: f"{{{TRX_NS}}}{name}"
    root = ET.Element(tag("TestRun"), {"id": run_id, "name": f"synthetic@{assembly_name}"})
    ET.SubElement(
        root,
        tag("Times"),
        {
            "creation": start_utc.isoformat(),
            "queuing": start_utc.isoformat(),
            "start": start_utc.isoformat(),
            "finish": finish_utc.isoformat(),
        },
    )
    ET.SubElement(root, tag("TestSettings"), {"name": "default", "id": str(UUID(int=999999))})

    results_el = ET.SubElement(root, tag("Results"))
    defs_el = ET.SubElement(root, tag("TestDefinitions"))
    entries_el = ET.SubElement(root, tag("TestEntries"))
    lists_el = ET.SubElement(root, tag("TestLists"))
    list_id = str(UUID(int=888888))
    ET.SubElement(lists_el, tag("TestList"), {"name": "All Loaded Results", "id": list_id})

    code_base = str(code_base_dir / f"{assembly_name}.dll")
    passed = 0
    failed = 0
    not_executed = 0

    for idx, (test_name, class_name, method_name, outcome) in enumerate(cases, start=1):
        tid = str(UUID(int=1 if duplicate_test_id else idx))
        eid = str(UUID(int=100000 + idx))
        if outcome == "Passed":
            passed += 1
        elif outcome == "Failed":
            failed += 1
        else:
            not_executed += 1

        ET.SubElement(
            results_el,
            tag("UnitTestResult"),
            {
                "executionId": eid,
                "testId": tid,
                "testName": test_name,
                "computerName": "synthetic-host",
                "duration": "00:00:00.0010000",
                "startTime": start_utc.isoformat(),
                "endTime": finish_utc.isoformat(),
                "testType": str(UUID(int=777777)),
                "outcome": outcome,
                "testListId": list_id,
                "relativeResultsDirectory": eid,
            },
        )
        ut = ET.SubElement(defs_el, tag("UnitTest"), {"name": test_name, "storage": code_base, "id": tid})
        ET.SubElement(ut, tag("Execution"), {"id": eid})
        ET.SubElement(
            ut,
            tag("TestMethod"),
            {
                "codeBase": code_base,
                "adapterTypeName": f"executor://{run_id}/xunit.v3/4.0.3",
                "className": class_name,
                "name": method_name,
            },
        )
        ET.SubElement(
            entries_el,
            tag("TestEntry"),
            {"testId": tid, "executionId": eid, "testListId": list_id},
        )

    summary_el = ET.SubElement(root, tag("ResultSummary"), {"outcome": summary_outcome})
    counters = {
        "total": str(len(cases)),
        "executed": str(passed + failed),
        "passed": str(passed),
        "failed": str(failed),
        "error": "0",
        "timeout": "0",
        "aborted": "0",
        "inconclusive": "0",
        "passedButRunAborted": "0",
        "notRunnable": "0",
        "notExecuted": str(not_executed),
        "disconnected": "0",
        "warning": "0",
        "completed": "0",
        "inProgress": "0",
        "pending": "0",
    }
    if override_counters:
        counters.update(override_counters)
    ET.SubElement(summary_el, tag("Counters"), counters)
    return ET.tostring(root, encoding="utf-8", xml_declaration=True)


def _split_class_method(method_fqn: str) -> tuple[str, str]:
    cls, method = method_fqn.rsplit(".", 1)
    return cls, method


def _build_tier_cases(
    *,
    mode: str,
    floor: dict[str, dict[str, str]],
    review_lane_only: set[str],
    reviewed_additions: dict[tuple[str, str, str], dict],
    escape_internal_quotes: bool = True,
) -> tuple[list[tuple[str, str, str, str]], list[tuple[str, str, str, str]]]:
    portable_rows: list[tuple[str, str, str, str]] = []
    internal_rows: list[tuple[str, str, str, str]] = []
    for case_id, entry in sorted(floor.items()):
        if mode == "product" and case_id in review_lane_only:
            continue
        cls, method = _split_class_method(entry["method"])
        display = case_id
        if escape_internal_quotes and entry["tier"] == "module-internal" and '"' in display:
            display = display.replace('"', r'\"')
        row = (display, cls, method, "Passed")
        if entry["tier"] == "portable":
            portable_rows.append(row)
        else:
            internal_rows.append(row)

    allowed_lanes = {"product"} if mode == "product" else {"product", "review"}
    for (tier, cls, method), row_meta in sorted(reviewed_additions.items()):
        if row_meta["lane"] not in allowed_lanes:
            continue
        count = row_meta["expectedCaseCount"]
        for i in range(count):
            if count == 1:
                display = f"{cls}.{method}"
            elif method == "LegacyParameterNormalizationShouldRefuseOtherAssemblyIdentities" and i < 2:
                # Deliberately reproduce xUnit v3's truncated colliding display label for two distinct inputs.
                display = f'{cls}.{method}(legacyParameterType: "System.Collections.Generic.IReadOnlyList`1[[Hexali...")'
            else:
                display = f"{cls}.{method}(case: {i})"
            row = (display, cls, method, "Passed")
            if tier == "portable":
                portable_rows.append(row)
            else:
                internal_rows.append(row)

    return portable_rows, internal_rows


class ConformanceMembershipTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.accepted_candidate, cls.floor = VERIFIER.load_story_92_floor(ROOT)
        cls.frozen_couplings = VERIFIER.load_frozen_server_couplings(ROOT)
        cls.bundle = VERIFIER.load_decisions_and_dispositions(
            ROOT, cls.floor, cls.frozen_couplings, DECISIONS_PATH
        )
        cls.review_lane_only = set(cls.bundle["reviewLaneOnly"].keys())
        cls.reviewed_additions = cls.bundle["reviewedAdditions"]
        with CSV_PATH.open(encoding="utf-8", newline="") as stream:
            cls.dec17_missing_ids = [row["case_id"] for row in csv.DictReader(stream)]

    def _write_pair(
        self,
        tmp: Path,
        portable_rows: list[tuple[str, str, str, str]],
        internal_rows: list[tuple[str, str, str, str]],
        *,
        start_utc: datetime | None = None,
        finish_utc: datetime | None = None,
        portable_summary: str = "Completed",
        internal_summary: str = "Completed",
        portable_counters: dict[str, str] | None = None,
        portable_dup_tid: bool = False,
    ) -> tuple[Path, Path, Path, Path]:
        now = start_utc or datetime.now(timezone.utc)
        end = finish_utc or (now + timedelta(seconds=1))
        p_dll = tmp / f"{VERIFIER.PORTABLE_ASSEMBLY}.dll"
        i_dll = tmp / f"{VERIFIER.INTERNAL_ASSEMBLY}.dll"
        p_dll.write_bytes(b"synthetic-portable-dll")
        i_dll.write_bytes(b"synthetic-internal-dll")
        p_trx = tmp / "portable.trx"
        i_trx = tmp / "internal.trx"
        p_trx.write_bytes(
            _synthetic_trx_xml(
                assembly_name=VERIFIER.PORTABLE_ASSEMBLY,
                cases=portable_rows,
                run_id=str(UUID(int=11)),
                start_utc=now,
                finish_utc=end,
                code_base_dir=tmp,
                summary_outcome=portable_summary,
                override_counters=portable_counters,
                duplicate_test_id=portable_dup_tid,
            )
        )
        i_trx.write_bytes(
            _synthetic_trx_xml(
                assembly_name=VERIFIER.INTERNAL_ASSEMBLY,
                cases=internal_rows,
                run_id=str(UUID(int=22)),
                start_utc=now,
                finish_utc=end,
                code_base_dir=tmp,
                summary_outcome=internal_summary,
            )
        )
        return p_trx, i_trx, p_dll, i_dll

    def test_story_92_floor_and_decisions_derive_exact_counts(self) -> None:
        self.assertEqual(len(self.floor), 415)
        self.assertEqual(len(self.dec17_missing_ids), 109)
        self.assertEqual(len(self.bundle["ordinaryRestored"]), 2)
        self.assertEqual(len(self.review_lane_only), 107)
        self.assertEqual(self.bundle["document"]["status"], "approved")
        self.assertEqual(self.bundle["document"]["A-1"], "closed")
        self.assertEqual(len(self.bundle["document"]["decisions"]), 1)
        self.assertEqual(
            set(self.bundle["couplingAdditions"].keys()),
            {"tests/Hexalith.Conversations.Conformance.Tests/DerivedProjectionKeyConformanceTest.cs"},
        )

    def test_clean_product_and_full_modes_pass_with_zero_defects(self) -> None:
        with TemporaryDirectory() as td:
            tmp = Path(td)
            for mode, expected_floor, expected_review, expected_add in (
                ("product", 308, 107, 95),
                ("full", 415, 0, 98),
            ):
                p_rows, i_rows = _build_tier_cases(
                    mode=mode,
                    floor=self.floor,
                    review_lane_only=self.review_lane_only,
                    reviewed_additions=self.reviewed_additions,
                )
                p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, p_rows, i_rows)
                report = VERIFIER.verify_conformance_membership(
                    ROOT,
                    mode=mode,
                    portable_trx=p_trx,
                    internal_trx=i_trx,
                    portable_dll=p_dll,
                    internal_dll=i_dll,
                    skip_msbuild=True,
                    skip_surface=True,
                )
                self.assertEqual(report["status"], "PASS", report["defects"])
                self.assertEqual(report["floor"]["passedExactlyOnce"], expected_floor)
                self.assertEqual(report["floor"]["reviewLaneOnlyAccounted"], expected_review)
                self.assertEqual(report["additions"]["observedTotal"], expected_add)
                self.assertEqual(report["suites"]["observedCount"], 14)

    def test_dec17_inputs_without_dispositions_reproduce_exact_109_unresolved_ids(self) -> None:
        dec17_missing_set = set(self.dec17_missing_ids)
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="full",
                floor=self.floor,
                review_lane_only=set(),
                reviewed_additions=self.reviewed_additions,
            )
            p_rows = [row for row in p_rows if row[0] not in dec17_missing_set]
            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, p_rows, i_rows)
            report = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="full",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                no_dispositions=True,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(report["status"], "FAIL")
            self.assertEqual(report["floor"]["passedExactlyOnce"], 306)
            self.assertEqual(report["floor"]["missingCount"], 109)
            self.assertEqual(set(report["floor"]["missing"]), dec17_missing_set)

    def test_missing_core_fixture_content_safety_flags_exact_9_ids_and_restores(self) -> None:
        core_fixture_ids = sorted(
            cid
            for cid, entry in self.floor.items()
            if entry["source"].endswith("CoreFixtureContentSafetyTest.cs")
        )
        self.assertEqual(len(core_fixture_ids), 9)
        core_set = set(core_fixture_ids)

        with TemporaryDirectory() as td:
            tmp = Path(td)
            for mode in ("product", "full"):
                p_rows, i_rows = _build_tier_cases(
                    mode=mode,
                    floor=self.floor,
                    review_lane_only=self.review_lane_only,
                    reviewed_additions=self.reviewed_additions,
                )
                dropped = [row for row in p_rows if row[0] not in core_set]
                p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, dropped, i_rows)
                report = VERIFIER.verify_conformance_membership(
                    ROOT,
                    mode=mode,
                    portable_trx=p_trx,
                    internal_trx=i_trx,
                    portable_dll=p_dll,
                    internal_dll=i_dll,
                    skip_msbuild=True,
                    skip_surface=True,
                )
                self.assertEqual(report["status"], "FAIL")
                self.assertEqual(report["floor"]["missingCount"], 9)
                self.assertEqual(report["floor"]["missing"], core_fixture_ids)

                # Restoring the 9 cases passes cleanly.
                p_trx_ok, i_trx_ok, p_dll_ok, i_dll_ok = self._write_pair(tmp, p_rows, i_rows)
                restored = VERIFIER.verify_conformance_membership(
                    ROOT,
                    mode=mode,
                    portable_trx=p_trx_ok,
                    internal_trx=i_trx_ok,
                    portable_dll=p_dll_ok,
                    internal_dll=i_dll_ok,
                    skip_msbuild=True,
                    skip_surface=True,
                )
                self.assertEqual(restored["status"], "PASS", restored["defects"])

    def test_row96_corroboration_alone_cannot_grant_portable_credit(self) -> None:
        row96_id = "Hexalith.Conversations.Conformance.Tests.SuccessMetricReportAndAttestationValidationTest.SignablePayloadHashShouldMatchSourceArtifactManifest"
        self.assertIn(row96_id, self.floor)
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="full",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            p_rows = [row for row in p_rows if row[0] != row96_id]
            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, p_rows, i_rows)
            report = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="full",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(report["status"], "FAIL")
            self.assertEqual(report["floor"]["missing"], [row96_id])

    def test_duplicate_execution_fails(self) -> None:
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="product",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            target = p_rows[0]
            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, [*p_rows, target], i_rows)
            report = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(report["status"], "FAIL")
            self.assertEqual(report["floor"]["duplicated"], [target[0]])
            self.assertIn("DUPLICATE_EXECUTION", {d["code"] for d in report["defects"]})

    def test_unreviewed_tier_move_fails(self) -> None:
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="product",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            moved = next(row for row in p_rows if row[0] in self.floor)
            p_rows.remove(moved)
            i_rows.append(moved)
            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, p_rows, i_rows)
            report = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(report["status"], "FAIL")
            self.assertEqual(report["floor"]["moved"], [moved[0]])
            self.assertIn("UNREVIEWED_TIER_MOVE", {d["code"] for d in report["defects"]})

    def test_skipped_and_failed_cases_fail(self) -> None:
        for outcome in ("Failed", "NotExecuted"):
            with self.subTest(outcome=outcome), TemporaryDirectory() as td:
                tmp = Path(td)
                p_rows, i_rows = _build_tier_cases(
                    mode="product",
                    floor=self.floor,
                    review_lane_only=self.review_lane_only,
                    reviewed_additions=self.reviewed_additions,
                )
                idx = next(i for i, row in enumerate(p_rows) if row[0] in self.floor)
                name, cls_name, method_name, _ = p_rows[idx]
                p_rows[idx] = (name, cls_name, method_name, outcome)
                p_trx, i_trx, p_dll, i_dll = self._write_pair(
                    tmp,
                    p_rows,
                    i_rows,
                    portable_summary="Failed" if outcome == "Failed" else "Completed",
                )
                report = VERIFIER.verify_conformance_membership(
                    ROOT,
                    mode="product",
                    portable_trx=p_trx,
                    internal_trx=i_trx,
                    portable_dll=p_dll,
                    internal_dll=i_dll,
                    skip_msbuild=True,
                    skip_surface=True,
                )
                self.assertEqual(report["status"], "FAIL")
                self.assertEqual(report["floor"]["nonPassing"], [name])
                self.assertIn("NON_PASSING_CASE", {d["code"] for d in report["defects"]})

    def test_stale_and_altered_trx_receipts_and_assembly_digest_fail(self) -> None:
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="product",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            old_time = datetime(2020, 1, 1, 0, 0, 0, tzinfo=timezone.utc)
            p_trx, i_trx, p_dll, i_dll = self._write_pair(
                tmp, p_rows, i_rows, start_utc=old_time, finish_utc=old_time + timedelta(seconds=1)
            )
            stale = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
                not_before=datetime(2026, 12, 20, 0, 0, 0, tzinfo=timezone.utc),
            )
            self.assertEqual(stale["status"], "FAIL")
            self.assertIn("STALE_RECEIPT", {d["code"] for d in stale["defects"]})

            # Wrong assembly SHA-256 must fail.
            p_trx2, i_trx2, p_dll2, i_dll2 = self._write_pair(tmp, p_rows, i_rows)
            bad_sha = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx2,
                internal_trx=i_trx2,
                portable_dll=p_dll2,
                internal_dll=i_dll2,
                skip_msbuild=True,
                skip_surface=True,
                expected_portable_sha256="0" * 64,
            )
            self.assertEqual(bad_sha["status"], "FAIL")
            self.assertIn("ASSEMBLY_DIGEST_MISMATCH", {d["code"] for d in bad_sha["defects"]})

            # Altered TRX with RunInfos / broken bijection / duplicate testId must fail closed.
            altered = tmp / "altered.trx"
            root = ET.fromstring(p_trx2.read_bytes())
            ET.SubElement(root.find(f"{{{TRX_NS}}}ResultSummary"), f"{{{TRX_NS}}}RunInfos")
            altered.write_bytes(ET.tostring(root, encoding="utf-8", xml_declaration=True))
            with self.assertRaises(VERIFIER.MembershipError) as ctx:
                VERIFIER.verify_conformance_membership(
                    ROOT,
                    mode="product",
                    portable_trx=altered,
                    internal_trx=i_trx2,
                    portable_dll=p_dll2,
                    internal_dll=i_dll2,
                    skip_msbuild=True,
                    skip_surface=True,
                )
            self.assertEqual(ctx.exception.code, "INVALID_TRX")

            # Duplicate testId must fail closed.
            p_dup, i_ok, p_dll3, i_dll3 = self._write_pair(tmp, p_rows, i_rows, portable_dup_tid=True)
            with self.assertRaises(VERIFIER.MembershipError) as ctx_dup:
                VERIFIER.verify_conformance_membership(
                    ROOT,
                    mode="product",
                    portable_trx=p_dup,
                    internal_trx=i_ok,
                    portable_dll=p_dll3,
                    internal_dll=i_dll3,
                    skip_msbuild=True,
                    skip_surface=True,
                )
            self.assertIn(ctx_dup.exception.code, {"INVALID_TRX", "DUPLICATE_TEST_ID"})

    def test_colliding_theory_labels_stay_distinct_by_test_id(self) -> None:
        method = "LegacyParameterNormalizationShouldRefuseOtherAssemblyIdentities"
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="product",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            colliding = [row for row in p_rows if row[2] == method]
            self.assertEqual(len(colliding), 3)
            # Two of the three rows share the exact same truncated display name.
            self.assertEqual(len({row[0] for row in colliding}), 2)

            # Dropping one colliding input drops unique testIds from 3 to 2 -> must fail.
            reduced = list(p_rows)
            reduced.remove(colliding[0])
            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, reduced, i_rows)
            report = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(report["status"], "FAIL")
            self.assertIn("REVIEWED_ADDITION_COUNT_MISMATCH", {d["code"] for d in report["defects"]})

    def test_reviewed_addition_never_offsets_missing_baseline_case(self) -> None:
        with TemporaryDirectory() as td:
            tmp = Path(td)
            decisions = copy.deepcopy(self.bundle["document"])
            decisions["reviewedAdditions"].append(
                {
                    "tier": "portable",
                    "lane": "product",
                    "className": "Hexalith.Conversations.Conformance.Portable.Tests.SyntheticGrowthTest",
                    "methodName": "ReviewedAdditionShouldNotOffsetFloor",
                    "expectedCaseCount": 2,
                    "rationale": "Synthetic reviewed addition increasing total passing count.",
                }
            )
            dec_file = tmp / "decisions.json"
            dec_file.write_text(json.dumps(decisions, indent=2) + "\n", encoding="utf-8")

            p_rows, i_rows = _build_tier_cases(
                mode="product",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            # Add 2 passing rows for the new reviewed addition, and remove 1 floor case (net +1 total passes!).
            removed_floor = next(row for row in p_rows if row[0] in self.floor)
            p_rows.remove(removed_floor)
            p_rows.append(
                (
                    "Hexalith.Conversations.Conformance.Portable.Tests.SyntheticGrowthTest.ReviewedAdditionShouldNotOffsetFloor(i: 0)",
                    "Hexalith.Conversations.Conformance.Portable.Tests.SyntheticGrowthTest",
                    "ReviewedAdditionShouldNotOffsetFloor",
                    "Passed",
                )
            )
            p_rows.append(
                (
                    "Hexalith.Conversations.Conformance.Portable.Tests.SyntheticGrowthTest.ReviewedAdditionShouldNotOffsetFloor(i: 1)",
                    "Hexalith.Conversations.Conformance.Portable.Tests.SyntheticGrowthTest",
                    "ReviewedAdditionShouldNotOffsetFloor",
                    "Passed",
                )
            )

            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, p_rows, i_rows)
            report = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                decisions_path=dec_file,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(report["status"], "FAIL")
            self.assertEqual(report["floor"]["missing"], [removed_floor[0]])
            self.assertEqual(report["additions"]["observedTotal"], 97)
            self.assertEqual(report["additions"]["expectedTotal"], 97)

            # Adding back the missing floor case makes the same reviewed addition PASS.
            p_rows.append(removed_floor)
            p_trx2, i_trx2, p_dll2, i_dll2 = self._write_pair(tmp, p_rows, i_rows)
            ok = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx2,
                internal_trx=i_trx2,
                portable_dll=p_dll2,
                internal_dll=i_dll2,
                decisions_path=dec_file,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(ok["status"], "PASS", ok["defects"])
            self.assertEqual(ok["floor"]["passedExactlyOnce"], 308)
            self.assertEqual(ok["additions"]["observedTotal"], 97)

    def test_unreviewed_addition_fails(self) -> None:
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="product",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            p_rows.append(
                (
                    "Hexalith.Conversations.Conformance.Portable.Tests.UnreviewedTest.SneakyFact",
                    "Hexalith.Conversations.Conformance.Portable.Tests.UnreviewedTest",
                    "SneakyFact",
                    "Passed",
                )
            )
            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, p_rows, i_rows)
            report = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(report["status"], "FAIL")
            self.assertIn("UNREVIEWED_ADDITION", {d["code"] for d in report["defects"]})

    def test_malformed_stale_duplicate_and_orphaned_decisions_fail(self) -> None:
        base = self.bundle["document"]
        mutations = [
            ("stale-input-digest", lambda d: d["immutableInputs"]["story92FinalRecord"].update({"sha256": "0" * 64}), "STALE_OR_TAMPERED_INPUT"),
            ("duplicate-ordinary", lambda d: d["ordinaryRestoredFromDispositionsV2"].append(copy.deepcopy(d["ordinaryRestoredFromDispositionsV2"][0])), "DUPLICATE_DECISION"),
            ("orphaned-ordinary", lambda d: d["ordinaryRestoredFromDispositionsV2"][0].update({"caseId": "No.Such.Case"}), "ORPHANED_DECISION"),
            ("duplicate-addition", lambda d: d["reviewedAdditions"].append(copy.deepcopy(d["reviewedAdditions"][0])), "DUPLICATE_DECISION"),
            ("addition-overlaps-floor", lambda d: d["reviewedAdditions"].append({
                "tier": "portable",
                "lane": "product",
                "className": next(iter(self.floor.values()))["method"].rsplit(".", 1)[0],
                "methodName": next(iter(self.floor.values()))["method"].rsplit(".", 1)[1],
                "expectedCaseCount": 1,
                "rationale": "Illegal overlap with immutable floor",
            }), "INVALID_DECISIONS"),
            ("premature-a1-closed", lambda d: d.update({"status": "pending-quality-ci-review", "A-1": "closed"}), "INVALID_DECISIONS"),
            ("approved-with-empty-decisions", lambda d: d.update({"status": "approved", "decisions": []}), "INVALID_DECISIONS"),
            ("approved-with-unapproved-coupling", lambda d: (
                d.update({
                    "status": "approved",
                    "decisions": [{
                        "approvalId": "test-approval-1",
                        "approvedOn": "2026-12-20",
                        "owner": "Quality Owner",
                        "role": "Quality / CI owner",
                        "decision": "approve",
                        "evidence": copy.deepcopy(d["immutableInputs"]["dispositionsV2Approval"]),
                    }],
                }),
                d["residualServerCouplingAdditions"][0].update({"reviewStatus": "pending-quality-ci-review"}),
            ), "INVALID_DECISIONS"),
            ("approved-with-tampered-evidence", lambda d: d["decisions"][0]["evidence"].update({"sha256": "0" * 64}), "STALE_OR_TAMPERED_INPUT"),
            ("invalid-review-status", lambda d: d["residualServerCouplingAdditions"][0].update({"reviewStatus": "rejected"}), "INVALID_DECISIONS"),
            ("blank-top-level-story", lambda d: d.update({"story": "  "}), "INVALID_DECISIONS"),
            ("invalid-prepared-on", lambda d: d.update({"preparedOn": "not-a-date"}), "INVALID_DECISIONS"),
            ("blank-ordinary-story", lambda d: d["ordinaryRestoredFromDispositionsV2"][0].update({"story": ""}), "INVALID_DECISIONS"),
            ("invalid-provenance-sha", lambda d: d["historicalProvenanceNotes"][0].update({"rebasedRevision": "not-a-sha"}), "INVALID_DECISIONS"),
            ("duplicate-coupling", lambda d: d["residualServerCouplingAdditions"].append(copy.deepcopy(d["residualServerCouplingAdditions"][0])), "DUPLICATE_DECISION"),
            ("portable-coupling", lambda d: d["residualServerCouplingAdditions"][0].update({"tier": "portable"}), "INVALID_DECISIONS"),
            ("orphaned-coupling", lambda d: d["residualServerCouplingAdditions"][0].update({"file": "tests/Hexalith.Conversations.Conformance.Tests/DoesNotExist.cs"}), "ORPHANED_DECISION"),
            ("extra-key", lambda d: d.update({"unexpected": True}), "INVALID_DECISIONS"),
        ]
        with TemporaryDirectory() as td:
            tmp = Path(td)
            for label, mutate, expected_code in mutations:
                with self.subTest(fault=label):
                    doc = copy.deepcopy(base)
                    mutate(doc)
                    path = tmp / f"{label}.json"
                    path.write_text(json.dumps(doc, indent=2) + "\n", encoding="utf-8")
                    with self.assertRaises(VERIFIER.MembershipError) as ctx:
                        VERIFIER.load_decisions_and_dispositions(ROOT, self.floor, self.frozen_couplings, path)
                    self.assertEqual(ctx.exception.code, expected_code, f"{label}: {ctx.exception}")

    def test_coupling_drift_and_portable_surface_breach_fail(self) -> None:
        with TemporaryDirectory() as td:
            fake_root = Path(td)
            portable_dir = fake_root / "tests/Hexalith.Conversations.Conformance.Portable.Tests"
            internal_dir = fake_root / "tests/Hexalith.Conversations.Conformance.Tests"
            review_dir = fake_root / "tests/review/portable"
            portable_dir.mkdir(parents=True)
            internal_dir.mkdir(parents=True)
            review_dir.mkdir(parents=True)

            # Copy live Conformance.Tests/*.cs into fake_root and inject an extra Server-importing file.
            for src in (ROOT / "tests/Hexalith.Conversations.Conformance.Tests").glob("*.cs"):
                shutil.copy2(src, internal_dir / src.name)
            (internal_dir / "UnexplainedServerCouplingTest.cs").write_text(
                "using Hexalith.Conversations.Server.Diagnostics;\n", encoding="utf-8"
            )
            # Inject a Server import into a portable source file.
            (portable_dir / "BadPortableImport.cs").write_text(
                "using Hexalith.Conversations.Server.Governance;\n", encoding="utf-8"
            )

            portable_compile = {
                "tests/Hexalith.Conversations.Conformance.Portable.Tests/BadPortableImport.cs",
                "tests/Hexalith.Conversations.Conformance.Tests/CoreFixtureContentSafetyTest.cs",
            }
            internal_compile = {
                f"tests/Hexalith.Conversations.Conformance.Tests/{p.name}"
                for p in internal_dir.glob("*.cs")
            }

            def fake_eval(_root, project, _config, *, review_lane=False):
                if project == VERIFIER.PORTABLE_PROJECT:
                    return portable_compile, fake_root / "portable.dll"
                return internal_compile, fake_root / "internal.dll"

            class FakeSurfaceMod:
                @staticmethod
                def msbuild(*_args, **_kwargs):
                    return {}

                @staticmethod
                def portable_surface(*_args, **_kwargs):
                    raise ValueError("PORTABLE_TIER_NONPORTABLE_REFERENCE: injected Server reference")

            with (
                mock.patch.object(VERIFIER, "evaluate_msbuild_compile", side_effect=fake_eval),
                mock.patch.object(VERIFIER, "load_portable_surface_module", return_value=FakeSurfaceMod),
            ):
                defects, _, summary = VERIFIER.verify_compile_and_boundaries(
                    fake_root,
                    mode="product",
                    configuration="Release",
                    required_floor={
                        cid: entry
                        for cid, entry in self.floor.items()
                        if entry["source"].endswith("CoreFixtureContentSafetyTest.cs")
                    },
                    review_lane_only={},
                    frozen_couplings=self.frozen_couplings,
                    coupling_additions=self.bundle["couplingAdditions"],
                    skip_surface=False,
                )
            codes = {d["code"] for d in defects}
            self.assertFalse(summary["portableSurfaceVerified"])
            self.assertIn("PORTABLE_SURFACE_VIOLATION", codes)
            self.assertIn("PORTABLE_SERVER_IMPORT", codes)
            self.assertIn("SERVER_COUPLING_DRIFT", codes)

    def test_tampered_or_malformed_row96_receipt_fails(self) -> None:
        v2 = json.loads((ROOT / "docs/release-evidence/conformance-case-dispositions-v2.json").read_text(encoding="utf-8"))
        row96 = v2["row96"]
        VERIFIER._verify_row96_corroboration(ROOT, row96)

        with self.assertRaises(VERIFIER.MembershipError) as ctx_credit:
            VERIFIER._verify_row96_corroboration(ROOT, {**row96, "portableCredit": True})
        self.assertEqual(ctx_credit.exception.code, "INVALID_DECISIONS")

        with self.assertRaises(VERIFIER.MembershipError) as ctx_sha:
            bad = copy.deepcopy(row96)
            bad["receipt"]["sha256"] = "0" * 64
            VERIFIER._verify_row96_corroboration(ROOT, bad)
        self.assertEqual(ctx_sha.exception.code, "STALE_OR_TAMPERED_INPUT")

        # Tampered TRX content with updated binding hash (non-Passing outcome) must still fail.
        with TemporaryDirectory() as td:
            fake_root = Path(td)
            receipt_rel = row96["receipt"]["path"]
            receipt_file = fake_root / receipt_rel
            receipt_file.parent.mkdir(parents=True)
            tampered_bytes = (ROOT / receipt_rel).read_bytes().replace(b'outcome="Passed"', b'outcome="Failed"')
            receipt_file.write_bytes(tampered_bytes)
            tampered_row = copy.deepcopy(row96)
            tampered_row["receipt"]["sha256"] = VERIFIER.sha256_bytes(tampered_bytes)
            with self.assertRaises(VERIFIER.MembershipError) as ctx_outcome:
                VERIFIER._verify_row96_corroboration(fake_root, tampered_row)
            self.assertEqual(ctx_outcome.exception.code, "INVALID_DECISIONS")

    def test_compile_source_review_source_duplicate_compile_and_surface_forwarding(self) -> None:
        with TemporaryDirectory() as td:
            fake_root = Path(td)
            (fake_root / "tests/Hexalith.Conversations.Conformance.Portable.Tests").mkdir(parents=True)
            (fake_root / "tests/Hexalith.Conversations.Conformance.Tests").mkdir(parents=True)
            (fake_root / "tests/review/portable").mkdir(parents=True)

            # Portable compile is missing CoreFixtureContentSafetyTest.cs and overlaps on an internal test file;
            # tests/review/portable is empty -> triggers MISSING_COMPILE_SOURCE, DUPLICATE_COMPILE_ITEM, MISSING_REVIEW_SOURCE.
            portable_compile = {
                "tests/Hexalith.Conversations.Conformance.Tests/SharedOverlapTest.cs",
            }
            internal_compile = {
                "tests/Hexalith.Conversations.Conformance.Tests/SharedOverlapTest.cs",
            }

            def fake_eval(_root, project, _config, *, review_lane=False):
                if project == VERIFIER.PORTABLE_PROJECT:
                    return portable_compile, fake_root / "portable.dll"
                return internal_compile, fake_root / "internal.dll"

            captured_props: list[dict[str, str] | None] = []

            class RecordingSurfaceMod:
                @staticmethod
                def msbuild(*_args, extra_properties=None, **_kwargs):
                    captured_props.append(extra_properties)
                    return {}

                @staticmethod
                def portable_surface(*_args, extra_properties=None, **_kwargs):
                    captured_props.append(extra_properties)
                    return {}

            with (
                mock.patch.object(VERIFIER, "evaluate_msbuild_compile", side_effect=fake_eval),
                mock.patch.object(VERIFIER, "load_portable_surface_module", return_value=RecordingSurfaceMod),
            ):
                defects_prod, _, summary_prod = VERIFIER.verify_compile_and_boundaries(
                    fake_root,
                    mode="product",
                    configuration="Release",
                    required_floor={
                        cid: entry
                        for cid, entry in self.floor.items()
                        if entry["source"].endswith("CoreFixtureContentSafetyTest.cs")
                    },
                    review_lane_only=self.bundle["reviewLaneOnly"],
                    frozen_couplings={},
                    coupling_additions={},
                    skip_surface=False,
                )
                self.assertTrue(summary_prod["portableSurfaceVerified"])
                self.assertEqual(captured_props, [None, None])
                prod_codes = {d["code"] for d in defects_prod}
                self.assertIn("MISSING_COMPILE_SOURCE", prod_codes)
                self.assertIn("MISSING_REVIEW_SOURCE", prod_codes)
                self.assertIn("DUPLICATE_COMPILE_ITEM", prod_codes)

                captured_props.clear()
                _, _, summary_full = VERIFIER.verify_compile_and_boundaries(
                    fake_root,
                    mode="full",
                    configuration="Release",
                    required_floor={},
                    review_lane_only={},
                    frozen_couplings={},
                    coupling_additions={},
                    skip_surface=False,
                )
                self.assertTrue(summary_full["portableSurfaceVerified"])
                self.assertEqual(
                    captured_props,
                    [{"ConformanceEvidenceReview": "true"}, {"ConformanceEvidenceReview": "true"}],
                )

    def test_suite_class_drift_fails(self) -> None:
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="product",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            p_rows.append(
                (
                    "Hexalith.Conversations.Conformance.Tests.ExtraRogueConformanceSuiteTest.ShouldTriggerDrift",
                    "Hexalith.Conversations.Conformance.Tests.ExtraRogueConformanceSuiteTest",
                    "ShouldTriggerDrift",
                    "Passed",
                )
            )
            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, p_rows, i_rows)
            report = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(report["status"], "FAIL")
            self.assertIn("SUITE_CLASS_DRIFT", {d["code"] for d in report["defects"]})

    def test_pe_revision_binding_non_head_revision_and_review_directory_metadata_faults(self) -> None:
        def make_fake_pe(rev: str) -> bytes:
            val = f"1.0.0+{rev}".encode("ascii")
            return b"MZ\x90\x00" + b"\x01\x00" + bytes([len(val)]) + val + b"\x00\x00"

        head_sha = VERIFIER.run_git(ROOT, "rev-parse", "HEAD")
        stale_sha = "0" * 40
        with TemporaryDirectory() as td:
            tmp = Path(td)
            p_rows, i_rows = _build_tier_cases(
                mode="product",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            p_trx, i_trx, p_dll, i_dll = self._write_pair(tmp, p_rows, i_rows)

            # 1. Explicit non-HEAD --revision must fail even with skip_msbuild=True.
            wrong_rev = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                revision=stale_sha,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(wrong_rev["status"], "FAIL")
            self.assertIn("REVISION_MISMATCH", {d["code"] for d in wrong_rev["defects"]})

            # 2. PE DLL with wrong embedded +<40-hex> revision must fail with REVISION_MISMATCH.
            p_dll.write_bytes(make_fake_pe(stale_sha))
            i_dll.write_bytes(make_fake_pe(head_sha))
            stale_pe = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(stale_pe["status"], "FAIL")
            self.assertIn("REVISION_MISMATCH", {d["code"] for d in stale_pe["defects"]})

            # Matching PE embedded revision passes.
            p_dll.write_bytes(make_fake_pe(head_sha))
            ok_pe = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="product",
                portable_trx=p_trx,
                internal_trx=i_trx,
                portable_dll=p_dll,
                internal_dll=i_dll,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(ok_pe["status"], "PASS", ok_pe["defects"])

            # 3. review_directory metadata faults (baselineRevision, candidateSha256, runId, null assemblySha256).
            p_full, i_full = _build_tier_cases(
                mode="full",
                floor=self.floor,
                review_lane_only=self.review_lane_only,
                reviewed_additions=self.reviewed_additions,
            )
            rev_dir = tmp / "review-capture"
            rev_dir.mkdir()
            now = datetime.now(timezone.utc)
            end = now + timedelta(seconds=1)
            p_arch = rev_dir / f"{VERIFIER.PORTABLE_ASSEMBLY}.dll"
            i_arch = rev_dir / f"{VERIFIER.INTERNAL_ASSEMBLY}.dll"
            p_arch.write_bytes(make_fake_pe(head_sha))
            i_arch.write_bytes(make_fake_pe(head_sha))
            p_trx_bytes = _synthetic_trx_xml(
                assembly_name=VERIFIER.PORTABLE_ASSEMBLY,
                cases=p_full,
                run_id=str(UUID(int=11)),
                start_utc=now,
                finish_utc=end,
                code_base_dir=rev_dir,
            )
            i_trx_bytes = _synthetic_trx_xml(
                assembly_name=VERIFIER.INTERNAL_ASSEMBLY,
                cases=i_full,
                run_id=str(UUID(int=22)),
                start_utc=now,
                finish_utc=end,
                code_base_dir=rev_dir,
            )
            (rev_dir / "Conformance.Portable.Tests.trx").write_bytes(p_trx_bytes)
            (rev_dir / "Conformance.Tests.trx").write_bytes(i_trx_bytes)
            source_obj = {"sourcesSha256": "a" * 64, "fileCount": 1, "gitlinks": {}}
            cand_sha = VERIFIER.canonical_digest(source_obj)
            base_capture = {
                "baselineRevision": head_sha,
                "source": source_obj,
                "configuration": "Release",
                "mappingSha256": "b" * 64,
                "runs": {
                    "Conformance.Portable.Tests": {
                        "candidateSha256": cand_sha,
                        "assemblySha256": VERIFIER.sha256_bytes(p_arch.read_bytes()),
                        "codeBase": str(p_arch),
                        "receiptSha256": VERIFIER.sha256_bytes(p_trx_bytes),
                        "runId": str(UUID(int=11)),
                        "started": now.isoformat(),
                        "finished": end.isoformat(),
                        "exitCode": 0,
                    },
                    "Conformance.Tests": {
                        "candidateSha256": cand_sha,
                        "assemblySha256": VERIFIER.sha256_bytes(i_arch.read_bytes()),
                        "codeBase": str(i_arch),
                        "receiptSha256": VERIFIER.sha256_bytes(i_trx_bytes),
                        "runId": str(UUID(int=22)),
                        "started": now.isoformat(),
                        "finished": end.isoformat(),
                        "exitCode": 0,
                    },
                },
            }
            (rev_dir / "capture.json").write_text(json.dumps(base_capture), encoding="utf-8")
            ok_rev = VERIFIER.verify_conformance_membership(
                ROOT,
                mode="full",
                review_directory=rev_dir,
                skip_msbuild=True,
                skip_surface=True,
            )
            self.assertEqual(ok_rev["status"], "PASS", ok_rev["defects"])

            for label, mutate, expected_code in (
                ("wrong-baseline-rev", lambda c: c.update({"baselineRevision": stale_sha}), "REVISION_MISMATCH"),
                ("mismatched-candidate-sha", lambda c: c["runs"]["Conformance.Tests"].update({"candidateSha256": "f" * 64}), "CAPTURE_METADATA_MISMATCH"),
                ("mismatched-run-id", lambda c: c["runs"]["Conformance.Portable.Tests"].update({"runId": str(UUID(int=99))}), "CAPTURE_METADATA_MISMATCH"),
                ("null-assembly-sha", lambda c: c["runs"]["Conformance.Tests"].update({"assemblySha256": None}), "ASSEMBLY_DIGEST_MISMATCH"),
            ):
                with self.subTest(review_fault=label):
                    mutated = copy.deepcopy(base_capture)
                    mutate(mutated)
                    (rev_dir / "capture.json").write_text(json.dumps(mutated), encoding="utf-8")
                    bad_rev = VERIFIER.verify_conformance_membership(
                        ROOT,
                        mode="full",
                        review_directory=rev_dir,
                        skip_msbuild=True,
                        skip_surface=True,
                    )
                    self.assertEqual(bad_rev["status"], "FAIL")
                    self.assertIn(expected_code, {d["code"] for d in bad_rev["defects"]})

    def test_server_reference_scanner_handles_nested_dirs_directives_qualified_refs_and_ignores_strings_comments(self) -> None:
        with TemporaryDirectory() as td:
            fake_root = Path(td)
            internal_sub = fake_root / "tests/Hexalith.Conversations.Conformance.Tests/Nested"
            internal_sub.mkdir(parents=True)
            (fake_root / "tests/Hexalith.Conversations.Conformance.Portable.Tests").mkdir(parents=True)
            (fake_root / "tests/review/portable").mkdir(parents=True)

            # Comments and string literals must NOT produce false positives.
            clean_file = fake_root / "tests/Hexalith.Conversations.Conformance.Portable.Tests/CleanCommentsAndStrings.cs"
            clean_file.write_text(
                '// using Hexalith.Conversations.Server.Diagnostics;\n'
                '/* Hexalith.Conversations.Server.Governance.AuditSink */\n'
                'public static class Clean { public const string S = "Hexalith.Conversations.Server.Projections.Foo"; }\n',
                encoding="utf-8",
            )
            self.assertEqual(VERIFIER.scan_server_usings(clean_file), [])

            # Nested file using global using, using static, alias using, and fully-qualified inline reference.
            nested_file = internal_sub / "SneakyCoupling.cs"
            nested_file.write_text(
                "global using static Hexalith.Conversations.Server.Diagnostics.SomeHelper;\n"
                "using GuardAlias = global::Hexalith.Conversations.Server.TenantAccess.TenantGuard;\n"
                "public class C { object X() => typeof(Hexalith.Conversations.Server.Governance.AuditSink); }\n",
                encoding="utf-8",
            )
            self.assertEqual(
                VERIFIER.scan_server_usings(nested_file),
                [
                    "Hexalith.Conversations.Server.Diagnostics",
                    "Hexalith.Conversations.Server.Governance",
                    "Hexalith.Conversations.Server.TenantAccess",
                ],
            )

            nested_rel = "tests/Hexalith.Conversations.Conformance.Tests/Nested/SneakyCoupling.cs"
            def fake_eval(_root, project, _config, *, review_lane=False):
                if project == VERIFIER.PORTABLE_PROJECT:
                    return set(), fake_root / "portable.dll"
                return {nested_rel}, fake_root / "internal.dll"

            with mock.patch.object(VERIFIER, "evaluate_msbuild_compile", side_effect=fake_eval):
                defects, _, _ = VERIFIER.verify_compile_and_boundaries(
                    fake_root,
                    mode="product",
                    configuration="Release",
                    required_floor={},
                    review_lane_only={},
                    frozen_couplings={},
                    coupling_additions={},
                    skip_surface=True,
                )
            self.assertIn("SERVER_COUPLING_DRIFT", {d["code"] for d in defects})


if __name__ == "__main__":
    unittest.main()
