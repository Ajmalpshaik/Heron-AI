// NOT STANDALONE. Assumes `doc`, `folder`, `fileName` and `overwrite` are in
// scope; leaves `created`, `overwrote`, `analyticalSpaces`,
// `analyticalSurfaces`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16).
// RevitAPI.xml 2027 says of this export "This method should be called from a
// transaction", and the host already holds one.
//
// WRITES OUTSIDE THE MODEL, so Undo does not take it back. A file already there
// is REFUSED unless `overwrite` was asked for, and the folder is never made
// here: a mistyped path is likelier than a missing one.
//
// REVIT EXPORTS THE ENERGY MODEL, NOT THE BUILDING. Document.Export with
// GBXMLExportOptions works on the model's MAIN energy analytical model and
// fails without one, so a model that has none is refused in words, naming the
// tool that makes it. None is made here: it is a change to the model, and which
// Energy Settings it is built from is the modeller's.
//
// THE KIND ASKED FOR HAS TO MATCH THE KIND IT WAS BUILT AS (2020 to 2026) -
// "if the requested ExportEnergyModelType does not match the type of the main
// EnergyAnalysisDetailModel, this function will fail". Revit does not say which
// kind that is, and there is only one main model, so each kind is asked in turn
// and the one Revit takes is the one it was built as: nothing is substituted.
// Revit 2027 has no such option.
//
// THE FILE ON THE DISK IS THIS EXPORT'S. Its time and size are read before and
// after, and its first lines are looked at for the gbXML root - a call Revit
// answered "true" to is not evidence that a file is there.

string created = null;
string refused = null;
var overwrote = false;
var analyticalSpaces = 0;
var analyticalSurfaces = 0;
var findings = new List<string>();

var target = (folder ?? "").Trim().Trim('"').Trim();
var stem = (fileName ?? "").Trim();
if (stem.EndsWith(".gbxml", StringComparison.OrdinalIgnoreCase)) stem = stem.Substring(0, stem.Length - 6).Trim();
else if (stem.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) stem = stem.Substring(0, stem.Length - 4).Trim();
var full = "";

if (doc.IsFamilyDocument)
    refused = "The document in front is a family. gbXML is exported from a project.";
else if (target.Length == 0)
    refused = "No folder was given to export into.";
else if (stem.Length == 0)
    refused = "No file name was given.";
else if (stem.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
    refused = "\"" + stem + "\" cannot be a file name - it holds a character Windows does not take (\\ / : * ? \" < > |).";
else
{
    var whole = false;
    var there = false;
    try
    {
        whole = System.IO.Path.IsPathRooted(target);
        there = System.IO.Directory.Exists(target);
        full = System.IO.Path.Combine(target, stem + ".xml");
    }
    catch (ArgumentException) { whole = false; }
    if (!whole)
        refused = "\"" + target + "\" is not a whole folder path. Give it from the drive on, as C:\\Energy.";
    else if (!there)
        refused = "There is no folder at " + target + ". It is not made here, because a mistyped path is likelier than a "
            + "missing one.";
    else if (System.IO.File.Exists(full) && !overwrite)
        refused = "There is already a file at " + full + ", last written "
            + System.IO.File.GetLastWriteTime(full).ToString("yyyy-MM-dd HH:mm") + ". Give another name, or ask for it to "
            + "be overwritten.";
}

EnergyAnalysisDetailModel energy = null;
if (refused == null)
{
    try { energy = EnergyAnalysisDetailModel.GetMainEnergyAnalysisDetailModel(doc); }
    catch (Exception) { energy = null; }
    if (energy == null)
        refused = "This model has no energy model, and that is what a gbXML file is written from. Make one first - "
            + "Analyze > Create Energy Model, or CREATE_ENERGY_MODEL - look at it, then export.";
}

// A count Revit will not give is not a count of none.
var spacesRead = true;
if (refused == null)
{
    try { analyticalSpaces = energy.GetAnalyticalSpaces().Count; } catch (Exception) { spacesRead = false; }
    try { analyticalSurfaces = energy.GetAnalyticalSurfaces().Count; } catch (Exception) { analyticalSurfaces = 0; }
    if (spacesRead && analyticalSpaces == 0)
        refused = "This model's energy model has no spaces in it, so a gbXML file would carry no zones to load. Check that "
            + "the rooms or spaces are placed and bounded, make the energy model again, then export.";
}

if (refused == null)
{
    var before = new System.IO.FileInfo(full);
    var existedBefore = before.Exists;
    var timeBefore = existedBefore ? before.LastWriteTimeUtc : DateTime.MinValue;
    var sizeBefore = existedBefore ? before.Length : -1L;

    var said = new List<string>();
    var answered = false;
#if REVIT2027_OR_GREATER
    try { answered = doc.Export(target, stem, new GBXMLExportOptions()); }
    catch (Exception ex) { said.Add(ex.Message); }
#else
    var kinds = new List<ExportEnergyModelType>();
#if !(REVIT2020 || REVIT2021)
    kinds.Add(ExportEnergyModelType.AnalysisMode);
#endif
    kinds.Add(ExportEnergyModelType.BuildingElement);
    kinds.Add(ExportEnergyModelType.SpatialElement);
    foreach (var kind in kinds)
    {
        try
        {
            var options = new GBXMLExportOptions();
            options.ExportEnergyModelType = kind;
            answered = doc.Export(target, stem, options);
        }
        catch (Exception ex)
        {
            if (!said.Contains(ex.Message)) said.Add(ex.Message);
        }
        if (answered) break;
    }
#endif

    var after = new System.IO.FileInfo(full);
    var isNew = after.Exists
        && (!existedBefore || after.LastWriteTimeUtc != timeBefore || after.Length != sizeBefore);
    if (!answered)
        refused = "Revit did not export the gbXML file"
            + (said.Count == 0 ? " and gave no reason." : ": " + string.Join(" / ", said.ToArray()))
            + (isNew ? " SOMETHING WAS WRITTEN at " + full + " all the same - do not issue it." : "");
    else if (!isNew)
        refused = "Revit answered that the export went through, and " + (after.Exists
            ? "the file at " + full + " is the one that was there before - it may be open in another program."
            : "there is no file at " + full + ".");
    else
    {
        // The root of a gbXML file is on its first lines.
        var head = "";
        try
        {
            using (var reader = new System.IO.StreamReader(full))
            {
                var some = new char[4096];
                var read = reader.Read(some, 0, some.Length);
                head = new string(some, 0, Math.Max(0, read));
            }
        }
        catch (Exception ex) { findings.Add("The file could not be opened to look at it: " + ex.Message); }

        created = full;
        overwrote = existedBefore;
        if (head.Length > 0 && head.IndexOf("<gbXML", StringComparison.OrdinalIgnoreCase) < 0)
            findings.Add("The file does not begin as a gbXML file does. Open it in the load software before anybody relies on it.");
        findings.Add("Written: " + full + ", " + (after.Length / 1024L) + " KB, from the energy model in this project - "
            + (spacesRead ? analyticalSpaces.ToString() : "an uncounted number of") + " analytical space(s), " + analyticalSurfaces + " surface(s)."
            + (existedBefore ? " IT REPLACED the file that was there." : ""));
        findings.Add("A gbXML file is only as new as the energy model. If walls, rooms or Energy Settings changed since it was "
            + "made, make it again and export again - Revit does not say how old it is.");
    }
}
if (refused != null) findings.Add(refused);
