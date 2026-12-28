// NOT STANDALONE. Assumes `doc`, `views`, `folder` and `fileName` are in
// scope, and leaves `exported`, `notThreeD`, `overwrote`, `findings` and
// `refused` behind.
//
// OPENS NO TRANSACTION, AND MUST NOT. An export reads the model; it changes
// nothing. It is still a publish: what leaves is no longer under the model's
// control.
//
// FBX TAKES 3D VIEWS AND NOTHING ELSE.
//
// A plan or a sheet in the set is rejected with an error about the export
// rather than about the view, which reads as the export being broken. They are
// separated here and named instead.
//
// THE FILE CONTAINS WHAT THE VIEW SHOWS.
//
// Hidden categories, a section box, a view filter, a workset switched off -
// all of it travels into the FBX, and nothing in the file says anything is
// missing. Exporting the wrong 3D view is how somebody receives a building
// with no services in it. The view is the thing to check, before rather than
// after.

// VERSION 2 (2026-12-26, row 5b-2341, issue #2121): a refusal carries Revit's
// own message. Version 1 dropped it and gave two usual causes, whatever the
// cause was.

// VERSION 3 (2026-12-28, FRAGMENT-ISSUES row 5b-2770). WHAT WAS THERE IS SAID.
// Revit writes over an FBX of the same name and says nothing. Revit names the
// files when several views go out, so none is guessed: the .fbx files that
// begin with the name are read with their times before the export, and one that
// has changed after it was replaced. `findings` opens with them, and `overwrote`
// holds them.

var overwrote = new List<string>();
var findings = new List<string>();
var exported = new List<string>();
var notThreeD = new List<ElementId>();
string refused = "";

string target = (folder ?? "").Trim();
string name = (fileName ?? "").Trim();

var threeD = new ViewSet();
int count = 0;

foreach (var view in views)
{
    if (view == null) continue;
    if (view is View3D && !view.IsTemplate)
    {
        threeD.Insert(view);
        count++;
    }
    else notThreeD.Add(view.Id);
}

if (target.Length == 0)
    refused = "No folder was given, so there is nowhere to export to.";
else if (name.Length == 0)
    refused = "No file name was given.";
else if (count == 0)
    refused = "None of the views given is a 3D view, and FBX takes nothing else.";
else
{
    string stem = name.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 4) : name;
    // The .fbx files of this name in the folder, each with its time - or null
    // when the folder cannot be read, and then nothing is said of it.
    Func<Dictionary<string, DateTime>> standing = () =>
    {
        try
        {
            var found = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in new System.IO.DirectoryInfo(target).GetFiles("*.fbx"))
                if (file.Name.StartsWith(stem, StringComparison.OrdinalIgnoreCase)) found[file.Name] = file.LastWriteTime;
            return found;
        }
        catch (Exception) { return null; }
    };
    var before = standing();

    bool ok = false;
    string revitSaid = "";
    try { ok = doc.Export(target, name, threeD, new FBXExportOptions()); }
    catch (Exception ex) { ok = false; revitSaid = ex.Message; }

    if (ok)
    {
        // Named per view, because Revit writes one file per view when several
        // are asked for and the caller has to know what to look for.
        foreach (View view in threeD)
        {
            string viewName = "";
            try { viewName = view.Name ?? ""; } catch { }
            exported.Add(viewName);
        }

        var after = standing();
        if (before != null && after != null)
        {
            var wrote = after.Keys.Where(f => !before.ContainsKey(f) || before[f] != after[f]).OrderBy(f => f).ToList();
            foreach (var file in wrote.Where(before.ContainsKey))
                overwrote.Add("'" + file + "', last changed " + before[file].ToString("yyyy-MM-dd HH:mm"));
            if (overwrote.Count > 0)
                findings.Add("REPLACED " + overwrote.Count + " file(s) that were there: " + string.Join("; ", overwrote)
                    + ". What they held is gone");
            findings.Add(wrote.Count > 0
                ? "Written to '" + target + "': " + string.Join(", ", wrote)
                : "Revit said it exported, and no .fbx that begins with '" + stem + "' in '" + target
                    + "' is new or changed. Look in the folder before you send it on");
        }
    }
    else
        refused = "Revit refused the export to '" + target + "'" +
                  (revitSaid.Length > 0 ? " - it says: " + revitSaid.TrimEnd('.') : "") + ". The usual causes are a folder that " +
                  "does not exist or cannot be written to.";
}
