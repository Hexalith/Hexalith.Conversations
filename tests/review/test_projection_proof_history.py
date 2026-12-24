"""Offline Story 13.1 review. Mutations and synthetic decisions stay in a disposable clone."""

import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys

import pytest

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = Path("docs/release-evidence")
PROOF = EVIDENCE / "projection-read-store-population-proof-v2.json"
SIDECAR = EVIDENCE / "projection-read-store-population-proof-v2-binding-resolution.json"
STORY = EVIDENCE / "story-7.4-final-record-v2.json"
PLATFORM = Path("references/Hexalith.EventStore")
ADR = Path("docs/adrs/0004-projection-proof-supersession-lifecycle.md")
SCHEMA = EVIDENCE / "projection-proof-chain-v1.schema.json"
OUTPUT = EVIDENCE / "projection-proof-history-validation-v1"
HISTORY = "verify_projection_proof_history.py"
CHAIN = "verify_projection_proof_chain.py"
GENERATOR = "generate_projection_proof_history_validation.py"
FROZEN = [
    p.relative_to(ROOT) for pattern in (
        "projection-read-store-population-proof-v2*", "story-7.4-final-record-v2.*",
        "story-9.2-final-record-v2.*", "success-metric-report-and-attestation-v1*",
        "oq-2-target-interpretation-decision-v1.*",
    ) for p in (ROOT / EVIDENCE).glob(pattern)
]


def git(root, *args):
    return subprocess.check_output(["git", "-C", root, *args], text=True).strip()


def run(root, script, *args, error=None):
    cmd = [sys.executable, ROOT / "scripts" / script, "--repository", root, *args]
    if script == CHAIN:
        cmd.append("--no-current-head")
    result = subprocess.run(cmd, text=True, capture_output=True)
    if error:
        assert result.returncode == (2 if error == "HISTORICAL_OBJECT_UNRESOLVABLE" else 1), result
        assert result.stderr.startswith(error + ":"), result.stderr
        assert not result.stdout
        return None
    assert result.returncode == 0, result.stderr
    return json.loads(result.stdout)


def hashes(root):
    return {path.as_posix(): hashlib.sha256((root / path).read_bytes()).hexdigest() for path in FROZEN}


@pytest.fixture(scope="module")
def clone(tmp_path_factory):
    root = tmp_path_factory.mktemp("proof")
    git(ROOT, "clone", "--quiet", "--shared", "--sparse", str(ROOT), str(root))
    git(root, "sparse-checkout", "set", EVIDENCE)
    git(ROOT, "clone", "--quiet", "--shared", "--no-checkout", str(ROOT / PLATFORM), str(root / PLATFORM))
    # Materialize only the frozen and reviewed files. No product checkout is required.
    for path in outputs(root):
        path.unlink(missing_ok=True)
    for path in (ADR, SCHEMA, OUTPUT.with_suffix(".schema.json")):
        (root / path).parent.mkdir(exist_ok=True, parents=True)
        shutil.copyfile(ROOT / path, root / path)
    before = hashes(root)
    assert len(before) == 16
    yield root
    assert hashes(root) == before
    assert not git(root, "diff", "HEAD", "--", *FROZEN)
    assert run(root, HISTORY)["result"] == "PASS"
    assert run(root, CHAIN)["result"] == "PASS"


def test_reconstructs_historical_inventory_independently_of_current_sources(clone):
    report = run(clone, HISTORY)
    assert report["verified"] == {
        "boundBlobs": 114, "evidenceIdentities": 67, "production": 24, "testsAtProduction": 16,
        "testsAtFinalization": 1, "eventStore": 8, "removed": 5, "signedV1": 4,
    }
    assert report["result"] == "PASS"
    assert report["authorityEffect"] == "none"
    assert report["currentReadiness"] == "blocked"
    assert [r["passed"] for r in report["runs"]] == [27, 2, 2]
    assert all(r["failed"] == r["skipped"] == 0 for r in report["runs"])
    assert report["head"] == git(clone, "rev-parse", "HEAD")
    assert report["headTree"] == git(clone, "rev-parse", "HEAD^{tree}")
    assert len(report["promotion"]["gitlinks"]) == len(report["candidateToClosure"]["gitlinks"]) == 7
    assert report["promotion"]["gitlinks"] != report["candidateToClosure"]["gitlinks"]
    assert report["productionToClosure"]["gitlinks"] == report["candidateToClosure"]["gitlinks"]
    assert len(report["productionToClosure"]["files"]) == 24
    assert len(report["candidateToClosure"]["files"]) == 2
    assert report["closureToHead"]["gitlinks"] and report["closureToHead"]["files"]
    for key in ("promotion", "productionToClosure", "candidateToClosure", "closureToHead"):
        delta = report[key]
        raw = git(clone, "diff", "--raw", "--no-abbrev", "--no-renames", "--ignore-submodules=none",
                  delta["fromRevision"], delta["toRevision"])
        moved = [line.split("\t", 1)[1] for line in raw.splitlines()
                 if "160000" in line[1:].split()[:2]]
        assert [row["path"] for row in delta["gitlinks"]] == sorted(moved)
        for row in delta["gitlinks"]:
            for field, rev in (("old", "fromRevision"), ("new", "toRevision")):
                entry = git(clone, "ls-tree", delta[rev], "--", row["path"])
                assert row[field] == ({"mode": "160000", "oid": entry.split()[2]} if entry else None)
    proof = json.loads((clone / PROOF).read_bytes())
    for name in ("productionBindings", "testBindings", "platformBindings"):
        file = clone / proof["sourceBoundary"][name][0]["path"]
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_text("deliberately different current source\n")
    assert run(clone, HISTORY) == report


def test_unavailable_historical_objects_block_instead_of_using_current_files(clone):
    alternate = clone / PLATFORM / ".git/objects/info/alternates"
    previous = alternate.read_bytes()
    try:
        alternate.write_bytes(b"")
        run(clone, HISTORY, error="HISTORICAL_OBJECT_UNRESOLVABLE")
    finally:
        alternate.write_bytes(previous)
    assert run(clone, HISTORY)["result"] == "PASS"


@pytest.mark.parametrize("file", FROZEN, ids=lambda path: path.name)
def test_byte_mutation_rejected_and_restored(clone, file):
    target = clone / file
    original = target.read_bytes()
    try:
        target.write_bytes(original + b" ")
        run(clone, HISTORY, error="HISTORICAL_PROOF_MUTATED")
    finally:
        target.write_bytes(original)


@pytest.mark.parametrize(("file", "fields", "new", "error"), [
    (SIDECAR, ("bindingRevisionSets", 0, "mode"), "100755", "HISTORICAL_IDENTITY_MISMATCH"),
    (SIDECAR, ("bindingRevisionSets", 1, "revision"), "1" * 40, "HISTORICAL_IDENTITY_MISMATCH"),
    (SIDECAR, ("bindingRevisionSets", 2, "paths", 0), "../file", "HISTORICAL_IDENTITY_MISMATCH"),
    (PROOF, ("eventStorePromotion", "umbrellaMechanicalGate", "evaluated", 0, "head"),
     "2" * 40, "HISTORICAL_IDENTITY_MISMATCH"),
    (PROOF, ("runArtifacts", 0, "passed"), 26, "HISTORICAL_IDENTITY_MISMATCH"),
    (PROOF, ("runArtifacts", 0, "sha256"), "3" * 64, "HISTORICAL_PROOF_MUTATED"),
    (PROOF, ("sourceBoundary", "productionBindings", 0, "sha256"), "4" * 64, "HISTORICAL_PROOF_MUTATED"),
    (STORY, ("historicalVerification", "records", 1, "boundBlobs", 0, "blob"),
     "5" * 40, "HISTORICAL_IDENTITY_MISMATCH"),
])
def test_changed_hash_or_identity(clone, file, fields, new, error):
    target = clone / file
    original = target.read_bytes()
    document = current = json.loads(original)
    for part in fields[:-1]:
        current = current[part]
    current[fields[-1]] = new
    try:
        target.write_text(json.dumps(document))
        run(clone, HISTORY, error=error)
    finally:
        target.write_bytes(original)


def test_raw_xml_identity_mismatch(clone):
    target = clone / EVIDENCE / "projection-read-store-population-proof-v2-gateway.xunit.xml"
    original = target.read_bytes()
    try:
        target.write_bytes(original.replace(b'result="Pass"', b'result="Fail"', 1))
        run(clone, HISTORY, error="HISTORICAL_IDENTITY_MISMATCH")
    finally:
        target.write_bytes(original)


@pytest.mark.parametrize("mutation", ["open", "hash", "required", "owner", "head", "fake-field"])
def test_schema_must_be_closed_and_complete(clone, mutation):
    path = clone / SCHEMA
    original = path.read_bytes()
    schema = json.loads(original)
    if mutation == "open":
        schema["$defs"]["change"]["additionalProperties"] = True
    if mutation == "hash":
        schema["$defs"]["predecessors"]["properties"][str(PROOF)] = {"type": "string"}
    if mutation == "required":
        schema["$defs"]["predecessors"]["required"].pop()
    if mutation == "owner":
        schema["$defs"]["change"]["required"].remove("owner")
    if mutation == "head":
        schema["properties"]["currentHeads"]["maxItems"] = 1
    if mutation == "fake-field":
        schema["properties"]["currentHead"] = {"const": "fake"}
    try:
        path.write_text(json.dumps(schema))
        run(clone, CHAIN, error="PROOF_CHAIN_SCHEMA_INVALID")
    finally:
        path.write_bytes(original)


@pytest.mark.parametrize("name", ["projection-read-store-population-proof-v3.json", "projection-proof-chain-v1.json"])
def test_fake_head_removed(clone, name):
    target = clone / EVIDENCE / name
    try:
        target.write_text('{"currentHeads":["fake"]}')
        run(clone, CHAIN, error="PROOF_CHAIN_SCHEMA_INVALID")
    finally:
        target.unlink()
    chain = run(clone, CHAIN)["chain"]
    assert chain["currentHeads"] == []
    assert hashes(clone).items() <= chain["predecessors"].items()


def synthetic_decision(clone):
    review = run(clone, GENERATOR, "--print-payload")
    data = review["signablePayload"]
    encoded = json.dumps(data, sort_keys=True, ensure_ascii=False, separators=(",", ":")).encode()
    assert hashlib.sha256(encoded).hexdigest() == review["signablePayloadSha256"]
    return {
        "decision": "approved", "role": "release-owner", "approver": "Synthetic Test Owner",
        "decidedAtUtc": "2026-12-24T00:00:00Z",
        "boundAdrSha256": data["adrSha256"], "boundChainSchemaSha256": data["chainSchemaSha256"],
        "boundSignablePayloadSha256": review["signablePayloadSha256"],
    }


def outputs(clone):
    return [clone / OUTPUT.with_suffix(ext) for ext in (".json", ".md")]


def test_requires_named_decision_and_every_reviewed_digest_before_writing(clone, tmp_path):
    missing = "PROOF_LIFECYCLE_APPROVAL_MISSING"
    run(clone, GENERATOR, error=missing)
    decision = synthetic_decision(clone)
    path = tmp_path / "synthetic.json"
    for key in decision:
        path.write_text(json.dumps({**decision, key: ""}))
        run(clone, GENERATOR, "--approval", path, error=missing)
    path.write_text(json.dumps({**decision, "boundSignablePayloadSha256": "0" * 64}))
    run(clone, GENERATOR, "--approval", path, error=missing)
    path.write_text(json.dumps(decision))
    for source in (clone / ADR, clone / SCHEMA):
        original = source.read_bytes()
        try:
            source.write_bytes(original + b"\n")
            run(clone, GENERATOR, "--approval", path, error=missing)
        finally:
            source.write_bytes(original)
    symlink = tmp_path / "decision"
    symlink.symlink_to(path)
    run(clone, GENERATOR, "--approval", symlink, error=missing)
    assert not any(file.exists() for file in outputs(clone))


def test_deterministic_pair_and_rollback_preserve_frozen_bytes(clone, tmp_path):
    before = hashes(clone)
    approval = synthetic_decision(clone)
    path = tmp_path / "synthetic.json"
    path.write_text(json.dumps(approval))
    machine, human = outputs(clone)
    human.symlink_to(clone / PROOF)
    try:
        run(clone, GENERATOR, "--approval", path, error="PROOF_HISTORY_VALIDATION_INVALID")
        assert not machine.exists()
    finally:
        human.unlink()
    try:
        pairs = []
        for _ in range(2):
            run(clone, GENERATOR, "--approval", path)
            pairs.append((machine.read_bytes(), human.read_bytes()))
            record = json.loads(pairs[-1][0])
            assert record["approval"] == approval
            assert record["markdownSha256"] == hashlib.sha256(pairs[-1][1]).hexdigest()
            assert run(clone, CHAIN)["chain"] == record["signablePayload"]["chain"]
            assert hashes(clone) == before
            machine.unlink()
            human.unlink()
        assert pairs[0] == pairs[1]
    finally:
        machine.unlink(missing_ok=True)
        human.unlink(missing_ok=True)
    assert hashes(clone) == before


def test_stored_pair_must_still_match_decision_and_reviewed_inputs(clone, tmp_path):
    path = tmp_path / "synthetic.json"
    path.write_text(json.dumps(synthetic_decision(clone)))
    run(clone, GENERATOR, "--approval", path)
    machine, human = outputs(clone)
    original, rendered = machine.read_bytes(), human.read_bytes()
    adr = clone / ADR
    text = adr.read_bytes()
    invalid = "PROOF_CHAIN_SCHEMA_INVALID"
    try:
        for key, replacement in (("approval", None), ("schemaVersion", "invalid")):
            machine.write_text(json.dumps({**json.loads(original), key: replacement}))
            run(clone, CHAIN, error=invalid)
        modified = json.loads(original)
        modified["signablePayload"]["history"]["verified"]["production"] = 0
        machine.write_text(json.dumps(modified))
        run(clone, CHAIN, error=invalid)
        machine.write_bytes(original)
        adr.write_bytes(text + b"\n")
        run(clone, CHAIN, error=invalid)
        run(clone, GENERATOR, "--approval", path, error="PROOF_LIFECYCLE_APPROVAL_MISSING")
        adr.write_bytes(text)
        human.write_bytes(rendered + b"\n")
        run(clone, CHAIN, error=invalid)
        run(clone, GENERATOR, "--approval", path, error="PROOF_HISTORY_VALIDATION_INVALID")
        changed = hashlib.sha256(human.read_bytes()).hexdigest()
        machine.write_text(json.dumps({**json.loads(original), "markdownSha256": changed}))
        run(clone, CHAIN, error=invalid)
        machine.write_bytes(original)
        human.unlink()
        run(clone, CHAIN, error=invalid)
        human.write_bytes(rendered)
        assert run(clone, CHAIN)["result"] == "PASS"
    finally:
        adr.write_bytes(text)
        machine.unlink(missing_ok=True)
        human.unlink(missing_ok=True)


@pytest.mark.parametrize("change", ["blob", "mode", "missing"])
def test_index_only_change_is_rejected(clone, monkeypatch, tmp_path, change):
    # Use a private index, leaving the disposable clone's files and index untouched.
    monkeypatch.setenv("GIT_INDEX_FILE", str(tmp_path / "index"))
    git(clone, "read-tree", "HEAD")
    if change == "missing":
        git(clone, "update-index", "--force-remove", "--", PROOF)
    else:
        oid = git(clone, "rev-parse", "HEAD:" + str(SIDECAR if change == "blob" else PROOF))
        git(clone, "update-index", "--cacheinfo", "100755" if change == "mode" else "100644", oid, PROOF)
    run(clone, HISTORY, error="HISTORICAL_PROOF_MUTATED" if change == "blob" else "HISTORICAL_IDENTITY_MISMATCH")


def test_retained_eventstore_objects_without_checkout(clone, tmp_path):
    platform = clone / PLATFORM
    store = clone / ".git/modules" / PLATFORM
    store.parent.mkdir(parents=True, exist_ok=True)
    platform.rename(tmp_path / "checkout")
    saved = tmp_path / "checkout/.git"
    saved.rename(store)
    try:
        git(clone, "--git-dir", store, "config", "core.worktree", str(platform))
        assert run(clone, HISTORY)["result"] == "PASS"
        assert not platform.exists()
    finally:
        git(clone, "--git-dir", store, "--work-tree", store, "config", "--unset", "core.worktree")
        store.rename(saved)
        (tmp_path / "checkout").rename(platform)


@pytest.mark.parametrize("name", ["bad:path", "bad\\path", "bad\npath", "bad\tpath"])
def test_unrepresentable_gitlink_cannot_enter_disclosure(clone, monkeypatch, name):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import verify_projection_proof_history as history

    original = history.tree
    head = git(clone, "rev-parse", "HEAD")

    def with_gitlink(root, commit):
        entries = original(root, commit)
        if commit == head:
            entries["references/" + name] = {"mode": "160000", "oid": head}
        return entries

    monkeypatch.setattr(history, "tree", with_gitlink)
    with pytest.raises(history.Failure, match="HISTORICAL_IDENTITY_MISMATCH: unsafe path"):
        history.verify_history(clone)
