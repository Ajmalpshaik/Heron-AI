# Needs checking — Group SG

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group SG - the owner's answers of 2026-12-03 on #912 to #914 in code: two success notes out of `refused`, a refusal role, result units, agent proofs that watch every file and name their release, and proofs that cover the card's contract - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1711](https://github.com/Ajmalpshaik/Heron-AI/issues/1711) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

The owner accepted every recommendation on issues #912, #913 and #914 ([D-243](../decisions/D-243.md)), and one
pull request made the changes. **Nothing here has met a Revit.** Built and tested in a cloud container on
2026-12-03 - every fragment compiled on every release it claims, and the suites named in each row pass - which
is not a proof (D-30).

**`create-room-elevations` version 3, 2026-12-04 (row 5b-2169, on PR #1764; issue [#1771](https://github.com/Ajmalpshaik/Heron-AI/issues/1771); not run in Revit).** SG2 is run again on version 3, Revit 2024, *Snowdon Towers Sample Architectural*, plan *L2*. Negative: origin `200000,200000,0` (millimetres, three numbers) - nothing made, no marker, `refused` saying the point is inside no room and no space on that plan. Positive: inside *Studio Unit 203* (`-9546,10232,0`), slotCount 4, `viewTypeName` left out - which view type the note names, and how many views the marker holds; then once with `viewTypeName` naming another Elevation type, and once with a name no type has (refused, naming the types there are). Also: a room whose Base Offset is above 305 mm, and a model whose project base point was moved up or down - both still found, or the height of the lookup is wrong; a room only in a later phase than the plan's - refused. Rooms in a linked model are not looked at (the refusal says so). The version 2 run signed on #1764 no longer describes the code.

**Before any row: bring the checkout up to `main` and run `python tools/heron-ready.py`.** SG1 and SG2 are
fragment C#, sent with each run, so no add-in rebuild is needed for them; SG3 and SG4 are the MCP server's reply,
which a new chat picks up. **The model, every row:** a scratch copy, never a live project. **No row signs a
proof by itself**: SG1 and SG2 are DRAFT cards whose proof is re-taken the usual way (the
[fragment-proving](../../.claude/skills/fragment-proving/SKILL.md) skill), and each signature is the owner's.

| Row | What to check | Pass when |
|---|---|---|
| **SG1** | *`create-mep-system-type` v2 (DRAFT) - the success note is `note`, not `refused` ([row 120](../fragment-issues/section-5-rows-101-125.md)).* Through a chat, `revit_change` CREATE_MEP_SYSTEM_TYPE: copy `Supply Air` to `HERON PROOF SYSTEM`, abbreviation `HPS`. **Negative:** `copyFromName=ZZZ NO SUCH SYSTEM` | Positive: `created` a MechanicalSystemType, `classification` SupplyAir, **`note`** *"'HERON PROOF SYSTEM' was copied from 'Supply Air' and is classified SupplyAir ..."* and **`refused` 0 item(s)** - never "refused 1 item(s)" on a type that was made. Negative: `created` (null), `note` (null), `refused` 1 item naming the system types the project has |
| **SG2** | *`create-room-elevations` v2 (DRAFT) - the success note is `note`, not `refused` (row 120).* A floor plan with one bounded room: four elevations from inside it. **Negative:** a point outside every room | Positive: `created` 4 views, **`note`** *"4 elevation(s) made, pointing in the marker's DEFAULT directions ..."* and **`refused` 0 item(s)**. Negative: nothing made, `note` (null), `refused` saying why |
| **SG3** | *Result units ([row 5b-1158](../fragment-issues/section-5b-rows-1151-1175.md)).* Through a chat, `revit_read` READ_ROOM_GEOMETRY on one room whose area and height you know from Properties | The reply shows `area` in **m²** and `height` in **mm**, each matching Properties to its last shown digit, with Revit's own figure and *"in square feet"* / *"in feet"* beside it. **Negative:** `revit_read` REPORT_ROOM_SPACE_DATA on the same room - a card that declares no unit - prints its numbers exactly as before, unlabelled |
| **SG4** | *A refusal role ([row 5b-1505](../fragment-issues/section-5b-rows-1501-1525.md)).* In one quick batch, `revit_change` MOVE_ELEMENTS twice on the same grouped element (a group member does not move) | The second reply prints **`blocked`** again, whole - never *"and 1 value unchanged from the last reply"* for it. **Negative:** what else repeated (`moved` 0) is still counted on the "unchanged" line |
| **SG5** | *An agent proof that watches every file and names its release ([rows 5b-1552, 5b-1340, 5b-1546](../fragment-issues/section-5b-rows-1551-1575.md)).* On the PC, two Revit sessions with two different models: `python tools/prove-agent.py track HERON-REVIT-VIE-013 --operation list_views --first <pid> --second <pid>`, review, and `accept --by` under the owner's own name - this is also [Group NM](group-nm.md)'s owed re-run of VIE-013 | The draft lists `sources:` RevitCapture.cs, RevitTemporaryView.cs and RevitViews.cs, `releases:` the Revit each session reported, and carries no ONE FILE gap. After `accept`, `python brain/heron_agents.py HERON-REVIT-VIE-013` reads **state PROVEN, state_from signed proof**, with its `.cs` header untouched. **Negative:** add a blank line to RevitTemporaryView.cs in a scratch checkout - `prove-agent.py check` reads it STALE and the agent DRAFT |
| **SG6** | *A fragment proof that covers its contract, and names its path ([row 5b-1153](../fragment-issues/section-5b-rows-1151-1175.md)).* SG1's proof, drafted with `heron_validate.py draft` from its run record | The draft carries `covers: implementation and contract` and `path: write`. Signed and PROVEN, a changed default in the card's `contract:` (a scratch checkout) reads it stale. **Negative:** a PROVEN card signed before 2026-12-03 is not stale after the same kind of edit - it records no `covers:` |
