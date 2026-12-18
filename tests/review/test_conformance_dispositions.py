"""Manual Story 9.6 review checks. No execution credit or owner approval is inferred."""

import csv
import hashlib
import json
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from pathlib import Path

import pytest

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "docs/release-evidence"
TRACE = ROOT / "_bmad-output/test-artifacts/trace"
LEDGER = EVIDENCE / "conformance-case-dispositions-v1.json"
METHOD = "Hexalith.Conversations.TestSupport.Tests.EvidenceManifestTests.SignablePayloadShouldBeRecomputed"
REVISION = "ac6ed4c6e34e3560a4f9a5db1c8ec2c783f7599d"
# Pin the proposed inventory separately from the append-only decision log.
INVENTORY_SHA256 = "dbf299b13f2ed6d893f866e6752c4add72ffdbbae5ca73d19125e84a12963e20"
APPROVAL_SHA256 = "8f526fad68e0656a2ada67c361dce71322c16119e67a7dc0943d993bfd139558"
DECISION_SHA256 = "2ecdcf62730f462878a93b93d40d8d1b205733f628fe443754be21c0825c1875"


def digest(data):
    return hashlib.sha256(data).hexdigest()


def canonical_digest(value):
    return digest(json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(",", ":")).encode())


def unique_keys(items):
    result = dict(items)
    assert len(items) == len(result), "duplicate JSON key"
    return result


def read_json(path):
    return json.loads(path.read_bytes(), object_pairs_hook=unique_keys)


def bound_file(binding):
    relative = Path(binding["path"])
    assert not relative.is_absolute() and ".." not in relative.parts
    path = (ROOT / relative).resolve(strict=True)
    assert path.is_relative_to(ROOT) and path.is_file()
    assert digest(path.read_bytes()) == binding["sha256"], path
    return path


def audited_cases():
    trace = (TRACE / "traceability-matrix-epic-conversations--e9.md").read_text(encoding="utf-8")
    decision = trace.split("## Review decision\n")[1].split("\n## ")[0]
    path = TRACE / "missing-cases-epic-conversations--e9.csv"
    assert f"({path.name}) has SHA-256 `{digest(path.read_bytes())}`" in decision
    with path.open(encoding="utf-8", newline="") as stream:
        rows = list(csv.DictReader(stream))
    assert len(rows) == len({row["case_id"] for row in rows}) == 109
    assert len({row["accepted_ledger"] for row in rows}) == 109
    return rows


def accepted_cases():
    story = read_json(EVIDENCE / "story-9.2-final-record-v2.json")
    execution = story["conformanceExecution"]
    disposition = read_json(bound_file(execution["beforeDisposition"]))
    migration = read_json(bound_file(execution["approval"]))
    changes = dict(migration["binding"]["changedAssertionRows"])
    assert migration["binding"]["migrationProposalSha256"] == execution["proposalSha256"]
    frozen = {}
    for assertion in disposition["assertions"]:
        identity = assertion["preSplitResultIdentity"]
        if identity["lane"] != "executed":
            continue
        for result in identity["results"]:
            name = result["testName"]
            # Even pre-split failures belong to the floor. PASS comes from Story 9.2.
            assert name not in frozen
            frozen[name] = assertion
    assert Counter(row["tier"] for row in frozen.values()) == {"portable": 325, "module-internal": 90}

    controls = {
        "portable": {
            "Hexalith.Conversations.Conformance.Portable.Tests.PortableCompileSurfaceValidationTest."
            "ResolvedSurfaceShouldContainNoNonPackableModuleReference",
        },
        "module-internal": {
            "Hexalith.Conversations.Conformance.Tests.ConformanceOracleTieringValidationTest.BothTiersShouldBeDeclaredEverywhere",
            "Hexalith.Conversations.Conformance.Tests.ConformanceOracleTieringValidationTest.PostSplitAssertionInventoryShouldEqualApprovedDisposition",
        },
    }
    subjects = {}
    for scenario_id, tier in [("AC-9.2-06", "portable"), ("AC-9.2-07", "module-internal")]:
        scenario, = [s for s in story["scenarios"] if s["scenarioId"] == scenario_id]
        assert scenario["result"] == "PASS"
        for entry in scenario["assertionLedger"]:
            name = entry["subject"]
            assert entry["state"] == "PASS" and name not in subjects
            assert entry["id"].startswith(scenario_id + "#")
            subjects[name] = entry["id"]
            if name in frozen:
                assert frozen[name]["tier"] == tier
            else:
                controls[tier].remove(name)
    assert not any(controls.values())
    assert len(subjects) == len(set(subjects.values())) == 418
    assert frozen.keys() <= subjects.keys()
    return execution["sourceRevisionId"], subjects, frozen, changes


def preservation():
    approval = read_json(EVIDENCE / "preservation-traceability-manifest-v3-owner-approval.json")
    assert approval["decision"] == "approved" and approval["status"] == "effective"
    manifest = read_json(bound_file(approval["manifestBinding"]))
    assert manifest["manifestVersion"] == "3.0.0-rc.1"
    assert manifest["immutabilityPolicy"]["mode"] == "strict-add-only"
    denominator = manifest["testDenominator"]
    original = set(denominator["originalV1Floor"]["testIds"])
    approved = set(denominator["laterApprovedAdditions"]["testIds"])
    pending = set(denominator["currentCandidate"]["pendingAdditionIds"])
    assert (len(original), len(approved), len(pending)) == (214, 170, 89)
    assert original | approved == set(denominator["laterApprovedAdditions"]["cumulativeTestIds"])
    assert original | approved | pending == set(denominator["currentCandidate"]["testIds"])
    assert len(original | approved | pending) == 473
    closures = defaultdict(list)
    for obligation in manifest["obligations"]:
        for name in obligation["closure"].get("testIds", []):
            if obligation["preservationState"] == "required":
                closures[name].append(obligation["id"])
    return original, approved, pending, closures


@pytest.fixture(scope="module")
def expected():
    return audited_cases(), accepted_cases(), preservation()


def check_cases(inventory, expected):
    audit, (revision, subjects, frozen, changes), (original, approved, pending, closures) = expected
    assert inventory["acceptedRevision"] == revision
    cases = inventory["cases"]
    assert len(cases) == len(audit)
    assert len({c["caseId"] for c in cases}) == len(audit)
    counts = Counter()
    for number, (case, row) in enumerate(zip(cases, audit, strict=True), 1):
        name = row["case_id"]
        group = row["group"]
        assert revision == row["accepted_revision"]
        assert inventory["auditRevision"] == row["reviewed_revision"]
        assert case["number"] == number == int(row["number"])
        assert case["caseId"] == name == case["successorId"]
        assert case["group"] == group
        assert case["acceptedLedger"] == subjects[name] == row["accepted_ledger"]
        assert case["acceptedOutcome"] == "PASS"
        assert case["acceptedRecord"] == row["accepted_record"]
        assert case["acceptedSource"] == row["accepted_source"]
        assert frozen[name]["sourcePath"] == row["source"]
        assert case["originalTier"] == row["accepted_tier"] == "portable"
        assert case["approvedTier"] == frozen[name]["tier"] == "portable"
        assert case["tierApproval"] == frozen[name]["approval"]["approvalId"] == row["original_tier_approval"]
        assert case["preSplitStrengthSha256"] == frozen[name]["strengthSha256"]
        assert case.get("migrationRowSha256") == changes.get(name)
        assert case["obligation"] == row["proved"]
        assert case["auditProposal"] == row["disposition"]
        assert case["rationaleRef"] == "groupReviews/" + group
        assert inventory["groupReviews"][group]["rationale"]
        assert case["owner"] == "Quality / CI" and case["approval"] == "pending"
        assert case["portableEvidence"] == "fresh full-strength PASS required"
        assert case["coverageStory"] == ("9.8" if group in {"G1", "G2"} else "9.7")
        assert name not in original
        if name in approved:
            membership = "laterApprovedAdditions"
        elif name in pending:
            membership = "pendingAdditionIds"
        else:
            assert group == "H13" and 104 <= number <= 109
            membership = "outside-rc.1"
        assert case["rc1Membership"] == membership
        assert case["requiredClosureIds"] == closures[name]
        assert len(closures[name]) == (0 if group == "H13" else 1)
        counts[group[0], membership] += 1
        if group.startswith("H"):
            assert case["proposal"] == "reject retirement and retain"
        elif group.startswith("G"):
            assert case["proposal"] == "retain and require fresh evidence"
        else:
            assert number == 96 and group == "E1"
            assert inventory["row96"]["acceptedSourceSha256"] == frozen[name]["sourceSha256"]
            assert case["proposal"] == "retain and treat TestSupport as corroboration only"
            assert case["mappingApproval"] == "pending" and case["corroborationRef"] == "row96"
    assert counts == {
        ("H", "laterApprovedAdditions"): 71, ("H", "pendingAdditionIds"): 18, ("H", "outside-rc.1"): 6,
        ("G", "laterApprovedAdditions"): 7, ("G", "pendingAdditionIds"): 6, ("E", "laterApprovedAdditions"): 1,
    }


def check_review(ledger, expected):
    assert set(ledger) == {"schemaVersion", "digestRule", "inventorySha256", "inventory", "decisions"}
    assert ledger["schemaVersion"] == "conformance-case-dispositions-v1"
    inventory = ledger["inventory"]
    check_cases(inventory, expected)
    assert inventory["A-1"] == "open" and inventory["status"] == "pending Quality / CI review"
    assert inventory["handoff"]["recipients"] == ["9.7", "9.8"]
    assert inventory["handoff"]["inventory"] == "all 109 cases"
    assert canonical_digest(inventory) == ledger["inventorySha256"] == INVENTORY_SHA256
    check_decisions(ledger["decisions"], inventory)


def check_decisions(decisions, inventory):
    # Pending fields describe the immutable submission. Only an independently
    # reviewed append can resolve them, and only for the exact enumerated IDs.
    assert len(decisions) == 1
    decision = decisions[0]
    evidence = decision["evidence"]
    assert evidence["sha256"] == APPROVAL_SHA256
    approval = read_json(bound_file(evidence))
    assert decision["approvalId"] == approval["approvalId"] == "story-9.6-quality-ci-2026-12-18"
    assert decision["approvedOn"] == approval["approvedOn"] == "2026-12-18"
    assert decision["owner"] == approval["approver"] == "conversation user"
    assert decision["role"] == approval["role"] == "Quality / CI owner"
    assert approval["statement"] == "I approve as Quality / CI owner"
    assert decision["inventorySha256"] == approval["inventorySha256"] == INVENTORY_SHA256
    assert decision["caseIds"] == [case["caseId"] for case in inventory["cases"]]
    assert decision["decision"] == "retain" and decision["retirementsRejected"] == 95
    assert decision["gapsRequiringEvidence"] == 13 and decision["row96"] == "corroboration only"
    assert decision["portableEvidence"] == "fresh full-strength PASS required"
    assert decision["A-1"] == "open" and decision["handoff"] == ["9.7", "9.8"]
    assert canonical_digest(decision) == DECISION_SHA256


@pytest.mark.parametrize("fault", [
    "no-approval", "missing-id", "duplicate-id", "stale-inventory", "wrong-owner",
    "altered-evidence", "retirement", "portable-credit", "premature-closure",
])
def test_decision_faults(fault):
    ledger = read_json(LEDGER)
    decisions = ledger["decisions"]
    decision = decisions[0]
    if fault == "no-approval":
        decisions.clear()
    elif fault == "missing-id":
        decision["caseIds"].pop()
    elif fault == "duplicate-id":
        decision["caseIds"][0] = decision["caseIds"][1]
    elif fault == "stale-inventory":
        decision["inventorySha256"] = "0" * 64
    elif fault == "wrong-owner":
        decision["role"] = "plan reviewer"
    elif fault == "altered-evidence":
        decision["evidence"]["sha256"] = "0" * 64
    elif fault == "retirement":
        decision["decision"] = "retire"
    elif fault == "portable-credit":
        decision["row96"] = "substitute"
    elif fault == "premature-closure":
        decision["A-1"] = "closed"
    with pytest.raises(AssertionError):
        check_decisions(decisions, ledger["inventory"])


def test_inventory_and_sources(expected):
    ledger = read_json(LEDGER)
    check_review(ledger, expected)
    inventory = ledger["inventory"]
    for binding in inventory["sources"].values():
        bound_file(binding)
    sources = inventory["sources"]
    for review in inventory["groupReviews"].values():
        assert review["artifacts"] and set(review["artifacts"]) <= sources.keys()
    signed = sources["consume-promote-keep-inventory-v1"]
    log = read_json(bound_file(signed))["changeLog"]
    assert [(item["type"], item["resolution"]) for item in log] == [("challenge", "upheld")] * 3
    supplement = read_json(bound_file(sources["consume-promote-keep-story-6-2-disposition-v1"]))
    assert supplement["baseInventory"] == signed
    attestation = read_json(bound_file(sources["success-metric-report-and-attestation-v1"]))
    artifacts = attestation["sourceArtifacts"]
    assert len(artifacts) == 32
    payload = "".join(f"{r['path']}\t{r['sha256']}\t{r['role']}\n" for r in artifacts)
    assert digest(payload.encode("utf-8")) == attestation["attestation"]["signablePayloadHash"]
    check_corroboration(inventory["row96"])


def check_corroboration(evidence):
    assert evidence["revision"] == REVISION
    assert evidence["method"] == METHOD
    assert evidence["assembly"] == "Hexalith.Conversations.TestSupport.Tests.dll"
    assert evidence["outcome"] == "PASS" and evidence["portableCredit"] is False
    bound_file(evidence["source"])
    bound_file(evidence["helper"])
    root = ET.parse(bound_file(evidence["receipt"])).getroot()
    check_result(root, evidence)


def check_result(root, evidence):
    summary, = root.findall("{*}ResultSummary")
    assert summary.get("outcome") == "Completed"
    counters, = summary.findall("{*}Counters")
    for key in ("total", "executed", "passed"):
        assert counters.get(key) == "1"
    assert all(value == "0" for key, value in counters.attrib.items() if key not in {"total", "executed", "passed"})
    result, = root.findall("{*}Results/{*}UnitTestResult")
    assert result.get("testName") == METHOD and result.get("outcome") == "Passed"
    assert result.get("startTime") == evidence["executedAtUtc"]
    definition, = root.findall("{*}TestDefinitions/{*}UnitTest")
    assert definition.get("id") == result.get("testId")
    execution, = definition.findall("{*}Execution")
    assert execution.get("id") == result.get("executionId")
    method, = definition.findall("{*}TestMethod")
    assert method.get("className") + "." + method.get("name") == METHOD
    assert Path(method.get("codeBase")).name == evidence["assembly"]


@pytest.mark.parametrize("key, value", [
    ("outcome", "Failed"), ("testName", "Other.PassingCase"), ("executionId", "unrelated"),
])
def test_row96_requires_the_exact_passing_result(key, value):
    evidence = read_json(LEDGER)["inventory"]["row96"]
    root = ET.parse(bound_file(evidence["receipt"])).getroot()
    root.find("{*}Results/{*}UnitTestResult").set(key, value)
    with pytest.raises(AssertionError):
        check_result(root, evidence)


@pytest.mark.parametrize("fault", [
    "duplicate", "missing", "foreign", "wrong-ledger", "altered-tier", "retirement",
    "pending-closure", "pending-membership", "substitution", "wrong-story", "unapproved-decision",
    "false-approval", "false-mapping",
])
def test_review_faults(expected, fault):
    ledger = read_json(LEDGER)
    cases = ledger["inventory"]["cases"]
    if fault == "duplicate":
        cases[1] = cases[0]
    elif fault == "missing":
        cases.pop()
    elif fault == "foreign":
        cases[0]["caseId"] = cases[0]["successorId"] = "Unrelated.Test"
    elif fault == "wrong-ledger":
        cases[0]["acceptedLedger"] = cases[1]["acceptedLedger"]
    elif fault == "altered-tier":
        cases[0]["approvedTier"] = "module-internal"
    elif fault == "retirement":
        cases[103]["proposal"] = "retire"
    elif fault == "pending-closure":
        cases[45]["requiredClosureIds"] = []
    elif fault == "pending-membership":
        cases[59]["rc1Membership"] = "outside-rc.1"
    elif fault == "substitution":
        cases[95]["successorId"] = METHOD
    elif fault == "wrong-story":
        cases[84]["coverageStory"] = "9.7"
    elif fault == "unapproved-decision":
        ledger["decisions"].append({"caseIds": [cases[0]["caseId"]], "decision": "retire"})
    elif fault == "false-approval":
        cases[103]["approval"] = "approved"
    elif fault == "false-mapping":
        cases[95]["mappingApproval"] = "approved"
    # Exercise the semantic checks before the independent byte pin.
    with pytest.raises(AssertionError):
        if fault == "unapproved-decision":
            check_review(ledger, expected)
        else:
            check_cases(ledger["inventory"], expected)
