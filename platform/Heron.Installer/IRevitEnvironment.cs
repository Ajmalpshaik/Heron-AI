// Heron-Agent:  HERON-INS-ENV-002
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System.Collections.Generic;

namespace Heron.Installer
{
    /// <summary>One Revit that is open right now.</summary>
    public sealed class RunningRevit
    {
        /// <summary>
        /// The release, or null when it could not be read.
        ///
        /// NULL IS NOT "SAFE". A Revit whose release cannot be determined
        /// might be the one about to be replaced, and a guess that lands
        /// wrong half-updates an install with no error to explain it. It
        /// blocks everything - tools\HeronRevit.ps1 already takes that
        /// position and this agrees with it rather than softening it.
        /// </summary>
        public string Release { get; set; }

        public int ProcessId { get; set; }

        public override string ToString()
        {
            return Release == null
                ? "Revit (release unknown), process " + ProcessId
                : "Revit " + Release + ", process " + ProcessId;
        }
    }

    /// <summary>
    /// What Revit is on this machine, and what is open.
    ///
    /// AN INTERFACE BECAUSE THE ANSWER LIVES IN POWERSHELL, not because a
    /// second implementation was wanted. tools\HeronRevit.ps1 already holds
    /// Get-InstalledRevit and Get-RunningRevit, and its own header says why
    /// two scripts must not ask the same question in two slightly different
    /// ways. Re-implementing either here would be exactly that.
    ///
    /// So the real one shells out, and a fake one lets every rule that
    /// depends on the answer be tested on a machine with no Revit at all.
    /// </summary>
    public interface IRevitEnvironment
    {
        /// <summary>
        /// Every Revit release installed, discovered from the machine.
        ///
        /// NEVER a fixed list of years. A hardcoded upper bound makes the
        /// next Revit release invisible to Heron's own installer, and D-05
        /// promises 2020 to latest, permanently. This is also AJ Tools'
        /// lesson L3, which cost it three releases installing nothing while
        /// its own documentation advertised them.
        /// </summary>
        IReadOnlyList<string> InstalledReleases();

        /// <summary>Every Revit open right now. Empty when none are.</summary>
        IReadOnlyList<RunningRevit> RunningRevits();

        /// <summary>
        /// Where Revit scans for add-in manifests, for one release, or null
        /// when it could not be found out.
        ///
        /// ASKED, NOT BUILT. platform/README.md rule 3 says nothing but
        /// HeronPaths may build a Heron path, and tools/check-structure.py
        /// refuses a special folder resolved anywhere else. Heron.Core
        /// follows the Revit release and this assembly does not, so the
        /// answer comes from tools\HeronRevit.ps1, which runs before any Heron
        /// assembly exists on the machine and reads the folder from
        /// platform\heron-folders.json - written by HeronPaths.RevitAddins,
        /// its one owner (Q-58, decided 2026-11-15).
        /// </summary>
        string AddinsFolder(string release);
    }

    /// <summary>The outcome of deploying one product for one release.</summary>
    public sealed class DeployOutcome
    {
        public bool Succeeded { get; set; }

        /// <summary>
        /// What happened, then what to do next. Never a stack trace and never
        /// the word "error" on its own - docs/14. The reader is a modeller.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// What a removal found in Heron's folder that is not Heron's and left
        /// there, in one sentence, or null - row 5b-2387.
        /// </summary>
        public string LeftInPlace { get; set; }

        public static DeployOutcome Ok(string message)
        {
            return new DeployOutcome { Succeeded = true, Message = message };
        }

        public static DeployOutcome Failed(string message)
        {
            return new DeployOutcome { Succeeded = false, Message = message };
        }
    }

    /// <summary>
    /// Puts one product's files where Revit reads them.
    ///
    /// AN INTERFACE FOR THE SAME REASON as IRevitEnvironment: the copy rule
    /// is tools\deploy-addin.ps1 and it is proven, rollback included. R-31
    /// refuses a second copy of it, so the real implementation drives that
    /// script and this engine never writes a file itself.
    /// </summary>
    public interface IProductDeployer
    {
        DeployOutcome Deploy(HeronProduct product, string release);

        /// <summary>
        /// Take one product's files out of one Revit - R-21.
        ///
        /// THE SAME SCRIPT, THE SAME RULES. tools\deploy-addin.ps1 -Remove is
        /// what deletes, and it has been proven on a real machine: it refuses
        /// while Revit is open, it backs up first so -Rollback has somewhere
        /// to go, and it deletes this product's folder under this release and
        /// nothing else. A second delete rule written in C# would be one of
        /// two, and R-22 says the user's data survives - which is a promise
        /// worth keeping in one place only.
        /// </summary>
        DeployOutcome Remove(HeronProduct product, string release);
    }
}
