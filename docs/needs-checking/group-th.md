# Needs checking — Group TH

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TH - CREATE_MEP_RUNS version 5 names the systems Revit removes as its joints merge them, and REPORT_CONNECTORS version 6 grades an electrical connector as one - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2033](https://github.com/Ajmalpshaik/Heron-AI/issues/2033) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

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
will do), placed once on Level 1 - no ducts, no circuits. `CREATE_MEP_RUNS` is a DRAFT MODIFY card, so
TH1 and TH2 run with `try-once`, saved and released first.

The cases are in each card's `tests/cases.yaml` (`create-mep-runs` version 5, `report-connectors`
`positive_electrical_circuit` and `negative_electrical_circuit`).

| ID | Do this | Pass looks like |
|---|---|---|
| **TH1** | **The joints, KEPT.** `try-once` CREATE_MEP_RUNS with two runs, each starting exactly on one of the unit's duct connectors at its size, `joinEnds` true. Then `heron_run_record` on the run | `joined` 2. Every id the record lists as deleted is named in `systemsRemoved` (category, name, id) and `summary` says Revit removed them as the joints merged them, not anything drawn. The add-in's line says the count is Revit's own. A deleted id `systemsRemoved` does not name, or one it names that is still in the model, FAILS - record which; that also tells whether row 5b-2282's likely cause is right |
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
