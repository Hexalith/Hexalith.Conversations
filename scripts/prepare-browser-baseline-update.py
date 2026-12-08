#!/usr/bin/env python3
"""Write a Git patch that updates the reviewed baselines from a passing Admin Web run."""

import argparse
import hashlib
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path, PurePosixPath

REPOSITORY = Path(__file__).resolve().parents[1]
EVIDENCE = Path("_bmad-output/initiative-conversations/evidence")
BASELINES = {
    "responsive": EVIDENCE / "3-8a-responsive-layout-mobile-safe-triage",
    "accessibility": EVIDENCE / "3-8b-accessibility-tree-keyboard-screen-reader-safety",
}
GENERATED_FILES = {
    "responsive": (
        "evidence-summary.md",
        "fixture-matrix.json",
        "safe-telemetry-label-scan.json",
        "viewport-matrix.json",
    ),
    "accessibility": (
        "accessible-name-scan.json",
        "accessibility-matrix.json",
        "aria-snapshots.json",
        "evidence-summary.md",
        "fixture-matrix.json",
        "focus-order-trace.json",
    ),
}


def run_file(run: Path, relative_path: Path) -> Path:
    source = (run / relative_path).resolve(strict=True)
    if not source.is_relative_to(run) or not source.is_file():
        raise ValueError(f"Expected a generated file inside the run: {relative_path}")
    return source


def copy_run_file(lane: Path, relative_path: Path, target: Path, manifest: dict[str, str]) -> None:
    data = run_file(lane, relative_path).read_bytes()
    if hashlib.sha256(data).hexdigest() != manifest.pop(relative_path.as_posix(), None):
        raise ValueError(f"Evidence differs from the passing manifest: {lane.name}/{relative_path}")
    if relative_path.suffix in {".json", ".md"}:
        data = data.replace(b"\r\n", b"\n")
    target.write_bytes(data)


def prepare_responsive_screenshots(lane: Path, target: Path, manifest: dict[str, str]) -> None:
    matrix = target / "viewport-matrix.json"
    rows = json.loads(matrix.read_text(encoding="utf-8"))
    screenshots = set()
    for row in rows:
        if "ScreenshotPath" not in row:
            continue
        screenshot = row["ScreenshotPath"]
        path = PurePosixPath(screenshot)
        if (
            len(path.parts) != 2
            or path.parts[0] != "screenshots"
            or path.suffix != ".png"
            or path.as_posix() != screenshot
            or "\\" in screenshot
            or ":" in screenshot
        ):
            raise ValueError(f"Invalid responsive screenshot path: {screenshot}")
        screenshots.add(Path(screenshot))
        row["ScreenshotPath"] = (BASELINES["responsive"] / screenshot).as_posix()

    if not screenshots:
        raise ValueError("The responsive run contains no screenshot references.")
    (target / "screenshots").mkdir()
    for screenshot in sorted(screenshots):
        copy_run_file(lane, screenshot, target / screenshot, manifest)
    matrix.write_bytes(json.dumps(rows, indent=2).encode("utf-8"))


def copy_reviewed_file(base: str, path: Path, target: Path) -> None:
    data = subprocess.check_output(["git", "show", f"{base}:{path.as_posix()}"], cwd=REPOSITORY)
    target.write_bytes(data)


def prepare_baseline_patch(run: Path) -> bytes:
    base = subprocess.check_output(["git", "rev-parse", "--verify", "HEAD"], cwd=REPOSITORY, text=True).strip()
    run_id = None
    with tempfile.TemporaryDirectory(prefix="browser-baselines-") as directory:
        workspace = Path(directory)
        for lane, baseline in BASELINES.items():
            lane_path = run / lane
            marker = lane_path / "passed.json"
            if not marker.is_file() or lane_path.is_symlink():
                raise ValueError(f"Passing browser evidence is required for the {lane} lane.")
            manifest = json.loads(run_file(lane_path, Path("passed.json")).read_text(encoding="utf-8"))
            if (
                not isinstance(manifest, dict)
                or not isinstance(manifest.get("RunId"), str)
                or not manifest["RunId"]
                or not isinstance(manifest.get("Files"), dict)
            ):
                raise ValueError(f"Invalid passing manifest for the {lane} lane.")
            if run_id is not None and run_id != manifest["RunId"]:
                raise ValueError("Responsive and accessibility evidence must come from the same run.")
            run_id = manifest["RunId"]
            files = manifest["Files"]

            before = workspace / "a" / baseline
            after = workspace / "b" / baseline
            before.mkdir(parents=True)
            after.mkdir(parents=True)
            for name in GENERATED_FILES[lane]:
                copy_reviewed_file(base, baseline / name, before / name)
                copy_run_file(lane_path, Path(name), after / name, files)
            if lane == "responsive":
                prepare_responsive_screenshots(lane_path, after, files)
            if files:
                raise ValueError(f"Unexpected files in the passing manifest for the {lane} lane.")

        responsive = BASELINES["responsive"]
        screenshot_directory = responsive / "screenshots"
        tracked = subprocess.check_output(
            ["git", "ls-tree", "-r", "--name-only", "-z", base, "--", screenshot_directory.as_posix()],
            cwd=REPOSITORY,
        )
        for name in tracked.split(b"\0")[:-1]:
            path = Path(os.fsdecode(name))
            if path.parent == screenshot_directory and path.suffix == ".png":
                before = workspace / "a" / path
                before.parent.mkdir(parents=True, exist_ok=True)
                copy_reviewed_file(base, path, before)

        diff = subprocess.run(
            ["git", "diff", "--no-index", "--no-ext-diff", "--no-textconv", "--binary", "--no-prefix", "--", "a", "b"],
            cwd=workspace,
            stdout=subprocess.PIPE,
            check=False,
        )
        if diff.returncode not in (0, 1) or (diff.returncode == 1 and not diff.stdout):
            raise ValueError(f"Failed to prepare the baseline diff (git diff exit {diff.returncode}).")
        return diff.stdout


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("run_directory", type=Path, help="Evidence directory reported by the Admin Web tests.")
    args = parser.parse_args()
    try:
        patch = prepare_baseline_patch(args.run_directory.resolve())
    except (OSError, ValueError, TypeError, subprocess.CalledProcessError) as error:
        parser.exit(1, f"Browser baseline update failed: {error}\n")

    sys.stdout.buffer.write(patch)


if __name__ == "__main__":
    main()
