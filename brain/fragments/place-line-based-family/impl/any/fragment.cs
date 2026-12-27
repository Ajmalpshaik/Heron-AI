// NOT STANDALONE. Assumes `doc`, `symbol`, `curves`, `level`, `structuralType`
// and `view` are in scope; leaves `placed`, `failed`, `refused` and `findings`.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Curves are internal FEET.
//
// THE CURVE OVERLOAD IS THE POINT OF THIS FILE. Every other placement fragment
// here calls NewFamilyInstance(XYZ, ...), which cannot express a beam: a beam
// is driven by the LINE between its two ends, not by a point.
//
// THE STRUCTURAL TYPE IS THE CALLER'S, NOT A DEFAULT. Beam and Brace are the
// same call with a different enum, and Revit's analytical model, its schedules
// and the load take-off all follow it.
//
// VERSION 3 (2026-12-27, row 5b-2468). HOW THE FAMILY IS PLACED DECIDES:
//   * structural framing (CurveDrivenStructural) - as before, along each line as
//     beam, brace or column, whichever is asked. Left out: it is asked for.
//   * a line-based family (CurveBased) - along each line, on the level. It lies
//     on its level, so a line given at another height is brought to the level's
//     and that is said; a line that rises is refused.
//   * a line-based DETAIL item (CurveBasedDetail) - along each line in the view
//     named, where it is drawn and nowhere else. The line is brought straight
//     onto the view's own plane, as it is seen in that view.
//   * anything else is refused BEFORE the type is activated, with the capability
//     that does place it. Version 2 sent every one of them to Revit as asked.
// The last two are read back: both ends within 1 mm, or it is taken out again.
// Where nothing is placed, everything is rolled back - the type is not left
// activated either - and `refused` says why.

var placed = new List<ElementId>();
var failed = 0;
var refused = "";
var findings = new List<string>();

{
    var asked = (structuralType ?? "").Trim().ToLowerInvariant();
    if (asked == "none" || asked == "nonstructural" || asked == "non-structural") asked = "";
    var wanted = asked == "beam" ? StructuralType.Beam
        : asked == "brace" ? StructuralType.Brace
        : asked == "column" ? StructuralType.Column
        : StructuralType.NonStructural;

    var family = symbol == null ? null : symbol.Family;
    var kind = family == null ? FamilyPlacementType.Invalid : family.FamilyPlacementType;
    var inFamily = doc.IsFamilyDocument;
    // A slanted column is a column family placed along a line, and a column
    // family says "between two levels".
    var framing = kind == FamilyPlacementType.CurveDrivenStructural
        || (family != null && family.FamilyCategory != null
            && family.FamilyCategory.Id.Equals(new ElementId(BuiltInCategory.OST_StructuralFraming)))
        || (kind == FamilyPlacementType.TwoLevelsBased && (asked == "column" || asked == ""));
    var alongLine = !framing && kind == FamilyPlacementType.CurveBased;
    var inView = !framing && kind == FamilyPlacementType.CurveBasedDetail;
    var called = symbol == null ? "" : "'" + symbol.FamilyName + ": " + symbol.Name + "'";

    if (asked.Length > 0 && wanted == StructuralType.NonStructural)
        refused = string.Format(
            "'{0}' is not a line-based structural type. Say beam, brace or column - "
            + "a footing and anything non-structural are placed at a POINT, which is "
            + "PLACE_FAMILY_INSTANCES. A line-based family that is not structural takes none: "
            + "leave structuralType out", structuralType);
    else if (curves == null || curves.Count == 0)
        refused = "No lines were given, so there is nothing to place along";
    else if (symbol == null)
        refused = "No family type was given";
    else if (!framing && !alongLine && !inView)
        refused = called + " is not placed along a line - "
            + (kind == FamilyPlacementType.Adaptive ? "it is placed by its own points: PLACE_ADAPTIVE_COMPONENTS"
                : kind == FamilyPlacementType.ViewBased ? "it is a detail item or symbol placed at a point: PLACE_DETAIL_COMPONENTS"
                : kind == FamilyPlacementType.OneLevelBasedHosted ? "it goes in a wall, floor, ceiling or roof: PLACE_HOSTED_FAMILY"
                : kind == FamilyPlacementType.TwoLevelsBased ? "it is a column: as a slanted column it takes structuralType column, "
                    + "and at a point it is PLACE_FAMILY_INSTANCES"
                : "it is placed at a point: PLACE_FAMILY_INSTANCES");
    else if (framing && asked.Length == 0)
        refused = called + " is a structural family, so say what it is placed as: structuralType beam, brace or column";
    else if (!framing && asked.Length > 0)
        refused = called + " is a line-based " + (inView ? "detail item" : "family") + ", not structural framing, so it is not placed as a "
            + asked + " - leave structuralType out";
    else if (inView && view == null)
        refused = called + " is a line-based detail item, which is drawn in one view - name the view";
    else if (inView && (view.IsTemplate || view is View3D || view is ViewSchedule))
        refused = "'" + view.Name + "' is a " + (view.IsTemplate ? "view template" : view is View3D ? "3D view" : "schedule")
            + ", and a detail item is drawn only in a 2D view - a plan, a section, an elevation or a drafting view";
    else if (!inView && inFamily)
        refused = "This is a family, and a model family is placed along a line only in a project";
    else if (alongLine && level == null)
        refused = called + " is a line-based family, which lies on a level - name the level";

    if (refused.Length == 0)
    {
        // Why a line took none, said once per reason with the numbers of the
        // lines it is about (version 2, row 5b-2341).
        var reasons = new List<string>();
        var linesFor = new Dictionary<string, List<int>>();
        Action<int, string> refuse = (line, why) =>
        {
            failed++;
            if (!linesFor.ContainsKey(why)) { linesFor[why] = new List<int>(); reasons.Add(why); }
            linesFor[why].Add(line);
        };
        Func<double, string> mm = feet => (Math.Round(feet * 304.8, 1) + 0.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        const double OneMm = 1 / 304.8;

        // Each one made: its line's number, the instance and the line it must read back on.
        var made = new List<Tuple<int, FamilyInstance, Curve>>();
        var brought = new List<int>();

        // The type's activation and every placement, taken back whole when none holds.
        var all = new SubTransaction(doc);
        all.Start();

        // AN UNACTIVATED SYMBOL PLACES NOTHING AND SAYS NOTHING. Same trap
        // PLACE_FAMILY_INSTANCES exists to close.
        if (!symbol.IsActive)
        {
            symbol.Activate();
            doc.Regenerate();
        }

        for (var i = 0; i < curves.Count; i++)
        {
            var curve = curves[i];
            if (curve == null) { refuse(i + 1, "no line was given there"); continue; }
            try
            {
                FamilyInstance instance;
                if (inView)
                {
                    // Seen square on, the line lies on the view's plane.
                    var straight = curve as Line;
                    if (straight == null) { refuse(i + 1, "a line-based detail item takes a straight line"); continue; }
                    Func<XYZ, XYZ> onView = p => p.Subtract(view.ViewDirection.Multiply(p.Subtract(view.Origin).DotProduct(view.ViewDirection)));
                    var from = onView(straight.GetEndPoint(0));
                    var to = onView(straight.GetEndPoint(1));
                    if (from.DistanceTo(to) < doc.Application.ShortCurveTolerance)
                    {
                        refuse(i + 1, "in '" + view.Name + "' that line has no length - it runs straight into the view");
                        continue;
                    }
                    straight = Line.CreateBound(from, to);
                    instance = inFamily ? doc.FamilyCreate.NewFamilyInstance(straight, symbol, view)
                        : doc.Create.NewFamilyInstance(straight, symbol, view);
                    curve = straight;
                }
                else if (alongLine)
                {
                    var low = curve.GetEndPoint(0).Z;
                    if (Math.Abs(low - curve.GetEndPoint(1).Z) > OneMm)
                    {
                        refuse(i + 1, "it rises from " + mm(low) + " to " + mm(curve.GetEndPoint(1).Z)
                            + " mm, and a line-based family lies flat on its level");
                        continue;
                    }
                    if (Math.Abs(low - level.ProjectElevation) > OneMm)
                    {
                        curve = curve.CreateTransformed(Transform.CreateTranslation(new XYZ(0, 0, level.ProjectElevation - low)));
                        brought.Add(i + 1);
                    }
                    instance = doc.Create.NewFamilyInstance(curve, symbol, level, StructuralType.NonStructural);
                }
                else instance = doc.Create.NewFamilyInstance(curve, symbol, level, wanted);

                if (instance == null) refuse(i + 1, "Revit placed nothing and gave no reason");
                else made.Add(Tuple.Create(i + 1, instance, curve));
            }
            catch (Exception notPlaced)
            {
                refuse(i + 1, "Revit refused: " + notPlaced.Message);
            }
        }

        // READ BACK. Outside the loop's catch, so a model Revit cannot work out
        // again stops the call and the whole of it is taken back.
        if (made.Count > 0) doc.Regenerate();
        foreach (var one in made)
        {
            var again = doc.GetElement(one.Item2.Id) as FamilyInstance;
            var lies = again == null ? null : again.Location as LocationCurve;
            var now = lies == null ? null : lies.Curve;
            var miss = now == null || !now.IsBound ? -1.0
                : Math.Max(now.GetEndPoint(0).DistanceTo(one.Item3.GetEndPoint(0)), now.GetEndPoint(1).DistanceTo(one.Item3.GetEndPoint(1)));
            string wrong = null;
            if (again == null) wrong = "it is not in the model when read back";
            else if (inView && !again.OwnerViewId.Equals(view.Id)) wrong = "it reads back in another view than '" + view.Name + "'";
            else if (miss > OneMm) wrong = "its ends read back " + mm(miss) + " mm from the line asked";
            else if (miss < 0 && !framing) wrong = "its two ends could not be read back";

            // A structural member stays, as it always has, and is named.
            if (wrong == null || (framing && again != null))
            {
                placed.Add(one.Item2.Id);
                if (wrong != null) findings.Add("Line " + one.Item1 + ": placed, id " + one.Item2.Id + ", but " + wrong);
            }
            else
            {
                if (again != null) doc.Delete(again.Id);
                brought.Remove(one.Item1);
                refuse(one.Item1, wrong + ", so it was taken out again");
            }
        }
        if (placed.Count == 0) all.RollBack();
        else all.Commit();

        findings.Insert(0, string.Format(
            "{0} placed {1}, {2} line(s) could not take one",
            placed.Count,
            inView ? "in the view '" + view.Name + "'"
                : (alongLine ? "along its line" : "as " + wanted) + " on '" + (level == null ? "(no level)" : level.Name) + "'",
            failed));
        if (placed.Count > 0 && !framing) findings.Add("Each one's two ends read back within 1 mm of its line");
        if (brought.Count > 0 && placed.Count > 0)
            findings.Add("Line " + string.Join(", ", brought) + ": given at another height, and placed at the height of '" + level.Name
                + "', " + mm(level.ProjectElevation) + " mm");
        var why = reasons.Select(r => string.Format("Line {0}: {1}", string.Join(", ", linesFor[r]), r)).ToList();
        findings.AddRange(why);
        if (placed.Count == 0) refused = "Nothing was placed. " + string.Join(". ", why);
    }
    else findings.Add(refused);
}
