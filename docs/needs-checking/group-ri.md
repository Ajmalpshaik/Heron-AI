# Needs checking — Group RI

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-11-29 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group RI - ADD_FAMILY_CONNECTOR version 10: the connector on the form's own face, no reference plane made for it - DRAFT until proved (2026-11-29)

**Tracked as GitHub issue [#1555](https://github.com/Ajmalpshaik/Heron-AI/issues/1555) since 2026-11-29** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Not yet tracked as a GitHub issue** - open it with `python tools/open-issue.py RI --create` in the change that
adds this file. Every result stays in this file.

**Why:** the owner's preference, 2026-11-29: a connector belongs on the element's own face - the extrusion's, the
revolve's - and a reference plane is made for a connector only when it is really needed. The same day, on Revit 2020,
two families built through Heron needed a plane made only so `ADD_FAMILY_CONNECTOR` could find the face: a pump's
suction raised face (facing -X), discharge raised face (up) and terminal box gland (front), and an AC outdoor unit's
copper stubs (-X) and gland. Version 10 makes `facePlane` optional: with `form` and `facing` the plane is taken from
the form's own outermost flat face pointing that way, or with `at` the one through that point. The card's
`tests/cases.yaml` holds the full cases under VERSION 10; these rows are the run.

**What is done and what is not.** The card compiles for 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-11-29, on the owner's PC). **Never run in Revit.** Version 9 was PROVEN; its C# moved, so the card is DRAFT and
`revit_change` refuses it until this group is run and signed (D-117). One rolled-back job is written:
[`tools/jobs/ri-connector-v10-revit2020-2026-11-29.yaml`](../../tools/jobs/ri-connector-v10-revit2020-2026-11-29.yaml)
(RI1, RI2's first call); the Stub's unique id goes into it before the real run.

**First attempt, 2026-11-29 - NOT RUN.** The scratch family was built through Heron on Revit 2020 (session
46920) as "The model" below says and saved as `%TEMP%\heron-work\ri\RI Connector Scratch.rfa`: Body, Stub and
Step extrusions, type "Scratch", Stub Dia = 60. In that file the Stub's unique id read back as
`74f99629-3341-4426-b705-3f37841734da-00000a84` and the Step's as `...-00000a89` (`%TEMP%` is not kept, so read
them again with REPORT_FAMILY_FORMS if the file is still there, or build the family again). The `--dry-run` said
WOULD RUN; the real run came back DID NOT RUN twice - *"This Revit is in use by another chat"* (the D-141 lease) -
an `--unattended` retry was cut off when the session ended, and the owner then closed Revit and said to leave
the Revit work for now. Nothing was sent to the scratch family's connectors, nothing was judged, nothing signed.

**Run, 2026-11-30 - Revit 2020 build 20191106_1200(x64), session 46220, add-in 0.3.0.0 (hash ee1c3ab736ec7493).**
A fresh scratch family, `%TEMP%\heron-work\ri\RI Connector Scratch 2.rfa`, built through Heron exactly as "The
model" says (Stub `06ccb2eb-ec69-4e7c-a18f-49438158654c-00000a84`, Step `...-00000a89`, Stub Dia = 60, no reference
plane but the template's). Every leg by `tools/batch-prove.py --unattended`, pinned with `in: "RI Connector
Scratch 2"`, every run rolled back:

| Row | Result |
|---|---|
| **RI1** | **PASS** - pipe connector, Domestic Cold Water, round 60 mm, at X -260, Y 0, Z 150, pointing left (-X), on *"the plane X -260 mm of the outermost face of an extrusion ...a84 facing left (-X)"*, sizedBy *"connector diameter <- Stub Dia"*, and *"No reference plane was needed: the face was taken from an extrusion ...a84 itself"*. The binding note: *"facePlane not given - "", the card's own default"* - version 10's input was what ran |
| **RI2 (a)** | **PASS** - refused, nothing made: *"No flat face of an extrusion ...a84 points up ..."* |
| **RI2 (b), (c)** | **PASS** (batch verdict: the negative leg refused and made nothing) - facing left out, then form left out; the exact refusal words were not kept, the batch kept only the main job's draft |
| **RI3** | **PASS** - electrical connector at X 50, Y 0, Z 500 - the outermost top - on *"the plane Z 500 mm of the outermost face ..."*; its negative (at= Z 440, between the tops) refused |
| **RI4** | **PASS** - with at= "150, 0, 380" the connector at X 150, Y 0, Z 380, on *"the plane Z 380 mm of the face through the point given in at= ..."*; its negative (at= "150, 0, 500", on the plane but on no face's centre) refused |
| **RI5** | **PASS** (after the signature, by `heron_bridge_client.py validate` - batch-prove skips a PROVEN card; record `%TEMP%\heron-work\ri\ri5-run.json`). Stub and Body joined by COMBINE_FAMILY_FORMS (kept, scratch). With at= "-260, 0, 150": pipe connector 60 mm at X -260, Y 0, Z 150, pointing left, on *"the plane X -260 mm of the face through the point given in at= of the joined or cut forms that hold an extrusion ...a84"*, Revit's reference naming the combination itself. Negative, facing "up" with no at=: refused, nothing made - *"The form named is joined or cut ... it is not picked for you"*, listing the Body's top *"centred at X 0, Y 0, Z 300 mm"* - **never a connector on the Body's top**: the review's fault is closed in Revit |
| **RI6** | Group QP's duct-ring family was not at hand, so **not run as written**. The facePlane route itself - version 9's code, unchanged - ran in RI7 |
| **RI7** | **PASS** (record `%TEMP%\heron-work\ri\ri7-run.json`) - a reference plane "Stub End" at X -260 and facePlane "Stub End", form the Stub: the connector at X -260, Y 0, Z 150, round 60 mm, pointing left - the same as RI1's; the plane is the only difference. Negative, facing "right" on the same plane: refused, nothing made, listing the Stub's face facing left |

**Signed** `Ajmal PS` on the RI1 / RI2 (a) record (`brain/heron_validate.py accept`), on the owner's word in
chat that day ("you can make this proven"), and the card set to PROVEN. RI5 and RI7 ran after the signature
and agree with it; RI6 as written (Group QP's family) is the one row not run.

**The model: a scratch family, never the working one** - Revit 2020 first, from the Metric Generic Model template,
saved under `%TEMP%\heron-work\ri`. Each its own solid extrusion, joined to nothing: "Body", a box X -200 to 200,
Y -150 to 150, Z 0 to 300; "Stub", a cylinder 60 mm across along X, X -260 to -200, centred Y 0, Z 150; "Step", an
L-shaped profile on Center (Front/Back), Y -50 to 50, a tall leg X 0 to 100 up to Z 500 and a short leg X 100 to 200
up to Z 380. A Length parameter "Stub Dia" = 60. **No reference plane at X -260, Z 380 or Z 500.** Count the
family's reference planes before RI1 and after it.

| ID | Do this | Pass looks like |
|---|---|---|
| **RI1** | `ADD_FAMILY_CONNECTOR` with **facePlane left out**, form = the Stub's id, facing "left", system "Domestic Cold Water", sizeParameters "Stub Dia" | A round pipe connector 60 mm at X -260, Y 0, Z 150, pointing left (-X), on the face lying on *"the plane X -260 mm of the outermost face of an extrusion ... facing left (-X)"*, sizedBy *"connector diameter <- Stub Dia"*, and the finding *"No reference plane was needed: the face was taken from an extrusion ... itself"*. In the Family Editor: Diameter 60 with the = sign of Stub Dia; the reference planes counted the same before and after. Then Stub Dia set to 80: the connector reads 80 |
| **RI2** | **Negative:** facePlane left out, form = the Stub's id, facing "up"; then the same with facing left out; then facing "left" with form left out | Each refused, nothing made: *"No flat face of an extrusion ... points up"* - never the cylinder's side, never the Body's top; *"... form= and facing= together ... form= was given without facing="*; *"... facing= was given without form="* |
| **RI3** | facePlane left out, form = the Step's id, facing "up", system "Power Balanced", sizeParameters "" | An electrical connector at X 50, Y 0, Z 500 - the outermost of the two tops - and a finding listing the other, *"centred at X 150, Y 0, Z 380 mm"* |
| **RI4** | The same with at = "150, 0, 380"; then **negative:** at = "150, 0, 440" | The first: the connector at X 150, Y 0, Z 380 - the face at= names, not the outermost. The second refused, nothing made, listing both tops' centres - *"No face of ... facing up lies on a plane through the point given in at= (Z 440 mm)"*. Then **negative:** at = "150, 0, 500" - on the Z 500 plane, centred on no face: refused, nothing made, never a connector at X 50 |
| **RI5** | The Stub and Body combined by `COMBINE_FAMILY_FORMS`; then **negative:** RI1 again with at left out, and with facing "up"; then RI1 with at = "-260, 0, 150" | Both negatives refused, nothing made: *"The form named is joined or cut ... it is not picked for you"*, listing the faces - facing up lists the Body's top (Z 300) and **never** puts a connector there (review, 2026-11-29). With at=: the connector at X -260 as before, the finding *"The form is joined or cut, so its faces are the combination's; at= named the one used"* - or, if Revit refuses a connector on the joined face, its own words and the way round, exactly as version 3's case says |
| **RI6** | **Regression:** facePlane GIVEN - Group QP's QP1 duct leg again ("Supply Air Face", form = the ring's id, the 205 x 205 Duct Size parameters) | Exactly what version 9 made: 205 x 205 centred in the ring, *"2 and 2 mm clear each side"*, and no *"No reference plane was needed"* finding |
| **RI7** | **Second route:** in a copy of the scratch family, a reference plane "Stub End" made at X -260 and locked to the Stub's end; facePlane "Stub End", form = the Stub's id | The same position, direction and diameter as RI1's connector - the plane is the only difference |
