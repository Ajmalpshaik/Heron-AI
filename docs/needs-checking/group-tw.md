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
| ~~**TW5**~~ | `PLACE_ROOMS` version 6: three rooms, the second name left empty | The third room gets the third name; the second keeps Revit's own |
| ~~**TW6**~~ | `RENUMBER_SEQUENTIAL` version 4: number three rooms 101 to 103 where another room is already 102 | The rooms are numbered and room 102's double is named with both ids. **Negative:** the same number twice in the list you give - refused |
| **TW7** | `CENTER_ROOM_TAGS` version 2 and `REMOVE_TAGS` version 2: a 1.2 m corridor round two sides of a block; then remove room, space and area tags | The tag is inside the corridor; the three kinds of tag go. **Negative:** hand `REMOVE_TAGS` a duct - refused |
| **TW8** | `REPORT_TAGS_AND_TARGETS` version 3 and `REPORT_DOOR_ROOM_LINKS` version 4: a view with room tags; a door in a model of two phases | Room, space and area tags are listed, one with no room as orphan; the door's rooms are those of its own phase |
| **TW9** | `FORCE_TAG_LEADER_LSHAPE` version 3: a tag on a unit and one on a duct | Both bent and counted as done; the shoulder points at the element |
| **TW10** | `REPORT_CATEGORY_OVERRIDES` version 7 and `REPORT_BROWSER_ORGANIZATION` version 3 (Revit 2026): a category with only a cut line weight changed; a browser sorted into folders | The category is listed; the folder's parameter is named. **Negative:** a view with nothing changed says none |
| **TW11** | `REPOINT_VIEW_REFERENCE` version 2: two marks, one that cannot be moved to the new view | One moved; the other named with a reason |
| **TW12** | `CREATE_WORKSET_3D_VIEWS` version 3: a 3D view type whose template holds worksets | The views that do not isolate are named in the reply |
| **TW13** | `INSERT_VIEWS_FROM_FILE` version 2 with a cloud model in front | It runs; the file and the views are named |
| **TW14** | `EDIT_REVISION_NUMBERING_SEQUENCE`: only a new name given | Only the name changes, and nothing is refused as missing |

**TW5 to TW8 run 2026-12-27, Revit 2024 (build 24.3.50.51, add-in 0.5.0.0), session 17984, on a scratch copy of Autodesk's Snowdon Towers Architectural sample, on a contributor's PC.** Every change ran inside a transaction group that Revit rolled back. Nothing here is signed.

- **TW5 - PASS, on AREAS.** The row says rooms, but `PLACE_ROOMS` 6 takes names for areas only and its card says it refuses them for rooms. Three points in area plan L2, names `Office,,Store`, numbers `X1,,X3`: read back in the same run, the names were Office, *Area* (Revit's own) and Store, the numbers X1, X2 (Revit's own) and X3. Four names for three points: refused, nothing placed. **Not explained:** all three came back in `unbounded` with no Area value, although each point stood inside a closed loop of area boundary lines drawn in the same run.
- **TW6 - PASS.** Three rooms numbered P04 to P06 where room 830946 already held P05: `renumbered` 3, and *P05: written on 829712, and 1 other element(s) of the same category already had it - 830946*. Rooms 202 to 204 renumbered 202 to 204 with 202 listed twice: refused, `collisions` 202, `renumbered` 0; listed once, it ran.
- **TW7 - IN PART, WITH A FINDING.** `CENTER_ROOM_TAGS` 2 on all 361 elements of category Room Tags: `centred` 227, 13 of them in `interiorPointUsed`, 3 not room tags, and **131 in `refused` with no reason given** - [row 5b-2410](../fragment-issues/row-5b-2410.md). `REMOVE_TAGS` 2 on the room and area tags: 459 of 462 removed, the same 3 left and named; 142 doors: none removed, each named. **Still owed:** the 1.2 m corridor (the room was made, but its tag could not be handed on inside one rolled-back run), a space tag, and a duct for the negative.
- **TW8 - IN PART.** `REPORT_TAGS_AND_TARGETS` 3: *Rooms - L1 - Block 37* gave 4 tags, all in `spatialTags` with a target; *Longitudinal Section* gave none. `REPORT_DOOR_ROOM_LINKS` 4 on 142 doors: rooms on New Construction, none on Existing, where the sample has no rooms; a phase that does not exist is said, and New Construction used instead. **Still owed:** a space tag, an area tag, a tag with no room, and a door with rooms in both phases.

Nothing here signs or promotes anything.
