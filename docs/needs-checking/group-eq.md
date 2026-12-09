# Needs checking — Group EQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group EQ - "2020 → latest" backed by evidence: the add-in loaded on every release, and a core set proved on each (2026-10-17)

**Tracked as GitHub issue [#973](https://github.com/Ajmalpshaik/Heron-AI/issues/973) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Heron claims every release from 2020 to 2027. The evidence is much narrower, and it is derived, not typed:

```bash
# which release each PROVEN fragment's proof names (the release is prose inside proof.model - heron_matrix.py says why)
# The model: value alone, its wrapped lines included - as heron_matrix.proof_release reads it (row 5b-1136)
for f in $(grep -l '^heron-status: PROVEN' brain/fragments/*/fragment.yaml); do
  awk '/^proof:/{p=1;next} p&&/^[^ #]/{p=0} p&&/^  model:/{m=1} p&&/^  [a-z_]+:/&&!/^  model:/{m=0} p&&m' "$f" | grep -o 'Revit 20[0-9][0-9]' | sort -u | tr '\n' ' '; echo
done | sort | uniq -c
# PROVEN fragments with no second route
grep -l '^heron-status: PROVEN' brain/fragments/*/fragment.yaml | xargs grep -l 'second_route: NOT ESTABLISHED' | wc -l
```

Run on 2026-10-17 this named **2024 and 2020 only, one proof on 2022, and none on 2021, 2023, 2025, 2026 or
2027**. *Corrected 2026-11-19 ([FRAGMENT-ISSUES row 5b-1136](../fragment-issues/section-5b-rows-1126-1150.md)):
the "one proof on 2022" was the command's, not a proof's. It read the whole `proof:` block, and
`create-floor`'s finding text says "Revit 2022" while its proof's model is Revit 2024. Read off the `model:`
value alone, as the command above now reads it, the 2026-10-17 reading was 2020 and 2024 only.* The add-in has been **loaded** in a real Revit on 2020, 2024 and 2027 only
([row A12](../needs-checking-archive/README.md), build `48ae1dc`, 2026-09-19).

**Prepared in a cloud container on 2026-10-17, with no Revit. Nothing in this group has been run.**

**Run on the owner's laptop the same afternoon**, by a local session, with the add-in built from `76006767`
(main at the time) for every release installed there - 2020, 2024, 2026 and 2027, read from
`C:\Program Files\Autodesk\Revit *` with a `RevitAPI.dll` in each. **EQ6 passed on all three releases. EQ5 loaded
and then failed at the first tool - [row 5b-575](../fragment-issues/section-5b-rows-551-575.md).** EQ1 to EQ4
were not run: those releases are not installed on any PC this session could reach. EQ7 was still waiting on Q-66 when this ran; [D-131](../decisions/D-131.md) answered it later the same day - see its row. EQ8's
results are in its row. The two commands above, run again at `76006767`: still no PROVEN fragment's proof names
2021, 2023, 2025, 2026 or 2027 - a load record is not a proof, and this afternoon added none. **Whoever runs a row next: read `%LOCALAPPDATA%\Heron\logs\addin-<date>.log` before
pressing the Heron button** - it is a toggle, and on 2024 and 2027 a press at the PC and this session's press
landed together and cancelled each other; the log names every press.

### Two things stopped the proving half as first written - both are answered

1. **Heron had no place to put a proof on a second release.** `batch-prove` refused a PROVEN fragment as
   `ALREADY`, `accept` refused one whose proof still matched its code, and a fragment's `proof:` holds one
   record. [Q-66](../open-questions/tier-2.md) was answered on 2026-10-17 and built the same day as
   [D-131](../decisions/D-131.md): each further release is one entry of `proof.releases`, run by
   `batch-prove --release` and signed by `accept --release`, and a second route on a PROVEN fragment is
   written by `accept --second-route`. **Built in a cloud container and tested there
   (`tests/test_release_proofs.py`); no run of it has been made in Revit.**
2. **`plan` printed the first LETTER of some second routes** - "A" for `select-by-parameter-value`, "R" for
   `set-sheet-title-block` - for every case file that writes the route as one sentence. Fixed the same day,
   [row 5b-511](../fragment-issues/section-5b-rows-501-525.md). EQ8 reads that output.

### The core set - PROVEN fragments, for EQ7

Chosen by how often a fragment is used (how often its name appears in `tools/jobs/*.yaml`, as a fragment
or as a setup step) and by which release-boundary API it touches. The risk column comes from greps over
each fragment's `impl/`: units `UnitUtils|ForgeTypeId|UnitTypeId|DisplayUnitType` (2021), specs
`SpecTypeId|ParameterType|GetDataType|GroupTypeId|BuiltInParameterGroup` (2022), ElementId
`IntegerValue|new ElementId(` (2024), dimension subclasses `LinearDimension|AngularDimension|SpotDimension|NewDimension` (2025),
release branches `#if REVIT20xx`, and reflection `GetMethod(|GetProperty(` (a member looked up by name, so
a rename shows only at run time). **No PUBLISH or ADMIN fragment is in it** - `batch-prove` never sends one. `add-family-parameters` is ADMIN, so it is not in the set: it is run by name with the Admin switch on.
`set-selection` and `describe-elements` are left out because their proofs are by tracking
([D-53](../DECISIONS.md)); `set-selection` is still run on every release, as the setup step of most jobs.

| Area | Fragment | Risk | Why it is in the set |
|---|---|---|---|
| read | `filter-elements-by-category` | READ | the most-used read |
| read | `select-by-parameter-value` | READ | much used; proved on 2020 only |
| read | `read-element-parameters` | READ | much used; the setup step of many jobs |
| read | `group-and-count` | READ | much used; ElementId |
| modify | `edit-text-values` | MODIFY | much used; ElementId (replaced `rename-elements`, merged 2026-11-01) |
| modify | `change-element-type` | MODIFY | much used |
| modify | `set-parameter-values-by-id` | MODIFY | specs (2022), reflection |
| modify | `create-wall` | MODIFY | much used |
| modify | `create-floor` | MODIFY | specs (2022), reflection |
| views | `find-views` | READ | much used |
| views | `hide-elements` | MODIFY | much used |
| views | `isolate-elements` | EXECUTE | much used |
| views | `set-view-crop` | MODIFY | much used |
| views | `create-view-filter` | MODIFY | specs (2022), reflection |
| views | `apply-view-filter` | MODIFY | `#if REVIT2020`, ElementId, reflection |
| views | `create-section-view` | MODIFY | units (2021) |
| sheets | `find-sheets` | READ | much used (replaced `list-sheets`, merged 2026-11-01) |
| sheets | `place-view-on-sheet` | MODIFY | much used (replaced `place-views-on-sheet`, merged 2026-11-01) |
| sheets | `set-sheet-title-block` | MODIFY | much used |
| schedules | `create-schedule` | MODIFY | the schedule write |
| schedules | `read-schedule-contents` | READ | the schedule read |
| schedules | `report-schedule-definition` | READ | ElementId |
| MEP | `measure-run-quantities` | READ | much used |
| MEP | `measure-mep-velocity` | READ | units (2021) |
| MEP | `check-fixture-connectivity` | READ | much used |
| annotation | `create-dimension` | MODIFY | dimension subclasses (2025) |
| annotation | `tag-elements-in-view` | MODIFY | `#if REVIT2020` and `REVIT2021`, ElementId |
| families | `set-family-type-values` | MODIFY | units, specs, ElementId, reflection |
| families | `label-family-dimension` | MODIFY | units, specs, dimension subclasses |

### The rows

**A SCRATCH COPY, never a working model.** One named test model per release - the same project saved down or
upgraded into each, so every release answers the same question - with a family open in the Family Editor for
the three family rows. Write the model's name, its element count and the session number into every result.

| # | Run | Look for |
|---|---|---|
| **EQ1** | **NOT RUN 2026-10-17 - Revit 2021 is not installed on the owner's laptop**, the one PC with Revit the session could reach. Needs a PC that has it. **Revit 2021.** Install Heron for it with `HeronInstaller.exe` ([D-96](../DECISIONS.md)), or `tools/deploy-addin.ps1 -RevitVersion 2021` for a development build. Start Revit, open the test copy, connect the bridge, and in a chat ask `revit_health` | **Loaded:** the journal has `API_SUCCESS { Starting External Application: Heron AI` and no *"cannot run the external application"*. **Ribbon:** the **Heron** tab - write down every panel and button you see. **Bridge:** it connects, and the add-in log says `Heron loaded. Revit 2021`. **`revit_health`** answers and names 2021. A FAIL at any step is the finding: it proves the 2021 claim wrong today |
| **EQ2** | **NOT RUN 2026-10-17 - Revit 2022 is not installed on the owner's laptop.** EQ1 on **Revit 2022** | The same, naming 2022 |
| **EQ3** | **NOT RUN 2026-10-17 - Revit 2023 is not installed on the owner's laptop.** EQ1 on **Revit 2023** | The same, naming 2023 |
| **EQ4** | **NOT RUN 2026-10-17 - Revit 2025 is not installed on the owner's laptop.** When it is run, also run one PROVEN fragment (`find-sheets` needs no input): 2025 is a .NET release, so [row 5b-575](../fragment-issues/section-5b-rows-551-575.md) can stop every fragment there while the load itself passes. EQ1 on **Revit 2025** - the first .NET 8 release | The same, naming 2025. The deployed assembly reads `.NETCoreApp,Version=v8.0` **Proof read 2026-12-03 (R2, a cloud session, no Revit) - RE-RUN ON THE MERGED CARD. list-sheets (DEPRECATED) was merged into find-sheets on 2026-11-01; the probe for a PROVEN fragment on Revit 2025 is any PROVEN card, find-sheets for one. NOT RUN, Revit 2025 is not on the laptop.** |
| **EQ5** | **RUN 2026-10-17 - THE ADD-IN LOADS, THEN NO FRAGMENT CAN RUN: FAIL, [row 5b-575](../fragment-issues/section-5b-rows-551-575.md).** Revit 2026.5, PID 30812, the first time Revit 2026 was started on the laptop; scratch copy "EQ-2026 Snowdon Towers Sample HVAC" (9,800 elements, copied from `Revit 2026\Samples`). **Loaded:** journal.0001 line 1467 `API_SUCCESS { Starting External Application: Heron AI, ... Assembly Version: 0.1.0.0 }`, and no *"cannot run the external application"*; Revit asked its unsigned add-in question twice at start-up (`TaskDialog_Security_Unsigned_File_Loading`, lines 252 and 262) and somebody at the PC answered it - the journal records neither the add-in nor the button. **Ribbon:** the Heron tab, one panel **AI Bridge**: **Heron** (a split button - **Bridge Status** in its list), **Changes ON**, **Admin ON**, **Publish ON** (the owner's three switches were all on), **Companion** (a split button - **Turn Companion off** in its list); read through UI Automation, and the journal's seven `Added pushbutton` lines 1460-1466 name the same seven. **Bridge:** `Heron loaded. Revit 2026, add-in 0.1.0.0, pid 30812.`, then `Bridge listening on heron.2026.30812` and `Connected from the ribbon` at 13:54:10. **`revit_health`:** *"Revit 2026, session 30812 - (free)"*; `ping`: add-in 0.1.0.0, protocol 2. **Then:** the start-up warm-up failed (*"Method 'CommonGetSemanticModel' ... does not have an implementation"*), and `list-sheets` (PROVEN) and `list-levels` came back `operation_failed` with the same sentence - another add-in's newer C# compiler had loaded first. **5b-575 was repaired in code the same day ([Group GW](group-gw.md), not yet run in Revit): run this row again with AJ Tools still installed.** Seen as well: Revit 2026.5 runs on .NET 10 on this PC (every `*.runtimeconfig.json` in its folder says `net10.0`) - Heron's `net8.0-windows` build loaded on it. EQ1 on **Revit 2026** - manifest isolation | The same, naming 2026 |
| ~~**EQ6**~~ | RUN, PASS 2026-10-17 ON ALL THREE, with today's build — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The same on all three. |
| **EQ7** | **NOT RUN - left on the owner's word for a separate fragment-testing session.** When this session checked main at `76006767` on 2026-10-17 there was no `--release`; [D-131](../decisions/D-131.md) built it later the same day (#582), so nothing blocks it now. Two things moved under the core set that day: `read-element-parameters` went to DRAFT at version 3 ([row 5b-520](../fragment-issues/section-5b-rows-501-525.md)); it is PROVEN again (version 8, read 2026-12-09) - and on Revit 2026 no fragment ran because of [row 5b-575](../fragment-issues/section-5b-rows-551-575.md) - repaired in code the same day ([Group GW](group-gw.md)), not yet run in Revit - so prove 2026 only after GW passes there. The core set above on every release that passed EQ1 to EQ6 ([D-131](../decisions/D-131.md)). One job file for the set, in `tools/jobs/`, each job with its `negative-set:` or `negative-in:` arranged on THAT release's model; then, per release, in that Revit: `python tools/batch-prove.py tools/jobs/<file>.yaml --release <year> --dry-run`, then the same without `--dry-run` and with `--session <pid>`, then `python brain/heron_validate.py review <fragment>@<year>` and `accept <fragment> --release <year> --by "Your Name"` for each PASS. `python brain/heron_matrix.py --fragments` then shows `P` on that release | **Per fragment, per release:** PASS / FAIL / NOT RUN (say why) / NEEDS REAL REVIT, never merged. The dry run names the fragments already proved on that release as `ALREADY` - they need nothing. **`WRONG RELEASE` means the batch ran on another Revit**: nothing it found counts, pin `--session` and run it again. **A FAIL gets a 5b row the same day**, with what was passed and what came back - the proof is never edited to pass |
| **EQ8** | **NOT RUN 2026-10-17 - prepared, and left on the owner's word for a separate fragment-testing session**; the arrangement for each of the twelve is in the table below this one. Why none was run that afternoon: (1) every route is a person's - a schedule made in Revit, the Project Browser, the Properties palette, a section - and the only free Revit that can run fragments (2027; 2026 cannot, [row 5b-575](../fragment-issues/section-5b-rows-551-575.md)) would have taken over the screen the owner was working at in Revit 2020 all afternoon; (2) six of the twelve are write-path routes whose change must be KEPT to be looked at, and since D-126 a kept change waits on the modeller's own Keep or Discard box, which a session does not press; (3) `read-element-parameters` was DRAFT then ([row 5b-520](../fragment-issues/section-5b-rows-501-525.md)); it is PROVEN again (version 8), so its route belongs here. `plan` printed every route whole (row 5b-511's fix holds). **Second routes**, for the most-used PROVEN fragments that have none: `filter-elements-by-category`, `select-by-parameter-value`, `read-element-parameters`, `group-and-count`, `edit-text-values`, `create-wall`, `find-views`, `hide-elements`, `set-view-crop`, `set-sheet-title-block`, `place-view-on-sheet`, `measure-run-quantities`. `python brain/heron_validate.py plan` prints each one's declared route - mostly a person's, in Revit: a schedule count, the Project Browser, the Properties palette | The route's answer **equals** the fragment's on the same model and selection, written into `proof.second_route` with the date, the model and both numbers - **by `accept --second-route`, never by hand** ([D-131](../decisions/D-131.md)): `validate --cross count_elements --out brain/proof-drafts/runs/<fragment>@second-route.json ...`, then `heron_validate.py draft <fragment> --second-route --from` that record, then `accept <fragment> --second-route --by "Your Name"`. **A person's route has no recorded run**, so it cannot be written there and `second_route` stays NOT ESTABLISHED: record what Revit showed, both numbers, on this row instead. A route whose answer differs is a finding, not a pass |

### EQ8 - the twelve routes, arranged for one sitting (2026-10-17)

**One scratch model for all twelve:** a copy of the release's own `Samples\Snowdon Towers Sample HVAC.rvt` -
the model several of these proofs were run on (`Snowdon-scratch`). The session left one at
`%TEMP%\heron-work\eq-loads\r2024\` (9,694 elements) and one at `...\r2027\` (9,813). **Not on Revit 2026**
until [row 5b-575](../fragment-issues/section-5b-rows-551-575.md)'s repair has passed in Revit ([Group GW](group-gw.md)). For each: run the fragment, then the
route, on the same model and the same selection, and write both numbers here with the date. **A route whose
number differs is a finding, not a pass.** A write runs through `revit_change` and is kept only when the person
at Revit presses **Keep** (D-126); the route is looked at after that, and one Ctrl+Z takes the change back.

| Fragment | Risk | The fragment's run | The route, by hand in Revit |
|---|---|---|---|
| `filter-elements-by-category` | READ | `category=Ducts`, no level - the whole model | View > Schedules > Schedule/Quantities > Ducts, the **Count** field, Grand totals on: Revit's count equals `elements`. For a level case, a plan of that level filtered by eye |
| `select-by-parameter-value` | READ | `categories=Ducts`, `parameterName=System Type`, `matchMode=contains`, `matchText=` a word the model's system types hold, such as `Supply` | A Ducts schedule with System Type as a field and a **Contains** filter on the same text, counted |
| `read-element-parameters` | READ | - | PROVEN again (version 8): its route belongs here now - a schedule or the Properties palette on the same selection, both numbers written down |
| `group-and-count` | READ | `select-by-category-name` (Ducts in one small plan - the proofs used 22 from `FloorPlan: M1`) -> `set-selection` -> `read-element-parameters parameterName=System Type`, then `group-and-count` with `--keep-chain` | The same ducts in a schedule **grouped by System Type**, itemize off, with Count: each group's count equals its `groups` entry |
| `measure-run-quantities` | READ | the same small set of ducts selected, `measure=length`, then `measure=area` | A Ducts schedule filtered to the same ducts with **Length** and **Area**, totals on: both totals equal the fragment's |
| `find-views` | READ | `viewType=FloorPlan`, `nameContains=L` | The Project Browser, by eye: floor plans whose name holds "L", templates not counted, equal `elements` |
| `edit-text-values` | MODIFY | `find-views` for the set, then `field=Name`, `mode=replace`, `text` / `replacement` on a few view names | A View List schedule showing Name, before and after the kept rename |
| `create-wall` | MODIFY | two points on a level, a wall type the model has | Architecture > Wall between the same two points by hand, and the two compared in a section |
| `hide-elements` | MODIFY | a view and a selection, `permanent=true` and `false` | Close and reopen the model - the temporary hide is gone, the permanent one is not - and the view's Visibility/Graphics read by hand |
| `set-view-crop` | MODIFY | a view on a sheet, `marginMm` | Look at the sheet, not the view: the crop is what the drawing shows |
| `set-sheet-title-block` | MODIFY | `symbol` = another title block type the model has | Select the title block on one sheet and change its Type in Properties (the same-family swap); on another, delete it and drag one in (the replace). Both counts compared |
| `place-view-on-sheet` | MODIFY | `sheetId` (the sheet's number) of an empty sheet, after `find-unplaced-views` | Open the sheet and count the viewports by eye - equal to `placed`, each in a different place |

## Ready to run (2026-12-09)

Written in a cloud session with no Revit - nothing here has run.

- **EQ1, EQ2, EQ3, EQ4** - Revit 2021, 2022, 2023 and 2025 are not on the owner's laptop. NOT RUN until a PC has them; each row's own steps stand (install, journal line, Heron tab, `revit_health`). EQ4 also runs one PROVEN card on 2025: `python mcp/client/heron_bridge_client.py fragment --session <pid> --set numberOrNameContains=<a word in one sheet's name> find-sheets` (find-sheets replaces list-sheets). **PASS:** it answers; **FAIL:** `operation_failed`.
- **EQ5** - Revit 2026 with AJ Tools still installed: run Group GW's GW1 to GW3 (its block below that group). EQ5 passes when GW1 and GW2 pass.
- **EQ7** - the core set on another release, two job files, Revit 2027 first (2026 only after GW passes):
  - part A, runnable as written: `python tools/batch-prove.py tools/jobs/j5-eq7-core-snowdon-arch-revit2027-2026-12-09.yaml --release 2027 --dry-run`, then the same with `--session <pid>` and no `--dry-run`;
  - part B, after the owner fills every `FILL IN` (each has an `# OWNER:` line): `python tools/batch-prove.py tools/jobs/j5-eq7-core-fill-in-revit2027-2026-12-09.yaml --release 2027 --dry-run`, then the real run.
  Then per PASS: `python brain/heron_validate.py review <fragment>@2027` and the owner's `accept <fragment> --release 2027 --by "Ajmal PS"`. **PASS** per card, never merged; `WRONG RELEASE` means re-pin `--session`; a FAIL gets a 5b row the same day. `add-family-parameters` is ADMIN now - by name with the Admin switch on, not in either file.
- **EQ8 (owner's eyes)** - the route table above, one Snowdon HVAC scratch copy per release. For each READ card: run the fragment, then the route by hand, write both numbers here. For each write card the change is kept through the chat's Keep box, looked at, then one Ctrl+Z. `read-element-parameters` is PROVEN again (version 8) - its route belongs here now. **PASS:** both numbers equal. **FAIL:** they differ - a finding.
