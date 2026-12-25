#!/usr/bin/env python3
"""Verify the frozen Story 6.2 proof offline and disclose later committed movement."""

import argparse
import hashlib
import io
import json
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

EVIDENCE = "docs/release-evidence/"
PROOF = EVIDENCE + "projection-read-store-population-proof-v2"
SIDECAR = PROOF + "-binding-resolution.json"
STORY74 = EVIDENCE + "story-7.4-final-record-v2.json"
STORY92 = EVIDENCE + "story-9.2-final-record-v2.json"
PLATFORM = "references/Hexalith.EventStore"
BASE = "29def441408becfbbbdc5c59b9af14a7717cb21f"
PRODUCTION = "856ee997cd35eb1d432fcb288a75a7b5bf3c5b58"
FINAL = "850228fcbd99ea35005fb329100e930d83b222c1"
CANDIDATE = "2971ab79efcf3ef11d4fba7b9139d7cae457a3f9"
CLOSURE = "e480c3f3176cdc3d911baf91eb3e7a8cd38874aa"
EVENTSTORE = "e645901928eed9759e28e1086f23dc96875c3ac3"
PINS = {
    STORY74: "1739a8daf93955fe31050b659151f1d45a8555ff58fe3a130b8a389c049d8290",
    STORY92: "46d2e2df3ca74e1dad7eafa782ac1e294e1eafcd4e43b14177ddf8a411bf0453",
    SIDECAR: "dec9b003f0ffb6550a15494c388548cb34adc3c25e4635e21651f50997638a0a",
}
MISSING = "HISTORICAL_OBJECT_UNRESOLVABLE"
MUTATED = "HISTORICAL_PROOF_MUTATED"
MISMATCH = "HISTORICAL_IDENTITY_MISMATCH"


class Failure(Exception):
    def __init__(self, code, detail):
        super().__init__(f"{code}: {detail}")
        self.code = code


def require(condition, detail, code=MISMATCH):
    if not condition:
        raise Failure(code, detail)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def read(path, code=MUTATED):
    try:
        require(path.is_file() and not path.is_symlink() and path.absolute() == path.resolve(), path, code)
        return path.read_bytes()
    except OSError as exc:
        raise Failure(code, exc) from exc


def git(root, *args, data=None):
    # A deinitialized submodule may retain objects and a stale core.worktree.
    location = ["-C", str(root)]
    if not (root / ".git").exists() and (root / "objects").is_dir():
        location = ["--git-dir", str(root), "--work-tree", str(root)]
    result = subprocess.run(
        ["git", "--no-replace-objects", "--no-lazy-fetch", *location, *args],
        input=data, capture_output=True,
    )
    if result.returncode == 1 and args[:2] == ("merge-base", "--is-ancestor"):
        raise Failure(MISMATCH, f"{args[2]} is not an ancestor of {args[3]}")
    if result.returncode:
        raise Failure(MISSING, f"{root} {args}: {result.stderr.decode(errors='replace').strip()}")
    return result.stdout


def revision(root, name):
    return git(root, "rev-parse", "--verify", name).decode().strip()


def tree(root, commit, *paths):
    entries = {}
    for line in git(root, "ls-tree", "-rz", commit, "--", *paths).split(b"\0"):
        if line:
            header, path = line.decode(errors="surrogateescape").split("\t", 1)
            mode, kind, oid = header.split()
            require(kind == ("commit" if mode == "160000" else "blob"), path)
            entries[path] = {"mode": mode, "oid": oid}
    return entries


def blobs(root, entries, paths):
    """Read raw byte-counted objects, never checkout filters or the worktree."""
    paths = sorted(paths)
    for path in paths:
        require(path in entries and entries[path]["mode"] in ("100644", "100755"), path)
    request = "".join(entries[p]["oid"] + "\n" for p in paths).encode()
    stream = io.BytesIO(git(root, "cat-file", "--batch", data=request))
    result = {}
    for path in paths:
        fields = stream.readline().split()
        require(len(fields) == 3, path, MISSING)
        oid, kind, size = fields
        require(oid.decode() == entries[path]["oid"] and kind == b"blob", path)
        result[path] = stream.read(int(size))
        require(stream.read(1) == b"\n", path, MISSING)
    return result


def links(entries):
    return {path: item for path, item in entries.items() if item["mode"] == "160000"}


def disclosed_path(path):
    require(not path.startswith("/") and not re.search(r"[\\:\x00-\x1f\udc80-\udcff]", path)
            and all(part not in ("", ".", "..") for part in path.split("/")), f"unsafe path {path!r}")
    return path


def movement(trees, start, end, scope=None):
    before, after = trees[start], trees[end]
    relation = {"fromRevision": start, "toRevision": end, "gitlinks": [], "files": []}
    for path in sorted(scope if scope is not None else before.keys() | after.keys()):
        old, new = before.get(path), after.get(path)
        if old != new:
            target = "gitlinks" if any(v and v["mode"] == "160000" for v in (old, new)) else "files"
            relation[target].append({"path": disclosed_path(path), "old": old, "new": new})
    return relation


def unique(rows, key):
    result = {row[key]: row for row in rows}
    require(len(result) == len(rows), f"duplicate {key}")
    return result


def verify_record(root, trees, story):
    for key, commit in (("baseline", BASE), ("recordedCandidate", CANDIDATE), ("closure", CLOSURE)):
        snapshot = story[key]
        require(snapshot["commit"] == commit and snapshot["tree"] == revision(root, commit + "^{tree}"), key)
        expected = [{"path": p, "mode": v["mode"], "commit": v["oid"]} for p, v in links(trees[commit]).items()]
        require(snapshot["gitlinks"] == expected, key + " gitlinks")

    bound = unique(story["boundBlobs"], "path")
    changed = movement(trees, BASE, CANDIDATE)["files"]
    require(len(bound) == 114 and set(bound) == {row["path"] for row in changed}, "bound blob inventory")
    removed = bound.keys() - trees[CANDIDATE].keys()
    require(len(removed) == 5, "removed paths")
    record = story["record"]
    values = {}
    for commit, paths in ((BASE, removed), (CANDIDATE, bound.keys() - removed), (CLOSURE, [record["path"]])):
        for path, data in blobs(root, trees[commit], paths).items():
            item = record if commit == CLOSURE else bound[path]
            entry = trees[commit][path]
            require((item["revision"], item["mode"], item["blob"]) == (commit, entry["mode"], entry["oid"]), path)
            require(sha(data) == item["sha256"], path, MUTATED)
            if commit == CLOSURE:
                require(f"Baseline `{BASE}` → candidate `{CANDIDATE}`".encode() in data, "closure record")
            else:
                values[path] = data

    identities = unique(story["evidenceIdentities"], "subject")
    require(len(identities) == 67, "evidence identity count")
    documents = {}
    for subject, row in identities.items():
        path, pointer = subject.split("#/")
        if path not in documents:
            documents[path] = json.loads(values[path])
        value = documents[path]
        for part in pointer.split("/"):
            value = value[int(part)] if isinstance(value, list) else value[part]
        require(str(value) == row["value"], subject)
    return values, removed


def verify_promotion(proof, trees):
    promotion = proof["eventStorePromotion"]
    gate = promotion["umbrellaMechanicalGate"]
    delta = movement(trees, BASE, PRODUCTION)
    delta["files"] = []  # This gate measures only gitlinks.
    changed = [item["path"] for item in delta["gitlinks"]]
    require(gate["baseline"] == proof["baselineRevision"] == BASE and gate["candidate"] == PRODUCTION, "gate range")
    require(gate["result"] == "pass" and gate["blockers"] == [] and gate["changedGitlinks"] == changed, "gate")
    declared = {PLATFORM, "references/Hexalith.Builds", "references/Hexalith.Tenants"}
    require(unique(gate["declaredScope"], "path").keys() == declared, "promotion declarations")
    require(all(row["requireRemote"] is True for row in gate["declaredScope"]), "remote declarations")
    evaluated = unique(gate["evaluated"], "path")
    require(len(changed) == 7 and evaluated.keys() == set(changed), "promotion gitlinks")
    for path, row in evaluated.items():
        require(row["clean"] is True and row["initialized"] is True, path)
        require(row["remoteAvailable"] is (True if path in declared else None), path)
        require(row["recordedMode"] == "160000" and
                row["recordedGitlink"] == row["head"] == trees[PRODUCTION][path]["oid"], path)
    warnings = unique(gate["warnings"], "path")
    require(warnings.keys() == set(changed) - declared and
            all(w["code"] == "UNDECLARED_GITLINK_CHANGE" for w in warnings.values()), "gate warnings")
    require(promotion["submodule"] == PLATFORM and promotion["remoteContainsCommit"] is True and
            promotion["submoduleWorktreeClean"] is True and
            promotion["requiredGitlinkMode"] == gate["recordedMode"] == "160000" and
            promotion["commit"] == promotion["requiredUmbrellaGitlinkCommit"] == gate["recordedGitlink"]
            == trees[PRODUCTION][PLATFORM]["oid"] == EVENTSTORE, PLATFORM)
    return delta


def verify_sources(root, proof, sidecar, trees, removed):
    source = proof["sourceBoundary"]
    require(sidecar["productionCandidate"] == source["candidate"] == PRODUCTION and
            sidecar["evidenceFinalizationRevision"] == FINAL, SIDECAR)
    require(sidecar["authorityEffect"] == "none" and sidecar["approvalState"] == "not-approved" and
            sidecar["currentReadiness"]["state"] == "blocked", SIDECAR)
    platform = root / PLATFORM
    require(platform.resolve() == platform, PLATFORM, MISSING)
    if not (platform / ".git").exists():
        platform = Path(git(root, "rev-parse", "--path-format=absolute",
                            "--git-path", "modules/" + PLATFORM).decode().strip())
        require(platform.resolve() == platform and (platform / "objects").is_dir(), PLATFORM, MISSING)
    platform_tree = tree(platform, EVENTSTORE)
    delta = proof["eventStorePromotion"]["promotedCapabilityDelta"]
    cap = delta["storyCapabilityCommit"]
    git(platform, "merge-base", "--is-ancestor", delta["previouslyRecordedCommit"], cap)
    git(platform, "merge-base", "--is-ancestor", cap, EVENTSTORE)
    promoted = git(platform, "diff-tree", "--no-commit-id", "--name-only", "-r", cap).decode().splitlines()
    require(delta["currentCommit"] == EVENTSTORE and delta["changedPathCount"] == len(promoted) == 8 and
            delta["promotedCapabilityFilesChanged"] == [p for p in promoted if p.startswith("src/")], "capability")
    production = unique(source["productionBindings"], "path")
    tests = unique(source["testBindings"], "path")
    external = unique(source["platformBindings"], "path")
    amended = {"tests/Hexalith.Conversations.AppHost.Tests/ConversationsAppHostRuntimeBoundaryTest.cs"}
    require(set(source["removedProductionPaths"]) == {p for p in removed if p.startswith("src/")}, "removals")
    require(not (removed & trees[PRODUCTION].keys()), "retired ServiceDefaults files")
    require(production.keys() == {p for p, v in trees[PRODUCTION].items()
                                  if p.startswith("src/") and trees[BASE].get(p) != v}, "production inventory")
    require(external.keys() == {PLATFORM + "/" + p for p in promoted}, "EventStore inventory")
    expected = [
        ("productionBindings", production, set(production), PRODUCTION, 24),
        ("testBindings", tests, tests.keys() - amended, PRODUCTION, 16),
        ("testBindings", tests, amended, FINAL, 1),
        ("platformBindings", external, set(external), EVENTSTORE, 8),
    ]
    for item, (section, bindings, paths, commit, count) in zip(sidecar["bindingRevisionSets"], expected, strict=True):
        repository = PLATFORM if commit == EVENTSTORE else "."
        require(item["bindingSection"] == "sourceBoundary." + section and item["mode"] == "100644" and
                item["revision"] == commit and item["repository"] == repository and
                set(item["paths"]) == paths and len(item["paths"]) == len(paths) == count, section)
        entries = platform_tree if commit == EVENTSTORE else trees[commit]
        prefix = PLATFORM + "/" if commit == EVENTSTORE else ""
        files = blobs(platform if commit == EVENTSTORE else root, entries, [p.removeprefix(prefix) for p in paths])
        for path, content in files.items():
            require(entries[path]["mode"] == "100644", path)
            require(sha(content) == bindings[prefix + path]["sha256"], path, MUTATED)


def verify_runs(proof, values):
    expected = {"deterministic-dispatch": 27, "gateway-boundary": 2, "population-boundary": 2}
    artifacts = unique(proof["runArtifacts"], "id")
    require(artifacts.keys() == expected.keys(), "run inventory")
    cases, runs = {}, []
    for key, count in expected.items():
        run = artifacts[key]
        data = values[run["path"]]
        require(sha(data) == run["sha256"], key, MUTATED)
        assemblies = ET.fromstring(data).findall(".//assembly")
        require(len(assemblies) == 1, key)
        assembly = assemblies[0]
        tests = assembly.findall(".//test")
        require(assembly.get("total") == assembly.get("passed") == str(count) and
                all(assembly.get(f) == "0" for f in ("failed", "skipped", "errors", "not-run")), key)
        require((run["passed"], run["failed"], run["skipped"]) == (count, 0, 0), key)
        cases[key] = {test.get("name") for test in tests}
        require(len(cases[key]) == len(tests) == count and
                all(t.get("result") == "Pass" and t.get("name", "").strip() for t in tests), key)
        runs.append({k: v for k, v in run.items() if k != "path"})
    for row in proof["dispatchEvidence"] + proof["gatewayBoundaryEvidence"]["scenarios"]:
        require(row["testCase"] in cases.get(row["runArtifactId"], ()), row["scenario"])
    return runs


def strip_hashes(value):
    if isinstance(value, dict):
        return {key: strip_hashes(item) for key, item in value.items() if key != "sha256"}
    if isinstance(value, list):
        return [strip_hashes(item) for item in value]
    return value


def difference(path, original, changed):
    """Classify a rejected file. Never resolve a reference from changed data."""
    try:
        if path.endswith(".json"):
            expected, actual = json.loads(original), json.loads(changed)
            if expected.keys().isdisjoint(actual.keys()):
                return MUTATED  # Replacement by a different kind of document.
            for key in ("runArtifacts", "bindingRevisionSets", "eventStorePromotion", "sourceBoundary",
                        "dispatchEvidence", "gatewayBoundaryEvidence", "historicalVerification",
                        "productionCandidate", "evidenceFinalizationRevision", "baselineRevision", "candidate"):
                if strip_hashes(expected.get(key)) != strip_hashes(actual.get(key)):
                    return MISMATCH
        if path.endswith(".xml"):
            def run_identity(content):
                return [(item.tag, item.attrib) for item in ET.fromstring(content).iter()
                        if item.tag in ("assembly", "test")]

            if run_identity(original) != run_identity(changed):
                return MISMATCH
    except (ValueError, AttributeError, ET.ParseError, LookupError):
        pass
    return MUTATED


def index_entries(root, paths, code=MISMATCH):
    index = {}
    for entry in git(root, "ls-files", "--stage", "-z", "--", *paths).split(b"\0"):
        if entry:
            header, path = entry.decode(errors="surrogateescape").split("\t", 1)
            mode, oid, stage = header.split()
            require(stage == "0" and path not in index, path, code)
            index[path] = {"mode": mode, "oid": oid}
    return index


def verify_frozen(root, head, frozen):
    index = index_entries(root, frozen)
    require(index.keys() == frozen.keys(), "missing frozen index entry")
    committed = blobs(root, head, frozen)
    for path, original in frozen.items():
        require(index[path]["mode"] == head[path]["mode"] == "100644", path)
        if index[path]["oid"] != head[path]["oid"]:
            staged = git(root, "cat-file", "blob", index[path]["oid"])
            raise Failure(difference(path, original, staged), f"staged changes to {path}")
        local = read(root / path)
        require(not (root / path).stat().st_mode & 0o111, path)
        for data in (committed[path], local):
            if original != data:
                raise Failure(difference(path, original, data), path)


def verify_history(root, head=None):
    require(root.is_dir() and (root / ".git").exists(), root, MISSING)
    head = head or revision(root, "HEAD")
    commits = (BASE, PRODUCTION, FINAL, CANDIDATE, CLOSURE, head)
    trees = {commit: tree(root, commit) for commit in commits}
    for before, after in zip(commits, commits[1:]):
        git(root, "merge-base", "--is-ancestor", before, after)

    # Read trusted copies first. Never use a path or revision supplied by a modified file.
    frozen = {}
    for path, commit in (
        (STORY74, "73f3231fa3bea271071eb9fb148062746c2cd5e4"),
        (STORY92, "62b337729ac27087b073015f99339041d07c8f45"),
        (SIDECAR, "5ad5d3c0fb57c6ce5f5bbd4567ae9b5a5397e60d"),
    ):
        frozen[path] = git(root, "cat-file", "blob", f"{commit}:{path}")
        require(sha(frozen[path]) == PINS[path], path, MUTATED)
        if path != SIDECAR:
            record = json.loads(frozen[path])
            md = path.removesuffix(".json") + ".md"
            frozen[md] = git(root, "cat-file", "blob", f"{commit}:{md}")
            require(sha(frozen[md]) == record["renderedMarkdownSha256"], md, MUTATED)

    records = json.loads(frozen[STORY74])["historicalVerification"]["records"]
    story = unique(records, "storyId")["6.2"]
    values, removed = verify_record(root, trees, story)
    sidecar = json.loads(frozen[SIDECAR])
    proof = json.loads(values[PROOF + ".json"])
    require(sidecar["proof"] == {"path": PROOF + ".json", "sha256": sha(values[PROOF + ".json"])}, SIDECAR)
    require(proof["result"] == "pass" and proof["story"] == "6.2", PROOF)
    for key in ("baseline", "post"):
        item = proof["performanceEvidence"][key]
        require(sha(values[item["path"]]) == item["sha256"], key, MUTATED)
    for path, data in values.items():
        if path.startswith(PROOF):
            frozen[path] = data
            require(trees[FINAL][path] == trees[CANDIDATE][path] == trees[CLOSURE][path], path)

    signed = unique(proof["immutableSignedV1Bindings"], "path")
    require(len(signed) == 4, "signed inventory")
    for path in list(signed):
        if path.endswith(".json"):
            signed.setdefault(path.removesuffix(".json") + ".md", None)
    for path, data in blobs(root, trees[BASE], signed).items():
        if signed[path]:
            require(sha(data) == signed[path]["sha256"], path, MUTATED)
        require(trees[BASE][path] == trees[PRODUCTION][path] == trees[CLOSURE][path], path)
        frozen[path] = data
    verify_frozen(root, trees[head], frozen)
    promotion = verify_promotion(proof, trees)
    verify_sources(root, proof, sidecar, trees, removed)
    runs = verify_runs(proof, values)
    closure = movement(trees, CANDIDATE, CLOSURE)
    require(len(closure["gitlinks"]) == 7, "closure gitlinks")

    scope = sorted(values.keys() | frozen.keys() | links(trees[CLOSURE]).keys() | links(trees[head]).keys())
    history = {
        "result": "PASS", "authorityEffect": "none", "currentReadiness": "blocked",
        "head": head, "headTree": revision(root, head + "^{tree}"),
        "productionCandidate": PRODUCTION, "finalizationRevision": FINAL, "eventStoreCommit": EVENTSTORE,
        "verified": {"boundBlobs": len(values), "evidenceIdentities": len(story["evidenceIdentities"]),
                     "production": 24, "testsAtProduction": 16, "testsAtFinalization": 1,
                     "eventStore": 8, "removed": len(removed), "signedV1": 4},
        "runs": runs, "promotion": promotion, "productionToClosure": movement(trees, PRODUCTION, CLOSURE),
        "candidateToClosure": closure, "closureToHead": movement(trees, CLOSURE, head, scope),
        "inventory": [{"path": disclosed_path(p), "identity": trees[head].get(p)} for p in scope],
    }
    predecessors = {p: sha(data) for p, data in frozen.items()}
    predecessors[story["record"]["path"]] = story["record"]["sha256"]
    return history, predecessors


def command(run, configure=None, error_code=MISMATCH):
    parser = argparse.ArgumentParser(description=run.__doc__)
    parser.add_argument("--repository", type=Path, default=Path("."))
    if configure:
        configure(parser)
    args = parser.parse_args()
    try:
        args.repository = args.repository.resolve()
        print(json.dumps(run(args), indent=2, sort_keys=True, ensure_ascii=False))
        return 0
    except Failure as exc:
        print(exc, file=sys.stderr)
        return 2 if exc.code == MISSING else 1
    except (OSError, KeyError, ValueError, ET.ParseError) as exc:
        print(f"{error_code}: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(command(lambda args: verify_history(args.repository)[0]))
