# Session note — THE HERON FOLDER UPDATED, THE ADD-IN INSTALLED, ONE GAP RECORDED

> **Session note** from 2026-12-26, written straight into this folder as its README asks. Nothing here is
> specification: where it disagrees with [DECISIONS.md](../DECISIONS.md), the
> [Golden Rules](../14-golden-rules.md) or the [Constitution](../../HERON_CONSTITUTION.md), **those win**. A
> note records what was true on its own day.

---

### 2026-12-26 — THE HERON FOLDER UPDATED, THE ADD-IN INSTALLED, ONE GAP RECORDED

**Goal.** Bring the owner's Heron folder to the latest `main`, then build and install the add-in.

**Status.** Done. The owner then asked to stop, record what went wrong, and hand over.

**Done**

- 2026-12-22: the main folder pulled to `8f747020d`; the add-in built in a separate worktree and installed for
  Revit 2020, 2024, 2026 and 2027. Every installed file matched its build by SHA-256.
- 2026-12-26: [row 5b-2358](../fragment-issues/row-5b-2358.md) and issue
  [#2207](https://github.com/Ajmalpshaik/Heron-AI/issues/2207) - `heron-ready` says the add-in is installed and
  READY, but not that its build differs from the folder's.

**Seen, and not made a new issue**

- `python tools/next-id.py` took 19.7 seconds on a PC with 42 worktrees. Issue
  [#2198](https://github.com/Ajmalpshaik/Heron-AI/issues/2198) already covers its slowness.
- Building and installing each release by hand was this session's own long way round: `tools/setup.ps1` does all
  of them in one command.
- Heron AI for AutoCAD and Heron Tools were not used, so nothing was seen in either.

**State on 2026-12-26.** All four Revits hold a newer add-in, `9f684da73`, installed by another session. The main
folder was still at `8f747020d`, behind `main`.

**Not verified.** This session never ran the add-in inside Revit.

**Next.** 1. Pull the main folder (`git pull --ff-only origin main`, after the checks in
[AGENTS.md](../../AGENTS.md)). 2. Fix #2207.

**Resume with:** *"Continue Heron from the handoff of 2026-12-26. Start by updating the main folder."*
