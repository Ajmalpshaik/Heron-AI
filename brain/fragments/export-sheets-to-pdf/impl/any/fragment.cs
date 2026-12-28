// NOT STANDALONE. Assumes `doc`, `elements`, `exportFolder`, `combinedFileName`
// and `fileNaming` are in scope, and leaves `exported`, `notExported`,
// `folderProblem`, `exportProblem`, `overwrote`, `findings` and `refused` behind.
//
// VERSION 5 (2026-12-28, row 5b-3144) - `fileNaming` says how the files of a file
// for each sheet are named; left out, "number - name", as version 4.
//
// VERSION 4 (2026-12-28, row 5b-2914) - A FILE FOR EACH SHEET. `combinedFileName`
// left out, empty or "none" is one PDF for each sheet, "number - name", by Revit's
// own naming rule. A character Windows does not take in a file name becomes a
// dash; what Revit makes of one in the rule is not known, so such a sheet goes out
// alone, under a name given to it. What was written is read off the folder: a
// sheet with no file is named, and so is a file that was there before and is
// written over - as before, in both ways of exporting. A name given is one file
// for all the sheets, as version 3.
//
// VERSION 2 (2026-12-21) - AN OLD PDF IS NOT A NEW EXPORT. Version 1 counted
// any file of that name as exported, so the PDF of the last issue came back as
// this one when Revit wrote nothing. A file that was there before now counts
// only if this run rewrote it, and `exportProblem` says why there is none.
//
// NO TRANSACTION - export is document I/O, not a model edit.
//
// THE PRINTER ROUTE IS NOT HERE, ON PURPOSE.
//
// The other way to reach a PDF is to drive a virtual printer through
// PrintManager and submit a print job. On a real office machine the installed
// printer list holds physical copiers alongside the PDF drivers, and selecting
// the wrong one spends somebody else's paper on a shared device. That is an
// outward effect that cannot be undone and that nobody asked for.
//
// So this fragment uses the export API only, and its declared release range is
// NARROWED to the releases that carry it rather than widened by a fallback that
// can print. Refusing an old release is honest. Quietly printing is not.
//
// The read-back is the filesystem, for the same reason as the DWG export: the
// export call returns a bool, and a bool is a claim about the call rather than
// about the drive.

var exported = new List<string>();
var notExported = new List<ElementId>();
string folderProblem = "";
string exportProblem = "";
var overwrote = new List<string>();
var findings = new List<string>();

var folder = (exportFolder ?? "").Trim();
var name = (combinedFileName ?? "").Trim();
var each = name.Length == 0 || name.Equals("none", StringComparison.OrdinalIgnoreCase);
// VERSION 2: Revit adds the ".pdf" itself.
if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
    name = name.Substring(0, name.Length - 4).Trim();
var naming = (fileNaming ?? "").Replace(" ", "").ToLowerInvariant();
var namingAsked = naming.Length > 0;
if (!namingAsked) naming = "number-name";

var sheets = new List<ViewSheet>();
foreach (var element in elements)
{
    var sheet = element as ViewSheet;
    // A placeholder carries no titleblock and prints nothing. Reported by id
    // rather than dropped, so a short PDF set is explainable.
    if (element == null) continue;
    if (sheet == null || sheet.IsPlaceholder) notExported.Add(element.Id);
    else sheets.Add(sheet);
}

if (folder.Length == 0) folderProblem = "no export folder was given";
else if (!each && name.Length == 0) folderProblem = "no file name was given";
else if (!new[] { "number-name", "name-number", "name", "number" }.Contains(naming))
    folderProblem = "\"" + fileNaming.Trim() + "\" is no way to name the files. Give fileNaming as \"number - name\" (what it is left out), "
        + "\"name - number\", \"name\" or \"number\"";

if (folderProblem.Length == 0)
{
    try
    {
        if (!System.IO.Directory.Exists(folder))
            System.IO.Directory.CreateDirectory(folder);
    }
    catch (Exception ex)
    {
        folderProblem = "cannot use folder '" + folder + "': " + ex.Message;
    }
}

Func<string, DateTime, string> replacedFile = (file, last) => "'" + System.IO.Path.GetFileName(file) + "', last changed "
    + last.ToLocalTime().ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);

if (folderProblem.Length > 0)
{
    foreach (var sheet in sheets) notExported.Add(sheet.Id);
}
else if (each && sheets.Count > 0)
{
    // ---- version 4: one file for each sheet ----------------------------------
    // Written out, and not asked of Path: these nine are what Windows refuses.
    const string notInAName = "\\/:*?\"<>|";
    var problems = new List<string>();
    var nameOf = new Dictionary<ElementId, string>();
    var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var byRule = new List<ElementId>();
    var alone = new List<ViewSheet>();
    // What a file name is made of, in its order (version 5).
    var made = naming == "name" ? new[] { BuiltInParameter.SHEET_NAME }
        : naming == "number" ? new[] { BuiltInParameter.SHEET_NUMBER }
        : naming == "name-number" ? new[] { BuiltInParameter.SHEET_NAME, BuiltInParameter.SHEET_NUMBER }
        : new[] { BuiltInParameter.SHEET_NUMBER, BuiltInParameter.SHEET_NAME };
    foreach (var sheet in sheets)
    {
        if (nameOf.ContainsKey(sheet.Id)) continue;
        var asDrawn = string.Join(" - ", made.Select(p => p == BuiltInParameter.SHEET_NUMBER ? sheet.SheetNumber : sheet.Name).ToArray());
        var clean = new string(asDrawn.Select(c => notInAName.IndexOf(c) >= 0 || char.IsControl(c) ? '-' : c).ToArray()).Trim();
        nameOf[sheet.Id] = clean;
        // Two sheets that come to one name: the second would write over the first.
        if (!taken.Add(clean))
        {
            notExported.Add(sheet.Id);
            problems.Add("Sheet " + sheet.SheetNumber + ", '" + sheet.Name + "', comes to the same file name as another sheet, '" + clean
                + "', and was left out" + (naming == "name" ? ". fileNaming \"number - name\" keeps the two apart" : ""));
        }
        else if (clean == asDrawn) byRule.Add(sheet.Id);
        else alone.Add(sheet);
    }

    // The folder before, and what is new or changed in it after: the evidence.
    var before = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    Func<List<System.IO.FileInfo>> pdfsThere = () => new System.IO.DirectoryInfo(folder).GetFiles("*.pdf").ToList();
    try { foreach (var file in pdfsThere()) before[file.Name] = file.LastWriteTimeUtc; }
    catch (Exception ex) { problems.Add("The folder could not be read before the export: " + ex.Message); }

    if (byRule.Count > 0)
    {
        try
        {
            var options = new PDFExportOptions();
            options.Combine = false;
            // One sheet that fails does not keep the rest back; it is named below.
            options.StopOnError = false;
            var rule = new List<TableCellCombinedParameterData>();
            for (var i = 0; i < made.Length; i++)
            {
                var part = TableCellCombinedParameterData.Create();
                part.CategoryId = new ElementId(BuiltInCategory.OST_Sheets);
                part.ParamId = new ElementId(made[i]);
                part.Prefix = "";
                part.Suffix = "";
                part.Separator = i + 1 < made.Length ? " - " : "";
                rule.Add(part);
            }
            options.SetNamingRule(rule);
            if (!doc.Export(folder, byRule, options)) problems.Add("Revit answered no to the export, and gave no reason");
        }
        catch (Exception ex) { problems.Add("Revit refused the export: " + ex.Message); }
    }
    foreach (var sheet in alone)
    {
        try
        {
            var options = new PDFExportOptions();
            options.Combine = true;
            options.FileName = nameOf[sheet.Id];
            doc.Export(folder, new List<ElementId> { sheet.Id }, options);
        }
        catch (Exception ex) { problems.Add("Revit refused '" + nameOf[sheet.Id] + "': " + ex.Message); }
    }

    var written = new List<System.IO.FileInfo>();
    try
    {
        written = pdfsThere().Where(f => !before.ContainsKey(f.Name) || before[f.Name] != f.LastWriteTimeUtc)
            .OrderBy(f => f.Name).ToList();
    }
    catch (Exception ex) { problems.Add("The folder could not be read after the export: " + ex.Message); }
    foreach (var file in written)
    {
        exported.Add(file.FullName);
        if (before.ContainsKey(file.Name)) overwrote.Add(replacedFile(file.Name, before[file.Name]));
    }

    // A run of spaces in a sheet's name is one space here: a file is not lost over it.
    Func<string, string> plainly = text => string.Join(" ", text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
    var got = new HashSet<string>(written.Select(f => plainly(System.IO.Path.GetFileNameWithoutExtension(f.Name))),
        StringComparer.OrdinalIgnoreCase);
    var without = byRule.Concat(alone.Select(s => s.Id)).Where(id => !got.Contains(plainly(nameOf[id]))).ToList();
    notExported.AddRange(without);
    if (without.Count > 0)
    {
        var stillOld = without.Where(id => before.ContainsKey(nameOf[id] + ".pdf")).ToList();
        problems.Add("No new file for " + without.Count + " sheet(s): '"
            + string.Join("', '", without.Select(id => nameOf[id]).ToArray()) + "'");
        if (stillOld.Count > 0)
            problems.Add(stillOld.Count + " of them still has the OLD file there, not rewritten: '"
                + string.Join("', '", stillOld.Select(id => nameOf[id]).ToArray()) + "'. Close it if it is open, and export again");
        var others = written.Count - (byRule.Count + alone.Count - without.Count);
        if (others > 0)
            problems.Add(others + " file(s) came with other names than the sheets' own. They are in the list: look at them");
    }
    exportProblem = string.Join(". ", problems.ToArray());
    findings.Add(string.Format("One PDF for each sheet: {0} of {1} sheet(s) have a file",
        byRule.Count + alone.Count - without.Count, nameOf.Count));
    // One name read off the folder, never the one that was meant.
    var shown = byRule.Concat(alone.Select(s => s.Id)).Where(id => !without.Contains(id)).Select(id => nameOf[id]).FirstOrDefault();
    if (shown != null)
        findings.Add("Each file is named \"" + naming.Replace("-", " - ") + "\", as \"" + shown + ".pdf\""
            + (namingAsked ? "" : ": nobody chose, so this is the default. fileNaming takes \"name - number\", \"name\" or \"number\" too"));
}
else if (sheets.Count > 0)
{
    var options = new PDFExportOptions();
    options.Combine = true;

    var ids = new List<ElementId>();
    foreach (var sheet in sheets) ids.Add(sheet.Id);

    var expected = "";
    var wasThere = false;
    var writtenBefore = DateTime.MinValue;
    var said = false;
    try
    {
        // Inside the try: a name with a character Revit does not allow throws.
        options.FileName = name;
        expected = System.IO.Path.Combine(folder, name + ".pdf");
        wasThere = System.IO.File.Exists(expected);
        if (wasThere) writtenBefore = System.IO.File.GetLastWriteTimeUtc(expected);
        said = doc.Export(folder, ids, options);
    }
    catch (Exception ex)
    {
        exportProblem = "Revit refused the export: " + ex.Message;
    }

    // THE READ-BACK. A bool - or the absence of an exception - is a claim about
    // the call. A file that is there, and was not before this run or has been
    // written since, is the only evidence the set exists.
    var there = expected.Length > 0 && System.IO.File.Exists(expected);
    if (exportProblem.Length == 0 && there
        && (!wasThere || System.IO.File.GetLastWriteTimeUtc(expected) != writtenBefore))
    {
        exported.Add(expected);
        if (wasThere) overwrote.Add(replacedFile(expected, writtenBefore));
    }
    else
    {
        if (exportProblem.Length == 0 && !there)
            exportProblem = (said ? "Revit said it exported" : "Revit exported nothing and gave no reason")
                + ", and there is no file at " + expected;
        if (there)
            exportProblem += (exportProblem.Length == 0 ? "" : ". ") + "The file at " + expected
                + " is still the OLD one, it was not rewritten. Close it if it is open, and export again";
        foreach (var sheet in sheets) notExported.Add(sheet.Id);
    }
    if (namingAsked)
        findings.Add("fileNaming does not apply: all the sheets go into one file, which has the name given, \"" + name + "\"");
}

if (overwrote.Count > 0)
    findings.Insert(0, "REPLACED " + overwrote.Count + " file(s) that were there: " + string.Join("; ", overwrote.ToArray())
        + ". What they held is gone");

// Why no PDF was written, in words (version 3, row 5b-2744).
var refused = exported.Count > 0 ? "" : folderProblem.Length > 0 ? "Nothing was exported: " + folderProblem + "."
    : exportProblem.Length > 0 ? exportProblem + "."
    : notExported.Count > 0 ? "Nothing was exported: none of the " + notExported.Count + " element(s) handed in is a sheet that prints."
    : "";
