#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   4
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A list is read from the model this chat is pinned to, not the one in front.

    python tests/test_pinned_reads.py

FRAGMENT-ISSUES row 5b-2389, issue #2297. The list readers and Select by
Category did not name the chat's model, so the add-in took the model in front.
The answer was refused afterwards (row 5b-2377), which left the modeller to
bring the model forward by hand - and Select by Category had by then made its
selection in the other file.

THE SERVER'S OWN TOOLS ARE RUN HERE, against a made-up Revit with two files of
one name open: one that knows the names a request carries, as the add-in does
now, and one that does not, as version 0.5.0. No MCP SDK is needed - without
one, a stand-in takes the tools' names, as in test_inventory_reads.py.

THE ADD-IN'S SIDE IS READ AS TEXT. The rule it follows is run without Revit by
tests/Heron.Picture.TestHost (test_picture_fit.py) and over the real pipe by
tests/test_bridge_roundtrip.py. Whether Revit then answers right is a PC's to
say: NEEDS-CHECKING Group UE.

AND WHAT ACTS IN THE MODEL IN FRONT, since row 5b-2395: isolate, hide, reset and
the preview of a move sent only an id every model of one template shares, or
nothing, so they acted in the other file and the chat refused afterwards.
"""

import io
import os
import re
import sys
import tempfile
import types

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
for part in (("mcp", "server"), ("mcp", "client"), ("brain",), ("tests", "support")):
    sys.path.insert(0, os.path.join(ROOT, *part))
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real trail.
scratch_audit.plant()

FAILURES = []


def check(ok, what):
    print("  %s  %s" % ("PASS" if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)


# ----------------------------------------------------- the server's own side

MINE = {"document": "Tower", "documentPath": r"C:\jobs\Tower.rvt",
        "projectKey": "template-id", "creationGuid": None}
OTHER = dict(MINE, documentPath=r"C:\backup\Tower.rvt")

# Every tool that reads the pinned model through one fixed operation, with what
# a caller gives it and what its reply must hold to be printed.
READERS = (
    ("revit_phases", "list_phases", ()), ("revit_levels", "list_levels", ()),
    ("revit_worksets", "list_worksets", ()), ("revit_views", "list_views", ()),
    ("revit_sheets", "list_sheets", ()), ("revit_rooms", "list_rooms", ()),
    ("revit_schedules", "list_schedules", ()), ("revit_families", "list_families", ()),
    ("revit_export_check", "check_export", ()), ("revit_imports", "list_imports", ()),
    ("revit_annotation", "list_annotation", ()), ("revit_systems", "list_systems", ()),
    ("revit_parameters", "read_parameters", ("ducts",)), ("revit_groups", "list_groups", ()),
    ("revit_links", "list_links", ()))


# The operations that act in the view or on the elements in front, with the tool
# and the values that send each.
ACTORS = (("revit_isolate_temporary", "isolate_temporary", ("", "ducts")),
          ("revit_isolate_temporary", "hide_temporary", ("", "ducts", "hide")),
          ("revit_reset_temporary", "reset_temporary", ()),
          ("revit_preview_move", "preview_move", ("ducts", "200")))
ACTS = tuple(one[1] for one in ACTORS)


class Revit(object):
    """Two open files called Tower: the chat's own, and OTHER in front.

    KNOWS says whether this add-in reads the names a request carries. One that
    does not is version 0.5.0: it answers from the model in front whatever it
    is sent."""

    revit_version, pid = "2024", 1

    def __init__(self, knows, front=OTHER, opened=(MINE, OTHER)):
        self.knows, self.front, self.opened = knows, front, opened
        self.asked, self.selected_in, self.acted_in = [], None, None

    def request(self, op, op_args=None, **_named):
        args = dict(op_args or {})
        self.asked.append((op, args))
        model = self.front
        if self.knows and args.get("document"):
            named = [one for one in self.opened
                     if one.get("documentPath") == args.get("documentPath")]
            if not named:
                return {"ok": False, "error": "no_such_document",
                        "message": "No open model saved at \"%s\"." % args.get("documentPath")}
            model = named[0]
        if op == "select_by_category":
            if model is not self.front:
                return {"ok": False, "error": "document_not_in_front",
                        "message": "NOTHING was selected. Bring it to the front."}
            self.selected_in = model["documentPath"]
        if op in ACTS:
            if model is not self.front:
                return {"ok": False, "error": "document_not_in_front",
                        "message": "NOTHING was %s. Bring it to the front." % op}
            self.acted_in = model["documentPath"]
            return dict(model, ok=True, isolated=2, isolatedBy="category", categories="Ducts",
                        view="Level 1", reset=True, said="It is off.", approvalToken="yes-1",
                        willMove=2, willSkip=0, category="ducts", expiresInSeconds=120)
        front = model is self.front
        return dict(model, ok=True, selected=2, category="Ducts",
                    activeView="Level 1" if front or not self.knows else None,
                    viewCount=3, wasActiveDocument=front,
                    phases=[{"name": "Existing"}, {"name": "New"}], schedules=[{"name": "Doors"}])

    def close(self):
        pass


class StandInServer(object):
    """Takes the tools' names and hands each function back as it is."""

    def __init__(self, *_args, **_named):
        pass

    def tool(self, *_args, **_named):
        return lambda function: function

    prompt = resource = tool


def the_server():
    try:
        import mcp.server                                       # noqa: F401
    except ImportError:
        sdk = types.ModuleType("mcp.server.mcpserver")
        sdk.MCPServer, sdk.Context, sdk.Image = StandInServer, object, object
        for name in ("mcp", "mcp.server"):
            sys.modules[name] = types.ModuleType(name)
            sys.modules[name].__path__ = []
        sys.modules[sdk.__name__] = sdk
        # AND WHAT COMES WITH IT: anyio, which only sends progress to a host, and
        # pydantic, which only words a slash command. There is no host here.
        for name in ("anyio", "anyio.from_thread", "pydantic"):
            sys.modules[name] = types.ModuleType(name)
        sys.modules["anyio"].from_thread = sys.modules["anyio.from_thread"]
        sys.modules["pydantic"].Field = lambda *_args, **_named: None
    import heron_mcp_server
    return heron_mcp_server


def named(args):
    return args.get("document"), args.get("documentPath")


def the_tools(server):
    import heron_inventory
    import heron_tools

    def door(name):
        return getattr(server, name, None) or getattr(heron_inventory, name)

    def ask(revit, tool, *given):
        server.binding.resolve = lambda: revit
        return door(tool)(*given)

    def pin(model=MINE):
        server.pinned.forget()
        if model is not None:
            server.pinned.check(dict(model))

    print("\n1. every list says which model it is about")
    mine = (MINE["document"], MINE["documentPath"])
    unaimed, moved, unpinned, unread, old = [], [], [], [], []
    for tool, op, given in READERS:
        pin()
        revit = Revit(True)
        said = ask(revit, tool, *given)
        if revit.asked[0][0] != op or named(revit.asked[0][1]) != mine:
            unaimed.append(tool)
        if "not the model" in said or "NOTHING" in said or "Tower (Revit 2024" not in said:
            unread.append("%s: %s" % (tool, said[:90]))
        if server.pinned.document_path != MINE["documentPath"]:
            moved.append(tool)

        # A CHAT WITH NO PIN YET: nothing is named, and the first answer pins.
        pin(None)
        revit = Revit(True)
        ask(revit, tool, *given)
        if (named(revit.asked[0][1]) != (None, None) or revit.asked[0][1].get("expectProject")
                or server.pinned.document_path != OTHER["documentPath"]):
            unpinned.append(tool)

        # AN ADD-IN OF 0.5.0 reads the front: its answer is refused, as before.
        pin()
        said = ask(Revit(False), tool, *given)
        if "Tower (Revit 2024" in said or server.pinned.document_path != MINE["documentPath"]:
            old.append("%s: %s" % (tool, said[:90]))
        # And it answers as before when the chat's model is the one in front.
        said = ask(Revit(False, front=MINE), tool, *given)
        if "Tower (Revit 2024" not in said:
            old.append("%s, in front: %s" % (tool, said[:90]))
    check(not unaimed, "each of the %d reads names the pinned model's title and file - not: %s"
          % (len(READERS), ", ".join(unaimed) or "none"))
    check(not unread, "and with another file in front, each answer is shown - not: %s"
          % ("; ".join(unread[:3]) or "none"))
    check(not moved, "the pin stays on the chat's own model - not: %s"
          % (", ".join(moved) or "none"))
    check(not unpinned, "with no pin yet nothing is named, and the first answer pins - not: %s"
          % (", ".join(unpinned) or "none"))
    check(not old, "an add-in of 0.5.0 answers when that model is in front, and is refused when "
                   "it is not, as before - not: %s" % ("; ".join(old[:3]) or "none"))

    print("\n2. a selection is made in the chat's own model, or not at all")
    pin()
    revit = Revit(True)
    said = ask(revit, "revit_select_by_category", "ducts")
    check(revit.selected_in is None and "NOTHING was selected" in said,
          "with another file in front nothing is selected, and that is what is said "
          "(selected in %r; %s)" % (revit.selected_in, said[:80]))
    revit = Revit(True, front=MINE)
    ask(revit, "revit_select_by_category", "ducts")
    check(revit.selected_in == MINE["documentPath"]
          and revit.asked[0][1].get("category") == "ducts",
          "with the chat's own model in front it is selected there")
    pin(None)
    revit = Revit(True)
    ask(revit, "revit_select_by_category", "ducts")
    check(revit.selected_in == OTHER["documentPath"]
          and server.pinned.document_path == OTHER["documentPath"],
          "with no pin yet it is selected in the model in front, which is then the pin")
    pin()
    revit = Revit(False)
    said = ask(revit, "revit_select_by_category", "ducts")
    check(revit.selected_in == OTHER["documentPath"] and said.startswith("Heron SELECTED"),
          "an add-in of 0.5.0 selects first, and the chat still says so")

    print("\n2b. isolate, hide, reset and the preview of a move are made in it, or not at all")
    late, front, pinless, old, closed = [], [], [], [], []
    for tool, op, given in ACTORS:
        pin()
        server.approval.clear()
        revit = Revit(True)
        said = ask(revit, tool, *given)
        if (revit.asked[0][0] != op or named(revit.asked[0][1]) != mine or len(revit.asked) != 1
                or revit.acted_in is not None or ("NOTHING was %s" % op) not in said
                or server.approval.take()[0] is not None):
            late.append("%s: %s" % (op, said[:70]))
        revit = Revit(True, front=MINE)
        said = ask(revit, tool, *given)
        waiting = server.approval.take()[0]
        if (revit.acted_in != MINE["documentPath"] or "Tower" not in said
                or waiting != ("yes-1" if op == "preview_move" else None)):
            front.append("%s: %s" % (op, said[:70]))
        pin(None)
        revit = Revit(True)
        ask(revit, tool, *given)
        if (named(revit.asked[0][1]) != (None, None) or revit.asked[0][1].get("expectProject")
                or revit.acted_in != OTHER["documentPath"]
                or server.pinned.document_path != OTHER["documentPath"]):
            pinless.append(op)
        # AN ADD-IN OF 0.5.0 acts first. The chat says so, as before, and leaves
        # no move to approve.
        pin()
        server.approval.clear()
        revit = Revit(False)
        said = ask(revit, tool, *given)
        if (revit.acted_in != OTHER["documentPath"] or server.approval.take()[0] is not None
                or not any(word in said for word in ("before it could tell", "Reset the temporary",
                                                     "No move has been sent"))):
            old.append("%s: %s" % (op, said[:70]))
        # CLOSED, or saved by hand under a new name: refused, and asked once only.
        pin(dict(MINE, creationGuid="own-id"))
        revit = Revit(True, opened=(OTHER,))
        said = ask(revit, tool, *given)
        if len(revit.asked) != 1 or revit.acted_in is not None or "No open model" not in said:
            closed.append("%s: %s" % (op, said[:70]))
    server.approval.clear()
    check(not late, "with another file in front nothing is done there, and nothing waits for a yes - "
                    "not: %s" % ("; ".join(late) or "none"))
    check(not front, "with the chat's own model in front each is done as before - not: %s"
          % ("; ".join(front) or "none"))
    check(not pinless, "with no pin yet nothing is named and the model in front answers - not: %s"
          % (", ".join(pinless) or "none"))
    check(not old, "an add-in of 0.5.0 acts first, and the chat still says so - not: %s"
          % ("; ".join(old) or "none"))
    check(not closed, "the chat's model closed is refused, and never asked again - not: %s"
          % ("; ".join(closed) or "none"))

    print("\n3. a closed model is refused, and never answered from the one in front")
    pin()
    said = ask(Revit(True, opened=(OTHER,)), "revit_sheets")
    check("No open model saved at" in said and "Tower (Revit 2024" not in said,
          "the add-in's own refusal is what the modeller reads: %s" % said[:80])

    print("\n3b. saved by hand under a new name, a list still answers where the model has an id")
    # REVIT 2024 AND LATER: a project's own id goes with it through a Save As.
    own = dict(MINE, creationGuid="own-id")
    saved = dict(own, document="Tower R01", documentPath=r"C:\jobs\Tower R01.rvt")
    silent = []
    for tool, op, given in READERS:
        pin(own)
        revit = Revit(True, front=saved, opened=(saved,))
        said = ask(revit, tool, *given)
        if ("Tower R01 (Revit 2024" not in said or [one for one, _args in revit.asked] != [op, op]
                or named(revit.asked[0][1]) != mine or named(revit.asked[1][1]) != (None, None)
                or revit.asked[1][1].get("expectProject") != "template-id"):
            silent.append("%s: %s" % (tool, said[:80]))
    check(not silent, "each read is asked once more without the names, and shown - not: %s"
          % ("; ".join(silent[:3]) or "none"))

    def refused(what, pinned_to, front, asks, tool="revit_sheets", *given):
        pin(pinned_to)
        revit = Revit(True, front=front, opened=(front,))
        said = ask(revit, tool, *given)
        check("No open model" in said and "(Revit 2024" not in said and len(revit.asked) == asks
              and server.pinned.document_path == pinned_to["documentPath"],
              "%s: refused, naming the file that is not open, after %d request(s)" % (what, len(revit.asked)))

    refused("Revit 2020 to 2023, saved under a new name", MINE, dict(saved, creationGuid=None), 1)
    refused("Revit 2020 to 2023, another file of that name and template", MINE, OTHER, 1)
    # WHERE Revit gives no path, the title is all the pin could compare - so this
    # must not be left to it.
    unsaid = dict(OTHER)
    del unsaid["documentPath"]
    refused("the same, when Revit does not say that file's path", MINE, unsaid, 1)
    family = {"document": "Panel", "documentPath": r"C:\fam\Panel.rfa", "projectKey": None,
              "creationGuid": None}
    refused("another family of that name", family,
            dict(family, documentPath=r"C:\old\Panel.rfa"), 1)
    refused("Revit 2024, another project of that template in front", own,
            dict(OTHER, creationGuid="another-id"), 2)
    refused("Revit 2024, and a family in front whose path is not said", own,
            {"document": "Tower", "projectKey": None}, 2)

    pin(own)
    revit = Revit(True, front=saved, opened=(saved,))
    said = ask(revit, "revit_select_by_category", "ducts")
    check(len(revit.asked) == 1 and revit.selected_in is None and "No open model" in said,
          "a selection is refused after a Save As, and never asked again")

    class Refuses(Revit):
        def request(self, op, op_args=None, **_named):
            self.asked.append((op, dict(op_args or {})))
            return {"ok": False, "error": self.code, "message": "No: %s" % self.code}

    twice = []
    for word in ("revit_busy", "wrong_document", "ambiguous_document", "model_in_use"):
        pin(own)
        revit = Refuses(True)
        revit.code = word
        said = ask(revit, "revit_sheets")
        if len(revit.asked) != 1 or ("No: %s" % word) not in said:
            twice.append(word)
    check(not twice, "and no other refusal is asked twice - not: %s" % (", ".join(twice) or "none"))

    print("\n4. what needs the screen still asks about the screen")
    pin()
    revit = Revit(True)
    server.binding.resolve = lambda: revit
    names = server._schedule_names()
    check(names == ["Doors"] and named(revit.asked[0][1]) == mine,
          "the Spaces schedule is looked for in the pinned model")
    for name, reach in (("_load_settings", lambda: server._load_settings("filters")),
                        ("_dashboard_colour", None)):
        source = body(heron_tools.server_text(), "def %s(" % name)
        check('session.request("list_views")' in source and "pinned.check(" in source,
              "%s asks for the view in front, so its request names no model and the pin "
              "refuses another model's view" % name)
        if reach is not None:
            page = server._companion_module()
            page.SHOW_CHANGES, page.enabled = True, (lambda: True)
            revit = Revit(True)
            server.binding.resolve = lambda: revit
            said = reach()
            check(len(revit.asked) == 1 and named(revit.asked[0][1]) == (None, None)
                  and "Tower" in said[0],
                  "and run with another file in front it stops there: %s" % said[0][:70])
    said = ask(Revit(True), "revit_views")
    check("Active view" not in said and "not the one in front" in said,
          "revit_views says a model behind another has no view on the screen")
    said = ask(Revit(True), "revit_phases")
    check("The active view" not in said and "not the one in front" in said,
          "and so does revit_phases")
    said = ask(Revit(True, front=MINE), "revit_views")
    check("Active view" in said and "not the one in front" not in said,
          "in front, the active view is given as before")


def the_names(server):
    print("\n   what a request says of the model it is about (row 5b-2398)")

    def sent(model, door=None):
        server.pinned.forget()
        if model is not None:
            server.pinned.check(dict(model))
        if door is None:
            args = server._aim_at_pin({})
        else:
            revit = Revit(True)
            server.binding.resolve = lambda: revit
            door("this")
            args = revit.asked[0][1]
        return dict((key, args[key]) for key in ("document", "documentPath", "creationGuid")
                    if key in args)

    draft = {"document": "Tower", "documentPath": None, "projectKey": "T"}
    for what, door in (("a request", None), ("revit_release", server.revit_release)):
        check(sent(dict(draft, creationGuid="A1"), door)
              == {"document": "Tower", "documentPath": "", "creationGuid": "A1"},
              "%s says its model has no file, and gives its id" % what)
        check(sent(draft, door) == {"document": "Tower", "documentPath": ""},
              "%s says it on Revit 2020 to 2023 too, where there is no id" % what)
        check(sent(dict(draft, documentPath="C:/a/Tower.rvt", creationGuid="A1"), door)
              == {"document": "Tower", "documentPath": "C:/a/Tower.rvt", "creationGuid": "A1"},
              "%s names a saved model by its file and its id" % what)
        check(sent({"document": "Tower", "projectKey": "T"}, door) == {"document": "Tower"},
              "%s says nothing of a file it was not told about" % what)
    check(sent(None) == {}, "and a chat with no model yet names none")


# ----------------------------------------------------- the add-in, as text

FILES = ("Sheets", "Views", "Levels", "Rooms", "Schedules", "Systems", "Parameters", "Families",
         "Groups", "Links", "Worksets", "Phases", "Annotation", "Imports", "Export")


def read(path):
    try:
        with io.open(path, encoding="utf-8") as handle:
            return handle.read().replace("\r\n", "\n")
    except (IOError, OSError):
        return ""


def code(name):
    """An add-in file without its comments."""
    return re.sub(r"//[^\n]*", "", read(os.path.join(ADDIN, name)))


def body(text, start):
    """From START to the next thing at its own indentation, near enough."""
    at = text.find(start)
    if at < 0:
        return ""
    indent = " " * (at - text.rfind("\n", 0, at) - 1)
    end = re.compile(r"\n%s(?=[^\s){}])|\n%s}" % (indent, indent)).search(text, at + len(start))
    return text[at:end.start() if end else len(text)]


def the_addin():
    print("\n5. the add-in finds that model once, for all of them")
    operations = code("RevitOperations.cs")
    stray, unrouted = [], []
    for name in FILES:
        text = code("Revit%s.cs" % name)
        if (text.count("RevitPinnedModel.ToRead(app, request, out refusal)") != 1
                or re.search(r"\.ActiveDocument|ActiveUIDocument|\.ActiveView\b", text)):
            stray.append(name)
        if re.search(r"return Revit%s\.(List|Read|Check)\(app,[^;]*\brequest\);" % name,
                     operations) is None:
            unrouted.append(name)
    check(not stray, "every reader takes its model from RevitPinnedModel and none asks for the "
                     "one in front - not: %s" % (", ".join(stray) or "none"))
    check(not unrouted, "and is handed the request that names it - not: %s"
          % (", ".join(unrouted) or "none"))

    # THREE PLACES FIND A MODEL BY NAME: the rule, a tool's run and the hold.
    # Each leaves out a model that is not the one named (row 5b-2398).
    for where, text in (("RevitFragment.Run", code("RevitFragment.cs")),
                        ("HoldTarget", body(operations, "internal static Document HoldTarget("))):
        looks = text[text.find("foreach (Document candidate in app.Application.Documents)"):][:4500]
        check('Json.ReadString(request, "creationGuid")' in text
              and "HeronPicture.OtherModel(wantedId, " in looks
              and "HeronPicture.HasAFileNow(wantedPath, wantedId, " in looks
              and looks.find("OtherModel(") < looks.find("arget = candidate" if "Fragment" in where
                                                         else "return candidate"),
              "%s takes no model with another id, nor a saved one for one with no file" % where)
    shared = code("RevitPinnedModel.cs")
    check('Json.ReadString(request, "creationGuid")' in shared
          and "RevitOperations.CreationGuid(" in shared,
          "and so does the shared rule, with the id of each open model")
    check("HeronPicture.Refusal(" in shared and "IsLinked" in shared
          and '"document"' in shared and '"documentPath"' in shared,
          "RevitPinnedModel asks HeronPicture's rule, and never takes a link for the model")
    check([name for name in sorted(os.listdir(ADDIN)) if name.endswith(".cs")
           and "HeronPicture.Pinned(" in code(name)] == []
          and "RevitPinnedModel.NotInFront(app, request, " in code("RevitCapture.cs"),
          "and the picture asks the same helper: one copy")

    # A CHAT OF THE LAST VERSION sends no names, only the project id - for
    # parameters, groups and a selection. That id must still be compared.
    reads = body(shared, "internal static Document ToRead(")
    other = body(shared, "internal static string OtherProject(")
    check("OtherProject(app, doc, request, " in reads and '"expectProject"' in other
          and "RevitOperations.ProjectKey(doc) == expected" in other
          and 'Json.Error("wrong_document"' in other,
          "a request that sends only the project id is still refused in another project")

    select = body(operations, "private static string SelectByCategory(")
    asked = select.find("RevitPinnedModel.NotInFront(app, request, ")
    check(0 <= asked < select.find("ResolveCategory(") < select.find("SetElementIds(")
          and "if (notInFront != null) return notInFront;" in select,
          "Select by Category refuses before a category is looked up and before the selection "
          "is touched")
    # ISOLATE, HIDE, RESET AND THE MOVE (row 5b-2395).
    temporary, write = code("RevitTemporaryView.cs"), code("RevitWrite.cs")
    active = body(temporary, "private static string ActiveView(")
    guard = active.find("RevitPinnedModel.NotInFront(app, request, ")
    check(0 <= guard < active.find("RevitPinnedModel.OtherProject(app, doc, request, ")
          < active.find("doc.ActiveView")
          and "HeronPicture.BehindView(" in active and "ProjectKey(doc) !=" not in active,
          "isolate, hide and reset refuse before the view is read, by the shared rule and no "
          "second copy")
    unasked = []
    for start, act in (("private static string Apply(", "Within("),
                       ("public static string Reset(", "Within(")):
        text = body(temporary, start)
        if not 0 <= text.find("ActiveView(app, request, ") < text.find(act):
            unasked.append(start)
    routed = [op for op in ("isolate_temporary", "hide_temporary", "reset_temporary")
              if re.search(r'case "%s":\s*return RevitTemporaryView\.\w+\(app,[^;]*\brequest\);' % op,
                           operations) is None]
    check(not unasked and not routed, "each of the three asks it first, with the request that names "
          "the model - not: %s" % (", ".join(unasked + routed) or "none"))
    preview = body(write, "private static string PreviewMove(")
    guard = preview.find('RevitPinnedModel.NotInFront(app, request, "moved", HeronPicture.BehindMove)')
    check(0 <= guard < preview.find("PinnedDocument(app, out doc)")
          < preview.find('RevitPinnedModel.OtherProject(app, doc, request, "moved")')
          < preview.find("ScopeOf(") < preview.find("_pending = preview"),
          "the preview of a move refuses before anything is counted or remembered")
    apply = body(write, "private static string ExecuteMove(")
    kept = apply.find("!SamePath(PathOf(doc), preview.DocumentPath)")
    twin = apply.find("RevitPinnedModel.NotInFront(app, previewed, ")
    check(re.search(r'previewed = Json\.Obj\(Json\.Str\("document", preview\.DocumentTitle\),\s*'
                    r'Json\.Str\("documentPath", preview\.DocumentPath\)\)', apply)
          and 0 <= kept < twin < apply.find("new TransactionGroup("),
          "and a yes is held to the model that was previewed, by its name too: two never saved have "
          "no file to tell them apart")
    check(not re.search(r"OpenAndActivateDocument|RequestViewChange|\.ActiveView\s*=",
                        select + shared + active + preview + apply),
          "and nothing here switches a window")

    said = [name for name in ("Views", "Levels", "Phases")
            if "RevitPinnedModel.ViewInFront(app, doc)" not in code("Revit%s.cs" % name)
            or 'Json.Bool("wasActiveDocument"' not in code("Revit%s.cs" % name)]
    view = body(shared, "internal static View ViewInFront(")
    check(not said and 0 <= view.find("if (!IsInFront(app, doc)) return null;")
          < view.find("doc.ActiveView"),
          "the three that name the active view give it for the model in front only - not: %s"
          % (", ".join(said) or "none"))
    check('case "document_not_in_front": return "Bring that model to the front first";'
          in code("RevitDispatcher.cs"),
          "and Revit's own banner says what to do, not that the model is not open")


def main():
    print("A list is read from the pinned model (row 5b-2389)")
    print("=" * 66)
    # NOTHING HERE MAY REACH A REVIT ON THIS PC, nor the owner's own records.
    home = tempfile.mkdtemp(prefix="heron-pinned-reads-")
    os.environ["HERON_KNOWLEDGE"] = home
    import live_revit_guard as GUARD
    import heron_bridge_client as bridge
    GUARD.Guard.around(bridge).install()
    bridge.DISCOVERY_DIR = os.path.join(home, "bridges")
    os.makedirs(bridge.DISCOVERY_DIR)
    server = the_server()
    the_tools(server)
    the_names(server)
    the_addin()
    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line[:200])
        return 1
    print("PASS    a list is about the chat's own model, whichever is in front")
    return 0


if __name__ == "__main__":
    sys.exit(main())
