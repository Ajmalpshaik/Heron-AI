#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The binding note counts what was OFFERED, not just what survived.

    python tests/test_binding_note.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 75. `RevitFragment.Shape()` revives a carried value by
walking each `ElementId` through `doc.GetElement(id)` on the HOST document,
swallowing the miss and keeping what resolved. Zero survivors is handled
honestly - it returns null and the caller says "nothing usable survived". A
PARTIAL revival was not: 1128 linked walls carried over, two ids happened to
name real elements in the host document, and the note read

    elements from select-from-link (2)

which is indistinguishable from a deliberate narrowing to two.

`HeronBindingNote.Size` is now the ONLY thing that tells those apart, and **a
compiler cannot catch a regression in its wording or in the order of its two
arguments** - both are `object`. That gap is what this closes, and it was
raised as a review finding on the pull request that introduced the fix rather
than being noticed by its author.

HOW IT RUNS WITHOUT REVIT
-------------------------
`HeronBindingNote.cs` touches no Autodesk type - it counts two collections -
so `tests/Heron.BindingNote.TestHost` links it BY SOURCE, the same pattern
`Heron.StackGuard.TestHost` and `Heron.Banner.TestHost` already use and for
the reason their project files give: a project reference would drag in
RevitAPI.dll and make the one testable piece untestable on any machine
without Revit. Linking the source also keeps exactly ONE copy of the rule -
a second implementation written to test the first is how `binds:` came to be
honoured by the Python half and ignored by the C# executor (row 96).

IT EXITS 3 WHEN .NET IS ABSENT, and that is NOT a pass - `check-gaps.py` and
`change-evidence.py` both read 3 as "could not run", which is a fourth state
beside PASS, FAIL and NEEDS REAL REVIT. A machine with no SDK learns that it
did not check, rather than that everything is fine.

MEASURED AGAINST THE PREVIOUS IMPLEMENTATION, which is what makes it a test
rather than a description: built against a copy of `Size` as it stood before
the fix - one that ignored what was offered - **3 of the 7 checks fail and
the host exits 1**. The four that still pass are the ones that must not move:
equal counts, no carried value, and a scalar.

AND ROW 75's STOP, 2026-10-09. Counting the loss was the half that could not
break a caller; the other half is that a carry from a LINK is not looked up
in the host at all. The chain records, element by element, which document
each came from (`HeronBindingNote.OtherDocument`), and the binder refuses a
need whose carry came from somewhere else, naming the link
(`HeronBindingNote.CarriedFromElsewhere`). The host asks both by reflection,
so on the code as it stood they fail as checks rather than as a build error;
`linked_carry_is_refused` below reads that RevitFragment.cs writes the record
and asks before `Shape`. Neither has been seen in a real Revit - that needs a
link, and is owed.

AND A FRAGMENT'S OWN RULE, 2026-11-11 - rows 5b-1120 and 5b-1549.
SET_ROUTING_PREFERENCE found a fitting by its type name alone, so "Standard"
bound whichever family the collector met first. Its rule now takes "Family:
Type", the spelling the binder takes - but a fragment is compiled on its own
inside Revit and cannot call `HeronBindingNote`, so the rule is plain text
handling in the fragment between two PART NAMES marker lines. This suite
copies those lines, unchanged, into one generated file (a scratch folder,
removed afterwards), the host compiles it in beside the binder's rule, and
the host's last section asks both the row's own names. ONE copy: the lines
checked are the lines that run in Revit. On the fragment as it stood there
is no block, the host is built without one, version 1's rule stands in, and
12 of that section's 24 checks fail (measured 2026-11-12). `routing_part` below
reads the two things the host cannot: that the fragment binds a part only
when exactly ONE fits, and that the rule swap sits in a SubTransaction rolled
back on a refusal (row 5b-1549). Whether Revit's SubTransaction really puts a
removed rule back needs a Revit, and is owed (NEEDS-CHECKING Group NL).

THE SWAP RULE TOO, after a review of that change. "Reads back as asked" was
the part at the index alone, which a rule removed and never added again can
satisfy when its neighbour points at the same part. The fragment's rule now
takes the number of rules as well; it sits in the same marked block, so the
host is handed it the same way and makes six checks of it, 4 of which fail on
the fragment as it stood before the review (measured 2026-11-12; a block with
no such rule still builds, and the part alone stands in). `routing_part` reads
that Commit stands under that rule and nowhere else, and that a put-back is
read again and throws when it does not read as before.

AND WHAT A RUN THAT WAS TAKEN BACK LEFT, 2026-11-16 - OPEN-QUESTIONS Q-89.
The host's last section asks `HeronBindingNote.TakenBack` of each kind of run
that was taken back - a dry run or a proof's trial (sent without apply), a
Discard - and of each that was not - a kept change, a keep Revit counted
nothing in (D-160), a read - and reads `CarriedFromTakenBack`, the binder's
refusal, for what it names and what it says to run instead. By reflection, so
on the code as it stood both rules are missing and the section's checks fail
rather than the build. That RevitFragment.cs asks both, where, is
tests/test_chain_expectation.py's to read; none of it has run in Revit
(NEEDS-CHECKING Group NT).

SET_ROUTING_PREFERENCE VERSION 3, 2026-12-11 - rows 5b-2227 and 5b-2228. The
card adds a rule and sets a rule's size range. Its rules for what is typed -
the job, the group word (Flange for MechanicalJoints), a size in mm or All, a
range whose minimum is above its maximum, two ranges that overlap, a position
that is there, the count a group should hold after an add - sit in the same
marked block, and the host's RoutingRules section asks each with the field
build's values (15 - 50 against 65 - 300). They are missing from version 2's
block, so on that code the section fails rather than the build (measured
2026-12-11). `routing_part` reads that every rule change - remove, insert,
append - sits between the SubTransaction's Start and Commit, that an add
removes nothing first, that Commit stands under the count AND the range read
back and its own answer is checked, and that an add with no range and an
overlap are refused before anything is changed. None of it has run in Revit
(NEEDS-CHECKING Group SU).
"""

import io
import math
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HOST = os.path.join(ROOT, "tests", "Heron.BindingNote.TestHost")
COULD_NOT_RUN = 3


def _asked(what):
    """`dotnet <what>`, or None when dotnet cannot answer at all."""
    try:
        out = subprocess.check_output(["dotnet", what],
                                      stderr=subprocess.STDOUT)
    except Exception:                                      # noqa: BLE001
        return None
    return out.decode("utf-8", "replace")


def _majors(said, prefix=None):
    """The MAJOR version of every line dotnet listed, highest last.

    `--list-runtimes` prints "Microsoft.NETCore.App 10.0.12 [path]" and
    `--list-sdks` prints "10.0.112 [path]", so the version is the first field
    for one and the second for the other. One reader with a prefix rather
    than two, because two would drift.
    """
    out = []
    for line in (said or "").splitlines():
        parts = line.split()
        if prefix:
            if not line.startswith(prefix):
                continue
            parts = parts[1:]
        if not parts:
            continue
        try:
            out.append(int(parts[0].split(".")[0]))
        except ValueError:
            continue
    return sorted(set(out))


def _tfm():
    """The newest framework BOTH an installed SDK can build and a runtime can run.

    A RUNTIME AND AN SDK ARE DIFFERENT THINGS AND THIS SUITE NEEDS BOTH. Only
    an SDK BUILDS an assembly; only a runtime RUNS one. This suite builds its
    host and then runs it, so it needs a target that is under the newest SDK
    and present among the runtimes.

    ASKING EITHER ONE ALONE PICKS A TARGET THAT CANNOT BE BUILT, and both
    mistakes were review findings on PR #212 rather than guesses:

      - runtimes alone: a machine with a runtime and NO SDK returns a target,
        `dotnet build` fails, and a missing dependency is reported as a
        FAILING REPOSITORY;
      - and adding a bare "is there any SDK" is not enough either - a .NET 10
        runtime beside only the .NET 8 SDK still selects `net10.0`, which
        that SDK cannot target, and the build fails the same way.

    Both end as exit 1 where the honest answer is exit 3. That is exactly the
    confusion FRAGMENT-ISSUES row 162 is about, in the suite that row's own
    repair is named after, which is why it is worth this much care.

    Returns None when no runtime and SDK meet.
    """
    runtimes = _majors(_asked("--list-runtimes"), "Microsoft.NETCore.App")
    sdks = _majors(_asked("--list-sdks"))
    if not runtimes or not sdks:
        return None
    # An SDK builds for its own major and older, so the target cannot be
    # newer than the newest SDK - and it must be one a runtime can run.
    usable = [m for m in runtimes if m <= max(sdks)]
    return "net%d.0" % max(usable) if usable else None


CALL_SITE = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragment.cs")

# THE REVIVED VALUE FIRST, THE CARRIED ONE SECOND, AT THE PRODUCTION CALL.
# Written as a pattern rather than a fixed string so that reformatting the
# line does not fail the suite, while swapping the two DOES.
BINDS = re.compile(r"Size\(\s*shaped\s*:\s*shaped\s*,\s*before\s*:\s*value\s*\)")


def crosses_the_seam():
    """Does RevitFragment still pass SURVIVED first and OFFERED second?

    WHY THIS IS HERE AND NOT IN THE TEST HOST. The host links
    HeronBindingNote.cs by source and proves the FORMATTER: given (2, 1128)
    it writes "2 of 1128". It cannot prove the call, because RevitFragment.cs
    touches Autodesk types and linking it would drag in RevitAPI.dll - the
    whole reason the formatter was split out.

    So the host's argument-order check only verifies the order the host
    itself supplied. Swap the production call to Size(before: ..., shaped:
    ...) and every check in the host still passes while a modeller reads
    "1128 of 2" - the loss reported backwards, which is worse than the "(2)"
    row 75 started with. Both arguments are `object`, so no compiler catches
    it. A Codex review on PR #212 raised exactly this, and it was right.

    Reading the one line is crude. It is also the only thing here that can
    fail when that line changes, and a crude check that fails beats a
    thorough one that cannot.
    """
    try:
        text = io.open(CALL_SITE, encoding="utf-8").read()
    except (IOError, OSError) as exc:
        return False, "could not read %s (%s)" % (CALL_SITE, exc)
    if BINDS.search(text):
        return True, "binds shaped: shaped, before: value"
    loose = re.findall(r"\+ Size\([^)]*\)", text)
    return False, ("the binding note's call does not pass the revived value "
                   "as `shaped` and the carried one as `before`. Found: %s"
                   % (loose or "no call at all"))


def linked_carry_is_refused(text):
    """Does the chain RECORD a linked carry, and the binder REFUSE it first?

    FRAGMENT-ISSUES row 75, the half the host cannot see. The host proves
    what OtherDocument writes down and what CarriedFromElsewhere says; only
    RevitFragment.cs shows that `Remember` writes the record at all, that
    nothing writes the chain around it, and that `BindNeeds` asks before
    `Shape` revives the ids against the HOST - after it is too late, which is
    the 2-of-1128 bind the row measured.

    Each answer is (ok, what was checked). Every position is checked for -1
    before it is compared, because `str.find` returns -1 for an absent string
    and a bare `a < b` then passes loudest when the guard has been deleted
    (heron-ship 2a).
    """
    found = []

    records = "HeronBindingNote.OtherDocument(" in text
    found.append((records, "Remember records which document each carried "
                           "element came from"))

    # Q-111 (2026-12-03): the keep also carries which link placement a list
    # wholly of one linked model's elements was read through - still one call,
    # so the record and the ids are written together.
    kept = re.search(r"chain\.Keep\(variable\.Name, ids, elsewhere(, linked)?\)", text)
    found.append((kept is not None, "and keeps that record beside the ids it carried"))

    # A write to Values that bypasses Keep leaves a record describing a value
    # that is no longer there - a host list refused as a link's, or a link's
    # list bound because the record was cleared without it.
    around = re.findall(r"chain\.Values\.Clear\(\)|chain\.Values\[[^\]]*\]\s*=(?!=)",
                        text)
    found.append((not around, "nothing writes or clears the chain's values "
                              "around that record%s"
                  % ("" if not around else " - found: %s" % ", ".join(around))))

    asks = text.find("HeronBindingNote.CarriedFromElsewhere(")
    shapes = text.find("var shaped = Shape(value, type, target);")
    found.append((asks >= 0 and shapes >= 0 and asks < shapes,
                  "BindNeeds asks CarriedFromElsewhere BEFORE Shape looks the "
                  "ids up in the host (asked at %d, Shape at %d)" % (asks, shapes)))

    refused = re.search(r'if \(foreign != null\) return Json\.Error\("needs_unbound", '
                        r'foreign\);', text)
    found.append((refused is not None,
                  "and returns its refusal instead of binding"))

    # The chain must look the record up under the key it READ, which is
    # `created` when a creator's output filled `elements`.
    both = (re.search(r"value = carried\[wanted\];\s*carriedAs = wanted;", text)
            is not None
            and re.search(r'value = carried\["created"\];\s*carriedAs = "created";',
                          text) is not None)
    found.append((both, "under the key the chain was read by - the need's, or "
                        "'created'"))
    return found


def linked_read_is_opt_in(text):
    """OPEN-QUESTIONS Q-111 (a), 2026-12-03: what the host cannot see of the
    binder. A need that did NOT opt in still asks CarriedFromElsewhere; one
    that did asks TakesLinked with the run's path and the need's shape, looks
    the ids up in the LINK's model and never in the host; the link placement
    is recorded only through Keep; and a `linked: placement` need is set
    aside before the chain is read, so an earlier step's `linkTransform` -
    perhaps another link's - never fills it by name. Every position is
    checked for -1 first (heron-ship 2a)."""
    found = []
    takes = text.find("HeronBindingNote.TakesLinked(linkedWord, reading,")
    old = text.find("HeronBindingNote.CarriedFromElsewhere(name, type, origin,")
    shapes = text.find("var shaped = Shape(value, type, target);")
    found.append((takes >= 0 and old >= 0 and shapes >= 0 and takes < shapes
                  and old < shapes,
                  "the binder asks TakesLinked (Q-111) and, for a need that did not "
                  "opt in, CarriedFromElsewhere - both before Shape looks ids up in "
                  "the host (at %d, %d, %d)" % (takes, old, shapes)))
    in_link = text.find("var fromLink = Shape(value, type, linkDoc);")
    found.append((in_link >= 0 and takes >= 0 and takes < in_link < shapes,
                  "an opted-in need's ids are looked up in the LINK's model, never "
                  "the host's (at %d)" % in_link))
    opened = text.find("unusable = OpenLink(target, recorded, out placement, out linkDoc);")
    found.append((opened >= 0 and takes < opened < in_link,
                  "and only after OpenLink found the recorded placement and checked "
                  "its model is the one they were read in"))
    written = re.findall(r"\bLinked\[[^\]]*\]\s*=(?!=)", text)
    found.append((len(written) == 1
                  and "if (linked != null && elsewhere != null && elsewhere.Count > 0) "
                      "Linked[name] = linked;" in text,
                  "the placement is recorded in ONE place, inside Keep, and only "
                  "beside a list recorded as another model's - found %d" % len(written)))
    aside = text.find("placementNeeds.Add(name);")
    chain_read = text.find("if (carried != null && carried.ContainsKey(wanted))")
    found.append((aside >= 0 and chain_read >= 0 and aside < chain_read,
                  "a `linked: placement` need is set aside before the chain is read, "
                  "so it is never filled by name"))
    found.append(("globals.__heron[placementNeed] = linkedPlacement ?? Transform.Identity;"
                  in text,
                  "and is filled with the link's placement, or none for this model's "
                  "own elements"))
    return found


def linked_words_checked(HF):
    """Q-111's Python half: heron_fragment.linked_problems refuses `linked:` on
    a card that is not READ, on a need that is not a handed-on element list or
    a Transform, twice on one card, or a placement with nothing to place."""
    rule = getattr(HF, "linked_problems", None)
    if rule is None:
        return [(False, "heron_fragment has linked_problems at all (Q-111)")]

    def card(risk, *needs):
        return {"risk": risk, "contract": {"needs": list(needs)}}

    read = {"name": "elements", "type": "IList<Element>", "linked": "read"}
    place = {"name": "linkTransform", "type": "Transform", "linked": "placement"}
    cases = [
        (card("READ", read), True, "a READ card's element list may say `linked: read`"),
        (card("READ", read, place), True, "and a Transform beside it `linked: placement`"),
        (card("READ", {"name": "elements", "type": "IList<Element>"}), True,
         "a card that says nothing is untouched"),
        (card("MODIFY", read), False, "a MODIFY card may not say it"),
        (card("EXECUTE", read), False, "nor an EXECUTE card"),
        (card("READ", dict(read, type="IList<ElementId>")), False,
         "nor an id list - its tool looks the ids up in this model"),
        (card("READ", dict(read, source="request")), False,
         "nor a value the caller types"),
        (card("READ", dict(read, linked="yes")), False, "the word takes read or placement"),
        (card("READ", read, dict(read, name="targets")), False, "one `read` need a card"),
        (card("READ", place), False, "a placement with no `read` need"),
        (card("READ", read, dict(place, type="XYZ")), False, "a placement that is not a Transform"),
    ]
    found = []
    for data, fine, said in cases:
        got = rule(data, "card")
        found.append(((not got) == fine, "%s%s" % (said, "" if (not got) == fine
                                                     else " - got %r" % (got,))))
    return found


def mixed_ids_are_recorded(text):
    """FRAGMENT-ISSUES row 75, part (2), 2026-11-21: a list a fragment left as
    IDS is counted against the model it was left in, and a mixed one recorded.

    The host proves what IdsFromElsewhere records and what CarriedFromElsewhere
    then says; only RevitFragment.cs shows that `Remember` asks it of an id
    list, looks each id up in `target` - the model the step ran in - skips
    the built-in ids that name no element by design, and keeps the record
    through `chain.Keep` beside the value, before the plain keep that records
    nothing. Read as text - Remember calls Revit. Every position is checked
    for -1 first (heron-ship 2a)."""
    at = text.find("private static void Remember(string name,")
    body = text[at:at + 8000] if at >= 0 else ""
    end = body.find("\n        }\n")
    body = body[:end] if end >= 0 else body
    takes = body.find("var idList = value as IEnumerable<ElementId>;")
    looks = body.find("target.GetElement(id)", takes if takes >= 0 else 0)
    skips = body.find("IsElementNumber(id)", takes if takes >= 0 else 0)
    asks = body.find("HeronBindingNote.IdsFromElsewhere(here, nothing)")
    keeps = re.search(r"chain\.Keep\(variable\.Name, value,\s*mixed == null \? null : "
                      r"new List<string> \{ mixed \}\);", body)
    plain = body.rfind("chain.Keep(variable.Name, value, null);")
    return [
        (takes >= 0 and looks > takes and asks > looks,
         "Remember looks every carried id up in the model it was left in and asks "
         "IdsFromElsewhere (row 75 (2)) - at %d, %d, %d" % (takes, looks, asks)),
        (skips > takes >= 0 and skips < looks,
         "skipping ids that are not element numbers (built-in categories, none) "
         "before it looks"),
        (keeps is not None and plain >= 0 and keeps.start() < plain,
         "and keeps that record through chain.Keep, ahead of the plain keep"),
    ]


def lists_split_by_one_rule(text):
    """FRAGMENT-ISSUES row 5b-1364, items 2 and 3: every comma list the binder
    takes is split by ONE rule, HeronBindingNote.ListParts, which keeps a comma
    inside double quotes and refuses a quote never closed.

    The host proves what ListParts answers; only RevitFragment.cs shows that
    `Parts` asks it rather than splitting on every comma itself, and that every
    caller stops on the refusal instead of walking a null list. Read as text -
    the binder calls Revit. Seen to FAIL on Parts as it stood, which split
    with `.Split(',')` and took no `problem`."""
    at = text.find("private static List<string> Parts(string text, out string problem)")
    body = text[at:at + 1500] if at >= 0 else ""
    end = body.find("\n        }\n")
    body = body[:end] if end >= 0 else body
    asks = "return HeronBindingNote.ListParts(text, out problem);" in body
    splits = ".Split(',')" in body
    bare = re.findall(r"\bParts\(text\)", text)
    calls = [m.start() for m in re.finditer(r"\bParts\(text, out problem\)", text)]
    unchecked = []
    for start in calls:
        line_end = text.find("\n", start)
        line = text[text.rfind("\n", 0, start) + 1:line_end]
        # The check is on the same line or the next one.
        after = text[start:text.find("\n", line_end + 1)]
        if line.strip().startswith("return "):
            continue
        if not re.search(r"\);\s*if \((parts|named|listed) == null\) return null;", after):
            unchecked.append(line.strip())
    return [
        (at >= 0 and asks and not splits,
         "Parts asks HeronBindingNote.ListParts, and splits on no comma itself "
         "(row 5b-1364)"),
        (not bare and len(calls) >= 10 and not unchecked,
         "every list the binder splits goes through it and stops on its refusal - "
         "%d call(s), %d without `problem`, unchecked: %s"
         % (len(calls), len(bare), unchecked or "none")),
    ]


def one_id_is_a_list(text):
    """FRAGMENT-ISSUES 5b row 1406, 2026-11-20: one ElementId handed to a need
    that wants a list is shaped as a list of one, never handed on to throw a
    cast. Read as text - Shape calls Revit. Seen to FAIL on Shape as it stood,
    which had no branch for a single id."""
    at = text.find("private static object Shape(object value, string type, Document doc)")
    body = text[at:at + 3000] if at >= 0 else ""
    end = body.find("\n        }\n")
    body = body[:end] if end >= 0 else body
    wraps = re.search(r"var single = value as ElementId;\s*"
                      r"if \(ids == null && single != null && IsElementList\(type\)\)\s*"
                      r"ids = new List<ElementId> \{ single \};", body)
    looked = body.find("doc.GetElement(id)")
    ids_too = re.search(r"if \(single != null && type\.IndexOf\(\"IList<ElementId>\"",
                        body)
    return [
        (wraps is not None and looked >= 0 and wraps.start() < looked,
         "one id for an element-list need becomes a list of one before it is looked "
         "up in the model (5b row 1406)"),
        (ids_too is not None,
         "and one id for an id-list need becomes a list of one id"),
    ]


def typed_ids_only_on_a_read(text):
    """Are typed element ids matched only for `elementIds`, only on a read?

    FRAGMENT-ISSUES 5b-441, the half the host cannot see. The host proves what
    TypedIds, TypedIdsNotFound and TypedIdsOnAWrite say; only RevitFragment.cs
    shows that the binder asks `reading` BEFORE it matches anything, that the
    main bind passes `!writing`, and that a setup step - which runs inside the
    group a write opened - passes false. Every position is checked for -1
    first (heron-ship 2a).
    """
    found = []
    keyed = text.find('if (need == "elementIds")')
    asks = text.find("if (!reading)", keyed if keyed >= 0 else 0)
    matches = text.find("return ElementsWithTypedIds(doc, typed, out problem);",
                        keyed if keyed >= 0 else 0)
    found.append((keyed >= 0 and asks >= 0 and matches >= 0 and keyed < asks < matches,
                  "typed ids are keyed on `elementIds` and refused on a write BEFORE "
                  "anything is matched (at %d, %d, %d)" % (keyed, asks, matches)))
    found.append((re.search(r"supplied, expect, !writing,\s*out prologue, out binding\)",
                            text) is not None,
                  "the fragment's own bind says it reads only when it does not write"))
    found.append((re.search(r"client, supplied, null, false,\s*out stepPrologue", text)
                  is not None,
                  "a setup step is never a read for this rule"))
    # Code only - a comment explaining why the constructor is avoided names it.
    built = [line.strip() for line in text.splitlines()
             if "new ElementId(" in line and not line.strip().startswith("//")]
    found.append((not built,
                  "and no ElementId is built from a number anywhere in the binder%s"
                  % ("" if not built else " - found: %s" % built)))
    return found


ROUTING = os.path.join(ROOT, "brain", "fragments", "set-routing-preference",
                       "impl", "any", "fragment.cs")
PART_NAMES_START = "// ---- PART NAMES"
PART_NAMES_END = "// ---- END PART NAMES"


# SET_ROUTING_PREFERENCE version 3 (rows 5b-2227 and 5b-2228): the rules for
# what a modeller types, each handed to the host as one method when the block
# declares its lambda. (method, its signature, the lambda, the call.) The
# parameters are a, b, c and d, as above, so they never meet a name the
# block declares.
VERSION_3_RULES = [
    ("Mode", "string Mode(string a)", "modeOf", "modeOf(a)"),
    ("GroupKey", "string GroupKey(string a)", "groupKeyOf", "groupKeyOf(a)"),
    ("GroupLabel", "string GroupLabel(string a)", "groupLabelOf", "groupLabelOf(a)"),
    ("Size", "double Size(string a)", "sizeOf", "sizeOf(a)"),
    ("RangeProblem", "string RangeProblem(double a, double b)", "rangeProblem", "rangeProblem(a, b)"),
    ("Overlap", "bool Overlap(double a, double b, double c, double d)", "rangesOverlap",
     "rangesOverlap(a, b, c, d)"),
    ("PositionFits", "bool PositionFits(string a, int b, int c)", "positionFits", "positionFits(a, b, c)"),
    ("Expected", "int Expected(int a, string b)", "rulesExpected", "rulesExpected(a, b)"),
    ("Junction", "string Junction(string a)", "junctionOf", "junctionOf(a)"),
]


def part_names_block():
    """The fragment's own lines between its two PART NAMES markers, or None.

    Unchanged, comments and all: what the host compiles is what Revit runs.
    None when either marker is missing or they are out of order - the
    fragment as it stood before row 5b-1120 has neither.
    """
    try:
        lines = io.open(ROUTING, encoding="utf-8").read().replace("\r\n", "\n").split("\n")
    except (IOError, OSError):
        return None
    starts = [i for i, line in enumerate(lines) if line.startswith(PART_NAMES_START)]
    ends = [i for i, line in enumerate(lines) if line.startswith(PART_NAMES_END)]
    if len(starts) != 1 or len(ends) != 1 or ends[0] <= starts[0]:
        return None
    return "\n".join(lines[starts[0] + 1:ends[0]])


def part_names_source(folder, block):
    """Write the block into one C# file the host can compile, and return its path.

    The method's own parameters are named a, b and c so that they can never
    collide with a name the fragment's lines declare.
    """
    # THE SWAP RULE ONLY WHERE THE BLOCK HAS ONE. A block without it - the
    # fragment before the review of this change - still compiles, and the host,
    # finding no `Held`, fails those checks one by one instead of not building
    # (heron-ship 2a: a check must fail, not crash).
    held = ""
    if re.search(r"\bswapHeld\s*=", block):
        held = ("\n"
                "        internal static bool Held(int a, int b, bool c)\n"
                "        {\n"
                + block + "\n"
                "            return swapHeld(a, b, c);\n"
                "        }\n")
    # VERSION 3'S RULES ONLY WHERE THE BLOCK HAS THEM (rows 5b-2227, 5b-2228),
    # for the same reason: a block from version 2 still builds, and the host
    # fails the version 3 checks one by one.
    for wrapper, signature, lambda_name, call in VERSION_3_RULES:
        if re.search(r"\b%s\s*=" % lambda_name, block):
            held += ("\n"
                     "        internal static %s\n"
                     "        {\n" % signature
                     + block + "\n"
                     "            return %s;\n"
                     "        }\n" % call)
    path = os.path.join(folder, "FragmentPartNames.cs")
    with io.open(path, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(
            "// Generated by tests/test_binding_note.py from\n"
            "// brain/fragments/set-routing-preference/impl/any/fragment.cs.\n"
            "// Never edited by hand and never committed.\n"
            "using System;\n"
            "using System.Collections.Generic;\n"
            "using System.Linq;\n"
            "\n"
            "namespace Heron.BindingNote.TestHost\n"
            "{\n"
            "    internal static class FragmentPartNames\n"
            "    {\n"
            "        internal static List<int> Named(IList<string> a, IList<string> b, string c)\n"
            "        {\n"
            + block + "\n"
            "            return partsNamed(a, b, c);\n"
            "        }\n"
            + held +
            "    }\n"
            "}\n")
    return path


def routing_part(block):
    """What the host cannot see of rows 5b-1120 and 5b-1549, read off the code.

    The host proves what the fragment's name rule ANSWERS. Only the fragment
    shows that a part is bound when exactly one fits and never otherwise, and
    that RemoveRule and AddRule sit inside a SubTransaction that is rolled
    back when the swap is refused. Comment lines are removed first, so a rule
    described in words does not count. Every position is checked for -1
    before it is compared (heron-ship 2a).
    """
    found = []
    found.append((block is not None,
                  "SET_ROUTING_PREFERENCE carries its part-name rule between "
                  "two PART NAMES marker lines"))
    try:
        text = io.open(ROUTING, encoding="utf-8").read()
    except (IOError, OSError):
        text = ""
    code = "\n".join(line for line in text.replace("\r\n", "\n").split("\n")
                     if not line.strip().startswith("//"))

    binds = re.findall(r"\bwantedPart\s*=(?!=)\s*([^;]*);", code)
    found.append((binds == ["null", "parts[fitting[0]]"],
                  "a part is bound in ONE place, from the rule's answer - found: %s"
                  % (binds or "no assignment at all")))
    found.append((re.search(r"var fitting = partsNamed\(partFamilies, partNames, wantedName\);"
                            r"\s*if \(fitting\.Count == 1\)\s*\{\s*wantedPart = ", code)
                  is not None,
                  "and only when exactly ONE part fits the name (row 5b-1120)"))
    # The branch runs to the `else` after it. Format items put braces inside
    # its strings, so it is read to that `else`, never to the first brace.
    several = re.search(r"else if \(fitting\.Count > 1\)\s*\{(.*?)proceed = false;\s*\}\s*else\b",
                        code, re.S)
    found.append((several is not None and "listParts(several)" in several.group(1)
                  and "wantedPart" not in several.group(1),
                  "two or more that fit are listed, none is bound, and it stops there"))
    found.append((re.search(r"foreach \(var each in ordered\.Take\(listLimit\)\) "
                            r"nearMisses\.Add\(", code) is not None
                  and "ordered.Count - listLimit" in code,
                  "and the list is capped, with what was left off counted"))

    opened = code.find("using (var swap = new SubTransaction(doc))")
    started = code.find("swap.Start();")
    removed = code.find("manager.RemoveRule(")
    added = code.find("manager.AddRule(")
    kept = code.find("swap.Commit();")
    order = [opened, started, removed, added, kept]
    found.append((min(order) >= 0 and order == sorted(order),
                  "the rule is removed and added again INSIDE a SubTransaction, "
                  "kept after both (row 5b-1549) - positions %s" % order))
    # VERSION 3 (rows 5b-2227, 5b-2228): ONE place still changes the rules,
    # for all three jobs. An add removes nothing first, and appends with the
    # two-argument AddRule below the last - so AddRule is written twice, and
    # both, with the one RemoveRule, must sit between Start and Commit.
    calls = [m.start() for m in re.finditer(r"manager\.(?:RemoveRule|AddRule)\(", code)]
    found.append((code.count("manager.RemoveRule(") == 1 and code.count("manager.AddRule(") == 2
                  and min(order) >= 0 and all(started < at < kept for at in calls),
                  "and nowhere outside it - one RemoveRule and the two AddRule calls, all inside"))
    found.append((re.search(r"if \(!adds\) manager\.RemoveRule\(wantedGroup, ruleIndex\);", code)
                  is not None,
                  "an add removes no rule first (row 5b-2227)"))
    found.append((re.search(r"else\s*\{\s*swap\.RollBack\(\);", code) is not None,
                  "a swap that does not read back as asked is rolled back"))
    # The review's point: the part at the index alone is not
    # "as asked" - the count is read too, and Commit stands under that rule
    # and nowhere else.
    found.append((re.search(r"rulesAfter = manager\.GetNumberOfRules\(wantedGroup\);", code)
                  is not None
                  and re.search(r"var rulesWanted = rulesExpected\(ruleCount, wantedMode\);", code)
                  is not None
                  and re.search(r"var readsAsAsked = pointsAtWanted && rangeAsAsked;", code)
                  is not None
                  # version 3 keeps Commit's answer, to refuse a commit that
                  # did not commit (second reading, 2026-12-11)
                  and re.search(r"if \(swapHeld\(rulesWanted, rulesAfter, readsAsAsked\)\)\s*\{"
                                r"\s*var kept = swap\.Commit\(\);\s*"
                                r"if \(kept != TransactionStatus\.Committed\)", code) is not None
                  and code.count("swap.Commit()") == 1,
                  "it is kept only when the group holds as many rules as it should - one more "
                  "after an add - AND the rule points at the part, with the range asked for "
                  "(rows 5b-1549, 5b-2228)"))
    # "Put back" is read: after the rollback the rule is read again, a
    # mismatch throws - outside every try, so it leaves the fragment - and
    # only then is the type named as put back.
    read_at = code.find("var managerNow = type.RoutingPreferenceManager;")
    judged_at = code.find("var asBefore = rulesNow == ruleCount")
    thrown = re.search(r"if \(!asBefore\)\s*\{\s*throw new InvalidOperationException\(", code)
    said_at = code.find("The rule was put back and read ")
    order = [read_at, judged_at, thrown.start() if thrown else -1, said_at]
    found.append((min(order) >= 0 and order == sorted(order),
                  "after a rollback the rule is READ again, a rule that is not as before "
                  "throws, and only then is it called put back - positions %s" % order))
    tail = code[judged_at:said_at] if min(order) >= 0 else ""
    found.append((bool(tail) and "catch" not in tail and "try" not in tail,
                  "and that throw is inside no try, so it stops the whole job"))
    found.append((re.search(r"catch \(Exception error\)\s*\{\s*"
                            r"if \(swap\.HasStarted\(\) && !swap\.HasEnded\(\)\) "
                            r"swap\.RollBack\(\);", code) is not None,
                  "and so is one Revit refuses by throwing"))

    # VERSION 3's refusals come BEFORE anything is changed: a new rule with no
    # range, and a range another rule already covers unless allowOverlap.
    no_range = code.find("A new rule needs its size range")
    loop_at = code.find("foreach (var type in typesToChange)")
    found.append((no_range >= 0 and loop_at >= 0 and no_range < loop_at,
                  "an add with no size range is refused before any type is touched (row 5b-2227)"))
    overlap_at = code.find("if (newRange != null && !allowOverlap)")
    found.append((overlap_at >= 0 and opened >= 0 and overlap_at < opened
                  and re.search(r"if \(overlapSaid != null\)\s*\{.*?continue;\s*\}", code, re.S)
                  is not None,
                  "a range that overlaps another rule is refused before the SubTransaction, "
                  "unless allowOverlap"))
    return found


EMPTY_ABSENT = re.compile(r"""^\s+absent:\s*(""|'')\s*$""", re.M)


def empty_absent_cards(HF):
    """Row 5b-1841: each card that writes an empty `absent:` on an optional
    request need, read by the bridge client's own contract reader - what is
    sent to the add-in - must reach the binder as "" and be a need that may
    be left out. Until the owner's answer A (2026-11-20) both sides read the
    empty text as "nothing said", and all seven cards refused it."""
    sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
    import heron_bridge_client as BC
    found = []
    library = os.path.join(ROOT, "brain", "fragments")
    for folder in sorted(os.listdir(library)):
        path = os.path.join(library, folder, "fragment.yaml")
        try:
            text = io.open(path, encoding="utf-8").read()
        except (IOError, OSError):
            continue
        if not EMPTY_ABSENT.search(text):
            continue
        needs = BC.fragment_needs(path) or []
        empties = [n for n in needs if n.get("absent") == ""
                   and str(n.get("optional")).strip().lower() == "true"
                   and n.get("source") == "request"]
        bad = [n["name"] for n in empties
               if HF.need_absent_text(n) != "" or not HF.need_may_be_absent(n)]
        found.append((bool(empties) and not bad,
                      "%s: %s left out binds \"\" (row 5b-1841)%s"
                      % (folder, ", ".join(n["name"] for n in empties) or "no need read",
                         " - refused: " + ", ".join(bad) if bad else "")))
    if not found:
        found.append((True, "no card writes an empty absent: today - the row "
                            "5b-1841 rule above is all there is to check"))
    return found


def line_style_values_may_be_left_out(HF):
    """Row 5b-2047: CREATE_LINE_STYLE's colour, weight and patternName may be
    left out, and each binds the value its C# already reads as "keep" - "",
    "0" and "". Read through the bridge client's contract reader, the one that
    sends the card to Revit. Until version 4 the three were not optional, and
    a call leaving out weight and patternName was refused as the caller's."""
    sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
    import heron_bridge_client as BC
    path = os.path.join(ROOT, "brain", "fragments", "create-line-style", "fragment.yaml")
    needs = dict((n.get("name"), n) for n in (BC.fragment_needs(path) or []))
    found = []
    for name, wanted in (("colour", ""), ("weight", "0"), ("patternName", "")):
        need = needs.get(name)
        ok_here = (need is not None and HF.need_may_be_absent(need)
                   and HF.need_absent_text(need) == wanted)
        found.append((ok_here, "create-line-style: %s left out binds \"%s\" (row 5b-2047)"
                      % (name, wanted)))
    return found



def typed_numbers_are_real(text):
    """2026-12-21: double.TryParse takes "NaN" whatever NumberStyles says, and
    every comparison with NaN is false - so check-minimum-clearance given
    Walls=NaN found nothing too close. The point and parameter branches refused
    one already (5b row 3); a plain number, a list of numbers and a table of
    numbers did not. Read as text - the binder calls Revit."""
    parses = [m.start() for m in re.finditer(r"double\.TryParse\(", text)]
    unguarded = [text.count("\n", 0, at) + 1 for at in parses
                 if "IsReal(" not in text[at:at + 900]
                 and "double.IsNaN(" not in text[at:at + 1800]]
    return [(len(parses) >= 6 and not unguarded,
             "every number the binder reads is refused when it is not a real one - "
             "%d read(s), unguarded at line(s): %s" % (len(parses), unguarded or "none"))]


def cards_own_numbers_bind(text, HF):
    """2026-12-22: a card's own `absent:` for a number must be one the binder
    takes. c4eb67e4c refused every NaN, the card's own "not given" included, so
    CREATE_FLOOR and five more were refused with the value left out. Two halves:
    the binder asks CardSaysNotGiven BEFORE it converts, and every number card in
    the library says a real number or exactly NaN."""
    sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
    import heron_bridge_client as BC
    asked = text.find("HeronBindingNote.CardSaysNotGiven(type, defaulted)")
    converts = text.find("FromRequest(givenText, type, name, target, selected,")
    found = [(0 <= asked < converts,
              "the binder asks CardSaysNotGiven of the card's own default, before converting it")]
    library = os.path.join(ROOT, "brain", "fragments")
    read, bad = 0, []
    for folder in sorted(os.listdir(library)):
        path = os.path.join(library, folder, "fragment.yaml")
        try:
            card = io.open(path, encoding="utf-8").read()
        except (IOError, OSError):
            continue
        if "absent:" not in card:
            continue
        for need in BC.fragment_needs(path) or []:
            if need.get("source") != "request" or need.get("type") not in ("double", "Double"):
                continue
            word = HF.need_absent_text(need)
            if word is None:
                continue
            read += 1
            if word == "NaN":
                continue
            try:
                real = math.isfinite(float(word))
            except ValueError:
                real = False
            if not real:
                bad.append("%s %s: %s" % (folder, need["name"], word))
    found.append((read > 0 and not bad,
                  "every number a card may leave out is one the binder takes - %d read, refused: %s"
                  % (read, ", ".join(bad) or "none")))
    return found


def linked_picks_are_said(text):
    """ROW 5b-2612: the binder asks Revit what is picked inside a link, on the
    document it reads the selection of, and only says it - nothing is bound.

    -> [(ok, what)]"""
    links = io.open(os.path.join(os.path.dirname(CALL_SITE), "RevitFragmentLinks.cs"),
                    encoding="utf-8").read()
    at = links.find("IDictionary<string, int> PickedInLinks(")
    asks = links[at:links.find("DeleteCard = ", at)] if at >= 0 else ""
    before, _, after = asks.partition("return found;")
    read = text.find("var ids = uidoc.Selection.GetElementIds();")
    asked = text.find("pickedInLinks = PickedInLinks(uidoc, active, out linksNotAsked);")
    uses = re.findall(r"\bpickedInLinks\b", text)
    return [
        (0 <= read < asked < text.find("var selectable = 0;"),
         "what is picked in a link is asked where the selection is read (row 5b-2612)"),
        ("? HeronBindingNote.NothingToTake(pickedInLinks, linksNotAsked)" in text
         and "Nothing is selected in Revit" not in text,
         "and the refusal's words come from the rule the host checks"),
        # declared, filled, and handed to the four sentences: nowhere else
        (len(uses) == 6 and text.count("HeronBindingNote.LinkedLeftOut(name, pickedInLinks)") == 2,
         "a mix, and a tool that runs without a selection, say what was left out - and nothing is bound from it"),
        ('GetMethod("GetReferences", Type.EmptyTypes)' in before and "if (ask == null)" in before
         and "typeof(RevitLinkInstance)).Any()" in before and "Selection.GetReferences()" not in links
         and "ask.Invoke(uidoc.Selection, null)" in after and "LinkedElementId" in after,
         "before Revit 2023 it is 'not asked', and only in a model that has a link"),
        (re.search(r"catch \(Exception\)\s*\{[^}]*notAsked = true;", after) is not None,
         "and a Revit that will not say is 'not asked' too, never 'none'"),
        ("HeronBindingNote.WordForLinked(givenText, pickedInLinks, linksNotAsked)" in text
         and text.count("problem = pickedElsewhere ?? ") == 2,
         "the word `selected`, for one element and for a list, says what is picked in a link (row 5b-2613)"),
    ]


def names_there_are(text):
    """ROW 5b-2615: a revision is asked by its full name first, so nothing that
    bound before binds differently, and the lists are only words.

    -> [(ok, what)]"""
    at = text.find("private static ElementId OneRevision(")
    one = text[at:text.find("private static bool IsTypeNeedName(", at)] if at >= 0 else ""
    exact = one.find("if (exact.Count == 1) return exact[0].Id;")
    lists = re.findall(r"HeronNearNames\.There\(text, [^;]*;\s*return null;", text)
    return [
        ("return OneRevision(doc, text, out problem);" in text
         and 0 <= exact < one.find("HeronNearNames.RevisionsSaid(text, rows)")
         and "if (hits.Count == 1) return ids[hits[0]];" in one,
         "a revision is asked by its full name first, then by its other words, and only one match binds (row 5b-2615)"),
        # the fourth is a 3D view's, row 5b-2616: tests/test_view3d_by_name.py
        (len(lists) == 3 and text.count("HeronNearNames.There(") == 4,
         "a revision, a level or a named class not found lists the names there are, and binds nothing"),
    ]


def one_room_by_any_of_its_names(text):
    """Row 5b-3071: a room was matched by "Name Number" alone. The rule -
    which it is, and the words when it is more than one - runs in the host."""
    at = text.find('if (wanted == "SpatialElement")')
    own = text.find("private static object OneRoom(")
    body = text[own:text.find("\n        }\n", own)] if own >= 0 else ""
    return [(at >= 0 and "return OneRoom(doc, text, out problem);" in text[at:at + 120],
             "a room, space or area has a lookup of its own (5b-3071)"),
            ("HeronNearNames.RoomsSaid(" in body and "hits.Count == 1" in body
             and "HeronNearNames.WhichRoom(" in body,
             "which binds only when exactly one is meant, and names each one when more are"),
            (body.count("BuiltInParameter.ROOM_NAME") == 1 and ".Number" in body and "Level" in body,
             "and reads its name, its number and its level apart")]


def refusals_name_the_input(text):
    """ROW 5b-2614: the one place a caller's value is converted is the one place
    its refusal is worded with the input's name - so no type can be missed.

    -> [(ok, what)]"""
    converts = text.count("FromRequest(givenText, type, name, target, selected,")
    at = text.find("FromRequest(givenText, type, name, target, selected,")
    after = text[at:at + 700] if at >= 0 else ""
    return [
        (converts == 1 and "HeronBindingNote.WhichInput(name, givenText, defaulted != null, problem)" in after,
         "every value refused as typed names its input, whatever its type (row 5b-2614)"),
        ('Json.Error("bad_request_value", problem)' not in text,
         "and no refusal of a value goes out without it"),
    ]


def main():
    """Hand the fragment's own rule to the host, run the suite, and clear up."""
    block = part_names_block()
    folder = tempfile.mkdtemp(prefix="heron-binding-note-")
    try:
        handed = part_names_source(folder, block) if block is not None else None
        return _suite(handed, block)
    finally:
        shutil.rmtree(folder, ignore_errors=True)


def _suite(handed, block):
    tfm = _tfm()
    if tfm is None:
        print("COULD NOT RUN - no framework here that an installed SDK can")
        print("  build AND an installed runtime can run. This suite BUILDS")
        print("  its host and then runs it, so it needs both.")
        print("  Linux:   apt-get install -y dotnet-sdk-10.0")
        print("  This is exit 3, which is NOT a pass: nothing was checked.")
        return COULD_NOT_RUN

    out_dir = "bin/x64/Debug-%s/" % tfm
    # READ THE OUTPUT RATHER THAN ONLY PIPING IT. `subprocess.call` with
    # stdout=PIPE and nobody reading deadlocks as soon as the child fills the
    # OS pipe buffer - 64 KiB on Linux, which a verbose restore failure
    # passes easily. Demonstrated rather than assumed: a child writing 1 MB
    # to a piped stdout under `call` never returns. The suite would then hang
    # until the outer CI timeout instead of saying PASS, FAIL or NOT RUN.
    # `run` reads the pipe, so it cannot fill, and the captured text is then
    # there to PRINT - which the old version threw away, leaving a build
    # failure with no diagnostic. A Codex review on PR #212 raised both.
    # THE FRAGMENT'S OWN RULE, WHEN IT HAS ONE (row 5b-1120). Without it the
    # host still builds, and its last section fails as checks.
    part_names = ["-p:HeronFragmentPartNames=%s" % handed] if handed else []
    built = subprocess.run(
        ["dotnet", "build", HOST, "-p:RevitVersion=2024",
         "-p:HeronTfm=%s" % tfm, "-p:OutputPath=%s" % out_dir] + part_names,
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        print("FAILED - the test host did not build for %s." % tfm)
        print("  dotnet build %s -p:RevitVersion=2024 -p:HeronTfm=%s "
              "-p:OutputPath=%s" % (HOST, tfm, out_dir))
        said = (built.stdout or b"").decode("utf-8", "replace").strip()
        for line in said.splitlines()[-25:]:
            print("    %s" % line)
        return 1

    dll = os.path.join(HOST, out_dir, "Heron.BindingNote.TestHost.dll")
    if not os.path.exists(dll):
        print("FAILED - built, and %s is not there." % dll)
        return 1

    # The host prints its own checks; they are the output of this suite.
    sys.stdout.flush()
    ran = subprocess.call(["dotnet", dll])
    if ran != 0:
        # Said here too, or a host built with no block reads only as its own
        # failed checks and never names the reason.
        if block is None:
            print()
            print("  FAIL  %s has no PART NAMES block to hand the host "
                  "(row 5b-1120)" % os.path.relpath(ROUTING, ROOT))
        return ran

    # AND THE ONE CHECK THE HOST CANNOT MAKE, about the call rather than the
    # formatter. Last, so that a failure here is never confused with the
    # formatter's own.
    ok, said = crosses_the_seam()
    print()
    print("  %s  the production call passes the survivor first - %s"
          % ("ok  " if ok else "FAIL", said))

    # The same crude read for row 5b-252's rule: the host proves what
    # AbsentValue answers, and only this can see that the binder asks it.
    try:
        text = io.open(CALL_SITE, encoding="utf-8").read()
    except (IOError, OSError):
        text = ""
    asks = "HeronBindingNote.AbsentValue(type, optional)" in text
    print("  %s  the binder asks AbsentValue before refusing an absent "
          "request need" % ("ok  " if asks else "FAIL"))

    # Row 5b-488's: the card's own default is asked FIRST, and what it names
    # goes through the same conversion as a typed value - so the note says so.
    declared_at = text.find("HeronBindingNote.DeclaredAbsent(optional, absentWord)")
    absent_at = text.find("HeronBindingNote.AbsentValue(type, optional)")
    declares = (declared_at >= 0 and absent_at >= 0 and declared_at < absent_at
                and "givenText = defaulted;" in text
                and "the card's own default (optional)" in text)
    print("  %s  the binder asks DeclaredAbsent before AbsentValue, and reads "
          "the card's default as a typed value" % ("ok  " if declares else "FAIL"))
    asks = asks and declares

    # ROW 5b-1110: an optional need given and the same one left out were two
    # texts, so one tool was compiled twice. Every need goes through one line.
    loose = text.count('.Append(" = (").Append(type).Append(")__heron[')
    lines = re.findall(r"lines\.Append\(HeronBindingNote\.Line\(type, name,\s*"
                       r"(HeronBindingNote\.AbsentValue\(type, optional\)|\w+)\)\);", text)
    same = (loose == 0 and sorted(lines) == ["HeronBindingNote.AbsentValue(type, optional)", "absent",
                                             "emptyWord", "emptyWord", "emptyWord"])
    gone = text.count("globals.__heron.Remove(name);")
    print("  %s  an optional need is bound by one line, given or not" % ("ok  " if same else "FAIL"))
    print("  %s  and one left out takes nothing an earlier step was given" % ("ok  " if gone == 2 else "FAIL"))
    # THE STEPS FIRST: they bind into the same store, so a bind before them would
    # let a step take away, or leave behind, a value of this tool's own.
    steps = text.find("var setupError = RunSetupSteps(request")
    late = text.find("if (bindAfterSetup || confirmed != null)")
    first = (text.count("RunSetupSteps(request,") == 1 and 0 < steps < late
             and "var bindAfterSetup = writing && setupSteps != null && setupSteps.Count > 0;" in text
             and re.search(r"if \(!bindAfterSetup\)\s*\{\s*var early = bindAndCompile\(\);", text) is not None)
    print("  %s  and a tool with setup steps is bound after every one of them" % ("ok  " if first else "FAIL"))
    asks = asks and same and gone == 2 and first

    # And row 5b-322's: the host proves what EmptyWhenAbsent answers, and only
    # this can see that the binder asks it before refusing an unfilled list.
    empties = "HeronBindingNote.EmptyWhenAbsent(type, optionalWord)" in text
    print("  %s  the binder asks EmptyWhenAbsent before refusing an unfilled "
          "element list" % ("ok  " if empties else "FAIL"))

    # Row 5b-1320's other half: the host proves what EmptyMeansAbsent answers;
    # only this can see that the binder asks it BEFORE converting a given
    # value - inViewOnly= was looked up as a view named "" and refused.
    asked_at = text.find("HeronBindingNote.EmptyMeansAbsent(givenText, optional)")
    converts_at = text.find("FromRequest(givenText, type, name, target, selected,")
    blanks = asked_at >= 0 and converts_at >= 0 and asked_at < converts_at
    print("  %s  the binder asks EmptyMeansAbsent of a value given, before "
          "converting it (row 5b-1320)" % ("ok  " if blanks else "FAIL"))
    empties = empties and blanks

    linked = linked_carry_is_refused(text)
    for ok_here, said_here in linked:
        print("  %s  %s" % ("ok  " if ok_here else "FAIL", said_here))
    linked_ok = all(ok_here for ok_here, _ in linked)

    # Q-111 (a): the binder's half of the opt-in, read as text.
    opted = linked_read_is_opt_in(text)
    for ok_here, said_here in opted:
        print("  %s  %s" % ("ok  " if ok_here else "FAIL", said_here))
    linked_ok = linked_ok and all(ok_here for ok_here, _ in opted)

    typed = (typed_ids_only_on_a_read(text) + one_id_is_a_list(text)
             + mixed_ids_are_recorded(text) + lists_split_by_one_rule(text)
             + typed_numbers_are_real(text) + linked_picks_are_said(text)
             + refusals_name_the_input(text) + names_there_are(text)
             + one_room_by_any_of_its_names(text.replace("\r\n", "\n")))
    for ok_here, said_here in typed:
        print("  %s  %s" % ("ok  " if ok_here else "FAIL", said_here))
    typed_ok = all(ok_here for ok_here, _ in typed)

    # The Python half of the same rule, word for word on the same cases.
    sys.path.insert(0, os.path.join(ROOT, "brain"))
    import heron_fragment as HF
    mirror = [
        ({"name": "elements", "type": "IList<Element>", "optional": "true"}, True),
        ({"name": "elements", "type": "IList< Element >", "optional": " True "}, True),
        ({"name": "elements", "type": "IEnumerable<Element>", "optional": "true"}, True),
        ({"name": "elements", "type": "IList<Element>"}, False),
        ({"name": "elements", "type": "IList<Element>", "optional": "false"}, False),
        ({"name": "ids", "type": "IList<ElementId>", "optional": "true"}, False),
        ({"name": "element", "type": "Element", "optional": "true"}, False),
        ({"name": "elements", "type": "IList<Element>", "source": "request",
          "optional": "true"}, False),
        # 2026-11-01, GROUP_AND_COUNT v2: the host binds it null.
        ({"name": "quantities", "type": "IDictionary<ElementId, double>",
          "optional": "true"}, True),
        ({"name": "quantities", "type": "IDictionary<ElementId, double>"}, False),
        ({"name": "values", "type": "IDictionary<ElementId, string>",
          "optional": "true"}, False),
        # 2026-11-01: a curve list marked optional binds empty, as the host's
        # EmptyWhenAbsent does (SET_VIEW_CROP's `boundary`).
        ({"name": "boundary", "type": "IList<Curve>", "optional": "true"}, True),
        ({"name": "boundary", "type": " IList< Curve > ", "optional": " True "}, True),
        ({"name": "boundary", "type": "IList<Curve>"}, False),
        ({"name": "curve", "type": "Curve", "optional": "true"}, False),
    ]
    agrees = all(HF.need_may_be_empty(need) == want for need, want in mirror)
    print("  %s  heron_fragment.need_may_be_empty answers the %d cases the host "
          "does" % ("ok  " if agrees else "FAIL", len(mirror)))

    # Row 5b-488's mirror: DeclaredAbsent's cases, and what need_may_be_absent
    # then answers. Asked without calling a name the old module may not have.
    absent_text = getattr(HF, "need_absent_text", None)
    print("  %s  heron_fragment has need_absent_text at all"
          % ("ok  " if absent_text is not None else "FAIL"))
    declared = [
        ({"name": "which", "type": "string", "source": "request",
          "optional": "true", "absent": "all"}, "all", True),
        ({"name": "which", "type": "string", "source": "request",
          "optional": " True ", "absent": "  all "}, "all", True),
        ({"name": "which", "type": "string", "source": "request",
          "absent": "all"}, None, False),
        ({"name": "which", "type": "string", "source": "request",
          "optional": "false", "absent": "all"}, None, False),
        ({"name": "which", "type": "string", "source": "request",
          "optional": "true"}, None, False),
        # Row 5b-1841, the owner's answer A (2026-11-20): an EMPTY absent: is
        # the empty text, so the need may be left out - as the host binds it.
        ({"name": "room", "type": "string", "source": "request",
          "optional": "true", "absent": ""}, "", True),
        ({"name": "which", "type": "string", "source": "request",
          "optional": "true", "absent": "   "}, "", True),
        ({"name": "room", "type": "string", "source": "request",
          "absent": ""}, None, False),
        ({"name": "room", "type": "string", "source": "request",
          "optional": "false", "absent": ""}, None, False),
        ({"name": "includeLinks", "type": "bool", "source": "request",
          "optional": "true"}, None, True),
        # Row 5b-1320: a View marked optional binds null - the whole model.
        ({"name": "inViewOnly", "type": "View", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "inViewOnly", "type": " View ", "source": "request",
          "optional": " True "}, None, True),
        ({"name": "inViewOnly", "type": "View", "source": "request"}, None, False),
        ({"name": "inViewOnly", "type": "View", "source": "request",
          "optional": "false"}, None, False),
        ({"name": "view", "type": "View", "source": "model",
          "optional": "true"}, None, False),
        # 2026-11-01: a view list marked optional binds empty, as the host's
        # AbsentValue does - and only that spelling, only when marked.
        ({"name": "views", "type": "IList<View>", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "views", "type": " IList<View> ", "source": "request",
          "optional": " True "}, None, True),
        ({"name": "views", "type": "IList<View>", "source": "request"},
         None, False),
        ({"name": "names", "type": "IList<string>", "source": "request",
          "optional": "true"}, None, False),
        # 2026-11-01: one Element or one MEPSystemType marked optional binds
        # null, as the host's AbsentValue does - only when marked.
        ({"name": "start", "type": "Element", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "start", "type": " Element ", "source": "request",
          "optional": " True "}, None, True),
        ({"name": "start", "type": "Element", "source": "request"}, None, False),
        ({"name": "systemType", "type": "MEPSystemType", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "systemType", "type": "MEPSystemType", "source": "request"},
         None, False),
        ({"name": "systemType", "type": "PipingSystemType", "source": "request",
          "optional": "true"}, None, False),
        # 2026-11-01: an Element marked optional binds null and a point list
        # empty, as the host's AbsentValue does (CREATE_OPENING's family half).
        ({"name": "host", "type": "Element", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "host", "type": "Element", "source": "request"},
         None, False),
        ({"name": "boundary", "type": "IList<XYZ>", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "point", "type": "XYZ", "source": "request",
          "optional": "true"}, None, False),
        # 2026-12-03 (WN-67): a curtain wall type or a curtain system type
        # marked optional binds null, as the host's AbsentValue does.
        ({"name": "curtainWallType", "type": "WallType", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "curtainSystemType", "type": "CurtainSystemType", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "wallType", "type": "WallType", "source": "request"}, None, False),
        # 2026-12-22: a level marked optional binds null, as the host's
        # AbsentValue does (SET_VIEW_UNDERLAY cleared with no levels).
        ({"name": "baseLevel", "type": "Level", "source": "request",
          "optional": "true"}, None, True),
        ({"name": "baseLevel", "type": "Level", "source": "request"}, None, False),
        ({"name": "levels", "type": "IList<Level>", "source": "request",
          "optional": "true"}, None, False),
        ({"name": "floorType", "type": "FloorType", "source": "request",
          "optional": "true"}, None, False),
    ]
    mirrored = absent_text is not None and all(
        absent_text(need) == text and HF.need_may_be_absent(need) == may
        for need, text, may in declared)
    print("  %s  heron_fragment.need_absent_text and need_may_be_absent answer "
          "the %d cases the host does" % ("ok  " if mirrored else "FAIL",
                                         len(declared)))

    # Row 5b-1841: every card that writes `absent: ""` now binds what it says
    # leaving the value out means - read through the reader that sends the
    # card to Revit, so the "" is the text the binder is handed.
    blanks = empty_absent_cards(HF)
    for ok_here, said_here in blanks:
        print("  %s  %s" % ("ok  " if ok_here else "FAIL", said_here))
    mirrored = mirrored and all(ok_here for ok_here, _ in blanks)

    # Row 5b-2047: CREATE_LINE_STYLE's three "keep" values may be left out.
    styles = line_style_values_may_be_left_out(HF)
    for ok_here, said_here in styles:
        print("  %s  %s" % ("ok  " if ok_here else "FAIL", said_here))
    mirrored = mirrored and all(ok_here for ok_here, _ in styles)

    # 2026-12-22: a card's own NaN is "not given", never a typed number.
    numbers = cards_own_numbers_bind(text, HF)
    for ok_here, said_here in numbers:
        print("  %s  %s" % ("ok  " if ok_here else "FAIL", said_here))
    mirrored = mirrored and all(ok_here for ok_here, _ in numbers)

    # Q-111 (a): the card's half - who may say `linked:` at all.
    words = linked_words_checked(HF)
    for ok_here, said_here in words:
        print("  %s  %s" % ("ok  " if ok_here else "FAIL", said_here))
    mirrored = mirrored and all(ok_here for ok_here, _ in words)

    # Rows 5b-1120 and 5b-1549: what the host cannot see of the fragment.
    parts = routing_part(block)
    for ok_here, said_here in parts:
        print("  %s  %s" % ("ok  " if ok_here else "FAIL", said_here))
    parts_ok = all(ok_here for ok_here, _ in parts)

    return 0 if (ok and asks and empties and linked_ok and typed_ok and agrees
                 and mirrored and parts_ok) else 1


if __name__ == "__main__":
    sys.exit(main())
