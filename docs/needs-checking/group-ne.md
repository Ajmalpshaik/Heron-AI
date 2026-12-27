# Needs checking — Group NE

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NE - a family's 2D linked to a Yes/No by id, and an angle labelled between two planes: `LINK_FAMILY_PARAMETER` version 4 and `LABEL_FAMILY_DIMENSION` version 3 (2026-11-11)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**The versions in the heading are the ones this group was written on (2026-11-11), kept because the group index names the heading: read 2026-12-09, `LINK_FAMILY_PARAMETER` is PROVEN version 7 and `LABEL_FAMILY_DIMENSION` is PROVEN version 4.**

**Reconciled 2026-12-03 (session R1, R1, a cloud session, no Revit; issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901))).** `LINK_FAMILY_PARAMETER` moved from version 4 (when rows 5b-1497 and 5b-1498 were written) to PROVEN version 7 (2026-11-24, *TRG_Mechanical Equipment_Air Handling Unit_DX_SKM MAH-0202S2*, Revit 2020: one run on the live model, **no Keep or Discard box and nobody looked** - the owner's Ask to Delete switch was off). `LABEL_FAMILY_DIMENSION` is PROVEN version 4 (read 2026-12-09; this note first said "unchanged at version 3") and `SET_FAMILY_TYPE_VALUES` is PROVEN version 8 (2026-12-02, *Heron Prove Unit*, Revit 2020). None of those proofs flexed a kept family or showed which plane turns, so NE7, NE9 and NE3's level negative are still owed - run NE7 on the cards' current versions.

Found missing on 2026-11-11, when Ajmal PS asked for a family's whole 2D side to be covered while building a
diffuser family's plan arrows: a symbolic line's, a detail line's, a filled or masking region's or model text's
Visible could not be linked to a Yes/No family parameter, and no card labelled an ANGLE between two planes. Both
were closed by widening the PROVEN card that does the same kind of work, on the owner's word ("widen ... no
duplicate tools, same kind of work 2 tools no need"), so both are DRAFT again until this group is run. Why, and
what is not known, is [FRAGMENT-ISSUES rows 5b-1497 and 5b-1498](../fragment-issues/section-5b-rows-401-425.md).

| What | Where | What it does |
|---|---|---|
| `LINK_FAMILY_PARAMETER` version 4 (MODIFY) | [`brain/fragments/link-family-parameter`](../../brain/fragments/link-family-parameter/fragment.yaml) | Ids in `forms` (or `selected`) may now name a detail line, a symbolic line, a filled or masking region or model text, as well as a form or a nested copy - for their Visible on a Yes/No, or whatever Revit lets be linked. Anything else still refused by name; every link read back with `GetAssociatedFamilyParameter`. Everything else version 3's |
| `LABEL_FAMILY_DIMENSION` version 3 (MODIFY) | [`brain/fragments/label-family-dimension`](../../brain/fragments/label-family-dimension/fragment.yaml) | With an ANGLE parameter: two reference planes that meet labelled with an angular dimension on an arc centred where they cross, in the floor plan or elevation that looks along them. The parameter must already hold the angle on one side or the other - refused before anything is made otherwise; one label per parameter and per pair; read back - label, angle, neither plane turned or moved. With a LENGTH, version 2 exactly |

**What is done and what is not.** Both cards compile on all eight releases, 2020 to 2027, with the whole library
(`tools/check-fragments-compile.py`, 2026-11-11, the owner's PC). **Nothing here has run in Revit.** The batch
half is [`tools/jobs/family-2d-link-angle-ne-2026-11-11.yaml`](../../tools/jobs/family-2d-link-angle-ne-2026-11-11.yaml),
read back by `--dry-run` as 9 WOULD RUN; three of them held blanks for the ids of NE0, and since 2026-12-27 those
three (NE1, NE2, NE3) are in [`tools/jobs/archive/jobs-that-cannot-run-2026-12-27.yaml`](../../tools/jobs/archive/jobs-that-cannot-run-2026-12-27.yaml),
which no run names: NE1 and NE2 passed, and NE3's last leg has its own command below. Each job writes its run record to
one file per fragment, so run them one at a time (or read each record before the next) when they are run.

**The model - a SAVED scratch family, never the owner's own families** (not the KDF diffuser, not
`Diffuser Flow Arrow_DRAFT.rfa`). File, New, Family, the metric Generic Model template, saved as "Heron Link Angle
Test" under `%TEMP%\heron-work\link-angle`, **Revit 2024** - a filled region in a 3D family needs Revit 2023 and
a masking region 2024 (`DRAW_FAMILY_FILLED_REGION`'s card). Every call with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

**The arrangement (NE0), made with Heron's own PROVEN tools and KEPT, except one plane drawn by hand:**
type parameters Yes/No "Show Handle" and "Show Arrow", Length "Width", "Wrong Width" and "Arrow Length", Angle
"Arrow Angle", "Arrow Back Angle" and "Wrong Angle" (`ADD_FAMILY_PARAMETERS`); in one type, Width 600, Wrong
Width 450, Arrow Length 300, Arrow Angle 30, Arrow Back Angle 150, Wrong Angle 45, both Yes/No ticked
(`SET_FAMILY_TYPE_VALUES`); "Box Left" at X -300 and "Box Right" at X 300 (`CREATE_REFERENCE_PLANES`); one solid
extrusion (`CREATE_FAMILY_FORMS`); a Supply Air duct connector (`ADD_FAMILY_CONNECTOR`) with an Air Flow type
parameter "Nominal Air Flow" = 94.4 L/s (`ADD_FAMILY_PARAMETERS`) - its Flow Configuration set to Preset in
Properties if the connector is not made so; height planes "Floor Top" at Z 0, "Trap Top" at Z 300, "Same A" and
"Same B" both at Z 500 (`CREATE_REFERENCE_PLANES`), with Length "Trap Depth" = 300, "Rim Height" = 300 and "Gap C"
= 100, and **by hand** an aligned dimension Ref. Level to "Trap Top" labelled "Rim Height" in the Front elevation
(`LABEL_FAMILY_DIMENSION` is DRAFT and cannot be kept); in Ref. Level a symbolic line "path 0,0; 300,0"
(`DRAW_FAMILY_SYMBOLIC_LINES`), a detail line "path 0,-200; 300,-200" (`DRAW_FAMILY_DETAIL_LINES`), a filled
region "polygon 300,80 600,0 300,-80" (`DRAW_FAMILY_FILLED_REGION`) and a model text "NE" (`ADD_FAMILY_MODEL_TEXT`).
**By hand** - no Heron card draws a plane at an angle (row 5b-1498): in Ref. Level, Create, Reference Plane, from
the origin to about X 600, Y 346 (30 degrees from "Center (Front/Back)"), named "Arrow Slope" in Properties, not
pinned; and a second, from the origin to about X 580, Y -155 (-15 degrees), named "Arrow Low", not pinned, with an
Angle "Spread Angle" = 45. Record the UniqueId of the extrusion, the symbolic line, the detail line, the filled region, the model
text, "Box Left" and the level "Ref. Level", and write them down - the connector is named by category. Save.

| # | Run | Look for |
|---|---|---|
| ~~**NE0**~~ | *Open and arrange, KEEP it,* as above | The title bar names the scratch family; nothing linked, nothing labelled; "Arrow Slope" reads 30 degrees from "Center (Front/Back)" by a hand angular dimension, then deleted **CLOSED 2026-12-09 (A6, a cloud audit, no Revit) - the arrangement was made and saved, and every row of Run 1 below ran on it (Revit 2020, session 33000, "Heron Link Angle Test" and "Heron Link Detail Test"); its sloped planes were made by Heron, not by hand, and "Arrow Slope" at 30 degrees was read by NE5's positive rather than a hand dimension.** |
| ~~**NE1**~~ | Version 3's form path, re-proved - forms = the extrusion's id, links "Visible=Show Handle"… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: changed 1, "Extrusion id N: Visible not linked -> Show Handle". |
| ~~**NE1b**~~ | Version 3's OWN proven case, re-proved - category "Duct Connector", system "Supply Air", links… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: changed 1, "Duct Connector (Supply Air) id N: Flow not linked -> Nominal Air… |
| ~~**NE2**~~ | The new ability - forms = the symbolic line's and the filled region's ids, links "Visible=Show… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: changed 2, "Symbolic Line id N: Visible not linked -> Show Arrow", "Filled… |
| **NE3** | *The rest of the new kinds* - the detail line's and the model text's ids, links "Visible=Show Arrow"; negative the symbolic line and the level Ref. Level; rolled back | Positive: changed 2, named "Detail Line" and "Model Text". Negative: the level refused by name, the symbolic line NOT linked **PART 2026-11-12, Revit 2020 (session 33000):** both positives held - the model text here, the detail line in the Detail Item family - and the negative refused plane "Box Right", the symbolic line not linked. **The level was never refused by name**, so this row's own negative has no run and the ID stays open. Run 1 below. |
| ~~**NE4**~~ | Version 2's length path, re-proved - Box Left to Box Right, Width, centre "Center (Left/Right)"… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: reading 600 mm, equalised true, angleDegrees 0 - version 2's answer. |
| ~~**NE4b**~~ | Version 2's OWN proven case, re-proved - "Floor Top" to "Trap Top", "Trap Depth", no centre… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: reading 300 mm in an elevation, `freeEnd` naming "Floor Top" as held by nothing… |
| ~~**NE5**~~ | The angle - "Center (Front/Back)" to "Arrow Slope", "Arrow Angle", no centre; negative with "Wrong… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: angleDegrees 30, labelled in Ref. |
| ~~**NE5b**~~ | Two free planes, and the pin - "Arrow Slope" to "Arrow Low", "Spread Angle", pinFreeEnd=true… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: angleDegrees 45; `freeEnd` saying neither plane is pinned or defines the… |
| ~~**NE6**~~ | The other side, and parallel planes - the same planes with "Arrow Back Angle" (150); negative… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: angleDegrees 150, the arc on the obtuse side. |
| **NE7** | *KEPT, and the flex* - NE2's and NE5's positives through `try-once` and KEEP; then `SET_FAMILY_TYPE_VALUES` Show Arrow off, then on; Arrow Angle 45, then 30; then NE5's call once more | Show Arrow off: the symbolic line and region leave Ref. Level; on: they return. Arrow Angle 45: **record which plane turned, and about what point** - "Arrow Slope" is expected, not known; the dimension reads 45. NE5 again: refused, "Arrow Angle already labels a dimension" |
| **NE8** | *Revit 2020* - a copy of NE0 made in Revit 2020 without the region (the API has none there); NE2 with the symbolic line alone, NE5 | The same answers as on 2024 - the release the owner builds families in |
| **NE9** | *Second routes.* By hand on a copy: the symbolic line's Visible, the button at the end of its row, "Show Arrow"; Annotate, Angular between the two planes, labelled "Arrow Angle" | The Associate Family Parameter dialog shows what `linkReport` said; the two angular dimensions read the same |

**Before the owner's own families.** Only once NE is through. The first run on the KDF diffuser or its arrow family
is the owner's choice, through `try-once`, behind Revit's Keep or Discard.

## Run 1 - Revit 2020, 2026-11-12 (session 33000, Ajmal PS watching)

**Model:** the SAVED scratch families `%TEMP%\heron-work\link-angle\Heron Link Angle Test.rfa` (metric Generic
Model) and `Heron Link Detail Test.rfa` (metric Detail Item), both made by `CREATE_FAMILY_DOCUMENT` this session -
never the owner's own families. Everything below was rolled back unless it says KEPT.

| Row | Positive | Negative | Verdict |
|---|---|---|---|
| NE1 | changed 1, "Extrusion id 2704: Visible not linked -> Show Handle (reads Yes)" | refused naming Box Left, the extrusion NOT linked | held |
| NE1b | changed 1, "Duct Connector (Supply Air) id 2722: Flow not linked -> Nominal Air Flow (reads 0.0 L/s)" - version 3's answer | refused, "No family parameter is called ZZZ No Such Parameter ... Nominal Air Flow" | held. Exhaust Air by name: "What it has that can be linked: 1 Duct Connector (Supply Air), 1 Extrusion, 1 Model Text, 1 Symbolic Line - in the Revit categories Connector Element, Lines" (version 4's words) |
| NE2 | changed 1, "Symbolic Line id 2735: Visible not linked -> Show Arrow" | refused, "Arrow Length (Length) cannot drive Visible (Yes/No) ... The ones that could drive it: Show Arrow, Show Handle" | held |
| NE2/NE3 (Detail Item family) | changed 2, "Detail Line id 2060 ... Show Arrow  \|\|  Filled Region id 2063 ... Show Arrow" | refused, no such parameter, naming Show Arrow | held - **the filled region on Revit 2020, in a 2D family** |
| NE3 | changed 1, "Model Text id 2739: Visible not linked -> Show Arrow" | refused naming plane "Box Right" (the level's id was not to hand), the symbolic line NOT linked | held |
| NE4 | 600 mm, equalised, angleDegrees 0 - version 2's answer | refused, "600 mm apart and Wrong Width holds 450 mm" | held |
| NE4b | 300 mm; freeEnd: "Floor Top is held by nothing ... while Trap Top is held by the dimension labelled Rim Height" - version 2's answer | refused, "Same A and Same B are in the same place" | held. The Rim Height label was made by this card's own `try-once`, KEPT by the owner |
| NE5 | 30 degrees, labelled in Ref. Level | refused, "meet at 30 degrees (150 on the other side) and Wrong Angle holds 45" | held |
| NE5b | 45 degrees between two free planes; "Arrow Slope pinned first ... reads back pinned" | labelled 30, nothing pinned | held |
| NE6 | **first run threw "The labelled angle reads 330 degrees where Arrow Back Angle holds 150"** - fixed (row 5b-1565), re-run: 150 degrees | refused, parallel planes make no angle | held after the fix |
| NE7, NE8 (2024), NE9 | - | - | NOT RUN |

**The sloped planes were made by Heron**, not by hand: the owner's hand-drawn planes did not reach the family (Heron
read none), so `CREATE_REFERENCE_PLANES` was widened to draw a plane at an angle and its `try-once` was KEPT by the
owner - Group NN, row 5b-1564.

**Plan corrections** (row 5b-1565): a detail line cannot exist in a Generic Model, so it ran in the Detail Item family;
a triangle is written as corners ("300,80; 600,0; 300,-80"), not "polygon", and the type is "Solid Fill - Black";
`SET_FAMILY_TYPE_VALUES` cannot write an Air Flow value, and the link needs none.

**Proof drafts:** `brain/proof-drafts/link-family-parameter.yaml` (the detail line and filled region run) and
`brain/proof-drafts/label-family-dimension.yaml` (NE5, after the fix). Both await the owner's signature.

**SIGNED 2026-11-12 by Ajmal PS - `LINK_FAMILY_PARAMETER` version 4 and `LABEL_FAMILY_DIMENSION` version 3 are
PROVEN** on Run 1's two drafts (the proof block in each card: "Heron Link Detail Test", 1,503 elements, and
"Heron Link Angle Test", 1,546 elements; Revit 2020, session 33000). **Revit 2024, the same day:** each card
carries a `proof.releases` entry signed by Ajmal PS - "R24 Generic", Revit 2024, session 13164, both halves
rolled back; the link on a symbolic line, a masking region and model text, the angle at 150 degrees (the 2024
section of the work note *(retired 2026-12-04, row 5b-2146 - its findings on the cards it names and in [52](../52-revit-ribbon-coverage.md#the-api-cannot-do-it-or-needs-another-api))*). That is the other
release NE8 asked for, on scratch files made for it and not on a copy of NE0, so NE8 is left as written. Still
open: NE7 (the kept flex), NE9 (second routes), and NE3's own negative - a level refused by name. "Both are DRAFT again" and "Nothing here has run
in Revit", above, were true on 2026-11-11.
*Written back 2026-11-12 from the cards, in a cloud container (no Revit); nothing was run here.*

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit - nothing here has run. `LINK_FAMILY_PARAMETER` is PROVEN v7 and
`LABEL_FAMILY_DIMENSION` PROVEN v4 (both Revit 2020 and 2024), so `batch-prove` answers ALREADY
([`family-2d-link-angle-ne-2026-11-11.yaml`](../../tools/jobs/family-2d-link-angle-ne-2026-11-11.yaml) dry-runs
9 ALREADY); these rows are run by hand on the cards as they are now.* The saved scratch families "Heron Link Angle
Test" (Generic Model) and "Heron Link Detail Test" (Detail Item), `%TEMP%\heron-work\link-angle`, Revit 2020.
**Free this model** on the ribbon before a command line.

- **NE3 - its own negative, the level refused by name (rolled back).** Get the ids first: **"In Heron Link Angle
  Test, list the symbolic lines, the model text and the level Ref. Level with their UniqueIds."** Then:
  `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate --in "Heron Link Angle Test" link-family-parameter --write --set "forms=<MODEL-TEXT-ID>" --set "links=Visible=Show Arrow" --negative-set "forms=<SYMBOLIC-LINE-ID>, <REF-LEVEL-ID>" --negative-set "links=Visible=Show Arrow" < /dev/null`
  **Pass:** the negative refused naming the level Ref. Level; the symbolic line NOT linked. **Fail:** refused for
  another reason, or the line linked.
- **NE7 - kept, then flexed (chat, Keep).** In "Heron Link Angle Test": **"Link the Visible of the symbolic line
  <SYMBOLIC-LINE-ID> to Show Arrow."** - Keep. **"Label the angle between Center (Front/Back) and Arrow Slope with
  Arrow Angle."** - Keep. Then **"Set Show Arrow off."**, **"Set Show Arrow on."**, **"Set Arrow Angle to 45."**,
  **"Set Arrow Angle to 30."**, and the label call once more. **Look:** in Ref. Level the line hides and returns;
  at 45 note WHICH plane turned and about what point (write it in this file); the dimension reads 45. **Pass:**
  all that, and the last call refused "Arrow Angle already labels a dimension". **Fail:** a plane that does not
  turn, "Can't" errors, or a second label made.
- **NE8 - a Revit 2020 copy of the NE0 arrangement without the region:** in Heron Link Angle Test (2020) run NE2's
  call on the symbolic line alone and NE5's angle - same sentences as NE7, Discard each. **Pass:** the same answers
  as the 2024 run recorded in `proof.releases`. *Note: both cards already carry a 2020 proof and a 2024 entry; NE8
  is owed only as written.*
- **NE9 - second routes, by hand on a copy:** the symbolic line's Visible, the button at the end of its row, pick
  "Show Arrow"; Annotate, Angular, between "Center (Front/Back)" and "Arrow Slope", label "Arrow Angle". **Pass:**
  the Associate Family Parameter dialog shows the same link Heron reported, and the two angular dimensions read the
  same. **Fail:** they differ.

## Ready to run (2026-12-09)

*Written by session J1, a cloud session with no Revit, from this file's rows and the cards - **nothing here was run**. Scratch copies only, never a live project. Record each result in this file's own row, as the row says; tick nothing here.*

In the saved NE scratch families of Run 1 (Revit 2020, "Heron Link Angle Test" and "Heron Link Detail Test"). Issue #901, rows 5b-1497 and 5b-1498.

**NE3's own negative - the level refused by name.** Read the symbolic line's and the level Ref. Level's UniqueIds first (the chat: *"report the family's forms and levels with their ids"*). Then from a terminal:
`HERON_CLIENT_ID=j1-ne3 python mcp/client/heron_bridge_client.py fragment link-family-parameter --write --set "forms=<OWNER: symbolic line UniqueId>, <OWNER: Ref. Level UniqueId>" --set "links=Visible=Show Arrow"` - no `--apply`.
- **Pass:** refused naming the level Ref. Level, and the symbolic line NOT linked. **Fail:** anything linked, or a refusal naming something else.

**NE7 - kept, and the flex.** *Ask to Keep* ON - this is a KEPT run, the owner's Keep.
- **Type in the chat:** *"run NE2's positive from docs/needs-checking/group-ne.md once with try-once"* - press **Keep**. Then *"run NE5's positive once with try-once"* - press **Keep**.
- Then: *"set Show Arrow off"*, *"set Show Arrow on"*, *"set Arrow Angle to 45"*, *"set Arrow Angle to 30"*, then NE5's call once more.
- **Look at** Ref. Level: the symbolic line and the region leave with Show Arrow off and return with it on. At 45: **which plane turned, and about what point** - write it down; the dimension reads 45.
- **Pass:** as that, and NE5 again refused *"Arrow Angle already labels a dimension"*. **Fail:** the lines stay with Show Arrow off, or the angle does not move.

**NE9 - second routes, by hand on a copy.** Select the symbolic line; in Properties press the button at the end of *Visible* - read the Associate Family Parameter dialog (should show *Show Arrow*), Cancel. Then Annotate > Angular between the two planes, label it *Arrow Angle*. **Pass:** the dialog shows what `linkReport` said; the two angular dimensions read the same.
