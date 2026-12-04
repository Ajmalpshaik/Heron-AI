// NOT STANDALONE. Assumes `doc`, `view` and `elements` are in scope; leaves
// `extents`, `twoD`, `threeD`, `notShown`, `notADatum` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none. Nothing is switched -
// switching an end between 3D and 2D is SET_DATUM_EXTENT_TYPE's job, and that
// is a change (row 158, issue #954: "is this grid 2d or 3d here" was declared
// on it, so a question was handed a write).
//
// WHAT THE 3D / 2D TOGGLE AT EACH END OF A GRID OR LEVEL SAYS, IN ONE VIEW.
// Each END is asked on its own, because only one is usually dragged: 3D
// means the end sits on the extent shared by every view (Model), 2D means it
// has its own extent in this view only (ViewSpecific).
//
// A DATUM THIS VIEW DOES NOT SHOW is counted in `notShown`, never read as 3D
// or 2D (D-64): Revit will not answer for an end it does not draw.
//
// ONLY GRIDS AND LEVELS, as SET_DATUM_EXTENT_TYPE takes. Anything else handed
// in is counted in `notADatum`.

var lines = new List<string>();
var twoD = 0;
var threeD = 0;
var notShown = 0;
var notADatum = 0;
var findings = new List<string>();

if (view == null)
{
    findings.Add("No view was given. Whether a grid or level is 3D or 2D is asked PER VIEW - name the view.");
}
else if (elements == null || elements.Count == 0)
{
    findings.Add("No grids or levels were given - select them, or hand them on from a filter.");
}
else
{
    var ends = new[] { DatumEnds.End0, DatumEnds.End1 };
    foreach (var element in elements)
    {
        if (element == null) continue;
        var datum = element as DatumPlane;
        if (datum == null || !(datum is Grid || datum is Level))
        {
            notADatum++;
            continue;
        }

        var words = new List<string>();
        var anyTwoD = false;
        var answered = 0;
        for (var i = 0; i < ends.Length; i++)
        {
            DatumExtentType current;
            try { current = datum.GetDatumExtentTypeInView(ends[i], view); }
            catch (Exception) { continue; }
            answered++;
            if (current == DatumExtentType.ViewSpecific)
            {
                anyTwoD = true;
                words.Add("end " + (i + 1) + " 2D (this view only)");
            }
            else words.Add("end " + (i + 1) + " 3D (shared by every view)");
        }

        var label = (datum is Grid ? "Grid " : "Level ") + (datum.Name ?? "(no name)");
        if (answered == 0)
        {
            notShown++;
            lines.Add(label + " - not shown in this view, so it has no 3D or 2D here");
            continue;
        }
        if (anyTwoD) twoD++; else threeD++;
        lines.Add(label + " - " + (anyTwoD ? "2D" : "3D") + ": " + string.Join(", ", words.ToArray()));
    }

    findings.Add(string.Format("In {0}: {1} datum(s) 3D at every end shown, {2} with at least one end 2D, {3} "
        + "not shown in this view, {4} handed in were not grids or levels. A 2D end moves in this view only; "
        + "a 3D end moves in every view that shows it.",
        view.Name, threeD, twoD, notShown, notADatum));
}
var extents = string.Join("\n", lines.ToArray());
