# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The owner's queue sees every row, and says so when it cannot.

    python tests/test_owner_queue.py

WHY THIS SUITE EXISTS
  `tools/owner-queue.py` matched `[AR]\\d+` from the day it was written
  until 2026-09-15, so it reported 10 of the 61 open rows in
  NEEDS-CHECKING.md. Groups B, C, D, E, F, G, H, J and K matched nothing
  and were dropped BEFORE `classify` ran, so they never reached the
  UNCLASSIFIED bucket the tool's own docstring promises them.

  That is the exact failure NEEDS-CHECKING.md records against itself three
  times - "a count that quietly omits a whole group is worse than no
  count" - committed by the one tool whose whole job is not to commit it.
  It survived because nothing tested this tool.

WHAT IT PROVES
  1. EVERY OPEN ID-SHAPED ROW IS REPORTED, counted independently of the
     tool's own walk.
  2. EVERY GROUP LETTER IN THE FILE IS REPRESENTED - the check that would
     have caught the original bug.
  3. A STRUCK ROW IS CLOSED, and stays out.
  4. NOTHING IS DROPPED: a row it cannot classify goes to UNCLASSIFIED.
  5. THE GUARD FIRES when the pattern goes narrow again.
  9. EVERY DECISION STILL MARKED Proposed IS LISTED AS A THING TO DECIDE
     (row 5b-1582, the owner's answer on issue #914, 2026-12-03), counted
     independently from each file's Status line; an Accepted one is not.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

import importlib.util                                          # noqa: E402
spec = importlib.util.spec_from_file_location(
    "owner_queue", os.path.join(ROOT, "tools", "owner-queue.py"))
QUEUE = importlib.util.module_from_spec(spec)
spec.loader.exec_module(QUEUE)

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def main():
    # THE REGISTER IS ONE FILE PER GROUP SINCE 2026-09-23. Read here as the
    # page and every group file side by side - NOT through
    # tools/needs-checking-register.py, which the tool under test reads
    # through, so the list below stays derived rather than borrowed.
    folder = os.path.join(ROOT, "docs", "needs-checking")
    paths = [os.path.join(ROOT, "docs", "NEEDS-CHECKING.md")] + sorted(
        os.path.join(folder, n) for n in (os.listdir(folder) if os.path.isdir(folder) else [])
        if n.endswith(".md"))
    src = chr(10).join(io.open(path, encoding="utf-8").read() for path in paths)
    rows = QUEUE.needs_checking()
    reported = [r[0] for r in rows]

    print("1. Every open ID-shaped row is reported")
    # Derived here, not borrowed from the tool - a check that reuses the
    # thing it is checking proves the two agree and nothing else.
    every = re.findall(r"(?m)^\|\s*(~~)?\*\*([A-Z]+\d+[a-z]?)\*\*", src)
    should = [rid for struck, rid in every if not struck]
    check(should, "the file has %d open ID-shaped rows" % len(should))
    missing = sorted(set(should) - set(reported))
    check(not missing,
          "and the queue reports every one%s"
          % ("" if not missing else " - MISSING: %s" % ", ".join(missing)))
    check("!!" not in reported,
          "so the tool's own guard does not fire")

    print()
    print("2. Every group letter in the file is represented")
    # THE CHECK THAT WOULD HAVE CAUGHT THE ORIGINAL BUG.
    letters = sorted(set(re.match("[A-Z]+", rid).group(0) for rid in should))
    seen = sorted(set(re.match("[A-Z]+", rid).group(0) for rid in reported if rid != "!!"))
    check(len(letters) > 2,
          "there are %d group letters open: %s" % (len(letters),
                                                   ", ".join(letters)))
    check(seen == letters,
          "and the queue shows all of them%s"
          % ("" if seen == letters else
             " - missing %s" % ", ".join(sorted(set(letters) - set(seen)))))

    print()
    print("3. A struck row is closed and stays out")
    struck = sorted(rid for was, rid in every if was)
    check(struck, "%d rows are struck through" % len(struck))
    still = sorted(set(struck) & set(reported))
    check(not still,
          "and none is reported as waiting%s"
          % ("" if not still else " - %s" % ", ".join(still)))

    print()
    print("4. Nothing is dropped")
    buckets = set(r[2] for r in rows)
    check(buckets, "every row carries a bucket")
    check(all(r[1].strip() for r in rows),
          "and every row carries text a person can read")
    check(len(reported) == len(set(reported)),
          "no row is reported twice")

    print()
    print("5. The guard fires when the pattern goes narrow again")
    tool = io.open(os.path.join(ROOT, "tools", "owner-queue.py"),
                   encoding="utf-8").read()
    check(r"[A-Z]+\d+[a-z]?" in tool,
          "the pattern is [A-Z]+, so a group of two letters - AA, AB - is seen too")
    check("shaped" in tool and "cannot see them" in tool,
          "and the tool counts what it SHOULD have matched, separately")
    # Prove the guard by narrowing the pattern the way it used to be.
    narrowed = tool.replace(r'^\|\s*(~~)?\*\*([A-Z]+\d+[a-z]?)\*\*',
                            r'^\|\s*(~~)?\*\*([AR]\d+[a-z]?)\*\*')
    check(narrowed != tool, "narrowing it back to [AR] is a real change...")
    spec2 = importlib.util.spec_from_loader("narrowed", loader=None)
    broken = importlib.util.module_from_spec(spec2)
    broken.__dict__["__file__"] = os.path.join(ROOT, "tools", "owner-queue.py")
    exec(compile(narrowed, "owner-queue.py", "exec"), broken.__dict__)
    again = [r[0] for r in broken.needs_checking()]
    check(len(again) < len(reported),
          "...it really does report fewer rows (%d against %d)"
          % (len(again), len(reported)))
    check("!!" in again,
          "AND THE GUARD CATCHES IT - the narrowed tool reports its own "
          "blindness instead of a short list that looks complete")

    print()
    print("6. The guard fires when the pattern goes back to ONE letter")
    # FRAGMENT-ISSUES row 5b-156: one letter hid every two-letter group -
    # AA, AB and on - from the owner's queue, and a self-check that shared
    # the pattern agreed with it. The guard now counts with the wider
    # pattern, so the old narrowing is exactly what it must catch.
    one = tool.replace(r'^\|\s*(~~)?\*\*([A-Z]+\d+[a-z]?)\*\*',
                       r'^\|\s*(~~)?\*\*([A-Z]\d+[a-z]?)\*\*')
    check(one != tool, "narrowing it to one letter is a real change...")
    spec3 = importlib.util.spec_from_loader("one_letter", loader=None)
    single = importlib.util.module_from_spec(spec3)
    single.__dict__["__file__"] = os.path.join(ROOT, "tools", "owner-queue.py")
    exec(compile(one, "owner-queue.py", "exec"), single.__dict__)
    thin = [r[0] for r in single.needs_checking()]
    check(len(thin) < len(reported)
          and not any(re.match("[A-Z][A-Z]", r) for r in thin if r != "!!"),
          "...it loses every two-letter group (%d rows against %d)" % (len(thin), len(reported)))
    check("!!" in thin,
          "AND THE GUARD CATCHES IT - it counts with the wider pattern")

    print()
    print("7. One reader of a row's needs, shared with check-gaps.py (row 5b-1173)")
    spec4 = importlib.util.spec_from_file_location(
        "check_gaps_for_needs", os.path.join(ROOT, "tools", "check-gaps.py"))
    gaps = importlib.util.module_from_spec(spec4)
    spec4.loader.exec_module(gaps)
    shown = {"revit": "a real Revit", "windows": "Windows", "other": "a real Revit",
             "network": "a network that can reach a model host"}
    cases = (
        ("Group AO - tag-rooms", "| **AO7** | Windows, which nothing has tried: the same "
         "call with a window type - M_Fixed | refused |", "other"),
        ("Group K - the agent spine", "| **K2** | On the PC: `python tests/test_secrets.py`, "
         "and read the line | the case line |", "windows"),
        ("Group A - does it build", "| **A20** | On the PC, in a real chat with Heron "
         "connected and a model open: ask the six requests | each answered |", "revit"),
        ("Group K - the agent spine", "| **K3** | On a machine with a network, once one "
         "model adapter exists | it answers |", "network"),
    )
    for heading, line, want in cases:
        item = re.search(r"\*\*([A-Z]+\d+)\*\*", line).group(1)
        got = QUEUE.classify(heading + " " + line)
        check(got == want, "owner-queue files %s under %s (%s)" % (item, want, got))
        said = gaps.need_of(heading + " " + line) if hasattr(gaps, "need_of") else None
        check(said == shown[want],
              "and check-gaps under the same need, %r (%r)" % (shown[want], said))

    print()
    print("8. The dated groups AC to AF keep their own heading when a new group is added (row 5b-1861)")
    # The groups AC, AD, AE and AF open with a dated heading, not a `## Group`
    # one, and sit after the newest group in the index. Both tools read their
    # rows with the last `## Group` heading passed until 2026-11-20, so a new
    # group whose heading named a numbered document - Group OO's first one,
    # 2026-11-19 - moved twelve installer rows to ONE DOCUMENT.
    real = QUEUE.needs_checking_text()
    dated = re.search(r"(?m)^## 2026-09-21 [^\n]*STAGE 5 IS BUILT[^\n]*$", real or "")
    check(dated is not None, "the register still holds group AC's dated heading")
    if dated is not None:
        added = ("## Group ZZ - one real numbered specification document, and the clause "
                 "cited on a genuine document (2026-11-20)\n\n")
        poisoned = real[:dated.start()] + added + real[dated.start():]
        dated_row = re.compile(r"^A[C-F]\d")

        def queue_of(text):
            was = QUEUE.needs_checking_text
            QUEUE.needs_checking_text = lambda: text
            try:
                return dict((r[0], r[2]) for r in QUEUE.needs_checking() if dated_row.match(r[0]))
            finally:
                QUEUE.needs_checking_text = was

        def gaps_of(text):
            """{row: the text check-gaps asks the row's need of}. Its bucket
            alone cannot show the move - it shows a document's row and an
            unstated one alike, as a real Revit's - so the heading it reads is
            what is compared."""
            read, was = [], (gaps.needs_checking_text, gaps.waiting, gaps.need_of)
            gaps.needs_checking_text = lambda: text
            gaps.waiting = lambda what, who: None
            gaps.need_of = lambda said: read.append(said) or was[2](said)
            try:
                gaps.check_register()
            finally:
                gaps.needs_checking_text, gaps.waiting, gaps.need_of = was
            out = {}
            for said in read:
                row = re.search(r"\|\s*\*\*([A-Z]+\d+[a-z]?)\*\*", said)
                if row and dated_row.match(row.group(1)):
                    out[row.group(1)] = said[:row.start()].strip()
            return out

        before, after = queue_of(real), queue_of(poisoned)
        check(len(before) >= 4, "AC to AF have open rows to file (%d)" % len(before))
        moved = sorted(k for k in before if before[k] != after.get(k))
        check(not moved, "owner-queue files every AC to AF row as before (%s)"
              % (", ".join("%s %s->%s" % (k, before[k], after.get(k)) for k in moved) or "none moved"))
        check("document" not in after.values(),
              "and none under ONE DOCUMENT, the new group's word")
        before, after = gaps_of(real), gaps_of(poisoned)
        check(len(before) >= 4, "check-gaps lists the same rows (%d)" % len(before))
        moved = sorted(k for k in before if before[k] != after.get(k))
        check(not moved, "check-gaps files every AC to AF row as before (%s)"
              % (", ".join("%s %s->%s" % (k, before[k], after.get(k)) for k in moved) or "none moved"))
        # The other half: a row is read with its OWN group's heading, never
        # another group's - AA11 is written in Group AB's file.
        heads = QUEUE.NCR.headings_of(real) if hasattr(QUEUE.NCR, "headings_of") else {}
        check(heads.get("AC4", "").startswith("2026-09-21"),
              "AC4 is read with its own dated heading (%r)" % heads.get("AC4", "")[:40])
        check(heads.get("AA11", "").startswith("Group AA "),
              "AA11 is read with Group AA's heading, not Group AB's (%r)" % heads.get("AA11", "")[:40])

    print()
    print("9. Every Proposed decision is a thing to decide (row 5b-1582)")
    reader = getattr(QUEUE, "decisions", None)
    check(reader is not None, "the queue reads docs/decisions/")
    listed = dict((r[0], r) for r in (reader() if reader else []))
    folder = os.path.join(ROOT, "docs", "decisions")
    proposed, accepted = [], []
    for name in sorted(os.listdir(folder)):
        if not re.match(r"D-\d+[a-z]?\.md$", name):
            continue
        text = io.open(os.path.join(folder, name), encoding="utf-8").read()
        line = re.search(r"(?m)^\*\*Status:\*\*\s*(\w+)", text)
        if line and line.group(1) == "Proposed":
            proposed.append(name[:-3])
        elif line:
            accepted.append(name[:-3])
    check(proposed, "the tree has Proposed decisions to look for (%d)" % len(proposed))
    missing = [d for d in proposed if d not in listed]
    check(not missing, "every one is listed (%s missing)" % (", ".join(missing) or "none"))
    check(all(listed[d][2] == "decision" for d in proposed if d in listed),
          "each under A DECISION - needs nothing but you")
    wrong = [d for d in accepted if d in listed and listed[d][2] == "decision"]
    check(not wrong, "and no decision with another status is (%s)" % (", ".join(wrong) or "none"))

    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    print("PASS    %d open rows in the file, %d reported, none dropped"
          % (len(should), len(reported)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
