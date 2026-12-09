# Needs checking — Group MX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group MX - the lines on named layers of a CAD drawing drawn as real ducts or pipes with their fittings, sized from tags read off a picture: `DRAW_MEP_FROM_CAD` and the `cad-to-mep` method (2026-11-09)

**Tracked as GitHub issue [#1001](https://github.com/Ajmalpshaik/Heron-AI/issues/1001) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

The owner's ask: [31 research](../31-research.md) section 5 item 6, *"CAD lines to ducts and pipes - read
the CAD layer, ask size and type, draw the run"*, and his words of 2026-11-09: *"NOT ONLY FROM THE LAYERS. IF I
SAY UNDERSTAND FROM THE CAD, IT WILL TAKE THE SCREENSHOT AND IT WILL UNDERSTAND LIKE THAT ALSO"*. Made NEW, at
DRAFT, with a method for the whole job. It overlaps `EXTRACT_CAD_CURVES`, `CREATE_MEP_RUNS` and
`FIT_MEP_JOINTS` (all PROVEN) - none was edited; widening a PROVEN one would send it back to DRAFT and out of
the chat's reach ([D-117](../DECISIONS.md)). The overlap, the merge planned once this is proved and the
picture-to-model question are [FRAGMENT-ISSUES row 5b-1481](../fragment-issues/section-5b-rows-1476-1500.md).

| What | Where | What it does |
|---|---|---|
| `DRAW_MEP_FROM_CAD` (MODIFY) | [`brain/fragments/draw-mep-from-cad`](../../brain/fragments/draw-mep-from-cad/fragment.yaml) | The CAD link or import selected, or named (`cadName`); every Line and PolyLine segment on the layers named (exactly, case and all - one missing refuses the call and lists the layers); arcs, splines, lines not flat, pieces under `minLengthMm` and blocks counted and skipped. DOUBLE (auto for a duct): two parallel lines `minWidthMm`-`maxWidthMm` apart, overlapping, with no third parallel line between, are one duct on their centreline, the spacing its width - a line with one possible partner paired first. SINGLE (auto for a pipe): one line, one run. Pieces in one line, one width, under `bridgeMm` apart are one run, except across a point on another run. Joints, nearest first: two ends whose lines cross within `bridgeMm` (or half a width) - elbow; an end on the side of a run within half its width - tee (two at a point, cross); two in-line ends of different widths - transition; a small overshoot trimmed; never carried across another run; runs crossing in their middles listed as clashes. Sizes: each `size@x,y` hint to the one run nearest it within `hintReachMm`; carried across a two-way joint; else the default, listed; in double mode the width is the spacing rounded to `sizeStepMm`, a hint winning and the disagreement listed; a pipe's spacing never used as a size. `previewOnly` draws nothing and lists every run (`runsFound`). Then each run as one duct or pipe at the level's elevation + `middleElevationMm`, sized and read back; each joint's ROOM checked first - every leg against the fittings at both its ends on a safe estimate (elbow 1.5 x the largest size there, tee, cross, transition 1 x, tap 1 x the branch, plus a margin), a joint without room skipped and listed in `failedJoins` before Revit is asked; then the fitting by the type's routing preferences in its own SubTransaction - a TAP on an uncut main where the type prefers taps - a fitting Revit refuses by throwing taken back alone; a joint where a run was not drawn gets none. A failure Revit only POSTS is handled at the executor's commit and rolls the WHOLE call back, one undo (`allOrNothing` true: any unfitted joint does). ONE CAD per call; more selected, a Revit link selected, or a name found only inside a Revit link - refused in words; a layer missing from a view-only import - "may be turned off in that view". Above `maxRuns` (500) refused before anything is made, and more than 40 pieces per run allowed before any search; every search in a grid. One undo |
| `cad-to-mep` (method) | [`brain/skills/cad-to-mep.yaml`](../../brain/skills/cad-to-mep.yaml) | `heron_method`: find the CAD, survey its layers (`EXTRACT_CAD_CURVES`, no layer named), look at the plan (`revit_view_image`), decide each layer's meaning WITH the modeller, preview, place the tags read off the picture, draw, look again, Keep or Discard |

**The review of 2026-11-09 (d16d2c8) and what changed.** An independent review found that the per-fitting
SubTransaction does not keep the rest when Revit POSTS a failure - the executor's commit rolls the whole call back
- so the room each fitting needs is now checked before Revit is asked; it found the Taps routing preference
ignored (now a tap on an uncut main), a crossing drawn with a break joined, a drawn centreline pairing as two
half-width ducts, neighbouring ducts able to pair as false ducts, the cost unbounded by `maxRuns`, a losing hint
counted as used, an incomplete joint given a wrong fitting, sizes carried across transitions, and the method
naming the wrong tool for the CAD list and an impossible look while Keep or Discard is open. Each is fixed or
said; row 5b-1481 has the list.

**What is done and what is not.** The card compiles on all eight releases, 2020 to 2027, with the whole library
(`tools/check-fragments-compile.py`, 2026-11-09, a Linux container). Every Revit member it uses is in the card's
compatibility note, looked up with `tools/api-surface --members`; there is no version branch. Its geometry - the
part between reading the CAD and calling Revit - was lifted unchanged into a scratch console program with a
stand-in point type and run on four hand-made layouts: a double-line main with a tee branch and a square corner;
two ducts side by side 200 mm apart; a width change drawn with tapered lines; single-line pipes with a tag break,
a bend drawn as an arc, a branch stopping 10 mm short of the main, a parallel pipe 150 mm away, a line crossing
the main and a plain X; a cross and a T drawn as touching lines. Each gave the runs, joints and sizes expected,
after four defects that run found were fixed (a branch end joined as a far corner instead of a tee; an X
trimmed into corners; a cross merged into one line through the main; one tag sizing two runs). After the
review, eight more: four double-line ducts side by side at gaps of 150, 300 and 120 mm with edges broken in
three places (four ducts, none doubtful); a duct with its centreline drawn on the layer (dropped, full width);
a single-line and a double-line crossing drawn with a break (left unjoined, listed); the first layout with a
Taps type (the main uncut, one tap); two hints near one run (the nearer used, the other listed); a transition
with one side tagged (not carried); a duct with a stray parallel line (paired, marked DOUBTFUL); and 20,000
pieces - 100 ducts with broken edges - paired, joined and listed in 0.66 s. The room check, the taps, the
fittings and everything else that calls Revit was NOT exercised there. That is the arithmetic on made-up lines,
not Revit: **nothing here has run in Revit.** The card was DRAFT when this was written; it is PROVEN version 1 now (see the note under the table).

**Not known from the assemblies, and recorded here rather than guessed** (the rows below measure them): whether
`GetInstanceGeometry` of a linked DWG hands back each layer's Lines and PolyLines as EXTRACT_CAD_CURVES found on
its own proof, and whether a real drawing's ducts are plain lines or blocks (MX2, MX12); whether
`NewElbowFitting` and `NewTeeFitting` place fittings on ducts drawn to the joint point with no room left for
the fitting - Revit trims the ducts when it can, and a leg shorter than the fitting is refused (MX5, MX6);
whether a fitting refused inside its SubTransaction leaves a warning Revit raises only when the outer
transaction commits, which would undo the whole call however `allOrNothing` is set (MX6); how long a floor of
linework takes (MX8).

**The picture and the model.** Until 2026-11-09 `revit_view_image` gave the picture and the view's name, never
its crop extents or scale, so a tag's position on the picture could not be turned into model coordinates exactly;
the method gave each tag the middle of the run it labels, from the preview's `runsFound`. **Since 2026-11-09, on
the owner's word, the capture's reply carries a NAMED PLAN's scale, crop state, annotation crop state, crop shape
and the crop's four corners in internal mm** (`RevitCapture.PlanFrame`, read only, compiled 2020-2027, NOT RUN) -
the corners only when the crop box's axes are the view's own right and up, and `planFrame: unavailable` with the
exception's type when Revit throws. `revit_view_image` turns them into ONE line - the four corners and the formula
from a place on the picture, as a FRACTION of its width and height (u across, v down, 0 to 1), to model x and y,
because the chat may be shown the picture scaled down and never sees its own pixels - only for a floor,
engineering or area plan whose crop is on, a plain rectangle, with the annotation crop off, whose corners are
square and not mirrored, and only when the picture's own shape is the crop's. A ceiling plan is refused until
MX19's ceiling step has run. Anything else is one line saying why; the method falls back to the middle of the run.
**Whether Revit's picture fills the crop edge to edge is not known** - the API says only that FitToPage fits "the
whole view" - so MX19 measures it. Row 5b-1481 has the detail, and the independent review of ed899b5 that moved
the line from pixels to fractions.

**Routing.** Measured 2026-11-09 with `tools/score-routing.py --sentences` (54 sentences frozen before the card
was written: 8 for it, 34 of the neighbouring cards' own words, 12 questions about a drawing; lexical and model -
the re-ranked backends NOT ASKED) and `tools/check-routing.py`, on this tree against the same tree without the
card, and again after the review's changes. Row 5b-1481 has the result. **A CONDITION FOR PROMOTION TO PROVEN:**
*"what size are the ducts on this cad drawing"* - a question - reaches this write on both backends, and is settled
before the card is signed: a read that answers it, or the owner's recorded decision that it may stay.

**The model - a SAVED scratch copy of Project1, Revit 2020** (the new project `CREATE_MEP_RUNS` was re-proved
on), with ONE test DWG linked. Never a working model. Every run below is rolled back except the arrangement
(MX1) and MX9's one run. The job file is
[`tools/jobs/draw-mep-from-cad-mx-2026-11-09.yaml`](../../tools/jobs/draw-mep-from-cad-mx-2026-11-09.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`, `--session
<process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **MX0** | *Open.* Revit 2020, the scratch copy, Changes on at the ribbon | The title bar names the scratch copy |
| **MX1** | *Arrange, and KEEP it.* Make or take a small test DWG - a copy of a real Gulf-project background cut to one area is best - holding: on ONE layer a DOUBLE-LINE supply duct layout (a main about 600 wide, one tee branch about 400, one square corner, one radius elbow drawn as an ARC, the main's line broken for a tag, end caps), with its size tags as TEXT; on ANOTHER layer a SINGLE-LINE chilled water layout (supply and return side by side, one tee, one bend drawn as an arc, a tag "Ø100"). Link it into the copy on Level 1 (Insert > Link CAD, Auto - origin to origin). **Record** the file name and both layer names exactly, and write them into the job file if they differ from MX-TEST.dwg, M-DUCT-SA, M-PIPE-CHWS. Save | The DWG showing in the Level 1 plan; the names recorded |
| **MX2** | *The survey, and the D-30 negative - THE NEGATIVE FIRST.* `EXTRACT_CAD_CURVES` with the DWG selected and no layer named (a READ in effect - it creates nothing); then the job file | The survey lists both layers with their counts. Negative: refused naming ZZZ-NO-SUCH-LAYER and listing the layers, **nothing drawn**. Positive: created one duct per run, fittings the elbows (2) and the tee (1), failedJoins empty, layersRead "taken as double lines" with 1 arc skipped, skippedWhy counting the end caps |
| **MX3** | *The preview.* The positive's call with previewOnly true | **Nothing new in the model.** runsFound: the span, then each run - the main split at the branch, the branch, the leg after the square corner, the leg after the arc - with "width from the spacing, height default"; findings saying PREVIEW - NOTHING WAS DRAWN. Record the run count against what the plan shows |
| **MX4** | *Size tags off the picture - the AI half.* In a chat: `revit_view_image` of the Level 1 plan; read every tag off the picture; turn each into size@x,y as the `cad-to-mep` method's step 5 says (the middle of the run it labels, from MX3's runsFound). **Record** the hints line, and which tags could not be read at that picture width | Every tag in the DWG read correctly, or named as unreadable. A preview with the hints: **every hint used** (findings "N of N size hint(s) used"), each run the tag beside it names, the run after the arc carried from its tagged neighbour |
| **MX5** | *A T and corners, drawn.* The positive with MX4's hints, rolled back - look before it rolls back if the run allows, else in MX9 | fittings 2 elbows and 1 tee, Revit's own from "Mitered Elbows / Tees"; every duct the size its tag says (Properties: Width, Height); sizeConflicts naming any tag that disagrees with its lines; runsWithoutSize only the untagged runs no tagged run continues into |
| **MX6** | *No room, and a failure Revit posts.* In a further copy: (a) shorten one leg of the square corner in the DWG well below 1.5 x its width; (b) a second corner whose leg is JUST longer than the card's estimate (1.5 x the width plus 50 mm at each end) but shorter than the type's real elbow, if the type's elbow is longer - else NOT COVERED. Then the positive, rolled back; then (a) with allOrNothing true | (a): failedJoins "the elbow - no room - run N is X mm long and would need about Y mm ... left unfitted", **no fitting asked of Revit there**, the other fittings placed, the call kept. (b): **record what Revit does** - an elbow placed, or the WHOLE call rolled back with Revit's words ("modified to be in the opposite direction") - the card says the second is what happens when the estimate is short; if it happens on ordinary drawings, the estimate is raised. allOrNothing: the whole call rolled back, the message naming the corner |
| **MX7** | *Single-line pipes.* layerNames M-PIPE-CHWS, drawAs pipe, systemType "Hydronic Supply", runType "Standard", middleElevationMm 3000, defaultSize d25, sizes "Ø100@<the tag's run middle>", rolled back | Supply and return drawn as **two pipes, never paired**; the tagged run 100, the run after the arc bend 100 ("carried"), the rest 25 and listed; an elbow at the bend, a tee at the tee; a size the pipe segment lacks named "asked ..., Revit made it ..." |
| **MX8** | *A layer with arcs, and a large layer, and its time.* A layer of the real background with many radius elbows drawn as arcs and several hundred lines - previewOnly true, then drawn, rolled back | skippedWhy counting the arcs; each straight pair either side joined by an elbow, not left open. **Record the time** and the run count; above a minute, the default maxRuns of 500 is for the owner to lower |
| **MX9** | *Kept, through the chat, on the modeller's yes* (`try-once` takes a DRAFT only and this card is PROVEN). MX5's call on the saved copy, the Level 1 plan in front | Keep or Discard. Look: every duct over its CAD lines, none where the drawing has none, fittings at the corners and the tee, sizes as tagged. One Ctrl+Z (before Keep) takes everything away |
| **MX10** | *Each refusal.* cadName "ZZZ No Such.dwg"; nothing selected and cadName left out; layerNames in the wrong case; one real layer and one not; drawAs pipe with the duct type; drawAs duct with "Hydronic Supply"; drawAs "cable tray"; defaultSize "d200" on the rectangular type; sizes without @; maxRuns 2 - each rolled back | Each refused in its own words, **nothing drawn**; the wrong-case layer and the half-real list name the real layers |
| **MX11** | *Mode obeyed.* mode single on the duct layer, previewOnly; mode double on the pipe layer, previewOnly | Single: two runs per duct, unpaired, at the default. Double on pipes: supply and return paired as one - the reason auto never pairs a pipe layer - and findings saying how much paired |
| **MX12** | *What a real drawing may hold.* A block on a named layer; a curve with its ends at different heights; a CAD imported "current view only"; the same DWG placed twice and named; a layer holding only text - each where a real background has one, rolled back | Blocks counted "not opened"; the curve counted; the view-only import read through its own view; placed twice - refused, select one; text only - refused, no straight line, nothing drawn. Each a drawing has not got: **NOT COVERED** |
| **MX13** | *Revit 2025 or later.* The copy upgraded on a further copy in Revit 2025, 2026 or 2027: MX2's two legs, rolled back; MX9's look on a kept copy | As MX2 and MX9 - the same runs, joints and sizes as on 2020 |
| **MX14** | *The whole method in a chat.* "understand from the CAD and draw the ducts" in a chat with Heron | The host calls `heron_method` for `cad-to-mep`, lists the CAD with `revit_imports`, surveys the layers, takes the picture, **asks** which layer is which before drawing anything, and, the card being PROVEN, runs the draw in the chat on the modeller's yes (Keep or Discard); never through another tool. After Keep, a picture of the PLAN view |
| **MX15** | *Taps.* MX5's call with runType a duct type whose routing preference is Taps ("Mitered Elbows / Taps" where the project has it - record which), rolled back; then the same layout drawn with a Tees type | Taps: the main ONE duct through the branch point, **never cut**, the branch joined by a tap (fittings "1 tap(s)"), findings saying the preference is Taps. Tees: the main split, a tee. Select the tap: its family is the type's tap |
| **MX16** | *A crossing drawn with a break.* In a further copy of the DWG: one chilled water pipe drawn stopping 150 mm either side of another; one supply duct drawn stopping 100 mm clear of either edge of another duct; previewOnly, then drawn, rolled back | Each listed "crossing(s) drawn with a break ... left unjoined"; **no union, tee or cross through the other run**; the stopping ends open |
| **MX17** | *One CAD, and where it is.* Two CADs selected; a Revit link selected; in a further copy, a Revit model holding a CAD linked in, its CAD's name as cadName; a CAD imported "Current view only" with the duct layer turned off in that view - each rolled back | Refused: two selected, both named; the Revit link - a CAD inside a Revit link is not read; the CAD inside the link - named as inside that link; the view-only import - the layer "may be in the drawing and turned off in that view", never "not in the CAD drawing" |
| **MX18** | *A drawn centreline and doubtful pairs.* In a further copy of the DWG: a centreline on the duct layer along the main; a stray line 250 mm beside one duct edge; four ducts side by side 100-300 mm apart - previewOnly, rolled back | The main at full width, skippedWhy naming the centreline; the duct beside the stray line marked "DOUBTFUL PAIR - check" in runsFound and findings; the four ducts paired as four. Record any wrong pairing the picture shows |
| **MX19** | *The picture against the model - two known points, measured by hand and by the chat.* Rebuild and deploy the add-in, restart Revit and the chat. In the scratch copy, on a DUPLICATE of the Level 1 plan: crop ON, crop region visible, annotation crop OFF, not rotated; take two run ends far apart inside the crop from MX3's `runsFound` - internal mm, the numbers the line gives - and note where each is on the DWG. (a) **By hand:** `revit_view_image` of that plan at 1280 px wide, and record its *Model position* line; export the same plan with Revit's own Export Image - PNG, *Fit to 1280 pixels*, horizontal, the plan as the one view selected, the options the add-in uses - and read each point's pixel in a picture viewer that shows the cursor's pixel; divide by the picture's width and height and put the two fractions through the line's formula. (b) **By the chat:** in the same chat, ask it to read the two points' positions off the picture as fractions of its width and height and work out their x and y from the line; then the same at 2400 px wide, where the chat is shown the picture scaled down. (c) The crop region turned by 30 degrees (Rotate the crop in the plan), (a) again. (d) A text note placed OUTSIDE the crop, annotation crop still off. (e) A **reflected ceiling plan** of Level 1 given the SAME crop as the floor plan (one scope box on both) - the server refuses ceiling plans today: picture both, and export both by hand as in (a). (f) The annotation crop ON; then the crop OFF | (a) and (c): **record the difference** in mm from `runsFound`'s numbers - within one pixel's worth of mm, the picture fills the crop edge to edge; a steady offset at the edges is the margin, recorded in pixels. (b): **record the chat's numbers against `runsFound`** at both widths - the error a real chat makes reading a picture, which decides whether `hintReachMm` (1500) holds; at 2400 px it must be no worse than at 1280. **(d): record whether the picture grew** - if it did and the line was still given, the shape check missed it and the server must refuse that case; a tag just outside the crop may also be missing from the picture, which the line says. (e): **record whether the two run ends sit at the same fractions of both pictures** - same edges, same way round, not mirrored. Only then may ceiling plans go back into the server's list, and that change records whether the add-in sends corners for one (`cropCornersMm`) or the reason it does not (`cropCornersWhyNot`). (f): a *No model position* line, never numbers. Negative (D-30): a 3D view by name - *No model position ... not a plan* |

**MX2 in part, 2026-12-05 night (Revit 2024, session 9636, "S1205 Blank", rolled back).** Not the MX1 test DWG: the imported *Linked Room WSHP.dwg* (import 1594320), its single-line layer `M-HVAC-DUCT-CNTR`, drawAs duct, Supply Air, *Rectangular Duct: Radius Elbows / Taps*, 2700 mm, default 400x300, mode single: `created` 12 ducts, `fittings` 1, `failedJoins` 1 (*"the elbow - no room - run 2 is 633 mm long ..."*), every run at the default size (no hints). Negative, layer `ZZZ-NO-SUCH-LAYER`: refused, the drawing's layers listed (`(no layer)` 188, `M-HVAC-DUCT-CNTR` 14, `P-PIPE-CNTR` 15), nothing drawn. Signed by Ajmal PS on his standing word; `draw-mep-from-cad` PROVEN. MX1's double-line DWG, MX3 to MX7 not run.

### Ready to run (2026-12-09)

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #906.

`draw-mep-from-cad` is PROVEN v1 on **Revit 2024** (S1205 Blank, MX2 in part). This group's model is a saved
scratch copy of Project1 in **Revit 2020**, so MX2 there is a proof on a further release (D-131) and the job file
below runs it. Every other item is a check on the proven card: a hand command (rolled back, nothing kept) or a
sentence in the chat (Keep or Discard). **`try-once` no longer applies** - it takes a DRAFT only - so MX9's and
MX14's kept run is made in the chat. Every command: in the Heron folder, after `set HERON_CLIENT_ID=heron-pc`,
with `--session <pid>` added when two Revits are open. Changes on at the ribbon.

- **MX0, MX1 - open and arrange.** Revit 2020, a saved scratch copy of Project1. Make the test DWG as MX1 says
  and link it on Level 1, origin to origin. If its file or layer names differ from `MX-TEST.dwg`, `M-DUCT-SA`,
  `M-PIPE-CHWS`, change them in the job file (not the card). Save. Pass: the DWG shows in the Level 1 plan.
- **MX2 - the proof on Revit 2020, negative first.**
  `python tools/batch-prove.py tools/jobs/draw-mep-from-cad-mx-2026-11-09.yaml --release 2020 --dry-run`, then the
  same without `--dry-run`. Pass: negative refused naming `ZZZ-NO-SUCH-LAYER` and listing the layers, nothing
  drawn; positive `created` one duct per run, 2 elbows and 1 tee, `failedJoins` empty. Fail: anything drawn on the
  negative, or a fitting missing with no `failedJoins` line.
- **MX3 - preview.** `python mcp/client/heron_bridge_client.py fragment draw-mep-from-cad --write --set
  cadName=MX-TEST.dwg --set layerNames=M-DUCT-SA --set drawAs=duct --set "systemType=Supply Air" --set
  "runType=Mitered Elbows / Tees" --set "level=Level 1" --set middleElevationMm=2700 --set defaultSize=400x300
  --set previewOnly=true`. Pass: nothing new in the model; `runsFound` lists the main split at the branch, the
  branch, and the legs after the corner and the arc; findings say PREVIEW. Write the run count beside what the
  plan shows. Fail: any element made, or a run count that does not match the plan.
- **MX4 - tags off the picture (chat).** Type: *"Show me the Level 1 plan, read every duct size tag off the CAD,
  and give me each one as size@x,y for the draw-mep-from-cad preview."* Then add `--set "sizes=<the line it
  gives>"` to MX3's command. Pass: findings say "N of N size hint(s) used"; each run takes its tag's size.
  Fail: a tag misread, or a hint not used with no reason given.
- **MX5, MX6, MX7, MX8, MX10, MX11, MX12, MX15 to MX18 - each by hand, rolled back.** MX3's command with the
  values the row above names (MX6 `allOrNothing=true`; MX7 the pipe values; MX10 each bad value alone; MX11
  `mode=single` / `mode=double`; MX15 a Taps `runType`). Read the reply against the row's Look for column. Pass:
  the row's words met. Fail: anything drawn on a refusal, or a reply the row does not describe. Write each
  result under its row.
- **MX9 - kept, in the chat.** On the saved copy, Level 1 plan in front, type: *"Draw the ducts from the
  M-DUCT-SA layer of MX-TEST.dwg as Supply Air, Mitered Elbows / Tees, on Level 1 at 2700 mm, with the sizes
  <MX4's line>."* Look before choosing: every duct over its CAD lines, fittings at the corners and the tee,
  sizes as tagged. Press **Keep**, then one **Ctrl+Z**. Pass: one Ctrl+Z takes everything away. Fail: a duct
  where the drawing has none, or Undo needing more than one step.
- **MX13 - Revit 2025 or later.** Only if a Revit 2025+ is on the PC: the job file with `--release 2025` (or
  2026, 2027), then MX9 in that Revit. Otherwise write NOT COVERED - no Revit 2025+ on the PC.
- **MX14 - the whole method (chat).** Type: *"Understand from the CAD and draw the ducts."* Pass: the chat
  calls `heron_method` for cad-to-mep, lists the CAD, surveys the layers, takes the picture and **asks which
  layer is which before drawing**; it then draws through the change tool, Keep or Discard. Fail: it draws
  before asking, or picks a layer itself. (The row's "while the card is DRAFT" sentence no longer applies.)
- **MX19 - the picture against the model.** As the row says; the two points' x and y by hand and by the chat.
  Pass: within the row's tolerance at both widths. Fail: either point off - record by how much.
- **Owner's two questions (row 5b-1481):** the `allOrNothing` default, and whether *"what size are the ducts on
  this cad drawing"* may stay on this card. Answer in a word each on issue #906.

#### The same checks, written separately by J14 (issue #1001)

Written by J14 in a cloud session with no Revit - nothing below has run. Every line with
`HERON_CLIENT_ID=heron-pc` and `--session <pid>`; Ask to Keep OFF unless a line says Keep. `draw-mep-from-cad` is
PROVEN v1 on Revit 2024 (S1205 Blank, 2026-12-05), so the Revit 2020 runs go through `--release 2020` and the 2025+
run through `--release 2025` (or 2026, 2027). The job file on main,
[`draw-mep-from-cad-mx-2026-11-09.yaml`](../../tools/jobs/draw-mep-from-cad-mx-2026-11-09.yaml), is reused as it is:
its dry run with `--release 2020` and with `--release 2025` says WOULD RUN (2026-12-09). If MX1's names differ from
MX-TEST.dwg, M-DUCT-SA, M-PIPE-CHWS, change them in that file first. For every one-off command below, start from the
`validate` line the dry run prints and change only the values named.

- **MX0, MX1 - by hand, Revit 2020.** Open the saved scratch copy of Project1, Changes on; make and link the test DWG
  as MX1 says; save. PASS: the title bar names the copy; the DWG shows in the Level 1 plan.
- **MX2 - job file.** In a chat first: *"list the layers in MX-TEST.dwg"* (the survey). Then
  `python tools/batch-prove.py tools/jobs/draw-mep-from-cad-mx-2026-11-09.yaml --release 2020 --dry-run`, then without
  `--dry-run`. PASS: negative refused naming ZZZ-NO-SUCH-LAYER, nothing drawn; positive two elbows, one tee,
  `failedJoins` empty, 1 arc skipped. FAIL: anything drawn by the negative, or a fitting missing.
- **MX3 - command.** The MX2 positive with `--set previewOnly=true`, `fragment` instead of `validate`. PASS: nothing
  new in the model, `runsFound` listing each run. RECORD the run count.
- **MX4 - chat.** *"Take a picture of the Level 1 plan and read every duct size tag on it"*, then *"preview the
  CAD duct drawing with those sizes"*. PASS: every tag read or named unreadable; *"N of N size hint(s) used"*. RECORD
  the hints line.
- **MX5 - command.** The MX2 positive with `--set "sizes=<MX4's hints line>"`. PASS: 2 elbows, 1 tee, every duct the
  size its tag says. FAIL: a size not from its tag and not listed.
- **MX6 - by hand then command.** Edit a further copy of the DWG as MX6 (a) and (b) say, reload it, run the MX5 line,
  then (a) with `--set allOrNothing=true`. PASS as MX6 says; RECORD what Revit does in (b).
- **MX7 - command.** `--set layerNames=M-PIPE-CHWS --set drawAs=pipe --set "systemType=Hydronic Supply" --set runType=Standard --set middleElevationMm=3000 --set defaultSize=d25 --set "sizes=Ø100@<the tagged run's middle from runsFound>"`.
  PASS: supply and return as two pipes, the tagged run and the run after the arc 100, the rest 25.
- **MX8 - command, the real background.** A layer with many arcs: `previewOnly=true`, then drawn. RECORD the time and run
  count; PASS: each straight pair either side of an arc joined by an elbow.
- **MX9 - chat, KEEP.** Level 1 plan in front: *"draw the ducts from the CAD layer M-DUCT-SA with these sizes:
  <MX4's hints>"*. Look before Keep. PASS: every duct over its lines, fittings at corners and tee, sizes as tagged; Keep.
  FAIL: a duct where the drawing has none - Discard.
- **MX10 - commands.** One rolled-back `fragment` line per refusal MX10 lists. PASS: each refused in its own words,
  nothing drawn.
- **MX11, MX12, MX16, MX17, MX18 - commands with `previewOnly=true`** on the further copies each row describes.
  PASS as each row says; a case the drawing has not got is written NOT COVERED.
- **MX13 - job file, Revit 2025, 2026 or 2027.** The copy upgraded on a further copy, then
  `python tools/batch-prove.py tools/jobs/draw-mep-from-cad-mx-2026-11-09.yaml --release 2025 --dry-run` (or the release
  you have), then without `--dry-run`; MX9's look on a kept copy. PASS: the same as MX2 and MX9 on 2020.
- **MX14 - chat.** *"understand from the CAD and draw the ducts"*. PASS: it calls the `cad-to-mep` method, lists the
  CAD, surveys the layers, takes the picture and ASKS which layer is which before drawing anything. FAIL: it draws
  before asking.
- **MX15 - command.** The MX5 line with `--set "runType=<OWNER: a Taps duct type in the copy, e.g. Mitered Elbows / Taps>"`,
  then the Tees type. PASS: Taps - the main one duct, one tap; Tees - the main split, one tee.
- **MX19 - by hand and chat.** As MX19 says, after `python tools/heron-ready.py` and a restart of Revit and the chat.
  RECORD each difference in mm; negative: *"take a picture of the {3D} view"* gives *No model position ... not a plan*.
