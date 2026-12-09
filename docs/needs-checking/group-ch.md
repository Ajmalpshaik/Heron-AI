# Needs checking — Group CH

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CH - PLACE_HOSTED_FAMILY version 4: a family into the roof, floor or ceiling at each point, and a window that faces out (2026-10-06)

**Tracked as GitHub issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Built 2026-10-06 (PR #423) on rows [5b-325](../fragment-issues/section-5b-rows-301-325.md), [5b-326](../fragment-issues/section-5b-rows-326-350.md) and [5b-293](../fragment-issues/section-5b-rows-276-300.md).
[`place-hosted-family`](../../brain/fragments/place-hosted-family/fragment.yaml) is DRAFT, version 4, and
compiles on Revit 2020 to 2027.** It reads the family's own Host setting - Wall, Floor, Ceiling or Roof -
and places into the host found at each point; a window keeps facing its wall's exterior.

**Already measured, rolled back, in Project2** (Revit 2024, session 51820), a never-saved scratch
project the owner opened for it, arranged as
[`tools/jobs/place-hosted-family-v4-2026-10-06.yaml`](../../tools/jobs/place-hosted-family-v4-2026-10-06.yaml)
says: a skylight into the flat roof on Level 2 with Level 1 named, and nothing at a point with no
roof; two windows facing out on their walls, and nothing at points with no wall; a ceiling light in
the ceiling at its underside, turned 90 degrees; two skylights turned 90 and 30 degrees; a point under
two ceilings refused naming both; one already there found, not doubled, and turned; face-based and
level-based families refused naming the tool that places them. The run records are on the owner's PC,
git-ignored, in `brain/proof-drafts/runs/` of the worktree that ran them - `place-hosted-family.json`
is the skylight's, the one to sign.

| # | Run | Look for |
|---|---|---|
| ~~**CH1**~~ | **Sign the skylight proof** - read `brain/proof-drafts/place-hosted-family.yaml`, then `python brain/heron_validate.py accept place-hosted-family --by "Ajmal PS"`, in the worktree that holds it | Positive: placed 1 into roof 353520 'Generic - 400mm' on Level 2 although Level 1 was named; its Level reads 'Level 2'. Negative: placed empty, *"no roof on any level is over it"*. Fingerprint `98a6ae3870d0de99`, the code as committed. The gap it names - no second route - is CH4 **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the sign step is done: place-hosted-family is PROVEN at version 5, signed by Ajmal PS on 2026-11-26 (Night Rig 1126, Revit 2020), positive and negative on the card - this row's own skylight case on Level 2 was not matched to that proof; nothing was run again** |
| **CH2** | **Look at Project2 in Revit** - KEPT there on 2026-10-06: one M_Skylight-Flat 1200 x 1200mm in the roof at (4000, 3000), two M_Fixed 0915 x 1220mm at a 900 mm sill on the south wall at (4000, 0) and the east wall at (8000, 3000), one M_Troffer Light in the ceiling at (6000, 4000) turned 90 degrees | Select each: Properties names its host - the roof, the wall, the ceiling. A section through the skylight shows it cutting the roof, which read 22.243 m3 and 55.604 m2 against 22.704 m3 and 56.76 m2 uncut. Each window's exterior - its flip arrows' side - faces outside. Each placement is one Ctrl+Z |
| **CH3** | **The floor path** - a FLOOR-hosted family: one made from `Metric Generic Model floor based.rft`, or a manufacturer's - at points over a slab on its level, and one at a point off it | In that floor, at its top face, read back like the roof's. **Negative:** the point off the slab in `noHost`, naming the levels where a floor IS there. Not run: no floor-hosted family was in the library on this PC - every drain, outlet and register tried was face-based or level-based, and was refused **RUN 2026-12-09, Revit 2024 (session 72052, add-in 0.5.0.0) - PASS, as `place-hosted-family`' Revit 2024 entry.** Project2 was not to hand: on QY Rig 1209 (scratch, Revit 2024 MEP template) a floor *Generic 300mm* on Level 1 over (-100,-100) to (8100,6100) was made by `create-floor`, a family *CH Floor Box 1209* made from Revit 2024's *Metric Generic Model floor based.rft* by `create-family-document` (no geometry) and loaded by `load-family` - all kept, scratch. `batch-prove --release 2024` on a copy of the j7-ch job file, rolled back: positive at (2000, 2000) - `placed` 1, *Host setting read off the family: Floor. point 1 (2000, 2000) - placed in Floors 1347388 'Generic 300mm' on 'Level 1', at (2000, 2000, 0) mm, its top face at 0 mm*; negative at (20000, 20000) - `placed` 0, `noHost` *point 1 (20000, 20000) - no floor on 'Level 1' is under it, so nothing was placed there* (no floor on any level there, so none to name). Signed by Ajmal PS on his standing word. Not looked at on screen (rolled back). |
| **CH4** | **The second route, by hand** - Revit's own Architecture > Window with M_Skylight-Flat, in a roof plan, clicked into the same roof beside one this placed | Both read the roof as their host, both cut the roof by the same opening - its Volume drops the same for each - and both move with the roof's edge. Compare their Level: this tool's reads the roof's own level |
| **CH5** | **A sloped roof** - a skylight over a pitched roof, rotation blank and then 90 | Hosted in the roof where the vertical line meets its sloped face. Whether a turn about the vertical line behaves on a slope is not measured |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run. Revit 2024, Project2 (scratch). Ask to Keep off unless a row says Keep.

| # | Type in the chat, or run | Look at - pass | Fail |
|---|---|---|---|
| CH2 | *"Select the skylight, the two windows and the troffer light Heron placed in Project2, and tell me each one's host."* Then look in Revit | Properties names the roof, the wall, the ceiling for each. A section through the skylight shows it cutting the roof. Each window's flip arrows on the outside. Ctrl+Z takes one placement back at a time | a host missing, a window facing in, or the skylight not cutting |
| CH3 | Load a floor-hosted family, fill the two `# OWNER:` lines, then `python tools/batch-prove.py tools/jobs/j7-ch-revit2024-2026-12-09.yaml --release 2024 --session <pid> < /dev/null` | Positive placed 1 in the Level 1 floor at its top face; negative placed empty, the point in `noHost` | placed off the slab, or the positive refused |
| CH4 | By hand: Architecture > Window, M_Skylight-Flat, in a roof plan, click into the same roof beside the one Heron placed | Both name the roof as host; the roof's Volume drops the same for each; both move with the roof edge. Write down each one's Level | the two read different hosts or cut differently |
| CH5 | On a scratch pitched roof: *"Place one M_Skylight-Flat 1200 x 1200mm into the sloped roof at <x>,<y>, rotation blank."* Then the same with rotation 90. Press **Discard** each time after looking | Hosted in the sloped face where the vertical line meets it; with 90 it is turned in plan. Write down how the turn looks on the slope | not hosted, or hosted on another roof |

**Nothing to put right in "Heron loads test":** the eight windows version 3 turned inside-out there
were turned back by hand with FLIP_ELEMENTS and read back facing out (row 5b-325). No add-in deploy
and no Revit restart are needed for version 4 - it is fragment code, read from disk on every call;
chats use it once the PC's main checkout has the merge.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `PLACE_HOSTED_FAMILY` reads PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS,
2026-10-18, on Project2 (3,035 elements), Revit 2020, session 13520. So where this page calls a card named here DRAFT,
or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the card.
Whether CH1 to CH5 were what that proof ran is NOT sorted here: for the owner.
