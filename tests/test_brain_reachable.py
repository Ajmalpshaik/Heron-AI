#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Phase 2's third definition-of-done clause: the host resolves through
capabilities rather than agent names. Runs without Revit.

    python tests/test_brain_reachable.py

WHAT IT PROVES
  1. The brain answers from the MCP side at all - which it could not before
     this seam existed, when eight modules sat imported by nothing but their
     own tests.
  2. A capability nobody provides IS the gap, through the seam.
  3. The Revit version filter is still a WALL through the seam - not demoted,
     absent - and the answer says which case it is.
  4. THE ACCEPTANCE TEST: add a better provider and the call site does not
     change; delete the original and the same call still answers. That is
     Step 12's own test, re-run one layer up, where the host actually sits.
  4b. A STORE THAT IS NOT THIS CHECKOUT'S LIBRARY SAYS SO: a card with no
     row and a row with no card are counted and named on the lookup, with a
     rebuild only where one cannot spread unmerged work (row 5b-233) - and a
     warm lookup still opens no card file and walks the cards once (5b-271).
  5. Every brain tool is declared READ and reaches no bridge operation, so
     none of them can touch a model.
  6. Every tool the server declares is in the registry, and every brain tool
     tells the caller it cannot RUN what it resolved.
  7. With nowhere to keep knowledge it REFUSES, rather than answering with
     an empty catalogue - "knows nothing" and "cannot read what it knows"
     send a user in opposite directions.
  8. THE STORE IS PREPARED BEFORE ANYBODY ASKS: warm_store() builds a
     private store on its own thread, once; a question arriving meanwhile
     waits for it; and it is never started from a branch or a worktree.

WHAT IT CANNOT DO
  It does not import the MCP server. So clause 6 reads the server as TEXT, the
  same technique test_tool_registry.py uses on the C# and for the same reason -
  something has to look at both sides when they cannot import each other. It
  proves the tools are declared and worded, never that an SDK serves them.

  THAT LIMIT IS NOW COVERED ELSEWHERE, and the gap it left was not theoretical.
  tests/test_mcp_serves.py installs the missing half: it imports the server
  against a real SDK and reads the SDK's own registry. Written 2026-08-31,
  it immediately found that the server could not be imported at all under the
  current SDK major - a defect this file's text read could not have seen, and
  by construction never could. A test that names its own limit is doing its
  job; a limit nobody ever covers is where the next defect lives.

  And none of it says a fragment WORKS. Resolution returning a capability and
  that capability doing the job are separate claims, and only the first is
  tested here.
"""

import io
import os
import re
import shutil
import sys
import tempfile
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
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


def add_provider(store, fid, capability, status="DRAFT", risk="READ",
                 revit="2020,2024", kind="filter", domain="test"):
    """A second way of doing something. Inserted directly, because what is
    being tested is that the CALLER does not change - not how it got there."""
    store.execute(
        "INSERT OR REPLACE INTO fragments (id, capability, semantic_identity, "
        "kind, status, domain, risk, folder, revit) VALUES (?,?,?,?,?,?,?,?,?)",
        (fid, capability, "does %s" % capability, kind, status, domain,
         risk, "x", revit))
    store.db.commit()


def walked_once_a_folder():
    """Take the disk fingerprint of a cards folder once in this run.

    WHERE THIS SUITE'S TIME WENT (issue #2206, measured 2026-12-26): 160 of 254
    seconds under the profiler. heron_search.disk_status() asks every card's
    modified time again for each capability resolved - 1,796 times here, over
    every card - to see whether a card changed since. This suite writes to its
    own store and never to a card, so each answer after the first is the same
    one, and no check below asks about that walk. A suite that edits a card
    must not use this."""
    import heron_fragment as FRAG
    import heron_search as SEARCH
    walk, taken = SEARCH._disk_signature, {}

    def once(root=None):
        folder = root or FRAG.FRAGMENTS_DIR
        if folder not in taken:
            taken[folder] = walk(root)
        return taken[folder]

    SEARCH._disk_signature = once


def main():
    home = tempfile.mkdtemp(prefix="heron-reach-")
    os.environ["HERON_KNOWLEDGE"] = home

    import heron_brain as BRAIN
    import heron_tools as TOOLS
    import heron_scope as SCOPE
    walked_once_a_folder()

    try:
        # --- 1. it answers at all ------------------------------------------
        print("The brain, reached from the MCP side")
        found = BRAIN.catalogue()
        check(len(found["skills"]) >= 10,
              "the catalogue names %d skill(s) - before this seam, no tool "
              "could see one" % len(found["skills"]))
        check(any(s.get("parts_provided") for s in found["skills"]),
              "at least one skill has every capability it needs")
        # Row 132: the key said "ready" and the health line printed "N ready"
        # - a statement about the skill, when all it holds is that a card on
        # disk claims each part. Neither may come back.
        check(all("ready" not in s for s in found["skills"]),
              "no skill row carries a 'ready' key - it is 'parts_provided' "
              "(row 132)")
        with io.open(os.path.join(ROOT, "mcp", "server", "heron_diagnose.py"),
                     encoding="utf-8") as fh:
            diagnose = fh.read()
        check(not re.search(r"known, %d ready", diagnose),
              "the health line never says a job is 'ready' - it says 'with "
              "every part provided' (row 132)")
        check(not found["problems"],
              "no provider disagrees with another about risk or shape")

        # --- 2. the gap names itself ----------------------------------------
        print()
        print("A capability nobody provides")
        # The seven capabilities that were missing were written on 2026-08-29,
        # so the real library reports NO gaps - and asserting that it has one
        # would be asserting the work is unfinished. What still has to hold is
        # that an unprovided capability RESOLVES TO NOTHING rather than to an
        # error or to a plausible wrong provider, which is tested with a name
        # nothing will ever provide.
        gaps = dict(found["gaps"])
        check(not gaps,
              "no capability is wanted and unprovided - all %d skills are "
              "fully provided" % len(found["skills"]))
        missing = BRAIN.resolve("NO_SUCH_CAPABILITY_EXISTS")
        check(missing["providers"] == [] and not missing["known"],
              "a capability nobody provides resolves to NO PROVIDER rather "
              "than to an error - the absence IS the answer")
        check(not missing.get("blocked_by_version"),
              "and it is not mistaken for a version refusal, which would send "
              "the reader looking for a fragment that does not exist")
        # AND ASKING WROTE SOMETHING DOWN (D-63, FRAGMENT-ISSUES 5b-1165): the
        # name is noted as wanted, in the store. That is by decision; it is
        # why the tool's description may not say "It touches nothing", which
        # section 6 below reads.
        noted = None
        opened = getattr(BRAIN, "_Open", None)
        if opened is not None:
            with opened() as store:
                noted = store.execute(
                    "SELECT why FROM capabilities_wanted WHERE name = ?",
                    ("NO_SUCH_CAPABILITY_EXISTS",)).fetchone()
        check(noted is not None and "asked for by name" in str(noted[0]),
              "and the name asked for is noted as WANTED in the knowledge store "
              "(D-63) - so resolving is not 'touching nothing'")

        # --- 3. the wall ----------------------------------------------------
        print()
        print("The Revit version filter, through the seam")
        blocked = BRAIN.resolve("FILTER_ELEMENTS_BY_CATEGORY", revit="2019")
        check(blocked["providers"] == [],
              "on a release no provider declares, nothing is returned")
        check(blocked["blocked_by_version"],
              "and it is reported as a VERSION refusal, not as 'never heard "
              "of it' - the two send a user in opposite directions")

        looked = BRAIN.lookup("select all ducts", revit="2019")
        check(looked["capability"] is None,
              "a lookup on 2019 resolves to nothing, however well the words "
              "match - the wall has no door in it for a good match")
        check(any("Revit" in e["reason"] for e in looked["excluded"]),
              "the excluded fragments are reported with the reason, so "
              "'found nothing' is never confused with 'not for this release'")

        # --- the ordinary case still works ----------------------------------
        ok = BRAIN.lookup("select all ducts", revit="2024")
        check(ok["capability"] == "FILTER_ELEMENTS_BY_CATEGORY",
              "on 2024 the same sentence resolves to %s" % ok["capability"])
        check(ok["route"] in ("identity", "cache", "hybrid"),
              "and it says which route answered (%s), because an exact "
              "phrasing and a ranked guess are not the same claim" % ok["route"])
        check(ok.get("risks_unreadable") is None,
              "and on an ordinary answer nothing is reported unreadable")
        check("store_drift" in ok and ok["store_drift"] is None,
              "and a store holding exactly this checkout's cards says nothing "
              "about them (%r)" % (ok.get("store_drift", "no such field"),))

        # --- A WARM LOOKUP READS NO FILE, AND THE COMPARISON COSTS NO WALK ---
        # Row 5b-271 took a lookup on the owner's PC from 1,321 file opens to
        # none; row 5b-233's comparison must not bring any back. Every file a
        # lookup opens is heard through the interpreter's own audit hook, and
        # every stat walk of the cards through the one function that takes
        # it. A file younger than RACY_NS is read on purpose - git's "racily
        # clean" rule - so one just written is not counted against this.
        warm_walks, warm_opened, warm_on = [], [], [False]

        def warm_heard(event, args):
            if warm_on[0] and event == "open":
                warm_opened.append(str(args[0]))

        listened = hasattr(sys, "addaudithook")
        if listened:
            sys.addaudithook(warm_heard)
        real_walk = SCOPE.cards_on_disk

        def warm_walk(folder=None):
            warm_walks.append(folder)
            return real_walk(folder)

        BRAIN.lookup("select all ducts", revit="2024")
        SCOPE.cards_on_disk = warm_walk
        warm_on[0] = True
        try:
            BRAIN.lookup("select all ducts", revit="2024")
        finally:
            warm_on[0] = False
            SCOPE.cards_on_disk = real_walk
        import heron_fragment as FRAG
        racy = getattr(FRAG, "RACY_NS", 2 * 10 ** 9) / 1e9
        cards = os.path.normcase(os.path.abspath(FRAG.FRAGMENTS_DIR))
        settled = [p for p in warm_opened
                   if os.path.normcase(os.path.abspath(p)).startswith(cards)
                   and os.path.exists(p)
                   and time.time() - os.path.getmtime(p) > racy]
        if listened:
            check(not settled,
                  "a warm lookup with nothing moved opens no card or "
                  "implementation file (%d: %s)"
                  % (len(settled), ", ".join(settled[:3])))
        else:
            print("  (not run: this Python has no audit hook to hear opens)")
        check(len(warm_walks) == 1,
              "and stat-walks the cards ONCE - saying what the store does not "
              "hold reuses the walk refresh() took (%d walk(s))"
              % len(warm_walks))

        # --- A RISK COLUMN NOBODY COULD READ IS NOT A CLEAN ANSWER ----------
        # The block that fills these risks used to end `except Exception:
        # risks = {}` and say nothing. With no risks, the server's "a question
        # answered by something that writes" warning finds nothing above READ
        # and prints nothing - a silent pass that looks exactly like a clean
        # one, in the single case that block exists to reveal.
        # FRAGMENT-ISSUES section 5b, row 35.
        # _risks is patched rather than store.fragments, because retrieval
        # calls store.fragments too - breaking it would break the whole
        # lookup instead of the one read this check is about.
        real_risks = BRAIN._risks

        def refuses(_store):
            raise RuntimeError("the fragments table would not open")

        BRAIN._risks = refuses
        try:
            hurt = BRAIN.lookup("select all ducts", revit="2024")
        finally:
            BRAIN._risks = real_risks
        check(hurt.get("risks_unreadable"),
              "when the risks cannot be read the answer SAYS so rather than "
              "reporting every fragment as risk None")
        check("would not open" in (hurt.get("risks_unreadable") or ""),
              "and it carries the reason, not just a flag")

        # --- 3b. the Context Manager, through the same seam -----------------
        # It is here because of what its own tooling found on the day it was
        # built: measure-routes.py established that heron_search.remember() is
        # called from a test and nowhere else, so the utterance cache can never
        # fill (Q-43). A Context Manager reachable only from a command line
        # would be that mistake again, in the same week. This check is what
        # says it is reachable.
        print()
        print("The Context Manager, through the seam")
        packet = BRAIN.context("select all ducts", revit="2024")
        check(packet["carried"] == packet["budget"][:len(packet["carried"])]
              and set(packet["carried"]) <= set(packet["budget"]),
              "every part carried is inside the path's budget (%s)"
              % ", ".join(packet["carried"]))
        check(packet["parts"] and all(p["source"] for p in packet["parts"]),
              "every part says where it came from - docs/19 s1 asks for that "
              "and a part that cannot say cannot be checked when it is wrong")
        check(packet["parts"][0]["kind"] == "request",
              "the request comes first, always")
        check(all(p["body"] is None for p in packet["parts"]),
              "bodies are withheld unless full=True - the packet's SHAPE is "
              "cheap to look at and its contents are not")

        assumed = BRAIN.context("some wording nobody ever declared")
        check(assumed["assumed_path"],
              "an unclassified request is MARKED assumed - D-01 puts intent "
              "in the host and a default must never read as a decision")

        # DEPTH, AND THE MARKER THAT HAS TO REACH THE CALLER WHO ASKED FOR IT.
        #
        # The seam returned `depth` and a per-part `cut` from the day depth was
        # built and the MCP tool's render loop printed NEITHER - so the CLI
        # told a person what had been left out and the host was told nothing.
        # A shorter packet that reads exactly like a complete one is D-52's
        # plausible zero at the surface where it matters most. Found by a
        # security review of the depth change, as its one non-security note.
        check(packet["depth"] == "full"
              and not any(p["cut"] for p in packet["parts"]),
              "a full packet reports depth 'full' and NO cut on any part, so "
              "the marker means something when it does appear")

        shallow = BRAIN.context("select all ducts", revit="2024",
                                path="generation", depth="abstract")
        deep = BRAIN.context("select all ducts", revit="2024",
                             path="generation")
        check(shallow["size"] < deep["size"],
              "an abstract packet is smaller than a full one (%d < %d "
              "characters)" % (shallow["size"], deep["size"]))
        cuts = [p for p in shallow["parts"] if p["cut"]]
        check(shallow["depth"] == "abstract" and cuts,
              "and it says so, per part: %d part(s) report what they lost"
              % len(cuts))
        check(all("of" in p["cut"] and "not carried" in p["cut"] for p in cuts),
              "each cut says HOW MUCH was left out, not merely that some was")

        said = [p for p in shallow["parts"] if p["kind"] == "request"]
        deep_said = [p for p in deep["parts"] if p["kind"] == "request"]
        check(said and deep_said and said[0]["size"] == deep_said[0]["size"]
              and not said[0]["cut"],
              "THE REQUEST IS THE SAME SIZE AT EVERY DEPTH AND IS NEVER CUT - "
              "it is what a shortener takes first and the one thing that may "
              "never be shortened")

        bad_depth = None
        try:
            BRAIN.context("select all ducts", depth="tiny")
        except ValueError as why:
            bad_depth = str(why)
        check(bad_depth is not None and "not a depth" in bad_depth,
              "an unknown depth is a ValueError naming the three that exist, "
              "not a silently ignored argument")

        refused = None
        try:
            BRAIN.context("check this against our standard", path="standards")
        except BRAIN.ContextRefused as why:
            refused = str(why)
        check(refused is not None and "clause" in refused,
              "a path whose source does not exist raises ContextRefused, "
              "naming the source rather than returning a packet three quarters "
              "of what it claims")

        # A REFUSAL IS NOT A FAULT, and until ContextRefused existed the tool
        # caught Exception and called all of it a refusal - so a TypeError
        # would have been reported to the caller as "Heron refused", a
        # sentence about a decision Heron never made.
        wrong_path = None
        try:
            BRAIN.context("anything", path="nonsense")
        except BRAIN.ContextRefused:
            wrong_path = "refused"
        except ValueError as why:
            wrong_path = str(why)
        check(wrong_path and "not a path" in str(wrong_path),
              "an unknown path is a ValueError naming the four that exist, "
              "NOT a refusal - the caller made a mistake, Heron did not "
              "decline")

        # --- 4. THE ACCEPTANCE TEST, and it MUTATES the library --------------
        # Deliberately last of the brain checks: it adds a provider and
        # deletes another, so anything reading the library as it ships has
        # to run before it. Written the other way round first, and the
        # lookup above then resolved to a different capability - which was
        # the retirement working and the test being wrong about the order.
        print()
        print("Add a provider, retire a provider - and the call site is one line")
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
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            store.execute("UPDATE fragments SET status = 'DRAFT' "
                          "WHERE id = 'FRG-ELE-001'")
            store.db.commit()
        finally:
            store.close()

        first = BRAIN.resolve("FILTER_ELEMENTS_BY_CATEGORY", revit="2024")
        check(first["providers"][0]["id"] == "FRG-ELE-001",
              "FILTER_ELEMENTS_BY_CATEGORY resolves to %s"
              % first["providers"][0]["id"])

        store = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            add_provider(store, "FRG-TEST-002", "FILTER_ELEMENTS_BY_CATEGORY",
                         status="PROVEN", revit="2020,2024")
        finally:
            store.close()

        second = BRAIN.resolve("FILTER_ELEMENTS_BY_CATEGORY", revit="2024")
        check(second["providers"][0]["id"] == "FRG-TEST-002",
              "a PROVEN provider now answers first - and the call above is "
              "the SAME LINE, because it named a capability and not a fragment")
        check(len(second["providers"]) == 2,
              "both providers are offered, most trusted first")

        store = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            store.execute("DELETE FROM fragments WHERE id = 'FRG-ELE-001'")
            store.db.commit()
        finally:
            store.close()

        third = BRAIN.resolve("FILTER_ELEMENTS_BY_CATEGORY", revit="2024")
        check(third["providers"] and third["providers"][0]["id"] == "FRG-TEST-002",
              "delete the original and the same call still answers - nothing "
              "above ever knew which fragment it was getting")

        # --- 4b. A STORE THAT IS NOT THIS CHECKOUT'S LIBRARY SAYS SO ---------
        # FRAGMENT-ISSUES row 5b-233. The store now lacks FRG-ELE-001, whose
        # card is on disk, and holds FRG-TEST-002, whose "folder" is x - one
        # of each way a store and its checkout part company, and the shape
        # of 2026-09-27: a worktree's new card not offered to its own chat,
        # then - the shared store rebuilt from that branch - every chat
        # offered one main did not hold. refresh() puts neither right, on
        # purpose, so the lookup has to say it.
        print()
        print("A store that does not hold this checkout's cards says so")
        said = BRAIN.lookup("select all ducts", revit="2024").get(
            "store_drift") or ""
        check("1 card(s) in this checkout are not in it" in said
              and "filter-elements-by-category" in said,
              "a card on disk with no row is counted and named (%r)" % said)
        check("1 fragment(s) in it have no card here" in said and "(x)" in said,
              "and a row with no card on disk is counted and named")
        check("python brain/heron_scope.py --rebuild" in said,
              "and, the store being this checkout's own, it says a rebuild is "
              "needed and how")
        check(("HERON_KNOWLEDGE=%s" % home) in said,
              "naming the private store it means - run from a shell without "
              "this HERON_KNOWLEDGE, --rebuild would rebuild the shared one")

        # FROM WHERE A REBUILD WOULD SPREAD THIS CHECKOUT'S CARDS - a worktree,
        # or a branch, on the store every chat shares - rebuilding is row
        # 5b-233's other half, so the sentence must not tell anybody to.
        real_allowed = BRAIN._store_warm_allowed
        BRAIN._store_warm_allowed = lambda: False
        try:
            shared = BRAIN.lookup("select all ducts", revit="2024").get(
                "store_drift") or ""
        finally:
            BRAIN._store_warm_allowed = real_allowed
        check("HERON_KNOWLEDGE" in shared and "--rebuild" not in shared,
              "on the shared store from a checkout that is not main it says "
              "whose store it is and how to get one of this checkout's own - "
              "never to rebuild it from here (%r)" % shared)

        # --- 5. the tools cannot touch a model ------------------------------
        print()
        print("What the three tools are allowed to do")
        for name in ("heron_capabilities", "heron_resolve", "heron_lookup"):
            check(TOOLS.risk_of(name) == TOOLS.READ,
                  "%s is declared READ" % name)
            check(TOOLS.operation_of(name) is None,
                  "%s reaches no bridge operation, so it cannot touch a model"
                  % name)
            check(not TOOLS.writes(name), "%s cannot write" % name)

        # --- 6. declared, and honest about what it cannot do ----------------
        print()
        print("The server's own declarations, read as text")
        server = TOOLS.server_text()
        declared = set(re.findall(r"@server\.tool\(\)\s*\ndef\s+(\w+)", server))
        check(declared == set(TOOLS.TOOLS),
              "every tool the server declares is in the registry and vice "
              "versa (%d)" % len(declared))

        # Each brain tool must SAY it cannot run what it resolved. There is no
        # executor - a fragment's C# has no route to Revit - and a host that
        # inferred otherwise would build a plan that fails at the last step.
        for name in ("heron_capabilities", "heron_resolve", "heron_lookup"):
            body = server.split("def %s(" % name, 1)[-1].split("@server.tool()")[0]
            # RE-BASED 2026-09-06, and the reason matters more than the check.
            # This looked for the constant _CANNOT_RUN, whose text said "a
            # fragment's code has no way to reach Revit". D-28's executor was
            # built that day and the sentence went false, so both the constant
            # and the claim were replaced by _cannot_run(), which says what is
            # now true: a READ fragment runs, a fragment that WRITES still
            # cannot reach Revit.
            #
            # The intent is unchanged - every brain tool must hand back the
            # limit along with the answer, so a plan is not built on something
            # that fails at its last step.
            check("_cannot_run()" in body,
                  "%s tells the caller what it still cannot RUN" % name)

        # WHAT heron_resolve SAYS OF ITSELF (FRAGMENT-ISSUES 5b-1165). Its
        # description said "It touches nothing and needs no Revit", and
        # section 2 above has just watched it note a want in the store.
        import ast
        described = ""
        for node in ast.walk(ast.parse(server)):
            if isinstance(node, ast.FunctionDef) and node.name == "heron_resolve":
                described = " ".join((ast.get_docstring(node) or "").split())
        check(bool(described) and "touches nothing" not in described,
              "heron_resolve's description no longer says it touches nothing")
        check("changes nothing in the model" in described and "needs no Revit" in described,
              "it says what is so: nothing in the MODEL changes, and it needs no Revit")
        check("noted as wanted" in described and "D-63" in described,
              "and that a capability nobody provides is noted as wanted (D-63)")
        # AND ITS REPLY SAYS THE SAME (FRAGMENT-ISSUES 5b-1511). For a name
        # nobody provides it answered "Heron keeps no second list of missing
        # things" - in the call that had just noted the name in one.
        body = ""
        for node in ast.walk(ast.parse(server)):
            if isinstance(node, ast.FunctionDef) and node.name == "heron_resolve":
                body = " ".join(ast.get_source_segment(server, node).split())
        check(bool(body) and "keeps no second list" not in body,
              "heron_resolve's reply no longer says Heron keeps no list of missing things")
        check("noted %s as wanted (D-63)" in body and 'found.get("known")' in body,
              "it says the name asked for was noted as wanted (D-63) - when no card "
              "declares it, the one case resolve notes")

        # --- 6b. a window that empties the trail is not an empty trail ------
        # ROW 5b-93, AND IT IS SECTION 7's ARGUMENT ONE TOOL ALONG. `gaps`
        # took a `days` with no floor, `since()` returned nothing for one
        # below 1, and the tool above turned that into "Heron has no record
        # of doing anything yet" - said to somebody whose trail is full. The
        # two answers send a user in opposite directions, which is exactly
        # what section 7 exists to prevent for the catalogue.
        print()
        print("When the window, not the trail, is empty")
        said = BRAIN.gaps(-7)
        check(said.get("refused") == "NOT_A_WINDOW",
              "a window of -7 days comes back REFUSED, as data")
        check("not a window" in (said.get("why") or ""),
              "and the reason says what was wrong with it, so the tool can "
              "put it in front of the user instead of a wrong sentence")
        check("found" not in said,
              "and it does NOT come back looking like an answer with nothing "
              "in it, which is the shape that read as 'never been asked'")
        for real in (None, 0, 7):
            ok = BRAIN.gaps(real)
            check("found" in ok,
                  "%r is still a real window and still answers" % (real,))

        # --- 8. the store is prepared before anybody asks ---------------------
        # Numbered after 7 and run before it, because 7 takes the knowledge
        # folder away. A FRESH folder, so the only thing that can have built
        # the store is the warm-up.
        print()
        print("The store, prepared at start-up rather than at the first question")
        import threading
        fresh = tempfile.mkdtemp(prefix="heron-warm-")
        kept = os.environ["HERON_KNOWLEDGE"]
        os.environ["HERON_KNOWLEDGE"] = fresh
        try:
            warm = getattr(BRAIN, "warm_store", None)
            check(warm is not None, "the brain has a store warm-up at all")
            if warm is not None:
                warm()
                thread = BRAIN._STORE_WARM[0]
                check(thread is not None,
                      "a private store is warmed - nobody else reads it")
                if thread is not None:
                    thread.join(300)
                probe = SCOPE.open_scope(SCOPE.GLOBAL)
                try:
                    built = probe.count()
                finally:
                    probe.close()
                check(built > 0,
                      "and when it finishes the store holds the library "
                      "(%d fragments) with nobody having asked" % built)
                warm()
                check(BRAIN._STORE_WARM[0] is thread,
                      "a second call starts nothing - it is once per process")

            preparing = getattr(BRAIN, "_PREPARING", None)
            check(preparing is not None, "there is one lock for preparing a store")
            if preparing is not None:
                done = []
                with preparing:
                    asker = threading.Thread(
                        target=lambda: done.append(BRAIN.catalogue()))
                    asker.start()
                    asker.join(1.0)
                    check(not done,
                          "a question that arrives while a preparation runs "
                          "WAITS for it, rather than doing the same work beside it")
                asker.join(120)
                check(done, "and is answered the moment the preparation ends")

            # ROW 5b-1522: THE WARM-UP TAKES THE LOCK BEFORE THE SERVER SERVES.
            # Until D-203 the warm-up first waited for a trained encoder, and a
            # lookup that slipped in during that wait prepared the store with
            # the other encoder; this section stood in for that wait. There is
            # one encoder now and no wait, and what is left of the finding is
            # the order: warm_store() returns only once its thread holds the
            # store's lock, so no lookup can arrive between the thread
            # starting and the lock being taken. Run again on the store
            # already built.
            holding = getattr(BRAIN, "_STORE_HOLDING", None)
            check(holding is not None,
                  "the warm-up says when its thread holds the lock (row 5b-1522)")
            if warm is not None and holding is not None:
                BRAIN._STORE_WARM[0] = None
                holding.clear()
                warm()
                check(holding.is_set(),
                      "and warm_store() returns only once it does - a lookup "
                      "arriving next is sure to wait (row 5b-1522)")
                thread = BRAIN._STORE_WARM[0]
                if thread is not None:
                    thread.join(120)
            check(not hasattr(BRAIN, "ENCODER_WAIT_S")
                  and "warmed(" not in io.open(BRAIN.__file__, encoding="utf-8").read(),
                  "and nothing waits for an encoder any more (D-203)")

            on_main = getattr(BRAIN._brain()[0], "on_main_branch", None)
            check(on_main is not None, "the branch is read without running git")
            if on_main is not None:
                tree = tempfile.mkdtemp(prefix="heron-head-")
                try:
                    check(on_main(tree), "an install with no git at all is warmed")
                    os.makedirs(os.path.join(tree, ".git"))
                    for head, want, what in (
                            ("ref: refs/heads/main\n", True,
                             "the main checkout on main - a modeller's chat - is warmed"),
                            ("ref: refs/heads/claude/x\n", False,
                             "on any other branch it is NOT: those cards may be unmerged"),
                            ("0123abcd\n", False, "nor on a detached HEAD")):
                        with io.open(os.path.join(tree, ".git", "HEAD"), "w") as fh:
                            fh.write(head)
                        check(on_main(tree) is want, what)
                    shutil.rmtree(os.path.join(tree, ".git"))
                    with io.open(os.path.join(tree, ".git"), "w") as fh:
                        fh.write("gitdir: elsewhere\n")
                    check(on_main(tree) is False,
                          "and a linked worktree, whose .git is a file, never is")
                finally:
                    shutil.rmtree(tree, ignore_errors=True)
        finally:
            os.environ["HERON_KNOWLEDGE"] = kept
            shutil.rmtree(fresh, ignore_errors=True)

        # --- 9. a job's METHOD is served, not left on disk -----------------
        # A new laptop's first "create a family" took 7+ minutes where the old
        # PC took 1-2: no tool named the method, so a chat with no memory of
        # Heron read brain/skills/family-creation.yaml and docs/43 off disk.
        print()
        print("A job with several steps hands over its method")
        if not hasattr(BRAIN, "method"):
            check(False, "heron_brain.method exists - without it a family's "
                         "method can only be read off disk")
        else:
            import heron_skill as SKILL

            def skill(sid, needs, said):
                return SKILL.Skill({"id": sid, "name": sid, "needs": needs,
                                    "utterances": said}, sid + ".yaml")
            jobs = [skill("box-job", ["MAKE_BOX", "LABEL_BOX"],
                          ["build a box family", "make a box"]),
                    skill("pipe-job", ["MAKE_PIPE"], ["route a pipe"])]
            picked = SKILL.methods_for(jobs, "create a box family",
                                       ["LABEL_BOX"])
            check([s.id for s in picked] == ["box-job"],
                  "a job is offered when it NEEDS a capability the lookup "
                  "returned and shares a word with the request")
            check(SKILL.methods_for(jobs, "route a pipe", ["LABEL_BOX"]) == [],
                  "shared words alone offer nothing - the link is the "
                  "capability, which is data, not a guess (D-01)")
            check(SKILL.methods_for(jobs, "paint the walls", ["MAKE_PIPE"]) == [],
                  "and a linked capability alone offers nothing either")
            # ROW 5b-650: "this" was made singular before it was dropped, so it
            # became "thi" - kept as a word - and every request saying "this"
            # shared a word with every method saying it.
            check("thi" not in SKILL._words("tag this view") and
                  "doe" not in SKILL._words("what does this feed"),
                  "a plain word is dropped before it is made singular - 'this' "
                  "is never 'thi', 'does' never 'doe' (5b-650)")
            plain = [skill("this-job", ["MAKE_PIPE"], ["do this now"])]
            check(SKILL.methods_for(plain, "paint this", ["MAKE_PIPE"]) == [],
                  "so 'this' alone links no request to a method")

            # ROW 5b-2090: one shared need was enough to link, so a method that
            # USES a tool along the way was offered beside every request for
            # it. A need under `not-offered-by` is still a need - served with
            # the method - and never a link; a skill without the field links
            # through every need, as before.
            held = SKILL.Skill({"id": "box-job", "name": "box-job",
                                "needs": ["MAKE_BOX", "DELETE_THING"],
                                "not-offered-by": ["DELETE_THING"],
                                "utterances": ["build a box family",
                                               "delete a spare box"]},
                               "box-job.yaml")
            check(SKILL.methods_for([held], "delete this box",
                                    ["DELETE_THING"]) == [],
                  "a need held back by not-offered-by offers nothing, though "
                  "the request shares a word (5b-2090)")
            check([s.id for s in SKILL.methods_for(
                [held], "make a box", ["DELETE_THING", "MAKE_BOX"])]
                  == ["box-job"] and "DELETE_THING" in held.needs(),
                  "while its other needs still offer it, and the one held "
                  "back is still one of its needs")
            same = SKILL.Skill(dict(held.data, **{"not-offered-by": []}),
                               "box-job.yaml")
            check([s.id for s in SKILL.methods_for(
                [same], "delete this box", ["DELETE_THING"])] == ["box-job"],
                  "and without the field the same need offers it, as before")

            # THE FOUR ORDINARY DUCT REQUESTS OF ROW 5b-2090 - "draw a duct ..."
            # from the owner's own test set, the other three from pull request
            # #1503's check of the family method. With its five
            # tools back in `needs`, family-creation is named beside
            # none of them. The capabilities are the ones the lookup returned
            # for these words on 2026-11-28 (lexical, main 119bc6ef); only the
            # skills decide here. "draw a duct ..." is an exact declared
            # phrasing, which the live lookup names no method beside, so it
            # is asked of methods_for directly.
            real = SKILL.load_all()[0].values()
            for said, returned in (
                    ("draw a duct from here to there", ["CREATE_MEP_RUNS"]),
                    ("delete this duct",
                     ["DELETE_ELEMENTS", "DELETE_ELEMENTS",
                      "FIND_DUPLICATE_ELEMENTS", "REMOVE_FAMILY_CONNECTOR",
                      "DISCONNECT_CONNECTORS", "REMOVE_MEP_INSULATION"]),
                    ("make a schedule of duct sizes",
                     ["EDIT_MEP_SIZES", "EDIT_MEP_SIZES", "GROUP_AND_COUNT",
                      "REPORT_DUCT_CONDUIT_SIZES", "AUTO_SIZE_MEP",
                      "CREATE_SCHEDULE"]),
                    ("create a section through these ducts",
                     ["CREATE_SECTION_VIEW", "CREATE_SECTION_VIEW",
                      "MOVE_VIEW_CUT_PLANE", "CREATE_DIMENSION",
                      "CREATE_ROOM_ELEVATIONS", "SET_MEP_JUSTIFICATION"])):
                named = [s.id for s in SKILL.methods_for(real, said, returned)]
                check("family-creation" not in named,
                      "%r does not name the family method - %s" % (said, named))
                live = [m["id"] for m in BRAIN.lookup(said).get("methods") or []]
                check("family-creation" not in live,
                      "nor does the live lookup - %s" % live)
            fam = dict((s.id, s) for s in real).get("family-creation")
            check(fam is not None and set(fam.not_offered_by()) <= set(fam.needs())
                  and {"CREATE_MEP_RUNS", "DELETE_ELEMENTS",
                       "REMOVE_FAMILY_CONNECTOR", "CREATE_SCHEDULE",
                       "CREATE_SECTION_VIEW"} <= set(fam.needs()),
                  "though the five are in its needs, served with it")

            got = BRAIN.method("family-creation")
            needs = SKILL.load_all()[0]["family-creation"].needs()
            check(got is not None and "REPORT_FAMILY_TEMPLATE" in got["purpose"]
                  and got["preconditions"],
                  "the family method arrives whole - its steps and what must "
                  "be true first")
            check(got is not None and [u["capability"] for u in got["uses"]]
                  == needs,
                  "with every capability it uses, in the skill's own order")
            # ROW 5b-1709: a casework family drawn in project coordinates came
            # out 45 mm short with its box reaching where nothing was drawn.
            # The forms are drawn from the origin planes, and their extents are
            # compared with those planes before the family is saved.
            steps = " ".join((got or {}).get("purpose", "").split())
            drawn = steps.find("IN THE FAMILY'S OWN COORDINATES, NEVER THE PROJECT'S")
            compared = steps.find("AND THE EXTENTS AGAINST THE ORIGIN PLANES")
            check(drawn >= 0 and compared > drawn and "5b-1709" in steps,
                  "family-creation draws every form from the family's origin planes and "
                  "compares the extents with them before saving (row 5b-1709)")
            listed = BRAIN.method("")
            check("family-creation" in [j["id"] for j in listed["jobs"]],
                  "an empty job lists every job by id")
            check(BRAIN.method("no-such-job") is None,
                  "and a job Heron does not have is None, not an empty method")

            asked = BRAIN.lookup("create a family")
            check([m["id"] for m in asked.get("methods") or []][:1]
                  == ["family-creation"],
                  "\"create a family\" names the family method first, beside "
                  "its one ranked capability - %s"
                  % [m["id"] for m in asked.get("methods") or []])

            # GENERAL NOTES, 2026-10-17 (row 5b-940). Row 5b-520's steps -
            # collect a view's notes, read them, edit, read again - sat in two
            # cards' comments and nothing served them as one job. The
            # capabilities are the ones the live lookup returned for these
            # words on the spelling backend on main c2dd2b8a; only the skills
            # decide here.
            everything = SKILL.load_all()[0].values()
            for said, returned in (
                    ("update the general notes and keep their numbering",
                     ["LIST_DATES_ON_SHEETS", "CREATE_WALL",
                      "EXTRACT_DATES_FROM_TEXT", "REFRESH_VIEW",
                      "EDIT_TEXT_VALUES"]),
                    ("update the general notes in the legend and keep the "
                     "numbering",
                     ["CREATE_LEGEND_VIEW", "CREATE_WALL", "MOVE_TO_RAY_HIT",
                      "EDIT_TEXT_VALUES", "EDIT_REVISION"]),
                    ("change the wording of the general notes but keep the "
                     "numbering",
                     ["EDIT_TEXT_VALUES", "CREATE_WALL", "MOVE_TO_RAY_HIT",
                      "READ_ELEMENT_PARAMETERS",
                      "EDIT_REVISION_NUMBERING_SEQUENCE"])):
                picked = [s.id for s in SKILL.methods_for(everything, said,
                                                          returned)]
                check(picked[:1] == ["update-general-notes"],
                      "\"%s\" names the general notes method first beside "
                      "the capabilities it reached - %s" % (said, picked))
            # A QUESTION ABOUT NOTES IS NOT OFFERED THE CHANGE. The method
            # leaves its read off `needs` for exactly this sentence.
            read = [s.id for s in SKILL.methods_for(
                everything, "read what the text notes in the open view say",
                ["READ_ELEMENT_PARAMETERS", "CREATE_TEXT_NOTE",
                 "EXTRACT_DATES_FROM_TEXT", "REPORT_SPOT_DIMENSIONS",
                 "READ_SCHEDULE_CONTENTS"])]
            check("update-general-notes" not in read,
                  "and a question that only reads the notes is not offered "
                  "it - %s" % read)
            said = ("change the wording of the general notes but keep the "
                    "numbering")
            offered = [m["id"] for m in
                       BRAIN.lookup(said).get("methods") or []]
            check(offered[:1] == ["update-general-notes"],
                  "the live lookup names it first too - %s" % offered)

            notes = BRAIN.method("update-general-notes")
            # Read as words: a step's own lines keep their breaks in the YAML.
            steps = " ".join((notes or {}).get("purpose", "").split())
            # Each step is FOUND before its order is compared: str.find
            # answers -1 for a step that is not there, which would pass.
            at = [steps.find(step) for step in (
                # FILTER_ELEMENTS_BY_CATEGORY since 2026-11-01, when
                # SELECT_VISIBLE_IN_VIEW was merged into it and the method's
                # first step moved with it - the fact this checks changed.
                "1. FILTER_ELEMENTS_BY_CATEGORY", "2. READ_ELEMENT_PARAMETERS",
                "4. EDIT_TEXT_VALUES, field=Text")]
            # Since 2026-11-28 the read and the two pickers are in its list
            # too, held back by `not-offered-by` (the owner's standard: every
            # capability a step uses is served with its status) - the order
            # collect, read, edit is what is held.
            check(notes is not None
                  and [u["capability"] for u in notes["uses"]][:3]
                  == ["FILTER_ELEMENTS_BY_CATEGORY", "READ_ELEMENT_PARAMETERS",
                      "EDIT_TEXT_VALUES"]
                  and min(at) >= 0 and at == sorted(at),
                  "the general notes method collects the notes, reads them, "
                  "then edits - in that order %s" % at)
            check(notes is not None and all(
                      word in steps for word in (
                          "5b-520", "#570", "Ajmal PS", "D-249",
                          "A DRAFT capability runs as a PROVEN one does")),
                  "and names the two proof drafts and who signs, and says that "
                  "a DRAFT edit runs as a PROVEN one does - until D-249 it ran "
                  "only through try-once, on a saved model")
            check(notes is not None and "EVERY note it is handed" in steps,
                  "and that a whole-wording set goes to one note, never to "
                  "the view's whole set")
            check(notes is not None and "step 1 again" in steps
                  and "chain_mismatch" in steps,
                  "and that the notes are collected again after the read, "
                  "which takes the chain over")

            # A ROOF JOINED TO A ROOF - row 5b-1671, the owner's answer of
            # 2026-11-19. Revit's API has no Join/Unjoin Roof, and these words
            # reached CREATE_EXTRUSION_ROOF, which makes a NEW roof. They now
            # reach SHAPE_WALL_TOPS_TO_ROOF - the other way, for the walls
            # under a roof - with the join-roofs method named first, whose
            # purpose says the API has none, asks before the other way, and
            # sends roof to roof to Modify > Join/Unjoin Roof by hand.
            for said in ("join the main roof to the wing roof",
                         "join this roof to that roof"):
                asked = BRAIN.lookup(said)
                check(asked.get("capability") == "SHAPE_WALL_TOPS_TO_ROOF",
                      "\"%s\" reaches the other way, SHAPE_WALL_TOPS_TO_ROOF, "
                      "never a tool that makes a new roof - %s"
                      % (said, asked.get("capability")))
                check([m["id"] for m in asked.get("methods") or []][:1]
                      == ["join-roofs"],
                      "and names the join-roofs method first - %s"
                      % [m["id"] for m in asked.get("methods") or []])
            joins = BRAIN.method("join-roofs")
            steps = " ".join((joins or {}).get("purpose", "").split())
            at = [steps.find(step) for step in (
                "HAS NO JOIN/UNJOIN ROOF", "0. SAY IT FIRST",
                "1. LOOK FOR ANOTHER WAY", "ASK FIRST",
                "2. WHEN NO OTHER WAY GETS THERE",
                "Modify > Join/Unjoin Roof")]
            check(joins is not None and min(at) >= 0 and at == sorted(at)
                  and "revit_health" in steps,
                  "the join-roofs method says the API has none and names the "
                  "release, offers another way and asks first, then sends "
                  "roof to roof to Join/Unjoin Roof by hand - in that order %s"
                  % at)

            # THE OWNER'S FIXED-SIZE ASK. "A detailed generator, no
            # parameters" shared only "family" with the family method and
            # "family" and "parameters" with the profile one, so the profile
            # method came first and the chat was sent to build a sweep
            # profile. The capabilities are the ones the live lookup returned
            # for these words on 2026-10-11 - only the skills decide here.
            fixed = SKILL.methods_for(
                SKILL.load_all()[0].values(),
                "make a detailed diesel generator family, no parameters",
                ["ADD_FAMILY_PARAMETERS", "ADD_FAMILY_SHARED_PARAMETERS",
                 "REPORT_FAMILY_PARAMETERS", "REPORT_PARAMETER_INVENTORY",
                 "REPORT_GLOBAL_PARAMETERS"])
            check([s.id for s in fixed][:1] == ["family-creation"],
                  "a fixed-size family asked for as \"no parameters\" names "
                  "the family method first, not the profile one - %s"
                  % [s.id for s in fixed])
            check(got is not None and "FIXED-SIZE FAMILY" in got["purpose"],
                  "and the family method it names carries the fixed-size path")

            # THE OWNER'S SWAP ASKS (row 5b-740). Both named the family
            # CREATION methods - "build a new family" - beside a request to
            # replace one, or nothing at all. The capabilities are the ones
            # the lookup returned for these words on 2026-10-17, the first on
            # the built-in search and the second on the trained one; only the
            # skills decide here.
            jobs_now = SKILL.load_all()[0].values()
            swap = SKILL.methods_for(
                jobs_now, "swap this family for that one keeping their data",
                ["REPLACE_MATERIAL", "SET_SHEET_TITLE_BLOCK",
                 "ADD_FAMILY_TYPE_PARAMETER", "CHANGE_ELEMENT_TYPE",
                 "REPORT_SHEET_TITLE_BLOCKS"])
            check([s.id for s in swap][:1] == ["replace-in-place-family"],
                  "\"swap this family for that one keeping their data\" names "
                  "the replace method first - %s" % [s.id for s in swap])
            openings = SKILL.methods_for(
                jobs_now,
                "replace these openings with the ABC family at the same place",
                ["SELECT_OPENINGS", "COPY_TAGS_TO_REPLACEMENTS",
                 "AUDIT_MEP_OPENINGS", "SET_SHEET_TITLE_BLOCK",
                 "SET_VIEW_FILTER_CATEGORIES"])
            check([s.id for s in openings][:1] == ["replace-in-place-family"],
                  "\"replace these openings with the ABC family at the same "
                  "place\" names the replace method first - %s"
                  % [s.id for s in openings])
            # And it is named beside nothing that replaces nothing: a hosted
            # placement is kept out of its needs, and no utterance of it says
            # "this", which the word splitter keeps as "thi" (row 5b-741).
            for request, caps in (
                    ("place windows in this wall", ["PLACE_HOSTED_FAMILY"]),
                    ("who owns this element",
                     ["REPORT_ELEMENT_OWNERSHIP", "READ_ELEMENT_OWNERSHIP",
                      "SELECT_BY_WORKSET", "SET_ELEMENT_WORKSET"])):
                named = [s.id for s in SKILL.methods_for(jobs_now, request, caps)]
                check("replace-in-place-family" not in named,
                      "%r does not name the replace method - %s"
                      % (request, named))

            # THROUGH THE LIVE LOOKUP, row 5b-2170 (issue #1784). The checks
            # above hand methods_for a FROZEN 2026-10-17 shortlist, so they
            # passed while the live search drifted and NEEDS-CHECKING GC2's
            # first sentence stopped naming the method. Asked here as the
            # lookup asks it, with several invented family names standing for
            # the modeller's own - one name passing proved nothing on the
            # night it was measured (2026-12-04). Before CHANGE_ELEMENT_TYPE
            # declared "replace these with another family", each of these
            # named hosted-family-creation instead.
            for family in ("ABC", "XYZ", "Acme", "QPX", "Kestrel"):
                said = ("replace these openings with the %s family at the "
                        "same place" % family)
                live = [m["id"] for m in BRAIN.lookup(said).get("methods") or []]
                check(live[:1] == ["replace-in-place-family"],
                      "live: \"%s\" names the replace method first - %s"
                      % (said, live))
            live = [m["id"] for m in BRAIN.lookup(
                "swap this family for that one keeping their data").get("methods") or []]
            check(live[:1] == ["replace-in-place-family"],
                  "live: \"swap this family for that one keeping their data\" "
                  "names the replace method first - %s" % live)
            live = [m["id"] for m in BRAIN.lookup(
                "copy this opening to the other level").get("methods") or []]
            check("replace-in-place-family" not in live,
                  "live: \"copy this opening to the other level\" does not "
                  "name the replace method - %s" % live)

            # THE BUILDERS WORK LAYOUT, 2026-10-17 (row 5b-650). Before
            # CREATE_LINEAR_DIMENSION said "builders work", neither of the
            # owner's two sentences reached a capability any method needs -
            # words alone found curtain walls and worksets - so nothing named
            # the method. The capabilities are the ones the live lookup
            # returned for these words on the spelling backend after that
            # card's sentence was added; only the skills decide here.
            for said, returned in (
                    ("set up the builders work layout",
                     ["RENAME_WORKSET", "CREATE_LINEAR_DIMENSION",
                      "SET_CURTAIN_WALL_GRID", "REPORT_COVERAGE",
                      "REPORT_SPRINKLER_LAYOUT_SPACES"]),
                    ("do the builders work for this layout",
                     ["REPORT_CURTAIN_WALL_TYPE", "COPY_FROM_LINK",
                      "CREATE_LINEAR_DIMENSION", "MIRROR_ELEMENTS",
                      "SET_CURTAIN_WALL_GRID"])):
                picked = [s.id for s in SKILL.methods_for(
                    SKILL.load_all()[0].values(), said, returned)]
                check(picked[:1] == ["builders-work-layout"],
                      "\"%s\" names the builders work method first beside "
                      "the capabilities it reached - %s" % (said, picked))
                offered = [m["id"] for m in
                           BRAIN.lookup(said).get("methods") or []]
                check(offered[:1] == ["builders-work-layout"],
                      "and the live lookup names it first too - %s" % offered)

            layout = BRAIN.method("builders-work-layout")
            # Read as words: a step's own lines keep their breaks in the YAML.
            steps = " ".join((layout or {}).get("purpose", "").split())
            check(layout is not None
                  and "GAP - A TAG ON AN OPENING INSIDE A LINK" in steps,
                  "the builders work method names its gap, so a chat says so "
                  "at that step instead of working round one")
            # KEEP A FACE WAS A GAP THE LIBRARY HAD CLOSED (row 5b-1957). Step
            # 5 said "not on main yet" while SET_PARAMETER_VALUES_BY_ID had
            # carried keepFace since its version 3 (row 5b-610, the same day
            # as the method), so a chat told the modeller Heron had no tool
            # for a job one card does. It names the card and its input now,
            # and the card is in what heron_method serves beside the steps.
            check(layout is not None
                  and "GAP - KEEP A FACE" not in steps
                  and "SET_PARAMETER_VALUES_BY_ID" in steps
                  and "keepFace=outside" in steps
                  and "SET_PARAMETER_VALUES_BY_ID" in
                  [u["capability"] for u in layout["uses"]],
                  "and step 5 keeps the outside face with "
                  "SET_PARAMETER_VALUES_BY_ID's keepFace, which it serves")
            # Its third gap, replacing a family at the same place, is the
            # replace method since row 5b-740 - so step 4 sends a chat there.
            check(layout is not None
                  and "GAP - REPLACE A FAMILY" not in steps
                  and "replace-in-place-family (heron_method)" in steps
                  and BRAIN.method("replace-in-place-family") is not None,
                  "and its step 4 names the replace method, which is served")
            # AND STEP 4 NEVER SENDS IT THERE WITH A GAP THE REPLACE METHOD
            # CLOSED (row 5b-650, after row 5b-1981). Step 4 said the replace
            # method "carries one gap of its own - a GUID write" while that
            # method writes by GUID through SET_PARAMETER_VALUES_BY_ID's
            # "Name {GUID}" and names no GAP since 2026-11-21.
            replace = BRAIN.method("replace-in-place-family")
            replace_steps = " ".join((replace or {}).get("purpose", "").split())
            check(layout is not None and replace is not None
                  and "a GUID write" not in steps
                  and "GAP" not in replace_steps
                  and "SET_PARAMETER_VALUES_BY_ID" in
                  [u["capability"] for u in replace["uses"]],
                  "and step 4 names no GUID gap in the replace method, "
                  "which writes by GUID and names no gap")
            check(layout is not None and "SYNC_WITH_CENTRAL" not in
                  [u["capability"] for u in layout["uses"]],
                  "and never syncs - it asks the modeller to")

            # A QUESTION IS NEVER OFFERED A METHOD THAT CHANGES THE MODEL
            # (row 5b-650, part 3). D-128 leaves every write out of a
            # question's candidates, and methods_for never looked at that
            # ceiling, so a MODIFY method was named beside a question whose
            # reads it needs. Measured 2026-11-21 on the spelling backend:
            # "how many sprinklers are in this room" with question=True
            # answered REPORT_SPRINKLER_LAYOUT_SPACES and named
            # sprinkler-layout and terminal-layout, both MODIFY. The
            # capabilities are the ones that lookup returned.
            import heron_capability as _CAP
            asked = ("how many sprinklers are in this room",
                     ["REPORT_SPRINKLER_LAYOUT_SPACES", "COUNT_ELEMENTS",
                      "REPORT_COVERAGE", "FILTER_ELEMENTS_IN_ROOM",
                      "COUNT_BY_SPATIAL_CONTAINER"])
            ceiling = BRAIN.question_ceiling()
            above = lambda skill: (_CAP.RISK_ORDER.index(skill.risk)
                                   > _CAP.RISK_ORDER.index(ceiling))
            plain = SKILL.methods_for(jobs_now, *asked)
            check(any(above(s) for s in plain),
                  "without a ceiling, %r names a method that changes the model "
                  "- %s (the case the ceiling is for)"
                  % (asked[0], [(s.id, s.risk) for s in plain]))
            try:
                capped_methods = SKILL.methods_for(jobs_now, *asked,
                                                   ceiling=ceiling)
            except TypeError:
                capped_methods = plain        # no ceiling taken - fails below
            check(not any(above(s) for s in capped_methods),
                  "under the question ceiling (%s) it names none above it - %s"
                  % (ceiling, [(s.id, s.risk) for s in capped_methods]))
            try:
                counted = SKILL.methods_for(
                    jobs_now, "count the ducts on this level",
                    ["COUNT_ELEMENTS", "FILTER_ELEMENTS_BY_CATEGORY"],
                    ceiling=ceiling)
            except TypeError:
                counted = []
            check([s.id for s in counted][:1] == ["count-elements"],
                  "and a READ method is still named beside a question - %s"
                  % [s.id for s in counted])
            live = BRAIN.lookup(asked[0], question=True)
            named = [m["id"] for m in live.get("methods") or []]
            check(not any(above(SKILL.load_all()[0][m]) for m in named),
                  "and the live lookup, asked as a question, names no method "
                  "above %s - %s" % (ceiling, named))

            # THREE EVERYDAY MEP JOBS, 2026-11-12 (NEEDS-CHECKING Group NR):
            # annotate a view, colour a view by system, spaces and zones from
            # the architect's link. Each was written from cards the library
            # already has, so what is held here is that it still is: served,
            # every capability in its list provided by a card that is not
            # retired, and - the half tests/test_skills.py cannot see - every
            # capability its STEPS name too. A method leaves its reads off
            # `needs` on purpose (a lookup offers a method whose needs hold
            # its answer), so a step can name a capability no list carries,
            # and a card merged away under it would leave the step pointing
            # at nothing with every other check green. Read off the cards,
            # never a second list: a capability-shaped word in the steps that
            # no live card declares is the failure.
            import re as _re
            import heron_fragment as _FRAG
            _cards = _FRAG.load_all()[0].values()
            _retired_states = ("DEPRECATED", "ARCHIVED")
            _live = set(c.data.get("capability") for c in _cards
                        if c.status not in _retired_states)
            _shaped = _re.compile(r"\b[A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+\b")
            _jobs = [j["id"] for j in (BRAIN.method("") or {}).get("jobs", [])]
            _proven = set(c.data.get("capability") for c in _cards
                          if c.status == "PROVEN")
            _arrow = _re.compile(r"->\s+(?:Then\s+)?"
                                 r"([A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+)\b"
                                 r"(?!\s*\(\s*(?:PROVEN|DRAFT)\b)")
            _typed = _re.compile(r"\b([A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+)"
                                 r"\s*\(\s*PROVEN\b")

            def _untyped_and_wrong(text):
                return (sorted(set(n for n in _arrow.findall(text)
                                   if n in _live)),
                        sorted(set(n for n in _typed.findall(text)
                                   if n not in _proven)))
            # AND IT CAN FAIL: a step with no status, and a DRAFT card typed
            # PROVEN, are both caught.
            _draft = sorted(set(c.data.get("capability") for c in _cards
                                if c.status == "DRAFT") - _proven - {None})
            _plant = ("-> %s with view. -> %s (PROVEN) with view."
                      % (sorted(_proven)[0], _draft[0] if _draft else ""))
            check(_draft and _untyped_and_wrong(_plant)
                  == ([sorted(_proven)[0]], [_draft[0]]),
                  "a step with no typed status, and a DRAFT card typed "
                  "PROVEN, are caught (%s planted)"
                  % (_draft[0] if _draft else "no DRAFT card to plant"))
            for job, steps_name in (
                    ("annotate-a-view",
                     ("FIND_UNTAGGED_ELEMENTS", "TAG_ELEMENTS_IN_VIEW",
                      "FIND_OVERLAPPING_TAGS", "ARRANGE_TAGS")),
                    ("system-colours",
                     ("REPORT_VIEW_FILTERS", "CREATE_VIEW_FILTER",
                      "TEST_VIEW_FILTER_MATCH", "COPY_VIEW_FILTERS")),
                    ("hvac-spaces-and-zones",
                     ("LIST_LINKED_MODELS", "SET_LINK_ROOM_BOUNDING",
                      "SYNC_SPACES_WITH_LINKED_ROOMS", "CREATE_HVAC_ZONE"))):
                served = BRAIN.method(job)
                check(served is not None and job in _jobs,
                      "%s is served by heron_method, and listed among the "
                      "jobs" % job)
                uses = (served or {}).get("uses") or []
                unprovided = [u["capability"] for u in uses
                              if u.get("missing")
                              or u.get("status") in (None,) + _retired_states]
                check(bool(uses) and not unprovided,
                      "%s: every capability in its list is provided by a "
                      "card that is not retired%s"
                      % (job, "" if uses and not unprovided else
                         " - " + (", ".join(unprovided) or "it lists none")))
                words = " ".join((served or {}).get("purpose", "").split())
                named = sorted(set(_shaped.findall(words)))
                dead = [n for n in named if n not in _live]
                check(bool(named) and not dead,
                      "%s: every capability its steps name is a live card's "
                      "- %d named%s"
                      % (job, len(named), "" if named and not dead else
                         "; NOT LIVE: " + (", ".join(dead) or "none named")))
                # Read from step 0 on: the paragraph above the steps names
                # the reads the list does not carry, in no order. Each step
                # is FOUND before the order is compared: str.find answers -1
                # for one that is not there, which would pass.
                first = words.find(" 0. ")
                at = [words.find(step, max(first, 0)) for step in steps_name]
                check(first >= 0 and min(at) >= 0 and at == sorted(at),
                      "%s: its steps come in the order the job needs - %s %s"
                      % (job, ", ".join(steps_name), at))
                # Q-103, ANSWERED 2026-12-03 (D-237): every method types each
                # step's status, these three too - until then this check
                # FORBADE a typed status here. The owner's rule, not a test
                # bent to pass: it now holds a typed status to its card the
                # way tests/test_skills.py section 9 holds the other methods -
                # a typed (PROVEN) is a card that is - and asks that every
                # capability after a "->", and every step named above, has one.
                untyped, wrong = _untyped_and_wrong(words)
                check(not untyped and not wrong,
                      "%s: every step's capability types its status, and "
                      "every (PROVEN) is a PROVEN card%s"
                      % (job, "" if not untyped and not wrong else
                         " - UNTYPED: %s; NOT PROVEN: %s"
                         % (", ".join(untyped) or "none",
                            ", ".join(wrong) or "none")))
                bare = [s for s in steps_name if not _re.search(
                    _re.escape(s) + r"\s*\(\s*(?:PROVEN|DRAFT)\b", words)]
                check(not bare,
                      "%s: each of its steps' cards is named with its status"
                      "%s" % (job, "" if not bare else
                              " - NOT: " + ", ".join(bare)))
                # revit_health reports Ask to Keep for each Revit since
                # Group NP; the first wording told a chat no tool could.
                # A precondition with a colon and a space in it parses as
                # a mapping, not a sentence, and is served as one: asked
                # before it is joined, so that it FAILS here, not crashes.
                before = (served or {}).get("preconditions") or []
                broken = [p for p in before if not isinstance(p, str)]
                check(bool(before) and not broken,
                      "%s: every precondition is a sentence%s"
                      % (job, "" if before and not broken else
                         " - NOT ONE: %s" % (broken[:1] or "it has none")))
                check("revit_health says which way it is set" in words
                      and "No Heron tool tells" not in words
                      and "Heron cannot read it" not in
                      " ".join(str(p) for p in before),
                      "%s: a chat is sent to revit_health for Ask to Keep, "
                      "and is not told that nothing reads it" % job)

            # WHAT A REVIEW OF THE FIRST WORDING FOUND, each a step that told
            # a chat something its card does not do (2026-11-12). Held as
            # words, because each was a sentence and nothing else notices
            # when a sentence goes back.
            def _steps_of(job):
                got = BRAIN.method(job) or {}
                return " ".join(got.get("purpose", "").split())

            said = _steps_of("annotate-a-view")
            # Row 5b-240, FIXED 2026-11-20 on the owner's yes: ARRANGE_TAGS
            # version 3 scales its own paper lengths, so the method sends the
            # paper figure as given - a figure multiplied first, as this check
            # demanded until then, would now be scaled twice.
            check("PAPER MILLIMETRES, AS THEY STAND" in said and "5b-240" in said
                  and "NEVER multiply them first" in said
                  and "TIMES THE VIEW'S SCALE" not in said,
                  "annotate-a-view: ARRANGE_TAGS' gap is sent as the paper "
                  "figure, never multiplied by the view's scale first - the "
                  "card scales it since version 3 (row 5b-240)")
            check("ONE STRING, ONE KIND" in said,
                  "annotate-a-view: runs and fixtures are never handed to "
                  "one dimension call - it is refused whole")
            said = _steps_of("system-colours")
            # LEFT OUT IS NO LONGER REFUSED (row 5b-1905): since 2026-11-20 the
            # card declares `absent: ""`, so the method stops giving that as
            # the reason - and still sends it typed empty, which works whether
            # or not Group OS's OS11 has shown the card's empty text binds.
            check("onlyFilterNamed= typed with nothing" in said
                  and "5b-227" in said
                  and "LEFT OUT ALTOGETHER IS REFUSED" not in said
                  and "OS11" in said,
                  "system-colours: COPY_VIEW_FILTERS is sent onlyFilterNamed= "
                  "empty, and left out is not called refused any more - the "
                  "card copies every filter then too (rows 5b-227, 5b-1905)")
            check("wipes EVERY override" in said
                  and "insulation and lining it was never handed" in said
                  and "yes for THAT reset" in said,
                  "system-colours: the reset is not sold as an undo - it "
                  "misses the insulation and wipes overrides made by hand, "
                  "and is asked for")
            said = _steps_of("hvac-spaces-and-zones")
            check("updateNames=false" in said
                  and "RENAMING IS A SECOND CALL, ON ITS OWN YES" in said,
                  "hvac-spaces-and-zones: the spaces are never renamed in "
                  "the first call - the differences are read out and asked "
                  "about first (Article 7)")
            check("IT MAKES A NEW ZONE unless addToExisting is true" in said
                  and "is REFUSED before anything is made" in said
                  and "ask the modeller: another name, or these spaces into "
                  "that zone" in said
                  and "`refused` IS READ OUT EVERY TIME" in said,
                  "hvac-spaces-and-zones: a zone call adds to a zone that is "
                  "there only when the modeller said so (addToExisting, row "
                  "5b-3055), and its refused lines are always read out")
            check("volumeComputationOff IS NOT THE ANSWER HERE" in said
                  and said.find("REPORT_AREA_VOLUME_COMPUTATIONS answers")
                  < said.find("REPORT_ROOM_SPACE_DATA with expect_from")
                  and said.find("REPORT_AREA_VOLUME_COMPUTATIONS answers") >= 0,
                  "hvac-spaces-and-zones: the project's volume setting is "
                  "read before any space's volume is (rows 5b-327, 5b-336)")
            # ROW 5b-1653: it said "Areas only" is "what a new mechanical project
            # starts on"; Revit 2020's metric mechanical template starts on
            # "Areas and Volumes".
            flat = " ".join(said.split())
            check("what a new mechanical project starts on" not in flat
                  and "READ THE SETTING, NEVER ASSUME IT" in flat,
                  "hvac-spaces-and-zones: says to read the volume setting, never "
                  "assume which one a new project starts on (row 5b-1653)")

            # THEIR WORDS. The capabilities are the ones the live lookup
            # returned for each sentence on 2026-11-12 (the trained encoder);
            # only the skills decide here, so this holds on
            # any backend. The first three are each method's own sentence.
            # The other four are what the first wording cost and the words
            # were changed to give back: a QUESTION that named no method
            # must not be offered a change, and another job's method must
            # not be pushed out of first place.
            for said, returned, first in (
                    ("tag everything in this view for issue",
                     ["TAG_ELEMENTS_IN_VIEW", "REPORT_TAGS_AND_TARGETS",
                      "FIND_UNTAGGED_ELEMENTS", "TAG_VIEWS_BY_RULES",
                      "COPY_TAGS_TO_REPLACEMENTS"], "annotate-a-view"),
                    ("colour code the services, one colour for each system",
                     ["APPLY_COLOR_FILL_SCHEME", "COLOR_BY_PARAMETER",
                      "SET_CATEGORY_GRAPHICS", "REPORT_COLOR_FILL_SCHEME",
                      "CREATE_LINE_STYLE"], "system-colours"),
                    ("do the HVAC zoning from the architect's linked layout",
                     ["REPORT_SPACE_ENVELOPE", "SYNC_SPACES_WITH_LINKED_ROOMS",
                      "CREATE_HVAC_ZONE", "SET_LINK_ROOM_BOUNDING",
                      "COUNT_BY_SPATIAL_CONTAINER"], "hvac-spaces-and-zones"),
                    ("What is the biggest space?",
                     ["REPORT_SPACE_ENVELOPE", "SYNC_SPACES_WITH_LINKED_ROOMS",
                      "PLACE_ROOMS", "REPORT_BOUNDING_BOX",
                      "REPORT_ROOM_SPACE_DATA"], "space-airflow")):
                picked = [s.id for s in SKILL.methods_for(everything, said,
                                                          returned)]
                check(picked[:1] == [first],
                      "\"%s\" names %s first - %s" % (said, first, picked))
            for said, returned, never in (
                    ("which filters are on this view",
                     ["REPORT_VIEW_FILTERS", "REPORT_PHASE_FILTERS",
                      "COPY_VIEW_FILTERS", "CREATE_VIEW_FILTER",
                      "REMOVE_VIEW_FILTER"], "system-colours"),
                    ("is my model saved",
                     ["REPORT_OPEN_DOCUMENTS"], "hvac-spaces-and-zones"),
                    ("which dimensions are overridden",
                     ["SELECT_DIMENSIONS_BY_VALUE", "REPORT_CATEGORY_OVERRIDES",
                      "CREATE_DIMENSION", "DIMENSION_ELEMENT_FACES",
                      "DIMENSION_ROOMS"], "annotate-a-view")):
                picked = [s.id for s in SKILL.methods_for(everything, said,
                                                          returned)]
                check(never in _jobs and never not in picked,
                      "and the question \"%s\" is not offered %s - %s"
                      % (said, never, picked))

        # --- 7. it refuses rather than answering "nothing" ------------------
        # Last, because it takes the knowledge folder away. "Heron knows how to
        # do nothing" and "Heron cannot read what it knows" send a user in
        # opposite directions, and an empty catalogue reads as the first.
        print()
        print("When it cannot read what it knows")
        saved = os.environ.pop("HERON_KNOWLEDGE", None)
        had_appdata = os.environ.pop("APPDATA", None)
        # D-135: the home is HERON_DATA's or the Windows profile's now.
        had_home = dict((key, os.environ.pop(key, None))
                        for key in ("HERON_DATA", "USERPROFILE"))
        try:
            refused = None
            try:
                BRAIN.catalogue()
            except BRAIN.BrainUnavailable as why:
                refused = str(why)
            check(refused is not None,
                  "with nowhere to keep knowledge it REFUSES rather than "
                  "returning an empty catalogue")
            check(refused is not None and "HERON_KNOWLEDGE" in refused,
                  "and the refusal names what to set, so it can be acted on")
        finally:
            if saved is not None:
                os.environ["HERON_KNOWLEDGE"] = saved
            if had_appdata is not None:
                os.environ["APPDATA"] = had_appdata
            for key, value in had_home.items():
                if value is not None:
                    os.environ[key] = value

        print()
        if FAILURES:
            print("FAILED - %d" % len(FAILURES))
            for line in FAILURES:
                print("  - %s" % line)
            return 1

        print("PASSED - the brain is reachable from the host, and a request")
        print("resolves through a CAPABILITY rather than through the name of")
        print("whatever happens to serve it today.")
        print()
        print("It says NOTHING about whether any of it works. Every skill is")
        print("DRAFT, most fragments are, and the proof D-30 asks for needs a")
        print("real model. See NEEDS-CHECKING.md.")
        print()
        print("This paragraph read 'every fragment is DRAFT, nothing can")
        print("execute one' until 2026-09-09. Both halves had been false since")
        print("2026-09-06 - D-28's executor runs fragments and 142 are PROVEN.")
        print("A passing test printing a false sentence is the same defect")
        print("test_served_claims.py exists to catch in the MCP replies.")
        return 0
    finally:
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)


if __name__ == "__main__":
    sys.exit(main())
