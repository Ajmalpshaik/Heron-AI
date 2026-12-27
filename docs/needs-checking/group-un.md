# Needs checking — Group UN

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UN - the heat map, and a tool told to use what an earlier one found, 2026-12-27 - PARTLY RUN on Revit 2024

**Tracked as GitHub issue [#2406](https://github.com/Ajmalpshaik/Heron-AI/issues/2406) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the heat map was rewritten so that somebody can run it ([row 5b-2463](../fragment-issues/row-5b-2463.md)), and a
call whose named source, or whose typed value, this tool cannot read is refused before it is sent
([row 5b-2464](../fragment-issues/row-5b-2464.md), [row 5b-2465](../fragment-issues/row-5b-2465.md)). Written with no Revit;
the code compiles on Revit 2020 to 2027. **Nothing here is a proof.**

**Run on Revit 2024, 2026-12-27, commit d4fbf1138** (a new scratch project, and a copy of Revit's own HVAC sample):

- **UN1, UN2: FAIL on d4fbf1138.** *Revit refused every face of every element, so nothing was painted.* What Revit does, measured the same day:
  **(A)** a face read before the result is registered is dead after it; **(B)** a face read with `Options.View` set to the view
  being painted dies at the first one painted, and with the detail level and no view it lives; **(C)** by its reference a wall's
  face goes in (10 of 10) and a duct's never (0 of 24); **(D)** by the face itself a duct's goes in: with A, B and D 31 ducts were
  coloured in 1.6 seconds, at the right place, with Revit's legend; **(E)** the colour then lies in the duct's own surface and shows
  in stripes, and a transform that stretches is refused; **(F)** what is registered stays after a roll back. The card was changed
  to all six.
- **UN4: the misspelt name refused**, *Length* among the nearest and nothing changed. The rest not run.
- **UN8: PASS** for the six after a find; with no `expect_from`, CHECK_CEILING_COORDINATION on a selection. The other five on a
  bare selection not run.
- **UN9: CHECK_SLEEVE_SIZE refused** with nothing sent. The way round it, and Revit 2020, not run.
- **UN10: the heat map after READ_ELEMENT_PARAMETERS refused** with nothing sent. The rest not run.
- **UN11: PASS** for the view's name typed and for the mistyped name. `elements=selected` not run.

**Run again the same day on commit ebf9e3c8f**, the version that paints 5 mm clear:

- **UN1: PASS.** Four rectangular ducts and a round one, 3D at Medium, Hidden Line: whole colour, no stripes, the legend drawn, 0.7
  to 2.1 seconds. Fine, and Undo, not run.
- **UN2: PASS in 3D** for a wall, a floor, furniture, a room, a space, and 180 duct fittings by an elevation (157 named as may
  flicker). A pipe at Medium was left out as a line. **In a section: FAIL** - three walls it does not show were counted as painted and
  only the legend changed. In a plan a wall that is cut shows no colour and was counted. Coarse not run.
- **UN3: PASS.** Velocity on 77 of 191 ducts, the 114 without a flow left out; weight on five; with a parameter as well, refused.
  A project in inches: *Length (ft): 0.061156 to 28.987327 on 191*.
- **UN4: PASS** for the misspelt name (*Length* first), the Yes/No, and Comments with 12.5, words and nothing. All the same and below
  zero not run.
- **UN5: PASS** for a second map, replace, clear, and clear again refused.
- **UN6: FAIL.** The colours stayed after the dry run, the reply was *OUTCOME UNKNOWN ... the rollback did not hold*, and a dry run of
  `earlierMap=clear` LOST the map.
- **UN7 not run.** Seen beside these: the legend read *Length (mm) (No units)*.

**Run a third time the same day on commit e6dc55d10**, a metric scratch project:

- **UN1, UN5: PASS.** The legend reads *Length (mm)* and nothing after it; clear found that map and took it away; a second clear, and
  a clear with a parameter, refused. **But RED was the lowest value and blue the highest**, Revit's own default colours.
- **UN2, in a section and a plan: PASS.** Three walls the section does not show: refused, *it is not shown in this view*; with one it
  shows, painted 1 and three left out. In the plan `findings` says that a cut element may show no colour. In 3D a room outside the
  section box is left out, and with none inside it the call is refused.
- **UN6: PASS.** Both dry runs refused before anything was sent, and the map was still there.
- **NOT RUN: a refusal after Revit was asked to paint.** No way was found to cause one, so that it takes out its own paint is read
  from the code only.

**Run a fourth time the same day on commit 56ac8f86e**, the same project, with blue set as the lowest colour and red as the highest:

- **UN1: PASS.** Five ducts by Length: the 3000 one blue, then cyan-green, green, yellow-green, and the 9000 one red. The legend bar is
  blue at the bottom and red at the top, and `legend` says which is which.
- **UN5: PASS.** Clear took the map away, and painting again after it works. With a name of its own typed, that name is on the legend.
- **The older display style was not used again:** each of the two runs made one new style. **What the new ones are called was NOT READ** -
  no tool reads it - so the *- Heron* ending is known from the code only.

**Where:** a new scratch model only, never a real job model. Revit 2024 first; UN9 needs Revit 2020. The app started again
on this code first: the refusals are the chat's server, not the add-in.

| ID | Do this | Pass looks like |
|---|---|---|
| | *SHOW_ANALYSIS_HEATMAP, version 3* | |
| **UN1** | **One duct, then six of different lengths.** In a 3D view at Fine: FILTER_ELEMENTS_BY_ID, then SHOW_ANALYSIS_HEATMAP with `view=`, `parameterName=Length`, `expect_from="filter-elements-by-id"`. Round and rectangular, close and from far | Whole colour, no stripes, where the duct stands, and Revit's own legend reads *Length (mm)*. `legend` gives the shortest and the longest as Properties shows them. The longest is RED and the shortest blue, also in the scratch project that still holds the older style of that name. One Undo: write down whether the colours go. |
| **UN2** | **The other kinds.** A curved duct, a pipe, a fitting, a floor, a room and a space together, `parameterName=` one each of them has; then each alone with its own (Area on the space). Then the same in a plan, in a section, and at Coarse; then three walls the section does not show, alone and with one it shows | Each is painted or is named with a reason. The bend may flicker, and `findings` counts it. At Coarse ducts and pipes are refused with *set Fine*. A space with no walls round it is named. The three walls are refused, *not shown in this view*; beside one that is shown they are left out. In the plan and the section `findings` says a cut element may show no colour. |
| **UN3** | **After a tool that measured.** MEASURE_MEP_VELOCITY on ducts, then the heat map with `view=` alone and `expect_from="measure-mep-velocity"`. The same after REPORT_DUCT_WEIGHT | The legend reads *Velocity (m/s)*, then *Weight (kg)*, with the ends that tool gave. **Must refuse:** the same with `parameterName=Length` as well, naming both. |
| **UN4** | **Values.** All the same length; an offset below zero; Comments holding `12.5` on one, words on one, nothing on one; a Yes/No parameter; `parameterName=Lenght` | One colour, and it says so; the scale starts at the negative number; one is painted and two are named with why. **Must refuse:** the Yes/No, and *Lenght* with *Length* among the nearest - and the project has no new Analysis Display Style. |
| **UN5** | **A second map, and taking one away.** A second parameter over the first; the same with `earlierMap=replace`; then `earlierMap=clear`; then `clear` again | The first run says the earlier one is still there. After `replace` only the second shows. After `clear` no colour and no legend, and the view's Analysis Display Style is back to none. The last is refused: nothing to clear. |
| ~~**UN6**~~ | **A dry run,** in a view with no map; then `earlierMap=clear` with `dry_run=true` on a view that has one | **Must refuse** both before anything is sent, saying that Revit keeps a heat map outside its undo. No colour, and the map is still there. |
| **UN7** | **A view template that holds Analysis Display Style** | It says the values are stored and the view does not show them, and why. No colours, and it does not say that they are there. |
| | *What an earlier tool left* | |
| **UN8** | **What was found, not what is selected.** Select something else, then FILTER_ELEMENTS_BY_ID on two of the kind, then each with `expect_from="filter-elements-by-id"`: AUDIT_MEP_OPENINGS (openings), CHECK_VALVE_ACCESSIBILITY (valves), CHECK_EQUIPMENT_CLEARANCE (equipment), CHECK_CEILING_COORDINATION (devices), CHECK_FIXTURE_CONNECTIVITY (fixtures), SELECT_GROUP_MEMBERS (a group). Then each on a selection, with no `expect_from` | *inputs:* names two **from filter-elements-by-id**, and the answer is about those two. On the selection alone each works as it did. |
| **UN9** | **Sleeves, and Revit 2020.** The same with CHECK_SLEEVE_SIZE. Then UN1 and UN3 on Revit 2020 | **Must refuse** the first, with nothing sent, and say SET_SELECTION; done as it says, it checks the two sleeves. On Revit 2020 the unit in the legend is right. |
| **UN10** | **Nothing that fits.** With a duct selected: LIST_WORKSETS, then READ_ELEMENT_PARAMETERS with `expect_from="list-worksets"`. Then READ_ELEMENT_PARAMETERS on a find, and the heat map with `expect_from="read-element-parameters"` and `parameterName=Length`. Then a chain that works: a find, READ_ELEMENT_PARAMETERS, GROUP_AND_COUNT, each naming the one before | **Must refuse** the first two before Revit is asked; the second says that text cannot stand for numbers. The chain of three answers. |
| | *What was typed* | |
| ~~**UN11**~~ | **DUPLICATE_VIEWS** with `elements=` a view's name; then `elements=selected` with a view selected, as a dry run; then a dry run with `veiw=L2` typed | **Must refuse** the first and the last with nothing sent, saying how. The second is tried on the selected view. |

### Run on Revit 2024, 2026-12-28, main `da5dcaaa2`

Nothing is signed or promoted.

| ID | Result | Left |
|---|---|---|
| UN6 | **PASS**: a dry run of `earlierMap=clear` is refused; Undo is said, and *clear* works after it | - |
| UN11 | **PASS**, the last part: `elements=selected` made 1 copy | - |
| UN4 | **Part, PASS.** Equal values read *all one colour*. Fine pipes: 6 painted, red in the picture. The legend prints 4000.199995 | below zero |
| UN7 | **Not caused**: a template made from a clean view did not hold the display style, and the colours and the legend show | a template that holds it |
