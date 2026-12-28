// NOT STANDALONE. Assumes `doc`, `elements` and `sharedCoordinates` are in
// scope; leaves `locations`, `withoutLocation`, `findings` and `site` behind.
//
// A READ. It opens no transaction and needs none.
//
// THREE KINDS OF POSITION, AND THE REPORT SAYS WHICH. Equipment is at a POINT.
// A duct RUNS from one place to another and has no single position at all.
// Some elements have neither. Printing one set of coordinates for all three
// makes the second kind a lie: the midpoint of a thirty-metre run is a place
// the duct passes through, not where it is.
//
// THE BOUNDING-BOX CENTRE IS NAMED AS A FALLBACK EVERY TIME, never dressed up
// as a location - for anything L-shaped or sloped it is a point in fresh air.
//
// COORDINATES ARE MEASURED FROM THE PROJECT'S INTERNAL ORIGIN BY DEFAULT, which
// is not necessarily the survey point or the base point. Good for comparing
// elements with each other; not a coordinate to hand a surveyor.
//
// VERSION 3 - SHARED COORDINATES WHEN ASKED FOR. With `sharedCoordinates` set,
// every position is ALSO given as east / north / elevation in the model's
// shared coordinates, through the active project location. Which way the
// location's transform runs is NOT ASSUMED: it is tried both ways against the
// project base point and the survey point, whose own internal and shared
// positions Revit reports, and used only if one direction reproduces both.
// If neither does, the reply says so and gives internal numbers only - a
// shared coordinate that is wrong by a rotation is worse than none.
//
// WHICH NORTH. A facing direction is in PROJECT north - the internal Y axis -
// and the reply says so. With shared coordinates it is also turned into TRUE
// north, by the same transform.
//
// THE SITE IS ALWAYS REPORTED: the angle from project north to true north, and
// where the project base point and the survey point are, both internal and
// shared. It is what makes the internal numbers mean anything outside the
// model.
//
// DISTANCE FROM THE INTERNAL ORIGIN IS A NUMBER, NOT A VERDICT. The farthest
// position reported is given in metres. It is FLAGGED only beyond the limit
// Revit's own help states for geometry from the internal origin - 20 miles
// (about 32 km) - and that limit is named as Revit's, not Heron's.
//
// VERSION 4 - WHERE THE PROJECT IS, WITH NOTHING SELECTED. The site is now
// the whole of Manage > Location as well: the place name, latitude and
// longitude, time zone, daylight saving and weather station, and True North
// in the Site tab's words - degrees East or West of project north. It is one
// string, `site`, because the findings list reaches the chat cut to three
// lines. `elements` is optional: with nothing selected the add-in binds an
// empty list (an add-in older than this version still refuses, as before),
// and the reply is the site alone.
//
// TRUE NORTH'S SIDE IS MEASURED, NOT TAKEN FROM THE SIGN OF REVIT'S ANGLE,
// which the API documentation does not state: Revit is asked for the shared
// position of two points a hundred feet apart along project north (what
// Report Shared Coordinates gives), and the way that pair points says where
// true north is. It works when both base points sit on the internal origin,
// where the transform check above cannot tell its two directions apart. The
// angle Revit stores is printed beside it, so the two can be compared.
//
// VERSION 5 (2026-11-16) - A TAG IS WHERE ITS HEAD IS (row 5b-1733, issue
// #854 item d, villa 2 on Revit 2024). A tag has no Location, and an
// annotation's box exists only in its own view, so every tag fell through to
// "no position and no bounding box". An IndependentTag or a room, space or
// area tag (SpatialElementTag) is now reported by its TagHeadPosition - TAG
// HEAD AT - with its free leader end beside it where it has one; any other
// annotation by the centre of its box IN ITS OWN VIEW (OwnerViewId), named as
// that. The model elements are read exactly as version 4 read them.
//
// VERSION 6 (2026-12-21) - A FULL CIRCLE HAS NO ENDS. A closed circle or ellipse
// drawn as a model or detail line is an unbound curve, and Revit throws when it
// is asked for its end points - so one circle in a selection ended the whole
// answer. It is now reported by the centre of its box, as anything else with no
// position of its own is.
//
// VERSION 7 (2026-12-28, row 5b-2882) - A LINKED MODEL HAS A PLACE. Seen on Revit
// 2024: a link answered "no position and no bounding box". It is reported by its own
// transform - where the origin of the linked model sits here, and how far it is
// turned - and named as that. Everything else reads as version 6 read it.

const double MillimetresPerFoot = 304.8;
// Revit's own documented limit for model geometry from the internal origin:
// 20 miles, in feet. Not a Heron threshold - nothing nearer is called far.
const double RevitOriginLimitFeet = 20.0 * 5280.0;
// Half a millimetre in feet - the agreement asked of the transform check.
const double Tolerance = 0.0005 / 0.3048;

var locations = new List<string>();
var withoutLocation = 0;
var findings = new List<string>();
var site = "";

Func<XYZ, string> asMm = p => string.Format("({0:0}, {1:0}, {2:0}) mm",
    p.X * MillimetresPerFoot, p.Y * MillimetresPerFoot, p.Z * MillimetresPerFoot);
Func<XYZ, string> asShared = p => string.Format("E {0:0}, N {1:0}, elev {2:0} mm",
    p.X * MillimetresPerFoot, p.Y * MillimetresPerFoot, p.Z * MillimetresPerFoot);

// ---- The site: true north, base point, survey point, and the transform ------

BasePoint projectBase = null;
BasePoint survey = null;
try { projectBase = BasePoint.GetProjectBasePoint(doc); } catch (Exception) { projectBase = null; }
try { survey = BasePoint.GetSurveyPoint(doc); } catch (Exception) { survey = null; }

double? trueNorthDegrees = null;
Transform toShared = null;
var sharedWhyNot = "";

try
{
    var place = doc.ActiveProjectLocation;
    if (place == null)
    {
        sharedWhyNot = "this model has no active project location";
    }
    else
    {
        try
        {
            var position = place.GetProjectPosition(XYZ.Zero);
            if (position != null) trueNorthDegrees = position.Angle * 180.0 / Math.PI;
        }
        catch (Exception) { }

        Transform total = null;
        try { total = place.GetTotalTransform(); } catch (Exception) { total = null; }

        if (total == null)
        {
            sharedWhyNot = "the active project location gave no transform";
        }
        else
        {
            // WHICH WAY THE TRANSFORM RUNS IS MEASURED, NOT ASSUMED. Each base
            // point carries its own internal AND shared position; the direction
            // that maps one onto the other for every point Revit gave is the one.
            var checkPoints = new List<BasePoint>();
            if (projectBase != null) checkPoints.Add(projectBase);
            if (survey != null) checkPoints.Add(survey);

            Func<Transform, bool> agrees = t =>
            {
                if (checkPoints.Count == 0) return false;
                foreach (var point in checkPoints)
                {
                    try
                    {
                        if (t.OfPoint(point.Position).DistanceTo(point.SharedPosition) > Tolerance) return false;
                    }
                    catch (Exception) { return false; }
                }
                return true;
            };

            Transform inverse = null;
            try { inverse = total.Inverse; } catch (Exception) { inverse = null; }

            if (inverse != null && agrees(inverse)) toShared = inverse;
            else if (agrees(total)) toShared = total;
            else if (checkPoints.Count == 0)
                sharedWhyNot = "neither the project base point nor the survey point could be read, "
                    + "so which way the location's transform runs could not be checked";
            else
                sharedWhyNot = "the location's transform, either way round, does not reproduce the "
                    + "shared positions Revit gives the base point and survey point";
        }
    }
}
catch (Exception)
{
    sharedWhyNot = "the active project location could not be read";
}

// ---- The elements ----------------------------------------------------------

double farthest = 0.0;
string farthestWhat = "";
Action<ElementId, XYZ> measure = (id, p) =>
{
    var d = p.GetLength();
    if (d > farthest) { farthest = d; farthestWhat = "id " + id; }
};

var wantShared = sharedCoordinates && toShared != null;
Func<XYZ, string> sharedPart = p => wantShared ? "; shared " + asShared(toShared.OfPoint(p)) : "";

if (elements == null || elements.Count == 0)
{
    findings.Add("No elements were selected or given, so no element position is reported - only where "
        + "the project is (the site)");
}
else
{
    var points = 0;
    var runs = 0;
    var boxes = 0;
    // VERSION 5 (row 5b-1733).
    var tagHeads = 0;
    var links = 0;   // VERSION 7

    foreach (var element in elements)
    {
        if (element == null) continue;

        // VERSION 5: A TAG BY ITS HEAD, before anything else - whatever
        // Location a tag may carry, the head is where its text sits.
        XYZ head = null;
        XYZ leaderEnd = null;
        var independentTag = element as IndependentTag;
        var spatialTag = element as SpatialElementTag;
        if (independentTag != null)
        {
            try { head = independentTag.TagHeadPosition; } catch { head = null; }
            try
            {
                if (independentTag.HasLeader && independentTag.LeaderEndCondition == LeaderEndCondition.Free)
                {
#if REVIT2020 || REVIT2021
                    leaderEnd = independentTag.LeaderEnd;
#else
                    var references = independentTag.GetTaggedReferences();
                    if (references != null && references.Count > 0) leaderEnd = independentTag.GetLeaderEnd(references[0]);
#endif
                }
            }
            catch { leaderEnd = null; }
        }
        else if (spatialTag != null)
        {
            try { head = spatialTag.TagHeadPosition; } catch { head = null; }
            try { if (spatialTag.HasLeader) leaderEnd = spatialTag.LeaderEnd; } catch { leaderEnd = null; }
        }
        if (head != null)
        {
            tagHeads++;
            measure(element.Id, head);
            locations.Add(string.Format("id {0}: TAG HEAD AT {1}{2}{3}", element.Id, asMm(head), sharedPart(head),
                leaderEnd == null ? "" : ", leader ends at " + asMm(leaderEnd) + sharedPart(leaderEnd)));
            continue;
        }

        var atPoint = element.Location as LocationPoint;
        if (atPoint != null)
        {
            points++;
            // THE TURN IS PART OF WHERE A POINT-PLACED THING IS. Two units at the same
            // point facing opposite ways are not the same placement, and copying one
            // layout to another room needs both halves.
            string turned = "";
            try { turned = string.Format(", turned {0:0.#} degrees", atPoint.Rotation * 180.0 / Math.PI); }
            catch { }
            var instance = element as FamilyInstance;
            if (instance != null)
            {
                try
                {
                    var facing = instance.FacingOrientation;
                    turned += string.Format(", facing ({0:0.###}, {1:0.###}) in project north", facing.X, facing.Y);
                    if (wantShared)
                    {
                        var trueFacing = toShared.OfVector(facing);
                        turned += string.Format(", ({0:0.###}, {1:0.###}) in true north", trueFacing.X, trueFacing.Y);
                    }
                }
                catch { }
            }
            measure(element.Id, atPoint.Point);
            locations.Add(string.Format("id {0}: AT {1}{2}{3}", element.Id, asMm(atPoint.Point),
                sharedPart(atPoint.Point), turned));
            continue;
        }

        var alongCurve = element.Location as LocationCurve;
        if (alongCurve != null && alongCurve.Curve != null && alongCurve.Curve.IsBound)
        {
            runs++;
            var start = alongCurve.Curve.GetEndPoint(0);
            var end = alongCurve.Curve.GetEndPoint(1);
            measure(element.Id, start);
            measure(element.Id, end);
            locations.Add(string.Format("id {0}: RUNS from {1}{2} to {3}{4}",
                element.Id, asMm(start), sharedPart(start), asMm(end), sharedPart(end)));
            continue;
        }

        // VERSION 7 (row 5b-2882): A LINKED MODEL IS WHERE ITS OWN ORIGIN IS.
        if (element is RevitLinkInstance)
        {
            Transform placedBy = null;
            try { placedBy = ((RevitLinkInstance)element).GetTotalTransform(); } catch { placedBy = null; }
            if (placedBy != null)
            {
                links++;
                var turn = Math.Atan2(placedBy.BasisX.Y, placedBy.BasisX.X) * 180.0 / Math.PI;
                measure(element.Id, placedBy.Origin);
                locations.Add(string.Format("id {0}: a LINKED MODEL - the ORIGIN OF ITS OWN MODEL is at {1}{2}, "
                    + "turned {3:0.#} degrees", element.Id, asMm(placedBy.Origin), sharedPart(placedBy.Origin), turn));
                continue;
            }
        }

        var box = element.get_BoundingBox(null);
        if (box != null)
        {
            boxes++;
            var centre = (box.Min + box.Max) / 2.0;
            measure(element.Id, centre);
            locations.Add(string.Format("id {0}: no position of its own - the CENTRE OF ITS BOUNDING "
                + "BOX is {1}{2}", element.Id, asMm(centre), sharedPart(centre)));
            continue;
        }

        // VERSION 5: AN ANNOTATION HAS A BOX ONLY IN ITS OWN VIEW.
        View ownView = null;
        try
        {
            if (element.OwnerViewId != null && element.OwnerViewId != ElementId.InvalidElementId)
                ownView = doc.GetElement(element.OwnerViewId) as View;
        }
        catch { ownView = null; }
        BoundingBoxXYZ viewBox = null;
        if (ownView != null) { try { viewBox = element.get_BoundingBox(ownView); } catch { viewBox = null; } }
        if (viewBox != null)
        {
            boxes++;
            var centre = (viewBox.Min + viewBox.Max) / 2.0;
            measure(element.Id, centre);
            locations.Add(string.Format("id {0}: no position of its own - the CENTRE OF ITS BOX IN ITS OWN "
                + "VIEW '{1}' is {2}{3}", element.Id, ownView.Name, asMm(centre), sharedPart(centre)));
            continue;
        }

        withoutLocation++;
        locations.Add(string.Format("id {0}: no position and no bounding box", element.Id));
    }

    findings.Add(string.Format("{0} element(s): {1} at a point, {2} running between two, {5} tag(s) by "
        + "their head, {3} reported by the centre of a bounding box, and {4} with no position at all",
        elements.Count, points, runs, boxes, withoutLocation, tagHeads));
    if (links > 0)
        findings.Add(string.Format("{0} linked model(s) by the origin of their own model - where that model's "
            + "internal origin sits in this one, not the middle of the building in it", links));

    if (runs > 0)
        findings.Add("An element that RUNS has no single position. Both ends are given because the "
            + "midpoint of a long run is somewhere it passes through, not where it is");

    if (boxes > 0)
        findings.Add("A bounding-box centre is a fallback and is named as one. For an L-shaped or "
            + "sloped element it is a point in fresh air, outside the element entirely");

    // WHICH COORDINATES, SAID EVERY TIME.
    if (wantShared)
        findings.Add("Each position is given twice: first in millimetres from the project's INTERNAL "
            + "origin, then as east / north / elevation in the model's SHARED coordinates (the active "
            + "project location). Facing directions are given in project north and in true north");
    else if (sharedCoordinates)
        findings.Add("Shared coordinates were asked for and are NOT given: " + sharedWhyNot
            + ". The positions are from the project's internal origin only");
    else
        findings.Add("These are measured from the project's INTERNAL origin (the default), which is not "
            + "necessarily the survey point or the project base point. Good for comparing elements with "
            + "each other; for a coordinate to hand a surveyor, ask for shared coordinates. Facing "
            + "directions are in project north");

    if (farthestWhat.Length > 0)
    {
        var line = string.Format("The farthest position reported ({0}) is {1:0.0} m from the internal origin",
            farthestWhat, farthest * MillimetresPerFoot / 1000.0);
        if (farthest > RevitOriginLimitFeet)
            line += ". THAT IS BEYOND THE 20 MILES (ABOUT 32 KM) REVIT'S OWN HELP GIVES AS THE LIMIT "
                + "for geometry from the internal origin";
        findings.Add(line);
    }
}

// ---- The site, said every time, as ONE string --------------------------------
//
// Manage > Location and Manage > Position in the words Revit's dialogs use.
// SET_PROJECT_LOCATION writes the same words and reads them back the same way.

{
    var invariant = System.Globalization.CultureInfo.InvariantCulture;
    var degree = ((char)176).ToString();
    var parts = new List<string>();

    ProjectLocation active = null;
    try { active = doc.ActiveProjectLocation; } catch (Exception) { active = null; }
    parts.Add("project location " + (active == null ? "could not be read" : "'" + active.Name + "' (the active one)"));

    SiteLocation siteHere = null;
    try { siteHere = doc.SiteLocation; } catch (Exception) { siteHere = null; }
    if (siteHere == null) parts.Add("the site location could not be read");
    else
    {
        try
        {
            var latitude = siteHere.Latitude * 180.0 / Math.PI;
            var longitude = siteHere.Longitude * 180.0 / Math.PI;
            var minutes = (int)Math.Round(Math.Abs(siteHere.TimeZone) * 60.0);
            parts.Add("place name '" + (siteHere.PlaceName ?? "") + "'");
            parts.Add("latitude " + Math.Abs(latitude).ToString("0.000000", invariant) + degree + (latitude < 0 ? " S" : " N")
                + ", longitude " + Math.Abs(longitude).ToString("0.000000", invariant) + degree + (longitude < 0 ? " W" : " E"));
            bool? daylight = null;
            try
            {
                foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(SunAndShadowSettings)))
                {
                    var sun = element as SunAndShadowSettings;
                    if (sun == null) continue;
                    if (active != null && sun.ProjectLocationId == active.Id) { daylight = sun.UsesDST; break; }
                    if (daylight == null) daylight = sun.UsesDST;
                }
            }
            catch (Exception) { }
            parts.Add("time zone UTC" + (siteHere.TimeZone < 0 ? "-" : "+") + (minutes / 60).ToString("00", invariant) + ":"
                + (minutes % 60).ToString("00", invariant) + ", daylight saving "
                + (daylight.HasValue ? (daylight.Value ? "used" : "not used") : "could not be read"));
            string station = "";
            try { station = siteHere.WeatherStationName ?? ""; } catch (Exception) { }
            double height = 0.0;
            try { height = siteHere.Elevation; } catch (Exception) { }
            parts.Add("weather station '" + station + "', site elevation " + (height * 0.3048).ToString("0.###", invariant) + " m");
        }
        catch (Exception) { parts.Add("the site location could not be read"); }
    }

    // True North's side, MEASURED from two points along project north.
    string north = "true north could not be read";
    try
    {
        if (active != null)
        {
            var pivot = projectBase == null ? XYZ.Zero : projectBase.Position;
            var at = active.GetProjectPosition(pivot);
            var ahead = active.GetProjectPosition(pivot + XYZ.BasisY * 100.0);
            var dx = ahead.EastWest - at.EastWest;
            var dy = ahead.NorthSouth - at.NorthSouth;
            if (Math.Abs(dx) + Math.Abs(dy) > 1e-6)
            {
                var east = -Math.Atan2(dx, dy) * 180.0 / Math.PI;
                if (east <= -180.0) east += 360.0;
                if (east > 180.0) east -= 360.0;
                north = Math.Abs(east) < 0.0005
                    ? "true north 0" + degree + " - project north is true north"
                    : "true north " + Math.Abs(east).ToString("0.###", invariant) + degree + (east > 0 ? " East" : " West")
                        + " of project north";
            }
        }
    }
    catch (Exception) { }
    if (trueNorthDegrees.HasValue)
        north += " (Revit's stored angle " + trueNorthDegrees.Value.ToString("0.###", invariant) + " degrees)";
    parts.Add(north);

    Action<string, BasePoint> point = (what, basePoint) =>
    {
        if (basePoint == null) { parts.Add(what + " could not be read"); return; }
        try
        {
            var internalAt = basePoint.Position;
            var sharedAt = basePoint.SharedPosition;
            parts.Add(string.Format(invariant, "{0} {1} from the internal origin ({2:0.0} m away), shared {3}",
                what, asMm(internalAt), internalAt.GetLength() * MillimetresPerFoot / 1000.0, asShared(sharedAt)));
        }
        catch (Exception) { parts.Add(what + ": its position could not be read"); }
    };
    point("project base point", projectBase);
    point("survey point", survey);

    site = "SITE  ||  " + string.Join("  ||  ", parts.ToArray());
}
