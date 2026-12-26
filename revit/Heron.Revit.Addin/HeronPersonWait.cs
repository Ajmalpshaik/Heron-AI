// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System.Threading;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// What a running job is waiting for a PERSON for, now - and so which answer
    /// a caller gets that stops waiting first.
    ///
    /// WHY THIS IS A CLASS (row 5b-2376). The dispatcher asked "was the delete
    /// box ever shown?", and nothing cleared it. After Delete was pressed in
    /// time, a slow second run or a Keep or Discard box behind it outlasted the
    /// wait, and the chat was told NOTHING IS DELETED, whatever is pressed -
    /// while the delete could still be kept. The close box had the same fault.
    /// So the question is what is open NOW, and a box that was answered is no
    /// longer open.
    ///
    /// TWO THREADS, ONE NUMBER. Revit's thread moves it, the listener thread
    /// reads it once, after it has stopped waiting. Each move is one write, so
    /// the reader never sees a box half answered.
    ///
    /// IT NAMES NO AUTODESK TYPE, so every state and every word it chooses is
    /// run without Revit - tests/Heron.KeepQuestion.TestHost.
    /// </summary>
    internal sealed class HeronPersonWait
    {
        internal enum Reply
        {
            /// <summary>No box, and no yes: the job is simply still going.</summary>
            StillRunning = 0,

            /// <summary>Revit's own pick, for a click or Esc.</summary>
            Click = 1,

            /// <summary>The Keep or Discard box is up, and it still decides.</summary>
            KeepBox = 2,

            /// <summary>The delete box is up, and decides nothing once the caller has gone.</summary>
            DeleteBox = 3,

            /// <summary>The close box is up, and decides nothing once the caller has gone.</summary>
            CloseBox = 4,

            /// <summary>Keep was pressed, and Revit is still carrying it out.</summary>
            KeepAnswered = 5,

            /// <summary>Delete was pressed in time, and Revit is still carrying it out.</summary>
            DeleteAnswered = 6,

            /// <summary>Close without saving was pressed in time, and Revit is still carrying it out.</summary>
            CloseAnswered = 7,
        }

        private int _now = (int)Reply.StillRunning;

        /// <summary>What the caller is told if it stops waiting at this moment.</summary>
        internal Reply Now { get { return (Reply)Volatile.Read(ref _now); } }

        internal void ClickAwaited() { Move(Reply.Click); }
        internal void KeepBoxUp() { Move(Reply.KeepBox); }
        internal void DeleteBoxUp() { Move(Reply.DeleteBox); }
        internal void CloseBoxUp() { Move(Reply.CloseBox); }

        /// <summary>
        /// The box that was up is gone. `yes` only for an answer that is acted
        /// on: a Delete or a Close pressed too late is not one. Any other way
        /// out is not a yes, and the job is then on its way to its refusal.
        /// Nothing here says the delete or the close HAPPENED: the second run
        /// can still be stopped, and the reply says so.
        /// </summary>
        internal void Answered(bool yes)
        {
            var was = Now;
            Move(!yes ? Reply.StillRunning
               : was == Reply.DeleteBox ? Reply.DeleteAnswered
               : was == Reply.CloseBox ? Reply.CloseAnswered
               : was == Reply.KeepBox ? Reply.KeepAnswered
               : Reply.StillRunning);
        }

        /// <summary>
        /// Revit's pick has ended, by a click or by Esc: nobody is waited for,
        /// and the job is simply still going. Only a pick is ended by it.
        /// </summary>
        internal void ClickOver()
        {
            Interlocked.CompareExchange(ref _now, (int)Reply.StillRunning, (int)Reply.Click);
        }

        private void Move(Reply to) { Interlocked.Exchange(ref _now, (int)to); }

        /// <summary>Is a box or a pick open in Revit, for the modeller to answer?</summary>
        internal static bool Open(Reply reply)
        {
            return reply == Reply.Click || reply == Reply.KeepBox
                || reply == Reply.DeleteBox || reply == Reply.CloseBox;
        }

        /// <summary>
        /// The words for a SECOND change, sent while an earlier job still has
        /// Revit (row 5b-1991): refused and not sent, whatever that job is at.
        /// A box is named only while one is open - after a yes there is nothing
        /// to answer, only Revit to wait for.
        /// </summary>
        internal static string Busy(Reply reply)
        {
            if (Open(reply))
                return "Revit is showing you a box for an earlier request (Keep or Discard, or a "
                     + "pick), so this change was NOT sent and nothing of it ran. Answer that box "
                     + "first, then send this change again. Send changes one at a time, each after "
                     + "the last one's answer.";

            var press = reply == Reply.DeleteAnswered ? "Delete"
                      : reply == Reply.CloseAnswered ? "Close without saving"
                      : reply == Reply.KeepAnswered ? "Keep" : null;
            return (press == null
                       ? "Revit is still working on an earlier request"
                       : "Revit is still carrying out your last answer (" + press + ")")
                 + ", so this change was NOT sent and nothing of it ran. Wait until Revit has "
                 + "finished, then send this change again. Send changes one at a time, each after "
                 + "the last one's answer.";
        }

        /// <summary>
        /// The words for a wait that ran out, or null for the two whose words the
        /// dispatcher holds (Click, KeepBox). `seconds` is the operation timeout.
        ///
        /// ONLY AN OPEN BOX SAYS "NOTHING IS DELETED" or "NOTHING IS CLOSED":
        /// a press made after the caller has gone is too late
        /// (HeronDeleteQuestion.Late), so there it is certain. After a yes nothing
        /// is said either way - the words say it is not known yet.
        /// </summary>
        internal static string Words(Reply reply, string seconds)
        {
            switch (reply)
            {
                case Reply.DeleteBox:
                    return "Revit is still showing you the box asking whether to delete these elements, "
                         + "and Heron has stopped waiting for the answer. NOTHING IS DELETED now, whatever "
                         + "you press there. Close the box, and ask again if you still want them deleted.";
                case Reply.CloseBox:
                    return "Revit is still showing you the box asking whether to close that test model "
                         + "without saving, and Heron has stopped waiting for the answer. NOTHING IS "
                         + "CLOSED now, whatever you press there. Close the box, and ask again if you "
                         + "still want it closed.";
                case Reply.DeleteAnswered:
                    return "You pressed Delete in Revit, and Revit is still carrying it out. Heron has "
                         + "stopped waiting, so it is NOT KNOWN YET whether the elements are deleted. "
                         + "Do not repeat the request: wait until Revit has finished, then look.";
                case Reply.CloseAnswered:
                    return "You pressed Close without saving in Revit, and Revit is still carrying it "
                         + "out. Heron has stopped waiting, so it is NOT KNOWN YET whether the model is "
                         + "closed. Do not repeat the request: wait until Revit has finished, then look.";
                case Reply.KeepAnswered:
                    return "You pressed Keep in Revit, and Revit is still carrying it out. Heron has "
                         + "stopped waiting, so it is NOT KNOWN YET whether the change is kept. "
                         + "Do not repeat the request: wait until Revit has finished, then look.";
                case Reply.StillRunning:
                    return "Revit started the request but has not finished within " + seconds
                         + " seconds. It is still working; do not repeat the request.";
                default:
                    return null;
            }
        }
    }
}
