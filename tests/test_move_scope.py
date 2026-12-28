#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A move takes the selection, else the active view - the whole model only when
the modeller says so (D-228, row 5b-666, issue #910).

    python tests/test_move_scope.py

WHY THIS EXISTS
---------------
Measured 2026-10-17 on a copy of Autodesk's MEP sample: "move the ducts up
200 mm" answered "This would move 724 ducts", every duct in the model, because
RevitWrite.Partition collected the whole document whatever was selected. The
owner's answer on issue #910, 2026-12-03: use the selection first; with
nothing selected, the active view; the whole model only when the modeller says
"all ducts in the model"; and the preview's first line says which.

WHAT IT READS
-------------
RevitWrite.cs, as TEXT - a weak test of behaviour and a strong one of a
missing branch or a branch in the wrong order. The chat's half - the word sent
and the first line - is run by tests/test_mcp_serves.py (exercise_move_scope).
Whether Revit then lists what the active view shows is NEEDS-CHECKING Group SF.

Measured against the code as it stood: every check below fails there.
"""

import io
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tests"))

import test_failure_note as NOTE_SUITE                            # noqa: E402

WRITE = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitWrite.cs")

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def body(text, signature):
    try:
        return NOTE_SUITE.body_of(text, signature) or ""
    except Exception:          # an old file without the method: a failure, not a crash
        return ""


def main():
    text = io.open(WRITE, encoding="utf-8").read()

    print("1. the preview asks which ones before it counts")
    preview = body(text, "private static string PreviewMove(")
    check('Json.ReadString(request, "wholeModel")' in text,
          "the add-in reads the chat's wholeModel word")
    check(0 < preview.find("ScopeOf(") < preview.find(".Pool(") < preview.find("Partition("),
          "PreviewMove settles the scope, then lists it, then partitions it")

    print("\n2. the selection first, else the active view, the whole model only when asked")
    scope = body(text, "private static string ScopeOf(")
    model = scope.find("if (wholeModel)")
    selection = scope.find("Selection.GetElementIds()")
    view = scope.find("doc.ActiveView")
    check(0 <= model < selection < view,
          "whole model only on the word, then the selection, then the active view - in that order")
    check('"nothing_selected_to_move"' in scope,
          "a selection with none of the category is refused, never widened to the view")
    check("front.Document.Equals(doc)" in scope,
          "the selection is read only from the model the move is in")

    linked = scope.find("RevitFragment.PickedInLinks(front, doc, out notAsked)")
    refused = scope.find("HeronBindingNote.MoveOfLinked(inLinks, category, doc.Title)")
    check(0 <= selection < linked < refused < view
          and "if (linked != null) return Json.Error(" in scope[refused:view],
          "with only linked things picked it is refused before the active view is taken (row 5b-2613)")
    check("LinksNotAsked = notAsked" in scope
          and "HeronBindingNote.MoveMayMissLinked" in body(text, "public string Says("),
          "and where Revit cannot say what is picked in a link, the preview says so")

    print("\n3. each scope lists its own, and the whole document only for the whole model")
    pool = body(text, "public string Pool(")
    check("new FilteredElementCollector(doc, ViewId)" in pool,
          "the active view's own elements, by the view's id")
    check(pool.count("new FilteredElementCollector(doc)") == 1
          and pool.find("new FilteredElementCollector(doc)") > pool.find("if (Kind == View)"),
          "the whole document only after the selection and the view are ruled out")
    partition = body(text, "static void Partition(")
    check("new FilteredElementCollector(" not in partition,
          "Partition collects nothing itself - it is handed the scope's elements")

    print("\n4. the re-count before the write asks the same scope again")
    execute = body(text, "private static string ExecuteMove(")
    check("preview.Scope.Pool(" in execute
          and execute.find("preview.Scope.Pool(") < execute.find("new TransactionGroup("),
          "ExecuteMove lists the preview's own scope, before the group opens (Golden Rule 21)")

    print("\n5. the first line says which it took")
    check('Json.Str("scopeSays", scope.Says(' in preview and 'Json.Str("scope", scope.Kind)' in preview,
          "the reply carries the scope and its words")
    says = body(text, "public string Says(")
    check('" selected "' in says and '" in view "' in says and '" in the whole model"' in says,
          "\"3 selected ducts\", \"42 ducts in view ...\", \"724 ducts in the whole model\"")

    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    print("PASS    a move takes the selection, else the active view, the whole model only when asked")
    return 0


if __name__ == "__main__":
    sys.exit(main())
