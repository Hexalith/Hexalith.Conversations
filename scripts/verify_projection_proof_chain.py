#!/usr/bin/env python3
"""Check the closed predecessor contract without creating a chain head."""

import json
import os
import re
import sys
from datetime import datetime, timezone
from pathlib import Path

from verify_projection_proof_history import (
    EVIDENCE, PROOF, SIDECAR, Failure, command, git, index_entries, read, require, sha, tree, verify_history,
)

ADR = "docs/adrs/0004-projection-proof-supersession-lifecycle.md"
SCHEMA = EVIDENCE + "projection-proof-chain-v1.schema.json"
SCHEMA_SHA256 = "a97a5576275446cc60d55cad46b9dc6627f09aa8438f39d86c7bf88a02b3bdbe"
OUTPUT = EVIDENCE + "projection-proof-history-validation-v1"
RECORD_SCHEMA = OUTPUT + ".schema.json"
RECORD_SHA256 = "d6b7b4685ac31164b338c948f0940d964e8376860b73ecf64d9e3f79340e468c"
VERSION = "hexalith.conversations.projection-proof-history-validation.v1"
INVALID = "PROOF_CHAIN_SCHEMA_INVALID"
FROZEN_V2 = {
    PROOF + ".json", PROOF + ".md", SIDECAR,
    PROOF + "-deterministic.xunit.xml", PROOF + "-gateway.xunit.xml", PROOF + "-population.xunit.xml",
}


def strict_json(data):
    def pairs(items):
        result = dict(items)
        if len(result) != len(items):
            raise ValueError("duplicate JSON key")
        return result

    return json.loads(data.decode("utf-8"), object_pairs_hook=pairs)


def digest(data):
    return sha(json.dumps(data, sort_keys=True, ensure_ascii=False, separators=(",", ":")).encode())


def validate_decision(root, approval, code):
    try:
        expected = {
            "decision": "approved",
            "role": "release-owner",
            "approver": approval["approver"],
            "decidedAtUtc": approval["decidedAtUtc"],
            "boundAdrSha256": sha(read(root / ADR, code)),
            "boundChainSchemaSha256": sha(read(root / SCHEMA, code)),
            "boundSignablePayloadSha256": approval["boundSignablePayloadSha256"],
        }
        require(approval == expected, "decision or reviewed digests differ", code)
        name = approval["approver"]
        require(isinstance(name, str) and name.isprintable() and name == name.strip() and
                any(c.isalpha() for c in name) and
                name.casefold() not in {"unknown", "pending", "tbd", "release-owner", "release owner"},
                "named release owner required", code)
        instant = approval["decidedAtUtc"]
        require(re.fullmatch(r"\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z", instant) and
                datetime.fromisoformat(instant) <= datetime.now(timezone.utc), "decision time", code)
        return approval
    except (ValueError, KeyError, TypeError) as exc:
        raise Failure(code, "invalid decision") from exc


def identity(item):
    return f"{item['mode']} {item['oid']}" if item else "absent"


def markdown(reviewed, approval):
    history = reviewed["history"]
    lines = [
        "# Historical projection proof validation — Checkpoint A", "",
        "Historical PASS. Zero current heads. Current readiness remains blocked.",
        "This decision grants no release authority, waiver or hold lift.", "",
        f"Release owner {approval['approver']} approved the lifecycle on {approval['decidedAtUtc']}.", "",
        f"- ADR 0004 SHA-256 {reviewed['adrSha256']}",
        f"- Chain schema SHA-256 {reviewed['chainSchemaSha256']}",
        f"- Validation schema SHA-256 {reviewed['historySchemaSha256']}",
        f"- Reviewed payload SHA-256 {digest(reviewed)}",
        f"- Committed HEAD {history['head']}",
        f"- Committed tree {history['headTree']}", "",
        "## Historical verification", "",
        f"Production {history['productionCandidate']} supplied 24 production and 16 test files.",
        f"Finalization {history['finalizationRevision']} supplied the amended test.",
        f"EventStore {history['eventStoreCommit']} supplied eight files.",
        "Story 6.2 resolved 114 bound blobs, five removed paths, 67 evidence identities and four signed v1 bindings.",
        "The original promotion recorded zero blockers and four undeclared-gitlink warnings.", "",
        "| Run | Passed | Failed | Skipped |", "| --- | ---: | ---: | ---: |",
    ]
    for row in history["runs"]:
        lines.append(f"| {row['id']} | {row['passed']} | {row['failed']} | {row['skipped']} |")
    lines += ["", "## Immutable predecessors", "", "| Path | SHA-256 |", "| --- | --- |"]
    for path, value in sorted(reviewed["chain"]["predecessors"].items()):
        lines.append(f"| {path} | {value} |")
    for section, title in (
        ("promotion", "Promotion gitlinks"),
        ("productionToClosure", "Production to closure"),
        ("candidateToClosure", "Story candidate to closure"),
        ("closureToHead", "Closure to committed HEAD within the historical inventory"),
    ):
        delta = history[section]
        lines += ["", "## " + title, "", f"{delta['fromRevision']} → {delta['toRevision']}", "",
                  "| Path | Old mode and object | New mode and object |", "| --- | --- | --- |"]
        for item in delta["gitlinks"] + delta["files"]:
            path = item["path"].replace("|", r"\|")
            lines.append(f"| {path} | {identity(item['old'])} | {identity(item['new'])} |")
    return ("\n".join(lines) + "\n").encode()


def verify_stored(root, stored, history):
    reviewed = stored["signablePayload"]
    approval = validate_decision(root, stored["approval"], INVALID)
    require(stored["schemaVersion"] == VERSION
            and reviewed["adrSha256"] == approval["boundAdrSha256"]
            and reviewed["chainSchemaSha256"] == approval["boundChainSchemaSha256"]
            and reviewed["historySchemaSha256"] == RECORD_SHA256 == sha(read(root / RECORD_SCHEMA, INVALID))
            and digest(reviewed) == approval["boundSignablePayloadSha256"], "stored review bindings", INVALID)
    # Publication itself advances HEAD. Replay the approved inventory at its own commit.
    head = reviewed["history"]["head"]
    require(re.fullmatch(r"[a-f0-9]{40}", head), "reviewed revision", INVALID)
    if head != history["head"]:
        history, _ = verify_history(root, head)
    require(digest(reviewed["history"]) == digest(history), "stored history", INVALID)
    md = read(root / (OUTPUT + ".md"), INVALID)
    require(sha(md) == stored["markdownSha256"] and md == markdown(reviewed, approval),
            "stored Markdown", INVALID)


def check_publication(root):
    """Include committed and staged names even when the working file is gone."""
    paths = (ADR, EVIDENCE)
    head = tree(root, "HEAD", *paths)
    index = index_entries(root, paths, INVALID)

    def unreadable(error):
        raise Failure(INVALID, error)

    names = head.keys() | index.keys()
    for folder, directories, files in os.walk(root / EVIDENCE, onerror=unreadable):
        prefix = Path(folder).relative_to(root).as_posix()
        names.update(f"{prefix}/{name}" for name in directories + files)
    for path in sorted(names):
        if path.startswith(EVIDENCE) and re.search(
            r"/projection-(?:read-store-population-proof-v\d+|proof-(?:chain|head|current))", path
        ):
            require(path == SCHEMA or path in FROZEN_V2, path.removeprefix(EVIDENCE), INVALID)

    pair = {OUTPUT + ".json", OUTPUT + ".md"}
    inputs = (ADR, SCHEMA, RECORD_SCHEMA)
    if not pair.intersection(head):
        # A committed deletion must not reopen the pre-publication workflow.
        require(not git(root, "rev-list", "-1", "HEAD", "--", *sorted(pair)),
                "previously published validation missing", INVALID)
    for entries in (head, index):
        if pair.intersection(entries):
            require(pair.issubset(entries), "incomplete publication", INVALID)
    if pair.intersection(head) or pair.intersection(index):
        for path in inputs:
            require(path in head and path in index, f"untracked publication input {path}", INVALID)
    for path in (*inputs, *sorted(pair)):
        if path in head:
            require(index.get(path) == head[path], f"staged changes to {path}", INVALID)
        if path in index:
            local = read(root / path, INVALID)
            require(index[path]["mode"] == "100644" and not (root / path).stat().st_mode & 0o111
                    and git(root, "cat-file", "blob", index[path]["oid"]) == local, path, INVALID)


def verify_chain(root, predecessors, history=None):
    # Check every keyword, including nested definitions. Only the reviewed closed
    # schema is admitted. No general JSON Schema interpreter or network resolver.
    schema = read(root / SCHEMA, INVALID)
    require(sha(schema) == SCHEMA_SHA256, SCHEMA, INVALID)
    contract = strict_json(schema)
    pins = contract["$defs"]["predecessors"]
    require(set(pins["required"]) == predecessors.keys() and
            pins["properties"] == {p: {"const": digest} for p, digest in predecessors.items()},
            "incomplete predecessor set", INVALID)
    chain = {"schemaVersion": "projection-proof-chain-v1", "checkpoint": "A",
             "predecessors": predecessors, "currentHeads": []}
    require(contract["properties"]["currentHeads"]["maxItems"] == 0, "active head allowed", INVALID)
    adr = read(root / ADR, INVALID)
    require(b"ADR 0004" in adr and b"zero current heads" in adr and SCHEMA.split("/")[-1].encode() in adr,
            ADR, INVALID)

    check_publication(root)
    record = root / (OUTPUT + ".json")
    if history is not None and not record.exists():
        md = root / (OUTPUT + ".md")
        require(not md.exists() and not md.is_symlink(), "missing validation record", INVALID)
    if record.exists() or record.is_symlink():
        try:
            stored = strict_json(read(record, INVALID))
            require(set(stored) == {"schemaVersion", "signablePayload", "approval", "markdownSha256"},
                    "stored record", INVALID)
            reviewed = stored["signablePayload"]
            require(set(reviewed) == {"adrSha256", "chainSchemaSha256", "historySchemaSha256", "chain", "history"}
                    and reviewed["chain"] == chain, "stored chain", INVALID)
            if history is not None:
                verify_stored(root, stored, history)
        except (ValueError, KeyError, TypeError) as exc:
            raise Failure(INVALID, record) from exc
    return chain


def run(args):
    """Check that Checkpoint A retains all predecessors and has no current head."""
    history, predecessors = verify_history(args.repository)
    return {"result": "PASS", "chain": verify_chain(args.repository, predecessors, history)}


if __name__ == "__main__":
    sys.exit(command(run, lambda p: p.add_argument("--no-current-head", required=True, action="store_true"), INVALID))
