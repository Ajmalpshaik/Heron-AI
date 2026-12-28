# Needs checking — Group SN

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-03 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group SN - issue #935's four open rows: which round or hooked tie Revit takes, and which material read throws - NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** a cloud session (G4, 2026-12-03, no Revit) read the code behind the four rows of issue
[#935](https://github.com/Ajmalpshaik/Heron-AI/issues/935) still open - [row 5b-1644](../fragment-issues/row-5b-1644.md),
[row 5b-1329](../fragment-issues/section-5b-rows-1326-1350.md), [row 5b-1749](../fragment-issues/row-5b-1749.md) and
[row 5b-1404](../fragment-issues/section-5b-rows-1401-1425.md) - and found no cause the code alone shows, so **no C#
changed**. What the code does show, for the run to settle:

- **The rebar rows may be one defect.** Both name column **122477 *"450mm"***, and row 5b-1329 says that column is an
  `M_Concrete-Round-Column: 450mm` in a copy of Revit 2020's `rst_advanced_sample_project.rvt`; row 5b-1644's
  *P1102 STR* says it did not read the shape. A round column gets a hoop of **two half-circle `Arc`s** as one
  stirrup/tie set (`brain/fragments/place-column-rebar/impl/any/fragment.cs`, the `if (round)` branch); a
  rectangle gets four `Line`s. The hook side is worked out the same way for both, and **`PLACE_BEAM_REBAR`
  (PROVEN, Revit 2020, *Structure Night Test*, 2026-10-22) places a four-line closed stirrup WITH a stirrup/tie hook
  by the same formula** - so a hooked closed loop of lines is taken on 2020, and what is not known is the round
  hoop. Whether Revit's own tools make a round tie as a closed circle at all, and with which shape, is what SN1
  and SN2 read.
- **The material rows throw in a read only `withAllTabs` makes** - `withAllTabs=false` answered on the same models.
  `withAllTabs` turns on two reads `withAssets` and `withTextures` each make alone: the physical and thermal
  `PropertySetElement` parameters (`withAssets`), and the appearance asset (`withTextures` reads it slot by slot).
  It also reads the Identity and Graphics fields and the Generic diffuse colour, which nothing else reads. SN3 and
  SN4 run each read alone, so the one that throws is named by which leg throws.

**The models are scratch copies, never a working model**, each run rolled back (no `--apply`). Bring the checkout
up to `main` first. A result goes in the results table below and on the row it answers.

| Row | What to check | Pass when |
|---|---|---|
| **SN1** | *Rows 5b-1644 and 5b-1329 on Revit 2020 - is the hooked tie refused only in a round column?* On *P1102 STR* (`%TEMP%\heron-work\prove-1102`), or a fresh copy of Revit 2020's `rst_advanced_sample_project.rvt`. **(a)** Select column 122477 and look at its Type in Properties: write down whether it is `M_Concrete-Round-Column` - the two rows are one if it is. **(b)** In the same scratch copy place one `M_Concrete-Rectangular-Column` (any concrete size, 3000 mm or more high, a rebar cover set on every face), select it, then `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py fragment place-column-rebar --write --set "elements=selected" --set "mainBars=none" --set "ties=10M @ 300" --set "tieHook=Stirrup/Tie - 135 deg." --set "cover=40"`. **(c)** By hand, in Revit's own Rebar tool, place ONE tie in round column 122477 with the hook `Stirrup/Tie - 135 deg.` - whichever round tie shape Revit offers - then select the column and run `fragment report-host-rebar --set "elements=selected"`; then Undo. **Negative:** a steel column (`UC356x368x129`) selected, the (b) command again | **(a)** said. **(b)** `placed` 1 and the ties read back - a hooked tie IS taken on 2020 in a rectangle, so the defect is the round hoop alone; `placed` 0 with *"Revit refused a bar"* means it is the hooked closed loop in any column, and the row says so. **(c)** whether Revit's own tool placed it, and the shape name, hooks and total length `report-host-rebar` reads - the shape Revit itself uses for a hooked round tie, which the repair copies. **Negative:** skipped as *not a rebar host*, nothing placed. **A FAIL is worth the same:** if Revit's own tool refuses a hooked round tie too, the card must refuse it in words rather than attempt it |
| **SN2** | *Row 5b-1329 on Revit 2024 - the round hoop with no hook at all.* The same 2020 model opened in Revit 2024 (as on 2026-10-23, session 83588), or Revit 2024's own structural sample if it holds a concrete round column. **(a)** By hand, Revit's own Rebar tool, ONE tie with no hooks in one round 450mm column; select the column, `fragment report-host-rebar --set "elements=selected"`; Undo. **(b)** Select the same column: `fragment place-column-rebar --write --set "elements=selected" --set "mainBars=none" --set "ties=10M @ 300" --set "tieHook=none" --set "cover=40"`. **Negative:** `--set "ties=10M @ 300" --set "tieHook=Standard - 90 deg."` on the same column | **(a)** whether Revit took it, and the shape name `report-host-rebar` reads - if it is not a closed circle of two arcs (a lapped circle, a spiral, a shape with a straight lap), that is the shape Revit will take and the card's two-arc hoop is the defect. **(b)** as row 5b-1329 recorded (*"An internal error has occurred."*), or `placed` 1 if 2024 now takes it - either is written down. **Negative:** refused before anything is made: *"'Standard - 90 deg.' is a hook for standard bars, and the ties needs one for stirrups and ties"* |
| **SN3** | *Row 5b-1749 on Revit 2024 - which read throws on Glass.* A fresh project from `English\DefaultMetric.rte`, as `ny-scratch` was. Run each line on its own and write down which threw: **(a)** `fragment list-materials --set "namePattern=Glass" --set "withAllTabs=true"` - the row's own call again, to see whether it repeats; **(b)** `--set "namePattern=Glass" --set "withAssets=true"` alone; **(c)** `--set "namePattern=Glass" --set "withTextures=true"` alone; **(d)** `--set "namePattern=Glass, Clear Glazing" --set "withAllTabs=true"`. If (a) threw and Revit is still up, run (a) on `namePattern=Default` too. **Negative:** `--set "namePattern=Glass"` with every flag left out | **(a)** threw again, or did not - a throw that does not repeat is written as such, and the row says the read is not reproducible. If it repeats: **(b)** throws - the physical or thermal parameter read is the line; **(c)** throws - the appearance asset read; **neither** - the Identity, Graphics or Generic diffuse read inside `withAllTabs` alone, by elimination. **(d)** says whether it is the one material. **Negative:** answers 1 material, *Glass* (id 26), no throw, as on 2026-11-16 |
| **SN4** | *Row 5b-1404 on Revit 2020 - which read throws on the concretes.* *P1102 MEP* (`%TEMP%\heron-work\prove-1102`, a scratch copy of Revit 2020's `rme_advanced_sample_project.rvt`). SN3's lines (a)-(c) with `namePattern=*Concrete*`; then the leg that threw, once per material it listed with `withAllTabs=false`, `namePattern` set to that one material's exact name, until one throws. **Negative:** `--set "namePattern=*Concrete*"`, every flag left out | The leg that throws and the one material it throws on, named. If (a) does not throw again, that is written down and the row says the crash is not reproducible on 2020 either. **Negative:** answers the concretes' count, no throw |

**2026-12-28, Revit 2024 - what SN2 asks is answered:** two half circles are refused with and without hooks, one arc of 359.9
degrees is taken with and without. The card's hoop is that ring since version 3, run the same day ([Group VL](group-vl.md)).
**SN1 stays owed on Revit 2020.**

**2026-12-09 (session K17, a cloud session with no Revit) - a guard, NOT RUN IN REVIT.** `LIST_MATERIALS` version 8
(DRAFT) reads every tab - identity, graphics, appearance, physical, thermal, textures - one material at a time
under a guard. A read that throws is marked `<tab> NOT READ - Revit threw: ...` on its line and named, material and
tab, in a finding; after a protected-memory error nothing more is read beyond names, classes and ids, and the
answer says so. So **SN3 (a) and SN4 (a) alone now name the leg and the material** - the finding line is the
answer - and the list still arrives. The cause is still not known: the guard is not the repair. Pass for the
re-proof (SN5): SN3's negative as written, and (a) answering a list with any throw named, not a whole-call throw.

| Row | What to check | Pass when |
|---|---|---|
| **SN5** | *`LIST_MATERIALS` v8 re-proof.* Run SN3 (a) on Revit 2024 and SN4 (a) on Revit 2020 as written above, then `--set "namePattern=*" --set "withAllTabs=true"` on *P1102 MEP*. **Negative:** `--set "namePattern=ZZZ*" --set "withAllTabs=true"` | The list arrives every time. A throw, if one repeats, is a finding naming material and tab - write it down here and on rows 5b-1749 / 5b-1404 as the cause's location. No throw anywhere: written as "did not repeat". Revit still answering after. **Negative:** `materialCount` 0, no NOT READ line |

**When it has run:** a result that names the line or the shape is the repair's input, and the repair is a code fix
that sends `LIST_MATERIALS` (PROVEN) back to DRAFT with its version raised - the owner's standing word (Group OU,
2026-11-20) is that a real defect in a PROVEN tool is fixed even so.

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| SN2 | **Part** (commit not named). On main `PLACE_COLUMN_REBAR` called Revit's round sample column *not a circle* (300 x 296.9 mm); a hoop of two half circles is Revit's internal error with and without hooks, and one arc of 359.9 degrees is taken with and without; in a trial of the tool 300 and 450 mm columns came out right. **Found:** the start hook of bars in beams, columns and footings points outside the concrete | the run by hand in Revit's Rebar tool |
