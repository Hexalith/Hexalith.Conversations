"""Manual Story 9.6 review checks. No execution credit or owner approval is inferred."""

import csv
import hashlib
import json
import os
import re
import sys
import subprocess
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path, PureWindowsPath

import pytest

if sys.flags.optimize:
    raise RuntimeError("Review assertions must be active")

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "docs/release-evidence"
TRACE = ROOT / "_bmad-output/test-artifacts/trace"
LEDGER = EVIDENCE / "conformance-case-dispositions-v1.json"
SUCCESSOR = EVIDENCE / "conformance-case-dispositions-v2.json"
REQUEST = EVIDENCE / "conformance-case-dispositions-v2-review-request.json"
METHOD = "Hexalith.Conversations.TestSupport.Tests.EvidenceManifestTests.SignablePayloadShouldBeRecomputed"
REVISION = "47607579840c580ee8bd5b09b1b5370748a45af7"
DIGEST_RULE = "SHA-256 of inventory as UTF-8 JSON with sorted keys, compact separators and literal Unicode"
INVENTORY_SHA256 = "dbf299b13f2ed6d893f866e6752c4add72ffdbbae5ca73d19125e84a12963e20"
APPROVAL_SHA256 = "8f526fad68e0656a2ada67c361dce71322c16119e67a7dc0943d993bfd139558"
DECISION_SHA256 = "2ecdcf62730f462878a93b93d40d8d1b205733f628fe443754be21c0825c1875"
REFRESHED_SHA256 = "aa5c16e4c7e6de5cb0f4547971660303a498e60a67c897beef484a811aaed192"
RENEWAL_SHA256 = "91ae7872a4fb45ed22535feb964300ee9d5e8dbe2b49d732e74f42f9aa87d346"
RENEWED_DECISION_SHA256 = "155483bdd684da223fc4b8f593e6e5d54d24ae6531c5415d29f4e415a62cd22c"
REQUEST_SHA256 = "f57a42288fd0b9b5a66740901cf2155cbc2ac25f5af286ea0eca6114f11cd159"
AUTHORITY_REFERENCE = f"{REQUEST.relative_to(ROOT).as_posix()}#sha256={REQUEST_SHA256}"
CSV_HEADERS = (
    "number case_id accepted_ledger accepted_tier proved group disposition quality_ci_action "
    "retirement_approval_found evidence_and_action current_references audit accepted_record accepted_source "
    "before_removal change_in_ebf0f5f0 method source source_exists accepted_revision reviewed_revision "
    "original_tier_approval approval_scope"
).split()
SOURCE_FILES = {
    "audit": TRACE / "traceability-matrix-epic-conversations--e9.md",
    "caseIndex": TRACE / "missing-cases-epic-conversations--e9.csv",
    "story92": EVIDENCE / "story-9.2-final-record-v2.json",
    "ownerApproval": EVIDENCE / "preservation-traceability-manifest-v3-owner-approval.json",
    "rc1": EVIDENCE / "preservation-traceability-manifest-v3.json",
    "beforeDisposition": EVIDENCE / "conformance-oracle-tiering-disposition-v2.json",
    "tierApproval": EVIDENCE / "conformance-oracle-tiering-approvals-v2.json",
    "migrationApproval": EVIDENCE / "conformance-oracle-tiering-migration-approval-v7.json",
    "procedureGuide": EVIDENCE / "classification-change-procedure-v1.md",
}


def digest(data):
    return hashlib.sha256(data).hexdigest()


def canonical_digest(value):
    return digest(json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(",", ":")).encode())


def unique_keys(items):
    result = dict(items)
    assert len(items) == len(result), "duplicate key"
    return result


def regular_bytes(path):
    assert path.is_file() and path.resolve() == path, path
    return path.read_bytes()


def read_json(path):
    return json.loads(regular_bytes(path), object_pairs_hook=unique_keys)


def fields(obj, names):
    assert isinstance(obj, dict) and obj.keys() == set(names.split()), names


def nonempty(*values):
    assert all(isinstance(v, str) and v.strip() for v in values)


def relative(path):
    return path.relative_to(ROOT).as_posix()


def bound_file(binding, expected_path=None):
    fields(binding, "path sha256")
    name = binding["path"]
    nonempty(name)
    assert "\0" not in name and ":" not in name and not PureWindowsPath(name).drive and "\\" not in name
    assert not {"", ".", ".."}.intersection(name.split("/"))
    if expected_path:
        assert name == relative(expected_path)
    path = ROOT
    for part in name.split("/"):
        path /= part
        assert not path.is_symlink(), path
    assert path.resolve(strict=True).is_relative_to(ROOT) and path.is_file()
    assert digest(path.read_bytes()) == binding["sha256"], path
    return path


def audited_cases():
    trace = SOURCE_FILES["audit"].read_text(encoding="utf-8")
    # The audit embeds examples. A heading or digest inside a fence cannot bind the CSV.
    lines = []
    fence = None
    for line in trace.splitlines():
        if fence:
            if re.fullmatch(r" {0,3}" + fence[0] + "{" + str(len(fence)) + r",}\s*", line):
                fence = None
        elif match := re.match(r" {0,3}(`{3,}|~{3,})", line):
            fence = match[1]
        else:
            lines.append(line)
    headings = re.split(r"^(#{1,2} .+)$", "\n".join(lines), flags=re.MULTILINE)
    sections = [text for title, text in zip(headings[1::2], headings[2::2], strict=True)
                if title.strip() == "## Review decision"]
    assert len(sections) == 1, "expected exactly one Review decision section"
    path = SOURCE_FILES["caseIndex"]
    assert f"({path.name}) has SHA-256 `{digest(path.read_bytes())}`" in sections[0]
    with path.open(encoding="utf-8", newline="") as stream:
        reader = csv.DictReader(stream, strict=True)
        assert reader.fieldnames == CSV_HEADERS, "case index headers"
        rows = list(reader)
    assert all(None not in row and None not in row.values() for row in rows), "case index width"
    assert len(rows) == len({row["case_id"] for row in rows}) == 109
    assert len({row["accepted_ledger"] for row in rows}) == 109
    return rows


def accepted_cases():
    story = read_json(SOURCE_FILES["story92"])
    assert story["storyId"] == "9.2"
    execution = story["conformanceExecution"]
    assert execution["execution"]["completePassingExecution"] is True
    disposition = read_json(bound_file(execution["beforeDisposition"], SOURCE_FILES["beforeDisposition"]))
    migration = read_json(bound_file(execution["approval"], SOURCE_FILES["migrationApproval"]))
    assert migration["status"] == "approved" and migration["role"] == "Quality owner"
    assert migration["binding"]["role"] == migration["role"]
    changes = unique_keys(migration["binding"]["changedAssertionRows"])
    assert len(changes) == execution["changedAssertionRows"]
    assert all(re.fullmatch("[0-9a-f]{64}", value or "") for value in changes.values())
    assert migration["binding"]["migrationProposalSha256"] == execution["proposalSha256"]

    tier = read_json(SOURCE_FILES["tierApproval"])
    decision = tier["decision"]
    assert tier["storyId"] == "9.1" and tier["status"] == decision["state"] == "approved"
    assert decision["role"] == "Quality owner"
    assert decision["approvedMembershipSha256"] == tier["proposal"]["membershipSha256"]
    approved = unique_keys([(row["id"], row) for row in tier["proposal"]["assertions"]])
    assert isinstance(disposition["assertions"], list)
    assert len(approved) == len(disposition["assertions"]) == 452
    frozen = {}
    for assertion in disposition["assertions"]:
        nonempty(assertion["id"])
        row = approved.pop(assertion["id"])
        assert row["tier"] == assertion["tier"] and row["strengthSha256"] == assertion["strengthSha256"]
        assert assertion["approval"] == {
            "approvalId": decision["approvalId"], "membershipSha256": decision["approvedMembershipSha256"],
            "rowSha256": row["rowSha256"],
        }
        identity = assertion["preSplitResultIdentity"]
        assert type(identity["executed"]) is int and isinstance(identity["results"], list)
        if identity["lane"] in {"excluded-historical-class", "excluded-historical-method"}:
            assert identity["results"] == [] and identity["executed"] == 0
            continue
        assert identity["lane"] == "executed"
        assert len(identity["results"]) == identity["executed"] > 0
        for result in identity["results"]:
            name = result["testName"]
            nonempty(name)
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


def distinct(values):
    assert isinstance(values, list) and len(values) == len(set(values))
    return set(values)


def preservation():
    approval = read_json(SOURCE_FILES["ownerApproval"])
    assert approval["decision"] == "approved" and approval["status"] == "effective"
    manifest = read_json(bound_file({key: approval["manifestBinding"][key] for key in ("path", "sha256")}, SOURCE_FILES["rc1"]))
    assert manifest["manifestVersion"] == "3.0.0-rc.1"
    assert manifest["immutabilityPolicy"]["mode"] == "strict-add-only"
    denominator = manifest["testDenominator"]
    original = distinct(denominator["originalV1Floor"]["testIds"])
    approved = distinct(denominator["laterApprovedAdditions"]["testIds"])
    pending = distinct(denominator["currentCandidate"]["pendingAdditionIds"])
    assert (len(original), len(approved), len(pending)) == (214, 170, 89)
    assert original | approved == distinct(denominator["laterApprovedAdditions"]["cumulativeTestIds"])
    assert original | approved | pending == distinct(denominator["currentCandidate"]["testIds"])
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


EXTRA_REQUIREMENTS = {
    39: "unique ownership across areas", 46: "CL-service-defaults-greenfield-consumption-1",
    60: "every accepted diagnostic code", 68: "zero cross-tenant writes",
    73: "14 named baseline suites", 78: "owned plumbing-only rationale",
    79: "original Story 5.1 counts", 85: "14 Server imports against 13 recorded",
    103: "four-entry limit",
}
CASE_KEYS = """
    number caseId group auditProposal acceptedLedger acceptedRecord acceptedSource originalTier approvedTier
    tierApproval preSplitStrengthSha256 acceptedOutcome rc1Membership requiredClosureIds obligation scope
    proposal successorId rationaleRef owner approval portableEvidence coverageStory
"""


def check_metadata(inventory, artifact):
    fields(inventory, "status preparedOn acceptedRevision executionFloor auditRevision A-1 reviewRequest "
           "authority handoff sources groupReviews row96 cases")
    assert inventory["A-1"] == "open" and inventory["status"] == "pending Quality / CI review"
    assert inventory["preparedOn"] == "2026-12-18"
    assert "109 exact IDs" in inventory["reviewRequest"] and "only as corroboration" in inventory["reviewRequest"]
    floor = inventory["executionFloor"]
    fields(floor, "portable module-internal excludedControls rule")
    assert (floor["portable"], floor["module-internal"], floor["excludedControls"]) == (325, 90, 3)
    assert "AC-9.2-06 and AC-9.2-07" in floor["rule"] and "full strength" in floor["rule"]
    authority = inventory["authority"]
    fields(authority, "requirements tiering rule scopeChange decisionProtocol")
    assert authority["requirements"] == (
        "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md#L348-L378"
    )
    assert authority["tiering"] == (
        "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md#L122-L148"
    )
    assert "FR-20 and SM-C1 protect approved and pending additions" in authority["rule"]
    assert "refer any scope change to the requirement owner" in authority["scopeChange"]
    assert "Pending decisions block completion and A-1" in authority["decisionProtocol"]
    handoff = inventory["handoff"]
    fields(handoff, "recipients inventory artifact 9.7 9.8")
    assert handoff["recipients"] == ["9.7", "9.8"] and handoff["artifact"] == relative(artifact)
    assert handoff["inventory"] == "all 109 cases"
    assert "104 exact portable cases outside G1 and G2" in handoff["9.7"]
    assert "five G1 and G2 cases and verify all 109" in handoff["9.8"]
    groups = inventory["groupReviews"]
    assert groups.keys() == {c["group"] for c in inventory["cases"]}
    for group, review in groups.items():
        fields(review, "requirement rationale artifacts")
        nonempty(review["requirement"], review["rationale"])
        assert review["requirement"].startswith(("FR-", "SM-", "Story 9.2"))
        assert review["artifacts"] and distinct(review["artifacts"]) <= inventory["sources"].keys()
    assert "no closure" in groups["H02"]["rationale"]
    assert "consumed-path exceptions" in groups["H03"]["rationale"]
    assert "no portable execution" in groups["E1"]["rationale"]


def check_cases(inventory, expected):
    audit, (revision, subjects, frozen, changes), (original, approved, pending, closures) = expected
    assert inventory["acceptedRevision"] == revision
    cases = inventory["cases"]
    assert isinstance(cases, list) and len(cases) == len(audit)
    counts = Counter()
    for number, (case, row) in enumerate(zip(cases, audit, strict=True), 1):
        name = row["case_id"]
        group = row["group"]
        keys = CASE_KEYS
        if number in EXTRA_REQUIREMENTS:
            keys += " additionalRequirement"
        if group == "E1":
            keys += " mappingApproval corroborationRef"
        if name in changes:
            keys += " migrationRowSha256"
        fields(case, keys)
        assert type(case["number"]) is int and isinstance(case["requiredClosureIds"], list)
        nonempty(case["caseId"], case["coverageStory"])
        if number in EXTRA_REQUIREMENTS:
            assert EXTRA_REQUIREMENTS[number] in case["additionalRequirement"]
        if name in changes:
            assert case["migrationRowSha256"] == changes[name]
            assert re.fullmatch("[0-9a-f]{64}", changes[name] or "")
        scope = "inactive UX archive" if group == "H13" else "rc.1 strict-add-only"
        assert case["scope"] == "Story 9.2 portable release gate and " + scope
        assert revision == row["accepted_revision"]
        assert inventory["auditRevision"] == row["reviewed_revision"]
        assert case["number"] == number == int(row["number"])
        assert case["caseId"] == name == case["successorId"]
        assert case["group"] == group
        assert case["acceptedLedger"] == subjects[name] == row["accepted_ledger"]
        assert case["acceptedOutcome"] == "PASS"
        assert case["acceptedRecord"] == row["accepted_record"]
        assert case["acceptedSource"] == row["accepted_source"]
        assert case["acceptedSource"].startswith(f'{revision[:7]}:{frozen[name]["sourcePath"]}:')
        assert frozen[name]["sourcePath"] == row["source"]
        assert case["originalTier"] == row["accepted_tier"] == "portable"
        assert case["approvedTier"] == frozen[name]["tier"] == "portable"
        assert case["tierApproval"] == frozen[name]["approval"]["approvalId"] == row["original_tier_approval"]
        assert case["preSplitStrengthSha256"] == frozen[name]["strengthSha256"]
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
    assert len({c["caseId"] for c in cases}) == len(audit)
    assert Counter(c["coverageStory"] for c in cases) == {"9.7": 104, "9.8": 5}
    assert counts == {
        ("H", "laterApprovedAdditions"): 71, ("H", "pendingAdditionIds"): 18, ("H", "outside-rc.1"): 6,
        ("G", "laterApprovedAdditions"): 7, ("G", "pendingAdditionIds"): 6, ("E", "laterApprovedAdditions"): 1,
    }


def check_review(ledger, expected):
    fields(ledger, "schemaVersion digestRule inventorySha256 inventory decisions")
    assert ledger["schemaVersion"] == LEDGER.stem and ledger["digestRule"] == DIGEST_RULE
    inventory = ledger["inventory"]
    check_metadata(inventory, LEDGER)
    check_cases(inventory, expected)
    assert canonical_digest(inventory) == ledger["inventorySha256"] == INVENTORY_SHA256
    check_decisions(ledger["decisions"], inventory)
    first = ledger["decisions"][0]
    assert canonical_digest(first) == DECISION_SHA256
    assert first["evidence"]["sha256"] == APPROVAL_SHA256


def calendar_day(value):
    assert re.fullmatch(r"[0-9]{4}-[0-9]{2}-[0-9]{2}", value)
    return date.fromisoformat(value)


def check_decisions(decisions, inventory, request=None):
    # Check every append semantically before checking the frozen first decision's pins.
    assert isinstance(decisions, list) and decisions
    inventory_hash = canonical_digest(inventory)
    ids = [case["caseId"] for case in inventory["cases"]]
    groups = Counter(case["group"][0] for case in inventory["cases"])
    seen = set()
    for decision in decisions:
        fields(decision, "approvalId approvedOn owner role inventorySha256 evidence decision scope rationale caseIds "
               "retirementsRejected gapsRequiringEvidence row96 portableEvidence handoff A-1")
        approval = read_json(bound_file(decision["evidence"]))
        common = "approvalId approvedOn approver role statement mechanism inventorySha256 scope limits"
        if request is None:
            fields(approval, common)
            assert "109 case IDs" in approval["scope"] and "solely as corroboration" in approval["scope"]
            assert "A-1 stays open" in approval["limits"] and "no waiver" in approval["limits"]
        else:
            fields(approval, common + " schemaVersion status authorityReference requestId datePrecision "
                   "targetRevision digestRule reviewedArtifacts coverageStory mappingApproval A-1")
            assert approval["schemaVersion"] == "conformance-case-dispositions-v2-quality-approval"
            assert approval["status"] == "approved"
            assert request["inventorySha256"] == inventory_hash
            assert request == read_json(REQUEST) and digest(regular_bytes(REQUEST)) == REQUEST_SHA256
            assert approval["authorityReference"] == AUTHORITY_REFERENCE
            assert calendar_day(approval["approvedOn"]) >= calendar_day(request["requestedOn"])
            for key in ("requestId", "datePrecision", "targetRevision", "digestRule", "reviewedArtifacts",
                        "scope", "coverageStory", "mappingApproval", "limits", "A-1"):
                assert approval[key] == request[key], key
        nonempty(decision["approvalId"], decision["owner"], decision["approvedOn"], decision["scope"],
                 decision["rationale"], approval["mechanism"], approval["scope"], approval["limits"])
        assert decision["approvalId"] == approval["approvalId"] and decision["approvalId"] not in seen
        seen.add(decision["approvalId"])
        assert decision["approvedOn"] == approval["approvedOn"]
        assert calendar_day(decision["approvedOn"]) >= calendar_day(inventory["preparedOn"])
        assert decision["owner"] == approval["approver"]
        assert decision["role"] == approval["role"] == "Quality / CI owner"
        assert approval["statement"] == "I approve as Quality / CI owner"
        assert decision["inventorySha256"] == approval["inventorySha256"] == inventory_hash
        assert decision["caseIds"] == ids
        assert decision["decision"] == "retain" and decision["retirementsRejected"] == groups["H"]
        assert decision["gapsRequiringEvidence"] == groups["G"] and decision["row96"] == "corroboration only"
        assert decision["portableEvidence"] == "fresh full-strength PASS required"
        assert decision["A-1"] == "open" and decision["handoff"] == ["9.7", "9.8"]


def check_payload(attestation):
    artifacts = attestation["sourceArtifacts"]
    assert isinstance(artifacts, list) and len(artifacts) == 32
    paths = set()
    for row in artifacts:
        fields(row, "path sha256 role")
        assert re.fullmatch("[0-9a-f]{64}", row["sha256"])
        assert row["path"] not in paths
        paths.add(row["path"])
        for key in ("path", "sha256", "role"):
            nonempty(row[key])
            assert not set("\t\r\n").intersection(row[key])
    payload = "".join(f"{r['path']}\t{r['sha256']}\t{r['role']}\n" for r in artifacts)
    assert digest(payload.encode("utf-8")) == attestation["attestation"]["signablePayloadHash"]


def test_inventory_and_sources(expected):
    ledger = read_json(LEDGER)
    check_review(ledger, expected)
    inventory = ledger["inventory"]
    sources = inventory["sources"]
    assert SOURCE_FILES.keys() <= sources.keys()
    for key, binding in sources.items():
        bound_file(binding, SOURCE_FILES.get(key, EVIDENCE / f"{key}.json"))
    signed = sources["consume-promote-keep-inventory-v1"]
    log = read_json(bound_file(signed))["changeLog"]
    assert [(item["type"], item["resolution"]) for item in log] == [("challenge", "upheld")] * 3
    supplement = read_json(bound_file(sources["consume-promote-keep-story-6-2-disposition-v1"]))
    assert supplement["baseInventory"] == signed
    check_payload(read_json(bound_file(sources["success-metric-report-and-attestation-v1"])))
    # The pre-rebase run is archived, never substituted for the reachable capture.
    archived = inventory["row96"]
    check_result(ET.parse(bound_file(archived["receipt"])).getroot(), archived)


def submitted_binding(successor):
    # Reconstruct the exact pre-decision file using its original JSON formatting.
    submitted = dict(successor, decisions=[])
    data = (json.dumps(submitted, ensure_ascii=False, indent=2) + "\n").encode()
    return {"path": relative(SUCCESSOR), "sha256": digest(data)}


def test_refreshed_inventory_and_request(expected):
    base = read_json(LEDGER)
    successor = read_json(SUCCESSOR)
    fields(successor, "schemaVersion baseLedger baseInventorySha256 projection digestRule inventorySha256 "
           "handoff row96 decisions")
    assert successor["schemaVersion"] == SUCCESSOR.stem and successor["digestRule"] == DIGEST_RULE
    assert successor["baseLedger"] == relative(LEDGER)
    assert successor["baseInventorySha256"] == canonical_digest(base["inventory"]) == INVENTORY_SHA256
    assert successor["projection"] == (
        "Inherit the base inventory, replacing only row96 and handoff.artifact. "
        "Decisions apply only to their own inventory digest."
    )
    inventory = base["inventory"]
    inventory["handoff"]["artifact"] = relative(SUCCESSOR)
    assert successor["handoff"] == inventory["handoff"]
    inventory["row96"] = successor["row96"]
    check_metadata(inventory, SUCCESSOR)
    check_cases(inventory, expected)
    check_corroboration(inventory["row96"])
    assert canonical_digest(inventory) == successor["inventorySha256"] == REFRESHED_SHA256
    assert digest(REQUEST.read_bytes()) == REQUEST_SHA256
    request = read_json(REQUEST)
    fields(request, "schemaVersion requestId status requestedOn datePrecision requestedRole targetRevision "
           "digestRule inventorySha256 reviewedArtifacts scope coverageStory mappingApproval limits A-1")
    assert request["schemaVersion"] == REQUEST.stem
    assert request["requestId"] == "story-9.6-quality-ci-renewal-" + REFRESHED_SHA256[:12]
    assert request["status"] == "pending" and request["requestedRole"] == "Quality / CI owner"
    assert request["requestedOn"] == "2026-12-18" and request["datePrecision"] == "day"
    assert request["targetRevision"] == REVISION and request["inventorySha256"] == REFRESHED_SHA256
    assert request["digestRule"] == DIGEST_RULE and request["A-1"] == "open"
    assert request["coverageStory"] == Counter(c["coverageStory"] for c in inventory["cases"])
    assert "95 retirements" in request["scope"] and "13 gaps" in request["scope"]
    assert "still requires its own PASS" in request["mappingApproval"]
    assert "No waiver, execution credit" in request["limits"]
    artifacts = request["reviewedArtifacts"]
    fields(artifacts, "ledger baseLedger priorApproval receipt caseIndex")
    assert artifacts["ledger"] == submitted_binding(successor)
    check_decisions(successor["decisions"], inventory, request)
    renewed = successor["decisions"][0]
    assert canonical_digest(renewed) == RENEWED_DECISION_SHA256
    assert renewed["evidence"]["sha256"] == RENEWAL_SHA256
    # The request binds the v1 file as submitted, even after later decision appends.
    assert artifacts["baseLedger"] == {
        "path": relative(LEDGER), "sha256": digest(regular_blob(REVISION, relative(LEDGER))),
    }
    assert artifacts["priorApproval"] == base["decisions"][0]["evidence"]
    assert artifacts["caseIndex"] == inventory["sources"]["caseIndex"]
    assert artifacts["receipt"] == inventory["row96"]["receipt"]


def git(*args):
    env = {k: v for k, v in os.environ.items() if not k.startswith("GIT_")}
    return subprocess.check_output(["git", "--no-replace-objects", *args],
                                   cwd=ROOT, env=env, timeout=30)


def regular_blob(revision, name):
    assert re.fullmatch("[a-f0-9]{40}", revision)
    assert not {"", ".", ".."}.intersection(name.split("/"))
    row, = git("--literal-pathspecs", "ls-tree", "-z", revision, "--", name).rstrip(b"\0").split(b"\0")
    meta, path = row.split(b"\t", 1)
    mode, kind, oid = meta.split()
    assert mode in (b"100644", b"100755") and kind == b"blob" and path.decode() == name
    return git("cat-file", "blob", oid.decode())


def check_corroboration(evidence):
    fields(evidence, "outcome executedAtUtc scope portableCredit revision sourceMapping assembly method source "
           "helper comparison acceptedSourceSha256 receipt producerPackageSha256 assemblySha256")
    assert evidence["revision"] == REVISION
    git("merge-base", "--is-ancestor", REVISION, "HEAD")
    pin = git("ls-tree", "-z", REVISION, "--", "references/Hexalith.Builds").decode().rstrip("\0").split()
    assert len(pin) == 4 and pin[:2] == ["160000", "commit"] and pin[3] == "references/Hexalith.Builds"
    assert re.fullmatch("[0-9a-f]{40}", pin[2])
    assert evidence["acceptedSourceSha256"] == digest(regular_blob(
        "af51d8f3c34dfe5680aef18e1735764980372f0e",
        "tests/Hexalith.Conversations.Conformance.Tests/SuccessMetricReportAndAttestationValidationTest.cs"))
    assert evidence["sourceMapping"] == f"Debug net11.0 using Builds 6.21.0 at {pin[2]}"
    assert evidence["producerPackageSha256"] == "0ad5cf79fc1de9f01ce11427e9b878f7b1b18772848a6faafd26c1439b1e477b"
    assert re.fullmatch("[0-9a-f]{64}", evidence["assemblySha256"])
    assert evidence["method"] == METHOD
    assert evidence["assembly"] == "Hexalith.Conversations.TestSupport.Tests.dll"
    assert evidence["outcome"] == "PASS" and evidence["portableCredit"] is False
    assert evidence["scope"] == "declared-order payload corroboration only"
    nonempty(evidence["comparison"])
    for key, path in {
        "source": "tests/Hexalith.Conversations.TestSupport.Tests/EvidenceManifestTests.cs",
        "helper": "tests/Hexalith.Conversations.TestSupport/EvidenceManifest.cs",
    }.items():
        fields(evidence[key], "path sha256")
        assert evidence[key]["path"] == path
        assert digest(regular_blob(REVISION, path)) == evidence[key]["sha256"]
    receipt = bound_file(evidence["receipt"], EVIDENCE / "conformance-case-dispositions-v2-row96.trx.xml")
    check_result(ET.parse(receipt).getroot(), evidence)


TRX = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"


def passing_counters(total):
    return {
        **dict.fromkeys(("total", "executed", "passed"), str(total)),
        **dict.fromkeys(("failed", "error", "timeout", "aborted", "inconclusive", "passedButRunAborted",
                         "notRunnable", "notExecuted", "disconnected", "warning", "completed",
                         "inProgress", "pending"), "0"),
    }


def check_trx_structure(root):
    assert root.tag == f"{{{TRX}}}TestRun"
    assert all(node.tag.startswith(f"{{{TRX}}}") for node in root.iter())
    assert Counter(child.tag for child in root) == Counter(
        f"{{{TRX}}}{name}" for name in ("Times", "TestSettings", "Results", "TestDefinitions",
                                     "TestEntries", "TestLists", "ResultSummary"))
    assert not root.findall(".//{*}RunInfos")
    assert not root.findall(".//{*}InnerResults")
    for group, child in (("Results", "UnitTestResult"), ("TestDefinitions", "UnitTest"),
                         ("TestEntries", "TestEntry"), ("ResultSummary", "Counters")):
        direct = root.findall(f"{{*}}{group}/{{*}}{child}")
        assert root.findall(f".//{{*}}{child}") == direct, child
        if group != "ResultSummary":
            assert list(root.find("{*}" + group)) == direct, group
    for definition in root.find("{*}TestDefinitions"):
        assert len(definition) == 2


def check_result(root, evidence):
    check_trx_structure(root)
    nonempty(evidence["executedAtUtc"])
    summary, = root.findall("ResultSummary", {"": TRX})
    assert summary.get("outcome") == "Completed"
    counters, = summary.findall("Counters", {"": TRX})
    assert counters.attrib == passing_counters(1)
    result, = root.findall("Results/UnitTestResult", {"": TRX})
    definition, = root.findall("TestDefinitions/UnitTest", {"": TRX})
    execution, = definition.findall("Execution", {"": TRX})
    entry, = root.findall("TestEntries/TestEntry", {"": TRX})
    assert result.get("testName") == definition.get("name") == evidence["method"]
    assert result.get("outcome") == "Passed" and result.get("startTime") == evidence["executedAtUtc"]
    nonempty(result.get("testId"), result.get("executionId"), result.get("testListId"))
    assert definition.get("id") == result.get("testId") == entry.get("testId")
    assert execution.get("id") == result.get("executionId") == entry.get("executionId")
    assert result.get("testListId") == entry.get("testListId")
    method, = definition.findall("TestMethod", {"": TRX})
    class_name, name = evidence["method"].rsplit(".", 1)
    assert method.get("className") == class_name and method.get("name") == name
    nonempty(method.get("codeBase"), definition.get("storage"))
    path = method.get("codeBase").replace("\\", "/")
    assert path == definition.get("storage").replace("\\", "/")
    assert path.rsplit("/", 1)[-1] == evidence["assembly"]


@pytest.mark.parametrize("key, value", [
    ("caseIds", []), ("inventorySha256", "0" * 64), ("role", "plan reviewer"),
    ("owner", "unrelated"), ("approvedOn", "2026-12-17"), ("approvalId", "foreign"),
    ("decision", "retire"), ("row96", "substitute"), ("A-1", "closed"), ("scope", " "),
    ("rationale", ""), ("retirementsRejected", 94), ("gapsRequiringEvidence", 12),
    ("portableEvidence", "waived"), ("handoff", ["9.7"]), ("unexpected", True),
])
def test_decision_faults(key, value):
    ledger = read_json(LEDGER)
    ledger["decisions"][0][key] = value
    with pytest.raises(AssertionError):
        check_decisions(ledger["decisions"], ledger["inventory"])


def test_decision_evidence_and_ids():
    ledger = read_json(LEDGER)
    decision = ledger["decisions"][0]
    ids = decision["caseIds"]
    for decisions in ([], [decision, decision], [dict(decision, caseIds=ids[:-1])],
                      [dict(decision, caseIds=ids[1:] + ids[1:2])],
                      [dict(decision, evidence=dict(decision["evidence"], sha256="0" * 64))]):
        with pytest.raises(AssertionError):
            check_decisions(decisions, ledger["inventory"])


def test_append_requires_its_own_approval(tmp_path, monkeypatch):
    ledger = read_json(LEDGER)
    first = ledger["decisions"][0]
    approval = read_json(bound_file(first["evidence"]))
    monkeypatch.setitem(globals(), "ROOT", tmp_path)
    decisions = []
    for key in ("first", "second"):
        path = tmp_path / f"{key}.json"
        path.write_text(json.dumps(dict(approval, approvalId=key)), encoding="utf-8")
        evidence = {"path": path.name, "sha256": digest(path.read_bytes())}
        decisions.append(dict(first, evidence=evidence, approvalId=key))
    check_decisions(decisions, ledger["inventory"])
    for key, value in [("role", "reviewer"), ("statement", ""), ("scope", ""), ("limits", ""),
                       ("mechanism", ""), ("inventorySha256", REFRESHED_SHA256), ("extra", True)]:
        path.write_text(json.dumps(dict(approval, approvalId="second") | {key: value}), encoding="utf-8")
        evidence["sha256"] = digest(path.read_bytes())
        with pytest.raises(AssertionError):
            check_decisions(decisions, ledger["inventory"])


@pytest.mark.parametrize("name", ["../proof", "/proof", "C:proof", "C:\\proof", "alias", "dir/proof", "a//proof"])
def test_bound_file_rejects_aliases(tmp_path, monkeypatch, name):
    monkeypatch.setitem(globals(), "ROOT", tmp_path)
    (tmp_path / "proof").write_bytes(b"proof")
    if name == "alias":
        (tmp_path / name).symlink_to("proof")
    if name == "dir/proof":
        (tmp_path / "dir").symlink_to(tmp_path, target_is_directory=True)
    with pytest.raises(AssertionError):
        bound_file({"path": name, "sha256": digest(b"proof")})


@pytest.mark.parametrize("key", ["path", "role", "sha256"])
@pytest.mark.parametrize("delimiter", ["\n", "\t", "\r"])
def test_payload_rejects_ambiguous_rows(key, delimiter):
    rows = [dict(path=f"file-{i}", sha256="a" * 64, role="source") for i in range(32)]
    rows[0][key] += delimiter + "extra"
    payload = "".join("{path}\t{sha256}\t{role}\n".format(**row) for row in rows)
    with pytest.raises(AssertionError):
        check_payload({"sourceArtifacts": rows, "attestation": {"signablePayloadHash": digest(payload.encode())}})


@pytest.mark.parametrize("tag, key, value", [
    ("UnitTestResult", "outcome", "Failed"), ("UnitTestResult", "testName", "Other.PassingCase"),
    ("UnitTestResult", "startTime", "yesterday"), ("UnitTestResult", "executionId", "unrelated"),
    ("ResultSummary", "outcome", "Failed"), ("Counters", "failed", None), ("Counters", "error", None),
    ("Counters", "passed", "0"), ("Counters", "executed", "2"), ("Counters", "notExecuted", "1"),
    ("UnitTest", "id", None), ("Execution", "id", ""), ("UnitTest", "storage", "wrong.dll"),
    ("TestEntry", "executionId", None), ("TestEntry", "testId", "other"), ("TestEntry", "testListId", ""),
    ("TestMethod", "name", None), ("TestMethod", "className", None), ("TestMethod", "codeBase", None),
])
def test_row96_requires_the_exact_passing_result(tag, key, value):
    evidence = read_json(SUCCESSOR)["row96"]
    root = ET.parse(bound_file(evidence["receipt"])).getroot()
    node = root.find(f".//{{{TRX}}}{tag}")
    if value is None:
        del node.attrib[key]
    else:
        node.set(key, value)
    with pytest.raises(AssertionError):
        check_result(root, evidence)


@pytest.mark.parametrize("fault", ["namespace", "extra-result", "missing-entry", "empty-ids", "missing-ids",
                                   "dot-shift", "wrong-assembly", "method"])
def test_trx_structure(fault):
    evidence = read_json(SUCCESSOR)["row96"]
    root = ET.parse(bound_file(evidence["receipt"])).getroot()
    ns = {"": TRX}
    definition = root.find("TestDefinitions/UnitTest", ns)
    method = definition.find("TestMethod", ns)
    method.set("codeBase", method.get("codeBase").replace("/", "\\"))
    check_result(root, evidence)
    if fault == "namespace":
        method.tag = "{other}TestMethod"
    elif fault == "extra-result":
        root.find("Results", ns).append(root.find("Results/UnitTestResult", ns))
    elif fault == "missing-entry":
        root.remove(root.find("TestEntries", ns))
    elif fault in {"empty-ids", "missing-ids"}:
        for node in root.iter():
            for key in ("testId", "executionId", "id"):
                if key in node.attrib:
                    if fault == "empty-ids":
                        node.set(key, "")
                    else:
                        del node.attrib[key]
    elif fault == "dot-shift":
        cls, part, name = METHOD.rsplit(".", 2)
        method.set("className", cls)
        method.set("name", part + "." + name)
    elif fault == "wrong-assembly":
        definition.set("storage", "other.dll")
        method.set("codeBase", "other.dll")
    else:
        evidence["method"] = "Other.Test"
    with pytest.raises((AssertionError, ValueError)):
        check_result(root, evidence)


@pytest.mark.parametrize("fault", [
    "duplicate", "missing", "foreign", "wrong-ledger", "altered-tier", "retirement",
    "pending-closure", "pending-membership", "substitution", "wrong-story", "unapproved-decision",
    "false-approval", "false-mapping", "scope", "extra", "null-migration", "null-migrated", "additional",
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
        first = ledger["decisions"][0]
        ledger["decisions"].append(dict(first, approvalId="unapproved"))
    elif fault == "scope":
        cases[0]["scope"] = "archive"
    elif fault == "extra":
        cases[0]["waiver"] = True
    elif fault == "null-migrated":
        next(c for c in cases if "migrationRowSha256" in c)["migrationRowSha256"] = None
    elif fault == "null-migration":
        cases[0]["migrationRowSha256"] = None
    elif fault == "additional":
        cases[38]["additionalRequirement"] = "waive"
    elif fault == "false-approval":
        cases[103]["approval"] = "approved"
    elif fault == "false-mapping":
        cases[95]["mappingApproval"] = "approved"
    # Exercise the semantic checks before the independent byte pin.
    with pytest.raises(AssertionError):
        if fault == "unapproved-decision":
            check_decisions(ledger["decisions"], ledger["inventory"])
        else:
            check_cases(ledger["inventory"], expected)


@pytest.mark.parametrize("fault", ["subheading", "duplicate-heading", "duplicate-header", "missing", "extra"])
def test_audit_structure(tmp_path, monkeypatch, fault):
    path = tmp_path / "cases.csv"
    trace = tmp_path / "trace.md"
    headers = CSV_HEADERS.copy()
    row = ["value"] * len(headers)
    if fault == "duplicate-header":
        headers[1] = headers[0]
    elif fault == "missing":
        row.pop()
    elif fault == "extra":
        row.append("extra")
    with path.open("w", newline="", encoding="utf-8") as stream:
        csv.writer(stream).writerows([headers, row])
    title = "## Review decision\n"
    if fault == "subheading":
        title = "#" + title
    if fault == "duplicate-heading":
        title *= 2
    trace.write_text(f"{title}({path.name}) has SHA-256 `{digest(path.read_bytes())}`", encoding="utf-8")
    monkeypatch.setitem(SOURCE_FILES, "caseIndex", path)
    monkeypatch.setitem(SOURCE_FILES, "audit", trace)
    with pytest.raises(AssertionError, match="Review decision section|case index headers|case index width"):
        audited_cases()


@pytest.mark.parametrize("section, key", [
    ("authority", "rule"), ("authority", "scopeChange"), ("handoff", "9.8"), ("executionFloor", "rule"),
    ("H02", "rationale"), ("H03", "requirement"), ("G1", "rationale"), ("E1", "requirement"),
])
def test_metadata_faults(section, key):
    inventory = read_json(LEDGER)["inventory"]
    target = inventory if section in inventory else inventory["groupReviews"]
    target[section][key] = ""
    with pytest.raises(AssertionError):
        check_metadata(inventory, LEDGER)


@pytest.mark.parametrize("fault", ["source-path", "helper-sha", "revision", "scope", "portable-credit"])
def test_corroboration_faults(fault):
    row = read_json(SUCCESSOR)["row96"]
    if fault == "source-path":
        row["source"] = row["helper"]
    elif fault == "helper-sha":
        row["helper"]["sha256"] = "0" * 64
    elif fault == "revision":
        row["revision"] = "0" * 40
    elif fault == "scope":
        row["scope"] = "portable"
    else:
        row["portableCredit"] = True
    with pytest.raises(AssertionError):
        check_corroboration(row)


def test_renewal_preserves_submission_and_rejects_stale_approval(tmp_path, monkeypatch):
    base = read_json(LEDGER)
    inventory = base["inventory"]
    successor = read_json(SUCCESSOR)
    request = read_json(REQUEST)
    inventory.update(row96=successor["row96"], handoff=successor["handoff"])
    previous = base["decisions"][0]
    with pytest.raises(AssertionError):
        check_decisions([previous], inventory, request)

    renewed = successor["decisions"][0]
    approval = read_json(bound_file(renewed["evidence"]))
    assert submitted_binding(successor) == request["reviewedArtifacts"]["ledger"]
    path = tmp_path / "fault.json"
    evidence = {"path": path.name}
    decision = dict(renewed, evidence=evidence)
    monkeypatch.setitem(globals(), "ROOT", tmp_path)
    for fault in ("authorityReference", "status", "targetRevision", "mappingApproval", "reviewedArtifacts"):
        path.write_text(json.dumps(approval | {fault: ""}), encoding="utf-8")
        evidence["sha256"] = digest(path.read_bytes())
        with pytest.raises(AssertionError):
            check_decisions([decision], inventory, request)

    original = tmp_path / "original.json"
    original.write_text(json.dumps(approval), encoding="utf-8")
    first = dict(renewed, evidence={"path": original.name, "sha256": digest(original.read_bytes())})
    appended = dict(decision, approvalId="appended")
    for reference in (AUTHORITY_REFERENCE, "another-request#sha256=" + REQUEST_SHA256):
        path.write_text(json.dumps(dict(approval, approvalId="appended", authorityReference=reference)), encoding="utf-8")
        evidence["sha256"] = digest(path.read_bytes())
        if reference == AUTHORITY_REFERENCE:
            check_decisions([first, appended], inventory, request)
        else:
            with pytest.raises(AssertionError):
                check_decisions([first, appended], inventory, request)
