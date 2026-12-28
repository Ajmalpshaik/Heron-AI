# Needs checking — Group UL

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UL - drafting views and legends copied from another project or a file, once and whole - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2383](https://github.com/Ajmalpshaik/Heron-AI/issues/2383) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** a drafting view copied from another project arrived twice, and a legend with its contents twice
([5b-2441](../fragment-issues/row-5b-2441.md)); the reply gave the name the view had in the other project
([5b-2442](../fragment-issues/row-5b-2442.md)). `TRANSFER_VIEWS_BETWEEN_DOCUMENTS` version 4 and `INSERT_VIEWS_FROM_FILE` version 3
hold the same lines for it. `tests/test_transfer_views_once.py` runs both against stand-in projects and cannot say what else Revit
does. **Nothing here is a proof.**

**Where:** two scratch projects from Autodesk's templates, never a real job model. The source holds a drafting view with a few detail
lines, one with nothing drawn in it, and two legends with lines, text, dimensions and reference planes. **Count the views in the
Project Browser before and after each call.**

| ID | Do this | Pass looks like |
|---|---|---|
| | *TRANSFER_VIEWS_BETWEEN_DOCUMENTS version 4* | |
| ~~**UL1**~~ | **A drafting view, then an empty one.** `viewKind=drafting` with the name of the one with lines; then the one with nothing in it | One new view each. The first has its lines and the reply counts them all, *8 of 8 drawn element(s) read back* for eight. The second is said to be empty in the source too. |
| ~~**UL2**~~ | **Two legends.** `viewKind=legends`. Then select everything in one of them, here and in the source | Two new legends, not four. The same number of each kind in both, **not twice as many lying on each other**; reference planes and dimensions are there. The reply gives the same count twice. |
| ~~**UL3**~~ | **Sent again.** Each of the four kinds, a second time | `copied` gives the new name Revit gave, and the reply says that a view of that name was here already. |
| ~~**UL4**~~ | **A kind it does not copy.** `viewKind=plans` | **Must refuse:** the four kinds are named and nothing is copied. |
| **UL5** | **A mark and a hidden line. NOT KNOWN UNTIL RUN.** A drafting view that holds a reference section mark to another drafting view, and one line hidden with *Hide in View* | One new view. The mark stays behind and is named; the other drafting view does not come. The hidden line does not come. Write down what the reply says of both. |
| | *INSERT_VIEWS_FROM_FILE version 3* | |
| ~~**UL6**~~ | **Two views from a file that is closed.** The drafting view and one legend in one call, `;` between the names; then the same again; then with a comma | Two new views, each with its contents once. The second time the new names, and that one was here already. The file is not open afterwards and its time on disk is unchanged. **Must refuse:** the comma, and it says that `;` goes between two names. |
| ~~**UL7**~~ | **2D elements into a view here.** `into=` a drafting view here that has something in it | No new view. The elements are added to what that view holds already, and only the new ones are counted. |
| | *Revit 2020* | |
| **UL8** | **The oldest release.** UL1, UL2 and UL6 | As on 2024. **If a legend arrives empty there, or a drafting view with its lines**, it must still come once and whole: the tool reads the view and does not go by the release. |

### Run on Revit 2024, 2026-12-27

Two scratch projects, first on `573b40b54` and then, after the second repair, on `451a81053`. Two sentences changed after that: the
reply no longer tries to say which view Revit moved to, and a comma between names is answered with the right sign. The second was
run on `af12bd73e`; the calls above it were not run again there, and the rest of the C# is the same.

**Still owed then: UL3 for legends, UL5, the rest of UL6, and UL8.** What ran later is in the last table.

| ID | Result | Left |
|---|---|---|
| UL1 | **PASS.** On `573b40b54` 57 views and then 58, *2 of 2*. On `451a81053` 68 and then 69, *8 of 8*; the empty one 69 and then 70, *0 of 0 ... it is empty in* the source *too*. **Revit moved the screen to the new view after the call was over**, so the tool cannot read it, and its card says so | |
| UL2 | **FAILED on `573b40b54`, repaired, PASS on `451a81053`.** First: two new legends and not four, but **the contents came twice**, 54 for the 29 in the source and 122 for 91; the view here shows none of the reference planes that came. Then: 66 views and then 68, *29 of 29* and *91 of 91*, and in the view Text Notes 12, Lines 8, Dimensions 7, as in the source | |
| UL3 | **PASS**, on `573b40b54`: the new name, and *was here already*, for drafting views, templates and schedules | the same for legends |
| UL4 | **PASS**, on `573b40b54`. Refused with the four kinds named | |
| UL6 | **Part, PASS**, on `451a81053`. 70 views and then 72, *8 of 8* and *29 of 29*. Two names with a comma between them were refused as one name not found; **the sentence that `;` goes between two names was added after that, and PASSED on `af12bd73e`.** **Version 2, before the repair:** one drafting view named gave two new views, *holds 1 element(s) for the 3*, and one legend named gave two | the file closed in Revit first; the second call |
| UL7 | **PASS**, on `451a81053`. No new view, *8 of 8 element(s)*, added to what the view held | |
| UL5, UL8 | **Not run** | all of it |

### Run on Revit 2024, 2026-12-28, main `f8e4d65a5`

Nothing is signed or promoted.

| ID | Result | Left |
|---|---|---|
| UL3 | **PASS**, the legends: sent twice, *Symbols* then *Symbols1*, *was here already*, 91 of 91 each | - |
| UL5 | **Run.** One new view with 2 of 2 lines; the mark stays behind, named only *1 x Views*; the other view does not come. **A line hidden with Hide in View does not come, and the reply does not say so** | the reply's words |
| UL6 | **PASS.** A closed file, 3 views twice, the new names, a comma refused with the sentence about `;`, the file unchanged and not open after. A name not found gives no list of the views the file has | - |
