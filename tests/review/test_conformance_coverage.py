"""Story 9.7 release review only. Use --collect in an isolated mapped checkout.

Restore the four projects with the runbook mapping first. Keep the resulting
.artifacts/conformance-review/<id> directory with the report. Verification
reopens each original TRX and test DLL. Only Quality / CI can grant credit.
"""

import argparse
import json
import re
import sys
import xml.etree.ElementTree as ET
from datetime import datetime
from pathlib import Path
from uuid import UUID

import pytest

from capture_conformance import (
    LANES, PORTABLE, REPORT, ROOT, RUNS, candidate, capture, check_archived_paths, git, gitlinks, verify_mapping,
)
from test_conformance_dispositions import (
    LEDGER, INVENTORY_SHA256, DECISION_SHA256, SUCCESSOR, REQUEST, REQUEST_SHA256, REFRESHED_SHA256,
    RENEWED_DECISION_SHA256, canonical_digest, check_corroboration, check_decisions, digest, read_json,
    passing_counters, relative, submitted_binding,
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
    cases = [row for row in inventory["cases"] if row["coverageStory"] == "9.7"]
    assert len(cases) == len({row["caseId"] for row in cases}) == 104
    return inventory["acceptedRevision"], cases


def source_binding(row, revision, blobs):
    """Expose both exact definitions to reviewers, including line spans and helper-file digests."""
    short, name, span = row["acceptedSource"].split(":")
    assert revision.startswith(short)
    if name not in blobs:
        assert git("ls-tree", revision, "--", name).startswith(b"100644 blob ")
        blobs[name] = git("show", f"{revision}:{name}").splitlines(keepends=True)
    first, last = map(int, span.split("-"))
    accepted = b"".join(blobs[name][first - 1:last])
    method = row["caseId"].rsplit(".", 1)[-1]
    assert f"public void {method}()".encode() in accepted and row["approvedTier"] == "portable"
    current = Path(name) if row["number"] in (74, 77) else Path("tests/review/portable") / Path(name).name
    data = (ROOT / current).read_bytes()
    lines = data.splitlines(keepends=True)
    start, = [i for i, line in enumerate(lines) if line.strip() == f"public void {method}()".encode()]
    end = next(i for i in range(start, len(lines)) if lines[i].rstrip() == b"    }")
    return {
        "acceptedSource": row["acceptedSource"], "acceptedSpanSha256": digest(accepted),
        "currentSource": f"{current.as_posix()}:{start+1}-{end+1}",
        "currentSpanSha256": digest(b"".join(lines[start:end+1])), "currentFileSha256": digest(data),
    }


def when(value):
    instant = datetime.fromisoformat(value)
    assert instant.utcoffset() is not None
    return instant


def index_receipt(root, run):
    assert root.tag == "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}TestRun"
    assert all(node.tag.startswith("{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}") for node in root.iter())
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
        for field in ("testId", "executionId"):
            assert str(UUID(result.attrib[field])) == result.attrib[field]
        assert begin <= when(result.attrib["startTime"]) <= when(result.attrib["endTime"]) <= end
        definition = by_id[result.attrib["testId"]]
        assert definition.attrib["name"] == result.attrib["testName"]
        execution, = definition.findall("{*}Execution")
        method, = definition.findall("{*}TestMethod")
        by_method.setdefault((method.attrib["className"], method.attrib["name"]), []).append(definition)
        assert execution.attrib["id"] == result.attrib["executionId"]
        assert definition.attrib["storage"] == method.attrib["codeBase"] == run["codeBase"]
        assert method.attrib["adapterTypeName"].startswith(f"executor://{run['runId']}/xunit.v3/")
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


def verify_lane(directory, lane, run, source_hash, configuration):
    assert run["candidateSha256"] == source_hash
    dll = "Hexalith.Conversations." + lane + ".dll"
    location = Path(run["codeBase"])
    assert location.is_absolute() and ".." not in location.parts
    assert location.parts[-6:] == ("tests", dll[:-4], "bin", configuration, "net11.0", dll)
    archive = directory / dll
    receipt = directory / (lane + ".trx")
    assert archive.is_file() and not archive.is_symlink() and digest(archive.read_bytes()) == run["assemblySha256"]
    assert receipt.is_file() and not receipt.is_symlink()
    raw = receipt.read_bytes()
    assert digest(raw) == run["receiptSha256"]
    return index_receipt(ET.fromstring(raw), run)


def reconcile(directory):
    revision, cases = assignments()
    assert directory.resolve() == directory and directory.parent == RUNS
    for name in ("capture.json", "support.json"):
        assert not (directory / name).is_symlink()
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
    assert all(str(UUID(run["runId"])) == run["runId"] for run in runs.values())
    assert len({Path(run["codeBase"]).parents[5] for run in runs.values()}) == 1
    assert list(runs) == list(LANES) and len({r["runId"] for r in runs.values()}) == len(LANES)
    assert read_json(directory / "support.json") == {lane: runs[lane] for lane in SUPPORT}
    assert record["configuration"] in ("Release", "Debug")
    assert re.fullmatch("[a-f0-9]{64}", record["mappingSha256"])
    verify_mapping(directory / "mapping.json", record["mappingSha256"], record["configuration"],
                   Path(runs[PORTABLE]["codeBase"]).parents[5])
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
    report = read_json(ROOT / "docs/release-evidence/success-metric-report-and-attestation-v1.json")
    moves = {
        "_bmad-output/planning-artifacts/prd.md": "_bmad-output/archive/conversations-product-contract-2026-05-31.md",
        "_bmad-output/planning-artifacts/architecture.md": "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md",
    }
    sources = []
    assert len(report["sourceArtifacts"]) == len({item["path"] for item in report["sourceArtifacts"]}) == 32
    for item in report["sourceArtifacts"]:
        path = item["path"]
        assert git("ls-tree", SIGNED_SOURCE, "--", path).startswith((b"100644 blob ", b"100755 blob "))
        assert digest(git("show", SIGNED_SOURCE + ":" + path)) == item["sha256"]
        if path.startswith("_bmad-output/implementation-artifacts/"):
            location = revision + ":" + path
            assert digest(git("show", location)) == item["sha256"]
        elif path in moves or path == "docs/domain-module-authoring-template.md":
            location = moves.get(path, path)
        else:
            continue
        observed = item["sha256"] if location.startswith(revision + ":") else digest((ROOT / location).read_bytes())
        sources.append({**item, "location": location, "observedSha256": observed,
                        "change": "byte-identical archive" if observed == item["sha256"] else "supersession",
                        "review": "pending Quality / CI"})
    return {
        "schemaVersion": "conformance-case-coverage-v1", "story": "9.7", "acceptedRevision": revision,
        "baseLedger": relative(LEDGER), "baseInventorySha256": INVENTORY_SHA256, "baseDecisionSha256": DECISION_SHA256,
        "ledger": relative(SUCCESSOR), "inventorySha256": REFRESHED_SHA256, "decisionSha256": RENEWED_DECISION_SHA256,
        "candidateSha256": source_hash,
        "signedSourceRevision": SIGNED_SOURCE,
        "captureId": directory.name, "captureSha256": digest((directory / "capture.json").read_bytes()),
        "supportSha256": digest((directory / "support.json").read_bytes()),
        "reconcilerSha256": digest(Path(__file__).read_bytes()), **record,
        "evidence": "Keep .artifacts/conformance-review/<captureId> with this report. "
                    "Reproduce in a fresh exact-gitlink checkout after mapped restore with "
                    "mapped <mapping.json> python3 tests/review/test_conformance_coverage.py --collect. "
                    "Verify with run-with-temp uv run --frozen pytest -q tests/review.",
        "status": "pending Quality / CI review", "credit": 0, "A-1": "open",
        "limits": "Review each mapping and change against FR-20 and SM-C1. Story 9.8 owns joint enforcement. No release authorization.",
        "row68": "One content-free accepted-route position barrier only. Partial replay restores Current detail and Rebuilding list. Story 16.4 still owes verified tenant-wide recovery with Current detail and list.",
        "relocationsAndSupersessions": sources,
        "unfilteredTotals": {lane: len(index[0]) for lane, index in indices.items()},
        "assigned": len(rows), "cases": rows,
    }


@pytest.fixture(scope="module")
def observed():
    assert REPORT.is_file() and not REPORT.is_symlink(), "Run the mapped release review with --collect"
    report = read_json(REPORT)
    directory = RUNS / str(UUID(report["captureId"]))
    assert directory.resolve() == directory and directory.is_dir(), f"Missing review evidence at {directory}"
    return report, directory


def test_reconcile_all_assigned_passes(observed):
    report, directory = observed
    assert reconcile(directory) == report
    assert {row["number"] for row in report["cases"] if "additionalRequirement" in row} == {39, 46, 68, 103}
    assert all(r["exitCode"] == 0 for r in report["runs"].values()), "An unfiltered lane failed"


def test_original_disposition_cannot_approve_refreshed_inventory(monkeypatch):
    successor = read_json(SUCCESSOR)
    successor["decisions"] = read_json(LEDGER)["decisions"]
    read = read_json
    monkeypatch.setitem(globals(), "read_json", lambda path: successor if path == SUCCESSOR else read(path))
    with pytest.raises(AssertionError):
        assignments()


@pytest.mark.parametrize("fault", [
    "duplicate", "absent", "failed", "skipped", "stale", "wrong-definition", "wrong-method",
    "wrong-run", "wrong-execution", "substitution", "wrong-candidate", "wrong-assembly", "wrong-receipt",
    "duplicate-definition", "outside-run", "failed-process", "wrong-adapter", "missing-entry", "wrong-entry",
    "missing-counter", "alias",
])
def test_bad_receipts_cannot_supply_a_pass(observed, fault):
    report, directory = observed
    run = dict(report["runs"][PORTABLE])
    if fault.startswith("wrong-") and fault.split("-")[1] in ("assembly", "candidate", "receipt"):
        run[fault.split("-")[1] + "Sha256"] = "0" * 64
        with pytest.raises(AssertionError):
            verify_lane(directory, PORTABLE, run, report["candidateSha256"], report["configuration"])
        return
    root = ET.parse(directory / (PORTABLE + ".trx")).getroot()
    name = next(row["caseId"] for row in report["cases"] if row["number"] == 96)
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
        result.set("startTime", run["started"])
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
    elif fault == "substitution":
        definition.find("{*}TestMethod").set("codeBase", "Hexalith.Conversations.TestSupport.Tests.dll")
    with pytest.raises((AssertionError, ValueError)):
        exact_pass(index_receipt(root, run), run, name)


@pytest.mark.parametrize("lane", LANES)
@pytest.mark.parametrize("fault", ["absent", "shifted-dot"])
def test_missing_scenario_cannot_be_replaced_by_another_pass(observed, lane, fault):
    report, directory = observed
    run = report["runs"][lane]
    root = ET.parse(directory / (lane + ".trx")).getroot()
    # Keep a complete, green TRX and change only the scenario identity.
    name = report["cases"][0]["caseId"] if lane == PORTABLE else RECOVERY.get(lane, SUPPORT[lane])[-1]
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
    "_bmad-output/implementation-artifacts/epic-3-retro-2026-06-24.md",
])
def test_archived_original_must_remain_absent(tmp_path, name):
    check_archived_paths(tmp_path)
    original = tmp_path / name
    original.parent.mkdir(parents=True)
    original.write_bytes(b"restored after capture")
    with pytest.raises(AssertionError):
        check_archived_paths(tmp_path)


@pytest.mark.parametrize("mode, configuration", [("source", "Debug"), ("package", "Release")])
def test_mapping_binds_configuration_and_producer_payload(tmp_path, mode, configuration):
    path = tmp_path / "mapping.json"
    payload = dict(Mode=mode, Root=str(tmp_path), ActiveModule="Hexalith.Conversations",
                   Entries=[], HasGit=True, PlatformIdentity=None, IdentityFindings=[{"Message": "a b"}])
    expected = digest(json.dumps(payload, separators=(",", ":")).encode())
    payload["ContentHash"] = expected
    path.write_text(json.dumps(payload, indent=2))
    verify_mapping(path, expected, configuration, tmp_path)
    with pytest.raises(AssertionError):
        verify_mapping(path, expected, "Debug" if configuration == "Release" else "Release", tmp_path)
    with pytest.raises(AssertionError):
        verify_mapping(path, "0" * 64, configuration, tmp_path)
    path.write_text(json.dumps(payload | {"IdentityFindings": []}))
    with pytest.raises(AssertionError):
        verify_mapping(path, expected, configuration, tmp_path)


def test_reconcile_requires_exact_submitted_bytes_without_writing(tmp_path, monkeypatch):
    report = tmp_path / "report.json"
    monkeypatch.setitem(globals(), "REPORT", report)
    monkeypatch.setitem(globals(), "capture", lambda: tmp_path)
    monkeypatch.setitem(globals(), "reconcile", lambda _: {"credit": 0})
    args = ["--reconcile", str(UUID(int=1))]
    with pytest.raises(FileNotFoundError):
        main(args)
    main(["--collect"])
    main(args)
    changed = report.read_bytes() + b" "
    report.write_bytes(changed)
    with pytest.raises(AssertionError, match="Submitted evidence"):
        main(args)
    assert report.read_bytes() == changed


def main(argv=None):
    if sys.flags.optimize:
        raise SystemExit("Review assertions must be active")
    parser = argparse.ArgumentParser(description=__doc__)
    action = parser.add_mutually_exclusive_group(required=True)
    action.add_argument("--collect", action="store_true", help="Build and execute the four unfiltered review lanes")
    action.add_argument("--reconcile", type=UUID, help="Re-open an existing local capture on this exact candidate")
    args = parser.parse_args(argv)
    measured = reconcile(capture() if args.collect else RUNS / str(args.reconcile))
    assert REPORT.resolve() == REPORT and not REPORT.is_symlink()
    payload = (json.dumps(measured, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    if args.collect:
        REPORT.write_bytes(payload)
    else:
        assert REPORT.read_bytes() == payload, "Submitted evidence differs from the capture"


if __name__ == "__main__":
    main()
