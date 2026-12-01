# Needs checking — Group RJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group RJ - CREATE_MEP_RUNS version 4 joins a run's ends to the connector it is drawn onto, and CONNECT_OPEN_ENDS by id with no selection step - DRAFT until proved (2026-12-01)

**Tracked as GitHub issue [#1583](https://github.com/Ajmalpshaik/Heron-AI/issues/1583) since 2026-12-01** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on 2026-12-01 the owner had Heron build a ducted fan coil unit family on Revit 2020 and test its
connectors in a scratch project. Each connector test took 4-5 Heron calls where 1-2 would do: a run drawn from
exactly a connector's point was left unjoined ([row 5b-2114](../fragment-issues/row-5b-2114.md)), joining known
elements by id went through a selection that is not needed ([row 5b-2115](../fragment-issues/row-5b-2115.md)), and
the `runs` format was found by being refused ([row 5b-2116](../fragment-issues/row-5b-2116.md)). The three are fixed
in the change that wrote this group; these rows are the run that proves them.

**What is done and what is not.** [`CREATE_MEP_RUNS`](../../brain/fragments/create-mep-runs/fragment.yaml)
(FRG-MEP-052) is at version 4 with an optional `joinEnds`; its C# changed, so it is DRAFT and `revit_change`
refuses it until this group is run and signed (D-117). Its `tests/cases.yaml` holds the version 4 cases. The
route by id for [`CONNECT_OPEN_ENDS`](../../brain/fragments/connect-open-ends/fragment.yaml) is words only, in
`mcp/server/heron_mcp_server.py` (`_by_id_lines`); that card's code is untouched and it stays PROVEN. **Nothing
here has been run in Revit** - it was written in a cloud session. The C# compiled against all eight releases' reference assemblies, 2020 to 2027, with `tools/check-fragments-compile.py` on 2026-12-01; a compile is not a proof.

**The model: a scratch project, never a client one** - Revit 2020 first, with the fan coil unit family of
2026-12-01 placed in it (an 800 x 200 duct connector, a 20 mm pipe connector). The points below are the ones
used on 2026-12-01; **read the unit's real connector points first and use those.**

| ID | Do this | Pass looks like |
|---|---|---|
| **RJ1** | `CREATE_MEP_RUNS` with runs `800x200: 0,-280,2943; 0,-1500,2943` - its first point on the unit's duct connector - and `joinEnds` true | `joined` 1, the unit named in `joints` with the size and the gap; the far end named in `endsOpen` as a free end. In Revit, Select Connected (Tab) from the duct reaches the unit |
| **RJ2** | The same for a pipe: runs `d20: -625,120,2870; -1200,120,2870`, its first point on the unit's pipe connector, `joinEnds` true | `joined` 1, the unit named; Select Connected from the pipe reaches the unit |
| **RJ3** | **Negative:** RJ1 with `joinEnds` left out | `joined` 0, the answer says *"NOTHING IS CONNECTED"*, as version 3; Select Connected from the duct does not reach the unit |
| **RJ4** | **Negative:** a `600x200` run on the 800 x 200 connector's point, `joinEnds` true | Not joined: `joined` 0, the end named in `endsOpen` with the unit and the size that did not match. Nothing else changed |
| **RJ5** | **Negative:** a pipe run (`d20`) drawn onto the duct connector's point, `joinEnds` true | Not joined: the end named in `endsOpen` with the domain that did not match |
| **RJ6** | When RJ1 to RJ5 pass: sign the version 4 proof on its record (D-30, `brain/heron_validate.py accept`), so the card can return to PROVEN; then the release ladder, Revit 2021 to 2027, as the card claims | The proof signed by the owner, the card PROVEN; each release's result written here, a release not reached said so |
| **RJ7** | `FILTER_ELEMENTS_BY_ID` with `elementIds=<duct id>,<unit id>` through `revit_read`, then `CONNECT_OPEN_ENDS` with `expect_from="filter-elements-by-id where elementIds=<the same ids>"` - on an unjoined duct end at the unit's connector | Joined, with **no** `SET_SELECTION` step: two calls. Select Connected from the duct reaches the unit |
| **RJ8** | **Negative:** `CONNECT_OPEN_ENDS` through `revit_change` with nothing selected and no `expect_from` | Refused, nothing changed: the `needs_unbound` reply, and under it the line *"Elements you know by ID: run FILTER_ELEMENTS_BY_ID ..."* naming the two-call route. `heron_resolve` for `CONNECT_OPEN_ENDS` shows the same line, and its `runs` words for `CREATE_MEP_RUNS` show the format with both examples |
