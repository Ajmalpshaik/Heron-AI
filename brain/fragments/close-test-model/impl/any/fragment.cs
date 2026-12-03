// NOT STANDALONE. Assumes `noGroupOpen`, `doc`, `modelName` and
// `closeWithoutSaving` are in scope; leaves `closeAsked`, `closeAskedFor`,
// `refused` and `findings`.
//
// VERSION 1, 2026-12-03 - D-230, the owner's answer on issue #1063: close a
// test model WITHOUT SAVING IT, only one Heron made in this chat, named by the
// modeller, never the window in front, and asked first in Revit's own box.
//
// THIS CARD CLOSES NOTHING ITSELF. It finds the model the modeller named -
// by its full file path, or else by its exact title - among what is open,
// and hands that name to the add-in through `closeWithoutSaving`. Once this
// run is over the ADD-IN decides (RevitFragmentClose.cs): it refuses a model
// this chat did not make, the window in front, a linked or workshared model
// and the model this request is aimed at; asks in Revit's "Close without
// saving?" box; and closes only on that button, reading the close back. The
// reply's `close` block says what was done - never `closeAsked`.
//
// OPENS NO TRANSACTION and changes nothing in `doc`, the model it is aimed at
// (noGroupOpen, D-192): the add-in measures that model before and after.

var closeAsked = false;
string closeAskedFor = null;
string refused = null;
var findings = new List<string>();

var wanted = (modelName ?? "").Trim().Trim('"').Trim();

// One spelling of a path, so "D:\a\b.rvt" and "d:/a/b.rvt" are the same file.
Func<string, string> canonical = delegate (string p)
{
    if (string.IsNullOrEmpty(p)) return "";
    try { return System.IO.Path.GetFullPath(p).TrimEnd('\\', '/'); }
    catch (Exception) { return p.Trim(); }
};

if (doc == null)
{
    refused = "No document was given";
}
else if (wanted.Length == 0)
{
    refused = "No model was named. Name the test model to close by its title or its full "
        + "file path - Heron never picks one";
}
else
{
    var key = canonical(wanted);
    var openTitles = new List<string>();
    var byPath = new List<Document>();
    var byTitle = new List<Document>();
    foreach (Document open in doc.Application.Documents)
    {
        if (open == null || open.IsLinked) continue;
        openTitles.Add(open.Title);
        var here = "";
        try { here = open.PathName ?? ""; }
        catch (Exception) { here = ""; }
        if (here.Length > 0
            && string.Equals(canonical(here), key, StringComparison.OrdinalIgnoreCase))
            byPath.Add(open);
        else if (string.Equals(open.Title, wanted, StringComparison.OrdinalIgnoreCase))
            byTitle.Add(open);
    }

    var found = byPath.Count > 0 ? byPath : byTitle;
    if (found.Count == 0)
    {
        refused = string.Format("No model open in this Revit is named '{0}' or saved at that "
            + "path, so there is nothing to close. Open: {1}", wanted,
            openTitles.Count == 0 ? "(none)" : string.Join(", ", openTitles));
    }
    else if (found.Count > 1)
    {
        refused = string.Format("More than one open model answers to '{0}'. Name it by its "
            + "full file path instead", wanted);
    }
    else if (found[0].Equals(doc))
    {
        refused = string.Format("'{0}' is the model this request is aimed at, and Heron never "
            + "closes the model it works in. Aim the request at the model in front and ask "
            + "again", found[0].Title);
    }
    else
    {
        closeWithoutSaving(wanted);
        closeAsked = true;
        closeAskedFor = found[0].Title;
        findings.Add(string.Format("'{0}' is open - Heron now checks it is a test model this "
            + "chat made and not the window in front, then asks you in Revit before closing it "
            + "without saving", found[0].Title));
    }
}

if (refused != null) findings.Add(refused);
