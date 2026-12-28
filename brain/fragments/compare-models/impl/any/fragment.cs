// NOT STANDALONE. Assumes `doc`, `otherModelPath`, `categories`,
// `parameterNames` and `maxRows` are in scope; leaves `findings`, `added`,
// `removed`, `changed`, `sameSaveVersion` and `ambiguous` behind.
//
// READ ONLY on both documents. Opens no transaction on either, and closes the
// file it opened - and only a file IT opened.
//
// VERSION 3 (2026-12-21): A FILE ALREADY OPEN IN THIS REVIT IS READ AS IT STANDS
// AND LEFT OPEN. Version 2 opened the path and closed what came back without
// saving; asked for a file the modeller already had open, Revit can hand back
// that same open document, and closing it would have thrown away unsaved work.
// INSERT_VIEWS_FROM_FILE has the same guard. And the first line says a file was
// opened only when one was.
//
// THE VERSION LINE IS READ FIRST, AND IT IS WHAT SAYS WHETHER TO BELIEVE THE
// DIFF. Same version GUID and save count means the same model at the same save -
// any difference reported after that is a fault in the comparison.
//
// MATCHED ON ElementId. A save-as preserves ids, so on a model and an earlier
// save of ITSELF the id is the identity. The earlier library's composite-key
// mode is not carried over: it reports an edited Mark as one element added and
// one removed, which is the noise a change report must not produce.
//
// OPENED DETACHED, WORKSETS CLOSED, WRONG USER ALLOWED. Every real project is
// workshared: a bare open touches the central, loading worksets costs minutes
// this does not need, and the path handed over is usually somebody's local,
// which Revit otherwise refuses. All three are harmless on a plain file.
//
// Element.VersionGuid IS REACHED BY REFLECTION AND NEVER NAMED - it does not
// exist on Revit 2020, and that is a compile error a try/catch cannot hold. The
// lookup happens once.
//
// Document.GetChangedElements IS NOT USED, though it is faster on 2023+. It
// needs an episode GUID from a previous point in time, and nothing here has
// anywhere to have recorded one.
//
// A NAME TWO PARAMETERS SHARE IS NOT READ (version 2; D-54 s3, FRAGMENT-ISSUES
// 5b-203). Element.LookupParameter hands back "the first one encountered" when
// two parameters on one element share the name, and Autodesk's reference says
// that match "is determined at random" - so the same element could read one of
// the pair in this model and the other in the earlier save, and report a
// change nobody made, or hide one somebody did. The name is counted first, on
// the element and on the type the read falls through to; a value that would
// come from a doubled name is not read and not compared: the element is in
// `ambiguous`, and the answer names the parameter in the words every reader
// of row 5b-203 uses.
//
// VERSION 4 (2026-12-28, row 5b-3030): ONE NAME IN PROPERTIES IS ONE PARAMETER. A
// duct's Middle Elevation was never compared, because Revit gives that one
// parameter back twice. The block below says which are really two; those are not
// compared, as before, and the answer says how one alone is named.

// ---- ONE NAME IN PROPERTIES IS ONE PARAMETER (row 5b-3030) ----
// Word for word the same in every card that has it;
// tests/test_one_name_one_parameter.py holds the copies together.
//
// GetParameters(name) can give the SAME parameter back twice - a duct's Middle
// Elevation - or one more that Properties does not show - a column's Base Offset
// (probed on Revit 2024). So each is taken once, by its id, and where more than
// one is left, those Properties shows decide. One is the one the modeller named.
// More than one is never chosen from (D-54 s3): all are handed back, and the card
// says so. A name found as it is spelt goes first; then `Name {BUILT_IN_NAME}`
// and `Name {GUID}` each reach one alone, or `{...}` with no name before it.
Func<Element, string, List<Parameter>> parametersNamed = (nameOwner, nameAsked) =>
{
    var eachOnce = new List<Parameter>();
    if (nameOwner == null || string.IsNullOrEmpty(nameAsked)) return eachOnce;
    foreach (var carriedOne in nameOwner.GetParameters(nameAsked))
        if (carriedOne != null && !eachOnce.Any(had => had.Id.Equals(carriedOne.Id))) eachOnce.Add(carriedOne);
    if (eachOnce.Count > 1)
    {
        var shownIds = new HashSet<ElementId>();
        try { foreach (var shownOne in nameOwner.GetOrderedParameters()) shownIds.Add(shownOne.Id); }
        catch (Exception) { shownIds.Clear(); }
        var inProperties = eachOnce.Where(had => shownIds.Contains(had.Id)).ToList();
        if (inProperties.Count > 0) eachOnce = inProperties;
    }
    if (eachOnce.Count > 0) return eachOnce;

    var textAsked = nameAsked.Trim();
    var braceAt = textAsked.LastIndexOf('{');
    if (braceAt < 0 || !textAsked.EndsWith("}")) return eachOnce;
    var insideBraces = textAsked.Substring(braceAt + 1, textAsked.Length - braceAt - 2).Trim();
    var beforeBraces = textAsked.Substring(0, braceAt).Trim();
    Guid guidAsked;
    BuiltInParameter builtInAsked;
    if (Guid.TryParse(insideBraces, out guidAsked))
    {
        var sharedOne = nameOwner.get_Parameter(guidAsked);
        if (sharedOne != null && (beforeBraces.Length == 0 || sharedOne.Definition.Name == beforeBraces))
            eachOnce.Add(sharedOne);
    }
    else if (insideBraces.Length > 0 && char.IsLetter(insideBraces[0]) && insideBraces.IndexOf(',') < 0
        && Enum.TryParse(insideBraces, false, out builtInAsked)
        && Enum.IsDefined(typeof(BuiltInParameter), builtInAsked) && builtInAsked != BuiltInParameter.INVALID)
    {
        var lookedAmong = beforeBraces.Length > 0
            ? nameOwner.GetParameters(beforeBraces) : nameOwner.Parameters.Cast<Parameter>();
        foreach (var carriedOne in lookedAmong)
        {
            var carriedAs = carriedOne.Definition as InternalDefinition;
            if (carriedAs != null && carriedAs.BuiltInParameter == builtInAsked && eachOnce.Count == 0)
                eachOnce.Add(carriedOne);
        }
    }
    return eachOnce;
};

// Of one parameter among several of a name: whose it is, and how it is named so
// that it alone is reached.
Func<Parameter, string[]> toldApart = partedOne =>
{
    var partedName = partedOne.Definition.Name;
    var partedAs = partedOne.Definition as InternalDefinition;
    if (partedAs != null && partedAs.BuiltInParameter != BuiltInParameter.INVALID)
        return new[] { "Revit's " + partedAs.BuiltInParameter, "'" + partedName + " {" + partedAs.BuiltInParameter + "}'" };
    var projectsOwn = false;
    try { projectsOwn = partedOne.Element.Document.ParameterBindings.Contains(partedOne.Definition); }
    catch (Exception) { }
    var whose = projectsOwn ? "the project's own" : "the family's own";
    return new[] { whose, partedOne.IsShared ? "'" + partedName + " {" + partedOne.GUID + "}' (" + whose + ")"
        : "(" + whose + ", which has no other name)" };
};
// ---- the end of the shared block ----

// ---- TWO OF REVIT'S OWN THAT READ THE SAME ARE ONE READING (D-164, row 5b-3130) ----
// Word for word the same in every card that READS by a name and takes it; never in
// one that writes to it. tests/test_one_name_one_parameter.py holds the copies.
//
// Every element shows two called Category, both Revit's own, both holding the same
// word. Whichever is taken, the answer is the same, so it is one value. One of the
// project's or the family's among them, or two that differ, stay refused: null here.
Func<Element, string, Parameter> builtInTwinsAgree = (twinHolder, twinName) =>
{
    try
    {
        var twinsHeld = parametersNamed(twinHolder, twinName);
        if (twinsHeld.Count < 2) return null;
        foreach (var twinOne in twinsHeld)
        {
            var twinAs = twinOne.Definition as InternalDefinition;
            if (twinAs == null || twinAs.BuiltInParameter == BuiltInParameter.INVALID) return null;
        }
        // As Revit shows it, and a number as Revit stores it too: two that only round alike differ.
        var twinReadings = twinsHeld.Select(twinOne => (twinOne.AsValueString() ?? twinOne.AsString() ?? "")
            + (twinOne.StorageType == StorageType.Double
                ? " = " + twinOne.AsDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture) : ""))
            .Distinct(StringComparer.Ordinal).ToList();
        return twinReadings.Count == 1 ? twinsHeld[0] : null;
    }
    catch (Exception) { return null; }
};
// ---- the end of the twins block ----

var findings = new List<string>();
var added = 0;
var removed = 0;
var changed = 0;
var sameSaveVersion = false;
var ambiguous = new List<ElementId>();
// What `valueOf` hands back in place of a value it would not read, and the
// names it turned down (5b-203).
const string SharedName = "(two or more parameters share this name)";
var sharedNames = new List<string>();
var waysToName = new List<string>();

Document other = null;
var openedHere = false;

// Named the way a modeller would recognise the element on a drawing, not by id
// alone. An id on its own is unusable in a change report handed to anybody.
Func<Element, string> describe = element =>
{
    if (element == null) return "(gone)";
    var categoryName = element.Category != null ? element.Category.Name : "(no category)";
    var typeName = "";
    var type = element.Document.GetElement(element.GetTypeId()) as ElementType;
    if (type != null) typeName = " / " + type.Name;
    return categoryName + typeName + " '" + element.Name + "' (id " + element.Id + ")";
};

// AsValueString FIRST, so a size reads "450x250" in each model's own units and
// no units API is named. A value that only looks different because the two files
// display different units therefore reports as different - which is honest, and
// is said in the summary.
Func<Element, string, string> valueOf = (element, parameterName) =>
{
    if (element == null) return "(gone)";
    try
    {
        Element carrier = element;
        var carried = parametersNamed(carrier, parameterName);
        if (carried.Count == 0)
        {
            carrier = element.Document.GetElement(element.GetTypeId()) as ElementType;
            carried = parametersNamed(carrier, parameterName);
        }
        // VERSION 5 (D-164, row 5b-3130): two of Revit's own that read the same are one value.
        var carriedCount = carried.Count;
        var agreed = carriedCount > 1 ? builtInTwinsAgree(carrier, parameterName) : null;
        if (carriedCount > 1 && agreed == null)
        {
            sharedNames.Add(parameterName);
            foreach (var twin in carried)
                if (waysToName.Count < 6 && !waysToName.Contains(toldApart(twin)[1])) waysToName.Add(toldApart(twin)[1]);
            return SharedName;
        }
        var parameter = agreed ?? carried.FirstOrDefault();
        if (parameter == null) return "(absent)";
        if (!parameter.HasValue) return "(blank)";

        var shown = parameter.AsValueString();
        if (!string.IsNullOrEmpty(shown)) return shown;
        if (parameter.StorageType == StorageType.String) return parameter.AsString() ?? "(blank)";
        if (parameter.StorageType == StorageType.Integer) return parameter.AsInteger().ToString();
        if (parameter.StorageType == StorageType.ElementId)
        {
            var target = element.Document.GetElement(parameter.AsElementId());
            return target == null ? "(none)" : target.Name;
        }
        return "(no readable value)";
    }
    catch (Exception) { return "(unreadable)"; }
};

if (string.IsNullOrEmpty(otherModelPath) || !System.IO.File.Exists(otherModelPath))
{
    findings.Add("There is no file at '" + (otherModelPath ?? "")
        + "', so NOTHING was compared. That is not a model with no changes");
}
else if (categories == null || categories.Count == 0)
{
    findings.Add("No categories were given, so nothing was compared. A comparison with no categories "
        + "would report a clean diff over an empty set, which reads exactly like good news");
}
else
{
    try
    {
        // ---- identity first, because it decides whether the diff means anything ----
        var thisVersion = "";
        var otherVersion = "";
        var thisSaves = -1;
        var otherSaves = -1;
        try
        {
            var stamp = Document.GetDocumentVersion(doc);
            thisVersion = stamp.VersionGUID.ToString();
            thisSaves = stamp.NumberOfSaves;
        }
        catch (Exception) { }

        var openOptions = new OpenOptions();
        openOptions.DetachFromCentralOption = DetachFromCentralOption.DetachAndPreserveWorksets;
        openOptions.AllowOpeningLocalByWrongUser = true;
        openOptions.Audit = false;
        try
        {
            openOptions.SetOpenWorksetsConfiguration(
                new WorksetConfiguration(WorksetConfigurationOption.CloseAllWorksets));
        }
        catch (Exception) { }

        var modelPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(otherModelPath);

        // ALREADY OPEN HERE - read as it is, never closed (version 3).
        var askedPath = "";
        try { askedPath = System.IO.Path.GetFullPath(otherModelPath); } catch (Exception) { askedPath = otherModelPath; }
        foreach (Document open in doc.Application.Documents)
        {
            if (open == null) continue;
            try
            {
                if (!string.IsNullOrEmpty(open.PathName) && string.Equals(
                    System.IO.Path.GetFullPath(open.PathName), askedPath, StringComparison.OrdinalIgnoreCase))
                {
                    other = open;
                    break;
                }
            }
            catch (Exception) { }
        }
        if (other != null)
        {
            findings.Add("\"" + other.Title + "\" is already open in this Revit, so it was compared as it "
                + "stands there - with any change not saved yet - and left open");
        }

        try
        {
            if (other == null)
            {
                other = doc.Application.OpenDocumentFile(modelPath, openOptions);
                openedHere = other != null;
            }
        }
        catch (Exception ex)
        {
            // THE TWO REVIT EXCEPTION TYPES ARE MATCHED BY NAME, NOT CAUGHT BY TYPE, and that is a
            // rule rather than a preference: a fragment may use only what the harness declares it
            // has in scope, and the Revit exceptions namespace is not in that list. Catching
            // the fully-qualified exception type would smuggle in a namespace the
            // executor was never told to supply - green here, missing at the PC. The type NAME is
            // the same fact and needs nothing declared. (The qualified name is not written out even
            // in this comment: tools/check-structure.py reads the whole file, and it is right to -
            // the point of the rule is that the name does not appear in brain/ at all.)
            var kind = ex.GetType().Name;

            if (kind == "CorruptModelException")
            {
                // REVIT SAYS "CORRUPT" FOR A FILE FROM ANOTHER RELEASE, and that word sends people
                // looking for damage that is not there. The header reads without opening the file.
                var savedIn = "unknown";
                var running = "unknown";
                try { savedIn = BasicFileInfo.Extract(otherModelPath).Format; } catch (Exception) { }
                try { running = doc.Application.VersionNumber; } catch (Exception) { }

                findings.Add(savedIn != "unknown" && savedIn != running
                    ? "That file was saved in Revit " + savedIn + " and this is Revit " + running
                        + " - it is a VERSION MISMATCH, not damage. Upgrade it or open it in " + savedIn
                    : "Revit reports that file as corrupt, and its header says " + savedIn
                        + " against this Revit " + running + " - so this one really does look damaged");
            }
            else if (kind == "CannotOpenBothCentralAndLocalException")
            {
                findings.Add("That file is already open in this Revit session, or its central/local "
                    + "twin is. Close it first - nothing was compared");
            }
            else
            {
                findings.Add("That file could not be opened: " + ex.Message + ". Nothing was compared");
            }
        }

        if (other != null)
        {
            try
            {
                var stamp = Document.GetDocumentVersion(other);
                otherVersion = stamp.VersionGUID.ToString();
                otherSaves = stamp.NumberOfSaves;
            }
            catch (Exception) { }

            sameSaveVersion = thisVersion.Length > 0
                && thisVersion == otherVersion
                && thisSaves == otherSaves;

            if (sameSaveVersion)
            {
                findings.Add("THESE TWO FILES ARE THE SAME MODEL AT THE SAME SAVE - same version id, "
                    + "same save count. Anything reported below as a change is a fault in this "
                    + "comparison, not a change in the model");
            }
            else if (thisVersion.Length == 0 || otherVersion.Length == 0)
            {
                findings.Add("The save stamp could not be read on one of the two files, so there is "
                    + "no check here that they are genuinely different saves");
            }
            else
            {
                findings.Add("Different saves: this model at save " + thisSaves + ", the other at save "
                    + otherSaves + ". The diff below is worth reading");
            }

            // ---- the two sets, by category ----
            var categoryIds = new List<ElementId>();
            var categoryNames = new List<string>();
            foreach (var category in categories)
            {
                if (category == null) continue;
                categoryIds.Add(category.Id);
                categoryNames.Add(category.Name);
            }

            var mine = new Dictionary<ElementId, Element>();
            var theirs = new Dictionary<ElementId, Element>();

            if (categoryIds.Count == 0)
            {
                findings.Add("Every category handed in was null, so nothing was compared");
            }
            else
            {
                var filter = new ElementMulticategoryFilter(categoryIds);

                foreach (var element in new FilteredElementCollector(doc)
                    .WherePasses(filter).WhereElementIsNotElementType())
                {
                    if (element != null) mine[element.Id] = element;
                }
                foreach (var element in new FilteredElementCollector(other)
                    .WherePasses(filter).WhereElementIsNotElementType())
                {
                    if (element != null) theirs[element.Id] = element;
                }

                // The per-element stamp, looked up ONCE. Absent on 2020, in which case every
                // element takes the full parameter walk and the summary says so.
                var versionStamp = typeof(Element).GetProperty("VersionGuid");
                var skippedByStamp = 0;

                var addedRows = new List<string>();
                var removedRows = new List<string>();
                var changedRows = new List<string>();

                foreach (var pair in mine)
                {
                    if (theirs.ContainsKey(pair.Key)) continue;
                    added++;
                    if (addedRows.Count < maxRows)
                        addedRows.Add("  ADDED    " + describe(pair.Value));
                }

                foreach (var pair in theirs)
                {
                    if (mine.ContainsKey(pair.Key)) continue;
                    removed++;
                    if (removedRows.Count < maxRows)
                        removedRows.Add("  REMOVED  " + describe(pair.Value));
                }

                foreach (var pair in mine)
                {
                    Element older = null;
                    if (!theirs.TryGetValue(pair.Key, out older) || older == null) continue;

                    if (versionStamp != null)
                    {
                        try
                        {
                            var a = versionStamp.GetValue(pair.Value, null);
                            var b = versionStamp.GetValue(older, null);
                            if (a != null && a.Equals(b)) { skippedByStamp++; continue; }
                        }
                        catch (Exception) { }
                    }

                    var differences = new List<string>();
                    foreach (var parameterName in parameterNames)
                    {
                        if (string.IsNullOrEmpty(parameterName)) continue;
                        var now = valueOf(pair.Value, parameterName);
                        var then = valueOf(older, parameterName);
                        // Not read on either side is not compared - never
                        // "unchanged", never "changed" (5b-203).
                        if (now == SharedName || then == SharedName)
                        {
                            if (!ambiguous.Contains(pair.Key)) ambiguous.Add(pair.Key);
                            continue;
                        }
                        if (now == then) continue;
                        differences.Add(parameterName + ": '" + then + "' -> '" + now + "'");
                    }

                    if (differences.Count == 0) continue;
                    changed++;
                    if (changedRows.Count < maxRows)
                    {
                        changedRows.Add("  CHANGED  " + describe(pair.Value) + " | "
                            + string.Join("; ", differences.ToArray()));
                    }
                }

                foreach (var row in addedRows) findings.Add(row);
                foreach (var row in removedRows) findings.Add(row);
                foreach (var row in changedRows) findings.Add(row);

                if (added + removed + changed > maxRows)
                {
                    findings.Add("  ... only the first " + maxRows
                        + " of each kind are listed. The counts above are complete");
                }

                findings.Add(versionStamp == null
                    ? "Every matched element took the FULL parameter walk - this Revit has no "
                        + "per-element change stamp, so nothing could be skipped"
                    : skippedByStamp + " matched element(s) were skipped as unchanged on Revit's own "
                        + "per-element stamp, without reading a parameter");

                if (sharedNames.Count > 0)
                    findings.Add(ambiguous.Count + " element(s) carry TWO OR MORE parameters called "
                        + string.Join(", ", sharedNames.Distinct().Select(n => "'" + n + "'").ToArray())
                        + " - NOT READ, because which one is meant is yours to say: "
                        + string.Join(", ", ambiguous.Take(20).Select(id => id.ToString()).ToArray())
                        + (ambiguous.Count > 20 ? ", and " + (ambiguous.Count - 20) + " more" : "")
                        + ". On the element or its type, in this model or the other. Not compared, so a change "
                        + "in one of those would not show above. Name the one meant "
                        + string.Join(" or ", waysToName.ToArray()));

                findings.Add("COVERED: " + string.Join(", ", categoryNames.ToArray())
                    + " | parameters compared: "
                    + (parameterNames.Count == 0
                        ? "NONE - so no element could be reported as changed, only added or removed"
                        : string.Join(", ", new List<string>(parameterNames).ToArray()))
                    + ". A CLEAN DIFF IS NOT A PROOF THAT NOTHING CHANGED - anything outside those "
                    + "categories, and any parameter not named, was never looked at");
            }
        }
    }
    finally
    {
        if (openedHere)
        {
            try { other.Close(false); } catch (Exception) { }
        }
    }
}

findings.Insert(0, added + " added, " + removed + " removed, " + changed
    + " changed on the parameters named. "
    + (openedHere ? "Both models were read only; the other file was opened detached and closed again"
        : other != null ? "Both models were read only; the other file was already open and stays open"
        : "NOTHING WAS COMPARED - the reason is below")
    + (sameSaveVersion ? ". READ THE SAME-SAVE WARNING BELOW BEFORE THE NUMBERS" : ""));
