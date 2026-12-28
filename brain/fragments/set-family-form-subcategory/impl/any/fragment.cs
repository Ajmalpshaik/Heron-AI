// NOT STANDALONE. Assumes `doc`, `uidoc`, `forms` and `subcategory` are in
// scope; leaves `changed`, `createdSubcategory`, `notAFamily`, `refused` and
// `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// VERSION 3 (2026-12-21, row 5b-2278, issue #2029) - NAMED BY EITHER ID. A
// form or line is found by the number Revit's Select by ID and Heron's own
// reads print, or by its long unique id. Until now only the unique id was
// read, so a plain number named nothing. What is set is unchanged.
//
// PUTS FORMS ON A SUBCATEGORY of the family's own category - the Subcategory
// field in Properties - so a project can colour, hide or line-weight that part
// of the family on its own: the insulation, the hidden parts, the casing.
//
// A SUBCATEGORY THE FAMILY DOES NOT HAVE YET IS MADE, under the family's
// category, and said to have been made - Object Styles in the Family Editor,
// the same place a modeller makes one by hand. One whose name differs only by
// case from one already there is that one, never a second. "none" puts the
// forms back on the family's category itself, which Revit's remarks name as
// the other value the field takes.
//
// A CATEGORY THAT TAKES NO SUBCATEGORIES IS REFUSED BY NAME, from Revit's own
// flag for it, before anything is made.
//
// DETAIL AND SYMBOLIC LINES TOO (version 2, 2026-11-11, row 5b-1502). A line
// already drawn - a plan symbol's arrow, a detail item's outline - is put on
// the subcategory by its LINE STYLE, the subcategory's projection style, as
// the Subcategory field does by hand for a line. A line takes only the styles
// Revit offers it (its GetLineStyleIds), so a subcategory not among them is
// refused by name - before anything is made when the subcategory exists, and
// after it is made, rolling it back, when it is new. "none" is the family's
// category's own projection style.
//
// READ BACK, ALL OR NOTHING. Each form's subcategory, and each line's style,
// is read again after it is set; one that does not read as asked fails the
// call and nothing is kept.

var findings = new List<string>();
var changed = new List<string>();
var createdSubcategory = false;
var notAFamily = false;
string refused = null;

var targets = new List<GenericForm>();
// VERSION 2: detail and symbolic lines, put on the subcategory by line style.
var lines = new List<CurveElement>();
var problems = new List<string>();
Category parent = null;
Category wanted = null;
var wantedName = (subcategory ?? "").Trim();
var backToCategory = string.Equals(wantedName, "none", StringComparison.OrdinalIgnoreCase);

Func<GenericForm, string> kindOf = f => f is Extrusion ? "extrusion" : f is Revolution ? "revolve"
    : f is Blend ? "blend" : f is SweptBlend ? "swept blend" : f is Sweep ? "sweep" : "form";
Func<CurveElement, string> lineKind = l => l is DetailCurve ? "detail line" : "symbolic line";
Func<Category, string> nameOf = c => c == null ? "(none)" : c.Name;
// A subcategory's projection line style - what a line is put on.
Func<Category, GraphicsStyle> projectionOf = c =>
{
    try { return c == null ? null : c.GetGraphicsStyle(GraphicsStyleType.Projection); }
    catch (Exception) { return null; }
};
// Does a line take this style? Revit's own list of the styles it offers it.
Func<CurveElement, GraphicsStyle, bool> takes = (l, style) =>
{
    try { return style != null && l.GetLineStyleIds().Any(id => id.Equals(style.Id)); }
    catch (Exception) { return false; }
};
Func<CurveElement, string> styleNameOf = l =>
{
    var style = l.LineStyle as GraphicsStyle;
    var category = style == null ? null : style.GraphicsStyleCategory;
    return category == null ? (l.LineStyle == null ? "(none)" : l.LineStyle.Name) : category.Name;
};

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front is a project, not a family open in the Family Editor. A form's subcategory is "
        + "set inside the family - open it first.";
}
else
{
    var said = (forms ?? "").Trim();
    var named = new List<Element>();
    if (string.Equals(said, "selected", StringComparison.OrdinalIgnoreCase)
        || string.Equals(said, "selection", StringComparison.OrdinalIgnoreCase))
    {
        if (uidoc == null || uidoc.Document == null || !uidoc.Document.Equals(doc))
            problems.Add("\"selected\" means what is selected in this family's window, and this family is not the "
                + "window in front. Bring it to the front, or name the forms by their ids.");
        else
            foreach (var id in uidoc.Selection.GetElementIds())
            {
                var element = doc.GetElement(id);
                if (element != null) named.Add(element);
            }
    }
    else
    {
        // VERSION 3 (row 5b-2278, issue #2029): AN ELEMENT BY EITHER ID - the number
        // Revit's Select by ID and Heron's reads print, or the long unique id. The
        // number is built the way each release's ElementId takes it.
        Func<string, Element> elementById = text =>
        {
            try
            {
                if (!text.All(char.IsDigit)) return doc.GetElement(text);
#if REVIT2024_OR_GREATER
                long number;
                if (long.TryParse(text, System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out number))
                    return doc.GetElement(new ElementId(number));
#else
                int number;
                if (int.TryParse(text, System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out number))
                    return doc.GetElement(new ElementId(number));
#endif
            }
            catch (Exception) { }
            return null;
        };
        foreach (var part in said.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0))
        {
            var element = elementById(part);
            if (element == null) problems.Add("No element in this family has the id \"" + part + "\". Name it by the "
                + "id Revit prints for it (a number such as 9659268) or by its unique id - the tool that made it gives "
                + "one back.");
            else named.Add(element);
        }
    }

    foreach (var element in named)
    {
        var f = element as GenericForm;
        var line = (element is DetailCurve || element is SymbolicCurve) ? (CurveElement)element : null;
        if (line != null)
        {
            if (!lines.Any(l => l.Id == line.Id)) lines.Add(line);
        }
        else if (f == null)
            problems.Add("\"" + (element.Name ?? element.UniqueId) + "\" (" + element.UniqueId + ") is not a form - "
                + "an extrusion, revolve, blend, sweep or swept blend - nor a detail or symbolic line.");
        else if (!targets.Any(t => t.Id == f.Id)) targets.Add(f);
    }
    if (problems.Count == 0 && targets.Count == 0 && lines.Count == 0)
        problems.Add("No form was named. Name them by the ids the form tools gave back, commas between, or select "
            + "them and say \"selected\".");

    parent = doc.OwnerFamily == null ? null : doc.OwnerFamily.FamilyCategory;
    if (parent == null) problems.Add("This family has no category to hold a subcategory.");
    else if (wantedName.Length == 0) problems.Add("No subcategory was named. Name one, or \"none\" for the family's "
        + "own category, " + parent.Name + ".");
    else if (backToCategory) wanted = parent;
    else
    {
        // VERSION 4 (row 5b-2993): the exact name wins; else capitals and a pair of
        // < > are left aside, as Revit shows "<Hidden Lines>" without them.
        Func<string, string> bare = text =>
        {
            var t = (text ?? "").Trim();
            return t.Length > 2 && t[0] == '<' && t[t.Length - 1] == '>' ? t.Substring(1, t.Length - 2).Trim() : t;
        };
        var subs = parent.SubCategories.Cast<Category>().ToList();
        var fits = subs.Where(c => c.Name == wantedName).ToList();
        if (fits.Count == 0)
            fits = subs.Where(c => string.Equals(bare(c.Name), bare(wantedName), StringComparison.OrdinalIgnoreCase)).ToList();
        if (fits.Count == 1) wanted = fits[0];
        else if (fits.Count > 1)
            problems.Add("\"" + wantedName + "\" fits " + fits.Count + " subcategories of " + parent.Name + ": \""
                + string.Join("\", \"", fits.Select(c => c.Name)) + "\". Give the one you mean exactly as it is "
                + "written here.");
        else if (!parent.CanAddSubcategory)
            problems.Add("The family's category, " + parent.Name + ", takes no subcategories, so \"" + wantedName
                + "\" cannot be made in it.");
    }

    // VERSION 2: a subcategory that exists is checked against every line
    // before anything is changed.
    if (wanted != null && lines.Count > 0)
    {
        var style = projectionOf(wanted);
        if (style == null)
            problems.Add("\"" + wanted.Name + "\" has no projection line style for a line to take.");
        else
            foreach (var l in lines.Where(x => !takes(x, style)))
                problems.Add("The " + lineKind(l) + " " + l.UniqueId + " cannot take \"" + wanted.Name + "\" - Revit offers "
                    + "it only its own list of line styles, and that subcategory is not on it.");
    }

    if (problems.Count > 0) refused = "Nothing was changed. " + string.Join(" ", problems);
}

if (refused == null)
{
    if (wanted == null)
    {
        try
        {
            wanted = doc.Settings.Categories.NewSubcategory(parent, wantedName);
            createdSubcategory = true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit would not make the subcategory \"" + wantedName + "\" under "
                + parent.Name + ": " + ex.Message + " NOTHING from this call was kept.");
        }
    }

    foreach (var f in targets)
    {
        var before = nameOf(f.Subcategory);
        // ALREADY ON THE FAMILY'S CATEGORY: left alone. Measured 2026-11-12 on
        // Revit 2020 (Group NF, NF7b, row 5b-1571): a form with no subcategory
        // put on its family's category threw "The input subcategory is
        // illegal" - Revit refuses setting it to what it already is.
        if (backToCategory && (f.Subcategory == null || f.Subcategory.Id == wanted.Id))
        {
            changed.Add(kindOf(f) + " " + f.UniqueId + ": already on " + wanted.Name + " - left as it was");
            continue;
        }
        try
        {
            if (backToCategory)
            {
                // BACK TO THE FAMILY'S CATEGORY - "None" in the Properties
                // palette. Measured 2026-11-12 on Revit 2020 (Group NF, NF7b,
                // row 5b-1571): `Subcategory = <the family's category>` throws
                // "The input subcategory is illegal" even from a subcategory,
                // whatever the API's remarks say. The Subcategory field itself
                // takes the empty id, which is what "None" is.
                var field = f.get_Parameter(BuiltInParameter.FAMILY_ELEM_SUBCATEGORY);
                if (field == null || field.IsReadOnly || !field.Set(ElementId.InvalidElementId))
                    f.Subcategory = wanted;
            }
            else f.Subcategory = wanted;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit would not put the " + kindOf(f) + " " + f.UniqueId + " on \""
                + wanted.Name + "\": " + ex.Message + " NOTHING from this call was kept.");
        }
        // Put back on the family's category, a form may read that category or
        // nothing at all - both mean the same field in Properties.
        var now = f.Subcategory;
        var reads = now == null ? (backToCategory ? wanted.Id : ElementId.InvalidElementId) : now.Id;
        if (reads != wanted.Id)
            throw new InvalidOperationException("The " + kindOf(f) + " " + f.UniqueId + " reads \"" + nameOf(now)
                + "\" after being put on \"" + wanted.Name + "\". NOTHING from this call was kept.");
        changed.Add(kindOf(f) + " " + f.UniqueId + ": " + before + " -> " + wanted.Name);
    }

    // VERSION 2: the lines, by their line style.
    if (lines.Count > 0)
    {
        if (createdSubcategory) doc.Regenerate();
        var style = projectionOf(wanted);
        if (style == null)
            throw new InvalidOperationException("\"" + wanted.Name + "\" has no projection line style for a line to take. "
                + "NOTHING from this call was kept" + (createdSubcategory ? ", the new subcategory included" : "") + ".");
        foreach (var l in lines)
        {
            if (!takes(l, style))
                throw new InvalidOperationException("The " + lineKind(l) + " " + l.UniqueId + " cannot take \"" + wanted.Name
                    + "\" - it is not on the list of line styles Revit offers it. NOTHING from this call was kept"
                    + (createdSubcategory ? ", the new subcategory included" : "") + ".");
            var before = styleNameOf(l);
            try
            {
                l.LineStyle = style;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Revit would not put the " + lineKind(l) + " " + l.UniqueId + " on \""
                    + wanted.Name + "\": " + ex.Message + " NOTHING from this call was kept.");
            }
            var reads = l.LineStyle;
            if (reads == null || !reads.Id.Equals(style.Id))
                throw new InvalidOperationException("The " + lineKind(l) + " " + l.UniqueId + " reads \"" + styleNameOf(l)
                    + "\" after being put on \"" + wanted.Name + "\". NOTHING from this call was kept.");
            changed.Add(lineKind(l) + " " + l.UniqueId + ": " + before + " -> " + wanted.Name);
        }
    }

    findings.Add((createdSubcategory ? "Made the subcategory \"" + wanted.Name + "\" under " + parent.Name + ", and put "
        : "Put ") + changed.Count + " element(s) on \"" + wanted.Name + "\": " + string.Join("; ", changed) + ".");
    if (createdSubcategory)
        findings.Add("Its line weights, colour and material are Revit's defaults until set in Object Styles.");
}

if (refused != null) findings.Add(refused);
