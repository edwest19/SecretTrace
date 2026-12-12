# Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
# Adapted from SecretModel's tools/breaks/run_breaks.py, also written by Claude.
#
# Runs the deliberate breaks in docs/verification/breaks.json and records what each made fail, so every
# test is seen failing against broken code (CLAUDE.md, docs/VERIFICATION.md negative controls).
#
#   python3 -I tools/breaks/run_breaks.py --repo . --work <new folder outside the repository> \
#       --breaks docs/verification/breaks.json --record docs/verification/break-run.json \
#       --where "<where it ran>" [--ids ID,ID,...] [--allow-uncommitted]
#
# The runner copies the repository into --work (leaving out .git, bin, obj, TestResults and trx) and never
# edits the repository itself. In the copy it builds and runs the whole suite once unbroken (the baseline,
# which must pass), then for each break: replaces each edit's "old" text, which must occur exactly once in
# its file, with its "new" text; builds; runs the whole suite; records which test methods failed and whether
# every test named in "expect" was among them; and puts the files back.
# Needs Python 3 (standard library only) and the .NET SDK on PATH.

import argparse
import datetime
import json
import os
import platform
import shutil
import subprocess
import sys
import time
import xml.etree.ElementTree as ET

TRX = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"
SKIP = {".git", "bin", "obj", "TestResults", "trx"}
TEST_PROJECT = os.path.join("tests", "SecretTrace.Tests")


def run(args, cwd, timeout=None):
    return subprocess.run(args, cwd=cwd, capture_output=True, text=True, timeout=timeout)


def build_and_test(copy, tag):
    build = run(["dotnet", "build", TEST_PROJECT, "-c", "Release", "-nologo", "-v", "q"], copy)
    if build.returncode != 0:
        errors = sorted({line.strip() for line in build.stdout.splitlines() if " error " in line})
        return {"build_exit": build.returncode, "errors": errors[:3]}

    trx_dir = os.path.join(copy, "trx")
    trx_name = tag + ".trx"
    run(["dotnet", "test", TEST_PROJECT, "-c", "Release", "--no-build", "--results-directory", trx_dir,
         "--logger", "trx;LogFileName=" + trx_name], copy, timeout=1200)

    root = ET.parse(os.path.join(trx_dir, trx_name)).getroot()
    methods = {}
    for unit in root.iter(TRX + "UnitTest"):
        m = unit.find(TRX + "TestMethod")
        methods[unit.get("id")] = m.get("className").split(".")[-1] + "." + m.get("name")
    outcomes = [(methods[r.get("testId")], r.get("outcome")) for r in root.iter(TRX + "UnitTestResult")]
    failed = sorted({name for name, outcome in outcomes if outcome != "Passed"})
    return {"build_exit": 0, "total_cases": len(outcomes), "failed_cases": len(failed), "failed_tests": failed}


def main():
    p = argparse.ArgumentParser(description="Runs deliberate breaks and records what each made fail.")
    p.add_argument("--repo", required=True)
    p.add_argument("--work", required=True)
    p.add_argument("--breaks", required=True)
    p.add_argument("--record", required=True)
    p.add_argument("--where", required=True)
    p.add_argument("--ids", default="")
    p.add_argument("--allow-uncommitted", action="store_true",
                   help="Run on a working tree with uncommitted changes; the record then says so.")
    a = p.parse_args()

    repo = os.path.abspath(a.repo)
    work = os.path.abspath(a.work)
    if os.path.commonpath([repo, work]) == repo:
        sys.exit("--work must be outside the repository.")
    if os.path.exists(work) and os.listdir(work):
        sys.exit("--work must be a new or empty folder.")
    dirty = bool(run(["git", "status", "--porcelain"], repo).stdout.strip())
    if dirty and not a.allow_uncommitted:
        sys.exit("The repository has uncommitted changes; commit them or pass --allow-uncommitted.")
    commit = run(["git", "rev-parse", "HEAD"], repo).stdout.strip() + ("+uncommitted" if dirty else "")

    with open(a.breaks, encoding="utf-8") as f:
        breaks = json.load(f)
    wanted = [i for i in a.ids.split(",") if i]
    if wanted:
        unknown = sorted(set(wanted) - {b["id"] for b in breaks})
        if unknown:
            sys.exit("Not in the break list: " + ", ".join(unknown))
        breaks = [b for b in breaks if b["id"] in wanted]

    shutil.copytree(repo, work, ignore=lambda _, names: [n for n in names if n in SKIP], dirs_exist_ok=True)
    baseline = build_and_test(work, "baseline")
    if baseline.get("build_exit") != 0 or baseline.get("failed_cases") != 0:
        sys.exit("The baseline must build and pass: " + json.dumps(baseline))
    print(f"baseline: {baseline['total_cases']} test cases passed", flush=True)

    sdk = run(["dotnet", "--version"], work).stdout.strip()
    record = {
        "commit": commit,
        "date": datetime.datetime.now(datetime.timezone.utc).date().isoformat(),
        "where": a.where,
        "os": platform.platform(),
        "sdk": sdk,
        "baseline": {"total_cases": baseline["total_cases"], "failed_cases": 0},
        "breaks": [],
    }

    for b in breaks:
        started = time.monotonic()
        entry = {"id": b["id"], "requirement": b["requirement"]}
        originals = {}
        try:
            for e in b["edits"]:
                path = os.path.join(work, e["file"])
                with open(path, encoding="utf-8", newline="") as f:
                    text = f.read()
                originals.setdefault(path, text)
                if text.count(e["old"]) != 1:
                    sys.exit(f"{b['id']}: the old text occurs {text.count(e['old'])} times in {e['file']}, not once.")
                with open(path, "w", encoding="utf-8", newline="") as f:
                    f.write(text.replace(e["old"], e["new"]))
            entry.update(build_and_test(work, b["id"]))
        finally:
            for path, text in originals.items():
                with open(path, "w", encoding="utf-8", newline="") as f:
                    f.write(text)
        entry["expected_failures_seen"] = entry.get("build_exit") == 0 and set(b["expect"]) <= set(entry.get("failed_tests", []))
        entry["seconds"] = round(time.monotonic() - started)
        record["breaks"].append(entry)
        with open(a.record, "w", encoding="utf-8", newline="\n") as f:
            json.dump(record, f, indent=1, ensure_ascii=False)
            f.write("\n")
        result = f"build failed {entry['errors']}" if entry["build_exit"] else f"{entry['failed_cases']} failed"
        print(f"{b['id']}: {result}; expected failures seen: {entry['expected_failures_seen']}", flush=True)


if __name__ == "__main__":
    main()
