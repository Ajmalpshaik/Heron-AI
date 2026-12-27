# Needs checking — Group RO

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group RO - checks left owed by rows closed or answered in the 2026-12-01 tidy: a real chat's instructions, a camera view in a family, and six open questions from the duplicate merges (2026-12-01)

Tracked as GitHub issue [#1808](https://github.com/Ajmalpshaik/Heron-AI/issues/1808) since 2026-12-04: check RO3 - tick it there.

Tracked as GitHub issue [#1808](https://github.com/Ajmalpshaik/Heron-AI/issues/1808) since 2026-12-04: check RO4 - tick it there.

Tracked as GitHub issue [#1808](https://github.com/Ajmalpshaik/Heron-AI/issues/1808) since 2026-12-04: check RO5 - tick it there.

Tracked as GitHub issue [#1808](https://github.com/Ajmalpshaik/Heron-AI/issues/1808) since 2026-12-04: check RO6 - tick it there.

Tracked as GitHub issue [#1808](https://github.com/Ajmalpshaik/Heron-AI/issues/1808) since 2026-12-04: check RO7 - tick it there.

Tracked as GitHub issue [#1808](https://github.com/Ajmalpshaik/Heron-AI/issues/1808) since 2026-12-04: check RO8 - tick it there.

Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-12-04: check RO2 - tick it there.

**Tracked as GitHub issues [#1497](https://github.com/Ajmalpshaik/Heron-AI/issues/1497) (RO1), [#1070](https://github.com/Ajmalpshaik/Heron-AI/issues/1070) (RO2) and [#1808](https://github.com/Ajmalpshaik/Heron-AI/issues/1808) (RO3 to RO8 - under [#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950) from 2026-12-01 to 2026-12-04, moved when rows 5b-1363 and 5b-1365 closed)** - each check is owed under the issue its line names; tick it there when it is done. Every result stays in this file. **2026-12-04 ([row 5b-2156](../fragment-issues/row-5b-2156.md)):** RO1 passed and is struck, so #1497 being closed leaves nothing owed; #1070 was closed with RO2 still owed, so RO2 is held by [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) now, as the line above says.

**Why:** three rows were found done in code or answered by the owner, with one Revit or PC check still owed that lived only in a row's state cell. The cell is where nobody looks for a run, so each is written here as a check with a pass. **Written in a cloud container with no Revit; what ran since is in the results below.**

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RO1**~~ | *Issue [#1497](https://github.com/Ajmalpshaik/Heron-AI/issues/1497), [row 5b-2080](../fragment-issues/row-5b-2080.md) - LOCAL, the owner's Windows PC, Claude Code in the desktop app.* The code fix is on main (`79162c8f`): `host.chat` is shortened to fit Claude Code's 4,096-character cap. Quit and start the Claude app again so the chat is served the new text, open a NEW chat in the Heron folder, and ask it to repeat the instructions Heron gave it, ending with its last sentence. | The instructions arrive whole - they end with Article 27's last sentence (*"Never present a partial result as complete."*) and carry **no** `[truncated]`; Articles 12c, 14 and 27 are all there. **Negative:** none to run - read the end of the text, and write down the Claude Code version. If it ends cut, write down the character it stops at **PASSED 2026-12-03 - Windows 11, the owner's laptop, the Claude desktop app running Claude Code 2.1.334 (the `claude.exe` the app started, read from its process path), Heron main `0e055742`.** A NEW chat was opened in the Heron folder (local session *ro1-chat-rules*, started from the parent session) and reported its own `## heron` section: it ends with Article 27's last sentence *"Never present a partial result as complete."*, holds NO `[truncated]` (the Blender and autocad sections of the same prompt do carry one), and Articles 12c, 14 and 27 are all there, with 7, 8, 9, 10, 12, 12a and 12b; its own estimate of the length was about 4,000 characters. The parent session's own prompt, started earlier the same morning from the folder at `98c91421`, which already held the fix `79162c8f`, ends with the same sentence and no `[truncated]`. The app was NOT quit and restarted for this run: each chat starts its own Heron server from the folder, so the new chat was served the fixed text without it. One more thing seen, not a failure of this check: in the new chat the `heron` server was still connecting when the prompt was built, and its section arrived in a later update to the prompt - whole. |
| **RO2** | *Issue [#1070](https://github.com/Ajmalpshaik/Heron-AI/issues/1070), [row 5b-1860](../fragment-issues/row-5b-1860.md) - Revit, a scratch family.* The owner answered 2026-11-26: *"new view is fine"* ([D-204](../decisions/D-204.md) records his answers of that day) - the family method keeps making a new perspective view, and `View 1` and every isometric view stay refused. Owed: `FRAME_ELEMENTS_IN_CAMERA` (PROVEN, version 8) has never been run in a family document - its proof ran on a project. In a scratch family (a Generic Model with one solid) run it on the solid with a camera angle, then try it on `View 1`. | **Positive:** a NEW perspective view is made, named, with the solid in frame, and the eye height and phase are read without a refusal. **Negative:** asked to turn `View 1` (isometric) it is refused with nothing changed, and `View 1` is as it was. Write down the Revit release, the family, and what the card says it took the eye height and phase from in a family |
| **RO3** | *Issue [#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950), [row 5b-1365](../fragment-issues-archive/reading-defects-5b-1351-1375.md#row-5b-1365), question 1 - Revit.* Which phase does `NewRoom(Level, UV)` give? Create a room by level and point in a project with two phases, with the active view on the later one, and read the room's Phase. | The phase the room is given is written down - the view's phase, the last phase, or another. If it is not the phase the Heron card that creates rooms assumes, that is a new row |
| **RO4** | *Row 5b-1365, question 2 - Revit.* Where does a structural column's height land when it is placed from a point? Place a structural column at a point on a level with the tool's default height, and read its Base Level, Top Level, and both offsets. | The two levels and two offsets are written down, with the height in mm that results. A height different from what the card reports is a new row |
| **RO5** | *Row 5b-1365, question 3 - Revit.* Does Fine detail move `measure-element-volume`'s numbers? Measure the volume of one wall with a layered finish and one family instance in a view at Coarse, then at Fine. | The two sets of volumes are written down side by side. Equal: the view's detail level does not matter. Different: write down by how much, and that the card must set the detail level before it measures |
| ~~**RO6**~~ | *Row 5b-1365, question 4 - Revit.* Does `ROOM_PHASE_ID` read on rooms? Read that built-in parameter on three rooms through a Heron read of element parameters. | Each room answers with a phase id, or the parameter is reported absent - write down which. If absent, a card that reads it is wrong for rooms |
| ~~**RO7**~~ | *Row 5b-1365, question 5 - Revit.* Can a view-template copy be renamed in the same step? Run the merged `duplicate-views` on a view template with a new name given at once. | Either the copy comes out with the new name in one step, or it is refused with Revit's own words - write down which |
| **RO8** | *Row 5b-1365, question 6 - Revit.* Are empty categories really off by default? In a project with a category that holds no elements, open a view's Visibility/Graphics and list the categories Heron's own read of categories reports for it; compare the two. (The row names no card: write down which Heron tool was used.) | Write down which categories are on and off by default, and whether the empty one is among the off. If it is on, the words *off by default* are wrong |

Questions 1 to 6 of RO3 to RO8 are the six *NEEDS REAL REVIT* questions of [row 5b-1365](../fragment-issues-archive/reading-defects-5b-1351-1375.md#row-5b-1365), in the order that row lists them. Each is a question of fact about Revit, not a proof of a card; the answer goes in the card's words if it differs from what the card says.

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit (J10, issue #987). Nothing here was run.* **RO2** only, of this group, belongs to #987. `frame-elements-in-camera` is PROVEN (v8) on a project, so this is a chat run, not a job file.

Any Revit release (write it down). New scratch family from *Metric Generic Model*, one extrusion, saved under `%TEMP%\heron-work`. Ask to Keep **ON**.

1. Select the solid: *"make a camera view of this from the south-east, looking down 30 degrees"*. **Pass:** a NEW perspective view, named in the reply, the solid in frame; the reply says where it took eye height and phase from, no refusal. Look, then Discard. **Write down** the release, the family and those two sources.
2. *"turn View 1 into a camera on this solid"*. **Pass:** refused, nothing changed, `View 1` as it was. **Fail:** `View 1` changed.

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| RO3 | **Part.** `PLACE_ROOMS` refuses without a phase; a room placed in New Construction reads that phase | what `NewRoom` gives on its own, in a project with two phases and the later one in the view |
| RO4 | **Part, PASS.** A column at a point on the first level, no top level given, stands from 0 to 3600 mm, that level to the next | its two levels and two offsets, which Heron cannot read by name: [row 5b-2418](../fragment-issues/row-5b-2418.md) |
| RO5 | **Answered another way.** `MEASURE_ELEMENT_VOLUME` always reads at Fine and says so, so a view's detail does not matter to it | the two volumes side by side |
| RO6 | **Written down.** *Phase* reads on three rooms; the built-in's own name, `ROOM_PHASE_ID`, reads absent | - |
| RO7 | **Written down.** A template copied and renamed in one step reads back under the new name | - |

Nothing here signs or promotes anything.
