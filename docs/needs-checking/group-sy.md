# Needs checking — Group SY

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SY - FLEX_FAMILY version 5 says a labelled angle's mismatch in degrees - DRAFT, run owed on Revit 2024 and 2020

**Tracked as GitHub issue [#2012](https://github.com/Ajmalpshaik/Heron-AI/issues/2012) since 2026-12-15** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `flex-family` DRAFT,
version 7. Where this page gives a card named here another status or version, that was true when it was
written. No check is struck by this: a card's proof is one recorded run, and each row asks its own.

**Why:** [row 5b-2257](../fragment-issues/row-5b-2257.md), issue [#2004](https://github.com/Ajmalpshaik/Heron-AI/issues/2004).
[`flex-family`](../../brain/fragments/flex-family/fragment.yaml) version 4 passed every labelled dimension's
reading and its parameter's value through the feet-to-millimetre conversion, so an angle - radians in Revit -
was said as a length: 45 degrees read as about 239 mm. Version 5 reads the label's kind with the card's own
`kindOf`: an angle is said in degrees and held to 0.01 degrees. Lengths are said exactly as before.

**Where:** Revit 2024 first, then 2020 (D-131). **Scratch families only, never the owner's elbow:** in
`%TEMP%\heron-work\sy`.

| ID | Do this | Pass looks like |
|---|---|---|
| **SY1** | **Positive, rolled back.** On a scratch copy of Group SX's *SX Line Host* (a reference line, its angle labelled *SX Angle* = 90, its length *SX Length* = 200): `FLEX_FAMILY` two trials, `SX Angle=45` then `SX Angle=60; SX Length=250` | `allHeld` true, `restored` true; each trial line *"N of N driven sizes read their parameters"*, the angle label among them, no *NOT HELD*; no *"mm"* said of the angle |
| **SY2** | **Negative, rolled back.** A scratch family whose labelled angle cannot reach its value - [row 5b-2256](../fragment-issues/row-5b-2256.md)'s jam, an angled reference plane the angle's dimension turns, held so it cannot. Trials `<the angle>=60` | Refused naming the trial, nothing kept, with *"the angle labelled <name> reads N degrees and the parameter holds 60 degrees"* - degrees both sides, never *"mm"*. If Revit will not leave the jam standing to be read, write what it said instead; the words are what is checked |
| **SY3** | **Lengths unchanged.** QP9's flex - two trials, `Supply_Air_Width=200` then `Supply_Air_Width=300` - on a scratch copy of `pt-ahu` | The same words as QP9 on version 4 |
| **SY4** | **Revit 2020** (D-131) | SY1 to SY3 answer the same |

### Results, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

| Row | Result |
|---|---|
| SY1 | **PASS** - trial 1 (45 deg): nested box 77.78 x 77.78; trial 2 (60 deg, 250): 91.6 x 58.66; *"2 of 2 driven sizes read their parameters"*, `allHeld` true, `restored` true. Negative *No Such Angle=30*: refused, not a parameter |
| SY2 to SY4 | NOT RUN |
| Finding | The same day, a 5-trial FLEX_FAMILY on the QPDC flow bar Supply family was rolled back - *"nested family ...00001dd5 is not where it was"* - then passed as single trials and again as all 5. Not explained |

FLEX_FAMILY stays DRAFT.

### Results, 2026-12-19 (afternoon) - Revit 2024 build 24.3.60.12, session 52332, add-in 0.5.0.0, scratch copies under %TEMP%\heron-work\sy only, `heron_bridge_client.py validate --write`, rolled back

| Row | Result |
|---|---|
| SY2 | **PASS** - a fresh jam rig, `%TEMP%\heron-work\sy\SY2 Jam Rig.rfa` (a copy of SY Line Host), built with PROVEN cards: `CREATE_REFERENCE_PLANES` axis angle *SY2 Turn* at 45 degrees through the origin; two type Angle parameters *SY2 Angle* and *SY2 Hold* at 45; `LABEL_FAMILY_DIMENSION` *SY2 Angle* on Center (Front/Back) to SY2 Turn (dimension 3739) and *SY2 Hold* on SY2 Turn to Center (Left/Right) (3740) - one plane held by two angles that must add to 90. Saved. Trial *SY2 Angle=60*: refused, *"Trial 1 (SY2 Angle=60) could not be solved: the angle labelled SY2 Hold reads 30 degrees and the parameter holds 45 degrees. That size is one the family cannot take. NOTHING from this flex was kept."* - degrees both sides, no *mm*. It names the label that could not hold (SY2 Hold), not the one tried. Read back after: both labels 45.00 degrees, 1,733 elements. The validate client files it as `fragment_threw`, not a refusal line. Negative *No Such Angle=30*: *"Nothing was tried. "No Such Angle" is not a parameter of this family."* Record `%TEMP%\heron-work\sy\runs\sy2.json` |
| SY3 | **PASS** - on `SY3 pt-ahu.rfa` (copy of `session-1204\qp9\pt-ahu-qp9-2024.rfa`): *"Trial 1 (Supply_Air_Width=200): solid 2962 x 1259 x 1098 mm, centre X -29 Y -82, base Z 0 across 698 solid(s); 9 of 9 driven sizes read their parameters"*, the same for Trial 2 (300), `allHeld` true, `restored` true - QP9's words on version 4, but 9 not 12: QP9 first arranged a duct and a pipe connector (3 ties) and did not save them, so this copy has none. Negative *No Such Width=200*: *"Nothing was tried. "No Such Width" is not a parameter of this family."* Record `%TEMP%\heron-work\sy\runs\sy3.json` |
| SY4 | NOT RUN - Revit 2020 |

FLEX_FAMILY stays DRAFT.

### Row 5b-2295 reproduction, 2026-12-19 evening - Revit 2024, session 52332

The morning's five trials (`Length=20000; Neck_Diameter=500; Number_of_Inlets=4 | Length=41000; Neck_Diameter=550; Number_of_Inlets=8 | Length=48000; Neck_Diameter=500; Number_of_Inlets=8 | Length=2000; Neck_Diameter=150; Number_of_Inlets=1 | Length=48000; Neck_Diameter=550; Number_of_Inlets=8`) on `Heron TJ FlowBar Copy`, three separate runs: each `allHeld` true, `restored` true, every trial *"13 of 13 driven sizes read their parameters"* (15, 19, 19, 12, 19 nested families). **Not reproduced** in 3 runs; the row stays OPEN, unexplained. The same trials with `Actual_Supply_Air_Flow` added are refused before anything is tried: *"... (airFlow) is not a kind of parameter this card tries ..."*. Records `%TEMP%\heron-work\sy\runs\r2295-1..3.json`.

FLEX_FAMILY stays DRAFT: SY1 to SY3 pass on Revit 2024, SY4 (Revit 2020) is NOT RUN, and row 5b-2295 is open. Whether to sign on Revit 2024 alone (D-131) is the owner's call.

### SY4 and signing, 2026-12-19 night - Revit 2020 build 20191106_1200(x64), session 4164, add-in 0.5.0.0

| Row | Result |
|---|---|
| SY4 | **PASS** - *SY4 pt-ahu 2020* (a disk copy of `session-1204\qp9\pt-ahu-qp9-2020.rfa`), rolled back: `Supply_Air_Width` 200 and 300, *"698 solid(s); 9 of 9 driven sizes read their parameters"*, `allHeld` true, `restored` true; *No Such Width* refused, nothing tried |

**FLEX_FAMILY signed PROVEN by Ajmal PS** (typed *"Yes, sign it"*): main proof from SY3 (Revit 2024), a Revit 2020 entry from SY4 - PR #2062. Row 5b-2295 stays open: not reproduced in 3 runs, not explained.
