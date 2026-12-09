# Needs checking — Group BH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group BH - D-59's third batch: seven more reading tools look inside linked models when asked (2026-09-28)

**Tracked as GitHub issue [#991](https://github.com/Ajmalpshaik/Heron-AI/issues/991) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Written at version 2 of each card (2026-09-29). Every proof on a live card here ran with `includeLinks` false (`linkDocs 0`), so none read a linked model, which is what this group exists to check. Moved on since: `check-sleeve-size` v3 (DRAFT), `find-clashes` v4 (PROVEN 2026-11-02), `select-by-electrical-circuit` v4, `report-mep-pressure-drop` v3, `report-level-elevations` v8 (DRAFT). `audit-mep-openings` and `check-category-mismatch` are still version 2 (PROVEN, host-only). Nothing is struck.

**The same shape as [Group BE](group-be.md) and [Group BG](group-bg.md), on seven more fragments** -
`includeLinks` (absent means this model only), `linksSearched` (linked FILES read) and `linkedMatches` (what
was found there, as text). Nothing from a link is selected or carried ([row 75](../FRAGMENT-ISSUES.md));
nested links are counted and not read. **Only model elements are read from a link - never its views or
sheets**, on the owner's word of 2026-09-28. Why these seven, and what was decided:
[row 5b-257](../FRAGMENT-ISSUES.md).

**What is new: a linked wall's Fire Rating.** `audit-mep-openings`, `check-sleeve-size` and `select-touching`
name the linked wall, floor or structural member a service passes through, with its type, its id IN THE
LINK and its `Fire Rating` - the owner's own case: *"my pipe crosses a linked wall - is it a 2-hour wall?"*

**All seven compile on all eight releases and none has been run.** Five were `PROVEN` and went back to `DRAFT`
as version 2 ([D-30](../DECISIONS.md)); `select-touching` and `select-by-electrical-circuit` were already
`DRAFT`.

**BE1 must pass first** - it is the add-in change that lets `includeLinks` be left out, and every row here
depends on it. The model is `Snowdon-scratch_ajmal.al`; the negative case for every row is a model with no
links, checked in Manage Links first.

| ID | Do this | Pass looks like |
|---|---|---|
| **BH1** | `audit-mep-openings` on the openings in the selection, `includeLinks=true`. Pick at least one opening through a wall of the architectural link | `stale`, `combined` and `unhosted` unchanged from the host-only run; that opening's line reads `inside <link> - Walls '<type>' (id N in the link), Fire Rating <value>`. Tab-pick the wall in the link and compare the id and the rating. **Negative:** an opening in open space reads `inside nothing in any link` |
| **BH2** | `check-sleeve-size` on sleeves through a linked wall whose type carries a Fire Rating, `includeLinks=true` | `undersized` and `orphaned` unchanged; each sleeve's line names the wall and its rating. **Negative:** a wall type with no Fire Rating reads `Fire Rating not set` **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3 (DRAFT).** `check-sleeve-size` moved on since this check was written. Run this item on version 3. |
| **BH3** | `find-clashes` version 4 (was `select-touching`, merged into it on 2026-11-01) with ONE pipe that runs through a linked wall handed in as `elements`, `against` left out, `includeLinks=true`, `categories=Walls` | `elements` handed on EMPTY - a linked wall is never carried; the link's line in `linkedMatches` names the pipe and the wall with its id in the link and its Fire Rating. **Negative:** a pipe clear of every linked element reads `0 overlap` on each link. **Also record the time** on a large link - AJ9 asks the same about the host |
| **BH4** | `select-by-electrical-circuit`, `circuitKind=power`, on a model with the electrical model linked, `includeLinks=true` | `elements` and `panels` unchanged; the link's line gives loads, circuits and panel names, checked against a panel schedule opened in the link **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `select-by-electrical-circuit` moved on since this check was written. PROVEN 2026-11-26 with `includeLinks` false. |
| **BH5** | `report-mep-pressure-drop`, on a model with a plumbing or mechanical link holding a fully connected system, `includeLinks=true` | The host totals unchanged; the link's line gives calculated and UNCALCULATED counts, and the connected system's critical-path total matches its own properties opened in the link **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-mep-pressure-drop` moved on since this check was written. PROVEN 2026-11-26 with `includeLinks` false. |
| **BH6** | `report-level-elevations`, `includeLinks=true`, with the architectural link loaded | The host verdicts unchanged; one line per linked level with both heights in mm and `same height` or `DIFFERS by N mm`. Check one against a level head in a section with the link visible. **Negative:** a linked level name this model lacks reads `NO level of that name in this model` **Positive held 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), *House Scratch 1042* (a copy of `rac_basic_sample_project.rvt`) with *Datum Link 1036.rvt* - a second copy of the same file - linked origin to origin and then moved 100 mm up, for issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905):** `REPORT_LEVEL_ELEVATIONS includeLinks=true` - linksSearched 1, *"1 link(s) read: 6 linked level(s) at a different height from this model's level of the same name"*, each line both heights, e.g. *"'Level 1' at 100.0 mm here (its own level head reads 0.0 mm); this model's at 0.0 mm - DIFFERS by 100.0 mm"*. Not struck: the negative (a linked level name this model lacks) cannot be made with two copies of one file. **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 8 (DRAFT).** `report-level-elevations` moved on since this check was written. Run this item on version 8. |
| **BH7** | `check-category-mismatch`, `nameKeywords=Door`, `expectedCategory=Doors`, `includeLinks=true` | `elements` and `foundIn` unchanged; the link's line gives its wrong, right and scanned counts, the right count matching a door schedule opened in the link |

**What cannot be answered here.** Every row needs a Revit. What was checked without one: the seven compile on
2020 to 2027, and every suite passes.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SELECT_BY_ELECTRICAL_CIRCUIT` reads PROVEN on its card, at version 3 - its `proof` block is signed by Ajmal
PS, 2026-10-18, on Project1 (3,147 elements), Revit 2020, session 2648. So where this page calls a card named here
DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the
card. Whether BH1 to BH7 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

`Snowdon-scratch_ajmal.al` (a scratch copy), Revit 2024, BE1 passed first. Every card here is PROVEN on its host-only run, so `batch-prove` says ALREADY: run each row in the chat with `revit_read` - a read, nothing to Keep. Check in Manage Links that the link is Loaded, and in the 3D view used that it is visible.

- **Each row, twice:** the row's sentence *with* "**including linked models**" (e.g. *"audit these MEP openings including linked models"*), then the same without it. **Pass:** the host answer (`elements` and its counts) **the same both times**, and with links a `linkedMatches` line per link as the row says. **Fail:** a linked element selected or carried, or the host answer changed.
- **The negative:** the same sentence in a model with no links (checked in Manage Links). **Pass:** no `linkedMatches` line, `linksSearched` 0.
- **Record** each link's line word for word in the row, beside what the link itself shows (its schedule, tab-picked element or plan dimension).

*Written 2026-12-09 (J10, a cloud session, no Revit; nothing was run).* Every card in this group is PROVEN host-only, so
`batch-prove` answers `ALREADY` and no job file can carry these rows: the linked half is read **in a chat**, by eye.
Nothing here changes the model. **Set up once:** Revit 2024, `Snowdon-scratch_ajmal.al` in front (six links - Manage
Links shows them all *Loaded*), Heron connected. **Negative model:** a Revit 2024 project with no links - `S1205 Blank`,
the link-free model `check-link-coordinates`' proof used on 2026-12-05 (check Manage Links is empty first). In every
answer read the binding note first: it must say `includeLinks` given and `true`, and `linksSearched` must be the number
of link FILES, not placements. **Fail, every row:** a host count that moves when links are added; anything from a link
selected in Revit; a link line on the link-free model that does not read *"Links asked for, NONE loaded"*.

- **BH1** - select openings, at least one through a wall of the architectural link. Type: *"Audit these openings,
  including the linked walls."* Pass: that opening's line reads *inside <link> - Walls '<type>' (id N in the link), Fire
  Rating <value>*; Tab-pick the wall in the link and compare id and rating. Negative: an opening in open space reads
  *inside nothing in any link*.
- **BH2** - select sleeves through a linked wall whose type has a Fire Rating. Type: *"Check these sleeve sizes,
  including the linked walls."* Pass: each sleeve's line names the wall and its rating; a wall type with no rating reads
  *Fire Rating not set*. (`check-sleeve-size` is version 4 now.)
- **BH3** - select ONE pipe that runs through a linked wall. Type: *"What does this pipe pass through in the linked walls?
  Include the links."* Pass: nothing selected from the link; the link line names the pipe and the wall, its id in the
  link and its Fire Rating. Negative: a pipe clear of everything reads *0 overlap*. Write down how long it took.
- **BH4** - needs the electrical model linked. Type: *"Select the power circuits, including the links."* Pass: the link
  line's loads, circuits and panel names match a panel schedule opened in the link.
- **BH5** - needs a plumbing or mechanical link with a fully connected system. Type: *"Report the pressure drop, including
  the linked systems."* Pass: the link line gives calculated and UNCALCULATED counts; the connected system's critical
  path matches its own properties in the link.
- **BH6** - type: *"Compare the levels with the linked models."* Positive already held 2026-11-20 on Revit 2020 (row
  above). Still owed: the negative - a link with a level name this model lacks reads *NO level of that name in this
  model*. Snowdon's links have their own level names: check one there.
- **BH7** - type: *"Find elements named Door that are not in the Doors category, including the links."* Pass: the link
  line gives wrong, right and scanned counts; the right count matches a Door Schedule opened in the link.
