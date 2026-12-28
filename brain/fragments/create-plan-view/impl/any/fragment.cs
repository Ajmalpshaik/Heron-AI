// NOT STANDALONE. Assumes `doc`, `levelId`, `planKind` and `viewName` are in
// scope; leaves `created`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// THE VIEW TYPE IS FOUND BY WHAT IT IS, NOT BY ITS NAME. Every project renames
// its view family types, so matching on `ViewFamily.FloorPlan` finds the right
// one in a template nobody here has seen. Matching on the string "Floor Plan"
// finds it in an English project set up the default way and nowhere else.
//
// FLOOR AND CEILING ARE DIFFERENT DRAWINGS, and the difference is not cosmetic:
// a reflected ceiling plan looks UPWARD. Handing somebody an RCP when they
// wanted a floor plan gives a drawing that is correct, unexpected and wastes
// the trip, so the kind is required rather than defaulted.
//
// VERSION 2 (2026-12-03, FRAGMENT-ISSUES row 5b-1532, issue #919, on the
// owner's yes) - A STRUCTURAL PLAN. A kind that says "structural" makes a
// plan from a view type whose family is ViewFamily.StructuralPlan - found by
// what it is, like the other two - and is refused by name when the project's
// template has none. It is asked before floor, because "structural plan"
// also says "plan". A floor or ceiling kind runs as version 1.
//
// VERSION 3 (2026-12-26, row 5b-2334, issue #2119) - AN AREA PLAN AND A SITE
// PLAN ARE REFUSED, NOT MADE AS A FLOOR PLAN. Both say "plan", and "plan" alone
// is read as a floor plan. An area plan is another tool's, CREATE_AREA_PLAN;
// Revit has no site plan kind at all - its own Site view is a floor plan. A
// kind that also says floor, ceiling or structural is read as before.
//
// VERSION 4 (2026-12-28, row 5b-2644) - A NAME ANOTHER PLAN OF THE KIND HAS is
// refused naming that plan, before one is made. CREATE_CALLOUT was seen throwing
// "Name must be unique." on Revit 2024, and this set the name the same way.
//
// THIS DOES NOT CHECK WHETHER A PLAN ALREADY EXISTS. Revit's own Plan Views
// dialog hides levels that already have one, which reads like a rule and is
// not: the API creates a second happily, and a second plan on a level is a
// normal thing to want. Refusing here would block a legitimate job on a
// misreading of the UI.

ElementId created = null;
string refused = null;
var findings = new List<string>();

var kind = (planKind ?? "").Trim().ToLowerInvariant();

// VERSION 2: structural first - "structural plan" says "plan" too.
var wantStructural = kind.Contains("structur");
var wantCeiling = !wantStructural && (kind.Contains("ceiling") || kind.Contains("rcp"));
var wantFloor = !wantStructural && (kind.Contains("floor") || kind.Contains("plan") && !wantCeiling);

// VERSION 3: said with no other kind beside it.
var saysAKind = wantStructural || wantCeiling || kind.Contains("floor");
var wantArea = !saysAKind && kind.Contains("area");
var wantSite = !saysAKind && !wantArea && kind.Contains("site");

if (wantArea)
{
    refused = "an area plan is made from an area scheme, and CREATE_AREA_PLAN makes it. This makes a floor plan, a "
            + "reflected ceiling plan or a structural plan, so nothing was made";
}
else if (wantSite)
{
    refused = "Revit has no site plan kind of its own - its Site view is a floor plan with a wide view range. Say "
            + "\"floor plan\" for the level the site is on. Nothing was made";
}
else if (!wantCeiling && !wantFloor && !wantStructural)
{
    refused = "say which plan - a floor plan, a reflected ceiling plan or a structural plan. "
            + "They are different drawings and an RCP looks upward";
}
else if (!(doc.GetElement(levelId) is Level))
{
    refused = "that is not a level in this project, and a plan is a plan OF a level";
}
else
{
    var family = wantStructural ? ViewFamily.StructuralPlan
               : wantCeiling ? ViewFamily.CeilingPlan : ViewFamily.FloorPlan;

    ViewFamilyType planType = null;
    foreach (var candidate in new FilteredElementCollector(doc)
                                  .OfClass(typeof(ViewFamilyType))
                                  .Cast<ViewFamilyType>())
    {
        if (candidate.ViewFamily == family) { planType = candidate; break; }
    }

    // VERSION 4: a name another plan of this kind has is refused BEFORE a plan is
    // made. An empty request keeps the name Revit gives, which is the level's.
    var name = (viewName ?? "").Trim();
    var sameKind = wantStructural ? ViewType.EngineeringPlan
                 : wantCeiling ? ViewType.CeilingPlan : ViewType.FloorPlan;
    var holder = name.Length == 0 ? null
        : new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
              .FirstOrDefault(each => !each.IsTemplate && each.ViewType == sameKind && each.Name == name);

    if (holder != null)
    {
        refused = string.Format("the name \"{0}\" is taken: the {1} with id {2} has it, and Revit wants each name "
            + "once. Give the plan another name. Nothing was made", name, holder.ViewType, holder.Id);
    }
    else if (planType == null)
    {
        refused = string.Format(
            "this project's template carries no {0} view type, so there is nothing to "
            + "create one from", wantStructural ? "structural plan"
                                 : wantCeiling ? "ceiling plan" : "floor plan");
    }
    else
    {
        var making = new SubTransaction(doc);
        try
        {
            making.Start();
            var view = ViewPlan.Create(doc, planType.Id, levelId);

            if (view == null)
            {
                refused = "Revit declined to create the plan";
            }
            else
            {
                if (name.Length > 0) view.Name = name;
                making.Commit();
                created = view.Id;
                // VERSION 5 (row 5b-2708): the new plan by its name; `created` is an id alone.
                findings.Add(string.Format("{0} '{1}' made, id {2}, of the level '{3}', scale 1:{4}, type '{5}'",
                    wantStructural ? "Structural plan" : wantCeiling ? "Ceiling plan" : "Floor plan", view.Name, view.Id,
                    doc.GetElement(levelId).Name, view.Scale, planType.Name));
            }
        }
        catch (Exception ex)
        {
            refused = "Revit would not make it: " + ex.Message + " Nothing was made";
        }
        if (making.HasStarted() && !making.HasEnded()) making.RollBack();
    }
}
