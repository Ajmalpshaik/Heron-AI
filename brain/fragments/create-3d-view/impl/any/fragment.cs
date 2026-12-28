// NOT STANDALONE. Assumes `doc`, `viewFamilyTypeId` and `name` are in scope;
// leaves `viewId`, `named`, `refusalReason`, `refusedWhy` and `findings` behind, and the
// yes/no `refused`, which is printed and not declared.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 3 (2026-12-28, row 5b-2870) - A REFUSAL READS REFUSED. Seen on Revit 2024: a
// type that is no 3D type read NOTHING CHANGED, because a declared yes/no `refused`
// was asked first and holds no reason. `refusalReason` holds it. What is made is
// unchanged.
//
// VERSION 2 (2026-12-28, row 5b-2509) - A REFUSED VIEW, AND A NAME THAT DID NOT
// TAKE, SAY WHY, in `refusedWhy`. Version 1 answered "refused True" and "named
// False" and nothing more. What is made is unchanged.
//
// THE NAME IS SET SEPARATELY AND CAN FAIL ON ITS OWN. Revit refuses a view
// name that is already used, and it throws when it does - which would abandon
// a view that has ALREADY BEEN CREATED. So the view is made first, the name
// attempted after, and `named` reports whether it took. A caller gets a usable
// view with Revit's default name rather than an exception and an orphan.
//
// That split is the whole reason `named` exists as a separate output. Folding
// it into `refused` would report a complete failure for a view that is sitting
// in the Project Browser working perfectly.
//
// AN ISOMETRIC AND NOTHING ELSE. No section box, no isolation, no camera. Each
// of those is its own capability acting ON this view, and doing them here
// would make the fragment unusable for the cases that want only one.

var viewId = ElementId.InvalidElementId;
var named = false;
var refused = false;
var refusedWhy = new List<string>();

Func<Exception, string> words = failure => (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.');

var findings = new List<string>();

// VERSION 4 (row 5b-2652): a name another 3D view has is refused naming that view, before
// one is made. A plan or a section may have the same name. Any other name Revit will not
// take still leaves the view, and `refusedWhy` says which name it has.
var holder = string.IsNullOrEmpty(name) ? null
    : new FilteredElementCollector(doc).OfClass(typeof(View3D)).Cast<View3D>()
          .FirstOrDefault(each => !each.IsTemplate && each.ViewType == ViewType.ThreeD && each.Name == name);

if (holder != null)
{
    refused = true;
    refusedWhy.Add(string.Format("no 3D view was made - the name '{0}' is taken: the 3D view '{1}' with id {2} has it. "
        + "Give another name, or use that view", name, holder.Name, holder.Id));
}
else try
{
    var view = View3D.CreateIsometric(doc, viewFamilyTypeId);
    if (view == null)
    {
        refused = true;
        refusedWhy.Add("no 3D view was made - Revit gave none back and no reason");
    }
    else
    {
        viewId = view.Id;

        if (!string.IsNullOrEmpty(name))
        {
            // THE VIEW IS FINE whatever happens here, and is reported as
            // created; only the name did not take. Almost always it is in use.
            var said = "";
            try
            {
                view.Name = name;
                named = view.Name == name;
                if (!named) said = "Revit took it and the view does not carry it when it is read back";
            }
            catch (Exception failure)
            {
                named = false;
                said = "Revit refused it: " + words(failure);
            }
            if (!named)
                refusedWhy.Add(string.Format("the 3D view was made and is called '{0}', not '{1}' - {2}",
                    view.Name, name, said));
        }
        // VERSION 4 (row 5b-2708): the new view by its name; `viewId` is an id alone.
        findings.Add(string.Format("3D view '{0}' made, id {1}, scale 1:{2}", view.Name, view.Id, view.Scale));
    }
}
catch (Exception failure)
{
    refused = true;
    refusedWhy.Add("no 3D view was made - Revit refused it: " + words(failure));
}

// VERSION 3: filled only when there is no view. A view whose name did not take was made.
var refusalReason = refused ? string.Join("; ", refusedWhy) : "";
