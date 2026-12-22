// NOT STANDALONE. Assumes `doc`, `elements`, `folder`, `fileName` and
// `overwrite` are in scope; leaves `created`, `overwrote`, `partsSent`,
// `componentsInFile`, `notFabrication`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16). It
// changes nothing in the model.
//
// WRITES OUTSIDE THE MODEL, so Undo does not take it back. A file already there
// is REFUSED unless `overwrite` was asked for, and the folder is never made
// here: a mistyped path is likelier than a missing one.
//
// REVIT SAYS NOTHING BACK. ExportToPCF returns no answer and skips whatever is
// not a fabrication part, so the file is the only evidence: its time and size
// are read before and after, and its components are counted against the parts
// that went in.
//
// REACHED BY REFLECTION. FabricationUtils lives in a namespace the executor
// does not import, so it is found beside FabricationPart, as
// CONVERT_TO_FABRICATION finds the converter. Revit's own refusal arrives
// wrapped by the reflection call, so it is unwrapped before it is quoted.

string created = null;
string refused = null;
var overwrote = false;
var partsSent = 0;
var componentsInFile = -1;
var notFabrication = new List<string>();
var findings = new List<string>();

var target = (folder ?? "").Trim().Trim('"').Trim();
var stem = (fileName ?? "").Trim();
if (stem.EndsWith(".pcf", StringComparison.OrdinalIgnoreCase)) stem = stem.Substring(0, stem.Length - 4).Trim();
var full = "";

var ids = new List<ElementId>();
var ducts = 0;
var hangers = 0;
var seen = new HashSet<ElementId>();
foreach (var element in elements)
{
    if (element == null || !element.IsValidObject || !seen.Add(element.Id)) continue;
    var part = element as FabricationPart;
    if (part == null)
    {
        notFabrication.Add((element.Category == null ? "Element" : element.Category.Name) + " " + element.Id
            + (element is Pipe || element is Duct ? " - a design " + (element is Pipe ? "pipe" : "duct")
                + "; Design to Fabrication turns one into fabrication parts" : ""));
        continue;
    }
    ids.Add(part.Id);
    try { if (part.DomainType == ConnectorDomainType.Hvac) ducts++; } catch (Exception) { }
    try { if (part.IsAHanger()) hangers++; } catch (Exception) { }
}

if (ids.Count == 0)
    refused = notFabrication.Count == 0
        ? "Nothing was handed in. Select the fabrication parts of the run or spool, then ask again."
        : "None of the " + notFabrication.Count + " element(s) handed in is a fabrication part, and a PCF holds nothing else. "
            + "First: " + notFabrication[0] + ".";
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
        full = System.IO.Path.Combine(target, stem + ".pcf");
    }
    catch (ArgumentException) { whole = false; }
    if (!whole)
        refused = "\"" + target + "\" is not a whole folder path. Give it from the drive on, as C:\\Spools.";
    else if (!there)
        refused = "There is no folder at " + target + ". It is not made here, because a mistyped path is likelier than a "
            + "missing one.";
    else if (System.IO.File.Exists(full) && !overwrite)
        refused = "There is already a file at " + full + ", last written "
            + System.IO.File.GetLastWriteTime(full).ToString("yyyy-MM-dd HH:mm") + ". Give another name, or ask for it to "
            + "be overwritten.";
}

System.Reflection.MethodInfo export = null;
if (refused == null)
{
    var utilities = typeof(FabricationPart).Assembly.GetType(typeof(FabricationPart).Namespace + ".Fabrication.FabricationUtils");
    if (utilities != null)
        export = utilities.GetMethod("ExportToPCF", new[] { typeof(Document), typeof(IList<ElementId>), typeof(string) });
    if (export == null)
        refused = "This Revit has no PCF export where Revit 2020 to 2027 keep it. Nothing was written.";
}

if (refused == null)
{
    partsSent = ids.Count;
    var before = new System.IO.FileInfo(full);
    var existedBefore = before.Exists;
    var timeBefore = existedBefore ? before.LastWriteTimeUtc : DateTime.MinValue;
    var sizeBefore = existedBefore ? before.Length : -1L;

    string why = null;
    try { export.Invoke(null, new object[] { doc, ids, full }); }
    catch (System.Reflection.TargetInvocationException wrapped) { why = (wrapped.InnerException ?? wrapped).Message; }
    catch (Exception ex) { why = ex.Message; }

    var after = new System.IO.FileInfo(full);
    var isNew = after.Exists
        && (!existedBefore || after.LastWriteTimeUtc != timeBefore || after.Length != sizeBefore);
    if (why != null)
        refused = "Revit did not export the PCF file: " + why
            + (isNew ? " SOMETHING WAS WRITTEN at " + full + " all the same - do not issue it." : "");
    else if (!isNew)
        refused = "Revit raised no error, and " + (after.Exists
            ? "the file at " + full + " is the one that was there before - it may be open in another program."
            : "there is no file at " + full + ".");
    else
    {
        created = full;
        overwrote = existedBefore;

        // A PCF component is a heading at the start of a line with indented
        // lines under it, and those carry its end points or its position. A
        // heading in the file's first lines (units, the pipeline's name) has
        // neither.
        try
        {
            var count = 0;
            var counted = true;
            foreach (var line in System.IO.File.ReadLines(full))
            {
                if (line.Trim().Length == 0) continue;
                if (!char.IsWhiteSpace(line[0])) { counted = false; continue; }
                var word = line.TrimStart();
                if (counted || !(word.StartsWith("END-POINT", StringComparison.OrdinalIgnoreCase)
                    || word.StartsWith("CO-ORDS", StringComparison.OrdinalIgnoreCase)
                    || word.StartsWith("CENTRE-POINT", StringComparison.OrdinalIgnoreCase))) continue;
                counted = true;
                count++;
            }
            componentsInFile = count;
        }
        catch (Exception ex) { findings.Add("The file could not be opened to look at it: " + ex.Message); }

        findings.Add("Written: " + full + ", " + (after.Length / 1024L) + " KB, from " + partsSent + " fabrication part(s)."
            + (existedBefore ? " IT REPLACED the file that was there." : ""));
        if (componentsInFile == 0)
            findings.Add("NO COMPONENT WAS RECOGNISED in the file. Open it in the isometric program before anybody relies on it.");
        else if (componentsInFile > 0 && componentsInFile != partsSent)
            findings.Add("The file holds " + componentsInFile + " component(s) where " + partsSent + " part(s) went in. A part can "
                + "be written as more than one, or left out - check it against the run before it is issued.");
        if (ducts > 0)
            findings.Add(ducts + " of the parts are ductwork. PCF is a pipework format, so look whether they are in the file.");
        if (hangers > 0)
            findings.Add(hangers + " of the parts are hangers - look whether they are in the file.");
    }
}
if (notFabrication.Count > 0 && created != null)
    findings.Add("Left out, not fabrication parts, " + notFabrication.Count + ": "
        + string.Join("; ", notFabrication.Take(10).ToArray()) + ".");
if (refused != null) findings.Add(refused);
