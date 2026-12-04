# Needs checking — Group RQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RQ - a family's pictures: a scale fitted to the frame for thin edges, an elevation framed on its forms, and the side a 3D picture looks from - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1638](https://github.com/Ajmalpshaik/Heron-AI/issues/1638) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2099](../fragment-issues/row-5b-2099.md), GitHub issue
[#1553](https://github.com/Ajmalpshaik/Heron-AI/issues/1553) - on Revit 2020, 2026-11-29, every `revit_view_image` of
two new mechanical equipment families drew each edge as a very thick outline, so bolts, fins and fan blades vanished;
the `Front` elevation was pictured at its whole view extent, the 780 mm pump a few pixels high; and the temporary 3D
view of `elements=` always looked from the same corner, so the service face was never seen. Worked in a cloud
container with no Revit. **What changed:**

| Change | Files | Checks |
|---|---|---|
| **In a family only**, every temporary view Heron makes for a picture - the 3D view of `elements=`, the copy `around` crops - is set to the finest common scale (1:1, 1:2, 1:5, 1:10, 1:20, 1:25, 1:50, 1:100 ... 1:5000) that draws its frame at 250 mm or under on paper. The reply sends `fitScale`; the chat is told *"Drawn at 1:10, a scale fitted to the frame ..."*. **This is the row's first suspect, not a proven cause:** a line's weight is a paper thickness at the view's scale, so a small family in a view at a building's scale, fitted to 1280 px, has its edges blown up with it. A project's pictures, and every named view, are unchanged | `HeronPicture.cs` (`FitScale`), `RevitCapture.cs` (`FitScale`, `OfElements`, `OfRegion`), `mcp/server/heron_inventory.py` | RQ1, RQ2 |
| `around` (row 5b-1710) now takes an **elevation or a section** as well as a plan: a temporary copy is cropped round the elements given - all eight corners of their box, so the height is in - and pictured; the view itself is never changed. A box in mm is still for a plan only, and refused for anything else. The chat's words say *"copy of the view"* for an elevation, *"copy of the plan"* for a plan, as before | `RevitCapture.cs` (`OfRegion`, `CropTo`), `mcp/server/heron_inventory.py` | RQ3, RQ4 |
| `side` - front, back, left, right, front-left, front-right, back-left or back-right, the family's own faces (Front looks from -Y, Right from +X) - turns the temporary 3D view of `elements=` to look from that side, down at Revit's isometric angle (a corner is exactly (1, 1, 1)), by `View3D.SetOrientation`. Empty keeps Revit's own isometric. Refused with no `elements`, and refused for a word that is not a side; a side Revit will not take ends the picture, said. The reply sends `side` (*"default"* when none); the chat's first line says *"looking from the front-right"* | `HeronPicture.cs` (`SideKey`, `SideView`), `RevitCapture.cs` (`Capture`, `LookFrom`), `mcp/server/heron_inventory.py`, `mcp/server/heron_failure.py` | RQ5, RQ6 |

Proved without Revit: the scale, the side words and the directions run in `tests/Heron.Picture.TestHost`
(`tests/test_picture_fit.py`, which also reads the Revit half as text - on the code before the change its new checks
fail and the host does not build); the chat's words run in `tests/test_mcp_serves.py` against a stand-in Revit. The
add-in compiles on 2020 to 2027 (`tools/check-compile.py`) and every member it calls is in every release
(`tools/check-api-surface.py`), 2026-12-03. The family method's Stage 10 E now tells the chat to give `around=` with
an elevation and `side=` with the quick look. No fragment card changed, so no proof went stale. **Nothing here has
run in Revit.**

**Where:** Revit 2020 on the owner's Windows PC first - where the row was seen - then RQ1 and RQ5 again on Revit 2024.
The add-in built from the branch that made this group, or `main` once it merges (`python tools/heron-ready.py`).
**Scratch copies only**, in `%TEMP%\heron-work\rq`: a small Mechanical Equipment family with small parts (the row's
pump, about 780 mm, or any family under about 1 m with bolts, fins or a grille), and a project copy with ducts. Every
picture is a read - its group is always rolled back - so Revit's Undo list gains nothing; read the document name on
every reply. **Keep the pictures**: one before (main before this change, or the field report's) and one after, of the
same family, side by side.

| ID | Do this | Pass looks like |
|---|---|---|
| **RQ1** | **LOCAL, Revit 2020. Thin edges in a family.** In a chat, `REPORT_FAMILY_FORMS` for the family's solids, then `revit_view_image` `elements` = those ids. Then the same with `view` = *Front*, `around` = the same ids | Both replies say *"Drawn at 1:N"* (write N down - the pump's frame should give 1:10). In both pictures the edges are thin lines and the small parts - bolts, fins, grille bars - can be told apart; write down roughly how many pixels wide an edge is, before and after. **FAIL:** the edges are as thick as before at the fitted scale - the scale was not the cause. Write down the view's visual style and the scale the reply named, and record a new row for the next suspect (the visual style's edges, or the export settings); the side and framing checks below still stand **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Add-in change only (fdfc892, 2026-12-03); no fragment card is involved and there is no recorded run of any kind. Unchanged. |
| **RQ2** | **LOCAL, Revit 2020. Negative - a project and a named view are unchanged.** In the project copy, `revit_view_image` `elements` = three ducts' ids. In the family, `view` = *View 1* | Neither reply has a *"Drawn at"* line or `fitScale`; the duct picture is as it was before this change (a floor over the ducts still hidden and named, row 5b-1328), and View 1 is pictured as it stands - its own scale in its Properties unchanged after. **FAIL:** a *"Drawn at"* line in a project, or View 1's scale changed **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Add-in change only (fdfc892, 2026-12-03); no fragment card is involved and there is no recorded run of any kind. Unchanged. |
| **RQ3** | **LOCAL, Revit 2020. An elevation framed on the family.** In the family, `revit_view_image` `view` = *Front*, `around` = the main forms' ids | *"A picture of a region of 'Front' (Elevation) ... from a temporary copy of the view cropped to it"*; the family fills most of the picture with a margin round it, not a few pixels in the view's extent. After: no *"Front Copy 1"* (or similar) under Elevations in the Project Browser, *Front*'s own crop as it was, and *"The view itself was not changed."*. Then `view` = *Right*, the same ids: the right side framed the same way **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Add-in change only (fdfc892, 2026-12-03); no fragment card is involved and there is no recorded run of any kind. Unchanged. |
| **RQ4** | **LOCAL, Revit 2020. Negative - what a region still refuses.** `view` = *Front*, `around` = *0,0;1000,1000*; then `view` = *View 1*, `around` = one form's id; then in the project, a floor plan with `around` = two ducts' ids | The box on *Front* is refused *"A box in mm frames a plan, and 'Front' is a Elevation ..."*; *View 1* is refused *"... a region is pictured from a plan, an elevation or a section"*; nothing pictured, nothing made. The floor plan's region is pictured exactly as [Group OD](group-od.md) says - *"copy of the plan"*, its model-position line as before. **FAIL:** a picture for either refusal, or a plan region worded or cropped differently from before **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Add-in change only (fdfc892, 2026-12-03); no fragment card is involved and there is no recorded run of any kind. Unchanged. |
| **RQ5** | **LOCAL, Revit 2020. The side a 3D picture looks from.** In the family, `elements` = the main forms' ids with `side` = *front*; then *front-right*; then *back* | Each first line says *"... in a temporary 3D view looking from the front"* (then *front-right*, *back*). *front* shows the face the *Front* elevation shows - the pump's or unit's service face - seen from slightly above; *front-right* shows that face and the +X side; *back* shows the opposite face. Write down which face each picture shows. **FAIL:** a picture from another side than named - write down which - or a *"Revit would not turn the temporary 3D view"* refusal (write down its message) **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Add-in change only (fdfc892, 2026-12-03); no fragment card is involved and there is no recorded run of any kind. Unchanged. |
| **RQ6** | **LOCAL, Revit 2020. Negative - a side that is not one, a side with no elements, and no side.** `elements` = the same ids with `side` = *top*; then `view` = *View 1* with `side` = *front*; then `elements` = the same ids and no `side` | *top* is refused *"'top' is not a side ..."* and nothing is pictured; the second is refused before Revit is asked, *"`side` turns the temporary 3D view of `elements`"*; the third has no *"looking from"* in its first line and looks from Revit's own isometric corner - **write down which corner** (the row says +X +Y, read from a picture and never checked). **FAIL:** any picture for the first two **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Add-in change only (fdfc892, 2026-12-03); no fragment card is involved and there is no recorded run of any kind. Unchanged. |

**After RQ1 to RQ6 pass**, row 5b-2099 is closed; if RQ1 fails, the framing and side still stand and the thick edges
become a row of their own.
