# Needs checking — Group OY

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group OY - EXTEND_ROOF_TO_ROOF, a roof by extrusion extended to meet another roof by rays: the owner's other way to Join/Unjoin Roof - DRAFT until proved (2026-11-20)

**Tracked as GitHub issue [#974](https://github.com/Ajmalpshaik/Heron-AI/issues/974) since 2026-11-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** row [5b-1877](../fragment-issues/row-5b-1877.md), GitHub issue
[#1087](https://github.com/Ajmalpshaik/Heron-AI/issues/1087), on the owner's answer in
[#918](https://github.com/Ajmalpshaik/Heron-AI/issues/918): Revit's API has no Join/Unjoin Roof on any release, so
cast a ray from the end of one roof to the other roof's face, work out how far the first has to extend, and extend
it there - offered first, and run only on a yes. The new card
[`extend-roof-to-roof`](../../brain/fragments/extend-roof-to-roof/fragment.yaml) (`EXTEND_ROOF_TO_ROOF`, DRAFT
v1) does that for a **roof by extrusion**, whose extent is its Extrusion Start and End on every release. **Version 2**
(2026-11-21, issue [#1143](https://github.com/Ajmalpshaik/Heron-AI/issues/1143)) extends a **roof by footprint** from
Revit 2022 by moving its gable-end line in sketch edit mode, every line keeping its slope - NOT RUN; OY6 to OY8 are its
look - and on 2020 and 2021 refuses one, naming the release (row [5b-1930](../fragment-issues/row-5b-1930.md)).
**Version 3** (2026-12-28) moves the three lines with no sketch edit mode, on every release, because Revit 2024 refused
version 2's way (OY6, the run below); OY6 and OY7 PASS on it, and the card is DRAFT until the rest are run on it. The `join-roofs` method offers it in its step 1. Written in a cloud
container with no Revit; it compiles on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-11-20). **Version 1
ran on Revit 2024 on 2026-11-21 (the run below) and was signed PROVEN; version 2 has not run, so the card is DRAFT
again until OY2 to OY4 are run again on version 2 and OY6 to OY8 are run.** No add-in code changed: the card travels as source.

**The model is a scratch copy, never a working model** - *roofjoin-oy*, the arrangement in the card's
`tests/cases.yaml`, and the job file
[`tools/jobs/extend-roof-to-roof-oy-2026-11-20.yaml`](../../tools/jobs/extend-roof-to-roof-oy-2026-11-20.yaml).
Every run rolled back unless the row says kept. Any release; the one the owner's runs use first.

**Matched to the recorded proofs, 2026-12-03 (session R5, a cloud session with no Revit; issue #974).** Each item below was read against its card as `main` (e6d56b1) holds it, and is struck only where a recorded run did the item's own case - positive and negative - or where the item says it is answered another way. Nothing was run on a model; no card, no proof and no signature was changed. `extend-roof-to-roof` is PROVEN at version 2 (2026-11-27, Revit 2020, *Night OU21*, two roofs by extrusion). That is not this group's pair (an extrusion wing and a footprint main roof), so OY2 to OY4 stay owed on version 2 and OY5 to OY8 stay owed.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**OY1**~~ | Build roofjoin-oy - the arrangement in the card's `tests/cases.yaml`. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The wing runs NORTH from y = -6000 and stops about 3000 mm short of the main roof's south… |
| **OY2** | *Negative - THE FIRST CASE TO RUN.* The job file's negative: the wing and the main roof selected, view3d {3D}, `maxExtendMm=500` | `extended` 0; `refused` *"... has to extend <needMm> mm to meet roof by footprint ..., more than the 500 mm allowed. Nothing was changed"*; `needMm` more than 3000 and less than 7000; the wing's two values as written down in OY1 **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON VERSION 2 (still owed).** `extend-roof-to-roof` is now PROVEN at version 2 (signed 2026-11-27, Revit 2020, *Night OU21*), but that proof's roofs are two roofs by extrusion, not this item's extrusion wing and footprint main roof: its negative (`maxExtendMm=100`) refused *"has to extend 4527 mm ... more than the 100 mm allowed. Nothing was changed"* - the same refusal, a different pair. Not struck: this item's pair, and the `needMm` window of 3000 to 7000, were not run on version 2. |
| **OY3** | *Positive.* The job file's positive, `maxExtendMm=10000`. Then, as a run of its own, the same pair with `maxExtendMm` left out (values `minMm=-500,-6500,2500 maxMm=12500,8500,9000 exact=false categories=Roofs view3d={3D}`), its output `brain/proof-drafts/runs/extend-roof-to-roof-oy3-measure.json` | `extended` 1, `extendedRoof` the wing's id, `report` *"EXTENDED: ... its end moved <needMm> mm toward roof by footprint ... read back off the roof's geometry, its other end where it was"*, and a finding that the flat end went further elsewhere - through the main roof and on under it - offering JOIN_GEOMETRY. In a section through x = 6000 the wing's ridge reaches the main roof's slope with no gap; in a section through x = 4500 the end passes through the slope and on under it, as the finding says; its south end has not moved. **Measure needMm against a dimension in the x = 6000 section.** Left out: `extended` 0, `refused` begins *"MEASURED, NOTHING CHANGED"* with the same distance **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON VERSION 2 (still owed).** Version 2's proof (2026-11-27, Revit 2020, *Night OU21*) extended an extrusion roof to meet another extrusion roof: `extended 1`, *Extrusion End is 3527 mm (was -1000 mm)*, read back, the flat end going to its FARTHEST point. That is not this item's footprint main roof, the measure-only run was not made, and nobody looked at the sections - which this item asks for. |
| **OY4** | *Negatives - nothing faces, and two footprint roofs*, each a run of its own. (a) The main roof and the far roof: `minMm=-500,-500,2500 maxMm=24500,8500,9000 exact=false categories=Roofs view3d={3D} maxExtendMm=50000`, output `...-oy4a.json`. (b) The main roof and its copy: `minMm=-500,-500,2500 maxMm=12500,38500,9000 exact=false categories=Roofs view3d={3D} maxExtendMm=10000`, output `...-oy4b.json` | (a) `refused` begins *"NOTHING MET"*, the report lists both ends of the far roof with 0 points meeting. (b) on every release (version 3; version 2 refused the pair on 2020 and 2021) `refused` begins *"NOTHING MET"* - neither roof's gable ends face the other. Nothing changed either time **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON VERSION 2 (still owed).** Version 2's proof did not run this item: its negative is a pair that does face (`maxExtendMm=100`), not a far roof facing nothing, and neither roof is a footprint roof. Both legs (a) and (b) are still owed on version 2. |
| ~~**OY6**~~ | *Version 3, a roof by footprint, any release - THE LOOK ROW 5b-1930 ASKED FOR.* Add to roofjoin-oy a roof by footprint *Wing F*, *Generic - 400mm*, on Level 2, the rectangle 4000,11000 to 8000,17000 mm - its east and west edges Defining Slope at 30 degrees, its north and south edges upright, so its south gable end faces the main roof's north slope 3000 mm away. Write down each of its four lines' Defines Slope and Slope. Run: Wing F and the main roof, view3d {3D}, `maxExtendMm=10000`; then the same call again | `extended` 1, `report` *"EXTENDED: roof by footprint ...'s end line <id> moved <needMm> mm out, with the two lines beside it lengthened to meet it ... every footprint line kept its slope"*. In Revit, Edit Footprint shows the south line moved south by needMm and the east and west lines lengthened to it, corners closed, each line's Defines Slope and Slope as written down; a section through x = 6000 shows Wing F's ridge reaching the main roof's slope. The second call: `refused` *"already meets ..."*. **Run on Revit 2024, 2026-12-28 - version 2 FAILED:** `refused` *"Revit says this roof's sketch cannot be edited from an add-in"*; the way version 3 uses held as a probe the same day (the run below). **PASS on version 3 as it stands, the same day** (the run below), with the lines read back by another tool; the section was not drawn |
| ~~**OY7**~~ | *Negative.* Wing F and the main roof, `maxExtendMm=500`; then Wing F's four edges all Defining Slope (a hip), `maxExtendMm=10000` | First: `refused` *"... has to extend <needMm> mm ..., more than the 500 mm allowed. Nothing was changed"*, Wing F's sketch as it was. Second: `refused` begins *"NOTHING MET ... (a roof by footprint is measured from its gable ends - lines that define no slope)"* - a hip has no gable end **PASS on Revit 2024, 2026-12-28, version 2, both halves** (the run below); the first half PASS again on version 3 the same day. **Both halves PASS on version 3 as it stands, 2026-12-28** (the run below) |
| **OY8** | *Version 3 on Revit 2020 or 2021.* Wing F and the main roof, `maxExtendMm=10000` | The same as OY6: `extended` 1, the end line moved and every slope kept - every call it uses is in the 2020 API. If Revit refuses it there, `refused` gives Revit's words and nothing changed. **No longer a case that must refuse:** version 2 refused every footprint roof on these two releases, version 3 does not. STILL OWED - no roof by footprint was run on 2020 or 2021 |
| **OY5** | *The second route.* On a scratch copy KEPT once with OY3's positive, then on another copy as saved before it, Modify > Join/Unjoin Roof by hand: the wing's north end edge, then the main roof's south slope | Write down the wing's Extrusion End (or Start) both ways. Revit's own join cuts the end to the slope; the card's flat end reaches the farthest point - say whether the difference is the card's nearest-to-farthest spread **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** Needs the owner's hands in Revit; nothing on record. The card's proof says *no second route was run*. |

### Ready to run (2026-12-09)

Written 2026-12-09 by session J20, a cloud session with **no Revit - nothing below has run.** `extend-roof-to-roof`
is PROVEN at version 2 on **Revit 2020**, so `batch-prove` answers `ALREADY` there; the job files run on **Revit
2024** with `--release 2024` (D-131), where version 2 has no record. Open
`%TEMP%\heron-work\runs-1121\roofjoin-oy.rvt` (the 2026-11-21 build) in Revit 2024, *Ask to Keep* off, nothing
else of the owner's in front. **Every job writes the same run record** (`brain/proof-drafts/runs/extend-roof-to-roof@2024.json`):
run one, read its draft, then the next with `--replace`.

**1. OY2 then OY3 (the wing), Revit 2024:**

```text
python tools/batch-prove.py tools/jobs/extend-roof-to-roof-oy-2026-11-20.yaml --release 2024 --session <pid>
```

Pass: the negative (`maxExtendMm=500`) `extended` 0 and *"... more than the 500 mm allowed. Nothing was changed"*,
`needMm` between 3000 and 7000; the positive `extended` 1 on the wing, *"EXTENDED: ..."*, needMm about 5067 as on
2026-11-21. The binding note must read `elements from the selection (2)`. Fail: any other count, or a change left
in the model.

**2. OY3's measure-only run and OY4, in the chat** (each refuses or measures; nothing is kept). Type, one at a time:

- *"Select the roofs in the box from -500,-6500,2500 to 12500,8500,9000 mm, then measure how far the wing roof
  must extend to meet the main roof in the {3D} view - do not change it."* Pass: `refused` begins *"MEASURED,
  NOTHING CHANGED"* with the same distance as job 1.
- *"Select the roofs in the box from -500,-500,2500 to 24500,8500,9000 mm, then extend the far roof to meet the main
  roof in {3D}, at most 50000 mm."* (OY4 a) Pass: *"NOTHING MET ..."*, both ends of the far roof 0 of 6. Fail: anything extended.
- *"Select the roofs in the box from -500,-500,2500 to 12500,38500,9000 mm, then extend one to meet the other in
  {3D}, at most 10000 mm."* (OY4 b) Pass on 2024: *"NOTHING MET"* - neither footprint roof's gable end faces the other. Fail: a change.

**3. OY6 and OY7's first half (Wing F), Revit 2024.** First add Wing F by hand as OY6 says (a roof by footprint,
*Generic - 400mm*, Level 2, 4000,11000 to 8000,17000 mm, east and west edges Defining Slope 30 degrees) and **write
down each line's Defines Slope and Slope**; add the one wall the file's header asks for; save. Then:

```text
python tools/batch-prove.py tools/jobs/pk-pg-oy-roofjoin-oy-revit2024-2026-11-21.yaml --release 2024 --only extend-roof-to-roof --replace --session <pid>
```

Pass: negative `maxExtendMm=500` refused, Wing F's sketch as it was; positive *"EXTENDED: roof by footprint ...'s
end line <id> moved <needMm> mm out ... every footprint line kept its slope"*. **If Revit refuses the sketch edit or
the read-back throws, copy Revit's words exactly** - that is row 5b-1930's answer.

**4. OY6's look - the chat, on a COPY saved as `roofjoin-oy-look`:** *"Select Wing F and the main roof, then extend
Wing F to meet the main roof in {3D}, at most 10000 mm."* Press **Keep**. Look: Edit Footprint - the south line moved
north by needMm, east and west lines lengthened, every line's Defines Slope and Slope as written down; Cancel.
A section through x = 6000 - Wing F's ridge meets the main roof's slope, no gap. Then **Undo** (Ctrl+Z once) and
check Edit Footprint is back as it was. Fail: a slope changed, a gap, or Undo needing more than one step.

**5. OY7's second half (a hip):** on the same copy, set all four of Wing F's lines to Defines Slope, then type
*"Extend Wing F to meet the main roof in {3D}, at most 10000 mm."* Pass: *"NOTHING MET ... (a roof by footprint is
measured from its gable ends - lines that define no slope)"*. Fail: anything extended.

**6. OY3's sections and OY5 - the owner's hands, on two copies.** Copy A: the chat sentence of job 1's positive
(*"Select the wing roof and the main roof and extend the wing to meet the main roof in {3D}, at most 10000 mm"*),
**Keep**. Sections through x = 6000 (the wing's ridge reaches the slope - dimension it: it should equal needMm) and
x = 4500 (the end goes through the slope and on under it). Copy B, as saved before: **Modify > Join/Unjoin Roof** -
the wing's north end edge, then the main roof's south slope. Write down the wing's Extrusion End both ways; the
difference should be the card's nearest-to-farthest spread (5067 - 3066 = 2001 mm on 2026-11-21).

**7. OY8 - Revit 2020, a model the owner builds.** *(Written for version 2. On version 3 the pass is OY6's: the roof is
extended.)* The proof is on 2020, so no job file runs here: build roofjoin-oy
again on Revit 2020 with Wing F (the recipe is in `tools/jobs/oy-roofjoin-oy-revit2020-2026-11-21.yaml`'s header),
save it under `%TEMP%\heron-work`, then type *"Select the roofs in the box from -500,-500,2500 to 12500,17500,9000 mm,
then extend Wing F to meet the main roof in {3D}, at most 10000 mm."* Pass: `refused` *"Both roofs are roofs by
footprint, and Revit 2020's API has no sketch editing for an add-in (SketchEditScope came in 2022) ... Modify >
Join/Unjoin Roof ... Nothing was changed"*. Fail: any other words, or a change.

### The 2026-12-28 run - Revit 2024: OY6 and OY7, version 2, then version 3

Run by a session on the owner's PC, on a scratch model, every run a dry run unless it says kept.

| # | What was run and what came back | State |
|---|---|---|
| OY6 | Version 2, `maxExtendMm=10000`: `refused`, *"Revit says this roof's sketch cannot be edited from an add-in"* - `IsSketchEditingSupported` is false for a footprint roof's sketch, so version 2's way could never work | **FAILED** on version 2 |
| OY6 | Version 3 as first written, which lengthened each side line in one step, by three calls one behind the other: all three refused at the commit, *"Base sketch for roof is invalid"*. **Why, read back before the commit:** the end line went, and a side line given a longer curve along its OWN direction stayed as it was, with no word from Revit - wanted 1518000,6000 to 1518000,17000 mm, read 1518000,11000 to 1518000,17000 - so the corners stood open | **FAILED** on version 3's first form |
| OY6 | The way version 3 now uses, as a probe on the same code: each side line's moved end first stood aside, then put where it belongs. KEPT in the run and rolled back: `extended` 1, the wing 6000 mm long before and 11000 after, its two slopes 30 degrees and the other two lines none as before; asked again, *"already meets ... 0 mm"* | **the way is seen to hold**; version 3 as it stands is owed |
| OY6 | **Version 3 as it stands (91be5e34b), KEPT**, on a new wing 4000 x 6000 mm, its long edges sloping 30 degrees, 5000 mm from the main roof: `extended` 1, the end line moved 5000 mm out, *every footprint line kept its slope*. Read back by another tool: the side lines 11000 mm long at 30 degrees, the ends with no slope, the wing's box 4000 x 11000 mm. The same call again: REFUSED, *already meets ... 0 mm* | **PASS** |
| OY7 | Version 3 as it stands: `maxExtendMm=500` REFUSED, 5000 mm needed; the hip REFUSED, *NOTHING MET* | **PASS**, both halves |
| OY7 | Version 2: `maxExtendMm=500` refused with the distance, nothing changed; all four edges Defining Slope, *"NOTHING MET"*. The first half again on version 3: refused, right | **PASS**, both halves |

### The 2026-11-21 run - Revit 2024 (build 24.3.60.12), add-in 0.2.0+c9af86d1

*roofjoin-oy* was built through Heron on Revit 2024, saved as `%TEMP%\heron-work\runs-1121\roofjoin-oy.rvt`:
`CREATE_FAMILY_DOCUMENT` from `DefaultMetric.rte` (it ran with no transaction group open in the model in front, D-192);
Level 2's Elevation 4000 -> 3000 mm by `WRITE_ELEMENT_PARAMETERS`; the main roof by `CREATE_FLOOR` (DRAFT v4, its one
kept run, D-119) and `SLOPE_ROOF_EDGES` gable at 30 degrees - edges 2 and 4, 12000 mm, read back; its copy 30000 mm
north by `COPY_ELEMENTS`; a grid *Wing* from 4000,-6000 to 8000,-6000 by `CREATE_GRIDS`, and the wing by
`CREATE_EXTRUSION_ROOF` (DRAFT v2, its one kept run) on the reference plane it drew along that grid. **The far roof is
a COPY of the wing moved 16000,6000,0** - x 20000 to 24000, y 0 to 3000 - not a second roof on a plane *Far*: the same
place, facing nothing. Boxes read back by `REPORT_BOUNDING_BOX`: main roof (0,0,3000) to (12000,8000,5771) mm; its copy
y 30000 to 38000; the wing 4000 x 3000 x 1617 mm from (4000,-6000,3038); the far roof from (20000,0,3038). The wing's
Extrusion Start 0 and End 3000 mm as `CREATE_EXTRUSION_ROOF` read them back.

**One word of OY1 does not hold, and nothing below depended on it:** Revit takes the extrusion profile as the roof's
TOP, so the wing's eaves underside is at 3038 mm - 38 mm above Level 2, not 500 mm above it.

| # | Release | What was run and what came back | State |
|---|---|---|---|
| OY1 | 2024 | Built as above | **done** - the far roof by copy |
| OY2 | 2024 | `batch-prove` negative, run first, `maxExtendMm=500`: `extended` 0, `refused` *"roof by extrusion 352563 'Generic - 400mm' has to extend 5067 mm to meet roof by footprint 352517 'Generic - 400mm', more than the 500 mm allowed. Nothing was changed"*, rolled back | **PASS** |
| OY3 | 2024 | Positive, `maxExtendMm=10000`: `extended` 1, `extendedRoof` 352563, *"EXTENDED: ... Extrusion End is 8067 mm (was 3000 mm), and its end moved 5067 mm toward roof by footprint 352517 ... read back off the roof's geometry, its other end where it was"*; report *"4 of 6 point(s) of its end meet the upper face ..., nearest 3066 mm, farthest 5067 mm away"*, the other end 0 of 6; a finding that the flat end went to its FARTHEST point. `needMm` 5067 lies between 3000 and 7000 and equals the estimate made before the run: the 3000 mm gap plus the main roof's slope climbing from its eave top (3000 + 400/cos 30 = 3462 mm) to the wing's ridge top (4655 mm), (4655 - 3462) / tan 30 = 2067 mm. Measure-only run, `maxExtendMm` left out: *"MEASURED, NOTHING CHANGED: ... has to extend 5067 mm for its end to meet roof by footprint 352517 ... (its nearest point is 3066 mm away). To extend it, ask again with maxExtendMm at least 5067"*. Every run rolled back, so the sections through x = 6000 and 4500 were not looked at | **PASS** - the two sections are the owner's look, with OY5 |
| OY4 | 2024 | (a) the far roof and the main roof, `maxExtendMm=50000`: *"NOTHING MET: no ray from either end of a roof by extrusion met the upper face of the other roof in the 3D view '{3D}' ... Nothing was changed"*, both ends of roof 352582 0 of 6. (b) the main roof and its copy: *"Both roofs are roofs by footprint, and this tool does not extend a roof by footprint on Revit 2024 ... Modify > Join/Unjoin Roof ... Nothing was changed"* | **PASS** |
| OY5 | - | Needs the owner's hands | **NOT RUN** |

The proof draft was `brain/proof-drafts/extend-roof-to-roof.yaml` on the owner's PC. **Signed the same day:** Ajmal PS
signed it on 2026-11-21 (pull request #1178), and version 1 was PROVEN. Then pull request #1168 merged version 2, so
the card is DRAFT again and that proof is the record of version 1 only - `python tools/check-signatures.py` lists it
as STALE. Version 2 needs OY2 to OY4 run again and OY6 to OY8 run, then a new signature (written 2026-11-21 by the
review of that day's merges).
