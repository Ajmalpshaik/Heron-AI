// NOT STANDALONE. Assumes `doc`, `views`, `folder`, `setupName` and
// `fileNaming` are in scope; leaves `created`, `refused`, `wouldOverwrite`,
// `notExported` and `findings` behind.
//
// VERSION 3 (2026-12-28, row 5b-3144) - A SHEET'S FILE IS "number - name", as its
// PDF is, or what `fileNaming` says. It was the sheet's name alone unless two
// clashed; "name" is that still. A view's file keeps the view's name.
//
// VERSION 2 (2026-12-21) - EVERY VIEW GETS ITS OWN FILE, AND EVERY FILE IS
// LOOKED FOR. Version 1 named a file from the view's name alone, so two sheets
// called "Details", or the floor plan and the ceiling plan of "Level 1", were
// written to one file and counted as two. A view Revit refuses to export threw
// and took the whole answer with it, after some files were already on disk. And
// `created` was Revit's word, not the drive's.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). It does not need one to write
// files, and it does not open one.
//
// THE ONLY FRAGMENT HERE THAT WRITES OUTSIDE THE MODEL, AND THE RISK IS A
// DIFFERENT SHAPE. Everything else in this library can be undone in Revit.
// Export cannot: a file with a matching name is OVERWRITTEN, with no undo, no
// warning and no record of what was there. So the names are worked out first
// and anything already on disk is reported.
//
// IT STILL EXPORTS THE REST. A run that refuses everything because one file
// exists means somebody deletes the folder and re-runs, which is worse: the
// point is to say WHICH ones collided, and let that be a decision.
//
// THE EXPORT SETUP IS THE JOB. Layer mapping, line weights, text and how solids
// are written all come from a named setup the office agreed. Exporting with
// Revit's defaults gives a file that OPENS PERFECTLY and fails the recipient's
// CAD standard - the worst kind of wrong, because nothing looks broken. So a
// missing setup is a refusal, never a fallback to the defaults.
//
// ONE VIEW PER FILE. Revit will merge a set into one DWG, and nobody wants
// that: a drawing is a drawing.

var created = new List<string>();
var wouldOverwrite = new List<string>();
var notExported = new List<string>();
var findings = new List<string>();
string refused = null;

var target = (folder ?? "").Trim();
var setup = (setupName ?? "").Trim();
var naming = (fileNaming ?? "").Replace(" ", "").ToLowerInvariant();
if (naming.Length == 0) naming = "number-name";

if (views == null || views.Count == 0)
{
    refused = "no views were given to export";
}
else if (target.Length == 0)
{
    refused = "no folder was given to export into";
}
else if (!System.IO.Directory.Exists(target))
{
    // Not created here. Making a folder somebody mistyped scatters drawings
    // into a path nobody looks in, and the mistyped path is far more likely
    // than a genuinely missing one.
    refused = string.Format(
        "there is no folder at \"{0}\". It is not created here on purpose - a mistyped "
        + "path is more likely than a missing one, and inventing it scatters drawings "
        + "somewhere nobody looks", target);
}
else if (setup.Length == 0)
{
    refused = "name the DWG export setup. Revit's defaults produce a file that opens "
            + "perfectly and fails the recipient's CAD standard, which is the worst "
            + "kind of wrong because nothing looks broken";
}
else if (!new[] { "number-name", "name-number", "name", "number" }.Contains(naming))
{
    refused = "\"" + fileNaming.Trim() + "\" is no way to name the files. Give fileNaming as \"number - name\" (what it is "
            + "left out), \"name - number\", \"name\" or \"number\"";
}
else
{
    var settings = ExportDWGSettings.FindByName(doc, setup);

    if (settings == null)
    {
        // VERSION 3: the setups there are, so the right one can be named at once.
        string there = null;
        try { there = string.Join(", ", ExportDWGSettings.ListNames(doc).Select(n => "\"" + n + "\"").ToArray()); }
        catch (Exception) { there = null; }
        refused = string.Format(
            "this project has no DWG export setup called \"{0}\". {1}. That is a refusal "
            + "rather than a fall back to the defaults, deliberately", setup,
            there == null ? "Which it has could not be read" : there.Length == 0 ? "It has none" : "It has " + there);
    }
    else
    {
        var options = settings.GetDWGExportOptions();

        Func<string, string> asFileName = text =>
        {
            var clean = string.IsNullOrEmpty(text) ? "view" : text;
            foreach (var bad in System.IO.Path.GetInvalidFileNameChars()) clean = clean.Replace(bad, '-');
            return clean;
        };

        // VERSION 2: the names that repeat in THIS run. Only those are changed,
        // so a drawing whose name is its own keeps the file name it had.
        var repeats = new HashSet<string>(
            views.Where(v => v != null)
                 .GroupBy(v => asFileName(v.Name), StringComparer.OrdinalIgnoreCase)
                 .Where(g => g.Select(v => v.Id).Distinct().Count() > 1)
                 .Select(g => g.Key),
            StringComparer.OrdinalIgnoreCase);
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var done = new HashSet<ElementId>();
        // VERSION 3: one sheet's file, to show, and the names two sheets share.
        string shown = null;
        var sheetsOut = 0;
        var shared = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var view in views)
        {
            if (view == null || !done.Add(view.Id)) continue;

            // Revit builds the file name from the view; this mirrors the
            // commonest form so the overwrite check is looking at the right
            // names. It is a prediction, not a guarantee - which is why the
            // report says "would overwrite" rather than "overwrote".
            var stem = asFileName(view.Name);
            var sheet = view as ViewSheet;
            if (sheet != null && naming != "name")
                stem = asFileName(naming == "number" ? sheet.SheetNumber
                    : naming == "name-number" ? view.Name + " - " + sheet.SheetNumber
                    : sheet.SheetNumber + " - " + view.Name);
            else if (repeats.Contains(stem))
            {
                if (sheet != null) shared.Add(stem);
                stem = sheet != null
                    ? asFileName(sheet.SheetNumber + " - " + view.Name)
                    : asFileName(view.Name + " - " + view.ViewType);
            }
            var plain = stem;
            for (var n = 2; !taken.Add(stem); n++) stem = plain + " (" + n + ")";

            var full = System.IO.Path.Combine(target, stem + ".dwg");
            var wasThere = System.IO.File.Exists(full);
            var writtenBefore = wasThere ? System.IO.File.GetLastWriteTimeUtc(full) : DateTime.MinValue;
            if (wasThere) wouldOverwrite.Add(full);

            // One view per call, so one file per drawing. Handing Revit the
            // whole set merges them into a single DWG, which nobody wants.
            var one = new List<ElementId>();
            one.Add(view.Id);

            // VERSION 2: one view Revit will not take costs that view, never the
            // answer about the files already written.
            var said = false;
            string why = null;
            try { said = doc.Export(target, stem, one, options); }
            catch (Exception ex) { why = ex.Message; }

            // VERSION 2: looked for on disk. A file that was there before
            // counts only if this run rewrote it.
            var fresh = System.IO.File.Exists(full)
                && (!wasThere || System.IO.File.GetLastWriteTimeUtc(full) != writtenBefore);

            if (fresh)
            {
                created.Add(full);
                if (sheet != null) sheetsOut++;
                // Never one that was told apart: it is not named as asked.
                if (sheet != null && shown == null && !shared.Contains(asFileName(view.Name))) shown = stem + ".dwg";
                continue;
            }
            notExported.Add(string.Format("'{0}' - {1}", view.Name,
                why != null ? "Revit refused it: " + why
                : wasThere ? "the file at " + full + " is still the OLD one, it was not rewritten. Is it open in another program?"
                : said ? "Revit said it was exported and there is no file at " + full
                : "Revit exported nothing and gave no reason. A schedule or a view template cannot go to DWG"));
        }

        if (shown != null)
            findings.Add("Each sheet's file is named \"" + naming.Replace("-", " - ") + "\", as \"" + shown + "\""
                + ((fileNaming ?? "").Trim().Length > 0 ? "." : ": nobody chose, so this is the default. fileNaming takes "
                    + "\"name - number\", \"name\" or \"number\" too."));
        else if ((fileNaming ?? "").Trim().Length > 0 && created.Count > 0 && sheetsOut == 0)
            findings.Add("fileNaming names the files of sheets, and no sheet was exported. A view's file has the view's name.");
        if (shared.Count > 0)
            findings.Add("More than one drawing here is called \"" + string.Join("\", \"", shared.ToArray())
                + "\", so those sheets' files have the number in front.");

        if (created.Count == 0)
        {
            refused = "Revit exported nothing. A schedule and a template cannot go to "
                    + "DWG, and neither can a view that is not on a sheet in some setups"
                    + (notExported.Count == 0 ? "" : ". " + string.Join("; ", notExported.Take(5)));
        }
    }
}
