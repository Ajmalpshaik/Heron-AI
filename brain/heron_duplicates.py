# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-IMP-DUP-007
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
Duplicate detection - and "nothing comparable" is not "nothing like it".

    python brain/heron_duplicates.py              what the agent answers, on sample items
    python brain/heron_duplicates.py --library    every live card against every other
    python brain/heron_duplicates.py --library 40    and the 40 closest pairs, not 20

WHAT IT IS FOR (docs/28, HERON-IMP-DUP-007)
--------------------------------------------
"Compares against existing knowledge BEFORE ANYTHING IS CREATED." T1,
risk READ.

THE COMPARISONS ARE ALREADY OWNED, SO THEY ARE BORROWED
---------------------------------------------------------
HERON-FRG-MRG-004 decides whether two fragments are near-identical, and
it does it on the contract signature - names and types in and out.
That function is imported, not rewritten, so the two agents cannot
disagree about what "the same shape" means.

What this agent adds is the import's own question: not "are these two
library fragments alike" but "does the library ALREADY have this thing
somebody is about to bring in".

THE FINDING THIS AGENT EXISTS FOR
-----------------------------------
An imported item usually arrives as raw code. It has a file name and
maybe a purpose; it does not yet have a Heron capability or a declared
contract, because those are things the migration has not done yet.

Which means the comparisons mostly CANNOT RUN. And an agent that
answers "no duplicate found" when it had nothing to compare is the
silent pass this project keeps catching itself in - the same shape as a
gate nobody ran reading as a gate that passed.

So an item with nothing comparable comes back UNCHECKED, in its own
list, never in `new`. "Nothing comparable" and "nothing like it" are
different answers and only one of them is evidence.

WHAT IS COMPARED, AND WHAT IS NOT
-----------------------------------
  capability   exact. Every live card has a capability of its own - what
               `--library` counts - so a second claim is decisive rather
               than suggestive.
  signature    HERON-FRG-MRG-004's, imported. Same shape in and out.
  name         exact, after flattening case and spacing.

  what it READS LIKE   not compared, and never will be. D-34: Heron
               builds nothing to understand language, so "CountDucts.py
               looks like count-elements" is not a finding this agent
               can make. It is the host's under D-01.

COMPARING AGAINST NOTHING IS REFUSED
--------------------------------------
Handed an empty library, every item is new and the answer is worthless.
Refused rather than returned, for the same reason as above.

`--library` IS A REPORT FOR A PERSON, NOT THE AGENT
-----------------------------------------------------
Without it this file's command line ran sample items and exited 0, so nobody
could ask the real library whether it repeats itself. It names a capability or
a sentence two live cards share, the groups with one contract signature
(HERON-FRG-MRG-004's), and the pairs whose purpose and sentences share the most
words. THAT LAST LIST IS WHERE TO LOOK, NEVER A FINDING - the line above about
D-34 stands: shared words order the reading and decide nothing. It exits 0
whatever it finds, as tools/check-intrusion.py does; 2 only when a card could
not be read, because a library half read is not a library compared.
"""

from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import heron_merge as MRG  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# HERON-FRG-MRG-004's, imported so the two agents cannot disagree about
# what "the same shape" means.
signature = MRG.signature

# What an item can be compared BY, strongest first. The order is the
# argument: a capability collision is decisive, a matching signature is
# a question, and a matching name is neither on its own.
BY = ("capability", "signature", "name")


def _flat(value):
    return " ".join(str(value or "").strip().lower().split())


def _releases(card):
    """The releases a card declares, as plain strings."""
    if not isinstance(card, dict):
        return []
    return sorted(set(str(one).strip() for one in (card.get("revit") or [])
                      if str(one).strip()))


def _card(thing):
    return getattr(thing, "data", thing)


def look(items, fragments=(), skills=()):
    """
    {already, unchecked, new, why} - or a refusal. Nothing is created.
    """
    items = list(items or [])
    if not items:
        return {"looked": False, "refused": "NOTHING_TO_CHECK",
                "why": "no items were handed in. 'No duplicates' about "
                       "nothing is true of every import and useful about "
                       "none."}

    known = list(fragments or []) + list(skills or [])
    if not known:
        return {"looked": False, "refused": "NO_LIBRARY",
                "why": "nothing was handed in to compare against, so every "
                       "item would come back new. An answer that cannot be "
                       "wrong is not evidence - the same reason an "
                       "unchecked item is not reported as new."}

    by_capability, by_signature, by_name = {}, {}, {}
    for entry in known:
        card = _card(entry)
        if not isinstance(card, dict):
            continue
        who = str(getattr(entry, "slug", None)
                  or card.get("id") or "").strip()
        if not who:
            continue
        capability = str(card.get("capability") or "").strip()
        if capability:
            by_capability.setdefault(capability, []).append(
                (who, _releases(card)))
        shape, _ = signature(entry)
        if shape:
            by_signature.setdefault(shape, []).append(who)
        by_name.setdefault(_flat(card.get("name") or who), []).append(who)

    seen = []
    already, unchecked, fresh, complements = [], [], [], []
    for item in items:
        item = _card(item)
        if not isinstance(item, dict):
            return {"looked": False, "refused": "NOT_AN_ITEM",
                    "why": "%r is not an item. Each carries a name and, "
                           "once migration has given it one, a capability "
                           "or a contract." % (item,)}
        name = str(item.get("name") or "").strip()
        if not name:
            return {"looked": False, "refused": "NOT_AN_ITEM",
                    "why": "an item has no name, so nothing here could "
                           "report a finding against it."}
        if _flat(name) in seen:
            return {"looked": False, "refused": "DUPLICATE_NAME",
                    "why": "'%s' appears twice in the import itself. Two "
                           "items under one name would each be compared "
                           "and neither reported clearly." % name}
        seen.append(_flat(name))

        hits, could = [], []
        capability = str(item.get("capability") or "").strip()
        mine = _releases(item)
        if capability:
            could.append("capability")
            for who, theirs in by_capability.get(capability, []):
                # A CAPABILITY DOES NOT HAVE EXACTLY ONE PROVIDER, WHICH
                # IS WHAT THIS USED TO SAY. heron_capability.resolve()
                # keeps every provider of a name and picks among them BY
                # RELEASE - that is the whole reason it takes a `revit`
                # argument. So a provider that cannot serve the releases
                # this import declares does not make it a duplicate; it
                # makes it the other half of the matrix, and reporting it
                # as already here is how the gap on 2027 stays open.
                shared = sorted(set(mine) & set(theirs))
                decisive = bool(shared) or not mine or not theirs
                hits.append({"by": "capability", "is": who,
                             "on": capability,
                             "releases": theirs, "shared": shared,
                             "decisive": decisive,
                             "why": ("'%s' already provides %s on %s, which "
                                     "this import also declares - two "
                                     "providers of one capability on one "
                                     "release is a duplicate rather than a "
                                     "matrix."
                                     % (who, capability, ", ".join(shared))
                                     if shared else
                                     "'%s' provides %s and neither side "
                                     "says on which releases, so an "
                                     "overlap cannot be ruled out. Read as "
                                     "decisive: a duplicate reported "
                                     "wrongly costs a conversation, and "
                                     "one missed ships two providers."
                                     % (who, capability)
                                     if decisive else
                                     "'%s' provides %s on %s and this "
                                     "import declares %s - no release in "
                                     "common. resolve() picks a provider "
                                     "BY RELEASE, so this fills a gap "
                                     "rather than repeating one."
                                     % (who, capability,
                                        ", ".join(theirs) or "nothing",
                                        ", ".join(mine) or "nothing"))})
        shape, _ = signature(item)
        if shape:
            could.append("signature")
            for who in by_signature.get(shape, []):
                hits.append({"by": "signature", "is": who,
                             "why": "'%s' takes the same arguments and "
                                    "hands back the same shape. "
                                    "HERON-FRG-MRG-004's test, imported - "
                                    "and its own finding is that a "
                                    "matching signature is a QUESTION, "
                                    "because the plumbing can match while "
                                    "the job differs." % who})
        could.append("name")
        for who in by_name.get(_flat(name), []):
            hits.append({"by": "name", "is": who,
                         "why": "'%s' is already called that. On its own a "
                                "matching name is the weakest of the "
                                "three - two people naming two different "
                                "things the same is ordinary." % who})

        row = {"item": name, "compared_by": could, "matches": hits}
        deciding = [one for one in hits
                    if one["by"] != "capability" or one.get("decisive")]
        if deciding:
            already.append(row)
        elif hits:
            # EVERY MATCH WAS A CAPABILITY ON RELEASES NOBODY SHARES.
            row["why"] = ("'%s' matches on capability alone, and on no "
                          "release in common with any provider of it. "
                          "resolve() chooses among providers BY RELEASE, "
                          "so this is the other half of a matrix rather "
                          "than a repeat - and calling it already here is "
                          "how the unserved release stays unserved."
                          % name)
            complements.append(row)
        elif could == ["name"]:
            # NOTHING COMPARABLE IS NOT NOTHING LIKE IT.
            row["why"] = ("'%s' has no capability and no contract yet, so "
                          "only its NAME could be compared. Migration has "
                          "not given it the two things that would make a "
                          "real comparison possible, and reporting it as "
                          "new would be reporting a check that did not "
                          "happen." % name)
            unchecked.append(row)
        else:
            fresh.append(row)

    return {
        "looked": True, "of": len(items), "against": len(known),
        "already": already, "unchecked": unchecked, "new": fresh,
        "complements": complements,
        "why": "%d item(s) against %d known: %d already here, %d could not "
               "be compared, %d complete a release matrix, %d new."
               % (len(items), len(known), len(already), len(unchecked),
                  len(complements), len(fresh)),
        "unjudged": [
            "%s" % ("%d ITEM(S) COULD NOT BE COMPARED AND ARE NOT IN "
                    "`new`: %s. They have no capability and no contract "
                    "yet, so only a name was available - and an agent that "
                    "answers 'no duplicate' when it had nothing to compare "
                    "is the silent pass this project keeps catching itself "
                    "in." % (len(unchecked),
                             ", ".join(one["item"] for one in unchecked))
                    if unchecked else
                    "every item carried a capability or a contract, so "
                    "every one was really compared."),
            "WHAT ANY OF IT READS LIKE. D-34: Heron builds nothing to "
            "understand language, so 'CountDucts.py looks like "
            "count-elements' is not a finding this agent can make. It is "
            "the host's under D-01.",
            "WHETHER A MATCH IS A PROBLEM. A matching capability is "
            "decisive ON A SHARED RELEASE - heron_capability.resolve() "
            "keeps several providers of one capability and picks among "
            "them by release, so a provider that cannot serve what this "
            "import declares is not a duplicate of it. A matching "
            "signature is a question - HERON-FRG-MRG-004's own finding is "
            "that the plumbing can match while the job differs - and a "
            "matching name on its own is neither.",
            "%s" % ("%d ITEM(S) MATCH ON CAPABILITY AND SHARE NO RELEASE: "
                    "%s. Reported apart from `already`, because a library "
                    "with one provider per release is the matrix working "
                    "rather than a duplicate nobody caught."
                    % (len(complements),
                       ", ".join(one["item"] for one in complements))
                    if complements else
                    "no item matched a capability on releases nobody "
                    "shares."),
            "NOTHING WAS CREATED, WHICH IS THE POINT OF RUNNING BEFORE "
            "ANYTHING IS. HERON-IMP-APR-014 presents what survives this, "
            "and everything enters at DISCOVERED.",
        ],
    }


def main(argv):
    if argv:
        shown = argv[1] if len(argv) == 2 else "20"
        if argv[0] != "--library" or len(argv) > 2 or not shown.isdigit():
            print("usage: heron_duplicates.py [--library [how many close pairs]]")
            return 2
        return _print_library(int(shown))

    print("DUPLICATE DETECTION   before anything is created")
    print("=" * 72)
    print("\ncompared by, strongest first: %s" % ", ".join(BY))

    library = [
        {"id": "count-them", "name": "count elements",
         "capability": "COUNT_ELEMENTS",
         "contract": {"needs": [{"name": "doc", "type": "Document"}],
                      "provides": [{"name": "count", "type": "int"}]}},
        {"id": "filter-them", "name": "filter by category",
         "capability": "FILTER_ELEMENTS",
         "contract": {"needs": [{"name": "doc", "type": "Document"}],
                      "provides": [{"name": "elements",
                                    "type": "IList<Element>"}]}}]

    answer = look([
        {"name": "CountDucts.py"},
        {"name": "count elements", "capability": "COUNT_ELEMENTS"},
        {"name": "TagSheet.py", "capability": "TAG_SHEET",
         "contract": {"needs": [{"name": "doc", "type": "Document"}],
                      "provides": [{"name": "count", "type": "int"}]}},
        {"name": "BrandNew.py", "capability": "SOMETHING_ELSE",
         "contract": {"needs": [], "provides": []}}],
        fragments=library)

    print("\n%s" % answer["why"])
    for one in answer["already"]:
        print("\n  ALREADY HERE  %s" % one["item"])
        for hit in one["matches"]:
            print("    by %-10s %s" % (hit["by"], hit["why"][:52]))
    for one in answer["unchecked"]:
        print("\n  UNCHECKED     %s" % one["why"][:66])
    for one in answer["new"]:
        print("\n  NEW           %s (compared by %s)"
              % (one["item"], ", ".join(one["compared_by"])))

    print("\nrefused")
    for these, known in (([], library), ([{"name": "x"}], []),
                         (["a string"], library),
                         ([{"name": ""}], library),
                         ([{"name": "x"}, {"name": "X"}], library)):
        bad = look(these, fragments=known)
        print("  %-20s %s" % (bad["refused"], bad["why"][:44]))

    print("\nwhat this agent does not judge")
    for line in answer["unjudged"]:
        print("  - %s" % line)
    return 0


# ---------------------------------------------------------------------------
# `--library`: the command line's own report. The agent above reads no disk
# and needs neither of these.
import math  # noqa: E402
import re  # noqa: E402


def _words(card):
    """The words a card says about itself: its purpose and its sentences."""
    said = " ".join([str(card.get("purpose") or "")]
                    + [str(one) for one in (card.get("utterances") or [])])
    return set(re.findall(r"[a-z]{3,}", said.lower()))


def close_pairs(cards, shown=20):
    """[(share, one, other)] - the pairs of cards that say the most of the
    same words, closest first. A word counts for more the fewer cards say it,
    so "the" and "view" order nothing. `cards` is {name: card}."""
    said = dict((name, _words(card)) for name, card in cards.items())
    holders = {}
    for name in sorted(said):
        for word in said[name]:
            holders.setdefault(word, []).append(name)
    weight = dict((word, math.log(float(len(said)) / len(names)) ** 2)
                  for word, names in holders.items())
    size = dict((name, math.sqrt(sum(weight[w] for w in words)))
                for name, words in said.items())
    both = {}
    for word, names in holders.items():
        if weight[word] <= 0.0:
            continue
        for at, one in enumerate(names):
            for other in names[at + 1:]:
                both[(one, other)] = both.get((one, other), 0.0) + weight[word]
    pairs = [(shared / (size[one] * size[other]), one, other)
             for (one, other), shared in both.items()]
    pairs.sort(key=lambda row: (-row[0], row[1], row[2]))
    return pairs[:shown]


def library(fragments, shown=20):
    """
    {of, capability, sentence, signature, close} - every live card against
    every other. A DEPRECATED or ARCHIVED card is left out, as
    heron_merge.look leaves it out: it was retired because it repeated one.
    """
    live = {}
    for entry in fragments:
        card = _card(entry)
        if str(card.get("heron-status") or "").strip().upper() in MRG.RETIRED:
            continue
        live[str(getattr(entry, "slug", None) or card.get("id"))] = card

    shared = {"capability": {}, "sentence": {}}
    for name in sorted(live):
        card = live[name]
        capability = str(card.get("capability") or "").strip()
        if capability:
            shared["capability"].setdefault(capability, []).append(name)
        for said in set(_flat(one) for one in (card.get("utterances") or [])):
            shared["sentence"].setdefault(said, []).append(name)

    capability = []
    for what, names in sorted(shared["capability"].items()):
        for at, one in enumerate(names):
            for other in names[at + 1:]:
                mine, theirs = _releases(live[one]), _releases(live[other])
                # Two providers on releases nobody shares are a matrix, as
                # look() says; the same rule, so the two cannot disagree.
                if set(mine) & set(theirs) or not mine or not theirs:
                    capability.append((what, one, other))
    return {
        "of": len(live),
        "capability": capability,
        "sentence": sorted((said, names) for said, names
                           in shared["sentence"].items() if len(names) > 1),
        "signature": MRG.look(fragments),
        "close": close_pairs(live, shown),
        "cards": live,
    }


def _print_library(shown):
    import heron_console
    import heron_fragment as FRAG
    heron_console.safe_streams()

    found, problems = FRAG.load_all()
    print("DUPLICATES IN THE LIBRARY   every live card against every other")
    print("=" * 72)
    if problems or not found:
        for line in problems or ["there is no card to read"]:
            print("  COULD NOT READ  %s" % line)
        print("\nNOT COMPARED - a library half read is not a library compared.")
        return 2

    answer = library(list(found.values()), shown)
    cards = answer["cards"]
    print("\n%d live card(s) compared; retired ones are left out." % answer["of"])

    print("\nTWO CARDS, ONE CAPABILITY ON ONE RELEASE   %d" % len(answer["capability"]))
    for what, one, other in answer["capability"]:
        print("  %s: %s and %s" % (what, one, other))
    print("\nONE SENTENCE ON TWO CARDS   %d" % len(answer["sentence"]))
    for said, names in answer["sentence"]:
        print("  %r: %s" % (said, ", ".join(names)))
    alike = answer["signature"]
    groups = (alike.get("for_the_host") or []) + (alike.get("decided") or [])
    print("\nTHE SAME VALUES IN AND OUT   %d group(s) - a question, not an answer"
          % len(groups))
    for one in groups:
        print("  %s" % ", ".join(one["fragments"]))

    print("\nTHE %d CLOSEST PAIRS BY THE WORDS THEY SHARE - read both cards; "
          "this decides nothing" % len(answer["close"]))
    for share, one, other in answer["close"]:
        risks = [str(cards[name].get("risk") or "?") for name in (one, other)]
        apart = " - a read and a change: keep apart" if (
            len(set(risk in ("READ", "ANALYZE") for risk in risks)) == 2) else ""
        print("  %3d%%  %s (%s %s)  /  %s (%s %s)%s"
              % (int(round(share * 100)),
                 one, cards[one].get("heron-status"), risks[0],
                 other, cards[other].get("heron-status"), risks[1], apart))
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
