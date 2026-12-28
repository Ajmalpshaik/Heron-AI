// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `preferTopFace` and
// `leaderOffsetMm` are in scope; leaves `placed`, `notShown`, `refused` and
// `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// WHICH FACE IS PICKED IS THE ANSWER, AND REVIT OFFERS THE WRONG ONE FIRST. A
// floor hands back its BOTTOM face before its top, so first-planar-face-wins
// annotates the SOFFIT and reports success. Found by running it: a 300 mm slab
// with its top at 0 was annotated -300.0 and reported as one placed.
//
// THE TEST MUST BE POSITIVE. Guarding on the ABSOLUTE value of the normal's Z
// does not catch it - the soffit's normal is -1 and its absolute value passes.
// The normal has to point UP.
//
// SO EVERY CANDIDATE FACE IS COLLECTED FIRST, never first-one-wins, and the
// height actually annotated is printed per element so a wrong face cannot hide
// behind a success count.
//
// VERSION 2 (row 5b-2544) - WHAT THE VIEW DOES NOT SHOW TAKES NO SPOT. One on
// another floor, cut away or hidden is held in `notShown`: its spot would belong
// to this view and never be seen. None shown is REFUSED, and so is no real view or
// nothing handed in, which version 1 said in `findings` alone.
//
// VERSION 3 (row 5b-2796) - A FAMILY INSTANCE NOTHING CUTS IS READ FROM THE
// FAMILY'S OWN GEOMETRY. Seen in ADD_BEAM_ANNOTATIONS on Revit 2024, whose code
// read it the same way: a beam standing alone gave "Spot Dimension does not lie
// on its reference", and two joined beams took theirs.

const double MillimetresPerFoot = 304.8;

var placed = 0;
var notShown = new List<ElementId>();
var findings = new List<string>();
string refused = "";

if (view == null || view.IsTemplate)
{
    refused = "A real view is needed to draw in - a template is not one, and it has no drawing "
        + "to put an annotation on";
    findings.Add(refused);
}
else if (elements == null || elements.Count == 0)
{
    refused = "No elements were given to annotate";
    findings.Add(refused);
}
else
{
    // What this view shows, asked once and before any spot is made. An assembly, a
    // group or a beam system is shown when one of its members is; whether Revit
    // lists the thing itself has not been seen. An element of another model is not
    // judged - its id means nothing in this view's list.
    var inView = new HashSet<ElementId>(
        new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType().ToElementIds());
    Func<Element, bool> isShown = element =>
    {
        if (element.Document == null || !element.Document.Equals(doc) || inView.Contains(element.Id)) return true;
        IEnumerable<ElementId> members = null;
        if (element is AssemblyInstance) members = ((AssemblyInstance)element).GetMemberIds();
        else if (element is Group) members = ((Group)element).GetMemberIds();
        else if (element is BeamSystem) members = ((BeamSystem)element).GetBeamIds();
        return members != null && members.Any(id => inView.Contains(id));
    };

    var offset = (leaderOffsetMm <= 0 ? 300.0 : leaderOffsetMm) / MillimetresPerFoot;

    var options = new Options();
    options.ComputeReferences = true;
    options.DetailLevel = ViewDetailLevel.Fine;

    var skipped = 0;
    var fellBack = 0;
    var notes = new List<string>();

    foreach (var element in elements)
    {
        if (element == null) continue;
        if (!isShown(element)) { notShown.Add(element.Id); continue; }

        Reference wantedFace = null;
        XYZ wantedPoint = null;
        var fallback = false;

        try
        {
            // EVERY candidate first. Never the first one that answers.
            var faceRefs = new List<Reference>();
            var facePoints = new List<XYZ>();
            var faceNormals = new List<double>();

            var geometry = element.get_Geometry(options);
            if (geometry != null)
            {
                foreach (GeometryObject top in geometry)
                {
                    var solid = top as Solid;
                    // A family instance nothing cuts is read from the family's own
                    // geometry (version 3, row 5b-2796): the references on the copy
                    // GetInstanceGeometry makes are ones Revit will not annotate.
                    // `stands` puts its points and normals where they are in the model.
                    var stands = Transform.Identity;
                    if (solid == null)
                    {
                        var nested = top as GeometryInstance;
                        if (nested != null)
                        {
                            stands = nested.Transform;
                            foreach (GeometryObject inner in nested.GetSymbolGeometry())
                            {
                                var innerSolid = inner as Solid;
                                if (innerSolid != null && innerSolid.Faces.Size > 0) { solid = innerSolid; break; }
                            }
                        }
                    }
                    if (solid == null || solid.Faces.Size == 0) continue;

                    foreach (Face face in solid.Faces)
                    {
                        if (face.Reference == null) continue;
                        var planar = face as PlanarFace;
                        if (planar == null) continue;

                        var box = face.GetBoundingBox();
                        var middle = (box.Min + box.Max) / 2.0;

                        faceRefs.Add(face.Reference);
                        facePoints.Add(stands.OfPoint(face.Evaluate(middle)));
                        faceNormals.Add(stands.OfVector(planar.FaceNormal).Normalize().Z);
                    }
                }
            }

            var best = -1;
            for (var i = 0; i < faceRefs.Count; i++)
            {
                // POSITIVE test. Math.Abs would let the soffit through.
                var wanted = preferTopFace ? faceNormals[i] > 0.9 : faceNormals[i] < -0.9;
                if (!wanted) continue;

                if (best < 0) { best = i; continue; }
                var better = preferTopFace
                    ? facePoints[i].Z > facePoints[best].Z
                    : facePoints[i].Z < facePoints[best].Z;
                if (better) best = i;
            }

            if (best < 0 && faceRefs.Count > 0)
            {
                best = 0;
                fallback = true;
            }

            if (best >= 0)
            {
                wantedFace = faceRefs[best];
                wantedPoint = facePoints[best];
            }
        }
        catch
        {
            wantedFace = null;
        }

        if (wantedFace == null || wantedPoint == null)
        {
            skipped++;
            notes.Add(string.Format("id {0}: no usable face reference", element.Id));
            continue;
        }

        try
        {
            var bend = wantedPoint + new XYZ(offset, offset, 0);
            var end = bend + new XYZ(offset, 0, 0);

            doc.Create.NewSpotElevation(view, wantedFace, wantedPoint, bend, end, wantedPoint, true);
            placed++;

            if (fallback) fellBack++;

            notes.Add(string.Format("id {0}: annotated {1:0.#} mm{2}",
                element.Id,
                wantedPoint.Z * MillimetresPerFoot,
                fallback ? " - NO face pointing the way asked for, so the first planar face was used" : ""));
        }
        catch (Exception ex)
        {
            skipped++;
            notes.Add(string.Format("id {0}: {1}", element.Id, ex.Message));
        }
    }

    findings.Add(string.Format("{0} spot elevation(s) placed in view '{1}', {2} skipped, using the {3} "
        + "face of each element",
        placed, view.Name, skipped, preferTopFace ? "TOP" : "BOTTOM"));
    if (notShown.Count > 0 && placed + skipped == 0)
    {
        refused = string.Format("None of the {0} element(s) given is shown in '{1}', so nothing was placed. A spot "
            + "there would belong to that view and never be seen. Name the view that shows them", notShown.Count, view.Name);
        findings.Add(refused);
    }
    else if (notShown.Count > 0)
        findings.Add(string.Format("{0} not shown in '{1}', so given no spot there - another floor, cut away or "
            + "hidden. The ids are in notShown", notShown.Count, view.Name));

    foreach (var note in notes) findings.Add(note);

    if (fellBack > 0)
        findings.Add(string.Format("{0} element(s) had NO face pointing the way asked for and were "
            + "annotated on whatever face came first. Read those heights before the drawing goes out",
            fellBack));

    if (placed > 0)
        findings.Add("The height annotated on each element is printed above ON PURPOSE. Revit hands "
            + "back a floor's soffit before its top, so a wrong face gives a plausible number three "
            + "hundred millimetres out and a clean success count");
}
