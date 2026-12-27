// NOT STANDALONE. Assumes `doc`, `app`, `sourceDocumentTitle`, `viewKind` and
// `nameContains` are in scope, and leaves `copied`, `clashed`, `weakened`,
// `findings` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// THE COPY TAKES THE SHELL, NOT THE CONTENTS.
//
// A drafting view or a legend arrives with the right name, the right type and
// nothing drawn in it. Its contents are a SECOND copy - the elements that view
// owns, into the new view. Miss that and the transfer reports success and
// delivers blank views, which is discovered on a sheet.
//
// Schedules and view templates are definitions rather than drawn content, so
// one copy is the whole job for them.
//
// A DUPLICATE TYPE NAME CANNOT BE HANDLED FROM HERE.
//
// Revit resolves a clash through a handler that has to be a CLASS, and a
// fragment is compiled inside a single method - a class cannot be declared in
// one. So no handler is set: each view is copied on its own, a clash names
// that view, and the rest go through. A project with many clashes wants
// Revit's own Transfer Project Standards. This is a job the fragment shape
// structurally cannot finish, and saying so beats a workaround that half
// works.
//
// VERSION 2 (2026-12-21) - THE SOURCE IS NEVER A LINK, AND NEVER A GUESS. Same
// code as TRANSFER_OBJECT_STYLES_BETWEEN_DOCUMENTS version 2 (row 5b-1342).
// Version 1 took the LAST open project whose title contained the text, without
// a word when several did, and a loaded link was taken like any open project.

// VERSION 3 (2026-12-26, row 5b-2341, issue #2121) - NO EMPTY VIEW IS LEFT
// BEHIND. A legend or drafting view whose contents Revit refused stayed here as
// a shell with the right name and nothing drawn in it, and one whose contents
// could not be READ was counted as copied. Each view is copied in a
// SubTransaction of its own now; without its contents it is taken back, and
// `clashed` says which of the two happened, in Revit's words.
//
// VERSION 4 (2026-12-27) - ONE VIEW ASKED FOR IS ONE VIEW HERE. Looking into a
// view gives back more than what is drawn in it: Revit's own helpers of the
// view come too - its viewport, its work plane grid, elements with no category.
// Version 3 handed all of them to the second copy, and a helper brings its
// VIEW with it: seen on Revit 2024, one drafting view with two lines arrived as
// two, the first empty and the lines in the second. Now only what is DRAWN in
// the view goes into the second copy, what was left out is named, and the views
// here are counted before and after - a second view takes the copy back. The
// name each view has HERE is read back, and so is how much is drawn in it.

var copied = new List<string>();
var clashed = new List<string>();
var weakened = new List<string>();
var findings = new List<string>();
string refused = "";

string wantedTitle = (sourceDocumentTitle ?? "").Trim();
string kind = (viewKind ?? "").Trim().ToLowerInvariant();
string filter = (nameContains ?? "").Trim();

Document source = null;
var openTitles = new List<string>();
var exact = new List<Document>();
var partial = new List<Document>();
Func<string, string> bare = text =>
{
    var t = (text ?? "").Trim();
    return t.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase) ? t.Substring(0, t.Length - 4) : t;
};
foreach (Document candidate in app.Documents)
{
    if (candidate == null || candidate.IsFamilyDocument) continue;
    // A LINKED model is in app.Documents too, under its own title, and is
    // never a source here.
    bool linked = false;
    try { linked = candidate.IsLinked; } catch { }
    if (linked) continue;
    string title = "";
    try { title = candidate.Title ?? ""; } catch { }
    openTitles.Add(title);
    if (candidate.Equals(doc)) continue;
    if (wantedTitle.Length == 0) continue;
    if (bare(title).Equals(bare(wantedTitle), StringComparison.OrdinalIgnoreCase))
        exact.Add(candidate);
    else if (title.IndexOf(wantedTitle, StringComparison.OrdinalIgnoreCase) >= 0)
        partial.Add(candidate);
}
if (exact.Count == 1) source = exact[0];
else if (exact.Count == 0 && partial.Count == 1) source = partial[0];

if (kind != "schedules" && kind != "legends" && kind != "drafting" && kind != "templates")
{
    refused = "'" + viewKind + "' is not a kind of view this copies, and nothing was copied. Give one of: " +
              "schedules, legends, drafting, templates.";
}
else if (source == null && exact.Count + partial.Count > 1)
{
    var named = new List<string>();
    foreach (var d in exact) { try { named.Add(d.Title); } catch { } }
    foreach (var d in partial) { try { named.Add(d.Title); } catch { } }
    refused = "'" + sourceDocumentTitle + "' matches " + named.Count + " open projects - " +
              string.Join(", ", named.ToArray()) + " - and nothing was copied. Give the source's " +
              "whole title.";
}
else if (source == null)
{
    refused = "No open project matching '" + sourceDocumentTitle + "'. Both projects have to be open " +
              "in the same Revit - open now: " + string.Join(", ", openTitles.ToArray()) + ".";
}
else
{
    bool drawnKind = kind == "legends" || kind == "drafting";

    Func<View, bool> ofKind = candidate =>
    {
        if (kind == "templates") return candidate.IsTemplate;
        if (candidate.IsTemplate) return false;
        if (kind == "legends") return candidate.ViewType == ViewType.Legend;
        if (kind == "drafting") return candidate.ViewType == ViewType.DraftingView;
        var schedule = candidate as ViewSchedule;
        // The two kinds Revit maintains itself are not project content.
        return schedule != null &&
               !schedule.IsTitleblockRevisionSchedule &&
               !schedule.IsInternalKeynoteSchedule;
    };

    var wanted = new List<View>();

    foreach (var element in new FilteredElementCollector(source).OfClass(typeof(View)))
    {
        var candidate = element as View;
        if (candidate == null) continue;

        string name = "";
        try { name = candidate.Name ?? ""; } catch { }
        if (filter.Length > 0 && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;

        if (ofKind(candidate)) wanted.Add(candidate);
    }

    if (wanted.Count == 0)
        refused = "Nothing of kind '" + viewKind + "' matched in '" + source.Title + "'.";

    // Every view here before anything is copied, and the names of this kind.
    var viewsHere = new HashSet<ElementId>();
    var namesHere = new HashSet<string>(StringComparer.Ordinal);
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
    {
        viewsHere.Add(element.Id);
        var present = element as View;
        try { if (present != null && ofKind(present)) namesHere.Add(present.Name ?? ""); } catch { }
    }

    // WHAT REVIT KEEPS FOR A VIEW ITSELF, never drawn by anybody. A mark that
    // points at another view is in the same category as a view's own viewer,
    // and copying it would bring that other view.
    var helperKinds = new HashSet<ElementId>();
    helperKinds.Add(new ElementId(BuiltInCategory.OST_Views));
    helperKinds.Add(new ElementId(BuiltInCategory.OST_Viewers));
    helperKinds.Add(new ElementId(BuiltInCategory.OST_Viewports));
    helperKinds.Add(new ElementId(BuiltInCategory.OST_IOSSketchGrid));

    // What is DRAWN in a view: owned by it, with a category, and neither a view
    // nor a helper of one. Things drawn that may carry no category are taken by
    // class. A reference plane drawn there comes too, owned or not. The rest
    // goes into `left`, by category, so that nothing is dropped in silence.
    Func<Document, View, IDictionary<string, int>, List<Element>> drawnIn = (d, v, left) =>
    {
        var found = new List<Element>();
        foreach (var element in new FilteredElementCollector(d, v.Id).WhereElementIsNotElementType())
        {
            if (element == null || element.Id == v.Id) continue;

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

            if (!helper && ((owned && (category != null || drawnClass)) ||
                            (ownedByNone && element is ReferencePlane)))
            {
                found.Add(element);
                continue;
            }

            string what = category != null ? category.Name : element.GetType().Name + " with no category";
            int before;
            left.TryGetValue(what, out before);
            left[what] = before + 1;
        }
        return found;
    };
    Func<IDictionary<string, int>, string> counted = kinds =>
        string.Join(", ", kinds.Select(k => k.Value.ToString() + " x " + k.Key).ToArray());

    var options = new CopyPasteOptions();
    var leftOut = new Dictionary<string, int>();

    foreach (var view in wanted)
    {
        string name = "";
        try { name = view.Name ?? ""; } catch { }

        ICollection<ElementId> arrived = null;
        var moving = new SubTransaction(doc);
        moving.Start();
        try
        {
            var one = new List<ElementId>();
            one.Add(view.Id);
            arrived = ElementTransformUtils.CopyElements(source, one, doc, Transform.Identity, options);
        }
        catch (Exception ex)
        {
            // Nearly always a duplicate type name, which cannot be resolved
            // from inside a fragment.
            moving.RollBack();
            clashed.Add(name + " (Revit refused the view: " + ex.Message + ")");
            continue;
        }

        // THE VIEW AMONG WHAT ARRIVED, not the first id: a view can bring its
        // template, and its types, along.
        View landed = null;
        if (arrived != null)
            foreach (var id in arrived)
            {
                var candidate = doc.GetElement(id) as View;
                if (candidate != null && ofKind(candidate)) { landed = candidate; break; }
            }
        if (landed == null)
        {
            moving.RollBack();
            clashed.Add(name + " (Revit's copy came back without the view, so it was taken back)");
            continue;
        }

        // The contents, for the kinds that HAVE drawn content. Without this
        // second copy the view arrives empty and the transfer looks done.
        int drawnThere = 0;
        int drawnHere = 0;
        bool countedHere = false;
        string handedOver = "nothing drawn in it";
        var leftOfThis = new Dictionary<string, int>();
        if (drawnKind)
        {
            var contents = new List<ElementId>();
            try
            {
                var kindsThere = new Dictionary<string, int>();
                foreach (var element in drawnIn(source, view, leftOfThis))
                {
                    contents.Add(element.Id);
                    string what = element.Category != null ? element.Category.Name : element.GetType().Name;
                    int before;
                    kindsThere.TryGetValue(what, out before);
                    kindsThere[what] = before + 1;
                }
                if (contents.Count > 0) handedOver = counted(kindsThere);
            }
            catch (Exception ex)
            {
                moving.RollBack();
                clashed.Add(name + " (its contents could not be read, so no empty view was left: " + ex.Message + ")");
                continue;
            }
            drawnThere = contents.Count;

            if (contents.Count > 0)
            {
                try
                {
                    ElementTransformUtils.CopyElements(
                        view, contents, landed, Transform.Identity, options);
                }
                catch (Exception ex)
                {
                    moving.RollBack();
                    clashed.Add(name + " (its contents were refused, so no empty view was left: " + ex.Message + ")");
                    continue;
                }
            }

            // A model Revit could not rebuild is not read or changed after it:
            // this ends the whole call, which is then rolled back.
            try { doc.Regenerate(); }
            catch { try { moving.RollBack(); } catch { } throw; }
        }

        // ONE VIEW ASKED FOR IS ONE VIEW HERE. A view template that came along
        // with its view, or a schedule another one needs, is no second copy and
        // is named; a second DRAWN view is a copy nobody asked for.
        var newHere = new List<ElementId>();
        var second = new List<string>();
        var alongside = new List<string>();
        foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
        {
            if (viewsHere.Contains(element.Id)) continue;
            newHere.Add(element.Id);
            var extra = element as View;
            if (extra == null || extra.Id == landed.Id) continue;
            if (drawnKind && !extra.IsTemplate) second.Add("'" + extra.Name + "'");
            else alongside.Add("'" + extra.Name + "'" + (extra.IsTemplate ? " (a view template)" : ""));
        }
        if (second.Count > 0)
        {
            moving.RollBack();
            clashed.Add(name + " (taken back, nothing of it is left: the copy brought " + second.Count +
                        " more view(s), " + string.Join(", ", second.ToArray()) + ", with " + handedOver + ")");
            continue;
        }

        string nameHere = name;
        try { nameHere = landed.Name ?? name; } catch { }

        if (drawnKind)
        {
            try
            {
                drawnHere = drawnIn(doc, landed, new Dictionary<string, int>()).Count;
                countedHere = true;
            }
            catch { countedHere = false; }
        }

        moving.Commit();
        foreach (var id in newHere) viewsHere.Add(id);
        foreach (var pair in leftOfThis)
        {
            int before;
            leftOut.TryGetValue(pair.Key, out before);
            leftOut[pair.Key] = before + pair.Value;
        }

        // THE NAME IT HAS HERE. Revit never overwrites a view: a name already
        // used gets a number, and the copy is a second one.
        if (!string.Equals(nameHere, name, StringComparison.Ordinal))
            findings.Add("'" + name + "' is called '" + nameHere + "' here" +
                         (namesHere.Contains(name)
                             ? ": a view of that name was here already, so this is one more copy."
                             : ": Revit gave it that name."));
        namesHere.Add(nameHere);
        if (alongside.Count > 0)
            findings.Add("With '" + nameHere + "' came " + string.Join(", ", alongside.ToArray()) + ".");

        if (drawnKind)
        {
            if (!countedHere)
                findings.Add("'" + nameHere + "': what is drawn in it could not be read back. '" + source.Title +
                             "' shows " + drawnThere + " element(s) in it - open both and look.");
            else if (drawnHere < drawnThere)
            {
                weakened.Add(nameHere + " (" + drawnHere + " of " + drawnThere +
                             " drawn elements - open both and look)");
                continue;
            }
            else
                findings.Add("'" + nameHere + "': " + drawnHere + " of " + drawnThere + " drawn element(s) read back" +
                             (drawnHere > drawnThere ? " - more than the source shows, so look before keeping." :
                              drawnThere == 0 ? " - it is empty in '" + source.Title + "' too." : "."));
        }

        // A VIEW TEMPLATE'S VALUE IS THE FILTERS IT CARRIES, and they are
        // separate elements. A template copied into a project that does not
        // have them arrives PRESENT, CORRECTLY NAMED, and controlling less
        // than it did - which looks identical in the template list and shows
        // up as the wrong things being visible on somebody's sheet.
        //
        // GetFilters() and NOT GetOrderedFilters(): the ordered one is absent
        // from Revit 2020 and present by 2024. Read off both assemblies rather
        // than assumed, because the ordered spelling is the obvious one to
        // reach for and it compiles on exactly one end.
        if (kind == "templates")
        {
            int wantedFilters = 0;
            int gotFilters = 0;
            bool filtersRead = false;
            try
            {
                wantedFilters = view.GetFilters().Count;
                gotFilters = landed.GetFilters().Count;
                filtersRead = true;
            }
            catch { filtersRead = false; }

            if (filtersRead && gotFilters < wantedFilters)
            {
                weakened.Add(nameHere + " (" + gotFilters.ToString() + " of " +
                             wantedFilters.ToString() + " filters - run " +
                             "TRANSFER_VIEW_FILTERS_BETWEEN_DOCUMENTS first)");
                continue;
            }
        }

        copied.Add(nameHere);
    }

    if (leftOut.Count > 0)
        findings.Add("Not copied, because Revit keeps them for the view itself or they point at another view: " +
                     counted(leftOut) + ".");
}
