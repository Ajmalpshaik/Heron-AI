# Needs checking — Group PQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PQ - the folded pattern-based panel: a tip point pushed off a point's plane, its Offset linked to Tip Depth, and the two divided-surface tools on Revit 2020 - DRAFT until proved (2026-11-22)

**Tracked as GitHub issue [#994](https://github.com/Ajmalpshaik/Heron-AI/issues/994) since 2026-11-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`place-adaptive-points` PROVEN, version 2; `link-family-parameter` DRAFT, version 9; `divide-family-surface`
PROVEN, version 3; `set-divided-surface-layout` PROVEN, version 2. Where this page gives a card named here
another status or version, that was true when it was written. No check is struck by this: a card's proof is
one recorded run, and each row asks its own.

**Why:** the owner is building a twisting fin tower in Revit 2020 and wants its triangle folding-screen
cladding to become possible the pattern-based way too - a triangle panel on a divided mass surface, folded
to a tip whose depth follows a family parameter. Heron could host a point ON another point's plane but not
push one OFF it, and could not link a reference point's Offset to a family parameter. Written 2026-11-22
with no Revit; **none of it has met a Revit.** Every tool below compiles for Revit 2020 to 2027
(`tools/check-fragments-compile.py`).

| Change | Files | Checks |
|---|---|---|
| [`PLACE_ADAPTIVE_POINTS`](../../brain/fragments/place-adaptive-points/fragment.yaml) v2 (DRAFT, was PROVEN v1): `on point <n or id> normal <mm>` - off the host's plane that lies in the panel, along the panel's normal; `on point <n or id> xy\|yz\|xz U,V offset <mm>` - a plane named. Offset reads the number typed; the answer says which side | `place-adaptive-points` `fragment.cs` | PQ1 to PQ4 |
| [`LINK_FAMILY_PARAMETER`](../../brain/fragments/link-family-parameter/fragment.yaml) v6 (DRAFT, was DRAFT v5): a REFERENCE POINT named by id in `forms` - its Offset linked to a family length parameter such as Tip Depth | `link-family-parameter` `fragment.cs` | PQ5, PQ6 |
| `DIVIDE_FAMILY_SURFACE` v2 and `SET_DIVIDED_SURFACE_LAYOUT` v2 - unchanged here; their Group OT and PB rows were written for a Revit 2024 model, and this group gives them a Revit 2020 job | [`tools/jobs/pq-divided-surface-scratch-box-revit2020-2026-11-22.yaml`](../../tools/jobs/pq-divided-surface-scratch-box-revit2020-2026-11-22.yaml) | PQ8 |

**The models: scratch copies, never a working model** - in `%TEMP%\heron-work\pq`: *PQ Tip Panel*, new from
*Metric Curtain Panel Pattern Based.rft*; *PQ Box 2020*, a copy of Revit 2020's `Mass\M_Box.rfa`. Each job
file says how it is made. **Run the job files from the pull request's checkout until it is merged** - the
client sends the fragment code from the checkout it is run in.

**Matched to the recorded proofs, 2026-12-03 (session R6, a cloud session with no Revit; issue #994).** Struck: PQ8, which the 2026-11-23 results already record as passed. PQ5 and PQ6 are marked to re-run on `link-family-parameter` version 7. PQ1 and PQ2 are answered in part. PQ3, PQ4, PQ7 and PQ9 have not run. Nothing was run again.

| ID | Do this | Pass looks like |
|---|---|---|
| **PQ1** | *Which plane faces the panel.* [`tools/jobs/pq-tip-point-pattern-panel-revit2020-2026-11-22.yaml`](../../tools/jobs/pq-tip-point-pattern-panel-revit2020-2026-11-22.yaml) on *PQ Tip Panel*: `on point 1 normal 300`, `reference`, rolled back; then its by-hand centroid line, `on point <C's id> normal 300`, where C is a point KEPT on the 1,3 diagonal at 0.5 | One point each time, and `Pushed off: ... point 1's <plane> plane, Offset 300 mm`. **Record** which plane Revit's frame gave for a placement point and for a point hosted on a line - the card finds it at run time, and this says what it found. *"no point 1"* means the template's points are not placement points ([BV4](group-bv.md)): record it. *"none of point ...'s planes lies in the panel"* with its three angles is a measurement, not a pass - record the angles. **Negative:** `normal 0` refused, `pointIds` empty, nothing made **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED, in part answered.** `place-adaptive-points` is PROVEN at version 2, the version this item asks (signed 2026-11-23), Revit 2020, PQ Tip Panel. The results below answer the placement-point half and the `normal 0` negative. The centroid half - a point hosted on the 1,3 diagonal - has not run. |
| **PQ2** | *Which side, and Offset as typed.* PQ1's positive | Properties of the new point: **Offset 300** whichever way Revit's plane faces; the finding names the side as *"from which placement points 1, 2, 3, 4 run anticlockwise"* or *"clockwise"* - look from the tip and check the words. **Record** whether the *"Revit's Offset on this plane runs that way"* note was added (Revit's Offset ran against the panel's normal). **Negative:** `normal -300` - Offset reads -300 and the point is on the other side **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED, in part answered.** The results below answer the positive (the side named *anticlockwise*, Offset as typed). The `normal -300` negative has not run. |
| **PQ3** | *It follows.* PQ1's centroid tip KEPT (a DRAFT's one run, asked), then drag point 1 in the Family Editor | C stays on the diagonal and the tip stays over C, square to the panel, 300 mm off. **Negative:** a point placed FREE at the tip's position (`X,Y,Z`) does not move - the difference hosting makes **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** Not run (see the results below); no later run is recorded. |
| **PQ4** | *The triangle's centroid.* The tile pattern set to Triangle BY HAND (the API cannot set it); edge 2,3 drawn, its mid-point M at 0.5, the median 1 to M drawn, C at 0.6667 on it, then `on point <C's id> normal 300` | The tip over the triangle's centroid - a third of the way from each edge - 300 mm off. **Negative:** `on point <C's id> normal 300` with `placement` refused - a hosted point is a reference point **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** Not run (see the results below); no later run is recorded. |
| **PQ5** | *Tip Depth drives it.* PQ3's family with a Length parameter *Tip Depth* = 300 added by `ADD_FAMILY_PARAMETERS`; `LINK_FAMILY_PARAMETER` with `forms` the tip's id and `links` `Offset=Tip Depth` | Linked and read back; then Tip Depth 500 in Family Types moves the tip to 500 mm off. **Record** whether Revit lets a hosted reference point's Offset be associated at all - nobody has seen it **Proof read 2026-12-03 (R6, a cloud session, no Revit) - RE-RUN ON VERSION 7.** `link-family-parameter` moved on to version 7 (2026-11-24: a plain element id in `forms`) and is PROVEN there, Revit 2020, on an air handling unit family with a Material link. That proof never linked a reference point's Offset to a Length parameter, so this item has not run on any version. |
| **PQ6** | *A link Revit would refuse.* The same with a Yes/No family parameter (*Show Tip*) in place of Tip Depth; then `forms` a FREE placement point's id (hosted on nothing, so no Offset) with `Offset=Tip Depth`; then a project in front | The Yes/No link refused naming both parameters and both kinds; the free point refused naming *"Reference Point id N"* - **record** which of the card's two refusals Revit gives; the project refused, `notAFamily` true. Nothing changed in any **Proof read 2026-12-03 (R6, a cloud session, no Revit) - RE-RUN ON VERSION 7.** As PQ5: version 7's proof linked a Material, not a Yes/No or a free point's Offset. |
| **PQ7** | *The folded panel on a divided surface - by hand, the owner's eye.* PQ4's family with the corner-to-tip lines (`DRAW_FAMILY_POINT_CURVES`) and a facet per edge (`CREATE_CONCEPTUAL_FORM`), saved and loaded into *PQ Box 2020*; its top face divided (`DIVIDE_FAMILY_SURFACE`, Triangle tile by hand) with this panel as the pattern | Every cell folded, every tip on the same side of the surface, and a Tip Depth change in the panel family, reloaded, moves every tip. **Negative:** a free tip point (not hosted) - the cells break, which is why the tip is hosted **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** By hand, the owner's eye; not run (see the results below). |
| **PQ9** | *A plane named, then pushed off it.* A Generic Model Adaptive family with points 1 and 2 at 0,0,0 and 3000,0,0; `on point 1 xy 0,0 offset 250`, then `yz` and `xz` the same, each `reference`, rolled back | A point 250 mm off each plane, Offset 250 each time. **Record**, per plane, whether the *"Revit's Offset on this plane runs the other way"* note was added - which way Offset runs on each of a point's three planes (the card guesses X x Z for `xz`, which is -Y). **Negative:** `on point 1 xy 0,0 offset 0` refused, nothing made **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** Not run (see the results below). This item is not in the checklist of issue #994, which stops at PQ8. |
| ~~**PQ8**~~ | *The divided-surface tools on Revit 2020.* [`tools/jobs/pq-divided-surface-scratch-box-revit2020-2026-11-22.yaml`](../../tools/jobs/pq-divided-surface-scratch-box-revit2020-2026-11-22.yaml) on *PQ Box 2020* | `DIVIDE_FAMILY_SURFACE` passes as [OT17](group-ot.md) says, and `SET_DIVIDED_SURFACE_LAYOUT` as [PB3 and PB4](group-pb.md) say - write each count down there. **Negative:** as those rows say **Proof read 2026-12-03 (R6, a cloud session, no Revit) - PASSED.** Matched to the 2026-11-23 results below, Revit 2020, session 35712, PQ Box 2020, rolled back: `DIVIDE_FAMILY_SURFACE` top face U 20 / V 4 gave 7 U-gridlines and 23 V-gridlines, `uGrid "0"` refused; `SET_DIVIDED_SURFACE_LAYOUT` gave U 7 before and 9 now, V 23 before and 11 now, and the box form as `dividedSurface` was refused. `set-divided-surface-layout` is PROVEN at version 2 on that run. `divide-family-surface` has moved on to version 3 (a pattern Revit does not offer is refused) and was proved again on 2026-11-26 on PY Box 2020, Revit 2020, with the same 7 and 23; the `uGrid "0"` negative ran on version 2 only. Nothing was run again. |

## Results - Revit 2020, session 35712, 2026-11-23

Run from this branch's checkout with `tools/batch-prove.py`, every run rolled back; signed by Ajmal PS
the same day.

- **PQ1 - placement point part: PASS.** *PQ Tip Panel* (new from Metric Curtain Panel Pattern Based.rft,
  Rectangle tile): `on point 1 normal 300` made one reference point - *"is 300 mm off point 1's **xy**
  plane, Offset 300 mm"*. Negative `normal 0` refused, nothing made. The centroid half (a point hosted on
  the 1,3 diagonal) is **NOT RUN** - it needs C kept first.
- **PQ2 - positive part: PASS.** The finding named the side *"from which placement points 1, 2, 3, 4 run
  **anticlockwise**"*; the *"Revit's Offset on this plane runs that way"* note was **not** added, so Offset
  ran with the panel's normal on point 1's xy plane. The `normal -300` negative is **NOT RUN**.
- **PQ8: PASS.** *PQ Box 2020* (a copy of M_Box.rfa; its form id read `...0000786e`, as the job expected).
  `DIVIDE_FAMILY_SURFACE`: top face, U 20 / V 4 - Revit counts **7 U-gridlines and 23 V-gridlines**, the
  same pair as Revit 2024 (OT17); `uGrid "0"` refused. `SET_DIVIDED_SURFACE_LAYOUT`: `u number=8; v
  number=6` - U-gridlines **7 before, 9 now**; V-gridlines **23 before, 11 now**; the box form as
  `dividedSurface` refused (PB3, PB4).
- **PQ3 to PQ7, PQ9: NOT RUN.**

## Ready to run (2026-12-09)

*Written 2026-12-09 in a cloud session with no Revit (session J25, issue #994). Nothing here has run.* **Read
first:** `place-adaptive-points` (version 2) and `link-family-parameter` (version 7) are both PROVEN, so
`tools/batch-prove.py` answers `ALREADY` for them - [`tools/jobs/pq-tip-point-pattern-panel-revit2020-2026-11-22.yaml`](../../tools/jobs/pq-tip-point-pattern-panel-revit2020-2026-11-22.yaml)
now sends nothing (dry run 2026-12-09: *"1 job(s): 1 ALREADY"*), and its header's *"version 2 (DRAFT)"* and
*"run from the pull request's checkout"* are out of date: run from `main`. Each card check below is one hand-run
`validate`, rolled back, with `--out` to a scratch file so the card's run record is not replaced. Before any of
them: `python tools/heron-ready.py`, Revit 2020 started, `set HERON_CLIENT_ID=heron-j25` in the same window.
`<...>` is an id only the model can give - read it off Revit, never guess it.

### PQ1 (centroid half) and PQ2 (the `normal -300` negative) - *PQ Tip Panel*

1. In the chat, on *PQ Tip Panel* (Rectangle tile), type: *"Draw a reference line between adaptive points 1 and 3."* Keep. Then: *"Place a reference point on that line at 0.5."* Keep. Save. C = that point's id.
2. `python mcp/client/heron_bridge_client.py validate place-adaptive-points --write --in "PQ Tip Panel" --out %TEMP%\heron-work\j25\pq1.json --set "points=on point <C's id> normal 300" --set pointKind=reference --negative-set "points=on point <C's id> normal 0" --negative-set pointKind=reference`
3. `python mcp/client/heron_bridge_client.py validate place-adaptive-points --write --in "PQ Tip Panel" --out %TEMP%\heron-work\j25\pq2.json --set "points=on point 1 normal -300" --set pointKind=reference --negative-set "points=on point 1 normal 0" --negative-set pointKind=reference`
- **Pass:** step 2 - one point, *"Pushed off: ... point <C>'s <plane> plane, Offset 300 mm"*; **record** the plane named (a point hosted on a line). Step 3 - Offset reads -300 and the finding names the OTHER side from 2026-11-23's *anticlockwise*. Negatives - `normal 0` refused, nothing made.
- **Fail / record:** *"none of point ...'s planes lies in the panel"* with three angles - write the angles, it is a measurement.

### PQ3 - it follows (the owner's eye)

1. Step 1 of PQ1 done. In the chat: *"Place a reference point on point <C's id>, pushed 300 mm off along the panel's normal."* Revit asks Keep or Discard - press **Keep**. Save.
2. In the Family Editor, drag placement point 1 about 500 mm.
- **Pass:** C stays on the diagonal; the tip stays over C, square to the panel, 300 mm off.
- **Negative:** Ctrl+Z the drag. In the chat: *"Place a free reference point at <the tip's X,Y,Z>."* Keep. Drag point 1 again - the free point does NOT move.

### PQ4 - the triangle's centroid

1. A fresh copy of *PQ Tip Panel*. Set the tile pattern to **Triangle BY HAND** (Properties - the API cannot).
2. In the chat, one at a time, Keep each: *"Draw a reference line between adaptive points 2 and 3."* - *"Place a reference point on that line at 0.5."* (M) - *"Draw a reference line from adaptive point 1 to point <M's id>."* - *"Place a reference point on that line at 0.6667."* (C). Save.
3. `python mcp/client/heron_bridge_client.py validate place-adaptive-points --write --in "PQ Tip Panel" --out %TEMP%\heron-work\j25\pq4.json --set "points=on point <C's id> normal 300" --set pointKind=reference --negative-set "points=on point <C's id> normal 300" --negative-set pointKind=placement`
- **Pass:** the tip over the centroid, 300 mm off. Negative - refused: a hosted point is a reference point.

### PQ5 and PQ6 - Tip Depth drives it, and the links Revit would refuse (`link-family-parameter` v7)

1. PQ3's family with the tip T kept. In the chat: *"Add a Length family parameter Tip Depth = 300, and a Yes/No family parameter Show Tip."* Keep.
2. PQ5: `python mcp/client/heron_bridge_client.py validate link-family-parameter --write --in "PQ Tip Panel" --out %TEMP%\heron-work\j25\pq5.json --set forms=<T's id> --set "links=Offset=Tip Depth" --negative-set forms=<T's id> --negative-set "links=Offset=Show Tip"`
3. PQ6 free point: the same with `--set forms=<a FREE placement point's id> --set "links=Offset=Tip Depth"` and the same negative; then once with a PROJECT in front (`--in "<any scratch project>"`).
4. To see PQ5 move: in the chat, *"Link the tip's Offset to Tip Depth."* - Keep - then Family Types, Tip Depth 500.
- **Pass:** PQ5 linked and read back, the tip 500 mm off after step 4; **record** whether Revit lets a hosted point's Offset be associated at all. PQ6 - the Yes/No link refused naming both parameters and kinds; the free point refused naming *"Reference Point id N"* (**record** which of the two refusals); the project refused, `notAFamily` true; nothing changed.

### PQ7 - the folded panel on a divided surface (by hand, the owner's eye)

1. PQ4's family: in the chat, *"Draw reference lines from each adaptive point to the tip."* Keep. *"Make a form on each edge-and-tip triangle."* Keep. Save, then *"Load PQ Tip Panel into PQ Box 2020."*
2. In *PQ Box 2020*: *"Divide the top face of the box, U 20, V 4."* Keep. Set the tile to Triangle BY HAND and pick *PQ Tip Panel* as the pattern.
3. In the panel family change Tip Depth to 500, save, reload into the box.
- **Pass:** every cell folded, every tip on the same side, all move after step 3. **Negative:** the same with the free tip of PQ3's negative - the cells break.

### PQ9 - a plane named, then pushed off it

1. In the chat: *"New family from Metric Generic Model Adaptive.rft, saved as PQ9 Adaptive in %TEMP%\heron-work\pq; adaptive points 1 at 0,0,0 and 2 at 3000,0,0."* Keep. Save.
2. Three runs, `<plane>` = `xy`, then `yz`, then `xz`:
   `python mcp/client/heron_bridge_client.py validate place-adaptive-points --write --in "PQ9 Adaptive" --out %TEMP%\heron-work\j25\pq9-<plane>.json --set "points=on point 1 <plane> 0,0 offset 250" --set pointKind=reference --negative-set "points=on point 1 xy 0,0 offset 0" --negative-set pointKind=reference`
- **Pass:** one point 250 mm off each plane, Offset 250. **Record** per plane whether *"Revit's Offset on this plane runs the other way"* was added. Negative - `offset 0` refused, nothing made.
