# Heron-Agent:  HERON-RAG-LIB-001
# Heron-Step:   8
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Step 8 - one knowledge store per scope, as one file each.

    python tests/test_scope_store.py

Runs anywhere. No Revit, no Windows - SQLite is in the standard library.

WHAT IT PROVES
  1. A cross-scope query is impossible to WRITE, not merely absent.
  2. Deleting one project's store leaves every other scope untouched.
  3. The stores are DERIVED - delete them all and a rebuild puts them back.
  4. The scope is resolved from facts, and an unidentified project is REFUSED
     rather than guessed at.
  5. A card changed on disk reaches its row without a rebuild - only that
     card's row, never a row somebody else wrote, and never from a linked
     worktree into the one shared store (FRAGMENT-ISSUES 5b-249, row 131).
     A card caught mid-checkout is looked at again, and two chats racing a
     fast-forward leave the row at the card on disk.
  6. Where the store and the cards on disk part company - a card with no
     row, a row with no card - it is named, from the walk refresh() took,
     with no file opened (FRAGMENT-ISSUES 5b-233, 5b-271).
  7. The SHARED store gains a card the main checkout gains and loses one it
     loses (5b-406) - from main on branch main only, never a worktree's card,
     never a planted row, never in a private store.
  8. Opening a store to read it writes nothing - not even the meta rows it
     re-wrote on every open until 2026-10-17, which moved the file's md5 on
     every lookup with no row changed (FRAGMENT-ISSUES row 116).
  9. One project key, one store (PROPOSALS F14, 2026-11-15): 'Tower B',
     'Tower/B' and 'Tower-B' are three files, the same key is the same
     file, the other scopes keep their names, a store named the old way is
     reported and left byte for byte, and only --move-project-store moves
     it - a backup first.
 11. A store's folder and the labels' folder are made without looking first
     (row 5b-1520): a look that sees no folder another chat then makes is
     not a FileExistsError; and three processes started together on one
     empty folder each make a cold lookup, open a project store and keep its
     label - a "database is locked" among them is named, with its call.

 12. Two versions of the Heron plugin installed at once (row 5b-2082, D-223):
     the newest version's cards build the SHARED store, and an older version
     still open writes nothing - its rebuild is refused in words that say
     so. A folder not named for a version, a half-written newer one and a
     private store are left as they were; 0.10.0 is newer than 0.9.0.

WHAT IT DOES NOT PROVE. That any of this is wired to a real Revit document. The
resolver is handed the same facts the bridge would report; nothing here has
asked a live model what is open.
"""

import io
import os
import sqlite3
import shutil
import subprocess
import sys
import tempfile
import threading
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
import heron_tools as SERVER_TOOLS                          # noqa: E402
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


# Declared cases are required for a fragment to validate, since 2026-09-07. The
# fixture carries them rather than being exempted: a fixture that skips a rule is
# a fixture that has stopped testing it.
CASES = (
    u"positive:\n"
    u"  - given: two ducts in the set\n"
    u"    expect: both reported, named\n"
    u"negative:\n"
    u"  - given: a set containing none of what it reports\n"
    u"    expect: zero reported, in words, and no error\n"
)


def write_valid_fragment(folder):
    """A fragment that passes validation, written at `folder`.

    Built, not copied - see the note at the call site. Kept minimal on purpose:
    every key here is one heron_fragment.validate() actually requires, so if that
    gate gains a rule this fixture fails and says so, rather than drifting.
    """
    import yaml

    data = {
        "heron-agent": "HERON-RAG-LIB-001",
        "heron-step": 8,
        "heron-status": "DRAFT",
        "heron-since": "0.1.0",
        "heron-layer": "brain",
        "id": "FRG-ELE-001",
        "semantic-identity": "a test fragment",
        "kind": "filter",
        "domain": "test",
        "capability": "DO_A_TEST_THING",
        "version": 1,
        "source": "OFFICIAL",
        "risk": "READ",
        "purpose": "Exists to be indexed.",
        "contract": {
            "needs": [{"name": "doc", "type": "Document"}],
            "provides": [{"name": "elements", "type": "IList<Element>",
                          "role": "result"}],
        },
        "revit": ["2020", "2024"],
        "runtime": ["net472", "net48"],
        "utterances": ["do the test thing"],
    }

    os.makedirs(os.path.join(folder, "impl", "any"))
    os.makedirs(os.path.join(folder, "tests"))
    io.open(os.path.join(folder, "fragment.yaml"), "w", encoding="utf-8").write(
        yaml.safe_dump(data, default_flow_style=False, sort_keys=False))
    io.open(os.path.join(folder, "impl", "any", "fragment.cs"), "w",
            encoding="utf-8").write(u"// code\n")
    io.open(os.path.join(folder, "tests", "cases.yaml"), "w",
            encoding="utf-8").write(CASES)
    return folder


def _rewrite_card(path, old, new):
    """Replace `old` with `new` in a card, and MOVE ITS MARK for certain.

    A rewrite inside the same clock tick can leave mtime where it was, and the
    same length leaves the size - the one-second .pyc trap heron-ship records,
    in another place. The mark is pushed on by a second so this suite tests
    the refresh, not the filesystem's clock.
    """
    text = io.open(path, encoding="utf-8").read()
    io.open(path, "w", encoding="utf-8").write(text.replace(old, new))
    st = os.stat(path)
    os.utime(path, ns=(st.st_atime_ns, st.st_mtime_ns + 10 ** 9))


def _row(S, fid, field):
    store = S.open_scope(S.GLOBAL)
    try:
        for r in store.fragments():
            if r["id"] == fid:
                return r[field]
        return None
    finally:
        store.close()


def refreshing(S, F):
    """FRAGMENT-ISSUES row 5b-249: a card changed on disk reaches its row.

    The search reads a card's purpose from the FILE and its identity, status,
    capability, domain and risk from the store's ROW, and only rebuild() wrote
    rows - so a merged identity change was searched under the old identity
    until somebody rebuilt by hand. Every name below is asked for with
    getattr first, so the code before the fix FAILS here rather than raising
    (heron-ship 2a).
    """
    print()
    print("5. A card changed on disk reaches its row, without a rebuild")
    refresh = getattr(S, "refresh", None)
    refreshes_from = getattr(S, "refreshes_from", None)
    check(callable(refresh), "heron_scope has a refresh() at all")
    check(callable(refreshes_from),
          "and a refreshes_from() that says whose cards it reads")
    if not callable(refresh):
        refresh = lambda store, root=None: []          # noqa: E731
    if not callable(refreshes_from):
        refreshes_from = lambda root=None: "missing"   # noqa: E731
    seen_key = getattr(S, "CARDS_SEEN", "cards_seen:")

    work = tempfile.mkdtemp(prefix="heron-refresh-")
    was_fragments_dir = F.FRAGMENTS_DIR
    # AS IF ASKED FROM THE MAIN CHECKOUT ON MAIN - where the owner runs this
    # suite. From a worktree the branch alone already stops the shared
    # store's adds and removals, and would hide a private store that was
    # being treated as shared (row 5b-406).
    real_branch = getattr(S, "on_main_branch", None)
    S.on_main_branch = lambda root=None: True
    try:
        card = os.path.join(write_valid_fragment(
            os.path.join(work, "do-a-test-thing")), "fragment.yaml")
        F.FRAGMENTS_DIR = work
        S.rebuild()
        check(_row(S, "FRG-ELE-001", "semantic_identity") == "a test fragment",
              "the rebuilt row carries the card's identity")

        # THE DEFECT, as a merge delivers it: the card changes, the store does
        # not get rebuilt. DEPRECATED rather than PROVEN because a PROVEN card
        # needs a proof to validate, and one that does not validate keeps its
        # old row on purpose - which is not what this check is about.
        _rewrite_card(card, "a test fragment", "a renamed test fragment")
        _rewrite_card(card, "heron-status: DRAFT", "heron-status: DEPRECATED")
        check(F.validate(F.load(os.path.dirname(card))) == [],
              "the edited card still validates, so a red below is the refresh")
        store = S.open_scope(S.GLOBAL)
        try:
            got = refresh(store)
        finally:
            store.close()
        check(got == ["FRG-ELE-001"],
              "refresh() names the one row it rewrote (%r)" % (got,))
        check(_row(S, "FRG-ELE-001", "semantic_identity")
              == "a renamed test fragment",
              "the row now carries the NEW identity (%r)"
              % _row(S, "FRG-ELE-001", "semantic_identity"))
        check(_row(S, "FRG-ELE-001", "status") == "DEPRECATED",
              "and the new status")

        # NOTHING MOVED ON DISK, SO NOTHING IS READ OR WRITTEN - and a row
        # somebody else wrote is theirs. A suite plants a DRAFT row in a
        # throwaway store; a session proving an unmerged card puts one row in
        # the shared store. Rewriting either would undo a deliberate write.
        store = S.open_scope(S.GLOBAL)
        try:
            store.execute("UPDATE fragments SET status = 'PLANTED' "
                          "WHERE id = 'FRG-ELE-001'")
            store.db.commit()
            got = refresh(store)
        finally:
            store.close()
        check(got == [], "a card that has not changed is not read (%r)"
              % (got,))
        check(_row(S, "FRG-ELE-001", "status") == "PLANTED",
              "and a row somebody else wrote is left as they wrote it")

        # A CHECKOUT SEEING THE LIBRARY FOR THE FIRST TIME - a new chat in a
        # new worktree - has no marks of its own. It reads each card's bytes
        # and finds the row was made from exactly those, so it neither parses
        # the library nor undoes the plant above.
        store = S.open_scope(S.GLOBAL)
        try:
            store.execute("DELETE FROM meta WHERE key LIKE ?",
                          (seen_key + "%",))
            store.db.commit()
            got = refresh(store)
        finally:
            store.close()
        check(got == [] and _row(S, "FRG-ELE-001", "status") == "PLANTED",
              "a checkout with no marks of its own trusts a row made from the "
              "same bytes (%r)" % (got,))

        # A NEW CARD IS NOT ADDED TO A PRIVATE STORE. That is rebuild()'s job
        # there: adding would fill a store a suite built with a subset on
        # purpose. The SHARED store adds one from the main checkout - see
        # following_main() below (row 5b-406).
        other = write_valid_fragment(os.path.join(work, "do-another-thing"))
        _rewrite_card(os.path.join(other, "fragment.yaml"),
                      "FRG-ELE-001", "FRG-ELE-002")
        _rewrite_card(os.path.join(other, "fragment.yaml"),
                      "DO_A_TEST_THING", "DO_ANOTHER_THING")
        check(F.validate(F.load(other)) == [],
              "the new card validates, so it is left out for being NEW")
        store = S.open_scope(S.GLOBAL)
        try:
            refresh(store)
            ids = sorted(r["id"] for r in store.fragments())
        finally:
            store.close()
        check(ids == ["FRG-ELE-001"],
              "a card the store does not hold is not added (%s)"
              % ", ".join(ids))

        # A CARD CAUGHT HALF-SAVED KEEPS THE ROW IT HAD (D-48).
        io.open(card, "w", encoding="utf-8").write(u"id: [unclosed\n")
        st = os.stat(card)
        os.utime(card, ns=(st.st_atime_ns, st.st_mtime_ns + 10 ** 9))
        store = S.open_scope(S.GLOBAL)
        try:
            got = refresh(store)
        finally:
            store.close()
        check(got == [] and _row(S, "FRG-ELE-001", "semantic_identity")
              == "a renamed test fragment",
              "a card that will not load keeps its row, not loses it")

        # A CARD THAT COULD NOT BE READ IS TRIED AGAIN - a Windows lock, an
        # updater holding the file. Its mark must not be recorded as looked at,
        # or the lookup after the lock clears sees nothing to do (review on
        # PR #353). The read is made to fail once, from inside.
        shutil.rmtree(os.path.dirname(card))
        write_valid_fragment(os.path.dirname(card))
        _rewrite_card(card, "a test fragment", "a locked-out rename")
        real_card = getattr(S, "_card", None)
        if callable(real_card):
            S._card = lambda folder, name: None
        store = S.open_scope(S.GLOBAL)
        try:
            first = refresh(store)
        finally:
            store.close()
            if callable(real_card):
                S._card = real_card
        store = S.open_scope(S.GLOBAL)
        try:
            second = refresh(store)
        finally:
            store.close()
        check(first == [] and second == ["FRG-ELE-001"]
              and _row(S, "FRG-ELE-001", "semantic_identity")
              == "a locked-out rename",
              "a card that could not be read is read again next time "
              "(%r then %r)" % (first, second))

        # A CARD CAUGHT MID-CHECKOUT IS TRIED AGAIN: fragment.yaml written,
        # tests/cases.yaml not yet. It parses and does not validate, and the
        # file that finishes it does not move fragment.yaml's mark - so a card
        # marked as looked at there was never looked at again (second review
        # on PR #353).
        cases = os.path.join(os.path.dirname(card), "tests", "cases.yaml")
        os.remove(cases)
        _rewrite_card(card, "a locked-out rename", "a rename mid-checkout")
        check(F.validate(F.load(os.path.dirname(card))) != [],
              "a card without its cases does not validate")
        store = S.open_scope(S.GLOBAL)
        try:
            first = refresh(store)
            io.open(cases, "w", encoding="utf-8").write(CASES)
            second = refresh(store)
        finally:
            store.close()
        check(first == [] and second == ["FRG-ELE-001"]
              and _row(S, "FRG-ELE-001", "semantic_identity")
              == "a rename mid-checkout",
              "a card that did not validate is looked at again once it does, "
              "though fragment.yaml did not move (%r then %r)"
              % (first, second))

        # BUT A NEW CARD THAT DOES NOT VALIDATE IS STILL MARKED. It is never
        # added here, so looking again gains nothing, and leaving it unmarked
        # would parse it on every lookup until a rebuild.
        fresh = write_valid_fragment(os.path.join(work, "do-a-broken-new-one"))
        _rewrite_card(os.path.join(fresh, "fragment.yaml"),
                      "FRG-ELE-001", "FRG-ELE-003")
        os.remove(os.path.join(fresh, "tests", "cases.yaml"))
        loaded = []
        real_load = F.load

        def counting_load(folder, *args, **kwargs):
            loaded.append(os.path.basename(folder))
            return real_load(folder, *args, **kwargs)

        store = S.open_scope(S.GLOBAL)
        try:
            refresh(store)
            F.load = counting_load
            refresh(store)
        finally:
            F.load = real_load
            store.close()
        check("do-a-broken-new-one" not in loaded,
              "a NEW card that does not validate is parsed once, not on every "
              "lookup (parsed again: %s)" % (", ".join(loaded) or "nothing"))

        # A NEW WAY OF MAKING A ROW makes every record of the old way void:
        # ROW_FORMAT, as heron_search's INDEX_FORMAT (review on PR #353).
        store = S.open_scope(S.GLOBAL)
        was_format = getattr(S, "ROW_FORMAT", None)
        try:
            store.execute("UPDATE fragments SET domain = 'OLD-DERIVATION' "
                          "WHERE id = 'FRG-ELE-001'")
            store.db.commit()
            untouched = refresh(store)
            if was_format is not None:
                S.ROW_FORMAT = was_format + 1
            got = refresh(store)
        finally:
            if was_format is not None:
                S.ROW_FORMAT = was_format
            store.close()
        check(untouched == [] and got == ["FRG-ELE-001"]
              and _row(S, "FRG-ELE-001", "domain") == "test",
              "a row made by an older ROW_FORMAT is compared again (%r then "
              "%r)" % (untouched, got))

        # A STORE THAT CANNOT SAY WHAT ITS ROWS WERE MADE FROM - one written
        # before this existed - compares every card once: an absent record is
        # not a clean one (D-52).
        shutil.rmtree(os.path.dirname(card))
        write_valid_fragment(os.path.dirname(card))
        store = S.open_scope(S.GLOBAL)
        try:
            store.execute("DELETE FROM meta WHERE key LIKE ? OR key = ?",
                          (seen_key + "%", getattr(S, "ROWS_FROM", "rows_from")))
            store.execute("UPDATE fragments SET capability = 'STALE' "
                          "WHERE id = 'FRG-ELE-001'")
            store.db.commit()
            got = refresh(store)
        finally:
            store.close()
        check(got == ["FRG-ELE-001"]
              and _row(S, "FRG-ELE-001", "capability") == "DO_A_TEST_THING",
              "a store with no record of what it saw is compared in full")

        # AND A PRIVATE STORE NEVER LOSES A ROW EITHER, though the card it was
        # made from is gone: a suite's store is the suite's (row 5b-406).
        S.rebuild()
        held_before = _row(S, "FRG-ELE-002", "id")
        shutil.rmtree(other)
        store = S.open_scope(S.GLOBAL)
        try:
            got = refresh(store)
        finally:
            store.close()
        check(held_before == "FRG-ELE-002"
              and _row(S, "FRG-ELE-002", "id") == "FRG-ELE-002",
              "a PRIVATE store keeps a row whose card folder has gone (%r)"
              % (got,))

        racing_a_fast_forward(S, F, refresh, card)
    finally:
        F.FRAGMENTS_DIR = was_fragments_dir
        if real_branch is None:
            del S.on_main_branch
        else:
            S.on_main_branch = real_branch
        shutil.rmtree(work, ignore_errors=True)

    print()
    print("  ..and the SHARED store follows the main checkout's cards, never "
          "a worktree's (row 131)")
    saved = {k: os.environ.get(k) for k in ("APPDATA", "HERON_KNOWLEDGE", "HERON_DATA")}
    fake = tempfile.mkdtemp(prefix="heron-trees-")
    try:
        # A MAIN CHECKOUT AND ONE WORKTREE, laid out as git lays them out: the
        # main checkout's .git is a folder, the worktree's is a one-line file
        # naming its folder under it, and that folder's `commondir` leads back.
        # Both hold a full card, as a real checkout does.
        main_tree = os.path.join(fake, "main")
        worktree = os.path.join(fake, "wt")
        installed = os.path.join(fake, "installed")
        pointer = os.path.join(main_tree, ".git", "worktrees", "wt")
        os.makedirs(pointer)
        io.open(os.path.join(pointer, "commondir"), "w",
                encoding="utf-8").write(u"../..\n")
        # ON BRANCH MAIN, as git writes it. refresh() reads the main
        # checkout's branch since 2026-10-21 (heron_scope.builds_from, rows
        # 136 and 5b-404), and a checkout with no HEAD is on no branch.
        io.open(os.path.join(main_tree, ".git", "HEAD"), "w",
                encoding="utf-8").write(u"ref: refs/heads/main\n")
        os.makedirs(os.path.join(installed, "brain", "fragments"))
        main_cards = os.path.join(main_tree, "brain", "fragments")
        wt_cards = os.path.join(worktree, "brain", "fragments")
        wt_card = os.path.join(write_valid_fragment(
            os.path.join(wt_cards, "do-a-test-thing")), "fragment.yaml")
        main_card = os.path.join(write_valid_fragment(
            os.path.join(main_cards, "do-a-test-thing")), "fragment.yaml")
        shutil.copyfile(wt_card, main_card)
        io.open(os.path.join(worktree, ".git"), "w", encoding="utf-8").write(
            u"gitdir: %s\n" % pointer.replace(os.sep, "/"))
        lost = os.path.join(fake, "lost")
        os.makedirs(lost)
        io.open(os.path.join(lost, ".git"), "w", encoding="utf-8").write(
            u"gitdir: nowhere/.git/worktrees/lost\n")

        def same(a, b):
            return bool(a) and bool(b) and \
                os.path.normcase(os.path.abspath(a)) == \
                os.path.normcase(os.path.abspath(b))

        os.environ["HERON_KNOWLEDGE"] = os.path.join(fake, "private")
        got = refreshes_from(worktree)
        check(got is not None and same(got[0], F.FRAGMENTS_DIR)
              and got[1] is None,
              "a store HERON_KNOWLEDGE points at is private: this checkout's "
              "own cards (%r)" % (got,))

        # THE SHARED STORE: knowledge_dir() is the Heron/knowledge folder
        # under %APPDATA%.
        os.environ.pop("HERON_KNOWLEDGE", None)
        os.environ["APPDATA"] = os.path.join(fake, "appdata")
        # D-135: the shared store is HERON_DATA's (the Windows profile's
        # on the owner's PC), so it is planted where this case expects it.
        os.environ["HERON_DATA"] = os.path.join(fake, "appdata", "Heron")
        got = refreshes_from(worktree)
        check(got is not None and same(got[0], main_cards)
              and same(got[1], main_tree),
              "the SHARED store, asked from a worktree, is refreshed from the "
              "MAIN checkout's cards (%r)" % (got,))
        got = refreshes_from(main_tree)
        check(got is not None and same(got[0], main_cards),
              "and asked from the main checkout, from its own")
        got = refreshes_from(installed)
        check(got is not None and same(got[1], installed),
              "an installed Heron, which has no .git at all, uses its own")

        # A DEVELOPER'S PC - D-167, amended 2026-11-16: "for me only it will
        # from the project". On 2026-11-16 an installed Heron rebuilt the
        # shared store from its own cards beside the owner's checkout (OA2).
        note = os.path.join(os.environ["HERON_DATA"], S.DEVELOPER_NOTE)
        check(S.record_developer_checkout(installed) is None
              and not os.path.exists(note),
              "an installed Heron never leaves the developer note")
        check(same(S.record_developer_checkout(worktree), main_tree)
              and same(S.developer_checkout(), main_tree),
              "a chat from a worktree leaves it, naming the MAIN checkout")
        got = refreshes_from(installed)
        check(got is not None and same(got[0], main_cards)
              and same(got[1], main_tree),
              "and with it an installed Heron follows that checkout's cards, "
              "as a worktree does - never its own (%r)" % (got,))
        check(same(S.steps_aside_for(installed), main_tree)
              and S.steps_aside_for(worktree) is None
              and S.steps_aside_for(main_tree) is None,
              "  it steps aside; a checkout or a worktree never does")
        check(S.rebuild_refusal(installed) is not None,
              "  and it may not rebuild the shared store from its own cards: %s"
              % S.rebuild_refusal(installed))
        io.open(note, "w", encoding="utf-8").write(
            u'{"checkout": "%s"}' % os.path.join(fake, "moved").replace(os.sep, "/"))
        got = refreshes_from(installed)
        check(S.developer_checkout() is None and got is not None
              and same(got[1], installed),
              "a note naming a folder that is gone is forgotten - the "
              "installed Heron is its own again")
        os.remove(note)

        check(refreshes_from(lost) is None,
              "a worktree whose main checkout cannot be found refreshes "
              "nothing (%r)" % (refreshes_from(lost),))
        os.environ["HERON_KNOWLEDGE"] = os.path.join(
            fake, "appdata", "Heron", "knowledge")
        check(refreshes_from(lost) is None,
              "HERON_KNOWLEDGE spelling out the shared folder is still shared")

        # THE SAME FOLDER BY ANOTHER NAME - a junction or a symbolic link -
        # is still the shared one (review on PR #353). Skipped, and said so,
        # where this machine will not make a link.
        shared = os.path.join(fake, "appdata", "Heron", "knowledge")
        os.makedirs(shared)
        alias = os.path.join(fake, "alias")
        linked = False
        try:
            os.symlink(shared, alias, target_is_directory=True)
            linked = True
        except (OSError, NotImplementedError, AttributeError):
            try:
                import _winapi
                _winapi.CreateJunction(shared, alias)
                linked = True
            except (ImportError, OSError, AttributeError):
                linked = False
        if linked:
            os.environ["HERON_KNOWLEDGE"] = alias
            check(refreshes_from(lost) is None,
                  "HERON_KNOWLEDGE naming the shared folder through a link "
                  "is still shared")
            try:
                os.unlink(alias)
            except OSError:
                os.rmdir(alias)
        else:
            print("  (not run: this machine would not make a folder link)")
        os.environ.pop("HERON_KNOWLEDGE", None)

        # AND IN ACTION: a chat in the worktree asks, on the shared store.
        # The rebuild is asked AS THAT WORKTREE: since 2026-10-21 the shared
        # store is rebuilt from the asking checkout's MAIN checkout, and with
        # no root that is the one running this suite (builds_from, rows 136
        # and 5b-404). Both trees hold the same card here, so the row is the
        # one this section starts from either way.
        F.FRAGMENTS_DIR = wt_cards
        S.rebuild(root=worktree)
        _rewrite_card(wt_card, "a test fragment", "an unmerged edit")
        store = S.open_scope(S.GLOBAL)
        try:
            got = refresh(store, worktree)
        finally:
            store.close()
        check(got == [] and _row(S, "FRG-ELE-001", "semantic_identity")
              == "a test fragment",
              "a worktree's UNMERGED edit is not pushed into the shared "
              "store (%r)" % (got,))

        # ANOTHER PR MERGES: the main checkout moves to a card the worktree
        # has never held. The worktree's chat - opened before that merge, its
        # own card different again - still brings the row level, because it
        # reads the main checkout's card rather than comparing its own (the
        # review's P1 on PR #353).
        _rewrite_card(main_card, "a test fragment", "merged from elsewhere")
        check(F.validate(F.load(os.path.dirname(main_card))) == [],
              "the main checkout's new card validates")
        store = S.open_scope(S.GLOBAL)
        try:
            got = refresh(store, worktree)
        finally:
            store.close()
        check(got == ["FRG-ELE-001"]
              and _row(S, "FRG-ELE-001", "semantic_identity")
              == "merged from elsewhere",
              "a chat opened BEFORE the merge brings the row to the main "
              "checkout's card (%r)" % (got,))
        folder = _row(S, "FRG-ELE-001", "folder")
        check(folder is not None
              and folder.replace(chr(92), "/") == "brain/fragments/do-a-test-thing",
              "and writes its folder as the main checkout would (%r)" % folder)

        _rewrite_card(main_card, "merged from elsewhere", "never seen")
        store = S.open_scope(S.GLOBAL)
        try:
            got = refresh(store, lost)
        finally:
            store.close()
        check(got == [] and _row(S, "FRG-ELE-001", "semantic_identity")
              == "merged from elsewhere",
              "and a checkout that cannot say where its main checkout is "
              "leaves the shared store alone (%r)" % (got,))
    finally:
        F.FRAGMENTS_DIR = was_fragments_dir
        for key, value in saved.items():
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value
        shutil.rmtree(fake, ignore_errors=True)

    following_main(S, F, refresh)

    # THE WIRING. The rows are only as fresh as the path that serves a lookup,
    # and that path is heron_brain._Open - read as TEXT, as test_review_findings
    # reads it, because importing the server here would pull the search models
    # into a store suite. The two command-line lookups open the same store and
    # owe the same order (review on PR #353).
    server = io.open(os.path.join(ROOT, "mcp", "server", "heron_brain.py"),
                     encoding="utf-8").read()
    start = server.find("class _Open")
    enter = server[start:server.find("def _shut", start)] if start >= 0 else ""
    at = enter.find("SCOPE.refresh(")
    check(at >= 0, "_Open refreshes the rows")
    check(at >= 0 and all(0 <= at < enter.find(later) for later in
                          ("CAP.rebuild(", "SEARCH.index(", "EMBED.index(")),
          "and does it BEFORE the capability map and both indexes read them")
    # heron_search.py's own command line was the third, found by the second
    # review on PR #353; it calls its own index(), so the anchor is the call.
    for name in ("heron_retrieve.py", "heron_context.py", "heron_search.py"):
        text = io.open(os.path.join(ROOT, "brain", name),
                       encoding="utf-8").read()
        body = text[text.find("def main("):]
        at = body.find("SCOPE.refresh(")
        check(0 <= at < body.find("index(store)"),
              "brain/%s refreshes the rows before it indexes" % name)

    # THE DEVELOPER NOTE AT A CHAT'S START - D-167, amended 2026-11-16. Read as
    # text for the same reason. A chat from a checkout leaves the note, and an
    # installed Heron on that PC leaves the Commands panel's runner note to the
    # developer's chats - and the runner note is still written when the brain
    # cannot load, since it needs only the standard library.
    entry = SERVER_TOOLS.server_text()
    asked = entry.find("brain.developer_copy(_repo_root())")
    runner = entry.find("write_runner_note(sys.executable, _repo_root())")
    check(0 <= asked < runner,
          "a chat asks about a developer copy before it writes the runner note")
    between = entry[asked:runner] if 0 <= asked < runner else ""
    check("if aside is None:" in between
          and between.count("except brain.BrainUnavailable") == 1,
          "  and writes that note only when it does not step aside - in its "
          "own try, so a brain that cannot load never takes the panel away")


def _new_card(cards, name, fid, capability, identity, cases=True):
    """A valid card of its own at cards/name - its own id, capability,
    identity and utterance, so it collides with nothing already held."""
    folder = write_valid_fragment(os.path.join(cards, name))
    path = os.path.join(folder, "fragment.yaml")
    for old, new in (("FRG-ELE-001", fid), ("DO_A_TEST_THING", capability),
                     ("a test fragment", identity),
                     ("do the test thing", "do " + identity)):
        _rewrite_card(path, old, new)
    if not cases:
        os.remove(os.path.join(folder, "tests", "cases.yaml"))
    return folder


def _ids(S):
    store = S.open_scope(S.GLOBAL)
    try:
        return sorted(r["id"] for r in store.fragments())
    finally:
        store.close()


def following_main(S, F, refresh):
    """FRAGMENT-ISSUES row 5b-406: the SHARED store gains a card main gains,
    and loses one main loses - from the main checkout on branch main, never
    from a worktree, never a row somebody planted, never in a private store.

    Measured on the owner's PC 2026-10-10: the shared store held 480 rows
    while brain/fragments held 481, and the missing one - LIST_MATERIALS,
    merged in #450 - could not be reached by "list the materials in this
    family" until somebody ran --rebuild by hand. Every lookup's refresh() had
    already looked at that card and marked it, so the store had stopped
    looking. Only names the code before the fix also has are used here, so
    it FAILS rather than raising (heron-ship 2a).
    """
    print()
    print("  ..and the SHARED store gains a card the main checkout gains, and "
          "loses one it loses (row 5b-406)")
    saved = {k: os.environ.get(k) for k in ("APPDATA", "HERON_KNOWLEDGE", "HERON_DATA")}
    was_fragments_dir = F.FRAGMENTS_DIR
    fake = tempfile.mkdtemp(prefix="heron-follow-")
    try:
        main_tree = os.path.join(fake, "main")
        worktree = os.path.join(fake, "wt")
        pointer = os.path.join(main_tree, ".git", "worktrees", "wt")
        os.makedirs(pointer)
        io.open(os.path.join(pointer, "commondir"), "w",
                encoding="utf-8").write(u"../..\n")
        head = os.path.join(main_tree, ".git", "HEAD")

        def on_branch(name):
            io.open(head, "w", encoding="utf-8").write(
                u"ref: refs/heads/%s\n" % name)

        on_branch("main")
        io.open(_made(os.path.join(worktree, ".git")), "w",
                encoding="utf-8").write(
            u"gitdir: %s\n" % pointer.replace(os.sep, "/"))
        main_cards = os.path.join(main_tree, "brain", "fragments")
        wt_cards = os.path.join(worktree, "brain", "fragments")
        wt_card = os.path.join(write_valid_fragment(
            os.path.join(wt_cards, "do-a-test-thing")), "fragment.yaml")
        main_card = os.path.join(write_valid_fragment(
            os.path.join(main_cards, "do-a-test-thing")), "fragment.yaml")
        shutil.copyfile(wt_card, main_card)

        os.environ.pop("HERON_KNOWLEDGE", None)
        os.environ["APPDATA"] = os.path.join(fake, "appdata")
        # D-135: the shared store is HERON_DATA's (the Windows profile's
        # on the owner's PC), so it is planted where this case expects it.
        os.environ["HERON_DATA"] = os.path.join(fake, "appdata", "Heron")
        F.FRAGMENTS_DIR = wt_cards
        # Asked as the worktree, for the reason the section above gives.
        S.rebuild(root=worktree)

        def ask():
            store = S.open_scope(S.GLOBAL)
            try:
                return refresh(store, worktree)
            finally:
                store.close()

        ask()
        check(_ids(S) == ["FRG-ELE-001"],
              "the shared store starts with the one card both trees hold (%s)"
              % ", ".join(_ids(S)))

        # A PR MERGES A NEW CARD: the main checkout gains it.
        _new_card(main_cards, "do-a-new-thing", "FRG-ELE-010",
                  "DO_A_NEW_THING", "a newly merged thing")
        got = ask()
        check("FRG-ELE-010" in _ids(S),
              "a card NEW in the main checkout is added to the shared store "
              "(%s; refresh said %r)" % (", ".join(_ids(S)), got))
        check("FRG-ELE-010" in (got or []),
              "and refresh() names the row it added (%r)" % (got,))
        folder = _row(S, "FRG-ELE-010", "folder")
        check(folder is not None and folder.replace(chr(92), "/")
              == "brain/fragments/do-a-new-thing",
              "with its folder written as the main checkout writes it (%r)"
              % (folder,))

        # IN THE SAME OPEN: every index _Open builds next reads the rows, so
        # the row added above is found by its identity and its capability
        # without another step. (The vectors are hashed per row the same way;
        # this suite does not load an encoder.)
        import heron_search as SEARCH
        import heron_capability as CAP
        store = S.open_scope(S.GLOBAL)
        try:
            CAP.rebuild(store)
            # AS THE WORKTREE'S CHAT INDEXES IT, as ask() refreshes. The index
            # follows heron_scope.builds_from() since 2026-10-21, and with no
            # root that is asked as the checkout running this suite: on a
            # detached CI checkout it rightly writes nothing (rows 136, 5b-404).
            SEARCH.index(store, source=S.builds_from(store.path, worktree))
            hit = SEARCH.short_circuit(store, "a newly merged thing")
            caps = set(r["name"] for r in store.execute(
                "SELECT name FROM capabilities").fetchall())
        finally:
            store.close()
        check(hit[0] == "FRG-ELE-010" and "DO_A_NEW_THING" in caps,
              "and the indexes built after it find the new card by identity "
              "and by capability (%r)" % (hit,))

        # THE OWNER'S CASE: an earlier lookup had already looked at the new
        # card and marked it - the code before this did that to every new
        # card - so the marks say there is nothing to do. It is added anyway.
        _new_card(main_cards, "do-a-premarked-thing", "FRG-ELE-011",
                  "DO_A_PREMARKED_THING", "a thing an older lookup saw")
        store = S.open_scope(S.GLOBAL)
        try:
            S._record(store, S._key(main_cards), S.cards_on_disk(main_cards),
                      S._meta(store, S.ROWS_FROM) or {})
            store.db.commit()
        finally:
            store.close()
        got = ask()
        check("FRG-ELE-011" in _ids(S),
              "a new card an older lookup had already MARKED is still added "
              "(%s)" % ", ".join(_ids(S)))

        # A WORKTREE'S UNMERGED NEW CARD IS NOT (row 131).
        _new_card(wt_cards, "do-an-unmerged-thing", "FRG-ELE-012",
                  "DO_AN_UNMERGED_THING", "an unmerged thing")
        ask()
        check("FRG-ELE-012" not in _ids(S),
              "a card only a WORKTREE holds is never added (%s)"
              % ", ".join(_ids(S)))

        # A NEW CARD CAUGHT HALF-MERGED - fragment.yaml there, its cases not
        # yet - is not added, costs nothing, and IS added once its cases
        # land, though fragment.yaml's mark never moved.
        half = _new_card(main_cards, "do-a-half-merged-thing", "FRG-ELE-013",
                         "DO_A_HALF_MERGED_THING", "a half merged thing",
                         cases=False)
        raised = None
        try:
            ask()
        except Exception as exc:                  # named by the check below
            raised = exc
        check(raised is None and "FRG-ELE-013" not in _ids(S),
              "a new card that does not validate is not added, and the "
              "lookup carries on (%r)" % (raised,))
        io.open(os.path.join(half, "tests", "cases.yaml"), "w",
                encoding="utf-8").write(CASES)
        ask()
        check("FRG-ELE-013" in _ids(S),
              "and it is added the first lookup after it does validate (%s)"
              % ", ".join(_ids(S)))

        # A MAIN CHECKOUT ON ANOTHER BRANCH holds cards that are not merged.
        on_branch("claude/a-feature")
        _new_card(main_cards, "do-a-branch-thing", "FRG-ELE-014",
                  "DO_A_BRANCH_THING", "a thing on a feature branch")
        shutil.rmtree(os.path.join(main_cards, "do-a-half-merged-thing"))
        ask()
        check("FRG-ELE-014" not in _ids(S) and "FRG-ELE-013" in _ids(S),
              "the main checkout on a branch that is not main adds nothing "
              "and removes nothing (%s)" % ", ".join(_ids(S)))
        on_branch("main")

        # A CARD REMOVED FROM MAIN loses its row - the one main's own bytes
        # made, and only that.
        got = ask()
        check("FRG-ELE-014" in _ids(S) and "FRG-ELE-013" not in _ids(S),
              "back on main, the branch's card is added and the card main "
              "removed loses its row (%s; refresh said %r)"
              % (", ".join(_ids(S)), got))
        shutil.rmtree(os.path.join(main_cards, "do-a-new-thing"))
        got = ask()
        check("FRG-ELE-010" not in _ids(S) and "FRG-ELE-010" in (got or []),
              "a card deleted from main loses its row, and refresh() names it "
              "(%r)" % (got,))

        # A ROW SOMEBODY PLANTED - a session proving an unmerged card puts
        # that card's row in by hand - is theirs, and stays.
        store = S.open_scope(S.GLOBAL)
        try:
            store.put_fragment(F.load(os.path.join(wt_cards,
                                                   "do-an-unmerged-thing")))
        finally:
            store.close()
        ask()
        check("FRG-ELE-012" in _ids(S),
              "a row planted for an unmerged card is never removed (%s)"
              % ", ".join(_ids(S)))

        # A CARD WHOSE fragment.yaml IS MISSING BUT WHOSE FOLDER IS STILL
        # THERE is mid-checkout - git writes a changed file anew - and keeps
        # its row.
        premarked = os.path.join(main_cards, "do-a-premarked-thing",
                                 "fragment.yaml")
        aside = premarked + ".aside"
        os.rename(premarked, aside)
        try:
            ask()
        finally:
            os.rename(aside, premarked)
        check("FRG-ELE-011" in _ids(S),
              "a card whose folder is still there keeps its row while its "
              "fragment.yaml is being rewritten (%s)" % ", ".join(_ids(S)))

        # A MAIN LIBRARY THAT ARRIVED EMPTY removes nothing: an empty library
        # is not an empty answer.
        emptied = main_cards + "-aside"
        os.rename(main_cards, emptied)
        os.makedirs(main_cards)
        try:
            before = _ids(S)
            ask()
            after = _ids(S)
        finally:
            shutil.rmtree(main_cards)
            os.rename(emptied, main_cards)
        check(before == after and len(after) > 1,
              "a main checkout holding no cards at all removes no row (%s)"
              % ", ".join(after))
    finally:
        F.FRAGMENTS_DIR = was_fragments_dir
        for key, value in saved.items():
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value
        shutil.rmtree(fake, ignore_errors=True)


def _made(path):
    """`path`, with the folder it goes in made first."""
    folder = os.path.dirname(path)
    if not os.path.isdir(folder):
        os.makedirs(folder)
    return path


def racing_a_fast_forward(S, F, refresh, card):
    """Two chats refresh one store while its card changes under them.

    Chat A reads the card as it stood BEFORE the main checkout moved, and is
    still parsing when the card changes; chat B reads the card AFTER, writes
    its row and records it. A must not then write the row it read, nor record
    over B's marks and digest: the code before the fix did both, and left the
    row stale until the card changed again (second review on PR #353).

    Driven by a thread and two events, so the interleaving is the same on
    every run. A waits inside its parse. On the code before the fix, B waits
    between writing its row and recording it - put_fragment committed the one
    and _record the other, which is the gap A's writes fell into. The code
    after writes rows without put_fragment, so B never waits there, and A is
    let go when B is done.
    """
    import threading

    _rewrite_card(card, "a test fragment", "the card before a fast-forward")
    parsed, resume = threading.Event(), threading.Event()
    outcome = {}
    real_load = F.load
    real_put = S.Store.put_fragment

    def chat_a():
        try:
            store = S.open_scope(S.GLOBAL)
            try:
                outcome["A"] = refresh(store)
            finally:
                store.close()
        except Exception as exc:          # named by the check below
            outcome["A"] = "raised %r" % (exc,)
        finally:
            parsed.set()

    a = threading.Thread(target=chat_a, name="chat-a")

    def let_a_finish():
        if not resume.is_set():
            resume.set()
            a.join(60)

    def load_then_wait(folder, *args, **kwargs):
        frag = real_load(folder, *args, **kwargs)
        if threading.current_thread() is a and not parsed.is_set():
            parsed.set()
            resume.wait(60)
        return frag

    def put_then_let_a_finish(self, frag):
        real_put(self, frag)
        if threading.current_thread() is not a:
            let_a_finish()

    F.load = load_then_wait
    S.Store.put_fragment = put_then_let_a_finish
    try:
        a.start()
        check(parsed.wait(60), "chat A read the card before the fast-forward")
        _rewrite_card(card, "the card before a fast-forward",
                      "the card after a fast-forward")
        store = S.open_scope(S.GLOBAL)
        try:
            outcome["B"] = refresh(store)
        finally:
            store.close()
        let_a_finish()
    finally:
        F.load = real_load
        S.Store.put_fragment = real_put
        resume.set()
        a.join(60)

    after = _row(S, "FRG-ELE-001", "semantic_identity")
    store = S.open_scope(S.GLOBAL)
    try:
        later = refresh(store)
    finally:
        store.close()
    check(after == "the card after a fast-forward",
          "two chats racing a fast-forward leave the row at the card on disk "
          "(%r; chat A %r, chat B %r)"
          % (after, outcome.get("A"), outcome.get("B")))
    check(_row(S, "FRG-ELE-001", "semantic_identity")
          == "the card after a fast-forward",
          "and the next lookup finds it there too, rather than trusting "
          "records that describe another row (%r, rewrote %r)"
          % (_row(S, "FRG-ELE-001", "semantic_identity"), later))


def drifting(S, F):
    """FRAGMENT-ISSUES row 5b-233: where the store and the cards part company.

    refresh() never adds or removes a row, so a card the store does not hold
    cannot be found and a row with no card cannot run - and the lookup said
    neither. drift() names both, by FOLDER, from the stat walk refresh()
    already took: no card is opened and nothing is walked twice (row 5b-271).
    Every new name is asked for with getattr, and a keyword the old refresh()
    does not take is caught, so the code before the fix FAILS here rather
    than raising (heron-ship 2a).
    """
    print()
    print("6. Where the store and the cards on disk part company, it is said")
    drift = getattr(S, "drift", None)
    check(callable(drift), "heron_scope has a drift() at all")
    if not callable(drift):
        drift = lambda store, folder=None, walked=None: ([], [])   # noqa: E731

    opened, listening = [], [False]

    def heard(event, args):
        if listening[0] and event == "open":
            opened.append(str(args[0]))

    if hasattr(sys, "addaudithook"):
        sys.addaudithook(heard)

    work = tempfile.mkdtemp(prefix="heron-drift-")
    was_fragments_dir = F.FRAGMENTS_DIR
    try:
        write_valid_fragment(os.path.join(work, "do-a-test-thing"))
        F.FRAGMENTS_DIR = work
        S.rebuild()
        store = S.open_scope(S.GLOBAL)
        try:
            check(drift(store) == ([], []),
                  "a store rebuilt from these cards matches them (%r)"
                  % (drift(store),))

            # A NEW CARD - merged, or this branch's own. refresh() leaves it
            # out on purpose; the lookup must not then answer as if it were
            # the whole library.
            other = write_valid_fragment(os.path.join(work, "do-another-thing"))
            _rewrite_card(os.path.join(other, "fragment.yaml"),
                          "FRG-ELE-001", "FRG-ELE-002")
            _rewrite_card(os.path.join(other, "fragment.yaml"),
                          "DO_A_TEST_THING", "DO_ANOTHER_THING")
            walked = {}
            try:
                S.refresh(store, walked=walked)
                handed = bool(walked)
            except TypeError:
                handed = False
            check(handed, "refresh() hands back the stat walk it took")

            walks = []
            real_walk = S.cards_on_disk

            def counting_walk(folder=None):
                walks.append(folder)
                return real_walk(folder)

            S.cards_on_disk = counting_walk
            del opened[:]
            listening[0] = True
            try:
                got = drift(store, walked=walked)
            finally:
                listening[0] = False
                S.cards_on_disk = real_walk
            check(got == (["do-another-thing"], []),
                  "a card the store does not hold is named as missing (%r)"
                  % (got,))
            check(not walks,
                  "and it is found from refresh()'s walk - the cards are not "
                  "walked a second time (%d walk(s))" % len(walks))
            check(not opened,
                  "and no file is opened to find it (%s)"
                  % (", ".join(opened[:3]) or "none"))

            # A WALK OF ANOTHER FOLDER - the main checkout's, which refresh()
            # reads for the shared store from a worktree - is not this
            # checkout's, so this checkout's cards are walked after all.
            elsewhere = {}
            if hasattr(S, "_key"):
                elsewhere[S._key(os.path.join(work, "..", "elsewhere"))] = {}
            del walks[:]
            S.cards_on_disk = counting_walk
            try:
                got = drift(store, walked=elsewhere)
            finally:
                S.cards_on_disk = real_walk
            check(got == (["do-another-thing"], []) and len(walks) == 1,
                  "a walk of ANOTHER folder is not taken for this one's "
                  "(%r, %d walk(s))" % (got, len(walks)))

            # A CARD TAKEN AWAY: its row names something nothing here can run.
            shutil.rmtree(os.path.join(work, "do-a-test-thing"))
            got = drift(store)
            check(got == (["do-another-thing"], ["do-a-test-thing"]),
                  "a row whose card is gone is named as well (%r)" % (got,))
        finally:
            store.close()

        S.rebuild()
        store = S.open_scope(S.GLOBAL)
        try:
            check(drift(store) == ([], []),
                  "and a rebuild brings them level (%r)" % (drift(store),))
            # A ROW WRITTEN ON WINDOWS keeps its folder with backslashes, and
            # is still its card.
            store.execute("UPDATE fragments SET folder = ? WHERE id = ?",
                          (u"brain\\fragments\\do-another-thing",
                           "FRG-ELE-002"))
            store.db.commit()
            check(drift(store) == ([], []),
                  "a folder written with the other separator is still its "
                  "card (%r)" % (drift(store),))
        finally:
            store.close()
    finally:
        F.FRAGMENTS_DIR = was_fragments_dir
        shutil.rmtree(work, ignore_errors=True)


def _bytes(path):
    with open(path, "rb") as handle:
        return handle.read()


def files_beside_a_store(S):
    """Section 10 - PROPOSALS F14's files beside a store, 2026-11-16.

    The sidecars (.hvac.json, .fire.json, .loads, .sprinkler,
    .sprinkler-layout, .dashboard, .earlier.json) are still named by
    _safe_key() alone, and that is safe ONLY because the key they are given
    is a model's CreationGUID - hex and hyphens, which _safe_key() leaves
    exactly as it is - or None, when nothing is kept. If DocumentPin ever
    hands out a path or a title as a project key, two models could meet in
    one sidecar again, and this section is what says so.
    """
    import uuid
    print()
    print("10. The files beside a store are named by a key that cannot "
          "collide (PROPOSALS F14)")
    guids = [str(uuid.uuid4()) for _ in range(500)]
    check(all(S._safe_key(g) == g for g in guids),
          "_safe_key() leaves every CreationGUID exactly as it is, so two "
          "models' sidecars never share a name")
    sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
    import heron_write as WRITE
    pin = WRITE.DocumentPin()
    pin.repin({"creationGuid": guids[0], "documentPath": r"C:\a\Tower B.rvt",
               "document": "Tower B", "projectKey": "x"})
    check(pin.project_key == guids[0],
          "a pinned model's project key is its CreationGUID")
    for reply in ({"documentPath": r"C:\a\Tower B.rvt", "document": "Tower B"},
                  {"document": "Tower/B"}):
        pin = WRITE.DocumentPin()
        pin.repin(reply)
        check(pin.project_key is None,
              "and with no CreationGUID (%s) it is None - nothing kept, never "
              "a path or a title" % ", ".join(sorted(reply)))


def one_key_one_store(S, home):
    """Section 9 - PROPOSALS F14, decided 2026-11-15.

    Every check here ASKS for the names the change adds rather than calling
    them, so against the code before it each one FAILS rather than raising
    (.claude/skills/heron-ship/SKILL.md section 2a).
    """
    import glob
    import hashlib

    print()
    print("9. One project key, one store - and a store named the old way is "
          "reported, never taken (PROPOSALS F14)")

    name_of = getattr(S, "store_name", None)
    check(name_of is not None, "heron_scope has a word for a project "
          "store's name: store_name()")

    def stem(key):
        return os.path.basename(S.scope_path(S.PROJECT, key))[:-3]

    keys = ("Tower B", "Tower/B", "Tower-B")
    paths = set(S.scope_path(S.PROJECT, k) for k in keys)
    check(len(paths) == 3,
          "'Tower B', 'Tower/B' and 'Tower-B' are three stores, not one: %s"
          % ", ".join(sorted(os.path.basename(p) for p in paths)))
    check(S.scope_path(S.PROJECT, "Tower B") ==
          S.scope_path(S.PROJECT, "Tower B"),
          "and the same key asked twice is the same store")
    # THE RULE, WRITTEN OUT ONCE MORE HERE AND COMPARED - so a change to how
    # the name is made, which would strand every store on every PC, cannot
    # pass as a refactor. SHA-256 of the exact key's UTF-8 is the same in
    # every process, on every OS and every Python.
    for key in keys + ("tower b", "3f2504e0-4f89-11d3-9a0c-0305e82c3301"):
        code = hashlib.sha256(key.encode("utf-8")).hexdigest()[:12]
        slug = "".join(c if (c.isascii() and (c.isalnum() or c in "._-"))
                       else "-" for c in key)[:64]
        check(stem(key) == "%s~%s" % (slug, code),
              "%r is named by a readable slug and a code of the exact key: %s"
              % (key, stem(key)))
    check(stem("Tower B").lower() != stem("tower b").lower(),
          "two keys that differ only in case differ by more than case, so a "
          "Windows or macOS folder cannot fold them into one file")
    check(all(stem(k).isascii() for k in keys + ("Turm ü",)),
          "and the name is ASCII, which no file system spells differently")
    for scope in S.SCOPES:
        if scope == S.PROJECT:
            continue
        check(S.scope_path(scope) == os.path.join(home, "%s.db" % scope),
              "the %s store's name is unchanged: %s.db" % (scope, scope))

    print()
    print("  ..a store named the old way is reported and left exactly as it is")
    projects = os.path.join(home, "projects")
    if not os.path.isdir(projects):
        os.makedirs(projects)
    old = os.path.join(projects, "Tower-B.db")
    raw = sqlite3.connect(old)
    raw.execute("CREATE TABLE documents (id TEXT)")
    raw.execute("INSERT INTO documents VALUES ('a clause somebody ingested')")
    raw.commit()
    raw.close()
    with open(old, "rb") as handle:
        before = handle.read()
    mark = os.stat(old).st_mtime_ns

    said = io.StringIO()
    was_err, sys.stderr = sys.stderr, said
    try:
        store = S.open_scope(S.PROJECT, "Tower B")
        try:
            left = getattr(store, "left_behind", None)
            opened = store.path
        finally:
            store.close()
        again = S.open_scope(S.PROJECT, "Tower/B")
        try:
            also = getattr(again, "left_behind", None)
        finally:
            again.close()
    finally:
        sys.stderr = was_err
    told = said.getvalue()
    with open(old, "rb") as handle:
        after = handle.read()
    check(opened != old, "'Tower B' opens a store of its own, not Tower-B.db")
    check(after == before and os.stat(old).st_mtime_ns == mark,
          "and Tower-B.db is left byte for byte as it was - not opened, "
          "moved or written")
    check(left == old, "the store says which old file it left: %s" % left)
    check(also == old,
          "and 'Tower/B' is told about the same file - the old naming sent "
          "both there, so neither is handed it")
    check(old in told and "another project" in told,
          "the report names the file and that it may hold another "
          "project's knowledge")
    check("--move-project-store" in told and "--to-key" in told,
          "and how to move it")

    print()
    print("  ..only the command moves it, a backup first")
    move = getattr(S, "move_project_store", None)
    check(move is not None, "heron_scope has a command for the move: "
          "move_project_store()")
    if move is not None:
        for slug, key, why in (
                ("Tower-B", "Tower A", "a key the old naming never sent there"),
                ("Tower-B", "", "no key at all"),
                ("Tower-A", "Tower A", "a file that is not there"),
                ("../Tower-B", "Tower B", "a path, not a name"),
                (stem("Tower B"), "Tower B", "a name of the new kind")):
            try:
                move(slug, key)
                refused = None
            except ValueError as exc:
                refused = str(exc)
            check(refused is not None, "refused: %s (%s)" % (why, slug))
        check(_bytes(old) == before and not glob.glob(old + ".*"),
              "and no refusal touched the file or took a backup")

        # A store under the new name that already lists a document is
        # never set aside under the old one's.
        held = S.scope_path(S.PROJECT, "Tower B")
        raw = sqlite3.connect(held)
        raw.execute("CREATE TABLE IF NOT EXISTS documents (id TEXT)")
        raw.execute("INSERT INTO documents VALUES ('ingested since')")
        raw.commit()
        raw.close()
        try:
            move("Tower-B", "Tower B")
            refused = None
        except ValueError as exc:
            refused = str(exc)
        check(refused is not None and "document" in (refused or ""),
              "refused while the new name's store already lists a document")
        raw = sqlite3.connect(held)
        raw.execute("DELETE FROM documents")
        raw.commit()
        raw.close()

    out = io.StringIO()
    was_out, sys.stdout = sys.stdout, out
    try:
        code = S.main(["--move-project-store", "Tower-B",
                       "--to-key", "Tower B"])
    finally:
        sys.stdout = was_out
    new = S.scope_path(S.PROJECT, "Tower B")
    backups = sorted(glob.glob(old + ".*.backup"))
    aside = sorted(glob.glob(new + ".*.backup"))
    check(code == 0, "the command ran: exit %s" % code)
    check(len(backups) == 1 and _bytes(backups[0]) == before,
          "a timestamped copy of the old file was taken first: %s"
          % (os.path.basename(backups[0]) if backups else "none"))
    check(not os.path.exists(old) and os.path.isfile(new)
          and _bytes(new) == before,
          "and then the old file was moved to the key's own name")
    check(len(aside) == 1,
          "the empty store the open above made there was set aside, not "
          "deleted")
    said = io.StringIO()
    was_err, sys.stderr = sys.stderr, said
    try:
        store = S.open_scope(S.PROJECT, "Tower B")
        try:
            left = getattr(store, "left_behind", "unasked")
            rows = store.execute("SELECT COUNT(*) AS n FROM documents"
                                 ).fetchone()["n"]
        finally:
            store.close()
    finally:
        sys.stderr = was_err
    check(left is None and rows == 1 and not said.getvalue(),
          "'Tower B' now opens what was moved, and nothing is reported")
    out = io.StringIO()
    was_out, sys.stdout = sys.stdout, out
    try:
        code = S.main(["--move-project-store", "Tower-B"])
    finally:
        sys.stdout = was_out
    check(code == 2 and "--to-key" in out.getvalue(),
          "and the command without --to-key is a usage error, exit 2")


def folders_made_together(S):
    """Section 11 (row 5b-1520). A store's folder, and the labels' folder, are
    made without looking first - so a second chat that saw no folder, and
    finds another made it, carries on rather than raising FileExistsError."""
    print()
    print("11. Folders are made without looking first, so chats can start together (5b-1520)")
    home = tempfile.mkdtemp(prefix="heron-kn-together-")
    had = os.environ.get("HERON_KNOWLEDGE")
    os.environ["HERON_KNOWLEDGE"] = home
    real_isdir = S.os.path.isdir
    try:
        # THE RACE, MADE CERTAIN: every look heron_scope makes says "not
        # there", as it does to the chat that looked before another made the
        # folder. Only heron_scope's own look - os.makedirs asks isdir too,
        # and fooling it would fail exist_ok itself.
        def looked_too_soon(path):
            if sys._getframe(1).f_globals.get("__name__") == S.__name__:
                return False
            return real_isdir(path)

        S.os.path.isdir = looked_too_soon
        said = []
        for key in ("tower-a", "tower-b"):
            try:
                S.Store(S.PROJECT, key).close()
            except OSError as error:
                said.append("%s: %s" % (key, type(error).__name__))
        check(not said, "a project store opens when its folder was made under it (%s)"
              % ("; ".join(said) or "both opened"))
        try:
            S.remember_label("tower-a", "Tower A")
            S.remember_label("tower-b", "Tower B")
            labelled = None
        except OSError as error:
            labelled = type(error).__name__
        check(labelled is None, "and so is the labels file's (%s)" % (labelled or "both kept"))
    finally:
        S.os.path.isdir = real_isdir
        if had is None:
            os.environ.pop("HERON_KNOWLEDGE", None)
        else:
            os.environ["HERON_KNOWLEDGE"] = had
        shutil.rmtree(home, ignore_errors=True)

    # ANOTHER CHAT BUILDING FOR LONGER THAN SQLITE'S OWN WAIT, which is 5
    # seconds: the second chat waits and then writes, and is not told that
    # Heron could not open what it knows.
    home = tempfile.mkdtemp(prefix="heron-kn-wait-")
    had = os.environ.get("HERON_KNOWLEDGE")
    os.environ["HERON_KNOWLEDGE"] = home
    try:
        first = S.Store(S.PROJECT, "tower-wait")
        second = S.Store(S.PROJECT, "tower-wait")
        go_on = os.path.join(home, "holding")
        holder = subprocess.Popen(
            [sys.executable, "-c",
             "import io, sqlite3, sys, time\n"
             "db = sqlite3.connect(sys.argv[1], isolation_level=None)\n"
             "db.execute('BEGIN IMMEDIATE')\n"
             "io.open(sys.argv[2], 'w').close()\n"
             "time.sleep(7)\n"
             "db.execute('COMMIT')\n", first.path, go_on])
        try:
            limit = time.time() + 30
            while not os.path.exists(go_on) and time.time() < limit:
                time.sleep(0.05)
            waited = "it never wrote"
            try:
                second.execute("DELETE FROM fragments")
                second.db.commit()
                waited = None
            except Exception as error:
                waited = "%s: %s" % (type(error).__name__, error)
        finally:
            holder.wait(timeout=60)
            first.close()
            second.close()
        check(waited is None, "a chat waits for another chat's build that takes longer than "
              "5 seconds (%s)" % (waited or "7 seconds waited out"))
    finally:
        if had is None:
            os.environ.pop("HERON_KNOWLEDGE", None)
        else:
            os.environ["HERON_KNOWLEDGE"] = had
        shutil.rmtree(home, ignore_errors=True)

    # AND THE REAL THING: three processes started together on one empty
    # folder - three chats' servers - each making the first, cold lookup the
    # way heron_lookup does (heron_brain.lookup), then opening a project
    # store and keeping its label. A race is not certain to be met, so a
    # child that fails prints its whole traceback, and a "database is
    # locked" anywhere is named in the note - the call the row could not
    # name (measured 2026-11-19 in a cloud container: none, 8.5 to 9.6 s).
    home = tempfile.mkdtemp(prefix="heron-kn-three-")
    go = os.path.join(home, "go")
    child = ("import os, sys, time, traceback\n"
             "for part in (%r, %r, %r): sys.path.insert(0, part)\n"
             "import heron_scope as S\n"
             "import heron_brain as B\n"
             "while not os.path.exists(%r): time.sleep(0.005)\n"
             "try:\n"
             "    B.lookup('select all ducts')\n"
             "    store = S.Store(S.PROJECT, 'tower-' + sys.argv[1]); store.close()\n"
             "    S.remember_label('tower-' + sys.argv[1], 'Tower ' + sys.argv[1])\n"
             "except Exception:\n"
             "    traceback.print_exc(); sys.exit(1)\n"
             % (os.path.join(ROOT, "brain"), os.path.join(ROOT, "mcp", "client"),
                os.path.join(ROOT, "mcp", "server"), go))
    try:
        env = dict(os.environ, HERON_KNOWLEDGE=home, HERON_AUDIT=os.path.join(home, "audit"))
        started = [subprocess.Popen([sys.executable, "-c", child, str(n % 2)], env=env,
                                    stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
                   for n in range(3)]
        time.sleep(0.5)
        io.open(go, "w").close()
        ended = [(p.wait(timeout=120), p.stdout.read().decode("utf-8", "replace"))
                 for p in started]
        bad = [said.strip().splitlines()[-1] for code, said in ended if code != 0 and said.strip()]
        locked = [said for _code, said in ended if "locked" in said]
        print("  note  three cold lookups on one empty folder: %d exited 0%s%s"
              % (sum(1 for code, _ in ended if code == 0),
                 "" if not bad else " - " + "; ".join(bad),
                 "" if not locked else " - 'database is locked' seen:\n" + "\n".join(locked)))
        check(not bad, "three chats starting together on one empty folder all look up and open their stores")
    finally:
        shutil.rmtree(home, ignore_errors=True)


def waiting_for_a_writer(S):
    """Issue #2181: a lookup that has nothing to write is not held up by a
    program that is writing, and one that must wait says so and keeps the
    whole minute. The waits are made short here; the minute is read off."""
    print()
    print("11b. Another program is writing: read past it, or say what is waited for (#2181)")
    told = all(hasattr(S, name) for name in ("tell_waits", "waited", "WAIT_FOR_A_WRITER_S"))
    check(told, "the store has a way to say that it is waiting")
    if not told:
        return
    path = S.scope_path(S.GLOBAL, None)
    S.open_scope(S.GLOBAL).close()
    writer = sqlite3.connect(path, timeout=1, isolation_level=None)
    said, kept = [], (S.WAIT_FOR_A_WRITER_S, S.SAY_AFTER_S)
    check(kept[0] == 60, "a wait is still a whole minute (%s s)" % kept[0])
    tell = lambda seconds, why: said.append(seconds)                    # noqa: E731
    before = S.tell_waits(tell)
    store = None
    try:
        S.WAIT_FOR_A_WRITER_S, S.SAY_AFTER_S = 1.2, 0.2
        store = S.open_scope(S.GLOBAL)
        ids = store.count()
        writer.execute("BEGIN IMMEDIATE")
        began = time.monotonic()
        try:
            store.execute("INSERT OR REPLACE INTO meta (key, value) VALUES ('t', '1')")
            why = "written"
        except sqlite3.OperationalError as exc:
            why = str(exc)
        took = time.monotonic() - began
        check(why.startswith("database is locked - another Heron chat"),
              "a write that never gets its turn says who had it: %s" % why[:90])
        check(1.0 < took < 5 and said and said == sorted(said),
              "it waited its whole time (%.1f s) and said so meanwhile, %d time(s)" % (took, len(said)))
        store.db.rollback()
        # A TABLE IS EMPTIED TO BE FILLED AGAIN under the lock its DELETE takes,
        # an empty one too: past it, two programs would each fill it.
        first = S.waited()
        for sql in ("DELETE FROM fragments WHERE id = 'FRG-NONE-000'",
                    "DELETE FROM fragments WHERE id = 'FRG-NONE-000' AND id NOT IN "
                    "(SELECT id FROM fragments)"):
            try:
                store.execute(sql)
                held = False
            except sqlite3.OperationalError:
                held = True
            check(held, "a DELETE waits for the lock, though it would find nothing: %s" % sql[-40:])
            store.db.rollback()
        # ONE CLOCK FOR THE CALL: three waits here, and what is told only grows.
        check(first >= 1.0 and S.waited() > 3 * 1.0 and said == sorted(said) and said[-1] > 2.4,
              "each wait is counted on top of the ones before it: told %s, %.1f s in all"
              % ([round(s, 1) for s in said], S.waited()))
        del said[:]
        release = threading.Event()

        def finishes():
            time.sleep(0.6)
            release.set()

        threading.Thread(target=finishes).start()

        # The writer's connection belongs to this thread, so it lets go from
        # inside the note - after half a second of being waited for.
        def note(seconds, why):
            said.append(seconds)
            if release.wait(2) and writer.in_transaction:
                writer.execute("COMMIT")

        S.tell_waits(note)
        store.execute("INSERT OR REPLACE INTO meta (key, value) VALUES ('t', '2')")
        store.db.commit()
        got = store.execute("SELECT value FROM meta WHERE key = 't'").fetchone()[0]
        check(got == "2" and len(said) == 1, "and once the other is done it is written, once: %s" % got)
        left = store.db.execute("PRAGMA busy_timeout").fetchone()[0]
        check(left == 1200, "and every later statement waits the whole time again (%d ms)" % left)
        store.execute("DELETE FROM meta WHERE key = 't'")
        store.db.commit()
        check(store.count() == ids, "nothing else moved (%d rows)" % ids)
        store.close()
        writer.execute("BEGIN EXCLUSIVE")
        del said[:]
        S.tell_waits(tell)
        try:
            S.open_scope(S.GLOBAL).close()
            why = "opened"
        except sqlite3.OperationalError as exc:
            why = str(exc)
        check(said and "another Heron chat" in why,
              "a store being saved this moment holds up a reader, and that is said too: %s" % why[:70])
        writer.execute("ROLLBACK")
    finally:
        S.tell_waits(before)
        S.WAIT_FOR_A_WRITER_S, S.SAY_AFTER_S = kept
        if store is not None:
            store.close()
        if writer.in_transaction:
            writer.execute("ROLLBACK")
        writer.close()


def plugin_versions(S, F):
    """Section 12 (row 5b-2082, D-223). Claude Code puts each version of the
    Heron plugin in a folder of its own, named for the version, beside the
    others. The newest installed version's cards win the SHARED store; an
    older version's chat, still open, reads it and never writes it."""
    print()
    print("12. Two plugin versions at once: the newest writes the shared store, "
          "an older one only reads it (5b-2082)")
    saved = dict((k, os.environ.get(k)) for k in ("APPDATA", "HERON_KNOWLEDGE", "HERON_DATA"))
    was_root, was_dir = F.ROOT, F.FRAGMENTS_DIR
    fake = tempfile.mkdtemp(prefix="heron-plugin-versions-")
    # Asked for by name, so code without it FAILS here rather than crashing.
    newer = getattr(S, "newer_plugin_version", None)
    check(newer is not None, "heron_scope says which plugin version is newer "
          "(newer_plugin_version)")
    if newer is None:
        newer = lambda root=None: None                      # noqa: E731
    try:
        versions = os.path.join(fake, "plugins", "cache", "heron", "heron")

        def plugin(name, cards=True, says=None):
            folder = os.path.join(versions, name)
            os.makedirs(os.path.join(folder, ".claude-plugin"))
            io.open(os.path.join(folder, ".claude-plugin", "plugin.json"), "w",
                    encoding="utf-8").write(u'{"name": "heron", "version": "%s"}'
                                            % (says or name))
            if cards:
                write_valid_fragment(os.path.join(folder, "brain", "fragments",
                                                  "do-a-test-thing"))
            return folder

        old = plugin("0.9.0")
        new = plugin("0.10.0")
        plugin("0.11.0", cards=False)            # half-written: no cards yet
        plugin("0.12.0", says="0.13.0")          # its manifest names another
        plugin("latest")                         # not named for a version

        def same(a, b):
            return bool(a) and bool(b) and \
                os.path.normcase(os.path.abspath(a)) == \
                os.path.normcase(os.path.abspath(b))

        def as_chat(root):
            """This process as the server a chat runs from `root`: its cards
            are that folder's, as they are for a real plugin version."""
            F.ROOT = root
            F.FRAGMENTS_DIR = os.path.join(root, "brain", "fragments")

        # THE SHARED STORE: Heron's home, as on a modeller's PC (D-135).
        os.environ.pop("HERON_KNOWLEDGE", None)
        os.environ["APPDATA"] = os.path.join(fake, "appdata")
        os.environ["HERON_DATA"] = os.path.join(fake, "home")

        check(same(newer(old), new),
              "0.9.0 has a newer version beside it: 0.10.0, not the half-written "
              "0.11.0, the mis-named 0.12.0 or 'latest' (%r)" % (newer(old),))
        check(newer(new) is None, "0.10.0 is the newest, so nothing is newer")

        as_chat(new)
        got = S.builds_from(None, new)
        check(got is not None and same(got[0], os.path.join(new, "brain", "fragments")),
              "the NEWEST version builds the shared store from its own cards (%r)"
              % (got,))
        check(S.rebuild_refusal(new) is None,
              "  and may rebuild it (%r)" % (S.rebuild_refusal(new),))

        as_chat(old)
        got = S.builds_from(None, old)
        check(got is None, "an OLDER version still open writes nothing to the "
              "shared store - its cards never replace the newest's (%r)" % (got,))
        why = S.rebuild_refusal(old)
        check(why is not None and "older version" in why and "0.10.0" in why,
              "  its rebuild is refused, naming the newest (%r)" % (why,))
        refused = None
        try:
            S.rebuild(root=old)
        except S.SharedStoreRefused as exc:
            refused = str(exc)
        check(refused is not None and "0.10.0" in refused and "0.9.0" in refused
              and "still reads" in refused,
              "  and rebuild() says so in words, writing nothing (%r)" % (refused,))

        # A PRIVATE STORE is the asking chat's own, whatever its version.
        os.environ["HERON_KNOWLEDGE"] = os.path.join(fake, "private")
        got = S.builds_from(None, old)
        check(got is not None and got[1] is None,
              "a private store is built from an older version's own cards too")
        os.environ.pop("HERON_KNOWLEDGE", None)

        # NOT A PLUGIN VERSION: a checkout or Setup's folder is never compared.
        setup = os.path.join(fake, "Heron")
        write_valid_fragment(os.path.join(setup, "brain", "fragments", "do-a-test-thing"))
        as_chat(setup)
        check(newer(setup) is None and S.builds_from(None, setup) is not None,
              "Setup's folder, which is not named for a version, builds as before")
    finally:
        F.ROOT, F.FRAGMENTS_DIR = was_root, was_dir
        for key, value in saved.items():
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value
        shutil.rmtree(fake, ignore_errors=True)


def main():
    home = tempfile.mkdtemp(prefix="heron-kn-")
    os.environ["HERON_KNOWLEDGE"] = home

    import heron_scope as S
    import heron_fragment as F

    try:
        print("1. A cross-scope query cannot be written")
        store = S.open_scope(S.GLOBAL)
        try:
            refused = False
            try:
                store.execute("ATTACH DATABASE 'other.db' AS other")
            except S.CrossScopeRefused as exc:
                refused = True
                reason = str(exc)
            check(refused, "ATTACH is refused, by name")
            check("Golden Rule 5" in reason,
                  "and the refusal says which rule it is protecting")

            refused_lower = False
            try:
                store.execute("attach database 'x.db' as x")
            except S.CrossScopeRefused:
                refused_lower = True
            check(refused_lower, "lower case does not slip past it")

            detached = False
            try:
                store.execute("DETACH DATABASE other")
            except S.CrossScopeRefused:
                detached = True
            check(detached, "so does DETACH - the other half of the same door")

            # Row 5b-108: store.db is the raw connection, public, and eight DDL
            # sites use it - so the regex in execute() was a convention, and
            # store.db.execute("ATTACH ...") read the company store through
            # the global one. The engine itself must refuse.
            other = os.path.join(home, "other-scope.db")
            sqlite3.connect(other).close()
            for alias, route, call in (
                    ("other1", "store.db.execute", lambda sql: store.db.execute(sql)),
                    ("other2", "store.db.executescript", lambda sql: store.db.executescript(sql))):
                try:
                    call("ATTACH DATABASE '%s' AS %s" % (other, alias))
                    got = "attached"
                except S.CrossScopeRefused:
                    got = "refused by the guard"
                except sqlite3.DatabaseError as exc:
                    got = "database said: %s" % exc
                # Only a REFUSAL counts. Any other database error - "already
                # in use" after an earlier attach got through - is not one.
                check(got == "refused by the guard" or "not authorized" in got,
                      "ATTACH through %s is refused too (%s)" % (route, got))
            store.db.execute("CREATE TABLE IF NOT EXISTS scratch_ddl (x)")
            store.db.execute("DROP TABLE scratch_ddl")
            check(True, "and ordinary DDL through store.db still runs")

            ok_query = store.execute(
                "SELECT COUNT(*) AS n FROM fragments").fetchone()["n"]
            check(ok_query == 0, "an ordinary query still works")
        finally:
            store.close()

        check(not hasattr(S, "open_scopes"),
              "there is no open_scopes() - the API cannot express two at once")

        print()
        print("2. The scope is resolved from facts, never guessed")
        scope, key = S.resolve(wanted=S.GLOBAL)
        check((scope, key) == (S.GLOBAL, None), "a non-project scope needs no key")

        refused = False
        try:
            S.resolve(document={}, wanted=S.PROJECT)
        except ValueError as exc:
            refused = True
            why = str(exc)
        check(refused, "an unidentified project is REFUSED, not defaulted")
        check("does not guess" in why,
              "and the message says why: a wrong guess is a contractual breach")

        scope, key = S.resolve(
            document={"project_key": "abcd-1234", "project_name": "Tower A"},
            wanted=S.PROJECT)
        check((scope, key) == (S.PROJECT, "abcd-1234"),
              "given a key, it resolves to that project")
        # Under the store's own name, which is what existing() reads back
        # (store_name() since PROPOSALS F14; the reduction alone before it).
        named = getattr(S, "store_name", S._safe_key)("abcd-1234")
        check(S.read_labels().get(named) == "Tower A",
              "the human label is remembered separately from the key")

        print()
        print("  ..the document NAME is never the key")
        _s, k1 = S.resolve(document={"project_key": "same-key",
                                     "project_name": "Project1"}, wanted=S.PROJECT)
        _s, k2 = S.resolve(document={"project_key": "same-key",
                                     "project_name": "Renamed Later"},
                           wanted=S.PROJECT)
        check(k1 == k2, "renaming the model does not move its knowledge")

        print()
        print("3. One project's store is its own file")
        a = S.open_scope(S.PROJECT, "client-a")
        b = S.open_scope(S.PROJECT, "client-b")
        g = S.open_scope(S.GLOBAL)
        try:
            check(a.path != b.path, "two projects, two files")
            check(os.path.dirname(a.path) == os.path.dirname(b.path),
                  "both under projects/, so a human can find them")
            a.execute("INSERT INTO meta (key, value) VALUES ('secret', 'A only')")
            a.db.commit()
            found = b.execute(
                "SELECT value FROM meta WHERE key = 'secret'").fetchone()
            check(found is None,
                  "what is written to client A is not visible from client B")
        finally:
            a.close(); b.close(); g.close()

        print()
        print("  ..deleting one project takes nothing else with it")
        os.remove(S.scope_path(S.PROJECT, "client-a"))
        check(not os.path.exists(S.scope_path(S.PROJECT, "client-a")),
              "client A's store is gone")
        check(os.path.exists(S.scope_path(S.PROJECT, "client-b")),
              "client B's is untouched")
        check(os.path.exists(S.scope_path(S.GLOBAL)),
              "and so is the global scope")

        print()
        print("4. The stores are DERIVED - deleting them all loses nothing")
        count, problems = S.rebuild()
        check(count >= 2, "a rebuild indexes the fragments on disk (%d)" % count)

        shutil.rmtree(home)
        check(not os.path.exists(home), "every knowledge file deleted")

        again, _ = S.rebuild()
        check(again == count,
              "and a rebuild puts back exactly what was there (%d)" % again)

        print()
        print("  ..and a rebuild that stops half-way leaves the old store whole")
        # Each row used to be committed on its own, the DELETE with the first
        # one: a rebuild stopped after three cards left a store of three.
        seen_between, whole = [], S.Store.put_row

        def stops(store, frag, held=[0]):
            held[0] += 1
            if held[0] == 4:
                other = sqlite3.connect(S.scope_path(S.GLOBAL, None), timeout=1)
                try:
                    seen_between.append(other.execute(
                        "SELECT COUNT(*) FROM fragments").fetchone()[0])
                finally:
                    other.close()
                raise RuntimeError("stopped here, as a full disk would")
            return whole(store, frag)

        S.Store.put_row = stops
        try:
            S.rebuild()
            said = "nothing"
        except RuntimeError as why:
            said = str(why)
        finally:
            S.Store.put_row = whole
        store = S.open_scope(S.GLOBAL)
        try:
            left = store.count()
        finally:
            store.close()
        check(said.startswith("stopped here"), "the stop is not swallowed (%s)" % said)
        check(left == count, "every old row is still there: %d of %d" % (left, count))
        check(seen_between == [count],
              "and another chat reads the old rows while it is being written: %s" % seen_between)

        store = S.open_scope(S.GLOBAL)
        try:
            rows = store.fragments()
            ids = sorted(r["id"] for r in rows)
            check("FRG-ELE-001" in ids,
                  "the indexed rows are the real fragments: %s" % ", ".join(ids))
            check(all(r["status"] for r in rows),
                  "each row carries its lifecycle status for later filtering")
        finally:
            store.close()

        print()
        print("An invalid fragment is not indexed")
        # THE LIBRARY IS NOT SCRATCH, AND THIS USED TO TREAT IT AS SCRATCH. The
        # broken fragment was written straight into brain/fragments/ as
        # zz-broken-temp/ and deleted afterwards - so a test wrote into library
        # source, and an interrupted run left it sitting there. The earlier fix
        # moved the makedirs inside the try with exist_ok so the NEXT run could
        # clear it, which made the mess survivable rather than stopping it.
        #
        # A temp library holds exactly the same proof and cannot outlive the run.
        # rebuild() calls heron_fragment.load_all() with no root, and load_all
        # resolves `root or FRAGMENTS_DIR` at CALL time, so pointing that one
        # module global at the copy redirects it - restored in the finally.
        #
        # The good fragment is BUILT rather than copied from the library. A copy
        # was tried first and does not work: every PROVEN fragment's proof is
        # fingerprinted against its own bytes and path, so copying one out of
        # brain/fragments/ makes it fail validation and the temp library indexes
        # NOTHING. Copying a DRAFT one instead would work today and rot quietly
        # the day that fragment is promoted - a built one cannot be reached by
        # the library changing under it.
        work = tempfile.mkdtemp(prefix="heron-broken-")
        was_fragments_dir = F.FRAGMENTS_DIR
        try:
            write_valid_fragment(os.path.join(work, "do-a-test-thing"))
            F.FRAGMENTS_DIR = work
            before, _ = S.rebuild()

            broken_dir = os.path.join(work, "zz-broken")
            os.makedirs(os.path.join(broken_dir, "impl", "any"))
            io.open(os.path.join(broken_dir, "fragment.yaml"), "w",
                    encoding="utf-8").write(u"id: FRG-ELE-999\nkind: nonsense\n")
            after, _ = S.rebuild()

            check(after == before,
                  "a malformed fragment is skipped, not indexed as if it were fine")
            # WITHOUT THIS THE CHECK ABOVE PASSES ON 0 == 0. It compared two
            # counts and never asked whether either was a real one, so a library
            # that indexed nothing at all satisfied it. That is not theoretical:
            # the first version of this rewrite copied a PROVEN fragment, indexed
            # 0, and the comparison above still said ok.
            check(before == 1,
                  "and it is compared against a real count rather than 0 (%d)"
                  % before)
        finally:
            F.FRAGMENTS_DIR = was_fragments_dir
            shutil.rmtree(work, ignore_errors=True)

        refreshing(S, F)
        drifting(S, F)

        print()
        print("Unknown scopes are an error, never a guess")
        bad = False
        try:
            S.scope_path("clients")
        except ValueError:
            bad = True
        check(bad, "'clients' is not a scope and is refused")

        print()
        print("8. Opening a store to READ it writes nothing - FRAGMENT-ISSUES "
              "row 116")
        S.open_scope(S.GLOBAL).close()
        path = S.scope_path(S.GLOBAL)
        with open(path, "rb") as handle:
            first = handle.read()
        for _ in range(3):
            S.open_scope(S.GLOBAL).close()
        with open(path, "rb") as handle:
            again = handle.read()
        # Bytes 24-27 are SQLite's file change counter: every committed write
        # moves it, whether or not any row changed - which is how the meta
        # rows' re-write on every open showed up as a new md5 each run.
        check(again == first, "three more opens leave the file byte for byte "
              "as it was (change counter %d -> %d)"
              % (int.from_bytes(first[24:28], "big"),
                 int.from_bytes(again[24:28], "big")))
        raw = sqlite3.connect(path)
        raw.execute("UPDATE meta SET value = 'stale' WHERE key = 'schema'")
        raw.commit()
        raw.close()
        S.open_scope(S.GLOBAL).close()
        raw = sqlite3.connect(path)
        healed = raw.execute(
            "SELECT value FROM meta WHERE key = 'schema'").fetchone()[0]
        raw.close()
        check(healed == str(S.SCHEMA_VERSION),
              "and a meta value that DIFFERS is still written on open")

        one_key_one_store(S, home)
        files_beside_a_store(S)
        folders_made_together(S)
        waiting_for_a_writer(S)
        plugin_versions(S, F)

    finally:
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1

    print("PASSED - one file per scope, a cross-scope query that cannot be")
    print("written, and stores that are derived rather than precious.")
    print("Nothing here has spoken to a real Revit document: the resolver was")
    print("handed the facts the bridge would report, not asked for them.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
