// NOT STANDALONE. Assumes `doc` and `namePrefix` are in scope, and leaves
// `created`, `alreadyExisted`, `notMade`, `notIsolated` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// USER WORKSETS ONLY.
//
// Revit keeps worksets of its own for views, families and project standards.
// A view for each of those buries the four that matter under thirty that do
// not, and nobody asking this question means them.
//
// A NAME CLASH THROWS, SO THE NAMES ARE COLLECTED FIRST.
//
// Re-running this after one workset is added must not fail on the nineteen
// views that already exist. They are named as already there, which is also
// the honest answer to "did it do anything".
//
// NOT WORKSHARED IS NOT THE SAME AS NOTHING FOUND.
//
// Both produce no views. One is a file that cannot have user worksets at all
// and one is a job where nobody has made any - and the fix is different.
//
// A VIEW REVIT WILL NOT NAME IS TAKEN OUT AGAIN, AND SAID ONCE, AS NOT MADE.
//
// The view is made first and named second, so a name Revit refuses - a prefix
// with a character Revit does not allow in a view name, or a name the
// collector did not see - left a view under Revit's default name. Until
// version 2 it stayed in the model and its workset was listed both as already
// there and as made (row 5b-2187). It is deleted in this same change now, and
// the workset goes to `notMade` with Revit's reason - never to
// `alreadyExisted`, which is for a view that really was there before.

var created = new Dictionary<string, ElementId>();
var alreadyExisted = new List<string>();
var notMade = new List<string>();
var notIsolated = new List<string>();
string refused = "";

if (!doc.IsWorkshared)
{
    refused = "This model is not workshared, so it has no user worksets at all - which is not the " +
              "same as having none made yet.";
}
else
{
    ViewFamilyType threeDType = null;
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)))
    {
        var candidate = element as ViewFamilyType;
        if (candidate != null && candidate.ViewFamily == ViewFamily.ThreeDimensional)
        {
            threeDType = candidate;
            break;
        }
    }

    if (threeDType == null)
        refused = "This project has no 3D view family type, so no 3D view can be created in it.";
    else
    {
        var worksets = new FilteredWorksetCollector(doc)
            .OfKind(WorksetKind.UserWorkset)
            .ToWorksets()
            .ToList();

        if (worksets.Count == 0)
            refused = "This model is workshared and has no user worksets yet.";

        // Every existing view name, so a clash is skipped rather than thrown.
        var takenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
        {
            var view = element as View;
            if (view == null) continue;
            try { if (!string.IsNullOrEmpty(view.Name)) takenNames.Add(view.Name); } catch { }
        }

        foreach (var workset in worksets)
        {
            string name = (namePrefix ?? "") + workset.Name;

            if (takenNames.Contains(name)) { alreadyExisted.Add(name); continue; }

            View3D view = null;
            try { view = View3D.CreateIsometric(doc, threeDType.Id); }
            catch (Exception failure)
            {
                notMade.Add(workset.Name + ": Revit would not make the 3D view - " + failure.Message);
                continue;
            }
            if (view == null)
            {
                notMade.Add(workset.Name + ": Revit would not make the 3D view.");
                continue;
            }

            var notSet = new List<string>();
            string visibilityRefusal = "";
            string nameRefusal = null;
            try { view.Name = name; }
            catch (Exception failure) { nameRefusal = failure.Message; }

            if (nameRefusal != null)
            {
                // The new view is this change's own, so taking it out again
                // removes nothing the modeller had.
                string defaultName = "";
                try { defaultName = view.Name; } catch (Exception) { }
                try
                {
                    doc.Delete(view.Id);
                    notMade.Add(workset.Name + ": no view made - Revit would not name a view \"" + name
                              + "\" (" + nameRefusal + "). Use a prefix Revit accepts in a view name and "
                              + "run it again.");
                }
                catch (Exception deleteFailure)
                {
                    notMade.Add(workset.Name + ": Revit would not name a view \"" + name + "\" ("
                              + nameRefusal + "), and the view could not be taken out again ("
                              + deleteFailure.Message + "). It is still in the model as \"" + defaultName
                              + "\", showing every workset - Undo takes it back.");
                }
                continue;
            }

            foreach (var other in worksets)
            {
                // READ BACK, and a workset Revit would not turn on or off is SAID
                // (version 3): the view would show more than its own workset, or
                // not even that, and still look like the one asked for.
                var wanted = other.Id == workset.Id ? WorksetVisibility.Visible : WorksetVisibility.Hidden;
                bool isSet = false;
                try
                {
                    view.SetWorksetVisibility(other.Id, wanted);
                    isSet = view.GetWorksetVisibility(other.Id) == wanted;
                }
                catch (Exception failure) { visibilityRefusal = " Revit said: " + failure.Message; }
                if (!isSet) notSet.Add("\"" + other.Name + "\"");
            }
            if (notSet.Count > 0)
                notIsolated.Add(name + ": made, but it does NOT show only its own workset - "
                              + notSet.Count + " workset(s) could not be set: "
                              + string.Join(", ", notSet.ToArray()) + "." + visibilityRefusal);

            created[workset.Name] = view.Id;
            takenNames.Add(name);
        }
    }
}
