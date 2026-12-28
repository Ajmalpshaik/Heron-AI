# Needs checking — Group UG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UG - the view, filter, crop, reference mark, line and exploded view tools of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2339](https://github.com/Ajmalpshaik/Heron-AI/issues/2339) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** four new tools and seven wider ones, written with no Revit. The code compiles on every release, and nothing else was known
of it then. **What ran in Revit since is in the results below, and nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UG14 needs Revit 2020. The proof plans of the four
new tools are in
[`tools/jobs/views-crop-reference-lines-displace-scratch-2026-12-27.yaml`](../../tools/jobs/views-crop-reference-lines-displace-scratch-2026-12-27.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| | *FIND_VIEWS version 4, SELECT_VIEW_TEMPLATES version 2, DESCRIBE_ELEMENTS version 2* (#2148) | |
| **UG1** | **A view's name and id together.** List the floor plans, then the view templates; select a viewport or a tag in a view and describe it | Each name stands beside its own id, and both are the ones Revit shows. The older answers read as before. In a model with more than 100 views: 100 lines, and the first finding says how many are not listed and how to ask for fewer. |
| | *REPORT_VIEW_FILTERS version 9, REPORT_CATEGORY_OVERRIDES version 10* (#2170) | |
| ~~**UG2**~~ | **Several views in one call.** Two plans with different filters: `view=` both names with a comma; the same with `viewName=`; then a view whose own name holds a comma. Then `REPORT_CATEGORY_OVERRIDES`, which reads one view, with `view=` and with `viewName=` | Both views are reported, each under its name; each input name gives the same answer on both tools. **Must refuse:** two names that match nothing - each is said by name, never *no filters*. |
| | *DUPLICATE_VIEWS version 5* (#2167) | |
| ~~**UG3**~~ | **A view template copied and named.** One template with `newName=`; then a name another template has; then two templates with one name; then one template with `newName=` and a floor plan selected, no `duplicateOption` | First: one new template under that name, its settings those of the first. **Read the name again after Keep and write down whether it is the same**: the answer says that is not known. **Must refuse:** the name in use, and no copy is left. Third: two copies under Revit's own names, and it says the name was not used. Fourth: the template's copy has the name, and the plan is not copied. |
| | *APPLY_VIEW_FILTER version 5* (#2168) | |
| ~~**UG4**~~ | **Several filters on several views.** Two filters on three views, one of them with a template that holds its filters; then one Undo | Four pairs are done and the third view is named with its template. One Undo takes all four away. |
| **UG5** | **What must not change, and what must refuse.** One filter on one view, as version 4 was proved; then two filters with one name misspelt; then one filter on the Project View; then a template and a plan that follows it, with a filter that template refuses | First: the answer version 4 gave. **Must refuse:** the second - no view has a new filter - and the third, whose outcome reads *REFUSED*, not *NOTHING CHANGED*. Fourth: the plan is not told it has the refused filter. |
| | *ROTATE_VIEW_CROP, new* (#2191) | |
| ~~**UG6**~~ | **A plan's crop region turned.** A floor plan with its crop on: `angle=30`; then a second plan with `matchView=` the first; then `angle=straight`; then `angle=30` on a plan with its crop region hidden | The plan stands 30 degrees anti-clockwise, the elements did not move, the second stands the same way, then it is square again. Crop on or off and shown or hidden are as before. **Write down how the crop region was found**: this is the first thing to learn here. Then a crop with an edited shape and a callout of a plan: write down which way each goes, and whether the callout's box in its parent view turned too. |
| ~~**UG7**~~ | **What it must leave alone.** A plan with a scope box, a section, a 3D view, a view template; `angle=abc`; an angle and a view to match together; `matchView=` a view template | **Must refuse:** each with its own reason, and nothing turned. |
| ~~**UG15**~~ | **A dependent view turned. NOT KNOWN UNTIL RUN.** A plan with two dependent views: `angle=30` on one dependent; Undo; `angle=30` on the primary alone; Undo; `angle=30` on all three in one call | First: that dependent stands at 30, and the primary and the sister are read as standing as before. Second: the primary at 30, the dependents as before. Third: all three 30 degrees from where each stood, none of them 60. **Must refuse:** the first or the second, if Revit turns a view nobody named - each one that turned is named, and all stand as before. Write down which it was. |
| | *CREATE_REFERENCE_VIEW, new* (#2220) | |
| **UG8** | **A reference section and a reference callout** in a plan to an existing drafting view; double-click each head | Each opens the drafting view. No new view in the Project Browser. |
| ~~**UG9**~~ | **A reference elevation** in a plan to an existing elevation | One mark that opens it. Write down which way its arrow points and what Revit lists for it. It counts as one mark: never *2 new mark(s)*, and no *NOT READ* when the mark is right. |
| ~~**UG10**~~ | **What it must refuse.** A reference section to a floor plan; a callout to a plan with its crop off; an elevation mark in a section; two points at one place; a section in a 1:100 plan from `12,4.5` to `18,4.5`, metres typed for millimetres; a reference elevation to a schedule | **Must refuse:** the last in Revit's own words, the others before anything is drawn. No empty elevation mark is left. |
| | *CONVERT_LINES, new* (#2221) | |
| **UG11** | **Model lines to detail lines and back.** Three model lines in a plan, one on a slope; then the detail lines back to model | The first way, they show in that plan only, and the sloped one is said to be drawn shorter. The line styles are the same, or the change is said. The answer says the model lines are gone from every other view; look at a 3D view. **Write down** if a plain line is left out because something hangs on it although nothing was drawn on it. |
| **UG12** | **What it must leave alone.** A room separation line, a model line with a dimension on it, a pinned one, one in a group; one on another level that the plan does not show; a line inside a link; a detail line in a drafting view to model; a 3D view to detail | **Must refuse:** each with its own reason. The room is still closed and the dimension is still there. |
| | *DISPLACE_ELEMENTS, new* (#2222) | |
| **UG13** | **An exploded view.** Two pieces of equipment, `offset=0,0,3000` in a 3D view; the same with 5000; a wall with a door; then `putBack=these` for one and `putBack=all`, with a tag and a path line drawn by hand on one of them; then a displaced wall that gets a second door, displaced again | 3 m up, then 5 and not 8, in that view only; the doors go with their wall. Put back, each stands where it was and no element is gone; the path line that went is named. A door added later to a wall that is displaced already is named in `leftOut`, with what to do, and does not go along (corrected 2026-12-28 from the run on Revit 2024; version 1 left both doors behind and named neither). **Must refuse:** a floor plan as the view; no offset; `offset=0,0,3`, metres typed for millimetres; an offset and `putBack` together; an element inside a link. |
| | *Revit 2020* | |
| **UG14** | **The oldest release.** UG1 to UG4; `ROTATE_VIEW_CROP` with 30; a reference section; one model line to a detail line; one element displaced and put back. Then `ROTATE_VIEW_CROP` on a section | The first ones as on 2024. **Must refuse:** the last, naming the section mark as the thing to turn. |
| | *Repaired after the run on Revit 2024* (#2339) | |
| ~~**UG16**~~ | **Which way the drawing looks turned.** `ROTATE_VIEW_CROP` version 2: `angle=30`, then `angle=-15` | The answer says that a plus angle turns the crop anti-clockwise, so the drawing in it looks turned clockwise; and the other way for a minus one. |
| ~~**UG17**~~ | **The arrow of a reference elevation.** `CREATE_REFERENCE_VIEW` version 2: one mark each to the East, North, South and West elevations. Look at the plan | Each arrow points the way that elevation looks. The answer says to look at it, because Revit gives no way to read an arrow. |
| **UG18** | **The same where the plan is turned**, by its crop or to True North; and an elevation Revit will not let a mark refer to | Write down which way the arrow points: this is NOT KNOWN, and the answer says so with how far the mark was turned. **Must refuse:** the last in Revit's own words, with no *Parameter name* at the end, and no empty mark left. |
| **UG19** | **What hangs on a displaced element.** `DISPLACE_ELEMENTS` version 2: a wall with three doors; a ceiling with a light on it; a wall with a switch on its face; a curtain wall; a wall with a door and an opening, joined to another wall with a door of its own; then `putBack=all` | What hangs on it goes with it and is counted. What Revit will not take along is named and does not stop the rest. The joined wall's door stays, and neither it nor the opening is named. Put back, all stand where they were. |
| ~~**UG20**~~ | **A crop shape typed as its corners.** `SET_VIEW_CROP` version 4: `corners=` six corners of an L in millimetres; then two corners; a shape that crosses itself; the L typed in metres; `corners` and a loop handed on together. The shape that crosses itself also on a plan that is not cropped. Then a loop handed on by `READ_ROOM_GEOMETRY`, and a plain rectangle | The view is cropped to the L. **Must refuse:** the next four, and the crop is as it was; the plan that was not cropped is still not cropped. The last two work as they did in version 3. |

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UG1 | **Part, PASS.** The views are listed, each with an id | the ids laid beside Revit's own; the templates; a tag or viewport described; a model with more than 100 views |
| UG2 | **Part, PASS.** Both views reported. Two names nothing has: REFUSED | a view whose own name holds a comma; `REPORT_CATEGORY_OVERRIDES` with both input names |
| UG3 | **Part, PASS.** Copied under the new name. A name in use: REFUSED. Several templates copied, the name not used and that said, as a dry run. Read again after the copy was kept, the name was the one asked for ([RO7](group-ro.md)) | a template with a floor plan selected beside it |
| UG4 | **Part, PASS.** Two filters on three views: 6 of 6 | a view whose template holds its filters; the one Undo |
| UG5 | **Part, PASS.** One filter; a misspelt name REFUSED; the Project View REFUSED | a template and a plan that follows it |
| UG6 | **Part, PASS.** The crop region was found, turned 30, turned back to straight; `matchView` did the same; a hidden crop turned -15. The crop turns anti-clockwise, so the drawing in it looks turned clockwise: the answer says so since version 2, UG16 | an edited shape; a callout and its box in the parent view |
| UG7 | **PASS.** A plan with a scope box, a 3D view, a section, `abc`, an angle and a match together, a template to turn and a template to match: each REFUSED | - |
| UG8 | **Part, PASS.** A section mark and a callout mark drawn, both read *Sim* | the double-click on each head |
| UG9 | **PASS.** One mark, kept. **Written down:** the arrow pointed UP the plan whatever the elevation looked at (East was asked), and its label read A203: repaired, UG17 | - |
| UG10 | **PASS.** All six REFUSED. The callout to a plan with its crop off says what to do | - |
| UG11 | **Part, PASS**, both ways | the line on a slope |
| UG12 | **Part, PASS.** A pinned line left out by name; a 3D view, a line with a dimension on it, a room separation line and a line in a group each REFUSED with its reason | a line on another level; inside a link; a detail line in a drafting view |
| UG13 | **Part.** 3000 and then 5000, not 8000. Put back one, and all. A floor plan, no offset, `0,0,3` and an offset with `putBack`: each REFUSED. Revit 2024, main `dba1e2284`: **FAILED for the door**; the second door also stood apart and was not named: repaired, UG19 | a tag and a path line; an element inside a link |
| UG15 | **PASS.** Each dependent and the primary turn alone. Three in one call: each 30 degrees from where it stood, none twice | - |

UG14 needs Revit 2020 and did not run.

### The repairs run again on Revit 2024, 2026-12-27

The same scratch model, cards from branch `session/FIXREV-20261227` at `bb6abf2e6`.

| ID | Result | Left |
|---|---|---|
| UG16 | **PASS.** The words say which way the drawing looks turned | - |
| UG17 | **PASS**, by a picture of the plan: East's mark points west, North's south, South's north, West's east, the way each elevation looks | - |
| UG19 | **Part, PASS.** A wall and its 3 doors went up together, *3 of them hang on the others and went with them*, and all 4 were put back; the picture was looked at. At `1bfe18654`, a storefront wall: 80 drawn 4000 mm up, *79 of them hang on the others and went with them*, and all 80 put back | a light on a ceiling; a switch on a wall's face; a wall joined to one with a door of its own; a wall with an opening; a part Revit will not take along |
| UG20 | **Part, PASS.** The L by its six corners. Two corners, and a shape that crosses itself: REFUSED. At `545cb0aad`: the rectangle round elements with a margin, the L, two corners and the crossing shape on a cropped plan, as they should be. **FAILED there:** the crossing shape on a plan that was not cropped was refused in the right words, but the outcome read KEPT, 3 modified. Repaired: a refused shape is rolled back whole | the crossing shape on a plan that is not cropped, again; metres; corners with a loop; the loop from a room |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (seventh batch)

Main `bdbb635e2` for UG20; the commit of UG18 is not named. A scratch project. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UG18 | **Part.** A plan turned 45 degrees: the reference section is placed and reads back, its arrows point up and right for a line typed left to right, and **the reply says nothing of the turn** ([row 5b-2540](../fragment-issues/row-5b-2540.md)). An elevation mark that would open a plan: REFUSED in Revit's own words, *This view cannot be referenced by elevations*, with no *Parameter name* and no mark left - **PASS** | an elevation mark in the turned plan |
| UG20 | **PASS**, the rest: the L in metres refused (*typed in millimetres*), corners with a loop refused, a loop from `READ_ROOM_GEOMETRY` kept, a plan that cannot take a shape refused. The crossing shape on a plan that is not cropped had already been run again at `eb6c3b5d4`: REFUSED, nothing changed | - |

### Later run on Revit 2024, 2026-12-28 (ninth batch)

Cards as on main `f8e4d65a5`, scratch models made for the test. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UG2 | **PASS.** A view whose name holds a comma was found by `view` and by `viewName`; `REPORT_CATEGORY_OVERRIDES` answers with either | - |
| UG4 | **Part, PASS.** Two filters on two views, 4 pairs; one Undo took all four off | a view whose template holds its filters |
| UG20 | **PASS.** A crossing shape on a plan that is not cropped refused with no change counted; metres refused; the L; a crossing shape on a cropped plan refused; a loop from `READ_ROOM_GEOMETRY` taken; that loop and corners together refused. Seen beside it: with the room's loop the reply lists a repaired shape under `refused` ([row 5b-2545](../fragment-issues/row-5b-2545.md)) | - |

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UG3 | **PASS.** One named; a name in use REFUSED with no copy; two templates take Revit's names and the reply says the name was not used; with a plan selected the copy is named and the plan is not copied | - |
| UG4 | **PASS.** 4 of 6: the plan its template holds is left out, naming the template; after one Undo the filter was gone | - |
| UG5 | **Part, PASS.** A template and a plan that follows it in one call: nothing put on the view itself, and said | a filter that the template refuses |
| UG12 | **Part, PASS.** A detail line in a drafting view to model refused, *shows no model*; a model line of Level 2 to detail in the Level 1 plan refused, *is not seen in* | a line inside a link |

### Later run on Revit 2024, 2026-12-28, main `60ce409fc`

Nothing is signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UG6 | **PASS** for the callout. Its crop was turned, and its box in the parent plan turned with it. The answer said only that it may have ([row 5b-2813](../fragment-issues/row-5b-2813.md), repaired the same day in version 3, look VF12) | an edited shape |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UG19 | **Part, PASS.** A wall with a switch on its face moves with it; a wall with a door and an opening, joined to a wall with a door, moves without that one; `putBack=all` puts all back | a light on a ceiling; a part Revit will not take along |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UG13 | **Part** (commit not named): a door picked inside a link, then `DISPLACE_ELEMENTS`: refused, *No element was handed in* - refused, but not for its own reason. Repaired in code since, not tested in Revit ([row 5b-2612](../fragment-issues/row-5b-2612.md)) | a tag and a path line; an element inside a link refused for that reason |
| UG1 | **Part, PASS** (commit not named): `viewNames` gives each plan's id, name, kind and sheet; a duct tag and a viewport described, with their ids | the view templates; a model with more than 100 views |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UG6 | **PASS**, complete (main `60ce409fc`): a crop edited to an L, 6 lines, turned 30: the L stays an L, 30 read back, no line lost. A callout turned 20 is read back, and **its box in the parent plan turned with it** | - |
| UG12 | **Part, PASS** (main `60ce409fc`): a detail line in a drafting view to model REFUSED, *which shows no model*; a model line of Level 2 into a plan of Level 1 REFUSED, *on another level*; into its own plan KEPT, and back again KEPT with its line style | a line inside a link: a pick inside a link is not handed on |
| UG13 | **Part, PASS** (main `48cc636e0`): a wall with a door moved 3000 and then 5000; a plan, no offset, `0,0,3` and an offset with `putBack` each REFUSED; a door added later, displaced again, is named in `leftOut` with what to do and does not go along; put back for the door and then for all, nothing is left displaced and every element is there | a tag and a path line |
