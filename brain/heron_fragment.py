# Heron-Agent:  HERON-FRG-VAL-001
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
What a fragment IS on disk, and the validator that will not let it lie.

    python brain/heron_fragment.py              validate every fragment
    python brain/heron_fragment.py --show <id>  print one

Step 7 of docs/27-build-order.md. Files and one validator - no database, no
search, no embeddings. Those are Steps 8 to 11 and they all index whatever
shape this file settles, so the shape is settled first and on its own.

THREE THINGS THIS FILE ENFORCES, each from a decision already taken
-------------------------------------------------------------------
1. IDENTITY IS NEVER THE FILENAME (docs/09 section 4). `id` is declared inside
   the file. Rename the folder, move it, copy it into another scope - it is the
   same knowledge object, and everything downstream keys on that id rather than
   on a path. A library that identifies knowledge by where it happens to sit
   cannot be reorganised without breaking every reference into it.

2. THE CONTRACT IS DATA, NOT PROSE (D-29). A fragment declares what it NEEDS in
   scope and what it PROVIDES, as a list a machine can read. Composition then
   becomes checkable before Revit is involved: a filter that provides nothing
   an action needs is a defect a tool finds in a second.

3. A PROOF CARRIES A NEGATIVE CASE (D-30). Promotion to PROVEN or PRODUCTION is
   refused unless the proof says what came back EMPTY when it should have. The
   defect that gate exists for is the fragment that SUCCEEDS WHILE DOING
   NOTHING - it passes ten runs, it passes a thousand, and a count of successful
   executions cannot see it. Only a case that should return nothing can.

WHAT A PASS DOES AND DOES NOT MEAN
----------------------------------
A valid fragment is a well-FORMED fragment. It says nothing about whether the
implementation works - `status` says that, and only a recorded proof against a
real model may set it past VALIDATED. This file is the shape; NEEDS-CHECKING.md
is the truth.
"""

import copy
import io
import json
import os
import re
import sys
import time
import hashlib

try:
    import yaml
except ImportError:                                          # pragma: no cover
    import heron_install as INSTALL
    sys.stderr.write(
        "Heron's brain needs PyYAML to read fragment.yaml. In the Heron folder:\n"
        "  %s\n"
        "It installs per-user and needs no administrator rights, which is the\n"
        "install promise D-01 makes. The BRIDGE CLIENT stays dependency-free -\n"
        "that rule is about mcp/client, which has to run on a locked-down\n"
        "machine with nothing on it. This layer is not that layer.\n"
        % INSTALL.install_line("pip install --user pyyaml"))
    raise

# For repo_relative() and nothing else. The rule it answers with lives in
# heron_relpath, which imports nothing but `os` - so a caller that cannot
# afford this module's PyYAML can ask it too, instead of writing a copy.
import heron_relpath as RELPATH

# For TRUST_LADDER and nothing else. heron_supply imports nothing but `os` and
# `sys`, and it already owns docs/00d s38's ladder - one copy, not two.
import heron_supply as SUPPLY

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENTS_DIR = os.path.join(ROOT, "brain", "fragments")


def repo_relative(path, root=None):
    """`path` written against the repository root.

    Falls back to the absolute path when there is no relative form. A fragment
    folder is not always inside the checkout - a scratch folder under a test,
    or a library kept beside the user's data while Heron sits on another drive
    - and on Windows os.path.relpath RAISES across drives rather than merely
    returning something useless. Callers that join the result back onto ROOT
    still open the right file, because os.path.join discards everything before
    an absolute component.

    THE RULE ITSELF IS heron_relpath's, and this asks it. It lived here until
    2026-09-22, and every caller that could not afford this module's PyYAML
    import wrote its own copy instead - FRAGMENT-ISSUES row 5b-152. ROOT is
    read at the call, so a suite that points it elsewhere is still obeyed.

    `root` is for a card read out of ANOTHER checkout - heron_scope.refresh
    reads the main checkout's cards from inside a worktree (row 5b-249) - so
    that its paths, and the proof fingerprint taken over them, come out as
    that checkout would write them. None means this one.
    """
    return RELPATH.relpath(path, root or ROOT)


# D-29. A fragment is a COMPOSABLE PIECE, not a whole answer: a filter says
# which elements, an action says what to do to them, and they are joined. A
# recipe is the named third kind for a job that genuinely cannot be composed -
# named so it cannot quietly become a giant fragment. A RISING RECIPE COUNT
# MEANS COMPOSITION IS FAILING and is worth watching as a signal.
KINDS = ("filter", "action", "recipe")

# docs/09 section 5. In order: a fragment only ever moves along this list.
STATUSES = ("DISCOVERED", "DRAFT", "TESTING", "VALIDATED",
            "PROVEN", "PRODUCTION", "DEPRECATED", "ARCHIVED")

# The statuses that mean "this has been shown to work against a real model".
# Everything at or past PROVEN needs the D-30 proof, and nothing below it does.
NEEDS_PROOF = ("PROVEN", "PRODUCTION")

# Mirrors Directory.Build.props. D-05: an unlisted release is an error, never a
# guess, and the table is never extrapolated forward.
REVIT_VERSIONS = ("2020", "2021", "2022", "2023", "2024", "2025", "2026", "2027")

# The field names come from docs/29 section 2, which specified this file's shape
# before Step 7 built it. Step 7 changed two things there and both are recorded
# in that document rather than diverged from in silence:
#
#   inputs/outputs -> contract.needs/provides   D-29 came after docs/29 and says
#                                               the contract is DATA, with named
#                                               and typed entries a tool can
#                                               check composition against.
#   revit: ">=2020" -> an explicit list          A range CLAIMS EVERY FUTURE
#                                               RELEASE, which is precisely what
#                                               D-05 forbids. A list cannot
#                                               silently assert 2028.
REQUIRED = ("heron-agent", "heron-step", "heron-status", "heron-since",
            "heron-layer",
            "id", "semantic-identity", "kind", "domain", "capability",
            "version", "source", "risk", "purpose", "contract", "revit",
            "runtime", "utterances")

# Names the generated wrapper ALWAYS has in scope, so no fragment has to be
# preceded by another one to get them. Found by writing the first two fragments
# rather than by designing: a filter provides `elements`, the action that
# consumes it also needs `uidoc`, and nothing upstream provides a `uidoc` -
# which made the pair read as non-composable when it composes perfectly.
#
# Fragments still DECLARE these in `needs`, deliberately. The declaration is
# what lets a tool ask the opposite question - "does the wrapper this runs in
# actually have a uidoc?" - which is a real failure for an operation invoked
# with no UI document open. Silence would not survive that question.
AMBIENT = {
    "doc":   "Document",
    "uidoc": "UIDocument",
    "app":   "Application",
    # D-112. Declaring it is what makes the add-in run the fragment with no
    # transaction of its own open, so the fragment can start one of Revit's
    # edit modes - a stair's - and hand this to every transaction it opens.
    "editScopeFailures": "IFailuresPreprocessor",
    # D-125. Declaring it says the fragment must run with NO transaction open
    # and opens none of its own - a view change, which Revit refuses inside
    # one. The add-in binds it true, and lets it through on the read and show
    # paths, where editScopeFailures is refused.
    "noTransactionOpen": "bool",
    # D-192. Declaring it says the fragment works only OUTSIDE the model it is
    # aimed at - a new family, an export of families - so an Admin or Publish
    # job runs it with no transaction group open in that model, measured as a
    # read is and refused if the model moved. The add-in binds it true; a card
    # sent as a change to the model is refused.
    "noGroupOpen": "bool",
    # D-256, Proposed. Declaring it says what the fragment changes is a setting
    # Revit counts no element for - the type a tool starts with. The add-in
    # binds it true, and keeps a change Revit counted nothing in when the run's
    # own `changed` is true and its `refused` is empty, where D-160 rolls one
    # back. A card with it provides `changed` as a bool, read back from Revit.
    "changesUncounted": "bool",
    # Q-86, decided 2026-11-15. Declaring it says the fragment WAITS FOR THE
    # MODELLER - Revit's own pick, which returns when they click or press Esc.
    # The add-in binds it true and, on the read and show paths, holds its
    # timers for the run as it does for a Keep or Discard box: the run clock
    # is paused and the dispatcher waits revit.askTimeoutSeconds more. A run
    # that can change the model is refused. The chat's side waits as long.
    "waitsForModeller": "bool",
    # D-114. Revit overwrites a loaded family only when LoadFamily is handed
    # an IFamilyLoadOptions, which needs a class a fragment cannot declare -
    # so the add-in supplies a factory; its bool is overwriteParameterValues.
    "familyLoadOptions": "Func<bool, IFamilyLoadOptions>",
    # D-228, the owner's answer on issue #910 (rows 5b-1429, 5b-2075). Revit
    # asks "Duplicate Types" when a copy between projects brings a type of a
    # name already here, and CopyPasteOptions answers it only through an
    # IDuplicateTypeNamesHandler - a class a fragment cannot declare. The
    # add-in supplies one that always keeps this project's types; its
    # ToString says whether Revit asked, and which types were kept.
    "duplicateTypes": "IDuplicateTypeNamesHandler",
    # Q-69 and D-171, 2026-11-16. Revit saves nothing while Heron's group is
    # open, so a fragment asks the ADD-IN to save the document it works in
    # once the group has closed - after a Keep, or a preview, never after a
    # Discard: null for its own file, or the full path the modeller typed for
    # a Save As; the bool says a file already there may be replaced.
    "saveWhenKept": "Action<string, bool>",
    # Row 5b-1824, 2026-11-16. The same, for ANOTHER open document: its file,
    # and whether its window is closed once it is saved - by the add-in after
    # the group, by the same rule, where until then the fragment saved it
    # inside the run, before Revit's Keep or Discard box.
    "saveOtherWhenKept": "Action<string, bool>",
    # D-230, 2026-12-03 (issue #1063). A card asks the ADD-IN to close a test
    # model WITHOUT SAVING it - its title or full path. The add-in closes only
    # a model this chat made, never the window in front, and only after the
    # modeller presses "Close without saving" in Revit's own box. Bound only
    # beside noGroupOpen.
    "closeWithoutSaving": "Action<string>",
}

# WHERE A NEEDED NAME CAN COME FROM. Found the same way AMBIENT was - by writing
# real fragments and watching the model fail to describe them.
#
#   fragment   another fragment provides it. The default, and the only one
#              composition has anything to say about
#   ambient    the wrapper always has it - doc, uidoc, app
#   request    THE REQUEST supplies it. `category` for a filter,
#              `parameterName` for a parameter read, `whatWasChecked` for a
#              report. No fragment will ever provide these and none should:
#              they are what the user's sentence carries
#
# Without the third, the orphan check reported two perfectly good fragments as
# "an action nothing can feed", because it was looking for a producer of a value
# that only a human can supply. A contract model that cannot say "this comes
# from the question" makes every parameterised fragment look broken.
SOURCES = ("fragment", "ambient", "request")

# THE OTHER `source`: a card's own top-level trust word, lowest first, from
# docs/00d s38. A different field from the contract's `source` above, which
# shares the name one level down (PROPOSALS F9). Bound to the supply agent's,
# so the loader and the gate can never hold two different ladders.
TRUST_LADDER = SUPPLY.TRUST

# WHAT A PROVIDED NAME IS FOR. A fragment returns two different kinds of thing
# and only it knows which is which:
#
#   result      what it FOUND        systemName, areas, joins, curtainWallsFound
#   accounting  what it was HANDED   noSystem, notSpatial, unmeasurable,
#               and could not use    withoutJoins, scanned, jointsChecked
#
# The difference decides whether a negative case came back empty. `noSystem: 16`
# is not sixteen systems - it is sixteen elements examined and none had one,
# which is the evidence the fragment RAN and the opposite of a reason to doubt
# it (D-52).
#
# Until 2026-09-07 that was guessed from the field NAME, and the guessing needed
# widening four times in one day: no/not/un prefixes, then three single words,
# then scanned/checked, then elementsWithNoMaterial and withoutJoins one at a
# time. It was also becoming unsafe - `missingFamilies` in
# REPORT_ROUTING_PREFERENCES really is a finding, so a blanket `missing*` rule
# would have swallowed a real answer.
#
# So a fragment says it itself. It was OPTIONAL when it landed, with the
# name-guessing left as the fallback, so that 349 fragments did not all have to
# be edited at once.
#
# THEY HAVE ALL BEEN EDITED NOW, AND IT IS REQUIRED. All 1,192 provides were
# declared on 2026-09-09 by reading what each fragment is FOR, and that reading
# disagreed with the patterns 166 times in both directions - so the patterns
# were deleted rather than kept as a fallback that is wrong one time in seven.
# `check_contract` below refuses a provide with no role, because with nothing
# left to guess, an omission would fall to `result`, and a bookkeeping count
# read as a result is what banks a proof for a run that changed nothing.
#
# `findings` is exempt: prose, never a quantity, dropped by NOTE_KEYS (D-51).
#
# A THIRD ROLE, `refusal`, SINCE 2026-12-03 - row 5b-1505, the owner's answer
# on issue #912. `accounting` covers both what a card only COUNTED (`scanned`,
# `jointsChecked`) and what it REFUSED (`blocked`, `skipped`, `failed`), and
# the reply could not tell them apart - so a repeated `blocked` in a batch
# printed as "and 1 value unchanged from the last reply", reading as a change
# that went through. A card that opts in marks its refusals `refusal`, and the
# reply ALWAYS prints them (heron_run_records.names_refusal). For every other
# question a refusal is read exactly as accounting is: never a finding, never
# counted toward "did this come back empty" (D-52) - `NOT_A_RESULT` is that
# pair, and every reader that excluded accounting asks it. A card that has
# not opted in keeps today's reading by name.
#
# ON A TEXT OUTPUT IT IS ALSO THE CARD'S OWN NO TO WHAT WAS ASKED, since
# 2026-12-27 (row 5b-2408), where the card has no `refused`: a kept change whose
# results all read nothing then says REFUSED (heron_server_core._own_no). So mark
# a text `refusal` only when the C# fills it ONLY where nothing was changed.
ROLES = ("result", "accounting", "refusal")
NOT_A_RESULT = ("accounting", "refusal")

# WHAT UNIT A NUMBER RESULT IS IN - `unit:` on a provide, since 2026-12-03 (row
# 5b-1158, the owner's answer on issue #912). Revit's API holds a length in
# FEET, an area in SQUARE FEET and a volume in CUBIC FEET, and a fragment that
# hands one back as it came - `read-room-geometry`'s `area = room.Area` - put
# "area 403.000806001612" in a chat whose modeller works in mm and m2, 10.76
# times off with no unit to say so. A card declares the unit each number is
# in; the reply converts to mm, m2 or m3 and labels it, in ONE place
# (heron_fragment_values._in_units). A unit already metric is labelled and
# never converted. A provide with no `unit:` is printed as it came, as before
# - so a card is opted in only once its code has been READ for the unit,
# never guessed; tools/sweep-result-units.py lists every number result and
# whether its card says.
#     unit           shown as   multiplied by
UNITS = {
    "feet":        ("mm", 304.8),
    "square feet": ("m\u00b2", 0.09290304),
    "cubic feet":  ("m\u00b3", 0.028316846592),
    "radians":     ("\u00b0", 57.29577951308232),
    "mm":          ("mm", None),
    "m2":          ("m\u00b2", None),
    "m3":          ("m\u00b3", None),
    "degrees":     ("\u00b0", None),
}


# A RESULT THAT SAYS WHAT THE MODEL HOLDS - `state: true` on a `role: result`,
# since 2026-12-27. SET_FAMILY_FORMULA answers with the formula the parameter
# has whether it set one or Revit refused it, so "every result reads zero"
# (D-168) was never met and a refusal that changed nothing read KEPT. Such a
# value is still a result everywhere - a proof, the catalogue, the reply. ONE
# place asks this: heron_server_core reading whether the card's own no changed
# anything. It is a claim about the C#: mark only a value that can be filled
# when nothing was written, beside another result that counts what was - never
# the only sign of a change.


def provide_unit(entry):
    """The `unit:` a provide declares, or None - never guessed."""
    unit = str((entry or {}).get("unit") or "").strip().lower()
    return unit if unit in UNITS else None


def provide_role(entry):
    """What a provided name is for.

    Absent means `result` - the stricter read, since a result counts toward
    "did this come back empty" and accounting does not. Validation now requires
    the key, so absent means a contract that never passed `check_contract`, and
    the stricter reading is the right way to treat one.
    """
    declared = (entry or {}).get("role")
    return declared if declared in ROLES else "result"


def need_source(entry):
    """Where this need comes from. Ambient names are recognised by name, so a
    fragment does not have to remember to label doc and uidoc."""
    declared = entry.get("source")
    if declared in SOURCES:
        return declared
    if AMBIENT.get(entry.get("name")) == entry.get("type"):
        return "ambient"
    return "fragment"


def need_absent_text(entry):
    """The text an absent request need is read as, because its CARD says so -
    or None.

    THE ADD-IN'S RULE, MIRRORED: HeronBindingNote.DeclaredAbsent. A need marked
    `optional: true` that also carries `absent: <text>` is bound, when the
    caller leaves it out, as if the caller had typed that text -
    REPORT_FAMILY_FORMS' `which`, where left out means "all" (FRAGMENT-ISSUES
    row 5b-488). `absent:` without `optional: true` is ignored there, so it is
    ignored here.

    AN EMPTY `absent: ""` IS EMPTY TEXT, NOT "NOTHING SAID" (FRAGMENT-ISSUES
    row 5b-1841, the owner's answer A on 2026-11-20): it returns "", so the
    need may be left out and binds as if "" were typed - what the seven cards
    that write it say leaving it out means. Only a need with no `absent:` at
    all returns None, as the add-in's does.
    """
    if need_source(entry) != "request":
        return None
    if str(entry.get("optional")).strip().lower() != "true":
        return None
    absent = entry.get("absent")
    if absent is None:
        return None
    return str(absent).strip()


def need_may_be_absent(entry):
    """Can this `source: request` need be left out?

    THE ADD-IN'S RULE, MIRRORED: HeronBindingNote.AbsentValue binds an absent
    request need when it is a `bool` marked `optional: true` - D-59's
    `includeLinks`, where a switch not mentioned is a switch left off - or a
    `View` marked so, which binds null, the whole model, since 2026-10-22
    (FRAGMENT-ISSUES row 5b-1320: "select the plumbing fixtures" could not be
    asked of the whole model, and this mirror handed the call back for want of
    a view before Revit was asked) - or an `IList<View>` marked so, which binds
    an empty list since 2026-11-01 (PLACE_VIEW_ON_SHEET reads its handed-on
    `elements` when no view is named) - or an `Element` or an `MEPSystemType`
    marked so, which binds null since 2026-11-01 (TRACE_CONNECTIVITY with no
    `start` partitions the whole set; CREATE_MEP_RUNS draws cable tray with no
    system type), or an `IList<XYZ>`, which binds an empty list (CREATE_OPENING's
    family half names neither) - and HeronBindingNote.DeclaredAbsent
    binds one whose card names what leaving it out means (`absent:`,
    need_absent_text). Every other request need is still refused when absent
    (FRAGMENT-ISSUES rows 5b-227 and 5b-252), so it answers False for them.
    One rule on both sides, or the Python half calls runnable what Revit
    refuses - row 96's lesson.
    """
    if need_absent_text(entry) is not None:
        return True
    return (need_source(entry) == "request"
            and str(entry.get("type") or "").strip() in ABSENT_BINDS
            and str(entry.get("optional")).strip().lower() == "true")


# The types HeronBindingNote.AbsentValue binds when absent and marked optional -
# its switch, word for word: a bool to false, a View to null, a view list to an
# empty one, and - since 2026-11-01 - one Element or one duct-or-pipe system
# type to null, and a point list to an empty one (CREATE_OPENING's family
# half, merged in from CREATE_FAMILY_HOST_OPENING, names neither).
# And since 2026-12-03 a curtain wall type or a curtain system type, to null -
# REPORT_CURTAIN_WALL_TYPE version 3 reads one of the two (WN-67).
# And since 2026-12-22 a level, to null - SET_VIEW_UNDERLAY clears the underlay
# when both its levels are left out. No other card marks a level optional.
ABSENT_BINDS = ("bool", "View", "IList<View>", "Element", "MEPSystemType", "IList<XYZ>",
                "WallType", "CurtainSystemType", "Level")


# The element lists HeronBindingNote.EmptyWhenAbsent binds empty - its switch,
# word for word, so the two halves cannot disagree about a spelling - and,
# since 2026-11-01, the curve lists it binds empty the same way.
EMPTY_WHEN_ABSENT = ("IList<Element>", "List<Element>", "ICollection<Element>",
                     "IEnumerable<Element>",
                     "IList<Curve>", "List<Curve>", "ICollection<Curve>",
                     "IEnumerable<Curve>")

# And the one shape it binds NULL - "nobody handed one on" - since 2026-11-01:
# GROUP_AND_COUNT version 2's optional `quantities`, word for word.
NULL_WHEN_ABSENT = ("IDictionary<ElementId,double>",)


def need_may_be_empty(entry):
    """Can this element list run with nothing to fill it, and bind empty?

    THE ADD-IN'S RULE, MIRRORED: HeronBindingNote.EmptyWhenAbsent binds an
    element list nothing filled - no chain, no selection, no creator's output -
    to an EMPTY list only when the card marks it `optional: true`. REPORT_LOCATION
    version 4 is the case: "where is this project" with nothing selected answers
    with the site alone. Since 2026-11-01 a list of CURVES marked so binds
    empty too - SET_VIEW_CROP's `boundary`, handed on for a shaped crop and
    absent for the rectangle. Every other unfilled need is still refused as
    needs_unbound, so this answers False for them, and for a request need, which
    need_may_be_absent decides. One rule on both sides, or the Python half
    calls runnable what Revit refuses - row 96's lesson.
    """
    shape = str(entry.get("type") or "").replace(" ", "")
    return (need_source(entry) == "fragment"
            and (shape in NULL_WHEN_ABSENT
                 or ("ElementId" not in shape and shape in EMPTY_WHEN_ABSENT))
            and str(entry.get("optional")).strip().lower() == "true")


def need_fills_from_selection(entry):
    """Does the add-in fill this need from the Revit selection when no step handed one on?

    THE ADD-IN'S RULE, MIRRORED (RevitFragment.BindNeeds, IsElementList): a
    `source: fragment` need whose type is a list of ELEMENTS - never of
    ElementIds - is read off the Revit selection when nothing earlier left it.
    So such a need is not a setup chain's to fill, whatever name it binds.
    `tools/batch-prove.py` (chain_refusal, row 5b-1976) and
    `tools/generate-jobs.py` (rule (c), row 5b-2154) both ask this one
    question here, so the two tools cannot disagree about a card again.
    """
    shape = str(entry.get("type") or "").replace(" ", "")
    return (need_source(entry) == "fragment"
            and "ElementId" not in shape and "<Element>" in shape)


# OPEN-QUESTIONS Q-111, answered (a) by the owner 2026-12-03: a need may take
# elements a step found inside a LINKED model only when its card says so -
# `linked: read` on the element list, and optionally `linked: placement` on a
# Transform the link's placement fills. The add-in's words, mirrored:
# HeronBindingNote.LinkedWord, LinkedRead, LinkedPlacement.
LINKED_WORD = "linked"
LINKED_READ = "read"
LINKED_PLACEMENT = "placement"


def need_linked(entry):
    """`read`, `placement` or None - what this need says about a linked model."""
    word = entry.get(LINKED_WORD) if isinstance(entry, dict) else None
    return None if word is None else str(word).strip()


def linked_problems(data, where):
    """Why a card's `linked:` words cannot stand, as a list - empty when they can.

    Q-111 (a): ONLY A READING TOOL THAT SAYS IT CAN. A linked model cannot be
    changed from the host, so a card that is not READ may not say it; and the
    add-in looks the elements up in the link's own model only for a list of
    elements, handed on by another step - never an id list, which the tool
    would look up in this model, and never a value the caller types. One
    `read` need a card, so a `placement` need always means one link. The run's
    own path is the add-in's second lock (HeronBindingNote.TakesLinked).
    """
    contract = data.get("contract") if isinstance(data, dict) else None
    needs = contract.get("needs") if isinstance(contract, dict) else None
    if not isinstance(needs, list):
        return []
    found = []
    reads = []
    placements = []
    for i, entry in enumerate(needs):
        word = need_linked(entry)
        if word is None:
            continue
        label = "%s: contract.needs[%d] %r says `linked: %s`" % (
            where, i, entry.get("name") or "?", word)
        shape = str(entry.get("type") or "").replace(" ", "")
        if word == LINKED_READ:
            reads.append(i)
            if ("ElementId" in shape or "<Element>" not in shape
                    or need_source(entry) != "fragment"):
                found.append("%s, which only an element list another step hands on "
                             "may say - the add-in looks those up in the link's own "
                             "model, and nothing else (Q-111)" % label)
        elif word == LINKED_PLACEMENT:
            placements.append(i)
            if shape != "Transform" or need_source(entry) != "fragment":
                found.append("%s, which only a `Transform` need may say - the add-in "
                             "fills it with the link's placement (Q-111)" % label)
        else:
            found.append("%s - the word takes `%s` or `%s` (Q-111)"
                         % (label, LINKED_READ, LINKED_PLACEMENT))
    if (reads or placements) and str(data.get("risk") or "").strip() != "READ":
        found.append("%s: a card that is not READ says `linked:` - only a reading tool "
                     "may take a linked model's elements; nothing can be changed in a "
                     "link from this model (Q-111)" % where)
    if len(reads) > 1:
        found.append("%s: %d needs say `linked: read` - one a card, so its placement "
                     "is one link's (Q-111)" % (where, len(reads)))
    if placements and not reads:
        found.append("%s: a need says `linked: placement` and none says `linked: "
                     "read` - there is no linked list for it to be the placement "
                     "of (Q-111)" % where)
    if len(placements) > 1:
        found.append("%s: %d needs say `linked: placement` - one is enough (Q-111)"
                     % (where, len(placements)))
    return found


def need_binds(entry):
    """The PROVIDED name that fills this need, which is not always its own.

    WHY A NEED MAY BE CALLED SOMETHING ELSE
    ---------------------------------------
    Most needs are filled by a provide of the same name: an action needs
    `elements` and a filter provides `elements`. Two fragments have now wanted
    something that model could not say, and both were real jobs rather than
    designed examples:

      FIND_NEAREST_ELEMENTS  needs TWO sets of elements - the things to measure
                             FROM and the things to measure TO. Both are
                             `elements`, and only one of them can be called
                             that.
      SUM_BY_GROUP           needs a `quantities` number that a measuring
                             fragment publishes under its own name.

    The second was solved inside the fragment - which measure to total is
    genuinely the user's choice, so the producer publishes the chosen one under
    a generic name. That answer does not work here. Nothing about "which set is
    the source" is a measurement or a user preference: it is a BINDING the host
    makes when it runs the same filter twice for two roles, and D-102 named that
    as the case still unsolved.

    So a need may declare `binds: elements`, meaning "fill me from a provide
    called elements". Composition then reads the bound name, and the fragment
    keeps a name that says what the set is FOR - which is the whole reason it
    is not called `elements` in the first place.

    THE TYPE STILL HAS TO MATCH. `binds` renames, it does not convert, and a
    need bound to a provide of a different type is refused exactly as before.
    """
    return entry.get("binds") or entry.get("name")

# ---------------------------------------------------------------------------
# Naming
# ---------------------------------------------------------------------------
#
# docs/10 section 6 asks for two things that pull against each other, and the
# split below is how both are had:
#
#   "Naming must be predictable and searchable"   -> the CAPABILITY and the
#                                                    folder, which are the same
#                                                    words in two casings
#   "identity is an ID, never a name.             -> the ID, which is stable and
#    Rename freely; identity survives"               says nothing about the name
#
# So an id NEVER contains the fragment's name, its kind or its version. Encoding
# `kind` in an id was the first mistake here: a fragment that later stops being
# a filter would carry an id that lies about it forever, and ids are the one
# thing that cannot be corrected without breaking every reference.
#
# The pattern follows the agent registry's house style (HERON-RAG-FMT-004) - a
# stable area, a number, readable at a glance - with its own namespace, because
# a fragment is knowledge and an agent is code.
ID_PATTERN = re.compile(r"^FRG-[A-Z]{2,5}-[0-9]{3}$")

# HOW TO WRITE A VALUE OF EACH TYPE, in the words a person needs.
#
# IT LIVES HERE SO THERE IS ONE COPY. It was written for
# tools/generate-jobs.py, which emits job files a person fills in - and the
# same question is asked by anyone calling a capability over MCP, who until
# now had to read the add-in's own parser to answer it. One job took 18
# source lookups to learn what three inputs were called; every one of those
# answers was already in this function, in a developer CLI nothing on the
# MCP side could reach.
#
# A SECOND COPY WOULD DRIFT, and the drift would be invisible: the tool and
# the server would each be confidently right about a different syntax.

def is_type_need_name(need_name):
    """Does this need-name mean a TYPE to build with, not one element?

    THE SAME RULE AS `IsTypeNeedName` IN RevitFragment.cs, AND IT HAS TO STAY
    THE SAME RULE. Both meanings are declared `Element`, so the name is all
    there is to go on. Two readers ask it: tools/generate-jobs.py, deciding
    whether to EMIT a job the add-in would refuse, and how_to_type, deciding
    what a caller is TOLD to type. Either one disagreeing with the add-in is
    a blank filled in one way and refused in another.

    It lived in tools/generate-jobs.py until 2026-09-23 and moved here so
    how_to_type could ask it too - one copy, for the reason how_to_type is one
    copy. tests/test_how_to_type.py reads the add-in's rule out of the C# and
    holds this one to it.
    """
    return (need_name or "").endswith("Type")


# THE ADD-IN'S TABLE OF ID NAMES, read out of its source as text - the way
# heron_context reads the executor's import list - and never typed here. A
# table typed here would go on refusing the next name the add-in learns.
ADDIN_FRAGMENT = os.path.join(ROOT, "revit", "Heron.Revit.Addin",
                              "RevitFragment.cs")

_ID_NAME = re.compile(r'name == "([A-Za-z]+)"')


def id_need_names(path=ADDIN_FRAGMENT):
    """Every need-name `OneIdNamed` in the add-in has a rule for.

    READ OUT OF THE C#, NEVER TYPED HERE, and asked by the same two readers as
    is_type_need_name: tools/generate-jobs.py, deciding whether to EMIT a job,
    and how_to_type, deciding what a caller is TOLD to type. Revit decides
    whether to REFUSE, and a reader that disagrees with it produces a job that
    is generated every time and always declines, or a blank filled in one way
    and refused in another.

    It lived in tools/generate-jobs.py until 2026-09-23 and moved here so
    how_to_type could ask it too - brain/ may not import tools/, and a second
    copy would drift. That file re-exports it. FRAGMENT-ISSUES row 5b-191.

    AN `ElementId` IS RESOLVED BY THE NEED'S NAME, NOT BY ITS TYPE, and that
    is the whole reason this exists. `OneIdNamed` dispatches on the name -
    `levelId` finds a Level, `sheetId` a sheet's number - and a name it does
    not hold is refused rather than guessed at, because the alternative is
    searching every element in the model and binding whatever matched.

    RAISES when the add-in cannot be read or `OneIdNamed` cannot be found, and
    that is the whole point of the change. The first version returned an empty
    set and called it "cannot tell", and `receivable` then skipped its guard
    and fell through to "the TYPE is receivable" - so a missing or refactored
    add-in silently marked EVERY id need arrangeable, which is exactly the
    outcome this function exists to prevent. Found by review on PR #198.

    "I could not tell" and "it is fine" must not collapse into one answer on a
    path where being wrong sends a job to Revit to be refused. Stopping loudly
    is the only safe third option - and how_to_type, which cannot stop a
    caller's heron_resolve, says NOT KNOWN instead, for the same reason.
    """
    try:
        source = io.open(path, encoding="utf-8", errors="replace").read()
    except (IOError, OSError) as exc:
        raise RuntimeError(
            "Cannot read %s, so which id NAMES the add-in resolves is unknown "
            "and no job can be judged: %s. Nothing was generated." % (path, exc))

    start = source.find("OneIdNamed(Document")
    if start < 0:
        raise RuntimeError(
            "Found no `OneIdNamed(Document` in %s, so the table of id names "
            "this tool must agree with cannot be read. If that method was "
            "renamed, rename it here too - do not delete this check, because "
            "without it every ElementId need is reported as arrangeable and "
            "the jobs are refused on arrival. Nothing was generated." % path)
    # To the end of that method: the next method's signature at class indent.
    end = source.find(chr(10) + "        private static", start + 1)
    if end < 0:
        end = len(source)
    return set(_ID_NAME.findall(source[start:end]))


_TYPED_ID_NAME = re.compile(
    r'if \(need == "([A-Za-z]+)"\)\s*\{\s*string typedProblem;\s*'
    r'var typed = HeronBindingNote\.TypedIds\(')


def typed_id_need_names(path=ADDIN_FRAGMENT):
    """Every id-list need-name the add-in takes ids TYPED as digits for.

    FRAGMENT-ISSUES ROW 5b-441. `FromRequest` matches typed element ids as
    TEXT for `elementIds`, on a read only, and refuses them for every other
    name exactly as before. Read out of the C#, like id_need_names and for its
    reason: a hint offering digits the add-in refuses, or hiding digits it
    takes, is a blank filled one way and judged another.

    RAISES when the add-in cannot be read or the rule cannot be found - the
    same stop as id_need_names, and how_to_type turns it into NOT KNOWN.
    """
    try:
        source = io.open(path, encoding="utf-8", errors="replace").read()
    except (IOError, OSError) as exc:
        raise RuntimeError(
            "Cannot read %s, so which id names take typed ids is unknown: %s"
            % (path, exc))
    found = set(_TYPED_ID_NAME.findall(source))
    if not found:
        raise RuntimeError(
            "Found no typed-id rule (`HeronBindingNote.TypedIds`) in %s, so "
            "whether any id need takes typed ids cannot be said. If the rule "
            "was moved, move this reader with it." % path)
    return found


def how_to_type(declared, need_name=None):
    """What a person needs to know to fill this one in, beyond its type.

    Derived from `FromRequest`'s own branches, and only where the type alone
    would mislead:

      A POINT is three numbers in MILLIMETRES, and that is the one hint that
      cannot be left out: a point typed in metres is a thousand times wrong and
      looks exactly like a point typed correctly. Several points are separated
      by semicolons, because a flat comma list cannot say where one ends.

      A LIST arrives as ONE string split on commas. `Parts()` does the splitting
      inside Revit, so `IList<string>` is not "several lines of YAML" - it is
      "Mark, Comments" on one, and a list typed as a single value binds one item
      and looks like a fragment ignoring the rest.

      A VIEW or a CATEGORY is resolved BY NAME inside Revit, and a name matching
      twice is refused rather than chosen from. These are also the values this
      tool will not guess at all: which view holds a small number of the thing
      is the judgement the whole file is arranged around.

      AN `Element` IS ONE OF TWO THINGS, AND ONLY THE NEED'S NAME SAYS WHICH,
      so pass it as `need_name`. A name ending in `Type` - `wallType` - is a
      TYPE, typed by name. Anything else is ONE PARTICULAR element, which no
      text can name: the add-in refuses a typed name and takes the word
      `selected`, meaning the one element selected in Revit. With no name the
      answer is the particular element, as it is in the add-in - a caller that
      cannot show it means a type is not told to type one.

      AN `ElementId` IS RESOLVED BY THE NEED'S NAME TOO, through the table
      id_need_names reads out of the add-in. A name with a rule is typed as the
      name of the thing. A name without one CANNOT BE TYPED BY NAME, and the
      hint says what binds anyway: a blank or `none` for one id, meaning no
      element, and `selected` or a blank for a list. With no name the answer
      is the no-rule one, as it is in the add-in, which finds no rule for a
      name it was not given.
    """
    wanted = (declared or "").replace(" ", "")
    hints = []

    # THE THREE BUILT VALUES. Each is an object with no name to look up, so the
    # hint has to carry the whole syntax - there is nothing to go and read in
    # Revit's own interface that would tell somebody how to write it.
    if wanted == "OverrideGraphicSettings":
        return ('settings separated by semicolons - "halftone=true; '
                'transparency=50; projection-line-colour=255,0,0", or none for '
                'no override. Also takes detail-level, projection-line-weight, '
                'projection-line-pattern, surface-foreground-pattern, '
                'surface-foreground-colour, surface-foreground-visible, '
                'surface-background-pattern, surface-background-colour, '
                'surface-background-visible, cut-line-colour, cut-line-weight, '
                'cut-line-pattern, cut-foreground-pattern, cut-foreground-colour, '
                'cut-foreground-visible, cut-background-pattern, '
                'cut-background-colour, cut-background-visible, surface-colour '
                'and cut-colour. A pattern is its name as Revit shows it, or '
                'solid; a colour is three numbers 0-255')
    if wanted == "ForgeTypeId":
        return ('what the parameter HOLDS - Length, Number, Integer, Angle, '
                'Area, Volume, Mass, Currency, Text or YesNo')
    if wanted == "ParameterValue":
        # THE KIND FIRST, because "2700" alone could be a length, a count or a
        # price, and a built ParameterValue has that choice already inside it.
        return ('the KIND first, then the value - "length 2700" (MILLIMETRES), '
                '"number 4.5", "integer 3", "text Level 2" or "yesno true"')

    # THE ONES THAT CANNOT BE TYPED AT ALL, answered BEFORE any separator is
    # offered. Until 2026-09-22 `IList<Reference>` fell through to the list
    # rule below and was told "comma separated" - a syntax for a value Revit
    # refuses by name, so the hint sent somebody to type something that could
    # never bind. Arc and IFCVersion said nothing, which reads to a caller
    # exactly like "any text". receivable() in tools/generate-jobs.py holds the
    # refusals, and tests/test_how_to_type.py fails if a refused type is ever
    # handed a way to type it.
    if re.search(r"\bReference>?$", wanted):
        return ('CANNOT BE TYPED - a Reference is a FACE, picked with the mouse '
                'on a particular element. No text names one')
    if wanted == "Arc":
        return ('CANNOT BE TYPED - FromRequest has no rule for an Arc; a curve '
                'list takes straight lines only')
    if wanted == "IFCVersion":
        # REFUSED ON PURPOSE, and the reason is worth carrying to the blank:
        # FromRequest's own comment says its members differ per release.
        return ('CANNOT BE TYPED - refused on purpose: its values differ per '
                'Revit release, and a name that resolves on one release and not '
                'another is worse than refusing on both')

    # A COLOUR IS BUILT, LIKE THE THREE ABOVE, and a LIST of them is split on
    # SEMICOLONS inside Revit - each colour already spends its commas on its
    # three numbers. The generic list rule below says "comma separated", which
    # for colours is the one syntax that is guaranteed to be refused.
    if re.search(r"<Color>$", wanted):
        return ('colours separated by SEMICOLONS, each three numbers 0-255 - '
                '"255,0,0; 0,0,255"')
    if wanted == "Color":
        return 'three numbers 0-255, comma separated - "255,0,0" is red'

    # A TABLE BY NAME - NamedValues, split on SEMICOLONS into name=value. The
    # generic list rule below matched the `<` and said "comma separated", so
    # both request-sourced dictionaries in the library were handed a syntax
    # NamedValues refuses. The examples are NamedValues' own, from the refusal
    # it prints, so the hint and the refusal cannot disagree about the shape.
    if re.search(r"^I?Dictionary<string,double>$", wanted, re.IGNORECASE):
        return ('name=value, SEMICOLONS between - '
                '"Walls=150; Structural Framing=50"')
    if re.search(r"^I?Dictionary<string,string>$", wanted, re.IGNORECASE):
        # A VALUE HOLDING A SEMICOLON GOES IN DOUBLE QUOTES (row 5b-1994):
        # HeronBindingNote.NamedEntries keeps it whole, and \" is a quote.
        return ('name=value, SEMICOLONS between - "view=*-Mech*; sheet=A-*"; '
                'a value holding a ";" goes in double quotes - Note="a; b"')

    if "IList<IList<XYZ>>" in wanted or "List<List<XYZ>>" in wanted             or "IList<List<XYZ>>" in wanted or "List<IList<XYZ>>" in wanted:
        # PAIRS, AND THE PIPE IS THE HALF THAT IS EASY TO MISS. Falling through
        # to the plain point hint below would say "separated by semicolons",
        # which is true WITHIN a pair and silently wrong between them - two
        # lines typed that way become one pair of four points and are refused,
        # or worse, read as a different set of lines.
        return ('MILLIMETRES, two points per line - "0,0,0; 5000,0,0" - and one '
                'line separated from the next by a PIPE: '
                '"0,0,0; 5000,0,0 | 0,0,0; 0,5000,0"')

    if "XYZ" in wanted:
        # THE UNIT FIRST, and on its own, because a point typed in metres looks
        # exactly like a point typed correctly. Nothing downstream can catch it.
        return ('MILLIMETRES, "x,y,z"'
                + ('; several separated by semicolons - "0,0,0; 5000,0,0"'
                   if "<" in wanted else ""))

    # A LINE AND A LIST OF CURVES READ THE SAME TEXT AS A POINT PAIR, so they
    # carry the same two warnings: the unit, and the separator. Neither says
    # "comma separated" - a comma is what divides the three ordinates of ONE
    # point, and offering it as the list separator is how "0,0,0,5000,0,0"
    # becomes a valid-looking line somebody did not mean.
    if wanted == "Line":
        return ('MILLIMETRES, two points with a SEMICOLON between - '
                '"0,0,0; 5000,0,0"')
    if re.search(r"<Curve>$", wanted):
        return ('MILLIMETRES, two points per curve with a SEMICOLON between - '
                '"0,0,0; 5000,0,0" - and one curve separated from the next by a '
                'PIPE. Every one is a straight line; an arc cannot be written')

    # THE SECOND SET, AND THE HINT HAS TO SAY BOTH HALVES. A category name here
    # means EVERY element of that category in the MODEL - there is no view in
    # scope where this is resolved - and `selected` is refused, because the
    # first set already arrives that way. Somebody who does not know the second
    # half types the obvious word and gets a refusal they cannot place.
    if re.search(r"<Element>$", wanted):
        return ('a CATEGORY name - "Ducts", or "Ducts, Duct Fittings" for more '
                'than one - and it means every one in the MODEL, not in a view. '
                'This is the SECOND set, so `selected` is refused: the first '
                'set is what is selected')

    # ONE ELEMENT, AND THE NEED'S NAME DECIDES WHAT IT IS - the add-in's own
    # rule, through is_type_need_name. A type to build with is typed by name;
    # one particular element is refused by name in OneElement, because an
    # instance has no name of its own, and binds only from the selection.
    #
    # UNTIL 2026-09-23 THIS WAS THE GENERIC NAME RULE AT THE BOTTOM, which
    # never saw the need's name and told EVERY plain `Element` need to type a
    # TYPE - on a comment claiming a particular-element need never reached
    # it. heron_resolve reached it for all of them, and the add-in refuses
    # exactly what that hint said to type. FRAGMENT-ISSUES row 5b-190.
    if wanted == "Element":
        if is_type_need_name(need_name):
            return 'an element TYPE by name - "Basic Wall: Generic - 200mm"'
        return ('ONE PARTICULAR element - SELECT IT IN REVIT and type '
                '`selected`. Exactly one: none or several are refused, and so '
                'is a typed name, because an instance has no name of its own')

    # A PANEL IS THE ONE INSTANCE WITH A NAME OF ITS OWN, and the hint has to
    # say WHICH name, because the wrong one is right there in the Properties
    # palette and resolves to nothing.
    if wanted == "FamilyInstance":
        return ('an electrical panel by its PANEL NAME - "LP-1", the one on the '
                'panel schedule, not the family type. Leave it blank to create '
                'the circuit unassigned')

    # AN ID IS THE THING, NOT A NUMBER - OneIdNamed's own heading. A caller
    # holding an id would type the number, which appears in no dialog a
    # modeller opens and is refused. The field's NAME decides the kind:
    # `levelId` searches levels, `sheetId` sheets. The old `\bElement\b` rule
    # never reached this, because "ElementId" has no word break after "Element".
    #
    # AND ONLY A NAME OneIdNamed HAS A RULE FOR CAN BE TYPED AT ALL - the
    # add-in's own table, through id_need_names. Until 2026-09-23 this
    # answered the type alone and told every id need to type a name, so
    # `parameterId`, `elementIds`, `linkedElementIds` and `against` were each
    # told to type what the add-in refuses whatever it says. FRAGMENT-ISSUES
    # row 5b-191. What binds WITHOUT a rule is settled before the table is
    # asked: a blank or `none` is no element, and a list takes `selected`. A
    # blank list is an empty one; `none` in a list is one INVALID id, not no
    # ids, so a list is not offered it.
    if re.search(r"\bElementId>?$", wanted):
        many = "<" in wanted
        try:
            ruled = need_name in id_need_names()
        except RuntimeError:
            # "I could not tell" is not "it is fine" - id_need_names says why -
            # and a hint must not end the caller's heron_resolve either. What
            # binds without a rule binds whatever the table says, so that half
            # is still true and is still said.
            if many:
                return ('NOT KNOWN - the add-in\'s table of id names could not '
                        'be read, so whether a name binds cannot be said. '
                        '`selected` binds whatever the name - everything '
                        'selected in Revit, in the model being read - and a '
                        'blank binds an empty list')
            return ('NOT KNOWN - the add-in\'s table of id names could not be '
                    'read, so whether a name binds cannot be said. A blank or '
                    '`none` binds whatever the name, and it means NO element')
        if ruled and many:
            return ('NAMES, never numbers, comma separated - or the word '
                    '`selected` for everything selected in Revit')
        if ruled:
            return ('the NAME of the thing, never its number - "Level 1" for a '
                    'levelId. The field\'s own name says which kind')
        # TYPED IDS, 5b-441: one name takes digits, matched as TEXT in the
        # model being read and on a read only. Still no NAME - so the hint
        # still opens CANNOT BE TYPED BY NAME, and stops saying "or number".
        try:
            typed = many and need_name in typed_id_need_names()
        except RuntimeError:
            typed = False
        if typed:
            return ('CANNOT BE TYPED BY NAME - the add-in has no rule for what '
                    'these ids name. Type the element IDS instead, as Revit '
                    'shows them: digits only, comma separated - "8453537, '
                    '8453556" - or the long unique id a Heron answer prints '
                    '("921d522a-...-00001944"), the two mixed if need be - '
                    'matched in the model being read, on a '
                    'READ only; an id naming nothing there refuses the call, '
                    'naming it. Or the word `selected` for everything selected '
                    'in Revit, in the model being read, and a blank binds an '
                    'empty list')
        if many:
            return ('CANNOT BE TYPED BY NAME - the add-in has no rule for what '
                    'these ids name, so it refuses any name or number. The '
                    'word `selected` binds everything selected in Revit, in '
                    'the model being read, and a blank binds an empty list')
        return ('CANNOT BE TYPED BY NAME - the add-in has no rule for what this '
                'id names, so it refuses any name, a number or `selected`. Only '
                'a blank or `none` binds, and it means NO element')

    # THREE CLASSES THE NAME RULE BELOW MISSES FOR THE SAME REASON - "View3D",
    # "ViewDuplicateOption" and "SpatialElement" carry no word break after
    # "View" or before "Element", so each got an empty hint.
    if wanted == "View3D":
        return ('a 3D view BY NAME - "{3D}". A plan or a section is refused: '
                'the fragment casts a ray through the view')
    if wanted == "SpatialElement":
        # A ROOM'S NAME IS ITS OWN, unlike an ordinary instance's, which is
        # its type's - FromRequest's comment on this branch.
        return 'a room or space by its NAME - "Office 101"'
    if wanted == "ViewDuplicateOption":
        return 'Duplicate, WithDetailing or AsDependent'

    # PLAIN VALUES, and only the half of them that misleads. A modeller types
    # the unit: "250mm" is refused by int.TryParse and double.TryParse alike,
    # with FromRequest's own words - "Type digits only - 250, not 250mm". And
    # bool.TryParse takes true or false, never yes or no.
    if wanted in ("int", "Int32"):
        return "digits only - 250, not 250mm"
    if wanted in ("double", "Double"):
        return "digits only - 250 or 250.5, not 250mm"
    if wanted in ("bool", "Boolean"):
        return "true or false"

    if "<" in wanted:
        hints.append("comma separated")
    if re.search(r"\b(View|Category|BuiltInCategory|Level)\b", wanted):
        hints.append("resolved BY NAME in Revit; a name matching twice is refused")
    # NO `Element` RULE DOWN HERE ANY MORE. A plain `Element` is answered
    # above, where the need's name is in hand, and nothing that merely
    # contains the word inherits a type hint by accident: a caller-supplied
    # type left blank fails tests/test_how_to_type.py and has to be decided.
    if re.search(r"(Type|Symbol|Phase|FilterElement|HostObjAttributes)$", wanted):
        # A narrowed declaration says which kind, so the search is confined to
        # that kind and the ambiguity a bare `Element` type name carries
        # largely goes away. What is left worth saying is how to write it.
        hints.append('by name, as Revit writes it')
    # A NAME HOLDING A COMMA GOES IN DOUBLE QUOTES (row 5b-1364):
    # HeronBindingNote.ListParts keeps it whole, and \" is a quote. ONE such
    # name alone takes two pairs, because revit_change takes the outer pair
    # off a value written whole in quotes (_values_array). Last, so the
    # separator and the name rule read first; never for a list of numbers.
    if "<" in wanted and not re.search(r"<(int|Int32|double|Double)>$", wanted):
        hints.append('a name holding a comma in double quotes - "Smith, John", '
                     'Level 2; one such name alone in two pairs - ""Smith, John""')
    return ", ".join(hints)


# WHERE SILENCE IS THE ANSWER, written down so it is a decision rather than an
# omission. how_to_type returns "" for these on purpose, and nothing else.
#
# tests/test_how_to_type.py requires every type a caller supplies anywhere in
# the library to have a hint OR to be named here. So a type added next month
# with no hint fails a test instead of printing a blank line - and a blank
# beside a blank reads exactly like "nothing to know", which for `double` was
# wrong 102 times over until 2026-09-22.
NO_HINT_ON_PURPOSE = {
    "string": "any text, and the type already says so",
    "String": "the same, spelled the way .NET spells it",
    "Material": "found by its name, which is what the type already says",
    "RevitLinkInstance": ("found by the element's name. How a link instance's "
                          "name actually reads has not been measured, and a "
                          "guessed hint is worse than none"),
}


def need_notes(path):
    """What each need's own author wrote above or below its name in `contract.needs`, by name.

    A TYPE HINT CANNOT CARRY A SYNTAX, AND THE CARD ALREADY DOES. how_to_type
    says how to write a `double` or a list; it has nothing to say about a
    `string` (NO_HINT_ON_PURPOSE), and for most strings that is right. For some
    it is the whole job: CREATE_FAMILY_FORMS' `forms` is rows whose profile is
    "loops with `|` between - circle CX,CY R, rect X1,Y1 X2,Y2 ... in the
    plane's two model coordinates" (CREATE_FAMILY_EXTRUSION's `profile`, when
    that was a card of its own), and that sentence sits in the comment above
    the need, where yaml.safe_load drops it. On 2026-10-09 a chat building a fire alarm panel
    was told only `profile  string`, called the capability empty to find out,
    was refused, and then read brain/fragments/*/fragment.yaml to learn the
    syntax - the file-reading AGENTS.md forbids for a Revit job, about a minute
    and a half of one family. FRAGMENT-ISSUES 5b-397.

    So the comment lines directly above each `- name:` inside `contract.needs`,
    then those directly below it before the need's next key (5b-1740), are
    returned joined, keyed by that name. A need with no comment there is
    simply absent. Read as TEXT for the same reason
    heron_bridge_client.fragment_needs is: a comment is not data to a YAML
    parser. Anything unreadable gives {} - a note missing is the state before
    this existed, never a wrong note.

    A NOTE STOPS AT A COMMENT LINE THAT STARTS WITH `HISTORY`. What is above it
    is what somebody typing the value must know, and is served; from it to the
    next key is why the value came to be this way - versions, rows, what an
    earlier version did - which is kept in the card for whoever edits it and
    sent to nobody. The longest notes were mostly that, a page of it on every
    lookup that reached the card.
    """
    try:
        with io.open(path, encoding="utf-8") as handle:
            lines = handle.read().splitlines()
    except (OSError, UnicodeDecodeError):
        return {}

    # AND THE COMMENT LINES DIRECTLY BELOW `- name:`, before that need's next
    # key - row 5b-1740. 99 cards write a need's note there, between its name
    # and its `type:` (251 needs, measured 2026-11-16 over the library; none
    # writes one in both places), and none of them was served. Below the name
    # and above its next key can belong to no other need, so it is that need's,
    # after any note above it. The rule below `type:` is unchanged.
    notes, pending = {}, []
    under, dash = None, 0               # the need whose `- name:` was the last line, and its dash's indent
    in_contract = in_needs = history = False
    for raw in lines:
        line = raw.rstrip()
        stripped = line.strip()
        if not stripped:
            continue
        indent = len(line) - len(line.lstrip())
        comment = stripped.startswith("#")
        if not comment:
            history = False             # a key line ends the run it was in
        if indent == 0 and not comment:
            if in_needs:
                break
            in_contract = stripped == "contract:"
            pending = []
            continue
        if not in_contract:
            continue
        if indent == 2 and not comment:
            if in_needs:
                break                   # `provides:`, or anything after needs
            in_needs = stripped == "needs:"
            pending = []
            continue
        if not in_needs:
            continue
        if comment:
            said = stripped.lstrip("#").strip()
            # Below the name only when indented past its dash - a comment at
            # the dash's own indent opens the next need's note, as before.
            if under is not None and indent <= dash:
                under, history = None, False
            history = history or re.match(r"HISTORY\b", said) is not None
            if history:
                continue
            if under is not None:
                if said:
                    notes[under] = (notes[under] + " " + said) if notes.get(under) else said
            else:
                pending.append(said)
            continue
        under = None
        if stripped.startswith("- "):
            key, _sep, value = stripped[2:].partition(":")
            if key.strip() == "name":
                under, dash = value.strip().strip("\"'"), indent
                if any(pending):
                    notes[under] = " ".join(p for p in pending if p)
        # A key line ends the comment run: a comment BELOW `type:` belongs to
        # the next need, never to the one it sits inside.
        pending = []
    return notes


# THE AGENT REGISTRY, read from docs rather than copied here.
#
# Every fragment names the agent that owns it, and until 2026-09-01 nothing
# checked that the agent EXISTS. Six MEP fragments claimed
# `HERON-REVIT-MEP-012`, which is not in the registry and never was - the real
# owner is `HERON-REVIT-SYS-030`, the MEP System Agent, and -012 is the Family
# Agent. Both checkers reported clean the whole time, for a reason worth
# keeping: tools/check-metadata.py DOES audit agent ids against the registry
# and deliberately skips brain/fragments (its own comment says so - a fragment's
# metadata standard is its fragment.yaml, and duplicating it into a header
# would give two places to update and one that would go stale). So fragments
# were outside the only check that looks, and this file - the one that DOES
# read them - was not looking.
#
# The registry is parsed here rather than duplicated, so adding an agent there
# is enough and there is no second list to forget.
REGISTRY_PATH = os.path.join(ROOT, "docs", "28-agent-registry.md")
AGENT_ROW = re.compile(r"^\|\s*`(HERON-[A-Z0-9]+-[A-Z0-9]+-[0-9]+)`")

_registry_cache = None


def registry_agents():
    """Every agent id the registry declares. Empty set when it cannot be read,
    which SUPPRESSES the check rather than failing every fragment: a missing
    docs file is a different problem and should not be reported 78 times."""
    global _registry_cache
    if _registry_cache is None:
        found = set()
        try:
            for line in io.open(REGISTRY_PATH, encoding="utf-8"):
                match = AGENT_ROW.match(line.strip())
                if match:
                    found.add(match.group(1))
        except IOError:
            found = set()
        _registry_cache = found
    return _registry_cache


# Fixed on purpose. An unlisted area is an error rather than a guess - the same
# rule D-05 applies to Revit releases, for the same reason: the moment this is
# open, one fragment says MEP and the next says MECH and neither search finds
# both. Adding an area is a deliberate edit here.
AREAS = {
    "ELE":  "elements in general",
    "SEL":  "selection",
    "VIEW": "views",
    "SHT":  "sheets",
    "PAR":  "parameters",
    "MEP":  "ducts, pipes, systems",
    "GEO":  "geometry and location",
    "QA":   "checks and audits",
    "DOC":  "the document and the session",
}

CAPABILITY_PATTERN = re.compile(r"^[A-Z][A-Z0-9]*(_[A-Z0-9]+)*$")

# A contract name is composed into generated C# (D-28), so it has to survive
# being a variable there. Deliberately stricter than C# itself, which would
# accept `@checked` and Unicode identifiers: a name that needs escaping to be
# legal is a name that will be got wrong by whoever composes it next.
IDENTIFIER_PATTERN = re.compile(r"^[A-Za-z_][A-Za-z0-9_]*$")

# C#'s reserved words. A contract may not use one as a name - see the check in
# _check_contract_side for the fragment that made this necessary.
CSHARP_KEYWORDS = {
    "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char",
    "checked", "class", "const", "continue", "decimal", "default", "delegate",
    "do", "double", "else", "enum", "event", "explicit", "extern", "false",
    "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit",
    "in", "int", "interface", "internal", "is", "lock", "long", "namespace",
    "new", "null", "object", "operator", "out", "override", "params",
    "private", "protected", "public", "readonly", "ref", "return", "sbyte",
    "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct",
    "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong",
    "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile",
    "while",
}


def folder_for(capability):
    """The folder name a capability must live in. Mechanically derivable, so
    the library is predictable to search and impossible to misfile quietly."""
    return capability.lower().replace("_", "-")


def naming_problems(frag):
    """Whether this fragment is named the way the standard says.

    Kept separate from identity on purpose. A fragment in a renamed folder is
    STILL THE SAME FRAGMENT - that is what an id is for - and it is ALSO
    misfiled. Heron reports both and confuses neither.
    """
    problems = []
    where = frag.slug

    if frag.id and not ID_PATTERN.match(frag.id):
        problems.append(
            "%s: id %r must look like FRG-<AREA>-<NNN>, e.g. FRG-ELE-001. An id "
            "never carries the name, the kind or the version - those all change "
            "and an id may not" % (where, frag.id))
    elif frag.id:
        area = frag.id.split("-")[1]
        if area not in AREAS:
            problems.append(
                "%s: id area %r is not one Heron knows. Known: %s. Adding one is "
                "a deliberate edit to AREAS, never a guess"
                % (where, area, ", ".join(sorted(AREAS))))

    # The owning agent has to be one that exists. See registry_agents() for why
    # this lived unchecked in the one gap between two checkers that both look
    # clean.
    agent = (frag.data.get("heron-agent") or "").strip()
    known = registry_agents()
    if agent and known and agent not in known:
        problems.append(
            "%s: heron-agent %r is not in docs/28-agent-registry.md. An agent id "
            "that names nothing makes the fragment look owned when nobody owns "
            "it, and the ownership audit cannot see the gap" % (where, agent))

    cap = frag.data.get("capability")
    if cap and not CAPABILITY_PATTERN.match(cap):
        problems.append(
            "%s: capability %r must be SCREAMING_SNAKE_CASE, verb first - "
            "FILTER_ELEMENTS_BY_CATEGORY, not ElementsFilterByCategory" % (where, cap))
    elif cap and frag.slug != folder_for(cap):
        problems.append(
            "%s: capability %s belongs in a folder called %r, not %r. The folder "
            "IS the capability in lower case - that is what makes the library "
            "predictable to search. (The fragment's identity is unaffected: it is "
            "still %s.)" % (where, cap, folder_for(cap), frag.slug, frag.id))

    return problems


class Fragment(object):
    """One fragment, as it is on disk. `folder` is where it was FOUND, never
    what it IS - see `id`."""

    def __init__(self, data, folder, root=None):
        self.data = data
        self.folder = folder
        # The checkout this card belongs to, when it is not this one - see
        # repo_relative(). Only the proof's paths depend on it.
        self.root = root

    # -- identity -----------------------------------------------------------

    @property
    def id(self):
        return self.data.get("id")

    @property
    def slug(self):
        """The folder's name. Convenience for messages ONLY - never a key, and
        never compared against `id`. Two fragments may sit in identically named
        folders in different scopes and still be different knowledge."""
        return os.path.basename(self.folder)

    @property
    def semantic_identity(self):
        """The canonical phrasing of what this does. Step 9's exact-match short
        circuit keys on this, so it is what turns the 400th 'select all ducts'
        into one lookup instead of a retrieval pipeline."""
        return self.data.get("semantic-identity")

    @property
    def kind(self):
        return self.data.get("kind")

    @property
    def status(self):
        """The lifecycle state. It is `heron-status` and not a second `status`
        key, because docs/29 already owns that name for every file in the
        repository and one fact wants one home."""
        return self.data.get("heron-status")

    @property
    def supported(self):
        return [str(v) for v in self.data.get("revit", []) or []]

    # -- the contract, as data ----------------------------------------------

    def utterances(self):
        """What somebody might actually type to want this. Declared by the
        author, indexed by Step 9, and the input the exact-match short circuit
        really runs on."""
        return list(self.data.get("utterances", []) or [])

    def needs(self):
        return list(self.data.get("contract", {}).get("needs", []))

    def provides(self):
        return list(self.data.get("contract", {}).get("provides", []))

    # -- the proof ----------------------------------------------------------

    @property
    def proof(self):
        return self.data.get("proof")

    def cases_path(self):
        """Where this fragment's declared test cases live."""
        return os.path.join(self.folder, "tests", "cases.yaml")

    def cases(self):
        """
        The declared positive and negative cases, or a reason they cannot be
        read. Returns (cases, problem) - exactly one of them is None.

        THIS FILE WENT UNREAD FOR THE WHOLE LIBRARY. 349 fragments carry one,
        2,332 cases are written into them by hand, and on 2026-09-07 a grep
        found NOTHING in this repository that opened one. Twelve of them did
        not parse, and three of those twelve belonged to fragments already
        promoted to PROVEN - the highest bar here, the one requiring a recorded
        negative case, standing on a file describing that case which no machine
        could read.

        Nobody had been careless. The file simply had no reader, and a file
        with no reader has no errors either.
        """
        path = self.cases_path()
        if not os.path.exists(path):
            return None, "no tests/cases.yaml"
        try:
            data = yaml.safe_load(io.open(path, encoding="utf-8"))
        except yaml.YAMLError as exc:
            first = str(exc).split("\n")[0]
            return None, "tests/cases.yaml is not valid YAML: %s" % first
        except (IOError, OSError) as exc:
            return None, "tests/cases.yaml could not be read: %s" % exc
        if data is None:
            return None, "tests/cases.yaml is empty"
        if not isinstance(data, dict):
            return None, "tests/cases.yaml must be a mapping"
        return data, None

    def proof_files(self):
        """Every file the proof rested on, repo-relative. The implementation is
        what a proof is a claim ABOUT, so the implementation is what staleness
        is measured against."""
        impl = os.path.join(self.folder, "impl")
        found = []
        for base, _dirs, files in os.walk(impl):
            for name in sorted(files):
                full = os.path.join(base, name)
                found.append(repo_relative(full, self.root))
        return sorted(found)

    def fingerprint(self, covers=None):
        """One hash over the content of the implementation - and, for a proof
        that says it `covers` the contract, over the card's `contract:` too.

        THE CONTRACT IS IN THE FINGERPRINT FOR PROOFS SIGNED FROM 2026-12-03
        (row 5b-1153, the owner's answer on issue #914). The card's needs,
        defaults and optional flags are read again on every call, so a changed
        default changes what runs while a proof over impl/ alone still reads
        current. A proof drafted from that day records
        `covers: implementation and contract` and its fingerprint takes in the
        `contract:` block, canonicalised (keys sorted, as JSON) so a comment or
        a re-ordering is not a change. A proof without `covers:` is read as it
        was signed - implementation only - because hashing the contract into
        every old proof at once would read every PROVEN card stale on the day
        it landed. `covers` is that field's value; None means implementation
        only.

        Content, not timestamps - the same rule tests/test_golden.py follows,
        and for the same reason: a file touched but unchanged must not
        invalidate a proof, and a file changed back to what it was must not
        either. Returns None when there is nothing to hash, which is itself a
        finding rather than a pass.

        CONTENT, AND NOT THE MACHINE IT WAS READ ON. This hashed the raw bytes
        and the path exactly as the operating system spelled it, which made the
        number a fact about Windows as much as about the code. Measured
        2026-09-06 in a Linux container: ALL SIXTEEN proven fragments reported
        STALE and `python brain/heron_fragment.py` failed with sixteen problems.
        None of them was stale. Every implementation predated its own proof date
        - git, file by file - and every recorded value reproduced exactly by
        hashing the same bytes with backslash paths and CRLF line endings.

        A proof stamped on the PC could therefore never verify anywhere else,
        and a staleness gate that cries wolf sixteen times out of sixteen stops
        being read - which is the one habit this repository cannot afford. So
        the separator and the line ending are both normalised here. Neither
        changes what the code SAYS, and that is the whole test of whether a
        normalisation belongs in a fingerprint.

        The sixteen values recorded under the old rule need re-recording once:
        `python brain/heron_validate.py restamp --apply`, which refuses any
        fragment whose implementation moved on or after its proof date - same day
        included, because a date cannot be ordered against an hour.
        """
        paths = self.proof_files()
        if not paths:
            return None
        digest = hashlib.sha256()
        for path in paths:
            digest.update(path.replace("\\", "/").encode("utf-8"))
            # ROOT is discarded when path is absolute - see repo_relative().
            #
            # NORMPATH, BECAUSE THE JOIN CAN OUTGROW WINDOWS. A fragment read
            # from outside the repo - which is what the store's own tests do -
            # comes back from repo_relative() as a relative path that climbs out
            # with `..`, and joining that onto ROOT keeps every segment. The
            # string can then pass 260 characters on a deep checkout and the
            # open fails with FileNotFoundError on a file that is plainly there.
            # Measured 2026-09-09: test_fragment_store passed from a worktree
            # called `m2` and failed from one called `mainonly-long-name`, same
            # commit, same bytes. Collapsing the `..` costs nothing and cannot
            # change which file is named.
            content = io.open(os.path.normpath(os.path.join(
                self.root or ROOT, path)), "rb").read()
            digest.update(content.replace(b"\r\n", b"\n"))
        if covers_contract(covers):
            digest.update(b"\0contract\0")
            digest.update(json.dumps(self.data.get("contract"), sort_keys=True,
                                     default=str).encode("utf-8"))
        return digest.hexdigest()[:16]

    def proof_fingerprint(self, record=None):
        """The fingerprint as `record` (the proof, by default, or an entry of
        `proof.releases`) measured it: with the contract when it says it
        `covers` it, the implementation alone when it does not."""
        record = self.proof if record is None else record
        covers = record.get("covers") if isinstance(record, dict) else None
        return self.fingerprint(covers)

    def proof_is_stale(self):
        """True when the code moved under the proof.

        D-30: 'A proof can go stale, and that must be visible.' Unknown counts
        as stale - a proof that never recorded what it was taken against cannot
        be shown to still hold, and treating unknown as fresh is exactly the
        silent-pass this repository keeps catching itself in.

        NO PROOF AT ALL COUNTS THE SAME, FOR A CARD THAT CLAIMS ONE - row
        5b-1154. This returned False whenever `proof:` was missing, five lines
        under the sentence above, so a card edited to `heron-status: PROVEN`
        with no proof read as fresh and passed the run-time gate D-117 had
        (D-249 ended it): nothing was recorded, so nothing could have moved. A PROVEN or
        PRODUCTION card with no proof, an empty one, or one that is not a
        mapping is stale. A DRAFT with none is not - it claims nothing, so
        there is nothing to have gone stale.
        """
        if not isinstance(self.proof, dict) or not self.proof:
            return self.status in NEEDS_PROOF
        recorded = self.proof.get("fingerprint")
        if not recorded:
            return True
        return recorded != self.proof_fingerprint()

    def proof_built_on(self, release):
        """The `built_on` recorded for one Revit release, or None.

        The proof's own when it names that release, else the `proof.releases`
        entry's - each release is proved on its own add-in build (2024 and
        2025 load different assemblies), so a build is only ever compared
        with a build of the same release.
        """
        proof = self.proof if isinstance(self.proof, dict) else {}
        release = str(release or "").strip()
        own = built_on_of(proof.get("built_on"))
        if own and own["revit_release"] == release:
            return own
        rows = proof.get("releases")
        for row in rows if isinstance(rows, list) else []:
            if not isinstance(row, dict) or str(row.get("release") or "") != release:
                continue
            entry = built_on_of(row.get("built_on"))
            if entry and entry["revit_release"] == release:
                return entry
        return None

    def proof_build_state(self, current):
        """(state, changed, recorded) for the Revit in front - see `build_state`.

        A flag, never a gate, and `proof_is_stale` does not ask it. `recorded` is what the proof holds for this
        release, so a caller can say what it was taken on.
        """
        now = built_on_of(current) or {}
        recorded = self.proof_built_on(now.get("revit_release"))
        state, changed = build_state(recorded, now)
        return state, changed, recorded

    def __repr__(self):
        return "<Fragment %s (%s) %s>" % (self.id, self.kind, self.status)


# ---------------------------------------------------------------------------
# Loading
# ---------------------------------------------------------------------------

def load(folder, root=None):
    """Read one fragment folder. Raises ValueError with a readable message.

    `root`: the checkout the folder belongs to, when it is not this one - see
    repo_relative().

    EVERY failure in here leaves as a ValueError, and that is load_all's
    contract rather than a detail: it catches ValueError so that one unreadable
    fragment costs one fragment. A parse error escaping as yaml.YAMLError -
    which is NOT a ValueError - walked straight out of load_all and took the
    whole library with it. Measured on 2026-09-06: one malformed fragment.yaml
    beside one good one returned no fragments at all, raising ParserError.

    The owner named this shape before the code was looked at: "if one tool
    update do not remove all ... tell need to update but remaining old one need
    to work". See D-48.
    """
    path = os.path.join(folder, "fragment.yaml")
    if not os.path.exists(path):
        raise ValueError("%s has no fragment.yaml" % folder)

    # THE PARSE IS KEPT UNTIL THE FILE'S BYTES CHANGE. heron_brain._Open runs
    # heron_embed.index on EVERY lookup, and that calls load_all() before it
    # can tell nothing changed - measured 2026-09-30 at 1.87 s of a 1.95 s
    # heron_lookup, 429 cards, pure-Python YAML; the search itself was 13 ms.
    # Keyed on the CONTENT, not the mtime, for docs/05 s7's reason and because
    # a same-size rewrite inside one mtime tick would otherwise be served the
    # old card: reading and hashing all 429 costs ~8 ms. A miss parses exactly
    # as before; a hit is handed a DEEP COPY, so no caller can change what the
    # next one reads.
    #
    # The mark comes from file_mark(), which reads the bytes again only when
    # the file's stat has moved - row 5b-271: on the owner's PC every open cost
    # ~0.8 ms, and a lookup opened every card twice. The parse is still keyed
    # on the CONTENT; file_mark() says what stat may and may not decide.
    try:
        mark, raw = file_mark(path)
        held = _PARSED.get(path)
        if held is not None and held[0] == mark:
            return Fragment(copy.deepcopy(held[1]), folder, root)
        if raw is None:
            with io.open(path, "rb") as handle:
                raw = handle.read()
            mark = hashlib.blake2b(raw, digest_size=16).digest()
    except (IOError, OSError) as exc:
        raise ValueError("%s: fragment.yaml could not be read - %s" % (folder, exc))

    try:
        data = yaml.safe_load(raw.decode("utf-8"))
    except UnicodeDecodeError as exc:
        raise ValueError("%s: fragment.yaml could not be read - %s" % (folder, exc))
    except yaml.YAMLError as exc:
        raise ValueError("%s: fragment.yaml could not be parsed - %s"
                         % (folder, " ".join(str(exc).split())))
    if not isinstance(data, dict):
        raise ValueError("%s: fragment.yaml is not a mapping" % folder)
    _PARSED[path] = (mark, copy.deepcopy(data))
    return Fragment(data, folder, root)


#: path -> (blake2b of the file's bytes, parsed mapping). See load().
_PARSED = {}

#: path -> (stat key, blake2b of the file's bytes). See file_mark().
_MARKS = {}

#: A file changed this recently is read again whatever its stat says - see
#: file_mark(). Two seconds covers the coarsest clock a Windows disk keeps.
RACY_NS = 2 * 1000 * 1000 * 1000


def _stat_key(stat):
    """What file_mark() compares. The change time only off Windows: there
    `st_ctime` is the CREATION time and Python 3.12 deprecates reading it."""
    key = (stat.st_size, stat.st_mtime_ns, stat.st_ino)
    if os.name != "nt":
        key += (stat.st_ctime_ns,)
    return key


def file_mark(path):
    """(mark, raw): the blake2b of one file's BYTES, and the bytes themselves
    when they had to be read - None when the mark was kept from last time.

    FRAGMENT-ISSUES ROW 5b-271. Every heron_lookup asks whether any card or
    implementation moved, and answering that by READING all of them cost about
    2 s a lookup on the owner's PC - 1,321 opens at ~0.8 ms each - against
    0.09 s in a container. A family takes a dozen lookups or more.

    THE ANSWER IS STILL THE CONTENT. What is returned is always the hash of
    bytes this process read; the stat only decides whether to read them AGAIN.
    So a git checkout that moves every mtime and changes nothing re-reads and
    re-hashes, and every caller still sees "unchanged" - docs/05 s7's reason
    for never keying on time holds.

    WHAT STAT CANNOT SEE, AND WHAT COVERS IT. A same-size rewrite inside one
    mtime tick: a mark is only kept when the file was already RACY_NS old when
    it was read, so a file still being written is read every time - git's
    "racily clean" rule. Off Windows the change time is in the key too, so a
    rewrite with its old mtime put back by hand is seen. What is left is that
    trick on Windows, the gap heron_scope.cards_on_disk already accepts for the
    rows; a fresh server process, or `heron_scope.py --rebuild`, reads
    everything again.
    """
    stat = os.stat(path)
    key = _stat_key(stat)
    held = _MARKS.get(path)
    if held is not None and held[0] == key:
        return held[1], None
    with io.open(path, "rb") as handle:
        raw = handle.read()
    mark = hashlib.blake2b(raw, digest_size=16).digest()
    if _now_ns() - stat.st_mtime_ns > RACY_NS:
        _MARKS[path] = (key, mark)
    else:
        _MARKS.pop(path, None)
    return mark, raw


def _now_ns():
    """Wall-clock nanoseconds, the clock file mtimes are written in."""
    return int(time.time() * 1000 * 1000 * 1000)


def load_all(root=None, checkout=None):
    """Every fragment under `root`, keyed BY ID rather than by path.

    Keying by id here is the whole of point 1 in this file's header: if two
    fragments ever collide on an id the library has a real problem, and it
    surfaces at load rather than as a silently preferred winner much later.

    `root` is the CARDS folder, this checkout's by default. `checkout` is the
    checkout those cards belong to when it is not this one - each card is
    load()ed with it, so a PROVEN card from the main checkout, read from a
    worktree, keeps the proof fingerprint main takes and still validates.
    heron_scope.builds_from() hands over both (rows 136 and 5b-404). The
    parse cache is keyed on each card's own path, so two checkouts' cards
    never share an entry.
    """
    root = root or FRAGMENTS_DIR
    found, problems = {}, []
    if not os.path.isdir(root):
        return found, problems

    # D-248: A LOCAL TOOL IN USE IS READ IN PLACE OF ITS CARD HERE, and a new
    # one is read beside them - heron_local_tools decides, and steps the local
    # copy aside the moment this checkout's card changes.
    import heron_local_tools as LOCAL
    for name in LOCAL.card_names(root):
        folder = LOCAL.card_folder(root, name)
        if not os.path.isdir(folder):
            continue
        try:
            frag = load(folder, root=checkout)
        except ValueError as exc:
            problems.append(str(exc))
            continue
        except Exception as exc:                     # noqa: BLE001 - deliberate
            # D-48: one broken fragment costs one fragment. A bare except is
            # normally a smell; here it is the guarantee. Anything load() failed
            # to turn into a readable ValueError still must not remove the other
            # 328 - so it is named, recorded as a problem, and skipped.
            problems.append("%s: unreadable - %s: %s"
                            % (name, type(exc).__name__,
                               " ".join(str(exc).split())))
            continue
        if not frag.id:
            problems.append("%s: no id, so it has no identity to be known by" % name)
            continue
        if frag.id in found:
            problems.append(
                "%s: id %s is already used by %s. Two fragments cannot share an "
                "identity - everything downstream keys on it"
                % (name, frag.id, found[frag.id].slug))
            continue
        found[frag.id] = frag
    return found, problems


# ---------------------------------------------------------------------------
# Validation
# ---------------------------------------------------------------------------

def _check_contract_side(side, entries, problems, where):
    """A contract side is a list of {name, type}. Prose is refused.

    D-29 says the contract is data, not prose, and this is where that is made
    true rather than merely stated. A free-text 'needs a document and a
    category' reads fine to a person and cannot be checked by anything.
    """
    if not isinstance(entries, list):
        problems.append("%s: contract.%s must be a list of {name, type}, not %s"
                        % (where, side, type(entries).__name__))
        return
    for i, entry in enumerate(entries):
        if not isinstance(entry, dict):
            problems.append("%s: contract.%s[%d] is %s - it must be {name, type}. "
                            "A sentence cannot be composed against"
                            % (where, side, i, type(entry).__name__))
            continue
        for key in ("name", "type"):
            if not entry.get(key):
                problems.append("%s: contract.%s[%d] has no %s"
                                % (where, side, i, key))
        if entry.get("source") and entry["source"] not in SOURCES:
            problems.append(
                "%s: contract.%s[%d] source %r is not one of %s"
                % (where, side, i, entry["source"], ", ".join(SOURCES)))

        # `role` says whether a PROVIDED name is a finding or a count of what
        # the fragment could not use. Checked rather than tolerated, because a
        # typo would silently fall back to `result` and quietly make a negative
        # case look like it returned content.
        if entry.get("role"):
            if side != "provides":
                problems.append(
                    "%s: contract.%s[%d] has `role`, which only means something "
                    "on a PROVIDE - a need is not a finding or a count"
                    % (where, side, i))
            elif entry["role"] not in ROLES:
                problems.append(
                    "%s: contract.%s[%d] role %r is not one of %s"
                    % (where, side, i, entry["role"], ", ".join(ROLES)))

        # REQUIRED, NOT OPTIONAL, SINCE 2026-09-09 - and that is a rule change
        # with a reason. `heron_validate.py` used to guess a missing role from
        # the NAME: `^(no|not|un)[A-Z]`, five hand-listed singles, and anything
        # containing `scanned` or `checked`. Those patterns were removed once
        # all 1,192 provides declared, because reading the fragments found them
        # wrong 166 times in both directions.
        #
        # With the guessing gone, an undeclared name falls to `result` - and a
        # bookkeeping count read as a result is what banks a proof for a run
        # that changed nothing. So the omission is caught HERE, where it is a
        # validation error somebody fixes, instead of there, where it would be
        # a silent default nobody sees.
        #
        # `findings` is the one exemption: it is prose, never a quantity, and
        # `NOTE_KEYS` in heron_validate.py drops it whatever it says (D-51).
        elif side == "provides" and entry.get("name") != "findings":
            problems.append(
                "%s: contract.provides[%d] %r has no `role` - say whether it is "
                "a `result` (a thing the fragment FOUND or DID), `accounting` "
                "(a count of what it was handed and could not use, or of work "
                "done) or `refusal` (what it declined, always printed). Nothing "
                "guesses this from the name any more"
                % (where, i, entry.get("name") or "?"))

        # `unit` (row 5b-1158) says what unit a number RESULT is in. Checked,
        # because a typo would quietly print a length in feet as before.
        if entry.get("unit") is not None:
            if side != "provides":
                problems.append(
                    "%s: contract.%s[%d] has `unit`, which only means something "
                    "on a PROVIDE - a need's units are D-71's" % (where, side, i))
            elif provide_unit(entry) is None:
                problems.append(
                    "%s: contract.provides[%d] unit %r is not one of %s"
                    % (where, i, entry.get("unit"), ", ".join(sorted(UNITS))))

        # `state` marks a result that says what the model HOLDS. Checked, because
        # it lets a refusal be believed past a filled value: on the wrong side, on
        # bookkeeping or misspelt, it would be read as a mark nobody made.
        if "state" in entry:
            if side != "provides" or entry.get("role") != "result":
                problems.append(
                    "%s: contract.%s[%d] has `state`, which only means something "
                    "on a PROVIDE with `role: result`" % (where, side, i))
            elif entry["state"] is not True:
                problems.append(
                    "%s: contract.provides[%d] state %r is not `true` - leave the "
                    "key out of a result that says what was done"
                    % (where, i, entry["state"]))

        # `binds` names the PROVIDED name that fills a need - see need_binds.
        # It is meaningless on the provides side: a provide IS the name.
        if entry.get("binds"):
            if side != "needs":
                problems.append(
                    "%s: contract.%s[%d] has `binds`, which only means something "
                    "on a NEED - a provide is the name other fragments bind to"
                    % (where, side, i))
            elif need_source(entry) != "fragment":
                problems.append(
                    "%s: contract.%s[%d] has `binds` but its source is %r. Only "
                    "a need filled BY ANOTHER FRAGMENT can bind to a provided "
                    "name; an ambient or request input has nothing to bind to"
                    % (where, side, i, need_source(entry)))
            elif not IDENTIFIER_PATTERN.match(str(entry["binds"])):
                problems.append(
                    "%s: contract.%s[%d] binds to %r, which cannot be a C# "
                    "variable" % (where, side, i, entry["binds"]))

        # A CONTRACT NAME BECOMES A C# VARIABLE, so it has to be able to be one.
        #
        # Found on 2026-08-29 by compiling the fragments for the first time:
        # FRG-QA-001 declared a value called `checked`, which is a reserved C#
        # keyword. The fragment's own code read `if (checked == 0)` and could
        # never have compiled - and it had passed every check here, because
        # nothing had ever asked whether a name was a legal identifier.
        #
        # Checked here as well as by the compiler on purpose: this costs
        # nothing and answers instantly, while the compile check needs the
        # .NET SDK and several minutes. The compiler stays the authority; this
        # is the fast half that stops the mistake being made.
        name = entry.get("name")
        if isinstance(name, str) and name:
            if not IDENTIFIER_PATTERN.match(name):
                problems.append(
                    "%s: contract.%s[%d] is named %r, which cannot be a C# "
                    "variable. A contract name is composed into generated code "
                    "(D-28), so it must be a plain identifier"
                    % (where, side, i, name))
            elif name in CSHARP_KEYWORDS:
                problems.append(
                    "%s: contract.%s[%d] is named %r, which is a RESERVED C# "
                    "keyword. The generated code will not compile - rename it "
                    "(e.g. %sCount, or what it actually counts)"
                    % (where, side, i, name, name))

    # A `state` HAS TO STAND BESIDE A RESULT THAT SAYS WHAT WAS DONE. With none,
    # nothing on the card could tell a refusal from a change.
    results = [e for e in entries if isinstance(e, dict) and e.get("role") == "result"]
    if any(e.get("state") for e in results) and all(e.get("state") for e in results):
        problems.append(
            "%s: contract.%s marks every result `state` - one must say what was "
            "DONE, or nothing tells a refusal from a change" % (where, side))


def validate(frag):
    """Every way this fragment is malformed. Empty list means well-formed -
    which is NOT the same as working."""
    problems = []
    where = frag.slug

    for field in REQUIRED:
        if frag.data.get(field) in (None, "", [], {}):
            problems.append("%s: missing %s" % (where, field))

    if frag.kind and frag.kind not in KINDS:
        problems.append("%s: kind %r is not one of %s"
                        % (where, frag.kind, ", ".join(KINDS)))

    if frag.status and frag.status not in STATUSES:
        problems.append("%s: status %r is not a lifecycle state (%s)"
                        % (where, frag.status, ", ".join(STATUSES)))

    # THE TRUST WORD IS CHECKED, not only required (PROPOSALS F9, decided
    # 2026-11-15 on the owner's delegation). Until then `source:` was a word
    # a card wrote about itself that nothing read. It must be a rung of
    # docs/00d s38's ladder; who approved a card is the other half of F9 -
    # an approval record, still owed, because inventing an approver for
    # every card would be the self-declared trust this check refuses.
    trust = frag.data.get("source")
    if trust and trust not in TRUST_LADDER:
        problems.append("%s: source %r is not a trust level (%s)"
                        % (where, trust, " -> ".join(TRUST_LADDER)))

    # THE DECLARED CASES. Read here because `validate` is what
    # `python brain/heron_fragment.py` and tools/check-gaps.py run, so this is
    # the gate the whole library passes through. The proof arrangement is
    # written into tests/cases.yaml by hand and is the only place that says how
    # a given fragment can be shown to fail as well as succeed - which is the
    # half D-30 turns on.
    #
    # A missing `negative` is the specific hole worth naming, not a generic
    # "incomplete file". A positive-only case file describes a demonstration,
    # not a proof, and 36 fragments were run in one pass on 2026-09-07 before
    # anybody noticed the negative leg had never been arranged for any of them.
    cases, problem = frag.cases()
    if problem:
        problems.append("%s: %s" % (where, problem))
    else:
        for section in ("positive", "negative"):
            rows = cases.get(section)
            if not rows:
                problems.append(
                    "%s: tests/cases.yaml declares no %s case. A fragment with "
                    "no %s case cannot be proved - D-30 needs both legs"
                    % (where, section, section))
                continue
            if not isinstance(rows, list):
                problems.append("%s: tests/cases.yaml %s must be a list"
                                % (where, section))
                continue
            for index, row in enumerate(rows, 1):
                if not isinstance(row, dict):
                    problems.append("%s: %s case %d is not a mapping"
                                    % (where, section, index))
                    continue
                for field in ("given", "expect"):
                    if not row.get(field):
                        problems.append(
                            "%s: %s case %d has no '%s'. A case that does not "
                            "say what to arrange, or what should come back, "
                            "cannot be run by anybody but its author"
                            % (where, section, index, field))

    contract = frag.data.get("contract")
    if isinstance(contract, dict):
        _check_contract_side("needs", contract.get("needs", []), problems, where)
        _check_contract_side("provides", contract.get("provides", []), problems, where)
        problems.extend(linked_problems(frag.data, where))
        # A filter or action that provides nothing cannot be composed with
        # anything, which is the one thing D-29 says a fragment is FOR.
        if frag.kind in ("filter", "action") and not contract.get("provides"):
            problems.append(
                "%s: a %s provides nothing, so nothing can be composed onto it. "
                "If it genuinely is a whole job, it is a recipe (D-29)"
                % (where, frag.kind))
    elif contract is not None:
        problems.append("%s: contract must be a mapping with needs and provides" % where)

    unknown = [v for v in frag.supported if v not in REVIT_VERSIONS]
    if unknown:
        problems.append(
            "%s: revit names releases Heron does not know: %s. "
            "Supported: %s. D-05 - the table is never guessed"
            % (where, ", ".join(unknown), ", ".join(REVIT_VERSIONS)))
    if not frag.supported:
        problems.append(
            "%s: revit is empty - every fragment must name the releases it is "
            "for, as a LIST. A range like '>=2020' claims every future release, "
            "which is what D-05 exists to prevent" % where)

    # docs/09 section 2 asked for these and Step 7 did not build them; Step 9
    # found out why they matter. A fragment nobody can PHRASE A REQUEST FOR is
    # unfindable, and being findable is the entire point of Steps 8 to 11.
    # They are also the short circuit's real input: users type "select all
    # ducts", never "all elements of one category in the active document".
    said = frag.data.get("utterances")
    if said is not None:
        if not isinstance(said, list) or not said:
            problems.append(
                "%s: utterances must be a non-empty list of things somebody "
                "might actually say" % where)
        else:
            for i, line in enumerate(said):
                if not isinstance(line, str) or len(line.strip()) < 3:
                    problems.append("%s: utterances[%d] is not a phrase" % (where, i))

    problems.extend(naming_problems(frag))
    problems.extend(proof_problems(frag))
    return problems


# ---------------------------------------------------------------------------
# The D-30 gate
# ---------------------------------------------------------------------------
#
# Q-9 originally proposed a COUNT - "how many successful executions, suggest
# N = 10?" D-30 replaced it, on evidence from a real library: one fragment's
# level chain never tried the right parameter, so a level filter matched ZERO
# elements AND REPORTED SUCCESS. A fragment that succeeds while doing nothing
# passes ten runs. It passes a thousand. A count measures that nothing threw,
# which is not the property anybody cares about.
#
# What caught it was a comparison - 3 against 0, side by side. So the gate is a
# recorded proof containing a case that should come back EMPTY.

# ROW 5b-1153 (the owner's answer on issue #914, 2026-12-03). What a proof's
# fingerprint covers. A proof drafted from that day records this as
# `covers:`, and `Fragment.fingerprint` then takes in the card's `contract:`
# as well as impl/. A proof that records no `covers:` covers the
# implementation only, as every proof signed before then does.
PROOF_COVERS_CONTRACT = "implementation and contract"

# The two paths a proof can have run on (`path:` on a proof drafted from
# 2026-12-03). `read`: no transaction open, as revit_read runs it. `write`:
# inside a transaction group, as revit_change runs it. RECORDED AND SAID,
# NEVER REFUSED - the owner's answer, as D-174 answers a build.
PROOF_PATHS = ("read", "write")


def covers_contract(covers):
    """True when a proof's `covers:` takes in the card's contract."""
    return str(covers or "").strip().lower() == PROOF_COVERS_CONTRACT


PROOF_REQUIRED = ("date", "by", "model", "positive_case", "negative_case",
                  "second_route")

# D-131. ONE ENTRY OF `proof.releases`, a further Revit release this fragment
# was proved on after `proof:` made it PROVEN. The same evidence D-30 asks of
# the proof itself, less the second route - that is a fact about the fragment,
# not about a release - and plus two the proof has no field for: the RELEASE,
# as a field rather than prose inside `model:`, and the fingerprint the run was
# taken against, because an entry goes stale on its own.
RELEASE_REQUIRED = ("release", "date", "by", "model", "positive_case",
                    "negative_case", "fingerprint")

# WHICH HERON AND WHICH REVIT THE PROOF WAS TAKEN ON - `built_on:`, beside the
# fingerprint, on a proof and on an entry of `proof.releases`.
#
# The fingerprint says which fragment C# was proved. It cannot say which add-in
# compiled and ran that C#, or which build of Revit answered it, and either can
# change while the fragment's own files stand still: a new add-in build, or a
# Revit update that moves 2024.1 to 2024.2. So the run record carries both from
# the add-in's own address-book entry, the draft carries them from the record,
# and a person's signature carries them into the card. Nothing else writes
# this, and nothing re-stamps it: a proof is re-taken, never re-labelled.
#
# OPTIONAL, BECAUSE EVERY PROOF SIGNED BEFORE IT HAS NONE. A proof without it
# is NOT RECORDED - never stale, never current. Nothing here can tell which
# build those runs were on, and guessing either way would be the silent pass
# or the false alarm D-30's fingerprint was built to avoid.
#
# NOT PART OF `proof_is_stale`. That question is answered from the fragment's
# files alone, anywhere - a label since D-249. Which add-in and
# which Revit are in front is known only where a Revit is connected, so the
# comparison takes the build in front as an argument (`build_state`) and its
# answer is a flag where it is asked, never a refusal - D-174, the owner's
# answer to Q-92.
BUILT_ON_FIELDS = ("revit_release", "revit_build", "addin_version", "addin_hash")

# What each field is called in a sentence a modeller reads.
BUILT_ON_WORDS = {
    "revit_release": "the Revit release",
    "revit_build": "Revit's build",
    "addin_version": "the Heron add-in's version",
    "addin_hash": "the Heron add-in's file",
}

BUILD_NOT_RECORDED = "not recorded"
BUILD_CURRENT = "current"
BUILD_STALE = "stale"
# The proof recorded a build, and the Revit in front did not say which it is -
# an add-in older than this field. Neither current nor stale: not known. The
# name avoids the capitalised word on purpose: that is a trust level of docs/00d
# s38, a different ladder, and tests/test_supply.py holds that this loader
# never says it.
BUILD_NOT_KNOWN = "unknown"


def built_on_of(value):
    """`built_on` as four stripped strings, or None when it records nothing.

    The one reader of the shape, for a proof, an entry, a run record and the
    add-in's identity alike, so the four cannot come to spell it differently.
    A field nobody recorded is "" - never a guess.
    """
    if not isinstance(value, dict):
        return None
    found = {}
    for field in BUILT_ON_FIELDS:
        raw = value.get(field)
        found[field] = "" if raw is None else str(raw).strip()
    return found if any(found.values()) else None


def built_on_problems(where, value):
    """Whether a `built_on:` that is there says what it must. None there is fine."""
    if value is None:
        return []
    if not isinstance(value, dict):
        return ["%s: built_on must be a mapping of %s"
                % (where, ", ".join(BUILT_ON_FIELDS))]
    problems = []
    strange = sorted(str(k) for k in value if k not in BUILT_ON_FIELDS)
    if strange:
        problems.append("%s: built_on names %s, which is not one of %s"
                        % (where, ", ".join(strange), ", ".join(BUILT_ON_FIELDS)))
    found = built_on_of(value) or {}
    if not found.get("revit_release"):
        problems.append(
            "%s: built_on has no revit_release. A build is compared only "
            "with a build of the same release, so without it the record "
            "cannot be read" % where)
    elif not any(found.get(f) for f in BUILT_ON_FIELDS if f != "revit_release"):
        problems.append("%s: built_on names a release and no build at all"
                        % where)
    return problems


def build_state(recorded, current):
    """(state, changed) - whether a proof's build is the build in front.

    `recorded` is a proof's or an entry's `built_on`; `current` the same four
    fields for the Revit in front. `changed` lists the fields that differ.

        BUILD_NOT_RECORDED  the proof records no build, or only another
                            release's - it says nothing about this one
        BUILD_STALE         the add-in or Revit's build moved since
        BUILD_NOT_KNOWN       the Revit in front did not say which build it is
        BUILD_CURRENT       every field the proof recorded is the same

    Only what the proof RECORDED is compared. A field it has no value for
    cannot have moved, and is not called current either.
    """
    recorded = built_on_of(recorded)
    if recorded is None:
        return BUILD_NOT_RECORDED, []
    current = built_on_of(current)
    if current is None or not current.get("revit_release"):
        return BUILD_NOT_KNOWN, []
    if recorded["revit_release"] != current["revit_release"]:
        return BUILD_NOT_RECORDED, []

    changed, unknown, compared = [], [], 0
    for field in BUILT_ON_FIELDS:
        if field == "revit_release" or not recorded[field]:
            continue
        compared += 1
        if not current[field]:
            unknown.append(field)
        elif current[field] != recorded[field]:
            changed.append(field)
    if changed:
        return BUILD_STALE, changed
    if unknown:
        return BUILD_NOT_KNOWN, []
    if not compared:
        return BUILD_NOT_RECORDED, []
    return BUILD_CURRENT, []


def release_problems(frag, proof):
    """Whether `proof.releases`, if there is one, holds entries that are entries.

    A STALE ENTRY IS NOT A PROBLEM HERE, and that is deliberate. When the code
    moves, `proof:` goes stale and the fragment fails validation until it is
    proved again - that is the fragment's gate. An entry is evidence about one
    more release, and asking for every release to be re-proved before the
    fragment validates again would punish having recorded them. The matrix
    stops counting a stale entry instead (heron_matrix.proven_releases), which
    is where "proven on that release" is read.
    """
    problems = []
    where = frag.slug
    rows = proof.get("releases")
    if rows is None:
        return problems
    if not isinstance(rows, list):
        problems.append("%s: proof.releases must be a list of entries (D-131)" % where)
        return problems

    claimed = set(frag.supported)
    seen = set()
    for index, row in enumerate(rows, 1):
        if not isinstance(row, dict):
            problems.append("%s: proof.releases entry %d is not a mapping" % (where, index))
            continue
        release = str(row.get("release") or "")
        name = release or "entry %d" % index
        for field in RELEASE_REQUIRED:
            if not row.get(field):
                problems.append(
                    "%s: proof.releases %s has no %s. All of %s are required - "
                    "an entry is a proof on one more release, and is held to "
                    "the same evidence (D-131)"
                    % (where, name, field, ", ".join(RELEASE_REQUIRED)))
        if release and release not in claimed:
            problems.append(
                "%s: proof.releases names Revit %s, which this fragment's "
                "`revit:` does not claim" % (where, release))
        if release and release in seen:
            problems.append(
                "%s: proof.releases names Revit %s twice. One release has one "
                "entry" % (where, release))
        seen.add(release)
        if row.get("negative_case") and len(str(row["negative_case"]).strip()) < 10:
            problems.append(
                "%s: proof.releases %s negative_case is too short to be one"
                % (where, name))
        problems.extend(built_on_problems(
            "%s: proof.releases %s" % (where, name), row.get("built_on")))
    return problems


def proof_problems(frag):
    """Whether this fragment's proof, if it has one, is a proof at all."""
    problems = []
    where = frag.slug
    proof = frag.proof

    # A PROOF TAKEN SOMEWHERE ELSE IS NOT A PROOF OF THIS CODE.
    #
    # Ajmal's instruction, 2026-08-29, on re-authoring from his earlier
    # library: *"even in the AJ AI proven fragment don't mark in Heron this is
    # proven, because we will check each and every one again in Heron AI."*
    #
    # This is where that is made true rather than merely agreed. The fingerprint
    # in a proof is a hash of THIS fragment's own implementation bytes, so a
    # proof carried over from another library cannot match one - it reads as
    # stale, which is exactly what it is.
    #
    # `can_promote` already refused a stale proof. `validate` did NOT, and
    # validate is what `python brain/heron_fragment.py` and check-gaps run. So
    # a fragment could sit at PROVEN on somebody else's proof and pass every
    # check in the repository - measured on 2026-08-29 by writing one and
    # watching it come back clean. The gate existed and nothing stood on it.
    if frag.status in NEEDS_PROOF and proof is not None and frag.proof_is_stale():
        problems.append(
            "%s: status is %s but the proof does not match this "
            "implementation - no fingerprint, or one taken against different "
            "bytes. A proof recorded elsewhere, or before the code changed, is "
            "evidence about THAT code. Re-take it here (D-30), or set the "
            "status back to DRAFT" % (where, frag.status))

    if proof is None:
        if frag.status in NEEDS_PROOF:
            problems.append(
                "%s: status is %s but there is no proof. D-30 - a fragment "
                "reaches PROVEN on one recorded proof against a real model, "
                "and 'it worked' is not one" % (where, frag.status))
        return problems

    if not isinstance(proof, dict):
        problems.append("%s: proof must be a mapping" % where)
        return problems

    for field in PROOF_REQUIRED:
        if not proof.get(field):
            problems.append(
                "%s: proof has no %s. All six of %s are required - a proof "
                "nobody signed, on no stated model, is a claim"
                % (where, field, ", ".join(PROOF_REQUIRED)))

    # The one that catches "succeeded and did nothing". `second_route` may be
    # declared absent with a reason, because D-30 says "where one exists" - but
    # it has to be a DECLARED absence, because a missing key and a considered
    # "there isn't one" read identically on disk and mean opposite things.
    if proof.get("negative_case") and len(str(proof["negative_case"]).strip()) < 10:
        problems.append(
            "%s: negative_case is too short to be one. It must say what came "
            "back EMPTY and why that is the right answer" % where)

    problems.extend(built_on_problems("%s: proof" % where, proof.get("built_on")))
    problems.extend(release_problems(frag, proof))
    return problems


def can_promote(frag, target):
    """(allowed, reason). Whether this fragment may move to `target` now."""
    if target not in STATUSES:
        return False, "%r is not a lifecycle state" % target

    if STATUSES.index(target) <= STATUSES.index(frag.status or "DISCOVERED"):
        # Sideways and backwards are not promotions. DEPRECATED and ARCHIVED
        # are reached deliberately, not by this function.
        return False, "%s is not ahead of %s" % (target, frag.status)

    broken = validate(frag)
    if broken:
        return False, "it is not well-formed yet: %s" % broken[0]

    if target in NEEDS_PROOF:
        missing = proof_problems(frag)
        if missing:
            return False, missing[0]
        if frag.proof_is_stale():
            return False, (
                "the proof is STALE - the implementation changed under it. "
                "Re-take it against the current code; D-30 says a proof going "
                "stale must be VISIBLE, which is what this is")

    if frag.proof:
        return True, "proof recorded by %s on %s" % (frag.proof.get("by"),
                                                     frag.proof.get("date"))
    return True, "well-formed, and %s needs no proof" % target


# ---------------------------------------------------------------------------
# Composition - the reason the contract is data
# ---------------------------------------------------------------------------

def composable(producer, consumer):
    """(ok, reason). Can `consumer` run after `producer`?

    Every name the consumer NEEDS must be PROVIDED by the producer, with a
    matching type. This is the check D-29 exists to make possible, and it costs
    nothing: a filter that provides no `elements` and an action that needs one
    is a defect found here rather than in front of a user, mid-job, with a
    transaction open.
    """
    # A consumer that needs nothing FROM A FRAGMENT does not compose after
    # anything - it stands alone. Without this, composable() returns True
    # against every producer, because there is nothing left to fail on, and
    # "anything may precede a thing that needs nothing" is true in the way that
    # is no use to anybody. It made the graph report all seven fragments as
    # feeding the category filter, and made an action look composable before a
    # filter that consumes nothing it makes.
    wanted = [n for n in consumer.needs() if need_source(n) == "fragment"]
    if not wanted:
        return False, ("%s consumes nothing another fragment provides - its "
                       "inputs come from the wrapper or the request, so it "
                       "starts a chain rather than continuing one"
                       % consumer.slug)

    supply = dict((p.get("name"), p.get("type")) for p in producer.provides())
    for need in wanted:
        # The name looked for is the BOUND one, which is not always the need's
        # own - see need_binds. The message still says both, because "needs
        # targets and nothing provides it" sends somebody looking for the wrong
        # word.
        name, want = need.get("name"), need.get("type")
        looked_for = need_binds(need)
        shown = name if looked_for == name else "%s (bound to %r)" % (name, looked_for)
        if looked_for not in supply:
            return False, ("%s needs %r and %s does not provide it"
                           % (consumer.slug, shown, producer.slug))
        if supply[looked_for] != want:
            return False, ("%s needs %r as %s but %s provides %s"
                           % (consumer.slug, shown, want, producer.slug,
                              supply[looked_for]))
    return True, "%s -> %s composes" % (producer.slug, consumer.slug)


def feeders(consumer, fragments):
    """Which fragment could supply each thing `consumer` needs.

    Returns (by_need, unmet). `by_need` maps each fragment-sourced need to the
    ids that provide it at the right type; `unmet` names the ones NOTHING in the
    library provides.

    WHY THIS EXISTS ALONGSIDE composable().
    ---------------------------------------
    `composable(producer, consumer)` asks whether ONE fragment can supply
    EVERYTHING the consumer needs. That is the right question for "if I change
    what this provides, what stops fitting?" and it stays exactly as it was.

    It is the WRONG question for "can this fragment be fed at all", and the
    difference only became visible when a consumer needed two different things.
    `SUM_BY_GROUP` needs a group key and a quantity - the key from a parameter
    read, the quantity from a measurement. Both providers exist. No single one
    supplies both, so every pairwise test failed and the fragment was reported
    as an orphan nothing could feed, which was false.

    D-98 recorded that limitation and said to lift it when a real composition
    needed it rather than on the strength of an invented one. A takeoff - how
    many metres of each size - is that composition, and it is a question a
    modeller asks rather than one designed to justify a change.

    THE STRICTER HALF IS THE POINT. Splitting the check per need makes the
    failure MORE precise, not less: today's message lists everything the
    fragment needs and leaves a reader to work out which part has no producer.
    `unmet` names it.
    """
    wanted = [n for n in consumer.needs() if need_source(n) == "fragment"]
    by_need = {}
    unmet = []

    for need in wanted:
        name, want = need.get("name"), need.get("type")
        looked_for = need_binds(need)
        supplying = []
        for other_id, other in fragments.items():
            if other is consumer:
                continue
            for provided in other.provides():
                if provided.get("name") == looked_for and provided.get("type") == want:
                    supplying.append(other_id)
                    break
        by_need[name] = sorted(supplying)
        if not supplying:
            unmet.append(name if looked_for == name
                         else "%s (bound to %r)" % (name, looked_for))

    return by_need, unmet


# ---------------------------------------------------------------------------
# Command line
# ---------------------------------------------------------------------------

def main(argv):
    # Rows 5b-2041 to 5b-2044: print safely on a cp1252 console.
    import heron_console
    heron_console.safe_streams()

    if argv[:1] == ["--show"]:
        if len(argv) < 2:
            print("--show needs a fragment id")
            return 2
        found, _ = load_all()
        frag = found.get(argv[1])
        if frag is None:
            print("No fragment with id %s. Known: %s"
                  % (argv[1], ", ".join(sorted(found)) or "none"))
            return 1
        print(yaml.safe_dump(frag.data, default_flow_style=False, sort_keys=False))
        print("found in:   %s" % repo_relative(frag.folder))
        print("fingerprint %s" % (frag.fingerprint() or "nothing to hash"))
        if frag.proof:
            print("proof       %s" % ("STALE" if frag.proof_is_stale() else "stands"))
        return 0

    found, problems = load_all()
    print("Fragments in %s" % RELPATH.relpath(FRAGMENTS_DIR, ROOT))
    print()

    if not found and not problems:
        print("None yet. Step 7 of docs/27-build-order.md is the shape they take.")
        return 0

    by_status = {}
    for frag in sorted(found.values(), key=lambda f: f.id):
        broken = validate(frag)
        problems.extend(broken)
        mark = "FAIL" if broken else ("STALE" if frag.proof_is_stale() else "ok")
        print("  %-5s %-28s %-8s %s" % (mark, frag.slug, frag.kind, frag.id))
        by_status[frag.status] = by_status.get(frag.status, 0) + 1

    print()
    for status in STATUSES:
        if by_status.get(status):
            print("  %-12s %d" % (status, by_status[status]))

    if problems:
        print()
        for line in problems:
            print("  %s" % line)
        print()
        print("%d problem(s). A fragment that is not well-formed cannot be" % len(problems))
        print("indexed, composed or promoted - Steps 8 to 12 all read this shape.")
        return 1

    print()
    print("All %d well-formed. That is the SHAPE agreeing - it is not evidence" % len(found))
    print("that any implementation works. Only a recorded proof against a real")
    print("model moves a fragment past VALIDATED, and D3 in NEEDS-CHECKING.md is")
    print("still the line that catches a unit error.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
