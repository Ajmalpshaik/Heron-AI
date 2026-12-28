# Needs checking — Group IV

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group IV - a family's connectors hidden from a picture of its forms: `revit_view_image` with `elements` in a family (2026-10-22)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

From [row 5b-1327](../fragment-issues/section-5b-rows-1326-1350.md). On Revit 2020, in a scratch copy of the
owner's 24 Inch CCTV monitor family, every picture of forms by id carried two large green circles with cross
lines and two small blue markers at the same pixels whatever was framed, and the picture was fitted to them -
the screen, `2713`, came out about a quarter of the width ([Group IO](group-io.md) IO1, [Group IP](group-ip.md)
IP3). A family with no connectors framed tight. `RevitCapture.Prepare`
([`RevitCapture.cs`](../../revit/Heron.Revit.Addin/RevitCapture.cs)) now also hides `OST_ConnectorElem` in the
temporary 3D view, **in a family only and only when no connector is among the ids**, through the same guarded
hide as every other category it hides: one Revit refuses costs that one setting, never the picture. A project
is pictured exactly as before. Light sources and reference lines are not hidden with them - the comment on
`Prepare` says why. It compiles on 2020 to 2027 and every Revit member exists in each; **none of it has run in
Revit.** **Superseded 2026-10-23 - read the results at the end first:** IV0 found Revit refuses to hide the
connectors' category, IV2 failed, and the connectors are now hidden element by element.

**What is not known, and IV0 asks it.** Why the old loop missed the connectors: it walks
`doc.Settings.Categories` and passes over model categories, so either the connectors' category is a model one,
or that list has not got it at all - on Revit 2024 `FILTER_ELEMENTS_BY_CATEGORY` found no *"Connectors"* in a
family by name ([row 5b-354](../fragment-issues/section-5b-rows-351-375.md)), though Revit may only name it
otherwise. A third case this change cannot help: the category hidden already and the symbols drawn regardless.
And that the marks ARE the connectors: nobody has pictured that family with them hidden. IV2 is that picture.

**The family - scratch, never the owner's own.** `%TEMP%\heron-work\group-ip\IO7 scratch - CCTV Monitor 24
Inch.rfa`, the copy Groups IO and IP ran on: 111 forms, 3 electrical connectors (`7571` to `7573`, at X -130 to
42, Y 41 to 49, Z 54 to 55 mm, pointing back), the screen `2713` (UniqueId
`ce590062-ddf7-4c0d-99c8-3603c9951e09-00000a99`), the box behind it `...-00001987`, the base plate
`ce590062-ddf7-4c0d-99c8-3603c9951e09-00001b6d`. If it is gone, copy the owner's 24 Inch family again into that
folder and read the numbers back with `REPORT_FAMILY_FORMS` and `REPORT_FAMILY_CONNECTORS`; never picture his
own file. **And for the negatives** the same folder's *GIP M_Skylight-Pyramid.rfa* (no connectors) and *Heron
Capture Test.rvt* (a project). Open each with `ACTIVATE_DOCUMENT`. Every row on **Revit 2020**, every picture
1280 px wide (the default), so a before and an after compare pixel for pixel.

| # | Run | Look for |
|---|---|---|
| ~~**IV0**~~ | *Why the loop missed them - read only, any build.* CCTV copy in front. A read-only probe (scratch C# sent as `run_fragment_read` under a READ card's contract, as Group IP's numbers were read): `Category.GetCategory(doc, BuiltInCategory.OST_ConnectorElem)` - its `Name` and `CategoryType`; whether `doc.Settings.Categories` holds a category with that id; the family's existing 3D view's `CanCategoryBeHidden` for that id; and connector `7571`'s own `Category` - its id, and its `Parent`'s | Four facts, recorded as they come. A `CategoryType` of `Model`, or a list that has not got it, is why the old loop never hid them. **`CanCategoryBeHidden` false means this fix cannot work** - stop, reopen row 5b-1327, and the next step is hiding the connector elements one by one, a change of its own **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Group IV's results table, IV0 on Revit 2020 (the read-only probe: the three connectors are model elements of a category the API cannot hide wholesale); the group states *row 5b-1327 closes on IV0, IV2 to IV6*. |
| ~~**IV1**~~ | *Before - the add-in deployed now, without this change.* CCTV copy: `revit_view_image`, `elements` = `2713` | IO1's picture again: the screen about a quarter of the width, the green circles and blue markers over it. **Keep the picture.** This is what shows the check can see the fault - without it IV2 proves nothing **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Group IV records it as *Not run - the earlier records stand in*: the before-picture was recorded on 2026-10-22 on the older add-in (Groups IO and IP), and the group closes on *the records IV1 points at*. |
| | *Then rebuild the add-in from this change for Revit 2020, deploy it, restart Revit, open the CCTV copy again* | The add-in log stamps the new build |
| ~~**IV2**~~ | *After - the positive.* `elements` = `2713` | **The screen fills the width of the frame, and no green circle or blue marker anywhere.** The words as IO1's: 1 framed, nothing left out, the temporary view rolled back. Circles still there: the fix failed - reopen row 5b-1327 with IV0's facts **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Group IV's second results table, IV2 on Revit 2020 after the element-by-element hiding fix, and the group states *row 5b-1327 closes* on IV0, IV2 to IV6. IV7 (Revit 2024 and 2027) is optional and not run. |
| ~~**IV3**~~ | Row 5b-1327's other two pictures. (a) the screen and the box behind it by UniqueId… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | No circles in either. |
| ~~**IV4**~~ | *Negative - a connector asked for keeps its category.* (a) `elements` = `7571`; (b) `2713, 7571` | **Never an empty picture.** Either (a) frames the connector and its symbol is in the picture, and (b) the screen with the connector beside it - all three connectors show once one is asked for, so the fit may take in the other two as well; or the connector is left out, *"is not a model element (Connectors)"* or *"has no extent in the model"*: (a) refused `nothing_to_frame`, (b) the screen alone and still no circles. Record which; each is right. An empty box in (a) means the connector's category is not what `IsOf` matched - reopen 5b-1327 **Struck 2026-11-13:** PASSED - the verdict is in this file's *Results - the second run, 2026-10-23, the same laptop: Revit 2020, session 65912*, which records it run and passed. |
| ~~**IV5**~~ | Negatives - nothing else moved. (a) Skylight, the Glass solid alone… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | (a) IP2's picture: the skylight close up. |
| ~~**IV6**~~ | Nothing kept. Before IV2 and after IV5, in each document: the element count (each read's "Heron… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The same counts, the same views - no 3D view left behind - and Undo disabled after a… |
| **IV7** | *Revit 2024 and 2027 - not needed to close the row.* A scratch copy of the same family opened (and so upgraded) in each: IV2 and IV4 (a) | The same as on 2020 |

**Then** row 5b-1327 closes on IV1 to IV6 - there is no card to sign: `capture_view` is the add-in's own, not a
fragment. A row that fails reopens 5b-1327; nothing in a row changes to make it pass. Restarting the Claude app
also picks up `revit_view_image`'s description, which now says a family's connectors are hidden unless one is
among the ids.

### Results - 2026-10-23, the owner's laptop: Revit 2020, session 83240

**The add-in that ran:** main `6952d298` (#735 and #737 in it), built Debug for 2020, 2024, 2026 and 2027 and
deployed with `tools/deploy-addin.ps1` while every Revit was closed; each release's three Heron DLLs hash-equal to
the build and stamped `0.1.0+6952d298`. The add-in log: *"Heron loaded. Revit 2020 ... pid 83240"*. The Claude
app was restarted after the deploy (the tool's description carried the connectors sentence). The CCTV copy was
opened with `ACTIVATE_DOCUMENT` (PROVEN) and the chat moved onto it.

| # | Release | What was run and what came back | State |
|---|---|---|---|
| IV0 | 2020 | The read-only probe, as the row says (scratch C# under `find-views`' contract, `run_fragment_read`, no transaction; never in the repository). The three connectors `7571`, `7572`, `7573`: category *"Connector Element"*, id `-2007000` (= `OST_ConnectorElem`), **`Model`**, no parent, domain Electrical, `Element.CanBeHidden(View 1)` **true** each. `Category.GetCategory(doc, OST_ConnectorElem)` **null**; `doc.Settings.Categories` **has not got it**; *View 1* (3D): `CanCategoryBeHidden` **false**, `GetCategoryHidden` false. In *View 1*: 99 extrusions and 12 revolves (no category), the 3 connectors, 1 camera, 1 element with no category | **Done** - both causes at once, and the category route is closed: Revit will not hide it |
| IV1 | 2020 | **Not run.** The new add-in was deployed before the run, so no picture on the old one could be taken. The before stands as recorded on 2026-10-22 on add-in `239d0b17`, same family, 1280 px: [Group IO](group-io.md) IO1 and IO7, [Group IP](group-ip.md) IP3 - the circles over every picture, the screen about a quarter of the width | **NOT RUN** - the earlier records stand in |
| IV2 | 2020 | Before: 111 forms, 6,398 elements, 9 views (2 3D) - IO1's numbers. `elements` = `2713`: *"A picture of 1 element(s) in IO7 scratch - CCTV Monitor 24 Inch (Revit 2020, session 83240), in a temporary 3D view, 1280 px wide. The temporary view is gone - Revit rolled it back. Nothing was changed."* **The picture: the green circles with their cross lines still over the screen**, a small green connector mark at their centre and a blue marker beside it; the screen about a quarter of the width, the stand's two columns below | **FAIL** - as IV0 says it must: the category was asked, refused, and skipped |

**What changed after IV2 (row 5b-1327 reopened).** `Prepare` no longer names the category. In a family it hides
every `ConnectorElement` that is NOT among the ids framed, element by element - `Element.CanBeHidden` for each,
then one `View.HideElements` - guarded so a refusal costs the connectors and never the picture. A connector asked
for stays and the others go, so they cannot pull the fit out again.

**Run again on that build, every row as written except these:** IV1 is not run (above). **IV4 (b) now looks for
the screen with connector `7571` beside it and NOT `7572` or `7573`**, so its fit is the two of them only. An
empty box in (a) means the asked connector was hidden - reopen 5b-1327. IV0 needs no repeat. Then row 5b-1327
closes on IV0, IV2 to IV6 and the records IV1 points at.

### Results - the second run, 2026-10-23, the same laptop: Revit 2020, session 65912

**The add-in that ran:** this change, commit `abcabf73`, built Debug for 2020, 2024, 2026 and 2027 and deployed
with Revit closed (Revit 2020 ended without saving on the owner's word - an unsaved *Project1* and the scratch
family were all it held); each release's three Heron DLLs hash-equal to the build and stamped `0.1.0+abcabf73`.
Revit 2020 was started on the CCTV copy; the add-in log: *"Heron loaded. Revit 2020 ... pid 65912"*; the owner
pressed Heron. The skylight and the project were opened with `ACTIVATE_DOCUMENT` and the chat moved onto each.
Element counts are each read's own *"Heron counted N element(s) before ... and the same after"*; Undo is the
ribbon's Undo control read with UI Automation, read-only.

| # | Release | What was run and what came back | State |
|---|---|---|---|
| IV2 | 2020 | CCTV copy, before: 6,398 elements, 9 views (2 3D). `elements` = `2713`: *"A picture of 1 element(s) in IO7 scratch - CCTV Monitor 24 Inch (Revit 2020, session 65912), in a temporary 3D view, 1280 px wide. The temporary view is gone - Revit rolled it back. Nothing was changed."* **The picture: the screen, black in its white bezel, across nearly the whole width; the stand's two columns behind and below it, cut by the box. No green circle, no cross lines, no blue marker** - against the first run's same call, where they covered the screen and it was a quarter of the width | **PASS** |
| IV3 | 2020 | (a) The screen and the box behind it by UniqueId: *"A picture of 2 element(s) ..."* - the same close frame, no circles (the box sits behind the screen at this angle). (b) The base plate alone, `...-00001b6d`: *"A picture of 1 element(s) ..."* - the stand's H base, castors and both columns fill the frame, no circles | **PASS** |
| IV4 | 2020 | (a) `7571`: *"None of the 1 element(s) can be framed in 3D: 7571 has no extent in the model. Give the ids of model elements, or name a view. Nothing was pictured."* (b) `2713, 7571`: *"A picture of 1 element(s) ... Left out of the frame: 7571 has no extent in the model."* - the screen alone, as IV2, no circles. **A connector has no bounding box, so it is never framed and never kept shown** - the row's second outcome, as it allows; never an empty picture | **PASS** |
| IV5 | 2020 | (a) Skylight, before 1,872 elements, 9 forms, 10 views (1 3D); the Glass solid alone, IP2's call: *"A picture of 1 element(s) in GIP M_Skylight-Pyramid ..."* - IP2's picture: the skylight close up from above, brown curb, sloped glass, blue frame, on a square-cut slab of host roof. (b) *Heron Capture Test*, `392168,392170,392174,378117`: *"A picture of 3 element(s) in Heron Capture Test (Revit 2020, session 65912), in a temporary 3D view, 1000 px wide. Left out of the frame: 378117 is a datum (Levels). The temporary view is gone - Revit rolled it back. Nothing was changed."* - IP6's words; the picture again mostly the slab over the ducts ([row 5b-1328](../fragment-issues/section-5b-rows-1326-1350.md)), drawn low and right in the frame | **PASS** |
| IV6 | 2020 | CCTV copy after IV2 to IV4: 111 forms, 6,398 elements, 9 views (2 3D), Undo disabled. Skylight after IV5 (a): 9 forms, 1,872 elements, 10 views. Project after IV5 (b): 21,317 elements - IP5's number - 140 views (11 3D), Undo disabled with it in front | **PASS** |
| IV7 | 2024, 2027 | Not run - not needed to close the row. The add-in carrying this change is deployed on both, stamped `0.1.0+abcabf73` | **NOT RUN** |

**Row 5b-1327 closes** on IV0, IV2 to IV6 here and the first run's IV1 records. Nothing to sign: `capture_view`
is the add-in's own. **Seen beside the rows, not a new row:** IV5 (b)'s picture sits low and right in its frame
with empty space above and left - that call's box reaches the slab over the ducts (5b-1328), and a project is
pictured by code this change never reaches, so it is that row's, not this one's; no earlier picture of the same
call was kept to compare it with.

**Revit 2024, 2026-12-28: IV7 FAILED** in another scratch family. The connectors are not hidden there, and the picture is fitted to
them. Repaired in code, not tested in Revit: [row 5b-2610](../fragment-issues/row-5b-2610.md). [Group UW](group-uw.md) takes IV7's
place, and Revit 2020 is asked again there.

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit (J10, issue #987). Nothing here was run.* IV7 - *not needed to close the row.* Chat runs; `capture_view` is the add-in's own.

On **Revit 2024**, then **2027**: open a scratch COPY of `IO7 scratch - CCTV Monitor 24 Inch.rfa` (`%TEMP%\heron-work\group-ip`) - opening it upgrades it; never the 2020 original. Read the screen's and one connector's ids with Manage > IDs of Selection (they may differ from 2713 and 7571 after the upgrade). Then:

1. *"Show me a picture of element `<the screen's id>`"* (IV2) - **pass:** the screen fills the frame, no green circle or blue marker anywhere.
2. *"Show me a picture of element `<a connector's id>`"* (IV4 a) - **pass:** never an empty picture: the connector framed with its symbol, or left out with words saying why.

**Fail:** connector circles over the screen, or an empty picture. Write each as a row `IV7 | 2024` / `IV7 | 2027` in the results table above.
