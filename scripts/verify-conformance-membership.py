#!/usr/bin/env python3
"""Verify two-tier conformance membership, compile surfaces, boundaries, and Release TRX execution.

Python 3.12+ standard library only so routine CI (.github/actions/after-unit-tests/action.yml)
and release-review tooling can execute the exact same verifier without uv or pytest.
"""

from __future__ import annotations

import argparse
from collections import Counter
from dataclasses import dataclass
from datetime import date, datetime, timedelta, timezone
import hashlib
import importlib.util
import json
import os
from pathlib import Path, PurePosixPath, PureWindowsPath
import re
import subprocess
import sys
from tempfile import TemporaryDirectory
from typing import Any
from uuid import UUID
import xml.etree.ElementTree as ET


PORTABLE_PROJECT = "tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj"
INTERNAL_PROJECT = "tests/Hexalith.Conversations.Conformance.Tests/Hexalith.Conversations.Conformance.Tests.csproj"
PORTABLE_ASSEMBLY = "Hexalith.Conversations.Conformance.Portable.Tests"
INTERNAL_ASSEMBLY = "Hexalith.Conversations.Conformance.Tests"
SHARED_COLLECTION_FILE = "tests/Hexalith.Conversations.Conformance.Tests/ReleaseEvidenceArtifactCollection.cs"
DEFAULT_DECISIONS_REL = "docs/release-evidence/conformance-membership-decisions-v1.json"
TRX_NS = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"
SHA256_RE = re.compile(r"^[0-9a-f]{64}$")
SHA1_RE = re.compile(r"^[0-9a-f]{40}$")
ISO_DATE_RE = re.compile(r"^[0-9]{4}-[0-9]{2}-[0-9]{2}$")
SERVER_NAMESPACE_PREFIX = "Hexalith.Conversations.Server"
USING_SERVER_RE = re.compile(
    r"(?m)^\s*(?:global\s+)?using\s+(?:static\s+|(?:[A-Za-z_][A-Za-z0-9_]*)\s*=\s*)?(?:global::)?(?P<target>Hexalith\.Conversations\.Server(?:\.[A-Za-z_][A-Za-z0-9_]*)*)\s*;"
)
QUALIFIED_SERVER_RE = re.compile(
    r"(?<![A-Za-z0-9_])(?:global::)?(?P<target>Hexalith\.Conversations\.Server(?:\.[A-Za-z_][A-Za-z0-9_]*)+)"
)
PE_INFO_VERSION_ATTR_RE = re.compile(
    rb"\x01\x00([\x2b-\x7f])([0-9]+\.[0-9]+\.[0-9]+[^\x00\r\n]{0,80}\+([0-9a-f]{40}))\x00\x00"
)
ALLOWED_TRX_COUNTERS_ZERO = (
    "failed",
    "error",
    "timeout",
    "aborted",
    "inconclusive",
    "passedButRunAborted",
    "notRunnable",
    "notExecuted",
    "disconnected",
    "warning",
    "completed",
    "inProgress",
    "pending",
)


class MembershipError(ValueError):
    """Structured fail-closed verification error."""

    def __init__(self, code: str, message: str, *, case_id: str | None = None):
        super().__init__(f"{code}: {message}")
        self.code = code
        self.message = message
        self.case_id = case_id


@dataclass(frozen=True)
class TrxCaseRecord:
    """One verified 1:1 TRX execution record keyed by unique testId and executionId."""

    tier: str
    test_id: str
    execution_id: str
    test_list_id: str
    test_name: str
    canonical_name: str
    class_name: str
    method_name: str
    outcome: str
    code_base: str
    start_time: datetime
    end_time: datetime


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def canonical_digest(value: Any) -> str:
    encoded = json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(",", ":")).encode("utf-8")
    return sha256_bytes(encoded)


def _require_nonempty_str(value: Any, label: str) -> str:
    if not isinstance(value, str) or not value.strip():
        raise MembershipError("INVALID_DECISIONS", f"{label} must be a non-empty string")
    return value


def _require_iso_date(value: Any, label: str) -> date:
    text = _require_nonempty_str(value, label)
    if not ISO_DATE_RE.fullmatch(text):
        raise MembershipError("INVALID_DECISIONS", f"{label} must be YYYY-MM-DD: {text!r}")
    try:
        return date.fromisoformat(text)
    except ValueError as error:
        raise MembershipError("INVALID_DECISIONS", f"{label} is not a valid calendar date: {text!r}") from error


def extract_pe_informational_revisions(dll_bytes: bytes) -> set[str]:
    """Extract embedded +<40-hex> commit revisions from .NET AssemblyInformationalVersionAttribute blobs."""
    if not dll_bytes.startswith(b"MZ"):
        return set()
    revisions: set[str] = set()
    for match in PE_INFO_VERSION_ATTR_RE.finditer(dll_bytes):
        length_byte, value_bytes, rev_bytes = match.group(1), match.group(2), match.group(3)
        if length_byte[0] == len(value_bytes):
            revisions.add(rev_bytes.decode("ascii"))
    return revisions


def _unique_keys(items: list[tuple[str, Any]]) -> dict[str, Any]:
    result: dict[str, Any] = {}
    for key, value in items:
        if key in result:
            raise MembershipError("MALFORMED_JSON", f"Duplicate JSON key: {key}")
        result[key] = value
    return result


def read_regular_bytes(path: Path, root: Path | None = None) -> bytes:
    if path.is_symlink():
        raise MembershipError("UNSAFE_PATH", f"Symbolic link is forbidden: {path}")
    resolved = path.resolve(strict=False)
    if not resolved.is_file():
        raise MembershipError("MISSING_FILE", f"Required file is missing: {path}")
    if root is not None:
        resolved_root = root.resolve(strict=True)
        if not resolved.is_relative_to(resolved_root):
            raise MembershipError("UNSAFE_PATH", f"Path escapes repository root: {path}")
        cur = resolved_root
        for part in resolved.relative_to(resolved_root).parts:
            cur = cur / part
            if cur.is_symlink():
                raise MembershipError("UNSAFE_PATH", f"Path traverses symbolic link: {cur}")
    return resolved.read_bytes()


def read_json(path: Path, root: Path | None = None) -> Any:
    raw = read_regular_bytes(path, root)
    try:
        return json.loads(raw.decode("utf-8"), object_pairs_hook=_unique_keys)
    except (UnicodeDecodeError, json.JSONDecodeError) as error:
        raise MembershipError("MALFORMED_JSON", f"Invalid JSON in {path}: {error}") from error


def safe_repo_relative(name: str) -> str:
    if (
        not isinstance(name, str)
        or not name
        or name.startswith("/")
        or "\\" in name
        or ":" in name
        or "\0" in name
        or PureWindowsPath(name).drive
        or any(part in ("", ".", "..") for part in name.split("/"))
    ):
        raise MembershipError("UNSAFE_PATH", f"Invalid repository-relative path: {name!r}")
    return name


def check_bound_file(root: Path, binding: Any, expected_rel: str | None = None) -> tuple[Path, bytes]:
    if not isinstance(binding, dict) or set(binding.keys()) != {"path", "sha256"}:
        raise MembershipError("INVALID_DECISIONS", f"Malformed file binding: {binding!r}")
    rel = safe_repo_relative(binding["path"])
    if expected_rel is not None and rel != expected_rel:
        raise MembershipError("INVALID_DECISIONS", f"Expected bound path {expected_rel}, got {rel}")
    digest_value = binding["sha256"]
    if not isinstance(digest_value, str) or not SHA256_RE.fullmatch(digest_value):
        raise MembershipError("INVALID_DECISIONS", f"Malformed SHA-256 digest for {rel}")
    path = root / rel
    data = read_regular_bytes(path, root)
    if sha256_bytes(data) != digest_value:
        raise MembershipError(
            "STALE_OR_TAMPERED_INPUT",
            f"SHA-256 mismatch for {rel}: expected {digest_value}, observed {sha256_bytes(data)}",
        )
    return path, data


def run_git(root: Path, *args: str) -> str:
    env = {k: v for k, v in os.environ.items() if not k.startswith("GIT_")}
    result = subprocess.run(
        ["git", "--no-replace-objects", *args],
        cwd=root,
        env=env,
        capture_output=True,
        text=True,
        check=False,
        timeout=30,
    )
    if result.returncode != 0:
        raise MembershipError("GIT_ERROR", f"git {' '.join(args)} failed: {result.stderr.strip()}")
    return result.stdout.strip()


def load_story_92_floor(root: Path) -> tuple[str, dict[str, dict[str, str]]]:
    """Derive the immutable 415-case Story 9.2 floor from SHA-256-bound evidence."""
    record_path = root / "docs/release-evidence/story-9.2-final-record-v2.json"
    record = read_json(record_path, root)
    if record.get("storyId") != "9.2":
        raise MembershipError("INVALID_FLOOR", "story-9.2-final-record-v2.json storyId must be 9.2")
    execution = record.get("conformanceExecution")
    if not isinstance(execution, dict) or execution.get("execution", {}).get("completePassingExecution") is not True:
        raise MembershipError("INVALID_FLOOR", "Story 9.2 record does not declare completePassingExecution=true")

    _, disp_bytes = check_bound_file(
        root,
        execution.get("beforeDisposition"),
        "docs/release-evidence/conformance-oracle-tiering-disposition-v2.json",
    )
    disposition = json.loads(disp_bytes.decode("utf-8"), object_pairs_hook=_unique_keys)

    _, mig_bytes = check_bound_file(
        root,
        execution.get("approval"),
        "docs/release-evidence/conformance-oracle-tiering-migration-approval-v7.json",
    )
    migration = json.loads(mig_bytes.decode("utf-8"), object_pairs_hook=_unique_keys)
    if migration.get("status") != "approved" or migration.get("role") != "Quality owner":
        raise MembershipError("INVALID_FLOOR", "Story 9.2 migration approval is not approved by Quality owner")

    tier_approval = read_json(root / "docs/release-evidence/conformance-oracle-tiering-approvals-v2.json", root)
    decision = tier_approval.get("decision", {})
    if tier_approval.get("status") != "approved" or decision.get("state") != "approved":
        raise MembershipError("INVALID_FLOOR", "Story 9.1 tier approval is not approved")
    approved_by_id = {row["id"]: row for row in tier_approval["proposal"]["assertions"]}

    approved_cases: dict[str, dict[str, Any]] = {}
    for assertion in disposition["assertions"]:
        aid = assertion["id"]
        approved_row = approved_by_id.get(aid)
        if approved_row is None or approved_row["tier"] != assertion["tier"]:
            raise MembershipError("INVALID_FLOOR", f"Tier approval mismatch for assertion {aid}")
        identity = assertion["preSplitResultIdentity"]
        if identity["lane"] in {"excluded-historical-class", "excluded-historical-method"}:
            if identity["executed"] != 0 or identity["results"]:
                raise MembershipError("INVALID_FLOOR", f"Invalid excluded assertion entry: {aid}")
            continue
        if identity["lane"] != "executed" or len(identity["results"]) != identity["executed"] or identity["executed"] <= 0:
            raise MembershipError("INVALID_FLOOR", f"Malformed executed assertion entry: {aid}")
        for result in identity["results"]:
            name = result["testName"]
            if name in approved_cases:
                raise MembershipError("INVALID_FLOOR", f"Duplicate floor case ID in disposition: {name}")
            approved_cases[name] = assertion

    scenarios = {s["scenarioId"]: s for s in record["scenarios"]}
    floor: dict[str, dict[str, str]] = {}
    for scenario_id, tier in (("AC-9.2-06", "portable"), ("AC-9.2-07", "module-internal")):
        scenario = scenarios.get(scenario_id)
        if scenario is None or scenario.get("result") != "PASS":
            raise MembershipError("INVALID_FLOOR", f"Story 9.2 scenario {scenario_id} is not PASS")
        for entry in scenario["assertionLedger"]:
            case = entry["subject"]
            if entry.get("state") != "PASS":
                raise MembershipError("INVALID_FLOOR", f"Non-PASS floor entry in {scenario_id}: {case}")
            if case not in approved_cases:
                continue  # Story 9.2's three extra tier-validation controls are not part of the 415 floor.
            if case in floor:
                raise MembershipError("INVALID_FLOOR", f"Duplicate floor case across scenarios: {case}")
            if approved_cases[case]["tier"] != tier:
                raise MembershipError("INVALID_FLOOR", f"Tier mismatch for {case}: {approved_cases[case]['tier']} vs {tier}")
            floor[case] = {
                "tier": tier,
                "method": approved_cases[case]["id"],
                "source": approved_cases[case]["sourcePath"],
                "acceptedLedger": entry["id"],
            }

    tier_counts = Counter(row["tier"] for row in floor.values())
    if floor.keys() != approved_cases.keys() or len(floor) != 415 or tier_counts != {"portable": 325, "module-internal": 90}:
        raise MembershipError(
            "INVALID_FLOOR",
            f"Expected 415 floor cases (325 portable, 90 module-internal), got {len(floor)} ({dict(tier_counts)})",
        )
    return record["candidate"]["commit"], floor


def load_baseline_suites(root: Path) -> set[str]:
    doc = read_json(root / "docs/release-evidence/release-baseline-v1.json", root)
    suites = [row["class"] for row in doc["conformanceOracle"]["suiteClasses"]]
    if len(suites) != 14 or len(set(suites)) != 14:
        raise MembershipError("INVALID_FLOOR", "release-baseline-v1.json must enumerate exactly 14 unique suite classes")
    return set(suites)


def load_frozen_server_couplings(root: Path) -> dict[str, list[str]]:
    doc = read_json(root / "docs/release-evidence/removed-test-justification-ledger-reconciliation-v1.json", root)
    rows = doc["projectReferenceDisposition"]["residualCouplingInventory"]
    couplings: dict[str, list[str]] = {}
    for row in rows:
        rel = safe_repo_relative(row["file"])
        namespaces = sorted(set(row["namespaces"]))
        if not namespaces or rel in couplings:
            raise MembershipError("INVALID_FLOOR", f"Invalid frozen coupling entry: {rel}")
        couplings[rel] = namespaces
    if len(couplings) != 13:
        raise MembershipError("INVALID_FLOOR", f"Expected 13 frozen Story 5.2 Server-coupling files, got {len(couplings)}")
    return couplings


def _parse_iso_datetime(value: str, label: str) -> datetime:
    if not isinstance(value, str) or not value.strip():
        raise MembershipError("INVALID_TRX", f"Missing timestamp for {label}")
    try:
        parsed = datetime.fromisoformat(value)
    except ValueError as error:
        raise MembershipError("INVALID_TRX", f"Malformed timestamp for {label}: {value!r}") from error
    if parsed.utcoffset() is None:
        raise MembershipError("INVALID_TRX", f"Timestamp lacks timezone offset for {label}: {value!r}")
    return parsed


def _check_trx_structure(root_elem: ET.Element, label: str) -> None:
    if root_elem.tag != f"{{{TRX_NS}}}TestRun":
        raise MembershipError("INVALID_TRX", f"{label}: root element must be TestRun in TRX namespace")
    for node in root_elem.iter():
        if not node.tag.startswith(f"{{{TRX_NS}}}"):
            raise MembershipError("INVALID_TRX", f"{label}: foreign XML namespace in {node.tag}")
    expected_children = Counter(
        f"{{{TRX_NS}}}{name}"
        for name in ("Times", "TestSettings", "Results", "TestDefinitions", "TestEntries", "TestLists", "ResultSummary")
    )
    if Counter(child.tag for child in root_elem) != expected_children:
        raise MembershipError("INVALID_TRX", f"{label}: unexpected top-level TRX structure")
    if root_elem.findall(".//{*}RunInfos"):
        raise MembershipError("INVALID_TRX", f"{label}: RunInfos indicates runner warnings or failures")
    if root_elem.findall(".//{*}InnerResults"):
        raise MembershipError("INVALID_TRX", f"{label}: InnerResults is disallowed")
    for group_name, child_name in (
        ("Results", "UnitTestResult"),
        ("TestDefinitions", "UnitTest"),
        ("TestEntries", "TestEntry"),
        ("ResultSummary", "Counters"),
    ):
        direct = root_elem.findall(f"{{{TRX_NS}}}{group_name}/{{{TRX_NS}}}{child_name}")
        if root_elem.findall(f".//{{{TRX_NS}}}{child_name}") != direct:
            raise MembershipError("INVALID_TRX", f"{label}: misplaced nested {child_name}")
        if group_name != "ResultSummary":
            group = root_elem.find(f"{{{TRX_NS}}}{group_name}")
            if group is None or list(group) != direct:
                raise MembershipError("INVALID_TRX", f"{label}: unexpected child in {group_name}")
    definitions = root_elem.find(f"{{{TRX_NS}}}TestDefinitions")
    assert definitions is not None
    for definition in definitions:
        if len(definition) != 2:
            raise MembershipError("INVALID_TRX", f"{label}: UnitTest must have exactly Execution and TestMethod children")


def _verify_row96_corroboration(root: Path, row96: Any) -> None:
    if not isinstance(row96, dict):
        raise MembershipError("INVALID_DECISIONS", "v2 ledger row96 must be an object")
    if row96.get("outcome") != "PASS" or row96.get("portableCredit") is not False:
        raise MembershipError("INVALID_DECISIONS", "row96 must be PASS with portableCredit=false (corroboration only)")
    if row96.get("scope") != "declared-order payload corroboration only":
        raise MembershipError("INVALID_DECISIONS", "row96 scope must restrict it to corroboration only")
    if row96.get("assembly") != "Hexalith.Conversations.TestSupport.Tests.dll":
        raise MembershipError("INVALID_DECISIONS", "row96 assembly must be Hexalith.Conversations.TestSupport.Tests.dll")
    method_fqn = row96.get("method")
    if method_fqn != "Hexalith.Conversations.TestSupport.Tests.EvidenceManifestTests.SignablePayloadShouldBeRecomputed":
        raise MembershipError("INVALID_DECISIONS", f"Unexpected row96 corroboration method: {method_fqn!r}")
    _, receipt_bytes = check_bound_file(
        root,
        row96.get("receipt"),
        "docs/release-evidence/conformance-case-dispositions-v2-row96.trx.xml",
    )
    try:
        trx_root = ET.fromstring(receipt_bytes)
    except ET.ParseError as error:
        raise MembershipError("INVALID_DECISIONS", f"Malformed row96 TRX XML: {error}") from error
    _check_trx_structure(trx_root, "row96")
    ns = {"t": TRX_NS}
    summary = trx_root.find("t:ResultSummary", ns)
    counters = trx_root.find("t:ResultSummary/t:Counters", ns)
    results = trx_root.findall("t:Results/t:UnitTestResult", ns)
    defs = trx_root.findall("t:TestDefinitions/t:UnitTest", ns)
    entries = trx_root.findall("t:TestEntries/t:TestEntry", ns)
    if summary is None or summary.get("outcome") != "Completed" or counters is None:
        raise MembershipError("INVALID_DECISIONS", "row96 TRX summary is not Completed")
    if len(results) != 1 or len(defs) != 1 or len(entries) != 1:
        raise MembershipError("INVALID_DECISIONS", "row96 TRX must contain exactly one test execution")
    if counters.attrib.get("total") != "1" or counters.attrib.get("executed") != "1" or counters.attrib.get("passed") != "1":
        raise MembershipError("INVALID_DECISIONS", "row96 TRX counters do not reflect 1/1 passing execution")
    if any(counters.attrib.get(key) != "0" for key in ALLOWED_TRX_COUNTERS_ZERO):
        raise MembershipError("INVALID_DECISIONS", "row96 TRX counters contain non-zero failure/skip values")
    res, defn, entry = results[0], defs[0], entries[0]
    execution = defn.find("t:Execution", ns)
    test_method = defn.find("t:TestMethod", ns)
    if execution is None or test_method is None:
        raise MembershipError("INVALID_DECISIONS", "row96 TRX definition missing Execution or TestMethod")
    cls, name = method_fqn.rsplit(".", 1)
    if (
        res.get("outcome") != "Passed"
        or res.get("testName") != method_fqn
        or defn.get("name") != method_fqn
        or res.get("startTime") != row96.get("executedAtUtc")
        or defn.get("id") != res.get("testId")
        or entry.get("testId") != res.get("testId")
        or execution.get("id") != res.get("executionId")
        or entry.get("executionId") != res.get("executionId")
        or res.get("testListId") != entry.get("testListId")
        or test_method.get("className") != cls
        or test_method.get("name") != name
        or (test_method.get("codeBase") or "").replace("\\", "/").rsplit("/", 1)[-1] != row96["assembly"]
    ):
        raise MembershipError("INVALID_DECISIONS", "row96 TRX identity or outcome binding mismatch")


def load_decisions_and_dispositions(
    root: Path,
    floor: dict[str, dict[str, str]],
    frozen_couplings: dict[str, list[str]],
    decisions_path: Path,
) -> dict[str, Any]:
    """Validate Story 9.6 immutable dispositions v1/v2 and Story 9.8 append-only decisions."""
    decisions = read_json(decisions_path, root if decisions_path.resolve().is_relative_to(root.resolve()) else None)
    if not isinstance(decisions, dict):
        raise MembershipError("INVALID_DECISIONS", "Decisions document must be a JSON object")
    required_keys = {
        "schemaVersion",
        "status",
        "A-1",
        "story",
        "preparedOn",
        "owner",
        "limits",
        "immutableInputs",
        "ordinaryRestoredFromDispositionsV2",
        "residualServerCouplingAdditions",
        "reviewedAdditions",
        "historicalProvenanceNotes",
        "decisions",
    }
    if set(decisions.keys()) != required_keys:
        raise MembershipError(
            "INVALID_DECISIONS",
            f"Decisions schema key mismatch: extra={sorted(set(decisions) - required_keys)}, missing={sorted(required_keys - set(decisions))}",
        )
    if decisions["schemaVersion"] != "conformance-membership-decisions-v1":
        raise MembershipError("INVALID_DECISIONS", f"Unexpected decisions schemaVersion: {decisions['schemaVersion']!r}")
    if decisions["status"] not in {"pending-quality-ci-review", "approved"}:
        raise MembershipError("INVALID_DECISIONS", f"Invalid decisions status: {decisions['status']!r}")
    if decisions["A-1"] not in {"open", "closed"}:
        raise MembershipError("INVALID_DECISIONS", f"Invalid A-1 state: {decisions['A-1']!r}")
    if decisions["status"] == "pending-quality-ci-review" and decisions["A-1"] != "open":
        raise MembershipError("INVALID_DECISIONS", "A-1 must remain open while status is pending-quality-ci-review")
    _require_nonempty_str(decisions["story"], "story")
    prepared_on = _require_iso_date(decisions["preparedOn"], "preparedOn")
    _require_nonempty_str(decisions["owner"], "owner")
    _require_nonempty_str(decisions["limits"], "limits")

    decision_entries = decisions["decisions"]
    if not isinstance(decision_entries, list):
        raise MembershipError("INVALID_DECISIONS", "decisions must be a list")
    requires_approval = decisions["status"] == "approved" or decisions["A-1"] == "closed"
    if requires_approval and not decision_entries:
        raise MembershipError(
            "INVALID_DECISIONS",
            "status='approved' or A-1='closed' requires at least one Quality / CI approval record in decisions",
        )
    seen_approval_ids: set[str] = set()
    for entry in decision_entries:
        if not isinstance(entry, dict) or set(entry.keys()) != {
            "approvalId",
            "approvedOn",
            "owner",
            "role",
            "decision",
            "evidence",
        }:
            raise MembershipError("INVALID_DECISIONS", f"Malformed approval decision entry: {entry!r}")
        approval_id = _require_nonempty_str(entry["approvalId"], "decisions[].approvalId")
        if approval_id in seen_approval_ids:
            raise MembershipError("DUPLICATE_DECISION", f"Duplicate approvalId in decisions: {approval_id}")
        seen_approval_ids.add(approval_id)
        approved_on = _require_iso_date(entry["approvedOn"], f"decisions[{approval_id}].approvedOn")
        if approved_on < prepared_on:
            raise MembershipError("INVALID_DECISIONS", f"Approval date {approved_on} precedes preparedOn {prepared_on}")
        _require_nonempty_str(entry["owner"], f"decisions[{approval_id}].owner")
        if entry["role"] != "Quality / CI owner":
            raise MembershipError("INVALID_DECISIONS", f"decisions[{approval_id}].role must be 'Quality / CI owner'")
        if entry["decision"] != "approve":
            raise MembershipError("INVALID_DECISIONS", f"decisions[{approval_id}].decision must be 'approve'")
        check_bound_file(root, entry["evidence"])

    provenance_notes = decisions["historicalProvenanceNotes"]
    if not isinstance(provenance_notes, list):
        raise MembershipError("INVALID_DECISIONS", "historicalProvenanceNotes must be a list")
    seen_note_ids: set[str] = set()
    for note in provenance_notes:
        if not isinstance(note, dict):
            raise MembershipError("INVALID_DECISIONS", f"Malformed historicalProvenanceNotes entry: {note!r}")
        note_id = _require_nonempty_str(note.get("id"), "historicalProvenanceNotes[].id")
        if note_id in seen_note_ids:
            raise MembershipError("DUPLICATE_DECISION", f"Duplicate historicalProvenanceNotes id: {note_id}")
        seen_note_ids.add(note_id)
        _require_nonempty_str(note.get("originStory"), f"historicalProvenanceNotes[{note_id}].originStory")
        kind = _require_nonempty_str(note.get("kind"), f"historicalProvenanceNotes[{note_id}].kind")
        _require_nonempty_str(note.get("note"), f"historicalProvenanceNotes[{note_id}].note")
        affected = safe_repo_relative(note.get("affectedArtifact"))
        if not (root / affected).is_file():
            raise MembershipError("ORPHANED_DECISION", f"historicalProvenanceNotes[{note_id}] missing artifact: {affected}")
        if kind == "rebase-commit-mapping":
            for sha_key in ("originalRevision", "rebasedRevision", "csvCommit"):
                sha_val = note.get(sha_key)
                if not isinstance(sha_val, str) or not SHA1_RE.fullmatch(sha_val):
                    raise MembershipError(
                        "INVALID_DECISIONS",
                        f"historicalProvenanceNotes[{note_id}].{sha_key} must be a 40-char lowercase SHA",
                    )

    immutable = decisions["immutableInputs"]
    expected_immutable_paths = {
        "story92FinalRecord": "docs/release-evidence/story-9.2-final-record-v2.json",
        "tieringDisposition": "docs/release-evidence/conformance-oracle-tiering-disposition-v2.json",
        "dispositionsV1": "docs/release-evidence/conformance-case-dispositions-v1.json",
        "dispositionsV2": "docs/release-evidence/conformance-case-dispositions-v2.json",
        "dispositionsV2Approval": "docs/release-evidence/conformance-case-dispositions-v2-quality-approval.json",
        "removedTestLedger": "docs/release-evidence/removed-test-justification-ledger-reconciliation-v1.json",
        "caseIndex": "_bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv",
    }
    if not isinstance(immutable, dict) or set(immutable.keys()) != set(expected_immutable_paths.keys()):
        raise MembershipError("INVALID_DECISIONS", "immutableInputs must bind the exact seven frozen artifacts")
    for key, expected_rel in expected_immutable_paths.items():
        check_bound_file(root, immutable[key], expected_rel)

    # Validate Story 9.6 immutable v1 + v2 dispositions + Quality / CI approval + row 96 corroboration.
    v1 = read_json(root / expected_immutable_paths["dispositionsV1"], root)
    v2 = read_json(root / expected_immutable_paths["dispositionsV2"], root)
    v2_approval = read_json(root / expected_immutable_paths["dispositionsV2Approval"], root)

    v1_inventory = v1.get("inventory")
    if not isinstance(v1_inventory, dict) or canonical_digest(v1_inventory) != v1.get("inventorySha256"):
        raise MembershipError("STALE_OR_TAMPERED_INPUT", "dispositions-v1 inventory digest mismatch")
    if v2.get("baseInventorySha256") != v1.get("inventorySha256"):
        raise MembershipError("STALE_OR_TAMPERED_INPUT", "dispositions-v2 baseInventorySha256 mismatch")

    refreshed_inventory = json.loads(json.dumps(v1_inventory))
    refreshed_inventory["handoff"]["artifact"] = expected_immutable_paths["dispositionsV2"]
    refreshed_inventory["row96"] = v2.get("row96")
    if canonical_digest(refreshed_inventory) != v2.get("inventorySha256"):
        raise MembershipError("STALE_OR_TAMPERED_INPUT", "dispositions-v2 refreshed inventorySha256 mismatch")

    if (
        v2_approval.get("status") != "approved"
        or v2_approval.get("role") != "Quality / CI owner"
        or v2_approval.get("inventorySha256") != v2.get("inventorySha256")
    ):
        raise MembershipError("INVALID_DECISIONS", "dispositions-v2 Quality / CI approval is invalid or stale")

    v2_decisions = v2.get("decisions")
    if not isinstance(v2_decisions, list) or not v2_decisions:
        raise MembershipError("INVALID_DECISIONS", "dispositions-v2 has no recorded approval decisions")
    v2_case_rows = refreshed_inventory["cases"]
    v2_case_ids = [row["caseId"] for row in v2_case_rows]
    if len(v2_case_ids) != 109 or len(set(v2_case_ids)) != 109:
        raise MembershipError("INVALID_DECISIONS", "dispositions-v2 must enumerate exactly 109 unique case IDs")
    for dec in v2_decisions:
        if (
            dec.get("decision") != "retain"
            or dec.get("inventorySha256") != v2["inventorySha256"]
            or dec.get("caseIds") != v2_case_ids
            or dec.get("row96") != "corroboration only"
            or dec.get("portableEvidence") != "fresh full-strength PASS required"
        ):
            raise MembershipError("INVALID_DECISIONS", "dispositions-v2 decision record is invalid or stale")
        check_bound_file(root, dec.get("evidence"), expected_immutable_paths["dispositionsV2Approval"])

    _verify_row96_corroboration(root, v2["row96"])

    v2_by_case_id = {row["caseId"]: row for row in v2_case_rows}
    for case_id in v2_by_case_id:
        if case_id not in floor or floor[case_id]["tier"] != "portable":
            raise MembershipError("ORPHANED_DECISION", f"dispositions-v2 case not in portable floor: {case_id}")

    # Ordinary restored cases from v2 (rows 74 and 77).
    ordinary_restored_list = decisions["ordinaryRestoredFromDispositionsV2"]
    if not isinstance(ordinary_restored_list, list):
        raise MembershipError("INVALID_DECISIONS", "ordinaryRestoredFromDispositionsV2 must be a list")
    ordinary_restored: dict[str, dict[str, Any]] = {}
    for row in ordinary_restored_list:
        if not isinstance(row, dict) or set(row.keys()) != {"number", "caseId", "tier", "lane", "story", "source", "rationale"}:
            raise MembershipError("INVALID_DECISIONS", f"Malformed ordinaryRestoredFromDispositionsV2 entry: {row!r}")
        cid = row["caseId"]
        if cid in ordinary_restored:
            raise MembershipError("DUPLICATE_DECISION", f"Duplicate ordinaryRestoredFromDispositionsV2 caseId: {cid}", case_id=cid)
        if cid not in v2_by_case_id:
            raise MembershipError("ORPHANED_DECISION", f"ordinaryRestoredFromDispositionsV2 caseId not in v2 ledger: {cid}", case_id=cid)
        if row["number"] != v2_by_case_id[cid]["number"]:
            raise MembershipError("INVALID_DECISIONS", f"Row number mismatch for {cid}", case_id=cid)
        _require_nonempty_str(row["story"], f"ordinaryRestoredFromDispositionsV2[{cid}].story")
        if row["tier"] != "portable" or row["lane"] != "product" or not isinstance(row["rationale"], str) or not row["rationale"].strip():
            raise MembershipError("INVALID_DECISIONS", f"Invalid tier/lane/rationale for ordinary restored case: {cid}", case_id=cid)
        src = safe_repo_relative(row["source"])
        if not (root / src).is_file():
            raise MembershipError("ORPHANED_DECISION", f"Ordinary restored source file missing: {src}", case_id=cid)
        ordinary_restored[cid] = row

    review_lane_only = {cid: v2_by_case_id[cid] for cid in v2_case_ids if cid not in ordinary_restored}

    # Residual Server coupling additions (e.g. DerivedProjectionKeyConformanceTest.cs).
    coupling_additions_list = decisions["residualServerCouplingAdditions"]
    if not isinstance(coupling_additions_list, list):
        raise MembershipError("INVALID_DECISIONS", "residualServerCouplingAdditions must be a list")
    coupling_additions: dict[str, list[str]] = {}
    for row in coupling_additions_list:
        if not isinstance(row, dict) or set(row.keys()) != {"file", "tier", "namespaces", "rationale", "reviewStatus"}:
            raise MembershipError("INVALID_DECISIONS", f"Malformed residualServerCouplingAdditions entry: {row!r}")
        rel = safe_repo_relative(row["file"])
        if row["tier"] != "module-internal":
            raise MembershipError("INVALID_DECISIONS", f"Residual Server coupling addition must be module-internal: {rel}")
        if rel in frozen_couplings or rel in coupling_additions:
            raise MembershipError("DUPLICATE_DECISION", f"Duplicate or overlapping residual Server coupling entry: {rel}")
        if not isinstance(row["namespaces"], list) or not row["namespaces"] or not all(
            isinstance(ns, str) and ns.startswith("Hexalith.Conversations.Server") for ns in row["namespaces"]
        ):
            raise MembershipError("INVALID_DECISIONS", f"Invalid namespaces in residual coupling addition: {rel}")
        if not isinstance(row["rationale"], str) or not row["rationale"].strip():
            raise MembershipError("INVALID_DECISIONS", f"Empty rationale in residual coupling addition: {rel}")
        review_status = row["reviewStatus"]
        if review_status not in {"pending-quality-ci-review", "approved"}:
            raise MembershipError("INVALID_DECISIONS", f"Invalid reviewStatus in residual coupling addition {rel}: {review_status!r}")
        if requires_approval and review_status != "approved":
            raise MembershipError(
                "INVALID_DECISIONS",
                f"Residual coupling addition {rel} must have reviewStatus='approved' when status='approved' or A-1='closed'",
            )
        if not (root / rel).is_file():
            raise MembershipError("ORPHANED_DECISION", f"Residual Server coupling file does not exist: {rel}")
        coupling_additions[rel] = sorted(set(row["namespaces"]))

    # Reviewed post-9.2 additions (never allowed to overlap or offset the 415-case floor).
    floor_methods = {row["method"] for row in floor.values()}
    additions_list = decisions["reviewedAdditions"]
    if not isinstance(additions_list, list):
        raise MembershipError("INVALID_DECISIONS", "reviewedAdditions must be a list")
    reviewed_additions: dict[tuple[str, str, str], dict[str, Any]] = {}
    for row in additions_list:
        if not isinstance(row, dict) or set(row.keys()) != {
            "tier",
            "lane",
            "className",
            "methodName",
            "expectedCaseCount",
            "rationale",
        }:
            raise MembershipError("INVALID_DECISIONS", f"Malformed reviewedAdditions entry: {row!r}")
        tier = row["tier"]
        lane = row["lane"]
        cls = row["className"]
        method = row["methodName"]
        count = row["expectedCaseCount"]
        rationale = row["rationale"]
        if tier not in {"portable", "module-internal"} or lane not in {"product", "review"}:
            raise MembershipError("INVALID_DECISIONS", f"Invalid tier/lane in reviewedAdditions: {row!r}")
        if tier == "module-internal" and lane != "product":
            raise MembershipError("INVALID_DECISIONS", f"module-internal additions must use lane=product: {cls}.{method}")
        if not all(isinstance(v, str) and v.strip() for v in (cls, method, rationale)):
            raise MembershipError("INVALID_DECISIONS", f"Blank fields in reviewedAdditions: {row!r}")
        if type(count) is not int or count <= 0:
            raise MembershipError("INVALID_DECISIONS", f"expectedCaseCount must be a positive int for {cls}.{method}")
        key = (tier, cls, method)
        if key in reviewed_additions:
            raise MembershipError("DUPLICATE_DECISION", f"Duplicate reviewedAdditions entry: {tier} {cls}.{method}")
        fqn = f"{cls}.{method}"
        if fqn in floor_methods or fqn in floor:
            raise MembershipError(
                "INVALID_DECISIONS",
                f"reviewedAdditions entry overlaps the immutable 415-case floor: {fqn}",
                case_id=fqn,
            )
        reviewed_additions[key] = row

    return {
        "document": decisions,
        "ordinaryRestored": ordinary_restored,
        "reviewLaneOnly": review_lane_only,
        "couplingAdditions": coupling_additions,
        "reviewedAdditions": reviewed_additions,
        "v2InventorySha256": v2["inventorySha256"],
    }


def load_portable_surface_module(root: Path) -> Any:
    module_path = root / "tests/compatibility/verify_portable_surface.py"
    spec = importlib.util.spec_from_file_location("_verify_portable_surface", module_path)
    if spec is None or spec.loader is None:
        raise MembershipError("PORTABLE_SURFACE_UNAVAILABLE", f"Cannot load {module_path}")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def evaluate_msbuild_compile(
    root: Path,
    project: str,
    configuration: str,
    *,
    review_lane: bool = False,
) -> tuple[set[str], Path]:
    command = [
        "dotnet",
        "msbuild",
        project,
        f"-p:Configuration={configuration}",
        "-nr:false",
        "-noAutoResponse",
        "-getItem:Compile",
        "-getProperty:TargetPath",
    ]
    if review_lane:
        command.append("-p:ConformanceEvidenceReview=true")
    result = subprocess.run(command, cwd=root, capture_output=True, text=True, check=False, timeout=180)
    if result.returncode != 0:
        raise MembershipError(
            "MSBUILD_EVALUATION_FAILED",
            f"MSBuild evaluation failed for {project}: {result.stdout.strip()} {result.stderr.strip()}",
        )
    start = result.stdout.find("{\n")
    if start < 0:
        raise MembershipError("MSBUILD_EVALUATION_FAILED", f"MSBuild returned no JSON payload for {project}")
    payload = json.loads(result.stdout[start:])
    resolved_root = root.resolve(strict=True)
    compile_files: set[str] = set()
    for item in payload.get("Items", {}).get("Compile", []):
        full_path = Path(item["FullPath"]).resolve(strict=False)
        if not full_path.is_relative_to(resolved_root):
            continue
        rel = full_path.relative_to(resolved_root).as_posix()
        parts = rel.split("/")
        if "obj" in parts or "bin" in parts:
            continue
        compile_files.add(rel)
    target_path = Path(payload["Properties"]["TargetPath"]).resolve(strict=False)
    return compile_files, target_path


def _strip_csharp_comments_and_strings(text: str) -> str:
    """Remove C# comments and string/char literals so Server-reference scanning inspects code only."""
    out: list[str] = []
    i = 0
    length = len(text)
    while i < length:
        ch = text[i]
        if ch == "/" and i + 1 < length and text[i + 1] == "/":
            while i < length and text[i] != "\n":
                i += 1
            continue
        if ch == "/" and i + 1 < length and text[i + 1] == "*":
            i += 2
            while i + 1 < length and not (text[i] == "*" and text[i + 1] == "/"):
                if text[i] == "\n":
                    out.append("\n")
                i += 1
            i = min(i + 2, length)
            continue
        if ch == '"' and i + 2 < length and text[i + 1] == '"' and text[i + 2] == '"':
            quotes = 0
            while i + quotes < length and text[i + quotes] == '"':
                quotes += 1
            i += quotes
            closer = '"' * quotes
            end = text.find(closer, i)
            stop = end + quotes if end >= 0 else length
            out.append("\n" * text[i:stop].count("\n"))
            i = stop
            continue
        if (
            (ch == "@" and i + 1 < length and text[i + 1] == '"')
            or (ch == "$" and i + 2 < length and text[i + 1] == "@" and text[i + 2] == '"')
            or (ch == "@" and i + 2 < length and text[i + 1] == "$" and text[i + 2] == '"')
        ):
            i += 2 if (ch == "@" and text[i + 1] == '"') else 3
            while i < length:
                if text[i] == '"':
                    if i + 1 < length and text[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                if text[i] == "\n":
                    out.append("\n")
                i += 1
            continue
        if ch == '"':
            i += 1
            while i < length:
                if text[i] == "\\" and i + 1 < length:
                    i += 2
                    continue
                if text[i] == '"':
                    i += 1
                    break
                if text[i] == "\n":
                    out.append("\n")
                i += 1
            continue
        if ch == "'":
            i += 1
            while i < length:
                if text[i] == "\\" and i + 1 < length:
                    i += 2
                    continue
                if text[i] == "'":
                    i += 1
                    break
                i += 1
            continue
        out.append(ch)
        i += 1
    return "".join(out)


def _normalize_server_namespace(target: str, *, is_type_or_member_target: bool) -> str:
    if not is_type_or_member_target or target == SERVER_NAMESPACE_PREFIX:
        return target
    suffix = target[len(SERVER_NAMESPACE_PREFIX) + 1 :]
    parts = suffix.split(".")
    if len(parts) >= 2:
        return f"{SERVER_NAMESPACE_PREFIX}.{parts[0]}"
    return target


def scan_server_usings(file_path: Path) -> list[str]:
    stripped = _strip_csharp_comments_and_strings(file_path.read_text(encoding="utf-8-sig"))
    namespaces: set[str] = set()
    for match in USING_SERVER_RE.finditer(stripped):
        full = match.group(0)
        target = match.group("target")
        is_static_or_alias = (" static " in full) or ("=" in full)
        namespaces.add(_normalize_server_namespace(target, is_type_or_member_target=is_static_or_alias))
    without_usings = USING_SERVER_RE.sub("", stripped)
    for match in QUALIFIED_SERVER_RE.finditer(without_usings):
        namespaces.add(_normalize_server_namespace(match.group("target"), is_type_or_member_target=True))
    return sorted(namespaces)


def _iter_non_build_cs_files(directory: Path) -> list[Path]:
    if not directory.is_dir():
        return []
    found: list[Path] = []
    for cs_file in sorted(directory.rglob("*.cs")):
        parts = cs_file.relative_to(directory).parts
        if any(part.lower() in {"bin", "obj"} for part in parts):
            continue
        found.append(cs_file)
    return found


def verify_compile_and_boundaries(
    root: Path,
    *,
    mode: str,
    configuration: str,
    required_floor: dict[str, dict[str, str]],
    review_lane_only: dict[str, dict[str, Any]],
    frozen_couplings: dict[str, list[str]],
    coupling_additions: dict[str, list[str]],
    skip_surface: bool,
) -> tuple[list[dict[str, Any]], dict[str, Path], dict[str, Any]]:
    defects: list[dict[str, Any]] = []
    portable_compile, portable_target = evaluate_msbuild_compile(
        root,
        PORTABLE_PROJECT,
        configuration,
        review_lane=(mode == "full"),
    )
    internal_compile, internal_target = evaluate_msbuild_compile(
        root,
        INTERNAL_PROJECT,
        configuration,
        review_lane=False,
    )

    overlap = sorted((portable_compile & internal_compile) - {SHARED_COLLECTION_FILE})
    for rel in overlap:
        defects.append(
            {
                "code": "DUPLICATE_COMPILE_ITEM",
                "caseId": None,
                "detail": f"Source file compiles in both conformance tiers: {rel}",
            }
        )

    # Verify every required floor source compiles in its approved tier.
    compile_by_tier = {"portable": portable_compile, "module-internal": internal_compile}
    missing_sources_reported: set[tuple[str, str]] = set()
    for case_id, entry in sorted(required_floor.items()):
        tier = entry["tier"]
        expected_source = entry["source"]
        if mode == "full" and case_id in review_lane_only:
            expected_source = f"tests/review/portable/{Path(expected_source).name}"
        if expected_source not in compile_by_tier[tier]:
            key = (tier, expected_source)
            if key not in missing_sources_reported:
                missing_sources_reported.add(key)
                defects.append(
                    {
                        "code": "MISSING_COMPILE_SOURCE",
                        "caseId": case_id,
                        "detail": f"Required {tier} source does not appear in evaluated MSBuild <Compile>: {expected_source}",
                    }
                )

    # In product mode, verify every review-lane-only source file still exists under tests/review/portable/.
    if mode == "product":
        checked_review_sources: set[str] = set()
        for case_id, row in sorted(review_lane_only.items()):
            # acceptedSource has shape "<7hex>:<path>:<start>-<end>"
            accepted_rel = row["acceptedSource"].split(":", 2)[1]
            review_rel = f"tests/review/portable/{Path(accepted_rel).name}"
            if review_rel in checked_review_sources:
                continue
            checked_review_sources.add(review_rel)
            if not (root / review_rel).is_file():
                defects.append(
                    {
                        "code": "MISSING_REVIEW_SOURCE",
                        "caseId": case_id,
                        "detail": f"Review-lane-only source file is missing: {review_rel}",
                    }
                )

    # Portable compile surface check via tests/compatibility/verify_portable_surface.py.
    surface_verified = False
    if not skip_surface:
        try:
            surface_mod = load_portable_surface_module(root)
            surface_props = {"ConformanceEvidenceReview": "true"} if mode == "full" else None
            evaluated = {
                "portable": surface_mod.msbuild(
                    root,
                    PORTABLE_PROJECT,
                    configuration,
                    resolved=True,
                    extra_properties=surface_props,
                )
            }
            surface_mod.portable_surface(root, evaluated, configuration, extra_properties=surface_props)
            surface_verified = True
        except Exception as error:  # noqa: BLE001 - fail closed on any surface violation
            defects.append(
                {
                    "code": "PORTABLE_SURFACE_VIOLATION",
                    "caseId": None,
                    "detail": str(error),
                }
            )

    # Server import checks across portable and module-internal tiers.
    portable_scan_paths = set(portable_compile)
    for directory in (
        root / "tests/Hexalith.Conversations.Conformance.Portable.Tests",
        root / "tests/review/portable",
    ):
        for cs_file in _iter_non_build_cs_files(directory):
            portable_scan_paths.add(cs_file.resolve().relative_to(root.resolve()).as_posix())

    for rel in sorted(portable_scan_paths):
        cs_path = root / rel
        if cs_path.is_file():
            usings = scan_server_usings(cs_path)
            if usings:
                defects.append(
                    {
                        "code": "PORTABLE_SERVER_IMPORT",
                        "caseId": None,
                        "detail": f"Portable source references Hexalith.Conversations.Server ({', '.join(usings)}): {rel}",
                    }
                )

    expected_couplings = dict(frozen_couplings)
    expected_couplings.update(coupling_additions)
    live_couplings: dict[str, list[str]] = {}
    internal_scan_paths = set(internal_compile)
    for cs_file in _iter_non_build_cs_files(root / "tests/Hexalith.Conversations.Conformance.Tests"):
        rel = cs_file.resolve().relative_to(root.resolve()).as_posix()
        if rel not in portable_compile:
            internal_scan_paths.add(rel)

    for rel in sorted(internal_scan_paths):
        cs_path = root / rel
        if not cs_path.is_file():
            continue
        usings = scan_server_usings(cs_path)
        if usings:
            live_couplings[rel] = usings
            if rel in portable_compile:
                defects.append(
                    {
                        "code": "PORTABLE_SERVER_IMPORT",
                        "caseId": None,
                        "detail": f"Server-referencing file is compiled in the portable tier: {rel}",
                    }
                )

    if live_couplings != expected_couplings:
        unexpected_files = sorted(set(live_couplings) - set(expected_couplings))
        missing_files = sorted(set(expected_couplings) - set(live_couplings))
        ns_diffs = [
            f"{rel} (expected={expected_couplings[rel]}, observed={live_couplings[rel]})"
            for rel in sorted(set(live_couplings) & set(expected_couplings))
            if live_couplings[rel] != expected_couplings[rel]
        ]
        defects.append(
            {
                "code": "SERVER_COUPLING_DRIFT",
                "caseId": None,
                "detail": (
                    f"Server-importing file inventory mismatch: unexpected={unexpected_files}, "
                    f"missing={missing_files}, namespaceDiffs={ns_diffs}"
                ),
            }
        )

    summary = {
        "portableCompileCount": len(portable_compile),
        "internalCompileCount": len(internal_compile),
        "portableSurfaceVerified": surface_verified,
        "serverCouplingFiles": sorted(live_couplings.keys()),
    }
    return defects, {"portable": portable_target, "module-internal": internal_target}, summary


def execute_conformance_dll(
    root: Path,
    dll_path: Path,
    trx_path: Path,
) -> tuple[int, datetime, datetime, str]:
    dll_bytes = read_regular_bytes(dll_path, root)
    assembly_sha256 = sha256_bytes(dll_bytes)
    started = datetime.now(timezone.utc)
    result = subprocess.run(
        ["dotnet", str(dll_path), "-failSkips", "-trx", str(trx_path)],
        cwd=root,
        capture_output=True,
        text=True,
        check=False,
        timeout=600,
    )
    finished = datetime.now(timezone.utc)
    # Re-read DLL after run to ensure assembly bytes did not mutate mid-execution.
    if sha256_bytes(read_regular_bytes(dll_path, root)) != assembly_sha256:
        raise MembershipError("ASSEMBLY_DIGEST_MISMATCH", f"Assembly bytes changed during execution: {dll_path}")
    return result.returncode, started, finished, assembly_sha256


def parse_and_validate_trx(
    trx_path: Path,
    *,
    tier: str,
    expected_assembly: str,
    floor: dict[str, dict[str, str]],
    expected_dll_path: Path | None = None,
    window_start: datetime | None = None,
    window_end: datetime | None = None,
) -> tuple[list[TrxCaseRecord], list[dict[str, Any]], dict[str, Any]]:
    """Parse one TRX receipt with strict 1:1 bijection and timestamp/assembly binding."""
    defects: list[dict[str, Any]] = []
    raw = read_regular_bytes(trx_path)
    trx_sha256 = sha256_bytes(raw)
    try:
        trx_root = ET.fromstring(raw)
    except ET.ParseError as error:
        raise MembershipError("INVALID_TRX", f"{tier}: malformed TRX XML: {error}") from error

    _check_trx_structure(trx_root, tier)
    run_id = trx_root.attrib.get("id", "")
    try:
        if str(UUID(run_id)) != run_id:
            raise ValueError("non-canonical UUID")
    except ValueError as error:
        raise MembershipError("INVALID_TRX", f"{tier}: TestRun@id is not a canonical UUID: {run_id!r}") from error

    ns = {"t": TRX_NS}
    times = trx_root.find("t:Times", ns)
    assert times is not None
    run_start = _parse_iso_datetime(times.attrib.get("start", ""), f"{tier}.Times@start")
    run_finish = _parse_iso_datetime(times.attrib.get("finish", ""), f"{tier}.Times@finish")
    if run_start > run_finish:
        raise MembershipError("STALE_RECEIPT", f"{tier}: Times@start ({run_start}) > Times@finish ({run_finish})")
    if window_start is not None:
        # Allow small 2-second clock jitter on runner start/finish boundaries while blocking stale receipts.
        tolerance = timedelta(seconds=2)
        if run_start < window_start - tolerance:
            defects.append(
                {
                    "code": "STALE_RECEIPT",
                    "caseId": None,
                    "detail": f"{tier}: TRX start {run_start.isoformat()} predates execution window {window_start.isoformat()}",
                }
            )
    if window_end is not None:
        tolerance = timedelta(seconds=2)
        if run_finish > window_end + tolerance:
            defects.append(
                {
                    "code": "STALE_RECEIPT",
                    "caseId": None,
                    "detail": f"{tier}: TRX finish {run_finish.isoformat()} exceeds execution window {window_end.isoformat()}",
                }
            )

    summary = trx_root.find("t:ResultSummary", ns)
    counters = trx_root.find("t:ResultSummary/t:Counters", ns)
    assert summary is not None and counters is not None
    results = trx_root.findall("t:Results/t:UnitTestResult", ns)
    definitions = trx_root.findall("t:TestDefinitions/t:UnitTest", ns)
    entries = trx_root.findall("t:TestEntries/t:TestEntry", ns)

    if not results:
        raise MembershipError("INVALID_TRX", f"{tier}: TRX contains zero UnitTestResult rows")

    def_by_id: dict[str, ET.Element] = {}
    for defn in definitions:
        tid = defn.attrib.get("id", "")
        try:
            if str(UUID(tid)) != tid:
                raise ValueError("non-canonical UUID")
        except ValueError as error:
            raise MembershipError("INVALID_TRX", f"{tier}: UnitTest@id is not a canonical UUID: {tid!r}") from error
        if tid in def_by_id:
            raise MembershipError("INVALID_TRX", f"{tier}: duplicate UnitTest@id: {tid}")
        def_by_id[tid] = defn

    if len(def_by_id) != len(results) or len(entries) != len(results):
        raise MembershipError(
            "INVALID_TRX",
            f"{tier}: TRX bijection broken (results={len(results)}, definitions={len(def_by_id)}, entries={len(entries)})",
        )

    entry_tuples: set[tuple[str, str, str]] = set()
    for entry in entries:
        tup = (
            entry.attrib.get("testId", ""),
            entry.attrib.get("executionId", ""),
            entry.attrib.get("testListId", ""),
        )
        if tup in entry_tuples:
            raise MembershipError("INVALID_TRX", f"{tier}: duplicate TestEntry tuple: {tup}")
        entry_tuples.add(tup)

    result_tuples: set[tuple[str, str, str]] = set()
    seen_test_ids: set[str] = set()
    seen_exec_ids: set[str] = set()
    records: list[TrxCaseRecord] = []
    expected_dll_name = f"{expected_assembly}.dll"

    for res in results:
        tid = res.attrib.get("testId", "")
        eid = res.attrib.get("executionId", "")
        lid = res.attrib.get("testListId", "")
        for field_name, field_val in (("testId", tid), ("executionId", eid), ("testListId", lid)):
            try:
                if str(UUID(field_val)) != field_val:
                    raise ValueError("non-canonical UUID")
            except ValueError as error:
                raise MembershipError("INVALID_TRX", f"{tier}: {field_name} is not a canonical UUID: {field_val!r}") from error
        if tid in seen_test_ids:
            raise MembershipError("DUPLICATE_TEST_ID", f"{tier}: duplicate testId in TRX Results: {tid}")
        if eid in seen_exec_ids:
            raise MembershipError("DUPLICATE_EXECUTION_ID", f"{tier}: duplicate executionId in TRX Results: {eid}")
        seen_test_ids.add(tid)
        seen_exec_ids.add(eid)
        result_tuples.add((tid, eid, lid))

        defn = def_by_id.get(tid)
        if defn is None:
            raise MembershipError("INVALID_TRX", f"{tier}: UnitTestResult references unknown testId: {tid}")
        execution = defn.find("t:Execution", ns)
        test_method = defn.find("t:TestMethod", ns)
        if execution is None or test_method is None:
            raise MembershipError("INVALID_TRX", f"{tier}: UnitTest {tid} missing Execution or TestMethod")
        if execution.attrib.get("id") != eid:
            raise MembershipError("INVALID_TRX", f"{tier}: UnitTest/Execution@id disagrees with UnitTestResult@executionId for {tid}")

        test_name = res.attrib.get("testName", "")
        if not test_name or defn.attrib.get("name") != test_name:
            raise MembershipError("INVALID_TRX", f"{tier}: UnitTest@name disagrees with UnitTestResult@testName for {tid}")

        class_name = test_method.attrib.get("className", "")
        method_name = test_method.attrib.get("name", "")
        if not class_name or not method_name:
            raise MembershipError("INVALID_TRX", f"{tier}: TestMethod missing className or name for {tid}")
        method_fqn = f"{class_name}.{method_name}"
        if test_name != method_fqn and not test_name.startswith(f"{method_fqn}("):
            raise MembershipError(
                "INVALID_TRX",
                f"{tier}: testName {test_name!r} does not match TestMethod {method_fqn!r}",
            )

        storage = defn.attrib.get("storage", "")
        code_base = test_method.attrib.get("codeBase", "")
        if not code_base or storage != code_base:
            raise MembershipError("INVALID_TRX", f"{tier}: storage disagrees with TestMethod@codeBase for {tid}")
        code_base_norm = code_base.replace("\\", "/")
        if code_base_norm.rsplit("/", 1)[-1] != expected_dll_name:
            raise MembershipError(
                "WRONG_ASSEMBLY",
                f"{tier}: expected assembly {expected_dll_name}, got codeBase {code_base!r}",
            )
        if expected_dll_path is not None:
            observed_path = Path(code_base)
            if observed_path.resolve(strict=False) != expected_dll_path.resolve(strict=False):
                defects.append(
                    {
                        "code": "ASSEMBLY_PATH_MISMATCH",
                        "caseId": test_name,
                        "detail": f"{tier}: TRX codeBase {code_base!r} does not match measured DLL {expected_dll_path}",
                    }
                )

        res_start = _parse_iso_datetime(res.attrib.get("startTime", ""), f"{tier}.{test_name}.startTime")
        res_end = _parse_iso_datetime(res.attrib.get("endTime", ""), f"{tier}.{test_name}.endTime")
        if not (run_start <= res_start <= res_end <= run_finish):
            defects.append(
                {
                    "code": "STALE_RECEIPT",
                    "caseId": test_name,
                    "detail": f"{tier}: result timestamps [{res_start.isoformat()}, {res_end.isoformat()}] fall outside run [{run_start.isoformat()}, {run_finish.isoformat()}]",
                }
            )

        # xUnit v3/v4 escapes quote delimiters in theory display names; normalize ONLY for exact known floor entries.
        canonical_name = test_name
        unescaped = test_name.replace(r'\"', '"')
        if test_name not in floor and unescaped in floor and floor[unescaped]["method"] == method_fqn:
            canonical_name = unescaped

        records.append(
            TrxCaseRecord(
                tier=tier,
                test_id=tid,
                execution_id=eid,
                test_list_id=lid,
                test_name=test_name,
                canonical_name=canonical_name,
                class_name=class_name,
                method_name=method_name,
                outcome=res.attrib.get("outcome", ""),
                code_base=code_base,
                start_time=res_start,
                end_time=res_end,
            )
        )

    if result_tuples != entry_tuples:
        raise MembershipError("INVALID_TRX", f"{tier}: TestEntries do not form a 1:1 bijection with UnitTestResults")

    outcomes = Counter(rec.outcome for rec in records)
    total_str = str(len(records))
    if counters.attrib.get("total") != total_str:
        defects.append(
            {
                "code": "TRX_COUNTERS_INVALID",
                "caseId": None,
                "detail": f"{tier}: Counters@total={counters.attrib.get('total')!r} != {total_str}",
            }
        )
    if summary.attrib.get("outcome") != "Completed":
        defects.append(
            {
                "code": "TRX_OUTCOME_NOT_COMPLETED",
                "caseId": None,
                "detail": f"{tier}: ResultSummary@outcome={summary.attrib.get('outcome')!r} (expected Completed)",
            }
        )
    if (
        counters.attrib.get("executed") != total_str
        or counters.attrib.get("passed") != total_str
        or any(counters.attrib.get(key) != "0" for key in ALLOWED_TRX_COUNTERS_ZERO)
    ):
        defects.append(
            {
                "code": "TRX_COUNTERS_INVALID",
                "caseId": None,
                "detail": f"{tier}: Counters are not 100% passing ({dict(counters.attrib)})",
            }
        )

    meta = {
        "runId": run_id,
        "trxSha256": trx_sha256,
        "started": run_start.isoformat(),
        "finished": run_finish.isoformat(),
        "totalRows": len(records),
        "outcomes": dict(outcomes),
    }
    return records, defects, meta


def verify_conformance_membership(
    root: Path,
    *,
    mode: str = "product",
    configuration: str = "Release",
    portable_trx: Path | None = None,
    internal_trx: Path | None = None,
    portable_dll: Path | None = None,
    internal_dll: Path | None = None,
    revision: str | None = None,
    decisions_path: Path | None = None,
    no_dispositions: bool = False,
    skip_msbuild: bool = False,
    skip_surface: bool = False,
    not_before: datetime | None = None,
    expected_portable_sha256: str | None = None,
    expected_internal_sha256: str | None = None,
    review_directory: Path | None = None,
) -> dict[str, Any]:
    root = root.resolve(strict=True)
    defects: list[dict[str, Any]] = []

    if mode not in {"product", "full"}:
        raise MembershipError("INVALID_MODE", f"Unsupported mode: {mode!r}")

    actual_head: str | None = None
    try:
        actual_head = run_git(root, "rev-parse", "HEAD")
    except MembershipError:
        actual_head = None

    effective_revision = revision or actual_head
    if effective_revision is None or not SHA1_RE.fullmatch(effective_revision):
        raise MembershipError("REVISION_MISMATCH", f"Invalid or unavailable Git revision: {effective_revision!r}")
    if revision is not None and actual_head is not None and not no_dispositions and review_directory is None and revision != actual_head:
        defects.append(
            {
                "code": "REVISION_MISMATCH",
                "caseId": None,
                "detail": f"Requested revision {revision} differs from repository HEAD {actual_head}",
            }
        )

    accepted_candidate, full_floor = load_story_92_floor(root)
    baseline_suites = load_baseline_suites(root)
    frozen_couplings = load_frozen_server_couplings(root)

    decision_bundle: dict[str, Any] | None = None
    review_lane_only: dict[str, dict[str, Any]] = {}
    coupling_additions: dict[str, list[str]] = {}
    expected_additions: dict[tuple[str, str, str], int] = {}

    if no_dispositions:
        required_floor = dict(full_floor)
    else:
        effective_decisions = decisions_path or (root / DEFAULT_DECISIONS_REL)
        decision_bundle = load_decisions_and_dispositions(root, full_floor, frozen_couplings, effective_decisions)
        review_lane_only = decision_bundle["reviewLaneOnly"]
        coupling_additions = decision_bundle["couplingAdditions"]
        if mode == "product":
            required_floor = {cid: entry for cid, entry in full_floor.items() if cid not in review_lane_only}
            allowed_lanes = {"product"}
        else:
            required_floor = dict(full_floor)
            allowed_lanes = {"product", "review"}
        for key, row in decision_bundle["reviewedAdditions"].items():
            if row["lane"] in allowed_lanes:
                expected_additions[key] = row["expectedCaseCount"]

    compile_summary: dict[str, Any] = {
        "portableCompileCount": None,
        "internalCompileCount": None,
        "portableSurfaceVerified": False,
        "serverCouplingFiles": [],
    }
    discovered_targets: dict[str, Path] = {}
    if not skip_msbuild:
        compile_defects, discovered_targets, compile_summary = verify_compile_and_boundaries(
            root,
            mode=mode,
            configuration=configuration,
            required_floor=required_floor,
            review_lane_only=review_lane_only,
            frozen_couplings=frozen_couplings,
            coupling_additions=coupling_additions,
            skip_surface=skip_surface,
        )
        defects.extend(compile_defects)

    resolved_dlls: dict[str, Path | None] = {
        "portable": portable_dll or discovered_targets.get("portable"),
        "module-internal": internal_dll or discovered_targets.get("module-internal"),
    }
    expected_sha = {
        "portable": expected_portable_sha256,
        "module-internal": expected_internal_sha256,
    }
    review_runs: dict[str, dict[str, Any]] = {}
    if review_directory is not None:
        review_dir = review_directory.resolve(strict=True)
        capture_record = read_json(review_dir / "capture.json")
        capture_base = capture_record.get("baselineRevision")
        if not isinstance(capture_base, str) or not SHA1_RE.fullmatch(capture_base) or capture_base != effective_revision:
            defects.append(
                {
                    "code": "REVISION_MISMATCH",
                    "caseId": None,
                    "detail": f"capture.json baselineRevision={capture_base!r} != effective revision {effective_revision!r}",
                }
            )
        if capture_record.get("configuration") != configuration:
            defects.append(
                {
                    "code": "CONFIGURATION_MISMATCH",
                    "caseId": None,
                    "detail": f"capture.json configuration={capture_record.get('configuration')!r} != {configuration!r}",
                }
            )
        runs = capture_record.get("runs", {})
        if not isinstance(runs, dict):
            raise MembershipError("CAPTURE_METADATA_MISMATCH", "capture.json runs must be an object")
        candidate_hashes: set[str] = set()
        expected_source_hash = (
            canonical_digest(capture_record["source"])
            if isinstance(capture_record.get("source"), dict)
            else None
        )
        for tier, lane, assembly_name in (
            ("portable", "Conformance.Portable.Tests", PORTABLE_ASSEMBLY),
            ("module-internal", "Conformance.Tests", INTERNAL_ASSEMBLY),
        ):
            run = runs.get(lane)
            if not isinstance(run, dict):
                raise MembershipError("MISSING_RECEIPT", f"capture.json missing lane {lane}")
            review_runs[tier] = run
            cand_sha = run.get("candidateSha256")
            if not isinstance(cand_sha, str) or not SHA256_RE.fullmatch(cand_sha):
                defects.append(
                    {
                        "code": "CAPTURE_METADATA_MISMATCH",
                        "caseId": None,
                        "detail": f"{tier}: capture.json missing/invalid candidateSha256",
                    }
                )
            else:
                candidate_hashes.add(cand_sha)
                if expected_source_hash is not None and cand_sha != expected_source_hash:
                    defects.append(
                        {
                            "code": "CAPTURE_METADATA_MISMATCH",
                            "caseId": None,
                            "detail": f"{tier}: capture.json candidateSha256 disagrees with source digest",
                        }
                    )
            if tier == "portable" and portable_trx is None:
                portable_trx = review_dir / f"{lane}.trx"
            if tier == "module-internal" and internal_trx is None:
                internal_trx = review_dir / f"{lane}.trx"
            archived_dll = review_dir / f"{assembly_name}.dll"
            resolved_dlls[tier] = archived_dll
            run_asm_sha = run.get("assemblySha256")
            if not isinstance(run_asm_sha, str) or not SHA256_RE.fullmatch(run_asm_sha):
                defects.append(
                    {
                        "code": "ASSEMBLY_DIGEST_MISMATCH",
                        "caseId": None,
                        "detail": f"{tier}: capture.json missing/invalid assemblySha256",
                    }
                )
            elif expected_sha[tier] is None:
                expected_sha[tier] = run_asm_sha
            run_id_val = run.get("runId")
            if not isinstance(run_id_val, str) or not run_id_val.strip():
                defects.append(
                    {
                        "code": "CAPTURE_METADATA_MISMATCH",
                        "caseId": None,
                        "detail": f"{tier}: capture.json missing/invalid runId",
                    }
                )
            if run.get("exitCode") != 0:
                defects.append(
                    {
                        "code": "EXECUTION_FAILED",
                        "caseId": None,
                        "detail": f"{tier}: capture.json recorded exitCode={run.get('exitCode')}",
                    }
                )
        if len(candidate_hashes) > 1:
            defects.append(
                {
                    "code": "CAPTURE_METADATA_MISMATCH",
                    "caseId": None,
                    "detail": f"capture.json candidateSha256 differs across conformance tiers: {sorted(candidate_hashes)}",
                }
            )

    tier_records: dict[str, list[TrxCaseRecord]] = {}
    tier_meta: dict[str, dict[str, Any]] = {}

    with TemporaryDirectory() as temp_dir:
        temp_root = Path(temp_dir)
        for tier, assembly_name, supplied_trx in (
            ("portable", PORTABLE_ASSEMBLY, portable_trx),
            ("module-internal", INTERNAL_ASSEMBLY, internal_trx),
        ):
            dll_path = resolved_dlls[tier]
            win_start = not_before
            win_end: datetime | None = None
            assembly_sha256: str | None = None
            dll_bytes: bytes | None = None
            expected_dll_for_trx: Path | None = None

            if supplied_trx is None:
                if dll_path is None:
                    raise MembershipError("MISSING_ASSEMBLY", f"No built DLL path available for {tier}")
                trx_path = temp_root / f"{tier}.trx"
                exit_code, win_start, win_end, assembly_sha256 = execute_conformance_dll(root, dll_path, trx_path)
                dll_bytes = read_regular_bytes(dll_path, root)
                expected_dll_for_trx = dll_path
                if exit_code != 0:
                    defects.append(
                        {
                            "code": "EXECUTION_FAILED",
                            "caseId": None,
                            "detail": f"{tier}: test host exited with code {exit_code}",
                        }
                    )
                if not trx_path.is_file():
                    raise MembershipError("MISSING_RECEIPT", f"{tier}: execution did not produce TRX output")
            else:
                trx_path = supplied_trx
                if tier in review_runs:
                    run = review_runs[tier]
                    if dll_path is not None and dll_path.is_file():
                        dll_bytes = read_regular_bytes(dll_path)
                        assembly_sha256 = sha256_bytes(dll_bytes)
                    expected_dll_for_trx = Path(run["codeBase"])
                    win_start = _parse_iso_datetime(run["started"], f"{tier}.capture.started")
                    win_end = _parse_iso_datetime(run["finished"], f"{tier}.capture.finished")
                    if sha256_bytes(read_regular_bytes(trx_path)) != run.get("receiptSha256"):
                        defects.append(
                            {
                                "code": "RECEIPT_DIGEST_MISMATCH",
                                "caseId": None,
                                "detail": f"{tier}: TRX digest disagrees with capture.json receiptSha256",
                            }
                        )
                elif dll_path is not None and dll_path.is_file():
                    dll_bytes = read_regular_bytes(dll_path)
                    assembly_sha256 = sha256_bytes(dll_bytes)
                    expected_dll_for_trx = dll_path

            if expected_sha[tier] is not None:
                if assembly_sha256 != expected_sha[tier]:
                    defects.append(
                        {
                            "code": "ASSEMBLY_DIGEST_MISMATCH",
                            "caseId": None,
                            "detail": f"{tier}: assembly SHA-256 {assembly_sha256} != expected {expected_sha[tier]}",
                        }
                    )

            # Bind compiled PE conformance DLLs to the exact tested Git revision via AssemblyInformationalVersion.
            require_pe_revision = (not skip_msbuild) or (review_directory is not None) or (
                dll_bytes is not None and dll_bytes.startswith(b"MZ")
            )
            if require_pe_revision:
                if dll_bytes is None:
                    defects.append(
                        {
                            "code": "REVISION_MISMATCH",
                            "caseId": None,
                            "detail": f"{tier}: conformance assembly is missing; cannot verify embedded revision",
                        }
                    )
                else:
                    embedded_revisions = extract_pe_informational_revisions(dll_bytes)
                    if embedded_revisions != {effective_revision}:
                        defects.append(
                            {
                                "code": "REVISION_MISMATCH",
                                "caseId": None,
                                "detail": (
                                    f"{tier}: embedded assembly revision {sorted(embedded_revisions)} "
                                    f"!= expected {effective_revision}"
                                ),
                            }
                        )

            records, trx_defects, meta = parse_and_validate_trx(
                trx_path,
                tier=tier,
                expected_assembly=assembly_name,
                floor=full_floor,
                expected_dll_path=expected_dll_for_trx,
                window_start=win_start,
                window_end=win_end,
            )
            defects.extend(trx_defects)
            if tier in review_runs:
                expected_run_id = review_runs[tier].get("runId")
                if isinstance(expected_run_id, str) and expected_run_id and meta["runId"] != expected_run_id:
                    defects.append(
                        {
                            "code": "CAPTURE_METADATA_MISMATCH",
                            "caseId": None,
                            "detail": f"{tier}: TRX runId {meta['runId']!r} != capture.json runId {expected_run_id!r}",
                        }
                    )
            meta["assemblySha256"] = assembly_sha256
            meta["dllPath"] = str(dll_path) if dll_path is not None else None
            tier_records[tier] = records
            tier_meta[tier] = meta

    # Verify the 14 baseline *ConformanceSuiteTest classes across both tiers.
    observed_suites = {
        rec.class_name.rsplit(".", 1)[-1]
        for records in tier_records.values()
        for rec in records
        if rec.class_name.rsplit(".", 1)[-1].endswith("ConformanceSuiteTest")
    }
    if observed_suites != baseline_suites:
        defects.append(
            {
                "code": "SUITE_CLASS_DRIFT",
                "caseId": None,
                "detail": (
                    f"Suite classes differ from 14-suite baseline: "
                    f"missing={sorted(baseline_suites - observed_suites)}, "
                    f"unexpected={sorted(observed_suites - baseline_suites)}"
                ),
            }
        )

    # Index observed records by canonical_name for floor matching.
    by_canonical: dict[str, list[TrxCaseRecord]] = {}
    for records in tier_records.values():
        for rec in records:
            by_canonical.setdefault(rec.canonical_name, []).append(rec)

    missing_floor: list[str] = []
    duplicated_floor: list[str] = []
    moved_floor: list[str] = []
    non_passing_floor: list[str] = []
    floor_passed_count = 0

    for case_id, entry in sorted(required_floor.items()):
        matches = by_canonical.get(case_id, [])
        if not matches:
            missing_floor.append(case_id)
            defects.append(
                {
                    "code": "MISSING_BASELINE_CASE",
                    "caseId": case_id,
                    "detail": f"Retained {entry['tier']} floor case did not execute",
                }
            )
            continue
        if len(matches) > 1:
            duplicated_floor.append(case_id)
            defects.append(
                {
                    "code": "DUPLICATE_EXECUTION",
                    "caseId": case_id,
                    "detail": f"Retained floor case executed {len(matches)} times across tiers {[m.tier for m in matches]}",
                }
            )
        wrong_tiers = sorted({m.tier for m in matches if m.tier != entry["tier"]})
        if wrong_tiers:
            moved_floor.append(case_id)
            defects.append(
                {
                    "code": "UNREVIEWED_TIER_MOVE",
                    "caseId": case_id,
                    "detail": f"Retained case expected in {entry['tier']}, executed in {wrong_tiers}",
                }
            )
        bad_outcomes = [m.outcome for m in matches if m.outcome != "Passed"]
        if bad_outcomes:
            non_passing_floor.append(case_id)
            defects.append(
                {
                    "code": "NON_PASSING_CASE",
                    "caseId": case_id,
                    "detail": f"Retained case did not pass: outcomes={bad_outcomes}",
                }
            )
        if len(matches) == 1 and not wrong_tiers and not bad_outcomes:
            floor_passed_count += 1

    # In product mode, check that review-lane-only cases did not move to module-internal or leak into product TRX.
    if mode == "product" and not no_dispositions:
        for case_id in sorted(review_lane_only):
            matches = by_canonical.get(case_id, [])
            if matches:
                tiers_found = sorted({m.tier for m in matches})
                if "module-internal" in tiers_found:
                    defects.append(
                        {
                            "code": "UNREVIEWED_TIER_MOVE",
                            "caseId": case_id,
                            "detail": "Review-lane-only portable case executed in module-internal tier",
                        }
                    )
                else:
                    defects.append(
                        {
                            "code": "UNEXPECTED_REVIEW_CASE_IN_PRODUCT",
                            "caseId": case_id,
                            "detail": "Review-lane-only case executed in product mode without being recorded in ordinaryRestoredFromDispositionsV2",
                        }
                    )

    # Separate additions accounting keyed by (tier, className, methodName) counting UNIQUE testIds.
    observed_additions_ids: dict[tuple[str, str, str], set[str]] = {}
    observed_additions_non_passing: list[str] = []
    for tier, records in tier_records.items():
        for rec in records:
            if rec.canonical_name in required_floor or (mode == "product" and rec.canonical_name in review_lane_only):
                continue
            key = (tier, rec.class_name, rec.method_name)
            observed_additions_ids.setdefault(key, set()).add(rec.test_id)
            if rec.outcome != "Passed":
                observed_additions_non_passing.append(rec.test_name)
                defects.append(
                    {
                        "code": "NON_PASSING_CASE",
                        "caseId": rec.test_name,
                        "detail": f"Addition case in {tier} did not pass: outcome={rec.outcome}",
                    }
                )

    observed_addition_counts = {key: len(ids) for key, ids in observed_additions_ids.items()}
    if not no_dispositions:
        for key, observed_count in sorted(observed_addition_counts.items()):
            tier, cls, method = key
            if key not in expected_additions:
                defects.append(
                    {
                        "code": "UNREVIEWED_ADDITION",
                        "caseId": f"{cls}.{method}",
                        "detail": f"Unreviewed {tier} addition ({observed_count} case(s)) is absent from reviewedAdditions",
                    }
                )
            elif expected_additions[key] != observed_count:
                defects.append(
                    {
                        "code": "REVIEWED_ADDITION_COUNT_MISMATCH",
                        "caseId": f"{cls}.{method}",
                        "detail": f"{tier} addition expected {expected_additions[key]} unique testId(s), observed {observed_count}",
                    }
                )
        for key, exp_count in sorted(expected_additions.items()):
            if key not in observed_addition_counts:
                tier, cls, method = key
                defects.append(
                    {
                        "code": "REVIEWED_ADDITION_COUNT_MISMATCH",
                        "caseId": f"{cls}.{method}",
                        "detail": f"Reviewed {tier} addition expected {exp_count} unique testId(s), observed 0",
                    }
                )

    report = {
        "schemaVersion": "conformance-membership-verification-v1",
        "status": "PASS" if not defects else "FAIL",
        "mode": mode,
        "configuration": configuration,
        "revision": effective_revision,
        "acceptedStory92Candidate": accepted_candidate,
        "noDispositions": no_dispositions,
        "decisionsStatus": None if decision_bundle is None else decision_bundle["document"]["status"],
        "A-1": "open" if decision_bundle is None else decision_bundle["document"]["A-1"],
        "floor": {
            "immutableTotal": len(full_floor),
            "requiredInMode": len(required_floor),
            "passedExactlyOnce": floor_passed_count,
            "reviewLaneOnlyAccounted": len(review_lane_only) if (mode == "product" and not no_dispositions) else 0,
            "missingCount": len(missing_floor),
            "duplicatedCount": len(duplicated_floor),
            "movedCount": len(moved_floor),
            "nonPassingCount": len(non_passing_floor),
            "missing": missing_floor,
            "duplicated": duplicated_floor,
            "moved": moved_floor,
            "nonPassing": non_passing_floor,
        },
        "additions": {
            "expectedTotal": sum(expected_additions.values()),
            "observedTotal": sum(observed_addition_counts.values()),
            "distinctMethods": len(observed_addition_counts),
            "byMethod": [
                {
                    "tier": tier,
                    "className": cls,
                    "methodName": method,
                    "uniqueTestIds": count,
                }
                for (tier, cls, method), count in sorted(observed_addition_counts.items())
            ],
        },
        "suites": {
            "expectedCount": len(baseline_suites),
            "observedCount": len(observed_suites),
            "observed": sorted(observed_suites),
        },
        "compileAndBoundaries": compile_summary,
        "tiers": tier_meta,
        "defectCount": len(defects),
        "defects": defects,
    }
    return report


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repository", type=Path, default=Path.cwd())
    parser.add_argument("--mode", choices=("product", "full"), default="product")
    parser.add_argument("--configuration", choices=("Release", "Debug"), default="Release")
    parser.add_argument("--portable-trx", type=Path, default=None)
    parser.add_argument("--internal-trx", type=Path, default=None)
    parser.add_argument("--portable-dll", type=Path, default=None)
    parser.add_argument("--internal-dll", type=Path, default=None)
    parser.add_argument("--revision", default=None)
    parser.add_argument("--decisions", type=Path, default=None)
    parser.add_argument("--no-dispositions", action="store_true")
    parser.add_argument("--skip-msbuild", action="store_true")
    parser.add_argument("--skip-surface", action="store_true")
    parser.add_argument("--expected-portable-sha256", default=None)
    parser.add_argument("--expected-internal-sha256", default=None)
    parser.add_argument("--review-directory", type=Path, default=None)
    parser.add_argument("--output", type=Path, default=None)
    args = parser.parse_args(argv)

    try:
        report = verify_conformance_membership(
            args.repository,
            mode=args.mode,
            configuration=args.configuration,
            portable_trx=args.portable_trx,
            internal_trx=args.internal_trx,
            portable_dll=args.portable_dll,
            internal_dll=args.internal_dll,
            revision=args.revision,
            decisions_path=args.decisions,
            no_dispositions=args.no_dispositions,
            skip_msbuild=args.skip_msbuild,
            skip_surface=args.skip_surface,
            expected_portable_sha256=args.expected_portable_sha256,
            expected_internal_sha256=args.expected_internal_sha256,
            review_directory=args.review_directory,
        )
    except MembershipError as error:
        failure = {
            "schemaVersion": "conformance-membership-verification-v1",
            "status": "FAIL",
            "mode": args.mode,
            "configuration": args.configuration,
            "defectCount": 1,
            "defects": [{"code": error.code, "caseId": error.case_id, "detail": error.message}],
        }
        if args.output is not None:
            args.output.write_text(json.dumps(failure, indent=2) + "\n", encoding="utf-8")
        print(f"FAIL: {error.code}: {error.message}", file=sys.stderr)
        return 1

    if args.output is not None:
        args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")

    floor = report["floor"]
    additions = report["additions"]
    if report["status"] == "PASS":
        print(
            f"PASS ({report['mode']}): floor={floor['passedExactlyOnce']}/{floor['requiredInMode']} "
            f"(reviewLaneOnly={floor['reviewLaneOnlyAccounted']}), "
            f"additions={additions['observedTotal']}/{additions['expectedTotal']}, "
            f"suites={report['suites']['observedCount']}/{report['suites']['expectedCount']}, "
            f"serverCouplingFiles={len(report['compileAndBoundaries']['serverCouplingFiles'])}"
        )
        return 0

    print(
        f"FAIL ({report['mode']}): {report['defectCount']} defect(s); "
        f"floor={floor['passedExactlyOnce']}/{floor['requiredInMode']} "
        f"(missing={floor['missingCount']}, dup={floor['duplicatedCount']}, moved={floor['movedCount']}, nonPass={floor['nonPassingCount']})",
        file=sys.stderr,
    )
    for defect in report["defects"][:25]:
        suffix = f" [{defect['caseId']}]" if defect["caseId"] else ""
        print(f"  - {defect['code']}{suffix}: {defect['detail']}", file=sys.stderr)
    if len(report["defects"]) > 25:
        print(f"  ... and {len(report['defects']) - 25} more defect(s)", file=sys.stderr)
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
