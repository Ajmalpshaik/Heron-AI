# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-DEV-UNT-011
# Heron-Step:   15
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The suite sweep - what it must do, asserted.

    python tests/test_unit_test.py

WHAT IT PROVES
  1. SUITES ARE DISCOVERED, NOT LISTED. A suite added to the tree is swept
     without anything being told about it.

  2. EXIT 3 IS WAITING, NOT FAILING, and a waiting suite is never counted
     as a pass. This is the one distinction the agent exists for.

  3. EVERY FAILURE CARRIES THE LAST LINE IT PRINTED, and `sharedReason`
     fires only when they all say the same thing - because "3 failed" is
     the shape a real regression hides in.

  4. IT RUNS AND IT DOES NOT FIX. `ranAnything` is true, `fixedAnything`
     is false, and no suite file is modified by a sweep.

  5. --json CARRIES THE SPLIT ACROSS TO A CALLER. The printed report is
     for a person; CI needs to know which suites are WAITING as against
     FAILED, and it kept a second copy of this sweep in bash for want of
     an answer (row 5b-49). A waiting suite must never appear in `failed`.

  6. EVERY FAILURE THE CONTRACT DECLARES IS NAMED AND REACHED. The names
     are READ FROM THE CONTRACT, never typed here - a test that agrees
     only with itself is what let a withdrawn agent keep its contract
     (PROPOSALS F27).

IT SWEEPS A FIXTURE, NOT HERON
-------------------------------
Every case below builds a small tests/ tree in a temporary directory and
points the agent at it. Running every suite in this repository inside one
of its own suites would take ten minutes and would make this test fail
whenever anything else did, which is the opposite of a test.
"""

import io
import json
import os
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_unit_test as UNT                                  # noqa: E402
import heron_contract as CON                                   # noqa: E402

FAILURES = []
CHECKED = []

# What a fixture suite does, by name. The body is what the real thing
# reads: an exit code, and a last line to be carried back.
BODIES = {
    "test_green.py": "print('all good')\nraise SystemExit(0)\n",
    "test_waiting.py": "print('needs the MCP SDK')\nraise SystemExit(3)\n",
    "test_red.py": "print('FAIL the level moved 304.8x')\nraise SystemExit(1)\n",
    "test_red_too.py": "print('FAIL the level moved 304.8x')\nraise SystemExit(1)\n",
    "test_other.py": "print('FAIL something else entirely')\nraise SystemExit(1)\n",
    "test_slow.py": "import time\ntime.sleep(30)\n",
    "test_silent.py": "raise SystemExit(1)\n",
}


def check(condition, what):
    CHECKED.append(what)
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def tree(names):
    """A repository root holding exactly these suites."""
    where = tempfile.mkdtemp(prefix="heron-sweep-")
    os.makedirs(os.path.join(where, "tests"))
    for name in names:
        io.open(os.path.join(where, "tests", name), "w",
                encoding="utf-8").write(BODIES[name])
    return where


def main():
    reached = set()
    made = []

    def sweep(names, **kw):
        where = tree(names)
        made.append(where)
        out = UNT.sweep(root=where, **kw)
        if out.get("refused"):
            reached.add(out["refused"])
        return out, where

    try:
        print("\n1. suites are discovered, not listed")
        out, where = sweep(["test_green.py", "test_waiting.py"])
        check(out["of"] == 2, "two suites in the tree, two swept")
        io.open(os.path.join(where, "tests", "test_extra.py"), "w",
                encoding="utf-8").write("raise SystemExit(0)\n")
        again = UNT.sweep(root=where)
        check(again["of"] == 3,
              "a third appears in the tree and is swept, nothing told")
        check("test_extra.py" in again["ok"], "and it is the new one")

        print("\n2. exit 3 is WAITING, and waiting is not passing")
        out, _ = sweep(["test_green.py", "test_waiting.py"])
        check(out["passed"] is True, "a waiting suite does not fail the sweep")
        check([w["suite"] for w in out["waiting"]] == ["test_waiting.py"],
              "it is listed as waiting")
        check("test_waiting.py" not in out["ok"],
              "and NOT as a pass - it proved nothing either way")
        check(out["waiting"][0]["why"] == "needs the MCP SDK",
              "carrying the reason it printed")
        check(any("unproven" in line for line in out["unjudged"]),
              "and the answer says so unprompted")

        print("\n3. a failure carries its last line, and a shared one is named")
        out, _ = sweep(["test_red.py", "test_red_too.py"])
        check(out["passed"] is False, "a real failure fails the sweep")
        check(out["failed"][0]["why"] == "FAIL the level moved 304.8x",
              "the last line it printed is the reason")
        check(out["sharedReason"] == "FAIL the level moved 304.8x",
              "two failures saying one thing is ONE finding, and it is named")
        check("machine" in out["why"],
              "and the sentence says a shared reason usually means the machine")

        out, _ = sweep(["test_red.py", "test_other.py"])
        check(out["sharedReason"] is None,
              "two failures saying two things share nothing")
        check("2 different reasons" in out["why"],
              "and are reported as two findings, not as a total")

        out, _ = sweep(["test_red.py"])
        check(out["sharedReason"] is None,
              "one failure cannot share a reason with itself")
        check("test_red.py said" in out["why"], "it is quoted instead")

        out, _ = sweep(["test_silent.py"])
        check("not one of them printed a reason" in out["why"]
              or "said: nothing at all" in out["why"],
              "a failure that printed nothing says so rather than being blank")

        print("\n4. it runs, and it fixes nothing")
        names = ["test_red.py"]
        where = tree(names)
        made.append(where)
        before = io.open(os.path.join(where, "tests", "test_red.py"),
                         encoding="utf-8").read()
        out = UNT.sweep(root=where)
        after = io.open(os.path.join(where, "tests", "test_red.py"),
                        encoding="utf-8").read()
        check(out["ranAnything"] is True, "ranAnything is true - it ran them")
        check(out["fixedAnything"] is False, "fixedAnything is false, always")
        check(before == after, "and the failing suite is byte-for-byte unchanged")
        source = io.open(os.path.join(ROOT, "brain", "heron_unit_test.py"),
                         encoding="utf-8").read()
        logic = source.split('"""', 2)[2]
        check(".skip" not in logic and "quarantine" not in logic,
              "nothing in it skips or quarantines a suite")

        print("\n5. --json carries the split across to a caller")
        where = tree(["test_green.py", "test_waiting.py", "test_red.py"])
        made.append(where)
        # main() sweeps ROOT, and ROOT is read at call time - so pointing
        # the module at the fixture is how the CLI is exercised without
        # running every suite in this repository inside one of them.
        was_root, UNT.ROOT = UNT.ROOT, where
        caught, held = io.StringIO(), sys.stdout
        try:
            sys.stdout = caught
            code = UNT.main(["heron_unit_test.py", "--json"])
        finally:
            sys.stdout = held
            UNT.ROOT = was_root
        report = json.loads(caught.getvalue())
        check(report["of"] == 3, "--json reports every suite it swept")
        check([w["suite"] for w in report["waiting"]] == ["test_waiting.py"],
              "the suite that exited 3 is in `waiting`")
        check([f["suite"] for f in report["failed"]] == ["test_red.py"],
              "and the ONLY thing in `failed` is the one that ran and broke")
        check(report["failed"][0]["why"],
              "carrying the last line it printed, so nothing has to re-run it")
        check(code == 1, "the exit code still says something failed")
        check(report["timedOut"] == [],
              "and `timedOut` is its own list, not folded into either")

        print("\n5b. a wrong command line runs nothing (row 5b-2396)")
        # `--help` WAS NOT KNOWN AND NOT SAID: it swept the whole repository.
        # Every fixture suite leaves a mark, so "nothing ran" is measured.
        BODIES["test_mark.py"] = ("import io, os\nio.open(os.path.join(os.path.dirname("
                                  "os.path.abspath(__file__)), 'ran.txt'), 'w').close()\n")
        def typed(*words):
            where = tree(["test_mark.py"])
            made.append(where)
            io.open(os.path.join(where, "tests", "notes.md"), "w", encoding="utf-8").close()
            was_root, UNT.ROOT = UNT.ROOT, where
            caught, held = io.StringIO(), sys.stdout
            try:
                sys.stdout = caught
                code = UNT.main(["heron_unit_test.py"] + list(words))
            finally:
                sys.stdout = held
                UNT.ROOT = was_root
            return code, caught.getvalue(), os.path.isfile(os.path.join(where, "tests", "ran.txt"))
        for word in ("--help", "-h"):
            code, said, ran = typed(word)
            check(code == 0 and not ran and "--suites" in said and "--jobs" in said,
                  "%s says how to use it, and runs nothing (exit %s, ran %s)" % (word, code, ran))
        for words, about in ((("--sweep",), "--sweep"), (("--suite", "test_mark.py"), "--suite"),
                             (("test_mark.py",), "test_mark.py"), (("--json", "--hlep"), "--hlep"),
                             (("--jobs", "1", "2"), "2"), (("--timeout=5",), "--timeout=5"),
                             (("--suites", "test_mark.py", "test_missing.py"), "test_missing.py"),
                             (("--suites", "notes.md"), "notes.md"), (("--suites",), "no suite")):
            code, said, ran = typed(*words)
            check(code == 2 and not ran and about in said,
                  "%s is refused by name, with exit 2, and nothing runs (exit %s, ran %s)"
                  % (" ".join(words), code, ran))
        code, said, ran = typed("--suites", "test_mark.py", "--jobs", "2", "--timeout", "60", "--json")
        check(code == 0 and ran and json.loads(said)["ok"] == ["test_mark.py"],
              "and every option it does know still works together")

        print("\n6. every failure the contract declares is reached")
        out, _ = sweep(["test_slow.py"], timeout=1)
        check(out["timedOut"] and out["timedOut"][0]["bound"] == 1,
              "a suite that hangs is TIMED_OUT at its bound")
        check(out["passed"] is False,
              "and a hung suite is not a pass - it is not a failure either")

        empty = tempfile.mkdtemp(prefix="heron-sweep-")
        made.append(empty)
        os.makedirs(os.path.join(empty, "tests"))
        out = UNT.sweep(root=empty)
        reached.add(out.get("refused"))
        check(out["refused"] == "NO_SUITES",
              "a tree with no suites is refused, not reported as passing")

        out = UNT.sweep(root=os.path.join(empty, "nowhere"))
        reached.add(out.get("refused"))
        check(out["refused"] == "NOT_A_ROOT", "a root with no tests/ is refused")

        out, _ = sweep(["test_green.py"], named=["test_missing.py"])
        check(out["refused"] == "NOT_A_SUITE",
              "a named suite that is not there is refused, never dropped")

        out, _ = sweep(["test_green.py"], timeout=0)
        check(out["refused"] == "BAD_TIMEOUT", "a timeout of zero is refused")
        out, _ = sweep(["test_green.py"], timeout="soon")
        check(out["refused"] == "BAD_TIMEOUT", "and so is one that is not a number")
        out, _ = sweep(["test_green.py"], jobs=0)
        check(out["refused"] == "BAD_JOBS",
              "zero suites at a time is refused - it would run nothing")
        out, _ = sweep(["test_green.py"], jobs="four")
        check(out["refused"] == "BAD_JOBS", "and so is a number that is not one")

        print("\n7. several at once: the same answer, sooner (row 5b-2259)")
        mixed = ["test_green.py", "test_waiting.py", "test_red.py",
                 "test_other.py", "test_silent.py"]
        one_at_a_time, _ = sweep(mixed)
        four_at_a_time, _ = sweep(mixed, jobs=4)
        for key in ("of", "ok", "waiting", "failed", "timedOut", "passed",
                    "refused", "why", "sharedReason"):
            check(one_at_a_time.get(key) == four_at_a_time.get(key)
                  if key != "failed" else
                  [dict(f, seconds=0) for f in one_at_a_time["failed"]]
                  == [dict(f, seconds=0) for f in four_at_a_time["failed"]],
                  "`%s` reads the same with four jobs as with one" % key)
        BODIES["test_nap_a.py"] = "import time\ntime.sleep(2)\n"
        BODIES["test_nap_b.py"] = "import time\ntime.sleep(2)\n"
        out, _ = sweep(["test_nap_a.py", "test_nap_b.py"], jobs=2)
        check(out["passed"] and out["seconds"] < 3.5,
              "two suites of two seconds each finish together in under "
              "3.5 s with two jobs - they really ran at once (took %ss)"
              % out["seconds"])

        contract = CON.load(os.path.join(ROOT, "brain", "agents",
                                         "HERON-DEV-UNT-011.yaml"))
        declared = set(contract["failures"])
        check(declared <= reached,
              "every failure the contract declares is reached by this suite: "
              "missing %s" % (sorted(declared - reached) or "none"))
        check(reached - {None} <= declared,
              "and nothing is refused that the contract does not declare: "
              "extra %s" % (sorted((reached - {None}) - declared) or "none"))

    finally:
        for where in made:
            shutil.rmtree(where, ignore_errors=True)

    print("\n%d checked, %d failed" % (len(CHECKED), len(FAILURES)))
    if FAILURES:
        for one in FAILURES:
            print("  FAILED  %s" % one)
        return 1
    print("\nThe sweep runs, and it does not judge.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
