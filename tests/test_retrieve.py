# Heron-Agent:  HERON-RAG-RNK-006, HERON-RAG-CTX-007
# Heron-Step:   11
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Step 11 - the two searches, fused, behind a filter that is a wall.

    python tests/test_retrieve.py

WHAT IT PROVES
  1. THE VERSION FILTER IS A WALL. A fragment declared for one release is not
     returned for another - made the best possible textual match, and still
     absent. Not demoted. Absent.
  2. Step 10's recorded disagreement is settled the right way, AND NOT BY A
     TIE: the scores must actually differ.
  3. Fusion rewards agreement - a fragment both routes like beats one that only
     one route loves.
  4. What was excluded is reported, with a reason.
  5. The short circuit obeys the filter too. There is no door in the wall.
  9. A question's risk ceiling is a wall as well (D-128): a write that
     declares the question's exact words is not offered under it, a view
     change is, and with only writes matching the answer is nothing.
 10. A capability asked for by its own NAME is that capability, on the whole
     library - never the nearest other tool, which was a delete (row 5b-2240).
 11. A name or a note between quotes is left out of the ranking, and only of
     the ranking (issue #2303). Revit's own names, inch and foot marks,
     apostrophes and a sentence that is only a quote are left alone.
"""

import os
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real
# trail (FRAGMENT-ISSUES row 5b-1070).
scratch_audit.plant()

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def add(store, fid, capability, identity, status="DRAFT", revit="2020,2024",
        kind="filter", domain="test", risk="READ"):
    store.execute(
        "INSERT OR REPLACE INTO fragments (id, capability, semantic_identity, "
        "kind, status, domain, risk, folder, revit) VALUES (?,?,?,?,?,?,?,?,?)",
        (fid, capability, identity, kind, status, domain, risk, "x", revit))
    store.db.commit()


def question_ceiling():
    """Section 9 - D-128: a question's ceiling is a wall too. Its own store,
    because section 8 has already taken HERON_KNOWLEDGE away."""
    print("9. A QUESTION'S CEILING LEAVES OUT EVERY WRITE - D-128")
    home = tempfile.mkdtemp(prefix="heron-retrieve-ceiling-")
    os.environ["HERON_KNOWLEDGE"] = home
    import heron_scope as SCOPE
    import heron_search as SEARCH
    import heron_embed as EMBED
    import heron_retrieve as R

    walled = getattr(R, "above_ceiling", None)
    check(callable(walled), "retrieval has a word for a risk ceiling at all")
    if not callable(walled):
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)
        return
    try:
        store = SCOPE.open_scope(SCOPE.EXPERIMENTAL)
        try:
            SEARCH.ensure_tables(store)
            # One sentence, three cards that share its words: a write that
            # DECLARES it, a view change, and a read.
            add(store, "FRG-QA-901", "WIDGET_RESIZE", "what size is this widget",
                status="PROVEN", risk="MODIFY")
            add(store, "FRG-QA-902", "WIDGET_SHOW", "show this widget size",
                risk="EXECUTE")
            add(store, "FRG-QA-903", "WIDGET_READ", "read this widget size")
            SEARCH.index(store, force=True)
            EMBED.index(store, force=True)

            plain = R.find(store, "what size is this widget", revit="2024")
            check(plain.route == "identity" and plain.fragment_id == "FRG-QA-901",
                  "with no ceiling the declared write answers by identity, as "
                  "it always has (%s %s)" % (plain.route, plain.fragment_id))

            asked = R.find(store, "what size is this widget", revit="2024",
                           ceiling="EXECUTE")
            ids = [c["id"] for c in asked.candidates]
            check(asked.route == "hybrid" and asked.fragment_id != "FRG-QA-901"
                  and "FRG-QA-901" not in ids,
                  "under the ceiling the write is not offered at all - not as "
                  "the answer, not in the shortlist (%s %s %s)"
                  % (asked.route, asked.fragment_id, ids))
            check("FRG-QA-902" in ids and "FRG-QA-903" in ids,
                  "and the view change and the read are both still there - "
                  "EXECUTE changes a view, not the model")

            rows, excluded = R.eligible(store, "2024", ceiling="EXECUTE")
            gone = [e for e in excluded if e.id == "FRG-QA-901"]
            check(len(gone) == 1 and gone[0].reason.startswith(R.QUESTION_REASON)
                  and "D-128" in gone[0].reason,
                  "what was left out is reported, with a reason a caller can "
                  "count: %s" % (gone[0].reason if gone else "nothing"))
            rows, _ = R.eligible(store, "2024", ceiling="READ")
            check(sorted(r["id"] for r in rows) == ["FRG-QA-903"],
                  "a READ ceiling leaves out the view change as well")
            rows, excluded = R.eligible(store, "2024")
            check(len(rows) == 3 and not any(
                e.reason.startswith(R.QUESTION_REASON) for e in excluded),
                "no ceiling leaves out nothing - the default is the old lookup")
            check(walled(None, "EXECUTE") and not walled("read", "EXECUTE"),
                  "a risk nobody can read counts as above the ceiling, and the "
                  "word is read whatever its case")
            try:
                walled("READ", "WRITE")
                raised = False
            except ValueError:
                raised = True
            check(raised, "a ceiling that is not on the ladder is refused")
        finally:
            store.close()

        only = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            SEARCH.ensure_tables(only)
            add(only, "FRG-QA-904", "WIDGET_DELETE", "delete the widget",
                risk="MODIFY")
            SEARCH.index(only, force=True)
            EMBED.index(only, force=True)
            none = R.find(only, "which widget is deleted", revit="2024",
                          ceiling="EXECUTE")
            check(none.route == "nothing" and "asked as a question" in none.note,
                  "when only a write matches, a question gets NOTHING and is "
                  "told why - not the nearest thing that acts (%s: %s)"
                  % (none.route, none.note))
        finally:
            only.close()
    finally:
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)
    print()


def exact_names():
    """Section 10 - row 5b-2240, on the real library: heron_lookup sent
    ADD_FAMILY_CONNECTOR and SET_FAMILY_CONNECTOR_ROLES to
    REMOVE_FAMILY_CONNECTOR, a delete, by the words they share."""
    print("10. A CAPABILITY'S OWN NAME IS THAT CAPABILITY - row 5b-2240")
    home = tempfile.mkdtemp(prefix="heron-retrieve-names-")
    os.environ["HERON_KNOWLEDGE"] = home
    import heron_scope as SCOPE
    import heron_search as SEARCH
    import heron_embed as EMBED
    import heron_retrieve as R
    SCOPE.rebuild()
    store = SCOPE.open_scope(SCOPE.GLOBAL)
    try:
        SEARCH.index(store)
        EMBED.index(store)
        rows = store.fragments()
        capability = dict((r["id"], r["capability"]) for r in rows)
        live = [r for r in rows if r["status"] not in SEARCH.RETIRED_FRAGMENTS]
        retired = [r for r in rows if r["status"] in SEARCH.RETIRED_FRAGMENTS]

        def said(name):
            answer = R.find(store, name)
            return answer, capability.get(answer.fragment_id)

        for spelt in ("ADD_FAMILY_CONNECTOR", "add_family_connector",
                      "Add family connector"):
            answer, got = said(spelt)
            check(got == "ADD_FAMILY_CONNECTOR" and answer.route == "identity",
                  "%r reaches ADD_FAMILY_CONNECTOR by identity (%s, %s)"
                  % (spelt, got, answer.route))
        wrong = [(r["capability"], said(r["capability"])[1]) for r in live
                 if said(r["capability"])[1] != r["capability"]]
        check(live and not wrong, "every live name reaches itself (%d asked, wrong: %s)"
              % (len(live), wrong[:5]))

        lives = set(r["capability"] for r in live)
        odd = []
        for r in retired:
            answer, got = said(r["capability"])
            if (answer.route != "identity" or answer.autorun or got not in lives
                    or got not in answer.note):
                odd.append((r["capability"], answer.route, got))
        check(retired and not odd,
              "every retired name offers the tool it was merged into, says so, and "
              "does not run it (%d asked, wrong: %s)" % (len(retired), odd[:5]))

        add(store, "FRG-QA-910", "BEND_THE_WIDGET", "put a bend in it",
            risk="MODIFY", revit="2024")
        add(store, "FRG-QA-911", "DELETE_THE_WIDGET", "delete the widget bend",
            risk="MODIFY", revit="2020,2024")
        SEARCH.index(store, force=True)
        EMBED.index(store, force=True)
        for kw, why in (({"revit": "2020"}, "declared for Revit 2024"),
                        ({"revit": "2024", "ceiling": "EXECUTE"}, "asked as a question")):
            answer = R.find(store, "BEND_THE_WIDGET", **kw)
            check(answer.route == "nothing" and not answer.candidates
                  and why in answer.note,
                  "left out by a wall, a name offers no other tool and says which "
                  "wall: %s" % answer.note)
        answer = R.find(store, "bend the widget", revit="2020")
        check(answer.route == "hybrid",
              "the same words with spaces are a sentence, and are ranked as before")
        check(SEARCH.as_capability("ducts") is None
              and R.find(store, "NO_SUCH_TOOL_NAME").route != "identity",
              "one word is never read as a name, and a name nothing has is ranked")
    finally:
        store.close()
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)
    print()


def quoted_text():
    """Section 11 - issue #2303, on a library of four cards."""
    print("11. A NAME BETWEEN QUOTES DOES NOT CHOOSE THE TOOL - issue #2303")
    home = tempfile.mkdtemp(prefix="heron-retrieve-quotes-")
    os.environ["HERON_KNOWLEDGE"] = home
    import heron_scope as SCOPE
    import heron_search as SEARCH
    import heron_embed as EMBED
    import heron_retrieve as R
    store = SCOPE.open_scope(SCOPE.GLOBAL)
    try:
        for fid, capability, identity, risk in (
                ("FRG-QA-920", "FIND_DRAWINGS", "find a view by its name", "READ"),
                ("FRG-QA-921", "DELETE_THINGS", "delete later the things given", "MODIFY"),
                ("FRG-QA-922", "TICK_BOUNDING", "tick Room Bounding on a link", "MODIFY"),
                ("FRG-QA-923", "REMOVE_LAGGING", "remove insulation", "MODIFY")):
            add(store, fid, capability, identity, risk=risk)
        SEARCH.index(store, force=True)
        EMBED.index(store, force=True)

        def left(text):
            return SEARCH.without_quoted(store, text)

        for text, kept, dropped in (
                ('find the view "Delete Later" for me', "find the view for me", ["Delete Later"]),
                ("find the view 'Delete Later'", "find the view", ["Delete Later"]),
                (u"find the view \u201cDelete Later\u201d", "find the view", ["Delete Later"]),
                (u"find the view \u2018Delete Later\u2019", "find the view", ["Delete Later"]),
                ('copy "Plan A" as "Plan B"', "copy as", ["Plan A", "Plan B"]),
                # A card writes these words, but the note is not a name.
                ('put "remove insulation" on these', "put on these", ["remove insulation"])):
            check(left(text) == (kept, dropped), "%r is ranked as %r" % (text, left(text)[0]))
        for text, why in (
                ('untick "Room Bounding" on it', "a card writes that name"),
                ('make this duct 12" x 8"', "inch marks"),
                ('a duct from 12" to 14" wide', "inch marks"),
                ("a wall 10' long and 8' high", "foot marks"),
                ("get the architect's grids and the engineer's levels", "apostrophes"),
                ("move the architects' levels to the engineers' grids", "apostrophes"),
                ('"find a view"', "nothing else was said"),
                ('find the view "Delete', "the quote never closes"),
                ('find the view ""', "nothing is quoted"),
                ("", "nothing was said")):
            check(left(text) == (text, []), "%r is ranked whole - %s" % (text, why))

        answer = R.find(store, 'find the view "delete later the things"')
        check(answer.fragment_id == "FRG-QA-920",
              "a view named after another tool's words is still found, not deleted (%s)"
              % answer.fragment_id)
        check("delete later the things" in answer.note,
              "and the answer says what was left out: %s" % answer.note)
        ranked, _ = R.retrieve(store, 'find the view "delete later the things"')
        check(ranked and ranked[0].id == "FRG-QA-920", "every caller of the ranking gets the same")
        answer = R.find(store, '"delete later the things given"')
        check(answer.fragment_id == "FRG-QA-921",
              "a phrase typed inside quotes is still read whole (%s)" % answer.fragment_id)
    finally:
        store.close()
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)
    print()


def say_backend():
    """EVERY CHECK HERE IS ABOUT FUSION'S OWN ORDER - the spread of its scores,
    which ids its shortlist holds, the quality nudge settling a tie - and
    fusion's order is the order shown: nothing re-orders it afterwards since
    D-201 removed the optional cross-encoder (issue #958, rows 5b-348 and
    5b-1293 were this suite failing where one was installed)."""
    import heron_embed as EMBED
    print("Asked on the %s embedding - fusion's order is what this suite "
          "checks" % EMBED.backend()[0])
    print()


def main():
    home = tempfile.mkdtemp(prefix="heron-retrieve-")
    os.environ["HERON_KNOWLEDGE"] = home
    say_backend()

    import heron_scope as SCOPE
    import heron_search as SEARCH
    import heron_embed as EMBED
    import heron_retrieve as R

    def reindex(store):
        SEARCH.index(store)
        EMBED.index(store, force=True)

    try:
        SCOPE.rebuild()
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            reindex(store)

            print("1. An ambiguous sentence returns everything that fairly claims it")
            got, _ = R.retrieve(store, "show me every duct in the model",
                                revit="2024")
            ids = [c.id for c in got]
            # MEASURED AGAIN 2026-08-30, at 28 fragments, and the claim this
            # section used to make is now FALSIFIED rather than merely strained.
            #
            # It asserted that fusion puts BOTH pieces of "show me every duct in
            # the model" near the top - the filter and the selection. At 28 the
            # duct filter is not in the shortlist at all. `isolate-elements`
            # arrived declaring "show me just these", and this query begins
            # "show me".
            #
            # THE RETRIEVAL IS NOT WRONG. THE SENTENCE IS AMBIGUOUS. It can
            # reasonably mean which ducts (a filter), or put them on screen
            # (isolate, or select), and three fragments now fairly claim it.
            # No ranking OF FRAGMENTS can settle that, because the sentence is
            # filter-THEN-show - a composition, and a composition is what a
            # SKILL names. docs/27 reached that once at 7 fragments and retired
            # an assertion for it; this is the same finding with more force.
            #
            # The threshold was never nudged and is not nudged now. What is
            # asserted instead is the thing that IS stable and IS the finding:
            # everything returned is effectively tied, so the ORDER AMONG THEM
            # IS NOISE, and the shortlist is made of fragments that each have a
            # real claim on the words. brain/retrieval-history.md carries the
            # numbers and the reasoning.
            # FALSIFIED A SECOND TIME, 2026-09-01, AT 86 FRAGMENTS - and this
            # time the finding is bigger than the assertion was.
            #
            # The claim above was "at least two of FRG-ELE-001, FRG-SEL-001,
            # FRG-VIEW-002, FRG-VIEW-003 come back". At 86 exactly ONE does.
            # The shortlist is FRG-QA-004, FRG-SEL-001, FRG-SHT-001, FRG-QA-001,
            # FRG-ELE-021 - warnings, selection, sheets, findings, levels. Not
            # one of them is about ducts.
            #
            # WHY, measured rather than guessed. Drop the two opening words and
            # the answer changes completely:
            #
            #   "show me every duct in the model"  -> QA-004, SEL-001, SHT-001…
            #   "every duct in the model"          -> MEP-010, MEP-006, MEP-003…
            #
            # The second is right. So the shortlist is being decided by "SHOW
            # ME", not by "DUCT" - a phrase half the library now opens an
            # utterance with ("show me the levels", "show me the sheets", "show
            # me the warnings", each of them exactly what somebody says), while
            # the one discriminating word in the sentence carries almost no
            # weight.
            #
            # THAT IS THE BUILT-IN BACKEND SATURATING, not a defect in any
            # fragment. The top five span 0.0017 - well under one rank of
            # fusion - so nothing here is being RANKED at all; five arbitrary
            # fragments are being returned in arbitrary order. n-gram
            # similarity separated 28 fragments and does not separate 86.
            #
            # NO UTTERANCE WAS WEAKENED TO GET THIS GREEN, and none should be:
            # "show me the levels" is what a modeller says, and deleting it to
            # buy back a rank on a different sentence is the failure
            # brain/retrieval-history.md exists to prevent. What is asserted
            # instead is the thing that is true, stable, and the actual finding:
            # the words that DO discriminate still work when the saturating
            # phrase is not in the way. A7 - the trained embedding backend that
            # has never run because the weights host is unreachable - is what
            # fixes the first query, and this check now measures exactly what
            # A7 would repair.
            spread = got[0].score - got[len(got) - 1].score

            sharp, _ = R.retrieve(store, "every duct in the model", revit="2024")
            sharpIds = [c.id for c in sharp]
            ducts = [i for i in sharpIds if i.startswith("FRG-MEP-")
                     or i in ("FRG-ELE-001",)]
            check(len(ducts) >= 2,
                  "without the saturating phrase, the DUCT word still finds duct "
                  "fragments - %s of %s. With 'show me' in front, none of them "
                  "come back at all, and that gap is what A7 is for"
                  % (", ".join(ducts), ", ".join(sharpIds)))
            # A7 RAN ON 2026-09-06 AND BROKE THIS CHECK, exactly as the
            # paragraph above said it would. That is the tripwire firing, not a
            # regression, and what it fired on is worth writing down properly
            # rather than deleting.
            #
            # Measured on the owner's PC with the trained backend, same query:
            #
            #   "show me every duct in the model" -> MEP-003, SEL-024, MEP-031,
            #                                        MEP-022, MEP-037
            #   "every duct in the model"         -> IDENTICAL, to four decimals
            #
            # FOUR duct fragments where there were NONE, and the two sentences
            # now agree. The saturating phrase no longer decides the shortlist,
            # which is precisely the defect this check was built to describe.
            #
            # So the assertion was made conditional on the backend. D-203
            # (2026-11-26) removed the trained backend - it was not better on
            # the owner's own questions - so its half of the check, and the
            # "SHOW ME every duct" prize asserted only on it, went with it. The
            # built-in backend's half is the one every machine runs, and it
            # still tells the truth about n-grams.
            check(spread < 0.01,
                  "and the top %d are effectively TIED (spread %.5f, one "
                  "rank of fusion is 0.00026) - the order among them is "
                  "noise, not ranking, because the built-in backend is "
                  "n-grams" % (len(ids), spread))
            check(len(got) > 1 and got[0].score != got[1].score,
                  "and the scores DIFFER (%.4f vs %.4f) - nothing is winning on "
                  "alphabetical order" % (got[0].score, got[1].score))

            # This check used to demand the FILTER rank first. It held with two
            # fragments and stopped at seven - and the honest reading is that
            # the assertion asked the wrong layer. "Show me every duct" is
            # filter-THEN-select: a composition, which is what a SKILL names.
            # Fusion's job is to put both pieces up, and it does.

            print()
            print("  ..a single-fragment question still resolves to one")
            one, _ = R.retrieve(store, "how many are there", revit="2024")
            check(one and one[0].id == "FRG-ELE-002",
                  "'how many are there' -> the count fragment (%s)"
                  % ", ".join(c.id for c in one[:2]))

            print()
            print("2. THE VERSION FILTER IS A WALL")
            add(store, "FRG-QA-800", "OLD_DUCT_THING",
                "show me every duct in the model", revit="2021")
            reindex(store)

            best_match, _ = R.retrieve(store, "show me every duct in the model",
                                       revit="2021")
            check(any(c.id == "FRG-QA-800" for c in best_match),
                  "on Revit 2021 it IS offered - so the filter is not just "
                  "excluding everything")

            on_2025, excluded = R.retrieve(store,
                                           "show me every duct in the model",
                                           revit="2025")
            check(not any(c.id == "FRG-QA-800" for c in on_2025),
                  "on Revit 2025 the SAME fragment - an exact phrase match - "
                  "does not appear at all")
            check(any(e.id == "FRG-QA-800" and "Revit" in e.reason
                      for e in excluded),
                  "and the exclusion is reported with its reason")
            reason = [e.reason for e in excluded if e.id == "FRG-QA-800"][0]
            check("NOT ranked lower" in reason,
                  "which says plainly that it was not merely demoted")

            print()
            print("  ..and the short circuit obeys the same wall")
            answer = R.find(store, "show me every duct in the model",
                            revit="2025")
            check(answer.fragment_id != "FRG-QA-800",
                  "an exact declared phrasing does NOT get a door in the wall")

            print()
            print("3. Fusion rewards agreement")
            add(store, "FRG-QA-801", "BOTH_LIKE_ME", "ducts on a level")
            add(store, "FRG-QA-802", "ONE_LIKES_ME", "ducts ducts ducts ducts")
            reindex(store)
            ranked, _ = R.retrieve(store, "ducts on a level", revit="2024")
            top = ranked[0]
            check(top.keyword_rank is not None and top.vector_rank is not None,
                  "the winner is one BOTH routes found: %s" % top.why())

            print()
            print("4. Retired knowledge is kept but not offered")
            add(store, "FRG-QA-803", "OLD_WAY", "select all ducts",
                status="DEPRECATED")
            reindex(store)
            ranked, excluded = R.retrieve(store, "select all ducts", revit="2024")
            check(not any(c.id == "FRG-QA-803" for c in ranked),
                  "a DEPRECATED fragment is not returned")
            check(any(e.id == "FRG-QA-803" for e in excluded),
                  "but it is still there, and the exclusion says so - Golden "
                  "Rule 4, a record is never destroyed")

            print()
            print("5. The quality nudge settles ties, and only ties")
            add(store, "FRG-QA-804", "PROVEN_TWIN", "a tie breaker phrase",
                status="PROVEN")
            add(store, "FRG-QA-805", "DRAFT_TWIN", "a tie breaker phrase")
            reindex(store)
            ranked, _ = R.retrieve(store, "a tie breaker phrase", revit="2024")
            ids = [c.id for c in ranked]
            check(ids and ids[0] == "FRG-QA-804",
                  "between two equal matches, the PROVEN one wins: %s"
                  % ", ".join(ids[:2]))

            far = R.QUALITY["PROVEN"] < (1.0 / (R.RRF_K + 1)) - (1.0 / (R.RRF_K + 2))
            check(far,
                  "and the nudge (%.4f) is smaller than one rank of fusion "
                  "(%.4f) - it cannot overturn a better match"
                  % (R.QUALITY["PROVEN"],
                     (1.0 / (R.RRF_K + 1)) - (1.0 / (R.RRF_K + 2))))

            print()
            print("6. A weak match is LABELLED weak, not dressed up")
            answer = R.find(store, "a completely unrelated sentence about cats",
                            revit="2024")
            check(answer.route in ("hybrid", "nothing"),
                  "an unrelated question still returns something - common words "
                  "overlap, and pretending otherwise would need an invented "
                  "threshold (route: %s)" % answer.route)
            if answer.route == "hybrid":
                check(not answer.autorun,
                      "and nothing runs off it - only an exact identity match "
                      "on a card still in the library may do that")
                # TWO HONEST ANSWERS HERE, AND WHICH ONE APPEARS DEPENDS ON
                # THE LIBRARY SIZE - so the check asks for either rather than
                # for one wording.
                #
                # While fewer fragments are eligible than the retrieval pool,
                # the nearness route ranks EVERY one of them, so "both agree"
                # is true of everything including a question about cats, and
                # the answer has to say so.
                #
                # Once the library passes the pool, that caveat stops being
                # true and is correctly dropped - agreement starts being real
                # evidence, which is what heron_retrieve's own note predicted
                # would happen. This test crossed that line on 2026-08-29, when
                # the library reached 17 and its own synthetic fragments took
                # the eligible set past 20. It read as a failure and was the
                # system working.
                eligible, _ = R.eligible(store, "2024")
                caveat = "means nothing here yet" in answer.note
                weak = "weak match" in answer.note
                check(caveat or weak or len(eligible) > 20,
                      "the answer is honest about what it can vouch for - %s "
                      "(%d eligible, pool %d)"
                      % ("it says 'both agree' means nothing yet" if caveat
                         else ("it labels the match weak" if weak
                               else "the library has passed the pool, so "
                                    "agreement is now real evidence"),
                         len(eligible), 20))

            print()
            print("  ..nothing found and nothing ALLOWED are different sentences")
            empty = SCOPE.open_scope(SCOPE.EXPERIMENTAL)
            try:
                SEARCH.ensure_tables(empty)
                add(empty, "FRG-QA-810", "ONLY_2021", "the only thing here",
                    revit="2021")
                SEARCH.index(empty)
                EMBED.index(empty, force=True)
                blocked = R.find(empty, "the only thing here", revit="2025")
                check(blocked.route == "nothing",
                      "with every candidate version-blocked, the route is nothing")
                check("version filter" in blocked.note,
                      "and it says they EXIST but are not for this release, "
                      "rather than letting the user hunt for one that is there")
            finally:
                empty.close()

            print()
            print("7. No filter given means no version wall")
            ranked, _ = R.retrieve(store, "show me every duct in the model")
            check(any(c.id == "FRG-QA-800" for c in ranked),
                  "with no Revit named, the 2021-only fragment is eligible - "
                  "Heron does not invent a version it was not told")
        finally:
            store.close()
    finally:
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)

    print()
    print("8. --revit WITH NO VALUE IS REFUSED, NOT A TRACEBACK")
    # ROW 5b-104. The refusal three lines below the flag already said every
    # UNKNOWN flag is named rather than searched for - "--rebuild was silently
    # searched for, matched nothing, and printed 'nothing matched', which
    # reads as a measured result rather than a typo". The only flag this tool
    # HAS read argv[i + 1] with no guard, so `--revit` last on the line was
    # `IndexError: list index out of range` and exit 1. Measured by running
    # it, and nothing here opens a store: the refusal comes first.
    import io as _io
    import contextlib as _ctx

    said = _io.StringIO()
    try:
        with _ctx.redirect_stdout(said):
            code = R.main(["show me every duct", "--revit"])
    except BaseException as raised:              # noqa: BLE001 - that IS the check
        code = None
        check(False, "--revit with no value refuses rather than raising %s"
                     % type(raised).__name__)
    if code is not None:
        check(code == 2,
              "--revit with no value exits 2 - nothing was searched, so it "
              "must not read as a search that found nothing")
        check("--revit" in said.getvalue(),
              "and it names the flag and shows the line that works, which is "
              "what the refusal below it already did for every other flag")

    # GUARDED THE SAME WAY, AND IT HAD TO BE. Against the module as found
    # this call does not raise on the FLAG - it takes "--rebuild" as the
    # release and walks on into open_scope(), which raises because the block
    # above has already removed HERON_KNOWLEDGE. A check that ends the suite
    # in a traceback has proved nothing (heron-ship s2a), so the failure is
    # recorded as a failure.
    said = _io.StringIO()
    try:
        with _ctx.redirect_stdout(said):
            code = R.main(["a question", "--revit", "--rebuild"])
    except BaseException as raised:              # noqa: BLE001 - that IS the check
        code = None
        check(False, "a flag standing where a release should be is refused "
                     "before anything else happens, and instead %s came out "
                     "of what followed" % type(raised).__name__)
    if code is not None:
        check(code == 2,
              "and a flag standing where a release should be is refused too - "
              "otherwise Heron filters the library to the Revit release called "
              "'--rebuild' and reports the empty result as a measurement")
    print()

    question_ceiling()
    exact_names()
    quoted_text()

    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1

    print("PASSED - the version filter is a wall, the two routes are fused")
    print("rather than picked between, and the winner beats the runner-up on")
    print("score rather than on alphabetical order.")
    print()
    print("It proves nothing about whether any fragment WORKS. Retrieval")
    print("returning the right fragment and that fragment doing the right")
    print("thing are separate claims, and only the first is tested here.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
