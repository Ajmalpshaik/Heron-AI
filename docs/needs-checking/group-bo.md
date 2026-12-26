# Needs checking — Group BO

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group BO - one form's material: linked to a family material parameter, or set to a material, one form at a time (2026-10-01)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Card names, read 2026-12-09 (a cloud session, no Revit):** `set-family-form-material` is DEPRECATED - merged into `LINK_FAMILY_PARAMETER` (PROVEN) on 2026-11-01, as its `deprecated:` block says. A form's Material is now `LINK_FAMILY_PARAMETER` with `forms=` the ids and `Material=` the parameter, a material, or `by category`. BO's checks below are still owed, to be run on that card; the old job file `tools/jobs/archive/family-form-material-2026-10-01.yaml` is retired and a dry run refuses it.

**The owner's PC, Revit 2024 first, then 2020.** One new tool, added the same day as Groups BL to BN because
the `family-creation` skill's own NOT YET line named materials, and nothing could give the body and the neck
of one family different ones: [`set-family-form-material`](../../brain/fragments/set-family-form-material/fragment.yaml)
- `SET_FAMILY_FORM_MATERIAL`, FRG-PAR-028. LINK_FAMILY_PARAMETER links every element of a category at
once; this is the Material row in Properties for the forms named - linked to a family material parameter,
set to one material, or put back to <By Category>.

**What is already known, and it is NOT a proof.** It compiles on all eight releases
(`tools/check-fragments-compile.py`, 2026-10-01), and every Revit call it makes reads the same 2020 to 2027.
A parameter's kind is read by reflection - `SpecTypeId.Reference.Material` from 2022, `ParameterType.Material`
before it, gone from 2023 - so **2020 is a different path, not a repeat**. **It has not met a model**, and it
is `DRAFT`. The proof plan is [`tools/jobs/archive/family-form-material-2026-10-01.yaml`](../../tools/jobs/archive/family-form-material-2026-10-01.yaml).

| # | Check | Expected |
|---|---|---|
| **BO1** | Group BM's arrangement plus a material type parameter `Body Material`: the cylinder's id, material `Body Material`; then a second solid, material `Default`; then the first again with `by category` | The first LINKED - its Material row greyed with the associate button on Body Material, LOOKED AT; the second SET to Default, the first still linked; then the first back to <By Category> with its link removed, the answer saying so. **Negative:** `Neck Diameter`, a length, refused as not a material parameter, nothing changed |
| **BO2** | BO1 on **Revit 2020** | The same answers - the reflection path for a parameter's kind is the other branch there |

### Ready to run (2026-12-09)

Written in a cloud session with no Revit - nothing below has been run. Kept, ticked or struck: nothing. `set-family-form-material` is DEPRECATED since 2026-11-01; the job is now `LINK_FAMILY_PARAMETER` with `forms=` (its card's `deprecated:` block). That card is proven on 2020 and 2024, so no job file runs here - these are looks.

Group BM's arrangement (its Ready block), plus a material type parameter `Body Material` and a second solid, in a chat on Revit 2024:

- BO1: *"Link the cylinder's material to Body Material"* - **Keep**. Look: its Material row in Properties greyed, the associate button on Body Material. *"Set the second solid's material to Default"* - **Keep**; the cylinder still linked. *"Put the cylinder's material back to by category"* - **Keep**; the answer says the link was removed. Negative: *"link the cylinder's material to Neck Diameter"* - refused as not a material parameter, nothing changed.
- BO2: BO1 on **Revit 2020**. Pass: the same answers.
