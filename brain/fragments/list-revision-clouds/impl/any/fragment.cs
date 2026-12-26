// NOT STANDALONE. Assumes `doc`, `elements`, `sheets`, `views` and `revision`
// are in scope; leaves `elements`, `cloudTable` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// EVERY REVISION CLOUD, AND WHERE IT PRINTS. A cloud is drawn in ONE view - a
// plan, a section, a drafting view or the sheet itself - and prints on every
// sheet that view is placed on. `RevisionCloud.GetSheetIds()` answers the
// second; the owner view answers the first. Both are reported, because "the
// cloud is on sheet 377" and "the cloud is drawn in Level 2 Ducts" are the two
// things a modeller needs to go and find it.
//
// THE ANSWER `elements` IS THE CLOUDS THEMSELVES, so the next step acts on
// exactly what was listed: SET_SELECTION selects and zooms to them,
// EDIT_REVISION_CLOUDS moves them to another revision or deletes them,
// WRITE_ELEMENT_PARAMETERS sets their Comments or Mark.
//
// THE FILTERS. `sheets` (numbers, or titles), `views` (names, or "Floor Plan:
// Level 2"), `revision` ("Seq. 20", 20, a description or a date), each a list
// with commas between, each left out to mean every one. Handed `elements` -
// the selection, or what the step before found - narrows it too: clouds keep
// those clouds, sheets and views act as `sheets` and `views`. A word that
// matches nothing is named, never dropped silently.
//
// VERSION 2 (2026-12-26, row 5b-2338, issue #2121): A VIEW TYPED THE WAY THIS
// TELLS THE MODELLER TO TYPE IT IS FOUND. Two views of one name were answered
// "Say "Floor Plan: X" for one", and the search read only "FloorPlan: X", so
// doing as told found no view. The type in front of the name is read as the
// Project Browser says it or as Revit's API spells it, and the sentence names
// the type of a view that was really found.
//
// THE TAG API PARTS AT 2022. `IndependentTag.TaggedLocalElementId` is 2020 to
// 2022, `GetTaggedLocalElementIds()` 2022 on, and the host compiles fragments
// with no release symbol defined - so a `#if` would take one branch on every
// release. Both are reached BY NAME and the one this Revit has is used.

var findings = new List<string>();
var cloudTable = "";
var handed = elements == null ? new List<Element>() : new List<Element>(elements);
elements = new List<Element>();

Func<string, string> quoted = text => string.IsNullOrEmpty(text) ? "(blank)" : "'" + text + "'";

Func<string, List<string>> words = text =>
{
    var list = new List<string>();
    var said = (text ?? "").Trim();
    if (said.Length == 0 || string.Equals(said, "all", StringComparison.OrdinalIgnoreCase)
        || string.Equals(said, "none", StringComparison.OrdinalIgnoreCase)) return list;
    foreach (var part in said.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        if (part.Trim().Length > 0) list.Add(part.Trim());
    return list;
};

Func<Revision, string> label = r =>
    "Seq. " + r.SequenceNumber + " " + quoted(r.Description) + " " + quoted(r.RevisionDate);

Func<View, string> viewLabel = v =>
    v is ViewSheet ? "sheet " + ((ViewSheet)v).SheetNumber + " " + quoted(v.Name)
                   : v.ViewType + ": " + quoted(v.Name);

// The type words a modeller uses for a view, beside Revit's own spelling -
// capitals, spaces, hyphens and a plural ignored.
Func<string, string> squash = text =>
    new string((text ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
var typeWords = new Dictionary<string, ViewType>
{
    { "structuralplan", ViewType.EngineeringPlan }, { "reflectedceilingplan", ViewType.CeilingPlan },
    { "rcp", ViewType.CeilingPlan }, { "3d", ViewType.ThreeD }, { "3dview", ViewType.ThreeD },
    { "drafting", ViewType.DraftingView }, { "detailview", ViewType.Detail }, { "sheet", ViewType.DrawingSheet }
};
Func<View, string, bool> named = (v, word) =>
{
    if (string.Equals(v.Name, word, StringComparison.OrdinalIgnoreCase)
        || string.Equals(v.ViewType + ": " + v.Name, word, StringComparison.OrdinalIgnoreCase)) return true;
    var colon = word.IndexOf(':');
    if (colon < 1 || !string.Equals(v.Name, word.Substring(colon + 1).Trim(), StringComparison.OrdinalIgnoreCase))
        return false;
    var kind = squash(word.Substring(0, colon));
    foreach (var form in new[] { kind, kind.EndsWith("s") ? kind.Substring(0, kind.Length - 1) : kind })
    {
        ViewType meant;
        if (form == squash(v.ViewType.ToString())) return true;
        if (typeWords.TryGetValue(form, out meant) && meant == v.ViewType) return true;
    }
    return false;
};

if (doc.IsFamilyDocument)
{
    findings.Add("'" + doc.Title + "' is a family, and a family holds no revision clouds. "
               + "Bring a project to the front.");
}
else
{
    // ---- the filters ---------------------------------------------------------

    var allSheets = new List<ViewSheet>();
    foreach (var e in new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)))
    {
        var s = e as ViewSheet;
        if (s != null && !s.IsTemplate) allSheets.Add(s);
    }

    var sheetFilter = new HashSet<ElementId>();
    foreach (var word in words(sheets))
    {
        var byNumber = allSheets.FindAll(s => string.Equals(s.SheetNumber, word, StringComparison.OrdinalIgnoreCase));
        var hits = byNumber.Count > 0 ? byNumber
                 : allSheets.FindAll(s => string.Equals(s.Name, word, StringComparison.OrdinalIgnoreCase));
        if (hits.Count == 0) findings.Add("No sheet numbered or titled '" + word + "' - left out of the filter.");
        foreach (var s in hits) sheetFilter.Add(s.Id);
    }

    var viewFilter = new HashSet<ElementId>();
    var viewWords = words(views);
    if (viewWords.Count > 0)
    {
        var allViews = new List<View>();
        foreach (var e in new FilteredElementCollector(doc).OfClass(typeof(View)))
        {
            var v = e as View;
            if (v != null && !v.IsTemplate) allViews.Add(v);
        }
        foreach (var word in viewWords)
        {
            var hits = allViews.FindAll(v => named(v, word));
            if (hits.Count == 0) findings.Add("No view called '" + word + "' - left out of the filter.");
            if (hits.Count > 1)
            {
                var names = new List<string>();
                foreach (var v in hits) names.Add(viewLabel(v));
                findings.Add("'" + word + "' names " + hits.Count + " views (" + string.Join(", ", names.ToArray())
                           + ") - all of them are used. Say \"" + hits[0].ViewType + ": " + hits[0].Name + "\" for one.");
            }
            foreach (var v in hits) viewFilter.Add(v.Id);
        }
    }

    var revisionFilter = new HashSet<ElementId>();
    var revisionWords = words(revision);
    var refusedRevision = false;
    foreach (var word in revisionWords)
    {
        var bare = word;
        if (bare.StartsWith("Seq.", StringComparison.OrdinalIgnoreCase)) bare = bare.Substring(4).Trim();
        else if (bare.StartsWith("Seq", StringComparison.OrdinalIgnoreCase)) bare = bare.Substring(3).Trim();
        var hits = new List<Revision>();
        foreach (var id in Revision.GetAllRevisionIds(doc))
        {
            var r = doc.GetElement(id) as Revision;
            if (r == null) continue;

            // THE NUMBER IT PRINTS COUNTS TOO. "revision 21" may mean the sequence or
            // the printed number; where they point at two revisions the match below
            // finds both and is refused with both named. "Seq. 21" is the sequence
            // alone. RevisionNumber throws under Per Sheet numbering.
            string printedNumber = null;
            if (!word.StartsWith("Seq", StringComparison.OrdinalIgnoreCase))
            {
                try { printedNumber = r.RevisionNumber; } catch { printedNumber = null; }
            }
            if ((printedNumber != null && string.Equals(printedNumber, word, StringComparison.OrdinalIgnoreCase))
                || string.Equals(r.SequenceNumber.ToString(), bare, StringComparison.Ordinal)
                || string.Equals(r.Id.ToString(), word, StringComparison.Ordinal)
                || string.Equals(r.Name ?? "", word, StringComparison.OrdinalIgnoreCase)
                || string.Equals(r.Description ?? "", word, StringComparison.OrdinalIgnoreCase)
                || string.Equals(r.RevisionDate ?? "", word, StringComparison.OrdinalIgnoreCase))
                hits.Add(r);
        }
        if (hits.Count == 1) { revisionFilter.Add(hits[0].Id); continue; }
        refusedRevision = true;
        if (hits.Count == 0)
            findings.Add("revision '" + word + "' names no revision in this project. Give its sequence, like Seq. 20.");
        else
        {
            var names = new List<string>();
            foreach (var r in hits) names.Add(label(r));
            findings.Add("revision '" + word + "' matches " + hits.Count + " revisions (" + string.Join("; ", names.ToArray())
                       + "). Give its sequence.");
        }
    }

    // WHAT WAS HANDED IN NARROWS - IT NEVER WIDENS. Handed sheets and views
    // are a filter of their own, and where a word was typed as well only the
    // sheets or views in BOTH count: FIND_SHEETS' fifty sheets plus a typed
    // "S3" is S3, never fifty-one sheets of clouds handed to an edit.
    //
    // THE STEP BEFORE BEATS THE SELECTION. The add-in fills `elements` from the
    // chain when the step before left any, and from Revit's selection only when
    // nothing did - so "which revision is this cloud" with a cloud selected
    // reads the selected cloud only when no earlier step is being carried.
    var cloudFilter = new HashSet<ElementId>();
    var handedSheets = new HashSet<ElementId>();
    var handedViews = new HashSet<ElementId>();
    var ignored = 0;
    foreach (var e in handed)
    {
        if (e == null) continue;
        if (e is RevisionCloud) cloudFilter.Add(e.Id);
        else if (e is ViewSheet) handedSheets.Add(e.Id);
        else if (e is View) handedViews.Add(e.Id);
        else ignored++;
    }
    if (ignored > 0)
        findings.Add(ignored + " element(s) handed in are not clouds, sheets or views, and did not narrow the list.");

    var sheetTyped = words(sheets).Count > 0;
    var viewTyped = viewWords.Count > 0;
    if (handedSheets.Count > 0)
    {
        if (sheetTyped) sheetFilter.IntersectWith(handedSheets);
        else sheetFilter = handedSheets;
        if (sheetTyped && sheetFilter.Count == 0)
            findings.Add("None of the sheets typed is among the " + handedSheets.Count + " sheet(s) handed in.");
    }
    if (handedViews.Count > 0)
    {
        if (viewTyped) viewFilter.IntersectWith(handedViews);
        else viewFilter = handedViews;
        if (viewTyped && viewFilter.Count == 0)
            findings.Add("None of the views typed is among the " + handedViews.Count + " view(s) handed in.");
    }

    // A FILTER WHOSE EVERY WORD MISSED IS NOT "NO FILTER". A typed sheet that
    // does not exist must not widen the answer to every cloud in the project.
    var sheetAsked = sheetTyped || handedSheets.Count > 0;
    var viewAsked = viewTyped || handedViews.Count > 0;

    if (refusedRevision || (sheetAsked && sheetFilter.Count == 0) || (viewAsked && viewFilter.Count == 0))
    {
        findings.Add("NOTHING WAS LISTED - a filter matched nothing, and listing every cloud instead "
                   + "would answer a question nobody asked.");
    }
    else
    {
        // ---- which sheet each view sits on, once ------------------------------
        var sheetOfView = new Dictionary<ElementId, ElementId>();
        foreach (var e in new FilteredElementCollector(doc).OfClass(typeof(Viewport)))
        {
            var vp = e as Viewport;
            if (vp != null && !sheetOfView.ContainsKey(vp.ViewId)) sheetOfView[vp.ViewId] = vp.SheetId;
        }

        // ---- every cloud tag, once ------------------------------------------
        var tagOf = new Dictionary<ElementId, List<ElementId>>();
        var tagType = typeof(IndependentTag);
        var many = tagType.GetMethod("GetTaggedLocalElementIds", Type.EmptyTypes);   // 2022 on
        var one = tagType.GetProperty("TaggedLocalElementId");                      // 2020 to 2022
        foreach (var e in new FilteredElementCollector(doc)
                              .OfCategory(BuiltInCategory.OST_RevisionCloudTags)
                              .WhereElementIsNotElementType())
        {
            var tag = e as IndependentTag;
            if (tag == null) continue;
            var tagged = new List<ElementId>();
            try
            {
                if (many != null)
                {
                    var ids = many.Invoke(tag, null) as IEnumerable<ElementId>;
                    if (ids != null) tagged.AddRange(ids);
                }
                else if (one != null)
                {
                    var id = one.GetValue(tag, null) as ElementId;
                    if (id != null) tagged.Add(id);
                }
            }
            catch { }
            foreach (var id in tagged)
            {
                if (!tagOf.ContainsKey(id)) tagOf[id] = new List<ElementId>();
                tagOf[id].Add(tag.Id);
            }
        }

        // ---- the clouds -----------------------------------------------------
        var rows = new List<KeyValuePair<string, string>>();
        foreach (var e in new FilteredElementCollector(doc).OfClass(typeof(RevisionCloud)))
        {
            var cloud = e as RevisionCloud;
            if (cloud == null) continue;

            var onSheets = new HashSet<ElementId>();
            try { foreach (var id in cloud.GetSheetIds()) onSheets.Add(id); } catch { }
            var owner = doc.GetElement(cloud.OwnerViewId) as View;
            if (owner is ViewSheet) onSheets.Add(owner.Id);
            if (owner != null && sheetOfView.ContainsKey(owner.Id)) onSheets.Add(sheetOfView[owner.Id]);

            if (cloudFilter.Count > 0 && !cloudFilter.Contains(cloud.Id)) continue;
            if (revisionFilter.Count > 0 && !revisionFilter.Contains(cloud.RevisionId)) continue;
            if (viewFilter.Count > 0 && !viewFilter.Contains(cloud.OwnerViewId)) continue;
            if (sheetFilter.Count > 0)
            {
                var any = false;
                foreach (var id in onSheets) if (sheetFilter.Contains(id)) { any = true; break; }
                if (!any) continue;
            }

            elements.Add(cloud);

            var rev = doc.GetElement(cloud.RevisionId) as Revision;
            var sheetNumbers = new List<string>();
            foreach (var id in onSheets)
            {
                var s = doc.GetElement(id) as ViewSheet;
                if (s != null) sheetNumbers.Add(s.SheetNumber);
            }
            sheetNumbers.Sort(StringComparer.OrdinalIgnoreCase);

            string comments = null, mark = null;
            try
            {
                var p = cloud.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
                if (p != null) comments = p.AsString();
                p = cloud.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
                if (p != null) mark = p.AsString();
            }
            catch { }

            var tags = new List<string>();
            if (tagOf.ContainsKey(cloud.Id)) foreach (var id in tagOf[cloud.Id]) tags.Add(id.ToString());

            var line = "cloud " + cloud.Id + ": "
                + (rev == null ? "NO REVISION" : label(rev))
                + "; drawn in " + (owner == null ? "an unreadable view" : viewLabel(owner))
                + "; prints on " + (sheetNumbers.Count == 0 ? "NO SHEET" : "sheet " + string.Join(", ", sheetNumbers.ToArray()))
                + "; Comments " + quoted(comments) + "; Mark " + quoted(mark)
                + "; tag " + (tags.Count == 0 ? "none" : string.Join(", ", tags.ToArray()));
            var key = (sheetNumbers.Count == 0 ? "~" : sheetNumbers[0]) + "|" + (rev == null ? 0 : rev.SequenceNumber).ToString("D6");
            rows.Add(new KeyValuePair<string, string>(key, line));
        }

        // In register order, then by revision: the order a modeller checks a set in.
        rows.Sort((a, b) => string.Compare(a.Key, b.Key, StringComparison.OrdinalIgnoreCase));
        var lines = new List<string>();
        foreach (var row in rows) lines.Add(row.Value);
        cloudTable = string.Join(" || ", lines.ToArray());

        if (elements.Count == 0)
            findings.Add("No revision cloud matches - the filters are in the lines above, if any were given.");
        else
            findings.Add(elements.Count + " revision cloud(s). Each line: its revision, the view it is drawn "
                       + "in, the sheets it prints on, Comments, Mark and tag.");
    }
}
