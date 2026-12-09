# Needs checking — Group JI

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-24 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group JI - curtain panels changed by where they sit on one wall - a row, a column, a floor line: `SET_CURTAIN_PANEL_TYPE` version 1 (2026-10-28)

**Tracked as GitHub issue [#994](https://github.com/Ajmalpshaik/Heron-AI/issues/994) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `set-curtain-panel-type` is PROVEN at version 1 and has not moved (proof 2026-11-02, Snowdon Towers Sample Architectural, Revit 2024). JI13 asked for JI2 on Revit 2024 and is struck on that proof; the rig and every other case here were Revit 2020 and were not run.

A new card, [`set-curtain-panel-type`](../../brain/fragments/set-curtain-panel-type/fragment.yaml),
written in a cloud session for the modeller's *"change the bottom row of panels on this curtain wall to
solid panels"*, *"put spandrel panels on every floor line"* and *"change panel type in the second
column"*. Nothing in the library changed a curtain panel by its place on a wall: the
[curtain-wall skill](../../brain/skills/curtain-wall.yaml) listed the panel type as NOT YET, and
`SET_CURTAIN_WALL_GRID`'s routing said nothing did. One selected panel was already served -
`CHANGE_ELEMENT_TYPE` (PROVEN) made three panels into doors on 2026-10-13
([building-shell](../../brain/skills/building-shell.yaml), step 9) - so this card takes the curtain
wall ITSELF selected and refuses a selection of panels, naming that card. The refusal is also a guard:
*"make these curtain panels glazed"* landing here cannot change every panel of the wall.

**The modeller's two selected-panel sentences are not declared anywhere, and JI12 is why.** Declared on
`CHANGE_ELEMENT_TYPE` (card text only), they moved its vector from nearness #4 to #5 for
[`tests/test_routing_phrases.py`](../../tests/test_routing_phrases.py)'s guarded question *"read the
thermal U value of every floor type and roof type"* - an exact tie, 0.0316 against 0.0316, on the base
tree - and the question reached `SET_MATERIAL_PROPERTIES`, a write. Declaring the question on
`REPORT_SPACE_ENVELOPE` instead is the repair the test names, but it asks for the sentence to move from
the test's QUESTIONS table to its DECLARED one: a test edit, which is the owner's. Both were undone.
Undeclared, the two sentences reach this card on the cloud's backend, and are refused here.

**What Revit's API says.** Read with `tools/api-surface` on all eight releases, 2020 to 2027, on
2026-10-28: `CurtainGrid.ChangePanelType(Element, ElementType)` returning `Element`, `GetPanelIds`,
`GetUnlockedPanelIds`, `Panel.FindHostPanel` and every other member the card calls carry one signature
on every release. `RevitAPI.xml` (the Nice3point 2024 package) says that on a curtain wall the new type
may be a `PanelType` or a `WallType` - so a basic wall can be the infill - and on a curtain system only
a `PanelType`; it names `ArgumentException` (the type cannot be used for the panel) and
`InvalidOperationException` (the change failed).

**What is done and what is not.** The card compiles for every release 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-28, in the cloud), and its three sentences reach it on this
container's backend. **Nothing has met a Revit.** `revit_change` refuses to keep a change from it until
JI14 is signed (D-117). Five things no reference settles, and each row below that runs one records it:

- that ChangePanelType changes a panel the wall's TYPE placed, which Revit shows pinned, without
  unpinning it - `CHANGE_ELEMENT_TYPE`'s `ChangeTypeId` did on 2026-10-13. `measured` counts the chosen
  panels Revit calls pinned and locked;
- that a curtain wall door type is a `PanelType` to the API - `measured` prints the class Revit gives
  the named type;
- that a door panel changes back to a glazed or solid one the same way;
- which changed panels come back with a new id (a panel becoming a wall cannot keep its own), and
  whether the wall's list of cells then names the wall or the panel it stands in for;
- that a panel's change needs its wall editable too - which is why a wall another user holds refuses
  the whole request.

**How rows and columns are counted** - read off the wall, never off Revit's U and V: row 1 is the
BOTTOM; column 1 is at the wall's START end, the end it was drawn from, and `layout` says whether that
is its left or right end seen from outside. A panel merged across a grid line is in both rows or
columns. A floor line is the row a level crosses; a level within 5 mm of a grid line crosses none and is
named.

**The rig (JI0).** The owner's Project1 house (Revit 2020, DefaultMetric), **saved** as *Heron JI
Panels.rvt* in `%TEMP%\heron-work\group-ji` - a run needs a saved model. The rolled-back rows build
their own wall inside the run: a 9000 mm by 3000 mm wall of *Curtain Wall: Curtain Wall 1* from
`0,60000,0` to `9000,60000,0` on *Level 1* (look in plan that this is clear of the house), its type
copied as *HERON CW PANEL PROOF*, the wall put on the copy, and the copy given a fixed 1500 mm grid both
ways - six columns of 1500 and two rows of 1500, twelve panels, derived in the card's
[cases](../../brain/fragments/set-curtain-panel-type/tests/cases.yaml).
[`tools/jobs/set-curtain-panel-type.yaml`](../../tools/jobs/set-curtain-panel-type.yaml) runs JI2 and
JI3. For JI1 the same wall is made BY HAND and saved: drawn, its type duplicated as *HERON CW PANEL
PROOF*, and Vertical and Horizontal Grid set to Fixed Distance 1500 in Type Properties.

| # | Run | Look for |
|---|---|---|
| **JI0** | The rig, by hand | Project1 saved as *Heron JI Panels.rvt*; nothing selected; Level 2's elevation read off an elevation view, for JI6 |
| **JI1** | *The kept run.* JI0's hand-made wall selected - the wall itself, Tab to it - an elevation of it in front; `panelTypeName=System Panel: Solid`, `whichPanels=bottom row` - once in the chat with *Ask to Keep* ON, on the owner's yes (`revit_change`) | Revit redraws the elevation with the bottom six panels solid and asks Keep or Discard. Keep: `changed` 6, `layout` 2 rows and 6 columns of 1500; one Ctrl+Z takes it back as one entry. Discard leaves nothing. A kept run is the positive half of the proof (D-120) |
| **JI2** | *The batch positive, rolled back.* The job file | `chosen` 6, `changed` 6, `differs` and `skipped` empty; `measured` Before 12 x *System Panel: Glazed* - the copy's own panel, read and not assumed - and After 6 x Glazed, 6 x Solid; the class Revit gives *System Panel: Solid*; the pinned and new-id counts written down here |
| **JI3** | *Negative.* The job file's second leg: the same request on a BASIC wall | `changed` 0, refused *"None of what is selected is a curtain wall"*, `layout` and `measured` empty |
| **JI4** | *A wall as the infill.* JI2 with `panelTypeName=Basic Wall: Generic - 200mm`, `whichPanels=top row` | `changed` 6; After 6 x *Basic Wall: Generic - 200mm*; how many came back with a new id - **not known** which |
| **JI5** | *Columns and one cell.* `whichPanels=column 2`, then `row 1 column 3` | `chosen` 2, then 1. In an elevation from outside, the changed column is the second from the end `layout` names as column 1's |
| **JI6** | *Floor lines.* JI2 with `height=6000` (four rows of 1500), `whichPanels=floor lines` | `layout` names each level crossing the wall and its row - Level 2 at 4000 mm in row 3 if JI0 read it so; a level at 3000 or 4500 reads *"is ON a grid line"* and adds nothing |
| **JI7** | *A curtain wall door, and back.* The owner loads a curtain wall door family first (`LOAD_FAMILY`, his call); `whichPanels=row 1 column 3` with that door type, then the same cell with *System Panel: Glazed* | `changed` 1 both times; `measured` names the class Revit gives the door type - **not known** whether `PanelType` |
| **JI8** | *Refusals.* `panelTypeName=HERON NO SUCH PANEL`; `whichPanels=row 3`; `row 1 column 7`; `diagonal`; `panelTypeName=Curtain Wall: Curtain Wall 1`; two curtain walls selected; ONE PANEL of JI1's wall selected instead of the wall | Each refused naming why - the panel *"1 curtain panel(s) are selected, not a curtain wall"*, naming `CHANGE_ELEMENT_TYPE` - - the first WITH the model's panel, door, window and wall types (and it corrects JI2's guess of *System Panel: Solid* if wrong); `changed` 0 every time |
| **JI9** | *Already so.* `panelTypeName=System Panel: Glazed`, `whichPanels=all` | `chosen` 12, `changed` 0, `alreadyThatType` 12 - not a refusal |
| **JI10** | *Pinned and new ids, read.* From JI1, JI2 and JI4's `measured` | Whether the type's own panels counted pinned, and whether they changed all the same; how many ids were new for a panel type and for a wall. Written here, then into the card's comments |
| **JI11** | *A shared model.* A central copy where another user holds one panel of the wall | That panel in `skipped` *"held by ..."*, the rest changed. **Needs two users** - NOT RUN until a central model is to hand |
| ~~**JI12**~~ | *Routing, on the PC's backend.* The three sentences; *"make these curtain panels glazed"* and *"swap the curtain panel to a door panel"*; *"which panel types are on this wall"*; and the paraphrases below | The three reach `SET_CURTAIN_PANEL_TYPE`; the question reaches a reader, `REPORT_CURTAIN_ELEMENTS`, never this write (D-86); `tests/test_routing_phrases.py` passes but for its two failures that were there before this card. **Measured through `find` on a private store on this container's trained model, 2026-10-28, with the card as committed:** the three, by identity, here; *"which panel types are on this wall"*, *"what curtain panel is this"* and *"draw a curtain wall"* at `REPORT_CURTAIN_ELEMENTS`; *"select all elements of type Curtain Wall"* at `REPORT_CURTAIN_WALL_TYPE`; *"read the thermal U value of every floor type and roof type"* at `REPORT_SPACE_ENVELOPE`. **OPEN:** the two selected-panel sentences, and *"change this panel to solid"*, reach this card, which refuses a selection of panels and names `CHANGE_ELEMENT_TYPE` - the owner decides whether the guarded thermal question moves to the test's DECLARED table so they can be declared there. And three questions I wrote to probe it - *"what panels are in the bottom row of this curtain wall"*, *"which panels on this curtain wall are solid"*, *"what type is the panel in the second column"* - reached this write. None is a sentence a modeller was recorded saying, so none was declared; no reader names a panel's type by its row or column yet **PASSED 2026-12-04 on the owner's laptop, no Revit - see the note at the end of this file.** |
| ~~**JI13**~~ | *Another release.* JI2 on Revit 2024 | The same answer **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `set-curtain-panel-type` v1 proof 2026-11-02, Snowdon Towers Sample Architectural, Revit 2024, rolled back: panels changed with a negative recorded. This is the card's own run on Revit 2024, the release this item asks for. |
| ~~**JI14**~~ | The signature, on the owner's word only, after JI1 to JI10 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept set-curtain-panel-type --by "Ajmal PS"` Struck… |

A row that fails stays open; nothing in a row changes to make it pass.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SET_CURTAIN_PANEL_TYPE` reads PROVEN on its card, at version 1 - its `proof` block is signed by Ajmal PS,
2026-11-02, on Snowdon Towers Sample Architectural (34,509 elements), Revit 2024, session 57392. So where this page
calls a card named here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date
as a statement about the card. Whether JI0 to JI14 were what that proof ran is NOT sorted here: for the owner.

**JI12, run 2026-12-04 night, the owner's laptop (Windows 11, Python 3.12.10), no Revit: `tools/score-routing.py --backend lexical` and `heron_lookup` called directly, on a detached worktree of origin/main at 69d25efb5 with a scratch `HERON_KNOWLEDGE`. Since D-203 lexical is the PC's one search, so this is the run these rows owed - PASSED.** The three declared sentences reach `SET_CURTAIN_PANEL_TYPE` by identity; *"make these curtain panels glazed"* and *"swap the curtain panel to a door panel"* reach it first by ranking; *"which panel types are on this wall"* reaches `REPORT_CURTAIN_ELEMENTS` by identity and *"what curtain panel is this"* reaches it first - no question reaches this write. *"draw a curtain wall"* lands on `REPORT_CURTAIN_WALL_TYPE` (a read). `test_routing_phrases.py` was not run on its own here; it is `ok` in the same night's clean `check-gaps` run on origin/main at c013e7987.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session (J11) with no Revit - **nothing below has been run.** Owed: JI0 to JI11.
`set-curtain-panel-type` is PROVEN at version 1 on Revit 2024 and has not moved, so these are Revit 2020 runs:
the batch with `--release 2020`, the rest rolled back by hand or through the chat. `try-once` refuses a PROVEN
card, so JI1's kept run goes through the chat with **Ask to Keep on**. Every command with `HERON_CLIENT_ID=heron-pc`
and `--session <pid>` when two Revits are open.

- **JI0 - by hand.** Make the rig as the text above says, *Heron JI Panels.rvt*; nothing selected; read Level 2's
  elevation off an elevation view. Then check the panel type name: select one panel of any curtain wall, read its
  Type Selector. If it is not *System Panel: Solid*, every `panelTypeName` below uses the name Revit shows.
- **JI2 and JI3 - the batch, Revit 2020.** [`tools/jobs/set-curtain-panel-type.yaml`](../../tools/jobs/set-curtain-panel-type.yaml)
  (version 1, the card's current one): `python tools/batch-prove.py tools/jobs/set-curtain-panel-type.yaml --release 2020 --dry-run`,
  then with `--session <pid>`. Dry run 2026-12-09: *1 job(s): 1 WOULD RUN*. **Pass/fail:** as the JI2 and JI3 rows.
  Sign only with `accept set-curtain-panel-type --release 2020`.
- **JI4, JI5, JI6, JI9 - rolled back, by hand.** Copy the `validate ...` line the dry run above prints, change
  `--out` to `"%TEMP%\heron-work\group-ji\<row>.json"` (so no proof draft is written), and change only:
  JI4 `whichPanels=top row` and `panelTypeName=Basic Wall: Generic - 200mm`; JI5 `whichPanels=column 2`, then
  `whichPanels=row 1 column 3`; JI6 `height=6000` and `whichPanels=floor lines`; JI9 `panelTypeName=System Panel: Glazed`
  and `whichPanels=all`. **Pass:** each row's *Look for*. **Fail:** any other count, or a change kept.
- **JI8 - refusals, rolled back.** The same line, one run each with the row's seven values. For the last case,
  select ONE panel of the JI0 wall (Tab to it) and type in the chat: *"change this curtain wall's bottom row to
  solid panels"*. **Pass:** each refused, `changed` 0, the panel case naming `CHANGE_ELEMENT_TYPE`.
- **JI1 - chat, Keep box.** Ask to Keep **on**. The JI0 wall selected (Tab to the wall itself), its elevation in
  front. Type: *"change the bottom row of panels on this curtain wall to System Panel: Solid"*. **Look at:** the
  elevation redraws with the six bottom panels solid. **Pass:** Keep - `changed` 6, `layout` 2 rows and 6 columns
  of 1500; one Ctrl+Z puts all six back. **Fail:** another row changed, or two Ctrl+Z needed.
- **JI7 - chat.** After JI1 is undone: load a curtain wall door family (the owner's choice). Select the wall and
  type: *"change the panel in row 1 column 3 to <the door type>"*, then *"change row 1 column 3 back to System Panel:
  Glazed"*. **Pass:** `changed` 1 both times; write down the class `measured` gives the door type.
- **JI10 - read only.** From JI1, JI2 and JI4's answers, write the pinned count and the new-id count here.
- **JI11 - needs two users.** NOT READY: no central model is named. Left owed.
- **Where a by-hand `validate` above has no `--negative-set`**, it stops after its first leg and asks you to arrange
  a negative and press Enter. These rows read the first leg only: press **Ctrl+C** there. `--write` without
  `--apply` rolls every leg back.
