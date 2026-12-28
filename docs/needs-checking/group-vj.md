# Needs checking — Group VJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VJ - refusals that give the reason, element numbers taken as ids, and spots on a beam that stands alone, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2574](https://github.com/Ajmalpshaik/Heron-AI/issues/2574) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** every fault here was seen on Revit 2024 on 2026-12-28 and repaired the same day by a session with no Revit.
What has run since is in the table at the end. **Nothing here is a proof.**

**What was checked without Revit:** the cards compile for Revit 2020 to 2027, and their whole C# ran against small stand-in
models in the suites the rows name, where the cards as they were before fail.

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first. VJ4 and
VJ5 need a scratch mass family, VJ6 a scratch lighting fixture family with two types.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model. Every call is
`revit_change` unless the row says otherwise.

| ID | Do this | Pass looks like |
|---|---|---|
| **VJ1** | **The template's name.** `SET_CATEGORY_GRAPHICS` ([row 5b-2790](../fragment-issues/row-5b-2790.md)) with `view=[a plan whose view template holds V/G Overrides Model]`, `categories=Walls`, `overrides=projection line colour=255,0,0`, `solidFill=false`. Then, **must refuse in other words or take it:** the same view with the V/G Overrides Model row of its template not ticked. Then a plan with no template | First: REFUSED, `overridden` 0, one sentence with the template's name, *which holds this category's graphics*, `REMOVE_VIEW_TEMPLATE`, and *on the template itself*. The walls look the same. Second and third: `overridden` 1 and red walls. If Revit refuses the second, the sentence is Revit's own words with no template blamed |
| **VJ2** | **A link not shown By Host View** ([row 5b-2791](../fragment-issues/row-5b-2791.md)). A plan over a linked model that has walls. In Visibility/Graphics, Revit Links, set the link to By Linked View, then VJ1's call on a view with no template; then Custom with its model categories on Custom, and again | Write down whether the link's walls turned red each time. They stay as they were: the two methods are right. They turn red: the methods and the `SET_LINK_GRAPHICS` card need the sentence changed again. By Host View is answered: red ([PF4](group-pf.md)) |
| ~~**VJ3**~~ | **Where the edge is.** `SLOPE_ROOF_EDGES` ([row 5b-2792](../fragment-issues/row-5b-2792.md)) on ONE flat roof by footprint, a rectangle with two lengths, selected: `roofShape=edges`, `pitchDegrees=30`, `edgeNumbers=`; then `edgeNumbers=[the number the list gives the side you want]`. **Must refuse:** `edgeNumbers=9` | First: REFUSED, nothing changed, each edge *from (x, y) to (x, y) mm*, and the four pairs match the roof's corners measured in the plan. Second: `sloped` 1, `upright` 3, the side you meant slopes, and `readBack` and the finding give its two ends. Third: REFUSED, *there is no edge 9*, with the list |
| ~~**VJ4**~~ | **An element number as the id** ([row 5b-2793](../fragment-issues/row-5b-2793.md)). In a mass family with four model lines that close, `CREATE_CONCEPTUAL_FORM` with `profiles=[the four element numbers, commas between]`, `depthMm=3000`, `path=`, `axis=`, `angleDegrees=`, `solid=true`. Then `DIVIDE_FAMILY_SURFACE` with `form=[the form's element number]`, `face=top`, `uGrid=4`, `vGrid=4`, `pattern=`. **Must refuse:** `profiles` with one number changed to 999999999; then with one changed to a reference plane's number | The form is made and the top is divided, as with the unique ids. The first refusal says the number is not the id of anything in this family; the second names what it is, *not a line that a form can be built on*. Nothing is made either time |
| ~~**VJ5**~~ | **Divided already** ([row 5b-2794](../fragment-issues/row-5b-2794.md)). VJ4's `DIVIDE_FAMILY_SURFACE` once more, `face=top`; then `face=largest` | First: REFUSED, *The top face of this form is already divided - surface [number]*, and `SET_DIVIDED_SURFACE_LAYOUT` is named. The number is the surface VJ4 made. Second: another face is divided and the answer says *not yet divided*. If the first still says *No face of this form faces top*, Revit does not give the surface for that face: write down the whole reply |
| ~~**VJ6**~~ | **The same light twice.** `SET_FAMILY_LIGHT_SOURCE` ([row 5b-2795](../fragment-issues/row-5b-2795.md)) with `shape=circle 200`, `distribution=spot 30 60` and the other values empty, two times. Then `intensity=1500 lm`, `colorTemperature=4000 K` alone, two times. Then `shape=circle 201` alone. **Must refuse:** `distribution=spot 0 60` | Each second time: NOTHING CHANGED, `changed` empty, a finding that begins *Nothing was changed:*, no Undo entry, and the family's current type as it was. `circle 201` is a change. The report gives Color Filter as three numbers or *white, no filter*, no 16777215, and no 0 for Initial Intensity, Initial Color, Light Loss Factor and Dimming. The last is REFUSED with the angles it takes |
| **VJ7** | **A beam that stands alone** ([row 5b-2796](../fragment-issues/row-5b-2796.md)). `ADD_BEAM_ANNOTATIONS` on ONE steel beam joined to nothing, drawn at an angle on plan, in a structural plan that shows it: `view=[the plan]`, `tagType=`, `spotType=`, `tagAt=middle`, `spotsAt=both`, `face=top`. Then on a second one with `face=bottom`. Then on two joined beams. **Must refuse:** the first call with `spotType=[the name of a loaded spot COORDINATE type]` | `tagged` 1 and two `newSpots` on each beam, the values equal to the beam's top or bottom level in its Properties, each spot over the beam's line and not somewhere near the origin. The joined pair as before: 2 tags and 4 spots. The last is REFUSED, *not a spot elevation type*, and nothing is placed. If the lone beam is still refused, the reading in the row is wrong: write down Revit's words |
| ~~**VJ8**~~ | **A tagged beam** ([row 5b-2797](../fragment-issues/row-5b-2797.md)). A beam that carries a tag in the plan and no spots: VJ7's first call; then with `tagAt=none` on another such beam; then the first call again. **Must refuse:** `tagAt=none` with `spotsAt=none` | First: `tagged` 0, two `newSpots`, `alreadyTagged` 1, `notAnnotated` empty. Second: two `newSpots`. Third: NOTHING CHANGED, both ends *a spot elevation is already at the*, still one tag and two spots on the beam. The last is REFUSED, *neither a tag nor a spot elevation was asked for* |
| **VJ9** | **The other two spot tools** (row 5b-2796). `ADD_SPOT_ELEVATIONS` on VJ7's lone beam before it has spots: `view=[the plan]`, `preferTopFace=true`, `leaderOffsetMm=300`. Then `ADD_SPOT_COORDINATES` on it, and on one column that stands alone: `view=[the plan]`, `spotType=[a loaded spot coordinate type]`, `at=centre`, `leaderOffsetMm=300`. Then both on a floor, which was never at fault. **Must refuse:** `ADD_SPOT_COORDINATES` with a type name the model has not got | `placed` 1 each time, the level equal to the beam's top, the point at the middle of the face where it stands in the model. The floor's top as before. The last is REFUSED and the loaded types are listed |

### The 2026-12-28 run - Revit 2024

By the parent session through Heron, on scratch models, at 91be5e34b. None of it is a signed proof.

| ID | Result |
|---|---|
| VJ1 | **Part, PASS.** The template's name (*Architectural Plan*), Revit's *Category cannot be overridden* and `REMOVE_VIEW_TEMPLATE`; a plan with no template KEPT. The template with its V/G row not ticked: NOT RUN |
| VJ2 | NOT RUN |
| VJ3 | **PASS.** With no numbers REFUSED with the two ends of all four edges; edge 9 REFUSED with the list; the answer and `readBack` give both ends |
| VJ4 | **PASS,** in an adaptive family. Four lines by element number made a form 3000 mm deep, and its top was divided 4 x 4 by the form's number. 999999999 was REFUSED as nothing in this family, and another element's number as not a line. That element has no category; a reference plane itself was not tried |
| VJ5 | **PASS.** The top again: REFUSED, already divided, with the surface's number and `SET_DIVIDED_SURFACE_LAYOUT`. *largest* divided another face; its words *not yet divided* were in the part of the reply that was shortened, and were not read |
| VJ6 | **PASS, at the second run.** The shape and distribution twice: NOTHING CHANGED; *circle 201* is a change; *spot 0 60* REFUSED; the filter in words. **FAILED at 91be5e34b:** the intensity with the colour temperature a second time said *Nothing was changed* and still read KEPT, 4 modified. The family has no flux and no temperature row in Type Properties, so the tool made each other type current to look at it. Repaired and run again at cdbb012f7: 1600 lm with 4100 K KEPT, the same again NOTHING CHANGED with both types named; 1700 lm KEPT, and again NOTHING CHANGED: **PASS** |
| VJ7 | **Part, PASS** for a lone beam drawn at an angle, top: 1 tag and 2 spots; the spot type of another kind REFUSED by name. The bottom face was run in VJ8. Two joined beams: not run again |
| VJ8 | **PASS.** A tagged beam takes its 2 spots; again: NOTHING CHANGED; none with none REFUSED |
| VJ9 | **Part, PASS.** A spot elevation on a lone beam reads 3000 mm, its top; a spot coordinate stands at the middle of the beam, (1783000, 7000, 3000) mm; a type the model has not got REFUSED. A column and a floor: NOT RUN |

**Still owed:** VJ2, and the parts named NOT RUN above.

**Also owed, on its own page:** `EXTEND_ROOF_TO_ROOF` on Revit 2020 or 2021, OY8 in [Group OY](group-oy.md).
