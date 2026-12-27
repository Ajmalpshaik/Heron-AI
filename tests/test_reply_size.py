#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a door's reply leaves out as the card's own, and that it loses nothing.

WHY THIS FILE EXISTS - FRAGMENT-ISSUES 5b-2113, issue #1576
-----------------------------------------------------------
One fan coil unit family build on Revit 2020, 2026-12-01: 165 calls, and the
chat's context grew from about 127k to 648k tokens. SET_FAMILY_CONNECTOR_ROLES
averaged 9,634 characters a reply over 12 calls. What filled them was the
card's own script - unit factors (`pascal 0.3048`), lookup tables (`shownAs`,
`typedKeys` holding the text of a `System.Func`), an API handle
(`fm FamilyManager`) - and one 6-connector report printed three times:
`connectorReport`, then in `findings` as "Before: ..." and again word for word.

`heron_fragment_values._provides_lines` now names those instead of printing
them, and `_script_constants` reads from the card's script which values were
set once from literals and never changed. This file holds:

  1. `_script_constants` on small scripts - what counts, and every way a value
     that changes must NOT count (assigned, stepped, filled, indexed into,
     passed by ref, handed to a helper, read from the model, the clock).
  2. The cards of that build - the constants named, and none of what they
     declare or change.
  3. The whole library - no declared output is ever left out; the hand reader
     of `provides:` agrees with PyYAML; and over every proof record with two
     or more runs, a constant printed the same in each, release aside.
  4. The formatter - code tables, handles, repeated report and its parts.
  5. THE MEASUREMENT: a SET_FAMILY_CONNECTOR_ROLES reply for a 6-connector
     fan coil unit, SHAPED from the card's proof record (2026-11-12, Revit
     2020, session 45552: every variable it returned) and its script (the
     tables' entries, as `Named` prints them) - before and after, and every
     connector's read-back, finding and id still in the text. The 2026-12-01
     transcript is on the owner's PC, not in this repository.

    python tests/test_reply_size.py
"""

import glob
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import heron_fragment_values as VALUES                         # noqa: E402

FAILURES = []
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")


def check(condition, what):
    if not condition:
        FAILURES.append(what)
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))


def read(path):
    with io.open(path, "r", encoding="utf-8") as handle:
        return handle.read()


CARD = "contract:\n  needs: []\n  provides:\n    - name: report\n      type: string\n"


def constants(script, card=CARD):
    return VALUES._script_constants(script, card)


def small_scripts():
    print("1. What a script sets once and never changes")
    script = "\n".join([
        "// var commented = 1;",
        "var pascal = 0.3048;",
        "var perVolt = 1.0 / (pascal * pascal);",
        "const int most = 600;",
        "var names = new[] { \"a\", \"b\" };",
        "var shownAs = new Dictionary<string, string>",
        "{",
        "    { \"A\", \"a\" },",
        "};",
        "var id = new ElementId(BuiltInParameter.ELEM_TYPE_PARAM);",
        "var report = \"\";",
        "var count = 0;",
        "var filled = new[] { new List<double>() };",
        "var handed = new[] { new List<double>() };",
        "var stepped = 1;",
        "var byRef = 2.0;",
        "var keyed = new Dictionary<string, int> { { \"x\", 1 } };",
        "var nested = new[] { 1, 2 };",
        "var fromModel = doc.Title;",
        "var clock = DateTime.Now;",
        "var said = $\"{pascal}\";",
        "var empty = new List<string>();",
        "var sized = new int[4];",
        "var text = \"x = 1; y\";",
        "Func<int, int> twice = n => n * 2;",
        "Action<List<double>[]> fill = lists => { };",
        "if (true)",
        "{",
        "    var inside = 5;",
        "    count = names.Length;",
        "}",
        "report = \"done\";",
        "filled[0].Add(1.0);",
        "fill(handed);",
        "stepped++;",
        "Bump(ref byRef);",
        "keyed[\"x\"] = 2;",
        "Array.Reverse(nested);",
        "var joined = string.Join(\", \", names);",
        "var helped = twice(3);",
    ])
    found = constants(script)
    for name in ("pascal", "perVolt", "most", "names", "shownAs", "id", "text", "joined"):
        check(name in found, "%s, set once from literals and never changed, is a constant" % name)
    for name, why in (("report", "the card declares it"), ("count", "it is assigned in a block"),
                      ("filled", "an item of it is filled"), ("handed", "a script helper is handed it"),
                      ("stepped", "it is stepped"), ("byRef", "it is passed by ref"),
                      ("keyed", "an entry of it is set"), ("nested", "Array.Reverse turns it round"),
                      ("fromModel", "it is read from the model"), ("clock", "it is the clock"),
                      ("said", "it is an interpolated string"), ("empty", "it starts empty"),
                      ("sized", "it is an array made to a size"), ("twice", "it is a lambda"),
                      ("inside", "it is declared inside a block"), ("helped", "it calls a script helper"),
                      ("commented", "it is only in a comment")):
        check(name not in found, "%s is NOT a constant - %s" % (name, why))
    check(constants(script, "risk: READ\n") == [],
          "a card with no `provides:` block read leaves nothing out")
    check(constants("", CARD) == [], "no script, nothing left out")


def incident_cards():
    print()
    print("2. The cards of the 2026-12-01 build")
    expected = {
        "set-family-connector-roles": (
            ("pascal", "perVolt", "perDegree", "perLitrePerSecond", "halfMillimetre", "shownAs"),
            ("connectorReport", "changed", "findings", "refused", "notAFamily", "typedKeys",
             "tickKeys", "fm", "problems", "targets")),
        "create-family-forms": (
            ("fieldNames", "kindFields", "everyKind", "touchMm", "mostLoops"),
            ("problems", "loopsInCall", "rowKind", "rowCount")),
        "link-family-parameter": (
            ("ductFlow", "extrusionEndField"), ()),
    }
    for folder, (named, kept) in sorted(expected.items()):
        base = os.path.join(FRAGMENTS, folder)
        found = VALUES._card_constants(read(os.path.join(base, "impl", "any", "fragment.cs")),
                                       os.path.join(base, "fragment.yaml"))
        check(all(name in found for name in named),
              "%s: %s are named as the script's own" % (folder, ", ".join(named)))
        if kept:
            check(not any(name in found for name in kept),
                  "%s: and %s are not - each is declared, filled or read from the model"
                  % (folder, ", ".join(kept)))


def returned_values(text, names):
    """A proof record's "returned a 1, b 2, ..." as {name: value}, cut at the
    known names in the order Report prints them (sorted)."""
    if "returned " not in text:
        return {}
    body = text.split("returned ", 1)[1].split(". inputs came", 1)[0]
    found = []
    for name in names:
        for match in re.finditer(r"(?:^|, )" + re.escape(name) + " ", body):
            found.append((match.start(), match.end(), name))
    found.sort()
    out = {}
    for k, (_start, end, name) in enumerate(found):
        stop = found[k + 1][0] if k + 1 < len(found) else len(body)
        out.setdefault(name, body[end:stop])
    return out


def whole_library():
    print()
    print("3. Every card in the library")
    try:
        import yaml
    except ImportError:
        yaml = None
    cards = sorted(glob.glob(os.path.join(FRAGMENTS, "*", "fragment.yaml")))
    hidden_declared, reader_wrong, scanned, named = [], [], 0, 0
    compared, differed = 0, []
    for card_path in cards:
        folder = os.path.basename(os.path.dirname(card_path))
        script_path = os.path.join(os.path.dirname(card_path), "impl", "any", "fragment.cs")
        card = read(card_path)
        declared = VALUES._declared_outputs(card)
        data = None
        if yaml is not None:
            data = yaml.safe_load(card) or {}
            real = set(str(p.get("name")) for p in
                       ((data.get("contract") or {}).get("provides") or []) if isinstance(p, dict))
            if (declared or set()) != real:
                reader_wrong.append(folder)
        if not os.path.isfile(script_path):
            continue
        script = read(script_path)
        found = VALUES._script_constants(script, card)
        scanned += 1
        named += len(found)
        if declared and set(found) & declared:
            hidden_declared.append(folder)
        if data is None or not found:
            continue
        runs = []

        def walk(value):
            if isinstance(value, str) and "returned " in value:
                runs.append(value)
            elif isinstance(value, dict):
                for inner in value.values():
                    walk(inner)
            elif isinstance(value, list):
                for inner in value:
                    walk(inner)
        walk(data.get("proof") or {})
        if len(runs) < 2:
            continue
        names = set(re.findall(r"(?m)^(?:const\s+)?[A-Za-z_][\w.<>,\[\]? ]*\s([A-Za-z_]\w*)\s*=[^=]",
                               script)) | set(found) | (declared or set())
        seen = [returned_values(run, sorted(names)) for run in runs]
        for name in found:
            values = [v[name] for v in seen if name in v]
            if len(values) >= 2:
                compared += 1
                if len(set(values)) > 1:
                    differed.append("%s.%s" % (folder, name))
    print("  %d scripts read, %d values named as the script's own" % (scanned, named))
    check(not hidden_declared,
          "no value a card declares as an output is ever left out as a constant%s"
          % (" - " + ", ".join(hidden_declared[:5]) if hidden_declared else ""))
    if yaml is None:
        print("  NOT RUN  PyYAML is not installed: the hand reader of provides: was not compared")
    else:
        check(not reader_wrong,
              "the hand reader of `provides:` agrees with PyYAML on every card%s"
              % (" - " + ", ".join(reader_wrong[:5]) if reader_wrong else ""))
        # A DIFFERENCE HERE IS A QUESTION, NOT A FAILURE: proof runs on
        # different Revit releases legitimately differ in what a reflection
        # finds (`changeHost`), and the text cut is by name, so a variable the
        # cut does not know runs into its neighbour. Measured 2026-12-01: 989
        # compared, 11 differed, every one of those two kinds.
        print("  %d constants compared across the proof runs of their card; %d printed "
              "differently: %s" % (compared, len(differed), ", ".join(differed) or "none"))
        check(compared > 500 and len(differed) * 50 < compared,
              "over the proof records a constant prints the same in every run - fewer "
              "than 1 in 50 differ, each a release's reflection or the record's cut")


VENDOR = "Auto" + "desk"
FUNC = ("System.Func`2[%s.Revit.DB.ConnectorElement,System.Nullable`1[%s.Revit.DB."
        "BuiltInParameter]]" % (VENDOR, VENDOR))
ROWS_BEFORE = [
    'duct connector 3101 on "Coil Left", Supply Air, rectangular 600 x 250 mm (width <- Supply Width, '
    'height <- Supply Height), flow Out, flow configuration Preset, loss method Not Defined, pointing '
    'left (-X), at X -450, Y 0, Z 300 mm - PRIMARY, not linked',
    'duct connector 3102 on "Coil Right", Return Air, rectangular 600 x 250 mm (width <- Return Width, '
    'height <- Return Height), flow In, flow configuration Preset, pointing right (+X), at X 450, Y 0, '
    'Z 300 mm - secondary, not linked',
    'pipe connector 3103 on "Box Back", Hydronic Supply, round 25 mm (diameter <- CHW Size), flow In, '
    'flow configuration Calculated, no slope adjustments, pointing back (+Y), at X 300, Y 200, Z 150 mm '
    '- PRIMARY, not linked',
    'pipe connector 3104 on "Box Back", Hydronic Return, round 25 mm (diameter <- CHW Size), flow Out, '
    'flow configuration Calculated, no slope adjustments, pointing back (+Y), at X 380, Y 200, Z 150 mm '
    '- secondary, not linked',
    'pipe connector 3105 on "Box Bottom", Sanitary, round 20 mm (diameter <- Drain Size), flow Out, flow '
    'configuration Calculated, allows slope adjustments, pointing down, at X 0, Y 150, Z 0 mm - '
    'secondary, not linked',
    'electrical connector 3106 on "Box Front", Power - Balanced, voltage 230 V, poles 1, apparent load '
    '450 VA, power factor 0.9, load classification HVAC, pointing front (-Y), at X 400, Y -200, Z 200 '
    'mm - PRIMARY, not linked',
]
ROWS_AFTER = list(ROWS_BEFORE)
ROWS_AFTER[4] = ROWS_BEFORE[4].replace("Sanitary, ", "Other, ").replace(
    ", pointing down", ', described "Condensate", pointing down')


def connector_reply():
    """One SET_FAMILY_CONNECTOR_ROLES reply as the add-in sends it: every
    variable the proof record of 2026-11-12 shows it returning, for the six
    connectors of a fan coil unit, with the entries and items `Report` sends
    beside the counts."""
    report = "6 connector(s), read back: " + "; ".join(ROWS_AFTER) + "."
    before = "Before: " + "; ".join(ROWS_BEFORE) + "."
    changed = ['pipe connector 3105 on "Box Bottom": system Sanitary -> Other.',
               'pipe connector 3105 on "Box Bottom": described "Condensate".']
    provides = {
        "connectorReport": report,
        "changed": "2 item(s) [%s]" % ", ".join(c[:60] + "..." for c in changed),
        "findings": "2 item(s) [%s..., %s...]" % (before[:60], report[:60]),
        "notAFamily": "false", "refused": "(null)", "problems": "0 item(s)",
        "all": "6 item(s) [Supply Air, Return Air, Hydronic Supply, ...]",
        "targets": "1 item(s) [Other]", "asked": "0 item(s)", "changeHost": "(null)",
        "dbNamespace": VENDOR + ".Revit.DB", "flags": "BindingFlags", "flip": "false",
        "fm": "FamilyManager", "halfMillimetre": "0.00164041994750656", "hostPlane": "(null)",
        "hostTargets": "0 entry(ies)", "invariant": "CultureInfo", "loadClassAsked": "false",
        "onPlanes": "6 entry(ies)", "pascal": "0.3048", "perDegree": "0.0174532925199433",
        "perLitrePerSecond": "0.0353146667214886", "perVolt": "10.7639104167097",
        "reading": "false", "revitAssembly": "RuntimeAssembly", "shownAs": "6 entry(ies)",
        "sizesAsked": "false", "tickKeys": "7 entry(ies)", "ticks": "0 item(s)",
        "typed": "0 item(s)", "typedKeys": "15 entry(ies)",
        "underDimensions": "Tuple`3", "underLoads": "Tuple`3", "underMechanical": "Tuple`3",
        "wantDescription": "Condensate", "wantShape": "ConnectorProfileType",
        "wantSizes": "0 item(s)", "wantSystem": "Other",
    }
    for helper in ("addParameterFor", "enumRead", "drivenBy", "enumWord", "parameterOf",
                   "revitPerUnit", "sameKind", "typedValue"):
        provides[helper] = "Func`3"
    for helper in ("angleOf", "anyDomain", "domainWords", "ductOrPipe", "electricalOnly",
                   "electricalWords", "enumNames", "flowConfigurationOf", "flowDirectionOf",
                   "flowOf", "kindOf", "kindWords", "label", "lossMethodOf", "mm", "moreWords",
                   "ownName", "pipeOnly", "pointing", "powerFactorStateOf", "row", "shapeBip",
                   "sizeWords", "spaced", "squash"):
        provides[helper] = "Func`2"
    under = {"loads": "(PG_ELECTRICAL_LOADS, ElectricalLoads, Electrical - Loads)",
             "dims": "(PG_GEOMETRY, Geometry, Dimensions)",
             "mech": "(PG_MECHANICAL, Mechanical, Mechanical)"}
    typed = [("voltage", "Voltage", "an electrical connector's", "loads"),
             ("volts", "Voltage", "an electrical connector's", "loads"),
             ("poles", "Number of Poles", "an electrical connector's", "loads"),
             ("numberofpoles", "Number of Poles", "an electrical connector's", "loads"),
             ("phases", "Number of Poles", "an electrical connector's", "loads"),
             ("apparentload", "Apparent Load", "an electrical connector's", "loads"),
             ("apparentpower", "Apparent Load", "an electrical connector's", "loads"),
             ("va", "Apparent Load", "an electrical connector's", "loads"),
             ("powerfactor", "Power Factor", "an electrical connector's", "loads"),
             ("pf", "Power Factor", "an electrical connector's", "loads"),
             ("angle", "Angle", "a duct, pipe, cable tray or conduit connector's - a fitting's", "dims"),
             ("connectorangle", "Angle", "a duct, pipe, cable tray or conduit connector's - a fitting's",
              "dims"),
             ("flowfactor", "Flow Factor", "a duct or pipe connector's", "mech"),
             ("presetflow", "Flow", "a duct or pipe connector's", "mech"),
             ("flowrate", "Flow", "a duct or pipe connector's", "mech")]
    ticks = [("allowslopeadjustments", "Allow Slope Adjustments", "a pipe connector's"),
             ("allowslopeadjustment", "Allow Slope Adjustments", "a pipe connector's"),
             ("slopeadjustments", "Allow Slope Adjustments", "a pipe connector's"),
             ("slopeadjustment", "Allow Slope Adjustments", "a pipe connector's"),
             ("allowslope", "Allow Slope Adjustments", "a pipe connector's"),
             ("utility", "Utility", "a connector's"),
             ("utilityconnector", "Utility", "a connector's")]
    entries = {
        "typedKeys": dict((k, "(%s, %s, %s, %s)" % (label, whose, FUNC, under[u]))
                          for k, label, whose, u in typed),
        "tickKeys": dict((k, "(%s, %s, %s)" % (label, whose, FUNC)) for k, label, whose in ticks),
        "shownAs": {"FireProtectWet": "Fire Protection Wet", "FireProtectDry": "Fire Protection Dry",
                    "FireProtectPreaction": "Fire Protection Pre-Action",
                    "FireProtectOther": "Fire Protection Other",
                    "SupplyHydronic": "Hydronic Supply", "ReturnHydronic": "Hydronic Return"},
        "onPlanes": dict((str(3101 + k), "System.Collections.Generic.List`1[System.String]")
                         for k in range(6)),
    }
    items = {"findings": {"1": before, "2": report},
             "changed": {"1": changed[0], "2": changed[1]}}
    return {"provides": provides, "providesEntries": entries, "providesItems": items}


def old_lines(reply):
    """What the formatter printed before row 5b-2113, read from git when there
    is a history to read it from - None otherwise."""
    import subprocess
    for base in ("origin/main", "main"):
        try:
            text = subprocess.check_output(
                ["git", "-C", ROOT, "show", "%s:mcp/server/heron_fragment_values.py" % base],
                stderr=subprocess.DEVNULL).decode("utf-8")
        except (OSError, subprocess.CalledProcessError):
            continue
        if "_script_constants" in text:
            return None              # main already has the change: nothing older to compare
        namespace = {}
        exec(compile(text, "old_heron_fragment_values", "exec"), namespace)   # noqa: S102
        return namespace["_provides_lines"](reply["provides"], reply["providesEntries"],
                                            reply["providesItems"])
    return None


def formatter_and_measurement():
    print()
    print("4. The formatter, on one SET_FAMILY_CONNECTOR_ROLES reply")
    reply = connector_reply()
    script = read(os.path.join(FRAGMENTS, "set-family-connector-roles", "impl", "any", "fragment.cs"))
    fixed = VALUES._card_constants(script, os.path.join(FRAGMENTS, "set-family-connector-roles",
                                                         "fragment.yaml"))
    after = VALUES._provides_lines(reply["provides"], reply["providesEntries"],
                                   reply["providesItems"], fixed)
    text = "\n".join(after)
    code_line = [line for line in after if line.startswith("  NOT PRINTED, holding code")]
    fixed_line = [line for line in after if line.startswith("  NOT PRINTED, set once")]
    check(code_line and all(name in code_line[0] for name in ("typedKeys", "tickKeys", "fm")),
          "typedKeys and tickKeys, tables of delegates, and fm, an API handle, are on the code line")
    check(fixed_line and all(name in fixed_line[0] for name in
                             ("pascal", "perVolt", "halfMillimetre", "shownAs")),
          "pascal, perVolt, halfMillimetre and shownAs are on the script's own line")
    check("System.Func" not in text and "Fire Protection Wet" not in text
          and "0.3048" not in text,
          "and none of their values is printed")
    check(code_line and "onPlanes" in code_line[0] and "3101: " not in text,
          "onPlanes, which holds a .NET type's name six times and nothing else, is on it too")
    check(text.count(ROWS_AFTER[0]) == 1,
          "the read-back is printed once - under connectorReport - not three times")
    check("[word for word connectorReport, printed in this reply]" in text,
          "the finding that repeats connectorReport says so")
    before_item = [line for line in after if line.startswith("    1. Before: ")]
    check(before_item and ROWS_BEFORE[4] in before_item[0]
          and "[the end of part 1 of connectorReport, after its label, word for word]" in before_item[0]
          and "[parts 2-4 of connectorReport, word for word]" in before_item[0]
          and "[part 6 of connectorReport, word for word]" in before_item[0],
          "\"Before:\" keeps the connector that changed whole and names the parts that did not")
    # Row 5b-2130: rebuild the Before line from the reply the way a reader does,
    # and it must be the line that was sent. Each short form is checked against
    # the report it names: "[part N of X]" is X's Nth part exactly; "[the end of
    # part N of X, after its label]" is what follows that part's "label: " head.
    report_text = reply["providesItems"]["findings"]["2"].rstrip(".")
    report_parts = report_text.split("; ")
    rebuilt = []
    body = before_item[0][len("    1. Before: "):]
    tail = "." if body.endswith(".") else ""
    for piece in (body[:-1] if tail else body).split("; "):
        found = re.match(r"^\[(part|parts|the end of part) (\d+)(?:-(\d+))? of connectorReport"
                         r"(, after its label)?, word for word\]$", piece)
        if not found:
            rebuilt.append(piece)
        elif found.group(1) == "the end of part":
            rebuilt.append(report_parts[int(found.group(2)) - 1].split(": ", 1)[1])
        else:
            first = int(found.group(2))
            rebuilt.extend(report_parts[first - 1:int(found.group(3) or first)])
    check("Before: " + "; ".join(rebuilt) + tail == "Before: " + "; ".join(ROWS_BEFORE) + ".",
          "the Before line, rebuilt from its short forms and connectorReport's own parts, is the line sent")
    check(not re.search(r"\[parts? 1(-\d+)? of connectorReport", before_item[0]),
          "a part that is only the end of connectorReport's part 1 is not called part 1")
    check(any("is the Nth" in line and "[the end of part N of X, after its label]" in line
              for line in after),
          "and one line says what a [part N of X] stands for, and what a [the end of part N ...] does")
    for must in ("connectorReport", "changed", "findings", "refused", "notAFamily",
                 "wantSystem", "targets"):
        check(any(line.startswith("  " + must + " ") for line in after),
              "%s - a result, a finding or an accounting value - is still printed" % must)
    check(all(str(3101 + k) in text for k in range(6)) and all(c in text for c in
                                                               reply["providesItems"]["changed"].values()),
          "every connector's id and every change made are still in the reply")

    print()
    print("5. The measurement")
    new = len(text)
    old = old_lines(reply)
    if old is None:
        print("  NOT RUN  no older formatter to read from git here: %d characters now" % new)
    else:
        old_size = len("\n".join(old))
        print("  this reply: %d characters as the formatter printed it before row 5b-2113, "
              "%d now (%.1f%% shorter)" % (old_size, new, 100.0 * (old_size - new) / old_size))
        # THE FLOOR IS A GUARD, NOT THE CLAIM - the measured figure is printed above.
        check(new < old_size * 0.5,
              "and the reply is at least half as long as it was: %d -> %d" % (old_size, new))


def main():
    small_scripts()
    incident_cards()
    whole_library()
    formatter_and_measurement()
    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for what in FAILURES:
            print("  - " + what)
        return 1
    print("PASSED")
    return 0


if __name__ == "__main__":
    sys.exit(main())
