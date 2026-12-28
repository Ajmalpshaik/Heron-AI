#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
ACTIVATE_DOCUMENT opens a file detached or with audit (version 4), and
WRITE_ELEMENT_PARAMETERS writes a list or key parameter by the words
Properties shows and says why it turned every element down (version 8) -
held in their C# and cards, read as text.

    python tests/test_open_detached_and_list_values.py

WHY THIS EXISTS
---------------
Issue #919, the owner's yes of 2026-12-03 to the "Recommendation for Ajmal
(Q2)" comment, for two rows:

  * FRAGMENT-ISSUES row 5b-475 - nothing opened a model detached from central
    or with audit, the two boxes ticked most in Revit's Open dialog.
  * FRAGMENT-ISSUES row 5b-1827 - a wall's Location Line written "Finish Face:
    Exterior", and again "2", came back refused with NO LINE SAYING WHY
    (Revit 2024, `Heron OC Tags`, NEEDS-CHECKING OC0 step 11, 2026-11-16).

Nothing here runs Revit: NEEDS-CHECKING Group SA owes the runs. What this
holds is every rule the two cards now promise, so that undoing any one of
them reads FAIL - and every check below FAILS on the code before this change.

WHAT IT HOLDS
-------------
ACTIVATE_DOCUMENT, version 4:
  1. The card takes `detach` and `audit` as optional true/false asks, leaves
     `detachedAfter`, and is DRAFT at version 4 or later - its C# moved.
  2. Detach keeps the worksets and never discards them; the owner said yes to
     keeping them only.
  3. The options go through Revit's ModelPath and OpenOptions overload with
     Revit's own detach prompt OFF, and the plain path overload is kept for a
     run with neither option.
  4. A file already open is refused BEFORE anything is called, and detach on
     a file Revit says is not workshared is refused too.
  5. `detachedAfter` is read back from the opened document, never set from
     the option, and the audit finding claims no result.

WRITE_ELEMENT_PARAMETERS, version 8:
  6. DRAFT at version 8 or later.
  7. Every element put in `refused` leaves a reason in `findings`; `absent`
     and `readOnly` each have a finding on a write too. Since version 14 a
     value that a view's template holds has the template's finding instead.
  8. A list parameter is read only when SetValueString refused a whole number,
     only when the parameter SHOWS WORDS, and the parameter is put back before
     any choice is matched; a choice is kept only where Revit holds the number
     set; exactly one match is a write, two are a guess refused; a number is
     never taken for a choice; the choice is read back after the regeneration.
  9. A key parameter takes a row of the key schedule keyed on that parameter,
     for the element's category, by its exact Key Name, looked for before the
     material, level and type lookup.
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


def code_only(text):
    """The C# with every // comment taken out, so a rule written in a comment
    cannot stand in for the code that keeps it."""
    return "\n".join(line.split("//", 1)[0] for line in text.splitlines())


def need(card, name):
    """The `needs` entry of that name in a card, as text up to the next entry."""
    contract = card.split("contract:", 1)[1].split("provides:", 1)[0]
    match = re.search(r"- name: %s\n(.*?)(?=\n    - name:|\Z)" % re.escape(name), contract, re.S)
    return match.group(1) if match else None


def provides(card, name):
    contract = card.split("provides:", 1)[1]
    return re.search(r"- name: %s\b" % re.escape(name), contract) is not None


def status_and_version(card):
    status = re.search(r"^heron-status:\s*(\S+)", card, re.M).group(1)
    version = int(re.search(r"^version:\s*(\d+)", card, re.M).group(1))
    return status, version


def lambda_body(code, head):
    """The text of a lambda from its head to the line that closes it at the
    same indent - enough for ordering checks inside it."""
    start = code.find(head)
    if start < 0:
        return ""          # not there at all: every check on it then fails
    indent = len(head) - len(head.lstrip())
    closing = "\n" + " " * indent + "};"
    end = code.find(closing, start)
    return code[start:] if end < 0 else code[start:end]


# ---------------------------------------------------------------------------
print("ACTIVATE_DOCUMENT - open detached or with audit (row 5b-475)")
card = read("activate-document", "fragment.yaml")
cs = code_only(read("activate-document", "impl", "any", "fragment.cs"))

status, version = status_and_version(card)
proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", card, re.M)
check(version >= 4 and (status == "DRAFT"
      or (status == "PROVEN" and proved is not None and proved.group(1) >= "2026-12-04")),
      "1. the card is DRAFT at version 4 or later - its C# moved (was PROVEN v3) - or PROVEN "
      "on a proof of version 4")
for name in ("detach", "audit"):
    entry = need(card, name)
    check(entry is not None and "type: bool" in entry and "source: request" in entry
          and "optional: true" in entry,
          "1. `%s` is an optional true/false ask from the request" % name)
check(provides(card, "detachedAfter"), "1. the card leaves `detachedAfter`")

check("DetachAndPreserveWorksets" in cs and "DetachAndDiscardWorksets" not in cs,
      "2. detach keeps the worksets, and nothing discards them")

check(re.search(r"OpenAndActivateDocument\(\s*ModelPathUtils\.ConvertUserVisiblePathToModelPath\(path\)"
                r",\s*openOptions,\s*false\)", cs) is not None,
      "3. the options go through the ModelPath / OpenOptions overload, Revit's detach prompt off")
check(re.search(r"openOptions\.Audit\s*=\s*audit\s*;", cs) is not None,
      "3. audit is handed to Revit's own OpenOptions.Audit")
plain = re.search(r"if \(options\.Count == 0\)\s*\{\s*opened = uiapp\.OpenAndActivateDocument\(path\);", cs)
check(plain is not None, "3. with neither option the plain path overload is called, as in version 3")

first_call = cs.find("OpenAndActivateDocument(")
already = cs.find("if (alreadyOpenTitle.Length > 0)")
check(0 <= already < first_call,
      "4. a file already open is refused before OpenAndActivateDocument is reached")
check(re.search(r"BasicFileInfo\.Extract\(path\)", cs) is not None
      and re.search(r"!\s*info\.IsWorkshared", cs) is not None
      and 0 <= cs.find("else if (notWorkshared)") < first_call,
      "4. detach on a file Revit says is not workshared is refused before the call")
check(re.search(r"\bif \(options\.Count > 0\)", cs) is not None,
      "4. the already-open look is made only when an option was asked")

check("detachedAfter = opened.Document.IsDetached" in cs
      and re.search(r"detachedAfter\s*=\s*detach\b", cs) is None,
      "5. detachedAfter is Revit's IsDetached, read back - never the option echoed")
check("hands no" in cs and "audit result back" in cs,
      "5. the audit finding says Revit hands no result back, and claims none")

# ---------------------------------------------------------------------------
print("WRITE_ELEMENT_PARAMETERS - a list or key parameter by its words, and why (row 5b-1827)")
card = read("write-element-parameters", "fragment.yaml")
raw = read("write-element-parameters", "impl", "any", "fragment.cs")
cs = code_only(raw)

status, version = status_and_version(card)
# Or PROVEN again: re-run and signed on 2026-12-03 or later, on the code as it now is.
proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", card, re.M)
check(version >= 8 and (status == "DRAFT"
      or (status == "PROVEN" and proved is not None and proved.group(1) >= "2026-12-03")),
      "6. the card is DRAFT at version 8 or later - its C# moved (was PROVEN v7) - or PROVEN "
      "again on it")

# 7. Every refused.Add has a reason next to it.
lines = cs.splitlines()
REASONS = ("refuseCount", "notAYesNoWord++", "clearOnType++", "clearRefusals.Add",
           "findings.Add", "if (clearAndValue)")
silent = []
for number, line in enumerate(lines):
    if "refused.Add(" not in line:
        continue
    around = "\n".join(lines[max(0, number - 3): number + 6])
    if not any(reason in around for reason in REASONS):
        silent.append("line %d: %s" % (number + 1, line.strip()))
check(not silent, "7. every element put in `refused` leaves a reason"
      + ("" if not silent else " - silent: " + "; ".join(silent)))
check(re.search(r"foreach \(var why in refuseOrder\)\s*findings\.Add", cs) is not None,
      "7. each reason becomes a line in findings, with how many it covers")
check(re.search(r"if \(absent\.Count > 0\)\s*\{\s*findings\.Add", cs) is not None,
      "7. absent elements have a finding")
# Version 14: a value a view's template holds has a finding of its own, naming the
# template, and every other read-only element has the first one. What one counts the
# other leaves out, so no read-only element is left without a word.
check(re.search(r"var lockedElse = readOnly\.Count - heldByTemplate\.Values\.Sum\(\);\s*"
                r"if \(lockedElse > 0 && !clear\)\s*\{\s*findings\.Add\([^;]*READ-ONLY[^;]*"
                r"lockedElse, parameterName\)\);", cs) is not None,
      "7. read-only elements no template holds have a finding on a write, with their "
      "number (a clear had one already)")
check(re.search(r"foreach \(var held in heldByTemplate\)\s*\{\s*findings\.Add\([^;]*"
                r"held by their view template[^;]*held\.Value, held\.Key\)\);", cs) is not None,
      "7. a view whose template holds the value has the template's finding, by name")
pairs = len(re.findall(r"readOnly\.Add\(element\.Id\);\s*noteTemplate\(element, parameter\);", cs))
check(pairs > 0 and pairs == cs.count("noteTemplate(element, parameter);") == cs.count("readOnly.Add("),
      "7. every read-only element, and only those, is looked at for a template")

# 8. The list parameter.
gate = re.search(r"ok = parameter\.SetValueString\(value\);\s*numeric = true;\s*"
                 r"if \(!ok && parameter\.StorageType == StorageType\.Integer\)\s*\{[^}]*?listChoice\(parameter, value\)",
                 cs, re.S)
check(gate is not None, "8. a list choice is looked for only where SetValueString refused a whole number")
body = lambda_body(cs, "    listChoice = (p, text) =>")
words_gate = body.find("int.TryParse(shown.Trim()")
first_set = body.find("p.Set(n)")
check(0 <= words_gate < first_set,
      "8. only a parameter that SHOWS WORDS is read - checked before anything is set")
check("p.Set(n) && p.AsInteger() == n" in body,
      "8. a choice is kept only where Revit then holds the number set")
# Row 5b-2438 (version 12): read inside a SubTransaction that is rolled back, so
# a failure Revit posts over a choice nobody asked for should not fail the job.
step = body.find("new SubTransaction(doc)")
started = body.find("reading.Start()")
rolled = body.find("reading.RollBack()")
held_again = body.find("p.AsInteger() == held")
match_at = body.find("StringComparison.OrdinalIgnoreCase")
check(0 <= step < started < first_set < rolled < held_again < match_at,
      "8. the choices are read in a step that is rolled back, and the parameter is read again "
      "to hold what it held, before any choice is matched")
check("reading.Commit(" not in body and body.count("p.Set(") == 1,
      "8. nothing set while the choices are read is committed, and nothing is set after")
check(re.search(r"if \(numbers\.Count == 1\) return", body) is not None
      and "would be a guess" in body,
      "8. exactly one matching choice is written; more than one is refused as a guess")
check(bool(body) and re.search(r"int\.TryParse\(askedWords", body) is None
      and re.search(r"int\.Parse\(askedWords", body) is None,
      "8. a number given is never taken for a choice - the words Properties shows are")
check("is not one of the choices Revit shows" in body and "named" in body,
      "8. a word no choice has is refused naming every choice")
check(re.search(r"pending\.Add\(element\);\s*asked\.Add\(choice\.Item1\.Value\);", cs) is not None,
      "8. the choice joins `pending`, so AsInteger is read back after the one regeneration")

# 9. The key parameter.
keys = lambda_body(cs, "Func<Parameter, Tuple<string, List<Tuple<string, ElementId>>>> keyRowsFor = p =>")
check("Definition.IsKeySchedule" in keys and "KeyScheduleParameterName != name" in keys
      and "schedule.Definition.CategoryId" in keys,
      "9. a key parameter is the one a key schedule of the element's category is keyed on")
check("new FilteredElementCollector(doc, schedule.Id)" in keys,
      "9. its keys are the rows the key schedule view owns")
reference = lambda_body(cs, "Func<Parameter, string, Tuple<ElementId, string>> referenceByName = (p, text) =>")
check(0 <= reference.find("keyRowsFor(p)") < reference.find("p.AsElementId()"),
      "9. a key is looked for before the material, level and type lookup")
check("k.Item1 == said" in reference,
      "9. a Key Name is matched exactly")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
