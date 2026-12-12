# Needs checking — Group HO

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-19 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group HO - PLACE_STRUCTURAL_FAMILY v4: a beam is refused, a placement with no geometry is a failure (2026-10-19)

**Tracked as GitHub issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (session R1, R1, a cloud session, no Revit; issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903))).** HO1 to HO4 stay struck as closed, not passed: they were closed on 2026-11-13 because the card they tested was retired, **not because the beam and brace refusal was seen** - `PLACE_FAMILY_INSTANCES` version 8's proof (2026-11-23, Revit 2020) placed desks. HO6 below is the one new item that carries those cases, so rows 5b-1201 and 128 are not lost. Nothing was run.

From [row 5b-1201](../fragment-issues/section-5b-rows-1201-1225.md). On Revit 2020.2 a Structural Framing
beam asked of `PLACE_STRUCTURAL_FAMILY` at three points answered placed 3, failed 0, and Revit then
deleted the geometry of two - zero-length beams kept as a success.

**What changed.** `place-structural-family` version 4 refuses, before anything is placed, a request
for a beam or a brace and any Structural Framing family, with a sentence naming
`PLACE_LINE_BASED_FAMILY` and its `curves` form. A column or foundation family asked as a beam keeps
version 3's sentence. After one regenerate every placement is read, and one that is gone or holds no
solid is removed again inside the same undo and counted in `failed`, never in `placed`.

**What is done and what is not.** It compiles for 2020 to 2027 (`tools/check-fragments-compile.py`).
**Nothing here has run in Revit.** The card is DRAFT until HO1 to HO4 pass and the owner signs; version
3's proof is kept on the card as a record and is stale. Run on a **scratch copy** with Level 1 at 0 and
Level 2 above it, a structural column type, `M_Concrete-Rectangular Beam : 400 x 800mm` (or any
Structural Framing type) and a Generic Model family that holds only model lines loaded - never a working
model. Count Structural Columns, Structural Framing and Generic Models in `{3D}` before each run.

| # | Run | Look for |
|---|---|---|
| ~~**HO1**~~ | Positive - a column still goes in. Two points on Level 1, the structural column type… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `placed` 2, `failed` 0, a finding "2 placed as Column on 'Level 1'", and no finding about… |
| ~~**HO2**~~ | Negative - row 5b-1201's own case. The Structural Framing type, `structuralType=Beam`, Level 1… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **Nothing placed:** |
| ~~**HO3**~~ | Negative - a brace of another family. The Generic Model family, `structuralType=Brace`, one point — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Refused, "A brace is placed along a line between its two ends", naming… |
| ~~**HO4**~~ | The geometry read-back. The Generic Model family (model lines only), two points… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `placed` empty, `failed` 2, one finding naming both points as left with no solid geometry… |
| ~~**HO5**~~ | *The tool it names takes the job.* `PLACE_LINE_BASED_FAMILY` with the same Structural Framing type, `structuralType=Beam`, `curves` `23420,0,0; 23640.272,2142.771,4000 \| 23640.272,2142.771,4000; 23569.859,4319.298,8000` | Two sloped beams, each with its geometry, and no warning. **Not part of HO's verdict** - that tool's proof is the owner's call; this row only says whether the sentence HO2 gives leads somewhere that works **CLOSED 2026-11-13, not passed** - `PLACE_STRUCTURAL_FAMILY` was retired into `PLACE_FAMILY_INSTANCES` on 2026-11-01 (its `deprecated:` block); `PLACE_FAMILY_INSTANCES` is PROVEN at version 5, `proof:` dated 2026-11-02. Nothing here runs on the retired card. |
| **HO6** | *Added 2026-12-03 (R1, issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903)) - the carried-over refusal on its new owner.* `PLACE_FAMILY_INSTANCES` (PROVEN version 8) on a scratch copy with Level 1 at 0 and Level 2 above it: (a) the Structural Framing type, `structuralType=Beam`, Level 1, three points; (b) a Structural Columns type with `structuralType=Beam`; (c) the Generic Model family, `structuralType=Brace`, one point; (d) a Generic Model family holding only model lines, `structuralType=non-structural`, two points. Count Structural Framing, Structural Columns and Generic Models in `{3D}` before each. Rolled back | (a) **Nothing placed**: one finding naming the family as Structural Framing and saying to ask `PLACE_LINE_BASED_FAMILY` with `curves`; no *"Line is too short"* warning. (b) a Structural Columns family asked as a beam: refused in its own words, nothing placed. (c) refused, *"A brace is placed along a line between its two ends"*. (d) `placed` empty, `failed` 2, both points named as left with no solid and removed again, the Generic Models count unchanged. **Why this row exists:** HO1 to HO4 were closed on 2026-11-13 because `PLACE_STRUCTURAL_FAMILY` was retired into this card, and its proofs (2026-11-02, version 5; 2026-11-23, version 8) placed desks - the refusal and the no-solid check (rows 5b-1201 and 128) have no proof on this card. |

**Then sign** `place-structural-family` on HO1 and HO2. HO3 and HO4 are the cases its `tests/cases.yaml`
names beside them; HO5 is for `PLACE_LINE_BASED_FAMILY`'s own proof, when the owner takes it.

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

Revit 2020, a scratch copy with Level 1 at 0 and Level 2 above, a Structural Framing type, a Structural Columns type, a Generic Model with a solid and a Generic Model holding only model lines loaded. In `{3D}` note the counts of Structural Framing, Structural Columns and Generic Models before each.

1. **HO6 (a)** - *"place the M_Concrete-Rectangular Beam 400 x 800mm as a beam on Level 1 at 0,0 and 3000,0 and 6000,0"*. **Pass:** nothing placed, one finding naming it Structural Framing and pointing to the line-based tool with curves; no *"Line is too short"* warning.
2. **HO6 (b)** - *"place the <column type> as a beam on Level 1 at 0,0"*. **Pass:** refused in its own words, nothing placed.
3. **HO6 (c)** - *"place the <generic model> as a brace on Level 1 at 0,0"*. **Pass:** refused, *"A brace is placed along a line between its two ends"*.
4. **HO6 (d)** - *"place the <lines-only generic model> on Level 1 at 0,0 and 2000,0, non-structural"*. **Pass:** placed empty, failed 2, both points named as left with no solid and removed; Generic Models count unchanged.

Every case: **Discard** if Revit asks; counts in `{3D}` the same as before. **Fail:** any count up by one, or a zero-length beam left.
