// NOT STANDALONE. Assumes `doc` and `nameContains` are in scope; leaves
// `parameterCount`, `parameterUse`, `drivesNothing`, `informationOnly`,
// `probablyLeftover`, `unusedMaterials`, `inUseCount`, `leftoverCount`,
// `typeCatalogue`, `scanned`, `notAFamily` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none. Nothing is unhooked and
// nothing is deleted - DELETE_FAMILY_PARAMETERS is the write, on the
// modeller's names.
//
// ===========================================================================
// WHAT USES A FAMILY PARAMETER - THE SAME LIST DELETE_FAMILY_PARAMETERS CHECKS
// ===========================================================================
//
// DELETE_FAMILY_PARAMETERS (PROVEN) refuses a name while anything still uses
// it, and that check is re-read here, the same way, for EVERY parameter, as an
// answer rather than a refusal:
//   - another parameter's FORMULA reads it, the name as a whole word - the
//     same whole-word test, so "Width" is not found inside "Width Offset"
//     (a size_lookup's arguments are parameter names, so a lookup table's use
//     is a formula use here);
//   - a DIMENSION is labelled with it - with the two ends it measures named,
//     a reference plane by its own name, and Revit's own reading;
//   - an ARRAY's count is it;
//   - an element parameter is LINKED to it (the small "Associate Family
//     Parameter" button): a form's Extrusion Start/End, Visible or Material, a
//     nested family's parameter, a connector's size or flow;
//   - a nested family's TYPE is set by its Label to it (a Family Type
//     parameter) - read from the copy's hidden Label field, not from
//     AssociatedParameters, which does not carry it (TJ5). DELETE_FAMILY_PARAMETERS
//     does not look for this one yet.
//
// ===========================================================================
// WHAT "DRIVES NOTHING" MEANS, AND THE CHAIN
// ===========================================================================
//
// A parameter is IN USE when a dimension, an array or a linked element field
// uses it, or when a formula of a parameter that is itself in use reads it -
// asked again until nothing changes, so a chain A -> B -> label counts A.
// One read only by formulas of parameters that drive nothing drives nothing
// either, and says whose formula reads it.
//
// ===========================================================================
// INFORMATION ONLY, OR PROBABLY LEFTOVER - BY WHAT THE PARAMETER IS, NEVER BY
// ITS NAME
// ===========================================================================
//
// No office's names are known here (no "Family_*", no "Model" list): the split
// goes on facts Revit gives -
//   INFORMATION ONLY: Revit's own built-in parameter; a SHARED parameter
//     that is not a Material (shared ones carry schedule and tag data nothing
//     inside the family reads; its kind is printed beside it); text or a URL; an image; a number of its own kind that is not a
//     size - air flow, mass, power, pressure, area, volume and every other
//     kind not named below; and one that feeds, by formula, only parameters
//     that are themselves information only.
//   A MATERIAL PARAMETER NO FORM USES, SHARED OR NOT: called out on its own -
//     it shows in Properties, schedules a material, and paints nothing.
//   PROBABLY LEFTOVER: a family parameter of a kind that only does something
//     when it drives something - Length, Angle, Yes/No, Integer, Number, a
//     Family Type, a duct, pipe, cable tray or conduit size - and drives
//     nothing.
// "Probably" because no tool can see a schedule or tag in a PROJECT that may
// read it. Nothing is deleted on this answer.
//
// WHAT A PARAMETER'S KIND IS: Definition.GetDataType() from 2022, compared
// with Revit's own SpecTypeId members by NameEquals; Definition.ParameterType
// on 2020 and 2021 - by reflection, the library's version-safe read
// (ADD_FAMILY_SHARED_PARAMETERS, REPORT_FAMILY_PARAMETERS), so one file serves
// every release.
//
// TYPE CATALOGUE. A catalogue is a .txt beside the SAVED .rfa, same name; its
// first line names parameters as "Name##KIND##UNIT". Read when there is one,
// and a parameter named there is reported - a catalogue only sets values, so
// it never makes a parameter "in use". An unsaved family has no path, and
// that is said as NOT LOOKED FOR, never as "none".
//
// EVERY LIST COMES BACK AS ONE STRING, joined by "  ||  ": a list reaches a
// chat cut to its first three.

var findings = new List<string>();
var parameterCount = 0;
var scanned = 0;
var parameterUse = "";
var drivesNothing = "";
var informationOnly = "";
var probablyLeftover = "";
var unusedMaterials = "";
var inUseCount = 0;
var leftoverCount = 0;
var typeCatalogue = "";
var notAFamily = false;

var culture = System.Globalization.CultureInfo.InvariantCulture;
var needle = (nameContains ?? "").Trim();

// THE NAME AS A WHOLE WORD IN A FORMULA - DELETE_FAMILY_PARAMETERS' test,
// re-read unchanged: every LONGER name that contains it is blanked out first,
// then the name counts only with no letter, digit or underscore touching it.
Func<string, string, IEnumerable<string>, bool> formulaUses = (formula, name, allNames) =>
{
    if (string.IsNullOrEmpty(formula) || string.IsNullOrEmpty(name)) return false;
    var text = formula;
    foreach (var longer in allNames.Where(n => n.Length > name.Length
        && n.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0).OrderByDescending(n => n.Length))
    {
        var at = text.IndexOf(longer, StringComparison.OrdinalIgnoreCase);
        while (at >= 0)
        {
            text = text.Substring(0, at) + new string('#', longer.Length) + text.Substring(at + longer.Length);
            at = text.IndexOf(longer, at + longer.Length, StringComparison.OrdinalIgnoreCase);
        }
    }
    Func<char, bool> joins = c => char.IsLetterOrDigit(c) || c == '_' || c == '#';
    var from = text.IndexOf(name, StringComparison.OrdinalIgnoreCase);
    while (from >= 0)
    {
        var end = from + name.Length;
        var before = from == 0 || !joins(text[from - 1]);
        var after = end >= text.Length || !joins(text[end]);
        if (before && after) return true;
        from = text.IndexOf(name, from + 1, StringComparison.OrdinalIgnoreCase);
    }
    return false;
};

// WHAT KIND A PARAMETER IS: a key to sort on, and Revit's own label to print.
Func<Definition, Tuple<string, string>> kindOf = definition =>
{
    try
    {
        object spec = null;
        System.Reflection.MethodInfo label = null;
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null)
        {
            spec = getDataType.Invoke(definition, null);
            if (spec == null) return Tuple.Create("", "an unknown kind");
            var typeIdProperty = spec.GetType().GetProperty("TypeId");
            var key = typeIdProperty == null ? spec.ToString() : (string)typeIdProperty.GetValue(spec, null);
            label = typeof(LabelUtils).GetMethod("GetLabelForSpec", new[] { spec.GetType() });
            string shown = null;
            try { if (label != null) shown = (string)label.Invoke(null, new[] { spec }); }
            catch (Exception) { shown = null; }   // a category id is no spec: a Family Type
            key = (key ?? "").ToLowerInvariant();
            if (shown == null || shown.Length == 0)
                shown = key.StartsWith("autodesk.revit.category") ? "Family Type" : key;
            return Tuple.Create(key, shown);
        }
        var property = definition.GetType().GetProperty("ParameterType");
        spec = property == null ? null : property.GetValue(definition, null);
        if (spec == null) return Tuple.Create("", "an unknown kind");
        label = typeof(LabelUtils).GetMethod("GetLabelFor", new[] { spec.GetType() });
        string old = null;
        try { if (label != null) old = (string)label.Invoke(null, new[] { spec }); }
        catch (Exception) { old = null; }
        return Tuple.Create("pt:" + spec.ToString().ToLowerInvariant(), old ?? spec.ToString());
    }
    catch (Exception)
    {
        return Tuple.Create("", "an unknown kind");
    }
};

// THE KINDS THAT ONLY DO SOMETHING WHEN THEY DRIVE SOMETHING - sizes,
// angles, counts, switches, a Family Type; and an MEP size. From 2022 they are
// Revit's own SpecTypeId members, read by reflection and compared with
// NameEquals (a spec id carries its version), the way REPORT_FAMILY_PARAMETERS
// finds a Yes/No - never a typed id. 2020 and 2021 name them in the
// ParameterType enum. A member a release lacks is simply not compared.
var specRoot = typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".SpecTypeId");
Func<string, string, object> specNamed = (nested, member) =>
{
    try
    {
        var holder = nested == null ? specRoot
            : typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".SpecTypeId+" + nested);
        var property = holder == null ? null : holder.GetProperty(member,
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        return property == null ? null : property.GetValue(null, null);
    }
    catch (Exception) { return null; }
};
var driverSpecs = new List<object>
{
    specNamed(null, "Length"), specNamed(null, "Angle"), specNamed(null, "Number"),
    specNamed("Int", "Integer"), specNamed("Boolean", "YesNo"),
    specNamed(null, "DuctSize"), specNamed(null, "PipeSize"),
    specNamed(null, "CableTraySize"), specNamed(null, "ConduitSize"),
}.Where(s => s != null).ToList();
var materialSpec = specNamed("Reference", "Material");
var driverEnums = new HashSet<string>(new[] { "length", "angle", "number", "integer", "yesno",
    "familytype", "hvacductsize", "pipesize", "electricalcabletraysize", "electricalconduitsize" });

Func<object, object, bool> sameSpec = (spec, other) =>
{
    if (spec == null || other == null) return false;
    try
    {
        var nameEquals = spec.GetType().GetMethod("NameEquals", new[] { other.GetType() });
        return nameEquals != null ? (bool)nameEquals.Invoke(spec, new[] { other }) : spec.Equals(other);
    }
    catch (Exception) { return false; }
};
// A FAMILY TYPE parameter's data type is a CATEGORY id, not a spec.
var forgeTypeId = typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".ForgeTypeId");
var isBuiltInCategory = forgeTypeId == null ? null
    : typeof(Category).GetMethod("IsBuiltInCategory", new[] { forgeTypeId });
Func<Definition, object> specOf = definition =>
{
    try
    {
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        return getDataType == null ? null : getDataType.Invoke(definition, null);
    }
    catch (Exception) { return null; }
};
Func<Definition, string, bool> isDriverKind = (definition, key) =>
{
    if (key.StartsWith("pt:")) return driverEnums.Contains(key.Substring(3));
    var spec = specOf(definition);
    if (spec == null) return false;
    if (driverSpecs.Any(d => sameSpec(spec, d))) return true;
    try { return isBuiltInCategory != null && (bool)isBuiltInCategory.Invoke(null, new[] { spec }); }
    catch (Exception) { return false; }
};
Func<Definition, string, bool> isMaterialKind = (definition, key) =>
    key.StartsWith("pt:") ? key == "pt:material" : sameSpec(specOf(definition), materialSpec);

// A DIMENSION'S END, NAMED - DELETE_FAMILY_PARAMETERS' endName: a reference
// plane or level by its own name, anything else by its category.
Func<Reference, string> endName = reference =>
{
    var end = reference == null ? null : doc.GetElement(reference.ElementId);
    if (end == null) return "an edge";
    var own = (end.Name ?? "").Trim();
    if ((end is ReferencePlane || end is Level) && own.Length > 0) return "\"" + own + "\"";
    var category = end.Category == null ? "an element" : end.Category.Name;
    return own.Length > 0 ? category + " \"" + own + "\"" : "a face of " + category;
};

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    findings.Add("The document in front is a project, not a family open in the Family Editor. "
        + "Family parameters belong to the family - open it for editing and ask again.");
}
else
{
    var fm = doc.FamilyManager;
    var all = new List<FamilyParameter>();
    try
    {
        foreach (FamilyParameter p in fm.GetParameters())
            if (p != null && p.Definition != null) all.Add(p);
    }
    catch (Exception ex)
    {
        findings.Add("Revit would not list this family's parameters (" + ex.Message + "), so NOTHING below "
            + "is a full answer - a parameter missing here was not looked at, not found unused.");
    }
    scanned = all.Count;
    var allNames = all.Select(p => p.Definition.Name).ToList();

    // ---------------------------------------------------------------------
    // ONE PASS OVER THE FAMILY'S ELEMENTS: dimensions and arrays, by label.
    // ---------------------------------------------------------------------
    var direct = new Dictionary<string, List<string>>(StringComparer.Ordinal);
    Action<string, string> addUse = (name, use) =>
    {
        if (!direct.ContainsKey(name)) direct[name] = new List<string>();
        direct[name].Add(use);
    };
    var labelsSeen = 0;
    BuiltInParameter typeLabelParsed;
    BuiltInParameter? typeLabelField = Enum.TryParse("ELEM_TYPE_LABEL", out typeLabelParsed)
        ? typeLabelParsed : (BuiltInParameter?)null;
    var byId = new Dictionary<string, FamilyParameter>(StringComparer.Ordinal);
    foreach (var p in all) byId[p.Id.ToString()] = p;
    foreach (var element in new FilteredElementCollector(doc).WhereElementIsNotElementType())
    {
        // A NESTED FAMILY'S TYPE LABELLED WITH A FAMILY TYPE PARAMETER (the
        // Label box in the Options Bar). Revit lists that link in neither the
        // parameter's AssociatedParameters nor GetAssociatedFamilyParameter of
        // the copy's type fields: it keeps the family parameter's own id in
        // the copy's hidden "Label" field, ELEM_TYPE_LABEL (TJ5, Revit 2024,
        // 2026-12-19). Read by name, so a Revit without it reads nothing here
        // rather than failing to compile.
        if (typeLabelField.HasValue)
        {
            Parameter labelField = null;
            try { labelField = element.get_Parameter(typeLabelField.Value); } catch (Exception) { labelField = null; }
            var labelId = labelField == null || labelField.StorageType != StorageType.ElementId
                ? null : labelField.AsElementId();
            FamilyParameter typeLabel;
            if (labelId != null && labelId != ElementId.InvalidElementId && byId.TryGetValue(labelId.ToString(), out typeLabel))
            {
                var nestedCopy = element as FamilyInstance;
                var nestedName = nestedCopy == null || nestedCopy.Symbol == null ? "" : (nestedCopy.Symbol.FamilyName ?? "").Trim();
                addUse(typeLabel.Definition.Name, "labels the type of nested "
                    + (nestedName.Length > 0 ? "\"" + nestedName + "\"" : "family") + " (" + element.Id + ")");
            }
        }
        FamilyParameter label = null;
        var dimension = element as Dimension;
        var array = element as BaseArray;
        try
        {
            if (dimension != null) label = dimension.FamilyLabel;
            else if (array != null) label = array.Label;
        }
        catch (Exception) { label = null; }   // a spot dimension takes no label, and says so by throwing
        if (element is TextElement && !(element is TextNote)) labelsSeen++;
        if (label == null) continue;
        var labelName = label.Definition.Name;
        if (array != null)
        {
            addUse(labelName, "the count of array " + array.Id);
            continue;
        }
        var ends = new List<string>();
        try { foreach (Reference reference in dimension.References) ends.Add(endName(reference)); }
        catch (Exception) { }
        var view = doc.GetElement(dimension.OwnerViewId) as View;
        var reading = "";
        try { reading = dimension.ValueString ?? ""; } catch (Exception) { reading = ""; }
        addUse(labelName, "labels dimension " + dimension.Id
            + (ends.Count == 0 ? "" : " from " + string.Join(" to ", ends))
            + (view == null ? "" : " in \"" + view.Name + "\"")
            + (reading.Length == 0 ? "" : " reading " + reading));
    }

    // ---------------------------------------------------------------------
    // LINKED FIELDS, AND WHO READS WHOM BY FORMULA
    // ---------------------------------------------------------------------
    var readers = new Dictionary<string, List<FamilyParameter>>(StringComparer.Ordinal);
    var linksNotRead = new List<string>();
    foreach (var p in all)
    {
        var name = p.Definition.Name;
        readers[name] = all.Where(other => !other.Id.Equals(p.Id)
            && formulaUses(other.Formula, name, allNames)).ToList();
        try
        {
            foreach (Parameter linked in p.AssociatedParameters)
            {
                var owner = linked.Element;
                var field = linked.Definition == null ? "a parameter" : "\"" + linked.Definition.Name + "\"";
                var ownerName = owner == null ? "" : (owner.Name ?? "").Trim();
                string use;
                if (owner is FamilyInstance || owner is ElementType)
                    use = field + " of nested " + (ownerName.Length > 0 ? "\"" + ownerName + "\"" : "family")
                        + (owner == null ? "" : " (" + owner.Id + ")");
                else if (owner != null && owner.GetType().Name == "ConnectorElement")
                    use = field + " of connector " + owner.Id;
                else
                    use = field + " of " + (owner == null || owner.Category == null ? "an element"
                        : owner.Category.Name + (ownerName.Length > 0 ? " \"" + ownerName + "\"" : ""))
                        + (owner == null ? "" : " " + owner.Id);
                addUse(name, use);
            }
        }
        catch (Exception ex)
        {
            // FAIL CLOSED, as CHECK_FAMILY_STANDARDS 3a does: links that could
            // not be read are never reported as "drives nothing" - that list
            // is what DELETE_FAMILY_PARAMETERS is handed.
            addUse(name, "NOT READ - its linked fields could not be read (" + ex.Message
                + "), so it is kept out of the drives-nothing lists");
            linksNotRead.Add(name);
        }
    }

    // IN USE: a direct use, or read by the formula of one in use - again
    // until nothing changes, so a chain of formulas to a label counts.
    var inUse = new HashSet<string>(direct.Keys, StringComparer.Ordinal);
    var changed = true;
    while (changed)
    {
        changed = false;
        foreach (var p in all)
        {
            var name = p.Definition.Name;
            if (inUse.Contains(name)) continue;
            if (readers[name].Any(r => inUse.Contains(r.Definition.Name)))
            {
                inUse.Add(name);
                changed = true;
            }
        }
    }

    // ---------------------------------------------------------------------
    // WHAT EACH ONE IS, AND WHICH LIST AN UNUSED ONE GOES IN
    // ---------------------------------------------------------------------
    var kinds = new Dictionary<string, Tuple<string, string>>(StringComparer.Ordinal);
    var why = new Dictionary<string, string>(StringComparer.Ordinal);   // unused only
    var info = new HashSet<string>(StringComparer.Ordinal);
    var material = new HashSet<string>(StringComparer.Ordinal);
    var leftover = new HashSet<string>(StringComparer.Ordinal);
    foreach (var p in all)
    {
        var name = p.Definition.Name;
        kinds[name] = kindOf(p.Definition);
        if (inUse.Contains(name)) continue;
        var key = kinds[name].Item1;
        var builtIn = p.Definition as InternalDefinition;
        var isShared = false;
        try { isShared = p.IsShared; } catch (Exception) { isShared = false; }
        // ORDER MATTERS: a Material comes before shared, so a SHARED Material
        // parameter that paints nothing is still called out; a shared one
        // keeps its kind in the words, so a shared size is not buried.
        var sharedWord = isShared ? "shared " : "";
        if (builtIn != null && builtIn.BuiltInParameter != BuiltInParameter.INVALID)
        { info.Add(name); why[name] = "Revit's own parameter for this category"; }
        else if (isMaterialKind(p.Definition, key))
        { material.Add(name); why[name] = "a " + sharedWord + "Material parameter no form, nested family or formula uses"; }
        else if (isShared)
        { info.Add(name); why[name] = "a shared " + kinds[name].Item2 + " - schedule or tag data"; }
        else if (p.StorageType == StorageType.String)
        { info.Add(name); why[name] = "text - schedule data"; }
        else if (isDriverKind(p.Definition, key))
        { leftover.Add(name); why[name] = "a " + kinds[name].Item2 + " that drives nothing"; }
        else
        { info.Add(name); why[name] = "a " + kinds[name].Item2 + " value - schedule data"; }
    }
    // FEEDS INFORMATION ONLY: read by the formula of an information-only one
    // (an Air Flow from Velocity x Area) - again until nothing changes.
    changed = true;
    while (changed)
    {
        changed = false;
        foreach (var name in leftover.Concat(material).ToList())
        {
            var fed = readers[name].Where(r => info.Contains(r.Definition.Name)).Select(r => r.Definition.Name).ToList();
            if (fed.Count == 0) continue;
            leftover.Remove(name);
            material.Remove(name);
            info.Add(name);
            why[name] = "feeds by formula only " + string.Join(", ", fed.Select(n => "\"" + n + "\""))
                + ", information only";
            changed = true;
        }
    }
    // A LEFTOVER READ ONLY BY LEFTOVERS says whose formula reads it.
    foreach (var name in leftover.Concat(material).ToList())
        if (readers[name].Count > 0)
            why[name] += "; read only by the formula of "
                + string.Join(", ", readers[name].Select(r => "\"" + r.Definition.Name + "\""))
                + ", which drive(s) nothing";

    // ---------------------------------------------------------------------
    // THE TYPE CATALOGUE BESIDE THE SAVED FILE
    // ---------------------------------------------------------------------
    var inCatalogue = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var path = "";
    try { path = doc.PathName ?? ""; } catch (Exception) { path = ""; }
    if (path.Length == 0)
        typeCatalogue = "NOT LOOKED FOR - the family is not saved, so it has no folder to hold a catalogue";
    else
    {
        var catalogue = System.IO.Path.ChangeExtension(path, ".txt");
        try
        {
            if (!System.IO.File.Exists(catalogue))
                typeCatalogue = "none beside the saved file (" + System.IO.Path.GetFileName(catalogue) + ")";
            else
            {
                var header = System.IO.File.ReadLines(catalogue).FirstOrDefault() ?? "";
                foreach (var column in header.Split(','))
                {
                    var hash = column.IndexOf("##", StringComparison.Ordinal);
                    var columnName = (hash >= 0 ? column.Substring(0, hash) : column).Trim();
                    if (columnName.Length > 0) inCatalogue.Add(columnName);
                }
                typeCatalogue = System.IO.Path.GetFileName(catalogue) + " sets " + inCatalogue.Count
                    + " parameter(s): " + string.Join(", ", inCatalogue);
            }
        }
        catch (Exception ex)
        {
            typeCatalogue = "NOT READ - " + System.IO.Path.GetFileName(catalogue) + ": " + ex.Message;
        }
    }

    // ---------------------------------------------------------------------
    // THE ANSWER
    // ---------------------------------------------------------------------
    var rows = new List<string>();
    var nothingRows = new List<string>();
    var infoRows = new List<string>();
    var leftoverRows = new List<string>();
    var materialRows = new List<string>();
    foreach (var p in all)
    {
        var name = p.Definition.Name;
        if (needle.Length > 0 && name.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0) continue;
        parameterCount++;
        var scope = "type";
        try { if (p.IsInstance) scope = "instance"; } catch (Exception) { }
        var formula = "";
        try { formula = p.Formula ?? ""; } catch (Exception) { formula = ""; }
        var head = name + " [" + kinds[name].Item2 + "/" + scope + "]"
            + (formula.Length == 0 ? "" : " (formula: " + formula + ")");
        var catalogueNote = inCatalogue.Contains(name) ? "; set by the type catalogue" : "";
        if (inUse.Contains(name))
        {
            inUseCount++;
            var uses = new List<string>();
            if (direct.ContainsKey(name)) uses.AddRange(direct[name]);
            foreach (var r in readers[name])
                uses.Add("read by the formula of \"" + r.Definition.Name + "\" = " + r.Formula);
            rows.Add(head + " - USED: " + string.Join("; ", uses) + catalogueNote);
            continue;
        }
        var line = name + " (" + why[name] + catalogueNote + ")";
        rows.Add(head + " - DRIVES NOTHING: " + why[name] + catalogueNote);
        nothingRows.Add(line);
        if (info.Contains(name)) infoRows.Add(line);
        else if (material.Contains(name)) materialRows.Add(line);
        else { leftoverRows.Add(line); leftoverCount++; }
    }

    parameterUse = string.Join("  ||  ", rows.ToArray());
    drivesNothing = string.Join("  ||  ", nothingRows.ToArray());
    informationOnly = string.Join("  ||  ", infoRows.ToArray());
    probablyLeftover = string.Join("  ||  ", leftoverRows.ToArray());
    unusedMaterials = string.Join("  ||  ", materialRows.ToArray());

    findings.Add(string.Format(culture, "family '{0}': {1} parameter(s) reported of {2} - {3} in use, {4} drive "
        + "nothing ({5} information only, {6} Material, {7} probably leftover)",
        doc.Title, parameterCount, scanned, inUseCount, nothingRows.Count, infoRows.Count,
        materialRows.Count, leftoverCount));
    if (materialRows.Count > 0)
        findings.Add("MATERIAL PARAMETER(S) NO FORM USES: " + unusedMaterials + ". They schedule a material "
            + "and paint nothing - link a form's Material to one (LINK_FAMILY_PARAMETER), or delete it.");
    if (leftoverRows.Count > 0)
        findings.Add("PROBABLY LEFTOVER: " + probablyLeftover + ". Nothing in the family reads them. A schedule "
            + "or tag in a project might - check before DELETE_FAMILY_PARAMETERS on their names.");
    else if (nothingRows.Count == 0 && parameterCount > 0)
        findings.Add("Every parameter reported drives something.");
    if (labelsSeen > 0)
        findings.Add(labelsSeen + " label(s) in this family may SHOW parameters; which ones is not read here "
            + "(REPORT_FAMILY_LABELS, on Revit 2027) - a parameter shown only by a label is listed as "
            + "driving nothing.");
    if (linksNotRead.Count > 0)
        findings.Add("NOT READ: the linked fields of " + string.Join(", ", linksNotRead.Select(n => "\"" + n + "\""))
            + " could not be read, so each is counted as used, never as driving nothing.");
    findings.Add("Type catalogue: " + typeCatalogue + ".");
    findings.Add("Nothing was changed or deleted.");
}

if (notAFamily) findings.Insert(0, "NOT a family document; 0 parameter(s) reported.");
