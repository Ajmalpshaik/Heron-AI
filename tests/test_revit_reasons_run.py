#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a card says when a member it reaches BY NAME is refused: Revit's reason, or
.NET's "Exception has been thrown by the target of an invocation".

    python tests/test_revit_reasons_run.py

WHY IT EXISTS - row 5b-2777, 2026-12-28. A member called by name wraps whatever Revit
throws, and the reason is one exception further in. Most cards either read it there or
never let that text out; three did let it out: LIST_REVISIONS, SET_RENDER_SETTINGS and
LINK_FILES.

HOW, AND WHAT IT CANNOT SAY
The lines that read by name are CUT OUT of each shipped fragment.cs, never copied here,
and run against members that refuse. Whether a real Revit ever refuses one of them is
not known: nobody has seen it.

A second tree may be named, to see it fail on older code:
    python tests/test_revit_reasons_run.py <folder>
"""

import io
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
REASON = "The numbering is locked"
WRAPPER = "thrown by the target of an invocation"

HARNESS = r"""
namespace HeronReasons.Stand
{
    using System;
    public class ElementId { public static readonly ElementId InvalidElementId = new ElementId(); }
    public class Element { public string Name = ""; }
    public class Document { public Element GetElement(ElementId id) { return null; } }
    public class Revision { public object NumberType { get { throw new InvalidOperationException("The numbering is locked"); } } }
    public class NumericRevisionSettings
    {
        public int MinimumDigits { get { throw new InvalidOperationException("The numbering is locked"); } }
        public int StartNumber = 1; public string Prefix = "", Suffix = "";
    }
    public class LightGroup
    {
        public object Id { get { return 7; } }
        public string Name { get { throw new InvalidOperationException("The numbering is locked"); } }
    }
    public class LinkOptions { public string Positioning { set { throw new InvalidOperationException("The numbering is locked"); } } }
}

namespace HeronReasons
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronReasons.Stand;

    public static class Program
    {
        private static List<string> Revisions(Document doc)
        {
#line 1 "list-revisions/fragment.cs"
%(revisions)s
#line default
            return new List<string> { numberingOf(new Revision()), describeNumeric(new NumericRevisionSettings()) };
        }
        private static List<string> Lights(Document doc)
        {
#line 1 "set-render-settings/fragment.cs"
%(lights)s
#line default
            var said = new List<string>();
            said.Add(property(new LightGroup(), "Id").ToString());
            try { property(new LightGroup(), "Name"); } catch (Exception ex) { said.Add(ex.Message); }
            return said;
        }
        private static List<string> Links()
        {
            var lines = new List<string>();
            var name = "model.nwc";
            try { typeof(LinkOptions).GetProperty("Positioning").SetValue(new LinkOptions(), "x", null); }
#line 1 "link-files/fragment.cs"
%(links)s
#line default
            try { throw new InvalidOperationException("The file is newer"); }
%(links)s
            return lines;
        }
        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var doc = new Document();
                var asked = one.GetString();
                Console.WriteLine(JsonSerializer.Serialize(asked == "revisions" ? Revisions(doc) : asked == "lights" ? Lights(doc) : Links()));
            }
        }
    }
}
"""


def cut(bench, card, start, end, after=""):
    """The card's own lines from `start` up to `end`; `after`: begin past the next one of it."""
    with io.open(bench.path(card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    at = text.index(start)
    if after:
        at = text.index(after, at) + len(after)
    return text[at:text.index(end, at)]


def body(bench):
    source = HARNESS
    for key, piece in (
            ("revisions", cut(bench, "list-revisions", "    var revisionClass = typeof(Revision);",
                              "    Func<AlphanumericRevisionSettings")),
            ("lights", cut(bench, "set-render-settings", "var lightingNamespace", "// Revit's words for each setting")),
            ("links", cut(bench, "link-files", '": linked, "', "\n}\n\nif (alreadyLinked", after="\n    }\n"))):
        source = source.replace("%(" + key + ")s", piece)
    answers = bench.run(source, {}, ["revisions", "lights", "links"])
    if answers is None:
        check(False, "the three cards' own lines build and run")
        return
    revisions, lights, links = answers

    print("1. LIST_REVISIONS: a numbering and a sequence Revit will not give")
    for what, said in zip(("the revision", "the sequence"), revisions):
        check(REASON in said, "%s carries Revit's own reason" % what, said)
        check(WRAPPER not in said, "%s never says 'target of an invocation'" % what, said)

    print("2. SET_RENDER_SETTINGS: a light group whose name Revit will not give")
    check(lights[0] == "7", "a value Revit does give is read as before", lights)
    check(lights[1].startswith(REASON), "the one it will not carries Revit's own reason", lights)

    print("3. LINK_FILES: a placement Revit will not take for a Navisworks model")
    check(links[0] == "model.nwc: Revit refused - " + REASON, "the line carries Revit's own reason", links)
    check(links[1] == "model.nwc: Revit refused - The file is newer", "any other refusal reads as before", links)


if __name__ == "__main__":
    sys.exit(RUN.suite("What a refused member called by name says", body))
