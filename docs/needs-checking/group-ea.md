# Needs checking — Group EA

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-14 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group EA - the saved View/Sheet Sets read back: `LIST_SHEET_SETS`, every set's sheets and views, and the empty ones (2026-10-14)

**Tracked as GitHub issue [#988](https://github.com/Ajmalpshaik/Heron-AI/issues/988) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked by Ajmal PS on 2026-10-14 - *"how many sets are there"* - on his Revit 2020 job model
4355-BHVD-3D-21S10-BL001A, where Heron had nothing that read a saved set. [Row 5b-465](../fragment-issues/section-5b-rows-451-475.md)
has the measurements.

**What changed.** New: [`LIST_SHEET_SETS`](../../brain/fragments/list-sheet-sets/fragment.yaml) (FRG-SHT-032,
READ, DRAFT). It needs only the document and leaves `sheetSets` - every saved set as one string: its name,
how many sheets and views it holds, every sheet as "number - name" and every view as "name (view type)",
and an empty set marked EMPTY - with `setCount`, `emptySets` and `findings`. The print dialog's in-session
set is not saved in the model and is not counted. `LIST_SHEETS` and `MANAGE_SHEET_SETS` are untouched
below their routing tables, so both stay PROVEN.

**2026-10-17: both sheet-set cards are version 2** ([Group FA](group-fa.md), [row 5b-545](../fragment-issues/section-5b-rows-526-550.md)).
`MANAGE_SHEET_SETS` is DRAFT again - it adds sheets to and takes them out of an existing set, and puts the
print range back. This card now also flags two sets holding the same sheets and views, in a new `sameSets`.
EA1 below proved version 1 and was signed; version 2 makes that proof stale, so the card is DRAFT again on
Ajmal PS's choice that day, and [FA5](group-fa.md) is its re-proof.

**Declared 2020 to 2027 and compiles on all eight** (`tools/check-fragments-compile.py`). Nothing has been
run in Revit through this card. A scratch read with the same collector and member walk answered on the
owner's Revit 2020 that day - six sets, one empty - and that is the observation that asked for the card,
not its proof.

| # | Run | Look for |
|---|---|---|
| ~~**EA1**~~ | Revit 2020, BL001A and a new empty project "Heron Sheet Sets Empty" open together (make the second first - the job says how): `python tools/batch-prove.py tools/jobs/list-sheet-sets-bl001a-2026-10-14.yaml`, then read [`brain/proof-drafts/list-sheet-sets.yaml`](../../brain/proof-drafts/README.md) and `python brain/heron_validate.py accept list-sheet-sets --by "Ajmal PS"` and set `heron-status: PROVEN` | **Count BL001A's sets in File - Print - Settings first - the number moves:** six on 2026-10-14 by a scratch read, and a seventh made there with `MANAGE_SHEET_SETS` the same day. positive: `setCount` equal to that count, every set in name order with its sheets and views named, each empty set marked EMPTY and named in `emptySets`; negative: `setCount 0`, nothing in `sheetSets`, the finding that no set is saved. Then in the same dialog: every set's ticked sheets and views are the ones named **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Group EA's own result: *EA1 run on Revit 2020 (session 51568): PASS* on 2026-10-17, signed by Ajmal PS the same day; `list-sheet-sets` is PROVEN at version 2 (proof 2026-10-18, Project1, Revit 2020) and has not moved since. |
| ~~**EA2**~~ | Revit 2024 or later: EA1's positive on any model with a saved set — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | the same answer on a release where `ElementId` is 64-bit and a set has an order of its… |
| **EA3** | A set that holds sheets AND views, made in the Print dialog on a scratch copy | one row with both counts; every sheet counted once, as a sheet, never again as a view **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** `list-sheet-sets` is PROVEN at version 2 (2026-10-18, Project1, Revit 2020), but that proof's positive read one set of sheets only (`sheetsOnly 1`, `mixed 0`) and EA1's run read sets of views only: a set holding sheets AND views was never read. Run this item. |

**2026-10-17 - EA1 run on Revit 2020 (session 51568): `PASS`. Ajmal PS's signature is owed.** Not on BL001A:
Ajmal PS chose the scratch "Project1" he had open - a new project from Revit 2020's mechanical template, never
saved - and saved the set there himself in File - Print - Print... - Selected views/sheets - Select...: "HERON
PROOF SET", four elevation views; a second set, "Set 1", holding the same four views, was saved in the same visit.
[`tools/jobs/list-sheet-sets-project1-2026-10-17.yaml`](../../tools/jobs/list-sheet-sets-project1-2026-10-17.yaml):
positive on Project1 `setCount 2`, both sets in name order, each *"0 sheets, 4 views"* with every view as *"name
(Elevation)"*; negative on "EQ-2020 rme_advanced_sample_project" (another chat's scratch copy of the Revit 2020 MEP
sample, idle in the same Revit) `setCount 0` and *"No View/Sheet Set is saved"*. By eye in the same dialog Ajmal
PS read exactly those two names - the draft's second route. **Not covered:** a sheet in a set (Project1 has none),
an EMPTY set, and BL001A's own seven. **If [PR #574](https://github.com/Ajmalpshaik/Heron-AI/pull/574) merges, this
proof goes stale** - it changes this card's code; Project1's two sets hold the same four views, the case its
`sameSets` flags. Signing, from the checkout that holds the draft:
`python brain/heron_validate.py accept list-sheet-sets --by "Ajmal PS"`, then `heron-status: PROVEN` on his word.
**Signed by Ajmal PS and PROVEN the same day** (fingerprint `ead2d4ff5f4b7360`). EA2 and EA3 stay owed.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `LIST_SHEET_SETS` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-18, on PHASES RAN AGAINST DIFFERENT DOCUMENTS: Project1, Family1 - active was Project1, Revit 2020, session 2648.
`MANAGE_SHEET_SETS` reads PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS, 2026-11-02, on
P1102 MEP (21,446 elements), Revit 2020, session 59096. So where this page calls a card named here DRAFT, or says
nothing has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether
EA1 to EA3 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **NOT RUN, nothing passed.** `list-sheet-sets` is
PROVEN at version 2 on Revit 2020. The set holding sheets AND views is Group FA's *HERON FA SET* (A101, A102
and the Level 1 floor plan), so EA3 is read on FA's scratch project. `HERON_CLIENT_ID=heron-pc` and
`--session <pid>` on every command line.

- **EA3 on Revit 2024 - a job,** with FA5 in the same file. First make the two scratch projects its header
  names (*Heron Sheet Sets FA 2024*, *Heron Sheet Sets Empty 2024*), run Group FA's remove file first, then
  `python tools/batch-prove.py tools/jobs/j9-fa-sheet-sets-add-and-read-revit2024-2026-12-09.yaml --release 2024 --session <pid> --replace`
  ([the file](../../tools/jobs/j9-fa-sheet-sets-add-and-read-revit2024-2026-12-09.yaml)).
  PASS: `list-sheet-sets` reads *HERON FA SET* as 2 sheets and 1 view - A101 and A102 named once, as sheets,
  never again as views; the plan named as a view. FAIL: a sheet counted twice, or the plan missing.
- **EA3 on Revit 2020** (the card's own release - a job says ALREADY there), on Group FA's *Heron Sheet
  Sets FA* with *Heron Sheet Sets Empty* open beside it:
  `python mcp/client/heron_bridge_client.py validate --in "Heron Sheet Sets FA" --negative-in "Heron Sheet Sets Empty" --out brain/proof-drafts/runs/list-sheet-sets-ea3-2020.json list-sheet-sets`.
  PASS and FAIL as above; then File - Print - Select... *HERON FA SET*: the same two sheets and one plan ticked.
