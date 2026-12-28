// NOT STANDALONE. Assumes `doc`, `uidoc`, `documentPath`, `detach` and `audit`
// are in scope; leaves `activated`, `activeAfter`, `wasAlready`,
// `leftBehindWritten`, `detachedAfter`, `problem` and `findings` behind.
//
// IT CANNOT RUN INSIDE A TRANSACTION, which is why it is EXECUTE. Activating
// a document while the current one is modifiable is refused.
//
// IT EXISTS BECAUSE THERE WAS NO WAY BACK OUT OF A FAMILY.
// SWITCH_ACTIVE_PROJECT moves between open PROJECTS and refuses from inside a
// family: "Changing the active view is not applicable to inactive documents."
// So opening a family stranded every fragment after it - and one looking for
// loaded families found none, because a family document holds none. Measured
// 2026-09-16: five "opens" failed and five size tables were written into the
// one family that happened to be in front.
//
// activeAfter IS READ BACK FROM REVIT, NEVER ASSUMED FROM THE PATH. Believing
// a switch happened when it did not is exactly how those five tables landed
// in the wrong family, and an argument echoed back would have hidden it.
//
// VERSION 2, 2026-10-07 - "ALREADY IN FRONT" IS JUDGED BY THE WINDOW IN FRONT,
// BY ITS FILE. Version 1 compared the title of `doc` - the document Heron was
// pointed at, which need not be in front - with the file name asked for. Aimed
// at a car family behind a tyre family and asked for the car's file, it said
// "already in front" and switched nothing: the very failure this exists to
// prevent (row 5b-359). Two files of one name in two folders matched as well.
//
// VERSION 3, 2026-11-18 - THE DOCUMENT LEFT BEHIND IS READ BEFORE AND AFTER.
// On Revit 2020 the document in front was WRITTEN TO ITS FILE within about a
// second of this card bringing another document forward, with no save asked -
// each time the document brought forward already had a window (row 5b-1851).
// This card calls no save, and the trace found nothing of Heron's around it
// that does - so whatever writes it, the reply must say so rather than leave
// the modeller to find it on disk. Whether the document in front
// had unsaved changes, and its file's time, are read before the call and
// again after it. A file whose time moved is `leftBehindWritten` and a
// finding in the modeller's words - and unsaved changes gone count only when
// that time cannot be read, so a write is said only where the file shows it.
// Unsaved changes still there are said too, with a caution when the document
// brought forward was already open in a window, because a write that comes a
// moment after the job ends is one no read here can see.
// Reads only - nothing here saves, closes or changes anything.
//
// VERSION 4, 2026-12-03 - OPEN A FILE DETACHED FROM CENTRAL, OR WITH AUDIT
// (row 5b-475, the owner's yes on issue #919). The two boxes a modeller ticks
// most in Revit's Open dialog. `detach` opens a workshared file detached from
// its central, worksets KEPT (DetachAndPreserveWorksets) - the one kind the
// owner said yes to; discarding worksets is not offered. `audit` asks Revit to
// audit the file as it opens. Both go through the overload of
// OpenAndActivateDocument that takes a ModelPath and OpenOptions, with Revit's
// own detach prompt turned off, so no dialog waits for an answer.
//
// THEY APPLY ONLY AS A FILE OPENS FROM DISK, so a file already open in this
// Revit is REFUSED with either option - never brought forward as if detached,
// which is the "said it did, did not" this card exists to prevent. Close it,
// then ask again. `detach` on a file Revit's own file information says is not
// workshared is refused too: there is no central to detach from. Where that
// information cannot be read, Revit decides, and its words are reported.
//
// DETACHED IS READ BACK, never assumed: `detachedAfter` is the opened
// document's own IsDetached. Opening detached reads the central file and never
// writes to it. An audit hands nothing back through the API, so none is
// reported - the finding says it was asked, not what it found. Without either
// option nothing here differs from version 3.
//
// VERSION 5, 2026-12-18 - AN OPEN DOCUMENT'S TITLE IS TAKEN, AND EVERY "NOT
// ACTIVATED" SAYS WHY (row 5b-2281). On Revit 2024 on 2026-12-17 a chat gave
// the title of a family that was OPEN - say ABC_PAC_GateValve_OSandY -
// and was told "There is no file at ..." with nothing switched. The path road
// is unchanged and still goes first. Only when the value given is not a file
// is it matched against the TITLES of the documents open in this Revit (links
// skipped), with and without .rvt / .rfa: exactly one match is brought forward
// by ITS OWN PATH, down the road below - never by the title. None, two or
// more, or one that was never saved (no file to bring forward by) is refused,
// nothing changed, with the reason in `problem`. Two documents of one title
// are never guessed between - the rule the 2026-11-01 merge kept, still kept.
// And `problem` now holds a reason on EVERY road that ends not activated,
// including Revit handing nothing back with no error, which said "NOT
// activated" with no reason at all (row 5b-2258's symptom; its cause is not
// known here). The show door reads `problem` with an empty result as the
// capability's own no - REFUSED, never ANSWERED.

var findings = new List<string>();
var activated = false;
var activeAfter = "";
var wasAlready = false;
var leftBehindWritten = false;
var detachedAfter = false;
var problem = "";

// VERSION 4 - what was asked for beyond bringing the file forward.
var options = new List<string>();
if (detach) options.Add("detached from central with its worksets kept");
if (audit) options.Add("with audit");
var asOpened = string.Join(" and ", options.ToArray());

var path = (documentPath ?? "").Trim();

// VERSION 5: NOT A FILE - THEN AN OPEN DOCUMENT'S TITLE, IF EXACTLY ONE HAS IT.
// Everything here is inside the block, so nothing new is left behind to print.
if (path.Length > 0 && !System.IO.File.Exists(path))
{
    Func<string, string> bare = delegate (string t)
    {
        var x = (t ?? "").Trim();
        foreach (var ext in new[] { ".rvt", ".rfa", ".rte", ".rft" })
        {
            if (x.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                return x.Substring(0, x.Length - ext.Length);
        }
        return x;
    };
    var asked = bare(path);
    var sameTitle = new List<Document>();
    var titlesRead = true;
    try
    {
        foreach (Document open in doc.Application.Documents)
        {
            if (open == null || open.IsLinked) continue;
            var title = "";
            try { title = open.Title ?? ""; }
            catch (Exception) { titlesRead = false; break; }   // one unread title: not known, never guessed past
            if (title.Length > 0 && string.Equals(bare(title), asked, StringComparison.OrdinalIgnoreCase))
                sameTitle.Add(open);
        }
    }
    catch (Exception) { titlesRead = false; }
    if (!titlesRead) sameTitle.Clear();

    // THE WINDOW IN FRONT, for a title that names it: already there is not a
    // refusal, whether or not that document has a file.
    Document frontNow = null;
    try
    {
        var activeNow = uidoc == null ? null : uidoc.Application.ActiveUIDocument;
        frontNow = activeNow == null ? null : activeNow.Document;
    }
    catch (Exception) { frontNow = null; }

    if (!titlesRead)
    {
        // A read that fails is "not known", never "no such title" (version 3's rule).
        problem = "open documents not readable";
        findings.Add(string.Format("\"{0}\" is not a file, and Heron could not read the titles of "
            + "the documents open in this Revit, so it cannot say whether one is called that. Nothing "
            + "was changed. Ask again with the document's full path.", path));
    }
    else if (sameTitle.Count == 1 && frontNow != null && frontNow.Equals(sameTitle[0])
             && options.Count > 0)
    {
        // Detach and audit apply only as a file opens from disk (version 4's rule):
        // the document in front, named by its title, is refused with either one.
        problem = "already open";
        findings.Add(string.Format("'{0}' is already open in this Revit, so it was NOT opened {1} - "
            + "Revit applies that only as it opens a file from disk. Nothing was changed. Close '{0}' "
            + "first, then ask again.", sameTitle[0].Title, asOpened));
    }
    else if (sameTitle.Count == 1 && frontNow != null && frontNow.Equals(sameTitle[0]))
    {
        wasAlready = true;
        activated = true;
        activeAfter = sameTitle[0].Title;
        findings.Add(string.Format("'{0}' was already the document in front - nothing was changed.",
            activeAfter));
    }
    else if (sameTitle.Count == 1)
    {
        var onDisk = "";
        try { onDisk = sameTitle[0].PathName ?? ""; }
        catch (Exception) { onDisk = ""; }
        if (onDisk.Length > 0 && System.IO.File.Exists(onDisk))
        {
            // The path it resolves to, not a switch done: whether Revit brought it
            // forward is said below, from what Revit hands back.
            findings.Add(string.Format("\"{0}\" is not a file; it is the title of one open document, "
                + "saved at \"{1}\" - that file is the one asked for.", path, onDisk));
            path = onDisk;
        }
        else if (onDisk.Length == 0)
        {
            problem = "never saved";
            findings.Add(string.Format("'{0}' is open in this Revit but has no file on disk - it has "
                + "never been saved - so it cannot be brought forward by its file. Nothing was "
                + "changed. Click its window's tab in Revit, or save it and ask again with its path.",
                sameTitle[0].Title));
        }
        else
        {
            // A path Revit holds that is not a file here: a cloud or server
            // model, or a file moved since it was opened. Not "never saved".
            problem = "file not found";
            findings.Add(string.Format("'{0}' is open in this Revit, but the file Revit has for it, "
                + "\"{1}\", is not a file on this computer - a cloud or server model, or a file moved "
                + "since it was opened - so it cannot be brought forward by its file. Nothing was "
                + "changed. Click its window's tab in Revit.", sameTitle[0].Title, onDisk));
        }
    }
    else if (sameTitle.Count > 1)
    {
        problem = "ambiguous title";
        var where = new List<string>();
        foreach (var one in sameTitle)
        {
            var p = "";
            try { p = one.PathName ?? ""; }
            catch (Exception) { p = ""; }
            where.Add(p.Length == 0 ? one.Title + " (never saved)" : p);
        }
        findings.Add(string.Format("{0} open documents are called '{1}', so the title cannot say "
            + "which was meant - nothing was brought forward. Ask again with the full path of one: "
            + "{2}.", sameTitle.Count, path, string.Join("; ", where.ToArray())));
    }
}

if (problem.Length > 0 || wasAlready)
{
    // VERSION 5: refused above with its reason, or already in front - nothing more to do.
}
else if (path.Length == 0)
{
    problem = "no path";
    findings.Add("No document path was given.");
}
else if (!System.IO.File.Exists(path))
{
    // Checked separately: Revit's failure for a missing file and its failure
    // for a file it will not open read the same from here, and they need
    // opposite things done about them.
    problem = "no file";
    findings.Add(string.Format("There is no file at \"{0}\", and no document open in this Revit "
        + "has that title. Nothing was changed.", path));
}
else
{
    // THE WINDOW IN FRONT, asked of Revit - not `doc`, which is only the
    // document this run was aimed at.
    Document inFront = null;
    try
    {
        var active = uidoc == null ? null : uidoc.Application.ActiveUIDocument;
        inFront = active == null ? null : active.Document;
    }
    catch (Exception) { inFront = null; }

    var before = "";
    var frontPath = "";
    try
    {
        before = inFront == null ? "" : inFront.Title;
        frontPath = inFront == null ? "" : inFront.PathName;
    }
    catch (Exception) { before = ""; frontPath = ""; }

    Func<string, string> canonical = delegate (string p)
    {
        if (string.IsNullOrEmpty(p)) return "";
        try { return System.IO.Path.GetFullPath(p).TrimEnd('\\', '/'); }
        catch (Exception) { return p.Trim(); }
    };

    // VERSION 4: DETACH AND AUDIT APPLY ONLY AS A FILE OPENS FROM DISK. A file
    // already open in this Revit - in front or behind - is refused with either
    // one, before anything is called.
    var alreadyOpenTitle = "";
    if (options.Count > 0)
    {
        try
        {
            foreach (Document open in doc.Application.Documents)
            {
                if (open == null || open.IsLinked) continue;
                var here = "";
                try { here = open.PathName ?? ""; }
                catch (Exception) { here = ""; }
                if (here.Length > 0 && string.Equals(canonical(here), canonical(path),
                                                     StringComparison.OrdinalIgnoreCase))
                {
                    alreadyOpenTitle = open.Title;
                    break;
                }
            }
        }
        catch (Exception) { alreadyOpenTitle = ""; }
    }

    // VERSION 4: NOTHING TO DETACH FROM. Revit's own file information, read
    // without opening the file. Not readable is not "not workshared": Revit
    // then decides, and its words are reported.
    var notWorkshared = false;
    if (detach && alreadyOpenTitle.Length == 0)
    {
        try
        {
            var info = BasicFileInfo.Extract(path);
            notWorkshared = info != null && !info.IsWorkshared;
        }
        catch (Exception) { notWorkshared = false; }
    }

    if (alreadyOpenTitle.Length > 0)
    {
        problem = "already open";
        findings.Add(string.Format("'{0}' is already open in this Revit, so it was NOT opened {1} - "
            + "Revit applies that only as it opens a file from disk. Nothing was changed. Close '{0}' "
            + "first, then ask again.", alreadyOpenTitle, asOpened));
    }
    else if (notWorkshared)
    {
        problem = "not workshared";
        findings.Add(string.Format("\"{0}\" is not a workshared model, so it has no central to "
            + "detach from - it was NOT opened. Nothing was changed. Ask again without detach to "
            + "open it as it is.", path));
    }
    // ALREADY IN FRONT IS NOT A FAILURE, and not a reason to reopen either -
    // reopening would be a real action with real risk, taken for nothing.
    else if (frontPath.Length > 0
        && string.Equals(canonical(frontPath), canonical(path), StringComparison.OrdinalIgnoreCase))
    {
        wasAlready = true;
        activated = true;
        activeAfter = before;
        findings.Add(string.Format("'{0}' was already the document in front - nothing was "
            + "changed.", before));
    }
    else
    {
        // VERSION 3: THE DOCUMENT THAT WILL BE LEFT BEHIND, BEFORE THE CALL -
        // whether it holds unsaved changes, and when its file was last written
        // (UTC, compared; shown in local time, as Explorer shows it). A read
        // that fails is "not known", never "nothing changed". And whether the
        // file asked for is already open in a window: the switch the write was
        // seen after, 3 times out of 3.
        var dirtyBefore = false;
        var dirtyBeforeKnown = false;
        DateTime? stampBefore = null;
        if (inFront != null)
        {
            try { dirtyBefore = inFront.IsModified; dirtyBeforeKnown = true; }
            catch (Exception) { dirtyBeforeKnown = false; }
            try
            {
                if (frontPath.Length > 0 && System.IO.File.Exists(frontPath))
                    stampBefore = System.IO.File.GetLastWriteTimeUtc(frontPath);
            }
            catch (Exception) { stampBefore = null; }
        }

        var targetInAWindow = false;
        try
        {
            foreach (Document open in doc.Application.Documents)
            {
                if (open == null || open.IsLinked) continue;
                var here = "";
                try { here = open.PathName ?? ""; }
                catch (Exception) { here = ""; }
                if (here.Length == 0 || !string.Equals(canonical(here), canonical(path),
                                                       StringComparison.OrdinalIgnoreCase))
                    continue;
                // Windows that cannot be counted are counted as one: the
                // caution below is the cautious answer.
                try { targetInAWindow = new UIDocument(open).GetOpenUIViews().Count > 0; }
                catch (Exception) { targetInAWindow = true; }
            }
        }
        catch (Exception) { targetInAWindow = false; }

        try
        {
            var uiapp = uidoc.Application;
            UIDocument opened;
            if (options.Count == 0)
            {
                opened = uiapp.OpenAndActivateDocument(path);
            }
            else
            {
                // VERSION 4: Revit's own options, its detach prompt turned off
                // (the last argument) so no dialog waits for an answer.
                var openOptions = new OpenOptions();
                openOptions.Audit = audit;
                if (detach)
                    openOptions.DetachFromCentralOption = DetachFromCentralOption.DetachAndPreserveWorksets;
                opened = uiapp.OpenAndActivateDocument(
                    ModelPathUtils.ConvertUserVisiblePathToModelPath(path), openOptions, false);
            }
            if (opened != null && opened.Document != null)
            {
                activeAfter = opened.Document.Title;
                // Read back from the document Revit opened, never assumed.
                if (detach)
                {
                    try { detachedAfter = opened.Document.IsDetached; }
                    catch (Exception) { detachedAfter = false; }
                }
            }
            activated = activeAfter.Length > 0;
        }
        catch (Exception error)
        {
            problem = error.Message;
            findings.Add(string.Format("Revit would not activate \"{0}\": {1}", path,
                error.Message));
        }

        // VERSION 5: NOT ACTIVATED IS READ BACK, NEVER ASSUMED. Revit has thrown
        // with the window in front all the same (OPEN_FAMILY_FOR_EDITING's
        // "internal error"), so what is in front is asked before a no is said.
        // And Revit handing nothing back with no error now gives its reason -
        // it said "NOT activated" with none at all (row 5b-2258).
        if (!activated)
        {
            try
            {
                var nowUi = uidoc == null ? null : uidoc.Application.ActiveUIDocument;
                var nowDoc = nowUi == null ? null : nowUi.Document;
                var nowPath = nowDoc == null ? "" : (nowDoc.PathName ?? "");
                if (nowPath.Length > 0 && string.Equals(canonical(nowPath), canonical(path),
                                                        StringComparison.OrdinalIgnoreCase))
                {
                    activated = true;
                    activeAfter = nowDoc.Title;
                    findings.Add(string.Format("Revit {0}, but '{1}' IS the document in front now - "
                        + "read back from Revit.", problem.Length > 0 ? "raised an error" : "handed "
                        + "no document back", activeAfter));
                }
            }
            catch (Exception) { }
            if (!activated && problem.Length == 0)
            {
                problem = "Revit did not bring it forward";
                findings.Add(string.Format("Revit was asked to bring \"{0}\" to the front and handed "
                    + "no document back, with no error - it is NOT in front. Click its window's tab "
                    + "in Revit to bring it forward by hand.", path));
            }
        }

        if (activated)
        {
            findings.Add(string.Format("'{0}' is now the document in front (was '{1}').",
                activeAfter, before.Length == 0 ? "<unknown>" : before));
        }

        // VERSION 4: what the options did, read back where Revit says.
        if (activated && detach)
        {
            findings.Add(detachedAfter
                ? string.Format("'{0}' was opened DETACHED from its central, worksets kept. It is a "
                    + "new model with no file yet - Save As to keep it. The central file was read, "
                    + "never written.", activeAfter)
                : string.Format("Revit opened '{0}' but it does NOT read as detached - treat it as "
                    + "connected to its central, and do not synchronize it until you have checked "
                    + "Collaborate > Worksharing.", activeAfter));
        }
        if (activated && audit)
        {
            findings.Add(string.Format("Revit was asked to audit '{0}' as it opened. Revit hands no "
                + "audit result back, so none is reported here.", activeAfter));
        }

        // VERSION 3: AND AFTER IT - READ BACK, as activeAfter is, whether Revit
        // took the activation or refused it. A WRITE IS SAID ONLY WHERE THE
        // FILE SHOWS ONE: its time moved - or, only when that time cannot be
        // read, the unsaved changes went. Changes gone from a file whose time
        // did not move are said as that, never as a write.
        if (inFront != null)
        {
            var dirtyAfter = false;
            var dirtyAfterKnown = false;
            try { dirtyAfter = inFront.IsModified; dirtyAfterKnown = true; }
            catch (Exception) { dirtyAfterKnown = false; }

            DateTime? stampAfter = null;
            try
            {
                if (frontPath.Length > 0 && System.IO.File.Exists(frontPath))
                    stampAfter = System.IO.File.GetLastWriteTimeUtc(frontPath);
            }
            catch (Exception) { stampAfter = null; }

            var stampKnown = stampBefore.HasValue && stampAfter.HasValue;
            var stampMoved = stampKnown && stampAfter.Value != stampBefore.Value;
            var dirtyKnown = dirtyBeforeKnown && dirtyAfterKnown;
            var changesGone = dirtyKnown && dirtyBefore && !dirtyAfter;
            leftBehindWritten = stampMoved || (changesGone && !stampKnown && frontPath.Length > 0);

            var behindName = before.Length == 0
                ? "The document that was in front" : "'" + before + "'";

            // Local time, as Explorer shows it; the date when it is not today,
            // and the milliseconds when the seconds alone read the same.
            var today = DateTime.Now.Date;
            Func<DateTime, bool, string> clock = delegate (DateTime utc, bool fine)
            {
                var local = utc.ToLocalTime();
                return local.ToString((local.Date == today ? "" : "yyyy-MM-dd ")
                    + (fine ? "HH:mm:ss.fff" : "HH:mm:ss"),
                    System.Globalization.CultureInfo.InvariantCulture);
            };

            if (leftBehindWritten)
            {
                var signs = new List<string>();
                if (stampMoved)
                {
                    var sameSecond = clock(stampBefore.Value, false)
                        == clock(stampAfter.Value, false);
                    signs.Add(string.Format("its file's time moved from {0} to {1}",
                        clock(stampBefore.Value, sameSecond), clock(stampAfter.Value, sameSecond)));
                }
                if (changesGone) signs.Add("it had unsaved changes before and has none now");
                findings.Add(string.Format("{0} WAS WRITTEN TO ITS FILE while Revit {1} - {2}. "
                    + "Heron did not ask Revit to save it (row 5b-1851). A save cannot be "
                    + "undone: the file at {3} now holds what was open.",
                    behindName, activated ? "switched windows" : "was asked to switch windows",
                    string.Join(", and ", signs), frontPath));
            }
            else if (changesGone)
            {
                findings.Add(string.Format("{0} no longer shows unsaved changes, {1} - Heron "
                    + "saved nothing, and cannot say what changed it (row 5b-1851).", behindName,
                    frontPath.Length == 0
                        ? "and it has no file" : "but its file's time did not change"));
            }
            else if (activated && dirtyKnown && dirtyBefore && dirtyAfter)
            {
                findings.Add(string.Format("{0}, now behind, still had unsaved changes when Heron "
                    + "looked - Heron saved nothing.{1}", behindName, targetInAWindow
                    ? " The document brought forward was already open in a window, and a switch "
                      + "like that has been seen to make Revit save the document left behind, "
                      + "unasked (row 5b-1851) - look at its file's time before trusting that it "
                      + "is unsaved."
                    : ""));
            }

            if (!stampKnown && !dirtyKnown)
            {
                findings.Add(string.Format("Heron could not read whether {0} was written while "
                    + "Revit switched windows - neither its file's time nor its unsaved changes "
                    + "could be read.", before.Length == 0 ? "the document that was in front"
                    : "'" + before + "'"));
            }
        }
    }
}

// VERSION 6 (row 5b-2690): the reason as the card's own no, for the answer's
// first lines - only where nothing was done. A file written while Revit was
// asked to switch is something done, so it is not filled then.
var refused = !activated && !leftBehindWritten ? problem : "";

findings.Insert(0, string.Format("{0}; in front now: {1}",
    activated ? (wasAlready ? "already in front" : "activated") : "NOT activated",
    activeAfter.Length == 0 ? "<unchanged>" : activeAfter));
