// Heron-Agent:  HERON-REVIT-CON-001, HERON-REVIT-HLT-025, HERON-REVIT-UI-022, HERON-OPS-STP-007
// Heron-Step:   1
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Globalization;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Connecting and disconnecting, in the one place that does it.
    ///
    /// TWO THINGS NOW ASK FOR IT - the ribbon button and the Bridge Status
    /// window - and a second copy of these six lines is how the ribbon
    /// picture ends up disagreeing with the bridge. The picture is the state
    /// (see the ribbon skill), so whatever flips the bridge has to be the
    /// thing that repaints the button, every time, including when it fails.
    ///
    /// IT THROWS RATHER THAN REPORTING. The two callers say it differently -
    /// a ribbon command hands Revit a `message`, a window writes a line in
    /// its own footer - so the wording belongs to them and only the doing
    /// belongs here.
    /// </summary>
    internal static class HeronBridgeToggle
    {
        /// <summary>
        /// Flips the bridge, and leaves the ribbon picture telling the truth.
        ///
        /// <paramref name="where"/> is for the log alone, and it earns its
        /// place: "Connected from the ribbon" and "Connected from Bridge
        /// Status" answer different questions on the day a session turns out
        /// to have been connected by somebody who does not remember doing it.
        /// </summary>
        internal static void Toggle(string where)
        {
            var bridge = HeronApplication.Bridge;
            if (bridge == null)
                throw new InvalidOperationException(
                    "Heron did not start, so there is nothing to connect. The log that says why is in "
                    + HeronPaths.Logs + ".");

            try
            {
                if (bridge.IsRunning)
                {
                    bridge.Stop();
                    // The person took this Revit back, as the lease's own
                    // Clear says on stopping - so no chat holds any of its
                    // models either (D-141).
                    HeronModelHold.Session.Clear();
                    HeronApplication.SetBridgeIcon(false);
                    HeronApplication.Log("Disconnected from " + where + ".");
                    return;
                }

                bridge.Start();
                HeronApplication.SetBridgeIcon(true);
                HeronApplication.Log("Connected from " + where + ".");
            }
            catch
            {
                // The icon follows what the bridge ACTUALLY is, not what was
                // attempted. A half-started bridge rolls itself back, so this
                // reads false - and the button must not claim otherwise.
                HeronApplication.SetBridgeIcon(bridge.IsRunning);
                throw;
            }
        }
    }

    /// <summary>
    /// Remember my switches, as the add-in uses it - D-253. HeronSwitchMemory
    /// holds the rules and runs without Revit; this holds the words around it
    /// and where they are said.
    ///
    /// EVERY CALL CATCHES. A memory that cannot be read or written costs the
    /// memory, never the connection and never a switch.
    /// </summary>
    internal static class HeronRemember
    {
        internal const string Name = "Remember my switches";

        /// <summary>
        /// Which switches are on now, and which of them the press on the ribbon
        /// brought back - for the places that say this Revit is connected:
        /// Bridge Status, and the Heron button's own hover text. Made from the
        /// switches at each call, never kept: a sentence kept from the press
        /// went on saying "on" of a switch turned off since. Null when Changes,
        /// Admin and Publish are off and Ask to Delete is on.
        /// </summary>
        internal static string Now()
        {
            try { return HeronPermissions.NowSentence(); }
            catch (Exception ex)
            {
                HeronApplication.Log("Which switches are on could not be put in words: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Whether what is saved may still bring a switch back - read fresh,
        /// never cached. NOT only a file that opened just now: see
        /// HeronSwitchMemory.MayWork.
        /// </summary>
        internal static bool IsOn()
        {
            return HeronSwitchMemory.MayWork(State());
        }

        private static HeronMemoryState State()
        {
            try { return HeronSwitchMemory.OnThisPc().Look().State; }
            catch (Exception ex)
            {
                HeronApplication.Log(Name + " could not be read: " + ex.Message);
                return HeronMemoryState.NotReadable;
            }
        }

        /// <summary>
        /// After the press on the ribbon that connected Heron. ConnectCommand
        /// is its one caller, and tests/test_switch_memory.py counts it.
        ///
        /// NO BOX WHEN ALL WENT WELL: Bridge Status, the button's hover text
        /// and the log say what came back. A saved file that could not be used
        /// is a failure, and is said in a box - once (HeronSwitchMemory).
        /// </summary>
        internal static void BringBack()
        {
            try
            {
                var back = HeronSwitchMemory.OnThisPc().BringBack();
                HeronApplication.SetBridgeHover();
                if (back.Said != null)
                    HeronApplication.Log(Name + ", at the press on the ribbon: " + back.Said);
                if (back.Problem == null) return;

                HeronApplication.Log(Name + ": " + back.Problem);
                TaskDialog.Show("Heron - " + Name, back.Problem);
            }
            catch (Exception ex)
            {
                HeronApplication.Log(Name + " failed at the press on the ribbon: " + ex);
            }
        }

        // The last fault SaveOwed logged, so that a file nobody can write is
        // one line in the log and not one every fifteen seconds.
        private static string _owedLogged;

        /// <summary>
        /// Gives what is saved the safe side it is still owed: a switch an
        /// administrator's policy was seen to hold off, or one turned to its
        /// safe side when the file could not be written. Revit's thread, while
        /// it is idle, when Settings opens and when Revit closes.
        /// </summary>
        internal static void SaveOwed()
        {
            try
            {
                var problem = HeronSwitchMemory.OnThisPc().SaveOwed();
                if (problem != null && problem != _owedLogged) HeronApplication.Log(Name + ": " + problem);
                _owedLogged = problem;
            }
            catch (Exception ex)
            {
                HeronApplication.Log(Name + " could not save what it owes: " + ex.Message);
            }
            HeronApplication.SetBridgeHover();
        }

        /// <summary>
        /// That Heron forgot what was saved while no window was open to say so -
        /// for Settings, as it opens, and once. Null when there is no such word.
        /// </summary>
        internal static string Unsaid()
        {
            try { return HeronSwitchMemory.OnThisPc().Unsaid(); }
            catch (Exception ex)
            {
                HeronApplication.Log(Name + ": whether it went off by itself could not be read: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// After a press in Settings: saves whichever of the four moved, when
        /// it is on. Null when all is well; otherwise the sentence for the
        /// window.
        /// </summary>
        internal static string Changed(HeronRememberedSwitches before)
        {
            HeronApplication.SetBridgeHover();
            try
            {
                var problem = HeronSwitchMemory.OnThisPc().Changed(before, HeronPermissions.Remembered());
                if (problem != null) HeronApplication.Log(Name + ": " + problem);
                return problem;
            }
            catch (Exception ex)
            {
                HeronApplication.Log(Name + " could not save a press: " + ex);
                return "The switch changed, but Heron could not save it for next time. " + ex.Message;
            }
        }

        // ------------------------------------------------------------------
        // WHAT HAPPENS AT THE NEXT START, IN ONE PLACE. Every sentence about it
        // depends on this row, so none of them is written anywhere else: with
        // the row off they are what each question always said. A file that is
        // there and cannot be used just now - unreadable, or another version of
        // Heron's - is a third state, and each sentence is true in it too.
        // ------------------------------------------------------------------

        /// <summary>The one line in the row.</summary>
        internal static string RowLine()
        {
            switch (State())
            {
                case HeronMemoryState.Kept:
                    return "Changes, Admin, Publish and Ask to Delete come back as you left them when you "
                           + "press Heron on the ribbon to connect.";
                case HeronMemoryState.NotReadable:
                    return "Heron cannot read what it saved just now. Turn this off to remove it.";
                case HeronMemoryState.OtherVersion:
                    return "Saved by another version of Heron, which can still use it. Turn this off to remove it.";
                default:
                    return "Off: you set Changes, Admin, Publish and Ask to Delete at every start.";
            }
        }

        /// <summary>For Changes, Admin and Publish, on the way ON.</summary>
        internal static string StaysOn()
        {
            var state = State();
            if (state == HeronMemoryState.Kept)
                return "This stays on until you turn it off. A Revit always starts with it off, and it comes "
                       + "back when you press Heron on the ribbon to connect - " + Name + " is on. ";
            return HeronSwitchMemory.MayWork(state)
                ? "This stays on until you turn it off or close Revit. A Revit always starts with it off. "
                : "This stays on until you turn it off or close Revit - it is off again every time Revit starts. ";
        }

        /// <summary>For Ask to Delete, on the way OFF.</summary>
        internal static string StaysOff()
        {
            var state = State();
            if (state == HeronMemoryState.Kept)
                return "A Revit always starts with it on, and it goes off again when you press Heron on the "
                       + "ribbon to connect - " + Name + " is on.";
            return HeronSwitchMemory.MayWork(state)
                ? "A Revit always starts with it on."
                : "This is on again whenever Revit starts.";
        }

        /// <summary>The note under the rows in Heron's Settings.</summary>
        internal static string Note()
        {
            var state = State();
            return "Admin and Publish work only while Changes is on.\n"
                   + "Whenever Revit starts, Changes, Admin and Publish are off and Ask to Delete is on"
                   + (state == HeronMemoryState.Kept
                       ? " - until you press Heron on the ribbon to connect. Then all four come back as you "
                         + "left them, unless a chat has already worked in that Revit."
                       : HeronSwitchMemory.MayWork(state)
                           ? " - until you press Heron on the ribbon to connect. Then what is saved may come back."
                           : ".")
                   + " Ask to Keep and the Companion stay as you leave them.";
        }
    }

    /// <summary>
    /// Connects this Revit session, or disconnects it. One button, both ways.
    ///
    /// Connecting is deliberately explicit. A Revit that was never connected
    /// is invisible to every chat - the behaviour proven in the field
    /// (docs/00e) and worth keeping: nothing reaches a model the user did not
    /// offer up. Disconnecting is the same property in reverse, and it is the
    /// only way to take a session back without closing Revit.
    ///
    /// There is no dialog on success. The button's own picture changes - lit
    /// when connected, dark when not - so the state is visible from across the
    /// room and stays visible, which a dialog that has been dismissed does not.
    /// Only a real failure interrupts, through Revit's own message mechanism.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class ConnectCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            var bridge = HeronApplication.Bridge;
            if (bridge == null)
            {
                // Asked for, never written out. A literal path here is exactly how the
                // %APPDATA% / %LOCALAPPDATA% drift got in the first time.
                message = "Heron did not start. The log that says why is in "
                        + HeronPaths.Logs + ".";
                return Result.Failed;
            }

            try
            {
                var wasRunning = bridge.IsRunning;
                HeronBridgeToggle.Toggle("the ribbon");

                // REMEMBER MY SWITCHES - D-253, and THE ONE PLACE it brings
                // them back: the modeller's own press, here, that connected
                // Heron. Not in Toggle, which Bridge Status uses too, and not
                // at start-up, where bridge.autoConnect starts the bridge.
                // commandData is null when code CALLED this command, and then
                // nothing comes back. Code can also POST it, and Revit then
                // fills commandData as for a press - so once a chat has had
                // anything run in this Revit, HeronPermissions brings nothing
                // back whoever pressed (ChatRan).
                if (!wasRunning && bridge.IsRunning && commandData != null)
                    HeronRemember.BringBack();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // NO SetBridgeIcon HERE ANY MORE. It used to be, and it had
                // to be - but the rule it enforced moved into Toggle, which
                // repaints from what the bridge ACTUALLY is before it
                // rethrows. Doing it twice would not be wrong, only a second
                // place that has to be remembered, which is how the first
                // copy of this rule went stale.
                HeronApplication.Log("Bridge toggle failed: " + ex);

                // WHAT HAPPENED, THEN WHAT TO DO NEXT. This handed the
                // modeller a raw .NET sentence with no second half - the same
                // shape as the startup dialog, in a different file, which is
                // why fixing one would not have found the other. Revit's own
                // words are kept and attributed rather than presented as
                // Heron's. FRAGMENT-ISSUES section 5b, row 20.
                message = "Heron could not connect or disconnect the bridge, so nothing " +
                          "changed. Your model is untouched. The log that says why is in " +
                          HeronApplication.LogDirectory + ". Windows said: " + ex.Message;
                return Result.Failed;
            }
        }
    }

    /// <summary>
    /// Turns Heron's ability to change the model on, or off. One button,
    /// both ways - the same shape as ConnectCommand, for the same reason.
    ///
    /// It sets the switch D-19 defined. Until D-166 that was write.enabled in
    /// heron.config, which any program running as the modeller could edit;
    /// since 2026-11-16 it is held in this Revit's memory by HeronPermissions,
    /// set only here, and off whenever Revit starts. The state is
    /// VISIBLE - a session somebody left writable does not look identical to
    /// a safe one.
    ///
    /// Turning it ON asks first. Turning it OFF never does: making the safe
    /// direction slower is how people learn to click through warnings, and
    /// there is nothing to confirm about becoming read-only.
    ///
    /// NO TRANSACTION, and it touches no element, and since D-166 no file.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class WriteToggleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var enabled = HeronPermissions.WriteEnabled();

                // HELD OFF BY THE ADMINISTRATOR'S CEILING (D-166 layer 3): no
                // question is asked, because no answer could turn it on.
                if (!enabled && HeronPermissions.Switches().ChangesLocked)
                {
                    TaskDialog.Show("Heron - Changes", HeronSwitchToggle.HeldOffMessage("Changes"));
                    HeronApplication.Log("Write toggle: held off by the PC's policy. Still off.");
                    return Result.Cancelled;
                }

                if (!enabled)
                {
                    // The one dialog this command is allowed: a confirmation
                    // BEFORE a risky change, which is what turning this on is.
                    // It names what becomes possible rather than asking "are
                    // you sure" about nothing in particular.
                    //
                    // A WINDOW SINCE 2026-09-20, asked for by the owner in the
                    // same breath as Bridge Status. What changed and why is
                    // written up on HeronChangesWindow; the short version is
                    // that the sentence which matters - Heron will be able to
                    // move, edit and create elements - sat at the same weight
                    // as the sentence about heron.config.
                    var answer = HeronChangesWindow.Ask(HeronApplication.Log);

                    // NULL IS NOT NO. The window could not be drawn, so
                    // nobody has been asked yet - and a permission question
                    // that answers itself is the one outcome this must never
                    // have, in either direction. Saying no here would be
                    // safe and would also be a lie about what the user
                    // chose, and they would press the padlock again and
                    // watch nothing happen.
                    if (!answer.HasValue) answer = AskPlainly();

                    if (answer != true)
                    {
                        HeronApplication.Log("Write toggle: offered, declined. Still off.");
                        return Result.Cancelled;
                    }
                }

                var now = HeronPermissions.SetWriteEnabled(!enabled);
                HeronApplication.Log("Write permission set to " + now + " from Heron's Settings.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Write toggle failed: " + ex);
                // NO FILE IS NAMED (D-166): there is none to change instead,
                // and naming one is how an AI was once told to turn this on.
                message = "Could not change whether Heron may edit models, so it is as it "
                        + "was. Revit said: " + ex.Message;
                return Result.Failed;
            }
        }

        /// <summary>
        /// The same question with no window around it. TRUE to turn changes
        /// on.
        ///
        /// Word for word what the ribbon padlock asked before the window
        /// existed, deliberately unchanged: a fallback that has already been
        /// used in Revit is worth more than a better sentence nobody has ever
        /// read. It is reached only when the window will not draw, which a
        /// WPF window inside a host application has more ways to do than a
        /// TaskDialog has.
        ///
        /// ONE SENTENCE CHANGED, 2026-10-18: it said "It still previews first
        /// and still asks before keeping anything", and since D-138 the Keep
        /// or Discard box is off until Ask to Keep is turned on. A rail that
        /// stops being true is changed, however proven the sentence was.
        /// </summary>
        private static bool AskPlainly()
        {
            var ask = new TaskDialog("Let Heron change this model?")
            {
                MainInstruction = "Allow Heron to change models?",
                MainContent =
                    "Heron will be able to move, edit and create elements when you ask it to. "
                    + "Every change is one Ctrl+Z, and Ask to Keep in Heron's Settings shows each "
                    + "change first for Keep or Discard when it is on.\n\n"
                    + HeronRemember.StaysOn()
                    + "Heron's Settings window shows which state you are in.",
                CommonButtons = TaskDialogCommonButtons.None,
                AllowCancellation = true
            };
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink1,
                "Turn changes on", "Heron may change models until you turn this off.");
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink2,
                "Leave it off", "Heron keeps reading only. Nothing changes.");

            return ask.Show() == TaskDialogResult.CommandLink1;
        }
    }

    /// <summary>
    /// Turning Admin or Publish on or off - D-106. What WriteToggleCommand
    /// does for Changes, once, for the two switches added beside it.
    ///
    /// WriteToggleCommand ITSELF IS LEFT AS IT WAS. It has been pressed in
    /// Revit and its window has been seen (NEEDS-CHECKING Z10); these two have
    /// not. Folding it in here would put a proven button behind unproven code
    /// for the sake of sharing a dozen lines.
    ///
    /// THE SAME SHAPE, AND IT IS THE SHAPE THAT MATTERS: asks on the way on,
    /// never on the way off; a window that could not be drawn is asked again
    /// plainly, never taken as an answer; NO TRANSACTION and no element - it
    /// sets a switch held in this Revit's memory (D-166). Heron's Settings
    /// reads the setting back and draws it.
    /// </summary>
    internal static class HeronSwitchToggle
    {
        internal static Result Toggle(
            string name,
            Func<bool> read,
            Func<bool, bool> write,
            Func<HeronSwitchQuestion> question,
            ref string message)
        {
            try
            {
                var enabled = read();

                // HELD OFF BY THE ADMINISTRATOR'S CEILING (D-166 layer 3).
                var snapshot = HeronPermissions.Switches();
                var heldOff = name == "Admin" ? snapshot.AdminLocked
                            : name == "Publish" ? snapshot.PublishLocked : false;
                if (!enabled && heldOff)
                {
                    TaskDialog.Show("Heron - " + name, HeldOffMessage(name));
                    HeronApplication.Log(name + " toggle: held off by the PC's policy. Still off.");
                    return Result.Cancelled;
                }

                if (!enabled)
                {
                    // Built at the moment of asking, so the line about
                    // Changes being off is true when it is read.
                    var asked = question();
                    var answer = HeronSwitchWindow.Ask(asked, HeronApplication.Log);

                    // NULL IS NOT NO - WriteToggleCommand says why.
                    if (!answer.HasValue) answer = AskPlainly(asked);

                    if (answer != true)
                    {
                        HeronApplication.Log(name + " toggle: offered, declined. Still off.");
                        return Result.Cancelled;
                    }
                }

                var now = write(!enabled);
                HeronApplication.Log(name + " switch set to " + now + " from Heron's Settings.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                HeronApplication.Log(name + " toggle failed: " + ex);
                message = "Could not change Heron's " + name + " switch, so it is as it was. " +
                          "Revit said: " + ex.Message;
                return Result.Failed;
            }
        }

        /// <summary>
        /// What a switch held off by the administrator's ceiling says when it
        /// is pressed - D-166 layer 3. Names who can help, not a file.
        /// </summary>
        internal static string HeldOffMessage(string name)
        {
            return "Heron's " + name + " switch is held off on this PC by a Windows policy - one " +
                   "its administrator set, or one Heron could not read. It cannot be turned on " +
                   "here while that policy stands; ask whoever looks after this PC.";
        }

        /// <summary>The Settings row's line for a switch the ceiling holds off.</summary>
        internal const string HeldOffLine = "Held off on this PC by its administrator.";

        /// <summary>
        /// Changes is off right now: turning this switch on alone will let
        /// nothing through yet. Said in the question rather than discovered at
        /// the first refusal. Null when Changes is on.
        /// </summary>
        internal static string ChangesOffLine(string name)
        {
            return HeronPermissions.WriteEnabled()
                ? null
                : "Changes is off - " + name + " needs it on too.";
        }

        /// <summary>
        /// The same question with no window around it, for when the window
        /// will not draw. TRUE to turn the switch on.
        ///
        /// ENTER LANDS ON "LEAVE IT OFF". The window has no default button
        /// for this reason; a TaskDialog always has one, so it is pointed at
        /// the safe answer.
        /// </summary>
        private static bool AskPlainly(HeronSwitchQuestion asked)
        {
            var content = asked.What;
            if (!string.IsNullOrEmpty(asked.Caution)) content += "\n\n" + asked.Caution;
            if (!string.IsNullOrEmpty(asked.ChangesOff)) content += "\n\n" + asked.ChangesOff;
            content += "\n\n" + HeronRemember.StaysOn() +
                       "Heron's Settings window shows which state " + asked.Name + " is in.";

            var ask = new TaskDialog("Heron - " + asked.Name)
            {
                MainInstruction = asked.Headline,
                MainContent = content,
                CommonButtons = TaskDialogCommonButtons.None,
                AllowCancellation = true
            };
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink1,
                asked.TurnOn, "Heron may do this until you turn " + asked.Name + " off.");
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink2,
                "Leave it off", "Nothing changes.");
            ask.DefaultButton = TaskDialogResult.CommandLink2;

            return ask.Show() == TaskDialogResult.CommandLink1;
        }
    }

    /// <summary>
    /// Turns Heron's Admin switch on or off - D-106. While it is on, with
    /// Changes, Heron may run what is declared ADMIN: add a project or global
    /// parameter, create a workset, start a new family document.
    ///
    /// Asked for after ADD_PROJECT_PARAMETER was refused on 2026-09-28 -
    /// every level above Modify was out of reach, whatever the owner said.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class AdminToggleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            return HeronSwitchToggle.Toggle(
                "Admin",
                HeronPermissions.AdminEnabled,
                HeronPermissions.SetAdminEnabled,
                Question,
                ref message);
        }

        /// <summary>
        /// What turning Admin on is asked as. Every tick is true in the code;
        /// the amber line is what Ctrl+Z will not take back.
        /// </summary>
        private static HeronSwitchQuestion Question()
        {
            return new HeronSwitchQuestion
            {
                Name = "Admin",
                Icon = HeronApplication.AdminUnlockedIcon,
                Headline = "Turn Admin on?",
                What = "Heron can add parameters, worksets and new families.",
                Caution = "Ctrl+Z won't undo the shared parameter file.",
                ChangesOff = HeronSwitchToggle.ChangesOffLine("Admin"),
                Note = "The chat is still told to ask you before it deletes, purges, changes " +
                       "a workset or touches a link - Admin does not change that.",
                TurnOn = "Turn on",
            };
        }
    }

    /// <summary>
    /// Turns Heron's Publish switch on or off - D-106. While it is on, with
    /// Changes, Heron may run what is declared PUBLISH: export, print, save,
    /// sync with central.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class PublishToggleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            return HeronSwitchToggle.Toggle(
                "Publish",
                HeronPermissions.PublishEnabled,
                HeronPermissions.SetPublishEnabled,
                Question,
                ref message);
        }

        /// <summary>What turning Publish on is asked as. See AdminToggleCommand.</summary>
        private static HeronSwitchQuestion Question()
        {
            return new HeronSwitchQuestion
            {
                Name = "Publish",
                Icon = HeronApplication.PublishUnlockedIcon,
                Headline = "Turn Publish on?",
                What = "Heron can export, print, save and sync with central.",
                Caution = "Ctrl+Z can't undo an export, a save or a sync.",
                ChangesOff = HeronSwitchToggle.ChangesOffLine("Publish"),
                Note = "The chat is told never to save, sync or export on its own - only when " +
                       "you ask, for that one request.",
                TurnOn = "Turn on",
            };
        }
    }

    /// <summary>
    /// Turns Revit's Keep or Discard question on or off - D-138, the Ask to
    /// Keep button. It writes write.askBeforeKeeping, the switch D-126 read
    /// and only heron.config could set.
    ///
    /// THE OTHER WAY ROUND FROM THE PADLOCKS. Changes, Admin and Publish are
    /// safe OFF, so they ask on the way on. This one is safe ON - Revit asks
    /// before a change is kept - so it asks on the way OFF, once, in the same
    /// window, and never on the way on: making the safe direction slower is
    /// how people learn to click through warnings. HeronSwitchToggle is left
    /// as it is for the same reason AdminToggleCommand gives about
    /// WriteToggleCommand - three proven-shaped buttons are not bent to serve
    /// a fourth that points the other way.
    ///
    /// EITHER WAY A JOB'S GRANT ENDS HERE. Off makes it moot; turned on again,
    /// the next change is asked - "switches the box off and on" is how the
    /// owner takes a grant back.
    ///
    /// NO TRANSACTION and no element - it edits a file in the user's own data
    /// folder, and Heron's Settings draws what was written.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class AskToKeepToggleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var asks = HeronPermissions.AsksBeforeKeeping();

                if (asks)
                {
                    var asked = Question();
                    var answer = HeronSwitchWindow.Ask(asked, HeronApplication.Log);

                    // NULL IS NOT NO - WriteToggleCommand says why.
                    if (!answer.HasValue) answer = AskPlainly(asked);

                    if (answer != true)
                    {
                        HeronApplication.Log("Ask to Keep toggle: offered, declined. Still on.");
                        return Result.Cancelled;
                    }
                }

                var ended = HeronKeepGrant.Session.End();
                if (ended != null)
                    HeronApplication.Log(HeronKeepGrant.EndedLine(HeronKeepGrant.EndedSwitch, ended));

                var now = HeronPermissions.SetAsksBeforeKeeping(!asks);
                HeronApplication.WatchKeepGrant();
                HeronApplication.Log("Ask to Keep switch set to " + now + " from Heron's Settings.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                HeronApplication.WatchKeepGrant();

                HeronApplication.Log("Ask to Keep toggle failed: " + ex);
                message = "Could not change whether Revit asks Keep or Discard, so it is as it " +
                          "was. The setting is write.askBeforeKeeping in " + HeronConfig.FilePath +
                          " and can be changed there instead. Revit said: " + ex.Message;
                return Result.Failed;
            }
        }

        /// <summary>
        /// What turning the question off is asked as. Every tick is true in the
        /// code: each change is still its own named undo step (D-126's group),
        /// a DRAFT's one run is asked whatever this says (D-119's "ask" is not
        /// read through this switch), and turning it on is read fresh at the
        /// next change.
        /// </summary>
        private static HeronSwitchQuestion Question()
        {
            return new HeronSwitchQuestion
            {
                Name = "Ask to Keep",
                Icon = HeronApplication.KeepNotAskingIcon,
                Headline = "Stop asking Keep or Discard?",
                What = "Changes from a chat are kept at once.",
                Promises = new[]
                {
                    "Ctrl+Z still undoes each change.",
                },
                Caution = "Exports and saves happen without asking too.",
                Note = "To stop the box for one job only, leave this on and choose \"" +
                       HeronKeepGrant.KeepRestLink + "\" in the box.",
                TurnOn = "Stop asking",
                Decline = "Keep asking",
            };
        }

        /// <summary>
        /// The same question with no window around it, for when the window
        /// will not draw. TRUE to stop asking. ENTER LANDS ON "KEEP ASKING" -
        /// the safe answer, as HeronSwitchToggle's fallback points at its own.
        /// </summary>
        private static bool AskPlainly(HeronSwitchQuestion asked)
        {
            var ask = new TaskDialog("Heron - " + asked.Name)
            {
                MainInstruction = asked.Headline,
                MainContent = asked.What + "\n\n" + asked.Caution + "\n\n" +
                              "Ctrl+Z still takes each change to the model back as one step. " +
                              "This stays off until you turn it on again, including after Revit " +
                              "restarts. Heron's Settings window shows which state " +
                              "you are in.",
                CommonButtons = TaskDialogCommonButtons.None,
                AllowCancellation = true
            };
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink1,
                asked.TurnOn, "Changes from a chat are kept without the Keep or Discard box.");
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink2,
                asked.Decline, "Revit goes on asking. Nothing changes.");
            ask.DefaultButton = TaskDialogResult.CommandLink2;

            return ask.Show() == TaskDialogResult.CommandLink1;
        }
    }

    /// <summary>
    /// COMMANDS - opens the Heron panel of saved commands (docs/49), a row in
    /// the Heron button's menu like Free this model, never a ribbon button of
    /// its own (D-150: the ribbon holds three things). It only shows the
    /// pane; nothing in the pane touches the Revit API. No availability
    /// class, like Free this model: Revit greys it on the start screen, where
    /// there is no model to run a command on.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class CommandsPaneCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var pane = commandData.Application.GetDockablePane(HeronCommandsPane.Id);
                if (pane.IsShown()) pane.Hide();
                else pane.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("The Heron Commands panel could not be shown: " + ex);
                message = "Heron could not open its Commands panel. Your model is untouched. " +
                          "Revit said: " + ex.Message;
                return Result.Failed;
            }
        }
    }

    /// <summary>
    /// ACTIVITY - shows or hides Heron's recent changes (D-163), a row in the
    /// Heron button's menu like Commands. It only shows the pane; the pane's
    /// buttons reach Revit through the dispatcher, never from here.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class ActivityPaneCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var pane = commandData.Application.GetDockablePane(HeronActivityPane.Id);
                if (pane.IsShown()) pane.Hide();
                else pane.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("The Heron Activity panel could not be shown: " + ex);
                message = "Heron could not open its Activity panel. Your model is untouched. " +
                          "Revit said: " + ex.Message;
                return Result.Failed;
            }
        }
    }

    /// <summary>
    /// Free this model - D-141. Frees the model IN FRONT from the chat that
    /// holds it, whichever chat that is, so another chat can use it at once.
    ///
    /// The owner asked for it on 2026-10-18 beside his design: one model, one
    /// chat at a time, and chat 2 never has to close chat 1. A hold also ends
    /// when that chat says it is done, after bridge.modelHoldMinutes quiet
    /// minutes, and when the model closes; this is the person at the machine
    /// deciding sooner.
    ///
    /// IT CHANGES NO ELEMENT, so it opens no transaction and asks nothing
    /// first: it frees a claim, and the chat that held it simply asks again -
    /// it is never cut off mid-job, because a job holds Revit's thread and
    /// this button runs on that same thread, between jobs. NO SUCCESS POPUP
    /// (the ribbon skill): the add-in log says what was freed. Greyed on the
    /// start screen by Revit's own rule for a command with no availability
    /// class - with no model open there is nothing to free.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class FreeModelCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var doc = RevitOperations.ActiveDocument(commandData == null ? null : commandData.Application);
                if (doc == null)
                {
                    HeronApplication.Log(HeronModelHold.ButtonName + ": no model is open, so nothing was freed.");
                    return Result.Cancelled;
                }

                var title = doc.Title;
                var holder = HeronModelHold.Session.Free(
                    RevitOperations.DocumentKey(doc), DateTime.UtcNow, RevitOperations.Quiet());
                HeronApplication.Log(holder == null
                    ? HeronModelHold.ButtonName + ": '" + title + "' was not held by any chat. Nothing changed."
                    : HeronModelHold.ButtonName + ": '" + title + "' freed from chat "
                      + HeronConversation.Short(holder) + ". Any chat can use it now.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                HeronApplication.Log(HeronModelHold.ButtonName + " failed: " + ex);
                message = "Could not free this model, so it is as it was. It frees itself after "
                          + "a few quiet minutes, or when the chat using it says it is done. "
                          + "Revit said: " + ex.Message;
                return Result.Failed;
            }
        }
    }

    /// <summary>
    /// Reports bridge state. Reads nothing from the model, opens no
    /// transaction, and needs no document - it answers on the start screen
    /// too, which is exactly where somebody whose ribbon looks wrong will go
    /// looking.
    ///
    /// SINCE 2026-09-20 THIS IS A WINDOW, not a TaskDialog. What changed and
    /// why is written up on HeronBridgeStatusWindow; the short version is
    /// that six aligned lines of pipe names and file paths answered the
    /// question in their first word and then buried it under the evidence.
    ///
    /// THE OLD DIALOG IS STILL HERE, as the fallback. A WPF window inside a
    /// host application has more ways to fail than a TaskDialog does, and if
    /// it will not draw the answer still has to arrive - in the plainest form
    /// Revit has. Somebody who pressed Bridge Status and got nothing at all
    /// has not learnt that a window failed; they have learnt that the button
    /// does not work.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class StatusCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            var shown = HeronBridgeStatusWindow.Show(
                ReadStatus,
                delegate { HeronBridgeToggle.Toggle("Bridge Status"); },
                HeronApplication.Log);

            if (!shown) ShowPlainStatus();
            return Result.Succeeded;
        }

        /// <summary>
        /// A snapshot of the bridge as text, which is all the window is
        /// allowed to know. Handed over as a delegate rather than called once,
        /// because the window calls it again after every connect or
        /// disconnect - a snapshot taken once and trusted for ever is how a
        /// window ends up describing a session that has moved on.
        /// </summary>
        private static HeronBridgeStatus ReadStatus()
        {
            var status = new HeronBridgeStatus
            {
                LogFolder = HeronPaths.Logs,

                // Read fresh, never remembered. This is the same switch the
                // permission gate looks at on every single call (D-19, held in
                // memory since D-166), so caching it here would be a second
                // answer to a question that is only allowed one.
                WriteEnabled = HeronPermissions.WriteEnabled(),
                WriteHeldOff = HeronPermissions.Switches().ChangesLocked ? HeronSwitchToggle.HeldOffLine : null,

                // Which switches are on, and which came back (D-253). Read
                // fresh for the reason above.
                SwitchesNow = HeronRemember.Now(),
            };

            var bridge = HeronApplication.Bridge;
            if (bridge == null)
            {
                status.State = HeronBridgeState.DidNotStart;
                return status;
            }

            var id = bridge.Identity;
            status.State = bridge.IsRunning
                ? HeronBridgeState.Connected
                : HeronBridgeState.NotConnected;
            status.PipeName = id.PipeName;
            status.ProcessId = id.ProcessId.ToString(CultureInfo.InvariantCulture);
            status.RevitVersion = id.RevitVersion;
            status.AddinVersion = id.AddinVersion;
            status.ProtocolVersion = Heron.Bridge.BridgeIdentity.ProtocolVersion
                .ToString(CultureInfo.InvariantCulture);
            status.DiscoveryFilePath = id.DiscoveryFilePath;
            return status;
        }

        /// <summary>
        /// The answer with no window around it.
        ///
        /// Word for word what Bridge Status said before the window existed,
        /// deliberately unchanged: a fallback that has already been run in
        /// Revit is worth more than a better sentence nobody has ever seen.
        /// Only the title moved, and it moved to follow the ribbon tab.
        /// </summary>
        private static void ShowPlainStatus()
        {
            var bridge = HeronApplication.Bridge;

            if (bridge == null)
            {
                TaskDialog.Show("Heron",
                    "Heron did not start.\n\nThe log that says why is in\n"
                    + HeronPaths.Logs + ".");
                return;
            }

            if (!bridge.IsRunning)
            {
                TaskDialog.Show("Heron",
                    "Not connected.\n\nPress Heron on the ribbon to make this session reachable.");
                return;
            }

            var id = bridge.Identity;
            var now = HeronRemember.Now();
            TaskDialog.Show("Heron",
                "Connected.\n\n" +
                (now == null ? "" : now + "\n\n") +
                "Pipe:      " + id.PipeName + "\n" +
                "Process:   " + id.ProcessId + "\n" +
                "Revit:     " + id.RevitVersion + "\n" +
                "Add-in:    " + id.AddinVersion + "\n" +
                "Protocol:  " + Heron.Bridge.BridgeIdentity.ProtocolVersion + "\n\n" +
                "Announced in:\n" + id.DiscoveryFilePath);
        }
    }

    /// <summary>
    /// Turns Ask to Delete on or off - D-197, the owner's switch of 2026-11-23.
    /// On, Revit shows its own two boxes: D-142's "Delete N elements?" before a
    /// kept change that deletes, and D-119's Keep or Discard before a DRAFT
    /// fragment's one run is kept. Off, it shows neither, and the chat asks the
    /// modeller in words before any delete (Constitution Article 7).
    ///
    /// SAFE ON, LIKE ASK TO KEEP: it asks on the way OFF, once, and never on
    /// the way on. HELD IN REVIT'S MEMORY, like D-166's three - ON whenever
    /// Revit starts - so no file can turn the Delete box off by itself; since
    /// D-253 the modeller's own press of the Heron button can, when he left it
    /// off and asked Heron to remember. NO TRANSACTION and no element.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class AskToDeleteToggleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var asks = HeronPermissions.AsksInRevit();

                if (asks)
                {
                    var asked = Question();
                    var answer = HeronSwitchWindow.Ask(asked, HeronApplication.Log);

                    // NULL IS NOT NO - WriteToggleCommand says why.
                    if (!answer.HasValue) answer = AskPlainly(asked);

                    if (answer != true)
                    {
                        HeronApplication.Log("Ask to Delete toggle: offered, declined. Still on.");
                        return Result.Cancelled;
                    }
                }

                var now = HeronPermissions.SetAsksInRevit(!asks);
                HeronApplication.Log("Ask to Delete switch set to " + now + " from Heron's Settings.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Ask to Delete toggle failed: " + ex);
                message = "Could not change whether Revit asks before a delete, so it is as it was. " +
                          "Revit said: " + ex.Message;
                return Result.Failed;
            }
        }

        /// <summary>
        /// What turning the boxes off is asked as. Every line is true in the
        /// code: a change is still one named undo step, and Ask to Keep is a
        /// switch of its own that this does not touch.
        /// </summary>
        private static HeronSwitchQuestion Question()
        {
            return new HeronSwitchQuestion
            {
                Name = "Ask to Delete",
                Icon = HeronApplication.KeepNotAskingIcon,
                Headline = "Stop Revit's Delete box?",
                What = "Revit stops asking before a delete, and before a tool being tried once is kept.",
                Promises = new[]
                {
                    "The chat asks you in words before any delete.",
                    "Ctrl+Z still undoes each change.",
                },
                Caution = "What a tool being tried once does is kept without you looking at it first.",
                Note = HeronRemember.StaysOff(),
                TurnOn = "Stop asking",
                Decline = "Keep asking",
            };
        }

        /// <summary>
        /// The same question with no window around it. TRUE to stop asking.
        /// ENTER LANDS ON "KEEP ASKING" - the safe answer.
        /// </summary>
        private static bool AskPlainly(HeronSwitchQuestion asked)
        {
            var ask = new TaskDialog("Heron - " + asked.Name)
            {
                MainInstruction = asked.Headline,
                MainContent = asked.What + "\n\n" + asked.Caution + "\n\n" +
                              "The chat asks you in words before any delete, and Ctrl+Z still " +
                              "takes each change back as one step. " + asked.Note,
                CommonButtons = TaskDialogCommonButtons.None,
                AllowCancellation = true
            };
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink1,
                asked.TurnOn, "No Delete box, and no box for a tool being tried once.");
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink2,
                asked.Decline, "Revit goes on asking. Nothing changes.");
            ask.DefaultButton = TaskDialogResult.CommandLink2;
            return ask.Show() == TaskDialogResult.CommandLink1;
        }
    }

    /// <summary>
    /// Turns Remember my switches on or off - D-253, the owner's switch of
    /// 2026-12-26. On, Heron saves Changes, Admin, Publish and Ask to Delete at
    /// each press, sealed for this Windows user, and the press on the ribbon
    /// that connects Heron brings them back.
    ///
    /// ITS RISKY SIDE IS ON, so it asks on the way on, once, with the risk in
    /// it, and never on the way off. NO TRANSACTION and no element.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class RememberToggleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var on = HeronRemember.IsOn();
                if (!on)
                {
                    var asked = Question();
                    var answer = HeronSwitchWindow.Ask(asked, HeronApplication.Log);

                    // NULL IS NOT NO - WriteToggleCommand says why.
                    if (!answer.HasValue) answer = AskPlainly(asked);

                    if (answer != true)
                    {
                        HeronApplication.Log(HeronRemember.Name + ": offered, declined. Still off.");
                        return Result.Cancelled;
                    }
                }

                var memory = HeronSwitchMemory.OnThisPc();
                message = on ? memory.TurnOff() : memory.TurnOn(HeronPermissions.Remembered());
                if (message != null)
                {
                    HeronApplication.Log(HeronRemember.Name + ": " + message);
                    return Result.Failed;
                }
                HeronApplication.Log(HeronRemember.Name + " set to " + !on + " from Heron's Settings.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                HeronApplication.Log(HeronRemember.Name + " toggle failed: " + ex);
                message = "Could not change " + HeronRemember.Name + ", so it is as it was. " +
                          "Revit said: " + ex.Message;
                return Result.Failed;
            }
        }

        /// <summary>
        /// What turning it on is asked as. The amber line is the risk the owner
        /// was told before he chose it (D-253); every ticked line is true in
        /// the code.
        /// </summary>
        private static HeronSwitchQuestion Question()
        {
            return new HeronSwitchQuestion
            {
                Name = HeronRemember.Name,
                Icon = HeronApplication.SettingsIcon,
                Headline = "Remember your switches?",
                What = "Changes, Admin, Publish and Ask to Delete come back as you left them, in every Revit "
                       + "on this PC, when you press Heron on the ribbon to connect.",
                Promises = new[]
                {
                    "Only the Heron button on the ribbon brings them back.",
                    "Nothing comes back in a Revit where a chat has already worked.",
                    "Heron says which ones came back.",
                },
                Caution = "A harmful program on this PC could fake what is saved.",
                Note = "Without it, every Revit starts with Changes, Admin and Publish off and Ask to "
                       + "Delete on, and you set them again.",
                TurnOn = "Turn on",
            };
        }

        /// <summary>
        /// The same question with no window around it. TRUE to turn it on.
        /// ENTER LANDS ON "LEAVE IT OFF" - the safe answer.
        /// </summary>
        private static bool AskPlainly(HeronSwitchQuestion asked)
        {
            var ask = new TaskDialog("Heron - " + asked.Name)
            {
                MainInstruction = asked.Headline,
                MainContent = asked.What + "\n\n" + string.Join("\n", asked.Promises) + "\n\n" +
                              asked.Caution + "\n\n" + asked.Note,
                CommonButtons = TaskDialogCommonButtons.None,
                AllowCancellation = true
            };
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink1,
                asked.TurnOn, "Heron saves your switches until you turn this off.");
            ask.AddCommandLink(TaskDialogCommandLinkId.CommandLink2,
                "Leave it off", "Nothing is saved. Nothing changes.");
            ask.DefaultButton = TaskDialogResult.CommandLink2;
            return ask.Show() == TaskDialogResult.CommandLink1;
        }
    }

    /// <summary>
    /// Heron's Settings - D-150. Opens the window that holds the four switches
    /// the ribbon used to carry: Changes, Admin, Publish and Ask to Keep - and,
    /// since, Ask to Delete's (D-197), the Companion's (D-150's amendment
    /// of 2026-11-08) and Remember my switches (D-253).
    ///
    /// EACH ROW RUNS ITS SWITCH'S OWN COMMAND, unchanged: WriteToggleCommand,
    /// AdminToggleCommand, PublishToggleCommand, AskToKeepToggleCommand,
    /// AskToDeleteToggleCommand, CompanionToggleCommand. They read nothing
    /// from commandData, so they are called here as they were called from the
    /// ribbon - the same question on the way to the risky
    /// side, the same plain fallback when a window cannot draw, the same file.
    /// The window is modal, so every toggle still runs on Revit's thread,
    /// inside this command.
    ///
    /// NO TRANSACTION and no element. When the window will not draw, a plain
    /// TaskDialog says where each switch stands, so the press is never answered
    /// with nothing.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class SettingsCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            // A policy that is in force now is seen before the rows are drawn,
            // and what is saved follows it (D-253).
            HeronPermissions.Switches();
            HeronRemember.SaveOwed();
            var word = HeronRemember.Unsaid();

            var icons = new IconLoader(System.Reflection.Assembly.GetExecutingAssembly().Location);
            var shown = HeronSettingsWindow.Show(
                Settings(), HeronRemember.Note, word, icons, RevitIsLight(), HeronApplication.Log);
            if (!shown) ShowPlain(word);
            return Result.Succeeded;
        }

        /// <summary>
        /// Whether the window should be drawn light: when Revit itself is.
        /// Revit says which theme it wears from 2024 on. Before that there is
        /// nothing to ask, and the window stays dark, as Heron's others are.
        /// </summary>
        private static bool RevitIsLight()
        {
#if REVIT2024_OR_GREATER
            try { return UIThemeManager.CurrentTheme == UITheme.Light; }
            catch (Exception) { return false; }
#else
            return false;
#endif
        }

        /// <summary>
        /// The seven switches: the four in the order the ribbon carried them,
        /// then Ask to Delete (D-197), the Companion's (D-150 and its
        /// amendment of 2026-11-08) and Remember my switches (D-253). Save
        /// before unproven tools (D-247) was here until D-250 took it out.
        ///
        /// EACH LINE IS TRUE WHETHER ITS SWITCH IS ON OR OFF: it says what the
        /// switch lets happen, not what is happening.
        /// </summary>
        internal static HeronSetting[] Settings()
        {
            return new[]
            {
                new HeronSetting
                {
                    Name = "Changes",
                    Group = MayDo,
                    Line = () => HeronPermissions.Switches().ChangesLocked
                        ? HeronSwitchToggle.HeldOffLine
                        : "Lets Heron change your model when you ask.",
                    HeldOff = () => HeronPermissions.Switches().ChangesLocked ? HeronSwitchToggle.HeldOffLine : null,
                    IsOn = HeronPermissions.WriteEnabled,
                    OnIsRisky = true,
                    Icon = () => HeronPermissions.WriteEnabled()
                        ? HeronApplication.WriteUnlockedIcon : HeronApplication.WriteLockedIcon,
                    Toggle = () => Run(new WriteToggleCommand()),
                },
                new HeronSetting
                {
                    Name = "Admin",
                    Group = MayDo,
                    Line = () => HeronPermissions.Switches().AdminLocked
                        ? HeronSwitchToggle.HeldOffLine
                        : "Lets Heron add parameters, worksets and new families.",
                    HeldOff = () => HeronPermissions.Switches().AdminLocked ? HeronSwitchToggle.HeldOffLine : null,
                    IsOn = HeronPermissions.AdminEnabled,
                    OnIsRisky = true,
                    Icon = () => HeronPermissions.AdminEnabled()
                        ? HeronApplication.AdminUnlockedIcon : HeronApplication.AdminLockedIcon,
                    Toggle = () => Run(new AdminToggleCommand()),
                },
                new HeronSetting
                {
                    Name = "Publish",
                    Group = MayDo,
                    Line = () => HeronPermissions.Switches().PublishLocked
                        ? HeronSwitchToggle.HeldOffLine
                        : "Lets Heron export, print, save and sync with central.",
                    HeldOff = () => HeronPermissions.Switches().PublishLocked ? HeronSwitchToggle.HeldOffLine : null,
                    IsOn = HeronPermissions.PublishEnabled,
                    OnIsRisky = true,
                    Icon = () => HeronPermissions.PublishEnabled()
                        ? HeronApplication.PublishUnlockedIcon : HeronApplication.PublishLockedIcon,
                    Toggle = () => Run(new PublishToggleCommand()),
                },
                new HeronSetting
                {
                    Name = "Ask to Keep",
                    Group = RevitAsks,
                    Line = () => KeepHeldForJob()
                        ? "On, but this job's changes are kept without asking."
                        : "Makes Revit ask Keep or Discard before a change is kept.",
                    IsOn = HeronPermissions.AsksBeforeKeeping,
                    OnIsRisky = false,
                    Icon = () => HeronPermissions.AsksBeforeKeeping() && !KeepHeldForJob()
                        ? HeronApplication.KeepAskingIcon : HeronApplication.KeepNotAskingIcon,
                    Toggle = () => Run(new AskToKeepToggleCommand()),
                },
                // THE FIFTH ROW - D-197: Ask to Delete, beside Ask to Keep. Held
                // in this Revit's memory and ON at every start; safe ON, so its
                // colour is Ask to Keep's.
                new HeronSetting
                {
                    Name = "Ask to Delete",
                    Group = RevitAsks,
                    Line = () => HeronPermissions.AsksInRevit()
                        ? "Revit asks before a delete, and before a tool being tried once is kept."
                        : "Off: no Delete box. The chat asks you in words first.",
                    IsOn = HeronPermissions.AsksInRevit,
                    OnIsRisky = false,
                    Icon = () => HeronPermissions.AsksInRevit()
                        ? HeronApplication.KeepAskingIcon : HeronApplication.KeepNotAskingIcon,
                    Toggle = () => Run(new AskToDeleteToggleCommand()),
                },
                // NO "SAVE BEFORE UNPROVEN TOOLS" ROW since D-250 (the owner,
                // 2026-12-21): the row D-247 put here is gone, and a tool's
                // run never waits for a saved model.
                // THE SIXTH ROW - D-150's amendment of 2026-11-08: the
                // Companion's switch left the arrow under its ribbon button and
                // sits here with the others. Read from the SHARED setting, not
                // this Revit's cached copy, because another Revit may have
                // switched it since this one started - the same reason
                // CompanionToggleCommand reads it fresh.
                new HeronSetting
                {
                    Name = "Companion",
                    Group = HeronItself,
                    Line = () => "A page in your browser that shows what Heron is doing. It never changes your model.",
                    IsOn = CompanionOn,
                    OnIsRisky = false,
                    Icon = () => CompanionOn()
                        ? HeronApplication.CompanionOnIcon : HeronApplication.CompanionOffIcon,
                    Toggle = () => Run(new CompanionToggleCommand()),
                },
                // THE SEVENTH ROW - D-253. Its state is its file: ON while one
                // that may still bring a switch back is there, readable just now
                // or not, so that its OFF can always remove it. ON is the side
                // that asks first, so it is drawn as the padlocks are.
                new HeronSetting
                {
                    Name = "Remember my switches",
                    Group = HeronItself,
                    Line = HeronRemember.RowLine,
                    IsOn = HeronRemember.IsOn,
                    OnIsRisky = true,
                    Icon = () => HeronApplication.SettingsIcon,
                    Toggle = () => Run(new RememberToggleCommand()),
                },
            };
        }

        // The window's three groups, in its order.
        private const string MayDo = "What Heron may do";
        private const string RevitAsks = "When Revit asks you first";
        private const string HeronItself = "Heron itself";

        /// <summary>The Companion switch as the settings file holds it now (D-109).</summary>
        private static bool CompanionOn()
        {
            return HeronConfig.Load().GetBool(HeronLiveState.EnabledKey, true);
        }

        /// <summary>A job's grant is held: Ask to Keep is on, and this job is kept unasked (D-138).</summary>
        private static bool KeepHeldForJob()
        {
            return HeronPermissions.AsksBeforeKeeping() && HeronKeepGrant.Session.Active(DateTime.UtcNow);
        }

        /// <summary>
        /// The switch's own command, as the ribbon ran it. Null when it went
        /// through or the person declined; the command's own message when it
        /// failed, for the window to show.
        ///
        /// AND THE ONE PLACE A PRESS IS SAVED (D-253): whichever of the four
        /// moved, when Remember my switches is on. Here, not in four commands,
        /// so a switch added later cannot be the one somebody forgot.
        /// </summary>
        private static string Run(IExternalCommand command)
        {
            var before = HeronPermissions.Remembered();
            string message = null;
            var result = command.Execute(null, ref message, null);
            var notSaved = HeronRemember.Changed(before);
            return result == Result.Failed ? (message ?? "That switch could not be changed.") : notSaved;
        }

        private static void ShowPlain(string word)
        {
            var lines = "";
            foreach (var setting in Settings())
            {
                bool on;
                try { on = setting.IsOn(); } catch { on = false; }
                lines += setting.Name + ":  " + (on ? "ON" : "off") + "\n";
            }
            TaskDialog.Show("Heron - Settings",
                "The Settings window could not open.\n\n" + (word == null ? "" : word + "\n\n") + lines + "\n" +
                "Changes, Admin, Publish and Ask to Delete are held in this Revit only. " +
                HeronRemember.Note() + " Those two are also in " + HeronConfig.FilePath + ".");
        }
    }

    /// <summary>
    /// Emergency Stop. Stops Heron changing anything further, and lets it
    /// work again on a second press.
    ///
    /// NOTHING CALLS THIS TODAY. The ribbon button was removed on
    /// 2026-09-06 (D-46), so this command is reachable from nowhere. A chat
    /// can still stop Heron - the bridge's `stop` operation, D-129 - and a
    /// restart of Revit is what clears that (D-130). The class is kept
    /// deliberately, not by oversight: it is the button's half of the stop,
    /// and one PushButtonData in HeronApplication.BuildRibbon
    /// puts it back. Read D-46 before deleting it.
    ///
    /// It was a ribbon button rather than a chat command because of WHEN it
    /// is needed: the user is looking at Revit, something is happening they
    /// did not mean, and the last thing that should stand between them and
    /// stopping it is finding a window and composing a sentence. That
    /// argument is unchanged; what changed is that the owner decided he did
    /// not want the button.
    ///
    /// The dialog is honest about the limit. This stops the NEXT thing Heron
    /// would do; it cannot reach into a Revit API call already running. If
    /// something has already changed, Ctrl+Z is the answer, and the user needs
    /// to know that in the same breath - a stop button they believe is an
    /// abort button is worse than none, because they stop reaching for undo.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class EmergencyStopCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            if (HeronStop.IsStopped)
            {
                HeronStop.Resume();
                TaskDialog.Show("Heron",
                    "Heron can work again.\n\n" +
                    "It can change a model only while Changes is on in Heron's Settings.");
                return Result.Succeeded;
            }

            HeronStop.Stop();
            TaskDialog.Show("Heron",
                "Heron is stopped.\n\n" +
                "Nothing more will be sent to the model until you press this again.\n\n" +
                "This stops what comes NEXT. It cannot interrupt something Revit has already " +
                "started - if a change has already happened, Ctrl+Z in Revit is what puts it back.");
            return Result.Succeeded;
        }
    }
}
