"""Capture unfiltered review runs from a fresh, mapped checkout. Keep raw evidence local."""

import json
import os
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET
from datetime import datetime, timezone
from pathlib import Path
from uuid import uuid4

from test_conformance_dispositions import ROOT, EVIDENCE, canonical_digest, digest, read_json

REPORT = EVIDENCE / "conformance-case-coverage-v1.json"
RUNS = ROOT / ".artifacts" / "conformance-review"
PORTABLE = "Conformance.Portable.Tests"
LANES = ("Server.Tests", "IntegrationTests", "Conformance.Tests", PORTABLE)


def git(*args):
    return subprocess.check_output(["git", "--no-replace-objects", *args], cwd=ROOT)


def gitlinks(revision):
    links = {}
    for line in git("ls-tree", revision + ":references").decode().splitlines():
        entry, path = line.split("\t")
        if entry.startswith("160000 commit "):
            links["references/" + path] = entry.split()[-1]
    assert links
    return links


def check_archived_paths(root):
    manifest = EVIDENCE / "success-metric-report-and-attestation-v1.json"
    assert digest(manifest.read_bytes()) == "062ca0c7bc94279007077bda59eae867d21c12da2ffc0b59a0f389b99067e0fe"
    for item in read_json(manifest)["sourceArtifacts"]:
        name = item["path"]
        if name == "_bmad-output/planning-artifacts/prd.md" or name.startswith("_bmad-output/implementation-artifacts/"):
            path = root / name
            assert not path.exists() and not path.is_symlink() and path.resolve() == path, name


def verify_mapping(path, expected, configuration, root):
    assert path.is_file() and not path.is_symlink()
    mapping = read_json(path)
    assert list(mapping) == ["Mode", "Root", "ActiveModule", "Entries", "HasGit", "PlatformIdentity",
                             "IdentityFindings", "ContentHash"]
    assert configuration in {"Debug", "Release"}
    assert mapping["Mode"] == ("source" if configuration == "Debug" else "package")
    assert mapping["Root"] == str(root) and mapping["ActiveModule"] == "Hexalith.Conversations"
    assert mapping["ContentHash"] == expected
    # Builds 6.21 SourceMapping.HashPayload uses compact System.Text.Json bytes.
    # Retain the producer's escaped strings (including \u003C in HXW011) verbatim.
    compact = re.sub(rb'"(?:\\.|[^"\\])*"|\s+', lambda m: m[0] if m[0].startswith(b'"') else b'', path.read_bytes())
    payload, suffix = compact.rsplit(b',"ContentHash":', 1)
    assert suffix == b'"' + expected.encode("ascii") + b'"}'
    assert digest(payload + b"}") == expected


def candidate():
    # Bind the actual checkout bytes, including new files before commit. Capture
    # inputs and outputs separately so that publishing a report cannot sign itself.
    check_archived_paths(ROOT)
    paths = git("ls-files", "-z", "--cached", "--others", "--exclude-standard", "--",
                "src", "tests", "scripts", "docs/release-evidence", "docs/domain-module-authoring-template.md",
                "_bmad-output/archive/conversations-product-contract-2026-05-31.md",
                "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md",
                "_bmad-output/test-artifacts/trace/*epic-conversations--e9*", "module/hexalith.module-manifest.v2.json",
                "Directory.*", "global.json", "Hexalith.Conversations.slnx", ".config/dotnet-tools.json",
                ".github/hexalith-ci.json", "NuGet.config", "pyproject.toml", "uv.lock")
    files = {}
    outputs = {"", REPORT.relative_to(ROOT).as_posix()}
    for name in sorted(set(paths.decode().split("\0")) - outputs):
        path = ROOT / name
        assert path.is_file() and not path.is_symlink() and path.resolve() == path, name
        files[name] = digest(path.read_bytes())
    assert "tests/review/portable/ReviewEvidence.cs" in files
    return {"sourcesSha256": canonical_digest(files), "fileCount": len(files), "gitlinks": gitlinks("HEAD")}


def now():
    return datetime.now(timezone.utc).isoformat()


def check_dependencies(source):
    for module, revision in source["gitlinks"].items():
        assert git("-C", module, "rev-parse", "HEAD").decode().strip() == revision, module
        assert not git("-C", module, "status", "--porcelain", "--ignore-submodules=all"), module


def capture():
    if sys.flags.optimize:
        raise RuntimeError("Review assertions must be active")
    configuration = os.environ["Configuration"]
    assert configuration in {"Debug", "Release"}
    mapping = os.environ["HEXALITH_SOURCE_MAPPING_HASH"]
    assert mapping
    base = git("rev-parse", "HEAD").decode().strip()
    source = candidate()
    check_dependencies(source)
    identity = canonical_digest(source)
    directory = RUNS / str(uuid4())
    directory.mkdir(parents=True)
    mapping_path = Path(os.environ["CustomBeforeDirectoryBuildProps"]).with_name("mapping.json")
    verify_mapping(mapping_path, mapping, configuration, ROOT)
    shutil.copyfile(mapping_path, directory / "mapping.json")
    print("Review evidence", directory, flush=True)
    runs = {}
    for lane in LANES:
        project = "Hexalith.Conversations." + lane
        build = ["dotnet", "build", "tests/" + project, "--no-restore", "-m:1", "--no-incremental"]
        if lane == PORTABLE:
            build.append("-p:ConformanceEvidenceReview=true")
            (directory / "support.json").write_text(json.dumps(runs))
        dll = ROOT / "tests" / project / "bin" / configuration / "net11.0" / (project + ".dll")
        with (directory / (lane + ".build.log")).open("wb") as stream:
            subprocess.run(build, cwd=ROOT, check=True, stdout=stream, stderr=subprocess.STDOUT)
        assembly = digest(dll.read_bytes())
        shutil.copyfile(dll, directory / dll.name)
        receipt = directory / (lane + ".trx")
        started = now()
        print("Executing", lane, started, flush=True)
        with (directory / (lane + ".log")).open("wb") as stream:
            run = subprocess.run(["dotnet", str(dll), "-failSkips", "-trx", str(receipt)], cwd=ROOT,
                                 env=dict(os.environ, CONFORMANCE_REVIEW_DIRECTORY=str(directory),
                                          CONFORMANCE_CANDIDATE_SHA256=identity),
                                 stdout=stream, stderr=subprocess.STDOUT)
        finished = now()
        assert digest(dll.read_bytes()) == assembly and candidate() == source
        verify_mapping(mapping_path, mapping, configuration, ROOT)
        check_dependencies(source)
        runs[lane] = {
            "candidateSha256": identity, "assemblySha256": assembly, "codeBase": str(dll),
            "receiptSha256": digest(receipt.read_bytes()), "runId": ET.parse(receipt).getroot().attrib["id"],
            "started": started, "finished": finished, "exitCode": run.returncode,
        }
        print("Finished", lane, run.returncode, flush=True)
    record = {"baselineRevision": base, "source": source, "configuration": configuration, "mappingSha256": mapping, "runs": runs}
    (directory / "capture.json").write_text(json.dumps(record, indent=2) + "\n")
    return directory
