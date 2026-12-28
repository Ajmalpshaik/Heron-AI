// NOT STANDALONE. Assumes `doc`, `elements`, `exportFolder` and
// `combinedFileName` are in scope, and leaves `exported`, `notExported`,
// `folderProblem` and `exportProblem` behind.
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

var folder = (exportFolder ?? "").Trim();
var name = (combinedFileName ?? "").Trim();
// VERSION 2: Revit adds the ".pdf" itself.
if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
    name = name.Substring(0, name.Length - 4).Trim();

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
else if (name.Length == 0) folderProblem = "no file name was given";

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

if (folderProblem.Length > 0)
{
    foreach (var sheet in sheets) notExported.Add(sheet.Id);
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
}

// Why no PDF was written, in words (version 3, row 5b-2744).
var refused = exported.Count > 0 ? "" : folderProblem.Length > 0 ? "Nothing was exported: " + folderProblem + "."
    : exportProblem.Length > 0 ? exportProblem + "."
    : notExported.Count > 0 ? "Nothing was exported: none of the " + notExported.Count + " element(s) handed in is a sheet that prints."
    : "";
