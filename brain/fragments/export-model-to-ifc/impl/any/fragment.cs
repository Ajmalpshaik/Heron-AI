// NOT STANDALONE. Assumes `doc`, `folder`, `fileName`, `schema`, `scopeViewId`,
// `withQuantities`, `categoryMapping` and `parameterMapping` are in scope;
// leaves `created`, `refused`, `overwrote` and `mappingUsed` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). It does not need one to write a
// file, and it does not open one.
//
// WRITES OUTSIDE THE MODEL, so it cannot be undone in Revit - same class as
// EXPORT_VIEWS_TO_DWG. A file of the same name is OVERWRITTEN silently, so the
// collision is detected and REPORTED. It is not refused: re-exporting over
// yesterday's IFC is the normal way this job is done, and refusing would make
// the fragment useless for its actual use.
//
// VERSION 2: THE SCHEMA IS TYPED BY NAME AND RESOLVED AGAINST THE RUNNING
// REVIT. Version 1 took an IFCVersion value, which the request binder refuses
// on purpose, so the card could not run at all (row 5b-1402: both legs
// `bad_request_value` on Revit 2020). The enumeration has gained members across
// releases - IFC4x3 and IFCSG are on 2024 and not 2020 - so no member is named
// in this code: the name typed is matched against the names the RUNNING
// Revit's IFCVersion holds (Enum.GetNames), ignoring capitals, spaces, dots and
// a missing "IFC" in front - "IFC 2x3", "ifc2x3" and "2x3" are IFC2x3. A name
// this release has not got is refused, listing the ones it has. "Default" is
// refused too: the schema is the deliverable and is never defaulted.
//
// A WRONG SCHEMA IS THE SILENT FAILURE THIS FRAGMENT EXISTS TO PREVENT. Hand a
// recipient expecting 2x3 an IFC 4 file and it OPENS, shows geometry, and has
// properties missing or renamed. It reads as a bad model rather than a wrong
// format, and the argument that follows is about the modelling.
//
// THE VIEW IS THE SCOPE, AND OMITTING IT IS A REAL CHOICE. With no view the
// whole model goes - every workset, every design option. Most submissions want
// one discipline or one level, which is a 3D view, and that is why the id is
// asked for rather than assumed absent.
//
// VERSION 3: A MAPPING TEMPLATE BY ITS NAME. Revit 2025 put the category
// mapping templates saved in a project in the API (IFCCategoryTemplate), and
// Revit 2026 the parameter mapping ones (IFCParameterTemplate). IFCExportOptions
// has no place for either - each is a setting of the DOCUMENT, its active
// template - so the one named is made active, READ BACK, the file is written,
// and what was active before is put back, whether or not the export went
// through. Both classes are found by name, so the card runs on every release
// and refuses in words where a release has not got one. Left out, nothing about
// mapping is touched and the export is version 2's to the letter. That the
// installed IFC exporter follows the active template when a file is written
// from code is NOT MEASURED - NEEDS REAL REVIT.

string created = null;
string refused = null;
var overwrote = false;
var mappingUsed = "";

var target = (folder ?? "").Trim();
var stem = (fileName ?? "").Trim();

if (target.Length == 0)
{
    refused = "no folder was given to export into";
}
else if (!System.IO.Directory.Exists(target))
{
    // Not created here, for the same reason EXPORT_VIEWS_TO_DWG does not: a
    // mistyped path is likelier than a missing one, and inventing it puts the
    // submission somewhere nobody looks.
    refused = string.Format("there is no folder at \"{0}\"", target);
}
else if (stem.Length == 0)
{
    refused = "no file name was given";
}
else
{
    // Revit appends the extension itself, so a name carrying one would produce
    // "model.ifc.ifc".
    if (stem.ToLowerInvariant().EndsWith(".ifc")) stem = stem.Substring(0, stem.Length - 4);

    var full = System.IO.Path.Combine(target, stem + ".ifc");
    var existedBefore = System.IO.File.Exists(full);

    var said = (schema ?? "").Trim();
    var key = new string(said.Where(c => c != ' ' && c != '.' && c != '-' && c != '_').ToArray());
    if (key.Length > 0 && !key.StartsWith("IFC", StringComparison.OrdinalIgnoreCase)) key = "IFC" + key;
    var known = Enum.GetNames(typeof(IFCVersion)).Where(n => n != "Default").ToList();
    string member = known.FirstOrDefault(n => string.Equals(n, key, StringComparison.OrdinalIgnoreCase));
    if (said.Length == 0)
        refused = "no IFC schema was given - it is the deliverable and is never assumed. This Revit offers: "
                + string.Join(", ", known);
    else if (string.Equals(said, "Default", StringComparison.OrdinalIgnoreCase))
        refused = "\"Default\" is not a schema - name the one the recipient asked for. This Revit offers: "
                + string.Join(", ", known);
    else if (member == null)
        refused = string.Format("\"{0}\" is not an IFC schema this Revit has. It offers: {1}", said,
                string.Join(", ", known));

    var options = new IFCExportOptions();
    if (member != null) options.FileVersion = (IFCVersion)Enum.Parse(typeof(IFCVersion), member);

    // Off by default in Revit, and an IFC without them looks complete and
    // carries no volumes or areas - so a quantity take-off downstream has
    // nothing to work from and nobody finds out until it is opened.
    options.ExportBaseQuantities = withQuantities;

    // InvalidElementId is how the API is told "the whole model". Passing a
    // view id limits the export to what that view shows, which is how a
    // discipline-only or level-only IFC is produced.
    if (refused == null && scopeViewId != null && scopeViewId != ElementId.InvalidElementId)
    {
        var scope = doc.GetElement(scopeViewId) as View3D;

        // A plan view cannot scope an IFC - the export is of a 3D model, and
        // handing it a plan silently exports everything, which is the wrong
        // deliverable with no sign anything went wrong.
        if (scope == null)
        {
            refused = "the scope view must be a 3D view. A plan cannot limit an IFC, and "
                    + "passing one exports the WHOLE model with nothing to show it did";
        }
        else
        {
            options.FilterViewId = scope.Id;
        }
    }

    // VERSION 3. Each mapping named: its class, the template, and what was active.
    var kinds = new[] { "IFCCategoryTemplate", "IFCParameterTemplate" };
    var words = new[] { "category mapping", "parameter mapping" };
    var since = new[] { "2025", "2026" };
    var asked = new[] { (categoryMapping ?? "").Trim(), (parameterMapping ?? "").Trim() };
    var classes = new Type[2];
    var named = new Element[2];
    var previous = new Element[2];
    for (var i = 0; i < 2 && refused == null; i++)
    {
        if (asked[i].Length == 0) continue;
        classes[i] = typeof(IFCExportOptions).Assembly.GetType(typeof(Document).Namespace + "." + kinds[i]);
        if (classes[i] == null)
        {
            refused = string.Format("this Revit has no {0} templates that a tool can choose - Revit {1} brought them. "
                    + "Leave the {0} out, or set it in File > Export > IFC. Nothing was exported", words[i], since[i]);
            continue;
        }
        var one = new object[] { doc };
        var names = (classes[i].GetMethod("ListNames", new[] { typeof(Document) }).Invoke(null, one)
                as System.Collections.IEnumerable ?? new string[0]).Cast<object>().Select(n => n.ToString()).ToList();
        // The name exactly first, then ignoring capitals when only one is meant.
        var near = names.Where(n => string.Equals(n, asked[i], StringComparison.OrdinalIgnoreCase)).ToList();
        var exact = names.Contains(asked[i]) ? asked[i] : near.Count == 1 ? near[0] : null;
        if (exact != null)
            named[i] = classes[i].GetMethod("FindByName", new[] { typeof(Document), typeof(string) })
                .Invoke(null, new object[] { doc, exact }) as Element;
        if (named[i] == null)
        {
            refused = string.Format("this model has no {0} template named \"{1}\". It has: {2}. Nothing was exported",
                    words[i], asked[i], names.Count == 0 ? "none" : string.Join(", ", names));
            continue;
        }
        previous[i] = classes[i].GetMethod("GetActiveTemplate", new[] { typeof(Document) }).Invoke(null, one) as Element;
    }

    // Makes `template` the active one of its kind, or none when it is null, and
    // READS IT BACK. SetActiveTemplate took the document until 2026 and takes
    // nothing from 2026 on, so whichever this Revit has is called.
    Func<int, Element, bool> makeActive = (i, template) =>
    {
        var one = new object[] { doc };
        if (template == null)
            classes[i].GetMethod("ResetActiveTemplate", new[] { typeof(Document) }).Invoke(null, one);
        else
        {
            var bare = classes[i].GetMethod("SetActiveTemplate", Type.EmptyTypes);
            if (bare != null) bare.Invoke(template, null);
            else classes[i].GetMethod("SetActiveTemplate", new[] { typeof(Document) }).Invoke(template, one);
        }
        var now = classes[i].GetMethod("GetActiveTemplate", new[] { typeof(Document) }).Invoke(null, one) as Element;
        return template == null ? now == null : now != null && now.Id == template.Id;
    };

    if (refused == null)
    {
        var switched = new List<int>();
        var notes = new List<string>();
        try
        {
            for (var i = 0; i < 2 && refused == null; i++)
            {
                if (named[i] == null) continue;
                if (previous[i] == null || previous[i].Id != named[i].Id)
                {
                    switched.Add(i);
                    if (!makeActive(i, named[i]))
                        refused = string.Format("the {0} template \"{1}\" was asked for and Revit did not make it the "
                                + "active one. Nothing was exported", words[i], named[i].Name);
                }
                if (refused == null)
                    notes.Add(string.Format("{0} \"{1}\" active for the export", words[i], named[i].Name));
            }

            // Version 2: `overwrote` only when the export ran - a refusal replaced nothing.
            if (refused == null)
            {
                if (doc.Export(target, stem, options)) { created = full; overwrote = existedBefore; }
                else refused = "Revit declined the export - the commonest cause is the IFC "
                             + "exporter add-in not being installed on this machine";
            }
        }
        catch (System.Reflection.TargetInvocationException wrapped)
        {
            refused = "Revit refused the mapping template - " + (wrapped.InnerException ?? wrapped).Message
                    + ". Nothing was exported";
        }
        finally
        {
            // Put back whatever happened: the modeller asked for a file, not for
            // the model's own mapping to change.
            foreach (var i in switched)
            {
                var was = previous[i] == null ? "none" : "\"" + previous[i].Name + "\"";
                var back = false;
                try { back = makeActive(i, previous[i]); }
                catch (System.Reflection.TargetInvocationException) { back = false; }
                notes.Add(back
                    ? string.Format("the model's active {0} put back to {1}", words[i], was)
                    : string.Format("THE MODEL'S ACTIVE {0} WAS NOT PUT BACK - it was {1}; Undo, or set it in "
                            + "File > Export > IFC", words[i].ToUpperInvariant(), was));
            }
            mappingUsed = string.Join("; ", notes);
        }
    }
}
