// NOT STANDALONE. Assumes `app`, `search` and `folder` are in scope; leaves
// `files`, `fileCount`, `foldersSearched`, `foldersNotOpened` and `findings`
// behind.
//
// VERSION 2 (2026-12-26, row 5b-2342, issue #2122) - EACH FOLDER ONCE, AND ONE
// THAT WOULD NOT OPEN IS SAID. Revit is often set to a library folder and to
// one inside it, and version 1 listed every family in the inner one twice. A
// folder Windows would not open was passed over in silence, and a Revit that
// would not give its library folders read as one that has none.
//
// READ ONLY. Opens no transaction, touches no model and reads only folders.
//
// FAMILY FILES ON DISK WHOSE NAME HOLDS EVERY WORD SEARCHED FOR - "gate
// valve", "fcu ceiling" - in the folder given, or, with none given, in every
// library folder Revit is set to (Options > File Locations > Places). The
// search goes through sub-folders; the full path of each match comes back, so
// LOAD_FAMILY can load it next.
//
// It stops after 200 matches or 50,000 files looked at, and says so - a whole
// drive is not a family library.

const int MaxMatches = 200;
const int MaxFiles = 50000;
var files = new List<string>();
var foldersSearched = new List<string>();
var foldersNotOpened = new List<string>();
var findings = new List<string>();
var fileCount = 0;

var words = (search ?? "").ToLowerInvariant().Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
var roots = new List<string>();
var libraryPathsFailed = false;
var given = (folder ?? "").Trim().Trim('"');
if (given != "") roots.Add(given);
else
{
    try { foreach (var path in app.GetLibraryPaths().Values) roots.Add(path); }
    catch (Exception) { libraryPathsFailed = true; }
}

var stopped = false;
if (words.Length == 0) findings.Add("No word to search for was given, so nothing was searched.");
else
{
    // Every folder looked in, by its full path, so none is looked in twice.
    var lookedIn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var root in roots.Distinct())
    {
        if (!System.IO.Directory.Exists(root))
        {
            // Windows says "no" here also of a folder this user may not see and
            // of a drive that is not connected. Asked again, it says which.
            var missing = true;
            try { System.IO.File.GetAttributes(root); }
            catch (System.IO.FileNotFoundException) { }
            catch (System.IO.DirectoryNotFoundException) { }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (Exception) { missing = false; }
            if (missing) findings.Add("No folder at " + root + ".");
            else foldersNotOpened.Add(root);
            continue;
        }
        foldersSearched.Add(root);
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0 && !stopped)
        {
            var current = pending.Pop();
            string[] here;
            try
            {
                if (!lookedIn.Add(System.IO.Path.GetFullPath(current).TrimEnd('\\', '/'))) continue;
                foreach (var sub in System.IO.Directory.GetDirectories(current)) pending.Push(sub);
                here = System.IO.Directory.GetFiles(current, "*.rfa");
            }
            catch (Exception) { foldersNotOpened.Add(current); continue; }
            foreach (var file in here)
            {
                fileCount++;
                var name = System.IO.Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                if (words.All(w => name.Contains(w))) files.Add(file);
                if (files.Count >= MaxMatches || fileCount >= MaxFiles) { stopped = true; break; }
            }
        }
        if (stopped) break;
    }
    findings.Add(files.Count + " family file(s) match \"" + search + "\" among " + fileCount + " looked at in "
        + foldersSearched.Count + " folder(s)" + (stopped ? " - STOPPED at the limit, so there may be more." : "."));
    if (libraryPathsFailed)
        findings.Add("Revit would NOT say which library folders it is set to"
            + (roots.Count == 0 ? ", so nothing was searched" : ", so some may be missing")
            + " - name the folder to search.");
    else if (roots.Count == 0) findings.Add("Revit has no library folder set, and no folder was given.");
    if (foldersNotOpened.Count > 0)
        findings.Add(foldersNotOpened.Count + " folder(s) would NOT open, so a family in them is not listed: "
            + string.Join(", ", foldersNotOpened.Take(10).ToArray())
            + (foldersNotOpened.Count > 10 ? " and " + (foldersNotOpened.Count - 10) + " more" : "") + ".");
}
