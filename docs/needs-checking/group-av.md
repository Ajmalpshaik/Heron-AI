# Needs checking — Group AV

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-25 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group AV - `apply-color-fill-scheme`: a plan's colour scheme and its Color Fill Legend (2026-09-27)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Revit 2022 or later, on a TEST COPY.** [`APPLY_COLOR_FILL_SCHEME`](../../brain/fragments/apply-color-fill-scheme/fragment.yaml)
(FRG-VIEW-110, DRAFT) sets a plan's colour scheme for one category - using a scheme that already
colours by the named parameter as it stands, or COPYING one and changing only the copy - and places
Revit's Color Fill Legend 10 mm on the sheet right of the crop region, level with its top. The proof
plan is [`tools/jobs/apply-color-fill-scheme-heron-ai-bulding-2026-09-27.yaml`](../../tools/jobs/apply-color-fill-scheme-heron-ai-bulding-2026-09-27.yaml)
and [its cases](../../brain/fragments/apply-color-fill-scheme/tests/cases.yaml).

**What was run, and it is NOT a proof.** On 2026-09-27, at the owner's request through another
session, it was run with `revit_change` and KEPT on his model *heron ai bulding* (Revit 2024, session
46596). No negative was rolled back beside a positive and no fingerprint was taken (D-30):

| View | Category, by | Scheme | Read back |
|---|---|---|---|
| Level 1 - Room Plan Layout | Rooms, Name | **copied** "Department" as "Rooms by Name"; "Department" unchanged | set; 15 rows; 1 legend, 10 mm right of the crop, 0 mm below its top |
| Level 1 - Space Plan Layout | Spaces, Name | existing "Schema 1", used as it stands | set; 15 rows; 1 legend, same place |
| Level 1 - HVAC Zone Plan Layout | HVAC Zones, Name | existing "Schema 1", used as it stands | set; 5 rows; 1 legend, same place |

Before them, Walls on the Room plan was refused and wrote nothing - *"cannot take a colour scheme for
Walls. It takes: Ducts, HVAC Zones, Pipes, Rooms, Spaces"*. After them, the Room plan was run a second
time: it used "Rooms by Name", made no copy and placed no second legend (`legendsInView` 1).

**The code changed after that run, and the change has not been run in Revit.** Two Codex reviews of
[PR #342](https://github.com/Ajmalpshaik/Heron-AI/pull/342) found ten things, all taken: a range scheme
on the parameter now counts as a match, and one the view can take comes first (an area plan takes only
its own area scheme's); the view is asked before a scheme is copied; any failure after a write throws,
so a copy, a scheme set with no legend, or a copy holding only some of its rows is rolled back instead
of kept; numeric rows are written in the project's units; a category with nothing placed yet can still
be coloured by a built-in parameter; rows Heron fills itself come from what the view shows, not what sits
on its level; and `summary` is accounting, so the negative leg can read as empty. The path the three plans took - use or copy, set, place the legend - is the same
code, but the proof (AV1) is what shows it.

**The colours are Revit's own.** Every row came back pale - 250,230,230 for the first, stepping
through near-white tints - which is what Revit assigned; nothing here chose them. On a sheet some
neighbours are hard to tell apart (Office 09 237,230,250 against Office 12 243,230,250).

| # | Check | Expected |
|---|---|---|
| ~~**AV1**~~ | Run the job file on a test copy: `python tools/batch-prove.py tools/jobs/apply-color-fill-scheme-heron-ai-bulding-2026-09-27.yaml` | Positive: `schemeApplied` true, "Schema 1" used as it stands, `legendsInView` 1. Negative (Walls): refused, listing what the view takes, nothing written. The run record is the proof draft **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `apply-color-fill-scheme` is PROVEN at version 2 and has not moved (proof 2026-10-23, N23 Snowdon HVAC 2024, Revit 2024, signed): positive on Spaces, negative `Walls` refused. It is the card's D-30 pair on another model than the job file's. |
| **AV2** | **The second route.** On the three plans above, Properties > Color Scheme | Rooms reads "Rooms by Name", Spaces and HVAC Zones read "Schema 1"; Edit Color Scheme shows the same rows and colours the reply listed. **FAIL** - "<none>" - means the read-back inside the fragment read something the view does not hold |
| **AV3** | **Where the legend lands, by eye.** Open each plan's sheet (M-101 to M-103) | One Color Fill Legend beside each plan, its top level with the top of the crop region, about 10 mm to its right. **FAIL** - the legend's top-left corner is not at that point - means `ColorFillLegend.Origin` is not the top-left, and `legendAtMm` measures from the wrong corner |
| **AV4** | **The COPY branch, proved.** On a test copy with no "Rooms by Name", run it on a plan with Rooms, Name | "Department" (or the first Rooms scheme) is copied as "Rooms by Name" and is itself unchanged - its rows and colour-by are what they were. The copy's rows fill by themselves; if they come back empty the fragment fills them and says so |
| **AV5** | **Revit 2022 - the oldest release it claims.** The job file on a 2022 test copy | The same answers. It declares 2022 to 2027 because the API does not exist before 2022 |
| **AV6** | **Ducts - Revit's Analyze > Duct Legend, never run (added 2026-11-02).** The modeller's words *"colour the ducts by system in this plan and add a legend"* and *"add a duct colour fill legend"* reach this card by identity since that day, and every run above coloured Rooms, Spaces or HVAC Zones. On a TEST COPY of Snowdon Towers Sample HVAC (Revit 2024), rolled back: `python mcp/client/heron_bridge_client.py validate apply-color-fill-scheme --write --set "view=FloorPlan: L2" --set category=Ducts --set "parameterName=System Type"`, then the same with `category=Walls` as the negative | Positive: `schemeApplied` true, the scheme named in `schemeName` - one already colouring Ducts by System Type, used as it stands, or a copy called "Ducts by System Type" with the source unchanged - `entries` one row per duct system type in L2, `legendsInView` 1. If the model holds no Ducts scheme: refused, *"this model holds no colour scheme for Ducts to copy"*, nothing written - record that too, it is what a modeller on that model meets. Negative: refused, naming what L2 takes. **FAIL** - a Rooms or Spaces scheme the view had is reported replaced: Ducts are not one of the four spatial categories |
| **AV7** | **Pipes, and a legend at a point.** The words *"colour the pipes by flow and place a pipe legend here"* reached `AUTO_SIZE_PIPE`, a write that resizes pipes, before 2026-11-02 ([row 5b-1390](../fragment-issues/section-5b-rows-1376-1400.md), FIXED). Same test copy, rolled back: `--set category=Pipes --set parameterName=Flow --set legend=<x,y in mm of a point inside L2's crop>`; the by-eye half only on a run the modeller keeps on a scratch copy (`try-once`) | `schemeApplied` true; `legendAtMm` names the model point given; on a kept run the legend sits there by eye and Properties > Color Scheme > Pipes names the scheme the reply named. Flow is a number, so the rows are ranges or values in the project's units - record which Revit made. **FAIL** - the legend lands 304.8 times off: the millimetre point was not divided by 304.8 |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `APPLY_COLOR_FILL_SCHEME` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-23, on N23 Snowdon HVAC 2024, Revit 2024, session 83588. So where this page calls a card named here DRAFT, or
says nothing has run in Revit, that was true when it was written and is out of date as a statement about the card.
Whether AV1 to AV7 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit (J10, issue #987). Nothing here was run.* `apply-color-fill-scheme` is PROVEN at version 2 on Revit 2024, so `batch-prove` answers ALREADY except with `--release`.

| Row | Do / type | Pass | Fail |
|---|---|---|---|
| AV2 | By eye, nothing typed. *heron ai bulding*, the three Level 1 plans (Room, Space, HVAC Zone Plan Layout): Properties > Color Scheme, then Edit Color Scheme | Rooms reads *Rooms by Name*, Spaces and HVAC Zones *Schema 1*; rows and colours as the reply listed | *<none>* |
| AV3 | By eye. Sheets M-101 to M-103 | One Color Fill Legend beside each plan, top level with the crop's top, about 10 mm right | Legend's top-left not at that point |
| AV4 | A **test copy** with no *Rooms by Name*, Ask to Keep ON, a plan with Rooms: *"colour the rooms in this plan by Name and add a legend"* - look, then Discard | *Department* (or the first Rooms scheme) copied as *Rooms by Name*, the source's rows unchanged; the copy's rows filled | The source scheme changed |
| AV5 | Revit **2022**, a test copy: `python tools/batch-prove.py tools/jobs/j10-av-snowdon-hvac-revit2022-2026-12-09.yaml --release 2022 --dry-run`, then without `--dry-run` with `--session <pid>` | `PASS` - the same answers as the 2024 proof | Any other verdict - read it in the fragment-proving skill |
| AV6 | Revit 2024, a TEST COPY of Snowdon Towers Sample HVAC, rolled back: `python mcp/client/heron_bridge_client.py validate --write --set "view=FloorPlan: L2" --set category=Ducts --set "parameterName=System Type" --negative-set "view=FloorPlan: L2" --negative-set category=Walls --negative-set "parameterName=System Type" apply-color-fill-scheme` | `schemeApplied` true, `schemeName` named, one row per duct system type, `legendsInView` 1 - or refused *"this model holds no colour scheme for Ducts to copy"* (record that). Walls refused | A Rooms or Spaces scheme reported replaced |
| AV7 | The same copy: as AV6 with `--set category=Pipes --set parameterName=Flow --set "legend=<x,y mm of a point inside L2's crop>"` (Walls negative as AV6) | `schemeApplied` true; `legendAtMm` names that point; **write down** whether rows are ranges or values | Legend 304.8 times off |

AV5's job file has one OWNER line: confirm the 2022 copy has floor plan *L2* with Spaces, or type that copy's own plan.
