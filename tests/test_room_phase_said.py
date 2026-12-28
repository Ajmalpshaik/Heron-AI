#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
PLACE_ROOMS with no phase named says which phases there are - its own lines, run
against a stand-in model.

    python tests/test_room_phase_said.py             # this repository
    python tests/test_room_phase_said.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2974. The refusal said "name the phase" and named none, so the modeller had to
look them up; and a model with one phase, where there is nothing to choose, was refused
the same way.

WHAT IT CANNOT SAY
------------------
That Revit's Document.Phases and VIEW_PHASE answer as the stand-in does: NEEDS REAL
REVIT, Group VT. Exits 3 when .NET is absent or cannot build here, NOT a pass.
"""

import importlib.util
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT
CARD = os.path.join(ROOT, "brain", "fragments", "place-rooms", "impl", "any", "fragment.cs")

PROGRAM = r"""
namespace HeronPhase
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;

    public enum BuiltInParameter { VIEW_PHASE }
    public class ElementId { public static readonly ElementId InvalidElementId = new ElementId(); }
    public class Element { public string Name; public ElementId Id = new ElementId(); }
    public class Phase : Element { }
    public class Level : Element { }
    public class Parameter { public ElementId Id; public ElementId AsElementId() { return Id; } }
    public class View : Element
    {
        public Phase Shows; public bool Throws;
        public Parameter get_Parameter(BuiltInParameter which)
        {
            if (Throws) throw new InvalidOperationException("no phase here");
            return Shows == null ? null : new Parameter { Id = Shows.Id };
        }
    }
    public class Document
    {
        public List<Phase> Phases = new List<Phase>();
        public List<Element> All = new List<Element>();
        public View ActiveView;
        public Element GetElement(ElementId id) { return All.FirstOrDefault(e => e.Id == id); }
    }
    public static class Program
    {
        static string[] Ask(Document doc, ElementId phaseId, bool wantAreas, int kindsSaid)
        {
            string refused = null;
            //%old%
#line 1 "place-rooms/fragment.cs (its phase lines)"
//%lines%
#line default
            if (phase == null && !wantAreas)
            {
//%refusal%
            }
            return new[] { phase == null ? "" : phase.Name, refused ?? "", phaseUsed };
        }
        public static int Main()
        {
            foreach (var name in new[] { "one", "two", "two no view", "two view throws", "wrong id", "named", "area" })
            {
                var doc = new Document();
                Phase existing = new Phase { Name = "Existing" }, fresh = new Phase { Name = "New Construction" };
                doc.Phases.Add(existing);
                if (name != "one" && name != "wrong id" && name != "area") doc.Phases.Add(fresh);
                doc.All.AddRange(doc.Phases);
                var level = new Level { Name = "Level 1" };
                doc.All.Add(level);
                doc.ActiveView = name == "two no view" ? null : new View { Name = "Level 1 Plan", Shows = fresh, Throws = name == "two view throws" };
                Console.WriteLine(JsonSerializer.Serialize(Ask(doc, name == "named" ? existing.Id : name == "wrong id" ? level.Id
                    : ElementId.InvalidElementId, name == "area", 1)));
            }
            return 0;
        }
    }
}
"""

BOTH = "This model has: 'Existing', 'New Construction'."
# the case: the phase taken, the words in the refusal, the words not in it, the words of phaseUsed
CASES = [
    ("one phase and none named: it is taken and said", "Existing", [], [], "'Existing' is the only one"),
    ("two: refused, both named, and the one the view in front shows", "",
     ["name the phase.", BOTH, "'Level 1 Plan', shows 'New Construction'"], [], ""),
    ("two and no view in front: both named", "", [BOTH], ["view in front"], ""),
    ("two and a view that has no phase to read: both named", "", [BOTH], ["view in front"], ""),
    ("an id that is no phase is never replaced, even with one phase", "", ["This model has: 'Existing'."], [], ""),
    ("the phase named is the one used, with nothing said", "Existing", [], [], ""),
    ("an area has no phase, and none is taken for it", "", [], [], ""),
]


def between(text, first, last):
    rest = text[text.index(first):]
    return rest[:rest.index(last)]


def run(tfm, work):
    with io.open(CARD, encoding="utf-8") as fh:
        card = fh.read()
    refusal = between(card, 'refused = "name the phase', "\n}")
    program = (PROGRAM.replace("//%lines%", between(card, "var phase = phaseId == null", "// VERSION 3. Names and numbers"))
               .replace("//%refusal%", refusal)
               .replace("//%old%", "" if "phaseUsed" in card else 'var phaseUsed = "";'))
    for name, body in (("Program.cs", program), ("HeronDelete.csproj", RUNNER.PROJECT % tfm)):
        with io.open(os.path.join(work, name), "w", encoding="utf-8") as fh:
            fh.write(body)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll")], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(CASES):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def main():
    print("PLACE_ROOMS with no phase named says which there are (row 5b-2974)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-phase-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1
    for (what, taken, needed, never, used), (phase, refused, phase_used) in zip(CASES, said):
        ok = (phase == taken and all(each in refused for each in needed) and not any(each in refused for each in never)
              and (used in phase_used if used else phase_used == ""))
        check(ok, "%s: %r %r %r" % (what, phase, refused, phase_used) if not ok else what)
    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    %d cases" % len(CASES))
    return 0


if __name__ == "__main__":
    sys.exit(main())
