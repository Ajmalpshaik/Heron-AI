// NOT STANDALONE. Assumes `doc`, `filePath`, `viewNames`, `into` and
// `duplicateTypes` are in scope; leaves `copied`, `newViews`, `elementsCopied`, `notFound`, `clashed`,
// `refused`, `report` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) on `doc`, and opens none - on
// `doc` or on the file it reads.
//
// REVIT'S INSERT > INSERT FROM FILE, FOR A FILE THAT IS NOT OPEN. The .rvt
// named is opened DETACHED (its central, if it has one, is never touched),
// with its worksets open so that nothing drawn is left behind, as the wrong
// user allowed (the path is often somebody else's local). It is read and
// CLOSED WITHOUT SAVING in a finally - whatever happens in between. A file
// already open in this Revit is used as it is and left open.
//
// INSERT VIEWS FROM FILE. Each drafting view or legend named is copied with
// the document-to-document copy. The new view is then READ: when nothing is
// drawn in it, what is drawn in the source view is copied view to view into it.
// TRANSFER_VIEWS_BETWEEN_DOCUMENTS does the same with the same lines; it is not
// called (its source must be an open document found by title).
//
// VERSION 3 (2026-12-27, row 5b-2441) - ONE VIEW NAMED IS ONE VIEW HERE, WITH
// ITS CONTENTS ONCE. Version 2 handed over everything the source view owns, and
// that holds an element with no category that brings a second view: on Revit
// 2024 one drafting view came as two, and so did a legend, which has its
// contents with the first copy already. Each view stands in a SubTransaction of
// its own now; a second view, contents twice, or contents Revit refuses, take
// that view back and it is named - version 2 left it here empty.
//
// VERSION 4 (2026-12-28, row 5b-2532) - WHAT IS HIDDEN IN THE FILE'S VIEW IS
// COUNTED AND SAID: it does not come along, and version 3 kept quiet about it. A
// name the file has not got is answered with the names it has, and a reference
// section's mark is named by the view it points at.
//
// INSERT 2D ELEMENTS FROM FILE. With `into`, what is drawn in the ONE view named
// is copied view to view into that view here, at the same coordinates -
// Revit's own command places them at the cursor; MOVE_ELEMENTS moves them on.
//
// A TYPE NAME ALREADY HERE. Revit asks its "Duplicate Types" question
// (Dialog_Revit_PasteSimilarSymbolsPaste, seen on Revit 2020 - row 5b-2075),
// and a handler that answers it must be a class, which a fragment cannot
// declare. So the add-in supplies one - the ambient need `duplicateTypes`,
// D-228, the owner's answer on issue #910 - and it always keeps THIS
// project's types: nothing here is overwritten, only types it has not got
// come in. Its ToString says whether Revit asked and which types were kept,
// and the report says so. Each view is still copied on its own, a refusal
// names that view in Revit's words, and the rest go on.
//
// READ BACK. Each view here is counted again after the copy - what is drawn in
// it - and set beside what the file's view shows. A shortfall is named.

var copied = new List<string>();
var newViews = new List<ElementId>();
var elementsCopied = 0;
var notFound = new List<string>();
var clashed = new List<string>();
var refused = "";
var report = "";
var findings = new List<string>();

// An optional need left out arrives as the text "none" (row 5b-1432).
var target = (into ?? "").Trim();
if (string.Equals(target, "none", StringComparison.OrdinalIgnoreCase)) target = "";
var path = (filePath ?? "").Trim().Trim('"');
var wanted = new List<string>();
foreach (var part in (viewNames ?? "").Split(';'))
{
    var name = part.Trim();
    if (name.Length > 0 && !wanted.Contains(name)) wanted.Add(name);
}

if (doc.IsFamilyDocument)
    refused = "The document in front is a family. Views are inserted from a file into a project. NOTHING WAS COPIED.";
else if (path.Length == 0)
    refused = "No file was named. Name the .rvt to take the views from. NOTHING WAS COPIED.";
else if (!path.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase))
    refused = "\"" + path + "\" is not a Revit project file (.rvt). NOTHING WAS COPIED.";
else if (!System.IO.File.Exists(path))
    refused = "No file is at \"" + path + "\". NOTHING WAS COPIED.";
else if (wanted.Count == 0)
    refused = "No view was named. Name the drafting views or legends to insert, \";\" between them. NOTHING WAS COPIED.";
else if (target.Length > 0 && wanted.Count != 1)
    refused = "Insert 2D Elements takes the elements of ONE view - " + wanted.Count + " were named. NOTHING WAS COPIED.";

var fullPath = "";
if (refused.Length == 0)
{
    try { fullPath = System.IO.Path.GetFullPath(path); } catch (Exception) { fullPath = path; }
    var herePath = "";
    try { herePath = doc.PathName ?? ""; } catch (Exception) { herePath = ""; }
    // A cloud model's path is not a disk path, and GetFullPath may refuse it.
    try { if (herePath.Length > 0) herePath = System.IO.Path.GetFullPath(herePath); } catch (Exception) { }
    if (herePath.Length > 0 && string.Equals(herePath, fullPath, StringComparison.OrdinalIgnoreCase))
        refused = "\"" + path + "\" is the model in front. NOTHING WAS COPIED.";
}

// The target view here, for Insert 2D Elements.
View targetView = null;
if (refused.Length == 0 && target.Length > 0)
{
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
    {
        var view = element as View;
        if (view == null || view.IsTemplate) continue;
        var name = "";
        try { name = view.Name ?? ""; } catch (Exception) { name = ""; }
        if (string.Equals(name, target, StringComparison.Ordinal)) { targetView = view; break; }
    }
    if (targetView == null)
        refused = "No view in this model is named exactly \"" + target + "\" to insert the 2D elements into. NOTHING WAS COPIED.";
}

Document source = null;
var openedHere = false;
if (refused.Length == 0)
{
    foreach (Document open in doc.Application.Documents)
    {
        if (open == null || open.Equals(doc)) continue;
        var openPath = "";
        try { openPath = open.PathName ?? ""; } catch (Exception) { openPath = ""; }
        if (openPath.Length == 0) continue;
        var same = false;
        try { same = string.Equals(System.IO.Path.GetFullPath(openPath), fullPath, StringComparison.OrdinalIgnoreCase); }
        catch (Exception) { same = false; }
        if (same && !open.IsLinked) { source = open; break; }
    }
    if (source != null)
        findings.Add("\"" + source.Title + "\" is already open in this Revit - used as it is and left open.");
}

try
{
    if (refused.Length == 0 && source == null)
    {
        var openOptions = new OpenOptions();
        openOptions.DetachFromCentralOption = DetachFromCentralOption.DetachAndPreserveWorksets;
        openOptions.AllowOpeningLocalByWrongUser = true;
        openOptions.Audit = false;
        try
        {
            openOptions.SetOpenWorksetsConfiguration(new WorksetConfiguration(WorksetConfigurationOption.OpenAllWorksets));
        }
        catch (Exception) { }
        try
        {
            source = doc.Application.OpenDocumentFile(ModelPathUtils.ConvertUserVisiblePathToModelPath(path), openOptions);
            openedHere = source != null;
        }
        catch (Exception ex)
        {
            // Matched by type NAME, as COMPARE_MODELS does - the Revit
            // exceptions namespace is not in a fragment's scope.
            var kind = ex.GetType().Name;
            refused = "Revit would not open \"" + path + "\" - " + ex.Message
                + (kind == "CorruptModelException" ? " (Revit says corrupt for a file saved in a newer release, too)" : "")
                + ". NOTHING WAS COPIED.";
        }
        if (refused.Length == 0 && source == null)
            refused = "Revit opened nothing at \"" + path + "\". NOTHING WAS COPIED.";
        if (refused.Length == 0 && source.IsFamilyDocument)
            refused = "\"" + path + "\" is a family, not a project. NOTHING WAS COPIED.";
    }

    // ---- the views asked for, in the file ----
    var found = new List<View>();
    if (refused.Length == 0)
    {
        var byName = new Dictionary<string, View>(StringComparer.Ordinal);
        var otherKind = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var element in new FilteredElementCollector(source).OfClass(typeof(View)))
        {
            var view = element as View;
            if (view == null || view.IsTemplate) continue;
            var name = "";
            try { name = view.Name ?? ""; } catch (Exception) { continue; }
            if (view.ViewType == ViewType.DraftingView || view.ViewType == ViewType.Legend) byName[name] = view;
            else otherKind[name] = view.ViewType.ToString();
        }
        foreach (var name in wanted)
        {
            View view;
            string kind;
            if (byName.TryGetValue(name, out view)) found.Add(view);
            else if (otherKind.TryGetValue(name, out kind))
                notFound.Add(name + " (a " + kind + " view, not a drafting view or legend)");
            else notFound.Add(name + " (no view of that name in the file"
                + (name.Contains(",") ? "; between two names goes \";\", not a comma)" : ")"));
        }
        // VERSION 4: what the file does have, so the next try can name it.
        var has = byName.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
        var theyAre = has.Count == 0 ? "\"" + source.Title + "\" has no drafting view and no legend."
            : "The drafting views and legends of \"" + source.Title + "\" (" + has.Count + "): " +string.Join("; ", has.Take(10).ToArray())
                + (has.Count > 10 ? "; and " + (has.Count - 10) + " more" : "") + ".";
        if (found.Count == 0)
            refused = "None of the " + wanted.Count + " view(s) named is a drafting view or legend in \"" + source.Title + "\". "
                + "NOTHING WAS COPIED. " + theyAre;
        else if (notFound.Count > 0)
            findings.Add(theyAre);
    }

    var options = new CopyPasteOptions();
    options.SetDuplicateTypeNamesHandler(duplicateTypes);

    // ---- SAME IN BOTH CARDS (TRANSFER_VIEWS_BETWEEN_DOCUMENTS and INSERT_VIEWS_FROM_FILE): begin
    // Every view and reference plane here before anything is copied.
    var viewsHere = new HashSet<ElementId>();
    var planesHere = new HashSet<ElementId>();
    Func<List<View>> newViewsHere = () =>
        new FilteredElementCollector(doc).OfClass(typeof(View)).Where(e => !viewsHere.Contains(e.Id)).Cast<View>().ToList();
    Func<List<ElementId>> newPlanesHere = () =>
        new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Select(e => e.Id).Where(id => !planesHere.Contains(id)).ToList();
    Action settle = () =>
    {
        foreach (var one in newViewsHere()) viewsHere.Add(one.Id);
        foreach (var id in newPlanesHere()) planesHere.Add(id);
    };
    settle();

    // WHAT REVIT KEEPS FOR A VIEW ITSELF, never drawn by anybody. A mark that
    // points at another view is in the same category as a view's own viewer,
    // and copying it would bring that other view.
    var helperKinds = new HashSet<ElementId>();
    helperKinds.Add(new ElementId(BuiltInCategory.OST_Views));
    helperKinds.Add(new ElementId(BuiltInCategory.OST_Viewers));
    helperKinds.Add(new ElementId(BuiltInCategory.OST_Viewports));
    helperKinds.Add(new ElementId(BuiltInCategory.OST_IOSSketchGrid));

    // What is DRAWN in a view: owned by it, with a category, and neither a view
    // nor a helper of one. OWNED IS NOT ENOUGH: on Revit 2024 a view owns one
    // element with no category, and copying that one brings a second view.
    // Things drawn that may carry no category are taken by class. A reference
    // plane drawn there comes too, owned or not. The rest goes into `left`, by
    // category, so that nothing is dropped in silence.
    Func<Element, View, bool> isDrawn = (element, v) =>
    {
        ElementId owner = null;
        try { owner = element.OwnerViewId; } catch { }
        Category category = null;
        try { category = element.Category; } catch { }
        bool helper = element is View || element is Viewport ||
                      (category != null && helperKinds.Contains(category.Id));
        bool owned = owner != null && owner == v.Id;
        bool ownedByNone = owner == null || owner == ElementId.InvalidElementId;
        bool drawnClass = element is CurveElement || element is TextElement || element is Dimension ||
                          element is FilledRegion || element is Group || element is BaseArray ||
                          element is ImportInstance || element is FamilyInstance || element is ReferencePlane;
        return !helper && ((owned && (category != null || drawnClass)) ||
                           (ownedByNone && element is ReferencePlane));
    };
    Func<Document, View, IDictionary<string, int>, List<Element>> drawnIn = (d, v, left) =>
    {
        var found2D = new List<Element>();
        foreach (var element in new FilteredElementCollector(d, v.Id).WhereElementIsNotElementType())
        {
            if (element == null || element.Id == v.Id) continue;
            if (isDrawn(element, v)) { found2D.Add(element); continue; }

            Category category = null;
            try { category = element.Category; } catch { }
            string what = category != null ? category.Name : element.GetType().Name + " with no category";
            // A REFERENCE SECTION'S MARK has the category "Views", which says
            // nothing to a modeller: the view it points at does.
            if (element is View || (category != null && (category.Id == new ElementId(BuiltInCategory.OST_Viewers) ||
                                                         category.Id == new ElementId(BuiltInCategory.OST_Views))))
            {
                what = "section, callout or elevation mark of another view";
                try
                {
                    var pointsAt = d.GetElement(ReferenceableViewUtils.GetReferencedViewId(d, element.Id)) as View;
                    if (pointsAt != null) what = "section, callout or elevation mark that points at '" + pointsAt.Name + "'";
                }
                catch { }
            }
            int soFar;
            left.TryGetValue(what, out soFar);
            left[what] = soFar + 1;
        }
        return found2D;
    };

    // WHAT IS DRAWN IN A VIEW AND HIDDEN THERE - Hide in View, by element or by
    // category. A look into the view does not give it, so it is never copied
    // with the rest, and on Revit 2024 nothing said so. What a view
    // filter hides is not counted.
    Func<Document, View, int> hiddenIn = (d, v) =>
    {
        int number = 0;
        foreach (var element in new FilteredElementCollector(d).OwnedByView(v.Id).WhereElementIsNotElementType())
        {
            if (element == null || element.Id == v.Id || !isDrawn(element, v)) continue;
            bool hidden = false;
            try { hidden = element.IsHidden(v); } catch { }
            try { hidden = hidden || (element.Category != null && v.GetCategoryHidden(element.Category.Id)); } catch { }
            if (hidden) number++;
        }
        return number;
    };

    // By category, WITHOUT the reference planes: a view just copied does not
    // show the planes that came with it (Revit 2024), so those are counted as
    // new ones in the project instead, and like is compared with like.
    Func<List<Element>, Dictionary<string, int>> kindsOf = elements2D =>
    {
        var kinds = new Dictionary<string, int>();
        foreach (var element in elements2D)
        {
            if (element is ReferencePlane) continue;
            string what = element.Category != null ? element.Category.Name : element.GetType().Name;
            int soFar;
            kinds.TryGetValue(what, out soFar);
            kinds[what] = soFar + 1;
        }
        return kinds;
    };
    Func<IDictionary<string, int>, string> counted = kinds => kinds.Count == 0 ? "nothing"
        : string.Join(", ", kinds.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Value.ToString() + " x " + k.Key).ToArray());
    Func<IDictionary<string, int>, string, int> many = (kinds, what) => { int number; kinds.TryGetValue(what, out number); return number; };

    int drawnThere = 0;
    int drawnHere = 0;
    var leftOut = new Dictionary<string, int>();
    var alongside = new List<string>();
    int hiddenLeft = 0;

    // WHAT IS DRAWN IN `there`, INTO `here`. Returns null when it is all right,
    // or why the copy has to be taken back - the caller's SubTransaction does
    // that. A new view is READ first: on Revit 2024 a legend arrives with its
    // contents and a drafting view arrives empty, so the contents are handed
    // over only when nothing is there, and never by the kind of view. What
    // Regenerate throws goes past the caller: a model Revit could not rebuild is
    // not read or changed again.
    Func<View, View, bool, string> bringDrawn = (there, here, isNew) =>
    {
        string nothingLeft = isNew ? ", so no empty view was left: " : ", so nothing was copied: ";
        drawnThere = 0;
        drawnHere = 0;
        alongside.Clear();
        hiddenLeft = 0;

        var leftOfThis = new Dictionary<string, int>();
        List<Element> contents;
        Dictionary<string, int> kindsThere;
        try
        {
            contents = drawnIn(source, there, leftOfThis);
            kindsThere = kindsOf(contents);
        }
        catch (Exception ex) { return "its contents could not be read" + nothingLeft + ex.Message; }
        int planesThere = contents.Count(e => e is ReferencePlane);
        drawnThere = contents.Count;

        doc.Regenerate();
        Dictionary<string, int> kindsHere;
        try { kindsHere = kindsOf(drawnIn(doc, here, new Dictionary<string, int>())); }
        catch (Exception ex) { return "what is drawn in the view here could not be read" + nothingLeft + ex.Message; }
        var already = isNew ? new Dictionary<string, int>() : kindsHere;
        int planesNew = newPlanesHere().Count;

        bool handedOver = contents.Count > 0 && (!isNew || (kindsHere.Count == 0 && planesNew == 0));
        if (handedOver)
        {
            try
            {
                ElementTransformUtils.CopyElements(
                    there, contents.Select(e => e.Id).ToList(), here, Transform.Identity, options);
            }
            catch (Exception ex) { return "its contents were refused" + nothingLeft + ex.Message; }
            doc.Regenerate();
            try { kindsHere = kindsOf(drawnIn(doc, here, new Dictionary<string, int>())); }
            catch (Exception ex) { return "what is drawn in the view here could not be read" + nothingLeft + ex.Message; }
            planesNew = newPlanesHere().Count;
        }

        // ONE VIEW ASKED FOR IS ONE VIEW HERE. A view template that came along
        // with its view is no second copy, and is named.
        var second = new List<string>();
        foreach (var extra in newViewsHere())
        {
            if (extra.Id == here.Id) continue;
            if (extra.IsTemplate) alongside.Add("'" + extra.Name + "' (a view template)");
            else second.Add("'" + extra.Name + "'");
        }
        if (second.Count > 0)
            return "taken back, nothing of it is left: the copy brought " + second.Count + " more view(s), " +
                   string.Join(", ", second.ToArray()) + ", with " +
                   (handedOver ? counted(kindsThere) : "the view alone");

        // ONCE, AND WHOLE. More than the source is the contents twice, one lying
        // on the other, which no picture shows. Part of it with the view is not
        // filled up by guessing at the rest.
        var gained = kindsHere.Keys.Where(k => many(kindsHere, k) > many(already, k))
                              .ToDictionary(k => k, k => many(kindsHere, k) - many(already, k));
        drawnHere = gained.Values.Sum() + planesNew;
        bool more = gained.Any(k => k.Value > many(kindsThere, k.Key)) || (handedOver && planesNew > planesThere);
        bool fewer = kindsThere.Any(k => k.Value > many(gained, k.Key));
        if (more || (fewer && !handedOver))
            return "taken back, nothing of it is left: " + drawnHere + " drawn element(s) came for the " + drawnThere +
                   " in '" + source.Title + "' - came " + counted(gained) + " and " + planesNew + " reference plane(s), there " +
                   counted(kindsThere) + " and " + planesThere + " reference plane(s)";

        foreach (var pair in leftOfThis) leftOut[pair.Key] = many(leftOut, pair.Key) + pair.Value;
        // A legend can bring what is hidden in it, so what came is taken off.
        hiddenLeft = hiddenIn(source, there);
        if (hiddenLeft > 0 && isNew) hiddenLeft = Math.Max(0, hiddenLeft - hiddenIn(doc, here));
        return null;
    };
    Func<string> leftBehind = () =>
        "Not copied, because Revit keeps them for the view itself or they point at another view: " + counted(leftOut) + ".";
    Func<string, string> hiddenBehind = name =>
        hiddenLeft + " element(s) hidden in '" + name + "' in '" + source.Title + "' were NOT copied (Hide in View). To bring " +
        "them, unhide them there and copy the view again.";
    // ---- SAME IN BOTH CARDS: end

    if (refused.Length == 0 && targetView != null)
    {
        // ---- Insert 2D Elements from File ----
        var view = found[0];
        if (drawnIn(source, view, new Dictionary<string, int>()).Count == 0)
        {
            var hiddenThere = hiddenIn(source, view);
            refused = "\"" + view.Name + "\" in \"" + source.Title + "\" has nothing drawn in it"
                + (hiddenThere > 0 ? " that shows - " + hiddenThere + " element(s) are hidden there (Hide in View)" : "")
                + ". NOTHING WAS COPIED.";
        }
        else
        {
            var moving = new SubTransaction(doc);
            moving.Start();
            string wrong;
            try { wrong = bringDrawn(view, targetView, false); }
            catch { try { moving.RollBack(); } catch { } throw; }
            if (wrong != null)
            {
                moving.RollBack();
                clashed.Add(view.Name + " into " + targetView.Name + " - " + wrong);
            }
            else
            {
                moving.Commit();
                elementsCopied += drawnHere;
                if (hiddenLeft > 0) findings.Add(hiddenBehind(view.Name));
                copied.Add(targetView.Name + " (" + drawnHere + " of " + drawnThere + " element(s) from \"" + view.Name + "\")");
                if (drawnHere < drawnThere)
                    findings.Add("\"" + targetView.Name + "\" gained " + drawnHere + " element(s) for the " + drawnThere
                        + " \"" + view.Name + "\" holds - look before keeping.");
            }
        }
    }
    else if (refused.Length == 0)
    {
        // ---- Insert Views from File: the view, then what is drawn in it ----
        // A name is unique in its own type, so a legend and a drafting view of
        // one name do not meet.
        var namesHere = new HashSet<string>(StringComparer.Ordinal);
        foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
        {
            var present = element as View;
            try { if (present != null && !present.IsTemplate) namesHere.Add(present.ViewType + "/" + present.Name); } catch { }
        }
        // REVIT OPENS A DRAFTING VIEW IT COPIED, once the change is kept (seen
        // on Revit 2024), so the view in front cannot be read here.
        foreach (var view in found)
        {
            var name = view.Name;
            View landed = null;
            var moving = new SubTransaction(doc);
            moving.Start();
            try
            {
                var arrived = ElementTransformUtils.CopyElements(source, new List<ElementId> { view.Id }, doc,
                    Transform.Identity, options);
                foreach (var id in arrived)
                {
                    // The view, not a template that came with it.
                    var one = doc.GetElement(id) as View;
                    if (one != null && !one.IsTemplate && one.ViewType == view.ViewType) { landed = one; break; }
                }
            }
            catch (Exception ex)
            {
                moving.RollBack();
                clashed.Add(name + " - Revit refused the view: " + ex.Message);
                continue;
            }
            if (landed == null)
            {
                moving.RollBack();
                clashed.Add(name + " - Revit's copy came back without the view, so it was taken back");
                continue;
            }

            string wrong;
            try { wrong = bringDrawn(view, landed, true); }
            catch { try { moving.RollBack(); } catch { } throw; }
            if (wrong != null)
            {
                moving.RollBack();
                clashed.Add(name + " - " + wrong);
                continue;
            }

            var nameHere = landed.Name;
            moving.Commit();
            settle();
            newViews.Add(landed.Id);
            elementsCopied += drawnHere;
            if (hiddenLeft > 0) findings.Add(hiddenBehind(name));
            copied.Add(nameHere + " (" + drawnHere + " of " + drawnThere + " element(s))");
            if (nameHere != name)
                findings.Add("'" + name + "' is called '" + nameHere + "' here"
                    + (namesHere.Contains(view.ViewType + "/" + name)
                        ? ": a view of that name was here already, so this is one more copy."
                        : ": Revit gave it that name."));
            namesHere.Add(view.ViewType + "/" + nameHere);
            if (alongside.Count > 0)
                findings.Add("With '" + nameHere + "' came " + string.Join(", ", alongside.ToArray()) + ".");
            if (drawnHere < drawnThere)
                findings.Add("\"" + nameHere + "\" holds " + drawnHere + " element(s) for the " + drawnThere
                    + " the file's view holds - look before keeping.");
        }
    }
    // Said when there is something in it a modeller can name (row 5b-2532).
    if (leftOut.Keys.Any(what => !what.EndsWith(" with no category", StringComparison.Ordinal))) findings.Add(leftBehind());
}
finally
{
    if (openedHere && source != null)
    {
        try { source.Close(false); }
        catch (Exception ex) { findings.Add("Revit would not close \"" + path + "\" - " + ex.Message + ". Close it without saving."); }
    }
}

if (refused.Length == 0 && copied.Count == 0)
    refused = "No view named could be copied - each is in clashed with the reason. NOTHING WAS COPIED.";

report = refused.Length > 0 ? refused
    : (targetView != null
        ? "Inserted " + elementsCopied + " 2D element(s) from \"" + wanted[0] + "\" into \"" + targetView.Name + "\""
        : "Inserted " + newViews.Count + " view(s) with " + elementsCopied + " element(s)")
      + " from \"" + System.IO.Path.GetFileName(path) + "\""
      + (notFound.Count > 0 ? "; " + notFound.Count + " name(s) not found" : "")
      + (clashed.Count > 0 ? "; " + clashed.Count + " not copied, each named with the reason" : "")
      + (openedHere ? "; the file was closed without saving" : "") + ".";
var typesAnswer = duplicateTypes == null ? "not asked" : duplicateTypes.ToString();
if (typesAnswer != "not asked")
{
    var kept = "Revit's Duplicate Types question was answered for you: this project's types were kept ("
        + typesAnswer + "), so nothing here was overwritten.";
    report += " " + kept;
    findings.Add(kept);
}
foreach (var name in notFound) findings.Add("Not found: " + name + ".");
foreach (var reason in clashed) findings.Add(reason);
if (refused.Length > 0) findings.Add(refused);