# Needs checking — Group AW

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group AW - `revit_sheets` counts schedules: a sheet carrying only a schedule is not empty (2026-09-27)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**The owner's PC, Revit 2024, after the add-in is redeployed and Revit restarted.** Until then Revit runs
the old add-in and none of this can be seen. [Row 5b-238](../FRAGMENT-ISSUES.md#): the Sheet Agent
([`RevitSheets.cs`](../../revit/Heron.Revit.Addin/RevitSheets.cs), HERON-REVIT-SHT-029) counted only the
views on a sheet, so M-105, M-106 and M-107 in "heron ai bulding" - each carrying one schedule - were
reported as having nothing on them. It now counts schedules too, and leaves the titleblock's own revision
schedule out.

**What is already known, and it is NOT a proof.** It compiles on every release from 2020 to 2027, and
[`tests/test_sheet_contents.py`](../../tests/test_sheet_contents.py) runs the lines `revit_sheets` prints
and reads the add-in's count as text. Nothing has asked Revit's collector which schedules sit on which
sheet.

| # | Check | Expected |
|---|---|---|
| **AW1** | **The positive, read-only, on the working model.** Open "heron ai bulding" in Revit 2024 and ask *list the sheets* (`revit_sheets`). Nothing is changed, so the working model is fine | M-105, M-106 and M-107 each read `0 view(s), 1 schedule(s)` with **no** `NOTHING ON IT`, and the *"nothing placed on them"* warning no longer counts them. M-101 to M-104 still read `1 view(s)`. If the line says *"schedules not counted by this add-in"*, Revit is still running the old add-in - redeploy and restart, then ask again **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No recorded run counts schedules on a sheet. The only runs are the agent proofs of 2026-10-25 (HERON-REVIT-SHT-029, Project1 and Agent Proof MEP, `sheetCount` 0 to 7): they name no sheet holding only a schedule, and AW3 is struck on their fingerprint only. |
| **AW2** | **The negative - the revision schedule must not count.** On a **test copy**, never the working model: make one new sheet with the same titleblock as M-105 (check first that it shows a revision block), place nothing on it, and ask *list the sheets* | That sheet reads `0 view(s), 0 schedule(s)   <-- NOTHING ON IT`. If it reads `1 schedule(s)`, the titleblock's revision schedule is being counted and every empty sheet in a set will look full - the fix has failed its reason for existing **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No recorded run made an empty sheet on a title block with a revision block. The agent proof's own gaps say a negative case could not be run for this agent. |
| ~~**AW3**~~ | **Re-sign the Sheet Agent.** Its proof, [`brain/agent-proofs/HERON-REVIT-SHT-029.yaml`](../../brain/agent-proofs/HERON-REVIT-SHT-029.yaml), was signed 2026-09-19 against the code before this change, and `python tools/prove-agent.py check` now calls it STALE. Re-run `tools/prove-agent.py track` for HERON-REVIT-SHT-029 across two open models | A new proof whose fingerprint matches the changed file. Two models where the schedule count differs carry more than the three numbers the old proof moved. **Sign it after 5b-239's change is in as well** - that change edits the same file, so a proof signed before it goes stale again **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - python tools/prove-agent.py check, run 2026-12-03, reads 15 proofs: 13 current, 2 STALE (SEL-008 and VIE-013 only) - HERON-REVIT-SHT-029's proof is signed by Ajmal PS on 2026-10-25 and its fingerprint matches the source; nothing was run again** |

**AW4 to AW6 - the same count in `revit_export_check`** ([row 5b-239](../FRAGMENT-ISSUES.md#)). The Export
Agent ([`RevitExport.cs`](../../revit/Heron.Revit.Addin/RevitExport.cs), HERON-REVIT-EXP-018) counted a sheet
that "would print BLANK" by its views alone, so the same three sheets would have been among them. It now
calls the Sheet Agent's own schedule count, so the two answer one question by one rule. Same restart as
AW1: until it, Revit runs the old add-in. Known so far, and NOT a proof: it compiles on 2020 to 2027, and
[`tests/test_export_blank_sheets.py`](../../tests/test_export_blank_sheets.py) runs the lines
`revit_export_check` prints and reads the add-in's rule as text.

| # | Check | Expected |
|---|---|---|
| **AW4** | **The positive, read-only, on the working model.** In the same minute as AW1, ask *is this model ready to export* (`revit_export_check`) on "heron ai bulding". Nothing is changed | `would print blank` does not count M-105, M-106 or M-107, and equals the N in AW1's *"N sheet(s) have nothing placed on them"* finding (0 when AW1 has no such finding; the sheet list stops at 30, the finding does not) - the two agents now share one rule, so any difference is a defect. If the line says *"views only; schedules not counted by this add-in"*, Revit is still running the old add-in - redeploy and restart, then ask again **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The agent proof of HERON-REVIT-EXP-018 (2026-10-25, Project1 and Agent Proof MEP) moved `sheetsThatWouldPrintBlank` 0 to 1, but it is not set against AW1's count and no sheet there holds only a schedule. AW6 is struck on its fingerprint only. |
| **AW5** | **The negative - the revision schedule must not count here either.** On AW2's **test copy**, with AW2's empty sheet in place, ask `revit_export_check` | `would print blank` counts that sheet - one more than before it was made. If it does not, the titleblock's revision schedule is being counted and an empty sheet will go out in an issued set **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No recorded run made the empty sheet this item asks for. The agent proof's gaps say a negative case could not be run for this agent. |
| ~~**AW6**~~ | **Re-sign the Export Agent.** Its proof, [`brain/agent-proofs/HERON-REVIT-EXP-018.yaml`](../../brain/agent-proofs/HERON-REVIT-EXP-018.yaml), was signed 2026-09-18 against the code before this change, and `python tools/prove-agent.py check` now calls it STALE. Re-run `tools/prove-agent.py track` for HERON-REVIT-EXP-018 across two open models | A new proof whose fingerprint matches the changed file. A pair where one model has a sheet carrying only a schedule is the one that shows the new rule **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - python tools/prove-agent.py check, run 2026-12-03, reads 15 proofs: 13 current, 2 STALE (SEL-008 and VIE-013 only) - HERON-REVIT-EXP-018's proof is signed by Ajmal PS on 2026-10-25 and its fingerprint matches the source; nothing was run again** |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck: none. Still owed: AW1, AW2, AW4, AW5 - no recorded run counts schedules on a sheet. AW3 and AW6 were struck earlier (R2) on the agent proofs' fingerprints only.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **NOT RUN, nothing passed.** No fragment card is under
these rows - they check the Sheet Agent (`revit_sheets`) and the Export Agent (`revit_export_check`) - so
`batch-prove` cannot run any of them: every one is a chat check. Revit 2024, Heron's add-in as deployed on
the PC today.

- **AW1 - in the chat, the WORKING model "heron ai bulding" in front (read only).** Type: *"list the
  sheets"*. Look at the lines for M-101 to M-107. PASS: M-105, M-106 and M-107 each read `0 view(s), 1
  schedule(s)` with no `NOTHING ON IT`, M-101 to M-104 `1 view(s)`, and the *"nothing placed on them"* warning
  does not count M-105 to M-107. Write down that warning's number (N, or none). FAIL: any of M-105 to M-107
  reads `NOTHING ON IT`. If a line says *"schedules not counted by this add-in"*, the old add-in is running:
  redeploy, restart Revit, ask again.
- **AW4 - the same minute, the same model.** Type: *"is this model ready to export"*. PASS: `would print blank`
  does not count M-105, M-106 or M-107, and equals AW1's N (0 when AW1 had no such warning). FAIL: the two
  numbers differ, or one of the three schedule sheets is counted. *"views only; schedules not counted"* means
  the old add-in - redeploy and restart.
- **AW2 - by hand, then the chat, on a TEST COPY of "heron ai bulding" (never the working model).** Open
  M-105 and check its title block shows a revision block. View - Sheet, pick the same title block, place
  nothing, save. Type: *"list the sheets"*. PASS: the new sheet reads `0 view(s), 0 schedule(s)   <-- NOTHING
  ON IT`. FAIL: it reads `1 schedule(s)` - the title block's revision schedule is being counted.
- **AW5 - the same test copy, AW2's empty sheet still there.** Type: *"is this model ready to export"*. PASS:
  `would print blank` is one more than before the sheet was made (AW4's number, when the copy was saved
  after AW4; otherwise ask once on the copy before making the sheet). FAIL: the new sheet is not
  counted - an empty sheet would go out in an issued set.
