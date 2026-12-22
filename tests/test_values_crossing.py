#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   3
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a caller types into `values` reaching the add-in whole. Runs without Revit.

A NEWLINE SEPARATES VALUES AND A SEMICOLON DOES NOT. `_values_array` used to
turn every semicolon into a line break before splitting, which is fine until a
value's own text carries one - and `overrides` always does.

OneOverride in revit/Heron.Revit.Addin/RevitFragment.cs states the separator it
expects: "SEMICOLONS BETWEEN SETTINGS, because a colour is already three
comma-separated numbers and a comma cannot do both jobs". So the two sides
disagreed about what a semicolon meant, and the Python side won - silently.

    overrides=cut-line-colour=255,0,0; projection-line-colour=255,0,0

arrived as `overrides` carrying ONLY the first setting, plus a second value
named `projection-line-colour` matching no declared need, dropped without a
word. The caller was told the whole thing had been applied.

MEASURED AGAINST A REAL MODEL on 2026-09-22: four writes asked Project1's walls
to go red in a floor plan and the walls stayed white every time, because the one
setting that survived was whichever was written first - and in a plan that was
the PROJECTION colour, which a cut wall never draws. The count came back
"overridden 1" each time, which is what made it invisible.

WHAT IT CANNOT DO: it proves the string crosses whole, not that Revit applies
it. That needs a model - see the fragment-proving skill and D-30.

    python tests/test_values_crossing.py
"""

import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import heron_tools as TOOLS                                     # noqa: E402

# IT READS THE FUNCTION RATHER THAN IMPORTING THE MODULE, and that is the
# difference between a suite CI runs and one it excuses. `import
# heron_mcp_server` needs the MCP SDK, which gates.yml leaves out on purpose -
# so an importing version of this suite exits 3 on CI, lands in "could not run",
# and has to be added to the not-runnable list to stay green. A suite on that
# list never runs where it matters, which for a regression guard is the same as
# not existing. Measured the expensive way on 2026-09-22: the first version of
# this file turned main red for exactly that reason.
#
# Reading the source as text is the technique test_tool_registry.py already
# uses to compare the C# registry against the Python one, and for the same
# reason: the thing under test cannot be imported here.


def packer():
    """`_values_array` lifted out of the server, or None if it has moved."""
    try:
        text = TOOLS.server_text()
    except OSError:
        return None
    nl = chr(10)
    opens = nl + "def _values_array(values):"
    closes = nl + "    return out" + nl
    start = text.find(opens)
    if start < 0:
        return None
    end = text.find(closes, start)
    if end < 0:
        return None
    namespace = {}
    exec(text[start + 1:end + len(closes)], namespace)        # noqa: S102
    return namespace.get("_values_array")


FAILURES = []


def check(condition, what):
    if condition:
        print("  ok    %s" % what)
    else:
        print("  FAIL  %s" % what)
        FAILURES.append(what)


def main():
    print(__doc__.strip().splitlines()[0])
    print()

    # ASK BEFORE CALLING, so a renamed helper is one clean failure rather than
    # an AttributeError that replaces every check below it with a traceback.
    pack = packer()
    check(pack is not None, "the server still has a helper that packs `values`")
    if pack is None:
        print()
        print("FAILED")
        for f in FAILURES:
            print("  - %s" % f)
        return 1

    print("a value whose own text carries semicolons")
    out = pack("overrides=cut-line-colour=255,0,0; projection-line-colour=255,0,0")
    check(len(out) == 1,
          "stays ONE value, not %d - a semicolon does not start a new one" % len(out))
    if out:
        check(out[0].get("name") == "overrides",
              "is still named `overrides`")
        check(out[0].get("value")
              == "cut-line-colour=255,0,0; projection-line-colour=255,0,0",
              "arrives whole, with both settings still in it")

    print()
    print("a newline still separates values")
    two = pack("categories=Walls" + chr(10) + "view=FloorPlan: 1 - Mech")
    check(len(two) == 2, "two lines are two values")
    check([v.get("name") for v in two] == ["categories", "view"],
          "named in the order they were written")

    print()
    print("the name ends at the FIRST equals sign")
    one = pack("overrides=halftone=true")
    check(len(one) == 1 and one[0].get("name") == "overrides",
          "`overrides=halftone=true` is named `overrides`")
    check(len(one) == 1 and one[0].get("value") == "halftone=true",
          "and carries `halftone=true` as its value")

    print()
    # ROW 5b-2226, 2026-12-22: this suite pinned "a line with no equals sign is
    # dropped" until then, and that drop is the defect - a note of two lines
    # reached Revit as its first line and was reported as done. Blank lines
    # still say nothing; any other line is read or refused by name.
    print("no line is dropped in silence (row 5b-2226)")
    nl = chr(10)
    blank = pack(nl.join(["", "   ", "a=1", ""]))
    check(blank == [{"name": "a", "value": "1"}], "blank lines carry nothing")

    def refused(text, *words):
        """The words are in the error, so the line is NAMED."""
        try:
            pack(text)
        except ValueError as why:
            return all(word in str(why) for word in words)
        return False

    check(refused("Notes=first line" + nl + "second line", "line 2", "'second line'"),
          "a second line with no equals sign and no quotes is refused, named")
    check(refused("a=1" + nl + "=5", "line 2", "no name"), "so is a line with no name before its =")
    note = pack('Notes="first line' + nl + '  second = line"' + nl + "Width=600")
    check(note == [{"name": "Notes", "value": "first line" + nl + "  second = line"},
                   {"name": "Width", "value": "600"}],
          "a value in double quotes keeps its lines, and the next value is still read")
    inside = pack('values=Notes="first line' + nl + 'second line"; Width=600')
    check(inside == [{"name": "values", "value":
                      'Notes="first line' + nl + 'second line"; Width=600'}],
          "a quoted value of several lines INSIDE a list crosses whole")
    check(refused('a="abc' + nl + 'b="def"', "line 1", "'a=\"abc'"),
          "a quote whose end cannot be told is refused, not guessed - b is never swallowed")
    check(refused('note="first' + nl + "Width=600", "line 1", "opens a double quote"),
          "and so is one never closed while more lines follow")
    check(pack('size=5" pipe' + nl + "b=2") == [{"name": "size", "value": '5" pipe'},
                                                {"name": "b", "value": "2"}],
          "an inch mark opens nothing")

    # WHAT HERON WRITES ITSELF - a saved command, a checklist, the Companion's
    # Apply - reads back as it was, through the one writer.
    sys.path.insert(0, os.path.join(ROOT, "brain"))
    import heron_commands
    for text in ("Level 1", " L1 ", '"Level 1"', '5" pipe', '"lone', 'A, "B',
                 "two" + nl + 'lines, "quoted" one' + nl + "", 'Note="a; b"; W=1', ""):
        lines = nl.join([heron_commands.value_line("x", text), "after=1"])
        check(pack(lines) == [{"name": "x", "value": text}, {"name": "after", "value": "1"}],
              "written by Heron and read back the same: %r" % text)

    # AND EACH DOOR ASKS BEFORE ANYTHING IS SENT.
    source = TOOLS.server_text()
    for door in ("revit_change", "revit_read", "revit_show"):
        body = source[source.index(nl + "def %s(" % door):]
        body = body[:body.index("bridge.undeclared_values(")]
        check('unread = _values_refusal(values)' in body
              and 'return _ended("refused", unread)' in body,
              "%s refuses what it could not read whole, before it runs" % door)

    # ROW 5b-215 / 5b-1475, DECIDED 2026-11-07 BY THE OWNER ("fix the wire
    # strip with double quotes too"): an unquoted value is stripped as before,
    # and a value written in double quotes keeps every character inside them.
    # On 2026-11-07 text="Warehouse - " typed through revit_change arrived as
    # "Warehouse -", and a rename that was done was reported unverified.
    print()
    print("a value in double quotes keeps its own spaces (row 5b-215)")
    kept = pack('text="Warehouse - "')
    check(len(kept) == 1 and kept[0].get("value") == "Warehouse - ",
          'text="Warehouse - " arrives as `Warehouse - `, the trailing space kept')
    lead = pack('prefix=  " L1"  ')
    check(len(lead) == 1 and lead[0].get("value") == " L1",
          "spaces outside the quotes go, the leading space inside stays")
    empty = pack('replacement=""')
    check(len(empty) == 1 and empty[0].get("value") == "",
          'replacement="" arrives empty - not as two quote marks')
    plain = pack("text=Warehouse - ")
    check(len(plain) == 1 and plain[0].get("value") == "Warehouse -",
          "an UNQUOTED value is stripped exactly as before")
    inner = pack('note=say "hi" here')
    check(len(inner) == 1 and inner[0].get("value") == 'say "hi" here',
          "quotes inside a value, not around it, are left alone")
    lone = pack('text="unfinished')
    check(len(lone) == 1 and lone[0].get("value") == '"unfinished',
          "one quote mark alone is text, not a quote")
    twice = pack('text=""Level 1""')
    check(len(twice) == 1 and twice[0].get("value") == '"Level 1"',
          "a value that must carry its own quotes is written in a second pair")

    # ROW 5b-1994, 2026-11-23: a family type's `values` is itself a
    # "name=value; name=value" list, and the add-in splits it on semicolons
    # OUTSIDE double quotes (HeronBindingNote.NamedEntries, proved in
    # tests/test_binding_note.py). That only works if this side hands the
    # inner quotes over untouched - it strips a pair only when it wraps the
    # WHOLE value, and a list starts with a name.
    print()
    print("a quoted value INSIDE a list crosses with its quotes (row 5b-1994)")
    listed = 'values=Filter_Efficiency="70 % ASHRAE 52/76; design 81 %"; Filter_Cell="G4"'
    crossed = pack(listed)
    check(len(crossed) == 1 and crossed[0].get("name") == "values"
          and crossed[0].get("value")
          == 'Filter_Efficiency="70 % ASHRAE 52/76; design 81 %"; Filter_Cell="G4"',
          "the whole list arrives as one value, every inner quote and semicolon kept")

    print()
    if FAILURES:
        print("FAILED")
        for f in FAILURES:
            print("  - %s" % f)
        return 1

    print("PASSED - a semicolon belongs to the value, and the value crosses whole.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
