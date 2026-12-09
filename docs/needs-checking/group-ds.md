# Needs checking — Group DS

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DS - widenings of DRAFT cards: grid intersections, unenclosed areas, face hosting found by a ray and on links, tray and conduit connectors, material assets, CAD coordinates, distances within a radius, filters of several rules, and ordering by position (2026-10-13)

**Tracked as GitHub issue [#993](https://github.com/Ajmalpshaik/Heron-AI/issues/993) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

The gap fill's first batch of widenings (`work-notes/plans/gap-fill-2026-10-12.md` *(retired 2026-12-04, row 5b-2146 - its rules in the `heron-fragment-author` agent, its limits in [52](../52-revit-ribbon-coverage.md#the-api-cannot-do-it-or-needs-another-api))*):
jobs Heron did in part, finished by widening a card that was DRAFT already - so no PROVEN card's proof went stale.

**What changed - ten widenings and one new card.** `LIST_GRIDS` v3: `withIntersections`, where each two grids
cross, in millimetres - the points a column at every grid intersection goes on. `SELECT_UNENCLOSED_ROOMS` v3:
`includeAreas`. `PLACE_FAMILY_ON_FACE` v2: finds the face itself - each point looks up, down or across through a
3D view - and hosts on a loaded link's face too; version 1 took face references no request can carry, and refused
linked faces on a belief never measured. `ADD_FAMILY_CONNECTOR` v4: cable tray and conduit. `LIST_MATERIALS` v2:
`withAssets`, each physical and thermal asset's numbers as Revit formats them. `EXTRACT_CAD_CURVES` v2: `listOnly`,
the segments' coordinates with nothing drawn. `FIND_NEAREST_ELEMENTS` v2: `withinMm`, everything within a distance,
nearest first. `CREATE_VIEW_FILTER` v2: `moreRules` and `combine`, several rules matched all or any.
`MOVE_ANNOTATION` v2: `arrange`, a set of tags, text notes or dimensions lined up or spread evenly in their view.
`COMBINE_FAMILY_FORMS` v2: `forms` "list" says every combination in the family, "separate <ids>" takes named ones
apart - words in the value it already took, so no family build's call changes.
**New:** `ORDER_ELEMENTS_BY_POSITION` (FRG-SEL-038): the order a numbering should follow - left to right, reading,
clockwise, along a line, level by level - handed on to `RENUMBER_SEQUENTIAL`, which by design decides none.

**Measured without Revit, 2026-10-13.** Every Revit API member was read off `RevitAPI.xml` for all eight
releases (Revit 2026 changed how two curves intersect; `LIST_GRIDS` takes each release's own call); every fragment
compiles on every release it declares, all eight run; the job file reads `4 WOULD RUN` and the two job files that
gained `withinMm` read as they did. **Nothing below has run in Revit.**

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DS1** | Arrange on **Revit 2024**: the two scratch projects the header of [`gap-fill-widenings-2026-10-13.yaml`](../../tools/jobs/gap-fill-widenings-2026-10-13.yaml) describes; then `python tools/batch-prove.py` on it, the face-based type filled | six intersections A/1 to B/3; the doors in reading order; the stray area unenclosed; two downlights hosted on the ceiling, nothing from the negative |
| **DS2** | `PLACE_FAMILY_ON_FACE` with the ceiling in a loaded architectural **link**, searchLinks true | hosted on the linked ceiling - or Revit's refusal named per point. **This settles what version 1 only believed** |
| **DS3** | A Cable Tray Fittings family: `ADD_FAMILY_CONNECTOR` system "Cable Tray", two size parameters; a Conduit Fittings family, "Conduit", one | a tray connector sized by both and a conduit connector by its diameter, each read back and following a FLEX_FAMILY resize **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 10.** `ADD_FAMILY_CONNECTOR` moved on since this check was written. PROVEN at version 10 (2026-11-30); the Cable Tray and Conduit size-parameter cases named here were not part of a recorded proof. |
| **DS4** | `LIST_MATERIALS` withAssets true on a project whose Concrete has physical and thermal assets | the density and conductivity on Concrete's line, the same as Properties shows **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7.** `LIST_MATERIALS` moved on since this check was written. PROVEN at version 7 (2026-11-13); the physical and thermal assets case was not recorded. |
| **DS5** | `EXTRACT_CAD_CURVES` listOnly true on a DWG's grid layer | the segments in millimetres, against the DWG opened in CAD; nothing drawn |
| **DS6** | `FIND_NEAREST_ELEMENTS` withinMm 3000, terminals to lights | every light within 3 m of each terminal, nearest first, read against a measured plan |
| **DS7** | `CREATE_VIEW_FILTER` with moreRules "Comments contains L2", combine and, then or | the filter's rules in Visibility/Graphics match the two runs **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `CREATE_VIEW_FILTER` moved on since this check was written. PROVEN at version 6 (2026-11-24, Revit 2024); the `moreRules` and/or case was not recorded. |
| **DS10** | `MOVE_ANNOTATION` arrange "align left", then "spread down", on four ragged text notes in a plan | lined up on the leftmost, then evenly spaced, each read back within 1 mm |
| **DS11** | A family with a solid cut by a void: `COMBINE_FAMILY_FORMS` forms "list", then "separate" and the solid's id | the one combination and its two forms; then both forms standing alone, the hole gone, both still in the family |
| **DS8** | The rest on **Revit 2020** and **2027** | the same answers; on 2027 the intersections come from the newer call. Compiled on every declared release; what Revit DOES was measured on none |
| ~~**DS9**~~ | The signatures, on the owner's word only, after the rows above | `python brain/heron_validate.py accept <fragment> --by "Ajmal PS"` for each **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Every card this group named is PROVEN on main with its own proof block: `list-grids`, `select-unenclosed-rooms`, `place-family-on-face`, `extract-cad-curves` and `find-nearest-elements` (2026-10-18 and 10-21), `add-family-connector` (version 10, 2026-11-30), `list-materials` (version 7), `create-view-filter` (version 6), `move-annotation` and `combine-family-forms`. |

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit (J11, issue #993). Nothing here has been run; no result is claimed.*
Every card this group names is PROVEN on `main` except `add-family-connector`, which is DRAFT at version 11
(2026-12-09) and waits on [Group ST](group-st.md). So DS1 and DS8 are release proofs (D-131) and the rest are
looks in Revit. Ask to Keep **on** for the chat rows, on a scratch copy only. File:
[`ds-ready-revit2024-2026-12-09.yaml`](../../tools/jobs/ds-ready-revit2024-2026-12-09.yaml).

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| DS1 | Make the two projects the file's header names, on Revit 2024. `python tools/batch-prove.py tools/jobs/ds-ready-revit2024-2026-12-09.yaml --release 2024 --session <pid>`; `review <fragment>@2024` for each | the report; the model afterwards | 4 `PASS`: six intersections A/1 to B/3; the doors in reading order; the stray area unenclosed; two *Heron Face Disc* hosted on the ceiling, nothing from the negative; nothing left in the model | any other verdict; anything left (BD1) |
| DS2 | Link an architectural model holding a ceiling (Revit link, loaded). *"Place Heron Face Disc on the linked ceiling's face at 2000,2000,2000 and 4000,2000,2000, looking up from the 3D view, search links."* - **Keep** | 3D; the instance's Host in Properties | hosted on the linked ceiling - or Revit's refusal named per point. **This settles what version 1 only believed** | placed unhosted, or a refusal with no reason |
| DS3 | **After Group ST signs `add-family-connector` version 11.** A Cable Tray Fittings family with two Length parameters: *"Add a Cable Tray connector on the end face of this form, sized by Tray Width and Tray Height."* - **Keep**; a Conduit Fittings family: *"Add a Conduit connector ... sized by Conduit Dia."* - **Keep**; then *"Flex this family: Tray Width 300."* | the connector's Properties; the answer | a tray connector sized by both, a conduit connector by its diameter, each read back and following the flex | a size not tied, or a refusal naming the system |
| DS4 | On a project whose Concrete has physical and thermal assets: *"List the materials with their physical and thermal assets."* | Concrete's line vs Manage > Materials > Physical / Thermal tabs | density and conductivity the same as the dialog shows | a number different or missing |
| DS5 | A DWG with a grid layer imported: *"List the line coordinates on layer <grid layer> of <import name>, draw nothing."* | the answer vs the DWG opened in CAD | the segments in millimetres, matching CAD; nothing drawn | lines drawn, or coordinates off |
| DS6 | Select the air terminals: *"Find every light fixture within 3000 mm of each selected terminal, nearest first."* | the answer vs a measured plan | every light within 3 m, nearest first | a light within 3 m missing, or one beyond it listed |
| DS7 | Select a view: *"Make a view filter on Walls where Comments contains L1 and Comments contains L2, combine with and."* - **Keep**; then the same with *or* - **Keep** | Visibility/Graphics > Filters > Edit/New for each | the two rules, joined by AND, then by OR | one rule only, or the wrong joiner |
| DS10 | Four ragged text notes in a plan, selected: *"Align these text notes left."* - **Keep**; *"Spread them down evenly."* - **Keep** | the notes; a dimension between them | lined up on the leftmost, then evenly spaced, each within 1 mm | a note moved sideways in the spread, or spacing off by more than 1 mm |
| DS11 | A family with a solid cut by a void: *"List the combinations of forms in this family."*; then *"Separate the forms of combination <the solid's id>."* - **Keep** | the family in 3D | the one combination and its two forms; then both standing alone, the hole gone, both still in the family | a form deleted, or the hole still there |
| DS8 | Revit 2027: `... --release 2027 --session <pid>` (same file), `review <fragment>@2027`. Revit 2020 is these four cards' proof release - nothing to run. DS2 to DS7, DS10 and DS11 again on 2020 and 2027 by the chat sentences above | the report; the same looks | the same answers; on 2027 the intersections from the newer call | any difference - record it |

### 2026-10-15 - DS7: `CREATE_VIEW_FILTER` version 3 ran on Revit 2020; signature owed

Version 2 could never reach Revit: its `parameterId` was an ElementId the add-in binds by no name
([FRAGMENT-ISSUES 5b-191](../FRAGMENT-ISSUES.md#)), so DS7 could not be run as written. Version 3 is the
same card edited ([row 5b-479](../FRAGMENT-ISSUES.md#)): `parameterName`, typed as Revit shows it, and a
`matchValue` that may lead with the Filters dialog's operator, *"does not contain Level 1"*. Its rule
factories are found by reflection, so no `#if` is left. Compiled on all eight releases.

Run on the owner's PC, **Revit 2020, session 25244**, in "Project2" - a new, unsaved project from the
Systems template, opened that day for the other view-filter proofs. "Project1", named for this, had
been closed. `python tools/batch-prove.py tools/jobs/create-view-filter-project2-revit2020-2026-10-15.yaml`:

- **PASS.** Levels, `parameterName` Name, `matchValue` *does not contain Level 1*, red, on `{3D}` -
  `created` id 918728 (rolled back). With `parameterName` System Classification - refused, *"no parameter
  the filter's categories share is called "System Classification" - nothing was made"*, `created` null.
- **Second route.** The positive run once more KEPT (`fragment --in Project2 create-view-filter --write
  --apply`, id 918729). `REPORT_VIEW_FILTERS` on `{3D}`, which carried no filter before, then showed
  *HERON PROOF CVF Levels*: Visibility ON, lines and foreground patterns 255,0,0, projection and cut,
  and the project's filters went from 10 to 11. `TEST_VIEW_FILTER_MATCH` on both levels: matched Level 2
  only. The kept filter is still in Project2, which is unsaved.
- **Still open in DS7:** `moreRules` with `combine` and, then or. **DS8 for this card:** Revit 2021 to
  2027 - on 2023 and later the two-argument factory is taken, and whether it ignores capitals is not
  measured. **DS9 for this card:** the signature -
  `python brain/heron_validate.py accept create-view-filter --by "Ajmal PS"`, run in the worktree that
  holds the draft, then `heron-status: PROVEN`.
- **Signed by Ajmal PS the same day** (fingerprint 266666b41263c99c) and set to `heron-status: PROVEN`
  on his yes. DS7's `moreRules` half and DS8 for this card stay open.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `LIST_GRIDS` reads PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS, 2026-10-18, on
PHASES RAN AGAINST DIFFERENT DOCUMENTS: Project2, Family1 - active was Project2, Revit 2020, session 13520. So where
this page calls a card named here DRAFT, or says nothing has run in Revit, that was true when it was written and is
out of date as a statement about the card. Whether DS1 to DS11 were what that proof ran is NOT sorted here: for the
owner.
