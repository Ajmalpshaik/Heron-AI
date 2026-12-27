// Heron-Agent:  HERON-WSP-PTH-007
// Heron-Step:   1
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.IO;
using System.Reflection;

namespace Heron.Core
{
    /// <summary>
    /// Path Manager - the single place that knows where anything lives.
    ///
    /// Enforces the product / data / derived separation from docs/06 section 2
    /// in code rather than in prose. Nothing else may build a Heron path.
    ///
    ///   PRODUCT   Replaced wholesale on update. The user never edits it.
    ///   DATA      Belongs to the user. Must survive every update, uninstall
    ///             and reinstall. The updater must be unable to write here.
    ///   DERIVED   Rebuildable cache and runtime state. Safe to delete at any
    ///             moment; deleting it must always be a valid recovery action.
    ///
    /// This is one of the few things docs/27 calls ruinous to retrofit: once
    /// paths are scattered across twenty files, separating them means finding
    /// every one of them.
    /// </summary>
    public static class HeronPaths
    {
        private const string AppFolder = "Heron";

        /// <summary>PRODUCT - where the running assemblies live.</summary>
        public static string Product
        {
            get
            {
                var asm = Assembly.GetExecutingAssembly().Location;
                return string.IsNullOrEmpty(asm)
                    ? AppDomain.CurrentDomain.BaseDirectory
                    : Path.GetDirectoryName(asm);
            }
        }

        /// <summary>
        /// DATA - %APPDATA%\Heron. The user's own. Roaming, because a
        /// preference or a learned skill should follow them between machines.
        /// </summary>
        public static string Data
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    AppFolder);
            }
        }

        /// <summary>
        /// DERIVED - %LOCALAPPDATA%\Heron. Machine-local and rebuildable.
        ///
        /// Deliberately NOT roaming. In a domain environment with roaming
        /// profiles, %APPDATA% synchronises between machines - and a bridge
        /// file announcing process 24156 on someone else's PC is meaningless
        /// here. Runtime state belongs to the machine, not the person.
        /// </summary>
        public static string Derived
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    AppFolder);
            }
        }

        /// <summary>DERIVED - live bridges announce themselves here.</summary>
        public static string Bridges { get { return Ensure(Path.Combine(Derived, "bridges")); } }

        /// <summary>
        /// DERIVED - one small file per connected Revit saying which model,
        /// which view and what is selected, for the Companion page to read
        /// (D-108). Throwaway state: rewritten on every change, deleted when
        /// the bridge disconnects.
        /// </summary>
        public static string Live { get { return Ensure(Path.Combine(Derived, "live")); } }

        /// <summary>
        /// DERIVED, in the temporary folder - %TEMP%\Heron. Machine-local,
        /// rebuildable and safe to delete, like Derived; somewhere else only
        /// because of what a Microsoft Store Claude does (D-135). Windows keeps a
        /// private copy of %LOCALAPPDATA% for that app and every process it
        /// starts, the chat's MCP process included, and Revit - not such a
        /// process - reads only the real folder; so a file a chat writes under
        /// Derived is one this add-in never sees (FRAGMENT-ISSUES 5b-416). The
        /// temporary folder is not copied: measured on the owner's laptop on
        /// 2026-10-17 from both sides. Only what a chat writes FOR the add-in to
        /// read belongs here. The temporary folder is the user's, found by
        /// SharedTemp even from inside Revit, whose own is not (D-136).
        /// </summary>
        public static string SharedDerived
        {
            get { return Path.Combine(SharedTemp(Path.GetTempPath()), AppFolder); }
        }

        /// <summary>
        /// DERIVED - one small file per running chat whose Companion page is
        /// up, saying which port it is on and holding a one-time code, so the
        /// Companion button in Revit can open the page (D-109). Written and
        /// deleted by the chat's MCP process; read, never written, by the add-in.
        /// Under SharedDerived since D-135, so the chat and Revit name one folder
        /// on every PC - mcp/companion/heron_companion.py companion_dir().
        /// </summary>
        public static string Companion { get { return Ensure(Path.Combine(SharedTemp(Path.GetTempPath()), AppFolder, "companion")); } }

        /// <summary>
        /// The temporary folder a chat and Revit share: the one given, stepped
        /// out of for as long as its last part is named like a GUID (D-136).
        ///
        /// Revit runs with a temporary folder of its own - a sub-folder of the
        /// user's, named by a GUID and new at each start, seen on the owner's
        /// laptop on 2026-10-18 as Temp\63835622-bdd8-4d57-a4a9-19a6afb83cd6 -
        /// while every chat names the user's. So Path.GetTempPath() alone named
        /// two folders, and the Companion button looked where no chat writes
        /// (FRAGMENT-ISSUES 5b-1100). EVERY such level, not one, so the two
        /// still agree on a PC whose own temporary folder is named like a GUID.
        /// Only the 8-4-4-4-12 form with its hyphens counts, the form Revit's
        /// has; a Remote Desktop session's numbered folder is every process's
        /// in that session, the chat's too, and is kept.
        /// mcp/client/heron_bridge_client.py shared_temp_folder() is the same
        /// rule, and tests/test_data_home.py holds the two together.
        /// </summary>
        private static string SharedTemp(string temporary)
        {
            var folder = Path.GetFullPath(temporary);
            while (true)
            {
                var bare = folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (bare.Length == 0) return folder;
                var parent = Path.GetDirectoryName(bare);
                if (string.IsNullOrEmpty(parent) || !NamedLikeGuid(Path.GetFileName(bare))) return folder;
                folder = parent;
            }
        }

        /// <summary>A GUID as Revit names its temporary folder: 8-4-4-4-12 hex digits.</summary>
        private static bool NamedLikeGuid(string name)
        {
            if (name == null || name.Length != 36) return false;
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (i == 8 || i == 13 || i == 18 || i == 23)
                {
                    if (c != '-') return false;
                }
                else if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// DERIVED - where capture_view puts a view's picture for the moment
        /// it takes to read it back (D-123). Each capture writes into its own
        /// folder here and deletes it before it answers; the picture travels
        /// to the chat inside the reply, never as a path. Anything left here
        /// is a capture Revit did not finish, and is safe to delete.
        /// </summary>
        public static string Captures { get { return Ensure(Path.Combine(Derived, "captures")); } }

        /// <summary>DERIVED - logs. Verbose, rotated, disposable.</summary>
        public static string Logs { get { return Ensure(Path.Combine(Derived, "logs")); } }

        /// <summary>
        /// DERIVED - one record per fragment write, named by its workflow id:
        /// every element it changed and its whole reply, which the chat is
        /// given only in short (FRAGMENT-ISSUES 5b-407). Paged back from disk
        /// by the MCP server's heron_run_record; pruned by runs.retainDays.
        ///
        /// DERIVED, NOT DATA, and the difference is the point. The audit
        /// trail under DATA is the evidence and is never pruned; this is the
        /// detail behind one of its lines, kept for a while so a chat can
        /// read what it was not sent - and IsSafeToDelete must be able to say
        /// yes to it, which it never does for anything under DATA.
        /// mcp/client/heron_bridge_client.py names the same folder as
        /// RUNS_DIR, and tests/test_bridge_paths.py holds the two together.
        /// </summary>
        public static string Runs { get { return Ensure(Path.Combine(Derived, "runs")); } }

        /// <summary>
        /// DERIVED - the switches as the modeller left them, sealed for his
        /// Windows user (HeronSwitchMemory, D-253). There from his first press of
        /// one of the four in Heron's Settings (D-254).
        ///
        /// DERIVED, NOT DATA, for two reasons. DATA roams: a permission given
        /// on one PC must not arrive on another. And deleting DERIVED must
        /// always be a valid recovery - here it only forgets, so a press of the
        /// Heron button brings nothing back until he sets his switches again.
        ///
        /// THE FOLDER IS NOT MADE BY ASKING. Heron looks here at every press
        /// of its button, and somebody who never pressed a switch gets no new
        /// folder for it. The write makes it.
        /// </summary>
        internal static string RememberedSwitches
        {
            get { return Path.Combine(Derived, "state", "heron-switches.sealed"); }
        }

        /// <summary>
        /// PRODUCT - where Revit scans for add-in manifests, for one release:
        /// %APPDATA%\Autodesk\Revit\Addins\&lt;release&gt;. Heron's add-in folder and
        /// its .addin manifest are installed inside it.
        ///
        /// AUTODESK'S FOLDER, NOT HERON'S. Other vendors' add-ins sit in it, so
        /// nothing may ever treat it as Heron's to clear, and IsSafeToDelete
        /// never says yes to it. PER USER, never all-user: docs/07 section 5
        /// promises an install that needs no administrator, and ProgramData and
        /// Program Files are the folders that break that promise.
        ///
        /// THE ADD-IN NEVER ASKS FOR THIS - it finds itself through Product.
        /// It is here because the install scripts need it and platform/README.md
        /// rule 3 says nothing but this class builds the path (Q-58, decided
        /// 2026-11-15): tests/Heron.Folders.TestHost asks it, writes the answer to
        /// platform/heron-folders.json, and tools/HeronRevit.ps1 reads that file,
        /// because a .ps1 runs before any Heron assembly is on the PC.
        /// tests/test_heron_folders.py fails when the file and this disagree.
        ///
        /// NOT CREATED. A release nobody has installed has no Addins folder, and
        /// making one would leave a folder behind and answer no question.
        /// </summary>
        public static string RevitAddins(string release)
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Path.Combine(AddinsParts(release)));
        }

        /// <summary>
        /// The parts every Revit Addins folder has under its special folder, for
        /// one release: Autodesk\Revit\Addins\&lt;release&gt;. The per-user folder
        /// and the all-user ones differ only in the special folder they start at,
        /// so the parts are written once.
        /// </summary>
        private static string[] AddinsParts(string release)
        {
            return new[] { "Autodesk", "Revit", "Addins", release };
        }

        /// <summary>
        /// The special folders Revit's ALL-USER Addins folders start at, the
        /// oldest release's first: CommonApplicationData (C:\ProgramData) for
        /// Revit 2020 to 2026, and ProgramFiles from 2027, which moved it (the
        /// revit-version-support skill). DECLARED rather than only resolved -
        /// RevitAllUserAddinsTemplate says why.
        /// </summary>
        private static readonly Environment.SpecialFolder[] AllUserAddinsRoots =
        {
            Environment.SpecialFolder.CommonApplicationData,
            Environment.SpecialFolder.ProgramFiles,
        };

        /// <summary>
        /// NONE OF HERON'S THREE KINDS - the all-user folders Revit ALSO reads
        /// add-in manifests from, for one release, TO BE READ AND NEVER WRITTEN:
        /// CommonApplicationData\Autodesk\Revit\Addins\&lt;release&gt; (Revit 2020
        /// to 2026) and ProgramFiles\Autodesk\Revit\Addins\&lt;release&gt; (2027 on).
        ///
        /// HERON NEVER INSTALLS HERE, and nothing may use this to do so: writing
        /// either needs administrator rights, which Heron promises not to need
        /// (docs/07 section 5) - RevitAddins above is where Heron goes. These are
        /// for one reader, tools/deploy-addin.ps1's second-copy check (D-167): a
        /// Heron manifest an administrator put in one of them is a second copy
        /// Revit refuses or loads twice. IsSafeToDelete never says yes to them.
        ///
        /// BOTH, FOR EVERY RELEASE. Which one a release reads is not guessed:
        /// returning both costs one missing folder. Through the same written list
        /// as RevitAddins (Q-58); tools/HeronRevit.ps1's
        /// Get-RevitAllUserAddinsFolders asks it for each.
        ///
        /// NOT CREATED, for the same reason as RevitAddins.
        /// </summary>
        public static string[] RevitAllUserAddins(string release)
        {
            var found = new string[AllUserAddinsRoots.Length];
            for (var i = 0; i < found.Length; i++)
            {
                found[i] = Path.Combine(
                    Environment.GetFolderPath(AllUserAddinsRoots[i]),
                    Path.Combine(AddinsParts(release)));
            }
            return found;
        }

        /// <summary>
        /// RevitAllUserAddins written down for the install scripts' list WITHOUT
        /// resolving it: the parts under each folder, returned, and the special
        /// folder each starts at, by name, in roots - in RevitAllUserAddins'
        /// order.
        ///
        /// WHY NOT TryTemplate, as RevitAddins is written down. TryTemplate reads
        /// a folder back from the path this class built, so it can name a special
        /// folder only where that folder exists. The generator makes ApplicationData
        /// and LocalApplicationData exist off Windows by asking as a scratch user
        /// whose home has both. It cannot do that here: off Windows .NET answers
        /// ProgramFiles with "" - measured with the .NET 10 SDK on Linux on
        /// 2026-11-16, DoNotVerify included - and reads no home or variable for
        /// it, as it does for ApplicationData, so the path built from it is
        /// relative and has no root to read back; and
        /// CommonApplicationData is a fixed /usr/share, not the user's. So these
        /// two are declared, RevitAllUserAddins resolves the declaration, and the
        /// list is written from it. Where a root does exist, the generator also
        /// reads the resolved path back with TryTemplate and stops if the two
        /// differ - both on Windows, CommonApplicationData alone off it.
        /// </summary>
        public static string[] RevitAllUserAddinsTemplate(string release, out string[] roots)
        {
            roots = new string[AllUserAddinsRoots.Length];
            for (var i = 0; i < roots.Length; i++) roots[i] = AllUserAddinsRoots[i].ToString();
            return AddinsParts(release);
        }

        /// <summary>
        /// DERIVED - the install a deploy last replaced, kept so -Rollback has
        /// somewhere to go: Derived\install-backup\&lt;release&gt;\&lt;product folder&gt;.
        ///
        /// ONE PER RELEASE PER PRODUCT. Without the product level, rolling back
        /// one product restored whichever was replaced last (row 5b-96). One
        /// deep: tools/deploy-addin.ps1 replaces it on every deploy.
        ///
        /// DERIVED, AND THAT IS HONEST: the product's real home is git, and a new
        /// profile or a cleared cache losing this costs a build from source, not
        /// the user's work. Heron's own folder, never Autodesk's, so a backup
        /// never puts a stray file where Revit scans for manifests.
        ///
        /// For the install scripts, like RevitAddins above, and through the same
        /// written list (Q-58). Not created here: the deploy makes it when it
        /// first has something to keep.
        /// </summary>
        public static string InstallBackup(string release, string productFolder)
        {
            return Path.Combine(Derived, "install-backup", release, productFolder);
        }

        /// <summary>
        /// The special folders Data, Derived, RevitAddins and RevitAllUserAddins
        /// start at - the roots TryTemplate can name. One that this class starts
        /// a folder at is added here in the same change, or that folder cannot be
        /// written down for the install scripts and the generator says so.
        /// </summary>
        private static readonly Environment.SpecialFolder[] TemplateRoots =
        {
            Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.CommonApplicationData,
            Environment.SpecialFolder.ProgramFiles,
        };

        /// <summary>
        /// A path this class built, written so that another machine can build
        /// it again: the special folder it starts at, by name, and the parts
        /// under it, in order. For the install scripts' folder list (Q-58):
        /// PowerShell hands the name to the same Windows call this class makes,
        /// then joins the parts, so the list names no one machine's folder.
        ///
        /// HERE, NOT IN THE GENERATOR, because which special folder a Heron
        /// path starts at is path knowledge, and only this class may resolve a
        /// special folder (tools/check-structure.py).
        ///
        /// False, with the reason in plain words, when the path is relative -
        /// off Windows .NET answers "" for a special folder that does not exist
        /// yet, and Path.Combine makes a relative path of what follows - when it
        /// starts at none of TemplateRoots, or when two of them are one folder
        /// on this machine and which is meant cannot be told.
        /// </summary>
        public static bool TryTemplate(string path, out string root, out string[] parts, out string why)
        {
            root = null;
            parts = null;
            why = null;

            if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path))
            {
                why = "it is the relative path '" + path + "' - a special folder it starts at does not "
                    + "exist for this account, so there is no root to name";
                return false;
            }

            var best = -1;
            var tied = false;
            foreach (var candidate in TemplateRoots)
            {
                var value = Environment.GetFolderPath(candidate);
                if (string.IsNullOrEmpty(value)) continue;
                var bare = value.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (bare.Length == 0 || path.Length <= bare.Length) continue;
                if (!path.StartsWith(bare, StringComparison.OrdinalIgnoreCase)) continue;
                var next = path[bare.Length];
                if (next != Path.DirectorySeparatorChar && next != Path.AltDirectorySeparatorChar) continue;

                if (bare.Length > best) { best = bare.Length; root = candidate.ToString(); tied = false; }
                else if (bare.Length == best) tied = true;
            }

            if (root == null)
            {
                why = "it starts at none of the special folders this class names, so it could only be "
                    + "written as this one machine's path";
                return false;
            }
            if (tied)
            {
                root = null;
                why = "two special folders are the same folder on this machine, so which one it starts "
                    + "at cannot be told";
                return false;
            }

            parts = path.Substring(best).Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                root = null;
                parts = null;
                why = "it is the special folder itself, with nothing of Heron's under it";
                return false;
            }
            return true;
        }

        /// <summary>DATA - configuration the user or an admin owns.</summary>
        public static string Config { get { return Ensure(Path.Combine(Data, "config")); } }

        /// <summary>
        /// DATA - the audit trail. Deliberately NOT derived: it is evidence
        /// (Golden Rule 14) and must survive a cache wipe.
        /// </summary>
        public static string Audit { get { return Ensure(Path.Combine(Data, "audit")); } }

        /// <summary>
        /// THE PYTHON SIDE'S DATA HOME - HERON_DATA when set, otherwise
        /// %USERPROFILE%\.heron - read, never written, by the add-in. The same
        /// rule as brain/heron_paths.py data_home(), which owns it (D-135): a
        /// Microsoft Store Claude keeps a private copy of %APPDATA%, so what a
        /// chat writes FOR Revit to read lives outside it. Null when there is
        /// no profile to put it in.
        /// </summary>
        public static string PythonData
        {
            get
            {
                var chosen = (Environment.GetEnvironmentVariable("HERON_DATA") ?? "").Trim();
                if (chosen.Length > 0) return chosen;
                var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return string.IsNullOrEmpty(profile) || !Path.IsPathRooted(profile)
                    ? null
                    : Path.Combine(profile, ".heron");
            }
        }

        /// <summary>
        /// The modeller's saved commands (docs/49) - one .json per command,
        /// written by the chat (brain/heron_commands.py), listed by the Heron
        /// panel. Not created here: no folder simply means none is saved yet.
        /// </summary>
        public static string CommandsPersonal
        {
            get
            {
                var home = PythonData;
                return home == null ? null : Path.Combine(home, "commands", "personal");
            }
        }

        /// <summary>
        /// The note each chat leaves naming the Python and Heron folder it runs
        /// from, so the panel can start the saved-command runner (docs/49).
        /// </summary>
        public static string CommandRunnerNote
        {
            get
            {
                var home = PythonData;
                return home == null ? null : Path.Combine(home, "commands", "runner.json");
            }
        }

        /// <summary>
        /// The saved-command runner inside one Heron folder - a checkout,
        /// Setup's folder or one plugin version's (docs/49).
        /// </summary>
        public static string CommandRunnerIn(string heronFolder)
        {
            return Path.Combine(heronFolder, "mcp", "server", "heron_command_run.py");
        }

        /// <summary>
        /// The Claude Code plugin's manifest inside one plugin version's
        /// folder (D-210). Only a plugin version carries it.
        /// </summary>
        public static string PluginManifestIn(string heronFolder)
        {
            return Path.Combine(heronFolder, ".claude-plugin", "plugin.json");
        }

        /// <summary>
        /// True when the path is safe for an update or a cleanup to delete.
        /// Anything under DATA is the user's and is never touched.
        ///
        /// A FOLDER MERELY NAMED LIKE HERON'S IS NOT INSIDE IT. This used to
        /// ask StartsWith on the bare text, and Path.GetFullPath returns no
        /// trailing separator - so with Derived at %LOCALAPPDATA%\Heron, the
        /// path %LOCALAPPDATA%\HeronBackup\anything started with it and this
        /// answered TRUE. Heron-old, Heron.bak and "Heron backup" did the
        /// same. Nothing in the repository passed such a path, so nothing was
        /// deleted; the defect was that the next caller would not know. This
        /// is a public guard whose whole job is to be the protection, and
        /// platform/README.md presents it as exactly that.
        /// FRAGMENT-ISSUES section 5b, row 1.
        /// </summary>
        public static bool IsSafeToDelete(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string full;
            // A path the operating system cannot even parse is not a path this
            // may call safe. GetFullPath throws on an empty volume, an illegal
            // character or a name too long, and the honest answer to all three
            // is the same one: no.
            try { full = Path.GetFullPath(path); }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (PathTooLongException) { return false; }

            if (IsWithin(full, Path.GetFullPath(Data))) return false;
            return IsWithin(full, Path.GetFullPath(Derived))
                || IsWithin(full, Path.GetFullPath(SharedDerived));
        }

        /// <summary>
        /// Whether one path is the folder itself or something inside it -
        /// compared segment by segment rather than character by character.
        ///
        /// The root counts as inside itself: docs/06 lists DERIVED as "safe
        /// to delete at any time, rebuildable", which is a statement about
        /// the whole folder and not only its contents.
        /// </summary>
        private static bool IsWithin(string full, string root)
        {
            if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) return true;
            var separator = Path.DirectorySeparatorChar.ToString();
            var prefix = root.EndsWith(separator, StringComparison.Ordinal)
                ? root : root + separator;
            return full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        private static string Ensure(string path)
        {
            try { Directory.CreateDirectory(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return path;
        }
    }
}
