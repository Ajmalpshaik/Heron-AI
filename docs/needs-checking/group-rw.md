# Needs checking — Group RW

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RW - the door report's two facts, place-rooms' two repairs and room tags read as tags (issue #923) - DRAFT until proved (2026-12-03)

**Tracked as GitHub issue [#1686](https://github.com/Ajmalpshaik/Heron-AI/issues/1686) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the owner's answers on GitHub issue [#923](https://github.com/Ajmalpshaik/Heron-AI/issues/923)
("rooms and doors"), 2026-12-03 - *"accept every recommendation in the 'Recommendation for Ajmal (Q3)'
comment ... as written"*. Built in a cloud container with no Revit (session B10). Three PROVEN cards
changed their C# and went back to DRAFT, each with its version raised and its old proof kept on the card
as the record:

- [`report-door-room-links`](../../brain/fragments/report-door-room-links/fragment.yaml)
  (`REPORT_DOOR_ROOM_LINKS`, version 3, [row 5b-212](../fragment-issues-archive/reading-defects-5b-201-225.md#row-5b-212)) -
  a door whose swing and From/To Room point different ways is reported with both facts,
  *"swings from A into B; its From Room is C and its To Room is D"*, never as flipped.
  Which doors are listed is version 2's; only the words changed.
- [`place-rooms`](../../brain/fragments/place-rooms/fragment.yaml) (`PLACE_ROOMS`, version 4,
  [rows 5b-1113 and 5b-1118](../fragment-issues-archive/reading-defects-5b-1101-1125.md#row-5b-1113)) -
  rooms in every area of a level: a level with no plan view is refused by name before Revit is asked,
  and a room the call just made that comes out with no area is deleted in the same transaction,
  counted in the new `notKept`.
- [`find-untagged-elements`](../../brain/fragments/find-untagged-elements/fragment.yaml)
  (`FIND_UNTAGGED_ELEMENTS`, version 2, [row 5b-213](../fragment-issues-archive/reading-defects-5b-201-225.md#row-5b-213)) -
  room, space and area tags in the view now count as tags.

Every fragment compiles on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03). **Nothing here
has run in Revit.**

**Where:** Revit 2024 (any release will do; 5b-1113 and 5b-1118 were measured on 2020), the add-in from
`main` once this merges (`python tools/heron-ready.py`). A **scratch copy** of a model - Project1, where
the fourteen offices of 2026-09-24 were placed, or any model with a corridor and rooms. A change runs
behind Revit's Keep or Discard box; press **Discard** on every one.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RW1**~~ | `REPORT_DOOR_ROOM_LINKS` on four office doors whose facing was flipped after placing (they swing into the office, To Room still Corridor), phase New Construction | All four in `disagreements`, each reading *"swings from Corridor into Office NN; its From Room is Office NN and its To Room is Corridor"* (the rooms as the model has them). The word *flipped* is nowhere in the answer; nothing in the model changed. **FAIL:** a door missing from the list, or the answer calling a door flipped or one setting the one to believe |
| **RW2** | *Negative.* The same four doors after `FLIP_ELEMENTS` with `fromToRoomOnly` (Discard afterwards), or ten doors whose swing and To Room agree | `disagreements` 0; each findings line reads From and To with no *swings from* note. **FAIL:** any door listed |
| **RW3** | `PLACE_ROOMS` placeKind rooms on a level `CREATE_LEVEL` made (it makes no plan view), phase named | Refused, naming the level and saying to make a floor plan of it; nothing placed. **FAIL:** `fragment_threw`, or Revit's *"Level is not associated to a plan view"* |
| **RW4** | `PLACE_ROOMS` placeKind rooms on a level whose enclosed areas all already have rooms (row 5b-1118's arrangement: two rooms and two spaces in the same areas) | `created` 0, `unbounded` 0, refused *"every enclosed area on this level already has a room"*, saying how many rooms Revit made with no area and did not keep. The two rooms already there are unchanged - same ids, names and numbers. **FAIL:** a new room kept, or an old one touched |
| **RW5** | *Positive.* `PLACE_ROOMS` placeKind rooms on a level with an enclosed area that has no room, beside two that do | One room created in that area, with an area; `notKept` empty or naming any room not kept; the old rooms untouched. Then a proof for `place-rooms` version 4 with RW5 as its positive case and RW3 or RW4 as its negative, signed by the owner |
| **RW6** | `FIND_UNTAGGED_ELEMENTS` in a floor plan where 4 of 6 rooms carry a room tag, the 6 rooms selected | `alreadyTagged` the 4 room ids, `elements` the other 2. Repeat with spaces and space tags, and areas and area tags in an area plan. **FAIL:** all 6 untagged (version 1's answer) |
| **RW7** | *Negative.* The same 6 rooms asked about a plan where none is tagged, their tags only in another plan | All 6 untagged - a tag in another view tags nothing here. Then proofs for `report-door-room-links` version 3 (RW1, RW2) and `find-untagged-elements` version 2 (RW6, RW7), signed by the owner |
| **RW8** | `revit_annotation` (the add-in's `list_annotation`) on a scratch model with a floor plan whose only tags are room tags - say 6 rooms, 6 room tags - and an area plan with area tags. Then delete one tagged room (Discard afterwards) and ask again. Restart Revit first so the add-in from `main` is loaded | The first line counts every tag with each kind named, *"N tag(s) - 0 element, 6 room, 0 space, M area"*, and the reply's `roomTags` 6 and `tagsAll` 6 + M. After the room is deleted, `tagsWithNoHost` 1 and the answer says one tag has lost what it was tagging. **FAIL:** *"0 tag(s)"* or `tagsAll` absent (the old add-in is loaded - restart Revit), or the orphaned room tag not in `tagsWithNoHost` |
| **RW9** | *Negative.* `revit_annotation` on a model with element tags only (door or window tags) and no room, space or area tag, nothing orphaned; and a model with a room tag on a LINKED room, the link loaded | `roomTags`, `spaceTags`, `areaTags` 0 and `tags` equal to `tagsAll` - the count unchanged from the proof of 2026-10-25 on the same model (`brain/agent-proofs/HERON-REVIT-DIM-031.yaml`). The linked room's tag is counted in `roomTags` and is NOT in `tagsWithNoHost`. Then a new proof for HERON-REVIT-DIM-031 (`tools/prove-agent.py`) with RW8 and RW9, signed by the owner. **FAIL:** a room tag counted with no room tag in the model, or the linked room's tag called orphaned |
| **RW10** | *`PLACE_ROOMS` version 5's two messages (2026-12-04, rows [5b-1363](../fragment-issues/section-5b-rows-1351-1375.md) and [5b-1365](../fragment-issues/section-5b-rows-1351-1375.md), issue [#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950)).* `PLACE_ROOMS` placeKind space at two points inside enclosed regions, a phase named. **Negative:** placeKind rooms at the same two points. Discard both | Space run: `created` 2 and `untagged` saying the spaces were placed without tags and that **TAG_ELEMENTS_IN_VIEW** tags them. Room run: no `untagged` finding. **FAIL:** the finding names TAG_ROOMS (version 4's words). RW3 to RW5 are asked of **version 5** now: its C# changed in these two messages only |

RW8 and RW9 were added on 2026-12-04 for [row 5b-2141](../fragment-issues/row-5b-2141.md) (fixed by issue [#1687](https://github.com/Ajmalpshaik/Heron-AI/issues/1687)): the add-in agent HERON-REVIT-DIM-031, `revit_annotation`, now counts room, space and area tags beside the element tags and finds an orphaned one. Its file changed, so its signed proof of 2026-10-25 no longer matches it and the agent reads DRAFT until RW8 and RW9 are run and signed. They are tracked in issue [#1686](https://github.com/Ajmalpshaik/Heron-AI/issues/1686) with the rest of this group. Compiles 2020 to 2027 (`tools/check-compile.py`, 2026-12-04); **not run in Revit.**

**Run 2026-12-05, Revit 2024, session 14992, on "S1205 Blank" (a new metric project, the HX0 rig).** RW1 on ONE door, **PASS**: the door was flipped while no room existed and the rooms placed after, and `REPORT_DOOR_ROOM_LINKS` listed it in `disagreements`: *"swings from Room 102 into (outside); its From Room is (outside) and its To Room is Room 102. The swing and the From/To Room are two settings in Revit and neither is wrong by itself"* - the word *flipped* nowhere. Negative, the rig's walls selected: `disagreements` 0. Signed by Ajmal PS on his standing word, the card PROVEN at version 3. Measured on the way: `FLIP_ELEMENTS` keeps a door's rooms in step with its swing (version 2), so a flip with the rooms already there makes no disagreement; and with `includeLinks` true on Snowdon HVAC, 47 linked doors of the architectural link were reported with both facts. `place-rooms` version 5 was proved the same day (2 rooms placed in two enclosed areas; a level with no enclosed area refused); RW3, RW4 and RW10 were not run.

**Audit 2026-12-09 (A34, a cloud session, no Revit; docs only, nothing run).** RW1 struck: its PASS is the run of 2026-12-05 above, and `report-door-room-links` reads PROVEN at version 3. Still owed: RW2 (that run's negative was the rig's walls, not doors whose swing and To Room agree), RW3, RW4, RW10 (not run), RW5 (`place-rooms` version 5's proof placed rooms at two points, not in an empty area beside two rooms), RW6 and RW7 (`find-untagged-elements` version 2's proof was on ducts, not room, space or area tags), RW8 and RW9 (`brain/agent-proofs/HERON-REVIT-DIM-031.yaml` is still the proof of 2026-10-25).
