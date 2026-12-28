#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a tool leaves out it says why, and what it says is what a modeller reads -
ten cards run whole against a stand-in model.

    python tests/test_the_reason_is_told.py             # this repository
    python tests/test_the_reason_is_told.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2509: APPLY_VIEW_TEMPLATE, CREATE_3D_VIEW, HIDE_ELEMENTS, SET_PIN_STATE,
SET_ELEMENT_WORKSET, OVERRIDE_GRAPHICS_IN_VIEW and COLOR_BY_PARAMETER gave ids, or
"refused True", and no reason. Row 5b-2722: SET_GLOBAL_PARAMETER answered a length
in Revit's internal feet, and said that everything labelled by it had moved where
nothing was. Row 5b-2723: a pinned curtain grid line was refused with "unpin it
first", and no tool gave its id. Row 5b-2973: OVERRIDE_GRAPHICS_IN_VIEW set a look on
elements the view does not show, and did not say that nothing changes on screen.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_stands_where_asked.py: each fragment.cs is compiled whole against a
small stand-in and run on each case. The refusals, the units and the curtain wall
are the stand-in's; what Revit itself says and does is a NEEDS-CHECKING group.
EDIT_CURTAIN_GRID_SEGMENTS is read, not run. Exits 3 when .NET is absent or cannot
build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")


def raw(card):
    with io.open(os.path.join(FRAGMENTS, card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def code(card):
    """The C# with every // line out and its spacing flattened."""
    lines = [line for line in raw(card).splitlines() if not line.lstrip().startswith("//")]
    return re.sub(r"\s+", " ", " ".join(lines))


STAND_INS = r"""
namespace HeronReason.Stand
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
        public ElementId(BuiltInCategory value) { _value = (long)value; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public readonly double X, Y, Z;
        public static readonly XYZ BasisZ = new XYZ(0, 0, 1);
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ Multiply(double by) { return new XYZ(X * by, Y * by, Z * by); }
        public XYZ Normalize() { return Multiply(1 / GetLength()); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator /(XYZ a, double by) { return a.Multiply(1 / by); }
    }
    public class Curve { public XYZ A, B; public XYZ GetEndPoint(int which) { return which == 0 ? A : B; } }
    public class Line : Curve { public XYZ Direction { get { return (B - A).Normalize(); } } }
    public class Arc : Curve { }
    public class CurveArray : List<Curve> { public int Size { get { return Count; } } }
    public class CurveArrArray : List<CurveArray> { }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve; }

    public enum BuiltInCategory { OST_CurtainWallPanels = -2000170, OST_Doors = -2000023 }
    public enum BuiltInParameter { INVALID, ELEM_PARTITION_PARAM, CURTAIN_WALL_PANELS_WIDTH, CURTAIN_WALL_PANELS_HEIGHT }
    public enum StorageType { None, Integer, Double, String, ElementId }
    public enum ViewType { FloorPlan, Schedule, DrawingSheet, ThreeD }
    public enum TemporaryViewMode { TemporaryHideIsolate }
    public enum CheckoutStatus { OwnedByCurrentUser, OwnedByOtherUser, NotOwned }
    public class Category { public ElementId Id; public string Name; }
    public class Definition { public string Name; public ForgeTypeId Kind; public ForgeTypeId GetDataType() { return Kind; } }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; }
    public class BindingMap { public bool Contains(Definition one) { return false; } }
    public class Parameter
    {
        // What a card asks to tell two parameters of one name apart (row 5b-3030).
        private static long _made; public ElementId Id = new ElementId(++_made); public bool IsShared; public Guid GUID; public Element Element;
        public bool IsReadOnly, HasValue = true, Deaf; public StorageType StorageType; public string Text = ""; public int Whole; public double Number;
        public string Throws; public Definition Definition = new InternalDefinition();
        public string AsString() { return Text; }
        public string AsValueString() { return Text; }
        public ElementId AsElementId() { return ElementId.InvalidElementId; }
        public double AsDouble() { return Number; }
        public int AsInteger() { return Whole; }
        public bool Set(int value) { if (Throws != null) throw new InvalidOperationException(Throws); if (!Deaf) Whole = value; return true; }
    }

    public class Element
    {
        public Document Document; public ElementId Id, OwnerViewId = ElementId.InvalidElementId, GroupId = ElementId.InvalidElementId, TypeId = ElementId.InvalidElementId;
        public virtual string Name { get; set; } = "";
        public Category Category; public bool IsValidObject = true, NoHide, Hidden; public string PinWords, OwnedBy; public bool PinDeaf, IsPinned;
        public Parameter Workset; public Location Location;
        public Dictionary<string, List<Parameter>> Held = new Dictionary<string, List<Parameter>>();
        public bool Pinned
        {
            get { return IsPinned; }
            set { if (PinWords != null) throw new InvalidOperationException(PinWords); if (!PinDeaf) IsPinned = value; }
        }
        public ElementId GetTypeId() { return TypeId; }
        // TRUE for one that is hidden already, as Revit answers (2024, 2026-12-28).
        public bool CanBeHidden(View view) { return !NoHide; }
        public bool IsHidden(View view) { return Hidden; }
        public Parameter get_Parameter(BuiltInParameter which) { return which == BuiltInParameter.ELEM_PARTITION_PARAM ? Workset : null; }
        public IList<Parameter> GetParameters(string name) { List<Parameter> found; return Held.TryGetValue(name ?? "", out found) ? found : new List<Parameter>(); }
        public IList<Parameter> GetOrderedParameters() { return Held.Values.SelectMany(p => p).ToList(); }
        public Parameter get_Parameter(Guid guid) { return null; }
        public Parameter LookupParameter(string name) { return GetParameters(name).FirstOrDefault(); }
        public IEnumerable Parameters { get { return Held.Values.SelectMany(p => p).ToList(); } }
    }
    public class ElementType : Element { public string FamilyName = "Curtain Wall"; }
    public class WallType : ElementType { }
    public class Mullion : Element { public Curve LocationCurve; }
    public class Panel : Element { } public class CurtainGridLine : Element { public Curve FullCurve; public CurveArray SkippedSegmentCurves = new CurveArray(); }
    public class CurtainCell { public CurveArrArray CurveLoops; }
    public class CurtainGrid
    {
        public List<ElementId> V = new List<ElementId>(), U = new List<ElementId>(); public CurtainCell Cell;
        public ICollection<ElementId> GetVGridLineIds() { return V; }
        public ICollection<ElementId> GetUGridLineIds() { return U; }
        public ICollection<ElementId> GetPanelIds() { return new List<ElementId>(); }
        public ICollection<ElementId> GetMullionIds() { return new List<ElementId>(); }
        public ICollection<CurtainCell> GetCurtainCells() { return new List<CurtainCell> { Cell }; }
    }
    public class Wall : Element { public bool IsStackedWall; public List<ElementId> Stack = new List<ElementId>(); public IList<ElementId> GetStackedWallMemberIds() { return Stack; } public CurtainGrid CurtainGrid; public WallType WallType = new WallType { Name = "Storefront" }; }
    public class CurtainSystem : Element { public IEnumerable CurtainGrids; }
    public class AssemblyInstance : Element { public List<ElementId> Members = new List<ElementId>(); public ICollection<ElementId> GetMemberIds() { return Members; } }
    public class BeamSystem : Element { public ICollection<ElementId> GetBeamIds() { return new List<ElementId>(); } }
    // One made into parts: its part is duct 2, which the plan shows.
    public static class PartUtils
    {
        public static bool HasAssociatedParts(Document doc, ElementId id) { return doc.GetElement(id).Name == "In parts"; }
        public static ICollection<ElementId> GetAssociatedParts(Document doc, ElementId id, bool withDivided, bool withAll) { return new List<ElementId> { new ElementId(2) }; }
    }
    public class RevitLinkInstance : Element { }
    public class RevitLinkType : ElementType { }
    public class InsulationLiningBase : Element
    {
        public ElementId HostElementId = ElementId.InvalidElementId;
        public static ICollection<ElementId> GetInsulationIds(Document doc, ElementId run)
        { return doc.Model.Values.OfType<InsulationLiningBase>().Where(w => w.HostElementId == run).Select(w => w.Id).ToList(); }
        public static ICollection<ElementId> GetLiningIds(Document doc, ElementId run) { throw new InvalidOperationException("not a duct"); }
    }

    public class Color { public byte Red, Green, Blue; public Color(byte r, byte g, byte b) { Red = r; Green = g; Blue = b; } }
    public class OverrideGraphicSettings
    {
        public bool Halftone; public int Transparency;
        public void SetProjectionLineColor(Color c) { } public void SetCutLineColor(Color c) { }
        public void SetSurfaceForegroundPatternColor(Color c) { } public void SetSurfaceForegroundPatternId(ElementId id) { } public void SetSurfaceForegroundPatternVisible(bool on) { }
        public void SetCutForegroundPatternColor(Color c) { } public void SetCutForegroundPatternId(ElementId id) { } public void SetCutForegroundPatternVisible(bool on) { }
    }
    public class FillPattern { public bool IsSolidFill = true; }
    public class FillPatternElement : Element { public FillPattern GetFillPattern() { return new FillPattern(); } }

    public class View : Element
    {
        public int Scale = 100; public bool IsTemplate, NoOverrides, NoTemporary; public string TemplateWords, NameWords; public bool TemplateDeaf; public ViewType ViewType = ViewType.FloorPlan;
        private ElementId _template = ElementId.InvalidElementId; private string _name = "";
        public HashSet<string> Coloured = new HashSet<string>(), ForNow = new HashSet<string>();
        public bool IsInTemporaryViewMode(TemporaryViewMode mode) { return ForNow.Count > 0; }
        public bool IsElementVisibleInTemporaryViewMode(TemporaryViewMode mode, ElementId id) { return !ForNow.Contains(id.ToString()); }
        public override string Name { get { return _name; } set { if (Document != null && Document.Model.Values.OfType<View>().Any(v => v != this && v.ViewType == ViewType && v.Name == value)) throw new InvalidOperationException("Name must be unique.\r\nParameter name: name"); _name = value; } }
        public ElementId ViewTemplateId
        {
            get { return _template; }
            set { if (TemplateWords != null) throw new InvalidOperationException(TemplateWords); if (!TemplateDeaf) _template = value; }
        }
        public bool IsValidViewTemplate(ElementId id) { return TemplateWords == null; }
        public bool CanUseTemporaryVisibilityModes() { return !NoTemporary; }
        public bool AreGraphicsOverridesAllowed() { return !NoOverrides; }
        public void HideElements(ICollection<ElementId> ids) { foreach (var id in ids) Document.GetElement(id).Hidden = true; }
        public void HideElementsTemporary(ICollection<ElementId> ids) { foreach (var id in ids) ForNow.Add(id.ToString()); }
        public OverrideGraphicSettings GetElementOverrides(ElementId id) { return new OverrideGraphicSettings(); }
        public void SetElementOverrides(ElementId id, OverrideGraphicSettings how)
        {
            if (NoOverrides) throw new InvalidOperationException("The view does not take them.");
            if (Document.GetElement(id).NoHide) throw new InvalidOperationException("This element cannot be overridden.\r\nParameter name: elementId");
            Coloured.Add(id.ToString());
        }
    }
    public class ViewSheet : View { }
    public class View3D : View
    {
        public static View3D CreateIsometric(Document doc, ElementId type)
        {
            if (type.ToString() != "300") throw new ArgumentException("The ElementId viewFamilyTypeId is not a three-dimensional view family type.\r\nParameter name: viewFamilyTypeId");
            var made = doc.Add(301, new View3D { ViewType = ViewType.ThreeD }); made.Name = "3D View 1"; return made;
        }
    }

    public class ForgeTypeId
    {
        public string Kind = "";
        public static bool operator ==(ForgeTypeId a, ForgeTypeId b) { return a.Kind == b.Kind; }
        public static bool operator !=(ForgeTypeId a, ForgeTypeId b) { return a.Kind != b.Kind; }
        public override bool Equals(object other) { return other is ForgeTypeId && this == (ForgeTypeId)other; }
        public override int GetHashCode() { return Kind.GetHashCode(); }
    }
    public static class SpecTypeId
    {
        public static ForgeTypeId Number = new ForgeTypeId { Kind = "number" }, Length = new ForgeTypeId { Kind = "length" }, Text = new ForgeTypeId { Kind = "text" };
        public static class Boolean { public static ForgeTypeId YesNo = new ForgeTypeId { Kind = "yesno" }; }
        public static class Int { public static ForgeTypeId Integer = new ForgeTypeId { Kind = "integer" }; }
    }
    public class Units { }
    public class FormatValueOptions { public bool AppendUnitSymbol; }
    public static class UnitFormatUtils
    {
        // A project in millimetres, whole ones.
        public static string Format(Units units, ForgeTypeId spec, double value, bool forEditing, FormatValueOptions how)
        { return Math.Round(value * 304.8).ToString(System.Globalization.CultureInfo.InvariantCulture) + (how.AppendUnitSymbol ? " mm" : ""); }
    }
    public class ParameterValue { }
    public class DoubleParameterValue : ParameterValue { public double Value; }
    public class IntegerParameterValue : ParameterValue { public int Value; }
    public class StringParameterValue : ParameterValue { public string Value; }
    public class ElementIdParameterValue : ParameterValue { public ElementId Value; }
    public class GlobalParameter : Element
    {
        public ParameterValue Holds; public bool IsReporting, Refuses; public string Formula = ""; public Definition Kind; public int Dimensions;
        public ParameterValue GetValue() { return Holds; }
        public void SetValue(ParameterValue value) { if (Refuses) throw new InvalidOperationException("The value is out of range.\r\nParameter name: value"); Holds = value; }
        public string GetFormula() { return Formula; }
        public Definition GetDefinition() { return Kind; }
        public ISet<ElementId> GetLabeledDimensions() { return new HashSet<ElementId>(Enumerable.Range(1, Dimensions).Select(n => new ElementId(n))); }
        public ICollection<ElementId> GetAffectedElements() { return new List<ElementId>(); }
        public ISet<ElementId> GetAffectedGlobalParameters() { return new HashSet<ElementId>(); }
    }
    public static class GlobalParametersManager
    {
        public static bool AreGlobalParametersAllowed(Document doc) { return true; }
        public static ElementId FindByName(Document doc, string name)
        { var found = doc.Model.Values.OfType<GlobalParameter>().FirstOrDefault(g => g.Name == name); return found == null ? ElementId.InvalidElementId : found.Id; }
    }

    public class Application { public double AngleTolerance = 0.0017; }
    public class Document
    {
        public BindingMap ParameterBindings = new BindingMap();
        public Application Application = new Application(); public bool IsWorkshared; public string Title = "Building";
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public T Add<T>(long id, T one) where T : Element { one.Id = new ElementId(id); one.Document = this; Model[id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public Units GetUnits() { return new Units(); }
        public void Regenerate() { }
    }
    public static class WorksharingUtils
    {
        public static CheckoutStatus GetCheckoutStatus(Document doc, ElementId id, out string owner)
        { owner = doc.GetElement(id).OwnedBy; return owner == null ? CheckoutStatus.NotOwned : CheckoutStatus.OwnedByOtherUser; }
    }
    public static class ElementTransformUtils
    {
        public static void MoveElement(Document doc, ElementId id, XYZ by)
        { var line = (CurtainGridLine)doc.GetElement(id); line.FullCurve = new Line { A = line.FullCurve.A + by, B = line.FullCurve.B + by }; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector(Document doc, ElementId view) : this(doc) { _from = _from.Where(e => !e.Hidden).ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(e => type.IsInstanceOfType(e)).ToList(); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)).ToList(); return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronReason
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronReason.Stand;

    public static class Cards
    {
        static string Ids(IEnumerable<ElementId> all) { return string.Join(",", all.Select(id => id.ToString()).ToArray()); }
        static string Say(IEnumerable<string> all) { return string.Join(" // ", all.ToArray()); }

        // Each answers: how much was done, what was left, the reasons, the card's own no.
        public static object[] Template(Document doc, IList<View> views, ElementId templateId)
        {
#line 1 "apply-view-template/fragment.cs"
//%apply-view-template%
#line default
            return new object[] { applied, Ids(refused), //%why:apply-view-template%, "" };
        }
        public static object[] Isometric(Document doc, ElementId viewFamilyTypeId, string name)
        {
#line 1 "create-3d-view/fragment.cs"
//%create-3d-view%
#line default
            return new object[] { refused ? 0 : 1, named ? "named" : "", //%why:create-3d-view%, "" };
        }
        public static object[] Hide(Document doc, View view, IList<Element> elements, bool permanent)
        {
#line 1 "hide-elements/fragment.cs"
//%hide-elements%
#line default
            return new object[] { hidden, Ids(cannotHide), //%why:hide-elements%, //%problem:hide-elements% };
        }
        public static object[] Pin(Document doc, IList<Element> elements, bool pinned)
        {
#line 1 "set-pin-state/fragment.cs"
//%set-pin-state%
#line default
            return new object[] { changed, Ids(refused), //%why:set-pin-state%, "" };
        }
        public static object[] ToWorkset(Document doc, IList<Element> elements, int worksetId)
        {
#line 1 "set-element-workset/fragment.cs"
//%set-element-workset%
#line default
            return new object[] { moved, Ids(refused), //%why:set-element-workset%, "" };
        }
        public static object[] Look(Document doc, View view, IList<Element> elements, OverrideGraphicSettings overrides, bool linksOnly)
        {
#line 1 "override-graphics-in-view/fragment.cs"
//%override-graphics-in-view%
#line default
            return new object[] { overridden, Ids(skipped), Say(refused), "" };
        }
        public static object[] Colour(Document doc, View view, IList<Element> elements, string parameterName, string colourBand)
        {
#line 1 "color-by-parameter/fragment.cs"
//%color-by-parameter%
#line default
            return new object[] { coloured, Ids(skipped.Concat(ambiguous)), //%why:color-by-parameter%, (refused ?? "") + (coloured == 0 && legend.Count > 0 ? " A LEGEND OF NOTHING" : "") };
        }
        public static object[] Global(Document doc, string parameterName, ParameterValue newValue)
        {
#line 1 "set-global-parameter/fragment.cs"
//%set-global-parameter%
#line default
            return new object[] { changed ? 1 : 0, before + " -> " + after, Say(findings), //%refused:set-global-parameter% };
        }
        public static object[] Report(Document doc, IList<Element> elements, double toleranceMm)
        {
#line 1 "report-curtain-elements/fragment.cs"
//%report-curtain-elements%
#line default
            return new object[] { curtainWallsFound, "", Say(findings), "" };
        }
        public static object[] MoveLine(Document doc, IList<Element> elements, string move, string direction, string lineAt)
        {
#line 1 "move-curtain-grid-line/fragment.cs"
//%move-curtain-grid-line%
#line default
            return new object[] { moved, "", Say(findings), refused };
        }
    }

    public static class Program
    {
        static XYZ Mm(double x, double y, double z) { return new XYZ(x / 304.8, y / 304.8, z / 304.8); }

        static Wall Curtain(Document doc, long id, Curve path)
        {
            // 9000 long, 3000 high: type's lines at 3000 (pinned) and 6000 along it, one of its own 1100 up.
            var grid = new CurtainGrid();
            for (var n = 1; n <= 2; n++)
                grid.V.Add(doc.Add(id + n, new CurtainGridLine { IsPinned = n == 1, FullCurve = new Line { A = Mm(n * 3000, 0, 0), B = Mm(n * 3000, 0, 3000) } }).Id);
            grid.U.Add(doc.Add(id + 3, new CurtainGridLine { FullCurve = new Line { A = Mm(0, 0, 1100), B = Mm(9000, 0, 1100) } }).Id);
            var loop = new CurveArray { new Line { A = Mm(0, 0, 0), B = Mm(9000, 0, 0) }, new Line { A = Mm(9000, 0, 3000), B = Mm(0, 0, 3000) } };
            grid.Cell = new CurtainCell { CurveLoops = new CurveArrArray { loop } };
            return doc.Add(id, new Wall { Name = "Storefront", CurtainGrid = grid, Location = new LocationCurve { Curve = path } });
        }

        // Ducts 1 to 5: 1 and 2 plain, 3 will not be hidden, pinned or overridden, 4 is somebody else's, 5 keeps
        // its pin and its workset whatever it is told. 6 is 1's insulation, and will not be overridden either.
        static Document Made(bool shared)
        {
            var doc = new Document { IsWorkshared = shared };
            var ducts = new Category { Id = new ElementId(-10), Name = "Ducts" };
            for (var n = 1; n <= 5; n++)
            {
                var duct = doc.Add(n, new Element { Name = "Duct", Category = ducts, NoHide = n == 3, PinDeaf = n == 5, OwnedBy = n == 4 ? "a colleague" : null,
                    PinWords = n == 3 ? "This element cannot be pinned.\r\nParameter name: pinned" : null,
                    Workset = !shared ? null : new Parameter { StorageType = StorageType.Integer, Whole = 1, IsReadOnly = n == 4, Deaf = n == 5,
                        Throws = n == 3 ? "The workset is not editable.\r\nParameter name: value" : null } });
                duct.Held["System"] = new List<Parameter> { new Parameter { StorageType = StorageType.String, Text = n < 3 ? "Supply" : "Return" } };
                if (n == 2) duct.Held["Mark"] = new List<Parameter> { new Parameter { StorageType = StorageType.String }, new Parameter { StorageType = StorageType.String } };
                else duct.Held["Mark"] = new List<Parameter> { new Parameter { StorageType = StorageType.String, Text = "D" } };
            }
            doc.Add(6, new InsulationLiningBase { HostElementId = new ElementId(1), NoHide = true, Category = ducts });
            doc.Add(7, new Element { Name = "Duct", Category = ducts, Hidden = true });
            doc.Add(10, new Element { Name = "Duct on another level", Category = ducts, Hidden = true });
            doc.Add(11, new AssemblyInstance { Hidden = true, Members = { new ElementId(2) } });
            doc.Add(12, new Wall { Hidden = true, IsStackedWall = true, Stack = { new ElementId(2) } });
            doc.Add(13, new Element { Name = "In parts", Hidden = true });
            doc.Add(9, new RevitLinkInstance { TypeId = new ElementId(8) });
            doc.Add(8, new RevitLinkType { Name = "Structure.rvt" });
            doc.Add(20, new View()).Name = "Plan";
            doc.Add(21, new View { ViewType = ViewType.Schedule, NoOverrides = true, NoTemporary = true, TemplateWords = "This view does not take the template.\r\nParameter name: value" }).Name = "Duct Schedule";
            doc.Add(22, new View { IsTemplate = true }).Name = "Coordination";
            doc.Add(23, new View { TemplateDeaf = true }).Name = "Deaf plan";
            doc.Add(24, new ViewSheet { ViewType = ViewType.DrawingSheet }).Name = "Sheet";
            doc.Add(26, new View { ViewType = ViewType.ThreeD }).Name = "Services 3D";
            doc.Add(27, new View3D { ViewType = ViewType.ThreeD }).Name = "Clash 3D";
            doc.Add(25, new Element { OwnerViewId = new ElementId(24), Name = "Title block" });
            Curtain(doc, 100, new Line { A = Mm(0, 0, 0), B = Mm(9000, 0, 0) });
            Curtain(doc, 200, new Arc { A = Mm(0, 0, 0), B = Mm(9000, 0, 0) });
            var length = new Definition { Kind = SpecTypeId.Length };
            doc.Add(401, new GlobalParameter { Name = "Bay", Kind = length, Holds = new DoubleParameterValue { Value = 1500 / 304.8 }, Dimensions = 2 });
            doc.Add(402, new GlobalParameter { Name = "Free", Kind = length, Holds = new DoubleParameterValue { Value = 1500 / 304.8 } });
            doc.Add(403, new GlobalParameter { Name = "Factor", Kind = new Definition { Kind = SpecTypeId.Number }, Holds = new DoubleParameterValue { Value = 1.5 } });
            doc.Add(404, new GlobalParameter { Name = "Show", Kind = new Definition { Kind = SpecTypeId.Boolean.YesNo }, Holds = new IntegerParameterValue { Value = 0 } });
            doc.Add(405, new GlobalParameter { Name = "Stuck", Kind = length, Holds = new DoubleParameterValue { Value = 1500 / 304.8 }, Refuses = true });
            doc.Add(406, new GlobalParameter { Name = "Worked out", Kind = length, Holds = new DoubleParameterValue { Value = 1500 / 304.8 }, Formula = "Bay * 2" });
            return doc;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var card = one[0].GetString();
                    var way = one[2].GetString();
                    var doc = Made(way != "not shared");
                    var given = one[1].GetString().Split(',').Where(n => n.Length > 0).Select(n => doc.Model[n]).ToList();
                    Func<string, View> view = n => (View)doc.Model[n];
                    object[] said;
                    try
                    {
                        said = card == "template" ? Cards.Template(doc, given.Cast<View>().ToList(), new ElementId(22))
                            : card == "3d" ? Cards.Isometric(doc, new ElementId(long.Parse(way.Split('|')[0])), way.Split('|')[1])
                            // "20|now|good": hidden for now first, then for good. The last call answers.
                            : card == "hide" ? way.Split('|').Skip(1).Select(how => Cards.Hide(doc, view(way.Split('|')[0]), given, how == "good")).ToList().Last()
                            : card == "pin" ? Cards.Pin(doc, given, true)
                            : card == "workset" ? Cards.ToWorkset(doc, given, 7)
                            : card == "look" ? Cards.Look(doc, view("20"), given, new OverrideGraphicSettings { Halftone = true }, way == "links")
                            : card == "colour" ? Cards.Colour(doc, view(way.Split('|')[0]), given, way.Split('|')[1], "vivid")
                            : card == "global" ? Cards.Global(doc, way, way == "Show" ? new IntegerParameterValue { Value = 1 }
                                : (ParameterValue)new DoubleParameterValue { Value = way == "Factor" ? 2.25 : 1800 / 304.8 })
                            : card == "report" ? Cards.Report(doc, given, 5)
                            : Cards.MoveLine(doc, given, "300", way.Split('|')[0], way.Split('|')[1]);
                    }
                    catch (Exception failure) { said = new object[] { -1, "", "THREW " + failure.Message, "" }; }
                    Console.WriteLine(JsonSerializer.Serialize(new { count = said[0], left = said[1], words = said[2], no = said[3] }));
                }
            return 0;
        }
    }
}
"""

# In COLOR_BY_PARAMETER ids come value by value, so "Return" stands before "Supply".
# label: (case, how many done, what was left or the values, [words that are said], [words that are not], the card's own no)
CASES = {
    "template, on a plan, a schedule, a template and one that will not hold it": (["template", "20,21,22,23", ""], 1, "21,22,23",
        ["1 view(s) not given the template - this template is not one that a view of the kind Schedule can take - Revit refused it: "
         "This view does not take the template: id 21", "a view template itself, and a template is not applied to a template: id 22",
         "does not have it when it is read back: id 23"], ["Parameter name"], ""),
    "template, on a plan": (["template", "20", ""], 1, "", [], [], ""),
    "3D view, a new name": (["3d", "", "300|Coordination 3D"], 1, "named", [], [], ""),
    "3D view, a name that only a plan has": (["3d", "", "300|Plan"], 1, "named", [], [], ""),
    "3D view, a name another 3D view has (row 5b-2652)": (["3d", "", "300|Clash 3D"], 0, "",
        ["no 3D view was made - the name 'Clash 3D' is taken: the 3D view 'Clash 3D' with id 27 has it"], ["was made and is called"], ""),
    "3D view, a name Revit will not take": (["3d", "", "300|Services 3D"], 1, "",
        ["the 3D view was made and is called '3D View 1', not 'Services 3D' - Revit refused it: Name must be unique"], ["Parameter name"], ""),
    "3D view, of a type that is not one": (["3d", "", "20|Coordination 3D"], 0, "",
        ["no 3D view was made - Revit refused it: The ElementId viewFamilyTypeId is not a three-dimensional view family type"], [], ""),
    "hide, two ducts and one that cannot be": (["hide", "1,2,3", "20|now"], 2, "3", ["1 element(s) not hidden - Revit does not let it be hidden in this view (Ducts): id 3"], [], ""),
    "hide, on a sheet, its title block and a duct": (["hide", "25,1", "24|now"], 1, "1", ["it is not drawn on this sheet"], [], ""),
    "hide, on a sheet, ducts alone": (["hide", "1,2", "24|now"], 0, "1,2", ["2 element(s) not hidden", "id 1, 2"], [], "Nothing was hidden in 'Sheet' - not one of the 2"),
    "hide for now, in a schedule": (["hide", "1", "21|now"], 0, "", [], [], "'Duct Schedule' is a view of the kind Schedule, which takes no temporary hide"),
    "hide, one that is hidden already": (["hide", "7", "20|now"], 0, "7", ["1 element(s) not hidden - it is hidden in this view already: id 7"], [], ""),
    "hide for now, twice": (["hide", "1,2", "20|now|now"], 0, "1,2", ["2 element(s) not hidden - it is hidden in this view already: id 1, 2"], [], ""),
    "hide for good, twice": (["hide", "1,2", "20|good|good"], 0, "1,2", ["2 element(s) not hidden - it is hidden in this view already: id 1, 2"], [], ""),
    "hide for good what is hidden for now": (["hide", "1,2", "20|now|good"], 2, "", [], [], ""),
    "hide for now, one of the two hidden already": (["hide", "2,7", "20|now"], 1, "7", ["hidden in this view already: id 7"], [], ""),
    "hide nothing": (["hide", "", "20|now"], 0, "", [], [], ""),
    "pin, one Revit refuses and one that does not hold it": (["pin", "1,3,5", ""], 1, "3,5",
        ["1 element(s) not pinned - Revit refused it: This element cannot be pinned: id 3", "still not pinned when it is read back: id 5"], ["Parameter name"], ""),
    "workset, a colleague's, a refused and a deaf one": (["workset", "1,3,4,5", ""], 1, "3,4,5",
        ["Revit refused it: The workset is not editable: id 3", "a colleague holds it in the shared model", "not on it when it is read back: id 5"], [], ""),
    "workset, a model that is not shared": (["workset", "1,2", "not shared"], 0, "1,2", ["2 element(s) not moved - this model is not workshared, so it has no worksets: id 1, 2"], [], ""),
    "look, links only, two ducts and a link": (["look", "1,2,9", "links"], 1, "1,2",
        ["2 element(s) in 'Plan' left as they were - not a linked model, and only links were asked for: id 1, 2"], [], ""),
    "look, one Revit refuses, and an insulation": (["look", "1,3", ""], 1, "3",
        ["Revit refused the override: This element cannot be overridden: id 3", "insulation or lining whose run took the look", "id 6"], ["Parameter name"], ""),
    "look, a plain duct": (["look", "2", ""], 1, "", [], [], ""),
    "look, three of which the plan shows one (row 5b-2973)": (["look", "2,7,10", ""], 3, "",
        ["2 of them are not shown in 'Plan' now (id 7, 10), so nothing changes on it there"], [], ""),
    "look, one the plan does not show": (["look", "10", ""], 1, "", ["1 of them is not shown in 'Plan' now (id 10)"], [], ""),
    "look, an assembly and a stacked wall whose pieces are shown": (["look", "11,12", ""], 2, "", [], [], ""),
    "look, one shown as its parts": (["look", "13", ""], 1, "", ["whether 'Plan' shows 1 of them could not be told (id 13)"], ["not shown"], ""),
    "colour, one Revit refuses": (["colour", "2,3", "20|System"], 1, "3", ["1 element(s) not coloured - Revit refused the colour: This element cannot be overridden: id 3"], [], ""),
    "colour, one with the name twice": (["colour", "2,4", "20|Mark"], 1, "2", ["it carries two or more parameters called 'Mark'"], [], ""),
    "colour, in a schedule": (["colour", "2,4", "21|System"], 0, "4,2", ["'Duct Schedule' is a view of the kind Schedule, which takes no colour of its own: id 4, 2"], [], "NOTHING WAS COLOURED"),
    "global, a length that two dimensions follow": (["global", "", "Bay"], 1, "1500 mm -> 1800 mm",
        ["changed from 1500 mm to 1800 mm. It drives 2 dimension(s) labelled by it, 0 element(s)"], ["internal unit", "nothing in the model moved"], ""),
    "global, a length nothing follows": (["global", "", "Free"], 1, "1500 mm -> 1800 mm", ["0 dimension(s) labelled by it", "so nothing in the model moved"], ["EVERYTHING"], ""),
    "global, a plain number": (["global", "", "Factor"], 1, "1.5 -> 2.25", [], ["mm"], ""),
    "global, a yes or no": (["global", "", "Show"], 1, "No -> Yes", [], [], ""),
    "global, one Revit refuses": (["global", "", "Stuck"], 0, "1500 mm -> 1500 mm", ["The value is out of range. It still reads 1500 mm"], ["Parameter name"], "Revit did not take the value"),
    "global, one a formula works out": (["global", "", "Worked out"], 0, "1500 mm -> 1500 mm", [], [], "is driven by the formula Bay * 2"),
    "curtain wall, its lines": (["report", "100", ""], 1, "",
        ["grid: 2 vertical line(s), 1 horizontal line(s)", "vertical, mm from the wall's start: 3000 (id 101, pinned), 6000 (id 102)",
         "horizontal, mm above the wall's base: 1100 (id 103)"], [], ""),
    "curtain wall, a curved one": (["report", "200", ""], 1, "", ["vertical: id 201 (pinned), id 202", "horizontal: id 203", "measured on a straight curtain wall only"], ["3000 ("], ""),
    "grid line, the pinned one": (["line", "100", "vertical|3000"], 0, "", [], [], "the vertical line at 3000 mm (id 101) of curtain wall 100"),
    "grid line, its own": (["line", "100", "horizontal|1100"], 1, "", ["the horizontal line from 1100 to 1400 mm"], [], ""),
}
RUN_WHOLE = ("apply-view-template", "create-3d-view", "hide-elements", "set-pin-state", "set-element-workset",
             "override-graphics-in-view", "color-by-parameter", "set-global-parameter", "report-curtain-elements", "move-curtain-grid-line")


def build_and_run(tfm, work):
    text = STAND_INS + HARNESS
    for card in RUN_WHOLE:
        # A version before its reasons is run too, so that it can be seen to FAIL.
        text = text.replace("//%why:" + card + "%", "Say(refusedWhy)" if "var refusedWhy" in code(card) else '""')
        text = text.replace("//%problem:" + card + "%", "problem" if "var problem" in code(card) else '""')
        text = text.replace("//%refused:" + card + "%", "refused" if "var refused" in code(card) else '""')
        text = text.replace("//%" + card + "%", raw(card))
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump([case[0] for case in CASES.values()], fh)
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
    if ran.returncode != 0 or len(lines) != len(CASES):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def main():
    print("What is left out says why (rows 5b-2509, 5b-2722 and 5b-2723)")
    segments = code("edit-curtain-grid-segments")
    check('string.Format("the {0} line at {1} mm (id {2})"' in segments and "(SET_PIN_STATE, by {6})" in segments,
          "edit-curtain-grid-segments: a pinned line is refused by its id (read, not run)")

    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-reason-")
    try:
        answers = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(answers is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        return 1
    for label, answer in zip(CASES, answers):
        case, count, left, words, never, no = CASES[label]
        check(answer["count"] == count and answer["left"] == left, "%s: %d done, [%s] - %r" % (label, count, left, answer))
        missing = [one for one in words if one not in answer["words"]]
        check(not missing, "%s: the reason is said - missing %r" % (label, missing))
        if not words and case[0] not in ("global", "report", "line"):
            check(not answer["words"], "%s: no reason is made up - %r" % (label, answer["words"]))
        if never:
            check(not [one for one in never if one in answer["words"]], "%s: and nothing else is - %r" % (label, never))
        check(no in answer["no"] and (no or not answer["no"]), "%s: a refusal is one only when nothing was done - %r" % (label, answer["no"]))
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
