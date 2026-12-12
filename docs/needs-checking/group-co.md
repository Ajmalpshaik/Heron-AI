# Needs checking — Group CO

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CO - family parameters renamed in place, formulas and labels read back with the new names (2026-10-06)

**Tracked as GitHub issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**The owner's PC, Revit 2024, on a scratch family made for the purpose and confirmed by its title - never on
GM_PipeSupport_* or a FamilyN document he has open.** Asked for on 2026-10-06, when the pipe support family
GM_PipeSupport_FloorType1 needed "CC 1 to 2", "CC 2 to 3" and "CC 3 to 4" renamed to "Pipe CC 1 to 2" and so
on, and no tool renamed a family parameter (row [5b-349](../fragment-issues/section-5b-rows-326-350.md)):

- [`add-family-parameters`](../../brain/fragments/add-family-parameters/fragment.yaml) - `ADD_FAMILY_PARAMETERS`, FRG-PAR-022, version 3 (`renameExisting`)

Compiles on all eight releases, 2020 to 2027 (2026-10-06).

**Run on 2026-10-07, Revit 2024, session 51820, on scratch family `HeronRenameProof`** - made for it with
`CREATE_FAMILY_DOCUMENT` v2 (aimed at the scratch HeronUnlabelProof, rolled back there, with the pipe support
chat's word), saved as `%TEMP%\heron-work\HeronRenameProof.rfa`, and every write sent `--in` by that title.
Built in it and KEPT: type `Proof`, CC 1 to 2 = CC 2 to 3 = 300 mm (type lengths), Total = CC 1 to 2 + CC 2 to 3,
a plane `CC Plane` 300 mm from Center (Left/Right) with the dimension between them labelled CC 1 to 2, and a
300 x 200 x 200 mm box locked to those planes. No GM_PipeSupport_*, Project6 or FamilyN document was written to.
After every run REPORT_FAMILY_PARAMETERS read CC 1 to 2 and CC 2 to 3 at 300 mm - the rollbacks held.

| # | Check | Expected |
|---|---|---|
| ~~**CO1**~~ | On the scratch family - CC 1 to 2 and CC 2 to 3 (type lengths), Total = CC 1 to 2 + CC 2 to 3, a… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-07:** |
| ~~**CO2**~~ | The same family renamed, then FLEX_FAMILY setting Pipe CC 1 to 2 to a new length — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-07:** |
| ~~**CO3**~~ | A new name already in the family in other capitals, "CC 1 to 2=cc 2 to 3" — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-07** |
| **CO4** | A SHARED parameter renamed | Refused, saying its name comes with its GUID; nothing renamed |
| **CO5** | A new name with an operator (Pipe CC 1-2), a digit first, or a character Revit refuses (Pipe:CC) | Each refused by name, nothing renamed |
| **CO6** | A parameter a nested family's parameter is linked to, renamed | The link read back unchanged in keptLinks - **not yet run**: the scratch family has no nested family |
| **CO7** | The first positive case on Revit 2020 | The same read-back as on 2024 |
| ~~**CO8**~~ | The run records in `brain/proof-drafts/runs/` read and signed — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Drafted 2026-10-07 from `runs/add-family-parameters.json` (CO1 + CO3; gap: no second… |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run.

On a scratch family made like *HeronRenameProof* (see above: type Proof, type lengths CC 1 to 2 and CC 2 to 3, Total = their sum, a labelled dimension). Never GM_PipeSupport_*. `add-family-parameters` is PROVEN (version 4) and ADMIN: Admin and Changes on in Heron's Settings. Ask in the chat, read the reply, press **Discard** when Revit asks - a refusal changes nothing and raises no box.

| # | Type in the chat | Pass | Fail |
|---|---|---|---|
| CO4 | First, by hand: Family Types > New Parameter > Shared, any shared Length parameter, e.g. *Heron CO Shared*. Then: *"Rename the family parameter Heron CO Shared to Heron CO Renamed."* | refused, saying a shared parameter's name comes with its GUID; nothing renamed | renamed, or a Keep box |
| CO5 | *"Rename CC 1 to 2 to Pipe CC 1-2."* then *"Rename CC 1 to 2 to 1 Pipe CC."* then *"Rename CC 1 to 2 to Pipe:CC."* | each refused by name (an operator, a digit first, a character Revit refuses); nothing renamed | any rename done |
| CO6 | First, in the chat: *"Make a small Generic Model family with a length parameter Inner Len, save it, and nest it in this family."* (Keep), then by hand associate its Inner Len to the host's CC 2 to 3 (the small = button in Properties). Then: *"Rename CC 2 to 3 to Pipe CC 2 to 3."* - press **Keep** | `keptLinks` names the nested link, and in Properties the nested family's Inner Len is still associated with *Pipe CC 2 to 3* | the link broken or missing from `keptLinks` |
| CO7 | On **Revit 2020**, the arrangement again, then: *"Rename CC 1 to 2 to Pipe CC 1 to 2 and CC 2 to 3 to Pipe CC 2 to 3."* - press **Keep** | the formula reads *Total = Pipe CC 1 to 2 + Pipe CC 2 to 3*, the dimension label reads the new name, both still 300 mm - as on 2024 (CO1) | any formula or label left on the old name |
