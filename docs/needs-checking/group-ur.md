# Needs checking — Group UR

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UR - refusals that say why, and counts that hold only what they say - NOT RUN IN REVIT (2026-12-27)

**Tracked as GitHub issue [#2425](https://github.com/Ajmalpshaik/Heron-AI/issues/2425) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each of these was seen in Revit 2024 on 2026-12-27 and repaired the same day with no Revit. The code compiles for
2020 to 2027 and the tests hold. **Nothing here is a proof.**

**Where:** a copy of Revit's own HVAC sample, or a new scratch model; **never a real job model.** Revit 2024 first.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| | *FIND_UNTAGGED_ELEMENTS version 3* ([row 5b-2501](../fragment-issues/row-5b-2501.md)) | |
| **UR1** | **Every duct of the model, one plan.** Select all ducts of the model (`SELECT_BY_CATEGORY`), then `revit_read` `FIND_UNTAGGED_ELEMENTS`, `view=[a floor plan]`. Count the ducts that plan shows by hand, or with a selection in the view. Then the same with a plan of a level that has no ducts | `findings` reads *N shown in '[plan]' without a tag; M already tagged there; K not shown in this view and not counted*. N + M + K is every duct handed in, and N + M is what the plan shows. No `tags` line in the reply. **Must find nothing** on the empty plan: `remaining 0`, and every duct in `notShown` |
| **UR2** | **Rooms, spaces and the tag tool after it.** All spaces of the model, then the same call with a plan that shows some of them tagged; once more with the Spaces category turned off in that plan. Then `TAG_ELEMENTS_IN_VIEW` straight after UR1 | Only the spaces of that plan's own level are counted, with the category on or off. **Write down** whether they were counted with it off: that is the one thing no reading could settle. The tag tool tags what UR1 left and nothing on another floor |
| | *SPLIT_MEP_RUN version 3* ([row 5b-2502](../fragment-issues/row-5b-2502.md)) | |
| **UR3** | One duct of known length selected: `revit_change` `SPLIT_MEP_RUN`, `distanceMm=[longer than it]`; then `distanceMm=0`; then `distanceMm=[its exact length]`; then half its length, and Undo. Then a wall and the duct together with half the length, and Undo | **Must refuse** the first three: REFUSED, and `findings` names the duct, its length in mm and the distance asked, each time for its own reason. The fourth is KEPT. The last splits the duct and says once that the wall is not a duct or a pipe |
| | *READ_SPACE_LOADS version 5* ([row 5b-2503](../fragment-issues/row-5b-2503.md)) | |
| **UR4** | **Loads never calculated.** Areas and Volumes on, all spaces: `revit_read` `READ_SPACE_LOADS`. Then set Area and Volume Computations to *Areas only* and ask again; Undo | One line, *All 67 spaces - NO LOAD: Heating and Cooling Loads have never been calculated here*, and not a word that volumes are off. With *Areas only*: one line that says so. **Must not** give a load of 0 as a figure in either |
| **UR5** | **A space with a load, and one that has none.** Calculate Heating and Cooling Loads (Analyze tab), ask again; then with one space whose Limit Offset gives it no height among them | The figures match each space's Properties, as version 4 gave them. The space with no height is named with *NO VOLUME* and the others are not touched by it |
| | *DUPLICATE_VIEWS version 6* ([row 5b-2504](../fragment-issues/row-5b-2504.md)) | |
| **UR6** | One duct selected: `revit_change` `DUPLICATE_VIEWS`, `duplicateOption=Duplicate`. Then a plan with `duplicateOption=copy`. Then a plan and the duct together with `duplicateOption=Duplicate`, and Undo | **Must refuse** the first two: REFUSED; the duct is named with its category and id as not a view, and the second gives the three ways there are. The third is KEPT: one copy, and the duct named |
| | *COUNT_BY_SPATIAL_CONTAINER version 7* ([row 5b-2505](../fragment-issues/row-5b-2505.md)) | |
| **UR7** | All air terminals, in a model where some spaces were given a zone and some were not: `revit_read` `COUNT_BY_SPATIAL_CONTAINER`, `containerKind=zone`; then `REPORT_HVAC_ZONES` with all spaces; then the first call with `containerKind=space` | Both say *in no zone of their own* of the same spaces, and what stands in them is in `unplaced`. The named zones count as before. No `boxCache`, `storeyCache` or `systemZonesIn` in the reply. By space, nothing has moved. **Must not** show a zone called *Default* |
| | *SELECT_BY_MEP_SYSTEM version 3* ([row 5b-2506](../fragment-issues/row-5b-2506.md)) | |
| **UR8** | `revit_read` `SELECT_BY_MEP_SYSTEM`, `matchOn=classification`, `systemText=Supply Air`; then `matchOn=type`; then `matchOn=system type`; then `matchOn=name`, `systemText=[one system's name]` | **Must refuse** the first: REFUSED, naming *classification*, and the words *name* and *type*. The second and third find the same elements, and the last one system alone, as version 2 did |
| | *CREATE_SHEETS version 8* ([row 5b-2507](../fragment-issues/row-5b-2507.md)) | |
| **UR9** | `revit_change` `CREATE_SHEETS`, `numbers=UR-01,UR-02`, `names=One,Two`, no `titleBlockName`; then `titleBlockName=[a name no title block has]`; then one of the names it listed; then the same call again; then Undo until the sheets are gone | **Must refuse** the first two: REFUSED, no sheet made, with the reason and the project's title blocks as *Family: Type*. The third makes two sheets. The fourth is REFUSED and names the sheet that holds each number |
| **UR10** | One number that is used and one that is free, with a title block that is there; Undo. Then a sheet selected, `numberSuffix=-COPY` and `titleBlockName=[any]`; Undo | One sheet is made and `refused` is empty; the other number is in `notCreated`. The copy is made, KEPT, with the note that its own title block was used |
| | *SET_MEP_INSULATION version 4* ([row 5b-2508](../fragment-issues/row-5b-2508.md)) | |
| **UR11** | Some flex ducts selected: `revit_change` `SET_MEP_INSULATION`, `insulationTypeId=[a pipe insulation type]`, `thicknessMm=25`. Then ducts and pipes together with the same type, and Undo. Then the ducts with a duct insulation type, and Undo | **Must refuse** the first: REFUSED, one sentence, *'Fiberglass' is a Pipe Insulation type; ducts take one of: Duct Wrap*, and not one line for each duct. The second insulates the pipes and says how many ducts were left. The third insulates the ducts; a flex duct Revit will not insulate is named with Revit's words |
