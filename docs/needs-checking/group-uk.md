# Needs checking — Group UK

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UK - what a run on Revit 2024 found on 2026-12-27, repaired - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2367](https://github.com/Ajmalpshaik/Heron-AI/issues/2367) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each of these was seen in a real Revit 2024 and repaired the same day with no Revit. The code compiles and the
tests hold, and nothing else is known of the repairs but what the results at the end say. **Nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first. UK1 and UK2 once more on a release before
2023, where Revit has no call that unlocks a slot.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the scratch model.

| ID | Do this | Pass looks like |
|---|---|---|
| | *EDIT_PANEL_SCHEDULE version 2* ([row 5b-2424](../fragment-issues/row-5b-2424.md), [row 5b-2425](../fragment-issues/row-5b-2425.md)) | |
| **UK1** | **A spare put in and taken out.** `revit_change` `EDIT_PANEL_SCHEDULE`, `panelName=[LP-1]`, `edit=add spare`, `slots=[9]`; the same with `edit=remove spare`. Then `edit=add space` and `edit=remove space` on that slot. Then one Undo | Removed: *slot 9: was spare, locked, now empty*, and the schedule shows the slot empty. The space the same. One Undo brings the last one back, **locked as it was**: look at the lock in the schedule. |
| **UK2** | **A spare and a space moved.** Put a spare in slot 9, then `edit=move`, `slots=slot [9]`, `toSlot=[11]`. The same with a space | *The spare in slot 9: was in slot 9, now in slot 11*, unlocked for the move and locked again. Slot 9 is empty, slot 11 is a spare **and shows locked**, every other circuit is where it was. **Write down** whether Revit kept the lock on the empty slot, and what Revit says if it will not move a spare at all. |
| **UK3** | **A circuit somebody locked.** Lock a circuit by hand in the schedule, then `edit=move`, `slots=[5]`, `toSlot=[11]`; then `edit=unlock`, `slots=[5]`; the move again; then `edit=lock`, `slots=[11]`; then the lock again. Once with a three-pole circuit, one of its slots named | **Must refuse** the first: it names slot 5 and says to unlock it first, and the circuit is still there and still locked. The unlock, the move and the lock each count 1. The second lock counts 0, its report says *was locked already, left as it is*, and the outcome reads ROLLED BACK under *NOTHING CHANGED, SO NOTHING WAS KEPT*: Revit counted nothing to keep ([D-160](../decisions/D-160.md)). Three poles: any other slot that locked with it is named. |
| **UK4** | **A panel with no name.** Blank the *Panel Name* of a panel that has a schedule, then `edit=add spare`, `slots=first free` with `panelName=[a name no panel has]` | **Must refuse:** the names there are, then *1 panel(s) with a schedule carry no Panel Name (ids ...)* with that panel's id. Never *none* alone. |
| | *TAG_ELEMENTS_IN_VIEW version 8* ([row 5b-2426](../fragment-issues/row-5b-2426.md)) | |
| **UK5** | **The leader word.** Three untagged ducts selected: `revit_change` `TAG_ELEMENTS_IN_VIEW`, `view=[the plan]`, `leader=always`. Then `leader=yes`; Undo; `leader=straight`; Undo; `leader=no`; Undo; no `leader` line at all | **Must refuse** the first: the outcome reads REFUSED, *'always' is not a leader this knows*, and no tag is placed. *yes* and *straight*: a leader on all three. *no* and left out: tagged with none. |
| | *SET_ENERGY_SETTINGS and SET_MECHANICAL_SETTINGS* ([row 5b-2427](../fragment-issues/row-5b-2427.md)), Admin on | |
| **UK6** | **A setting that is already so.** `revit_change` `SET_ENERGY_SETTINGS`, `settings=building type=[the one it has]`; then another type; then `SET_MECHANICAL_SETTINGS`, `settings=duct connector separator=[the one it has]`; then another. Put both back | Already so: the outcome reads NOTHING CHANGED, not KEPT. Changed: KEPT. Before and after are still printed. |
| | *revit_view_image* ([row 5b-2428](../fragment-issues/row-5b-2428.md)), nothing repaired: a look for the cause | |
| **UK7** | **A picture round a tag.** Tag a duct in a plan. `revit_view_image`, `view=[the plan]`, `around=[the tag's id]`: with that plan open in front, then closed, then with a tag that prints no text | Write down which of the three says *has no extent in the plan*. |
| | *A tool for another Revit release, named directly* ([row 5b-2436](../fragment-issues/row-5b-2436.md)) | |
| **UK8** | On Revit 2024: `revit_change` `ATTACH_WALLS`, `CREATE_RADIAL_DIMENSION`, `SET_SHEET_COLLECTION`, `RUN_HEATING_COOLING_LOADS`; `revit_read` and `revit_show` with any tool that starts at 2025; then any tool that works on 2024. Once with a second Revit of another release open beside the one in use | **Must refuse** each: *ATTACH_WALLS needs Revit 2025 or later; this is Revit 2024. Nothing was sent.* No compile error anywhere, and the outcome reads NOT RUN. The tool for 2024 runs as before. With two open, the release said is the one in use. |
| | *SHOW_ANALYSIS_HEATMAP* ([row 5b-2437](../fragment-issues/row-5b-2437.md)) | |
| **UK9** | **A map that was typed.** One wall selected: `revit_change` `SHOW_ANALYSIS_HEATMAP`, `view=[a 3D view]`, `measurementName=Test`, `values=[the wall's id]=10`. Then `revit_read` `GROUP_AND_COUNT` with nothing run before it | **Must refuse** both. The first: *'values' cannot be typed*, then that no tool that only reads leaves it, and no hint about element ids. The second names `READ_ELEMENT_PARAMETERS`. |
| | *WRITE_ELEMENT_PARAMETERS version 12* ([row 5b-2438](../fragment-issues/row-5b-2438.md)) | |
| **UK10** | **A list parameter with a choice the wall may not have.** One ordinary *Generic - 150mm* wall: `parameterName=Cross-Section`, `value=Slanted`; Undo; `value=sloping`; `value=Tapered`; then `parameterName=Location Line`, `value=Core Centerline` | *Slanted* is KEPT and Properties shows it. **Must refuse:** *sloping*, naming the choices, and *Tapered*, which this wall does not have, the same way. The location line is KEPT as before. **If *Slanted* is still rolled back over a tapered cross-section, a rolled-back step does not drop the failure: write that down, it decides the next repair.** The reply prints no list of LINE_COLOR, TEXT_COLOR and the rest. |
| | *A long table in a read's reply* ([row 5b-2443](../fragment-issues/row-5b-2443.md)) | |
| **UK12** | `revit_read` `FIND_DUPLICATE_ELEMENTS`, `toleranceMm=1`, on more than 1,000 elements of one category; then `READ_ELEMENT_PARAMETERS` for one parameter on 150 elements | The first: under 50,000 characters, `readSoFar` on the *NOT PRINTED, holding code* line, `endsKnown` cut, with *no run record holds the rest*. 150: every value. |
| | *Revit's code tail in a refusal* ([row 5b-2460](../fragment-issues/row-5b-2460.md)) | |
| **UK13** | `revit_change` `REPOINT_VIEW_REFERENCE`, a view the reference may not open; `SET_MEP_INSULATION` with a type of the other kind. Then `READ_ELEMENT_PARAMETERS` on a text parameter of two lines whose second is *Parameter name: Flow* | Both refused in Revit's own words, with no *Parameter name:* and nothing else gone. The two lines are read as they stand. |
| | *REPORT_BROWSER_ORGANIZATION version 4* ([row 5b-2439](../fragment-issues/row-5b-2439.md)) | |
| **UK11** | **The browser's folders.** `revit_read` `REPORT_BROWSER_ORGANIZATION`, in the project where version 3 printed a number, and once with another browser organisation in use | *folders Discipline > Family and Type*, as the organisation's Edit dialog shows them. No *(parameter* and no bare number anywhere, and no *X or Y* for one folder level. |

### Results - Revit 2024, 2026-12-27, a scratch project

| Check | What was done | What came back |
|---|---|---|
| UK1 | A spare, then a space, put in slot 9 and taken out | All four KEPT. Revit took a **locked** spare and a locked space out as they stood, with no unlock. The Undo was not looked at |
| UK2 | The spare in slot 9 moved to slot 11, which was empty | **ROLLED BACK**: Revit would not move it while it was locked, and the unlock had been compiled on no release (row 5b-2435, repaired since). **Run again after the repair: KEPT**, and the spare then taken out of slot 11 |
| UK2 | A locked spare moved from slot 9 to 7 and back, twice; a slot emptied by *remove spare* used for a space | KEPT each time: **an emptied slot keeps no lock that stops the next one** |
| UK2 | A spare moved to an empty slot from 13 up, on a panel of 12 breakers | Refused by Revit from slot 7 and from 13, though *add spare* works on those slots; 13 to 9 was taken. **Run again with the refusal's third reason in it:** REFUSED, nothing changed, *or the slot is past the breakers this panel has (its Max Number of Single Pole Breakers is 12)* |
| UK3 | *unlock* and *lock* on the spare in slot 11, after the repair | Both KEPT. A second *unlock* and a second *lock*: ROLLED BACK, with *NOTHING CHANGED, SO NOTHING WAS KEPT*, and the report says *was unlocked already, left as it is*, or *locked*. As asked. **A real circuit was run later** (`478dde508`, a scratch copy of Revit's electrical sample, a panel with 15 circuits): **PASS.** Circuit 1 moved to 19 and was renumbered; a locked slot refused the move with the way round; unlocked, it moved to 21; a 3-pole circuit onto a used slot was refused; a 2-pole circuit went from 6,8 to 22 and read 22,24; 15 circuits before and after. `REPORT_PANEL_CIRCUITS`: 54 panels, 448 circuits in 0.4 s |
| UK4 | A name no panel has, with one panel's name blank | Refused: *none that carries a name*, and the one panel with a schedule and no name, by its id. As asked |
| UK5 | *always*, *straight*, *yes*, *no* on one element | REFUSED with nothing tagged; a leader; a leader; none. As asked |
| UK6 | The building type and the duct separator, already so, then another | NOTHING CHANGED, then KEPT, on both cards. As asked |
| UK7 | The tag's own plan in front, then another | *Has no extent in the plan* both times; the wall beside it pictured both times. `REPORT_BOUNDING_BOX` finds no box on the tag. A tag with no text: NOT RUN |
| UK10 | One *Generic - 150mm* wall | *Slanted* and *Vertical* KEPT; *sloping* and *Tapered* refused, naming those two, the only ones that wall has; the location line KEPT. As asked. The reply prints no colour list |
| UK8 | `ATTACH_WALLS`, `CREATE_RADIAL_DIMENSION`, `SET_SHEET_COLLECTION`, `RUN_HEATING_COOLING_LOADS`, and tools that work on 2024 | The first three *needs Revit 2025 or later*, the last *2027 or later*, *this is Revit 2024. Nothing was sent*, each NOT RUN. The others ran as before. `revit_read` and `revit_show` refused `ATTACH_WALLS` for changing the model, before its release was asked. **NOT RUN:** a reading tool that starts at 2025, and a second Revit open beside it |
| UK9 | A map typed for `SHOW_ANALYSIS_HEATMAP`; `GROUP_AND_COUNT` with nothing before it | Both *'values' cannot be typed*; the first that no tool that only reads leaves it, the second names `READ_ELEMENT_PARAMETERS`. No word on element ids. As asked. **Of the heat map this holds for version 2 only:** since version 3 ([row 5b-2463](../fragment-issues/row-5b-2463.md)) it reads a parameter itself, and a map typed for it is refused before anything is sent ([row 5b-2465](../fragment-issues/row-5b-2465.md)). `GROUP_AND_COUNT` is the example now |
| UK11 | The project where version 3 printed a number | *folders Discipline > Family and Type*; the sheets *(none - a flat list)*. As asked. **Another browser organisation: NOT RUN** |
| UK12 | `FIND_DUPLICATE_ELEMENTS` on 2,107 air terminals; `READ_ELEMENT_PARAMETERS` on 60 and on 150 | 44,266 characters, 266,412 before: `readSoFar` not printed, `endsKnown` cut at 1,312 of 2,100, the lists at 100. 60 of 60 and 150 of 150 values. As asked |
| UK13 | A refused insulation type; a two-line text whose second line is *Parameter name: Flow*; a refused reference; a refused fabric sheet | The first clean, the text read back whole. The last two clean in `findings`, with the tail still in a table's keys and in `skipped`. **Run again after the repair:** no *Parameter name:* anywhere in either reply. As asked |

Nothing here signs or promotes anything.
