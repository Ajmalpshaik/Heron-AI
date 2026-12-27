// Heron-Agent:  HERON-REVIT-APP-003
// Heron-Step:   2
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using Autodesk.Revit.UI;
using Heron.Bridge;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The thread hop. Everything Heron will ever do to a model passes through
    /// this one class, which is why it is small and why it is worth reading.
    ///
    /// THE CONSTRAINT (docs/03 section 4): the Revit API can only be called on
    /// Revit's own thread, inside an API context. The bridge listens on
    /// background threads and the AI host is a separate process entirely.
    /// Neither may touch a model. So a request is queued, an ExternalEvent is
    /// raised, and Revit runs the handler when it is ready.
    ///
    ///     listener thread            Revit main thread
    ///     ---------------            -----------------
    ///     enqueue job
    ///     Raise()             --->   (when Revit is idle)
    ///     wait for start             Execute() drains the queue
    ///     wait for finish            runs the operation IN context
    ///     read the answer     <---   publishes the answer
    ///
    /// ONE event, ONE queue, ONE handler - D-09. Not one per operation: Revit
    /// has a limited appetite for registered external events, and a single
    /// queue is what makes ordering and timeouts tractable at all.
    ///
    /// THE TWO WAITS ARE DIFFERENT QUESTIONS, and conflating them produces the
    /// worst error message in the system:
    ///
    ///   * Did Revit ever pick this up?  If not, Revit is busy - a dialog is
    ///     open, or the user is mid-command. Raise() is a request, not a
    ///     guarantee, and this is the normal, expected answer. Short wait.
    ///
    ///   * Having started, did it finish?  If not, the work itself is slow.
    ///     Saying "Revit is busy" here would be a lie, and would invite the
    ///     user to retry something already running. Longer wait.
    ///
    /// Both stay below the client's own deadline, so the bridge is what
    /// answers. A client that gives up first can only say "no reply", which
    /// tells the user nothing about what to do next.
    /// </summary>
    internal sealed class RevitDispatcher : IExternalEventHandler
    {
        private readonly Queue<RevitJob> _queue = new Queue<RevitJob>();
        private readonly object _queueLock = new object();
        private readonly TimeSpan _busyTimeout;
        private readonly TimeSpan _operationTimeout;

        /// <summary>
        /// The extra wait for a job that has asked the modeller to keep or
        /// discard a DRAFT's change (D-119). See AwaitingModeller.
        /// </summary>
        private readonly TimeSpan _askTimeout;

        /// <summary>
        /// The job Revit's thread is running now, so code deep inside it can
        /// say "I am waiting for a person" without being handed the job.
        ///
        /// [ThreadStatic] ON PURPOSE: only Revit's own thread runs a job, so
        /// only that thread ever finds one here. A call from anywhere else
        /// finds null and changes nothing, which is the safe answer.
        /// </summary>
        [ThreadStatic]
        private static RevitJob _running;

        /// <summary>
        /// One rollback the job Revit's thread is running asked for, and what
        /// the rollback check found - called by RevitFragment.RollBackAndCheck,
        /// the one place a group is rolled back. Anywhere no job is running it
        /// changes nothing. 5b row 1559.
        /// </summary>
        internal static void NoteRollback(bool held, bool reported)
        {
            var job = _running;
            if (job != null) job.NoteRollback(held, reported);
        }

        /// <summary>
        /// The workflow id of the job Revit's thread is running now - the id
        /// its run record carries - or null anywhere else. Read by the keep,
        /// so the undo guard knows WHICH RUN kept a change, and the Activity
        /// pane's Undo is sent only for the run its button sits beside (row
        /// 5b-1741). Null is no run, and the pane is refused for it.
        /// </summary>
        internal static string RunningWorkflow
        {
            get
            {
                var job = _running;
                return job == null ? null : job.WorkflowId;
            }
        }

        /// <summary>
        /// Whether the job Revit's thread is running now came in by the
        /// Activity pane's own door (DispatchFromPane) - false for a job the
        /// pipe queued, and false anywhere no job is running, so whatever asks
        /// it fails closed. The one operation only the pane may ask for, its
        /// Undo button (row 5b-1741), is answered only when this is true.
        /// </summary>
        internal static bool RunningFromPane
        {
            get
            {
                var job = _running;
                return job != null && job.FromPane;
            }
        }

        /// <summary>
        /// The banner of the job running now, for the same reason as _running:
        /// AwaitingModeller has to move it out of the way of the box, and the
        /// box's code is never handed the dispatcher (D-126).
        /// </summary>
        [ThreadStatic]
        private static HeronActivityBanner _runningBanner;

        private readonly Action<string> _log;
        private readonly string _session;

        /// <summary>
        /// What Revit SHOWS while this is happening - HERON-REVIT-UI-022.
        ///
        /// It belongs here rather than deeper in because this class is the one
        /// place that knows both halves of a request: the moment before Revit
        /// is asked, and the moment it is done. Anything further in runs on
        /// the blocked thread and could not raise a banner in time; anything
        /// further out does not know when the work truly ends.
        /// </summary>
        private readonly HeronActivityBanner _banner;

        /// <summary>
        /// The name of the model Revit last had in front, for the banner
        /// to announce BEFORE the work starts.
        ///
        /// It has to be cached, and the reason is the same constraint
        /// this whole class exists for: Begin runs on a listener thread,
        /// where the Revit API may not be touched, so the document cannot
        /// be asked for at the moment it is needed. What is cached is a
        /// STRING and never a Document - a held Document goes stale the
        /// moment the model closes and is the thing the conventions
        /// forbid outright; a name is inert and the worst it can be is
        /// out of date.
        ///
        /// Two things keep it honest. Revit pushes every document switch
        /// in through NoteActiveModel as it happens, and every finished
        /// job overwrites it with the model the work actually reported.
        /// It is read and written from several threads, so every access
        /// goes through _modelLock.
        ///
        /// IT USED TO MOVE WITH Volatile AND ONE Interlocked.CompareExchange,
        /// and that one comparison was the defect: CompareExchange on a
        /// reference type matches by REFERENCE, never by value, while
        /// ForgetActiveModel's own docstring says it compares the names. The
        /// two strings are always distinct instances in practice and one
        /// provably so - the name written at line 320 below is parsed out of
        /// JSON, a fresh allocation every time - so after any job has run,
        /// the clear could not fire at all. A lock is what makes a
        /// read-compare-write atomic AND by value; a second Interlocked form
        /// would not. FRAGMENT-ISSUES section 5b, row 18.
        /// </summary>
        private readonly object _modelLock = new object();
        private string _activeModel;

        private ExternalEvent _event;

        // How many jobs Revit's thread is inside right now - 0 or 1, since
        // there is one thread. Read by the stop on a listener thread, which
        // must not ask Revit, to say whether anything was there to stop.
        //
        // NOT _running, which names the job itself and is [ThreadStatic]:
        // only Revit's thread can see it, and the stop is answered on a
        // listener thread. This is a count, readable from any thread.
        private int _jobsInRevit;

        // WHETHER THE JOB IN REVIT HAS ASKED THE MODELLER - a Keep or Discard
        // box, a delete or close box, or a pick (row 5b-1991). 1 from
        // AwaitingModeller until that job ends, 0 otherwise. Read by Dispatch
        // on a listener thread, which must not ask Revit, so a second change
        // sent while the box is up is refused at once rather than queued
        // behind it. Static because AwaitingModeller is: there is one Revit
        // thread, and one job on it.
        private static int _modellerBeingAsked;

        // AND WHAT THAT JOB WAITS FOR NOW, for the words of that refusal: once
        // the box is answered or the pick is over there is no box to answer.
        // Set before the flag above is raised and cleared after it is lowered,
        // so it may be read as null and never as another job's.
        private static volatile HeronPersonWait _waitedOn;

        public RevitDispatcher(Action<string> log, string session, HeronActivityBanner banner)
        {
            _log = log ?? delegate { };
            _session = session;

            // A silent do-nothing banner rather than a null, so that every
            // call site below is a plain call. A cosmetic feature is not
            // worth a null check on the path that reaches the model.
            _banner = banner ?? new HeronActivityBanner(false, log);

            var config = HeronConfig.Load();
            _busyTimeout = TimeSpan.FromSeconds(
                Math.Max(1, config.GetInt("revit.busyTimeoutSeconds", 10)));
            _operationTimeout = TimeSpan.FromSeconds(
                Math.Max(1, config.GetInt("revit.operationTimeoutSeconds", 60)));

            // THE RUN CLOCK IS GIVEN THIS WAIT, NOT ITS OWN READING OF THE
            // KEY (D-129). It has to stop a fragment inside the time this
            // class waits, and two readings of heron.config can disagree once
            // the file is edited with Revit open.
            HeronRunClock.OperationLimit = _operationTimeout;
            _askTimeout = TimeSpan.FromSeconds(
                Math.Max(1, config.GetInt("revit.askTimeoutSeconds", 300)));
        }

        /// <summary>
        /// Revit's own thread, from inside a running job: the job is about to
        /// show the modeller a Keep or Discard box and wait for them (D-119).
        ///
        /// THE AWAITING-THE-MODELLER EXEMPTION. Dispatch gives up on a job
        /// that has not finished within revit.operationTimeoutSeconds and
        /// answers "still running" - right for slow work, wrong for a person
        /// reading their model before they choose. A job marked here is given
        /// revit.askTimeoutSeconds more before the caller stops waiting.
        ///
        /// It only ever LENGTHENS a wait, and only for the job running now.
        /// It cannot shorten one, start one, or answer the box.
        ///
        /// AND THE LEASE IS HELD FOR THE JOB'S OWN CLIENT until the job ends -
        /// row 5b-1745. The bridge claims it once, as the request arrives, and
        /// this wait can outlast it (bridge.leaseMinutes, 5 as installed,
        /// against up to busy + operation + ask timeouts, over six minutes), so
        /// a chat with another client id could take this Revit while the box
        /// was up. Held only if that client holds it now - HeronLease.Hold
        /// takes nothing - and ended in Execute as the job returns, after
        /// which the lease runs on and ends exactly as it always has.
        /// </summary>
        internal static void AwaitingModeller()
        {
            var job = _running;
            if (job != null) job.Person.KeepBoxUp();
            WaitForThePerson();
        }

        /// <summary>
        /// Revit's own thread: the box that was up is gone. `yes` only when the
        /// press is acted on. From here a caller that stops waiting is not told
        /// the box is open - row 5b-2376, HeronPersonWait.
        /// </summary>
        internal static void ModellerAnswered(bool yes)
        {
            var job = _running;
            if (job != null) job.Person.Answered(yes);
        }

        /// <summary>What every wait for a person needs - see AwaitingModeller.</summary>
        private static void WaitForThePerson()
        {
            var job = _running;
            if (job != null)
            {
                job.MarkAskedModeller();
                job.HoldLease();
                _waitedOn = job.Person;
                Interlocked.Exchange(ref _modellerBeingAsked, 1);
            }

            // AND THE BANNER STEPS ASIDE (D-126). It is Topmost, so it would
            // sit over the box it is waiting on; Execute brings it back the
            // moment the job returns, before it says how the job ended.
            var banner = _runningBanner;
            if (banner != null) banner.StepAside(true);
        }

        /// <summary>
        /// Revit's own thread, from inside a running job: the job is about to
        /// ask the modeller whether to delete what it would delete - D-142.
        /// The same longer wait as AwaitingModeller, and the caller is told,
        /// if it stops waiting first, that nothing is deleted.
        /// </summary>
        internal static void AwaitingDeleteAnswer()
        {
            var job = _running;
            if (job != null) job.Person.DeleteBoxUp();
            WaitForThePerson();
        }

        /// <summary>
        /// Revit's own thread, from inside a running job: the job is about to
        /// ask the modeller whether to close a test model without saving it -
        /// D-230. The same longer wait as AwaitingModeller, and the caller is
        /// told, if it stops waiting first, that nothing is closed.
        /// </summary>
        internal static void AwaitingCloseAnswer()
        {
            var job = _running;
            if (job != null) job.Person.CloseBoxUp();
            WaitForThePerson();
        }

        /// <summary>
        /// Revit's own thread, from inside a running job: the job runs a card
        /// that waits for the modeller to click in Revit - Revit's own pick,
        /// declared on the card as `waitsForModeller` (Q-86, decided
        /// 2026-11-15). The same longer wait as AwaitingModeller, and the same
        /// banner stepping aside - it is Topmost over the middle of Revit's
        /// window, which is where the click is likely to be - and the caller is
        /// told, if it stops waiting first, in words about the click rather
        /// than about Keep or Discard.
        /// </summary>
        internal static void AwaitingClick()
        {
            var job = _running;
            if (job != null) job.Person.ClickAwaited();
            WaitForThePerson();
        }

        /// <summary>
        /// Revit's own thread: the pick is over, by a click or by Esc. From
        /// here a caller that stops waiting is told the job is still running,
        /// never to click or to press Esc - the rule of row 5b-2376, what is
        /// open NOW. Told as the card's script returns: Revit does not say that
        /// its pick ended, so a card that went on working after the click would
        /// still be told as waiting for one. The one card that picks does not.
        /// </summary>
        internal static void ClickOver()
        {
            var job = _running;
            if (job != null) job.Person.ClickOver();
        }

        /// <summary>
        /// How long the modeller still has to press Delete for it to be kept,
        /// read when the delete box goes up - D-142. Null when no job is
        /// running on this thread, so no deadline is known; zero or less once
        /// the caller has stopped waiting or the time is up.
        /// </summary>
        internal static TimeSpan? TimeToAnswer()
        {
            var job = _running;
            return job == null ? (TimeSpan?)null : job.TimeToAnswer();
        }

        /// <summary>
        /// Must be called from Revit's own thread, during OnStartup. Creating
        /// an ExternalEvent from a background thread is not valid.
        /// </summary>
        public void Register()
        {
            _event = ExternalEvent.Create(this);
            _registered = this;
        }

        // The dispatcher this add-in registered, for a Revit event heard outside
        // a job - a Save As by hand (FrontRenamed). There is one per Revit.
        private static volatile RevitDispatcher _registered;

        /// <summary>Revit's own thread, from the document-saved-as handler - see NoteFrontAgain.</summary>
        internal static void FrontRenamed(UIApplication app)
        {
            var dispatcher = _registered;
            if (dispatcher != null) dispatcher.NoteFrontAgain(app);
        }

        public string GetName()
        {
            return "Heron";
        }

        /// <summary>
        /// Revit's own thread, from the view-activated handler: the model
        /// in front has changed.
        ///
        /// This is what makes the name right on the FIRST job of a chat,
        /// rather than only from the second onwards - without it the
        /// cache is empty until some job has already been announced
        /// unnamed, and the first job is the one a person is most likely
        /// to be watching.
        ///
        /// Null is accepted and stored: closing the last model leaves
        /// Revit on its start screen, and an empty name is the truth
        /// there. Naming a model that is no longer open would be worse
        /// than naming none.
        /// </summary>
        public void NoteActiveModel(string title, string key = null)
        {
            lock (_modelLock)
            {
                _activeModel = string.IsNullOrEmpty(title) ? null : title;
                // The same title for the bridge's lease-free `info` (5b-1470 c),
                // and the model's key beside it, for who holds it (5b-1645).
                BridgeActiveModel.Title = _activeModel;
                BridgeActiveModel.Key = _activeModel == null ? null : key;
            }
        }

        /// <summary>
        /// Revit's own thread, from the document-closing handler: this
        /// model is going away.
        ///
        /// Closing the LAST model activates no other view, so nothing
        /// else would ever clear the name - and the banner would go on
        /// announcing a document nobody has open, while the operation
        /// underneath answered that there is no model at all. Two halves
        /// of one card contradicting each other is worse than a card
        /// naming nothing.
        ///
        /// Cleared only when the model closing IS the one being named.
        /// Closing a background model while working in another must
        /// leave the foreground name alone. The names were compared to
        /// tell those two apart, and two open files can share one (row
        /// 5b-2399), so the keys are: KEY is the closing model's, FRONT the
        /// key of the one in front as it is NOW - read by the caller, since
        /// a remembered one can be from before a save. No FRONT: by the
        /// names, as before.
        /// </summary>
        public void ForgetActiveModel(string title, string key = null, string front = null)
        {
            if (string.IsNullOrEmpty(title)) return;
            var closesFront = string.IsNullOrEmpty(front) || string.Equals(front, key, StringComparison.Ordinal);

            // BY VALUE. The same API is used correctly forty lines below -
            // TakeBannerEnd compares an int, where CompareExchange means
            // exactly what it reads as. On a string it does not.
            lock (_modelLock)
            {
                // The banner has only a name: kept while the model that stays
                // in front has the same one.
                var staysNamed = !closesFront
                    && string.Equals(BridgeActiveModel.Title, title, StringComparison.Ordinal);
                if (!staysNamed && string.Equals(_activeModel, title, StringComparison.Ordinal))
                    _activeModel = null;

                // THE BRIDGE'S OWN TITLE IS COMPARED ON ITS OWN. The banner's
                // name is overwritten by whichever model a job ran in, which
                // may be one behind the front; the bridge's is always the
                // front's. One comparison for both left the closed model's name
                // in `info` after a job in another one.
                if (closesFront && string.Equals(BridgeActiveModel.Title, title, StringComparison.Ordinal))
                {
                    BridgeActiveModel.Title = null;
                    BridgeActiveModel.Key = null;
                }
            }
        }

        /// <summary>
        /// Revit's own thread, as a job ends and after a save: the model in
        /// front, read again by the name it has NOW.
        ///
        /// A SAVE AS RENAMES THE MODEL AND ACTIVATES NO VIEW, so NoteActiveModel
        /// was never told of it: the bridge's `info` went on giving the old
        /// name, and the next change was refused once with "Project1 is in
        /// front in Revit now", about a model no longer open (row 5b-2327).
        ///
        /// Read before the job's answer is handed back, so the chat's next
        /// request already meets the new name. Never throws: a name is not
        /// worth a job's answer.
        /// </summary>
        private void NoteFrontAgain(UIApplication app)
        {
            try
            {
                var doc = RevitOperations.ActiveDocument(app);
                var title = doc == null ? null : doc.Title;
                var key = doc == null ? null : RevitOperations.DocumentKey(doc);
                lock (_modelLock)
                {
                    // The banner's name follows only when it named the front
                    // model by its old name; a job's own model is left alone.
                    if (string.Equals(_activeModel, BridgeActiveModel.Title, StringComparison.Ordinal))
                        _activeModel = string.IsNullOrEmpty(title) ? null : title;
                    BridgeActiveModel.Title = title;
                    BridgeActiveModel.Key = string.IsNullOrEmpty(title) ? null : key;
                }
            }
            catch (Exception ex)
            {
                _log("Could not read which model is in front: " + ex.Message);
            }
        }

        /// <summary>
        /// Set by DispatchFromPane on ITS OWN calling thread, for the length of
        /// one call into Dispatch, and taken by Dispatch as it starts - so the
        /// job Dispatch queues on that thread is the pane's (row 5b-1741).
        /// [ThreadStatic] ON PURPOSE: a bridge listener thread never sets it,
        /// so no request off the pipe can be marked the pane's, whatever it says.
        /// </summary>
        [ThreadStatic]
        private static bool _paneDoor;

        /// <summary>
        /// THE ACTIVITY PANE'S DOOR (D-163) - Dispatch itself, so the same
        /// queue, event, gate and audit trail, called in-process by the pane from
        /// a background thread and by nothing else: HeronApplication hands it to
        /// the pane, and the bridge is given Dispatch.
        ///
        /// A JOB QUEUED THROUGH HERE IS MARKED THE PANE'S, and the mark is the
        /// job's - handed to its constructor, never read from the request's text.
        /// So the one operation only the pane may ask for, the modeller's own
        /// Undo (`undo_from_pane`, row 5b-1741), cannot be asked for over the
        /// pipe by any request, whatever it carries: a chat's, an older client's
        /// with no conversation, or one written by hand.
        /// </summary>
        internal string DispatchFromPane(string request)
        {
            _paneDoor = true;
            try
            {
                return Dispatch(request);
            }
            finally
            {
                _paneDoor = false;
            }
        }

        /// <summary>
        /// Called on a bridge listener thread. Hands the work to Revit and
        /// waits for it, without ever touching the Revit API here.
        ///
        /// THE PIPE'S DOOR, AND THE PANE'S THROUGH DispatchFromPane: a job
        /// queued here is the pane's only when that door marked this thread.
        /// </summary>
        public string Dispatch(string request)
        {
            // WHICH DOOR - taken once, at the start, and cleared, so it is this
            // one request's and never a later one's on the same thread.
            var fromPane = _paneDoor;
            _paneDoor = false;

            var op = Json.ReadString(request, "op");

            // THE STOP IS ANSWERED HERE, BEFORE THE QUEUE - D-129. It exists
            // for the moment Revit's thread is held by a job that will not
            // end, and anything queued would wait behind that very job. So it
            // never touches the Revit API and never waits: it sets the flag
            // the running fragment's next check reads, and answers.
            //
            // A SECOND PLACE OUTSIDE THE GATE, and the only one that RUNS
            // anything. Gate runs on Revit's thread inside Execute, so nothing
            // answered here reaches it - the same bypass BridgeServer's ping,
            // info and release have. It is safe for the reason theirs is:
            // `stop` is declared Read, changes no model, and the gate would have
            // let it through. (The refusal of an undeclared name below runs
            // nothing: it is the gate's own first answer, given early.)
            // tests/test_tool_registry.py names what Dispatch answers itself
            // and fails on a second name, so adding one is a conversation.
            //
            // AFTER THE LEASE, which BridgeServer has already claimed: only
            // the chat that holds this Revit can stop it - from a second pipe
            // while its first waits on the job (the bridge client's `stop`,
            // with that chat's HERON_CLIENT_ID). Another chat is refused
            // `session_in_use` before it gets here, as for anything else.
            //
            // AND IT MUST NAME THIS REVIT - Q-71, decided 2026-11-15. A Revit
            // nobody holds grants the lease to any client id, so a stop that
            // names nothing stopped another chat's idle Revit until it was
            // restarted (row 5b-1094). `stop_session` carries the session it
            // is for; `stop`, the old name, names none and is refused here,
            // before the queue, so its refusal never waits behind a job.
            if (op == "stop" || op == "stop_session") return AnswerStop(op, request);

            // AN OPERATION THIS ADD-IN DOES NOT KNOW IS REFUSED HERE, BEFORE THE
            // BANNER AND THE QUEUE - row 5b-1742. It used to be refused only by
            // the gate, inside Execute, on Revit's thread: so while a job held
            // that thread it waited behind it, the banner went up for it, and
            // the answer was revit_busy - "a dialog may be open" - where an
            // idle Revit answered unknown_op. A name a newer client sends to
            // this add-in is the case that matters: it is told the truth at
            // once, whatever Revit is doing.
            //
            // FROM THE TOOL REGISTRY ALONE. It is plain data in Heron.Core,
            // safe on this thread; no Revit API is touched here and nothing is
            // queued. The words are the gate's own, from one place
            // (HeronOperationRegistry.Unknown), so a busy Revit and an idle one
            // cannot say it two ways. NOT A WAY ROUND THE GATE: it only ever
            // refuses, and the gate refuses the same name - its check stays, the
            // second of two, for a door that reaches Run some other way. A
            // DECLARED operation goes on exactly as before.
            if (!HeronOperationRegistry.IsDeclared(op))
            {
                RecordRefusal(HeronIdentity.NewWorkflowId(), request, "unknown_op");
                return Json.Error("unknown_op", HeronOperationRegistry.Unknown(op));
            }

            // A SECOND CHANGE WHILE THE MODELLER IS BEING ASKED IS REFUSED
            // HERE, BEFORE THE BANNER AND THE QUEUE - row 5b-1991. Five changes
            // sent back-to-back came back two kept and three "discarded" that
            // nobody discarded. Whatever Revit does with a request raised
            // behind its own box, one box at a time is the rule: the job on
            // Revit's thread is waiting for a person, and a change queued
            // behind it would either wait out the busy timeout or, if Revit
            // ran it, put a second box over the first. Nothing is sent, so it
            // is `revit_busy` - NEVER_RAN, the chat sends it again once the
            // box is answered. Refused until that job ENDS, not only while the
            // box is up; the words say which of the two it is. Only a change:
            // a read changes nothing and is left to the busy wait as before.
            if (HeronOperationRegistry.Writes(op) && Volatile.Read(ref _modellerBeingAsked) == 1)
            {
                var waitedOn = _waitedOn;
                var now = waitedOn == null ? HeronPersonWait.Reply.StillRunning : waitedOn.Now;
                var open = HeronPersonWait.Open(now);
                RecordRefusal(HeronIdentity.NewWorkflowId(), request,
                              open ? "revit_busy_keep_box_open" : "revit_busy");
                return Json.Error("revit_busy", HeronPersonWait.Busy(now));
            }

            var raiser = _event;
            if (raiser == null)
            {
                return Json.Error("not_ready",
                    "Heron has not finished starting. Try again in a moment.");
            }

            var job = new RevitJob(request, HeronIdentity.NewWorkflowId(), fromPane);

            // D-142: THE LAST MOMENT A "DELETE" CAN STILL BE KEPT - the ask
            // timeout from now. This caller waits at least the operation
            // timeout on top of it once a box is up, so a Delete pressed by then
            // leaves the second run a whole operation timeout to finish in and
            // its answer reaches the chat. Counted from here, before Revit takes
            // the job, so it can only ever be early, never late.
            job.AnswerBy(Stopwatch.GetTimestamp() + (long)(_askTimeout.TotalSeconds * Stopwatch.Frequency));

            // THE BANNER GOES UP HERE, BEFORE Raise, AND THAT ORDER IS THE
            // WHOLE TRICK. Revit draws on the same thread it works on, so the
            // instant Execute starts nothing can be painted - a banner posted
            // any later would appear only once the work it announces is over.
            // Posting it first puts it in the queue ahead of the idle pass
            // that runs the ExternalEvent.
            //
            // AND BEFORE THE ENQUEUE, which is the half that was missing. A
            // queued job can be taken by an Execute already running for an
            // earlier Raise, so between the enqueue and this line the job
            // could be finished and ENDED before it had ever been begun. The
            // banner counts what is in flight, and a count that goes down
            // before it goes up leaves a banner over an idle Revit (D-56).
            //
            // The read/change word comes from the tool registry, looked up by
            // operation name (Golden Rule 19). Nothing in the request decides
            // it, so a write can never wear the reading colour.
            // The name is the last one Revit reported, not one asked for
            // here - there is no asking from this thread. Execute
            // replaces it with the model the work truly ran against, so a
            // switch made in the gap between these two lines and Revit
            // picking the job up is corrected when the banner settles
            // rather than left standing.
            string model;
            lock (_modelLock) { model = _activeModel; }
            _banner.Begin(DescribeJob(op, request), HeronOperationRegistry.Writes(op), model);

            lock (_queueLock) { _queue.Enqueue(job); }

            // ABANDONED ONLY IF REVIT HAS NOT TAKEN IT, in both places below.
            // The check and the start used to be two steps on two threads -
            // Execute asked IsAbandoned and then marked the job started - so a
            // wait that ran out between them reported "nothing was sent" for a
            // job Revit then ran. Behind a queue of other requests that wait
            // runs out far more often, because the busy clock starts at the
            // enqueue. One compare-and-swap now decides: whichever side moves
            // the job first wins, and the other follows what really happened.
            // FRAGMENT-ISSUES section 5b, row 458.
            var raised = true;
            try
            {
                raiser.Raise();
            }
            catch (Exception ex)
            {
                // An Execute already draining the queue for an earlier request
                // can still take this one; if it has, it is running - wait for
                // it like any other.
                if (job.TryAbandon())
                {
                    if (job.TakeBannerEnd())
                        _banner.End(false, "Revit would not take the request", -1, model);
                    return Json.Error("raise_failed", ex.Message);
                }
                raised = false;
            }

            if (raised && !job.WaitForStart(_busyTimeout) && job.TryAbandon())
            {
                // Revit never became idle. Abandoned, so the handler skips it
                // rather than doing work whose answer nobody is waiting for.
                RecordRefusal(job.WorkflowId, request, "revit_busy");

                // Execute will skip this one, so nobody else will lower the
                // banner. It is also the case the banner is worth the most:
                // the reason Revit did not take it is that something is open
                // ON SCREEN, which is where the person is already looking.
                if (job.TakeBannerEnd())
                    _banner.End(false, "Revit was busy - nothing was sent", -1, model);

                return Json.Error("revit_busy",
                    "Revit is busy and did not take the request. A dialog may be open, " +
                    "or a command may be running. Finish what is open in Revit and ask again.");
            }

            // THE MODELLER IS NOT A TIMEOUT (D-119). A job that put a Keep or
            // Discard box up is waiting for a person, so it gets the ask
            // timeout on top - asked AFTER the first wait ran out, because the
            // box can go up at any moment of it. So does a job running a card
            // that waits for a click (Q-86, AwaitingClick): the same person,
            // the same wait.
            var finished = job.WaitForFinish(_operationTimeout)
                || (job.AskedModeller && job.WaitForFinish(_askTimeout));

            // D-142: from here no Delete in the box is kept - see AnswerBy.
            if (!finished) job.CallerGone();

            // WHAT THE JOB WAITS FOR NOW, read once and after CallerGone - never
            // whether a box was ever shown (row 5b-2376): once Delete has been
            // pressed in time, the delete can still be kept.
            var waiting = job.Person.Now;
            var seconds = _operationTimeout.TotalSeconds.ToString(CultureInfo.InvariantCulture);

            if (!finished && waiting == HeronPersonWait.Reply.DeleteBox)
            {
                // THE DELETE BOX IS STILL OPEN, and it decides nothing any
                // more: whatever the modeller presses there, nothing is deleted.
                RecordRefusal(job.WorkflowId, request, "awaiting_delete_answer");
                return Json.Error("awaiting_delete_answer", HeronPersonWait.Words(waiting, seconds));
            }

            if (!finished && waiting == HeronPersonWait.Reply.CloseBox)
            {
                // D-230: THE CLOSE BOX IS STILL OPEN, and it decides nothing any
                // more - a Close pressed after Heron stopped waiting closes nothing.
                RecordRefusal(job.WorkflowId, request, "awaiting_close_answer");
                return Json.Error("awaiting_close_answer", HeronPersonWait.Words(waiting, seconds));
            }

            if (!finished && waiting == HeronPersonWait.Reply.Click)
            {
                // REVIT IS STILL IN ITS PICK, waiting for a click or Esc (Q-86),
                // and the caller stops waiting. The pick goes on: a click made
                // now reaches the tool, and its answer reaches nobody, so the
                // modeller is told to end it rather than to make it. Not Keep
                // or Discard's words - no box is open, and nothing is kept.
                RecordRefusal(job.WorkflowId, request, "awaiting_click");
                return Json.Error("awaiting_click",
                    "Revit is still waiting for you to click in Revit, and Heron has stopped " +
                    "waiting for the click, so a click made now reaches no chat. Press Esc in " +
                    "Revit to end the wait, and ask again once you are ready at Revit. Do not " +
                    "ask again while Revit is still waiting.");
            }

            if (!finished && waiting == HeronPersonWait.Reply.KeepBox)
            {
                // The box is still open in Revit, and it still decides. This
                // caller stops waiting; whatever the modeller presses stands,
                // and the banner comes down when they do.
                //
                // NOTHING HERE SAYS THE RUN IS NOT RECORDED - it is (issue
                // #934). When the box is answered the job ends on Revit's
                // thread and RunRecord writes its record with the request's
                // name in it (D-161); the server's line under this answer says
                // where to read it.
                //
                // AND IT CARRIES THE RUN'S WORKFLOW ID, the key that record is
                // written under, so the chat has something to hand
                // heron_run_record once the box is answered. It carried none
                // until 2026-11-20 (FRAGMENT-ISSUES 5b row 1159).
                RecordRefusal(job.WorkflowId, request, "awaiting_modeller");
                return Json.Error("awaiting_modeller",
                    "Revit is still waiting for you to choose Keep or Discard, and Heron " +
                    "has stopped waiting for the answer. Whatever you press in Revit stands - " +
                    "Discard puts the model back exactly as it was. " +
                    "Do not repeat the request while the box is open.",
                    Json.Str("workflow", job.WorkflowId));
            }

            if (!finished)
            {
                // It IS running - Revit picked it up. Calling this "busy"
                // would invite a retry of something already in progress.
                //
                // A FRAGMENT SHOULD NOT GET HERE ANY MORE (D-129). The run
                // clock stops one, rolled back, a margin inside this wait, so
                // its answer arrives first. What still does: an operation
                // that is not a fragment, a fragment inside one long Revit API
                // call - a Regenerate, a LoadFamily, an export - which no
                // check can interrupt, and a rollback that took longer than
                // the margin. Nothing from here can interrupt any of those.
                //
                // THE BANNER IS DELIBERATELY LEFT UP. This caller has stopped
                // waiting; the work has not stopped, and Revit is still frozen
                // because of it. Execute lowers it when the job genuinely
                // ends, which is the only honest moment - and until then the
                // screen keeps saying what the freeze is.
                //
                // WITH THE RUN'S WORKFLOW ID, as awaiting_modeller's: when the
                // job ends, RunRecord writes its record under it (5b row 1159).
                //
                // AND SO IS A YES BEING CARRIED OUT - Delete, Close or Keep
                // pressed in time (row 5b-2376). The same code, so a chat side
                // of any age waits and does not ask again; the words say which
                // press it was, and that how it ended is not known yet.
                RecordRefusal(job.WorkflowId, request, "still_running");
                return Json.Error("still_running", HeronPersonWait.Words(waiting, seconds),
                    Json.Str("workflow", job.WorkflowId));
            }

            return job.Response;
        }

        /// <summary>
        /// The `stop` operation, on a listener thread: Heron stops, and a
        /// fragment Revit is running stops at its next check - D-129.
        ///
        /// IT SAYS WHAT IT CAN AND CANNOT REACH. The flag is read by the run
        /// clock inside a fragment's loops and calls, so a fragment stops
        /// within one pass and is rolled back; a single long Revit API call
        /// is not a fragment's loop and finishes first. Saying so is the same
        /// rule HeronStop opens with: a stop believed to be an abort is worse
        /// than none, because the user stops reaching for Ctrl+Z.
        ///
        /// RECORDED, like every refusal, because "who stopped Heron, and was
        /// anything running" is a question the trail will be asked.
        ///
        /// IT STOPS ONLY THE REVIT IT NAMES - Q-71, decided 2026-11-15 on the
        /// owner's delegation. A stop lasts until Revit restarts (D-130), so
        /// one that named nothing was a broadcast: on 2026-10-18 a stop meant
        /// for one Revit stopped another chat's idle one (row 5b-1094). So the
        /// request is `stop_session`, carrying the session as this add-in names
        /// itself - release and process id, `_session` - compared exactly. A
        /// `stop` (the name before, which carried none), a `stop_session` that
        /// names no session and one that names another Revit are each refused
        /// with nothing stopped, recorded, and the refusal names this Revit so
        /// the caller can choose it. A NEW NAME rather than a field added to
        /// `stop`: an add-in from before this stops on `stop` whatever else
        /// the request carries, and answers unknown_op to a name it does not
        /// know - so it fails safe, as `undo_guarded` did (row 5b-1604).
        /// </summary>
        private string AnswerStop(string op, string request)
        {
            var named = op == "stop_session" ? Json.ReadString(request, "session") : null;
            if (string.IsNullOrEmpty(named) || !string.Equals(named, _session, StringComparison.Ordinal))
            {
                var parts = (_session ?? "").Split('/');
                var self = parts.Length == 2
                    ? "Revit " + parts[0] + ", session " + parts[1]
                    : "session " + _session;

                if (string.IsNullOrEmpty(named))
                {
                    RecordRefusal(HeronIdentity.NewWorkflowId(), request, "stop_unnamed");
                    _log("A stop over the bridge was refused: it named no Revit session.");
                    return Json.Error("stop_unnamed",
                        "This stop does not name the Revit it is for. Nothing was stopped, and Heron " +
                        "here works as before. A stop lasts until Revit is restarted, so it must name " +
                        "the one it is for: this is " + self + ".");
                }

                RecordRefusal(HeronIdentity.NewWorkflowId(), request, "stop_wrong_session");
                _log("A stop over the bridge was refused: it named session " + named +
                     ", not this one, " + _session + ".");
                return Json.Error("stop_wrong_session",
                    "This stop is for session " + named + ", and this is " + self + ". " +
                    "Nothing was stopped here, and Heron here works as before.");
            }

            var changed = HeronStop.Stop();
            var running = Volatile.Read(ref _jobsInRevit) > 0;

            HeronAudit.Record(HeronIdentity.NewWorkflowId(), "stop", true,
                new[]
                {
                    new KeyValuePair<string, string>("session", _session),
                    new KeyValuePair<string, string>("running", running ? "true" : "false"),
                    new KeyValuePair<string, string>("changed", changed ? "true" : "false"),
                });
            _log("Stop asked over the bridge" + (running ? " while a job was running." : "."));

            var now = running
                ? "Revit is running a job now: a fragment stops at its next pass through a loop " +
                  "or a call and is rolled back, and the chat waiting for it is told so. A single " +
                  "long Revit command cannot be cut short - it finishes first. "
                : "Nothing was running. ";

            return Json.Ok(
                Json.Bool("stopped", true),
                Json.Bool("changed", changed),
                Json.Bool("running", running),
                Json.Str("message", "Heron is stopped. " + now + HeronStop.StaysStopped));
        }

        /// <summary>
        /// Revit's own thread, inside a valid API context. The only place in
        /// Heron where the Revit API may be touched.
        /// </summary>
        public void Execute(UIApplication app)
        {
            // NEVER A JOB INSIDE A JOB - row 5b-1991. Only Revit's thread runs
            // Execute, so a job counted in Revit as it starts means Revit has
            // called back in from inside the running one - behind a Keep or
            // Discard box that job put up, if Revit ever does. Not known from
            // the code whether it does (NEEDS-CHECKING); refused either way, so
            // a second box can never stack on the first. Nothing is taken off
            // the queue: the running job's own loop drains it when its box is
            // answered, and a caller that stops waiting first is told Revit was
            // busy, with nothing of its job run.
            if (Volatile.Read(ref _jobsInRevit) > 0)
            {
                _log("Revit called Heron's event again while a job was still running; " +
                     "the queued request waits for that job to end.");
                return;
            }

            while (true)
            {
                RevitJob job;
                lock (_queueLock)
                {
                    if (_queue.Count == 0) return;
                    job = _queue.Dequeue();
                }

                if (!job.TryStart()) continue;   // the caller already gave up

                var clock = Stopwatch.StartNew();
                string response = null;
                string document = null;
                Interlocked.Increment(ref _jobsInRevit);
                try
                {
                    var op = Json.ReadString(job.Request, "op") ?? "(none)";

                    // A REVIT DIALOG THE JOB OPENS IS ANSWERED, NOT WAITED ON -
                    // FRAGMENT-ISSUES section 5b row 300. Armed here, after
                    // TryStart and around Run alone, so it answers only what
                    // THIS job raises. A dialog already open before the job
                    // never gets this far: Revit runs no ExternalEvent behind
                    // a modal dialog, Dispatch's busy wait runs out, and the
                    // caller is told revit_busy as before.
                    HeronDialogWatch.Arm();
                    HeronDialogNote dialogs = null;

                    // THE RUN GUARD, armed for this job and for nothing else
                    // (Constitution Article 10). While it is armed a save, a
                    // sync, an export or a print the operation's risk does not
                    // allow is cancelled, a new document is refused, and a
                    // change to another open model is caught - HeronRunPolicy
                    // decides which. Armed INSIDE the try, so a guard that
                    // cannot arm refuses the job rather than letting it run
                    // unguarded; disarmed in the finally, so it is never left
                    // armed over the modeller's own Ctrl+S. Inside the dialog
                    // watch, so a dialog raised while it closes what the job
                    // left open is answered too.
                    HeronRunPolicy guarded = null;
                    try
                    {
                        try
                        {
                            // D-230: with the job's chat, so a file it starts
                            // and saves where nothing was is recorded as made there.
                            HeronRunGuard.Arm(app, op, HeronConversation.ChatOf(
                                Json.ReadString(job.Request, HeronConversation.EnvelopeField)));
                            // So AwaitingModeller can find this job - see _running.
                            _running = job;
                            _runningBanner = _banner;
                            // WHICH DOOR IT CAME IN BY is the job's, read off
                            // _running (RunningFromPane) and never off its text:
                            // only the pane's may ask for the pane's own Undo
                            // (row 5b-1741).
                            response = RevitOperations.Run(app, job.Request);

                            // A REFUSAL AFTER A ROLLBACK SAYS WHETHER IT HELD,
                            // in the fields an answered write carries - not
                            // only in its sentence (5b row 1559). Every path
                            // that rolls a group back goes through
                            // RevitFragment.RollBackAndCheck, which tallies it
                            // on this job; a refusal that already says, and
                            // every answer that is not a refusal, is unchanged.
                            response = Json.WithRollback(response, job.Rollbacks,
                                                         job.RollbacksHeld, job.RollbacksReported);
                        }
                        catch (Exception ex)
                        {
                            // Never let one bad request throw out of here: this
                            // runs on Revit's own thread, and an escaping
                            // exception is Revit's problem, not just Heron's.
                            _log("Operation failed: " + ex);
                            response = Json.Error("operation_failed", ex.Message);

                            // D-157: A JOB THAT COULD CHANGE THE MODEL AND ENDED
                            // THIS WAY was neither kept nor rolled back as far
                            // as Heron knows, so the undo guard stops vouching
                            // for what is on top in any model (row 5b-1607).
                            if (HeronOperationRegistry.Writes(op))
                                RevitUndo.Doubt(null, "a Heron job ended in a way Heron did not expect");
                        }
                        finally
                        {
                            _running = null;
                            _runningBanner = null;

                            // ROW 5b-1991: the person-wait is over with the
                            // job, so a change sent from now on is queued again.
                            if (job.AskedModeller) Interlocked.Exchange(ref _modellerBeingAsked, 0);
                            if (job.AskedModeller) _waitedOn = null;

                            // The box is answered or the job is over: the
                            // banner comes back to say how it ended (D-126).
                            if (job.AskedModeller) _banner.StepAside(false);

                            // AND THE LEASE IT HELD FOR THE WAIT IS LET GO
                            // (row 5b-1745): its clock starts again from now,
                            // as after any request. Before the guard is
                            // disarmed, and it never throws, so a hold can
                            // never be left standing - a lease that would
                            // then never lapse.
                            job.EndLeaseHold();

                            // Closes what the job left open in the background
                            // before it lets go - after every path out of Run,
                            // a throw included.
                            guarded = HeronRunGuard.Disarm(app);
                        }
                    }
                    finally
                    {
                        dialogs = HeronDialogWatch.Disarm();
                    }
                    clock.Stop();

                    // WHAT IT MET GOES ON THE REPLY - `dialogsAnswered` and
                    // each dialog's id, words and answer - and nothing at all
                    // when it met none. A path that came back a success from a
                    // job a dialog stopped is turned into the refusal here.
                    response = HeronDialogNote.Attach(response, dialogs,
                                                      HeronOperationRegistry.Writes(op));

                    // WHAT THE RUN GUARD STOPPED, ON THE REPLY: every act,
                    // every refused document, every change elsewhere, what was
                    // closed. The refusal's own words are the executor's;
                    // these are the record behind them, for anything reading
                    // the reply. AFTER the dialog note, which can replace a
                    // reply whole - spliced last, so neither record is lost.
                    if (guarded != null) response = guarded.Splice(response);

                    // THE RUN RECORD, for a fragment write that got as far as
                    // describing what it changed - and taken for EVERY
                    // operation, so a list a write left can never be written
                    // under the next job's id. See RunRecord.
                    response = RunRecord(job, op, response, RevitFragment.TakeElements(),
                                         dialogs != null && dialogs.Refused
                                         && HeronOperationRegistry.Writes(op));

                    // WHICH MODEL THE WORK ACTUALLY RAN AGAINST, read out
                    // of its own answer. This is the only authoritative
                    // name anywhere on the path: it is the one place with
                    // both a valid API context and a finished job, and it
                    // costs nothing - the audit line below has been
                    // reading exactly this all along.
                    //
                    // Kept for the next Begin as well as spent on this
                    // End, so a chat that never switches view still has a
                    // fresh name to announce.
                    document = Json.ReadString(response, "document");
                    if (!string.IsNullOrEmpty(document))
                        lock (_modelLock) { _activeModel = document; }

                    // AND THE MODEL IN FRONT, BY THE NAME IT HAS NOW - a job
                    // that saved it under a new one has just renamed it
                    // (row 5b-2327). After the line above, because a Save As's
                    // reply names the model as the change was made.
                    NoteFrontAgain(app);

                    // THE HONEST END OF THE WORK, and the reason End is not
                    // called back in Dispatch: this is the moment Revit is
                    // free again. A caller that already gave up ("still
                    // running") is not the same event as the job finishing,
                    // and the screen must follow the model, not the client.
                    var failure = Json.ReadString(response, "error");
                    if (job.TakeBannerEnd())
                        _banner.End(failure == null, Ended(failure, response),
                                    clock.ElapsedMilliseconds, document);

                    // One line per request, whatever happened. A trail that
                    // only records successes answers the wrong question later.
                    //
                    // THE FRAGMENT IS NAMED, because without it this trail
                    // cannot answer the question it exists to answer. Every
                    // fragment run was logged as "run_fragment_read" and
                    // nothing else, so 564 entries said a fragment ran and not
                    // one said WHICH - and the Capability Gap report (docs/06
                    // s6) is precisely a ranking by which. It could see that
                    // something took 37 seconds against a 7 ms median and
                    // could not say what.
                    //
                    // Read from the REQUEST rather than the response: a run
                    // that failed to compile has no answer to name itself in,
                    // and those are the entries the report most needs. Guarded
                    // by the op so the field means one thing - a later
                    // operation carrying its own identity adds its own line
                    // here rather than borrowing this one, which is how a
                    // field ends up meaning two things.
                    //
                    // The two operations above Modify run the same executor
                    // (D-106), and a trail that named the fragment for a
                    // Modify run and not for an Admin one would lose exactly
                    // the runs worth finding. One test, so the fragment name
                    // and the warning count below can never disagree about
                    // which runs are fragment runs.
                    var fragmentRun =
                        op == "run_fragment_read" || op == "run_fragment_show"
                        || op == "run_fragment_write"
                        || op == "run_fragment_publish" || op == "run_fragment_admin";

                    // AND WHAT REVIT RAISED, read off the reply as a NUMBER.
                    // A fragment write's reply carries `warnings` - how many
                    // Revit raised and Heron dismissed - and this line carried
                    // the error and not that, so the trail recorded that a
                    // fragment ran and not that Revit warned about what it did.
                    // The chat heard it; the trail did not. FRAGMENT-ISSUES
                    // section 5b, row 159.
                    //
                    // ABSENT IS LEFT ABSENT, never written as 0. A read opens
                    // no transaction and a refusal carries no count, and "Revit
                    // raised none" is a claim only a reply that said 0 makes.
                    var numbers = new List<KeyValuePair<string, long>>
                    {
                        new KeyValuePair<string, long>("ms", clock.ElapsedMilliseconds),
                    };
                    var warnings = fragmentRun ? Json.ReadLong(response, "warnings") : null;
                    if (warnings.HasValue)
                        numbers.Add(new KeyValuePair<string, long>("warnings", warnings.Value));

                    // AND THE ELEMENTS IT TOUCHED - Article 22 names them in
                    // what the trail must hold, and until a write's reply
                    // carried Revit's own count of them nothing could. Read
                    // as numbers by the rule `warnings` follows above: absent
                    // is left absent, so a read, a refusal or a reply from
                    // before the change report says nothing rather than 0.
                    foreach (var touched in TouchedFields)
                    {
                        var count = fragmentRun ? Json.ReadLong(response, touched) : null;
                        if (count.HasValue)
                            numbers.Add(new KeyValuePair<string, long>(touched, count.Value));
                    }

                    // AND WHAT A READ LEFT IN THE MODEL - row 5b-350. A read
                    // run that changed the model comes back read_changed_model
                    // with the count; the error alone says it happened, the
                    // count says how much, so the trail can answer "what did
                    // Heron change" for a run that was meant to change nothing.
                    // Absent on every other reply, and left absent.
                    var appeared = fragmentRun ? Json.ReadLong(response, "elementsAppeared") : null;
                    if (appeared.HasValue)
                        numbers.Add(new KeyValuePair<string, long>("elementsAppeared", appeared.Value));
                    var typesAppeared = fragmentRun ? Json.ReadLong(response, "typesAppeared") : null;
                    if (typesAppeared.HasValue)
                        numbers.Add(new KeyValuePair<string, long>("typesAppeared", typesAppeared.Value));

                    // AND HOW MANY REVIT DIALOGS IT MET, on every operation -
                    // a dialog is not a fragment's alone. Absent when it met
                    // none, like the reply: every job is armed, so absent here
                    // means none opened, never that nobody looked.
                    if (dialogs.Count > 0)
                        numbers.Add(new KeyValuePair<string, long>("dialogs", dialogs.Count));

                    // AND WHAT THE RUN GUARD STOPPED AND CLOSED, by the same
                    // rule: every job is armed, so absent means it stopped or
                    // closed nothing, never that nobody watched.
                    if (guarded != null && guarded.BlockedCount > 0)
                        numbers.Add(new KeyValuePair<string, long>("blocked", guarded.BlockedCount));
                    if (guarded != null && guarded.ClosedCount > 0)
                        numbers.Add(new KeyValuePair<string, long>("closed", guarded.ClosedCount));

                    HeronAudit.Record(job.WorkflowId, op,
                        failure == null,
                        new[]
                        {
                            new KeyValuePair<string, string>("session", _session),
                            new KeyValuePair<string, string>("document", document),
                            new KeyValuePair<string, string>("error", Json.ReadString(response, "error")),
                            // A CHANGE REVIT WOULD NOT TAKE IS NOT A FAULT IN HERON,
                            // and both say `operation_failed` (issue #2188). "nobody"
                            // when that code is NOT Revit's refusal, so the reader can
                            // tell it from a line of before 2026-12-26, which has no
                            // such field; absent where nobody can say (a keep Revit
                            // did not confirm, a list of its that could not be
                            // read), and on every other code. "tool" when the tool
                            // itself said no in its own words, which is no crash
                            // (issue #2266).
                            new KeyValuePair<string, string>("refusedBy",
                                Json.HasKey(response, "refusedByTool") ? "tool"
                                    : Json.HasKey(response, "refusedByRevit") ? "revit"
                                    : Json.ReadString(response, "error") == "operation_failed"
                                      && !Json.HasKey(response, "refuserUnknown") ? "nobody" : null),
                            new KeyValuePair<string, string>("fragment",
                                fragmentRun ? Json.ReadString(job.Request, "name") : null),
                        },
                        numbers);
                }
                finally
                {
                    // THE TWO PROMISES OF A JOB, kept whatever went wrong
                    // above. Only Run is wrapped in a catch of its own; the
                    // audit write and the reads around it are not, and
                    // anything throwing there escaped this loop entirely -
                    // leaving the banner up over an idle Revit and the caller
                    // waiting out its whole timeout for an answer that was
                    // never coming.
                    //
                    // Both are safe to reach twice, which is why they can sit
                    // here as well as above. TakeBannerEnd is the one
                    // interlocked flag from D-50, and on the normal path it
                    // has already been taken, so this says nothing; Finish on
                    // an answered job re-sets an event that is already set.
                    Interlocked.Decrement(ref _jobsInRevit);
                    clock.Stop();
                    if (response == null)
                    {
                        response = Json.Error("operation_failed",
                            "The job ended without an answer. Nothing came back from Revit, " +
                            "and nothing further was done to the model.");
                    }

                    // No model named here on purpose. Reaching this means
                    // the answer never arrived, so there is nothing to
                    // read a name out of - and the banner falls back to
                    // the one it announced, which is the last thing about
                    // this job that was ever true.
                    if (job.TakeBannerEnd())
                        _banner.End(false, "The job ended without an answer", clock.ElapsedMilliseconds, document);

                    job.Finish(response);
                }

                // D-157: REVIT'S UNDO WAS POSTED, AND REVIT RUNS A POSTED COMMAND
                // ONLY ONCE THIS HANDLER RETURNS. Draining on would run every
                // job queued behind it first, and a change one of them kept
                // would be on top of the undo list - what the Undo then takes,
                // while the chat was told it was Heron's earlier change (row
                // 5b-1605). So stop here, and ask Revit to call again for the rest.
                if (RevitUndo.TakePosted())
                {
                    RaiseForTheRest();
                    return;
                }
            }
        }

        /// <summary>
        /// Ask Revit to run Execute again for whatever is still queued, after
        /// it has had the thread back. A request that arrives later raises the
        /// event itself; this is for the ones already waiting.
        /// </summary>
        private void RaiseForTheRest()
        {
            try
            {
                int waiting;
                lock (_queueLock)
                {
                    waiting = _queue.Count;
                }
                if (waiting == 0) return;

                // WHAT REVIT SAID TO THE RAISE IS WRITTEN DOWN, either way. A
                // raise it did not take loses nothing silently: the jobs stay
                // queued, the next request that arrives raises the event for
                // all of them, and a caller that stops waiting first abandons
                // its own job and is told "Revit is busy" - nothing of it ran.
                var raiser = _event;
                var answer = raiser == null ? (ExternalEventRequest?)null : raiser.Raise();
                var taken = answer == ExternalEventRequest.Accepted
                         || answer == ExternalEventRequest.Pending;
                _log(waiting.ToString(CultureInfo.InvariantCulture)
                     + " job(s) were queued behind an Undo. Asked Revit to call again for them: "
                     + (answer == null ? "no event to raise" : answer.Value.ToString())
                     + (taken ? "."
                              : ". They stay queued until the next request raises the event; "
                                + "a caller that stops waiting first is told Revit was busy, "
                                + "and nothing of its job has run."));
            }
            catch (Exception ex)
            {
                // The same holds: queued, not lost, and not run.
                _log("Could not ask Revit to run the jobs queued behind an Undo: " + ex.Message
                     + " They stay queued until the next request raises the event.");
            }
        }

        /// <summary>
        /// The whole-job counts a fragment write's reply carries beside its
        /// `changes`, copied onto the audit line as numbers (Article 22).
        /// </summary>
        private static readonly string[] TouchedFields =
        {
            "elementsAdded", "elementsModified", "elementsDeleted", "changeEvents",
        };

        /// <summary>
        /// Write the run record for a fragment write, and name it on the reply.
        ///
        /// HERE AND NOT IN RevitFragment, because this is the one place with
        /// the workflow id, the operation and the finished reply together -
        /// the same three the audit line below is written from. The record
        /// carries the id; the audit line carries the id; nothing else links
        /// them, and nothing else needs to.
        ///
        /// WHAT IT HOLDS: every element the job changed - which the reply
        /// only counts - and the reply itself, whole, as it leaves for the
        /// client. The chat is given the short report and reads the rest a
        /// page at a time with heron_run_record (FRAGMENT-ISSUES 5b-407).
        ///
        /// `run` IS ADDED ONLY WHEN THE FILE WAS WRITTEN. A reply that names a
        /// record nobody can read would send the chat to a page that is not
        /// there; without `run`, the client prints everything it was sent,
        /// exactly as before. Never throws - HeronRuns.Write does not, and a
        /// reply this cannot splice into is returned as it came.
        ///
        /// AND FOR ANY JOB WHOSE CALLER HAD ALREADY STOPPED WAITING - row
        /// 5b-2168. A `still_running` answer names the run and sends the chat
        /// to heron_run_record (row 5b-1901), but only a described write left
        /// a record: an open of a file Revit had to upgrade outlasted the
        /// minute on Revit 2024, Heron's dialog rule then answered Revit's
        /// warning Cancel and the job stopped, and nothing on disk said so. So
        /// a job that ends after its caller has gone writes its record with no
        /// element list, its reply whole - the dialogs it met and the refusal
        /// in Revit's words included. A job that ends in the instant between
        /// the wait running out and the caller being marked gone is not seen
        /// here; the record is then missing, which heron_run_record says, as
        /// it always did.
        ///
        /// AND FOR A CHANGE A REVIT BOX STOPPED - issue #2204. A delete ended
        /// before it was described, so it left no record and its reply named no
        /// run: "what happened to my delete" had nothing to read. `stopped`
        /// writes it the same way - no element list, and the reply whole: which
        /// boxes came up, how each was answered, and what the rollback check found.
        /// </summary>
        private static string RunRecord(RevitJob job, string op, string response, string elements,
                                        bool stopped)
        {
            if (elements == null && (job.HasCallerGone || stopped))
                elements = Json.Arr("elements", new List<string>());
            if (elements == null || string.IsNullOrEmpty(response)
                || !response.EndsWith("}", StringComparison.Ordinal))
                return response;

            var body = Json.Obj(
                Json.Num("record", 1),
                Json.Str("workflow", job.WorkflowId),
                Json.Str("at", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)),
                Json.Str("op", op),
                Json.Str("fragment", Json.ReadString(job.Request, "name")),
                // D-161: THE REQUEST THIS ANSWERS, as the chat named it - so an
                // answer the chat stopped waiting for can still be found by it.
                Json.Str("requestId", Json.ReadString(job.Request, "requestId")),
                // D-163: the outcome at the top, where the Activity pane's reader
                // can read it - the reply below holds it nested.
                Json.Str("kind", Json.ReadString(response, "verdictKind")),
                Json.Str("document", Json.ReadString(response, "document")),
                // AND ITS FILE (row 5b-2397), for the pane's Select and Zoom: two
                // open files can share a name. "" is a model with no file; left
                // out when the reply does not say. A field more, so an older
                // reader still reads the record.
                Json.HasKey(response, "documentPath")
                    ? Json.Str("documentPath", Json.ReadString(response, "documentPath") ?? "") : null,
                elements,
                "\"reply\": " + response);

            if (!HeronRuns.Write(job.WorkflowId, body)) return response;

            return response.Substring(0, response.Length - 1)
                 + ", " + Json.Str("run", job.WorkflowId) + "}";
        }

        /// <summary>
        /// A kept run seen undone or redone in Revit, written onto its run
        /// record - FRAGMENT-ISSUES 5b row 1163. Until 2026-11-20 the record
        /// said KEPT for good: the undo was known only in this add-in's memory,
        /// gone when Revit closed. The latest move only, as `undo` {state, at};
        /// heron_run_record prints it. A run with no record - a move, a read -
        /// has nothing to stamp, and nothing is written. Told by the undo guard
        /// (HeronUndoGuard.RunMoved), which catches anything this throws: it
        /// runs inside Revit's DocumentChanged.
        /// </summary>
        internal static void StampUndo(string run, string what, DateTime at)
        {
            var body = HeronRuns.Read(HeronPaths.Runs, run);
            if (body == null) return;

            var stamped = Json.Set(body, "undo", Json.Obj(
                Json.Str("state", what),
                Json.Str("at", at.ToString("o", CultureInfo.InvariantCulture))));
            if (stamped == body) return;

            if (!HeronRuns.Write(run, stamped))
                HeronApplication.Log("Undo guard could not stamp run record " + run + " " + what + ".");
        }

        /// <summary>
        /// What the banner says Heron is doing, in the words a modeller would
        /// use rather than the words the wire uses.
        ///
        /// An operation name is a protocol token: "run_fragment_read" tells
        /// somebody watching their model precisely nothing. This is the one
        /// place that translation lives, so a new operation that forgets to
        /// add itself degrades to a readable version of its own name rather
        /// than to a blank card.
        /// </summary>
        private static string DescribeJob(string op, string request)
        {
            switch (op)
            {
                case "count_elements":
                    return "Counting what is in the model";

                case "select_by_category":
                    return "Selecting elements on screen";

                case "preview_move":
                    return "Working out what a move would do";

                case "move_elements":
                    return "Moving elements";

                // THE READING COLOUR, AND THE WORDS SAY WHY. Given element ids
                // it makes a 3D view somebody watching may glimpse in the
                // Project Browser, and the group around it is always undone
                // (D-123) - so the card says a picture, never a change.
                case "capture_view":
                    return "Taking a picture of a view for the chat";

                case "run_fragment_read":
                    var name = Clean(Json.ReadString(request, "name"));
                    return name.Length == 0 ? "Running a job" : "Running a job: " + name;

                // WHAT IS SHOWN, NOT WHAT EXISTS - the show door changes the
                // selection, the camera or the view, and the banner says that
                // rather than the read's "Running a job".
                case "run_fragment_show":
                    var showing = Clean(Json.ReadString(request, "name"));
                    return showing.Length == 0 ? "Showing on screen" : "Showing on screen: " + showing;

                case "isolate_temporary":
                    return "Isolating in the active view, temporarily";

                case "hide_temporary":
                    return "Hiding in the active view, temporarily";

                case "reset_temporary":
                    return "Resetting the temporary hide/isolate";

                case "undo_own":
                    return "Sending Undo for this chat's last change";

                case "undo_own_check":
                    return "Checking whether this chat can undo its last change";

                // Q-88: refused at once, nothing sent (RevitUndo.OlderChat).
                case "undo_guarded":
                case "undo_check":
                    return "Answering an Undo from an older chat - nothing is sent";

                // Row 5b-1741: the Activity pane's own Undo button, the
                // modeller's click - or, off the pipe, refused at once.
                case "undo_from_pane":
                    return "Sending Undo for Heron's last change, from the Activity pane";

                case "show_elements":
                    return "Showing a change's elements";

                case "release_models":
                    return "Handing a model back to the other chats";

                // THE BANNER MUST NOT SAY THE SAME THING FOR BOTH. Its colour
                // already differs - amber, from the tool registry - but the
                // words are what somebody actually reads, and "Running a job"
                // over a model being changed is the wrong sentence. Whether it
                // will be KEPT is not decided here: the caller says `apply`,
                // and a trial that rolls back is still Revit doing the work.
                case "run_fragment_write":
                    var writing = Clean(Json.ReadString(request, "name"));
                    var applyWord = Json.ReadString(request, "apply");
                    var keeping = string.Equals(applyWord, "true",
                                                StringComparison.OrdinalIgnoreCase);
                    // D-119: it runs, and the modeller decides in Revit.
                    var asking = string.Equals(applyWord, "ask",
                                               StringComparison.OrdinalIgnoreCase);
                    var verb = asking ? "Trying a new tool - you choose Keep or Discard"
                             : keeping ? "Changing the model" : "Trying a change";
                    return writing.Length == 0 ? verb : verb + ": " + writing;

                // THE TWO ABOVE MODIFY SAY WHICH KIND OF CHANGE, because the
                // owner turned a separate switch on for each (D-106) and the
                // banner is where he sees which one is being used. Whether it
                // is kept is still the caller's `apply`, as above.
                case "run_fragment_publish":
                case "run_fragment_admin":
                    var named = Clean(Json.ReadString(request, "name"));
                    var kept = string.Equals(Json.ReadString(request, "apply"), "true",
                                             StringComparison.OrdinalIgnoreCase);
                    var kind = op == "run_fragment_admin"
                        ? (kept ? "Changing the project setup" : "Trying a project setup change")
                        : (kept ? "Publishing from the model" : "Trying a publish");
                    return named.Length == 0 ? kind : kind + ": " + named;
            }

            var readable = Clean(op);
            return readable.Length == 0 ? "Working" : readable.Replace('_', ' ');
        }

        /// <summary>
        /// Text off the wire, made safe to put on screen.
        ///
        /// A fragment name arrives from the client, and this banner sits over
        /// Revit looking like part of Revit. Newlines and control characters
        /// would let a name spread down the card, and an unbounded one would
        /// push everything else off it - so the name is a single short line or
        /// it is nothing. It can never say more than a name, whatever it
        /// contains.
        /// </summary>
        internal static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var kept = new StringBuilder(48);
            foreach (var c in text)
            {
                if (char.IsControl(c)) continue;
                kept.Append(c);
                if (kept.Length == 44) { kept.Append('\u2026'); break; }
            }
            return kept.ToString().Trim();
        }

        /// <summary>
        /// The banner's last line for a finished job: the modeller's own Keep
        /// or Discard when the job asked them one (D-126), otherwise Explain's
        /// line for the error code.
        /// </summary>
        private static string Ended(string failure, string response)
        {
            // A KEEP OR DISCARD THE MODELLER ANSWERED IS NO FAILURE, and "Done"
            // over a change they just discarded would read as kept (D-126).
            if (failure == null)
            {
                var answered = Json.ReadString(response, "modellerAnswer");
                if (answered == HeronKeepQuestion.AnswerDiscard) return "Discarded - nothing was kept";
                if (answered == HeronKeepQuestion.AnswerClosed)
                    return "Box closed without an answer - nothing was kept";
                if (answered == HeronKeepQuestion.AnswerNotShown)
                    return "Keep box could not be shown - nothing was kept";
                if (answered == "keep") return "Kept - one undo step";
                // D-197: no box, because Ask to Delete is off - kept, or, when Revit
                // counted nothing, rolled back (D-160); the reply's verdict says which.
                if (Json.ReadString(response, "askSkipped") == RevitFragment.AskSkippedBySwitch)
                    return "Not asked in Revit - Ask to Delete off";

                // D-138: the job's grant, said on the banner while it is in use.
                if (answered == "keep_rest") return "Kept - the rest of this job: no asking";
                var grantedAt = Json.ReadString(response, "grantedAt");
                if (!string.IsNullOrEmpty(grantedAt))
                    return "Kept without asking - job allowed at " + grantedAt;

                // D-157: an Undo is SENT, never done, when this is shown; and a
                // check sent nothing. "Done" would say more than either.
                var did = Json.ReadString(response, "did");
                if (did == "undo_sent") return "Undo sent - Revit runs it next";
                if (did == "undo_checked") return "Checked - nothing was sent";
            }
            // A TOOL THAT SAID NO DID NOT FAIL (issue #2266): why is in the chat.
            if (Json.HasKey(response, "refusedByTool")) return "The tool refused - see the chat";
            return Explain(failure);
        }

        /// <summary>
        /// An error code turned into the one line the banner has room for.
        ///
        /// The full sentence still goes back to the chat, which is where the
        /// user can read and act on it. This is the glance version, for
        /// somebody who is looking at Revit rather than at the chat - and the
        /// refusals are the ones worth showing there, because until now a
        /// refusal was completely invisible from Revit.
        /// </summary>
        private static string Explain(string error)
        {
            switch (error)
            {
                case null:              return "Done";
                case "revit_busy":      return "Revit was busy - nothing was sent";
                case "stopped":         return "Heron is stopped";
                case "write_disabled":  return "Not allowed to change the model";
                case "admin_disabled":  return "Admin is off - nothing was sent";
                case "publish_disabled": return "Publish is off - nothing was sent";
                case "session_in_use":  return "Another chat is using this Revit";
                case "model_in_use":    return "Another chat is using this model - nothing was sent";
                case "unknown_op":      return "Heron does not know that job";
                case "undo_refused":    return "Undo not sent - nothing was undone";
                case "undo_pending":    return "Waiting for Revit's Undo - nothing was run";
                case "pane_only":       return "Only the Activity pane sends that - nothing was undone";
                case "not_implemented": return "Heron has no handler for that yet";
                case "no_source":       return "No job was sent";
                case "needs_unbound":   return "Nothing to work on - check the selection";
                case "needs_request_values": return "The job is missing a value";
                case "compile_failed":  return "The job would not compile";
                case "no_document":     return "No model is open";
                case "document_closed": return "That model was closed";
                case "document_other_file": return "Another file is in front - ask again";
                case "link_delete_refused": return "A link is not deleted from a chat - nothing deleted";
                case "link_delete_rolled_back": return "A link delete was rolled back - check Manage Links";
                case "no_such_document": return "That model is not open here";
                case "document_not_in_front": return "Bring that model to the front first";
                case "read_only":       return "That model is read-only";
                case "nothing_to_move": return "Nothing to move";
                case "nothing_to_show": return "Nothing there to select";
                case "not_in_open_view": return "Selected - no open view seems to show it";
                case "no_such_view":
                case "ambiguous_view":  return "No single view by that name";
                case "picture_too_large": return "The picture was too large to send";
                case "preview_expired":
                case "model_moved_on":  return "The model changed - ask again";
                case "fragment_threw":
                case "operation_failed": return "The job failed in Revit";
                case "read_changed_model": return "A read changed the model - look at it";
                case "read_unverified": return "Could not check the model after a read";
                case "ask_needs_change_path": return "That job cannot be tried this way";
                case "ask_needs_model_in_front": return "Bring that model to the front first";
                case "dialog_refused":  return "A Revit dialog stopped the job - nothing kept";
                case "dialog_unconfirmed": return "A Revit dialog stopped the job - check the model";
                // Not "undone": whether Revit confirmed the rollback is in the
                // chat's sentence, and a glance line cannot carry the doubt.
                case "ran_too_long":    return "Ran too long - Heron stopped it";
                case "stopped_mid_run": return "Stopped part way";
                case "posts_heron_command": return "Refused - it would press Heron's own button";
                case "run_guard":       return "Refused - it tried to save, export or start a file";
                case "changed_other_model": return "It changed another model - look at it";
                case "permission_withdrawn": return "Switched off while running - not kept";
                default:                return "Did not finish";
            }
        }

        /// <summary>
        /// A request Revit never ran. It still happened, so it is still
        /// recorded - "Heron asked and Revit was busy" is exactly the kind of
        /// thing the trail exists to be able to answer later.
        /// </summary>
        private void RecordRefusal(string workflowId, string request, string reason)
        {
            HeronAudit.Record(workflowId, Json.ReadString(request, "op") ?? "(none)", false,
                new[]
                {
                    new KeyValuePair<string, string>("session", _session),
                    new KeyValuePair<string, string>("error", reason),
                });
        }

        /// <summary>One request, and the two signals its caller waits on.</summary>
        private sealed class RevitJob
        {
            private const int Queued = 0;
            private const int Started = 1;
            private const int Abandoned = 2;

            private readonly ManualResetEventSlim _started = new ManualResetEventSlim(false);
            private readonly ManualResetEventSlim _finished = new ManualResetEventSlim(false);
            private int _state = Queued;
            private int _bannerEnded;
            private int _askedModeller;
            private int _callerGone;
            private long _answerBy;
            private long _leaseHold;

            public RevitJob(string request, string workflowId, bool fromPane)
            {
                Request = request;
                WorkflowId = workflowId;
                FromPane = fromPane;
            }

            public string Request { get; private set; }

            /// <summary>
            /// Queued by the Activity pane's own door, DispatchFromPane - set
            /// here and nowhere else, so nothing a request says can set it.
            /// </summary>
            public bool FromPane { get; private set; }

            /// <summary>Follows this request through every layer that touches it.</summary>
            public string WorkflowId { get; private set; }
            public string Response { get; private set; }

            /// <summary>
            /// EVERY ROLLBACK THIS JOB ASKED REVIT FOR, as a tally the refusal
            /// can carry (5b row 1559): how many, whether every one held, and
            /// whether Revit reported every one. Written on Revit's thread by
            /// NoteRollback while the job runs, read on the same thread after
            /// - so it needs no lock.
            /// </summary>
            public int Rollbacks { get; private set; }
            public bool RollbacksHeld { get; private set; }
            public bool RollbacksReported { get; private set; }

            public void NoteRollback(bool held, bool reported)
            {
                if (Rollbacks == 0) { RollbacksHeld = true; RollbacksReported = true; }
                Rollbacks++;
                RollbacksHeld = RollbacksHeld && held;
                RollbacksReported = RollbacksReported && reported;
            }

            /// <summary>
            /// Revit's thread takes the job. False when the caller abandoned it
            /// first - skip it. Never true for a job its caller was told Revit
            /// did not take: that is the whole of row 458's second half.
            /// </summary>
            public bool TryStart()
            {
                if (Interlocked.CompareExchange(ref _state, Started, Queued) != Queued) return false;
                _started.Set();
                return true;
            }

            /// <summary>
            /// Claims the right to lower the banner for this job, once.
            ///
            /// Two threads can both believe the job is theirs to finish: the
            /// listener abandons it on the busy timeout at the same instant
            /// Revit picks it up, and both would then call End - leaving the
            /// active count one short and the banner up over a Revit doing
            /// nothing. Whoever gets here first wins, and the other says
            /// nothing.
            /// </summary>
            public bool TakeBannerEnd()
            {
                return Interlocked.CompareExchange(ref _bannerEnded, 1, 0) == 0;
            }

            public void Finish(string response)
            {
                Response = response;
                _finished.Set();
            }

            /// <summary>
            /// The caller stops waiting, so Revit must skip it rather than run
            /// it. False when Revit has already taken it: it is running, and
            /// the caller must wait for its answer instead of saying it was not
            /// sent.
            /// </summary>
            public bool TryAbandon()
            {
                if (Interlocked.CompareExchange(ref _state, Abandoned, Queued) != Queued) return false;
                _started.Set();      // release anything still parked on it
                _finished.Set();
                return true;
            }

            /// <summary>
            /// Set on Revit's thread when the job puts a Keep or Discard box
            /// up, read on the listener thread that is waiting for it. Never
            /// cleared: a job that asked once is a job a person is part of.
            /// </summary>
            public void MarkAskedModeller() { Interlocked.Exchange(ref _askedModeller, 1); }

            public bool AskedModeller { get { return Volatile.Read(ref _askedModeller) == 1; } }

            /// <summary>
            /// Which box is up now, or which yes is being carried out. Moved on
            /// Revit's thread, read on the listener thread (row 5b-2376).
            /// </summary>
            public readonly HeronPersonWait Person = new HeronPersonWait();

            /// <summary>
            /// Row 5b-1745, on Revit's thread: the job waits for the modeller,
            /// so the lease of the client that sent it is held until the job
            /// ends - its `client`, the id the bridge claimed it by. Once per
            /// job; a job whose client holds no lease (the Activity pane's,
            /// which carries none, or a lease already lapsed or another's)
            /// holds nothing, and is asked again at its next wait.
            /// </summary>
            public void HoldLease()
            {
                if (Interlocked.Read(ref _leaseHold) != 0) return;
                Interlocked.Exchange(ref _leaseHold, HeronLease.Hold(Json.ReadString(Request, "client")));
            }

            /// <summary>The job is over: let the hold go, once. Never throws.</summary>
            public void EndLeaseHold()
            {
                var hold = Interlocked.Exchange(ref _leaseHold, 0);
                if (hold != 0) HeronLease.EndHold(hold);
            }

            /// <summary>
            /// The Stopwatch moment after which a Delete is not kept - set once,
            /// on the listener thread, before Revit can take the job.
            /// </summary>
            public void AnswerBy(long timestamp) { Interlocked.Exchange(ref _answerBy, timestamp); }

            /// <summary>The caller has stopped waiting - set on the listener thread as it returns.</summary>
            public void CallerGone() { Interlocked.Exchange(ref _callerGone, 1); }

            /// <summary>Whether the caller had stopped waiting - read on Revit's thread as the job ends (row 5b-2168).</summary>
            public bool HasCallerGone { get { return Volatile.Read(ref _callerGone) == 1; } }

            /// <summary>
            /// Time left to answer: zero once the caller has gone, null when no
            /// moment was set.
            /// </summary>
            public TimeSpan? TimeToAnswer()
            {
                if (Volatile.Read(ref _callerGone) == 1) return TimeSpan.Zero;
                var by = Interlocked.Read(ref _answerBy);
                if (by == 0) return null;
                var left = by - Stopwatch.GetTimestamp();
                return TimeSpan.FromSeconds((double)left / Stopwatch.Frequency);
            }

            public bool WaitForStart(TimeSpan timeout) { return _started.Wait(timeout); }
            public bool WaitForFinish(TimeSpan timeout) { return _finished.Wait(timeout); }
        }
    }
}
