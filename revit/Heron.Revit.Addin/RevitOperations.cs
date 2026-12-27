// Heron-Agent:  HERON-REVIT-DOC-004, HERON-REVIT-SEL-008, HERON-REVIT-CAT-009
// Heron-Step:   4
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Heron.Bridge;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// What Heron can actually ask a model, and the only code allowed to call
    /// the Revit API. It is reached solely from
    /// <see cref="RevitDispatcher.Execute"/>, which means every method here is
    /// already on Revit's thread and inside an API context.
    ///
    /// EVERYTHING IN THIS FILE IS READ-ONLY, and nothing here opens a
    /// transaction. Counting and selecting change what is shown, never what
    /// exists, so Ctrl+Z has nothing to undo after either of them.
    ///
    /// Writing arrived at Step 6 and lives in RevitWrite, which this file
    /// routes to for any operation it does not recognise. Keeping it separate
    /// is not tidiness: it means the whole set of things that can change a
    /// model is one file a reviewer can read end to end, and it keeps the
    /// proven read path from being edited every time the write path moves.
    ///
    /// Revit's Temporary Hide/Isolate is the one EXECUTE job that needs a
    /// transaction, and it lives in RevitTemporaryView for the same reason:
    /// still nothing in THIS file opens one.
    /// </summary>
    internal static class RevitOperations
    {
        public static string Run(UIApplication app, string request)
        {
            var op = Json.ReadString(request, "op");

            // ================= THE PANE'S OWN UNDO - ROW 5b-1741 =================
            // The Activity pane's Undo button is the modeller's own click in
            // Revit, and undoes Heron's last change whichever chat made it (the
            // owner's answer, 2026-11-16). Asked for by anything else - any job
            // the pipe queued, whatever its request carries - it is refused here,
            // before the gate: nothing is posted, and a chat is not told to turn
            // Changes on for a request refused either way. Without this a chat
            // could send it and undo another chat's change round Q-88.
            //
            // WHICH DOOR IS THE JOB'S, never the request's text: only the pane's
            // door (RevitDispatcher.DispatchFromPane) marks one, the mark is
            // handed to the job as it is queued, and it is read off the job
            // Revit's thread is running (RevitDispatcher.RunningFromPane) - false
            // for anything that is not that job, so this fails closed.
            if (op == "undo_from_pane" && !RevitDispatcher.RunningFromPane) return RevitUndo.NotFromPane();

            // ================= THE GATE =================
            // Every operation, one place, BEFORE any routing. This is what
            // makes docs/12 section 71 true - "risk level is declared in the
            // tool registry, not decided per call".
            //
            // It sits here rather than inside each operation for the sake of
            // the operation nobody has written yet. An operation that forgot
            // to check its own permission used to write unchecked and nothing
            // noticed; now it is refused before it is reached, because being
            // absent from the registry is a refusal rather than a default of
            // zero risk.
            //
            // GOLDEN RULE 19: the risk is looked up BY NAME. Nothing in the
            // request can influence it - a caller may ask for an operation,
            // but not say how dangerous that operation is.
            var gate = Gate(op);
            if (gate != null) return gate;

            // ================= THE MODEL HOLD - D-141 =================
            // One model, one chat at a time. After the gate, so a request the
            // switches refuse claims nothing; before routing, so a request
            // from another chat for a held model is refused before anything
            // reads or changes it. HeronModelHold says what frees one.
            //
            // HANDING BACK TOUCHES NO MODEL, so it is answered first and
            // never claims the model it frees.
            if (op == "release_models") return ReleaseModels(app, request);

            // THE PANE'S UNDO LOOKS AT NO CHAT'S HOLD. The hold keeps two CHATS
            // apart (D-141); the pane's Undo is the modeller's own click, like
            // Ctrl+Z, which no hold refuses - and refusing it for the hold's
            // quiet time after a chat's change would refuse it exactly when the
            // modeller presses it (row 5b-1741). It claims nothing either: the
            // hold is neither looked at nor taken. D-157's guard still decides.
            string holdKey = null;
            if (op != "undo_from_pane")
            {
                // AND THE PANE'S SELECT AND ZOOM LOOK PAST IT TOO - D-176, row
                // 5b-1825. They change the selection and the view, never the
                // model, and a chat's quiet minutes after its change refused
                // them exactly when the modeller looks at it. Only for the
                // pane's own job (its in-process mark, never the request's
                // text) and only for that operation: a chat sending it over
                // the pipe still meets the hold, and so does everything that
                // changes the model. Nothing is looked at or claimed for them.
                if (!HeronModelHold.LooksPastHolds(op, RevitDispatcher.RunningFromPane))
                {
                    var held = HoldModel(app, request, out holdKey);
                    if (held != null) return held;
                }
            }

            try
            {
                // D-157: AN UNDO HERON SENT AND REVIT HAS NOT REPORTED YET. A
                // job that acts in that model now could land on top of the
                // undo list and be what the Undo takes, so it is held back for
                // the moment Revit needs - in whichever model, since the Undo
                // acts on the one on screen. A read goes on. See RevitUndo.Waiting.
                var waiting = RevitUndo.Waiting(app, request, op);
                if (waiting != null) return waiting;

                return Route(app, request, op);
            }
            finally
            {
                // The quiet time counts from the END of the request: a job
                // that took four minutes was not four quiet ones.
                HeronModelHold.Session.Touch(
                    Json.ReadString(request, HeronConversation.EnvelopeField), holdKey, DateTime.UtcNow);
            }
        }

        /// <summary>
        /// Every operation behind the gate and the hold, by name. Its own
        /// method so the hold can be renewed however the operation returns.
        /// </summary>
        private static string Route(UIApplication app, string request, string op)
        {
            switch (op)
            {
                case "count_elements":
                    return CountElements(app);

                case "select_by_category":
                    return SelectByCategory(app, Json.ReadString(request, "category"), request);

                // D-28's executor. Reads only: it opens no transaction, so
                // Revit refuses a change - not always completely (row
                // 5b-350), so RevitFragment also measures every read. Its own
                // file, for the same reason RevitWrite has one - the
                // code that runs OTHER PEOPLE'S code is worth reading in one
                // piece.
                // Linked models. HERON-REVIT-LNK-015, and its own file for
                // the same reason RevitFragment has one: everything about
                // links is in one place a reviewer can read end to end.
                // Read-only - it opens no transaction and loads no link.
                case "list_links":
                    return RevitLinks.List(app, request);

                // Phases and design options. HERON-REVIT-PHS-032, and its
                // own file for the same reason: both of them change what
                // "all ducts" means, and every number it gives is COUNTED
                // rather than reasoned about. Read-only.
                case "list_phases":
                    return RevitPhases.List(app, request);

                // Duct and pipe systems, and the elements on none of them.
                // HERON-REVIT-SYS-030, its own file for the same reason
                // again: an element connected to nothing is missing from
                // every total downstream and nothing else says so. It
                // COUNTS rather than judging - the end of a run is an open
                // connector and is supposed to be. Read-only.
                case "list_systems":
                    return RevitSystems.List(app, request);

                // Instance, type and shared parameters. HERON-REVIT-PAR-011,
                // its own file for the same reason as the three above: the
                // two ways a parameter answer goes silently wrong - reading
                // only the instance when the data sits on the type, and
                // handing back a bare decimal-feet number - are both decided
                // in one place a reviewer can read end to end. Read-only.
                case "read_parameters":
                    return RevitParameters.Read(app,
                                                Json.ReadString(request, "category"),
                                                Json.ReadString(request, "parameter"),
                                                request);

                // Groups and assemblies. HERON-REVIT-GRP-033, and it is the
                // pre-flight for the write path already in this file: a move
                // of a group member returns CLEANLY and shifts nothing, so
                // RevitWrite compares positions either side and then says
                // "almost certainly inside a group". This is how that stops
                // being a guess, and stops being afterwards. Read-only.
                case "list_groups":
                    return RevitGroups.List(app,
                                            Json.ReadString(request, "category"), request);

                // Levels and grids. HERON-REVIT-LVL-027, its own file for the
                // same reason as the four above: everything else in the model
                // hangs off these, and the three states that actually cost a
                // day - two levels at one elevation, a level with nothing on
                // it, names that sort out of order - are decided in one place
                // a reviewer can read end to end. Read-only.
                case "list_levels":
                    return RevitLevels.List(app, request);

                // Worksets, ownership and checkout. HERON-REVIT-WRK-014, and
                // its own file because the row's last sentence - "ownership
                // failure is a normal outcome" - decides the whole voice of
                // the answer. Somebody else owning most of the model is the
                // system working. Ownership is SAMPLED and the sample is
                // stated, because asking the central model is one round trip
                // per element on Revit's own thread. Read-only.
                case "list_worksets":
                    return RevitWorksets.List(app, request);

                // Views, templates and what a view is showing THROUGH.
                // HERON-REVIT-VIE-013. A count taken in a view has been
                // through its template, discipline, detail level, filters and
                // crop before anybody sees it - the other half of the
                // argument list_phases makes. Read-only.
                case "list_views":
                    return RevitViews.List(app, request);

                // Sheets, numbering, titleblocks and revisions.
                // HERON-REVIT-SHT-029, which OWNS sheets - VIE-013's row
                // claimed them too and the owner settled it on 2026-09-17.
                // The sheets are the deliverable, and a numbered blank one is
                // invisible in the Project Browser until it prints. Read-only.
                case "list_sheets":
                    return RevitSheets.List(app, request);

                // Rooms, MEP spaces and areas. HERON-REVIT-RM-028. Rooms are
                // the architect's and spaces are the engineer's, and they go
                // out of step whenever a partition moves - so both are
                // reported side by side. UNPLACED and NOT ENCLOSED are counted
                // separately because they look identical in a schedule and are
                // different jobs to fix. Read-only.
                case "list_rooms":
                    return RevitRooms.List(app, request);

                // Schedules. HERON-REVIT-SCH-026 - "the way BIM people
                // actually extract data", and the answer that leaves the
                // office. A schedule is a FILTERED VIEW: its category, phase
                // and filters each remove rows silently, so every row carries
                // what the model holds in that category beside it. The two
                // numbers together are the answer. Read-only; the ROWS are
                // the export agent's job, at PUBLISH risk.
                case "list_schedules":
                    return RevitSchedules.List(app, request);

                // Families, types and placement. HERON-REVIT-FAM-012, and the
                // row's word "loading" is exactly what it will NOT do: a
                // family carries its own materials and loading one overwrites
                // the project's - six families once reset the pipe colour on a
                // whole job silently, with no count moving. Types and
                // instances are reported separately, because "how many of
                // these are there" has two answers in Revit. Read-only.
                case "list_families":
                    return RevitFamilies.List(app, request);

                // Export READINESS. HERON-REVIT-EXP-018, the one row here at
                // PUBLISH risk - and nothing leaves the model. Once a file has
                // left it has left: no undo, and somebody may already be
                // building from it. So this answers "would an export of this be
                // worth sending", which is the question nothing in Revit
                // answers until the file is already written. The doing half
                // needs a destination, an overwrite decision and a person who
                // meant it, and those rails do not exist yet.
                case "check_export":
                    return RevitExport.Check(app, request);

                // What has been brought in from outside. HERON-REVIT-IMP-019.
                // LINKED and IMPORTED are counted separately because confusing
                // them is the defect: an import is copied INTO the model and
                // never leaves, bringing its layers, line patterns and text
                // styles permanently - and deleting it does not remove them.
                // The two look identical in the drawing area. Read-only.
                case "list_imports":
                    return RevitImports.List(app, request);

                // Dimensions, tags, text and keynotes. HERON-REVIT-DIM-031.
                // The thing it exists to find is an OVERRIDDEN dimension - one
                // typed over with text, that says 2400 on a wall that is 2100,
                // survives every model change, is checked by nobody because it
                // looks correct, and gets built. Nothing in Revit lists them.
                // Read-only.
                case "list_annotation":
                    return RevitAnnotation.List(app, request);

                // A picture of one view, for the chat to look at what it did.
                // D-123, and its own file because it is the one Analyze
                // operation that opens a transaction: given element ids it
                // makes a temporary 3D view inside a TransactionGroup that is
                // ALWAYS rolled back - there is no apply flag to send.
                case "capture_view":
                    return RevitCapture.Capture(app, request);

                // THE RISK GOES WITH IT, from the registry by name and never
                // from the request - the executor asks the switches again
                // just before it keeps anything (Article 13), and needs to
                // know which switches this operation answers to.
                case "run_fragment_read":
                    return RevitFragment.Run(app, request, false, HeronOperationRegistry.RiskOf(op));

                // THE SHOW DOOR. The read path exactly - no transaction, so
                // Revit refuses a change, and the model counted before and
                // after (row 5b-350) - reached under Execute rather than
                // Analyze, so a fragment that selects, zooms or opens a view
                // runs with Changes OFF. The gate above read the
                // level for the NAME; nothing in the request could have said it.
                case "run_fragment_show":
                    return RevitFragment.Run(app, request, false, HeronOperationRegistry.RiskOf(op));

                // Revit's Temporary Hide/Isolate in the active view, and its
                // reset. The one transaction either opens is in
                // RevitTemporaryView, its own file for RevitWrite's reason: it
                // is the only thing reached from this switch that opens one,
                // and a reviewer should find it in one piece.
                case "isolate_temporary":
                    return RevitTemporaryView.Isolate(app,
                                                      Json.ReadString(request, "ids"),
                                                      Json.ReadString(request, "category"),
                                                      request);

                // Revit's own Hide Element / Hide Category under Temporary
                // Hide/Isolate (HH, HC) - row 5b-2024. ITS OWN NAME, so an
                // add-in older than it answers unknown_op rather than reading
                // a "hide" it does not know as an isolate.
                case "hide_temporary":
                    return RevitTemporaryView.Hide(app,
                                                   Json.ReadString(request, "ids"),
                                                   Json.ReadString(request, "category"),
                                                   request);

                case "reset_temporary":
                    return RevitTemporaryView.Reset(app, request);

                // D-157: REVIT'S OWN UNDO, sent only while Heron saw its last
                // kept change land and has seen nothing change the model
                // since - and, Q-88, only for the chat that kept it. No
                // transaction: a command is posted, and Revit runs it after
                // this returns. The whole request goes: the pinned model is
                // named in it as a kept change names it, and the chat is its
                // conversation.
                //
                // NOT `undo_last` OR `undo_guarded`, the older names for it: a
                // Revit still running an add-in built before the change must
                // not be able to take this request and post by its older rule
                // (see RevitUndo).
                case "undo_own":
                    return RevitUndo.Last(app, request, false, null);

                // THE SAME QUESTIONS, AND NOTHING SENT. Declared Read, so it
                // answers with Changes off - and says what the switches would
                // say to the real one, which is why the gate is asked here
                // for `undo_own` by name.
                case "undo_own_check":
                    return RevitUndo.Last(app, request, true, Gate("undo_own"));

                // Q-88: WHAT A CHAT STARTED BEFORE IT STILL SENDS. It cannot
                // say whose change it asks for, so it is refused with nothing
                // posted, in words it already reads as a refusal.
                case "undo_guarded":
                    return RevitUndo.OlderChat(false);
                case "undo_check":
                    return RevitUndo.OlderChat(true);

                // ROW 5b-1741: THE ACTIVITY PANE'S UNDO BUTTON - D-157's rule,
                // any chat's change, for the change the button sits beside.
                // Only for the pane's own job, asked again here where it is
                // routed, so no path round the refusal above reaches the post.
                case "undo_from_pane":
                    return RevitDispatcher.RunningFromPane
                        ? RevitUndo.FromPane(app, request) : RevitUndo.NotFromPane();

                // D-163: the Activity pane's Select and Zoom - selection and the
                // view only, no transaction. RevitShowElements says why each part.
                case "show_elements":
                    return RevitShowElements.Show(app, Json.ReadString(request, "ids"),
                        string.Equals(Json.ReadString(request, "zoom"), "true", StringComparison.Ordinal),
                        request);

                // THE WRITE PATH FOR FRAGMENTS. It stays in RevitFragment
                // rather than moving to RevitWrite.cs, and that is the one
                // place this repository's "all writes in one file" rule is
                // deliberately not followed. Splitting it would mean a second
                // copy of the document choice, the contract binding and the
                // compile - identical work, exercised half as often, drifting
                // from the half that is proven. The transaction is what makes
                // it a write, and it is nine lines; the executor is four
                // hundred. The gate is unchanged and sits above this switch:
                // the risk comes from the tool registry, by name.
                case "run_fragment_write":
                    return RevitFragment.Run(app, request, true, HeronOperationRegistry.RiskOf(op));

                // THE SAME WRITE EXECUTOR, reached under the two levels above
                // Modify (D-106). Nothing about the run differs from the case
                // above - the same TransactionGroup, kept only on apply - and
                // that is deliberate: every PUBLISH and ADMIN proof so far but
                // one was taken through that executor (export-parameters-to-
                // csv ran on the read path, which no longer carries either
                // level). What differs is
                // the risk the gate above read for the NAME, so it is the
                // owner's Publish or Admin switch that let this through, with
                // Changes, and nothing in the request could have said so.
                //
                // AND A REFUSAL AFTER ITS CODE RAN SAYS WHAT IT DID OUTSIDE THE
                // MODEL STANDS (FRAGMENT-ISSUES 5b row 1933): an export, a save
                // or a new file is beyond the group's rollback. OutsideStood
                // adds it only to a refusal, and only once the job's code ran.
                case "run_fragment_publish":
                case "run_fragment_admin":
                    return RevitFragment.OutsideStood(
                        RevitFragment.Run(app, request, true, HeronOperationRegistry.RiskOf(op)));

                default:
                    // Step 6 added the write path. It lives in its own file so
                    // that everything able to change a model is in one place a
                    // reviewer can read end to end, rather than interleaved
                    // with the reads that are already proven.
                    var written = RevitWrite.Run(app, request, op);
                    if (written != null) return written;

                    // Declared in the registry but with no handler here. That
                    // is a bug in Heron rather than a bad request, and saying
                    // so plainly is more use than repeating the op list.
                    return Json.Error("not_implemented",
                        "'" + op + "' is declared but Heron has no handler for it. " +
                        "That is a fault in Heron, not something you did.");
            }
        }

        /// <summary>
        /// Declared? Permitted? Not stopped? In that order, and all three
        /// before anything reaches a model.
        ///
        /// Returns null to let the operation proceed, or the refusal to send
        /// back instead of running it.
        /// </summary>
        private static string Gate(string op)
        {
            // 1. UNDECLARED IS REFUSED, never assumed harmless. The list of
            //    what IS available comes from the registry rather than being
            //    typed here - a hand-written copy of a table eventually
            //    disagrees with it.
            //
            //    THE SECOND OF TWO since row 5b-1742: RevitDispatcher.Dispatch
            //    refuses an undeclared name first, on the pipe's thread before
            //    the queue, so a busy Revit no longer answers it revit_busy.
            //    This stays for any door that reaches Run another way, and both
            //    say it in the registry's one set of words.
            if (!HeronOperationRegistry.IsDeclared(op))
            {
                return Json.Error("unknown_op", HeronOperationRegistry.Unknown(op));
            }

            var risk = HeronOperationRegistry.RiskOf(op);

            // 2. THE EMERGENCY STOP, and it deliberately blocks only what can
            //    CHANGE the model. Counting and selecting still work while
            //    stopped, which matters: diagnosing what went wrong is exactly
            //    what somebody does after pressing that button, and taking
            //    away the read tools at that moment would be the wrong help.
            if (HeronStop.IsStopped && risk >= HeronRisk.Modify)
            {
                return Json.Error("stopped", HeronStop.Message);
            }

            // 3. THE PERMISSION LEVEL - the three switches, looked at ONCE.
            //
            // One snapshot answers whether, why and which switch, so the owner
            // clicking Admin between two looks cannot produce a refusal that
            // names a switch he had just turned on. Nothing is looked at for
            // a level at or below the read-only ceiling, which is what
            // Allows() has always done. Since D-166 the switches are held in
            // this Revit's memory, set only from Heron's Settings window, and
            // heron.config is not read for them at all.
            if (risk > HeronPermissions.ReadOnlyCeiling)
            {
                var switches = HeronPermissions.Switches();
                var refusedBy = HeronPermissions.RefusedBy(risk, switches);
                if (refusedBy != null)
                {
                    var denied = HeronPermissions.Explain(risk, switches);

                    // WHICH SWITCH, IN THE CODE AS WELL AS THE WORDS. The chat
                    // reads the sentence; the banner over Revit has room for
                    // one line and reads the code, and "Not allowed to change
                    // the model" is the wrong line to show somebody whose
                    // Changes switch is on and whose Admin switch is off.
                    switch (refusedBy)
                    {
                        case HeronPermissions.AdminEnabledKey:
                            return Json.Error("admin_disabled", denied);
                        case HeronPermissions.PublishEnabledKey:
                            return Json.Error("publish_disabled", denied);
                        default:
                            return Json.Error("write_disabled", denied);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// How many elements are in the open model.
        ///
        /// The answer ALWAYS names the document it came from. A bare number is
        /// how somebody acts on a count that came from a model they were not
        /// looking at - the failure the field notes are about (docs/25).
        /// </summary>
        private static string CountElements(UIApplication app)
        {
            var doc = ActiveDocument(app);
            if (doc == null)
            {
                return Json.Error("no_document",
                    "No model is open in Revit. Open one and ask again.");
            }

            // WhereElementIsNotElementType: element TYPES are definitions, not
            // things placed in the model. Counting both would give a number
            // that matches nothing a modeller can see or select.
            var count = new FilteredElementCollector(doc)
                .WhereElementIsNotElementType()
                .GetElementCount();

            return Json.Ok(
                Json.Num("count", count),
                Identity(doc),
                Json.Bool("unsaved", doc.IsModified),
                Json.Str("counts", "placed elements, excluding types"));
        }

        /// <summary>
        /// A BIM word to a Revit category. HERON-REVIT-CAT-009.
        ///
        /// A modeller says "ducts". Revit means OST_DuctCurves, and means
        /// something different by duct fittings, flex duct and duct accessories
        /// - so the mapping is explicit and its plural, singular and spacing
        /// variants are listed rather than guessed at with string trimming.
        ///
        /// Step 4 resolves ducts. The table is the mechanism; adding a row is
        /// how the rest arrive, once each has been tried against a real model.
        /// </summary>
        private static readonly Dictionary<string, BuiltInCategory> Categories =
            new Dictionary<string, BuiltInCategory>(StringComparer.OrdinalIgnoreCase)
            {
                { "duct", BuiltInCategory.OST_DuctCurves },
                { "ducts", BuiltInCategory.OST_DuctCurves },
                { "ductwork", BuiltInCategory.OST_DuctCurves },
                { "duct curves", BuiltInCategory.OST_DuctCurves },

                // PIPES, ADDED 2026-09-16 UNDER THE RULE ABOVE - tried against
                // a real model first, not added because it looked obvious.
                // `select-by-category-name` was run against a project model
                // of 26,589 elements in Revit 2020, in a 3D view, and
                // returned 120 elements with `resolvedTo: Pipes` and 0 near
                // misses.
                //
                // IT WAS THE INCONSISTENCY THAT MADE THIS URGENT rather than
                // the missing feature: the FRAGMENTS resolve categories a
                // different way and always could, so a modeller was told
                // "Heron does not know the category 'pipes'" by a system that
                // had just counted 120 of them in the model in front of them.
                // FRAGMENT-ISSUES row 110.
                //
                // OST_PipeCurves is the PIPE, not its fittings or accessories
                // - the same distinction OST_DuctCurves draws above, and the
                // reason a count here will not match a Pipe Fittings schedule.
                { "pipe", BuiltInCategory.OST_PipeCurves },
                { "pipes", BuiltInCategory.OST_PipeCurves },
                { "pipework", BuiltInCategory.OST_PipeCurves },
                { "pipe curves", BuiltInCategory.OST_PipeCurves },

                // THE REST OF A RUN. A modeller asking for "the pipes" and
                // getting only OST_PipeCurves gets the straights and none of
                // the bends, valves or flexes - which is why selecting several
                // at once exists at all. Added 2026-09-16 with the comma
                // support above, for "pipes, pipe fittings".
                //
                // EACH IS VERIFIED BY RESOLUTION RATHER THAN BY COUNT. A model
                // with no pipe accessories is not evidence the row is wrong,
                // so what is checked is that the word resolves to the category
                // asked for - the same thing `resolvedTo: Pipes` established
                // for the rows above.
                { "pipe fitting", BuiltInCategory.OST_PipeFitting },
                { "pipe fittings", BuiltInCategory.OST_PipeFitting },
                { "fittings", BuiltInCategory.OST_PipeFitting },
                { "pipe accessory", BuiltInCategory.OST_PipeAccessory },
                { "pipe accessories", BuiltInCategory.OST_PipeAccessory },
                { "valves", BuiltInCategory.OST_PipeAccessory },
                { "flex pipe", BuiltInCategory.OST_FlexPipeCurves },
                { "flex pipes", BuiltInCategory.OST_FlexPipeCurves },
                { "pipe insulation", BuiltInCategory.OST_PipeInsulations },

                { "duct fitting", BuiltInCategory.OST_DuctFitting },
                { "duct fittings", BuiltInCategory.OST_DuctFitting },
                { "duct accessory", BuiltInCategory.OST_DuctAccessory },
                { "duct accessories", BuiltInCategory.OST_DuctAccessory },
                { "dampers", BuiltInCategory.OST_DuctAccessory },
                { "flex duct", BuiltInCategory.OST_FlexDuctCurves },
                { "flex ducts", BuiltInCategory.OST_FlexDuctCurves },
                { "duct insulation", BuiltInCategory.OST_DuctInsulations },
                { "air terminals", BuiltInCategory.OST_DuctTerminal },
                { "air terminal", BuiltInCategory.OST_DuctTerminal },
            };

        /// <summary>
        /// Selects everything of one category in the open model.
        ///
        /// Selecting is not a model change: it alters what is highlighted, not
        /// what exists, so it needs no transaction and Ctrl+Z has nothing to
        /// undo. It is still the first time Heron does something the user can
        /// SEE, which is why it is the Phase 0 goal.
        ///
        /// Scoped to the whole document, not the active view, and the answer
        /// says so. "Selected 126 ducts" means something different in a view
        /// than in a model, and a modeller reading a number must not have to
        /// guess which was meant.
        ///
        /// GOLDEN RULE 20 IS CHECKED HERE, BEFORE THE SELECTION MOVES, and
        /// checking it on the other side of the wire was not enough. The MCP
        /// server compared the pin against the REPLY - which arrives after
        /// SetElementIds has already run - so switching the active document
        /// mid-conversation highlighted every duct in the wrong model and then
        /// returned a refusal saying nothing had been sent to Revit. A refusal
        /// that arrives after the act is a description, not a guard. Found by
        /// a review 2026-09-11.
        ///
        /// `expectProject` is the caller's pinned project key, or empty when
        /// the chat has not pinned one yet. Empty means "do not check": a
        /// first request has nothing to compare against, and refusing it would
        /// make the pin unobtainable.
        /// </summary>
        private static string SelectByCategory(UIApplication app, string category,
                                               string request)
        {
            // A SELECTION BELONGS TO THE WINDOW IN FRONT, so the pinned model
            // must be the one there - asked FIRST, before a category is looked
            // up in the wrong model and long before SetElementIds (row
            // 5b-2389). Refused, never answered by switching windows: what the
            // modeller has in front, and what is selected in it, are theirs.
            var notInFront = RevitPinnedModel.NotInFront(app, request, "selected",
                                                         HeronPicture.BehindSelection);
            if (notInFront != null) return notInFront;

            // SEVERAL CATEGORIES, COMMA SEPARATED - "pipes, pipe fittings".
            //
            // WHY THIS IS HERE AND NOT IN A FRAGMENT. `select-by-categories`
            // already takes a list and works, but it is a FRAGMENT: it leaves
            // its elements in the chain, and `set-selection` - the only thing
            // that can put them where Revit's own selection can be seen -
            // needs them FROM that chain, which is reset between calls. So the
            // one job a modeller actually asks for, "show me the pipes and the
            // fittings", could not be done at all. Measured 2026-09-16.
            // docs/36 is the general fix; this is the narrow one that does not
            // wait for it.
            //
            // ONE UNKNOWN NAME REFUSES THE WHOLE REQUEST. Selecting three of
            // four categories and reporting a total is the failure this repo
            // exists to avoid: the number looks right, the selection is short,
            // and nothing says so. The refusal names the word that failed.
            var wanted = new List<BuiltInCategory>();
            var names = new List<string>();

            // NULL IS NOT A CATEGORY, AND IT USED TO BE A CRASH. Json.ReadString
            // returns null for an absent key, so a request with no `category`
            // at all reached Split and threw - caught by the dispatcher, which
            // is right, and shown to the modeller as "Object reference not set
            // to an instance of an object." The empty string was handled
            // beautifully twenty lines below, by the refusal written for
            // exactly this case. Treating null as empty is what lets the
            // request reach it. FRAGMENT-ISSUES section 5b, row 15.
            foreach (var part in (category ?? "").Split(','))
            {
                var name = part.Trim();
                if (name.Length == 0) continue;

                BuiltInCategory one;
                var refusal = ResolveCategory(name, out one);
                if (refusal != null)
                {
                    // ANY CATEGORY BY THE NAME REVIT SHOWS (FRAGMENT-ISSUES
                    // 5b-1470 (b), issue #799). The table above holds the MEP
                    // words a modeller says - "ductwork", "dampers" - and stays
                    // first; a word it does not hold now goes to the resolver
                    // every fragment's category uses, so "walls" or "Mechanical
                    // Equipment" selects instead of being refused. Only the
                    // SELECT path: the move tool keeps the table alone, because
                    // a looser word there would move the wrong things. A word
                    // neither knows still refuses the whole request.
                    var docForNames = app == null || app.ActiveUIDocument == null
                        ? null : app.ActiveUIDocument.Document;
                    BuiltInCategory shown;
                    if (docForNames != null
                        && RevitFragment.CategoryByShownName(docForNames, name, out shown)
                        && shown != BuiltInCategory.INVALID)
                        one = shown;
                    else
                    {
                        // THE REFUSAL SAYS BOTH ROUTES (5b-1470 b). The table's
                        // own sentence listed only its duct-and-pipe words, so a
                        // modeller read that nothing else could be selected.
                        refusal = Json.Error("unknown_category",
                            "Heron does not know the category '" + name + "'. Type it as "
                            + "Visibility/Graphics shows it - Walls, Doors, Mechanical Equipment - "
                            + "or one of the words it knows for ducts and pipes: "
                            + string.Join(", ", Known()) + ". Nothing was selected.");
                        return refusal;
                    }
                }

                // A NAME REPEATED, OR TWO WORDS FOR ONE CATEGORY ("pipe" and
                // "pipes"), MUST NOT SELECT IT TWICE. The ids would be
                // duplicated in the count and Revit would be handed the same
                // element more than once.
                if (!wanted.Contains(one))
                {
                    wanted.Add(one);
                    names.Add(name);
                }
            }

            if (wanted.Count == 0)
            {
                return Json.Error("no_category",
                    "No category was given. Try 'ducts', or several at once "
                    + "like 'pipes, pipe fittings'.");
            }

            var uiDoc = app == null ? null : app.ActiveUIDocument;
            var doc = uiDoc == null ? null : uiDoc.Document;
            if (doc == null)
            {
                return Json.Error("no_document",
                    "No model is open in Revit. Open one and ask again.");
            }

            // AND ITS PROJECT ID (`expectProject`), all a chat older than the
            // names sends.
            var otherProject = RevitPinnedModel.OtherProject(app, doc, request, "selected");
            if (otherProject != null) return otherProject;

            // ONE COLLECTOR PER CATEGORY, UNIONED. An element cannot be in two
            // Revit categories, so the union needs no de-duplication - but the
            // PER-CATEGORY counts are kept and reported, because "selected 231"
            // across three categories hides the one that returned nothing, and
            // that is usually the interesting one.
            var found = new List<ElementId>();
            var breakdown = new List<string>();

            for (int i = 0; i < wanted.Count; i++)
            {
                var these = new FilteredElementCollector(doc)
                    .OfCategory(wanted[i])
                    .WhereElementIsNotElementType()
                    .ToElementIds();

                found.AddRange(these);
                breakdown.Add(names[i] + " " + these.Count);
            }

            uiDoc.Selection.SetElementIds(found);

            return Json.Ok(
                Json.Num("selected", found.Count),
                Json.Str("category", category.Trim()),
                Json.Str("breakdown", string.Join(", ", breakdown.ToArray())),
                Json.Num("categories", wanted.Count),
                Identity(doc),
                Json.Str("scope", "the whole model, not just the active view"));
        }

        /// <summary>
        /// WHICH MODEL A REPLY IS ABOUT: the four fields the server's document
        /// pin compares, written once - the title, the file's path, and the
        /// two ids below. Every reader's reply takes them from here, so the
        /// next reader cannot leave one out.
        ///
        /// Fifteen list readers and Select by Category sent the title and the
        /// ids and never the path (row 5b-2377). A project on Revit 2020 to
        /// 2023 has no CreationGUID and shares its other id with every model of
        /// its template, and a family has neither on any release - so a list
        /// read from a second open file of the same name passed as the pinned
        /// model's.
        ///
        /// THE PATH IS NULL for a model never saved and for a detached copy, and
        /// that is an answer: this model has no file, so it is not a pinned
        /// file of the same title. A path Revit will not give is LEFT OUT, so
        /// null never means that; it does not cost the modeller the answer,
        /// and the pin then compares the title.
        /// </summary>
        internal static string Identity(Document doc)
        {
            string path = null;
            try { path = doc.PathName ?? ""; } catch (Exception) { path = null; }

            return string.Join(", ", new[]
            {
                Json.Str("document", doc.Title),
                path == null ? null : Json.Str("documentPath", path.Length == 0 ? null : path),
                Json.Str("projectKey", ProjectKey(doc)),
                Json.Str("creationGuid", CreationGuid(doc)),
            }.Where(field => field != null));
        }

        /// <summary>
        /// The UniqueId of the document's Project Information element, sent as
        /// `projectKey`. NOT the model's identity, whatever its name says.
        ///
        /// It was chosen 2026-09-11 as what a knowledge scope is named after,
        /// on the belief that it is created with the document. It is created
        /// with the TEMPLATE: a new project inherits the element, UniqueId
        /// included. Measured twice - two blank projects and an unrelated
        /// PIPE.rvt in Revit 2020 all reported 8764c510-...-0000c160 on
        /// 2026-09-15 (NEEDS-CHECKING E12), and "Heron loads test", a new
        /// project in Revit 2024, reported the same id on 2026-10-06, so
        /// Heron used Project2's kept loads answers in it without a question
        /// (FRAGMENT-ISSUES 5b-324). The server now files a project's answers
        /// under CreationGuid below (D-113).
        ///
        /// It is still sent, unchanged, for two jobs: the expectProject guard
        /// compares it (D-74 says that guard is no longer what keeps a write
        /// in the right model, and between two models made from one template
        /// it cannot tell them apart), and answers kept before D-113 were
        /// filed under it - the server finds them by it to ASK about them.
        ///
        /// A family document has no Project Information. Heron keeps no
        /// project knowledge for those, and null says so rather than
        /// inventing an identity they do not have.
        /// </summary>
        internal static string ProjectKey(Document doc)
        {
            if (doc == null) return null;
            var info = doc.ProjectInformation;
            return info == null ? null : info.UniqueId;
        }

        /// <summary>
        /// The MODEL's own id - Document.CreationGUID - sent as `creationGuid`,
        /// and what the server files a project's kept answers under (D-113).
        ///
        /// MEASURED, NOT ASSUMED, 2026-10-06. Read in Revit 2024 on "Heron
        /// loads test" it was c95db604-0abd-4bc5-9ebd-3ece37b3ce52 while its
        /// Project Information id was the template's. The same GUID heads the
        /// Global/History stream of the saved file, which made the rest
        /// readable from disk without Revit: the 18 projects on the owner's PC
        /// made from that template carry 18 different ones, and six copies of
        /// one model - a central, its local copies, a detached copy and plain
        /// file copies - all carry the same one. So it tells template-born
        /// projects apart and follows a model through Save As and a renamed
        /// file. A copy made to start another job keeps it too; that is Save
        /// As by another name, and D-113 says so.
        ///
        /// READ BY REFLECTION because it arrived at Revit 2024 (the table in
        /// the revit-version-support skill): a direct call would not compile
        /// for 2020 to 2023, and this one build serves all eight releases. On
        /// those four it returns null, and the server keeps nothing for the
        /// model rather than keep it where every template-born project would
        /// find it.
        ///
        /// Null on a family document too, as ProjectKey is: Heron keeps no
        /// project knowledge for a family. Null for an empty GUID, which names
        /// nothing.
        /// </summary>
        internal static string CreationGuid(Document doc)
        {
            if (doc == null || doc.IsFamilyDocument) return null;
            var property = CreationGuidProperty.Value;
            if (property == null) return null;
            var value = property.GetValue(doc, null);
            if (!(value is Guid)) return null;
            var guid = (Guid)value;
            return guid == Guid.Empty ? null : guid.ToString("D");
        }

        private static readonly Lazy<System.Reflection.PropertyInfo> CreationGuidProperty =
            new Lazy<System.Reflection.PropertyInfo>(() => typeof(Document).GetProperty("CreationGUID"));

        /// <summary>
        /// Which model a job's keep-without-asking grant is held for - D-138 -
        /// as the three strings RevitFragment's rollback witness keys a model
        /// by: its CreationGUID where the release has one, its path, its title.
        /// Two copies of one model open at once differ by path; a family not
        /// yet saved is told apart by its title.
        ///
        /// HERE, NOT IN RevitFragment, because HeronApplication asks it when a
        /// model closes, and naming RevitFragment there would load Roslyn
        /// outside the one guarded call (CallFragmentWarmUp). A Save As makes a
        /// new key, so a job's grant ends and the next change is asked - the
        /// safe side of a model whose name has just changed.
        /// </summary>
        internal static string DocumentKey(Document doc)
        {
            if (doc == null) return null;

            string guid = null;
            try { guid = CreationGuid(doc); } catch (Exception) { guid = null; }
            var path = "";
            try { path = doc.PathName ?? ""; } catch (Exception) { path = ""; }
            var title = "";
            try { title = doc.Title ?? ""; } catch (Exception) { title = ""; }

            return (guid ?? "") + "|" + path + "|" + title;
        }

        /// <summary>
        /// The model a request will run against, for the hold - D-141. The
        /// model the request names, chosen exactly as RevitFragment.Run
        /// chooses it - the path alone when one is sent, else a title only one
        /// open model has - and the model in front when it names none, which
        /// is where every other operation runs. Links are never it.
        ///
        /// NULL when a named model is not open, or two share its title. The
        /// operation then refuses on its own terms - no_such_document,
        /// ambiguous_document - before anything runs, so nothing is held or
        /// checked for a model nobody can reach.
        /// </summary>
        internal static Document HoldTarget(UIApplication app, string request)
        {
            if (app == null) return null;

            var wantedPath = Json.ReadString(request, "documentPath");
            var wanted = Json.ReadString(request, "document");
            var wantedId = Json.ReadString(request, "creationGuid");
            if (string.IsNullOrEmpty(wantedPath) && string.IsNullOrEmpty(wanted))
                return ActiveDocument(app);

            Document found = null;
            var matches = 0;
            foreach (Document candidate in app.Application.Documents)
            {
                if (candidate == null || candidate.IsLinked) continue;

                if (!string.IsNullOrEmpty(wantedPath))
                {
                    var here = "";
                    try { here = candidate.PathName ?? ""; } catch (Exception) { here = ""; }
                    if (here.Length > 0
                        && string.Equals(here, wantedPath, StringComparison.OrdinalIgnoreCase)
                        && !HeronPicture.OtherModel(wantedId, RevitPinnedModel.IdOf(candidate)))
                        return candidate;
                    continue;
                }

                if (string.Equals(candidate.Title, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    // Nor one with another id, nor a saved one for a model that
                    // had no file (row 5b-2398).
                    var id = RevitPinnedModel.IdOf(candidate);
                    if (HeronPicture.OtherModel(wantedId, id)) continue;
                    matches++;
                    if (HeronPicture.HasAFileNow(wantedPath, wantedId, RevitPinnedModel.PathOf(candidate), id)) continue;
                    found = candidate;
                }
            }
            return matches == 1 ? found : null;
        }

        /// <summary>
        /// Claims the request's model for its chat, or the refusal to send
        /// back instead of running - D-141. `key` is the model held, for the
        /// renewal when the request ends; null when none was.
        ///
        /// NEVER REFUSES FOR WANT OF A MODEL. With none open, or one that
        /// cannot be named, nothing is held and the operation says what is
        /// missing - a hold is about two chats, not about a model being there.
        /// </summary>
        private static string HoldModel(UIApplication app, string request, out string key)
        {
            key = null;
            Document doc;
            try { doc = HoldTarget(app, request); } catch (Exception) { doc = null; }
            if (doc == null) return null;

            key = DocumentKey(doc);
            var title = "";
            try { title = doc.Title ?? ""; } catch (Exception) { title = ""; }

            // A REQUEST THAT ONLY LOOKS - `revit_health`'s count, sent with
            // "claim": "no" - is refused like any other while another chat
            // holds the model, and claims nothing when it is free. It can
            // only narrow: no value of it gets past another chat's hold.
            var conversation = Json.ReadString(request, HeronConversation.EnvelopeField);
            var looking = string.Equals(Json.ReadString(request, "claim"), "no", StringComparison.Ordinal);
            var decided = looking
                ? HeronModelHold.Session.Check(conversation, key, title, DateTime.UtcNow, Quiet())
                : HeronModelHold.Session.Claim(conversation, key, title, DateTime.UtcNow, Quiet());
            if (looking) key = null;
            if (!decided.Granted)
            {
                key = null;
                HeronApplication.Log("Model hold: '" + title + "' refused to chat "
                    + HeronConversation.Short(conversation) + " - another chat holds it.");
                return Json.Error("model_in_use", decided.Message);
            }

            if (decided.NewlyHeld)
            {
                HeronApplication.Log("Model hold: '" + title + "' is now held by chat "
                    + HeronConversation.Short(conversation) + ".");
            }
            return null;
        }

        /// <summary>
        /// `release_models` - the chat says it is done, through revit_release.
        /// Frees the named model's hold, or every model's when the request
        /// names none - and only this chat's (HeronModelHold.Release). It
        /// reads and changes no model, so it never claims one.
        /// </summary>
        private static string ReleaseModels(UIApplication app, string request)
        {
            var conversation = Json.ReadString(request, HeronConversation.EnvelopeField);
            var named = !string.IsNullOrEmpty(Json.ReadString(request, "documentPath"))
                     || !string.IsNullOrEmpty(Json.ReadString(request, "document"));

            string model = null;
            if (named)
            {
                Document doc;
                try { doc = HoldTarget(app, request); } catch (Exception) { doc = null; }
                if (doc == null)
                {
                    return Json.Ok(
                        Json.Num("freed", 0),
                        Json.Str("message", "That model is not open in this Revit, so this chat "
                            + "holds nothing there. Nothing was changed."));
                }
                model = DocumentKey(doc);
            }

            var freed = HeronModelHold.Session.Release(conversation, model, DateTime.UtcNow, Quiet());
            if (freed.Count > 0)
            {
                HeronApplication.Log("Model hold: chat " + HeronConversation.Short(conversation)
                    + " said it is done with " + string.Join(", ", freed.ToArray()) + ".");
            }

            return Json.Ok(
                Json.Num("freed", freed.Count),
                Json.Str("models", string.Join(", ", freed.ToArray())),
                Json.Str("message", freed.Count == 0
                    ? "This chat held no model " + (named ? "there" : "in this Revit")
                      + ", so there was nothing to free. Nothing was changed."
                    : "Freed " + string.Join(", ", freed.ToArray()) + ". Another chat can use "
                      + (freed.Count == 1 ? "it" : "them") + " now; this chat can come back "
                      + "to " + (freed.Count == 1 ? "it" : "them") + " later. Nothing in the "
                      + "model was changed."));
        }

        /// <summary>
        /// bridge.modelHoldMinutes, read fresh each time as the lease reads its
        /// own - a setting changed with Revit open counts from the next request.
        /// </summary>
        internal static TimeSpan Quiet()
        {
            return HeronModelHold.QuietFor(
                HeronConfig.Load().GetInt(HeronModelHold.MinutesKey, HeronModelHold.DefaultMinutes));
        }

        /// <summary>
        /// A BIM word to a Revit category, or the refusal to give back.
        ///
        /// Shared with the write path on purpose. One table means "ducts"
        /// cannot mean OST_DuctCurves when Heron SELECTS and something else
        /// when it MOVES - which is the kind of divergence that is invisible
        /// in review and obvious only in the model afterwards.
        ///
        /// This paragraph sat above ProjectKey until 2026-09-21, stacked as a
        /// second summary on an unrelated method while the one it describes
        /// carried none - in a repository where the comment is the design
        /// record. FRAGMENT-ISSUES section 5b, row 16.
        /// </summary>
        internal static string ResolveCategory(string category, out BuiltInCategory builtIn)
        {
            builtIn = BuiltInCategory.INVALID;

            if (string.IsNullOrEmpty(category))
            {
                return Json.Error("no_category",
                    "No category was given. Try 'ducts'.");
            }

            if (!Categories.TryGetValue(category.Trim(), out builtIn))
            {
                return Json.Error("unknown_category",
                    "Heron does not know the category '" + category + "' yet. " +
                    "It understands: " + string.Join(", ", Known()) + ".");
            }

            return null;
        }

        private static string[] Known()
        {
            var names = new List<string>();
            foreach (var key in Categories.Keys) names.Add(key);
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names.ToArray();
        }

        /// <summary>
        /// The document in front, resolved fresh every single time.
        ///
        /// Never cache a Document (docs/03 section 4). Revit invalidates it
        /// when the user closes or switches model, and a held reference is how
        /// a tool ends up answering about a model that was closed twenty
        /// minutes ago - or writing to one.
        ///
        /// ActiveUIDocument is null on the start screen, which is an ordinary
        /// state and not an error.
        /// </summary>
        internal static Document ActiveDocument(UIApplication app)
        {
            if (app == null) return null;
            var uiDoc = app.ActiveUIDocument;
            return uiDoc == null ? null : uiDoc.Document;
        }
    }
}
