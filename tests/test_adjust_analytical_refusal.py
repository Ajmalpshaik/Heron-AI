#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
ADJUST_ANALYTICAL_ELEMENTS says WHAT Revit said when it refuses a move.

    python tests/test_adjust_analytical_refusal.py

WHY THIS EXISTS
---------------
Row 5b-2185 (GitHub issue #1847). On Revit 2024, 2026-12-05, every
analytical member handed to the card came back "Revit would not change it:
A managed exception was thrown by Revit or by one of its external
applications" - Revit's wrapper words, not its reason. Version 1 printed
`ex.Message` alone, so nobody could say what Revit refused.

Version 2 names the kind of error and Revit's inner message, says the
member's line is where it was, and - when every one is refused - adds one
plain finding that nothing moved. This pins that, so undoing it turns this
red.

WHAT IT CHECKS
  1. The card is DRAFT at version 2.
  2. The catch reads the inner exception's message and kind, and writes both
     into `skipped` beside the element, saying it is where it was.
  3. A count of Revit's refusals feeds one finding when nothing moved.
  4. The test plan has a case for the refusal.

Comments are removed before the C# is read, so a rule described in words does
not count.

WHAT IT CANNOT DO
Run it. WHY Revit 2024 refuses is NEEDS REAL REVIT - NEEDS-CHECKING Group MG,
item MG7.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARD = os.path.join(ROOT, "brain", "fragments", "adjust-analytical-elements")

failures = []
passes = [0]


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if ok:
        passes[0] += 1
    else:
        failures.append(what)


def read(*parts):
    with io.open(os.path.join(CARD, *parts), encoding="utf-8") as handle:
        return handle.read()


def code_of():
    """The card's C# with // and /* */ comments removed - strings kept."""
    text = read("impl", "any", "fragment.cs")
    out, i, n = [], 0, len(text)
    while i < n:
        c = text[i]
        if c == '"':
            j = i + 1
            while j < n and text[j] != '"':
                j += 2 if text[j] == "\\" else 1
            out.append(text[i:j + 1])
            i = j + 1
        elif text.startswith("//", i):
            j = text.find("\n", i)
            i = n if j < 0 else j
        elif text.startswith("/*", i):
            j = text.find("*/", i)
            i = n if j < 0 else j + 2
        else:
            out.append(c)
            i += 1
    return re.sub(r"\s+", " ", "".join(out))


print("1. The card: DRAFT at version 2")
card = read("fragment.yaml")
status = re.search(r"^heron-status:\s*(\S+)", card, re.M)
version = re.search(r"^version:\s*(\d+)", card, re.M)
status = status.group(1) if status else None
version = int(version.group(1)) if version else None
check(status == "DRAFT" and version == 2,
      "adjust-analytical-elements is DRAFT at version 2 (read %s %s)" % (status, version))

print("2. The catch keeps Revit's own words and the kind of error")
code = code_of()
catch = re.search(r"catch \(Exception (\w+)\) \{(.*?)\} \} if \(refusedByRevit > 0", code)
check(catch is not None, "the per-element catch is found, followed by the refusal finding")
body = catch.group(2) if catch else ""
ex = catch.group(1) if catch else "ex"
check(("%s.InnerException" % ex) in body, "the catch reads the inner exception")
check(re.search(r"GetType\(\)\.Name", body) is not None, "the catch names the kind of error")
check("Revit refused to change its" in body and "it is where it was" in body,
      "skipped says Revit refused and the element is where it was")
check(re.search(r"Revit said \(\" \+ kind \+ \"\): \" \+ why", body) is not None,
      "skipped carries the kind and Revit's words")
check(not re.search(r"Revit would not change it: \" \+ \w+\.Message\);", code),
      "version 1's wrapper-only line is gone")

print("3. One finding when Revit refused every one")
check("var refusedByRevit = 0;" in code and "refusedByRevit++;" in body,
      "each refusal by Revit is counted")
fin = re.search(r"if \(refusedByRevit > 0 && adjusted == 0\) findings\.Add\(\"Revit refused every", code)
check(fin is not None, "a finding says Revit refused every one when nothing moved")

print("4. The test plan has the case")
cases = read("tests", "cases.yaml")
check("5b-2185" in cases and "A managed exception was thrown by Revit" in cases,
      "cases.yaml has the refusal case of row 5b-2185")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
