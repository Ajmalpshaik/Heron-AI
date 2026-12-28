// NOT STANDALONE. Assumes `doc`, `exportFolder`, `fileName` and `scopeViewId`
// are in scope, and leaves `exportedPath`, `exporterMissing`, `problem`,
// `overwrote` and `findings` behind.
//
// VERSION 2 (2026-12-21) - THE FILE ON THE DISK IS THIS EXPORT'S. Version 1
// asked only whether a file of that name was there afterwards, so an export
// that wrote nothing over yesterday's NWC was answered with yesterday's file.
// The file's time and size are read before and after, and one that has not
// moved is not reported as exported. A file that was there and was replaced is
// said in `overwrote`. A name typed with ".nwc" on the end has it taken off, as
// EXPORT_MODEL_TO_IFC does, so it is not looked for as "x.nwc.nwc". And
// `scopeViewId` may be left out for the whole model, which is what this code
// always read a missing one as.
//
// NO TRANSACTION, and none is needed - unlike the IFC exporter this one writes
// nothing back into the document.
//
// WHY "THE EXPORTER IS NOT INSTALLED" IS ITS OWN OUTCOME.
//
// NWC export comes from a separate Autodesk add-in, so a completely healthy
// Revit can simply not have it. That is not an error in the request, in the
// model, or in this code - and it needs a different response from every other
// failure here:
//
//   the export failed          worth another try, or a different folder
//   the exporter is missing    needs an installer and probably an administrator
//
// Letting the second surface as an exception message buries the one fact that
// decides what somebody does next. So Revit is asked by name, first, and the
// answer gets its own output.

string exportedPath = "";
string problem = "";
bool exporterMissing = false;
bool overwrote = false;
// VERSION 3 (2026-12-28, FRAGMENT-ISSUES row 5b-2770): what was replaced, and
// when it was last changed, in words. Version 2 said it with `overwrote` alone.
var findings = new List<string>();

var folder = (exportFolder ?? "").Trim();
var name = (fileName ?? "").Trim();
if (name.EndsWith(".nwc", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4).Trim();

if (!OptionalFunctionalityUtils.IsNavisworksExporterAvailable())
{
    // Asked and answered before anything else is attempted. Nothing is created,
    // and the caller learns the one thing that matters.
    exporterMissing = true;
    problem = "this Revit has no Navisworks exporter installed, so NWC export "
            + "is unavailable here - it is a separate Autodesk add-in";
}
else if (folder.Length == 0) problem = "no export folder was given";
else if (name.Length == 0) problem = "no file name was given";

if (problem.Length == 0)
{
    try
    {
        if (!System.IO.Directory.Exists(folder))
        {
            System.IO.Directory.CreateDirectory(folder);
            findings.Add("The folder was not there, so it was made: '" + folder + "'");
        }
    }
    catch (Exception ex)
    {
        problem = "cannot use folder '" + folder + "': " + ex.Message;
    }
}

if (problem.Length == 0)
{
    var options = new NavisworksExportOptions();

    if (scopeViewId != null && scopeViewId != ElementId.InvalidElementId)
    {
        var scopeView = doc.GetElement(scopeViewId) as View3D;
        if (scopeView == null)
        {
            // Refused rather than silently exporting the whole model. A
            // coordination file holding far more than was asked for reaches
            // other trades before anybody notices.
            problem = "scopeViewId is not a 3D view, and exporting the whole "
                    + "model instead was not what was asked for";
        }
        else
        {
            options.ExportScope = NavisworksExportScope.View;
            options.ViewId = scopeView.Id;
        }
    }

    if (problem.Length == 0)
    {
        var expected = System.IO.Path.Combine(folder, name + ".nwc");
        // What stands there already, so the file found afterwards can be told
        // from it.
        var before = new System.IO.FileInfo(expected);
        bool existedBefore = before.Exists;
        var timeBefore = existedBefore ? before.LastWriteTimeUtc : DateTime.MinValue;
        long sizeBefore = existedBefore ? before.Length : -1;
        bool threw = false;
        try
        {
            doc.Export(folder, name, options);
        }
        catch (Exception ex)
        {
            threw = true;
            problem = "the NWC export failed: " + ex.Message;
        }

        // THE READ-BACK.
        if (!threw)
        {
            var after = new System.IO.FileInfo(expected);
            if (after.Exists && (!existedBefore || after.LastWriteTimeUtc != timeBefore || after.Length != sizeBefore))
            {
                exportedPath = expected;
                overwrote = existedBefore;
                if (overwrote)
                    findings.Add("IT REPLACED the file that was there, last changed "
                        + timeBefore.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + ". What that file held is gone");
                findings.Add("Written: " + expected + ", " + (after.Length / 1024L) + " KB");
            }
            else if (after.Exists)
                problem = "the export reported no error and did not write the file: the one at "
                        + expected + " is the one that was there before, from "
                        + after.LastWriteTime.ToString("yyyy-MM-dd HH:mm") + ". It may be open in Navisworks";
            else problem = "the export reported no error and produced no file at "
                         + expected;
        }
    }
}
