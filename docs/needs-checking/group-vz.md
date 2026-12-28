# Needs checking — Group VZ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VZ - a 3D view's picture that shows the building, a room by its name or its number, a move that never takes the view for a link, a picture round a tag, and the words of a box that stopped a job, repaired on 2026-12-28 - NOT RUN

**Tracked as GitHub issue [#2707](https://github.com/Ajmalpshaik/Heron-AI/issues/2707) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** six faults of the add-in itself, seen on Revit 2024 or found by reading: rows [5b-3110](../fragment-issues/row-5b-3110.md),
[5b-3111](../fragment-issues/row-5b-3111.md),
[5b-3071](../fragment-issues/row-5b-3071.md), [5b-2613](../fragment-issues/row-5b-2613.md), [5b-2428](../fragment-issues/row-5b-2428.md) and
[5b-2363](../fragment-issues/row-5b-2363.md). Repaired by a session with no Revit.

**What was checked without Revit:** the add-in compiles for Revit 2020 to 2027, and the rules that need no Revit run in their own test hosts.
**Nothing here is a proof.**

**Where:** a scratch project, nothing saved, with this add-in installed and Revit started again. Revit 2024 first, then 2020.

| ID | Do this | Pass looks like |
|---|---|---|
| | *A 3D view's picture* | |
| **VZ1** | A 3D view with a section box round a building, with Scope Boxes switched on in the view and scope boxes standing far from it: `revit_view_image` with its name | The building fills the picture. The note names each scope box as not drawn, and any level or grid that went too. In Revit the view still shows them. **Write down** if the picture was cut, or the building is small and coarse: then hiding one scope box did not do it, and the whole category must be switched off |
| **VZ2** | A camera view: `revit_view_image` with its name. Look at the picture beside the view on the screen | The camera's window fills the picture and nothing of it is missing. **Write down** what the note says: only a cut, or also what was left out. That tells what stretches a camera's picture, which is not known |
| **VZ3** | A 3D view with its crop on, tight round part of the building, not a camera | The picture has the crop's shape, and nothing past the crop is in it |
| **VZ4** | *Must stay as it was:* a 3D view whose building already fills the picture, level lines and a scope box round it | The same picture as before, the levels and the scope box still drawn, no note |
| **VZ5** | VZ1 again with a temporary isolate on in the view; and with Heron stopped | A picture both times. The note says why nothing was left out, and that the picture may hold more. The isolate is still on afterwards |
| **VZ6** | After VZ1 to VZ5: the 3D Views in the Project Browser, and Undo | No new view, and nothing of Heron's to undo |
| **VZ7** | VZ1 with Scope Boxes off in the view and Levels on, the building far from the levels' lines | The building fills the picture. **Write down** whether the levels are named: that tells whether they stretch a picture alone, which was not tried |
| | *A room by its name or its number* | |
| **VZ8** | `FILTER_ELEMENTS_IN_ROOM` with the room typed as its name alone, its number alone, its name and number, and its id; only one room has each | The same room and the same count all four times |
| **VZ9** | *Must be refused:* a name that two rooms on two levels have | Refused, and nothing read. Both are listed, each with its number, its level and its id. Typing one of those numbers, or ids, then works |
| **VZ10** | *Must be refused:* a room and a space of one name and one number, asked by that number | Refused: one is called a room, the other a space, and the id is asked for |
| | *Only things inside a link picked (Revit 2023 or later)* | |
| **VZ11** | *Must be refused:* Tab-pick one duct inside a link, then `revit_preview_move` of Ducts, 100 mm up | Refused: it names the link and says 1 element. No count of this model's ducts is offered |
| **VZ12** | Clear the selection and ask the same move; then pick two ducts of this model and ask it | First the ducts of the active view, then 2 selected ducts, both as before |
| **VZ13** | *Must be refused:* the linked duct picked again, a tool that takes one element, typed `selected`; and one that takes `elementIds`, typed `selected` | Both refused, naming the link. Neither says that nothing is selected |
| **VZ14** | VZ11 on Revit 2020 to 2022, in a model that has a link | The active view's ducts are offered, and the first line says that Revit cannot tell whether something in a link is picked |
| | *A picture round a tag* | |
| **VZ15** | A duct tagged in a floor plan: `revit_view_image` with the plan and `around=<the tag's id>` | A picture with the tag's words and the duct in it. The note says it is round the tag's head and what it tags, by id - or nothing, if Revit gives this tag a box |
| **VZ16** | The same round a room tag, round a tag on something inside a link, and round a room tag on a linked room | The tag's words are in every picture. For the two linked ones the note says it is not round what is tagged, and the picture is not of the whole link |
| **VZ17** | *Must be refused:* `around=<the id of a level>` | Refused as before: it is a datum. Nothing pictured |
| | *The words of a box that stops a job* | |
| **VZ18** | On a scratch copy, a job that made Revit open its own error box: `EDIT_FLOOR_BOUNDARY` moving an edge that a dimension measures. Watch the screen while it runs | **No box** (row 5b-3111). Refused, the floor as it was, and the reply quotes Revit's reason. **If a box does open, write it down:** the reply then says what Revit posted before it, which may be what it said, and those are the words Revit showed. If it says that the words are not known, Revit does not raise its event there |
| **VZ19** | The same edit made by hand, no Heron job running | Revit's box opens and waits for a click, as always. Heron answers nothing |
| **VZ20** | *Must stay as it was:* a job that Revit warns about and that is kept, and one that Revit refuses with an error and no box | The first is kept with its warning quoted, the second refused with the error quoted. Neither says that a box was shown |
| | *An edit mode Revit refuses* | |
| **VZ21** | *Must be refused, for that wall alone:* `SHAPE_WALL_TOPS_TO_ROOF` on two walls, one of which a dimension or a join makes Revit refuse | No box. The good wall is shaped and kept; the other is as it was and is named. Its reason may say only that the profile has no corner there |
| **VZ22** | *Must stay as it was:* a stair, a landing and a floor outline that Revit takes; and an ordinary tool Revit refuses with an error | The three are made, with the same words as before. The refusal quotes Revit's error in the same words as before |
