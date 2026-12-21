// NOT STANDALONE. Assumes `doc` and `typeName` are in scope; leaves
// `filledRegionTypes`, `typeCount`, `regionCount`, `refused` and `findings`
// behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// EVERY FILLED REGION TYPE of the document in front - a family or a project -
// with its foreground pattern (and whether that is the solid fill), its
// colour, its background pattern, whether it is a masking region, and how many
// filled regions use it. A filled region type has no category, which is why
// SELECT_TYPES cannot list it: it is found by its class.
//
// A TYPE NAMED THAT THE DOCUMENT DOES NOT HAVE IS REFUSED, WITH WHAT IT DOES
// HAVE, and nothing is picked for the modeller (D-54).

var findings = new List<string>();
var filledRegionTypes = "";
var typeCount = 0;
var regionCount = 0;
string refused = null;

{
    Func<Element, string> nameOf = delegate (Element e)
    {
        string n = "";
        try { n = e == null ? "" : (e.Name ?? ""); } catch { }
        return n;
    };
    Func<ElementId, string> patternSaid = delegate (ElementId id)
    {
        if (id == null || id == ElementId.InvalidElementId) return "none";
        var fp = doc.GetElement(id) as FillPatternElement;
        if (fp == null) return "a pattern this document cannot find";
        bool solid = false;
        try { solid = fp.GetFillPattern().IsSolidFill; } catch { }
        return "\"" + nameOf(fp) + "\"" + (solid ? " (solid fill)" : "");
    };

    var all = new FilteredElementCollector(doc).OfClass(typeof(FilledRegionType))
        .Cast<FilledRegionType>().OrderBy(t => nameOf(t), StringComparer.OrdinalIgnoreCase).ToList();
    var regions = new FilteredElementCollector(doc).OfClass(typeof(FilledRegion)).ToList();
    regionCount = regions.Count;

    var asked = (typeName ?? "").Trim();
    var wantAll = asked.Length == 0 || string.Equals(asked, "all", StringComparison.OrdinalIgnoreCase);
    var chosen = wantAll ? all
        : all.Where(t => string.Equals(nameOf(t), asked, StringComparison.OrdinalIgnoreCase)).ToList();

    if (!wantAll && chosen.Count == 0)
    {
        refused = string.Format("No filled region type is called \"{0}\" in {1}. It holds: {2}. NOTHING was changed",
            asked, doc.Title, all.Count == 0 ? "none"
                : string.Join(", ", all.Take(20).Select(t => "\"" + nameOf(t) + "\"")));
        findings.Add(refused);
    }
    else
    {
        var lines = new List<string>();
        foreach (var type in chosen)
        {
            string colour = "colour not set";
            try
            {
                var c = type.ForegroundPatternColor;
                if (c != null && c.IsValid) colour = "RGB " + c.Red + "-" + c.Green + "-" + c.Blue;
            }
            catch { }
            int uses = 0;
            foreach (var region in regions)
                if (region.GetTypeId() == type.Id) uses++;
            lines.Add("\"" + nameOf(type) + "\" | foreground " + patternSaid(type.ForegroundPatternId)
                + " | " + colour + " | background " + patternSaid(type.BackgroundPatternId)
                + (type.IsMasking ? " | masking" : " | filled") + " | used by " + uses + " region(s)");
        }
        typeCount = lines.Count;
        filledRegionTypes = string.Join("  ||  ", lines.ToArray());
        findings.Add(string.Format("{0} filled region type(s) listed of {1} in {2}; {3} filled region(s) in it",
            typeCount, all.Count, doc.Title, regionCount));
        if (all.Count == 0 && doc.IsFamilyDocument)
            findings.Add("This family holds NO filled region type, so DRAW_FAMILY_FILLED_REGION has nothing to draw "
                + "with. COPY_FILLED_REGION_TYPE brings one in from another open project");
    }
}
