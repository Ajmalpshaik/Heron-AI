# Needs checking — Group NN

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NN - a reference plane at an angle: `CREATE_REFERENCE_PLANES` version 2 (2026-11-12)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Built 2026-11-12 while proving `LABEL_FAMILY_DIMENSION` v3 (Group NE): its angle rows need two sloped planes, no Heron
tool drew one, and the owner asked that the missing tool be built and proved in the same scratch family. Widened,
not made new - the same job, a named reference plane. Why, and what is not known, is
[FRAGMENT-ISSUES row 5b-1564](../fragment-issues/section-5b-rows-1551-1575.md).

| What | Where | What it does |
|---|---|---|
| `CREATE_REFERENCE_PLANES` version 2 (MODIFY) | [`brain/fragments/create-reference-planes`](../../brain/fragments/create-reference-planes/fragment.yaml) | axis "angle": each plane Name=degrees, a vertical plane in the floor plan through `throughMm` ("X,Y" mm, the origin when left out), read back by its normal and the point. Version 1's axes and distances unchanged |

**Compiled** on Revit 2020 and 2027 with the whole library (`tools/check-fragments-compile.py`, 2026-11-12, the
owner's PC).

**The model:** the SAVED scratch family `%TEMP%\heron-work\link-angle\Heron Link Angle Test.rfa`, metric Generic
Model, Revit 2020, session 33000 - never the owner's own families.

| # | Run | Look for | Result 2026-11-12 |
|---|---|---|---|
| **NN1** | *Trial, rolled back* - axis angle, planes "Arrow Slope=30; Arrow Low=-15" | created 2, each at its angle through 0,0 mm | **held** - recorded 2026-11-12 08:44, before the review's fix `b7015b91` (09:04) changed the angle fold this passes through; no run on the signed code, so the ID stays open. |
| ~~**NN2**~~ | The positive, KEPT - the same through `try-once` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | the two planes stay; the owner presses Keep | |
| **NN3** | *The D-30 negative* - `validate --write --kept`, "Arrow Slope=45", axis angle | refused - already a plane at 30 degrees; nothing made, nothing turned | **held**: "already a reference plane in this family, at 30 degrees" - recorded 2026-11-12 08:44, before the review's fix `b7015b91` (09:04) changed the angle fold this passes through; no run on the signed code, so the ID stays open. |
| ~~**NN4**~~ | Used - Group NE's NE5, NE5b and NE6 label angles between these planes — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | 30, 45 and 150 degrees read back | |
| **NN5** | *Version 1 unchanged* - axis left-right, "Box Far=900" | created 1 at X 900 | NOT RUN on version 2 - Box Left / Box Right were made by version 1 earlier the same session |
| **NN6** | *Refusals* - throughMm "300,0" with axis left-right; throughMm "here" with axis angle | both refused, nothing made | NOT RUN |

**Proof draft:** `brain/proof-drafts/create-reference-planes.yaml` - NN2 kept and NN3 - awaits the owner's signature.

**SIGNED 2026-11-12 by Ajmal PS - `CREATE_REFERENCE_PLANES` version 2 is PROVEN, on a later run than NN2 and NN3.**
It was signed that morning on the draft above; a review's two fixes then changed the code - a typed 0,0 is a
point, an angle beyond 360 degrees is refused - the card went back to DRAFT, and it was signed again on the run
after them. The proof block in the card: "Heron Link Angle Test", Revit 2020, session 33000 - "Test Slope" made
at 45 degrees and read back; `throughMm` "0,0" with axis left-right refused, nothing made; fingerprint
`e36ef284ec086587`. A `proof.releases` entry of the same day adds Revit 2024 ("R24 Generic", session 13164).
Still open: NN1 and NN3 on the signed code - the proof ran another positive and another negative; NN5; NN6 as
written - its first half ran with "0,0", not "300,0", and its second half not at all.
*Written back 2026-11-12 from the card, in a cloud container (no Revit); nothing was run here.*

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit - nothing here has run. `CREATE_REFERENCE_PLANES` is PROVEN v2 (Revit 2020
and 2024), so `batch-prove` answers ALREADY; the four rows are rolled-back command lines on the signed code.* The
saved scratch family "Heron Link Angle Test", Revit 2020 (it already holds "Arrow Slope" at 30 and "Arrow Low" at
-15). **Free this model** on the ribbon first.

- **NN1 and NN3 together - a new pair, then a clash:**
  `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate --in "Heron Link Angle Test" create-reference-planes --write --set "axis=angle" --set "planes=NN Slope=20; NN Low=-25" --negative-set "axis=angle" --negative-set "planes=Arrow Slope=45" < /dev/null`
  **Pass:** created 2, each at its angle through 0,0 (the names are new - NN1's own "Arrow Slope=30; Arrow Low=-15"
  are kept in the family already); the negative (the cases file's "Arrow Slope=45") refused - already a plane at 30
  degrees, nothing made, nothing turned. **Fail:** a plane made at 30, or the angles read back wrong.
- **NN5 - version 1 unchanged:**
  `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate --in "Heron Link Angle Test" create-reference-planes --write --set "axis=left-right" --set "planes=Box Far=900" --negative-set "axis=left-right" --negative-set "planes=Box Left=-400" < /dev/null`
  **Pass:** created 1 at X 900; the negative (the cases file's) refused naming where "Box Left" already is, nothing
  made or moved. **Fail:** "Box Left" moved, or a second one made.
- **NN6 - the two refusals:** the same command with `--set "axis=left-right" --set "planes=Box Far=900" --negative-set "axis=left-right" --negative-set "planes=Box Far=900" --negative-set "throughMm=300,0"`,
  then with `--negative-set "axis=angle" --negative-set "planes=Bad Slope=30" --negative-set "throughMm=here"`.
  **Pass:** both negatives refused, nothing made. **Fail:** a plane made through "300,0" with axis left-right, or
  "here" read as a point.
