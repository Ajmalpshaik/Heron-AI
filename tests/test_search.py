# Heron-Agent:  HERON-RAG-RET-003, HERON-RAG-IDX-010
# Heron-Step:   9
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Step 9 - finding a fragment by the exact words somebody typed.

    python tests/test_search.py

Runs anywhere. FTS5 ships with SQLite in the standard library.

WHAT IT PROVES
  1. The common sentence costs ONE lookup and says so - route "identity".
  2. Only a PROVEN fragment may run off that match without asking.
  3. The cache remembers a wording, counts it, and never resurrects a fragment
     that has gone.
  4. Revit's own tokens are findable - the class a meaning search handles worst.
  5. Two fragments claiming one sentence is a MISS, not a coin toss.

WHAT IT DOES NOT PROVE. Nothing about meaning. Ask in words no fragment
contains and this layer correctly finds nothing - that is Step 10's job, and
this file asserts the limit rather than papering over it.
"""

import io
import os
import shutil
import sys
import sqlite3
import subprocess
import tempfile
import time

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


# One of two programs that index one store at once: it says it is ready, then
# asks for the store's lock, which the test is holding.
CHILD = """
import io, os, sys
sys.path.insert(0, sys.argv[1])
import heron_scope as SCOPE
import heron_search as SEARCH
store = SCOPE.open_scope(SCOPE.GLOBAL)
io.open(sys.argv[2], "w").close()
print("%s" % (getattr(SEARCH, sys.argv[3])(store),))
store.close()
"""


def one_row_a_card():
    """Two chats opening an empty store together (review of PR #2246), and a
    store that was already filled twice."""
    import heron_scope as SCOPE
    import heron_search as SEARCH
    print()
    print("8b. Two programs index one empty store at once: one row a card")
    home = tempfile.mkdtemp(prefix="heron-search-two-")
    was = os.environ.get("HERON_KNOWLEDGE")
    os.environ["HERON_KNOWLEDGE"] = home
    store = None

    def count(sql="SELECT COUNT(*) FROM fragment_text"):
        return store.execute(sql).fetchone()[0]

    def together(what):
        """Both wait for the lock this holds, then it lets go."""
        holder = sqlite3.connect(store.path, timeout=30, isolation_level=None)
        holder.execute("BEGIN IMMEDIATE")
        here = [os.path.join(home, "%s-%d" % (what, n)) for n in (1, 2)]
        both = [subprocess.Popen([sys.executable, "-c", CHILD, os.path.join(ROOT, "brain"), mark, what],
                                 stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
                for mark in here]
        limit = time.time() + 60
        while not all(os.path.exists(mark) for mark in here) and time.time() < limit:
            time.sleep(0.05)
        time.sleep(1.5)
        holder.execute("COMMIT")
        holder.close()
        return sorted(child.communicate(timeout=120)[0].strip() for child in both)

    try:
        SCOPE.rebuild()
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        SEARCH.ensure_tables(store)
        cards = store.count()
        said = together("index")
        check(count() == cards, "%d cards, %d rows - %s" % (cards, count(), " and ".join(said)))
        check(said == ["(%d, 0)" % cards, "(0, %d)" % cards] or said == ["(0, %d)" % cards, "(%d, 0)" % cards],
              "the second waits, finds the work done and does none of it")

        # A STORE THAT HOLDS EVERY CARD TWICE under a digest that matches.
        store.execute("INSERT INTO fragment_text SELECT * FROM fragment_text")
        store.db.commit()
        check(count() == 2 * cards, "a store filled twice: %d rows" % count())
        SEARCH.index(store)
        check(count() == cards, "is one row a card again at the next open: %d" % count())

        # WHAT GOES WRONG HALF-WAY LEAVES THE OLD INDEX, whole.
        real = SEARCH.FRAG.load_all

        def stops(*_args, **_kw):
            raise OSError("the disk went away")

        SEARCH.FRAG.load_all = stops
        try:
            SEARCH.index(store, force=True)
            raised = False
        except OSError:
            raised = True
        finally:
            SEARCH.FRAG.load_all = real
        check(raised and count() == cards and not store.db.in_transaction,
              "a build that stops half-way leaves the %d rows that were there: %d" % (cards, count()))

        import heron_ingest as INGEST
        INGEST.ensure_tables(store)
        store.db.execute("PRAGMA foreign_keys = OFF")
        for n in range(3):
            store.execute("INSERT INTO chunks (id, document_id, depth, ordinal, text, split_by, untrusted) "
                          "VALUES (?, 'DOC-X', 0, ?, 'supply air', 'length', 1)", ("DOC-X#%d" % n, n))
        store.db.commit()
        SEARCH.ensure_chunk_table(store)
        said = together("index_chunks")
        check(count("SELECT COUNT(*) FROM chunk_text") == 3 and said == ["3", "3"],
              "and a document's clauses the same way: 3 clauses, %d rows - %s"
              % (count("SELECT COUNT(*) FROM chunk_text"), " and ".join(said)))

        # AND A STORE WITH NOTHING NEW ASKS NOBODY FOR THE LOCK (issue #2181).
        import heron_embed as EMBED
        SEARCH.index(store)
        EMBED.index_chunks(store)
        # Opened again, as every lookup opens it: a connection that has just
        # added a table's column tries once more to add it.
        store.close()
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        writer = sqlite3.connect(store.path, timeout=30, isolation_level=None)
        writer.execute("BEGIN IMMEDIATE")
        store.db.execute("PRAGMA busy_timeout = 300")
        try:
            for what, look in (("heron_search.index", SEARCH.index),
                               ("heron_search.index_chunks", SEARCH.index_chunks),
                               ("heron_embed.index_chunks", EMBED.index_chunks)):
                try:
                    said = "answered %s" % (look(store),)
                except sqlite3.OperationalError as why:
                    said = str(why)
                check(said.startswith("answered"), "%s beside a writer: %s" % (what, said))
        finally:
            store.db.rollback()
            writer.execute("ROLLBACK")
            writer.close()
    finally:
        if store is not None:
            store.close()
        shutil.rmtree(home, ignore_errors=True)
        if was is None:
            os.environ.pop("HERON_KNOWLEDGE", None)
        else:
            os.environ["HERON_KNOWLEDGE"] = was


def main():
    home = tempfile.mkdtemp(prefix="heron-search-")
    os.environ["HERON_KNOWLEDGE"] = home

    import heron_scope as SCOPE
    import heron_search as SEARCH

    try:
        SCOPE.rebuild()
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            check(SEARCH.indexed_from(store) is None,
                  "a store nobody has indexed names no tree - an absent "
                  "answer, not agreement (D-52)")
            n, _ = SEARCH.index(store)
            check(n >= 2, "the scope indexes its fragments (%d)" % n)

            # WHOSE FRAGMENTS ARE IN THE STORE (FRAGMENT-ISSUES row 131). It
            # is ONE file for every checkout on the machine, so a rebuild
            # replaces what Heron knows with the opinion of whichever tree
            # asked last. index() knew both paths and recorded neither.
            import heron_fragment as FRAG
            here = os.path.abspath(FRAG.FRAGMENTS_DIR).replace(os.sep, "/")
            check(SEARCH.indexed_from(store) == here,
                  "and after indexing it names the tree it was built from")
            # IT RECORDS AND DOES NOT REFUSE. Whether a scope should be
            # per-worktree is the policy question row 131 leaves open, and a
            # library function that started refusing would settle it by
            # accident - so a second index from the same tree still works.
            again, _ = SEARCH.index(store, force=True)
            check(again == n and SEARCH.indexed_from(store) == here,
                  "a second rebuild is not refused - this names, it does not "
                  "gate")

            # A MISSING TABLE AND A BROKEN STORE ARE DIFFERENT ANSWERS. The
            # first is the normal case on a store written before this was
            # recorded; the second must NOT read as "no tree", which is the
            # plausible zero D-52 exists to stop and what
            # tools/check-narrow-errors.py refuses in one line.
            class _Raises(object):
                def __init__(self, exc):
                    self.exc = exc

                def execute(self, *a, **k):
                    raise self.exc

            check(SEARCH.indexed_from(_Raises(
                sqlite3.OperationalError("no such table: index_state"))) is None,
                  "a store with no such table names no tree, quietly")
            try:
                SEARCH.indexed_from(_Raises(
                    sqlite3.OperationalError("database disk image is malformed")))
                check(False, "a broken store must not answer quietly")
            except sqlite3.OperationalError:
                check(True, "and a store that is broken raises rather than "
                            "reading as no tree (D-52)")

            print()
            print("1. The common sentence costs one lookup")
            # "select all ducts" WAS THE FIRST HERE until 2026-12-03, when the
            # owner moved it off FRG-ELE-001 to the tool that really selects
            # (row 5b-1161, D-227). The claim is unchanged: a sentence a card
            # declares takes the identity route - so each of these is one the
            # card still declares.
            for said in ["select all the doors and windows", "how many ducts are there",
                         "highlight them on screen"]:
                a = SEARCH.ask(store, said)
                check(a.route == "identity",
                      "%r -> identity, no search run" % said)

            a = SEARCH.ask(store, "  HOW MANY DUCTS ARE THERE!!  ")
            check(a.route == "identity",
                  "case, spacing and punctuation do not make it a new question")

            print()
            print("2. Revit's own tokens are findable")
            a = SEARCH.ask(store, "OST_DuctCurves")
            check(a.fragment_id == "FRG-ELE-001",
                  "OST_DuctCurves finds the category filter - the token class "
                  "a meaning search handles worst")

            print()
            print("3. Only a PROVEN fragment runs without asking")
            # THE FIXTURE NOW SAYS WHAT IT MEANS. The claim below is that a
            # DRAFT fragment is OFFERED rather than run, and it needs a DRAFT
            # fragment to say it about. It used to get one BY ACCIDENT, from
            # whatever status FRG-ELE-001 happened to ship with - and on
            # 2026-09-13 that fragment was proved against a real model and
            # promoted, so the exact match autoran and this check failed
            # against a library that was correct. The store is a throwaway in
            # a temp directory, so this touches no fragment on disk, and both
            # claims below are unchanged.
            store.execute("UPDATE fragments SET status = 'DRAFT' "
                          "WHERE id = 'FRG-ELE-001'")
            store.db.commit()
            SEARCH.index(store)

            # D-249: A STATUS IS A LABEL. Until then a DRAFT matching exactly
            # was offered, not run; now it runs as a PROVEN one does, and the
            # padlocks, Ask to Keep and Revit's Undo are the safety.
            a = SEARCH.ask(store, "how many ducts are there")
            check(a.autorun,
                  "a DRAFT fragment matching exactly runs, as a PROVEN one does "
                  "(D-249)")
            check("DRAFT, so it may run without asking" in a.note,
                  "and it says its status in words")

            store.execute(
                "INSERT INTO fragments (id, capability, semantic_identity, kind,"
                " status, domain, risk, folder, revit) VALUES "
                "('FRG-QA-900','COUNT_THINGS','count the things','filter',"
                "'PROVEN','test','READ','x','2024')")
            store.db.commit()
            SEARCH.index(store)
            a = SEARCH.ask(store, "count the things")
            check(a.autorun, "a PROVEN fragment MAY run off an exact match")
            check(a.route == "identity", "and it took the one-lookup route")

            print()
            print("4. The cache remembers a wording, and counts it")
            odd = "gimme the ductwork innit"
            a = SEARCH.ask(store, odd)
            check(a.route in ("keywords", "nothing"),
                  "an unusual wording does not match an identity")

            SEARCH.remember(store, odd, "FRG-ELE-001", SEARCH.RAN)
            a = SEARCH.ask(store, odd)
            check(a.route == "cache", "after remembering, it takes the cache route")
            check(a.fragment_id == "FRG-ELE-001", "and returns what was learned")
            check(not a.autorun,
                  "a cached answer is a CANDIDATE - it never runs unasked")

            SEARCH.remember(store, odd, "FRG-ELE-001", SEARCH.RAN)
            _fid, hits = SEARCH.recall(store, odd)
            check(hits == 2, "and the hit count rises (%d)" % hits)

            print()
            print("  ..and a GUESS cannot be remembered at all (D-61)")
            for guess in ("keywords", "hybrid", "identity", "cache", None, ""):
                try:
                    SEARCH.remember(store, "another wording", "FRG-ELE-001",
                                    guess)
                    check(False, "%r was accepted as evidence" % (guess,))
                except SEARCH.NotEvidence:
                    pass
            check(SEARCH.recall(store, "another wording")[0] is None,
                  "none of the six non-evidence values wrote a row")

            print()
            print("  ..an EDITED fragment forgets its cached wordings")
            store.execute(
                "UPDATE utterances SET fingerprint = 'stale' "
                "WHERE utterance = ?", (SEARCH.normalise(odd),))
            store.db.commit()
            dropped = SEARCH.forget_stale(store)
            check(dropped >= 1, "forget_stale() dropped %d row(s)" % dropped)
            check(SEARCH.recall(store, odd)[0] is None,
                  "the wording confirmed against the old bytes is gone")

            SEARCH.remember(store, odd, "FRG-ELE-001", SEARCH.RAN)
            check(SEARCH.forget_stale(store) == 0,
                  "and a row written against the CURRENT bytes survives")

            print()
            print("  ..a cache never resurrects a fragment that has gone")
            store.execute("DELETE FROM fragments WHERE id = 'FRG-ELE-001'")
            store.db.commit()
            fid, _ = SEARCH.recall(store, odd)
            check(fid is None, "the cached id is dropped, not returned dangling")
            SCOPE.rebuild()
            SEARCH.index(store)

            print()
            print("4b. A retired card claims no sentence")
            # A DEPRECATED card is kept so its record survives, and its words
            # moved to the card it was merged into. Left in the identity table
            # they would clash with the successor's copy and make the phrase
            # `__ambiguous__` - the moved sentence would then reach NEITHER card
            # by its exact words. Asked of the real library, so it holds for
            # every merge from now on, not only the first one.
            retired_cards = [f for f in FRAG.load_all()[0].values()
                             if f.status in SEARCH.RETIRED_FRAGMENTS]
            retired_ids = set(f.id for f in retired_cards)
            claimed = set(r["fragment_id"] for r in store.execute(
                "SELECT fragment_id FROM identities").fetchall())
            check(not (claimed & retired_ids),
                  "no exact phrasing answers to a retired card (%d retired)"
                  % len(retired_ids))
            moved = 0
            for card in retired_cards:
                for said in card.utterances():
                    fid, _status = SEARCH.short_circuit(store, said)
                    if fid is None:
                        continue
                    moved += 1
                    check(fid not in retired_ids,
                          "%r reaches %s, not the retired %s"
                          % (said, fid, card.id))
            if retired_cards:
                check(moved > 0,
                      "and the sentences a merge moved reach their successor "
                      "by identity (%d)" % moved)

            # 4c. NOR IS ONE SHOWN AS A CANDIDATE by the words-only route
            # (2026-11-01). The ranked lookup filters retired cards through
            # its eligible set; ask() printed them, so a merged card's own
            # words showed it ahead of the card that answers now. Asked with
            # each retired card's identity - the sentence most likely to
            # find it - which none of them claims by identity (above), so it
            # reaches the words route.
            shown_retired = []
            asked_live = 0
            for card in retired_cards:
                said = card.semantic_identity or ""
                if not said:
                    continue
                answer = SEARCH.ask(store, said)
                if answer.route != "keywords":
                    continue
                asked_live += 1
                for row in answer.candidates:
                    if row["id"] in retired_ids:
                        shown_retired.append((said, row["id"]))
                live_matches = [r for r in SEARCH.keywords(store, said, 200)
                                if r["id"] not in retired_ids]
                if len(answer.candidates) < min(5, len(live_matches)):
                    shown_retired.append((said, "only %d shown"
                                          % len(answer.candidates)))
            if retired_cards:
                check(asked_live > 0 and not shown_retired,
                      "4c. the words-only route shows no retired card as a "
                      "candidate, and still fills its five (%d asked)%s"
                      % (asked_live, "" if not shown_retired
                         else ": %r" % shown_retired[:3]))

            print()
            print("5. Two fragments claiming one sentence is a MISS")
            store.execute(
                "INSERT OR REPLACE INTO fragments (id, capability, "
                "semantic_identity, kind, status, domain, risk, folder, revit) "
                "VALUES ('FRG-QA-901','ALSO_COUNT_DUCTS','how many ducts are there',"
                "'filter','PROVEN','test','READ','x','2024')")
            store.db.commit()
            SEARCH.index(store)
            a = SEARCH.ask(store, "how many ducts are there")
            check(a.route != "identity",
                  "an ambiguous sentence does not take the short circuit")
            check(not a.autorun,
                  "and above all it does NOT run one of them on a guess")

            print()
            print("6. Keyword search does the ordinary work")
            SEARCH.index(store)
            hits = SEARCH.keywords(store, "level")
            check(len(hits) >= 1, "a plain word finds candidates (%d)" % len(hits))

            a = SEARCH.ask(store, "which pipes are on level 2?")
            check(a.route == "keywords",
                  "a sentence nobody declared falls through to ranked search")
            check(a.candidates, "and it returns candidates rather than one guess")

            print()
            print("  ..punctuation is a question, not a syntax error")
            for typed in ["300x300 duct?", "what about *this*", "level-2 pipes",
                          '"quoted" thing', "a - b"]:
                broke = False
                try:
                    SEARCH.ask(store, typed)
                except Exception as exc:
                    broke = True
                    print("        %s -> %s" % (typed, exc))
                check(not broke, "%r does not blow up the query" % typed)

            print()
            print("7. The limit of this layer, asserted rather than hidden")
            a = SEARCH.ask(store, "stop the air blowing in the wrong direction")
            check(a.route in ("keywords", "nothing"),
                  "words no fragment uses do not reach an identity match")
            check(not a.autorun,
                  "and nothing runs on a weak match - that is Step 10's job")
            print()
            print("8. Asking a question does not rewrite what Heron knows")
            # ROW 136. `heron_brain._Open` calls SEARCH.index() on EVERY
            # lookup, and this function opened with DELETE FROM identities -
            # against a store that is ONE file for every checkout on the
            # machine. So a question asked from one tree silently replaced what
            # Heron knew with that tree's opinion. Measured 2026-09-19: six
            # declared phrases confirmed present BY NAME, and gone after a
            # single lookup from a tree that did not declare them.
            #
            # THE SECOND TREE IS STOOD IN FOR BY A ROW NO FRAGMENT DECLARES,
            # because that is precisely what one looks like from in here: a
            # phrase in the table that this tree's own files cannot account
            # for. A second worktree cannot be built inside a test; this is the
            # exact thing that was destroyed, and it is destroyed the same way.
            store.execute(
                "INSERT OR REPLACE INTO identities (phrase, fragment_id) "
                "VALUES ('a phrase another tree declared', 'FRG-ELE-001')")
            store.db.commit()

            SEARCH.index(store)
            check(store.execute(
                      "SELECT fragment_id FROM identities WHERE phrase = "
                      "'a phrase another tree declared'").fetchone() is not None,
                  "indexing again with nothing changed leaves another tree's "
                  "declaration STANDING - on the old code that row was gone, "
                  "and that is row 136 in one line")

            os.utime(os.path.join(ROOT, "brain", "fragments",
                                  "set-selection", "fragment.yaml"), None)
            SEARCH.index(store)
            check(store.execute(
                      "SELECT fragment_id FROM identities WHERE phrase = "
                      "'a phrase another tree declared'").fetchone() is not None,
                  "and touching a file without changing a character still "
                  "changes nothing - hashed like heron_embed, not timed, "
                  "because a checkout moves every mtime it touches")

            # AND THE OTHER HALF, or this is a skip that never stops skipping.
            # A REAL change must still rebuild, and rebuilding correctly DROPS
            # the row above - a tree's own files replacing the table is what
            # indexing IS. Merging is what makes a declaration durable; this
            # only stops a reader destroying one on its way past.
            store.execute("UPDATE fragments SET domain = domain || ' changed' "
                          "WHERE id = 'FRG-ELE-001'")
            store.db.commit()
            SEARCH.index(store)
            check(store.execute(
                      "SELECT fragment_id FROM identities WHERE phrase = "
                      "'a phrase another tree declared'").fetchone() is None,
                  "a REAL change rebuilds, so the skip is a skip and not a "
                  "stop - D-30: it has to find nothing when there is nothing")

            written, skipped = SEARCH.index(store, force=True)
            check(written >= 2 and skipped == 0,
                  "and force=True rebuilds whatever the digest says, matching "
                  "heron_embed.index(store, force=True) - %d written" % written)

            # AND A SKIP MUST REPORT ITSELF AS A SKIP. `heron_index._counts`
            # reads a bare number as "(written, 0)", so while this returned a
            # scalar every no-op call claimed it had rewritten the whole
            # library - next to a vector index correctly reporting nothing.
            # Found by review on PR #198.
            written, skipped = SEARCH.index(store)
            check(written == 0 and skipped >= 2,
                  "a skip reports (0, rows) and never counts itself as work")

        finally:
            store.close()
    finally:
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)

    one_row_a_card()

    # ---- ROW 127: a PERMISSION may not be read from the cache alone --------
    #
    # `short_circuit` reads a fragment's status out of the INDEX, and
    # heron_lookup turns it into "so it may run without asking". On 2026-09-19
    # it said exactly that about a fragment demoted to DRAFT the same morning,
    # and closed the same reply with a total derived live from disk that
    # disagreed. The file is the authority; the index is a cache.
    print()
    print("ROW 127 - the index is a cache, the file is the authority")
    room = tempfile.mkdtemp(prefix="heron-disk-status-")
    try:
        def fragment(folder, fid, status):
            here = os.path.join(room, folder)
            os.makedirs(here)
            io.open(os.path.join(here, "fragment.yaml"), "w",
                    encoding="utf-8").write(
                        u"heron-status: %s\nid: %s\ncapability: X\n"
                        u"contract:\n  needs:\n    - name: id\n" % (status, fid))

        fragment("proved", "FRG-TEST-001", "PROVEN")
        fragment("drafted", "FRG-TEST-002", "DRAFT")
        fragment("retired", "FRG-TEST-003", "DEPRECATED")

        check(SEARCH.disk_status("FRG-TEST-001", room) == "PROVEN",
              "the status is read from the fragment's own file")
        check(SEARCH.disk_status("FRG-TEST-002", room) == "DRAFT",
              "for each one separately")
        check(SEARCH.disk_status("FRG-TEST-999", room) is None,
              "and an id no file carries reads as None, never as a status")

        # `id:` ALSO APPEARS INDENTED INSIDE A CONTRACT on real fragments, and
        # taking the first match anywhere would read a need's name as the
        # fragment's own id.
        check(SEARCH.disk_status("id", room) is None,
              "a need called `id` inside the contract is not read as the "
              "fragment's id - the parse is TOP LEVEL only")

        allowed, told = SEARCH.may_run_unasked("FRG-TEST-001", "PROVEN", room)
        check(allowed and "may run without asking" in told,
              "index and file agreeing on PROVEN still grants, unchanged")

        # ROW 127's CASE, AS D-249 LEAVES IT: the index still lists a card its
        # own file has retired.
        allowed, told = SEARCH.may_run_unasked("FRG-TEST-003", "PROVEN", room)
        check(not allowed, "a PROVEN in the index does NOT grant when the file "
                           "says DEPRECATED")
        check("the index says PROVEN while the fragment's own file says "
              "DEPRECATED" in told,
              "and the refusal names BOTH, so a reader can see which is stale")
        check("re-index" in told, "and says how to clear it")

        # D-248 AND D-249: a fixed tool in the local tools folder is DRAFT
        # while the index, built from main, still says PROVEN. Both are live,
        # and a status is a label, so it runs.
        allowed, told = SEARCH.may_run_unasked("FRG-TEST-002", "PROVEN", room)
        check(allowed, "PROVEN in the index and DRAFT on disk - both live - "
                       "grants (D-249)")

        # ABSENCE IS A LEGITIMATE STATE, NOT EVIDENCE OF STALENESS. A store
        # can be indexed from another root, or hold rows that never had a file
        # - this suite's own FRG-QA-900 has `folder='x'` and no file anywhere.
        # Row 127's defect is the two sources answering DIFFERENTLY, and a
        # rule that punished absence to catch it would change behaviour far
        # beyond the defect. That rule was written first and removed.
        allowed, told = SEARCH.may_run_unasked("FRG-TEST-999", "PROVEN", room)
        check(allowed and "may run without asking" in told,
              "an id with no file behaves exactly as before - absence is not "
              "disagreement")

        allowed, told = SEARCH.may_run_unasked("FRG-TEST-002", "DRAFT", room)
        check(allowed and "may run without asking" in told,
              "and when both agree it is DRAFT, it runs (D-249)")

        allowed, told = SEARCH.may_run_unasked("FRG-TEST-003", "DEPRECATED",
                                               room)
        check(not allowed and "retired" in told,
              "a retired card is never run unasked, and says why")

        # THE WHOLE SAFETY ARGUMENT: no arrangement makes this grant something
        # the old code refused.
        every = [("FRG-TEST-001", "PROVEN"), ("FRG-TEST-001", "DRAFT"),
                 ("FRG-TEST-002", "PROVEN"), ("FRG-TEST-002", "DRAFT"),
                 ("FRG-TEST-003", "PROVEN"), ("FRG-TEST-003", "DEPRECATED"),
                 ("FRG-TEST-999", "PROVEN"), ("FRG-TEST-999", "DRAFT")]
        widened = [pair for pair in every
                   if SEARCH.may_run_unasked(pair[0], pair[1], room)[0]
                   and pair[1] not in SEARCH.RUNNABLE_UNASKED]
        check(not widened,
              "across every combination it never grants where the index alone "
              "would not have - it can only ever WITHHOLD")

        # And it is cheap enough to sit in a lookup - see the docstring.
        import time
        start = time.time()
        for _ in range(50):
            SEARCH.disk_status("FRG-TEST-001", room)
        warm = (time.time() - start) / 50.0
        check(warm < 0.05,
              "a warm read costs %.4fs, so a lookup can afford to ask" % warm)
    finally:
        shutil.rmtree(room, ignore_errors=True)

    print()
    print("A flag this tool does not have is refused, not searched for")
    # ROW 5b-112. main() joins EVERY argument into the sentence it asks, so a
    # flag went into the question and its miss was reported as a result.
    # Measured before the fix:
    #
    #   heron_search.py "how thick is duct insulation" --top 5
    #     -> Asked:  how thick is duct insulation --top 5        exit 0
    #
    # That is word for word the reason heron_retrieve.main gives for refusing
    # unknown flags by name, written down in that file since 2026-08-30.
    #
    # A REAL STORE IS ARRANGED FIRST, and the reason is worth the four lines:
    # the first version of this ran after HERON_KNOWLEDGE had been popped, so
    # it went red with a ValueError out of open_scope and proved nothing about
    # the flag. A check that CRASHES is not a check that fails - heron-ship
    # section 2a.
    typo_home = tempfile.mkdtemp(prefix="heron-search-typo-")
    was = os.environ.get("HERON_KNOWLEDGE")
    os.environ["HERON_KNOWLEDGE"] = typo_home
    try:
        SCOPE.rebuild()
        said = io.StringIO()
        try:
            import contextlib
            with contextlib.redirect_stdout(said):
                code = SEARCH.main(["how thick is duct insulation",
                                    "--top", "5"])
        except BaseException as raised:      # noqa: BLE001 - that IS the check
            code = None
            check(False, "an unknown flag is refused rather than raising %s"
                         % type(raised).__name__)
        if code is not None:
            spoke = said.getvalue()
            check(code == 2, "an unknown flag exits 2 rather than answering")
            check("duct insulation --top" not in spoke,
                  "and it never becomes part of the question that is asked")
            check("not a flag this tool has" in spoke and "--top" in spoke,
                  "it is refused in the house words, the ones heron_retrieve "
                  "has used since 2026-08-30")
            check("indexed in the global scope" not in spoke,
                  "and the store is never opened - a typo costs nothing")
    finally:
        shutil.rmtree(typo_home, ignore_errors=True)
        if was is None:
            os.environ.pop("HERON_KNOWLEDGE", None)
        else:
            os.environ["HERON_KNOWLEDGE"] = was
    print()

    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1

    print("PASSED - the common sentence costs one lookup, a card still in the")
    print("library (any status but retired) runs off it, and an ambiguous sentence is a miss.")
    print("It says NOTHING about meaning: ask in words no fragment contains")
    print("and this layer correctly finds nothing. Step 10 is that.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
