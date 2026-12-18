"""Capture unfiltered review runs from a fresh, mapped checkout. Keep raw evidence local."""

import json
import os
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET
from datetime import datetime, timezone
from uuid import uuid4

from test_conformance_dispositions import ROOT, EVIDENCE, canonical_digest, digest

REPORT = EVIDENCE / "conformance-case-coverage-v1.json"
RUNS = ROOT / ".artifacts" / "conformance-review"
PORTABLE = "Conformance.Portable.Tests"
LANES = ("Server.Tests", "IntegrationTests", "Conformance.Tests", PORTABLE)


def git(*args):
    return subprocess.check_output(["git", "--no-replace-objects", *args], cwd=ROOT)


def candidate():
    # Bind the actual checkout bytes, including new files before commit. Capture
    # inputs and outputs separately so that publishing a report cannot sign itself.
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
    links = {}
    for line in git("ls-tree", "HEAD:references").decode().splitlines():
        entry, path = line.split("\t")
        if entry.startswith("160000 commit "):
            links["references/" + path] = entry.split()[-1]
    assert links and "tests/review/portable/ReviewEvidence.cs" in files
    return {"sourcesSha256": canonical_digest(files), "fileCount": len(files), "gitlinks": links}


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
