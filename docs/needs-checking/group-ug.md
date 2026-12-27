# Needs checking — Group UG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UG - the view, filter, crop, reference mark, line and exploded view tools of 2026-12-27 - NOT RUN

**Tracked as GitHub issue [#2339](https://github.com/Ajmalpshaik/Heron-AI/issues/2339) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** four new tools and seven wider ones, written with no Revit. The code compiles on every release, and nothing else is known
of it. **Nothing here has run in a model, and nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UG14 needs Revit 2020. The proof plans of the four
new tools are in
[`tools/jobs/views-crop-reference-lines-displace-scratch-2026-12-27.yaml`](../../tools/jobs/views-crop-reference-lines-displace-scratch-2026-12-27.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| | *FIND_VIEWS version 4, SELECT_VIEW_TEMPLATES version 2, DESCRIBE_ELEMENTS version 2* (#2148) | |
| **UG1** | **A view's name and id together.** List the floor plans, then the view templates; select a viewport or a tag in a view and describe it | Each name stands beside its own id, and both are the ones Revit shows. The older answers read as before. In a model with more than 100 views: 100 lines, and the first finding says how many are not listed and how to ask for fewer. |
| | *REPORT_VIEW_FILTERS version 9, REPORT_CATEGORY_OVERRIDES version 10* (#2170) | |
| **UG2** | **Several views in one call.** Two plans with different filters: `view=` both names with a comma; the same with `viewName=`; then a view whose own name holds a comma. Then `REPORT_CATEGORY_OVERRIDES`, which reads one view, with `view=` and with `viewName=` | Both views are reported, each under its name; each input name gives the same answer on both tools. **Must refuse:** two names that match nothing - each is said by name, never *no filters*. |
| | *DUPLICATE_VIEWS version 5* (#2167) | |
| **UG3** | **A view template copied and named.** One template with `newName=`; then a name another template has; then two templates with one name; then one template with `newName=` and a floor plan selected, no `duplicateOption` | First: one new template under that name, its settings those of the first. **Read the name again after Keep and write down whether it is the same**: the answer says that is not known. **Must refuse:** the name in use, and no copy is left. Third: two copies under Revit's own names, and it says the name was not used. Fourth: the template's copy has the name, and the plan is not copied. |
| | *APPLY_VIEW_FILTER version 5* (#2168) | |
| **UG4** | **Several filters on several views.** Two filters on three views, one of them with a template that holds its filters; then one Undo | Four pairs are done and the third view is named with its template. One Undo takes all four away. |
| **UG5** | **What must not change, and what must refuse.** One filter on one view, as version 4 was proved; then two filters with one name misspelt; then one filter on the Project View; then a template and a plan that follows it, with a filter that template refuses | First: the answer version 4 gave. **Must refuse:** the second - no view has a new filter - and the third, whose outcome reads *REFUSED*, not *NOTHING CHANGED*. Fourth: the plan is not told it has the refused filter. |
| | *ROTATE_VIEW_CROP, new* (#2191) | |
| **UG6** | **A plan's crop region turned.** A floor plan with its crop on: `angle=30`; then a second plan with `matchView=` the first; then `angle=straight`; then `angle=30` on a plan with its crop region hidden | The plan stands 30 degrees anti-clockwise, the elements did not move, the second stands the same way, then it is square again. Crop on or off and shown or hidden are as before. **Write down how the crop region was found**: this is the first thing to learn here. Then a crop with an edited shape and a callout of a plan: write down which way each goes, and whether the callout's box in its parent view turned too. |
| **UG7** | **What it must leave alone.** A plan with a scope box, a section, a 3D view, a view template; `angle=abc`; an angle and a view to match together; `matchView=` a view template | **Must refuse:** each with its own reason, and nothing turned. |
| **UG15** | **A dependent view turned. NOT KNOWN UNTIL RUN.** A plan with two dependent views: `angle=30` on one dependent; Undo; `angle=30` on the primary alone; Undo; `angle=30` on all three in one call | First: that dependent stands at 30, and the primary and the sister are read as standing as before. Second: the primary at 30, the dependents as before. Third: all three 30 degrees from where each stood, none of them 60. **Must refuse:** the first or the second, if Revit turns a view nobody named - each one that turned is named, and all stand as before. Write down which it was. |
| | *CREATE_REFERENCE_VIEW, new* (#2220) | |
| **UG8** | **A reference section and a reference callout** in a plan to an existing drafting view; double-click each head | Each opens the drafting view. No new view in the Project Browser. |
| **UG9** | **A reference elevation** in a plan to an existing elevation | One mark that opens it. Write down which way its arrow points and what Revit lists for it. It counts as one mark: never *2 new mark(s)*, and no *NOT READ* when the mark is right. |
| **UG10** | **What it must refuse.** A reference section to a floor plan; a callout to a plan with its crop off; an elevation mark in a section; two points at one place; a section in a 1:100 plan from `12,4.5` to `18,4.5`, metres typed for millimetres; a reference elevation to a schedule | **Must refuse:** the last in Revit's own words, the others before anything is drawn. No empty elevation mark is left. |
| | *CONVERT_LINES, new* (#2221) | |
| **UG11** | **Model lines to detail lines and back.** Three model lines in a plan, one on a slope; then the detail lines back to model | The first way, they show in that plan only, and the sloped one is said to be drawn shorter. The line styles are the same, or the change is said. The answer says the model lines are gone from every other view; look at a 3D view. **Write down** if a plain line is left out because something hangs on it although nothing was drawn on it. |
| **UG12** | **What it must leave alone.** A room separation line, a model line with a dimension on it, a pinned one, one in a group; one on another level that the plan does not show; a line inside a link; a detail line in a drafting view to model; a 3D view to detail | **Must refuse:** each with its own reason. The room is still closed and the dimension is still there. |
| | *DISPLACE_ELEMENTS, new* (#2222) | |
| **UG13** | **An exploded view.** Two pieces of equipment, `offset=0,0,3000` in a 3D view; the same with 5000; a wall with a door; then `putBack=these` for one and `putBack=all`, with a tag and a path line drawn by hand on one of them; then a displaced wall that gets a second door, displaced again | 3 m up, then 5 and not 8, in that view only; the door goes with its wall. Put back, each stands where it was and no element is gone; the path line that went is named. The second door does not go with its wall and is named; if it stands apart and is not named, write that down. **Must refuse:** a floor plan as the view; no offset; `offset=0,0,3`, metres typed for millimetres; an offset and `putBack` together; an element inside a link. |
| | *Revit 2020* | |
| **UG14** | **The oldest release.** UG1 to UG4; `ROTATE_VIEW_CROP` with 30; a reference section; one model line to a detail line; one element displaced and put back. Then `ROTATE_VIEW_CROP` on a section | The first ones as on 2024. **Must refuse:** the last, naming the section mark as the thing to turn. |
