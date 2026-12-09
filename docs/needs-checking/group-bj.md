# Needs checking — Group BJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-29 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group BJ - D-59's fifth batch: four ray and reach checks see linked ceilings, walls and structure when asked (2026-09-29)

**Tracked as GitHub issue [#991](https://github.com/Ajmalpshaik/Heron-AI/issues/991) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Written at version 2 of each card (2026-09-29). Every proof on a live card here ran with `includeLinks` false (`linkDocs 0`), so none read a linked model, which is what this group exists to check. Moved on since: `probe-around-elements` v3 and `check-minimum-clearance` v5 (PROVEN, host-only). `check-surface-fit` and `check-valve-accessibility` are still version 2 (PROVEN 2026-10-21 and 2026-11-02, host-only). Nothing is struck.

**The same shape as [Group BI](group-bi.md)** - `includeLinks` (absent means this model only), `linksSearched`
and `linkedMatches`. A tool's pass/fail lists stay this model's answer and what the links show is TEXT
([row 75](../FRAGMENT-ISSUES.md)). Only model elements are read from a link, never its views or sheets. Why
these four, and what was decided: [row 5b-259](../FRAGMENT-ISSUES.md).

**All four compile on all eight releases and none has been run.** All four were `PROVEN` and went back to
`DRAFT` as version 2 ([D-30](../DECISIONS.md)).

**BE1 must pass first.** The model is `Snowdon-scratch_ajmal.al`; the negative case for every row is a model
with no links, checked in Manage Links first. **Three of the four cast rays in a 3D view, and a ray sees a
link only where that view shows it** - check the link is visible there before reading a zero.

| ID | Do this | Pass looks like |
|---|---|---|
| **BJ1** | `check-surface-fit` on air terminals under a ceiling that is only in the link, direction up, `includeLinks=true` | `unsafeToMove` and `clean` unchanged; each terminal's line reads `sits flat` or names its verdict against the linked ceiling. **Negative:** a terminal half off the ceiling's edge reads OVERHANGING |
| **BJ2** | `check-valve-accessibility` on valves above a linked ceiling, `envelope=300`, `includeLinks=true` | `needAccessPanel` unchanged; each valve's line names the linked ceiling and reads `NEEDS AN ACCESS PANEL`. **Negative:** a valve whose envelope overlaps only a linked room gives no ROOM line |
| **BJ3** | `probe-around-elements` on an AHU 400 mm from a linked wall, the four horizontal directions, `maxDistance=1000`, `includeLinks=true` | `hits` unchanged; one linked line for the direction facing the wall, with the distance in mm matching a plan dimension. **Negative:** hide the link in that 3D view - no linked line **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `probe-around-elements` moved on since this check was written. PROVEN 2026-11-02 with `includeLinks` false. |
| **BJ4** | `check-minimum-clearance` with a duct 30 mm from a linked wall, `defaultClearance=50`, `rules="Walls=100"`, `includeLinks=true` | `tooClose` unchanged; the duct's line reads about 30 mm, needs 100 mm (Walls). **Negative:** a duct 500 mm clear reads `0 pair(s) too close` with a checked count **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `check-minimum-clearance` moved on since this check was written. PROVEN 2026-11-26 with `includeLinks` false. |

**What cannot be answered here.** Every row needs a Revit. What was checked without one: the four compile on
2020 to 2027, and every suite passes.

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

`Snowdon-scratch_ajmal.al` (a scratch copy), Revit 2024, BE1 passed first. Every card here is PROVEN on its host-only run, so `batch-prove` says ALREADY: run each row in the chat with `revit_read` - a read, nothing to Keep. Check in Manage Links that the link is Loaded, and in the 3D view used that it is visible.

- **Each row, twice:** the row's sentence *with* "**including linked models**" (e.g. *"check the clearance round these ducts, walls 100 mm, including linked models"*), then the same without it. **Pass:** the host answer (`elements` and its counts) **the same both times**, and with links a `linkedMatches` line per link as the row says. **Fail:** a linked element selected or carried, or the host answer changed.
- **The negative:** the same sentence in a model with no links (checked in Manage Links). **Pass:** no `linkedMatches` line, `linksSearched` 0.
- **Record** each link's line word for word in the row, beside what the link itself shows (its schedule, tab-picked element or plan dimension).
