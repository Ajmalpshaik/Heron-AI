# Needs checking — Group QF

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group QF - a sheet named by its number, one of two same-named parameters selected, a refused value never thrown - BUILT, NOT RUN IN REVIT (2026-11-24)

**Tracked as GitHub issue [#1339](https://github.com/Ajmalpshaik/Heron-AI/issues/1339) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** three gaps met on 2026-11-24 on Revit 2020 (session 29500, add-in 0.3.0), filling a site sheet's
title block from a reference sheet on 4355-BHVD-3D-60P00-BL003A (15 sheets, three named *Unnamed*):
[row 5b-2015](../fragment-issues/row-5b-2015.md) (which sheet is in front could not be told, and no sheet
could be named by its number), [row 5b-2016](../fragment-issues/row-5b-2016.md)
(`SELECT_BY_PARAMETER_VALUE` could not pick one of two *Sheet Number* parameters) and
[row 5b-2017](../fragment-issues/row-5b-2017.md) (`SET_PARAMETER_VALUES_BY_ID` threw on a Yes/No given
`-1`). All three were fixed in a cloud session with no Revit.

**What is done and what is not.** The add-in and both cards compile for 2020 to 2027
(`tools/check-compile.py`, `tools/check-fragments-compile.py`, 2026-11-24, in a cloud container), and
`tests/test_sheet_by_number.py` and `tests/test_companion.py` hold the code's shape - each seen red on the
code before the change. **Not tested in Revit.** `SELECT_BY_PARAMETER_VALUE` (version 5) and
`SET_PARAMETER_VALUES_BY_ID` (version 11) are `DRAFT`, so `revit_change` refuses the second until it is
signed. The add-in must be rebuilt and redeployed before QF1.

**The model: a saved copy of a model with sheets, never the working model** - three sheets given one name
(*Unnamed*) and different numbers, one shared Yes/No sheet parameter bound to Sheets. Revit 2020 first.

**Matched to the recorded proofs, 2026-12-03 (R7, a cloud session with no Revit; issue #1339).** Night 2026-11-24 (commit 02d6ab27) signed `select-by-parameter-value` (version 5) and `set-parameter-values-by-id` (version 11) PROVEN on Revit 2024, *Night Rig 1124*, and this file still calls both DRAFT. Each proof is the card's general positive and negative; none ran this group's sheet cases, which are Revit 2020 and need a model with two *Sheet Number* parameters. So all five items are still owed, none struck. Neither card has moved since it was signed. Each card's own header comment still says *"DRAFT again until QF2 and QF3 (QF4 and QF5) are run"*, which no longer matches its `heron-status`: the owner signed the general proof, and the sheet cases remain extra checks. That comment is the card's, so it is not changed here.

| ID | Do this | Pass looks like |
|---|---|---|
| **QF1** | Open one of the three *Unnamed* sheets. `revit_view_image` with `view` empty; then `view=Unnamed`; then `view=<that sheet's number>`; then `view=Sheet <number> - Unnamed`; then `view=<the id the first answer gave>`. **Negative:** `view=NO-SUCH-NUMBER` | The first answer reads *"sheet <number> - 'Unnamed' (DrawingSheet, view id N)"*; `Unnamed` refuses listing three DIFFERENT *"Sheet <number> - Unnamed"*; the next three each picture that sheet; the negative refuses *"no sheet numbered that"*, nothing pictured. `revit_views` gives the view in front's id and number. Then a card whose `view` input goes through the binder - `REPORT_TAGS_AND_TARGETS`, `view=<that sheet's number>` - reads that sheet, not another **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** This item tests the add-in's sheet binder, not a card, so there is no proof block; no run is recorded in this group or any later one. |
| **QF2** | `SELECT_BY_PARAMETER_VALUE`, categories Sheets, matchMode equals, matchText one sheet's number: (i) `parameterName=Sheet Number {SHEET_NUMBER}`; (ii) `Sheet Number`; (iii) **negative** `Sheet Number {NO_SUCH_PARAMETER}` | (i) exactly that sheet, ambiguous 0; (ii) 0 selected, ambiguous = the sheet count, the finding naming *'Sheet Number {SHEET_NUMBER}' or 'Sheet Number {VIEWER_SHEET_NUMBER}'*; (iii) 0, *"NOTHING carries"* **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `select-by-parameter-value` is PROVEN at version 5 (signed 2026-11-24 by Ajmal PS, commit 02d6ab27): Revit 2024, *Night Rig 1124* (3,349 elements), session 26904. Its positive was Walls, `Base Constraint` contains *Le...* - `found 6` of 6; its negative `ZZZNOTHINGHERE` - 0 of 6. Neither is a sheet with two *Sheet Number* parameters, and nothing was run on Revit 2020 - so the case version 5 was made for (row 5b-2016) is unproved. |
| **QF3** | The same with `parameterName=Sheet Number {VIEWER_SHEET_NUMBER}`, and with the shared Yes/No parameter named `<its name> {<its GUID>}` | Each reads that one parameter alone, ambiguous 0 - what `VIEWER_SHEET_NUMBER` holds on a sheet recorded as found **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `select-by-parameter-value` is PROVEN at version 5 (signed 2026-11-24 by Ajmal PS, commit 02d6ab27): Revit 2024, *Night Rig 1124* (3,349 elements), session 26904. Its positive was Walls, `Base Constraint` contains *Le...* - `found 6` of 6; its negative `ZZZNOTHINGHERE` - 0 of 6. No `{VIEWER_SHEET_NUMBER}` or Yes/No `{GUID}` name was asked; unproved. |
| **QF4** | `SET_PARAMETER_VALUES_BY_ID` with a CSV: id column, then the shared Yes/No column - (i) every cell 1 or 0; (ii) **negative** one cell `-1`; (iii) by key, `key=Sheet Number\|in=Sheets`, one row giving the box `-1` | (i) written = rows, each box as asked; (ii) NOTHING written, `stale` *"is a Yes/No, which takes 1 or 0 (yes or no) - not '-1'"*, the outcome line REFUSED or NOTHING CHANGED - never `fragment_threw` - and no other box moved; (iii) that key refused with the same words, the other rows written **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `set-parameter-values-by-id` is PROVEN at version 11 (signed 2026-11-24, commit 02d6ab27): Revit 2024, *Night Rig 1124*, session 26904, rolled back. Its negative was a key row naming a level that is not there (*Heron No Such Level: no element in Levels has Name ...*, `refused 1`, 0 written). No Yes/No column, no cell `-1` and no CSV was run - the case version 11 was made for (row 5b-2017) is unproved. |
| **QF5** | `SET_PARAMETER_VALUES_BY_ID`, id rows, two rows: a sheet's text parameter, and a number parameter given `abc` | NOTHING written - the text row is not kept either - `stale` names the number row *"Revit would not take 'abc'"*; never `fragment_threw` **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `set-parameter-values-by-id` is PROVEN at version 11 (signed 2026-11-24, commit 02d6ab27): Revit 2024, *Night Rig 1124*, session 26904, rolled back. Its negative was a key row naming a level that is not there (*Heron No Such Level: no element in Levels has Name ...*, `refused 1`, 0 written). Its negative was one key row, not id rows, and no two-row text-and-number case was run. Unproved. |
