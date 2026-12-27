// NOT STANDALONE. Assumes `doc`, `app`, `sourceDocumentTitle`, `viewKind` and
// `nameContains` are in scope, and leaves `copied`, `clashed`, `weakened`,
// `findings` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// THE COPY TAKES THE SHELL, AND NOT ALWAYS THE CONTENTS.
//
// A drafting view arrives with the right name, the right type and nothing drawn
// in it. Its contents are a SECOND copy - what is drawn in that view, into the
// new view. Miss that and the transfer reports success and delivers blank
// views, which is discovered on a sheet. A legend arrives WITH its contents
// (Revit 2024), and the second copy would put them there twice.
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
// VERSION 4 (2026-12-27, rows 5b-2441 and 5b-2442) - ONE VIEW ASKED FOR IS ONE
// VIEW HERE, WITH ITS CONTENTS ONCE. Looking into a view gives back more than
// what is drawn in it, and version 3 handed all of it to the second copy: on
// Revit 2024 that brought the view a second time, the first empty and the lines
// in the second. It also handed a legend contents it had already. Now only what
// is DRAWN goes into the second copy, and only when the new view was read and
// is empty; the views and the contents are counted, and a second view, or
// contents twice, take the copy back. The name each view has HERE is read back.
//
// VERSION 5 (2026-12-28, row 5b-2532) - WHAT IS HIDDEN IN THE SOURCE VIEW IS
// COUNTED AND SAID: it does not come along, and version 4 kept quiet about it.
// A reference section's mark is named by the view it points at, not "Views".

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

    // The names of this kind here before anything is copied.
    var namesHere = new HashSet<string>(StringComparer.Ordinal);
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
    {
        var present = element as View;
        try { if (present != null && ofKind(present)) namesHere.Add(present.Name ?? ""); } catch { }
    }

    var options = new CopyPasteOptions();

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

    // REVIT OPENS A DRAFTING VIEW IT COPIED, once the change is kept (seen on
    // Revit 2024), so the view in front cannot be read here.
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

        if (drawnKind)
        {
            string wrong;
            try { wrong = bringDrawn(view, landed, true); }
            catch { try { moving.RollBack(); } catch { } throw; }
            if (wrong != null)
            {
                moving.RollBack();
                clashed.Add(name + " (" + wrong + ")");
                continue;
            }
        }
        else
        {
            // A schedule or a template can bring another one it needs.
            alongside.Clear();
            foreach (var extra in newViewsHere())
                if (extra.Id != landed.Id) alongside.Add("'" + extra.Name + "'" + (extra.IsTemplate ? " (a view template)" : ""));
        }

        string nameHere = name;
        try { nameHere = landed.Name ?? name; } catch { }

        moving.Commit();
        settle();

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
            if (hiddenLeft > 0) findings.Add(hiddenBehind(name));
            if (drawnHere < drawnThere)
            {
                weakened.Add(nameHere + " (" + drawnHere + " of " + drawnThere +
                             " drawn elements - open both and look)");
                continue;
            }
            findings.Add("'" + nameHere + "': " + drawnHere + " of " + drawnThere + " drawn element(s) read back" +
                         (drawnHere > drawnThere ? " - more reference planes than the source shows." :
                          drawnThere == 0 ? " - it " + (hiddenLeft > 0 ? "shows nothing" : "is empty") + " in '" + source.Title + "' too." : "."));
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

    // Said when there is something in it a modeller can name (row 5b-2532).
    if (leftOut.Keys.Any(what => !what.EndsWith(" with no category", StringComparison.Ordinal))) findings.Add(leftBehind());
}
