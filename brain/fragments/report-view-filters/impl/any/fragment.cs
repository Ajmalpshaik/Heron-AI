// NOT STANDALONE. Assumes `doc`, `view` and `viewName` (both text), `onlyCategory`,
// `nameContains` and `detail` are in scope; leaves `findings`, `unusedFilters`,
// `filterCount`, `filterSettings`, `disabled`, `hidden`, `blankOverride`,
// `nothingToActOn`, `templateOwned`, `skippedViews` and `refused` behind.
//
// VERSION 12 (2026-12-28, row 5b-2922) - A RULE'S NUMBER AS THE PROJECT SHOWS IT.
// "Width is greater than 0.984252 (Revit's internal units - feet for a length)"
// reads "Width is greater than 300 mm" now, a yes/no reads 'Yes' or 'No', and a
// workset or a wall's Function by its word. Where nothing in the model has the
// parameter the number is said as before.
//
// VERSION 10 (2026-12-27, issue #2195) - EVERY VIEW IN BRIEF COUNTS NOTHING, AND
// NO ANSWER COUNTS FOR EVER. What a filter catches is counted by asking Revit
// what the view draws, and Revit works a view out the first time it is asked:
// on a sample model of 30 views and 13 filters, "*" with detail brief took 17.9
// seconds the first time and 0.4 after.
//   * "*" in brief - asked for, or fallen back to past 25 filters - says
//     "catches not counted (brief)". A view asked for BY NAME is counted as ever.
//   * Counting stops 20 seconds into it; what is left says "catches not counted,
//     time", and a finding says how many views and what to do. One view's own
//     working out cannot be cut short, so an answer can run past that by one view.
// No finding rests on the count: "nothing to act on" asks the view which
// categories it hides.
//
// VERSION 9 (2026-12-27, issue #2170) - SEVERAL VIEWS WITH A COMMA, AND A READ
// OF NOTHING IS SAID TO BE ONE. "Plan A, Plan B" was taken as ONE name, nothing
// was read, and the answer still counted as one because the project's unused
// filters came back beside it.
//   * A piece between semicolons is tried AS ONE NAME FIRST, so every text that
//     worked in version 8 is read as it was. Only a piece that names nothing is
//     cut at its commas, the longest run that is a name first - a Revit view
//     name may hold a comma, never a semicolon.
//   * `view` is the same input as `viewName`, under the name the other view
//     tools use. Both given, both are read, each view text once.
//   * A name may be a view's element id, and "Floor Plan: Level 1" is read as
//     "FloorPlan: Level 1".
//   * When views were named and NOT ONE was found, `refused` says so, and every
//     result is left empty - the project's own list too, which nobody asked for.
//     One found and one not is an answer, and the one not found is said first.
//
// VERSION 8 (2026-12-26, issue #2160) - A FILTER THAT HIDES IS NOT EMPTY. One
// applied with Visibility off and no colour was told twice: as hiding what it
// matches, and as an EMPTY override that "looks identical to having no filter".
// It hides elements, so the second line was false; EMPTY is said only while
// Visibility is on. An unticked pattern Visible counts as something set. And a
// saved set's cut line names its members' own categories - the lines that read
// them could never be reached, so every saved set said it could not be cut.
//
// VERSION 6 (2026-11-21, D-64, row 5b-1909, work-note item WN-7 of issue
// #1005) - A VIEW WHOSE FILTERS WILL NOT READ IS COUNTED. Asked for every view
// ("*"), version 5 passed over a view whose filter list Revit would not give,
// without a word, and then said "No view in this model has a filter on it."
// `skippedViews` carries the count every time - of views that take graphic
// overrides, so the two browsers, which throw on every model, are not in it;
// on that empty answer the sentence says how many views were passed over
// instead. A view asked for by
// name already says why it could not be read, and is not counted here. An
// answer that lists views reads as version 5's.
//
// VERSION 5 (2026-11-20) - NARROWED, COUNTED FIRST, AND BOUNDED. Issue #1058
// A2 (row 5b-1915): on a real Revit 2020 MEP plan with 90 filters the answer
// was 123,531 characters - over the chat's limit - so "which filters touch
// duct accessories on this view" could not be answered in the chat.
// `onlyCategory` keeps only the filters that take that category (a rule's
// categories; a saved set's members), and `nameContains` only those whose
// name holds one of its words; both narrow the project list and every view's
// list alike, and each heading says how many of how many it shows. `detail`
// "brief" writes each filter in one short line - Enable Filter, Visibility,
// its categories, what it catches - and the project list only for filters on
// no view; "full" is version 4's whole row; left out ("auto"), full while a
// list holds 25 or fewer, brief beyond, and the heading says which. Every
// do-nothing finding is still read and said whatever the detail. Also row
// 5b-1854: whether a template controls the filters is read FROM THE
// TEMPLATE, see below.
//
// VERSION 4 (2026-11-01) - A FILTER A VIEW TEMPLATE CARRIES IS IN USE. Until
// now the "used in" sweep read real views only, so a filter carried by a view
// template - and drawn on every view that follows it - read "ON NO VIEW.
// Either a leftover", which invites a delete that changes those drawings.
// FIND_PURGEABLE_ELEMENTS already counts such a filter as used, and the safer
// rule is kept here: every template is read too, and a filter one carries is
// IN USE, never in `unusedFilters`, named with the template and how many
// views follow it - a template no view follows and no view type names as
// the default for new views is said to be one, and the filter is still kept
// out of the unused list (FIND_PURGEABLE_ELEMENTS lists those as "used ONLY
// by templates that are themselves unused"). "Which filters are unused" is
// that card's question; this one says what is where.
//
// VERSION 3 (2026-11-01) - AUDIT_VIEW_FILTERS MERGED IN, on the owner's
// instruction ("make sure there is no duplicate tools"). For each view named,
// what that card had that this lacked:
//
//   THE PRIORITY ORDER. Each filter is numbered in the order Visibility/
//   Graphics lists them - `GetOrderedFilters`, reached BY NAME because it
//   arrived at Revit 2021 - and where two filters set the same thing on the
//   same element, the one HIGHER wins. On 2020 the order is Revit's and the
//   heading says the dialog's order cannot be given.
//
//   EACH FILTER'S RULE, CATEGORIES AND CATCH. Its categories by name; its rule
//   as the Filters dialog reads it, logical filters walked and an inverse rule
//   written NOT; and how many HOST elements this view draws that it catches -
//   a filter also acts on linked models drawn By Host View, which are not
//   counted, and the heading says so.
//
//   THE FOUR WAYS A FILTER CAN BE PRESENT AND DO NOTHING, none of which Revit
//   reports as an error, each by id and in a finding naming the view:
//     `disabled`        applied but its Enable Filter tick OFF (2021 on; on
//                       2020 there is no such tick and that is SAID, never
//                       counted as passed)
//     `hidden`          its Visibility off - it HIDES what it matches
//     `blankOverride`   an EMPTY override - every slot asked, blank only when
//                       none is set, so a filter carrying only halftone is not
//                       called blank; never one that hides (version 8)
//     `nothingToActOn`  every one of its categories switched off in the view
//
//   THE TEMPLATE-OWNED VERDICT - `templateOwned`, and a finding naming the
//   template: where the view's template controls the filters slot, anything
//   set on the view is discarded when the template reasserts. The answer to
//   "my filter change did not save".
//
//   A VIEW THAT TAKES NO GRAPHIC OVERRIDE AT ALL - a schedule, a sheet - is
//   said to be one, which is not the same as a view with no filters.
//
//   IT DOES NOT REPAIR ANYTHING. Switching a disabled filter back on is a
//   write - APPLY_VIEW_FILTER's - and a write hidden inside a read is how a
//   diagnosis becomes a change nobody asked for.
//
// READ ONLY. Opens no transaction and needs none.
//
// NOT EVERY "VIEW" REVIT RETURNS CAN ANSWER THE QUESTION. The project browser
// and the system browser come back from the same collector as real views and
// THROW when asked whether a filter is applied - "the view type does not
// support Visibility/Graphics Overrides". So every probe sits in its own guard:
// one pseudo-view must not take the whole report down. Found on a real model,
// not reasoned about.
//
// A FILTER APPLIED TO NO VIEW IS THE ROW WORTH FINDING. It is either a leftover
// from a standard nobody follows any more or one somebody made and never
// applied, and both look identical to a project that is simply tidy.
//
// BOTH KINDS ARE LISTED. A rule-based filter and a saved set are different
// things doing the same job in a view, and which one a filter is decides
// whether it keeps working as the model grows.
//
// NAME A VIEW AND ITS WHOLE FILTERS TAB COMES BACK (version 2, 2026-09-28,
// FRAGMENT-ISSUES 5b-248). Each filter's row - Enable Filter, Visibility, the
// projection and cut lines and patterns with their colours and Visible ticks,
// transparency, halftone - read off the view, which is the read half of
// APPLY_VIEW_FILTER. ONE STRING, because a list reaches the reply cut to three
// items of sixty characters and this list IS the answer. No view named
// leaves it empty and the report is what it always was.
//
// ENABLE FILTER IS READ BY NAME, the same way APPLY_VIEW_FILTER sets it: it
// arrived at Revit 2021, and the add-in compiles this with no release symbols
// (5b-181), so a `#if` would name a member Revit 2020 has not got.

var findings = new List<string>();
var unusedFilters = new List<ElementId>();
var filterSettings = "";
var disabled = new List<ElementId>();
var hidden = new List<ElementId>();
var blankOverride = new List<ElementId>();
var nothingToActOn = new List<ElementId>();
var templateOwned = false;
// VERSION 6 (D-64): views passed over, asked for every view, because Revit
// would not give their filter list.
var skippedViews = 0;

var filters = new FilteredElementCollector(doc).OfClass(typeof(FilterElement))
    .Cast<FilterElement>().OrderBy(f => f.Name).ToList();

var filterCount = filters.Count;

// ---- VERSION 5: the narrowing, and how much is written ----------------------
Func<string, bool> given = text =>
{
    var t = (text ?? "").Trim();
    return t.Length > 0 && !string.Equals(t, "none", StringComparison.OrdinalIgnoreCase);
};
var narrowNotes = new List<string>();
Category wantedCategory = null;
var categoryAsked = given(onlyCategory);
if (categoryAsked)
{
    foreach (Category candidate in doc.Settings.Categories)
        if (string.Equals(candidate.Name, onlyCategory.Trim(), StringComparison.OrdinalIgnoreCase)) wantedCategory = candidate;
    if (wantedCategory == null)
        narrowNotes.Add(string.Format("No category is called '{0}' - type it as Visibility/Graphics shows it, "
            + "\"Duct Accessories\". No filter was listed.", onlyCategory.Trim()));
}
var nameWords = given(nameContains)
    ? nameContains.Split(',').Select(w => w.Trim()).Where(w => w.Length > 0).ToList()
    : new List<string>();
var detailWord = given(detail) ? detail.Trim().ToLowerInvariant() : "auto";
if (detailWord != "full" && detailWord != "brief" && detailWord != "auto")
{
    narrowNotes.Add(string.Format("detail '{0}' is not full, brief or auto - auto was used", detail.Trim()));
    detailWord = "auto";
}
const int FullUpTo = 25;
var narrowing = new List<string>();
if (categoryAsked) narrowing.Add("take " + (wantedCategory == null ? onlyCategory.Trim() : wantedCategory.Name));
if (nameWords.Count > 0) narrowing.Add("have " + string.Join(" or ", nameWords.Select(w => "'" + w + "'")) + " in their name");
var narrowText = narrowing.Count == 0 ? "" : " that " + string.Join(" and ", narrowing);

// Whether one filter is kept by the narrowing.
Func<FilterElement, bool> kept = filter =>
{
    if (filter == null) return narrowing.Count == 0;
    if (nameWords.Count > 0
        && !nameWords.Any(w => (filter.Name ?? "").IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)) return false;
    if (!categoryAsked) return true;
    if (wantedCategory == null) return false;
    var asRule = filter as ParameterFilterElement;
    if (asRule != null) { try { return asRule.GetCategories().Contains(wantedCategory.Id); } catch { return false; } }
    var asSet = filter as SelectionFilterElement;
    if (asSet != null)
    {
        try
        {
            foreach (var memberId in asSet.GetElementIds())
            {
                var member = doc.GetElement(memberId);
                if (member != null && member.Category != null && member.Category.Id == wantedCategory.Id) return true;
            }
        }
        catch { }
    }
    return false;
};
var listed = filters.Where(f => kept(f)).ToList();
var projectBrief = detailWord == "brief" || (detailWord == "auto" && listed.Count > FullUpTo);
var usedNotListed = 0;

// Real views - where a drawing is. Sheets and schedules have no filters.
// TEMPLATES ARE KEPT APART (version 4): a filter a template carries is drawn
// on every view that follows it, so it is IN USE - see the header.
var views = new List<View>();
var templates = new List<View>();
foreach (var eachView in new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>())
{
    if (eachView == null) continue;
    if (eachView.IsTemplate) { templates.Add(eachView); continue; }
    if (eachView.ViewType == ViewType.Schedule || eachView.ViewType == ViewType.DrawingSheet) continue;
    views.Add(eachView);
}

// How many views follow each template, and which templates a view type names
// as the default for new views - the two ways FIND_PURGEABLE_ELEMENTS counts a
// template as in use.
var followers = new Dictionary<ElementId, int>();
foreach (var eachView in views)
{
    try
    {
        var templateId = eachView.ViewTemplateId;
        if (templateId == null || templateId == ElementId.InvalidElementId) continue;
        int count;
        followers.TryGetValue(templateId, out count);
        followers[templateId] = count + 1;
    }
    catch { }
}
var defaultTemplates = new HashSet<ElementId>();
foreach (var candidate in new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)))
{
    var viewType = candidate as ViewFamilyType;
    if (viewType == null) continue;
    try
    {
        var defaultId = viewType.DefaultTemplateId;
        if (defaultId != null && defaultId != ElementId.InvalidElementId) defaultTemplates.Add(defaultId);
    }
    catch { }
}
var byTemplateOnly = 0;

foreach (var filter in listed)
{
    var kind = filter is ParameterFilterElement
        ? "a RULE, which keeps working as the model grows"
        : filter is SelectionFilterElement
            ? "a SAVED LIST, which does not follow new elements"
            : "an unfamiliar kind of filter";

    var usedIn = new List<string>();
    foreach (var eachView in views)
    {
        // One guard per view. See the header.
        try { if (eachView.IsFilterApplied(filter.Id)) usedIn.Add(eachView.Name); }
        catch { }
    }

    // THE TEMPLATES THAT CARRY IT (version 4), each with how many views
    // follow it. One guard per template, as per view.
    var viaTemplates = new List<string>();
    foreach (var template in templates)
    {
        var carries = false;
        try { carries = template.IsFilterApplied(filter.Id); }
        catch { }
        if (!carries) continue;
        int following;
        followers.TryGetValue(template.Id, out following);
        viaTemplates.Add(following > 0
            ? string.Format("view template '{0}' ({1} view(s) follow it)", template.Name, following)
            : defaultTemplates.Contains(template.Id)
                ? string.Format("view template '{0}' (no view follows it yet; a view type makes it the "
                    + "default for new views)", template.Name)
                : string.Format("view template '{0}' (NO view follows it - FIND_PURGEABLE_ELEMENTS lists "
                    + "this filter as used only by unused templates)", template.Name));
    }
    var templateText = viaTemplates.Count == 0 ? ""
        : "; and through " + (viaTemplates.Count > 6
            ? string.Join(", ", viaTemplates.Take(6)) + string.Format(" and {0} more template(s)", viaTemplates.Count - 6)
            : string.Join(", ", viaTemplates));

    if (usedIn.Count == 0 && viaTemplates.Count == 0)
    {
        unusedFilters.Add(filter.Id);
        findings.Add(string.Format("'{0}'  - {1}  - ON NO VIEW AND IN NO VIEW TEMPLATE. Either a leftover, "
            + "or made and never applied", filter.Name, kind));
    }
    else if (usedIn.Count == 0)
    {
        // IN USE THROUGH A TEMPLATE - never "on no view" (version 4).
        byTemplateOnly++;
        findings.Add(string.Format("'{0}'  - {1}  - IN USE through a view template, on no view of its "
            + "own{2}. Deleting it changes every view that follows those templates", filter.Name, kind,
            templateText));
    }
    else if (projectBrief)
    {
        // VERSION 5: brief - a filter on views is counted, not written.
        usedNotListed++;
    }
    else
    {
        findings.Add(string.Format("'{0}'  - {1}  - used in {2} view(s): {3}{4}",
            filter.Name, kind, usedIn.Count,
            usedIn.Count > 12
                ? string.Join(", ", usedIn.Take(12)) + string.Format(" and {0} more", usedIn.Count - 12)
                : string.Join(", ", usedIn), templateText));
    }
}

if (usedNotListed > 0)
    findings.Insert(0, string.Format("{0} filter(s) on views are counted, not written one by one ({1}) - "
        + "ask with detail full, or narrow with onlyCategory or nameContains, for each one's views",
        usedNotListed, detailWord == "brief" ? "detail brief" : "more than " + FullUpTo + " to list"));
findings.Insert(0, string.Format("{0} filter(s) in this project{5}, checked against {1} view(s) and {2} view "
    + "template(s). {3} are on no view and in no template; {4} more are on no view of their own and IN "
    + "USE through a template", filterCount, views.Count, templates.Count, unusedFilters.Count,
    byTemplateOnly, narrowing.Count == 0 ? ""
        : string.Format(" - {0} of them{1}, and only those are listed", listed.Count, narrowText)));
findings.InsertRange(0, narrowNotes);

// ---- the Filters tab of the views named ------------------------------------

// VERSION 9: `view` and `viewName` are one input under two names. Every piece
// between semicolons, once.
var refused = "";
var pieces = new List<string>();
foreach (var typedText in new[] { view, viewName })
    foreach (var piece in (typedText ?? "").Split(';').Select(n => n.Trim()).Where(n => n.Length > 0))
        if (!pieces.Contains(piece, StringComparer.OrdinalIgnoreCase)) pieces.Add(piece);

// "Floor Plan: Level 1" -> "FloorPlan: Level 1". Only the word before the first
// colon loses its spaces; the name after it is left alone.
Func<string, string> typedAs = text =>
{
    var mark = text.IndexOf(':');
    return mark <= 0 ? text : text.Substring(0, mark).Replace(" ", "") + ": " + text.Substring(mark + 1).Trim();
};
// Whether a text names a view or a view template at all - the same tests the
// loop below reads by.
Func<string, bool> namesSomething = text => text == "*"
    || views.Any(v => string.Equals(v.Name, text, StringComparison.OrdinalIgnoreCase)
        || string.Equals(v.ViewType + ": " + v.Name, typedAs(text), StringComparison.OrdinalIgnoreCase)
        || v.Id.ToString() == text)
    || templates.Any(t => string.Equals(t.Name, text, StringComparison.OrdinalIgnoreCase)
        || string.Equals("View template: " + t.Name, text, StringComparison.OrdinalIgnoreCase)
        || t.Id.ToString() == text);

var asked = new List<string>();
var readBothWays = new HashSet<string>();   // one name AND cut at its commas, and neither is a view
foreach (var piece in pieces)
{
    var parts = piece.Split(',');
    if (parts.Length == 1 || namesSomething(piece)) { asked.Add(piece); continue; }
    var cut = new List<string>();
    var anyNamed = false;
    for (var at = 0; at < parts.Length;)
    {
        var taken = 1;
        for (var length = parts.Length - at; length >= 1; length--)
        {
            var joined = string.Join(",", parts.Skip(at).Take(length)).Trim();
            if (joined.Length == 0 || !namesSomething(joined)) continue;
            taken = length;
            anyNamed = true;
            break;
        }
        var one = string.Join(",", parts.Skip(at).Take(taken)).Trim();
        if (one.Length > 0) cut.Add(one);
        at += taken;
    }
    if (!anyNamed) { readBothWays.Add(piece); asked.Add(piece); continue; }
    foreach (var one in cut)
        if (!asked.Contains(one, StringComparer.OrdinalIgnoreCase)) asked.Add(one);
}
var anyViewFound = false;
// Said last, so the report itself reads as it always did.
if (asked.Count == 0)
    findings.Add("No view was named, so this is the filters of the whole project. Name one or more views or view "
        + "templates to read what each filter does there.");

if (asked.Count > 0)
{
    var blank = new OverrideGraphicSettings();
    var solidLine = LinePatternElement.GetSolidPatternId();
    var getEnabled = typeof(View).GetMethod("GetIsFilterEnabled", new[] { typeof(ElementId) });

    Func<Color, string> rgb = c => c != null && c.IsValid
        ? string.Format("{0},{1},{2}", c.Red, c.Green, c.Blue) : "";

    Func<ElementId, string> patternName = id =>
    {
        if (id == null || id == ElementId.InvalidElementId) return "";
        if (id == solidLine) return "Solid";
        var e = doc.GetElement(id);
        return e == null ? "pattern " + id : e.Name;
    };

    // One cell of the dialog: the parts that are set, or "no override".
    Func<string, string, int, string> lines = (pattern, colour, weight) =>
    {
        var bits = new List<string>();
        if (pattern.Length > 0) bits.Add("pattern " + pattern);
        if (colour.Length > 0) bits.Add("colour " + colour);
        if (weight != blank.ProjectionLineWeight) bits.Add("weight " + weight);
        return bits.Count == 0 ? "no override" : string.Join(", ", bits);
    };
    Func<string, string, bool, string> fill = (pattern, colour, shown) =>
    {
        var bits = new List<string>();
        if (pattern.Length > 0) bits.Add(pattern);
        if (colour.Length > 0) bits.Add("colour " + colour);
        if (!shown) bits.Add("Visible UNTICKED");
        return bits.Count == 0 ? "no override" : string.Join(", ", bits);
    };

    // ---- VERSION 3, FROM AUDIT_VIEW_FILTERS ----

    // WHAT COUNTS AS A BLANK OVERRIDE. There is no "is this override empty"
    // call, so every slot is asked and the answer is blank only when NONE is
    // set. A slot that cannot be read is not evidence of blankness.
    Func<OverrideGraphicSettings, bool> isBlank = settings =>
    {
        try
        {
            if (settings.Halftone) return false;
            if (settings.Transparency > 0) return false;
            if (settings.DetailLevel != ViewDetailLevel.Undefined) return false;
            if (settings.ProjectionLineColor != null && settings.ProjectionLineColor.IsValid) return false;
            if (settings.CutLineColor != null && settings.CutLineColor.IsValid) return false;
            if (settings.SurfaceForegroundPatternColor != null && settings.SurfaceForegroundPatternColor.IsValid) return false;
            if (settings.SurfaceBackgroundPatternColor != null && settings.SurfaceBackgroundPatternColor.IsValid) return false;
            if (settings.CutForegroundPatternColor != null && settings.CutForegroundPatternColor.IsValid) return false;
            if (settings.CutBackgroundPatternColor != null && settings.CutBackgroundPatternColor.IsValid) return false;
            if (settings.ProjectionLineWeight > 0) return false;
            if (settings.CutLineWeight > 0) return false;
            if (settings.ProjectionLinePatternId != ElementId.InvalidElementId) return false;
            if (settings.CutLinePatternId != ElementId.InvalidElementId) return false;
            if (settings.SurfaceForegroundPatternId != ElementId.InvalidElementId) return false;
            if (settings.SurfaceBackgroundPatternId != ElementId.InvalidElementId) return false;
            if (settings.CutForegroundPatternId != ElementId.InvalidElementId) return false;
            if (settings.CutBackgroundPatternId != ElementId.InvalidElementId) return false;
            // VERSION 8: a Visible tick reads TRUE with nothing set, so an
            // unticked one was set by somebody.
            if (!settings.IsSurfaceForegroundPatternVisible || !settings.IsSurfaceBackgroundPatternVisible) return false;
            if (!settings.IsCutForegroundPatternVisible || !settings.IsCutBackgroundPatternVisible) return false;
        }
        catch
        {
            return false;
        }
        return true;
    };

    // A rule's parameter by the name the Filters dialog shows. A project or
    // shared parameter is an element; a built-in one is matched against
    // `new ElementId(BuiltInParameter)`, built once and only if needed - the
    // number inside an ElementId changes type at 2024, so it is never read.
    var parameterNames = new Dictionary<ElementId, string>();
    Dictionary<ElementId, BuiltInParameter> builtIns = null;
    Func<ElementId, string> parameterOf = parameterId =>
    {
        if (parameterId == null || parameterId == ElementId.InvalidElementId) return "?";
        string known;
        if (parameterNames.TryGetValue(parameterId, out known)) return known;
        known = null;
        try
        {
            var definition = doc.GetElement(parameterId) as ParameterElement;
            if (definition != null && definition.GetDefinition() != null) known = definition.GetDefinition().Name;
        }
        catch (Exception) { known = null; }
        if (known == null)
        {
            if (builtIns == null)
            {
                builtIns = new Dictionary<ElementId, BuiltInParameter>();
                foreach (BuiltInParameter candidate in Enum.GetValues(typeof(BuiltInParameter)))
                {
                    ElementId candidateId;
                    try { candidateId = new ElementId(candidate); }
                    catch (Exception) { continue; }
                    if (!builtIns.ContainsKey(candidateId)) builtIns[candidateId] = candidate;
                }
            }
            BuiltInParameter matched;
            if (builtIns.TryGetValue(parameterId, out matched))
            {
                try { known = LabelUtils.GetLabelFor(matched); }
                catch (Exception) { known = matched.ToString(); }
            }
        }
        if (known == null) known = "parameter " + parameterId;
        parameterNames[parameterId] = known;
        return known;
    };

    // "FilterStringBeginsWith" -> "begins with", as the Filters dialog says it.
    Func<object, string> verbOf = evaluator =>
    {
        if (evaluator == null) return "?";
        var raw = evaluator.GetType().Name.Replace("FilterString", "").Replace("FilterNumeric", "");
        switch (raw)
        {
            case "Equals": return "equals";
            case "BeginsWith": return "begins with";
            case "EndsWith": return "ends with";
            case "Contains": return "contains";
            case "Greater": return "is greater than";
            case "GreaterOrEqual": return "is greater than or equal to";
            case "Less": return "is less than";
            case "LessOrEqual": return "is less than or equal to";
            default: return raw;
        }
    };

    Func<ICollection<ElementId>, string> categoryNamesOf = ids =>
    {
        var categoryNames = new List<string>();
        foreach (var categoryId in ids)
        {
            var shown = categoryId.ToString();
            try
            {
                var category = Category.GetCategory(doc, categoryId);
                if (category != null) shown = category.Name;
            }
            catch (Exception) { }
            categoryNames.Add(shown);
        }
        categoryNames.Sort(StringComparer.OrdinalIgnoreCase);
        return string.Join(", ", categoryNames);
    };

    // VERSION 12: A NUMBER OR A WHOLE NUMBER AS THE PROJECT SHOWS IT. No Revit
    // release tells a built-in parameter's unit by itself, so it is read off one
    // element of the filter's categories that has a value; a project or shared
    // parameter says it itself. With neither, the number is said as Revit keeps
    // it, and said to be that. Kept per rule: one filter is on many views.
    ICollection<ElementId> ruleCategories = new List<ElementId>();
    var shownValues = new Dictionary<string, string>();
    Func<ElementId, FilterRule, Parameter> oneHolding = (parameterId, passes) =>
    {
        if (ruleCategories.Count == 0) return null;
        try
        {
            var sample = new FilteredElementCollector(doc)
                .WherePasses(new ElementMulticategoryFilter(ruleCategories)).WhereElementIsNotElementType()
                .WherePasses(new ElementParameterFilter(passes)).FirstElement();
            if (sample == null) return null;
            var own = doc.GetElement(parameterId) as ParameterElement;
            foreach (var holder in new[] { sample, doc.GetElement(sample.GetTypeId()) })
            {
                if (holder == null) continue;
                BuiltInParameter builtIn;
                var held = own != null ? holder.get_Parameter(own.GetDefinition())
                    : builtIns != null && builtIns.TryGetValue(parameterId, out builtIn) ? holder.get_Parameter(builtIn) : null;
                if (held != null) return held;
            }
        }
        catch (Exception) { }
        return null;
    };
    Func<ElementId, Definition> definitionOf = parameterId =>
    {
        var asElement = doc.GetElement(parameterId) as ParameterElement;
        if (asElement != null) return asElement.GetDefinition();
        var held = oneHolding(parameterId, ParameterFilterRuleFactory.CreateHasValueParameterRule(parameterId));
        return held == null ? null : held.Definition;
    };
    Func<ElementId, double, string> numberShown = (parameterId, number) =>
    {
        var exactly = number.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        string known;
        if (shownValues.TryGetValue(parameterId + "=" + exactly, out known)) return known;
        known = number.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture)
            + " (Revit's internal units - feet for a length)";
        try
        {
            var definition = definitionOf(parameterId);
#if REVIT2020 || REVIT2021
            var measured = definition != null && definition.UnitType != UnitType.UT_Undefined;
#else
            var measured = definition != null && UnitUtils.IsMeasurableSpec(definition.GetDataType());
#endif
            if (definition != null && !measured) known = exactly;
            // As shown, and to a millionth beside it where the two differ: a rule
            // on 300.4 that reads 300 catches no duct of 300, and must not look right.
            foreach (var fully in measured ? new[] { false, true } : new bool[0])
            {
#if REVIT2020 || REVIT2021
                var format = new FormatOptions(doc.GetUnits().GetFormatOptions(definition.UnitType));
                var unitWord = LabelUtils.GetLabelFor(format.DisplayUnits);
#else
                var format = new FormatOptions(doc.GetUnits().GetFormatOptions(definition.GetDataType()));
                var unitWord = LabelUtils.GetLabelForUnit(format.GetUnitTypeId());
#endif
                format.UseDefault = false;
                if (fully)
                {
                    try { format.Accuracy = 0.000001; } catch (Exception) { }
                    try { format.SuppressTrailingZeros = true; } catch (Exception) { }
                }
                var options = new FormatValueOptions();
                options.SetFormatOptions(format);
#if REVIT2020 || REVIT2021
                var words = UnitFormatUtils.Format(doc.GetUnits(), definition.UnitType, number, false, false, options);
#else
                var words = UnitFormatUtils.Format(doc.GetUnits(), definition.GetDataType(), number, false, options);
#endif
                if (words.Length > 0 && char.IsDigit(words[words.Length - 1])) words += " " + unitWord.ToLowerInvariant();
                if (!fully) known = words;
                else if (words != known) known = words + " (the project shows " + known + ")";
            }
        }
        catch (Exception) { }
        shownValues[parameterId + "=" + exactly] = known;
        return known;
    };
    Func<ElementId, int, string> wholeShown = (parameterId, number) =>
    {
        string known;
        if (shownValues.TryGetValue(parameterId + ":" + number, out known)) return known;
        known = "";
        if (builtIns != null && builtIns.ContainsKey(parameterId) && builtIns[parameterId] == BuiltInParameter.ELEM_PARTITION_PARAM)
            foreach (var workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset))
                if (workset.Id.IntegerValue == number) known = workset.Name;
        try
        {
            var definition = known.Length > 0 ? null : definitionOf(parameterId);
#if REVIT2020 || REVIT2021
            if (definition != null && definition.ParameterType == ParameterType.YesNo) known = number == 0 ? "No" : "Yes";
#else
            if (definition != null && definition.GetDataType() == SpecTypeId.Boolean.YesNo) known = number == 0 ? "No" : "Yes";
#endif
            // The word Revit shows for that very number - a wall's Exterior.
            var held = known.Length > 0 ? null : oneHolding(parameterId, ParameterFilterRuleFactory.CreateEqualsRule(parameterId, number));
            if (held != null && held.AsInteger() == number) known = held.AsValueString() ?? "";
        }
        catch (Exception) { }
        known = known.Length == 0 || known == number.ToString() ? number.ToString() : "'" + known + "'";
        shownValues[parameterId + ":" + number] = known;
        return known;
    };

    // ONE RULE, as the dialog reads it. An inverse rule is NOT here.
    Func<FilterRule, string> ruleOf = null;
    ruleOf = rule =>
    {
        if (rule == null) return "?";
        var inverse = rule as FilterInverseRule;
        if (inverse != null) return "NOT " + ruleOf(inverse.GetInnerRule());
        var byCategory = rule as FilterCategoryRule;
        if (byCategory != null) return "category is one of " + categoryNamesOf(byCategory.GetCategories());
        var parameterText = "?";
        try { parameterText = parameterOf(rule.GetRuleParameter()); }
        catch (Exception) { parameterText = "?"; }
        if (rule is HasValueFilterRule) return parameterText + " has a value";
        if (rule is HasNoValueFilterRule) return parameterText + " has no value";
        var byText = rule as FilterStringRule;
        if (byText != null)
            return string.Format("{0} {1} '{2}'", parameterText, verbOf(byText.GetEvaluator()), byText.RuleString);
        var byNumber = rule as FilterNumericValueRule;
        if (byNumber != null)
        {
            var value = "?";
            var asInteger = rule as FilterIntegerRule;
            var asDouble = rule as FilterDoubleRule;
            var asId = rule as FilterElementIdRule;
            if (asInteger != null) value = wholeShown(rule.GetRuleParameter(), asInteger.RuleValue);
            else if (asDouble != null) value = numberShown(rule.GetRuleParameter(), asDouble.RuleValue);
            else if (asId != null)
            {
                var target = asId.RuleValue == ElementId.InvalidElementId ? null : doc.GetElement(asId.RuleValue);
                value = target == null ? "element " + asId.RuleValue : "'" + target.Name + "'";
            }
            return string.Format("{0} {1} {2}", parameterText, verbOf(byNumber.GetEvaluator()), value);
        }
        return parameterText + " (" + rule.GetType().Name + ")";
    };

    // THE WHOLE RULE SET, logical filters walked and bracketed.
    Func<ElementFilter, string> ruleSetOf = null;
    ruleSetOf = held =>
    {
        if (held == null) return "?";
        string body;
        var logical = held as ElementLogicalFilter;
        var byParameter = held as ElementParameterFilter;
        if (logical != null)
        {
            var inner = logical.GetFilters().Where(piece => piece != null).Select(piece => ruleSetOf(piece)).ToList();
            body = inner.Count == 1 ? inner[0]
                : "(" + string.Join(held is LogicalOrFilter ? " OR " : " AND ", inner) + ")";
        }
        else if (byParameter != null)
        {
            var rules = byParameter.GetRules().Select(each => ruleOf(each)).ToList();
            body = rules.Count == 1 ? rules[0] : "(" + string.Join(" AND ", rules) + ")";
        }
        else body = held.GetType().Name;
        var inverted = false;
        try { inverted = held.Inverted; }
        catch (Exception) { inverted = false; }
        return inverted ? "NOT " + body : body;
    };

    var getOrdered = typeof(View).GetMethod("GetOrderedFilters", Type.EmptyTypes);

    // A name as Heron prints it - "FloorPlan: Level 1" - or as the browser
    // does - "Level 1". Every view that answers is read; reading is harmless,
    // and choosing one of two lookalikes silently is not.
    var blocks = new List<string>();
    // Said FIRST in findings, because a reply shows only three of them and
    // an empty filterSettings with its reason fourth reads as no answer.
    var readNotes = new List<string>();
    // VERSION 10: twenty seconds of counting, then the rest is said uncounted.
    // Environment.TickCount, not Stopwatch, as REPORT_MODEL_GEOMETRY has it.
    const int CountingMs = 20000;
    var countingSince = Environment.TickCount;
    var uncountedForTime = new List<string>();
    foreach (var name in asked)
    {
        var everyView = name == "*";
        var matched = new List<View>();
        // VERSION 6: one count for the every-view pass, however often "*" is typed.
        if (everyView) skippedViews = 0;
        foreach (var eachView in views)
        {
            if (everyView)
            {
                // VERSION 6: counted, never silently dropped (D-64) - where
                // the view could carry a filter at all. The project and system
                // browsers throw here on every model (the header above), and a
                // view that takes no graphic override has no filter to miss.
                try { if (eachView.GetFilters().Count > 0) matched.Add(eachView); }
                catch
                {
                    var acceptsOverrides = false;
                    try { acceptsOverrides = eachView.AreGraphicsOverridesAllowed(); } catch { }
                    if (acceptsOverrides) skippedViews++;
                }
                continue;
            }
            var typed = eachView.ViewType + ": " + eachView.Name;
            if (string.Equals(eachView.Name, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(typed, typedAs(name), StringComparison.OrdinalIgnoreCase))
                matched.Add(eachView);
        }

        // VERSION 7 (row 5b-2356): A VIEW TEMPLATE MAY BE NAMED. Its filters are
        // the ones every view that follows it draws with, and version 6 said
        // "No view called" of it - so a template no view follows could not be
        // read at all. A VIEW OF THE SAME NAME COMES FIRST, so a view is answered
        // as it always was; "View template: X" names the template whatever the
        // views are called. "*" stays what it was: every real view.
        var viewAnswered = matched.Count > 0;
        if (!everyView)
            foreach (var template in templates)
                if ((!viewAnswered && string.Equals(template.Name, name, StringComparison.OrdinalIgnoreCase))
                    || string.Equals("View template: " + template.Name, name, StringComparison.OrdinalIgnoreCase))
                    matched.Add(template);

        // VERSION 9: no view or template by that name - then an element id.
        if (!everyView && matched.Count == 0)
            matched.AddRange(views.Concat(templates).Where(v => v.Id.ToString() == name));
        if (everyView || matched.Count > 0) anyViewFound = true;

        // NOTHING FOUND LEAVES filterSettings EMPTY and says why in findings,
        // so an answer with nothing in it reads as empty rather than as a
        // sentence - the same rule for a missing view, a view with no filter
        // and a view that cannot carry one.
        if (matched.Count == 0)
        {
            // VERSION 6 (D-64): never "no view has a filter" past views that
            // were not read.
            readNotes.Add(everyView
                ? (skippedViews == 0 ? "No view in this model has a filter on it."
                    : string.Format("No view read has a filter on it - and {0} view(s) were passed over because "
                        + "Revit would not give their filter list, so whether they carry one is not known.",
                        skippedViews))
                : string.Format("No view or view template called '{0}' - type it as the Project Browser shows it, "
                    + "or as 'FloorPlan: {0}'. Nothing was read for it.{1}", name, !readBothWays.Contains(name) ? ""
                        : " It was tried as one name and as " + name.Split(',').Count(p => p.Trim().Length > 0)
                            + " names cut at the commas, and no view or view template answers to either."));
            continue;
        }

        foreach (var eachView in matched)
        {
            var what = eachView.IsTemplate ? "View template" : "View";
            // A VIEW THAT TAKES NO OVERRIDE AT ALL (version 3) is said to be
            // one - "0 filters" on a schedule is true and useless.
            var overridesAllowed = true;
            try { overridesAllowed = eachView.AreGraphicsOverridesAllowed(); } catch { }
            if (!overridesAllowed)
            {
                readNotes.Add(string.Format("{2} '{0}' ({1}) does not accept graphic overrides at all, so no filter "
                    + "can apply there - not the same as a view with no filters.", eachView.Name, eachView.ViewType, what));
                continue;
            }

            ICollection<ElementId> onView = null;
            try { onView = eachView.GetFilters(); }
            catch (Exception ex)
            {
                readNotes.Add(string.Format("{3} '{0}' ({1}) cannot carry filters: {2}",
                    eachView.Name, eachView.ViewType, ex.Message, what));
                continue;
            }

            if (onView.Count == 0)
            {
                readNotes.Add(string.Format("{2} '{0}' ({1}) carries no filters.", eachView.Name, eachView.ViewType, what));
                continue;
            }

            // THE PRIORITY ORDER (version 3), where the release can give it.
            var ordered = new List<ElementId>();
            var orderKnown = false;
            try
            {
                var inOrder = getOrdered == null ? null : getOrdered.Invoke(eachView, null) as IEnumerable<ElementId>;
                if (inOrder != null) { ordered.AddRange(inOrder); orderKnown = true; }
            }
            catch (Exception) { ordered.Clear(); orderKnown = false; }
            if (!orderKnown) ordered.AddRange(onView);

            // VERSION 5: the narrowing, keeping each filter's place number.
            var places = new Dictionary<ElementId, int>();
            for (var at = 0; at < ordered.Count; at++) places[ordered[at]] = at + 1;
            var shown = ordered.Where(fid => kept(doc.GetElement(fid) as FilterElement)).ToList();
            var brief = detailWord == "brief" || (detailWord == "auto" && shown.Count > FullUpTo);

            // VERSION 10: why this view's catches are not counted, or empty. Asked
            // again before each count, so a slow view stops the ones after it.
            Func<string> whyNotCounted = () =>
            {
                if (eachView.IsTemplate) return "catches not counted - a template draws nothing";
                if (everyView && brief) return "catches not counted (brief)";
                if (unchecked(Environment.TickCount - countingSince) < CountingMs) return "";
                if (!uncountedForTime.Contains(eachView.Name)) uncountedForTime.Add(eachView.Name);
                return "catches not counted, time";
            };

            var head = string.Format("{5} '{0}' ({1}): {2} filter(s){4}, {3}. Where two filters set the same thing "
                + "on the same element, the one HIGHER in this list wins. {6}",
                eachView.Name, eachView.ViewType, onView.Count,
                orderKnown ? "in the order Visibility/Graphics lists them"
                    : "in the order Revit returns them - this release cannot give the dialog's order",
                narrowing.Count == 0 ? "" : string.Format(" - showing the {0}{1}, each with its place in the whole list",
                    shown.Count, narrowText), what,
                eachView.IsTemplate
                    ? "A template draws nothing itself, so what each filter catches is read on a view that follows it."
                    : everyView && brief ? "What each filter catches is not counted for every view in brief - name the view for it."
                    : "'catches' counts host elements this view draws - a filter also acts on linked models drawn By "
                        + "Host View, which are not counted.");
            if (brief)
                head += string.Format(" Each filter in ONE SHORT LINE ({0}) - ask with detail full for its lines, "
                    + "patterns and colours.", detailWord == "brief" ? "detail brief" : "more than " + FullUpTo);

            // VERSION 7: whether the views that follow this template take its
            // filters, and how many follow it.
            if (eachView.IsTemplate)
            {
                int following;
                followers.TryGetValue(eachView.Id, out following);
                head += string.Format(" {0} view(s) follow it.", following);
                try
                {
                    if (new HashSet<ElementId>(eachView.GetNonControlledTemplateParameterIds())
                        .Contains(new ElementId(BuiltInParameter.VIS_GRAPHICS_FILTERS)))
                        head += " Its V/G Overrides Filters box is UNTICKED, so a view that follows it keeps its own "
                            + "filters and none of these reach it.";
                }
                catch (Exception thrown)
                {
                    head += " Whether it controls the filters of the views that follow it could not be read - Revit "
                        + "says: " + (thrown.InnerException ?? thrown).Message;
                }
            }

            // A TEMPLATE THAT OWNS THE FILTERS is what makes a filter change
            // "not stick", so it is said once, at the top of the view.
            try
            {
                if (!eachView.IsTemplate && eachView.ViewTemplateId != ElementId.InvalidElementId)
                {
                    // VERSION 5 (row 5b-1854): the include list is read FROM
                    // THE TEMPLATE. Revit's reference says it is the parameters
                    // "not marked as included when this view is used as a
                    // template" - a property of the template. Version 4 read it
                    // off the view, whose own list means nothing here, so the
                    // verdict could be wrong either way.
                    var template = doc.GetElement(eachView.ViewTemplateId);
                    var templateView = template as View;
                    if (templateView == null) throw new InvalidOperationException("its view template could not be found");
                    var own = new HashSet<ElementId>(templateView.GetNonControlledTemplateParameterIds());
                    if (!own.Contains(new ElementId(BuiltInParameter.VIS_GRAPHICS_FILTERS)))
                    {
                        head += string.Format(" Its view template '{0}' controls these - a change made "
                            + "on the view itself does not stick.", template == null ? "?" : template.Name);
                        // THE TEMPLATE-OWNED VERDICT (version 3).
                        templateOwned = true;
                        findings.Add(string.Format("The view template '{0}' owns the filters on '{1}'. Anything "
                            + "changed there is discarded when the template reasserts - change it ON THE TEMPLATE.",
                            template == null ? "?" : template.Name, eachView.Name));
                    }
                }
            }
            catch (Exception thrown)
            {
                findings.Add(string.Format("Whether the view template of '{0}' controls its filters could not be "
                    + "read - Revit says: {1}", eachView.Name, (thrown.InnerException ?? thrown).Message));
            }

            if (getEnabled == null) head += " Revit 2020 has no Enable Filter tick; every filter here is in effect.";
            blocks.Add(head);

            HashSet<ElementId> drawnHere = null;
            var position = 0;
            foreach (var id in shown)
            {
                position = places[id];
                var filter = doc.GetElement(id) as FilterElement;
                var label = filter == null ? "filter " + id : filter.Name;
                try
                {
                    var s = eachView.GetFilterOverrides(id);
                    var parts = new List<string>();

                    if (getEnabled != null)
                    {
                        try
                        {
                            var enabled = (bool)getEnabled.Invoke(eachView, new object[] { id });
                            parts.Add("Enable Filter " + (enabled ? "ON" : "OFF"));
                            // DO-NOTHING 1 (version 3): listed, greyed, doing nothing.
                            if (!enabled)
                            {
                                if (!disabled.Contains(id)) disabled.Add(id);
                                findings.Add(string.Format("'{0}' is APPLIED BUT SWITCHED OFF on '{1}'. It is in the "
                                    + "list and it does nothing.", label, eachView.Name));
                            }
                        }
                        catch { parts.Add("Enable Filter could not be read"); }
                    }
                    var visible = eachView.GetFilterVisibility(id);
                    parts.Add("Visibility " + (visible ? "ON" : "OFF (what it matches is HIDDEN)"));
                    // DO-NOTHING 2 (version 3): it HIDES rather than colours.
                    if (!visible)
                    {
                        if (!hidden.Contains(id)) hidden.Add(id);
                        findings.Add(string.Format("'{0}' has its VISIBILITY off on '{1}', so everything it matches "
                            + "is hidden there rather than coloured.", label, eachView.Name));
                    }
                    // DO-NOTHING 3 (version 3): an EMPTY override. VERSION 8
                    // (issue #2160): only while Visibility is on - one that is
                    // off hides what it matches, so it does something.
                    var emptyOverride = visible && s != null && isBlank(s);
                    if (emptyOverride)
                    {
                        if (!blankOverride.Contains(id)) blankOverride.Add(id);
                        findings.Add(string.Format("'{0}' has an EMPTY override on '{1}' - nothing is set on it. Adding "
                            + "a filter without setting one leaves exactly this, and it looks identical to having no "
                            + "filter.", label, eachView.Name));
                    }
                    parts.Add("Projection/Surface Lines: " + lines(patternName(s.ProjectionLinePatternId),
                        rgb(s.ProjectionLineColor), s.ProjectionLineWeight));
                    parts.Add("Surface Patterns: foreground " + fill(patternName(s.SurfaceForegroundPatternId),
                        rgb(s.SurfaceForegroundPatternColor), s.IsSurfaceForegroundPatternVisible)
                        + " / background " + fill(patternName(s.SurfaceBackgroundPatternId),
                        rgb(s.SurfaceBackgroundPatternColor), s.IsSurfaceBackgroundPatternVisible));
                    parts.Add("Transparency " + s.Transparency);
                    parts.Add("Cut Lines: " + lines(patternName(s.CutLinePatternId), rgb(s.CutLineColor),
                        s.CutLineWeight));
                    parts.Add("Cut Patterns: foreground " + fill(patternName(s.CutForegroundPatternId),
                        rgb(s.CutForegroundPatternColor), s.IsCutForegroundPatternVisible)
                        + " / background " + fill(patternName(s.CutBackgroundPatternId),
                        rgb(s.CutBackgroundPatternColor), s.IsCutBackgroundPatternVisible));
                    parts.Add("Halftone " + (s.Halftone ? "ON" : "off"));
                    if (s.DetailLevel != blank.DetailLevel) parts.Add("Detail level " + s.DetailLevel);

                    // WHETHER THE CUT COLUMNS MEAN ANYTHING HERE - Revit greys them
                    // out when none of the filter's categories can be cut.
                    var categoryIds = new List<ElementId>();
                    var asRule = filter as ParameterFilterElement;
                    var asSet = filter as SelectionFilterElement;
                    if (asRule != null) categoryIds.AddRange(asRule.GetCategories());

                    // ITS CATEGORIES, ITS RULE AND WHAT IT CATCHES HERE (version 3).
                    if (asRule != null)
                    {
                        parts.Insert(0, string.Format("categories ({0}): {1}", categoryIds.Count,
                            categoryIds.Count == 0 ? "none" : categoryNamesOf(categoryIds)));
                        ElementFilter held = null;
                        try { held = asRule.GetElementFilter(); }
                        catch (Exception) { held = null; }
                        ruleCategories = categoryIds;
                        parts.Insert(1, "rule: " + (held == null ? "none - every element of its categories" : ruleSetOf(held)));
                        try
                        {
                            if (categoryIds.Count == 0) parts.Insert(2, "catches 0 - it has no categories");
                            else if (whyNotCounted().Length > 0) parts.Insert(2, whyNotCounted());
                            else
                            {
                                var caught = new FilteredElementCollector(doc, eachView.Id)
                                    .WherePasses(new ElementMulticategoryFilter(categoryIds))
                                    .WhereElementIsNotElementType();
                                if (held != null) caught = caught.WherePasses(held);
                                parts.Insert(2, "catches " + caught.GetElementCount() + " host element(s) drawn here");
                            }
                        }
                        catch (Exception ex) { parts.Insert(2, "catches could not be counted: " + ex.Message); }

                        // DO-NOTHING 4 (version 3): every category switched off here.
                        if (categoryIds.Count > 0)
                        {
                            var anyDrawn = false;
                            foreach (var categoryId in categoryIds)
                            {
                                var categoryHidden = false;
                                try { categoryHidden = eachView.GetCategoryHidden(categoryId); } catch { }
                                if (!categoryHidden) { anyDrawn = true; break; }
                            }
                            if (!anyDrawn)
                            {
                                if (!nothingToActOn.Contains(id)) nothingToActOn.Add(id);
                                findings.Add(string.Format("'{0}' has every one of its categories switched off in '{1}', "
                                    + "so it has nothing to act on. The rule is fine; the category visibility is what is "
                                    + "hiding the result.", label, eachView.Name));
                            }
                        }
                    }
                    else if (asSet != null)
                    {
                        var members = asSet.GetElementIds();
                        // What the view draws is read once, and used after that.
                        var notCounted = drawnHere == null ? whyNotCounted() : "";
                        if (drawnHere == null && notCounted.Length == 0)
                        {
                            drawnHere = new HashSet<ElementId>();
                            try { foreach (var drawnId in new FilteredElementCollector(doc, eachView.Id).ToElementIds()) drawnHere.Add(drawnId); }
                            catch (Exception) { }
                        }
                        parts.Insert(0, notCounted.Length > 0
                            ? string.Format("a saved set of {0} element(s); {1}", members.Count, notCounted)
                            : string.Format("a saved set of {0} element(s); catches {1} host element(s) drawn here",
                                members.Count, members.Count(member => drawnHere.Contains(member))));
                        // Its members' own categories, for the cut line below.
                        foreach (var memberId in members)
                        {
                            var member = doc.GetElement(memberId);
                            if (member != null && member.Category != null && !categoryIds.Contains(member.Category.Id))
                                categoryIds.Add(member.Category.Id);
                        }
                    }
                    var cuttable = new List<string>();
                    var notCuttable = new List<string>();
                    foreach (var categoryId in categoryIds)
                    {
                        Category category = null;
                        try { category = Category.GetCategory(doc, categoryId); } catch { category = null; }
                        if (category == null) continue;
                        if (category.IsCuttable) cuttable.Add(category.Name); else notCuttable.Add(category.Name);
                    }
                    parts.Add(cuttable.Count == 0
                        ? "cut not applicable - none of " + (notCuttable.Count == 0 ? "its categories"
                            : string.Join(", ", notCuttable)) + " can be cut, so the Cut columns are greyed out"
                        : "cut applies to " + string.Join(", ", cuttable)
                            + (notCuttable.Count == 0 ? "" : "; not to " + string.Join(", ", notCuttable)));

                    if (brief)
                    {
                        // VERSION 5: the short line - on or off, what it takes, what it catches.
                        var shortParts = new List<string>();
                        foreach (var part in parts)
                        {
                            if (part.StartsWith("Enable Filter") || part.StartsWith("Visibility")
                                || part.StartsWith("catches") || part.StartsWith("a saved set"))
                                shortParts.Add(part);
                            else if (part.StartsWith("categories ("))
                                shortParts.Add(part.Length <= 90 ? part
                                    : "categories (" + categoryIds.Count + ")");
                        }
                        if (emptyOverride) shortParts.Add("EMPTY override");
                        parts = shortParts;
                    }
                    blocks.Add("  " + position + ". '" + label + "' - " + string.Join("; ", parts) + ".");
                }
                catch (Exception ex)
                {
                    blocks.Add(string.Format("  {0}. '{1}' - could not be read: {2}", position, label, ex.Message));
                }
            }
        }
    }

    // VERSION 11 (row 5b-2815): every view, not in brief, is the slow way to ask, and
    // the quick way is said once.
    if (asked.Contains("*") && detailWord != "brief")
        readNotes.Add("Every view was read. detail=brief leaves out the count of what each filter catches in each view, "
            + "which is what takes the time, and answers in about a second.");
    if (uncountedForTime.Count > 0)
        readNotes.Add(string.Format("What each filter catches was not counted, or not all of it, on {0} view(s) - counting "
            + "stopped after {1} seconds: {2}{3}. Name one of them to have it counted. Everything else was read.",
            uncountedForTime.Count, CountingMs / 1000, string.Join(", ", uncountedForTime.Take(8)),
            uncountedForTime.Count > 8 ? " and " + (uncountedForTime.Count - 8) + " more" : ""));

    // VERSION 9 (issue #2170): views were named and not one was found, so nothing
    // was answered. The project-wide list goes too: beside this it read as the
    // answer, and the outcome said ANSWERED.
    if (!anyViewFound)
    {
        refused = string.Join(" ", readNotes) + " NO VIEW WAS READ. Leave the view out for the filters of the "
            + "whole project.";
        findings.Clear();
        unusedFilters.Clear();
    }
    findings.InsertRange(0, readNotes);
    filterSettings = string.Join("\n", blocks);
}
