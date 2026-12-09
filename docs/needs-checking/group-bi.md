# Needs checking — Group BI

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-29 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group BI - D-59's fourth batch: six coordination checks look inside linked models when asked (2026-09-29)

**Tracked as GitHub issue [#991](https://github.com/Ajmalpshaik/Heron-AI/issues/991) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Written at version 2 of each card (2026-09-29). Every proof on a live card here ran with `includeLinks` false (`linkDocs 0`), so none read a linked model, which is what this group exists to check. Moved on since: `propose-mep-openings` v3, `find-clashes` v4, `measure-ceiling-height` v3 (PROVEN, host-only). `check-ceiling-coordination`, `check-room-mep-completeness` and `check-equipment-clearance` are still version 2 (PROVEN 2026-10-18, host-only). Nothing is struck.

**The same shape as [Group BH](group-bh.md), on six coordination checks whose other side is usually in the
architect's or structural link** - `includeLinks` (absent means this model only), `linksSearched` and
`linkedMatches`. Nothing from a link is selected or carried ([row 75](../FRAGMENT-ISSUES.md)); a tool's
pass/fail lists stay this model's answer and what the links show is TEXT. Only model elements are read from
a link, never its views or sheets. Why these six, and what was decided: [row 5b-258](../FRAGMENT-ISSUES.md).

**All six compile on all eight releases and none has been run.** Five were `PROVEN` and went back to `DRAFT`
as version 2 ([D-30](../DECISIONS.md)); `find-clashes` was already `DRAFT`.

**BE1 must pass first.** The model is `Snowdon-scratch_ajmal.al`; the negative case for every row is a model
with no links, checked in Manage Links first.

| ID | Do this | Pass looks like |
|---|---|---|
| **BI1** | `propose-mep-openings` with pipes that cross a wall of the architectural link, `hosts` EMPTY, `allowanceMm=25`, `includeLinks=true` | `proposals` empty, and each crossing in `linkedMatches` with the linked wall's type, id in the link, Fire Rating, hole size and a centre that lands on the wall in a section of THIS model. **Negative:** the same with `includeLinks` absent is refused - *"Both services and hosts are needed"* **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `propose-mep-openings` moved on since this check was written. PROVEN 2026-11-26 with `includeLinks` false. |
| **BI2** | `find-clashes` with ducts, one through a linked beam, `against` EMPTY, `includeLinks=true` | The link's line reads `1 of N element(s) clash` and names the duct and the beam. **Negative:** ducts clear of the link read `0 of N` **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `find-clashes` moved on since this check was written. PROVEN 2026-11-02 with `includeLinks` false. |
| **BI3** | `check-ceiling-coordination` on air terminals under ceilings that are only in the link, `tolerance=5`, `includeLinks=true` | `outOfPlane` and `noCeilingAbove` unchanged; each terminal's line gives the gap to the linked ceiling. **Negative:** hide the link in the first 3D view - every device reads `no ceiling above`, and the summary names that view |
| **BI4** | `measure-ceiling-height` on this model's spaces, `includeLinks=true` | Every dictionary unchanged; each space's line gives the linked ceiling's clear height in mm, matching the ceiling's Height Offset From Level in the link **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `measure-ceiling-height` moved on since this check was written. PROVEN 2026-11-13 with `includeLinks` false. |
| **BI5** | `check-room-mep-completeness`, devices = the smoke detectors, one rule "every room needs 1 Fire Alarm Devices", `includeLinks=true` | `shortRooms` unchanged; the link's counts, and each short linked room named. Open one in plan with the link shown. **Negative:** no rules - `Links NOT read` |
| **BI6** | `check-equipment-clearance` on an AHU with a linked column in its front zone, `includeLinks=true` | `blocked` unchanged; the AHU's line names the linked column. **Negative:** a zone overlapping only a linked room gives no line |

**What cannot be answered here.** Every row needs a Revit. What was checked without one: the six compile on
2020 to 2027, and every suite passes.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `FIND_CLASHES` reads PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS, 2026-11-02,
on Project2 (5,909 elements), Revit 2024, session 57392. So where this page calls a card named here DRAFT, or says
nothing has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether
BI1 to BI6 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written 2026-12-09 (J10, a cloud session, no Revit; nothing was run).* Every card in this group is PROVEN host-only, so
`batch-prove` answers `ALREADY` and no job file can carry these rows: the linked half is read **in a chat**, by eye.
Nothing here changes the model. **Set up once:** Revit 2024, `Snowdon-scratch_ajmal.al` in front (six links - Manage
Links shows them all *Loaded*), Heron connected. **Negative model:** a Revit 2024 project with no links - `S1205 Blank`,
the link-free model `check-link-coordinates`' proof used on 2026-12-05 (check Manage Links is empty first). In every
answer read the binding note first: it must say `includeLinks` given and `true`, and `linksSearched` must be the number
of link FILES, not placements. **Fail, every row:** a host count that moves when links are added; anything from a link
selected in Revit; a link line on the link-free model that does not read *"Links asked for, NONE loaded"*.

- **BI1** - select pipes that cross a wall of the architectural link. Type: *"Propose openings for these pipes in the
  linked walls, 25 mm each side, no host walls."* Pass: no host proposals; each crossing in the linked lines with the
  wall's type, id in the link, Fire Rating, hole size and a centre that lands on the wall in a section here. Negative: the
  same without the links is refused - *"Both services and hosts are needed"*. `propose-mep-openings` is DRAFT at version
  6 (2026-12-09); its own proof is Group QY's, not this row's.
- **BI2** - select ducts, one through a linked beam. Type: *"Check these ducts for clashes with the linked models."*
  Pass: the link line reads *1 of N element(s) clash* and names the duct and the beam. Negative: clear ducts read *0 of
  N*.
- **BI3** - select air terminals under a ceiling that is only in the link. Type: *"Check these air terminals sit on the
  ceiling, 5 mm tolerance, including the linked ceilings."* Pass: each terminal's line gives the gap to the linked
  ceiling. Negative: hide the link in the first 3D view and ask again - every device reads *no ceiling above* and the
  summary names that view.
- **BI4** - select this model's spaces. Type: *"Measure the ceiling height in these spaces, including the linked
  ceilings."* Pass: each space's clear height in mm matches the linked ceiling's Height Offset From Level.
- **BI5** - select the smoke detectors. Type: *"Check every room has 1 Fire Alarm Device, including the linked rooms."*
  Pass: the link's counts and each short linked room named - open one in plan. Negative: no rule - *Links NOT read*.
- **BI6** - select an AHU with a linked column in its front zone. Type: *"Check the clearance in front of this AHU,
  including the links."* Pass: the AHU's line names the linked column. Negative: a zone overlapping only a linked room
  gives no line.
