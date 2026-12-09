# Needs checking — Group JE

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group JE - three sheets moved onto another title block family in one call: `SET_SHEET_TITLE_BLOCK` version 2 (2026-10-28)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

From [row 5b-1343](../fragment-issues/section-5b-rows-1326-1350.md). On Revit 2020 (session 33972), in a real
BIM 360 project, five sheets on one title block family were asked onto a type of another family. Version 1
threw *"The referenced object is not valid, possibly because it has been deleted from the database"* and
changed nothing: it walked one list of every title block for each sheet, and on the second sheet it read the
title block it had deleted for the first.

**What changed.** [`impl/any/fragment.cs`](../../brain/fragments/set-sheet-title-block/impl/any/fragment.cs)
keys each title block by the sheet it sits on, in one pass, before the first delete; each sheet looks up its
own. A sheet handed in twice reads the sheet again instead of touching the instance its first pass deleted.
Same-family swaps, the read back and every count are as version 1 had them.

**What is done and what is not.** It compiles for all eight releases (`tools/check-fragments-compile.py`,
2026-10-28). **Nothing here has run in Revit.** The card is DRAFT until JE3 and JE4 pass on one release and
the owner signs; version 1's proof is kept on the card as a record and is stale. The owner asked for it on
**Revit 2020, 2024 and 2027**: the first release signs the proof, the other two are `--release` entries
([D-131](../decisions/D-131.md)).

**The models - scratch, never a working project.** One copy per Revit, every one saved with the same title,
*JE Title Blocks*, so one job file serves all three and `--session <process id>` says which Revit:

| Revit | Copy of | Saved as |
|---|---|---|
| 2020 | `C:\Program Files\Autodesk\Revit 2020\Samples\rac_basic_sample_project.rvt` | `%TEMP%\heron-work\group-je\2020\JE Title Blocks.rvt` |
| 2024 | `C:\Program Files\Autodesk\Revit 2024\Samples\Snowdon Towers Sample HVAC.rvt` | `%TEMP%\heron-work\group-je\2024\JE Title Blocks.rvt` |
| 2027 | `C:\Program Files\Autodesk\Revit 2027\Samples\Snowdon Towers Sample HVAC.rvt` | `%TEMP%\heron-work\group-je\2027\JE Title Blocks.rvt` |

The title blocks are two families from Revit 2020's own library, loaded into all three:
`C:\ProgramData\Autodesk\RVT 2020\Libraries\US Imperial\Titleblocks\C 17 x 22 Horizontal.rfa` and
`...\D 22 x 34 Horizontal.rfa`, each with one type named as its family (read from the files' own type list,
2026-10-28). The job file is [`tools/jobs/set-sheet-title-block-je-2026-10-28.yaml`](../../tools/jobs/set-sheet-title-block-je-2026-10-28.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`, `--session
<process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| ~~**JE0**~~ | Open. The copy for this release open and in front in that Revit, nothing else of the owner's in it — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The title bar reads JE Title Blocks Struck 2026-11-13: PASSED - the verdict is in this… |
| ~~**JE1**~~ | *Arrange, kept in the copy.* `fragment --in "JE Title Blocks" load-family --write --apply --set "familyPath=C:/ProgramData/Autodesk/RVT 2020/Libraries/US Imperial/Titleblocks/C 17 x 22 Horizontal.rfa"`, the same for `D 22 x 34 Horizontal.rfa`, then `fragment --in "JE Title Blocks" create-sheets --write --apply --set "numbers=JE-01,JE-02,JE-03" --set "names=JE one,JE two,JE three" --set "titleBlockName=C 17 x 22 Horizontal"` | Both families loaded; three sheets made, none refused, *titleBlockNotFound* false **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - PASS recorded in this group (Revit 2020, Project2): both title block families loaded new and three sheets made; nothing was run again** |
| ~~**JE2**~~ | *Check the arrangement.* `fragment --in "JE Title Blocks" find-sheets --set numberOrNameContains=JE-`, then `fragment --in "JE Title Blocks" report-sheet-title-blocks --expect-from find-sheets` | Three sheets; `typesInUse` exactly *C 17 x 22 Horizontal : C 17 x 22 Horizontal*. Anything else and the runs below prove nothing **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - PASS recorded in this group (Revit 2020, Project2): three sheets found, typesInUse the C 17 x 22 type only; nothing was run again** |
| ~~**JE3**~~ | The positive - the D-30 positive. python tools/batch-prove.py… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **`replaced` 3** |
| ~~**JE4**~~ | The negative - the D-30 negative. JE3's negative leg, the same three sheets onto the type they carry — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `replaced` empty, `swappedInPlace` 0, `alreadyCarried` 3, `refused` empty Struck… |
| ~~**JE5**~~ | Nothing kept. JE2 again — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | All three still on C 17 x 22 Horizontal: both legs were rolled back Struck 2026-11-13… |
| **JE6** | *Revit 2024.* JE0 to JE5 on the 2024 copy, JE3 with `--release 2024` once the first release is signed | The same answers **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** `set-sheet-title-block` v2 is PROVEN on Revit 2020 only (signed 2026-10-28, Project2). The card carries no `--release` entry for 2024, and this group's own results table says NOT RUN: Revit 2024 was not open. |
| **JE7** | *Revit 2027.* JE0 to JE5 on the 2027 copy, JE3 with `--release 2027` | The same answers **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** As JE6: no `--release` entry for 2027 on the card, and the results table says NOT RUN: Revit 2027 was not open. |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck: none. Still owed: JE6, JE7 - the card is proved on Revit 2020 only and carries no `--release` entry. JE0 to JE5 were struck earlier.

**Since 2026-11-21, JE1's `create-sheets --write --apply` is refused until Group OZ is signed** (found by the review of [D-193](../decisions/D-193.md)'s merge): `CREATE_SHEETS` went back to DRAFT at version 4, and the bridge client refuses `--apply` for a DRAFT card ([D-117](../DECISIONS.md)). For JE6 and JE7 before then, make JE1's three sheets **by hand** - Revit's New Sheet on *C 17 x 22 Horizontal*, numbers JE-01 to JE-03, names *JE one*, *JE two*, *JE three* - and keep them; do not spend version 4's one `try-once` on this setup ([D-119](../DECISIONS.md)). Once [Group OZ](group-oz.md) is signed, JE1 runs as written.

The handed-twice route in `cases.yaml` is not arranged here: a selection never holds one sheet twice, and no
setup step in the library hands one in twice.

**Then sign**, on the owner's word only: `python brain/heron_validate.py accept set-sheet-title-block --by
"Ajmal PS"` on the first release that passes JE3 and JE4, and `heron-status` set to PROVEN in the same change;
then `accept set-sheet-title-block --release 2024 --by "Ajmal PS"` and the same for 2027. A row that fails
reopens 5b-1343; nothing in a row changes to make it pass.

### Results - Revit 2020, 2026-10-28

Run on Revit 2020 (session 33972) in **Project2**, a new project the owner opened for this test and never
saved, instead of the sample copy: the job file's `in:` was pointed at *Project2* in a scratchpad copy, and every
call was pinned with `--in "Project2" --session 33972`. The owner's real project, open in the same Revit, was
not named by any call. The code run is fingerprint `7a2bb9c7f1223ace`, this branch's version 2.

| # | Result | What it read |
|---|---|---|
| JE0 | PASS | *Project2* open beside the real project, never saved (`REPORT_OPEN_DOCUMENTS`) |
| JE1 | PASS | Both families loaded new, one type each, *C 17 x 22 Horizontal* and *D 22 x 34 Horizontal*; three sheets made, `refused` 0, `titleBlockNotFound` false. Kept in *Project2*. `load-family` also reported 14 analytical materials' colours changed by each load - *Project2* only |
| JE2 | PASS | `find-sheets` 3 (JE one, JE two, JE three); `typesInUse` *C 17 x 22 Horizontal : C 17 x 22 Horizontal* only |
| JE3 | PASS | `replaced` 3 - JE-01, JE-02 and JE-03 each named; `refused` 0, `swappedInPlace` 0, `alreadyCarried` 0; *"elements from find-sheets (3)"*; the group rolled back. No throw |
| JE4 | PASS | `alreadyCarried` 3, `replaced` 0, `swappedInPlace` 0, `refused` 0; rolled back |
| JE5 | PASS | `typesInUse` still *C 17 x 22 Horizontal : C 17 x 22 Horizontal* on all three |
| JE6 | NOT RUN | Revit 2024 was not open |
| JE7 | NOT RUN | Revit 2027 was not open |

`batch-prove` judged it PASS and wrote the draft. **Signed by Ajmal PS on 2026-10-28** - `accept
set-sheet-title-block --by "Ajmal PS"`, run in his own terminal on his word *"Yes, sign it"* - and the card set
PROVEN in the same change. JE6 and JE7 are still owed, each as a `--release` entry.

**What this group does not settle.** A real replace KEPT in a model goes through the add-in's delete question
first ([D-142](../decisions/D-142.md)) - Revit counts what goes with each old title block. On the owner's
project five sheets made it count 40 through `CHANGE_ELEMENT_TYPE`; which 40, and whether this card's replace
counts the same, is not read here. And the new title block is placed at the sheet's origin, as version 1
placed it - a sheet whose old one was moved off the origin is not arranged here.

### Ready to run (2026-12-09)

Written in a cloud session with **no Revit - NOT RUN, nothing signed.** `set-sheet-title-block` is PROVEN at version
2 on **Revit 2020** only (Project2) with no `--release` entry, so the job file
[`set-sheet-title-block-je-2026-10-28.yaml`](../../tools/jobs/set-sheet-title-block-je-2026-10-28.yaml) reads
`1 WOULD RUN` with `--release 2024` and with `--release 2027` (dry run, 2026-12-09). **Since this group was written,
`CREATE_SHEETS` is PROVEN again (version 6)**, so JE1's `create-sheets --write --apply` line above should no longer be
refused; if it is, make the three sheets by hand as the note above JE6 says. Set `$env:HERON_CLIENT_ID = "heron-pc"`
in PowerShell, in the Heron folder.

- **JE6 - Revit 2024 (J).** (1) JE0: the 2024 copy of `Snowdon Towers Sample HVAC.rvt` saved as
  `%TEMP%\heron-work\group-je\2024\JE Title Blocks.rvt`, in front. (2) JE1 and JE2 as the rows say, with
  `--session <2024 pid>` - **PASS:** three sheets JE-01 to JE-03, `typesInUse` only *C 17 x 22 Horizontal : C 17 x 22
  Horizontal*. (3) `python tools/batch-prove.py tools/jobs/set-sheet-title-block-je-2026-10-28.yaml --release 2024
  --session <2024 pid>`. **PASS:** verdict `PASS`; positive `replaced` 3 naming all three sheets, `refused` empty,
  `swappedInPlace` 0, no throw; negative `alreadyCarried` 3, `replaced` 0. (4) JE2 again (JE5) - **PASS:** all three
  still on C 17 x 22. Then `python brain/heron_validate.py review set-sheet-title-block@2024`; `accept
  set-sheet-title-block --release 2024 --by "Ajmal PS"` only on your word. **FAIL:** any other verdict, a throw (*"The
  referenced object is not valid"* reopens row 5b-1343), or a sheet left on D 22 x 34.
- **JE7 - Revit 2027 (J).** The same four steps with the 2027 copy (`group-je\2027`), `--release 2027` and the 2027
  pid. Same PASS and FAIL. **X if Revit 2027 is not on the PC** (on 2026-12-03 it ran 2020 and 2024 only, per
  [`draft-night-e-revit2025plus-2026-12-03.yaml`](../../tools/jobs/draft-night-e-revit2025plus-2026-12-03.yaml)).
