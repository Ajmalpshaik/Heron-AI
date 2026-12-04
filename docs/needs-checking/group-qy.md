# Needs checking — Group QY

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in this
> file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back into the
> register for every tool that reads the register.

## Group QY - CHECK_MINIMUM_CLEARANCE version 5 (vertical clearance merged in), CHECK_SLEEVE_SIZE version 3 and PROPOSE_MEP_OPENINGS version 3 - DRAFT until proved (2026-11-26)

**Tracked as GitHub issue [#1453](https://github.com/Ajmalpshaik/Heron-AI/issues/1453) since 2026-11-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the owner's answers on issue [#1088](https://github.com/Ajmalpshaik/Heron-AI/issues/1088), 2026-11-26,
to [row 5b-1878](../fragment-issues/row-5b-1878.md) (A) and (B) and [row 5b-1879](../fragment-issues/row-5b-1879.md)
items 1 and 2. Three PROVEN cards changed their C# and went back to DRAFT, and one was retired:

- `CHECK_MINIMUM_CLEARANCE` version 5 - `CHECK_VERTICAL_CLEARANCE` merged in (*"Yes, one tool"*), now DEPRECATED.
  `stackedOnly` measures only pairs one above the other in plan, the vertical gap, each row naming the upper one;
  `slopedOrVertical` counts runs whose box is the whole rise. `overlapAs` ([D-208](../decisions/D-208.md)) says how
  an overlap reads: `clash` (the default) - CLASH with its depth in `overlapsMm`, too close whatever clearance was
  asked - or `zero`, version 4's 0 mm. `clashing` counts the overlapping pairs either way.
- `CHECK_SLEEVE_SIZE` version 3 - every service through a sleeve is judged, not the first; a sleeve with two or more
  is in `combined`, and oversize is not judged for it.
- `PROPOSE_MEP_OPENINGS` version 3 - each pipe and duct is asked whether it carries insulation, and twice its
  thickest wrap is added to the hole only when it does (D-208).

Each card's `tests/cases.yaml` holds every case, each marked *Group QY*; these rows are the run.

**What is done and what is not.** Compiles for 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-11-26), on
Linux with no Revit. **Never run in Revit.** Not known until a run: whether a crossing at 45 degrees overlaps in
plan over its box corner the way the vertical card assumed; how deep a box overlap reads for two pipes that only
cross (the smallest of three axis overlaps); whether `GetInsulationIds` on a duct returns its insulation and never
its lining. Row [5b-2055](../fragment-issues/row-5b-2055.md) (nominal against outside diameter) is a separate
question, not settled here.

**2026-12-03, row [5b-2055](../fragment-issues/row-5b-2055.md), issue [#1452](https://github.com/Ajmalpshaik/Heron-AI/issues/1452):**
`PROPOSE_MEP_OPENINGS` is version 4 and DRAFT again - a pipe's hole is sized from its Outside Diameter, the size
`CHECK_SLEEVE_SIZE` reads first. Its version 3 proof stays as the record and answers QY10 and QY11 for version 3
only. **QY13** and **QY14** are version 4's owed run; QY10 to QY12 are run on version 4 too.

**2026-12-04, row [5b-2162](../fragment-issues/row-5b-2162.md), issue [#1756](https://github.com/Ajmalpshaik/Heron-AI/issues/1756):**
`CHECK_SLEEVE_SIZE` is version 4 - PROVEN 2026-12-04 on Revit 2020 (Night Rig 1126, scratch copy; QY15 PASS, QY17 in part, Revit 2024 not run) - a service's size is read by Revit's built-in parameters, never by its
English names. Version 3 was never run, so QY8, QY9 and QY12 are run on version 4; **QY15** to **QY17** are its new rows.

**The model: scratch, never a working one** - Revit 2024 first (version 4's proof ran there), then 2020.
`qy-scratch`: new from the mechanical template. **Stack** - a 600 x 300 duct `D-1` at 3000 mm to its bottom, a 100 mm
pipe `P-1` directly under it 90 mm below the duct's bottom, a second 100 mm pipe `P-2` beside `D-1` - 60 mm clear
of its side in plan, at the same height as `P-1` - and a duct `D-2` that interpenetrates `D-1` by 30 mm in height over a short length.
A vertical pipe riser `R-1` beside them. **Sleeves** - a 200 mm sleeve family instance `S-1` in a wall with two pipes
through it, 100 mm and 160 mm; `S-2`, a 200 mm sleeve with one 150 mm pipe. **Openings** - a 150 mm pipe with
25 mm pipe insulation and a 400 x 250 duct with 50 mm duct insulation, each crossing a wall, and a bare 400 x 250 duct
with a lining. Write each element's id here before the run.

**Matched to the recorded proofs, 2026-12-03 (R9, a cloud session with no Revit; issue #1453).** `check-minimum-clearance` v5 and `propose-mep-openings` v3 are PROVEN again (Ajmal PS, 2026-11-26, Night Rig 1126, Revit 2020, rolled back; fingerprints equal today's code). `check-sleeve-size` is still DRAFT at v3: its one proof block is of 2026-10-22 (Heron Capture Test, Revit 2020) and no longer matches the code. `check-vertical-clearance` is DEPRECATED, so no item here asks for it. Each item was read against those proofs; nothing was run again and **none of the twelve is settled.** The v5 clearance proof ran the default path - `stackedOnly` and `overlapAs` left out, `clashing` 0, `overlapsMm` empty, no sheets, no riser; the openings proof had no insulation anywhere in the model.

| ID | Do this | Pass looks like |
|---|---|---|
| **QY1** | **Negative, first.** `CHECK_MINIMUM_CLEARANCE` on `P-2` and a duct far off in plan but at the same height, `stackedOnly` true, `defaultClearance` 5000 | `violations` 0, `clashing` 0, *"1 pair(s) passed over: not one above the other in plan"*. With `stackedOnly` false the same pair is reported **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** `check-minimum-clearance` v5 proof: positive 10 duct fittings, `defaultClearance` 5000, 45 pairs too close; negative sprinklers with `defaultClearance` 1, 0 pairs. `stackedOnly` was left out (false), so no pair was passed over as not one above the other. |
| **QY2** | `CHECK_MINIMUM_CLEARANCE` on `D-1`, `P-1`, `P-2`, `stackedOnly` true, `defaultClearance` 100 | `D-1` *"is ABOVE"* `P-1`, about 90 mm, *"10 mm short"* - check against a section; the `D-1` - `P-2` pair passed over and counted. With `stackedOnly` false, `D-1` - `P-2` is reported too, at about 60 mm, and `D-1` - `P-1` reads the same 90 mm **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** Same proof: `stackedOnly` never true; the D-1, P-1, P-2 stack was not built, so no *is ABOVE* row was read. |
| **QY3** | `CHECK_MINIMUM_CLEARANCE` on `D-1` and `D-2`, `defaultClearance` 0, `overlapAs` left out | One row *"CLASH ... overlap by"* about 30 mm (with `stackedOnly` true, *"in height"*); `clashing` 1; `overlapsMm` holds the depth; `gapsMm` 0, never negative. Version 4 reported nothing **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** Same proof: `clashing` 0 and `overlapsMm` empty in both runs - no overlapping pair was measured, so the CLASH row and its depth are unseen. |
| **QY4** | The same with `defaultClearance` 100 and `overlapAs` zero | The version 4 row: *"REAL GAP 0 mm against 100 required"*; `overlapsMm` empty; `clashing` 1 **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** Same proof: `overlapAs` was left out (default clash); `zero` was never asked. |
| **QY5** | `overlapAs` deep | *"NOTHING WAS MEASURED"*, naming the word; every result empty **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** Same proof: `overlapAs` was left out; the word `deep` and its refusal were never asked. |
| **QY6** | `stackedOnly` true with `R-1` added | `slopedOrVertical` 1 and its warning **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** Same proof: `slopedOrVertical` 0 in both runs - no riser, and `stackedOnly` never true. |
| **QY7** | **Negative.** The keeper on sheets only (as version 4's proof), `stackedOnly` true | `tooClose` 0, `clashing` 0, `overlapsMm` empty; the sheets said as having no model geometry **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** Same proof: no sheets were handed in and `stackedOnly` was false; the sheets-only negative with `stackedOnly` true was not run. |
| **QY8** | `CHECK_SLEEVE_SIZE` on `S-1`, `annularClearance` 25 | `S-1` in `undersized` and `combined`; a COMBINED line naming both pipes; the 100 mm row ok, the 160 mm row *"UNDERSIZED by 10 mm"* **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** `check-sleeve-size` is DRAFT at v3 and its proof (2026-10-22, Heron Capture Test, Revit 2020) is older than the version: 47 sleeves read, 0 undersized, 44 with nothing through them - no sleeve with two services. Nothing answers the combined case. |
| **QY9** | **Negative.** `CHECK_SLEEVE_SIZE` on `S-2`, `annularClearance` 25 | Exactly version 2's row; `combined` empty; *"0 with more than one service through them"* **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** Same old proof; it ran before version 3 and its fingerprint no longer matches. The one-service sleeve under version 3 was not asked. |
| **QY10** | `PROPOSE_MEP_OPENINGS` on the insulated pipe and the insulated duct, `allowanceMm` 25 and then 50 | Pipe at 25: 250 x 250, *"+ 25 mm insulation"*. Duct at 50: 600 x 450, *"+ 50 mm insulation"*. Findings count 2 services with insulation **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** `propose-mep-openings` v3 is PROVEN (2026-11-26, Night Rig 1126, Revit 2020): positive 59 openings across 256 services, with the finding *0 of the services carry insulation in the model*; negative `hosts=Roofs`, nothing proposed. No insulated pipe or duct was in it, so the 25 mm and 50 mm additions were not seen. |
| **QY11** | **Negative.** `PROPOSE_MEP_OPENINGS` on the bare lined duct, `allowanceMm` 50 | 500 x 350, *"(no insulation)"*, 0 services with insulation - the lining not counted **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** In part only: the same positive read its 59 openings as *(no insulation)* and counted 0 services with insulation - but nothing records that any of those ducts was LINED, so the half of this negative that asks the lining not be counted never ran. |
| **QY12** | Run `CHECK_SLEEVE_SIZE` on a sleeve sized as QY10 proposed for the insulated pipe, `annularClearance` 25 | The jacket no longer makes it UNDERSIZED. Any gap that remains is nominal against outside diameter - write the figure into row 5b-2055 **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1453) - STILL OWED.** Needs QY10's sleeve and a `check-sleeve-size` run on version 3; neither has one. The figure for row 5b-2055 is unwritten. |
| **QY13** | **Added 2026-12-03, row [5b-2055](../fragment-issues/row-5b-2055.md), issue [#1452](https://github.com/Ajmalpshaik/Heron-AI/issues/1452) - `PROPOSE_MEP_OPENINGS` version 4.** A steel pipe `P-3` whose Properties show *Outside Diameter* larger than *Diameter* (DN100: 114.3 against 100), no insulation, crossing a wall, `allowanceMm` 25; then `CHECK_SLEEVE_SIZE` on a sleeve of the proposed size, `annularClearance` 25. Write both values from Properties here | The proposal is *Outside Diameter* + 2 x 25 (164 x 164 for DN100), its line saying *"round service at its outside diameter"*; the sleeve check reads *"ok"*, not UNDERSIZED. Version 3 proposed 150 x 150. **Also write here what `MEPCurve.Diameter` returned** - the row's question - read off version 3's line for the same pipe if version 3 is still to hand |
| **QY14** | **Negative.** `PROPOSE_MEP_OPENINGS` version 4 on the bare 400 x 250 duct and a 300 mm round duct, `allowanceMm` 50 | 500 x 350 and 400 x 400 *"(round service, squared off)"* - exactly version 3's sizes. A duct has no Outside Diameter, so version 4 must not change it |
| **QY15** | **Added 2026-12-04, row [5b-2162](../fragment-issues/row-5b-2162.md), issue [#1756](https://github.com/Ajmalpshaik/Heron-AI/issues/1756) - `CHECK_SLEEVE_SIZE` version 4 reads a service's size by built-in parameters.** Bind three Number project parameters to Pipes, named *Outside Diameter*, *Diameter* and *Width*, and run `CHECK_SLEEVE_SIZE` on `S-2`, `annularClearance` 25 | Exactly QY9's row - the pipe's own outside diameter read. Before 2026-12-04 the card asked by name and said *"carries TWO OR MORE parameters named 'Outside Diameter'"*, not checked **RUN 2026-12-04, Revit 2020, Night Rig 1126 (scratch copy) - PASS.** No sleeve family is in the model, so the 489 pipe fittings were read as the sleeves (a fitting carries *Nominal Diameter* and is not a service). Three project parameters named *Outside Diameter*, *Diameter* and *Width* were bound to Pipes (shared, instance; `add-project-parameter` makes Text, not Number - the name is what the test is about). Version 4's 1,111 rows were identical before and after; pipe 513840 reads 101.6 mm, its *Outside Diameter* (Diameter 100). Main's version 3 on the same model: 436 unreadable, *"carries TWO OR MORE parameters named 'Outside Diameter'"*. |
| **QY16** | **Only where a Revit in another language is installed.** QY9 on that Revit | The same row as QY9 in English - the size is never taken from the pipe's box. With no such Revit on the PC: NOT RUN, and say why **NOT RUN 2026-12-04:** no Revit in another language on this PC. |
| **QY17** | **Negative.** `CHECK_SLEEVE_SIZE` version 4 on a sleeve round the bare 400 x 250 duct and one round a 300 mm cable tray, `annularClearance` 25 | Each row reads the run's Width - 400 and 300 - exactly as version 3 read it by name; never the box's middle extent **RUN 2026-12-04, Revit 2020, in part.** Duct half: the 936 duct fittings as sleeves, each duct row reads the run's Width (a 450 x 200 duct reads 450 mm) and the first 100 rows are identical to main's version 3. Version 3 counted 2 more unreadable than version 4 - thought to be pipes now carrying the QY15 names, not checked row by row (the client prints 100 rows). This model has no duct taller than wide, so *never the box's middle extent* is not separated. Cable tray half **NOT RUN**: the 14 cable tray fittings carry no size name the check knows. |
