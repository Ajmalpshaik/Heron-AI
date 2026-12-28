// Heron-Agent:  HERON-REVIT-CMP-021
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// What a modeller calls a revision, and which names a refusal lists when
    /// nothing is called what was typed - FRAGMENT-ISSUES row 5b-2615.
    ///
    /// NO REVIT TYPE IS NAMED HERE, so tests/Heron.BindingNote.TestHost builds
    /// this file from source and runs it. RevitFragment reads the names.
    /// </summary>
    internal static class HeronNearNames
    {
        /// <summary>How many names a refusal lists.</summary>
        internal const int Most = 10;

        /// <summary>One revision, as the Sheet Issues/Revisions dialog shows it.</summary>
        internal sealed class RevisionRow
        {
            internal int Sequence;
            /// <summary>The number it prints; null under Per Sheet, where it has none.</summary>
            internal string Printed;
            internal string Name;
            internal string Description;
            internal string Date;
            internal string Id;

            /// <summary>"Seq. 4 'For issue' 2026-12-01" - as SET_SHEET_REVISIONS writes one.</summary>
            internal string Label
            {
                get
                {
                    return ("Seq. " + Sequence.ToString(CultureInfo.InvariantCulture) + " '"
                            + (Description ?? "") + "' " + (Date ?? "")).Trim();
                }
            }
        }

        /// <summary>
        /// Which revisions SAID names, as places in ROWS. None, one, or more;
        /// the caller refuses anything but one.
        ///
        /// THE WORDS OF SET_SHEET_REVISIONS' OWN `replaceWith`, so the revision
        /// that comes off and the one that goes on are said alike: its
        /// sequence ("4", "Seq. 4"), the number it prints, its description,
        /// its date, its full name, its element id. A CARD'S C# CANNOT CALL
        /// THIS FILE, so the rule stands in both places; a change here is a
        /// change there. One word more is taken here: "revision 4" and "rev 4".
        ///
        /// A bare number may be a sequence of one and the printed number of
        /// another. Both are returned, and so refused with both named. "Seq. 4"
        /// is the sequence alone.
        /// </summary>
        internal static List<int> RevisionsSaid(string said, IList<RevisionRow> rows)
        {
            var hits = new List<int>();
            var text = (said ?? "").Trim();
            if (text.Length == 0 || rows == null) return hits;

            var sequence = After(text, "Seq.", "Seq");
            var number = sequence ?? After(text, "Revision", "Rev.", "Rev") ?? text;

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row == null) continue;
                if (string.Equals(row.Sequence.ToString(CultureInfo.InvariantCulture), number,
                                  StringComparison.Ordinal)
                    || (sequence == null && Same(row.Printed, number))
                    || Same(row.Id, text) || Same(row.Name, text)
                    || Same(row.Description, text) || Same(row.Date, text))
                    hits.Add(i);
            }
            return hits;
        }

        /// <summary>What follows the first of WORDS that TEXT opens with, or null.</summary>
        private static string After(string text, params string[] words)
        {
            foreach (var word in words)
            {
                if (!text.StartsWith(word, StringComparison.OrdinalIgnoreCase)) continue;
                var rest = text.Substring(word.Length).Trim();
                if (rest.Length > 0) return rest;
            }
            return null;
        }

        private static bool Same(string held, string said)
        {
            return !string.IsNullOrEmpty(held)
                && string.Equals(held.Trim(), said, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------ row 5b-3071

        /// <summary>One room, space or area. What Revit would not give is null.</summary>
        internal sealed class RoomRow
        {
            internal string Id;
            /// <summary>"Room", "Space" or "Area".</summary>
            internal string Kind;
            /// <summary>"Hall SP-1", as Revit writes the two together.</summary>
            internal string Full;
            internal string Number;
            internal string Name;
            /// <summary>Null for one that is not placed.</summary>
            internal string Level;
        }

        /// <summary>
        /// Which rooms SAID names, as places in ROWS, and BY what - "id", "name
        /// and number", "number" or "name". The first of those four that fits
        /// anything decides, so "Hall SP-1" goes on meaning what it did, and a
        /// room NAMED like another's number does not hide the numbered one.
        /// Capitals count, as they do in every name Heron looks up. None, one, or
        /// more; the caller refuses anything but one.
        /// </summary>
        internal static List<int> RoomsSaid(string said, IList<RoomRow> rows, out string by)
        {
            by = null;
            var hits = new List<int>();
            var text = (said ?? "").Trim();
            if (text.Length == 0 || rows == null) return hits;

            var ways = new[] { "id", "name and number", "number", "name" };
            for (var way = 0; way < ways.Length && hits.Count == 0; way++)
            {
                for (var i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row == null) continue;
                    var held = way == 0 ? row.Id : way == 1 ? row.Full : way == 2 ? row.Number : row.Name;
                    if (!string.IsNullOrEmpty(held) && string.Equals(held.Trim(), text, StringComparison.Ordinal))
                        hits.Add(i);
                }
                if (hits.Count > 0) by = ways[way];
            }
            return hits;
        }

        /// <summary>
        /// Why SAID bound no room: no room has it, with the names there are; or
        /// several do, each with its number, its level and its id, the one thing
        /// no two of them share. A room and a space often carry one name and one
        /// number, so what each is goes first.
        /// </summary>
        internal static string WhichRoom(string said, IList<RoomRow> rows, IList<int> hits, string by, string title)
        {
            if (hits == null || hits.Count == 0)
            {
                var names = new List<string>();
                foreach (var row in rows) if (row != null) names.Add(row.Full);
                return "No room, space or area in " + title + " has the name, the number or the id \"" + said
                     + "\". Type its name, its number, or both as Revit writes them (\"Hall 101\"), capitals included."
                     + There(said, names);
            }

            var listed = new List<string>();
            foreach (var i in hits)
            {
                if (listed.Count == Most) break;
                var row = rows[i];
                listed.Add((string.IsNullOrEmpty(row.Kind) ? "room" : row.Kind.ToLowerInvariant())
                           + " \"" + (row.Name ?? row.Full) + "\", number " + (string.IsNullOrEmpty(row.Number) ? "none" : row.Number)
                           + ", " + (string.IsNullOrEmpty(row.Level) ? "not placed on a level" : "on " + row.Level)
                           + ", id " + row.Id);
            }
            return hits.Count.ToString(CultureInfo.InvariantCulture) + " rooms, spaces or areas in " + title
                 + " have the " + by + " \"" + said + "\", so it does not say which one is meant: "
                 + string.Join("; ", listed.ToArray())
                 + (hits.Count > Most ? "; and " + (hits.Count - Most).ToString(CultureInfo.InvariantCulture) + " more" : "")
                 + (by == "name" ? ". Type the number, or the id." : ". Type the id.");
        }

        /// <summary>
        /// The names there are, for the end of a "no such name" refusal: at
        /// most ten, the near ones first, and how many more. WORDS ONLY - it
        /// chooses nothing, so a name that did not match still binds nothing.
        /// </summary>
        internal static string There(string asked, IEnumerable<string> names)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var all = new List<string>();
            foreach (var name in names ?? new string[0])
                if (!string.IsNullOrEmpty(name) && seen.Add(name)) all.Add(name);

            if (all.Count == 0) return " There are none here.";

            var far = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var name in all) far[name] = Distance(asked, name);
            all.Sort((a, b) =>
            {
                var first = far[a].CompareTo(far[b]);
                if (first != 0) return first;
                var second = string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
                return second != 0 ? second : string.CompareOrdinal(a, b);
            });

            var shown = all.Count > Most ? all.GetRange(0, Most) : all;
            var listed = "\"" + string.Join("\", \"", shown.ToArray()) + "\"";
            if (all.Count <= Most) return " There " + (all.Count == 1 ? "is" : "are") + ": " + listed + ".";
            return " The nearest of the " + all.Count.ToString(CultureInfo.InvariantCulture)
                 + " there are: " + listed + ", and "
                 + (all.Count - Most).ToString(CultureInfo.InvariantCulture) + " more.";
        }

        /// <summary>
        /// 0 the same but for capitals and spaces, below 1 one holds the
        /// other, below 2 some words shared, below 3 a slip of the keys, 4
        /// nothing in common.
        /// </summary>
        private static double Distance(string asked, string name)
        {
            var a = Letters(asked);
            var b = Letters(name);
            if (a.Length == 0 || b.Length == 0) return 4;
            if (a == b) return 0;

            double longer = Math.Max(a.Length, b.Length);
            if (a.IndexOf(b, StringComparison.Ordinal) >= 0 || b.IndexOf(a, StringComparison.Ordinal) >= 0)
                return 1 - Math.Min(a.Length, b.Length) / longer;

            var words = Words(asked);
            var shared = 0;
            foreach (var word in Words(name)) if (words.Contains(word)) shared++;
            if (shared > 0) return 1 + 1.0 / (1 + shared);

            var slips = Slips(a, b);
            return slips <= Math.Max(2, longer / 3) && slips < longer ? 2 + slips / longer : 4;
        }

        private static string Letters(string text)
        {
            var kept = new List<char>();
            foreach (var one in (text ?? "").ToLowerInvariant())
                if (!char.IsWhiteSpace(one)) kept.Add(one);
            return new string(kept.ToArray());
        }

        private static HashSet<string> Words(string text)
        {
            var found = new HashSet<string>(StringComparer.Ordinal);
            var word = "";
            foreach (var one in (text ?? "").ToLowerInvariant() + " ")
            {
                if (char.IsLetterOrDigit(one)) { word += one; continue; }
                if (word.Length > 0) found.Add(word);
                word = "";
            }
            return found;
        }

        /// <summary>How many letters to add, drop or change to turn A into B.</summary>
        private static int Slips(string a, string b)
        {
            var above = new int[b.Length + 1];
            for (var j = 0; j <= b.Length; j++) above[j] = j;
            for (var i = 1; i <= a.Length; i++)
            {
                var row = new int[b.Length + 1];
                row[0] = i;
                for (var j = 1; j <= b.Length; j++)
                    row[j] = Math.Min(Math.Min(row[j - 1], above[j]) + 1,
                                      above[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                above = row;
            }
            return above[b.Length];
        }
    }
}
