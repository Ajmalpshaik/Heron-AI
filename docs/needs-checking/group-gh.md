# Needs checking — Group GH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group GH - what each element passes through in the links, and a parameter against its thickness: `FIND_CLASHES` version 3 (2026-10-17)

**Tracked as GitHub issue [#991](https://github.com/Ajmalpshaik/Heron-AI/issues/991) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `find-clashes` moved from version 3 (this group) to version 4 (2026-11-01, after `select-touching` was merged into it) and is PROVEN there (2026-11-02, Project2, Revit 2024, host only: `includeLinks` false, `includeHost` true, a wall made by `create-wall` and a duct run through it). GH5 is struck; every other item reads a linked model, a typed parameter, or Revit 2021 and later, and was not run.

Asked 2026-10-15 on a real project ([row 5b-760](../fragment-issues/section-5b-rows-751-775.md)),
`4355-BHVD-3D-21P60-ST001I`, Revit 2020 - read only, never written to, and not to be used for any row
here: *"check all the cut-out wall width"*. Eighteen opening families `TRG_GEN_CutOut_Rectangular_HVAC`
carried `Wall Width` 255 or 260; three read probes found the architectural link holds no walls there, the
structural link only a 30 mm wall type `WL T0010` inside each opening's box, 93-128 mm off its centre, an
Air Terminal 305 mm deep (`HVAC_VERTICAL_LOUVER`) at twelve louvre openings, and damper actuators
(Electrical Fixtures) of the electrical link in some. No tool could say any of it.

Version 3 of [`FIND_CLASHES`](../../brain/fragments/find-clashes/fragment.yaml) (FRG-QA-003) adds
`categories` (left out: version 2's building list; `all`; or names), `includeHost` (this model too) and
`compareParameter` (a length on each element), and answers in `passedThrough` (each element, everything it
passes through, with category, 'Family: Type', thickness and side), `comparison` (every difference) and
`mismatched` (this model's elements that differ). With the three left out it answers as version 2 did.
The card is **DRAFT**, as version 2 was.

**Already done, 2026-10-17, in a cloud container with no Revit:** compiled on all eight releases 2020-2027
(`python tools/check-fragments-compile.py`, every fragment), the proof job file dry-run (`WOULD RUN`), and
routing measured main against branch - the row says what moved. **Nothing below has run.**

**THE MODELS for every row:** a new, unsaved project from the default metric **Mechanical** template linking
a small SAVED test project `HeronClashLink.rvt` origin to origin - both made as
[`tools/jobs/find-clashes-v3-link-2026-10-17.yaml`](../../tools/jobs/find-clashes-v3-link-2026-10-17.yaml)'s
header says. Never a 4355 model.

| # | Run | Look for |
|---|---|---|
| **GH1** | **NOT RUN - the proof.** `python tools/batch-prove.py tools/jobs/find-clashes-v3-link-2026-10-17.yaml --dry-run`, then without `--dry-run`, after filling in the two duct ids and the host's title. Then read [`brain/proof-drafts/find-clashes.yaml`](../../brain/proof-drafts/README.md), `python brain/heron_validate.py accept find-clashes --by "Ajmal PS"` and set `heron-status: PROVEN` - on his word | positive (D1, 300 wide, through the 200 mm linked wall): `mismatched` holds D1 and `comparison` reads "1 element(s) differ, 0 agree" and "Width 300 mm - 100 mm MORE than HeronClashLink (or HeronClashLink.rvt - the link's title, which follows whether Windows shows file extensions): Walls 'Basic Wall: Generic - 200mm' (id N in the link), wall 200 mm thick, centre 1000 mm to the wall's exterior (or interior) side of the element's centre"; negative (D2, 200 wide, through the same wall): `mismatched` EMPTY and "0 element(s) differ, 1 agree". **A comparison counting D2 as agreeing while its line says another wall thickness is a FAIL whatever the verdict says** **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH2** | **NOT RUN - the second route.** Revit's own Tape Measure across the linked wall's two faces in the host's plan (Tab into the link), and D1's `Width` in Properties; then the wall's flip arrows in the link | 200 mm and 300 mm, and the exterior side GH1 named agrees with the flip arrows. Two routes agree **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH3** | **NOT RUN - any category.** D1's run with `categories` `all`, the link's door at 0,3000 in the wall, and a fourth duct through the door; then the same with `categories` left out | with `all`: that duct's `passedThrough` line names the Doors element, with "N mm deep along the element's run" - and the wall only if the duct also meets it beside the door, because a door cuts its opening out of the wall's solid; with categories left out: the door is NOT named (version 2's building list has no doors) and `linkedMatches`' summary reads "clash with its walls, floors, roofs, ceilings, columns, beams, foundations or stairs" **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH4** | **NOT RUN - a misspelt category.** `categories` "Wals, Doors" | `linkedMatches`' first line and `passedThrough` read "NOTHING WAS LOOKED FOR, in the links or here - 'Wals' is not a category this model knows", `linksSearched` 0, `comparison` "NOT compared". Nothing read for Doors either **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| ~~**GH5**~~ | **NOT RUN - this model.** A 200 mm wall drawn in the HOST from 5000,-4000 to 5000,4000, a duct through it, `includeLinks` false, `includeHost` true, `categories` Walls | "this model: Walls 'Basic Wall: Generic - 200mm' (id N), wall 200 mm thick, ..." and the duct itself never named; `clashes` empty, because `against` was blank **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `find-clashes` v4 proof, 2026-11-02, Project2, Revit 2024, rolled back: `includeHost` true, `includeLinks` false, `categories` Walls, a wall and a duct through it, `against` blank - findings *This looked in THIS MODEL for Walls* and *Nothing was given to check against*, `clashes` empty; negative `categories` Planting finds nothing. The wall type was Exterior - Brick on Mtl. Stud, not 200 mm generic, which does not change the case. |
| **GH6** | **NOT RUN - not a length.** `compareParameter` "Comments" (text), then "Mark" | "'Comments' not a length on 1 element(s)", nothing compared, `mismatched` empty **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH7** | **NOT RUN - one name, two parameters.** A project parameter named "Width" (Length, instance) bound to Ducts beside the built-in one, then GH1's positive | "'Width' NOT READ - 2 parameters share that name on 1 element(s)", never either value (D-54 s3, 5b-203); `mismatched` empty. Remove the parameter afterwards - the project is never saved anyway **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH8** | **NOT RUN - an element with no solid.** A generic model family that is ONLY a void (or the owner's cut-out family, if it is one), placed so its box takes in the linked wall, `includeLinks` true | either its hits read "(box)" and `linkedMatches` says it was tested by its bounding box - or, if Revit gives it no box, it is NOT tested and named so. Write down WHICH: whether a void-only family has a box is not known here **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH9** | **NOT RUN - the job's own family, in the test project.** The owner's `TRG_GEN_CutOut_Rectangular_HVAC` loaded into the host from the company library (never saved out of a 4355 model by Heron), placed in the 200 mm linked wall with `Wall Width` 255; `compareParameter` "Wall Width", `categories` Walls | "Wall Width 255 mm - 55 mm MORE than ... wall 200 mm thick" and a side matching where it was placed. If the family has no solid, GH8's "(box)" too. Whether its "front" is the face its maker meant is read here, not assumed **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH10** | **NOT RUN - the real job, as a READ.** On `4355-BHVD-3D-21P60-ST001I` with the 18 openings selected: `categories` "Walls, Air Terminals, Electrical Fixtures", `includeLinks` true, `compareParameter` "Wall Width". Not a proof (a real project, D-30 wants a test one) - the answer the modeller asked for | the 30 mm `WL T0010` walls reading "wall 30 mm thick", 93-128 mm off each centre as the probes found, `HVAC_VERTICAL_LOUVER` 305 mm deep at the louvre openings, the actuators named, and every Wall Width of 255 or 260 listed as differing. Anything else is a finding for the row **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH11** | **NOT RUN - version 2 unchanged.** Any version 2 call with `categories`, `includeHost` and `compareParameter` all left out - FIND_CLASHES' own version 2 cases in [`tests/cases.yaml`](../../brain/fragments/find-clashes/tests/cases.yaml) | `clashes`, `clashing`, `clear`, `notChecked`, `findings` and `linkedMatches` just as version 2 gave them; `comparison` "No parameter named - nothing compared"; the one new word is a no-solid element tested by its box (GH8) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |
| **GH12** | **NOT RUN - Revit 2021 to 2027.** GH1 on any later release. The length check goes through `Definition.GetDataType` from 2022 and `ParameterType` before it, by reflection; only 2020's branch is in GH1 | as GH1 **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `FIND_CLASHES` moved on since this check was written. Version 4's proof is host-only; this item's linked or typed case was not run. |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `FIND_CLASHES` reads PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS, 2026-11-02,
on Project2 (5,909 elements), Revit 2024, session 57392. So where this page calls a card named here DRAFT, or says
nothing has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether
GH1 to GH12 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written 2026-12-09 (J10, a cloud session, no Revit; nothing was run).* `find-clashes` is PROVEN at version 4
(host only), so `batch-prove` answers `ALREADY` and the old job file
[`find-clashes-v3-link-2026-10-17.yaml`](../../tools/jobs/find-clashes-v3-link-2026-10-17.yaml) no longer runs as a
proof. Every row below is read **in a chat**, by eye, and changes nothing. **Set up once:** make the two models exactly
as that job file's header says (`HeronClashLink.rvt` saved with the 200 mm wall and the door at 0,3000; an unsaved
Mechanical host linking it origin to origin, with ducts D1, D2 and D3). Never a 4355 model, except GH10, which is a read.
In every answer read the binding note first: the ducts handed in, `includeLinks` true. **Fail, every row:** anything
from the link selected in Revit; a line that names the wrong wall thickness.

- **GH1** - select D1 and D2. Type: *"What do these ducts pass through in the link? Compare their Width with the wall
  thickness, walls only, including the links."* Pass: D1 differs - *"Width 300 mm - 100 mm MORE than HeronClashLink ...
  wall 200 mm thick, centre 1000 mm to the wall's ... side"*; D2 agrees; the comparison reads *1 element(s) differ, 1
  agree*. Fail: D2 counted as agreeing while its line names another thickness.
- **GH2** - by hand, no chat: Tape Measure across the linked wall's two faces in the host plan (Tab into the link), and
  D1's Width in Properties; then the wall's flip arrows in the link. Pass: 200 mm and 300 mm, and the side GH1 named
  agrees with the flip arrows.
- **GH3** - draw a fourth duct through the door at 0,3000 first. Select it, type: *"What does this duct pass through in
  the link? All categories."* Then again without *"All categories"*. Pass: with all, its line names the Doors element
  and *N mm deep along the element's run*; without, the door is not named.
- **GH4** - select D1, type: *"What does this duct pass through in the link? Categories Wals, Doors."* Pass: *"NOTHING
  WAS LOOKED FOR ... 'Wals' is not a category this model knows"*, `linksSearched 0`, nothing compared.
- **GH6** - select D1, type: *"Compare its Comments with the wall it passes through in the link."* then the same with
  *Mark*. Pass: *"'Comments' not a length on 1 element(s)"*, nothing compared, nothing mismatched.
- **GH7** - add a project parameter *Width* (Length, instance) to Ducts by hand first. Then GH1's sentence. Pass:
  *"'Width' NOT READ - 2 parameters share that name"*, never either value. Remove the parameter afterwards (Ctrl+Z).
- **GH8** - place a generic model family that is only a void so its box takes in the linked wall. Select it, type:
  *"What does this pass through in the link?"* Write down which: its hits read *(box)*, or it is named as not tested.
- **GH9** - load `TRG_GEN_CutOut_Rectangular_HVAC` from the company library (OWNER: its path), place it in the linked
  wall, Wall Width 255. Select it, type: *"Compare its Wall Width with the linked wall's thickness, walls only."* Pass:
  *"Wall Width 255 mm - 55 mm MORE than ... wall 200 mm thick"* and a side matching where it was placed.
- **GH10** - a READ on `4355-BHVD-3D-21P60-ST001I`, not a proof. Select the 18 openings, type: *"What do these openings
  pass through in the links - walls, air terminals and electrical fixtures? Compare Wall Width with the thickness."*
  Pass: the 30 mm `WL T0010` walls, `HVAC_VERTICAL_LOUVER` 305 mm deep at the louvres, the actuators named, every Wall
  Width of 255 or 260 listed as differing. Anything else is a finding for this row. Discard nothing - nothing changes.
- **GH11** - select D3, type: *"Check this duct for clashes with the linked model."* (no categories, no compare).
  Pass: answers as version 2 did; comparison reads *"No parameter named - nothing compared"*.
- **GH12** - GH1 again on a later Revit (2024 is on the PC; the host and link made again there). Pass: as GH1.
