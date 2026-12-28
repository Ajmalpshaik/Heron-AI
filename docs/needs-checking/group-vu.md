# Needs checking — Group VU

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VU - the whole offset, a dry run that is refused, line styles by the name you see, and a sheet that is not there, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2671](https://github.com/Ajmalpshaik/Heron-AI/issues/2671) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on Revit 2024 an offset was left with four open corners and bare legs ([row 5b-2990](../fragment-issues/row-5b-2990.md)); its
advice for the corners could not be followed ([row 5b-2991](../fragment-issues/row-5b-2991.md)); a dry run the tool refused read ROLLED BACK,
with how to keep it ([row 5b-2992](../fragment-issues/row-5b-2992.md)); *Thin Lines* was not found as a line style
([row 5b-2993](../fragment-issues/row-5b-2993.md)); Revit's own words for a duct too short for its new size said nothing of what to do
([row 5b-2994](../fragment-issues/row-5b-2994.md)); and a sheet number that is not in the model read ANSWERED
([row 5b-2995](../fragment-issues/row-5b-2995.md)). All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. The cards' own C# runs against a stand-in in
`tests/test_offset_is_whole.py`, `tests/test_line_style_names.py` and `tests/test_view_reads_stop_in_time.py`. The server's words are held by
`tests/test_outcome_line.py` and `tests/test_failure_analysis.py`, and the advice by `tests/test_advice_can_be_followed.py`. Each fails on the
code before. **Nothing here is a proof.**

**Where:** a scratch project and a scratch family alone, nothing saved. Straight runs of 6 to 10 m joined at both ends: a duct, an insulated pipe
with a slope, a riser, a cable tray, a conduit. A plan with detail lines. Two sheets, one empty. Every change through `revit_change`, one Undo
after each. The dry run and the *too short* words are the server's, so they need a server started from this code. Revit 2024 first, then 2020.

| ID | Do this | Pass looks like |
|---|---|---|
| | *The whole offset* - `OFFSET_MEP_SECTION` | |
| **VU1** | **An insulated rectangular duct,** a stretch raised 500 at 90 degrees. First as a dry run | Five pieces, 4 elbows, insulation on all five. Open ends as before the call |
| **VU2** | **A duct on its edge,** a stretch down 800 at 45 | 4 elbows, no twist |
| **VU3** | **A sloping insulated pipe,** 500 at 45 | 4 elbows. The stretch keeps its slope, and the answer says the two legs differ |
| **VU4** | **A pipe,** 600 at 30 | 4 elbows |
| **VU5** | **A riser,** `direction=east` | 4 elbows, moved to the east |
| **VU6** | **A cable tray and a conduit,** at 45 | Vertical bends on the tray, both joined at their far ends |
| **VU7** | *Must be refused:* **an offset too short for its elbows** | REFUSED with the shortest that works. That one then works, and 1 mm less does not |
| **VU8** | *Must be refused:* **a stretch past the end,** one that starts at 0, one too short, a direction that is no direction | REFUSED, the run as it was |
| **VU9** | **A tap in the stretch,** then one beside it | The first REFUSED, naming the tap and its place. The second works and the tap stays joined |
| **VU10** | **A lined duct,** a run with a tag, a pinned run | Lining on the legs. **Write down** what happens to the tag. The pinned one REFUSED |
| **VU11** | *Must be refused:* **a duct type with no elbow** in its routing preferences | REFUSED, saying so, the run whole |
| **VU12** | **`makeElbows=false`,** then `FIT_MEP_JOINTS` with `expect_from=offset-mep-section` | Heron runs the second call. 4 elbows |
| | *A dry run* - `dry_run=true` | |
| **VU13** | **VU7 as a dry run** | REFUSED, asked as a dry run, with the tool's reason. Not a word of how to keep it |
| **VU14** | **A dry run with nothing to change:** `SET_MEP_SIZE` with the size the duct has | ROLLED BACK, and that there was nothing to change |
| **VU15** | *Must not change:* **VU1 as a dry run** | ROLLED BACK as asked, and how to keep it |
| **VU16** | *Must not change:* **VU7 for real** | REFUSED in the words it had |
| | *Line styles by name* | |
| **VU17** | **`REMAP_LINE_STYLES`** from *thin lines* to *Wide Lines*, no brackets | The lines moved, the count right, none left behind |
| **VU18** | *Must be refused:* **a name that is no style** | REFUSED, every style named once, none cut in half |
| **VU19** | **`CREATE_LINE_STYLE`** with *thin lines* | REFUSED: Revit's own style is there already, and what to say to change it. No second one made |
| **VU20** | *Must be refused:* **two styles that differ by capitals alone,** if Revit lets you make them | REFUSED, both named |
| **VU21** | **In a family: `DRAW_FAMILY_DETAIL_LINES` and `DRAW_FAMILY_SYMBOLIC_LINES`** with a subcategory in other capitals | Drawn on it, named as Revit names it, no second one made |
| **VU22** | **`SET_FAMILY_FORM_SUBCATEGORY`** the same way | Set to it, no second one made |
| | *Too short for its new size* - `SET_MEP_SIZE`, `AUTO_SIZE_MEP` | |
| **VU23** | **A 200 mm drop between two elbows made much larger** | Not kept. Revit's words, then that the piece is too short and what to do |
| **VU24** | **The others without that piece** | Kept |
| | *A sheet that is not there* - `LIST_VIEWS_ON_SHEET` | |
| **VU25** | **A sheet number typed without its dash** | REFUSED, the real one first among the nearest |
| **VU26** | **A view name that is not in the model** | REFUSED |
| **VU27** | *Must not change:* **a sheet that is there and empty,** then a full one | ANSWERED |
| | *Revit 2020* | |
| **VU28** | VU1, VU3, VU6, VU7, VU17, VU21, VU23 and VU25 | As on 2024 |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch project and a scratch family. VU1 to VU9 and VU12 at eb1d18f58, each result kept and read back, and
Revit never said *opposite direction*. The rest at 24b128781, server and cards both. Revit 2020: NOT RUN.

| ID | Result |
|---|---|
| VU1 | **PASS.** Duct 400 x 200, insulation 25, from 3000 to 6000. Lengths 2875, 250, 2750, 250, 3425. 4 elbows, insulation on all, both old elbows still joined. The dry run said the same |
| VU2 | **PASS.** Duct 200 x 400. Lengths 2892, 916, 1184, 916, 3642 |
| VU3 | **PASS.** Pipe d50 rising 1 %. Legs 683 and 676, the slope told |
| VU4 | **PASS.** Lengths 2991, 1182, 904, 1182, 3924 |
| VU5 | **PASS.** Riser of 8 m, 500 at 90. Lengths 1967, 433, 2933, 433, 2967 |
| VU6 | **PASS,** both. Tray 300 x 100: 2775, 399, 1850, 399, 2215, inside and outside vertical bends. Conduit d27 the same way, all joined |
| VU7 | **PASS.** 30 at 90 degrees REFUSED: the shortest is 70. 70 works, 69 is REFUSED |
| VU8 | **PASS,** all four, the model unchanged |
| VU9 | **PASS,** both. A tap on either side of the stretch stays joined |
| VU12 | **PASS.** 4 elbows, 2 free ends |
| VU13 | **PASS.** REFUSED, asked as a dry run, the same call without `dry_run` would be refused too, with the reason |
| VU14 | **PASS.** Revit counted no change in it: there was nothing to change |
| VU15 | **PASS.** ROLLED BACK, with how to keep it |
| VU16 | **PASS.** The words as before |
| VU17 | **PASS as a dry run alone:** 166 moved of 166 found, none refused. Kept and read back: NOT RUN, the lines were the project's own. With lines in sketches: NOT RUN |
| VU18 | **PASS.** REFUSED, 30 names, each once. Five of them were cut, such as *Riser&gt;*; repaired after this run, and run again on Revit 2024 on 2026-12-28 at `c61ef387f`: it says *&lt;Stair/Ramp Sketch: Riser&gt;*, whole ([row 5b-2993](../fragment-issues/row-5b-2993.md)) |
| VU19 | **PASS.** REFUSED, *&lt;Thin Lines&gt;* is there already, no second one made |
| VU21 | **PASS for the symbolic lines:** *heron test* went on *Heron Test*, and there is one. Detail lines in a family: NOT RUN, the scratch family is a 3D one and the tool refuses it. In the project three detail lines went on *&lt;Thin Lines&gt;* asked for as *Thin Lines* |
| VU23 | **PASS.** A drop of 800 mm between two elbows to 1200 x 800: ROLLED BACK, with what Revit's words mean and what to do. The same with all three ducts together |
| VU24 | **PASS.** The two long ones kept |
| VU25 | **PASS.** *A10l* typed: A101 first of the nearest |
| VU26 | **PASS.** REFUSED |
| VU27 | **PASS for a full sheet,** ANSWERED. An empty one: NOT RUN |
| VU10, VU11, VU20, VU22, VU28 | NOT RUN |
