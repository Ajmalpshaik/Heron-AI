# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
check-reachable.py - the three ways this check has already been got wrong.

    python tests/test_reachable.py

The tool answers one question: is this function called by anything that is not
a test? Getting it wrong in the permissive direction reports nothing and looks
healthy. Getting it wrong in the strict direction reports every CLI subcommand
as dead and gets switched off. Both failures are silent, so the cases are here.

WHAT IT PROVES
  1. A dict literal `{"go": run_it}` IS dispatch, and a `getattr(m, "x")` IS
     dispatch. Every CLI subcommand in this repository is reached one of those
     two ways, and a check that missed them would call them all dead. What is
     recorded is the FUNCTION and not the key, and the getattr name is the
     SECOND argument and not the last - case 2b, which the tool failed twice
     over until 2026-09-22.
  1b. A RESULT DICT IS NOT DISPATCH. `{"check": name, "passed": True}` is the
     commonest shape in brain/, and reading it as dispatch hid 52 of the 400
     public production function names from this report for good.
  2. A STRING LITERAL ON ITS OWN IS NOT DISPATCH, and this is the case that
     motivated the whole file. The first version treated any `"remember"` as
     dispatch; tools/measure-routes.py contains one, inside the `ast`
     comparison that finds callers of `remember` - so THE TOOL WRITTEN TO FIND
     THE PROBLEM MADE THE PROBLEM INVISIBLE TO THE NEXT TOOL.
  3. A helper called inside its own module is not a hit.
  4. A decorated function is not a hit - an `@server.tool()` is called by the
     host, not by code, and reporting them all would bury everything else.
  5. A file that will not parse is NAMED. "Nothing calls it" must never be an
     artefact of a file nobody could read.
  6. Something already explained is separated from something that is not, so
     the top of the report is only what nobody has answered.

WHAT IT DOES NOT PROVE. That a hit is a defect. Three of the current hits are
deliberate and say so.
"""

import io
import os
import sys
import shutil
import tempfile
import importlib.util

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FAILURES = []


def load(root=None):
    path = os.path.join(ROOT, "tools", "check-reachable.py")
    spec = importlib.util.spec_from_file_location("check_reachable", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    if root is not None:
        module.ROOT = root
        module.RECORDED = {}
    return module


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def write(root, rel, body):
    path = os.path.join(root, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    io.open(path, "w", encoding="utf-8").write(body)


def names(tool):
    found, _unreadable = tool.hits()
    return set(n for _rel, n, _tests in found)


def main():
    work = tempfile.mkdtemp(prefix="heron-reach-")
    try:
        tool = load(work)

        print("1. A function only a test calls is a hit")
        print("-" * 66)
        write(work, "brain/thing.py", "def lonely(store):\n    return 1\n")
        write(work, "tests/test_thing.py",
              "import thing\ndef go():\n    thing.lonely(None)\n")
        check("lonely" in names(tool), "a test-only caller is reported")

        print()
        print("2. Dispatch by structure is not a hit")
        print("-" * 66)
        write(work, "brain/cli.py",
              "def accept(a):\n    return a\n"
              "def restamp(a):\n    return a\n"
              "TABLE = {'accept': accept}\n")
        write(work, "brain/dyn.py",
              "import cli\ndef go(n):\n    return getattr(cli, 'restamp')\n")
        got = names(tool)
        check("accept" not in got,
              "{'accept': accept} is dispatch - a dict literal whose value is "
              "the function")
        check("restamp" not in got, "getattr(m, 'restamp') is dispatch too")

        print()
        print("2b. It is the VALUE that is dispatched, not the key - and the")
        print("    value has to be a function")
        print("-" * 66)
        # Case 2 above uses {'accept': accept}, where the key and the function
        # name are the same word. NO DISPATCH TABLE IN THIS REPOSITORY IS
        # SHAPED THAT WAY - measured, all thirteen: "accept": cmd_accept,
        # "header_disagreements": disagreements, ".md": _read_text. So case 2
        # passed on a coincidence the real tree does not supply.
        write(work, "brain/table.py",
              "def run_it(a):\n    return a\n"
              "WHAT = {'go': run_it}\n")
        write(work, "brain/result.py",
              "def shape(count):\n    return {'widget': count}\n")
        write(work, "brain/widget.py", "def widget(a):\n    return a\n")
        write(work, "brain/cli3.py", "def restamp2(a):\n    return a\n")
        write(work, "brain/dyn3.py",
              "import cli3\ndef pick():\n"
              "    return getattr(cli3, 'restamp2', None)\n")
        got = names(tool)
        check("run_it" not in got,
              "{'go': run_it} suppresses run_it, the function - storing the "
              "key 'go' instead suppresses nothing, because hits() asks by "
              "function name")
        check("widget" in got,
              "{'widget': count} is a RESULT, not dispatch - a value that is "
              "a parameter names no function, and matching any {str: Name} "
              "put 636 words in the suppression list, 52 of them production "
              "function names")
        check("restamp2" not in got,
              "getattr(m, 'restamp2', None) is dispatch too - the name is the "
              "SECOND argument, and 183 of this tree's 191 getattr calls have "
              "a third")
        # And the value has to be a function OF THAT FILE. Taking any Name
        # moves the leak from the key to the value rather than closing it:
        # measured, 37 public production names still get in that way, `want`
        # among them - which this tool's own comment calls Q-47's whole
        # subject.
        write(work, "brain/wanted2.py", "def want2(a):\n    return a\n")
        write(work, "brain/localdict.py",
              "def shape2():\n    want2 = 3\n    return {'how_many': want2}\n")
        check("want2" in names(tool),
              "a LOCAL VARIABLE as a dict value names no function - taking "
              "any Name leaks 37 production names into the suppression list")

        print()
        print("3. A bare string literal is NOT dispatch - the case that")
        print("   motivated this file")
        print("-" * 66)
        write(work, "brain/writer.py", "def remember(store, text):\n    return 1\n")
        write(work, "tests/test_writer.py",
              "import writer\ndef go():\n    writer.remember(None, 'x')\n")
        write(work, "tools/finder.py",
              "# a tool that LOOKS FOR callers of remember\n"
              "def scan(called):\n"
              "    if called == 'remember':\n"
              "        return True\n"
              "    return False\n")
        check("remember" in names(tool),
              "a tool comparing against the string 'remember' does NOT make "
              "remember() look reachable")

        print()
        print("4. A helper used inside its own module is not a hit")
        print("-" * 66)
        write(work, "brain/self.py",
              "def helper(x):\n    return x\n"
              "def go(x):\n    return helper(x)\n")
        got = names(tool)
        check("helper" not in got, "helper() is called by its own module")
        check("go" in got, "and go() is judged on its own merits, not helper's "
                           "- nothing calls it, so it is reported")

        print()
        print("4b. A function handed on as a value in its own file is in use")
        print("-" * 66)
        write(work, "brain/ordered.py",
              "def by_size(x):\n    return x\n"
              "def pick_it():\n    return 1\n"
              "def at_top():\n    return 1\n"
              "CHOSEN = at_top\n"
              "def order(rows, pick=None):\n"
              "    pick = pick or pick_it\n"
              "    return sorted(rows, key=by_size), pick\n")
        write(work, "brain/shadow.py",
              "def limit(x):\n    return x\n"
              "def total(x):\n    return x\n"
              "def itself(x):\n    again = itself\n    return again\n"
              "def use(limit):\n    total = 3\n"
              "    return [limit, total, (lambda total: total)]\n")
        got = names(tool)
        check("by_size" not in got, "sorted(rows, key=by_size) is a use of by_size()")
        check("pick_it" not in got, "`pick or pick_it` is a use of pick_it()")
        check("at_top" not in got, "and so is a module-level `CHOSEN = at_top`")
        check("limit" in got and "total" in got,
              "a PARAMETER and a LOCAL of the same name are not - the function "
              "they hide is still reported")
        check("itself" in got, "nor is a function naming only itself")

        print()
        print("5. A decorated function is not a hit")
        print("-" * 66)
        write(work, "brain/served.py",
              "def deco(f):\n    return f\n\n@deco\ndef exposed(x):\n    return x\n")
        check("exposed" not in names(tool),
              "@deco means something else calls it - an @server.tool() is "
              "called by the host, not by code")

        print()
        print("6. A file that will not parse is NAMED, never skipped")
        print("-" * 66)
        write(work, "brain/broken.py", "def go(:\n")
        _found, unreadable = tool.hits()
        check("brain/broken.py" in unreadable,
              "the unreadable file is reported, so 'nothing calls it' is "
              "never an artefact of a file nobody could read")

        print()
        print("6b. A nested closure and a class method are not module surface")
        print("-" * 66)
        write(work, "brain/nested.py",
              "import threading\n"
              "def outer(handle):\n"
              "    def reader():\n        return handle.read()\n"
              "    return threading.Thread(target=reader)\n")
        write(work, "brain/methods.py",
              "class Health(object):\n"
              "    def worst(self):\n        return 1\n")
        got = names(tool)
        check("reader" not in got,
              "a closure handed to threading.Thread is not a module's public "
              "surface - heron_bridge_client.reader was reported as called by "
              "NOTHING AT ALL")
        check("worst" not in got,
              "and neither is a class method - one reached through an "
              "instance cannot be attributed by name at all")

        print()
        print("6c. A reference passed as a VALUE is a use, but only qualified")
        print("-" * 66)
        write(work, "brain/passed.py", "def handler(x):\n    return x\n")
        write(work, "brain/uses.py",
              "import passed\ndef go(t):\n    return t(passed.handler)\n")
        check("handler" not in names(tool),
              "`passed.handler` without calling it IS a use - a callback "
              "handed to something else")

        write(work, "brain/lonely.py", "def wanted(x):\n    return x\n")
        write(work, "brain/haslocal.py",
              "def go():\n    wanted = 3\n    return wanted + 1\n")
        check("wanted" in names(tool),
              "a LOCAL VARIABLE of the same name is NOT a use - counting "
              "bare names lost want(), which is Q-47's whole subject, to "
              "locals called `want` in three other modules")

        print()
        print("7. tests/ and tools/ are searched but never reported")
        print("-" * 66)
        write(work, "tests/helper_only.py", "def only_in_tests():\n    return 1\n")
        write(work, "tools/tool_only.py", "def only_in_tools():\n    return 1\n")
        got = names(tool)
        check("only_in_tests" not in got and "only_in_tools" not in got,
              "a function defined in tests/ or tools/ is never a hit - the "
              "question is about PRODUCTION code")
    finally:
        shutil.rmtree(work, ignore_errors=True)

    print()
    print("7b. An excuse that no longer applies is reported as stale")
    print("-" * 66)
    # D-54's lesson applied to this tool's own record: a sentence describing a
    # gap has to be corrected when the gap closes. Without this, RECORDED would
    # go on excusing remember() for ever after somebody wired it up.
    import io as _io
    import sys as _sys
    tool = load()
    tool.RECORDED = dict(tool.RECORDED)
    tool.RECORDED[("brain/nowhere.py", "gone")] = "an excuse for a non-hit"
    buf = _io.StringIO()
    keep, _sys.stdout = _sys.stdout, buf
    try:
        tool.main([])
    finally:
        _sys.stdout = keep
    out = buf.getvalue()
    check("THE RECORD IS OUT OF DATE" in out,
          "an excuse for something that is no longer unreached is reported")
    check("nowhere.py" in out, "and it is named, so it can be removed")

    tool = load()
    buf = _io.StringIO()
    keep, _sys.stdout = _sys.stdout, buf
    try:
        tool.main([])
    finally:
        _sys.stdout = keep
    check("THE RECORD IS OUT OF DATE" not in buf.getvalue(),
          "and the section is silent when every excuse still applies")

    print()
    print("8. The real tree, reported not asserted")
    print("-" * 66)
    tool = load()
    found, unreadable = tool.hits()
    new = [h for h in found if (h[0], h[1]) not in tool.RECORDED]
    check(not unreadable, "every .py in the tree parses (%r)" % unreadable)
    print("        %d unreached, %d of them already explained"
          % (len(found), len(found) - len(new)))
    for rel, name, tests in new:
        print("        %-34s %s" % (rel, name))
    check(len(found) < 40,
          "the check is sharp rather than a dump (%d hits) - a naive version "
          "of this reported 248" % len(found))

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1

    print("PASSED - structure counts as dispatch and prose does not, a helper")
    print("is not dead because it is local, and an unreadable file is named.")
    print()
    print("It does not prove a hit is a defect. Several are deliberate.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
