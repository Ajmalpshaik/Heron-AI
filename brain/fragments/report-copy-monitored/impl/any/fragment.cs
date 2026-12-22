// NOT STANDALONE. Assumes `doc`, `elements`, `onlyThese` and `linkName` are in
// scope; leaves `monitored`, `monitoredCount`, `notMonitored`, `looked`,
// `unread`, `monitoredIds` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// WHAT IS COPY-MONITORED, AND FROM WHICH LINK. Collaborate > Copy/Monitor ties
// an element here to one in a linked model, or to another in this model, and
// nothing in Revit lists them. Each element is asked itself
// (IsMonitoringLinkElement, then GetMonitoredLinkElementIds, which gives the
// link PLACEMENT; IsMonitoringLocalElement and GetMonitoredLocalElementIds for
// one in this model).
//
// REVIT DOES NOT SAY WHICH ELEMENT IN THE LINK IS WATCHED, or whether the two
// still agree. The answer says so rather than looking as if it knew: that is
// Coordination Review's, and for levels and grids REPORT_LEVEL_ELEVATIONS
// measures them.
//
// THE WHOLE MODEL unless `onlyThese` is asked for - a stray selection must not
// turn "nothing is monitored" into an answer about one wall. Then every element
// handed in is named as monitored or as not. For the whole model the levels and
// grids that are NOT monitored are named, because those are the ones a team
// expects to be, and everything else is only counted.
//
// AN ELEMENT REVIT WOULD NOT ANSWER FOR is counted in `unread`, never called
// not monitored (D-52).

var monitoredIds = new List<ElementId>();
var monitoredCount = 0;
var notMonitored = new List<string>();
var looked = 0;
var unread = 0;
var monitored = "";
var findings = new List<string>();

const int NamesShown = 20;
var wantedLink = (linkName ?? "").Trim();
var go = true;

var scope = new List<Element>();
if (doc.IsFamilyDocument)
{
    findings.Add("The document in front is a family. Copy/Monitor is in a project, so nothing was read.");
    go = false;
}
else if (onlyThese)
{
    if (elements != null) foreach (var element in elements) if (element != null && element.IsValidObject) scope.Add(element);
    if (scope.Count == 0)
    {
        findings.Add("Only the elements handed in were asked about, and there are none. Select them, or ask about the whole "
            + "model. Nothing was read.");
        go = false;
    }
}
else
    foreach (var element in new FilteredElementCollector(doc).WhereElementIsNotElementType()) scope.Add(element);

if (go)
{
    Func<Element, string> kindOf = e => e.Category == null ? "no category" : e.Category.Name;
    Func<Element, string> label = e =>
    {
        var name = "";
        try { name = e.Name ?? ""; }
        catch (Exception) { name = ""; }
        return (name == "" ? "(unnamed)" : name) + " (id " + e.Id + ")";
    };

    // Where it is watched from -> category -> the elements.
    var bySource = new SortedDictionary<string, SortedDictionary<string, List<string>>>(StringComparer.OrdinalIgnoreCase);
    Action<string, Element> put = (source, element) =>
    {
        SortedDictionary<string, List<string>> kinds;
        if (!bySource.TryGetValue(source, out kinds))
        {
            kinds = new SortedDictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            bySource[source] = kinds;
        }
        List<string> list;
        if (!kinds.TryGetValue(kindOf(element), out list))
        {
            list = new List<string>();
            kinds[kindOf(element)] = list;
        }
        list.Add(label(element));
    };

    var otherLinks = 0;
    foreach (var element in scope)
    {
        looked++;
        bool fromLink;
        bool fromHere;
        try
        {
            fromLink = element.IsMonitoringLinkElement();
            fromHere = element.IsMonitoringLocalElement();
        }
        catch (Exception) { unread++; continue; }

        if (!fromLink && !fromHere)
        {
            if (onlyThese || element is Level || element is Grid) notMonitored.Add(kindOf(element) + ": " + label(element));
            continue;
        }

        var sources = new List<string>();
        if (fromLink)
        {
            IList<ElementId> ids = null;
            try { ids = element.GetMonitoredLinkElementIds(); }
            catch (Exception) { ids = null; }
            if (ids == null || ids.Count == 0) sources.Add("a link Revit did not name");
            else
                foreach (var id in ids)
                {
                    var placement = doc.GetElement(id) as RevitLinkInstance;
                    var source = placement == null ? "a link placement no longer in this model" : "link " + placement.Name;
                    if (!sources.Contains(source)) sources.Add(source);
                }
        }
        if (fromHere)
        {
            IList<ElementId> ids = null;
            try { ids = element.GetMonitoredLocalElementIds(); }
            catch (Exception) { ids = null; }
            sources.Add(ids == null || ids.Count == 0 ? "this model"
                : "this model, element " + string.Join(", ", ids.Select(id => id.ToString()).ToArray()));
        }

        if (wantedLink != "")
        {
            sources = sources.Where(s => s.StartsWith("link " + wantedLink, StringComparison.OrdinalIgnoreCase)).ToList();
            if (sources.Count == 0) { otherLinks++; continue; }
        }
        foreach (var source in sources) put(source.StartsWith("this model") ? "this model" : source, element);
        monitoredIds.Add(element.Id);
        monitoredCount++;
    }

    var lines = new List<string>();
    foreach (var source in bySource)
    {
        var parts = new List<string>();
        foreach (var kind in source.Value)
            parts.Add(kind.Value.Count + " " + kind.Key + ": " + string.Join(", ", kind.Value.Take(NamesShown).ToArray())
                + (kind.Value.Count > NamesShown ? " and " + (kind.Value.Count - NamesShown) + " more" : ""));
        lines.Add("FROM " + source.Key + " - " + string.Join("; ", parts.ToArray()));
    }
    monitored = string.Join("\n", lines.ToArray());

    var where = onlyThese ? "Of the " + looked + " element(s) handed in, " : "In this model ";
    findings.Add(where + monitoredCount + (onlyThese ? " " : " element(s) ") + (monitoredCount == 1 ? "is" : "are") + " copy-monitored"
        + (wantedLink == "" ? "" : " from a link named '" + wantedLink + "'") + "."
        + (otherLinks > 0 ? " " + otherLinks + " more are monitored from somewhere else." : ""));
    if (monitoredCount > 0)
        findings.Add("Revit names the link and not the element in it, and this does not say whether the two still agree - "
            + "Coordination Review does, and REPORT_LEVEL_ELEVATIONS measures levels and grids against their link.");
    if (notMonitored.Count > 0)
        findings.Add((onlyThese ? "NOT monitored: " : "Levels and grids NOT monitored: ")
            + string.Join(", ", notMonitored.Take(NamesShown).ToArray())
            + (notMonitored.Count > NamesShown ? " and " + (notMonitored.Count - NamesShown) + " more" : "") + ".");
    if (unread > 0)
        findings.Add(unread + " element(s) would not say, so they are counted neither as monitored nor as not.");
}
