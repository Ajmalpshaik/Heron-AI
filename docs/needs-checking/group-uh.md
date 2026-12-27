# Needs checking — Group UH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UH - the family tools of 2026-12-27 - NOT RUN

**Tracked as GitHub issue [#2340](https://github.com/Ajmalpshaik/Heron-AI/issues/2340) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** two new family tools and eight wider ones, written with no Revit. The code compiles on every release, and
`tests/test_family_tools_widened.py` runs the parts that need no Revit. **Nothing here has run in a model, and nothing here is a
proof.**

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
| **UH4** | **The size after the voids have cut.** A block 200 deep with a void that takes 30 off its top. Read it; then `FLEX_FAMILY` `trials=types` in a family with two types | Finished size 170, and the size as drawn beside it, said to be as drawn. Then one size a type, and the family is on the type it was on. **Must refuse:** `trials=types: Nowhere`. |
| | *SELECT_LOADED_FAMILY, new, and FIND_PURGEABLE_ELEMENTS version 5* (#2211) | |
| **UH5** | **One loaded family by its name.** A scratch family with a nested family that is not placed. Pick it by name, then `DELETE_ELEMENTS` as a dry run on what it handed on | It is picked, *nothing placed*, and the dry run lists that family and its types and nothing else. **Must refuse:** half of its name; it picks nothing and names the close ones. |
| | *SET_FAMILY_CONNECTOR_ROLES version 12* (row 5b-2251) | |
| **UH6** | **A setting for each connector.** Two pipe connectors, `settings=` In on one id, Out on the other, and one setting for both | Properties shows In on the first, Out on the second, and the shared setting on both. One Undo takes it all back. **Must refuse:** Out and In both asked of one connector; nothing is changed. |
| **UH7** | **A call of the old form**, as version 11 was proved | **Must not change:** the same answer as version 11's proof. |
| | *LABEL_FAMILY_RADIUS version 10* (row 5b-2224) | |
| **UH8** | **A blend's two circles.** A blend from a circle of radius 100 to one of 50. Two radius parameters at 100 and 50, each with its end named after the form. Then change both values | Each end follows its own parameter. Write down whether Revit takes the dimension at all. **Must refuse:** two ends of one size with no end named; an end named on an extrusion. |
| | *LOCK_FORM_SKETCH_TO_PLANES version 4* (row 5b-2223) | |
| **UH9** | **A swept blend's end shapes held.** A swept blend on a straight path along *Center (Front/Back)*, both circles labelled. The form with `profiles` after it, `planes=Center (Front/Back)`. Change both radii, and back | Two locks, and both centres stay on the plane. Write down whether they drift without the locks. **Must refuse:** `profiles` after a sweep. |
| **UH10** | **The same swept blend without the word** | **Must not change:** its path is locked, and its end shapes are not. |
| | *SET_FAMILY_FORM_ENDS, new* (#2213) | |
| **UH11** | **An extrusion made shorter.** A solid from 0 to 100, cut by a void, with a material. `end=by -0.1`; then `start=150 end=250` | Properties shows 99.9, then 150 and 250. The id, the material and the cut are as they were. One Undo a call. A connector on that end is named as moved with it, or as not read. `end=0.5 mm` is taken. Write down whether the void, a 2D nested part or a connector is said as not read on every call: then the answer never says that the cuts and joins are the same. |
| **UH12** | **A blend and a revolve.** The blend's `end=1' 6"`; the revolve's `end=180` | Second End 457.2 mm. Half a turn. |
| **UH13** | **An end that something holds.** An extrusion whose end is locked to a plane; one whose Extrusion End is linked to a parameter; one with a labelled dimension on its end face | **Must refuse:** each, naming what holds it, and neither the form nor the plane has moved. |
| **UH14** | **What it must leave alone.** A sweep; a form in a group; a start equal to the end; `end=+50`; `end=0.15` on a form 100 deep; an extrusion and a sweep named together | **Must refuse:** each with its own reason. In the last, the extrusion is not changed either. |
| **UH15** | **A revolve's flat end locked to a plane.** It is not looked for first, because an angle has no height to compare | The plane does not move: the call fails and is rolled back, or the lock lets it. Write down which. |
| **UH16** | **Another form that follows.** Two extrusions, a face of the second locked to the end of the first. Change the first | The second is named as changed too, or the call fails and nothing is kept. |
| | *Revit 2020* | |
| **UH17** | **The oldest release.** One call of each: a list of formulas, a void that cannot cut, the finished size, a family by its name, a setting for each connector, a blend's circle, a swept blend's end shapes, an extrusion's end | As on 2024. **Must refuse:** an extrusion's end that is locked to a plane. |
