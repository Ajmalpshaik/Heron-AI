# Heron-Agent:  none
# Heron-Step:   13
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
One sweep over everything built, sorted into what is UNFINISHED and what is
merely WAITING FOR A MACHINE.

    python tools/check-gaps.py

WHY THE SPLIT IS THE WHOLE POINT
--------------------------------
This repository has one recurring failure and it is not bugs: it is an unproven
claim quietly ageing into a believed one. Two very different things look
identical in a list of open items -

    "nobody has finished this"        somebody should, today
    "nobody has a Revit to test it"   nobody can, until the machine

- and a report that mixes them teaches its reader to skim, at which point the
first kind hides inside the second. So they are counted separately, and the
exit code follows ONLY the first: this tool fails while work remains that could
be done here, and passes when the only thing left is a machine.

WHAT IT IS NOT
--------------
Not a test. Everything here is read off the repository as it stands - the build
order, the agent registry, the fragment library, the register - and compared
against itself. It cannot tell you whether anything WORKS; tests do that, and
this counts whether they exist and pass.
"""

import io
import os
import re
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

# PRINTED AS UTF-8, WHEREVER THE OUTPUT GOES (row 5b-1642). On Windows a
# redirected stdout is encoded in the ANSI code page - cp1252 on the owner's
# PC, which has no arrow - and a register row holding one ended this sweep in
# a UnicodeEncodeError half way down the WAITING list, its summary cut off and
# its exit code the traceback's. The same block as tools/check-docs.py's;
# `errors="replace"` is for a lone surrogate, the one thing UTF-8 cannot hold.
for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except AttributeError:
        pass


def child_env():
    """The environment every suite and checker this runs is given: this
    process's own, with PYTHONIOENCODING=utf-8. A child's output is captured
    or discarded - redirected either way - so on Windows it too printed in
    cp1252, and two suites that pass run alone (test_read_back.py,
    test_sheet_list.py) were listed UNFINISHED. Asked at each run, not kept
    from import, so it is the environment as it is then (row 5b-1642)."""
    env = dict(os.environ)
    env["PYTHONIOENCODING"] = "utf-8"
    # And none of this PC's local tools (issue #2197): brain/heron_buildmatrix.py
    # is no suite or tool, so nothing else keeps them from it.
    if not (env.get("HERON_LOCAL_TOOLS") or "").strip():
        env["HERON_LOCAL_TOOLS"] = "off"
    return env

# A suite exits 3 when it could not run for want of an optional
# dependency. Kept as a name in both files rather than as a bare 3.
SKIPPED = 3

# The one line a suite prints on exit 3 to say it is waiting on something that
# is not a missing package: `WAITING-ON: <who> - <why>`. See check_tests().
WAITING_ON_LINE = re.compile(r"^WAITING-ON:\s*([^-\r\n]+?)\s+-\s+(.+)$", re.M)

# How long one suite may take before this tool stops waiting for it.
#
# This sweep runs every suite serially, so it costs the sum of all of them -
# around eight minutes on the machine this was measured on, which is slow but
# is NOT the defect. The defect was that a suite which never returns hangs this
# tool for ever, with no output naming it: the reader sees a dead terminal and
# cannot tell a hung gate from a slow one. A gate that cannot say why it
# stopped cannot certify anything.
#
# 300s is roughly four times the slowest suite measured here
# (test_brain_reachable.py, 78s on 2026-09-10), so a healthy suite on a slower
# machine still finishes well inside it. A suite that exceeds it is reported
# UNFINISHED, because a test that hangs is work somebody can do today - which
# is exactly the line this whole tool is drawn along.
SUITE_TIMEOUT = 300

# A CEILING OF ITS OWN, FOR THE ONE SUITE MEASURED OVER THE ONE ABOVE (row
# 5b-402). tests/test_mcp_serves.py starts the real MCP server and asks it
# over stdio, and took 445 s on main and 562 s on a branch in a loaded cloud
# container on 2026-10-09 - HUNG here at 300 s while it was passing - and
# 44 s on an idle 4-CPU cloud container on 2026-11-19. Raising
# SUITE_TIMEOUT for every suite would let a suite that really hangs wait as
# long before it is named, so only this one is given more: 900 s, about one
# and a half times the slowest run measured. A suite added here says why.
#
# test_docs_guard.py (row 5b-1987) runs tools/check-docs.py over a tree many
# times, so its time grows with the docs: 322 s on the owner's Windows laptop
# on 2026-11-22 (305 s on a cloud container, 2026-11-23), passing, HUNG here
# at 300 s. 900 s is about two and a half
# times that. test_walled_own_words.py took 109 s alone on a cloud container
# (2026-11-23) and was listed HUNG at 300 s in a busy run on that laptop while
# passing alone: 600 s, about five times its time alone.
SUITE_TIMEOUTS = {
    "test_mcp_serves.py": 900,
    "test_docs_guard.py": 900,
    "test_walled_own_words.py": 600,
}


def timeout_of(name):
    """How long the suite NAME may run before this sweep names it HUNG."""
    return SUITE_TIMEOUTS.get(name, SUITE_TIMEOUT)

UNFINISHED = []      # could be done here, today
WAITING = []         # genuinely needs a machine this is not


def unfinished(what):
    UNFINISHED.append(what)


def waiting(what, needs):
    WAITING.append((what, needs))


def read(*parts):
    path = os.path.join(ROOT, *parts)
    if not os.path.exists(path):
        return ""
    return io.open(path, encoding="utf-8", errors="replace").read()


def suite_loads(text, module):
    """Does a suite's text load brain/<module>.py - by an import, or by path?

    THE PATH COUNTS TOO - row 5b-1067. tests/test_install_lines.py loads
    brain/heron_install.py through importlib from a path it builds with
    os.path.join, so that a missing module is one FAIL line rather than a
    traceback, and an import-only reading named the module tested by no
    suite. Still not a mention: the file's name must be an argument to
    os.path.join in a suite that calls spec_from_file_location.
    """
    if re.search(r"^\s*(?:import|from)\s+%s\b" % re.escape(module), text, re.M):
        return True
    return ("spec_from_file_location" in text
            and re.search(r"os\.path\.join\([^)]*[\"']%s\.py[\"']" % re.escape(module),
                          text) is not None)


# THE REGISTER IS SEVERAL FILES SINCE 2026-09-23, AND IS STILL READ AS ONE.
# tools/needs-checking-register.py puts every group's file back under its
# heading in NEEDS-CHECKING.md, links as they were written, so this tool reads
# exactly the text it read when the register was one file. It reads through
# `read` above, so a suite that serves this tool a register is still obeyed.
# A group file that is missing raises - a register that quietly drops a group
# is the failure the register records against itself.
def _register_reader():
    import importlib.util
    here = os.path.dirname(os.path.abspath(__file__))
    spec = importlib.util.spec_from_file_location(
        "needs_checking_register", os.path.join(here, "needs-checking-register.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


NCR = _register_reader()


def needs_checking_text():
    return NCR.register_text(ROOT, read)


# ---------------------------------------------------------------------------

def check_steps():
    """Every step the build order describes, against what is on disk."""
    print("BUILD ORDER - is each step's code and test actually there")
    order = read("docs", "27-build-order.md")

    # Phase 2's steps name their own module and test in brain/README.md; the
    # build order names the step. Cross-read rather than hardcode a list, so a
    # new step is picked up without editing this file.
    steps = re.findall(r"^### Step (\d+) — (.+?)(?:\s*\*|$)", order, re.M)
    steps += re.findall(r"^## Step (\d+) — (.+?)(?:\s*\*|$)", order, re.M)
    numbers = sorted(set(int(n) for n, _t in steps))
    print("  %d steps described (%s)" % (len(numbers),
                                         ", ".join(str(n) for n in numbers)))

    built = {}
    for name in sorted(os.listdir(os.path.join(ROOT, "brain"))):
        if not name.endswith(".py"):
            continue
        header = read("brain", name)
        found = re.search(r"^# Heron-Step:\s*(\d+)", header, re.M)
        if found:
            built.setdefault(int(found.group(1)), []).append("brain/" + name)

    for name in sorted(os.listdir(os.path.join(ROOT, "tests"))):
        if not name.endswith(".py"):
            continue
        found = re.search(r"^# Heron-Step:\s*(\d+)", read("tests", name), re.M)
        if found:
            built.setdefault(int(found.group(1)), []).append("tests/" + name)

    for step in numbers:
        if step <= 6:
            continue                    # Phase 0/1, tracked by NEEDS-CHECKING
        files = built.get(step, [])
        has_code = any(f.startswith("brain/") for f in files)
        has_test = any(f.startswith("tests/") for f in files)
        if not has_code:
            unfinished("Step %d has no module in brain/" % step)
        elif not has_test:
            unfinished("Step %d has code but no test" % step)
        else:
            print("  ok    Step %-2d %s" % (step, ", ".join(files)))


# How much of a failing suite's own output to show. Enough for the FAILED
# block every suite here ends with, and short enough that ten failures do not
# bury the sections after this one.
FAIL_LINES = 25


def check_tests():
    """Every test suite, run."""
    print()
    print("TESTS - every suite, actually run")
    print("  (serial, so this section costs the sum of them - several minutes)",
          flush=True)
    section_started = time.time()
    folder = os.path.join(ROOT, "tests")
    for name in sorted(os.listdir(folder)):
        if not name.startswith("test_") or not name.endswith(".py"):
            continue
        started = time.time()
        try:
            # CAPTURED, NOT DISCARDED, AND THE REASON IS SIX RED CI RUNS.
            # This ran every suite with stdout and stderr at DEVNULL and
            # recorded only WHICH file failed. When
            # tests/test_fragment_tracking.py failed on Linux and passed on
            # Windows, that left nobody a way to see why: three sections were
            # made skippable to bisect it, the file was renamed once, and in
            # the end it was deleted - and the answer, when somebody finally
            # ran the file by hand on Linux, was one line of its output
            # (FRAGMENT-ISSUES rows 160 and 166). Holding the text of a suite
            # that PASSED would be noise; holding the text of one that failed
            # costs nothing and is the whole diagnosis.
            proc = subprocess.run([sys.executable, os.path.join(folder, name)],
                                  stdout=subprocess.PIPE,
                                  stderr=subprocess.STDOUT, cwd=ROOT,
                                  timeout=timeout_of(name), env=child_env())
        except subprocess.TimeoutExpired:
            # Named, not silent. The whole point of the bound is that the
            # reader learns WHICH suite stopped returning.
            print("  HUNG  %s - still running after %ds, gave up"
                  % (name, timeout_of(name)), flush=True)
            unfinished("%s DOES NOT RETURN within %ds"
                       % (name, timeout_of(name)))
            continue
        took = time.time() - started
        if proc.returncode == 0:
            print("  ok    %s (%.1fs)" % (name, took), flush=True)
        elif proc.returncode == SKIPPED:
            # A suite that could not run for want of an OPTIONAL dependency,
            # not one that failed. It is neither: reporting it `ok` would be a
            # green nobody earned, and reporting it UNFINISHED would put a
            # missing pip package in the same list as unwritten code.
            #
            # This exists because the exit code is the only thing a suite
            # can say WITHOUT being read: "I skipped" has to survive being
            # reduced to a number. It used to be the only thing that crossed
            # at all - stdout went to DEVNULL until rows 160 and 166, and the
            # comment above records what that cost. test_mcp_serves.py was
            # the first to need the third code: the MCP SDK is not installed
            # on a machine with no Revit.
            print("  wait  %s - skipped, see its own output for why" % name,
                  flush=True)
            # THE SUITE SAYS WHAT IT IS WAITING ON (row 5b-2064). Exit 3 has
            # two reasons since D-203: a missing optional package, and a suite
            # that ran in full and waits on the OWNER (test_routing_phrases.py,
            # its guards open for his decision). One reason typed for both sent
            # a reader to install something that was not missing. A suite that
            # waits on something other than a package prints one line
            # `WAITING-ON: <who or what> - <why>`; a suite that prints none is
            # read as before, for want of a package.
            said = (proc.stdout or b"").decode("utf-8", "replace")
            named = WAITING_ON_LINE.search(said)
            if named:
                waiting("%s ran, and waits: %s" % (name, named.group(2).strip()),
                        named.group(1).strip())
            else:
                waiting("%s could not run here" % name,
                        "an optional dependency this machine does not have")
        else:
            print("  FAIL  %s (%.1fs)" % (name, took), flush=True)
            # WHY, not just which. The last lines are where a suite here puts
            # its verdict - every one of them prints its failures at the end,
            # under FAILED, which is the convention tests/README.md states.
            said = (proc.stdout or b"").decode("utf-8", "replace").strip()
            tail = said.splitlines()[-FAIL_LINES:]
            for line in tail:
                print("          %s" % line, flush=True)
            if not tail:
                print("          (it printed nothing at all)", flush=True)
            unfinished("%s FAILS" % name)
    print("  %.0fs for the suites" % (time.time() - section_started),
          flush=True)


def check_tools():
    """The repository's own checkers."""
    print()
    print("CHECKERS - the repository checking itself")
    # THE FOUR THE SHIP CHECKLIST CALLS "THE FOUR THAT MUST PASS", and this
    # ran THREE of them until 2026-09-21. The missing one was check-package,
    # which is the only thing here that reads Heron.addin - and gates.yml
    # says why that matters in its own words: "a manifest fault costs a
    # modeller their whole add-in while every other gate on this page stays
    # green." It needs nothing but Python and costs about a tenth of a
    # second, so there was never a reason for it to be absent; it simply was.
    # FRAGMENT-ISSUES row 5b-58.
    #
    # The list is typed rather than derived on purpose: these four are the
    # ones a non-zero exit from means YOUR CHANGE, which is a judgement the
    # ship checklist makes and this file follows.
    #
    # WHAT THIS SAID UNTIL 2026-09-21, AND IT WAS FALSE: "the other checkers
    # in CI are reports, and a report's finding is a question for a person."
    # gates.yml's job named "The gates that must pass" runs THIRTEEN commands
    # under bash -e - these four plus check-signatures, check-licence,
    # check-narrow-errors, check-secrets (since 2026-10-18, D-143),
    # check-products, check-decision-titles, check-decision-sources (since
    # 2026-11-26, D-206), check-routing and check-intrusion -
    # so a non-zero from any of them fails the pull request exactly as these
    # four do. Measured: check-routing exited 2 on a head whose four were all
    # green. check-products joined the job the same day, having never run
    # anywhere before it (row 5b-77).
    #
    # THE OTHER NINE ARE NOT SWEPT HERE, AND THAT IS A CHOICE RATHER THAN AN
    # OVERSIGHT THIS TIME. check-routing and check-intrusion need a knowledge
    # store and rebuild one when it is stale, which is minutes rather than
    # tenths of a second, and this sweep is already long enough that people
    # skip it. Adding them needs the same four-state care the tests got - a
    # store that is absent is not a gap in the code - and that is its own
    # change. FRAGMENT-ISSUES row 5b-70.
    for name in ("check-docs.py", "check-metadata.py", "check-structure.py",
                 "check-package.py"):
        proc = subprocess.run([sys.executable, os.path.join(ROOT, "tools", name)],
                              stdout=subprocess.DEVNULL,
                              stderr=subprocess.DEVNULL, cwd=ROOT, env=child_env())
        if proc.returncode == 0:
            print("  ok    %s" % name)
        else:
            unfinished("%s reports drift" % name)


# REPORTS - FINDINGS FOR A PERSON, NEVER THE EXIT CODE. Since 2026-12-03, on
# the owner's answer to row 5b-1545 (issue #913): the build-matrix agent
# (HERON-DEV-RGR-014, kept by D-200) is run here as a report. Its baseline,
# brain/regression-matrix.json, drifted from the tree for weeks twice with
# nothing running it - the agent was right and nobody was listening. A drift
# is usually a deliberate project added, so it is a question ("record it with
# --update, or did a release move under the add-in?"), not a red gate.
REPORTS = []


def check_reports():
    """Checkers whose finding is a question for a person. Never UNFINISHED."""
    print()
    print("REPORTS - a finding here is a question, not a failure")
    script = os.path.join(ROOT, "brain", "heron_buildmatrix.py")
    try:
        proc = subprocess.run([sys.executable, script],
                              stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                              cwd=ROOT, env=child_env(), timeout=120,
                              universal_newlines=True)
    except subprocess.TimeoutExpired:
        line = "heron_buildmatrix.py did not finish in 120 s - NOT RUN"
        print("  NOT RUN %s" % line)
        REPORTS.append(line)
        return
    if proc.returncode == 0:
        print("  ok    heron_buildmatrix.py - the build matrix matches its baseline")
        return
    moved = [one.strip() for one in proc.stdout.splitlines()
             if one.strip().startswith("MOVED")]
    if proc.returncode == 1:
        line = ("the build matrix no longer matches brain/regression-matrix.json "
                "(%s) - if the move was deliberate, `python brain/heron_buildmatrix.py "
                "--update` records it; if not, a release moved under the add-in"
                % ("; ".join(moved) or "see python brain/heron_buildmatrix.py"))
    else:
        line = ("heron_buildmatrix.py exited %d - NOT RUN, read its output"
                % proc.returncode)
    print("  REPORT %s" % line)
    REPORTS.append(line)


def check_agents():
    """Agents claimed by code, and agents a built step should have produced."""
    print()
    print("AGENTS - what the code claims, against the registry")
    registry = read("docs", "28-agent-registry.md")
    known = set(re.findall(r"`(HERON-[A-Z]+-[A-Z]+-\d+)`", registry))

    # THE SAME SIX ROOTS, THE SAME THREE EXTENSIONS AND THE SAME WALK AS
    # tools/agent-count.py, deliberately, because for a long time it was none
    # of those and nothing said so.
    #
    # This listed EIGHT named folders flat, with os.listdir, over `.py` and
    # `.cs` only. `.ps1` is a source extension in this repository -
    # check-metadata.py's own SOURCE_EXT says so - and two agents are declared
    # in PowerShell: HERON-INS-ORC-001 in tools/setup.ps1 and
    # HERON-REVIT-DEP-024 in tools/deploy-addin.ps1. Both were invisible here
    # and visible to every other scanner, so this reported 225 where
    # agent-count.py reported 227, for however long, while failing nothing.
    #
    # The flat listing was the same defect not yet firing: a module added under
    # brain/agents/, a command under revit/Heron.Revit.Addin/Commands/, or any
    # project not on that hardcoded list of eight would have been counted
    # everywhere else and silently not counted here. Fixed together, 2026-09-17,
    # because they are one mistake - a scan whose reach is narrower than the
    # claim it is read as.
    claimed = {}
    for root in ("revit", "mcp", "brain", "platform", "tests", "tools"):
        base = os.path.join(ROOT, root)
        if not os.path.isdir(base):
            continue
        for here, dirs, files in os.walk(base):
            dirs[:] = sorted(d for d in dirs
                             if d not in ("__pycache__", "bin", "obj", ".vs"))
            for name in sorted(files):
                if not name.endswith((".py", ".cs", ".ps1")):
                    continue
                path = os.path.join(here, name)
                rel = os.path.relpath(path, ROOT).replace(os.sep, "/")
                if rel.startswith("brain/fragments/"):
                    # A fragment carries its metadata in its own fragment.yaml,
                    # for the same reason check-metadata.py skips it here: one
                    # place per fact. Nothing under it declares an agent.
                    continue
                if rel == "tools/check-gaps.py":
                    # Skip this file. It contains the pattern it is searching
                    # for, and on its first run it duly reported its own regex
                    # as two undeclared agents - a scanner that scans itself
                    # finds itself.
                    continue
                text = io.open(path, encoding="utf-8", errors="replace").read()
                # Anchored to the start of a comment line, so a mention of the
                # field inside code or prose is not read as a declaration.
                for line in re.findall(r"^\s*(?://|#)\s*Heron-Agent:\s*(.+)$",
                                       text, re.M):
                    for agent in [a.strip() for a in line.split(",")]:
                        if agent and agent != "none":
                            claimed.setdefault(agent, []).append(rel)

    unknown = sorted(a for a in claimed if a not in known)
    for agent in unknown:
        unfinished("%s is claimed by %s but is not in the registry"
                   % (agent, ", ".join(claimed[agent])))
    print("  %d agent id(s) claimed by code, %d known to the registry"
          % (len(claimed), len(known)))
    if not unknown:
        print("  ok    every claimed agent exists in the registry")


def check_fragments():
    """The library: well-formed, and how much of it is proven."""
    print()
    print("FRAGMENTS - the library itself")
    try:
        import heron_fragment as FRAG
    except ImportError as exc:
        unfinished("brain/heron_fragment.py will not import: %s" % exc)
        return

    found, problems = FRAG.load_all()
    for line in problems:
        unfinished("fragment library: %s" % line)

    broken = 0
    unproven = []
    for frag in found.values():
        bad = FRAG.validate(frag)
        if bad:
            broken += 1
            unfinished("fragment %s: %s" % (frag.slug, bad[0]))
        if frag.status not in ("PROVEN", "PRODUCTION"):
            unproven.append(frag.id)

    print("  %d fragment(s), %d well-formed" % (len(found), len(found) - broken))
    if unproven:
        waiting("%d fragment(s) below PROVEN: %s"
                % (len(unproven), ", ".join(sorted(unproven))),
                "a real Revit - D-30 needs a proof with a negative case")


def check_capabilities_and_graph():
    """The registry and the graph, over the real library."""
    print()
    print("CAPABILITIES AND GRAPH")
    import tempfile, shutil
    home = tempfile.mkdtemp(prefix="heron-gaps-")
    os.environ["HERON_KNOWLEDGE"] = home
    try:
        import heron_scope as SCOPE
        import heron_capability as CAP
        import heron_graph as GRAPH

        SCOPE.rebuild()
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            CAP.rebuild(store)
            for line in CAP.problems(store):
                unfinished("capability registry: %s" % line)
            for name, why in CAP.gaps(store):
                unfinished("capability %s has no provider (%s)" % (name, why))

            found = GRAPH.orphans(store)
            for fragment_id, why in found:
                unfinished("orphan %s: %s" % (fragment_id, why))

            caps = sorted(set(r["capability"] for r in store.fragments()))
            print("  %d capability(ies), %d orphan(s)" % (len(caps), len(found)))
            if not found:
                print("  ok    every filter has a consumer, every action a feed")
        finally:
            store.close()
    finally:
        shutil.rmtree(home, ignore_errors=True)
        os.environ.pop("HERON_KNOWLEDGE", None)


def check_brain_is_reachable():
    """
    Is anything the brain built actually CALLABLE from a conversation?

    Every other section here asks whether a thing exists. This one asks whether
    it is wired to anything, and it exists because the answers differed: on
    2026-08-29 this tool reported everything clean while all eight Phase 2
    modules, seven fragments and ten skills sat unreachable - built, tested,
    and imported by nothing but their own tests.

    The host (Claude Code) is the Orchestrator - D-01, and docs/02 s7 - so it
    reaches Heron ONLY through the MCP tool surface. If no tool consults the
    capability registry, then no request can resolve through a capability, and
    Phase 2's third definition-of-done clause is open however complete the
    modules underneath are.

    A checker built from a build order can only ask whether the build order was
    followed. That is what the previous sections do, and it is why they all
    passed.
    """
    print()
    print("THE BRAIN - built is not the same as reachable")

    brain_modules = sorted(
        n[:-3] for n in os.listdir(os.path.join(ROOT, "brain"))
        if n.startswith("heron_") and n.endswith(".py"))

    callers = []
    for folder in ("mcp/client", "mcp/server", "platform/Heron.Core",
                   "revit/Heron.Bridge", "revit/Heron.Revit.Addin"):
        full = os.path.join(ROOT, *folder.split("/"))
        if not os.path.isdir(full):
            continue
        for name in sorted(os.listdir(full)):
            if not name.endswith(".py"):
                continue
            text = read(*(folder.split("/") + [name]))
            # An import, not a mention: a comment naming a module is not a
            # call site, and this file itself is the reason to be strict.
            for module in brain_modules:
                if re.search(r"^\s*(?:import|from)\s+%s\b" % re.escape(module),
                             text, re.M):
                    callers.append("%s/%s -> %s" % (folder, name, module))

    print("  %d brain module(s), %d import(s) of them outside brain/ and tests/"
          % (len(brain_modules), len(callers)))
    if callers:
        for line in callers:
            print("  ok    %s" % line)
    else:
        unfinished(
            "the brain is unreachable from the host: %d module(s) in brain/ "
            "and not one is imported by mcp/ - so no MCP tool can resolve a "
            "request through a capability, which is Phase 2's third "
            "definition-of-done clause. Needs no Revit" % len(brain_modules))

    # AND WHETHER ANYTHING TESTS IT, WHICH THE BUILD ORDER ABOVE CANNOT SEE.
    # That check reads the fourteen steps docs/27 describes; brain/ has
    # modules at higher steps, and `heron_audit.py` - Golden Rule 14's whole
    # requirement for the half of Heron that never reaches Revit, writing
    # into an append-only file - sat at step 17 with NO suite importing it
    # and nothing said so. Row 5b-91. An import, not a filename: one suite
    # covers several modules by design, and six modules have no suite of
    # their own NAME while every one of them is well covered.
    tested = set()
    tests_dir = os.path.join(ROOT, "tests")
    for name in sorted(os.listdir(tests_dir)):
        if not name.endswith(".py"):
            continue
        text = read("tests", name)
        for module in brain_modules:
            if suite_loads(text, module):
                tested.add(module)

    untested = [m for m in brain_modules if m not in tested]
    if untested:
        unfinished(
            "%d brain module(s) are imported by no suite at all: %s. The "
            "BUILD ORDER check above cannot see this - it reads the fourteen "
            "steps docs/27 describes, and a module above them is invisible "
            "to it. Needs no Revit"
            % (len(untested), ", ".join("brain/%s.py" % m for m in untested)))
    else:
        print("  ok    every one of the %d is imported by at least one suite"
              % len(brain_modules))


def check_register():
    """NEEDS-CHECKING, split the same way this tool splits everything."""
    print()
    print("THE REGISTER - what it says is left")
    text = needs_checking_text()
    # ONE LETTER OR MORE - [A-Z]+, not [A-Z]. One letter hid every two-letter
    # group - AA, AB and on - until 2026-09-23: checks waiting on the owner that
    # never reached him, in owner-queue.py, check-gaps.py and balance-of-work.py
    # alike. FRAGMENT-ISSUES row 5b-156.
    rows = re.findall(r"^\| (~~)?\*\*([A-Z]+\d+[a-z]?)\*\*(~~)?\s*\|(.*)$",
                      text, re.M)
    done = [r for r in rows if r[0]]
    left = [r for r in rows if not r[0]]
    print("  %d row(s), %d done, %d left" % (len(rows), len(done), len(left)))

    # EACH ROW READ WITH ITS GROUP'S HEADING, as owner-queue.py reads it - the
    # heading often says what the whole group needs (row 5b-1173). Its OWN
    # group's, from the register's one reader of it: the last `## Group`
    # heading passed was taken here until 2026-11-20, so the dated groups AC
    # to AF, which have none, borrowed the newest group's (row 5b-1861).
    heading_of, line_of = NCR.headings_of(text), {}
    for line in text.split("\n"):
        m = re.match(r"^\|\s*\*\*([A-Z]+\d+[a-z]?)\*\*", line)
        if m:
            line_of[m.group(1)] = line

    for _s, item, _e, body in left:
        group = re.match("[A-Z]+", item).group(0)
        if group == "R":
            waiting("%s - a conversation at the PC" % item, "the owner")
        elif item in ("A4", "A6", "A8"):
            # A8 is the MCP tool surface being SERVED, not just declared. It
            # needs Windows and Claude Code and no Revit at all - filing it
            # under "needs a real Revit" would hide a row that a PC session
            # could clear in two minutes.
            waiting("%s - %s" % (item, body.split("|")[0].strip()[:60]), "Windows")
        else:
            check = body.split("|")[0].strip()
            waiting("%s - %s" % (item, check[:60]),
                    need_of(heading_of.get(item, "") + " " + line_of[item]))


# WHAT A ROW SAYS IT NEEDS, read from its own check cell, before Revit is
# assumed. Row 5b-199: A15 and K3 say they need a machine that reaches
# huggingface.co, or a network, and AK1 is the cloud environment's settings -
# all three printed under "needs a real Revit", in a cloud session that could
# have run two of them. A list of ids is how they were missed; the words are
# already in every row. Those words live in needs-checking-register.py's
# need_of() since row 5b-1173, read by owner-queue.py as well.


def need_of(text):
    """What one open row waits on - read by the register's one reader of a
    row's needs, which owner-queue.py asks too (row 5b-1173). A row that says
    nothing is a real Revit's, as this tool has always shown it: the register
    is what no Revit has proved."""
    return NEED_SHOWN.get(NCR.need_of(text), "a real Revit")


NEED_SHOWN = {
    "network": "a network that can reach a model host",
    "cloud": "a cloud session, after the owner sets its environment",
    "windows": "Windows",
}


def main():
    print("Heron - what is unfinished, and what is only waiting")
    print("=" * 62)
    check_steps()
    check_tests()
    check_tools()
    check_agents()
    check_fragments()
    check_capabilities_and_graph()
    check_brain_is_reachable()
    check_register()
    check_reports()

    print()
    print("=" * 62)
    if UNFINISHED:
        print("UNFINISHED - %d thing(s) that COULD be done here, now:" % len(UNFINISHED))
        for line in UNFINISHED:
            print("  - %s" % line)
    else:
        print("UNFINISHED - nothing. Everything buildable here is built,")
        print("             every test passes, every checker is clean.")

    print()
    by_need = {}
    for what, needs in WAITING:
        by_need.setdefault(needs, []).append(what)
    print("WAITING - %d item(s), and none of them are work anybody can do here:"
          % len(WAITING))
    for needs in sorted(by_need):
        print("  needs %s:" % needs)
        for what in by_need[needs]:
            print("     - %s" % what)

    print()
    print("REPORTS - %d question(s) for a person; they never change the exit "
          "code:" % len(REPORTS))
    for line in REPORTS:
        print("  - %s" % line)

    print()
    print("The exit code follows the UNFINISHED list only. Waiting is not")
    print("failing - but a waiting item is still UNPROVEN, and no number of")
    print("days spent waiting makes D3 any more true.")
    return 1 if UNFINISHED else 0


if __name__ == "__main__":
    sys.exit(main())
