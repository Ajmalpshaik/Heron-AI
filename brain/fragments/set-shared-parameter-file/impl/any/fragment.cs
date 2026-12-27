// NOT STANDALONE. Assumes `doc` and `sharedParameterFile` are in scope; leaves
// `oldFile`, `newFile`, `changed`, `groupCount`, `parameterCount`, `refused`
// and `findings` behind.
//
// SETS ONE THING OF REVIT'S OWN: the path Manage > Shared Parameters shows.
// It belongs to the program and not to a model, so nothing here opens a
// transaction, Undo does not take it back, and it holds for every project and
// family open in this Revit.
//
// THE FILE IS LOOKED AT BEFORE REVIT IS TOLD OF IT. The setter takes any text
// and OpenSharedParameterFile answers null for a file that is not there, so a
// wrong path would only show at the next job. So: it exists, and it holds the
// *META line every shared parameter file has. It is read, never written - and
// never made: a new file is ADD_PROJECT_PARAMETER's createFile.
//
// THEN REVIT IS ASKED. If it cannot open the file, the old path goes back and
// is read again; if that fails too, the reply says which path is set now.

var findings = new List<string>();
var oldFile = "";
var newFile = "";
var changed = false;
var groupCount = 0;
var parameterCount = 0;
string refused = null;

var asked = (sharedParameterFile ?? "").Trim().Trim('"').Trim();

try { oldFile = doc.Application.SharedParametersFilename ?? ""; }
catch (Exception ex)
{
    refused = "Revit did not say which shared parameter file it is set to now (" + ex.Message
        + "), so it could not be put back if the new one fails. Nothing was changed.";
}

// A path from the drive or the server on. "C:file.txt" and "\folder" are
// read against whatever folder Revit happens to be in.
// ---- RUN ALONE: begin
var fromTheRoot = asked.StartsWith(@"\\", StringComparison.Ordinal)
    || (asked.Length > 2 && char.IsLetter(asked[0]) && asked[1] == ':' && (asked[2] == '\\' || asked[2] == '/'));
// ---- RUN ALONE: end

if (refused == null)
{
    if (asked.Length == 0)
        refused = "No file was named. Give the full path of the shared parameter file.";
    else if (!fromTheRoot)
        refused = "'" + asked + "' is not a full path. Give it from the drive or the server on, such as "
            + "C:\\Standards\\Shared Parameters.txt.";
    else if (System.IO.Directory.Exists(asked))
        refused = "'" + asked + "' is a folder. Give the file in it.";
    else if (!System.IO.File.Exists(asked))
        refused = "There is no file at '" + asked + "' - or this Windows user cannot see it. Nothing was made there.";
}

if (refused == null)
{
    // Revit writes the file as UTF-16; one saved again from a text editor may
    // be another encoding, so the first bytes decide.
    // ---- RUN ALONE: begin
    var hasMeta = false;
    string notRead = null;
    try
    {
        using (var stream = new System.IO.FileStream(asked, System.IO.FileMode.Open, System.IO.FileAccess.Read,
            System.IO.FileShare.ReadWrite))
        using (var reader = new System.IO.StreamReader(stream, System.Text.Encoding.Default, true))
        {
            for (var n = 0; n < 200 && !hasMeta; n++)
            {
                var line = reader.ReadLine();
                if (line == null) break;
                hasMeta = line.TrimStart().StartsWith("*META", StringComparison.OrdinalIgnoreCase);
            }
        }
    }
    catch (Exception ex) { notRead = ex.Message; }
    // ---- RUN ALONE: end

    if (notRead != null)
        refused = "'" + asked + "' is there and could not be read (" + notRead + ").";
    else if (!hasMeta)
        refused = "'" + asked + "' is not a shared parameter file - it has no *META line, which every one has.";
}

if (refused == null)
{
    Func<string> openNow = () =>
    {
        // Null when it opened; else why it did not.
        try
        {
            var file = doc.Application.OpenSharedParameterFile();
            if (file == null) return "Revit could not open it as a shared parameter file";
            groupCount = 0;
            parameterCount = 0;
            foreach (DefinitionGroup group in file.Groups)
            {
                groupCount++;
                foreach (Definition definition in group.Definitions) parameterCount++;
            }
            return null;
        }
        catch (Exception ex) { return "Revit could not open it (" + ex.Message + ")"; }
    };

    string whyNot = null;
    try { doc.Application.SharedParametersFilename = asked; }
    catch (Exception ex) { whyNot = "Revit would not take it (" + ex.Message + ")"; }
    if (whyNot == null) whyNot = openNow();
    if (whyNot == null)
    {
        var held = "";
        try { held = doc.Application.SharedParametersFilename ?? ""; }
        catch (Exception) { held = ""; }
        if (!string.Equals(held, asked, StringComparison.OrdinalIgnoreCase))
            whyNot = "Revit reads back '" + held + "' instead";
    }

    if (whyNot != null)
    {
        groupCount = 0;
        parameterCount = 0;
        string back = null;
        try { doc.Application.SharedParametersFilename = oldFile; back = doc.Application.SharedParametersFilename ?? ""; }
        catch (Exception) { back = null; }
        refused = "'" + asked + "' was not set: " + whyNot + ". "
            + (back != null && string.Equals(back, oldFile, StringComparison.OrdinalIgnoreCase)
                ? "Revit is back on " + (oldFile.Length == 0 ? "no file, as before" : "'" + oldFile + "'") + "."
                : "THE OLD SETTING DID NOT GO BACK - it was " + (oldFile.Length == 0 ? "no file" : "'" + oldFile + "'")
                    + ". Set it by hand in Manage > Shared Parameters.");
    }
    else changed = !string.Equals(oldFile, asked, StringComparison.OrdinalIgnoreCase);
}

// What Revit holds now, read from it and never copied from the request.
var newRead = false;
try { newFile = doc.Application.SharedParametersFilename ?? ""; newRead = true; }
catch (Exception) { newFile = ""; }
if (!newRead) findings.Add("Which file Revit is set to now could not be read - look in Manage > Shared Parameters.");

if (refused != null)
{
    findings.Add(refused);
}
else
{
    if (changed)
    {
        findings.Add("Revit's shared parameter file was " + (oldFile.Length == 0 ? "not set" : "'" + oldFile + "'")
            + " and is now '" + newFile + "' - " + groupCount + " group(s), " + parameterCount + " parameter(s).");
        findings.Add("UNDO DOES NOT TAKE THIS BACK - it is a setting of Revit, not of the model, and it holds for every "
            + "project and family in this Revit. To go back, set "
            + (oldFile.Length == 0 ? "it by hand - there was no file before." : "the old path again."));
    }
    else
        findings.Add("Revit was already set to '" + newFile + "' - " + groupCount + " group(s), " + parameterCount
            + " parameter(s). Nothing was changed.");
    if (parameterCount == 0) findings.Add("The file opens and holds no parameter yet.");
    if (changed && oldFile.Length > 0 && !System.IO.File.Exists(oldFile))
        findings.Add("The old file is not there any more, so going back to it would leave Revit with a path to nothing.");
}
