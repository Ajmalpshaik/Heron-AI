#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The cards that write parameters, schedules, saved sets, worksets and
transferred standards say exactly what was written, and leave no half change -
held in their C#, read as text.

    python tests/test_data_cards_say_what_was_written.py

WHY THIS EXISTS
---------------
Issues #2161, #2185 and #2192, and the slips of issue #2121 that belong to
these cards. A keyed run printed `applied false` beside its own count of rows
written; one new type name was refused for two different families; two refusals
named no next step; a room was left on a new level with its old offset under
"refused"; a schedule lost its filter with its column still there; one schedule
placed on two sheets was counted, and filtered, twice.

Nothing here runs Revit, so nothing here says a card WORKS: each card is DRAFT
until it is run. What this holds is the shape of each fix, so undoing any one
reads FAIL - and every numbered check FAILS on the code before it.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

failures = []
passes = [0]


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if ok:
        passes[0] += 1
    else:
        failures.append(what)


def read(*parts):
    with open(os.path.join(FRAGMENTS, *parts), encoding="utf-8") as handle:
        return handle.read()


def code(name):
    """The card's C# with every // comment out, so a rule written in a comment
    cannot stand in for the code that keeps it."""
    text = read(name, "impl", "any", "fragment.cs")
    return "\n".join(line.split("//", 1)[0] for line in text.splitlines())


def in_order(text, *parts):
    """Every part is there, each after the one before it."""
    at = 0
    for part in parts:
        found = text.find(part, at)
        if found < 0:
            return False
        at = found + len(part)
    return True


def between(text, start, end):
    first = text.find(start)
    if first < 0:
        return ""
    last = text.find(end, first + len(start))
    return text[first:last if last >= 0 else len(text)]


print("SET_ROOM_LIMITS - the level and the offset, both or neither (#2121)")
cs = code("set-room-limits")
check(in_order(cs, "new SubTransaction(doc)", ".Start()", "if (!levelParameter.Set(upperLevel.Id))",
               "else if (!offsetParameter.Set(limitOffset))", ".Commit()", ".RollBack()"),
      "1. the pair is one sub-transaction, each Set's answer is read, and a refusal is rolled back")
check(in_order(cs, "doc.Regenerate()", "ROOM_UPPER_LEVEL).Set(before[element.Id].Item1)",
               "ROOM_UPPER_OFFSET).Set(before[element.Id].Item2)", "doc.Regenerate()",
               "holds(element, old.Item1, old.Item2)", "COULD NOT BE PUT BACK"),
      "2. a room that does not stick is given its old pair, read again, and a failure to is said")
check(in_order(cs, "if (!seen.Add(element.Id)) continue;", "alreadyRight.Add"),
      "3. a room handed in twice counts once")
adds = [m.start() for m in re.finditer(r"refused\.Add\(", cs)]
check(bool(adds) and "findings.AddRange(reasons)" in cs and cs.count("reasons.Add(") >= len(adds),
      "4. every refused room has a reason in findings")

print("REMOVE_SCHEDULE_FIELDS - the rules and the column together (#2121)")
cs = code("remove-schedule-fields")
step = between(cs, "using (var step = new SubTransaction(doc))", "if (whyNot == null)\n        {")
check(in_order(step, ".Start()", "definition.RemoveFilter(i)", "definition.RemoveSortGroupField(i)",
               "definition.RemoveField(foundId)", "definition.GetFieldOrder()", "step.Commit()",
               "step.RollBack()")
      and cs.count("definition.RemoveFilter(") == 1 and cs.count("definition.RemoveSortGroupField(") == 1,
      "5. rules, column and read-back are one sub-transaction, rolled back when the column stays")
# `usedBy` holds a line for each KIND since version 5 (row 5b-2831), so the rules are
# counted off their own two lists. That the count is right is RUN in
# tests/test_a_hidden_column_is_not_hidden_again.py.
check("rulesRemoved++" not in cs and cs.count("rulesRemoved +=") == 1
      and re.search(r"removed\+\+;\s*rulesRemoved \+= filterRules\.Count \+ sortRules\.Count;", cs) is not None,
      "6. a rule is counted only once its column is gone")

print("One schedule, handed in twice, is worked through once (#2121)")
for number, name in ((7, "remove-schedule-fields"), (8, "set-schedule-sort-group"),
                     (9, "set-schedule-filters")):
    check(re.search(r"schedulesSeen\+\+;\s*if \(!done\.Add\(schedule\.Id\)\) continue;", code(name)) is not None,
          "%d. %s passes over a schedule it has done" % (number, name))

print("UPDATE_SAVED_SET - the count is what the set holds (#2121)")
cs = code("update-saved-set")
check("if (element != null && once.Add(element.Id)) wantedIds.Add(element.Id);" in cs,
      "10. an element handed in twice counts once")
write = between(cs, "set.SetElementIds(next)", "if (refused.Length > 0) findings")
check(in_order(write, "ex.Message", "changed = 0;", "try { setSize = set.GetElementIds().Count; }",
               'refused += string.Format(" - it still holds {0} element(s)", setSize)'),
      "11. a write Revit refuses changed nothing, gives Revit's words, and says what the set holds")
check(in_order(cs, "made.Start()", "SelectionFilterElement.Create(doc, wanted)", "set.SetElementIds(ids)",
               "made.Commit()", "made.RollBack()", "set = null;"),
      "12. a create whose contents are refused leaves no empty set, and names none")
making = between(cs, "made.Start()", "catch (Exception ex)")
check(bool(making) and "GetElementIds" not in making
      and in_order(cs, "finally { made.Dispose(); }", "if (refused.Length == 0)", "filterId = set.Id;",
                   "setSize = set.GetElementIds().Count;", "could not be read back"),
      "    and a read that fails after the set is made is not told as a refusal")

print("RENAME_WORKSET - the name is read back (#2121)")
cs = code("rename-workset")
after = cs[cs.find("WorksetTable.RenameWorkset("):]
check("renamed = true" not in cs and in_order(after, "new FilteredWorksetCollector(doc)",
                                              "nameNow = workset.Name", "renamed = nameNow != null"),
      "13. renamed is what the worksets read after the rename")
check("was KEPT, not taken back" in after,
      "    and a name that reads back wrong is said to be a rename that was kept")

print("The transfers - a refusal is not a name clash, and what is lost is said (#2121)")
for number, name in ((14, "materials"), (15, "line-styles"), (16, "view-filters")):
    cs = code("transfer-%s-between-documents" % name)
    check("clashed.Add(name);" not in cs
          and re.search(r"catch \(Exception ex\)\s*\{\s*clashed\.Add\(name \+ \" \(NOT a name clash"
                        r"[^;]*ex\.Message", cs) is not None,
          "%d. %s: a refusal says it is no clash, in Revit's words" % (number, name))
cs = code("transfer-line-styles-between-documents")
check(in_order(cs, "SetLineWeight(", "lost.Add(", "made.LineColor", "lost.Add(", "if (lost.Count > 0)",
               "weakened.Add(", "created.Add(name)"),
      "17. a line style without its weight or colour is weakened, not made")
cs = code("transfer-object-styles-between-documents")
apply_to = between(cs, "applyTo = (from, onto, label) =>", "return moved.Count == 0")
check(apply_to.count("catch (Exception ex) { notCarried(label, trying, ex); }") == 5
      and apply_to.count("trying = \"\"") == 5,
      "18. each of the five settings an object style carries says when Revit refused it")
check(re.search(r"if \(fromMaterial == null\)\s*\{\s*var kept = onto\.Material;\s*if \(kept != null\)\s*"
                r"skipped\.Add\(", apply_to) is not None,
      "19. no material in the source over one here is said, and the material kept")

print("EDIT_TEXT_VALUES - one new name for types of different families (#2185)")
cs = code("edit-text-values")
plan = between(cs, "var plannedName =", "foreach (var entry in kinds)")
check(in_order(plan, "kind = kindOf(element)", 'kind.StartsWith("family ", StringComparison.Ordinal) ? kind : ""',
               "plannedName.TryGetValue(among", "plannedName[among] = element.Id"),
      "20. a family's types are checked against that family's types only")
check("!planOnce.Add(element.Id)" in plan and "!editOnce.Add(element.Id)" in cs,
      "21. an element handed in twice is planned once and edited once")
check(in_order(cs, "!levelOnce.Add(level.Id)) continue;", "levelsAsked.Add("),
      "    and a level handed in twice is asked about once")

print("WRITE_ELEMENT_PARAMETERS - an element is counted once (#2121)")
cs = code("write-element-parameters")
check(in_order(cs, "if (!writeOnce.Add(element.Id)) continue;", "refused.Add(element.Id)", "pending.Add(element)"),
      "22. an element handed in twice is written once")

print("SET_PARAMETER_VALUES_BY_ID - the keyed way says what it did (#2161, #2192, #2121)")
cs = code("set-parameter-values-by-id")
keyed = cs[cs.find("var keyedReadBack ="):]
check(in_order(keyed, "applied = done.Count > 0;", "readBack.AddRange(keyedReadBack);", "resultJson ="),
      "23. applied and readBack are filled for keyed rows, before the answer is put together")
check(in_order(keyed, "differs = !idWanted.Equals", "else if (isYesNo(again))", "StorageType.String",
               "valuesRejected++", "if (rowDiffers) { storedOther.Add(", "continue; }", "written++;")
      and keyed.count("written++") == 1,
      "24. a keyed row is written only when every value on it reads back as asked")
check('findings.Insert(0, storedOther.Count + " written, but Revit stored something else: "' in keyed
      and 'esc("storedOther") + ": " + storedOther.Count' in keyed and '" as asked"' in keyed,
      "    and a row Revit stored differently is counted and named, not left out")
works = between(cs, "whatWorks = (element, name) =>", "\n};")
check("EDIT_TEXT_VALUES with field Name" in works and "ALL_MODEL_TYPE_NAME" in works
      and "ELEM_PARTITION_PARAM" in works and "SET_ELEMENT_WORKSET" in works,
      "25. a type's name and an element's workset each name the tool that takes them")
check(len(re.findall(r'is read-only" \+ whatWorks\(', cs)) == 2 and cs.count("+ whatWorks(") == 4
      and 'name + " is read-only";' not in cs,
      "26. both refusals say so by id and by key")
for tool in ("edit-text-values", "set-element-workset"):
    check(os.path.isfile(os.path.join(FRAGMENTS, tool, "fragment.yaml"))
          and re.search(r"^capability: %s$" % tool.replace("-", "_").upper(), read(tool, "fragment.yaml"), re.M)
          is not None, "    and %s is a card" % tool)

print("SET_PARAMETER_VALUES_BY_ID - an element id alone (row 5b-2247)")
parse = between(cs, "f.Length != 3", "plan.Add(Tuple.Create(element, name, want));")
check("element = idAlone.Find(id)" in parse and "new ElementId(" not in cs,
      "27. a row of three parts finds its element by the id as text, never by building one")
check(in_order(parse, "is given twice for it", "OwnedByOtherUser", "is on its TYPE", "idAlone.Before[plan.Count]",
               "else if (!unchanged(target, was)"),
      "28. given twice, borrowed and on the type are refused, and the old value is kept before the write")
check(in_order(cs, "idAlone.Before.TryGetValue(at, out before)", "idAlone.Said.Add(",
               'esc("category")', 'esc("was")', "rowFindings = string.Join(\" | \", idAlone.Said.ToArray());"),
      "29. the reply names what each id was - category, name and the value before")
check("doc.GetElement(uniqueId)" in parse and "wasStored = f.Length == 6" in parse,
      "    and a full row is still found by its UniqueId and held to its old value")

check("if (alone && want != f[2]) idAlone.Decoded.Add(" in parse
      and in_order(cs, "idAlone.Decoded.Count > 0", "PERCENT CODES IN A VALUE", "% itself is typed %25"),
      "    and a percent code read in a hand-typed value is said, never in silence")

print("SET_PARAMETER_VALUES_BY_ID - a list value by its word (#2192)")
choices = between(cs, "listChoice = new[]", "})).First();")
check(in_order(choices, "ELEM_PARTITION_PARAM) return null;", "reading.Start();", "p.Set(n)", "reading.RollBack();",
               "after.AsInteger() != heldNumber", "the choices Revit shows for"),
      "30. the choices are read in a step that is rolled back and checked, and a wrong word names them")
check(cs.count("listChoice(") == 2 and in_order(cs, "ok = p.SetValueString(", "listChoice(step.Item1",
                                                "ok = target.SetValueString(asked)", "listChoice(element, pair.Item1"),
      "31. by id and by key alike, after Revit's own reading of the text")
check("again.AsInteger() != askedNumbers[at].Value" in cs and "again.AsInteger() != numberWanted" in cs,
      "32. and the number Revit holds afterwards is what counts as written, both ways")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
