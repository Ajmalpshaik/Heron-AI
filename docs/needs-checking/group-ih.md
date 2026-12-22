# Needs checking — Group IH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-21 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group IH - one schedule filter rule changed, the others kept: `SET_SCHEDULE_FILTERS` and `REPORT_SCHEDULE_DEFINITION` version 2 (2026-10-21)

**Tracked as GitHub issue [#907](https://github.com/Ajmalpshaik/Heron-AI/issues/907) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

From [row 5b-1290](../fragment-issues/section-5b-rows-1276-1300.md). On 2026-10-21, on project
4355-BHVD-3D-22S10-BL001A in Revit 2020, a modeller duplicated a motorized fire damper schedule into
*DUCT HEATER SCHEDULE (FIRST FLOOR)* and *(ROOF FLOOR)*. `REPORT_SCHEDULE_DEFINITION` answered
*filterCount 4* over the two schedules and nothing more: one rule in each held the value "MFD", the other
was most likely a level, and no Heron read could say. He asked to change MFD to EDH. `SET_SCHEDULE_FILTERS`
clears every rule and writes one, so it would have wiped the level rule; he made both changes by hand.

**What changed** - both widened, not duplicated, every version 1 call running as it did:

| What | Where | What it does |
|---|---|---|
| `SET_SCHEDULE_FILTERS` v2 | [`set-schedule-filters`](../../brain/fragments/set-schedule-filters/fragment.yaml) | MODIFY. `filterAction` - **replace** (left out: version 1), **change** one rule's value and/or match type keeping every other rule, **add** a rule beside the others, **remove** one rule. A rule is picked by its column; two rules on one column are refused until `ruleNumber` says which. `filterRules` gives several at once (`column \| match type \| value; ...`). A changed rule pointing at an element - a Level rule - takes another element's NAME, of the same kind; a changed number rule is refused (no units API). Nothing is written until the whole new set is known, and a refusal from Revit puts the old set back. `rulesBefore` and `rulesAfter`: the whole set, read before and read back after, on one line each |
| `REPORT_SCHEDULE_DEFINITION` v2 | [`report-schedule-definition`](../../brain/fragments/report-schedule-definition/fragment.yaml) | READ. `filterRules`: every rule of every schedule, numbered as `ruleNumber` counts, the column by its printed heading, the match type in words, the value as Revit shows it - a level by name. Only the filter part of the report changed |

**What is tested and not run.** Both compile for Revit 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-10-21), and every Revit member they call is on all eight (`tools/api-surface --members`).
**Nothing here has run in Revit.** Version 1's proofs no longer describe the code (D-30), so both are
DRAFT *(history - both are PROVEN on Revit 2020 today; a kept change goes through the chat with Ask to Keep on, as IH3 says)*.
`REPORT_SCHEDULE_DEFINITION`, a read, still runs.

**Unknown until IH1:** whether *Base Constraint* in a wall schedule holds the level itself (an element
value) or its name. Revit's Filter tab offers a list of levels, which points at the first; `filterRules`
says which, and IH3 is the row that depends on it. If it holds text, record it here and run IH3 on a
schedule whose level rule does hold an element - the real project's duct heater schedules, IH9.

**Needs.** The add-in as it is - nothing in `revit/` changed, so no rebuild. Changes on. Git Bash from the
Heron folder. **A SCRATCH PROJECT, never a working model**: *Heron Schedule Filters.rvt*, from the default
metric template, **Revit 2020** first, SAVED after the rig. **Order: IH0, then IH1 to IH3, then the rest.**
`validate` takes its value options BEFORE the fragment's name (Group HM's lesson). Every `validate` below
is rolled back.

| # | Run | Look for |
|---|---|---|
| **IH0** | *The rig, KEPT, by hand.* Four *Generic - 200mm* walls: two on Level 1 with Mark **MFD** and **EDH**, two on Level 2 with Mark **MFD** and **EDH**. A Walls schedule **IH WALLS (LEVEL 1)**, fields Mark and Base Constraint, Filter tab: *Mark equals MFD* AND *Base Constraint equals Level 1*. Duplicate it (Duplicate View - Duplicate) and rename the copy **IH WALLS (LEVEL 2)** - its rules stay Level 1's, as the real copy's did. A third, **IH WALLS (TWO ON MARK)**: *Mark begins with M* AND *Mark ends with D*. Sheets **IH01 - LEVEL 1**, **IH02 - LEVEL 2** and **IH03 - TWO ON MARK**, each with its schedule placed. Save | IH WALLS (LEVEL 1) and (LEVEL 2) each show ONE row - the Level 1 MFD wall; TWO ON MARK shows both MFD walls. If a sheet's view is not found by that name in IH1, name the one used everywhere below**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the rig is built by hand; nothing to match.** |
| **IH1** | *The read, positive and negative.* `python tools/batch-prove.py tools/jobs/j9-ih-filter-rules-revit2024-2026-12-09.yaml --release 2024 --dry-run`, then without `--dry-run` (the 2026-10-21 file names the retired `select-by-category-name`; on Revit 2020 IH1 is by hand, as the Ready to run block says) - its first job | Positive (IH01): `filterRules` *"'IH WALLS (LEVEL 1)': 1. Mark equals 'MFD'; 2. Base Constraint equals 'Level 1'"* - the level by NAME, the numbers in the Filter tab's order; the same rules in `findings`. Negative (the Level 1 walls): `filterRules` empty, `skippedNotSchedules` 2. **FAIL:** a number where the level should be, or rules numbered in another order than the Filter tab's**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: NOT settled, although the issue lists it as already settled. `REPORT_SCHEDULE_DEFINITION` is PROVEN at version 3 (signed 2026-10-22, Heron Capture Test, Revit 2020), but its run read ONE rule - Mark begins with '2-' - and skipped a non-schedule (`skippedNotSchedules 1`). A level rule shown by name, rules numbered in the Filter tab's order, and whether Base Constraint holds the level or its name were never read. IH10's own note says its signature stands for no other row.** |
| **IH2** | *The modeller's job, rolled back.* The same job file's second job | Positive (IH01): `rulesBefore` as IH1's rules; `rulesAfter` *"... 1. Mark equals 'EDH'; 2. Base Constraint equals 'Level 1'"* - **the level rule kept**; `replacedRules` *"'IH WALLS (LEVEL 1)' rule 1 was: Mark equals 'MFD'"*. **The D-30 negative** (IH03, both rules on Mark, no number): `cannotFilterBy` *"2 filter rules on 'IH WALLS (TWO ON MARK)' use 'Mark' - rules 1 and 2 - so which one was meant cannot be told..."*, `rulesAfter` empty, `filtered` 0. Afterwards IH1's read on IH03 shows its two rules unchanged**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_FILTERS` is PROVEN at version 2 (signed 2026-10-22, Heron Capture Test, Revit 2020), but its run changed the one rule of a one-rule schedule (Mark begins with '2-' -> '3-', `filtered 1`), so keeping the other rules never ran, nor the two-rules-on-one-column refusal.** |
| **IH3** | *The level rule, KEPT once.* Save, click the schedule on sheet IH02, then in the chat with *Ask to Keep* ON ask for `set-schedule-filters` on "Heron Schedule Filters" with `filterAction=change`, `filterFieldName=Base Constraint`, `filterValue=Level 2` (`revit_change`; `try-once` refuses a PROVEN card); look, then press **Keep** | `KEPT`. `rulesAfter` *"'IH WALLS (LEVEL 2)': 1. Mark equals 'MFD'; 2. Base Constraint equals 'Level 2'"*. On the sheet the schedule now shows the **Level 2** MFD wall; its Filter tab reads the same. IH1's read on IH02 says it too. ONE undo entry**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: a KEPT run with a level rule; the card's proof is rolled back and had no level rule.** |
| **IH4** | *The refusals, rolled back, on IH01.* `validate --write` with the IH01 arrangement (`--setup filter-elements-by-category --setup set-selection --set "categoryName=Schedule Graphics" --set "inViewOnly=IH01 - LEVEL 1"`, the same as `--negative-set`) and `--set filterAction=change`, each of: **a** `--set filterFieldName=Comments --set filterValue=X`; **b** `--set "filterFieldName=Base Constraint" --set "filterValue=Level 9"`; **c** `--set filterFieldName=Mark --set ruleNumber=2 --set filterValue=X`; **d** `--set filterAction=roughly --set filterFieldName=Mark --set filterValue=X` | **a** `notPresent` *"'Comments' on 'IH WALLS (LEVEL 1)' - a schedule cannot filter on a field it does not carry..."*. **b** `notPresent` *"rule 2 ... points at a Level, and no Level is called 'Level 9'. Those in the model: Level 1, Level 2"*. **c** `cannotFilterBy` *"rule 2 ... is on Base Constraint, not on 'Mark' - the number and the column disagree..."*. **d** `refused` naming replace, change, add and remove, and `rulesBefore` empty. `rulesAfter` empty and the rules unchanged every time**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: a, b, c and d never ran as written. The proof's negative (change on Model) gave `notPresent`, including the *a schedule cannot filter* wording on the Revision Schedule - a sentence seen once, not case a.** |
| **IH5** | *Add, then remove, rolled back.* On IH01: `--set filterAction=add --set filterFieldName=Mark --set "matchType=has value"`. On IH03: `--set filterAction=remove --set ruleNumber=2` | Add: `rulesAfter` three rules, the old two first and *"3. Mark has a value"* last. Remove: `rulesAfter` *"'IH WALLS (TWO ON MARK)': 1. Mark begins with 'M'"*, `replacedRules` naming the removed *Mark ends with 'D'***D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: add and remove never ran; the proof used `change` only.** |
| **IH6** | *Several at once, rolled back, on IH01.* `--set filterAction=change --set "filterRules=Mark \| \| EDH; Base Constraint \| \| Level 2"` | `rulesAfter` *"1. Mark equals 'EDH'; 2. Base Constraint equals 'Level 2'"* - both match types kept. Then with `--set filterFieldName=Mark` added: `refused` *"a column was named on its own AND a list of rules was given..."***D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `filterRules` (several at once) was 'not given' in the proof.** |
| **IH7** | *Version 1's call, unchanged, on IH01.* `--set filterFieldName=Mark --set "filterValue=" --set "matchType=has value"` and no `filterAction` - version 1's own arrangement in [`reprove-refusals.yaml`](../../tools/jobs/reprove-refusals.yaml) | `rulesAfter` *"1. Mark has a value"* - ONE rule; `replacedRules` naming both old rules. Version 1's answer shape: `filtered` 1, `appliedRules` one entry**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the proof always sent `filterAction=change`; a call without `filterAction` never ran.** |
| **IH8** | *A refusal from Revit puts the old set back, on IH01.* `--set "filterFieldName=Base Constraint" --set "filterValue=Level 2" --set matchType=equals`, no `filterAction` - a NEW level rule written as text | If IH1 showed an element value: `cannotFilterBy` quoting Revit's refusal and ending *"The rules it had were put back."*; IH1's read shows the two old rules. Version 1 left this schedule with no rules. If Revit accepts the text, record what `rulesAfter` says it holds - a finding for this group either way**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: a new level rule written as text never ran.** |
| **IH9** | *The real project, READ ONLY - the observation, not the proof.* `revit_read` with `REPORT_SCHEDULE_DEFINITION` on 4355-BHVD-3D-22S10-BL001A, the two DUCT HEATER schedules clicked on their sheets | `filterRules` names both rules of each schedule - the column holding EDH and the level rule by its level's name. The answer to *"what was the other rule"***D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: a read on the owner's real project; nothing to match.** |
| ~~**IH10**~~ | Signing, after IH1 to IH3. python brain/heron_validate.py draft <fragment> --from… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The proof blocks written - `SET_SCHEDULE_FILTERS`' positive IH3's kept run (D-120), its… |
| **IH11** | *The other releases.* IH1 and IH2 on Revit 2024 and on 2027 (`batch-prove --release`, D-131) | The same answers. A difference is a finding for this group, not a pass**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: both cards' proofs are Revit 2020 only.** |
| **IH12** | *Second route.* Revit's schedule Properties, Filter tab, opened beside every read-back above | What the answers said, rule for rule and in the same order**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: both proofs say `second_route: NOT ESTABLISHED`.** |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SET_SCHEDULE_FILTERS` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-22, on Heron Capture Test (21,317 elements), Revit 2020, session 60544. `REPORT_SCHEDULE_DEFINITION` reads
PROVEN on its card, at version 3 - its `proof` block is signed by Ajmal PS, 2026-10-22, on Heron Capture Test (21,317
elements), Revit 2020, session 60544. So where this page calls a card named here DRAFT, or says nothing has run in
Revit, that was true when it was written and is out of date as a statement about the card. Whether IH0 to IH12 were
what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **nothing here was run, nothing is a result.** Owed on
main: IH0-IH9, IH11, IH12 (IH10 is struck). Both cards are PROVEN on Revit 2020, so `batch-prove` says ALREADY
there (`tools/jobs/schedule-filter-rules-2026-10-21.yaml` reads ALREADY on 2020, and is REFUSED elsewhere for
its retired setup step): every Revit 2020 row is by hand. Only IH11's Revit 2024 half is a job file.
**IH3's kept run is the chat's Keep** (`try-once` takes only a DRAFT card, and
`SET_SCHEDULE_FILTERS` is PROVEN) - see the block below.

**Before you start.** IH0 first. Command lines run in Git Bash from the Heron folder, after **Free this
model** on the ribbon if the chat used Heron in the last three minutes. Paste these lines once:

```bash
export HERON_CLIENT_ID=j9-ih M="Heron Schedule Filters" C="--set filterAction=change"; mkdir -p "$TEMP/heron-work/j9"
F() { python mcp/client/heron_bridge_client.py fragment --in "$M" set-schedule-filters --write "$@" < /dev/null; }
```

`F ...` is rolled back - nothing is kept. Click the schedule on the sheet named first; the binding note must
read *elements from the selection (1)*. `$C` is `--set filterAction=change`.

- **IH0** - by hand, KEPT, as the row says; save. PASS: IH WALLS (LEVEL 1) and (LEVEL 2) show ONE row each, the
  Level 1 MFD wall; TWO ON MARK shows both MFD walls. Write the sheet names on the row if they differ.
- **IH1** - both legs, a read: `python mcp/client/heron_bridge_client.py validate --in "$M" --out
  "$TEMP/heron-work/j9/ih1.json" --setup filter-elements-by-category --setup set-selection --set
  "categoryName=Schedule Graphics" --set "inViewOnly=IH01 - LEVEL 1" --negative-set categoryName=Walls
  --negative-set "inViewOnly=FloorPlan: Level 1" report-schedule-definition`. PASS: *'IH WALLS (LEVEL 1)': 1.
  Mark equals 'MFD'; 2. Base Constraint equals 'Level 1'* - the level by NAME, in the Filter tab's order;
  negative `filterRules` empty, `skippedNotSchedules` 2. FAIL: a number for the level, or another order.
  Write down which Base Constraint holds - the level or its name (IH3 and IH8 depend on it).
- **IH2** - both legs, rolled back: the IH1 line with `--write`, `--out "$TEMP/heron-work/j9/ih2.json"`, the
  same positive `--set` pair plus `--set filterAction=change --set filterFieldName=Mark --set filterValue=EDH`,
  the negative `--negative-set "categoryName=Schedule Graphics" --negative-set "inViewOnly=IH03 - TWO ON MARK"`
  with the same three values as `--negative-set`, and `set-schedule-filters` last. PASS: `rulesAfter` *1. Mark
  equals 'EDH'; 2. Base Constraint equals 'Level 1'*, `replacedRules` *rule 1 was: Mark equals 'MFD'*; negative
  `cannotFilterBy` *2 filter rules ... use 'Mark' - rules 1 and 2*, `filtered` 0. FAIL: the level rule lost.
- **IH3** - save; Ask to Keep ON; click the schedule on IH02. In the chat: *"change this schedule's Base
  Constraint filter to Level 2, keep the Mark rule"* - look, then **Keep**. PASS: *'IH WALLS (LEVEL 2)': 1. Mark
  equals 'MFD'; 2. Base Constraint equals 'Level 2'*; the sheet shows the Level 2 MFD wall; the Filter tab
  agrees; ONE Undo entry. FAIL: the Mark rule gone, or two Undo entries.
- **IH4** - IH01's schedule clicked, each:
  **a** `F $C --set filterFieldName=Comments --set filterValue=X`;
  **b** `F $C --set "filterFieldName=Base Constraint" --set "filterValue=Level 9"`;
  **c** `F $C --set filterFieldName=Mark --set ruleNumber=2 --set filterValue=X`;
  **d** `F --set filterAction=roughly --set filterFieldName=Mark --set filterValue=X`.
  PASS: a `notPresent` *a schedule cannot filter on a field it does not carry*; b *no Level is called 'Level
  9'. Those in the model: Level 1, Level 2*; c `cannotFilterBy` *the number and the column disagree*; d
  `refused` naming replace, change, add, remove. `rulesAfter` empty every time. FAIL: any rule written.
- **IH5** - IH01 clicked: `F --set filterAction=add --set filterFieldName=Mark --set "matchType=has value"`;
  then IH03 clicked: `F --set filterAction=remove --set ruleNumber=2`. PASS: add - three rules, the old two first,
  *3. Mark has a value* last; remove - *1. Mark begins with 'M'*, `replacedRules` naming *Mark ends with 'D'*.
- **IH6** - IH01 clicked: `F $C --set "filterRules=Mark | | EDH; Base Constraint | | Level 2"`, then the same with
  `--set filterFieldName=Mark` added. PASS: first *1. Mark equals 'EDH'; 2. Base Constraint equals 'Level 2'*;
  second refused *a column was named on its own AND a list of rules was given*.
- **IH7** - IH01 clicked, a version 1 call with no `filterAction`: `F --set filterFieldName=Mark --set filterValue=
  --set "matchType=has value"`. The binding note must read *filterAction not given - "replace"*. PASS:
  `rulesAfter` *1. Mark has a value* - ONE rule; `replacedRules` naming both old rules; `filtered` 1.
- **IH8** - IH01 clicked, no `filterAction`: `F --set "filterFieldName=Base Constraint" --set
  "filterValue=Level 2" --set matchType=equals`. PASS if IH1 showed a level element: `cannotFilterBy` quoting
  Revit's refusal and ending *The rules it had were put back.* If Revit takes the text: write down what
  `rulesAfter` says - a finding either way.
- **IH9** - READ ONLY, the owner's project 4355-BHVD-3D-22S10-BL001A: click the two DUCT HEATER schedules on
  their sheets; in the chat: *"what are the filter rules of these two schedules?"* PASS: both rules of each
  named - the EDH column and the level rule by the level's name. Nothing may be changed.
- **IH11** - Revit 2024: open the rig in 2024, Save As *Heron Schedule Filters 2024*, then `python
  tools/batch-prove.py tools/jobs/j9-ih-filter-rules-revit2024-2026-12-09.yaml --release 2024 --session <pid>`.
  PASS: both jobs PASS and the header's look-fors. **Revit 2027 half: not ready** - Revit 2027 is not on the
  owner's PC as recorded on 2026-12-03.
- **IH12** - the schedule's Properties > Filter tab, open beside every answer above. PASS: rule for rule, in the
  same order. FAIL: any difference - a FRAGMENT-ISSUES row.
