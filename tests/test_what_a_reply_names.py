#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A reply names the thing, and prints no code of its own.

    python tests/test_what_a_reply_names.py

Three replies seen on Revit 2024, 2026-12-27:
  1. SHOW_ANALYSIS_HEATMAP said `values` "was never supplied" to a caller who had
     typed it, and nothing said a map of values cannot be typed, or which tool
     leaves it (row 5b-2437);
  2. REPORT_BROWSER_ORGANIZATION wrote "(parameter -1005163)" for a folder
     parameter's name (row 5b-2439);
  3. every WRITE_ELEMENT_PARAMETERS reply began with a list of Revit's colour
     parameters, which is the card's code and no answer;
  4. FIND_DUPLICATE_ELEMENTS on 2,102 air terminals answered with 266,412
     characters, two of the card's own working tables printed whole (row 5b-2443).

EXITS 3 when the MCP server will not import here (no MCP SDK), after everything
that does not need it - NOT RUN, which is not a pass.

WHAT IT CANNOT DO: run in Revit. Those are the checks in NEEDS-CHECKING group UK.
"""

import io
import os
import re
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for part in (("mcp", "client"), ("mcp", "server"), ("brain",)):
    sys.path.insert(0, os.path.join(ROOT, *part))
os.environ.setdefault("HERON_KNOWLEDGE", tempfile.mkdtemp(prefix="heron-reply-names-"))

import heron_bridge_client as bridge                              # noqa: E402
import heron_fragment_values as values                            # noqa: E402

FAILURES = []
CARDS = os.path.join(ROOT, "brain", "fragments")
UNBOUND = ("Cannot run: 'values (IDictionary<ElementId, double>)' was never supplied. "
           "Nothing is selected.")


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)


def read(*parts):
    with io.open(os.path.join(CARDS, *parts), encoding="utf-8") as handle:
        return handle.read()


def main():
    paths = [os.path.join(CARDS, name, "fragment.yaml") for name in sorted(os.listdir(CARDS))]
    heat = bridge.fragment_needs(os.path.join(CARDS, "show-analysis-heatmap", "fragment.yaml"))
    count = bridge.fragment_needs(os.path.join(CARDS, "group-and-count", "fragment.yaml"))
    told = getattr(values, "_only_from_a_step_lines", None)

    print("1. An input that is a map from an earlier step")
    if told is None:
        check(False, "the reply says a map cannot be typed")
    else:
        said = "\n".join(told(heat, UNBOUND, paths))
        check("'values' cannot be typed" in said, "it cannot be typed: %r" % said)
        check("DIMENSION_ROOMS" not in said and "cannot be done through Heron" in said,
              "a tool that DRAWS is not named as the way to fill it, and the end is said")
        said = "\n".join(told(count, "Cannot run: 'values (IDictionary<ElementId, string>)' "
                                     "was never supplied.", paths))
        check("Run READ_ELEMENT_PARAMETERS through revit_read first" in said
              and "expect_from" in said, "the tool that leaves it is named: %r" % said)
        check(told(heat, "Cannot run: 'elements (IList<Element>)' was never supplied.", paths)
              == [], "nothing about a map the refusal does not name")
        check(told([{"name": "values", "type": "IDictionary<string, string>",
                     "source": "request"}], "'values' was never supplied", paths) == [],
              "nor about one that IS typed")
        check("could not be read" in "\n".join(told(heat, UNBOUND, [])),
              "cards that cannot be read are said, not taken for none")
    typed = "\n".join(values._never_read_lines(["values"], heat))
    check("only from an earlier step" in typed and "fills it itself" not in typed,
          "a map that was typed is not said to be filled by Heron itself: %r" % typed)

    print("2. The browser's folder parameters")
    script = read("report-browser-organization", "impl", "any", "fragment.cs")
    code = "\n".join(line for line in script.splitlines()
                     if not line.lstrip().startswith("//"))
    check('"(parameter ' not in code, "a parameter's number is never written for its name")
    check("LabelUtils.GetLabelFor((BuiltInParameter)" in code
          and "doc.GetElement(id) as ParameterElement" in code,
          "it is named by its own element, or by Revit's label")
    check(re.search(r"if \(!named\.ContainsKey\(key\)\) named\[key\] = nameWithoutItem\(", code)
          is not None,
          "and only when no item gives a name, so one parameter never has two")

    print("3. A card's own lists")
    for folder, names in (("write-element-parameters",
                           ("colourBuiltIns", "tickedWords", "untickedWords")),):
        hidden = values._script_constants(read(folder, "impl", "any", "fragment.cs"),
                                          read(folder, "fragment.yaml"))
        for name in names:
            check(name in hidden, "%s: `%s` is not printed" % (folder, name))

    print("4. A long table, and one of type names")
    many = 2100
    types = "(System.String[], System.Collections.Generic.Dictionary`2[System.String,System.Double[][]])"
    sent = {"readSoFar": dict((str(k), types) for k in range(many)),
            "endsKnown": dict((str(k), "0") for k in range(many)),
            "values": dict((str(9000 + k), "CD-%d" % k) for k in range(100)),
            "mixed": {"1": types, "2": "(System.String[], 4)", "3": "Supply"}}
    left = {"readSoFar": "%d entry(ies)" % many, "endsKnown": "%d entry(ies)" % many,
            "values": "100 entry(ies)", "mixed": "3 entry(ies)", "found": "1050"}
    shown = values._provides_lines(left, sent)
    text = "\n".join(shown)
    check("NOT PRINTED, holding code rather than data: readSoFar." in text and "Dictionary`2" not in text,
          "a table of type names, or tuples of them, is named and not printed")
    check(sum(1 for line in shown if line.endswith(": 0")) == 100
          and "... and 2000 more: the first 100 of 2100 are shown, and no run record holds the rest" in text
          and "2100 entry(ies)" in text, "a table of 2,100 stops at 100, counted, and says so")
    check(all("    %d: CD-%d" % (9000 + k, k) in shown for k in range(100)),
          "one of 100 is whole, with no such line")
    check("    1: each holds code rather than data - not printed." in shown
          and "    2: (System.String[], 4)" in shown and "    3: Supply" in shown,
          "a table with one value in it keeps every entry that holds one")
    check(len(text) < 6000, "the whole reply is %d characters" % len(text))

    print("5. The reply itself")
    try:
        import heron_mcp_server as server
    except (ImportError, SystemExit) as why:
        print("  NOT RUN: the MCP server will not import here (%s)" % why)
        return 1 if FAILURES else 3

    class Unbound(object):
        code = "needs_unbound"
        message = UNBOUND
    said = server._what_to_type(Unbound(), "SHOW_ANALYSIS_HEATMAP")
    check("'values' cannot be typed" in said and "Elements you know by ID" not in said,
          "the map's line, and not the line about elements, which were given: %r" % said)
    Unbound.message = "Cannot run: 'elements (IList<Element>)' was never supplied."
    check("Elements you know by ID" in server._what_to_type(Unbound(), "SHOW_ANALYSIS_HEATMAP"),
          "and elements that were not given still get theirs")

    if FAILURES:
        print("\n%d failure(s)." % len(FAILURES))
        return 1
    print("\nAll of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
