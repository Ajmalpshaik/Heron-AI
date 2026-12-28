# Needs checking — Group VK

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VK - a floor's outline that keeps its dimensions, hidden rooms, and answers that say why once, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2587](https://github.com/Ajmalpshaik/Heron-AI/issues/2587) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each of these was seen on Revit 2024 on 2026-12-28 and repaired the same day by a session
with no Revit. What ran since is at the end. **Nothing here is a proof.**

**What was checked without Revit:** the cards compile for each release they name, and their C# ran against a stand-in model
in the suites the rows name; of the two tag tools only the new question was run.

**Where:** a new scratch model or a copy of one of Revit's own samples, **never a real job model**. Revit 2024 first; VK1 to VK9
need Revit 2022 or later.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| | *EDIT_FLOOR_BOUNDARY version 4* ([row 5b-2576](../fragment-issues/row-5b-2576.md)) | |
| ~~**VK1**~~ | A floor 5000 x 4000 drawn by hand, corner at 0,0, with ONE dimension across its left and right edges, selected: `revit_change` `EDIT_FLOOR_BOUNDARY`, `outline=0,0; 6000,0; 6000,4000; 0,4000`; Undo. Then the same outline begun at another corner and going the other way round; Undo | No box in Revit. KEPT, `changed` 1, the dimension has the SAME id and reads 6000. The reply counts the edges not touched and the edges moved, and says nothing of plain lines. The second gives the same |
| ~~**VK2**~~ | The same floor and dimension, with an L: `outline=0,0; 5000,0; 5000,2000; 3000,2000; 3000,4000; 0,4000`; Undo | KEPT if both dimensioned edges are kept, the dimension still reading 5000; only the edges left over are drawn new. **Write down** the counts and what the dimension reads |
| ~~**VK3**~~ | The same floor and dimension, with `outline=circle 2500,2000 2000`; then the dimension deleted and the same again; Undo | **Must refuse** the first: REFUSED, the dimension's id and *Delete them first*, no box in Revit, the floor as it was. The second is KEPT |
| **VK4** | The dimension of VK1 LOCKED, and the outline of VK1; then an outline that moves the whole floor by 1000 mm to the right; Undo | **Must refuse** the first: REFUSED, *LOCKED*, *Unlock them first*. The second is KEPT, the dimension still 5000 and locked |
| **VK5** | A string of three dimensions, wall - floor edge - floor edge, and one spot elevation on the floor; the outline of VK1; Undo. Then the plan with a dimension CLOSED, and the outline of VK1; Undo | KEPT, every dimension there with its id, the spot elevation there. The closed plan's dimension reads 6000 when the plan is opened |
| ~~**VK6**~~ | A floor with a square hole and a dimension from the floor's edge to the hole's edge: `outline=` the same corners, `holes=[the hole 500 mm further]`; Undo; then `holes=none`; then `holes=` left out | KEPT, the hole moved and the dimension reading 500 more. **Must refuse** the second, naming the dimension. The third keeps the hole: NOTHING CHANGED |
| **VK7** | A floor made with *Pick Walls* on four walls, and an outline that moves only the right edge. Then move the LEFT wall 200 mm; Undo twice | KEPT; the left edge follows its wall. **Write down** what the right edge does when ITS wall is moved: the reply says that this was not read |
| ~~**VK8**~~ | A ceiling of the same size with one dimension across it, the outline of VK1; Undo | As VK1 |
| ~~**VK9**~~ | A floor with one side an arc and a dimension across its two straight sides; an outline where only the arc is flatter; Undo | KEPT, the arc in the count of edges drawn new, the dimension as it was |
| | *TAG_ELEMENTS_IN_VIEW version 11, TAG_VIEWS_BY_RULES 2* ([row 5b-2579](../fragment-issues/row-5b-2579.md)) | |
| ~~**VK10**~~ | A plan with two rooms, one hidden there with *Hide in View > Elements*, both given by `FILTER_ELEMENTS_BY_ID`: `revit_change` `TAG_ELEMENTS_IN_VIEW`, `view=[the plan]`; Undo; then the hidden one alone. Then nothing hidden but the *Rooms* category off, both; Undo | KEPT, 1 tag, the hidden room in `notShown`, *1 hidden in this view*. **Must refuse** the second: REFUSED, 0 added. The last is 2 tags, as before |
| ~~**VK11**~~ | The same plan with the one room hidden: `revit_change` `TAG_VIEWS_BY_RULES`, `views=[the plan]`, `rules=Rooms`; Undo; then nothing hidden; Undo | KEPT, `tagged` 1, the other in `notTagged` with *hidden in the view*. The last is `tagged` 2 |
| | *ADD_DATUM_LEADERS version 4* ([row 5b-2832](../fragment-issues/row-5b-2832.md)) | |
| **VK12** | A grid with a bubble ticked at both ends and one end that does not show it in the plan, selected: `revit_change` `ADD_DATUM_LEADERS`, `view=[the plan]`, `ends=`; Undo; then `ends=` the end that does not show it | *Cropping one end away does not do it on Revit 2024: another way to make a view leave the bubble out is needed.* KEPT, `added` 1, `noBubble` 1, *shows no bubble in "[the plan]", so that end takes no elbow*, and no *datumEnd*. **Must refuse** the second with the same words |
| | *SET_SCHEDULE_FILTERS version 6 and REMOVE_SCHEDULE_FIELDS version 5* ([row 5b-2830](../fragment-issues/row-5b-2830.md), [row 5b-2831](../fragment-issues/row-5b-2831.md)) | |
| ~~**VK13**~~ | A wall schedule with *Type*: `revit_change` `SET_SCHEDULE_FILTERS`, `filterFieldName=Type`, `filterValue=Generic`, `matchType=contains`; then `matchType=equals` with a whole type name; Undo | **Must refuse** the first: REFUSED, *not possible on this column*, *It holds:* with type names, every filter still there. The second is KEPT |
| ~~**VK14**~~ | A schedule with two filters on one column: `revit_change` `REMOVE_SCHEDULE_FIELDS`, `fieldNames=[that column]`, `hideOnly=false`, `removeDependentRules=false`; then `removeDependentRules=true`; Undo | **Must refuse** the first: *still used by 2 filter rules*. The second is KEPT, `rulesRemoved` 2 |
| | *The words of an answer* ([row 5b-2833](../fragment-issues/row-5b-2833.md) to [row 5b-2836](../fragment-issues/row-5b-2836.md)) | |
| **VK15** | The grid of VK12 with its elbow there: `ADD_DATUM_LEADERS` again. Then any change with Discard pressed in Revit | The first: the last line reads *ROLLED BACK - Revit counted no change, so there was nothing to keep*, or *NOTHING CHANGED*. The second keeps the old words |
| ~~**VK16**~~ | `revit_read` `READ_ELEMENT_PARAMETERS` on 60 or more pipe fittings with `parameterName=Size`; then on 50 | The first: `findings` counts the different values and says once where they were read, `values` holds each element, `resolvedFrom` is empty. The second lists every element in `findings`. **Write down** how many characters each answer has |
| ~~**VK17**~~ | A wall with a door in a 3D view, selected: `revit_change` `DISPLACE_ELEMENTS`, `view=[the 3D view]`, `offset=0,0,3000`; Undo; then `offset=0,0,3` | KEPT, wall and door displaced, no `byHost` in the reply. **Must refuse** the second, saying that 3 metres is 3000 |
| ~~**VK18**~~ | Two room tags off centre, one PINNED, selected: `revit_change` `CENTER_ROOM_TAGS`; straight after, the pinned one alone, twice | Each time the reply says *it is pinned - unpin it first* under the refused id, once. **Must refuse** the last two: REFUSED |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch model, at 80a61e7f9. Since then one sentence of `READ_ELEMENT_PARAMETERS`
says *as far as this reply prints it*, and a comment in `ADD_DATUM_LEADERS` changed: neither has run in Revit.

| ID | Result |
|---|---|
| VK1 | **PASS.** The dimension has the same id, 5000 to 6000; 1 edge not touched, 3 moved. Another first corner and the other way round: the same |
| VK2 | **PASS.** 2 not touched, 2 moved, 2 drawn new. The dimension reads 5000; the floor went from 20 to 16 m2 |
| VK3 | **PASS.** The circle was REFUSED and named the dimension. With the dimension deleted: KEPT |
| VK4 | NOT RUN: no tool locks a dimension in a project. By hand |
| VK5 | **Part, PASS.** Wall to floor stays 200, floor edge to floor edge 5000 to 6000. The spot elevation and the closed plan: NOT RUN |
| VK6 | **PASS.** The hole moved 500 and the dimension is still there. `holes=none`: REFUSED, naming the dimension. `holes=` empty keeps the holes and reads NOTHING CHANGED, as it is meant to; the page asked for that one wrongly |
| VK7 | NOT RUN: Pick Walls is by hand |
| VK8 | **PASS.** The ceiling's dimension, 5000 to 6000 |
| VK9 | **PASS.** 3 not touched, the arc drawn new, the dimension 5000 as before |
| VK10 | **PASS.** 1 tag and the hidden room in `notShown`; the hidden one alone REFUSED; the category off, 2 tags |
| VK11 | **PASS.** 25 tags with the hidden room named; 26 with none hidden |
| VK12 | **The new words were NOT CAUSED.** A grid with bubbles at both ends got 2 elbows, also with one end cropped away: Revit 2024 does not refuse that |
| VK13 | **PASS.** *contains* REFUSED with *It holds:*; *equals* KEPT |
| VK14 | **PASS.** *2 filter rules*; then `rulesRemoved` 2 |
| VK15 | **Part, PASS.** The second call reads *ROLLED BACK - Revit counted no change, so there was nothing to keep*. Discard: NOT RUN |
| VK16 | **Part, PASS.** On 347 walls: 7,694 characters, 34 different values, 20 of them named, `resolvedFrom` empty. On 50: NOT RUN |
| VK17 | **PASS.** KEPT, no `byHost`; `0,0,3` REFUSED |
| VK18 | **PASS.** The pair, and the pinned one alone twice: the reason each time |

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| VK16 | **PASS**, complete (at `476d56e51`): 380 walls: 8,104 characters, 34 values with their counts, 368 listed below; with exactly 50 every one is listed, and with 51 the counts | - |
