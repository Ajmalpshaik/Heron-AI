# Needs checking — Group VP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VP - which way it measured, open ends told, a square crop, a PDF for each sheet, and across a duct, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2624](https://github.com/Ajmalpshaik/Heron-AI/issues/2624) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on Revit 2024 a distance asked as *surface* came back centre to centre ([row 5b-2910](../fragment-issues/row-5b-2910.md)); the speed
and size of ducts and pipes were worked out from a flow that open ends had made too low, with no word of it
([row 5b-2911](../fragment-issues/row-5b-2911.md)); a wall was called bare of insulation ([row 5b-2912](../fragment-issues/row-5b-2912.md)); a plan
cropped to a plain rectangle gave a picture with no positions ([row 5b-2913](../fragment-issues/row-5b-2913.md)); one PDF for each sheet could not
be had ([row 5b-2914](../fragment-issues/row-5b-2914.md)); and a duct in a plan was not dimensioned across unless the direction was named
([row 5b-2915](../fragment-issues/row-5b-2915.md)). [Row 5b-2545](../fragment-issues/row-5b-2545.md) went with the crop. All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027, the PDF card for the releases it is for, 2022 to 2027. The cards'
own C# runs against a stand-in in `tests/test_nearest_says_how_it_measured.py`, `tests/test_open_ends_lower_the_flow.py`,
`tests/test_bare_is_what_can_be_insulated.py`, `tests/test_square_crop_stays_a_rectangle.py`, `tests/test_a_pdf_for_each_sheet.py` and
`tests/test_a_duct_is_dimensioned_across_its_run.py`, and each of them fails on the code before. **Nothing here is a proof.**

**Where:** a scratch project alone, nothing saved. Two ducts and a wall; a supply system with insulation and an open end; a floor plan; three
sheets. Every change through `revit_change`, one Undo after each. The PDFs go to a new, empty scratch folder. Revit 2024 first, then 2020.

| ID | Do this | Pass looks like |
|---|---|---|
| | *Which way it measured* - `FIND_NEAREST_ELEMENTS` | |
| **VP1** | **Another word for the gap.** `metric=surface`, a duct against another | The gap, and `how` says so in words |
| **VP2** | *Must not change:* `metric=gap`, then `metric=centre` | The same two distances as before, `how` right for each |
| **VP3** | *Must be refused:* `metric=surfcae` | REFUSED, the three words it knows named, nothing measured |
| **VP4** | **Typed empty** | Centre to centre, as before, and `how` says so |
| | *Open ends* - `MEASURE_MEP_VELOCITY`, `AUTO_SIZE_MEP`, `AUTO_SIZE_PIPE` | |
| **VP5** | **Insulated ducts,** a supply system with three open ends. The speed | The first line says OPEN ENDS, 3, and the ids of the three ducts. The speeds are as before |
| **VP6** | **The size of the same ducts,** as a dry run | The same sentence. The sizes are as before |
| **VP7** | **Pipes with two open ends,** as a dry run | OPEN ENDS, 2, and the ids |
| **VP8** | *Must not be said:* **a system with no open end,** insulated | Not a word of open ends |
| **VP9** | **Bare ducts** with an open end, and lined ones | Told, as VP5 |
| | *What can be insulated* - `CHECK_MINIMUM_CLEARANCE` | |
| **VP10** | *Must not warn:* **an insulated duct against a wall** | No warning, `bareCount` 0, and one that takes no insulation |
| **VP11** | **A bare duct against a wall** | The warning first, for one element, `bareCount` 1 |
| **VP12** | **An assumed thickness.** VP11 with `assumeThicknessMm=50` | The gap 50 mm smaller, not 100. The line says the wall is measured with none assumed |
| | *A square crop* - `SET_VIEW_CROP` | |
| **VP13** | **Four corners square to the plan,** then a picture of it | `findings` says plain rectangle, with its size. The picture gives positions. Edit Crop shows no sketch |
| **VP14** | *Must stay a shape:* **an L,** then four corners turned 5 degrees | SHAPED, 6 sides, then 4 |
| **VP15** | **VP13 again on the plan with the L** | The earlier shape taken off, and said |
| **VP16** | *Must be refused:* **two corners.** Then VP13 on a view with a scope box | REFUSED, the crop as it was. For the scope box **write down** what Revit does: refused with the crop left alone, or kept |
| **VP17** | **A room's outline** from `READ_ROOM_GEOMETRY` | Cropped, `refused` empty, not a word of a repair of 0 mm |
| | *One PDF for each sheet* - `EXPORT_SHEETS_TO_PDF`, Revit 2022 and later | |
| **VP18** | **Three sheets, no file name** | Three files, *number - name*, one page in each, `notExported` empty. If Revit names them otherwise, **write down** the names |
| **VP19** | **The same again, into the same folder** | REPLACED first, with the three and when each was last changed |
| **VP20** | *Must not change:* **a file name given** | One file with three pages |
| **VP21** | **A sheet number with a /** | Its file has a dash there |
| **VP22** | *Must be refused:* **a wall and no sheet.** Then VP18 with one of the three PDFs open in a reader that locks it | REFUSED, with the reason. Then two files, and the third named with the old one still there |
| | *Across a duct* - `DIMENSION_ELEMENT_FACES`, `direction` left out | |
| **VP23** | **A straight rectangular duct in a plan,** insulated and bare | One string, the duct's own width |
| **VP24** | **A cable tray,** and a duct on a slant | One string each, the width |
| **VP25** | **The duct in a section along it,** then in one across it | Its depth, both times |
| **VP26** | *Must be refused:* **a riser in a plan,** a floor in a plan, a round pipe in a plan | REFUSED. The first two run into the view. The pipe is round, with no flat face |
| **VP27** | *Must not change:* **a wall in a plan** | Its layers or its thickness |
| | *Revit 2020* | |
| **VP28** | VP1, VP5, VP7, VP10, VP13 and VP23, each with its must-refuse row | As on 2024. The PDF card is not offered there |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch project: VP1 to VP3, VP7, VP10 and VP11 at 8bb7788a2, the rest at 46e9b57b5. Revit 2020: NOT RUN.

| ID | Result |
|---|---|
| VP1 | **PASS.** 10842.85 mm, the gap |
| VP2 | **PASS.** Gap 10842.85, centre 11058.5 |
| VP3 | **PASS.** REFUSED, the three named |
| VP5 | **FAIL at 8bb7788a2:** three open ends and not a word. The insulation on each end was read as a joint. **PASS at 46e9b57b5:** OPEN ENDS 3, on the right three ducts |
| VP6 | **FAIL at 8bb7788a2,** the same cause. **PASS at 46e9b57b5** |
| VP7 | **PASS.** OPEN ENDS, 2, both ids |
| VP10 | **PASS.** `bareCount` 0, one that takes no insulation |
| VP11 | **PASS.** The warning first, `bareCount` 1 |
| VP12 | **PASS.** 11550 mm with none assumed, 11500 mm with 50. The row says the thickness is assumed, the line that the wall is measured with none |
| VP13 | **PASS.** Plain rectangle, 10000 x 7500 mm, and the picture gives positions |
| VP14 | **PASS,** both: SHAPED, 6 sides, then 4 |
| VP15 | **PASS.** The earlier shape taken off and said, positions back |
| VP16 | **PASS for two corners,** REFUSED. The scope box: NOT RUN |
| VP18 | **PASS** with two sheets: two files, *number - name*, by Revit's own naming rule. The pages were not counted |
| VP19 | **PASS.** REPLACED 2, with the times |
| VP20 | **PASS.** One file, of the name given |
| VP22 | **PASS for the wall,** REFUSED. The PDF open in a reader: NOT RUN |
| VP23 | **PASS.** 400 on a bare duct, 300 on an insulated one, its own width |
| VP24 | **PASS for the duct on a slant,** 350. The cable tray: NOT RUN |
| VP25 | **PASS in a section across it,** 250. In one along it: NOT RUN |
| VP26 | **PASS** for the riser and the round pipe, REFUSED. The floor: NOT RUN |
| VP27 | **PASS.** 200 |
| VP4, VP8, VP9, VP17, VP21, VP28 | NOT RUN |
