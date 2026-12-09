# Needs checking — Group SS

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SS - changes sent back-to-back while a Keep or Discard box is open: one box at a time - BUILT, NOT RUN IN REVIT (2026-12-09)

**Tracked as GitHub issue [#1279](https://github.com/Ajmalpshaik/Heron-AI/issues/1279) since 2026-12-09** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** five `revit_change` calls sent back-to-back in the family editor came back two kept and three as *Discard*
that the modeller never chose ([row 5b-1991](../fragment-issues/row-5b-1991.md)). Not known from the code: whether
Revit calls Heron's ExternalEvent again behind the Keep box Heron's own job shows (the box is a modal `TaskDialog`
shown inside `RevitDispatcher.Execute`), so whether the later boxes were stacked over the first is unproven. Since
2026-12-09 [`RevitDispatcher`](../../revit/Heron.Revit.Addin/RevitDispatcher.cs) holds one box at a time whichever
it is: while a job waits for the modeller (`AwaitingModeller` - a Keep or Discard box, a delete or close box, a
pick) a second **change** is refused at once, before the banner and the queue, as `revit_busy` - *"this change was
NOT sent"*; and `Execute` entered while a job is still in Revit takes nothing off the queue and writes
*"Revit called Heron's event again while a job was still running"* to the add-in log. Built in a cloud container with
no Revit (session S5); `tests/test_person_wait.py` section 7 pins the text. **Nothing here has run in Revit.**

**Where:** Revit 2024 first (where it was seen), then one other release; the add-in from `main` once this merges
(`python tools/heron-ready.py`). **Ask to Keep on** in Heron's Settings, no "keep the rest of this job" grant in force.
A **scratch** family saved under `%TEMP%\heron-work\ss` - never the owner's own files. Every change below is
Discarded at the end.

| ID | Do this | Pass looks like |
|---|---|---|
| **SS1** | *Back-to-back.* In the scratch family, the chat sends three `revit_change` calls at once (in one message, each drawing one model line) | ONE Keep or Discard box appears. The other two come back at once with `revit_busy` and the words *"this change was NOT sent and nothing of it ran"*; no second box over the first. Press Keep: only the first line is in the family. **FAIL:** a second box, or any reply saying the modeller chose Discard |
| **SS2** | *Negative - one at a time.* With the SS1 box answered, send one more change | It runs and shows its own box as normal - it is **not** refused. **FAIL:** `revit_busy` with no box open |
| **SS3** | *Did Revit call back in?* After SS1, read the add-in log (`addin-<date>.log` in Heron's log folder) | Record whether the line *"Revit called Heron's event again while a job was still running"* appears. Either answer passes; it is the fact row 5b-1991 is missing. If it appears, the three Discards of 2026-11-22 were boxes stacked by a re-entered event, now refused |
| **SS4** | *A read while the box is open.* With a Keep box up, ask a read (`revit_read`, e.g. count walls) | Record what came back - `revit_busy` after the busy wait, or an answer. **FAIL:** a second box, or the Keep box's result changed by it |
| **SS5** | *Negative - Ask to Keep off.* Turn Ask to Keep off and send three changes at once | No box; all three run one after another and are kept - none refused as `revit_busy` for a box. **FAIL:** a refusal naming a box when none was shown |
