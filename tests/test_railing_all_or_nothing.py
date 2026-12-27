#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
One refused value puts a railing, or a railing type, back whole - the two cards'
own C#, run against a stand-in model.

    python tests/test_railing_all_or_nothing.py

WHY THIS EXISTS
---------------
Row 5b-2341: *half a change can stay*. EDIT_RAILING version 2 and
SET_RAILING_TYPE version 4 took everything back when Revit stopped with an
error, and still kept the rest when Revit said beforehand it would not take a
path, a host or a reset, or when a value read back otherwise. Constitution
Article 8: never leave a model partially modified. Now any refused value puts
THAT railing or type back, the answer names the value and the reason, and the
other railings of the call go on.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_delete_reply.py: the whole of each fragment.cs is compiled
against a small stand-in, whose SubTransaction really puts the values back. No
vendor type is named. What Revit itself refuses is NEEDS REAL REVIT. Exits 3
when .NET is absent or cannot build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

FRAGMENTS = os.path.join(RUNNER.ROOT, "brain", "fragments")

STAND_INS = r"""
namespace HeronRailing.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }

    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
    }
    public class Curve
    {
        public XYZ A, B;
        public double Length { get { return Math.Sqrt((B.X - A.X) * (B.X - A.X) + (B.Y - A.Y) * (B.Y - A.Y)); } }
        public XYZ GetEndPoint(int which) { return which == 0 ? A : B; }
    }
    public class Line : Curve
    {
        public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; }
    }
    public class CurveLoop { public List<Curve> All = new List<Curve>(); public void Append(Curve one) { All.Add(one); } }

    public class Element
    {
        public Document Doc;
        public ElementId Id;
        public string Name = "";
        public string UniqueId { get { return "uid-" + Id; } }
        public virtual ElementId GetTypeId() { return ElementId.InvalidElementId; }
        // Every value that can change lives here, so a rollback can put it back.
        public Dictionary<string, object> Now = new Dictionary<string, object>();
        protected T Read<T>(string key, T other) { object held; return Now.TryGetValue(key, out held) ? (T)held : other; }
        // Doc.Refuses: what Revit throws at. Doc.Ignores: what it takes and does not keep.
        protected void Write(string key, object value)
        {
            if (Doc.Refuses == Id + "." + key) throw new InvalidOperationException("Revit will not have " + key);
            if (Doc.Ignores != Id + "." + key) Now[key] = value;
        }
    }
    public class ElementType : Element
    {
        public Element Duplicate(string name)
        {
            var copy = (Element)MemberwiseClone();
            copy.Id = new ElementId(900); copy.Name = name; copy.Now = new Dictionary<string, object>(Now);
            Doc.Model[copy.Id.ToString()] = copy;
            return copy;
        }
    }
    public enum HandRailPosition { None, Left, Right, LeftAndRight }
    public class TopRailType : ElementType { }
    public class HandRailType : ElementType
    {
        public double Height { get { return Read("Height", 0.0); } set { Write("Height", value); } }
    }
    public class RailingType : ElementType
    {
        public ElementId TopRailType { get { return Read("TopRailType", ElementId.InvalidElementId); } set { Write("TopRailType", value); } }
        public double TopRailHeight { get { return Read("TopRailHeight", 0.0); } set { Write("TopRailHeight", value); } }
        public ElementId PrimaryHandrailType { get { return Read("PrimaryHandrailType", ElementId.InvalidElementId); } set { Write("PrimaryHandrailType", value); } }
        public HandRailPosition PrimaryHandRailPosition
        {
            get { return Read("PrimaryHandRailPosition", HandRailPosition.None); }
            set { Write("PrimaryHandRailPosition", value); }
        }
        public double PrimaryHandrailHeight { get { return ((HandRailType)Doc.GetElement(PrimaryHandrailType)).Height; } }
    }
    public class Railing : Element
    {
        public bool Flipped { get { return Read("Flipped", false); } }
        public void Flip() { Write("Flipped", !Flipped); }
        // As Revit 2024 was seen to answer: TRUE for a railing with no host too,
        // and a reset of that one changes nothing (row 5b-2451).
        public bool CanReset { get { return true; } }
        public bool IsDefault { get { return Read("IsDefault", false); } }
        public void Reset()
        {
            if (!HasHost) return;
            Write("Path", new List<Curve> { Line.CreateBound(new XYZ(0, 0, 0), new XYZ(1, 0, 0)) });
            if (Doc.Ignores != Id + ".Path") Write("IsDefault", true);
        }
        public IList<Curve> GetPath() { return Read("Path", new List<Curve>()); }
        // The stand-in's rule: a path of more than three pieces is one Revit says it will not take.
        public static bool IsValidPathForRailing(CurveLoop loop) { return loop.All.Count <= 3; }
        public void SetPath(CurveLoop loop) { Write("Path", loop.All); }
        public bool HasHost { get { return HostId != ElementId.InvalidElementId; } }
        public ElementId HostId { get { return Read("HostId", ElementId.InvalidElementId); } set { Write("HostId", value); } }
        public void RemoveHost() { Write("HostId", ElementId.InvalidElementId); }
        public bool RailingCanBeHostedByElement(ElementId id) { return Doc.GetElement(id).Name == "Stair"; }
        public override ElementId GetTypeId() { return Read("Type", ElementId.InvalidElementId); }
        public void ChangeTypeId(ElementId id) { Write("Type", id); }
    }

    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public string Refuses, Ignores;
        public int Kept, PutBack;
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate() { }
        public T Add<T>(T one, long id, string name) where T : Element
        {
            one.Doc = this; one.Id = new ElementId(id); one.Name = name; Model[one.Id.ToString()] = one; return one;
        }
        // The whole model in words: what a half change would show in.
        public string Said()
        {
            Func<object, string> word = value => value is List<Curve>
                ? string.Join(";", ((List<Curve>)value).Select(c => c.A.X + "," + c.A.Y + ">" + c.B.X + "," + c.B.Y)) : value.ToString();
            return string.Join("\n", Model.Values.OrderBy(e => e.Id.ToString()).Select(e => e.Id + " " + e.Name + " "
                + string.Join(" ", e.Now.OrderBy(p => p.Key).Select(p => p.Key + "=" + word(p.Value)))));
        }
    }

    public class SubTransaction : IDisposable
    {
        private readonly Document _doc;
        private Dictionary<string, Element> _model;
        private Dictionary<Element, Dictionary<string, object>> _was;
        private bool _started, _ended;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start()
        {
            _started = true;
            _model = new Dictionary<string, Element>(_doc.Model);
            _was = _doc.Model.Values.ToDictionary(e => e, e => new Dictionary<string, object>(e.Now));
        }
        public bool HasStarted() { return _started; }
        public bool HasEnded() { return _ended; }
        public void Commit() { if (_ended) throw new InvalidOperationException("ended"); _ended = true; _doc.Kept++; }
        public void RollBack()
        {
            if (_ended) throw new InvalidOperationException("ended");
            _ended = true; _doc.PutBack++;
            _doc.Model = _model;
            foreach (var one in _was) one.Key.Now = one.Value;
        }
        public void Dispose() { }
    }

    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(type.IsInstanceOfType); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronRailing
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronRailing.Stand;

    public static class Edit
    {
        public static object[] Run(Document doc, IList<Element> elements, string pathMm, string host, string railingTypeName, bool flip, bool reset)
        {
#line 1 "edit-railing/fragment.cs"
%(edit)s
#line default
            return new object[] { report, string.Join(",", editedIds) };
        }
    }

    public static class Set
    {
        public static object[] Run(Document doc, string railingTypeName, string duplicateAs, string topRailTypeName, double topRailHeightMm,
            string handrailTypeName, double handrailHeightMm, string handrailSide)
        {
#line 1 "set-railing-type/fragment.cs"
%(set)s
#line default
            return new object[] { report, (railingType == null ? "null" : "a type") + " " + changedTypeId };
        }
    }

    public static class Program
    {
        // Two railings on a stair, one free; a type with a handrail and one with none.
        private static Document Made(string refuses, string ignores)
        {
            var doc = new Document();
            var hand = doc.Add(new HandRailType(), 30, "Round 40");
            hand.Now["Height"] = 900 / 304.8;
            doc.Add(new TopRailType(), 20, "Square 50").Now["Height"] = 0.0;
            var with = doc.Add(new RailingType(), 10, "Guard");
            with.Now["TopRailHeight"] = 1000 / 304.8;
            with.Now["PrimaryHandrailType"] = hand.Id;
            with.Now["PrimaryHandRailPosition"] = HandRailPosition.Left;
            doc.Add(new RailingType(), 11, "Bare").Now["TopRailHeight"] = 1000 / 304.8;
            doc.Add(new Element(), 40, "Stair");
            doc.Add(new Element(), 41, "Wall");
            foreach (var n in new[] { 1, 2 })
            {
                var one = doc.Add(new Railing(), n, "Railing " + n);
                one.Now["Path"] = new List<Curve> { Line.CreateBound(new XYZ(0, n, 0), new XYZ(5, n, 0)) };
                one.Now["Type"] = with.Id;
                one.Now["HostId"] = n == 1 ? new ElementId(40) : ElementId.InvalidElementId;
            }
            doc.Refuses = refuses; doc.Ignores = ignores;
            return doc;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string> text = key => { JsonElement held; return one.TryGetProperty(key, out held) ? held.GetString() : ""; };
                    Func<string, double> number = key => { JsonElement held; return one.TryGetProperty(key, out held) ? held.GetDouble() : 0; };
                    Func<string, bool> yes = key => { JsonElement held; return one.TryGetProperty(key, out held) && held.GetBoolean(); };
                    var doc = Made(text("refuses"), text("ignores"));
                    var before = doc.Said();
                    object[] said;
                    try
                    {
                        said = text("card") == "edit"
                            ? Edit.Run(doc, text("railings").Split(',').Select(n => doc.Model[n]).ToList(), text("path"), text("host"), text("type"), yes("flip"), yes("reset"))
                            : Set.Run(doc, text("type"), text("copy"), text("top"), number("topMm"), text("hand"), number("handMm"), text("side"));
                    }
                    catch (Exception failure) { said = new object[] { "THREW " + failure, "" }; }
                    Console.WriteLine(JsonSerializer.Serialize(new { report = said[0], result = said[1], same = doc.Said() == before,
                        after = doc.Said(), kept = doc.Kept, putBack = doc.PutBack }));
                }
            return 0;
        }
    }
}
"""

GOOD = "0,0; 4000,0; 4000,2000"
BAD = "0,0; 1000,0; 1000,1000; 2000,1000; 2000,2000"


def edit(**more):
    return dict({"card": "edit", "railings": "1"}, **more)


def set_type(**more):
    return dict({"card": "set", "type": "Guard"}, **more)


# label: (case, words the answer must hold)
REFUSED = {
    "a path Revit will not take, beside a type": (edit(path=BAD, type="Bare"), ["will not take that path"]),
    "a host that cannot, beside a new path": (edit(path=GOOD, host="41"), ["the host", "41 cannot host it"]),
    "a reset with no host, beside a flip": (edit(railings="2", reset=True, flip=True), ["cannot be reset"]),
    "a flip that reads the same, beside a new path": (edit(path=GOOD, flip=True, ignores="1.Flipped"),
                                                       ["asked to flip and the side reads the same"]),
    "a type that does not stay, beside a flip": (edit(type="Bare", flip=True, ignores="1.Type"), ["the type reads Guard"]),
    "a type Revit stops at, after a new path": (edit(path=GOOD, type="Bare", refuses="1.Type"),
                                                ["the railing type \"Bare\"", "Revit will not have Type"]),
    "a refused path and a type Revit stops at": (edit(path=BAD, type="Bare", refuses="1.Type"),
                                                 ["will not take that path", "Revit will not have Type"]),
    "a handrail side on a type with none, beside a height": (set_type(type="Bare", topMm=1100, side="left"),
                                                             ["no handrail to put on a side"]),
    "the same on a copy": (set_type(type="Bare", copy="New Guard", topMm=1100, side="left", ignores="900.PrimaryHandRailPosition"),
                           ["no handrail to put on a side"]),
    "a height that reads another, beside a top rail": (set_type(top="Square 50", topMm=1100, ignores="10.TopRailHeight"),
                                                       ["the top rail height reads 1000 mm"]),
    "a handrail height on a type with none, on a copy": (set_type(type="Bare", copy="New Guard", topMm=1100, handMm=800),
                                                         ["the handrail height 800 mm", "no handrail to set a height on"]),
    "a top rail height Revit stops at, on a copy": (set_type(copy="New Guard", top="Square 50", topMm=1100, refuses="900.TopRailHeight"),
                                                    ["the top rail height 1100 mm", "Revit will not have TopRailHeight"]),
    "a shared handrail height set before the height reads another":
        (set_type(topMm=1100, handMm=800, ignores="10.TopRailHeight"), ["the top rail height reads 1000 mm"]),
}
KEPT = {
    "a new path and a flip": (edit(path=GOOD, flip=True), "1"),
    "freed from its host, another type": (edit(host="none", type="Bare"), "1"),
    "a railing type": (set_type(top="Square 50", topMm=1100, handMm=800, side="both"), "a type 10"),
    "a copy": (set_type(copy="New Guard", topMm=1100), "a type 900"),
}
OTHERS = edit(railings="1,2", type="Bare", reset=True)
# The host's own path already: Reset is called, nothing moves, nothing is kept.
STILL = edit(reset=True, ignores="1.Path")


def run(cases, tfm, work):
    parts = {}
    for key, card in (("edit", "edit-railing"), ("set", "set-railing-type")):
        with io.open(os.path.join(FRAGMENTS, card, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
            parts[key] = fh.read()
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(STAND_INS + HARNESS.replace("%(edit)s", parts["edit"]).replace("%(set)s", parts["set"]))
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(cases, fh)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json")],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(cases):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def main():
    print("One refused value puts a railing, or a railing type, back whole (row 5b-2341)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    cases = [case for case, _ in REFUSED.values()] + [case for case, _ in KEPT.values()] + [STILL, OTHERS]
    work = tempfile.mkdtemp(prefix="heron-railing-")
    try:
        said = run(cases, tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "both cards' C# builds and answers every case (%s)" % tfm):
        return 1
    for (label, (_, words)), answer in zip(REFUSED.items(), said):
        report = answer["report"]
        check(answer["same"] and answer["kept"] == 0 and answer["putBack"] == 1, "%s: the model is as it was%s"
              % (label, "" if answer["same"] else " - it is now\n" + answer["after"]))
        check(all(word in report for word in words) and ("NOTHING on this railing was changed" in report
                                                         or "NOTHING WAS CHANGED" in report),
              "%s: the value and the reason are named, and that nothing changed - %r" % (label, report))
        check(answer["result"] in ("", "null -1"), "%s: nothing is handed on as changed" % label)
    for (label, (_, result)), answer in zip(KEPT.items(), said[len(REFUSED):]):
        check(not answer["same"] and answer["kept"] == 1 and answer["putBack"] == 0 and answer["result"] == result
              and "NOTHING" not in answer["report"], "%s: kept, as before - %r" % (label, answer["report"]))
    still = said[-2]
    check(still["same"] and still["kept"] == 0 and still["result"] == "" and "the reset changed nothing" in still["report"],
          "a reset that changed nothing is not said to have been done, and nothing is kept - %r" % still["report"])
    both = said[-1]
    check(both["kept"] == 1 and both["putBack"] == 1 and both["result"] == "1"
          and "railing 1: reset" in both["report"] and "type Bare" in both["report"].split(" | ")[0]
          and "railing 2: " in both["report"] and "it has no host" in both["report"],
          "one on a host and one free, a reset and a type: the hosted one changes - %r" % both["report"])
    check(any(line.startswith("2 ") and "Type=10" in line for line in both["after"].splitlines()),
          "and the free one is left whole, its type too")
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
