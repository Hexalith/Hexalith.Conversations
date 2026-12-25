#!/usr/bin/env python3
"""Publish a reproducible Checkpoint A record only after explicit release-owner review."""

import json
import os
import sys
from contextlib import ExitStack, suppress
from pathlib import Path

from verify_projection_proof_chain import (
    ADR, OUTPUT, RECORD_SCHEMA, RECORD_SHA256, SCHEMA, VERSION,
    digest, markdown, strict_json, validate_decision, verify_chain,
)
from verify_projection_proof_history import Failure, command, read, require, revision, sha, verify_history

MISSING = "PROOF_LIFECYCLE_APPROVAL_MISSING"
INVALID = "PROOF_HISTORY_VALIDATION_INVALID"


def payload(root):
    history, predecessors = verify_history(root)
    chain = verify_chain(root, predecessors)
    schema = read(root / RECORD_SCHEMA, INVALID)
    require(sha(schema) == RECORD_SHA256, RECORD_SCHEMA, INVALID)
    return {
        "adrSha256": sha(read(root / ADR, INVALID)),
        "chainSchemaSha256": sha(read(root / SCHEMA, INVALID)),
        "historySchemaSha256": sha(schema),
        "chain": chain,
        "history": history,
    }


def decision(root, path):
    require(path is not None, "supply the reviewed decision with --approval FILE", MISSING)
    try:
        # Check the literal components before normalizing parent traversals.
        require(path.is_file() and not any(parent.is_symlink() for parent in path.parents), path, MISSING)
        return validate_decision(root, strict_json(read(Path(os.path.abspath(path)), MISSING)), MISSING)
    except ValueError as exc:
        raise Failure(MISSING, "invalid decision") from exc


def remove_created(path, original):
    """Keep replacements and tolerate another writer already removing this file."""
    with suppress(FileNotFoundError):
        if os.path.samestat(original, path.lstat()):
            path.unlink(missing_ok=True)


def publish(root, reviewed, approval, approval_path=None):
    md = markdown(reviewed, approval)
    record = {"schemaVersion": VERSION, "signablePayload": reviewed, "approval": approval, "markdownSha256": sha(md)}
    outputs = {
        root / (OUTPUT + ".json"): (json.dumps(record, sort_keys=True, ensure_ascii=False, indent=2) + "\n").encode(),
        root / (OUTPUT + ".md"): md,
    }
    for path, data in outputs.items():
        require(path.resolve() == path and not path.is_symlink(), path, INVALID)
        if path.exists():
            require(read(path, INVALID) == data, f"conflicting output {path}", INVALID)
    require(revision(root, "HEAD") == reviewed["history"]["head"], "HEAD changed", MISSING)
    with ExitStack() as rollback:
        for path, data in outputs.items():
            if not path.exists():
                with path.open("xb") as stream:
                    rollback.callback(remove_created, path, os.fstat(stream.fileno()))
                    stream.write(data)
        require(digest(payload(root)) == digest(reviewed), "review inputs changed", MISSING)
        if approval_path is not None:
            require(decision(root, approval_path) == approval, "decision changed", MISSING)
        for path, data in outputs.items():
            require(read(path, INVALID) == data, path, INVALID)
        require(revision(root, "HEAD") == reviewed["history"]["head"], "HEAD changed", MISSING)
        rollback.pop_all()
    return {path.name: sha(data) for path, data in outputs.items()}


def configure(parser):
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--approval", type=Path)
    group.add_argument("--print-payload", action="store_true", help="print review inputs without writing either file")


def run(args):
    """Check inputs and publish the owner-approved validation pair."""
    if args.print_payload:
        reviewed = payload(args.repository)
        return {"signablePayload": reviewed, "signablePayloadSha256": digest(reviewed)}
    approval = decision(args.repository, args.approval)
    reviewed = payload(args.repository)
    require(approval["boundSignablePayloadSha256"] == digest(reviewed)
            and approval["boundAdrSha256"] == reviewed["adrSha256"]
            and approval["boundChainSchemaSha256"] == reviewed["chainSchemaSha256"],
            "stale review payload", MISSING)
    return publish(args.repository, reviewed, approval, args.approval)


if __name__ == "__main__":
    sys.exit(command(run, configure, INVALID))
