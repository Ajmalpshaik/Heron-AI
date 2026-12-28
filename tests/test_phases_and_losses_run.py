#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A demolition is taken back, two phases the wrong way round are said, and a pressure
report opens with the systems that have a pressure - SET_ELEMENT_PHASE's and
REPORT_MEP_PRESSURE_DROP's own C#, run against stand-ins (rows 5b-3010, 5b-3011, 5b-3014).

    python tests/test_phases_and_losses_run.py

WHY IT EXISTS - seen on Revit 2024, 2026-12-28. Phase Demolished could not be set back to
None, and "not demolished" was read as demolished. A wall asked to be demolished before it
was created read "Revit would not take the phase and gave no reason". And a model with many
small systems printed 236 of them one by one with "no critical path".

HOW, AND WHAT IT CANNOT SAY
The whole fragment.cs of each card is run by tests/support/cards_run.py. The stand-in's
phase parameter answers false for an order Revit will not have, as it did on Revit 2024.
What Revit itself answers is NEEDS REAL REVIT - Group VV.

A second tree may be named, to see it fail on older code:
    python tests/test_phases_and_losses_run.py <folder>
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check

HARNESS = r"""
namespace HeronPhases.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInParameter { PHASE_CREATED, PHASE_DEMOLISHED }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Category { public string Name; }
    public class Parameter
    {
        public Element Of; public bool Created; public bool IsReadOnly;
        public ElementId AsElementId() { return Created ? Of.Made : Of.Gone; }
        // As Revit 2024: false, and no reason, for an order it will not have.
        public bool Set(ElementId id)
        {
            Of.Asked++;
            if (Of.Locks) throw new InvalidOperationException("The element is locked.");
            Func<ElementId, int> at = one => Of.Doc.Phases.FindIndex(p => p.Id == one);
            int made = at(Created ? id : Of.Made), gone = at(Created ? Of.Gone : id);
            if (gone >= 0 && (gone < made || (gone == made && Of.NeverSame))) return false;
            if (Created) Of.Made = id; else Of.Gone = id;
            return true;
        }
    }
    public class Element
    {
        public Document Doc; public ElementId Id; public string Name = ""; public Category Category = new Category { Name = "Walls" };
        public ElementId Made = ElementId.InvalidElementId, Gone = ElementId.InvalidElementId;
        public bool Phased = true, Grouped, Locks, NeverSame; public int Asked;
        public bool HasPhases() { return Phased; }
        public ElementId CreatedPhaseId { get { return Made; } }
        public ElementId DemolishedPhaseId
        {
            get { return Gone; }
            set { Asked++; if (Locks) throw new InvalidOperationException("The element is locked."); Gone = value; }
        }
        public Parameter get_Parameter(BuiltInParameter which)
        { return Phased ? new Parameter { Of = this, Created = which == BuiltInParameter.PHASE_CREATED, IsReadOnly = Grouped } : null; }
        public ElementId GetTypeId() { return new ElementId(7000); }
    }
    public class Phase : Element { }
    public class MEPSection { public int Number; public double Flow, Velocity, TotalPressureLoss, Friction; }
    public class MEPSystem : Element
    {
        public List<MEPSection> Sections = new List<MEPSection>(); public List<int> Critical = new List<int>(); public bool Unread;
        public int SectionsCount { get { return Sections.Count; } }
        public MEPSection GetSectionByIndex(int at) { return Sections[at]; }
        public IList<int> GetCriticalPathSectionNumbers() { if (Unread) throw new InvalidOperationException("not now"); return Critical; }
    }
    public class MechanicalSystem : MEPSystem { }
    public class PipingSystem : MEPSystem { }
    public class RevitLinkInstance : Element { public Document Linked; public Document GetLinkDocument() { return Linked; } }
    public class Document
    {
        public string Title = "Host"; public List<Phase> Phases = new List<Phase>(); public List<Element> Model = new List<Element>();
        public Element GetElement(ElementId id) { return Model.Concat(Phases).FirstOrDefault(e => e.Id == id); }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        readonly Document _doc; Type _type;
        public FilteredElementCollector(Document doc) { _doc = doc; }
        public FilteredElementCollector OfClass(Type type) { _type = type; return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public int GetElementCount() { return _doc.Model.Count(e => _type.IsInstanceOfType(e)); }
        public IEnumerator<Element> GetEnumerator() { return _doc.Model.Where(e => _type.IsInstanceOfType(e)).ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronPhases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronPhases.Stand;

    public static class Program
    {
        private static object PhaseCard(Document doc, IList<Element> elements, ElementId phaseId, string whichPhase)
        {
#line 1 "set-element-phase/fragment.cs"
%(phase)s
#line default
            var said = %(phase.said)s;
            said["demolishedNow"] = elements.Select(e => { var p = doc.GetElement(e.Gone); return p == null ? "None" : p.Name; }).ToList();
            said["createdNow"] = elements.Select(e => { var p = doc.GetElement(e.Made); return p == null ? "None" : p.Name; }).ToList();
            said["asked"] = elements.Select(e => e.Asked).ToList();
            return said;
        }

        private static object LossCard(Document doc, string systemNameContains, bool includeLinks)
        {
#line 1 "report-mep-pressure-drop/fragment.cs"
%(loss)s
#line default
            return %(loss.said)s;
        }

        // 1 Existing, 2 New Construction, 3 Fit Out. A wall is "created,demolished" and a mark.
        private static object PhaseOne(JsonElement one)
        {
            var doc = new Document();
            foreach (var name in new[] { "Existing", "New Construction", "Fit Out" }) doc.Phases.Add(new Phase { Id = new ElementId(doc.Phases.Count + 1), Name = name });
            var id = 11;
            foreach (var wall in one.GetProperty("walls").EnumerateArray().Select(v => v.GetString().Split(',')))
                doc.Model.Add(new Element { Doc = doc, Id = new ElementId(id++), Made = new ElementId(long.Parse(wall[0])), Gone = new ElementId(wall[1] == "-" ? -1 : long.Parse(wall[1])),
                    Grouped = wall[2] == "grouped", Phased = wall[2] != "grid", Locks = wall[2] == "locks", NeverSame = wall[2] == "neversame" });
            return PhaseCard(doc, doc.Model.ToList(), new ElementId(one.GetProperty("phase").GetInt64()), one.GetProperty("which").GetString());
        }

        private static void Fill(Document doc, JsonElement one)
        {
            // With a loss, in Revit's own number; then with none; then not read.
            foreach (var loss in one.GetProperty("losses").EnumerateArray().Select(v => v.GetDouble()))
                doc.Model.Add(new MechanicalSystem { Id = new ElementId(100 + doc.Model.Count), Name = "Fan " + loss, Critical = { 1 },
                    Sections = { new MEPSection { Number = 1, Flow = 1, TotalPressureLoss = loss }, new MEPSection { Number = 2 } } });
            for (var n = 1; n <= one.GetProperty("small").GetInt32(); n++)
                doc.Model.Insert(n % 2 == 0 ? 0 : doc.Model.Count, new PipingSystem { Id = new ElementId(500 + n), Name = "Small " + n, Sections = { new MEPSection { Number = 1 } } });
            if (one.GetProperty("unread").GetBoolean())
                doc.Model.Insert(0, new PipingSystem { Id = new ElementId(900), Name = "Shy", Unread = true, Sections = { new MEPSection { Number = 1 } } });
        }

        private static object LossOne(JsonElement one)
        {
            var doc = new Document();
            var linked = new Document { Title = "Services" };
            Fill(one.GetProperty("link").GetBoolean() ? linked : doc, one);
            if (one.GetProperty("link").GetBoolean()) doc.Model.Add(new RevitLinkInstance { Id = new ElementId(1), Linked = linked });
            return LossCard(doc, one.GetProperty("name").GetString(), one.GetProperty("link").GetBoolean());
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    object said;
                    try { said = one.GetProperty("card").GetString() == "phase" ? PhaseOne(one) : LossOne(one); }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""


def phase(which, number, *walls):
    return {"card": "phase", "which": which, "phase": number, "walls": list(walls)}


def loss(losses, small, name="", unread=False, link=False):
    return {"card": "loss", "losses": losses, "small": small, "name": name, "unread": unread, "link": link}


# A wall: the phase it was created in, the one it is demolished in or "-", and a mark.
CASES = {
    "back": phase("not demolished", -1, "1,2,", "1,-,"),
    "words": phase("no longer demolished", -1, "1,2,"),
    "none": phase("None", -1, "1,2,"),
    "undo": phase("undo the demolition", -1, "1,2,"),
    "back with a phase": phase("not demolished", 2, "1,3,"),
    "back and created": phase("created, not demolished", -1, "1,2,"),
    "back, odd ones": phase("not demolished", -1, "1,2,grouped", "1,2,grid", "1,2,locks", "1,2,"),
    "demolished, no phase": phase("demolished", -1, "1,-,"),
    "created, no phase": phase("created", -1, "1,-,"),
    "too early": phase("demolished", 1, "2,-,", "1,-,"),
    "too late": phase("created", 3, "1,2,", "1,-,"),
    "the same": phase("demolished", 2, "2,-,"),
    "the same, refused": phase("demolished", 2, "2,-,neversame"),
    "demolished": phase("demolished", 2, "1,-,", "1,2,"),
    "created": phase("created", 2, "1,-,"),
    "neither": phase("existing", 1, "1,-,"),
    "many": loss([10, 30, 20], 40, unread=True),
    "few": loss([10, 30], 2),
    "only small": loss([], 236),
    "one small, by name": loss([10], 40, name="Small 7"),
    "in a link": loss([10, 30, 20], 45, link=True),
}


def body(bench):
    answers = bench.run(HARNESS, {"phase": "set-element-phase", "loss": "report-mep-pressure-drop"}, list(CASES.values()))
    if not check(answers is not None, "the cards' C# builds and answers every case (%s)" % bench.tfm):
        return
    said = dict(zip(CASES, answers))
    for label, answer in said.items():
        if not check("threw" not in answer, "%s: it answered" % label, answer.get("threw")):
            return

    def word(label):
        return bench.word("set-element-phase", said[label])

    print("\n1. A demolition is taken back (row 5b-3010)")
    got = said["back"]
    check(got["demolishedNow"] == ["None", "None"] and got["changed"] == ["11"] and got["alreadySet"] == ["12"] and got["asked"] == [1, 0],
          "one demolished and one not: the first is None again, the second counted and not written", got)
    for label in ("words", "none", "undo"):
        check(said[label]["demolishedNow"] == ["None"] and said[label]["changed"] == ["11"], "%r says the same" % CASES[label]["which"], said[label])
    got = said["back with a phase"]
    check(got["demolishedNow"] == ["Fit Out"] and got["asked"] == [0] and word("back with a phase") == RUN.REFUSED
          and "takes no phase, and 'New Construction' was given" in got["refusedWhy"],
          "with a phase as well: refused, and never demolished in it", got)
    got = said["back and created"]
    check(got["asked"] == [0] and "says two things" in got["refusedWhy"], "with created as well: refused", got)
    got = said["back, odd ones"]
    check(got["changed"] == ["14"] and got["readOnly"] == ["11"] and got["refused"] == ["12", "13"] and "The element is locked." in got["refusedWhy"],
          "a grouped one, a grid and a locked one are each told, and the last is done", got)

    print("\n2. No phase given, for one that needs it")
    for label, words in (("demolished, no phase", "or say not demolished"), ("created, no phase", "which phase they are created in")):
        check(said[label]["asked"] == [0] and word(label) == RUN.REFUSED and words in said[label]["refusedWhy"]
              and "no phase was given" in said[label]["refusedWhy"], "%s: refused, and what to say" % label, said[label])

    print("\n3. The order of the two phases (row 5b-3011)")
    got = said["too early"]
    check(got["asked"] == [0, 1] and got["changed"] == ["12"] and got["refused"] == ["11"]
          and "it was created in 'New Construction', which comes after 'Existing', so it cannot be demolished in 'Existing'" in got["refusedWhy"],
          "demolished before it was created: said with both phases before Revit is asked, and the other is done", got)
    got = said["too late"]
    check(got["asked"] == [0, 1] and got["changed"] == ["12"] and got["createdNow"] == ["Existing", "Fit Out"]
          and "it is demolished in 'New Construction', which comes before 'Fit Out', so it cannot be created in 'Fit Out'" in got["refusedWhy"],
          "created after it was demolished: the same", got)
    check(said["the same"]["changed"] == ["11"], "the same phase for both is asked for, and taken when Revit takes it", said["the same"])
    check("created in 'New Construction' too, and Revit would not take the same phase for both" in said["the same, refused"]["refusedWhy"],
          "    and said when Revit will not", said["the same, refused"])

    print("\n4. What worked before")
    check(said["demolished"]["demolishedNow"] == ["New Construction"] * 2 and said["demolished"]["alreadySet"] == ["12"], "demolished in a phase, one already so")
    check(said["created"]["createdNow"] == ["New Construction"], "created in a phase")
    check(word("neither") == RUN.REFUSED and said["neither"]["asked"] == [0], "a word that is neither: refused")

    print("\n5. The systems with a pressure first (row 5b-3014)")
    got = said["many"]
    lines, totals = got["findings"], got["criticalPathTotals"]

    def heads(all_lines):
        return [line.split("'")[1] for line in all_lines if line.startswith("'") and "section(s):" in line]

    once = [line for line in lines if "no critical path" in line and not line.startswith("44 system(s) with")]
    check(heads(lines) == ["Fan 30", "Fan 20", "Fan 10", "Shy"], "the tables: highest first, then one that could not be read", heads(lines))
    check(len(once) == 1 and once[0].startswith("40 system(s) have no critical path - no flow, or not joined to equipment: ")
          and "and 37 more" in once[0] and "not a loss of 0" in once[0], "the forty with none: one line, with a few names", once)
    check("44 system(s) with hydraulics calculated (40 of them with no critical path)" in lines[0]
          and lines[1].startswith("Highest critical path totals: Fan 30 = "), "the first two lines count them and give the highest", lines[:2])
    check(len(totals) == 5 and totals[0].startswith("Fan 30 = ") and "NOT READ" in totals[3]
          and totals[4] == "and 40 with no critical path" and got["systemsCalculated"] == 44,
          "criticalPathTotals: the four with an answer, and one line with the number of the rest", totals)
    got = said["few"]
    check(len(got["criticalPathTotals"]) == 4 and sum("no critical path - Revit names none" in one for one in got["criticalPathTotals"]) == 2,
          "two with none keep a line each there", got["criticalPathTotals"])
    check(heads(got["findings"])[:2] == ["Fan 30", "Fan 10"] and len(heads(got["findings"])) == 4
          and sum("CRITICAL PATH: no critical path" in one for one in got["findings"]) == 2, "two with none are shown one by one, last", got["findings"])
    check(len(said["only small"]["findings"]) == 2 and "236 system(s) have no critical path" in said["only small"]["findings"][1],
          "236 with none and nothing else: two lines", len(said["only small"]["findings"]))
    check(heads(said["one small, by name"]["findings"]) == ["Small 7"] and any("section 1:" in one for one in said["one small, by name"]["findings"]),
          "one asked for by its name still shows its sections", said["one small, by name"]["findings"])
    linked = said["in a link"]["linkedMatches"]
    rows = [one for one in linked if one.startswith("  Services - 'Fan")]
    names = ", ".join(one.strip() for one in linked if one.startswith("    Small")).split(", ")
    check([row.split("'")[1] for row in rows] == ["Fan 30", "Fan 20", "Fan 10"] and len(linked) < 12, "in a link: highest first", linked)
    check(len(names) == 45 and len(set(names)) == 45, "    and all 45 names of the rest are there, since they stand nowhere else", len(names))


if __name__ == "__main__":
    sys.exit(RUN.suite("Phases and pressure losses (rows 5b-3010, 5b-3011, 5b-3014)", body))
