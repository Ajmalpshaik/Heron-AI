# Needs checking — Group RZ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RZ - three family cards changed on the owner's answers on issue #920: a dimension relabelled, a cut solid's volume, a view named by kind or id - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1693](https://github.com/Ajmalpshaik/Heron-AI/issues/1693) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on 2026-12-03 Ajmal PS accepted every recommendation on GitHub issue
[#920](https://github.com/Ajmalpshaik/Heron-AI/issues/920) ("Your decision: family tools"). Three moved a PROVEN
card's C#, so each went back to DRAFT at a raised version (D-30), built in a cloud container with no Revit (session
B8): [`label-family-dimension`](../../brain/fragments/label-family-dimension/fragment.yaml) version 4 - a relabel mode,
and one parameter on a second pair of planes sharing no plane with the first ([row 5b-1482](../fragment-issues/section-5b-rows-1476-1500.md));
[`report-family-forms`](../../brain/fragments/report-family-forms/fragment.yaml) version 8 - a cut solid no longer reads
0 L ([row 5b-295](../fragment-issues/section-5b-rows-276-300.md)); [`draw-family-detail-lines`](../../brain/fragments/draw-family-detail-lines/fragment.yaml)
version 3 - a view named "FloorPlan: Level 1" or by its id ([row 5b-1826](../fragment-issues/row-5b-1826.md)). All
three compile on Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03); `tests/test_family_cards_920.py`
pins the text. **Nothing here has run in Revit.**

**Where:** Revit 2024 first, then Revit 2020 (each card was proved on both before), the add-in from `main` once this
merges (`python tools/heron-ready.py`). Every family is a **scratch** family saved under `%TEMP%\heron-work\rx`, every
project a scratch project - never the owner's own files. The modeller presses Keep or Discard.

| ID | Do this | Pass looks like |
|---|---|---|
| **RZ1** | *`label-family-dimension` v4, the relabel.* A new family from Metric Window.rft, saved. ADD_FAMILY_PARAMETERS an INSTANCE length "Window Width"; SET_FAMILY_TYPE_VALUES it to what Width holds. Then fromPlane "Left", toPlane "Right", parameterName "Window Width", relabelExisting=true | `labelled` *"Window Width drives "Left" to "Right" in place of "Width""*, `replacedLabel` "Width", the same reading; Modify \| Dimensions shows Window Width as the Label; no new dimension; Width still in Family Types. Loaded into a project and placed, Window Width typed in Properties moves the opening. **Negative:** Window Width set 300 mm off, the same call - refused with both numbers, the label still Width, the planes not moved |
| **RZ2** | *v4, a clear.* The same dimension, relabelExisting=true, parameterName left out | The dimension shows no label, `replacedLabel` "Window Width", the planes did not move. **Negative:** relabelExisting=true on two planes no labelled dimension measures - refused, nothing to relabel |
| **RZ3** | *v4, a second pair.* A scratch Generic Model family: planes "Left" X -600, "Frame Inner Left" -550, "Frame Inner Right" 550, "Right" 600; length "Frame Width" 50 labelling Left to Frame Inner Left. Then fromPlane "Frame Inner Right", toPlane "Right", parameterName "Frame Width" | Labelled; a finding that Frame Width already labels "Left" to "Frame Inner Left", which share no plane with these. Frame Width typed as 70 moves BOTH inner planes. **Negative:** Frame Width asked on "Frame Inner Left" to a new plane "Mullion Left" - refused, it shares "Frame Inner Left"; nothing made |
| **RZ4** | *v4, version 3's paths unchanged.* NEEDS-CHECKING [Group NE](group-ne.md)'s NE4 (a length with an EQ) and NE5 (an angle) cases on its scratch family | The answers version 3's proof recorded, word for word. **FAIL:** any difference |
| **RZ5** | *`report-family-forms` v8, row 5b-295.* The plan kept with the struck [NK5](group-nk.md): a scratch Generic Model family with a solid extrusion 1000 x 1000 from 0 to 1000 mm and a void extrusion, circle radius 100, from -10 to 1010, cut with COMBINE_FAMILY_FORMS (which reports the volume before and after); `which=all` | `formList`: the solid's row says *"no volume read on the form itself - it is in a join or cut"* and **not** *"0 L"*. `combinationList`: the cut, both members, then *"968.584 L as joined or cut"* - the after-volume COMBINE_FAMILY_FORMS reported. **Negative:** the same family before the cut - the solid reads 1000 L and no row says "join or cut". If the cut solid reads its own volume in this Revit, the 0 was release-specific: record the release and the figure |
| **RZ6** | *`draw-family-detail-lines` v3, row 5b-1826.* A scratch project from English\DefaultMetric.rte (floor plan and ceiling plan both "Level 1"). lineKind detail, shapes "line 0,0 1000,0", view "FloorPlan: Level 1"; then "Floor Plan: Level 1"; then the floor plan's element id | Each draws one detail line owned by the FLOOR plan, read back. **Negative:** view "Level 1" - refused, nothing drawn, the refusal listing "FloorPlan: Level 1" and "CeilingPlan: Level 1" with each id |
| **RZ7** | Once RZ1 to RZ6 pass: a proof for each card - its positive and negative from the rows above - signed by the owner, on each release run | `label-family-dimension` PROVEN at 4, `report-family-forms` at 8, `draw-family-detail-lines` at 3 |
