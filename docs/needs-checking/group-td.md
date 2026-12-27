# Needs checking — Group TD

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TD - LABEL_FAMILY_DIMENSION version 5 and LABEL_FAMILY_RADIUS version 8 refuse a Duct Size or Pipe Size parameter by its kind's name, and whether Revit takes one on a dimension at all - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2020](https://github.com/Ajmalpshaik/Heron-AI/issues/2020) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2274](../fragment-issues/row-5b-2274.md). On 2026-12-03, building a QPDC fan coil unit family on
Revit 2024, `LABEL_FAMILY_DIMENSION` refused `Supply_Air_Width` (Duct Size,
`autodesk.spec.aec.hvac:ductSize-2.0.0`) as *"not a length"*, and `LABEL_FAMILY_RADIUS` refused
`Condensate_Drain_Diameter` the same way. Both cards label only a Length parameter (and LABEL_FAMILY_DIMENSION an
Angle). **Nobody knows yet whether Revit's own `Dimension.FamilyLabel` takes a Duct Size or Pipe Size parameter** -
Revit was not running when the fix was written, so the cards were NOT widened: version 5 / version 8 change only the
refusal's words. A kind is named in Revit's own words (`LabelUtils`), and a kind Revit measures as a length (one
that takes millimetres - Duct Size, Pipe Size, insulation thickness, read by rule, not a list) is told this card
labels only Length, and to label a Length parameter instead, with the Duct Size or Pipe Size one given it as a
formula in Family Types. The words are true whatever TD1 finds; only a widening (TD6) would change them again. What is labelled is unchanged. Both compile on Revit 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-12-18). The FLEX_FAMILY half of the same report was already fixed: [row 5b-2160](../fragment-issues/row-5b-2160.md),
PR #1796, FLEX_FAMILY version 4, signed on Revit 2020 and 2024. SET_FAMILY_TYPE_VALUES already writes a Duct Size
or Pipe Size value (its version 4 path for any other measured kind) - read in its code, NOT run - and was not changed;
TD7 runs it. **Until TD2 to TD4 are run and signed, both label cards are DRAFT, so `revit_change` refuses them in
a chat** - merge this when Revit is in front of you.

**Where:** Revit 2024 first (the owner's), then Revit 2020. **Scratch only, never the owner's family or a working
model.** TD1 makes its own family in memory from the Generic Model template and closes it unsaved; TD2 to TD4 use a
scratch Generic Model family saved under `%TEMP%\heron-work\td` (*Heron TD.rfa*) with three reference planes,
an extrusion that is a circle (radius 50 mm), a type, and four family parameters: `TD_Length` (Length, 100),
`TD_DuctWidth` (Duct Size, 100), `TD_PipeDia` (Pipe Size, 100), `TD_Area` (Area).

The cases are in each card's `tests/cases.yaml` ([dimension](../../brain/fragments/label-family-dimension/tests/cases.yaml),
[radius](../../brain/fragments/label-family-radius/tests/cases.yaml)).

| ID | Do this | Pass looks like |
|---|---|---|
| **TD1** | **What Revit itself takes - the probe, rolled back.** With a project or family open and Heron connected, run `python %TEMP%\heron-work\td\run_probe.py` (it sends `%TEMP%\heron-work\td\size-label-probe.cs` once under LABEL_FAMILY_DIMENSION's contract, never kept). It prints `probeReport` at the end, one line per kind - read that, not `findings` (a list comes back cut short). A copy of both files is in this group's shared notes folder too | One line per kind (Length, Duct Size, Pipe Size, Cable Tray Size, Conduit Size, two insulation thicknesses, Area): `acceptsMm`, whether `FamilyManager.Set` in feet holds, **FORMULA = Length twin TAKEN or REFUSED** (the route the refusal names), and **LINEAR / RADIAL / DIAMETER label TAKEN or REFUSED with Revit's own words**. Record them here verbatim. Length must be TAKEN (the control) and Area not accepted as millimetres |
| ~~**TD2**~~ | **The new words, rolled back.** In *Heron TD*, LABEL_FAMILY_DIMENSION between two planes 100 mm apart with `TD_DuctWidth`, then with `TD_Area` | Duct Size: *"\"TD_DuctWidth\" is a Duct Size parameter, not a Length one. Revit measures it as a length, but this labels a straight dimension only with a Length parameter. Label a Length parameter instead ... give it that Length parameter as its formula in Family Types ..."*; Area: *"... is an Area parameter, not a Length one, and only a Length can label a straight dimension."* Nothing made, `refused` set (not thrown) |
| **TD3** | **Nothing else moved, rolled back.** The same planes with `TD_Length` | Labelled, reading 100 mm, as version 4 did |
| **TD4** | **The radius card, rolled back.** LABEL_FAMILY_RADIUS on the circle with `TD_PipeDia` and `diameter=true`, then `TD_Length` (radius 50) | Pipe Size refused with the same words for *"a radius or a diameter"*, nothing made; Length labels as version 7 did |
| **TD5** | **Revit 2020** (D-131) | TD1 to TD4 answer the same; on 2020 the kind's name comes from `LabelUtils.GetLabelFor(ParameterType)` - record the words it gives |
| **TD6** | **Then decide the widening.** If TD1 shows Revit takes a Duct Size / Pipe Size label on 2024 AND 2020: widen both cards to every kind that takes millimetres (a new version each, DRAFT), re-run TD2 as a positive. If Revit refuses: the words stand as they are. If TD1 shows the formula route REFUSED, the words' route must change (a new version) | A decision recorded here, with TD1's lines as its evidence |
| **TD7** | **SET_FAMILY_TYPE_VALUES writes a Duct Size and a Pipe Size value, rolled back.** In *Heron TD*, `TD_DuctWidth=596; TD_PipeDia=32` | Both written and read back as 596 mm and 32 mm (the family's Duct Size and Pipe Size units are millimetres in a metric template); no refusal. Not a change in this PR - it confirms a reading of the code |

**Promotion waits on TD2 to TD4 on Revit 2024.** TD5 is wanted but does not hold it back. The owner signs (D-30);
nobody else may.

### Run 2026-12-19, Revit 2024 (session 48708, add-in 0.5.0.0) - TD2 (Duct Size), TD3 and TD4 PASS, rolled back; TD1 NOT RUN

**TD1 - NOT RUN.** `run_probe.py` was refused by Heron's run guard, rolled back: *"It started a new document -
'Family1' - and starting a family or project file is an Admin job, run with the Admin switch on."* The probe was
not reworked to get past it.

TD2 to TD4 ran on a scratch copy of Autodesk's `rme_basic_sample_family` under `%TEMP%\heron-work\fb-prove` in
place of *Heron TD*: planes *TD A* (X 300) and *TD B* (X 500) made by CREATE_REFERENCE_PLANES, a Length parameter
`TD_Length` = 200 (ADD_FAMILY_PARAMETERS, then SET_FAMILY_TYPE_VALUES), a circle extrusion of radius 100
(CREATE_FAMILY_FORMS), and the sample's own *Duct Width*, a Duct Size parameter. `validate --write`, rolled back:

- **TD3** - LABEL_FAMILY_DIMENSION `TD A` to `TD B` with `TD_Length`: *"TD_Length drives "TD A" to "TD B", reading
  200 mm"*.
- **TD2** (Duct Size half) - the same planes with `Duct Width`: *"Nothing was made. "Duct Width" is a Duct Size
  parameter, not a Length one. Revit measures it as a length, but this labels a straight dimension only with a
  Length parameter. Label a Length parameter instead ..."*. The Area half was not run.
- **TD4** - LABEL_FAMILY_RADIUS on the circle, `diameter=true`: `TD_Length` labelled, reading 200 mm; with
  `Duct Width` refused *"... a Duct Size parameter, not a Length one ... labels a radius or a diameter only with a
  Length parameter"*. Heron makes no Pipe Size parameter, so TD4's `TD_PipeDia` half was not run.

Both cards signed Ajmal PS on his standing word and promoted to PROVEN. **Still owed:** TD1, TD2's Area half, TD4's
Pipe Size half, TD5 (Revit 2020), TD6, TD7.

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TD2 | **PASS**, the Area half; the Duct Size half passed on 2026-12-19, above. Duct Size and Pipe Size did not run again: `ADD_FAMILY_PARAMETERS` does not make those kinds | - |

Nothing here signs or promotes anything.
