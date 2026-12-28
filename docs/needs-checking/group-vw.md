# Needs checking — Group VW

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VW - one name in Properties is one parameter, and a number that is taken is said in words, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2688](https://github.com/Ajmalpshaik/Heron-AI/issues/2688) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** Revit 2024 gives a duct's Middle Elevation back twice, the very same parameter, and beside a sheet's Sheet Number a second one that
Properties does not show. Fifteen cards called that two parameters of one name and read, picked and wrote nothing
([row 5b-3030](../fragment-issues/row-5b-3030.md)). And five rooms numbered over a number that was taken answered *NOTHING CHANGED*, with no word
of which room had it ([row 5b-3031](../fragment-issues/row-5b-3031.md)). Both repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. `tests/test_one_name_one_parameter.py` runs all fifteen cards' own C#
over four kinds of element, and fails on the cards before. **Nothing here is a proof.**

**Where:** a scratch project, nothing saved. Every change as a dry run, or with one Undo after it. *REFUSED*, *KEPT* and *ANSWERED* are the word
the answer opens with. Revit 2024 first, then 2020: what Revit gives twice may be another list there.

| ID | Do this | Pass looks like |
|---|---|---|
| | *A name Properties shows once* | |
| **VW1** | `READ_ELEMENT_PARAMETERS` `parameterName=Middle Elevation` on ducts, a pipe, a tray and a conduit | One value each, the one Properties shows. `ambiguous` empty |
| **VW2** | The same, `Base Offset` on a structural column, `Flow` on an air terminal, `Bar Length` and `Quantity` on rebar, `Sheet Number` on sheets, `Type` on wires | The same. The sheet number is not blank |
| **VW3** | `EXPORT_PARAMETERS_TO_CSV` with `Middle Elevation` on ducts | The column is filled |
| **VW4** | `READ_ELEMENT_TABLE` with `Middle Elevation, Comments` on ducts | A value in the cell |
| **VW5** | `SELECT_BY_PARAMETER_VALUE` `parameterName=Middle Elevation`, `matchMode=gt`, `compareValue=0`, on ducts | The ducts, `ambiguous` 0 |
| **VW6** | `COLOR_BY_PARAMETER` by `Middle Elevation`; `SHOW_ANALYSIS_HEATMAP` by `Flow` on air terminals | Both coloured, none left out for its name |
| **VW7** | `COMPARE_ELEMENTS` on two ducts at different heights | Middle Elevation is in `differing` |
| **VW8** | `FIND_DUPLICATE_VALUES` `parameterName=Sheet Number` on sheets | Every sheet read, no duplicate |
| **VW9** | `FIND_CLASHES` `compareParameter=Middle Elevation`; `CHECK_MODEL_STANDARDS` with `Middle Elevation` required on Ducts | Nothing told NOT READ |
| **VW10** | `COPY_PARAMETER_VALUE` from `Sheet Number`; `EDIT_TEXT_VALUES` on `Sheet Number` | Both done on every sheet |
| | *A name Properties really shows twice: Pressure Drop on a sprinkler, a pipe accessory or a duct accessory* | |
| **VW11** | *Must not be chosen from:* `READ_ELEMENT_PARAMETERS` `parameterName=Pressure Drop` | In `ambiguous`, not in `values`. `findings` gives both values, whose each is and how each is named |
| **VW12** | The same with `Pressure Drop {RBS_PIPE_PRESSUREDROP_PARAM}`, or `{RBS_DUCT_PRESSURE_DROP}` | One value, Revit's |
| **VW13** | *Must not be chosen from:* select by it, colour by it, and write it out | None selected. REFUSED, nothing coloured. The cell is empty and `findings` has both values |
| | *`RENUMBER_SEQUENTIAL`, version 7: five rooms, `prefix=G-`, `startAt=1`, `width=2`, another room at G-02* | |
| **VW14** | *Must be refused:* `existingValues` left out | REFUSED, nothing written: G-02, the id and name of the room that has it, and the first start that is free |
| **VW15** | *Must be refused:* `existingValues=G-02` | The same |
| **VW16** | `existingValues=none` | All five numbered, the other room in `heldElsewhere` |
| **VW17** | The start that VW14 named | All five numbered |
| **VW18** | Sheets by `Sheet Number`, from a number nothing has | Numbered, `ambiguous` empty |
| | *Not in the first run* | |
| **VW19** | `COMPARE_MODELS` with `Middle Elevation`; `ASSIGN_LOCATION_DATA` into a text parameter of ducts | Read and written as before, nothing left out for its name |
| **VW20** | *Must be refused:* `EDIT_TEXT_VALUES` and `RENUMBER_SEQUENTIAL` on a text parameter that Properties shows twice | REFUSED, nothing written, with how each is named |
| **VW21** | VW1, VW2 for sheets, VW11 and VW14 on Revit 2020 | The same answers |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, in a scratch project, at 8e47b09f9. Nothing in the C# moved after it. Revit 2020: NOT RUN.

| ID | Result |
|---|---|
| VW1 | **PASS.** Two ducts, a pipe, a tray and a conduit |
| VW2 | **PASS,** all: Base Offset 150, Flow, Bar Length 112, Quantity, 40 sheet numbers. Type on wires reads Arc on five and Chamfer on one |
| VW3 | **PASS** |
| VW4 | **PASS** |
| VW5 | **PASS** |
| VW6 | **PASS** for `COLOR_BY_PARAMETER`. `SHOW_ANALYSIS_HEATMAP`: **in part.** Flow is read from the diffusers, `noValue` 0 and nothing left out for its name. Nothing was painted: one plan does not show them, the other *draws it with no face to paint*, and both answered REFUSED with that reason, which is right. Painting itself: NOT RUN |
| VW7 | **PASS** |
| VW8 | **PASS** |
| VW9 | **PASS,** both. `CHECK_MODEL_STANDARDS`: 235 filled, not one told NOT READ |
| VW10 | **PASS,** both |
| VW11 | **PASS.** 48300 Pa, the family's own, and 100 Pa, Revit's |
| VW12 | **PASS** |
| VW13 | **PASS** for all three. `SELECT_BY_PARAMETER_VALUE` reads ANSWERED with none selected, and its `findings` say why |
| VW14 | **PASS** |
| VW15 | **PASS** |
| VW16 | **PASS** |
| VW17 | **PASS** as a dry run, as it was reported: from 3, four rooms numbered. Why four and not five was not written down |
| VW18 | **PASS** |
| VW19 to VW21 | NOT RUN |
