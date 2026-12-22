// NOT STANDALONE. Assumes `doc` and `elements` are in scope; leaves
// `centroidOf`, `combined`, `noSolid` and `findings`.
//
// A READ. It opens no transaction and needs none.
//
// NOT THE BOUNDING BOX CENTRE. An axis-aligned box's centre is not the centre of
// what is inside it, and for anything L-shaped, sloped or rotated the box centre
// can sit outside the element entirely.
//
// THE COMBINED POINT IS WEIGHTED BY VOLUME. Averaging centroids treats a bolt
// and a beam as equals and centres nothing. It is a centre of MASS only where
// the material is the same, which the finding says rather than implies.
//
// COORDINATES STAY IN FEET in the outputs. A point is handed to another fragment
// far more often than it is read by a person (D-20). The finding says the
// combined point in millimetres, because a person reads that.
//
// VERSION 2 (2026-12-21) - A PLACED FAMILY'S SOLIDS ARE INSIDE ITS INSTANCE.
// Version 1 took only the solids at the top of an element's geometry. Revit
// gives most placed families back as one GeometryInstance with the solids inside
// it (only an instance that is cut or joined comes back as plain solids), so
// columns, equipment, fittings and doors were reported as having "no solid
// geometry and so no centroid at all" and the combined point ignored them.
// GetInstanceGeometry() hands the solids back where the instance stands, so they
// need no transform; nested instances are walked the same way.

var centroidOf = new Dictionary<ElementId, XYZ>();
XYZ combined = null;
var noSolid = new List<ElementId>();
var findings = new List<string>();

if (elements == null || elements.Count == 0)
{
    findings.Add("No elements were given, so there is nothing to measure");
}
else
{
    var options = new Options();
    options.ComputeReferences = false;
    options.IncludeNonVisibleObjects = false;

    var weightedX = 0.0;
    var weightedY = 0.0;
    var weightedZ = 0.0;
    var totalVolume = 0.0;

    foreach (var element in elements)
    {
        if (element == null) continue;

        var volumeHere = 0.0;
        var sumX = 0.0;
        var sumY = 0.0;
        var sumZ = 0.0;

        Action<GeometryElement> measure = null;
        measure = geometry =>
        {
            if (geometry != null)
            {
                foreach (var item in geometry)
                {
                    // VERSION 2: a placed family's solids are one step inside.
                    var instance = item as GeometryInstance;
                    if (instance != null)
                    {
                        measure(instance.GetInstanceGeometry());
                        continue;
                    }

                    var solid = item as Solid;
                    if (solid == null) continue;

                    double volume;
                    XYZ centre;
                    try
                    {
                        volume = solid.Volume;
                        if (volume <= 0) continue;
                        centre = solid.ComputeCentroid();
                    }
                    catch
                    {
                        continue;
                    }
                    if (centre == null) continue;

                    // EACH SOLID WEIGHTED BY ITS OWN VOLUME - an element can be
                    // several solids and the big one has to count for more.
                    sumX += centre.X * volume;
                    sumY += centre.Y * volume;
                    sumZ += centre.Z * volume;
                    volumeHere += volume;
                }
            }
        };

        try
        {
            measure(element.get_Geometry(options));
        }
        catch
        {
        }

        if (volumeHere <= 0)
        {
            noSolid.Add(element.Id);
            continue;
        }

        var here = new XYZ(sumX / volumeHere, sumY / volumeHere, sumZ / volumeHere);
        centroidOf[element.Id] = here;

        weightedX += here.X * volumeHere;
        weightedY += here.Y * volumeHere;
        weightedZ += here.Z * volumeHere;
        totalVolume += volumeHere;
    }

    if (totalVolume > 0)
    {
        combined = new XYZ(weightedX / totalVolume,
                           weightedY / totalVolume,
                           weightedZ / totalVolume);
    }

    findings.Add(string.Format(
        "{0} centroid(s) computed, {1} element(s) have no solid geometry and so "
        + "have no centroid at all. The combined point is weighted BY VOLUME, "
        + "which makes it a centre of mass only where the material is the same "
        + "throughout", centroidOf.Count, noSolid.Count));

    // VERSION 2: where it is, said in millimetres - the outputs stay in feet.
    if (combined != null)
        findings.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "Combined centroid at X {0:0}, Y {1:0}, Z {2:0} mm from the model's internal origin",
            combined.X * 304.8, combined.Y * 304.8, combined.Z * 304.8));
}
