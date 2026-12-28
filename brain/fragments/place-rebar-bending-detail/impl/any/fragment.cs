// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `detailType`, `points`,
// `barNumber` and `rotationDegrees` are in scope; leaves `placed`, `eachBar`,
// `leftOut`, `typesLoaded`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Points arrive in Revit's feet, the
// binder having read them in millimetres.
//
// REVIT'S REBAR BENDING DETAIL: the shape of a bar drawn beside it with its leg
// lengths. The API has it FROM REVIT 2024; the card claims no older release.
//
// WHERE IT GOES IS MEASURED, NEVER TRUSTED. RevitAPI.xml says `position` is "the
// initial position in the view" and does not say from which origin, nor which point
// of the detail it is. So the detail is made, its box in the view is read after a
// rebuild, it is moved by the difference, and the box is read again. A detail that
// is still not at its place is taken back.
//
// A SET GETS ONE DETAIL, as Revit's own button gives it, drawn from one bar of the
// set - the first that is there, or the one named. RevitAPI.xml calls that number
// "the index of the sub-element"; that it counts the bars from 0 is NOT MEASURED.
//
// NEVER A TYPE OF ITS OWN: the detail types are the project's, and one is named when
// there is more than one.

const double MillimetresPerFoot = 304.8;
// On paper, in millimetres: the gap to the bar and between two details, and how
// near its place a detail must read back.
const double GapOnPaper = 5.0;
const double WithinOnPaper = 0.5;

var placed = new List<ElementId>();
var eachBar = "";
var leftOut = "";
var typesLoaded = "";
var refused = "";
var findings = new List<string>();

// ---- RUN ALONE: begin (tests/test_similar_and_rebar_tools.py)
// A RECTANGLE ON THE VIEW is { middle across, middle up, half width, half height }.
Func<double[], double[], double, bool> meets = (a, b, gap) =>
    Math.Abs(a[0] - b[0]) < a[2] + b[2] + gap - 1e-9 && Math.Abs(a[1] - b[1]) < a[3] + b[3] + gap - 1e-9;
// To the right of the bar, level with its middle, and below what is taken already.
Func<double[], double, double, IEnumerable<double[]>, double, double[]> beside = (bar, halfWide, halfHigh, taken, gap) =>
{
    var spot = new[] { bar[0] + bar[2] + gap + halfWide, bar[1], halfWide, halfHigh };
    var others = taken.OrderByDescending(t => t[1]).ToList();
    for (var pass = 0; pass <= others.Count; pass++)
    {
        var inTheWay = others.FirstOrDefault(t => meets(spot, t, gap));
        if (inTheWay == null) return spot;
        spot[1] = inTheWay[1] - inTheWay[3] - gap - halfHigh;
    }
    return spot;
};
// ---- RUN ALONE: end

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * MillimetresPerFoot, 0).ToString("0", invariant);

var types = new FilteredElementCollector(doc).OfClass(typeof(RebarBendingDetailType)).Cast<RebarBendingDetailType>()
    .OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
typesLoaded = types.Count == 0 ? "none" : string.Join(", ", types.Select(t => "'" + t.Name + "'"));

// ---- the request, read whole before anything is placed ----------------------------
var given = (elements ?? new List<Element>()).Where(e => e != null).GroupBy(e => e.Id).Select(g => g.First()).ToList();
var asked = points ?? new List<XYZ>();
var typeText = (detailType ?? "").Trim();
if (typeText.Equals("none", StringComparison.OrdinalIgnoreCase)) typeText = "";
var barText = (barNumber ?? "").Trim();
if (barText.Equals("none", StringComparison.OrdinalIgnoreCase)) barText = "";
var barAsked = 0;
RebarBendingDetailType type = null;

if (view == null)
    refused = "No view was named. A bending detail goes in a plan, a section or an elevation that shows the bar";
else if (view.IsTemplate)
    refused = "\"" + view.Name + "\" is a view template, and a template holds nothing. Name the view itself";
else if (view.ViewType != ViewType.FloorPlan && view.ViewType != ViewType.EngineeringPlan && view.ViewType != ViewType.CeilingPlan
         && view.ViewType != ViewType.AreaPlan && view.ViewType != ViewType.Section && view.ViewType != ViewType.Elevation
         && view.ViewType != ViewType.Detail)
    refused = "\"" + view.Name + "\" is a " + view.ViewType + " view. Revit puts a bending detail in a plan, a section or an "
        + "elevation that shows the bar";
else if (given.Count == 0)
    refused = "No bar was given. Select the rebar the details are for";
else if (types.Count == 0)
    refused = "This model has no Rebar Bending Detail type, and Heron makes none. Place one by hand once - Revit then has its "
        + "type - or bring the type in from a template";
else if (typeText.Length > 0)
{
    type = types.FirstOrDefault(t => string.Equals(t.Name, typeText, StringComparison.Ordinal));
    if (type == null) refused = "No Rebar Bending Detail type is named '" + typeText + "'. This model has: " + typesLoaded;
}
else if (types.Count == 1) type = types[0];
else refused = "This model has " + types.Count + " Rebar Bending Detail types: " + typesLoaded + ". Say which, by its name";

if (refused.Length == 0 && asked.Count > 0 && asked.Count != given.Count)
    refused = asked.Count + " place(s) were given for " + given.Count + " bar(s) or set(s). Give one for each, or none, and each "
        + "detail goes to the right of its bar";
if (refused.Length == 0 && barText.Length > 0 && (!int.TryParse(barText, out barAsked) || barAsked < 1))
    refused = "'" + barText + "' is not the number of a bar in the set. The first bar is 1";
if (refused.Length == 0 && (double.IsNaN(rotationDegrees) || double.IsInfinity(rotationDegrees)))
    refused = "The rotation is not a number of degrees";

if (refused.Length > 0)
{
    refused += ". Nothing was placed.";
    findings.Add(refused);
}
else
{
    var scale = Math.Max(1, view.Scale);
    var gap = GapOnPaper * scale / MillimetresPerFoot;
    var within = WithinOnPaper * scale / MillimetresPerFoot;
    var right = view.RightDirection;
    var up = view.UpDirection;
    // A box in the model, seen in this view: all eight corners on the view's two axes.
    Func<Element, double[]> seen = e =>
    {
        var box = e.get_BoundingBox(view);
        if (box == null) return null;
        var across = new List<double>();
        var high = new List<double>();
        foreach (var x in new[] { box.Min.X, box.Max.X })
            foreach (var y in new[] { box.Min.Y, box.Max.Y })
                foreach (var z in new[] { box.Min.Z, box.Max.Z })
                {
                    var corner = box.Transform.OfPoint(new XYZ(x, y, z));
                    across.Add(corner.DotProduct(right));
                    high.Add(corner.DotProduct(up));
                }
        return new[] { (across.Min() + across.Max()) / 2, (high.Min() + high.Max()) / 2,
            (across.Max() - across.Min()) / 2, (high.Max() - high.Min()) / 2 };
    };
    Func<double[], string> spot = s =>
    {
        var at = right.Multiply(s[0]) + up.Multiply(s[1]) + view.ViewDirection.Multiply(view.Origin.DotProduct(view.ViewDirection));
        return "(" + mm(at.X) + ", " + mm(at.Y) + ", " + mm(at.Z) + ") mm";
    };
    Func<Element, bool> isDetail = e =>
    {
        try { return RebarBendingDetail.IsBendingDetail(e); } catch (Exception) { return false; }
    };
    // Every bar a detail shows. Revit 2026 lets one detail stand for several.
    Func<Element, List<ElementId>> hostsOf = e =>
    {
        try
        {
#if REVIT2026_OR_GREATER
            return RebarBendingDetail.GetHosts(e).Select(r => r.ElementId).ToList();
#else
            return new List<ElementId> { RebarBendingDetail.GetHost(e).ElementId };
#endif
        }
        catch (Exception) { return new List<ElementId>(); }
    };

    var inView = new HashSet<ElementId>(new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType().ToElementIds());
    var shown = new Dictionary<ElementId, ElementId>();         // the bar, and its detail in this view
    var taken = new List<double[]>();
    foreach (var element in new FilteredElementCollector(doc).WhereElementIsNotElementType().WherePasses(new ElementOwnerViewFilter(view.Id)))
    {
        if (!isDetail(element)) continue;
        foreach (var id in hostsOf(element)) shown[id] = element.Id;
        var there = seen(element);
        if (there != null) taken.Add(there);
    }

    var told = new List<string>();
    var left = new List<string>();
    var rebuildFailed = false;
    Action rebuild = () =>
    {
        try { doc.Regenerate(); }
        catch (Exception) { rebuildFailed = true; throw; }
    };

    for (var i = 0; i < given.Count; i++)
    {
        var bar = given[i];
        var label = (bar.Category == null ? bar.GetType().Name : bar.Category.Name) + " id " + bar.Id;
        var one = bar as Rebar;
        var inSystem = bar as RebarInSystem;
        if (one == null && inSystem == null)
        {
            left.Add(label + ": not a bar or a set of bars" + (bar is AreaReinforcement || bar is PathReinforcement
                ? " - select the bars in it (Tab)" : ""));
            continue;
        }
        if (!inView.Contains(bar.Id)) { left.Add(label + ": \"" + view.Name + "\" does not show it"); continue; }
        ElementId before;
        if (barText.Length == 0 && shown.TryGetValue(bar.Id, out before))
        {
            left.Add(label + ": it has a bending detail in this view already (id " + before + ")");
            continue;
        }
        // Which bar of the set. The first that is there: an end bar may be left out.
        var positions = one != null ? one.NumberOfBarPositions : inSystem.NumberOfBarPositions;
        Func<int, bool> there = k => one != null ? one.DoesBarExistAtPosition(k) : inSystem.DoesBarExistAtPosition(k);
        var index = barText.Length > 0 ? barAsked - 1 : Enumerable.Range(0, positions).FirstOrDefault(k => there(k));
        if (index >= positions || !there(index))
        {
            left.Add(label + ": it has " + positions + " bar position(s) and no bar " + (index + 1));
            continue;
        }

        using (var step = new SubTransaction(doc))
        {
            try
            {
                var barBox = seen(bar);
                if (barBox == null) throw new InvalidOperationException("its extent in this view could not be read");
                step.Start();
                var guess = asked.Count > 0 ? asked[i] : right.Multiply(barBox[0]) + up.Multiply(barBox[1])
                    + view.ViewDirection.Multiply(view.Origin.DotProduct(view.ViewDirection));
                var radians = rotationDegrees * Math.PI / 180.0;
                var made = RebarBendingDetail.Create(doc, view.Id, bar.Id, index, type, guess, radians) as Element;
                if (made == null) throw new InvalidOperationException("Revit made no detail");
                rebuild();

                var now = seen(made);
                var said = new List<string>();
                double[] place = null;
                if (now == null)
                    said.Add("WHERE IT STANDS COULD NOT BE READ - look at it in the view");
                else
                {
                    place = asked.Count > 0
                        ? new[] { asked[i].DotProduct(right), asked[i].DotProduct(up), now[2], now[3] }
                        : beside(barBox, now[2], now[3], taken, gap);
                    var by = right.Multiply(place[0] - now[0]) + up.Multiply(place[1] - now[1]);
                    if (by.GetLength() > within / 10)
                    {
                        ElementTransformUtils.MoveElement(doc, made.Id, by);
                        rebuild();
                        now = seen(made);
                    }
                    if (now == null || Math.Abs(now[0] - place[0]) > within || Math.Abs(now[1] - place[1]) > within)
                        throw new InvalidOperationException("Revit put it at " + (now == null ? "no place that can be read" : spot(now))
                            + " and not at " + spot(place));
                    said.Add("its middle at " + spot(now));
                }

                // READ BACK: that it is a detail, in this view, of this bar, of this type.
                if (!isDetail(made) || made.OwnerViewId != view.Id || !hostsOf(made).Contains(bar.Id))
                    throw new InvalidOperationException("what Revit made does not read back as a bending detail of this bar in this view");
                if (made.GetTypeId() != type.Id) throw new InvalidOperationException("Revit gave it another type");
                var turned = Math.IEEERemainder(RebarBendingDetail.GetRotation(made) - radians, 2 * Math.PI);
                if (Math.Abs(turned) > 0.01)
                    said.Add("IT IS TURNED " + (RebarBendingDetail.GetRotation(made) * 180 / Math.PI).ToString("0.#", invariant) + " degrees");
                if (!new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType().ToElementIds().Contains(made.Id))
                    said.Add("THIS VIEW DOES NOT SHOW IT - its category is turned off here");
                if (positions > 1) said.Add("drawn from bar " + (index + 1) + " of " + positions);
                if (one != null && positions > 1)
                {
                    // In a try of its own: a detail that is right is never put back for this note.
                    try
                    {
                        Func<int, double> length = k => one.GetCenterlineCurves(false, false, false,
                            MultiplanarOption.IncludeAllMultiplanarCurves, k).Sum(c => c.Length);
                        var lengths = Enumerable.Range(0, positions).Where(k => there(k)).Select(k => length(k)).ToList();
                        if (lengths.Max() - lengths.Min() > 1.0 / MillimetresPerFoot)
                            said.Add("THE BARS OF THIS SET ARE NOT ALL ONE LENGTH (" + mm(lengths.Min()) + " to " + mm(lengths.Max())
                                + " mm) - the detail's type says whether it gives one bar's lengths or the least and the most");
                    }
                    catch (Exception ex)
                    {
                        said.Add("whether the bars of this set are all one length could not be read (" + ex.Message + ")");
                    }
                }

                step.Commit();
                placed.Add(made.Id);
                if (now != null) taken.Add(now);
                told.Add(label + ": bending detail id " + made.Id + ", " + string.Join("; ", said));
            }
            catch (Exception ex)
            {
                if (rebuildFailed)
                    throw new InvalidOperationException("Revit could not rebuild the model with the bending detail of " + label + ": "
                        + ex.Message + " Nothing was kept, not even the ones before it.");
                if (step.HasStarted() && !step.HasEnded()) step.RollBack();
                left.Add(label + ": " + ex.Message);
            }
        }
    }

    eachBar = string.Join("\n", told);
    leftOut = string.Join("\n", left);
    findings.Add(placed.Count + " bending detail(s) of type '" + type.Name + "' placed in \"" + view.Name + "\" for " + given.Count
        + " element(s), each read back.");
    if (left.Count > 0) findings.Add(left.Count + " LEFT OUT, each with its reason in leftOut.");
    // VERSION 2 (2026-12-28, row 5b-3161): every bar left out is a no, and says why.
    if (placed.Count == 0)
        refused = "No bending detail was placed: " + string.Join("; ", left.Take(10))
            + (left.Count > 10 ? "; and " + (left.Count - 10) + " more, in leftOut" : "") + ". Nothing was changed.";
}
