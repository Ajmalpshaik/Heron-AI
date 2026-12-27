// NOT STANDALONE. Assumes `doc`, `elements`, `bars` and `barType` are in scope;
// leaves `placed`, `eachBar`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Revit keeps lengths in feet; what
// is typed and what is said are MILLIMETRES from the project's internal origin.
//
// ONE FREE-FORM SET IN ONE HOST, FROM CURVES THAT ARE GIVEN - Rebar.CreateFreeForm.
// Each chain of lines and arcs is one bar. RevitAPI.xml: the bar "will be
// unconstrained", and "constraints can't be added later" - so it does not follow the
// concrete when that changes, and its layout cannot be set.
//
// NOT HERE: the bars Revit's ribbon spreads between faces of a curved wall (Surface
// and Aligned distribution). They are made with an update server's id, and a server
// belongs to an add-in that registers it. A tool has none.
//
// EVERYTHING IS READ AND CHECKED BEFORE A BAR IS MADE, and the bar is read back. A
// bar Revit refuses, or gives back in another host or with another count, is taken
// back in a sub-transaction of its own.

const double MillimetresPerFoot = 304.8;

var placed = new List<ElementId>();
var eachBar = "";
var refused = "";
var findings = new List<string>();

// ---- RUN ALONE: begin (tests/test_similar_and_rebar_tools.py)
// Two ends nearer than this meet.
const double MeetMm = 1.0;
// A bar shorter than this is metres typed for millimetres.
const double ShortestBarMm = 25.0;
var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<string, bool> notSaid = text =>
    string.IsNullOrWhiteSpace(text) || string.Equals(text.Trim(), "none", StringComparison.OrdinalIgnoreCase);
// "x,y,z" in millimetres, or null. All three: a bar has a height.
Func<string, double[]> pointOf = text =>
{
    var parts = (text ?? "").Split(',');
    var numbers = new double[3];
    if (parts.Length != 3) return null;
    for (var i = 0; i < 3; i++)
        if (!double.TryParse(parts[i].Trim(), System.Globalization.NumberStyles.Float, invariant, out numbers[i])
            || double.IsNaN(numbers[i]) || Math.Abs(numbers[i]) > 100000000.0) return null;
    return numbers;
};
// Bars with | between them, points with ; between them. null when one is not that.
Func<string, List<List<double[]>>> barsOf = text =>
{
    var all = (text ?? "").Split('|').Where(b => b.Trim().Length > 0)
        .Select(b => b.Split(';').Where(p => p.Trim().Length > 0).Select(p => pointOf(p)).ToList()).ToList();
    return all.Count == 0 || all.Any(b => b.Count < 2 || b.Any(p => p == null)) ? null : all;
};
Func<double[], double[], double> apart = (a, b) =>
    Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]) + (a[2] - b[2]) * (a[2] - b[2]));
Func<double[], string> spot = p => "(" + p[0].ToString("0.#", invariant) + ", " + p[1].ToString("0.#", invariant) + ", "
    + p[2].ToString("0.#", invariant) + ") mm";
// CURVES INTO BARS. `ends` holds the two ends of each curve; a bar comes back as the
// curves in order, each with whether it runs backwards. `problem` says why not.
var problem = "";
Func<List<double[][]>, List<List<Tuple<int, bool>>>> chainsOf = ends =>
{
    problem = "";
    var all = ends.SelectMany(e => e).ToList();
    foreach (var end in all)
        if (all.Count(other => apart(end, other) < MeetMm) > 2)
        {
            problem = "More than two lines meet at " + spot(end) + ", so which way the bar goes is not known";
            return null;
        }
    var chains = new List<List<Tuple<int, bool>>>();
    var used = new HashSet<int>();
    while (used.Count < ends.Count)
    {
        // Start at a free end; when none is left, what remains is closed.
        var start = -1;
        var backwards = false;
        for (var i = 0; i < ends.Count && start < 0; i++)
        {
            if (used.Contains(i)) continue;
            for (var side = 0; side < 2 && start < 0; side++)
                if (all.Count(other => apart(ends[i][side], other) < MeetMm) == 1) { start = i; backwards = side == 1; }
        }
        if (start < 0) start = Enumerable.Range(0, ends.Count).First(i => !used.Contains(i));
        var chain = new List<Tuple<int, bool>>();
        while (start >= 0)
        {
            used.Add(start);
            chain.Add(Tuple.Create(start, backwards));
            var tip = ends[start][backwards ? 0 : 1];
            start = -1;
            for (var i = 0; i < ends.Count && start < 0; i++)
            {
                if (used.Contains(i)) continue;
                if (apart(ends[i][0], tip) < MeetMm) { start = i; backwards = false; }
                else if (apart(ends[i][1], tip) < MeetMm) { start = i; backwards = true; }
            }
        }
        chains.Add(chain);
    }
    return chains;
};
// ---- RUN ALONE: end

Func<XYZ, double[]> inMm = p => new[] { p.X * MillimetresPerFoot, p.Y * MillimetresPerFoot, p.Z * MillimetresPerFoot };
Func<double, string> mm = feet => Math.Round(feet * MillimetresPerFoot, 0).ToString("0", invariant);
Func<RebarBarType, double> diameterOf = t =>
{
#if REVIT2020 || REVIT2021
    return t.BarDiameter * MillimetresPerFoot;
#else
    return t.BarNominalDiameter * MillimetresPerFoot;
#endif
};

// ---------------------------------------------------------------------------
// WHAT WAS GIVEN: one host, and the curves of the bars.
// ---------------------------------------------------------------------------
var given = (elements ?? new List<Element>()).Where(e => e != null).GroupBy(e => e.Id).Select(g => g.First()).ToList();
var drawn = given.OfType<CurveElement>().ToList();
var hosts = given.Where(e => !(e is CurveElement)).ToList();
var host = hosts.Count == 1 ? hosts[0] : null;
var hostName = host == null ? "" : (host.Category == null ? "element" : host.Category.Name) + " '" + host.Name + "' (id " + host.Id + ")";
var curves = new List<Curve>();
var chains = new List<List<Tuple<int, bool>>>();
RebarBarType type = null;

if (hosts.Count == 0)
    refused = "No host was given. Select the ONE concrete element the bars go in, with the model lines the bars follow";
else if (hosts.Count > 1)
    refused = hosts.Count + " hosts were given. Bars go in ONE concrete element - select it, with the model lines the bars follow";
else if (!host.Document.Equals(doc))
    refused = hostName + " is in a linked model, and Revit puts bars only in concrete of this one";
else if (!RebarHostData.IsValidHost(host))
    refused = "Revit says " + hostName + " cannot hold rebar. It takes structural concrete walls, floors, foundations, beams "
        + "and columns";
else if (host.DesignOption != null && host.DesignOption.Id != DesignOption.GetActiveDesignOptionId(doc))
    refused = hostName + " is in the design option '" + host.DesignOption.Name + "', which is not the one being edited";
else if (drawn.Count > 0 && !notSaid(bars))
    refused = "Both drawn lines and typed bars were given. Give one of them";
else if (drawn.Count == 0 && notSaid(bars))
    refused = "What the bars follow was not said. Draw model lines or arcs where the bars go and select them with the host, or "
        + "type the points - bars=\"0,0,100; 3000,0,100\" in millimetres, a | between two bars. Heron works no bar out of the "
        + "face of a curved wall; that is Revit's own Free Form button";
else if (drawn.Any(c => c.ViewSpecific))
    refused = "A selected line is a detail line, drawn in one view. A bar needs MODEL lines";

if (refused.Length == 0 && doc.IsWorkshared)
{
    string owner;
    if (WorksharingUtils.GetCheckoutStatus(doc, host.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
        refused = hostName + " is being edited by " + owner + ". Ask them to relinquish it";
}

if (refused.Length == 0 && drawn.Count > 0)
{
    foreach (var element in drawn)
    {
        var curve = element.GeometryCurve;
        if (curve == null || !curve.IsBound)
        {
            refused = "The line id " + element.Id + " is a full circle or has no ends. A bar has two ends - draw it as arcs";
            break;
        }
        curves.Add(curve);
    }
}
if (refused.Length == 0 && drawn.Count == 0)
{
    var typed = barsOf(bars);
    if (typed == null)
        refused = "\"" + bars.Trim() + "\" is not a list of bars - \"x,y,z; x,y,z\" in MILLIMETRES, two points or more, with a | "
            + "between two bars";
    else
        foreach (var points in typed)
        {
            var chain = new List<Tuple<int, bool>>();
            for (var i = 0; i + 1 < points.Count && refused.Length == 0; i++)
            {
                if (apart(points[i], points[i + 1]) < MeetMm)
                {
                    refused = "Two points one after the other are both at " + spot(points[i]);
                    break;
                }
                chain.Add(Tuple.Create(curves.Count, false));
                curves.Add(Line.CreateBound(new XYZ(points[i][0], points[i][1], points[i][2]) / MillimetresPerFoot,
                    new XYZ(points[i + 1][0], points[i + 1][1], points[i + 1][2]) / MillimetresPerFoot));
            }
            chains.Add(chain);
        }
}
else if (refused.Length == 0)
{
    chains = chainsOf(curves.Select(c => new[] { inMm(c.GetEndPoint(0)), inMm(c.GetEndPoint(1)) }).ToList());
    if (chains == null) refused = problem;
}

// ---- the bars against the host ------------------------------------------------------
var outside = new List<string>();
var barCurves = new List<IList<Curve>>();
if (refused.Length == 0)
{
    var box = host.get_BoundingBox(null);
    var skin = MeetMm / MillimetresPerFoot;
    Func<XYZ, bool> inBox = p => box == null || (p.X > box.Min.X - skin && p.Y > box.Min.Y - skin && p.Z > box.Min.Z - skin
        && p.X < box.Max.X + skin && p.Y < box.Max.Y + skin && p.Z < box.Max.Z + skin);
    for (var i = 0; i < chains.Count && refused.Length == 0; i++)
    {
        IList<Curve> bar = chains[i].Select(link => link.Item2 ? curves[link.Item1].CreateReversed() : curves[link.Item1]).ToList();
        var length = bar.Sum(c => c.Length) * MillimetresPerFoot;
        var points = bar.SelectMany(c => c.Tessellate()).ToList();
        if (length < ShortestBarMm)
            refused = "Bar " + (i + 1) + " is " + length.ToString("0.#", invariant) + " mm long. Points are in MILLIMETRES - 3000, not 3";
        else if (!points.Any(p => inBox(p)))
            refused = "Bar " + (i + 1) + ", from " + spot(inMm(points[0])) + ", is nowhere inside the extents of " + hostName
                + ". Points are in millimetres from the project's internal origin";
        else if (!points.All(p => inBox(p))) outside.Add((i + 1).ToString());
        barCurves.Add(bar);
    }
}

// ---- the bar type: an exact name, or a diameter only one type has ---------------------
if (refused.Length == 0)
{
    var types = new FilteredElementCollector(doc).OfClass(typeof(RebarBarType)).Cast<RebarBarType>().OrderBy(t => diameterOf(t)).ToList();
    var loaded = types.Count == 0 ? "none" : string.Join(", ", types.Select(t => "'" + t.Name + "' " + diameterOf(t).ToString("0.#", invariant) + " mm"));
    var asked = (barType ?? "").Trim();
    type = types.FirstOrDefault(t => string.Equals(t.Name, asked, StringComparison.Ordinal));
    double diameter;
    var number = asked.EndsWith("mm", StringComparison.OrdinalIgnoreCase) ? asked.Substring(0, asked.Length - 2).Trim() : asked;
    if (type == null && double.TryParse(number, System.Globalization.NumberStyles.Float, invariant, out diameter))
    {
        var matching = types.Where(t => Math.Abs(diameterOf(t) - diameter) < 0.05).ToList();
        if (matching.Count == 1) type = matching[0];
        else if (matching.Count > 1)
            refused = matching.Count + " bar types are " + number + " mm: " + string.Join(", ", matching.Select(t => "'" + t.Name + "'"))
                + ". Say which, by its name";
    }
    if (type == null && refused.Length == 0)
        refused = (asked.Length == 0 ? "No bar type was named" : "No Rebar Bar Type is '" + asked + "'") + ". This model has: " + loaded
            + ". Give a name or a diameter in millimetres. CREATE_REBAR_BAR_TYPE makes one";
}

// ---------------------------------------------------------------------------
// MADE, REBUILT, READ BACK.
// ---------------------------------------------------------------------------
if (refused.Length == 0)
{
    var rebuildFailed = false;
    using (var step = new SubTransaction(doc))
    {
        try
        {
            step.Start();
            RebarFreeFormValidationResult answer;
#if REVIT2026_OR_GREATER
            var result = Rebar.CreateFreeForm(doc, type, host, barCurves, RebarStyle.Standard);
            var made = result.Rebar;
            answer = result.Error;
#else
            var made = Rebar.CreateFreeForm(doc, type, host, barCurves, out answer);
#endif
            if (made == null || answer != RebarFreeFormValidationResult.Success)
                throw new InvalidOperationException(answer == RebarFreeFormValidationResult.RebarCantBeBent
                    ? "a '" + type.Name + "' bar cannot be bent to these curves - a leg is too short or an arc too tight for its bend diameter"
                    : answer == RebarFreeFormValidationResult.InvalidLoop ? "Revit does not take one of these chains as a bar"
                    : "Revit answers " + answer);
            try { doc.Regenerate(); }
            catch (Exception) { rebuildFailed = true; throw; }

            if (!made.IsValidObject || !made.IsRebarFreeForm()) throw new InvalidOperationException("what Revit made is not a free-form bar");
            if (made.GetHostId() != host.Id) throw new InvalidOperationException("Revit put it in another host");
            if (made.GetTypeId() != type.Id) throw new InvalidOperationException("Revit gave it another bar type");
            if (made.Quantity != barCurves.Count)
                throw new InvalidOperationException("Revit made " + made.Quantity + " bar(s) of the " + barCurves.Count + " given");

            var told = new List<string>();
            for (var i = 0; i < barCurves.Count; i++)
            {
                var first = barCurves[i][0].GetEndPoint(0);
                var last = barCurves[i][barCurves[i].Count - 1].GetEndPoint(1);
                var line = "bar " + (i + 1) + ": from " + spot(inMm(first)) + " to " + spot(inMm(last)) + ", " + barCurves[i].Count + " curve(s), ";
                try
                {
                    var centre = made.GetCenterlineCurves(false, false, false, MultiplanarOption.IncludeAllMultiplanarCurves, i);
                    line += "centre line " + mm(centre.Sum(c => c.Length)) + " mm";
                    var a = centre[0].GetEndPoint(0);
                    var b = centre[centre.Count - 1].GetEndPoint(1);
                    var off = Math.Min(Math.Max(a.DistanceTo(first), b.DistanceTo(last)), Math.Max(a.DistanceTo(last), b.DistanceTo(first)));
                    if (off * MillimetresPerFoot > MeetMm) line += ", ITS ENDS READ " + mm(off) + " mm FROM WHERE THEY WERE GIVEN";
                }
                catch (Exception ex) { line += "WHERE IT RUNS COULD NOT BE READ (" + ex.Message + ")"; }
                told.Add(line);
            }
            step.Commit();
            placed.Add(made.Id);
            eachBar = string.Join("\n", told);
            findings.Add("One free-form set, id " + made.Id + ", of " + made.Quantity + " bar(s) '" + type.Name + "' in " + hostName
                + ", read back.");
            findings.Add("It is UNCONSTRAINED: it does not follow the concrete when that changes, and no constraint or layout can be "
                + "given to it later. It has no hooks and its style is Standard.");
            if (outside.Count > 0)
                findings.Add("Bar(s) " + string.Join(", ", outside) + " run partly OUTSIDE the extents of " + hostName + ".");
            findings.Add("Whether the bars keep the cover, or run into other bars, was not checked.");
            if (drawn.Count > 0) findings.Add("The " + drawn.Count + " model line(s) are still there.");
        }
        catch (Exception ex)
        {
            if (rebuildFailed)
                throw new InvalidOperationException("Revit could not rebuild the model with these bars: " + ex.Message + " Nothing was kept.");
            if (step.HasStarted() && !step.HasEnded()) step.RollBack();
            refused = "The bars were not made in " + hostName + ": " + ex.Message;
        }
    }
}
if (refused.Length > 0)
{
    refused = refused.TrimEnd('.') + ". Nothing was placed.";
    findings.Add(refused);
}
