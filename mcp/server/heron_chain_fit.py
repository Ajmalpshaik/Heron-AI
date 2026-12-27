#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  bridge
# See docs/29-metadata-standard.md

"""
Does what an earlier tool leaves fit what this one takes?

A chat hands one tool's result to the next with `expect_from`. The add-in
checks that the tool named there is the one that ran last. It never checked that
anything it left is what the next one reads. Two things went wrong with that,
both on Revit 2024 on 2026-12-27:

  THE SELECTION INSTEAD OF THE SOURCE THAT WAS NAMED. FILTER_ELEMENTS_BY_ID
  leaves `elements`. AUDIT_MEP_OPENINGS reads `openings`. Nothing carried has
  that name, so the add-in filled it from what was selected in Revit, and two
  diffusers were audited for two wall openings.

  A MAP OF TEXT FOR A MAP OF NUMBERS. READ_ELEMENT_PARAMETERS leaves `values`
  as text. SHOW_ANALYSIS_HEATMAP reads `values` as numbers. The name fits, so it
  was bound, and Revit's Heron stopped on a cast nobody could read.

Both are known from the cards alone, so both are refused here, with nothing
sent.

IT REFUSES ONLY WHAT IT IS SURE OF. A chain keeps what every step of it left,
not only the last one, and a step leaves every name its code writes, declared or
not. So the question is asked of every step this chat ran in the chain, a name
that a step's code so much as mentions counts as left, and a card that cannot be
read ends the question. What is left over goes to Revit as it always did.

WHAT IT CANNOT SEE: a name a step's code leaves with another type than its card
says, or with none. The add-in alone holds the values.
"""

import re
import threading

#: Kinds of answer `misfit` gives.
SELECTION = "selection"
WRONG_TYPE = "type"

_SELECTS = re.compile(r"\bSelection\s*\.\s*SetElementIds\b")

_LISTS = ("List<", "IList<", "ICollection<", "IEnumerable<", "IReadOnlyList<",
          "IReadOnlyCollection<")
_MAPS = ("Dictionary<", "IDictionary<", "IReadOnlyDictionary<")

#: What a map or a list holds, in a modeller's words.
_HELD = {"double": "numbers", "int": "whole numbers", "string": "text", "bool": "yes or no",
         "ElementId": "elements", "Element": "elements", "Curve": "lines"}


def _shape(text):
    return str(text or "").replace(" ", "")


def _inside(shape):
    return shape[shape.index("<") + 1:shape.rindex(">")]


def _is_map(shape):
    return shape.startswith(_MAPS) and shape.endswith(">")


def _is_list(shape):
    return shape.startswith(_LISTS) and shape.endswith(">")


def _rules():
    """heron_fragment, which owns where a need is filled from. Asked, never
    copied: `doc` and Revit's other gifts carry no `source` in a card."""
    import heron_fragment
    return heron_fragment


def from_selection(need):
    """Would the add-in fill this need from the Revit selection when no step
    left it?"""
    return _rules().need_fills_from_selection(need)


def from_chain(needs):
    """The needs a step before this one can fill."""
    return [n for n in needs or []
            if n and n.get("name") and _rules().need_source(n) == "fragment"]


def _left_as(name, step):
    """The type `step` leaves `name` as; "" when its code names it and its card
    does not say; None when it leaves nothing of that name."""
    for entry in step.get("provides") or []:
        if isinstance(entry, dict) and entry.get("name") == name:
            return _shape(entry.get("type"))
    for entry in step.get("earlier") or []:
        if entry.get("name") == name or entry.get("binds") == name:
            return _shape(entry.get("type"))
    if re.search(r"\b%s\b" % re.escape(name), step.get("code") or ""):
        return ""
    return None


def _carried(need, steps):
    """(name, type, step) of what fills `need` in the chain, newest first, or
    None. `elements` is also filled by a creator's `created` - RevitFragment's
    third rule - and only when the card named nothing else in `binds`."""
    name = need["name"]
    wanted = need.get("binds") or name
    looked = [wanted]
    if wanted == name == "elements":
        looked.append("created")
    for one in looked:
        for step in reversed(steps):
            left = _left_as(one, step)
            if left is None:
                continue
            # A `created` that is no list of elements is not used: the add-in
            # takes the selection before it, and cannot read it without one.
            if one != wanted and _clash(need.get("type"), left):
                continue
            return one, left, step
    return None


def _clash(wanted, left):
    """Are these two types ones Revit's Heron cannot turn into each other?

    Only maps, and lists of things that are not elements. Element lists, ids and
    single elements are turned into one another by the add-in (Shape), and
    anything else is left for it to judge."""
    wanted, left = _shape(wanted), _shape(left)
    if not wanted or not left or wanted == left:
        return False
    if _is_map(wanted) or _is_map(left):
        return not (_is_map(wanted) and _is_map(left) and _inside(wanted) == _inside(left))
    return False


def misfit(needs, steps):
    """
    (kind, need, name, left as, step) when what the chain carries cannot be what
    this tool reads, or None.

    `needs` is the tool's own contract. `steps` is what this chat ran in the
    chain, oldest first, each {"capability", "provides", "needs", "code"}; the
    last one is the step the caller named.
    """
    wanted = from_chain(needs)
    if not wanted or not steps:
        return None

    fits = False
    for need in wanted:
        carried = _carried(need, steps)
        if carried is None:
            continue
        name, left, step = carried
        if _clash(need.get("type"), left):
            return WRONG_TYPE, need, name, left, step
        fits = True
    if fits:
        return None

    # A STEP THAT SELECTS IN REVIT LEFT IT THERE - SET_SELECTION, then a tool
    # named after it, reads exactly what was meant.
    if any(_SELECTS.search(step.get("code") or "") for step in steps):
        return None

    # NOTHING FITS. Only a tool with exactly one list the selection could fill
    # goes on to use it: with two, the add-in cannot say which is which and
    # refuses by itself.
    chosen = [n for n in wanted if from_selection(n)]
    if len(chosen) != 1:
        return None
    return SELECTION, chosen[0], None, None, steps[-1]


def _held(shape):
    """What a map or a list holds, said plainly."""
    shape = _shape(shape)
    if _is_map(shape):
        what = _inside(shape).split(",")[-1]
        return "%s for each element" % _HELD.get(what, what)
    if _is_list(shape):
        what = _inside(shape)
        return "a list of %s" % _HELD.get(what, what)
    return _HELD.get(shape, shape)


#: The list of elements most tools leave and take, as a need of its own: what
#: SET_SELECTION would be handed.
_ELEMENTS = {"name": "elements", "type": "IList<Element>"}


def _names(entries):
    said = ["`%s`" % e.get("name") for e in entries or [] if e and e.get("name")]
    if not said:
        return "nothing by name"
    if len(said) > 8:
        return ", ".join(said[:8]) + " and %d more" % (len(said) - 8)
    return ", ".join(said)


def refusal(capability, needs, expect_from, steps):
    """The sentence refusing this call, or None and it is sent as before."""
    found = misfit(needs, steps)
    if found is None:
        return None
    kind, need, name, left, step = found
    source = " ".join(str(expect_from or "").split())
    before = step.get("capability") or "the earlier tool"

    if kind == WRONG_TYPE:
        own = "" if name == need["name"] else " for its `%s`" % need["name"]
        typed = [n["name"] for n in needs or []
                 if n and n.get("source") == "request" and n.get("name")]
        said = ("Nothing has been sent to Revit: %s leaves `%s` as %s, and %s takes `%s`%s as "
                "%s. The one cannot stand for the other. Name in expect_from a tool that "
                "leaves it that way."
                % (before, name, _held(left), capability, name, own, _held(need.get("type"))))
        if typed:
            said += (" %s also takes what is typed (%s): if one of those does the job, run again "
                     "the tool that found the elements and name that one in expect_from, so that "
                     "%s is not in between." % (capability, ", ".join(typed), before))
        return said

    said = ("Nothing has been sent to Revit: expect_from names '%s', and nothing it leaves is "
            "what %s takes. %s leaves %s; %s takes `%s`. It would have used what is selected in "
            "Revit instead, which is not what you named."
            % (source, capability, before, _names(step.get("provides")), capability,
               need.get("binds") or need["name"]))
    if _carried(_ELEMENTS, steps) is not None:
        return said + (" To use what %s found: SET_SELECTION through revit_show with "
                       "expect_from=\"%s\", then this call without expect_from."
                       % (before, source))
    return said + (" To use elements it named by id: FILTER_ELEMENTS_BY_ID with those ids, then "
                   "this call with expect_from naming that. To use what is selected in Revit: "
                   "this call without expect_from.")


class Chain(object):
    """
    Which tools this chat ran in the chain Revit's Heron carries, oldest first.

    ONE PER SERVER PROCESS, WHICH IS ONE CHAT, as heron_run_records.TakenBack
    is, and for its reason: the add-in keys what it carries by the same
    conversation (D-141).

    IT ERRS TOWARDS MORE. A call without expect_from starts the chain afresh in
    Revit, but one whose answer was lost, or that failed, may not have; then the
    older steps are kept beside it. A step too many can only make `misfit` say
    less.
    """

    def __init__(self):
        self._steps = []
        self._lock = threading.Lock()

    def ran(self, folder, continued, sure):
        """Note a call that was sent. `continued` is True when it named an
        earlier step; `sure` when Revit's Heron answered that it ran."""
        key = str(folder or "").strip().lower()
        if not key:
            return
        with self._lock:
            if sure and not continued:
                self._steps = []
            self._steps = [s for s in self._steps if s != key] + [key]

    def steps(self, folder):
        """The steps to ask, oldest first, for a call that names `folder`.

        None when the chain this chat knows of was left by another step: the
        add-in refuses that itself, and says what it does carry. A chat that has
        run nothing yet is answered by the step it names alone - see
        `begun_elsewhere`."""
        key = str(folder or "").strip().lower()
        if not key:
            return None
        with self._lock:
            if not self._steps:
                return [key]
            return list(self._steps) if self._steps[-1] == key else None

    def begun(self):
        """Has this process run anything yet?"""
        with self._lock:
            return bool(self._steps)


#: What a chat may type for a list of elements to say "the ones selected".
_THE_SELECTION = ("selected", "selection")


def not_read(names, values, expect_from):
    """`names` - what was typed for an input nobody can type - without the ones
    that only say the selection is meant. With an earlier tool named the two say
    different things, and the word stays in to be refused."""
    if str(expect_from or "").strip():
        return list(names or [])
    said = dict((v.get("name"), str(v.get("value") or "").strip().lower()) for v in values or [] if v)
    return [name for name in names or [] if said.get(name) not in _THE_SELECTION]


def typed_refusal(capability, needs, never_read, undeclared=(), takeable=(), changes=False):
    """
    The sentence refusing a call that types something this tool will not read,
    or None (row 5b-2465).

    DUPLICATE_VIEWS was sent with `elements=FloorPlan: L2`, which it reads only
    from an earlier step or the selection. It ran on what was selected, a duct,
    and said so afterwards. Typed elements name what the work is to be done on,
    so every door refuses. A name the card does not have, or one Heron fills
    itself, is refused where the model is changed (`changes`): a change must not
    run with something that was asked for left out. A read still answers, and
    says what it did not use.
    """
    by_name = dict((n.get("name"), n) for n in needs or [] if n)
    lists = [n for n in never_read or [] if from_selection(by_name.get(n) or {})]
    own = [n for n in never_read or [] if n not in lists] if changes else []
    unknown = list(undeclared or []) if changes else []
    if not (lists or own or unknown):
        return None
    said = ["Nothing has been sent to Revit."]
    if lists:
        one = len(lists) == 1
        said.append(
            "What was typed for '%s' cannot be read: %s takes %s only from an earlier step, or from "
            "what is selected in Revit, and would have used those instead. Find them first through "
            "revit_read - a FIND_ capability by name, or FILTER_ELEMENTS_BY_ID with "
            "elementIds=<ids> - then send this again with expect_from naming that step. To use "
            "what is selected in Revit, leave '%s' out, or type %s=selected with no expect_from."
            % ("', '".join(lists), capability, "it" if one else "them", "', '".join(lists), lists[0]))
    if own:
        said.append("'%s' is not typed: Heron takes %s from an earlier step or fills it itself. "
                    "Leave %s out."
                    % ("', '".join(own), "it" if len(own) == 1 else "them",
                       "it" if len(own) == 1 else "them"))
    if unknown:
        said.append("%s does not take '%s', and a change is not made with something that was asked "
                    "for left out. It takes: %s. Check the spelling, or leave it out."
                    % (capability, "', '".join(unknown),
                       ", ".join(takeable) if takeable else "no typed values at all"))
    return " ".join(said)


def begun_elsewhere(step):
    """The one step known of a chain this server process did not see begin.

    A process started again in the same chat knows nothing of the steps before
    it. What this step takes from a chain an earlier one may have left, and it
    is carried still - so that counts as left too, and is never refused."""
    return dict(step, earlier=from_chain(step.get("needs")))


def without_comments(code):
    """C# with its comments taken out, so a name in prose is not a name left."""
    code = re.sub(r"/\*.*?\*/", " ", code or "", flags=re.DOTALL)
    return "\n".join(re.sub(r"(^|\s)//.*$", "", line) for line in code.splitlines())
