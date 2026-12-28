// Heron-Agent:  HERON-REVIT-CMP-021
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Autodesk.Revit.DB;

using Heron.Core;
using Autodesk.Revit.UI;
using Heron.Bridge;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Runs a fragment's C# against the open model - D-28's in-process Roslyn
    /// executor, and the thing 343 DRAFT fragments have been waiting for.
    ///
    /// TWO PATHS THROUGH ONE METHOD, and only one of them can write.
    ///
    ///   run_fragment_read   opens NO transaction, and Revit refuses a model
    ///                       change made outside one - NOT ALWAYS COMPLETELY.
    ///                       Row 5b-350 is a read run of place-nested-family
    ///                       (PLACE_FAMILY_INSTANCES in a family since
    ///                       2026-11-01, when it was merged there)
    ///                       that reported Revit's refusal and still left a
    ///                       real instance in the family, twice; why is not
    ///                       established (NEEDS-CHECKING CP1). So Revit's
    ///                       refusal is the first guard and not the only one:
    ///                       every read run is MEASURED before and after, and
    ///                       one that moved the model is answered
    ///                       read_changed_model, never as a read - see
    ///                       ReadFootprint.
    ///   run_fragment_write  opens ONE TransactionGroup, so the whole job is
    ///                       one undo, and inside it one Transaction for each
    ///                       setup step that writes and one for the fragment.
    ///
    /// THIS PARAGRAPH SAID THE WHOLE FILE WAS READ ONLY until 2026-09-23 -
    /// "Nothing here opens a transaction", and a write path that "belongs in
    /// its own file beside RevitWrite.cs" - for as long as the write path had
    /// been built into Run below. A reviewer trusting the summary would not
    /// have looked for the transactions, and they were the half with no
    /// failure handling.
    ///
    /// EVERY TRANSACTION THE WRITE PATH OPENS ANSWERS REVIT'S FAILURES ITSELF,
    /// from 2026-09-23 - see Discipline. A warning is dismissed and reported;
    /// anything else rolls the whole job back, quoted in Revit's words; and
    /// Revit's own resolution, which for an error can be to DELETE the
    /// elements it names, is never applied. RevitWrite, the move path, has had
    /// that discipline from the start and this path had none. The rule itself
    /// is in HeronFailureNote, proved without Revit by
    /// tests/Heron.FailureNote.TestHost.
    ///
    /// WHAT A FRAGMENT FINDS IN SCOPE IS HeronFragmentGlobals, and it is a
    /// public TOP-LEVEL type for a reason found by running this rather than by
    /// reading it: a script compiles into its OWN assembly, so a globals type
    /// nested inside this internal class was unreachable and every fragment
    /// failed on the line naming `doc`. Read that file before moving it back.
    ///
    /// THE IMPORTS ARE A CONTRACT WITH tools/check-fragments-compile.py.
    /// That gate compiles every fragment against a fixed set of namespaces and
    /// says so in its own comment: a namespace declared there and not here
    /// compiles green and fails at the PC. HeronFragmentImports holds the one
    /// list and tests/test_fragment_imports.py proves the two agree.
    /// </summary>
    internal static partial class RevitFragment
    {
        /// <summary>
        /// Compiled scripts, keyed by the source itself.
        ///
        /// Compiling is the slow half by a wide margin, and proving a fragment
        /// means running it more than once. Keyed by source rather than by
        /// name because an edited fragment with the same name is a different
        /// program, and serving the old one from a cache would be the worst
        /// kind of wrong answer: right yesterday.
        /// </summary>
        private static readonly Dictionary<string, object> Compiled =
            new Dictionary<string, object>(StringComparer.Ordinal);

        /// <summary>
        /// The same executor, optionally inside a transaction so a fragment at
        /// risk: MODIFY can run at all.
        ///
        /// WHY THIS IS ONE METHOD AND NOT TWO. Everything before the script
        /// runs - choosing the document, binding the contract, compiling - is
        /// identical, and 130 write fragments were unrunnable precisely because
        /// that work had no second entry point. Two copies of it would drift,
        /// and the half that drifts is the half nobody exercises.
        ///
        /// The write is gated before it reaches here: `run_fragment_write` is
        /// declared at Modify in the tool registry, and RevitOperations refuses
        /// on risk BEFORE routing. This method never decides its own risk -
        /// Golden Rule 19. `run_fragment_publish` and `run_fragment_admin`
        /// arrive here the same way, declared Publish and Admin (D-106): the
        /// run is identical and only the switch that let it through differs.
        ///
        /// `risk` IS THAT REGISTRY RISK, passed in rather than decided here,
        /// and it is used for one thing: asking the same switches AGAIN just
        /// before a group is kept (Article 13 - never cache a permission
        /// decision). The gate's answer is as old as the job by then.
        ///
        /// THE WHOLE JOB RUNS ON THE RUN CLOCK - D-129. Its time starts here,
        /// before the binding and the compile, because the dispatcher's wait
        /// started when Revit took the job, and both have to be counted from
        /// the same moment for the clock's answer to arrive first. See
        /// HeronRunClock.
        /// </summary>
        public static string Run(UIApplication app, string request, bool writing, HeronRisk risk)
        {
            // NOTHING FROM AN EARLIER RUN IS HANDED ON. The dispatcher takes
            // what the last write changed straight after this returns, and a
            // refusal or a read must not leave it the list a previous job made.
            Elements = null;

            // Nor whether an earlier job's code ran, or ran with no group - OutsideStood.
            CodeRan = false;
            RanWithNoGroup = false;

            // NOR WHAT A REQUEST WITH NO CONVERSATION CARRIED (D-141). Jobs
            // run one at a time on this thread, so any such chain is a
            // finished request's, and its chat ended with it.
            ForgetOneRequestChains();

            // A USING DECLARATION, so the clock ends with the method however it
            // returns, and this body stays where every reader of it - the
            // suites that read it as text included - expects to find it.
            using var runClock = HeronRunClock.Begin();

            var source = Json.ReadString(request, "source");
            var name = Json.ReadString(request, "name") ?? "(unnamed)";

            // ROW 5b-1110: ONE LOG LINE WHEN THE JOB ENDS, however it returns -
            // the compiled scripts Heron holds and Revit's committed memory,
            // before and after, so a long proving run shows what grows.
            using var memoryNote = new MemoryNote(name);

            if (string.IsNullOrEmpty(source))
            {
                return Json.Error("no_source",
                    "No fragment source was sent. This operation runs the C# it is given; " +
                    "it does not read the fragment library itself, which lives on the " +
                    "client's disk and not in Revit.");
            }

            // WHICH MODEL. Named, or the one in front.
            //
            // THE ACTIVE DOCUMENT IS A CHOICE, NOT A LIMIT. Revit is perfectly
            // able to read a document that is open and not in front - it is
            // how TRANSFER_VIEWS_BETWEEN_DOCUMENTS works, and it is what makes
            // "read that project, write into this one" possible at all.
            // Defaulting to the active one is only right when nobody said
            // otherwise, and the first proving run showed the cost of assuming
            // it: a run intended for one model came back reading another,
            // because that window was open but not ACTIVE.
            var wanted = Json.ReadString(request, "document");

            // AND ITS PATH, WHICH IS THE HALF THAT TELLS TWO OPEN MODELS APART
            // WHEN THEY SHARE A NAME. A title is a display name: two Revit
            // sessions really did have a document called Project1 open in each,
            // which is the case DocumentPin was written around. A saved model's
            // path is unique, so it is tried FIRST and the title is the
            // fallback an unsaved model deserves.
            //
            // Absent on every caller that does not send one - the proving
            // client, and any chat that has not pinned a model yet - so this
            // changes nothing for them.
            var wantedPath = Json.ReadString(request, "documentPath");

            // AND WHAT RULES A MODEL OUT (row 5b-2398). A path sent EMPTY says the
            // chat's model had no file, so a saved one of its title is not taken
            // for it; `creationGuid` is the model's own id, where Revit has one.
            // Both are HeronPicture's questions, as for every other request.
            var wantedId = Json.ReadString(request, "creationGuid");
            string notTaken = null;

            Document target = null;
            var openTitles = new List<string>();
            var titleMatches = 0;

            foreach (Document candidate in app.Application.Documents)
            {
                if (candidate == null) continue;

                // A LINKED document is skipped, and that is deliberate rather
                // than an oversight. Application.Documents contains the links
                // too, so on this very model six of them would appear here as
                // if they were projects to choose. A link is reached through
                // its RevitLinkInstance - SELECT_FROM_LINK - because two links
                // can share a title, and a link's geometry is in its own
                // coordinates until the instance transform is applied.
                if (candidate.IsLinked) continue;

                openTitles.Add(candidate.Title);

                // THE PATH DECIDES WHEN THERE IS ONE, and it decides alone: a
                // saved model's path is unique among what is open, so a match
                // here needs no tie-break and cannot be ambiguous.
                if (!string.IsNullOrEmpty(wantedPath))
                {
                    var here = "";
                    try { here = candidate.PathName; } catch { }
                    if (!string.IsNullOrEmpty(here)
                        && string.Equals(here, wantedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        if (HeronPicture.OtherModel(wantedId, RevitPinnedModel.IdOf(candidate)))
                            notTaken = HeronPicture.NotTaken(candidate.Title, true);
                        else
                            target = candidate;
                    }
                    continue;
                }

                if (!string.IsNullOrEmpty(wanted)
                    && string.Equals(candidate.Title, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    var id = RevitPinnedModel.IdOf(candidate);
                    if (HeronPicture.OtherModel(wantedId, id))
                    {
                        notTaken = HeronPicture.NotTaken(candidate.Title, true);
                        continue;
                    }
                    titleMatches++;
                    if (HeronPicture.HasAFileNow(wantedPath, wantedId, RevitPinnedModel.PathOf(candidate), id))
                    {
                        notTaken = HeronPicture.NotTaken(candidate.Title, false);
                        continue;
                    }
                    target = candidate;
                }
            }

            // TWO OPEN MODELS WITH THE SAME NAME IS A REFUSAL, NOT A TIE-BREAK.
            //
            // The loop above used to let the LAST match win, silently. That is
            // the worst available answer on a path that is about to commit a
            // transaction: it is indistinguishable from a correct one, and
            // which document it picks depends on the order Revit happens to
            // hand its documents back. Two models called Project1 is the exact
            // case DocumentPin was written around, so it is not hypothetical.
            if (titleMatches > 1)
            {
                return Json.Error("ambiguous_document",
                    titleMatches + " open models are called \"" + wanted + "\", so naming one "
                    + "cannot say which was meant and NOTHING has been run. Close the one you "
                    + "do not want, or save them so they can be told apart by their file paths.");
            }

            if (target == null
                && (!string.IsNullOrEmpty(wanted) || !string.IsNullOrEmpty(wantedPath)))
            {
                if (notTaken != null)
                {
                    return Json.Error("no_such_document",
                        notTaken + ". NOTHING has been run. If it is the model you mean, bring it to "
                        + "the front and say 'use this model'.");
                }

                // Say which one was looked for. When a path was sent, the path
                // is what failed to match - naming the title instead would send
                // a reader looking at a model that IS open under that name.
                var looked = string.IsNullOrEmpty(wantedPath)
                    ? "No open model called \"" + wanted + "\""
                    : "No open model saved at \"" + wantedPath + "\"";
                return Json.Error("no_such_document",
                    looked + ". Open: "
                    + (openTitles.Count == 0 ? "(none)" : string.Join(", ", openTitles))
                    + ". A model that is not open cannot be read, and Heron will not open one - "
                    + "opening a project is a decision with a lock and a load time behind it.");
            }

            UIDocument uidoc = null;

            if (target == null)
            {
                uidoc = app.ActiveUIDocument;
                if (uidoc == null || uidoc.Document == null)
                {
                    return Json.Error("no_document",
                        "No model is open in Revit, so there is nothing for a fragment to read.");
                }
                target = uidoc.Document;
            }
            else
            {
                // A UIDocument for a document that is open but not in front.
                // It is built rather than left null so that a fragment needing
                // `uidoc` still composes - but see the note below: what it
                // reports is about the SCREEN, and the screen is showing
                // something else.
                try { uidoc = new UIDocument(target); } catch { uidoc = null; }
            }

            // THE RUN GUARD LEARNS WHICH MODEL THIS IS, so a change the job
            // makes HERE is never mistaken for a change to another open model
            // - which the guard refuses, because no rollback of Heron's
            // reaches it. Armed, it assumes the model in front, and a
            // document named by the caller need not be that one.
            HeronRunGuard.Target(target);

            // AND THE JOB'S OWN CODE, every piece of it that will run - the
            // fragment and each setup step - before any of it does. Revit
            // 2024.3 raised DocumentCreated for EditFamily as it does for
            // NewFamilyDocument, so the guard refused two PROVEN fragments'
            // families as new files (FRAGMENT-ISSUES 5b-1091). What the code
            // calls is what tells the two apart; see HeronRunPolicy.Reads.
            HeronRunGuard.Code(source);
            var presses = HeronRunGuard.PressesHeron(name, source);
            if (presses != null) return presses;
            var stepsToRead = Json.ReadObjectArray(request, "setup");
            if (stepsToRead != null)
            {
                foreach (var stepToRead in stepsToRead)
                {
                    string stepCode;
                    if (!stepToRead.TryGetValue("source", out stepCode)) continue;
                    HeronRunGuard.Code(stepCode);

                    string stepIs;
                    if (!stepToRead.TryGetValue("name", out stepIs)) stepIs = "setup";
                    presses = HeronRunGuard.PressesHeron(stepIs, stepCode);
                    if (presses != null) return presses;
                }
            }

            // WHICH MODEL THE CHAT THINKS IT IS IN, CHECKED BEFORE ANYTHING
            // RUNS. Golden Rule 20, enforced on the only side that can still
            // stop.
            //
            // The server compared its pin against the REPLY, and on this path
            // the reply is built after group.Assimilate() has COMMITTED. So a
            // user who switched model between two messages had the change
            // applied to the model in front and was then told "Nothing has
            // been sent to Revit" - a sentence that was false about work
            // already sitting in their undo stack. A refusal that arrives
            // after the act is a description, not a guard. It is the same
            // defect fixed for SelectByCategory on 2026-09-11; this path never
            // had the guard at all. Found by a review 2026-09-15.
            //
            // HERE, AND NOT LOWER. Above the contract binding and the compile
            // because those read the model and cost seconds, and above the
            // TransactionGroup because below it there is nothing left to
            // refuse - only something to undo.
            //
            // ON THE READ PATH TOO, because it is one method and a read of the
            // wrong model is the answer SelectByCategory was fixed for. The
            // proving client sends no key and is pointed at a model
            // deliberately, so nothing there changes.
            //
            // `expectProject` is the caller's pinned project key, or empty
            // when the chat has not pinned one yet. Empty means "do not
            // check": a first request has nothing to compare against, and
            // refusing it would make the pin unobtainable.
            var expectProject = Json.ReadString(request, "expectProject");
            if (!string.IsNullOrEmpty(expectProject))
            {
                var title = "";
                try { title = target.Title; } catch { }
                if (string.IsNullOrEmpty(title)) title = "(unnamed)";

                // Said once so the two refusals below cannot drift apart, and
                // said in the past tense it has earned: this returns above the
                // TransactionGroup, so it is a fact rather than a hope.
                var nothing = writing ? "NOTHING was written." : "NOTHING was read.";

                var here = RevitOperations.ProjectKey(target);

                // NULL IS A FAILED CHECK, NOT A SKIPPED ONE.
                //
                // A family document has no Project Information and therefore
                // no project key. `here != expectProject` would already refuse
                // it, and it is still spelt out: the two cases deserve
                // different sentences, and a refusal that depends on null
                // falling through a string comparison reads like an accident
                // that a later edit could "tidy" into letting null pass.
                //
                // WHY IT REFUSES, ON A WRITE. The chat pinned a project. A
                // family editor BECOMES the active document the moment it is
                // opened, so this is the ordinary way a write lands somewhere
                // nobody pointed at. An unidentifiable target cannot be shown
                // to be the pinned one, and "cannot prove it is the right
                // model" is the same answer as "is the wrong model" when the
                // next thing this method does is commit a transaction.
                //
                // It costs a chat pinned to a project the ability to write
                // into a family without repinning. That is the price, it is
                // paid in a visible refusal that says what to do, and it buys
                // the guarantee that every write this path commits went into a
                // document the user named.
                if (string.IsNullOrEmpty(here))
                {
                    return Json.Error("wrong_document",
                        "This chat has been working on a project, and \"" + title
                        + "\" has no Project Information - a family, or something Heron "
                        + "cannot identify as the model this chat was pointed at. " + nothing
                        + " Open the project you meant, or say 'use this model' to move "
                        + "this chat onto this one deliberately.");
                }

                if (here != expectProject)
                {
                    // NOT "the one in front of Revit now", which is what the
                    // selection guard says. This path can be given a document
                    // BY NAME, so the model it chose need not be the one on
                    // screen, and naming the wrong one is how a correct
                    // refusal gets read as a bug.
                    return Json.Error("wrong_document",
                        "This chat has been working on another model, and the one this "
                        + "would have run in is \"" + title + "\". " + nothing
                        + " Say so explicitly if you meant to change model.");
                }
            }

            // "apply": "ask" - D-119. Run it once for real, show the modeller
            // what it did, and let THEM keep it or discard it in Revit. A
            // DRAFT fragment's one run on a live model, behind that prompt.
            //
            // ITS CONDITIONS ARE CHECKED HERE, for the reason the guard above
            // gives: above the binding and the compile, and above the
            // TransactionGroup, below which there is nothing left to refuse -
            // only something to undo.
            var asking = writing
                && string.Equals(Json.ReadString(request, "apply"), "ask",
                                 StringComparison.OrdinalIgnoreCase);
            if (asking)
            {
                var notAskable = AskRefusal(request, app, target);
                if (notAskable != null) return notAskable;
            }

            var globals = new HeronFragmentGlobals
            {
                doc = target,
                uidoc = uidoc,
                app = app.Application,
                __heron = new Dictionary<string, object>(StringComparer.Ordinal),
            };

            // WHAT THIS FRAGMENT SAYS IT NEEDS, sent with the source because
            // the contract lives in fragment.yaml on the client's disk and
            // Revit has never seen it - the same reason the source is sent
            // rather than a name.
            //
            // ABSENT IS NOT THE SAME AS EMPTY, and both are legal. A caller
            // that sends no `needs` at all gets the old behaviour: doc, uidoc
            // and app, and nothing else. A fragment that genuinely needs
            // nothing beyond those sends an empty list. Only the first is
            // ambiguous, and it is treated as "this caller has not been
            // updated" rather than as "this fragment needs nothing" - which
            // would turn every unbound need into a compile error blamed on
            // the fragment.
            var needs = Json.ReadObjectArray(request, "needs");

            // A FRAGMENT THAT HAS TO WORK IN ONE OF REVIT'S EDIT MODES - D-112.
            //
            // A stair is made only inside a StairsEditScope, and Revit refuses
            // to start one while a transaction is open: "not permitted to start
            // ... the document is currently modifiable". MEASURED 2026-10-03 on
            // Project2, Revit 2024, inside this method's own transaction. So a
            // fragment that declares the ambient `editScopeFailures` need runs
            // inside the GROUP with no transaction open, opens its own edit
            // scope and transactions, and hands every one of them this
            // method's failure discipline through that need - so Revit's words
            // still reach the verdict, and the group still makes the whole job
            // one undo (Golden Rule 16) that rolls back on a preview.
            var ownsTransactions = DeclaresNeed(needs, EditScopeNeed);

            // A FRAGMENT THAT MUST RUN WITH NO TRANSACTION OPEN AND OPENS NONE -
            // D-125. Revit changes no view inside a transaction (D-115), so
            // OPEN_VIEW has to run with none open; it declared D-112's switch
            // for that, and so was refused below on the read and show paths,
            // where no transaction is open anyway. This need says only "run
            // me with none open": on the write path it runs inside the group
            // as an edit-mode fragment does, and on the read and show paths
            // nothing changes, because nothing there is open to begin with.
            // It promises the fragment opens NONE of its own, so it grants
            // nothing those paths did not already allow.
            var wantsNoTransaction = DeclaresNeed(needs, NoTransactionNeed);

            // A JOB THAT WORKS ONLY OUTSIDE THE MODEL IT WAS AIMED AT - D-192.
            // Starting a new family, exporting a project's families to a folder:
            // neither changes the model the chat is pinned to, and Revit refuses
            // part of each while Heron's TransactionGroup is open there -
            // EditFamily outright (rows 21, 5b-1407 and 5b-1411), and a new
            // family's window while the model in front is modifiable
            // (CREATE_FAMILY_DOCUMENT's own note). Until 2026-11-20 every write
            // opened that group all the same, so a family started while a real
            // project was pinned opened a write in a model nobody chose for the
            // job (row 5b-1912). A card that declares this runs on the write
            // path with NO group open in its model - as an Admin or a Publish
            // job only, never as a change to the model - and is measured as a
            // read is: counted before and after, Revit's change events for that
            // model heard, and refused loudly if the model moved. It opens no
            // transaction of its own either: the source scan below holds it to
            // that, as it holds noTransactionOpen.
            var wantsNoGroup = DeclaresNeed(needs, NoGroupNeed);

            // A FRAGMENT THAT WAITS FOR THE MODELLER - Q-86, decided
            // 2026-11-15. Revit's own pick returns when the modeller clicks or
            // presses Esc, so the time it takes is theirs, not the fragment's.
            // A card that declares this need is run as the Keep or Discard box
            // is waited for: the run clock is held while its code runs and the
            // dispatcher waits revit.askTimeoutSeconds more (see the read path
            // below, and RevitDispatcher.AwaitingClick).
            //
            // HELD ONLY WHERE NOTHING IN THE MODEL CAN CHANGE. A held clock
            // does not stop a fragment that loops for ever - a stop asked over
            // the bridge still does - so a run that can change the model, which
            // has a group to keep or roll back, is refused before anything runs
            // and stays on the clock it always had.
            var waitsForPerson = DeclaresNeed(needs, WaitsForModellerNeed);
            if (waitsForPerson && writing)
            {
                return Json.Error("waits_on_change_path",
                    "'" + name + "' waits for you to click in Revit, and Heron waits for a "
                    + "person only on a run that changes nothing in the model - a read, or one "
                    + "that changes only what is on screen. Nothing was run. Ask for it with "
                    + "Changes off, through revit_show or revit_read.");
            }

            // NEVER ON THE READ PATH. That path's guarantee is that no
            // transaction is open, so Revit refuses a change - not always
            // completely (row 5b-350), which is why a read is also measured -
            // and a fragment that opens its own would walk straight through it.
            if (ownsTransactions && !writing)
            {
                // "OPENS ITS OWN TRANSACTIONS", NOT "WORKS IN AN EDIT MODE":
                // D-115 and D-125 gave editScopeFailures to any fragment Revit
                // refuses inside a transaction, whatever the reason, and
                // CREATE_ASSEMBLY declares it in no edit mode (5b row 1557).
                return Json.Error("needs_write_path",
                    "This fragment opens its own transactions inside Heron's, so it runs "
                    + "only as a change - never as a read, where nothing is allowed to open "
                    + "one. Nothing was run.");
            }

            // AND ONE THAT OPENS A TRANSACTION WITHOUT SAYING SO. The check
            // above trusts the declaration; a fragment that opens its own and
            // declares nothing - or declares noTransactionOpen, a promise to
            // open none - would start and commit one on the read or show path,
            // where none is open to stop it, or inside the write path's group
            // with no failure discipline handed to it. Read off the source as
            // code before anything runs - see HeronSourceScan for what it can
            // and cannot see.
            var opens = HeronSourceScan.OpensTransaction(source);
            if (opens != null && !ownsTransactions && (!writing || wantsNoTransaction || wantsNoGroup))
            {
                return Json.Error("opens_own_transaction",
                    "'" + name + "' opens a Revit " + opens + " of its own, and it runs where "
                    + "none may be opened - "
                    + (wantsNoTransaction
                        ? "it declares noTransactionOpen, a promise to open none (D-125). "
                        : wantsNoGroup
                        ? "it declares " + NoGroupNeed + ", a promise to change nothing in the "
                          + "model it is aimed at and open no transaction (D-192). "
                        : "a read, or a run that changes only what is on screen. ")
                    + "Nothing was run. A fragment that changes the model is declared MODIFY "
                    + "and runs through revit_change; one that must open its own transactions "
                    + "declares editScopeFailures (D-112).");
            }

            // AND ONLY WHERE IT CAN BE TRUE - D-192. A change to the model is one
            // named group, whatever else it does (Article 8), so a card sent as a
            // change is never run without one: only an Admin or a Publish job may
            // declare the need, and a card that also opens its own transactions
            // inside Heron's group (editScopeFailures) contradicts itself. Both
            // are a fault in the card, refused before anything runs. On the read
            // and show paths it changes nothing - no group is open there.
            if (wantsNoGroup && writing)
            {
                var op = Json.ReadString(request, "op");
                var outward = string.Equals(op, "run_fragment_admin", StringComparison.Ordinal)
                           || string.Equals(op, "run_fragment_publish", StringComparison.Ordinal);
                if (!outward || ownsTransactions)
                {
                    return Json.Error("bad_contract",
                        "'" + name + "' declares " + NoGroupNeed + " - run with no transaction "
                        + "group open in the model it is aimed at (D-192) - "
                        + (ownsTransactions
                            ? "and also " + EditScopeNeed + ", which opens transactions of its "
                              + "own inside Heron's group. The two cannot both be true. "
                            : "and was sent as a change to the model, which always runs inside "
                              + "one named group. Only an Admin or a Publish job may declare it. ")
                        + "Nothing was run; the card needs correcting.");
                }
            }

            // THE CALLER'S HALF. A contract may declare a need as
            // `source: request` - a view, a category, a name to match, a
            // distance - and nothing could supply one, so 288 of the 308
            // unproven fragments could not be run at all. The refusal below
            // said so in as many words: "until there is a way to pass them".
            // This is that way.
            //
            // SENT AS {name, value} PAIRS rather than as one object, because
            // that reuses the reader `needs` already goes through. A second
            // JSON shape would need a second parser, and a second parser is a
            // second thing to get wrong on a wire that is already parsed by
            // hand.
            //
            // EVERY VALUE CROSSES AS TEXT and becomes its declared type in
            // here, where the model is. A view NAME is not a view: only this
            // side can look one up, and only this side can tell that two
            // views answer to the same name.
            var supplied = new Dictionary<string, string>(StringComparer.Ordinal);
            var givenValues = Json.ReadObjectArray(request, "values");
            if (givenValues != null)
            {
                foreach (var pair in givenValues)
                {
                    string givenName, givenText;
                    if (pair.TryGetValue("name", out givenName)
                        && !string.IsNullOrEmpty(givenName)
                        && pair.TryGetValue("value", out givenText))
                    {
                        supplied[givenName] = givenText;
                    }
                }
            }

            // WHICH CHAT IS ASKING. The chain has to know, because what one
            // fragment leaves for the next is that CHAT'S working state and
            // nobody else's - and so does the D-138 Keep grant below.
            //
            // THE CONVERSATION, NOT `client` - D-141. `client` names the
            // person: `.mcp.json` sends one value from every chat for the
            // D-22 lease, so keyed on it two chats shared one chain, a "reset"
            // from one wiped the other's, and a grant one chat was given kept
            // the other's changes. An older client sends no conversation: its
            // request is then a chat of one request (HeronConversation.ChatOf)
            // - what it carries ends with it, and it can hold no grant.
            var client = HeronConversation.ChatOf(
                Json.ReadString(request, HeronConversation.EnvelopeField));

            // A CHAIN IS OPENED DELIBERATELY, NOT INHERITED. What the previous
            // fragment left would otherwise outlive the batch that produced
            // it: a fragment run an hour later against the same model would
            // bind elements collected by something nobody remembers running,
            // report them as coming "from the previous fragment", and be right
            // about the words and wrong about the run. The client says "reset"
            // on the first fragment of a batch and nothing on the rest.
            var resetting = string.Equals(Json.ReadString(request, "chain"), "reset",
                                          StringComparison.Ordinal);

            // WHAT THE CALLER BELIEVES IT IS ABOUT TO CONSUME.
            //
            // Empty is the default and means today's behaviour exactly: the
            // chain is whatever survived, taken on trust, and the client
            // normally resets it. Non-empty turns the trust into a CHECK -
            // "these elements must be the ones select-by-categories left, and
            // it must have run with categories=Pipes" - and a mismatch refuses
            // rather than binding something plausible. docs/36.
            var expect = Json.ReadString(request, "expectChain");
            if (expect != null) expect = expect.Trim();

            // A CONTRADICTION THAT WOULD OTHERWISE LOOK LIKE AN EMPTY CHAIN.
            // Resetting clears the very values the expectation is about, so
            // the check could only ever fail, and it would fail saying
            // "nothing is carried" - which reads as the PRODUCER having done
            // nothing. Naming the real fault here saves that hunt.
            if (resetting && !string.IsNullOrEmpty(expect))
            {
                return Json.Error("chain_contradiction",
                    "This request both RESETS the chain and expects to consume "
                    + "'" + expect + "' from it. Resetting clears exactly what "
                    + "the expectation is about, so it could only fail - and it "
                    + "would fail saying nothing was carried, which reads as the "
                    + "earlier fragment having done nothing. Send one or the "
                    + "other.");
            }

            if (resetting)
            {
                Forget(client);
            }

            // ROW 5b-1743: WHAT A RUN THAT STOPPED INSIDE ITS GROUP LEFT. Asked
            // here, once, before anything this request does can bind - never
            // inside a run, where the fragment after a setup step must bind
            // what the step made.
            MarkStoppedPartWay(client);

            var bound = new HashSet<string>(StringComparer.Ordinal)
            {
                "doc", "uidoc", "app"
            };

            // WHAT THIS RUN WAS ASKED FOR, rendered once and carried on the
            // chain so the NEXT fragment can check it got the right list
            // rather than merely a list. Sorted, because a dictionary's order
            // is not a fact about the request and two identical runs must
            // render identically.
            var ranWith = DescribeSupplied(supplied);

            var prologue = "";
            object script = null;

            // WHAT A WRITE SETUP STEP LEAVES CANNOT BE BOUND BEFORE IT RUNS.
            //
            // Binding and compiling belong HERE for almost every run: before
            // the model is touched, so a request that cannot be satisfied is
            // refused cheaply and no transaction is ever opened. That ordering
            // is deliberate and it stays.
            //
            // It is wrong for exactly one shape of run - a write phase carrying
            // setup steps that THEMSELVES write. Those are deferred into the
            // fragment's own TransactionGroup (see RunSetupSteps) so that the
            // fragment can see what they made. But binding sixty lines earlier
            // decided the fragment's needs before any of it existed, so what a
            // deferred step leaves could reach the NEXT STEP and never the
            // fragment under test.
            //
            // MEASURED 2026-09-17 on Snowdon-scratch.rvt: create-line drew its
            // two model lines, RunSetupSteps called Remember on them, and
            // find-overlapping-lines was still refused with "'elements' was
            // never supplied" - because it had been told so before the lines
            // existed. That is the whole of "build the case on purpose",
            // which fragment-proving rule 2 sends you to on a clean model.
            //
            // So when, and ONLY when, there are setup steps to run first, the
            // binding waits for them. Every other run keeps the old order
            // exactly - and that is what keeps this small enough to trust: a
            // run with no write setup cannot behave differently, because
            // nothing about it moved.
            var setupSteps = Json.ReadObjectArray(request, "setup");
            var bindAfterSetup = writing && setupSteps != null && setupSteps.Count > 0;

            // The bind and the compile as ONE act, in one place, because a
            // prologue that bound is useless without the script it was written
            // for - and two copies of this would drift.
            Func<string> bindAndCompile = () =>
            {
                // EVERY BIND STARTS FROM THE THREE THE HOST ALWAYS HAS - row
                // 5b-2100. D-142's second run calls this again, and the set the
                // first run left named its selection need as bound already, so
                // BindNeeds counted no need the selection could answer and the
                // second run came back needs_unbound - with setup steps or
                // without. The same three `bound` is made with above.
                bound.Clear();
                bound.UnionWith(new[] { "doc", "uidoc", "app" });

                if (needs != null)
                {
                    string binding;
                    var refusal = BindNeeds(needs, globals, target, uidoc, bound, client,
                                            supplied, expect, !writing,
                                            out prologue, out binding);
                    if (refusal != null) return refusal;
                    Note = binding;
                }
                else
                {
                    Note = null;
                }

                return Compile(prologue + source, PrologueLines(prologue), out script);
            };

            // THE SELECTION THE FIRST RUN IS BOUND FROM, kept for D-142's second
            // run (row 5b-1830). The delete box rolls the first run back and
            // puts back the selection it found AFTER that run - which lost what
            // the run deleted - so the second run, bound afresh from the live
            // selection, found it empty and came back needs_unbound with no
            // Keep or Discard. Held as ids, never as elements: an element the
            // rollback put back is not the same object.
            List<ElementId> firstRunSelection = null;
            if (!bindAfterSetup && uidoc != null)
            {
                try { firstRunSelection = new List<ElementId>(uidoc.Selection.GetElementIds()); }
                catch (Exception ex)
                {
                    firstRunSelection = null;
                    HeronApplication.Log("Could not note the selection a run is bound from: " + ex.Message);
                }
            }

            if (!bindAfterSetup)
            {
                var early = bindAndCompile();
                if (early != null) return early;
            }

            // APPLY IS THE DELIBERATE ACT. Absent means run it and roll back,
            // which is this path's preview: not a prediction of what would
            // happen, but a record of what DID, undone. A caller that forgets
            // the flag gets the safe half.
            var apply = writing
                && string.Equals(Json.ReadString(request, "apply"), "true",
                                 StringComparison.OrdinalIgnoreCase);

            // AND BEFORE A CHANGE IS KEPT, REVIT ASKS THE MODELLER - D-126, the
            // same box as D-119's "ask" above. The owner's switch, read fresh
            // here and never taken from the request (Golden Rule 19): a caller
            // may ask to keep, and only the modeller says yes. A run that keeps
            // nothing is never asked - it is rolled back whatever anybody would
            // answer.
            var askToKeep = apply && HeronPermissions.AsksBeforeKeeping();

            // D-197: ASK TO DELETE, read ONCE for the whole request - so D-142's
            // second run is never decided by a different answer than its first.
            // Off, Revit shows neither of its own two boxes: D-142's Delete box
            // and D-119's Keep or Discard before a DRAFT's one run is kept. The
            // chat's yes in words, asked before the call, is then the only one.
            // Read from the switch alone, never from the request (Golden Rule 19).
            var asksInRevit = HeronPermissions.AsksInRevit();
            var deletedUnasked = 0;
            // ROW 5b-1992: what a preview would delete, said on its reply.
            List<ElementId> deleteAhead = null;
            var keptUnasked = false;

            // Said in the question, not decided by it: what a publish sent out
            // of the model - an export, a save - is done, and Discard cannot
            // take it back. The gate already chose by this same name.
            var sendsOut = string.Equals(Json.ReadString(request, "op"), "run_fragment_publish",
                                         StringComparison.Ordinal);

            // AND WHAT A ROLLBACK CANNOT TAKE BACK, for the verdict (FRAGMENT-ISSUES
            // row 5b-1594, the owner's "yes" on 2026-11-19): a Publish job's
            // outward work, an Admin job's documents, and whatever a job that runs
            // with no transaction open did - none of it is inside the group. Null
            // when everything the job did is the group's to roll back.
            var outsideTheGroup = sendsOut ? "a Publish job"
                : string.Equals(Json.ReadString(request, "op"), "run_fragment_admin",
                                StringComparison.Ordinal) ? "an Admin job"
                : wantsNoTransaction ? "a job that runs with no transaction open "
                                       + "(" + NoTransactionNeed + ")"
                : null;

            // A keep from a chat that Revit counted no change in is kept without
            // the box, and the verdict says so (D-126). And whether the
            // modeller's own selection is as they left it after a Discard.
            var nothingToAsk = false;

            // D-160: a keep Revit counted NOTHING in - rolled back instead of
            // kept, so no empty entry is left in the modeller's undo list.
            var keptNothing = false;

            // Q-69: whether Revit reports the group KEPT - read from its
            // status once it is assimilated, never from `apply`. With the
            // rollback's own outcome, what the save after the group stands on
            // (RevitFragmentSave.cs, D-171).
            var groupKept = false;
            var selectionRestored = true;

            IList<HeronScriptHost.Variable> state = null;
            string threw = null;

            // Only meaningful on the writing path with apply off. Reported so a
            // reader never has to infer a rollback from the request that asked
            // for one - see SafeRollBack, and RollBackAndCheck for what is
            // looked for again after it. Null until a rollback has happened.
            HeronRollbackWitness.Outcome rolledBack = null;

            // What the start of a KEPT job found to say about the job kept
            // before it - see HeronRollbackWitness.Begin. "" almost always.
            var keptNote = "";

            // What the modeller chose, and whether the view was redrawn for
            // them to choose by. Only set when `asking` - D-119.
            string answered = null;
            var refreshed = false;

            // The HH:MM of the modeller's "keep the rest of this job" this
            // change was kept under, with no box - D-138. Null when it was not.
            // And what UnderTheGrant says for the box: why it is up although a
            // grant was in play, and whether it may offer the third link.
            string keptUnderGrant = null;
            string askedAgain = null;
            var offerRest = false;

            // What the modeller pressed Delete for in D-142's delete box, once
            // they have - the run is then made again and kept only if it
            // deletes that. Null until then. See RevitFragmentDelete.cs.
            ConfirmedDelete confirmed = null;

            // WHAT REVIT SAID WHILE THE JOB RAN - every setup step that writes
            // and the fragment itself - and what Heron did about each. Filled
            // by the preprocessor Discipline puts on every transaction below,
            // read by the refusal and by the verdict. Empty on the read path,
            // which opens no transaction for Revit to post anything to.
            var said = new HeronFailureNote();

            // WHAT THE JOB CHANGED, element by element, read off Revit's own
            // DocumentChanged - see RevitChangedSet. Null on the read path, which
            // opens no transaction for anything to change in, and on every
            // refusal below, which returns before it is described.
            HeronChangeReport.Described described = null;

            // WHAT EACH CHANGED ELEMENT HELD BEFORE AND AFTER - D-156. Read by
            // RevitReadBack, compared by HeronReadBack. A run that keeps reads
            // its "before" from the modeller's selection, before it starts; a
            // run that rolls back reads it once the rollback has held, for
            // every element Revit counted as changed. Null on the read path.
            Dictionary<string, HeronReadBack.Values> readBefore = null;
            Dictionary<string, HeronReadBack.Values> readAfter = null;
            List<string> changedIds = null;

            // ROW 5b-1903, D-196: WHAT THE CARD WAS HANDED - the elements bound
            // to its needs - and which of them are still in the model, read at
            // the moment readAfter is. So an element it was given and Revit
            // counted no change to is said. Null on the read path.
            List<ElementId> handedIds = null;
            Dictionary<string, string> handedPresent = null;

            // What the read path counted before the run - null on the write
            // path, which keeps what it changes on purpose and says so.
            ReadFootprint counted = null;

            // ROW 5b-2354: how many views, types and families the run deleted,
            // and whether it was taken back before its commit because of them.
            // The first number is from before the commit and decides what is asked;
            // `goneInAll` counts what went at the commit too, and is for the words.
            var definitionsGone = 0;
            var goneInAll = 0;
            var notCommitted = false;

            // D-192: the job ran with no group open in its model - the verdict
            // is OutsideVerdict's, not WithVerdict's.
            var ranOutside = false;

            if (!writing)
            {
                // MEASURED, NOT TRUSTED - row 5b-350. Before the run and after
                // it, whether or not it threw: in that row the fragment's own
                // answer was Revit's refusal and an element stayed anyway. A
                // change found here is returned before the chain remembers
                // anything or the answer is built, so it cannot be read as a
                // clean read further down.
                counted = ReadFootprint.Of(target);

                // THE MODELLER'S TIME IS NOT THE FRAGMENT'S - Q-86. For a card
                // that declares waitsForModeller the dispatcher is told a person
                // is being waited for, as it is for the Keep or Discard box, so
                // it waits revit.askTimeoutSeconds more and says so in words of
                // its own if even that runs out; and the run clock is held for
                // the script, so a check after a slow click - or between the
                // clicks of a slow series - does not stop the job as one that
                // ran out of time. A stop asked meanwhile still trips it: a
                // pause holds the time, never the stop (HeronRunClock.Pause).
                // Any other card runs exactly as before, on its clock.
                //
                // AND EVERY TRANSACTION REVIT COMMITS IN THE MODEL WHILE IT RUNS,
                // HEARD (row 5b-977) - as the D-192 branch below hears them. The
                // count above misses a commit that only edits elements in a
                // model already marked changed; Revit's own DocumentChanged
                // does not. Nothing of the read's is open, so any commit there
                // is the read's own, and a read that changes the model is not a
                // read.
                HeronChangeReport.Described heard;
                using (var readChanges = new RevitChangedSet(app.Application, target, "Heron: " + name))
                {
                    readChanges.Begin();
                    if (waitsForPerson) RevitDispatcher.AwaitingClick();
                    using (waitsForPerson ? HeronRunClock.Pause() : null)
                    {
                        threw = RunScript(script, globals, name, out state);
                    }
                    if (waitsForPerson) RevitDispatcher.ClickOver();
                    heard = readChanges.Describe();
                }
                var changed = ReadChangedModel(name, target, counted, heard, threw);
                if (changed != null) return changed;

                // A STOPPED RUN IS STOPPED WHETHER OR NOT IT THREW. The
                // fragment may have caught the clock's throw and returned
                // normally; what it left is then a part-done answer, and
                // reporting it as the answer would be the wrong half.
                if (HeronRunClock.Tripped) return WithCount(ClockStopped(name, null), counted);

                // THE RUN GUARD ON THE READ PATH. Nothing of Heron's is open
                // to roll back, but a read can still reach past its model - a
                // save of another one, an export, a new family file - and the
                // guard has cancelled what it could. The job is refused
                // either way: an answer from a job that tried to publish is
                // not the answer that was asked for.
                var guardedRead = Guarded(threw, ReadOpensNothing);
                if (guardedRead != null) return WithCount(guardedRead, counted);

                // A REVIT DIALOG HERON DECLINED STOPS A READ TOO: an answer
                // built around a question nobody answered is not the answer
                // that was asked for. Ahead of `threw`, because a call the
                // Cancel refused is often what threw. See HeronDialogWatch.
                //
                // AFTER THE COUNT, NOT BEFORE IT: this refusal says "nothing
                // in the model was changed", which only the count above can
                // vouch for on a read (row 5b-350).
                var stoppedRead = DialogRefusal(name, null);
                if (stoppedRead != null)
                    return WithCount(WithWhatItRead(stoppedRead, name, state, target, uidoc, app, bound,
                                                    globals.__heron, threw), counted);
            }
            else if (wantsNoGroup)
            {
                // D-192: NO GROUP IN THE MODEL IT WAS AIMED AT. Only an Admin or
                // a Publish job reaches here (refused above otherwise), and only
                // kept or as a proving tool's run - AskRefusal keeps the Keep or
                // Discard box to a change to the model. There is nothing in that
                // model to keep, discard or roll back, so none of the group's
                // machinery runs: no Keep box, no delete box, no grant, no
                // rollback check, and no undo entry is made or watched.
                //
                // MEASURED, NOT TRUSTED - the read path's rule (row 5b-350): the
                // model's count before and after, and every transaction Revit
                // commits in it while this runs, heard. Anything there is the
                // card breaking its promise, and is refused loudly - with no
                // group, Heron has nothing to roll it back with.
                //
                // NO SWITCH IS READ AGAIN HERE. A path that keeps a group reads
                // them again before the Keep, because the gate's answer is as old
                // as the job by then (Article 13); here nothing is kept after the
                // run - what it does outside the model is done as it runs, seconds
                // after the gate asked.
                var outsideLabel = "Heron: " + name;
                RanWithNoGroup = true;
                counted = ReadFootprint.Of(target);
                using (var outsideChanges = new RevitChangedSet(app.Application, target, outsideLabel))
                {
                    outsideChanges.Begin();
                    threw = RunScript(script, globals, name, out state);

                    // A TRANSACTION LEFT OPEN in that model: the source scan
                    // refused a card that opens one before it ran, and this is
                    // what the scan cannot see.
                    var leftOpen = false;
                    try { leftOpen = target.IsValidObject && target.IsModifiable; }
                    catch (Exception) { leftOpen = false; }
                    if (leftOpen)
                    {
                        return LeftOpen(target, name, Json.Error("changed_outside_group",
                            "'" + name + "' left a transaction open in the model it was aimed "
                            + "at, which it declared it would not touch (" + NoGroupNeed
                            + ", D-192), and Heron had no group there to roll it back. Press "
                            + "Undo in Revit and look at the model before trusting it."));
                    }

                    described = outsideChanges.Describe();
                    var moved = OutsideChangedModel(name, target, counted, described, threw);
                    if (moved != null) return moved;
                }

                if (HeronRunClock.Tripped) return WithCount(OutsideStopped(name), counted);

                var guardedOutside = Guarded(threw, OutsideNothingHere);
                if (guardedOutside != null) return WithCount(guardedOutside, counted);

                var metOutside = HeronDialogWatch.Armed;
                if (metOutside != null && metOutside.Refused)
                    return WithCount(WithWhatItRead(metOutside.Refusal("'" + name + "'",
                                                        HeronDialogNote.Outcome.OutsideOnly),
                                                    name, state, target, uidoc, app, bound,
                                                    globals.__heron, threw),
                                     counted);

                if (threw != null) return WithCount(threw, counted);
                ranOutside = true;
            }
            else
            {
                // ONE TRANSACTION GROUP, so one Ctrl+Z puts the model back -
                // Golden Rule 16. Named for the fragment, so Revit's own undo
                // history reads as something a person did.
                var label = "Heron: " + name;

                // WHICH MODEL A JOB'S GRANT IS HELD FOR (D-138), read as the job
                // starts - the model it was asked of, whatever the run does.
                var grantKey = RevitOperations.DocumentKey(target);

                // D-142: THE MODEL'S OWN ELEMENT COUNT, before a run that may
                // keep - for the one delete Revit's report cannot count, the one
                // whose report never arrives. See DeleteGate.
                var footprint = apply || asking ? ReadFootprint.Of(target) : null;

                // D-156: THE SELECTION'S VALUES, BEFORE ANYTHING RUNS - the
                // only "before" a run that keeps can have. Once it runs the old
                // values are gone, and running twice to read them is what
                // D-126 refused. Read once, outside D-142's second run.
                if (apply || asking)
                    readBefore = RevitReadBack.Read(target, RevitReadBack.SelectedIn(app, target),
                                                    HeronReadBack.MostRead);

                // THE ROLLBACK CHECK'S "BEFORE" - NEEDS-CHECKING A16b. What the
                // fragment was handed, then the selection, read with D-156's
                // reader on EVERY write, kept or not: a rollback can only be
                // shown to have put a value back if the value was read before
                // the job touched it. Handed first because A16b's views came
                // from a chain with nothing selected. With write setup steps the
                // needs are not bound yet (bindAfterSetup), so only the
                // selection is read. Read once, outside D-142's second run, like
                // readBefore. See HeronRollbackWitness.ReadBefore.
                var witnessBefore = RevitReadBack.Read(target,
                    RevitReadBack.HandedTo(bindAfterSetup ? null : globals.__heron.Values,
                                           RevitReadBack.SelectedIn(app, target),
                                           HeronReadBack.MostRead),
                    HeronReadBack.MostRead);
                var notTheChange = RevitReadBack.NotTheChange();

                // ROW 5b-1904: THE MODEL'S LINKS, by id, before anything runs -
                // a link is not deleted from a chat until OS13 passes. Read
                // once, outside D-142's second run. See RevitFragmentLinks.cs.
                var linksBefore = LinkIds(target);

                // ROW 5b-2354: EVERY ELEMENT IN THE MODEL, by id, and which of
                // them are views, types and families. The first is what the
                // rollback check compares with after a rollback; the second is
                // what must not be deleted in a committed trial. Read once,
                // outside D-142's second run: the first is rolled back to it.
                var modelBefore = ModelIds(target);
                var definitionsBefore = Definitions(target);

                // ISSUE #2175: WHAT THEY ARE CALLED, for the ones this change
                // deletes. Only for a run that may keep: a preview is rolled back,
                // and names what it would delete from the model (WithDeleteAhead).
                // The whole model is looked through only for a job whose script
                // deletes: every other change would wait on that for nothing.
                //
                // AND THE ONES A TABLE NAMES (issues #2174, #2175) - a file of
                // ids was text, so a run given twenty-nine doors by one had been
                // given nothing. The clock bounds a long one.
                HeronTableRows byTable = null;
                Func<HeronTableRows> table = () => byTable ?? (byTable = NamedInTable(needs, supplied));
                var namesBefore = apply || asking
                    ? NamesBefore(target, RevitReadBack.HandedTo(
                          bindAfterSetup ? null : globals.__heron.Values,
                          RevitReadBack.SelectedIn(app, target), HeronReadBack.MostRead)
                              .Concat(IdsInModel(table().Ids, modelBefore)),
                          request.IndexOf("Delete(", StringComparison.Ordinal) >= 0)
                    : null;

                // WHERE A CONFIRMED DELETE IS RUN AGAIN - D-142. The whole run,
                // setup steps and all, is what was measured and shown, so the
                // whole run is what is made again, from its own new group: one
                // copy of it, never a second written beside this one.
            runAgain:
                // WATCHED FROM BEFORE THE GROUP STARTS: the last kept job's
                // elements are counted here, so what the modeller removed
                // since is never blamed on this job's rollback, and every
                // element this job adds is counted as Revit reports it. See
                // HeronRollbackWitness.
                using (var watch = Watch(target, name, label, modelBefore))
                using (var group = new TransactionGroup(target, label))
                using (var changed = new RevitChangedSet(app.Application, target, label))
                {
                    changed.WasBefore = namesBefore;
                    // A PUBLISH JOB (a save, an export) goes outside the model:
                    // the keep tells the undo guard, which does not let a save
                    // that changed nothing hide the change before it.
                    watch.SendsOut = sendsOut;
                    watch.ReadBefore(witnessBefore.Values, notTheChange);
                    group.Start();

                    // WHAT REVIT SAYS THIS RUN TOUCHED, for D-126's question and
                    // for the change report (5b-407) - one collector for both,
                    // made for every write. From here, so the setup steps count
                    // too: Keep keeps them. The `using` takes the handler off
                    // however this block ends.
                    changed.Begin();

                    // WHAT IT CHANGED, READ BEFORE THE MODELLER IS ASKED, and
                    // before Assimilate or the rollback, while every element it
                    // added still exists to be asked its category. Describe stops
                    // the listening as the question does, so the transaction that
                    // shows the change on screen is never counted as part of it,
                    // and the report is sealed. Called once: after the commit, or
                    // for a run taken back before it, just before that.
                    //
                    // D-156: AND WHAT THEY HOLD NOW, read at the same moment and
                    // for the same reason. A run that keeps reads only the
                    // elements whose "before" it holds; one that rolls back reads
                    // the first MostRead Revit named, and reads them again after.
                    //
                    // ROW 5b-1903, D-196: AND WHAT THE CARD WAS HANDED - so a
                    // pinned duct a move left where it was is said, kept or rolled
                    // back. Only its bound needs, never the selection: a selection
                    // the card was not given is not what it was asked to change.
                    // One more than MostRead, so the reply can say when there were
                    // more than were checked.
                    Action look = () =>
                    {
                        described = changed.Describe();
                        changedIds = IdTexts(changed.Changed);
                        // Nobody was told what a run taken back unfinished only
                        // changed, so nothing is said of it, nor of what it left.
                        if (notCommitted) changedIds = null;
                        readAfter = RevitReadBack.Read(target, changed.Changed, HeronReadBack.MostRead,
                                                       RevitReadBack.Keys(readBefore));
                        handedIds = RevitReadBack.HandedTo(globals.__heron.Values, null, HeronReadBack.MostRead + 1);
                        handedPresent = RevitReadBack.Present(target, handedIds);
                    };
                    notCommitted = false;
                    definitionsGone = 0;
                    goneInAll = 0;
                    var definitions = definitionsBefore;

                    // SETUP THAT HAS TO CHANGE THE MODEL, inside this group.
                    //
                    // A proof arranges the model before the fragment under test
                    // runs - select these, then set the selection. Those are
                    // READ and EXECUTE, and the client runs them through
                    // run_fragment_read, which opens no transaction.
                    //
                    // SOME ARRANGEMENTS NEED A WRITE. copy-parameter-value
                    // needs a parameter that HAS a value; edit-text-values
                    // needs a text note to edit. Sent as setup through the read
                    // path those throw, and sent as their own write they are
                    // their own transaction group - committed and kept, or
                    // rolled back before the fragment under test ever sees
                    // them. Neither is an arrangement.
                    //
                    // Here they are steps INSIDE the group the fragment under
                    // test is already in: each commits so the next step and the
                    // fragment can see it, and the GROUP decides whether any of
                    // it survives. `apply` still means exactly what it meant -
                    // assimilate the lot, or roll the lot back.
                    //
                    // ONLY ON THE WRITE PATH. A read run has no group to put
                    // them in, and a setup step that writes has no business on
                    // a path whose whole guarantee is that Revit refuses it.
                    // ROW 5b-2354: may what this run commits still be taken back?
                    var deleteBox = HeronTrial.DeleteBox(asksInRevit, askToKeep);
                    var settled = HeronTrial.Settled(apply || asking, asking, deleteBox, confirmed != null);
                    var setupError = RunSetupSteps(request, globals, target, uidoc,
                                                   client, supplied, group, watch, label, said,
                                                   definitions, settled);
                    if (setupError != null) return setupError;

                    // ROW 5b-2354: AND THE VIEWS, TYPES AND FAMILIES THE STEPS
                    // MADE: deleting one of those empties the undo list as any
                    // other does, and the steps before it are then not taken
                    // back either. TrialGate refuses a keep that deletes only
                    // those: the Delete box would have nothing to show.
                    if (bindAfterSetup) definitions = Both(definitions, Definitions(target));

                    // NOW the fragment can be given what the setup just made.
                    // See bindAfterSetup above for why this waits.
                    //
                    // AND AGAIN FOR D-142's SECOND RUN: what was bound is held as
                    // Revit elements, and an element the first run deleted is not
                    // the same object once the rollback has put it back - so the
                    // second run is given its inputs afresh, from the modeller's
                    // own selection, which the delete box has put back.
                    if (bindAfterSetup || confirmed != null)
                    {
                        // D-142's SECOND RUN IS BOUND FROM THE FIRST RUN'S OWN
                        // SELECTION (row 5b-1830), put back first - those of its
                        // ids the rollback restored. A run with setup steps is
                        // not: its steps ran again above and chose the selection
                        // themselves, as they did the first time.
                        if (confirmed != null && !bindAfterSetup && firstRunSelection != null
                            && firstRunSelection.Count > 0)
                        {
                            var again = new List<ElementId>();
                            foreach (var id in firstRunSelection)
                                if (target.GetElement(id) != null) again.Add(id);
                            try { uidoc.Selection.SetElementIds(again); }
                            catch (Exception ex)
                            {
                                HeronApplication.Log("Could not put back the selection the first run "
                                                     + "was bound from: " + ex.Message);
                            }
                        }

                        var late = bindAndCompile();
                        if (late != null)
                        {
                            // THE SETUP HAS ALREADY WRITTEN. Refusing without
                            // rolling back would leave its changes sitting in
                            // the model under a group nobody closes - a preview
                            // that altered something, which is the one outcome
                            // this path must never produce. Every other refusal
                            // on this page is free because nothing had run yet;
                            // this one is not, so it pays for itself here.
                            var lateAfter = RollBackAndCheck(group, target, watch);
                            return Guarded(late, lateAfter.Account())
                                ?? HeronRollbackWitness.Told(late, lateAfter.Unsaid());
                        }
                    }

                    // ROW 5b-1904: DELETE_ELEMENTS HANDED A LINK IS REFUSED
                    // BEFORE IT RUNS - the delete whose rollback is in doubt
                    // never happens. Setup steps may have written, so the group
                    // is rolled back as the late bind's refusal is.
                    var linkRefused = LinkDeleteBefore(name, request, apply || asking,
                                                       globals.__heron.Values, linksBefore);
                    if (linkRefused != null)
                    {
                        var linkAfter = RollBackAndCheck(group, target, watch);
                        return Guarded(linkRefused, linkAfter.Account())
                            ?? HeronRollbackWitness.Told(linkRefused, linkAfter.Unsaid());
                    }

                    // THE EDIT-MODE FRAGMENT: no transaction of ours, see D-112
                    // where ownsTransactions is read. Whatever it opened it
                    // must have closed - a transaction left open is a group
                    // that can be neither kept nor rolled back, so it is named.
                    if (ownsTransactions || wantsNoTransaction)
                    {
                        // The discipline is the edit-mode fragment's to hand
                        // on; a fragment that opens none has nothing to give it.
                        if (ownsTransactions)
                            globals.__heron[EditScopeNeed] = new FailureDiscipline(said, null);

                        threw = RunScript(script, globals, name, out state);

                        // A run the clock stopped part way is the likeliest
                        // way to leave a transaction open, so it is said - the
                        // advice is the same.
                        //
                        // D-157: NEITHER KEPT NOR ROLLED BACK. Whatever this job
                        // committed sits on the undo list, heard as its own, so
                        // the undo guard is told before the reply goes (LeftOpen).
                        if (target.IsModifiable)
                        {
                            return LeftOpen(target, name, Json.Error("operation_failed",
                                "'" + name + "' left a transaction of its own open, so Heron "
                                + "cannot keep or roll back its work. Press Undo in Revit and "
                                + "look at the model before trusting it."
                                + (HeronRunClock.Tripped
                                    ? " It had been stopped part way: it " + HeronRunClock.Why
                                    : "")));
                        }
                        if (HeronRunClock.Tripped) return ClockStopped(name, RollBackAndCheck(group, target, watch));
                        if (threw != null)
                        {
                            var after = RollBackAndCheck(group, target, watch);
                            threw = Guarded(threw, after.Held ? after.ModelSentence() : null) ?? threw;
                            return Stopped(name, after)
                                ?? HeronRollbackWitness.Told(threw, after.Unsaid());
                        }

                        // ROW 5b-2354: IT COMMITS FOR ITSELF, so Heron cannot take
                        // it back first. Counted, so Ctrl+Z is not promised; the
                        // compare after a rollback says what did not come back.
                        definitionsGone = CountGone(target, definitions);
                        goneInAll = definitionsGone;
                    }
                    else
                    using (var transaction = new Transaction(target, label))
                    {
                        transaction.Start();

                        // BEFORE THE FRAGMENT RUNS, not before the commit: the
                        // options belong to the transaction, and a fragment
                        // that throws is rolled back through them too.
                        Discipline(transaction, said, null);

                        threw = RunScript(script, globals, name, out state);

                        // BEFORE `threw`, and on its own: a fragment that
                        // caught the clock's throw comes back with nothing
                        // thrown, and committing that would keep a job Heron
                        // stopped half way.
                        if (HeronRunClock.Tripped)
                        {
                            SafeRollBack(transaction);
                            return ClockStopped(name, RollBackAndCheck(group, target, watch));
                        }

                        if (threw != null)
                        {
                            SafeRollBack(transaction);
                            var after = RollBackAndCheck(group, target, watch);
                            threw = Guarded(threw, after.Held ? after.ModelSentence() : null) ?? threw;
                            return Stopped(name, after)
                                ?? HeronRollbackWitness.Told(threw, after.Unsaid());
                        }

                        // ROW 5b-2354: A RUN ALREADY REFUSED IS NOT COMMITTED TO
                        // BE ROLLED BACK. Revit empties its undo list when some
                        // deletes are committed, and a rollback after that brings
                        // nothing back. On 2026-12-22 a purge a Revit dialog had
                        // stopped was committed first, and its undo went with it.
                        // The same two looks stand after the commit, for what the
                        // commit itself raises.
                        if (HeronRunGuard.Policy != null && HeronRunGuard.Policy.Refuses)
                        {
                            SafeRollBack(transaction);
                            return Guarded(null, RollBackAndCheck(group, target, watch).Account());
                        }
                        if (HeronDialogWatch.Refused)
                        {
                            SafeRollBack(transaction);
                            return Stopped(name, RollBackAndCheck(group, target, watch));
                        }

                        // AND NEITHER IS A TRIAL THAT DELETED A VIEW, A TYPE OR A
                        // FAMILY - a dry run, or a run measured for the Delete box.
                        // See HeronTrial.
                        var refused = TrialGate(target, name, risk, request, apply || asking, asking,
                                                deleteBox, confirmed,
                                                definitions, modelBefore, linksBefore, changed,
                                                out definitionsGone, out notCommitted);
                        if (refused != null)
                        {
                            SafeRollBack(transaction);
                            return refused(RollBackAndCheck(group, target, watch));
                        }
                        if (notCommitted)
                        {
                            look();
                            SafeRollBack(transaction);
                        }

                        // NOT COMMITTED MEANS DISCIPLINE ROLLED IT BACK, almost
                        // always: Revit posted something that was not a plain
                        // warning. `said` holds Revit's words for it, and the
                        // refusal quotes them - "Revit did not accept the
                        // change" was all this said until 2026-09-23, which
                        // tells a modeller nothing they can act on.
                        //
                        // AND "THE MODEL IS EXACTLY AS IT WAS" IS SAID ONLY
                        // WHEN REVIT REPORTED THE GROUP ROLLED BACK. It used to
                        // be said unconditionally, on the strength of having
                        // asked - the 2026-09-09 mistake WithVerdict was fixed
                        // for, still standing on this branch. A write setup
                        // step committed inside this group before the fragment
                        // ran, so the group's rollback is what undoes it.
                        if (!notCommitted && transaction.Commit() != TransactionStatus.Committed)
                        {
                            // One more than is looked for, so a longer list is known to be longer.
                            var given = IdTexts(RevitReadBack.HandedTo(globals.__heron.Values, null, MostGiven + 1)
                                .Concat(IdsInModel(table().Ids, modelBefore)).Distinct().Take(MostGiven + 1).ToList());
                            // Before the rollback, while what Revit names is still what it named.
                            var owned = OwnersOf(target, said.Unowned(given), given, modelBefore);
                            var notKept = Json.Error("operation_failed",
                                RefusedBy("'" + name + "' ran, and Revit would not keep it.",
                                          said, given, RollBackAndCheck(group, target, watch), table(), owned),
                                WhoRefused(said));
                            return Guarded(notKept, null) ?? notKept;
                        }

                        // COUNTED AGAIN AFTER EVERY COMMIT: Revit can delete more
                        // at it, and Ctrl+Z must not be promised for a view that
                        // went then either. A NUMBER OF ITS OWN, for the words and
                        // the undo guard only. What decides whether the Delete box
                        // asks stays the count from BEFORE the commit: asking now
                        // would roll back a delete Revit may not bring back.
                        goneInAll = notCommitted ? definitionsGone : CountGone(target, definitions);
                    }

                    // THE LAST LOOK BEFORE ANYTHING IS KEPT: the run guard,
                    // Revit's dialogs, the modeller, and the switches.
                    //
                    // THE RUN GUARD'S RECORD. A save, sync, export or print it
                    // cancelled, a new document it refused, a change to
                    // another open model - each means the job did something
                    // its operation may not, and it is rolled back whatever
                    // `apply` says. Constitution Article 10. First, because a
                    // change to another model is the one outcome no rollback
                    // here can reach, and the modeller must hear it.
                    if (HeronRunGuard.Policy != null && HeronRunGuard.Policy.Refuses)
                    {
                        return Guarded(null, RollBackAndCheck(group, target, watch).Account());
                    }

                    // A REVIT DIALOG HERON DECLINED STOPS THE JOB HERE, before
                    // anything is kept. The fragment ran on past it - a Cancel
                    // makes the call that asked return or throw, and a
                    // fragment that caught it carried on - so this is the last
                    // point where the whole job can still be undone, setup
                    // steps included. Article 7: a question nobody answered is
                    // never a yes. See HeronDialogWatch.
                    if (HeronDialogWatch.Refused)
                        return Stopped(name, RollBackAndCheck(group, target, watch));

                    // WHAT IT CHANGED, READ NOW - see `look` above.
                    if (!notCommitted) look();

                    // ROW 5b-1904: A RUN REVIT COUNTED DELETING A LINK is rolled
                    // back and refused, by Revit's count as D-142 counts - before
                    // the delete box, Keep or Discard, or a grant is looked at.
                    if (LinkGuardCovers(request, apply || asking))
                    {
                        var linksGone = LinksDeleted(changed.DeletedIds, linksBefore);
                        if (linksGone.Count > 0)
                        {
                            var goneAfter = RollBackAndCheck(group, target, watch);
                            HeronApplication.Log("Link guard: '" + RevitDispatcher.Clean(name)
                                + "' would delete " + linksGone.Count + " link type(s) or placement(s) "
                                + "in '" + target.Title + "' - rolled back (row 5b-1904).");
                            return LinkDeletedRefusal(name, linksGone.Count, goneAfter);
                        }
                    }

                    // D-142: ANYTHING A KEPT CHANGE DELETES IS ASKED FIRST, in a
                    // box of its own, whatever Ask to Keep says and before D-138's
                    // grant is looked at - by Revit's count, never a card's flag.
                    // The run is rolled back and what it deletes is shown; on
                    // Delete the same run is made again and kept only if it
                    // deletes the same set. See DeleteGate.
                    // With Ask to Keep on alone, a run that deletes a view, a
                    // type or a family is asked in this box too (HeronTrial). And
                    // a run made again after Delete is always compared with what
                    // was shown, whatever it deleted this time.
                    bool deleteAgain;
                    var asksFirst = asksInRevit || confirmed != null || (askToKeep && definitionsGone > 0);
                    var deleteRefused = DeleteGate(app, target, name, request, apply || asking,
                                                   asksFirst, sendsOut, changed, described,
                                                   footprint, group, watch, goneInAll > 0,
                                                   notCommitted, ref confirmed,
                                                   out deleteAgain, out deletedUnasked,
                                                   out deleteAhead);
                    if (deleteRefused != null) return deleteRefused;
                    if (deleteAgain)
                    {
                        // NOTHING THE FIRST RUN WAS HANDED IS HANDED AGAIN - row
                        // 5b-2100. What it bound are elements the rollback has
                        // put back as other objects; the second run binds its
                        // own, and a need it binds without one (an optional list
                        // left empty) must not leave the first run's behind for
                        // the read-back to report as handed. Empty, as it was
                        // before the first run bound anything; the second run's
                        // setup steps and its bind fill it again.
                        globals.__heron.Clear();
                        said = new HeronFailureNote();
                        goto runAgain;
                    }

                    keptUnderGrant = UnderTheGrant(client, grantKey, asking, askToKeep, apply,
                                                   sendsOut, out askedAgain, out offerRest);
                    if (keptUnderGrant != null) askToKeep = false;   // D-138: no box

                    // D-142: A DELETE THE MODELLER CONFIRMED WAS ASKED, grant or
                    // no grant, and its Delete is this change's yes - no second
                    // box, and no "kept without asking". A DRAFT's one run is
                    // still asked Keep or Discard (D-119).
                    if (confirmed != null)
                    {
                        askToKeep = false;
                        keptUnderGrant = null;
                    }

                    // D-119 AND D-126: THE MODELLER DECIDES, here, with the work
                    // done and the group still open - so Keep and Discard are
                    // exactly `apply` and its absence, chosen by a person who
                    // has seen the result rather than sent by a caller who has
                    // not. One box for both doors: a DRAFT's one run ("ask") and
                    // a keep from a chat while the owner's switch is on.
                    // AFTER the dialog check above: a job a Revit dialog
                    // stopped is rolled back, and nobody is asked to keep it.
                    Func<bool> putBack = null;

                    // D-197: ASK TO DELETE OFF - A DRAFT'S ONE RUN IS KEPT WITH NO
                    // BOX, as the owner chose on 2026-11-23. Only the DRAFT's own
                    // box: a chat's keep while Ask to Keep is on is still asked
                    // below, because that is a switch of its own (askToKeep is
                    // never true on a DRAFT's run - its `apply` is "ask"). The
                    // reply says nobody was asked (WithUnasked), so its run
                    // record is never read as a modeller's Keep.
                    if (asking && !asksInRevit)
                    {
                        apply = true;
                        keptUnasked = true;
                    }
                    else if (asking || askToKeep)
                    {
                        // ROW 5b-1824: WHAT WAITS FOR KEEP - the save the run asked
                        // for, made after the group and only after a Keep - so the
                        // box never tells a publish that save is done already.
                        var waitsForKeep = SaveWaitsForKeep(globals.__heron, target);
                        answered = AskTheModeller(app, target, name, asking, sendsOut, changed,
                                                  offerRest, askedAgain, waitsForKeep,
                                                  out refreshed, out putBack);
                        if (answered != null) apply = answered == Keep || answered == RestOfJob;
                        else nothingToAsk = true;
                    }

                    // D-160: A KEEP THAT CHANGED NOTHING LEAVES NOTHING. When
                    // Revit's own report arrived, was read whole, and counted no
                    // element added, changed or deleted - setup steps included -
                    // assimilating would leave an empty "Heron: <name>" in the
                    // undo list, and a modeller who presses Ctrl+Z for it undoes
                    // whatever they did BEFORE this (row 117's hazard). So it is
                    // rolled back, and the verdict says so. Never for a publish:
                    // what it sent out is outside the model and Revit's count.
                    // A report that saw no event at all keeps as before - silence
                    // is not "nothing changed" (HeronChangeReport.Witnessed).
                    if (apply && !sendsOut && described != null && described.Witnessed
                        && described.Total == 0)
                    {
                        apply = false;
                        keptNothing = true;
                    }

                    // ROW 5b-2152: AND A NO-TRANSACTION JOB THAT CHANGED NOTHING
                    // IN THE MODEL - opening a view. It commits no transaction, so
                    // no event arrives and the rule above can never see it; its
                    // silence is the answer here, for the reasons
                    // NothingCommittedOutside gives. Rolled back as D-160 does, so
                    // the verdict says row 5b-1869's sentence: nothing changed in
                    // the model, and what it did outside the model still stands.
                    else if (described != null
                             && described.NothingCommittedOutside(apply, sendsOut,
                                                                  wantsNoTransaction,
                                                                  bindAfterSetup))
                    {
                        apply = false;
                        keptNothing = true;
                    }

                    // A RUN TAKEN BACK BEFORE ITS COMMIT IS NEVER KEPT: nothing
                    // of it is in the model. No path above leads here with
                    // `apply` set; this is so none ever can.
                    if (notCommitted) apply = false;

                    // AND AGAIN AFTER THE BOX: showing the change on screen
                    // commits a transaction of its own, and a Revit dialog met
                    // there stops the job exactly as one met in the fragment
                    // does - rolled back, and the modeller's selection put back.
                    if (HeronDialogWatch.Refused)
                    {
                        var stopped = Stopped(name, RollBackAndCheck(group, target, watch));
                        if (putBack != null) putBack();
                        return stopped;
                    }

                    // AND THE SWITCHES, ASKED AGAIN, LAST - after the modeller,
                    // whose Keep can come minutes later. See WhyNotKept.
                    var off = apply ? WhyNotKept(name, risk) : null;
                    if (off != null)
                    {
                        var withdrawn = Json.Error("permission_withdrawn",
                            string.Concat(off, " ", RollBackAndCheck(group, target, watch).Account()));
                        if (putBack != null) putBack();
                        return withdrawn;
                    }

                    // ASSIMILATE, so the whole group collapses to ONE undo step
                    // rather than leaving the inner transaction visible as its
                    // own. Rolling back instead is what makes the default a
                    // preview - and what a Discard does.
                    if (apply) keptNote = KeepAndWatch(group, target, watch,
                                   // WITH WHAT REVIT COUNTED IN IT, for the undo guard
                                   // (D-157): a job it counted nothing in left no
                                   // entry to undo.
                                   described == null ? 0 : described.Total,
                                   described != null && described.Unreadable == 0,
                                   // AND THE CHAT THAT KEPT IT (Q-88): only that
                                   // chat is sent Undo for it.
                                   client);
                    else
                    {
                        rolledBack = RollBackAndCheck(group, target, watch);
                        if (putBack != null) selectionRestored = putBack();

                        // D-156: A RUN NOBODY ASKED ABOUT, ROLLED BACK - a dry run
                        // (D-155) or a proof's trial - reads its "before" now, from
                        // the model the rollback put back. Only when the rollback
                        // HELD: a value read from a model still holding part of the
                        // change is not a "before", and is left unread.
                        if (answered == null && !keptNothing && rolledBack != null && rolledBack.Held)
                            readBefore = RevitReadBack.Read(target, changed.Changed,
                                                            HeronReadBack.MostRead,
                                                            RevitReadBack.Keys(readAfter));
                    }

                    // Q-69: KEPT, AS REVIT SAYS IT - read here, while the group
                    // still exists to be asked.
                    groupKept = apply && group.GetStatus() == TransactionStatus.Committed;

                    // D-138: THE GRANT IS GIVEN HERE AND NOWHERE ELSE - after the
                    // modeller pressed the third link in Revit and Revit said this
                    // change was kept: KeepAndWatch's null is a keep nobody
                    // confirmed, and the rest of a job is not kept unasked on
                    // it. Nothing in the request can reach this line.
                    if (apply && keptNote != null && answered == RestOfJob)
                        GiveTheGrant(client, grantKey, name);
                }
            }

            // A READ THAT THREW SAYS IN A FIELD THAT ITS MODEL WAS COUNTED
            // UNCHANGED, as an answered read does: ReadChangedModel found no
            // change before this line was reached, so the count stands (5b row
            // 1559). The write path's refusal says whether its rollback held -
            // RevitDispatcher adds that.
            if (threw != null && !writing) return WithCount(threw, counted);
            if (threw != null) return threw;

            // KEPT IS SAID ONLY WHEN REVIT SAID IT. KeepAndWatch answers null
            // when Revit did not report the group committed; until 2026-12-21
            // that was dropped, and the verdict below went on to say "KEPT:
            // Revit accepted the transaction".
            if (keptNote == null) return NotReportedKept(name);

            // EVERY ELEMENT, for the dispatcher's run record. The reply only
            // counts them; the list is what the record is for.
            Elements = described == null ? null : described.ElementsField();

            // Q-89: WITH HOW IT WAS TAKEN BACK, when it was - a dry run, a
            // proof's trial, a Discard - so nothing it left is handed on.
            Remember(name, state, target, bound, client, globals.__heron, ranWith,
                     HeronBindingNote.TakenBack(writing, apply, answered != null, keptNothing));
            var answer = Report(name, state, target, uidoc, app.ActiveUIDocument, bound,
                                globals.__heron);
            if (confirmed != null) answer = confirmed.OnReply(answer);   // D-142

            // D-158: THE WHOLE ID LISTS A CALLER NAMED - only those, only when named.
            answer = WithIds(answer, state, Json.ReadString(request, "sendIds"));

            if (!writing) return WithCount(answer, counted);
            if (ranOutside) answer = CloseAfterTheRun(answer, globals.__heron, app, target,
                                                      request, client, risk);   // D-230
            if (ranOutside) return OutsideVerdict(answer, name, apply, askToKeep, target,
                                                  counted, described);
            var verdict = WithVerdict(answer, apply, name, rolledBack, keptNote, said,
                                      nothingToAsk,
                                      answered != null && answered != Keep && answered != RestOfJob
                                          ? answered : null,
                                      selectionRestored,
                                      notCommitted ? HeronTrial.NotFinished
                                          : apply && goneInAll > 0 ? HeronTrial.MayNotUndo : "",
                                      keptUnderGrant, keptNothing, described,
                                      outsideTheGroup, sendsOut);

            // ROW 5b-2354: NOT WHEN REVIT MAY HAVE EMPTIED ITS UNDO LIST - Undo
            // would then find nothing of this change, or another one.
            if (apply)
            {
                if (goneInAll > 0) RevitUndo.Doubt(target, "that change deleted a view, a type or a "
                    + "family, and Revit can empty its undo list when it does");
            }

            // D-157: WHETHER HERON CAN STILL UNDO WHAT IT JUST KEPT, as the
            // guard holds it now - a field, for the chat's one line.
            if (apply) verdict = WithUndoState(verdict, target);

            // D-156: BEFORE AND AFTER, on a change that was kept or a run nobody
            // was asked about. Never on a Discard: what it would have changed is
            // not what the modeller is looking at.
            string readMode = apply ? HeronReadBack.Selection
                            : answered == null && !keptNothing ? HeronReadBack.DryRun : null;
            if (readMode != null && changedIds != null)
            {
                // ROW 5b-1903, D-196: checked against what the card was handed -
                // the first MostRead of them, and the reply says if there were more.
                var handedTexts = IdTexts(handedIds);
                var handedAll = handedTexts.Count <= HeronReadBack.MostRead;
                if (!handedAll) handedTexts = handedTexts.GetRange(0, HeronReadBack.MostRead);
                verdict = WithReadBack(verdict, HeronReadBack.Compare(readMode, changedIds,
                                                                      readBefore, readAfter)
                                                             .CheckHanded(handedTexts, handedAll,
                                                                          handedPresent));
            }

            // Q-69, D-171: THE SAVE THE FRAGMENT ASKED FOR, done here - after
            // the group's block has closed and the reply above is built, so
            // nothing of Heron's is open in the model and the reply names it as
            // the change was made. After a group Revit reports KEPT, and after a
            // preview whose rollback HELD - the change undone, the save not, and
            // the reply says both. Never after a Discard: a save follows only a
            // Keep. The same for ANOTHER open document and the close of its
            // window (row 5b-1824), which the fragment no longer does in the
            // run. Its own block on the reply says what it did; the two lines
            // below only add fields to it.
            var accountOfIt = new HeronTrial.After(groupKept, described != null && described.Witnessed,
                                             described == null ? 0 : described.Total, goneInAll > 0);
            verdict = SaveAfterTheGroup(verdict, globals.__heron, app, target, name, risk,
                                        sendsOut, apply, accountOfIt,
                                        rolledBack != null && rolledBack.Held, answered);
            // D-197: WHAT ASK TO DELETE OFF LET THROUGH, said on the reply - a
            // delete Revit did not ask about, and a DRAFT's run nobody looked at.
            if (deletedUnasked > 0 && apply) verdict = WithDeleteUnasked(verdict, deletedUnasked,
                described == null ? "" : described.DeletedSays(), goneInAll > 0);
            // ONLY WHEN THEY ARE BACK (row 5b-2354): a rollback that did not
            // hold is the verdict's to say, and "kept, this would delete" - or
            // "made and removed by the change itself" - is not true of it.
            if (deleteAhead != null && !apply && rolledBack != null && rolledBack.Held)
                verdict = WithDeleteAhead(verdict, target, deleteAhead,
                    HeronTrial.DeleteBox(asksInRevit, definitionsGone > 0 && HeronPermissions.AsksBeforeKeeping()));
            if (keptUnasked) verdict = WithUnasked(verdict, apply && groupKept, accountOfIt);
            if (keptUnderGrant != null) return WithGrant(verdict, keptUnderGrant);
            return answered != null ? WithAnswer(verdict, answered, refreshed) : verdict;
        }

        /// <summary>
        /// D-197: a DRAFT's one run kept with no Keep or Discard box, because
        /// the owner's Ask to Delete switch is off. `asked` is false and
        /// `askSkipped` names the switch, so the run record and the try-once
        /// client never read it as the modeller's Keep (D-119's positive case
        /// was a person who had seen the result; here nobody had).
        /// </summary>
        private static string WithUnasked(string answer, bool kept, HeronTrial.After after)
        {
            if (string.IsNullOrEmpty(answer) || !answer.EndsWith("}", StringComparison.Ordinal))
                return answer;

            var said = kept
                ? "Revit did not ask: Ask to Delete is off in Heron's Settings, so this "
                  + "try of the tool was KEPT without the Keep or Discard box. Nobody has looked at "
                  + "it in Revit yet - check it there. "
                  + after.Itself()       // a try that changed nothing is offered no Ctrl+Z
                : "Revit did not ask: Ask to Delete is off in Heron's Settings. Nothing was kept.";

            return answer.Substring(0, answer.Length - 1)
                 + "," + Json.Bool("asked", false)
                 + "," + Json.Str("askSkipped", AskSkippedBySwitch)
                 + "," + Json.Bool("kept", kept)
                 + "," + Json.Str("asking", said) + "}";
        }

        /// <summary>D-197: the value of `askSkipped` - the switch that skipped Revit's box.</summary>
        internal const string AskSkippedBySwitch = "askToDeleteOff";


        /// <summary>
        /// What the last write changed, element by element, as the run
        /// record's `elements` field - or null when the last run was not a
        /// write that got as far as being described. Set by Run, taken by
        /// RevitDispatcher straight after it, on the same thread: every
        /// operation arrives on the Revit API thread, one at a time, which is
        /// what Note below relies on too.
        /// </summary>
        private static string Elements;

        /// <summary>
        /// The element list the last run left, handed over once and cleared,
        /// so the record of one job can never be written under the next.
        /// </summary>
        internal static string TakeElements()
        {
            var taken = Elements;
            Elements = null;
            return taken;
        }

        /// <summary>
        /// Whether any of the job's own code - a setup step or the fragment -
        /// has started to run, and whether it ran with no group open in its
        /// model (D-192). Set by Run and RunScript, read by OutsideStood
        /// straight after Run returns, on the same thread - Elements' rule.
        /// Cleared at the start of every Run, so one job's never reads as the next's.
        /// </summary>
        private static bool CodeRan;
        private static bool RanWithNoGroup;

        /// <summary>
        /// ONE LINE IN THE ADD-IN LOG WHEN A FRAGMENT JOB ENDS - FRAGMENT-ISSUES
        /// 5b row 1110. A long proving run on Revit 2020 grew about 0.27 GB a
        /// job until Revit ran out of memory. 1,529 jobs that compiled a tool added
        /// 208 to 235 MB each and jobs that compiled nothing added none; what held
        /// it was each script's compilation, let go since (HeronScriptEngine.Ready).
        /// Compiled still keeps every script for the Revit session, and on .NET
        /// Framework an assembly is never unloaded. This line puts the two numbers side by side for every job
        /// - how many compiled scripts Heron holds, how many this job added,
        /// and Revit's committed memory before and after - so the log of the
        /// next long run says whether memory grows with the compiles or without
        /// them. It changes nothing and decides nothing, and a number it cannot
        /// read is left out rather than guessed.
        ///
        /// Committed memory is the process's paged memory - the figure the row
        /// measured with Get-Process (PagedMemorySize64), not its working set.
        /// </summary>
        private sealed class MemoryNote : IDisposable
        {
            private readonly string _name;
            private readonly int _compiledBefore;
            private readonly long _committedBefore;

            internal MemoryNote(string name)
            {
                _name = name;
                _compiledBefore = CompiledCount();
                _committedBefore = Committed();
            }

            public void Dispose()
            {
                try
                {
                    var compiled = CompiledCount();
                    var committed = Committed();
                    var line = new StringBuilder("Fragment job '").Append(_name)
                        .Append("' ended: Heron holds ")
                        .Append(compiled.ToString(CultureInfo.InvariantCulture))
                        .Append(" compiled fragment script(s) in this Revit (")
                        .Append(Signed(compiled - _compiledBefore)).Append(" this job)");
                    if (committed >= 0 && _committedBefore >= 0)
                    {
                        line.Append("; Revit's committed memory ")
                            .Append(Megabytes(committed).ToString(CultureInfo.InvariantCulture))
                            .Append(" MB (").Append(Signed(Megabytes(committed) - Megabytes(_committedBefore)))
                            .Append(" MB this job)");
                    }
                    HeronApplication.Log(line.Append(" - row 5b-1110.").ToString());
                }
                catch (Exception)
                {
                    // A note that cannot be written must not cost the job its answer.
                }
            }

            private static int CompiledCount()
            {
                lock (Compiled) { return Compiled.Count; }
            }

            /// <summary>Revit's committed memory in bytes, or -1 when it cannot be read.</summary>
            private static long Committed()
            {
                try
                {
                    using (var revit = System.Diagnostics.Process.GetCurrentProcess())
                        return revit.PagedMemorySize64;
                }
                catch (Exception)
                {
                    return -1;
                }
            }

            private static long Megabytes(long bytes)
            {
                return bytes / (1024L * 1024L);
            }

            private static string Signed(long value)
            {
                return (value >= 0 ? "+" : "") + value.ToString(CultureInfo.InvariantCulture);
            }
        }

        /// <summary>The words every add-in sentence saying the outside work stands starts with.</summary>
        internal const string OutsideStandsMark = "What it did outside the model before";

        /// <summary>
        /// Said of an Admin or Publish job that was refused after its code ran,
        /// when its own message has not said it - FRAGMENT-ISSUES 5b row 1933.
        /// </summary>
        internal const string OutsideStandsSentence =
            OutsideStandsMark + " it was stopped - a file written, a document made, opened, "
            + "saved or closed - still stands: no rollback takes that back. Look at it before "
            + "sending the job again, which would do it a second time.";

        /// <summary>
        /// AN ADMIN OR PUBLISH JOB REFUSED AFTER ITS CODE RAN, SAYING THAT WHAT
        /// IT DID OUTSIDE THE MODEL STANDS - FRAGMENT-ISSUES 5b row 1933. Heron's
        /// clock, a stop, a Revit dialog, the run guard, a throw or a switch
        /// turned off can end such a job part way: its group in the model is
        /// rolled back, or - D-192 - it had none, and a file it wrote or a
        /// document it made, saved or closed is outside both. Until 2026-11-21
        /// the refusal said nothing of that in a field, and the chat's outcome
        /// line read ROLLED BACK, "send it again once what stopped it is fixed"
        /// - which would do the outside part twice.
        ///
        /// Called by RevitOperations for `run_fragment_admin` and
        /// `run_fragment_publish` alone, with Run's reply, before the dispatcher
        /// adds whether a rollback held. A reply from a job whose code never ran
        /// - a binding refused, a compile that failed - is unchanged: nothing
        /// went out of the model. So is every answer that is not a refusal: a
        /// verdict says the same for itself (OutsideVerdict, WithVerdict).
        /// </summary>
        internal static string OutsideStood(string reply)
        {
            if (!CodeRan) return reply;
            return Json.WithOutsideStands(reply, RanWithNoGroup, OutsideStandsSentence,
                                          OutsideStandsMark);
        }

        /// <summary>
        /// The modeller's possible answers to the box (D-119) - and D-138's
        /// fourth, the third link: keep this, and keep the rest of the job
        /// without asking. Keep and RestOfJob are the only two that keep.
        /// NotShown is no answer at all: the box could not be built or shown,
        /// so nobody was asked (row 5b-1991).
        /// </summary>
        private const string Keep = "keep";
        private const string Discard = HeronKeepQuestion.AnswerDiscard;
        private const string Closed = HeronKeepQuestion.AnswerClosed;
        private const string NotShown = HeronKeepQuestion.AnswerNotShown;
        private const string RestOfJob = "keep_rest";

        /// <summary>
        /// D-138: is this change covered by the modeller's "keep the rest of
        /// this job without asking" - the same chat, on the same model, within
        /// ten minutes of its last change? The grant's HH:MM when it is - keep
        /// it with no box - or null, ask. Never a publish and never a DRAFT's
        /// one run: those are asked whatever was granted.
        ///
        /// `askedAgain` is the line the box adds when a grant was in play -
        /// still standing but this is a publish or a DRAFT's one run, or ended
        /// by another chat, another model or ten quiet minutes, and which.
        /// `offerRest` is whether the box may offer the third link at all:
        /// only for a keep from a chat that is not a publish, and only for a
        /// chat and model a grant can be held by.
        ///
        /// A KEEP WITH THE QUESTION OFF - by the button or in heron.config -
        /// ends a grant still held, so turning it on again never finds an old
        /// job's grant waiting.
        ///
        /// It decides by the chat's id and the model's key only. Whether there
        /// is a grant at all is the modeller's click; nothing here reads the
        /// request for it. Called from Run, once, before the box.
        /// </summary>
        private static string UnderTheGrant(string client, string grantKey, bool asking,
                                            bool askToKeep, bool apply, bool sendsOut,
                                            out string askedAgain, out bool offerRest)
        {
            askedAgain = null;
            offerRest = !asking && !sendsOut && HeronKeepGrant.CanHold(client, grantKey);

            if (!asking && !askToKeep)
            {
                if (apply) GrantEnded(HeronKeepGrant.EndedSwitch, HeronKeepGrant.Session.End());
                return null;
            }

            string grantedAt;
            var decided = HeronKeepGrant.Session.Decide(client, grantKey, asking || sendsOut,
                                                        DateTime.UtcNow, out grantedAt);
            askedAgain = HeronKeepGrant.WhyAskedAgain(decided, grantedAt, sendsOut);
            if (HeronKeepGrant.Ends(decided)) GrantEnded(decided, grantedAt);
            return decided == HeronKeepGrant.Covered ? grantedAt : null;
        }

        /// <summary>
        /// A grant ended inside a run: logged, and no longer watched.
        /// Nothing when there was none to end.
        /// </summary>
        private static void GrantEnded(string why, string grantedAt)
        {
            if (grantedAt == null) return;
            HeronApplication.Log(HeronKeepGrant.EndedLine(why, grantedAt));
            HeronApplication.WatchKeepGrant();
        }

        /// <summary>
        /// D-138: the modeller pressed the third link and the change was kept,
        /// so this chat's next changes to this model are kept without the box.
        /// Heron's Settings says so until the grant ends.
        /// </summary>
        private static void GiveTheGrant(string client, string grantKey, string name)
        {
            if (HeronKeepGrant.Session.Give(client, grantKey, DateTime.UtcNow, DateTime.Now))
            {
                HeronApplication.Log("Keep the rest of this job: granted at "
                    + HeronKeepGrant.Session.GrantedAt + " by the modeller, on '"
                    + RevitDispatcher.Clean(name) + "', to chat " + client + ".");
            }
            HeronApplication.WatchKeepGrant();
        }

        /// <summary>The most ids sent for one list named in `sendIds` (D-158).</summary>
        internal const int IdsSentPerList = 5000;

        /// <summary>
        /// The reply with `providesIds` added - D-158: EVERY id of each list the
        /// caller named in `sendIds`, as text, with its total.
        ///
        /// WHY ONLY WHEN NAMED. `Describe` sends a list of ids as its count and
        /// first three, and D-26 keeps it that way: a list of ids is a quantity,
        /// and sending every one on every reply would carry the model in bulk.
        /// A QA check that FAILED needs every failing element to offer Select
        /// in Revit, so it names the one list it holds them in, and that list
        /// alone travels whole - up to IdsSentPerList, its total said beside it,
        /// so a list longer than that is known to be incomplete.
        ///
        /// A LIST OF ElementId, or of elements by their Id; anything else named
        /// is left out rather than guessed at. Run after the fragment, on other
        /// people's objects, so a list that will not be read is left out too.
        /// </summary>
        private static string WithIds(string answer, IList<HeronScriptHost.Variable> state, string asked)
        {
            if (string.IsNullOrEmpty(asked) || state == null || string.IsNullOrEmpty(answer)
                || !answer.EndsWith("}", StringComparison.Ordinal))
                return answer;

            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var part in asked.Split(','))
            {
                var trimmed = part.Trim();
                if (trimmed.Length > 0) names.Add(trimmed);
            }

            var lists = new List<string>();
            foreach (var variable in state)
            {
                if (!names.Contains(variable.Name)) continue;
                object current = null;
                try { current = variable.Value; } catch { continue; }
                if (current is string || current is IDictionary) continue;
                var list = current as ICollection;
                if (list == null) continue;

                try
                {
                    var ids = new List<string>();
                    var total = 0;
                    var notIds = false;
                    foreach (var item in list)
                    {
                        string id = null;
                        var elementId = item as ElementId;
                        if (elementId != null) id = elementId.ToString();
                        else
                        {
                            var element = item as Element;
                            if (element != null)
                            {
                                try { id = element.Id.ToString(); } catch { id = null; }
                            }
                        }
                        if (id == null) { notIds = true; break; }
                        total++;
                        // An ElementId's text is its number, digits and a sign -
                        // nothing JSON needs escaped.
                        if (ids.Count < IdsSentPerList) ids.Add("\"" + id + "\"");
                    }
                    if (notIds) continue;
                    lists.Add("\"" + variable.Name + "\": " + Json.Obj(
                        Json.Num("total", total),
                        "\"ids\": [" + string.Join(", ", ids) + "]"));
                }
                catch { }
            }
            if (lists.Count == 0) return answer;
            return answer.Substring(0, answer.Length - 1)
                 + ",\"providesIds\": {" + string.Join(", ", lists) + "}}";
        }

        /// <summary>
        /// The reply with D-156's `readBack` field added: each changed element's
        /// values before and after. Spliced in as WithGrant splices its fields.
        /// </summary>
        private static string WithReadBack(string answer, HeronReadBack.Compared compared)
        {
            if (compared == null || string.IsNullOrEmpty(answer)
                || !answer.EndsWith("}", StringComparison.Ordinal))
                return answer;
            return answer.Substring(0, answer.Length - 1) + "," + compared.ReplyField() + "}";
        }

        /// <summary>Each id as text, in the order the collection holds them.</summary>
        private static List<string> IdTexts(ICollection<ElementId> ids)
        {
            var text = new List<string>();
            if (ids == null) return text;
            foreach (var id in ids)
            {
                if (id != null) text.Add(id.ToString());
            }
            return text;
        }

        /// <summary>
        /// A change kept under D-138's grant, on the reply: nobody was asked,
        /// and under which grant it was kept. The verdict's own first sentence
        /// says the same in words.
        /// </summary>
        private static string WithGrant(string answer, string grantedAt)
        {
            if (string.IsNullOrEmpty(answer) || !answer.EndsWith("}", StringComparison.Ordinal))
                return answer;

            return answer.Substring(0, answer.Length - 1)
                 + "," + Json.Bool("asked", false)
                 + "," + Json.Bool("keptUnderGrant", true)
                 + "," + Json.Str("grantedAt", grantedAt) + "}";
        }

        /// <summary>
        /// Why this run cannot be offered as Keep or Discard, or null when it
        /// can. Every condition is D-119's, and every refusal returns before
        /// anything is bound, compiled or run.
        ///
        /// No refusal for an unsaved model since D-250: the switch that held
        /// D-121's saved-model refusal is gone.
        /// </summary>
        private static string AskRefusal(string request, UIApplication app, Document target)
        {

            // ONLY A CHANGE TO THE MODEL. A publish writes a file that no
            // rollback unwrites, so Discard would promise what it cannot keep;
            // an admin change keeps its own switch and Article 7's question.
            // The op is the operation registry's word, already gated on it.
            if (!string.Equals(Json.ReadString(request, "op"), "run_fragment_write",
                               StringComparison.Ordinal))
            {
                return Json.Error("ask_needs_change_path",
                    "Keep or Discard is offered only for a change to the model. This is an "
                    + "export or a project setup change, which Discard could not fully take "
                    + "back. Nothing was run.");
            }

            var title = "";
            try { title = target.Title; } catch { }

            // THE MODEL IN FRONT, because the modeller has to SEE what it did
            // before choosing to keep it - and the box can only redraw the
            // view on screen.
            var inFront = false;
            try
            {
                var active = app.ActiveUIDocument;
                inFront = active != null && active.Document != null
                    && active.Document.Equals(target);
            }
            catch { inFront = false; }
            if (!inFront)
            {
                return Json.Error("ask_needs_model_in_front",
                    "\"" + title + "\" is not the model in front, so you could not see what "
                    + "this did before choosing to keep it. Nothing was run. Bring that model "
                    + "to the front and ask again.");
            }

            // NO SAVE ASKED, EVER - D-250. D-121's refusal of an unsaved model
            // became a switch (D-247), OFF at every start (D-248), and then
            // went with its Settings row: the owner, 2026-12-21, after his
            // answer to TQ5. A tool that loops for ever still freezes Revit,
            // and unsaved work is then lost - his to weigh, not Heron's to
            // stop. Only Heron's log says the model was unsaved.
            var path = "";
            var unsaved = true;
            try
            {
                path = target.PathName;
                unsaved = target.IsModified;
            }
            catch { }
            if (string.IsNullOrEmpty(path) || unsaved)
            {
                HeronApplication.Log("Trying a tool once on '"
                    + RevitDispatcher.Clean(title) + "' with "
                    + (string.IsNullOrEmpty(path) ? "no save at all." : "unsaved changes."));
            }

            return null;
        }

        /// <summary>
        /// Show the modeller what the fragment did and ask: keep it, or put
        /// the model back. Returns Keep, Discard or Closed - or null when there
        /// was nothing to ask about. D-119, and D-126 for a keep from a chat.
        ///
        /// MODAL, AND THAT IS BOTH ITS GUARANTEE AND ITS LIMIT. Nothing on the
        /// wire can answer it - only a person at this Revit - and while it is
        /// open the modeller sees the view in front but cannot pan, zoom or
        /// select. So the change is put where they can see it first: what it
        /// added and changed is selected, isolated and zoomed to in the active
        /// view, each set only up to D-60's cap, and only in the model in front.
        ///
        /// IT ASKS AND NEVER DECIDES THE GROUP. Run keeps or rolls back on the
        /// answer, in the one place that first asks the job's dialog watch
        /// again - showing the change can meet a Revit dialog too.
        ///
        /// IN ORDER, AND EACH STEP HAS ITS REASON:
        ///
        ///   1. Stop collecting. Isolating commits a transaction of its own and
        ///      is not part of the change.
        ///   2. Nothing counted, nothing asked - for a keep from a chat only
        ///      (null). A DRAFT's one run is always asked: its Keep is its
        ///      proof's positive case.
        ///   3. Save the modeller's selection, then select and isolate; then
        ///      zoom the view to what is selected, with room round it - the
        ///      owner's ask, 2026-10-18. `putBack` restores the selection and
        ///      the camera, and Run calls it after any rollback (D-60); after a
        ///      Keep the changed elements stay selected and the view stays
        ///      zoomed to them.
        ///   4. REDRAW, or the box would sit over a view showing the model as it
        ///      was. If the redraw fails the box says so, rather than inviting a
        ///      Keep on a picture that may not show the change.
        ///   5. Ask, with the dispatcher waiting for a person and the job's
        ///      dialog watch stood down.
        ///   6. End the isolation INSIDE the group, before it is kept or rolled
        ///      back: a view's state survives a group's rollback (measured for a
        ///      view change, D-115), and ending it after Assimilate would be a
        ///      second undo entry.
        ///
        /// DISCARD IS THE DEFAULT, and so is every way out that is not Keep:
        /// Enter on the default, Escape, and the window's close button.
        ///
        /// D-138 ADDS A THIRD LINK when `offerRest` - "Keep, and keep the rest
        /// of this job without asking" - answered RestOfJob, which keeps like
        /// Keep and lets Run give the grant. Never for a tool being tried once or a
        /// publish. `askedAgain`, when a grant was in play, is said in the box.
        /// `waitsForKeep` is SaveWaitsForKeep's sentence for a save the run
        /// asked to be made after the box, or null - a publish is told that
        /// Keep makes it and Discard does not, never that it is done already
        /// (row 5b-1824).
        /// </summary>
        private static string AskTheModeller(UIApplication app, Document target, string name,
                                             bool triedOnce, bool sendsOut,
                                             RevitChangedSet changed, bool offerRest,
                                             string askedAgain, string waitsForKeep,
                                             out bool refreshed, out Func<bool> putBack)
        {
            refreshed = false;

            // Nothing selected for the question leaves theirs untouched.
            putBack = () => true;

            changed.End();

            // WHETHER TO ASK IS REVIT'S WHOLE COUNT - a view or a type made is a
            // change too. What can be SHOWN is the narrower list below.
            if (!triedOnce
                && !HeronKeepQuestion.Asks(changed.Added.Count, changed.Changed.Count,
                                           changed.Deleted))
            {
                return null;
            }

            var added = Showable(target, changed.Added);
            var altered = Showable(target, changed.Changed);

            UIDocument front = null;
            try { front = app.ActiveUIDocument; } catch { front = null; }
            var inFront = front != null && front.Document != null && front.Document.Equals(target);

            var addedShown = inFront && HeronKeepQuestion.Highlights(added.Count);
            var alteredShown = inFront && HeronKeepQuestion.Highlights(altered.Count);

            View isolatedIn = null;
            Action cameraBack = null;
            if (addedShown || alteredShown)
            {
                var show = new List<ElementId>();
                if (addedShown) show.AddRange(added);
                if (alteredShown) show.AddRange(altered);
                try
                {
                    var theirs = front.Selection.GetElementIds();
                    front.Selection.SetElementIds(show);
                    var shownIn = front;
                    putBack = () => PutSelectionBack(shownIn, theirs);
                    isolatedIn = Isolate(target, front.ActiveView, show);
                }
                catch (Exception ex)
                {
                    // NOT SHOWN IS SAID, NOT GUESSED: the question then tells
                    // the modeller nothing is selected rather than pointing at a
                    // selection that is not there.
                    HeronApplication.Log("Could not show the change on screen: " + ex.Message);
                    addedShown = false;
                    alteredShown = false;
                }

                // ZOOMED TO WHAT IS SELECTED, because the box is modal and a
                // change off screen is one the modeller cannot pan to. The
                // camera goes back through putBack, so every way out but Keep
                // - Discard, Esc, the X, a box that failed, a Revit dialog, a
                // withdrawn switch - puts it back; Keep leaves them looking at
                // what they kept.
                if (addedShown || alteredShown)
                {
                    cameraBack = ZoomTo(front, target, show);
                    if (cameraBack != null)
                    {
                        var selectionBack = putBack;
                        putBack = () => { cameraBack(); return selectionBack(); };
                    }
                }
            }

            try
            {
                if (inFront)
                {
                    front.RefreshActiveView();
                    refreshed = true;
                }
            }
            catch { refreshed = false; }

            // So the dispatcher waits for a person rather than timing out, and
            // the activity banner steps out of the box's way.
            RevitDispatcher.AwaitingModeller();

            var shown = RevitDispatcher.Clean(name);

            // BUILT AND SHOWN UNDER ONE GUARD - row 5b-621. A box that could
            // not be built or shown is not a yes: it is Closed, so Run rolls the
            // group back and puts the selection back, and the isolation below
            // is still ended. Built outside this guard, the first kept change
            // in Revit 2024 threw past both and reached the chat as a raw .NET
            // sentence.
            var result = TaskDialogResult.Cancel;
            var shownToModeller = false;
            try
            {
                var box = new TaskDialog(HeronKeepQuestion.Title)
                {
                    MainInstruction = HeronKeepQuestion.Headline(shown, triedOnce),
                    MainContent = HeronKeepQuestion.Content(
                        shown, target.Title, changed.Added.Count, changed.Changed.Count,
                        changed.Deleted,
                        HeronKeepQuestion.OnScreen(added.Count, altered.Count, inFront,
                                                   addedShown, alteredShown,
                                                   isolatedIn != null, cameraBack != null),
                        sendsOut, triedOnce, refreshed, waitsForKeep)
                        + (string.IsNullOrEmpty(askedAgain) ? "" : "\n\n" + askedAgain),
                    AllowCancellation = true,
                    CommonButtons = TaskDialogCommonButtons.None,
                };
                box.AddCommandLink(TaskDialogCommandLinkId.CommandLink1,
                    HeronKeepQuestion.KeepLink, HeronKeepQuestion.KeepNote(shown));
                box.AddCommandLink(TaskDialogCommandLinkId.CommandLink2,
                    HeronKeepQuestion.DiscardLink, HeronKeepQuestion.DiscardNote);

                // D-138's THIRD LINK, after Discard so the two the box always
                // had keep their places, and Discard stays the default.
                if (offerRest)
                {
                    box.AddCommandLink(TaskDialogCommandLinkId.CommandLink3,
                        HeronKeepGrant.KeepRestLink, HeronKeepGrant.KeepRestNote(shown));
                }

                // DISCARD IS THE DEFAULT, SET ONLY NOW: Revit's setter refuses
                // a button the box does not have yet ("Corresponding button
                // not found"), so set in the initializer it threw every time.
                box.DefaultButton = TaskDialogResult.CommandLink2;

                // HERON NEVER ANSWERS ITS OWN QUESTION: the dialog watch armed
                // around this job stands down while the box is up, so only the
                // modeller can answer it - HeronDialogWatch.HeronAsks.
                using (HeronDialogWatch.HeronAsks())
                {
                    result = box.Show();
                }
                shownToModeller = true;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("The Keep or Discard box could not be built or shown: "
                                     + ex.Message);
                result = TaskDialogResult.Cancel;
            }

            // The box is gone, whatever was pressed (row 5b-2376).
            RevitDispatcher.ModellerAnswered(result == TaskDialogResult.CommandLink1
                || (offerRest && result == TaskDialogResult.CommandLink3));

            if (isolatedIn != null)
            {
                InItsOwnTransaction(target, "Heron: stop showing the change",
                    () => isolatedIn.DisableTemporaryViewMode(TemporaryViewMode.TemporaryHideIsolate));
            }

            if (result == TaskDialogResult.CommandLink1) return Keep;
            if (result == TaskDialogResult.CommandLink2) return Discard;
            if (offerRest && result == TaskDialogResult.CommandLink3) return RestOfJob;

            // ROW 5b-1991: A BOX THAT NEVER APPEARED IS NOT A CLOSED ONE. Both
            // roll back, but only a box the modeller saw can be called theirs.
            return shownToModeller ? Closed : NotShown;
        }

        /// <summary>
        /// The modeller's answer, on the reply beside WithVerdict's. The
        /// verdict's own sentence already says whether the group was kept or
        /// rolled back, from Revit's status; this says WHO decided, so a
        /// reader never takes a Keep for a caller's `apply`.
        /// </summary>
        private static string WithAnswer(string answer, string answered, bool refreshed)
        {
            if (string.IsNullOrEmpty(answer) || !answer.EndsWith("}", StringComparison.Ordinal))
                return answer;

            var said = answered == Keep
                ? "You were asked in Revit and pressed KEEP after seeing the result."
                : answered == RestOfJob
                    ? HeronKeepGrant.ChoseKeepRest()
                    : answered == Discard
                        ? "You were asked in Revit and pressed DISCARD."
                        : answered == NotShown
                            ? "The Keep or Discard box could not be shown in Revit, so you were "
                              + "NOT asked, and nothing was kept."
                            : "You were asked in Revit and closed the box without choosing Keep "
                              + "or Discard, which discards.";

            return answer.Substring(0, answer.Length - 1)
                 + "," + Json.Bool("asked", true)
                 + "," + Json.Str("modellerAnswer", answered)
                 + "," + Json.Bool("kept", answered == Keep || answered == RestOfJob)
                 + "," + Json.Bool("viewRefreshed", refreshed)
                 + "," + Json.Str("asking", said) + "}";
        }

        /// <summary>
        /// Runs the arrangement steps that have to change the model, each in
        /// its own transaction inside the caller's group. Null when they all
        /// ran; a refusal to hand straight back when one did not.
        ///
        /// EACH STEP COMMITS. The next step, and the fragment under test, have
        /// to be able to SEE what this one wrote - a parameter filled by step
        /// two is the thing step three exists to copy. Rolling each step back
        /// would leave the arrangement unmade, which is the defect this method
        /// was written for.
        ///
        /// THE GROUP STILL DECIDES. Committing a step is not keeping it: the
        /// caller assimilates the group on `apply` and rolls it back otherwise,
        /// so a proof run leaves the model exactly as it was, arrangement and
        /// all. That is why they belong in the caller's group rather than in
        /// one of their own.
        ///
        /// A STEP THAT FAILS STOPS EVERYTHING. A half-made arrangement is worse
        /// than none: the fragment under test would run against a model that is
        /// neither what it was nor what was asked for, and report about it with
        /// complete confidence. The group is rolled back before returning,
        /// through RollBackAndCheck like every other rollback, and "the model is
        /// as it was" is said only as far as that checked it.
        /// </summary>
        private static string RunSetupSteps(string request,
                                            HeronFragmentGlobals globals,
                                            Document target,
                                            UIDocument uidoc,
                                            string client,
                                            Dictionary<string, string> runSupplied,
                                            TransactionGroup group,
                                            HeronRollbackWitness.Watch watch,
                                            string label,
                                            HeronFailureNote said,
                                            IList<ElementId> definitions, bool settled)
        {
            var steps = Json.ReadObjectArray(request, "setup");
            if (steps == null || steps.Count == 0) return null;

            // A SETUP STEP RUNS ON THE CALLER'S OWN VALUES, the same ones the
            // fragment under test was given, so what it left is described the
            // same way. Rendered once rather than per step.
            var runRanWith = DescribeSupplied(runSupplied);

            for (var index = 0; index < steps.Count; index++)
            {
                var step = steps[index];

                string stepSource;
                step.TryGetValue("source", out stepSource);
                if (string.IsNullOrEmpty(stepSource))
                {
                    var after = RollBackAndCheck(group, target, watch);
                    return HeronRollbackWitness.Told(Json.Error("setup_no_source",
                        "A setup step was sent with no source, so the arrangement could not "
                        + "be made and nothing was run. This operation runs the C# it is "
                        + "given; it does not read the fragment library itself."), after.Unsaid());
                }

                string stepName;
                if (!step.TryGetValue("name", out stepName) || string.IsNullOrEmpty(stepName))
                    stepName = "(unnamed setup step)";

                // EACH STEP BINDS ITS OWN NEEDS, against the same chain. What
                // step one leaves is what step two binds - that is the whole
                // point of running them in order - so `bound` starts fresh per
                // step while the chain behind it does not.
                var stepBound = new HashSet<string>(StringComparer.Ordinal)
                {
                    "doc", "uidoc", "app"
                };

                var stepNeeds = ReadStepNeeds(step);

                // D-195: A STEP MAY CARRY VALUES OF ITS OWN - a change the
                // server builds from several cards (the Loads panel's Finalize)
                // gives each card the values it would have had sent alone. A
                // step with none binds from the run's values, as before, so
                // every proof's arrangement is unchanged (row 5b-917's rule).
                var stepValues = ReadStepValues(step);
                var supplied = stepValues ?? runSupplied;
                var ranWith = stepValues == null ? runRanWith : DescribeSupplied(stepValues);

                var stepPrologue = "";
                if (stepNeeds != null)
                {
                    string stepBinding;
                    // NO EXPECTATION INSIDE A FRAGMENT. The caller's
                    // expectation is about what THIS fragment consumes on the
                    // way in; a step consumes what the step before it left,
                    // whose `By` is this fragment rather than the producer the
                    // caller named. Re-checking it here would refuse every
                    // multi-step fragment on its second step.
                    //
                    // AND NOT A READ, for the binder's one rule that asks: a
                    // step runs inside the group a write opened, so typed
                    // element ids are refused here as on any write (5b-441).
                    var refusal = BindNeeds(stepNeeds, globals, target, uidoc, stepBound,
                                            client, supplied, null, false,
                                            out stepPrologue, out stepBinding);
                    if (refusal != null)
                    {
                        // "THE MODEL IS AS IT WAS" WAS SAID HERE WITHOUT LOOKING,
                        // and an earlier step may already have committed inside
                        // this group. Now it is the rollback's checked answer.
                        var after = RollBackAndCheck(group, target, watch);
                        return Json.Error("setup_failed",
                            "The arrangement step '" + stepName + "' could not be given what "
                            + "it needs, so nothing was run. " + after.Account()
                            + " " + refusal);
                    }
                }

                object stepScript;
                var compileError = Compile(stepPrologue + stepSource,
                                           PrologueLines(stepPrologue), out stepScript);
                if (compileError != null)
                {
                    var after = RollBackAndCheck(group, target, watch);
                    return Json.Error("setup_failed",
                        "The arrangement step '" + stepName + "' did not compile, so nothing "
                        + "was run. " + after.Account() + " " + compileError);
                }

                using (var stepTransaction = new Transaction(target, label + " - " + stepName))
                {
                    stepTransaction.Start();

                    // THE SAME DISCIPLINE AS THE FRAGMENT'S OWN TRANSACTION, and
                    // for the same reason: a setup step is C# that writes, and
                    // an error in it left to Revit's own handling could delete
                    // elements before the fragment under test ever ran. Named
                    // for the step, so the reader can tell whose warning it was.
                    Discipline(stepTransaction, said, stepName);

                    IList<HeronScriptHost.Variable> stepState;
                    var threw = RunScript(stepScript, globals, stepName, out stepState);
                    if (HeronRunClock.Tripped)
                    {
                        SafeRollBack(stepTransaction);
                        return ClockStopped(stepName, RollBackAndCheck(group, target, watch));
                    }
                    if (threw != null)
                    {
                        SafeRollBack(stepTransaction);
                        return HeronRollbackWitness.Told(threw, RollBackAndCheck(group, target, watch).Unsaid());
                    }

                    // D-195: A STEP THAT DID NOT DO ITS WORK STOPS THE WHOLE
                    // REQUEST. A card that refuses by its own result - a stale
                    // row leaves SET_PARAMETER_VALUES_BY_ID's `applied` false
                    // and writes nothing (Article 12c) - returns normally, and
                    // the next step would run as if it had. A step that names
                    // the result it `requires` is rolled back with the whole
                    // group unless that result is true: the same refusal it
                    // would have given sent alone, and nothing after it runs.
                    var notDone = StepNotDone(step, stepState);
                    if (notDone != null)
                    {
                        SafeRollBack(stepTransaction);
                        var after = RollBackAndCheck(group, target, watch);
                        return HeronRollbackWitness.Told(Json.Error("setup_refused",
                            "The step '" + stepName + "' did not do its work (" + notDone
                            + "), so nothing in this request was kept and no later step ran. "
                            + after.Account()), after.Unsaid());
                    }

                    // ROW 5b-2354: NOT COMMITTED TO BE ROLLED BACK, as for the
                    // fragment's own transaction in Run.
                    if (HeronRunGuard.Policy != null && HeronRunGuard.Policy.Refuses)
                    {
                        SafeRollBack(stepTransaction);
                        return Guarded(null, RollBackAndCheck(group, target, watch).Account());
                    }
                    if (HeronDialogWatch.Refused)
                    {
                        SafeRollBack(stepTransaction);
                        return Stopped(stepName, RollBackAndCheck(group, target, watch));
                    }
                    // REGENERATED FIRST, for the reason TrialGate does it.
                    var unfinished = settled ? null : Regenerated(target);
                    if (unfinished != null)
                    {
                        SafeRollBack(stepTransaction);
                        var after = RollBackAndCheck(group, target, watch);
                        return Json.Error("setup_failed",
                            HeronTrial.NotRegenerated(RevitDispatcher.Clean(stepName), unfinished)
                            + " The fragment under test never ran. " + after.Account(), RefusedByRevit);
                    }
                    if (!settled && AnyGone(target, definitions))
                    {
                        SafeRollBack(stepTransaction);
                        var after = RollBackAndCheck(group, target, watch);
                        return HeronRollbackWitness.Told(Json.Error("setup_refused",
                            (definitions == null ? HeronTrial.NotListed(RevitDispatcher.Clean(stepName))
                                : "The step '" + stepName + "' was not finished: " + HeronTrial.StepCannotBeTried
                                  + ".")
                            + " Nothing in this request was kept and no later step ran. "
                            + after.Account()), after.Unsaid());
                    }

                    if (stepTransaction.Commit() != TransactionStatus.Committed)
                    {
                        return Json.Error("setup_failed",
                            RefusedBy("Revit would not keep the arrangement step '" + stepName
                                      + "', so the fragment under test never ran.",
                                      said, null, RollBackAndCheck(group, target, watch)),
                            WhoRefused(said));
                    }

                    // WHAT IT LEFT, for the step after it and for the fragment
                    // under test. Without this the chain ends at the first
                    // setup step and the arrangement cannot be built up.
                    //
                    // ROW 5b-1743: MARKED AS LEFT INSIDE THIS RUN'S OPEN GROUP,
                    // so a run that stops before its own Remember cannot leave
                    // it to be bound by the next request (Chain.OpenGroup).
                    Remember(stepName, stepState, target, stepBound, client, globals.__heron,
                             ranWith, null, true);

                    // Row 5b-2354: the next step may delete what this one made.
                    if (!settled) definitions = Both(definitions, Definitions(target));
                }
            }

            return null;
        }

        /// <summary>
        /// A setup step's own values - D-195 - read as its needs are, from the
        /// text of the array it carries: {name, value} pairs, as the request's
        /// top-level `values`. Null when the step carries none, and it then
        /// binds from the run's values exactly as before.
        /// </summary>
        private static Dictionary<string, string> ReadStepValues(Dictionary<string, string> step)
        {
            string valuesText;
            if (!step.TryGetValue("values", out valuesText) || string.IsNullOrEmpty(valuesText))
                return null;
            var pairs = Json.ReadObjectArray("{\"values\":" + valuesText + "}", "values");
            if (pairs == null) return null;
            var own = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in pairs)
            {
                string valueName, valueText;
                if (pair.TryGetValue("name", out valueName) && !string.IsNullOrEmpty(valueName)
                    && pair.TryGetValue("value", out valueText))
                    own[valueName] = valueText;
            }
            return own;
        }

        /// <summary>
        /// D-195: why a step that names the result it `requires` did not do its
        /// work - null when it did, or when it names none. The result must be
        /// a bool and true; anything else, or the name not set by the step at
        /// all, is not done. The step's `stale` or `refusedWhy`, when it left
        /// one, is said beside it, so the modeller hears the card's own words.
        /// </summary>
        private static string StepNotDone(Dictionary<string, string> step,
                                          IList<HeronScriptHost.Variable> state)
        {
            string required;
            if (!step.TryGetValue("requires", out required) || string.IsNullOrEmpty(required))
                return null;

            object value = null;
            var found = false;
            string why = null;
            if (state != null)
            {
                foreach (var variable in state)
                {
                    if (variable == null) continue;
                    if (variable.Name == required) { found = true; value = SafeValue(variable); }
                    else if (why == null && (variable.Name == "stale" || variable.Name == "refusedWhy"))
                    {
                        var held = SafeValue(variable);
                        var lines = held as IEnumerable<string>;
                        var said = lines != null && !(held is string)
                            ? string.Join("; ", lines.Take(5).ToArray())
                            : Describe(held);
                        if (!string.IsNullOrEmpty(said) && said != "(null)"
                            && !said.StartsWith("0 item(s)", StringComparison.Ordinal)) why = said;
                    }
                }
            }

            if (found && value is bool && (bool)value) return null;
            return "'" + required + "' is " + (found ? (value == null ? "empty" : value.ToString().ToLowerInvariant())
                                                     : "not set by it")
                   + (why == null ? "" : "; it said: " + why);
        }

        /// <summary>A variable's value, or null if reading it throws.</summary>
        private static object SafeValue(HeronScriptHost.Variable variable)
        {
            try { return variable.Value; }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// A setup step's `needs`, read out of the step rather than the
        /// request. Json.ReadObjectArray reads a named array from a JSON
        /// document; a step arrives already parsed into a flat dictionary, so
        /// its needs come across as the text of that array and are re-read here
        /// rather than parsed a second way.
        /// </summary>
        private static List<Dictionary<string, string>> ReadStepNeeds(
            Dictionary<string, string> step)
        {
            string needsText;
            if (!step.TryGetValue("needs", out needsText) || string.IsNullOrEmpty(needsText))
                return null;
            return Json.ReadObjectArray("{\"needs\":" + needsText + "}", "needs");
        }

        /// <summary>
        /// The references and imports every script compiles with. Through
        /// HeronScriptHost, which names the compiler's types so this file does
        /// not - on a .NET Revit they live in a load context of Heron's own
        /// (row 5b-575), and these Assembly objects are the default context's,
        /// the ones Revit itself runs.
        ///
        /// THE ADD-IN ITSELF IS ONE OF THEM, because the stack guard writes
        /// `global::Heron.Revit.Addin.HeronRunClock.Check();` into every
        /// script. Without it every fragment and the warm-up failed to compile
        /// with CS0400 "The type or namespace name 'Heron' could not be found
        /// in the global namespace" - FRAGMENT-ISSUES row 5b-1000, Revit 2024,
        /// 2026-10-17. The list is HeronFragmentReferences, which the guard's
        /// test host compiles too, so the two cannot drift apart again; only
        /// the Revit API is named here.
        /// </summary>
        private static object BuildOptions()
        {
            return HeronScriptHost.Options(
                HeronFragmentReferences.With(
                    typeof(Document).Assembly,                  // RevitAPI
                    typeof(UIDocument).Assembly),               // RevitAPIUI
                HeronFragmentImports.Namespaces);
        }

        /// <summary>
        /// A throwaway script that touches what a real fragment touches - the
        /// globals, a Revit type, LINQ and a BLOCK-bodied lambda, the shape the
        /// stack guard rewrites (it leaves expression lambdas alone) - so the
        /// warm-up loads the same parts of Roslyn a first
        /// fragment would. It is compiled and emitted, never run.
        /// </summary>
        private const string WarmUpSource =
            "var names = new List<string>();\n" +
            "ElementId none = ElementId.InvalidElementId;\n" +
            "int count = names.Where(n => { return n.Length > 0; }).Count() + (doc == null ? 0 : 1);\n";

        /// <summary>
        /// Pay Roslyn's first-use cost while Revit starts, not on the
        /// modeller's first request.
        ///
        /// WHY. D-56 measured it on Revit 2024: the FIRST fragment after Revit
        /// opened took 5,193 ms to compile and the SECOND different fragment
        /// 757 ms - so about four and a half seconds of that first wait was
        /// Roslyn loading and JIT-compiling itself, not the fragment. Every
        /// Revit restart paid it again, on whatever the modeller asked first.
        ///
        /// ON A BACKGROUND THREAD, AND IT TOUCHES NO REVIT API. Compiling reads
        /// RevitAPI.dll's metadata as a file; it never calls into the model,
        /// so it needs neither Revit's thread nor an open document, and it
        /// cannot hold Revit up while it opens. BelowNormal priority so a
        /// model opening at the same moment wins the CPU.
        ///
        /// NOT PUT IN THE CACHE. The cache is keyed by a fragment's source, and
        /// this source is no fragment's - storing it would only be an entry
        /// nothing can ever hit.
        ///
        /// IT MUST NEVER BE THE REASON HERON DOES NOT START. Everything is
        /// caught and logged; a failed warm-up leaves the first fragment
        /// exactly as slow as it was before this existed, and no worse.
        /// Switched by fragments.warmUp, on by default.
        /// </summary>
        public static void WarmUp(Action<string> log, int operationTimeoutSeconds)
        {
            try
            {
                // NEVER LONGER THAN HALF A REVIT JOB'S OWN LIMIT, and never
                // more than 30 s: a request that waits on a stalled warm-up
                // must still finish inside revit.operationTimeoutSeconds.
                WarmUpPatience = TimeSpan.FromSeconds(
                    Math.Min(30, Math.Max(1, operationTimeoutSeconds / 2)));

                WarmUpFinished.Reset();

                // THE THREAD'S OWN BODY NAMES NO ROSLYN TYPE. An exception on a
                // background thread that nothing catches ends the PROCESS -
                // Revit itself. The Roslyn work is JIT-compiled only when
                // WarmUpBody is called, which is inside this try.
                var thread = new System.Threading.Thread(() =>
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    try
                    {
                        WarmUpBody(log, clock);
                    }
                    catch (Exception failure)
                    {
                        try
                        {
                            log("Fragment warm-up failed after " +
                                clock.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) +
                                " ms, so the first fragment will be slow as before: " + failure.Message);
                        }
                        catch (Exception)
                        {
                            // A log that cannot be written must not take Revit with it.
                        }
                    }
                    finally
                    {
                        WarmUpFinished.Set();
                    }
                });

                thread.IsBackground = true;
                thread.Priority = System.Threading.ThreadPriority.BelowNormal;
                thread.Name = "Heron fragment warm-up";
                thread.Start();
            }
            catch (Exception failure)
            {
                WarmUpFinished.Set();
                log("Fragment warm-up could not start: " + failure.Message);
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(
            System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void WarmUpBody(Action<string> log, System.Diagnostics.Stopwatch clock)
        {
            // The release symbols as well, so the warm-up reads its source the
            // way Compile reads a fragment's - see Compile.
            var guarded = HeronScriptHost.Guard(HeronFragmentSymbols.Prepend(WarmUpSource));
            var errors = new List<string>();
            var script = HeronScriptHost.Compile(
                guarded, BuildOptions(), typeof(HeronFragmentGlobals), errors);

            if (errors.Count > 0)
            {
                log("Fragment warm-up did not compile, so the first fragment will be slow as before: " +
                    string.Join("; ", errors.Take(3)));
                return;
            }

            // Emit as well as compile: a real run emits, and that is Roslyn
            // code a compile alone never JIT-compiles.
            HeronScriptHost.Emit(script);

            // WHICH COMPILER, AND FROM WHERE - row 5b-575. On a .NET Revit
            // this line is the first place a run shows whether Heron compiled
            // on its own Roslyn or on one another add-in loaded.
            log(string.Format(CultureInfo.InvariantCulture,
                "Fragment warm-up compiled and emitted a throwaway script in {0} ms, on {1}.",
                clock.ElapsedMilliseconds, HeronScriptHost.Compiler()));
            SayIfKeptWhole(log);
        }

        /// <summary>
        /// One line in the log, once in a Revit session, when the compiler here
        /// would not give the method a compiled tool runs through, so each tool
        /// is held in memory whole, as before row 5b-1110. The tools run the
        /// same, so without this line nothing would say why Revit's memory
        /// grows. The words and the once are HeronScriptEngine's. Never throws:
        /// a note must not cost a job its answer.
        /// </summary>
        private static void SayIfKeptWhole(Action<string> log)
        {
            try
            {
                var said = HeronScriptHost.KeptWhole();
                if (said != null) log(said);
            }
            catch (Exception)
            {
                // The compiler could not be loaded: the run has said so already.
            }
        }

        /// <summary>
        /// Set while no warm-up is running. A request that arrives mid-warm-up
        /// - bridge.autoConnect starts the pipe straight after OnStartup -
        /// waits on this rather than starting a SECOND cold compile on Revit's
        /// thread, which would pay the whole cost again while fighting the
        /// warm-up for the CPU. Bounded, so a warm-up that hangs costs one
        /// wait and never a stuck Revit.
        /// </summary>
        private static readonly System.Threading.ManualResetEventSlim WarmUpFinished =
            new System.Threading.ManualResetEventSlim(true);

        private static TimeSpan WarmUpPatience = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Compile once, keep it. Returns null on success, or the refusal.
        ///
        /// A COMPILE FAILURE HERE IS NOT THE SAME AS A FAILURE IN THE GATE.
        /// tools/check-fragments-compile.py builds against the reference
        /// assemblies for a release; this builds against the assemblies Revit
        /// has actually loaded. When those two disagree, this one is right -
        /// and the disagreement is worth reporting rather than smoothing over,
        /// because it means the gate is checking something the model is not.
        ///
        /// THIS PARAGRAPH SPENT ITS LIFE ABOVE THE WRONG METHOD. It sat as a
        /// second, adjacent summary in front of RunSetupSteps, which C#
        /// accepts - the last one wins - so it compiled clean while Compile
        /// itself had no documentation at all and RunSetupSteps was headed by
        /// a paragraph about compiling. Nothing catches that; it was found by
        /// reading the file. FRAGMENT-ISSUES section 5b.
        /// </summary>
        private static string Compile(string source, int prologueLines, out object script)
        {
            script = null;

            lock (Compiled)
            {
                if (Compiled.TryGetValue(source, out script)) return null;
            }

            // A warm-up that overran its patience is given up on for good:
            // opening the gate means the NEXT compile does not wait again.
            if (!WarmUpFinished.Wait(WarmUpPatience)) WarmUpFinished.Set();

            object options;
            try
            {
                options = BuildOptions();
            }
            catch (Exception failure)
            {
                return Json.Error("script_options",
                    "Could not set up the script host: " + Innermost(failure).Message);
            }

            // THE CACHE STAYS KEYED ON THE ORIGINAL SOURCE, above and below.
            // The guard is a pure function of it, so keying on the rewritten
            // text would be the same lookup with extra work - and the key has
            // to be the text that arrived, because that is what changes when
            // somebody edits a fragment.cs.
            //
            // Guarded because RunScript's catch cannot catch a stack overflow:
            // the runtime fails fast and takes Revit with it. See
            // HeronStackGuard, which falls back to `source` untouched if it
            // cannot do its job.
            //
            // THE RELEASE SYMBOLS GO IN FIRST, AND BEFORE THE GUARD READS IT.
            // Until 2026-10-09 nothing told Roslyn which Revit this is, so a
            // fragment's `#if REVIT2020` was false on Revit 2020 and its #else
            // - which calls members 2020 has not got - was the code compiled,
            // while tools/check-fragments-compile.py compiled the other branch
            // and reported green (FRAGMENT-ISSUES row 5b-181). The symbols are
            // this add-in's own, as text in front of the script, because the
            // scripting API keeps its parse options internal; and in front of
            // the GUARD as well, which parses the source too and would
            // otherwise guard the branch that is not compiled. They end in
            // `#line 1`, so every line number below - and the prologue offset
            // the reader is told to subtract - is what it was.
            // HeronFragmentSymbols says why each of those holds, and
            // tests/test_fragment_symbols.py shows it on every release.
            //
            // BOTH THROUGH HeronScriptHost, which is where the compiler's
            // types are named - on a .NET Revit in a load context of Heron's
            // own (row 5b-575). The guard parses with that same compiler.
            var guarded = HeronScriptHost.Guard(HeronFragmentSymbols.Prepend(source));

            var errors = new List<string>();
            var candidate = HeronScriptHost.Compile(guarded, options, typeof(HeronFragmentGlobals), errors);

            if (errors.Count > 0)
            {
                // THE LINE NUMBERS ARE NOT THE FRAGMENT'S. The host puts one
                // generated line in front of the snippet for each need it
                // bound, so every error below is that many lines further down
                // than the same error in fragment.cs. Said plainly here
                // because the alternative is somebody reading line 14 of a
                // nine-line fragment and concluding the compiler is wrong.
                var offset = prologueLines == 0 ? "" :
                    " (line numbers include " + prologueLines +
                    " generated line(s) the host put in front of the fragment - " +
                    "subtract " + prologueLines + " to find the line in fragment.cs)";

                return Json.Error("compile_failed",
                    "The fragment did not compile against the assemblies this Revit has loaded: " +
                    string.Join("; ", errors.Take(5)) +
                    (errors.Count > 5 ? " ... and " + (errors.Count - 5) + " more" : "") +
                    offset);
            }

            lock (Compiled)
            {
                Compiled[source] = candidate;
            }

            script = candidate;
            return null;
        }

        /// <summary>
        /// What the fragment left behind.
        ///
        /// A fragment's contract is its `provides` list, and every one of them
        /// is an ordinary local variable in the script. Roslyn hands those
        /// back by name, so the report is read out of the run rather than
        /// being something the fragment had to remember to build.
        /// </summary>
        private static string Report(string name, IList<HeronScriptHost.Variable> state,
                                     Document target, UIDocument uidoc, UIDocument active,
                                     HashSet<string> bound,
                                     IDictionary<string, object> handedIn)
        {
            // THE ANSWER ALWAYS NAMES THE DOCUMENT, and the model it ran
            // against is the first thing on it. A bare result is how somebody
            // acts on an answer that came from a model they were not looking
            // at - and during the first proving run this fragment reported two
            // levels called "Level 1" and "Level 2" from what was plainly not
            // the sample building anybody had in mind. Without the title on
            // the line, that reads as a fact about the project.
            var title = "";
            try { title = target.Title; } catch { }

            // AND ITS IDENTITY, NOT ONLY ITS NAME. A title is what a person
            // reads; it is not what tells two models apart, and this reply was
            // the ONE operation sending the name alone. Every other op sends
            // documentPath and projectKey, so the server's document pin held
            // "project:<uid>" from a read tool and then read "title:Project1"
            // back off every fragment run - two strings, one model - and
            // refused the write naming the SAME model on both sides of its
            // "but". Reported 2026-09-15 against an UNSAVED model, where the
            // path was absent too and nothing could stand in for the key.
            //
            // Read with the same caution as the title above, and for the same
            // reason: this runs AFTER the fragment, and a fragment is other
            // people's code that may have closed the document it was given.
            // A PATH REVIT WILL NOT GIVE IS LEFT OUT, not sent as null: null
            // says this model has no file, and the pin goes by it.
            string path = null;
            try { path = target.PathName ?? ""; } catch { }

            string projectKey = null;
            try { projectKey = RevitOperations.ProjectKey(target); } catch { }

            // AND THE MODEL'S OWN ID, which is what the server files a
            // project's answers under (5b-324, D-113). projectKey above is the
            // TEMPLATE's id, shared by every model made from it.
            string creationGuid = null;
            try { creationGuid = RevitOperations.CreationGuid(target); } catch { }

            var view = "";
            try { view = uidoc == null || uidoc.ActiveView == null ? "" : uidoc.ActiveView.Name; }
            catch { }

            // WHETHER THE MODEL READ IS THE ONE ON SCREEN. When it is not,
            // anything a fragment says about a selection or an active view is
            // about a window nobody is looking at - true, and easy to misread.
            // Asked by Revit's own identity, not by title (row 5b-1927): a
            // model of the same title in front read as "in front".
            var inFront = true;
            try
            {
                inFront = active != null && active.Document != null
                    && active.Document.Equals(target);
            }
            catch { }

            var parts = new List<string>
            {
                Json.Str("ran", name),
                Json.Str("document", title),

                // THE SAME IDENTITY EVERY OTHER OPERATION SENDS, and the half
                // of the guard above that makes it reachable a second time.
                //
                // This path reported the title and nothing else, so
                // DocumentPin.key_of fell to its "title:" fallback and
                // pinned.project_key - which reads only a "project:" key -
                // stayed None. Two consequences, both found 2026-09-15:
                //
                //   * expectProject went out EMPTY on every later call, so the
                //     add-in gate above never ran for a chat whose pin came
                //     from a fragment
                //   * one model pinned "project:..." by another tool and
                //     "title:..." by this one looked like two documents, and
                //     the server refused a model it was already working in
                //
                // Null on a family document, deliberately - see ProjectKey.
                path == null ? null : Json.Str("documentPath", path.Length == 0 ? null : path),
                Json.Str("projectKey", projectKey),
                Json.Str("creationGuid", creationGuid),
                Json.Str("activeView", view),
                Json.Bool("wasActiveDocument", inFront),
            };

            // WHERE THE INPUTS CAME FROM, on the answer itself. A fragment
            // that ran on the selection and one that ran on the previous
            // fragment's output produce the same shape of result, and reading
            // the second as the first is how somebody concludes a filter is
            // broken when it was never consulted.
            if (!string.IsNullOrEmpty(Note)) parts.Add(Json.Str("bound", Note));

            var left = new List<string>();

            foreach (var variable in state)
            {
                // Skip what the host put in. Those are the `needs`, and
                // echoing a whole Document back is neither useful nor small.
                //
                // THIS USED TO NAME THE THREE GLOBALS AND NOTHING ELSE, which
                // was correct exactly as long as the host could bind only
                // three names. The moment it could bind `elements`, the list
                // the host had just handed IN came back OUT under `provides`,
                // reported as something the fragment produced - a filter that
                // did nothing would have looked identical to one that worked.
                // The set is whatever was actually bound for this run - unless
                // the fragment REPLACED it, which is the one case where a bound
                // name is genuinely an output. See StillTheHosts.
                object current = null;
                try { current = variable.Value; } catch { continue; }

                if (bound != null && bound.Contains(variable.Name)
                    && StillTheHosts(handedIn, variable.Name, current)) continue;

                left.Add(Json.Str(variable.Name, Describe(current)));
            }

            parts.Add("\"provides\":{" + string.Join(",", left) + "}");
            parts.Add(Json.Num("providesCount", left.Count));

            // WHAT EACH DICTIONARY HOLDS, BESIDE ITS COUNT. `Describe` renders
            // a dictionary as "N entry(ies)" and nothing else, and it stays
            // byte for byte what it is: every proof record carries that shape
            // and heron_validate._as_count reads it as a quantity. So the
            // entries travel in a field of their own - EVERY entry of each,
            // "key": "value", each side WHOLE to WholeTextLimit characters, as
            // a list's items are below - and the server prints them under the
            // count. Each side was cut at 60 characters, as a summary's sample
            // is, until 2026-11-20 (FRAGMENT-ISSUES row 5b-194, the owner's
            // delegation): DESCRIBE_ELEMENTS writes "Category | Family : Type |
            // id N" and the cut took the id, the one part a modeller asks for. Measured 2026-10-22 on
            // Revit 2020 (session 78736): READ_ELEMENT_PARAMETERS asked for
            // one parameter on four connectors answered `values 4 entry(ies)`
            // and `resolvedFrom 4 entry(ies)`, and not one value reached the
            // chat (FRAGMENT-ISSUES 5b-1325). Only a dictionary that holds
            // something is listed; a value a fragment did not leave as a
            // dictionary is not here, so nothing is sent twice.
            //
            // NO CAP ON HOW MANY (2026-10-28). Until then only the first twelve
            // travelled, and the owner asked for the 38 volume control dampers
            // of a real project with their Equipment Tag: one table took some
            // forty reads in groups of twelve or fewer. A modeller's schedule is
            // the whole list, so the whole list is sent.
            var entries = new List<string>();
            foreach (var variable in state)
            {
                object current = null;
                try { current = variable.Value; } catch { continue; }

                if (bound != null && bound.Contains(variable.Name)
                    && StillTheHosts(handedIn, variable.Name, current)) continue;

                var dictionary = current as IDictionary;
                if (dictionary == null || dictionary.Count == 0) continue;

                // THIS RUNS AFTER THE FRAGMENT, on other people's objects, so
                // a dictionary that will not be read is left out rather than
                // turning a kept change into an error reply. Two keys that
                // read the same - two elements of one name - would be one JSON
                // key twice, so the second is told apart, never left out.
                try
                {
                    var rows = new List<string>();
                    var keys = new HashSet<string>();
                    foreach (DictionaryEntry pair in dictionary)
                    {
                        var keyed = pair.Key as Element;
                        string id = null;
                        try { id = keyed == null ? null : keyed.Id.ToString(); }
                        catch { }
                        var key = Json.FreshKey(keys, Named(pair.Key, WholeTextLimit), id);
                        var held = pair.Value;
                        var shown = held is IDictionary || (held is ICollection && !(held is string))
                            ? Describe(held)
                            : Named(held, WholeTextLimit);
                        rows.Add(Json.Str(key, shown));
                    }
                    if (rows.Count > 0)
                        entries.Add("\"" + variable.Name + "\":" + Json.Obj(rows.ToArray()));
                }
                catch { }
            }
            if (entries.Count > 0)
                parts.Add("\"providesEntries\":{" + string.Join(",", entries) + "}");

            // WHAT A LIST OF SENTENCES SAYS, IN FULL, BESIDE ITS SUMMARY (row
            // 5b-1467). `Describe` renders a list as "N item(s) [a, b, c, ...]",
            // its first three items each cut at 60 characters, and it stays
            // byte for byte what it is - every proof record carries that shape
            // and heron_validate._as_count reads it. So a list of TEXT whose
            // summary hid something - more than three items, or one longer
            // than 60 - travels whole in a field of its own, as numbered
            // entries, and the server prints each under the count. Measured
            // 2026-11-07, Revit 2024: APPLY_VISUAL_PRESET's finding "Replaced
            // what '{3D}' had: Visual Style Hidden Line -> Realis..." - the one
            // sentence MQ5 checks - never left Revit. Lists of strings, and
            // lists of elements by name while they hold 100 or fewer; a longer
            // list of elements, or any list of ids, is a quantity, and sending
            // every name would carry the model in bulk (D-26).
            const int itemsSentPerList = 100;
            var itemLists = new List<string>();
            foreach (var variable in state)
            {
                object current = null;
                try { current = variable.Value; } catch { continue; }

                if (bound != null && bound.Contains(variable.Name)
                    && StillTheHosts(handedIn, variable.Name, current)) continue;

                if (current is string || current is IDictionary) continue;
                var list = current as ICollection;
                if (list == null || list.Count == 0) continue;

                // Run after the fragment, on other people's objects, as the
                // entries above are: a list that will not be read is left out.
                try
                {
                    var rows = new List<string>();
                    var hidden = list.Count > 3;
                    var allText = true;
                    foreach (var item in list)
                    {
                        var text = item as string;
                        // A LIST OF ELEMENTS BY NAME TOO, ONLY WHILE IT IS SHORT
                        // (2026-11-07, issue #799 item 5): FIND_VIEWS leaves its
                        // views as elements, so "14 item(s) [L1 - Architectural,
                        // ...]" stopped at three names. Up to 100 elements send
                        // their names whole; a longer list is a quantity and
                        // stays its count, so a 6,000-element selection never
                        // floods a reply (D-26).
                        var element = item as Element;
                        if (text == null && element != null && list.Count <= itemsSentPerList)
                        {
                            try { text = element.Name; } catch { text = null; }
                            if (string.IsNullOrEmpty(text)) text = element.GetType().Name;
                        }
                        if (text == null) { allText = false; break; }
                        if (text.Length > 60) hidden = true;
                        if (rows.Count < itemsSentPerList)
                            rows.Add(Json.Str((rows.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                                text.Length > WholeTextLimit ? text.Substring(0, WholeTextLimit) + "..." : text));
                    }
                    if (allText && hidden && rows.Count > 0)
                        itemLists.Add("\"" + variable.Name + "\":" + Json.Obj(rows.ToArray()));
                }
                catch { }
            }
            if (itemLists.Count > 0)
                parts.Add("\"providesItems\":{" + string.Join(",", itemLists) + "}");

            return Json.Ok(parts.ToArray());
        }

        /// <summary>
        /// Is this variable STILL the object the host handed in?
        ///
        /// THE TEST IS IDENTITY, NOT NAME, and that is the whole point. Both
        /// the answer and the chain skip what the host put in - echoing a
        /// Document back is useless, and a filter that did nothing must not
        /// look like one that worked by handing its own input back as output.
        ///
        /// But skipping by NAME made the opposite mistake, and it was worse.
        /// A filter fragment narrows by REASSIGNING its input - `elements =
        /// remaining;` is how all 31 of them end. Skipping the name threw that
        /// away: find-untagged-elements narrowed 625 to 560, and the next
        /// fragment in the chain counted 625, having fallen back to the raw
        /// selection. Silently. A chain of "find the untagged ones, then tag
        /// them" would have tagged all 625, including the 65 already tagged.
        /// Found by running two fragments in one chain, 2026-09-08.
        ///
        /// Identity separates the two cases exactly: untouched means the same
        /// object, so it is still the host's and is skipped; replaced means a
        /// new one, which is precisely what the fragment produced.
        /// </summary>
        private static bool StillTheHosts(IDictionary<string, object> handedIn,
                                          string name, object value)
        {
            if (handedIn == null) return false;
            object original;
            if (!handedIn.TryGetValue(name, out original)) return false;
            return ReferenceEquals(original, value);
        }

        /// <summary>
        /// What a read run is measured by, before and after - row 5b-350.
        ///
        /// THE READ PATH'S GUARANTEE WAS ONE SENTENCE: no transaction is open,
        /// so Revit refuses every change. On 2026-10-06 a read run of
        /// place-nested-family reported that very refusal - "Attempt to modify
        /// the model outside of transaction" - and a real AngleBar instance
        /// stayed in the family each time, twice. Why it survives is not
        /// established (NEEDS-CHECKING CP1). So the sentence is no longer taken
        /// on trust: the model is counted, and a run that moved the count is
        /// never answered as a read.
        ///
        /// WHAT IT CAN SEE. An element that appeared or disappeared, placed or
        /// a type, and a model Revit had not marked changed that it marks
        /// changed afterwards. WHAT IT CANNOT: an element edited in place in a
        /// model that was already unsaved, and any document other than the one
        /// the fragment ran in - a family opened by EditFamily is its own
        /// document. Said here so that a clean measurement is read as "nothing
        /// appeared", not as "nothing happened".
        ///
        /// Two element counts each way. Measured as cheap enough on the
        /// strength of count_elements, which makes the same count on every
        /// proof; a model where it is not would show it here first.
        /// </summary>
        private sealed class ReadFootprint
        {
            public long Placed;
            public long Types;
            public bool Modified;

            public static ReadFootprint Of(Document doc)
            {
                return new ReadFootprint
                {
                    Placed = new FilteredElementCollector(doc)
                        .WhereElementIsNotElementType().GetElementCount(),
                    Types = new FilteredElementCollector(doc)
                        .WhereElementIsElementType().GetElementCount(),
                    Modified = doc.IsModified,
                };
            }
        }

        /// <summary>
        /// The refusal for a read run that changed the model, or null when the
        /// second measurement agrees with the first AND Revit committed no
        /// transaction in that model while it ran (`heard`, row 5b-977 - the
        /// one change the counts cannot see: an edit to existing elements of a
        /// model already marked changed). Only `Events` is read, as
        /// OutsideChangedModel reads it: an event whose content could not be
        /// read may not have been this model's.
        ///
        /// IT OUTRANKS WHATEVER THE FRAGMENT SAID, a throw included. In row
        /// 5b-350 the fragment's own answer was Revit's refusal, which reads as
        /// "nothing happened" - the one sentence that must not reach the chat
        /// when an element is sitting at the origin. The fragment's words are
        /// kept, after the change.
        ///
        /// NOTHING IS UNDONE HERE, AND THE REPLY DOES NOT PRETEND OTHERWISE.
        /// No transaction recorded the change, so there may be no undo step for
        /// it - in 5b-350 both instances were deleted by hand. Whether wrapping
        /// the read in a TransactionGroup and rolling it back would remove such
        /// an element is CP1's second question; D-115 keeps "nothing on the
        /// read path opens a transaction", so it is not done on a guess.
        /// </summary>
        private static string ReadChangedModel(string name, Document target,
                                               ReadFootprint before,
                                               HeronChangeReport.Described heard,
                                               string threw)
        {
            if (!target.IsValidObject)
            {
                return Json.Error("read_unverified",
                    "'" + name + "' ran as a read, and the model it ran in is no longer open, "
                    + "so Heron cannot say whether the run changed it. Its answer is not given.");
            }

            var after = ReadFootprint.Of(target);
            var placed = after.Placed - before.Placed;
            var types = after.Types - before.Types;
            var marked = !before.Modified && after.Modified;

            // ROW 5b-977: a transaction the read committed in this model, which
            // the counts above cannot see when it only edits existing elements
            // of a model already marked changed.
            var commits = heard == null ? 0 : heard.Events;
            if (placed == 0 && types == 0 && !marked && commits == 0) return null;

            var what = new List<string>();
            if (placed != 0) what.Add(Moved(placed, "element"));
            if (types != 0) what.Add(Moved(types, "type"));
            if (commits != 0)
                what.Add("Revit committed " + commits.ToString(CultureInfo.InvariantCulture)
                         + " transaction(s) in it");
            if (marked) what.Add("Revit now marks the model as changed");

            var title = "";
            try { title = target.Title; } catch { }

            var message = new StringBuilder()
                .Append("THIS READ CHANGED THE MODEL: ").Append(string.Join("; ", what))
                .Append(" in \"").Append(title).Append("\" while '").Append(name)
                .Append("' ran with no transaction of Heron's open. A read must leave the model as ")
                .Append("it was, so its answer is not given (FRAGMENT-ISSUES rows 5b-350 and 5b-977). ")
                .Append(commits != 0
                    ? "The read opened and committed a transaction of its own, so Revit's undo "
                      + "list may hold it - look at the model, and undo it there or put it right "
                      + "by hand. The card needs correcting."
                    : "No transaction recorded this, so Undo may not take it back - "
                      + "look at the model and remove what appeared by hand.");

            var said = threw == null ? null : Json.ReadString(threw, "message");
            if (!string.IsNullOrEmpty(said)) message.Append(" The run itself said: ").Append(said);

            // Json.Error, then the counts: one way of writing a refusal in
            // the add-in, which is the way heron_failure's table is checked.
            var refusal = Json.Error("read_changed_model", message.ToString());
            return refusal.Substring(0, refusal.Length - 1)
                + ", " + Json.Str("document", title)
                + ", " + Json.Num("elementsAppeared", placed)
                + ", " + Json.Num("typesAppeared", types)
                + ", " + Json.Num("transactionsCommitted", commits)
                + ", " + Json.Bool("markedChanged", marked) + "}";
        }

        /// <summary>
        /// D-192: whether a job that ran with no group open in its model
        /// changed that model after all - by the read's count (row 5b-350) and
        /// by any transaction Revit committed in it while the job ran. Null when
        /// it is as it was. A refusal otherwise, said loudly: with no group,
        /// Heron had nothing to roll it back with, and the card broke a promise.
        /// </summary>
        private static string OutsideChangedModel(string name, Document target,
                                                  ReadFootprint before,
                                                  HeronChangeReport.Described described,
                                                  string threw)
        {
            if (!target.IsValidObject)
            {
                return Json.Error("changed_outside_group",
                    "'" + name + "' ran with no transaction group open in the model it was "
                    + "aimed at (D-192), and that model is no longer open, so Heron cannot say "
                    + "whether the run changed it. Look at the model before trusting it.");
            }

            var after = ReadFootprint.Of(target);
            var placed = after.Placed - before.Placed;
            var types = after.Types - before.Types;
            var marked = !before.Modified && after.Modified;
            var commits = described == null ? 0 : described.Events;
            if (placed == 0 && types == 0 && !marked && commits == 0) return null;

            var what = new List<string>();
            if (placed != 0) what.Add(Moved(placed, "element"));
            if (types != 0) what.Add(Moved(types, "type"));
            if (commits != 0)
                what.Add("Revit committed " + commits.ToString(CultureInfo.InvariantCulture)
                         + " transaction(s) in it");
            if (marked) what.Add("Revit now marks the model as changed");

            var title = "";
            try { title = target.Title; } catch { }

            var message = new StringBuilder()
                .Append("THIS CHANGED THE MODEL IT SAID IT WOULD NOT TOUCH: ")
                .Append(string.Join("; ", what)).Append(" in \"").Append(title)
                .Append("\" while '").Append(name).Append("' ran with no transaction group open ")
                .Append("there (").Append(NoGroupNeed).Append(", D-192). Heron had no group to ")
                .Append("roll it back with, so Undo may or may not take it back - look at the ")
                .Append("model and put right what changed by hand. The card needs correcting.");

            var said = threw == null ? null : Json.ReadString(threw, "message");
            if (!string.IsNullOrEmpty(said)) message.Append(" The run itself said: ").Append(said);

            var refusal = Json.Error("changed_outside_group", message.ToString());
            return refusal.Substring(0, refusal.Length - 1)
                + ", " + Json.Str("document", title)
                + ", " + Json.Num("elementsAppeared", placed)
                + ", " + Json.Num("typesAppeared", types)
                + ", " + Json.Num("transactionsCommitted", commits)
                + ", " + Json.Bool("markedChanged", marked) + "}";
        }

        /// <summary>D-192: what the run guard's refusal says of the model it was aimed at.</summary>
        private const string OutsideNothingHere =
            "It ran with no transaction group open in the model it was aimed at, which it changes "
            + "nothing in, and Heron counted that model before and after it - nothing in it was "
            + "changed. What it did outside the model before it was stopped stands.";

        /// <summary>D-192: a job with no group that Heron's clock or a stop ended part way.</summary>
        private static string OutsideStopped(string name)
        {
            var said = "'" + name + "' " + HeronRunClock.Why + " " + OutsideNothingHere;
            if (HeronRunClock.StoppedByPerson)
                return Json.Error("stopped_mid_run", said + " " + HeronStop.StaysStopped);
            return Json.Error("ran_too_long", said);
        }

        /// <summary>
        /// D-192: the verdict of a job that ran with no group open in its model -
        /// the fields WithVerdict writes, said of what is true here. Kept (sent
        /// with apply): `verdictKind` "kept", with no undo entry and nothing
        /// asked, because nothing in the model changed. Not kept (a proving
        /// tool's run): "rolledBack" with `outsideStands`, row 5b-1594's shape -
        /// and `rolledBack` true means the model is as it was BY COUNT, since no
        /// group existed to report a rollback (`rollbackReported` false).
        /// `ranOutsideTheModel` says which, for every reader.
        /// </summary>
        private static string OutsideVerdict(string answer, string name, bool applied,
                                             bool askToKeep, Document target,
                                             ReadFootprint counted,
                                             HeronChangeReport.Described described)
        {
            if (string.IsNullOrEmpty(answer) || !answer.EndsWith("}", StringComparison.Ordinal))
                return answer;

            var title = "";
            try { title = target.Title; } catch { }
            var measured = "Heron counted \"" + title + "\" before and after it"
                + (counted == null ? ""
                   : " - " + counted.Placed.ToString(CultureInfo.InvariantCulture)
                     + " element(s) both times -")
                + " and Revit committed nothing in it, so nothing in that model was changed.";
            const string outside = "a file written, a document made, opened, saved or closed";

            var who = "'" + name + "'";
            string verdict, kind, brief;
            if (applied)
            {
                verdict = who + " RAN OUTSIDE THE MODEL. It works only outside \"" + title
                        + "\", so it ran with no transaction group open there (" + NoGroupNeed
                        + ", D-192). " + measured + " There is no undo entry for it in \"" + title
                        + "\" and nothing there to keep or discard"
                        + (askToKeep ? ", so Revit did not ask" : "")
                        + ". What it did outside the model - " + outside + " - is done, and no "
                        + "undo takes it back.";
                kind = "kept";
                brief = who + " ran outside \"" + title + "\" and changed nothing in it. "
                      + "What it did outside is done, and no undo takes it back (D-192).";
            }
            else
            {
                verdict = "A ROLLBACK CANNOT TAKE ALL OF THIS BACK. " + who + " ran for real "
                        + "with no transaction group open in \"" + title + "\" (" + NoGroupNeed
                        + ", D-192), so there was nothing there to roll back. " + measured
                        + " What it did outside the model - " + outside + " - STILL STANDS, and "
                        + "no undo takes it back. The counts above are what it actually did. Do "
                        + "not send it again with apply to keep it: that would do the outside "
                        + "part a second time.";
                kind = "rolledBack";
                brief = null;
            }

            var fields = new List<string>
            {
                Json.Str("verdictKind", kind),
                Json.Str("verdictShort", brief),
            };
            if (described != null) fields.AddRange(described.ReplyFields());

            return answer.Substring(0, answer.Length - 1)
                 + "," + Json.Bool("applied", applied)
                 + "," + Json.Bool("rolledBack", !applied)
                 + "," + Json.Bool("rollbackReported", false)
                 + "," + Json.Bool("outsideStands", !applied)
                 + "," + Json.Bool("ranOutsideTheModel", true)
                 + "," + Json.Num("elementsCounted", counted == null ? 0 : counted.Placed)
                 + "," + Json.Num("warnings", 0)
                 + "," + Json.Arr("warningsDismissed", new List<string>())
                 + "," + Json.Str("verdict", verdict)
                 + "," + string.Join(",", fields) + "}";
        }

        /// <summary>
        /// A clean read's answer, carrying the count it was measured by.
        ///
        /// SO "NOTHING WAS CHANGED" IS SAID FROM A MEASUREMENT. The chat's
        /// revit_read said it on every answer, on the strength of no
        /// transaction being open - the sentence row 5b-350 broke. With this
        /// field the server can say the model was counted; without it, it is
        /// talking to an add-in that never counted, and must not.
        /// </summary>
        private static string WithCount(string answer, ReadFootprint counted)
        {
            if (counted == null || string.IsNullOrEmpty(answer)
                || !answer.EndsWith("}", StringComparison.Ordinal))
                return answer;

            return answer.Substring(0, answer.Length - 1)
                 + "," + Json.Num("elementsCounted", counted.Placed) + "}";
        }

        /// <summary>"1 element appeared", "2 types disappeared".</summary>
        private static string Moved(long delta, string noun)
        {
            var count = Math.Abs(delta);
            return count.ToString(CultureInfo.InvariantCulture) + " " + noun
                + (count == 1 ? "" : "s") + (delta > 0 ? " appeared" : " disappeared");
        }

        /// <summary>
        /// Run the compiled script, or return the refusal. Pulled out because
        /// the write path needs it INSIDE a transaction and the read path
        /// needs it outside one, and a second copy would be the half that
        /// drifts.
        /// </summary>
        private static string RunScript(object script, HeronFragmentGlobals globals,
                                        string name, out IList<HeronScriptHost.Variable> state)
        {
            state = null;

            // FROM HERE THE JOB'S OWN CODE HAS RUN, whatever it returns - what
            // an Admin or Publish job did outside the model may stand (row 5b-1933).
            CodeRan = true;
            try
            {
                // The fragments never await, so this completes inline on the
                // Revit API thread - which is where it has to run. If a
                // fragment ever does await, this is the line that will deadlock
                // and the reason will not be obvious.
                //
                // TIMED, AND ONLY HERE (D-129). The checks HeronStackGuard put
                // in count while the script runs and at no other moment - see
                // HeronRunClock for why what is read after it stays untimed.
                using (HeronRunClock.Watch())
                {
                    state = HeronScriptHost.Run(script, globals);
                }
                return null;
            }
            catch (Exception failure)
            {
                // THE TOOL'S OWN REFUSAL, in its own words (issue #2266) - only
                // when the exception carries the mark HeronStackGuard put on
                // the tool's own throw. The code stays `fragment_threw`: the
                // rollback, the outcome line and an older chat side all go by
                // it, and all of it is as true of a refusal. What it was is
                // the field beside it.
                var refused = HeronToolRefusal.Words(failure);
                if (refused != null)
                    return Json.Error("fragment_threw", "'" + name + "' refused: " + refused, RefusedByTool);

                // A fragment that throws is a finding, not a crash. The message
                // is Revit's own and is far more use than "it failed".
                return Json.Error("fragment_threw",
                    "'" + name + "' threw while running: " + Innermost(failure).Message);
            }
            finally
            {
                // After every run, because the warm-up may not have got this far.
                SayIfKeptWhole(HeronApplication.Log);
            }
        }

        /// <summary>
        /// The refusal for a job a Revit dialog stopped, or null when none
        /// did. `rolledBack` is null on the read path, where no transaction
        /// was open and the count before and after found nothing moved - it
        /// is asked only after that count (row 5b-350); otherwise it is what
        /// SafeRollBack reported, and the sentence says the model is as it
        /// was ONLY when Revit confirmed it - WithVerdict's rule.
        /// </summary>
        private static string DialogRefusal(string name, bool? rolledBack)
        {
            var met = HeronDialogWatch.Armed;
            if (met == null || !met.Refused) return null;

            var outcome = rolledBack == null ? HeronDialogNote.Outcome.ReadOnly
                        : rolledBack.Value   ? HeronDialogNote.Outcome.RolledBack
                        :                      HeronDialogNote.Outcome.RollbackUnconfirmed;
            return met.Refusal("'" + name + "'", outcome);
        }

        /// <summary>
        /// A dialog refusal from a job that changes nothing in its model, with
        /// what the tool had read beside it (row 5b-2296,
        /// HeronDialogNote.WithCardAnswer). Not on the write path: there the
        /// rollback has undone what the values describe. Never throws - a tool
        /// that a Cancel stopped half way may have left anything.
        /// </summary>
        private static string WithWhatItRead(string refusal, string name,
                                             IList<HeronScriptHost.Variable> state, Document target,
                                             UIDocument uidoc, UIApplication app, HashSet<string> bound,
                                             IDictionary<string, object> handedIn, string threw)
        {
            try
            {
                var values = new List<KeyValuePair<string, string>>();
                string answer = null;
                if (state != null)
                {
                    foreach (var variable in state)
                    {
                        object value = null;
                        try { value = variable.Value; } catch { continue; }
                        if (bound != null && bound.Contains(variable.Name)
                            && StillTheHosts(handedIn, variable.Name, value)) continue;

                        // WHAT SAYS SOMETHING ON ITS OWN: words, a number, a yes
                        // or no, a list by its count. A helper of the script's -
                        // a function, a filter - says nothing to anybody.
                        var plain = value is string ? ((string)value).Trim().Length > 0
                            : value is ICollection || value is Element
                              || (value != null && (value.GetType().IsPrimitive || value is Enum));
                        if (!plain) continue;
                        values.Add(new KeyValuePair<string, string>(variable.Name,
                            value is ICollection ? Describe(value) : Named(value, 200)));
                    }
                    answer = Report(name, state, target, uidoc, app.ActiveUIDocument, bound, handedIn);
                }
                return HeronDialogNote.WithCardAnswer(refusal, answer, values,
                    threw == null ? null : Json.ReadString(threw, "message"));
            }
            catch (Exception ex)
            {
                HeronApplication.Log("What a stopped tool had read could not be added: " + ex.Message);
                return refusal;
            }
        }

        /// <summary>
        /// The dialog refusal after the rollback check, or null when no dialog
        /// stopped the job. Its own words already say whether Revit confirmed
        /// the rollback, from `Held`; what it is handed beyond that is what the
        /// check found - a rollback Revit reported whose additions still stand,
        /// and the last kept job's loss.
        /// </summary>
        private static string Stopped(string name, HeronRollbackWitness.Outcome after)
        {
            var refusal = DialogRefusal(name, after.Held);
            if (refusal == null) return null;
            return HeronRollbackWitness.Told(refusal,
                after.Reported && !after.Held ? after.Unsaid() : after.Also());
        }

        /// <summary>
        /// Roll a write job's group back, check what that left, and say it -
        /// THE ONE WAY ANY GROUP IN HERON IS ROLLED BACK - this file's write
        /// path, RevitWrite's move and RevitCapture's picture, which is never
        /// kept. tests/test_rollback_witness.py fails a file that opens a
        /// group and rolls it back any other way.
        ///
        /// SafeRollBack answers Revit's status. Then these are looked for
        /// again, because section 1c showed that status and the model can
        /// disagree (HeronRollbackWitness has the reasoning):
        ///
        ///   what WAS THERE before  the whole model, by id: any not there now,
        ///                          and it did not hold (row 5b-2354)
        ///
        ///   what THIS job added    any still standing, and it did not hold
        ///   what THIS job changed  of what it was handed or selected, any
        ///                          value not reading as it did before the job,
        ///                          and it did not hold (A16b)
        ///   what the LAST KEPT     any gone, and this rollback took earlier
        ///   job made               committed work with it - said once, then
        ///                          forgotten
        ///
        /// NEVER THROWS, for the reason SafeRollBack never does: it runs where a
        /// real error is already being reported. A witness that fails answers
        /// Revit's status alone, which is what every caller had before.
        /// </summary>
        internal static HeronRollbackWitness.Outcome RollBackAndCheck(TransactionGroup group,
                                                                      Document doc,
                                                                      HeronRollbackWitness.Watch watch)
        {
            // WHAT THE JOB CHANGED, read while its work is still in the model -
            // the elements read before it started, read again (A16b). Nothing
            // to read for a watch given no "before", which is every watch
            // outside this file's write path.
            try
            {
                if (watch != null && watch.ReadBeforeCount > 0) watch.ReadDuring(Reader(doc));
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Rollback check could not read the change: " + ex.Message);
            }

            var reported = SafeRollBack(group);
            HeronRollbackWitness.Outcome after;
            try
            {
                after = Witness.RolledBack(watch, reported, Resolver(doc), Reader(doc), () =>
                {
                    var now = ModelIds(doc);
                    return now == null ? null : now.Keys;
                });
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Rollback check could not run: " + ex.Message);
                // A check that did not run is not a check that passed.
                after = new HeronRollbackWitness.Outcome(reported) { NotCompared = true };
            }

            // D-157: A ROLLBACK THAT DID NOT HOLD, OR THAT TOOK KEPT WORK WITH
            // IT, leaves Revit's undo list in a state Heron cannot vouch for -
            // this job's commits were heard as its own and covered nothing. So
            // the undo guard stops saying an older keep is next (row 5b-1607).
            if (!after.Held || after.Lost > 0)
            {
                RevitUndo.Doubt(doc, "a rollback of Heron's job"
                    + (watch == null ? "" : " '" + watch.Job + "'")
                    + (after.Held ? " took earlier kept work with it" : " did not hold"));
            }

            // AND THE JOB IS TOLD, so a refusal after it says in fields whether
            // it held, not only in words (5b row 1559, RevitDispatcher).
            RevitDispatcher.NoteRollback(after.Held, after.Reported);
            return after;
        }

        /// <summary>
        /// Assimilate a write job's group - one undo step, Golden Rule 16 - and
        /// keep what it added as the work the next rollback must not take. The
        /// one place a group is assimilated, as RollBackAndCheck is the one
        /// place one is rolled back.
        ///
        /// ONLY A GROUP REVIT SAYS IT COMMITTED IS WATCHED. Returns what the
        /// start of the job found to say about the job kept before it - "" when
        /// nothing - or NULL when Revit did not report the group committed: the
        /// caller must not then say the change was kept (NotReportedKept).
        ///
        /// `counted` IS HOW MANY ELEMENTS REVIT COUNTED ADDED, CHANGED OR
        /// DELETED IN THE JOB, and `read` whether every change it reported was
        /// read - for the undo guard (D-157, row 5b-1603). A job Revit counted
        /// nothing in left no undo entry Heron can vouch for: one that runs
        /// with no transaction (`noTransactionOpen`), or a MODIFY that changed
        /// nothing. Telling the guard "kept" for those made the next Undo take
        /// whatever the modeller did before it.
        ///
        /// `chat` IS THE CHAT WHOSE REQUEST KEPT IT (Q-88) - the request's
        /// conversation, through HeronConversation.ChatOf. Only that chat is
        /// sent Undo for it; every other is refused, and Ctrl+Z still works.
        ///
        /// AND THE RUN THAT KEPT IT, for the Activity pane's Undo (row
        /// 5b-1741): the workflow id of the job Revit's thread is running, the
        /// id its run record carries - read here, where every keep is made, so
        /// neither caller has to pass it.
        /// </summary>
        internal static string KeepAndWatch(TransactionGroup group, Document doc,
                                            HeronRollbackWitness.Watch watch,
                                            int counted, bool read, string chat)
        {
            if (group.Assimilate() != TransactionStatus.Committed)
            {
                // Neither kept nor rolled back, as far as Revit said: what is
                // on the undo list now is not something Heron can vouch for.
                RevitUndo.Doubt(doc, "Revit did not report Heron's job"
                    + (watch == null ? "" : " '" + watch.Job + "'") + " kept");
                return null;
            }

            // D-157: WHAT THE GUARD IS TOLD OF THIS KEEP. Said after Assimilate
            // returned, so whatever Revit reported while assimilating was
            // heard as this job's own (the witness is still armed). A keep the
            // guard cannot be told of is a change it cannot account for, so
            // every model it remembers refuses (row 5b-1607).
            try
            {
                var key = watch == null || watch.Document == null ? WitnessKey(doc) : watch.Document;

                // A SAVE OR EXPORT THAT REVIT COUNTED NOTHING IN left no entry in
                // Revit's undo list, so it covers nothing: the keep before it is
                // still what Undo takes, and the guard must go on saying so. Only
                // a Publish job, only when every change it reported was read.
                if (watch != null && watch.SendsOut && counted == 0 && read)
                    Undo.KeptNoEntry(key, watch.Job, watch.Label, DateTime.Now);
                else
                    Undo.Kept(key, watch == null ? null : watch.Job, watch == null ? null : watch.Label,
                              DateTime.Now, counted, read, chat, RevitDispatcher.RunningWorkflow);
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Undo guard missed a keep: " + ex.Message);
                RevitUndo.Doubt(null, "Heron could not record a job it kept");
            }

            try
            {
                return Witness.Assimilated(watch, Resolver(doc));
            }
            catch (Exception ex)
            {
                // The job is KEPT by now. A witness failing must not turn it
                // into a reported failure - it only means nothing is watched.
                HeronApplication.Log("Kept-work sample could not be taken: " + ex.Message);
                return "";
            }
        }

        /// <summary>
        /// The reply for a keep Revit did not report committed: neither kept
        /// nor rolled back, as far as Revit said. The model may hold it, so
        /// `rolledBack` false goes with it - the chat's outcome is then
        /// unknown, never "rolled back" and never "kept".
        /// </summary>
        private static string NotReportedKept(string name)
        {
            RevitDispatcher.NoteRollback(false, false);
            return Json.Error("operation_failed",
                "'" + name + "' ran, and Revit did not report the change as kept when Heron "
                + "closed its undo entry - so the model may hold all of it, part of it or none. "
                + "Look at the model, and at Revit's Undo list, before trusting it or sending "
                + "this again.", RefuserUnknown);
        }

        /// <summary>
        /// Roll back without letting the rollback itself become the failure.
        /// Called by RollBackAndCheck and nothing else.
        ///
        /// A ROLLBACK IS ALWAYS A SECOND THING GOING WRONG: something already
        /// failed, and this is the cleanup. If the cleanup throws too, its
        /// exception escapes from the block still handling the first and buries
        /// it - the user is told the group was not in a state to roll back,
        /// which tells them nothing, instead of what happened to their model.
        /// A shipped bug in real Revit tooling had exactly this shape, and the
        /// caller waited for ever on an answer that never came. TransactionGroup
        /// has no state in which RollBack() is guaranteed to succeed.
        ///
        /// Both guards are kept on purpose. The status check avoids provoking an
        /// exception in the ordinary case; the catch handles what the status
        /// check cannot see - a group left un-rollback-able by an Assimilate()
        /// that failed part way, or a GetStatus() that throws on its own.
        /// RevitWrite carried its own copy of this until the rollback check
        /// made one helper of every rollback; this paragraph is that copy's.
        /// </summary>
        private static bool SafeRollBack(TransactionGroup group)
        {
            // IT RETURNS WHETHER THE MODEL WAS ACTUALLY PUT BACK, and that
            // return value is the whole point of the 2026-09-09 change.
            //
            // This was `void`. Both ways it can fail to roll anything back -
            // a group whose status is not Started, so the call is SKIPPED, and
            // a RollBack() that throws, so the call is SWALLOWED - left no
            // trace whatsoever, and every caller went on to report "nothing was
            // kept" because that is what it had ASKED for. A failed rollback
            // and a clean one produced identical output, which is why three
            // incidents in section 1c have no explained mechanism: nothing was
            // ever in a position to notice.
            //
            // Revit's own status AFTER the attempt is the only evidence there
            // is, so it is what gets returned. It is not a guarantee the model
            // is untouched - 2026-09-09 showed Revit's bookkeeping and the
            // model can disagree - but "Revit says RolledBack" is a fact, and
            // the sentence it supports is one that was checked.
            //
            // A GROUP THAT NEVER STARTED COUNTS AS UNDONE: Start is the line
            // that failed, so nothing was made inside it. RevitCapture's rule,
            // brought here with its rollbacks on 2026-10-17. The write paths
            // call this only after Start succeeded, so for them nothing moves.
            try
            {
                if (group.GetStatus() == TransactionStatus.Started) group.RollBack();
                var status = group.GetStatus();
                return status == TransactionStatus.RolledBack
                    || status == TransactionStatus.Uninitialized;
            }
            catch
            {
                // Nothing more can be done to the group, and throwing would
                // replace the useful message with a useless one. The `using`
                // block's Dispose() rolls back anything still open - but that
                // is not a confirmation, so it is reported as none.
                return false;
            }
        }

        private static void SafeRollBack(Transaction transaction)
        {
            try
            {
                if (transaction.GetStatus() == TransactionStatus.Started) transaction.RollBack();
            }
            catch { }
        }

        /// <summary>
        /// The run guard's refusal, when it has one - null when the job did
        /// nothing it may not, so the caller's own answer stands.
        ///
        /// `fragmentReply` is the answer the job would otherwise have given,
        /// usually an error: a save the guard cancelled tends to throw under
        /// the fragment that called it. Its words are quoted, not lost.
        /// `modelState` is what happened to the model it ran in, said only as
        /// far as Revit confirmed it - null when the quoted answer already
        /// says so itself.
        ///
        /// TWO CODES, BECAUSE THE NEXT STEP DIFFERS. A change to another open
        /// model is committed there and no rollback of Heron's reaches it, so
        /// somebody has to look at that model: `changed_other_model`.
        /// Everything else the guard refuses left nothing behind in a model
        /// that Heron did not roll back: `run_guard`.
        /// </summary>
        private static string Guarded(string fragmentReply, string modelState)
        {
            var policy = HeronRunGuard.Policy;
            if (policy == null || !policy.Refuses) return null;

            var quoted = fragmentReply == null ? null : Json.ReadString(fragmentReply, "message");
            var said = policy.Refusal(modelState, quoted);
            return policy.ChangedOtherModel
                ? Json.Error("changed_other_model", said)
                : Json.Error("run_guard", said);
        }

        /// <summary>
        /// Why a group that may otherwise be kept is not, when the switches or
        /// the stop now refuse it - read AGAIN, fresh, just before the keep.
        /// Null when it may be kept; otherwise the refusal's words, to which
        /// the caller adds what Revit confirmed about the rollback.
        ///
        /// The gate read them before the job started, and that answer is as
        /// old as the job; a modeller who turns Changes off - or Admin, or
        /// Publish - while it runs has said not to keep it. Constitution
        /// Article 13: never cache a permission decision. The decision itself
        /// is HeronRunPolicy.Withdrawn, proved without Revit; the caller rolls
        /// the group back through RollBackAndCheck, like every rollback here.
        /// </summary>
        private static string WhyNotKept(string name, HeronRisk risk)
        {
            var stopped = HeronStop.IsStopped;
            var why = HeronRunPolicy.Withdrawn(risk, HeronPermissions.Switches(), stopped);
            if (why == null) return null;
            return HeronRunPolicy.WithdrawnRefusal(name, why, stopped && risk >= HeronRisk.Modify, null);
        }

        /// <summary>The read path's half of what Guarded says about the model.</summary>
        private const string ReadOpensNothing =
            "It ran as a read, which opens no transaction of Heron's, so there was nothing of "
            + "Heron's to roll back in the model it ran in.";

        /// <summary>
        /// The modeller's own selection, put back after a rollback - D-60.
        /// TRUE when it is; a failure is logged and said, never hidden.
        /// </summary>
        private static bool PutSelectionBack(UIDocument front, ICollection<ElementId> theirs)
        {
            try
            {
                front.Selection.SetElementIds(theirs);
                return true;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not put the modeller's selection back: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// The ids a modeller can be shown: still in the model, and neither a
        /// type nor a view - a type has no place on screen and a view cannot be
        /// isolated in another. An element with no category is Revit's own
        /// bookkeeping and is left out too.
        /// </summary>
        private static List<ElementId> Showable(Document doc, ICollection<ElementId> ids)
        {
            var kept = new List<ElementId>();
            foreach (var id in ids)
            {
                Element element = null;
                try { element = doc.GetElement(id); } catch { element = null; }
                if (element == null || element is ElementType || element is View) continue;
                if (element.Category == null) continue;
                kept.Add(id);
            }
            return kept;
        }

        /// <summary>
        /// Isolate `show` in `view` for the question, or null when that view
        /// cannot: a template, a view with no temporary hide and isolate (a
        /// schedule, a sheet), or one the modeller has ALREADY isolated or
        /// hidden in - ending ours afterwards would end theirs too.
        /// </summary>
        private static View Isolate(Document doc, View view, ICollection<ElementId> show)
        {
            try
            {
                if (view == null || view.IsTemplate) return null;
                if (!view.CanUseTemporaryVisibilityModes() || view.IsTemporaryHideIsolateActive())
                    return null;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not ask the view about isolating: " + ex.Message);
                return null;
            }

            return InItsOwnTransaction(doc, "Heron: show the change",
                                       () => view.IsolateElementsTemporary(show))
                ? view : null;
        }

        /// <summary>
        /// Zoom the active view to `show`, with room round it, for the
        /// question - the owner's ask, 2026-10-18, proving Group ET on Revit
        /// 2024.3. Returns how to put the camera back where it was, or null
        /// when the view was left as it was.
        ///
        /// LEFT AS IT WAS: a view that is not Zoomable, one with no window
        /// open, and one where nothing shown has a box. And on any failure,
        /// which is logged and never thrown - the box must still be asked, and
        /// row 5b-621 is what a throw this close to it costs. If the camera
        /// had already moved, it is put back at once.
        ///
        /// NO TRANSACTION. Moving the camera is not a change to the model, so
        /// the group's rollback does not undo it either - which is why the
        /// caller puts it back itself. That it runs inside the open
        /// TransactionGroup on every release is NEEDS-CHECKING ET14's to show.
        ///
        /// THE BOX ROUND THE CHANGE is each element's box in this view, or its
        /// model box when the view gives none, all eight corners through the
        /// box's own transform: a rotated element's box is not square to the
        /// model's axes.
        /// </summary>
        private static Action ZoomTo(UIDocument front, Document doc, ICollection<ElementId> show)
        {
            View view = null;
            IList<XYZ> was = null;
            try
            {
                view = front.ActiveView;
                if (!Zoomable(view)) return null;

                UIView screen = null;
                foreach (var open in front.GetOpenUIViews())
                {
                    if (open != null && open.ViewId == view.Id) { screen = open; break; }
                }
                if (screen == null) return null;

                var minX = double.MaxValue; var minY = double.MaxValue; var minZ = double.MaxValue;
                var maxX = double.MinValue; var maxY = double.MinValue; var maxZ = double.MinValue;
                var boxed = 0;
                foreach (var id in show)
                {
                    var element = doc.GetElement(id);
                    if (element == null) continue;
                    var box = element.get_BoundingBox(view) ?? element.get_BoundingBox(null);
                    if (box == null || box.Min == null || box.Max == null) continue;

                    var own = box.Transform ?? Transform.Identity;
                    foreach (var x in new[] { box.Min.X, box.Max.X })
                    foreach (var y in new[] { box.Min.Y, box.Max.Y })
                    foreach (var z in new[] { box.Min.Z, box.Max.Z })
                    {
                        var p = own.OfPoint(new XYZ(x, y, z));
                        minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X);
                        minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
                        minZ = Math.Min(minZ, p.Z); maxZ = Math.Max(maxZ, p.Z);
                    }
                    boxed++;
                }
                if (boxed == 0) return null;

                was = screen.GetZoomCorners();
                if (was == null || was.Count < 2) return null;

                var room = HeronKeepQuestion.ZoomMarginFeet(maxX - minX, maxY - minY, maxZ - minZ);
                screen.ZoomAndCenterRectangle(new XYZ(minX - room, minY - room, minZ - room),
                                              new XYZ(maxX + room, maxY + room, maxZ + room));
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not zoom the view to the change: " + ex.Message);
                if (view != null && was != null && was.Count >= 2)
                    PutCameraBack(front, view.Id, was[0], was[1]);
                return null;
            }

            var viewId = view.Id;
            var corner1 = was[0];
            var corner2 = was[1];
            return () => PutCameraBack(front, viewId, corner1, corner2);
        }

        /// <summary>
        /// Is `view` one the question zooms? A plan, a section or elevation, a
        /// drafting view, or a 3D view that is not a perspective - each a
        /// picture a rectangle can frame.
        ///
        /// LEFT AS IT WAS, AND THE BOX DOES NOT SAY ZOOMED: a sheet, which is
        /// read as a whole page; a schedule, which has no picture; a legend,
        /// which draws symbols rather than the elements; and a perspective 3D
        /// view, because how a rectangle moves a perspective camera is not
        /// measured, and putting the camera back exactly is the half that
        /// must hold.
        /// </summary>
        private static bool Zoomable(View view)
        {
            if (view == null || view.IsTemplate) return false;
            if (view is ViewPlan || view is ViewSection || view is ViewDrafting) return true;
            var threeD = view as View3D;
            return threeD != null && !threeD.IsPerspective;
        }

        /// <summary>
        /// The camera put back where the modeller left it - ZoomTo's other
        /// half, called through putBack after every answer but Keep. The
        /// view's window is found again by its id rather than held, because
        /// the job may have closed it. TRUE when it went back; a failure is
        /// logged, never thrown.
        /// </summary>
        private static bool PutCameraBack(UIDocument front, ElementId viewId, XYZ corner1,
                                          XYZ corner2)
        {
            try
            {
                foreach (var open in front.GetOpenUIViews())
                {
                    if (open == null || open.ViewId != viewId) continue;
                    open.ZoomAndCenterRectangle(corner1, corner2);
                    return true;
                }
                HeronApplication.Log("Could not put the view back where it was: its window is "
                                     + "no longer open.");
                return false;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not put the view back where it was: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// One small change made in a transaction of its own, inside whatever
        /// group is open, under Heron's failure rule like every other
        /// transaction in this file. TRUE when Revit kept it.
        ///
        /// FOR THE QUESTION'S ON-SCREEN HALF ONLY - isolating and ending it.
        /// Whether IsolateElementsTemporary needs a transaction at all is not
        /// measured (NEEDS-CHECKING ET7); inside one it is allowed either way,
        /// so it is given one rather than guessed at.
        /// </summary>
        private static bool InItsOwnTransaction(Document doc, string label, Action work)
        {
            using (var transaction = new Transaction(doc, label))
            {
                try
                {
                    transaction.Start();
                    Discipline(transaction, new HeronFailureNote(), label);
                    work();
                    return transaction.Commit() == TransactionStatus.Committed;
                }
                catch (Exception ex)
                {
                    SafeRollBack(transaction);
                    HeronApplication.Log(label + " did not happen: " + ex.Message);
                    return false;
                }
            }
        }

        /// <summary>
        /// Put a started transaction under Heron's failure rule, before anything
        /// runs in it. EVERY Transaction this file opens goes through here -
        /// tests/test_failure_note.py counts them - so none can reach Revit's
        /// own failure handling.
        ///
        /// WHY IT MATTERS. When a transaction commits, Revit posts what went
        /// wrong and asks the transaction's preprocessor first; with none, it
        /// goes to Revit's own handling, and Revit's handling of an ERROR is a
        /// resolution - one of which can be to DELETE the elements the error
        /// names. Until 2026-09-23 no transaction here had a preprocessor, while
        /// RevitWrite's move path always had one (earlier-brain plan, H4).
        ///
        /// SetClearAfterRollback, because Revit's own documentation of
        /// ProceedWithRollBack says that without it "default failure processing
        /// will continue, and failures may be delivered to the user even though
        /// the transaction will be rolled back" - a dialog after the fact, in
        /// front of whoever is at the machine, about a job that did not happen.
        /// It covers the rollback of a fragment that THREW as well: whatever it
        /// had posted is cleared with it, and the refusal says why it stopped.
        /// </summary>
        private static void Discipline(Transaction transaction, HeronFailureNote said, string step)
        {
            var options = transaction.GetFailureHandlingOptions();
            options.SetFailuresPreprocessor(new FailureDiscipline(said, step));
            options.SetClearAfterRollback(true);
            transaction.SetFailureHandlingOptions(options);
        }

        /// <summary>
        /// Revit's "Family Already Exists" dialog, answered in advance - D-114.
        ///
        /// A loaded family is overwritten ONLY when LoadFamily is handed an
        /// IFamilyLoadOptions, and that object needs a class, which a fragment
        /// (a body of statements) cannot declare. So the host supplies it the
        /// same way it supplies `doc` and D-112's failure discipline: through
        /// the ambient need `familyLoadOptions`, a factory taking
        /// overwriteParameterValues. The fragment decides WHETHER to reload and
        /// with which answer; this only answers Revit's question as told.
        ///
        /// ALWAYS "overwrite the existing version". Choosing not to is choosing
        /// not to reload, and that is the fragment's no - it never calls
        /// LoadFamily with this object unless the caller asked to reload.
        ///
        /// A SHARED NESTED FAMILY TAKES THE FILE'S VERSION (FamilySource.Family).
        /// The nut edited and saved on disk is the one wanted; FamilySource.Project
        /// would keep the copy the reload was asked to replace.
        ///
        /// ToString() SAYS WHETHER REVIT ASKED. The fragment sees only the
        /// interface, and LoadFamily's bare `false` cannot tell "the same file
        /// is already loaded, nothing to do" from a refusal - whether Revit
        /// reached the question can, and object.ToString needs no new type.
        /// </summary>
        private sealed class FamilyReload : IFamilyLoadOptions
        {
            private readonly bool _values;
            private string _asked = "not asked";

            public FamilyReload(bool overwriteParameterValues)
            {
                _values = overwriteParameterValues;
            }

            public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
            {
                overwriteParameterValues = _values;
                _asked = familyInUse ? "asked: family in use" : "asked: family";
                return true;
            }

            public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse,
                                            out FamilySource source,
                                            out bool overwriteParameterValues)
            {
                source = FamilySource.Family;
                overwriteParameterValues = _values;
                _asked = "asked: shared family";
                return true;
            }

            public override string ToString()
            {
                return _asked;
            }
        }

        /// <summary>
        /// Revit's "Duplicate Types" question in a copy between projects,
        /// answered in advance - D-228, the owner's answer on issue #910,
        /// 2026-12-03 (rows 5b-1429 and 5b-2075), D-114's pattern.
        ///
        /// A copy between documents meets a type here of the same name as one
        /// it brings, and Revit asks whether to copy new types only or cancel
        /// (RevitAPI.xml, every release). CopyPasteOptions answers it only
        /// through an IDuplicateTypeNamesHandler, which needs a class a
        /// fragment cannot declare. So the host supplies one through the
        /// ambient need `duplicateTypes`, and the fragment hands it to
        /// SetDuplicateTypeNamesHandler.
        ///
        /// ALWAYS "USE THIS PROJECT'S TYPES" (UseDestinationTypes) - the box's
        /// own safe answer: nothing already in the open model is overwritten,
        /// only types it has not got come in, and the copy still goes through
        /// Keep or Discard. Never Abort: a fragment that wants no copy does not
        /// copy.
        ///
        /// ToString() SAYS WHETHER REVIT ASKED, and which of this project's
        /// types were kept - "not asked", or "asked: kept this project's 2
        /// types: Arrow Filled 20 Degree, Generic - 200mm". The names are read
        /// in the document Revit hands the question; one that cannot be read
        /// is counted, never named. Which document Revit's ids belong to is
        /// not yet seen in Revit (NEEDS-CHECKING Group SF, SF6).
        /// </summary>
        private sealed class KeepThisProjectsTypes : IDuplicateTypeNamesHandler
        {
            private readonly List<string> _names = new List<string>();
            private int _asked;
            private int _count;

            public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
            {
                _asked++;
                try
                {
                    var ids = args == null ? null : args.GetTypeIds();
                    if (ids != null)
                    {
                        foreach (var id in ids)
                        {
                            _count++;
                            string named = null;
                            try
                            {
                                var element = args.Document == null ? null : args.Document.GetElement(id);
                                named = element == null ? null : element.Name;
                            }
                            catch (Exception)
                            {
                                named = null;
                            }
                            if (!string.IsNullOrEmpty(named) && !_names.Contains(named)) _names.Add(named);
                        }
                    }
                }
                catch (Exception)
                {
                    // The answer never depends on reading the names.
                }
                return DuplicateTypeAction.UseDestinationTypes;
            }

            public override string ToString()
            {
                if (_asked == 0) return "not asked";
                var text = "asked: kept this project's " + _count.ToString(CultureInfo.InvariantCulture)
                         + (_count == 1 ? " type" : " types");
                if (_names.Count > 0) text += ": " + string.Join(", ", _names);
                return text;
            }
        }

        /// <summary>
        /// Reads what Revit posted at one commit and does what HeronFailureNote
        /// decides: dismiss every warning, or roll the whole transaction back.
        /// It NEVER returns Continue with anything left in the list and never
        /// asks Revit to resolve anything, so Revit's own resolution never runs.
        ///
        /// FAILS CLOSED AT EVERY STEP IT CANNOT COMPLETE. A list it cannot read,
        /// a severity it cannot read, a warning Revit will not let it dismiss -
        /// each is a rollback with the reason recorded, because each is a
        /// failure that would otherwise be left to Revit's handling, which is
        /// the one thing this exists to prevent. Nothing is allowed to throw out
        /// of here into Revit's failure processing.
        /// </summary>
        private sealed class FailureDiscipline : IFailuresPreprocessor
        {
            private readonly HeronFailureNote _said;
            private readonly string _step;

            public FailureDiscipline(HeronFailureNote said, string step)
            {
                _said = said;
                _step = step;
            }

            public FailureProcessingResult PreprocessFailures(FailuresAccessor accessor)
            {
                try
                {
                    var messages = accessor.GetFailureMessages();

                    // EVERY MESSAGE IS JUDGED BEFORE ANY WARNING IS TOUCHED -
                    // the move path's order. A batch holding one error rolls
                    // back whole, and its warnings are neither deleted nor
                    // counted: nothing was kept for them to be about.
                    Document doc = null;
                    try { doc = accessor.GetDocument(); }
                    catch { }
                    var batch = new List<HeronFailureNote.Posted>(messages.Count);
                    foreach (var message in messages) batch.Add(Read(message, doc));

                    if (_said.RollsBack(_step, batch, (int)FailureSeverity.Warning))
                        return RolledBackSilently(accessor);

                    // RollsBack answered false, so EVERY message is a warning.
                    for (var i = 0; i < messages.Count; i++)
                    {
                        try
                        {
                            accessor.DeleteWarning(messages[i]);
                        }
                        catch (Exception failure)
                        {
                            _said.CouldNotDismiss(_step, batch[i].Text, batch[i].Elements,
                                                  batch[i].Ids, Innermost(failure).Message);
                            return RolledBackSilently(accessor);
                        }
                    }

                    return FailureProcessingResult.Continue;
                }
                catch (Exception failure)
                {
                    _said.Unreadable(_step, Innermost(failure).Message);
                    return RolledBackSilently(accessor);
                }
            }

            /// <summary>
            /// The answer that rolls back, with Revit told first to clear what it
            /// posted instead of showing it - row 5b-3111.
            ///
            /// WHY HERE AS WELL AS IN Discipline. A transaction carries
            /// SetClearAfterRollback in its own options. An EDIT MODE does not: a
            /// tool closes a sketch or a stair with EditScope.Commit, which takes
            /// this preprocessor and no options, so nothing had set it for that
            /// one transaction. Revit's help for ProceedWithRollBack, the same on
            /// 2020 to 2027: "If this is not set, default failure processing will
            /// continue, and failures may be delivered to the user even though the
            /// transaction will be rolled back" - a box that waits for a click,
            /// which HeronDialogWatch then declines and the whole job stops on.
            ///
            /// ONLY WHERE IT IS NOT SET ALREADY, so every ordinary transaction goes
            /// as it went. What Revit said is in the note before this is asked, so
            /// clearing it takes no word from the answer. If Revit will not take
            /// the option the change is rolled back all the same, as before.
            /// </summary>
            private static FailureProcessingResult RolledBackSilently(FailuresAccessor accessor)
            {
                try
                {
                    var options = accessor.GetFailureHandlingOptions();
                    if (!options.GetClearAfterRollback())
                    {
                        options.SetClearAfterRollback(true);
                        accessor.SetFailureHandlingOptions(options);
                    }
                }
                catch (Exception failure)
                {
                    HeronApplication.Log("Revit would not clear what it posted before a rollback, so it may "
                                         + "show it: " + Innermost(failure).Message);
                }
                return FailureProcessingResult.ProceedWithRollBack;
            }

            /// <summary>
            /// One message, as numbers and words. The severity is read FIRST and
            /// a severity that cannot be read becomes -1, which is not a warning,
            /// so it rolls back. The words and the element count are only ever
            /// description - a message whose text cannot be read is still judged.
            ///
            /// BARE CATCHES, the guarded-read idiom this file uses everywhere
            /// else (`try { title = target.Title; } catch { }`): none of the
            /// three needs the exception, only the fallback.
            ///
            /// AND WHICH ELEMENTS (row 5b-1889): each failing id as Revit
            /// prints it, ElementId.ToString() - on every release 2020 to
            /// 2027, with no IntegerValue and no int/long split - so a reply
            /// can say which of its own results a warning is about. Read in the
            /// same guarded block as the count: ids that cannot be read leave
            /// the count as it was and the message quoted as before.
            ///
            /// AND WHAT THEY ARE, for one that stops the job (issue #2174): the
            /// category and name of the first few, read here because the rollback
            /// takes away any the job made, and Revit's second list of elements,
            /// where what was changed can be when the first holds only what it is
            /// tied to. A warning is not read: it is dismissed, there can be
            /// thousands, and its ids are on the reply already.
            /// </summary>
            private static HeronFailureNote.Posted Read(FailureMessageAccessor message, Document doc)
            {
                int severity;
                try { severity = (int)message.GetSeverity(); }
                catch { severity = -1; }

                string text = null;
                try { text = message.GetDescriptionText(); }
                catch { }

                var elements = 0;
                List<string> named = null;
                try
                {
                    var ids = message.GetFailingElementIds();
                    elements = ids == null ? 0 : ids.Count;
                    if (ids != null)
                    {
                        named = new List<string>(ids.Count);
                        foreach (var id in ids)
                        {
                            if (id != null) named.Add(id.ToString());
                        }
                    }
                }
                catch { }

                if (severity == (int)FailureSeverity.Warning)
                    return new HeronFailureNote.Posted(severity, text, elements, named);

                var names = new Dictionary<string, string>(StringComparer.Ordinal);
                List<string> beside = null;
                try
                {
                    WhatTheyAre(doc, message.GetFailingElementIds(), names);
                    var more = message.GetAdditionalElementIds();
                    if (more != null)
                    {
                        beside = more.Where(id => id != null).Select(id => id.ToString()).ToList();
                        WhatTheyAre(doc, more, names);
                    }
                }
                catch { }
                return new HeronFailureNote.Posted(severity, text, elements, named, beside, names);
            }

            /// <summary>The first few, by category and name. Never throws.</summary>
            private static void WhatTheyAre(Document doc, ICollection<ElementId> ids,
                                            IDictionary<string, string> into)
            {
                if (doc == null || ids == null) return;
                foreach (var id in ids.Where(one => one != null).Take(HeronFailureNote.IdsQuoted))
                {
                    if (!InModel(doc, id)) continue;
                    var name = NameOf(doc, id);
                    into[id.ToString()] = ListedAs(doc, id)
                        + (string.IsNullOrEmpty(name) ? "" : " \"" + RevitDispatcher.Clean(name) + "\"");
                }
            }

            /// <summary>
            /// WHAT REVIT REFUSED SO FAR, IN ITS OWN WORDS - row 5b-1240. An
            /// edit-mode fragment (D-112) is handed this object as an
            /// IFailuresPreprocessor and cannot see the note behind it, so a
            /// transaction of its own that Revit rolled back came back as
            /// "Revit would not keep the stair's runs" with Revit's reason
            /// lost. object.ToString needs no new type - FamilyReload's
            /// precedent - and the fragment quotes it. Empty when nothing has
            /// been refused yet.
            /// </summary>
            public override string ToString()
            {
                return _said.RefusedSentence();
            }
        }

        /// <summary>
        /// The answer for a job the run clock stopped - D-129. Its own two
        /// codes, never `fragment_threw`: what threw was Heron, the fragment
        /// may not have thrown at all, and "stopped and rolled back" is the
        /// fact the chat needs in order not to send the same thing again.
        ///
        /// WHAT HAPPENED TO THE MODEL IS SAID FROM WHAT WAS CHECKED - the
        /// witness's whole account, as every rollback in this file says it
        /// (RollBackAndCheck): Revit's status, the additions counted back, and
        /// any earlier kept work the rollback took. `after` is null on the read
        /// path, which opened no transaction and so has nothing to undo - and
        /// is asked only after the count before and after found nothing moved
        /// (row 5b-350), so that count is what the sentence rests on.
        ///
        /// NOT `Stopped`, which is the dialog's refusal and returns null when no
        /// dialog stopped the job; this one always answers.
        /// </summary>
        private static string ClockStopped(string name, HeronRollbackWitness.Outcome after)
        {
            var model = after == null
                ? "It was a read, and Heron counted the model before and after it, so nothing "
                  + "in the model was changed."
                : "Heron rolled the whole job back. " + after.Account();

            var said = "'" + name + "' " + HeronRunClock.Why + " " + model;

            if (HeronRunClock.StoppedByPerson)
            {
                return Json.Error("stopped_mid_run", said + " " + HeronStop.StaysStopped);
            }
            return Json.Error("ran_too_long", said);
        }

        /// <summary>
        /// A refusal after Revit would not keep a write: what stopped it, in
        /// Revit's words, and what happened to the model - which is said only
        /// as far as the rollback was checked: Revit's status, the elements the
        /// job added counted back, and the last kept job's elements looked for.
        /// The sentences are HeronRollbackWitness.Outcome's, so the rule that
        /// "exactly as it was" needs a confirmed rollback is proved there.
        /// </summary>
        private static string RefusedBy(string what, HeronFailureNote said, ICollection<string> given,
                                        HeronRollbackWitness.Outcome rolledBack,
                                        HeronTableRows table = null, Owners owned = null)
        {
            var why = said.RefusedCount > 0
                ? said.RefusedSentence()
                : "Revit gave no reason Heron could read.";
            var cut = given != null && (given.Count > MostGiven || (table != null && table.More));
            var which = said.GivenSentence(cut ? given.Take(MostGiven).ToList() : given, cut,
                                           table == null ? (Func<string, string>)null : table.RowOf,
                                           owned == null ? null : owned.Ids, owned == null || owned.All,
                                           owned == null ? null : owned.Names);

            return what + " " + why + (which.Length == 0 ? "" : " " + which) + " Heron rolled the whole job back rather than let Revit "
                 + "resolve it its own way - Revit's own fix for an error can be to delete the "
                 + "elements it names. " + rolledBack.Account();
        }

        /// <summary>
        /// ON A CHANGE REVIT ITSELF WOULD NOT TAKE (issue #2188). The code stays
        /// `operation_failed` or `setup_failed`, which an older chat side knows;
        /// this field beside it tells such a refusal from a fault in Heron, which
        /// carries the same code and never this. RevitDispatcher puts it on the
        /// audit line too, because what counts faults reads that.
        /// </summary>
        private static readonly string RefusedByRevit = Json.Bool("refusedByRevit", true);

        /// <summary>
        /// THE TOOL ITSELF SAID NO, beside `fragment_threw` (issue #2266) - never
        /// written for a fault. See HeronToolRefusal for what makes it certain.
        /// </summary>
        private static readonly string RefusedByTool = Json.Bool("refusedByTool", true);

        /// <summary>
        /// Nobody can say who refused it: Revit did not report the keep, or its
        /// list of what went wrong could not be read. The audit line then names
        /// nobody, and the gap report counts it as not known.
        /// </summary>
        private static readonly string RefuserUnknown = Json.Bool("refuserUnknown", true);

        private static string WhoRefused(HeronFailureNote said)
        {
            return said.ListUnread ? RefuserUnknown : RefusedByRevit;
        }

        /// <summary>How many of the elements a run was given are looked for in a refusal.</summary>
        private const int MostGiven = 20000;

        /// <summary>
        /// ARTICLE 8's INSTRUCTION, in the one form both verdicts use. Row
        /// 117 made it conditional and PR #198 had to make it conditional
        /// twice, because two copies of a sentence drift.
        /// </summary>
        private const string UndoRule =
            "IF anything was written, all of it is ONE undo step; if nothing was, there is "
            + "no new undo entry and Ctrl+Z would undo whatever you did before this.";

        /// <summary>
        /// Say, on the answer itself, whether the model was left changed.
        ///
        /// A WRITE THAT WAS ROLLED BACK LOOKS EXACTLY LIKE ONE THAT WAS KEPT -
        /// same counts, same findings, same everything, because the fragment
        /// genuinely did the work both times. The only difference is whether it
        /// survived, and nothing else on the reply says so. Somebody reading
        /// "renamed 47 views" and finding 47 unrenamed views would be right to
        /// distrust every number Heron has ever given them.
        /// </summary>
        /// <summary>
        /// D-160's verdict: a keep Revit counted no change in, rolled back so no
        /// empty entry is left in the undo list. Said whole, every time.
        /// </summary>
        internal static string NothingChangedSentence(string name)
        {
            return "NOTHING CHANGED, SO NOTHING WAS KEPT. '" + name + "' ran, and Revit counted no "
                 + "element added, changed or deleted, so the empty change was rolled back rather "
                 + "than kept: there is NO new entry in Revit's undo list, and Ctrl+Z would undo "
                 + "whatever was done before this. If the model should have changed, the "
                 + "fragment's own results above say why it did not.";
        }

        /// <summary>
        /// D-160's empty keep of a job that did part of its work outside the
        /// transaction group - row 5b-1869, the owner's answer A on issue #1079:
        /// what the model holds is said as NothingChangedSentence says it, and
        /// what the job did outside the model is said to STILL STAND, as row
        /// 5b-1594's verdict says it. Never "NOTHING WAS KEPT", and never "send
        /// it again": there is nothing in the model to keep, and a second run
        /// would do the outside part again.
        /// </summary>
        internal static string NothingChangedOutsideSentence(string name, string outsideTheGroup)
        {
            return "A ROLLBACK CANNOT TAKE ALL OF THIS BACK. '" + name + "' ran for real as "
                 + outsideTheGroup + ", and Revit counted no element added, changed or deleted "
                 + "in the model, so the empty change was rolled back rather than kept: there is "
                 + "NO new entry in Revit's undo list, and Ctrl+Z would undo whatever was done "
                 + "before this. But what it did outside the model - a document opened, saved or "
                 + "closed, a view or window opened, a file written - STILL STANDS, and no undo "
                 + "takes it back. Do not send it again to keep it: there is nothing in the model "
                 + "to keep, and it would do the outside part a second time.";
        }

        private static string WithVerdict(string answer, bool applied, string name,
                                          HeronRollbackWitness.Outcome rolledBack,
                                          string keptNote, HeronFailureNote said,
                                          bool nothingToAsk, string notKept,
                                          bool selectionRestored, string deletedKinds,
                                          string keptUnderGrant, bool keptNothing,
                                          HeronChangeReport.Described changed,
                                          string outsideTheGroup, bool sendsOut)
        {
            if (string.IsNullOrEmpty(answer) || !answer.EndsWith("}", StringComparison.Ordinal))
                return answer;

            // "NOTHING WAS KEPT" USED TO BE SAID ON THE STRENGTH OF `applied`
            // ALONE, which is the request rather than the result. On
            // 2026-09-09 a rollback did not hold and this sentence claimed it
            // had (section 1c). It is now only said when Revit reported the
            // group RolledBack; when it did not, that is what is said instead,
            // because a write that may still be standing is the one thing a
            // reader must not have to guess at.
            //
            // AND ONLY WHEN NOTHING THE RUN ADDED IS STILL STANDING. Revit's
            // status was the only evidence until the rollback check: what the
            // run added is now counted back too (HeronRollbackWitness), and an
            // element still in the model withdraws the sentence whatever the
            // status said. AND SINCE 2026-11-16 A VALUE IT CHANGED that does not
            // read as before does the same (A16b) - of what it was handed or
            // selected, and nothing else. Both are partial, so they never ADD
            // certainty the status did not give - they can only take it away.
            var held = rolledBack != null && rolledBack.Held;
            string verdict;
            string kind;
            string brief = null;
            if (applied)
            {
                // ROW 117. THIS BRANCH USED TO SAY "the model was CHANGED", AND IT SAID IT
                // FROM `applied` - THE CALLER'S REQUEST TO KEEP THE TRANSACTION, NOT A
                // STATEMENT THAT ANY WORK WAS DONE. Measured 2026-09-17 on `test projject`:
                // RENAME_ELEMENTS with a `find` that matched nothing reported
                // `notMatched 10, planned 0, renamed 0` and then claimed the model had
                // changed. It is the SAME FAMILY as the `rolledBack` branch below, which was
                // fixed on 2026-09-09 for exactly this reason - a write describing its INTENT
                // where a reader will take it as an OUTCOME.
                //
                // IT CANNOT READ THE COUNTS AND DECIDE FOR ITSELF, and that was considered
                // rather than skipped. Which number means work and which means bookkeeping is
                // D-52's `role`, and that lives in `fragment.yaml` on the brain side - this
                // side is handed the C# and the bindings, never the contract. "All the
                // numbers are zero" would ALSO have got the measured case wrong, because
                // `notMatched 10` is non-zero in the very run that changed nothing. So this
                // says what is CERTAIN - the transaction was kept - and sends the reader to
                // the counts, which are already in the same reply.
                //
                // THE UNDO SENTENCE IS NOW CONDITIONAL, and that is the half that was
                // actually dangerous rather than merely untrue: told to press Ctrl+Z after a
                // run that did nothing, a modeller undoes whatever they did BEFORE it.
                // AND IT MUST NOT SAY THE MODEL IS UNCHANGED, WHICH THE FIRST
                // VERSION DID. A request carrying deferred write SETUP steps
                // runs them through RunSetupSteps inside THIS SAME group, and
                // Assimilate keeps whatever they did - so "the counts show no
                // work, therefore nothing changed" is false exactly when an
                // arrangement was built and the fragment under test then found
                // nothing. Found by review on PR #198, and it is this row's own
                // mistake made twice: describing the whole group's outcome from
                // one part's counts.
                // AND IT STILL MUST NOT PROMISE AN UNDO STEP, WHICH THE SECOND
                // VERSION DID. Row 117's first repair made Ctrl+Z conditional
                // for exactly this reason; rewording it for the setup-steps
                // case put the unconditional promise straight back. Two
                // sentences, the same defect, half an hour apart - found by
                // review on PR #198.
                //
                // THE HAZARD IS NOT THE UNTRUE HALF, IT IS THE INSTRUCTION. If
                // nothing was written there may be NO new undo entry, and a
                // modeller told to press Ctrl+Z then undoes whatever they did
                // BEFORE running this. Saying "if anything was written" costs
                // one clause and cannot send anybody backwards.
                //
                // SETUP CHANGES ARE COUNTED NOW, APART, and the sentence says
                // so only when they were: `changed` is Revit's own account of
                // the job, read off DocumentChanged, with a setup step's
                // transactions told from the fragment's by name. Until it was,
                // this sentence had to admit that anything a setup step did
                // was not counted anywhere. When no event arrived at all the
                // old admission stands word for word, because a report that
                // saw nothing cannot say what was done. And counts of zero
                // still do not prove the model untouched: whether Revit raises
                // the event for every commit inside a group is NEEDS-CHECKING's
                // to settle, not this sentence's.
                var setupCounted = changed != null && changed.Witnessed
                    ? "what its setup steps did is counted apart under changes, and counts "
                      + "of zero"
                    : "anything a setup step did was kept in the same group and is not "
                      + "counted here, so counts of zero";
                // A JOB THAT ALSO WORKS OUTSIDE THE MODEL HAS A RULE OF ITS OWN:
                // "anything was written" is true of a file, and no undo step holds one.
                var undoRule = outsideTheGroup == null ? UndoRule
                    : HeronTrial.UndoRuleOutside(changed != null && changed.Witnessed,
                                                 changed == null ? 0 : changed.Total, sendsOut);
                verdict = "'" + name + "' was KEPT: Revit accepted the transaction rather than "
                        + "rolling it back. THE COUNTS ABOVE ARE WHAT THIS FRAGMENT DID and "
                        + "nothing more - " + setupCounted + " do not by themselves mean "
                        + "the model is untouched. " + undoRule;
                kind = "kept";

                // THE SAME VERDICT IN ONE SENTENCE AND THE UNDO RULE WHOLE, for
                // a reader that has already printed the paragraph above once
                // in the same batch of calls (5b-407: it was 24.5% of what two
                // family builds sent back, word for word in 170 of 172
                // replies). Article 8's half is the rule, and the rule is
                // never shortened: told to press Ctrl+Z after a run that did
                // nothing, a modeller undoes whatever came before. Only this
                // case has a short form - a rollback, and above all one that
                // did not report success, is printed whole every time.
                brief = "'" + name + "' was KEPT. " + undoRule;

                // D-126: KEPT WITH NOBODY ASKED BECAUSE REVIT COUNTED NO CHANGE,
                // said first rather than left for the reader to infer. Who
                // answered a box that was shown is WithAnswer's to say.
                if (nothingToAsk)
                {
                    verdict = HeronKeepQuestion.NothingToAskSentence + " " + verdict;
                    brief = HeronKeepQuestion.NothingToAskSentence + " " + brief;
                }

                // D-138: KEPT WITH NOBODY ASKED BECAUSE THE MODELLER SAID SO FOR
                // THE JOB - in both forms, so every reply of the job says it,
                // not only the first of a batch.
                if (keptUnderGrant != null)
                {
                    verdict = HeronKeepGrant.KeptSentence(keptUnderGrant) + " " + verdict;
                    brief = HeronKeepGrant.KeptSentence(keptUnderGrant) + " " + brief;
                }
            }
            else if (notKept != null && held && outsideTheGroup != null)
            {
                // ROW 5b-1869 (the owner's answer A on issue #1079, 2026-11-26):
                // A DISCARD OF A PUBLISH, ADMIN OR NO-TRANSACTION JOB IS NOT
                // "NOTHING WAS KEPT". The rollback held for what the job changed
                // in the model; the file it exported, the document it opened or
                // saved, is still there. Said as row 5b-1594 says it below, with
                // how the box ended said as every Discard says it (5b-1991).
                verdict = HeronKeepQuestion.DiscardedOutside(name, outsideTheGroup,
                                                             selectionRestored, notKept);
                kind = "discarded";
            }
            else if (notKept != null)
            {
                // THE MODELLER'S DISCARD IS NOT A ROLLBACK TO TRY AGAIN, and the
                // plain rollback's "send it again with apply" would invite one
                // (Article 25). Its own sentence, with Revit's rollback status,
                // naming how the box ended - pressed Discard, closed unanswered,
                // or never shown - so only a pressed Discard is called the
                // modeller's choice (row 5b-1991).
                // "NOTHING WAS KEPT" ONLY WHEN IT HELD - Revit's status,
                // nothing the run added still standing and nothing it changed
                // still holding, as far as read - like every rollback.
                verdict = HeronKeepQuestion.Discarded(name, held, selectionRestored, notKept)
                        + (rolledBack != null && rolledBack.Stands
                            ? " " + rolledBack.StillThere() : "");
                kind = "discarded";
            }
            else if (held && keptNothing && outsideTheGroup != null)
            {
                // ROW 5b-1869 (the owner's answer A on issue #1079, 2026-11-26):
                // D-160's EMPTY KEEP OF AN ADMIN OR NO-TRANSACTION JOB IS NOT
                // "NOTHING WAS KEPT". Opening a document or a view changes no
                // element, so Revit counts nothing and the empty change is rolled
                // back - but the document or view is still open. (Never a
                // Publish: D-160 keeps one whatever Revit counted.)
                verdict = NothingChangedOutsideSentence(name, outsideTheGroup);
                kind = "unchanged";
            }
            else if (held && keptNothing)
            {
                // D-160: ASKED TO KEEP, AND THERE WAS NOTHING TO KEEP. Not the
                // plain rollback's "send it again with apply" - it was sent with
                // apply, and sending it again would change nothing again.
                verdict = NothingChangedSentence(name);
                kind = "unchanged";
            }
            else if (held && outsideTheGroup != null)
            {
                // ROW 5b-1594 (the owner's "yes", 2026-11-19): NOT "NOTHING WAS
                // KEPT" OF WORK A ROLLBACK CANNOT RETURN. A Publish, an Admin or
                // a no-transaction job sent without apply - how a proof of one is
                // taken (D-55) - did part of its work outside the group: a file
                // exported, a document saved, opened or closed, a view or window
                // changed. The rollback held for what was inside it, so the
                // group's facts stand (`rolledBack` true, kind "rolledBack"), and
                // `outsideStands` beside them says the rest. "Send it again with
                // apply" is not said: it would do the outside part twice.
                verdict = "A ROLLBACK CANNOT TAKE ALL OF THIS BACK. '" + name + "' ran for "
                        + "real as " + outsideTheGroup + ", and Revit reported the transaction "
                        + "group rolled back afterwards"
                        + (rolledBack.Checked > 0 ? ", and " + rolledBack.NoneStanding() : "")
                        + (rolledBack.ChangedChecked > 0 ? ", and " + rolledBack.ChangedReturned() : "")
                        + (rolledBack.Compared > 0 ? ", and " + rolledBack.AllBack("the model") : "")
                        + " - but that takes back only what it changed inside the model. What it "
                        + "did outside the group - a file written, a document saved, opened or "
                        + "closed, a view or window changed - STILL STANDS, and no undo takes it "
                        + "back. The counts above are what it actually did. Do not send it again "
                        + "with apply to keep it: that would do the outside part a second time.";
                kind = "rolledBack";
            }
            else if (held)
            {
                verdict = "NOTHING WAS KEPT. '" + name + "' ran for real and Revit reported the "
                        + "transaction group rolled back afterwards"
                        + (rolledBack.Checked > 0 ? ", and " + rolledBack.NoneStanding() : "")
                        + (rolledBack.ChangedChecked > 0 ? ", and " + rolledBack.ChangedReturned() : "")
                        + (rolledBack.Compared > 0 ? ", and " + rolledBack.AllBack("the model") : "")
                        + ", so the counts above are what it actually did rather than a guess. "
                        + "Send it again with apply to keep it.";
                kind = "rolledBack";
            }
            else if (rolledBack != null && rolledBack.Reported && !rolledBack.Stands)
            {
                // ROW 5b-2354: Revit said rolled back, nothing was seen to stand,
                // and the model could not be compared - so nobody can say.
                verdict = "THE ROLLBACK COULD NOT BE CHECKED. '" + name + "' ran for real. "
                        + rolledBack.ModelSentence();
                kind = "notConfirmed";
            }
            else if (rolledBack != null && rolledBack.Reported)
            {
                // THE TWO WITNESSES DISAGREE, which is section 1c caught in the
                // act rather than reconstructed a day later from the model.
                verdict = "THE ROLLBACK DID NOT HOLD. '" + name + "' ran for real and Revit "
                        + "reported the transaction group rolled back, but "
                        + rolledBack.WhatStands("the model") + " - so THE MODEL STILL "
                        + "HOLDS PART OF THIS CHANGE. " + rolledBack.UndoMayNot()
                        + "Check the thing that was written before trusting anything here, and do not save until you have.";
                kind = "notHeld";
            }
            else
            {
                verdict = "THE ROLLBACK DID NOT REPORT SUCCESS. '" + name + "' ran for real, the "
                        + "rollback was requested, and Revit did not afterwards report the "
                        + "transaction group as rolled back - so THE MODEL MAY STILL HOLD THIS "
                        + "CHANGE. Check the thing that was written before trusting anything "
                        + "here, and do not save until you have."
                        + (rolledBack != null && rolledBack.Stands
                            ? " " + rolledBack.StillThere() : "");
                kind = "notConfirmed";
            }

            // WHAT THE ROLLBACK TOOK FROM THE JOB KEPT BEFORE THIS ONE, said
            // once and straight after the verdict, because it is about work the
            // modeller believes is safe. And what the start of the run found.
            // Both "" almost always, so an ordinary verdict reads as it did.
            var also = applied ? keptNote : (rolledBack == null ? "" : rolledBack.Also());
            if (!string.IsNullOrEmpty(also))
            {
                verdict += " " + also;
                // THIS RUN'S OWN NEWS, so the short form carries it as well.
                if (brief != null) brief += " " + also;
            }

            // ROW 5b-2354: a trial taken back unfinished, or a keep Ctrl+Z may
            // not undo - because it deleted a view, a type or a family.
            if (!string.IsNullOrEmpty(deletedKinds))
            {
                verdict += " " + deletedKinds;
                if (brief != null) brief += " " + deletedKinds;
            }

            // WHAT REVIT RAISED AND HERON DISMISSED, on the verdict itself -
            // the one sentence the chat prints whole, so it reaches the
            // modeller without the server having to learn a new field. Empty
            // when nothing was raised, so a clean run reads exactly as it did.
            var dismissed = said == null ? "" : said.DismissedSentence();
            if (dismissed.Length > 0)
            {
                verdict += " " + dismissed;
                if (brief != null) brief += " " + dismissed;
            }

            // AND THE SHORT FORM BESIDE IT, never instead of it: which of the
            // three this was, and the one sentence a reader that printed the
            // whole paragraph earlier in the batch may print in its place,
            // this run's dismissed warnings included. `verdict` stays whole,
            // so a reader that knows neither field prints exactly what it
            // printed before. Both are written here, by the side that saw
            // whether the group held - the server only chooses between them.
            var fields = new List<string>
            {
                Json.Str("verdictKind", kind),
                Json.Str("verdictShort", brief),
            };

            // WHAT REVIT SAID THE JOB CHANGED: counts by category, the first
            // ids, the totals - and the three whole-job numbers the audit
            // line reads. Every element is in the run record instead.
            if (changed != null) fields.AddRange(changed.ReplyFields());

            // AND EVERY ONE OF THEM, for anything reading the reply rather than
            // the sentence: the sentence quotes a few kinds and counts the rest,
            // and this is where "the rest" is. `warnings` is the move path's
            // field name for the same count, so the two replies agree. Each
            // one names the element ids Revit gave it (row 5b-1889), written
            // by HeronFailureNote.Listed, the one writer of that object.
            var listed = new List<string>();
            if (said != null)
            {
                foreach (var one in said.Dismissed) listed.Add(HeronFailureNote.Listed(one));
            }

            // `rolledBack` MEANS THE ROLLBACK HELD AS FAR AS IT WAS CHECKED -
            // Revit's status AND nothing the run added still standing AND no
            // value it changed still holding, as far as read - so the
            // client's ROLLED BACK label and a proof record's "rolled back"
            // can never sit above a verdict saying it did not hold. Revit's
            // status alone is `rollbackReported`, and the counts behind both
            // are `rollbackCheck`, which is what a run at the PC reads to
            // answer NEEDS-CHECKING's rollback-check rows.
            var check = "";
            if (rolledBack != null)
            {
                check = ",\"rollbackCheck\": " + Json.Obj(
                    Json.Num("added", rolledBack.Added),
                    Json.Num("checked", rolledBack.Checked),
                    Json.Num("standing", rolledBack.Standing),
                    Json.Num("eventNamed", rolledBack.EventNamed),
                    Json.Str("keptJob", rolledBack.KeptJob),
                    Json.Num("keptChecked", rolledBack.KeptChecked),
                    Json.Num("keptLost", rolledBack.Lost),
                    // A16b: of the elements read before the job, how many it
                    // changed, how many were read again after the rollback,
                    // and how many of those still did not read as before.
                    Json.Num("changed", rolledBack.Changed),
                    Json.Num("changedChecked", rolledBack.ChangedChecked),
                    Json.Num("changedStanding", rolledBack.ChangedStanding),
                    // Row 5b-2354: every element in the model before the job,
                    // and how many of those are not in it now.
                    Json.Num("compared", rolledBack.Compared),
                    Json.Num("gone", rolledBack.Gone),
                    Json.Bool("notCompared", rolledBack.NotCompared));
            }

            return answer.Substring(0, answer.Length - 1)
                 + "," + Json.Bool("applied", applied)
                 + "," + Json.Bool("rolledBack", held)
                 + "," + Json.Bool("rollbackReported", rolledBack != null && rolledBack.Reported)
                 // ROW 5b-1594: work outside the group stands - true whenever it
                 // was rolled back as `held && outsideTheGroup` says above: a run
                 // without apply, and since row 5b-1869 a Discard and D-160's
                 // empty keep of the same jobs. Never for a kept run.
                 + "," + Json.Bool("outsideStands", !applied && held && outsideTheGroup != null)
                 + check
                 + "," + Json.Num("warnings", said == null ? 0 : said.DismissedCount)
                 + "," + Json.Arr("warningsDismissed", listed)
                 + "," + Json.Str("verdict", verdict)
                 + "," + string.Join(",", fields) + "}";
        }

        /// <summary>How many generated lines sit in front of the snippet.</summary>
        private static int PrologueLines(string prologue)
        {
            if (string.IsNullOrEmpty(prologue)) return 0;
            var count = 0;
            foreach (var c in prologue) if (c == '\n') count++;
            return count;
        }

        /// <summary>
        /// Where this run's inputs came from, for the answer to carry. Set by
        /// BindNeeds, read by Report. Single-threaded by construction: every
        /// operation arrives on the Revit API thread, one at a time.
        /// </summary>
        private static string Note;

        /// <summary>
        /// What the LAST fragment left behind, so the next one can consume it.
        /// D-29's whole design is a filter's provides feeding an action's
        /// needs, and this is the only place that hand-off can live: the
        /// client cannot hold a Revit Element across a wire.
        ///
        /// ONE CHAIN PER CHAT, AND THAT IS THE WHOLE POINT OF THIS TYPE.
        /// It began as a single static dictionary, which is correct exactly as
        /// long as one chat can talk to one Revit at a time - and that is true
        /// today only because HeronLease refuses the second one. So the lease
        /// was load-bearing for a bug rather than for a policy: remove it, let
        /// two chats interleave small read fragments the way the dispatcher's
        /// queue already allows, and chat B's action would bind chat A's
        /// filter output. Two people, one clipboard.
        ///
        /// Nobody would have seen it. Both chats get a plausible answer, both
        /// are told the elements came "from the previous fragment", and the
        /// only wrong thing is WHOSE.
        ///
        /// AND IT HAPPENED, BECAUSE THE KEY WAS THE PERSON. The chains were
        /// keyed on the bridge's `client`, and `.mcp.json` sends one value from
        /// every chat - so the owner's own chats shared one clipboard. Since
        /// D-141 the key is the request's conversation (HeronConversation).
        ///
        /// KEYED BY DOCUMENT TOO, AND DROPPED WHEN IT CHANGES. Elements belong
        /// to the document they were read from. Handing a list from one model
        /// to a fragment running against another is not a slightly wrong
        /// answer - Revit throws, or an id that means one thing in one file
        /// means something else in the other.
        /// </summary>
        /// <summary>
        /// Which placement of a linked model a carried list was read through -
        /// Q-111 (a). Held as the placement's id in THIS model and the linked
        /// model's DocumentKey, never a Document (revit-addin-conventions) and
        /// never a title alone (row 5b-1164). `Placement` is null when none
        /// could be named, and `Why` then says so (HeronBindingNote.NoPlacement).
        /// </summary>
        private sealed class LinkSource
        {
            public ElementId Placement;
            public string LinkKey;
            public string Why;
        }

        private sealed class Chain
        {
            public readonly Dictionary<string, object> Values =
                new Dictionary<string, object>(StringComparer.Ordinal);

            // FRAGMENT-ISSUES ROW 75: for a carried name whose elements came
            // from ANOTHER document - a link - which documents those were.
            // `Document` below is whose run this was; it cannot say that one
            // list inside it belongs to a link. Written only through Keep, so
            // a name never carries another value's record.
            public readonly Dictionary<string, List<string>> Elsewhere =
                new Dictionary<string, List<string>>(StringComparer.Ordinal);

            // ROW 5b-2056: WHO LEFT EACH NAME. A chain keeps the names an
            // earlier run left beside the ones a later run writes, and `By`
            // below is only the newest - so an older `elements` was labelled
            // with the setup step that ran after it. Written only through Keep,
            // from `By` as it stands when the name is kept.
            public readonly Dictionary<string, string> MadeBy =
                new Dictionary<string, string>(StringComparer.Ordinal);

            // ROW 5b-2025: THE NAMES A SETUP STEP OF THE RUN IN PROGRESS LEFT,
            // inside that run's open group (OpenGroup). What such a step made
            // under `created` is bound before the Revit selection
            // (HeronBindingNote.CreatedBeforeSelection). Emptied by the run's
            // own Remember at its end, so it never speaks for a later request.
            public readonly HashSet<string> FromSetup =
                new HashSet<string>(StringComparer.Ordinal);

            // OPEN-QUESTIONS Q-111 (a), 2026-12-03: for a carried name whose
            // elements ALL came from ONE linked model, which placement of it in
            // this model they were read through - or why none could be named.
            // Read only by a need whose card says `linked: read`; every other
            // need is refused by Elsewhere above as before. Written only
            // through Keep, beside Elsewhere, so the two never describe
            // different values.
            public readonly Dictionary<string, LinkSource> Linked =
                new Dictionary<string, LinkSource>(StringComparer.Ordinal);

            public void Keep(string name, object value, List<string> elsewhere)
            {
                Keep(name, value, elsewhere, null);
            }

            public void Keep(string name, object value, List<string> elsewhere, LinkSource linked)
            {
                Values[name] = value;
                if (elsewhere != null && elsewhere.Count > 0) Elsewhere[name] = elsewhere;
                else Elsewhere.Remove(name);
                if (linked != null && elsewhere != null && elsewhere.Count > 0) Linked[name] = linked;
                else Linked.Remove(name);
                MadeBy[name] = By;
                if (OpenGroup) FromSetup.Add(name);
                else FromSetup.Remove(name);
            }

            public void Clear()
            {
                Values.Clear();
                Elsewhere.Clear();
                Linked.Clear();
                MadeBy.Clear();
                FromSetup.Clear();
            }

            public string Document;         // whose elements these are - its TITLE, for the words
            public string By;               // the fragment that left them

            // AND WHICH MODEL THAT IS, BY WHAT IDENTIFIES IT - FRAGMENT-ISSUES
            // 5b row 1164. The chain was matched to a model by its title alone,
            // a few hundred lines from InDocument's own sentence that a title
            // is not an identity: two files can share one, and ids taken in
            // one could be bound in the other and looked up there by number.
            // RevitOperations.DocumentKey - CreationGUID where the release has
            // one, path, title - the key the rollback witness and the grant
            // use. A Save As makes a new key, so what was carried is dropped:
            // the safe side, and the next step says nothing is carried.
            public string Key;

            /// <summary>Whether these values were taken in `target` - never by title alone.</summary>
            public bool Of(Document target)
            {
                if (target == null || Key == null) return false;
                string key;
                try { key = RevitOperations.DocumentKey(target); }
                catch (Exception) { return false; }
                return string.Equals(Key, key, StringComparison.Ordinal);
            }

            // WHAT THE PRODUCER RAN WITH, and the reason it is here rather
            // than only `By`. Two runs of `select-by-category-name` leave
            // `elements` under the same name and by the same fragment; only
            // the inputs tell "the pipes in this view" from "the walls in
            // another". A consumer checking the fragment name alone would
            // accept either. docs/36.
            public string Inputs;

            // Q-89: HOW THE RUN THAT LEFT THESE WAS TAKEN BACK - a dry run, a
            // proof's trial, a Discard (HeronBindingNote.TakenBack) - or null
            // when what it left stands in the model. While it is set nothing
            // here is bound, by name or by expectation.
            public string TakenBack;

            // ROW 5b-1743: SET WHILE WHAT IS HERE WAS LEFT BY AN ARRANGEMENT
            // STEP INSIDE A WRITE'S OWN GROUP, and the run that opened it has
            // not reached its end. The fragment after the step binds it, inside
            // the same request; the run's own Remember clears it at its end,
            // with how it was taken back when it was (Q-89). A run that stops
            // before that end - it threw, its clock tripped, a dialog or a
            // later step stopped it - leaves it set, its group rolled back, and
            // the next request turns it into TakenBack (StoppedPartWay) before
            // anything binds, so nothing it made is handed on.
            public bool OpenGroup;

            public DateTime TouchedUtc;
        }

        private static readonly Dictionary<string, Chain> Chains =
            new Dictionary<string, Chain>(StringComparer.Ordinal);

        /// <summary>
        /// The last KEPT job's elements in each model, and the write job being
        /// watched now - the chain store's neighbour because it is the same kind
        /// of thing: state that outlives one request, about one document, held
        /// as strings so no Document is ever kept (revit-addin-conventions).
        ///
        /// KEYED BY DOCUMENT, NOT BY CHAT. A chain is one chat's working state;
        /// a kept job is the model's history, and a second chat's preview that
        /// takes it is exactly the case this exists to catch.
        ///
        /// Single-threaded by construction, like Chains: every request and
        /// every DocumentChanged event arrives on Revit's own thread.
        /// </summary>
        private static readonly HeronRollbackWitness Witness = new HeronRollbackWitness();

        /// <summary>
        /// D-157's undo guard, held by RevitUndo - which names no compiler, so
        /// a closing model or a sync can reach it without loading Roslyn - and
        /// fed from here by the keep and the permanent listener.
        /// </summary>
        private static HeronUndoGuard Undo { get { return RevitUndo.Guard; } }

        /// <summary>
        /// Start watching one write job: count the last kept job's elements as
        /// they stand now, and arm the listener for what this job adds. Opened
        /// just before the group starts, disposed when the job's request ends.
        /// </summary>
        internal static HeronRollbackWitness.Watch Watch(Document doc, string job, string label,
                                                         Dictionary<string, ElementId> model)
        {
            try
            {
                var watch = Witness.Begin(WitnessKey(doc), job, label, Resolver(doc));
                // Row 5b-2354: what the rollback is compared with. Null, a model
                // that could not be listed, is remembered as that.
                watch.ReadModel(() => model == null ? null : model.Keys);
                return watch;
            }
            catch (Exception ex)
            {
                // A job is never refused for want of a witness - but nothing was
                // listed to compare with, so its rollback is never called held
                // (row 5b-2354).
                HeronApplication.Log("Rollback watch could not start: " + ex.Message);
                var unwatched = Witness.Begin(null, job, label, null);
                unwatched.ReadModel(null);
                return unwatched;
            }
        }

        /// <summary>The same, listing the model itself - RevitWrite's move and RevitCapture's picture.</summary>
        internal static HeronRollbackWitness.Watch Watch(Document doc, string job, string label)
        {
            return Watch(doc, job, label, ModelIds(doc));
        }

        /// <summary>
        /// A document's identity as the three strings Report sends - the
        /// model's own CreationGUID where the release has one (2024 on), its
        /// path, its title. The guid alone is shared by copies of one model, so
        /// two copies open at once are told apart by path; a Save As starts a
        /// new key, which costs a sample and never a false alarm.
        /// </summary>
        private static string WitnessKey(Document doc)
        {
            // ONE KEY, ONE OWNER: the undo guard (D-157), the keep grant and the
            // model hold key the same models by it, and HeronApplication asks
            // it without naming this class. RevitUndo carried a third copy.
            return RevitOperations.DocumentKey(doc);
        }

        /// <summary>
        /// "Is this element still in the model?" for HeronRollbackWitness:
        /// true, false, or null when Revit could not be asked. Used at once and
        /// never stored, so the Document it closes over is not kept.
        /// </summary>
        private static Func<string, bool?> Resolver(Document doc)
        {
            return uniqueId =>
            {
                if (doc == null) return null;
                try { return doc.GetElement(uniqueId) != null; }
                catch { return null; }
            };
        }

        /// <summary>
        /// "What does this element read now?" for HeronRollbackWitness - D-156's
        /// reader, by UniqueId, or null when it could not be read. Used at once
        /// and never stored, like Resolver.
        /// </summary>
        private static Func<string, HeronReadBack.Values> Reader(Document doc)
        {
            return uniqueId => RevitReadBack.One(doc, uniqueId);
        }

        /// <summary>
        /// The permanent DocumentChanged listener, subscribed in OnStartup.
        /// </summary>
        internal static void Listen(Autodesk.Revit.ApplicationServices.ControlledApplication application)
        {
            application.DocumentChanged += OnDocumentChanged;
        }

        internal static void StopListening(Autodesk.Revit.ApplicationServices.ControlledApplication application)
        {
            application.DocumentChanged -= OnDocumentChanged;
        }

        /// <summary>
        /// What Revit reports after every transaction in every open model - the
        /// minimal added-ids collector the rollback check needs, and the undo
        /// watcher that keeps a modeller's Ctrl+Z from reading as Heron's loss.
        ///
        ///   committed while a job    the elements it added are counted, and
        ///   is watched               up to 200 sampled by UniqueId
        ///   a group rolled back      what Revit says it removed, compared with
        ///   while a job is watched   what the job added - carried on the reply
        ///                            for NEEDS-CHECKING, decided on by nothing
        ///   undone / redone          a kept job's own undo entry marks its
        ///                            elements as expected to go, or back
        ///
        /// CHEAP WHEN THERE IS NOTHING TO WATCH, because this runs on every
        /// edit the modeller makes: one comparison when nothing is kept and no
        /// job is armed. AND NOTHING ESCAPES IT - this is Revit's own thread,
        /// inside Revit's own commit.
        /// </summary>
        private static void OnDocumentChanged(object sender,
            Autodesk.Revit.DB.Events.DocumentChangedEventArgs e)
        {
            try
            {
                // D-157: EVERY CHANGE TO A MODEL WHERE HERON KEPT ONE, heard
                // before the witness's own early return - a Ctrl+Z or the
                // modeller's own edit between two jobs is exactly what the undo
                // guard is for. One dictionary test when Heron has kept nothing.
                if (Undo.Any) HearForUndo(e);

                var armed = Witness.Armed;
                if (armed == null && !Witness.Any) return;

                var operation = e.Operation;
                if (operation == Autodesk.Revit.DB.Events.UndoOperation.TransactionUndone
                    || operation == Autodesk.Revit.DB.Events.UndoOperation.TransactionRedone)
                {
                    if (!Witness.Any) return;
                    var key = WitnessKey(e.GetDocument());
                    if (operation == Autodesk.Revit.DB.Events.UndoOperation.TransactionUndone)
                        Witness.Undone(key, e.GetTransactionNames());
                    else
                        Witness.Redone(key, e.GetTransactionNames());
                    return;
                }

                if (armed == null) return;

                var doc = e.GetDocument();
                if (WitnessKey(doc) != armed.Document) return;

                if (operation == Autodesk.Revit.DB.Events.UndoOperation.TransactionCommitted)
                {
                    foreach (var id in e.GetAddedElementIds())
                    {
                        if (!armed.Counts(id.ToString())) continue;
                        Element element = null;
                        try { element = doc.GetElement(id); } catch { }
                        if (element != null) armed.Sampled(element.UniqueId);
                    }
                }
                else if (operation == Autodesk.Revit.DB.Events.UndoOperation.TransactionGroupRolledBack)
                {
                    var removed = new List<string>();
                    foreach (var id in e.GetDeletedElementIds()) removed.Add(id.ToString());
                    armed.RollbackNamed(removed);
                }
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Rollback watch missed a change: " + ex.Message);
            }
        }

        /// <summary>
        /// One DocumentChanged, told to the undo guard. A commit while Heron's
        /// own job is armed in the same model is the job's own - inside its
        /// group - and covers nothing. Nothing escapes into Revit's event.
        ///
        /// A CHANGE IT COULD NOT READ IS NOT IGNORED (row 5b-1607). It only
        /// logged the failure once, and the guard went on saying nothing had
        /// changed. Now the model it happened in - every model, when even that
        /// could not be read - refuses from then on.
        /// </summary>
        private static void HearForUndo(Autodesk.Revit.DB.Events.DocumentChangedEventArgs e)
        {
            string key = null;
            try
            {
                key = WitnessKey(e.GetDocument());
                var armed = Witness.Armed;
                var ours = armed != null && armed.Document == key;
                var names = e.GetTransactionNames();
                switch (e.Operation)
                {
                    case Autodesk.Revit.DB.Events.UndoOperation.TransactionCommitted:
                        Undo.Committed(key, names, ours);
                        break;
                    case Autodesk.Revit.DB.Events.UndoOperation.TransactionUndone:
                        Undo.UndoneIn(key, names);
                        break;
                    case Autodesk.Revit.DB.Events.UndoOperation.TransactionRedone:
                        Undo.RedoneIn(key, names);
                        break;
                }
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Undo guard missed a change: " + ex.Message);
                try { Undo.Doubt(key, "Heron could not read a change Revit reported here"); }
                catch (Exception) { }
            }
        }

        /// <summary>
        /// The reply for a job that left a transaction of its own open - its
        /// group neither kept nor rolled back - with the undo guard told
        /// first (D-157, row 5b-1607): what is on the undo list now is not
        /// something Heron can vouch for, so an older keep is no longer
        /// offered to `undo_own`. The reply itself is handed back unchanged.
        ///
        /// AND NOT CALLED ROLLED BACK. Its code, `operation_failed`, reads as a
        /// rollback that held unless the reply says otherwise, and none was
        /// made here: until 2026-12-21 the chat's outcome line said ROLLED BACK
        /// beside a message saying Heron could not roll it back. A job with no
        /// group (D-192) has a code of its own that says so.
        /// </summary>
        private static string LeftOpen(Document target, string name, string reply)
        {
            RevitUndo.Doubt(target, "Heron's job '" + name + "' left a transaction of its own open");
            if (!RanWithNoGroup) RevitDispatcher.NoteRollback(false, false);
            return reply;
        }

        /// <summary>
        /// A kept reply with what the undo guard holds for the model straight
        /// after the keep, as `undoState` - "onTop" when Heron can send Revit's
        /// Undo for this change while nothing else changes the model, "nothing"
        /// when Revit counted nothing in it, "unsure" otherwise. The chat's
        /// revit_change says one line from it, and nothing when an add-in
        /// from before this field sends none (D-157).
        /// </summary>
        private static string WithUndoState(string verdict, Document doc)
        {
            var state = RevitUndo.StateOf(doc);
            if (state == null || string.IsNullOrEmpty(verdict)
                || !verdict.EndsWith("}", StringComparison.Ordinal))
                return verdict;
            // AND THE GUARD'S OWN REASON WHEN IT IS UNSURE, so the chat says what
            // it is - an Undo still outstanding above all - and not a guess.
            var why = RevitUndo.WhyOf(doc);
            return verdict.Substring(0, verdict.Length - 1) + "," + Json.Str("undoState", state)
                 + (string.IsNullOrEmpty(why) ? "" : "," + Json.Str("undoWhy", why)) + "}";
        }

        /// <summary>
        /// How long a chat's carried values survive without being touched.
        ///
        /// A chain is working state between two fragments of one batch, which
        /// is seconds. This is a housekeeping bound rather than a feature: a
        /// Revit left open for a week must not accumulate a dictionary of
        /// Element ids per chat that ever spoke to it.
        /// </summary>
        private static readonly TimeSpan ChainLifetime = TimeSpan.FromMinutes(30);

        /// <summary>The most chats whose chains are kept at once.</summary>
        private const int MaxChains = 16;

        /// <summary>
        /// This chat's chain, or null.
        ///
        /// NO CLIENT ID MEANS NO CHAIN, DELIBERATELY. A request that does not
        /// say who is asking cannot be given carried values, because there is
        /// no honest answer to "whose were they" - and falling back to a
        /// shared bucket is exactly the bug this type exists to remove. Such a
        /// caller still runs fragments; it just cannot chain them, and the
        /// refusal it gets names what was missing like any other. Since D-141
        /// Run never passes an empty one: a request with no conversation gets
        /// a chat of its own for that one request (HeronConversation.ChatOf),
        /// so its setup steps still feed its fragment and nothing outlives it.
        /// </summary>
        /// <summary>
        /// Why the carried values are NOT the ones the caller asked for, or
        /// null when they are.
        ///
        /// THE SHAPE OF AN EXPECTATION is the producer's name, optionally with
        /// the inputs the caller cares about:
        ///
        ///     select-by-categories
        ///     select-by-categories where categories=Pipes, Pipe Fittings
        ///
        /// ONLY THE NAMED INPUTS ARE COMPARED, and the rest are ignored on
        /// purpose. Demanding every value match would make a caller restate
        /// the producer's whole request to consume one list, and it would
        /// refuse a correct hand-over the moment an unrelated default moved.
        /// The caller declares what it cares about; docs/36 s8.
        ///
        /// EVERY REFUSAL NAMES BOTH SIDES. "the chain does not match" sends a
        /// reader to look at the wrong fragment; "you expected X and
        /// filter-elements-by-category left Y" is the answer itself.
        /// </summary>
        private static string ChainDisagrees(Chain chain,
                                             Dictionary<string, object> carried,
                                             string expect,
                                             Document target)
        {
            string wantedBy = expect;
            string wantedInputs = null;

            var split = expect.IndexOf(" where ", StringComparison.OrdinalIgnoreCase);
            if (split >= 0)
            {
                wantedBy = expect.Substring(0, split).Trim();
                wantedInputs = expect.Substring(split + 7).Trim();
            }

            // Q-89: LEFT BY A RUN THAT WAS TAKEN BACK - a dry run, a proof's
            // trial, a Discard. Asked first: whatever is expected, everything
            // carried was replaced by that run, and none of it may be bound.
            if (chain != null && chain.Of(target) && chain.TakenBack != null)
            {
                return Json.Error("chain_taken_back",
                    HeronBindingNote.CarriedFromTakenBack(wantedBy, chain.By, chain.TakenBack,
                                                          target.Title));
            }

            // NOTHING CARRIED AT ALL. Said apart from a mismatch because they
            // are different faults: one is "the producer did not run", the
            // other is "a different producer ran".
            if (chain == null || carried == null || carried.Count == 0)
            {
                return Json.Error("chain_empty",
                    "This request expects values left by '" + wantedBy + "', and "
                    + "nothing is carried for this chat on '" + target.Title + "'. "
                    + "Either that fragment has not run yet, it ran against another "
                    + "model, or the chain was reset between them. NOTHING WAS BOUND "
                    + "and no fragment ran.");
            }

            if (!string.Equals(chain.By, wantedBy, StringComparison.OrdinalIgnoreCase))
            {
                return Json.Error("chain_mismatch",
                    "This request expects values left by '" + wantedBy + "', but what "
                    + "is carried was left by '" + (chain.By ?? "(unknown)") + "'"
                    + (string.IsNullOrEmpty(chain.Inputs)
                        ? "" : " running with " + chain.Inputs)
                    + ". Binding them anyway is how a job acts on elements nobody "
                    + "remembers collecting. NOTHING WAS BOUND and no fragment ran.");
            }

            if (!string.IsNullOrEmpty(wantedInputs))
            {
                var actual = chain.Inputs ?? "";

                foreach (var piece in wantedInputs.Split(';'))
                {
                    var want = piece.Trim();
                    if (want.Length == 0) continue;

                    if (!SuppliedCarries(actual, want))
                    {
                        return Json.Error("chain_inputs_differ",
                            "This request expects '" + wantedBy + "' to have run with "
                            + "'" + want + "', and what is carried was produced by it "
                            + "running with " + (actual.Length == 0
                                ? "no caller values at all" : "'" + actual + "'")
                            + ". The right fragment left these, with different inputs - "
                            + "so they are a different set of elements. NOTHING WAS "
                            + "BOUND and no fragment ran.");
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Whether what the producer RAN WITH carries exactly this pair.
        ///
        /// A SEGMENT, NOT A SUBSTRING, and the difference is the whole check.
        /// This was `actual.IndexOf(want, OrdinalIgnoreCase) >= 0`, and a
        /// substring search PASSES the case this refusal exists to stop:
        /// `DescribeSupplied` renders "categories=Pipes; view=Level 10", so
        /// an expectation of `categories=Pipe` is found inside
        /// `categories=Pipes`, and `view=Level 1` inside `view=Level 10`.
        /// Those are different sets of elements - which is this refusal's own
        /// closing sentence. It was loose in the other direction too:
        /// `s=Pipes` is a substring of `categories=Pipes`, so a truncated
        /// NAME passed as well.
        ///
        /// SPLITTING ON ';' IS WHAT THE OTHER SIDE ALREADY DOES. The caller's
        /// `wantedInputs` is split the same way before it gets here, so a
        /// value containing a semicolon is already two expectations rather
        /// than one - the two sides now agree about that rather than
        /// disagreeing quietly. `DescribeSupplied` does not escape a
        /// semicolon in a value either; that is a rendering limit of the
        /// chain and is the same on both sides.
        ///
        /// FRAGMENT-ISSUES section 5b.
        /// </summary>
        private static bool SuppliedCarries(string actual, string want)
        {
            foreach (var piece in (actual ?? "").Split(';'))
            {
                if (string.Equals(piece.Trim(), want, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static Chain ChainFor(string client, bool create)
        {
            if (string.IsNullOrEmpty(client)) return null;

            Sweep();

            Chain chain;
            if (Chains.TryGetValue(client, out chain))
            {
                chain.TouchedUtc = DateTime.UtcNow;
                return chain;
            }

            if (!create) return null;

            chain = new Chain { TouchedUtc = DateTime.UtcNow };
            Chains[client] = chain;
            return chain;
        }

        private static void Forget(string client)
        {
            if (string.IsNullOrEmpty(client)) return;
            Chains.Remove(client);
        }

        /// <summary>
        /// FRAGMENT-ISSUES ROW 5b-1743. A chain still marked OpenGroup when a
        /// new request arrives was left by an arrangement step of a write
        /// that stopped before its end - the fragment threw, the run clock
        /// tripped, a Revit dialog or a later step stopped it - so its group
        /// was rolled back with everything the steps made. It is marked taken
        /// back (HeronBindingNote.StoppedPartWay), and Q-89's refusals do the
        /// rest: nothing it holds is bound, by name or by expectation, and the
        /// next run that leaves values starts the chain afresh.
        /// </summary>
        private static void MarkStoppedPartWay(string client)
        {
            var chain = ChainFor(client, false);
            if (chain == null || !chain.OpenGroup) return;
            chain.TakenBack = HeronBindingNote.StoppedPartWay(true, chain.TakenBack);
            chain.OpenGroup = false;
        }

        /// <summary>
        /// Drops every chain kept for a request that named no conversation -
        /// HeronConversation.ChatOf's one-request chats (D-141). Called as each
        /// run begins, so one lives exactly as long as its request, and a run
        /// of older clients' requests can never crowd a chat's own chain out
        /// past MaxChains.
        /// </summary>
        private static void ForgetOneRequestChains()
        {
            List<string> ended = null;
            foreach (var key in Chains.Keys)
            {
                if (!HeronConversation.IsOneRequest(key)) continue;
                if (ended == null) ended = new List<string>();
                ended.Add(key);
            }
            if (ended == null) return;
            foreach (var key in ended) Chains.Remove(key);
        }

        /// <summary>
        /// Drop what is stale, and the oldest if there are too many. Element
        /// ids are small, but a dictionary per chat for the life of a Revit
        /// process is still a leak nobody would ever look for.
        /// </summary>
        private static void Sweep()
        {
            var now = DateTime.UtcNow;

            var stale = new List<string>();
            foreach (var entry in Chains)
                if (now - entry.Value.TouchedUtc > ChainLifetime) stale.Add(entry.Key);
            foreach (var key in stale) Chains.Remove(key);

            while (Chains.Count > MaxChains)
            {
                string oldest = null;
                var when = DateTime.MaxValue;
                foreach (var entry in Chains)
                    if (entry.Value.TouchedUtc < when) { when = entry.Value.TouchedUtc; oldest = entry.Key; }
                if (oldest == null) break;
                Chains.Remove(oldest);
            }
        }

        /// <summary>
        /// Turn the declared contract into real values and a typed prologue.
        /// Returns null when every need is bound, or the refusal.
        ///
        /// THE PROLOGUE IS THE COMPILE GATE'S METHOD SIGNATURE, WRITTEN OUT.
        /// tools/check-fragments-compile.py wraps a snippet in a method whose
        /// parameters are its declared needs; this puts the same names in
        /// scope as locals of the same declared types. That is why the two
        /// agree - not because two lists are kept level, but because both are
        /// generated from the one contract.
        ///
        /// IT REFUSES RATHER THAN SUPPLYING AN EMPTY LIST. An action handed
        /// zero elements reports "0 changed" and looks like a success, and a
        /// modeller reads that as "there was nothing to do". Every fragment in
        /// this library was written to distinguish those; the host must not be
        /// the thing that collapses them.
        /// </summary>
        private static string BindNeeds(List<Dictionary<string, string>> needs,
                                        HeronFragmentGlobals globals,
                                        Document target,
                                        UIDocument uidoc,
                                        HashSet<string> bound,
                                        string client,
                                        Dictionary<string, string> supplied,
                                        string expect,
                                        bool reading,
                                        out string prologue,
                                        out string binding)
        {
            prologue = "";
            binding = null;

            // THIS CHAT'S carried values, and no other chat's - and none a run
            // that was taken back left (Q-89): an expectation is refused for
            // them below, and a need is never filled from them by name.
            var chain = ChainFor(client, false);
            var carried = chain != null && chain.Of(target)
                          && chain.TakenBack == null
                ? chain.Values : null;

            // THE EXPECTATION, CHECKED ONCE AND BEFORE ANYTHING BINDS.
            //
            // Once, because a per-need check would say the same thing as many
            // times as the fragment has needs. Before, because the point is to
            // refuse INSTEAD of binding - a check after the fact is the
            // binding note, which this repository already has and which is
            // read by a person afterwards (fragment-proving rule 5). docs/36.
            if (!string.IsNullOrEmpty(expect))
            {
                var wrong = ChainDisagrees(chain, carried, expect, target);
                if (wrong != null) return wrong;
            }

            var lines = new StringBuilder();
            var how = new List<string>();
            var unmet = new List<string>();
            var fromRequest = new List<string>();

            // The selection, read ONCE. It belongs to the document on screen,
            // so it is only a candidate when that is the document being read -
            // THAT document, by Revit's own identity, not one of the same title
            // (row 5b-1902). Two models of one title can be open at once, and a
            // title match bound the selection in one to a run in the other,
            // its ids then looked up there by number. Document.Equals is what
            // InDocument already asks, 2020 to 2027.
            IList<ElementId> selected = null;
            // AND WHAT IS PICKED INSIDE A LINK, which GetElementIds leaves out
            // (row 5b-2612). Only ever SAID, never bound: those ids belong to
            // another document.
            IDictionary<string, int> pickedInLinks = null;
            var linksNotAsked = false;
            if (uidoc != null)
            {
                try
                {
                    var active = uidoc.Document;
                    if (active != null && active.Equals(target))
                    {
                        var ids = uidoc.Selection.GetElementIds();
                        if (ids != null && ids.Count > 0) selected = new List<ElementId>(ids);
                        pickedInLinks = PickedInLinks(uidoc, active, out linksNotAsked);
                    }
                }
                catch { selected = null; }
            }

            // HOW MANY NEEDS COULD THE SELECTION ANSWER. This is asked before
            // anything is bound, and it is the reason UNJOIN_GEOMETRY cannot
            // quietly run on one set of elements twice. "first" and "second"
            // are both unbound lists of elements; one selection cannot say
            // which is which, and picking one is a wrong answer that looks
            // exactly like a right one.
            var selectable = 0;
            foreach (var need in needs)
            {
                string nm, ty, src;
                if (!Fields(need, out nm, out ty, out src)) continue;
                if (bound.Contains(nm)) continue;
                if (src == "request") continue;
                // Under the name the CHAIN would carry it by, which is not
                // always the need's own - see Binds. Asking for `targets` here
                // is what made a need the chain could fill look like one only
                // the selection could, and sent it to the selection branch.
                if (carried != null && carried.ContainsKey(Binds(need, nm))) continue;
                if (IsElementList(ty)) selectable++;
            }

            // Q-111 (a): a need marked `linked: placement` is filled after the
            // loop, with the placement of the link a `linked: read` need was
            // read through - never from the chain by name, where an earlier
            // step's `linkTransform` may be another link's.
            var placementNeeds = new List<string>();
            Transform linkedPlacement = null;
            string linkedFrom = null;

            foreach (var need in needs)
            {
                string name, type, source;
                if (!Fields(need, out name, out type, out source))
                {
                    return Json.Error("bad_contract",
                        "A needs entry arrived without a usable name and type. The " +
                        "contract crossing the wire is the fragment's own, so this is a " +
                        "fault in fragment.yaml or in the client that read it, not " +
                        "something the model can answer.");
                }

                // The three the host has always had. Already in scope as
                // fields on the globals object - a prologue line would only
                // shadow them.
                if (name == "doc" || name == "uidoc" || name == "app")
                {
                    bound.Add(name);
                    continue;
                }

                // D-112's failure discipline. Run puts the object in before the
                // script starts, on the write path only; this is the line that
                // names it for the fragment.
                if (name == EditScopeNeed)
                {
                    bound.Add(name);
                    lines.Append("IFailuresPreprocessor ").Append(name)
                         .Append(" = (IFailuresPreprocessor)__heron[\"").Append(name)
                         .Append("\"];\n");
                    how.Add(name + " - Heron's failure discipline, for the transactions "
                            + "the fragment opens itself");
                    continue;
                }

                // D-125: the switch that says "run me with no transaction
                // open". There is nothing to hand the fragment, so it is bound
                // as a constant it can ignore - the declaration is the point.
                if (name == NoTransactionNeed)
                {
                    bound.Add(name);
                    lines.Append("bool ").Append(name).Append(" = true;\n");
                    how.Add(name + " - run with no transaction open (D-125)");
                    continue;
                }

                // D-192: the switch that says "open no group in the model I am
                // aimed at - I work only outside it". Bound as a constant for
                // D-125's reason: the declaration is the point, and Run reads it.
                if (name == NoGroupNeed)
                {
                    bound.Add(name);
                    lines.Append("bool ").Append(name).Append(" = true;\n");
                    how.Add(name + " - run with no transaction group open in the model it is "
                            + "aimed at, which it changes nothing in (D-192)");
                    continue;
                }

                // Q-86: the label that says the fragment waits for the
                // modeller. Bound as a constant for D-125's reason - the
                // declaration is the point, and Run holds the timers for it.
                if (name == WaitsForModellerNeed)
                {
                    bound.Add(name);
                    lines.Append("bool ").Append(name).Append(" = true;\n");
                    how.Add(name + " - Revit waits for the modeller, and Heron holds its timers "
                            + "for them (Q-86)");
                    continue;
                }

                // D-114: the answer to Revit's "Family Already Exists" dialog,
                // for a fragment that reloads. A factory, so the fragment says
                // whether parameter values are overwritten - see FamilyReload.
                if (name == FamilyLoadNeed)
                {
                    bound.Add(name);
                    globals.__heron[name] = new Func<bool, IFamilyLoadOptions>(
                        values => new FamilyReload(values));
                    lines.Append("Func<bool, IFamilyLoadOptions> ").Append(name)
                         .Append(" = (Func<bool, IFamilyLoadOptions>)__heron[\"").Append(name)
                         .Append("\"];\n");
                    how.Add(name + " - Heron's answer to Revit's Family Already Exists dialog");
                    continue;
                }

                // D-228: the answer to Revit's "Duplicate Types" question in a
                // copy between projects - this project's types are kept. One
                // object per run, so its ToString says what this run was asked.
                if (name == DuplicateTypesNeed)
                {
                    bound.Add(name);
                    globals.__heron[name] = new KeepThisProjectsTypes();
                    lines.Append("IDuplicateTypeNamesHandler ").Append(name)
                         .Append(" = (IDuplicateTypeNamesHandler)__heron[\"").Append(name)
                         .Append("\"];\n");
                    how.Add(name + " - Heron's answer to Revit's Duplicate Types question: "
                            + "this project's types are kept (D-228)");
                    continue;
                }

                // Q-69: the fragment's way to ask for a save of the document
                // it works in. The add-in does it after the group has closed -
                // after a Keep, or a preview whose rollback held, never after a
                // Discard (D-171) - see RevitFragmentSave.cs. NEVER ON THE READ
                // PATH: a read has no group to close, so nothing there says the
                // run was a preview or a Keep.
                if (name == SaveWhenKeptNeed)
                {
                    if (reading)
                    {
                        return Json.Error("needs_write_path",
                            "This fragment asks Heron to save the model once its Undo entry has "
                            + "closed, so it runs only as a change - never as a read. Nothing was "
                            + "run and nothing was saved.");
                    }
                    bound.Add(name);
                    globals.__heron[name] = SaveAsk.Bind(globals.__heron);
                    lines.Append("Action<string, bool> ").Append(name)
                         .Append(" = (Action<string, bool>)__heron[\"").Append(name)
                         .Append("\"];\n");
                    how.Add(name + " - Heron saves this model once its Undo entry has closed, "
                            + "after a Keep or a preview, never after a Discard (Q-69, D-171)");
                    continue;
                }

                // Row 5b-1824: the same, for ANOTHER open document - its file,
                // and whether its window is closed once it is saved. Refused on
                // the read path for the same reason.
                if (name == SaveOtherWhenKeptNeed)
                {
                    if (reading)
                    {
                        return Json.Error("needs_write_path",
                            "This fragment asks Heron to save another open document once its Undo "
                            + "entry has closed, so it runs only as a change - never as a read. "
                            + "Nothing was run and nothing was saved.");
                    }
                    bound.Add(name);
                    globals.__heron[name] = SaveAsk.BindOther(globals.__heron);
                    lines.Append("Action<string, bool> ").Append(name)
                         .Append(" = (Action<string, bool>)__heron[\"").Append(name)
                         .Append("\"];\n");
                    how.Add(name + " - Heron saves that document once this run's Undo entry has "
                            + "closed, and closes its window when asked - after a Keep or a "
                            + "preview, never after a Discard (D-171, row 5b-1824)");
                    continue;
                }

                // D-230: the card's way to ask for a test model to be closed
                // without saving. The add-in finds it, refuses or asks in
                // Revit's own box, and closes it - after the run, never in it.
                // ONLY BESIDE noGroupOpen: such a run changes nothing in the
                // model it is aimed at, has no Keep box to answer first, and
                // runs only as an Admin or a Publish job (D-192). Never on the
                // read path.
                if (name == CloseWithoutSavingNeed)
                {
                    if (reading || !DeclaresNeed(needs, NoGroupNeed))
                    {
                        return Json.Error("bad_contract",
                            "This fragment asks Heron to close a model without saving it, which "
                            + "runs only as an Admin job declaring " + NoGroupNeed + " (D-192, "
                            + "D-230) - never as a read and never inside a change to the model. "
                            + "Nothing was run and nothing was closed.");
                    }
                    bound.Add(name);
                    globals.__heron[name] = CloseAsk.Bind(globals.__heron);
                    lines.Append("Action<string> ").Append(name)
                         .Append(" = (Action<string>)__heron[\"").Append(name)
                         .Append("\"];\n");
                    how.Add(name + " - Heron closes that model without saving only if this chat "
                            + "made it, never the window in front, and only after you press Close "
                            + "without saving in Revit's own box (D-230)");
                    continue;
                }

                if (!IsIdentifier(name))
                {
                    return Json.Error("bad_contract",
                        "'" + name + "' is not a usable C# name, and this generates code. " +
                        "A need's name becomes a local variable.");
                }

                if (!IsTypeName(type))
                {
                    return Json.Error("bad_contract",
                        "'" + type + "' is not a usable type for need '" + name + "'. " +
                        "A need's declared type is written into generated code, so it is " +
                        "checked here rather than handed to the compiler as-is.");
                }

                string linkedWord;
                need.TryGetValue("linked", out linkedWord);   // HeronBindingNote.LinkedWord, Q-111
                if (linkedWord != null
                    && linkedWord.Trim() == HeronBindingNote.LinkedPlacement)
                {
                    if (type != "Transform")
                    {
                        return Json.Error("bad_contract",
                            "'" + name + "' says linked: placement but is a '" + type + "'. "
                            + "Heron fills only a Transform with a link's placement (Q-111).");
                    }
                    placementNeeds.Add(name);
                    continue;
                }

                // A REQUEST-SOURCED NEED IS THE CALLER'S, NOT THE MODEL'S -
                // a category, a name to match, a distance. Nothing here can
                // invent one, and inventing one is exactly how a job runs
                // against the wrong category and reports success.
                if (source == "request")
                {
                    string givenText = null;
                    string defaulted = null;
                    string optional;
                    need.TryGetValue("optional", out optional);
                    var wasGiven = supplied != null && supplied.TryGetValue(name, out givenText);
                    var absentHow = wasGiven ? " given empty - " : " not given - ";

                    // A VALUE LEFT EMPTY IS A VALUE LEFT OUT, when the card says
                    // it may be (row 5b-1320): inViewOnly= with nothing after it
                    // was looked up as a view named "" and refused "No view
                    // called". Asked BEFORE the text is converted. A need the
                    // card does not mark optional converts its empty text as
                    // before, and the type's own rule refuses it; one the card
                    // marks optional but says nothing of - a string with no
                    // `absent:` - binds its empty text as it did, below.
                    if (!wasGiven || HeronBindingNote.EmptyMeansAbsent(givenText, optional))
                    {
                        // THE CARD MAY SAY WHAT LEAVING IT OUT MEANS - `absent:`
                        // beside `optional: true` (row 5b-488). That text is
                        // then read below exactly as if the caller had typed
                        // it. See HeronBindingNote.DeclaredAbsent.
                        string absentWord;
                        need.TryGetValue("absent", out absentWord);
                        defaulted = HeronBindingNote.DeclaredAbsent(optional, absentWord);

                        if (defaulted == null)
                        {
                            // TWO EXCEPTIONS: a bool the card marks optional is a
                            // switch left off - D-59's "absent means host only" -
                            // and a View it marks optional is null, the whole
                            // model (row 5b-1320). Everything else is still the
                            // caller's to supply.
                            var absent = HeronBindingNote.AbsentValue(type, optional);
                            if (absent != null)
                            {
                                bound.Add(name);
                                globals.__heron.Remove(name);   // an earlier step's of the same name
                                lines.Append(HeronBindingNote.Line(type, name, absent));
                                how.Add(name + absentHow + absent + " (optional)");
                                continue;
                            }

                            if (!wasGiven)
                            {
                                fromRequest.Add(name + " (" + type + ")");
                                continue;
                            }
                            // Given empty, and the card says nothing of what
                            // absent means: the empty text converts as before.
                        }
                        else
                        {
                            givenText = defaulted;
                        }
                    }

                    // A VALUE THAT CANNOT BECOME ITS DECLARED TYPE STOPS THE
                    // RUN. It is the caller's mistake and it is fixable at the
                    // keyboard - a misspelt view name, a distance typed with a
                    // unit on it - so it is named rather than dropped. Falling
                    // back to "unbound" here would report a missing value the
                    // caller can see they supplied.
                    // A CARD MAY LET A CATEGORY NEED TAKE A SUB-CATEGORY -
                    // `subcategories: true` on the need, read the same way as
                    // `optional` above. Off unless the card says so: see
                    // OneCategoryOrSub for why it is not every category need.
                    string subcategoriesFlag;
                    need.TryGetValue("subcategories", out subcategoriesFlag);
                    bool takesSubcategories = string.Equals((subcategoriesFlag ?? "").Trim(),
                        "true", StringComparison.OrdinalIgnoreCase);

                    // THE CARD'S OWN NaN IS "NOT GIVEN", and only the card's:
                    // a NaN the caller typed is still refused by FromRequest.
                    string problem = null;
                    var given = HeronBindingNote.CardSaysNotGiven(type, defaulted)
                        ? double.NaN
                        : FromRequest(givenText, type, name, target, selected,
                                      reading, out problem, takesSubcategories,
                                      HeronBindingNote.WordForLinked(givenText, pickedInLinks, linksNotAsked));
                    if (problem != null)
                    {
                        return Json.Error("bad_request_value",
                            HeronBindingNote.WhichInput(name, givenText, defaulted != null, problem));
                    }

                    // D-145: A VALUE THAT IS THE CALLER'S ANSWER TO ONE REVIT
                    // DIALOG - `dialog:` beside it on the card. HeronDialogRule
                    // says whether a caller may answer that dialog and what
                    // the word means; the watch gives Revit that answer for
                    // this job only. Left out ("none") the default stands and
                    // the dialog is declined. Refused before anything runs.
                    string dialogId;
                    need.TryGetValue("dialog", out dialogId);
                    dialogId = (dialogId ?? "").Trim();
                    if (dialogId.Length > 0)
                    {
                        string dialogProblem;
                        var answer = HeronDialogRule.CallerAnswer(dialogId, givenText, out dialogProblem);
                        if (dialogProblem != null)
                            return Json.Error("bad_request_value", name + ": " + dialogProblem);
                        if (answer != 0 && !HeronDialogWatch.AnswerForJob(dialogId, answer))
                        {
                            return Json.Error("bad_request_value", name + ": Heron is not watching "
                                + "Revit's dialogs for this run, so it cannot give your answer to "
                                + dialogId + " - nothing was run.");
                        }
                        if (answer != 0)
                            how.Add(name + " - Revit's " + dialogId + " is answered "
                                    + HeronDialogNote.AnswerName(answer) + " in this job (D-145)");
                    }

                    globals.__heron[name] = given;
                    bound.Add(name);

                    lines.Append(HeronBindingNote.Line(type, name,
                                                       HeronBindingNote.AbsentValue(type, optional)));

                    how.Add(defaulted != null
                        ? name + absentHow + "\"" + defaulted + "\", the card's own default (optional)"
                        : name + " as given" + Size(given));
                    continue;
                }

                object value = null;
                string origin = null;
                string carriedAs = null;    // the chain's key, when the chain filled it

                // The name the CHAIN carries this by, which is not always the
                // need's own - see Binds. Everything else below stays the
                // need's own name: the variable, the globals key, the prologue.
                var wanted = Binds(need, name);

                // RULE 3's CONDITIONS, asked once: rule 2 asks them too since
                // row 5b-2025. `chain` is never null while `carried` is not.
                var createdFits = name == "elements" && wanted == name && IsElementList(type)
                                  && carried != null && carried.ContainsKey("created");
                var typesMade = 0;          // row 5b-2165: set only when rule 2 asks

                // 1. THE CHAIN. What the previous fragment THIS CHAT ran
                //    left behind, under that name, in THIS document.
                if (carried != null && carried.ContainsKey(wanted))
                {
                    value = carried[wanted];
                    carriedAs = wanted;
                    // WHO LEFT THIS NAME, not who ran last - row 5b-2056.
                    origin = "from " + HeronBindingNote.LeftBy(chain.MadeBy, wanted, chain.By);
                    // NAME THE ALIAS IN THE READ-BACK. A proof is judged on
                    // this line (fragment-proving rule 5), and "targets from
                    // select-by-categories" hides the one thing a reader of a
                    // two-set fragment needs to check - that both roles were
                    // filled from the same set on purpose.
                    if (wanted != name) origin += " as '" + wanted + "'";
                }

                // 2. THE SELECTION, and only when it is unambiguous - and NOT
                //    when a setup step of THIS run made the elements (row
                //    5b-2025): that is the case the run was arranged for, and a
                //    selection an earlier job left in Revit is not. Asked as
                //    rule 3's own conditions, so nothing else moves.
                //
                //    ROW 5b-2165: ...BUT ONLY WHEN THE SETUP MADE ELEMENTS. A
                //    setup step that LOADS a family leaves the family (or a
                //    type) as `created`, and that outranked ten selected ducts:
                //    the card was handed the family and read POSITIVE EMPTY.
                //    A family or a type is not what a run is made on, so when
                //    every element `created` names is one, the selection wins
                //    as it did before 5b-2025, and the note says why.
                else if (selected != null && IsElementList(type) && selectable == 1
                         && !(createdFits && HeronBindingNote.CreatedBeforeSelection(
                                 chain.OpenGroup, chain.FromSetup.Contains("created"))
                              && !MadeOnlyTypes(carried["created"], target, out typesMade)))
                {
                    value = selected;
                    origin = "from the selection";
                    var leftOut = HeronBindingNote.LinkedLeftOut(name, pickedInLinks);
                    if (leftOut != null) how.Add(leftOut);
                    if (typesMade > 0)
                        how.Add(HeronBindingNote.SelectionOverTypes(name,
                            HeronBindingNote.LeftBy(chain.MadeBy, "created", chain.By), typesMade));
                }

                // 3. WHAT A CREATOR JUST MADE.
                //
                // EVERY creation fragment leaves its new elements under
                // `created`, and EVERY consumer asks for `elements`. Measured
                // 2026-09-17: 51 proven creation fragments, and not one of
                // them provides `elements`. So "build the case on purpose" -
                // draw the overlapping lines, then look for overlaps - could
                // not be wired up at all. One fragment labelled the box NEW
                // and the next only ever looked for a box marked ITEMS.
                //
                // That is not six fragments blocked, it is the whole strategy
                // for proving anything against a clean model, which is what
                // fragment-proving rule 2 tells you to fall back on.
                //
                // NARROW ON PURPOSE, because a wrong bind here is a confident
                // wrong answer - the thing this file exists to refuse:
                //
                //   * only the name `elements`, which is the one every
                //     consumer uses; nothing else is guessed at
                //   * only an element list, never an id list
                //   * only when nothing else filled it - the chain under its
                //     own name and the Revit selection both win
                //   * NEVER when the contract set `binds` itself. An explicit
                //     alias is the author's decision, and silently overriding
                //     it would hide a typo in a `binds` line behind a bind
                //     that happens to work.
                //
                // The read-back names it, so a proof judged on the binding
                // note (rule 5) still shows where the elements came from.
                else if (createdFits)
                {
                    value = carried["created"];
                    carriedAs = "created";
                    origin = "from " + HeronBindingNote.LeftBy(chain.MadeBy, "created", chain.By)
                           + " as 'created'";
                }

                string optionalWord;
                need.TryGetValue("optional", out optionalWord);
                var emptyWord = HeronBindingNote.EmptyWhenAbsent(type, optionalWord);

                if (value == null)
                {
                    // AN ELEMENT LIST THE CARD MARKS OPTIONAL BINDS EMPTY - a
                    // read of the whole project that can also be pointed at a
                    // selection (REPORT_LOCATION v4, "where is this project"
                    // with nothing selected). Asked only now, after the chain,
                    // the selection and a creator's output, so it never wins
                    // over a real value. See HeronBindingNote.EmptyWhenAbsent.
                    if (emptyWord != null)
                    {
                        bound.Add(name);
                        globals.__heron.Remove(name);   // an earlier step's of the same name
                        lines.Append(HeronBindingNote.Line(type, name, emptyWord));
                        how.Add(name + " not given - none (optional)");
                        // Row 5b-2612: the card runs without it, so the pick the
                        // modeller sees highlighted is named here or nowhere.
                        if (selected == null && selectable == 1 && IsElementList(type))
                        {
                            var unused = HeronBindingNote.LinkedLeftOut(name, pickedInLinks);
                            if (unused != null) how.Add(unused);
                        }
                        continue;
                    }

                    // SAY WHICH NAME WAS LOOKED FOR when it is not the need's
                    // own. "targets was never supplied" sends a reader hunting
                    // for a fragment that provides `targets`, and none does -
                    // what is missing is `elements`, and a `binds` line with a
                    // typo in it looks identical until the message says so.
                    unmet.Add(wanted == name
                        ? name + " (" + type + ")"
                        : name + " (" + type + ", filled from '" + wanted + "')");
                    continue;
                }

                // ROW 75: ELEMENTS RECORDED AS ANOTHER DOCUMENT'S ARE REFUSED
                // BY NAME, before Shape looks their ids up in this one. Asked
                // first because Shape cannot tell a linked wall's id from a
                // host wall's: 2 of 1128 linked walls once revived as two
                // unrelated host elements. The whole need, whatever its type -
                // see HeronBindingNote.CarriedFromElsewhere.
                //
                // Q-111 (a), the owner's answer of 2026-12-03: UNLESS THE CARD
                // SAYS `linked: read` on a read - then the ids are looked up in
                // THAT link's own model, through the placement the chain
                // recorded, and the placement is handed on beside them. A need
                // that did not opt in is refused exactly as before, by
                // CarriedFromElsewhere.
                List<string> elsewhere;
                if (carriedAs != null && chain.Elsewhere.TryGetValue(carriedAs, out elsewhere))
                {
                    var optsIn = HeronBindingNote.TakesLinked(linkedWord, reading,
                                                              IsElementList(type));
                    RevitLinkInstance placement = null;
                    Document linkDoc = null;
                    string unusable = null;
                    if (optsIn)
                    {
                        LinkSource recorded;
                        chain.Linked.TryGetValue(carriedAs, out recorded);
                        unusable = OpenLink(target, recorded, out placement, out linkDoc);
                    }
                    var foreign = optsIn
                        ? HeronBindingNote.LinkedRefusal(name, type, origin, elsewhere,
                                                         target.Title, true, unusable)
                        : HeronBindingNote.CarriedFromElsewhere(name, type, origin,
                                                                elsewhere, target.Title);
                    if (foreign != null) return Json.Error("needs_unbound", foreign);

                    var fromLink = Shape(value, type, linkDoc);
                    var placedAs = "'" + (placement.Name ?? "(unnamed)") + "'";
                    if (fromLink == null)
                    {
                        unmet.Add(name + " (" + type + ") - nothing usable survived in the "
                                  + "linked model " + placedAs);
                        continue;
                    }

                    globals.__heron[name] = fromLink;
                    bound.Add(name);
                    lines.Append(HeronBindingNote.Line(type, name, emptyWord));
                    linkedPlacement = placement.GetTotalTransform();
                    linkedFrom = placedAs;
                    how.Add(name + " " + origin + ", read in the linked model " + placedAs
                            + " (Q-111)" + Size(shaped: fromLink, before: value));
                    continue;
                }

                var shaped = Shape(value, type, target);
                if (shaped == null)
                {
                    unmet.Add(name + " (" + type + ") - nothing usable survived");
                    continue;
                }

                globals.__heron[name] = shaped;
                bound.Add(name);

                lines.Append(HeronBindingNote.Line(type, name, emptyWord));

                // `value` is what was CARRIED and `shaped` is what survived
                // the revival. Passing both is what lets the note say "2 of
                // 1128" instead of "(2)" - row 75.
                //
                // NAMED, BECAUSE BOTH ARE `object` AND A SWAP COMPILES. Read
                // positionally this line is two identical-looking arguments,
                // and getting them the wrong way round prints "1128 of 2" -
                // a sentence that is wrong in the confident direction.
                // tests/test_binding_note.py asserts this very call, because
                // the test host links the FORMATTER and cannot see this file.
                how.Add(name + " " + origin
                        + Size(shaped: shaped, before: value));
            }

            // Q-111 (a): THE LINK'S PLACEMENT, beside the elements read in it -
            // or none (Transform.Identity) when the list was this model's own.
            foreach (var placementNeed in placementNeeds)
            {
                globals.__heron[placementNeed] = linkedPlacement ?? Transform.Identity;
                bound.Add(placementNeed);
                lines.Append("Transform ").Append(placementNeed)
                     .Append(" = (Transform)__heron[\"").Append(placementNeed).Append("\"];\n");
                how.Add(placementNeed + (linkedFrom != null
                    ? " - the placement of the linked model " + linkedFrom + " (Q-111)"
                    : " - none: the elements are this model's own (Q-111)"));
            }

            if (fromRequest.Count > 0)
            {
                // NOT "there is no way to pass these" any more - there is,
                // and saying otherwise sent the reader looking for work that
                // is already done. What is missing now is the value itself.
                return Json.Error("needs_request_values",
                    "'" + string.Join("', '", fromRequest.ToArray()) + "' " +
                    (fromRequest.Count == 1 ? "is a value the CALLER supplies" :
                                              "are values the CALLER supplies") +
                    ", not something the model holds - a view, a category, a name to " +
                    "match, a distance. Say which " +
                    (fromRequest.Count == 1 ? "one is meant" : "ones are meant") +
                    " and this will run; guessing " +
                    (fromRequest.Count == 1 ? "it" : "them") +
                    " is how a job runs against the wrong thing and reports success.");
            }

            if (unmet.Count > 0)
            {
                var why = selected == null
                    ? HeronBindingNote.NothingToTake(pickedInLinks, linksNotAsked)
                    : (selectable > 1
                        ? "There is a selection, but this fragment needs " + selectable +
                          " separate sets of elements and one selection cannot say which " +
                          "is which. Run the fragments that produce them first."
                        : "The selection does not fit, and no earlier fragment in this " +
                          "session left a value of that name.");

                return Json.Error("needs_unbound",
                    "Cannot run: '" + string.Join("', '", unmet.ToArray()) +
                    "' " + (unmet.Count == 1 ? "was" : "were") + " never supplied. " + why +
                    " Running anyway would report 0 results, which reads as 'there was " +
                    "nothing to find' rather than 'nobody was asked'.");
            }

            prologue = lines.ToString();
            binding = how.Count == 0 ? null : string.Join("; ", how.ToArray());
            return null;
        }

        /// <summary>
        /// Keep what this fragment left, for the next one. Only the names the
        /// fragment itself produced - anything the host bound is already the
        /// previous step's and re-storing it would make a value look one
        /// fragment fresher than it is.
        /// </summary>
        /// <summary>
        /// The caller's own values for one run, as one comparable line.
        ///
        /// ONLY WHAT THE CALLER TYPED. The document, the selection and the
        /// chain are not in here: they are context, they change under a
        /// conversation, and a consumer comparing them would refuse a correct
        /// hand-over every time the active view moved.
        ///
        /// Sorted by name. A dictionary's order is not a fact about the
        /// request, and two identical requests have to render identically or
        /// the comparison is a coin toss.
        /// </summary>
        private static string DescribeSupplied(Dictionary<string, string> supplied)
        {
            if (supplied == null || supplied.Count == 0) return "";

            var names = new List<string>(supplied.Keys);
            names.Sort(StringComparer.Ordinal);

            var parts = new List<string>();
            foreach (var name in names)
            {
                var value = supplied[name];
                parts.Add(name + "=" + (value == null ? "" : value));
            }

            return string.Join("; ", parts.ToArray());
        }

        private static void Remember(string name, IList<HeronScriptHost.Variable> state,
                                     Document target, HashSet<string> bound,
                                     string client,
                                     IDictionary<string, object> handedIn,
                                     string ranWith,
                                     string takenBack = null,
                                     bool insideOpenGroup = false)
        {
            // A caller that did not say who it is gets no chain - see ChainFor.
            var chain = ChainFor(client, true);
            if (chain == null) return;

            // Q-89: AND AFTER A RUN THAT WAS TAKEN BACK THE CHAIN STARTS AFRESH.
            // Nothing that run left may be bound, and a name it left that this
            // run does not write again would otherwise outlive the mark.
            if (!chain.Of(target) || chain.TakenBack != null) chain.Clear();

            chain.Document = target.Title;
            chain.Key = RevitOperations.DocumentKey(target);
            chain.By = name;
            chain.Inputs = ranWith;
            chain.TakenBack = takenBack;
            chain.OpenGroup = insideOpenGroup;   // row 5b-1743 - see Chain.OpenGroup

            // ROW 5b-2025: AT THE RUN'S OWN END, NOTHING HERE IS "THIS RUN'S
            // SETUP" ANY LONGER - see Chain.FromSetup.
            if (!insideOpenGroup) chain.FromSetup.Clear();

            foreach (var variable in state)
            {
                object value = null;
                try { value = variable.Value; } catch { continue; }
                if (value == null) continue;

                // Untouched host input - not this fragment's to leave behind.
                // Replaced, and it IS: see StillTheHosts.
                if (bound != null && bound.Contains(variable.Name)
                    && StillTheHosts(handedIn, variable.Name, value)) continue;

                // ELEMENTS ARE KEPT AS IDS. An Element is a handle into an
                // open document and goes stale - a regenerate, an undo, or
                // another job deleting something leaves an object that throws
                // on its next property read. An id can be checked.
                //
                // AND WHOSE EACH ONE IS, BESIDE IT - row 75. An id means
                // something only inside its own document, and the next
                // fragment looks it up in `target`. An element from a link
                // (select-from-link) is written down as the link's, so the
                // binder refuses it by name instead of binding whatever host
                // element shares the number. See HeronBindingNote.OtherDocument.
                var elements = value as IEnumerable<Element>;
                if (elements != null)
                {
                    var ids = new List<ElementId>();
                    var elsewhere = new List<string>();
                    // Q-111: the ONE other model every element came from, or
                    // null when any came from this one or from a second model.
                    Document from = null;
                    var oneLink = true;
                    try
                    {
                        foreach (var e in elements)
                        {
                            if (e == null) continue;
                            ids.Add(e.Id);
                            var same = InDocument(e, target);
                            var other = HeronBindingNote.OtherDocument(same,
                                                                       same ? null : DocumentTitle(e));
                            if (other != null && !elsewhere.Contains(other)) elsewhere.Add(other);
                            if (same) oneLink = false;
                            else if (oneLink)
                            {
                                var home = e.Document;
                                if (home == null) oneLink = false;
                                else if (from == null) from = home;
                                else if (!from.Equals(home)) oneLink = false;
                            }
                        }
                    }
                    catch { continue; }
                    var linked = oneLink && from != null
                        ? LinkSourceOf(target, from, HandedOnTransform(state))
                        : null;
                    chain.Keep(variable.Name, ids, elsewhere, linked);
                    continue;
                }

                // A LIST LEFT AS IDS SAYS NO DOCUMENT - row 75, part (2). So
                // each id is looked up in `target`, the model this step ran
                // in: some naming an element there and some not is a list
                // holding another model's ids beside this one's, and is
                // recorded so the binder refuses it whole. Ids that are not
                // element numbers - a built-in category, none - are not asked.
                // See HeronBindingNote.IdsFromElsewhere.
                var idList = value as IEnumerable<ElementId>;
                if (idList != null)
                {
                    int here = 0, nothing = 0;
                    try
                    {
                        foreach (var id in idList)
                        {
                            if (!IsElementNumber(id)) continue;
                            Element found = null;
                            try { found = target.GetElement(id); } catch { }
                            if (found != null) here++; else nothing++;
                        }
                    }
                    catch { here = 0; nothing = 0; }   // unreadable: recorded as before
                    var mixed = HeronBindingNote.IdsFromElsewhere(here, nothing);
                    chain.Keep(variable.Name, value,
                               mixed == null ? null : new List<string> { mixed });
                    continue;
                }

                chain.Keep(variable.Name, value, null);
            }
        }

        /// <summary>
        /// Whether ID could name an element: a number above zero. Built-in
        /// categories and parameters are negative and InvalidElementId is -1,
        /// and none of them is an element anywhere. Read off ToString(), as
        /// every id here is - no IntegerValue and no #if (D-05).
        /// </summary>
        private static bool IsElementNumber(ElementId id)
        {
            long number;
            return id != null
                && long.TryParse(id.ToString(), System.Globalization.NumberStyles.Integer,
                                 System.Globalization.CultureInfo.InvariantCulture, out number)
                && number > 0;
        }

        /// <summary>
        /// Whether ELEMENT lives in TARGET. Document.Equals is Revit's own
        /// answer - "the same document currently opened in the Revit
        /// session", in every release 2020 to 2027 - and a title is not: two
        /// files can share one. A document that cannot be read is not taken
        /// to be the target, so its element is refused rather than looked up.
        /// </summary>
        private static bool InDocument(Element element, Document target)
        {
            try
            {
                var home = element.Document;
                return home != null && home.Equals(target);
            }
            catch { return false; }
        }

        /// <summary>
        /// The one Transform the run left behind, or null when it left none or
        /// several - Q-111. SELECT_FROM_LINK hands on its link's placement as
        /// `linkTransform`; it is the only thing a run says about WHICH
        /// placement of a file linked twice it read, so it is asked only to
        /// tell such placements apart (LinkSourceOf) and never guessed past.
        /// </summary>
        private static Transform HandedOnTransform(IList<HeronScriptHost.Variable> state)
        {
            Transform found = null;
            foreach (var variable in state)
            {
                object value = null;
                try { value = variable.Value; } catch { continue; }
                var transform = value as Transform;
                if (transform == null) continue;
                if (found != null) return null;
                found = transform;
            }
            return found;
        }

        /// <summary>
        /// Which placement in TARGET a list of LINKED's elements was read
        /// through - Q-111 (a). Only the link instances placed directly in
        /// TARGET are asked: a nested link's model is not one of them, and is
        /// recorded as unnamed rather than guessed. One placement names itself;
        /// several are told apart only by the transform the run handed on
        /// (HandedOnTransform), compared part by part with
        /// XYZ.IsAlmostEqualTo, which every release from 2020 has.
        /// </summary>
        private static LinkSource LinkSourceOf(Document target, Document linked, Transform handedOn)
        {
            var placed = new List<RevitLinkInstance>();
            try
            {
                foreach (var instance in new FilteredElementCollector(target)
                             .OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>())
                {
                    Document its = null;
                    try { its = instance.GetLinkDocument(); } catch { its = null; }
                    if (its != null && its.Equals(linked)) placed.Add(instance);
                }
            }
            catch { placed.Clear(); }

            RevitLinkInstance chosen = placed.Count == 1 ? placed[0] : null;
            var matching = -1;
            if (placed.Count > 1 && handedOn != null)
            {
                matching = 0;
                foreach (var instance in placed)
                {
                    try
                    {
                        if (SamePlacement(instance.GetTotalTransform(), handedOn))
                        {
                            matching++;
                            chosen = instance;
                        }
                    }
                    catch { }
                }
            }

            string key = null;
            try { key = RevitOperations.DocumentKey(linked); } catch { key = null; }

            var why = HeronBindingNote.NoPlacement(placed.Count, matching);
            if (why == null && key == null) why = "the linked model could not be told apart from another";
            return new LinkSource
            {
                Placement = why == null && chosen != null ? chosen.Id : null,
                LinkKey = key,
                Why = why,
            };
        }

        private static bool SamePlacement(Transform a, Transform b)
        {
            return a != null && b != null
                && a.Origin.IsAlmostEqualTo(b.Origin)
                && a.BasisX.IsAlmostEqualTo(b.BasisX)
                && a.BasisY.IsAlmostEqualTo(b.BasisY)
                && a.BasisZ.IsAlmostEqualTo(b.BasisZ);
        }

        /// <summary>
        /// The link placement and linked model a carried list may be read in,
        /// or why it may not - Q-111 (a), asked only for a need whose card says
        /// `linked: read`. The placement is found again by its id in TARGET,
        /// and its model is checked against the key recorded when the list was
        /// left: a link reloaded from another file since is refused, never
        /// read in its place.
        /// </summary>
        private static string OpenLink(Document target, LinkSource source,
                                       out RevitLinkInstance placement, out Document linkDoc)
        {
            placement = null;
            linkDoc = null;
            if (source == null)
                return "they came from more than one model, or from this one as well";
            if (source.Placement == null)
                return string.IsNullOrEmpty(source.Why)
                    ? "the link placement they were read through is not known" : source.Why;

            try { placement = target.GetElement(source.Placement) as RevitLinkInstance; }
            catch { placement = null; }
            if (placement == null)
                return "the link placement they were read through is no longer in this model";

            var label = "'" + (placement.Name ?? "(unnamed)") + "'";
            try { linkDoc = placement.GetLinkDocument(); } catch { linkDoc = null; }
            if (linkDoc == null)
            {
                placement = null;
                return "the link " + label + " is not loaded now";
            }

            string key = null;
            try { key = RevitOperations.DocumentKey(linkDoc); } catch { key = null; }
            if (key == null || !string.Equals(key, source.LinkKey, StringComparison.Ordinal))
            {
                placement = null;
                linkDoc = null;
                return "the link " + label + " holds a different model now than the one they "
                     + "were read in";
            }
            return null;
        }

        /// <summary>The name of the document ELEMENT lives in, or null when it cannot be read.</summary>
        private static string DocumentTitle(Element element)
        {
            try { return element.Document == null ? null : element.Document.Title; }
            catch { return null; }
        }

        /// <summary>
        /// The stored value, as the declared type wants it - and re-read from
        /// the document, so an element deleted since it was collected is gone
        /// rather than throwing later on a property nobody expected to fail.
        /// </summary>
        /// <summary>
        /// Every view carrying one name. Name throws on a handful of view
        /// kinds rather than returning empty, and one unreadable name must
        /// not stop the search for a view sitting right there.
        ///
        /// ONLY3D is OneView's: 3D views that can be worked in, no template.
        /// </summary>
        private static List<View> ViewsNamed(Document doc, string text, bool only3D = false)
        {
            var found = new List<View>();
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
            {
                var candidate = element as View;
                if (candidate == null || (only3D && !IsWorking3D(candidate))) continue;
                string readable;
                try { readable = candidate.Name; } catch { continue; }
                if (string.Equals(readable, text, StringComparison.Ordinal))
                    found.Add(candidate);
            }
            return found;
        }

        /// <summary>A 3D view, and not a view template of one.</summary>
        private static bool IsWorking3D(View view)
        {
            return view is View3D && !view.IsTemplate;
        }

        /// <summary>
        /// THE SHEET TEXT NAMES BY ITS NUMBER, or null - row 5b-2015. Three
        /// sheets of a real model are all called "Unnamed", so on
        /// Revit 2020, 2026-11-24, a name could not tell them apart and the
        /// refusal offered "DrawingSheet: Unnamed" three times. A sheet number
        /// is unique in a model, so it is what names a sheet: "A101", "Sheet
        /// A101", or "Sheet A101 - Plans" as ViewLabel writes it - the part
        /// after " - " must then be that sheet's name. Exact first, then any
        /// case; two numbers matching only in any case is null, never a pick.
        /// </summary>
        internal static ViewSheet SheetNumbered(Document doc, string text)
        {
            var typed = (text ?? "").Trim();
            var asked = typed;
            if (asked.StartsWith("Sheet ", StringComparison.OrdinalIgnoreCase))
                asked = asked.Substring(6).Trim();
            if (asked.Length == 0) return null;

            var sheets = new List<ViewSheet>();
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)))
            {
                var sheet = element as ViewSheet;
                if (sheet != null) sheets.Add(sheet);
            }

            Func<string, ViewSheet> numbered = number =>
            {
                ViewSheet hit = null;
                foreach (var sheet in sheets)
                {
                    string own;
                    try { own = sheet.SheetNumber; } catch { continue; }
                    if (string.Equals(own, number, StringComparison.Ordinal)) return sheet;
                }
                var anyCase = 0;
                foreach (var sheet in sheets)
                {
                    string own;
                    try { own = sheet.SheetNumber; } catch { continue; }
                    if (!string.Equals(own, number, StringComparison.OrdinalIgnoreCase)) continue;
                    anyCase++;
                    hit = sheet;
                }
                return anyCase == 1 ? hit : null;
            };

            // A number that itself begins "Sheet " is read as typed first.
            var whole = numbered(typed) ?? numbered(asked);
            if (whole != null) return whole;

            // "A101 - Plans": the number, then the name it must carry.
            var dash = asked.IndexOf(" - ", StringComparison.Ordinal);
            if (dash <= 0) return null;
            var byNumber = numbered(asked.Substring(0, dash).Trim());
            if (byNumber == null) return null;
            string name;
            try { name = byNumber.Name; } catch { return null; }
            return string.Equals(name, asked.Substring(dash + 3).Trim(), StringComparison.OrdinalIgnoreCase)
                ? byNumber : null;
        }

        /// <summary>
        /// THE VIEW WHOSE ELEMENT ID TEXT IS, or null - row 5b-2015. Matched
        /// as text against each view's own Id.ToString(), so no ElementId is
        /// built from a number and 2024's 64-bit ids need nothing (D-05).
        /// </summary>
        internal static View ViewWithId(Document doc, string text)
        {
            var asked = (text ?? "").Trim();
            if (asked.Length == 0) return null;
            foreach (var c in asked) if (c < '0' || c > '9') return null;
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
            {
                var view = element as View;
                if (view != null && view.Id.ToString() == asked) return view;
            }
            return null;
        }

        /// <summary>
        /// How a view is written so that it can be copied back and reach that
        /// view alone - row 5b-2015. A sheet by its number and name, "Sheet
        /// A101 - Plans", which SheetNumbered reads; anything else "FloorPlan:
        /// Level 1", the way OneView and the picture tool already read it.
        /// </summary>
        internal static string ViewLabel(View view)
        {
            var sheet = view as ViewSheet;
            string name;
            try { name = view.Name; } catch { name = "(unreadable name)"; }
            if (sheet != null)
            {
                string number;
                try { number = sheet.SheetNumber; } catch { number = null; }
                if (!string.IsNullOrEmpty(number)) return "Sheet " + number + " - " + name;
            }
            return view.ViewType + ": " + name;
        }

        /// <summary>
        /// One view, by name, or a refusal that says how to name it uniquely.
        ///
        /// A NAME THAT MATCHES TWICE IS NEVER CHOSEN FROM. Revit lets a floor
        /// plan and a ceiling plan share a name, and the sample model this was
        /// built against does exactly that for nine of its eleven levels - so
        /// this is the common case, not the corner one. Taking the first is a
        /// wrong answer that looks exactly like a right one.
        ///
        /// SO THERE IS A WAY TO SAY WHICH: "FloorPlan: L2". The plain name is
        /// tried FIRST and wins outright when it is unique, which keeps a view
        /// genuinely called "FloorPlan: L2" reachable by its own name. Only
        /// when the plain name cannot decide is the prefix read as a type.
        ///
        /// The refusal lists what is actually there, because a message telling
        /// somebody to be more specific without saying what the choices are
        /// makes them go and look it up.
        ///
        /// A SHEET ALSO ANSWERS TO ITS NUMBER, AND ANY VIEW TO ITS ELEMENT ID
        /// (row 5b-2015), read only when no view carries the text as its name -
        /// so every name that worked before reaches exactly what it reached.
        /// Sheets that share a name are listed by number in the refusal.
        ///
        /// ONLY3D IS THE SAME ROAD FOR A NEED OF TYPE View3D (row 5b-2616).
        /// Such a need took the plain name alone, while "ThreeD: 3D Ortho" is
        /// how Heron itself writes that view. Only 3D views are looked among,
        /// so a floor plan of the same name never makes one of them unclear;
        /// what the text names instead is said in the refusal.
        /// </summary>
        private static object OneView(Document doc, string text, out string problem, bool only3D = false)
        {
            problem = null;

            var found = ViewsNamed(doc, text, only3D);
            if (found.Count == 1) return found[0];

            var mark = text.IndexOf(':');
            if (mark > 0)
            {
                var kind = text.Substring(0, mark).Trim();
                var rest = text.Substring(mark + 1).Trim();
                if (rest.Length > 0)
                {
                    var narrowed = new List<View>();
                    foreach (var candidate in ViewsNamed(doc, rest, only3D))
                    {
                        if (TypeWordNames(candidate.ViewType, kind))
                            narrowed.Add(candidate);
                    }
                    if (narrowed.Count == 1) return narrowed[0];
                    if (narrowed.Count > 1 && only3D)
                    {
                        problem = Several3D(doc, rest, narrowed);
                        return null;
                    }
                    if (narrowed.Count > 1)
                    {
                        // Row 5b-2015: sheets sharing a name are told apart by
                        // their numbers, which are unique.
                        var numbered = new List<string>();
                        foreach (var candidate in narrowed)
                            if (candidate is ViewSheet) numbered.Add("\"" + ViewLabel(candidate) + "\"");
                        problem = narrowed.Count + " views in " + doc.Title + " are called \""
                                + rest + "\" and are all " + kind + ", so even the type does "
                                + "not say which is meant. "
                                + (numbered.Count == narrowed.Count
                                      ? "Name the sheet by its number: " + string.Join(", or ", numbered.ToArray()) + "."
                                      : "Give the element id of the one you mean, or rename one.");
                        return null;
                    }
                }
            }

            if (found.Count == 0)
            {
                // Row 5b-2015: no view by that name - a sheet's number, or a
                // view's element id. Text that is both, for two different
                // views, is refused rather than read as either.
                var byId = ViewWithId(doc, text);
                if (only3D)
                {
                    if (byId != null && IsWorking3D(byId)) return byId;
                    problem = Not3D(doc, text);
                    return null;
                }
                var sheet = SheetNumbered(doc, text);
                if (sheet != null && byId != null && !sheet.Id.Equals(byId.Id))
                {
                    problem = "\"" + text + "\" is the number of " + ViewLabel(sheet)
                            + " and the element id of " + ViewLabel(byId) + " in " + doc.Title
                            + ", so it does not say which is meant. Write \"" + ViewLabel(sheet)
                            + "\" for the sheet.";
                    return null;
                }
                if (sheet != null) return sheet;
                if (byId != null) return byId;

                problem = "No view called \"" + text + "\" in " + doc.Title
                        + ". The name has to match the Project Browser exactly, capitals "
                        + "included. Two views may share a name, and then it is written "
                        + "\"FloorPlan: L2\"; a sheet can be named by its number - \"A101\" "
                        + "or \"Sheet A101 - Plans\" - and any view by its element id.";
                return null;
            }

            if (only3D)
            {
                problem = Several3D(doc, text, found);
                return null;
            }

            var choices = new List<string>();
            var templates = 0;
            foreach (var view in found)
            {
                if (view.IsTemplate) templates++;
                // Row 5b-2015: a sheet by its number, which is unique - three
                // sheets called "Unnamed" were offered as one choice three times.
                var option = view is ViewSheet ? ViewLabel(view) : view.ViewType + ": " + text;
                if (!choices.Contains(option)) choices.Add(option);
            }

            problem = found.Count + " views in " + doc.Title + " are called \"" + text
                    + "\", so the name does not say which one is meant"
                    + (templates > 0
                          ? " (" + templates + " of them "
                            + (templates == 1 ? "is a view template" : "are view templates") + ")"
                          : "")
                    + ". Say which: " + string.Join(", or ", choices.ToArray()) + ".";
            return null;
        }

        /// <summary>3D views of one name: only the element id says which.</summary>
        private static string Several3D(Document doc, string name, List<View> views)
        {
            return views.Count + " 3D views in " + doc.Title + " are called \"" + name
                 + "\", so the name does not say which one is meant. Give the element id of the "
                 + "one you mean: " + string.Join(", or ", views.Select(view => view.Id.ToString()).ToArray())
                 + ".";
        }

        /// <summary>
        /// Why TEXT reached no 3D view: what it names instead, or that nothing
        /// has the name - and the 3D views there are (row 5b-2616).
        /// </summary>
        private static string Not3D(Document doc, string text)
        {
            string ignored;
            var other = OneView(doc, text, out ignored) as View;
            var names = new List<string>();
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
            {
                var view = element as View;
                if (view == null || !IsWorking3D(view)) continue;
                try { names.Add(view.Name); } catch { continue; }
            }

            var why = other == null
                ? "No 3D view called \"" + text + "\" in " + doc.Title + "."
                : "\"" + text + "\" is " + (other.IsTemplate ? "a view template" : ViewLabel(other)) + " in "
                  + doc.Title + ", not a 3D view, and this needs one.";
            return why + " Name it as the Project Browser does, capitals included, as \"ThreeD: \" and "
                 + "that name, or by its element id." + HeronNearNames.There(text, names);
        }

        /// <summary>
        /// Does the word before the colon in "Floor Plan: Level 3" name this
        /// view type?
        ///
        /// THE API'S WORD AND THE MODELLER'S. Until 2026-11-07 only the enum's
        /// own spelling matched - "FloorPlan", "CeilingPlan", "EngineeringPlan"
        /// - so "Floor Plan: Level 3-FF", as the Project Browser writes it, was
        /// "No view called", and a structural plan could be named only by a
        /// word no modeller uses (FRAGMENT-ISSUES 5b-1468, issue #799 item 6:
        /// APPLY_VIEW_TEMPLATE templated 1 of 23 views on Villa 1, where one
        /// plan name was a floor, a ceiling and a structural plan). Spaces and
        /// capitals are ignored and a plural is read as one - "Ceiling Plans"
        /// is the browser's heading - and the browser's own words map onto the
        /// enum. The enum's spelling still matches, so nothing that worked stops.
        /// </summary>
        private static bool TypeWordNames(ViewType type, string word)
        {
            var said = new string((word ?? "").Where(char.IsLetterOrDigit).ToArray())
                .ToLowerInvariant();
            if (said.Length == 0) return false;
            var enumWord = type.ToString().ToLowerInvariant();
            foreach (var form in new[] { said, said.EndsWith("s") ? said.Substring(0, said.Length - 1) : null })
            {
                if (form == null || form.Length == 0) continue;
                if (form == enumWord) return true;
                switch (form)
                {
                    case "structuralplan": if (type == ViewType.EngineeringPlan) return true; break;
                    case "reflectedceilingplan":
                    case "rcp": if (type == ViewType.CeilingPlan) return true; break;
                    case "3d":
                    case "3dview": if (type == ViewType.ThreeD) return true; break;
                    case "drafting": if (type == ViewType.DraftingView) return true; break;
                    case "detailview": if (type == ViewType.Detail) return true; break;
                    case "sheet": if (type == ViewType.DrawingSheet) return true; break;
                }
            }
            return false;
        }

        /// <summary>
        /// One point, from three numbers in MILLIMETRES.
        ///
        /// THE UNIT IS THE WHOLE DECISION, and it is millimetres because that is
        /// what this library already says everywhere else. `HeronUnits` exists
        /// for one job - millimetres to Revit's internal feet - 59 caller values
        /// across the fragment library are named `...Mm`, and D3 in
        /// NEEDS-CHECKING, called there the single most important line in the
        /// file, is written "200 mm. Not 200 feet".
        ///
        /// IT WAS ALREADY DECIDED, BY THE PEOPLE WHO COULD NOT PASS A POINT.
        /// `array-elements-radial` takes `centreXMm` and `centreYMm`;
        /// `place-detail-item` takes `atXMm` and `atYMm`. Those are points, split
        /// into millimetre scalars because there was no way to send one. The
        /// workaround named the unit; this only writes it down.
        ///
        /// A DIRECTION IS SAFE UNDER THE SAME RULE, and that had to be checked
        /// rather than assumed. Six needs are a direction rather than a
        /// position, and dividing all three components by one number does not
        /// change where a vector points. All six were read: `array-elements`,
        /// `move-to-ray-hit`, `probe-around-elements` and `check-surface-fit`
        /// call `Normalize()`; `check-obstructions` hands it to
        /// `ReferenceIntersector.FindNearest` and `place-family-on-face` uses it
        /// as a facing vector. NONE uses the magnitude. So one rule covers both
        /// and no fragment has to say which kind it wanted.
        ///
        /// THE BOUND IS `HeronUnits.MaxMillimetres` - 100 km. A number past that
        /// is a transcription error or a value that arrived in the wrong unit,
        /// and it is refused rather than converted. That is the same guard the
        /// move path already applies to a distance, applied to a coordinate.
        /// </summary>
        private static XYZ OnePoint(string text, out string problem)
        {
            problem = null;

            var parts = Parts(text, out problem);
            if (parts == null) return null;
            if (parts.Count != 3)
            {
                problem = "A point is three numbers in MILLIMETRES, separated by commas - "
                        + "\"0, 0, 0\" or \"5000, 3000, 2800\". \"" + text + "\" has "
                        + parts.Count + " number" + (parts.Count == 1 ? "" : "s") + " in it.";
                return null;
            }

            var ordinates = new double[3];
            for (var index = 0; index < 3; index++)
            {
                double millimetres;
                if (!double.TryParse(parts[index], NumberStyles.Float,
                                     CultureInfo.InvariantCulture, out millimetres))
                {
                    problem = "\"" + parts[index] + "\" is not a number, and a point is three "
                            + "of them in millimetres. Type digits only - 250 or 250.5, not "
                            + "250mm.";
                    return null;
                }

                // NOT A NUMBER AT ALL, AND THE BOUNDS BELOW CANNOT SEE IT.
                // double.TryParse accepts "NaN", "nan" and "NAN" whatever
                // NumberStyles is set to - the culture's NaNSymbol is honoured
                // regardless - and NaN compares FALSE against every bound, so
                // a greater-than / less-than pair passes it straight through
                // to new XYZ(...). Measured 2026-09-20 against the real parse
                // and the real comparison; FRAGMENT-ISSUES section 5b, row 3.
                if (double.IsNaN(millimetres) || double.IsInfinity(millimetres))
                {
                    problem = "\"" + parts[index] + "\" is not a real number, so Heron cannot "
                            + "place a point at it. A value like that usually arrives from a "
                            + "calculation that did not work out. Type digits only - 250 or 250.5.";
                    return null;
                }

                // THE BOUND, ASKED OF THE PART THAT OWNS IT. HeronUnits already
                // refuses NaN, both infinities and anything past 100 km; this
                // used to be a hand-written pair of comparisons beside it, and
                // the two drifted. One guard, one answer.
                if (!HeronUnits.IsUsableMillimetres(millimetres))
                {
                    problem = "\"" + parts[index] + "\" is further than 100 km from the origin, "
                            + "which is not a coordinate in any building. Heron reads a point in "
                            + "MILLIMETRES - a number this size usually means it was typed in "
                            + "another unit, or has a digit too many.";
                    return null;
                }

                ordinates[index] = HeronUnits.MillimetresToFeet(millimetres);
            }

            return new XYZ(ordinates[0], ordinates[1], ordinates[2]);
        }

        /// <summary>
        /// Several points: semicolons BETWEEN points, commas WITHIN one.
        ///
        ///     "0,0,0; 5000,0,0; 5000,3000,0"
        ///
        /// TWO SEPARATORS BECAUSE ONE CANNOT DO IT. Every other list here is
        /// comma-separated, and a comma-separated list of points is ambiguous
        /// the moment it is read: "0,0,0,1000,0,0" is two points only if you
        /// already know they come in threes, and a list with a number missing
        /// then silently becomes a different, valid-looking list. A separator
        /// that cannot express the mistake is worth more than consistency with
        /// the flat lists.
        /// </summary>
        private static List<XYZ> ManyPoints(string text, out string problem)
        {
            problem = null;

            var points = new List<XYZ>();
            foreach (var piece in (text ?? "").Split(';'))
            {
                var trimmed = piece.Trim();
                if (trimmed.Length == 0) continue;

                var point = OnePoint(trimmed, out problem);
                if (point == null) return null;
                points.Add(point);
            }

            if (points.Count == 0)
            {
                problem = "No points were given. Separate them with semicolons and their "
                        + "three millimetre ordinates with commas - "
                        + "\"0,0,0; 5000,0,0; 5000,3000,0\".";
                return null;
            }
            return points;
        }

        /// <summary>
        /// PAIRS of points: a PIPE between pairs, a semicolon between the two
        /// points of one pair, commas within a point.
        ///
        ///     "0,0,0; 5000,0,0 | 5000,0,0; 5000,3000,0"
        ///
        /// A THIRD SEPARATOR, AND ONLY NOW. The refusal that stood here said a
        /// third separator is a decision to make when a second fragment wants
        /// one, rather than on the strength of a single need. It stayed a
        /// refusal for as long as that was honest. `create-line` is the one
        /// fragment, `pointPairs` was the ONLY need in the library that could
        /// not be typed at all, and the owner asked for it by name - so the
        /// decision is made, and the reason is written here rather than left to
        /// be re-derived.
        ///
        /// THE PIPE IS NOT A STYLE CHOICE. It has to be a character that cannot
        /// appear inside a number and has to look nothing like the two already
        /// in use, because the mistake this shape invites is a PAIR boundary
        /// read as a POINT boundary - which draws a valid-looking set of the
        /// wrong lines instead of raising anything.
        ///
        /// EXACTLY TWO POINTS PER PAIR, REFUSED OTHERWISE. Three in a pair is a
        /// mistyped semicolon, and taking the first two would draw one line and
        /// silently drop a point somebody meant to use.
        /// </summary>
        private static List<IList<XYZ>> PointPairs(string text, out string problem)
        {
            problem = null;

            var pairs = new List<IList<XYZ>>();
            foreach (var piece in (text ?? "").Split('|'))
            {
                var trimmed = piece.Trim();
                if (trimmed.Length == 0) continue;

                var points = ManyPoints(trimmed, out problem);
                if (points == null) return null;

                if (points.Count != 2)
                {
                    problem = "\"" + trimmed + "\" has " + points.Count + " point"
                            + (points.Count == 1 ? "" : "s") + " in it, and a line is drawn "
                            + "between TWO. Separate the two ends of one line with a "
                            + "SEMICOLON and one line from the next with a PIPE - "
                            + "\"0,0,0; 5000,0,0 | 0,0,0; 0,5000,0\" is two lines.";
                    return null;
                }
                pairs.Add(points);
            }

            if (pairs.Count == 0)
            {
                problem = "No point pairs were given. One line is two points in millimetres "
                        + "separated by a semicolon - \"0,0,0; 5000,0,0\" - and one line is "
                        + "separated from the next by a pipe.";
                return null;
            }
            return pairs;
        }

        /// <summary>
        /// ONE LINE, from two points: a semicolon between them, commas within.
        ///
        ///     "0,0,0; 5000,0,0"
        ///
        /// NO NEW SPELLING, AND THAT IS THE POINT. This is exactly the inside
        /// of one `PointPairs` pair - the shape settled on 2026-09-14 - and
        /// `PointPairs`' own refusal already calls a pair of points "a line".
        /// A `Line` need was being refused while the parser that reads one sat
        /// four methods above it, so what was missing was a dispatch row and a
        /// bound curve, not a decision about syntax.
        ///
        /// MILLIMETRES, because `OnePoint` converts and everything downstream
        /// is in Revit's internal feet by the time it gets here.
        ///
        /// A LINE OF NO LENGTH IS REFUSED RATHER THAN THROWN. `Line.CreateBound`
        /// raises on two points closer together than Revit's short-curve
        /// tolerance, and an exception out of here is reported as the FRAGMENT
        /// failing - the fragment has not run yet. The tolerance is read off the
        /// application rather than written down, because it is Revit's number
        /// and not this file's.
        /// </summary>
        private static object OneLine(Document doc, string text, out string problem)
        {
            problem = null;

            var points = ManyPoints(text, out problem);
            if (points == null) return null;

            if (points.Count != 2)
            {
                problem = "\"" + text + "\" has " + points.Count + " point"
                        + (points.Count == 1 ? "" : "s") + " in it, and a line is drawn "
                        + "between TWO. Separate the two ends with a SEMICOLON and their "
                        + "three MILLIMETRE ordinates with commas - \"0,0,0; 5000,0,0\".";
                return null;
            }

            return BoundLine(doc, points[0], points[1], text, out problem);
        }

        /// <summary>
        /// SEVERAL LINES - the `PointPairs` spelling exactly, a PIPE between
        /// them, handed back as curves.
        ///
        ///     "0,0,0; 5000,0,0 | 5000,0,0; 5000,3000,0"
        ///
        /// THE SAME PARSER, UNCHANGED, and no second syntax to learn: a caller
        /// who can write `create-line`'s `pointPairs` can write
        /// `place-line-based-family`'s `curves`. Every curve produced is a
        /// straight one, and that is a real limit of this rule rather than an
        /// oversight - an arc needs three points and a fourth question (which
        /// way it bulges), and nothing in the library asks for a list of them.
        /// </summary>
        private static object ManyLines(Document doc, string text, out string problem)
        {
            problem = null;

            var pairs = PointPairs(text, out problem);
            if (pairs == null) return null;

            var curves = new List<Curve>();
            foreach (var pair in pairs)
            {
                var line = BoundLine(doc, pair[0], pair[1], text, out problem) as Curve;
                if (line == null) return null;
                curves.Add(line);
            }
            return curves;
        }

        /// <summary>
        /// Two points to a bound line, or the refusal Revit would have thrown.
        ///
        /// THE DISTANCE IS CHECKED BEFORE THE CALL, not caught after it. Both
        /// answers are a refusal either way; the difference is the sentence. A
        /// caught exception says "Curve length is too small for Revit's
        /// tolerance", which names a tolerance nobody has in millimetres and
        /// does not say which pair of numbers is wrong.
        /// </summary>
        private static object BoundLine(Document doc, XYZ from, XYZ to, string text,
                                        out string problem)
        {
            problem = null;

            var shortest = 0.0;
            try { shortest = doc.Application.ShortCurveTolerance; } catch { }

            var length = from.DistanceTo(to);
            if (length <= shortest)
            {
                problem = "The two ends of a line in \"" + text + "\" are "
                        + HeronUnits.DescribeMillimetres(HeronUnits.FeetToMillimetres(length))
                        + " apart, and Revit will not make a line shorter than "
                        + HeronUnits.DescribeMillimetres(
                              HeronUnits.FeetToMillimetres(shortest))
                        + ". Check the two points are not the same one typed twice.";
                return null;
            }

            return Line.CreateBound(from, to);
        }

        /// <summary>
        /// The graphic overrides a view carries, written the way Revit's own
        /// override dialog puts them.
        ///
        ///     "halftone=true; transparency=50; projection-line-colour=255,0,0"
        ///
        /// SEMICOLONS BETWEEN SETTINGS, because a colour is already three
        /// comma-separated numbers and a comma cannot do both jobs.
        ///
        /// WHAT THE VISIBILITY/GRAPHICS OVERRIDE DIALOG PUTS IN FRONT OF A
        /// MODELLER, AND NOTHING ELSE. OverrideGraphicSettings carries a few
        /// members no dialog shows; a property nobody asked for is a property
        /// nobody checks. An unknown key is refused by NAMING every one that is
        /// accepted, so a wrong spelling is one line away from a right one
        /// rather than a shrug.
        ///
        /// THE PATTERNS ARE HERE NOW, BY NAME. Until 2026-09-28 they were left
        /// out on the grounds that a pattern is an ELEMENT - and the result was
        /// a colour stored against a pattern that was never set, which reads
        /// back perfectly and paints nothing. The Filters tab of
        /// Visibility/Graphics is mostly patterns, so a parser without them
        /// could not fill it in (FRAGMENT-ISSUES 5b-248). A name is looked up
        /// in the model, and an unknown one is refused with the ones that
        /// exist. "solid" is Revit's solid fill found by what it IS - never a
        /// hard-coded id, which differs between models.
        ///
        /// FILL PATTERNS ARE DRAFTING PATTERNS. Every Set*PatternId on
        /// OverrideGraphicSettings says "the fill pattern must be a drafting
        /// pattern", on the 2020, 2024 and 2027 reference assemblies alike. A
        /// name that exists only as a model pattern is refused and says so,
        /// rather than handed to Revit to find out.
        ///
        /// ENABLE FILTER AND VISIBILITY ARE NOT OVERRIDES. They are ticks on a
        /// view's Filters tab, set by APPLY_VIEW_FILTER's own values, and
        /// typing them here is refused by saying where they go - the mistake is
        /// natural, because the dialog shows them in the same row.
        ///
        /// AMERICAN SPELLING IS ACCEPTED WHEREVER BRITISH IS. The Revit API
        /// spells it one way and this repository the other, and refusing over
        /// that would be the tool being right about nothing.
        /// </summary>
        private static object OneOverride(Document doc, string text, out string problem)
        {
            problem = null;

            var settings = new OverrideGraphicSettings();
            var given = 0;

            // NONE IS SAID, NOT LEFT BLANK. A blank stays refused below; the
            // word asks for no override on purpose - a filter put on a view to
            // hide or switch off rather than to colour, or an element's
            // override cleared. What it does after that is the tool's to say.
            var whole = (text ?? "").Trim();
            if (string.Equals(whole, "none", StringComparison.OrdinalIgnoreCase)
                || string.Equals(whole, "no override", StringComparison.OrdinalIgnoreCase))
                return settings;

            foreach (var piece in (text ?? "").Split(';'))
            {
                var trimmed = piece.Trim();
                if (trimmed.Length == 0) continue;

                var split = trimmed.IndexOf('=');
                if (split <= 0)
                {
                    problem = "\"" + trimmed + "\" is not a setting. Each one is a name, an "
                            + "equals sign and a value - \"halftone=true\" - and several are "
                            + "separated with semicolons.";
                    return null;
                }

                var key = trimmed.Substring(0, split).Trim().ToLowerInvariant()
                                 .Replace("color", "colour").Replace(" ", "-");
                var value = trimmed.Substring(split + 1).Trim();
                given++;

                if (key == "halftone")
                {
                    bool flag;
                    if (!bool.TryParse(value, out flag))
                    {
                        problem = "\"" + value + "\" is not true or false, and halftone is "
                                + "one or the other.";
                        return null;
                    }
                    settings.SetHalftone(flag);
                    continue;
                }

                if (key == "transparency" || key == "surface-transparency")
                {
                    int percent;
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture,
                                      out percent) || percent < 0 || percent > 100)
                    {
                        problem = "\"" + value + "\" is not a percentage from 0 to 100, which "
                                + "is what Revit's surface transparency is.";
                        return null;
                    }
                    settings.SetSurfaceTransparency(percent);
                    continue;
                }

                if (key == "projection-line-weight" || key == "cut-line-weight")
                {
                    int weight;
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture,
                                      out weight) || weight < 1 || weight > 16)
                    {
                        problem = "\"" + value + "\" is not a line weight. Revit's are whole "
                                + "numbers from 1 to 16.";
                        return null;
                    }
                    if (key == "projection-line-weight") settings.SetProjectionLineWeight(weight);
                    else settings.SetCutLineWeight(weight);
                    continue;
                }

                if (key == "detail-level")
                {
                    var wantedLevel = value.Trim().ToLowerInvariant();
                    if (wantedLevel == "coarse") settings.SetDetailLevel(ViewDetailLevel.Coarse);
                    else if (wantedLevel == "medium") settings.SetDetailLevel(ViewDetailLevel.Medium);
                    else if (wantedLevel == "fine") settings.SetDetailLevel(ViewDetailLevel.Fine);
                    else
                    {
                        problem = "\"" + value + "\" is not a detail level. Revit's are "
                                + "Coarse, Medium and Fine.";
                        return null;
                    }
                    continue;
                }

                // THE SHORT NAMES STAY. surface-colour and cut-colour were the
                // only pattern colours before the background ones existed, and
                // a caller written then keeps working. "Pattern Colour" is the
                // dialog's own word, so it is folded FIRST - surface-pattern-colour
                // then lands on the short name and is mapped with it.
                key = key.Replace("-pattern-colour", "-colour");
                if (key == "surface-colour") key = "surface-foreground-colour";
                else if (key == "cut-colour") key = "cut-foreground-colour";
                else if (key == "surface-pattern") key = "surface-foreground-pattern";
                else if (key == "cut-pattern") key = "cut-foreground-pattern";
                else if (key == "foreground-visible") key = "surface-foreground-visible";
                else if (key == "background-visible") key = "surface-background-visible";

                if (key == "projection-line-colour" || key == "cut-line-colour"
                    || key == "surface-foreground-colour" || key == "surface-background-colour"
                    || key == "cut-foreground-colour" || key == "cut-background-colour")
                {
                    var colour = OneColour(value, out problem) as Color;
                    if (colour == null) return null;
                    if (key == "projection-line-colour") settings.SetProjectionLineColor(colour);
                    else if (key == "cut-line-colour") settings.SetCutLineColor(colour);
                    else if (key == "surface-foreground-colour") settings.SetSurfaceForegroundPatternColor(colour);
                    else if (key == "surface-background-colour") settings.SetSurfaceBackgroundPatternColor(colour);
                    else if (key == "cut-foreground-colour") settings.SetCutForegroundPatternColor(colour);
                    else settings.SetCutBackgroundPatternColor(colour);
                    continue;
                }

                if (key == "projection-line-pattern" || key == "cut-line-pattern")
                {
                    var linePattern = OneLinePattern(doc, value, out problem);
                    if (linePattern == null) return null;
                    if (key == "projection-line-pattern") settings.SetProjectionLinePatternId(linePattern);
                    else settings.SetCutLinePatternId(linePattern);
                    continue;
                }

                if (key == "surface-foreground-pattern" || key == "surface-background-pattern"
                    || key == "cut-foreground-pattern" || key == "cut-background-pattern")
                {
                    var fillPattern = OneFillPattern(doc, value, out problem);
                    if (fillPattern == null) return null;
                    if (key == "surface-foreground-pattern") settings.SetSurfaceForegroundPatternId(fillPattern);
                    else if (key == "surface-background-pattern") settings.SetSurfaceBackgroundPatternId(fillPattern);
                    else if (key == "cut-foreground-pattern") settings.SetCutForegroundPatternId(fillPattern);
                    else settings.SetCutBackgroundPatternId(fillPattern);
                    continue;
                }

                if (key == "surface-foreground-visible" || key == "surface-background-visible"
                    || key == "cut-foreground-visible" || key == "cut-background-visible")
                {
                    bool shown;
                    if (!bool.TryParse(value, out shown))
                    {
                        problem = "\"" + value + "\" is not true or false, and " + key + " is "
                                + "the Visible tick beside a pattern - on or off.";
                        return null;
                    }
                    if (key == "surface-foreground-visible") settings.SetSurfaceForegroundPatternVisible(shown);
                    else if (key == "surface-background-visible") settings.SetSurfaceBackgroundPatternVisible(shown);
                    else if (key == "cut-foreground-visible") settings.SetCutForegroundPatternVisible(shown);
                    else settings.SetCutBackgroundPatternVisible(shown);
                    continue;
                }

                if (key == "enable-filter" || key == "enabled" || key == "enable"
                    || key == "visible" || key == "visibility")
                {
                    problem = "\"" + key + "\" is not a graphic override - it is a tick on the "
                            + "view's Filters tab, beside the overrides rather than inside them. "
                            + "APPLY_VIEW_FILTER sets it with its own values: enabled=true or "
                            + "false for Enable Filter, visible=true or false for Visibility.";
                    return null;
                }

                problem = "\"" + key + "\" is not a graphic override Heron can set. It takes "
                        + "halftone, transparency, detail-level, projection-line-colour, "
                        + "projection-line-weight, projection-line-pattern, "
                        + "surface-foreground-pattern, surface-foreground-colour, "
                        + "surface-foreground-visible, surface-background-pattern, "
                        + "surface-background-colour, surface-background-visible, "
                        + "cut-line-colour, cut-line-weight, cut-line-pattern, "
                        + "cut-foreground-pattern, cut-foreground-colour, "
                        + "cut-foreground-visible, cut-background-pattern, "
                        + "cut-background-colour, cut-background-visible, "
                        + "surface-colour and cut-colour - separated with "
                        + "semicolons, like \"halftone=true; surface-foreground-pattern=solid\".";
                return null;
            }

            if (given == 0)
            {
                problem = "No overrides were given, and an empty set of them would leave the "
                        + "view exactly as it is while reporting that it had been changed. "
                        + "Name at least one - \"halftone=true\" - or type none for no "
                        + "override at all.";
                return null;
            }
            return settings;
        }

        /// <summary>
        /// A line pattern by the name Revit's Line Patterns dialog shows it,
        /// or "solid". Null and a problem when there is no such pattern.
        ///
        /// SOLID IS NOT AN ELEMENT. Revit's solid line has an id of its own and
        /// no LinePatternElement behind it, so it is asked for by what it is -
        /// `GetSolidPatternId` - and never by a number, which would be this
        /// file remembering something the model decides.
        /// </summary>
        private static ElementId OneLinePattern(Document doc, string text, out string problem)
        {
            problem = null;
            var said = (text ?? "").Trim();

            if (string.Equals(said, "solid", StringComparison.OrdinalIgnoreCase))
                return LinePatternElement.GetSolidPatternId();

            var known = new List<string>();
            foreach (LinePatternElement pattern in new FilteredElementCollector(doc)
                         .OfClass(typeof(LinePatternElement)))
            {
                if (pattern == null) continue;
                if (string.Equals(pattern.Name, said, StringComparison.OrdinalIgnoreCase))
                    return pattern.Id;
                known.Add(pattern.Name);
            }

            known.Sort(StringComparer.OrdinalIgnoreCase);
            problem = "No line pattern called \"" + said + "\" in " + doc.Title + ". Type Solid, "
                    + "or one of the " + known.Count + " in Manage, Additional Settings, Line "
                    + "Patterns" + (known.Count == 0 ? "." : ": "
                        + string.Join(", ", known.Take(20).ToArray())
                        + (known.Count > 20 ? " and " + (known.Count - 20) + " more." : "."));
            return null;
        }

        /// <summary>
        /// A DRAFTING fill pattern by name, or "solid" for Revit's solid fill.
        /// Null and a problem when there is none.
        ///
        /// SOLID IS FOUND BY WHAT IT IS - `FillPattern.IsSolidFill` on a
        /// drafting pattern - because its name is whatever the template called
        /// it ("&lt;Solid fill&gt;", "Solid fill") and its id differs between
        /// models. The same lookup SET_CATEGORY_SOLID_FILL makes.
        ///
        /// A MODEL PATTERN OF THE SAME NAME IS REFUSED BY NAME. The API says
        /// every override pattern "must be a drafting pattern"; saying so here
        /// costs one sentence, and handing one to Revit costs a failed write.
        /// </summary>
        private static ElementId OneFillPattern(Document doc, string text, out string problem)
        {
            problem = null;
            var said = (text ?? "").Trim().Trim('<', '>').Trim();
            var wantSolid = string.Equals(said, "solid", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(said, "solid fill", StringComparison.OrdinalIgnoreCase);

            var drafting = new List<string>();
            var modelOnly = false;
            foreach (FillPatternElement element in new FilteredElementCollector(doc)
                         .OfClass(typeof(FillPatternElement)))
            {
                FillPattern pattern = null;
                try { pattern = element == null ? null : element.GetFillPattern(); }
                catch { pattern = null; }
                if (pattern == null) continue;

                var isDrafting = pattern.Target == FillPatternTarget.Drafting;
                if (wantSolid)
                {
                    if (isDrafting && pattern.IsSolidFill) return element.Id;
                    continue;
                }

                var matches = string.Equals(element.Name.Trim('<', '>').Trim(), said,
                                            StringComparison.OrdinalIgnoreCase);
                if (isDrafting)
                {
                    if (matches) return element.Id;
                    drafting.Add(element.Name);
                }
                else if (matches) modelOnly = true;
            }

            if (wantSolid)
            {
                problem = "This model has no solid drafting fill pattern, so \"solid\" has "
                        + "nothing to point at. Every Revit template ships one; a model without "
                        + "it has had it purged.";
                return null;
            }

            drafting.Sort(StringComparer.OrdinalIgnoreCase);
            problem = (modelOnly
                          ? "\"" + said + "\" is a MODEL pattern, and a graphic override takes "
                            + "drafting patterns only - Revit's API says so for every pattern "
                            + "slot. "
                          : "No drafting fill pattern called \"" + said + "\" in " + doc.Title
                            + ". ")
                    + "Type solid, or one of the " + drafting.Count + " drafting patterns"
                    + (drafting.Count == 0 ? "." : ": "
                        + string.Join(", ", drafting.Take(20).ToArray())
                        + (drafting.Count > 20 ? " and " + (drafting.Count - 20) + " more." : "."));
            return null;
        }

        /// <summary>
        /// A TABLE OF VALUES BY NAME, written the way the overrides above are.
        ///
        ///     "Walls=150; Structural Framing=50"    a clearance per category
        ///     "view=*-Mech*; sheet=A-*"             a name pattern per kind
        ///
        /// SEMICOLONS BETWEEN ENTRIES, an equals sign inside each - the same
        /// shape as `OneOverride` and for the same reason: one separator has to
        /// survive a value that already contains commas.
        ///
        /// TWO NEEDS IN THE WHOLE LIBRARY, AND BOTH WERE UNRUNNABLE.
        /// `check-minimum-clearance.rules` is `IDictionary&lt;string, double&gt;`
        /// and `check-model-standards.namePatterns` is
        /// `IDictionary&lt;string, string&gt;`; `FromRequest` refused `IDictionary`
        /// by name and neither could be omitted, so between the two refusals
        /// neither fragment had ever executed a line. Measured 2026-09-15 on
        /// Project1 both ways - `[needs_request_values]` without the value and
        /// `[bad_request_value]` with one. FRAGMENT-ISSUES row 98.
        ///
        /// THE KEY IS KEPT EXACTLY AS TYPED, which is the one place this must
        /// NOT copy `OneOverride`. That method lower-cases its keys and turns
        /// spaces into hyphens, because its keys are nine words it defines
        /// itself. These keys are the MODEL'S words - `target.Category.Name`
        /// returns "Structural Framing", capital S, capital F, with the space -
        /// and a normalised key would match nothing and report a clean sweep.
        ///
        /// A NUMBER IS LEFT IN THE UNIT IT WAS TYPED IN. D-71 puts length
        /// conversion in the FRAGMENT, not at this boundary, precisely because
        /// this method cannot know whether a number is a length, an airflow or
        /// a count - and here it does not even know what the KEY means. So 150
        /// arrives as 150 and `check-minimum-clearance` divides by 304.8 itself,
        /// the same line its `defaultClearance` goes through.
        ///
        /// AN EMPTY TABLE IS ALLOWED AND MEANS "NO ENTRIES". Both fragments
        /// document that reading - `defaultClearance` catches whatever the table
        /// does not name, and a section with no pattern reports NOT CHECKED
        /// rather than a pass. Refusing it would make the ordinary case - one
        /// blanket clearance, no per-category exceptions - the one that cannot
        /// be asked for.
        ///
        /// A VALUE IN DOUBLE QUOTES KEEPS ITS SEMICOLONS - `Note="a; b"` - and
        /// its spaces, and \" inside it is a quote (row 5b-1994). The split
        /// itself is HeronBindingNote.NamedEntries, proved without Revit.
        ///
        /// A REPEATED KEY IS REFUSED rather than last-one-wins. Typing `Walls`
        /// twice means one of the two numbers is silently thrown away, and
        /// which one depends on an ordering nobody can see.
        /// </summary>
        private static object NamedValues(string text, bool asNumbers, string need,
                                          out string problem)
        {
            problem = null;

            var numbers = new Dictionary<string, double>();
            var words = new Dictionary<string, string>();
            var shown = asNumbers ? "\"Walls=150; Structural Framing=50\""
                                  : "\"view=*-Mech*; sheet=A-*\"";

            // THE SPLIT IS HeronBindingNote.NamedEntries - row 5b-1994. A value in
            // double quotes keeps its semicolons and spaces there; an unquoted
            // list splits exactly as it did here. Everything after the FIRST
            // equals sign is the value, so a pattern may contain one.
            var entries = HeronBindingNote.NamedEntries(text, need, shown, out problem);
            if (entries == null) return null;

            foreach (var entry in entries)
            {
                var key = entry.Key;
                var value = entry.Value;

                if (numbers.ContainsKey(key) || words.ContainsKey(key))
                {
                    problem = "'" + key + "' is named twice in '" + need + "'. One of the two "
                            + "values would be thrown away and which one depends on an order "
                            + "nobody can see, so say it once.";
                    return null;
                }

                if (!asNumbers) { words[key] = value; continue; }

                double number;
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture,
                                     out number))
                {
                    problem = "\"" + value + "\" is not a number, and '" + key + "' in '" + need
                            + "' is one. Type digits only - 150 or 150.5, not 150mm.";
                    return null;
                }
                if (!IsReal(number))
                {
                    problem = NotReal(value);
                    return null;
                }
                numbers[key] = number;
            }

            return asNumbers ? (object)numbers : (object)words;
        }

        /// <summary>
        /// The KIND of value a parameter holds - a length, a number, a yes/no -
        /// as Revit's own SpecTypeId.
        ///
        /// BY REFLECTION, AND NOT BECAUSE REFLECTION IS PLEASANT. ForgeTypeId
        /// and SpecTypeId arrived at Revit 2021, and this file compiles for 2020
        /// to 2027 from ONE source with no version #if anywhere in it (D-05).
        /// Naming either type here would break the 2020 build outright. The
        /// fragments that want one already declare revit: ["2022", ...], so a
        /// caller on 2020 is never asked for it - and if one is, this refuses in
        /// words rather than the add-in failing to load.
        ///
        /// THE SPEC IS NAMED BY WHAT THE PARAMETER HOLDS, not by an API
        /// identifier. Somebody adding a parameter says "it's a length"; nobody
        /// says "autodesk.spec.aec:length-2.0.0", and asking them to would be
        /// this library doing the opposite of its job.
        ///
        /// TEXT AND YES/NO LIVE ON NESTED CLASSES - SpecTypeId.String.Text and
        /// SpecTypeId.Boolean.YesNo - which is why the table below carries an
        /// owner as well as a member.
        /// </summary>
        private static object OneSpecTypeId(string text, out string problem)
        {
            problem = null;

            var said = (text ?? "").Trim();
            var lowered = said.ToLowerInvariant().Replace(" ", "").Replace("-", "")
                              .Replace("/", "").Replace("_", "");

            string owner = null;
            string member = null;

            if (lowered == "length" || lowered == "distance") member = "Length";
            else if (lowered == "number" || lowered == "decimal") member = "Number";
            else if (lowered == "angle") member = "Angle";
            else if (lowered == "area") member = "Area";
            else if (lowered == "volume") member = "Volume";
            else if (lowered == "currency" || lowered == "cost") member = "Currency";
            else if (lowered == "mass") member = "Mass";
            else if (lowered == "text" || lowered == "string")
            {
                owner = "String"; member = "Text";
            }
            else if (lowered == "yesno" || lowered == "boolean" || lowered == "bool")
            {
                owner = "Boolean"; member = "YesNo";
            }
            else if (lowered == "integer" || lowered == "wholenumber")
            {
                owner = "Int"; member = "Integer";
            }
            else
            {
                problem = "\"" + said + "\" is not a kind of value Heron knows. Say what the "
                        + "parameter HOLDS - Length, Number, Integer, Angle, Area, Volume, "
                        + "Mass, Currency, Text or YesNo.";
                return null;
            }

            try
            {
                var specs = typeof(Document).Assembly.GetType("Autodesk.Revit.DB.SpecTypeId");
                if (specs == null)
                {
                    problem = "This Revit release has no SpecTypeId, so the kind of a value "
                            + "cannot be named here. It arrived at Revit 2021.";
                    return null;
                }

                var holder = specs;
                if (owner != null)
                {
                    holder = specs.GetNestedType(owner, System.Reflection.BindingFlags.Public);
                    if (holder == null)
                    {
                        problem = "This Revit release has no SpecTypeId." + owner + ", so \""
                                + said + "\" cannot be named on it.";
                        return null;
                    }
                }

                var property = holder.GetProperty(member,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (property == null)
                {
                    problem = "This Revit release has no SpecTypeId"
                            + (owner == null ? "" : "." + owner) + "." + member + ", so \""
                            + said + "\" cannot be named on it.";
                    return null;
                }

                var built = property.GetValue(null, null);
                if (built == null)
                {
                    problem = "Revit returned nothing for SpecTypeId"
                            + (owner == null ? "" : "." + owner) + "." + member + ".";
                    return null;
                }
                return built;
            }
            catch (Exception ex)
            {
                problem = "\"" + said + "\" could not be turned into a Revit value kind: "
                        + ex.Message;
                return null;
            }
        }

        /// <summary>
        /// A value to put INTO a parameter, carrying its own type - Revit's
        /// ParameterValue.
        ///
        ///     "length 2700"   "number 4.5"   "integer 3"
        ///     "text Level 2"  "yesno true"
        ///
        /// THE KIND COMES FIRST BECAUSE THE VALUE CANNOT SAY IT. "2700" is a
        /// length, a count and a price depending on the parameter it is going
        /// into, and a built ParameterValue is an OBJECT with that choice
        /// already made inside it. Guessing from the digits would put a double
        /// into an integer parameter and be refused by Revit - or worse, be
        /// accepted somewhere it means something else.
        ///
        /// AND THIS IS WHERE A LENGTH IS CONVERTED, WHICH IS D-71's EXCEPTION
        /// RATHER THAN A BREACH OF IT. D-71 says a FRAGMENT converts its own
        /// millimetres, because the fragment is what knows which of its values
        /// are lengths. Here the value crosses as a finished object, and
        /// SET_GLOBAL_PARAMETER's contract says so itself - "Already built,
        /// carrying its own type. A length arrives in internal feet." A fragment
        /// handed a DoubleParameterValue cannot tell a length from a count, so
        /// it cannot be the one to convert; the only place that knows is the
        /// line where the caller typed the word "length".
        /// </summary>
        private static object OneParameterValue(string text, out string problem)
        {
            problem = null;

            var said = (text ?? "").Trim();
            var space = said.IndexOf(' ');
            var kind = space > 0 ? said.Substring(0, space).Trim().ToLowerInvariant() : "";
            var rest = space > 0 ? said.Substring(space + 1).Trim() : "";

            if (kind == "text" || kind == "string") return new StringParameterValue(rest);

            if (kind == "yesno" || kind == "boolean" || kind == "bool")
            {
                bool flag;
                if (!bool.TryParse(rest, out flag))
                {
                    problem = "\"" + rest + "\" is not true or false, and a yes/no parameter "
                            + "holds one or the other.";
                    return null;
                }
                return new IntegerParameterValue(flag ? 1 : 0);
            }

            if (kind == "integer" || kind == "whole")
            {
                int whole;
                if (!int.TryParse(rest, NumberStyles.Integer, CultureInfo.InvariantCulture,
                                  out whole))
                {
                    problem = "\"" + rest + "\" is not a whole number. Type digits only - 3, "
                            + "not 3.0 and not 3mm.";
                    return null;
                }
                return new IntegerParameterValue(whole);
            }

            if (kind == "number")
            {
                double number;
                if (!double.TryParse(rest, NumberStyles.Float, CultureInfo.InvariantCulture,
                                     out number))
                {
                    problem = "\"" + rest + "\" is not a number. Type digits only - 4.5, not "
                            + "4.5mm.";
                    return null;
                }

                // NOT A REAL NUMBER, AND THIS BRANCH WAS MISSED THE FIRST TIME.
                // The `length` case below was guarded on 2026-09-20 and this one
                // was not, which a Codex review on PR #219 caught: `number NaN`
                // parses (TryParse honours the culture's NaN symbol whatever
                // NumberStyles says) and went straight into a
                // DoubleParameterValue, so a SET_GLOBAL_PARAMETER request
                // reached GlobalParameter.SetValue with a NaN in it. There is no
                // millimetre bound to apply here - a unitless number may be any
                // finite value - so the check is only that it IS finite.
                // FRAGMENT-ISSUES section 5b, row 3.
                if (double.IsNaN(number) || double.IsInfinity(number))
                {
                    problem = "\"" + rest + "\" is not a real number, so Heron will not put it "
                            + "in a parameter. A value like that usually arrives from a "
                            + "calculation that did not work out. Type digits only - 4.5.";
                    return null;
                }

                return new DoubleParameterValue(number);
            }

            if (kind == "length")
            {
                double millimetres;
                if (!double.TryParse(rest, NumberStyles.Float, CultureInfo.InvariantCulture,
                                     out millimetres))
                {
                    problem = "\"" + rest + "\" is not a number, and a length is one in "
                            + "MILLIMETRES. Type digits only - 2700, not 2700mm.";
                    return null;
                }
                // NOT A NUMBER AT ALL. The same hole as the point parser above
                // and the more dangerous half of it: this value goes into a
                // DoubleParameterValue, so a NaN that gets past here is written
                // to a parameter on somebody's model rather than used for one
                // geometry call. FRAGMENT-ISSUES section 5b, row 3.
                if (double.IsNaN(millimetres) || double.IsInfinity(millimetres))
                {
                    problem = "\"" + rest + "\" is not a real number, so Heron will not put it "
                            + "in a parameter. A value like that usually arrives from a "
                            + "calculation that did not work out. Type digits only - 2700.";
                    return null;
                }

                // THE BOUND, ASKED OF THE PART THAT OWNS IT - see the note in
                // the point parser above.
                if (!HeronUnits.IsUsableMillimetres(millimetres))
                {
                    problem = "\"" + rest + "\" is longer than 100 km, which is not a length "
                            + "in any building. Heron reads a length in MILLIMETRES - a number "
                            + "this size usually means it was typed in another unit.";
                    return null;
                }
                return new DoubleParameterValue(HeronUnits.MillimetresToFeet(millimetres));
            }

            problem = "A parameter value has to say what KIND it is first, because \"" + said
                    + "\" on its own could be a length, a count or a price and those are "
                    + "different things inside Revit. Type one of \"length 2700\" "
                    + "(millimetres), \"number 4.5\", \"integer 3\", \"text Level 2\" or "
                    + "\"yesno true\".";
            return null;
        }

        /// <summary>
        /// Every element of a given CLASS whose name matches, read the way Revit
        /// writes it.
        ///
        /// TWO SPELLINGS, because Revit's own interface uses both: the name on
        /// its own ("Generic - 200mm") and the family and type together ("Basic
        /// Wall: Generic - 200mm"), which is what the Properties palette and
        /// every type selector show. The second exists because the first is not
        /// unique - "Standard" is the type name of a dozen unrelated families in
        /// an ordinary project. Only types have a family, so only they get it.
        ///
        /// WHY THE CLASS IS TESTED IN .NET RATHER THAN GIVEN TO REVIT'S FILTER.
        /// OfClass would be the obvious route and it is not used, because four
        /// of the classes this has to accept are ABSTRACT - HostObjAttributes,
        /// MEPCurveType, FilterElement, ElementType - and which abstract classes
        /// ElementClassFilter accepts is a runtime question this file cannot
        /// answer at compile time on eight releases. IsInstanceOfType is plain
        /// .NET, means exactly the same thing, and cannot throw. The two coarse
        /// collectors below narrow the walk to the right half of the model
        /// first, so the cost is one type test per candidate.
        /// </summary>
        private static List<Element> ElementsNamed(Document doc, Type wanted, string text)
        {
            var collector = typeof(ElementType).IsAssignableFrom(wanted)
                ? new FilteredElementCollector(doc).WhereElementIsElementType()
                : new FilteredElementCollector(doc).WhereElementIsNotElementType();

            var found = new List<Element>();
            foreach (var element in collector)
            {
                if (element == null || !wanted.IsInstanceOfType(element)) continue;

                string readable;
                try { readable = element.Name; } catch { continue; }
                if (string.Equals(readable, text, StringComparison.Ordinal))
                {
                    found.Add(element);
                    continue;
                }

                var type = element as ElementType;
                if (type == null) continue;
                string family;
                try { family = type.FamilyName; } catch { continue; }
                // "Family: Type", or "Family : Type" as SELECT_TYPES prints it
                // (row 5b-292) - one rule, proved in Heron.BindingNote.TestHost.
                if (HeronBindingNote.TypeNameMatches(family, readable, text))
                    found.Add(element);
            }
            return found;
        }

        /// <summary>
        /// Every name ElementsNamed would match in that class, for a refusal's
        /// list (row 5b-2615): a type as "Family: Type", which always says
        /// which one. Read only once nothing matched, and it binds nothing.
        /// </summary>
        private static List<string> NamesOf(Document doc, Type wanted)
        {
            var collector = typeof(ElementType).IsAssignableFrom(wanted)
                ? new FilteredElementCollector(doc).WhereElementIsElementType()
                : new FilteredElementCollector(doc).WhereElementIsNotElementType();

            var names = new List<string>();
            foreach (var element in collector)
            {
                if (element == null || !wanted.IsInstanceOfType(element)) continue;
                try
                {
                    var type = element as ElementType;
                    var family = type == null ? null : type.FamilyName;
                    names.Add(string.IsNullOrEmpty(family) ? element.Name : family + ": " + element.Name);
                }
                catch { continue; }
            }
            return names;
        }

        /// <summary>
        /// One element of a named class, or a refusal that says how to name it.
        ///
        /// `kind` is what to call it in the message - "wall type", "phase" - and
        /// it is passed rather than derived from the class name because the
        /// reader is a modeller. "No HostObjAttributes called ..." names the
        /// class this file happens to filter on; "No wall, floor, ceiling or
        /// roof type called ..." is the sentence that says what to type next.
        /// </summary>
        private static object OneOfClass(Document doc, Type wanted, string kind,
                                         string text, out string problem)
        {
            problem = null;

            var found = ElementsNamed(doc, wanted, text);
            if (found.Count == 1) return found[0];

            var areTypes = typeof(ElementType).IsAssignableFrom(wanted);

            if (found.Count == 0)
            {
                problem = "No " + kind + " called \"" + text + "\" in " + doc.Title
                        + ". The name has to match what Revit shows, capitals included"
                        + (areTypes
                              ? " - the Properties palette writes it \"Basic Wall: Generic "
                                + "- 200mm\", and either that or just \"Generic - 200mm\" "
                                + "works when the short name is unique."
                              : ".")
                        + HeronNearNames.There(text, NamesOf(doc, wanted));
                return null;
            }

            var choices = new List<string>();
            foreach (var element in found)
            {
                var type = element as ElementType;
                string family = null;
                if (type != null) { try { family = type.FamilyName; } catch { family = null; } }
                var option = string.IsNullOrEmpty(family) ? text : family + ": " + text;
                if (!choices.Contains(option)) choices.Add(option);
            }

            problem = found.Count + " " + kind + "s in " + doc.Title + " are called \""
                    + text + "\", so the name does not say which one is meant."
                    + (choices.Count > 1
                          ? " Say which: " + string.Join(", or ", choices.ToArray()) + "."
                          : " Rename one.");
            return null;
        }

        /// <summary>
        /// One room, space or area - by its element id, by "Name Number" as
        /// Revit writes it, by its number, or by its name, in that order; or a
        /// refusal that lists every one the words fit. Row 5b-3071.
        ///
        /// HeronNearNames decides, and is proved without Revit. ROOM_NAME is
        /// the name alone, on a space and an area too; Element.Name is the two
        /// together.
        /// </summary>
        private static object OneRoom(Document doc, string text, out string problem)
        {
            problem = null;
            var found = new List<Element>();
            var rows = new List<HeronNearNames.RoomRow>();
            foreach (var element in new FilteredElementCollector(doc).WhereElementIsNotElementType())
            {
                var room = element as SpatialElement;
                if (room == null) continue;
                var row = new HeronNearNames.RoomRow { Id = room.Id.ToString(), Kind = room.GetType().Name };
                try { row.Full = room.Name; } catch { }
                try { row.Number = room.Number; } catch { }
                try { row.Name = room.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString(); } catch { }
                try { row.Level = room.Level?.Name; } catch { }
                found.Add(room);
                rows.Add(row);
            }

            string by;
            var hits = HeronNearNames.RoomsSaid(text, rows, out by);
            if (hits.Count == 1) return found[hits[0]];
            problem = HeronNearNames.WhichRoom(text, rows, hits, by, doc.Title);
            return null;
        }

        /// <summary>
        /// One element, by name, or a refusal that says how to name it.
        ///
        /// THE NEED'S NAME DECIDES WHICH OF TWO THINGS THIS IS, AND THAT IS THE
        /// WHOLE RULE. Fragments declare a need as `Element` meaning two
        /// different things:
        ///
        ///   a TYPE to build with     wallType, floorType, ceilingType,
        ///                            regionType, runType, hostType
        ///   a specific INSTANCE      reference (align to THIS duct), target,
        ///                            source, run, start, host
        ///
        /// The first has a name a modeller already says out loud, and it is the
        /// name Revit itself prints. THE SECOND HAS NO NAME AT ALL - a wall is
        /// not called anything, and Element.Name on an instance returns its
        /// TYPE's name, so "Generic - 200mm" would match every wall in the model
        /// rather than the one that was meant. Searching instances would turn a
        /// missing rule into a WRONG ANSWER, which is the trade this file exists
        /// to refuse.
        ///
        /// So instances are refused, and the refusal says which kind of thing
        /// was asked for. A caller who misspelt a type name and a caller who
        /// wants "that duct there" have different problems, and one message
        /// cannot serve both.
        ///
        /// THIS PARAGRAPH DESCRIBED AN INTENTION UNTIL 2026-09-10, NOT THE CODE.
        /// Nothing refused: the body was one line resolving against every
        /// ElementType in the model, so an instance-meaning need bound a TYPE
        /// and the fragment ran on it. See the body for what draws the line now.
        ///
        /// THE NARROWER DECLARATIONS ARE BETTER, AND ARE NOW AVAILABLE. A
        /// contract saying WallType resolves among wall types alone, where
        /// "Generic - 200mm" is unique; the same name against every element type
        /// in the model may not be. This branch stays for the needs that really
        /// are "some type", and for contracts nobody has narrowed yet.
        /// </summary>
        /// <summary>
        /// Does this text mean "the element I have selected in Revit"?
        ///
        /// ONE WORD, SPELLED A FEW WAYS, AND NOTHING CLEVERER. A modeller typing
        /// this is answering the refusal above, which says SELECT IT IN REVIT -
        /// so the word has to be the obvious one rather than a syntax to learn.
        /// It is compared case-insensitively and trimmed, and that is all: no
        /// prefix matching, because "selection set" is a different thing in
        /// Revit and must not quietly resolve to this.
        /// </summary>
        private static bool IsSelectionWord(string text)
        {
            var trimmed = (text ?? "").Trim();
            return string.Equals(trimmed, "selected", StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, "selection", StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, "the selected one", StringComparison.OrdinalIgnoreCase);
        }

        private static object OneElement(Document doc, string need, string text,
                                         IList<ElementId> selected, string pickedElsewhere,
                                         out string problem)
        {
            // THE NEED'S NAME DECIDES, BECAUSE THE TYPE CANNOT. `wallType` and
            // `reference` are both written `Element` in a contract and mean
            // opposite things. Only one of them has a name to resolve, so the
            // name is the only thing that can tell them apart here.
            //
            // WHY AN ALLOWLIST RATHER THAN A LIST OF THE INSTANCE NAMES. A list
            // of `reference, target, host, ...` would silently mis-bind the next
            // contract that says `Element duct` - which is this defect exactly,
            // found 2026-09-10 with all fourteen bare `Element` needs meaning an
            // instance and every one of them answering emptily instead of
            // refusing. Refusing by default means a NEW name is refused rather
            // than guessed at, and a guess here is a confident wrong answer.
            if (!IsTypeNeedName(need))
            {
                // "SELECT IT IN REVIT AND RUN THIS AGAIN" WAS ADVICE WITH NO WAY
                // TO TAKE IT. The refusal below has told callers to select the
                // element since 2026-09-10 and there was no word they could then
                // type to mean it, so THIRTEEN fragments were unreachable on a
                // sentence that read like a workaround. Measured 2026-09-13:
                // align-elements, distribute-along-run, filter-elements-by-type,
                // join-geometry, match-element-type, measure-available-fall,
                // measure-distance, read-ceiling-grid, select-by-host,
                // select-group-members, select-touching, trace-connectivity.
                //
                // `selected` IS THE WORD, AND IT MEANS EXACTLY ONE. Not "the
                // first of them" - a Revit selection has no order this code may
                // rely on, and picking one of three would be a confident wrong
                // answer wearing a right one's clothes, which is the defect this
                // whole function exists to refuse. Zero and many are both
                // refused, and both say how many were found so the caller can
                // see what happened without guessing.
                if (IsSelectionWord(text))
                {
                    problem = null;
                    if (selected == null || selected.Count == 0)
                    {
                        // Picked, but inside a link (row 5b-2613).
                        problem = pickedElsewhere ?? "'" + need + "' means one particular element and \"" + text
                                + "\" means the one selected in Revit - but NOTHING is selected. "
                                + "Click the element in the model and run this again.";
                        return null;
                    }
                    if (selected.Count != 1)
                    {
                        problem = "'" + need + "' means ONE particular element and \"" + text
                                + "\" means the one selected in Revit - but " + selected.Count
                                + " are selected. A Revit selection has no order this can rely "
                                + "on, so taking one of them would be a guess. Select just the "
                                + "one that is meant.";
                        return null;
                    }
                    var picked = doc.GetElement(selected[0]);
                    if (picked == null)
                    {
                        problem = "The selected element is not in " + doc.Title + ".";
                        return null;
                    }
                    return picked;
                }

                problem = "'" + need + "' asks for ONE PARTICULAR ELEMENT in the model, "
                        + "and a typed name cannot say which one. An instance has no name "
                        + "of its own - Element.Name on one returns its TYPE's name, so \""
                        + text + "\" would match every element of that type rather than "
                        + "the one that was meant. SELECT IT IN REVIT and pass \"selected\", "
                        + "or name a TYPE if that is what was meant. (A need named like "
                        + "'wallType' or 'floorType' is a type to build with, and that one "
                        + "is typed by name.)";
                return null;
            }
            return OneOfClass(doc, typeof(ElementType), "element type", text, out problem);
        }

        /// <summary>
        /// A colour, three numbers 0 to 255, comma separated.
        ///
        /// THERE IS NO NAME TO LOOK UP, and that is the whole reason this is
        /// three numbers rather than a word. Revit stores a colour as three
        /// bytes and calls it nothing; accepting "red" would be this file
        /// choosing a red, and somebody else living with it on a drawing they
        /// signed. The same argument as OnePoint's, for the same kind of value.
        /// </summary>
        private static object OneColour(string text, out string problem)
        {
            problem = null;

            var parts = Parts(text, out problem);
            if (parts == null) return null;
            if (parts.Count != 3)
            {
                problem = "\"" + text + "\" is not a colour. Type three numbers from 0 to "
                        + "255, comma separated - \"255,0,0\" is red.";
                return null;
            }

            var channels = new byte[3];
            for (int i = 0; i < 3; i++)
            {
                int number;
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture,
                                  out number) || number < 0 || number > 255)
                {
                    problem = "\"" + parts[i] + "\" is not a number from 0 to 255, and a "
                            + "colour is three of them - \"255,0,0\" is red.";
                    return null;
                }
                channels[i] = (byte)number;
            }

            return new Color(channels[0], channels[1], channels[2]);
        }

        /// <summary>
        /// The elements whose ids were TYPED, found in DOC by matching text,
        /// in the order typed - or null, every id that named nothing listed in
        /// `problem` (FRAGMENT-ISSUES 5b-441).
        ///
        /// NO ElementId IS BUILT FROM A NUMBER. Every id in DOC is walked once
        /// and its own ToString() - what Revit prints, and what Heron prints
        /// an id with - is compared with what was typed. The constructor that
        /// changed from int to long at Revit 2024 is never reached, and
        /// neither is IntegerValue, deprecated there; both ToString() and the
        /// collector are on every release 2020 to 2027.
        ///
        /// ONLY DOC - the document being read. An id carries no model of its
        /// own, so one copied from another model, a link's included, finds
        /// nothing here or an unrelated element sharing the number. The read
        /// that takes typed ids names each element's category, family and
        /// type, which is where the second case shows.
        ///
        /// ELEMENT TYPES TOO, in the one walk: an id an earlier answer printed
        /// may be a type's, and the walk stops as soon as every id is found.
        ///
        /// A UNIQUE ID (row 5b-2276) - the long "921d522a-...-00001944" the
        /// family form tools print - is found by Document.GetElement(string),
        /// which builds no ElementId either, and is on every release. A number
        /// and a unique id naming one element are refused, as an id typed twice.
        /// </summary>
        internal static object ElementsWithTypedIds(Document doc, List<string> typed,
                                                   out string problem)
        {
            problem = null;

            var at = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < typed.Count; i++) at[typed[i]] = i;

            var found = new ElementId[typed.Count];
            var left = typed.Count;

            // ROW 5b-2276: A UNIQUE ID IS LOOKED UP BY ITSELF - GetElement(string)
            // builds no ElementId, and the walk below is only for numbers.
            for (var i = 0; i < typed.Count; i++)
            {
                if (!HeronBindingNote.IsUniqueId(typed[i])) continue;
                Element byUnique = null;
                try { byUnique = doc.GetElement(typed[i]); }
                catch (Exception) { byUnique = null; }
                if (byUnique != null) found[i] = byUnique.Id;
                left--;
            }

            if (left > 0)
            {
                var everything = new LogicalOrFilter(new ElementIsElementTypeFilter(false),
                                                     new ElementIsElementTypeFilter(true));
                foreach (var id in new FilteredElementCollector(doc).WherePasses(everything)
                                                                    .ToElementIds())
                {
                    int slot;
                    if (!at.TryGetValue(id.ToString(), out slot) || found[slot] != null) continue;
                    found[slot] = id;
                    if (--left == 0) break;
                }
            }

            var missing = new List<string>();
            for (var i = 0; i < typed.Count; i++)
                if (found[i] == null) missing.Add(typed[i]);

            if (missing.Count > 0)
            {
                problem = HeronBindingNote.TypedIdsNotFound(missing, typed.Count, doc.Title);
                return null;
            }

            // A NUMBER AND A UNIQUE ID FOR ONE ELEMENT (row 5b-2276) - the text
            // check could not see it, so it is refused here, as one typed twice.
            var firstTyped = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 0; i < found.Length; i++)
            {
                var key = found[i].ToString();
                string earlier;
                if (firstTyped.TryGetValue(key, out earlier))
                {
                    problem = HeronBindingNote.TypedIdsSameElement(earlier, typed[i]);
                    return null;
                }
                firstTyped[key] = typed[i];
            }

            return new List<ElementId>(found);
        }

        /// <summary>
        /// An `ElementId`, resolved the way everything else here is: by NAMING
        /// the thing and taking its id.
        ///
        /// A CALLER DOES NOT KNOW AN ID AND SHOULD NOT HAVE TO. Revit shows a
        /// level called "Level 1" and a title block called "A1 metric"; the
        /// number underneath is bookkeeping that changes when the file is copied
        /// and appears in no dialog a modeller opens. So the caller types the
        /// name and this takes `.Id` off whatever came back.
        ///
        /// WHICH ALSO KEEPS THIS FILE CLEAR OF `new ElementId(int)` - the
        /// constructor that became `long` at Revit 2024 and has no version `#if`
        /// anywhere in this add-in (D-05). An id that is never CONSTRUCTED
        /// cannot break on the release where constructing one changed.
        ///
        /// THE NEED'S NAME DECIDES THE CLASS, the same rule and the same reason
        /// as OneElement. `levelId` and `sheetId` are both written `ElementId`
        /// in a contract and mean completely different searches; the declared
        /// type cannot tell them apart and the name can.
        ///
        /// AND A NAME THIS TABLE DOES NOT HOLD IS REFUSED, not resolved against
        /// every element in the model. `elementIds` and `linkedElementIds` mean
        /// *those ones there* - the same case OneElement refuses - and searching
        /// for them by text would turn a missing rule into a confident wrong
        /// answer. Refusing by default means the NEXT contract to declare an id
        /// is refused rather than guessed at.
        /// </summary>
        private static object OneIdNamed(Document doc, string need, string text,
                                         out string problem)
        {
            problem = null;
            var name = need ?? "";

            // "NO ELEMENT" IS A REAL ANSWER FOR AN ID, AND THERE WAS NO WAY TO
            // SAY IT. Four fragments declare cases that turn on
            // `ElementId.InvalidElementId` meaning DELIBERATELY NONE:
            // `cap-open-pipe-ends` (capTypeId - let Revit choose the cap),
            // `create-sheet` (titleblockTypeId - a sheet with no title block),
            // `export-model-to-nwc` (scopeViewId - the WHOLE model rather than
            // one view), and the same shape for setting only one of Phase or
            // Phase Filter. Every one of them was unreachable, because this
            // function tried to resolve the text to an existing named element
            // and `BindNeeds` forbids omitting the value. Found by review on
            // PR #138.
            //
            // BLANK COUNTS, AND ONLY BECAUSE AN OMISSION CANNOT REACH HERE.
            // `BindNeeds` reports a need nobody supplied as unbound and never
            // calls this, so blank text means the caller typed nothing on
            // purpose. `none` is spelled out for the same reason `selected` is:
            // the obvious word, not a syntax to learn.
            var said = (text ?? "").Trim();
            if (said.Length == 0
                || string.Equals(said, "none", StringComparison.OrdinalIgnoreCase)
                || string.Equals(said, "invalid", StringComparison.OrdinalIgnoreCase)
                || string.Equals(said, "InvalidElementId", StringComparison.OrdinalIgnoreCase))
            {
                return ElementId.InvalidElementId;
            }

            Type wanted = null;
            string kind = null;

            if (name == "levelId" || name == "baseLevelId" || name == "topLevelId")
            {
                wanted = typeof(Level); kind = "level";
            }
            else if (name == "phaseId")
            {
                wanted = typeof(Phase); kind = "phase";
            }
            else if (name == "phaseFilterId")
            {
                wanted = typeof(PhaseFilter); kind = "phase filter";
            }
            // A SHEET IS NAMED BY ITS NUMBER, NOT BY ITS TITLE. `OneOfClass`
            // matches `Element.Name`, and on a ViewSheet that is the TITLE -
            // "Ground Floor Services", often shared between sheets and often
            // just "Unnamed". The identifier a modeller says out loud is the
            // SheetNumber: this repository's own utterance is "put the door
            // schedule on sheet A101". Typing A101 found nothing and typing a
            // common title was refused as ambiguous, so sheet-placing fragments
            // were unreachable by the only name anybody uses.
            //
            // NUMBER FIRST, THEN TITLE, AND AMBIGUITY STILL REFUSED. The number
            // is unique in Revit by construction, so it can never be the
            // ambiguous half; falling back to the title keeps the old spelling
            // working for anyone whose sheets are titled uniquely.
            if (name == "sheetId")
            {
                var byNumber = new List<ViewSheet>();
                var byTitle = new List<ViewSheet>();
                foreach (ViewSheet sheet in new FilteredElementCollector(doc)
                             .OfClass(typeof(ViewSheet)).WhereElementIsNotElementType())
                {
                    if (sheet == null) continue;
                    if (string.Equals(sheet.SheetNumber, (text ?? "").Trim(),
                                      StringComparison.OrdinalIgnoreCase))
                        byNumber.Add(sheet);
                    else if (string.Equals(sheet.Name, (text ?? "").Trim(),
                                           StringComparison.OrdinalIgnoreCase))
                        byTitle.Add(sheet);
                }
                var hits = byNumber.Count > 0 ? byNumber : byTitle;
                if (hits.Count == 1) return hits[0].Id;
                if (hits.Count > 1)
                {
                    problem = "\"" + text + "\" is the TITLE of " + hits.Count + " sheets in "
                            + doc.Title + ", so it does not say which one. Use the sheet "
                            + "NUMBER - it is unique.";
                    return null;
                }
                problem = "No sheet numbered or titled \"" + text + "\" in " + doc.Title
                        + ". A sheet is normally named by its NUMBER, like \"A101\".";
                return null;
            }
            // `oldViewId` IS THE VIEW TAKEN OFF THE SHEETS - PLACE_VIEW_ON_SHEET
            // version 2 puts its `views` where this one sits (FRAGMENT-ISSUES
            // row 5b-540). `none`, above, is no view: the plain placing job.
            else if (name == "planViewId" || name == "scopeViewId"
                     || name == "targetViewId" || name == "templateId"
                     || name == "oldViewId")
            {
                wanted = typeof(View); kind = "view";
            }
            else if (name == "viewFamilyTypeId")
            {
                wanted = typeof(ViewFamilyType); kind = "view family type";
            }
            else if (name == "revisionId" || name == "revisionIds")
            {
                return OneRevision(doc, text, out problem);
            }
            else if (name == "textTypeId")
            {
                wanted = typeof(TextNoteType); kind = "text type";
            }
            else if (name == "titleblockTypeId" || name == "tagTypeId"
                     || name == "tagTypeHintId" || name == "capTypeId")
            {
                wanted = typeof(FamilySymbol); kind = "family type";
            }
            else if (name == "newTypeId" || name == "insulationTypeId")
            {
                wanted = typeof(ElementType); kind = "element type";
            }

            if (wanted != null)
            {
                // A VIEW HAS ITS OWN LOOKUP, AND THE GENERIC ONE CANNOT REACH
                // HALF THE VIEWS IN ANY REAL MODEL. Every level normally carries
                // a floor plan AND a ceiling plan under the SAME name, so
                // OneOfClass finds two, cannot tell them apart, and dead-ends on
                // "Rename one." - which is advice nobody should take about their
                // own model to satisfy a tool.
                //
                // OneView already reads the "FloorPlan: L2" spelling and lists
                // the choices when it still cannot decide. These four needs were
                // simply never sent to it, because they are declared ElementId
                // and the View branch is keyed on the declared type.
                //
                // MEASURED 2026-09-17 on Snowdon Towers Sample HVAC: all eleven
                // plan names are duplicated, so `place-rooms` could not be run
                // at all - every level it was pointed at refused.
                if (wanted == typeof(View))
                {
                    var view = OneView(doc, text, out problem) as Element;
                    return view == null ? null : view.Id;
                }

                var found = OneOfClass(doc, wanted, kind, text, out problem) as Element;
                return found == null ? null : found.Id;
            }

            // A CATEGORY IS NOT AN ELEMENT and has its own lookup, which already
            // handles both the Visibility/Graphics spelling and the API one.
            if (name == "categoryId" || name == "categoryIds")
            {
                var single = OneCategory(doc, text);
                if (single != null) return single.Id;
                problem = "No category called \"" + text + "\" in " + doc.Title + ".";
                return null;
            }

            problem = "'" + need + "' is an id, and Heron resolves one by NAMING the thing "
                    + "it belongs to - a level, a sheet, a view, a type. There is no rule "
                    + "for this name yet, so it refuses rather than searching every element "
                    + "in " + doc.Title + " and binding whatever happened to match \""
                    + text + "\". If it means one particular element, SELECT IT IN REVIT "
                    + "and the contract should ask for the element rather than its id.";
            return null;
        }

        /// <summary>
        /// One revision, by any of the words a modeller has for it, or null and
        /// why - row 5b-2615. It was looked up by Revision.Name alone, which is
        /// "Seq. 4 - For issue": the description, the number and the date were
        /// each refused.
        ///
        /// THE FULL NAME, LETTER FOR LETTER, IS STILL ASKED FIRST, so what
        /// bound before binds as it did whatever another revision is called.
        /// The words are HeronNearNames.RevisionsSaid's.
        /// </summary>
        private static ElementId OneRevision(Document doc, string text, out string problem)
        {
            problem = null;
            var exact = ElementsNamed(doc, typeof(Revision), text);
            if (exact.Count == 1) return exact[0].Id;

            var ids = new List<ElementId>();
            var rows = new List<HeronNearNames.RevisionRow>();
            foreach (var id in Revision.GetAllRevisionIds(doc))
            {
                var revision = doc.GetElement(id) as Revision;
                if (revision == null) continue;
                var row = new HeronNearNames.RevisionRow
                {
                    Sequence = revision.SequenceNumber,
                    Name = revision.Name,
                    Description = revision.Description,
                    Date = revision.RevisionDate,
                    Id = id.ToString()
                };
                // It throws under Per Sheet numbering, where one has no number of its own.
                try { row.Printed = revision.RevisionNumber; } catch { row.Printed = null; }
                ids.Add(id);
                rows.Add(row);
            }

            var hits = HeronNearNames.RevisionsSaid(text, rows);
            if (hits.Count == 1) return ids[hits[0]];

            if (hits.Count == 0)
            {
                problem = "No revision called \"" + text + "\" in " + doc.Title + ". Say its sequence, like "
                        + "\"Seq. 4\", its description, its date or its full name."
                        + HeronNearNames.There(text, rows.Select(row => row.Label));
                return null;
            }

            problem = "\"" + text + "\" is " + hits.Count + " revisions in " + doc.Title + ": "
                    + string.Join("; ", hits.Select(hit => rows[hit].Label).ToArray())
                    + ". Say its sequence, like \"Seq. " + rows[hits[0]].Sequence + "\".";
            return null;
        }

        /// <summary>
        /// Does this need-name mean a TYPE to build with, rather than one
        /// particular element in the model?
        ///
        /// Both are declared `Element`, so the name is all there is to go on -
        /// see OneElement for why that is a refusal rather than a lookup.
        /// </summary>
        private static bool IsTypeNeedName(string need)
        {
            return (need ?? "").EndsWith("Type", StringComparison.Ordinal);
        }

        /// <summary>One level, by name, on the same rule as a view.</summary>
        private static object OneLevel(Document doc, string text, out string problem)
        {
            problem = null;
            var found = new List<Level>();
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(Level)))
            {
                var candidate = element as Level;
                if (candidate == null) continue;
                string readable;
                try { readable = candidate.Name; } catch { continue; }
                if (string.Equals(readable, text, StringComparison.Ordinal))
                    found.Add(candidate);
            }

            if (found.Count == 1) return found[0];
            if (found.Count == 0)
            {
                problem = "No level called \"" + text + "\" in " + doc.Title
                        + ". The name has to match the Project Browser exactly."
                        + HeronNearNames.There(text, NamesOf(doc, typeof(Level)));
                return null;
            }
            problem = found.Count + " levels in " + doc.Title + " are called \"" + text
                    + "\". A level name has to be unique to be usable as one.";
            return null;
        }

        /// <summary>
        /// The words a modeller types for a category that Revit's own list
        /// does not hold, each to the enum value it means.
        ///
        /// `doc.Settings.Categories` is what Visibility/Graphics shows, and
        /// a connector is not a row there: "Connector Elements" and
        /// "Connectors" were both refused "is not a category Revit knows" on
        /// 2026-10-22 (Revit 2020, a floor-drain family) while the API name
        /// OST_ConnectorElem bound, and no "OST_" guess spells that from
        /// either word (FRAGMENT-ISSUES 5b-1321). This table is asked AFTER
        /// the shown name and BEFORE the guess: a name Revit lists wins, so
        /// nothing that bound before binds differently, and a known word
        /// comes before a guess.
        ///
        /// ONE MEASURED REFUSAL AT A TIME. A name typed here from memory is
        /// a guess about what a modeller says and about what the enum holds
        /// (D-52); each row names the run that refused the word.
        /// </summary>
        private static readonly Dictionary<string, BuiltInCategory> CategoryAliases =
            new Dictionary<string, BuiltInCategory>(StringComparer.OrdinalIgnoreCase)
            {
                // 2026-10-22, Revit 2020, session 78736, row 5b-1321.
                { "Connector Elements", BuiltInCategory.OST_ConnectorElem },
                { "Connectors", BuiltInCategory.OST_ConnectorElem },
                { "Connector", BuiltInCategory.OST_ConnectorElem },
            };

        /// <summary>
        /// One category name to its BuiltInCategory, WITHOUT touching ElementId.
        ///
        /// The obvious route - read the Category's Id and cast it - crosses the
        /// 32-to-64-bit ElementId change at Revit 2024, and nothing in this
        /// add-in carries a version #if today. Matching the enum by name, then
        /// by the display name Revit gives it, reaches the same answer and
        /// compiles identically on all eight releases.
        ///
        /// THE NAME REVIT SHOWS IS ASKED BEFORE THE API NAME IS GUESSED FROM
        /// IT (FRAGMENT-ISSUES 5b-444). "OST_" + "Railings" parses - to
        /// OST_Railings, -2000175 - while the category Visibility/Graphics
        /// shows as Railings is OST_StairsRailing, -2000126. The guess came
        /// first, so FILTER_ELEMENTS_BY_CATEGORY and SELECT_IN_REGION answered
        /// 0 for two railings SELECT_BY_CATEGORY_NAME found.
        /// </summary>
        /// <summary>
        /// OneBuiltInCategory for the add-in's own operations - the select tool
        /// asks it for a word its duct-and-pipe table does not hold
        /// (FRAGMENT-ISSUES 5b-1470 (b)), so "walls" reaches what the fragments'
        /// binder already reaches. One resolver, not a second copy of it.
        /// </summary>
        internal static bool CategoryByShownName(Document doc, string text, out BuiltInCategory found)
        {
            return OneBuiltInCategory(doc, text, out found);
        }

        private static bool OneBuiltInCategory(Document doc, string text, out BuiltInCategory found)
        {
            found = BuiltInCategory.INVALID;
            var trimmed = (text ?? "").Trim();
            if (trimmed.Length == 0) return false;

            // The API name exactly as typed - OST_DuctCurves.
            // DEFINED, NOT ONLY PARSED: Enum.Parse also takes a bare number, and
            // several names with commas, which it ORs into a value that is no
            // category - "OST_Walls, OST_Doors" then found nothing and read as
            // "there are none".
            try
            {
                found = (BuiltInCategory)Enum.Parse(typeof(BuiltInCategory), trimmed, true);
                if (Enum.IsDefined(typeof(BuiltInCategory), found)) return true;
            }
            catch { }

            // What a modeller actually types - "Ducts", "Mechanical Equipment",
            // "Railings". MATCHED BY ID, NOT BY NAME: the value taken is the one
            // whose number IS the id of the category the name found, which is
            // what SELECT_BY_CATEGORY_NAME collects with OfCategoryId. Asking
            // each value for its own category's name could stop at another
            // value answering to the same words. The id is read as TEXT -
            // ElementId.ToString(), "the value of the id" from 2020 to 2027 -
            // as typed ids are, so no ElementId is built here (5b-441). The
            // current culture is asked first: a category id is negative, and a
            // culture's minus sign is not always '-'.
            var named = OneCategory(doc, trimmed);
            var idText = named == null ? null : named.Id.ToString();
            long number;
            if (idText != null
                && (long.TryParse(idText, NumberStyles.Integer, CultureInfo.CurrentCulture, out number)
                    || long.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out number)))
            {
                foreach (BuiltInCategory candidate in Enum.GetValues(typeof(BuiltInCategory)))
                {
                    if (Convert.ToInt64(candidate, CultureInfo.InvariantCulture) == number)
                    {
                        found = candidate;
                        return true;
                    }
                }
            }

            // Then a word Revit's own list does not hold - "Connector Elements"
            // (row 5b-1321). After the shown name, before the guess.
            if (CategoryAliases.TryGetValue(trimmed, out found)) return true;
            found = BuiltInCategory.INVALID;

            // Last, the API name without its prefix - DuctCurves.
            try
            {
                found = (BuiltInCategory)Enum.Parse(typeof(BuiltInCategory), "OST_" + trimmed, true);
                if (Enum.IsDefined(typeof(BuiltInCategory), found)) return true;
            }
            catch { }
            found = BuiltInCategory.INVALID;
            return false;
        }

        /// <summary>One category object, by the name Revit shows.</summary>
        private static Category OneCategory(Document doc, string text)
        {
            var trimmed = (text ?? "").Trim();
            foreach (Category category in doc.Settings.Categories)
            {
                if (category == null) continue;
                string readable;
                try { readable = category.Name; } catch { continue; }
                if (string.Equals(readable, trimmed, StringComparison.OrdinalIgnoreCase))
                    return category;
            }
            return null;
        }

        /// <summary>
        /// One category OR SUB-CATEGORY object, for a need declared `Category`
        /// or `IList&lt;Category&gt;` - what Visibility/Graphics switches and
        /// overrides, where "Interior Fill" under Rooms is a row of its own.
        ///
        /// `doc.Settings.Categories` holds the top-level categories only, so
        /// OneCategory never saw a sub-category: "Rooms: Interior Fill" and
        /// "Interior Fill" were both refused "No category called ..." on the
        /// futuristic house, 2026-10-13 (FRAGMENT-ISSUES 5b-448).
        ///
        /// THE ORDER KEEPS EVERY NAME THAT WORKED BEFORE: a top-level category
        /// is matched first, exactly as OneCategory does. Only a name that was
        /// refused before can reach a sub-category -
        ///
        ///   "Parent: Sub"   the sub-category of that category, by name. The
        ///                   form to use, because sub-category names repeat.
        ///   "Sub"           a sub-category, ONLY when one category has a
        ///                   sub-category of that name. "Interior Fill" is
        ///                   under Rooms AND Areas, so it is refused, naming
        ///                   both and the spelling that would decide it.
        ///
        /// ONLY FOR A NEED WHOSE CARD SAYS `subcategories: true`, and today
        /// that is SET_CATEGORY_VISIBILITY alone. MEASURED 2026-10-13 on Revit
        /// 2020.2 (Project1, a plan, rolled back): View.SetCategoryOverrides on
        /// "Rooms: Interior Fill" and "Walls: Common Edges" threw nothing,
        /// IsCategoryOverridable said true, and GetCategoryOverrides read back
        /// NOTHING - while Doors and Walls read back the colour and weight set.
        /// SET_CATEGORY_GRAPHICS and SET_CATEGORY_SOLID_FILL counted the call
        /// until their version 2, so handed a sub-category they would have
        /// answered "overridden 1" for an override that is not there; version
        /// 2 reads each category back and would refuse it in words, and the
        /// name is still refused here until a release is measured keeping
        /// one (NEEDS-CHECKING DV4). The
        /// same holds for selecting types or binding a parameter: a
        /// sub-category reaches them only when a card has decided it means
        /// something there (FRAGMENT-ISSUES 5b-453).
        /// </summary>
        private static Category OneCategoryOrSub(Document doc, string text, out string problem)
        {
            problem = null;
            var trimmed = (text ?? "").Trim();

            var top = OneCategory(doc, trimmed);
            if (top != null) return top;

            int colon = trimmed.IndexOf(':');
            if (colon > 0)
            {
                var parentName = trimmed.Substring(0, colon).Trim();
                var subName = trimmed.Substring(colon + 1).Trim();
                var parent = OneCategory(doc, parentName);
                if (parent == null)
                {
                    problem = "No category called \"" + parentName + "\" in " + doc.Title
                            + ", so \"" + trimmed + "\" names no sub-category. Type what the "
                            + "Visibility/Graphics list shows - \"Rooms: Interior Fill\".";
                    return null;
                }

                var hasNames = new List<string>();
                foreach (Category sub in parent.SubCategories)
                {
                    if (sub == null) continue;
                    string readable;
                    try { readable = sub.Name; } catch { continue; }
                    if (string.Equals(readable, subName, StringComparison.OrdinalIgnoreCase))
                        return sub;
                    hasNames.Add(readable);
                }
                hasNames.Sort(StringComparer.OrdinalIgnoreCase);
                problem = "\"" + parent.Name + "\" has no sub-category called \"" + subName
                        + "\" in " + doc.Title + ". "
                        + (hasNames.Count == 0
                            ? "It has no sub-categories at all."
                            : "Its sub-categories are " + string.Join(", ", hasNames) + ".");
                return null;
            }

            Category found = null;
            var owners = new List<string>();
            foreach (Category parent in doc.Settings.Categories)
            {
                if (parent == null) continue;
                CategoryNameMap subs;
                try { subs = parent.SubCategories; } catch { continue; }
                if (subs == null) continue;
                foreach (Category sub in subs)
                {
                    if (sub == null) continue;
                    string readable;
                    try { readable = sub.Name; } catch { continue; }
                    if (!string.Equals(readable, trimmed, StringComparison.OrdinalIgnoreCase))
                        continue;
                    found = sub;
                    owners.Add(parent.Name);
                    break;
                }
            }

            if (owners.Count == 1) return found;
            if (owners.Count > 1)
            {
                owners.Sort(StringComparer.OrdinalIgnoreCase);
                var named = owners.Count <= 8
                    ? string.Join(", ", owners)
                    : string.Join(", ", owners.GetRange(0, 8)) + " and " + (owners.Count - 8)
                      + " more";
                problem = "\"" + trimmed + "\" is a sub-category of " + owners.Count
                        + " categories in " + doc.Title + " - " + named + ". Say which, as \""
                        + owners[0] + ": " + trimmed + "\".";
                return null;
            }

            problem = "No category called \"" + trimmed + "\" in " + doc.Title + ".";
            return null;
        }

        /// <summary>
        /// A SET OF ELEMENTS, NAMED BY CATEGORY - the second set, and in this
        /// library it is only ever the second set.
        ///
        /// ALL THREE CUSTOMERS WERE READ BEFORE THIS WAS WRITTEN, and all three
        /// are the same shape: a first set that arrives down the chain and a
        /// second the caller names. `check-room-mep-completeness` takes
        /// `elements` (the rooms) and `devices`; `connect-air-terminals` takes
        /// `elements` (the terminals) and `ducts`; `propose-mep-openings` takes
        /// `elements` (the services) and `hosts`. Every one of the three says so
        /// in its own contract comment - "handing them in keeps the question of
        /// which model they come from with whoever knows the answer" - and
        /// `propose-mep-openings` names the precedent outright: the same shape
        /// FIND_CLASHES uses for its second set.
        ///
        /// SO IT IS A CATEGORY NAME, WHICH IS HOW THE FIRST SET IS FOUND.
        /// `select-by-category-name` is step one of the setup chain everything
        /// here is proved with; it matches `doc.Settings.Categories` by name and
        /// collects what is not a type. This does the same lookup - `OneCategory`,
        /// already used by the `Category` branches - so the two sets are named
        /// the same way and a reader has one rule to hold rather than two.
        ///
        /// SEVERAL CATEGORIES, COMMA SEPARATED, because a second set is often
        /// more than one - "Ducts, Duct Fittings" - and every other list here is
        /// already comma separated. An element named twice is counted once: two
        /// overlapping category names are a typing slip, not an instruction to
        /// hand the same wall over twice.
        ///
        /// THE WHOLE MODEL, NOT A VIEW, AND THAT HAS TO BE SAID OUT LOUD. There
        /// is no view in scope here - this method is handed the document and the
        /// selection and nothing else - so "Walls" means every wall in the file.
        /// For a second set that is usually what is wanted, and the read-back
        /// prints the count beside the name so an unexpectedly large one is
        /// visible before anybody reads the result.
        ///
        /// A NAME THAT IS NOT A CATEGORY IS REFUSED; A CATEGORY THAT IS EMPTY IS
        /// NOT. Those are different events. "Duct" is a mistyped "Ducts" and
        /// nothing downstream can recover from it, so it stops here. "Ducts" in
        /// a model with no ducts is a real and useful answer - it is half of
        /// every negative case this second set has - so it contributes nothing
        /// and says nothing.
        ///
        /// AND `selected` IS REFUSED HERE, WHERE A LIST OF IDS ACCEPTS IT.
        /// Narrower on purpose, the same way `View3D` is narrower than `View`.
        /// The first set of all three of these fragments arrives from the
        /// selection, so the word would hand the identical elements to both
        /// roles - which is exactly the arrangement `generate-jobs.py` already
        /// marks as unarrangeable for `unjoin-geometry` and `switch-join-order`,
        /// and it produces a confident answer that means nothing at all.
        /// </summary>
        private static object ManyByCategory(Document doc, string need, string text,
                                             out string problem)
        {
            problem = null;

            if (IsSelectionWord(text))
            {
                problem = "\"" + (text ?? "").Trim() + "\" cannot fill '" + need + "'. This "
                        + "is the SECOND set, and the first one is what is selected in Revit "
                        + "- so the word would hand the same elements to both, and the answer "
                        + "would mean nothing. Name a category instead - \"Ducts\", or "
                        + "\"Ducts, Duct Fittings\" for more than one.";
                return null;
            }

            var named = Parts(text, out problem);
            if (named == null) return null;
            var elements = new List<Element>();
            var already = new HashSet<ElementId>();

            foreach (var part in named)
            {
                var category = OneCategory(doc, part);
                if (category == null)
                {
                    problem = "No category called \"" + part + "\" in " + doc.Title
                            + ". '" + need + "' is a set of elements named by CATEGORY - "
                            + "type what the Visibility/Graphics list shows, and separate "
                            + "several with commas.";
                    return null;
                }

                // A COLLECTOR THAT FAULTS IS REFUSED, NOT READ AS AN EMPTY
                // CATEGORY (row 5b-1865). This was `catch { }`: a category that
                // faulted at once added nothing, and one that faulted part way
                // kept what it had read - and the fragment then answered as if
                // the model had no such elements, or fewer, which the comment
                // below calls a real answer. A fault is not one, so it stops
                // here as a name that is not a category does, and says so.
                try
                {
                    foreach (var element in new FilteredElementCollector(doc)
                                 .WhereElementIsNotElementType()
                                 .OfCategoryId(category.Id))
                    {
                        if (element == null) continue;
                        if (already.Add(element.Id)) elements.Add(element);
                    }
                }
                catch
                {
                    problem = "Heron could not read every element of \"" + part + "\" in "
                            + doc.Title + " for '" + need + "' - Revit stopped the read part "
                            + "way. Nothing was run, because a set read part way would answer "
                            + "as if the model had fewer of them, or none.";
                    return null;
                }
            }

            // AN EMPTY SECOND SET IS A VALUE, NOT A MISSING ONE - the same rule
            // the id list already applies, and for a stronger reason here. "No
            // ducts to tap into" and "no devices to look for" are the negative
            // case these three fragments are proved with, and refusing it would
            // put that case out of reach. A BLANK cannot be an omission: a need
            // nobody supplied is reported unbound by `BindNeeds` and never
            // reaches this method, so blank text means the caller typed nothing
            // on purpose.
            //
            // TEXT THAT IS NOT BLANK AND NAMES NOTHING IS STILL REFUSED -
            // ",,," is a typing slip rather than a decision, and it must not
            // read as the deliberate empty set above.
            if (named.Count == 0 && !string.IsNullOrWhiteSpace(text))
            {
                problem = "Nothing was named for '" + need + "'. Name a category - "
                        + "\"Ducts\" - and separate several with commas.";
                return null;
            }
            return elements;
        }

        /// <summary>
        /// AN ELECTRICAL PANEL, BY ITS OWN PANEL NAME.
        ///
        /// ONE NEED IN THE LIBRARY - `create-mep-system`'s `panel`, which was
        /// `create-electrical-circuit`'s until it was merged in on 2026-11-01 - and
        /// the class is keyed on the need's NAME for the same reason `OneIdNamed`
        /// keys on it: a `FamilyInstance` is an INSTANCE, and `Element.Name` on
        /// an instance returns its TYPE's name. Resolving a panel that way would
        /// match every panel of that type in the building and bind whichever came
        /// back first, which is the confident wrong answer `OneElement` exists to
        /// refuse.
        ///
        /// A PANEL IS THE EXCEPTION, THE SAME WAY A ROOM IS. `SpatialElement` is
        /// accepted above because a Room's Name is its own Name PARAMETER -
        /// "Office 101", typed by whoever laid it out. A panel's Panel Name is
        /// the same kind of thing: "LP-1", typed by whoever laid out the
        /// distribution, unique on the panel schedule by construction, and the
        /// name the fragment itself reads back on the way out as `PanelName`.
        ///
        /// SEARCHED BY THE PARAMETER, NOT BY THE CATEGORY. Every instance
        /// carrying a non-blank Panel Name is a candidate, whatever category it
        /// was modelled in - a panel family put in Electrical Fixtures rather
        /// than Electrical Equipment is somebody else's problem, not a reason
        /// this cannot find it.
        ///
        /// BLANK MEANS DELIBERATELY NONE, and the contract says so in its own
        /// words: "optional - empty leaves the circuit unassigned". The fragment
        /// then reports the circuit as unassigned out loud. Same spelling as
        /// `OneIdNamed`'s, and reachable for the same reason - an omission is
        /// reported unbound and never gets here.
        /// </summary>
        private static object OnePanelNamed(Document doc, string need, string text,
                                            out string problem)
        {
            problem = null;

            if (need != "panel")
            {
                problem = "'" + need + "' is one particular family instance, and there is no "
                        + "rule for that name yet. The one instance Heron can name is an "
                        + "electrical PANEL, by its Panel Name - because that is a name the "
                        + "instance carries itself. Everything else written FamilyInstance "
                        + "has only its TYPE's name, which would match every one of them.";
                return null;
            }

            var said = (text ?? "").Trim();
            if (said.Length == 0
                || string.Equals(said, "none", StringComparison.OrdinalIgnoreCase))
            {
                // The circuit is created and left unassigned, which the fragment
                // reports in its own findings. A real state Revit allows.
                return null;
            }

            var found = new List<FamilyInstance>();
            var known = new List<string>();

            foreach (FamilyInstance instance in new FilteredElementCollector(doc)
                         .OfClass(typeof(FamilyInstance)).WhereElementIsNotElementType())
            {
                if (instance == null) continue;

                string carries = null;
                try
                {
                    var parameter = instance.get_Parameter(BuiltInParameter.RBS_ELEC_PANEL_NAME);
                    if (parameter != null) carries = parameter.AsString();
                }
                catch { continue; }

                if (string.IsNullOrEmpty(carries)) continue;
                if (!known.Contains(carries)) known.Add(carries);
                if (string.Equals(carries, said, StringComparison.OrdinalIgnoreCase))
                    found.Add(instance);
            }

            if (found.Count == 1) return found[0];

            if (found.Count == 0)
            {
                known.Sort(StringComparer.OrdinalIgnoreCase);
                problem = "No panel called \"" + said + "\" in " + doc.Title + ". A panel is "
                        + "named by its PANEL NAME - the one on the panel schedule, not the "
                        + "family type"
                        + (known.Count == 0
                              ? ". Nothing in this model carries a Panel Name at all."
                              : ". This model has: " + string.Join(", ", known.ToArray()) + ".")
                        + " Leave it blank to create the circuit unassigned.";
                return null;
            }

            problem = found.Count + " panels in " + doc.Title + " carry the Panel Name \""
                    + said + "\", so it does not say which one is meant. A panel name is "
                    + "meant to be unique - two the same is a fault in the model rather "
                    + "than in what was typed.";
            return null;
        }

        /// <summary>
        /// Whether a typed number is one. double.TryParse takes "NaN" whatever
        /// NumberStyles says, and every comparison with NaN is false - so a
        /// clearance or a tolerance of NaN reported a clean check. The point,
        /// `number` and `length` branches ask the same (5b row 3).
        /// </summary>
        private static bool IsReal(double number)
        {
            return !double.IsNaN(number) && !double.IsInfinity(number);
        }

        private static string NotReal(string typed)
        {
            return "\"" + typed + "\" is not a real number. A value like that usually arrives "
                 + "from a calculation that did not work out. Type digits only - 250 or 250.5.";
        }

        /// <summary>
        /// A list value, split on commas - or null, with the reason in PROBLEM.
        ///
        /// An empty entry is dropped rather than passed on: "Ducts,,Pipes" is a
        /// typing slip, and a blank name resolves to nothing useful in every
        /// branch below.
        ///
        /// AN ITEM IN DOUBLE QUOTES KEEPS ITS COMMAS (FRAGMENT-ISSUES row
        /// 5b-1364): "Smith, John", Level 2 is two names. Until then every
        /// comma split, so a name holding one could not be given at all. An
        /// unquoted list splits exactly as before; a quote opened and never
        /// closed, or text after a closing quote, is refused rather than
        /// guessed at. The rule is HeronBindingNote.ListParts, kept there so it
        /// is proved without Revit.
        /// </summary>
        private static List<string> Parts(string text, out string problem)
        {
            return HeronBindingNote.ListParts(text, out problem);
        }

        /// <summary>
        /// Turn one caller-supplied string into the type the contract declares.
        ///
        /// TEXT IS ALL THAT CROSSES THE WIRE, deliberately. The client has no
        /// Document and cannot resolve a view name, so resolution belongs where
        /// the model is. It also means the client never has to know which Revit
        /// release it is talking to.
        ///
        /// WHAT IS DELIBERATELY NOT HERE, and why - because an absent type
        /// looks identical to an overlooked one:
        ///
        ///   IList&lt;Reference&gt;   A Reference is a FACE: a particular solid, on a
        ///                  particular element, seen in a particular view,
        ///                  produced by a mouse coming to rest on geometry.
        ///                  There is no text that names one - not a name, not a
        ///                  number, not a coordinate - so this is not a rule
        ///                  waiting to be written. THE KEYBOARD CANNOT SAY IT.
        ///                  `place-family-on-face` needs Revit's own picking,
        ///                  which is a different mechanism from anything here.
        ///                  D-72.
        ///
        /// It is refused BY NAME below, saying so.
        ///
        /// AND SOME THAT USED TO BE ON THIS LIST, left here because a list that
        /// only ever gets shorter is how a claim disappears unnoticed:
        ///
        ///   IDictionary    of names to numbers or to text, written
        ///                  "Walls=150; Doors=50" - see NamedValues.
        ///
        ///   XYZ            WAS here, until the unit was settled: a point is
        ///                  three numbers in MILLIMETRES. See OnePoint. PAIRS of
        ///                  points joined it on 2026-09-14 - see PointPairs, and
        ///                  the pipe that separates them.
        ///
        ///   ElementId      its constructor changed from int to long at Revit
        ///                  2024. Resolved by NAMING the thing it belongs to and
        ///                  taking `.Id`, so the constructor is never reached;
        ///                  and a LIST of them also takes the word `selected`.
        ///                  `elementIds` alone also takes ids typed as digits,
        ///                  on a READ only, matched as text - see
        ///                  ElementsWithTypedIds (5b-441).
        ///
        ///   OverrideGraphicSettings, ForgeTypeId, ParameterValue
        ///                  objects with no name to look up, so each is BUILT
        ///                  from what was typed. Added 2026-09-14 at the owner's
        ///                  request - see OneOverride, OneSpecTypeId and
        ///                  OneParameterValue. D-72.
        ///
        /// AND ONE THAT IS HALF HERE. `Element` resolves to an element TYPE by
        /// name and refuses a specific INSTANCE, because an instance has no name
        /// of its own - see OneElement. That boundary is a refusal rather than a
        /// gap: "which duct" is a question a text value cannot answer, and the
        /// mechanism that can answer it is the selection, not this method.
        ///
        /// Returns null with `problem` set. Every message says what to type
        /// instead, because every one of these is fixable at the keyboard.
        /// </summary>
        private static object FromRequest(string text, string type, string need,
                                          Document doc, IList<ElementId> selected,
                                          bool reading, out string problem,
                                          bool takesSubcategories = false,
                                          string pickedElsewhere = null)
        {
            problem = null;
            var wanted = (type ?? "").Replace(" ", "");

            if (wanted == "string" || wanted == "String") return text;

            if (wanted == "int" || wanted == "Int32")
            {
                int whole;
                if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture,
                                 out whole))
                    return whole;
                problem = "\"" + text + "\" is not a whole number, and this value is declared "
                        + "as one. Type digits only - 250, not 250mm.";
                return null;
            }

            if (wanted == "double" || wanted == "Double")
            {
                double number;
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture,
                                    out number))
                {
                    if (IsReal(number)) return number;
                    problem = NotReal(text);
                    return null;
                }
                problem = "\"" + text + "\" is not a number, and this value is declared as "
                        + "one. Type digits only - 250 or 250.5, not 250mm.";
                return null;
            }

            if (wanted == "bool" || wanted == "Boolean")
            {
                bool flag;
                if (bool.TryParse(text, out flag)) return flag;
                problem = "\"" + text + "\" is not true or false, and this value is declared "
                        + "as one.";
                return null;
            }

            if (wanted == "View") return OneView(doc, text, out problem);
            if (wanted == "Level") return OneLevel(doc, text, out problem);
            if (wanted == "Element")
                return OneElement(doc, need, text, selected, pickedElsewhere, out problem);

            // A POINT, IN MILLIMETRES. See OnePoint for why that unit and
            // why a direction needs no separate rule.
            if (wanted == "XYZ") return OnePoint(text, out problem);
            if (wanted == "IList<XYZ>" || wanted == "List<XYZ>"
                || wanted == "ICollection<XYZ>" || wanted == "IEnumerable<XYZ>")
                return ManyPoints(text, out problem);

            // PAIRS OF POINTS - one need in the whole library (`create-line`'s
            // `pointPairs`) and, until 2026-09-14, the only need that could not
            // be typed at all. A pipe between pairs; see PointPairs for why a
            // third separator was held back until a fragment actually wanted it.
            if (wanted == "IList<IList<XYZ>>" || wanted == "List<IList<XYZ>>"
                || wanted == "IList<List<XYZ>>" || wanted == "List<List<XYZ>>"
                || wanted == "ICollection<IList<XYZ>>" || wanted == "IEnumerable<IList<XYZ>>")
                return PointPairs(text, out problem);

            // A LINE, AND A LIST OF CURVES - the pair parser above, one layer
            // on. Both were refused while the thing that reads them sat here
            // already: `PointPairs`' own message calls two points "a line", and
            // a `Line` need was told there was no way to write it. `rotate-
            // elements-about-axis` wants an axis and `place-line-based-family`
            // wants the curves to lay a family along, and neither had ever run.
            //
            // THE DIMENSION FRAGMENTS DO NOT COME BACK WITH THIS, and saying so
            // here is the point of the sentence. `create-linear-dimension`
            // declares a `Line` AND an `IList<Reference>`; the second is a FACE
            // and D-72 settled that a keyboard cannot say one. It stays blocked,
            // and this rule must not be sold as having freed it.
            if (wanted == "Line") return OneLine(doc, text, out problem);
            if (wanted == "IList<Curve>" || wanted == "List<Curve>"
                || wanted == "ICollection<Curve>" || wanted == "IEnumerable<Curve>")
                return ManyLines(doc, text, out problem);

            // A TABLE BY NAME - the two request-sourced dictionaries in the
            // library, and the reason both fragments that own one had never run
            // a line. See NamedValues for the shape and for why the key is kept
            // exactly as typed while an override's key is not.
            if (wanted == "IDictionary<string,double>" || wanted == "Dictionary<string,double>"
                || wanted == "IDictionary<String,Double>")
                return NamedValues(text, true, need, out problem);
            if (wanted == "IDictionary<string,string>" || wanted == "Dictionary<string,string>"
                || wanted == "IDictionary<String,String>")
                return NamedValues(text, false, need, out problem);

            // THE NARROWED ONES. Each row is a deliberate act of declaring a
            // type receivable, and the list is short because it is exactly the
            // set some contract actually asks for - not everything that could
            // in principle be looked up by name.
            //
            // WHY typeof(...) AND NOT A STRING. These are compiled on all eight
            // releases, so a class that does not exist on one of them is a build
            // failure here rather than a refusal in front of a model. A
            // reflection lookup by name would compile everywhere and fail
            // nowhere until it mattered.
            //
            // THREE OF THEM ARE DELIBERATELY A BASE CLASS, because the fragment
            // asking is deliberately polymorphic and narrowing further would
            // break it:
            //
            //   HostObjAttributes  CREATE_FROM_ROOM_BOUNDARIES branches on
            //                      `hostType is CeilingType` / `is FloorType`
            //   MEPCurveType       CREATE_MEP_RUNS builds duct, pipe, cable tray,
            //                      conduit or flex from the same value
            //   FilterElement      APPLY_VIEW_FILTER says it in its own comment:
            //                      a rule filter and a selection filter share a
            //                      base class and a view does not care which
            //
            // Narrower than Element is the point; narrower than the fragment can
            // use is a regression dressed as precision.
            if (wanted == "WallType")
                return OneOfClass(doc, typeof(WallType), "wall type", text, out problem);
            // A CURTAIN SYSTEM'S TYPE, 2026-12-03 (WN-67, issue #1012):
            // REPORT_CURTAIN_WALL_TYPE version 3 reads one. It is not a wall
            // type - CurtainSystemType derives from HostObjAttributes, beside
            // WallType - so a curtain system's name was refused under
            // "wall type" with no way to ask for it.
            if (wanted == "CurtainSystemType")
                return OneOfClass(doc, typeof(CurtainSystemType), "curtain system type", text, out problem);
            if (wanted == "FloorType")
                return OneOfClass(doc, typeof(FloorType), "floor type", text, out problem);
            if (wanted == "CeilingType")
                return OneOfClass(doc, typeof(CeilingType), "ceiling type", text, out problem);
            // THE FOURTH SIBLING, AND IT WAS THE MEP CASE ALL OVER AGAIN.
            // `RoofType` derives from `HostObjAttributes`, which this method has
            // accepted since 2026-09-09, so the LOOKUP has always worked - only
            // the string comparison above stood in the way, exactly as it did
            // for `DuctType` and `PipeType` under `MEPCurveType`. `create-roof`
            // declares `RoofType`, fell through to the catch-all, and had never
            // run a line.
            //
            // AND THE CONTRACT MUST NOT BE WIDENED TO SAY `HostObjAttributes`
            // INSTEAD. The declared type becomes the generated variable's
            // STATIC type - `HostObjAttributes roofType = ...` - and
            // `NewFootPrintRoof` takes a `RoofType`, so that edit trades a
            // refusal for a build failure on all eight releases. The resolver
            // row is the missing half; the contract is already right.
            if (wanted == "RoofType")
                return OneOfClass(doc, typeof(RoofType), "roof type", text, out problem);
            if (wanted == "FilledRegionType")
                return OneOfClass(doc, typeof(FilledRegionType), "filled region type",
                                  text, out problem);
            if (wanted == "HostObjAttributes")
                return OneOfClass(doc, typeof(HostObjAttributes),
                                  "wall, floor, ceiling or roof type", text, out problem);
            if (wanted == "MEPCurveType")
                return OneOfClass(doc, typeof(MEPCurveType),
                                  "duct, pipe, cable tray or conduit type", text, out problem);
            if (wanted == "FamilySymbol")
                return OneOfClass(doc, typeof(FamilySymbol), "family type", text, out problem);
            if (wanted == "Phase")
                return OneOfClass(doc, typeof(Phase), "phase", text, out problem);
            if (wanted == "FilterElement")
                return OneOfClass(doc, typeof(FilterElement), "view filter", text, out problem);

            // THE MEP TYPE CLASSES. Six rows, and every one of them was already
            // reachable - `DuctType`, `PipeType` and `FlexDuctType` all derive
            // from `MEPCurveType`, which this file has accepted since 2026-09-09.
            // Only the STRING MATCH stood in the way: the dispatch compares the
            // name a contract declared, so a contract saying `DuctType` fell
            // through to the refusal while the identical object arrived happily
            // under `MEPCurveType`. Found 2026-09-13, on `create-duct`'s first
            // call, and it is FRAGMENT-ISSUES row 28's cheapest half.
            //
            // Fully qualified rather than imported. `Mechanical`, `Plumbing` and
            // `Architecture` each carry names that collide with `DB` on some
            // release - `Space`, `Opening` - and this file compiles on eight.
            if (wanted == "DuctType")
                return OneOfClass(doc, typeof(Autodesk.Revit.DB.Mechanical.DuctType),
                                  "duct type", text, out problem);
            if (wanted == "FlexDuctType")
                return OneOfClass(doc, typeof(Autodesk.Revit.DB.Mechanical.FlexDuctType),
                                  "flexible duct type", text, out problem);
            if (wanted == "MechanicalSystemType")
                return OneOfClass(doc, typeof(Autodesk.Revit.DB.Mechanical.MechanicalSystemType),
                                  "duct system type", text, out problem);
            if (wanted == "PipeType")
                return OneOfClass(doc, typeof(Autodesk.Revit.DB.Plumbing.PipeType),
                                  "pipe type", text, out problem);
            if (wanted == "PipingSystemType")
                return OneOfClass(doc, typeof(Autodesk.Revit.DB.Plumbing.PipingSystemType),
                                  "pipe system type", text, out problem);
            if (wanted == "MEPSystemType")
                return OneOfClass(doc, typeof(MEPSystemType),
                                  "duct or pipe system type", text, out problem);

            // A 3D VIEW BY NAME. Narrower than `View` on purpose: the three
            // fragments that ask for one cast a ray through it, and a floor plan
            // handed to `ReferenceIntersector` is a run that cannot work.
            if (wanted == "View3D")
                return OneView(doc, text, out problem, only3D: true);

            if (wanted == "Material")
                return OneOfClass(doc, typeof(Material), "material", text, out problem);

            if (wanted == "RevitLinkInstance")
                return OneOfClass(doc, typeof(RevitLinkInstance), "linked model",
                                  text, out problem);

            // A ROOM OR A SPACE BY NAME, AND THIS ONE IS NOT THE INSTANCE TRAP.
            // `Element.Name` on an ordinary instance returns its TYPE's name,
            // which is why OneElement refuses instances outright. A Room's Name
            // is its own Name PARAMETER and its number, "Office 101", typed by
            // whoever laid the room out - so it names one room and not a
            // thousand. Either of the two alone does as well, when only one
            // room has it (row 5b-3071).
            if (wanted == "SpatialElement")
                return OneRoom(doc, text, out problem);

            // AND A PANEL, BY THE SAME ARGUMENT ONE LAYER ALONG. An electrical
            // panel is a FamilyInstance, so `Element.Name` gives its type's name
            // and would match every panel of that type - but its PANEL NAME is
            // its own, like a room's. The need's name is what says this is the
            // one instance with a name to look up; see OnePanelNamed.
            if (wanted == "FamilyInstance")
                return OnePanelNamed(doc, need, text, out problem);

            // AN ENUM THE CALLER TYPES BY NAME. Only this one: its three values
            // have not moved 2020 to 2027. IFCVersion is deliberately NOT here -
            // its members differ per release, and a name that resolves on 2024
            // and refuses on 2021 is worse than a refusal on both.
            if (wanted == "ViewDuplicateOption")
            {
                foreach (ViewDuplicateOption option in
                         Enum.GetValues(typeof(ViewDuplicateOption)))
                {
                    if (string.Equals(option.ToString(), text,
                                      StringComparison.OrdinalIgnoreCase))
                        return option;
                }
                problem = "\"" + text + "\" is not one of Revit's duplicate options. "
                        + "Type Duplicate, WithDetailing or AsDependent.";
                return null;
            }

            // A COLOUR, THREE NUMBERS 0-255. The same shape as a point and for
            // the same reason - there is no name to look up, and "red" is a
            // preference rather than a value.
            if (wanted == "Color")
                return OneColour(text, out problem);

            // AN ID IS THE THING, NOT A NUMBER. See OneIdNamed.
            if (wanted == "ElementId")
                return OneIdNamed(doc, need, text, out problem);

            if (wanted == "IList<ElementId>" || wanted == "List<ElementId>"
                || wanted == "ICollection<ElementId>" || wanted == "IEnumerable<ElementId>")
            {
                // `selected` MEANS THE WHOLE SELECTION HERE, where for a
                // singular `Element` it means exactly ONE (see OneElement).
                // That is not an inconsistency: the ambiguity OneElement
                // refuses - which of three did you mean - cannot arise when the
                // answer is allowed to be plural.
                //
                // ROW 68 LISTED `filter-elements-by-id` AMONG THE THIRTEEN
                // `selected` UNBLOCKED, AND IT WAS WRONG. The word reached
                // OneElement and never reached here, so `elementIds` fell
                // through to OneIdNamed - which has no rule for that name and
                // correctly refuses. The fragment stayed unreachable for four
                // days while the register said it was not.
                if (IsSelectionWord(text))
                {
                    if (selected == null || selected.Count == 0)
                    {
                        problem = pickedElsewhere ?? "\"" + (text ?? "").Trim() + "\" means what is selected in "
                                + "Revit, and nothing is selected. Select the elements and run "
                                + "this again.";
                        return null;
                    }
                    return new List<ElementId>(selected);
                }

                // ELEMENT IDS TYPED AS DIGITS - `elementIds` ONLY, and only on
                // a READ (FRAGMENT-ISSUES 5b-441). Everything else that is not
                // `selected` falls through to OneIdNamed exactly as before,
                // which refuses this name: `elementIds` means "those ones
                // there", and no NAME says which. See ElementsWithTypedIds.
                if (need == "elementIds")
                {
                    string typedProblem;
                    var typed = HeronBindingNote.TypedIds(text, out typedProblem);
                    if (typedProblem != null)
                    {
                        problem = typedProblem;
                        return null;
                    }
                    if (typed != null)
                    {
                        if (!reading)
                        {
                            problem = HeronBindingNote.TypedIdsOnAWrite(need);
                            return null;
                        }
                        return ElementsWithTypedIds(doc, typed, out problem);
                    }
                }

                var ids = new List<ElementId>();
                var listed = Parts(text, out problem); if (listed == null) return null;
                foreach (var part in listed)
                {
                    var one = OneIdNamed(doc, need, part, out problem) as ElementId;
                    if (one == null) return null;
                    ids.Add(one);
                }
                // AN EXPLICITLY EMPTY LIST IS A VALUE, NOT A MISSING ONE, and
                // refusing it here blocked a case the fragment itself declares.
                // `set-sheet-revisions/tests/cases.yaml` names "an empty revision
                // list -> nothing changed on any sheet" as a case that must run,
                // and this branch turned it into `bad_request_value` so the
                // fragment never executed. Found by review on PR #138.
                //
                // A BLANK IS DIFFERENT FROM AN OMISSION and only one of them
                // reaches here: `BindNeeds` reports a need nobody supplied as
                // unbound and never calls this at all. So arriving with blank
                // text means the caller TYPED nothing, deliberately.
                if (ids.Count == 0)
                {
                    if (string.IsNullOrWhiteSpace(text)) return ids;
                    problem = "Nothing was named. Separate several with commas.";
                    return null;
                }
                return ids;
            }

            // THE SECOND SET, NAMED BY CATEGORY. The element-shaped twin of the
            // id list above, and it is deliberately NOT the same rule: this one
            // refuses `selected`, because the first set of all three fragments
            // that ask for one already arrives that way. See ManyByCategory.
            if (wanted == "IList<Element>" || wanted == "List<Element>"
                || wanted == "ICollection<Element>" || wanted == "IEnumerable<Element>")
                return ManyByCategory(doc, need, text, out problem);

            if (wanted == "IList<Color>" || wanted == "List<Color>")
            {
                var colours = new List<Color>();
                foreach (var piece in (text ?? "").Split(';'))
                {
                    var trimmed = piece.Trim();
                    if (trimmed.Length == 0) continue;
                    var one = OneColour(trimmed, out problem) as Color;
                    if (one == null) return null;
                    colours.Add(one);
                }
                if (colours.Count == 0)
                {
                    problem = "No colours were given. Separate them with semicolons and "
                            + "their three 0-255 components with commas - "
                            + "\"255,0,0; 0,0,255\".";
                    return null;
                }
                return colours;
            }

            // THE STRUCTURED VALUES. Each is an object a caller cannot name -
            // it has to be BUILT from what they typed - and each was a named
            // refusal until a fragment the owner asked for needed it.
            if (wanted == "OverrideGraphicSettings") return OneOverride(doc, text, out problem);
            if (wanted == "ForgeTypeId") return OneSpecTypeId(text, out problem);
            if (wanted == "ParameterValue") return OneParameterValue(text, out problem);

            if (wanted == "Category")
            {
                if (takesSubcategories) return OneCategoryOrSub(doc, text, out problem);
                var single = OneCategory(doc, text);
                if (single != null) return single;
                problem = "No category called \"" + text + "\" in " + doc.Title + ".";
                return null;
            }

            if (wanted == "BuiltInCategory")
            {
                BuiltInCategory one;
                if (OneBuiltInCategory(doc, text, out one)) return one;
                problem = "\"" + text + "\" is not a category Revit knows. Type what the "
                        + "Visibility/Graphics list shows - Ducts, Mechanical Equipment - "
                        + "or the API name, OST_DuctCurves.";
                return null;
            }

            // ---- lists, comma separated -------------------------------------

            if (wanted == "IList<string>" || wanted == "List<string>"
                || wanted == "ICollection<string>" || wanted == "IEnumerable<string>")
                return Parts(text, out problem);

            if (wanted == "IList<int>" || wanted == "List<int>")
            {
                var numbers = new List<int>();
                var listed = Parts(text, out problem); if (listed == null) return null;
                foreach (var part in listed)
                {
                    int whole;
                    if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture,
                                      out whole))
                    {
                        problem = "\"" + part + "\" is not a whole number, and this is a list "
                                + "of them. Separate them with commas - 1,2,3.";
                        return null;
                    }
                    numbers.Add(whole);
                }
                return numbers;
            }

            if (wanted == "IList<double>" || wanted == "List<double>")
            {
                var numbers = new List<double>();
                var listed = Parts(text, out problem); if (listed == null) return null;
                foreach (var part in listed)
                {
                    double number;
                    if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture,
                                         out number))
                    {
                        problem = "\"" + part + "\" is not a number, and this is a list of "
                                + "them. Separate them with commas - 100,250.5,400.";
                        return null;
                    }
                    if (!IsReal(number))
                    {
                        problem = NotReal(part);
                        return null;
                    }
                    numbers.Add(number);
                }
                return numbers;
            }

            if (wanted == "IList<View>" || wanted == "List<View>"
                || wanted == "ICollection<View>" || wanted == "IEnumerable<View>")
            {
                var views = new List<View>();
                var listed = Parts(text, out problem); if (listed == null) return null;
                foreach (var part in listed)
                {
                    string trouble;
                    var one = OneView(doc, part, out trouble) as View;
                    if (one == null) { problem = trouble; return null; }
                    views.Add(one);
                }
                if (views.Count == 0)
                {
                    problem = "No views were named. Separate them with commas - "
                            + "\"L2, L3, Model Linking\".";
                    return null;
                }
                return views;
            }

            if (wanted == "IList<BuiltInCategory>" || wanted == "List<BuiltInCategory>"
                || wanted == "ICollection<BuiltInCategory>")
            {
                var categories = new List<BuiltInCategory>();
                var listed = Parts(text, out problem); if (listed == null) return null;
                foreach (var part in listed)
                {
                    BuiltInCategory one;
                    if (!OneBuiltInCategory(doc, part, out one))
                    {
                        problem = "\"" + part + "\" is not a category Revit knows. Type what "
                                + "Visibility/Graphics shows - Ducts, Mechanical Equipment - "
                                + "and separate several with commas.";
                        return null;
                    }
                    categories.Add(one);
                }
                if (categories.Count == 0)
                {
                    problem = "No categories were named. Separate them with commas - "
                            + "\"Ducts, Duct Fittings\".";
                    return null;
                }
                return categories;
            }

            if (wanted == "IList<Category>" || wanted == "List<Category>"
                || wanted == "ICollection<Category>")
            {
                var categories = new List<Category>();
                var listed = Parts(text, out problem); if (listed == null) return null;
                foreach (var part in listed)
                {
                    if (takesSubcategories)
                    {
                        var either = OneCategoryOrSub(doc, part, out problem);
                        if (either == null) return null;
                        categories.Add(either);
                        continue;
                    }
                    var one = OneCategory(doc, part);
                    if (one == null)
                    {
                        problem = "No category called \"" + part + "\" in " + doc.Title + ".";
                        return null;
                    }
                    categories.Add(one);
                }
                if (categories.Count == 0)
                {
                    problem = "No categories were named. Separate them with commas.";
                    return null;
                }
                return categories;
            }

            // ---- named refusals, so an absent type is not read as an oversight

            // WHAT IS LEFT OF THE OLD POINT REFUSAL. A point, a list of points
            // and a list of PAIRS are all accepted above. Anything nesting them
            // deeper than that is not, and this refusal is kept rather than
            // deleted for the same reason it was written: an absent type must
            // not read as an overlooked one.
            if (wanted.IndexOf("XYZ", StringComparison.Ordinal) >= 0)
            {
                problem = "A point is three numbers in millimetres, a list of points is "
                        + "written \"0,0,0; 5000,0,0\" and pairs of them are separated with "
                        + "a pipe, but \"" + type + "\" nests them deeper than that and "
                        + "there is no way to write it yet.";
                return null;
            }

            // A FACE, AND IT IS NOT A MISSING RULE. Without this the catch-all
            // below ends "this is not one of them yet", and `yet` is exactly
            // wrong: a Reference is produced by a mouse coming to rest on
            // geometry, and no text names one. `place-family-on-face` needs
            // Revit's own picking, which is a different mechanism from anything
            // in this method. D-72.
            if (wanted.IndexOf("Reference", StringComparison.Ordinal) >= 0)
            {
                problem = "A face cannot be typed in, and this is not a rule waiting to be "
                        + "written. Revit identifies a face as a particular solid, on a "
                        + "particular element, seen in a particular view - it is what a mouse "
                        + "lands on, and no name, number or coordinate says which one. This "
                        + "needs Revit's own picking.";
                return null;
            }

            if (wanted.IndexOf("ElementId", StringComparison.Ordinal) >= 0)
            {
                problem = "An element id cannot be typed in yet. Its type changed size at "
                        + "Revit 2024 and this add-in builds for 2020 to 2027 from one source, "
                        + "so accepting one needs that handled deliberately. Name the thing "
                        + "instead, or select it.";
                return null;
            }

            problem = "Heron can be handed a view, a level, a category, an element type - "
                    + "including a wall, floor, ceiling, filled region, MEP curve or family "
                    + "type - a phase, a view filter, a point in millimetres, a name, a "
                    + "number, or true/false, and lists of most of those. \"" + type + "\" is not one of them yet, so "
                    + "this fragment still has no way to receive it.";
            return null;
        }

        /// <summary>
        /// A carried value, turned into the shape the next fragment declared -
        /// or null when there is genuinely nothing usable in it.
        ///
        /// AN EMPTY LIST AND A LIST THAT RESOLVED TO NOTHING ARE DIFFERENT
        /// EVENTS, AND UNTIL 2026-09-14 THIS RETURNED null FOR BOTH. The caller
        /// reports a null as "nothing usable survived", so a fragment whose
        /// input is legitimately empty could never run at all.
        ///
        /// `describe-blank-parameters` is the proof. It needs `blank` AND
        /// `absent`, both left by `read-element-parameters`, and those two are
        /// mutually exclusive by construction: on 22 ducts, asking for
        /// "Comments" gives `blank 22, absent 0`, and asking for a name nothing
        /// carries gives `absent 22, blank 0`. One of the pair is ALWAYS empty,
        /// the empty one was nulled, and the run stopped on it every time.
        ///
        /// THE OTHER CASE IS REAL AND MUST KEEP FAILING. A list that HELD ids
        /// and resolved none of them is the linked-element hazard: a linked
        /// element's id belongs to the link's document, so `doc.GetElement`
        /// finds nothing - or worse, finds an unrelated host element that
        /// happens to share the number. Carrying an empty list there would say
        /// "there were none" about something nobody could look at.
        ///
        /// A CARRY THE CHAIN RECORDED AS A LINK'S NEVER GETS HERE. BindNeeds
        /// refuses it by name first (row 75, HeronBindingNote.CarriedFromElsewhere),
        /// because nothing below can tell a linked id from a host one. What
        /// still reaches this is elements the chain saw were this document's -
        /// some deleted since - and a list a fragment left as ids, whose
        /// document nothing records.
        ///
        /// So: empty IN means empty OUT, and ids that all fail to resolve still
        /// mean null. The distinction Codex asked for in the dispatch on
        /// PR #138, one layer over.
        /// </summary>
        /// <summary>
        /// Whether every element a carried `created` names, in this model, is
        /// a family or a type - row 5b-2165. TYPES is how many are, and stays 0
        /// unless all are, so the binder writes its note only when the
        /// selection was kept for that reason. Ids that name nothing here are
        /// not counted; a `created` that names nothing at all is not "only
        /// types", and rule 3 refuses it as before.
        /// </summary>
        private static bool MadeOnlyTypes(object created, Document doc, out int types)
        {
            types = 0;
            var live = Shape(created, "IList<Element>", doc) as IList<Element>;
            var made = 0;
            var typesOrFamilies = 0;
            if (live != null)
            {
                foreach (var element in live)
                {
                    if (element == null) continue;
                    made++;
                    if (element is ElementType || element is Family) typesOrFamilies++;
                }
            }
            if (!HeronBindingNote.SetupMadeOnlyTypes(made, typesOrFamilies)) return false;
            types = typesOrFamilies;
            return true;
        }

        private static object Shape(object value, string type, Document doc)
        {
            var ids = value as IList<ElementId>;

            // ONE ID FOR A NEED THAT WANTS A LIST IS A LIST OF ONE - FRAGMENT-
            // ISSUES 5b row 1406. A step that provides one `created`
            // (CREATE_TEXT_NOTE) handed its ElementId to a need typed
            // IList<Element>, this fell through to `return value`, and the
            // fragment threw a cast before it was reached. Shaped exactly as a
            // list is: an id that names nothing in this model resolves to
            // nothing, which the binder refuses - never a cast at run time.
            var single = value as ElementId;
            if (ids == null && single != null && IsElementList(type))
                ids = new List<ElementId> { single };

            if (ids != null && IsElementList(type))
            {
                if (ids.Count == 0) return new List<Element>();

                var live = new List<Element>();
                foreach (var id in ids)
                {
                    Element found = null;
                    try { found = doc.GetElement(id); } catch { }
                    if (found != null) live.Add(found);
                }
                // Held ids, resolved none - not the same as having been empty.
                return live.Count == 0 ? null : (object)live;
            }

            if (ids != null && type.IndexOf("ElementId", StringComparison.Ordinal) >= 0)
            {
                return value;
            }

            // And a list of ids wanted, one id given: the same list of one.
            if (single != null && type.IndexOf("IList<ElementId>", StringComparison.Ordinal) >= 0)
                return new List<ElementId> { single };

            var already = value as IList<Element>;
            if (already != null && IsElementList(type))
                return value;

            return value;
        }

        // THE RULE LIVES IN HeronBindingNote.cs, LINKED BY SOURCE INTO A
        // TEST HOST. It counts two collections and touches no Autodesk type,
        // so splitting it out is what makes it provable on a machine with no
        // Revit - the same move HeronStackGuard.cs and HeronActivityBanner.cs
        // already make. There is exactly one copy of it.
        private static string Size(object shaped)
        {
            return HeronBindingNote.Size(shaped, null);
        }

        private static string Size(object shaped, object before)
        {
            return HeronBindingNote.Size(shaped, before);
        }

        /// <summary>
        /// The ambient need that says a fragment works in one of Revit's edit
        /// modes and opens its own transactions inside Heron's group - D-112.
        /// The same name is in brain/heron_fragment.py's AMBIENT.
        /// </summary>
        private const string EditScopeNeed = "editScopeFailures";

        /// <summary>
        /// The ambient need that says a fragment must run with NO transaction
        /// open and opens none of its own - D-125, for a call Revit refuses
        /// inside one, such as changing the active view. Unlike EditScopeNeed
        /// it is allowed on the read and show paths. The same name is in
        /// brain/heron_fragment.py's AMBIENT.
        /// </summary>
        private const string NoTransactionNeed = "noTransactionOpen";

        /// <summary>
        /// D-192: the ambient need of a card that works only OUTSIDE the model
        /// it is aimed at - a new family, an export of families - and so runs,
        /// as an Admin or a Publish job, with no TransactionGroup open there.
        /// Measured as a read is, and refused if that model moved.
        /// </summary>
        private const string NoGroupNeed = "noGroupOpen";

        /// <summary>
        /// The ambient need that says a fragment waits for the modeller -
        /// Revit's own pick, answered by a click or Esc (Q-86). Run holds the
        /// run clock and the dispatcher's wait for it on the read and show
        /// paths and refuses it on a run that can change the model. The same
        /// name is in brain/heron_fragment.py's AMBIENT and in the bridge
        /// client's WAITS_FOR_MODELLER_NEED, which the chat's side waits by.
        /// </summary>
        private const string WaitsForModellerNeed = "waitsForModeller";

        /// <summary>
        /// The ambient need that hands a reloading fragment its answer to
        /// Revit's "Family Already Exists" dialog - D-114. The same name is in
        /// brain/heron_fragment.py's AMBIENT.
        /// </summary>
        private const string FamilyLoadNeed = "familyLoadOptions";

        /// <summary>
        /// The ambient need that hands a copying fragment its answer to Revit's
        /// "Duplicate Types" question - D-228. The same name is in
        /// brain/heron_fragment.py's AMBIENT.
        /// </summary>
        private const string DuplicateTypesNeed = "duplicateTypes";

        /// <summary>
        /// The ambient need through which a fragment asks the ADD-IN to save
        /// the document it works in once Heron's group has closed - after a
        /// Keep or a preview, never after a Discard - OPEN-QUESTIONS Q-69 and
        /// D-171, 2026-11-16. The name says "when kept" for what it was first
        /// built as; a preview saves too since the owner's "okkey" that day.
        /// See RevitFragmentSave.cs. The same name is in
        /// brain/heron_fragment.py's AMBIENT.
        /// </summary>
        private const string SaveWhenKeptNeed = "saveWhenKept";

        /// <summary>
        /// Its twin for ANOTHER open document - row 5b-1824, 2026-11-16: the
        /// fragment hands the add-in that document's file and whether to close
        /// its window, and the add-in saves it after the group by the same rule
        /// as the first (D-171 point 5), where until then the fragment saved it
        /// inside the run, before Revit's Keep or Discard box. The same name is
        /// in brain/heron_fragment.py's AMBIENT.
        /// </summary>
        private const string SaveOtherWhenKeptNeed = "saveOtherWhenKept";

        /// <summary>
        /// D-230, 2026-12-03 (issue #1063): the ambient need through which a
        /// card asks the ADD-IN to close a test model WITHOUT SAVING it - the
        /// model's full path or title. Only a model this chat made, never the
        /// window in front, and only after the modeller presses "Close without
        /// saving" in Revit's own box - see RevitFragmentClose.cs. Bound only
        /// beside noGroupOpen (D-192), on an Admin job. The same name is in
        /// brain/heron_fragment.py's AMBIENT.
        /// </summary>
        private const string CloseWithoutSavingNeed = "closeWithoutSaving";

        /// <summary>True when the contract sent with the request declares this need.</summary>
        private static bool DeclaresNeed(IList<Dictionary<string, string>> needs, string wanted)
        {
            if (needs == null) return false;
            foreach (var need in needs)
            {
                string name, type, source;
                if (Fields(need, out name, out type, out source) && name == wanted) return true;
            }
            return false;
        }

        private static bool Fields(Dictionary<string, string> need,
                                   out string name, out string type, out string source)
        {
            name = null; type = null; source = "host";
            if (need == null) return false;
            if (!need.TryGetValue("name", out name) || string.IsNullOrEmpty(name)) return false;
            if (!need.TryGetValue("type", out type) || string.IsNullOrEmpty(type)) return false;
            string declared;
            if (need.TryGetValue("source", out declared) && !string.IsNullOrEmpty(declared))
                source = declared;
            return true;
        }

        /// <summary>
        /// The PROVIDED name that fills this need, which is not always its own.
        ///
        /// Most needs are filled by a provide of the same name: an action needs
        /// `elements` and a filter provides `elements`. Two fragments want
        /// something that could not say - FIND_NEAREST_ELEMENTS needs TWO sets
        /// of elements, the things to measure FROM and the things to measure
        /// TO, and only one of them can be called `elements`. So a need may
        /// declare `binds: elements`, meaning "fill me from a provide called
        /// elements", and keep a name that says what the set is FOR.
        ///
        /// THE CONTRACT ALREADY SAID THIS AND THIS FILE WAS NOT LISTENING.
        /// `need_binds` in brain/heron_fragment.py has read `binds` since the
        /// key existed - composition, the graph and the job generator all
        /// honour it - and the executor looked the need up under its own name.
        /// Five fragments declare it and none of them could run.
        ///
        /// WHAT THAT ACTUALLY DID IS WORSE THAN A REFUSAL, and it is why this
        /// is a fault rather than a gap. `targets` went unfound in the chain,
        /// fell through to the selection branch as the only unbound list of
        /// elements, and bound WHATEVER WAS SELECTED IN REVIT. Measured
        /// 2026-09-15 against Project1: `elements from select-by-categories
        /// (2); targets from the selection (1)` - the fragment measured two
        /// pipes against one unrelated leftover element and reported a clean
        /// run. A refusal is visible; that is not.
        ///
        /// IT RENAMES, IT DOES NOT CONVERT. The declared type still has to
        /// match what the chain carries; `Shape` is unchanged and a value of
        /// the wrong type is refused exactly as before.
        ///
        /// ONLY THE CHAIN LOOKUP USES THIS. A request-sourced need is named by
        /// the caller at the keyboard - `--set metric=gap` - so it is found
        /// under its OWN name, and heron_fragment.py refuses a contract that
        /// puts `binds` on one. The prologue, the globals key and the variable
        /// the fragment reads are all the need's own name too: `binds` says
        /// where the value comes from, never what it is called once it is here.
        /// </summary>
        private static string Binds(Dictionary<string, string> need, string name)
        {
            string bound;
            if (need != null && need.TryGetValue("binds", out bound)
                && !string.IsNullOrEmpty(bound))
                return bound;
            return name;
        }

        /// <summary>An IList/ICollection/IEnumerable of Element, not of ElementId.</summary>
        private static bool IsElementList(string type)
        {
            if (string.IsNullOrEmpty(type)) return false;
            if (type.IndexOf("ElementId", StringComparison.Ordinal) >= 0) return false;
            return type.IndexOf("<Element>", StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// A C# identifier. Checked because a need's name is written into
        /// generated source, and a contract is a file on somebody's disk.
        /// </summary>
        private static bool IsIdentifier(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (!char.IsLetter(text[0]) && text[0] != '_') return false;
            foreach (var c in text)
                if (!char.IsLetterOrDigit(c) && c != '_') return false;
            return !Keywords.Contains(text);
        }

        /// <summary>
        /// Names that read perfectly in a contract and cannot be variables.
        /// `params`, `object`, `event`, `base`, `string`, `fixed` and `in` are
        /// all words a Revit contract would reach for without a second
        /// thought. Without this the prologue fails to compile and the error
        /// names a line the fragment did not write, so the fragment gets
        /// blamed for the host's generated code.
        ///
        /// tests/test_fragment_needs.py checks the whole library against the
        /// same list, so a contract like this is caught at the desk. This is
        /// the second line, for a contract that reaches the machine anyway.
        /// </summary>
        private static readonly HashSet<string> Keywords =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "abstract", "as", "base", "bool", "break", "byte", "case",
                "catch", "char", "checked", "class", "const", "continue",
                "decimal", "default", "delegate", "do", "double", "else",
                "enum", "event", "explicit", "extern", "false", "finally",
                "fixed", "float", "for", "foreach", "goto", "if", "implicit",
                "in", "int", "interface", "internal", "is", "lock", "long",
                "namespace", "new", "null", "object", "operator", "out",
                "override", "params", "private", "protected", "public",
                "readonly", "ref", "return", "sbyte", "sealed", "short",
                "sizeof", "stackalloc", "static", "string", "struct", "switch",
                "this", "throw", "true", "try", "typeof", "uint", "ulong",
                "unchecked", "unsafe", "ushort", "using", "virtual", "void",
                "volatile", "while",
            };

        /// <summary>
        /// A type NAME - letters, digits, dots for a namespace, and the
        /// brackets and commas a generic needs. Deliberately narrow: this
        /// string is written into code, so anything it does not recognise is
        /// refused with the type named, rather than reaching the compiler and
        /// coming back as an error about a line the fragment did not write.
        /// </summary>
        private static bool IsTypeName(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (var c in text)
            {
                if (char.IsLetterOrDigit(c)) continue;
                if (c == '_' || c == '.' || c == '<' || c == '>' ||
                    c == ',' || c == ' ' || c == '[' || c == ']') continue;
                return false;
            }
            return char.IsLetter(text[0]) || text[0] == '_';
        }

        /// <summary>
        /// One value, as a line a person can read.
        ///
        /// Deliberately NOT a general serializer. A fragment leaves elements,
        /// ids, dictionaries and counts behind, and a proof needs to see the
        /// SHAPE and the SIZE of each - "184 element(s)" answers the question
        /// a proof asks, where a page of ids does not. Anything that needs the
        /// ids themselves is a later operation with its own contract.
        /// </summary>
        private static string Describe(object value)
        {
            if (value == null) return "(null)";

            if (value is string) return (string)value;
            if (value is bool) return ((bool)value) ? "true" : "false";
            if (value is int || value is long || value is double)
                return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);

            // A CREATED ELEMENT'S ID AND THE ABSENCE OF ONE MUST NOT RENDER THE
            // SAME WORD. They did, and it cost fifteen fragments. `created` is
            // a bare ElementId on 29 fragments and the ONLY declared result on
            // 15 DRAFT ones - create-sheet, create-floor, create-text-note,
            // create-schedule and the rest - so "ElementId" is what the judge
            // saw for both a creator that built something and one that refused.
            //
            // Measured 2026-09-10 proving the creators against Project1:
            // create-ceiling's NEGATIVE case reported `created ElementId` while
            // its own findings said "A ceiling needs at least three boundary
            // points and 2 were given". Nothing was created; the id was
            // InvalidElementId; the two were indistinguishable in the record.
            //
            // NO IntegerValue AND NO CONSTRUCTOR. IntegerValue is deprecated at
            // 2024 and the constructor changed from int to long there, and
            // nothing in this file carries a version #if. ToString() and
            // InvalidElementId are on every release 2020-2027.
            //
            // "(null)" for the invalid one because heron_validate._as_count
            // already reads that as zero - so the empty case needs no new rule
            // at the other end, and the "N item(s)" shape is the one it already
            // parses for a quantity.
            if (value is ElementId)
            {
                var id = (ElementId)value;
                return id == ElementId.InvalidElementId
                    ? "(null)"
                    : "1 item(s) [id " + id + "]";
            }

            var dictionary = value as IDictionary;
            if (dictionary != null) return dictionary.Count + " entry(ies)";

            var list = value as ICollection;
            if (list != null)
            {
                // The first few, so a proof can see WHAT came back and not
                // only how much. A count alone cannot tell a right answer from
                // a plausible one.
                var sample = new List<string>();
                var taken = 0;
                foreach (var item in list)
                {
                    if (taken++ >= 3) break;
                    sample.Add(ShortName(item));
                }

                return list.Count + " item(s)"
                    + (sample.Count > 0 ? " [" + string.Join(", ", sample) + (list.Count > 3 ? ", ..." : "") + "]" : "");
            }

            return value.GetType().Name;
        }

        /// <summary>
        /// One item of a summary's sample - "N item(s) [a, b, c, ...]" -
        /// cut at 60 characters. The summary is the shape every proof record
        /// carries and heron_validate reads, so this stays as it is; what the
        /// chat is shown whole travels beside it, through Named.
        /// </summary>
        private static string ShortName(object item)
        {
            return Named(item, 60);
        }

        /// <summary>
        /// How much of one text the reply carries WHOLE beside a summary - a
        /// list's items (`providesItems`, row 5b-1467) and a dictionary's keys
        /// and values (`providesEntries`, row 5b-194). Past it a text is cut
        /// and ends "...", so one runaway value cannot flood a reply.
        /// </summary>
        private const int WholeTextLimit = 2000;

        /// <summary>
        /// One item as text: an element by its name, anything else as it
        /// prints, cut past `limit` characters with "...".
        /// </summary>
        private static string Named(object item, int limit)
        {
            if (item == null) return "(null)";

            var element = item as Element;
            if (element != null)
            {
                var label = "";
                try { label = element.Name; } catch { }
                return string.IsNullOrEmpty(label) ? element.GetType().Name : label;
            }

            var text = Convert.ToString(item, System.Globalization.CultureInfo.InvariantCulture);
            if (text == null) return "(null)";
            return text.Length > limit ? text.Substring(0, limit) + "..." : text;
        }

        /// <summary>
        /// The exception that actually happened.
        ///
        /// A script failure arrives wrapped, and the outer message is almost
        /// always "Exception has been thrown by the target of an invocation" -
        /// which tells a modeller nothing at all.
        /// </summary>
        private static Exception Innermost(Exception failure)
        {
            while (failure.InnerException != null) failure = failure.InnerException;
            return failure;
        }
    }
}
