# Needs checking — Group GP

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group GP - copies that stay on their workset: `COPY_ELEMENTS` version 3, the workset chosen and read back (2026-10-17)

**Tracked as GitHub issue [#996](https://github.com/Ajmalpshaik/Heron-AI/issues/996) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `copy-elements` went from version 3 to version 6 and is PROVEN there (2026-11-26, Night Rig 1126, Revit 2020, a general case with `toWorkset` not given). GP0 is not struck although the issue lists it as settled: its pass depends on Group EI's EI3, which is itself still owed.

Found 2026-10-15 on a real BIM 360 project in Revit 2020: builders-work openings copied from instances on
`BHVD_BW_WALL_OPENING` landed on the ACTIVE workset, because that is where Revit puts every copy, and had to be
moved with `SET_ELEMENT_WORKSET` afterwards. [Row 5b-860](../fragment-issues/section-5b-rows-851-875.md).

**What changed.** [`COPY_ELEMENTS`](../../brain/fragments/copy-elements/fragment.yaml) (FRG-GEO-005) takes
`toWorkset`: `source` puts each copy on the workset of the element it is a copy of (its Workset value set
from its original's, as `SET_ELEMENT_WORKSET` writes it), a user workset's name puts every copy on it (the
copy made with that workset ACTIVE, as a modeller would, and the active workset put back after), and `active`
is Revit's own way. `onWorksets` reads every copy's workset back from the model,
with a count on each, and says how many follow their host or view (a curtain panel, a mullion) and were not set.
**Left out, `toWorkset` is `active`** - the card's `absent: active` - and version 2's code runs with no workset
read or written, so every caller, the building-shell skill and every job file are unchanged. A choice in a
model that is not workshared, or a workset name the model does not have, is refused before anything is copied.
Both the offset path and the onto-levels path take it.

**What is compiled and what is not run.** Every fragment compiles on all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-17), and every new Revit member was read off the reference
assemblies as the same on all eight. **None of it has run in Revit.** `impl/` changed, so version 2's proof
(fingerprint `e99fc62f3cec4117`, Group DX) no longer describes the code: **the card is DRAFT**, and until GP11
`revit_change` refuses to keep a change from it ([D-117](../DECISIONS.md)) - that includes building-shell's
typical storey copied onto levels. A DRAFT may still be run once on the saved model in front behind Revit's
Keep or Discard box (`try-once`, [D-119](../DECISIONS.md)).

**TWO NEW PROJECTS, NEVER A WORKING MODEL AND NEVER ANY 4355-\* MODEL.** Made by hand before GP1, in Revit 2020
first, exactly as [`tools/jobs/copy-elements-v3-worksets-2026-10-17.yaml`](../../tools/jobs/copy-elements-v3-worksets-2026-10-17.yaml)
says: *Heron Copy Worksets WS* - a new project from the default metric template, worksets enabled, a second
user workset *Heron Openings* beside Workset1, four walls on Level 1 drawn with Heron Openings active, then
Workset1 made active again; and *Heron Copy Worksets Plain* - a new project from the same template, never made
workshared, with four walls on Level 1. Version 2's run record in `brain/proof-drafts/runs/copy-elements.json`
is moved aside first, because the job writes to that path.

| # | Run | Look for |
|---|---|---|
| **GP0** | **First** - the add-in rebuilt and deployed for Revit 2020 with the `absent:` rule ([Group EI](group-ei.md) EI3, [row 5b-488](../fragment-issues/section-5b-rows-476-500.md)), Revit restarted and the Claude app restarted | EI3 passes. **Without it a call that leaves `toWorkset` out is refused** for a missing value - every existing caller of `COPY_ELEMENTS` would stop - so nothing below is run on an add-in older than 2026-10-16 **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** Not struck: EI3 of Group EI is not struck. The version 6 proof does show the add-in binding an optional input left out (every optional input *not given* in its record) on Revit 2020; the server half of EI3 - a request left without `which` being sent - was not shown. |
| **GP1** | `python tools/batch-prove.py tools/jobs/copy-elements-v3-worksets-2026-10-17.yaml`, *Heron Copy Worksets WS* in front - `toWorkset=source`, offset 3000,0,0, rolled back. Or the same once with `try-once`, kept on the owner's word ([D-120](../DECISIONS.md)) | **the D-30 positive**: 4 copies; `onWorksets` names the active workset Workset1, reads *"Read back, all 4 copies: Heron Openings 4"* and *"4 of 4 copies whose workset can be set are on the workset asked for"* **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| **GP2** | The same job's negative leg, *Heron Copy Worksets Plain* in front, the same values | **the D-30 negative**: `copies` 0, `onWorksets` empty, `refused` *"This model is not workshared ... Nothing was copied."*; the plain project still has four walls **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| **GP3** | Second route, in a scratch copy where GP1 was KEPT (or `try-once` kept): select the four copies and read Workset in the Properties palette; then Visibility/Graphics > Worksets with Heron Openings hidden | the palette says Heron Openings for every copy; with Heron Openings hidden, all eight walls disappear and nothing is left on Workset1 **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| **GP4** | In *Heron Copy Worksets WS*: four walls drawn with **Workset1** active, then `COPY_ELEMENTS` on them with `toWorkset=Heron Openings` (rolled back); then `toWorkset=Heron Nope` | the first: *"Every copy asked onto workset "Heron Openings" - made with it the active workset, and "Workset1" the active workset again after"*, *"Heron Openings 4"*, and the status bar's active workset Workset1 after the call; the second refused, naming *Heron Nope* and listing Heron Openings and Workset1, *"Nothing was copied"*. Then close Heron Openings (Collaborate > Worksets, Close) and ask for it again: refused, *"is closed in this session"*, nothing copied, the active workset unchanged **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| **GP5** | Mixed in one call: two walls on Workset1 and two on Heron Openings, both pairs the SAME wall type, `toWorkset=source` | *"Workset1 2, Heron Openings 2"* - each copy on its own original's workset, told apart by its place in plan **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| **GP6** | Hosted: a wall on Workset1 with a door placed while Heron Openings was active, only the WALL given, `toWorkset=source`; then a curtain wall on Heron Openings | the door's copy on Heron Openings and the wall's on Workset1; the curtain wall's panels and mullions counted as *"follow their host or view and were not set"*, and read back on the curtain wall's workset - write down what Revit actually did with them **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| **GP7** | Onto levels: the four Heron Openings walls, `offset=0,0,0`, `toLevels=Level 2`, `toWorkset=source` | `copiedTo` as version 2 (*"4 of 4 belong to Level 2"*) and `onWorksets` *"Heron Openings 4"* - the workset is set while the copies stand aside, before they are brought back **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| **GP8** | After GP0: the GP1 call with **no `toWorkset` at all** | **exactly version 2**: the copies on the active workset Workset1, `onWorksets` empty, `refused` empty, and the binding note *toWorkset not given - "active", the card's own default (optional)* **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| **GP9** | GP1, GP2 and GP8 once on Revit 2024 and once on 2027 | the same answers - a WorksetId is an int on every release, and 2024's 64-bit ElementId is not involved **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `copy-elements` moved on since this check was written. The version 6 proof did not use `toWorkset`; this item's workset case was not run on it. |
| ~~**GP10**~~ | Routing, on the owner's PC after the store is rebuilt from `main`: `heron_lookup` *"copy these and keep them on the same workset"* | `COPY_ELEMENTS`, by identity - measured in the cloud on both backends (trained model with and without the re-ranker), never yet on the owner's PC *(2026-11-26: [D-201](../decisions/D-201.md) removed the re-ranker, so no re-ranked backend is owed; the PC ranks on `model`, which the cloud run above measured. Since [D-203](../decisions/D-203.md) the same day the PC ranks on `lexical`. The run on the PC stays owed.)* **PASSED 2026-12-04 on the owner's laptop, no Revit - see the note at the end of this file.** |
| ~~**GP11**~~ | After GP1 and GP2 pass: read brain/proof-drafts/copy-elements.yaml, then python… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | the card PROVEN again with a new fingerprint; `revit_change` keeps changes from it again… |
| **GP12** | *The first use, on the owner's word, on a project he chooses - never a 4355-\* model:* builders-work openings copied with `toWorkset=source` | every copy on BHVD_BW_WALL_OPENING (or that project's own openings workset), no `SET_ELEMENT_WORKSET` afterwards |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `COPY_ELEMENTS` reads PROVEN on its card, at version 5 - its `proof` block is signed by Ajmal PS, 2026-11-02,
on P1102 MEP (21,446 elements), Revit 2020, session 33624. So where this page calls a card named here DRAFT, or says
nothing has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether
GP0 to GP12 were what that proof ran is NOT sorted here: for the owner.

**GP10, run 2026-12-04 night, the owner's laptop (Windows 11, Python 3.12.10), no Revit: `tools/score-routing.py --backend lexical` and `heron_lookup` called directly, on a detached worktree of origin/main at 69d25efb5 with a scratch `HERON_KNOWLEDGE`. Since D-203 lexical is the PC's one search, so this is the run these rows owed - PASSED.** *"copy these and keep them on the same workset"* reaches `COPY_ELEMENTS` by identity.

### Ready to run (2026-12-09)

Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

`copy-elements` is PROVEN at version 6 (2026-11-26, Night Rig 1126, Revit 2020) on a case with `toWorkset` left out, so the workset case has no record. On Revit 2020 `batch-prove` answers ALREADY; on **Revit 2024** a D-131 run is allowed. The 2026-10-17 file now has the same live setup chain (FILTER_ELEMENTS_BY_CATEGORY, SET_SELECTION; `select-by-level` was retired) and its dry run with `--release 2024` says WOULD RUN - not run in Revit. A second file with the same case is:

```
python tools/batch-prove.py tools/jobs/copy-elements-gp-j12-2026-12-09.yaml --dry-run --release 2024
python tools/batch-prove.py tools/jobs/copy-elements-gp-j12-2026-12-09.yaml --release 2024 --session <pid>
```

Dry run 2026-12-09 (J12, no Revit): `1 job(s): 1 WOULD RUN` with `--release 2024`; `1 job(s): 1 ALREADY` without.

**Models:** *Heron Copy Worksets WS* and *Heron Copy Worksets Plain*, made by hand as this group says - once in Revit 2020 for the chat rows, once in Revit 2024 for the job file. Never a working model, never any 4355-* model. Ask to Keep on.

- **GP0** - not a Revit run of this card: it waits on [Group EI](group-ei.md)'s EI3 (the server sending a request with an optional value left out). Run EI3 first; GP0 passes with it.
- **GP1, GP2** (Revit 2020, through the chat; on 2024 the job file above). *Heron Copy Worksets WS* in front, the four walls on Level 1 selected:
  1. Type: *"copy these 3000 mm along X and keep each copy on the workset of its original"* - press **Discard** after reading.
  2. Same in *Heron Copy Worksets Plain* (*"use this model"* first).
  - PASS GP1: 4 copies; `onWorksets` names the active workset Workset1 and reads *Heron Openings 4*, *4 of 4 copies ... on the workset asked for*. PASS GP2: refused *This model is not workshared ... Nothing was copied*, still four walls. FAIL: copies on Workset1, or anything copied in the plain project.
- **GP3** - GP1 again, press **Keep**. Select the four copies: Properties > Workset says *Heron Openings* for each; Visibility/Graphics > Worksets, hide Heron Openings - all eight walls disappear. Then Undo.
- **GP4** - four walls drawn with Workset1 active, selected: *"copy these 3000 mm along X onto the Heron Openings workset"* (Discard), then *"... onto the Heron Nope workset"*. Then close Heron Openings (Collaborate > Worksets) and ask the first again. PASS: *Heron Openings 4*, the status bar still Workset1 after; Heron Nope refused listing both worksets; the closed one refused *is closed in this session*, nothing copied.
- **GP5** - two Workset1 walls and two Heron Openings walls of one type selected, *"copy these 3000 mm along X and keep each copy on its original's workset"* (Discard). PASS: *Workset1 2, Heron Openings 2*.
- **GP6** - a Workset1 wall with a door placed while Heron Openings was active, only the wall selected, same sentence (Discard); then a curtain wall on Heron Openings. PASS: the door's copy on Heron Openings, the wall's on Workset1; panels and mullions counted as *follow their host or view and were not set*. Write down what Revit did with them.
- **GP7** - the four Heron Openings walls: *"copy these to Level 2 and keep them on their own workset"* (Discard). PASS: *4 of 4 belong to Level 2* and *Heron Openings 4*.
- **GP8** - after GP0: *"copy these 3000 mm along X"* with no workset word (Discard). PASS: copies on Workset1, `onWorksets` empty, the binding note *toWorkset not given - "active", the card's own default*.
- **GP9** - Revit 2024: the job file above (GP1, GP2), then GP8's sentence in the chat. **Revit 2027 half BLOCKED**: no Revit 2025+ on the owner's PC as it stands.
- **GP12** - the owner's own job, on a project he chooses, never a 4355-* model: *"copy these openings ... and keep each copy on the workset of its original"*. PASS: every copy on that project's openings workset; no SET_ELEMENT_WORKSET after.
