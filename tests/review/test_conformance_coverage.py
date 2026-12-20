"""Story 9.7 release review only. Verify a submission with --reconcile CAPTURE_ID.

For a new measurement, use --collect in a separate mapped checkout after restoring
all four projects. Keep .artifacts/conformance-review/<id> with the report. Verification
reopens each original TRX and test DLL. Only Quality / CI can grant credit.
"""

import argparse
from collections import Counter
from copy import deepcopy
import importlib.util
import json
import re
import sys
import xml.etree.ElementTree as ET
from datetime import datetime, timedelta
from pathlib import Path, PureWindowsPath, PurePosixPath
from tempfile import TemporaryDirectory
from uuid import UUID

import pytest

from capture_conformance import (
    ACCEPTED_REPORT, ACCEPTED_REPORT_V2, ACCEPTED_REPORT_V2_SHA256, ACCEPTED_REPORT_V3, ACCEPTED_REPORT_V3_SHA256,
    ACCEPTED_REPORTS, LANES, PORTABLE, REPORT, ROOT, RUNS, candidate, capture, check_accepted_report,
    check_accepted_reports, check_archived_paths, check_ignored_sdk_inputs, git, gitlinks, source_files, source_patch,
    verify_mapping, verify_source_patch,
)
from test_conformance_dispositions import (
    LEDGER, INVENTORY_SHA256, DECISION_SHA256, SUCCESSOR, REQUEST, REQUEST_SHA256, REFRESHED_SHA256,
    RENEWED_DECISION_SHA256, canonical_digest, check_corroboration, check_decisions, digest, read_json,
    passing_counters, relative, submitted_binding, regular_blob, regular_bytes, check_trx_structure, fields,
)

GATEWAY = "Hexalith.Conversations.IntegrationTests.Projections.ConversationProjectionGatewayDispatchLiveTests."
SIGNED_SOURCE = "c6670fac7347ecd7240f7bab7e5e23147c8dfc65"
POPULATION = "Hexalith.Conversations.IntegrationTests.Projections.ConversationProjectionReadStorePopulationLiveTests."
SERVER = "Hexalith.Conversations.Server.Tests.Projections.ConversationAsyncProjectionHandlerTest."
SUPPORT = {
    "Server.Tests": [
        SERVER + "AcceptedAppendShouldCompleteOnlyAfterBothExactKeysAreDurable",
        SERVER + "StableDuplicateShouldConvergeWithoutDuplicatingTheTenantIndex",
    ],
    "IntegrationTests": [
        GATEWAY + "GatewayDeliveryShouldPopulateConfiguredStateStoreAndProductionQueries",
        GATEWAY + "DuplicateGatewayDeliveryShouldConvergeWithoutChangingPersistedState",
        POPULATION + "ProductionDispatchShouldPopulateExactKeysAndCurrentDetailListQueries",
    ],
    "Conformance.Tests": [
        "Hexalith.Conversations.Conformance.Tests.DerivedProjectionKeyConformanceTest.RuntimeProjectionKeysPreserveTheirContract",
    ],
}
RECOVERY = {
    "Server.Tests": [
        SERVER + "CrossTenantEventShouldFailWithOnlyAnAcceptedRoutePositionBarrier",
        SERVER + "SecondWriteFailureShouldBeRetryableAndRetryShouldConverge",
        SERVER + "UnavailableStoreShouldReturnIndeterminateWithoutRawStorageDetail",
        SERVER + "RejectionProofShouldRejectForeignWritesOrContents",
    ],
    "IntegrationTests": [
        POPULATION + "DerivedStateDeletionAndFullReplayShouldRestoreEquivalentKeysAndQueries",
        "Hexalith.Conversations.IntegrationTests.Epic16.Story16_2TenantIndexLiveTests.IndexLossAndTenantCreationRedeliveryShouldNotReportCurrentEmpty",
    ],
}


def assignments():
    ledger = read_json(LEDGER)
    inventory = ledger["inventory"]
    assert canonical_digest(inventory) == ledger["inventorySha256"] == INVENTORY_SHA256
    check_decisions(ledger["decisions"], inventory)
    assert canonical_digest(ledger["decisions"][0]) == DECISION_SHA256

    # Story 9.6 renewed only the row 96 corroboration and handoff pointer.
    # The v1 decision cannot approve the refreshed inventory.
    successor = read_json(SUCCESSOR)
    assert successor["baseLedger"] == relative(LEDGER) and successor["baseInventorySha256"] == INVENTORY_SHA256
    assert digest(REQUEST.read_bytes()) == REQUEST_SHA256
    request = read_json(REQUEST)
    assert request["reviewedArtifacts"]["ledger"] == submitted_binding(successor)
    inventory["handoff"]["artifact"] = relative(SUCCESSOR)
    assert inventory["handoff"] == successor["handoff"]
    inventory["row96"] = successor["row96"]
    assert canonical_digest(inventory) == successor["inventorySha256"] == REFRESHED_SHA256
    check_decisions(successor["decisions"], inventory, request)
    assert canonical_digest(successor["decisions"][0]) == RENEWED_DECISION_SHA256
    check_corroboration(inventory["row96"])
    cases = [row for row in inventory["cases"] if row["coverageStory"] in {"9.7", "9.8"}]
    assert len(cases) == len({row["caseId"] for row in cases}) == 109
    assert Counter(row["coverageStory"] for row in cases) == {"9.7": 104, "9.8": 5}
    return inventory["acceptedRevision"], cases


def source_binding(row, revision, blobs):
    """Expose both exact definitions to reviewers, including line spans and the current source file digest."""
    short, name, span = row["acceptedSource"].split(":")
    assert short == revision[:7] and re.fullmatch("[0-9a-f]{40}", revision)
    if name not in blobs:
        blobs[name] = regular_blob(revision, name).splitlines(keepends=True)
    first, last = map(int, span.split("-"))
    assert 1 <= first <= last <= len(blobs[name])
    accepted = b"".join(blobs[name][first - 1:last])
    method = row["caseId"].rsplit(".", 1)[-1]
    assert f"public void {method}()".encode() in accepted and row["approvedTier"] == "portable"
    current = Path(name) if row["number"] in (74, 77) else Path("tests/review/portable") / Path(name).name
    data = regular_bytes(ROOT / current)
    lines = data.splitlines(keepends=True)
    # Current facts may await external tools. Still require one exact parameterless definition.
    signatures = {f"public {kind} {method}()".encode() for kind in ("void", "async Task")}
    start, = [i for i, line in enumerate(lines) if line.strip() in signatures]
    # These are parameterless facts in file-scoped classes. Fail closed if a
    # closing brace is missing rather than consuming the following member.
    assert lines[start + 1].strip() == b"{"
    end = next(i for i in range(start + 2, len(lines)) if lines[i].strip() and not lines[i].startswith(b"        "))
    assert lines[end].rstrip() == b"    }"
    span_bytes = b"".join(lines[start:end+1])
    return {
        "acceptedSource": row["acceptedSource"], "acceptedSpanSha256": digest(accepted),
        "currentSource": f"{current.as_posix()}:{start+1}-{end+1}",
        "currentSpanSha256": digest(span_bytes), "currentFileSha256": digest(data),
        "normalizedSpanEqual": accepted.replace(b"\r\n", b"\n") == span_bytes.replace(b"\r\n", b"\n"),
    }


def when(value):
    instant = datetime.fromisoformat(value)
    assert instant.utcoffset() is not None
    return instant


def index_receipt(root, run):
    check_trx_structure(root)
    assert root.attrib["id"] == run["runId"]
    times, = root.findall("{*}Times")
    begin, end = (when(times.attrib[key]) for key in ("start", "finish"))
    assert when(run["started"]) <= begin <= end <= when(run["finished"])
    summary, = root.findall("{*}ResultSummary")
    counters, = summary.findall("{*}Counters")
    result_group, = root.findall("{*}Results")
    results = result_group.findall("{*}UnitTestResult")
    assert len(result_group) == len(results)
    definition_group, = root.findall("{*}TestDefinitions")
    definitions = definition_group.findall("{*}UnitTest")
    assert len(definition_group) == len(definitions)
    by_id = {definition.attrib["id"]: definition for definition in definitions}
    assert len(by_id) == len(definitions) == len(results) > 0
    assert counters.attrib == passing_counters(len(results))
    assert {r.attrib["testId"] for r in results} == by_id.keys()
    assert len({r.attrib["executionId"] for r in results}) == len(results)
    entries, = root.findall("{*}TestEntries")
    key = ("testId", "executionId", "testListId")
    assert len(entries) == len(results)
    assert {tuple(e.attrib[k] for k in key) for e in entries.findall("{*}TestEntry")} == {
        tuple(r.attrib[k] for k in key) for r in results
    }
    by_method = {}
    for result in results:
        for field in ("testId", "executionId", "testListId"):
            assert str(UUID(result.attrib[field])) == result.attrib[field]
        assert begin <= when(result.attrib["startTime"]) <= when(result.attrib["endTime"]) <= end
        definition = by_id[result.attrib["testId"]]
        assert definition.attrib["name"] == result.attrib["testName"]
        execution, = definition.findall("{*}Execution")
        method, = definition.findall("{*}TestMethod")
        by_method.setdefault((method.attrib["className"], method.attrib["name"]), []).append(definition)
        assert execution.attrib["id"] == result.attrib["executionId"]
        assert definition.attrib["storage"] == method.attrib["codeBase"] == run["codeBase"]
        adapter = f"executor://{run['runId']}/xunit.v3/"
        assert method.attrib["adapterTypeName"].startswith(adapter) and method.attrib["adapterTypeName"][len(adapter):].strip()
    assert all(r.attrib["outcome"] == "Passed" for r in results)
    assert type(run["exitCode"]) is int and run["exitCode"] == 0, "An unfiltered lane failed"
    assert summary.attrib["outcome"] == "Completed"
    return results, by_method


def exact_pass(index, run, name):
    results, definitions = index
    result, = [r for r in results if r.attrib["testName"] == name]
    assert result.attrib["outcome"] == "Passed", name
    class_name, method_name = name.rsplit(".", 1)
    definition, = definitions.get((class_name, method_name), [])
    assert definition.attrib["name"] == name
    assert definition.attrib["id"] == result.attrib["testId"]
    return {"testId": definition.attrib["id"], "executionId": result.attrib["executionId"],
            "testName": name, "runId": run["runId"]}


def run_root(lane, run, configuration):
    fields(run, "candidateSha256 assemblySha256 codeBase receiptSha256 runId started finished exitCode")
    dll = "Hexalith.Conversations." + lane + ".dll"
    path = run["codeBase"]
    location = PureWindowsPath(path) if PureWindowsPath(path).drive else PurePosixPath(path)
    assert location.is_absolute() and ".." not in location.parts and len(location.parts) >= 7
    assert location.parts[-6:] == ("tests", dll[:-4], "bin", configuration, "net11.0", dll)
    return location.parents[5]


def verify_lane(directory, lane, run, source_hash, configuration):
    assert run["candidateSha256"] == source_hash
    run_root(lane, run, configuration)
    dll = "Hexalith.Conversations." + lane + ".dll"
    archive = directory / dll
    receipt = directory / (lane + ".trx")
    assert digest(regular_bytes(archive)) == run["assemblySha256"]
    raw = regular_bytes(receipt)
    assert digest(raw) == run["receiptSha256"]
    return index_receipt(ET.fromstring(raw), run)


def signed_sources(revision):
    report = read_json(ROOT / "docs/release-evidence/success-metric-report-and-attestation-v1.json")
    moves = {
        "_bmad-output/planning-artifacts/prd.md": "_bmad-output/archive/conversations-product-contract-2026-05-31.md",
        "_bmad-output/planning-artifacts/architecture.md": "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md",
    }
    sources = []
    assert len(report["sourceArtifacts"]) == len({item["path"] for item in report["sourceArtifacts"]}) == 32
    for item in report["sourceArtifacts"]:
        path = item["path"]
        assert digest(regular_blob(SIGNED_SOURCE, path)) == item["sha256"]
        if path.startswith("_bmad-output/implementation-artifacts/"):
            location = revision + ":" + path
            assert digest(regular_blob(revision, path)) == item["sha256"]
        elif path in moves or path == "docs/domain-module-authoring-template.md":
            location = moves.get(path, path)
        else:
            continue
        observed = item["sha256"] if location.startswith(revision + ":") else digest(regular_bytes(ROOT / location))
        sources.append({**item, "location": location, "observedSha256": observed,
                        "change": "byte-identical archive" if observed == item["sha256"] else "supersession",
                        "review": "pending Quality / CI"})
    return sources


def _load_membership_verifier():
    script = ROOT / "scripts/verify-conformance-membership.py"
    spec = importlib.util.spec_from_file_location("_verify_conformance_membership", script)
    assert spec is not None and spec.loader is not None
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


def evidence_instructions(capture_id, configuration):
    script = "uv run --frozen python tests/review/test_conformance_coverage.py"
    result = {"Debug": "$source_result", "Release": "$package_result"}[configuration]
    mapped = f'mapped "{result}"'
    return "\n".join([
        "Verify this submission without writing a new report. Keep the full capture directory.",
        'scratch=$(mktemp -d); trap \'rm -rf -- "$scratch"\' EXIT; export TMPDIR="$scratch" TMP="$scratch" TEMP="$scratch"',
        f"{script} --reconcile {capture_id}",
        "uv run --frozen pytest -q tests/review",
        f"For a fresh clone follow .artifacts/conformance-review/{capture_id}/replay.md.",
        "",
        f"Collect a new {configuration} measurement only in a separate checkout with the recorded gitlinks.",
        "Prepare the mapping and mapped function from docs/runbooks/current-change-validation.md.",
        "Collection replaces the local v3 report (preserving accepted v1 and v2) and enables ConformanceEvidenceReview for portable tests.",
        *(f"{mapped} dotnet restore tests/Hexalith.Conversations.{lane} -m:1" for lane in LANES),
        f"{mapped} {script} --collect",
    ])


def reconcile(directory):
    revision, cases = assignments()
    assert directory.resolve() == directory and directory.parent == RUNS
    record = read_json(directory / "capture.json")
    assert set(record) == {"baselineRevision", "source", "configuration", "mappingSha256", "runs"}
    assert record["source"] == candidate()
    base = record["baselineRevision"]
    assert re.fullmatch("[a-f0-9]{40}", base)
    git("merge-base", "--is-ancestor", base, "HEAD")
    git("merge-base", "--is-ancestor", revision, base)
    assert gitlinks(base) == record["source"]["gitlinks"]
    source_hash = canonical_digest(record["source"])
    runs = record["runs"]
    assert list(runs) == list(LANES)
    root, = {run_root(lane, run, record["configuration"]) for lane, run in runs.items()}
    assert all(str(UUID(run["runId"])) == run["runId"] for run in runs.values())
    assert len({r["runId"] for r in runs.values()}) == len(LANES)
    assert read_json(directory / "support.json") == {lane: runs[lane] for lane in SUPPORT}
    assert record["configuration"] in ("Release", "Debug")
    assert re.fullmatch("[a-f0-9]{64}", record["mappingSha256"])
    verify_mapping(directory / "mapping.json", record["mappingSha256"], record["configuration"],
                   root, record["source"]["gitlinks"])
    indices = {}
    previous = None
    for lane, run in runs.items():
        assert previous is None or previous <= when(run["started"])
        previous = when(run["finished"])
        indices[lane] = verify_lane(directory, lane, run, source_hash, record["configuration"])
    rows, blobs = [], {}
    for case in cases:
        row = {key: case[key] for key in ("number", "caseId", "acceptedLedger", "group", "obligation", "requiredClosureIds")}
        if "additionalRequirement" in case:
            row["additionalRequirement"] = case["additionalRequirement"]
        row.update(source_binding(case, revision, blobs))
        row["portable"] = exact_pass(indices[PORTABLE], runs[PORTABLE], case["caseId"])
        if case["number"] in (66, 68):
            row["support"] = {}
            for lane, required in SUPPORT.items():
                names = required + (RECOVERY.get(lane, []) if case["number"] == 68 else [])
                row["support"][lane] = [exact_pass(indices[lane], runs[lane], name) for name in names]
        row.update(outcome="PASS", credit=False, review="pending Quality / CI")
        rows.append(row)
    sources = signed_sources(revision)
    verifier = _load_membership_verifier()
    floor_check = verifier.verify_conformance_membership(
        ROOT,
        mode="full",
        configuration=record["configuration"],
        review_directory=directory,
        revision=base,
        skip_msbuild=True,
        skip_surface=True,
    )
    assert floor_check["status"] == "PASS", f"Full 415-case floor verification failed: {floor_check['defects']}"
    assert floor_check["floor"]["passedExactlyOnce"] == 415
    assert floor_check["floor"]["requiredInMode"] == 415
    return {
        "schemaVersion": "conformance-case-coverage-v3", "story": "9.8", "acceptedRevision": revision,
        "baseLedger": relative(LEDGER), "baseInventorySha256": INVENTORY_SHA256, "baseDecisionSha256": DECISION_SHA256,
        "ledger": relative(SUCCESSOR), "inventorySha256": REFRESHED_SHA256, "decisionSha256": RENEWED_DECISION_SHA256,
        "candidateSha256": source_hash,
        "signedSourceRevision": SIGNED_SOURCE,
        "captureId": directory.name, "captureSha256": digest((directory / "capture.json").read_bytes()),
        "sourcePatchSha256": digest(regular_bytes(directory / "source.patch")),
        "supportSha256": digest((directory / "support.json").read_bytes()),
        "reconcilerSha256": digest(Path(__file__).read_bytes()), **record,
        "evidence": evidence_instructions(directory.name, record["configuration"]),
        "status": "pending Quality / CI review", "credit": 0, "A-1": "open",
        "limits": "Review each mapping, addition, residual Server coupling, and change against FR-20 and SM-C1. A-1 remains open until Quality / CI records acceptance. No release authorization.",
        "row68": "One content-free accepted-route position barrier only. Partial replay restores Current detail and Rebuilding list. Story 16.4 still owes verified tenant-wide recovery with Current detail and list.",
        "relocationsAndSupersessions": sources,
        "unfilteredTotals": {lane: len(index[0]) for lane, index in indices.items()},
        "floorVerification": {
            "status": floor_check["status"],
            "requiredInMode": floor_check["floor"]["requiredInMode"],
            "passedExactlyOnce": floor_check["floor"]["passedExactlyOnce"],
            "additionsObserved": floor_check["additions"]["observedTotal"],
            "additionsExpected": floor_check["additions"]["expectedTotal"],
            "suitesObserved": floor_check["suites"]["observedCount"],
        },
        "assigned": len(rows), "cases": rows,
    }


@pytest.fixture(scope="module")
def observed():
    active = REPORT if REPORT.is_file() else ACCEPTED_REPORT_V3
    assert active.is_file() and not active.is_symlink(), "Restore the submitted report before verification"
    report = read_json(active)
    directory = RUNS / str(UUID(report["captureId"]))
    assert directory.resolve() == directory and directory.is_dir(), f"Missing review evidence at {directory}"
    return report, directory


def test_accepted_v1_report_is_unchanged(tmp_path):
    check_accepted_reports()
    for path, expected_sha256, label in ACCEPTED_REPORTS:
        check_accepted_report(path, expected_sha256, label)
        edited = tmp_path / path.name
        edited.write_bytes(regular_bytes(path) + b" ")
        with pytest.raises(AssertionError, match=f"Accepted {label} coverage report changed"):
            check_accepted_report(edited, expected_sha256, label)


def test_reconcile_all_assigned_passes(observed):
    report, directory = observed
    if REPORT.is_file():
        verify_submission(directory, reconcile(directory))
    else:
        check_accepted_report(ACCEPTED_REPORT_V3, ACCEPTED_REPORT_V3_SHA256, "v3")
        assert digest(regular_bytes(directory / "submitted.json")) == ACCEPTED_REPORT_V3_SHA256
        assert digest(regular_bytes(directory / "source.patch")) == report["sourcePatchSha256"]
        assert digest(regular_bytes(directory / "capture.json")) == report["captureSha256"]
    assert {row["number"] for row in report["cases"] if "additionalRequirement" in row} == {
        39, 46, 60, 68, 73, 78, 79, 85, 103
    }
    assert report["assigned"] == 109
    assert report["floorVerification"]["passedExactlyOnce"] == 415
    assert all(r["exitCode"] == 0 for r in report["runs"].values()), "An unfiltered lane failed"


def test_original_disposition_cannot_approve_refreshed_inventory(monkeypatch):
    successor = read_json(SUCCESSOR)
    successor["decisions"] = read_json(LEDGER)["decisions"]
    read = read_json
    monkeypatch.setitem(globals(), "read_json", lambda path: successor if path == SUCCESSOR else read(path))
    with pytest.raises(AssertionError):
        assignments()


def synthetic_lane(directory, lane, names):
    """Reuse the committed single-case xUnit shape without relying on ignored run archives."""
    evidence = read_json(SUCCESSOR)["row96"]
    root = ET.parse(ROOT / evidence["receipt"]["path"]).getroot()
    assembly = "Hexalith.Conversations." + lane
    dll = directory / (assembly + ".dll")
    dll.write_bytes(b"synthetic assembly")
    code = str(directory / "tests" / assembly / "bin/Debug/net11.0" / dll.name)
    groups = [root.find("{*}" + tag) for tag in ("Results", "TestDefinitions", "TestEntries")]
    templates = [group[0] for group in groups]
    for group in groups:
        group.clear()
    for i, name in enumerate(names, 1):
        result, definition, entry = map(deepcopy, templates)
        identity = str(UUID(int=i))
        for node in (result, entry):
            node.attrib.update(testId=identity, executionId=identity)
        result.set("testName", name)
        definition.attrib.update(id=identity, name=name, storage=code)
        definition.find("{*}Execution").set("id", identity)
        cls, method = name.rsplit(".", 1)
        definition.find("{*}TestMethod").attrib.update(className=cls, name=method, codeBase=code)
        for group, node in zip(groups, (result, definition, entry), strict=True):
            group.append(node)
    root.find("{*}ResultSummary/{*}Counters").attrib.update(passing_counters(len(names)))
    raw = ET.tostring(root)
    (directory / (lane + ".trx")).write_bytes(raw)
    times = root.find("{*}Times")
    run = dict(candidateSha256="a" * 64, assemblySha256=digest(dll.read_bytes()), codeBase=code,
               receiptSha256=digest(raw), runId=root.get("id"), started=times.get("start"),
               finished=times.get("finish"), exitCode=0)
    index = verify_lane(directory, lane, run, "a" * 64, "Debug")
    for name in names:
        exact_pass(index, run, name)
    return root, run


@pytest.mark.parametrize("fault", [
    "duplicate", "absent", "failed", "skipped", "stale", "wrong-definition", "wrong-method",
    "wrong-run", "wrong-execution", "substitution", "wrong-candidate", "wrong-assembly", "wrong-receipt",
    "duplicate-definition", "outside-run", "failed-process", "wrong-adapter", "missing-entry", "wrong-entry",
    "missing-counter", "alias", "paired", "storage", "empty-adapter", "empty-list", "run-info",
    "inner-result", "empty-inner-results", "misplaced-result", "nested-definition", "nested-entry",
    "nested-counters", "extra-child", "extra-key", "short-path", "linked-receipt", "linked-assembly",
])
def test_bad_receipts_cannot_supply_a_pass(tmp_path, fault):
    name = read_json(LEDGER)["inventory"]["cases"][95]["caseId"]
    root, run = synthetic_lane(tmp_path, PORTABLE, [name, "Other.Test"])
    if fault in {"wrong-assembly", "wrong-candidate", "wrong-receipt", "extra-key", "short-path",
                 "linked-assembly", "linked-receipt"}:
        if fault.startswith("linked-"):
            path = next(tmp_path.glob("*.dll" if fault == "linked-assembly" else "*.trx"))
            path.symlink_to(path.rename(tmp_path / "target"))
        elif fault == "short-path":
            run["codeBase"] = "/test.dll"
        elif fault == "extra-key":
            run["credit"] = True
        else:
            run[fault.split("-")[1] + "Sha256"] = "0" * 64
        with pytest.raises(AssertionError):
            verify_lane(tmp_path, PORTABLE, run, "a" * 64, "Debug")
        return
    results = root.find("{*}Results")
    result, = [r for r in results if r.get("testName") == name]
    definition, = [d for d in root.find("{*}TestDefinitions") if d.get("id") == result.get("testId")]
    if fault == "duplicate":
        results.append(result)
    elif fault == "missing-counter":
        del root.find("{*}ResultSummary/{*}Counters").attrib["notExecuted"]
    elif fault == "alias":
        other = next(d for d in root.find("{*}TestDefinitions") if d is not definition)
        other.find("{*}TestMethod").attrib.update(definition.find("{*}TestMethod").attrib)
    elif fault == "failed-process":
        run["exitCode"] = 1
    elif fault == "absent":
        results.remove(result)
    elif fault in ("failed", "skipped"):
        result.set("outcome", fault.title())
    elif fault == "stale":
        result.set("startTime", "2020-01-01T00:00:00Z")
    elif fault == "outside-run":
        result.set("startTime", (when(root.find("{*}Times").get("start")) - timedelta(microseconds=1)).isoformat())
    elif fault == "wrong-definition":
        definition.set("name", "Other")
    elif fault == "duplicate-definition":
        other = next(d for d in root.find("{*}TestDefinitions") if d is not definition)
        other.set("name", name)
    elif fault == "wrong-method":
        definition.find("{*}TestMethod").set("name", "Other")
    elif fault == "wrong-run":
        root.set("id", "Other")
    elif fault == "wrong-execution":
        definition.find("{*}Execution").set("id", "Other")
    elif fault == "wrong-adapter":
        definition.find("{*}TestMethod").set("adapterTypeName", "executor://another-run/xunit.v3/4.0.3")
    elif fault in ("missing-entry", "wrong-entry"):
        entries = root.find("{*}TestEntries")
        entry, = [e for e in entries if e.get("testId") == result.get("testId")]
        if fault == "missing-entry":
            entries.remove(entry)
        else:
            entry.set("executionId", "Other")
    elif fault == "empty-adapter":
        definition.find("{*}TestMethod").set("adapterTypeName", f"executor://{run['runId']}/xunit.v3/")
    elif fault == "inner-result":
        nested = ET.SubElement(result, root.tag.replace("TestRun", "InnerResults"))
        ET.SubElement(nested, result.tag, {**result.attrib, "outcome": "Failed"})
    elif fault == "empty-inner-results":
        ET.SubElement(result, root.tag.replace("TestRun", "InnerResults"))
    elif fault == "misplaced-result":
        ET.SubElement(result, result.tag, {**result.attrib, "outcome": "Failed"})
    elif fault == "nested-definition":
        result.append(deepcopy(definition))
    elif fault == "nested-entry":
        result.append(deepcopy(root.find("{*}TestEntries/{*}TestEntry")))
    elif fault == "nested-counters":
        counters = deepcopy(root.find("{*}ResultSummary/{*}Counters"))
        counters.set("failed", "1")
        result.append(counters)
    elif fault == "extra-child":
        definition.append(deepcopy(definition[0]))
    elif fault == "run-info":
        ET.SubElement(root.find("{*}ResultSummary"), root.tag.replace("TestRun", "RunInfos"))
    elif fault == "empty-list":
        result.set("testListId", "")
        root.find("{*}TestEntries")[0].set("testListId", "")
    elif fault in ("substitution", "paired", "storage"):
        if fault != "storage":
            definition.find("{*}TestMethod").set("codeBase", "other.dll")
        if fault != "substitution":
            definition.set("storage", "other.dll")
    with pytest.raises((AssertionError, ValueError)):
        exact_pass(index_receipt(root, run), run, name)


@pytest.mark.parametrize("lane", LANES)
@pytest.mark.parametrize("fault", ["absent", "shifted-dot"])
def test_missing_scenario_cannot_be_replaced_by_another_pass(tmp_path, lane, fault):
    name = "Examples.Portable.Test" if lane == PORTABLE else RECOVERY.get(lane, SUPPORT[lane])[-1]
    root, run = synthetic_lane(tmp_path, lane, [name])
    result, = [r for r in root.find("{*}Results") if r.get("testName") == name]
    definition, = [d for d in root.find("{*}TestDefinitions") if d.get("id") == result.get("testId")]
    method = definition.find("{*}TestMethod")
    if fault == "absent":
        result.set("testName", name + "Other")
        definition.set("name", name + "Other")
        method.set("name", method.get("name") + "Other")
    else:
        namespace, class_name, method_name = name.rsplit(".", 2)
        method.set("className", namespace)
        method.set("name", class_name + "." + method_name)
    index = index_receipt(root, run)
    with pytest.raises((AssertionError, ValueError)):
        exact_pass(index, run, name)


@pytest.mark.parametrize("name", [
    "_bmad-output/planning-artifacts/prd.md",
    "_bmad-output/planning-artifacts/architecture.md",
    "_bmad-output/implementation-artifacts/epic-3-retro-2026-06-24.md",
    "_bmad/scripts/generate_preservation_traceability_manifest_v3_rc2.py",
    "_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/prd.md",
    "_bmad/scripts/generate_ux_preservation_disposition.py",
    "_bmad/scripts/generate_story_record.py",
    "_bmad-output/planning-artifacts/v9/story-contracts/8.1.json",
    "_bmad-output/planning-artifacts/v9-authority-bundle-v1.json",
    "_bmad-output/implementation-artifacts/spec-8-1-generate-the-versioned-ux-disposition-contract.md",
    "_bmad-output/planning-artifacts/ux-requirement-map.md",
    "_bmad-output/planning-artifacts/ux-design-specification.md",
    "_bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md",
])
def test_archived_original_must_remain_absent(tmp_path, name):
    check_archived_paths(tmp_path)
    original = tmp_path / name
    original.parent.mkdir(parents=True)
    original.write_bytes(b"restored after capture")
    with pytest.raises(AssertionError):
        check_archived_paths(tmp_path)


@pytest.mark.parametrize("tree, project, name", [
    ("tests", "Hexalith.Conversations.Server.Tests", "Projections/Extra.received.cs"),
    ("src", "Hexalith.Conversations", "Nested/obj/Extra.cs"),
    ("tests", "Hexalith.Conversations.IntegrationTests", "TestResults/Local.resx"),
    ("src", "Hexalith.Conversations.Client", "Hexalith.Conversations.Client.csproj.user"),
])
def test_ignored_sdk_inputs_invalidate_candidate(tmp_path, tree, project, name):
    git("init", "--quiet", str(tmp_path))
    (tmp_path / ".gitignore").write_text("*.cs\n*.resx\n*.user\n", encoding="utf-8")
    directory = tmp_path / tree / project
    for output in ("bin/Debug/Generated.cs", "obj/Debug/Generated.resx"):
        path = directory / output
        path.parent.mkdir(parents=True)
        path.touch()
    check_ignored_sdk_inputs(tmp_path)

    ignored = directory / name
    ignored.parent.mkdir(parents=True, exist_ok=True)
    ignored.touch()
    with pytest.raises(AssertionError) as failure:
        check_ignored_sdk_inputs(tmp_path)
    assert ignored.relative_to(tmp_path).as_posix() in str(failure.value)


def test_service_defaults_directory_must_remain_absent(tmp_path):
    directory = tmp_path / "src/Hexalith.Conversations.ServiceDefaults"
    directory.mkdir(parents=True)
    with pytest.raises(AssertionError):
        check_archived_paths(tmp_path)


@pytest.mark.parametrize("mode, configuration", [("source", "Debug"), ("package", "Release")])
def test_mapping_binds_configuration_and_producer_payload(tmp_path, mode, configuration):
    path = tmp_path / "mapping.json"
    links = {"references/Hexalith.Builds": "a" * 40}
    entries = [dict(Identity="Hexalith.Conversations", Origin="source", Path=str(tmp_path)),
               dict(Identity="Hexalith.Builds", Origin=mode,
                    Path=str(tmp_path / "references/Hexalith.Builds") if mode == "source" else None)]
    payload = dict(Mode=mode, Root=str(tmp_path), ActiveModule="Hexalith.Conversations",
                   Entries=entries, HasGit=True, PlatformIdentity=None, IdentityFindings=[{"Message": "<a b>"}])

    def write(value):
        def encode(obj):
            return json.dumps(obj, separators=(",", ":")).replace("<", "\\u003C").replace(">", "\\u003E").encode()
        hashed = value.copy()
        if "ManagedAuthority" in value:
            hashed["ManagedAuthority"] = hashed.pop("ManagedAuthority")
            hashed["EffectiveCatalogCommit"] = hashed["ManagedAuthority"]["BuildsCommit"]
        expected = digest(encode(hashed))
        path.write_bytes(encode(dict(value, ContentHash=expected)))
        return expected

    expected = write(payload)
    verify_mapping(path, expected, configuration, tmp_path, links)
    with pytest.raises(AssertionError):
        verify_mapping(path, expected, "Debug" if configuration == "Release" else "Release", tmp_path, links)
    with pytest.raises(AssertionError):
        verify_mapping(path, "0" * 64, configuration, tmp_path, links)
    alias = tmp_path / "alias"
    alias.symlink_to(tmp_path, target_is_directory=True)
    with pytest.raises(AssertionError):
        verify_mapping(alias / path.name, expected, configuration, tmp_path, links)
    for change in (dict(Root="/other"), dict(ActiveModule="Other"), dict(Entries=[]),
                   dict(Entries=[entries[0], dict(entries[1], Path="/external")])):
        with pytest.raises(AssertionError):
            verify_mapping(path, write(payload | change), configuration, tmp_path, links)
    managed = payload.copy()
    findings = managed.pop("IdentityFindings")
    managed["ManagedAuthority"] = dict(BuildsCommit="a" * 40, BuildsRoot=str(tmp_path / "references/Hexalith.Builds"))
    managed["IdentityFindings"] = findings
    verify_mapping(path, write(managed), configuration, tmp_path, links)
    path.write_bytes(path.read_bytes().replace(b"a b", b"changed"))
    with pytest.raises(AssertionError):
        verify_mapping(path, json.loads(path.read_bytes())["ContentHash"], configuration, tmp_path, links)


def test_source_binding_retains_raw_and_normalized_spans():
    revision, cases = assignments()
    blobs = {}
    bindings = [source_binding(row, revision, blobs) for row in cases]
    assert any(item["normalizedSpanEqual"] for item in bindings)
    assert any(not item["normalizedSpanEqual"] for item in bindings)
    for bad in ("0-1", "5-4", "1-99999"):
        row = dict(cases[0], acceptedSource=cases[0]["acceptedSource"].rsplit(":", 1)[0] + ":" + bad)
        with pytest.raises(AssertionError):
            source_binding(row, revision, blobs)


@pytest.mark.parametrize("configuration, variable", [("Debug", "$source_result"), ("Release", "$package_result")])
def test_evidence_verifies_before_separate_mapped_collection(configuration, variable):
    capture_id = str(UUID(int=1))
    verify, collect = evidence_instructions(capture_id, configuration).split("\n\n")
    assert f"--reconcile {capture_id}" in verify and "--collect" not in verify
    assert "run-with-temp" not in verify and "mktemp -d" in verify
    commands = [line for line in collect.splitlines() if line.startswith("mapped ")]
    assert commands[:-1] == [
        f'mapped "{variable}" dotnet restore tests/Hexalith.Conversations.{lane} -m:1' for lane in LANES
    ]
    assert commands[-1] == f'mapped "{variable}" uv run --frozen python tests/review/test_conformance_coverage.py --collect'


@pytest.fixture
def patch_baseline(tmp_path):
    git("init", "--quiet", str(tmp_path))
    (tmp_path / ".gitattributes").write_bytes(b"tests/*.py text eol=lf\n")
    output = tmp_path / REPORT.relative_to(ROOT)
    output.parent.mkdir(parents=True)
    output.write_bytes(b"original")
    tests = tmp_path / "tests"
    tests.mkdir()
    for name in ("tracked.py", "removed.py", "renamed.py"):
        (tests / name).write_bytes(b"original\n")
    git("-C", str(tmp_path), "add", ".")
    base = git("-C", str(tmp_path), "write-tree").decode().strip()
    assert source_patch(base, tmp_path) == b""
    return base


def test_source_patch_replays_measured_inputs_and_excludes_report(tmp_path, patch_baseline):
    git("-C", str(tmp_path), "config", "color.diff", "always")
    git("-C", str(tmp_path), "config", "diff.context", "0")
    git("-C", str(tmp_path), "config", "apply.whitespace", "error")
    git("-C", str(tmp_path), "config", "core.autocrlf", "true")
    tests = tmp_path / "tests"
    (tests / "removed.py").unlink()
    (tests / "renamed.py").rename(tests / "moved.py")
    git("-C", str(tmp_path), "add", "-A", "tests")
    (tests / "tracked.py").write_bytes(b"unstaged edit   \n")
    (tests / "new input.bin").write_bytes(b"new\0input")
    output = tmp_path / REPORT.relative_to(ROOT)
    output.write_bytes(b"generated")
    expected = source_files(tmp_path)
    assert expected["tests/tracked.py"] == digest(b"unstaged edit   \n")
    assert expected["tests/new input.bin"] == digest(b"new\0input")
    assert expected["tests/moved.py"] == digest(b"original\n")
    assert {"tests/removed.py", "tests/renamed.py"}.isdisjoint(expected)
    patch = tmp_path / "source.patch"
    patch.write_bytes(source_patch(patch_baseline, tmp_path))
    assert output.name.encode() not in patch.read_bytes()
    verify_source_patch(patch_baseline, patch, canonical_digest(expected), tmp_path)


def test_source_files_handles_unstaged_deletion_and_rename(tmp_path, patch_baseline):
    tests = tmp_path / "tests"
    (tests / "removed.py").unlink()
    (tests / "renamed.py").rename(tests / "unstaged_moved.py")
    expected = source_files(tmp_path)
    assert "tests/removed.py" not in expected
    assert "tests/renamed.py" not in expected
    assert expected["tests/unstaged_moved.py"] == digest(b"original\n")
    patch = tmp_path / "source.patch"
    patch.write_bytes(source_patch(patch_baseline, tmp_path))
    verify_source_patch(patch_baseline, patch, canonical_digest(expected), tmp_path)


def test_verify_source_patch_rejects_relative_and_symlink_patch_paths(tmp_path, patch_baseline):
    patch = tmp_path / "source.patch"
    patch.write_bytes(b"")
    expected = canonical_digest(source_files(tmp_path))
    verify_source_patch(patch_baseline, patch, expected, tmp_path)
    link = tmp_path / "linked.patch"
    link.symlink_to(patch)
    with pytest.raises(AssertionError, match="Invalid patch path"):
        verify_source_patch(patch_baseline, link, expected, tmp_path)
    relative_patch = Path("source.patch")
    with pytest.raises(AssertionError, match="Invalid patch path"):
        verify_source_patch(patch_baseline, relative_patch, expected, tmp_path)


def test_source_patch_rejects_normalized_bytes(tmp_path, patch_baseline):
    git("-C", str(tmp_path), "config", "core.safecrlf", "warn")
    (tmp_path / "tests/tracked.py").write_bytes(b"original\r\n")
    patch = tmp_path / "source.patch"
    patch.write_bytes(source_patch(patch_baseline, tmp_path))
    assert patch.read_bytes() == b""
    with pytest.raises(AssertionError, match="Patch does not reproduce measured source bytes"):
        verify_source_patch(patch_baseline, patch, canonical_digest(source_files(tmp_path)), tmp_path)


def test_reconcile_requires_exact_submitted_bytes_without_writing(tmp_path, monkeypatch):
    report = tmp_path / "report.json"
    capture_id = str(UUID(int=1))
    directory = tmp_path / capture_id
    directory.mkdir()
    (directory / "source.patch").write_bytes(b"")

    def measured(selected):
        assert selected == directory
        return {"baselineRevision": "a" * 40, "sourcePatchSha256": digest(b""), "credit": 0}

    monkeypatch.setitem(globals(), "ROOT", tmp_path)
    monkeypatch.setitem(globals(), "RUNS", tmp_path)
    monkeypatch.setitem(globals(), "REPORT", report)
    monkeypatch.setitem(globals(), "capture", lambda: directory)
    monkeypatch.setitem(globals(), "reconcile", measured)
    args = ["--reconcile", capture_id]
    with pytest.raises(AssertionError, match="report.json"):
        main(args)
    main(["--collect"])
    original = report.read_bytes()
    assert (directory / "submitted.json").read_bytes() == original
    recipe = (directory / "replay.md").read_bytes()
    assert (directory / "SHA256SUMS").read_text().splitlines() == [
        f"{digest(original)}  submitted.json", f"{digest(b'')}  source.patch", f"{digest(recipe)}  replay.md",
    ]
    assert f"--reconcile {capture_id}".encode() in recipe
    assert b"run-with-temp" not in recipe
    assert b"mktemp -d" in recipe
    assert b'git -c core.autocrlf=false apply --index --whitespace=nowarn "$archive/source.patch"' in recipe
    main(args)
    for name in ("submitted.json", "replay.md", "SHA256SUMS"):
        path = directory / name
        saved = path.read_bytes()
        path.unlink()
        with pytest.raises(AssertionError, match=re.escape(name)):
            main(args)
        assert not path.exists()
        path.write_bytes(saved + b" ")
        with pytest.raises(AssertionError, match=re.escape(name)):
            main(args)
        assert path.read_bytes() == saved + b" "
        path.write_bytes(saved)
    assert report.read_bytes() == original
    changed = report.read_bytes() + b" "
    report.write_bytes(changed)
    with pytest.raises(AssertionError, match="Submitted evidence"):
        main(args)
    assert report.read_bytes() == changed
    assert (directory / "submitted.json").read_bytes() == original


@pytest.mark.parametrize("fault", ["extra", "source", "revision", "gitlink", "duplicate-run", "support", "configuration"])
def test_capture_metadata_faults(tmp_path, monkeypatch, fault):
    # Exercise checks that must reject the capture before any receipt can be credited.
    report = read_json(ACCEPTED_REPORT)
    record = {key: report[key] for key in ("baselineRevision", "source", "configuration", "mappingSha256", "runs")}
    directory = tmp_path / "capture"
    directory.mkdir()
    monkeypatch.setitem(globals(), "RUNS", tmp_path)
    monkeypatch.setitem(globals(), "assignments", lambda: (report["acceptedRevision"], []))
    record["baselineRevision"] = git("rev-parse", "HEAD").decode().strip()
    record["source"]["gitlinks"] = gitlinks("HEAD")
    source = deepcopy(record["source"])
    monkeypatch.setitem(globals(), "candidate", lambda: source)
    support = deepcopy({lane: record["runs"][lane] for lane in SUPPORT})
    if fault == "extra":
        record["credit"] = 104
    elif fault == "source":
        record["source"]["fileCount"] += 1
    elif fault == "revision":
        record["baselineRevision"] = "HEAD"
    elif fault == "gitlink":
        source["gitlinks"]["references/Hexalith.Builds"] = "0" * 40
        record["source"] = source
    elif fault == "duplicate-run":
        record["runs"][PORTABLE]["runId"] = support["Server.Tests"]["runId"]
    elif fault == "support":
        support.pop("Server.Tests")
    else:
        record["configuration"] = "Other"
    (directory / "capture.json").write_bytes(report_bytes(record))
    (directory / "support.json").write_bytes(report_bytes(support))
    with pytest.raises(AssertionError):
        reconcile(directory)


def test_signed_source_substitution_fails(monkeypatch):
    revision = read_json(LEDGER)["inventory"]["acceptedRevision"]
    assert len(signed_sources(revision)) == 19
    monkeypatch.setitem(globals(), "regular_blob", lambda *_: b"another source")
    with pytest.raises(AssertionError):
        signed_sources(revision)


def test_windows_receipt_root():
    run = read_json(ACCEPTED_REPORT)["runs"][PORTABLE]
    run["codeBase"] = "D:/checkout/tests/" + run["codeBase"].split("/tests/")[1]
    run["codeBase"] = run["codeBase"].replace("/", "\\")
    assert run_root(PORTABLE, run, "Debug") == PureWindowsPath("D:/checkout")


def report_bytes(measured):
    return (json.dumps(measured, ensure_ascii=False, indent=2) + "\n").encode("utf-8")


def replay_instructions(capture_id, baseline):
    assert re.fullmatch("[a-f0-9]{40}", baseline)
    return f"""# Verify the saved Story 9.8 submission

Keep the entire capture directory, including the original receipts and assemblies.
Compare submitted.json with the report under review. Run these commands from a
repository with the baseline in its history. All changes stay in a disposable clone.

```bash
bash <<'REPLAY'
set -euo pipefail
scratch=$(mktemp -d)
trap 'rm -rf -- "$scratch"' EXIT
export TMPDIR="$scratch" TMP="$scratch" TEMP="$scratch"
capture=.artifacts/conformance-review/{capture_id}
archive="$PWD/$capture"
(cd "$archive" && sha256sum --check SHA256SUMS)
git clone --quiet --no-local --no-checkout "$PWD" "$TMPDIR/replay"
cd "$TMPDIR/replay"
git -c core.autocrlf=false checkout --quiet --detach {baseline}
if test -s "$archive/source.patch"; then git -c core.autocrlf=false apply --index --whitespace=nowarn "$archive/source.patch"; fi
mkdir -p .artifacts/conformance-review
cp -R "$archive" "$capture"
cp "$archive/submitted.json" {REPORT.relative_to(ROOT).as_posix()}
uv run --frozen python tests/review/test_conformance_coverage.py --reconcile {capture_id}
uv run --frozen pytest -q tests/review
REPLAY
```
""".encode("utf-8")


def submission_files(directory, measured):
    """Derive the same archive contents for collection and read-only verification."""
    payload = report_bytes(measured)
    recipe = replay_instructions(UUID(directory.name), measured["baselineRevision"])
    checksums = (f"{digest(payload)}  submitted.json\n"
                 f"{measured['sourcePatchSha256']}  source.patch\n"
                 f"{digest(recipe)}  replay.md\n")
    return {"submitted.json": payload, "replay.md": recipe, "SHA256SUMS": checksums.encode("ascii")}


def verify_submission(directory, measured):
    files = submission_files(directory, measured)
    assert regular_bytes(REPORT) == files["submitted.json"], "Submitted evidence differs from the capture"
    for name, expected in files.items():
        assert regular_bytes(directory / name) == expected, f"Archived {name} differs from the capture"


def main(argv=None):
    if sys.flags.optimize:
        raise SystemExit("Review assertions must be active")
    parser = argparse.ArgumentParser(description=__doc__)
    action = parser.add_mutually_exclusive_group(required=True)
    action.add_argument("--collect", action="store_true", help="Run four review projects and replace the v3 report")
    action.add_argument("--reconcile", type=UUID, help="Re-open an existing local capture on this exact candidate")
    args = parser.parse_args(argv)
    assert REPORT.resolve() == REPORT and not REPORT.is_symlink()
    directory = capture() if args.collect else RUNS / str(args.reconcile)
    measured = reconcile(directory)
    if args.collect:
        files = submission_files(directory, measured)
        for name, data in files.items():
            (directory / name).write_bytes(data)
        with TemporaryDirectory(dir=REPORT.parent) as temp:
            path = Path(temp) / REPORT.name
            path.write_bytes(files["submitted.json"])
            path.replace(REPORT)
    else:
        verify_submission(directory, measured)


if __name__ == "__main__":
    main()
