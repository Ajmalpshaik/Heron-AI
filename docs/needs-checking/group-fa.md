# Needs checking — Group FA

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group FA - sheet sets v2: sheets added to and taken out of an existing set, the print range put back, and two sets holding the same sheets flagged: `MANAGE_SHEET_SETS` and `LIST_SHEET_SETS` version 2 (2026-10-17)

**Tracked as GitHub issue [#988](https://github.com/Ajmalpshaik/Heron-AI/issues/988) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `MANAGE_SHEET_SETS` moved from version 2 (when these checks were written, 2026-10-17) to version 5, now PROVEN (signed 2026-11-26, Night Rig 1126, Revit 2020, commit fcc95933). That proof ran `create` mode only - a seven-sheet set made and rolled back, and a negative with no sheets found - so add, remove, print range put back, kept add and Revit 2024 order were not covered. Every run of `manage-sheet-sets` below is asked again on version 5.

Three things, from [row 5b-466](../fragment-issues/section-5b-rows-451-475.md) and two findings of
2026-10-14 on Ajmal PS's Revit 2020 job model 4355-BHVD-3D-21S10-BL001A. [Row 5b-545](../fragment-issues/section-5b-rows-526-550.md)
has the measurements. Ajmal PS starting the task on 2026-10-17 was his yes to change the PROVEN
`MANAGE_SHEET_SETS`.

**What changed.** [`MANAGE_SHEET_SETS`](../../brain/fragments/manage-sheet-sets/fragment.yaml) (FRG-SHT-015,
MODIFY) is **version 2 and DRAFT** - its proof of 2026-09-09 is kept as the record it is, and its
fingerprint no longer matches. Two new modes, `add` and `remove`, change what an EXISTING set holds under its
own name: the set is made current, its members read back, the elements given merged in or taken out, and
`ViewSheetSetting.Save()` called. A call that would change nothing is refused before `Save()` is asked
(Revit's own reference says it throws on an unchanged set), and so is one that would leave the set empty.
No new required input: they take `elements` and `setName`, as `create` does. New outputs `changed`,
`unchanged` and `printRange`. **And the print range is read first and put back** at the end, in a
`finally`, whatever happened in between; version 1 set it to "Selected views/sheets" and left it there.
[`LIST_SHEET_SETS`](../../brain/fragments/list-sheet-sets/fragment.yaml) (FRG-SHT-032, READ) is **version 2,
still DRAFT**: two sets holding exactly the same sheets and views, member for member, are each marked
"SAME sheets and views as" the other, paired in a new `sameSets`, and named in a finding.

**Declared 2020 to 2027 and compiles on all eight** (`tools/check-fragments-compile.py`). Every new Revit
member was looked up on every release with `tools/api-surface --members`. **Nothing here has run in Revit.**

**The model for every row but FA5's second half and FA6 is a NEW project**, "Heron Sheet Sets FA", made by
hand as the header of [`tools/jobs/manage-sheet-sets-v2-revit2020-2026-10-17.yaml`](../../tools/jobs/manage-sheet-sets-v2-revit2020-2026-10-17.yaml)
says: sheets A101 to A105; "HERON FA SET" = A101, A102 and the Level 1 floor plan; "HERON FA SHEETS" and
"HERON FA SHEETS COPY" = A101 and A102; Print Range left on **Current window**. Never a 4355 model for a
write.

| # | Run | Look for |
|---|---|---|
| **FA2** | **RUN FIRST.** Revit 2020, "Heron Sheet Sets FA" open: `python tools/batch-prove.py tools/jobs/j9-fa-manage-sheet-sets-remove-revit2024-2026-12-09.yaml --release 2024 --session <pid>` (the 2026-10-17 file names the retired `list-sheets`) - mode `remove`, all five sheets, rolled back. Its own file, because every run of one fragment writes the same record and the one signed is FA1's | positive on "HERON FA SET": `changed` 2, `unchanged` the ids of A103-A105, `memberCount` 1 (the plan left), `printRange` "Print range put back to Current window, as it was before."; negative on "HERON FA SHEETS": `done` false, `changed` 0, `refused` "Taking these out would leave 'HERON FA SHEETS' holding nothing, so nothing was taken out. To remove the whole set, use mode delete." **A set saved empty is a FAIL whatever the verdict says** **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `MANAGE_SHEET_SETS` moved on since this check was written. The version 5 proof is create mode only; this item's mode was not run on it. |
| **FA1** | **THE PROOF.** `python tools/batch-prove.py tools/jobs/j9-fa-sheet-sets-add-and-read-revit2024-2026-12-09.yaml --release 2024 --session <pid> --replace` (the 2026-10-17 file names the retired `list-sheets`) - mode `add`, all five sheets, rolled back. When FA2 to FA4 are seen as written, read [`brain/proof-drafts/manage-sheet-sets.yaml`](../../brain/proof-drafts/README.md), `python brain/heron_validate.py accept manage-sheet-sets --by "Ajmal PS"` and set `heron-status: PROVEN` | positive on "HERON FA SET": `changed` 3, `unchanged` the ids of A101 and A102, `memberCount` 6, `done` true, `printRange` put back to Current window; negative on "HERON FA NO SUCH SET": `done` false, `changed` 0, `refused` "No sheet set called 'HERON FA NO SUCH SET'." **and File - Print offers no set of that name afterwards - add never creates.** Then File - Print: every HERON FA set holds what it was made with **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `MANAGE_SHEET_SETS` moved on since this check was written. The version 5 proof is create mode only; this item's mode was not run on it. |
| **FA3** | **By hand - the add that changes nothing.** In the Project Browser select A101 and A102 only, then `python mcp/client/heron_bridge_client.py fragment manage-sheet-sets --write --set "setName=HERON FA SHEETS" --set mode=add --set newName=` (no `--apply`: rolled back) | `done` false, `changed` 0, `unchanged` both ids, `refused` "Every sheet and view given is already in 'HERON FA SHEETS' - nothing was added." - not a Revit error about an unchanged set, which is what calling `Save()` here would have raised **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `MANAGE_SHEET_SETS` moved on since this check was written. The version 5 proof is create mode only; this item's mode was not run on it. |
| **FA4** | **The print range - the finding of 2026-10-14.** Read off FA1 and FA2: before each, File - Print shows **Current window**; after each, and after its rollback, File - Print shows **Current window** again. Then once with the range set to **Selected views/sheets** first, FA1 again | after: the dialog on what it was before, and `printRange` saying so; with Selected first, `printRange` "Print range was already Selected views/sheets and is left there." **If the dialog shows Selected views/sheets while `printRange` says it was put back**, the dialog does not read the print manager the range was put back on: version 2 does not call `PrintManager.Apply()`, on purpose - Revit's reference says it pushes every local print setting to the global ones for all documents, a wider change than version 1 ever made. Record what was seen in row 5b-545; whether to call it is Ajmal PS's choice, not the next session's **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `MANAGE_SHEET_SETS` moved on since this check was written. The version 5 proof is create mode only; this item's mode was not run on it. |
| **FA5** | **The read, and `LIST_SHEET_SETS` version 2's proof.** The third job in FA1's file - `list-sheet-sets` on "Heron Sheet Sets FA", negative a project with no saved set open beside it (Group EA's "Heron Sheet Sets Empty", or the scratch MEP-sample copy EA1 used). Version 1 was PROVEN on 2026-10-17 by [EA1](group-ea.md); this card's change makes that proof stale, so FA5's record is the one signed: `python brain/heron_validate.py accept list-sheet-sets --by "Ajmal PS"`, then `heron-status: PROVEN`. EA1's own arrangement - two sets, "HERON PROOF SET" and "Set 1", holding the same four views - is a second positive if it is made again | "HERON FA SHEETS" and "HERON FA SHEETS COPY" each marked "SAME sheets and views as" the other, `sameSets` "HERON FA SHEETS = HERON FA SHEETS COPY", a finding "(2 sheets, 0 views each)"; "HERON FA SET" - the same two sheets AND a plan - **NOT** in `sameSets`; negative: `setCount` 0, `sameSets` empty. On BL001A: if the seventh set made there on 2026-10-14 is still saved, it and the first (8 sheets, the same 8 numbers) are paired in `sameSets` **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** `list-sheet-sets` has not moved (version 2, PROVEN 2026-10-18, Project1, Revit 2020), but that proof's positive held one set and no pair of same sets (`sameRows 0`, `sameSets` empty), so the `sameSets` pair this item looks for was never read. Run this item. |
| **FA6** | **The finding's own shape: a KEPT add, then Undo.** In a chat on "Heron Sheet Sets FA", *"add A103 to the HERON FA SHEETS set"*, **Keep** in Revit's Keep or Discard box ([Group ET](group-et.md)), then Ctrl+Z in Revit | File - Print: HERON FA SHEETS back to A101 and A102, **and the Print Range still Current window** - version 1 left it on Selected views/sheets here **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `MANAGE_SHEET_SETS` moved on since this check was written. The version 5 proof is create mode only; this item's mode was not run on it. |
| **FA7** | **NOT RUN - Revit 2024 or later.** FA1 and FA2 on a release where a set keeps its own print order (2023+), on a set whose order is set by hand in the View/Sheet Set dialog | the same answers; and WHERE the added sheets land in a hand-ordered set - version 2 does not read or write `OrderedViewList`, so the order is Revit's choice. Record what it does **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `MANAGE_SHEET_SETS` moved on since this check was written. The version 5 proof is create mode only; this item's mode was not run on it. |
| **FA8** | **A question, recorded, not fixed: the CURRENT set.** After FA1, which set File - Print shows as the current one - before and after the rollback | rename, delete and now add and remove make the set they work on the CURRENT set, and nothing puts the old one back (version 1 did the same for rename and delete). Record what the dialog shows; a fix is a change of its own **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `MANAGE_SHEET_SETS` moved on since this check was written. The version 5 proof is create mode only; this item's mode was not run on it. |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `MANAGE_SHEET_SETS` reads PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS,
2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 59096. `LIST_SHEET_SETS` reads PROVEN on its card, at
version 2 - its `proof` block is signed by Ajmal PS, 2026-10-18, on PHASES RAN AGAINST DIFFERENT DOCUMENTS: Project1,
Family1 - active was Project1, Revit 2020, session 2648. So where this page calls a card named here DRAFT, or says
nothing has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether
FA1 to FA8 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **NOT RUN, nothing passed.** `manage-sheet-sets` is
PROVEN at version 5 on Revit 2020 (create mode only). The 2026-10-17 job files select with `list-sheets`,
retired, and batch-prove refuses them; the new files select with `find-sheets`. *Heron Sheet Sets FA* is made
by hand as the paragraph above the table says (Revit 2020), and again as *Heron Sheet Sets FA 2024* for the
Revit 2024 files. `HERON_CLIENT_ID=heron-pc` and `--session <pid>` on every command line. Ask to Keep OFF
except FA6.

- **FA2 and FA1 on Revit 2024 (FA7's two runs) - jobs, the remove file first:**
  `python tools/batch-prove.py tools/jobs/j9-fa-manage-sheet-sets-remove-revit2024-2026-12-09.yaml --release 2024 --session <pid>`, then
  `python tools/batch-prove.py tools/jobs/j9-fa-sheet-sets-add-and-read-revit2024-2026-12-09.yaml --release 2024 --session <pid> --replace`
  ([remove](../../tools/jobs/j9-fa-manage-sheet-sets-remove-revit2024-2026-12-09.yaml),
  [add and read](../../tools/jobs/j9-fa-sheet-sets-add-and-read-revit2024-2026-12-09.yaml)).
  PASS: both `PASS`, with the values FA1 and FA2 give. FAIL: a set saved empty, or a set *HERON FA NO SUCH SET* in File - Print afterwards.
- **FA5 on Revit 2024 - the same add-and-read file** (above). PASS: `sameSets` *HERON FA SHEETS = HERON FA
  SHEETS COPY*, *HERON FA SET* not in it; negative `setCount` 0. FAIL: *HERON FA SET* paired, or the pair missing.
- **FA2, FA1 and FA5 on Revit 2020** (the card's own release - a job says ALREADY there), on *Heron Sheet Sets FA*, in this order:
  `python mcp/client/heron_bridge_client.py validate --in "Heron Sheet Sets FA" --out brain/proof-drafts/runs/manage-sheet-sets-fa2-2020.json --write --setup find-sheets --keep-chain --setup-set numberOrNameContains=A10 --negative-setup-set numberOrNameContains=A10 --set mode=remove --set newName= --set "setName=HERON FA SET" --negative-set mode=remove --negative-set newName= --negative-set "setName=HERON FA SHEETS" manage-sheet-sets`
  then the same with `--out brain/proof-drafts/runs/manage-sheet-sets-fa1-2020.json`, `mode=add` in both legs and
  `"setName=HERON FA NO SUCH SET"` in the negative; then
  `python mcp/client/heron_bridge_client.py validate --in "Heron Sheet Sets FA" --negative-in "Heron Sheet Sets Empty" --out brain/proof-drafts/runs/list-sheet-sets-fa5-2020.json list-sheet-sets`.
  PASS and FAIL as on 2024.
- **FA3 - the add that changes nothing (Revit 2020).** Two commands, one conversation:
  `HERON_CONVERSATION_ID=fa3 python mcp/client/heron_bridge_client.py fragment --in "Heron Sheet Sets FA" find-sheets --set "sheetNumbers=A101, A102"`, then
  `HERON_CONVERSATION_ID=fa3 python mcp/client/heron_bridge_client.py fragment --in "Heron Sheet Sets FA" manage-sheet-sets --write --expect-from find-sheets --set "setName=HERON FA SHEETS" --set mode=add --set newName=`
  (no `--apply`: rolled back), then `HERON_CONVERSATION_ID=fa3 python mcp/client/heron_bridge_client.py release`.
  PASS: `done` false, `changed` 0, both ids in `unchanged`, `refused` *"... already in 'HERON FA SHEETS' - nothing was added."*
  FAIL: a Revit error about an unchanged set, or `changed` above 0.
- **FA4 - the Print dialog, by eye.** Before and after each FA1 and FA2 run above, open File - Print. PASS:
  Print Range reads Current window every time, and `printRange` says it was put back. Then set Selected
  views/sheets yourself and run FA1 again: `printRange` *"... already Selected views/sheets and is left there."*
  FAIL: the dialog shows Selected views/sheets while `printRange` says it was put back - write what you saw here.
- **FA6 - a kept add, then Undo (Revit 2020, in the chat, Ask to Keep ON).** On *Heron Sheet Sets FA*, type:
  *"add A103 to the HERON FA SHEETS set"*. Press **Keep**, then Ctrl+Z in Revit. Look in File - Print.
  PASS: *HERON FA SHEETS* back to A101 and A102, Print Range still Current window. FAIL: A103 still in the set,
  or the range left on Selected views/sheets.
- **FA7 - the order on Revit 2024.** Before the 2024 files, put *HERON FA SET* in an order of your own in
  File - Print - Select... and write it down. After the rolled-back runs: the same order. Then, if you want where an
  added sheet lands, in the chat on *Heron Sheet Sets FA 2024* type *"add A103 to the HERON FA SET set"*, Keep,
  look at the order, then Ctrl+Z. PASS: the order as written, the added sheet's place written here.
  FAIL: your order lost after a rolled-back run.
- **FA8 - the current set, by eye.** Before FA1 (2020), note which set File - Print shows as current; after
  the run, look again. Since version 4 the card is meant to put the current set back. PASS: the same set
  before and after. FAIL: *HERON FA SET* left current - write it here; a fix is its own change.
