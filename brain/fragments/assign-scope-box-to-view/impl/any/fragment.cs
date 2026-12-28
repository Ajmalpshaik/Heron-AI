// NOT STANDALONE. Assumes `doc`, `views`, `scopeBoxName`, `elements` and
// `onDatums` are in scope; leaves `assigned`, `datumsAssigned` and `refused`
// behind.
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 2 (2026-12-03, the owner's yes on WN-64, issue #1012): A SCOPE BOX
// ON GRIDS, LEVELS AND REFERENCE PLANES TOO. A datum's own Scope Box is
// DATUM_VOLUME_OF_INTEREST, beside the view's VIEWER_VOLUME_OF_INTEREST_CROP;
// both are written as an ElementId. The datums are the `elements` handed on -
// the selection or a chain - and they are written ONLY when `onDatums` is
// true: a modeller who has grids selected and asks for a scope box on some
// plans has not asked for the grids to change. Anything in `elements` that
// is not a grid, a level or a reference plane is named in `refused`.
//
// A SCOPE BOX CANNOT BE CREATED FROM CODE ON ANY RELEASE HERE. Revit exposes no
// create call. The box is drawn once by hand and this puts it on as many views
// as the set needs - which is where the repeated work is.
//
// CLEARING IS THE SAME OPERATION. An empty name writes InvalidElementId, which
// is what "None" holds in the properties palette. VERSION 3 (2026-12-28,
// FRAGMENT-ISSUES row 5b-2775): a name no scope box has - "none" was typed - is
// refused as before, and the refusal says that an empty name takes it off.
//
// THE VALUE IS WRITTEN AS AN ElementId, NEVER AS A NUMBER. The type went 64-bit
// at 2024 and reading one as an integer was removed by 2026; an id compared to
// an id is unaffected by both.

var assigned = 0;
var datumsAssigned = 0;
var refused = new List<string>();

var clearing = string.IsNullOrEmpty(scopeBoxName);
Element scopeBox = null;

if (!clearing)
{
    foreach (var element in new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_VolumeOfInterest).WhereElementIsNotElementType())
    {
        if (string.Equals(element.Name, scopeBoxName, StringComparison.OrdinalIgnoreCase))
        {
            scopeBox = element;
            break;
        }
    }
}

if (!clearing && scopeBox == null)
{
    var available = new List<string>();
    foreach (var element in new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_VolumeOfInterest).WhereElementIsNotElementType())
    {
        available.Add(element.Name);
    }

    refused.Add(available.Count == 0
        ? string.Format("no scope box called '{0}', and this model has NONE at all. Revit exposes no "
            + "way to create one from code - draw it once by hand under the View tab, then run this. "
            + "To take a scope box off, leave the name EMPTY",
            scopeBoxName)
        : string.Format("no scope box called '{0}'. This model has: {1}. To take the scope box off "
            + "instead, leave the name EMPTY",
            scopeBoxName, string.Join(", ", available)));
}
else
{
    var targetId = scopeBox == null ? ElementId.InvalidElementId : scopeBox.Id;

    // NOTHING TO PUT IT ON is said, never a silent nought (version 2 made the
    // views optional, so a request can now arrive with neither).
    if ((views == null || views.Count == 0) && !onDatums)
    {
        refused.Add("no view was named, and a scope box on grids, levels or reference planes was "
            + "not asked for - nothing was changed. Name the views, or ask for the selected datums");
    }

    foreach (var view in views ?? new List<View>())
    {
        if (view == null || !view.IsValidObject) continue;

        var parameter = view.get_Parameter(BuiltInParameter.VIEWER_VOLUME_OF_INTEREST_CROP);

        if (parameter == null)
        {
            refused.Add(string.Format("'{0}' ({1}) has no scope box property - a schedule, a legend "
                + "and a sheet cannot take one", view.Name, view.ViewType));
            continue;
        }
        if (parameter.IsReadOnly)
        {
            refused.Add(string.Format("'{0}': the scope box is read-only here, usually because a view "
                + "template controls it - change the template instead", view.Name));
            continue;
        }

        try
        {
            parameter.Set(targetId);
            assigned++;
        }
        catch (Exception ex)
        {
            refused.Add(string.Format("'{0}': {1}", view.Name, ex.Message));
        }
    }

    // THE DATUMS - only when asked for by name of the job, never because
    // something happened to be selected (version 2).
    if (onDatums)
    {
        var givenDatums = 0;
        foreach (var element in elements ?? new List<Element>())
        {
            if (element == null || !element.IsValidObject) continue;

            string kind = element is Grid ? "grid"
                : element is Level ? "level"
                : element is ReferencePlane ? "reference plane"
                : null;
            var label = string.IsNullOrEmpty(element.Name)
                ? string.Format("element {0}", element.Id)
                : string.Format("'{0}'", element.Name);

            if (kind == null)
            {
                var category = element.Category == null ? "no category" : element.Category.Name;
                refused.Add(string.Format("{0} ({1}) is not a grid, a level or a reference plane - "
                    + "only those take a scope box of their own", label, category));
                continue;
            }
            givenDatums++;

            var parameter = element.get_Parameter(BuiltInParameter.DATUM_VOLUME_OF_INTEREST);
            if (parameter == null)
            {
                refused.Add(string.Format("{0} ({1}) has no Scope Box property here", label, kind));
                continue;
            }
            if (parameter.IsReadOnly)
            {
                refused.Add(string.Format("{0} ({1}): the scope box is read-only here", label, kind));
                continue;
            }

            try
            {
                parameter.Set(targetId);
                datumsAssigned++;
            }
            catch (Exception ex)
            {
                refused.Add(string.Format("{0} ({1}): {2}", label, kind, ex.Message));
            }
        }

        if (givenDatums == 0 && (elements == null || elements.Count == 0))
        {
            refused.Add("a scope box on datums was asked for, and no grid, level or reference "
                + "plane was handed on - select them in Revit first, then ask again");
        }
    }
}
