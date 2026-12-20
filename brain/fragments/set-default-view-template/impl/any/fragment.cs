// NOT STANDALONE. Assumes `doc`, `views` and `templateName` are in scope, and
// leaves `typesSet`, `viewTypes`, `alreadySo`, `validTemplates` and `refused`
// behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Every view type, one undo.
//
// IT CHANGES THE VIEW TYPE, NOT THE VIEW. Type Properties of a view type holds
// "View Template applied to new views"; each view given only says WHICH type -
// "1 - Mech" names Floor Plan. The views themselves, and every view already
// made, keep the template they have. Putting one on existing views is
// APPLY_VIEW_TEMPLATE.
//
// THE TEMPLATE IS CHECKED AGAINST THE TYPE BEFORE ANYTHING IS WRITTEN. A
// section template cannot start a floor plan, and Revit's own check says so.
// A name that does not fit is refused, and the templates that WOULD fit are
// listed, so the next call can be typed right.
//
// "none" TAKES THE TEMPLATE OFF the type: new views start with no template.
//
// A TYPE ALREADY ON THAT TEMPLATE IS NOT A CHANGE, and each type is written
// once however many of its views were given.

int typesSet = 0;
var viewTypes = new List<string>();
var alreadySo = new List<string>();
var validTemplates = new List<string>();
var refused = new List<string>();

// A BLANK IS REFUSED, NEVER READ AS "none": a value left out must not take an
// office standard off a view type. Clearing is asked for in words.
var wanted = (templateName ?? "").Trim();
bool clear = string.Equals(wanted, "none", StringComparison.OrdinalIgnoreCase)
    || string.Equals(wanted, "no template", StringComparison.OrdinalIgnoreCase);
IList<View> given = views ?? new List<View>();
if (wanted.Length == 0)
{
    refused.Add("no view template named - give its name, or \"none\" to take it off");
    given = new List<View>();
}

var templates = new FilteredElementCollector(doc).OfClass(typeof(View))
    .Cast<View>().Where(v => v.IsTemplate).ToList();

Func<ElementId, string> nameOf = id =>
{
    if (id == null || id == ElementId.InvalidElementId) return "<none>";
    var e = doc.GetElement(id);
    return e == null ? "<none>" : e.Name;
};

var done = new HashSet<ElementId>();
foreach (var view in given)
{
    if (view == null) continue;
    if (view.IsTemplate)
    {
        refused.Add(view.Name + ": is a view template, not a view - name a view of the kind wanted");
        continue;
    }
    var type = doc.GetElement(view.GetTypeId()) as ViewFamilyType;
    if (type == null)
    {
        refused.Add(view.Name + ": has no view type to set");
        continue;
    }
    if (!done.Add(type.Id)) continue;

    var fits = templates.Where(t => type.IsValidDefaultTemplate(t.Id))
        .Select(t => t.Name).OrderBy(n => n).ToList();

    ElementId target = ElementId.InvalidElementId;
    if (!clear)
    {
        var named = templates.Where(t => string.Equals(t.Name.Trim(), wanted,
            StringComparison.OrdinalIgnoreCase) && type.IsValidDefaultTemplate(t.Id)).ToList();
        if (named.Count != 1)
        {
            refused.Add(type.Name + ": " + (named.Count == 0
                ? "no view template named '" + wanted + "' fits this view type"
                : "two view templates are named '" + wanted + "'"));
            validTemplates.Add(type.Name + ": " + (fits.Count == 0
                ? "<none in this project>" : string.Join(", ", fits)));
            continue;
        }
        target = named[0].Id;
    }

    var before = type.DefaultTemplateId ?? ElementId.InvalidElementId;
    if (before == target)
    {
        alreadySo.Add(type.Name + ": already " + nameOf(target));
        continue;
    }

    try { type.DefaultTemplateId = target; }
    catch (Exception ex)
    {
        refused.Add(type.Name + ": Revit declined - " + ex.Message);
        continue;
    }

    // Read back: only what the type holds NOW counts.
    var after = type.DefaultTemplateId ?? ElementId.InvalidElementId;
    if (after == target)
    {
        typesSet++;
        viewTypes.Add(type.Name + ": was " + nameOf(before) + ", now " + nameOf(after));
    }
    else refused.Add(type.Name + ": still " + nameOf(after) + " after the write");
}
