# Needs checking — Group VX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VX - a zone that needs a space, a storey that is not a slab, tags already in the middle, and a filter for a name to come, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Why:** everyday jobs on Revit 2024 showed an empty zone kept after every wall given to it was refused (row 5b-3055), a device
above the ceiling told as in no room because a level stood 19 mm above the room's own (row 5b-3056), four tags told as centred that had not
moved (row 5b-3053, and [row 5b-2410](../fragment-issues/row-5b-2410.md) for tags refused with no reason), a filter for a name to come refused
(row 5b-3052), and a word a tool does not know read as an answer of none (row 5b-3051). The first run then showed two ducts passed
over in a room they run through ([row 5b-3085](../fragment-issues/row-5b-3085.md)). All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. `tests/test_tags_zones_and_templates_run.py`,
`tests/test_a_no_reads_as_a_no_run.py` and `tests/test_view_filter_values.py` run the cards' own C# against a stand-in, and fail on the
cards before. The Revit 2027 half of the zone tool is compiled only. **Nothing here is a proof.**

**Where:** a scratch project, nothing saved. Every change through `revit_change` with one Undo after it. *REFUSED*, *NOTHING CHANGED*, *KEPT*
and *ANSWERED* are the word the answer opens with. Revit 2024 first, then VX23 to VX25.

| ID | Do this | Pass looks like |
|---|---|---|
| | *`CREATE_HVAC_ZONE`, version 5* | |
| **VX1** | *Must be refused:* three walls, a level, a phase and a new zone name | REFUSED, each wall named, *no zone was made*. `REPORT_HVAC_ZONES` shows no such zone |
| **VX2** | Two spaces of the Default zone into a new zone | KEPT, added 2, no word of another zone |
| **VX3** | *Must be refused:* the same name again in other capitals, two other spaces | REFUSED with the zone's id and level, and `addToExisting` offered. No space moved |
| **VX4** | VX3 with `addToExisting=true` | KEPT, added 2 to the zone that was there, no new zone. The four spaces in it, in a separate call |
| **VX5** | VX4 once more | NOTHING CHANGED, both spaces named as in it already |
| **VX6** | A space of another zone into that zone, `addToExisting=true` | KEPT, *LEFT zone* with the other zone's name |
| **VX7** | *Must be refused:* `addToExisting=true` with a name no zone has; a zone of another level; the project's Default zone | REFUSED each time: the zones on that level; the level it is on; that it is the Default zone |
| | *`CREATE_VIEW_FILTER`, version 8, and `SET_VIEW_FILTER_CATEGORIES`, version 5, on no view* | |
| **VX8** | *Must be refused:* Walls, Base Constraint *contains Attic*, *begins with*, *ends with* and *does not contain*, no level called so | REFUSED each time, *nothing there by a part of a name*, equals offered, the levels named. Nothing made |
| **VX9** | *Must be refused:* VX8 again with a level *Attic* and one wall on it; then *Attic* alone | REFUSED as before; then KEPT, that one wall caught |
| **VX10** | Ducts, System Type *contains Supply*, *contains Oxygen*, then *does not contain Oxygen* | The supply ducts; KEPT with *CATCHES NOTHING TODAY* and the system types; KEPT, every duct. If the first is refused, so must the others be |
| **VX11** | *Must be refused:* Ducts, Width *contains 30* | REFUSED, nothing made |
| **VX12** | *Must be refused:* a walls filter given Base Constraint *contains Loft*; then a duct filter given System Type *contains Oxygen*, categories blank | REFUSED, the filter as it was; then as VX10, the categories as they were |
| | *`CENTER_ROOM_TAGS`, version 4* | |
| **VX13** | Four tags that stand in the middle | NOTHING CHANGED, 4 *already stood in the middle*, `centred` 0 |
| **VX14** | One of them moved 500 mm, all four again | KEPT, `centred` 1, 3 already there. The tag in the middle on screen |
| **VX15** | *Must be refused:* a pinned tag that is off the middle, alone | REFUSED, *it is pinned* with its id |
| **VX16** | Every room tag of a large sample | Each id in `refused` under a reason in `findings`. **Write down** the reasons |
| | *`SELECT_VIEW_TEMPLATES`, version 3* | |
| **VX17** | *Must be refused:* `usage=any`; then `usage=all` | REFUSED naming the three words; then ANSWERED as version 2 |
| | *A level 19 mm above the room's own* | |
| **VX18** | `FILTER_ELEMENTS_IN_ROOM` 7, the room's devices, one above the ceiling | All in the room. `findings` names the level taken as the storey above, and the low one as not it |
| **VX19** | *Must not be in the room:* an element over the room and above the next storey | In `aboveStorey`, told as above the storey |
| **VX20** | `COUNT_BY_SPATIAL_CONTAINER` 10 and `CHECK_ROOM_MEP_COMPLETENESS` 5 on the same devices | The same room, the same words about the level. VX19's element told once, as above the storey |
| **VX21** | A room in a model with no such low level | The same counts as the versions before |
| **VX22** | *Must not be skipped:* a mezzanine more than half the room's height up | Taken as the storey above, as before |
| | *Where an element stands, one rule in the three room cards* | |
| **VX26** | **`CHECK_ROOM_MEP_COMPLETENESS`, `ruleCategories=Ducts`, `ruleMinimums=2`,** a room two ducts run through | *has: Ducts (2 of 2)*, the number the other two cards give. The same with a pipe and a cable tray |
| **VX27** | The three cards on the room's floor and ceiling, which have no point and no line | In the room by the middle of the extent, said by `FILTER_ELEMENTS_IN_ROOM`; or in its `noPoint`. The same count in all three |
| **VX28** | VX26 for a room of a linked model, `includeLinks=true` | The linked room is not short |
| | *Other releases* | |
| **VX23** | Revit 2020: VX1, VX4, VX8, VX13, VX18 and VX26 | As on Revit 2024 |
| **VX24** | Revit 2027: VX1 to VX7, a zone type named in `zoneType` for a new zone | As on Revit 2024. `addToExisting` needs no zone type |
| **VX25** | Revit 2027: *must be refused:* `addToExisting=true` with the name of a zone that is drawn | REFUSED, *is drawn, and is not made of spaces* |

### Run on Revit 2024, 2026-12-28

Scratch project, the branch at c81318df6. The two filter tools, the three room tools and the words of the zone tool changed after it.

| Check | Result |
|---|---|
| VX1, VX2, VX3, VX4, VX5, VX7 | **PASS.** VX3 said *yes* where Heron takes `true`: the words are mended since |
| VX6 | **PASS for a new zone:** two spaces *LEFT* another zone. Into a zone that is there: NOT RUN |
| VX8 | Kept as it was then written, and said it will not catch one made later. **The rule is refused since:** run again |
| VX9 | With the level *Attic* and a wall on it, *contains Attic* found nothing. *Attic* alone caught that one wall |
| VX11 | **PASS** |
| VX13, VX14, VX15 | **PASS** |
| VX17 | **PASS** |
| VX18, VX19 | **PASS** |
| VX20 | **PASS for the count.** The element above the storey was told twice: mended since |
| VX26 | **FAIL at c81318df6:** *short of: Ducts (0 of 2)*, two ducts in the room. Mended since: run again |
| VX10, VX12, VX16, VX21 to VX25, VX27, VX28 | NOT RUN |
