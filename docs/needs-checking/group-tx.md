# Needs checking — Group TX

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TX - the family editor: an element named by its number, small arcs, and labels on a formula - BUILT, NOT RUN IN REVIT (2026-12-22)

**Tracked as GitHub issue [#2131](https://github.com/Ajmalpshaik/Heron-AI/issues/2131) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** rows 5b-2278, 5b-2284, 5b-2285, 5b-2232, 5b-2238, 5b-2313 and the family-check rows. Until now many family tools took only Revit's long id, though Revit's *Select by ID* shows a number. [row 5b-2351](../fragment-issues/row-5b-2351.md) says why three of these plans stand here.

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **Never run in a Revit, and nothing here is a proof.**

**Where:** Ajmal PS's PC, a scratch family on Revit 2024, and row 1 also on 2020.

**First:** merge, build and reinstall the add-in, close Revit and open it again (row 1 of [Group TT](group-tt.md)).

| ID | Do this | Pass looks like |
|---|---|---|
| **TX1** | **By its number.** For each: `ADD_FAMILY_CONNECTOR`, `ARRAY_FAMILY_FORMS`, `COMBINE_FAMILY_FORMS`, `LABEL_FAMILY_RADIUS`, `LOCK_FORM_TO_PLANES`, `LOCK_FORM_SKETCH_TO_PLANES`, `LOCK_FAMILY_LINES_TO_PLANES`, `LOCK_NESTED_FAMILY_TO_PLANES`, `SET_FAMILY_FORM_VISIBILITY`, `SET_FAMILY_FORM_SUBCATEGORY`, `SET_FAMILY_SWEEP_PROFILE` - name the form by the number *Select by ID* shows | Each does its job. **Negative:** 999999999 is refused by name, nothing changed, and no new subcategory is made |
| **TX2** | `LABEL_FAMILY_RADIUS` version 9: a circle drawn 80 with a parameter whose formula is *Nominal Diameter / 2*, giving 50; then a plate with two circle sizes | The label goes on, the formula is back, the circle is 50. **Negative:** the plate is refused and left as it was |
| **TX3** | `LABEL_FAMILY_DIMENSION` version 6: a formula giving 400 where the planes are 300 apart | Refused, and it says the formula is why, what it gives, and the two ways on. **Positive:** a parameter with no formula - labelled |
| **TX4** | `ADD_FAMILY_CONNECTOR` version 12: a round connector on the rectangular face of a box | It is made and the reply says the face is not round. **Positive:** a round face - nothing extra said |
| **TX5** | `CREATE_FAMILY_FORMS` version 7, `CREATE_OPENING` version 5, `DRAW_FAMILY_DETAIL_LINES` version 4, `DRAW_FAMILY_SYMBOLIC_LINES` version 2: each with a 1 mm radius arc, then a 0.1 mm one | The first is drawn; the second is refused and names the side |
| **TX6** | `SET_FAMILY_FORM_VISIBILITY` version 3: a symbolic line with *Show only if Instance is Cut* ticked and only Coarse on, asked for *fine*; and a form in a Door family with *When cut in Plan/RCP* unticked | Only Fine is on and both ticks are as they were, or the reply says Revit moved one. **Negative:** a Generic Models form gets no sentence about a tick |
| **TX7** | `FLEX_FAMILY` version 6: the same size given twice in one try; a size the family cannot hold | The double is refused and named; the other says which size is out and by how much. **Positive:** two good sizes flex and go back |
| **TX8** | `CHECK_FAMILY_STANDARDS` version 6 on a pipe fitting family: a tee whose branch points up, an angle valve, a flange, two forms that touch, a text parameter used in a schedule | The tee is named, the angle valve passes, the flange is checked, touching is not called *drawn twice*, the parameter is not called unused. **Negative:** a clean elbow passes |
| **TX9** | `FIND_PURGEABLE_ELEMENTS` version 4 with `Family`; then *Famly* | Unused families are listed; the misspelt word is named as not read |
| **TX10** | `WRITE_FAMILY_SIZE_TABLE` version 2: a table name that is not the CSV's own name | Refused before anything changes. **Positive:** the CSV's own name - imported and read back |
| **TX11** | `REPORT_FAMILY_PARAMETERS` version 4 on Revit 2020 and 2024: a family with a Material parameter | It is said to be a Material |
| **TX12** | `MOVE_ELEMENTS` version 11: a text note in a project, and a label in a titleblock family, to a point | Neither is moved by a guess; the note is sent to the annotation move, and the label is said to have no tool yet. **Positive:** a duct moves |
| **TX13** | The fitting and door-window methods: an elbow whose first end faces +X, and a door leaf on a reference line; flex both | They follow the angle |

Nothing here signs or promotes anything.
