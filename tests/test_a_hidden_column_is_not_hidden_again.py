#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
REMOVE_SCHEDULE_FIELDS version 4 names a column that was hidden before the call and
does not count it. The whole card is run, on a make-believe schedule.

    python tests/test_a_hidden_column_is_not_hidden_again.py [folder]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md). A second folder of the same shape may be
named, to see it fail on older code.

WHY IT EXISTS - row 5b-2577. Revit 2024: hiding one column twice was KEPT the
second time too, with Revit counting no change.

HOW IT RUNS WITHOUT REVIT. The make-believe schedule has columns with a name, a
heading and a hidden mark, and nothing else. Group UU runs the real one.
"""

import importlib.util
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "region_small_arcs", os.path.join(HERE, "test_region_small_arcs.py"))
REGION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REGION)
check = REGION.check

BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else REGION.ROOT
CS = os.path.join(BASE, "brain", "fragments", "remove-schedule-fields", "impl", "any", "fragment.cs")

SCHEDULE = r"""
class ElementId { }
class Element { public ElementId Id = new ElementId(); }
class ViewSchedule : Element { public string Name; public ScheduleDefinition Definition = new ScheduleDefinition(); }
class ScheduleSheetInstance : Element { public ElementId ScheduleId; }
class ScheduleFieldId { }
class ScheduleField { public ScheduleFieldId Id = new ScheduleFieldId(); public string Name; public string ColumnHeading;
    public bool IsHidden; public string GetName() { return Name; } }
class ScheduleFilter { public ScheduleFieldId FieldId; }
class ScheduleSortGroupField { public ScheduleFieldId FieldId; }
class ScheduleDefinition {
    public List<ScheduleField> Fields = new List<ScheduleField>();
    public List<ScheduleFieldId> GetFieldOrder() { return Fields.Select(f => f.Id).ToList(); }
    public ScheduleField GetField(ScheduleFieldId id) { return Fields.FirstOrDefault(f => f.Id == id); }
    public List<ScheduleFilter> GetFilters() { return new List<ScheduleFilter>(); }
    public List<ScheduleSortGroupField> GetSortGroupFields() { return new List<ScheduleSortGroupField>(); }
    public void RemoveFilter(int i) { } public void RemoveSortGroupField(int i) { }
    public void RemoveField(ScheduleFieldId id) { Fields.RemoveAll(f => f.Id == id); } }
class Document { public Element GetElement(ElementId id) { return null; } }
class SubTransaction : IDisposable { public SubTransaction(Document d) { }
    public void Start() { } public void Commit() { } public void RollBack() { } public void Dispose() { } }
"""

# "Mark" is hidden from the start and "Level" is shown. The answer is what the card
# counts, what it says of the hidden ones where it can, and its refusal.
HELPERS = r"""
Func<bool, string, string> ask = (hide, names) =>
{
    var schedule = new ViewSchedule { Name = "Doors" };
    schedule.Definition.Fields.Add(new ScheduleField { Name = "Mark", ColumnHeading = "No.", IsHidden = true });
    schedule.Definition.Fields.Add(new ScheduleField { Name = "Level", ColumnHeading = "Floor" });
    return Run(new Document(), new List<Element> { schedule }, names.Split(',').ToList(), hide, false);
};
"""

# (what it holds, hide, the columns, the answer's start, words in it, words not in it)
RUNS = [
    ("a column hidden already is not counted, and nothing is refused", True, "Mark", "removed 0 hidden 0 refused []", "", ""),
    ("and it is named", True, "Mark", "", "already ['Mark' on 'Doors']", ""),
    ("found by its heading too", True, "No.", "removed 0 hidden 0 refused []", "already ['No.' on 'Doors']", ""),
    ("a shown one beside it is hidden and counted alone", True, "Mark,Level", "removed 0 hidden 1 refused []", "Doors: Level [hidden]", ""),
    ("one this call hid is not told as hidden already", True, "Level,Floor", "removed 0 hidden 1 refused []", "", "'Floor'"),
    ("one that is not there beside it is refused, and the hidden one is said", True, "Mark,Widht", "removed 0 hidden 0 refused [NOTHING",
     "Hidden already: 'Mark' on 'Doors'", ""),
    ("a shown column is hidden as before", True, "Level", "removed 0 hidden 1 refused []", "", "'Level'"),
    ("a hidden column is still taken out when asked", False, "Mark", "removed 1 hidden 0 refused []", "", "Doors: Mark"),
]


def main():
    print("A column that is hidden already (row 5b-2577)")
    body = REGION.read(CS)
    named = 'string.Join("; ", alreadyHidden)' if "var alreadyHidden" in body else '""'
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;",
             "string Run(Document doc, List<Element> elements, List<string> fieldNames, bool hideOnly, bool removeDependentRules) {",
             body, 'return "removed " + removed + " hidden " + hidden + " refused [" + refused + "] already [" + ' + named
             + ' + "] " + string.Join("; ", presentFields); }', HELPERS]
    lines += ['Console.WriteLine("RUN|%d|" + ask(%s, "%s"));' % (i, "true" if row[1] else "false", row[2])
              for i, row in enumerate(RUNS)]
    out, why = REGION.run("\n".join(lines) + "\n" + SCHEDULE)
    if out is None:
        print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
        return 3
    answers = dict(line.split("|", 2)[1:] for line in out if line.startswith("RUN|"))
    check(len(answers) == len(RUNS), "the card runs on the make-believe schedule")
    if len(answers) != len(RUNS):
        print("\n".join(out))
    for index, (name, _, _, start, words, never) in enumerate(RUNS):
        got = answers.get(str(index), "")
        right = bool(got) and got.startswith(start) and words in got and not (never and never in got)
        check(right, name + ("" if right else " - got %r" % got))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
