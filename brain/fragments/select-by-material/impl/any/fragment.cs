// NOT STANDALONE. Assumes `doc`, `materialName`, `includePaint`, `categories`
// and `includeLinks` are in scope; leaves `elements`, `scanned`, `refused`,
// `findings`, `linksSearched` and `linkedMatches` behind.
//
// VERSION 7 (2026-12-28, row 5b-2906) - THE ID OF ONE IS AN ANSWER. Version 6 gave
// the ids of two materials of one name and then refused an id. A name still wins; an
// id is taken only when no material here has it as its name. An id is this model's
// own, so in the links the NAME of the material it stands for is looked for. And a
// name that is not there is in `refused`, with the names that hold it, not with
// all of them: on Revit 2024 it opened ANSWERED and listed 176.
//
// VERSION 6 (2026-12-28, FRAGMENT-ISSUES row 5b-2645) - TWO MATERIALS OF ONE NAME.
// The first was looked for and the elements of the second were left out with no
// word. Every material of the name is looked for, here and in each link, and the
// answer names them with their ids.
//
// VERSION 5 (2026-11-26, row 5b-2035) - a family's finding named
// SET_FAMILY_FORM_MATERIAL for setting a form's material, a card merged into
// LINK_FAMILY_PARAMETER on 2026-11-01 and refused since. It now names
// LINK_FAMILY_PARAMETER. Nothing else changed.
//
// THERE IS NO MATERIAL-TO-ELEMENTS LOOKUP IN REVIT, so this asks every element
// in scope what it is made of. That is why the category bound matters more here
// than in most filters, and why the scanned count is reported beside the answer
// rather than left implicit.
//
// PAINT IS A DIFFERENT QUESTION AND IS OFF BY DEFAULT. A material reaches an
// element either as its real make-up - the type's compound structure or the
// family's geometry - or as PAINT on one face. "What is this made of" and
// "what did we paint" have different answers, and folding them together
// silently inflates the first.
//
// ASKED FOR, PAINT IS ADDED TO THE MAKE-UP - BOTH SETS ARE READ (version 4,
// FRAGMENT-ISSUES 5b-393). Revit's GetMaterialIds answers ONE of two questions
// by its flag: false, the materials of the geometry and the compound layers;
// true, ONLY the materials the Paint tool put on faces - its own reference
// says the true answer is empty for an element with no painted face. Version 3
// made the one call with the flag, so asking for paint DROPPED every element
// made of the material and not painted with it, under a sentence saying paint
// had been added. Both are read now and joined, FIND_UNUSED_MATERIALS' way.
//
// A MISSED NAME IS REFUSED WITH THE REAL NAMES. Revit material names are long,
// near-duplicated and punctuated inconsistently - "Steel, Galvanized" against
// "Steel - Galvanized" - so a miss is far more often a spelling than an
// absence, and a bare zero reads as the wrong one.
//
// LINKS ARE READ ONLY WHEN ASKED FOR, AND THEY ARE COUNTED, NEVER SELECTED -
// D-59. Absent `includeLinks` means host only, which is what this did before
// and what its proof measured. When it is set, each loaded link is read with
// the same test and its matches are reported as TEXT in `linkedMatches`, one
// line per link. They never enter `elements`: that list feeds the next
// fragment in a chain, and the chain revives ids against the HOST document, so
// a linked id that happens to be in use in the host binds an unrelated element
// silently (FRAGMENT-ISSUES row 75, 2 of 1128 measured).
//
// NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM - see
// SELECT_BY_CATEGORY_NAME, which carries the same rule.
//
// A LINK HAS ITS OWN MATERIALS, SO THE NAME IS LOOKED FOR IN EACH LINK. The
// architect's materials are usually in the architectural link and nowhere in
// the host, so a link is read even when this model has no material of that
// name - and a link without one says so on its own line.
//
// IN A FAMILY, EVERY FORM IS SCANNED WHATEVER THE CATEGORY LIST SAYS (version
// 3). A form in the Family Editor carries no category of its own - measured
// 2026-10-08, Revit 2024: Category is null on a form with no subcategory, and
// is the subcategory itself ("Ring", under Generic Models) on one that has
// one - so neither passes a filter for the family's category, and "Generic
// Models" in a Generic Model family scanned 0 of 0. The list still bounds
// everything else in the family - nested families, lines. A solid form whose
// material is <By Category> reports none, and the answer counts those.

var elements = new List<Element>();
var scanned = 0;
var findings = new List<string>();
var refused = "";
var namedInLinks = 0;
var formsScanned = 0;
var formsByCategory = 0;

var wanted = string.IsNullOrEmpty(materialName) ? "" : materialName.Trim();

// What an element is made of and, when paint is asked for, what is painted on
// it as well - see the header (5b-393).
Func<Element, ICollection<ElementId>> materialsOf = element =>
{
    var made = element.GetMaterialIds(false);
    if (!includePaint) return made;

    var both = new HashSet<ElementId>();
    if (made != null) foreach (var id in made) both.Add(id);
    var painted = element.GetMaterialIds(true);
    if (painted != null) foreach (var id in painted) both.Add(id);
    return both;
};

if (wanted.Length == 0)
{
    refused = "No material was named - say which material to look for";
}
else
{
    // EVERY MATERIAL OF THE NAME (version 6) - a project can hold two.
    var targets = new List<Material>();
    var available = new List<string>();

    foreach (var candidate in new FilteredElementCollector(doc)
        .OfClass(typeof(Material)).Cast<Material>())
    {
        available.Add(candidate.Name);
        if (string.Equals(candidate.Name, wanted, StringComparison.OrdinalIgnoreCase))
            targets.Add(candidate);
    }

    // VERSION 7: no name answers, so an id may.
    var onlyId = "";
    if (targets.Count == 0)
    {
        targets = new FilteredElementCollector(doc).OfClass(typeof(Material)).Cast<Material>()
            .Where(each => each.Id.ToString() == wanted).ToList();
        if (targets.Count > 0) { onlyId = " (id " + wanted + " alone)"; wanted = targets[0].Name; }
    }

    if (targets.Count == 0)
    {
        // The list is the useful part: these names are long and near-duplicated,
        // so the next attempt should be a correction rather than another guess.
        // VERSION 7: the names that hold the text; with none, the first 20.
        available.Sort(StringComparer.OrdinalIgnoreCase);
        var holding = available.Where(name => name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        var from = holding.Count > 0 ? holding : available;
        refused = string.Format("No material is called '{0}', nor has it as its id. This model has {1}{2}{3}{4}",
            wanted,
            available.Count == 0 ? "none" : string.Format("{0}", available.Count),
            available.Count == 0 ? "" : holding.Count > 0 ? string.Format(", {0} with that in the name: ", holding.Count)
                : ", none with that in the name; the first by name: ",
            string.Join(", ", from.Take(20).ToArray()),
            from.Count > 20 ? string.Format(" ... and {0} more", from.Count - 20) : "");
    }
    else
    {
        var collector = new FilteredElementCollector(doc).WhereElementIsNotElementType();
        if (categories != null && categories.Count > 0)
            collector = collector.WherePasses(new ElementMulticategoryFilter(categories));

        var inScope = collector.ToList();
        if (doc.IsFamilyDocument)
        {
            var seen = new HashSet<ElementId>(inScope.Select(e => e.Id));
            foreach (var form in new FilteredElementCollector(doc).OfClass(typeof(GenericForm)))
                if (seen.Add(form.Id)) inScope.Add(form);
        }

        foreach (var element in inScope)
        {
            scanned++;
            if (element is GenericForm) formsScanned++;
            try
            {
                var ids = materialsOf(element);
                // A void shows nothing, so its empty material is not news.
                if ((ids == null || ids.Count == 0) && element is GenericForm && ((GenericForm)element).IsSolid)
                {
                    var field = element.get_Parameter(BuiltInParameter.MATERIAL_ID_PARAM);
                    if (field != null && field.AsElementId() == ElementId.InvalidElementId) formsByCategory++;
                }
                if (ids == null) continue;

                foreach (var id in ids)
                {
                    if (targets.Any(each => each.Id == id)) { elements.Add(element); break; }
                }
            }
            catch
            {
                // An element that will not report its materials is not a match,
                // and is still counted in the scan.
            }
        }

        var bounded = categories != null && categories.Count > 0;

        findings.Add(string.Format("{0} of {1} scanned element(s) use '{2}'{3}. {4}",
            elements.Count, scanned, targets[0].Name, onlyId +
            (bounded ? string.Format(", within {0} category/categories", categories.Count)
                    : ", across every category"),
            includePaint
                ? "PAINT was included, so this is what is made of it OR painted with it"
                : "Paint was NOT included - this is what is really made of it"));

        if (targets.Count > 1)
            findings.Add(string.Format("{0} materials here have that name, capitals or not, and all of them were "
                + "looked for: {1}. Give the id in place of the name to look for one of them alone", targets.Count,
                string.Join("; ", targets.Select(each => "id " + each.Id + " '" + each.Name + "'"))));

        if (!bounded)
            findings.Add("This asked every element in the model what it is made of. A category list "
                + "bounds the scan and makes the count mean something narrower");

        if (doc.IsFamilyDocument)
            findings.Add(string.Format("This is a family: all {0} form(s) in it were scanned whatever the "
                + "category list says - a form carries no category of its own, or only its subcategory, so a "
                + "category would miss it.{1}", formsScanned,
                formsByCategory > 0
                    ? string.Format(" {0} form(s) take their material <By Category> and report none - set one "
                        + "with LINK_FAMILY_PARAMETER (Material=) to have it found", formsByCategory)
                    : ""));
    }
}

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;
var linkBlocked = "";

// One entry per link FILE, keyed by link type - a file placed twice is one
// model placed twice, and counting placements would report a job with four
// links as having nine. LIST_LINKED_MODELS' rule, as REPORT_AREAS applies it.
var linkTypes = new List<ElementId>();
var linkDocs = new List<Document>();
var linkPlacements = new List<List<RevitLinkInstance>>();

if (includeLinks)
{
    foreach (var instance in new FilteredElementCollector(doc)
        .OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>())
    {
        if (instance == null) continue;

        var typeId = instance.GetTypeId();
        if (typeId == null || typeId == ElementId.InvalidElementId) continue;

        var known = linkTypes.IndexOf(typeId);
        if (known >= 0) { linkPlacements[known].Add(instance); continue; }

        // LOADED IS ESTABLISHED BY ASKING FOR THE DOCUMENT, never by a status.
        Document linked = null;
        try { linked = instance.GetLinkDocument(); }
        catch (Exception) { linked = null; }
        if (linked == null) continue;

        linkTypes.Add(typeId);
        linkDocs.Add(linked);
        linkPlacements.Add(new List<RevitLinkInstance> { instance });

        try
        {
            nestedLinks += new FilteredElementCollector(linked)
                .OfClass(typeof(RevitLinkInstance)).GetElementCount();
        }
        catch (Exception) { }
    }
}

if (wanted.Length == 0 && linkDocs.Count > 0)
    linkBlocked = "Links NOT read: no material was named";

for (var i = 0; i < linkDocs.Count && linkBlocked.Length == 0; i++)
{
    var linked = linkDocs[i];

    var linkTargets = new List<Material>();
    try
    {
        foreach (var candidate in new FilteredElementCollector(linked)
            .OfClass(typeof(Material)).Cast<Material>())
        {
            if (string.Equals(candidate.Name, wanted, StringComparison.OrdinalIgnoreCase))
                linkTargets.Add(candidate);
        }
    }
    catch (Exception) { }

    linksSearched++;

    if (linkTargets.Count == 0)
    {
        linkedMatches.Add(string.Format("{0}: no material called '{1}'", linked.Title, wanted));
        continue;
    }

    var linkedCollector = new FilteredElementCollector(linked).WhereElementIsNotElementType();
    if (categories != null && categories.Count > 0)
        linkedCollector = linkedCollector.WherePasses(new ElementMulticategoryFilter(categories));

    namedInLinks++;
    var linkScanned = 0;
    var linkMatched = 0;
    foreach (var element in linkedCollector)
    {
        linkScanned++;
        try
        {
            var ids = materialsOf(element);
            if (ids != null && linkTargets.Any(each => ids.Contains(each.Id))) linkMatched++;
        }
        catch (Exception) { }
    }

    linkedTotal += linkMatched;
    linkedMatches.Add(string.Format("{0}: {1} of {2} use '{3}'", linked.Title, linkMatched,
        linkScanned, linkTargets[0].Name));
}

// A name that only a link holds has its answer there, so it is no refusal.
if (refused.Length > 0) findings.Add(refused);
if (namedInLinks > 0) refused = "";

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} match(es), NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("Linked elements are counted here, never selected - the next step would "
        + "look them up in this model and could bind the wrong element");
