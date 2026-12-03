"""Story 12.3 real-CLI complete fault matrix (AC-12.3-07); every fault restores all fixture bytes."""
from __future__ import annotations

import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

import pytest

ROOT = Path(__file__).resolve().parents[3]
SCRIPTS = ROOT / "_bmad/scripts"
sys.path.insert(0, str(SCRIPTS))
import generate_derived_key_correctness_proof as gen
import measure_derived_key_correctness as measurement

FAULT_NOT_DETECTED = "FAULT_NOT_DETECTED"
FIXTURE_NOT_RESTORED = "FIXTURE_NOT_RESTORED"

UNIT_TRX = "artifacts/v9/12.3/AC-12.3-02.trx"
INTEGRATION_TRX = "artifacts/v9/12.3/integration.trx"
DAPR_TRX = "artifacts/v9/12.3/dapr.trx"

SERVER_TEST_BIN = ROOT / "tests/Hexalith.Conversations.Server.Tests/bin/Debug/net11.0"
INTEGRATION_TEST_BIN = ROOT / "tests/Hexalith.Conversations.IntegrationTests/bin/Debug/net11.0"
DAPR_TEST_BIN = ROOT / "tests/Hexalith.Conversations.AppHost.Tests/bin/Debug/net11.0"
CONTRACTS_TEST_BIN = ROOT / "tests/Hexalith.Conversations.Contracts.Tests/bin/Debug/net11.0"

SERVER_BYTES = b"fixture-server-assembly"
TEST_BYTES = b"fixture-test-assembly"
FAKE_SERVER_SHA = gen.sha256_bytes(SERVER_BYTES)
FAKE_TEST_SHA = gen.sha256_bytes(TEST_BYTES)
LANE_TRX = {"unit": UNIT_TRX, "integration": INTEGRATION_TRX, "dapr": DAPR_TRX}


def seed_lane_receipts(repo: Path, commit: str) -> None:
    for lane, relative in LANE_TRX.items():
        result = repo / relative
        result.parent.mkdir(parents=True, exist_ok=True)
        result.write_bytes(make_trx(lane, commit))
        assembly = repo / gen.lane_assembly(lane)
        assembly.parent.mkdir(parents=True, exist_ok=True)
        assembly.write_bytes(TEST_BYTES)
        assembly.with_name(gen.SERVER_ASSEMBLY).write_bytes(SERVER_BYTES)
    write_build_receipt(repo, commit)


def write_build_receipt(repo: Path, commit: str) -> None:
    receipt = {
        "commit": commit,
        "tree": git_run(repo, "rev-parse", f"{commit}^{{tree}}"),
        "configuration": gen.BUILD_CONFIGURATION,
        "targetFramework": gen.TARGET_FRAMEWORK,
        "lanes": {
            lane: {
                "testAssemblySha256": FAKE_TEST_SHA,
                "serverAssemblySha256": FAKE_SERVER_SHA,
                "trxSha256": gen.sha256_bytes((repo / path).read_bytes()),
            }
            for lane, path in LANE_TRX.items()
        },
    }
    (repo / gen.BUILD_RECEIPT_PATH).write_bytes(gen.canonical(receipt))


def git_run(repo: Path, *args: str) -> str:
    proc = subprocess.run(
        ["git", "-C", str(repo), *args],
        check=True,
        capture_output=True,
        text=True,
    )
    return proc.stdout.strip()


def make_trx(
    lane: str,
    commit_sha: str,
    *,
    test_commit: str | None = None,
    server_sha: str = FAKE_SERVER_SHA,
    test_sha: str = FAKE_TEST_SHA,
    methods: tuple[str, ...] | None = None,
    failed: int = 0,
    skipped: int = 0,
    message: str = "",
    executed: int | None = None,
    force_total: int | None = None,
    force_passed: int | None = None,
    force_result_outcome: str | None = None,
    include_binding: bool = True,
    omit_binding_for_index: int | None = None,
    summary_outcome: str = "Completed",
    code_base: str | None = None,
) -> bytes:
    selected = gen.EXPECTED_LANE_TESTS[lane] if methods is None else methods
    total = len(selected) if force_total is None else force_total
    passed = max(0, total - max(0, failed) - max(0, skipped)) if force_passed is None else force_passed
    exec_count = (total - max(0, skipped)) if executed is None else executed
    not_executed = max(0, total - exec_count)
    completed = 0 if lane == "unit" else exec_count

    binding_line = (
        f"CANDIDATE_BINDING|commit={commit_sha}|testCommit={test_commit or commit_sha}"
        f"|serverSha256={server_sha}|testAssemblySha256={test_sha}"
        if include_binding
        else ""
    )
    code_base_attr = f' codeBase="{code_base if code_base is not None else gen.lane_assembly(lane)}"'
    results = []
    definitions = []
    for idx, full_name in enumerate(selected):
        if force_result_outcome is not None:
            outcome = force_result_outcome
        elif idx < passed:
            outcome = "Passed"
        elif idx < passed + max(0, failed):
            outcome = "Failed"
        else:
            outcome = "NotExecuted"
        tid = f"00000000-0000-0000-0000-{idx + 1:012d}"
        cls_name, _, method_name = full_name.rpartition(".")
        definitions.append(
            f'<UnitTest name="{full_name}" id="{tid}"><Execution id="{tid}" />'
            f'<TestMethod{code_base_attr} className="{cls_name}" name="{method_name}" /></UnitTest>'
        )
        out_parts = []
        if binding_line and idx != omit_binding_for_index:
            out_parts.append(f"<TextMessages><Message>{binding_line}</Message></TextMessages>")
        if message and (outcome != "Passed" and idx == passed):
            out_parts.append(f"<ErrorInfo><Message>{message}</Message></ErrorInfo>")
        out_xml = f"<Output>{''.join(out_parts)}</Output>" if out_parts else ""
        results.append(
            f'<UnitTestResult testId="{tid}" executionId="{tid}" testName="{full_name}" outcome="{outcome}">{out_xml}</UnitTestResult>'
        )

    xml = (
        '<?xml version="1.0" encoding="utf-8"?>'
        '<TestRun id="00000000-0000-0000-0000-000000000001" xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">'
        f'<Results>{"".join(results)}</Results>'
        f'<TestDefinitions>{"".join(definitions)}</TestDefinitions>'
        f'<ResultSummary outcome="{summary_outcome}">'
        f'<Counters total="{total}" executed="{exec_count}" passed="{passed}" failed="{failed}" error="0" timeout="0" aborted="0" inconclusive="0" passedButRunAborted="0" notRunnable="0" notExecuted="{not_executed}" disconnected="0" warning="0" completed="{completed}" inProgress="0" pending="0" />'
        "</ResultSummary>"
        "</TestRun>\n"
    )
    return xml.encode("utf-8")


def run_cli(repo: Path, *extra_args: str) -> subprocess.CompletedProcess[str]:
    cmd = [
        sys.executable,
        str(SCRIPTS / "generate_derived_key_correctness_proof.py"),
        "--repository",
        str(repo),
        "--contract",
        gen.CONTRACT_PATH,
        "--unit-result",
        UNIT_TRX,
        "--integration-result",
        INTEGRATION_TRX,
        "--dapr-result",
        DAPR_TRX,
        "--output-json",
        gen.JSON_PATH,
        "--output-markdown",
        gen.MARKDOWN_PATH,
        *extra_args,
    ]
    return subprocess.run(cmd, cwd=repo, capture_output=True, text=True, check=False, timeout=60)


def snapshot(repo: Path) -> dict[str, bytes | None]:
    paths = [
        *gen.readonly_inputs(UNIT_TRX, INTEGRATION_TRX, DAPR_TRX),
        ".gitmodules",
        gen.JSON_PATH,
        gen.MARKDOWN_PATH,
        ".git/config",
        *(gen.lane_assembly(lane) for lane in LANE_TRX),
        *(str(Path(gen.lane_assembly(lane)).with_name(gen.SERVER_ASSEMBLY)) for lane in LANE_TRX),
        ".git/objects/info/alternates",
        ".git/shallow",
    ]
    return {p: (repo / p).read_bytes() if (repo / p).exists() else None for p in paths}


def restore(repo: Path, before: dict[str, bytes | None], head_sha: str) -> None:
    for git_meta in (".git/objects/info/alternates", ".git/shallow"):
        raw = before.get(git_meta)
        target = repo / git_meta
        if raw is None:
            target.unlink(missing_ok=True)
        else:
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(raw)
    git_run(repo, "reset", "--hard", "-q", head_sha)
    for path, raw in before.items():
        if path in (".git/objects/info/alternates", ".git/shallow"):
            continue
        target = repo / path
        if raw is None:
            target.unlink(missing_ok=True)
        else:
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(raw)


def commit_mutation(repo: Path, relative_path: str, mutated_bytes: bytes) -> str:
    """Write mutated bytes, stage, and commit a disposable candidate commit (with re-stamped TRXs)."""
    (repo / relative_path).write_bytes(mutated_bytes)
    git_run(repo, "add", "--", relative_path)
    git_run(
        repo,
        "-c", "user.name=Test",
        "-c", "user.email=test@example.invalid",
        "commit", "-q", "--no-verify", "-m", f"test: mutate {relative_path}",
    )
    new_head = git_run(repo, "rev-parse", "HEAD")
    seed_lane_receipts(repo, new_head)
    return new_head


def _compile_mutated_server_dll(
    work_dir: Path,
    source_rel_path: str,
    old_text: str,
    new_text: str,
    base_bin_dir: Path,
) -> Path:
    """Compile a single mutated Hexalith.Conversations.Server.dll into work_dir using existing bin references."""
    src_dest = work_dir / "src" / "Hexalith.Conversations.Server"
    shutil.copytree(
        ROOT / "src" / "Hexalith.Conversations.Server",
        src_dest,
        ignore=shutil.ignore_patterns("bin", "obj"),
    )
    target_cs = work_dir / source_rel_path
    content = target_cs.read_text(encoding="utf-8")
    assert old_text in content, f"Mutation anchor not found in {source_rel_path}"
    target_cs.write_text(content.replace(old_text, new_text, 1), encoding="utf-8")

    refs = []
    for dll in sorted(base_bin_dir.glob("*.dll")):
        name = dll.name
        if (
            name.lower() == "hexalith.conversations.server.dll"
            or ".tests." in name.lower()
            or name.lower().startswith(("xunit.", "microsoft.testing.", "testhost", "shouldly", "nsubstitute"))
        ):
            continue
        escaped = str(dll).replace("&", "&amp;").replace('"', "&quot;")
        refs.append(f'    <Reference Include="{escaped}" Private="false" />')

    csproj = (
        '<Project Sdk="Microsoft.NET.Sdk.Web">\n'
        "  <PropertyGroup>\n"
        "    <TargetFramework>net11.0</TargetFramework>\n"
        "    <OutputType>Library</OutputType>\n"
        "    <AssemblyName>Hexalith.Conversations.Server</AssemblyName>\n"
        "    <RootNamespace>Hexalith.Conversations.Server</RootNamespace>\n"
        "    <Nullable>enable</Nullable>\n"
        "    <ImplicitUsings>enable</ImplicitUsings>\n"
        "    <LangVersion>latest</LangVersion>\n"
        "    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>\n"
        "    <ProduceReferenceAssembly>false</ProduceReferenceAssembly>\n"
        "  </PropertyGroup>\n"
        "  <ItemGroup>\n"
        '    <InternalsVisibleTo Include="Hexalith.Conversations.Server.Tests" />\n'
        '    <InternalsVisibleTo Include="Hexalith.Conversations.IntegrationTests" />\n'
        '    <InternalsVisibleTo Include="Hexalith.Conversations.AppHost.Tests" />\n'
        "  </ItemGroup>\n"
        "  <ItemGroup>\n"
        '    <Compile Include="src/Hexalith.Conversations.Server/**/*.cs" Exclude="src/Hexalith.Conversations.Server/Program.cs" />\n'
        "  </ItemGroup>\n"
        "  <ItemGroup>\n"
        + "\n".join(refs)
        + "\n  </ItemGroup>\n"
        "</Project>\n"
    )
    proj_path = work_dir / "MutatedServer.csproj"
    proj_path.write_text(csproj, encoding="utf-8")
    clean_env = {
        k: v
        for k, v in os.environ.items()
        if k not in {
            "CustomBeforeDirectoryBuildProps",
            "CustomAfterMicrosoftCommonProps",
            "CustomBeforeDirectoryBuildTargets",
            "CustomAfterDirectoryBuildTargets",
            "AfterMicrosoftNETSdkTargets",
            "HEXALITH_SOURCE_MAPPING_HASH",
        }
    }
    proc = subprocess.run(
        ["dotnet", "build", str(proj_path), "--configuration", "Debug", "-v", "quiet"],
        cwd=work_dir,
        env=clean_env,
        capture_output=True,
        text=True,
        check=False,
        timeout=120,
    )
    assert proc.returncode == 0, f"Mutated server compile failed:\n{proc.stdout}\n{proc.stderr}"
    dll_path = work_dir / "bin" / "Debug" / "net11.0" / "Hexalith.Conversations.Server.dll"
    assert dll_path.is_file()
    return dll_path


def _run_mutated_test_assembly(
    tmp_dir: Path,
    base_bin_dir: Path,
    test_dll_name: str,
    mutated_server_dll: Path,
    method_full_name: str,
) -> Path:
    """Overlay mutated Hexalith.Conversations.Server.dll into a disposable bin dir and run xUnit v3."""
    run_bin = tmp_dir / "run-bin"
    run_bin.mkdir(parents=True, exist_ok=True)
    for item in base_bin_dir.iterdir():
        dest = run_bin / item.name
        if item.name == "Hexalith.Conversations.Server.dll":
            shutil.copyfile(mutated_server_dll, dest)
        elif item.name == test_dll_name or item.name.endswith((".deps.json", ".runtimeconfig.json")):
            shutil.copyfile(item, dest)
        elif item.is_file():
            dest.symlink_to(item)
        elif item.is_dir():
            dest.symlink_to(item, target_is_directory=True)
    trx_path = tmp_dir / "mutated-run.trx"
    proc = subprocess.run(
        [
            "dotnet",
            str(run_bin / test_dll_name),
            "-automated",
            "sync",
            "-failSkips",
            "-method",
            method_full_name,
            "-trx",
            str(trx_path),
        ],
        cwd=ROOT,
        stdin=subprocess.DEVNULL,
        capture_output=True,
        text=True,
        check=False,
        timeout=120,
    )
    assert proc.returncode != 0, (
        f"{FAULT_NOT_DETECTED}: real test {method_full_name} unexpectedly passed against mutated server binary!\n"
        f"{proc.stdout}\n{proc.stderr}"
    )
    assert trx_path.is_file(), f"Expected failed TRX at {trx_path}"
    return trx_path


@pytest.fixture(scope="module")
def repository(tmp_path_factory):
    repo = tmp_path_factory.mktemp("derived-key-proof") / "repo"
    # Intentionally omit retired v9-authority-bundle-v1.json to prove no dependency on it.
    copy_paths = [
        ".gitmodules",
        gen.SCHEMA_PATH,
        gen.CONTRACT_PATH,
        gen.EPICS_PATH,
        gen.SPRINT_PATH,
        gen.ADR_PATH,
        gen.DECISION_PATH,
        gen.DECISION_MD,
        gen.METHOD_PATH,
        gen.METHOD_MD,
        gen.FROZEN_BENCHMARK_PATH,
        gen.STORY_12_1_SPEC,
        gen.STORY_12_2_SPEC,
        gen.PUBLIC_CONTRACT_V4_PATH,
        *(p for p, _ in gen.FROZEN_CONTRACT_SNAPSHOTS),
        *gen.READ_SIDE_PATHS,
        *(p for p, _ in gen.PRODUCTION_PATHS),
    ]
    for relative in dict.fromkeys(copy_paths):
        target = repo / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / relative, target)

    subprocess.run(["git", "init", "-q", str(repo)], check=True)
    common = git_run(ROOT, "rev-parse", "--path-format=absolute", "--git-common-dir")
    (repo / ".git/objects/info/alternates").write_text(str(Path(common) / "objects") + "\n", encoding="utf-8")

    # Stage the isolated fixture tree and link the candidate to the real predecessor history.
    git_run(repo, "add", ".")
    ls_stage = git_run(ROOT, "ls-files", "--stage", "--", "references/")
    for line in ls_stage.splitlines():
        if not line.strip():
            continue
        meta, path = line.split("\t", 1)
        mode, sha, _ = meta.split()
        git_run(repo, "update-index", "--add", "--cacheinfo", f"{mode},{sha},{path}")

    git_run(repo, "update-ref", "HEAD", gen.STORY_12_2_COMMIT)
    git_run(
        repo,
        "-c", "user.name=Story 12.3 Test",
        "-c", "user.email=story123@example.invalid",
        "commit", "-q", "--no-verify", "-m", "test: seed committed story 12.3 candidate",
    )
    head_sha = git_run(repo, "rev-parse", "HEAD")

    seed_lane_receipts(repo, head_sha)

    first = run_cli(repo)
    assert first.returncode == 0, (first.stdout, first.stderr)
    return repo, head_sha


def blocker_codes(stderr: str) -> list[str]:
    return [line.split(":", 1)[0].strip() for line in stderr.splitlines() if ":" in line]


def test_complete_fault_matrix_determinism_waiver_and_no_v9_authority_bundle(repository):
    repo, head_sha = repository
    before = snapshot(repo)
    assert not (repo / "_bmad-output/planning-artifacts/v9-authority-bundle-v1.json").exists()

    run1 = run_cli(repo)
    assert run1.returncode == 0, run1.stderr
    json1 = (repo / gen.JSON_PATH).read_bytes()
    md1 = (repo / gen.MARKDOWN_PATH).read_bytes()

    run2 = run_cli(repo)
    assert run2.returncode == 0, run2.stderr
    assert (repo / gen.JSON_PATH).read_bytes() == json1
    assert (repo / gen.MARKDOWN_PATH).read_bytes() == md1

    bundle = json.loads(json1)
    assert bundle["schemaVersion"] == "hexalith.conversations.derived-key-correctness-proof.v1"
    assert bundle["candidate"]["headCommit"] == head_sha
    assert bundle["adrAndMethod"]["noSmC2VerdictIssued"] is True
    assert bundle["candidate"]["waivedScenarios"] == [
        {
            "id": "AC-12.3-08",
            "state": "waived",
            "decision": bundle["candidate"]["waivedScenarios"][0]["decision"],
        }
    ]
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def test_complete_fault_matrix_refreshable_tracked_proof_pair(repository):
    """Committed proof pair can be refreshed atomically while other tracked files remain protected."""
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        (repo / gen.JSON_PATH).write_bytes(b'{"stale": true}\n')
        (repo / gen.MARKDOWN_PATH).write_bytes(b"# stale\n")
        git_run(repo, "add", "--", gen.JSON_PATH, gen.MARKDOWN_PATH)
        git_run(
            repo,
            "-c", "user.name=Test",
            "-c", "user.email=test@example.invalid",
            "commit", "-q", "--no-verify", "-m", "test: commit stale tracked proof pair",
        )
        new_head = git_run(repo, "rev-parse", "HEAD")
        seed_lane_receipts(repo, new_head)

        refreshed = run_cli(repo)
        assert refreshed.returncode == 0, (refreshed.stdout, refreshed.stderr)
        bundle = json.loads((repo / gen.JSON_PATH).read_bytes())
        assert bundle["candidate"]["headCommit"] == new_head
        assert "stale" not in bundle
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def test_complete_fault_matrix_candidate_binding_rejects_uncommitted_and_stale_trxs(repository):
    """Dirty working tree or committed source change with stale TRXs must fail with CORRECTNESS_GATE_RED."""
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        # 1. Uncommitted production source change with old TRXs must fail.
        target = "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs"
        (repo / target).write_bytes(before[target] + b"\n// uncommitted controlled source change\n")
        dirty_res = run_cli(repo)
        assert dirty_res.returncode == 1, (FAULT_NOT_DETECTED, dirty_res.stdout, dirty_res.stderr)
        assert blocker_codes(dirty_res.stderr) == ["CORRECTNESS_GATE_RED"], dirty_res.stderr

        # 2. Commit that source change WITHOUT regenerating TRXs -> TRX boundCommit != HEAD -> must fail.
        git_run(repo, "add", "--", target)
        git_run(
            repo,
            "-c", "user.name=Test",
            "-c", "user.email=test@example.invalid",
            "commit", "-q", "--no-verify", "-m", "test: controlled source change with stale TRXs",
        )
        stale_res = run_cli(repo)
        assert stale_res.returncode == 1, (FAULT_NOT_DETECTED, stale_res.stdout, stale_res.stderr)
        assert "CORRECTNESS_GATE_RED" in blocker_codes(stale_res.stderr), stale_res.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def test_complete_fault_matrix_real_xunit_trx_and_codebase_digest_verification(repository):
    """Real xUnit v3 TRX shape (<TextMessages><Message>) and repo-local codeBase DLL digests pass when matching and fail when tampered."""
    repo, head_sha = repository
    before = snapshot(repo)
    test_dll = repo / gen.lane_assembly("unit")
    server_dll = test_dll.with_name(gen.SERVER_ASSEMBLY)
    try:
        for assembly in (server_dll, test_dll):
            raw = assembly.read_bytes()
            for tampered in (b"tampered", None):
                if tampered is None:
                    assembly.unlink()
                else:
                    assembly.write_bytes(tampered)
                result = run_cli(repo)
                assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
                assert blocker_codes(result.stderr) == ["CORRECTNESS_GATE_RED"], result.stderr
                assembly.write_bytes(raw)

        # An assembly outside the selected Debug/net11.0 path cannot certify the run.
        (repo / UNIT_TRX).write_bytes(make_trx("unit", head_sha, code_base="no-such-bin/Test.dll"))
        write_build_receipt(repo, head_sha)
        result = run_cli(repo)
        assert result.returncode == 1 and blocker_codes(result.stderr) == ["CORRECTNESS_GATE_RED"]
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


@pytest.mark.parametrize("transform", [
    lambda raw: raw.replace(
        b'name="InvalidDerivedStateShouldFailClosedWithoutRepair"', b'name="AnotherMethod"'
    ),
    lambda raw: raw.replace(b"<Execution id=", b"<Execution remappedId="),
    lambda raw: raw.replace(
        b"</TestDefinitions>",
        raw.split(b"<TestDefinitions>", 1)[1].split(b"</TestDefinitions>", 1)[0] + b"</TestDefinitions>",
    ),
])
def test_complete_fault_matrix_result_definitions(repository, transform):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        changed = transform(before[UNIT_TRX])
        assert changed != before[UNIT_TRX]
        (repo / UNIT_TRX).write_bytes(changed)
        write_build_receipt(repo, head_sha)
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == ["CORRECTNESS_GATE_RED"], result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


@pytest.mark.parametrize("field,value", [
    ("configuration", "Release"),
    ("targetFramework", "net10.0"),
    ("tree", "1" * 40),
])
def test_complete_fault_matrix_build_receipt_source_and_configuration(repository, field, value):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        receipt = json.loads(before[gen.BUILD_RECEIPT_PATH])
        receipt[field] = value
        (repo / gen.BUILD_RECEIPT_PATH).write_bytes(gen.canonical(receipt))
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == ["CORRECTNESS_GATE_RED"], result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def test_complete_fault_matrix_uncommitted_contract_and_schema_rejected(repository):
    """Uncommitted edits to CONTRACT_PATH or SCHEMA_PATH (even when valid/closed) must fail with CORRECTNESS_GATE_RED."""
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        (repo / gen.CONTRACT_PATH).write_bytes(before[gen.CONTRACT_PATH] + b"\n")
        res_contract = run_cli(repo)
        assert res_contract.returncode == 1, (FAULT_NOT_DETECTED, res_contract.stdout, res_contract.stderr)
        assert blocker_codes(res_contract.stderr) == ["CORRECTNESS_GATE_RED"], res_contract.stderr

        (repo / gen.CONTRACT_PATH).write_bytes(before[gen.CONTRACT_PATH])
        (repo / gen.SCHEMA_PATH).write_bytes(before[gen.SCHEMA_PATH] + b"\n")
        res_schema = run_cli(repo)
        assert res_schema.returncode == 1, (FAULT_NOT_DETECTED, res_schema.stdout, res_schema.stderr)
        assert blocker_codes(res_schema.stderr) == ["CORRECTNESS_GATE_RED"], res_schema.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


@pytest.mark.parametrize("drift", ["removed", "reordered", "command", "result-semantics"])
def test_complete_fault_matrix_committed_approved_scenario_drift(repository, drift):
    repo, head = repository
    before = snapshot(repo)
    try:
        contract = json.loads(before[gen.CONTRACT_PATH])
        scenarios = contract["scenarios"]
        if drift == "removed":
            del scenarios[0]
        elif drift == "reordered":
            scenarios[:2] = reversed(scenarios[:2])
        elif drift == "command":
            scenarios[0]["command"] = "dotnet --version"
        else:
            scenarios[0]["resultSemantics"]["passExitCodes"] = [0, 1]
        commit_mutation(repo, gen.CONTRACT_PATH, gen.canonical(contract))
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == ["CORRECTNESS_GATE_RED"], result.stderr
        assert "approved ordered scenarios or result semantics" in result.stderr
        assert all((repo / path).read_bytes() == before[path] for path in (gen.JSON_PATH, gen.MARKDOWN_PATH))
    finally:
        restore(repo, before, head)
        assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


@pytest.mark.parametrize("target", [gen.DECISION_PATH, gen.STORY_12_2_SPEC, gen.SPRINT_PATH])
def test_complete_fault_matrix_approved_working_predecessor_cannot_mask_committed_drift(repository, target):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        old = before[target]
        changed = (
            old.replace(f"  {gen.STORY_12_2_KEY}: done".encode(), f"  {gen.STORY_12_2_KEY}: in-progress".encode())
            if target == gen.SPRINT_PATH else old + b"\n"
        )
        assert changed != old
        candidate = commit_mutation(repo, target, changed)
        (repo / target).write_bytes(old)
        seed_lane_receipts(repo, candidate)
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == ["CORRECTNESS_GATE_RED"], result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def test_complete_fault_matrix_disconnected_predecessor_history(repository):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        tree = git_run(repo, "rev-parse", f"{head_sha}^{{tree}}")
        disconnected = git_run(
            repo, "-c", "user.name=Test", "-c", "user.email=test@example.invalid",
            "commit-tree", tree, "-m", "Disconnected proof candidate",
        )
        git_run(repo, "update-ref", "HEAD", disconnected)
        seed_lane_receipts(repo, disconnected)
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == ["CORRECTNESS_GATE_RED"], result.stderr
        assert "not ancestral" in result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


@pytest.mark.parametrize("lane", gen.EXTRA_LANE_PROJECTS)
def test_complete_fault_matrix_extra_receipts_require_method_and_binding(repository, lane):
    repo, head_sha = repository
    relative = f"artifacts/v9/12.3/{lane}-probe.trx"
    result = repo / relative
    assembly = repo / gen.lane_assembly(lane)
    had_assembly = assembly.exists()
    try:
        if not had_assembly:
            assembly.parent.mkdir(parents=True, exist_ok=True)
            assembly.write_bytes(TEST_BYTES)
            assembly.with_name(gen.SERVER_ASSEMBLY).write_bytes(SERVER_BYTES)
        for kwargs in ({}, {"methods": ("Unrelated.Method",)}, {"test_commit": "f" * 40}):
            raw = make_trx(lane, head_sha, **kwargs)
            result.write_bytes(raw)
            receipt = {
                "testAssemblySha256": FAKE_TEST_SHA,
                "serverAssemblySha256": FAKE_SERVER_SHA,
                "trxSha256": gen.sha256_bytes(raw),
            }
            _, errors = gen.parse_trx(repo, lane, relative, head_sha, receipt)
            assert [code for code, _ in errors] == (["CORRECTNESS_GATE_RED"] if kwargs else [])
    finally:
        result.unlink(missing_ok=True)
        if not had_assembly:
            assembly.unlink(missing_ok=True)
            assembly.with_name(gen.SERVER_ASSEMBLY).unlink(missing_ok=True)


@pytest.mark.parametrize(
    "name,trx_path,builder,expected_blockers",
    [
        ("unit-empty", UNIT_TRX, lambda sha: make_trx("unit", sha, methods=(), force_total=0, force_passed=0), ["CORRECTNESS_GATE_RED"]),
        ("unit-skipped", UNIT_TRX, lambda sha: make_trx("unit", sha, skipped=1, force_passed=0), ["CORRECTNESS_GATE_RED"]),
        ("unit-wrong-test", UNIT_TRX, lambda sha: make_trx("unit", sha, methods=("Unrelated.TestMethod",)), ["CORRECTNESS_GATE_RED"]),
        ("unit-negative-counter", UNIT_TRX, lambda sha: make_trx("unit", sha, failed=-1, force_passed=1), ["CORRECTNESS_GATE_RED"]),
        ("unit-not-run", UNIT_TRX, lambda sha: make_trx("unit", sha, executed=0, force_passed=1), ["CORRECTNESS_GATE_RED"]),
        ("unit-failed-result-item", UNIT_TRX, lambda sha: make_trx("unit", sha, force_result_outcome="Failed", force_passed=1), ["CORRECTNESS_GATE_RED"]),
        ("unit-summary-failed-outcome", UNIT_TRX, lambda sha: make_trx("unit", sha, summary_outcome="Failed"), ["CORRECTNESS_GATE_RED"]),
        ("unit-terminal-run-error", UNIT_TRX, lambda sha: make_trx("unit", sha).replace(
            b"</ResultSummary>", b'<RunInfos><RunInfo outcome="Error"><Text>Host failed after tests</Text></RunInfo></RunInfos></ResultSummary>',
        ), ["CORRECTNESS_GATE_RED"]),
        ("unit-pending", UNIT_TRX, lambda sha: make_trx("unit", sha).replace(b'pending="0"', b'pending="1"'), ["CORRECTNESS_GATE_RED"]),
        ("unit-in-progress", UNIT_TRX, lambda sha: make_trx("unit", sha).replace(b'inProgress="0"', b'inProgress="1"'), ["CORRECTNESS_GATE_RED"]),
        ("unit-disconnected", UNIT_TRX, lambda sha: make_trx("unit", sha).replace(b'disconnected="0"', b'disconnected="1"'), ["CORRECTNESS_GATE_RED"]),
        ("unit-passed-but-aborted", UNIT_TRX, lambda sha: make_trx("unit", sha).replace(b'passedButRunAborted="0"', b'passedButRunAborted="1"'), ["CORRECTNESS_GATE_RED"]),
        ("unit-completed-mismatch", UNIT_TRX, lambda sha: make_trx("unit", sha).replace(b'completed="0"', b'completed="2"'), ["CORRECTNESS_GATE_RED"]),
        ("unit-missing-binding", UNIT_TRX, lambda sha: make_trx("unit", sha, include_binding=False), ["CORRECTNESS_GATE_RED"]),
        ("unit-stale-test-assembly-commit", UNIT_TRX, lambda sha: make_trx("unit", sha, test_commit="f" * 40), ["CORRECTNESS_GATE_RED"]),
        ("unit-mismatched-server-sha", UNIT_TRX, lambda sha: make_trx("unit", sha, server_sha="f" * 64), ["CORRECTNESS_GATE_RED"]),
        ("integration-empty", INTEGRATION_TRX, lambda sha: make_trx("integration", sha, methods=(), force_total=0, force_passed=0), ["CORRECTNESS_GATE_RED"]),
        ("integration-reduced-single-test", INTEGRATION_TRX, lambda sha: make_trx("integration", sha, methods=(gen.EXPECTED_LANE_TESTS["integration"][0],)), ["CORRECTNESS_GATE_RED"]),
        ("integration-missing-binding-on-one-result", INTEGRATION_TRX, lambda sha: make_trx("integration", sha, omit_binding_for_index=2), ["CORRECTNESS_GATE_RED"]),
        ("integration-wrong-test", INTEGRATION_TRX, lambda sha: make_trx("integration", sha, methods=("Unrelated.IntegrationTest",)), ["CORRECTNESS_GATE_RED"]),
        ("dapr-empty", DAPR_TRX, lambda sha: make_trx("dapr", sha, methods=(), force_total=0, force_passed=0), ["DAPR_CORRECTNESS_LANE_RED", "CORRECTNESS_GATE_RED"]),
        ("dapr-reduced-single-test", DAPR_TRX, lambda sha: make_trx("dapr", sha, methods=(gen.EXPECTED_LANE_TESTS["dapr"][0],)), ["DAPR_CORRECTNESS_LANE_RED", "CORRECTNESS_GATE_RED"]),
        ("dapr-skipped", DAPR_TRX, lambda sha: make_trx("dapr", sha, skipped=1), ["DAPR_CORRECTNESS_LANE_RED", "CORRECTNESS_GATE_RED"]),
        ("dapr-wrong-test", DAPR_TRX, lambda sha: make_trx("dapr", sha, methods=("Unrelated.DaprTest",)), ["DAPR_CORRECTNESS_LANE_RED", "CORRECTNESS_GATE_RED"]),
        ("dapr-failed", DAPR_TRX, lambda sha: make_trx("dapr", sha, failed=1, message="Dapr partial write fault"), ["DAPR_CORRECTNESS_LANE_RED", "CORRECTNESS_GATE_RED"]),
        ("dapr-tenant-disclosure", DAPR_TRX, lambda sha: make_trx("dapr", sha, failed=1, message="TENANT_DISCLOSURE: poison leaked"), ["TENANT_DISCLOSURE", "DAPR_CORRECTNESS_LANE_RED", "CORRECTNESS_GATE_RED"]),
    ],
    ids=lambda item: item if isinstance(item, str) else None,
)
def test_complete_fault_matrix_lane_faults(repository, name, trx_path, builder, expected_blockers):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        (repo / trx_path).write_bytes(builder(head_sha))
        write_build_receipt(repo, head_sha)
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == expected_blockers, (FAULT_NOT_DETECTED, result.stderr)
        assert "Traceback" not in result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def _open_nested_schema(raw: bytes) -> bytes:
    schema = json.loads(raw)
    schema["properties"]["lanes"]["additionalProperties"] = True
    return json.dumps(schema).encode("utf-8")


def _open_pattern_properties(raw: bytes) -> bytes:
    schema = json.loads(raw)
    schema["properties"]["lanes"]["patternProperties"] = {"^unexpected$": {"type": "string"}}
    return json.dumps(schema).encode("utf-8")


def _open_allof_schema(raw: bytes) -> bytes:
    schema = json.loads(raw)
    schema["properties"]["lanes"]["allOf"] = [
        {
            "type": "object",
            "properties": {
                "extra": {"type": "string"},
            },
        }
    ]
    return json.dumps(schema).encode("utf-8")


def _allow_all_value_schema(raw: bytes) -> bytes:
    schema = json.loads(raw)
    schema["properties"]["productionPathInventory"]["items"] = True
    return json.dumps(schema).encode("utf-8")


def _open_array_items(raw: bytes) -> bytes:
    schema = json.loads(raw)
    del schema["properties"]["productionPathInventory"]["items"]
    return json.dumps(schema).encode("utf-8")


def _untyped_closed_object_schema(raw: bytes) -> bytes:
    schema = json.loads(raw)
    schema["properties"]["candidate"]["properties"]["headCommit"] = {"additionalProperties": False}
    return json.dumps(schema).encode("utf-8")


def _untyped_open_schema(raw: bytes) -> bytes:
    schema = json.loads(raw)
    schema["properties"]["untypedOpen"] = {}
    return json.dumps(schema).encode("utf-8")


@pytest.mark.parametrize(
    "name,target_path,mutator,expected_blockers,commit_change",
    [
        (
            "read-side-repair-mutation",
            gen.READ_STORE_PATH,
            lambda raw: raw + b'\n// mutated: _store.SaveAsync("s", "k", new object());\n',
            ["READ_SIDE_REPAIR_ATTEMPTED"],
            True,
        ),
        (
            "read-side-repair-in-query-handler",
            "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs",
            lambda raw: raw + b'\n// mutated: ReadModelWritePolicy.MergeAsync<object>(null!, "s", "k", null!, null!, null!, null!, null!);\n',
            ["READ_SIDE_REPAIR_ATTEMPTED"],
            True,
        ),
        (
            "read-side-repair-in-read-service",
            "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadService.cs",
            lambda raw: raw + b'\n// mutated: _store.TryEraseAsync("s", "k", "e");\n',
            ["READ_SIDE_REPAIR_ATTEMPTED"],
            True,
        ),
        (
            "read-side-sdk-recovery-mutation",
            "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs",
            lambda raw: raw + b'\n// mutated: await _recovery.PrepareRecoveryManifestAsync(request, cancellationToken);\n',
            ["READ_SIDE_REPAIR_ATTEMPTED"],
            True,
        ),
        (
            "read-side-sdk-apply-events-mutation",
            gen.READ_STORE_PATH,
            lambda raw: raw + b'\n// mutated: await _recovery.ApplyEventsAsync(request, cancellationToken);\n',
            ["READ_SIDE_REPAIR_ATTEMPTED"],
            True,
        ),
        (
            "read-side-sdk-reconcile-receipt-mutation",
            gen.READ_STORE_PATH,
            lambda raw: raw + b'\n// mutated: await _recovery.ReconcileAppliedReceiptAsync(request, cancellationToken);\n',
            ["READ_SIDE_REPAIR_ATTEMPTED"],
            True,
        ),
        (
            "read-side-sdk-staging-verify",
            gen.READ_STORE_PATH,
            lambda raw: raw + b'\n// mutated: await _stagingStore.VerifyAsync(request, cancellationToken);\n',
            ["READ_SIDE_REPAIR_ATTEMPTED"],
            True,
        ),
        (
            "derived-key-grammar-mutation",
            gen.KEYS_PATH,
            lambda raw: raw + b"\n// mutated key grammar\n",
            ["DERIVED_KEY_TRANSITION_UNSAFE"],
            True,
        ),
        (
            "public-contract-v4-drift",
            gen.PUBLIC_CONTRACT_V4_PATH,
            lambda raw: raw + b" ",
            ["PUBLIC_QUERY_CONTRACT_DRIFT"],
            False,
        ),
        (
            "public-contract-v1-drift",
            gen.FROZEN_CONTRACT_SNAPSHOTS[0][0],
            lambda raw: raw + b" ",
            ["PUBLIC_QUERY_CONTRACT_DRIFT"],
            False,
        ),
        (
            "adr-0005-edited",
            gen.ADR_PATH,
            lambda raw: raw + b"\nedit\n",
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "frozen-benchmark-edited",
            gen.FROZEN_BENCHMARK_PATH,
            lambda raw: raw + b"\n// edit\n",
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "schema-opened",
            gen.SCHEMA_PATH,
            lambda raw: json.dumps({**json.loads(raw), "additionalProperties": True}).encode("utf-8"),
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "nested-schema-opened",
            gen.SCHEMA_PATH,
            _open_nested_schema,
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "pattern-properties-opened",
            gen.SCHEMA_PATH,
            _open_pattern_properties,
            ["CORRECTNESS_GATE_RED"],
            True,
        ),
        (
            "allof-composed-schema-opened",
            gen.SCHEMA_PATH,
            _open_allof_schema,
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "untyped-empty-schema-opened",
            gen.SCHEMA_PATH,
            _untyped_open_schema,
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "array-with-unconstrained-items",
            gen.SCHEMA_PATH,
            _open_array_items,
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "untyped-value-with-closed-object-keyword",
            gen.SCHEMA_PATH,
            _untyped_closed_object_schema,
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "allow-all-value-schema",
            gen.SCHEMA_PATH,
            _allow_all_value_schema,
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "non-dict-predecessor-json",
            gen.DECISION_PATH,
            lambda _raw: b"[]\n",
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
        (
            "predecessor-12-2-sprint-regressed",
            gen.SPRINT_PATH,
            lambda raw: raw.replace(
                f"  {gen.STORY_12_2_KEY}: done\n".encode(),
                f"  {gen.STORY_12_2_KEY}: in-progress\n".encode(),
            ),
            ["CORRECTNESS_GATE_RED"],
            False,
        ),
    ],
)
def test_complete_fault_matrix_code_and_contract_mutations(
    repository,
    name,
    target_path,
    mutator,
    expected_blockers,
    commit_change,
):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        mutated = mutator(before[target_path])
        assert mutated != before[target_path]
        if commit_change:
            commit_mutation(repo, target_path, mutated)
        else:
            (repo / target_path).write_bytes(mutated)
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == expected_blockers, (FAULT_NOT_DETECTED, result.stderr)
        assert "Traceback" not in result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


@pytest.mark.parametrize("path", [gen.PUBLIC_CONTRACT_V4_PATH, gen.FROZEN_CONTRACT_SNAPSHOTS[0][0]])
def test_complete_fault_matrix_approved_working_snapshot_cannot_mask_committed_drift(repository, path):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        commit_mutation(repo, path, before[path] + b" ")
        (repo / path).write_bytes(before[path])
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == ["PUBLIC_QUERY_CONTRACT_DRIFT"], result.stderr
        assert path in result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


@pytest.mark.parametrize(
    "name,source_rel,old_snippet,new_snippet,bin_dir,test_dll,method_name,target_trx,expected_blocker",
    [
        (
            "real-fanout-unbounded",
            "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadStore.cs",
            "ConversationProjectedReadModels? models = entry.Value;",
            "ConversationProjectedReadModels? models = entry.Value;\n        _ = await _store.GetAsync<ConversationProjectedReadModels>(_storeOptions.StateStoreName, ConversationProjectionReadModelKeys.ConversationKey(tenantId, conversationId), cancellationToken).ConfigureAwait(false);",
            SERVER_TEST_BIN,
            "Hexalith.Conversations.Server.Tests.dll",
            "Hexalith.Conversations.Server.Tests.Projections.DerivedKeyOptimizationTests.ListAndOpenShouldUseApprovedBoundedReads",
            UNIT_TRX,
            "DERIVED_KEY_FANOUT_UNBOUNDED",
        ),
        (
            "real-invalid-state-fail-closed",
            "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadStore.cs",
            "if (entry.Value is null)\n        {\n            return ConversationProjectionIndexSnapshot.Missing;\n        }",
            "if (entry.Value is null)\n        {\n            return new ConversationProjectionIndexSnapshot { ReadState = ConversationProjectionIndexReadState.Ready };\n        }",
            SERVER_TEST_BIN,
            "Hexalith.Conversations.Server.Tests.dll",
            "Hexalith.Conversations.Server.Tests.Projections.DerivedKeyOptimizationTests.InvalidDerivedStateShouldFailClosedWithoutRepair",
            UNIT_TRX,
            "DERIVED_STATE_FAIL_CLOSED_VIOLATION",
        ),
        (
            "real-read-side-repair",
            "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadStore.cs",
            "if (entry.Value is null)\n        {\n            return ConversationProjectionIndexSnapshot.Missing;\n        }",
            "if (entry.Value is null)\n        {\n            await _store.SaveAsync(_storeOptions.StateStoreName, ConversationProjectionReadModelKeys.TenantIndexKey(tenantId), new ConversationProjectionIndexReadModel(), cancellationToken).ConfigureAwait(false);\n            return ConversationProjectionIndexSnapshot.Missing;\n        }",
            SERVER_TEST_BIN,
            "Hexalith.Conversations.Server.Tests.dll",
            "Hexalith.Conversations.Server.Tests.Projections.DerivedKeyOptimizationTests.InvalidDerivedStateShouldFailClosedWithoutRepair",
            UNIT_TRX,
            "READ_SIDE_REPAIR_ATTEMPTED",
        ),
        (
            "real-dapr-outage-reported-as-forbidden",
            "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs",
            """catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return ConversationListResult.Unavailable(query.SchemaVersion);
        }

        // A row that cannot prove""",
            """catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return ConversationListResult.Hidden(query.SchemaVersion);
        }

        // A row that cannot prove""",
            DAPR_TEST_BIN,
            "Hexalith.Conversations.AppHost.Tests.dll",
            "Hexalith.Conversations.AppHost.Tests.DerivedKeyDaprFaultTests.LatencyAndOutageShouldFailClosedWithoutRepairOverRealDaprRedis",
            DAPR_TRX,
            "DAPR_CORRECTNESS_LANE_RED",
        ),
        (
            "real-tenant-disclosure",
            "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs",
            "if (query.Page.ContinuationCursor is not null)",
            "if (false && query.Page.ContinuationCursor is not null)",
            INTEGRATION_TEST_BIN,
            "Hexalith.Conversations.IntegrationTests.dll",
            "Hexalith.Conversations.IntegrationTests.Projections.DerivedKeyLifecycleTests.TenantCollisionsShouldNeverDiscloseAcrossTenants",
            INTEGRATION_TRX,
            "TENANT_DISCLOSURE",
        ),
        (
            "real-transition-unsafe",
            "src/Hexalith.Conversations.Server/Projections/ConversationIndexGenerationToken.cs",
            "return Convert.ToHexStringLower(digest);",
            "return new string('0', 64);",
            INTEGRATION_TEST_BIN,
            "Hexalith.Conversations.IntegrationTests.dll",
            "Hexalith.Conversations.IntegrationTests.Projections.DerivedKeyLifecycleTests.LegacyV1AndV2WithoutPersistedTokenShouldMatchPersistedGenerationToken",
            INTEGRATION_TRX,
            "DERIVED_KEY_TRANSITION_UNSAFE",
        ),
        (
            "real-replay-nondeterministic",
            "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelWriter.cs",
            "return positionComparison != 0\n            ? positionComparison\n            : StringComparer.Ordinal.Compare(incomingDispatchId, existingDispatchId);",
            "return positionComparison != 0 ? positionComparison : 1;",
            INTEGRATION_TEST_BIN,
            "Hexalith.Conversations.IntegrationTests.dll",
            "Hexalith.Conversations.IntegrationTests.Projections.DerivedKeyLifecycleTests.RetriesOutOfOrderAndEqualPositionConflictsShouldConvergeDeterministically",
            INTEGRATION_TRX,
            "REPLAY_NONDETERMINISTIC",
        ),
    ],
)
def test_complete_fault_matrix_real_runtime_mutations(
    repository,
    tmp_path,
    name,
    source_rel,
    old_snippet,
    new_snippet,
    bin_dir,
    test_dll,
    method_name,
    target_trx,
    expected_blocker,
):
    """Compile real mutated production Server binaries, run real xUnit v3 tests, and verify exact proof CLI blockers."""
    repo, head_sha = repository
    before = snapshot(repo)
    assert (bin_dir / test_dll).is_file(), f"Built test assembly missing: {bin_dir / test_dll}"
    try:
        mutated_dll = _compile_mutated_server_dll(
            tmp_path / name,
            source_rel,
            old_snippet,
            new_snippet,
            bin_dir,
        )
        failed_trx = _run_mutated_test_assembly(
            tmp_path / f"{name}-run",
            bin_dir,
            test_dll,
            mutated_dll,
            method_name,
        )
        trx_bytes = failed_trx.read_bytes()
        assert expected_blocker.encode("utf-8") in trx_bytes, (
            f"{FAULT_NOT_DETECTED}: real failed TRX for {name} did not report {expected_blocker}"
        )
        (repo / target_trx).write_bytes(trx_bytes)
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == [expected_blocker, "CORRECTNESS_GATE_RED"], (FAULT_NOT_DETECTED, result.stderr)
        assert "Traceback" not in result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


READ_STORE = gen.READ_STORE_PATH
READ_SERVICE = "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadService.cs"
QUERY_HANDLER = "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs"
READ_WRITER = "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelWriter.cs"
MALFORMED_OPEN_HANDLER = "return EmitFreshnessTelemetryAndReturn(Unavailable());"
CHECK_PAGE_ERROR = """catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return ConversationListResult.Unavailable(query.SchemaVersion);
        }

        // A row that cannot prove"""


def _assert_attributed_fault(trx: bytes, method: str, blocker: str, scenario: str) -> None:
    """Reject setup, unrelated assertion and process crashes as substitutes for the named mutation."""
    root = ET.fromstring(trx)
    counters = root.find("{*}ResultSummary/{*}Counters")
    assert counters is not None, FAULT_NOT_DETECTED
    assert [counters.get(name) for name in ("total", "executed", "failed", "passed")] == ["1", "1", "1", "0"]
    results = root.findall("{*}Results/{*}UnitTestResult")
    definitions = root.findall("{*}TestDefinitions/{*}UnitTest")
    assert len(results) == len(definitions) == 1, FAULT_NOT_DETECTED
    test_result, definition = results[0], definitions[0]
    assert test_result.get("outcome") == "Failed", FAULT_NOT_DETECTED
    assert test_result.get("testId") == definition.get("id"), FAULT_NOT_DETECTED
    execution = definition.find("{*}Execution")
    test_method = definition.find("{*}TestMethod")
    assert execution is not None and test_result.get("executionId") == execution.get("id"), FAULT_NOT_DETECTED
    assert test_method is not None, FAULT_NOT_DETECTED
    cls = test_method.get("className", "").split(",", 1)[0].strip()
    assert f"{cls}.{test_method.get('name')}" == method, FAULT_NOT_DETECTED
    failure = test_result.findtext("{*}Output/{*}ErrorInfo/{*}Message") or ""
    assert f"{blocker}: {scenario}" in failure, (FAULT_NOT_DETECTED, scenario, failure)
    assert [code for code in gen.CODE_ORDER if code in failure] == [blocker], (FAULT_NOT_DETECTED, failure)


def _verify_dedicated_compiled_fault(
    repository, tmp_path, source, before_code, mutated_code, lane, method, blocker, scenario,
):
    repo, head = repository
    before_fixture = snapshot(repo)
    source_path = ROOT / source
    original_source = source_path.read_bytes()
    base_bin = ROOT / Path(gen.lane_assembly(lane)).parent
    test_assembly = Path(gen.lane_assembly(lane)).name
    server_path = base_bin / gen.SERVER_ASSEMBLY
    before_assemblies = {path: gen.sha256_bytes(path.read_bytes()) for path in (server_path, base_bin / test_assembly)}
    try:
        mutated_dll = _compile_mutated_server_dll(tmp_path / "mutation", source, before_code, mutated_code, base_bin)
        assert gen.sha256_bytes(mutated_dll.read_bytes()) != before_assemblies[server_path], FAULT_NOT_DETECTED
        trx = _run_mutated_test_assembly(tmp_path / "run", base_bin, test_assembly, mutated_dll, method).read_bytes()
        _assert_attributed_fault(trx, method, blocker, scenario)
        (repo / LANE_TRX[lane]).write_bytes(trx)
        result = run_cli(repo)
        assert result.returncode == 1, (FAULT_NOT_DETECTED, result.stdout, result.stderr)
        assert blocker_codes(result.stderr) == [blocker, gen.BLOCK_GATE], (FAULT_NOT_DETECTED, result.stderr)
        assert "Traceback" not in result.stderr
    finally:
        restore(repo, before_fixture, head)
        assert snapshot(repo) == before_fixture, FIXTURE_NOT_RESTORED
        assert source_path.read_bytes() == original_source, FIXTURE_NOT_RESTORED
        for path, digest in before_assemblies.items():
            assert gen.sha256_bytes(path.read_bytes()) == digest, FIXTURE_NOT_RESTORED


@pytest.mark.parametrize("source,before_code,mutated_code,scenario", [
    pytest.param(
        READ_STORE, "|| matchCount != 1", "|| matchCount == 0",
        "duplicate open", id="duplicate-index-row",
    ),
    pytest.param(
        READ_STORE, "|| !SameSummary(indexedSummary, models.Summary)", "|| false",
        "stale open", id="stale-detail",
    ),
    pytest.param(
        READ_STORE, "if (position > pair.Value)", "if (position < long.MinValue)",
        "advanced summary", id="advanced-watermark",
    ),
    pytest.param(
        READ_STORE, "if (!index.IsLifecycleRecord\n            || index.Lifecycle", "if (index.Lifecycle",
        "malformed schema", id="malformed-lifecycle-schema",
    ),
    pytest.param(
        READ_SERVICE, MALFORMED_OPEN_HANDLER, "return EmitFreshnessTelemetryAndReturn(Forbidden());",
        "malformed detail wrapper open", id="malformed-detail-wrapper",
    ),
    pytest.param(
        "src/Hexalith.Conversations.Server/Projections/ConversationDetailValidationHeaderConverter.cs",
        "if (schemaVersion is null\n                    || tenantId is null",
        'lifecycleState ??= "Open";\n                if (schemaVersion is null\n                    || tenantId is null',
        "list certified malformed detail (missing-lifecycle)", id="incomplete-detail-header",
    ),
    pytest.param(
        "src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexLookupConverter.cs",
        "|| !hasSchemaVersion || !hasFreshness || !hasLifecycle",
        "|| !hasSchemaVersion || (!hasFreshness && matched) || !hasLifecycle",
        "malformed targeted index (sibling-summary-missing-freshness)", id="malformed-sibling-summary",
    ),
    pytest.param(
        READ_SERVICE,
        "ProjectionTrustState.Forbidden,\n                ProjectionFreshnessReasonCode.PoisonEvent",
        "ProjectionTrustState.Rebuilding,\n                ProjectionFreshnessReasonCode.MixedGeneration",
        "misfiled open", id="misfiled-detail",
    ),
    pytest.param(
        READ_STORE, "if (dispatchReference.IsPending\n", "if (false\n",
        "pending open", id="pending-dispatch",
    ),
    pytest.param(
        READ_STORE, "|| ledger.TenantId != tenantId\n            || ledger.ConversationId != conversationId",
        "|| ledger.ConversationId != conversationId",
        "ledger tenant mismatch", id="inconsistent-ledger",
    ),
    pytest.param(
        QUERY_HANDLER, CHECK_PAGE_ERROR,
        """catch (ConversationProjectionConsistencyException)
        {
            return ConversationListResult.Hidden(query.SchemaVersion);
        }
        """ + CHECK_PAGE_ERROR,
        "corrupt bulk", id="inconsistent-bulk-response",
    ),
    pytest.param(
        READ_STORE, " || index.GenerationToken is not null)", ")",
        "v1 with GenerationToken", id="legacy-index-with-token",
    ),
    pytest.param(
        READ_STORE, "if (!index.IsLifecycleRecord\n", "if (!index.IsLifecycleRecord\n"
        "            || (index.GenerationToken is { } storedToken && storedToken.Any(char.IsWhiteSpace))\n",
        "malformed optional token must not invalidate current rows", id="malformed-optional-token",
    ),
    pytest.param(
        QUERY_HANDLER, "if (!string.Equals(cursor.Value.ProjectionGenerationToken, projectionGenerationToken, StringComparison.Ordinal))",
        "if (false && !string.Equals(cursor.Value.ProjectionGenerationToken, projectionGenerationToken, StringComparison.Ordinal))",
        "stale valid-shaped GenerationToken must not validate cursor against changed rows", id="stale-generation-token",
    ),
])
def test_complete_fault_matrix_dedicated_invalid_state(repository, tmp_path, source, before_code, mutated_code, scenario):
    _verify_dedicated_compiled_fault(
        repository, tmp_path, source, before_code, mutated_code,
        "unit", gen.EXPECTED_LANE_TESTS["unit"][0], gen.BLOCK_FAIL_CLOSED, scenario,
    )


@pytest.mark.parametrize("source,before_code,mutated_code,method_index,scenario", [
    pytest.param(
        QUERY_HANDLER,
        "bool partialGeneration = inconsistent.Count > 0 || snapshot.HasIncompleteDispatch;",
        "bool partialGeneration = inconsistent.Count > 0;",
        1, "before-detail partial write", id="partial-write-before-detail",
    ),
    pytest.param(
        READ_STORE, "if (models is null && matchCount == 0)", "if (matchCount == 0)",
        1, "after-detail partial write", id="partial-write-after-detail",
    ),
    pytest.param(
        READ_STORE,
        "IReadOnlyList<ReadModelBulkEntry<TValue>> entries = await bulkStore",
        "using var prematureDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);\n"
        "        prematureDeadline.CancelAfter(TimeSpan.FromMilliseconds(1));\n"
        "        cancellationToken = prematureDeadline.Token;\n"
        "        IReadOnlyList<ReadModelBulkEntry<TValue>> entries = await bulkStore",
        2, "page read with healthy latency", id="healthy-latency",
    ),
    pytest.param(
        QUERY_HANDLER, CHECK_PAGE_ERROR,
        CHECK_PAGE_ERROR.replace("ConversationListResult.Unavailable", "ConversationListResult.Hidden"),
        2, "page read during sidecar outage", id="mid-page-store-outage",
    ),
    pytest.param(
        READ_SERVICE, MALFORMED_OPEN_HANDLER, "return EmitFreshnessTelemetryAndReturn(Forbidden());",
        2, "detail read during sidecar outage", id="full-store-outage",
    ),
    pytest.param(
        QUERY_HANDLER, "if (!inconsistent.Contains(summary.ConversationId.Value))",
        "if (inconsistent.Count > 0)",
        3, "poisoned row disclosed on List", id="stored-poison",
    ),
    pytest.param(
        QUERY_HANDLER, CHECK_PAGE_ERROR,
        """catch (System.Text.Json.JsonException)
        {
            return ConversationListResult.Hidden(query.SchemaVersion);
        }
        """ + CHECK_PAGE_ERROR,
        3, "malformed Redis detail on List", id="malformed-redis-record",
    ),
    pytest.param(
        READ_WRITER, "if (!incoming.IsPending)\n        {",
        "if (!incoming.IsPending)\n        {\n"
        "            if (existing is { IsPending: true } && SameGeneration(existing, incoming))\n"
        "            {\n                return existing;\n            }\n",
        1, "partial write retry did not complete the dispatch", id="partial-write-retry",
    ),
    pytest.param(
        READ_WRITER, "return Compose(header, byConversation.Values, dispatches);",
        "return Compose(header, incoming.Summaries, dispatches);",
        4, "concurrent writes lost the ready index", id="concurrent-write-loss",
    ),
])
def test_complete_fault_matrix_dedicated_dapr(repository, tmp_path, source, before_code, mutated_code, method_index, scenario):
    _verify_dedicated_compiled_fault(
        repository, tmp_path, source, before_code, mutated_code,
        "dapr", gen.EXPECTED_LANE_TESTS["dapr"][method_index], gen.BLOCK_DAPR, scenario,
    )


def test_complete_fault_matrix_real_public_contract_ordering_mutation(tmp_path):
    source = "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs"
    before = (ROOT / source).read_bytes()
    mutated_dll = _compile_mutated_server_dll(
        tmp_path / "public-ordering",
        source,
        "StringComparer.Ordinal.Compare(left.ConversationId.Value, right.ConversationId.Value)",
        "StringComparer.Ordinal.Compare(right.ConversationId.Value, left.ConversationId.Value)",
        CONTRACTS_TEST_BIN,
    )
    run_root = tmp_path / "public-ordering-run"
    for relative in (
        "Hexalith.Conversations.slnx",
        gen.PUBLIC_CONTRACT_V4_PATH,
        *(path for path, _ in gen.FROZEN_CONTRACT_SNAPSHOTS),
    ):
        target = run_root / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / relative, target)
    trx = _run_mutated_test_assembly(
        run_root,
        CONTRACTS_TEST_BIN,
        "Hexalith.Conversations.Contracts.Tests.dll",
        mutated_dll,
        "Hexalith.Conversations.Contracts.Tests.PublicQueryCompatibilityTests.DerivedKeyOptimizationShouldPreserveQueryContract",
    )
    result = trx.read_bytes()
    assert [code for code in gen.CODE_ORDER if code.encode("ascii") in result] == [gen.BLOCK_CONTRACT], (
        FAULT_NOT_DETECTED, result
    )
    assert (ROOT / source).read_bytes() == before, FIXTURE_NOT_RESTORED


def test_complete_fault_matrix_normalized_source_bytes(repository):
    repo, head_sha = repository
    before = snapshot(repo)
    path = "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs"
    try:
        git_run(repo, "config", "core.autocrlf", "true")
        (repo / path).write_bytes(before[path].replace(b"\r\n", b"\n").replace(b"\n", b"\r\n"))
        result = run_cli(repo)
        assert result.returncode == 0, (result.stdout, result.stderr)
        assert (repo / gen.JSON_PATH).read_bytes() == before[gen.JSON_PATH]
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def test_complete_fault_matrix_measurement_uses_committed_snapshot(repository, tmp_path):
    repo, head_sha = repository
    before = snapshot(repo)
    path = "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs"
    try:
        (repo / path).write_bytes(before[path] + b"\n// dirty source\n")
        checkout = tmp_path / "committed-snapshot"
        measurement.checkout_snapshot(repo, checkout, head_sha, [])
        measurement.assert_snapshot(checkout, head_sha)
        assert (checkout / path).read_bytes() == before[path]

        (checkout / path).write_bytes(before[path] + b"\n// dirty snapshot\n")
        with pytest.raises(ValueError, match="Build input changed"):
            measurement.assert_snapshot(checkout, head_sha)
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def test_measurement_restores_pinned_tool_before_prepare_build(repository, tmp_path, monkeypatch):
    repo, head_sha = repository
    build_calls = []
    prepare_started = RuntimeError("stop after checking prepare-build")

    def restore_tool(checkout, *args, **_kwargs):
        build_calls.append((checkout, args))

    def prepare_build(args, *, cwd, **_kwargs):
        build_calls.append((cwd, args))
        raise prepare_started

    # Provision the snapshot with real Git before replacing later subprocess work.
    checkout = tmp_path / "fresh"
    measurement.checkout_snapshot(repo, checkout, head_sha, [])
    monkeypatch.setattr(measurement, "checkout_snapshot", lambda *_: None)
    monkeypatch.setattr(measurement, "assert_snapshot", lambda *_: None)
    monkeypatch.setattr(measurement.proof, "read_root_submodules", lambda *_: [])
    monkeypatch.setattr(measurement, "run", restore_tool)
    monkeypatch.setattr(measurement.subprocess, "run", prepare_build)
    with pytest.raises(RuntimeError) as thrown:
        measurement.measure(repo, checkout, head_sha, tmp_path, tmp_path)
    assert thrown.value is prepare_started
    assert build_calls[0] == (checkout, ("dotnet", "tool", "restore"))
    assert build_calls[1][0] == checkout
    assert build_calls[1][1][:6] == ("dotnet", "tool", "run", "hexalith-module", "--", "prepare-build")


@pytest.mark.parametrize(
    "suite,expected_error",
    [
        ('<testsuite tests="0"/>', "contains no tests"),
        ('<testsuite tests="1" skipped="1"><testcase><skipped/></testcase></testsuite>', "non-passing tests"),
        ('<testsuite tests="1"><testcase><skipped/></testcase></testsuite>', "non-passing tests"),
        ('<testsuite tests="2"><testcase/></testsuite>', "inconsistent counts"),
    ],
)
def test_complete_fault_matrix_measurement_rejects_non_passing_junit(tmp_path, suite, expected_error):
    result = tmp_path / "matrix.xml"
    result.write_text(f"<testsuites>{suite}</testsuites>", encoding="utf-8")
    with pytest.raises(ValueError, match=expected_error):
        measurement.verify_fault_matrix_result(result, ("test_complete_fault_matrix_case",))


def test_measurement_accepts_passing_junit(tmp_path):
    result = tmp_path / "matrix.xml"
    result.write_text(
        f'<testsuite tests="1"><testcase classname="{measurement.MATRIX_CASE_CLASS}" name="case[first]"/></testsuite>',
        encoding="utf-8",
    )
    measurement.verify_fault_matrix_result(result, ("case[first]",))


@pytest.mark.parametrize("fault", [
    "valid", "missing", "incomplete", "duplicate-scale", "unexpected-scale", "missing-workload",
    "duplicate-field", "malformed-field", "nonpositive-alloc", "fractional-store-count", "nonfinite-us", "zero-us",
])
def test_complete_fault_matrix_bounded_read_scale_profiles(fault):
    profiles = [
        f"SCALE_PROFILE|rows={rows}|listP1_us=1.1|listP1_alloc=1|listP2_us=2.2|listP2_alloc=2|open_us=3.3"
        "|open_alloc=3|fullWrite_us=4.4|fullWrite_alloc=4|fullWrite_reads=1|fullWrite_writes=2"
        for rows in (100, 1_000, 10_000)
    ]
    if fault == "missing":
        profiles.clear()
    elif fault == "incomplete":
        profiles.pop()
    elif fault == "duplicate-scale":
        profiles.append(profiles[0])
    elif fault == "unexpected-scale":
        profiles[0] = profiles[0].replace("rows=100", "rows=250")
    elif fault == "missing-workload":
        profiles[0] = profiles[0].replace("|listP2_alloc=2", "")
    elif fault == "duplicate-field":
        profiles[0] += "|fullWrite_reads=2"
    elif fault == "malformed-field":
        profiles[0] = profiles[0].replace("fullWrite_alloc=4", "fullWrite_alloc")
    elif fault == "nonpositive-alloc":
        profiles[0] = profiles[0].replace("open_alloc=3", "open_alloc=-3")
    elif fault == "fractional-store-count":
        profiles[0] = profiles[0].replace("fullWrite_writes=2", "fullWrite_writes=2.5")
    elif fault == "nonfinite-us":
        profiles[0] = profiles[0].replace("listP1_us=1.1", "listP1_us=NaN")
    elif fault == "zero-us":
        profiles[0] = profiles[0].replace("fullWrite_us=4.4", "fullWrite_us=0.0")
    trx = make_trx("bounded-reads", "1" * 40).replace(
        b"</TextMessages>", ("".join(f"<Message>{line}</Message>" for line in profiles) + "</TextMessages>").encode(),
    )
    if fault == "valid":
        measurement.verify_scale_profiles(trx)
    else:
        with pytest.raises(ValueError, match="SCALE_PROFILE"):
            measurement.verify_scale_profiles(trx)


@pytest.mark.parametrize("actual", [("case[first]",), ("case[first]", "case[unrelated]"), ("case[first]", "case[first]")])
def test_complete_fault_matrix_measurement_rejects_wrong_case_identities(tmp_path, actual):
    result = tmp_path / "matrix.xml"
    cases = "".join(f'<testcase classname="{measurement.MATRIX_CASE_CLASS}" name="{name}"/>' for name in actual)
    result.write_text(f'<testsuite tests="{len(actual)}">{cases}</testsuite>', encoding="utf-8")
    with pytest.raises(ValueError, match="exactly the inventoried cases"):
        measurement.verify_fault_matrix_result(result, ("case[first]", "case[second]"))


def test_complete_fault_matrix_crlf_sprint_status(repository):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        crlf_sprint = before[gen.SPRINT_PATH].replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
        (repo / gen.SPRINT_PATH).write_bytes(crlf_sprint)
        result = run_cli(repo)
        assert result.returncode == 0, (result.stdout, result.stderr)
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED


def _strip_rollback_boundary(repo: Path) -> None:
    contract = json.loads((repo / gen.CONTRACT_PATH).read_bytes())
    del contract["rollback"]["boundary"]
    (repo / gen.CONTRACT_PATH).write_text(json.dumps(contract, indent=2) + "\n", encoding="utf-8")


def _replace_schema_reference(repo: Path, reference: str) -> None:
    path = repo / gen.SCHEMA_PATH
    schema = json.loads(path.read_bytes())
    schema["properties"]["lanes"]["properties"]["unit"]["$ref"] = reference
    path.write_text(json.dumps(schema), encoding="utf-8")


@pytest.mark.parametrize(
    "name,setup,expected_code",
    [
        ("unresolved-schema-reference", lambda repo: _replace_schema_reference(repo, "#/$defs/missingLane"), "INPUT_UNAVAILABLE"),
        ("reference-to-non-schema", lambda repo: _replace_schema_reference(repo, "#/title"), "INPUT_UNAVAILABLE"),
        ("malformed-trx", lambda repo: (repo / UNIT_TRX).write_bytes(b"<not-xml"), "INPUT_UNAVAILABLE"),
        ("non-object-story-contract", lambda repo: (repo / gen.CONTRACT_PATH).write_bytes(b"[]\n"), "INPUT_UNAVAILABLE"),
        ("missing-rollback-boundary", _strip_rollback_boundary, "INPUT_UNAVAILABLE"),
        ("shallow-history", lambda repo: (repo / ".git/shallow").write_text(gen.STORY_12_1_COMMIT + "\n", encoding="utf-8"), "HISTORY_UNAVAILABLE"),
        ("missing-history", lambda repo: (repo / ".git/objects/info/alternates").write_text("", encoding="utf-8"), "HISTORY_UNAVAILABLE"),
    ],
)
def test_complete_fault_matrix_blocked_conditions(repository, name, setup, expected_code):
    repo, head_sha = repository
    before = snapshot(repo)
    try:
        setup(repo)
        result = run_cli(repo)
        assert result.returncode == 2 and result.stdout.strip() == "BLOCKED", (result.returncode, result.stderr)
        assert blocker_codes(result.stderr) == [expected_code], result.stderr
        assert "Traceback" not in result.stderr
    finally:
        restore(repo, before, head_sha)
    assert snapshot(repo) == before, FIXTURE_NOT_RESTORED
