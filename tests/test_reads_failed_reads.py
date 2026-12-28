#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A tool that finds, filters, counts or checks never gives a failed read as
"none", "0" or "all fine". Held in the C# and the cards of eighteen of them,
read as text.

    python tests/test_reads_failed_reads.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES rows 5b-2342 (issue #2122) and 5b-2341 (issue #2121), with
issues #2176 and #2194. An element Revit would not answer about was left out,
or counted as clear, or put on the wrong side of a filter, and the reply read
like a whole answer. A full circle, which has no middle to ask for, stopped
several tools altogether.

Its sister is tests/test_reports_failed_reads.py, for the REPORT cards.

Nothing here runs Revit; whether the sentences read right on a model is each
card's proof, owed. What this holds is each rule the change makes, so that
undoing one reads FAIL. Every card below failed on the code before the change
(run against main a99a6a31b, 2026-12-26).

WHAT IT DOES NOT HOLD
---------------------
That Revit ever refuses one of these reads. A refusal cannot be arranged here,
or easily in Revit; the code is held to say so when one comes.
"""

import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

passes = [0]
failures = []


def check(ok, what):
    if ok:
        passes[0] += 1
        print("  PASS  " + what)
    else:
        failures.append(what)
        print("  FAIL  " + what)


def text_of(slug, *parts):
    path = os.path.join(ROOT, "brain", "fragments", slug, *parts)
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def code_of(slug):
    """The C# with its comment lines gone and every run of blanks one space, so
    a rule is found in what runs and never in a sentence about it."""
    lines = [line for line in text_of(slug, "impl", "any", "fragment.cs").splitlines()
             if not line.strip().startswith("//")]
    return re.sub(r"\s+", " ", " ".join(lines))


def outputs(slug):
    """{output name: its lines} under the card's `provides:`."""
    card = text_of(slug, "fragment.yaml").replace("\r\n", "\n")
    block = re.split(r"(?m)^  provides:\n", card, maxsplit=1)[1]
    block = re.split(r"(?m)^(?=[a-z#])", block, maxsplit=1)[0]
    found = {}
    for part in re.split(r"(?m)^    - name: ", block)[1:]:
        name, _, rest = part.partition("\n")
        found[name.strip()] = rest
    return found


def at_least(slug, version):
    now = int(re.search(r"(?m)^version: (\d+)", text_of(slug, "fragment.yaml")).group(1))
    check(now >= version, "%s: its version was raised with its C# (%d or later)" % (slug, version))


def accounts_for(slug, *names):
    declared = outputs(slug)
    for name in names:
        check("role: accounting" in declared.get(name, ""),
              "%s: `%s` is declared, as evidence and not a finding" % (slug, name))


def circle_by_its_centre(slug, code):
    check(".IsBound" in code and re.search(r"\(\(Arc\)[\w.]+\)\.Center", code) is not None
          and re.search(r"\(\(Ellipse\)[\w.]+\)\.Center", code) is not None,
          "%s: a full circle or ellipse goes by its centre, and does not stop the tool" % slug)


def links_say_so(slug, code):
    check("catch (Exception) { linksRefused++; continue; }" in code
          and "catch (Exception) { nestedNotRead++; }" in code
          and "NONE read - host only" in code,
          "%s: a link that would not open is said, not counted as one that is not loaded" % slug)


def order_by_position():
    slug = "order-elements-by-position"
    code = code_of(slug)
    at_least(slug, 2)
    circle_by_its_centre(slug, code)
    check("Math.Abs(value - startsAt) >= band" in code
          and not re.search(r"Math\.(Round|Floor)\([^)]*/ ?band", code),
          "%s: a row starts at an element, not at a line fixed in the model" % slug)


def perimeter():
    slug = "measure-perimeter"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "notRead")
    check("if (refused) { notRead.Add(element.Id);" in code and "NOT READ - Revit would not give" in code,
          "%s: a shape not read is named, apart from one with no outline" % slug)


def wall_joins():
    slug = "report-wall-join-type"
    code = code_of(slug)
    at_least(slug, 2)
    check("toldBy.TryGetValue(key, out teller) && teller != wall.Id" in code
          and 'told.Add(key + "/" + end)' in code,
          "%s: two walls that meet at both ends are two corners" % slug)


def views_showing():
    slug = "find-views-showing-element"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "viewsNotRead")
    check("viewsNotRead.Add(view.Id);" in code and "that is not \\\"shown nowhere\\\"" in code,
          "%s: a view not read is said, and 'nowhere' is not claimed over it" % slug)
    check("nowhere.Clear();" in code and "IsViewValidForElementIteration(doc, view.Id)) continue;" in code,
          "%s: 'nowhere' is empty after a view not read, and a schedule is not one of those" % slug)


def by_workset():
    slug = "select-by-workset"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "notRead")
    check("notRead.Add(element.Id);" in code and "would NOT say which workset" in code,
          "%s: an element that would not say its workset is named" % slug)


def library_families():
    slug = "find-library-families"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "foldersNotOpened")
    check("catch (Exception) { foldersNotOpened.Add(current); continue; }" in code,
          "%s: a folder that would not open is said" % slug)
    check("if (!lookedIn.Add(" in code, "%s: and one folder is looked in once" % slug)
    check("File.GetAttributes(root)" in code and "else foldersNotOpened.Add(root);" in code,
          "%s: a folder Windows denies is not 'No folder at'" % slug)


def ceiling_grid():
    slug = "read-ceiling-grid"
    code = code_of(slug)
    at_least(slug, 2)
    check("findings" in outputs(slug) and "if (ceiling == null) { findings.Add(" in code
          and "That does not mean it has no grid" in code,
          "%s: says why no grid was read, and does not stop on no ceiling" % slug)


def model_warnings():
    slug = "read-model-warnings"
    code = code_of(slug)
    at_least(slug, 3)
    declared = outputs(slug).get("warningLines", "")
    check("role: result" in declared and "IList<string>" in declared
          and "linesOf[text].Add(" in code,
          "%s: each warning comes with its own elements and their ids" % slug)
    check("Take(WarningsListed - warningLines.Count)" in code and "matched - warningLines.Count" in code
          and "text.Substring(0, TextPerWarning)" in code,
          "%s: the lines are kept short, and what is cut is counted" % slug)


def duplicates():
    slug = "find-duplicate-elements"
    code = code_of(slug)
    at_least(slug, 2)
    circle_by_its_centre(slug, code)
    check("GetEndPoint(0) + curve.GetEndPoint(1)" not in code and "curve.Evaluate(0.5, true)" in code,
          "%s: the two halves of a ring do not share a middle" % slug)
    check("BuiltInParameter.ROOM_PHASE" in code and "area.AreaScheme.Id" in code,
          "%s: a room of another phase, or an area of another scheme, is another thing" % slug)
    check('words.Add("text|" + note.Text)' in code
          and "if (element is IndependentTag || element is SpatialElementTag) throw" in code,
          "%s: notes are told apart by what they say, and tags are not compared" % slug)
    check("nested.SuperComponent" in code and "element.GroupId" in code and "element.AssemblyInstanceId" in code
          and "member.StackedWallOwnerId" in code and "PART OF a family, group, assembly" in code,
          "%s: a part of a family, group, assembly or stacked wall is named, never handed on" % slug)
    check("ElementClassFilter(typeof(Sketch))" in code and "wall.FindInserts(true, false, true, true)" in code
          and "grid.GetPanelIds()" in code and "WALL_TOP_IS_ATTACHED" in code,
          "%s: a wall's profile, inserts, curtain grid and attachment tell it from another" % slug)
    check("HostObjectUtils.GetSideFaces(wall, side)" in code and "WALL_KEY_REF_PARAM" in code,
          "%s: two leaves drawn on one line are told apart by where they stand" % slug)
    check("KEPT id {3}; extra id {4}" in code and "LOOK AT THESE EXTRAS FIRST" in code
          and "OrderBy(e => number(e.Id))" in code and "each.IsConnected" in code
          and "GetDependentElements(null)" in code,
          "%s: it says which one is kept, and shouts for an extra with something to lose" % slug)
    check("may still be a copy - look at it" in code,
          "%s: a turned or mirrored one is said to be worth a look" % slug)
    check("if (!(toleranceMm <= MostMm)) throw" in code and "const double MostMm = 500.0;" in code,
          "%s: a tolerance too wide for one place is refused" % slug)
    for book in ("health-audit-cleanup", "ifc-export-readiness"):
        with open(os.path.join(ROOT, "brain", "skills", book + ".yaml"), encoding="utf-8") as handle:
            words = " ".join(handle.read().split())
        check("`notCompared`" in words and "ARE ALL IT COMPARES" not in words
              and "reads no phase or design option" not in words,
              "%s: names what the duplicate check did not compare" % book)


def comparing():
    slug = "compare-elements"
    code = code_of(slug)
    at_least(slug, 4)
    check("ONLY THE FIRST {0} of {1} elements were compared" in code,
          "%s: the elements past the eighth are named" % slug)
    check("catch { return Unread; }" in code and "row[i] == Unread" in code,
          "%s: two failed reads are not identical" % slug)
    check("TYPE PARAMETERS WERE NOT COMPARED" in code and "GetTypeId()); } catch { }" not in code,
          "%s: a type Revit will not give is said, not compared as one without values" % slug)


def in_region():
    slug = "select-in-region"
    code = code_of(slug)
    at_least(slug, 3)
    links_say_so(slug, code)
    for where, solid in (("this model", "WherePasses(reaching(low, high)) .WherePasses(new ElementIntersectsSolidFilter(box))"),
                         ("a link", "WherePasses(reaching(lowIn, highIn)) .WherePasses(new ElementIntersectsSolidFilter(")):
        check(solid in code, "%s: in %s, only what is nearby has its solid opened" % (slug, where))


def in_room():
    slug = "filter-elements-in-room"
    code = code_of(slug)
    at_least(slug, 4)
    circle_by_its_centre(slug, code)
    check("catch (Exception) { noPoint.Add(element.Id); continue; }" in code
          and "catch (Exception) { inPlan = false; }" not in code,
          "%s: an element that could not be tested is not 'outside'" % slug)
    check("if (!within && voidNotRead.Count > 0) { noPoint.Add(element.Id);" in code
          and code.index("if (!within && voidNotRead.Count > 0)") < code.index("if (!within && floorKnown)")
          and "catch (Exception) { storeyTop = -1.0; }" not in code and "would NOT give this room's" in code,
          "%s: a storey whose height is not known takes in nothing above the room" % slug)
    check("This room or space is NOT PLACED" in code and "why everything handed in is outside" not in code
          and "one with no point is in `noPoint`" in code,
          "%s: an unplaced room says why everything with a point is outside" % slug)


def grids():
    slug = "list-grids"
    code = code_of(slug)
    at_least(slug, 5)
    accounts_for(slug, "crossingsNotRead")
    links_say_so(slug, code)
    check('crossingsNotRead.Add(grids[i].Name + "/" + grids[j].Name)' in code,
          "%s: a crossing not read is named" % slug)
    check("its grids were NOT ALL READ" in code,
          "%s: a link whose grids would not read is not '0 grids'" % slug)


def linked_models():
    slug = "list-linked-models"
    code = code_of(slug)
    at_least(slug, 4)
    accounts_for(slug, "coordinationModels")
    check("if (allOfThem == null) { coordinationModels = \"NOT READ - this Revit gives no way" in code,
          "%s: a Revit that cannot list Navisworks models says NOT READ" % slug)
    check('coordinationModels = "NOT READ - Revit refused: "' in code
          and code.count('"none"') == 1 and 'found.Count == 0 ? "none"' in code,
          "%s: and 'none' is said only after a list was read" % slug)
    check("catch (Exception) { refusedToSay.Add(typeId); }" in code,
          "%s: a link that refuses its document does not stop the list" % slug)
    check('else if (coordinationModels.StartsWith("NOT READ"' in code,
          "%s: with no Revit link too, it says it cannot be asked for Navisworks files" % slug)


def ceiling_height():
    slug = "measure-ceiling-height"
    code = code_of(slug)
    at_least(slug, 4)
    accounts_for(slug, "ceilingsNotRead", "roomsWithoutExtent")
    links_say_so(slug, code)
    check("roomsUnder.Where(pair => pair.Value.Count > 1)" in code and "room by room: {2}" in code,
          "%s: a ceiling over several rooms gives each room's own height" % slug)
    check(re.search(r"if \(!readable\) \{ ceilingsNotRead\.Add\(ceiling\.Id\);[^}]*continue; \}", code) is not None
          and "if (!readable) { notReadHere++; continue; }" in code,
          "%s: a ceiling with no height is not measured at its level, here or in a link" % slug)
    check("normal for an in-place ceiling" in code,
          "%s: and that is said as a normal thing, apart from one Revit refused" % slug)
    # Version 5 (row 5b-2361) moved this from the figures to the ceiling itself.
    # The rule is run, not read, in test_reports_say_what_is_so.py.
    check("if (onlyTouches(covered, overlap, areaOf(box.Min, box.Max)))" in code
          and "mainHeight[element.Id] = undersideOf[best] - roomFloor;" in code,
          "%s: a room the ceiling only touches is not given it" % slug)


def location_data():
    slug = "assign-location-data"
    code = code_of(slug)
    at_least(slug, 5)
    accounts_for(slug, "noPosition")
    links_say_so(slug, code)
    check("if (point == null) { noPosition.Add(element.Id); continue; }" in code,
          "%s: an element with no position is named" % slug)
    check("Revit STOPPED giving them" in code and "containersNotRead++" in code,
          "%s: rooms that were not asked are said" % slug)
    check("levelsNotRead.Add(inDoc.Title); return new List<Level>();" in code
          and "catch (Exception) { flag = null; }" not in code and "would NOT give every level of" in code,
          "%s: with a level missing no storey top is guessed, so no other storey's room is written" % slug)


def clashes():
    slug = "find-clashes"
    code = code_of(slug)
    at_least(slug, 5)
    accounts_for(slug, "searchRefused", "hostSearchRefused")
    links_say_so(slug, code)
    check("if (refusedIn.Count > 0) tested = false;" in code
          and "searchRefused.Add(element.Id);" in code,
          "%s: a refused search is NOT tested, never 'through nothing'" % slug)
    check(re.search(r"linkBlocked\.Length == 0 && hostSearchRefused\.Count == 0\)", code) is not None,
          "%s: 'nothing in this model overlaps' is not said after a refusal" % slug)
    check("else if (!tested) comparedInPart.Add(element.Id); else agree++;" in code
          and "searched ONLY IN PART" in code,
          "%s: an element searched in part is never counted as agreeing" % slug)


def by_category():
    slug = "filter-elements-by-category"
    code = code_of(slug)
    at_least(slug, 8)
    links_say_so(slug, code)
    check("catch (Exception) { linkStopped = true; }" in code
          and "Revit STOPPED giving its elements" in code and "of them NOT read in full" in code,
          "%s: a link whose elements stopped is not a count of 0" % slug)
    check("if (linkLacksName && linkNamesNotRead)" in code and "whether it holds '" in code,
          "%s: a category list not read is not 'no category of that name in this link'" % slug)
    check('+ "\\" is NOT KNOWN, and nothing was read"' in code,
          "%s: nor in this model" % slug)
    check("catch (Exception) { levelsRefused++; return null; }" in code
          and "if (at == null || at != ElementId.InvalidElementId) continue; unresolvedLevel++;" in code,
          "%s: an element that would not say its level is not one with none" % slug)


def main():
    for part in (order_by_position, perimeter, wall_joins, views_showing, by_workset,
                 library_families, ceiling_grid, model_warnings, duplicates, comparing, in_region,
                 in_room, grids, linked_models, ceiling_height, location_data, clashes,
                 by_category):
        try:
            part()
        except (KeyError, IndexError, AttributeError) as why:
            check(False, "%s could not be asked: %r" % (part.__name__, why))
    print("\n%d passed, %d failed" % (passes[0], len(failures)))
    for failure in failures:
        print("  FAIL  " + failure)
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
