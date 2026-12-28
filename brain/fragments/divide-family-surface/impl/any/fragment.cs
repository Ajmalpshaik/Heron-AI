// NOT STANDALONE. Assumes `doc`, `form`, `face`, `uGrid`, `vGrid` and
// `pattern` are in scope; leaves `surfaceId`, `divided`, `notAFamily`,
// `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// DIVIDE SURFACE - the conceptual Family Editor's tool that lays a U and a V
// grid on a face of a form, so a pattern-based panel family can fill every
// cell: a facade's panels on a mass, a canopy's glazing. DividedSurface.Create,
// then each direction's spacing rule.
//
// THE FORM IS NAMED BY ITS ID - the one CREATE_CONCEPTUAL_FORM gave back - and
// THE FACE BY WHICH WAY IT FACES: top, bottom, front, back, left or right, or
// "largest" (the default). A face that cannot be divided, or already is, is
// refused by name.
//
// EACH GRID IS A NUMBER OR A DISTANCE: "10" is Revit's Number for that
// direction, "1500 mm" a fixed distance; empty leaves Revit's default layout.
// Both are centred, unrotated, with no offset.
//
// THE PATTERN OR PANEL, optional: a tile pattern by name ("Rectangle",
// "Hexagon") or a loaded pattern-based panel family's type ("Panel : Glass"),
// chosen from the types Revit lists as valid for this surface. A name Revit
// does not offer is REFUSED, naming what it does offer, and nothing is kept
// (version 3).
//
// READ BACK, ALL OR NOTHING: the surface's host, each direction's layout,
// number or distance, and its type are read again; one that does not read as
// asked THROWS, and the host rolls the whole call back.
//
// VERSION 2 (2026-11-20, row 5b-303): EACH RULE AS ASKED, AND REVIT'S GRIDLINE
// COUNTS UNDER REVIT'S OWN NAMES - "U rule: Number 20; V rule: Number 4;
// Revit counts 7 U-gridlines and 23 V-gridlines". Version 1 printed each count
// beside a rule ("U number 20, 7 gridline(s)"), pairing USpacingRule with
// NumberOfUGridlines; on a Revit 2024 mass each count moved with the OTHER
// rule's value, so that pairing told the modeller something false. The rules
// are still written uGrid to USpacingRule and vGrid to VSpacingRule, and read
// back the same way. Which rule makes which gridlines, and whether Number
// counts divisions or lines, is NEEDS-CHECKING BV21's to settle by eye; a
// finding says so, and no count is paired with a rule until it is.
//
// VERSION 3 (2026-11-23, row 5b-1989): A PATTERN REVIT DOES NOT OFFER IS
// REFUSED, NOT THROWN. The division is made inside a SubTransaction; the
// pattern is looked up the moment the surface exists, and a name Revit does
// not offer - or one naming two types - rolls that SubTransaction back and
// comes back as `refused`, "Nothing was divided. No pattern or panel called
// ... - Revit offers ...". Version 2 threw there, so a wrong name failed the
// whole call instead of being refused. Whether GetValidTypes reads the same
// inside the SubTransaction, and the rollback leaves the form's face as it
// was, is NEEDS-CHECKING Group PY's to see in Revit.
//
// VERSION 4 (2026-12-28, rows 5b-2793 and 5b-2794): the form is named by its
// UniqueId OR by its plain element number, and a face that is already divided
// is said to be - with its surface and the tool that changes it - where
// version 3 said the form had no face that way. "largest" still takes the
// largest face not yet divided, and now says those words.

var findings = new List<string>();
var surfaceId = "";
var divided = "";
var notAFamily = false;
string refused = null;

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 1).ToString(invariant);
Func<string, string> squash = text =>
    new string((text ?? "").ToLowerInvariant().Where(c => char.IsLetterOrDigit(c)).ToArray());

var problems = new List<string>();
Element host = null;
Reference chosenFace = null;
var faceWords = "";
// Each grid asked for: (is a number, the number, the distance in feet) or null.
Tuple<bool, int, double> uAsked = null;
Tuple<bool, int, double> vAsked = null;
var patternWord = (pattern ?? "").Trim();

Func<string, string, Tuple<bool, int, double>> gridOf = (text, letter) =>
{
    var t = (text ?? "").Trim().ToLowerInvariant();
    if (t.Length == 0) return null;
    var isDistance = t.EndsWith("mm");
    var digits = isDistance ? t.Substring(0, t.Length - 2).Trim() : t;
    double value;
    if (!double.TryParse(digits, System.Globalization.NumberStyles.Float, invariant, out value)
        || double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
    {
        problems.Add("\"" + text.Trim() + "\" is not a " + letter + " grid - a number, \"10\", or a distance, \"1500 mm\".");
        return null;
    }
    if (!isDistance && (value != Math.Floor(value) || value > 1000))
    {
        problems.Add("\"" + text.Trim() + "\" is not a whole number of " + letter + " divisions from 1 to 1000; a distance "
            + "ends in mm.");
        return null;
    }
    return isDistance ? Tuple.Create(false, 0, value / 304.8) : Tuple.Create(true, (int)value, 0.0);
};

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front, \"" + doc.Title + "\", is a project, not a family open in the Family Editor. "
        + "A surface is divided inside a mass, adaptive or pattern-based family - open it first.";
}
else
{
    var family = doc.OwnerFamily;
    var conceptual = false;
    var adaptive = false;
    var panel = false;
    try { conceptual = family != null && family.IsConceptualMassFamily; } catch (Exception) { }
    try { adaptive = family != null && AdaptiveComponentFamilyUtils.IsAdaptiveComponentFamily(family); } catch (Exception) { }
    // A curtain-panel family counts only WITH reference points - the pattern-based
    // kind; a classic curtain wall panel holds none (the rule REPORT_FAMILY_TEMPLATE
    // reads, since the flag alone is not trusted to tell the two apart).
    try
    {
        panel = family != null && family.IsCurtainPanelFamily
            && new FilteredElementCollector(doc).OfClass(typeof(ReferencePoint)).GetElementCount() > 0;
    }
    catch (Exception) { }
    if (!conceptual && !adaptive && !panel)
        problems.Add("This family is not a mass, an adaptive component or a pattern-based panel - Revit divides "
            + "surfaces only in those (REPORT_FAMILY_TEMPLATE says which this is).");

    // THE FORM BY EITHER ID (version 4, row 5b-2793): its UniqueId, or the plain
    // number Revit shows and Heron's run record prints. The number is compared
    // with what each form's id prints, so no id is built from a number.
    var formWord = (form ?? "").Trim();
    try { host = doc.GetElement(formWord); } catch (Exception) { host = null; }
    if (host == null)
        host = new FilteredElementCollector(doc).OfClass(typeof(Form)).FirstOrDefault(f => f.Id.ToString() == formWord);
    if (host == null || !(host is Form))
        problems.Add("\"" + formWord + "\" is not the id of a form in this family - CREATE_CONCEPTUAL_FORM gives "
            + "one back, and Revit's own element number is taken too.");

    uAsked = gridOf(uGrid, "U");
    vAsked = gridOf(vGrid, "V");

    // THE FACE: every face of the form that Revit says can be divided, then the
    // one facing the way asked.
    if (host is Form)
    {
        var faces = new List<Tuple<Face, XYZ>>();
        // THE FACES ALREADY DIVIDED (version 4, row 5b-2794). Revit's own test
        // says no to one, so version 3 dropped it here and then answered "No
        // face of this form faces top" about a form with a divided top. Each is
        // kept with its surface and which way it faces - null where Revit will
        // not say, and then the answer says that.
        var taken = new List<Tuple<DividedSurface, XYZ>>();
        Func<Face, XYZ> facingOf = f =>
        {
            try
            {
                var box = f.GetBoundingBox();
                return f.ComputeNormal(new UV((box.Min.U + box.Max.U) / 2, (box.Min.V + box.Max.V) / 2));
            }
            catch (Exception) { return null; }
        };
        var geometry = host.get_Geometry(new Options { ComputeReferences = true });
        if (geometry != null)
            foreach (GeometryObject piece in geometry)
            {
                var body = piece as Solid;
                if (body == null) continue;
                foreach (Face f in body.Faces)
                {
                    if (f.Reference == null) continue;
                    if (DividedSurface.CanBeDivided(doc, f.Reference)) { faces.Add(Tuple.Create(f, facingOf(f))); continue; }
                    DividedSurface on = null;
                    try { on = DividedSurface.GetDividedSurfaceForReference(doc, f.Reference); } catch (Exception) { }
                    if (on != null) taken.Add(Tuple.Create(on, facingOf(f)));
                }
            }
        // And one whose face the form no longer shows: found from the surface.
        foreach (DividedSurface on in new FilteredElementCollector(doc).OfClass(typeof(DividedSurface)))
        {
            if (on.Host == null || on.Host.Id != host.Id || taken.Any(t => t.Item1.Id == on.Id)) continue;
            Face under = null;
            try { under = host.GetGeometryObjectFromReference(on.HostReference) as Face; } catch (Exception) { }
            taken.Add(Tuple.Create(on, under == null ? null : facingOf(under)));
        }
        Func<DividedSurface, string> surfaceWords = s => "surface " + s.Id + " (" + s.UniqueId + ")";
        const string changeIt = "Its grid and its pattern are changed by SET_DIVIDED_SURFACE_LAYOUT, not by dividing it again.";
        var said = squash(face);
        if (said.Length == 0) said = "largest";
        var ways = new Dictionary<string, XYZ>
        {
            { "top", XYZ.BasisZ }, { "bottom", XYZ.BasisZ.Negate() }, { "front", XYZ.BasisY.Negate() },
            { "back", XYZ.BasisY }, { "left", XYZ.BasisX.Negate() }, { "right", XYZ.BasisX },
        };
        List<Tuple<Face, XYZ>> fits;
        if (said == "largest") fits = faces.OrderByDescending(f => f.Item1.Area).Take(1).ToList();
        else if (ways.ContainsKey(said))
            fits = faces.Where(f => f.Item2 != null && f.Item2.DotProduct(ways[said]) > 0.7)
                .OrderByDescending(f => f.Item1.Area).Take(1).ToList();
        else
        {
            problems.Add("\"" + face + "\" is not a face - top, bottom, front, back, left, right or largest.");
            fits = new List<Tuple<Face, XYZ>>();
        }
        Func<XYZ, string> wayWords = n => "(" + Math.Round(n.X, 2).ToString(invariant) + ", "
            + Math.Round(n.Y, 2).ToString(invariant) + ", " + Math.Round(n.Z, 2).ToString(invariant) + ")";
        var takenThere = said == "largest" ? taken : !ways.ContainsKey(said) ? new List<Tuple<DividedSurface, XYZ>>()
            : taken.Where(t => t.Item2 != null && t.Item2.DotProduct(ways[said]) > 0.7).ToList();
        if (fits.Count == 0 && takenThere.Count > 0)
            problems.Add((said == "largest" ? "Every face of this form that can be divided is already divided - "
                    : "The " + said + " face of this form is already divided - ")
                + string.Join(", ", takenThere.Select(t => surfaceWords(t.Item1))) + ". " + changeIt);
        else if (faces.Count == 0 && taken.Count == 0)
            problems.Add("No face of this form can be divided, by Revit's own test.");
        else if (fits.Count == 0 && problems.Count == 0)
            problems.Add("No face of this form faces " + said + (faces.Count == 0 ? "" : " - its faces that can be divided face "
                + string.Join(", ", faces.Where(f => f.Item2 != null).Select(f => wayWords(f.Item2)).Distinct()))
                + (taken.Count == 0 ? "" : ". Already divided: " + string.Join(", ", taken.Select(t => surfaceWords(t.Item1)
                    + (t.Item2 == null ? ", whose facing Revit would not give" : ", facing " + wayWords(t.Item2)))))
                + ".");
        else if (fits.Count == 1)
        {
            chosenFace = fits[0].Item1.Reference;
            faceWords = (said == "largest" ? "its largest face" : "its " + said + " face")
                + (takenThere.Count > 0 ? " not yet divided" : "") + ", "
                + Math.Round(fits[0].Item1.Area * 0.09290304, 3).ToString(invariant) + " m2";
            var already = DividedSurface.GetDividedSurfaceForReference(doc, chosenFace);
            if (already != null)
                problems.Add("That face is already divided - " + surfaceWords(already) + ". " + changeIt);
        }
    }

    if (problems.Count > 0) refused = "Nothing was divided. " + string.Join(" ", problems.Distinct());
}

// ---------------------------------------------------------------------------
// DIVIDE, SET EACH GRID AND THE PATTERN, THEN READ IT ALL BACK
// ---------------------------------------------------------------------------

// THE WHOLE DIVISION IS MADE INSIDE A SUBTRANSACTION (version 3, row 5b-1989).
// The pattern can only be checked against the types Revit offers once a
// divided surface exists - GetValidTypes is the surface's own - so a name it
// does not offer used to THROW after the surface was made, and the call failed
// and was rolled back: a failure, not a refusal. Now the surface is made, the
// pattern is looked up FIRST, and a miss rolls the SubTransaction back and is
// REFUSED in a sentence naming what Revit offers, with nothing kept. Anything
// that throws still throws, and the SubTransaction is rolled back on the way
// out so the host's own rollback finds it closed.
if (refused == null)
{
    var trial = new SubTransaction(doc);
    try
    {
        trial.Start();
        DividedSurface surface;
        try { surface = DividedSurface.Create(doc, chosenFace); }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit would not divide " + faceWords + ": " + ex.Message + " The call "
                + "failed, and Heron rolls the whole call back.");
        }
        if (surface == null)
            throw new InvalidOperationException("Revit made no divided surface. The call failed, and Heron rolls the whole "
                + "call back.");

        // THE PATTERN OR PANEL, from the types Revit lists as valid for it - looked
        // up before anything else is set, so a name Revit does not offer is refused.
        Func<Element, string> typeName = e =>
        {
            var symbol = e as FamilySymbol;
            return symbol != null && symbol.Family != null ? symbol.Family.Name + " : " + symbol.Name : e.Name;
        };
        Element wantedType = null;
        if (patternWord.Length > 0)
        {
            var valid = surface.GetValidTypes().Select(id => doc.GetElement(id)).Where(e => e != null).ToList();
            var wanted = valid.Where(e => squash(typeName(e)) == squash(patternWord)).ToList();
            if (wanted.Count == 0) wanted = valid.Where(e => squash(e.Name) == squash(patternWord)).ToList();
            if (wanted.Count == 1) wantedType = wanted[0];
            else
                refused = "Nothing was divided. " + (wanted.Count == 0
                    ? "No pattern or panel called \"" + patternWord + "\" is offered for this surface"
                    : "\"" + patternWord + "\" names " + wanted.Count + " types, so which one is meant is not known")
                    + " - Revit offers " + (valid.Count == 0 ? "none"
                        : string.Join(", ", valid.Select(typeName).Take(20)) + (valid.Count > 20 ? ", and "
                            + (valid.Count - 20) + " more" : ""))
                    + ". A panel family is loaded into this family first (LOAD_FAMILY).";
        }

        if (refused != null)
        {
            trial.RollBack();
        }
        else
        {
            Action<SpacingRule, Tuple<bool, int, double>, string> lay = (rule, asked, letter) =>
            {
                if (asked == null) return;
                try
                {
                    if (asked.Item1) rule.SetLayoutFixedNumber(asked.Item2, SpacingRuleJustification.Center, 0, 0);
                    else rule.SetLayoutFixedDistance(asked.Item3, SpacingRuleJustification.Center, 0, 0);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("Revit would not lay the " + letter + " grid out as asked: " + ex.Message
                        + " The call failed, and Heron rolls the whole call back.");
                }
            };
            lay(surface.USpacingRule, uAsked, "U");
            lay(surface.VSpacingRule, vAsked, "V");

            if (wantedType != null)
            {
                try { surface.ChangeTypeId(wantedType.Id); }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("Revit would not give the surface " + typeName(wantedType) + ": "
                        + ex.Message + " The call failed, and Heron rolls the whole call back.");
                }
            }

            doc.Regenerate();

            // READ BACK.
            if (surface.Host == null || surface.Host.Id != host.Id)
                throw new InvalidOperationException("The divided surface does not read as hosted by the form named. The call "
                    + "failed, and Heron rolls the whole call back.");
            // EACH RULE IN ITS OWN WORDS, WITH NO GRIDLINE COUNT BESIDE IT (version 2):
            // which rule makes which of Revit's U- and V-gridlines is BV21's to settle.
            Func<SpacingRule, Tuple<bool, int, double>, string, string> readBack = (rule, asked, letter) =>
            {
                var reads = rule.Layout == SpacingRuleLayout.FixedNumber ? "Number " + rule.Number
                    : rule.Layout == SpacingRuleLayout.FixedDistance ? mm(rule.Distance) + " mm apart"
                    : rule.Layout.ToString();
                if (asked != null)
                {
                    var right = asked.Item1
                        ? rule.Layout == SpacingRuleLayout.FixedNumber && rule.Number == asked.Item2
                        : rule.Layout == SpacingRuleLayout.FixedDistance && Math.Abs(rule.Distance - asked.Item3) < 0.5 / 304.8;
                    if (!right)
                        throw new InvalidOperationException("The " + letter + " rule reads " + reads + ", not "
                            + (asked.Item1 ? "Number " + asked.Item2 : mm(asked.Item3) + " mm apart") + " as asked. The call "
                            + "failed, and Heron rolls the whole call back.");
                }
                return letter + " rule: " + reads;
            };
            var uRow = readBack(surface.USpacingRule, uAsked, "U");
            var vRow = readBack(surface.VSpacingRule, vAsked, "V");
            var countsRow = "Revit counts " + surface.NumberOfUGridlines + " U-gridlines and " + surface.NumberOfVGridlines
                + " V-gridlines";
            var typeNow = doc.GetElement(surface.GetTypeId());

            surfaceId = surface.UniqueId;
            divided = "Divided " + faceWords + " of form " + host.UniqueId + ": " + uRow + "; " + vRow + "; " + countsRow
                + (typeNow == null ? "" : "; pattern " + (typeNow is FamilySymbol && ((FamilySymbol)typeNow).Family != null
                    ? ((FamilySymbol)typeNow).Family.Name + " : " + typeNow.Name : typeNow.Name)) + " - surface " + surface.UniqueId
                + ", read back.";
            findings.Add(divided);
            findings.Add("Which rule makes which gridlines is not settled, so Revit's two counts are given under its own names "
                + "and not beside a rule: on a test mass the U-gridline count moved with the V rule and the V-gridline count "
                + "with the U rule. NEEDS-CHECKING BV21 settles it by eye in the Family Editor, and whether Number counts the "
                + "divisions or the lines between them. A pattern-based panel family of the same tile pattern fills the "
                + "cells: PATTERN-BASED-FAMILY-CREATION builds one.");
            trial.Commit();
        }
    }
    finally
    {
        if (trial.HasStarted() && !trial.HasEnded()) trial.RollBack();
    }
}

if (refused != null) findings.Add(refused);
