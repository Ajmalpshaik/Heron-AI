// NOT STANDALONE. Assumes `doc`, `views`, `format`, `folder`, `fileName`,
// `setupName`, `units`, `overwrite` and `fileNaming` are in scope; leaves `created`,
// `overwrote`, `notExported`, `alsoWritten`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16).
// RevitAPI.xml says the DWF export throws "when the current document is not
// modifiable", and the host already holds one.
//
// WRITES OUTSIDE THE MODEL, so Undo does not take it back. Every file name is
// worked out before the first export, and one that is already there refuses the
// WHOLE run unless `overwrite` was asked for: a half-exported set is worse than
// none. The folder is never made - a mistyped path is likelier than a missing
// one.
//
// THE FILE HOLDS WHAT THE VIEW SHOWS. A hidden category, a section box, a
// workset switched off - all of it is missing from the file too, and nothing in
// the file says so. The answer does.
//
// ONE VIEW, ONE FILE - except DWF and DWFx, which are made to carry a set: every
// view goes into one file. A DGN is asked for merged, so a sheet does not leave
// a file per viewport beside it.
//
// THE FILE ON THE DISK IS THIS EXPORT'S. The folder is read before and after
// each export, so a file Revit named differently is found and one that did not
// move is not called exported.

var created = new List<string>();
var overwrote = new List<string>();
var notExported = new List<string>();
var alsoWritten = new List<string>();
var findings = new List<string>();
string refused = null;

var year = doc.Application.VersionNumber;
var target = (folder ?? "").Trim().Trim('"').Trim();
var named = (fileName ?? "").Trim();
var setup = (setupName ?? "").Trim();
var unitWord = (units ?? "").Trim().ToLowerInvariant();

var kind = (format ?? "").Trim().TrimStart('.').ToLowerInvariant();
if (kind == "stp") kind = "step";
if (kind == "acis") kind = "sat";
if (kind == "microstation") kind = "dgn";

// What each format's file ends in. The first is the one a message names.
var endings = new Dictionary<string, string[]>
{
    { "step", new[] { ".stp", ".step" } },
    { "stl", new[] { ".stl" } },
    { "obj", new[] { ".obj" } },
    { "sat", new[] { ".sat" } },
    { "dgn", new[] { ".dgn" } },
    { "dwf", new[] { ".dwf" } },
    { "dwfx", new[] { ".dwfx" } },
};
var solid = kind == "step" || kind == "stl" || kind == "obj" || kind == "sat";
var together = kind == "dwf" || kind == "dwfx";
var takesUnits = kind == "step" || kind == "stl" || kind == "obj";

if (!endings.ContainsKey(kind))
    refused = "\"" + (format ?? "").Trim() + "\" is not a format this exports. It does STEP, STL, OBJ, SAT, DGN, DWF and "
        + "DWFx. DWG, FBX, IFC, NWC, PDF and pictures each have a tool of their own.";
#if REVIT2020
else if (kind == "stl")
    refused = "Revit " + year + " cannot export STL by itself - that came with Revit 2021. SAT and FBX can be exported from it.";
#endif
#if REVIT2020 || REVIT2021
else if (kind == "obj")
    refused = "Revit " + year + " cannot export OBJ - that came with Revit 2022. SAT and FBX can be exported from it.";
#endif
#if !REVIT2025_OR_GREATER
else if (kind == "step")
    refused = "Revit " + year + " cannot export STEP - that came with Revit 2025. SAT can be exported from it, and most "
        + "programs that open STEP open SAT.";
#endif

// The name, without the ending it may have been typed with.
if (refused == null)
    foreach (var ending in endings[kind].Concat(new[] { "." + kind }))
        if (named.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
        {
            named = named.Substring(0, named.Length - ending.Length).Trim();
            break;
        }

if (refused == null)
{
    if (target.Length == 0)
        refused = "No folder was given to export into.";
    else if (named.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
        refused = "\"" + named + "\" cannot be a file name - it holds a character Windows does not take (\\ / : * ? \" < > |).";
    else
    {
        var whole = false;
        var there = false;
        try
        {
            whole = System.IO.Path.IsPathRooted(target);
            there = System.IO.Directory.Exists(target);
        }
        catch (ArgumentException) { whole = false; }
        if (!whole)
            refused = "\"" + target + "\" is not a whole folder path. Give it from the drive on, as C:\\Exports.";
        else if (!there)
            refused = "There is no folder at " + target + ". It is not made here, because a mistyped path is likelier than a "
                + "missing one.";
    }
}

// VERSION 2 (2026-12-28, row 5b-3144): how a sheet's own file is named.
var naming = (fileNaming ?? "").Replace(" ", "").ToLowerInvariant();
if (naming.Length == 0) naming = "number-name";
if (refused == null && !new[] { "number-name", "name-number", "name", "number" }.Contains(naming))
    refused = "\"" + fileNaming.Trim() + "\" is no way to name the files. Give fileNaming as \"number - name\" (what it is left out), "
        + "\"name - number\", \"name\" or \"number\".";

// Millimetres and metres are not a detail: an STL carries no unit at all, so
// the program that opens it takes the numbers as they are.
var unit = ExportUnit.Default;
if (refused == null && unitWord.Length > 0)
{
    if (unitWord == "mm" || unitWord.StartsWith("millimet")) unit = ExportUnit.Millimeter;
    else if (unitWord == "cm" || unitWord.StartsWith("centimet")) unit = ExportUnit.Centimeter;
    else if (unitWord == "m" || unitWord.StartsWith("met")) unit = ExportUnit.Meter;
    else if (unitWord == "in" || unitWord.StartsWith("inch")) unit = ExportUnit.Inch;
    else if (unitWord == "ft" || unitWord == "foot" || unitWord == "feet") unit = ExportUnit.Foot;
    else refused = "\"" + unitWord + "\" is not a unit this exports in. Give mm, cm, m, inch or foot.";
}
if (refused == null && unitWord.Length > 0 && !takesUnits)
    findings.Add("Units cannot be chosen for " + kind.ToUpperInvariant() + ", so \"" + unitWord + "\" was not used.");

DGNExportOptions dgn = null;
if (refused == null && kind == "dgn")
{
    if (string.Equals(setup, "default", StringComparison.OrdinalIgnoreCase)) dgn = new DGNExportOptions();
    else
    {
        var have = new List<string>();
        try { have.AddRange(DGNExportOptions.GetPredefinedSetupNames(doc)); } catch (Exception) { }
        var exact = have.FirstOrDefault(n => string.Equals(n, setup, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
            try { dgn = DGNExportOptions.GetPredefinedOptions(doc, exact); } catch (Exception) { dgn = null; }
        if (dgn == null)
            refused = (setup.Length == 0
                    ? "Name the DGN export setup to use - the levels and line styles come from it."
                    : "This project has no DGN export setup called \"" + setup + "\".")
                + (have.Count == 0 ? " It has none at all." : " It has: " + string.Join(", ", have) + ".")
                + " Or say \"default\" for Revit's own settings.";
    }
    if (dgn != null) dgn.MergedViews = true;
}

// ---- which of the views this format takes ---------------------------------
var usable = new List<View>();
if (refused == null)
{
    var seen = new HashSet<ElementId>();
    foreach (var view in views)
    {
        if (view == null || !seen.Add(view.Id)) continue;
        var printable = false;
        try { printable = view.CanBePrinted; } catch (Exception) { }
        if (view.IsTemplate)
            notExported.Add("\"" + view.Name + "\" is a view template, not a view.");
        else if (solid && !(view is View3D))
            notExported.Add("\"" + view.Name + "\" is not a 3D view, and " + kind.ToUpperInvariant() + " takes nothing else.");
        else if (!printable)
            notExported.Add("\"" + view.Name + "\" cannot be printed, so Revit will not export it - a schedule cannot, for one.");
        else usable.Add(view);
    }
    if (usable.Count == 0)
        refused = notExported.Count == 0 ? "No view was given to export."
            : "Nothing was exported: " + string.Join(" ", notExported.Take(5).ToArray());
    else if (together && usable.Count > 1 && named.Length == 0)
        refused = "Several views go into one " + kind.ToUpperInvariant() + " file. Give the file a name.";
}

// ---- the names, all of them, before anything is written -------------------
var stems = new List<string>();
var sets = new List<List<View>>();
if (refused == null)
{
    Func<string, string> clean = text =>
    {
        var plain = string.IsNullOrEmpty(text) ? "view" : text;
        foreach (var bad in System.IO.Path.GetInvalidFileNameChars()) plain = plain.Replace(bad, '-');
        return plain.Trim();
    };
    Func<View, string> own = view =>
    {
        var sheet = view as ViewSheet;
        // VERSION 2: a sheet's as `fileNaming` says.
        return clean(sheet == null || naming == "name" ? view.Name : naming == "number" ? sheet.SheetNumber
            : naming == "name-number" ? sheet.Name + " - " + sheet.SheetNumber : sheet.SheetNumber + " - " + sheet.Name);
    };

    if (together)
    {
        stems.Add(named.Length > 0 ? named : own(usable[0]));
        sets.Add(usable);
    }
    else
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var view in usable)
        {
            var stem = named.Length == 0 ? own(view) : usable.Count == 1 ? named : named + " - " + own(view);
            var first = stem;
            for (var n = 2; !taken.Add(stem); n++) stem = first + " (" + n + ")";
            var alike = view as ViewSheet;
            if (alike != null && stem != first)
                findings.Add("Another drawing here comes to \"" + first + "\" too, so the file of sheet " + alike.SheetNumber + " is \"" + stem + "\".");
            stems.Add(stem);
            sets.Add(new List<View> { view });
        }
    }

    // An OBJ may leave its materials beside it, under the same name.
    var watched = kind == "obj" ? endings[kind].Concat(new[] { ".mtl" }).ToArray() : endings[kind];
    var standing = new List<string>();
    foreach (var stem in stems)
        foreach (var ending in watched)
        {
            var full = System.IO.Path.Combine(target, stem + ending);
            if (System.IO.File.Exists(full)) standing.Add(full);
        }
    if (standing.Count > 0 && !overwrite)
        refused = "Nothing was exported, because " + (standing.Count == 1 ? "this file is" : "these " + standing.Count + " files are")
            + " already there: " + string.Join("; ", standing.Take(10).ToArray()) + (standing.Count > 10 ? "; and more" : "")
            + ". Give another name, or ask for " + (standing.Count == 1 ? "it" : "them") + " to be overwritten.";
}

// ---- the export, one file at a time ---------------------------------------
if (refused == null)
{
    // Every file of the folder, with its time and size.
    Func<Dictionary<string, string>> read = () =>
    {
        var now = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in new System.IO.DirectoryInfo(target).GetFiles())
            try { now[file.FullName] = file.LastWriteTimeUtc.Ticks + "/" + file.Length; }
            catch (System.IO.IOException) { }
        return now;
    };

    Func<string, List<View>, bool> send = (stem, set) =>
    {
        var ids = set.Select(v => v.Id).ToList();
        if (kind == "sat") return doc.Export(target, stem, ids, new SATExportOptions());
        if (kind == "dgn") return doc.Export(target, stem, ids, dgn);
        if (together)
        {
            var sheets = new ViewSet();
            foreach (var view in set) sheets.Insert(view);
            if (kind == "dwf")
            {
                var plain = new DWFExportOptions();
                plain.MergedViews = true;
                return doc.Export(target, stem, sheets, plain);
            }
            var xps = new DWFXExportOptions();
            xps.MergedViews = true;
            return doc.Export(target, stem, sheets, xps);
        }
#if !REVIT2020
        if (kind == "stl")
        {
            var mesh = new STLExportOptions();
            mesh.ViewId = ids[0];
            mesh.TargetUnit = unit;
            return doc.Export(target, stem, mesh);
        }
#endif
#if !(REVIT2020 || REVIT2021)
        if (kind == "obj")
        {
            var mesh = new OBJExportOptions();
            mesh.ViewId = ids[0];
            mesh.TargetUnit = unit;
            return doc.Export(target, stem, mesh);
        }
#endif
#if REVIT2025_OR_GREATER
        if (kind == "step")
        {
            var step = new STEPExportOptions();
            step.ViewId = ids[0];
            step.TargetUnit = unit;
            return doc.Export(target, stem, step);
        }
#endif
        return false;
    };

    // One sheet's file as it is on the disk, when its name came from the sheet.
    string shown = null;
    var fromTheSheet = named.Length == 0 || (!together && usable.Count > 1);

    for (var i = 0; i < stems.Count; i++)
    {
        var who = sets[i].Count == 1 ? "\"" + sets[i][0].Name + "\"" : sets[i].Count + " views";
        var expected = System.IO.Path.Combine(target, stems[i] + endings[kind][0]);
        var before = read();
        var answered = false;
        string why = null;
        try { answered = send(stems[i], sets[i]); }
        catch (Exception ex) { why = ex.Message; }
        var after = read();

        var moved = after.Where(f => !before.ContainsKey(f.Key) || before[f.Key] != f.Value).Select(f => f.Key).ToList();
        var mine = moved.Where(f => endings[kind].Any(e => f.EndsWith(e, StringComparison.OrdinalIgnoreCase))).ToList();
        foreach (var file in moved.Where(f => !mine.Contains(f)))
            alsoWritten.Add(file + (before.ContainsKey(file) ? " - IT REPLACED the one that was there" : ""));

        if (!answered)
        {
            notExported.Add(who + ": Revit did not export it" + (why == null ? " and gave no reason." : " - " + why)
                + (mine.Count > 0 ? " SOMETHING WAS WRITTEN at " + string.Join(", ", mine.ToArray()) + " all the same - do not issue it." : ""));
            continue;
        }
        if (mine.Count == 0)
        {
            notExported.Add(who + ": Revit answered that it was exported, and " + (before.ContainsKey(expected)
                ? "the file at " + expected + " is the one that was there before - it may be open in another program."
                : "there is no " + kind.ToUpperInvariant() + " file for it in " + target + "."));
            continue;
        }
        foreach (var file in mine)
        {
            created.Add(file);
            if (shown == null && fromTheSheet && sets[i][0] is ViewSheet) shown = System.IO.Path.GetFileName(file);
            if (before.ContainsKey(file)) overwrote.Add(file);
            long size = 0;
            try { size = new System.IO.FileInfo(file).Length; } catch (System.IO.IOException) { }
            findings.Add("Written: " + file + ", " + (size / 1024L) + " KB, from " + who + "."
                + (before.ContainsKey(file) ? " IT REPLACED the file that was there." : "")
                + (System.IO.Path.GetFileNameWithoutExtension(file).Equals(stems[i], StringComparison.OrdinalIgnoreCase)
                    ? "" : " Revit gave it this name, not \"" + stems[i] + "\"."));
        }
    }

    if (created.Count == 0)
        refused = "Nothing was exported. " + string.Join(" ", notExported.Take(5).ToArray());
    else
    {
        var namingAsked = (fileNaming ?? "").Trim().Length > 0;
        if (shown != null)
            findings.Add("Each sheet's file is named \"" + naming.Replace("-", " - ") + "\"" + (named.Length > 0 ? " after \"" + named + "\"" : "")
                + ", as \"" + shown + "\"" + (namingAsked ? "." : ": nobody chose, so this is the default. fileNaming takes "
                    + "\"name - number\", \"name\" or \"number\" too."));
        else if (namingAsked)
            findings.Add(fromTheSheet ? "fileNaming names the files of sheets, and no sheet was exported. A view's file has the view's name."
                : "fileNaming does not apply: there is one file, and it has the name given, \"" + named + "\".");
        if (solid)
            findings.Add("The file holds what the 3D view shows and no more - anything hidden, filtered out or outside its section "
                + "box is not in it.");
        if (takesUnits)
            findings.Add("Lengths are in " + (unit == ExportUnit.Default ? "the project's own length units"
                : unit == ExportUnit.Millimeter ? "millimetres" : unit == ExportUnit.Centimeter ? "centimetres"
                : unit == ExportUnit.Meter ? "metres" : unit == ExportUnit.Inch ? "inches" : "feet") + "."
                + (kind == "stl" || kind == "obj" ? " The file itself does not say so - tell whoever opens it." : ""));
        if (kind == "dgn")
            findings.Add("DGN settings: " + (string.Equals(setup, "default", StringComparison.OrdinalIgnoreCase)
                ? "Revit's own, not an office setup." : "the project's setup \"" + setup + "\"."));
        if (notExported.Count > 0)
            findings.Add("NOT exported, " + notExported.Count + ": " + string.Join(" ", notExported.Take(10).ToArray()));
        if (alsoWritten.Count > 0)
            findings.Add("Also written beside it: " + string.Join("; ", alsoWritten.Take(10).ToArray()) + ".");
    }
}
if (refused != null) findings.Add(refused);
