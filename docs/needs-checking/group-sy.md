# Needs checking — Group SY

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SY - FLEX_FAMILY version 5 says a labelled angle's mismatch in degrees - DRAFT, run owed on Revit 2024 and 2020

**Tracked as GitHub issue [#2012](https://github.com/Ajmalpshaik/Heron-AI/issues/2012) since 2026-12-15** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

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
