#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   15
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A value whose card says what EMPTY means may be LEFT OUT - row 5b-2109.

    python tests/test_left_out_values.py

On 2026-11-30, on the owner's PC (Revit 2020), SET_FAMILY_CONNECTOR_ROLES
refused three calls that gave only `connectors` and `settings`: `primary` and
`links` were named as values "the CALLER supplies", though the card says
"Empty leaves the primary as it is" and "Empty links nothing". Typed empty,
the same calls ran and were kept. The binder refuses a left-out `string` need
unless its card marks it `optional: true` with `absent:` (HeronBindingNote.
AbsentValue binds no string), so the card's words promised what its contract
refused. Rows 5b-2065 and 5b-2079 had fixed the same shape on two cards; this
is the sweep of every card for it.

WHAT IT CHECKS
  1. SET_FAMILY_CONNECTOR_ROLES: the four values may be left out and bind "",
     its C# reads each as `?? ""`, and the card is never PROVEN on a stale
     proof - row 5b-2109 changed only its contract and it stayed PROVEN;
     row 5b-2111's version 6 changed its C# and it went DRAFT (D-30).
  2. Every need the sweep fixed: may be left out, binds the text the C#
     already reads as not asked ("" - or "0" for STRAIGHTEN_OFF_AXIS_LINES'
     two numbers, where the binder refuses "" as not a number), read through
     the server's mirror of the binder AND the bridge client's own contract
     reader, which is what goes to Revit; and its C# reads that value as not
     asked. A PROVEN card's proof is not stale.
  3. The needs kept REFUSED on purpose, each with its reason - empty there
     clears, resets or widens a write to the whole model, so leaving it out
     must not do it silently. A typed empty still does what the card says.
  4. THE SWEEP AS A STANDING CHECK: no live card has a request need whose
     words say what empty or left out means and which is still refused when
     left out, unless it is named below with its reason.
  6. Every `absent:` text can be read as the type of its need, by the rules of
     the add-in's own reader. A word on a list of points is refused on every
     run that leaves the points out (Group UJ, 2026-12-27).

WHAT IT CANNOT SAY. Nothing about Revit: no call is sent. The left-out call
on Revit 2020 is OWED LOCAL (row 5b-2109). A pass moves no row and proves no
card.
"""

import glob
import io
import math
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

for stream in (sys.stdout, sys.stderr):
    try:
        stream.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass

import heron_fragment as HF                                    # noqa: E402
import heron_bridge_client as BC                               # noqa: E402

FRAGMENTS = os.path.join(ROOT, "brain", "fragments")
FAILURES = []

# THE NEEDS THE SWEEP FIXED (row 5b-2109), by capability. Each one's words
# say what an empty value means and its C# reads empty as not asked.
FIXED = {
    "SET_FAMILY_CONNECTOR_ROLES": ["connectors", "settings", "primary", "links"],
    "ADD_FAMILY_CONNECTOR": ["sizeParameters"],
    "ADD_FAMILY_PARAMETERS": ["kind", "parameterGroup"],
    "ADD_FAMILY_TYPE_PARAMETER": ["parameterGroup", "typeValues"],
    "APPLY_COLOR_FILL_SCHEME": ["parameterName", "colours", "schemeToUse", "legend"],
    "ATTACH_WALLS": ["where"],
    "AUTO_SIZE_PIPE": ["boresMm"],
    "CHECK_FAMILY_STANDARDS": ["namePattern"],
    "COPY_ELEMENTS_BETWEEN_DOCUMENTS": ["categories", "elementIds", "offsetMm"],
    "COPY_ROUTING_PREFERENCES": ["groups"],
    "CREATE_AREA_PLAN": ["viewName"],
    "CREATE_ASSEMBLY": ["assemblyName", "namingCategory"],
    "CREATE_CONCEPTUAL_FORM": ["depthMm", "path", "axis", "angleDegrees"],
    "CREATE_FAMILY_FREEFORM_SOLID": ["path"],
    "CREATE_FILL_PATTERN": ["target"],
    "CREATE_MASS_FLOORS": ["levelNames"],
    "CREATE_PANEL_SCHEDULES": ["templateName"],
    "CREATE_PIPE_SEGMENT": ["scheduleName", "roughness", "addSizes"],
    "CREATE_RAILING": ["placement", "pathMm"],
    # Session S10, 2026-12-21: the values of the four revision cards row 5b-2318
    # did not reach - a rename of a numbering had to send five values typed empty.
    "CREATE_REVISION_NUMBERING_SEQUENCE": ["numberType", "copyFrom", "minimumDigits",
                                           "startingNumber", "prefix", "suffix", "customSequence"],
    "CREATE_REVISION": ["issuedBy", "issuedTo", "show", "numbering", "issueState"],
    "CREATE_REVISIONS_FROM_SHEET_DATES": ["dateFormat", "issuedBy", "issuedTo", "numbering",
                                          "issueState"],
    "CREATE_TOPOSOLID": ["boundaryMm", "pointsMm", "cadImport", "cadLayers", "typeName"],
    "CREATE_WALLS_BY_FACE": ["faces", "locationLine"],
    "CREATE_WIRES": ["pointsMm", "wireType", "wiringStyle"],
    "DIMENSION_ELEMENT_FACES": ["direction"],
    "DIVIDE_FAMILY_SURFACE": ["face", "uGrid", "pattern"],
    "EDIT_RAILING": ["pathMm", "host", "railingTypeName"],
    # Session S4, 2026-12-20: EDIT_REVISION's eight values (row 5b-2318, contract
    # only) and EDIT_TEXT_VALUES' replacement (row 5b-2317, version 12; it binds
    # "(left out)" and the C# refuses that for mode replace only).
    "EDIT_REVISION": ["confirmCount", "description", "revisionDate", "issuedBy", "issuedTo",
                      "show", "numbering", "issueState"],
    "EDIT_TEXT_VALUES": ["replacement"],
    "EDIT_REVISION_NUMBERING_SEQUENCE": ["name", "newName", "minimumDigits", "startingNumber",
                                         "prefix", "suffix", "customSequence"],
    "EDIT_SLAB_SHAPE": ["shapeMm"],
    "EXPORT_FAMILIES": ["nameContains"],
    "FIND_LIBRARY_FAMILIES": ["folder"],
    "FIND_PURGEABLE_ELEMENTS": ["categories"],
    "GROUP_ELEMENTS": ["name"],
    "IMPORT_CAD": ["placement"],
    "LABEL_FAMILY_DIMENSION": ["centrePlane"],
    "LINK_FILES": ["placement", "viewName"],
    "LOAD_KEYNOTE_FILE": ["filePath", "pathType"],
    "MOVE_ANNOTATION": ["arrange"],
    "MOVE_VIEW_CUT_PLANE": ["throughMm"],
    "PLACE_ADAPTIVE_COMPONENTS": ["pointsMm", "onNodesOf"],
    "PLACE_FAMILY_ON_FACE": ["ray", "facing"],
    # Row 5b-2933: a door or a window is placed with its points and its level alone.
    "PLACE_HOSTED_FAMILY": ["sillHeight", "rotation"],
    "PLACE_WALL_SWEEPS": ["side"],
    "PLAN_CONNECTION_ORDER": ["groupKeys"],
    "REPORT_FAMILY_PARAMETERS": ["nameContains"],
    "REPORT_KEYNOTES": ["viewName"],
    "REPORT_LINKED_VIEW_USAGE": ["linkName"],
    "REPORT_MASSES": ["masses", "siteArea"],
    "REPORT_PANEL_CIRCUITS": ["panelName"],
    "REPORT_PIPE_SEGMENTS": ["nameContains"],
    "REPORT_SPOT_DIMENSIONS": ["viewName"],
    "SELECT_BY_PARAMETER_VALUE": ["matchMode"],
    "SELECT_DIMENSIONS_BY_VALUE": ["viewName"],
    "SET_ADAPTIVE_POINT_ORIENTATION": ["points"],
    "SET_FAMILY_LIGHT_SOURCE": ["shape", "distribution", "intensity", "colorTemperature",
                                "typeName", "lightLossFactor", "dimming", "colorFilter",
                                "position", "aim"],
    "SET_FAMILY_TYPE_VALUES": ["values"],
    "SET_PRINT_SETTINGS": ["paperSizeName", "saveAsName"],
    "SET_RAILING_TYPE": ["duplicateAs", "topRailTypeName", "handrailTypeName", "handrailSide"],
    "SET_REVISION_SETTINGS": ["numbering", "arcLengthMm"],
    "SET_ROUTING_PREFERENCE": ["group"],
    "STRAIGHTEN_OFF_AXIS_LINES": ["snapDegrees", "maxOffDegrees"],
    "SYNC_SPACES_WITH_LINKED_ROOMS": ["linkName", "phaseName"],
    "WRITE_FAMILY_SIZE_TABLE": ["tableName"],
}

# A `double` cannot bind "" - FromRequest refuses it as not a number - so
# these two bind "0", which their C# reads as the default (`<= 0`).
ABSENT_TEXT = {("EDIT_TEXT_VALUES", "replacement"): "(left out)",
               ("STRAIGHTEN_OFF_AXIS_LINES", "snapDegrees"): "0",
               ("STRAIGHTEN_OFF_AXIS_LINES", "maxOffDegrees"): "0"}

# KEPT REFUSED ON PURPOSE. Their words say what EMPTY does, and what it does
# is not "not asked": leaving the value out must not do it silently. Typed
# empty still does what the card says.
KEPT_REFUSED = {
    ("FIND_NEAREST_ELEMENTS", "metric"):
        "which way it measures changes the answer, so it is asked and never picked for the modeller",
    ("CREATE_PHASE_FILTER", "filterName"): "its words say EMPTY REFUSES",
    ("REMOVE_MASS_FLOORS", "levelNames"): "its words say EMPTY REFUSES",
    ("SET_FAMILY_FORMULA", "formula"): "empty CLEARS the parameter's formula",
    ("WRITE_ELEMENT_PARAMETERS", "value"):
        "an empty value written clears a text parameter on every element given",
    ("REFIT_ROOM_ELEVATIONS", "roomNumbers"):
        "empty refits every room's interior elevations - a whole-model change",
    ("SET_VIEWPORT_TITLE_LINE", "sheetNumbers"): "empty is every sheet - a whole-model change",
    ("SET_LINK_ROOM_BOUNDING", "linkName"):
        "empty is every Revit link - a change touching linked models (Constitution Art. 7)",
    ("CREATE_REVISION", "revisionDate"):
        "a revision with no date prints on a title block, so the date is asked for",
    ("CREATE_REVISIONS_FROM_SHEET_DATES", "onlyDates"):
        "blank is every date on every sheet - a whole-model change",
    ("CLOSE_VIEW_TABS", "viewNames"): "empty closes nothing, so a call leaving it out does nothing",
}

# NOT THIS SHAPE. The sweep's words matched, but they speak of a KEY or an
# ITEM inside the value, or say the value is required.
NOT_THE_SHAPE = {
    ("CHECK_MODEL_STANDARDS", "namePatterns"): "a key absent or empty, not the value",
    ("SET_DIVIDED_SURFACE_LAYOUT", "surfaceLayout"): "a key left out, not the value",
    ("SET_FAMILY_SETTINGS", "settings"): "a setting given empty, not the value",
    ("SET_PROJECT_LOCATION", "settings"): "a setting left out or empty, not the value",
    ("SET_PROJECT_UNITS", "settings"): "a unit type left out, not the value",
    ("CHECK_ROOM_MEP_COMPLETENESS", "ruleRoomNames"): "an empty item, not the list",
    ("SELECT_BY_PARAMETER_VALUE", "categories"): "at least one is required",
    ("SELECT_TYPES", "categories"): "at least one is required",
}

# RECORDED, NOT FIXED here - each with its row and issue. None now: row 5b-2110
# (issue #1567, ADD_FAMILY_CONNECTOR.sizeParameters) moved to FIXED above.
RECORDED = {}

# The words that say what an empty or left-out value means.
#
# NOT "empty slots", nor "all empty" typed as a value: those name slots of a
# panel schedule with nothing in them, never a value left empty
# (EDIT_PANEL_SCHEDULE.slots, 2026-12-22). ONLY those two phrases are passed
# over; any other "empty" in the same words still counts, and section 5 holds
# both halves of that.
SAYS_EMPTY = re.compile(r"(?<!\"all )\bempty\b(?! slots?\b)|left out|leave (?:it|them|this) out|leaving (?:it|them) out"
                        r"|not said|not given|omitt?ed", re.I)


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def live_cards():
    """capability -> (folder, parsed card) for every card that is not retired."""
    import yaml
    found = {}
    for path in sorted(glob.glob(os.path.join(FRAGMENTS, "*", "fragment.yaml"))):
        with io.open(path, encoding="utf-8") as handle:
            data = yaml.safe_load(handle) or {}
        if data.get("heron-status") in ("DEPRECATED", "ARCHIVED"):
            continue
        found[data.get("capability")] = (os.path.dirname(path), data)
    return found


def code_of(folder):
    text = []
    for path in sorted(glob.glob(os.path.join(folder, "impl", "**", "*.cs"), recursive=True)):
        with io.open(path, encoding="utf-8") as handle:
            text.append(handle.read())
    return "\n".join(text)


def reads_empty_as_not_asked(code, name):
    """True when the C# reads this value so that empty, null, an empty list
    or 0 means nothing was asked - the shapes the fixed cards use."""
    e = re.escape(name)
    shapes = (r'\(\s*%s\s*\?\?\s*""\s*\)', r'\b%s\s*\?\?\s*""', r'\b%s\s*==\s*null\s*\?\s*""',
              r'string\.IsNullOr(?:Empty|WhiteSpace)\(\s*%s\s*\)',
              r'\b(?:squash|read|asked|gridOf)\(\s*%s\b',
              r'\b%s\s*!=\s*null', r'\b%s\s*==\s*null\s*\|\|', r'\b%s\s*<=\s*0\b')
    return any(re.search(shape % e, code) for shape in shapes)


def needs_by_name(data):
    return dict((n.get("name"), n) for n in (data.get("contract") or {}).get("needs") or []
                if isinstance(n, dict))


def connector_roles(cards):
    print("1. SET_FAMILY_CONNECTOR_ROLES: primary and links may be left out (row 5b-2109)")
    folder, data = cards.get("SET_FAMILY_CONNECTOR_ROLES", (None, {}))
    check(folder is not None, "the card is in the library")
    if folder is None:
        return
    needs = needs_by_name(data)
    sent = dict((n.get("name"), n) for n in (BC.fragment_needs(
        os.path.join(folder, "fragment.yaml")) or []))
    code = code_of(folder)
    for name in ("connectors", "settings", "primary", "links"):
        need = needs.get(name) or {}
        check(HF.need_may_be_absent(need) and HF.need_absent_text(need) == "",
              "%s may be left out and binds \"\" - the server's mirror of the binder" % name)
        check(HF.need_may_be_absent(sent.get(name) or {})
              and HF.need_absent_text(sent.get(name) or {}) == "",
              "%s the same, read by the bridge client's contract reader - what Revit is sent"
              % name)
        check(re.search(r"\(\s*%s\s*\?\?\s*\"\"\s*\)" % name, code) is not None,
              "and the C# reads %s as `(%s ?? \"\")`, so left out and typed empty are one run"
              % (name, name))
    frag = HF.load(folder)
    # Row 5b-2109 changed only the contract, and the card stayed PROVEN on its
    # proof. Row 5b-2111 (version 6, 2026-12-01) then changed impl/, so by D-30
    # the card went DRAFT until proved again; what must hold either way is
    # that it is never PROVEN on a stale proof.
    check(frag.status in ("PROVEN", "DRAFT")
          and (frag.status != "PROVEN" or not frag.proof_is_stale()),
          "the card is PROVEN on a proof that is not stale, or DRAFT since version 6 (row 5b-2111) - "
          "never PROVEN on a stale proof")


def every_fixed_need(cards):
    print("2. Every need the sweep fixed may be left out, and binds what its C# reads as not asked")
    for capability in sorted(FIXED):
        folder, data = cards.get(capability, (None, {}))
        if folder is None:
            check(False, "%s is in the library" % capability)
            continue
        needs = needs_by_name(data)
        sent = dict((n.get("name"), n) for n in (BC.fragment_needs(
            os.path.join(folder, "fragment.yaml")) or []))
        code = code_of(folder)
        for name in FIXED[capability]:
            wanted = ABSENT_TEXT.get((capability, name), "")
            need, out = needs.get(name) or {}, sent.get(name) or {}
            check(HF.need_may_be_absent(need) and HF.need_absent_text(need) == wanted
                  and HF.need_may_be_absent(out) and HF.need_absent_text(out) == wanted
                  and reads_empty_as_not_asked(code, name),
                  "%s.%s left out binds \"%s\" (mirror %s/%r, sent %s/%r, C# reads it as not asked: %s)"
                  % (capability, name, wanted, HF.need_may_be_absent(need),
                     HF.need_absent_text(need), HF.need_may_be_absent(out),
                     HF.need_absent_text(out), reads_empty_as_not_asked(code, name)))
        frag = HF.load(folder)
        if frag.status == "PROVEN":
            check(not frag.proof_is_stale(),
                  "%s is PROVEN and its proof is not stale - impl/ did not move" % capability)


def kept_refused(cards):
    print("3. The needs kept refused on purpose stay refused when left out")
    for (capability, name), why in sorted(KEPT_REFUSED.items()):
        folder, data = cards.get(capability, (None, {}))
        need = needs_by_name(data).get(name)
        check(need is not None and not HF.need_may_be_absent(need),
              "%s.%s is still refused when left out - %s" % (capability, name, why))


def the_pattern():
    print("5. What reads as an empty value, and the two phrases that do not")
    for words in ("Empty changes nothing.", "an empty value means every slot", "left empty, all slots",
                  "all empty", "empty: every slot", "Slots by number. Left out, all of them.",
                  "Every empty slot is filled; empty fills none.",
                  'Slot numbers, or "all empty". Empty means none.',
                  "an empty cell", "empty rows", "leave it out", "not given"):
        check(SAYS_EMPTY.search(words) is not None, "still read as saying it: %s" % words)
    for words in ('Slot numbers, or "all empty".', "Fills the empty slots.", "the first empty slot"):
        check(SAYS_EMPTY.search(words) is None, "about a slot, not a value: %s" % words)


def the_sweep(cards):
    print("4. No live card says what an empty value means and still refuses it left out")
    named = set(FIXED_KEYS) | set(KEPT_REFUSED) | set(NOT_THE_SHAPE) | set(RECORDED)
    loose = []
    for capability, (folder, data) in sorted(cards.items()):
        notes = HF.need_notes(os.path.join(folder, "fragment.yaml"))
        for need in (data.get("contract") or {}).get("needs") or []:
            if not isinstance(need, dict) or HF.need_source(need) != "request":
                continue
            if HF.need_may_be_absent(need):
                continue
            name = need.get("name")
            words = " ".join([notes.get(name, ""), str(need.get("description") or "")])
            if SAYS_EMPTY.search(words) and (capability, name) not in named:
                loose.append("%s.%s" % (capability, name))
    check(not loose,
          "every such need may be left out or is named in this file with its reason%s"
          % (" - not: " + ", ".join(loose) + ". Give it `optional: true` and `absent:`"
             " when its C# reads that as not asked, or name it here with the reason"
             if loose else ""))
    stale = sorted("%s.%s" % key for key in named - set(FIXED_KEYS)
                   if key[0] not in cards
                   or HF.need_may_be_absent(needs_by_name(cards[key[0]][1]).get(key[1]) or {}))
    check(not stale,
          "every need named here as refused is still on a live card and still refused%s"
          % (" - not: " + ", ".join(stale) + "; take it off its list" if stale else ""))


# What the add-in can read out of an `absent:` text, by the type of the need
# (RevitFragment.FromRequest). A card's `absent:` goes through the same reader as a
# value that was typed, so a word where three numbers belong is refused on EVERY run
# that leaves the value out: PLACE_REBAR_BENDING_DETAIL's `points` said `absent: none`,
# and "none" was read as a point (Group UJ, Revit 2024, 2026-12-27).
WORDS_OR_LISTS = ("string", "IList<string>", "ICollection<string>", "List<string>")
IDS = ("ElementId", "IList<ElementId>", "ICollection<ElementId>", "List<ElementId>")
NO_ID = ("", "none", "invalid", "invalidelementid")


def one_number(text):
    try:
        return math.isfinite(float(text))
    except ValueError:
        return False


def one_point(text):
    parts = [part.strip() for part in text.split(",")]
    return len(parts) == 3 and all(one_number(part) for part in parts)


def absent_reads(type_, name, text):
    """Can the add-in turn this `absent:` text into a value of this type?"""
    kind, text = str(type_ or "").replace(" ", ""), text.strip()
    if kind in WORDS_OR_LISTS:
        return True
    if kind == "double":
        return text == "NaN" or one_number(text)
    if kind == "int":
        return re.match(r"[+-]?\d+$", text) is not None
    if kind == "bool":
        return text.lower() in ("true", "false")
    if kind in ("IList<double>", "IList<int>"):
        return all(one_number(part) for part in text.split(",") if part.strip())
    if kind == "XYZ":
        return one_point(text)
    if kind == "IList<XYZ>":
        points = [part for part in text.split(";") if part.strip()]
        return bool(points) and all(one_point(part) for part in points)
    if kind in IDS:
        return text.lower() in NO_ID
    if kind == "FamilyInstance":
        return name == "panel" and text.lower() in ("", "none")
    if kind in ("BuiltInCategory", "IList<BuiltInCategory>"):
        return text == "INVALID"
    if kind == "OverrideGraphicSettings":
        return text.lower() in ("none", "no override")
    if kind.startswith("IDictionary<string,"):
        return all("=" in part for part in text.split(";") if part.strip())
    # Everything else is LOOKED UP by its name - a view, a level, a type - and
    # nothing in a model is named by a card. A new type is added here with its rule.
    return False


def absent_is_readable(cards):
    print("6. What a card says an input left out is read as, the add-in can read as that type")
    for type_, name, text in (("IList<XYZ>", "points", "none"), ("IList<XYZ>", "points", ""), ("XYZ", "at", "none"),
                              ("double", "angle", "none"), ("int", "count", "none"), ("bool", "all", "none"),
                              ("IList<double>", "bores", "none"), ("View", "view", "none"), ("WallType", "wallType", "none")):
        check(not absent_reads(type_, name, text), "%s with absent: %r is caught" % (type_, text))
    for type_, name, text in (("string", "which", "none"), ("double", "angle", "0"), ("double", "height", "NaN"),
                              ("XYZ", "offset", "0,0,0"), ("ElementId", "levelId", "none"), ("IList<double>", "bores", "")):
        check(absent_reads(type_, name, text), "%s with absent: %r is right" % (type_, text))
    wrong, seen = [], 0
    for capability, (folder, data) in sorted(cards.items()):
        for need in (data.get("contract") or {}).get("needs") or []:
            text = HF.need_absent_text(need) if isinstance(need, dict) else None
            if text is None:
                continue
            seen += 1
            if not absent_reads(need.get("type"), need.get("name"), text):
                wrong.append("%s.%s (%s, absent: %r)" % (capability, need.get("name"), need.get("type"), text))
    check(seen > 0 and not wrong,
          "all %d `absent:` texts in the library can be read%s"
          % (seen, " - not: " + ", ".join(wrong) + ". Leave `absent:` out where the type has a value of its own "
             "(HF.ABSENT_BINDS), or write one the type can be read from" if wrong else ""))


FIXED_KEYS = [(capability, name) for capability, names in FIXED.items() for name in names]


def main():
    cards = live_cards()
    connector_roles(cards)
    every_fixed_need(cards)
    kept_refused(cards)
    the_sweep(cards)
    the_pattern()
    absent_is_readable(cards)
    print()
    if FAILURES:
        print("FAIL - %d check(s)" % len(FAILURES))
        return 1
    print("PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
