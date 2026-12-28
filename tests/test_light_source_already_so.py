#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A light source that already reads as asked is not written again (row 5b-2795).

Run with:  python tests/test_light_source_already_so.py [folder with older cards]

SET_FAMILY_LIGHT_SOURCE wrote the same shape and distribution a second time and
answered as if it had changed, and its report printed the colour filter as
16777215. The stand-in family COUNTS every write - the family's, a type's, and
making another type current, which is a change too. The whole of the card's C#
is run; what Revit itself holds is NEEDS REAL REVIT (NEEDS-CHECKING VJ6).
"""

import os
import re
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

    public enum StorageType { None, Integer, Double, String }
    public enum BuiltInCategory { OST_LightingFixtureSource }
    public enum BuiltInParameter
    {
        FBX_LIGHT_SPOT_BEAM_ANGLE, FBX_LIGHT_INITIAL_INTENSITY, FBX_LIGHT_LIMUNOUS_FLUX, FBX_LIGHT_LIMUNOUS_INTENSITY,
        FBX_LIGHT_ILLUMINANCE, FBX_LIGHT_AT_A_DISTANCE, FBX_LIGHT_WATTAGE, FBX_LIGHT_EFFICACY, FBX_LIGHT_INITIAL_COLOR_CTRL,
        FBX_LIGHT_INITIAL_COLOR_TEMPERATURE, FBX_LIGHT_LOSS_FACTOR_CTRL, FBX_LIGHT_TOTAL_LIGHT_LOSS,
        FBX_LIGHT_DIMMING_LIGHT_COLOR, FBX_LIGHT_COLOR_FILTER
    }
    public class Color
    {
        public byte Red, Green, Blue;
        public Color(byte r, byte g, byte b) { Red = r; Green = g; Blue = b; }
    }
    public class ForgeTypeId { }
    public static class UnitTypeId
    {
        public static ForgeTypeId Lumens { get { return new ForgeTypeId(); } }
        public static ForgeTypeId Kelvin { get { return new ForgeTypeId(); } }
    }
    public static class UnitUtils { public static double ConvertFromInternalUnits(double value, ForgeTypeId to) { return value; } }
    public static class LabelUtils { public static string GetLabelFor(BuiltInParameter p) { return p.ToString().Replace("FBX_LIGHT_", ""); } }
    public class Parameter { public BuiltInParameter Is; public StorageType StorageType; }
    public class FamilyType
    {
        public string Name { get; set; }
        public Lighting.LightType Light;
        public bool HasValue(Parameter p) { return p.Is != BuiltInParameter.FBX_LIGHT_SPOT_BEAM_ANGLE; }
        // Revit words only what has a unit; the filter and the dialog rows come back as null.
        public string AsValueString(Parameter p)
        {
            return p.Is == BuiltInParameter.FBX_LIGHT_LIMUNOUS_FLUX ? AsDouble(p) + " lm"
                : p.Is == BuiltInParameter.FBX_LIGHT_INITIAL_COLOR_TEMPERATURE ? AsDouble(p) + " K" : null;
        }
        public double? AsDouble(Parameter p)
        {
            return p.Is == BuiltInParameter.FBX_LIGHT_LIMUNOUS_FLUX ? ((Lighting.InitialFluxIntensity)Light.GetInitialIntensity()).Flux
                : p.Is == BuiltInParameter.FBX_LIGHT_INITIAL_COLOR_TEMPERATURE ? ((Lighting.CustomInitialColor)Light.GetInitialColor()).Temperature
                : p.Is == BuiltInParameter.FBX_LIGHT_TOTAL_LIGHT_LOSS ? ((Lighting.BasicLossFactor)Light.GetLossFactor()).LossFactorValue : 0.0;
        }
        public int? AsInteger(Parameter p)
        {
            var c = Light.ColorFilter;
            return p.Is == BuiltInParameter.FBX_LIGHT_COLOR_FILTER ? c.Red + 256 * c.Green + 65536 * c.Blue : 0;
        }
        public string AsString(Parameter p) { return null; }
    }
    public class FamilyManager
    {
        public Document Document;
        public List<FamilyType> Types = new List<FamilyType>();
        private FamilyType _current;
        public void Start(FamilyType at) { _current = at; }
        // A family whose Type Properties have no flux, temperature or filter row at all, as one on Revit 2024 had.
        public bool NoRows;
        public FamilyType CurrentType { get { return _current; } set { _current = value; Document.Wrote("current type"); } }
        public Parameter get_Parameter(BuiltInParameter p)
        {
            var gone = NoRows && (p == BuiltInParameter.FBX_LIGHT_LIMUNOUS_FLUX || p == BuiltInParameter.FBX_LIGHT_INITIAL_COLOR_TEMPERATURE
                || p == BuiltInParameter.FBX_LIGHT_COLOR_FILTER);
            return gone || p == BuiltInParameter.FBX_LIGHT_ILLUMINANCE || p == BuiltInParameter.FBX_LIGHT_AT_A_DISTANCE ? null
                : new Parameter { Is = p, StorageType = p == BuiltInParameter.FBX_LIGHT_COLOR_FILTER
                    || p.ToString().EndsWith("_CTRL") || p == BuiltInParameter.FBX_LIGHT_INITIAL_INTENSITY
                    || p == BuiltInParameter.FBX_LIGHT_DIMMING_LIGHT_COLOR ? StorageType.Integer : StorageType.Double };
        }
    }
    public class Plane { public XYZ Normal, Origin; }
    public class ReferencePlane : Element { public Plane GetPlane() { return new Plane { Normal = XYZ.BasisZ, Origin = new XYZ(0, 0, 0) }; } }
    public class Line { public XYZ A, B; public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; } }
    public static class ElementTransformUtils
    {
        public static void MoveElement(Document doc, ElementId id, XYZ by)
        {
            doc.Wrote("move"); doc.Light.At = Transform.CreateTranslation(by).Multiply(doc.Light.At);
        }
        public static void RotateElement(Document doc, ElementId id, Line about, double turn)
        {
            doc.Wrote("turn"); doc.Light.At = Transform.CreateRotationAtPoint(about.B - about.A, turn, about.A).Multiply(doc.Light.At);
        }
    }
    public partial class Document
    {
        public bool IsFamilyDocument = true;
        public string Title = "Fixture";
        public FamilyManager FamilyManager;
        public Lighting.LightFamily Light;
        public List<string> Writes = new List<string>();
        public void Wrote(string what) { Writes.Add(what); }
    }
}
namespace Stand.Lighting
{
    using System;
    using System.Collections.Generic;

    public enum LightShapeStyle { Point, Line, Rectangle, Circle }
    public enum LightDistributionStyle { Spherical, Hemispherical, Spot, PhotometricWeb }
    public enum LightDimmingColor { None, IncandescentLamp }
    public class PointLightShape { }
    public class CircleLightShape { public double EmitDiameter { get; set; } public CircleLightShape(double d) { EmitDiameter = d; } }
    public class SphericalLightDistribution { }
    public class SpotLightDistribution
    {
        public double SpotBeamAngle { get; set; } public double SpotFieldAngle { get; set; } public double TiltAngle { get; set; }
        public SpotLightDistribution(double beam, double field, double tilt) { SpotBeamAngle = beam; SpotFieldAngle = field; TiltAngle = tilt; }
    }
    public class InitialFluxIntensity { public double Flux { get; set; } public InitialFluxIntensity(double f) { Flux = f; } }
    public class CustomInitialColor { public double Temperature { get; set; } public CustomInitialColor(double k) { Temperature = k; } }
    public class BasicLossFactor { public double LossFactorValue { get; set; } public BasicLossFactor(double v) { LossFactorValue = v; } }
    public class LightType
    {
        public LightFamily Of;
        private object _intensity = new InitialFluxIntensity(1500), _colour = new CustomInitialColor(4000), _loss = new BasicLossFactor(1);
        private Color _filter = new Color(255, 255, 255);
        private LightDimmingColor _dimming;
        public object GetLightShape() { return Of.Shape; }
        public object GetLightDistribution() { return Of.Spread; }
        public void SetLightShape(object to) { Of.Document.Wrote("shape"); Of.Shape = to; }
        public void SetLightDistribution(object to) { Of.Document.Wrote("distribution"); Of.Spread = to; }
        public object GetInitialIntensity() { return _intensity; }
        public void SetInitialIntensity(object to) { Of.Document.Wrote("intensity"); _intensity = to; }
        public object GetInitialColor() { return _colour; }
        public void SetInitialColor(object to) { Of.Document.Wrote("colour"); _colour = to; }
        public object GetLossFactor() { return _loss; }
        public void SetLossFactor(object to) { Of.Document.Wrote("loss"); _loss = to; }
        public Color ColorFilter { get { return _filter; } set { Of.Document.Wrote("filter"); _filter = value; } }
        public LightDimmingColor DimmingColor { get { return _dimming; } set { Of.Document.Wrote("dimming"); _dimming = value; } }
    }
    public class LightFamily
    {
        public Document Document;
        public object Shape = new PointLightShape(), Spread = new SphericalLightDistribution();
        public Transform At = Transform.CreateTranslation(new XYZ(0, 0, 0));
        public static LightFamily GetLightFamily(Document doc) { return doc.Light; }
        public int GetNumberOfLightTypes() { return Document.FamilyManager.Types.Count; }
        public string GetLightTypeName(int at) { return Document.FamilyManager.Types[at].Name; }
        public LightType GetLightType(int at) { return Document.FamilyManager.Types[at].Light; }
        public Transform GetLightSourceTransform() { return At; }
        private string Named(object o, string end) { return o.GetType().Name.Replace(end, ""); }
        public LightShapeStyle GetLightShapeStyle() { return (LightShapeStyle)Enum.Parse(typeof(LightShapeStyle), Named(Shape, "LightShape")); }
        public LightDistributionStyle GetLightDistributionStyle() { return (LightDistributionStyle)Enum.Parse(typeof(LightDistributionStyle), Named(Spread, "LightDistribution")); }
        public void SetLightShapeStyle(LightShapeStyle to) { Document.Wrote("shape style"); }
        public void SetLightDistributionStyle(LightDistributionStyle to) { Document.Wrote("distribution style"); }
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
        private static object Run(Document doc, string shape, string distribution, string intensity, string colorTemperature,
            string typeName, string lightLossFactor, string dimming, string colorFilter, string position, string aim)
        {
#line 1 "set-family-light-source/fragment.cs"
%(card)s
#line default
            return new { lightReport, changed, refused = refused ?? "", findings, writes = doc.Writes };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document();
                    doc.Light = new Stand.Lighting.LightFamily { Document = doc };
                    doc.FamilyManager = new FamilyManager { Document = doc };
                    foreach (var name in new[] { "A", "B" })
                        doc.FamilyManager.Types.Add(new FamilyType { Name = name, Light = new Stand.Lighting.LightType { Of = doc.Light } });
                    doc.FamilyManager.Start(doc.FamilyManager.Types[0]);
                    doc.Add(new Element { Category = new Category { Id = new ElementId(BuiltInCategory.OST_LightingFixtureSource) } }, 50);
                    object said = null;
                    try
                    {
                        foreach (var ask in one.EnumerateArray())
                        {
                            Func<string, string> text = key => { JsonElement held; return ask.TryGetProperty(key, out held) ? held.GetString() : ""; };
                            doc.Writes.Clear();
                            if (text("rows") == "none") doc.FamilyManager.NoRows = true;
                            said = Run(doc, text("shape"), text("distribution"), text("intensity"), text("kelvin"), text("type"),
                                text("loss"), text("dimming"), text("filter"), text("position"), text("aim"));
                        }
                    }
                    catch (Exception failure)
                    {
                        said = new { lightReport = "", changed = new string[0], refused = "THREW " + failure.Message, findings = new string[0], writes = doc.Writes };
                    }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

SPOT = dict(shape="circle 200", distribution="spot 30 60")
TYPES = dict(intensity="1500 lm", kelvin="4000 K")
# Each case is the calls made one after another; the last one is judged.
CASES = {
    "first time": [SPOT],
    "the same again": [SPOT, SPOT],
    "one half again": [SPOT, dict(shape="circle 200", distribution="spot 30 50")],
    "a small change": [SPOT, dict(shape="circle 201")],
    "type values as they are": [TYPES],
    "type values, one new": [dict(intensity="1500 lm", kelvin="3000 K")],
    "one type differs": [dict(intensity="2000 lm", type="A"), dict(intensity="2000 lm")],
    "no such rows, as they are": [dict(TYPES, rows="none")],
    "no such rows, the filter as it is": [dict(filter="white", rows="none")],
    "no such rows, one type differs": [dict(kelvin="3000 K", type="B", rows="none"), TYPES],
    "filter as it is": [dict(filter="white")],
    "a filter": [dict(filter="255 240 200")],
    "place as it is": [dict(position="0 0 0")],
}


def judge(said):
    for label in ("first time", "one half again", "a small change", "type values, one new", "one type differs", "a filter",
                  "no such rows, one type differs"):
        one = said[label]
        check(one["changed"] and one["writes"] and not one["refused"], "%s: written - %r %r" % (label, one["changed"], one["refused"]))
    for label in ("the same again", "type values as they are", "filter as it is", "place as it is",
                  "no such rows, as they are", "no such rows, the filter as it is"):
        one = said[label]
        check(not one["writes"] and not one["changed"] and not one["refused"]
              and any(line.startswith("Nothing was changed: ") for line in one["findings"]),
              "%s: nothing written, and said so - %r %r" % (label, one["writes"], one["findings"][:1]))
    one = said["one half again"]
    check(any(line.startswith("Left as it was: the light shape") for line in one["findings"])
          and len(one["changed"]) == 1, "one half again: the shape is said to be left, the distribution changed - %r" % one["changed"])
    one = said["one type differs"]
    check(one["changed"] == ["Initial intensity set on 1 type(s)."] and any("on \"A\"" in line for line in one["findings"]),
          "one type differs: that one is written and the other named - %r" % one["findings"][:1])
    one = said["no such rows, one type differs"]
    check(any("on \"A\"" in line for line in one["findings"]) and one["writes"].count("colour") == 1,
          "no such rows: the type that differs is still told apart, and it alone is written - %r" % one["writes"])
    for label, words in (("type values as they are", "255 255 255 (white, no filter)"), ("a filter", "255 240 200")):
        report = said[label]["lightReport"]
        check("COLOR_FILTER " + words in report and not re.search(r"\b\d{7,}\b", report) and "_CTRL 0" not in report,
              "%s: the filter as red, green and blue, and no bare 0 - %r" % (label, report[-260:]))


if __name__ == "__main__":
    sys.exit(HELPER.main("A light source that already reads as asked is not written again (row 5b-2795)", STAND_INS, HARNESS,
                         {"card": "set-family-light-source"}, CASES, judge))
