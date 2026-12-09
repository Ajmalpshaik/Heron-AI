# Needs checking — Group CI

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CI - family type values: a material by its name and a URL as text (2026-10-06)

**Tracked as GitHub issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

`SET_FAMILY_TYPE_VALUES` version 2 writes a **material** parameter by the material's name and a **URL**
(and any parameter Revit keeps as text) as text. Version 1 refused both - seen 2026-10-06 in the family
`GM_PipeSupport_HexNut` with `Nut Material=TRG_Steel_Galvanised` and `URL=https://ajmalps.com`, which then
had to be typed in the Family Types dialog ([row 5b-341](../fragment-issues/section-5b-rows-326-350.md)).
The change is under `impl/`, so the version 1 proof went stale; **signed by Ajmal PS on 2026-10-06** on the CI1/CI2 record below, and PROVEN again.

**Run on 2026-10-06, rolled back**, on the scratch family *Family3* (Revit 2024, unsaved, made with
`CREATE_FAMILY_DOCUMENT` from *Metric Generic Model.rft*), never on the owner's `GM_PipeSupport_*` files.
The setup added a type material parameter `Nut Material` with `ADD_FAMILY_PARAMETERS` inside the same
rolled-back group; `URL` is the family's own built-in parameter.

| # | Run | Look for |
|---|---|---|
| ~~**CI1**~~ | validate --in "Family3" --negative-in "Family3" --write --setup add-family-parameters… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CI2**~~ | the same, `values=Nut Material=Unobtainium; URL=https://ajmalps.com` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CI3**~~ | `values=Nut Material=<By Category>` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CI4**~~ | the signature — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **DONE 2026-10-06:** |
| **CI5** | a material name that two materials share in different cases | refused naming both, nothing written. **Not run** - a family holding both was not arranged **Still NOT RUN 2026-11-20:** the arrangement cannot be made with Heron's own tools - `CREATE_STARTER_MATERIALS materialNames=HERON STEEL` beside an existing *Heron Steel* answered *"1 already there and left as they..."*, made nothing. Two case-twin materials need making by hand (or loading) first. |
| **CI6** | CI1 on **Revit 2020** and **2027** | The same answers. Compiled for 2020 to 2027; `ParameterType.Material` / `URL` before 2022 is read by reflection and has not run there **Revit 2020, Material half, held 2026-11-20** (build 20191106_1200, add-in 0.2.0.0), `SET_FAMILY_TYPE_VALUES` v5 on *Heron CL Types 2.rfa* (from `Metric Generic Model.rft`, type T2 made by this card, a type parameter *Nut Material* added by `ADD_FAMILY_PARAMETERS` - kept, scratch), for issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902), rolled back: `values=Nut Material=glass` - *"Wrote into the type \"T2\" ... Read back: Nut Material = \"Glass\" (was <By Category>)"* - found in another case, as CI1 read on 2024; negative `Nut Material=No Such Material` - *"Nothing was written. There is no material \"No Such Material\" in this family ... the closest are \"Air Surfaces\", \"Default Wall\", \"Heron Steel\""*. The **URL** half was not run: `ADD_FAMILY_PARAMETERS` no longer takes a URL kind (*"\"URL\" is not a kind this adds"*). Revit 2027 owed. **Proof read 2026-12-03 (R2, a cloud session, no Revit) - RE-RUN ON VERSION 8. This item names set-family-type-values version 5; the card has moved on to version 8 (PROVEN 2026-12-02). The proof read for version 8 was not matched to this item's own case, so it is not struck - run it on version 8.** |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run.

On *Heron CL Types 2.rfa* (Group CL's scratch family: types Standard and T2, a type material parameter *Nut Material*), with `HERON_CLIENT_ID=heron-pc` and `< /dev/null`. `set-family-type-values` is PROVEN at version 8 on 2020 with a 2024 entry, so these are hand lines, each rolled back, its record written to `%TEMP%\heron-work\j7\`. Its 2027 batch record is Group CL's job (`tools/jobs/j7-cl-set-family-type-values-rename-2026-12-09.yaml`).

| # | Do | Pass | Fail |
|---|---|---|---|
| CI5 | By hand in the family: Manage > Materials, duplicate a material twice and name the copies *Heron Twin* and *HERON TWIN* (if Revit refuses the second name, write that down - it settles CI5 as cannot-exist). Then `python mcp/client/heron_bridge_client.py validate --in "Heron CL Types 2" --out "$TEMP/heron-work/j7/ci5.json" --write --set typeName=T2 --set "values=Nut Material=heron twin" --negative-set typeName=T2 --negative-set "values=Nut Material=No Such Material" set-family-type-values` | positive REFUSED naming both *Heron Twin* and *HERON TWIN*, nothing written | one of the two picked silently |
| CI6 (2020, v8) | `validate --in "Heron CL Types 2" --out "$TEMP/heron-work/j7/ci6-2020.json" --write --set typeName=T2 --set "values=Nut Material=glass; URL=https://ajmalps.com" --negative-set typeName=T2 --negative-set "values=Nut Material=No Such Material" set-family-type-values` | *Read back: Nut Material = "Glass"* and URL as typed (the URL half the 2020 run did not reach - URL is the family's own type parameter, no ADD_FAMILY_PARAMETERS needed); negative *Nothing was written. There is no material "No Such Material"* with the closest names | another answer than the v5 run of 2026-11-20 above |
| CI6 (2027) | The same family made again on Revit 2027 (Group CL's 2027 arrangement), then the CI6 line with out `ci6-2027.json` | the same two answers | any difference - record it |

**A value that holds a semicolon cannot be typed** - the values are split on `;` before the fragment sees
them. A URL with a `;` in it is the one case likely to meet this; none of the owner's do.
