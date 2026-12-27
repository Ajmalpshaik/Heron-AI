# Needs checking — Group BP

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by hand, in the shape
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py) gives every group.

## Group BP - one form's Visible, angles and extrusion ends linked to parameters; Is Reference and Defines Origin on planes (2026-10-01)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`set-family-plane-reference` PROVEN, version 2; `link-family-form-parameter` DEPRECATED. Where this page
gives a card named here another status or version, that was true when it was written. No check is struck by
this: a card's proof is one recorded run, and each row asks its own.

**Card names, checked 2026-12-09 (A6, a cloud audit, no Revit):** BP3 names `create-family-revolution` (now `CREATE_FAMILY_FORMS`), and BP1 and BP2 run `link-family-form-parameter` (now `LINK_FAMILY_PARAMETER`, `forms=`; its job file `tools/jobs/archive/link-family-form-parameter-2026-10-20.yaml` is retired and a dry run refuses it) - each old card is DEPRECATED, merged on 2026-11-01 (its `deprecated:` block names the card that took it). The checks below are still owed, run through the card that took the job.

**The owner's PC, Revit 2024 first, then 2020.** Two new tools, added the same day as Groups BL to BO,
because the `family-creation` skill's own NOT YET line named Is Reference, and a part that some types
leave out, a bend whose angle the types choose, and a depth that follows a parameter had no way to be
built on ONE form:
[`link-family-form-parameter`](../../brain/fragments/link-family-form-parameter/fragment.yaml) -
`LINK_FAMILY_FORM_PARAMETER`, FRG-PAR-029 - and
[`set-family-plane-reference`](../../brain/fragments/set-family-plane-reference/fragment.yaml) -
`SET_FAMILY_PLANE_REFERENCE`, FRG-GEO-047.

**What is already known, and it is NOT a proof.** Both compile on all eight releases
(`tools/check-fragments-compile.py`, 2026-10-01), and every Revit call they make reads the same 2020 to
2027. A parameter's kind is read by reflection, so **2020 is a different path, not a repeat**. **The
numbers Is Reference stores are not documented anywhere** - the API's `FamilyInstanceReferenceType`
numbers its values (Left 0 to Top 8, Strong 9, Weak 10, Not a Reference 11) and says only that it
"corresponds to" them - so the tool tries a number, reads the words back, and reports the number that
gave them. **Neither tool has met a model**, and both are `DRAFT`. The proof plan is
[`tools/jobs/family-form-links-2026-10-01.yaml`](../../tools/jobs/family-form-links-2026-10-01.yaml).

| # | Check | Expected |
|---|---|---|
| **BP1** | Group BM's arrangement plus a Yes/No type parameter `Show_Handle`: a second solid's id, links `Visible=Show_Handle` | That form's Visible row greyed with the associate button on Show_Handle, LOOKED AT; the cylinder untouched. Loaded into a test project, a type with Show_Handle cleared shows no second solid. **Negative:** `Visible=Neck Diameter`, a length, refused naming both kinds, nothing changed |
| **BP2** | A Length type parameter `Depth` and an extrusion's id: links `Extrusion End=Depth`, then FLEX_FAMILY at another Depth | The top follows Depth both times, read with REPORT_FAMILY_FORMS. **Then the same on a form whose top face LOCK_FORM_TO_PLANES already locked to a plane** - record what Revit does when a face is held twice; the card says FLEX is where it shows, and this row says what it showed |
| **BP3** | A solid revolve from create-family-revolution and an Angle type parameter `Bend_Angle` holding another angle: links `End Angle=Bend_Angle` | The sweep ends at Bend_Angle, read back; again after a flex. **Negative:** `End Angle=Bend_Angle` on an EXTRUSION's id - refused, the extrusion has no End Angle, listing what can be linked on it |
| **BP4** | Group BM's arrangement: planes `Body Top=Top`, then `Body Top=Strong Reference` | Body Top reads Top, then Strong Reference, in Properties; every other plane as it was. **Write down the numbers each answer reports** - the question this row exists for is whether Revit stores `FamilyInstanceReferenceType`'s numbers or others, and the answer says which it used. **Negative:** `Body Top=Left` - refused, Left goes on a plane facing left or right |
| **BP5** | A plane `Box Left` facing left-right at -300, made with CREATE_REFERENCE_PLANES: planes `Box Left=Strong Reference, origin` | Box Left Strong and Defines Origin Yes; `Center (Left/Right)` reported giving up the origin and reading No in Properties. Loaded into a test project, the family places by Box Left. **Negative:** `Box Left=Center (Left/Right)` while the template's centre plane holds it - refused naming that plane, nothing changed |
| **BP6** | BP1 to BP5 on **Revit 2020** | The same answers - the kind check's reflection takes the other branch there |

**Re-proof of version 2, 2026-10-20 (Revit 2020, the owner's laptop).** BP1's two legs ran again on the
owner's own family `TRG_Duct Accessory_Electric Duct Heater` (2,032 elements), both rolled back -
[`tools/jobs/archive/link-family-form-parameter-2026-10-20.yaml`](../../tools/jobs/archive/link-family-form-parameter-2026-10-20.yaml):
a clearance box's Visible linked to the instance Yes/No `Show Clearance Zones` (`changed` 1), and the
same box given `Heater Width L`, a length, refused naming both kinds (`changed` 0). Signed Ajmal PS,
PROVEN. **Still not run in Revit:** version 2's nested-part link, BP2 and BP3; this run is BP1 of BP6 (Revit 2020).

### Ready to run (2026-12-09)

Written in a cloud session with no Revit - nothing below has been run. Kept, ticked or struck: nothing. `link-family-form-parameter` (BP1 to BP3) is DEPRECATED since 2026-11-01 - its job is `LINK_FAMILY_PARAMETER` with `forms=`; `create-family-revolution` is `CREATE_FAMILY_FORMS` kind=revolve. Group BM's arrangement (its Ready block) in front.

**Revit 2024 - the job file for BP4's call** (`set-family-plane-reference` is proven on 2020 only):
`python tools/batch-prove.py tools/jobs/family-form-links-2026-10-01.yaml --release 2024 --session <2024 pid>` - its `link-family-form-parameter` job is REFUSED (deprecated); that is expected.

Looks, in a chat on Revit 2024:

- BP1: add a Yes/No type parameter `Show_Handle`; *"link the second solid's Visible to Show_Handle"* - **Keep**. Look: its Visible row greyed with the associate button; the cylinder untouched. Load into a test project; a type with Show_Handle cleared shows no second solid. Negative: *"link its Visible to Neck Diameter"* - refused naming both kinds.
- BP2: a Length type parameter `Depth`; *"link the extrusion's Extrusion End to Depth"* - **Keep**; *"flex Depth=<another value>"*. Pass: the top follows Depth, read with *"list this family's forms"*. Then the same on a form whose top face is locked to a plane - write down what Revit does when a face is held twice.
- BP3: *"make a solid revolve"* (any half-section), an Angle type parameter `Bend_Angle`; *"link the revolve's End Angle to Bend_Angle"* - **Keep**; flex it. Pass: the sweep ends at Bend_Angle both times. Negative: the same on an extrusion's id - refused, listing what can be linked on it.
- BP4: after the job file, in a chat: *"set Body Top to Top"*, then *"to Strong Reference"* - **Keep** each. Look in Properties; every other plane as it was. **Write down the numbers each answer reports.** Negative: *"set Body Top to Left"* - refused.
- BP5: *"add a reference plane Box Left at -300 left-right"* - Keep; *"make Box Left a Strong Reference and define the origin"* - **Keep**. Pass: Box Left Strong, Defines Origin Yes; Center (Left/Right) reads No. Load into a project: placed by Box Left. Negative: *"make Box Left Center (Left/Right)"* - refused naming that plane.
- BP6: BP1 to BP5 on **Revit 2020**, by chat. BP1 on 2020 ran 2026-10-20 (this file); the rest are owed.
