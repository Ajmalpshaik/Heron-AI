# Needs checking — Group BR

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by hand, in the shape
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py) gives every group.

## Group BR - a nested family placed in a family, locked to its planes, and its type's parameters linked (2026-10-01)

**Tracked as GitHub issue [#977](https://github.com/Ajmalpshaik/Heron-AI/issues/977) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Card names, checked 2026-12-09 (A6, a cloud audit, no Revit):** BR1 and BR5 name `place-nested-family` (now `PLACE_FAMILY_INSTANCES`) and BR3 `link-nested-type-parameter` (now `LINK_FAMILY_PARAMETER`) - each old card is DEPRECATED, merged on 2026-11-01 (its `deprecated:` block names the card that took it). The checks below are still owed, run through the card that took the job.

**The owner's PC, Revit 2024 first, then 2020.** Three new tools, added the same day as Groups BL to BQ,
because the `family-creation` skill's own NOT YET line named nested families, and a motor in an air handler or
a handle on a valve could be neither placed, locked nor sized from the family around it:
[`place-nested-family`](../../brain/fragments/place-nested-family/fragment.yaml) - `PLACE_NESTED_FAMILY`,
FRG-ELE-075 - [`lock-nested-family-to-planes`](../../brain/fragments/lock-nested-family-to-planes/fragment.yaml)
- `LOCK_NESTED_FAMILY_TO_PLANES`, FRG-GEO-049 - and
[`link-nested-type-parameter`](../../brain/fragments/link-nested-type-parameter/fragment.yaml) -
`LINK_NESTED_TYPE_PARAMETER`, FRG-PAR-030.

**What is already known, and it is NOT a proof.** All three compile on all eight releases
(`tools/check-fragments-compile.py`, 2026-10-01). **The API places a LEVEL-BASED family inside a family only
from Revit 2024** - the call that takes a level is on the project's creation object 2020 to 2023 and on the
family's from 2024, and the one call a family has before that says in its own remark that it throws for a
level-based family. So the tool reaches the 2024 call by reflection, and on 2020 to 2023 a level-based nested
family is expected to be REFUSED with the advice to make it Work Plane-Based. **None of the three has met a
model**, and all are `DRAFT`. The proof plan is
[`tools/jobs/family-nested-2026-10-01.yaml`](../../tools/jobs/family-nested-2026-10-01.yaml).

| # | Check | Expected |
|---|---|---|
| **BR1** | A Work Plane-Based generic model `Heron Nested Box` (one type `300`, a Length type parameter `Width`, its centre planes Center (Left/Right) and Center (Front/Back)) loaded into Group BM's arrangement - by LOAD_FAMILY with that family in front, whose card speaks of a project, so its words are part of this check - then PLACE_NESTED_FAMILY at `0,0,0` on `Ref. Level` | Placed, its id given back, read back at the origin, LOOKED AT in the plan. **Negative:** point `0,0,300` on `Ref. Level` - refused as 300 mm off the plane, nothing placed |
| **BR2** | LOCK_NESTED_FAMILY_TO_PLANES on it: `Center (Left/Right)=Center (Left/Right); Center (Front/Back)=Center (Front/Back)` | Two padlocks closed when it is selected; its extent unchanged. **Negative:** `Center (Left/Right)=Center (Front/Back)` - refused as facing different ways |
| **BR3** | A Length type parameter `Motor Width` holding 450 in this family: LINK_NESTED_TYPE_PARAMETER, family `Heron Nested Box`, type `300`, links `Width=Motor Width`; then FLEX_FAMILY at another Motor Width | The nested box 450 wide, then the flexed width - Edit Type showing Width greyed on Motor Width. **Negative:** `Width=Show_Handle`, a Yes/No - refused naming both kinds |
| **BR4** | `Width=` an INSTANCE Length parameter of this family | **Record what Revit says** - a nested type is shared by every placed copy, and whether Revit links it to an instance parameter is not in its remarks |
| **BR5** | A LEVEL-BASED nested generic model, PLACE_NESTED_FAMILY on `Ref. Level`, on **Revit 2024** and on **Revit 2020** | 2024: placed on the level and read back. 2020: refused, the answer saying a level-based family is placed in a family through the API only from 2024 and to make it Work Plane-Based - **or, if 2020 places it after all, that is the finding and the card is corrected** **Proof read 2026-12-03 (R2, a cloud session, no Revit) - RE-RUN ON THE MERGED CARD. place-nested-family was merged into place-family-instances on 2026-11-01 (DEPRECATED), so this row's call cannot be made as written; if the case is still wanted it runs on place-family-instances.** |
| **BR6** | BR1 to BR3 on **Revit 2020** | The same answers - the kind check's reflection takes the other branch there |

### Ready to run (2026-12-09)

Written in a cloud session with no Revit - nothing here has been run. Scratch family only: Group BM's *Heron Family Constraints Test* with *Motor Width* 450 and *Heron Nested Box* (type 300) loaded.

**Job files first.** Revit 2024: `python tools/batch-prove.py tools/jobs/nested-family-br-revit2024-2026-12-09.yaml --release 2024` (BR2, BR3; fill NESTED-ID). Revit 2020: `python tools/batch-prove.py tools/jobs/nested-family-br-revit2020-2026-12-09.yaml --release 2020` (BR1, BR6). Dry-run each first.

**Then by chat, Ask to Keep ON, in the scratch family:**

1. **BR1 look (2024).** Type: *"Place one Heron Nested Box, type 300, at 0,0,0 on Ref. Level."* Press **Keep**. Look in the Ref. Level plan. **Pass:** one box at the origin, its id in the answer. **Fail:** placed elsewhere, or nothing placed. Then **Undo**.
2. **BR3 flex.** After BR2/BR3 are kept by chat (*"Lock the nested box's centres to Center (Left/Right) and Center (Front/Back)"*, then *"Link Heron Nested Box type 300 Width to Motor Width"*), type: *"Flex the family with Motor Width 600."* **Pass:** the box 600 wide; Edit Type shows Width greyed, linked to Motor Width. **Fail:** the box stays 450 or 300.
3. **BR4 (record).** Make an INSTANCE Length parameter *Box Width Inst*. Type: *"Link Heron Nested Box type 300 Width to Box Width Inst."* **Write down** Revit's exact answer - linked, or refused and in which words. No pass or fail.
4. **BR5 (record), 2024 then 2020.** Load a LEVEL-BASED generic model (Work Plane-Based No). Type: *"Place one <its name> at 0,0,0 on Ref. Level."* **2024 pass:** placed and read back. **2020 pass:** refused, saying a level-based family is placed in a family only from 2024 and to make it Work Plane-Based. **If 2020 places it, write that down** - it is the finding.
5. **BR6 look (2020).** Repeat 1 and 2 on Revit 2020. **Pass:** the same answers as on 2024.

Undo after each kept step.
