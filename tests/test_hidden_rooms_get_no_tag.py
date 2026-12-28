#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A room, space or zone hidden by element in the view is not tagged there.

    python tests/test_hidden_rooms_get_no_tag.py [folder]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md). A second folder of the same shape may be
named, to see it fail on older code.

WHY IT EXISTS - row 5b-2579. Revit 2024: of two rooms, one hidden with Hide in
View > Elements, TAG_ELEMENTS_IN_VIEW said 2 placed. Revit made both tags and
draws one. TAG_VIEWS_BY_RULES finds its rooms in the whole model and did not ask
either.

WHAT IT CHECKS. The question each card asks is lifted out of it and RUN on three
rooms: a shown one, a hidden one, and one Revit will not answer for, which is
tagged as before. And as text, where the question stands: in the room branch,
before the tag is made. Both cards are over a thousand lines on Revit's own
tags, so the whole of them is not run here; Group VK runs it in Revit.
"""

import importlib.util
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "region_small_arcs", os.path.join(HERE, "test_region_small_arcs.py"))
REGION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REGION)
check = REGION.check

BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else REGION.ROOT

ASKS = re.compile(r"bool hiddenHere = false;\s*try \{ hiddenHere = element\.IsHidden\(view\); \} catch \{ \}\s*"
                  r"if \(hiddenHere\)\s*\{(?:[^{}]|\{[^{}]*\})*?continue;\s*\}", re.S)

#: (card, where the branch for rooms begins, where a room's tag is made, what the answer leaves)
CARDS = [
    ("tag-elements-in-view", r"spatialHanded\+\+;", r"\bNewRoomTag\(", 'string.Join(",", notShown) + "|" + spatialHidden'),
    ("tag-views-by-rules", r"\broomsOutside\+\+;", r"\bNewRoomTag\(", 'string.Join(",", said) + "|" + notHere'),
]

STAND = r"""
class View { }
class Category { public string Name = "Rooms"; }
class Element { public int Id; public bool Hidden, Silent;
    public bool IsHidden(View v) { if (Silent) throw new Exception("no answer"); return Hidden; } }
"""


def main():
    print("A hidden room is not tagged (row 5b-2579)")
    bodies = []
    for folder, _, _, left in CARDS:
        raw = REGION.read(os.path.join(BASE, "brain", "fragments", folder, "impl", "any", "fragment.cs"))
        code = re.sub(r"//[^\n]*", "", raw)
        asked = ASKS.search(code)
        check(asked is not None, "%s asks the view whether the room is hidden in it" % folder)
        if asked is None:
            continue
        begins = [m.start() for m in re.finditer(CARDS[len(bodies)][1] if len(bodies) < 2 else "$", code)]
        makes = [m.start() for m in re.finditer(r"\bNewRoomTag\(", code)]
        check(bool(begins) and begins[0] < asked.start() and any(at > asked.end() for at in makes),
              "%s: among what is asked of a room, before its tag is made" % folder)
        bodies.append((folder, "{ var notShown = new List<int>(); var said = new List<string>(); int spatialHidden = 0, notHere = 0, "
                       "tagged = 0; var r = 0; Action<int, string> because = (id, why) => said.Add(id + why);\n"
                       "foreach (var element in rooms) {\n" + asked.group(0) + "\ntagged++; }\n"
                       'Console.WriteLine("RUN|' + folder + '|" + tagged + "|" + ' + left + "); }"))
    if bodies:
        out, why = REGION.run(
            "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nvar view = new View();\n"
            "var ruleCategory = new[] { new Category() };\n"
            "var rooms = new[] { new Element { Id = 1 }, new Element { Id = 2, Hidden = true }, new Element { Id = 3, Silent = true } };\n"
            + "\n".join(body for _, body in bodies) + "\n" + STAND)
        if out is None:
            print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
            return 3
        got = dict(line.split("|", 2)[1:] for line in out if line.startswith("RUN|"))
        if len(got) != len(bodies):
            print("\n".join(out[-25:]))
        wanted = {"tag-elements-in-view": "2|2|1",
                  "tag-views-by-rules": "2|2Rooms: hidden in the view - its tag would not be drawn there|1"}
        for folder, _ in bodies:
            check(got.get(folder) == wanted[folder],
                  "%s: the hidden one is left out, named and counted; the other two are tagged - %r"
                  % (folder, got.get(folder)))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
