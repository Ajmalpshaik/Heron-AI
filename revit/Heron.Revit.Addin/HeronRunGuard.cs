// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Heron.Bridge;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The run guard: Revit's own events, listened to while a Heron job runs
    /// and ignored the rest of the time.
    ///
    /// THIN ON PURPOSE. Every decision - what is cancelled, what refuses the
    /// job, what the modeller is told - is HeronRunPolicy's, which names no
    /// Autodesk type and is proved without Revit by
    /// tests/Heron.RunGuard.TestHost. This file only turns Revit's events into
    /// that class's questions, and does what it answers.
    ///
    /// ARMED BY THE DISPATCHER AROUND ONE JOB, in a finally, so it is never
    /// left armed: a save the modeller presses between two requests is theirs,
    /// and nothing here may touch it. Everything is on Revit's own thread -
    /// the events, the job and the dispatcher's Execute - so the state below
    /// needs no lock, the same reasoning RevitFragment's chain rests on.
    ///
    /// THE DOCUMENTS HELD HERE LIVE FOR ONE JOB. The conventions forbid
    /// caching a Document across invocations; these are taken when the job is
    /// armed and dropped when it is disarmed, inside the one invocation.
    /// </summary>
    internal static class HeronRunGuard
    {
        private static HeronRunPolicy _policy;
        private static readonly List<Document> OpenAtStart = new List<Document>();
        private static readonly List<Document> CreatedByJob = new List<Document>();
        private static readonly List<Document> EditedByJob = new List<Document>();
        private static Document _target;

        /// <summary>
        /// D-230: the chat the armed job came from (HeronConversation.ChatOf),
        /// for the record of the files a job made - HeronMadeModels.
        /// </summary>
        private static string _chat;

        /// <summary>
        /// D-230: files a job's Save As is about to write, as the pre-event
        /// saw them - true where nothing was at that path before. Read by
        /// OnSavedAs; it lives for one job, like the lists above.
        /// </summary>
        private static readonly Dictionary<string, bool> NewFileAt =
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// ViewExporting is raised by the DB Application and NOT by the
        /// ControlledApplication OnStartup is handed - read out of every
        /// release's RevitAPI.dll with `tools/api-surface --members`, 2020 to
        /// 2027 alike. The first armed job has that Application, so the
        /// handler is added then, once, and this is kept to take it off again.
        /// </summary>
        private static Application _viewExports;

        private static Action<string> _log = delegate { };

        /// <summary>
        /// How many HeronExports scopes are open - see that method. A count
        /// rather than a flag so that two nested scopes cannot end each
        /// other's.
        /// </summary>
        private static int _heronExports;

        /// <summary>
        /// Revit's thread, from OnStartup: listen, once, for the life of the
        /// session. Every handler returns at once while no job is armed.
        /// </summary>
        internal static void Attach(UIControlledApplication application, Action<string> log)
        {
            _log = log ?? delegate { };

            var events = application.ControlledApplication;
            events.DocumentSaving += OnSaving;
            events.DocumentSavingAs += OnSavingAs;
            events.DocumentSavedAs += OnSavedAs;
            events.DocumentSynchronizingWithCentral += OnSynchronizing;
            events.FileExporting += OnFileExporting;
            events.DocumentPrinting += OnPrinting;
            events.DocumentCreated += OnCreated;
            events.DocumentOpened += OnOpened;
            events.DocumentChanged += OnChanged;
        }

        /// <summary>Revit's thread, from OnShutdown.</summary>
        internal static void Detach(UIControlledApplication application)
        {
            var events = application.ControlledApplication;
            events.DocumentSaving -= OnSaving;
            events.DocumentSavingAs -= OnSavingAs;
            events.DocumentSavedAs -= OnSavedAs;
            events.DocumentSynchronizingWithCentral -= OnSynchronizing;
            events.FileExporting -= OnFileExporting;
            events.DocumentPrinting -= OnPrinting;
            events.DocumentCreated -= OnCreated;
            events.DocumentOpened -= OnOpened;
            events.DocumentChanged -= OnChanged;

            if (_viewExports != null)
            {
                _viewExports.ViewExporting -= OnViewExporting;
                _viewExports = null;
            }

            Forget();
        }

        /// <summary>
        /// Revit's thread, before the dispatcher runs one job.
        ///
        /// THE RISK IS THE OPERATION'S, from the tool registry by name. An
        /// operation the registry does not declare is refused by the gate
        /// before it is reached; it is armed at Read meanwhile, the strictest
        /// the policy knows.
        ///
        /// WHAT IS OPEN NOW IS WHAT THE JOB DID NOT OPEN, and it is the
        /// authority for every later question. DocumentOpened is listened for
        /// as well, and recorded, but a document opened in a way Revit does
        /// not report that way is still known to be the job's because it was
        /// not here before. EditFamily is one: Revit 2024.3 raised
        /// DocumentCreated for it, not DocumentOpened (5b-1091) - see Code.
        /// That snapshot is the one thing here that may not fail quietly:
        /// without it every open model would look like the job's own, which
        /// is the guard failing OPEN. So it is not caught - the dispatcher
        /// refuses the job instead.
        /// </summary>
        internal static void Arm(UIApplication app, string operation)
        {
            Arm(app, operation, null);
        }

        /// <summary>
        /// Arm, with the chat the job came from - D-230: a file a job of that
        /// chat starts and saves where nothing was is recorded as made in it.
        /// </summary>
        internal static void Arm(UIApplication app, string operation, string chat)
        {
            // FIRST, AND FOR EVERY JOB: a chat works in this Revit now, so no
            // later press of the Heron button brings remembered switches back
            // here (D-253). This is Revit's one thread, so no press is half way.
            HeronPermissions.ChatRan(operation);

            Forget();
            _chat = chat;

            var risk = HeronOperationRegistry.IsDeclared(operation)
                ? HeronOperationRegistry.RiskOf(operation)
                : HeronRisk.Read;

            ListenForViewExports(app);

            foreach (Document open in app.Application.Documents)
            {
                if (open != null) OpenAtStart.Add(open);
            }

            // The model in front, until the job says otherwise. A fragment
            // names its own target through Target(); the move path writes to
            // the active model, and so does every other operation that writes.
            try
            {
                var active = app.ActiveUIDocument;
                _target = active == null ? null : active.Document;
            }
            catch (Exception)
            {
                _target = null;
            }

            _policy = new HeronRunPolicy(operation, risk);
        }

        /// <summary>
        /// The document the job was sent to, once the job has chosen it. Its
        /// own changes are never "elsewhere" - the transaction group and the
        /// gate govern those.
        /// </summary>
        internal static void Target(Document document)
        {
            if (_policy != null && document != null) _target = document;
        }

        /// <summary>
        /// One piece of the job's own C# - the fragment, or one setup step -
        /// before any of it runs. Revit raises DocumentCreated for EditFamily
        /// as it does for NewFamilyDocument, and the code is what tells the
        /// two apart; HeronRunPolicy.Reads decides what it means.
        /// </summary>
        internal static void Code(string code)
        {
            if (_policy != null) _policy.Reads(code);
        }

        /// <summary>
        /// The refusal for a piece of the job's C# that would press one of
        /// Heron's own buttons, or null (issue #2254). `what` names the piece.
        /// HeronOwnButtons.PressesHeron decides, whatever the job's level.
        /// </summary>
        internal static string PressesHeron(string what, string code)
        {
            var why = HeronOwnButtons.PressesHeron(code, Guarded);
            return why == null ? null : Json.Error("posts_heron_command",
                "'" + what + "' " + why + ". Nothing was run.");
        }

        /// <summary>
        /// The guard as Compile() runs it, on the release's own branches. A
        /// compiler that could not be loaded rewrote nothing, and what was not
        /// rewritten is refused.
        /// </summary>
        private static string Guarded(string code)
        {
            try { return HeronScriptHost.Guard(HeronFragmentSymbols.Prepend(code)); }
            catch (Exception) { return code; }
        }

        /// <summary>
        /// Heron's OWN export, about to happen - `using (HeronRunGuard.HeronExports())`
        /// round the one call, and nothing else inside it.
        ///
        /// capture_view is ANALYZE and exports a picture of the open model
        /// with ExportImage, so without this the guard would cancel it as it
        /// cancels any read that exports. But it is fixed C# Heron wrote, and
        /// the file goes to HeronPaths.Captures - Heron's own Derived folder -
        /// is read back and deleted before it answers: nothing reaches anybody
        /// else, which is what Article 10 is about. A fragment cannot name
        /// this scope: it is internal to the add-in, and a fragment compiles
        /// into an assembly of its own. (Code that reaches past the compiler
        /// with reflection can reach anything in-process; no guard in Revit's
        /// own process is a defence against that.) The same shape as
        /// HeronDialogWatch.HeronAsks.
        /// </summary>
        internal static IDisposable HeronExports()
        {
            _heronExports++;
            return new ExportScope();
        }

        private sealed class ExportScope : IDisposable
        {
            private bool _closed;

            public void Dispose()
            {
                if (_closed) return;
                _closed = true;
                _heronExports--;
            }
        }

        /// <summary>The armed job's record, or null when no job is armed.</summary>
        internal static HeronRunPolicy Policy
        {
            get { return _policy; }
        }

        /// <summary>
        /// Revit's thread, after the job, from the dispatcher's finally:
        /// close what the job left open in the background, stop listening, and
        /// hand back the record for the reply and the audit line.
        ///
        /// HERE AND NOT INSIDE THE JOB, so it runs after every path out of it
        /// - a fragment that threw with a family open from EditFamily included
        /// - and after any transaction group in the model it ran in has been
        /// kept or rolled back.
        /// </summary>
        internal static HeronRunPolicy Disarm(UIApplication app)
        {
            var policy = _policy;
            if (policy == null) return null;

            try
            {
                if (app != null) CloseLeftovers(app, policy);
            }
            catch (Exception failure)
            {
                _log("Run guard could not close what the job left open: " + failure.Message);
                policy.CouldNotClose("(what the job left open)", failure.Message);
            }
            finally
            {
                Forget();
            }

            return policy;
        }

        // ---------------------------------------------------------- the events

        private static void OnSaving(object sender, DocumentSavingEventArgs e)
        {
            Judge(HeronRunPolicy.Act.Save, e);
        }

        private static void OnSavingAs(object sender, DocumentSavingAsEventArgs e)
        {
            Judge(HeronRunPolicy.Act.SaveAs, e);
            NoteTheFile(e);
        }

        /// <summary>
        /// D-230: before a job's Save As writes, whether anything is at that
        /// path - a test model Heron MADE is one saved where nothing was. Read
        /// only while a job is armed; a path that cannot be read counts as
        /// taken, the safe side.
        /// </summary>
        private static void NoteTheFile(DocumentSavingAsEventArgs e)
        {
            if (_policy == null || e == null) return;
            try
            {
                var key = HeronMadeModels.Key(e.PathName);
                if (key.Length == 0) return;
                bool free;
                try { free = !System.IO.File.Exists(e.PathName); }
                catch (Exception) { free = false; }
                NewFileAt[key] = free;
            }
            catch (Exception failure)
            {
                _log("Run guard could not read where a Save As writes: " + failure.Message);
            }
        }

        /// <summary>
        /// D-230: a Save As has landed. A document THIS JOB STARTED, saved
        /// where nothing was, is a test model Heron made in the job's chat -
        /// recorded. ANY OTHER Save As onto a file - the modeller's own, at any
        /// time, or a Heron save of a document it did not start - takes that
        /// file off the record: what is there now is somebody's work. Heard
        /// whether or not a job is armed, for that second half.
        /// </summary>
        private static void OnSavedAs(object sender, DocumentSavedAsEventArgs e)
        {
            if (e == null) return;
            try
            {
                if (e.Status != RevitAPIEventStatus.Succeeded) return;
                var document = e.Document;
                string path = null;
                try { path = document == null ? null : document.PathName; }
                catch (Exception) { path = null; }
                var key = HeronMadeModels.Key(path);
                if (key.Length == 0) return;

                bool free;
                var made = _policy != null
                    && OriginOf(document) == HeronRunPolicy.Origin.CreatedByJob
                    && NewFileAt.TryGetValue(key, out free) && free;

                if (made)
                {
                    HeronMadeModels.Record(_chat, path);
                    _log("Run guard recorded '" + Title(document) + "' as a test model made in chat "
                         + HeronConversation.Short(_chat) + " - saved where no file was.");
                }
                else
                {
                    HeronMadeModels.Forget(path);
                }
            }
            catch (Exception failure)
            {
                _log("Run guard could not read a finished Save As: " + failure.Message);
            }
        }

        private static void OnSynchronizing(object sender, DocumentSynchronizingWithCentralEventArgs e)
        {
            Judge(HeronRunPolicy.Act.Sync, e);
        }

        private static void OnFileExporting(object sender, FileExportingEventArgs e)
        {
            Judge(HeronRunPolicy.Act.Export, e);
        }

        private static void OnViewExporting(object sender, ViewExportingEventArgs e)
        {
            Judge(HeronRunPolicy.Act.ExportView, e);
        }

        private static void OnPrinting(object sender, DocumentPrintingEventArgs e)
        {
            Judge(HeronRunPolicy.Act.Print, e);
        }

        /// <summary>
        /// Something is about to leave a model. Cancel it if the policy says
        /// so - and ONLY after asking Revit whether it can be: Cancel() on an
        /// event that is not cancellable throws.
        ///
        /// FAILS TOWARDS THE WARNING. An event that cannot be cancelled, or a
        /// cancel that throws, is recorded as NOT stopped, so the refusal says
        /// it may have happened. Saying "stopped" without Revit confirming it
        /// is the sentence this repository has had to take back before.
        /// </summary>
        private static void Judge(HeronRunPolicy.Act act, RevitAPIPreDocEventArgs e)
        {
            var policy = _policy;
            if (policy == null || e == null) return;

            Document document = null;
            try { document = e.Document; }
            catch (Exception) { document = null; }

            if (!policy.Cancels(act, OriginOf(document), _heronExports > 0)) return;

            var cancelled = false;
            try
            {
                if (e.Cancellable)
                {
                    e.Cancel();
                    cancelled = e.IsCancelled();
                }
            }
            catch (Exception failure)
            {
                _log("Run guard could not cancel " + act + ": " + failure.Message);
                cancelled = false;
            }

            var title = Title(document);
            policy.Stopped(act, title, cancelled);
            _log("Run guard " + (cancelled ? "cancelled" : "could NOT cancel") + " " + act
                 + " of '" + title + "' during " + policy.Operation + ".");
        }

        /// <summary>
        /// A new document. EITHER A FILE THE JOB STARTED - refused below
        /// Admin - OR A FAMILY THE PROJECT ALREADY HOLDS, opened with
        /// EditFamily, which Revit 2024.3 reports here too, untitled
        /// (5b-1091). The policy tells them apart from the job's code; a
        /// document whose kind cannot be read is the file the job started.
        /// </summary>
        private static void OnCreated(object sender, DocumentCreatedEventArgs e)
        {
            var policy = _policy;
            if (policy == null || e == null) return;

            try
            {
                if (e.Status != RevitAPIEventStatus.Succeeded) return;
                var document = e.Document;
                if (document == null) return;

                bool family;
                try { family = document.IsFamilyDocument; }
                catch (Exception) { family = false; }

                if (policy.FromEditFamily(family))
                {
                    EditedByJob.Add(document);
                    _log("Run guard took a new family document as one EditFamily opened during "
                         + policy.Operation + " - the job's code calls EditFamily and starts no document.");
                    return;
                }

                CreatedByJob.Add(document);
                if (policy.Created(Title(document)))
                {
                    _log("Run guard refused a new document, '" + Title(document) + "', during "
                         + policy.Operation + ".");
                }
            }
            catch (Exception failure)
            {
                _log("Run guard could not read a new document: " + failure.Message);
            }
        }

        private static void OnOpened(object sender, DocumentOpenedEventArgs e)
        {
            var policy = _policy;
            if (policy == null || e == null) return;

            try
            {
                if (e.Status != RevitAPIEventStatus.Succeeded) return;
                var title = Title(e.Document);
                policy.Opened(title);
                _log("Run guard saw '" + title + "' open during " + policy.Operation + ".");
            }
            catch (Exception failure)
            {
                _log("Run guard could not read an opened document: " + failure.Message);
            }
        }

        /// <summary>
        /// A transaction committed, undone or redone somewhere. Raised AFTER
        /// the fact, so nothing here can stop it: a change to another open
        /// model is recorded, and the job that made it is refused and rolled
        /// back in the model it ran in.
        ///
        /// A ROLLBACK IS NOT A CHANGE - nothing was kept - so it is passed
        /// over; that includes Heron's own group rolling back.
        ///
        /// IT FAILS QUIETLY, unlike Judge, and on purpose: an event it cannot
        /// read can be recorded only as a change to a model nobody can name,
        /// and a refusal telling a modeller to go and look at "another model"
        /// that may never have been touched is a false alarm with an
        /// instruction in it. The log keeps the failure.
        /// </summary>
        private static void OnChanged(object sender, DocumentChangedEventArgs e)
        {
            var policy = _policy;
            if (policy == null || e == null) return;

            try
            {
                var operation = e.Operation;
                if (operation == UndoOperation.TransactionRolledBack
                    || operation == UndoOperation.TransactionGroupRolledBack)
                {
                    return;
                }

                var document = e.GetDocument();
                if (!policy.IsElsewhere(OriginOf(document), IsTarget(document))) return;

                var title = Title(document);
                policy.ChangedElsewhere(title, e.GetTransactionNames());
                _log("Run guard saw '" + title + "' change during " + policy.Operation
                     + " - another open model, which no rollback of Heron's reaches.");
            }
            catch (Exception failure)
            {
                _log("Run guard could not read a change: " + failure.Message);
            }
        }

        // ------------------------------------------------------------- helpers

        private static void ListenForViewExports(UIApplication app)
        {
            if (_viewExports != null) return;

            // A run guard that cannot hear view exports still hears FileExporting,
            // which every Document.Export raises. Refusing every job over the
            // narrower of the two would be the guard costing Heron everything,
            // so it is logged and the rest stands.
            try
            {
                var application = app.Application;
                application.ViewExporting += OnViewExporting;
                _viewExports = application;
            }
            catch (Exception failure)
            {
                _log("Run guard cannot listen for view exports: " + failure.Message);
            }
        }

        /// <summary>
        /// Every background document the job left open, closed WITHOUT
        /// saving - one it opened or started itself, never one that was open
        /// when it began.
        ///
        /// KEPT: a linked model, which belongs to its host; and anything a
        /// window shows - OpenAndActivateDocument opens one on purpose, and
        /// closing what a person may be looking at is the one mistake here
        /// that loses somebody's work. A document whose windows cannot be
        /// counted is kept for the same reason.
        ///
        /// Close(false) discards only what the job did to a file it opened;
        /// the file on disk is as it was. That is save-document's rule -
        /// "nothing unsaved is ever closed" - kept, because nothing of the
        /// modeller's is in a document they never had open.
        /// </summary>
        private static void CloseLeftovers(UIApplication app, HeronRunPolicy policy)
        {
            var leftovers = new List<Document>();
            foreach (Document open in app.Application.Documents)
            {
                if (open == null || Contains(OpenAtStart, open)) continue;

                bool linked;
                try { linked = open.IsLinked; }
                catch (Exception) { linked = true; }
                if (linked || ShownInAWindow(open)) continue;

                leftovers.Add(open);
            }

            // Collected first, closed after: closing one changes the very
            // collection the loop above walks.
            foreach (var document in leftovers)
            {
                var title = Title(document);
                try
                {
                    if (document.Close(false))
                    {
                        policy.Closed(title);
                        _log("Run guard closed '" + title + "' unsaved - " + policy.Operation
                             + " left it open in the background, and no window showed it.");
                    }
                    else
                    {
                        policy.CouldNotClose(title, "Revit declined to close it");
                        _log("Run guard could not close '" + title + "': Revit declined.");
                    }
                }
                catch (Exception failure)
                {
                    policy.CouldNotClose(title, failure.Message);
                    _log("Run guard could not close '" + title + "': " + failure.Message);
                }
            }
        }

        private static bool ShownInAWindow(Document document)
        {
            try
            {
                var views = new UIDocument(document).GetOpenUIViews();
                return views != null && views.Count > 0;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>
        /// Where a document came from. One Heron cannot place - no document
        /// on the event at all - is the protected kind, never the job's own.
        /// </summary>
        private static HeronRunPolicy.Origin OriginOf(Document document)
        {
            if (document == null || Contains(OpenAtStart, document))
                return HeronRunPolicy.Origin.OpenAtStart;
            if (Contains(CreatedByJob, document))
                return HeronRunPolicy.Origin.CreatedByJob;
            if (Contains(EditedByJob, document))
                return HeronRunPolicy.Origin.EditedByJob;
            return HeronRunPolicy.Origin.OpenedByJob;
        }

        private static bool IsTarget(Document document)
        {
            return _target != null && Same(_target, document);
        }

        private static bool Contains(List<Document> documents, Document document)
        {
            foreach (var one in documents)
            {
                if (Same(one, document)) return true;
            }
            return false;
        }

        /// <summary>
        /// Document.Equals - declared on Document itself in every release, so
        /// two handles on one model compare equal. Guarded, because a document
        /// the job has since closed is no longer a valid object to ask.
        /// </summary>
        private static bool Same(Document one, Document other)
        {
            if (one == null || other == null) return false;
            try { return one.Equals(other); }
            catch (Exception) { return false; }
        }

        private static string Title(Document document)
        {
            if (document == null) return null;
            try { return document.Title; }
            catch (Exception) { return null; }
        }

        private static void Forget()
        {
            _policy = null;
            _target = null;
            _chat = null;
            NewFileAt.Clear();
            OpenAtStart.Clear();
            CreatedByJob.Clear();
            EditedByJob.Clear();
        }
    }
}
