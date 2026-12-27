# Heron-Agent:  HERON-KRN-CAP-008
# Heron-Step:   12
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Step 12 - the Capability Registry.

    python tests/test_capability.py

WHAT IT PROVES - and the first two are the build order's own acceptance test
  1. Add a SECOND provider of a capability and NO CALL SITE CHANGES.
  2. Remove the FIRST provider and the request still resolves.
  3. A capability with no provider IS the gap - no separate report.
  4. Risk is DERIVED from providers, and providers that disagree about it are
     reported as a defect rather than reconciled quietly.
  5. Platform support is an INTERSECTION - the capability claims a release only
     if every way of doing it works there.
"""

import os
import shutil
import sqlite3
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


def add(store, fid, capability, status="DRAFT", risk="READ",
        revit="2020,2024", kind="filter", domain="test", folder="x"):
    store.execute(
        "INSERT OR REPLACE INTO fragments (id, capability, semantic_identity, "
        "kind, status, domain, risk, folder, revit) VALUES (?,?,?,?,?,?,?,?,?)",
        (fid, capability, "does %s" % capability, kind, status, domain,
         risk, folder, revit))
    store.db.commit()


def _door_chooser(repo, in_front=None):
    """The server's own `_fragment_for`, read from its source and run with
    its library at `repo` - the doors' chooser, without the MCP SDK. The
    Revit in front is `in_front` (a release, or None for not known), stood
    in for the server's look-only `_revit_version`."""
    sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
    sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
    import heron_tools as TOOLS
    import heron_brain as BRAIN
    import heron_bridge_client as BRIDGE
    import io as _io
    text = TOOLS.server_text()
    # FROM THE WALK IT ASKS (`_cards_providing`, #2165) TO ITS OWN END.
    start = text.index("\ndef _cards_providing(")
    end = text.index("\n# ", start)
    names = {"os": os, "io": _io, "brain": BRAIN, "bridge": BRIDGE,
             "_repo_root": lambda: repo,
             "_revit_version": lambda: (in_front, "stood in by the suite")}
    exec(compile(text[start:end], "heron_mcp_server.py", "exec"), names)
    return names["_fragment_for"]


def _top_level_id(path):
    """The fragment's own `id:` line, or None."""
    try:
        with open(path) as handle:
            for line in handle:
                if line.startswith("id:"):
                    return line.split(":", 1)[1].strip()
    except (IOError, OSError):
        return None
    return None


def main():
    home = tempfile.mkdtemp(prefix="heron-cap-")
    os.environ["HERON_KNOWLEDGE"] = home

    import heron_scope as SCOPE
    import heron_capability as CAP

    try:
        SCOPE.rebuild()
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            CAP.rebuild(store)

            print("The real library resolves")
            got = CAP.resolve(store, "FILTER_ELEMENTS_BY_CATEGORY")
            check(got is not None and got.providers == ["FRG-ELE-001"],
                  "FILTER_ELEMENTS_BY_CATEGORY -> %s"
                  % (got.providers if got else "nothing"))
            check(got.risk == "READ", "its risk is READ, derived from the fragment")

            print()
            print("1. A SECOND provider changes no call site")
            # This is the call site. It is written once and never edited again.
            def call_site():
                return CAP.best_provider(store, "FILTER_ELEMENTS_BY_CATEGORY")

            # THE FIXTURE NOW SAYS WHAT IT MEANS. This block's claim is that
            # TRUST decides, and it needs a DRAFT original and a PROVEN
            # newcomer. It used to get the DRAFT half BY ACCIDENT, from
            # whatever status FRG-ELE-001 happened to ship with - and on
            # 2026-09-13 that fragment was proved against a real model and
            # promoted, so both providers were PROVEN, the newcomer outranked
            # nothing, and this check failed against a library that was
            # correct. Same shape as test_graph and test_reachable on
            # 2026-09-12. The store here is a throwaway in a temp directory,
            # so setting the status is a fixture and touches no fragment on
            # disk - and the claim below is unchanged and still fails if
            # trust stops deciding.
            store.execute("UPDATE fragments SET status = 'DRAFT' "
                          "WHERE id = 'FRG-ELE-001'")
            store.db.commit()
            CAP.rebuild(store)

            before = call_site()
            add(store, "FRG-ELE-777", "FILTER_ELEMENTS_BY_CATEGORY",
                status="PROVEN", risk="READ", domain="revit.elements")
            CAP.rebuild(store)
            after = call_site()

            check(before == "FRG-ELE-001", "before, it resolved to the original")
            check(after == "FRG-ELE-777",
                  "after, it resolves to the PROVEN one - trust decides, and "
                  "the call site is the same line of code")
            got = CAP.resolve(store, "FILTER_ELEMENTS_BY_CATEGORY")
            check(len(got.providers) == 2, "both are known, in trust order: %s"
                  % ", ".join(got.providers))

            print()
            print("2. Remove the first provider and it still resolves")
            store.execute("DELETE FROM fragments WHERE id = 'FRG-ELE-001'")
            store.db.commit()
            check(call_site() == "FRG-ELE-777",
                  "the same call site answers, with the survivor")

            print()
            print("3. A capability with no provider IS the gap")
            CAP.want(store, "TRACE_DUCT_SYSTEM", "a skill needs it")
            missing = CAP.gaps(store)
            check(any(n == "TRACE_DUCT_SYSTEM" for n, _w in missing),
                  "something wanted and unprovided is reported as a gap")
            check(CAP.resolve(store, "TRACE_DUCT_SYSTEM") is None,
                  "and resolving it returns nothing rather than a near miss")

            add(store, "FRG-MEP-900", "TRACE_DUCT_SYSTEM", domain="revit.mep")
            CAP.rebuild(store)
            missing = CAP.gaps(store)
            check(not any(n == "TRACE_DUCT_SYSTEM" for n, _w in missing),
                  "build a provider and the gap closes by itself - no list to "
                  "keep in step")

            print()
            print("3b. every reason for wanting it is kept - row 5b-94")
            # `want()` is what turns "we have no fragment for that" from a
            # silence into a finding, and it used to keep only the LAST
            # caller's reason. Measured: three different things wanting one
            # capability left one sentence, and the one that survived was
            # `heron_brain.resolve()`'s generic "asked for by name" - so one
            # person asking erased which skills were blocked. The more people
            # asked, the less the report could say about who needed it.
            CAP.want(store, "TRACE_SYSTEM_TEMPERATURE", "needed by skill alpha")
            CAP.want(store, "TRACE_SYSTEM_TEMPERATURE", "needed by skill beta")
            CAP.want(store, "TRACE_SYSTEM_TEMPERATURE",
                     "asked for by name and no fragment provides it")
            CAP.want(store, "TRACE_SYSTEM_TEMPERATURE", "needed by skill alpha")
            said = dict(CAP.gaps(store)).get("TRACE_SYSTEM_TEMPERATURE", "")
            for one in ("alpha", "beta", "asked for by name"):
                check(one in said,
                      "the reason naming %r survived (%r)" % (one, said[:70]))
            reasons = getattr(CAP, "wanted_by", lambda w: [w])(said)
            check(len(reasons) == 3,
                  "three distinct reasons, and the repeat did not make a "
                  "fourth (%d)" % len(reasons))
            check(said.count("alpha") == 1,
                  "a caller looping over every skill does not grow the cell "
                  "every run")

            print()
            print("4. Risk is derived, and disagreement is a DEFECT")
            add(store, "FRG-SEL-901", "MOVE_THINGS", risk="MODIFY",
                kind="action", domain="revit.geo")
            CAP.rebuild(store)
            check(CAP.resolve(store, "MOVE_THINGS").risk == "MODIFY",
                  "one MODIFY provider makes the capability MODIFY")

            add(store, "FRG-SEL-902", "MOVE_THINGS", risk="READ",
                kind="action", domain="revit.geo")
            CAP.rebuild(store)
            check(CAP.resolve(store, "MOVE_THINGS").risk == "MODIFY",
                  "adding a READ provider does NOT soften it - the highest "
                  "risk wins, because the caller must plan for the worst")
            wrong = CAP.problems(store)
            check(any("DIFFERENT risks" in p for p in wrong),
                  "and the disagreement is REPORTED: %s"
                  % [p for p in wrong if "DIFFERENT" in p][0][:70])

            print()
            print("  ..providers of different SHAPES are a defect too")
            add(store, "FRG-QA-903", "TRACE_DUCT_SYSTEM", kind="action",
                domain="revit.mep")
            CAP.rebuild(store)
            wrong = CAP.problems(store)
            check(any("One capability, one" in p for p in wrong),
                  "a filter and an action cannot be one capability - a caller "
                  "composing against it cannot know which it gets")

            print()
            print("5. Platform support is an INTERSECTION, not a union")
            add(store, "FRG-VIEW-910", "SHOW_A_THING", revit="2020,2024",
                domain="revit.view")
            CAP.rebuild(store)
            check(CAP.resolve(store, "SHOW_A_THING").revit == ["2020", "2024"],
                  "one provider: what it supports")

            add(store, "FRG-VIEW-911", "SHOW_A_THING", revit="2024,2027",
                domain="revit.view")
            CAP.rebuild(store)
            both = CAP.resolve(store, "SHOW_A_THING").revit
            check(both == ["2024"],
                  "two providers: only what BOTH support (%s). A union would "
                  "claim 2027 and then hand back a provider that fails there"
                  % ", ".join(both))

            print()
            print("6. The version filter reaches resolution too")
            only_2027 = CAP.resolve(store, "SHOW_A_THING", revit="2027")
            check(only_2027 is not None and
                  only_2027.providers == ["FRG-VIEW-911"],
                  "asking on 2027 returns only the provider that supports it")
            none_2021 = CAP.resolve(store, "SHOW_A_THING", revit="2021")
            check(none_2021 is None,
                  "and on 2021, where neither works, it returns nothing "
                  "rather than a provider that would fail")

            print()
            print("7. The fragment's FILE caps the status, never the index "
                  "(5b-189)")
            import heron_search as SEARCH
            draft = None
            for folder in sorted(os.listdir(CAP.FRAG.FRAGMENTS_DIR)):
                fid = _top_level_id(os.path.join(
                    CAP.FRAG.FRAGMENTS_DIR, folder, "fragment.yaml"))
                if fid and SEARCH.disk_status(fid) == "DRAFT":
                    draft = fid
                    break
            if draft is None:
                check(False, "no DRAFT fragment on disk to stage the case with")
            else:
                # A stale index: the store vouches PROVEN, the file says DRAFT.
                add(store, draft, "STALE_INDEX_CASE", status="PROVEN")
                stale = CAP.resolve(store, "STALE_INDEX_CASE")
                check(stale is not None and stale.status == "DRAFT",
                      "index says PROVEN, %s's file says DRAFT -> %s"
                      % (draft, stale.status if stale else "nothing"))
                check(stale is not None and
                      stale.rows[0]["status"] == "DRAFT",
                      "and the provider row says DRAFT too")

            print()
            print("8. Two providers at one status: the newer version first, "
                  "then the id (5b-1862)")
            # The docstring says trust, then version newest first, then id;
            # the sort had no version in it, so FRG-VER-001 at version 2 came
            # before FRG-VER-002 at version 5 on the id alone.
            cards = {}
            for fid, version in (("FRG-VER-001", "2"), ("FRG-VER-002", "5"),
                                 ("FRG-VER-003", None)):
                folder = os.path.join(home, "cards", fid)
                os.makedirs(folder)
                with open(os.path.join(folder, "fragment.yaml"), "w") as handle:
                    handle.write("heron-status: PROVEN\nid: %s\n" % fid
                                 + ("version: %s\n" % version if version else ""))
                cards[fid] = folder
                add(store, fid, "VERSIONED_CASE", status="PROVEN", folder=folder)
            add(store, "FRG-VER-000", "VERSIONED_CASE", status="DRAFT",
                folder=cards["FRG-VER-002"])
            got = CAP.resolve(store, "VERSIONED_CASE")
            order = got.providers if got else []
            check(order[:1] == ["FRG-VER-002"],
                  "version 5 is chosen over version 2 at the same status (%s)"
                  % ", ".join(order))
            check(order == ["FRG-VER-002", "FRG-VER-001", "FRG-VER-003",
                            "FRG-VER-000"],
                  "then version 2, then the card with no version, and the "
                  "DRAFT last whatever its version - trust first (%s)"
                  % ", ".join(order))

            print()
            print("8b. The cards are read once for a call, not once a capability")
            # heron_capabilities asked for every capability and each ask walked
            # every card: 42 of its 45 seconds on the owner's PC.
            walks, walk = [], SEARCH._disk_signature

            def counted(root=None):
                walks.append(1)
                return walk(root)

            SEARCH._disk_signature = counted
            try:
                one_call = SCOPE.open_scope(SCOPE.GLOBAL)
                try:
                    names = sorted(set(r["capability"] for r in one_call.fragments()))[:25]
                    found = [CAP.resolve(one_call, n) for n in names]
                finally:
                    one_call.close()
                check(len(found) == 25 and all(found) and len(walks) == 1,
                      "25 capabilities asked for in one call: the cards walked %d time(s)" % len(walks))
                next_call = SCOPE.open_scope(SCOPE.GLOBAL)
                try:
                    CAP.resolve(next_call, names[0])
                finally:
                    next_call.close()
                check(len(walks) == 2, "and the next call reads them again (%d)" % len(walks))
            finally:
                SEARCH._disk_signature = walk

            print()
            print("8c. A lookup with nothing new to write waits for no writer (#2181)")
            CAP.rebuild(store)
            writer = sqlite3.connect(store.path, timeout=1)
            waiting = SCOPE.open_scope(SCOPE.GLOBAL)
            try:
                waiting.db.execute("PRAGMA busy_timeout = 200")
                writer.execute("BEGIN IMMEDIATE")
                try:
                    said = "%d capabilities" % CAP.rebuild(waiting)
                except sqlite3.OperationalError as why:
                    said = str(why)
                check(said.endswith("capabilities"),
                      "opened and answered while another program is writing: %s" % said)
            finally:
                writer.rollback()
                writer.close()
                waiting.close()

            print()
            print("9. The revit_ doors choose the provider resolve chooses "
                  "(5b-1131)")
            # The doors' _fragment_for took the first card IN FOLDER-NAME
            # ORDER whose capability matched, whatever its status; resolve
            # orders by trust, then version, then id. Read from the server's
            # own source and run over a fixture library - the MCP SDK is not
            # needed to read it - and asked of the same cards resolve is.
            doors = _door_chooser(os.path.join(home, "repo"))
            library = os.path.join(home, "repo", "brain", "fragments")
            for folder, fid, status, version, case in (
                    ("aaa-draft-newest", "FRG-TWO-009", "DRAFT", "9", "TWO_CASE"),
                    ("mmm-proven-older", "FRG-TWO-001", "PROVEN", "2", "TWO_CASE"),
                    ("zzz-proven-newer", "FRG-TWO-002", "PROVEN", "5", "TWO_CASE"),
                    ("aaa-tie-later-id", "FRG-TIE-002", "PROVEN", "3", "TIE_CASE"),
                    ("zzz-tie-first-id", "FRG-TIE-001", "PROVEN", "3", "TIE_CASE"),
                    ("only-one", "FRG-ONE-001", "DRAFT", "1", "ONE_CASE")):
                path = os.path.join(library, folder)
                os.makedirs(path)
                with open(os.path.join(path, "fragment.yaml"), "w") as handle:
                    handle.write("id: %s\ncapability: %s\nheron-status: %s\n"
                                 "version: %s\n" % (fid, case, status, version))
                add(store, fid, case, status=status, folder=path)
            for case, want, what in (
                    ("TWO_CASE", "zzz-proven-newer",
                     "a PROVEN card over a DRAFT that sorts first by name, and the "
                     "newer of two PROVEN"),
                    ("TIE_CASE", "zzz-tie-first-id",
                     "two PROVEN at one version: the first id, not the first folder"),
                    ("ONE_CASE", "only-one", "one provider: that one, whatever it is")):
                got = doors(case)
                chosen = CAP.resolve(store, case)
                agreed = (chosen is not None and got[0] is not None
                          and _top_level_id(os.path.join(library, got[0], "fragment.yaml"))
                          == chosen.providers[0])
                check(got[0] == want and agreed,
                      "%s -> the doors take %s, resolve %s" % (
                          what, got[0], chosen.providers[0] if chosen else "nothing"))

            print()
            print("10. Two cards for one job: the doors skip one that does not "
                  "claim the Revit in front (5b-1131)")
            # The owner, 2026-11-21: "yes skip it and take the next card".
            # resolve drops a provider that does not claim the release it is
            # given; the doors did not look at a card's releases at all, so
            # with the newer card on 2020 only and Revit 2024 in front, they
            # sent the 2020 card and Revit's compile answered.
            for folder, fid, version, revit in (
                    ("aaa-rel-newer-2020", "FRG-REL-002", "9", "2020"),
                    ("zzz-rel-older-2024", "FRG-REL-001", "2", "2024")):
                path = os.path.join(library, folder)
                os.makedirs(path)
                with open(os.path.join(path, "fragment.yaml"), "w") as handle:
                    handle.write('id: %s\ncapability: REL_CASE\nheron-status: PROVEN\n'
                                 'version: %s\nrevit: ["%s"]\n' % (fid, version, revit))
                add(store, fid, "REL_CASE", status="PROVEN", folder=path, revit=revit)
            repo = os.path.join(home, "repo")
            for front, want, what in (
                    ("2024", "zzz-rel-older-2024",
                     "Revit 2024 in front: the newer card claims only 2020, so the next"),
                    ("2020", "aaa-rel-newer-2020",
                     "Revit 2020 in front: the newer card claims it, so that one"),
                    (None, "aaa-rel-newer-2020",
                     "the Revit in front not known: the order alone, as before"),
                    ("2027", "aaa-rel-newer-2020",
                     "neither card claims the Revit in front: the order alone - sent, "
                     "and Revit's compile answers, as with one card")):
                got = _door_chooser(repo, in_front=front)("REL_CASE")
                chosen = CAP.resolve(store, "REL_CASE", revit=front) if front in (
                    "2020", "2024") else None
                agreed = chosen is None or (
                    _top_level_id(os.path.join(library, got[0] or "", "fragment.yaml"))
                    == chosen.providers[0])
                check(got[0] == want and agreed,
                      "%s -> the doors take %s%s" % (
                          what, got[0],
                          ", resolve %s" % chosen.providers[0] if chosen else ""))
            got = _door_chooser(repo, in_front="2024")("ONE_CASE")
            check(got[0] == "only-one",
                  "one card is sent whatever it claims, as before -> %s" % got[0])
        finally:
            store.close()
    finally:
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1

    print("PASSED - providers can be added, replaced and removed without a")
    print("call site changing, and a capability nobody provides is the gap.")
    print()
    print("It proves nothing about whether a provider WORKS. Resolution")
    print("returning a fragment and that fragment doing the job are separate")
    print("claims, and only the first is tested here.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
