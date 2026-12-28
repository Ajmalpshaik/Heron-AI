# Needs checking — Group VS

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VS - tees and crosses on a main that is there, falls, circuits, and names as Properties shows them, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2654](https://github.com/Ajmalpshaik/Heron-AI/issues/2654) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** an electrical, a drainage and a sprinkler job on Revit 2024 stopped or got a wrong answer at these: no tee where a pipe type has no takeoff
([row 5b-2950](../fragment-issues/row-5b-2950.md), [row 5b-2951](../fragment-issues/row-5b-2951.md)), two branches from opposite sides joined over the main ([row 5b-2959](../fragment-issues/row-5b-2959.md)), no branch and no split for a cable tray or a conduit ([row 5b-2960](../fragment-issues/row-5b-2960.md)), a gap named metres away
([row 5b-2961](../fragment-issues/row-5b-2961.md)), a reference refused by the name Properties shows ([row 5b-2952](../fragment-issues/row-5b-2952.md)), a right value called snapped ([row 5b-2957](../fragment-issues/row-5b-2957.md)), a circuit *numbered unnamed* ([row 5b-2953](../fragment-issues/row-5b-2953.md)), a right slope called too
flat ([row 5b-2954](../fragment-issues/row-5b-2954.md)), 0.01 read as 1 in 0.01 ([row 5b-2955](../fragment-issues/row-5b-2955.md)), level arms on a drain not said ([row 5b-2956](../fragment-issues/row-5b-2956.md)), the next step given the heads and not the pipes ([row 5b-2958](../fragment-issues/row-5b-2958.md)), one *Middle Elevation* counted as two ([row 5b-2962](../fragment-issues/row-5b-2962.md)), and a
table turned down whole that read as nothing changed ([row 5b-2963](../fragment-issues/row-5b-2963.md)). The run itself found one copy of a group cut and the others not ([row 5b-2964](../fragment-issues/row-5b-2964.md)). Repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027, and the cards run whole against a stand-in in
`tests/test_tees_falls_and_circuits.py`, `tests/test_names_and_numbers_held.py` and `tests/test_one_name_one_parameter.py`. All three fail on the code before. **Nothing here is a proof.** Whether Revit
builds the tee on two ends that were cut a moment ago, keeps the slope and the insulation on both pieces, and moves a cable tray's far fitting to the copy is
what only Revit can say.

**Where:** a scratch copy of a sample project, one Undo after each, nothing saved. Revit 2024 first, then 2020, then 2027. `toleranceMm=5` for `FIT_MEP_JOINTS`.
*Drain type* below is a pipe type with a tee and **no** takeoff in its Junctions rules, such as *PVC - DWV* in the MEP sample.

| ID | Do this | Pass looks like |
|---|---|---|
| | *A tee on a main that is there* - `FIT_MEP_JOINTS` | |
| **VS1** | **Three branches on one main.** A drain type main that falls 1 in 100, three pipes that end on its middle line, all four handed in | 3 tees, no tap. `findings` say why not a tap, and name the main's four pieces with their lengths. All on one line, the same fall: `MEASURE_MEP_SLOPE` with 1 lists none |
| **VS2** | **Split first.** The same main cut by `SPLIT_MEP_RUN` at the three points, then all of it handed in | 3 tees, no elbow, and `findings` say two runs were joined straight to each other |
| **VS3** | *Must not change:* **a type with a takeoff,** the same branches | 3 taps, the main one piece |
| **VS4** | **What the main carried.** The first check with the main insulated, tagged and with a Comments text | The main's insulation, type and thickness, on every piece **and on every tee**, or the one without it is named with the reason. A reducer on a bare branch is named as bare. Comments on every piece. The tag is said |
| **VS5** | *Must be refused:* **too near a fitting.** A branch that ends 40 mm from the fitting at the main's end | Nothing kept. Revit's words, the Junctions rules, and the straight length on each side |
| **VS6** | *Must be refused:* **not on the middle line.** A branch that passes 30 mm under it | Nothing kept. The answer says 30 mm |
| | *Opposite branches* - `FIT_MEP_JOINTS`, after `CREATE_MEP_RUNS` or `CONNECT_AIR_TERMINALS` | |
| **VS7** | **Two ducts on one point.** A 500x300 main and two 200x200 branches from both sides that end at one point of its middle line, type *Mitered Elbows / Taps* | 2 taps, no union, the main one piece |
| **VS8** | **Two rows of sprinklers.** `CONNECT_AIR_TERMINALS` for eight heads either side of a DN50 main, then `FIT_MEP_JOINTS` at once with nothing picked between. The type has a tee, a cross and no takeoff | The second call gets the pipes, not the heads. 8 elbows and 4 crosses, no union |
| **VS9** | **One row only,** the same way | 4 elbows and 4 tees |
| **VS10** | *Must be refused:* **no cross in the type.** The two rows on a type with a tee and no cross | Nothing kept, and the missing rule is named. Never a union over the main |
| | *Cable tray and conduit* - `FIT_MEP_JOINTS`, `SPLIT_MEP_RUN` | |
| **VS11** | **A cable tray.** A 300x100 main, its far end on an elbow, and a branch that ends on its middle line | 1 tee, the main in two pieces, the far one still joined to the elbow. `findings` say Revit has no tap for a cable tray |
| **VS12** | **A conduit** the same way | As the tray |
| **VS13** | *Must be refused:* **a type without fittings,** the tray again | Nothing kept, and the answer says so |
| **VS14** | **Split both** at 2000 mm. Then, *must be refused*, a cable tray and a pipe in a group that is placed twice | 2000 and 4000 mm on one line, the fitting at the far end still joined. In the group: refused, the run and the group named, *Edit Group* or *Ungroup*, and both copies of the group hold what they held |
| **VS15** | **Split a pipe** of 5000 mm at 2000 | One finding: which id is the start and which the far end, 2000 and 3000 mm, no coupling between them |
| **VS16** | **Gaps.** The three trays joined above; then two loose pipe ends 200 mm apart; then two 6 m apart | Named only for the 200 mm |
| | *Names as Properties shows them* - `WRITE_ELEMENT_PARAMETERS` | |
| **VS17** | **A new panel.** *Distribution System*, *120/208 Wye*. Then a circuit on that panel | Written, and the answer says which distribution system was taken. The circuit takes the panel |
| **VS18** | *Must be refused:* **a name that is not there,** *120/280 Wye* | Refused, and *120/208 Wye* is named as near it |
| **VS19** | **A phase.** *Phase Demolished* of two walls to a phase of the model, then to *None* | Demolished in that phase, then not demolished. Then with no value at all: refused, *type None*, and still what it was |
| **VS20** | *Must be refused:* **a bare name that two types share,** where the parameter may hold either | Refused, both named as *Family: Type* with their ids |
| **VS21** | **One of each other kind:** a scope box, a view template and a phase filter on a view, a pipe segment on a pipe, a rebar cover on a floor | Each read back. **Write down** any that Revit does not take |
| **VS22** | **The same panel** through `SET_PARAMETER_VALUES_BY_ID` | As the first one |
| | *Snapped* - `WRITE_ELEMENT_PARAMETERS` | |
| **VS23** | **A flow.** *150 L/s* on a supply diffuser | `written` 1 and `snapped` empty |
| **VS24** | **A length shown rounded.** 12.4 where the project shows whole millimetres | `snapped` empty, and Revit holds 12.4 |
| **VS25** | **A size that is not in the list,** a duct width of 412.4 | `snapped` empty, and Revit holds 412.4. *Where a release moves it instead:* in `snapped`, with the size Revit holds |
| | *A circuit's number* - `CREATE_MEP_SYSTEM` | |
| **VS26** | **A power circuit,** with a panel, then without | The number Properties shows, or the answer says that Revit gives it when the job is kept. Never *unnamed* |
| **VS27** | *Must not change:* **a duct system** from two diffusers and a unit | Made and named as before |
| | *Falls* - `MEASURE_MEP_SLOPE`, `SET_MEP_SLOPE` | |
| **VS28** | **A main at 1 in 100,** minimum 1 | None below. `findings` give the slope and the end it falls to |
| **VS29** | **No minimum,** with a riser in the set | Every run in `measured`, none judged, the riser left out by name |
| **VS30** | *Must be named:* **the same main,** minimum 2 | In `belowMinimum` |
| **VS31** | **The fall in words:** `slope` *1%*, then *1:100*, then *100*, with `slopeRatio` left out | The same fall three times |
| **VS32** | *Must be refused:* **0.01** as `slopeRatio`; then `slopeRatio` 50 with `slope` *1%* | Refused, *type 100*. Then refused: the two differ. Nothing moves |
| | *Level arms* - `CONNECT_AIR_TERMINALS` | |
| **VS33** | **Floor drains** to a sanitary main that falls. Then sprinklers to a pipe main | `findings` say the arms are level and to slope them before the fittings. For the sprinklers no such line |
| **VS34** | **Revit 2020:** VS1, VS7, VS11, VS17, VS25 and VS35 again | As above on Revit 2020 |
| | *One name is one parameter* - `WRITE_ELEMENT_PARAMETERS`, then the same through `SET_PARAMETER_VALUES_BY_ID` | |
| **VS35** | **Two ducts, a pipe, a cable tray and a conduit:** *Middle Elevation* 3100 | All written, and Properties shows 3100. None in `ambiguous` |
| **VS36** | **A structural column,** *Base Offset* 150. **An air terminal,** *Flow* 150 L/s | Written on the one Properties shows |
| **VS37** | *Must be refused:* **a sprinkler or a duct accessory that shows *Pressure Drop* twice** | Nothing written, REFUSED, and each of the two named the way that reaches it. Typed that way, the right one is written |
| **VS38** | **A sheet,** *Sheet Number*, by its id and then by key | The sheet's own number is written, as before |
| | *A table turned down, and one sent twice* - `SET_PARAMETER_VALUES_BY_ID` | |
| **VS39** | *Must be refused:* **a CSV with an id this model does not have;** the same id on two lines; a read-only column; a name nothing has | REFUSED each time, with how many and the first few. Nothing written, `stale` has every one |
| **VS40** | **A right CSV, then the same file again;** then with one cell changed | Written, every cell. Then `written` 0 and *already held what was asked*, NOTHING CHANGED. Then 1 written and the rest already so |
| **VS41** | *Must be refused:* **three walls,** *Area* 10, then a name no wall has - `WRITE_ELEMENT_PARAMETERS` | REFUSED, with the reason. A tick box that is ticked already still reads NOTHING CHANGED |
| | *A main in a group* - `FIT_MEP_JOINTS` | |
| **VS42** | *Must be refused:* **a tee into a main in a group** that is placed twice. A drain type, a branch that ends on its middle line; then a cable tray | Nothing kept. The main and the group named, *Edit Group* or *Ungroup*. Both copies hold what they held |
| **VS43** | *Must not change:* **a tap into a main in a group,** a type with a takeoff; then an elbow on the open end of a run in a group | Whatever Revit does with each. **Write down** what the other copy of the group shows |

### Run on Revit 2024, 2026-12-28

On a scratch model, at head 339ea2a69. Four things were repaired after this run; the checks that saw them wrong are owed again on the head after it.

| Check | Result | What was seen |
|---|---|---|
| VS1 | PASS | 3 tees; pieces of 1935, 2369.9, 2369.9 and 1935 mm; 1 % kept |
| VS2 | PASS | A tee where two runs met straight |
| VS3 | NOT RUN | |
| VS4 | PARTLY | Insulation and Comments on all four pipes. The new tees and the reducers beside them were bare on a main insulated 25 mm. Repaired after |
| VS5 | PASS | 40.3 mm: refused, with both lengths. 141 mm from the corner fits, with 16 mm left |
| VS6 | FAIL | Refused, but with *the nearest open ends are 3000.1 mm apart* and not the 30 mm. Repaired after |
| VS7 | PASS | 2 taps, no union, the main one piece |
| VS8 | PASS | 8 elbows and 4 crosses, nothing selected between the two steps |
| VS9 | PASS | 4 elbows and 4 tees |
| VS10 | PASS | The missing cross rule named, nothing kept |
| VS11 | PASS | |
| VS12 | PASS | A tee, the main in 2 pieces |
| VS13 | NOT RUN | |
| VS14 | PARTLY | The split passed. In a group: not run |
| VS15 | FAIL | The split is right. The words were not: the 3000 mm part was said to be at the start too. Repaired after |
| VS16 | NOT RUN | |
| VS17 | PASS | |
| VS18 | PASS | |
| VS19 | PASS | Both ways. With no value at all: added after this run |
| VS20 | NOT RUN | |
| VS21 | NOT RUN | |
| VS22 | NOT RUN | |
| VS23 | PASS | |
| VS24 | NOT RUN | |
| VS25 | NOT RUN | A width of 412.4 was held by Revit as it was typed, so no size was moved |
| VS26 | PASS | Number 1 with a panel; without one, *Revit gives the number when the job is kept* |
| VS27 | NOT RUN | |
| VS28 | PASS | |
| VS29 | PASS | |
| VS30 | PASS | |
| VS31 | PASS | |
| VS32 | PASS | |
| VS33 | NOT RUN | |
| VS34 | NOT RUN | |
| VS35 to VS41 | NOT RUN | Found in this run and repaired after it |

### Run again on Revit 2024, 2026-12-28

At head 11e5e74f0. What was wrong in the run above was run again, with the checks not run then. VS14 was repaired after this run (row 5b-2964) and is owed again, with VS42 and VS43.

| Check | Result | What was seen |
|---|---|---|
| VS3 | PASS | 3 taps, the main one piece |
| VS4 | PASS | A main insulated 25 mm: the 3 tees and the 3 new pieces carry it. The reducer on the bare side is named, *add it there* |
| VS6 | PASS | An end 30 mm above the main: refused, and the answer says 30 mm |
| VS13 | PASS | Nothing kept, *is a type without fittings, so Revit makes none* |
| VS14 | FAIL | In a group placed twice the cable tray was split and kept, and a pipe too. One copy held 2000 and 2000 mm, the other 2000 and 6000 mm, and the new piece was outside the group. Repaired after |
| VS15 | PASS | The words are right |
| VS16 | PASS | Only the 200 mm is named |
| VS19 | PASS | A phase with no value: refused, and kept as it was |
| VS20 | NOT RUN | |
| VS21 | NOT RUN | |
| VS22 | NOT RUN | |
| VS24 | PASS | Revit holds 12.4, `snapped` empty |
| VS25 | PASS | Revit 2024 takes 412.4 for a duct width that is not in the list and does not move it. `snapped` empty, Properties shows 412. A size that Revit moves was not seen |
| VS27 | NOT RUN | |
| VS33 | NOT RUN | |
| VS34 | NOT RUN | |
| VS35 | PASS | Through both tools: 2 ducts, a pipe, a cable tray and a conduit |
| VS36 | PARTLY | The column passed. The air terminal was not run |
| VS37 | PASS | Refused. Typed the way it names, written |
| VS38 | NOT RUN | |
| VS39 | PASS | All four |
| VS40 | PASS | All three |
| VS41 | PASS | All three |
| VS42 | NOT RUN | Added after this run |
| VS43 | NOT RUN | Added after this run |

### The groups again on Revit 2024, 2026-12-28

At head 30be405a4, on groups that are each placed twice.

| Check | Result | What was seen |
|---|---|---|
| VS14 | PASS | A cable tray and a pipe in a group: refused, the run and the group named, *Edit Group* or *Ungroup*. A free pipe in the same call was split at 2000 mm. Both copies of each group as they were |
| VS42 | PASS | A pipe main and a cable tray main in a group, the branch from outside: nothing kept, the main and the group named |
| VS43 | PARTLY | An elbow between a pipe in a group and a free pipe: made, joined to both, the group kept. The free pipe was trimmed by 33 mm. The grouped one still read 6000 mm right after, not trimmed. Whether the two copies of the group differ was not looked at. The tap was not run |
