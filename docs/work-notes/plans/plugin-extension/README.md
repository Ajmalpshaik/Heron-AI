# Heron Plugin Extension — the plan folder

> **Type:** Operational work note. **Not specification.** Where a sentence here disagrees with the
> [Constitution](../../../../HERON_CONSTITUTION.md), the [Golden Rules](../../../14-golden-rules.md) or
> [DECISIONS.md](../../../DECISIONS.md), **those win and this note is out of date.**
> **Status:** **Active.** Opened 2026-09-20. **The stage-by-stage status lives in
> [`02-implementation.md` §4](02-implementation.md#4-progress) and nowhere else.** This block used to
> carry its own copy, and that copy went stale — it still called Stages 2, 3 and 4 *"BUILT AND
> UNPROVEN"* after the owner had run them on his PC, and still called Stages 5 to 9 *"NOT STARTED"*
> after three of them were built. **A status written twice is a status wrong once.** What is still owed
> on a Windows machine with Revit is in [NEEDS-CHECKING](../../../NEEDS-CHECKING.md), groups AA to AE
> (this said AA to AD until 2026-10-18; Stage 6's rows are AE).
> **Owner:** Ajmal PS.

---

## What this folder is

> **This folder was Phase 1 of three.** The phase page, `05-phases.md`, was retired 2026-12-04 (row 5b-2146):
> there is no Phase 3 for now ([D-229](../../../decisions/D-229.md) item 1), no debugging engine (item 9),
> and its porting rule is in [31 research §3.1](../../../31-research.md#31-porting-a-tool-the-owner-already-uses).


> **Stage 2 was the stop, and it was passed without being answered — 2026-09-21.** Everything after it
> assumes two Heron tabs can live in one Revit, and **that has still not been seen.** The code is
> written and compiles on all eight releases; no ribbon has been looked at. The note said *Stage 3 must
> not begin until AA1, AA2 and AA3 pass*; **the owner chose to build Stage 3 anyway.** That is recorded
> rather than edited away, together with what it costs if `AA2` fails — the install engine survives,
> the **shape** does not. [Group AA](../../../NEEDS-CHECKING.md) has both.
>
> **Since, the same day:** [§4](02-implementation.md#4-progress) records Stage 2 **PROVEN** on the owner's
> PC on 2026-09-21 - two Heron tabs in one Revit, on Revit 2024.3 and 2020.2.9, with `AA2` not broken -
> except `AA9`.

Heron, when this folder opened, was **one tab with three buttons**. This folder plans the step from that to **several Heron
products**, each its own Revit tab, and **one installer window** that installs whichever ones the user
ticks.

It exists so that a build can start without re-reading nine documents and guessing which sentence still
applies — and so that an AI picking this up **reads facts instead of inventing them**.

## Read in this order

| | |
|---|---|
| [`00-structure.md`](00-structure.md) | **What shape this is.** The nine structural decisions. **Read first — structure decides the requirements** |
| [`01-requirements.md`](01-requirements.md) | **What the installer must do.** One row per requirement, each with a source |
| [`02-implementation.md`](02-implementation.md) | **How it gets built.** Ten stages, and what proves each one |
| [`03-open-questions.md`](03-open-questions.md) | **What is not decided**, and the parking space for new ideas. Counted, never typed: `grep -c '^### Q-PE-' 03-open-questions.md` is the open ones, `grep -c '^### ~~Q-PE-'` the answered |
| [`04-lessons-from-aj-tools.md`](04-lessons-from-aj-tools.md) | **What AJ Tools' installer already learned the hard way.** Eight lessons, three of which corrected a row written the day before |
| [`06-porting-method.md`](06-porting-method.md) | **How one AJ Tools tool is brought across**, and why widening the fragment is the deliverable. Nothing taken yet |
| [`08-lessons-from-the-brain.md`](08-lessons-from-the-brain.md) | **What the earlier brain already learned.** Eight lessons; three Heron already has, and one answers an open question |
| [`PROMPTS-remaining-work.md`](PROMPTS-remaining-work.md) | **The hand-out prompts for what was left.** A, B and C are done (merged as #253); its banner says D, the proving on the owner's Windows PC, is what remains |

## The three rules of this folder

1. **Every claim carries its evidence.** A file path, a decision number, or a command that derives it.
   A sentence with no source is somebody's opinion and does not belong here.
2. **DECIDED, OPEN and ASSUMED are different words and are never mixed.** An assumption written as a
   decision is how a build goes wrong quietly.
3. **Measured numbers are stamped with the day they were measured**, and the command that derives them
   is printed next to them. They move; the command does not.

## Reviewed end to end

**2026-09-21** — the owner asked for the whole folder to be checked against everything he had said.
What that pass found and fixed:

| | |
|---|---|
| Routes were still called **A, B, C** in five files | renamed 1, 2, 3 — and **R-28/R-29 still described the superseded "cloud" and "setup file" version** |
| **Install All / Custom Install** was only in the brainstorm | now [R-36a, R-36b](01-requirements.md) |
| `AJ-AI-Brain` looked studied | it has **not been read** — said so plainly in the phase page, `05-phases.md` *(retired 2026-12-04, row 5b-2146 - its porting rule in [31 research §3.1](../../../31-research.md#31-porting-a-tool-the-owner-already-uses))* |
| The debugging engine's scope read *"fragments only"* | the owner widened it to **everything**; Q-DE-2 has its answer in `07-debugging-engine.md` *(retired 2026-12-04, row 5b-2146 - its survey and answers in [09 §6](../../../09-skills-and-fragments.md#6-fragment-split--merge--evolution); no engine, D-229 item 9)*, with the permission split Golden Rule 13 requires |
| Counts here were stale | corrected, and derived with the commands in each file rather than typed |

**A review that found nothing would have been the suspicious result.**

## Closure condition

Every stage in [`02-implementation.md`](02-implementation.md) is either **DONE with evidence** or
**withdrawn with a reason**. The durable part then moves to
[`docs/07`](../../../07-installation-and-update.md) and
[`docs/06`](../../../06-heron-platform.md), the decisions move to
[DECISIONS.md](../../../DECISIONS.md), and **this folder is deleted.**
