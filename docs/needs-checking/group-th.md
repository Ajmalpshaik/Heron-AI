# Needs checking — Group TH

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TH - CREATE_MEP_RUNS version 5 names the systems Revit removes as its joints merge them, and REPORT_CONNECTORS version 6 grades an electrical connector as one - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2033](https://github.com/Ajmalpshaik/Heron-AI/issues/2033) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `create-mep-runs`
PROVEN, version 7; `report-connectors` DRAFT, version 6. Where this page gives a card named here another
status or version, that was true when it was written. No check is struck by this: a card's proof is one
recorded run, and each row asks its own.

**Why:** [row 5b-2282](../fragment-issues/row-5b-2282.md) and [row 5b-2283](../fragment-issues/row-5b-2283.md).
On Revit 2024, in a scratch VAV test project (2026-12-13), two ducts joined onto a VAV unit came back
"2 deleted" with no name, and the unit's power connector was graded as an open duct spigot. Both cards'
C# moved, so both are DRAFT until this group runs (D-30). Compiled for Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-18). **Nothing here has been run in Revit.**

**Before anything else:** the Revit 2024 add-in on the owner's PC was deployed 2026-12-04 (0.5.0.0) and
still says Revit's deletions were made "on the chat's word" - fixed on main 2026-12-07 (row 5b-2186). Build
and deploy the current add-in to Revit 2024 first, or TH1 reads the old sentence.

**Where:** Revit 2024 (the owner's), then any other release. **A scratch project only, never a client job**,
under `%TEMP%\heron-work\ta`: a new project from the mechanical template, one VAV or fan coil unit family
with two duct connectors and one Power Balanced electrical connector (the Jersey KSQ VAV used on 2026-12-13
will do), placed once on Level 1 - no ducts, no circuits. `CREATE_MEP_RUNS` was a DRAFT MODIFY card when
this was written, with TH1 and TH2 to run by `try-once`. **It is PROVEN now, so `try-once` refuses it:**
run TH1 and TH2 through `revit_change` like any other change.

The cases are in each card's `tests/cases.yaml` (`create-mep-runs` version 5, `report-connectors`
`positive_electrical_circuit` and `negative_electrical_circuit`).

| ID | Do this | Pass looks like |
|---|---|---|
| **TH1** | **The joints, KEPT.** `revit_change` CREATE_MEP_RUNS with two runs, each starting exactly on one of the unit's duct connectors at its size, `joinEnds` true. Then `heron_run_record` on the run | `joined` 2. Every id the record lists as deleted is named in `systemsRemoved` (category, name, id) and `summary` says Revit removed them as the joints merged them, not anything drawn. The add-in's line says the count is Revit's own. A deleted id `systemsRemoved` does not name, or one it names that is still in the model, FAILS - record which; that also tells whether row 5b-2282's likely cause is right |
| **TH2** | **The negative, rolled back.** The same two runs with `joinEnds` left out | `joined` 0, `systemsRemoved` empty, no "Revit removed" sentence; the record's deleted count 0 |
| **TH3** | **Off a circuit.** REPORT_CONNECTORS on the unit alone, before any circuit | `findings` has *"connector <n> [electrical, PowerBalanced]: not on a circuit"* with no size and no "NOTHING PLUGGED IN" for it; `electricalOffCircuit` 1; `unconnectedSpigots` counts only open duct spigots (0 after TH1 is kept, 2 before) |
| **TH4** | **On a circuit, and the negative.** Create Power Circuit on the unit by hand (Systems > Power), then REPORT_CONNECTORS again | Its fact line reads *"on circuit "<name>" (id ...), no physical joint"*; no grading line for it; `electricalOffCircuit` 0. The duct connectors grade word for word as version 5 did |

**Promotion waits on TH1 to TH4.** The owner signs both cards (D-30); nobody else may.

### Run 2026-12-20, Revit 2024 session 5652, Flow Bar load test (create-mep-runs v5)

- **Signed and promoted** by Ajmal PS ("Prove the duct tool"): a d250 Supply Air run, `joinEnds` true, first
  point on the Supply flow bar's top inlet (942892) - `joined` 1, gap 0.1 mm, `systemsRemoved` empty; tracked
  1 / 2 / 3 segments for 2 / 3 / 4 points (D-53). All rolled back.
- **TH2 met**, rolled back: the same run with `joinEnds` left out - `joined` 0, `systemsRemoved` empty, no
  "Revit removed" sentence.
- **Still owed:** TH1's exact case (two runs onto a unit with two duct connectors, KEPT, with the run record's
  deleted count) - the 5b-2282 "2 deleted" question is not answered by a single air terminal; TH3/TH4
  (REPORT_CONNECTORS); Revit 2020 for version 5.

### Run 2026-12-20 (evening), Revit 2024, the owner's real job model - NOT a proof; evidence for the owner to read (S6)

**What this is.** Ajmal PS ran CREATE_MEP_RUNS on his real job model *QPDC-MCC-HVAC-M3D_R00_ajmal.al* (Revit 2024 build
24.3.60.12, add-in 0.5.0.0 file 5d9ab12a362000b5), KEPT, and asked on the same day for the card to be proved. Recorded
here from Heron's own run record on his PC (`heron_run_record`, run `wf-20261220-150137-0226-1e42`, 2026-12-20 15:01:38 UTC
= 18:01 local) and the add-in log of that day. Job data stays local: only the model name and the counts are written here.
Both this run and the FIT_MEP_JOINTS run (Group TI) predate D-248, when *save before unproven tools* was still on.

| Item | His words | What the run record says |
|---|---|---|
| Pipes drawn | 34 pipes for 21 runs | **Same.** `runsDrawn` 21, `segments` 34, `sized` 34 of 34, `lengthMm` 28716.02, `problems` 0, `warnings` 0 |
| Sizes | d25 to d50 | The record names d25, d32, d40 and d50 as drawn (d15 and d100 in it are neighbours already in the model). Heron cut each per-run list short in the record, so the size of every run cannot be read back from it - only that all 34 matched what was asked |
| Kept | kept | **Same.** Record kind `kept`; type *FF - Steel Sch40 Threaded-Grooved*, system *FIRE_Wet Fire Sprinkler Pipe System_WFP*; 173 elements counted by the add-in (170 added, 3 modified, 0 deleted); `systemsRemoved` empty |
| `joinEnds` | not mentioned | The run was made with `joinEnds` true and **`joined` was 0**: 42 run ends left open; the ones that landed on a head or a pipe were refused as a size change ("d15 and this is d25", "d100 and this is d50") - a size change is a fitting, not a joint. Nothing was wrongly joined |

**The code that ran was version 6, not the card's version 7.** The run's answer carries `flexEnds` (version 6) and does
not carry `transitions` (version 7, [commit a23ef7ad4](https://github.com/Ajmalpshaik/Heron-AI/commit/a23ef7ad4), merged
the same day), so the add-in was running the version 6 fragment. **A proof of version 6 does not cover version 7** - D-30's
staleness rule reads a proof whose fingerprint (impl/ plus the contract) differs from the card as STALE.

**Why the card stays DRAFT in this change.** (1) The run is a kept production run, not a `heron_bridge_client.py validate`
record: there is no tracked set (D-53) and no negative case, which D-30 says a proof is not a proof without. (2) It was
version 6 code. (3) The owner's own signature is one step, `python brain/heron_validate.py accept create-mep-runs --by
"Ajmal PS"`, after a validate run exists to accept - and `accept` stamps the fingerprint of the code on disk, so it
must follow a run of that same code. Stamping it from this run would record a version 7 proof for code that was never run.

**Owed, LOCAL, Revit 2024 (the owner's word is on record: "make it proven"):** deploy the current add-in and brain so
Revit runs version 7; `heron_bridge_client.py validate create-mep-runs` (its write and tracking options are in that file's header; the inputs are in the card's `tests/cases.yaml`) on any model (it rolls back);
`python brain/heron_validate.py draft create-mep-runs --from <that record>`; `accept ... --by "Ajmal PS"`. TH1, TH3 and
TH4 above are still open for the card's own changes; the real-model run above did not meet TH1 (no unit with duct
connectors was involved).

### Run 2026-12-21 - validate, Revit 2024 build 24.3.60.12, session 49052, add-in 0.5.0.0 (file b2caea9084635fc8), cards from main `dbff9e337`, scratch project `%TEMP%\heron-work\tests-1220\Scratch Project.rvt` (Systems-Default_Metric), never saved. Every test leg rolled back; setup kept in the scratch only.

`validate create-mep-runs --write` with Supply Air / "Radius Elbows / Taps" / Level 1, tracking `runs` against `segments`: 1, 2 and 3 legs of 300x300 -> segments 1, 2, 3. Positive ok. Draft made with `heron_validate.py draft` (gap: no second route). **Waits for the owner's `accept ... --by "Ajmal PS"`.** TH1, TH3, TH4 and Revit 2020 still open.
