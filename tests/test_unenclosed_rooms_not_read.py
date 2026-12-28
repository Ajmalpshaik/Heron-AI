#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A room Revit would not read is never listed as a room at fault.

    python tests/test_unenclosed_rooms_not_read.py

FRAGMENT-ISSUES row 5b-2342 (issue #2122). SELECT_UNENCLOSED_ROOMS took an area
it could not read as 0 and a place it could not read as none, so the room came
back as never placed - and people delete those. Read as text: a refusal cannot
be arranged here, or easily in Revit.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FOLDER = os.path.join(ROOT, "brain", "fragments", "select-unenclosed-rooms")

failures = []


def check(ok, what):
    print("  %s  %s" % ("PASS" if ok else "FAIL", what))
    if not ok:
        failures.append(what)


def main():
    with open(os.path.join(FOLDER, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        code = re.sub(r"\s+", " ", " ".join(
            line for line in handle.read().splitlines() if not line.strip().startswith("//")))
    with open(os.path.join(FOLDER, "fragment.yaml"), encoding="utf-8") as handle:
        card = handle.read().replace("\r\n", "\n")

    check(int(re.search(r"(?m)^version: (\d+)", card).group(1)) >= 4,
          "its version was raised with its C#")
    check(re.search(r"- name: notRead\n(?:      #.*\n)*      role: accounting\n", card) is not None,
          "`notRead` is declared, as evidence and not a finding")
    check(not re.search(r"catch\s*(?:\([^)]*\)\s*)?\{\s*\}\s*(?:if|bool|var|double)", code)
          and "catch (Exception) { notRead.Add(spatial.Id); continue; }" in code
          and "catch (Exception) { linkNotRead++; continue; }" in code,
          "an area or a place not read is counted, here and in a link, not a fault")
    check("linkStopped = true;" in code and "linksRefused++" in code,
          "a link that would not open, or stopped giving its rooms, is said")
    # Revit's own Name for a room has its number in it (row 5b-2330).
    check("spatial.Name" in code and "spatial.Number" not in code,
          "a linked room's number is printed once, in its name")

    print("\n%d failed" % len(failures))
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
