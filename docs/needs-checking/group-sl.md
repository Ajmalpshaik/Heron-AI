# Needs checking — Group SL

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in this
> file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back into the
> register for every tool that reads the register.

## Group SL - result units, the second pass: lengths, areas, volumes and angles declared on more cards - RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#1214](https://github.com/Ajmalpshaik/Heron-AI/issues/1214) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-1158](../fragment-issues/section-5b-rows-1151-1175.md), the owner's answer on issue
[#912](https://github.com/Ajmalpshaik/Heron-AI/issues/912) ([D-243](../decisions/D-243.md)): each card says what
unit a number result is in, and the reply converts it in one place. [Group SG](group-sg.md) SG3 checks the
first cards declared. This pass read the C# of every number `python tools/sweep-result-units.py` listed as NOT
DECLARED and wrote `unit:` only where the code shows it - Revit's internal feet, square feet or cubic feet, or a
value the C# already turned into mm or degrees. **No C# moved**, so no proof went stale: a proof watches a card's
code, not its card ([row 5b-1153](../fragment-issues/section-5b-rows-1151-1175.md)). Built and tested in a cloud
container (`tests/test_result_units.py`), which is not a proof (D-30). What ran in Revit since is in the results below.

**Before any row:** bring the checkout up to `main`; the change is the MCP server's reply, which a new chat picks
up. **The model:** a scratch copy, never a live project.

| Row | What to check | Pass when |
|---|---|---|
| ~~**SL1**~~ | *A room's sizes in mm, m² and m³.* Through a chat, `revit_read` REPORT_ROOM_SPACE_DATA on one rectangular room whose area and volume you know from Properties | `areas` in **m²** and `volumes` in **m³**, each matching Properties to its last shown digit, `lengths` and `widths` in **mm**, `rotations` labelled **°** and not converted, each converted one with Revit's own figure and *"in square feet"* / *"in cubic feet"* / *"in feet"* beside it. **Negative:** `irregular` - a percentage, declared no unit - prints exactly as before, unlabelled |
| ~~**SL2**~~ | *A run's quantities.* `revit_read` MEASURE_RUN_QUANTITIES on one straight duct whose length you know from Properties | `lengths` in **mm** matching Properties, `areas` in **m²**. **Negative:** `quantities` - feet or square feet by what was asked, so declared no unit - prints as before, unlabelled |

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| SL1 | **PASS.** 8.12 m² = 2.85 x 2.85 m, 2850 mm, 90 degrees | - |
| SL2 | **PASS.** 4000 mm, 5.2 m² | - |

Nothing here signs or promotes anything.
