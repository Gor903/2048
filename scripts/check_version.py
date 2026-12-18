#!/usr/bin/env python3
# Blocks a release when the project's versionCode was already uploaded, per the artifacts' releases/history/.

import argparse
import json
import re
import sys

from artifacts import RELEASE_HISTORY as HISTORY_DIR, ROOT

PROJECT_SETTINGS = ROOT / "ProjectSettings" / "ProjectSettings.asset"


def recorded_version_codes():
    if not HISTORY_DIR.is_dir():
        raise SystemExit(f"BLOCKED: no release history at {HISTORY_DIR}; set TILEVAULT_ARTIFACTS")
    codes = {}
    for path in sorted(HISTORY_DIR.glob("*.json")):
        record = json.loads(path.read_text(encoding="utf-8"))
        codes[record["version_code"]] = path.name
    return codes


def current_version_code():
    text = PROJECT_SETTINGS.read_text(encoding="utf-8")
    match = re.search(r"AndroidBundleVersionCode:\s*(\d+)", text)
    if not match:
        raise SystemExit("AndroidBundleVersionCode not found in ProjectSettings.asset")
    return int(match.group(1))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--version-code", type=int, help="Override instead of reading ProjectSettings.asset")
    args = parser.parse_args()

    candidate = args.version_code if args.version_code is not None else current_version_code()
    recorded = recorded_version_codes()

    if candidate in recorded:
        print(f"BLOCKED: versionCode {candidate} was already uploaded ({recorded[candidate]})")
        sys.exit(1)

    highest = max(recorded, default=0)
    if candidate <= highest:
        print(f"BLOCKED: versionCode {candidate} is not higher than the highest uploaded ({highest})")
        sys.exit(1)

    print(f"PASS: versionCode {candidate} is higher than every recorded upload (highest so far: {highest})")
    sys.exit(0)


if __name__ == "__main__":
    main()
