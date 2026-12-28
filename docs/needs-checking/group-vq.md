# Needs checking — Group VQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VQ - a view filter on a size, a number, a level or a yes/no, and numbers that are there already - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2639](https://github.com/Ajmalpshaik/Heron-AI/issues/2639) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on Revit 2024 a view filter on ducts 300 wide was made and caught none of them: every rule was a text rule, whatever the
parameter held ([row 5b-2920](../fragment-issues/row-5b-2920.md)). `SET_VIEW_FILTER_CATEGORIES` held the same code
([row 5b-2921](../fragment-issues/row-5b-2921.md)), `REPORT_VIEW_FILTERS` said a size in Revit's internal feet
([row 5b-2922](../fragment-issues/row-5b-2922.md)), and `RENUMBER_SEQUENTIAL` run twice read KEPT twice
([row 5b-2923](../fragment-issues/row-5b-2923.md)). All repaired by a session with no Revit. What ran since is at the end.
**Nothing here is a proof.**

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. The two cards that make a rule run whole against stand-in
Revit classes in `tests/test_view_filter_values.py`, and the numbering in `tests/test_stands_where_asked.py`; both fail on the C#
before. The report's C# is held by the compile alone.

**Where:** a scratch model or a copy of one of Revit's own samples, **never a real job model**. Revit 2024 first. **Revit 2020 has
other lines of C# for units and definitions, and nothing but the compile holds them.**

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model. `revit_change`
`CREATE_VIEW_FILTER` with no view and no colour unless said; a new `filterName` each time.

| ID | Do this | Pass looks like |
|---|---|---|
| | *CREATE_VIEW_FILTER version 7* ([row 5b-2920](../fragment-issues/row-5b-2920.md)) | |
| ~~**VQ1**~~ | Ducts, `parameterName=Width`, `matchValue=300`; then `300 mm` | KEPT, *Width equals 300 mm*, the same ducts both times, as many as a schedule counts at 300 |
| ~~**VQ2**~~ | Pipes, `parameterName=Diameter`, `matchValue=100` | KEPT, the DN100 pipes |
| ~~**VQ3**~~ | Ducts, Width, `matchValue=> 250`; then `is greater than 250`; then `filterName` of two names and `matchValue=300, <= 250` | The first two catch the same ducts, the ones wider than 250. The third makes two filters, one value each |
| ~~**VQ4**~~ | Ducts, Width, `matchValue=>= 300`, `moreRules=Height < 300` | Both rules in `readBack`, and only the ducts that meet both |
| ~~**VQ5**~~ | Ducts of several widths selected, `perValue=true`, `parameterName=Width`, `namePrefix="VQ W "` in double quotes | One filter per width, named by the width as the project shows it. The counts add up to the ducts that have a width |
| ~~**VQ6**~~ | Walls, `parameterName=Base Constraint`, `matchValue=[a level]`; then `is above [that level]`; then `Level 99` | The walls that start there; the walls that start on a higher level. The third was refused then and is kept now: VQ20 |
| ~~**VQ7**~~ | Floors, `parameterName=Structural`, `matchValue=yes`; then `no`; then `maybe`. Walls, `parameterName=Function`, `matchValue=Exterior` | The two counts add up to the floors, read back as 'Yes' and 'No'. **Must refuse** *maybe*. *Function equals 'Exterior'*, a word and no number |
| ~~**VQ8**~~ | A category with NOTHING in the model, its size `> 300`; the schedules counted before and after | KEPT, *is greater than 300 mm*. As many schedules as before: the one made to ask the unit is gone |
| ~~**VQ9**~~ | Ducts, Width, a width no duct has | KEPT, and `readBack` opens with *CATCHES NOTHING TODAY* and the widths there are |
| ~~**VQ10**~~ | Text as before: `Mark` *begins with D-0*, `Size` *contains 300*, `Mark` *has no value*, a value with a comma in double quotes | What version 6 caught |
| ~~**VQ11**~~ | Ducts, `System Type` *contains Supply*; then *equals* the whole name | **Write down** which: KEPT with what it catches, or REFUSED with *by the whole name*. The second catches |
| ~~**VQ12**~~ | Ducts, Width, `contains 30`; then `wide`; then two names and `300, wide` | **Must refuse** all three, with no filter made: *is for text*; *does not read 'wide' as one* and how this project writes a width; neither of the two |
| | *SET_VIEW_FILTER_CATEGORIES version 4* ([row 5b-2921](../fragment-issues/row-5b-2921.md)) | |
| ~~**VQ13**~~ | The filter of VQ1, `matchValue=> 400`, the rest blank; the same again; then `parameterName=Mark`, `matchValue=begins with D-0` | `changed` 1, *Width is greater than 400 mm*; then NOTHING CHANGED; then the text rule and what it catches |
| ~~**VQ14**~~ | The filter of VQ1, `matchValue=wide` | **Must refuse**; the rule is as it was |
| | *REPORT_VIEW_FILTERS version 12* ([row 5b-2922](../fragment-issues/row-5b-2922.md)) | |
| ~~**VQ15**~~ | The filters of VQ3 and VQ7 put on a view, `revit_read` `REPORT_VIEW_FILTERS`, `view=[the view]`; then `view=*`, `detail=brief` | *Width is greater than 250 mm* and *'Yes'*, no *internal units*. The second in about a second |
| | *RENUMBER_SEQUENTIAL version 6* ([row 5b-2923](../fragment-issues/row-5b-2923.md)) | |
| ~~**VQ16**~~ | Two doors, `parameterName=Mark`, `prefix=VQ-`, `startAt=1`; the same again | KEPT, `renumbered` 2; then NOTHING CHANGED, `alreadySo` 2 |
| | *Still owed* | |
| **VQ17** | **Revit 2020:** VQ1, VQ3, VQ6, VQ8, VQ12, VQ15 and VQ16 | The same as on Revit 2024. *Level 99* as in VQ20. **Must refuse** *wide* |
| **VQ18** | A workshared model: Ducts, `parameterName=Workset`, `matchValue=[a workset]`; then a name no workset has | The ducts on it, read back by its name. **Must refuse** the second, listing the worksets |
| ~~**VQ19**~~ | Ducts, `System Type` *contains* a word no system type on a duct has | **Must refuse**: *Revit finds nothing there today by that part of a name*, and what it holds |
| **VQ20** | Walls, `parameterName=Base Constraint`, `matchValue=Level 99`; then `is above Level 99` | KEPT. `readBack` opens with *CATCHES NOTHING TODAY*, *nothing it can hold is called 'Level 99' today* and the levels there are. **Write down** whether it says that the rule *will catch one that gets it later* or *will NOT*. **Must refuse** the second |
| **VQ21** | Ducts, `parameterName=Type`, `matchValue=[a type name that two duct families share]`; then a new name with `moreRules=Width > 400` as well; then `[family]: [that name]` | The first catches the ducts of both and names each as *family: type*. The second reads *(Type equals ... OR Type equals ...) AND Width is greater than 400 mm* and catches fewer. The third catches the one family's alone |
| **VQ22** | `SET_VIEW_FILTER_CATEGORIES` on the third filter of VQ21, `parameterName=Type`, `matchValue=[the shared name]`; the same again; then a name no type has | `changed` 1, both named; then NOTHING CHANGED; then `changed` 1 and *CATCHES NOTHING TODAY* |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch model, at bf751e4b9. Since then one sentence of the refusal
for part of a name changed in both cards that make a rule: it said Revit never finds one, and VQ11 showed that it can. **That
refusal has not run in Revit**: in VQ11 the part was found. **Two refusals became filters again** in the same cards: a type or level
name that nothing has today, and a type name that two families share. Neither has run in Revit as it is now, nor has the read-back
of a rule inside brackets: VQ20 to VQ22.

| ID | Result |
|---|---|
| VQ1 | **PASS.** 40 ducts, the same 40 with the unit |
| VQ2 | **PASS.** 43 pipes |
| VQ3 | **PASS.** 126 each way; the two names caught 40 and 6 |
| VQ4 | **PASS.** Both rules, 85 |
| VQ5 | **PASS.** Four filters, 300, 350, 400 and 600. The prefix was sent without quotes and lost its last blank, as typed values do; the card says so now |
| VQ6 | **PASS.** 374 on the level, 12 above it. *Level 99* REFUSED, the levels listed. One filter per level: one, the walls handed in being on one. Revit offers no filter on a duct's *Reference Level*, and the tool refused that plainly |
| VQ7 | **PASS.** 12 yes, 52 no; *maybe* REFUSED; 393 *Exterior*. Revit offers no filter on a wall's *Room Bounding* |
| VQ8 | **PASS.** Ramps, Pipe Placeholders and Duct Placeholders; 26 schedules before and after |
| VQ9 | **PASS** |
| VQ10 | **PASS.** 6, 74, 146, and two filters from the quoted pair |
| VQ11 | **KEPT.** *contains Supply* caught 151, and the whole name the same 151 |
| VQ12 | **PASS.** All REFUSED, nothing made |
| VQ13 | **PASS.** 21; then NOTHING CHANGED; the text rule 6 |
| VQ14 | **PASS.** REFUSED, still *> 400* |
| VQ15 | **PASS.** No *internal units*; every view in brief, 0.6 seconds |
| VQ16 | **PASS** |
| VQ17 to VQ22 | NOT RUN |

### Later run, 2026-12-28, seventeenth batch

Revit 2024, at `0165345e6`.

| ID | Result | Left |
|---|---|---|
| VQ19 | **PASS**: `System Type` and `Base Constraint`, with a name nothing has, *greater than* and an ordinary filter beside it | - |
| VQ20 | **Part**: the name nothing has ran on `Base Constraint` and passed | which of the two sentences the reply says, and the refusal of *is above*, were not written down |

VQ21 and VQ22 did not run: only Wires offer *Type*.
