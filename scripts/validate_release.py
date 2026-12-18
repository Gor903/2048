#!/usr/bin/env python3
# Composes the project's existing checks into one PASS/BLOCKED gate before a Fastlane upload.
# Does not re-implement ReleaseTool.CIVerify — run that in Unity batchmode first.

import subprocess
import sys
from pathlib import Path

from artifacts import AAB, PUBLISHING, ROOT

PROBLEMS = []


def problem(msg):
    PROBLEMS.append(msg)


def check_artifact_exists():
    if not AAB.exists() or AAB.stat().st_size == 0:
        problem(f"{AAB} missing or empty — run ReleaseTool.CIBuild first")
        return False
    return True


def check_not_debug_signed():
    hub_versions = sorted((Path.home() / "Unity" / "Hub" / "Editor").glob("*"))
    if not hub_versions:
        problem("No Unity Editor install found under ~/Unity/Hub/Editor to locate keytool")
        return
    keytool = hub_versions[-1] / "Editor" / "Data" / "PlaybackEngines" / "AndroidPlayer" / "OpenJDK" / "bin" / "keytool"
    result = subprocess.run([str(keytool), "-printcert", "-jarfile", str(AAB)], capture_output=True, text=True)
    if result.returncode != 0:
        problem(f"keytool could not read the artifact's signing cert: {result.stderr.strip()}")
    elif "CN=Android Debug" in result.stdout:
        problem("Artifact is signed with the debug key, not the release key")


def check_version_code():
    result = subprocess.run([sys.executable, str(ROOT / "scripts" / "check_version.py")], capture_output=True, text=True)
    if result.returncode != 0:
        problem(result.stdout.strip() or "scripts/check_version.py blocked this release")


def check_store_listing():
    listing = PUBLISHING / "check-listing.py"
    result = subprocess.run([sys.executable, str(listing)], capture_output=True, text=True, cwd=PUBLISHING)
    if result.returncode != 0:
        problem(f"{listing} failed:\n" + result.stdout.strip())


def main():
    if check_artifact_exists():
        check_not_debug_signed()
    check_version_code()
    check_store_listing()

    if PROBLEMS:
        print("BLOCKED")
        for p in PROBLEMS:
            print(f"  - {p}")
        return 1

    print("PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
