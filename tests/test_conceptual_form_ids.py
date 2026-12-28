#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A form is made on lines, and divided, by either id (rows 5b-2793 and 5b-2794).

Run with:  python tests/test_conceptual_form_ids.py [folder with older cards]

CREATE_CONCEPTUAL_FORM and DIVIDE_FAMILY_SURFACE took only a UniqueId, and said
of a plain element number - what the run record prints - that it was no line, or
no form, of this family. And DIVIDE_FAMILY_SURFACE said "No face of this form
faces top" of a form whose top was already divided. Both cards' whole C# is run
on stand-ins: a square of four lines, and a box with six faces. What Revit makes
is NEEDS REAL REVIT (NEEDS-CHECKING VJ4 and VJ5).
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import card_stand_in as HELPER                              # noqa: E402

check = HELPER.check

STAND_INS = r"""
namespace Stand
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public class Reference { public Face On; }
    public abstract class Curve
    {
        public Reference Reference = new Reference();
        public bool IsBound = true;
        public XYZ A, B;
        public XYZ GetEndPoint(int end) { return end == 0 ? A : B; }
        public IList<XYZ> Tessellate() { return new List<XYZ> { A, B }; }
    }
    public class Line : Curve { public XYZ Direction { get { return (B - A).Normalize(); } } }
    public class Arc : Curve { public XYZ Normal; }
    public class Ellipse : Curve { public XYZ Normal; }
    public class CurveElement : Element { public Curve GeometryCurve; }
    public class ReferencePoint : Element { }
    public class ReferenceArray : List<Reference> { public void Append(Reference r) { Add(r); } }
    public class ReferenceArrayArray : List<ReferenceArray> { public void Append(ReferenceArray r) { Add(r); } }
    public class GeometryObject { }
    public class BoundingBoxUV { public UV Min = new UV(0, 0), Max = new UV(1, 1); }
    public class Face : GeometryObject
    {
        public Reference Reference; public double Area = 10; public XYZ Way;
        public Face(XYZ way, double area) { Way = way; Area = area; Reference = new Reference { On = this }; }
        public BoundingBoxUV GetBoundingBox() { return new BoundingBoxUV(); }
        public XYZ ComputeNormal(UV at) { return Way; }
    }
    public class Solid : GeometryObject { public List<Face> Faces = new List<Face>(); public double Volume = 1; }
    public class Options { public bool ComputeReferences; }
    public class BoundingBoxXYZ { public XYZ Min = new XYZ(0, 0, 0), Max = new XYZ(1, 1, 1); }
    public class Form : Element
    {
        public Solid Body = new Solid();
        public Form()
        {
            Body.Faces.Add(new Face(XYZ.BasisZ, 20)); Body.Faces.Add(new Face(XYZ.BasisZ.Negate(), 19));
            Body.Faces.Add(new Face(XYZ.BasisX, 5)); Body.Faces.Add(new Face(XYZ.BasisX.Negate(), 5));
            Body.Faces.Add(new Face(XYZ.BasisY, 5)); Body.Faces.Add(new Face(XYZ.BasisY.Negate(), 5));
        }
        public override List<GeometryObject> get_Geometry(Options o) { return new List<GeometryObject> { Body }; }
        public BoundingBoxXYZ get_BoundingBox(object view) { return new BoundingBoxXYZ(); }
    }
    public partial class Element
    {
        public GeometryObject GetGeometryObjectFromReference(Reference r) { return r.On; }
        public ElementId GetTypeId() { return ElementId.InvalidElementId; }
        public virtual List<GeometryObject> get_Geometry(Options o) { return null; }
    }
    public class Family { public string Name; public bool IsConceptualMassFamily = true, IsCurtainPanelFamily; }
    public class FamilySymbol : ElementType { public Family Family; }
    public static class AdaptiveComponentFamilyUtils { public static bool IsAdaptiveComponentFamily(Family f) { return false; } }
    public class Creation
    {
        public Document Document;
        private Form Made() { return Document.Add(new Form(), 900); }
        public Form NewFormByCap(bool solid, ReferenceArray on) { return Made(); }
        public Form NewExtrusionForm(bool solid, ReferenceArray on, XYZ way) { return Made(); }
        public Form NewLoftForm(bool solid, ReferenceArrayArray on) { return Made(); }
        public Form NewSweptBlendForm(bool solid, ReferenceArray path, ReferenceArrayArray on) { return Made(); }
        public List<Form> NewRevolveForms(bool solid, ReferenceArray on, Reference axis, double from, double to) { return new List<Form> { Made() }; }
    }
    public enum SpacingRuleLayout { None, FixedNumber, FixedDistance }
    public enum SpacingRuleJustification { Center }
    public class SpacingRule
    {
        public SpacingRuleLayout Layout; public int Number; public double Distance;
        public void SetLayoutFixedNumber(int n, SpacingRuleJustification j, double turn, double off) { Layout = SpacingRuleLayout.FixedNumber; Number = n; }
        public void SetLayoutFixedDistance(double d, SpacingRuleJustification j, double turn, double off) { Layout = SpacingRuleLayout.FixedDistance; Distance = d; }
    }
    public class DividedSurface : Element
    {
        public Element Host; public Reference HostReference;
        public SpacingRule USpacingRule = new SpacingRule(), VSpacingRule = new SpacingRule();
        public int NumberOfUGridlines = 3, NumberOfVGridlines = 3;
        public ICollection<ElementId> GetValidTypes() { return new List<ElementId>(); }
        public void ChangeTypeId(ElementId to) { }
        // As Revit's: a face with a divided surface on it cannot be divided.
        public static bool CanBeDivided(Document doc, Reference face) { return GetDividedSurfaceForReference(doc, face) == null; }
        public static DividedSurface GetDividedSurfaceForReference(Document doc, Reference face)
        {
            return doc.Model.OfType<DividedSurface>().FirstOrDefault(s => s.HostReference.On == face.On);
        }
        public static DividedSurface Create(Document doc, Reference face)
        {
            return doc.Add(new DividedSurface { Host = doc.Model.OfType<Form>().First(f => f.Body.Faces.Contains(face.On)), HostReference = face }, 700 + doc.Model.Count);
        }
    }
    public class SubTransaction
    {
        private bool _open, _started;
        public SubTransaction(Document doc) { }
        public void Start() { _open = _started = true; }
        public void Commit() { _open = false; }
        public void RollBack() { _open = false; }
        public bool HasStarted() { return _started; }
        public bool HasEnded() { return !_open; }
    }
    public partial class Document
    {
        public bool IsFamilyDocument = true;
        public string Title = "Mass";
        public Family OwnerFamily = new Family { Name = "Mass" };
        public Creation FamilyCreate;
    }
}
"""

HARNESS = r"""
namespace Runs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using Stand;

    public static class Program
    {
        private static object Make(Document doc, string profiles, string depthMm, string path, string axis, string angleDegrees, bool solid)
        {
#line 1 "create-conceptual-form/fragment.cs"
%(make)s
#line default
            return new { made = formId, refused = refused ?? "" };
        }

        private static object Divide(Document doc, string form, string face, string uGrid, string vGrid, string pattern)
        {
#line 1 "divide-family-surface/fragment.cs"
%(divide)s
#line default
            return new { made = surfaceId, refused = refused ?? "", divided };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string> text = key => { JsonElement held; return one.TryGetProperty(key, out held) ? held.GetString() : ""; };
                    var doc = new Document();
                    doc.FamilyCreate = new Creation { Document = doc };
                    var at = new[] { new XYZ(0, 0, 0), new XYZ(3, 0, 0), new XYZ(3, 3, 0), new XYZ(0, 3, 0) };
                    for (var i = 0; i < 4; i++)
                        doc.Add(new CurveElement { Category = new Category { Name = "Lines" }, GeometryCurve = new Line { A = at[i], B = at[(i + 1) % 4] } }, 11 + i);
                    doc.Add(new ReferencePoint { Category = new Category { Name = "Reference Points" } }, 20);
                    var box = doc.Add(new Form { Category = new Category { Name = "Form" } }, 30);
                    foreach (var way in text("divided").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        DividedSurface.Create(doc, box.Body.Faces[int.Parse(way)].Reference);
                    object said;
                    try
                    {
                        said = text("profiles").Length > 0 ? Make(doc, text("profiles"), text("depth"), "", text("axis"), "", true)
                            : Divide(doc, text("form"), text("face"), "4", "", "");
                    }
                    catch (Exception failure) { said = new { made = "", refused = "THREW " + failure.Message }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

# The faces of the box, in order: top, bottom, right, left, back, front. A
# surface already there is 7nn, by how many elements the model held.
CASES = {
    "lines by unique id": dict(profiles="uid-11,uid-12,uid-13,uid-14", depth="100"),
    "lines by element number": dict(profiles="11,12,13,14", depth="100"),
    "an axis by element number": dict(profiles="11,12,13,14", axis="14"),
    "a number of nothing": dict(profiles="11,12,13,99", depth="100"),
    "a number of a point": dict(profiles="11,12,13,20", depth="100"),
    "form by unique id": dict(form="uid-30", face="top"),
    "form by element number": dict(form="30", face="top"),
    "a number that is a line": dict(form="11", face="top"),
    "the top divided already": dict(form="uid-30", face="top", divided="0"),
    "another face divided": dict(form="uid-30", face="top", divided="2"),
    "largest, with the top divided": dict(form="uid-30", face="largest", divided="0"),
    "every face divided": dict(form="uid-30", face="largest", divided="0,1,2,3,4,5"),
}


def judge(said):
    for label in ("lines by unique id", "lines by element number", "form by unique id", "form by element number", "another face divided"):
        check(said[label]["made"] and not said[label]["refused"], "%s: done - %r" % (label, said[label]["refused"]))
    # The axis is also in the profile, so it is refused - for that, and not for its id.
    words = said["an axis by element number"]["refused"]
    check("also in the profile" in words and "is not" not in words, "an axis is found by its number too - %r" % words)
    words = said["a number of nothing"]["refused"]
    check('"99" is not the id of anything in this family' in words, "a number nothing has: said so - %r" % words)
    words = said["a number of a point"]["refused"]
    check('"20" is Reference Points 20, not a line' in words, "a number of something else: said what it is - %r" % words)
    words = said["a number that is a line"]["refused"]
    check('"11" is not the id of a form' in words, "a line is no form - %r" % words)
    words = said["the top divided already"]["refused"]
    check("The top face of this form is already divided" in words and "surface 706" in words and "SET_DIVIDED_SURFACE_LAYOUT" in words
          and "No face" not in words, "the top divided already: said so, with its surface and the tool - %r" % words)
    one = said["largest, with the top divided"]
    check("its largest face not yet divided" in one.get("divided", ""), "largest takes the next one and says it - %r" % one)
    words = said["every face divided"]["refused"]
    check("Every face of this form that can be divided is already divided" in words and "by Revit's own test" not in words,
          "every face divided: said so - %r" % words)


if __name__ == "__main__":
    sys.exit(HELPER.main("A form is made and divided by either id, and a divided face is said to be (rows 5b-2793, 5b-2794)",
                         STAND_INS, HARNESS, {"make": "create-conceptual-form", "divide": "divide-family-surface"}, CASES, judge))
