// NOT STANDALONE. Assumes `doc`, `elements`, `withPartList` and
// `withMaterialTakeoff` are in scope, and leaves `created`,
// `alreadyHadViews`, `notAnAssembly`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// THESE VIEWS BELONG TO THE ASSEMBLY, WHICH IS THE WHOLE POINT.
//
// They show only its members, orient to its own origin rather than to project
// north, and follow it if it moves. A section drawn across an assembly by hand
// is just a section: it shows whatever else is in the way and stays put when
// the assembly is relocated.
//
// AN INCOMPLETE ASSEMBLY REFUSES, AND IT REFUSES ALONE.
//
// An assembly whose type is not settled will not make views. In a set of
// twenty there is usually one left half made, so that is a per-assembly
// refusal rather than the end of the run.
//
// AND IT MUST NOT RUN TWICE.
//
// Making the views again leaves two of everything - on a prefabrication job,
// two drawings claiming to be the same part. An assembly that already owns
// views is named and left alone.

// VERSION 2 (2026-12-26, row 5b-2341, issue #2121) - EVERY REFUSAL HAS ITS
// REASON. `refused` holds ids and nothing else, and a view, part list or
// takeoff Revit would not make was dropped without a word - three views where
// four were asked read as a finished set. `findings` names each one, in Revit's
// own words. What is made did not move.
//
// VERSION 3 (2026-12-28, row 5b-3156) - WHAT WAS MADE IS NAMED. "created 1699401: 6"
// was the whole answer, and six views are then looked for by hand among them all.
// `findings` names each one with its id, and the assembly it is of.

var findings = new List<string>();
var created = new Dictionary<ElementId, int>();
var alreadyHadViews = new List<ElementId>();
var notAnAssembly = new List<ElementId>();
var refused = new List<ElementId>();

// Which assemblies already own views. Asked once, over the whole document,
// rather than per assembly.
var alreadyOwning = new HashSet<ElementId>();
foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
{
    var view = element as View;
    if (view == null) continue;
    try
    {
        if (view.AssociatedAssemblyInstanceId != ElementId.InvalidElementId)
            alreadyOwning.Add(view.AssociatedAssemblyInstanceId);
    }
    catch { }
}

foreach (var element in elements)
{
    var assembly = element as AssemblyInstance;
    if (assembly == null)
    {
        if (element != null) notAnAssembly.Add(element.Id);
        continue;
    }

    if (alreadyOwning.Contains(assembly.Id)) { alreadyHadViews.Add(assembly.Id); continue; }

    // An assembly whose type is not settled will not make views at all.
    bool complete = false;
    try { complete = assembly.AssemblyTypeName != null && assembly.AssemblyTypeName.Length > 0; }
    catch { }
    if (!complete)
    {
        refused.Add(assembly.Id);
        findings.Add("assembly " + assembly.Id + ": its type has no name yet, so Revit makes no views of it - finish "
            + "the assembly first");
        continue;
    }

    int madeHere = 0;
    var names = new List<string>();
    Action<string, View> named = (what, view) =>
    {
        madeHere++;
        string called = "";
        try { called = view.Name ?? ""; } catch { }
        names.Add(what + (called.Length == 0 ? "" : " \"" + called + "\"") + " (id " + view.Id + ")");
    };
    Action<string, string> notMade = (what, why) => findings.Add("assembly " + assembly.Id + ": " + what
        + " was not made - " + (string.IsNullOrEmpty(why) ? "Revit gave nothing back" : why));

    try
    {
        var orthographic = AssemblyViewUtils.Create3DOrthographic(doc, assembly.Id);
        if (orthographic != null) named("3D view", orthographic);
        else notMade("the 3D view", "");
    }
    catch (Exception ex) { notMade("the 3D view", ex.Message); }

    foreach (var orientation in new AssemblyDetailViewOrientation[]
             {
                 AssemblyDetailViewOrientation.ElevationFront,
                 AssemblyDetailViewOrientation.ElevationLeft,
                 AssemblyDetailViewOrientation.ElevationTop
             })
    {
        try
        {
            var section = AssemblyViewUtils.CreateDetailSection(doc, assembly.Id, orientation);
            if (section != null) named(orientation.ToString().Replace("Elevation", "").ToLowerInvariant() + " view", section);
            else notMade("the " + orientation + " view", "");
        }
        catch (Exception ex) { notMade("the " + orientation + " view", ex.Message); }
    }

    if (withPartList)
    {
        try
        {
            var partList = AssemblyViewUtils.CreatePartList(doc, assembly.Id);
            if (partList != null) named("part list", partList);
            else notMade("the part list", "");
        }
        catch (Exception ex) { notMade("the part list", ex.Message); }
    }

    if (withMaterialTakeoff)
    {
        try
        {
            var takeoff = AssemblyViewUtils.CreateMaterialTakeoff(doc, assembly.Id);
            if (takeoff != null) named("material takeoff", takeoff);
            else notMade("the material takeoff", "");
        }
        catch (Exception ex) { notMade("the material takeoff", ex.Message); }
    }

    if (madeHere > 0)
    {
        created[assembly.Id] = madeHere;
        findings.Add("assembly \"" + assembly.AssemblyTypeName + "\" (id " + assembly.Id + "): made " + madeHere + " - "
            + string.Join(", ", names) + ". No sheet was made: CREATE_SHEETS and PLACE_VIEW_ON_SHEET put them on one.");
    }
    else refused.Add(assembly.Id);
}
