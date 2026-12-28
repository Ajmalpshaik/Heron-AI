// Heron-Agent:  HERON-REVIT-TSA-006, HERON-REVIT-TRN-005, HERON-REVIT-WRN-016, HERON-REVIT-CTX-007, HERON-REVIT-ELE-010, HERON-KRN-EVD-014, HERON-KRN-HUM-018
// Heron-Step:   6
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Heron.Bridge;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The first code in Heron that can change a model.
    ///
    /// ========================= RUN, AND MEASURED ========================
    /// IT HAS RUN, AND IT HAS BEEN MEASURED. NEEDS-CHECKING Group D records
    /// it against a real model: preview_move returned an approval token,
    /// move_elements accepted it, and the reply was ok: true, moved: 3,
    /// blocked: 0, skipped: 0, warnings: 0, under a single undo entry reading
    /// "Heron: move ducts up 200 mm". D3 - "move them, then MEASURE one" -
    /// passed on 2026-10-17 in Revit 2024: all three ducts +200.0000 mm, the
    /// pinned control unmoved, one undo. This banner said "never loaded into
    /// Revit" until 2026-09-21 and "nobody has put a tape measure on the
    /// result" until 2026-11-20, each long after the run that disproved it -
    /// and a warning a reader can disprove in a minute discredits the rest.
    /// FRAGMENT-ISSUES section 5b, rows 9 and 665.
    ///
    /// WHAT THAT DOES NOT SETTLE: whether writing is switched on. That is
    /// HeronPermissions' and the owner's (D-19), not this file's.
    /// ===================================================================
    ///
    /// It is deliberately shaped to REFUSE rather than to guess. Every check
    /// below exists because the alternative is a change that lands somewhere
    /// nobody was looking:
    ///
    ///   Golden Rule 16  one TransactionGroup, so one Ctrl+Z puts it back
    ///   Golden Rule 17  nothing writes without a preview the user accepted
    ///   Golden Rule 20  the document is pinned by identity, not by which
    ///                   window happens to be in front
    ///   Golden Rule 21  the preview expires, and the count is taken again
    ///                   immediately before the write
    ///
    /// The order matters. Each check is cheap and each one refuses before
    /// anything irreversible starts, so the expensive, dangerous part is only
    /// reached when everything else has already agreed.
    /// </summary>
    internal static class RevitWrite
    {
        /// <summary>
        /// How long an accepted preview stays valid.
        ///
        /// Short on purpose. A preview is a statement about a model at one
        /// instant, and the model is being edited by a person - and possibly
        /// by other people through a central file. Two minutes is long enough
        /// to read a sentence and answer it, and short enough that a preview
        /// found in yesterday's chat scrollback is dead rather than dangerous.
        /// </summary>
        private static readonly TimeSpan PreviewLifetime = TimeSpan.FromMinutes(2);

        private static readonly object PreviewLock = new object();
        private static Preview _pending;

        /// <summary>
        /// What the user was shown and therefore what they agreed to.
        ///
        /// The id SET is kept, not just the count. Golden Rule 21 requires the
        /// count to be taken again before writing, but a count alone cannot
        /// tell the difference between "nothing changed" and "one duct was
        /// deleted while another was drawn". Both give 247. Only one of them
        /// is the model the user looked at.
        /// </summary>
        private sealed class Preview
        {
            public string Token;
            public string DocumentKey;
            public string DocumentTitle;
            // The FILE the preview was made in - "" for a model never saved.
            // Compared beside the key since 2026-12-03 (5b row 1060): two
            // copies of one file share the key and every element id, so only
            // the path tells them apart.
            public string DocumentPath;
            public string Category;
            public MoveScope Scope;
            public double MillimetresUp;
            public HashSet<ElementId> Ids;
            public List<ElementId> Skipped;
            public DateTime CreatedUtc;

            public bool HasExpired
            {
                get { return DateTime.UtcNow - CreatedUtc > PreviewLifetime; }
            }
        }

        // ------------------------------------------------------------ routing

        public static string Run(UIApplication app, string request, string op)
        {
            switch (op)
            {
                case "preview_move":
                    return PreviewMove(app,
                        Json.ReadString(request, "category"),
                        Json.ReadString(request, "millimetres"),
                        Json.ReadString(request, "wholeModel"), request);

                case "move_elements":
                    // "approvalToken", NOT "token". BridgeServer.Dispatch has already
                    // spent "token" on authentication before this method is reached, so a
                    // request carrying the approval slip under that name never arrives -
                    // it is refused at the door as unauthenticated. One key cannot be two
                    // secrets. Found 2026-09-07, the first time the write path was run.
                    //
                    // AND THE CHAT ASKING (Q-88): the undo guard records which
                    // chat kept the move, and only that chat is sent Undo for it.
                    return ExecuteMove(app, Json.ReadString(request, "approvalToken"),
                        HeronConversation.ChatOf(
                            Json.ReadString(request, HeronConversation.EnvelopeField)));

                default:
                    return null;      // not ours; RevitOperations reports it
            }
        }

        // ------------------------------------------------------------ preview

        /// <summary>
        /// Works out what WOULD happen, changes nothing, and remembers it so
        /// the answer can be checked again before it is acted on.
        ///
        /// Counting is a read, so this needs no permission beyond READ and no
        /// transaction. It is refused when writing is switched off anyway -
        /// offering a preview of something Heron is not allowed to do wastes
        /// the user's time and reads as though the change is about to happen.
        /// </summary>
        private static string PreviewMove(UIApplication app, string category, string millimetresText,
                                          string wholeModelText, string request)
        {
            // This operation is declared ANALYZE - it genuinely changes
            // nothing - so the gate in RevitOperations has already let it
            // through. What is checked here is the risk of the operation it is
            // a preview OF: showing somebody a change Heron is not permitted
            // to make reads as though it is about to happen, and wastes the
            // time they spend deciding.
            //
            // Read from the registry rather than named as a literal, so this
            // and the gate cannot come to disagree about what a move costs.
            var refusal = Refuse(HeronOperationRegistry.RiskOf("move_elements"));
            if (refusal != null) return refusal;

            double millimetres;
            var bad = ReadDistance(millimetresText, out millimetres);
            if (bad != null) return bad;

            // THE MODEL THE CHAT WORKS ON, BEFORE ANYTHING IS COUNTED (row
            // 5b-2395). The preview named no model, so it was worked out from
            // what is selected or shown in whichever was in front, remembered
            // here, and refused only by the chat, afterwards.
            var notInFront = RevitPinnedModel.NotInFront(app, request, "moved", HeronPicture.BehindMove);
            if (notInFront != null) return notInFront;

            Document doc;
            var noDoc = PinnedDocument(app, out doc);
            if (noDoc != null) return noDoc;

            var otherProject = RevitPinnedModel.OtherProject(app, doc, request, "moved");
            if (otherProject != null) return otherProject;

            BuiltInCategory builtIn;
            var unknown = RevitOperations.ResolveCategory(category, out builtIn);
            if (unknown != null) return unknown;

            // WHICH ONES - D-228, row 5b-666: the selection first, else the
            // active view, the whole model only when the modeller said so.
            MoveScope scope;
            var noScope = ScopeOf(app, doc, builtIn, category.Trim(), IsTrue(wholeModelText), out scope);
            if (noScope != null) return noScope;

            ICollection<ElementId> found;
            var unlisted = scope.Pool(doc, builtIn, out found);
            if (unlisted != null) return unlisted;

            List<ElementId> movable;
            Skips skipped;
            Partition(doc, found, out movable, out skipped);

            if (movable.Count == 0)
            {
                return Json.Error("nothing_to_move",
                    "Nothing " + scope.Where(category.Trim()) + " in " + doc.Title + " can be moved: " +
                    Describe(0, skipped, category) + ". Nothing was changed.");
            }

            var preview = new Preview
            {
                Token = Guid.NewGuid().ToString("N").Substring(0, 12),
                DocumentKey = DocumentKey(doc),
                DocumentTitle = doc.Title,
                DocumentPath = PathOf(doc),
                Category = category.Trim(),
                Scope = scope,
                MillimetresUp = millimetres,
                Ids = new HashSet<ElementId>(movable),
                Skipped = skipped.All(),
                CreatedUtc = DateTime.UtcNow,
            };

            lock (PreviewLock) { _pending = preview; }

            return Json.Ok(
                // Named apart from the session token on purpose - see the note at the
                // move_elements case above.
                Json.Str("approvalToken", preview.Token),
                Json.Num("willMove", movable.Count),
                Json.Num("willSkip", skipped.Count),
                // WHY, BY REASON - null when nothing is skipped. `willSkip` alone
                // cannot say which of three different things the user has to do.
                Json.Str("skipReasons", skipped.Why()),
                Json.Str("category", preview.Category),
                // WHICH ONES THE PREVIEW TOOK, and its first line says it in
                // words: "3 selected ducts", "42 ducts in view Level 1 - Mech",
                // "724 ducts in the whole model" (D-228, row 5b-666).
                Json.Str("scope", scope.Kind),
                Json.Str("scopeSays", scope.Says(movable.Count, preview.Category)),
                Json.Str("distance", HeronUnits.DescribeMillimetres(millimetres)),
                Json.Str("document", doc.Title),
                Json.Str("documentPath", string.IsNullOrEmpty(doc.PathName) ? null : doc.PathName),
                Json.Str("projectKey", RevitOperations.ProjectKey(doc)),
                Json.Str("creationGuid", RevitOperations.CreationGuid(doc)),
                Json.Num("expiresInSeconds", (long)PreviewLifetime.TotalSeconds),
                Json.Str("summary", scope.Says(movable.Count, preview.Category) + Skipping(skipped) +
                                    " " + HeronUnits.DescribeVerticalMove(millimetres) +
                                    " in " + doc.Title));
        }

        // ------------------------------------------------------------ execute

        /// <summary>
        /// Applies an accepted preview, having proved it is still true.
        ///
        /// EVERY refusal here happens before the transaction opens. Once
        /// ElementTransformUtils has run there is a change in the model that
        /// only a rollback removes, so the cheap checks are spent first and
        /// the expensive one last.
        /// </summary>
        private static string ExecuteMove(UIApplication app, string token, string chat)
        {
            // Belt and braces. The gate in RevitOperations is the primary
            // check and has already run; this is the second one, kept because
            // this is the only method in Heron that can change a model and the
            // cost of a check is nothing against the cost of one being
            // missed. It reads the SAME registry entry, so the two cannot
            // drift into disagreeing.
            var refusal = Refuse(HeronOperationRegistry.RiskOf("move_elements"));
            if (refusal != null) return refusal;

            Preview preview;
            lock (PreviewLock) { preview = _pending; }

            if (preview == null)
            {
                return Json.Error("no_preview",
                    "There is nothing waiting to be approved. Ask for the change again and " +
                    "Heron will show what it would do first.");
            }

            if (string.IsNullOrEmpty(token) || token != preview.Token)
            {
                // Not pedantry. If two chats are talking to one Revit, an
                // approval meant for one preview must never execute another.
                return Json.Error("wrong_preview",
                    "That approval does not match what Heron is waiting on. Ask for the " +
                    "change again so you are approving what will actually happen.");
            }

            if (preview.HasExpired)
            {
                lock (PreviewLock) { _pending = null; }
                return Json.Error("preview_expired",
                    "That preview is more than " + (long)PreviewLifetime.TotalMinutes +
                    " minutes old, so it no longer describes the model. Ask again for a " +
                    "fresh one - nothing was changed.");
            }

            Document doc;
            var noDoc = PinnedDocument(app, out doc);
            if (noDoc != null) return noDoc;

            // GOLDEN RULE 20. The preview was made about ONE document. If the
            // user has since clicked into another project - or closed and
            // reopened this one - the front window is no longer the thing they
            // approved. Following it is how a change lands in the wrong
            // building with every step individually correct.
            //
            // AND THE FILE, since 2026-12-03 (5b row 1060, the owner's answer
            // on issue #1103). Two copies of one file carry one key and the
            // same element ids, so the re-count below would match and the
            // move would land in whichever copy is in front. The path is
            // compared BESIDE the key, never inside it: a Save As keeps the
            // key and changes the path, and must not read as "closed".
            var sameKey = DocumentKey(doc) == preview.DocumentKey;
            if (!sameKey || !SamePath(PathOf(doc), preview.DocumentPath))
            {
                lock (PreviewLock) { _pending = null; }

                // TWO DIFFERENT THINGS HAVE HAPPENED, and Golden Rule 20 treats
                // them differently, so Heron must not report them alike.
                //
                //   Still open, just not in front  -> the user clicked away.
                //      Recoverable in one click, and saying so saves them
                //      re-doing the whole request.
                //
                //   Gone                           -> "if the pinned document
                //      closes, stop". Telling someone to click back to a model
                //      that is no longer open sends them looking for something
                //      that does not exist, at the exact moment they are
                //      already unsure what just happened to their work.
                //
                //   Same model, another file      -> a second copy of the file
                //      is in front, or the model was saved under a new name.
                //      Neither is "closed", and Heron cannot tell which, so it
                //      says both and asks again (5b row 1060).
                if (IsStillOpen(app, preview.DocumentKey, preview.DocumentPath))
                {
                    return Json.Error("document_not_in_front",
                        "That preview was made for " + Named(preview.DocumentTitle, preview.DocumentPath,
                                                             doc.Title) + ", but " +
                        Named(doc.Title, PathOf(doc), preview.DocumentTitle) + " is in front now. " +
                        preview.DocumentTitle +
                        " is still open - click back to it and ask again. Nothing was changed.");
                }

                if (sameKey)
                {
                    return Json.Error("document_other_file",
                        "That preview was made for the file " + FileWords(preview.DocumentPath) +
                        ", but the file in front is " + FileWords(PathOf(doc)) +
                        " - another copy of that model, or the same model saved under a new " +
                        "name. Nothing was changed - ask again.");
                }

                return Json.Error("document_closed",
                    preview.DocumentTitle + " has been closed since that preview, so Heron has " +
                    "stopped rather than moving elements in " + doc.Title +
                    " instead. Nothing was changed.");
            }

            // AND ITS NAME, by the shared rule (row 5b-2395). Two projects never
            // saved have no file to compare, and on Revit 2020 to 2023 two of one
            // template have one key as well, so both comparisons above pass with
            // the other one in front. For a saved model this adds nothing.
            var previewed = Json.Obj(Json.Str("document", preview.DocumentTitle),
                                     Json.Str("documentPath", preview.DocumentPath));
            var notInFront = RevitPinnedModel.NotInFront(app, previewed, "moved", HeronPicture.BehindMove);
            if (notInFront != null)
            {
                lock (PreviewLock) { _pending = null; }
                return notInFront;
            }

            // GOLDEN RULE 21. Take the count again, right now, against the
            // same document. A preview accepted for 247 must never quietly
            // execute on 261.
            BuiltInCategory builtIn;
            var unknown = RevitOperations.ResolveCategory(preview.Category, out builtIn);
            if (unknown != null) return unknown;

            // THE SAME ONES, asked again the same way - the selection's own
            // elements, the same view, or the whole model (D-228).
            ICollection<ElementId> found;
            var unlisted = preview.Scope.Pool(doc, builtIn, out found);
            if (unlisted != null)
            {
                lock (PreviewLock) { _pending = null; }
                return unlisted;
            }

            List<ElementId> movable;
            Skips skipped;
            Partition(doc, found, out movable, out skipped);

            var now = new HashSet<ElementId>(movable);
            if (!now.SetEquals(preview.Ids))
            {
                lock (PreviewLock) { _pending = null; }

                // SAY WHAT THE SET CHECK ACTUALLY FOUND, not two counts.
                // This used to report "it described 247 ducts and there are
                // now 247", which is the exact case the Preview class says a
                // count cannot see - one deleted while another was drawn.
                // A modeller reading a refusal whose reason is two identical
                // numbers concludes Heron is broken, at the moment it is
                // protecting them correctly.
                // FRAGMENT-ISSUES section 5b, row 11.
                var appeared = 0;
                foreach (var id in now) if (!preview.Ids.Contains(id)) appeared++;
                var gone = 0;
                foreach (var id in preview.Ids) if (!now.Contains(id)) gone++;

                var what = new List<string>(2);
                if (gone > 0)
                    what.Add(gone == 1 ? "one of them is gone"
                                       : gone.ToString(CultureInfo.InvariantCulture) + " of them are gone");
                if (appeared > 0)
                    what.Add(appeared == 1 ? "one new one has appeared"
                                           : appeared.ToString(CultureInfo.InvariantCulture) + " new ones have appeared");

                return Json.Error("model_moved_on",
                    "The model changed since that preview. It described " +
                    preview.Ids.Count.ToString(CultureInfo.InvariantCulture) + " " +
                    preview.Category + ", and " + string.Join(", and ", what.ToArray()) +
                    ". Nothing was changed. Ask again to see the current picture.");
            }

            var up = new XYZ(0, 0, HeronUnits.MillimetresToFeet(preview.MillimetresUp));
            // WHAT REVIT'S OWN UNDO HISTORY WILL SAY, so it has to read like
            // something a person did - "Heron: move ducts down 50 mm", never
            // "up -50 mm". Golden Rule 16 makes this the one entry the user
            // sees for the whole operation; it is the label on their undo.
            var name = "Heron: move " + preview.Category + " " +
                       HeronUnits.DescribeVerticalMove(preview.MillimetresUp);

            var handler = new CollectWarnings();

            // THE JOB'S OWN WORKFLOW ID, so the line this move writes and the
            // line the dispatcher writes for the same job can be joined - which
            // ducts moved, beside which Revit ran it and how long it took. This
            // minted a second id until 2026-11-20, and every move wrote two
            // lines nothing could join (FRAGMENT-ISSUES 5b row 1061). A fresh
            // one only where no job is running on this thread, which the
            // dispatcher's door never allows: the record is still written.
            var workflow = RevitDispatcher.RunningWorkflow ?? HeronIdentity.NewWorkflowId();

            // WHAT ACTUALLY MOVED, which is not the same as what was asked to.
            // Filled in by Verify. Declared out here because the answer has to
            // outlive the transaction that produced it.
            int reallyMoved = 0, partly = 0, blocked = 0, unverified = 0;

            // WHICH ones, not just how many. Filled in by Verify alongside
            // the counts, and read by the audit record below.
            var verdicts = new Verdicts();

            // GOLDEN RULE 16. ONE group, named, so the whole thing is a single
            // entry in Revit's undo stack whatever happened inside it. The
            // user must be able to reverse Heron with one keystroke, and a
            // change that takes four Ctrl+Z to undo is one the user stops
            // trusting after the first time it surprises them.
            //
            // AND WATCHED, like every write job: a move adds nothing, but its
            // rollback must not take the last kept job's elements with it any
            // more than a fragment's may. RevitFragment.RollBackAndCheck.
            string kept;
            using (var watch = RevitFragment.Watch(doc, name, name))
            using (var group = new TransactionGroup(doc, name))
            {
                group.Start();
                try
                {
                    using (var transaction = new Transaction(doc, name))
                    {
                        transaction.Start();

                        var options = transaction.GetFailureHandlingOptions();
                        options.SetFailuresPreprocessor(handler);
                        options.SetClearAfterRollback(true);
                        transaction.SetFailureHandlingOptions(options);

                        // WHERE EVERYTHING WAS, BEFORE. The only evidence that
                        // survives the next four lines - see Verify below for
                        // why "it did not throw" is not evidence at all.
                        var before = ProbeAll(doc, movable);

                        ElementTransformUtils.MoveElements(doc, movable, up);

                        // Positions do not update until the document has
                        // regenerated, so a check before this would compare
                        // each element against itself and pass every time.
                        doc.Regenerate();

                        Verify(doc, movable, before, up,
                               out reallyMoved, out partly, out blocked, out unverified,
                               verdicts);

                        if (transaction.Commit() != TransactionStatus.Committed)
                        {
                            // WHAT REVIT OBJECTED TO, IN ITS OWN WORDS, and
                            // that the move was rolled back - as the fragment
                            // path has said since package C3. This was one
                            // fixed sentence until 2026-11-20 that named
                            // neither (FRAGMENT-ISSUES 5b row 1062). Read
                            // before the rollback: the preprocessor wrote it
                            // at the commit.
                            var refused = handler.Said.RefusedSentence();
                            var why = refused.Length == 0
                                ? "Revit did not accept the change."
                                : refused;
                            var after = RevitFragment.RollBackAndCheck(group, doc, watch);
                            var undone = after.Held;
                            return Failed(workflow, preview, handler, why + " " + (undone
                                ? "The move was rolled back completely, so nothing was moved and the model is as it was."
                                : NotHeld(after))
                                + Also(after));
                        }
                    }

                    // A REVIT DIALOG HERON DECLINED STOPS THE MOVE before it is
                    // kept, as it stops a fragment - see HeronDialogWatch. Its
                    // rollback is checked like every other one.
                    if (HeronDialogWatch.Refused)
                    {
                        var after = RevitFragment.RollBackAndCheck(group, doc, watch);
                        var unwound = after.Held;
                        return Failed(workflow, preview, handler,
                            HeronDialogWatch.Armed.RefusedSentence() + (unwound
                                ? " The move was rolled back completely, so the model is as it was."
                                : " " + NotHeld(after))
                            + Also(after));
                    }

                    // A move adds nothing, so there is no note to carry: the
                    // move's reply has no verdict, and KeepAndWatch's only words are
                    // about a job kept before this one.
                    //
                    // WHAT IT COUNTED, for the undo guard (D-157): the elements
                    // verified to have moved, wholly or partly. A move that
                    // shifted none is not offered to `undo_own` - and one that
                    // did is offered to this chat alone (Q-88).
                    //
                    // NULL IS REVIT NOT REPORTING THE GROUP KEPT, and then the
                    // move is not answered as made, below the group (2026-12-21).
                    kept = RevitFragment.KeepAndWatch(group, doc, watch, reallyMoved + partly, true, chat);
                }
                catch (Exception ex)
                {
                    // Complete rollback, then say so. A partial move is worse
                    // than no move: it looks like it worked.
                    //
                    // The rollback CANNOT be allowed to throw here. If it did,
                    // its exception would replace the one being reported - and
                    // the user would be told the group could not be rolled back
                    // instead of what actually went wrong with their move. The
                    // second error is the less useful of the two, and it would
                    // arrive at the worst possible moment. See
                    // RevitFragment.SafeRollBack, which RollBackAndCheck calls.
                    // ROLLED BACK ONLY WHEN REVIT SAYS SO (row 10), and only
                    // when the rollback check found nothing standing.
                    var after = RevitFragment.RollBackAndCheck(group, doc, watch);
                    var rolledBack = after.Held;
                    return Failed(workflow, preview, handler,
                        (rolledBack
                            ? "The move failed and was rolled back completely, so the model is as it was."
                            : "The move failed. " + NotHeld(after))
                        + " Revit said: " + ex.Message + Also(after));
                }
            }

            lock (PreviewLock) { _pending = null; }

            // The preview above is spent either way: a second go at it could move
            // the same elements twice.
            if (kept == null)
            {
                RevitDispatcher.NoteRollback(false, false);
                return Failed(workflow, preview, handler,
                    "The move ran, and Revit did not report it as kept when Heron closed "
                    + "its undo entry - so the model may hold it or not. Look at the model, "
                    + "and at Revit's Undo list, before trusting it or asking again.");
            }

            // After the group is assimilated, never inside it: a redraw is not
            // part of the change and must not be able to affect whether the
            // change is reported as having happened.
            TryRefresh(app);

            // WHAT WAS TOUCHED, not just how many. docs/21 section 13 and
            // docs/12 section 5: the audit log carries document identity,
            // element UniqueIds and the transaction group name, all keyed by
            // Workflow ID.
            //
            // The count alone cannot answer the question anybody actually asks
            // after something goes wrong - "WHICH ducts did it move?" - and
            // that question is the entire point of an append-only record. With
            // the ids in the log it is a query; without them the log can only
            // confirm that something happened to some number of things.
            //
            // UniqueId rather than ElementId on purpose: an ElementId is only
            // meaningful inside one open document, and the log outlives the
            // session. A UniqueId identifies the element across saves, and
            // across the central file.
            // WHICH ONES MOVED, and - only when they differ - which ones did
            // not. In the ordinary case every attempted element moved, so
            // `elements` is exactly what it always was and nothing is added.
            // When it is not the ordinary case, the record says so by name
            // rather than leaving a reader to infer it from five counts.
            // FRAGMENT-ISSUES section 5b, row 12.
            var record = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("document", doc.Title),
                new KeyValuePair<string, string>("documentId", preview.DocumentKey),
                new KeyValuePair<string, string>("category", preview.Category),
                // VERIFIED against the model, not the number Heron asked to
                // move. The four are recorded separately because an audit that
                // says "moved 5" when 5 did not budge is worse than no audit.
                new KeyValuePair<string, string>("moved", reallyMoved.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("attempted", movable.Count.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("partly", partly.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("blocked", blocked.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("unverified", unverified.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("millimetres", preview.MillimetresUp.ToString("0.###", CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("warnings", handler.Count.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("undoEntry", name),
                new KeyValuePair<string, string>("elements", UniqueIds(doc, verdicts.Moved)),
                new KeyValuePair<string, string>("skippedElements", UniqueIds(doc, skipped.All())),
                new KeyValuePair<string, string>("skipReasons", skipped.Why()),
            };

            if (verdicts.Moved.Count != movable.Count)
            {
                record.Add(new KeyValuePair<string, string>(
                    "attemptedElements", UniqueIds(doc, movable)));
                if (verdicts.Partly.Count > 0)
                    record.Add(new KeyValuePair<string, string>(
                        "partlyElements", UniqueIds(doc, verdicts.Partly)));
                if (verdicts.Blocked.Count > 0)
                    record.Add(new KeyValuePair<string, string>(
                        "blockedElements", UniqueIds(doc, verdicts.Blocked)));
                if (verdicts.Unverified.Count > 0)
                    record.Add(new KeyValuePair<string, string>(
                        "unverifiedElements", UniqueIds(doc, verdicts.Unverified)));
            }

            HeronAudit.Record(workflow, "move_elements", true, record);

            return Json.Ok(
                Json.Num("moved", reallyMoved),
                Json.Num("skipped", skipped.Count),
                Json.Str("skipReasons", skipped.Why()),
                // Three counts that are normally zero and must never be
                // folded into "moved" when they are not. `blocked` in
                // particular is the one Revit itself will not tell you about.
                Json.Num("partly", partly),
                Json.Num("blocked", blocked),
                Json.Num("unverified", unverified),
                Json.Str("category", preview.Category),
                // Carries its DIRECTION, because the one caller that reads
                // this builds the sentence "Moved 9 ducts <distance> in X" -
                // and a bare "-50 mm" there is how the reply came to say
                // "Moved 9 ducts -50 mm".
                Json.Str("distance", HeronUnits.DescribeVerticalMove(preview.MillimetresUp)),
                Json.Str("document", doc.Title),
                Json.Str("documentPath", string.IsNullOrEmpty(doc.PathName) ? null : doc.PathName),
                Json.Str("projectKey", RevitOperations.ProjectKey(doc)),
                Json.Str("creationGuid", RevitOperations.CreationGuid(doc)),
                Json.Num("warnings", handler.Count),
                Json.Str("undo", "One Ctrl+Z in Revit puts this back."),
                Json.Str("undoEntry", name));
        }

        // ------------------------------------------------------------ helpers

        // THE MOVE'S OWN SafeRollBack LIVED HERE until 2026-10-17, a copy of
        // RevitFragment's. Every write job's group is now rolled back through
        // RevitFragment.RollBackAndCheck, which calls the SafeRollBack left there
        // - and that one carries this copy's reasoning: why a rollback must
        // never throw, why it answers Revit's status (FRAGMENT-ISSUES row 10),
        // and why both of its guards stay.

        /// <summary>
        /// Why the move's rollback is not called complete. A move adds no
        /// element, so the rollback check's second witness has nothing to count
        /// and this is Revit's status almost always - but when the check DID
        /// find something standing, Revit's status is not what failed, and the
        /// sentence says what was found instead.
        /// </summary>
        private static string NotHeld(HeronRollbackWitness.Outcome after)
        {
            return after.Reported ? after.ModelSentence() : RollbackNotConfirmed;
        }

        /// <summary>What the rollback took from the job kept before, if anything.</summary>
        private static string Also(HeronRollbackWitness.Outcome after)
        {
            var also = after.Also();
            return also.Length == 0 ? "" : " " + also;
        }

        private const string RollbackNotConfirmed =
            "Revit did not confirm the rollback. Heron closes the change as it returns, which "
            + "undoes anything still open, but it cannot say so for certain - look at the "
            + "elements, or at Undo, before going on.";

        private static string Failed(string workflow, Preview preview, CollectWarnings handler,
                                     string message)
        {
            lock (PreviewLock) { _pending = null; }
            HeronAudit.Record(workflow, "move_elements", false, new[]
            {
                new KeyValuePair<string, string>("document", preview.DocumentTitle),
                new KeyValuePair<string, string>("category", preview.Category),
                new KeyValuePair<string, string>("reason", message),
                new KeyValuePair<string, string>("warnings", handler.Count.ToString(CultureInfo.InvariantCulture)),
            });
            return Json.Error("move_failed", message);
        }

        /// <summary>
        /// Is the pinned document still open in this Revit, even if it is not
        /// the one in front?
        ///
        /// LINKED DOCUMENTS ARE EXCLUDED. Application.Documents contains every
        /// loaded link as well as the projects the user opened - an
        /// architectural model linked into an MEP job is in that collection and
        /// is not something the user ever chose to work in. Counting one as
        /// "still open" would let a refusal point at a model that cannot be
        /// clicked back to.
        /// </summary>
        private static bool IsStillOpen(UIApplication app, string documentKey, string documentPath)
        {
            if (app == null || app.Application == null) return false;

            try
            {
                foreach (Document open in app.Application.Documents)
                {
                    if (open == null || open.IsLinked) continue;
                    // The key AND the file: a second copy of the file shares
                    // the key, and pointing at it would be "click back" to the
                    // wrong model (5b row 1060).
                    if (DocumentKey(open) == documentKey
                        && SamePath(PathOf(open), documentPath)) return true;
                }
            }
            catch
            {
                // Enumerating documents is a convenience for the wording of a
                // refusal that is happening either way. If it fails, the
                // refusal still stands - it just takes the more cautious of
                // the two messages.
                return false;
            }

            return false;
        }

        /// <summary>
        /// A point on this element that can be compared before and after a move.
        ///
        /// Not for reporting and not for geometry - only for answering "did
        /// this actually move?". Three routes because elements keep their
        /// position in different places: a point for a placed family, a curve
        /// for a duct or pipe, and a bounding box for everything else.
        ///
        /// Returns null when none of the three works, and the caller counts
        /// that as UNVERIFIED rather than as moved. A thing that cannot be
        /// checked must never be reported as checked.
        /// </summary>
        private static XYZ ProbePoint(Element element)
        {
            if (element == null) return null;

            var point = element.Location as LocationPoint;
            if (point != null) return point.Point;

            var curve = element.Location as LocationCurve;
            if (curve != null && curve.Curve != null) return curve.Curve.Evaluate(0.5, true);

            try
            {
                var box = element.get_BoundingBox(null);
                if (box != null) return (box.Min + box.Max) * 0.5;
            }
            catch
            {
                // A bounding box can throw on an element with no geometry in
                // the current view. Not knowing where something is is a normal
                // outcome here, and it is reported as such.
            }
            return null;
        }

        private static Dictionary<ElementId, XYZ> ProbeAll(Document doc, IList<ElementId> ids)
        {
            var where = new Dictionary<ElementId, XYZ>();
            foreach (var id in ids)
            {
                var point = ProbePoint(doc.GetElement(id));
                if (point != null) where[id] = point;
            }
            return where;
        }

        /// <summary>
        /// Did the elements actually move, and by how much.
        ///
        /// THE REASON THIS EXISTS, and it is not a hypothetical.
        ///
        /// `ElementTransformUtils.MoveElements` RETURNS NORMALLY AND MOVES
        /// NOTHING when an element cannot be moved - a member of a group is the
        /// case that matters here. No exception, no return value, no warning.
        /// Counting "it did not throw" as "it moved" reports *"Moved 5, skipped
        /// 0"* for five air terminals that have not shifted by a millimetre.
        /// That was proved against a real model in the owner's earlier work,
        /// and it is exactly the "succeeded and did nothing" failure
        /// [D-30](../../docs/DECISIONS.md) makes every fragment prove against.
        ///
        /// Heron already skips PINNED elements before it gets here, which
        /// covers one half of that case and not the other: a group member is
        /// not pinned, so it passes the filter and then silently does not move.
        ///
        /// The only honest evidence is the position itself, so that is what is
        /// compared. Four outcomes, kept apart because they need different
        /// answers from the user:
        ///
        ///   moved       it is where it was asked to be
        ///   partly      it moved, but not the whole way - constrained by a
        ///               host or an attachment, which is legitimate
        ///   blocked     it did not move at all, and Revit reported no error
        ///   unverified  its position could not be read either side
        ///
        /// Nothing here rolls the move back. A blocked element is a fact to
        /// report, not a failure - and rolling back the ones that DID move
        /// because one did not would be its own surprise.
        /// </summary>
        /// <summary>
        /// What Verify found, element by element - the answer it has always
        /// worked out and used to discard.
        ///
        /// Four lists rather than a dictionary because the audit writes them
        /// as four lists, and because every element lands in exactly one.
        /// </summary>
        private sealed class Verdicts
        {
            public readonly List<ElementId> Moved = new List<ElementId>();
            public readonly List<ElementId> Partly = new List<ElementId>();
            public readonly List<ElementId> Blocked = new List<ElementId>();
            public readonly List<ElementId> Unverified = new List<ElementId>();
        }

        private static void Verify(Document doc, IList<ElementId> ids,
                                   Dictionary<ElementId, XYZ> before, XYZ asked,
                                   out int moved, out int partly,
                                   out int blocked, out int unverified,
                                   Verdicts verdicts)
        {
            moved = 0; partly = 0; blocked = 0; unverified = 0;

            // One millimetre, in Revit's feet. The tolerance has to be smaller
            // than the smallest move worth asking for and larger than the noise
            // in a coordinate, and a millimetre is both.
            var tolerance = HeronUnits.MillimetresToFeet(1.0);

            // A move of nothing is a move nobody can measure. Asked for zero,
            // every element is where it should be, and comparing would report
            // all of them blocked.
            var askedForNothing = asked.GetLength() < tolerance;

            foreach (var id in ids)
            {
                var now = ProbePoint(doc.GetElement(id));
                XYZ was;

                // EVERY BRANCH ALSO KEEPS THE ID. It used to keep only the
                // count, and the audit then wrote the list of ids it had
                // ATTEMPTED under a comment promising which ones MOVED. The
                // counts in that record are scrupulous about the difference -
                // moved, attempted, partly, blocked and unverified are five
                // fields precisely because "an audit that says moved 5 when 5
                // did not budge is worse than no audit" - and the id list
                // then threw the same distinction away, in the one record
                // that exists to answer "WHICH ducts did it move?".
                // FRAGMENT-ISSUES section 5b, row 12.
                if (askedForNothing) { moved++; verdicts.Moved.Add(id); continue; }
                if (now == null || !before.TryGetValue(id, out was))
                {
                    unverified++; verdicts.Unverified.Add(id); continue;
                }

                if (now.DistanceTo(was) < tolerance) { blocked++; verdicts.Blocked.Add(id); }
                else if (now.DistanceTo(was + asked) > tolerance) { partly++; verdicts.Partly.Add(id); }
                else { moved++; verdicts.Moved.Add(id); }
            }
        }

        /// <summary>
        /// Redraw, so the user actually SEES what just happened.
        ///
        /// It is cosmetic, and it is in its own try/catch for a reason that is
        /// not cosmetic at all: this runs AFTER the change has been committed.
        /// If a refresh threw - an active view invalidated mid-operation, say -
        /// and that exception reached the outer catch, Heron would report an
        /// already-committed move as a failure and then try to roll back a
        /// group it can no longer roll back. The user would be told nothing
        /// happened, while their ducts had in fact moved.
        ///
        /// Also a shipped bug in real Revit tooling rather than a hypothetical,
        /// and the same lesson as SafeRollBack from the other direction:
        /// cleanup and cosmetics must never be able to change what gets
        /// reported about the real work. Neither of them IS the work.
        /// </summary>
        private static void TryRefresh(UIApplication app)
        {
            try
            {
                var uiDoc = app == null ? null : app.ActiveUIDocument;
                if (uiDoc != null) uiDoc.RefreshActiveView();
            }
            catch
            {
                // Never turn a committed success into a reported failure.
            }
        }

        /// <summary>
        /// The UniqueIds of these elements, comma separated, for the audit log.
        ///
        /// Every id, not a sample. A truncated list answers "roughly what did
        /// Heron touch?", which is not a question anybody asks - they ask
        /// whether ONE specific duct was moved, and a sample cannot answer
        /// that. Several hundred ids is a few kilobytes in an append-only file;
        /// the alternative is a record that cannot settle an argument.
        ///
        /// Never throws. An audit failure must not take down the operation
        /// being audited, and this runs after a change has already committed.
        /// </summary>
        private static string UniqueIds(Document doc, IList<ElementId> ids)
        {
            if (ids == null || ids.Count == 0) return null;

            try
            {
                var parts = new List<string>(ids.Count);
                foreach (var id in ids)
                {
                    var element = doc.GetElement(id);
                    if (element != null) parts.Add(element.UniqueId);
                }
                return parts.Count == 0 ? null : string.Join(",", parts.ToArray());
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Permission and emergency stop, in that order.</summary>
        private static string Refuse(HeronRisk risk)
        {
            if (HeronStop.IsStopped) return Json.Error("stopped", HeronStop.Message);

            var why = HeronPermissions.Explain(risk);
            if (why != null) return Json.Error("write_disabled", why);

            return null;
        }

        /// <summary>
        /// The distance, as a string, parsed invariantly.
        ///
        /// It crosses the wire as a string rather than a JSON number for one
        /// reason: Heron's own JSON reader can read strings and nothing else,
        /// and this code cannot be compiled on the machine it was written on.
        /// Widening a parser that IS proven, without being able to build it,
        /// to serve code that is NOT proven, is the wrong trade. The Python
        /// side has already validated the number; this re-validates it because
        /// the wire is not a place to extend trust.
        /// </summary>
        private static string ReadDistance(string text, out double millimetres)
        {
            millimetres = 0;

            if (string.IsNullOrEmpty(text))
            {
                return Json.Error("no_distance", "No distance was given. Try '200 mm'.");
            }

            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture,
                                 out millimetres))
            {
                return Json.Error("bad_distance",
                    "'" + text + "' is not a distance Heron can read. Try a number of " +
                    "millimetres, like 200.");
            }

            if (!HeronUnits.IsUsableMillimetres(millimetres))
            {
                return Json.Error("bad_distance",
                    "'" + text + "' is not a distance Heron will act on.");
            }

            if (Math.Abs(millimetres) < 0.001)
            {
                return Json.Error("zero_distance",
                    "Moving something by zero would change nothing. Say how far to move it.");
            }

            return null;
        }

        /// <summary>
        /// The file a model was opened from - "" for one never saved. Read
        /// defensively: it is wording and a comparison, and must not throw
        /// inside a refusal that exists to keep the modeller safe.
        /// </summary>
        private static string PathOf(Document doc)
        {
            try { return doc == null ? "" : (doc.PathName ?? ""); }
            catch (Exception) { return ""; }
        }

        /// <summary>
        /// Two paths name one file. Ignoring case, because Windows does; an
        /// unsaved model ("") matches only another unsaved one, so a first
        /// save inside the preview window is asked again, never followed.
        /// </summary>
        private static bool SamePath(string a, string b)
        {
            return string.Equals(a ?? "", b ?? "", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// A file in words a modeller recognises: its path, or that it was
        /// never saved.
        /// </summary>
        private static string FileWords(string path)
        {
            return string.IsNullOrEmpty(path) ? "(not saved yet)" : path;
        }

        /// <summary>
        /// A model's title, with its file beside it when the other model in
        /// the same sentence has the same title - two copies of one file
        /// usually do, and "A, but A is in front" names neither.
        /// </summary>
        private static string Named(string title, string path, string otherTitle)
        {
            if (!string.Equals(title, otherTitle, StringComparison.OrdinalIgnoreCase)) return title;
            return title + " (" + FileWords(path) + ")";
        }

        /// <summary>
        /// A document's identity, stable across saves and window switches.
        ///
        /// The identity is the UniqueId of the document's own Project
        /// Information element. It survives being saved, renamed and moved.
        /// This said it is created with the document and is different for
        /// every open model. NEITHER IS TRUE: a new project inherits the
        /// element from its template, so every model made from one template
        /// reports the same id (NEEDS-CHECKING E12, FRAGMENT-ISSUES 5b-324).
        /// Between two such models the element-id re-count in Apply is what
        /// refuses an approval carried from one into the other. Not changed
        /// here: the knowledge stores moved to RevitOperations.CreationGuid
        /// (D-113), and moving this key too is a write-path change owed its
        /// own proof in Revit.
        ///
        /// It is NOT Document.CreationGUID, and that is deliberate.
        /// CreationGUID reads like the obvious answer and does not exist in
        /// Revit 2020 - checked against the shipped RevitAPI.dll for both
        /// releases, not from memory. Using it compiled on 2024 and failed
        /// on 2020, which is D-05 and docs/16 exactly: the runtime table is
        /// never extrapolated, and a member that arrived mid-range is a
        /// version boundary whether or not anybody noticed it.
        ///
        /// A #if could have papered over it. This does not need one - the
        /// same expression is correct on every release from 2020 to 2027 -
        /// and that is worth more than the branch it avoids, for the same
        /// reason D-20 prefers arithmetic to UnitUtils: there is nothing
        /// here for Autodesk to move underneath it.
        ///
        /// Title and path are carried too, so that a mismatch can be
        /// EXPLAINED to the user in words they recognise - a bare identity
        /// comparison can refuse correctly and still leave the user with no
        /// idea which two models it is talking about.
        /// </summary>
        private static string DocumentKey(Document doc)
        {
            var info = doc.ProjectInformation;

            // IDENTITY ALONE, BECAUSE THAT IS WHAT IDENTITY IS FOR. This used
            // to append the path and the title, which took back the one
            // property the docstring above claims: a Save As inside the
            // two-minute preview window changed the key, IsStillOpen then
            // found no match, and the user was told their model "has been
            // closed since that preview" while it sat open in front of them
            // under a new name. The title and the path are carried on the
            // Preview separately, for the wording, so nothing is lost here.
            // FRAGMENT-ISSUES section 5b, row 13.
            //
            // AND THE MODEL'S OWN CreationGUID BESIDE IT, since 2026-11-20.
            // The Project Information id is the TEMPLATE's: every project made
            // from one template shares it, so a click into another such model
            // before saying yes was refused by the element re-count with words
            // about the model changing, never as document_not_in_front, naming
            // neither model (FRAGMENT-ISSUES 5b row 1060, measured in Revit
            // 2024). CreationGUID tells template-born projects apart and
            // follows a model through Save As - so row 13's case still holds -
            // D-113 chose it for the knowledge stores for the same reasons.
            // Read by RevitOperations.CreationGuid: null on 2020 to 2023,
            // which have none, and the key is then what it always was. TWO
            // COPIES OF ONE FILE carry one CreationGUID and are still not told
            // apart here; ExecuteMove compares their PATHS beside this key
            // (the owner's answer, 2026-12-03), so a Save As still keeps it.
            if (info != null)
            {
                string creation = null;
                try { creation = RevitOperations.CreationGuid(doc); }
                catch (Exception) { creation = null; }
                return creation == null ? info.UniqueId : info.UniqueId + "|" + creation;
            }

            // ProjectInformation is present in every project document. A
            // family document has none, and Heron does not write to those -
            // but falling back to the path is cheaper than a null reference
            // inside a refusal that exists to keep the user safe. The path is
            // all there is here, so this one key IS location, and two unsaved
            // family documents can collide. Said out loud rather than hidden:
            // it is the branch Heron never takes.
            return "no-project-info|" + (doc.PathName ?? "") + "|" + doc.Title;
        }

        /// <summary>
        /// The document to act on, resolved fresh - never cached (docs/03 §4).
        /// </summary>
        private static string PinnedDocument(UIApplication app, out Document doc)
        {
            doc = null;
            var uiDoc = app == null ? null : app.ActiveUIDocument;
            if (uiDoc == null || uiDoc.Document == null)
            {
                return Json.Error("no_document",
                    "No model is open in Revit. Open one and ask again.");
            }

            doc = uiDoc.Document;

            if (doc.IsReadOnly)
            {
                return Json.Error("read_only",
                    doc.Title + " is open read-only, so nothing in it can be changed.");
            }

            return null;
        }

        /// <summary>
        /// Splits a category into what can move and what cannot, WITHOUT
        /// changing anything.
        ///
        /// The reasons an element is left alone are the ones the user will
        /// meet in real work, checked cheapest first:
        ///
        ///   PINNED       somebody pinned it on purpose. Moving a pinned
        ///                element either fails or silently defeats the pin,
        ///                and both are worse than reporting it.
        ///   OWNED BY
        ///   SOMEONE ELSE on a workshared model, another person holds it.
        ///                Revit would refuse mid-transaction and take the
        ///                whole operation down with it.
        ///   CHANGED IN
        ///   CENTRAL      on a workshared model, somebody changed it and
        ///                synchronised, and this copy has not reloaded since.
        ///                Revit's own word for it is that "a reload latest will
        ///                be required before it can be modified in the current
        ///                model" - so it is the same refusal as ownership,
        ///                arriving by a different route. Added 2026-09-23,
        ///                earlier-brain plan package C3.
        ///   DELETED IN
        ///   CENTRAL      somebody deleted it and synchronised. Moving it here
        ///                moves something the next reload takes away.
        ///
        /// NotYetInCentral is NOT skipped, and that is deliberate: it is an
        /// element made in this copy and not yet synchronised - the ducts the
        /// user drew five minutes ago - and they are theirs to move.
        ///
        /// OWNERSHIP IS ASKED FIRST, so an element somebody else holds keeps
        /// the reason it has always been reported under; the central status is
        /// only asked of what nobody else owns.
        ///
        /// BOTH ARE ANSWERED FROM WHAT THIS COPY ALREADY KNOWS. Revit's
        /// documentation of GetModelUpdatesStatus and GetCheckoutStatus says
        /// each "returns a locally cached value which may not be up to date",
        /// is fit for "reporting to an interactive user", and "cannot be
        /// considered a reliable indication of whether the element can be
        /// immediately edited" - and "may not be dependable in the middle of a
        /// local transaction", which is why this runs before the
        /// TransactionGroup opens and never inside it. By that documentation
        /// neither contacts the central server - NEEDS-CHECKING E24 times it
        /// on a real central rather than taking the sentence on trust - and
        /// neither is the last word: a change synchronised a minute ago can
        /// still read as current here. The last word is
        /// Revit's at commit, where CollectWarnings rolls the whole move back
        /// rather than let it half-happen. What this buys is the common case
        /// named in the preview instead of a failed move.
        ///
        /// Finding them BEFORE the transaction is what lets the preview say
        /// "12 are owned by another user and will be skipped" - which is the
        /// sentence the build order asks for, and it can only be honest if
        /// the check happens here rather than as an error later.
        /// </summary>
        private static void Partition(Document doc, ICollection<ElementId> found,
                                      out List<ElementId> movable, out Skips skipped)
        {
            movable = new List<ElementId>();
            skipped = new Skips();

            var workshared = doc.IsWorkshared;

            // WHICH ONES IT IS GIVEN is MoveScope.Pool's: the selection, the
            // active view or the whole model - D-228, row 5b-666. Until then
            // this collected the whole document here, whatever was selected.

            foreach (var id in found)
            {
                var element = doc.GetElement(id);
                if (element == null) continue;

                if (element.Pinned)
                {
                    skipped.Pinned.Add(id);
                    continue;
                }

                if (workshared)
                {
                    var status = WorksharingUtils.GetCheckoutStatus(doc, id);
                    if (status == CheckoutStatus.OwnedByOtherUser)
                    {
                        skipped.Owned.Add(id);
                        continue;
                    }

                    var central = WorksharingUtils.GetModelUpdatesStatus(doc, id);
                    if (central == ModelUpdatesStatus.UpdatedInCentral)
                    {
                        skipped.ChangedInCentral.Add(id);
                        continue;
                    }
                    if (central == ModelUpdatesStatus.DeletedInCentral)
                    {
                        skipped.DeletedInCentral.Add(id);
                        continue;
                    }
                }

                movable.Add(id);
            }
        }

        private static bool IsTrue(string text)
        {
            var word = (text ?? "").Trim();
            return string.Equals(word, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(word, "yes", StringComparison.OrdinalIgnoreCase)
                || word == "1";
        }

        /// <summary>
        /// WHICH ELEMENTS A MOVE TAKES - D-228, the owner's answer on issue
        /// #910, 2026-12-03 (row 5b-666). Until then "move the ducts up 200 mm"
        /// took every unpinned duct in the whole model, whatever was selected:
        /// measured 2026-10-17, 724 ducts in Autodesk's MEP sample.
        ///
        ///   wholeModel  only when the modeller said "all ducts in the model"
        ///               - the chat sends it, never assumes it
        ///   selection   anything selected in the model in front: only the
        ///               selected elements of the category. A selection with
        ///               none of them is refused, never widened to the view
        ///   active view nothing selected: the category's elements the active
        ///               view lists. A view that cannot list elements - a
        ///               schedule, a template - is refused
        ///
        /// Heron's own rule for "these", the selection else the active view
        /// (the server's instructions), now held by the move itself.
        /// </summary>
        private static string ScopeOf(UIApplication app, Document doc, BuiltInCategory builtIn,
                                      string category, bool wholeModel, out MoveScope scope)
        {
            scope = null;
            if (wholeModel)
            {
                scope = new MoveScope(MoveScope.Model);
                return null;
            }

            UIDocument front = null;
            try { front = app == null ? null : app.ActiveUIDocument; }
            catch (Exception) { front = null; }

            ICollection<ElementId> selected = null;
            if (front != null && front.Document != null && front.Document.Equals(doc))
            {
                try { selected = front.Selection.GetElementIds(); }
                catch (Exception) { selected = null; }
            }

            if (selected != null && selected.Count > 0)
            {
                var wanted = new ElementId(builtIn);
                var picked = new List<ElementId>();
                foreach (var id in selected)
                {
                    var element = doc.GetElement(id);
                    if (element == null || element is ElementType || element.Category == null) continue;
                    if (element.Category.Id.Equals(wanted)) picked.Add(id);
                }

                if (picked.Count == 0)
                {
                    return Json.Error("nothing_selected_to_move",
                        selected.Count.ToString("N0", CultureInfo.InvariantCulture) + " element(s) are selected in " +
                        doc.Title + ", and none of them is " + category + ". A move takes the selection " +
                        "when there is one: select the " + category + " to move, or clear the selection " +
                        "to move the " + category + " in the active view. Nothing was changed.");
                }

                scope = new MoveScope(MoveScope.Selection) { Picked = picked };
                return null;
            }

            // NOTHING OF THIS MODEL IS SELECTED - which is not yet "nothing is
            // selected": GetElementIds leaves out what is picked inside a link
            // (row 5b-2613). That is refused, never answered with the view.
            var notAsked = false;
            if (selected != null)
            {
                var inLinks = RevitFragment.PickedInLinks(front, doc, out notAsked);
                var linked = HeronBindingNote.MoveOfLinked(inLinks, category, doc.Title);
                if (linked != null) return Json.Error("nothing_selected_to_move", linked);
            }

            View view = null;
            try { view = doc.ActiveView; }
            catch (Exception) { view = null; }
            if (view == null || view.IsTemplate)
            {
                return Json.Error("no_view_to_move_in",
                    "Nothing is selected and there is no active view in " + doc.Title + " to take the " +
                    category + " from. Select the " + category + " to move, or open a view that shows " +
                    "them. Nothing was changed.");
            }

            scope = new MoveScope(MoveScope.View) { ViewId = view.Id, ViewName = view.Name, LinksNotAsked = notAsked };
            return null;
        }

        /// <summary>
        /// What a move takes, kept on the preview so the count before the
        /// write is taken again the same way (Golden Rule 21).
        /// </summary>
        private sealed class MoveScope
        {
            public const string Selection = "selection";
            public const string View = "view";
            public const string Model = "model";

            public MoveScope(string kind)
            {
                Kind = kind;
            }

            public string Kind { get; private set; }
            public List<ElementId> Picked;
            public ElementId ViewId;
            public string ViewName;
            public bool LinksNotAsked;

            /// <summary>The preview's first words: which ones, and how many.</summary>
            public string Says(int count, string category)
            {
                var n = count.ToString("N0", CultureInfo.InvariantCulture);
                if (Kind == Selection) return n + " selected " + category;
                if (Kind == View)
                    return n + " " + category + " in view " + ViewName
                         + (LinksNotAsked ? HeronBindingNote.MoveMayMissLinked : "");
                return n + " " + category + " in the whole model";
            }

            /// <summary>"selected", "in view X", "in the whole model" - for a refusal.</summary>
            public string Where(string category)
            {
                if (Kind == Selection) return "selected";
                if (Kind == View) return "in view " + ViewName;
                return "in the whole model";
            }

            /// <summary>
            /// The category's elements this scope holds now. Null, with
            /// `found` set, or a refusal: a view gone, or one Revit will not
            /// list. The selection's own elements are asked again by id, so
            /// one deleted since the preview is missing and the re-count
            /// refuses.
            /// </summary>
            public string Pool(Document doc, BuiltInCategory builtIn, out ICollection<ElementId> found)
            {
                found = null;
                if (Kind == Selection)
                {
                    var still = new List<ElementId>();
                    foreach (var id in Picked ?? new List<ElementId>())
                    {
                        if (doc.GetElement(id) != null) still.Add(id);
                    }
                    found = still;
                    return null;
                }

                if (Kind == View)
                {
                    try
                    {
                        found = new FilteredElementCollector(doc, ViewId)
                            .OfCategory(builtIn)
                            .WhereElementIsNotElementType()
                            .ToElementIds();
                        return null;
                    }
                    catch (Exception)
                    {
                        return Json.Error("no_view_to_move_in",
                            "The view \"" + ViewName + "\" cannot list elements - a schedule, a sheet " +
                            "list or a view that has been closed or deleted. Select what to move, or open " +
                            "a plan, section or 3D view, and ask again. Nothing was changed.");
                    }
                }

                found = new FilteredElementCollector(doc)
                    .OfCategory(builtIn)
                    .WhereElementIsNotElementType()
                    .ToElementIds();
                return null;
            }
        }

        /// <summary>
        /// What Partition left alone, kept apart BY REASON, because each asks
        /// something different of the user: unpin it, ask its owner, or
        /// Reload Latest. One count with one blended reason - "pinned or owned
        /// by someone else", which is what this said until 2026-09-23 - sends
        /// them looking in the wrong place for every element that is neither.
        /// </summary>
        private sealed class Skips
        {
            public readonly List<ElementId> Pinned = new List<ElementId>();
            public readonly List<ElementId> Owned = new List<ElementId>();
            public readonly List<ElementId> ChangedInCentral = new List<ElementId>();
            public readonly List<ElementId> DeletedInCentral = new List<ElementId>();

            public int Count
            {
                get
                {
                    return Pinned.Count + Owned.Count + ChangedInCentral.Count +
                           DeletedInCentral.Count;
                }
            }

            /// <summary>Every skipped element, whatever the reason - for the audit.</summary>
            public List<ElementId> All()
            {
                var all = new List<ElementId>(Count);
                all.AddRange(Pinned);
                all.AddRange(Owned);
                all.AddRange(ChangedInCentral);
                all.AddRange(DeletedInCentral);
                return all;
            }

            /// <summary>
            /// The reasons as the user reads them, only the ones that happened,
            /// or null when nothing was skipped.
            /// </summary>
            public string Why()
            {
                var parts = new List<string>(4);
                if (Pinned.Count > 0) parts.Add(Number(Pinned.Count) + " pinned");
                if (Owned.Count > 0) parts.Add(Number(Owned.Count) + " owned by someone else");
                if (ChangedInCentral.Count > 0)
                {
                    parts.Add(Number(ChangedInCentral.Count) +
                              " changed in central since this model last reloaded (Reload " +
                              "Latest, then ask again, to include " +
                              (ChangedInCentral.Count == 1 ? "it" : "them") + ")");
                }
                if (DeletedInCentral.Count > 0)
                    parts.Add(Number(DeletedInCentral.Count) + " deleted in central");

                if (parts.Count == 0) return null;
                if (parts.Count == 1) return parts[0];
                return string.Join(", ", parts.GetRange(0, parts.Count - 1).ToArray()) +
                       " and " + parts[parts.Count - 1];
            }

            private static string Number(int count)
            {
                return count.ToString("N0", CultureInfo.InvariantCulture);
            }
        }

        private static string Describe(int movable, Skips skipped, string category)
        {
            return movable.ToString("N0", CultureInfo.InvariantCulture) + " " + category + Skipping(skipped);
        }

        /// <summary>", skipping 3: 2 pinned, ..." - or nothing when none is skipped.</summary>
        private static string Skipping(Skips skipped)
        {
            if (skipped.Count == 0) return "";
            return ", skipping " + skipped.Count.ToString("N0", CultureInfo.InvariantCulture) +
                   ": " + skipped.Why();
        }

        /// <summary>
        /// Revit Warning Agent. Warnings are swallowed so the operation does
        /// not stop on a dialog nobody is there to click - but they are
        /// COUNTED, and the count is reported and audited.
        ///
        /// Errors are different and are never swallowed: an error means Revit
        /// could not do what was asked, and continuing past one produces a
        /// model that is subtly wrong rather than obviously unchanged. Those
        /// roll the whole thing back.
        ///
        /// AND SO IS ANYTHING ABOVE AN ERROR, WHICH THIS USED TO MISS. The
        /// test was `== FailureSeverity.Error`, and `FailureSeverity` has a
        /// fourth member above it: read out of the shipped `RevitAPI.dll` by
        /// reflection rather than from memory, it is
        /// `None=0, Warning=1, Error=2, DocumentCorruption=3` - the same on
        /// Revit 2020 and Revit 2024. So `DocumentCorruption` matched neither
        /// branch, was not rolled back, was not counted, and fell through to
        /// Continue - leaving `warnings: 0` in the reply and in the audit while
        /// Revit was reporting the worst thing it can report. The comparison is
        /// `>=` so that a severity added above these is caught by arriving
        /// rather than by somebody remembering to add a branch for it.
        /// FRAGMENT-ISSUES section 5b, row 10.
        /// </summary>
        private sealed class CollectWarnings : IFailuresPreprocessor
        {
            public int Count;

            /// <summary>
            /// WHAT REVIT REFUSED, IN ITS OWN WORDS - every failure of Error
            /// severity or above in the batch that rolled the move back, with
            /// the number of elements each names. Kept by HeronFailureNote, the
            /// fragment path's own record, so the move quotes Revit in the same
            /// shape (FRAGMENT-ISSUES 5b row 1062). The JUDGING stays this
            /// class's: the note only records.
            /// </summary>
            public readonly HeronFailureNote Said = new HeronFailureNote();

            public FailureProcessingResult PreprocessFailures(FailuresAccessor accessor)
            {
                var messages = accessor.GetFailureMessages();

                List<HeronFailureNote.Posted> refusing = null;
                foreach (var message in messages)
                {
                    if (message.GetSeverity() >= FailureSeverity.Error)
                    {
                        if (refusing == null) refusing = new List<HeronFailureNote.Posted>();
                        refusing.Add(Read(message));
                    }
                }

                if (refusing != null)
                {
                    // Every entry is above a warning, so the note records each
                    // one as refused. Its answer is the same as this class's.
                    Said.RollsBack(null, refusing, (int)FailureSeverity.Warning);
                    return FailureProcessingResult.ProceedWithRollBack;
                }

                foreach (var message in messages)
                {
                    if (message.GetSeverity() == FailureSeverity.Warning)
                    {
                        Count++;
                        accessor.DeleteWarning(message);
                    }
                }

                return FailureProcessingResult.Continue;
            }

            /// <summary>
            /// One refusing message, as words and an element count. Only
            /// description: the severity was already judged above, so a message
            /// whose words cannot be read still rolls the move back. Bare
            /// catches, the guarded-read idiom RevitFragment's own reader uses.
            /// </summary>
            private static HeronFailureNote.Posted Read(FailureMessageAccessor message)
            {
                string text = null;
                try { text = message.GetDescriptionText(); }
                catch { }

                var elements = 0;
                try
                {
                    var ids = message.GetFailingElementIds();
                    elements = ids == null ? 0 : ids.Count;
                }
                catch { }

                return new HeronFailureNote.Posted((int)FailureSeverity.Error, text, elements);
            }
        }
    }
}
