"""Capture unfiltered review runs from a fresh, mapped checkout. Keep raw evidence local."""

import json
import os
import re
import shutil
import subprocess
import xml.etree.ElementTree as ET
from datetime import datetime, timezone
from pathlib import Path
from tempfile import TemporaryDirectory
from uuid import uuid4

from test_conformance_dispositions import ROOT, EVIDENCE, canonical_digest, digest, git, regular_bytes, unique_keys

# Preserve accepted v1, v2, and v3 coverage reports. Only a future v4 successor is generated here.
ACCEPTED_REPORT = EVIDENCE / "conformance-case-coverage-v1.json"
ACCEPTED_REPORT_SHA256 = "3ae293af4cbf892f00be9f7045a34fb436dbbd33444254eb65295f23035e17ec"
ACCEPTED_REPORT_V2 = EVIDENCE / "conformance-case-coverage-v2.json"
ACCEPTED_REPORT_V2_SHA256 = "a275264b60751c52180b3820ed2bbf0ff0a63da5ffb161cf9b0e3538da98ee03"
ACCEPTED_REPORT_V3 = EVIDENCE / "conformance-case-coverage-v3.json"
ACCEPTED_REPORT_V3_SHA256 = "69920b23a1ea8ae7d942bf3bdfa811eded66625f947763b65bb874c7ab378261"
ACCEPTED_REPORTS = (
    (ACCEPTED_REPORT, ACCEPTED_REPORT_SHA256, "v1"),
    (ACCEPTED_REPORT_V2, ACCEPTED_REPORT_V2_SHA256, "v2"),
    (ACCEPTED_REPORT_V3, ACCEPTED_REPORT_V3_SHA256, "v3"),
)
REPORT = EVIDENCE / "conformance-case-coverage-v4.json"
CLOSURE_RECORD = EVIDENCE / "story-9.8-a1-closure-record-v1.json"
APPROVAL_RECORD = EVIDENCE / "story-9.8-a1-quality-approval-v1.json"
RUNS = ROOT / ".artifacts" / "conformance-review"
PORTABLE = "Conformance.Portable.Tests"
LANES = ("Server.Tests", "IntegrationTests", "Conformance.Tests", PORTABLE)
SOURCE_PATHS = (
    "src", "tests", "scripts", "docs/release-evidence", "docs/domain-module-authoring-template.md",
    "_bmad-output/archive/conversations-product-contract-2026-05-31.md",
    "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md",
    "_bmad-output/test-artifacts/trace/*epic-conversations--e9*", "module/hexalith.module-manifest.v2.json",
    "Directory.*", "global.json", "Hexalith.Conversations.slnx", ".config/dotnet-tools.json",
    ".github/hexalith-ci.json", "NuGet.config", "pyproject.toml", "uv.lock",
    ".gitignore", ".gitattributes", ".gitmodules",
    ":(exclude)" + REPORT.relative_to(ROOT).as_posix(),
    ":(exclude)" + CLOSURE_RECORD.relative_to(ROOT).as_posix(),
    ":(exclude)" + APPROVAL_RECORD.relative_to(ROOT).as_posix(),
)


def gitlinks(revision):
    links = {}
    for row in git("ls-tree", "-z", revision + ":references").decode().rstrip("\0").split("\0"):
        entry, path = row.split("\t", 1)
        if entry.startswith("160000 commit "):
            links["references/" + path] = entry.split()[-1]
    assert links
    return links


FROZEN_ONLY_PATHS = (
    "_bmad/scripts/generate_preservation_traceability_manifest_v3_rc2.py",
    "_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/prd.md",
    "_bmad/scripts/generate_ux_preservation_disposition.py",
    "_bmad/scripts/generate_story_record.py",
    "_bmad-output/planning-artifacts/v9/story-contracts/8.1.json",
    "_bmad-output/planning-artifacts/v9-authority-bundle-v1.json",
    "_bmad-output/implementation-artifacts/spec-8-1-generate-the-versioned-ux-disposition-contract.md",
    "_bmad-output/planning-artifacts/ux-requirement-map.md",
    "_bmad-output/planning-artifacts/ux-design-specification.md",
    "_bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md",
)


def check_archived_paths(root):
    data = regular_bytes(EVIDENCE / "success-metric-report-and-attestation-v1.json")
    assert digest(data) == "062ca0c7bc94279007077bda59eae867d21c12da2ffc0b59a0f389b99067e0fe"
    archived = [
        item["path"]
        for item in json.loads(data)["sourceArtifacts"]
        if item["path"] in {"_bmad-output/planning-artifacts/prd.md", "_bmad-output/planning-artifacts/architecture.md"}
        or item["path"].startswith("_bmad-output/implementation-artifacts/")
    ]
    for name in (*archived, *FROZEN_ONLY_PATHS, "src/Hexalith.Conversations.ServiceDefaults"):
        path = root / name
        assert not path.exists() and not path.is_symlink() and path.resolve() == path, name


def verify_mapping(path, expected, configuration, root, links):
    data = regular_bytes(path)
    mapping = json.loads(data, object_pairs_hook=unique_keys)
    keys = ["Mode", "Root", "ActiveModule", "Entries", "HasGit", "PlatformIdentity"]
    authority = mapping.get("ManagedAuthority")
    if authority is not None:
        keys.append("ManagedAuthority")
        assert authority["BuildsRoot"] == str(root / "references/Hexalith.Builds")
        assert authority["BuildsCommit"] == links["references/Hexalith.Builds"]
    assert list(mapping) == keys + ["IdentityFindings", "ContentHash"]
    assert configuration in {"Debug", "Release"}
    assert mapping["Mode"] == ("source" if configuration == "Debug" else "package")
    active = "Hexalith.Conversations"
    assert mapping["Root"] == str(root) and mapping["ActiveModule"] == active and mapping["HasGit"] is True
    entries = {active: ("source", str(root))}
    for name in links:
        entries[name.split("/")[-1]] = ("source", str(root / name)) if configuration == "Debug" else ("package", None)
    for entry in mapping["Entries"]:
        assert entry["Identity"] in entries
        assert entries.pop(entry["Identity"]) == (entry["Origin"], entry["Path"])
    assert not entries
    platform = mapping["PlatformIdentity"]
    if platform:
        assert platform["PlatformPath"] == str(root / "references/Hexalith.Platform")
        assert platform["CheckoutCommit"] == links["references/Hexalith.Platform"]
    assert mapping["ContentHash"] == expected
    # Preserve the producer's System.Text.Json escaping. Managed HashPayload moves
    # ManagedAuthority after IdentityFindings and adds the effective catalog commit.
    compact = re.sub(rb'"(?:\\.|[^"\\])*"|\s+', lambda m: m[0] if m[0].startswith(b'"') else b'', data)
    payload, suffix = compact.rsplit(b',"ContentHash":', 1)
    assert suffix == b'"' + expected.encode("ascii") + b'"}'
    if authority is not None:
        prefix, rest = payload.split(b',"ManagedAuthority":')
        managed, findings = rest.split(b',"IdentityFindings":')
        payload = (prefix + b',"IdentityFindings":' + findings + b',"ManagedAuthority":' + managed
                   + b',"EffectiveCatalogCommit":"' + authority["BuildsCommit"].encode("ascii") + b'"')
    assert digest(payload + b"}") == expected
    return data


def mapping_path():
    hooks = {
        "CustomBeforeDirectoryBuildProps": "SourceMapping.targets",
        "CustomAfterMicrosoftCommonProps": "SourceMapping.props",
        "CustomBeforeDirectoryBuildTargets": "SourceMapping.before-targets.props",
        "CustomAfterDirectoryBuildTargets": "SourceMapping.late.props",
        "AfterMicrosoftNETSdkTargets": "SourceMapping.final.targets",
    }
    directory = Path(os.environ["CustomBeforeDirectoryBuildProps"]).parent
    for key, name in hooks.items():
        path = directory / name
        assert str(path) == os.environ[key] and path.resolve() == path and path.is_file(), key
    return directory / "mapping.json"


def check_ignored_sdk_inputs(root):
    # Git omits ignored files from the digest, but SDK globs and the per-project
    # user import can still change the compilation or its embedded resources.
    specs = [f":(icase){tree}/*{suffix}" for tree in ("src", "tests")
             for suffix in (".cs", ".resx", ".csproj.user")]
    ignored = git("-C", str(root), "ls-files", "-z", "--others", "--ignored", "--exclude-standard", "--", *specs)
    for path in ignored.decode().split("\0"):
        parts = path.split("/")
        if len(parts) >= 3 and parts[1].startswith("Hexalith.Conversations"):
            assert parts[2] in {"bin", "obj"}, path


def check_accepted_report(path, expected_sha256=ACCEPTED_REPORT_SHA256, label="v1"):
    assert digest(regular_bytes(path)) == expected_sha256, f"Accepted {label} coverage report changed"


def check_accepted_reports():
    for path, expected_sha256, label in ACCEPTED_REPORTS:
        check_accepted_report(path, expected_sha256, label)


def source_patch(base, root=ROOT):
    """Include measured tracked and new files without modifying the checkout or Git index."""
    diff = ("-C", str(root), "diff", "-U3", "--binary", "--no-color", "--no-ext-diff", "--no-textconv",
            "--no-renames", "--src-prefix=a/", "--dst-prefix=b/")
    patch = bytearray(git(*diff, base, "--", *SOURCE_PATHS))
    new = git("-C", str(root), "ls-files", "-z", "--others", "--exclude-standard", "--", *SOURCE_PATHS)
    for path in new.decode().split("\0")[:-1]:
        # --no-index returns 1 for a successful comparison with differences.
        try:
            git(*diff, "--no-index", "--", "/dev/null", path)
        except subprocess.CalledProcessError as error:
            if error.returncode != 1 or not error.output:
                raise
            patch.extend(error.output)
    return bytes(patch)


def source_files(root):
    paths = git("-C", str(root), "ls-files", "-z", "--cached", "--others", "--exclude-standard", "--", *SOURCE_PATHS)
    deleted = git("-C", str(root), "ls-files", "-z", "--deleted", "--", *SOURCE_PATHS)
    names = (set(paths.decode().split("\0")) - set(deleted.decode().split("\0"))) - {""}
    check_ignored_sdk_inputs(root)
    # The additive review wildcard includes every direct .cs child, even if ignored.
    for path in (root / "tests/review/portable").glob("*.cs"):
        assert path.relative_to(root).as_posix() in names, path
    return {name: digest(regular_bytes(root / name)) for name in sorted(names)}


def verify_source_patch(base, patch, expected_digest, root=ROOT):
    """Reject patches that Git cannot replay byte for byte, including normalized text."""
    assert patch.is_file() and not patch.is_symlink() and patch.resolve() == patch, f"Invalid patch path: {patch}"
    with TemporaryDirectory() as temp:
        replay = Path(temp).resolve() / "replay"
        git("clone", "--quiet", "--shared", "--no-checkout", str(root), str(replay))
        git("-C", str(replay), "-c", "core.autocrlf=false", "read-tree", "-m", "-u", base)
        if patch.stat().st_size:
            git("-C", str(replay), "-c", "core.autocrlf=false", "apply", "--index", "--whitespace=nowarn", str(patch))
        assert canonical_digest(source_files(replay)) == expected_digest, "Patch does not reproduce measured source bytes"


def candidate():
    check_accepted_reports()
    check_archived_paths(ROOT)
    files = source_files(ROOT)
    assert "tests/review/portable/ReviewEvidence.cs" in files
    return {"sourcesSha256": canonical_digest(files), "fileCount": len(files), "gitlinks": gitlinks("HEAD")}


def now():
    return datetime.now(timezone.utc).isoformat()


def check_dependencies(source):
    for module, revision in source["gitlinks"].items():
        path = ROOT / module
        assert path.is_dir() and path.resolve() == path, module
        assert Path(git("-C", module, "rev-parse", "--show-toplevel").decode().strip()) == path, module
        assert git("-C", module, "rev-parse", "HEAD").decode().strip() == revision, module
        assert not git("-C", module, "status", "--porcelain", "-z", "-uall", "--ignore-submodules=all"), module


def capture():
    configuration = os.environ["Configuration"]
    mapping = os.environ["HEXALITH_SOURCE_MAPPING_HASH"]
    base = git("rev-parse", "HEAD").decode().strip()
    source = candidate()
    check_dependencies(source)
    identity = canonical_digest(source)
    directory = RUNS / str(uuid4())
    assert directory.resolve() == directory
    directory.mkdir(parents=True)
    patch = directory / "source.patch"
    patch.write_bytes(source_patch(base))
    verify_source_patch(base, patch, source["sourcesSha256"])
    data = verify_mapping(mapping_path(), mapping, configuration, ROOT, source["gitlinks"])
    (directory / "mapping.json").write_bytes(data)
    print("Review evidence", directory, flush=True)
    runs = {}
    record = {"baselineRevision": base, "source": source, "configuration": configuration, "mappingSha256": mapping, "runs": runs}
    for lane in LANES:
        project = "Hexalith.Conversations." + lane
        build = ["dotnet", "build", "tests/" + project, "--no-restore", "-m:1", "--no-incremental"]
        if lane == PORTABLE:
            build.append("-p:ConformanceEvidenceReview=true")
            (directory / "support.json").write_text(json.dumps(runs), encoding="utf-8")
        dll = ROOT / "tests" / project / "bin" / configuration / "net11.0" / (project + ".dll")
        assert dll.parent.resolve() == dll.parent
        if dll.parent.exists():
            shutil.rmtree(dll.parent)
        with (directory / (lane + ".build.log")).open("wb") as stream:
            subprocess.run(build, cwd=ROOT, check=True, stdout=stream, stderr=subprocess.STDOUT, timeout=1200)
        binary = regular_bytes(dll)
        (directory / dll.name).write_bytes(binary)
        receipt = directory / (lane + ".trx")
        started = now()
        print("Executing", lane, started, flush=True)
        with (directory / (lane + ".log")).open("wb") as stream:
            run = subprocess.run(["dotnet", str(dll), "-failSkips", "-trx", str(receipt)], cwd=ROOT,
                                 env=dict(os.environ, CONFORMANCE_REVIEW_DIRECTORY=str(directory),
                                          CONFORMANCE_CANDIDATE_SHA256=identity),
                                 stdout=stream, stderr=subprocess.STDOUT, timeout=1800)
        finished = now()
        assert regular_bytes(dll) == binary and candidate() == source
        assert verify_mapping(mapping_path(), mapping, configuration, ROOT, source["gitlinks"]) == data
        check_dependencies(source)
        raw = regular_bytes(receipt) if receipt.exists() else None
        runs[lane] = {
            "candidateSha256": identity, "assemblySha256": digest(binary), "codeBase": str(dll),
            "receiptSha256": digest(raw) if raw else None, "runId": ET.fromstring(raw).attrib["id"] if raw else None,
            "started": started, "finished": finished, "exitCode": run.returncode,
        }
        (directory / "capture.json").write_text(json.dumps(record, indent=2) + "\n", encoding="utf-8")
        print("Finished", lane, run.returncode, flush=True)
        assert raw, f"{lane} exited {run.returncode} without a TRX"
    return directory
