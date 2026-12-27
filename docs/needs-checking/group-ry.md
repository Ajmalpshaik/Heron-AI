# Needs checking — Group RY

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RY - PLACE_FAMILY_INSTANCES version 9: a wall-hosted family refused in a project, naming PLACE_HOSTED_FAMILY - DRAFT until proved (2026-12-03)

**Tracked as GitHub issue [#904](https://github.com/Ajmalpshaik/Heron-AI/issues/904) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`place-family-instances` PROVEN, version 10; `place-hosted-family` DRAFT, version 6. Where this page gives a
card named here another status or version, that was true when it was written. No check is struck by this: a
card's proof is one recorded run, and each row asks its own.

**Why:** row 5b-211 (in [section-5b-rows-201-225.md](../fragment-issues/section-5b-rows-201-225.md)), the owner's
answer on issue [#917](https://github.com/Ajmalpshaik/Heron-AI/issues/917) (Ajmal PS, 2026-12-03: *"Yes, refuse a wall-hosted family and name Place Hosted Family
(PROVEN). A free-standing door reported as success is a wrong model."*). On 2026-09-22, Project4, Revit 2024,
[`PLACE_FAMILY_INSTANCES`](../../brain/fragments/place-family-instances/fragment.yaml) was handed M_Single-Flush
`0864 x 2134mm` and a point on a wall's centreline and answered `placed 1`; the door cut nothing. Version 9 refuses,
in a project and before anything is placed, a family read as hosted (`FamilyPlacementType` OneLevelBasedHosted)
whose Host setting (`FAMILY_HOSTING_BEHAVIOR`) is Wall - the way `PLACE_HOSTED_FAMILY` reads it - naming
`PLACE_HOSTED_FAMILY`. A floor-, ceiling- or roof-hosted family, and a nested placement in a family, are placed
as before. The card was PROVEN at version 8 (2026-11-23, Heron PFI Proof 2020); its C# moved, so it is DRAFT
until this group is run and signed (D-30).

**What is done and what is not.** Compiles for 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03);
held without Revit by [`tests/test_issue_917_answers.py`](../../tests/test_issue_917_answers.py). **Never run in
Revit.**

**Where:** Revit 2020 (where version 8 was proved), the add-in from `main` once this merges
(`python tools/heron-ready.py`). A **scratch copy** of a project with one straight wall on Level 1, M_Single-Flush
and M_Desk loaded. Every run rolled back.

| ID | Do this | Pass looks like |
|---|---|---|
| **RY1** | **Negative, first.** `PLACE_FAMILY_INSTANCES` with `symbol` M_Single-Flush (any type), one point on the wall's centreline, `level` Level 1 | Refused before anything is placed: `placed` empty, `refused` names it a wall-hosted family and names PLACE_HOSTED_FAMILY, and no new door in the model (the wall's Area unchanged). Version 8's answer was `placed 1` |
| ~~**RY2**~~ | **Positive.** `symbol` M_Desk, two points on Level 1 - version 8's own positive | placed 2, read back on Level 1, `refused` null - the refusal reaches a wall-hosted family only **HELD 2026-12-03, recorded 2026-12-09 from the proof on main (audit, no Revit run): the positive of `place-family-instances` v9's signed proof ([fragment.yaml](../../brain/fragments/place-family-instances/fragment.yaml) `proof:`), Revit 2024 build 24.3.60.12, *Snowdon Towers Sample Architectural*, session 14440, add-in 0.4.0.0, rolled back - `Chair-Breuer: Chair-Breuer` (not M_Desk) at two points on *L2*: `placed` 2, `readBack` "2 x level-based, on 'L2'", `refused` (null). Revit 2020 not run.** |
| **RY3** | A ceiling-hosted or floor-hosted family loaded into the same project (write down which), one point on its level | Placed as version 8 placed it - not refused by version 9. Write down what `readBack` says. Refused naming a wall means the Host setting read wrongly: a new row |
