#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A reply stops at a length a chat can hold, and says what it left out.

Rows 5b-2444 and 5b-2488. On Revit 2024, 2026-12-27, REPORT_MODEL_GEOMETRY
answered with 2,983,916 characters and REPORT_SPACE_ENVELOPE with 807,915, each
nearly all one text of JSON that another part of Heron reads; MEASURE_ELEMENT_VOLUME
with one text of 137,295, a line for each element; REPORT_CONNECTORS with about ten
tables of 15,000. And a single element or setting was printed as its class.

  1. A text of data, a text of lines, a list of JSON rows.
  2. The whole reply: under 60,000 characters, and no sentence of the card cut.
  3. What was short before is printed as it was.
  4. A value that is only its kind.

That Heron's own tools still get the whole text is held by the same doors run in
tests/test_outcome_line.py. NONE OF THIS IS A RUN IN REVIT.

    python tests/test_a_reply_has_a_limit.py
"""

import io
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import heron_fragment_values as VALUES                         # noqa: E402

FAILURES = []


def check(condition, what):
    if not condition:
        FAILURES.append(what)
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))


def printed(*args, **named):
    return "\n".join(VALUES._provides_lines(*args, **named))


def numbered(rows):
    return dict((str(i + 1), row) for i, row in enumerate(rows))


def main():
    print("1. One long text")
    data = json.dumps({"elements": [{"id": i, "faces": [1.5] * 9} for i in range(20000)]})
    for name, reader in (("geometryJson", "revit_model_dashboard"), ("takeoffJson", "revit_building_loads"),
                         ("networkJson", "revit_sprinkler_hydraulics"),
                         ("layoutJson", "revit_sprinkler_layout")):
        text = printed({name: data, "elementCount": "20000"})
        check(len(text) < 1500 and "{:,} characters in all".format(len(data)) in text
              and "Heron's own %s" % reader in text and "elementCount" in text and "20000" in text,
              "%s: its start, its length and who reads it whole: %d characters" % (name, len(text)))
    text = printed({"otherJson": data})
    check(len(text) < 1500 and "Ask for fewer elements" in text and "Heron's own" not in text,
          "data no tool of Heron's reads says how to see less")
    text = printed({"otherJson": data}, record="run-1")
    check("heron_run_record run=run-1" in text, "and where a run record holds it, says that")

    rows = ["wall %d: 6 faces, 12 edges" % i for i in range(6000)]
    for how, joined in (("line breaks", "\n".join(rows)), ("line breaks written out", "\\n".join(rows)),
                        ("Windows line breaks", "\r\n".join(rows))):
        lines = VALUES._provides_lines({"geometry": joined})
        shown = [line.strip() for line in lines if line.startswith("    wall ")]
        said = re.search(r"\.\.\. (\d+) more line\(s\) not printed", "\n".join(lines))
        check(shown == rows[:len(shown)] and len(shown) > 100 and said is not None
              and int(said.group(1)) == len(rows) - len(shown) and len("\n".join(lines)) < 16000,
              "%s: %d lines, each whole, and the rest counted" % (how, len(shown)))
    text = printed({"note": "w" * 90000})
    check(len(text) < 16000 and "90,000 characters in all" in text, "one line with no break is cut and counted")

    spaces = [json.dumps({"space": i, "walls": "x" * 1200}) for i in range(100)]
    text = printed({"spaceRows": "134 item(s) [a, b, c, ...]"}, {}, {"spaceRows": numbered(spaces)})
    more = re.search(r"\.\.\. and (\d+) more: the first (\d+) of 134 are shown", text)
    whole = [line for line in spaces if line in text]
    check(len(text) < 16500 and more is not None and int(more.group(2)) == len(whole)
          and int(more.group(1)) == 134 - len(whole) and len(whole) > 5,
          "a list of JSON rows stops where a table does: %d shown" % len(whole))
    for total, said in ((100, "the rest is in the run record: heron_run_record run=run-1"),
                        (134, "the first 100 are in the run record: heron_run_record run=run-1")):
        text = printed({"spaceRows": "%d item(s) [a, b, c, ...]" % total}, {},
                       {"spaceRows": numbered(spaces)}, record="run-1")
        check(said in text, "of %d rows, 100 sent, it says what the run record holds" % total)

    print("2. The whole reply")
    tables = dict(("table%d" % k, dict((str(i), "connector %d" % i) for i in range(2100))) for k in range(10))
    counts = dict((name, "2100 entry(ies)") for name in tables)
    sentences = ["finding %d says what was seen and what to do about it" % i for i in range(100)]
    left = dict(counts, findings="100 item(s) [a, b, c, ...]", problems="2 item(s) [a, b]",
                refused="One element was refused: it is pinned.", total="21000")
    text = printed(left, tables, {"findings": numbered(sentences), "problems": numbered(["p one", "p two"])})
    check(len(text) <= 62000, "ten tables of 2,100 share it: %d characters" % len(text))
    check(all(one in text for one in sentences) and "p one" in text and "p two" in text
          and "it is pinned." in text and "21000" in text, "every finding, problem, refusal and count is there")
    kept = [len(re.findall(r"(?m)^    \d+: ", part)) for part in re.split(r"(?m)^  table\d", text)[1:]]
    check(len(kept) == 10 and min(kept) > 50 and max(kept) == min(kept), "each table gets the same: %s" % kept[:3])
    check(text.count("more: the first") == 10, "and each says how many are left")
    small = dict(tables, small=dict((str(i), "v%d" % i) for i in range(40)))
    text = printed(dict(counts, small="40 entry(ies)"), small)
    check("    39: v39" in text, "a short table beside them is whole")
    declared = dict(counts, notNamed="100 item(s) [a, b, c, ...]")
    text = printed(declared, tables, {"notNamed": numbered(["w%03d " % i * 60 for i in range(100)])},
                   whole=["notNamed"])
    check("w099" in text, "what the card declares a refusal is whole, whatever its name")
    long_said = "\n".join(sentences * 30)
    check(printed({"findings": long_said}).count("finding 99 ") == 30, "and one long text of findings is whole")

    print("3. As before")
    items = numbered(["wall %d" % i for i in range(100)])
    values = dict((str(9000 + i), "CD-%d" % i) for i in range(150))
    same = ({"values": "150 entry(ies)", "found": "100 item(s) [a, b, c, ...]", "report": "r " * 7000,
             "Json": '{"a": 1}'}, {"values": values}, {"found": items})
    text = printed(*same)
    check("more" not in text and "CD-149" in text and "100. wall 99" in text and "r " * 6999 in text
          and '{"a": 1}' in text, "a reply that was short enough has nothing left out")
    cut_text = "\n".join(rows)
    text = printed({"geometry": cut_text, "lines": "100 item(s) [a, b, c, ...]"}, {},
                   {"lines": numbered(rows[5000:5100])})
    check("not printed again" not in text and "wall 5050:" in text,
          "a list is never said to stand in a text that was itself cut")

    print("4. Only the kind")
    kinds = getattr(VALUES, "_only_kinds", None)
    check(kinds is not None, "there is a way to tell a value that is only its kind")
    if kinds is not None:
        for folder, given, want in (
                ("duplicate-views", {"option": "ViewDuplicateOption"}, ["option"]),
                ("filter-elements-by-category", {"category": "BuiltInCategory"}, ["category"]),
                ("create-schedule", {"schedule": "ViewSchedule", "refused": "No"}, ["schedule"]),
                ("diagnose-visibility", {"template": "ViewPlan"}, ["template"]),
                ("offset-mep-section", {"curve": "Duct", "line": "Line"}, ["curve", "line"])):
            base = os.path.join(ROOT, "brain", "fragments", folder)
            with io.open(os.path.join(base, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
                source = handle.read()
            card = os.path.join(base, "fragment.yaml")
            check(kinds(source, card, given) == want, "%s: %s" % (folder, ", ".join(want)))
            text = printed(given, kinds=want)
            check("NOT PRINTED, because the add-in sends only what kind of thing it is" in text
                  and all("%s (%s)" % (name, given[name]) in text for name in want),
                  "%s: named on one line" % folder)
            words = dict((name, "two words, %s" % given[name]) for name in want)
            check(kinds(source, card, words) == [], "%s: a value of more than one word is printed" % folder)
        script = ('string shape = "Duct";\nvar picked = chosen.Name;\nvar tool = "Place it as Line; then ask";\n'
                  "int n = 3;\nWall wall = null;\nvar said = given as string;\n")
        missing = os.path.join(ROOT, "brain", "fragments", "duplicate-views", "fragment.yaml")
        check(kinds(script, missing, {"shape": "Duct", "picked": "Duct", "tool": "Line", "n": "3", "said": "Duct",
                                      "other": "Duct", "wall": "Wall"}) == ["wall"],
              "a text that happens to be such a word is never taken for one")
    text = printed({"shape": "Duct"})
    check(re.search(r"shape\s+Duct", text) is not None, "and it prints")

    if FAILURES:
        print("\n%d failure(s)." % len(FAILURES))
        return 1
    print("\nAll of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
