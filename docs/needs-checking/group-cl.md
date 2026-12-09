# Needs checking — Group CL

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CL - family types renamed and deleted in the Family Editor (2026-10-06)

**Tracked as GitHub issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

`SET_FAMILY_TYPE_VALUES` version 3 renames a family's TYPE - `"Type Name=HexNut - ISO 4032"` in its
`values`, the way the Family Types dialog's Rename sits beside its rows - and deletes one with the
optional switch `deleteType`. Before it, the type `Standard` in `GM_PipeSupport_HexNut` had to be renamed
by hand ([row 5b-343](../fragment-issues/section-5b-rows-326-350.md)). The new name rides in `values`
because the binder refuses an absent text value (HeronBindingNote.AbsentValue); a separate `renameTo`
would have stopped every existing call - chosen by Ajmal PS on 2026-10-06. The change is under `impl/`, so
the version 2 proof went stale; **signed by Ajmal PS on 2026-10-06** on the CL1/CL2 record below, and PROVEN again.

**Run on 2026-10-06, rolled back**, on the scratch family *Family14* (Revit 2024, session 51820, unsaved,
made with `CREATE_FAMILY_DOCUMENT` from *Metric Generic Model.rft*), never on the owner's
`GM_PipeSupport_*` files. The arrangement - two types, `Standard` and `T2`, each with a URL - was made KEPT
in that scratch family with version 3 itself, and every run below rolled back.

| # | Run | Look for |
|---|---|---|
| ~~**CL1**~~ | validate --write --set "typeName=Standard" --set "values=Type Name=Test - A" --negative-set… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CL2**~~ | the negative half of CL1: `Type Name=t2` - a name `T2` already has, in another case — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CL3**~~ | `typeName=T2`, `values=` (empty), `deleteType=true` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06, rolled back:** |
| ~~**CL4**~~ | `values=Type Name=Nut [M12]` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06, rolled back:** |
| ~~**CL5**~~ | `deleteType=true` with `values=URL=x` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06, rolled back:** |
| ~~**CL6**~~ | a rename of a type that does not exist — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06** |
| ~~**CL7**~~ | Family14 after CL1 to CL5 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CL8**~~ | the signature — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **DONE 2026-10-06:** |
| ~~**CL9**~~ | `deleteType=true` on a family's ONLY type | refused, nothing deleted. **Not run** - a one-type family was not arranged **HELD 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), `SET_FAMILY_TYPE_VALUES` v5 on *Heron CL Types.rfa* - made from `Metric Generic Model.rft` by `CREATE_FAMILY_DOCUMENT` in `%TEMP%\heron-work\issues-1120`, its one type *T1* made by this card (kept, *"Made the type \"T1\", now the family's current type"*) - for issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902), rolled back:** `typeName=T1 deleteType=true` - refused *"Nothing was written. \"T1\" is the family's only type, and a family with no type cannot hold a formula or a value - make another type first, then delete this one."*; nothing deleted. |
| ~~**CL10**~~ | a family with its OWN parameter called `Type Name`, then `Type Name=x` | refused as ambiguous. **Not run** **HELD 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), `SET_FAMILY_TYPE_VALUES` v5 on *Heron CL Types.rfa* - made from `Metric Generic Model.rft` by `CREATE_FAMILY_DOCUMENT` in `%TEMP%\heron-work\issues-1120`, its one type *T1* made by this card (kept, *"Made the type \"T1\", now the family's current type"*) - for issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902), rolled back,** the family given its own type parameter *Type Name* (`ADD_FAMILY_PARAMETERS`, kept; Revit took the name - *"Type Name (Text, type, under Data)"*): `typeName=T1 values=Type Name=x` - refused *"Nothing was written. This family has its own parameter called \"Type Name\", so \"Type Name=\" could mean that parameter or the type's name - rename the parameter first."* |
| **CL11** | CL1 on **Revit 2020** and **2027** | The same answers. `RenameCurrentType` and `DeleteCurrentType` read the same 2020 to 2027 (api-surface) and compile on all eight releases; not run there **Revit 2020 half held 2026-11-20** (build 20191106_1200, add-in 0.2.0.0), *Heron CL Types 2.rfa* (from `Metric Generic Model.rft` by `CREATE_FAMILY_DOCUMENT`, types *Standard* and *T2* made by this card, kept), CL1's own values, rolled back: `typeName=Standard values=Type Name=Test - A` - *"Renamed the type \"Standard\" to \"Test - A\" ... The family's types are \"T2\", \"Test - A\""*, typeUsed *Test - A*, typesNow *"T2", "Test - A"* - CL1's answer word for word; CL2's `Type Name=t2` - refused *"Nothing was written. The family already has a type \"T2\", and Revit does not tell type names apart by case ..."*. Not struck: Revit 2027 is still owed. |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run.

| # | Do | Pass | Fail |
|---|---|---|---|
| CL11 (2027) | On **Revit 2027**: a new family from *Metric Generic Model.rft*, saved as *Heron CL Types 2*. In the chat: *"In this family make two types, Standard and T2."* - press **Keep**. Then `python tools/batch-prove.py tools/jobs/j7-cl-set-family-type-values-rename-2026-12-09.yaml --release 2027 --dry-run`, then the same with `--session <pid>` in place of `--dry-run` | positive: renamed *Standard* to *Test - A*, typesNow *"T2", "Test - A"* - CL1's answer; negative (`t2`): refused, Revit does not tell type names apart by case; the family still holds Standard and T2 afterwards | any other answer, or the family renamed after the run |


**The routing check ranks it #2** for *rename the family type* (behind `RENAME_FAMILY`) and *delete this
family type* (behind `DELETE_FAMILY_PARAMETERS`) on nearness alone, but `heron_retrieve.py` picks it first
for both - and for *rename type Standard to HexNut - ISO 4032* - because each is a declared utterance. The
two neighbouring cards name it in their routing notes.
