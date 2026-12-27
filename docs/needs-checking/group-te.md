# Needs checking — Group TE

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TE - three small fixes from the gate valve build: a missing save folder, unique ids typed for FILTER_ELEMENTS_BY_ID, and `=` in connector links - PARTLY RUN ON REVIT 2024 AND 2020 (2026-12-19)

**Tracked as GitHub issue [#2030](https://github.com/Ajmalpshaik/Heron-AI/issues/2030) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Struck 2026-12-27 from the records on this page (nothing was run again): TE1, TE3, TE7 and TE8.** Written
by a session with no Revit: the *Results* table below records each PASS on Revit 2024 - on the scratch
copies *Heron TE Project* and *Heron TE Valve* - and the three cards they ask have not moved since. The
other rows are as they were.

**Why:** three defects met on 2026-12-17 while Ajmal PS's gate valve family was built on Revit 2024 -
[row 5b-2275](../fragment-issues/row-5b-2275.md) (a `saveFolder` not there yet failed with *COleException
0x80030002*), [row 5b-2276](../fragment-issues/row-5b-2276.md) (`FILTER_ELEMENTS_BY_ID` refused the unique ids
`REPORT_FAMILY_FORMS` prints) and [row 5b-2277](../fragment-issues/row-5b-2277.md) (`links=6900=6901` refused).
The fixes compile on Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-18), and the binder's new
rule passes in `Heron.BindingNote.TestHost`. **Nothing here has been run in Revit.**

**Where:** Revit 2024, the owner's PC (LOCAL). TE4 to TE6b need the add-in BUILT from this branch and Revit
restarted - the binder is add-in C#. Build the Revit 2024 target on its own before deploying (`dotnet build` for
2024, then `deploy-addin.ps1`): `tools/check-compile.py` builds every release into one folder and the newest wins,
which Revit 2024 refuses. Scratch files only, under `%TEMP%\heron-work\te`: *Heron TE Project.rvt*, a
new project from the metric template with one loadable family in it (a door will do), and *Heron TE Valve.rfa*,
a disk copy of a family with two forms and two pipe connectors of one domain, unlinked. **Never the owner's
families or a working model.**

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**TE1**~~ | In *Heron TE Project*, OPEN_FAMILY_FOR_EDITING the door with `saveFolder` `%TEMP%\heron-work\te\new-open` - a folder NOT there yet | The folder is made, a finding says so, the .rfa is written in it, `opened` true with the door in front **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, *Heron TE Project* (with `--write`), and Revit 2020 the same night on *Project1*. |
| **TE2** | Again, `saveFolder` `Q:\no-such-drive\heron` (a drive the PC has not got); then `familyName` *ZZZNOTAFAMILY* with `saveFolder` `%TEMP%\heron-work\te\never-made` | First: `opened` false, `problem` names the folder as not there and not made, no COleException, no family window left open. Second: refused as no such family, and the folder NOT made |
| ~~**TE3**~~ | EXPORT_FAMILIES, `folder` `%TEMP%\heron-work\te\new-export` (not there yet), `nameContains` the door's name; then `folder` `Q:\no-such-drive\families` | First: folder made, `saved` 1. Second: ONE refusal naming the folder, `saved` 0 - not one "the save failed" per family **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, session 48708, scratch copies, with the Publish switch on. |
| **TE4** | In *Heron TE Valve*, REPORT_FAMILY_FORMS; then FILTER_ELEMENTS_BY_ID with `elementIds` the two forms' unique ids as printed | Both forms found, in the order typed, `named` naming each |
| **TE5** | FILTER_ELEMENTS_BY_ID with one form's unique id and the other's number in one list; then with one form typed both ways | First: both found. Second: refused, naming both as the same element, nothing bound |
| **TE6** | FILTER_ELEMENTS_BY_ID with a unique id of the right shape from ANOTHER model; then the same ids sent to a write without expect_from | First: refused, naming it as naming nothing here. Second: refused as typed ids on a write, naming FILTER_ELEMENTS_BY_ID and expect_from |
| **TE6b** | The route the 12-17 job needed: FILTER_ELEMENTS_BY_ID with one form's unique id, then SET_FAMILY_FORM_VISIBILITY (or any write that takes `elements`) with `expect_from` *"filter-elements-by-id where elementIds=<that unique id>"* | The write acts on that form - the hyphenated id survives the `where` match. If it is refused as left by another run, record the words: that is a new row, not a pass |
| ~~**TE7**~~ | SET_FAMILY_CONNECTOR_ROLES on *Heron TE Valve*, `links` `<id1>=<id2>` (the two connectors' ids, no spaces) | Both connectors read linked to each other, as with `<id1> > <id2>` **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, *Heron TE Valve*. |
| ~~**TE8**~~ | `links` `A = B = C` - two equals signs, no `>` | Refused as not a pair, the refusal showing *"Inlet > Outlet"* and *"6900=6901"*; nothing changed **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, session 48708, scratch copies. |

**Promotion waits on TE1 to TE8:** OPEN_FAMILY_FOR_EDITING version 4 on TE1 and TE2, EXPORT_FAMILIES version 3 on
TE3, the binder's unique-id rule (FILTER_ELEMENTS_BY_ID stays PROVEN at version 2 - its C# did not move) on TE4 to TE6b, SET_FAMILY_CONNECTOR_ROLES version 11 on TE7
and TE8. The owner signs (D-30); nobody else may.

### Results, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

| Row | Result |
|---|---|
| TE1 | **PASS** (run with `--write`) - *Heron TE Project* (scratch copy of rac_basic_sample_project), M_Double-Glass 1: *"The folder ...\te\new-open was not there, so it was made"*, the .rfa written there, `opened` true, in front. **Finding:** run as the card's own EXECUTE without `--write`, the run guard stopped it - *"It ran as a read ... Stopped before it happened: a Save As of 'M_Double-Glass 1.rfa' ... a Publish job"*. And Revit answered *"An internal error has occurred."* while opening; the card read the window back and reported opened. NOT signed - for the owner |
| TE2 | **PASS** - `Q:\no-such-drive\heron`: `opened` false, `problem` *"... is not there and could not be made"*, no exception. *ZZZNOTAFAMILY*: *"No loaded family is called 'ZZZNOTAFAMILY'"*, `never-made` not made |
| TE3 | **PASS** (`validate --allow-publish --write`, Publish on) - `new-export` made, `saved` 1; `Q:\no-such-drive\families`: ONE refusal naming the folder, `saved` 0 |
| TE4 to TE6b | NOT RUN - they need the add-in built from main (HeronBindingNote.cs / RevitFragment.cs changed after 0.5.0.0) and Revit restarted |
| TE7 | **PASS** - *Heron TE Valve* (scratch copy of a union, pipe connectors 11175 / 11176 unlinked), `links` 11175=11176: read back *"PRIMARY, linked to 11176"* / *"secondary, linked to 11175"* |
| TE8 | **PASS** - *"Nothing was changed. "A = B = C" is not a pair ... "Inlet > Outlet" or "6900=6901" ..."* |

EXPORT_FAMILIES (v3) and SET_FAMILY_CONNECTOR_ROLES (v11) set PROVEN, signed Ajmal PS (standing word). OPEN_FAMILY_FOR_EDITING stays DRAFT: its draft is local, for the owner to read with the run-guard finding.

### TE1 on Revit 2020, and signing, 2026-12-19 night - Revit 2020 build 20191106_1200(x64), session 4164, add-in 0.5.0.0

| Row | Result |
|---|---|
| TE1 (2020) | **PASS** (`validate --write`, Publish not asked for) - *Project1*, M_Sprinkler - Pendent - Hosted into `%TEMP%\heron-work\r2020\new-open` (not there before): folder made, .rfa written, `opened` true and in front; Revit's *"An internal error has occurred."* passed on in `findings`. *ZZZNOTAFAMILY*: refused, `never-made` not made |

Row 5b-2297 ANSWERED with no code change: the card's route is the write path. **OPEN_FAMILY_FOR_EDITING signed PROVEN by Ajmal PS** (typed *"Yes, sign it"*): main proof TE1 on Revit 2024, a Revit 2020 entry - PR #2062. TE3 to TE8 belong to other cards and are not touched by this.

