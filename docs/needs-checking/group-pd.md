# Needs checking — Group PD

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PD - row 106: is a clearance check slow on a real MEP model? One timed run before any fix is written (2026-11-21)

**Tracked as GitHub issue [#906](https://github.com/Ajmalpshaik/Heron-AI/issues/906) since 2026-11-21** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** row [106](../fragment-issues/section-5-rows-101-125.md), GitHub issue
[#935](https://github.com/Ajmalpshaik/Heron-AI/issues/935). `CHECK_MINIMUM_CLEARANCE`,
`CHECK_VERTICAL_CLEARANCE` and `FIND_NEAREST_ELEMENTS` measure every element against every target with two
nested loops and no spatial filter (`CHECK_INSULATION_CLEARANCE` is retired into the first). Row 106's
measurement of 2026-09-16 ran on *test projject*, where only 98 elements had geometry, and both runs took
about 1.5-2 s - process start-up, not the loop. `CHECK_MINIMUM_CLEARANCE`'s proof of 2026-11-02 on *P1102
MEP* checked only 45 pairs. So **nobody has timed it at a size where it could be slow**, and a fix sends
two PROVEN cards and one DRAFT back to DRAFT - the reason the row waits for this run. Since its version 3
the card also keeps one text key per pair measured, so memory grows with the pairs as well as time. Read
in a cloud container (no Revit), 2026-11-21; nothing here has run.

**The model is a scratch copy, never a working model** - *P1102 MEP*, Revit 2020 first. The cards only
read; nothing is kept. Write down the run's time as Heron's reply or its log gives it.

**Matched to the recorded proofs, 2026-12-03 (session R5, a cloud session with no Revit; issue #906).** Each item below was read against its card as `main` (e6d56b1) holds it, and is struck only where a recorded run did the item's own case - positive and negative - or where the item says it is answered another way. Nothing was run on a model; no card, no proof and no signature was changed. `check-minimum-clearance` is now version 5, PROVEN on a 45-pair run, not version 4. PD1 and PD2 stay owed on version 5.

| ID | Do this | Pass looks like |
|---|---|---|
| **PD1** | *`CHECK_MINIMUM_CLEARANCE` v4 (version 6 on main since 2026-12-03 - run the card as it stands), the whole model's ducts and pipes.* Every Duct and Pipe of *P1102 MEP* (`FILTER_ELEMENTS_BY_CATEGORY` with both categories) handed in as `elements` AND as `targets`, `defaultClearance=50`, `includeInsulation=false`, `ignoreConnected=true`, `maxRows=20`. Write down how many elements went in, `pairsChecked`, and the seconds the run took | The three numbers written down, and Revit still answering after it. `pairsChecked` is at most n x (n - 1) / 2 for n elements that have a box. **This answers row 106:** the owner reads the seconds and says whether it is slow enough to fix - then the fix (a spatial filter grown by the clearance, so pairs that do not touch yet are still found) is written for the three cards. Revit stopped answering, or the run timed out, is the row confirmed **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** `check-minimum-clearance` is now version 5 and PROVEN (the vertical-clearance merge, 2026-11-26), not version 4; its proof ran 10 duct fittings, `pairsChecked` 45 - the small run this item exists to go beyond. No timing of a whole model's ducts and pipes is on record (row 106's S42 note says the same). The card's *Why* paragraph says two PROVEN cards and one DRAFT; it is now two PROVEN cards. |
| **PD2** | *The same, negative - one duct.* `elements` = ONE duct of the same system, `targets` = every Duct and Pipe as in PD1 | `pairsChecked` equals the targets that have a box less the duct itself (each pair counted once), and the seconds near a small run's - so PD1's figure is the loop's cost and not start-up. A `pairsChecked` above that count is a FAIL: the count would not be measuring the pairs **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** As PD1: version 5, no run of one duct against every duct and pipe. |

**The fix is written, 2026-12-09 (session K17, a cloud session with no Revit) - NOT RUN IN REVIT.** Asked for by the
parent session rather than waiting on PD1's seconds: `CHECK_MINIMUM_CLEARANCE` version 7 and `FIND_NEAREST_ELEMENTS`
version 4, both DRAFT. Each box's corners are read once as numbers, not by calls into Revit for every pair; the
clearance card keeps each pair once by the order of the sources instead of a text key per pair, and passes a pair
whose real gap is wider than the widest clearance asked before reading its category. **Still every pair - not a
spatial index.** A model of version 6's pair loop and version 7's gave the same rows and counts on 3,000 random
cases; that is arithmetic, not Revit. PD1 and PD2 now time version 7 (run without `--release`, as the card is DRAFT);
PD3 and PD4 below are the two cards' re-proofs. Row 106 stays open in issue #935 until PD1 says the seconds are acceptable.

| ID | Do this | Pass looks like |
|---|---|---|
| **PD3** | *`CHECK_MINIMUM_CLEARANCE` v7 - the same answer as v6.* On *P1102 MEP*, the card's own proof arrangement of 2026-12-03 run again (its positive and negative), then PD1's whole-model run. If v6's answer on the same set is wanted, run it from `main` before this change on the same selection | Positive and negative as the 2026-12-03 proof read: the same pairs, gaps and `pairsChecked`. With v6's answer at hand, every `tooClose` key, gap and `pairsChecked` the same. Any difference is a FAIL of version 7 |
| **PD4** | *`FIND_NEAREST_ELEMENTS` v4 - the same answer as v3.* The card's proof arrangement of 2026-12-03 on *P1102 MEP*, positive and negative | `nearest`, `distancesMm` and `tied` as that proof read. Any difference is a FAIL of version 4 |

### Ready to run (2026-12-09)

Written 2026-12-09 (session J21, a cloud session with no Revit). **Nothing here has run.** Revit 2020, the scratch copy *P1102 MEP* (Revit 2020's `rme_advanced_sample_project.rvt`, in `%TEMP%\heron-work\prove-1102`), Ask to Keep off. The card only reads.

**PD1 - a job file.** [`tools/jobs/pd-clearance-timing-p1102-mep-revit2020-2026-12-09.yaml`](../../tools/jobs/pd-clearance-timing-p1102-mep-revit2020-2026-12-09.yaml). Since 2026-12-09 the card is version 7 and DRAFT, so it runs without `--release` (with it, batch-prove answers NOT PROVEN); the run is also version 7's proof draft.

```powershell
python tools/batch-prove.py tools/jobs/pd-clearance-timing-p1102-mep-revit2020-2026-12-09.yaml --dry-run
Measure-Command { python tools/batch-prove.py tools/jobs/pd-clearance-timing-p1102-mep-revit2020-2026-12-09.yaml --session <pid> --log $env:TEMP\heron-work\pd\pd1.log --verbose | Out-Default }
```

Write down: the elements handed in (the binding note's count), `pairsChecked`, and the seconds (the log's positive line less its setup line; `Measure-Command` is the whole batch). Pass: the three numbers, `pairsChecked` at most n x (n - 1) / 2, Revit still answering. A 180-second TIMEOUT or Revit stopping is row 106 confirmed - write it as that.

**PD2 - two terminal lines** (not in the job file: a second `validate` would replace PD1's run record, and PD2 is a count, not an empty case). Version 6's `against` takes the second set by ids, so PD2 is run the mirror way: every Duct and Pipe handed in, measured against ONE duct. Select one duct, read its id (Manage > IDs of Selection), then:

```powershell
python mcp/client/heron_bridge_client.py fragment filter-elements-by-category --set "categories=Ducts, Pipes"
python mcp/client/heron_bridge_client.py fragment check-minimum-clearance --expect-from filter-elements-by-category --set "against=<OWNER: the one duct's element id>" --set defaultClearance=50 --set rules= --set includeInsulation=false --set ignoreConnected=true --set maxRows=20
```

Pass: `pairsChecked` equals the elements with a box less the duct itself (each pair once), and the seconds near a small run's. A `pairsChecked` above that is a FAIL. If it equals the count *with* the duct, write that down as found - it is a question for the row, not a guess either way.
