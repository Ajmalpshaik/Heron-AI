# Needs checking — Group KN

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group KN - the active workset: `SET_ACTIVE_WORKSET` (2026-11-01)

**Tracked as GitHub issue [#996](https://github.com/Ajmalpshaik/Heron-AI/issues/996) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for in the modeller's words: *"make Mechanical the active workset"*, *"set the active workset to
Shared Levels and Grids"*, *"switch to the Architecture workset"* - Revit's Collaborate > Active Workset,
and the Active Workset box on the status bar. Nothing in Heron left it set: `COPY_ELEMENTS` sets it for
one copy and puts it back. `brain/heron_retrieve.py`, Revit 2024, sent the three sentences to
`SET_VIEW_WORKSET_VISIBILITY`, `SET_ELEMENT_WORKSET` and `SET_VIEW_WORKSET_VISIBILITY`.

| What | Where | What it does |
|---|---|---|
| `SET_ACTIVE_WORKSET` (MODIFY) | [`brain/fragments/set-active-workset`](../../brain/fragments/set-active-workset/fragment.yaml) | Makes one user workset, **named exactly** (case and spaces included), the active workset. Reads the active workset **before and after** (`activeBefore`, `activeAfter`, read back from the workset table). A model that is **not workshared** is refused in Revit words and never made workshared. A name matching no user workset changes nothing and **lists every user workset**; one differing only in case or spacing is offered as *"did you mean"* and still refused. A **closed** workset is refused - open it first. A workset somebody else owns is still made active, as Revit's own box allows, and the owner is named (Article 12). Already active: `alreadyActive`, nothing set twice. One that does not read back as asked is set back and named |

**Risk and confirmation, as the nearest workset writes.** MODIFY, like `SET_ELEMENT_WORKSET` and
`RENAME_WORKSET`; Constitution Article 7's explicit confirmation is the workset's name typed exactly - no
find picks the target - and `revit_change`'s Keep or Discard ([D-126](../DECISIONS.md)) is the preview.
Not ADMIN like `CREATE_WORKSET`: it adds no project structure and moves no element; it changes which
workset this modeller's next new elements go on.

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01, a Linux container). Read off the shipped assemblies of
all eight with `tools/api-surface --members`: `Document.IsWorkshared`, `Document.GetWorksetTable`,
`WorksetTable.GetActiveWorksetId`, `SetActiveWorksetId` and `GetWorkset`, `FilteredWorksetCollector.OfKind`
and `ToWorksets`, `WorksetKind.UserWorkset`, `Workset.Name`, `Id`, `IsOpen` and `Owner`,
`WorksetId.InvalidWorksetId` and `WorksetId`'s `==` are present and unchanged 2020-2027. **Nothing here
has run in Revit.** The card is DRAFT.

**The transaction, and the question only a real Revit answers.** Revit's API documentation for
`SetActiveWorksetId`, the same in all eight releases (`RevitAPI.xml` in the Nice3point reference packages,
read 2026-11-01), lists `ArgumentException` and `ArgumentNullException` and **not**
`ModificationOutsideTransactionException`, which `RenameWorkset` and `Workset.Create` both list. So the call
needs no transaction and nothing says it refuses one; the snippet runs inside Heron's, as `COPY_ELEMENTS`'
own call does, and declares no `noTransactionOpen` ([D-125](../DECISIONS.md)). **Not known:** whether a
rolled-back run, a Discard or Revit's Undo puts the active workset back. If it does not, Constitution Article
8's one-step reversal does not hold for this card, and `activeBefore` is the only way back - KN4 measures it.

**Routing.** Measured through `heron_retrieve.find` on two scratch stores, before and after the card: every
declared utterance and routing-table sentence in the library reaches the card it reached before. **Questions
nobody declares** - *"which workset is active"*, *"what is the active workset"* - reached `SELECT_BY_WORKSET`
(a read) before and reach this card after; with the host's `question=true` they reach `SELECT_BY_WORKSET`,
never this card - and no card reports the active workset:
[row 5b-1370](../fragment-issues/section-5b-rows-1351-1375.md), OPEN, for the owner. Since 2026-11-01 a read reports it - `REPORT_ACTIVE_WORKSET`, [Group KO](group-ko.md) - and declares those sentences; the row is FIXED.

**The model - a NEW scratch project in Revit 2024**, never a working model. Every run below is rolled back
except KN1's arrangement and KN6's one run. The job file is
[`tools/jobs/set-active-workset-kn-2026-11-01.yaml`](../../tools/jobs/set-active-workset-kn-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **KN0** | *Open.* Revit 2024, Changes on at the ribbon | Nothing else open that Heron could pin |
| **KN1** | *Arrange, and KEEP it.* A new project from the metric architectural template; Collaborate > Worksets, OK (worksharing on); add user worksets **Mechanical** and **Architecture**; save as a central in `%TEMP%\heron-work\active-workset-kn`, close, and open a LOCAL of it. Choose **Workset1** in the status bar's Active Workset box. Separately, a second new project, never workshared, saved | Collaborate > Worksets lists Shared Levels and Grids, Workset1, Mechanical and Architecture; the status bar reads Workset1 |
| **KN2** | *Read first.* `LIST_WORKSETS` on the local | The four worksets, all open; the status bar still Workset1 |
| **KN3** | *The D-30 positive, and its negative - THE NEGATIVE FIRST.* The job file | Negative: `mechanical` - `changed` false, `refused` *No user workset is called "mechanical" exactly - did you mean "Mechanical"?* with the four listed, `activeAfter` *"Workset1"*. Positive: `changed` true, `activeBefore` *"Workset1"*, `activeAfter` *"Mechanical"*, `refused` empty |
| **KN4** | *Does a rollback put it back?* Straight after KN3's rolled-back positive, read the status bar's Active Workset box | **Record** whether it reads Workset1 (the rollback put it back) or Mechanical (it did not). If Mechanical, choose Workset1 again by hand before going on, and the card's reversibility note stands as written |
| **KN5** | *The refusals.* `validate set-active-workset --write` on the local: `worksetName` *Plumbing*; then close **Architecture** (Collaborate > Worksets, Close) and ask for *Architecture*; then an empty name; then on the never-workshared project, *Mechanical* | Plumbing refused, the four listed, no *did you mean*; Architecture refused *is closed in this session ... Open it first*, and still closed after; empty refused *No workset was named*; the plain project refused *This model is not workshared*, and still not workshared after. The status bar unchanged after every one |
| **KN6** | *Kept, through `try-once`, on the modeller's yes.* KN3's positive on the saved local, Workset1 active | Keep or Discard. Kept: the status bar reads Mechanical - the second route - and the same run again returns `alreadyActive` true. **Discarded: record what the status bar reads** - that is KN4's question again, through the Keep or Discard box |
| **KN7** | *Revit 2020.* KN1 and KN3 again | The same answers. Nothing the card calls changed between releases |

**Idle run 2026-12-07, Revit 2024 (build 24.3.50.51, add-in 0.2.0.0), session 18416, on a modeller's practice model (12,515 elements before and after; its file name holds personal data, so it is not written here), a workshared local whose user worksets are Workset1 and Shared Levels and Grids. `set-active-workset` version 1; every run rolled back.** Nothing above is struck: this was not the KN1 model.

- **KN3's pair, in this model's names: PASS** (batch-prove; the positive ran first, not the negative). Positive, `worksetName` *Shared Levels and Grids*: `changed` true, `activeBefore` *"Workset1"*, `activeAfter` *"Shared Levels and Grids"*, `refused` empty. Negative, *shared levels and grids*: `changed` false, refused by name with *did you mean "Shared Levels and Grids"?*.
- **KN4's question: a rollback did NOT put the active workset back.** The negative, run straight after the positive was rolled back, read `activeBefore` *"Shared Levels and Grids"*, not Workset1. Seen a second time going back: `worksetName` *Workset1*, rolled back, and the run after it read `activeBefore` *"Workset1"*. Read from the card's own answers; the status bar was not looked at.
- KN5 to KN7 were not run.

### Ready to run (2026-12-09)

Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

`set-active-workset` is DRAFT at version 1 - unchanged since this group's file was written. The same KN3 job is in the 2026-12-03 night file D with the model named (`in: "active-workset-kn"`), so that file is the one to run; [`set-active-workset-kn-2026-11-01.yaml`](../../tools/jobs/set-active-workset-kn-2026-11-01.yaml) is the same job without `in:` and runs on whatever model is in front.

```
python tools/batch-prove.py tools/jobs/draft-night-d-rigs-revit2024-2026-12-03.yaml --dry-run --only set-active-workset --only report-active-workset
python tools/batch-prove.py tools/jobs/draft-night-d-rigs-revit2024-2026-12-03.yaml --session <pid> --only set-active-workset
```

Dry run 2026-12-09 (J12, no Revit): `2 job(s): 2 WOULD RUN` (with Group KO's job). Values `Mechanical` / `mechanical`, written out in the file - no placeholder.

- **KN0, KN1** - by hand, Revit 2024, Changes on: the workshared central `active-workset-kn` in `%TEMP%\heron-work\active-workset-kn` with user worksets Mechanical and Architecture, closed and opened as a LOCAL; **Workset1** chosen in the status bar. Beside it `active-workset-kn-plain`, never workshared, saved. PASS: Collaborate > Worksets lists Shared Levels and Grids, Workset1, Mechanical, Architecture.
- **KN2** - in the chat: *"list the worksets"*. PASS: the four, all open; the status bar still Workset1.
- **KN3** - the job file above. PASS: negative `changed` false, *did you mean "Mechanical"?*, `activeAfter` Workset1; positive `changed` true, `activeBefore` Workset1, `activeAfter` Mechanical.
- **KN4** - straight after KN3, look at the status bar's Active Workset box. **Record** whether it reads Workset1 (the rollback put it back) or Mechanical (it did not - choose Workset1 again by hand).
- **KN5** - in the chat, Ask to Keep on, **Discard** each: *"make Plumbing the active workset"*; close Architecture (Collaborate > Worksets) then *"make Architecture the active workset"*; then in `active-workset-kn-plain` (*"use this model"*) *"make Mechanical the active workset"*. PASS: Plumbing refused with the four listed and no *did you mean*; Architecture *is closed in this session ... Open it first*, still closed; the plain project *This model is not workshared*, still not workshared; the status bar unchanged after each. (The empty-name refusal is a CLI-only case: `python mcp/client/heron_bridge_client.py fragment set-active-workset --in "active-workset-kn" --write --set "worksetName=" < /dev/null` - PASS *No workset was named*.)
- **KN6** - Workset1 active, *"make Mechanical the active workset"* - **Keep**. PASS: the status bar reads Mechanical; the same sentence again says it is already active. If you press Discard instead, **record** what the status bar reads.
- **KN7** - Revit 2020: KN1 made again in Revit 2020, then the same job command on that Revit. PASS: the same answers as 2024.
