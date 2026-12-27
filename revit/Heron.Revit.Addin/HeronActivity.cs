// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Heron.Bridge;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// What the Activity pane lists - Heron's recent changes, read from the
    /// run records the dispatcher keeps (row 5b-407) - with nothing Revit- or
    /// WPF-shaped in it, so tests/Heron.Activity.TestHost runs it without
    /// either. D-163.
    ///
    /// THE RECORD IS THE SOURCE, NOT A SECOND LIST. Every change a chat makes
    /// through revit_change already writes one, whole, under its workflow id;
    /// a pane that kept its own list would be a second account of the same
    /// work that could disagree with the first. A record from an add-in before
    /// D-163 has no top-level `kind` and reads as "outcome not recorded" -
    /// never guessed.
    /// </summary>
    internal static class HeronActivity
    {
        /// <summary>The most changes the pane lists - the newest first.</summary>
        internal const int MostShown = 15;

        /// <summary>The most element ids one row offers to select.</summary>
        internal const int MostIds = 500;

        /// <summary>One change, as the pane draws it.</summary>
        internal sealed class Row
        {
            internal string Run;
            internal string Fragment;
            internal string Document;
            /// <summary>The file it was made in, "" when the model had none, null when the
            /// record does not say: one written before row 5b-2397.</summary>
            internal string File;
            internal DateTime? AtUtc;
            internal string Kind;
            internal int Added;
            internal int Modified;
            internal int Deleted;
            internal readonly List<string> Ids = new List<string>();
            internal int IdsTotal;

            /// <summary>Whether this change is in the model now - kept, as far as Heron knows.</summary>
            internal bool Kept { get { return Kind == "kept"; } }

            /// <summary>The outcome in a modeller's words.</summary>
            internal string Outcome
            {
                get
                {
                    switch (Kind)
                    {
                        case "kept": return "Kept";
                        case "rolledBack": return "Tried, nothing kept";
                        case "discarded": return "Discarded by you";
                        case "unchanged": return "Nothing changed";
                        case "notHeld": return "Rollback did not hold - look at the model";
                        case "notConfirmed": return "Rollback not confirmed - look at the model";
                        default: return "Outcome not recorded";
                    }
                }
            }

            /// <summary>"2 added, 5 changed, 1 deleted" - or "no element counted".</summary>
            internal string Counts
            {
                get
                {
                    var parts = new List<string>();
                    if (Added > 0) parts.Add(Added + " added");
                    if (Modified > 0) parts.Add(Modified + " changed");
                    if (Deleted > 0) parts.Add(Deleted + " deleted");
                    return parts.Count == 0 ? "no element counted" : string.Join(", ", parts.ToArray());
                }
            }
        }

        /// <summary>
        /// The newest `most` records in `folder`, newest first. A record that
        /// will not read is left out, never a reason the pane fails. Newest by
        /// the workflow id itself, which starts with its UTC time - no file's
        /// clock is trusted for it.
        /// </summary>
        internal static List<Row> Read(string folder, int most = MostShown)
        {
            var rows = new List<Row>();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return rows;

            string[] files;
            try { files = Directory.GetFiles(folder, "wf-*.json"); }
            catch (Exception) { return rows; }
            Array.Sort(files, StringComparer.Ordinal);
            Array.Reverse(files);

            foreach (var file in files)
            {
                if (rows.Count >= most) break;
                try
                {
                    var row = Parse(File.ReadAllText(file));
                    if (row != null) rows.Add(row);
                }
                catch (Exception) { }
            }
            return rows;
        }

        /// <summary>One record's text as a row, or null when it is not a run record.</summary>
        internal static Row Parse(string json)
        {
            if (Json.ReadLong(json, "record") != 1) return null;
            var row = new Row
            {
                Run = Json.ReadString(json, "workflow"),
                Fragment = Json.ReadString(json, "fragment") ?? "(a change)",
                Document = Json.ReadString(json, "document") ?? "",
                File = Json.ReadString(json, "documentPath"),
                Kind = Json.ReadString(json, "kind") ?? "",
            };
            DateTime at;
            if (DateTime.TryParse(Json.ReadString(json, "at"), CultureInfo.InvariantCulture,
                                  DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out at))
                row.AtUtc = at;

            var elements = Json.ReadObjectArray(json, "elements");
            if (elements != null)
            {
                foreach (var element in elements)
                {
                    string change, id;
                    element.TryGetValue("change", out change);
                    element.TryGetValue("id", out id);
                    if (change == "added") row.Added++;
                    else if (change == "modified") row.Modified++;
                    else if (change == "deleted") row.Deleted++;
                    else continue;

                    // A DELETED ELEMENT IS NOT OFFERED: it is not in the model
                    // to select. Added and changed ones are, up to MostIds.
                    if (change == "deleted" || string.IsNullOrEmpty(id)) continue;
                    row.IdsTotal++;
                    if (row.Ids.Count < MostIds) row.Ids.Add(id);
                }
            }
            return row;
        }

        /// <summary>
        /// When a change was made, as the pane says it: the clock time for
        /// today's, the date as well for any other day. The records are kept
        /// for days (HeronPaths.Runs), so "14:05" alone made a change of last
        /// week read as one made this afternoon. "" when the record has no time.
        /// </summary>
        internal static string When(Row row, DateTime now)
        {
            if (row == null || !row.AtUtc.HasValue) return "";
            var at = row.AtUtc.Value.ToLocalTime();
            return at.ToString(at.Date == now.Date ? "HH:mm" : "d MMM yyyy HH:mm",
                               CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// What Select says it will pick. Past MostIds the button sends the
        /// first of them only, and says so - never "this change's 500".
        /// </summary>
        internal static string SelectTip(Row row)
        {
            var some = row.IdsTotal > row.Ids.Count
                ? "Select the first " + row.Ids.Count + " of this change's " + row.IdsTotal
                : "Select this change's " + row.Ids.Count;
            return some + " element(s) in Revit. Nothing in the model changes.";
        }

        /// <summary>
        /// The one row that may offer Undo: the NEWEST change, only when it was
        /// kept. Whether it is still the top of Revit's undo list is the
        /// add-in's undo guard's to say when Undo is pressed (D-157) - this only
        /// decides where the button is shown.
        /// </summary>
        internal static Row Undoable(IList<Row> rows)
        {
            return rows != null && rows.Count > 0 && rows[0].Kept ? rows[0] : null;
        }

        /// <summary>The request Select or Zoom sends for a row (D-163's show_elements).</summary>
        internal static string ShowRequest(Row row, bool zoom)
        {
            return Json.Obj(
                Json.Str("op", "show_elements"),
                Json.Str("ids", string.Join(",", row.Ids.ToArray())),
                Json.Str("zoom", zoom ? "true" : "false"),
                Json.Str("document", row.Document),
                row.File == null ? null : Json.Str("documentPath", row.File),
                // NEVER TAKES THE MODEL FROM A CHAT (D-141): a look only.
                Json.Str("claim", "no"));
        }

        // ---- what Select and Zoom answer (row 5b-2401), said here so a test
        // runs the sentences without Revit. RevitShowElements counts.

        /// <summary>Said when the elements were selected, and zoomed to if asked.</summary>
        internal static string ShownWords(bool zoom, int selected, string title, int gone, int types, int leftOut)
        {
            return (zoom ? "Selected and zoomed to " : "Selected ") + selected + " element(s) in \"" + title + "\"."
                 + (gone > 0 ? " " + gone + " are no longer in the model." : "")
                 + (types > 0 ? " " + types + " were types, with nothing to draw." : "")
                 + LeftOutWords(leftOut) + " Nothing in the model changed.";
        }

        /// <summary>
        /// Said when Revit would not zoom. "Seems", because Revit's question has
        /// no id Heron could know it by, and its words follow Revit's language.
        /// A view among them is opened, never zoomed to.
        /// </summary>
        internal static string NotZoomedWords(int selected, int views, int leftOut)
        {
            var it = selected == 1;
            return "Selected " + selected + " element(s), not zoomed: "
                 + (views >= selected
                    ? "a view cannot be zoomed to. Open it from the Project Browser."
                    : "no open view seems to show " + (it ? "it" : "them") + ". Open a view of "
                      + (it ? "its" : "their") + " level, then press Zoom again."
                      + (views > 0 ? " A view among them is opened from the Project Browser." : ""))
                 + LeftOutWords(leftOut) + " Nothing in the model changed.";
        }

        /// <summary>
        /// Said when nothing could be selected. "Deleted or undone since" only
        /// when that is true of all of them.
        /// </summary>
        internal static string NothingWords(int asked, string title, int gone, int types, int leftOut)
        {
            if (types <= 0 && leftOut <= 0)
            {
                return "None of the " + asked + " element(s) of this change is in \"" + title
                     + "\" now - deleted or undone since. Nothing was selected.";
            }
            return "Nothing in this change can be selected."
                 + (gone > 0 ? " " + gone + " are no longer in the model." : "")
                 + (types > 0 ? " " + types + " were types, with nothing to draw." : "")
                 + LeftOutWords(leftOut) + " Nothing was selected.";
        }

        private static string LeftOutWords(int leftOut)
        {
            return leftOut <= 0 ? "" : " " + leftOut + " cannot be picked by hand and "
                 + (leftOut == 1 ? "was" : "were") + " left out.";
        }

        /// <summary>
        /// The request Undo sends for `row` - the add-in's pane-only
        /// `undo_from_pane` (row 5b-1741), FOR THE CHANGE THE BUTTON SITS
        /// BESIDE: the run it was kept in, its model and its name.
        ///
        /// IT NAMES NO CHAT. The owner's answer of 2026-11-16: the pane's Undo
        /// is the modeller's own click in Revit, like Ctrl+Z, and undoes Heron's
        /// last change in the model on screen whichever chat made it. D-157's
        /// guard still decides, in the add-in, and the add-in answers this only
        /// when the pane's own door sent it - never off the pipe.
        ///
        /// NEVER `undo_last`. The button sent it until row 5b-1741, and nothing
        /// had answered it since the operation was renamed; the first build's
        /// Revit still answers it by its older rule, so it means nothing here.
        /// </summary>
        internal static string UndoRequest(Row row)
        {
            return Json.Obj(
                Json.Str("op", "undo_from_pane"),
                Json.Str("run", row == null ? null : row.Run),
                Json.Str("document", row == null ? null : row.Document),
                Json.Str("fragment", row == null ? null : row.Fragment),
                // NEVER TAKES THE MODEL FROM A CHAT (D-141).
                Json.Str("claim", "no"));
        }

        /// <summary>
        /// The words a reply ends in on the pane's status line - the add-in's
        /// own sentence, in Revit words.
        ///
        /// NEVER AN OPERATION'S NAME OR A BARE CODE (row 5b-1741). A refusal
        /// for an operation the add-in does not know, or has no handler for,
        /// is worded for a chat - it names the operation and lists the rest -
        /// and that list is what the broken Undo put on this line. The pane and
        /// the add-in are one build, so either is a fault in Heron; it is said
        /// as that. A refusal with no sentence says it in words too.
        /// </summary>
        internal static string Said(string reply)
        {
            if (string.IsNullOrEmpty(reply)) return "Revit did not answer.";
            var error = Json.ReadString(reply, "error");
            if (error == "unknown_op" || error == "not_implemented")
            {
                return "Heron's pane asked for something this Heron does not do - a fault in Heron, "
                     + "not something you did. Nothing was sent to Revit and nothing was changed.";
            }
            var said = Json.ReadString(reply, "said") ?? Json.ReadString(reply, "message");
            if (!string.IsNullOrEmpty(said)) return said;
            return error == null
                ? "Done."
                : "Heron could not do that, and gave no reason. Nothing more is known here - "
                  + "look at the model before trying again.";
        }
    }
}
