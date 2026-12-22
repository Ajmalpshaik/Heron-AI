// NOT STANDALONE. Assumes `doc`, `views`, `linkName`, `display`, `linkedView`,
// `placement` and `customSettings` are in scope; leaves `viewsSet`, `changed`,
// `alreadySo`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Every view, one undo.
//
// THE REVIT LINKS TAB OF VISIBILITY/GRAPHICS. Each linked file has a row there
// that says By Host View, By Linked View or Custom, and each placement of a
// file placed more than once has a row of its own under it. The file's row is
// written unless a placement is named.
//
// A PLACEMENT'S OWN ROW WINS OVER THE FILE'S. GetLinkOverrides gives null for a
// placement with no settings of its own, so a placement that HAS some is named
// in `findings` after the file's row is written: that copy will not follow.
//
// A VIEW TEMPLATE THAT HOLDS THE LINKS WINS OVER THE VIEW. It is asked first
// (V/G Overrides RVT Links among the template's own included settings) and such
// a view is refused, naming the template. A template named as the view itself
// is written, and every view following it is counted in the answer.
//
// REVIT 2024 takes By Host View and By Linked View from code and refuses
// Custom; Revit 2025 opened Custom and its settings. So on 2024 Custom is
// refused here in words, before anything is written.
//
// ONLY WHAT READS BACK COUNTS.
//
// NOT SEEN IN REVIT: whether Revit itself refuses a linked view of another kind
// than the host view (a section in a plan). Its dialog offers views of one
// kind only, so another kind is refused here before Revit is asked.

var viewsSet = 0;
var changed = new List<string>();
var alreadySo = new List<string>();
var refused = new List<string>();
var findings = new List<string>();

var askedLink = (linkName ?? "").Trim();
var askedDisplay = (display ?? "").Trim().ToLowerInvariant();
var askedView = (linkedView ?? "").Trim();
var askedPlacement = (placement ?? "").Trim();
var askedCustom = (customSettings ?? "").Trim();
var go = true;

Action<string> stop = why => { refused.Add(why + " NOTHING WAS CHANGED."); go = false; };

// ---- What was asked -----------------------------------------------------------

var mode = "";
if (askedDisplay == "by host view" || askedDisplay == "host view" || askedDisplay == "host") mode = "host";
else if (askedDisplay == "by linked view" || askedDisplay == "linked view" || askedDisplay == "linked"
    || askedDisplay == "by link view") mode = "linked";
else if (askedDisplay == "custom") mode = "custom";
else if (askedDisplay == "reset") mode = "reset";
else stop("'" + (display ?? "") + "' is not a way Revit shows a link. Say \"by host view\", \"by linked view\", "
    + "\"custom\" or \"reset\".");

if (go && (views == null || views.Count == 0))
    stop("No view was named, so there is no Visibility/Graphics to change.");
if (go && askedLink.Length == 0)
    stop("No link was named. Give the linked file's name, or the start of it.");
if (go && mode == "linked" && askedView.Length == 0)
    stop("By Linked View needs one of the link's own views. Name it as the linked model's Project Browser shows it.");
if (go && mode != "custom" && askedCustom.Length > 0)
    stop("Settings were given (" + askedCustom + ") but they belong to Custom only. Ask for \"custom\", or leave "
        + "them out.");
if (go && (mode == "host" || mode == "reset") && askedView.Length > 0)
    stop("A linked view was named (" + askedView + ") but \"" + askedDisplay + "\" uses none. Ask for \"by linked "
        + "view\", or leave it out.");
#if REVIT2024
if (go && mode == "custom")
    stop("Revit 2024 does not let a tool set a link to Custom - Revit 2025 and later do. In this Revit it is set by "
        + "hand: Visibility/Graphics, Revit Links tab, the link's Display Settings.");
#else
if (go && mode == "custom" && askedCustom.Length == 0)
    stop("Custom was asked for with no setting to change, which would look the same as before. Name at least one - "
        + "\"detail level = fine\", \"phase = Existing\", \"nested links = linked view\".");
#endif

// ---- Which link ---------------------------------------------------------------

RevitLinkType linkType = null;
RevitLinkInstance oneCopy = null;
var copies = new List<RevitLinkInstance>();
Document linkDoc = null;

if (go)
{
    var types = new List<RevitLinkType>();
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(RevitLinkType)))
    {
        var candidate = element as RevitLinkType;
        if (candidate != null && !candidate.IsNestedLink) types.Add(candidate);
    }
    Func<string, string> bare = name =>
        name.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 4) : name;

    var hits = types.Where(t => string.Equals(bare(t.Name), bare(askedLink), StringComparison.OrdinalIgnoreCase)).ToList();
    if (hits.Count == 0)
        hits = types.Where(t => t.Name.StartsWith(askedLink, StringComparison.OrdinalIgnoreCase)).ToList();

    if (types.Count == 0) stop("This model has no Revit links.");
    else if (hits.Count != 1)
        stop((hits.Count == 0 ? "No linked file is called '" + askedLink + "'."
                              : hits.Count + " linked files match '" + askedLink + "' and only one can be meant.")
            + " The links here: " + string.Join(", ", types.Select(t => t.Name).OrderBy(n => n).ToArray()) + ".");
    else linkType = hits[0];
}

if (go)
{
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance)))
    {
        var copy = element as RevitLinkInstance;
        if (copy == null || copy.GetTypeId() != linkType.Id) continue;
        copies.Add(copy);
        if (linkDoc == null)
        {
            try { linkDoc = copy.GetLinkDocument(); }
            catch (Exception) { linkDoc = null; }
        }
    }

    if (askedPlacement.Length > 0)
    {
        // A placement's name is "Arch.rvt : 2 : location Block A" - its number,
        // its location's name, the whole name or its element id all say which.
        Func<RevitLinkInstance, bool> isAsked = copy =>
        {
            if (copy.Id.ToString() == askedPlacement) return true;
            var name = copy.Name ?? "";
            if (string.Equals(name, askedPlacement, StringComparison.OrdinalIgnoreCase)) return true;
            foreach (var part in name.Split(':'))
            {
                var piece = part.Trim();
                if (string.Equals(piece, askedPlacement, StringComparison.OrdinalIgnoreCase)
                    || piece.EndsWith(" " + askedPlacement, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        };
        var named = copies.Where(isAsked).ToList();
        if (named.Count == 1) oneCopy = named[0];
        else
            stop((named.Count == 0 ? "No placement of " + linkType.Name + " is called '" + askedPlacement + "'."
                                   : named.Count + " placements of " + linkType.Name + " match '" + askedPlacement + "'.")
                + " Its placements: " + (copies.Count == 0 ? "none"
                    : string.Join(", ", copies.Select(c => "'" + c.Name + "' (id " + c.Id + ")").ToArray())) + ".");
    }
}

// ---- The linked view, and the settings Custom carries --------------------------

var linkedViews = new List<View>();
if (go && askedView.Length > 0)
{
    if (linkDoc == null)
        stop(linkType.Name + " is not loaded, so its views cannot be read. Reload the link, then ask again.");
    else
    {
        foreach (var element in new FilteredElementCollector(linkDoc).OfClass(typeof(View)))
        {
            var candidate = element as View;
            if (candidate == null || candidate.IsTemplate || candidate is ViewSheet || candidate is ViewSchedule) continue;
            if (string.Equals(candidate.Name, askedView, StringComparison.OrdinalIgnoreCase)) linkedViews.Add(candidate);
        }
        if (linkedViews.Count == 0)
            stop("The linked model " + linkType.Name + " has no view called '" + askedView + "'.");
    }
}

var wantedSettings = new List<KeyValuePair<string, string>>();
#if !REVIT2024
var known = new[] { "detail level", "discipline", "phase", "phase filter", "view range", "object styles",
    "nested links", "colour fill", "filters" };
Func<string, bool> saysHost = v => v == "by host view" || v == "host view" || v == "host";
Func<string, bool> saysLinked = v => v == "by linked view" || v == "linked view" || v == "linked";
if (go && mode == "custom")
{
    foreach (var row in askedCustom.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
    {
        if (row.Trim().Length == 0) continue;
        var at = row.IndexOf('=');
        var key = at < 0 ? row.Trim().ToLowerInvariant() : row.Substring(0, at).Trim().ToLowerInvariant();
        var value = at < 0 ? "" : row.Substring(at + 1).Trim();
        if (key == "color fill") key = "colour fill";
        if (key == "view filters") key = "filters";
        if (!known.Contains(key) || value.Length == 0)
        {
            stop("'" + row.Trim() + "' is not a setting this can write. Give them as \"name = value; name = value\", from: "
                + string.Join(", ", known) + ".");
            break;
        }
        wantedSettings.Add(new KeyValuePair<string, string>(key, value));
    }
    if (go && askedView.Length == 0 && wantedSettings.Any(w => saysLinked(w.Value.ToLowerInvariant())))
        stop("A setting follows the linked view, so a linked view has to be named with it.");
    if (go && linkDoc == null && wantedSettings.Any(w => w.Key == "phase" || w.Key == "phase filter"))
        stop(linkType.Name + " is not loaded, so its phases cannot be read. Reload the link, then ask again.");
}

// Writes one custom setting, or says why not.
Func<RevitLinkGraphicsSettings, string, string, string> writeOne = (settings, key, value) =>
{
    var said = value.ToLowerInvariant();
    var follows = saysHost(said) ? LinkVisibility.ByHostView
        : saysLinked(said) ? LinkVisibility.ByLinkView : LinkVisibility.Custom;

    if (key == "view range" || key == "object styles" || key == "nested links" || key == "colour fill" || key == "filters")
    {
        if (follows == LinkVisibility.Custom && key != "filters")
            return "'" + key + "' can be \"host view\" or \"linked view\", not '" + value + "'";
        if (follows == LinkVisibility.Custom && said != "custom")
            return "'filters' can be \"host view\", \"linked view\" or \"custom\", not '" + value + "'";
        if (key == "view range") settings.ViewRange = follows;
        else if (key == "object styles") settings.ObjectStyles = follows;
        else if (key == "nested links") settings.NestedLinks = follows;
        else if (key == "colour fill") settings.ColorFill = follows;
        else settings.ViewFilterType = follows;
        return "";
    }
    if (key == "detail level")
    {
        if (follows != LinkVisibility.Custom)
        {
            settings.SetViewDetailLevel(follows, ViewDetailLevel.Undefined);
            return "";
        }
        ViewDetailLevel level;
        if (said == "coarse") level = ViewDetailLevel.Coarse;
        else if (said == "medium") level = ViewDetailLevel.Medium;
        else if (said == "fine") level = ViewDetailLevel.Fine;
        else return "'detail level' can be coarse, medium, fine, \"host view\" or \"linked view\", not '" + value + "'";
        settings.SetViewDetailLevel(LinkVisibility.Custom, level);
        return "";
    }
    if (key == "discipline")
    {
        if (follows != LinkVisibility.Custom)
        {
            settings.SetDiscipline(follows, ViewDiscipline.Architectural);
            return "";
        }
        var names = Enum.GetNames(typeof(ViewDiscipline));
        var name = names.FirstOrDefault(n => string.Equals(n, value, StringComparison.OrdinalIgnoreCase));
        if (name == null) return "'discipline' can be " + string.Join(", ", names) + ", not '" + value + "'";
        settings.SetDiscipline(LinkVisibility.Custom, (ViewDiscipline)Enum.Parse(typeof(ViewDiscipline), name));
        return "";
    }

    // phase, phase filter - by the LINK's own names.
    var wanted = ElementId.InvalidElementId;
    if (follows == LinkVisibility.Custom)
    {
        var kind = key == "phase" ? typeof(Phase) : typeof(PhaseFilter);
        var all = new FilteredElementCollector(linkDoc).OfClass(kind).ToList();
        var hit = all.FirstOrDefault(e => string.Equals(e.Name, value, StringComparison.OrdinalIgnoreCase));
        if (hit == null && !(key == "phase filter" && said == "none"))
            return "the linked model has no " + key + " called '" + value + "' - it has: "
                + string.Join(", ", all.Select(e => e.Name).ToArray());
        if (hit != null) wanted = hit.Id;
    }
    if (key == "phase") settings.SetPhase(follows, wanted);
    else settings.SetPhaseFilter(follows, wanted);
    return "";
};
#endif

// Revit's own dialog offers a view only another view of the same kind.
Func<ViewType, string> kindOf = t =>
    t == ViewType.FloorPlan || t == ViewType.EngineeringPlan || t == ViewType.AreaPlan || t == ViewType.CeilingPlan ? "plan"
    : t == ViewType.Section || t == ViewType.Elevation || t == ViewType.Detail ? "section"
    : t == ViewType.ThreeD ? "3D" : t.ToString();

Func<RevitLinkGraphicsSettings, string> words = settings =>
{
    if (settings == null) return "no setting of its own";
    if (settings.LinkVisibilityType == LinkVisibility.ByHostView) return "By Host View";
    var name = "";
    if (linkDoc != null && settings.LinkedViewId != null && settings.LinkedViewId != ElementId.InvalidElementId)
    {
        var shown = linkDoc.GetElement(settings.LinkedViewId) as View;
        if (shown != null) name = " '" + shown.Name + "'";
    }
    return settings.LinkVisibilityType == LinkVisibility.ByLinkView ? "By Linked View" + name
        : "Custom" + (name == "" ? "" : ", linked view" + name);
};

// ---- Each view ----------------------------------------------------------------

if (go)
{
    var targetId = oneCopy != null ? oneCopy.Id : linkType.Id;
    var targetName = oneCopy != null ? "placement '" + oneCopy.Name + "'" : linkType.Name;
    var linksSetting = new ElementId(BuiltInParameter.VIS_GRAPHICS_RVT_LINKS);
    var done = new HashSet<ElementId>();

    foreach (var view in views)
    {
        if (view == null || !view.IsValidObject || !done.Add(view.Id)) continue;
        var label = "'" + view.Name + "'" + (view.IsTemplate ? " (view template)" : "");

        var takes = false;
        try { takes = view.AreGraphicsOverridesAllowed(); }
        catch (Exception) { takes = false; }
        if (!takes)
        {
            refused.Add(label + " (" + view.ViewType + ") has no Visibility/Graphics for links - left alone.");
            continue;
        }

        if (!view.IsTemplate && view.ViewTemplateId != ElementId.InvalidElementId)
        {
            var template = doc.GetElement(view.ViewTemplateId) as View;
            var holds = false;
            try
            {
                holds = template != null && template.GetTemplateParameterIds().Contains(linksSetting)
                    && !template.GetNonControlledTemplateParameterIds().Contains(linksSetting);
            }
            catch (Exception) { holds = true; }
            if (holds)
            {
                refused.Add(label + " follows the view template '" + (template == null ? "(unnamed)" : template.Name)
                    + "', which holds its Revit Links settings, so nothing set on the view would show. Name the template "
                    + "instead - every view on it changes - or take V/G Overrides RVT Links out of it. Left alone.");
                continue;
            }
        }

        // One linked view of the host view's kind, or a refusal.
        View borrowed = null;
        if (askedView.Length > 0)
        {
            var fits = linkedViews.Where(v => v.ViewType == view.ViewType).ToList();
            if (fits.Count == 0) fits = linkedViews.Where(v => kindOf(v.ViewType) == kindOf(view.ViewType)).ToList();
            if (fits.Count != 1)
            {
                refused.Add(label + " is a " + view.ViewType + " and the link's '" + askedView + "' is "
                    + string.Join(" and ", linkedViews.Select(v => v.ViewType.ToString()).ToArray())
                    + (fits.Count == 0 ? " - a linked view has to be of the same kind as the view that shows it."
                                       : " - more than one fits, so it does not say which.") + " Left alone.");
                continue;
            }
            borrowed = fits[0];
        }

        RevitLinkGraphicsSettings before = null;
        try { before = view.GetLinkOverrides(targetId); }
        catch (Exception ex)
        {
            refused.Add(label + ": Revit would not give its settings for " + targetName + " - " + ex.Message
                + " Left alone.");
            continue;
        }
        var beforeWords = words(before);

        var wantedType = mode == "host" ? LinkVisibility.ByHostView
            : mode == "linked" ? LinkVisibility.ByLinkView : LinkVisibility.Custom;
        var isSo = mode == "reset"
            ? (oneCopy != null ? before == null : before == null || before.LinkVisibilityType == LinkVisibility.ByHostView)
            : mode == "host" ? before != null && before.LinkVisibilityType == wantedType
            : mode == "linked" ? before != null && before.LinkVisibilityType == wantedType && before.LinkedViewId == borrowed.Id
            : false;
        if (isSo)
        {
            alreadySo.Add(label + ": " + targetName + " is already " + beforeWords);
            continue;
        }

        try
        {
            if (mode == "reset") view.RemoveLinkOverrides(targetId);
            else
            {
                // A link already Custom keeps the settings nobody asked to change.
                var keep = mode == "custom" && before != null && before.LinkVisibilityType == LinkVisibility.Custom;
                var settings = keep ? before : new RevitLinkGraphicsSettings();
                if (!keep) settings.LinkVisibilityType = wantedType;
                if (borrowed != null) settings.LinkedViewId = borrowed.Id;
#if !REVIT2024
                var wrong = "";
                foreach (var want in wantedSettings)
                {
                    wrong = writeOne(settings, want.Key, want.Value);
                    if (wrong != "") break;
                }
                if (wrong != "")
                {
                    refused.Add(label + ": " + wrong + ". Left alone.");
                    continue;
                }
#endif
                view.SetLinkOverrides(targetId, settings);
            }
        }
        catch (Exception ex)
        {
            refused.Add(label + ": Revit refused - " + ex.Message + " Left as it was.");
            continue;
        }

        // Only what the view holds NOW counts.
        RevitLinkGraphicsSettings after = null;
        try { after = view.GetLinkOverrides(targetId); }
        catch (Exception ex)
        {
            refused.Add(label + ": written, and Revit would not read it back - " + ex.Message + " LOOK AT IT.");
            continue;
        }
        var took = mode == "reset"
            ? after == null || (oneCopy == null && after.LinkVisibilityType == LinkVisibility.ByHostView)
            : after != null && after.LinkVisibilityType == wantedType
                && (borrowed == null || after.LinkedViewId == borrowed.Id);
        if (!took)
        {
            refused.Add(label + ": asked for " + askedDisplay + " and it reads back " + words(after) + ".");
            continue;
        }

        viewsSet++;
        var followers = 0;
        if (view.IsTemplate)
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
            {
                var follower = element as View;
                if (follower != null && !follower.IsTemplate && follower.ViewTemplateId == view.Id) followers++;
            }
        changed.Add(label + ": " + targetName + " was " + beforeWords + ", now " + words(after)
            + (wantedSettings.Count == 0 ? "" : " with "
                + string.Join(", ", wantedSettings.Select(w => w.Key + " " + w.Value).ToArray()))
            + (view.IsTemplate ? " - " + followers + " view(s) follow this template" : ""));

        // What would still keep the modeller from seeing it.
        if (oneCopy == null)
            foreach (var copy in copies)
            {
                RevitLinkGraphicsSettings own = null;
                try { own = view.GetLinkOverrides(copy.Id); }
                catch (Exception) { own = null; }
                if (own != null)
                    findings.Add(label + ": placement '" + copy.Name + "' has a setting of its own (" + words(own)
                        + "), which wins over the file's row, so that copy does not follow. Name the placement to change it.");
            }
        try
        {
            if (view.GetCategoryHidden(new ElementId(BuiltInCategory.OST_RvtLinks)))
                findings.Add(label + ": Revit links are switched off in this view, so the link does not show at all.");
        }
        catch (Exception) { }
    }

    findings.Insert(0, viewsSet + " view(s) changed for " + targetName + ", " + alreadySo.Count + " already so, "
        + refused.Count + " refused.");
}
