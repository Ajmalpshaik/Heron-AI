# Needs checking — Group TW

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TW - sheets, views, schedules, rooms and tags - BUILT, NOT RUN IN REVIT (2026-12-22)

**Tracked as GitHub issue [#2130](https://github.com/Ajmalpshaik/Heron-AI/issues/2130) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** everyday tools whose answer was short or wrong: a copied sheet with no views, a hidden mark that could never come back, a tag put outside its room.

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **Never run in a Revit, and nothing here is a proof.**

**Where:** Ajmal PS's PC, on a scratch copy or a sample model - never a working model. Revit 2024 unless a row names another release.

**First:** merge, build and reinstall the add-in, close Revit and open it again (row 1 of [Group TT](group-tt.md)).

| ID | Do this | Pass looks like |
|---|---|---|
| **TW1** | `CREATE_SHEETS` version 7: copy a sheet WITH its views (Revit 2023 or later) | The new sheet has the views. **Negative:** on Revit 2020 it is refused in words and no sheet is made |
| **TW2** | `PLACE_VIEW_ON_SHEET` version 6: a panel schedule on a sheet, then the same one on a second sheet | It is placed, and which corner the point is is written down; if Revit will not take the second, the first sheet is named |
| **TW3** | `SET_VIEW_UNDERLAY` version 2 (needs the new add-in): *turn the underlay off*, then set one level | Off, and read back; then on. **Negative:** a level name that is not there - refused, nothing changed |
| **TW4** | `SET_SECTION_MARK_VISIBILITY` version 2: hide five section marks, then bring them back | All five come back |
| **TW5** | `PLACE_ROOMS` version 6: three rooms, the second name left empty | The third room gets the third name; the second keeps Revit's own |
| **TW6** | `RENUMBER_SEQUENTIAL` version 4: number three rooms 101 to 103 where another room is already 102 | The rooms are numbered and room 102's double is named with both ids. **Negative:** the same number twice in the list you give - refused |
| **TW7** | `CENTER_ROOM_TAGS` version 2 and `REMOVE_TAGS` version 2: a 1.2 m corridor round two sides of a block; then remove room, space and area tags | The tag is inside the corridor; the three kinds of tag go. **Negative:** hand `REMOVE_TAGS` a duct - refused |
| **TW8** | `REPORT_TAGS_AND_TARGETS` version 3 and `REPORT_DOOR_ROOM_LINKS` version 4: a view with room tags; a door in a model of two phases | Room, space and area tags are listed, one with no room as orphan; the door's rooms are those of its own phase |
| **TW9** | `FORCE_TAG_LEADER_LSHAPE` version 3: a tag on a unit and one on a duct | Both bent and counted as done; the shoulder points at the element |
| **TW10** | `REPORT_CATEGORY_OVERRIDES` version 7 and `REPORT_BROWSER_ORGANIZATION` version 3 (Revit 2026): a category with only a cut line weight changed; a browser sorted into folders | The category is listed; the folder's parameter is named. **Negative:** a view with nothing changed says none |
| **TW11** | `REPOINT_VIEW_REFERENCE` version 2: two marks, one that cannot be moved to the new view | One moved; the other named with a reason |
| **TW12** | `CREATE_WORKSET_3D_VIEWS` version 3: a 3D view type whose template holds worksets | The views that do not isolate are named in the reply |
| **TW13** | `INSERT_VIEWS_FROM_FILE` version 2 with a cloud model in front | It runs; the file and the views are named |
| **TW14** | `EDIT_REVISION_NUMBERING_SEQUENCE`: only a new name given | Only the name changes, and nothing is refused as missing |

Nothing here signs or promotes anything.
