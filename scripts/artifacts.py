#!/usr/bin/env python3
# The one place release scripts learn where game-artifacts/2048 lives; TILEVAULT_ARTIFACTS overrides it.

import os
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ARTIFACTS = Path(os.environ.get("TILEVAULT_ARTIFACTS") or Path.home() / "Desktop" / "games" / "game-artifacts" / "2048")
BUILDS = ARTIFACTS / "builds"
RELEASE_HISTORY = ARTIFACTS / "releases" / "history"
PUBLISHING = ARTIFACTS / "docs" / "publishing"
AAB = BUILDS / "tilevault.aab"
