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
using System.Text;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The elements a tool was given BY A TABLE - a CSV or a list of rows - and
    /// the row each is on. Issues #2174 and #2175: seven wall heights went in as
    /// a file, Revit refused them together, and because the file is a text and
    /// not an element the run counted as given nothing: the answer named no wall
    /// and no row, and what a kept one deleted had no names.
    ///
    /// READ AS SET_PARAMETER_VALUES_BY_ID READS IT, and only for a card that
    /// declares both `rows` and `csvPath`, as that one does. Any other card's
    /// `csvPath` may be a file it writes, or one with no id in it. The same path,
    /// trimmed; the same "none"; the same quotes. The first column is the id.
    ///
    /// FOR WORDS ONLY. Nothing is bound from here and nothing is refused: a file
    /// that cannot be read gives no rows, and the tool says what is wrong with it.
    /// Bounded, because a file can hold a building: MostRows rows or MostText
    /// characters, whichever comes first, and More says there were others.
    ///
    /// It names no Autodesk type - tests/Heron.FailureNote.TestHost runs it.
    /// </summary>
    internal sealed class HeronTableRows
    {
        internal const int MostRows = 20000;
        internal const int MostText = 8 * 1024 * 1024;

        /// <summary>How many of one element's rows are written out.</summary>
        internal const int RowsQuoted = 3;

        private readonly Dictionary<string, List<int>> _rows =
            new Dictionary<string, List<int>>(StringComparer.Ordinal);
        private readonly string _where;

        private HeronTableRows(string where) { _where = where; }

        /// <summary>The ids, as text, each once, in the order of their first rows.</summary>
        internal readonly List<string> Ids = new List<string>();

        /// <summary>Were there more rows than were read?</summary>
        internal bool More { get; private set; }

        /// <summary>Never null and never throws. `open` opens a path as the tool would.</summary>
        internal static HeronTableRows Read(string rows, string csvPath, Func<string, TextReader> open)
        {
            var path = Given(csvPath);
            var table = Given(rows);
            var read = new HeronTableRows(path == null ? "table" : "file");
            // Both is refused by the tool: neither is what it was given.
            if ((path == null) == (table == null)) return read;
            try
            {
                if (path == null) read.Table(table);
                else using (var text = open(path)) read.File(text);
            }
            catch (Exception)
            {
                // What was read so far may be half a file: say nothing of it.
                read.Ids.Clear();
                read._rows.Clear();
                read.More = false;
            }
            return read;
        }

        /// <summary>
        /// "row 5 of the file" - counted as a spreadsheet counts them, the
        /// heading as row 1. "" for an id no row names.
        /// </summary>
        internal string RowOf(string id)
        {
            List<int> on;
            if (id == null || !_rows.TryGetValue(id, out on)) return "";
            var shown = new List<string>();
            for (var i = 0; i < on.Count && i < RowsQuoted; i++)
                shown.Add(on[i].ToString(CultureInfo.InvariantCulture));
            var left = on.Count - shown.Count;
            return (on.Count == 1 ? "row " : "rows ") + string.Join(", ", shown.ToArray())
                 + (left > 0 ? " and " + left.ToString(CultureInfo.InvariantCulture) + " more" : "")
                 + " of the " + _where;
        }

        private static string Given(string text)
        {
            var trimmed = (text ?? "").Trim();
            return trimmed.Length == 0 || trimmed.Equals("none", StringComparison.OrdinalIgnoreCase)
                ? null : trimmed;
        }

        private bool Add(string id, int row)
        {
            id = id.Trim();
            if (id.Length == 0) return true;
            List<int> on;
            if (!_rows.TryGetValue(id, out on))
            {
                if (Ids.Count >= MostRows) { More = true; return false; }
                _rows[id] = on = new List<int>();
                Ids.Add(id);
            }
            on.Add(row);
            return true;
        }

        /// <summary>`id|uniqueId|parameter|was|new` rows. The keyed form names no ids.</summary>
        private void Table(string table)
        {
            var row = 0;
            for (var at = 0; at < table.Length;)
            {
                if (row >= MostRows || at > MostText) { More = true; return; }
                var end = table.IndexOf(';', at);
                if (end < 0) end = table.Length;
                var one = table.Substring(at, end - at);
                at = end + 1;
                if (one.Trim().Length == 0) continue;
                row++;
                var bar = one.IndexOf('|');
                var first = Uri.UnescapeDataString(bar < 0 ? one : one.Substring(0, bar));
                if (row == 1 && first.TrimStart().StartsWith("key=", StringComparison.OrdinalIgnoreCase)) return;
                if (bar >= 0 && !Add(first, row)) return;
            }
        }

        /// <summary>The first cell of each record. A quoted cell may hold commas and line ends.</summary>
        private void File(TextReader text)
        {
            var cell = new StringBuilder();
            var record = 1;
            var headed = false;
            var first = true;      // still in the record's first cell
            var any = false;       // the record holds something
            var quoted = false;
            for (var read = 0; ; read++)
            {
                var next = text.Read();
                if (read >= MostText && next >= 0) { More = true; return; }
                var c = (char)next;
                if (next >= 0 && quoted)
                {
                    if (c == '"')
                    {
                        if (text.Peek() == '"') { text.Read(); read++; if (first) cell.Append(c); any = true; }
                        else quoted = false;
                    }
                    else
                    {
                        if (first) cell.Append(c);
                        if (!char.IsWhiteSpace(c)) any = true;
                    }
                }
                else if (next < 0 || c == '\n')
                {
                    if (any && !headed) headed = true;
                    else if (any && !Add(cell.ToString().TrimStart('\uFEFF'), record)) return;
                    if (next < 0) return;
                    record++;
                    if (record > MostRows + 1 && text.Peek() >= 0) { More = true; return; }
                    cell.Length = 0;
                    first = true;
                    any = false;
                }
                else if (c == '"') quoted = true;
                else if (c == ',') first = false;
                else if (c != '\r')
                {
                    if (first) cell.Append(c);
                    if (!char.IsWhiteSpace(c) && c != '\uFEFF') any = true;
                }
            }
        }
    }
}
