# Needs checking — Group UH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UH - the family tools of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2340](https://github.com/Ajmalpshaik/Heron-AI/issues/2340) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** two new family tools and eight wider ones, written with no Revit. The code compiles on every release, and
`tests/test_family_tools_widened.py` runs the parts that need no Revit. **What ran in Revit since is in the results below, and what
that run found is repaired: UH18 to UH27 and the new UH15 ask for the repairs, and what ran of them is there too. Nothing here is a proof.**

**Where:** **a new scratch family only, never a real one**, from the metric Generic Model template, and one scratch project. Revit 2024
first; UH17 needs Revit 2020.

| ID | Do this | Pass looks like |
|---|---|---|
| | *SET_FAMILY_FORMULA version 7* (#2157) | |
| **UH1** | **Three formulas in one call.** Four length parameters. `parameterName` left out, `formula=` a list of three, one of them needing the one after it | All three are in Family Types, and one Undo takes all three back. **Must refuse:** a list with one name that is not there, and one with a formula of the wrong unit; none of the list is kept, and the bad one is named. |
| **UH2** | **One formula, as before.** `parameterName` and `formula` of version 6's proof | **Must not change:** the same answer as version 6's. A formula Revit takes and then cannot rebuild the family with - a thickness of a negative value - now fails the call, where the version before gave a refusal; nothing is kept either way. |
| | *COMBINE_FAMILY_FORMS version 5* (#2214) | |
| **UH3** | **A void Revit will not cut with.** A solid and three voids, one of them drawn to graze a face by 0.05 mm | Refused as before, and the reply names that void and where it nearly meets the face; the other two are said to be good. No trial cut is left. With the void moved clear, all three cut. |
| | *REPORT_FAMILY_FORMS version 10 and FLEX_FAMILY version 8* (#2216) | |
| ~~**UH4**~~ | **The size after the voids have cut.** A block 200 deep with a void that takes 30 off its top. Read it; then `FLEX_FAMILY` `trials=types` in a family with two types | Finished size 170, and the size as drawn beside it, said to be as drawn. Then one size a type, and the family is on the type it was on. **Must refuse:** `trials=types: Nowhere`. |
| | *SELECT_LOADED_FAMILY, new, and FIND_PURGEABLE_ELEMENTS version 5* (#2211) | |
| **UH5** | **One loaded family by its name.** A scratch family with a nested family that is not placed. Pick it by name, then `DELETE_ELEMENTS` as a dry run on what it handed on | It is picked, *nothing placed*, and the dry run lists that family and its types and nothing else. **Must refuse:** half of its name; it picks nothing and names the close ones. |
| | *SET_FAMILY_CONNECTOR_ROLES version 12* (row 5b-2251) | |
| **UH6** | **A setting for each connector.** Two pipe connectors, `settings=` In on one id, Out on the other, and one setting for both | Properties shows In on the first, Out on the second, and the shared setting on both. One Undo takes it all back. **Must refuse:** Out and In both asked of one connector; nothing is changed. |
| **UH7** | **A call of the old form**, as version 11 was proved | **Must not change:** the same answer as version 11's proof. |
| | *LABEL_FAMILY_RADIUS version 10* (row 5b-2224) | |
| ~~**UH8**~~ | **A blend's two circles.** A blend from a circle of radius 100 to one of 50. Two radius parameters at 100 and 50, each with its end named after the form. Then change both values | Each end follows its own parameter. Write down whether Revit takes the dimension at all. **Must refuse:** two ends of one size with no end named; an end named on an extrusion. |
| | *LOCK_FORM_SKETCH_TO_PLANES version 4* (row 5b-2223) | |
| ~~**UH9**~~ | **A swept blend's end shapes held.** A swept blend on a straight path along *Center (Front/Back)*, both circles labelled. The form with `profiles` after it, `planes=Center (Front/Back)`. Change both radii, and back | Two locks, and both centres stay on the plane. Write down whether they drift without the locks. **Must refuse:** `profiles` after a sweep. |
| **UH10** | **The same swept blend without the word** | **Must not change:** its path is locked, and its end shapes are not. |
| | *SET_FAMILY_FORM_ENDS, new* (#2213) | |
| **UH11** | **An extrusion made shorter.** A solid from 0 to 100, cut by a void, with a material. `end=by -0.1`; then `start=150 end=250` | Properties shows 99.9, then 150 and 250. The id, the material and the cut are as they were. One Undo a call. A connector on that end is named as moved with it, or as not read. `end=0.5 mm` is taken. Write down whether the void, a 2D nested part or a connector is said as not read on every call: then the answer never says that the cuts and joins are the same. |
| **UH12** | **A blend and a revolve.** The blend's `end=1' 6"`; the revolve's `end=180` | Second End 457.2 mm. Half a turn. |
| **UH13** | **An end that something holds.** An extrusion whose end is locked to a plane; one whose Extrusion End is linked to a parameter; one with a labelled dimension on its end face | **Must refuse:** each, naming what holds it, and neither the form nor the plane has moved. |
| ~~**UH14**~~ | **What it must leave alone.** A sweep; a form in a group; a start equal to the end; `end=+50`; `end=0.15` on a form 100 deep; an extrusion and a sweep named together | **Must refuse:** each with its own reason. In the last, the extrusion is not changed either. |
| **UH15** | **A revolve's flat end locked to a plane.** `end=180` | **Must refuse**, before anything is changed, naming the lock and the plane. A revolve locked anywhere else is refused too, and the reply says that which face was not read: write down whether that is in the way of ordinary work. |
| **UH16** | **Another form that follows.** Two extrusions, a face of the second locked to the end of the first. Change the first | The second is named as changed too, or the call fails and nothing is kept. |
| | *What the run of 2026-12-27 and the review after it changed* | |
| **UH18** | **Formulas worked out again.** Lengths LA 100, LB, LC and LD 10, LE holding `LD + 1 mm`, and a second type with LA 200. A list: `LB = LA / 2; LC = LD * 2; LD = LA / 4`. Read the parameters straight after, in both types. Then a list with inches, `A = 1' 6"; B = A` | LB 50, LC 50, LD 25 in the answer and in the read; LE 26, and named as worked out again; the second type 100, 100, 50 and 51. One Undo. Both of the inch list are set. Then one formula alone, on a parameter another formula uses: write down whether the other one is old afterwards, as nothing works it out again there. |
| **UH19** | **Solids that do not go together.** Two solids Revit refuses to join, with one void, then with three | It says that the solids do not go together even without a void and that no void was tried, and gives no advice on a void. |
| **UH20** | **What the finished size leaves out.** A solid with its Visible off; one with Fine unticked in its Visibility Settings; a cut with one of its solids so; a nested family with one solid at Coarse only; the nested family's Visible off | The two solids and the hidden nested family are left out and counted. The nested solid at Coarse only is not in the size. The cut is in it and said as not read. The reply says that nested parts are as shown at Fine, and that a nested part's own Visibility Settings are not read. |
| **UH21** | **A void that no longer reaches.** A solid from 0 to 100 with a void through its top 10 mm. `end=by -20` on the solid. Then `end=by 5` on another solid that is joined to nothing | *THE VOLUME CHANGED*, with both volumes and a word on the void; the word *same* is not said. On the second, nothing is said of a volume. |
| ~~**UH22**~~ | **A revolve with a labelled angle** on a flat end. `end=180` | **Must refuse**, naming the label's parameter. Write down whether Revit lets that label be made at all. |
| **UH23** | **A blend that would turn over.** A blend that lies at Z 0 to 300 and reads First End 0, Second End -300. `end=457.2` alone; then `start=0 end=457.2` | **Must refuse** the first, with where it lies and what to type. The second is taken: Z 0 to 300 before, 300 to 757.2 after, both told. Every other form in UH11 and UH12 is told with its place, as Measure gives it. |
| **UH24** | **A label that moves a blend.** Four blends 300 high, made one after another in a new family that got its first type just before. Each one's place in an elevation; label base and top; its place again; then change both values and look again | Each lies where it lay, or the call fails with both places. If one moves when a value is changed, write down which tool changed it: the label tool cannot see that. |
| ~~**UH25**~~ | **A nested family that is chosen and not placed.** Two types; a Family Type parameter that chooses it in the type that is not current. Pick it by its name | *nothing placed, BUT CHOSEN by the Family Type parameter*, with the parameter and the type. |
| | *A parameter with a formula, [row 5b-2414](../fragment-issues/row-5b-2414.md)* | |
| **UH26** | **Refused by name.** `XD` 100, `XF` with the formula `XD * 4`. `SET_FAMILY_TYPE_VALUES` `XF=300`; `FLEX_FAMILY` `XF=300`; then `REPORT_FAMILY_TYPE_CATALOG`. Then one text into every type of a family with three types, as Group NG did | **Must refuse** the first two, quoting the formula, with nothing tried. The catalog has no column for `XF` and names it as left out. The text is in all three types, and the reply says that no type was made current, as before: another route means that Revit still shows a formula that was cleared. |
| **UH27** | **A formula set aside, and what uses it.** After TX2 of [Group TX](group-tx.md): the same, with `Rim` holding the parameter `+ 10 mm`, `Lip` holding `Rim + 10 mm`, and a second type | Labelled. Both read what they did before, in both types, with their formulas. **Must fail whole** if one does not, naming it - but for a formula that uses a reporting parameter, which is named and kept. |
| | *Revit 2020* | |
| **UH17** | **The oldest release.** One call of each: a list of formulas, a void that cannot cut, the finished size, a family by its name, a setting for each connector, a blend's circle, a swept blend's end shapes, an extrusion's end | As on 2024. **Must refuse:** an extrusion's end that is locked to a plane. |

### Run on Revit 2024, 2026-12-27

First a new scratch family, on the branch's own code at `9e908fb14`, **before the repairs that UH15 and UH18 to UH27 ask for**.

| ID | Result | Left |
|---|---|---|
| UH1 | **Part.** Three in one call; an unknown name and `LA * LA` each refused the whole list and were named. **FAIL on one value:** in `LB = LA / 2; LC = LD * 2; LD = LA / 4` the reply gave LC 20 and a read afterwards still gave 20 beside LD 25; it became 50 only after the next write to the family. Repaired, and right in UH18 | - |
| UH2 | **Part, PASS.** One formula set; `LA * LA` refused | a formula that gives a thickness a negative value |
| UH3 | **Not shown.** A void that leaves a skin of 0.05 mm was taken by Revit and cut, so nothing was refused | the refusal, with a void Revit does leave out |
| UH4 | **Part, PASS.** 200 deep, the void takes 30: finished 170, and 200 as drawn beside it. `trials=types` with one type; `types: Nowhere` refused | a family with two types |
| UH5 | **Part, PASS.** Half of the name refused, naming the family; by its name it was picked, *nothing placed*; the dry run of the delete rolled back | what that dry run lists was not read |
| UH6 | **Part.** Two settings on one connector refused. A pressure drop with the loss method *Not Defined* was rolled back with the reason | In on one and Out on the other, which is what the row is for |
| UH7 | **PASS.** One setting for both connectors | - |
| UH8 | **Part, PASS.** Revit takes both labels on a blend and both ends follow, 50 and 100 to 70 and 150; an end named on an extrusion refused. One blend of four was found 300 mm from where it had been: UH24 | two ends of one size with no end named |
| UH9 | **Part, PASS.** Two centres locked; `profiles` after a sweep refused | whether they drift without the locks |
| UH10 | **PASS.** Only the path is locked | - |
| UH11 | **PASS.** 99.9, then 150 to 250, and 0.5 mm taken; the void's cut kept; three connectors named as moved with it | - |
| UH12 | **Part.** 457.2 mm and 180 degrees. **One blend of four went the wrong way:** it read Second End -300 and lay at Z 0 to 300; with Second End 457.2 it lay at Z 300 to 757.2, and nothing said so. It was the first form after the family got its first type, and `CREATE_FAMILY_FORMS` had said *base first* for it and *top first* for the other three. Three new blends did not do it again. Repaired, and right in UH23 | - |
| UH13 | **Part, PASS.** An end locked to a plane and one linked to a parameter, both refused | a labelled dimension on the end face |
| UH14 | **Part, PASS.** A sweep, `+50`, a start equal to the end, and an extrusion and a sweep together: each refused, nothing changed | a form in a group; `0.15` on a form 100 deep |
| UH15 | **As the row then asked, which it was:** Revit says *Constraints are not satisfied* and the whole call is rolled back. Now refused before that: below | - |

Then the repairs, at `9d1516a10`, and UH21 and UH27 again at `f1f2c21a1`, in a scratch Mechanical Equipment family:

| ID | Result | Left |
|---|---|---|
| UH15 | **PASS.** A revolve of 90 degrees locked to *Center (Front/Back)*: `end=180` refused, naming the lock and the plane | - |
| UH18 | **Part, PASS.** 50, 50, 25, and the one that was there worked out again to 26; the second type 100, 100, 50, 51; both of the inch list 457.2 | one formula alone, on a parameter another formula uses |
| UH19 | **Not shown.** Two solids 900 mm apart with one void were joined by Revit, so nothing was refused | solids Revit does refuse, with one void and with three |
| UH20 | **Part, PASS.** A solid with Fine unticked left out and counted; a cut whose only solid is so, too | Visible off; a nested family; a cut with only some of its solids hidden |
| UH21 | **PASS** after a repair. A solid 0 to 100 cut by a void from 90 to 110: `end=by 5` told 3900000 -> 4050000 mm³; `end=by -25`, which leaves the void above it, told 4050000 -> 3200000 mm³ with the word on the void; *same* is not said. On a solid joined to nothing, no volume. **It FAILED first**, at `9d1516a10`: no word on the volume at all, as no join was found | - |
| UH23 | **PASS.** A blend at Z 0 to 300: `end=-300` alone refused, with where it lies and what to type; with `start=0` it went to Z -300 to 0. From there `end=457.2` alone refused, and with `start=0` it went to 0 to 457.2 | - |
| UH24 | **PASS.** Four round blends in a row, the first labelled at base and top: Z 0 to 300 before, after, and with both values changed | - |
| UH26 | **PASS**, with two types, not three. Both refused with `XD * 4` quoted, nothing tried; the catalog left out ten parameters with a formula by name; the text is in both types, and none was made current | - |
| UH27 | **PASS**, twice. `Rim` 60 and `Lip` 70, with their formulas, in both types | - |

UH16, UH17, UH22 and UH25 were not run. `REPORT_FAMILY_FORMS` took an element number at `f1f2c21a1`, and refused 999999999.

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (seventh batch)

Main `3d712269f`, a new scratch family. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UH2 | **Seen, and not as the row says.** A formula giving a thickness of -700 was **taken by Revit**: the extrusion lies below its plane, the reply says *it gives -700.0*, and it was kept. For an extrusion end the call does not fail | whether any negative value makes a family Revit cannot rebuild |
| UH4 | **PASS**, the two-type half: one size a type, and the family back on type *B* | - |
| UH6 | **Part, PASS.** *In* on one connector, *Out* on the other and *Preset* on both, read back; *Out* and *In* asked of one connector refused | one Undo |
| UH8 | **PASS**, the refusal: two ends of 100 with no end named refused, and *base* taken | - |
| UH14 | **Part, PASS.** `end=0.15` on a form 100 deep refused with *write 0.15 mm* | a form in a group |

### Later run on Revit 2024, 2026-12-28 (eighth batch)

Main `f8e4d65a5`, a scratch model made from one of Autodesk's samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UH14 | **PASS**, the rest: a form in a group is refused (*is in a group or an array. Edit the group by hand, or ungroup it first*), also when named beside a free form, which is not changed either | - |
| UH16 | **Not run.** No tool locks a form's face to another form's face, so this check is for the owner's hands | all of it, by hand |

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UH22 | **PASS**, by a parameter link: an End Angle driven by *Swing* refused by name, and the other end takes 30. Seen beside it: the reply says the ends are the same in every type while the angle follows a type parameter ([row 5b-2547](../fragment-issues/row-5b-2547.md)) | - |
| UH25 | **PASS** | - |

### Later run on Revit 2024, 2026-12-27 and 28 (eleventh batch)

Main `e45a55ae7`, scratch models and copies of Revit's own samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UH18 | **FAIL**, the last half: one formula alone, `LD = LA / 4` with `LE = LD + 1 mm`, gave LD 50 and LE read 11, the old value. To be repaired on `session/FIX8-20261228` | the single formula, on the repair |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UH9 | **PASS**, complete (main `60ce409fc`): a swept blend on a straight path, both circles labelled and **not** locked, set to 160 and 50, to 50 and 260 and back: the form stays centred on the path each time, so there is no drift without the locks | - |
