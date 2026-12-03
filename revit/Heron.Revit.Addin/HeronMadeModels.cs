// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.IO;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The files Heron made in each chat, for as long as this Revit runs -
    /// D-222, the owner's answer on issue #1063 (2026-12-03): a model may be
    /// closed without saving only if it is a test model HERON MADE IN THIS
    /// CHAT, named by the modeller.
    ///
    /// WHAT COUNTS AS MADE. A document a Heron job STARTED - File > New, never
    /// a family opened with EditFamily, never a file opened from disk - and
    /// saved, in that same job, to a file that was NOT THERE before the save.
    /// That is what CREATE_FAMILY_DOCUMENT does for a family or a project:
    /// the new document is saved to the path the modeller typed, the
    /// windowless copy is closed, and the file is opened in a window. The run
    /// guard sees both halves (HeronRunGuard.OnSavingAs and OnSavedAs) and
    /// records the file here under the job's conversation.
    ///
    /// WHAT TAKES IT OFF AGAIN. Any other Save As that lands on a recorded
    /// file - the modeller's own File > Save As over it, or a Heron save of a
    /// document it did not start - because the document at that path is then
    /// somebody's work, not Heron's test model. Forget is called for those.
    ///
    /// IN MEMORY ONLY, like the D-138 grant: Revit closing forgets every
    /// record, and a model Heron made before that is refused - the safe side.
    /// A chat of one request (HeronConversation.IsOneRequest) never holds a
    /// record: nothing after its one request can name it.
    ///
    /// THIS FILE NAMES NO AUTODESK TYPE, so tests/Heron.CloseQuestion.TestHost
    /// runs every rule here with no Revit.
    /// </summary>
    internal static class HeronMadeModels
    {
        private static readonly object Gate = new object();

        /// <summary>Each made file's one spelling, to the chat it was made in.</summary>
        private static readonly Dictionary<string, string> MadeIn =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// A file a Heron job started and saved where nothing was, in that
        /// job's chat. A later record of the same file moves it to the later
        /// chat - it was made again there. Nothing is recorded for a chat of
        /// one request, an empty chat, or an empty path.
        /// </summary>
        public static void Record(string chat, string path)
        {
            var key = Key(path);
            if (key.Length == 0 || string.IsNullOrEmpty(chat) || HeronConversation.IsOneRequest(chat))
                return;
            lock (Gate) { MadeIn[key] = chat; }
        }

        /// <summary>The file is no longer Heron's test model - something else was saved there.</summary>
        public static void Forget(string path)
        {
            var key = Key(path);
            if (key.Length == 0) return;
            lock (Gate) { MadeIn.Remove(key); }
        }

        /// <summary>True only when this chat made the file, in this Revit session.</summary>
        public static bool MadeHere(string chat, string path)
        {
            var key = Key(path);
            if (key.Length == 0 || string.IsNullOrEmpty(chat) || HeronConversation.IsOneRequest(chat))
                return false;
            string owner;
            lock (Gate)
            {
                if (!MadeIn.TryGetValue(key, out owner)) return false;
            }
            return string.Equals(owner, chat, StringComparison.Ordinal);
        }

        /// <summary>True when ANY chat made the file - for the refusal's words only, never a yes.</summary>
        public static bool MadeByAnotherChat(string chat, string path)
        {
            var key = Key(path);
            if (key.Length == 0) return false;
            string owner;
            lock (Gate)
            {
                if (!MadeIn.TryGetValue(key, out owner)) return false;
            }
            return !string.Equals(owner, chat, StringComparison.Ordinal);
        }

        /// <summary>How many files are held - for the test host.</summary>
        public static int Count
        {
            get { lock (Gate) { return MadeIn.Count; } }
        }

        /// <summary>Forget everything - for the test host.</summary>
        public static void Clear()
        {
            lock (Gate) { MadeIn.Clear(); }
        }

        /// <summary>
        /// One spelling of a file, so "D:\a\b.rvt" and "d:/a/b.rvt" are one:
        /// its full path, trailing separators off; compared ignoring case.
        /// </summary>
        public static string Key(string path)
        {
            var given = (path ?? "").Trim().Trim('"').Trim().Replace('/', '\\');
            if (given.Length == 0) return "";
            try
            {
                return Path.GetFullPath(given).TrimEnd('\\', '/').Replace('/', '\\');
            }
            catch (Exception)
            {
                return given.TrimEnd('\\', '/').Replace('/', '\\');
            }
        }
    }
}
