// Heron-Agent:  HERON-KRN-CFG-001
// Heron-Step:   1
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Heron.Core
{
    /// <summary>
    /// Configuration Manager.
    ///
    /// Configuration is a SECURITY BOUNDARY, not a settings bag
    /// (docs/21 section 9). Two rules follow, and both are enforced here:
    ///
    ///   1. It lives under DATA, so an update can never overwrite it.
    ///
    ///   2. Nothing Heron READS may change it - not a document, not a family
    ///      name, not a community package. Only a person, deliberately.
    ///      That is Golden Rule 19, and it is why there is a Load and a Save
    ///      but no ApplyFromRequest.
    ///
    /// Every key here is read by something. A setting that is declared,
    /// documented and then ignored is worse than no setting: it is a promise
    /// the code does not keep. log.verbose went for exactly that reason, and
    /// bridge.listeners followed once the newest connection began winning
    /// outright - a pool size stopped being a number worth tuning. Either can
    /// come back when there is something for it to do.
    ///
    /// Deliberately flat key/value: every setting is one short line, and a
    /// schema would be ceremony.
    /// </summary>
    public sealed class HeronConfig
    {
        private const string FileName = "heron.config";

        private readonly Dictionary<string, string> _values =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Defaults. Every key Heron understands is declared here.</summary>
        private static readonly Dictionary<string, string> Defaults =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "bridge.autoConnect", "false" },      // connecting stays explicit, by design
                { "bridge.idleReleaseMinutes", "3" },    // safety net; the lease is the real mechanism

                // How long one chat holds a Revit without asking anything.
                // Longer than idleReleaseMinutes on purpose: the pipe going
                // quiet does not mean the chat has gone (HeronLease).
                { "bridge.leaseMinutes", "5" },

                // ONE MODEL, ONE CHAT AT A TIME (D-141). A model a chat's
                // request ran against is held for that chat until it says it
                // is done, the model or Revit closes, Free this model is
                // pressed - or this many minutes pass with no request from it.
                // The owner's three, and it is what frees a chat closed or
                // archived without a word. Read by HeronModelHold's callers.
                { "bridge.modelHoldMinutes", "3" },

                // Revit runs a queued request only when it is idle. These two
                // must stay BELOW the client's own deadline, so the bridge is
                // what answers "Revit is busy" - a client that gives up first
                // can only say "no answer", which tells the user nothing.
                { "revit.busyTimeoutSeconds", "10" },    // Revit never picked the request up
                { "revit.operationTimeoutSeconds", "60" },  // it started, but has not finished

                // HOW MUCH LONGER A JOB MAY TAKE ONCE IT HAS ASKED THE MODELLER
                // (D-119, D-126). A job that stops on a Keep or Discard box in
                // Revit - a DRAFT run with "apply": "ask", or a keep from a chat
                // while write.askBeforeKeeping is on - is waiting for a person
                // reading their model, which is not a slow operation - so this
                // is added to the operation timeout, and only for a job that
                // has put the box up. The client's own deadline adds it too,
                // so the ordering above still holds.
                { "revit.askTimeoutSeconds", "300" },

                // CHANGES, ADMIN AND PUBLISH ARE NOT IN THIS TABLE, SINCE
                // D-166 (2026-11-16). They were write.enabled, admin.enabled
                // and publish.enabled, three lines of this file - a file every
                // program running as the modeller can write, read fresh on
                // every request, and named by Heron's own refusal. An AI with
                // file access could turn writing on, and was told how.
                //
                // Now HeronPermissions holds them in Revit's memory, set only
                // by a click in Heron's Settings window and off every time
                // Revit starts. Leaving them out of this table is the lock:
                // Load() adopts a value only for a key declared here, so a
                // line naming one of them is ignored like any other unknown
                // key, and the next Save() drops it from the file.

                // REVIT ASKS BEFORE A CHANGE FROM A CHAT IS KEPT (D-126): the
                // changed elements are shown and a dialog asks Keep or Discard.
                // OFF by default since D-138 - the owner, 2026-10-18: "make the
                // box off by default", after it stopped every change of his
                // jobs. ON is still the safer side, and the Ask to Keep switch
                // in Heron's Settings turns it on. The owner's alone: read inside the
                // add-in, never sent on a request (Golden Rule 19).
                { "write.askBeforeKeeping", "false" },

                { "log.retainDays", "14" },

                // THE RUN RECORDS (HeronRuns): how long each write's full
                // detail - every element it changed, its whole reply - stays
                // on disk for heron_run_record to page back. DERIVED, like
                // the log, so pruning it loses no evidence: the audit line
                // under DATA is kept for good. Below 1, nothing is pruned.
                { "runs.retainDays", "14" },

                // WHAT REVIT SHOWS WHILE HERON WORKS (HERON-REVIT-UI-022).
                // On by default, unlike everything else here: the other
                // defaults protect the model by staying off, and this one
                // protects the person by staying on. A Revit frozen with no
                // explanation reads as a crash, and somebody who does not know
                // the banner exists is exactly who needs it.
                { "ui.activityBanner", "true" },

                // THE COMPANION PAGE (D-108, D-109). On by default for the
                // banner's reason, and like the banner it can only SHOW - the
                // page changes nothing on its own authority, and every change
                // it ever sends still needs Changes. Off stops the add-in's
                // live file and the chat's page, and leaves the chat and the
                // bridge exactly as they are. The Companion switch in Heron's
                // Settings is the switch.
                { "companion.enabled", "true" },

                // ROSLYN WARMED WHILE REVIT STARTS (RevitFragment.WarmUp). On
                // by default: it only compiles a throwaway script on a
                // background thread and touches no model. Off puts the first
                // fragment's ~4.5 s back on the modeller's first request.
                { "fragments.warmUp", "true" },
            };

        /// <summary>
        /// Why the file on disk could not be read, or null when it was read or
        /// is not there. Kept so Save() can refuse to write over it.
        /// </summary>
        private string _notRead;

        public static string FilePath { get { return Path.Combine(HeronPaths.Config, FileName); } }

        public static HeronConfig Load()
        {
            var config = new HeronConfig();
            foreach (var kv in Defaults) config._values[kv.Key] = kv.Value;

            try
            {
                if (!File.Exists(FilePath)) return config;

                foreach (var raw in File.ReadAllLines(FilePath))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;

                    var i = line.IndexOf('=');
                    if (i <= 0) continue;

                    var key = line.Substring(0, i).Trim();
                    var value = line.Substring(i + 1).Trim();

                    // An unknown key is ignored, not adopted. Configuration is
                    // a closed set; anything else is noise or an attempt.
                    if (Defaults.ContainsKey(key)) config._values[key] = value;
                }
            }
            // A file that is THERE and would not open - another program had it
            // for a moment, or Windows refused - still answers with Defaults, so
            // nothing stops. But these are not the user's settings, and Save()
            // is told so.
            catch (IOException ex) { config._notRead = ex.Message; }
            catch (UnauthorizedAccessException ex) { config._notRead = ex.Message; }

            return config;
        }

        /// <summary>
        /// Writes the current values. ADMIN-level in the permission model -
        /// this is only ever reached from a deliberate human action.
        ///
        /// NEVER OVER A FILE Load() COULD NOT READ. What is in memory then is
        /// Defaults, and writing them would erase every setting the user has
        /// because the file was busy at the moment one switch was clicked. It
        /// throws instead, and both callers already say the setting is as it was.
        /// </summary>
        public void Save()
        {
            if (_notRead != null)
                throw new IOException("Heron's settings file could not be read, so it was not "
                                      + "written over. " + _notRead);

            var sb = new StringBuilder();
            sb.AppendLine("# Heron configuration");
            sb.AppendLine("# Owned by you. Never overwritten by an update.");
            sb.AppendLine("# Unknown keys are ignored - see docs/21 section 9.");
            sb.AppendLine();
            foreach (var kv in _values)
                sb.AppendLine(kv.Key + " = " + kv.Value);

            // Atomic. This was write-tmp, DELETE, move until 2026-09-16, which
            // left a window with no config file at all - and Load() above
            // answers a missing file with Defaults and swallows IOException,
            // so the next Save() wrote those defaults back. A crash in that
            // window erased the user's settings without a message rather than
            // corrupting them. See HeronAtomicWrite.
            HeronAtomicWrite.WriteAllText(FilePath, sb.ToString());
        }

        public string Get(string key)
        {
            string value;
            if (_values.TryGetValue(key, out value)) return value;
            return Defaults.ContainsKey(key) ? Defaults[key] : null;
        }

        public int GetInt(string key, int fallback)
        {
            int parsed;
            var raw = Get(key);
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                ? parsed : fallback;
        }

        /// <summary>
        /// A boolean setting, or the fallback when the file does not state one.
        ///
        /// A VALUE NOBODY CAN PARSE IS A VALUE NOBODY STATED, which is what
        /// GetInt ten lines up has always done and what this used to get
        /// wrong: it returned the fallback only for null or empty, and read
        /// everything else it did not recognise as FALSE. For every key but
        /// one that failed safe - bridge.autoConnect defaults to false, as
        /// write.enabled did while it was in this file (D-166). ui.activityBanner is read with a TRUE fallback, on purpose,
        /// because a Revit frozen with no explanation reads as a crash - so
        /// "on", "enabled" or "True " with a stray character silently turned
        /// off the one thing telling a modeller Revit is working, while the
        /// word they typed sat in their own config file looking accepted.
        /// FRAGMENT-ISSUES section 5b, row 8.
        /// </summary>
        public bool GetBool(string key, bool fallback)
        {
            var raw = Get(key);
            if (string.IsNullOrEmpty(raw)) return fallback;
            var value = raw.Trim();
            if (value.Equals("true", StringComparison.OrdinalIgnoreCase)
                || value.Equals("1", StringComparison.Ordinal)
                || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
                || value.Equals("on", StringComparison.OrdinalIgnoreCase)) return true;
            if (value.Equals("false", StringComparison.OrdinalIgnoreCase)
                || value.Equals("0", StringComparison.Ordinal)
                || value.Equals("no", StringComparison.OrdinalIgnoreCase)
                || value.Equals("off", StringComparison.OrdinalIgnoreCase)) return false;
            return fallback;
        }

        /// <summary>
        /// Sets a known key. Rejects anything not declared in the defaults -
        /// configuration is a closed set, deliberately.
        /// </summary>
        public void Set(string key, string value)
        {
            if (!Defaults.ContainsKey(key))
                throw new ArgumentException("'" + key + "' is not a Heron setting.", "key");
            _values[key] = value;
        }

        public IEnumerable<KeyValuePair<string, string>> All() { return _values; }
    }
}
