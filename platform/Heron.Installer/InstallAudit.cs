// Heron-Agent:  HERON-INS-ORC-001
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.Globalization;
using System.IO;
using System.Text;
using Heron.Core;

namespace Heron.Installer
{
    /// <summary>
    /// One line in Heron's audit log for each product the installer put in,
    /// replaced or took out - R-27, Q-PE-15.
    ///
    /// THE OWNER'S ANSWER, 2026-12-03 (WN-52, issue #1011): "The installer
    /// adds one plain line (install, remove or update, the version, the date)
    /// to the audit log file by its path, still without Heron.Core." This
    /// assembly cannot reference Heron.Core - its .csproj says why - so it
    /// does not call HeronAudit. What it does share is HeronAppend.cs, linked
    /// here BY SOURCE because it names nothing of Heron's or Revit's: a Revit
    /// may be writing the same file at that moment, and two writers take turns
    /// only when both wait on the one lock (row 5b-2346).
    /// It writes the same SHAPE HeronAudit writes,
    /// one JSON object a line, so every reader of the log reads these too:
    /// "at", "workflow" (empty - the installer mints no workflow id, as the
    /// brain's own lines leave it empty), "op", "ok", then the product, its
    /// version and the Revit release, all as text.
    ///
    /// THE FOLDER IS NEVER BUILT HERE. HeronPaths.Audit owns it; it reaches
    /// the installer through platform\heron-folders.json, which HeronPaths
    /// writes, and tools\HeronRevit.ps1's Get-HeronFolder, which reads it -
    /// the same road the Addins folder takes (Q-58). This file only names
    /// the month's file in that folder, as HeronAudit.CurrentFile does:
    /// audit-YYYYMM.jsonl, UTC.
    ///
    /// A LINE THAT COULD NOT BE WRITTEN IS SAID, NEVER LOST IN SILENCE -
    /// HeronAudit's rule. An install is never stopped or failed for it: the
    /// products are already in by the time the lines are written. The
    /// report's AuditNote says how many lines were lost and why.
    /// </summary>
    public sealed class InstallAudit
    {
        /// <summary>The entry in platform\heron-folders.json this writes into.</summary>
        public const string FolderName = "Audit";

        private readonly string _folder;
        private readonly string _whyNoFolder;

        /// <summary>
        /// `folder` is HeronPaths.Audit as Get-HeronFolder resolved it, or null
        /// with `whyNoFolder` saying why it could not be found out.
        /// </summary>
        public InstallAudit(string folder, string whyNoFolder)
        {
            _folder = string.IsNullOrEmpty(folder) ? null : folder;
            _whyNoFolder = whyNoFolder;
        }

        public string Folder { get { return _folder; } }

        /// <summary>The verb a result is written under: install, update or remove.</summary>
        public static string Operation(InstallResult result)
        {
            if (result == null) return "";
            if (result.Removed) return "remove";
            return result.Replaced ? "update" : "install";
        }

        /// <summary>
        /// One line, in HeronAudit's shape. `at` is written as UTC, round-trip.
        /// </summary>
        public static string Line(InstallResult result, DateTime at)
        {
            var line = new StringBuilder();
            line.Append('{');
            Append(line, "at", at.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
            line.Append(", ");
            Append(line, "workflow", "");
            line.Append(", ");
            Append(line, "op", Operation(result));
            line.Append(", \"ok\": ").Append(result != null && result.Succeeded ? "true" : "false");
            line.Append(", ");
            Append(line, "source", "installer");
            line.Append(", ");
            Append(line, "product", result == null ? "" : result.ProductId);
            line.Append(", ");
            Append(line, "version", result == null ? "" : result.Version);
            line.Append(", ");
            Append(line, "release", result == null ? "" : result.Release);
            line.Append('}');
            return line.ToString();
        }

        /// <summary>The month's file in `folder` - HeronAudit's own naming.</summary>
        public static string FileIn(string folder, DateTime at)
        {
            return Path.Combine(folder,
                "audit-" + at.ToUniversalTime().ToString("yyyyMM", CultureInfo.InvariantCulture) + ".jsonl");
        }

        /// <summary>
        /// A line for every result in the report, appended to the month's file.
        /// Sets the report's AuditNote when any line could not be written; never
        /// throws, and never changes whether the install succeeded.
        /// </summary>
        public void Record(InstallReport report, DateTime at)
        {
            if (report == null || report.Results.Count == 0) return;

            if (_folder == null)
            {
                report.AuditNote = Lost(report.Results.Count,
                    "the audit folder could not be found" +
                    (string.IsNullOrEmpty(_whyNoFolder) ? "" : " - " + _whyNoFolder));
                return;
            }

            var lines = new StringBuilder();
            foreach (var result in report.Results)
                lines.Append(Line(result, at)).Append('\n');

            var file = FileIn(_folder, at);
            try
            {
                Directory.CreateDirectory(_folder);
                // HeronAppend ends what it writes with a new line of its own.
                if (!HeronAppend.Line(file, lines.ToString().TrimEnd('\n')))
                    report.AuditNote = Lost(report.Results.Count,
                        file + " could not be written - another program is holding it, " +
                        "or this user may not write to it");
            }
            catch (IOException e) { report.AuditNote = Lost(report.Results.Count, "writing " + file + " failed: " + e.Message); }
            catch (UnauthorizedAccessException) { report.AuditNote = Lost(report.Results.Count, "this user may not write to " + file); }
            catch (ArgumentException) { report.AuditNote = Lost(report.Results.Count, "'" + file + "' is not a file this can write"); }
            catch (NotSupportedException) { report.AuditNote = Lost(report.Results.Count, "'" + file + "' is not a file this can write"); }
        }

        private static string Lost(int count, string why)
        {
            return "The install itself is done, but " + count + " line" + (count == 1 ? "" : "s") +
                   " for Heron's audit log could not be written, because " + why + ".";
        }

        private static void Append(StringBuilder sb, string name, string value)
        {
            sb.Append('"').Append(Escape(name)).Append("\": \"").Append(Escape(value ?? "")).Append('"');
        }

        /// <summary>JSON string escaping - the characters JSON requires, and control characters.</summary>
        private static string Escape(string value)
        {
            var sb = new StringBuilder(value.Length);
            foreach (var c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
