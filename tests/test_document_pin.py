#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The document pin, against replies that describe one model in two ways.

WHAT WENT WRONG, because the shape of it is the whole point of this file.

Golden Rule 20 says a DIFFERENT model in front is a refusal. The pin decided
"different" by comparing the collapsed key `key_of` builds - `projectKey`, or
failing that `documentPath`, or failing that the title - which answers a
question nobody asked: not "is this the same model" but "did these two replies
carry the same FIELDS".

Every operation sends `projectKey` except the fragment reply, which sent the
title alone. So:

    revit_select_by_category   -> {"projectKey": "...", "document": "Project1"}
    revit_change (a fragment)  -> {                     "document": "Project1"}

                                  project:<uid>  !=  title:Project1

and the write was refused with a sentence naming the SAME model on both sides
of its "but". revit_use_this_model could not clear it, because it repins from
count_elements, which sends the key again - so the pin went straight back to
the string the fragment reply could never produce. An unsaved model was the
most exposed: with no path, there was nothing to stand in for the missing key.

Reported 2026-09-15, blocking the MCP write path entirely.

THE FIX IS TWO-SIDED AND THIS FILE TESTS BOTH SIDES OF IT:

    RevitFragment.Report   now sends documentPath and projectKey like every
                           other op, so the key does not degrade at all.

    DocumentPin.check      compares the strongest field BOTH sides carry, so
                           an op that forgets again is answered on the best
                           evidence available instead of on a mismatch it
                           invented. Tested here; the C# is checked only for
                           the fields being on the wire, which is as far as a
                           test without Revit can honestly go.

AND THE GUARD IS STILL A GUARD. Half of this file is the refusals that must
keep firing: same title with different paths, different project keys, a
different model entirely. A fix to a false refusal that quietly stops the true
ones is not a fix - it is the wrong building, changed silently.

    python tests/test_document_pin.py
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

from heron_write import DocumentPin                        # noqa: E402
import heron_tools as TOOLS                                # noqa: E402

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


# The identity of ONE unsaved model called Project1, as each side reports it.
# Unsaved on purpose: no documentPath, which is the case with nothing to fall
# back on. UID is the Project Information UniqueId RevitOperations.ProjectKey
# returns; MODEL is the model's own id, Document.CreationGUID, which
# RevitOperations.CreationGuid returns on Revit 2024 and later.
UID = "8a1f0c22-0000-4b7e-9d31-2f4c6b8e0a15-0003f2a1"
MODEL = "5d0c7e21-9b44-4f0e-8a6b-3c2e1f9d7a10"
READ_REPLY = {"ok": True, "document": "Project1", "projectKey": UID,
              "creationGuid": MODEL}
FRAGMENT_REPLY = {"ok": True, "document": "Project1", "ran": "move-elements"}

# TWO MODELS MADE FROM ONE TEMPLATE, as measured 2026-10-06 (FRAGMENT-ISSUES
# 5b-324). "Heron loads test" is a new project from Revit 2024's default
# template, read in session 51820: its Project Information UniqueId is the
# template's, the same one Project1, Project2 and an unrelated PIPE.rvt
# reported on 2026-09-15 (NEEDS-CHECKING E12) - while Document.CreationGUID is
# its own. The second model's CreationGUID is invented; the 18 template-born
# projects on the owner's disk each carry a different one (the 2026-10-06
# survey in 5b-324).
TEMPLATE_UID = "8764c510-57b7-44c3-bddf-266d86c26380-0000c160"
LOADS_TEST = {"ok": True, "document": "Heron loads test",
              "documentPath": r"C:\Users\x\Desktop\test\Heron loads test.rvt",
              "projectKey": TEMPLATE_UID,
              "creationGuid": "c95db604-0abd-4bc5-9ebd-3ece37b3ce52"}
PROJECT2 = {"ok": True, "document": "Project2", "projectKey": TEMPLATE_UID,
            "creationGuid": "e66f36a9-173f-46c8-bdca-d5787b826308"}


ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")

# THE READERS OF ROW 5b-2377 AND HOW MANY REPLIES EACH BUILDS: each read the
# model in front and sent its title and ids without the file's path. `selected`
# is Select by Category's own field, in the file that also counts.
READERS = (("RevitAnnotation.cs", 1), ("RevitExport.cs", 1), ("RevitFamilies.cs", 1),
           ("RevitGroups.cs", 2), ("RevitImports.cs", 1), ("RevitLevels.cs", 1),
           ("RevitLinks.cs", 1), ("RevitParameters.cs", 2), ("RevitPhases.cs", 1),
           ("RevitRooms.cs", 2), ("RevitSchedules.cs", 2), ("RevitSheets.cs", 2),
           ("RevitSystems.cs", 1), ("RevitViews.cs", 1), ("RevitWorksets.cs", 2))
IDENTITY = ("document", "documentPath", "projectKey", "creationGuid")

# Not a reply a chat is answered with, so it carries the title alone: the
# Activity pane's own Select and Zoom, which no pin ever reads.
PANE_ONLY = ("RevitShowElements.cs",)

_TOKEN = re.compile(r'//[^\n]*|/\*.*?\*/|@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|'
                    r"'(?:\\.|[^'\\\n])+'|[(){}]", re.S)
_SENT = re.compile(r'Json\.Str\("(\w+)"')
_SHARED = re.compile(r"(?<!\w)(?:RevitOperations\.)?Identity\(\w+\)")


def cs_groups(text):
    """
    [(start, end)] of every bracketed group in a C# file, round or curly, with
    the brackets inside its strings and comments left out of the count.
    """
    groups, unclosed = [], []
    for token in _TOKEN.finditer(text):
        mark = token.group()
        if mark in ("(", "{"):
            unclosed.append(token.start())
        elif mark in (")", "}") and unclosed:
            groups.append((unclosed.pop(), token.end()))
    return groups


def replies_in(text):
    """
    The identity fields of every reply built in `text`, as [(fields, whole)]:
    the innermost group round each `document`, `projectKey` or `creationGuid`
    written out, and round each use of the shared helper, which is reported as
    the single field "Identity". Two marks in one reply are one reply.
    """
    plain = re.sub(r"(?m)//[^\n]*", lambda m: " " * len(m.group()), text)
    groups = cs_groups(text)
    marks = [m.start() for m in re.finditer(
        r'Json\.Str\("(?:projectKey|creationGuid)"|Json\.Str\("document",\s*doc\.Title\)', plain)]
    marks += [m.start() for m in _SHARED.finditer(plain)
              if "static string" not in plain[max(0, m.start() - 40):m.start()]]
    found = {}
    for mark in marks:
        around = [g for g in groups if g[0] < mark < g[1]]
        if around:
            found[min(around, key=lambda g: g[1] - g[0])] = True
    out = []
    for start, end in sorted(found):
        whole = plain[start:end]
        fields = set(_SENT.findall(whole)) & set(IDENTITY)
        if _SHARED.search(whole):
            fields.add("Identity")
        out.append((fields, whole))
    return out


def shared_fields(operations):
    """The fields RevitOperations.Identity writes, or none when there is no such helper."""
    at = operations.find("static string Identity(Document ")
    if at < 0:
        return set()
    body = operations[at:operations.find("\n        }", at)]
    return set(_SENT.findall(body)) & set(IDENTITY)


def readers_send_the_path():
    """
    Row 5b-2377, issue #2274: a list read from ANOTHER open file of the same
    name passed as the pinned model's, because fifteen readers and Select by
    Category sent the title and two ids and never the file's path. A project on
    Revit 2020 to 2023 has no id of its own and shares its other id with every
    model of its template; a family has neither on any release. There the title
    was all the pin had to compare.

    Each reader's reply is built here from the fields ITS SOURCE sends, and put
    to the pin itself - so a reader that forgets the path fails by name.
    """
    texts = dict((name, io.open(os.path.join(ADDIN, name), encoding="utf-8").read())
                 for name in sorted(os.listdir(ADDIN)) if name.endswith(".cs"))
    shared = shared_fields(texts["RevitOperations.cs"])

    print()
    print("Every list reader names the file it read (5b-2377)")
    check(shared == set(IDENTITY),
          "RevitOperations.Identity gives the four fields that say which model answered "
          "(it gives %s)" % (", ".join(sorted(shared)) or "none - there is no such helper"))

    asked = []
    for name, wanted in READERS:
        replies = replies_in(texts[name])
        check(len(replies) == wanted, "%s builds %d reply(ies) that name the model (found %d)"
              % (name, wanted, len(replies)))
        asked += [("%s, reply %d" % (name, n + 1), fields)
                  for n, (fields, _whole) in enumerate(replies)]
    select = [fields for fields, whole in replies_in(texts["RevitOperations.cs"])
              if 'Json.Num("selected"' in whole]
    check(len(select) == 1, "RevitOperations.cs has the one Select by Category reply")
    asked += [("RevitOperations.cs, Select by Category", fields) for fields in select]

    # THE TABLE OF THE FINDING. One file and another of the same name, as the
    # add-in describes them where no id of the model's own exists.
    def model(path, project, guid=None, title="Tower"):
        return {"document": title, "documentPath": path, "projectKey": project,
                "creationGuid": guid}

    here, there = r"C:\jobs\Tower.rvt", r"C:\backup\Tower.rvt"
    family, copy = r"C:\fam\Panel.rfa", r"C:\old\Panel.rfa"
    refused = (
        ("Revit 2020 to 2023, another file of the same name and template",
         model(here, TEMPLATE_UID), model(there, TEMPLATE_UID)),
        ("a family, another file of the same name",
         model(family, None, title="Panel"), model(copy, None, title="Panel")),
        ("Revit 2020 to 2023, a model of that name that was never saved",
         model(here, TEMPLATE_UID), model(None, TEMPLATE_UID)),
        ("a family of that name that was never saved",
         model(family, None, title="Panel"), model(None, None, title="Panel")),
        ("Revit 2020 to 2023, the same name from another template",
         model(here, TEMPLATE_UID), model(there, UID)),
        ("Revit 2024 and later, two models of one name",
         model(here, TEMPLATE_UID, MODEL),
         model(there, TEMPLATE_UID, LOADS_TEST["creationGuid"])))
    accepted = (
        ("the pinned file itself", model(here, TEMPLATE_UID), model(here, TEMPLATE_UID)),
        ("the pinned family itself",
         model(family, None, title="Panel"), model(family, None, title="Panel")),
        ("a model never saved, or a detached copy - no path on either side",
         model(None, TEMPLATE_UID), model(None, TEMPLATE_UID)),
        ("a model pinned before its first save, and saved by hand under that name",
         model(None, TEMPLATE_UID), model(here, TEMPLATE_UID)),
        ("a cloud model, whose path is the cloud's",
         model("BIM 360://Job/Tower.rvt", TEMPLATE_UID),
         model("BIM 360://Job/Tower.rvt", TEMPLATE_UID)),
        ("Revit 2024 and later, saved under a new name by hand",
         model(here, TEMPLATE_UID, MODEL),
         model(r"C:\jobs\Tower v2.rvt", TEMPLATE_UID, MODEL, "Tower v2")),
        ("Revit 2024 and later, a central model and its local copy",
         model(r"S:\central\Tower.rvt", TEMPLATE_UID, MODEL),
         model(r"C:\local\Tower_user.rvt", TEMPLATE_UID, MODEL, "Tower_user")),
        ("the same file, its path written with other capitals",
         model(here, TEMPLATE_UID), model(here.swapcase(), TEMPLATE_UID)))

    for where, fields in asked:
        fields = (fields - set(["Identity"])) | (shared if "Identity" in fields else set())
        wrong = []
        for rows, wants_refusal in ((refused, True), (accepted, False)):
            for what, first, then in rows:
                # Both ways a chat begins: from the count, which has always
                # sent all four fields, and from this very reader.
                for began, pinned_by in (("the count", IDENTITY), ("this reader", fields)):
                    pin = DocumentPin()
                    pin.check(dict((k, first[k]) for k in pinned_by))
                    said = pin.check(dict((k, then[k]) for k in fields))
                    if (said is not None) != wants_refusal:
                        wrong.append("%s (pinned by %s) was %s" % (
                            what, began, "refused" if said else "ACCEPTED"))
        check(not wrong, "%s: another file is refused and the chat's own is not%s"
              % (where, "" if not wrong else " - " + "; ".join(wrong)))

    print()
    print("And no reply in the add-in may name a model without its file")
    for name, text in sorted(texts.items()):
        if name in PANE_ONLY:
            continue
        bare = [sorted(fields) for fields, _whole in replies_in(text)
                if "Identity" not in fields and "documentPath" not in fields]
        if bare or replies_in(text):
            check(not bare, "%s sends documentPath in every reply that names the model%s"
                  % (name, "" if not bare else " - %d reply(ies) send only %s"
                     % (len(bare), "; ".join(", ".join(one) for one in bare))))

    # THE CHECK ABOVE READS TEXT, so it is shown here to see what it is for.
    lacking = ('return Json.Ok(Json.Str("note", "a ) in a text"), // and ( here\n'
               'Json.Str("document", doc.Title), Json.Str("creationGuid", guid));')
    check([sorted(f) for f, _w in replies_in(lacking)] == [["creationGuid", "document"]],
          "a new reader that leaves the path out is seen, whatever brackets its words hold")

    print()
    print("What a match on the model's own id does to the path the pin holds")
    pin = DocumentPin()
    pin.check(model(here, TEMPLATE_UID, MODEL))
    pin.check(model(there, TEMPLATE_UID, MODEL))
    check(pin.document_path == here,
          "two copies of one model share that id, so the path the chat was pointed at "
          "stays - a change is aimed by it, and never slides to the copy in front (D-74)")

    pin = DocumentPin()
    pin.check(model(here, TEMPLATE_UID, MODEL))
    renamed = pin.check(model(r"C:\jobs\Tower v2.rvt", TEMPLATE_UID, MODEL, "Tower v2"))
    check(renamed is None and pin.title == "Tower v2" and pin.document_path == here,
          "so after a Save As by hand the answer is shown, under the new name, while a "
          "change is still aimed at the file the chat was pointed at - the add-in refuses "
          "it, that file being closed, until the modeller says 'use this model'")

    print()
    print("An empty path that was SENT is an answer - this model has no file. One not sent is not")
    pin = DocumentPin()
    pin.check(model(here, TEMPLATE_UID))
    said = pin.check(model(None, TEMPLATE_UID)) or ""
    check("DIFFERENT one with the same name" in said and "use this model" in said,
          "a pinned file, and a model never saved of the same title: refused, and the "
          "refusal says how the modeller moves the chat")
    check(pin.check(dict(model(None, TEMPLATE_UID), documentPath="")) is not None,
          "an empty text is the same answer as a null")
    check(pin.document_path == here and pin.title == "Tower", "and the pin stays on its file")
    older = model(None, TEMPLATE_UID)
    del older["documentPath"]
    check(pin.check(older) is None,
          "an add-in that sends no documentPath has not said so, and is not guessed at")
    pin.repin(model(None, TEMPLATE_UID))
    check(pin.check(model(None, TEMPLATE_UID)) is None and pin.document_path is None,
          "'use this model' moves the chat onto the model that has no file")
    pin = DocumentPin()
    pin.check(model(here, TEMPLATE_UID, MODEL))
    check(pin.check(model(None, TEMPLATE_UID, MODEL, "Tower_detached")) is None,
          "on Revit 2024 and later the model's own id still decides: a detached copy of the "
          "pinned model passes, as it did")
    pin = DocumentPin()
    pin.check(model(None, TEMPLATE_UID, title="Tower_detached"))
    check(pin.check(model(None, TEMPLATE_UID, title="Tower_detached")) is None
          and pin.check(model(r"C:\jobs\Tower_detached.rvt", TEMPLATE_UID, title="Tower_detached")) is None,
          "and before 2024 a chat pinned to a detached copy keeps it, saved or not")
    pin = DocumentPin()
    pin.check(model(here, TEMPLATE_UID))
    other = dict(model(None, TEMPLATE_UID), save={
        "asked": True, "kind": "saveAs", "done": True, "document": "Annexe",
        "documentPath": r"C:\jobs\Annexe.rvt"})
    check(pin.follow_save_as(other) is None and pin.document_path == here,
          "nor is the pin moved off its file by a Save As of the one that had none")

    # THE ADD-IN'S HALF: null must mean "no file" and nothing else, so a path
    # Revit would not give is left out rather than sent as null.
    for name, method in (("RevitOperations.cs", "static string Identity(Document "),
                         ("RevitFragment.cs", "private static string Report(string name")):
        at = texts[name].find(method)
        body = texts[name][at:texts[name].find("\n        }", at)]
        body = re.sub(r"(?m)//[^\n]*", "", body)
        check(at >= 0 and re.search(r"path == null \? null\s*:\s*Json\.Str\(\"documentPath\"", body) is not None,
              "%s leaves documentPath out when Revit would not give it, and sends null only "
              "for a model with no file" % name)

    # WHAT A REQUEST CAN SAY OF IT (row 5b-2398): the add-in has to know that the
    # pinned model had no file, or it takes a saved one of the same title for it.
    print()
    print("The pin knows that its model had no file")
    pin = DocumentPin()
    check(pin.no_file is False, "nothing pinned, nothing said")
    pin.check(model(None, TEMPLATE_UID))
    check(pin.no_file is True, "a model never saved is pinned as one with no file")
    pin.check(model(here, TEMPLATE_UID))
    check(pin.no_file is True and pin.document_path is None,
          "and a file of its title does not change that, where only the title matched")
    pin.repin(model(here, TEMPLATE_UID))
    check(pin.no_file is False, "'use this model' does")
    pin.repin(model(None, TEMPLATE_UID, MODEL))
    check(pin.no_file is True, "both ways")
    pin.check(model(here, TEMPLATE_UID, MODEL))
    check(pin.no_file is False and pin.document_path == here,
          "a model with an id of its own is followed to its first file")
    pin.repin(model(None, TEMPLATE_UID))
    followed = pin.follow_save_as(dict(model(None, TEMPLATE_UID), save={
        "kind": "saveAs", "done": True, "document": "Tower", "documentPath": here}))
    check(followed == "Tower" and pin.no_file is False and pin.document_path == here,
          "and so is one that Heron itself saved, on every release")
    pin.repin(older)
    check(pin.no_file is False, "an answer that does not speak of the file says nothing of it")
    pin.repin(model(None, TEMPLATE_UID))
    pin.forget()
    check(pin.no_file is False, "forgotten with the rest")

    print()
    print("A Save As by hand, same name, another folder, cannot be told from another file")
    pin = DocumentPin()
    pin.check(model(here, TEMPLATE_UID))
    check("use this model" in (pin.check(model(there, TEMPLATE_UID)) or ""),
          "where the model has no id of its own it is refused, and the refusal says how "
          "the modeller moves the chat")
    pin.repin(model(there, TEMPLATE_UID))
    check(pin.check(model(there, TEMPLATE_UID)) is None and pin.document_path == there,
          "and 'use this model' moves it, onto the new file")


def main():
    print("The document pin - one model described two ways")

    # --- THE BUG -----------------------------------------------------------
    print()
    print("Same document, one reply with projectKey and one without")

    pin = DocumentPin()
    check(pin.check(READ_REPLY) is None,
          "a read tool pins the model on its project key")
    refusal = pin.check(FRAGMENT_REPLY)
    check(refusal is None,
          "and a fragment reply that omits the key is NOT refused - it is the "
          "same model, and the write path was blocked entirely by this")
    if refusal is not None:
        check(False, "   the refusal said: %s" % refusal.splitlines()[0])

    print()
    print("And the other way round, because a chat can start with a fragment")
    pin = DocumentPin()
    check(pin.check(FRAGMENT_REPLY) is None, "a fragment reply pins on its title")
    check(pin.check(READ_REPLY) is None,
          "and the key arriving later is not a second model appearing")

    print()
    print("revit_use_this_model cannot leave it stuck either")
    pin = DocumentPin()
    pin.check(READ_REPLY)
    pin.repin(READ_REPLY)              # what the tool does: repin off count_elements
    check(pin.check(FRAGMENT_REPLY) is None,
          "repinning then running a fragment is allowed - the user's escape "
          "hatch has to actually open")

    print()
    print("A title match is enough to work, never enough to name a store")
    pin = DocumentPin()
    pin.check(FRAGMENT_REPLY)
    pin.check(READ_REPLY)
    check(pin.project_key is None,
          "two titles agreeing does not make a project key believable - D-33: "
          "one client's knowledge must not be written into another's file")
    pin = DocumentPin()
    pin.check(READ_REPLY)
    pin.check(FRAGMENT_REPLY)
    check(pin.project_key == MODEL,
          "but a key already held is not lost by a reply that omitted it")

    print()
    print("A path match DOES teach the pin, because a path is identity")
    pin = DocumentPin()
    pin.check({"document": "Tower A", "documentPath": r"C:\jobs\Tower A.rvt"})
    check(pin.project_key is None, "pinned by path alone, it names no store")
    check(pin.check({"document": "Tower A", "documentPath": r"C:\jobs\Tower A.rvt",
                     "projectKey": UID, "creationGuid": MODEL}) is None,
          "the same file again is the same document")
    check(pin.project_key == MODEL,
          "and the key it now carries can be believed - two models cannot "
          "occupy one path at one time")

    # --- THE GUARD, WHICH MUST STILL REFUSE --------------------------------
    print()
    print("Golden Rule 20 still fires - the user really does change model")

    pin = DocumentPin()
    pin.check(READ_REPLY)
    other = pin.check({"document": "Annexe", "projectKey": "99999999-dead-beef"})
    check(other is not None, "a different project key is refused")
    check("Project1" in (other or "") and "Annexe" in (other or ""),
          "and the refusal names both models")
    # THIS CHECK HELD THE SENTENCE "Nothing has been sent to Revit" UNTIL
    # 2026-11-11, and the sentence was the defect (FRAGMENT-ISSUES 5b-594,
    # 5b-1135): the pin is asked of a REPLY, so Revit had been asked and had
    # answered. Row 594's repair names this move - "the suite's rule moved to
    # it". The question it answers unasked is the same; the answer is true.
    check("Nothing has been sent to Revit" not in (other or "")
          and "Heron had already asked Revit, and Revit answered from Annexe" in (other or "")
          and "not showing that answer" in (other or ""),
          "and answers 'did it half-do something?' unasked, truthfully - Revit was "
          "asked and answered, and the answer is withheld (5b-1135): %s"
          % (other or "")[-260:])

    print()
    print("Two open models with the SAME name - the case the pin exists for")
    pin = DocumentPin()
    pin.check({"document": "Project1", "documentPath": r"C:\a\Project1.rvt"})
    twin = pin.check({"document": "Project1", "documentPath": r"C:\b\Project1.rvt"})
    check(twin is not None,
          "same title, different file -> still refused; title is not identity")
    check("DIFFERENT one with the same name" in (twin or ""),
          "and the refusal SAYS they share a name, instead of printing the "
          "same word on both sides of 'but' and reading like the bug above")
    check("Go back to Project1" not in (twin or ""),
          "it does not give an instruction the user cannot carry out")
    check("click back" not in (twin or "").lower(),
          "and still never says 'click back' - it cannot know the other is open")
    check("Nothing has been sent to Revit" not in (twin or "")
          and "Revit answered from the model in front" in (twin or ""),
          "nor that nothing was sent - it names the model in front, since the two "
          "share a name (5b-1135)")

    # --- 5b-1135: THE WRITE PATH SAYS WHAT THE ADD-IN REPORTED ------------
    print()
    print("After a change, the refusal says what the add-in reported (5b-1135)")
    import heron_write as WRITE
    server_text = TOOLS.server_text()
    reported = getattr(WRITE, "reported_elsewhere", None)
    check(reported is not None, "heron_write has the write path's own sentence")
    kept = {"document": "Annexe", "projectKey": "99999999-dead-beef",
            "verdict": "'move-elements' was KEPT: 4 elements moved."}
    did = (reported("MOVE_ELEMENTS", kept) if reported is not None else
           "MOVE_ELEMENTS WAS SENT and ran in Annexe.")
    check("MOVE_ELEMENTS WAS SENT" in did and "Annexe" in did
          and "'move-elements' was KEPT: 4 elements moved." in did
          and "not showing that as this chat's work" in did,
          "it names the capability, the model it ran in and the add-in's own verdict, "
          "whole: %s" % did[:160])
    silent = (reported("MOVE_ELEMENTS", {"document": "Annexe"})
              if reported is not None else "")
    check("did not say whether anything was kept" in silent,
          "and with no verdict - an older add-in - it says the add-in did not say, "
          "never that nothing happened")
    pin = DocumentPin()
    pin.check(READ_REPLY)
    try:
        after = pin.check(kept, did=did)
    except TypeError:
        # The pin as it stood takes no `did` (heron-ship 2a: fail, not crash).
        after = pin.check(kept)
    check(did in (after or "") and "Nothing has been sent to Revit" not in (after or "")
          and "not showing that answer" not in (after or ""),
          "the pin's refusal carries the write path's sentence in place of the read's, "
          "and never 'Nothing has been sent to Revit' after a change that may have "
          "been kept")
    check("Project1" in (after or "") and "Annexe" in (after or "")
          and "use this model" in (after or ""),
          "and still names both models and the way to move the chat on purpose")
    check(bool(after) and "will not change a model you did not point it at" not in after,
          "and does not promise beside it that Heron will not change a model the chat "
          "did not point it at - the add-in has just reported doing so")
    check("will not change a model you did not point it at" in (other or ""),
          "the promise stays where it is true: on a read, which changes nothing")

    # --- A CALLER THAT ASKS BEFORE A CHANGE SAYS THE CHANGE WAS NOT SENT ---
    # The move's preview and the dashboard's Colour read first and change
    # second. "Nothing has been sent to Revit" told their modeller outright
    # that nothing was moved or coloured; the sentence that replaced it is
    # true of the read and silent on the change (the review of 5b-1135).
    print()
    print("Before a change, the refusal still says the change was not sent")
    not_sent = "No move has been sent to Revit: nothing was moved, and there is nothing to approve."
    pin = DocumentPin()
    pin.check(READ_REPLY)
    asked_first = {"document": "Annexe", "projectKey": "99999999-dead-beef"}
    try:
        before = pin.check(asked_first, unsent=not_sent)
    except TypeError:
        # The pin as it stood takes no `unsent` (heron-ship 2a: fail, not crash).
        before = pin.check(asked_first)
    check(not_sent in (before or ""),
          "the caller's own plain sentence is in the refusal: nothing was moved")
    check("Heron had already asked Revit, and Revit answered from Annexe" in (before or "")
          and (before or "").find("Heron had already asked Revit") < (before or "").find(not_sent)
          and "Nothing has been sent to Revit" not in (before or ""),
          "after the sentence that is true of the read - which never says nothing was sent")
    check("will not change a model you did not point it at" in (before or ""),
          "and the promise is kept beside it: nothing has been changed")
    try:
        both = pin.check(kept, did=did, unsent=not_sent)
    except TypeError:
        both = ""
    check(bool(both) and not_sent not in both and did in both,
          "it is never said beside a change the add-in reported - `did` wins")
    for name, call in (("revit_preview_move", "reply, unsent="),
                       ("_dashboard_colour", "views, unsent=")):
        start = server_text.find("\ndef %s(" % name)
        body = server_text[start:server_text.find("\ndef ", start + 1)] if start >= 0 else ""
        check("pinned.check(" in body and call in body,
              "%s hands the pin its own sentence for the change it has not sent" % name)
    body = server_text[server_text.find("\ndef revit_change("):]
    body = body[:body.find("\n@server.tool()")]
    check("pinned.check(reply, did=reported_elsewhere(capability, reply))" in body,
          "revit_change hands the pin what the add-in reported - read as text, because "
          "CI cannot import the server")
    reads = [name for name in ("revit_read", "revit_levels", "revit_views")
             if "did=" in server_text[server_text.find("\ndef %s(" % name):][:
                 server_text[server_text.find("\ndef %s(" % name):].find("\n@server.tool()")]]
    check(not reads, "and the read tools hand it nothing: theirs is the pin's own "
          "sentence - %s" % (reads or "none does"))

    # --- D-157: REVIT'S UNDO SENT IN ANOTHER MODEL IS SAID TO HAVE BEEN SENT ---
    print()
    print("After revit_undo_last, the refusal says Undo WAS sent, and where (D-157)")
    undone = getattr(WRITE, "undo_sent_elsewhere", None)
    check(undone is not None, "heron_write has revit_undo_last's own sentence")
    posted = {"document": "Annexe", "documentPath": r"C:\jobs\Annexe.rvt",
              "projectKey": READ_REPLY.get("projectKey"), "sent": True,
              "undoing": "rename-views"}
    did = undone(posted) if undone is not None else "Nothing has been sent to Revit."
    check("Revit's Undo WAS SENT" in did and "Annexe" in did and "'rename-views'" in did
          and "Ctrl+Y" in did and "Nothing has been sent" not in did,
          "it says Undo was sent, in which model, for which job the add-in named, and "
          "how to put it back: %s" % did[:160])
    pin = DocumentPin()
    pin.check(dict(READ_REPLY, documentPath=r"C:\jobs\Tower.rvt"))
    try:
        after = pin.check(posted, did=did)
    except TypeError:
        after = pin.check(posted)
    check(after is not None and "Revit's Undo WAS SENT" in after
          and "Nothing has been sent to Revit" not in after
          and "will not change a model you did not point it at" not in after,
          "two models from ONE TEMPLATE share the Project Information id, and are still "
          "told apart by path - the refusal carries that sentence, and no promise that "
          "nothing was changed")
    body = server_text[server_text.find("\ndef revit_undo_last("):]
    body = body[:body.find("\n@server.tool()")]
    check("pinned.check(reply, did=undo_sent_elsewhere(reply))" in body
          and "_aim_at_pin(args)" in body and "if not pinned.is_pinned:" in body,
          "revit_undo_last hands the pin that sentence, names the pinned model as "
          "revit_change does, and refuses a chat with no pin - read as text")
    line = getattr(WRITE, "undo_line", None)
    check(line is not None, "heron_write has the kept reply's undo line")
    if line is not None:
        check("revit_undo_last" in (line({"undoState": "onTop"}) or "")
              and "Nothing to take back" in (line({"undoState": "nothing"}) or "")
              and "cannot take this back itself" in (line({"undoState": "unsure"}) or ""),
              "one line for each state the add-in's guard can hold after a keep")
        why = line({"undoState": "unsure", "undoWhy": "an Undo Heron sent earlier has not "
                    "been seen to run; it may still run and take this change"}) or ""
        check("an Undo Heron sent earlier has not been seen to run" in why
              and "missed something" not in why and "\n" not in why,
              "an unsure state says the add-in's own reason when it gives one - an Undo "
              "still outstanding is said as that")
        check(line({}) is None and line({"undoState": "something new"}) is None
              and line(None) is None,
              "and none for a reply that names no state, or one this side does not know - "
              "nothing is guessed")

    print()
    print("Undo is offered only for a run the reply shows on Revit's undo list")
    sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
    import heron_bridge_client as CLIENT
    shown = getattr(CLIENT, "on_undo_list", None)
    check(shown is not None, "the client reads that off a reply at all")
    if shown is not None:
        counted = {"events": 1, "unreadable": 0, "witnessed": True, "total": 2}
        for what, reply, out, wants in (
                ("the guard has it on top", {"undoState": "onTop"}, False, True),
                ("Revit counted a change in it", {"changes": counted}, False, True),
                ("Revit counted none", {"changes": dict(counted, total=0)}, False, False),
                ("the guard counted nothing", {"undoState": "nothing", "changes": counted},
                 False, False),
                ("no change event reached Heron",
                 {"changes": dict(counted, witnessed=False, events=0, total=0)}, False, False),
                ("a change event Heron could not read",
                 {"changes": dict(counted, witnessed=False, unreadable=1, total=0)}, False, True),
                ("no change report", {"ok": True}, False, False),
                ("discarded", {"verdictKind": "discarded", "changes": counted}, False, False),
                ("run outside the model", {"ranOutsideTheModel": True, "changes": counted},
                 False, False),
                ("a sync that counted changes", {"changes": counted}, True, False),
                ("an export the guard has on top", {"undoState": "onTop"}, True, True),
                ("no reply", None, False, False)):
            check(shown(reply, out) is wants, "%s: %s" % (what, "shown" if wants else "not shown"))

    print()
    print("A fragment reply cannot smuggle a write into a differently-named model")
    pin = DocumentPin()
    pin.check(READ_REPLY)
    check(pin.check({"document": "Annexe", "ran": "move-elements"}) is not None,
          "no key on the reply, but the titles disagree -> refused on the best "
          "evidence there is, rather than waved through")

    # --- 5b-324: TWO MODELS FROM ONE TEMPLATE ARE TWO PROJECTS -------------
    print()
    print("Two models made from one template are two projects (5b-324)")
    print("  Measured 2026-10-06: 'Heron loads test', a new project from the")
    print("  default template, reported the SAME Project Information id as the")
    print("  Project2 whose loads answers were kept on 2026-10-05 - so its loads")
    print("  run asked nothing and used Project2's weather, set points, Office")
    print("  profile and an element id from Project2.")

    first, second = DocumentPin(), DocumentPin()
    first.check(LOADS_TEST)
    second.check(PROJECT2)
    check(first.project_key is not None and second.project_key is not None
          and first.project_key != second.project_key,
          "two models made from the same template name two DIFFERENT stores "
          "(%r, %r) - the Project Information id they share is the "
          "template's, not theirs" % (first.project_key, second.project_key))
    check(first.project_key == LOADS_TEST["creationGuid"],
          "and the store is named after the model's own id, "
          "Document.CreationGUID, which the add-in sends as creationGuid")

    pin = DocumentPin()
    pin.check(LOADS_TEST)
    other = pin.check(PROJECT2)
    check(other is not None,
          "a chat pinned to one of them REFUSES a reply from the other - the "
          "shared id used to decide that they were the same model")
    check(pin.title == "Heron loads test",
          "and the pin still names the model it was pointed at - it used to "
          "take the other model's name, so the next aimed write went there")
    check(pin.project_key == LOADS_TEST["creationGuid"],
          "and its store stays this model's")

    check(getattr(pin, "project_information_id", None) == TEMPLATE_UID,
          "the shared id is still known, by its own name: the add-in's "
          "expectProject guard compares it, and answers kept under it before "
          "this change are found by it - never used by it")

    old = DocumentPin()
    old.check({"document": "PIPE", "documentPath": r"C:\x\PIPE.rvt",
               "projectKey": TEMPLATE_UID})
    check(old.is_pinned and old.project_key is None,
          "a reply that carries ONLY the shared id - Revit 2020 to 2023, which "
          "have no CreationGUID, or an add-in older than this change - names "
          "no store at all, rather than the store every template-born "
          "project shares")

    print()
    print("The model's own id follows it through Save As")
    pin = DocumentPin()
    pin.check(LOADS_TEST)
    saved_as = dict(LOADS_TEST, document="Heron loads test v2",
                    documentPath=r"C:\Users\x\Desktop\test\Heron loads test v2.rvt")
    check(pin.check(saved_as) is None,
          "the same model saved under a new name is not refused - its "
          "CreationGUID did not change")
    check(pin.project_key == LOADS_TEST["creationGuid"],
          "and its answers stay where they were kept")

    # --- Q-69: A SAVE AS THIS RUN DID MOVES THE PIN, DELIBERATELY -----------
    # The owner's answer of 2026-11-16 (Shape 2): the add-in saves the model a
    # change was kept in, after the group closes, and a Save As goes only to a
    # path the modeller typed. On Revit 2020 to 2023 - no CreationGUID - and
    # for every family, a never-saved model is pinned by its TITLE alone, so
    # the new name would read as another model. The reply's own identity is
    # the model as the change was made (the add-in builds it before the save),
    # and its `save` block says what the save did; the pin follows ONLY that.
    print()
    print("A Save As this run did of the pinned model moves the pin (Q-69)")
    follow = getattr(DocumentPin, "follow_save_as", None)
    check(follow is not None, "DocumentPin has a way to follow a Save As at all")
    if follow is None:
        follow = lambda pin, reply: None     # so the checks below RUN and FAIL
    unsaved_2020 = {"document": "Project1", "documentPath": None,
                    "projectKey": UID}
    after = {"document": "Shell A", "documentPath": r"C:\jobs\Shell A.rvt"}
    saved_as = dict(unsaved_2020, save=dict(after, asked=True, kind="saveAs",
                                            done=True))
    pin = DocumentPin()
    pin.check(unsaved_2020)
    check(pin.check(saved_as) is None,
          "the reply of the run that did the Save As is not refused - it names "
          "the model as the change was made, before its save")
    check(follow(pin, saved_as) == "Shell A",
          "and the pin follows the Save As, to the new title")
    check(pin.document_path == r"C:\jobs\Shell A.rvt",
          "and to the file the modeller gave, which the next request is aimed at")
    check(pin.project_information_id == UID,
          "keeping the Project Information id the add-in's guard compares - a "
          "Save As does not change it")
    check(pin.check({"document": "Shell A", "documentPath": r"C:\jobs\Shell A.rvt",
                     "projectKey": UID}) is None,
          "so the next reply, under the new name, is the same model - on a "
          "release with no CreationGUID, where the title was all the pin had")
    check(pin.check({"document": "Project1", "projectKey": UID}) is not None,
          "while a model still called Project1 is now a different one")

    for label, reply in (
            ("a Save, not a Save As", dict(unsaved_2020, save=dict(
                after, asked=True, kind="save", done=True))),
            ("a Save As that was NOT done - a Discard, a preview",
             dict(unsaved_2020, save=dict(after, asked=True, kind="saveAs",
                                          done=False))),
            ("no save at all", dict(unsaved_2020)),
            ("a Save As with no new path on it", dict(unsaved_2020, save={
                "asked": True, "kind": "saveAs", "done": True,
                "document": "Shell A"}))):
        pin = DocumentPin()
        pin.check(unsaved_2020)
        check(follow(pin, reply) is None and pin.title == "Project1",
              "the pin does NOT move for %s" % label)

    pin = DocumentPin()
    pin.check({"document": "Tower", "documentPath": r"C:\a\Tower.rvt"})
    other = {"document": "Annexe", "documentPath": None,
             "save": dict(after, asked=True, kind="saveAs", done=True)}
    check(follow(pin, other) is None and pin.title == "Tower",
          "nor for a Save As of ANOTHER model - the reply has to name the "
          "pinned one before the pin may follow its new name")

    pin = DocumentPin()
    check(follow(pin, saved_as) is None and not pin.is_pinned,
          "and a pin that holds nothing yet is not set by the save block - "
          "check() pins on first sight, from the reply's own identity")

    pin = DocumentPin()
    pin.check(LOADS_TEST)
    moved = dict(LOADS_TEST, save={"asked": True, "kind": "saveAs", "done": True,
                                   "document": "Heron loads test v3",
                                   "documentPath": r"C:\jobs\Heron loads test v3.rvt",
                                   "creationGuid": LOADS_TEST["creationGuid"]})
    check(follow(pin, moved) == "Heron loads test v3"
          and pin.project_key == LOADS_TEST["creationGuid"],
          "on Revit 2024 and later it follows too, and the model's own id - and "
          "the knowledge kept under it - stays")

    print()
    print("A title match still never names a store")
    pin = DocumentPin()
    pin.check(FRAGMENT_REPLY)
    pin.check(READ_REPLY)
    check(pin.project_key is None,
          "a pin set on a title alone learns no model id from a reply that "
          "merely shares the title")

    print()
    print("A DIFFERENT Project Information id still proves a different model")
    print("  The same id proves nothing - two models from one template share it -")
    print("  but two different ones cannot be one model. Found by the review of")
    print("  this change: dropping the id from the comparison let a reply with no")
    print("  path and another model's id through on the title alone.")
    pin = DocumentPin()
    pin.check({"document": "Tower", "documentPath": r"C:\a\Tower.rvt",
               "projectKey": "PI-A"})
    check(pin.check({"document": "Tower", "projectKey": "PI-B"}) is not None,
          "a reply with another Project Information id is refused, even when "
          "the title matches and there is no path to compare")
    check(pin.check({"document": "Tower", "projectKey": "PI-A"}) is None,
          "while the same id and the same title still pass")
    pin = DocumentPin()
    pin.check({"document": "Annexe", "projectKey": "PI-A"})
    check(pin.check({"document": "Annexe", "projectKey": "PI-B",
                     "creationGuid": MODEL}) is not None,
          "and it is refused when the replies share nothing else at all")

    # --- THE C# HALF, as far as it can be checked from here ----------------
    print()
    print("The add-in sends the identity on the fragment reply too")
    fragment = io.open(os.path.join(ROOT, "revit", "Heron.Revit.Addin",
                                    "RevitFragment.cs"), encoding="utf-8").read()
    check('Json.Str("projectKey", projectKey)' in fragment,
          "RevitFragment.Report puts projectKey on the wire - the server had "
          "no way to obtain one from a fragment run before this")
    check('Json.Str("documentPath"' in fragment,
          "and documentPath, so a saved model degrades no further than a path")
    check("RevitOperations.ProjectKey(target)" in fragment,
          "using the SAME key every other op sends, not a second definition "
          "of identity that could drift from it")
    check('Json.Str("creationGuid", creationGuid)' in fragment
          and "RevitOperations.CreationGuid(target)" in fragment,
          "and the model's own id beside it, from the one helper every op "
          "uses (5b-324)")

    # EVERY REPLY THAT CARRIES THE SHARED ID CARRIES THE MODEL'S OWN ID TOO.
    # The pin learns its store key from whichever reply arrives first, so one
    # operation that forgot would leave a chat that started there with no
    # store at all - the gap row 5b-324's fix must not open.
    addin = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
    for name in sorted(os.listdir(addin)):
        if not name.endswith(".cs"):
            continue
        text = io.open(os.path.join(addin, name), encoding="utf-8").read()
        shared = text.count('Json.Str("projectKey"')
        if not shared:
            continue
        own = text.count('Json.Str("creationGuid"')
        check(own == shared,
              "%s sends the model's own id beside the shared one in every "
              "reply (%d shared, %d own)" % (name, shared, own))
    operations = io.open(os.path.join(addin, "RevitOperations.cs"),
                         encoding="utf-8").read()
    check('GetProperty("CreationGUID")' in operations,
          "CreationGuid reads Document.CreationGUID by reflection - it "
          "arrived at Revit 2024, so a direct call would not compile for "
          "2020 to 2023 (the revit-version-support skill's table)")

    readers_send_the_path()

    # ---------------------------------------------------------------
    print()
    print("E11 failed in front of Revit, so the write is now AIMED, not guarded")
    print("  ProjectKey is ProjectInformation.UniqueId, which comes from the")
    print("  TEMPLATE. Two blank projects and an unrelated PIPE.rvt in another")
    print("  Revit release all reported 8764c510-...-0000c160, so the guard")
    print("  compared two equal strings and let CREATE_LEVEL run in Project2 -")
    print("  the model the chat was NOT pointed at. Measured 2026-09-15.")

    pin = DocumentPin()
    pin.check({"document": "Project1", "documentPath": r"C:\jobs\Project1.rvt",
               "projectKey": UID})
    check(pin.document_path == r"C:\jobs\Project1.rvt",
          "the pin exposes the PATH, which is the identity that tells two open "
          "models apart when they share a name - project keys cannot, and that "
          "is what E11 proved")

    unsaved = DocumentPin()
    unsaved.check({"document": "Project1", "projectKey": UID})
    check(unsaved.document_path is None,
          "and it is None for an UNSAVED model, so the title is what travels - "
          "which is why the add-in has to refuse an ambiguous title rather "
          "than pick one")

    server = TOOLS.server_text()
    check('args["document"] = pinned.title' in server,
          "revit_change AIMS the write at the pinned model by name instead of "
          "letting the add-in fall back to whatever is in front. That inverts "
          "the question from 'did the user move?' - which needs a key that "
          "works - to 'which model was I told to work on?', which needs none")
    check('args["documentPath"] = pinned.document_path' in server,
          "and sends the path too, strongest first")
    check("if pinned.title:" in server,
          "and sends NOTHING before a pin exists - the first request has no "
          "model to aim at and is what obtains the pin")

    check('Json.ReadString(request, "documentPath")' in fragment,
          "the add-in reads the path")
    check('Json.Error("ambiguous_document"' in fragment,
          "and REFUSES when two open models share the name, instead of letting "
          "the last one round the loop win silently - which is the worst "
          "answer available on a path about to commit a transaction, because "
          "it is indistinguishable from a correct one and depends on the order "
          "Revit hands its documents back")
    check(fragment.index('Json.ReadString(request, "documentPath")')
          < fragment.index("new TransactionGroup"),
          "and resolves the target before the transaction group opens, like "
          "the guard beside it")

    # THE GUARD MUST BE SENT THE ID THE ADD-IN COMPARES (5b-324). The add-in
    # compares RevitOperations.ProjectKey, the shared id; `pinned.project_key`
    # is the model's own id now, and sent there it would refuse every request
    # as `wrong_document`. Checked as an ABSENCE, because a presence check
    # passes while one site of four has gone back.
    check('"expectProject": pinned.project_key' not in server
          and 'args["expectProject"] = pinned.project_key' not in server,
          "no request sends the model's own id where the add-in compares the "
          "shared one")

    # EVERY ANSWER THAT READS A PROJECT'S KEPT ANSWERS ASKS ABOUT THE SHARED
    # ID'S FIRST (5b-324) - the sprinkler layout arrived in #418 while this
    # change was open, reading the project's fire standards too.
    for tool in ("revit_building_loads", "revit_sprinkler_hydraulics",
                 "revit_sprinkler_layout", "heron_hvac", "heron_fire",
                 "heron_standards", "heron_research"):
        start = server.find("def %s(" % tool)
        end = server.find("@server.tool()", start)
        body = server[start:end] if start >= 0 else ""
        check("_with_project_note(" in body,
              "%s puts the earlier-answers question at the top of its answer" % tool)

    print()
    if FAILURES:
        print("FAILED")
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1

    print("PASSED - one model answers as one model, and a second one is "
          "still refused.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
