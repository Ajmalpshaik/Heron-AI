// Heron-Agent:  HERON-INS-ORC-001, HERON-INS-RVT-003
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;

namespace Heron.Installer
{
    /// <summary>What happened to one product, for one release.</summary>
    public sealed class InstallResult
    {
        public string ProductId { get; internal set; }
        public string ProductName { get; internal set; }
        public string Release { get; internal set; }
        public bool Succeeded { get; internal set; }
        public string Message { get; internal set; }

        /// <summary>What a removal left because it is not Heron's, or null (DeployOutcome).</summary>
        public string LeftInPlace { get; internal set; }

        /// <summary>
        /// True when this line is a product that was TAKEN OFF the machine.
        ///
        /// TOLD APART IN THE REPORT, because "'AI Bridge' removed from Revit
        /// 2024" and "'AI Bridge' installed for Revit 2024" are both
        /// successes and a reader counting successes learns nothing. R-19
        /// asks for a report per product per release; this is what makes one
        /// of them readable.
        /// </summary>
        public bool Removed { get; internal set; }

        /// <summary>
        /// True when this line INSTALLED a product that was already there for
        /// that release - an update. Known only when the engine was given
        /// AlreadyThere to ask; false otherwise. Read by InstallAudit, which
        /// writes it as "update" (R-27, WN-52).
        /// </summary>
        public bool Replaced { get; internal set; }

        /// <summary>The product's version from the product list - for the audit line.</summary>
        public string Version { get; internal set; }
    }

    /// <summary>
    /// What the install did, per product, per release - R-19 and R-32.
    ///
    /// An install that says nothing cannot be checked by the person it
    /// happened to, and route 1 installs without them watching at all. So
    /// the report is not optional and not deferred.
    /// </summary>
    public sealed class InstallReport
    {
        internal readonly List<InstallResult> _results = new List<InstallResult>();
        internal readonly List<SkippedStep> _skipped = new List<SkippedStep>();

        public IReadOnlyList<InstallResult> Results { get { return _results; } }
        public IReadOnlyList<SkippedStep> Skipped { get { return _skipped; } }

        /// <summary>True when the engine stopped before doing all of its work.</summary>
        public bool Abandoned { get; internal set; }

        /// <summary>Why it stopped, or null. Set only when Abandoned.</summary>
        public string AbandonedBecause { get; internal set; }

        /// <summary>
        /// A sentence when lines for Heron's audit log could not be written,
        /// or null. The install is done either way (InstallAudit).
        /// </summary>
        public string AuditNote { get; internal set; }

        public int Installed
        {
            get
            {
                var n = 0;
                foreach (var r in _results) if (r.Succeeded && !r.Removed) n++;
                return n;
            }
        }

        /// <summary>How many products came off, and it is not a failure count.</summary>
        public int Removed
        {
            get
            {
                var n = 0;
                foreach (var r in _results) if (r.Succeeded && r.Removed) n++;
                return n;
            }
        }

        public int Failed
        {
            get
            {
                var n = 0;
                foreach (var r in _results) if (!r.Succeeded) n++;
                return n;
            }
        }
    }

    /// <summary>How long to wait for Revit, and how often to look again.</summary>
    public sealed class WaitPolicy
    {
        /// <summary>
        /// How many times to look before giving up.
        ///
        /// R-38a says WAIT rather than refuse once: the user closes Revit and
        /// the install carries on without being started again. But a wait
        /// with no end is a window that never comes back, so there is a
        /// ceiling - reached, it stops and says so, having changed nothing.
        /// </summary>
        public int MaxChecks { get; set; }

        public WaitPolicy() { MaxChecks = 600; }
    }

    /// <summary>
    /// The install engine. No window, no screen - Stage 3.
    ///
    /// WHAT IT DOES, IN ORDER, and every step is a requirement rather than a
    /// preference:
    ///
    ///   1  work out the plan               what, where, and what is skipped
    ///   2  WAIT until Revit is closed      R-38a - wait, never work around
    ///   3  deploy each product             one at a time, through the script
    ///   4  report, per product, per release  R-19, R-32
    ///
    /// WHY IT WAITS RATHER THAN WORKING AROUND. Revit holds every assembly it
    /// has loaded, so a delete fails while it is open. AJ Tools renames the
    /// folder aside and sweeps later; the owner refused that on 2026-09-21,
    /// because a best-effort sweep leaves .old folders piling up until nobody
    /// can tell which copy Revit is loading. Waiting removes the problem
    /// instead of routing around it.
    ///
    /// IT NEVER CLOSES REVIT. An open Revit has a model in it and that model
    /// very likely has unsaved work. There is no -Force and no "it looked
    /// idle" - see tools\HeronRevit.ps1, which takes the same position for
    /// the same reason.
    /// </summary>
    public sealed class InstallEngine
    {
        private readonly IRevitEnvironment _revit;
        private readonly IProductDeployer _deployer;
        private readonly WaitPolicy _wait;

        public InstallEngine(IRevitEnvironment revit, IProductDeployer deployer)
            : this(revit, deployer, new WaitPolicy())
        {
        }

        public InstallEngine(IRevitEnvironment revit, IProductDeployer deployer, WaitPolicy wait)
        {
            if (revit == null) throw new ArgumentNullException("revit");
            if (deployer == null) throw new ArgumentNullException("deployer");
            _revit = revit;
            _deployer = deployer;
            _wait = wait ?? new WaitPolicy();
        }

        /// <summary>
        /// Told while the engine waits, so a caller can say so on screen.
        ///
        /// A silent wait is indistinguishable from a hang, and the one thing
        /// the user has to do - close Revit - is the one thing they will not
        /// think of unless told.
        /// </summary>
        public Action<string> OnWaiting { get; set; }

        /// <summary>
        /// Told once, when no Revit is in the way any more and just before the
        /// first file is touched - never when there is nothing to do or the wait
        /// was given up. Until it comes a run can be stopped with nothing
        /// changed; after it, not.
        /// </summary>
        public Action OnStarting { get; set; }

        /// <summary>Called between checks. The real caller sleeps; a test does not.</summary>
        public Action Pause { get; set; }

        /// <summary>
        /// Asked, before each install, whether the product is already there for
        /// that release - so the audit line says "update" rather than "install".
        /// Null asks nothing, and every install is written as an install.
        /// </summary>
        public IInstalledProducts AlreadyThere { get; set; }

        /// <summary>
        /// Writes one line to Heron's audit log for each product put in,
        /// replaced or taken out (R-27, WN-52). Null writes nothing - the test
        /// hosts and any caller that has nowhere to write.
        /// </summary>
        public InstallAudit Audit { get; set; }

        public InstallReport Install(ProductManifest manifest,
                                     IEnumerable<string> productIds,
                                     IEnumerable<string> releases)
        {
            return Apply(manifest, productIds, releases, null);
        }

        /// <summary>
        /// Install what was ticked, and remove what was unticked - R-21.
        ///
        /// REMOVALS ARE DECIDED BY THE SCREEN, NOT HERE, and arrive already
        /// worked out. InstallerScreen.ToRemove knows what is on the disk and
        /// what the user left unticked; this performs that list. A second
        /// place deciding what to delete is one place too many.
        ///
        /// THEY HAPPEN FIRST, and that ordering is deliberate. A run that
        /// removes one product and installs another should leave the machine
        /// with the second, and doing the delete last means a failure part
        /// way through leaves BOTH - the state nobody asked for.
        ///
        /// AND THE WAIT COVERS BOTH. Revit holds a loaded assembly whether it
        /// is about to be replaced or deleted, so a release being uninstalled
        /// is a release this run touches and is waited for exactly the same.
        /// </summary>
        public InstallReport Apply(ProductManifest manifest,
                                   IEnumerable<string> productIds,
                                   IEnumerable<string> releases,
                                   IEnumerable<InstallStep> removals)
        {
            var installed = _revit.InstalledReleases();
            var plan = InstallPlan.Build(manifest, productIds, releases, installed);

            var going = new List<InstallStep>();
            if (removals != null) going.AddRange(removals);

            var report = new InstallReport();
            report._skipped.AddRange(plan.Skipped);

            if (!plan.HasWork && going.Count == 0) return report;

            // EVERY RELEASE THIS RUN TOUCHES, and only those. Revit 2024
            // being open says nothing about whether it is safe to install for
            // 2020, and refusing everything because one Revit is open is a
            // needless obstacle on a machine with three installed.
            var touched = new List<string>();
            foreach (var step in plan.Steps)
                if (!touched.Contains(step.Release)) touched.Add(step.Release);
            foreach (var step in going)
                if (!touched.Contains(step.Release)) touched.Add(step.Release);

            string blocked;
            if (!WaitForRevitToClose(touched, plan.HasWork, out blocked))
            {
                report.Abandoned = true;
                report.AbandonedBecause = blocked;
                return report;
            }

            if (OnStarting != null) OnStarting();

            foreach (var step in going) report._results.Add(Perform(step, true));
            foreach (var step in plan.Steps) report._results.Add(Perform(step, false));

            // AFTER THE WORK, NEVER BEFORE IT: a line says what happened, and
            // a log that could not be written must not stop an install.
            if (Audit != null) Audit.Record(report, DateTime.UtcNow);

            return report;
        }

        /// <summary>
        /// Do one step, and turn whatever happens into a line of the report.
        ///
        /// ONE HANDLER FOR BOTH VERBS, and that is not only tidiness. An
        /// install and a removal need exactly the same promise - R-19: one
        /// product failing does not stop the rest, and the report says which
        /// one did not arrive or did not go. Writing that twice was two
        /// handlers doing one job, and the suite that measures this
        /// repository's exception handlers is what pointed it out.
        ///
        /// THE CATCH IS BROAD ON PURPOSE. IProductDeployer is an interface
        /// and an implementation may throw anything at all - the real one
        /// starts a process. Narrowing here would let one unforeseen failure
        /// take the whole run down, leaving a modeller with some products
        /// installed, some not, and no report saying which.
        /// </summary>
        private InstallResult Perform(InstallStep step, bool removing)
        {
            // ASKED BEFORE THE DEPLOY, which is what makes it an update: after
            // it, every product that went in is "already there".
            var replacing = !removing && WasThere(step);

            DeployOutcome outcome;
            try
            {
                outcome = removing
                    ? _deployer.Remove(step.Product, step.Release)
                    : _deployer.Deploy(step.Product, step.Release);
            }
            catch (Exception e)
            {
                outcome = DeployOutcome.Failed(
                    "'" + step.Product.Name + "' could not be " +
                    (removing ? "removed from" : "installed for") +
                    " Revit " + step.Release + ". " + e.Message);
            }

            return new InstallResult
            {
                ProductId = step.Product.Id,
                ProductName = step.Product.Name,
                Release = step.Release,
                Succeeded = outcome != null && outcome.Succeeded,
                Message = outcome == null ? "Nothing was reported." : outcome.Message,
                LeftInPlace = outcome == null ? null : outcome.LeftInPlace,
                Removed = removing,
                Replaced = replacing,
                Version = step.Product.Version,
            };
        }

        /// <summary>
        /// Whether AlreadyThere says the product is on the disk for the release.
        /// A look that fails reads as not there - the line then says "install",
        /// which is never a lie about what was done.
        /// </summary>
        private bool WasThere(InstallStep step)
        {
            if (AlreadyThere == null) return false;
            try { return AlreadyThere.IsInstalled(step.Product, step.Release); }
            catch (System.IO.IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// <summary>
        /// Keep looking until no Revit this run would touch is open.
        ///
        /// Returns false when the ceiling is reached, with `because` set to a
        /// sentence naming what is still open. Nothing has been changed at
        /// that point, which is the whole value of waiting BEFORE deploying
        /// rather than discovering it halfway through.
        ///
        /// TWO SENTENCES, NOT ONE. While it waits, closing Revit is all a
        /// person has to do. Once it has given up, closing Revit does nothing
        /// and the install has to be started again - and until Group EP8 on
        /// the owner's laptop, 2026-10-17, both doors ended on the waiting
        /// sentence after they had stopped waiting.
        ///
        /// AND A RUN THAT ONLY REMOVES IS NOT TOLD ABOUT AN INSTALL, nor is one
        /// that looks once told it will carry on by itself - row 5b-2386: the
        /// uninstaller looks once and asks the person, and shows this sentence.
        /// </summary>
        private bool WaitForRevitToClose(IList<string> releases, bool installing, out string because)
        {
            because = null;
            var checks = Math.Max(1, _wait.MaxChecks);

            for (var check = 0; check < checks; check++)
            {
                var blocking = Blocking(releases);
                if (blocking == null) return true;

                because = installing
                    ? blocking + " Heron has stopped waiting for it, so nothing was installed: " +
                      "close it, then start the install again."
                    : blocking + (checks == 1 ? " Nothing was removed:" : " Heron has stopped waiting for it, " +
                      "so nothing was removed:") + " close it, then remove Heron again.";
                if (checks == 1) break;
                if (OnWaiting != null)
                    OnWaiting(blocking + " Close it and this will carry on by itself - nothing has been changed yet.");
                if (Pause != null) Pause();
            }

            return false;
        }

        /// <summary>
        /// What is open that would stop this run, or null when nothing is -
        /// said as what is open, with what follows from it left to the caller.
        /// </summary>
        private string Blocking(IList<string> releases)
        {
            var running = _revit.RunningRevits();
            if (running == null) return null;

            foreach (var r in running)
            {
                // AN UNIDENTIFIABLE REVIT BLOCKS EVERYTHING. It might be one
                // of the releases about to be replaced, and a guess that
                // lands wrong half-updates an install silently.
                if (r == null) continue;
                if (r.Release == null)
                {
                    return "A Revit is open (process " + r.ProcessId + ") and which " +
                           "release it is could not be read, so none can be replaced " +
                           "safely.";
                }
            }

            foreach (var r in running)
            {
                if (r == null || r.Release == null) continue;
                foreach (var release in releases)
                {
                    if (!string.Equals(r.Release, release, StringComparison.Ordinal)) continue;
                    return "Revit " + release + " is open (process " + r.ProcessId + ").";
                }
            }

            return null;
        }
    }
}
