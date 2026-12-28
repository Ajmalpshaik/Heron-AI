// NOT STANDALONE. Assumes `doc`, `parentView`, `corner`, `opposite`,
// `viewScale` and `viewName` are in scope; leaves `created` and `refused`
// behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// VERSION 2 (2026-12-28, FRAGMENT-ISSUES row 5b-2644) - A NAME ANOTHER VIEW HAS
// is refused before anything is made, naming that view. Seen on Revit 2024: the
// call threw "Name must be unique." Anything else Revit will not take puts the
// callout back and is said in its words. Corners typed in metres are refused, and
// the rectangle is measured along the view's own right and up, so a callout on a
// section is no longer refused for having no width in X or Y.
//
// NO UNIT CONVERSION. The two points arrive as XYZ, already in Revit's feet.
//
// THE CALLOUT TYPE MATCHES THE PARENT, and that is not a detail. A callout of a
// plan is a plan; a callout of a section is a section. Handing CreateCallout a
// view family type that does not match the parent is rejected, so the type is
// taken from what the parent IS rather than from a fixed choice.
//
// A CALLOUT ON A 3D VIEW OR A SCHEDULE IS NOT A THING. Refused with the reason,
// because the alternative is an exception naming a view family type, which
// tells a modeller nothing about what to do instead.
//
// THE TWO POINTS ARE OPPOSITE CORNERS, and a degenerate rectangle gives a
// callout with no area - which Revit will make, and which is invisible on the
// drawing and impossible to select.

ElementId created = null;
string refused = null;

var name = (viewName ?? "").Trim();

if (parentView == null || parentView.IsTemplate)
{
    refused = "a callout is drawn on a real view - a template is not one";
}
else if (parentView is View3D || parentView is ViewSchedule || parentView is ViewSheet)
{
    refused = "a callout goes on a plan, a section or an elevation. A 3D view, a "
            + "schedule and a sheet have nothing to enlarge";
}
else if (corner == null || opposite == null)
{
    refused = "a callout needs two opposite corners";
}
else if (Math.Abs((opposite - corner).DotProduct(parentView.RightDirection)) < 1e-6
      || Math.Abs((opposite - corner).DotProduct(parentView.UpDirection)) < 1e-6)
{
    // MEASURED IN THE VIEW (version 2): a section's height is not X or Y.
    // Revit makes it, and it is invisible on the drawing and cannot be picked.
    refused = "the two corners give a rectangle with no width or no height - the "
            + "callout would be invisible and unselectable";
}
else if (viewScale <= 0)
{
    refused = "give the scale. A callout at the parent's scale shows nothing new, and "
            + "enlarging is the whole point of one";
}
else if (Math.Max(Math.Abs((opposite - corner).DotProduct(parentView.RightDirection)),
                  Math.Abs((opposite - corner).DotProduct(parentView.UpDirection))) * 304.8
         < Math.Max(1, parentView.Scale))
{
    // METRES TYPED FOR MILLIMETRES (version 2), at SET_VIEW_CROP's limit.
    refused = string.Format("the two corners are {0:0.#} mm apart at the most, which at the parent's 1:{1} is less "
            + "than 1 mm on the sheet. They are typed in millimetres: 12 metres is 12000. Nothing was made",
            Math.Max(Math.Abs((opposite - corner).DotProduct(parentView.RightDirection)),
                     Math.Abs((opposite - corner).DotProduct(parentView.UpDirection))) * 304.8,
            parentView.Scale);
}
else if (name.Length > 0 && new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
             .Any(each => !each.IsTemplate && each.ViewType == parentView.ViewType && each.Name == name))
{
    // VERSION 2: asked BEFORE anything is made. A callout is a view of its
    // parent's kind, and Revit wants each name once among those.
    var holder = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
             .First(each => !each.IsTemplate && each.ViewType == parentView.ViewType && each.Name == name);
    refused = string.Format("the name \"{0}\" is taken: the {1} with id {2} has it, and Revit wants each name once. "
            + "Give the callout another name. Nothing was made", name, holder.ViewType, holder.Id);
}
else
{
    // The callout's type has to match what the parent IS - a callout of a plan
    // is a plan. Taking the parent's own type is what guarantees that.
    var parentType = doc.GetElement(parentView.GetTypeId()) as ViewFamilyType;

    if (parentType == null)
    {
        refused = "the parent view has no view family type to match, so there is nothing "
                + "to make a callout of it from";
    }
    else
    {
        // VERSION 2: whatever Revit will not take, the callout goes back with it.
        var making = new SubTransaction(doc);
        try
        {
            making.Start();
            var view = ViewSection.CreateCallout(doc, parentView.Id, parentType.Id,
                                                 corner, opposite);

            if (view == null)
            {
                refused = "Revit declined to create the callout";
            }
            else
            {
                view.Scale = viewScale;
                if (name.Length > 0) view.Name = name;
                making.Commit();
                created = view.Id;
            }
        }
        catch (Exception ex)
        {
            refused = "Revit would not make it: " + ex.Message + " Nothing was made";
        }
        if (making.HasStarted() && !making.HasEnded()) making.RollBack();
    }
}
