#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   4
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Who owns what, which families are there and what is spare are counted right.

    python tests/test_inventory_reads.py

FRAGMENT-ISSUES row 5b-2344. Three answers of the add-in could mislead:

  worksets  ownership was read from the FIRST 250 elements, the oldest ones,
            so "nobody else owns anything" was said of a model whose newest
            work was all checked out;
  families  two families of one name in two categories were one row, and a
            type another type names - a stair's run, a duct type's elbow -
            was counted as used by nothing;
  phases    told the modeller that its code had never run in Revit, long
            after it had.

THE RULES ARE RUN, THE WIRING IS READ. HeronReadRules.cs names no Autodesk
type, so tests/Heron.Picture.TestHost builds it from source and runs it. That
RevitWorksets and RevitFamilies ask it, and keep every name the server reads,
is read as text: they call the Revit API and cannot run here. Whether Revit
then answers right is a PC's to say.

WHAT THE MODELLER SEES IS PRINTED BY THE SERVER, so the server's own tools are
run here with a made-up reply in Revit's place, and their text is read. That
needs no MCP SDK: where there is none, a stand-in takes the tools' names and
hands each function back as it is, so the same functions run either way. That
the SDK serves them is test_mcp_serves.py's to say.

Exit 3 when there is no .NET and the wiring passed. That is NOT a pass.
"""

import os
import re
import sys
import types

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import test_failure_note as NOTE                                # noqa: E402
import test_picture_fit as HOST                                 # noqa: E402

sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
SERVER = os.path.join(ROOT, "mcp", "server", "heron_inventory.py")
check = HOST.check


def source(name):
    return NOTE.read(os.path.join(ADDIN, name)) or ""


def read_by_server(tool):
    """The field names one tool of the server reads off a reply."""
    body = re.search(r"def %s\(.*?(?=\n@server\.tool|\ndef |\Z)" % tool, NOTE.read(SERVER) or "", re.S)
    return set(re.findall(r'(?:reply|one|row|owner|workset)(?:\.get\(|\[)"(\w+)"',
                          body.group(0) if body else ""))


class StandInServer(object):
    """The SDK's server class, as far as a tool file asks for one."""

    def __init__(self, *_args, **_named):
        pass

    def tool(self, *_args, **_named):
        return lambda function: function


def the_server():
    """The server's inventory tools, on the SDK or on the stand-in."""
    try:
        import mcp.server                                       # noqa: F401
    except ImportError:
        sdk = types.ModuleType("mcp.server.mcpserver")
        sdk.MCPServer, sdk.Context = StandInServer, object
        for name in ("mcp", "mcp.server"):
            sys.modules[name] = types.ModuleType(name)
            sys.modules[name].__path__ = []
        sys.modules[sdk.__name__] = sdk
        for name in ("heron_server_core", "heron_inventory"):
            sys.modules.pop(name, None)
    import heron_inventory
    return heron_inventory


def printed(tool, reply, *asked):
    """What the server's TOOL prints when Revit answers REPLY."""
    server = the_server()

    class Session(object):
        revit_version, pid = "2024", 1

        def request(self, *_args, **_named):
            return dict(reply, ok=True, document="Sample")

        def close(self):
            pass

    class Picture(object):
        """In the SDK's place, which this test may run without."""

        def __init__(self, **_named):
            pass

    kept = server.binding.resolve, server.pinned.check, server._Image
    server.binding.resolve, server.pinned.check = Session, lambda _reply: None
    server._Image = Picture
    try:
        out = getattr(server, tool)(*asked)
    finally:
        server.binding.resolve, server.pinned.check, server._Image = kept
    return " ".join(str(part) for part in out) if isinstance(out, list) else out


def said():
    """Read off the printed answer, not off the add-in's source."""
    print("\n5. what the modeller is shown")
    owners = {"workshared": True, "worksets": [], "placedElements": 5000,
              "ownershipSampled": 2000, "ownershipOf": 5000, "freeInSample": 2000}
    text = printed("revit_worksets", owners)
    check("this does not say nobody has anything checked out" in text and "3,000" in text,
          "nobody in a sample is not printed as nobody")
    check("last heard from the central model" in text, "and how fresh it is, is said")
    text = printed("revit_worksets", dict(owners, ownedByOthersInSample=7))
    check("does not say nobody" not in text, "not said when somebody does own something")
    text = printed("revit_worksets", dict(owners, ownershipNotKnownInSample=9))
    check("is known to own anything, and who owns 9 is not known, IN THE SAMPLE" in text
          and "Nobody else owns" not in text, "an owner that is not known is not nobody")
    text = printed("revit_worksets", dict(owners, ownershipSampled=5000))
    check("read for all 5,000" in text and "does not say nobody" not in text,
          "nor when every element was asked, which is no sample")

    rows = {"families": [{"name": "Basic Wall", "category": "Walls", "types": 3}],
            "typesNothingUses": 12, "typesOnlyOtherTypesUse": 4}
    text = printed("revit_families", rows)
    check("12 type(s) are placed nowhere and no other type names them" in text
          and "Purge Unused" in text, "a spare type is left to Purge Unused before it is deleted")
    check("4 more are placed nowhere but another type names them" in text
          and "may be placed nowhere itself" in text,
          "a type only another type names is counted apart, with what that does not say")
    old = dict(rows)
    del old["typesOnlyOtherTypesUse"]
    text = printed("revit_families", old)
    check("placed nowhere. Each" in text and "no other type" not in text,
          "an add-in older than this server is not made to say what it did not look at")

    note = "Crossing this region and not drawn: Grids 3, 4 and B."
    text = printed("revit_view_image", {"mode": "region", "png": "iVBORw0KGgo=", "view": "L1",
                                        "leftOut": "9 names no placed element in this model "
                                                   "and was skipped", "pictureNotes": note},
                   "L1", "", 1280, "5")
    check(note in text and "Left out of the region: 9 names" in text
          and "Left out of the region: Crossing" not in text,
          "a picture's notes are printed as they are, not under a heading that turns them round")


    region = {"mode": "region", "png": "iVBORw0KGgo=", "view": "L1"}
    text = printed("revit_view_image", region, "L1", "", 1280, "5")
    check("older than this server: a grid" in text,
          "an add-in that does not keep a picture to the region is said to be older")
    text = printed("revit_view_image", dict(region, keptToRegion=True), "L1", "", 1280, "5")
    check("older than this server: a grid" not in text, "and one that does is not")

    import heron_inventory as server
    png = (b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR" + (400).to_bytes(4, "big")
           + (280).to_bytes(4, "big"))
    plan = {"mode": "region", "viewType": "FloorPlan", "viewScale": 100, "cropActive": True,
            "annotationCropActive": False, "cropShape": "rectangle",
            "cropCornersMm": "12000,34000; 52000,34000; 52000,6000; 12000,6000"}
    check("MAY NOT HOLD" not in server._picture_to_model(plan, png)
          and "Model position" in server._picture_to_model(plan, png),
          "a clean region's places are given as before")
    check("IT MAY NOT HOLD for this picture: a linked model is drawn"
          in server._picture_to_model(dict(plan, placesUnsure="a linked model is drawn"), png),
          "and with a link drawn they are given with the warning")


def wiring():
    print("\n1. ownership is read all over the model, and the answer says how much of it")
    raw = source("RevitWorksets.cs")
    code = NOTE.code_only(raw)
    check(re.search(r"HeronReadRules\.Evenly\(placedIds\.Count,\s*OwnershipSample\)", code)
          is not None and "sampleIds.Count < OwnershipSample" not in code,
          "the places asked are spread over every element, not the first ones")
    check(re.search(r'Json\.Num\("ownershipSampled",\s*sampled\.Length\)', raw) is not None,
          "and the number given is the number asked")
    check("this does not say nobody has" in raw and "theirs == 0 && sampled < placed" in code,
          "nobody in the sample is said as that, never as nobody")

    print("\n2. a family is its category and its name, and a type another type names is not spare")
    raw = source("RevitFamilies.cs")
    code = NOTE.code_only(raw)
    check("HeronReadRules.FamilyKey(category, familyName)" in code
          and "families.TryGetValue(familyKey," in code and "families[familyKey] =" in code,
          "a row is one category's family")
    check("HeronReadRules.Unused(placed, named.Contains(type.UniqueId))" in code,
          "a type is unused only when nothing is placed and no type names it")
    named = NOTE.body_of(code, "static HashSet<string> NamedByOtherTypes(")
    check("type.Parameters" in named and "RoutingPreferenceManager" in named
          and "MEPPartId" in named,
          "a type is named in another's parameters or in its routing")
    check(named.count(".Exceptions.ApplicationException)") == 3,
          "and one Revit will not read costs that one, never the answer")

    print("\n3. nothing the server reads is gone")
    for tool, name in (("revit_worksets", "RevitWorksets.cs"),
                       ("revit_families", "RevitFamilies.cs"),
                       ("revit_groups", "RevitGroups.cs"),
                       ("revit_phases", "RevitPhases.cs")):
        wanted = read_by_server(tool)
        sent = set(re.findall(r'Json\.\w+\("(\w+)"', source(name)))
        # The fields that name the model come from one shared helper since row
        # 5b-2377, so they are read out of it - and only where it is used.
        if "RevitOperations.Identity(doc)" in NOTE.code_only(source(name)):
            sent |= set(re.findall(r'Json\.\w+\("(\w+)"', NOTE.body_of(
                source("RevitOperations.cs"), "static string Identity(")))
        # What every reply carries, written by the bridge and not by the file.
        lost = sorted(wanted - sent - {"ok", "error", "message", "code"})
        check(len(wanted) > 3 and not lost, "%s: all %d fields are still sent %s"
              % (tool, len(wanted), lost or ""))

    print("\n4. no answer says the code never ran in Revit")
    for name in ("RevitGroups.cs", "RevitWorksets.cs", "RevitFamilies.cs", "RevitPhases.cs"):
        raw = source(name)
        check(bool(raw) and "never run against Revit" not in raw
              and "= NEVER RUN =" not in raw,
              "%s says what has been run, and what has not" % name)


def main():
    wiring()
    said()
    host = HOST.rule()
    print()
    if HOST.FAILURES:
        print("FAILED  %d check(s)" % len(HOST.FAILURES))
        for line in HOST.FAILURES:
            print("  - %s" % line)
        return 1
    if host == HOST.COULD_NOT_RUN:
        print("COULD NOT RUN - the wiring passed and the rules were not run. Exit 3,")
        print("which is NOT a pass.")
        return HOST.COULD_NOT_RUN
    print("PASS    owners, families and types are counted over the whole model")
    return 0


if __name__ == "__main__":
    sys.exit(main())
