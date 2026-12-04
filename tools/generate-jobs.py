#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-DEV-RVT-013
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
The Revit Test Agent's arranging half - the derivable part of a job file, typed
by a machine that cannot misspell.

    python tools/generate-jobs.py                          to the screen
    python tools/generate-jobs.py --out tools/jobs/next.yaml
    python tools/generate-jobs.py --risk MODIFY --out tools/jobs/modify.yaml

Then FILL IN the category and the view, and check it before it costs a session:

    python tools/batch-prove.py tools/jobs/next.yaml --dry-run

WHY THIS EXISTS
---------------
`tools/batch-prove.py` takes a hand-written job list. Most of that list is
derivable from the fragment library, and the hand-written part is where the
mistakes are: **six input names were mistyped on 2026-09-09 alone**, `widthMm`
for `width` and `sortByFields` for `sortFieldNames` among them. A mistyped input
name is not a small error - the fragment refuses, or worse binds nothing and
reports zero, and both read exactly like a fragment that is broken.

FRAGMENT-ISSUES 3h.4 asked for this, fourth of four, and said what it must not
do in the same breath. That half is below.

WHAT IT DERIVES, AND FROM WHERE - every one from a file, none from memory
------------------------------------------------------------------------
  which fragments        `heron-status: DRAFT` and no run record in
                         `brain/proof-drafts/runs/`. Finished work is not
                         re-proved and unfinished work is not re-run blind
  `write: true`          the fragment's own `risk:`, compared against the risk
                         `run_fragment_write` carries in
                         `platform/Heron.Core/HeronOperationRegistry.cs`
  the setup chain        whether the fragment needs anything a FRAGMENT
                         provides. If it does not, it gets no setup
  THE INPUT NAMES        `contract.needs`, spelled out. **This is the point of
                         the tool.** Every `source: request` name, exactly as
                         the contract writes it, with its type beside it
  what cannot be run     a need whose shape Revit has no way to receive
                         (D-54) is MARKED rather than emitted as a job that
                         would refuse the moment it reached the model

WHAT IT WILL NOT DERIVE, DELIBERATELY
-------------------------------------
**The category and the view are left blank.** They are judgement - which
category this model has, which view holds a small number of them - and a wrong
category produces a confident meaningless result. That happened **eleven times
in one batch** on 2026-09-09. This tool removes the errors a person makes while
TYPING; it does not remove the judgement a person has to make, and pretending
otherwise would make it worse than useless.

The same goes for `expect:`, for every value, and for the negative case. What is
emitted is the NAME, correctly spelled, with a blank beside it and a note saying
what has to be decided. `.claude/skills/fragment-proving/SKILL.md` is how to
decide it.

THE CANDIDATE LIST IS A LOCAL FACT, AND SO IS THIS FILE'S OUTPUT
----------------------------------------------------------------
`brain/proof-drafts/runs/` is **gitignored**. A run record is written on the
machine that has Revit, and it never travels - so on a fresh clone every fragment
looks as though it has never been in front of a model, and on the proving machine
the list shrinks each time a batch finishes.

That is right rather than broken: the question this tool asks is *"what is left to
try HERE"*, and the answer depends on what has already been tried here. Two things
follow. **Generate it on the machine that will run it**, and **generate it fresh** -
a job file committed on Tuesday is a claim about Tuesday, and this repository has
been bitten twice by a number that was true when it was typed.

THE SHAPE IS `tools/jobs/example.yaml`'S, EXACTLY
-------------------------------------------------
Same keys, same nesting, same meaning. `batch-prove.py` already parses that file
and this one does not get to change the parser - a generator that invents its own
dialect is a second parser waiting to disagree with the first. What is emitted is
read back with `yaml.safe_load` before it is written out, so a file that would
not parse is never handed to anybody.
"""

import argparse
import difflib
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_fragment as HF                                     # noqa: E402

# IMPORTED, NOT COPIED - the same argument `batch-prove.py` makes about
# `looks_empty`. `RUNNABLE_RISKS` is the client's own list of what it will send
# to Revit at all, and a second copy here would emit jobs for fragments the
# client refuses on the doorstep. The list changes when Publish and Admin become
# reachable; it should change in one place.
import heron_bridge_client as CLIENT                            # noqa: E402

try:
    import yaml
except ImportError:                                          # pragma: no cover
    import heron_install as INSTALL
    sys.stderr.write("A job file is YAML, so this needs PyYAML. In the Heron folder:\n"
                     "  %s\n" % INSTALL.install_line("pip install --user pyyaml"))
    raise

RUNS = os.path.join(ROOT, "brain", "proof-drafts", "runs")
REGISTRY = os.path.join(ROOT, "platform", "Heron.Core", "HeronOperationRegistry.cs")
PERMISSIONS = os.path.join(ROOT, "platform", "Heron.Core", "HeronPermissions.cs")


# ---------------------------------------------------------------------------
# 1. What Revit has a way to receive (D-54)
# ---------------------------------------------------------------------------
#
# `RevitFragment.FromRequest` turns one caller-supplied string into the type the
# contract declares, and it refuses anything it has no rule for. The list below
# is that method's branches, transcribed - which is a copy, and a copy is
# normally the thing this repository argues against.
#
# IT IS A COPY ON PURPOSE, AND THE ALTERNATIVE IS WORSE. The authority is C#
# inside the add-in; nothing in Python can call it, and asking Revit would mean a
# live session to answer a question about a text file. So it is transcribed, kept
# next to the file it came from by name, and CHECKED rather than trusted:
# `tests/test_generate_jobs.py` reads the branches out of `RevitFragment.cs` and
# fails when the two disagree. A copy that is checked is a different thing from a
# copy that is remembered.
#
# Types are compared with every space removed, because `FromRequest` does the
# same - `IList<string>` and `IList< string >` are one type to Revit.
RECEIVABLE = frozenset([
    # Scalars.
    "string", "String",
    "int", "Int32",
    "double", "Double",
    "bool", "Boolean",
    # Resolved inside Revit, by name, and refused when the name matches twice.
    # `Element` is the odd one: it means either a TYPE to build with or one
    # PARTICULAR element, and both are written `Element` in a contract. THE
    # NEED'S NAME IS WHAT TELLS THEM APART - see is_type_need_name.
    #
    # This file used to say it "cannot tell them apart and does not try to",
    # emitting the job and leaving Revit to refuse. Revit did not refuse: a
    # typed name resolved to a TYPE and the fragment ran on it, so all twelve
    # came back 0 with no error and a findings line naming the type. Measured
    # 2026-09-10 - of the 39 jobs offered, 27 were genuinely testable.
    "View", "Level", "Category", "BuiltInCategory", "Element",
    # THE NARROWED ONES. A contract that says WallType where it means one
    # resolves among wall types alone, where "Generic - 200mm" is unique - the
    # same name against every element type in the model may not be. Three are
    # deliberately a base class because the fragment asking is polymorphic:
    # HostObjAttributes branches to ceiling or floor, MEPCurveType to cable tray
    # or conduit, FilterElement to a rule filter or a selection filter.
    "WallType", "FloorType", "CeilingType", "FilledRegionType",
    "HostObjAttributes", "MEPCurveType", "FamilySymbol",
    "Phase", "FilterElement",
    # THE FOURTH SIBLING, ADDED 2026-09-19. Wall, floor and ceiling each had a
    # row and roof did not, and the lookup had always worked - `RoofType`
    # derives from `HostObjAttributes`, accepted since 2026-09-09. Only the
    # string comparison in the dispatch stood in the way, the same way it stood
    # in front of the six MEP type classes. `create-roof` was the one need.
    "RoofType",
    # Lists, comma separated.
    "IList<string>", "List<string>", "ICollection<string>", "IEnumerable<string>",
    "IList<int>", "List<int>",
    "IList<double>", "List<double>",
    # A POINT IS THREE NUMBERS IN MILLIMETRES, and a list of them is written
    # with semicolons between and commas within - "0,0,0; 5000,0,0". One comma
    # separated list cannot express it: "0,0,0,1000,0,0" is two points only if
    # you already know they come in threes.
    "XYZ", "IList<XYZ>", "List<XYZ>", "ICollection<XYZ>", "IEnumerable<XYZ>",
    # PAIRS OF POINTS, added 2026-09-14. A PIPE between pairs - "0,0,0; 5000,0,0
    # | 0,0,0; 0,5000,0" is two lines. `create-line`'s `pointPairs` is the only
    # need in the library shaped like this, and it was the only need that could
    # not be typed AT ALL; the third separator was held back until a fragment
    # wanted one rather than invented on spec. FRAGMENT-ISSUES row 91.
    "IList<IList<XYZ>>", "List<IList<XYZ>>", "IList<List<XYZ>>", "List<List<XYZ>>",
    "ICollection<IList<XYZ>>", "IEnumerable<IList<XYZ>>",
    "IList<View>", "List<View>", "ICollection<View>", "IEnumerable<View>",
    "IList<BuiltInCategory>", "List<BuiltInCategory>", "ICollection<BuiltInCategory>",
    "IList<Category>", "List<Category>", "ICollection<Category>",
    # ADDED 2026-09-13, when `create-duct` turned out to be unreachable behind a
    # string comparison. The six MEP type classes were the cheapest of the lot -
    # `DuctType`, `PipeType` and `FlexDuctType` all derive from `MEPCurveType`,
    # which was already accepted, so only the name a contract DECLARED stood in
    # the way. FRAGMENT-ISSUES row 28.
    "MechanicalSystemType", "DuctType", "FlexDuctType",
    "PipingSystemType", "PipeType", "MEPSystemType",
    # A 3D view is narrower than `View` on purpose: the three fragments asking
    # for one cast a ray through it, and a floor plan handed to
    # `ReferenceIntersector` is a run that cannot work.
    "View3D", "Material", "RevitLinkInstance",
    # A curtain system's type, 2026-12-03 (WN-67) - not a wall type, so it has
    # its own row in the add-in's resolver.
    "CurtainSystemType",
    # A Room's Name is its own Name PARAMETER - "Office 101" - not its type's,
    # so unlike an ordinary instance it names one room and not a thousand.
    "SpatialElement",
    # The only enum taken by name. Its three values have not moved 2020 to 2027;
    # `IFCVersion` stays refused because its members differ per release.
    "ViewDuplicateOption",
    # A TABLE BY NAME, added 2026-09-15 - D-73. Semicolons between entries and
    # an equals sign inside each, the same shape the overrides take:
    # "Walls=150; Structural Framing=50". Two needs in the whole library, and
    # BOTH FRAGMENTS HAD NEVER RUN A LINE - `check-minimum-clearance.rules` and
    # `check-model-standards.namePatterns` were refused without the value for
    # being unsupplied and refused with one for being untypeable, so the two
    # refusals closed the loop on each other. FRAGMENT-ISSUES row 98.
    #
    # THE KEY IS THE MODEL'S OWN WORD and is kept exactly as typed - a category
    # is "Structural Framing", capitals and space included. Normalising it the
    # way an override's key is normalised would match nothing and report a
    # clean sweep.
    "IDictionary<string,double>", "Dictionary<string,double>",
    "IDictionary<String,Double>",
    "IDictionary<string,string>", "Dictionary<string,string>",
    "IDictionary<String,String>",
    # Three numbers 0-255. There is no name to look up, and "red" would be this
    # file choosing a red for somebody else's drawing.
    "Color", "IList<Color>", "List<Color>",
    # AN ID IS THE THING, NOT A NUMBER. Resolved by naming what it belongs to
    # and taking `.Id` - which also keeps the add-in clear of
    # `new ElementId(int)`, the constructor that became `long` at 2024. The
    # need's NAME decides the class, and a name the table does not hold is
    # refused rather than guessed at.
    "ElementId",
    # AND A LIST OF IDS ALSO TAKES THE WORD `selected`, added 2026-09-14 - the
    # whole Revit selection, where the singular `Element` takes `selected` to
    # mean exactly ONE. Row 68 claimed `filter-elements-by-id` was already
    # unblocked by that word; it was not, because the word reached OneElement
    # and never reached the id-list branch.
    "IList<ElementId>", "List<ElementId>",
    "ICollection<ElementId>", "IEnumerable<ElementId>",
    # THE STRUCTURED VALUES, added 2026-09-14 at the owner's request. Each is an
    # object with no name to look up, so each is BUILT from what was typed:
    #
    #   OverrideGraphicSettings  "halftone=true; transparency=50"   9 settings
    #   ForgeTypeId              "Length" / "Text" / "YesNo"        by reflection,
    #                            because the type arrived at Revit 2021 and this
    #                            add-in compiles from one source for 2020 to 2027
    #   ParameterValue           "length 2700" / "integer 3"        the KIND is
    #                            said first, because 2700 alone could be a
    #                            length, a count or a price
    #
    # FRAGMENT-ISSUES row 91.
    "OverrideGraphicSettings", "ForgeTypeId", "ParameterValue",
    # THE SECOND SET, NAMED BY CATEGORY - added 2026-09-19. Three fragments
    # declare a caller-supplied `IList<Element>` and all three are the same
    # shape: a first set down the chain and a second the caller names.
    # `check-room-mep-completeness.devices`, `connect-air-terminals.ducts` and
    # `propose-mep-openings.hosts`, the last of which names the precedent in
    # its own contract - the same shape FIND_CLASHES uses for its second set.
    #
    # `selected` IS REFUSED FOR THIS ONE, where the id list accepts it: the
    # first set of all three already arrives that way, so the word would hand
    # the same elements to both roles. Narrower on purpose.
    "IList<Element>", "List<Element>", "ICollection<Element>",
    "IEnumerable<Element>",
    # A LINE IS TWO POINTS AND A LIST OF CURVES IS PAIRS OF THEM - added
    # 2026-09-19 and no new spelling: both are `PointPairs`, which has parsed
    # this shape since 2026-09-14 and whose own refusal calls a pair "a line".
    # `rotate-elements-about-axis.axis` and `place-line-based-family.curves`.
    #
    # THE DIMENSIONS DID NOT COME BACK WITH IT. `create-linear-dimension` wanted
    # a Line AND an `IList<Reference>` until 2026-10-03, when version 2 took
    # typed references instead (grid, level, plane, line id, wall face). This
    # row never freed it, and must not be read as having done so.
    "Line",
    "IList<Curve>", "List<Curve>", "ICollection<Curve>", "IEnumerable<Curve>",
    # AN ELECTRICAL PANEL, BY ITS OWN PANEL NAME - added 2026-09-19. The same
    # argument as `SpatialElement`, one layer along: an instance normally has
    # only its TYPE's name, and a panel is the exception because its Panel Name
    # is its own - "LP-1", unique on the schedule, and the name
    # `create-mep-system` reads back as `PanelName` (create-electrical-circuit
    # did, until it was merged in on 2026-11-01). The
    # need's NAME is what reaches it; every other FamilyInstance is refused.
    "FamilyInstance",
])

# The two `FromRequest` refuses BY NAME, with the reason it gives. Everything
# else falls through to its catch-all, and the catch-all is what `Element`,
# `FamilySymbol`, `OverrideGraphicSettings`, `View3D`, `Color` and the rest meet.
#
# Repeating the reasons here rather than saying "not supported" is the whole
# value of the marking: a reader of the generated file learns that a point is
# waiting on a UNITS DECISION and an id on a 2024 TYPE CHANGE, which are
# different problems with different fixes, and neither is "the fragment is bad".
NAMED_REFUSALS = [
    # WHAT IS LEFT OF THE POINT REFUSAL after 2026-09-14. A point, a list of
    # points and a list of PAIRS are all typeable now; anything nesting deeper
    # is not, and the row is kept rather than deleted so an absent shape does
    # not read as an overlooked one.
    ("XYZ",
     lambda t: "XYZ" in t,
     "points nested deeper than pairs - a point is three millimetre numbers, a "
     "list of them is written \"0,0,0; 5000,0,0\" and pairs are separated with "
     "a pipe, but this nests them further and there is no way to write that yet"),
    # THE ElementId ROW LEFT THIS LIST ON 2026-09-13. It used to read "its type
    # changed size at Revit 2024 and the add-in builds 2020 to 2027 from one
    # source. Name the thing instead, or select it" - and naming the thing is
    # exactly what the add-in now does: it resolves the level, the sheet or the
    # type by name and takes `.Id` off it. An id that is never CONSTRUCTED never
    # meets the constructor that changed, so the reason retired itself.
    # FRAGMENT-ISSUES row 28.
    # A FACE, AND IT IS NOT A MISSING RULE. Added to this list 2026-09-14 when
    # the other four structured types left it: without a row here
    # `place-family-on-face` fell to the catch-all, which ends "this is not one
    # of them YET" - and yet is exactly wrong. A Reference is produced by a
    # mouse coming to rest on geometry and no text names one, so there is
    # nothing here waiting to be written. D-72.
    ("Reference",
     lambda t: t == "Reference" or ("Reference>" in t and "Referenc" in t),
     "a FACE - a particular solid, on a particular element, seen in a "
     "particular view. It is picked with a mouse and no text names one, so "
     "this is not a rule waiting to be written: it needs Revit's own picking"),
    # STILL REFUSED, BUT NARROWER AS OF 2026-09-15. `<string, double>` and
    # `<string, string>` are typeable now - D-73, and see RECEIVABLE - so this
    # branch is what is LEFT: a dictionary keyed by something that is not a
    # name, `IDictionary<ElementId, double>` above all, where the key is a
    # thing in the model rather than a word. Those four needs are all
    # `source: host` and arrive down the chain, so none of them is waiting on
    # this row; it stays so a future request-sourced one is refused by name
    # instead of falling to the catch-all.
    ("IDictionary",
     lambda t: t.startswith("IDictionary") or t.startswith("Dictionary"),
     "pairs of values keyed by something that is not a name. A table keyed BY "
     "NAME is typeable - \"Walls=150; Structural Framing=50\" - but a key that "
     "is an element or an id has no text that says which one"),
]


# NO LONGER A REFUSAL, AS OF 2026-09-13. `RevitFragment.OneElement` now accepts
# the word `selected` for these, meaning the ONE element chosen in Revit - so a
# need like `host` or `target` is arrangeable rather than blocked, and the job
# file says so instead of listing it as unreachable. Thirteen fragments were
# sitting behind the old sentence, which told the caller to select the element
# and gave them no word to then type.
#
# STILL EXACTLY ONE. Zero selected and two selected are both refused by the
# add-in, because a Revit selection has no order this may rely on and taking
# one of three would be a guess.
ELEMENT_INSTANCE_REASON = (
    "one PARTICULAR element. Select it in Revit and pass `selected` - the "
    "add-in binds the ONE element chosen, and refuses if none or several are. "
    "(A need named like `wallType` is a type to build with, and that one IS "
    "typed by name)")


# MOVED to brain/heron_fragment.py on 2026-09-23 so `how_to_type` can apply the
# same rule - see the note there. THE SAME RULE AS `IsTypeNeedName` IN
# RevitFragment.cs STILL: this file decides whether to EMIT a job and Revit
# decides whether to REFUSE it, so the two disagreeing shows up as a job that
# is generated every time and then always declines - which is worse than
# either behaviour alone, because the job file then looks like a worklist.
is_type_need_name = HF.is_type_need_name


# MOVED to brain/heron_fragment.py on 2026-09-23, beside is_type_need_name and
# for the same reason: `how_to_type` has to ask it too, or an id need the
# add-in has no rule for is told to type a name it refuses - FRAGMENT-ISSUES
# row 5b-191. Re-exported, so `receivable` below and the suites that ask this
# file still find it here. It still RAISES when the add-in cannot be read -
# the note there says why - because this file decides whether to EMIT a job
# and Revit decides whether to REFUSE it.
ADDIN_FRAGMENT = HF.ADDIN_FRAGMENT
id_need_names = HF.id_need_names


ID_NEED_REASON = (
    "`%s (%s)` cannot be typed in: an id is resolved by the need's NAME - "
    "`levelId` finds a Level, `categoryIds` a category - and `OneIdNamed` in "
    "the add-in has no rule for this one. It refuses rather than searching "
    "every element in the model and binding whatever happened to match. Give "
    "the name a rule there, or change the contract to ask for the THING "
    "rather than its id")


def receivable(declared, need_name=None):
    """(ok, why-not). Can a caller type this type in at all?

    `why-not` is the reason Revit itself would give, not a restatement of the
    type name - see NAMED_REFUSALS.

    `need_name` decides two types and is ignored for the rest: `Element` (see
    is_type_need_name) and anything carrying `ElementId` (see id_need_names).
    """
    wanted = (declared or "").replace(" ", "")
    if wanted == "Element" and not is_type_need_name(need_name):
        return False, ELEMENT_INSTANCE_REASON
    if "ElementId" in wanted and need_name:
        # MEASURED RATHER THAN REASONED, 2026-09-19. `create-view-filter` was
        # emitted as arrangeable and refused the moment it reached Revit -
        # "'parameterId' is an id, and Heron resolves one by NAMING the thing
        # it belongs to ... There is no rule for this name yet". The type was
        # receivable and the NAME was not, and only the type was being asked
        # about. FRAGMENT-ISSUES row 139, and the same shape as row 13.
        # No `if known` guard any more: id_need_names() RAISES rather than
        # returning an empty set, so reaching here means the table was read.
        if need_name not in id_need_names():
            return False, ID_NEED_REASON % (need_name, declared)
    if wanted in RECEIVABLE:
        return True, None
    for _, matches, reason in NAMED_REFUSALS:
        if matches(wanted):
            return False, reason
    return False, ("Heron can be handed a view, a level, a category, a name, a "
                   "number, or true/false - and lists of those. This is not one "
                   "of them yet")


# ---------------------------------------------------------------------------
# 2. Whether the job needs the write path - Golden Rule 19
# ---------------------------------------------------------------------------
#
# GOLDEN RULE 19 - the risk of an operation is looked up BY NAME in the tool
# registry. It is never read from the request, never inferred from what an
# element is called, and never supplied by a caller.
#
# THIS TOOL IS A CALLER, so it does not get to decide either. What it does is
# read two declarations and put them side by side:
#
#   the FRAGMENT says what risk IT carries          `risk:` in fragment.yaml
#   the REGISTRY says what risk `run_fragment_write` carries
#
# `write: true` is emitted when the first is at or above the second. Nothing is
# assumed about which level that is - "MODIFY needs the write path" is true today
# and is read out of the registry rather than typed in here, so the day
# `run_fragment_write` moves, this moves with it instead of quietly disagreeing.
#
# The ORDERING comes from the enum, for the same reason. `Modify` being above
# `Execute` is a fact declared in HeronPermissions.cs, and this file has no
# business holding a second opinion about it.

WRITE_OP = "run_fragment_write"
READ_OP = "run_fragment_read"

_ENUM = re.compile(r"^\s*(\w+)\s*=\s*(\d+)\s*,?\s*$")
_ROW = re.compile(r'\{\s*"([a-z_]+)"\s*,\s*HeronRisk\.(\w+)\s*\}')


def risk_ladder(path=PERMISSIONS):
    """The HeronRisk enum as {NAME: ordinal}, read from the C#.

    Upper-cased on the way out because a fragment writes `MODIFY` and the enum
    writes `Modify`, and one of the two has to give.
    """
    ladder, inside = {}, False
    with io.open(path, encoding="utf-8") as fh:
        for line in fh:
            if "enum HeronRisk" in line:
                inside = True
                continue
            if inside:
                if "}" in line:
                    break
                found = _ENUM.match(line)
                if found:
                    ladder[found.group(1).upper()] = int(found.group(2))
    return ladder


def declared_operations(path=REGISTRY):
    """The tool registry's own table as {operation: RISK}."""
    with io.open(path, encoding="utf-8") as fh:
        return dict((op, risk.upper()) for op, risk in _ROW.findall(fh.read()))


def write_threshold():
    """The risk at which a fragment needs the write path. Raises if it cannot.

    FAILS LOUDLY RATHER THAN GUESSING. If the registry has been rearranged so
    that the write executor is no longer above the read one, every `write:` line
    this tool emits would be wrong - and a job file that sends a write down the
    read path is the defect that cost half a morning on 2026-09-09, arriving
    silently. Refusing to generate is the cheap failure; generating a plausible
    wrong file is not.
    """
    ladder, ops = risk_ladder(), declared_operations()

    for op in (WRITE_OP, READ_OP):
        if op not in ops:
            raise SystemExit(
                "%s is not declared in %s, so this tool cannot tell which "
                "fragments need the write path. Golden Rule 19 says that risk is "
                "read from the registry, and it is not there to read."
                % (op, os.path.relpath(REGISTRY, ROOT)))
        if ops[op] not in ladder:
            raise SystemExit("the registry declares %s at HeronRisk.%s, which is "
                             "not in the enum" % (op, ops[op]))

    writing, reading = ladder[ops[WRITE_OP]], ladder[ops[READ_OP]]
    if not writing > reading:
        raise SystemExit(
            "%s is declared at %s and %s at %s, so the write path is no longer "
            "above the read path. Nothing was generated: every `write:` line "
            "this tool emits would be a guess."
            % (WRITE_OP, ops[WRITE_OP], READ_OP, ops[READ_OP]))

    return ops[WRITE_OP], writing, ladder


# ---------------------------------------------------------------------------
# 3. The setup chain
# ---------------------------------------------------------------------------
#
# One chain, and it is the one the skill teaches and both hand-written job files
# use: select a category in a view, then put the result in the Revit selection.
#
# WHY NOT SEARCH THE LIBRARY FOR A CHAIN. `heron_fragment.feeders()` will happily
# name every fragment that provides `elements`, and there are dozens. Choosing
# among them, working out what THEY need, and ordering the result is a planning
# problem whose answer would be a chain nobody has ever run - which is exactly
# the confident guess this tool exists not to make. So: the known-good chain is
# emitted, and a need it does not cover is MARKED with the fragments that could
# cover it, for a person to choose from.
#
# ONLY THE FIRST STEP RESETS THE CHAIN, and step two consumes what step one left
# (`filter-elements-by-category` leaves `elements`, `set-selection` needs
# them). `batch-prove` and the client both already know that; it is repeated
# here because the order of these two names is not interchangeable.
#
# THE SELECTOR WAS `select-by-category-name` UNTIL 2026-11-01, when that card
# was merged into FILTER_ELEMENTS_BY_CATEGORY and deprecated. Its job files
# under tools/jobs/ name it and its `categoryName`, and are the record of what
# was run then.
SETUP_CHAIN = ["filter-elements-by-category", "set-selection"]

# The caller values that chain wants. Both are left BLANK - see the module
# docstring - and both live in `defaults:` so the arrangement is typed ONCE.
# Retyping it per job is how one copy comes to name a different view than the
# rest, which is `_merge`'s reason for existing in `batch-prove.py`.
#
# `categories`, NOT `category`, ON PURPOSE. The selector takes either, and one
# category is a list of one. A shared name is handed to the fragment under
# test as well, and two DRAFT cards take a `category` of their OWN -
# CONVERT_CAD_TO_DIRECTSHAPE (the category the shapes are made in) and
# ADD_FAMILY_TYPE_PARAMETER - so sharing `category` would set theirs to
# whatever the arrangement selects. No DRAFT card - the only kind this writes
# jobs for - takes a `categories` of its own and this chain's elements as well
# (FIND_CLASHES does, and is PROVEN).
SHARED_INPUTS = ["categories", "inViewOnly"]

# CARDS WHOSE TWO NEEDS ARE THE ONE SET ON PURPOSE (row 5b-1975). A card that
# binds two needs to the chain's one `elements` is refused as "the same set",
# because for a card that means two different sets the answer would mean
# nothing. Which is which is the CARD'S meaning and no field of a contract says
# it, so the cards where a set against itself IS the question are named here,
# each with the evidence that it ran:
#
#   check-minimum-clearance   "every pair closer than they are allowed to be"
#                             - pairs within a set. Version 3's proof bound
#                             `elements` and `targets` from one
#                             filter-elements-by-category with `keep-chain`
#                             (tools/jobs/p1102-round3-2026-11-02.yaml).
#   find-nearest-elements     "pair each of these with the closest" - each
#                             element's nearest OTHER one in the set. Version
#                             2's proof (2026-10-21, MEP Night Test, Revit 2020)
#                             bound `elements` and `targets` from one
#                             set-selection of 105 and answered `nearest` with
#                             105 entries. Version 3 added the second set by
#                             ids, `against`; left out, the one set is the
#                             default (the owner's answer on #917, row 135).
#                             Until 2026-12-04 this comment said the card
#                             "answers with nothing" from one set, which its
#                             own proof does not show (row 5b-2149).
#
# test_generate_jobs.py reads each named card and fails when it no longer binds
# two needs to one name, so an entry cannot outlive its reason.
SAME_SET_ON_PURPOSE = ("check-minimum-clearance", "find-nearest-elements")


def chain_provides(library):
    """{name: type} the setup chain leaves behind, read from the chain itself."""
    supply = {}
    for step in SETUP_CHAIN:
        frag = library.get(step)
        if frag is None:
            raise SystemExit("the setup chain names '%s', which is not in the "
                             "library" % step)
        for entry in frag.provides():
            supply[entry.get("name")] = entry.get("type")
    return supply


# ---------------------------------------------------------------------------
# 4. Which fragments can be attempted, and which cannot
# ---------------------------------------------------------------------------

def candidates(library):
    """DRAFT, and never yet in front of a model.

    Two filters, and the second is the one 3h.4 asked for. `batch-prove` already
    refuses a fragment at PROVEN - reported `ALREADY`, never sent to Revit - so
    the first filter only saves the reading. The second is a judgement about
    where the value is: a fragment with a run record has been arranged once
    already, and whoever arranged it knows more about it than this file does.
    """
    out = []
    for slug in sorted(library):
        frag = library[slug]
        if frag.status != "DRAFT":
            continue
        if os.path.isfile(os.path.join(RUNS, "%s.json" % slug)):
            continue
        out.append(slug)
    return out


def blockers(frag, supply, threshold_ordinal, ladder):
    """Why this fragment cannot be emitted as a job, in a person's words.

    Returns a list of reasons; empty means it can be arranged. Every one of these
    was met on a real run, and every one of them would otherwise be emitted as a
    job that fails - or worse, one that answers.
    """
    found = []
    risk = frag.data.get("risk")

    # (a) OUT OF REACH ENTIRELY. The client refuses these before anything is
    #     sent, so a job for one costs a batch slot and returns nothing. Read
    #     from the client's own list rather than a copy of it.
    if risk is None:
        found.append("it does not say what `risk:` it carries, and a fragment "
                     "whose danger nobody can establish is not run")
    elif risk not in CLIENT.RUNNABLE_RISKS:
        found.append("`risk: %s` is out of reach for a batch - a PUBLISH or "
                     "ADMIN fragment runs only through the owner's own switch "
                     "in Revit (D-106), and a generated job never sends one, "
                     "so nothing would be sent to Revit" % risk)
    elif risk not in ladder:
        found.append("`risk: %s` is not a level HeronRisk declares" % risk)

    # (b) A SHAPE REVIT CANNOT BE HANDED. D-54: values cross as text and become
    #     their declared type inside Revit, and the types with no rule yet are
    #     refused by name. 85 of the 120 unproven fragments stop here.
    # TWO SINGLE-ELEMENT NEEDS CANNOT BE HANDED TWO ELEMENTS (row 5b-1970).
    # `selected` binds the ONE element chosen in Revit, and binds it to every
    # such need - so for `measure-distance` (`first`, `second`) the advice to
    # "select it and pass `selected`" measured an element against itself, 0 mm,
    # an answer and not a refusal.
    singles = [n.get("name") for n in frag.needs()
               if HF.need_source(n) == "request"
               and (n.get("type") or "").replace(" ", "") == "Element"
               and not is_type_need_name(n.get("name"))
               and not HF.need_may_be_absent(n)]
    for need in frag.needs():
        if HF.need_source(need) != "request":
            continue
        if len(singles) > 1 and need.get("name") in singles:
            found.append("`%s (%s)` is one of TWO single-element needs (%s): the "
                         "only word that binds one is `selected`, it means "
                         "exactly one element and binds that one to BOTH - so "
                         "two different elements cannot be handed over yet, and "
                         "following it measures an element against itself "
                         "(row 5b-1970)"
                         % (need.get("name"), need.get("type"),
                            ", ".join(singles)))
            continue
        ok, why = receivable(need.get("type"), need.get("name"))
        if not ok:
            # A NEED THE ADD-IN BINDS ABSENT IS LEFT OUT OF THE JOB, NOT A
            # REASON TO REFUSE IT (row 5b-1975). `draw-mep-schematic`'s `start`
            # is an `Element` marked `optional: true`: left out it binds null
            # and the whole system is drawn, which is how its first proof ran
            # ("start (null)"). The job file says it was left out
            # (see `left_out`) rather than offering a blank nobody can fill.
            if HF.need_may_be_absent(need):
                continue
            found.append("`%s (%s)` cannot be typed in: %s"
                         % (need.get("name"), need.get("type"), why))

    # (c) SOMETHING THE SETUP CHAIN DOES NOT LEAVE BEHIND. The name looked for is
    #     the BOUND one, which is not always the need's own - a fragment may want
    #     `targets` filled by a provide called `elements`. An ELEMENT LIST is
    #     not the chain's to leave: the add-in reads it off the Revit selection,
    #     which the chain's last step sets - `batch-prove.py`'s chain_refusal
    #     rule 2, and the one test both ask (HF.need_fills_from_selection).
    #     Until 2026-12-04 this rule had no such exception, so CHECK_SLEEVE_SIZE,
    #     whose `sleeves` its own proof bound "from the selection (47)", got no
    #     job (row 5b-2154).
    for need in frag.needs():
        if HF.need_source(need) != "fragment":
            continue
        if HF.need_fills_from_selection(need):
            continue
        bound = HF.need_binds(need)
        if supply.get(bound) != need.get("type"):
            found.append("`%s` wants %r as %s from another fragment, and the "
                         "setup chain does not leave one"
                         % (need.get("name"), bound, need.get("type")))

    # (d) TWO NEEDS FILLED FROM ONE VALUE. A card that wants the things to
    #     measure FROM and the things to measure TO, both bound to `elements`,
    #     gets the chain's one selection twice - which RUNS, and answers, and
    #     for a card meaning two sets the answer means nothing. That is worse
    #     than a refusal, and it is the shape 3h.1 is about. The cards where one
    #     set IS the question are SAME_SET_ON_PURPOSE, above.
    #     AN ELEMENT LIST THE SELECTION FILLS IS THE CHAIN'S SET TOO (row
    #     5b-2154). Rule (c) lets such a list through under any name, because
    #     the add-in reads it off the Revit selection - and the chain's last
    #     step sets that selection to the chain's own `elements`. So a card
    #     with two element lists, one bound to `elements` and one under a name
    #     the chain does not leave, gets the one set twice just the same: both
    #     are counted here under `elements`.
    def filled_by(need):
        name = HF.need_binds(need)
        if supply.get(name) is None and HF.need_fills_from_selection(need):
            return "elements"
        return name

    bound = [filled_by(n) for n in frag.needs()
             if HF.need_source(n) == "fragment"]
    for name in sorted(set(b for b in bound if bound.count(b) > 1)):
        if frag.slug in SAME_SET_ON_PURPOSE:
            continue
        found.append("two needs are both filled by %r, and the setup chain "
                     "leaves one. Both would arrive as the same set" % name)

    # (e) NOTHING TO VARY IS NOT NOTHING TO ARRANGE (row 5b-1975). A card
    #     taking only `doc` has no value to change, so its second leg is not a
    #     different value or selection - but it can be a different MODEL: a
    #     second one that has none of what the card reads, or a family against
    #     a project. `list-linked-models` was signed that way (Snowdon Towers
    #     against Project1, "0 links ... Empty because there are none"), and
    #     so were `report-family-template` and `report-family-type-catalog`. So
    #     it is OFFERED as a job with `negative-in:`, and D-30's pair is met.
    #     Only where NO second model can have none of it is D-53 TRACKING the
    #     way, and the job's own comment says so - it is the person's call, not
    #     this file's, and sending every such card to tracking was the defect.

    return found


def request_needs(frag):
    """The caller's half: (name, type) for every `source: request` need.

    THE ONE THING THIS TOOL IS REALLY FOR. Read out of `contract.needs` and
    written down verbatim, because `widthMm` for `width` is a five-second typo
    that costs a Revit session and reads like a broken fragment.
    """
    return [(n.get("name"), n.get("type")) for n in frag.needs()
            if HF.need_source(n) == "request"]


# MOVED to brain/heron_fragment.py so the MCP server can answer the same
# question - see the note there. Re-exported under its own name because
# this module's callers, and tests/test_generate_jobs.py, ask for
# `GJ.how_to_type` and the function did not change.
how_to_type = HF.how_to_type


def left_out(frag):
    """[(name, type)] of the optional needs a job file leaves out (row 5b-1975).

    A `source: request` need that cannot be typed in (`receivable` says no) and
    that the add-in binds absent when it is not given (`need_may_be_absent`):
    the generator offers no blank for it, because a blank nobody can fill is
    a job that cannot run, and the card runs without it."""
    return [(n.get("name"), n.get("type")) for n in frag.needs()
            if HF.need_source(n) == "request" and HF.need_may_be_absent(n)
            and not receivable(n.get("type"), n.get("name"))[0]]


def results_of(frag):
    """The provided names that are not declared bookkeeping.

    Offered as a COMMENT, never as an `expect:` line. Choosing which of them is
    the real result is exactly the knowledge `expect:` exists to carry, and the
    fragment's own contract is what would have to be fixed if the patterns get it
    wrong - a job file cannot say so on the fragment's behalf.
    """
    return [p.get("name") for p in frag.provides()
            if isinstance(p, dict) and p.get("name")
            and HF.provide_role(p) not in HF.NOT_A_RESULT]


# ---------------------------------------------------------------------------
# 5. Writing it out
# ---------------------------------------------------------------------------
#
# Written as text rather than dumped, because the comments ARE the file. A job
# file is read by a person before it costs a Revit session, and `yaml.dump`
# produces something correct that says nothing about why - which is the half
# `tools/jobs/modify-never-run.yaml` gets right and no dumper can.

FILL_IN = "FILL IN"


def quote(value):
    """A scalar YAML will read back as the string it was given."""
    return '"%s"' % str(value).replace("\\", "\\\\").replace('"', '\\"')


def wrap(text, width, indent):
    """`text` as comment lines, none longer than `width`."""
    lines, current = [], indent
    for word in text.split():
        if current != indent and len(current) + 1 + len(word) > width:
            lines.append(current)
            current = indent
        current += ("" if current == indent else " ") + word
    if current != indent:
        lines.append(current)
    return lines


def header(counts, threshold):
    """The top of the file: what was derived, and what is still owed."""
    out = []
    add = out.append
    add("# GENERATED by tools/generate-jobs.py. Read it before running it.")
    add("#")
    for line in wrap(
            "%d fragment(s) are still DRAFT with no run record in "
            "brain/proof-drafts/runs/ - they have never been in front of a "
            "model. %d of them can be arranged as written and are below. %d "
            "cannot, and are listed at the end with the reason, because a "
            "fragment that would refuse the moment it reached Revit costs a "
            "batch slot and teaches nothing."
            % (counts["seen"], counts["jobs"], counts["blocked"]), 78, "# "):
        add(line)
    add("#")
    for line in wrap(
            "THE CATEGORY AND THE VIEW ARE BLANK ON PURPOSE, and so is every "
            "other value. This tool typed the NAMES, which is where six "
            "mistakes came from on 2026-09-09; the values are judgement and are "
            "yours. A wrong category produces a confident meaningless result - "
            "it happened eleven times in one batch. Every blank is marked "
            "%s." % FILL_IN, 78, "# "):
        add(line)
    add("#")
    add("#     python tools/batch-prove.py <this file> --dry-run")
    add("#     python tools/batch-prove.py <this file>")
    add("#")
    for line in wrap(
            "`write: true` is not typed here by hand. It is the fragment's own "
            "`risk:` compared against the risk %s carries in "
            "platform/Heron.Core/HeronOperationRegistry.cs, which is %s - "
            "Golden Rule 19, where risk is looked up by name and never supplied "
            "by a caller."
            % (WRITE_OP, threshold), 78, "# "):
        add(line)
    add("#")
    for line in wrap(
            "The five rules that decide the values are in "
            ".claude/skills/fragment-proving/SKILL.md, and every one of them was "
            "learned by getting it wrong in front of a model.", 78, "# "):
        add(line)
    add("")
    add("# %s. Recorded, never enforced - the run record carries what Revit "
        "actually" % FILL_IN)
    add("# said the model was. This line is so a reader knows what these values "
        "were")
    add("# chosen for.")
    add("model: %s" % quote("%s - the model these values were arranged for" % FILL_IN))
    add("")
    return out


def defaults_block(needs_chain):
    """`defaults:` - the arrangement, typed once.

    `set:` and `negative-set:` merge key by key over these in `batch-prove`, so a
    job overrides only what differs. That is why the selection is here and not
    repeated into every job.
    """
    out = []
    add = out.append
    add("defaults:")
    if needs_chain:
        add("  # Re-run before EACH phase: a rolled-back write clears the Revit")
        add("  # selection, so the arrangement is re-made rather than made once.")
        add("  # Only the first step resets the chain - step two consumes what step")
        add("  # one left. The order of these two is not interchangeable.")
        add("  setup:")
        for step in SETUP_CHAIN:
            add("    - %s" % step)
        add("")
    add("  set:")
    add("    # %s. Which category this model has, and a view holding a SMALL" % FILL_IN)
    add("    # number of them - a heavy write on a big selection is not a stronger")
    add("    # test, it is a slower one, and a timeout says nothing about the")
    add("    # fragment. Rule 1.")
    for name in SHARED_INPUTS:
        add("    %s: %s" % (name, quote(FILL_IN)))
    add("")
    add("  negative-set:")
    add("    # %s. A DIFFERENT selection, not a cleared one - clearing it leaves"
        % FILL_IN)
    add("    # `elements` unbound and the executor refuses, which proves nothing.")
    add("    # It must be a category that IS visible in the view named, and one")
    add("    # the model genuinely has nothing of for this fragment. Rules 3 and 5.")
    for name in SHARED_INPUTS:
        add("    %s: %s" % (name, quote(FILL_IN)))
    add("")
    return out


def job_block(frag, writes, supply):
    """One job, with everything derivable filled in and everything else marked."""
    out = []
    add = out.append
    slug = frag.slug

    add("  - fragment: %s" % slug)

    # The setup chain, per job, because a fragment needing nothing from another
    # fragment gets none - running the chain for it would select elements it
    # never asked for and put a stale selection where a reader expects the
    # arrangement.
    wanted = [n for n in frag.needs() if HF.need_source(n) == "fragment"]
    if not wanted:
        add("    setup: []          # it needs nothing another fragment provides")
    elif frag.slug in SAME_SET_ON_PURPOSE:
        # ONE SELECTION FEEDS BOTH NEEDS, ON PURPOSE (SAME_SET_ON_PURPOSE).
        # Only the selector runs, and `keep-chain` keeps what it left for the
        # second need as well - the arrangement version 3's proof ran.
        add("    setup: [%s]   # one selection, handed to BOTH needs on purpose"
            % SETUP_CHAIN[0])
        add("    keep-chain: true")

    # NOTHING BUT THE MODEL: THE SECOND LEG IS A SECOND MODEL (row 5b-1975).
    if not [n for n in frag.needs() if HF.need_source(n) in ("request", "fragment")]:
        add("    in: %s" % quote(FILL_IN))
        for line in wrap(
                "%s. The model that HAS what this card reads. It takes only the "
                "model itself, so there is no value or selection to vary: D-30's "
                "empty leg is a SECOND model that has none of it, or a family "
                "against a project." % FILL_IN, 76, "    # "):
            add(line)
        add("    negative-in: %s" % quote(FILL_IN))
        for line in wrap(
                "%s. If no second model can have none of it, this card cannot "
                "come back empty and D-53 TRACKING is the way: prove it with "
                "`validate`, one at a time." % FILL_IN, 76, "    # "):
            add(line)

    if writes:
        add("    write: true        # risk: %s. Without `apply` the run is wrapped"
            % frag.data.get("risk"))
        add("                       # in a TransactionGroup and rolled back (D-55)")

    caller = [(name, kind) for name, kind in request_needs(frag)
              if (name, kind) not in left_out(frag)]
    for name, kind in left_out(frag):
        add("    # %s (%s) is optional and cannot be typed here, so it is LEFT OUT:"
            % (name, kind))
        add("    # the add-in binds it absent, and the card runs without it.")
    if caller:
        # THE NAMES, SPELLED FROM THE CONTRACT, in a column so a reader can see
        # at a glance which are still blank. The width is computed rather than
        # guessed, because a name longer than the column would push its own type
        # off the end of the line where nobody reads it.
        own = [(name, kind) for name, kind in caller if name not in SHARED_INPUTS]
        width = max([len(name) for name, _ in own] + [1])

        def value_line(name, kind):
            # The name as well as the type: a plain `Element` means a type or
            # one particular element, and only the name says which.
            hint = how_to_type(kind, name)
            return ("      %-*s %s   # %s%s"
                    % (width + 1, name + ":", quote(FILL_IN), kind,
                       " - " + hint if hint else ""))

        add("    set:")
        for name, kind in caller:
            if name in SHARED_INPUTS:
                # Already in `defaults:`, and a second blank here would win the
                # merge - so somebody filling in the default would find this job
                # still empty. One name, one home.
                add("      # %s (%s) comes from the shared arrangement above"
                    % (name, kind))
                continue
            add(value_line(name, kind))
        add("    negative-set:")
        for line in wrap("%s. The negative may be driven by the VALUE rather "
                         "than the selection - a parameter no element carries, "
                         "a name the model has not got. If it answers anyway it "
                         "is falling back, and that is a finding." % FILL_IN,
                         76, "      # "):
            add(line)
        for name, kind in own:
            add(value_line(name, kind))
    elif wanted:
        add("    # No caller values. Both legs are arranged entirely by the")
        add("    # selection in `defaults:`, so those two are the whole proof.")

    results = results_of(frag)
    if results:
        for line in wrap("expect: names the one result that has to move off "
                         "zero, and it beats every pattern the runner has. Left "
                         "off because choosing it is knowledge of the fragment, "
                         "not of the library. This one declares: %s"
                         % ", ".join(results), 76, "    # "):
            add(line)
    add("")
    return out


def blocked_block(rows):
    """The fragments that were NOT emitted, and exactly why.

    Kept in the same file rather than dropped silently. A generator that quietly
    emits seven jobs out of a hundred and twenty candidates has told a reader
    almost nothing; one that says what happened to the other hundred and thirteen
    has told them where the remaining work actually is.
    """
    out = []
    add = out.append
    add("# " + "=" * 74)
    add("# NOT EMITTED - %d fragment(s) that cannot be arranged as a job today."
        % len(rows))
    add("#")
    for line in wrap("These are not failures and not defects. Most are waiting "
                     "on a way to receive one input - D-54 accepts a view, a "
                     "level, a category, a name, a number and true/false, and "
                     "lists of those. Each other shape needs its own resolution "
                     "rule, which is one decision each rather than one big one. "
                     "docs/FRAGMENT-ISSUES.md section 6 is the running count.",
                     78, "# "):
        add(line)
    add("#")
    for slug, reasons in rows:
        add("#   %s" % slug)
        for reason in reasons:
            for line in wrap(reason, 78, "#       "):
                add(line)
    return out


def only_names(values, library):
    """(names, refusals, notes) for the `--only` words, or (None, [], []) for none.

    Row 5b-1983. `--only no-such-card` and `--only create-grids,copy-elements`
    each printed "0 emitted, 0 marked" and exited 0, so a mistyped name read as
    a card with nothing left to arrange - the silent zero this tool exists to
    stop for input names. A comma is a list: it is split, so the second form
    means what it looks like. A word that is not a card in the library is a
    REFUSAL, named, with the nearest card where there is one. A word that is a
    card but not a candidate - PROVEN, or already run - is a NOTE, because the
    zero is true and the reason is what a person needs.
    """
    if not values:
        return None, [], []
    names, refusals, notes = [], [], []
    for value in values:
        for word in value.split(","):
            word = word.strip()
            if word and word not in names:
                names.append(word)
    if not names:
        refusals.append("`--only` names no card - it is empty")
    candidates_now = set(candidates(library))
    for word in names:
        if word not in library:
            near = difflib.get_close_matches(word, sorted(library), n=1)
            refusals.append("`--only %s` is not a card in the library%s"
                            % (word, " - did you mean `%s`?" % near[0]
                               if near else ""))
        elif word not in candidates_now:
            frag = library[word]
            why = ("heron-status is %s, and only DRAFT is arranged" % frag.status
                   if frag.status != "DRAFT"
                   else "it already has a run record in brain/proof-drafts/runs/")
            notes.append("`%s` is a card but not a candidate: %s" % (word, why))
    return names, refusals, notes


def build(library, threshold_ordinal, threshold_name, ladder, wanted_risk=None,
          limit=None, only=None):
    """The whole file as one string, plus the counts for the report."""
    supply = chain_provides(library)

    jobs, blocked = [], []
    for slug in candidates(library):
        frag = library[slug]
        if only and slug not in only:
            continue
        if wanted_risk and frag.data.get("risk") != wanted_risk:
            continue
        reasons = blockers(frag, supply, threshold_ordinal, ladder)
        (blocked if reasons else jobs).append((slug, reasons))

    if limit is not None:
        jobs = jobs[:limit]

    counts = {"seen": len(jobs) + len(blocked), "jobs": len(jobs),
              "blocked": len(blocked)}

    lines = header(counts, threshold_name)
    lines += defaults_block(any(
        [n for n in library[slug].needs() if HF.need_source(n) == "fragment"]
        for slug, _ in jobs))

    lines.append("jobs:")
    if not jobs:
        # A `jobs:` list that is empty is refused by `batch-prove`, and rightly.
        # Say so here rather than emitting a file whose first act is to be
        # rejected for a reason that has nothing to do with the fragments.
        lines.append("  # NOTHING TO EMIT. Every candidate is listed below with a")
        lines.append("  # reason, and `batch-prove` refuses a file with no jobs -")
        lines.append("  # so this file is a report, not a runnable job list.")
        lines.append("")
    for slug, _ in jobs:
        frag = library[slug]
        writes = ladder.get(frag.data.get("risk"), -1) >= threshold_ordinal
        lines += job_block(frag, writes, supply)

    if blocked:
        lines += blocked_block(blocked)

    return "\n".join(lines) + "\n", counts, jobs, blocked


# ---------------------------------------------------------------------------
# 6. The command line
# ---------------------------------------------------------------------------

def main(argv=None):
    parser = argparse.ArgumentParser(
        description="Generate the derivable half of a batch-prove job file. "
                    "It leaves the category and the view blank on purpose.")
    parser.add_argument("--out", help="write here instead of to the screen")
    parser.add_argument("--risk", help="only fragments at this risk, e.g. MODIFY")
    parser.add_argument("--limit", type=int, help="at most this many jobs")
    parser.add_argument("--only", action="append",
                        help="just this fragment. Repeatable, or a comma-"
                             "separated list. A name that is not a card is "
                             "refused")
    args = parser.parse_args(argv)

    threshold_name, threshold_ordinal, ladder = write_threshold()

    found, unreadable = HF.load_all()
    for problem in unreadable:
        sys.stderr.write("unreadable fragment: %s\n" % problem)
    library = dict((frag.slug, frag) for frag in found.values())

    if args.risk and args.risk.upper() not in ladder:
        sys.stderr.write("`--risk %s` is not a level HeronRisk declares. It is "
                         "one of: %s\n"
                         % (args.risk, ", ".join(sorted(ladder, key=ladder.get))))
        return 1

    only, refusals, notes = only_names(args.only, library)
    if refusals:
        for refusal in refusals:
            sys.stderr.write(refusal + "\n")
        sys.stderr.write("Nothing was generated. A card is named as its folder "
                         "in brain/fragments/ is.\n")
        return 1
    for note in notes:
        sys.stderr.write(note + "\n")

    text, counts, jobs, blocked = build(
        library, threshold_ordinal, threshold_name, ladder,
        wanted_risk=args.risk.upper() if args.risk else None,
        limit=args.limit, only=set(only) if only else None)

    # READ IT BACK BEFORE ANYBODY ELSE DOES. A generator that emits YAML it has
    # not parsed is one quoting mistake away from handing somebody a file that
    # fails for a reason that has nothing to do with the fragments in it.
    try:
        parsed = yaml.safe_load(text)
    except yaml.YAMLError as exc:
        sys.stderr.write("the generated file is not valid YAML, so it was not "
                         "written: %s\n" % str(exc).split("\n")[0])
        return 1
    if jobs and len(parsed.get("jobs") or []) != len(jobs):
        sys.stderr.write("the generated file parses to %d job(s) where %d were "
                         "built, so it was not written.\n"
                         % (len(parsed.get("jobs") or []), len(jobs)))
        return 1

    if args.out:
        with io.open(args.out, "w", encoding="utf-8", newline="\n") as fh:
            fh.write(text)
    else:
        sys.stdout.write(text)

    where = sys.stderr if not args.out else sys.stdout
    where.write("\n")
    where.write("%d DRAFT fragment(s) with no run record.\n" % counts["seen"])
    where.write("%d emitted as jobs, %d marked as unarrangeable.\n"
                % (counts["jobs"], counts["blocked"]))
    if args.out:
        where.write("\nWritten to %s. FILL IN the category and the view, then:\n"
                    % args.out)
        where.write("  python tools/batch-prove.py %s --dry-run\n" % args.out)
    return 0


if __name__ == "__main__":
    sys.exit(main())
