#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A card's own C#, run against a stand-in model, and the word its answer ends on.

    import cards_run as RUN
    bench = RUN.Bench(base)
    answers = bench.run(HARNESS, {"csv": "export-parameters-to-csv"}, CASES)
    bench.word("export-parameters-to-csv", answers[0])      # KEPT, REFUSED ...

Not a suite: what tests/test_*_run suites share (tests/support, row 5b-461).

THE WHOLE of each fragment.cs goes into the harness where it says %(name)s, and every
value its card declares where it says %(name.said)s, so a test reads what ships and
never a copy of it. No vendor type is named: the
harness brings its own small classes. What Revit itself answers is NEEDS REAL REVIT.

THE WORD is taken from mcp/server/heron_server_core.py's own `kept_nothing` and
`read_refusal`, off the card's own `provides`. A sentence that says no and an outcome
line that says KEPT is the fault these tests are for, and only the two together show it.
"""

import ast
import importlib.util
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
TESTS = os.path.dirname(HERE)
_SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(TESTS, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(RUNNER)

FAILURES = RUNNER.FAILURES
COULD_NOT_RUN = RUNNER.COULD_NOT_RUN
CouldNotBuild = RUNNER.CouldNotBuild
ROOT = RUNNER.ROOT


def check(ok, what, saw=None):
    """One line, what was seen when it is not so, and whether it was so."""
    RUNNER.check(ok, what)
    if not ok and saw is not None:
        print("        saw: %s" % (saw,))
    return bool(ok)


sys.path.insert(0, os.path.join(ROOT, "brain"))
import heron_fragment as HF                                       # noqa: E402

UNSEEN = {"events": 0, "unreadable": 0, "witnessed": False, "total": 0}
KEPT, ANSWERED = "KEPT", "ANSWERED"


def _outcome_code():
    """The outcome rules, READ out of the file and not imported: it needs the MCP
    SDK, which CI's sweep does not install (as tests/test_state_results.py)."""
    path = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
    with io.open(path, encoding="utf-8") as handle:
        tree = ast.parse(handle.read())
    wanted = ("NOTHING_CHANGED", "REFUSED", "kept_nothing", "_by_its_results",
              "_refused_beside_its_state", "_own_no", "read_refusal")
    body = [node for node in tree.body
            if getattr(node, "name", None) in wanted
            or (isinstance(node, ast.Assign)
                and any(getattr(one, "id", None) in wanted for one in node.targets))]
    names = {"os": os, "sys": sys}
    exec(compile(ast.Module(body=body, type_ignores=[]), path, "exec"), names)
    return names


OUTCOME = _outcome_code()
REFUSED, NOTHING_CHANGED = OUTCOME["REFUSED"], OUTCOME["NOTHING_CHANGED"]


def described(value):
    """A value as the add-in writes it: a list as its count, a flag as its word."""
    if value is None:
        return "(null)"
    if isinstance(value, bool):
        return "True" if value else "False"
    if isinstance(value, (list, dict)):
        return "%d item(s)" % len(value)
    return str(value)


# Every value the card declares, by name: an id or an element as its own text, a list as one.
TOLD = r"""
public static class HeronTold
{
    private static object One(object value)
    {
        if (value == null || value is string || value is bool || value is int || value is long || value is double) return value;
        var many = value as System.Collections.IEnumerable;
        if (many == null) return value.ToString();
        var list = new System.Collections.Generic.List<object>();
        foreach (var each in many) list.Add(One(each));
        return list;
    }
    public static System.Collections.Generic.Dictionary<string, object> All(params object[] pairs)
    {
        var all = new System.Collections.Generic.Dictionary<string, object>();
        // An id that names nothing is written "(null)" by the add-in, never as its number.
        for (var i = 0; i < pairs.Length; i += 2)
            all[(string)pairs[i]] = pairs[i + 1] != null && pairs[i + 1].GetType().Name == "ElementId" && pairs[i + 1].ToString() == "-1"
                ? null : One(pairs[i + 1]);
        return all;
    }
}
"""


class Bench(object):
    """The cards of one tree: this one, or the older one named on the command line."""

    def __init__(self, base=None):
        self.base = os.path.abspath(base or (sys.argv[1] if len(sys.argv) > 1 else ROOT))
        self.tfm = RUNNER._tfm()

    def path(self, card, *rest):
        return os.path.join(self.base, "brain", "fragments", card, *rest)

    def provides(self, card):
        return [p for p in HF.load(self.path(card)).provides() if isinstance(p, dict) and p.get("name")]

    def word(self, card, answer):
        """The outcome word of this answer from this card, no model change seen."""
        frag = HF.load(self.path(card))
        provides = self.provides(card)
        reply = {"changes": UNSEEN, "provides": dict((p["name"], described(answer[p["name"]]))
                                                     for p in provides if p["name"] in answer)}
        if str(frag.data.get("risk") or "").upper() in ("READ", "ANALYZE"):
            return REFUSED if OUTCOME["read_refusal"](reply, provides) else ANSWERED
        return OUTCOME["kept_nothing"](reply, provides) or KEPT

    def run(self, source, cards, cases):
        """One answer a case, or None when the C# itself is at fault."""
        for key, card in cards.items():
            source = source.replace("%(" + key + ".said)s", "HeronTold.All(%s)" % ", ".join(
                '"%s", %s' % (p["name"], p["name"]) for p in self.provides(card)))
            with io.open(self.path(card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
                source = source.replace("%(" + key + ")s", handle.read())
        source += TOLD
        work = tempfile.mkdtemp(prefix="heron-cards-")
        try:
            for name, text in (("Program.cs", source), ("HeronDelete.csproj", RUNNER.PROJECT % self.tfm),
                               ("cases.json", json.dumps(cases))):
                with io.open(os.path.join(work, name), "w", encoding="utf-8") as handle:
                    handle.write(text)
            out = os.path.join(work, "out")
            built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                                   stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            if built.returncode != 0:
                words = (built.stdout or b"").decode("utf-8", "replace")
                print("\n".join("    " + line for line in words.splitlines()[-25:]))
                if not RUNNER.against_the_code(words):
                    raise CouldNotBuild()
                return None
            ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json")],
                                 stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
            if ran.returncode != 0 or len(lines) != len(cases):
                print("\n".join("    " + line for line in lines[-25:]))
                return None
            return [json.loads(line) for line in lines]
        finally:
            shutil.rmtree(work, ignore_errors=True)


def suite(title, body):
    """Run `body(bench)` with the exit codes every suite here has: 0, 1, or 3 when
    .NET is absent or cannot build, which is NOT a pass."""
    print(title)
    bench = Bench()
    if bench.tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return COULD_NOT_RUN
    try:
        body(bench)
    except CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return COULD_NOT_RUN
    print()
    print("%d FAILED" % len(FAILURES) if FAILURES else "All passed.")
    return 1 if FAILURES else 0
