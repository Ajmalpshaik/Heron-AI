# Needs checking — Group FY

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-16 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group FY - every column of a schedule in one call, and a heading turned back to horizontal: `SET_SCHEDULE_APPEARANCE` version 3 (2026-10-17)

**Tracked as GitHub issue [#986](https://github.com/Ajmalpshaik/Heron-AI/issues/986) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Found on 2026-10-15 on a real project, Revit 2020 (never written to for proving). Ajmal PS asked *"make
all the fields formatting horizontal and centre"* on a schedule: it took one call per field - one undo
entry per column - and no call could turn a heading back to horizontal, because `headingSideways` false
meant "leave it" and only Vertical was ever written.
[Row 5b-620](../fragment-issues/section-5b-rows-601-625.md) has the finding.

**What changed.** [`SET_SCHEDULE_APPEARANCE`](../../brain/fragments/set-schedule-appearance/fragment.yaml)
(FRG-VIEW-061, was PROVEN, now DRAFT, version 3). `fieldName` "all" (also "every", "*", "all fields",
"all columns") is every column of each schedule, hidden ones included; names with commas between - "Mark,
Size" - are each one named, by field name or printed heading. One call, so one transaction and one undo
entry, and one read-back line per column. A text matching one column exactly is that column, as in
version 2. A new heading on more than one column is refused and the rest still applied. The new
`headingOrientation` - "horizontal" or "vertical" - is `optional: true` with `absent: leave`, so a caller
that never sends it gets exactly version 2; `headingSideways` true with "horizontal" is refused before
anything is written.

**What is compiled, tested and not run.** Every fragment compiles on all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-17). The fragment's own code was run in a cloud container
against stand-in types with the same member names - not Revit: on 2,304 version 2 style inputs version 3
gave the same results and left the same schedule state as version 2, and fourteen version 3 cases passed.
That proves the logic, not Revit's answer. **Nothing has run in Revit.** The add-in that binds
`absent: leave` is main's from #545 on; an add-in deployed before #545 refuses the call for the missing
`headingOrientation`.

**A NEW SCRATCH PROJECT WITH A SCHEDULE, never a working model and never any 4355-* model.** Revit 2020
first: a project from the default metric template, saved as *Heron Schedule Appearance.rvt*; draw four
walls; make a Wall Schedule with the fields Type, Length, Area, Mark and Comments; in its Properties >
Formatting set Mark's heading orientation to Vertical and Length's alignment to Left; place it on a new
sheet. Note each field's alignment and heading orientation from the Formatting tab before FY1.

| # | Run | Look for |
|---|---|---|
| **FY1** | The schedule clicked on the sheet. `revit_change` capability `SET_SCHEDULE_APPEARANCE`: fieldName=all, alignment=centre, headingOrientation=horizontal, newHeading="", columnWidthMm=0, headingSideways=false, hideOrShow="" | `changed` 5 and five `appliedAppearance` lines, each `Center, heading Horizontal`; on the sheet every column centred and Mark's heading horizontal again; **Edit > Undo lists ONE entry**, and one Ctrl+Z puts all five back as noted. **The D-30 positive****D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_APPEARANCE` is PROVEN at version 5 (signed by Ajmal PS 2026-11-02, P1102 MEP, Revit 2020, session 59096, rolled back, fingerprint current), but its recorded run wrote one heading on one field of two schedules (`changed 1`; units, calculation, cell style, multiple values and heading orientation all 'not given - leave'); fieldName all, alignment, the undo list and the sheet were never run.** |
| **FY2** | FY1's call with the sheet's TITLE BLOCK selected instead of the schedule | `changed` 0, `refused` *"not one of the 1 element(s) handed in is a schedule"*, nothing on the sheet moved. **The D-30 negative****D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_APPEARANCE` is PROVEN at version 5 (signed by Ajmal PS 2026-11-02, P1102 MEP, Revit 2020, session 59096, rolled back, fingerprint current), but its recorded run wrote one heading on one field of two schedules (`changed 1`; units, calculation, cell style, multiple values and heading orientation all 'not given - leave'). Its negative was a field that does not exist, not a selection holding no schedule.** |
| **FY3** | The schedule again, fieldName=all and every other value blank (alignment="", headingOrientation left out, headingSideways=false) | `changed` 0, `appliedAppearance` empty - nothing changed and nothing claimed. Version 2's first negative, on the new path**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_APPEARANCE` is PROVEN at version 5 (signed by Ajmal PS 2026-11-02, P1102 MEP, Revit 2020, session 59096, rolled back, fingerprint current), but its recorded run wrote one heading on one field of two schedules (`changed 1`; units, calculation, cell style, multiple values and heading orientation all 'not given - leave'). fieldName all with every other value blank is a different path from its negative (one unknown field).** |
| **FY4** | fieldName="Mark, Length, Nope", alignment=right, the rest blank | Mark and Length right-aligned and read back, Type, Area and Comments untouched, `notPresent` names *'Nope'***D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_APPEARANCE` is PROVEN at version 5 (signed by Ajmal PS 2026-11-02, P1102 MEP, Revit 2020, session 59096, rolled back, fingerprint current), but its recorded run wrote one heading on one field of two schedules (`changed 1`; units, calculation, cell style, multiple values and heading orientation all 'not given - leave'). Only the last half is answered: its negative named a missing column in `notPresent` (one name, not a list).** |
| **FY5** | fieldName=Mark, headingOrientation=vertical; then the same with horizontal | Mark's heading sideways, then horizontal - the change version 2 could not make. Each read back**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_APPEARANCE` is PROVEN at version 5 (signed by Ajmal PS 2026-11-02, P1102 MEP, Revit 2020, session 59096, rolled back, fingerprint current), but its recorded run wrote one heading on one field of two schedules (`changed 1`; units, calculation, cell style, multiple values and heading orientation all 'not given - leave'). headingOrientation was never sent.** |
| ~~**FY6**~~ | A version 2 caller: `python tools/batch-prove.py --only set-schedule-appearance tools/jobs/reprove-refusals.yaml` - it does not send `headingOrientation` | Runs, never refused for a missing value; the binding note reads `headingOrientation not given - "leave", the card's own default (optional)`; Mark's heading text written and its orientation untouched, as version 2's 2026-09-09 proof**PASSED - matched 2026-12-03 (D3, a cloud session, no Revit) to the version 5 proof; nothing was run again.** `SET_SCHEDULE_APPEARANCE` is PROVEN at version 5, signed by Ajmal PS 2026-11-02 (P1102 MEP, 21,446 elements, Revit 2020, session 59096, rolled back, fingerprint current). Its positive call was a version 2 shaped one - fieldName and newHeading only: the binding notes read `headingOrientation not given - "leave", the card's own default (optional)`, `changed 1`, the heading written on 'Room: Name', `orientationLeft true` - never refused for a missing value, orientation untouched. It ran on that card's own find-views arrangement, not on `reprove-refusals.yaml`'s Mark column: the check here is the binding and the untouched orientation, which the run shows. |
| **FY7** | fieldName=all, newHeading=X, alignment=centre; then fieldName=Mark, headingSideways=true, headingOrientation=horizontal | First: no heading changed, `refused` says *heading NOT written* over 5 columns, every column centred. Second: `refused` says the two ask for opposite things and NOTHING changed**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_APPEARANCE` is PROVEN at version 5 (signed by Ajmal PS 2026-11-02, P1102 MEP, Revit 2020, session 59096, rolled back, fingerprint current), but its recorded run wrote one heading on one field of two schedules (`changed 1`; units, calculation, cell style, multiple values and heading orientation all 'not given - leave'). Neither the all-columns heading refusal nor the opposite-orientations refusal was run.** |
| **FY8** | FY1 and FY2 once on Revit 2024 and once on 2027 | The same answers**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the card's only proof is Revit 2020; nothing on 2024 or 2027.** |
| **FY9** | Second route: Revit's schedule Properties > Formatting, each field in turn | Alignment and heading orientation as `appliedAppearance` said, field for field**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the card's proof says `second_route: NOT ESTABLISHED`.** |
| **FY10** | *Routing, on the owner's PC.* `heron_lookup` *"make all the schedule columns horizontal and centred"* and *"set every heading horizontal"* | `SET_SCHEDULE_APPEARANCE` first for both. Measured in the cloud on both embedding backends without the re-ranker (row 5b-620); the re-ranked backends were not measured there *(2026-11-26: [D-201](../decisions/D-201.md) removed the re-ranker, so no re-ranked backend is owed; the PC ranks on `model`, which the cloud run above measured. Since [D-203](../decisions/D-203.md) the same day the PC ranks on `lexical`. The run on the PC stays owed.)***D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: routing on the PC; no recorded run here.** |
| **FY11** | *Not the proof - an observation.* fieldName=all, hideOrShow=hide, then show | What Revit does with every column hidden - write it down. If Revit refuses, the refusal is named per column; if it allows it, `show` must bring all five back**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: an observation, never run.** |

Signing: Ajmal PS signs the FY1/FY2 draft; then he says whether the card goes back to PROVEN.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SET_SCHEDULE_APPEARANCE` reads PROVEN on its card, at version 5 - its `proof` block is signed by Ajmal PS,
2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 59096. So where this page calls a card named here
DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the
card. Whether FY1 to FY11 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **nothing here was run, nothing is a result.** Owed on
main: FY1-FY5, FY7-FY11 (FY6 is struck). `SET_SCHEDULE_APPEARANCE` is PROVEN on Revit 2020, so `batch-prove`
says ALREADY there: every Revit 2020 row is by hand. Only FY8's Revit 2024 half is a job file.

**Before you start.** Build the rig above FY1 in Revit 2020 (*Heron Schedule Appearance*), and give its new
sheet the number **FY01**. Ask to Keep **ON**, so every chat change asks Keep or Discard - press **Discard**
after reading unless the line says Keep. Command lines run in Git Bash from the Heron folder, after
**Free this model** on the ribbon if the chat used Heron in the last three minutes. Paste these two lines once:

```bash
export HERON_CLIENT_ID=j9-fy M="Heron Schedule Appearance"
F() { python mcp/client/heron_bridge_client.py fragment --in "$M" set-schedule-appearance --write "$@" < /dev/null; }
```

`F ...` is rolled back - nothing is kept. Click the Wall Schedule on FY01 first; the answer's binding note
must read *elements from the selection (N)* with the N you clicked.

- **FY1** - schedule clicked. In the chat: *"make every column of this schedule centred and every heading
  horizontal"*. Press **Keep**, look at the sheet, then open Edit > Undo's list. PASS: `changed` 5, five lines
  each *Center, heading Horizontal*, all columns centred, Mark's heading flat, **one** Undo entry, one Ctrl+Z
  puts all five back. FAIL: fewer lines, more than one Undo entry, Mark still vertical. Do FY9 before Ctrl+Z.
- **FY2** - click the sheet's **title block**, then `F --set fieldName=all --set alignment=centre --set
  headingOrientation=horizontal`. PASS: `changed` 0, refused *not one of the 1 element(s) handed in is a
  schedule*. FAIL: any column changed.
- **FY3** - schedule clicked: `F --set fieldName=all --set alignment= --set headingSideways=false`. PASS:
  `changed` 0, `appliedAppearance` empty. FAIL: anything claimed as changed.
- **FY4** - schedule clicked: `F --set "fieldName=Mark, Length, Nope" --set alignment=right`. PASS: Mark and
  Length read back right-aligned, Type, Area, Comments not named, `notPresent` names *'Nope'*. FAIL: any other
  column touched, or the call refused whole.
- **FY5** - schedule clicked. In the chat: *"turn the Mark heading horizontal"* - Keep; then *"turn the Mark
  heading vertical"* - Keep. PASS: on the sheet Mark lies flat, then sideways, each read back. FAIL: either
  refused or no change on the sheet. Ctrl+Z twice after.
- **FY7** - schedule clicked: `F --set fieldName=all --set newHeading=X --set alignment=centre`, then
  `F --set fieldName=Mark --set headingSideways=true --set headingOrientation=horizontal`. PASS: first - no
  heading written, refused says *heading NOT written* over 5 columns, every column centred; second - refused,
  the two ask for opposite things, `changed` 0. FAIL: any heading renamed X, or the second changes Mark.
- **FY8** - Revit 2024 half: a job file. Open the rig in Revit 2024, Save As *Heron Schedule Appearance 2024*,
  then `python tools/batch-prove.py tools/jobs/j9-fy-appearance-all-columns-revit2024-2026-12-09.yaml --release
  2024 --session <pid>`. PASS: the verdict PASS and the header's look-fors. **Revit 2027 half: not ready** -
  Revit 2027 is not on the owner's PC as recorded on 2026-12-03.
- **FY9** - after FY1's Keep: the schedule's Properties > Formatting, each of the five fields. PASS: alignment
  and heading orientation as FY1's lines said, field for field. FAIL: any field differs - a FRAGMENT-ISSUES row.
- **FY10** - in a chat in the Heron folder, no Revit needed: *"run heron_lookup on 'make all the schedule
  columns horizontal and centred' and on 'set every heading horizontal', and show me the first capability of
  each"*. PASS: `SET_SCHEDULE_APPEARANCE` first for both. FAIL: anything else first - write down what came.
- **FY11** - an observation, schedule clicked. In the chat: *"hide every column of this schedule"* - Keep if
  Revit allows it; then *"show every column of this schedule"* - Keep. Write down what Revit did. PASS for the
  record: a refusal named per column, or all five back after *show*. FAIL: columns lost after *show*.
