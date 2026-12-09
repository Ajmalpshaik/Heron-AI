# Needs checking — Group AL

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group AL - duct routing in three calls: draw every run, fit every joint, join (2026-09-24)

**Tracked as GitHub issue [#1001](https://github.com/Ajmalpshaik/Heron-AI/issues/1001) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**The owner's PC, Revit 2024 first, then 2020.** Two fragments were written on 2026-09-23 while
routing supply duct in Project1 with the owner watching, and the skill that uses them the next day:

- [`create-mep-runs`](../../brain/fragments/create-mep-runs/fragment.yaml) - `CREATE_MEP_RUNS`,
  FRG-MEP-052: every run of a layout, each at its own size, in one call.
- [`fit-mep-joints`](../../brain/fragments/fit-mep-joints/fragment.yaml) - `FIT_MEP_JOINTS`,
  FRG-MEP-051: the fitting at every joint in one call - elbow, tee, tap, transition, union, cross -
  all or nothing.
- [`duct-layout`](../../brain/skills/duct-layout.yaml) - the skill: read the connectors, plan each
  unit in its own direction, then those two and `CONNECT_OPEN_ENDS`.

**What is already known, and it is NOT a proof.** Run live through `revit_change` on Project1,
Revit 2024, session 42080, and read back with `select-by-connection-status` each time:
five rooms (50 ducts, 45 fittings - 15 taps, 25 elbows, 5 transitions - 25 joins), then thirty rooms
in six blocks at 0, 45, 90, 180, -90 and -51 degrees (180 runs, 300 ducts, 270 fittings - 90 taps,
150 elbows, 30 transitions - 150 joins), every duct and fitting joined at every end, no diffuser
moved. **What is missing is D-30's record:** no run went through `heron_validate`, nothing carries a
negative case, and neither fragment has a fingerprint. Both are `DRAFT` until the owner accepts one.

*Placed 2026-09-24 with FRAGMENT-ISSUES rows 5b-192 to 5b-194.*

| # | Check | Expected |
|---|---|---|
| **AL1** | `create-mep-runs` through `heron_validate`, on a working copy: two runs, `850x195` then `300x300`, sharing a point | `runsDrawn 2`, `segments` as many as the point pairs, `sized` the same, and the sizes read back from the model - not from the answer **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** Not struck although the issue lists it as settled: `create-mep-runs` went from version 1 to version 4 and is PROVEN there (proof 2026-12-02, Heron Prove Project, Revit 2020), but that proof drew one duct run; this item's two runs, 850x195 then 300x300 sharing a point, were not run. |
| **AL2** | `create-mep-runs` with one run of three whose point is written `3075;-2100` instead of `x,y,z` | It THROWS before any duct exists, naming `run 3` and the point; the model as before, re-read. A run that snaps - a size the duct type will not take - rolls back the same way, naming asked and made |
| **AL3** | `fit-mep-joints` through `heron_validate`, on ducts drawn by AL1's arrangement plus a branch started on the main's centreline, with a duct type whose routing preference is Taps | One transition - built into the LARGER run - and one tap; `freeEnds` counts the ends meeting nothing; `select-by-connection-status` finds no open end among what it fitted |
| **AL4** | `fit-mep-joints` on a joint Revit will not fit - a drop shorter than its elbow's leg | Nothing kept anywhere, and the answer names the joint. **Watch which layer refuses:** on 2026-09-23 Revit posted *"modified to be in the opposite direction"* at commit and the add-in rolled back - the fragment's own all-or-nothing throw has never been seen to fire |
| **AL5** | The `duct-layout` skill end to end on a model the owner lays out fresh, one room at an angle nobody has used | The three calls, then `select-by-connection-status` on Ducts and Duct Fittings: 0 open. The route follows his rules in the skill's note - taps, radius elbows, a straight main out of the unit |
| **AL6** | AL1 to AL3 on **Revit 2020** | The same answers. net472 is the older runtime and the routing preferences of the 2020 template may differ - record the duct type used |
| **AL7** | `fit-mep-joints` version 2 through `heron_validate`, on a working copy: a `300x300` run drawn FROM a unit's `850x195` supply outlet, and a `225x225` drop ending on a `225x225` diffuser neck | One transition straight onto the outlet, `ontoOutlets 1`, the unit not moved and the duct shortened by the transition's length; the drop on the neck of its own size left in `freeEnds` - the negative case. Then Revit's Duct Sizing on the run: `select-by-connection-status` finds 0 open ends and the main still carries its taps |

*2026-09-28, not a proof.* Version 2 run live through `revit_change` on "heron ai bulding", Revit 2024,
session 27288: 14 offices, 126 ducts and 126 fittings - 70 elbows, 28 taps, 28 transitions, 14 of them
straight onto a unit's outlet - then `select-by-connection-status` found 0 of 258 duct pieces open. The
owner's Duct Sizing on Offices 01 and 02 left both joined. Why the check exists:
[FRAGMENT-ISSUES 5b-250](../fragment-issues/section-5b-rows-226-250.md).

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. Every line with
`HERON_CLIENT_ID=heron-pc` and `--session <pid>`; Ask to Keep OFF; every write rolled back unless it says Keep.
`create-mep-runs` (v4) and `fit-mep-joints` (v3) are PROVEN on Revit 2020, so the Revit 2024 checks go
through `--release 2024` or a one-off command, never a plain batch (it would say ALREADY).

- **AL3 - job file, Revit 2024, "Ducts OI31".**
  `python tools/batch-prove.py tools/jobs/j14-al-ducts-oi31-revit2024-2026-12-09.yaml --release 2024 --dry-run`, then
  without `--dry-run`. PASS: negative `fitted 0`; positive `fitted 2` - one transition at x 106000 built into the
  850x195 run, one tap at x 103000. FAIL: a tee instead of a tap, the transition on the 300x300 side, or the
  negative fitting anything.
- **AL1 - command, Revit 2024, "Ducts OI31".**
  `python mcp/client/heron_bridge_client.py fragment create-mep-runs --write --set "systemType=Supply Air" --set "ductType=Rectangular Duct: Radius Elbows / Taps" --set "level=Level 1" --set "runs=850x195: 100000,100000,2700; 106000,100000,2700 | 300x300: 106000,100000,2700; 109000,100000,2700" < /dev/null`
  PASS: `runsDrawn 2`, `segments 2`, `sized 2`, the summary naming 850x195 and 300x300. FAIL: one run, a size
  snapped, or `sized` less than `segments`.
- **AL2 - command, same model.** The AL1 line with `runs=850x195: 100000,100000,2700; 106000,100000,2700 | 300x300: 106000,100000,2700; 109000,100000,2700 | 300x300: 3075;-2100`.
  PASS: an error naming `run 3` and the point, and `select-by-connection-status` on Ducts afterwards finds no new
  duct. FAIL: any duct drawn, or a message that does not name run 3.
- **AL4 - chat, Revit 2024, a saved scratch copy.** Draw by hand a 300x300 run with a drop shorter than its elbow
  (about 150 mm), select both pieces, type: *"fit the joints of these ducts"*. Look at the reply's `outcome:` and
  the model. PASS: nothing kept, the answer names the joint. RECORD which layer refused - Revit's own *"modified to be
  in the opposite direction"* or the card's own refusal. FAIL: a fitting kept, or a joint fitted half-way.
- **AL5 - chat, the owner's own fresh layout.** One room at an angle not used before (for example 30 degrees), a unit
  and diffusers placed. Type: *"lay out the supply duct for this room"*. Then *"show open duct ends"* (Ducts and Duct
  Fittings). PASS: three calls (runs, joints, open ends), 0 open, taps and radius elbows, a straight main out of the
  unit; Keep. FAIL: an open end, a diffuser moved, or a fourth call to repair.
- **AL6 - Revit 2020, P1102 MEP (scratch copy).** The AL1 and AL2 lines, and AL3 as one validate:
  `python mcp/client/heron_bridge_client.py validate --in "P1102 MEP" --out brain/proof-drafts/runs/fit-mep-joints-al6.json --write --setup create-mep-runs --keep-chain --set "ductType=<OWNER: a 2020 duct type whose routing preference is Taps>" --set "level=Level 1" --set "runs=<AL3's runs>" --set "systemType=Supply Air" --set toleranceMm=10 --negative-set ... fit-mep-joints`
  (copy the rest from the AL3 dry run's printed command). PASS: the same answers as on 2024; RECORD the duct type.
- **AL7 - chat or command, Revit 2024, a scratch copy with a unit whose supply outlet is 850x195 and a diffuser with a
  225x225 neck.** Draw a 300x300 run from the outlet and a 225x225 drop onto the neck, select both, type: *"fit the
  joints of these ducts"*; then run Revit's Duct Sizing on the run and *"show open duct ends"*. PASS: one transition onto
  the outlet, `ontoOutlets 1`, the unit not moved, the drop left in `freeEnds`; after Duct Sizing 0 open ends and the
  main's taps still there. FAIL: the unit moved, a second fitting on the neck, or an open end after sizing.
