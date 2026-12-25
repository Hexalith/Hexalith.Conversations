"""Offline Story 13.1 review. Mutations and synthetic decisions stay in a disposable clone."""

import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys

import pytest
from jsonschema import Draft202012Validator
from referencing import Registry, Resource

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
    EVIDENCE / (base + suffix)
    for base in ("projection-read-store-population-proof-v2", "story-7.4-final-record-v2",
                 "story-9.2-final-record-v2", "success-metric-report-and-attestation-v1",
                 "success-metric-report-and-attestation-v1-release-owner-decision",
                 "oq-2-target-interpretation-decision-v1")
    for suffix in (".json", ".md")
] + [SIDECAR] + [PROOF.with_name(f"{PROOF.stem}-{lane}.xunit.xml")
                 for lane in ("deterministic", "gateway", "population")]
APPROVED = "aa7c33f433d776c3c856e2b8e1b4474f59ddd55b"
BASE = "29def441408becfbbbdc5c59b9af14a7717cb21f"
PRODUCTION = "856ee997cd35eb1d432fcb288a75a7b5bf3c5b58"
CANDIDATE = "2971ab79efcf3ef11d4fba7b9139d7cae457a3f9"
CLOSURE = "e480c3f3176cdc3d911baf91eb3e7a8cd38874aa"
RECORD_SCHEMA = OUTPUT.with_suffix(".schema.json")
INVALID = "PROOF_CHAIN_SCHEMA_INVALID"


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


def checkout(tmp_path_factory, revision):
    root = tmp_path_factory.mktemp("proof")
    git(ROOT, "clone", "--quiet", "--shared", "--no-checkout", str(ROOT), str(root))
    git(root, "sparse-checkout", "set", EVIDENCE, ADR.parent)
    git(root, "checkout", "--quiet", "--detach", revision)
    git(ROOT, "clone", "--quiet", "--shared", "--no-checkout", str(ROOT / PLATFORM), str(root / PLATFORM))
    return root


@pytest.fixture(scope="module")
def published(tmp_path_factory):
    root = checkout(tmp_path_factory, "HEAD")
    assert git(root, "rev-parse", "HEAD") != APPROVED
    yield root
    assert not git(root, "diff", "HEAD", "--", EVIDENCE, ADR)
    assert run(root, CHAIN)["result"] == "PASS"


@pytest.fixture(scope="module")
def clone(tmp_path_factory):
    # The approved tree predates publication. Never delete tracked outputs to simulate it.
    root = checkout(tmp_path_factory, APPROVED)
    assert not any(path.exists() for path in outputs(root))
    for path in (ADR, SCHEMA, RECORD_SCHEMA):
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
    for key, start, end in (
        ("promotion", BASE, PRODUCTION), ("productionToClosure", PRODUCTION, CLOSURE),
        ("candidateToClosure", CANDIDATE, CLOSURE), ("closureToHead", CLOSURE, git(clone, "rev-parse", "HEAD")),
    ):
        delta = report[key]
        assert (delta["fromRevision"], delta["toRevision"]) == (start, end)
        raw = git(clone, "diff", "--raw", "--no-abbrev", "--no-renames", "--ignore-submodules=none",
                  start, end)
        moved = [line.split("\t", 1)[1] for line in raw.splitlines()
                 if "160000" in line[1:].split()[:2]]
        assert [row["path"] for row in delta["gitlinks"]] == sorted(moved)
        for row in delta["gitlinks"]:
            for field, rev in (("old", "fromRevision"), ("new", "toRevision")):
                entry = git(clone, "ls-tree", delta[rev], "--", row["path"])
                assert row[field] == ({"mode": entry.split()[0], "oid": entry.split()[2]} if entry else None)
    proof = json.loads((clone / PROOF).read_bytes())
    created = []
    try:
        for name in ("productionBindings", "testBindings", "platformBindings"):
            file = clone / proof["sourceBoundary"][name][0]["path"]
            file.parent.mkdir(parents=True, exist_ok=True)
            with file.open("x") as stream:
                created.append(file)
                stream.write("deliberately different current source\n")
        assert run(clone, HISTORY) == report
    finally:
        for file in created:
            file.unlink(missing_ok=True)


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
        try:
            git(clone, "--git-dir", store, "--work-tree", store, "config", "--unset", "core.worktree")
        finally:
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


def test_approved_pair_replays_after_head_advances_and_regenerates_exactly(published, clone, tmp_path):
    record, summary = outputs(published)
    stored = json.loads(record.read_bytes())
    reviewed = stored["signablePayload"]
    assert reviewed["history"]["head"] == APPROVED
    assert run(published, CHAIN)["chain"] == reviewed["chain"]
    approval = tmp_path / "approved.json"
    approval.write_text(json.dumps(stored["approval"]))
    run(published, GENERATOR, "--approval", approval, error="PROOF_LIFECYCLE_APPROVAL_MISSING")
    expected = [record.read_bytes(), summary.read_bytes()]
    try:
        for _ in range(2):
            run(clone, GENERATOR, "--approval", os.path.relpath(approval))
            assert [file.read_bytes() for file in outputs(clone)] == expected
    finally:
        for file in outputs(clone):
            file.unlink(missing_ok=True)


def test_published_pair_cannot_both_disappear(published):
    original = {file: file.read_bytes() for file in outputs(published)}
    try:
        for file in original:
            file.unlink()
        run(published, CHAIN, error=INVALID)
        run(published, GENERATOR, "--print-payload", error=INVALID)
    finally:
        for file, data in original.items():
            file.write_bytes(data)


@pytest.mark.parametrize("file", [ADR, SCHEMA, RECORD_SCHEMA, OUTPUT.with_suffix(".json"), OUTPUT.with_suffix(".md")])
@pytest.mark.parametrize("operation", ["remove", "replace"])
def test_staged_publication_drift(published, tmp_path, monkeypatch, file, operation):
    monkeypatch.setenv("GIT_INDEX_FILE", str(tmp_path / "index"))
    git(published, "read-tree", "HEAD")
    if operation == "remove":
        git(published, "update-index", "--force-remove", "--", file)
    else:
        oid = git(published, "rev-parse", "HEAD:" + str(PROOF))
        git(published, "update-index", "--cacheinfo", "100644", oid, file)
    run(published, CHAIN, error=INVALID)


def test_index_only_successor(clone, monkeypatch, tmp_path):
    monkeypatch.setenv("GIT_INDEX_FILE", str(tmp_path / "index"))
    git(clone, "read-tree", "HEAD")
    oid = git(clone, "rev-parse", "HEAD:" + str(PROOF))
    git(clone, "update-index", "--add", "--cacheinfo", "100644", oid,
        EVIDENCE / "projection-read-store-population-proof-v3.json")
    run(clone, CHAIN, error=INVALID)


def test_staged_identity_diagnostic(clone, monkeypatch, tmp_path):
    monkeypatch.setenv("GIT_INDEX_FILE", str(tmp_path / "index"))
    git(clone, "read-tree", "HEAD")
    amended = json.loads((clone / PROOF).read_bytes())
    amended["runArtifacts"][0]["passed"] = 0
    file = tmp_path / "changed.json"
    file.write_text(json.dumps(amended))
    git(clone, "update-index", "--cacheinfo", "100644", git(clone, "hash-object", "-w", file), PROOF)
    run(clone, HISTORY, error="HISTORICAL_IDENTITY_MISMATCH")


def test_unknown_encoding_is_a_mutation(clone):
    path = clone / EVIDENCE / "projection-read-store-population-proof-v2-gateway.xunit.xml"
    original = path.read_bytes()
    try:
        path.write_bytes(b'<?xml version="1.0" encoding="invalid-encoding"?><assemblies/>')
        run(clone, HISTORY, error="HISTORICAL_PROOF_MUTATED")
    finally:
        path.write_bytes(original)


def test_negative_ancestry_is_distinct_from_unavailable_history(clone, monkeypatch):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import verify_projection_proof_history as history

    with pytest.raises(history.Failure, match=history.MISMATCH):
        history.git(clone, "merge-base", "--is-ancestor", CLOSURE, CANDIDATE)
    with pytest.raises(history.Failure, match=history.MISSING):
        history.git(clone, "merge-base", "--is-ancestor", CLOSURE, "0" * 40)


@pytest.mark.parametrize(("fault", "code"), [
    ("mode", "HISTORICAL_IDENTITY_MISMATCH"),
    ("substitute", "HISTORICAL_IDENTITY_MISMATCH"),
    ("missing", "HISTORICAL_OBJECT_UNRESOLVABLE"),
])
def test_one_historical_blob_fault(clone, monkeypatch, fault, code):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import verify_projection_proof_history as history

    original = history.tree

    def changed(root, commit, *paths):
        entries = original(root, commit, *paths)
        if commit == CANDIDATE:
            item = entries[str(PROOF)]
            if fault == "mode":
                item["mode"] = "100755"
            elif fault == "substitute":
                item["oid"] = entries[str(PROOF.with_suffix(".md"))]["oid"]
            else:
                item["oid"] = "0" * 40
        return entries

    monkeypatch.setattr(history, "tree", changed)
    with pytest.raises(history.Failure, match=code + ": " + str(PROOF)):
        history.verify_history(clone)


@pytest.mark.parametrize("mode", ["100644", "120000"])
def test_actual_modes_and_escaped_paths_in_movement(published, monkeypatch, tmp_path, mode):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import verify_projection_proof_chain as chain
    import verify_projection_proof_history as history

    monkeypatch.setenv("GIT_INDEX_FILE", str(tmp_path / "index"))
    git(published, "read-tree", "HEAD")
    path = "references/Hexalith.Builds"
    oid = git(published, "rev-parse", "HEAD:" + str(PROOF))
    git(published, "update-index", "--cacheinfo", mode, oid, path)
    git(published, "update-index", "--add", "--cacheinfo", "100644", oid, "unrelated-\udcff")
    git(published, "update-index", "--add", "--cacheinfo", "160000", BASE, "references/a|b")
    tree = git(published, "write-tree")
    trees = {CLOSURE: history.tree(published, CLOSURE), tree: history.tree(published, tree)}
    scope = history.links(trees[CLOSURE]).keys() | history.links(trees[tree]).keys()
    delta = history.movement(trees, CLOSURE, tree, scope)
    moved = {row["path"]: row for row in delta["gitlinks"]}
    assert moved[path]["old"] == {"mode": "160000", "oid": git(published, "rev-parse", CLOSURE + ":" + path)}
    assert moved[path]["new"] == {"mode": mode, "oid": oid}
    record = json.loads(outputs(published)[0].read_bytes())
    record["signablePayload"]["history"]["closureToHead"] = delta
    rendered = chain.markdown(record["signablePayload"], record["approval"]).decode()
    assert f"| references/a\\|b | absent | 160000 {BASE} |" in rendered


def test_chain_and_validation_schemas_admit_only_closed_instances(published):
    record = json.loads(outputs(published)[0].read_bytes())
    chain = record["signablePayload"]["chain"]
    schema = json.loads((published / SCHEMA).read_bytes())
    record_schema = json.loads((published / RECORD_SCHEMA).read_bytes())
    for contract in (schema, record_schema):
        Draft202012Validator.check_schema(contract)
    registry = Registry().with_resource(schema["$id"], Resource.from_contents(schema))
    validate_chain = Draft202012Validator(schema, registry=registry)
    validate_record = Draft202012Validator(record_schema, registry=registry)
    validate_chain.validate(chain)
    validate_record.validate(record)
    closure_path = "_bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md"
    closure_sha = hashlib.sha256(subprocess.check_output(
        ["git", "-C", published, "cat-file", "blob", CLOSURE + ":" + closure_path])).hexdigest()
    assert chain["predecessors"] == {**hashes(published), closure_path: closure_sha}
    for fault in ({"currentHeads": [{}]}, {"unexpected": True}, {"predecessors": hashes(published)},
                  {"predecessors": {**chain["predecessors"], closure_path: "0" * 64}}):
        broken = {**chain, **fault}
        assert not validate_chain.is_valid(broken)
        assert not validate_record.is_valid({**record, "signablePayload": {**record["signablePayload"], "chain": broken}})
    assert not validate_record.is_valid({**record, "extra": True})
    assert not validate_record.is_valid({**record, "approval": {**record["approval"], "role": "developer"}})
    assert not validate_record.is_valid({**record, "markdownSha256": "short"})


@pytest.mark.parametrize("fault", ["duplicate", "count", "closure"])
def test_verifier_rejects_rebound_incorrect_history(clone, published, monkeypatch, fault):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import verify_projection_proof_chain as chain

    record = json.loads(outputs(published)[0].read_bytes())
    payload = record["signablePayload"]
    runs = payload["history"]["runs"]
    if fault == "duplicate":
        runs[1]["id"] = runs[0]["id"]
    elif fault == "count":
        runs[0]["passed"], runs[1]["passed"] = runs[1]["passed"], runs[0]["passed"]
    else:
        payload["chain"]["predecessors"] = hashes(clone)
    # Recompute every derivative so stale digests cannot mask a broken replay check.
    record["approval"]["boundSignablePayloadSha256"] = chain.digest(payload)
    rendered = chain.markdown(payload, record["approval"])
    record["markdownSha256"] = hashlib.sha256(rendered).hexdigest()
    machine, human = outputs(clone)
    try:
        machine.write_text(json.dumps(record))
        human.write_bytes(rendered)
        run(clone, CHAIN, error=INVALID)
    finally:
        machine.unlink(missing_ok=True)
        human.unlink(missing_ok=True)


def test_decision_validation_duplicate_keys_and_orphan_markdown(clone, published, monkeypatch):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import verify_projection_proof_chain as chain

    approval = json.loads(outputs(published)[0].read_bytes())["approval"]
    for change in ({"approver": "unknown"}, {"approver": " Test"}, {"decision": "pending"},
                   {"role": "developer"}, {"decidedAtUtc": "2026-02-31T12:00:00Z"},
                   {"decidedAtUtc": "9999-12-31T23:59:59Z"}, {"extra": True}):
        with pytest.raises(chain.Failure, match=INVALID):
            chain.validate_decision(clone, {**approval, **change}, INVALID)
    with pytest.raises(ValueError, match="duplicate JSON key"):
        chain.strict_json(b'{"approval":{"decision":0,"decision":1}}')
    human = outputs(clone)[1]
    try:
        human.write_text("orphan")
        run(clone, CHAIN, error=INVALID)
    finally:
        human.unlink(missing_ok=True)


@pytest.mark.parametrize("fault", ["partial", "adr", "missing", "decision"])
def test_publication_rechecks_inputs_and_rolls_back_its_own_writes(clone, tmp_path, monkeypatch, fault):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import generate_projection_proof_history_validation as generator

    approval = synthetic_decision(clone)
    decision = tmp_path / "decision.json"
    decision.write_text(json.dumps(approval))
    reviewed = generator.payload(clone)
    machine, human = outputs(clone)
    adr = clone / ADR
    original = adr.read_bytes()
    open_file = Path.open

    def intervene(path, mode="r", *args, **kwargs):
        if path == human and mode == "xb":
            assert machine.is_file()
            if fault == "partial":
                raise OSError("second write failed")
            if fault == "adr":
                adr.write_bytes(original + b"\n")
            if fault == "missing":
                machine.unlink()
            if fault == "decision":
                decision.unlink()
        return open_file(path, mode, *args, **kwargs)

    monkeypatch.setattr(Path, "open", intervene)
    try:
        with pytest.raises(OSError if fault == "partial" else generator.Failure):
            generator.publish(clone, reviewed, approval, decision)
        assert not machine.exists() and not human.exists()
    finally:
        adr.write_bytes(original)
        machine.unlink(missing_ok=True)
        human.unlink(missing_ok=True)


def test_relative_approval_must_not_traverse_symlink(clone, monkeypatch, tmp_path):
    path = tmp_path / "decision.json"
    path.write_text(json.dumps(synthetic_decision(clone)))
    directory = tmp_path / "directory"
    directory.mkdir()
    (tmp_path / "link").symlink_to(directory, target_is_directory=True)
    monkeypatch.chdir(tmp_path)
    run(clone, GENERATOR, "--approval", "link/../decision.json", error="PROOF_LIFECYCLE_APPROVAL_MISSING")


def test_quoted_committed_successor_with_no_disk_or_index_entry(published, tmp_path, monkeypatch):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import verify_projection_proof_chain as chain

    # Create a Git tree without changing the branch, checkout or real index.
    with monkeypatch.context() as private:
        private.setenv("GIT_INDEX_FILE", str(tmp_path / "index"))
        git(published, "read-tree", "HEAD")
        name = EVIDENCE / 'projection-read-store-population-proof-v3-"test".json'
        git(published, "update-index", "--add", "--cacheinfo", "100644",
            git(published, "rev-parse", "HEAD:" + str(PROOF)), name)
        snapshot = git(published, "write-tree")
    read_tree = chain.tree
    monkeypatch.setattr(chain, "tree", lambda root, _, *paths: read_tree(root, snapshot, *paths))
    with pytest.raises(chain.Failure, match=INVALID + ": " + name.name):
        chain.check_publication(published)


@pytest.mark.parametrize("source", [ADR, SCHEMA])
def test_missing_generator_input_after_chain_check(clone, source, monkeypatch):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    import generate_projection_proof_history_validation as generator

    original = generator.read

    def missing(path, code="wrong error"):
        if path == clone / source:
            raise generator.Failure(code, path)
        return original(path, code)

    monkeypatch.setattr(generator, "read", missing)
    with pytest.raises(generator.Failure, match=generator.INVALID):
        generator.payload(clone)
