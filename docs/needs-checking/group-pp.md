# Needs checking — Group PP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PP - a central model opened beside is not saved, a nested part kept upright says so, the session list names a wait, and the camera's eye on the sample house - BUILT, NOT RUN IN REVIT (2026-11-21)

**Tracked as GitHub issue [#1234](https://github.com/Ajmalpshaik/Heron-AI/issues/1234) since 2026-11-21** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the open rows of section 5b that were never moved to a GitHub issue, worked on 2026-11-21 in a cloud
container with no Revit. Four were fixed in code there - rows
[5b-1833](../fragment-issues/row-5b-1833.md) and [5b-1834](../fragment-issues/row-5b-1834.md) (issue
[#1216](https://github.com/Ajmalpshaik/Heron-AI/issues/1216)), [5b-1837](../fragment-issues/row-5b-1837.md) (issue
[#1217](https://github.com/Ajmalpshaik/Heron-AI/issues/1217)), [5b-1838](../fragment-issues/row-5b-1838.md) (issue
[#932](https://github.com/Ajmalpshaik/Heron-AI/issues/932)) and part (2) of
[5b-1883](../fragment-issues/row-5b-1883.md) (issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902)) -
and one, [5b-1870](../fragment-issues/row-5b-1870.md), was repaired on 2026-11-20 with no run of its own written. The
add-in and every fragment compile for Revit 2020 to 2027 (`tools/check-compile.py`,
`tools/check-fragments-compile.py`), and `tests/test_save_after_group.py`, `tests/test_nested_upright.py`,
`tests/test_walled_own_words.py`, `tests/test_session_binding.py` and `tests/test_person_wait.py` hold the rest -
**none of it has met a Revit.** Rebuild the add-in and restart Revit first (`python tools/heron-ready.py`).

| Change | Files | Row | Checks |
|---|---|---|---|
| `SAVE_DOCUMENT` v4 (DRAFT): another open document that is a central model opened directly is refused in the run, and again before the add-in saves it | `save-document` `fragment.cs`, `RevitFragmentSave.cs` (`SaveOtherNow`) | [5b-1833](../fragment-issues/row-5b-1833.md) | PP1 |
| `PLACE_FAMILY_INSTANCES` v8 (DRAFT): a nested family kept upright on a plane that is not level says it does not stand on the plane, naming Always Vertical | `place-family-instances` `fragment.cs` | [5b-1883](../fragment-issues/row-5b-1883.md) (2) | PP2 |
| `info` says `leaseWaitingForModeller`; another chat's session list says *"waiting for an answer in Revit"* rather than a time | `HeronLease.cs` (`Waiting`), `BridgeServer.cs`, `heron_bridge_client.py` (`availability`) | [5b-1838](../fragment-issues/row-5b-1838.md) | PP3 |
| `FRAME_ELEMENTS_IN_CAMERA` v8 (DRAFT, 2026-11-20): every bottom level holding under a quarter of the busiest level's elements is passed over | `frame-elements-in-camera` `fragment.cs` | [5b-1870](../fragment-issues/row-5b-1870.md) | PP4 |
| A tool's own declared words, asked on a release it leaves out, name that tool whatever the ranking | `heron_brain.py` (`lookup`) | [5b-1837](../fragment-issues/row-5b-1837.md) | PP5 |

**The models: scratch copies, never a working model.** PP1 on a scratch workshared project made for it in
`%TEMP%\heron-work\pn` - a new project from the default template, worksharing enabled, saved as its own central -
with a second scratch project as the model Heron works in. PP2 in Group JB's scratch families. PP4 on a copy of
Revit 2020's `Samples\rac_basic_sample_project.rvt` and of *Heron Tower - First Build*, as row 5b-1870 used.

**Matched to the recorded proofs, 2026-12-03 (session R6, a cloud session with no Revit; issue #1234).** Struck: none. PP4's negative is answered by the version 8 proof, but its three positives are not. PP1 and PP2 are PROVEN cards whose proofs ran general cases, not the case the version was raised for. PP5 passes here on `lexical`; it asks for the owner's PC. Nothing was run again, except PP5's test.

**Read again 2026-12-09 (session A20, a cloud session with no Revit; issue #1234).** Struck: none. `place-family-instances` has since moved to version 9 and is PROVEN there (`proof:` dated 2026-12-03, Snowdon Towers Sample Architectural, Revit 2024: two chairs on L2, negative `rotationDegrees=ninety`); version 8's upright finding is still in the card, and no nested part on a plane that is not level was asked - PP2 stays owed. PP1, PP3, PP4 and PP5 as R6 left them. Nothing was run here.

| ID | Do this | Pass looks like |
|---|---|---|
| **PP1** | *A central model opened beside is not saved - runs today, as a preview.* Changes and Publish on. Heron working in the second scratch project, in front; the scratch CENTRAL opened directly (not a local copy) behind it, with one wall drawn in it by hand and not saved. `heron_bridge_client.py fragment save-document --write --set documentPath=<the central's file>`, no `--apply` | Refused in the run, naming the central as *"the CENTRAL model itself, opened directly"*; `saveAsked false`, NO `save` block; the central file's time on disk UNCHANGED and its unsaved mark still there; no Synchronize with Central in Revit's journal. **Negative:** the same with a workshared LOCAL copy behind instead of the central - the `save` block `done true`, its words saying NOTHING WENT TO CENTRAL, the local file's time moving to now. Write down whether Revit raised any dialog **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** `save-document` is PROVEN at version 4, the version this item asks (signed 2026-11-24), Revit 2024, Night Rig 1124: it saved M_Desk, and its negative was a path that does not exist. A central model opened beside was not asked, so the refusal and the local-copy negative have not run. |
| **PP2** | *A nested part kept upright says so.* Group JB's arrangement as it was BEFORE part (1) of row 5b-1883: *Heron JB Part.rfa* left Always Vertical yes, nested on `JB Front` with `PLACE_FAMILY_INSTANCES ... workPlane=JB Front`, rolled back | The read-back as before, *"nested on "JB Front" ... - read back"*, AND a finding that it is *"hosted on "JB Front" but kept upright"*, does not stand on it and has no work plane to flip, naming Always Vertical and `SET_FAMILY_SETTINGS always vertical=no`. **Negative:** the part set Always Vertical no (Group JB's arrangement now), nested the same way - no such finding, and `REPORT_BOUNDING_BOX` reads it standing on the plane; and any part nested on `Ref. Level` - no such finding **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** `place-family-instances` is PROVEN at version 8, the version this item asks (signed 2026-11-23), Revit 2020, Heron PFI Proof 2020: it placed two *M_Desk* on Level 1, and its negative was `rotationDegrees=ninety`. A nested, Always Vertical part on a plane that is not level was not asked. |
| **PP3** | *The session list names a wait.* Two chats, one Revit. Chat A asks for a change with Ask to Keep on and leaves Revit's Keep or Discard box open; chat B asks `revit_health` (or is shown the session picker) | Chat B's line for that Revit reads *"(in use by another chat, waiting for an answer in Revit)"*, never *"~5 min left"*. Then Keep is pressed in Revit, and chat B asks again: *"~5 min left"* (or less). **Negative:** with no box open, chat B's line gives a time as before **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded. It is a client and add-in change, not a card, and the code is still on main (`leaseWaitingForModeller`). |
| **PP4** | *The camera's eye on the sample house, and the tower held.* `FRAME_ELEMENTS_IN_CAMERA` v8, rolled back, through `batch-prove` as row 5b-1870 ran it: (a) all 56 walls of the sample house selected, `shot=eye-level`; (b) and (c) the tower's two cases of the card's test plan (low-angle; version 2's road) | (a): readBack *"eye 1600 mm above 'Level 1'"*, and the finding naming 'Foundation' (1) and 'Level 1 Living Rm.' (1) as passed over; Revit's Eye Elevation 1600 mm above 'Level 1'. (b): eye 450 mm above 'Level 1', as on 2026-11-20. (c): *"11060 mm above 'Level 1'"*. **Negative:** the card's own negative cases - P1102's seven sheets refused, `noGeometry 7`, no view made. Then the card's proof draft may be written; it is signed by the owner only **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED, in part answered.** `frame-elements-in-camera` is PROVEN at version 8, the version this item asks (signed 2026-11-26), Revit 2020, Night Rig 1126, rolled back. The card's own negative is answered: the seven sheets refused, `noGeometry 7`, `framed 0`, `madeNew false`, no view made. Not answered: (a) the 56 walls of the sample house at `shot=eye-level`, and (b), (c) the tower's two cases - the proof's positive framed 10 elements on a different model. |
| **PP5** | *A PC run, no Revit needed* - on the owner's PC, on `model` (re-pointed 2026-11-26: this row asked for the re-ranker installed, `model+rerank`, and [D-201](../decisions/D-201.md) removed it), main against this branch *(Re-pointed again 2026-11-26: [D-203](../decisions/D-203.md) removed `model` as well, so the PC ranks on `lexical`, the one search every PC and CI share - the run owed is on `lexical`, and its search half is the same answer in any checkout of the same commit.)* | `python tests/test_walled_own_words.py` passes on the PC's backend too - every release-limited tool's own words, on every release it leaves out, name that tool. Write down the backend line `heron_lookup` prints. **Negative:** the same phrases on a release each tool IS declared for are answered by that tool by identity, nothing named beside it (the suite's third section) **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** Ran in this cloud container on 2026-12-03, on `lexical` (D-203) at main `e6d56b1`: `python tests/test_walled_own_words.py` PASSED, its third section (the declared release, by identity, nothing beside it) included. It is not struck because the item asks for the owner's PC; the owner can strike it on that result, or run it once. |

## Ready to run (2026-12-09)

*Written 2026-12-09 in a cloud session with no Revit (session J25, issue #1234). Nothing here has run.* **Read
first:** every card these checks use is PROVEN, so `tools/batch-prove.py` answers `ALREADY` and sends nothing -
there is no job file for them on purpose. Each card check below is one hand-run `validate` (rolled back) or
`fragment` preview, with `--out` to a scratch file so the card's own run record is not replaced. Before any of
them: `python tools/heron-ready.py`, Revit started, and `set HERON_CLIENT_ID=heron-j25` in the same window.
`<...>` is a value only the model can give - fill it in, never guess it.

### PP1 - a central model opened beside is not saved (Changes and Publish on)

1. Make the two scratch projects in `%TEMP%\heron-work\pn` as the rows above say. Open the CENTRAL directly
   (not a local copy), draw one wall by hand, do not save. Open the second scratch project in front.
2. `python mcp/client/heron_bridge_client.py fragment save-document --write --set documentPath=<the central's full path>` - no `--apply`.
3. **Look at:** the reply, the central file's Date modified in Explorer, the `*` on the central's tab, Revit's journal.
4. **Negative:** close the central, open a workshared LOCAL copy behind instead, run the same with the local's path.
- **Pass:** refused, naming *"the CENTRAL model itself, opened directly"*, `saveAsked false`, no `save` block, file time unchanged. Negative: `save` block `done true`, *NOTHING WENT TO CENTRAL*, the local's time now.
- **Fail:** a `save` block on the central, or the central's time moved. Write down any dialog Revit raised.

### PP2 - a nested part kept upright says so

1. Group JB's scratch family *Heron JB Flip* in front, with *Heron JB Part* set back to **Always Vertical yes** (`SET_FAMILY_SETTINGS always vertical=yes`, saved and reloaded) - the arrangement before row 5b-1883 part (1).
2. `python mcp/client/heron_bridge_client.py validate place-family-instances --write --in "Heron JB Flip" --out %TEMP%\heron-work\j25\pp2.json --set "symbol=Heron JB Part : <its type>" --set points=0,-300,0 --set "level=Ref. Level" --set "workPlane=JB Front" --negative-set "symbol=Heron JB Part : <its type>" --negative-set points=0,0,0 --negative-set "level=Ref. Level" --negative-set "workPlane=Ref. Level"`
3. Then set the part **Always Vertical no** again, reload, and run step 2's positive line once more.
- **Pass:** step 2 positive - `readBack` *"nested on "JB Front" ... - read back"* AND a finding *"hosted on "JB Front" but kept upright"*, naming Always Vertical and `SET_FAMILY_SETTINGS always vertical=no`. Step 2 negative (on Ref. Level) and step 3 - placed 1, NO kept-upright finding; `REPORT_BOUNDING_BOX` reads the step 3 part standing on the plane.
- **Fail:** no kept-upright finding in step 2's positive, or one in either negative.

### PP3 - the session list names a wait (two chats, one Revit)

1. Ask to Keep ON. Chat A, on the scratch project, type: *"Make a wall 3 m long on Level 1."* - leave Revit's Keep or Discard box OPEN.
2. Chat B, type: *"Run revit_health."*
3. Press **Keep** in Revit. Chat B again: *"Run revit_health."*
- **Pass:** step 2 reads *"(in use by another chat, waiting for an answer in Revit)"*, no time; step 3 reads *"~5 min left"* or less. Negative: with no box open, a time as before.
- **Fail:** a time while the box is open.

### PP4 - the camera's eye on the sample house, and the tower

(a) On a copy of Revit 2020's `Samples\rac_basic_sample_project.rvt` (call it *House Scratch*):
`python mcp/client/heron_bridge_client.py validate frame-elements-in-camera --write --in "House Scratch" --out %TEMP%\heron-work\j25\pp4a.json --setup filter-elements-by-category --setup set-selection --setup-set categoryName=Walls --set shot=eye-level --set "viewName=Heron PP4 House" --negative-in "<the P1102 MEP copy's title>" --negative-setup-set category=Sheets --negative-set "viewName=Heron PP4 Sheets"`

(b) and (c) on a copy of *Heron Tower - First Build*, the walls `Level 1` to `Roof` selected by `select-in-region` (`<minMm>` / `<maxMm>`: the box round the tower - read it off the model):
- (b) `... validate frame-elements-in-camera --write --in "<tower copy>" --out %TEMP%\heron-work\j25\pp4b.json --setup select-in-region --setup set-selection --setup-set minMm=<...> --setup-set maxMm=<...> --setup-set categories=Walls --set shot=low-angle --set side=front-left --set aspect=16:9 --set "viewName=Heron PP4 Low"` plus the same `--negative-in` as (a)
- (c) the same with `--set direction=150 --set lookDownDeg=-25 --set distanceMm=130000 --set lensMm=18 --set "viewName=Heron PP4 Road"` in place of the shot lines.
- **Pass:** (a) `readBack` *"eye 1600 mm above 'Level 1'"*, the finding naming 'Foundation' (1) and 'Level 1 Living Rm.' (1) passed over. (b) eye 450 mm above 'Level 1'. (c) *"11060 mm above 'Level 1'"*. Negative each time: the seven sheets refused, `noGeometry 7`, `framed 0`, no view made.
- **Fail:** the eye measured from 'Foundation' or 'Roof'.

### PP5 - a PC run, no Revit needed

`python tests/test_walled_own_words.py` in the Heron folder. **Pass:** exit 0, all three sections pass; write down the backend line it prints. **Fail:** any line naming another tool. Exit 3 is NOT RUN, not a pass.
