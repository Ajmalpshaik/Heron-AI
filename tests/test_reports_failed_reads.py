#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A report never gives a failed read, or a figure with no unit, as if it were an
answer. Held in the C# and the cards of the reports below, read as text.

    python tests/test_reports_failed_reads.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2340 (issue #2122), with issues #2150 and #2183. When
Revit would not answer, a report said "none", "0" or "unused" - and one of
them, the pipe schedules, then said the schedule "can be removed".

Nothing here runs Revit; whether the sentences read right on a model is each
card's proof, owed. What this holds is each rule the change makes, so that
undoing one reads FAIL. Every check marked with a card's name below failed on
the code before the change (run against main 67e891db9, 2026-12-26; the external
references against main 71d1ffeda, 2026-12-28).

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
sys.path.insert(0, os.path.join(ROOT, "brain"))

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


def version_of(slug):
    return int(re.search(r"(?m)^version: (\d+)", text_of(slug, "fragment.yaml")).group(1))


def at_least(slug, version):
    check(version_of(slug) >= version, "%s: its version was raised with its C# (%d or later)"
          % (slug, version))


def accounts_for(slug, *names):
    declared = outputs(slug)
    for name in names:
        check("role: accounting" in declared.get(name, ""),
              "%s: `%s` is declared, as evidence and not a finding" % (slug, name))


def silent(slug):
    """How many of its catches do nothing at all."""
    return len(re.findall(r"catch\s*(?:\([^)]*\)\s*)?\{\s*\}", code_of(slug)))


def pipe_schedules():
    slug = "report-pipe-schedules"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "notRead")
    check(silent(slug) == 0, "%s: no failed read is passed over in silence" % slug)
    check("if (users.Count == 0 && useFailed) { useNotRead++;" in code
          and "else if (users.Count == 0) { unused.Add(name);" in code,
          "%s: a schedule is unused only when every segment was read" % slug)
    kept = code.split("if (users.Count == 0 && useFailed)")[-1].split("else if")[0]
    check("[USE NOT READ]" in kept and "Do not remove it" in kept and "can be removed" not in kept,
          "%s: one whose use is not known is never said to be removable" % slug)


def room_limits():
    slug = "report-room-limits"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "topNotRead", "slabNotRead")
    check(silent(slug) <= 1, "%s: only the level's own catch is empty, and the next line asks for it"
          % slug)
    check('if (baseLevel == null) unread.Add("level");' in code
          and 'unread.Add("Upper Limit")' in code and 'unread.Add("Base Offset")' in code
          and 'unread.Add("Limit Offset")' in code,
          "%s: a limit or an offset not read is named, never taken as 0" % slug)
    first = code.find("if (slab == null && slabsFailed > 0)")
    check(0 <= first < code.find("noSlabAbove.Add("),
          "%s: a slab that would not be read is asked about before 'no slab above'" % slug)
    check("BuiltInParameter.ROOM_NAME" in code,
          "%s: the room's name is read without its number" % slug)


def view_template_control():
    slug = "report-view-template-control"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "templatesNotRead")
    check("notIncluded = new List<ElementId>(); }" not in code
          and "COULD NOT BE READ" in code,
          "%s: a failed read of what is left free is not 'everything is held'" % slug)
    check("locked.Count, locked.Count == 0 ?" in code and "no name for" in code,
          "%s: a setting with no name is still in the number" % slug)


def view_references():
    slug = "report-view-references"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "notRead")
    check(silent(slug) == 0, "%s: no failed read is passed over in silence" % slug)
    check('ex.GetType().Name != "ArgumentException"' in code,
          "%s: only Revit's own 'not a reference' is a reference to nothing" % slug)
    check(code.count("referencesNothing.Add(") == 1,
          "%s: a mark whose view will not come back is not one that references nothing" % slug)


def mep_pressure_drop():
    slug = "report-mep-pressure-drop"
    code = code_of(slug)
    at_least(slug, 4)
    accounts_for(slug, "systemsNotRead")
    check("friction = section.Friction; } catch (Exception) { unreadHere++; continue; }" in code,
          "%s: a section with no figures is counted, not a row of zeros" % slug)
    check("catch (Exception) { sectionCount = 0; }" not in code,
          "%s: a system whose sections will not be counted is not UNCALCULATED" % slug)
    check('string.Format("{0} = NOT READ ({1})", name, criticalWhy)' in code,
          "%s: a critical path not read is not a loss of 0" % slug)
    check("linkUnread++" in code and "linkNotRead++" in code,
          "%s: and the same in a link" % slug)


def energy_settings():
    slug = "report-energy-settings"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "notRead")
    check("spaces = 0, surfaces = 0, openings = 0" not in code and 'what + " NOT READ"' in code,
          "%s: a count that failed says NOT READ, never 0" % slug)
    check('else if (!mainFailed) findings.Add("This model holds no energy' in code,
          "%s: a failed look for the model is not 'holds none'" % slug)


def filterable_parameters():
    slug = "report-filterable-parameters"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "notRead")
    check("catch { perCategory[categoryId] = 0; }" not in code,
          "%s: a count that failed is left out, never 0" % slug)
    check(code.count("notRead.Add(") == 4,
          "%s: each of the four questions says when Revit would not answer" % slug)


def connector_loads():
    slug = "report-connector-loads"
    code = code_of(slug)
    at_least(slug, 2)
    declared = outputs(slug)
    check("role: result" in declared.get("figures", "")
          and "IDictionary<ElementId, string>" in declared.get("figures", ""),
          "%s: `figures` gives every value in words" % slug)
    check("UnitFormatUtils.Format" in code and "(no unit)" in code
          and "Revit's internal unit, not converted" in code,
          "%s: a figure has its unit, or says it has none" % slug)
    named = re.search(r'foreach \(var figure in new\[\] \{(.*?)\}\)', code)
    check(named is not None and set(re.findall(r'"(\w+)\|', named.group(1)))
          == set(re.findall(r'readings\[prefix \+ "(\w+)"\]', code)),
          "%s: every value `loads` holds is in `figures` too" % slug)
    check("INTERNAL units" in declared["loads"] and "IDictionary<string, double>" in declared["loads"],
          "%s: `loads` is what it was, and says its units" % slug)


def duct_weight():
    slug = "report-duct-weight"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "flexDuct")
    flex = code.find("if (element is FlexDuct) { flexDuct.Add(element.Id); continue; }")
    check(0 <= flex < code.find("weights[element.Id] ="),
          "%s: flex duct is set aside before anything is weighed" % slug)


def constraints():
    slug = "report-constraints"
    code = code_of(slug)
    at_least(slug, 4)
    accounts_for(slug, "notADimension")
    check("if (dimension == null) { notADimension++; continue; }" in code,
          "%s: a constraint that is not a dimension is counted" % slug)
    check("if (oneFailed) unresolvedConstraints++;" in code,
          "%s: and so is one with a reference that would not read" % slug)


def material_takeoff():
    slug = "report-material-takeoff"
    code = code_of(slug)
    at_least(slug, 5)
    accounts_for(slug, "notRead")
    check('is not a way to group here, so material was used' in code
          and 'by.Length > 0 && by != "material"' in code,
          "%s: an unknown word to group by is said, and still grouped by material" % slug)
    check(silent(slug) == 0 and "names.Count == 0 && failed.Length == 0) noMaterial" in code,
          "%s: a material not read is not 'no material'" % slug)


def family_tables():
    slug = "report-family-tables-in-project"
    code = code_of(slug)
    at_least(slug, 3)
    accounts_for(slug, "tablesNotRead", "notClosed")
    check('tableRows < 0 ? string.Format("{0}(rows not read)", oneTable)' in code,
          "%s: a table that would not open never reads '(-1 rows)'" % slug)
    check(code.count("names.Count == 0 && tablesWhy.Length > 0") == 2,
          "%s: tables not read are not NO TABLE, in a family or a project" % slug)
    check("familyDocument.Close(false); } catch (Exception ex) { notClosed.Add(" in code
          and code.count("leftOpen.Add(") == 1,
          "%s: a failed close is not 'already open'" % slug)
    check("else if (openNotRead || title.Length == 0)" in code,
          "%s: a window not known to be this one's is never closed" % slug)


def family_type_catalog():
    slug = "report-family-type-catalog"
    code = code_of(slug)
    at_least(slug, 3)
    check("NEEDS-CHECKING" not in code and not re.search(r"\bBV\d+\b", code),
          "%s: no check id of Heron's own is shown to a modeller" % slug)


def global_parameters():
    slug = "report-global-parameters"
    code = code_of(slug)
    at_least(slug, 3)
    accounts_for(slug, "notRead")
    check('if (isYesNo) value = asInt.Value != 0 ? "Yes" : "No";' in code
          and "ParameterType.YesNo" in code and "SpecTypeId.Boolean.YesNo" in code,
          "%s: a Yes/No says Yes or No on every release" % slug)
    unread = code.find("if (drivesWhy.Length > 0)")
    check(0 <= unread < code.find("Attached to no dimension"),
          "%s: what it drives, not read, is not 'editing it moves nothing'" % slug)


def room_number_once():
    print("the room number, once")
    for slug, version in (("report-sprinkler-network", 4), ("report-sprinkler-layout-spaces", 2),
                          ("report-space-envelope", 3)):
        code = code_of(slug)
        at_least(slug, version)
        check("BuiltInParameter.ROOM_NAME" in code and "labelOf(" in code,
              "%s: the name is read without its number" % slug)
        check('s.Number + " " + s.Name' not in code
              and '(s.Number ?? "") + " " + (s.Name ?? "")' not in code
              and 'space.Number ?? "", space.Name ?? ""' not in code,
              "%s: the number is not put before a name that already holds it" % slug)
    # WHY ONE OF THE THREE KEEPS REVIT'S OWN NAME IN ITS JSON. The loads take the
    # number off its end to find a Space's profile; a name without one loses a
    # number that is its own. When heron_building_loads no longer does, this
    # reads FAIL, and the JSON can give the name alone.
    import heron_building_loads as loads
    check(loads.profile_key({"name": "Plant Room 2 101"}) == "Plant Room 2"
          and loads.profile_key({"name": "Plant Room 2"}) == "Plant Room"
          and 'esc("name") + ":" + esc(space.Name)' in code_of("report-space-envelope"),
          "report-space-envelope: the JSON's name stays as the loads read it")


def model_dashboard():
    slug = "report-model-dashboard"
    code = code_of(slug)
    at_least(slug, 6)
    check("if (element.get_BoundingBox(null) == null) continue;" not in code
          and "noExtentCount[category.Id] =" in code,
          "%s: an element with no extent is counted where it is left out" % slug)
    check('esc("noExtent") + ":" + noExtentJson' in code and "Not in those numbers: " in code,
          "%s: and the JSON and the findings both say how many" % slug)
    check("noExtentCount.Keys.Where(id => categoryCount.ContainsKey(id))" in code,
          "%s: only of a category it counts - a material has no extent by nature" % slug)


def bounding_box():
    import heron_fragment as FRAGMENT
    slug = "report-bounding-box"
    frag = FRAGMENT.load(os.path.join(ROOT, "brain", "fragments", slug))
    need = [n for n in frag.needs() if n.get("name") == "maxRows"][0]
    check(FRAGMENT.need_may_be_absent(need) and FRAGMENT.need_absent_text(need) == "50",
          "%s: maxRows may be left out, and is then read as 50" % slug)
    check("var cap = maxRows > 0 ? maxRows : 50;" in code_of(slug),
          "%s: and 0 still lists 50" % slug)


def external_references():
    slug = "report-external-references"
    code = code_of(slug)
    at_least(slug, 2)
    accounts_for(slug, "notRead", "stateNotRead")
    check(re.search(r"GetAllExternalFileReferences\(doc\); \} catch \(Exception ex\) \{ stateNotRead\+\+; notRead\.Add\(",
                    code) is not None,
          "%s: a list that failed whole is never a model with no files" % slug)
    check(not re.search(r"if \((?:element|reference) == null\) continue;", code)
          and "if (!statusKnown) continue;" not in code,
          "%s: a file it could not ask about is named, not passed over" % slug)
    state = code.split("reference.GetLinkedFileStatus();")[-1].split("continue; }")[0]
    check("stateNotRead++;" in state and "notRead.Add(" in state,
          "%s: one whose state is not known is counted, and in neither list" % slug)


def main():
    skipped = False
    for part in (pipe_schedules, room_limits, view_template_control, view_references,
                 mep_pressure_drop, energy_settings, filterable_parameters, connector_loads,
                 duct_weight, constraints, material_takeoff, family_tables, family_type_catalog,
                 global_parameters, room_number_once, model_dashboard, external_references, bounding_box):
        if part is bounding_box:
            try:
                import yaml  # noqa: F401
            except ImportError:
                print("  NOT RUN - bounding_box: PyYAML is not installed")
                skipped = True
                continue
        try:
            part()
        except (KeyError, IndexError, AttributeError) as why:
            check(False, "%s could not be asked: %r" % (part.__name__, why))
    print("\n%d passed, %d failed" % (passes[0], len(failures)))
    for failure in failures:
        print("  FAIL  " + failure)
    if failures:
        return 1
    # 3 is "could not run", never a pass (tests/README.md).
    return 3 if skipped else 0


if __name__ == "__main__":
    sys.exit(main())
