# Needs checking — Group EF

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-14 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group EF - a family instance dimensioned by its own references and faces: `CREATE_LINEAR_DIMENSION` version 3 (2026-10-15)

**Tracked as GitHub issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)).** Each owed item was read against the proof block on its card as `main` holds it, and against every other recorded run of that card in the register. Nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks. `CREATE_LINEAR_DIMENSION` is now version 5 and PROVEN (signed 2026-11-02, *P1102 MEP*, Revit 2020, session 59096), but its proof drew two grids only - `grid` words, 6000 mm across 2 references - and a negative `grid Q`, `grid Nope`. Version 5's own header says its impl moved and that this group and Group EH replace the old proof. The family and face words this group asks for have never run on a scratch model; the one run on record (2026-10-15, the owner's real model, version 3) is marked above as not the proof and had no negative. **Still owed: EF1 to EF5. Struck: none. Re-run on a new version: none.**

Asked for on 2026-10-15 on a real project (Revit 2020): a builders-work opening - a Generic Model family -
dimensioned in a section from its level and its grid, and by its own width and height. The family published
only CenterLeftRight, CenterFrontBack and nine weak references, and
[`CREATE_LINEAR_DIMENSION`](../../brain/fragments/create-linear-dimension/fragment.yaml) (FRG-VIEW-101)
version 2 reached grids, levels, named planes, lines and wall faces - none of them. No tool in the library
could draw it. [Row 5b-482](../fragment-issues/section-5b-rows-476-500.md) has the finding.

**What changed.** Version 3 takes two words more in `between`, and every version 2 word reads as it did:
`family ID WHICH` - the instance's own reference, Left to CenterElevation or a reference plane's name, one it
does not publish refused with the list it does - and `face ID SIDE`, the element's flat solid face toward
left, right, top or bottom of the view, read from the geometry the view shows with references computed. The
same point given twice for `lineFrom` and `lineTo` runs the string through that point, square to what it
measures; it was refused before, so no caller changes. The card is **DRAFT**: version 2's proof is stale
and `check-signatures` lists it under STALE.

**Compiled for every release 2020 to 2027, not yet run in Revit.** The family-reference calls were read off
the reference assemblies for all eight releases on 2026-10-15. Whether Revit dimensions to a face read from
a family's symbol geometry in a section is what EF3 measures, and nothing here has seen it do so.

**THE TEST PROJECT IS A NEW ONE, NEVER THE REAL PROJECT.** The header of
[`tools/jobs/create-linear-dimension-family-face-2026-10-15.yaml`](../../tools/jobs/create-linear-dimension-family-face-2026-10-15.yaml)
says how to make it: a box family from the Generic Model template with no reference plane of its own -
so it publishes only CenterLeftRight and CenterFrontBack, like the opening - one placed 1200 mm above Level
1, grid A 2000 mm to its left, and a section looking at it. **Ask the owner before opening it** in a Revit
that has his real project open, and have him Synchronize with Central first: on 2026-10-15 his Revit 2020
ran out of memory and lost unsynchronised work.

**FIRST RUN IN REVIT, 2026-10-15 - ON THE REAL PROJECT, SO NOT THE PROOF.** The session that asked for
version 3 ran it the same day, on the owner's word, from a copy of this branch through the bridge client, on
model 4355-BHVD-3D-21P60-ST001I in Revit 2020 (session 3460): two rolled-back tries, then nine dimensions
KEPT, every one with the same point given twice, `face ID SIDE` on the openings and a grid or a level beside
them. As that session reported them (not re-read here):

| View | `between` | measured |
|---|---|---|
| Section-04 | `level PLAN AT EL. +110.700 \| face 6648936 bottom \| face 6648936 top` | 3193.5 + 485 |
| Section-04 | `grid 2 \| face 6648936 left \| face 6648936 right` | 485 + 2527 |
| Section-04 | the same two for 6648937 | 3210.1 + 485, and 485 + 2477.5 to grid 3 |
| Section-03 | the level +106.832 to 6648933's bottom and top | 2339.5 + 625 |
| Section-03 | 6648933's sides and grid 3 | 1025 + 3083 |
| Section-03 | 6648934: level, then `face 6648934 left \| face 6648934 right \| grid 4` | 2314.5 + 625, and 379.1 + 1025 |
| Section-03 | 6648939, level to bottom and top | 2137.9 + 625 |

Section-03's openings read 1025 x 625, the extent measured read-only in that view before version 3 existed;
Section-04's 485 x 485 was not measured any other way. Revit ordered each chain's segments by position, not
by the order typed. Section-04's four were read back separately: dimensions 6649376 to 6649379, three references
each. **What it does not settle:** it is a real model, which the proof must not be; no negative case ran;
and no proof draft was written, so the card stays DRAFT. EF1 to EF5 below still decide it.

| # | Run | Look for |
|---|---|---|
| **EF1** | The job file's first job: `grid A \| family BOXID CenterLeftRight`, then `grid A \| family BOXID Left` as the negative | measured `2500 mm`; the negative refused, naming what the box publishes - CenterLeftRight and CenterFrontBack among it - and offering `face BOXID left\|right\|top\|bottom`; nothing created **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** No recorded run on the box family. The only family-reference run, 2026-10-15 on the owner's real model (Revit 2020, kept, version 3), is marked above as not the proof and ran no negative. `CREATE_LINEAR_DIMENSION` is now version 5, whose impl moved (grids and levels), and PROVEN there on grids only - the family words have never run on it. |
| **EF2** | The second job: `level Level 1 \| face BOXID bottom \| face BOXID top` with the same point, `700,-1000,1500`, for both ends; `face BOXID near \| face BOXID far` as the negative | measured `1200 mm + 600 mm`, and the finding "The string runs through 700,-1000,1500 mm"; the negative refused, saying none of the references says which way the string runs; nothing created **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** No recorded run on the box family or its negative. See EF1: the real-model run of 2026-10-15 measured faces and levels at version 3, kept, with no negative. |
| **EF3** | The third job, which writes the proof draft: `grid A \| face BOXID left \| face BOXID right`; `grid A \| face BOXID up` as the negative | measured `2000 mm + 1000 mm`; the negative refused, naming the six sides; nothing created **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** No recorded run on the box family. The version 5 proof (2026-11-02, *P1102 MEP*, Revit 2020) ran `grid` words only: 6000 mm across 2 references, negative `grid Q`, `grid Nope`. |
| **EF4** | The second route: in "Heron Dim Section", Revit's own Annotate > Aligned dimension picked on the same faces and the same grid, by hand | the same three values as EF1 to EF3 **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** The second route by hand in a section; nothing records it. |
| **EF5** | Version 2's own case still holds - `grid A \| grid B \| grid C` in a floor plan with two different points, as its proof ran it | the same chained string it read before **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** **Part answered.** The version 5 proof drew a two-grid string in a floor plan (6000 mm, 2 references, rolled back, Revit 2020, *P1102 MEP*). The chain of three grids with two different points this item asks for was not run. |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `CREATE_LINEAR_DIMENSION` reads PROVEN on its card, at version 5 - its `proof` block is signed by Ajmal PS,
2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 59096. So where this page calls a card named here
DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the
card. Whether EF1 to EF5 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written by J8 in a cloud session, no Revit. **Nothing here is run.** `CREATE_LINEAR_DIMENSION` is PROVEN v5 on Revit 2020, so on 2020 `batch-prove` answers ALREADY and sends nothing: EF1 to EF3 and EF5 run on **Revit 2024** as a release proof (`--release 2024`). Ask to Keep OFF, Publish OFF; every leg is rolled back.

1. **Make the box project** in Revit 2024 as the header of [`create-linear-dimension-family-face-2026-10-15.yaml`](../../tools/jobs/create-linear-dimension-family-face-2026-10-15.yaml) says (box, grid A, "Heron Dim Section"). In that file, type the box's id in place of every `BOXID` and the project's title in `in:`.
2. **EF1, EF2, EF3** (PowerShell, `$env:HERON_CLIENT_ID="heron-pc"` first):
   `python tools/batch-prove.py tools/jobs/create-linear-dimension-family-face-2026-10-15.yaml --release 2024 --session <pid> --replace --report $env:TEMP\heron-work\j8-ef.json`
3. **EF5**: type the title in `in:` of [`j8-ef5-linear-dimension-grids-revit2024-2026-12-09.yaml`](../../tools/jobs/j8-ef5-linear-dimension-grids-revit2024-2026-12-09.yaml), then
   `python tools/batch-prove.py tools/jobs/j8-ef5-linear-dimension-grids-revit2024-2026-12-09.yaml --release 2024 --session <pid> --replace --report $env:TEMP\heron-work\j8-ef5.json`
4. **Read the reports, not only the verdicts.** PASS: EF1 `2500 mm`; EF2 `1200 mm + 600 mm` and "The string runs through 700,-1000,1500 mm"; EF3 `2000 mm + 1000 mm`; EF5 `6000 mm + 6000 mm` across 3 grids; every negative refused in words, nothing drawn. FAIL: any other number, `NEG NOT EMPTY`, or a binding note naming another view or element.
5. **EF4 - by hand, your eyes.** In "Heron Dim Section": Annotate > Aligned, pick grid A, the box's left face and right face; then Level 1, the box's bottom and top. PASS: Revit shows the same values as EF1 to EF3. FAIL: any value differs - write both on this row.

Both job files write the same run record (`create-linear-dimension@2024.json`), so the draft left is the last run - the reports keep every answer.
