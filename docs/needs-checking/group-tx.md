# Needs checking — Group TX

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TX - the family editor: an element named by its number, small arcs, and labels on a formula - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2131](https://github.com/Ajmalpshaik/Heron-AI/issues/2131) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** rows 5b-2278, 5b-2284, 5b-2285, 5b-2232, 5b-2238, 5b-2313 and the family-check rows. Until now many family tools took only Revit's long id, though Revit's *Select by ID* shows a number. [row 5b-2351](../fragment-issues/row-5b-2351.md) says why three of these plans stand here.

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **What ran in Revit since is in the results below. Nothing here is a proof.**

**Where:** Ajmal PS's PC, a scratch family on Revit 2024, and row 1 also on 2020.

**First:** merge, build and reinstall the add-in, close Revit and open it again (row 1 of [Group TT](group-tt.md)).

| ID | Do this | Pass looks like |
|---|---|---|
| **TX1** | **By its number.** For each: `ADD_FAMILY_CONNECTOR`, `ARRAY_FAMILY_FORMS`, `COMBINE_FAMILY_FORMS`, `LABEL_FAMILY_RADIUS`, `LOCK_FORM_TO_PLANES`, `LOCK_FORM_SKETCH_TO_PLANES`, `LOCK_FAMILY_LINES_TO_PLANES`, `LOCK_NESTED_FAMILY_TO_PLANES`, `SET_FAMILY_FORM_VISIBILITY`, `SET_FAMILY_FORM_SUBCATEGORY`, `SET_FAMILY_SWEEP_PROFILE` - name the form by the number *Select by ID* shows | Each does its job. **Negative:** 999999999 is refused by name, nothing changed, and no new subcategory is made |
| **TX2** | `LABEL_FAMILY_RADIUS` version 9: a circle drawn 80 with a parameter whose formula is *Nominal Diameter / 2*, giving 50; then a plate with two circle sizes | The label goes on, the formula is back, the circle is 50. **Negative:** the plate is refused and left as it was |
| ~~**TX3**~~ | `LABEL_FAMILY_DIMENSION` version 6: a formula giving 400 where the planes are 300 apart | Refused, and it says the formula is why, what it gives, and the two ways on. **Positive:** a parameter with no formula - labelled |
| **TX4** | `ADD_FAMILY_CONNECTOR` version 12: a round connector on the rectangular face of a box | It is made and the reply says the face is not round. **Positive:** a round face - nothing extra said |
| ~~**TX5**~~ | `CREATE_FAMILY_FORMS` version 7, `CREATE_OPENING` version 5, `DRAW_FAMILY_DETAIL_LINES` version 4, `DRAW_FAMILY_SYMBOLIC_LINES` version 2: each with a 1 mm radius arc, then a 0.1 mm one | The first is drawn; the second is refused and names the side |
| **TX6** | `SET_FAMILY_FORM_VISIBILITY` version 3: a symbolic line with *Show only if Instance is Cut* ticked and only Coarse on, asked for *fine*; and a form in a Door family with *When cut in Plan/RCP* unticked | Only Fine is on and both ticks are as they were, or the reply says Revit moved one. **Negative:** a Generic Models form gets no sentence about a tick |
| **TX7** | `FLEX_FAMILY` version 6: the same size given twice in one try; a size the family cannot hold | The double is refused and named; the other says which size is out and by how much. **Positive:** two good sizes flex and go back |
| **TX8** | `CHECK_FAMILY_STANDARDS` version 6 on a pipe fitting family: a tee whose branch points up, an angle valve, a flange, two forms that touch, a text parameter used in a schedule | The tee is named, the angle valve passes, the flange is checked, touching is not called *drawn twice*, the parameter is not called unused. **Negative:** a clean elbow passes |
| **TX9** | `FIND_PURGEABLE_ELEMENTS` version 4 with `Family`; then *Famly* | Unused families are listed; the misspelt word is named as not read |
| ~~**TX10**~~ | `WRITE_FAMILY_SIZE_TABLE` version 2: a table name that is not the CSV's own name | Refused before anything changes. **Positive:** the CSV's own name - imported and read back |
| **TX11** | `REPORT_FAMILY_PARAMETERS` version 4 on Revit 2020 and 2024: a family with a Material parameter | It is said to be a Material |
| **TX12** | `MOVE_ELEMENTS` version 11: a text note in a project, and a label in a titleblock family, to a point | Neither is moved by a guess; the note is sent to the annotation move, and the label is said to have no tool yet. **Positive:** a duct moves |
| **TX13** | The fitting and door-window methods: an elbow whose first end faces +X, and a door leaf on a reference line; flex both | They follow the angle |

### Run on Revit 2024, 2026-12-27

A scratch Mechanical Equipment family, on main `dba1e2284`. TX2 and TX3 again after their repair, on the branch of PR #2344 at `9d1516a10`: `LABEL_FAMILY_RADIUS` version 10 and `LABEL_FAMILY_DIMENSION` version 7.

| ID | Result | Left |
|---|---|---|
| TX1 | **Part, PASS.** `ADD_FAMILY_CONNECTOR`, `SET_FAMILY_FORM_VISIBILITY` and `SET_FAMILY_FORM_SUBCATEGORY` take the number. 999999999 refused by those three, `LOCK_FORM_TO_PLANES` and `LABEL_FAMILY_RADIUS`, and no new subcategory was made | the other cards; the last two with a number that exists; Revit 2020 |
| TX2 | **PASS** after a repair: labelled, the formula back, the parameter reads 50 and the form is 100 across; the plate refused with the way to do it. **It FAILED first.** A circle drawn 80 and a formula giving 50: refused, *set the parameter to one of those first*, and the formula never set aside. The plate with circles of 40 and 60 was refused, which is right. Repaired in [row 5b-2414](../fragment-issues/row-5b-2414.md) | - |
| TX3 | **Part, PASS** after a repair: refused, saying that no value can be typed into a parameter with a formula, and the two ways on. **It FAILED first.** Planes 300 apart and a formula giving 400: it said to set the parameter to 300 first, which Revit does not allow. Repaired in the same row | the positive: a parameter with no formula, labelled |
| TX4 | **PASS.** Made on the box's face, and the reply says that the edge is no circle; on a round face nothing more | - |
| TX5 | **Part, PASS.** `CREATE_FAMILY_FORMS` and `DRAW_FAMILY_SYMBOLIC_LINES`: 1 mm drawn, 0.1 mm refused with the arc's points named | `CREATE_OPENING`, `DRAW_FAMILY_DETAIL_LINES` |
| TX6 | **Part.** A solid set to Fine, and no sentence about a tick | the symbolic line; the door |
| TX7 | **Part, PASS.** The same parameter twice in one trial refused and named; two sizes flexed and put back | a size the family cannot hold |
| TX9 | **PASS.** `Family` listed one unused family; *famly* named as not read | - |

TX8, TX10, TX11, TX12 and TX13 were not run.

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TX10 | **PASS** | - |
| TX11 | **Part, PASS** on 2024: the parameter is said to be a Material | Revit 2020 |
| TX12 | **Part, PASS.** A text note is sent to `MOVE_ANNOTATION` | the title block label; a duct that moves |

### Later run on Revit 2024, 2026-12-27 and 28 (eleventh batch)

Main `e45a55ae7`, scratch models and copies of Revit's own samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TX5 | **Part, PASS.** `DRAW_FAMILY_DETAIL_LINES`: model lines in a 3D family are refused properly; its arcs need a project or a detail family | `CREATE_OPENING`; `DRAW_FAMILY_DETAIL_LINES` arcs |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TX1 | **Part, PASS.** By the *Select by ID* number: `COMBINE_FAMILY_FORMS`, `ARRAY_FAMILY_FORMS`, `LABEL_FAMILY_RADIUS`, `LOCK_FORM_TO_PLANES` and `LOCK_FORM_SKETCH_TO_PLANES`, the last two flexed; 999999999 is refused by name by each of those asked | a number that exists for `LOCK_FAMILY_LINES_TO_PLANES`, `LOCK_NESTED_FAMILY_TO_PLANES` and `SET_FAMILY_SWEEP_PROFILE`; Revit 2020 |
| TX3 | **PASS**, the positive: a parameter with no formula is labelled and the planes follow | - |
| TX5 | **PASS**, complete: `DRAW_FAMILY_DETAIL_LINES` and `CREATE_OPENING` in a ceiling family: a 1 mm arc made, a 0.1 mm one refused, naming its points | - |
| TX8 | **Part, PASS.** On copies of library families and a tee made for it: a clean tee and elbow pass; an angle valve reads right and fails on true faults; a flange checked; a branch pointing up fails with its fix; a flange face to face says nothing; a solid that may print over another is a warning that says it could not be measured | a text parameter used in a schedule; two nested solids that really overlap |
| TX12 | **Part, PASS.** A text note is not moved, and `MOVE_ANNOTATION` is named | a label in a title block family; a duct that moves |
