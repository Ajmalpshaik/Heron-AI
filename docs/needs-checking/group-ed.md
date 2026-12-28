# Needs checking — Group ED

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-15 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group ED - a view's whole Visibility/Graphics read back: `REPORT_CATEGORY_OVERRIDES` and `AUDIT_VIEW_FILTERS` version 2 (2026-10-15)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `report-category-overrides` moved from version 1 to version 6 and is DRAFT (its last proof is the version 3 run of 2026-11-02, Project2, Revit 2024). `audit-view-filters` was merged into `report-view-filters` on 2026-11-01 (commit d0d7ca68, #777) and is DEPRECATED; `report-view-filters` is PROVEN at version 6 (2026-11-26, Night Rig 1126, Revit 2020). ED6 asks what Revit does and is not tied to a card version.

Found 2026-10-15 when the owner asked Heron to study the Visibility/Graphics of a plan in a real HVAC
project on Revit 2020 ([row 5b-480](../fragment-issues/section-5b-rows-476-500.md)). Two existing reads
were widened, each by an **optional bool**, so every caller and job file written before stays as it was:

- [`REPORT_CATEGORY_OVERRIDES`](../../brain/fragments/report-category-overrides/fragment.yaml) (FRG-VIEW-051)
  version 2 - `allCategories` true leaves `modelCategoryList`, `subCategoryList`, `annotationCategoryList`
  and `elementOverrideList`, one string each.
- [`AUDIT_VIEW_FILTERS`](../../brain/fragments/audit-view-filters/fragment.yaml) (FRG-VIEW-078) version 2 -
  `everyFilter` true leaves `filterList`, every filter in priority order with its rule, categories, catches
  and override.

Both cards are **DRAFT**: the change made version 1's proofs stale, and `check-signatures` lists them under
STALE. Both compile for all eight releases, 2020 to 2027.

**Already run, read only, and NOT a proof.** On 2026-10-15 both were run from this branch's source through
`mcp/client/heron_bridge_client.py fragment` (`run_fragment_read`, no transaction) on the real project's
Ground Floor HVAC Airducts plan, Revit 2020, session 25244. `REPORT_CATEGORY_OVERRIDES` with `allCategories`:
85 model categories rows of the dialog, 12 hidden, 77 overridden, 520 sub-category rows, 2 annotation rows,
no per-element override - the same 85 / 12 / 77 a scratch probe outside the repository counted, plus two
annotation sub-categories the probe never walked. `AUDIT_VIEW_FILTERS` with `everyFilter`: all 21 filters,
an inverse rule written `NOT ... contains`, a filter with no rule read as every element of its categories.
**With each flag left out, both answered line for line what `main`'s code answered on the same view**, the
only additions the empty new strings and the flag reading `false`. It is a real project, not a test model,
so no value from it is in this repository and none of it can be signed: D-30 wants the arranged model below.

### The test project - one for the whole group

**"Heron VG Study Test"**, a new project from the default **Mechanical** metric template (it carries the Supply Air and Return Air duct systems), Revit 2020 (any release
2020 to 2027 will do), saved under that name, and a second project **"Heron VG Study Link"**:

| Part | What to model | Used by |
|---|---|---|
| *link* | "Heron VG Study Link": four walls on Level 1 making a 10 x 8 m room, one door. Saved, then linked into "Heron VG Study Test" Origin to Origin. **The test project has no wall of its own** - that is the case version 1 could not see | ED1, ED3 |
| *view* | In "Heron VG Study Test", "FloorPlan: Level 1" with **no view template**. Visibility/Graphics, Model Categories: **Walls** projection lines colour 128,128,128 weight 1 and Halftone; **Doors** unticked (hidden); one sub-category of **Ducts** (expand the row - Center Line, Drop or Rise, whichever the release has) projection lines colour 255,0,0; Annotation Categories: **Reference Planes** unticked | ED1, ED3 |
| *ducts* | Three rectangular ducts on Level 1, drawn in that plan: two on a **Supply Air** system, one on a **Return Air** system. Comments `A` on one Supply duct, nothing on the others. Select the two Supply ducts, Override Graphics in View > By Element, projection lines colour 0,0,255 | ED1, ED2, ED3 |
| *filters* | Four filters made in Manage > Filters, all on category Ducts, applied to that plan in this order: **Heron VG Supply** (System Classification equals Supply Air) projection lines colour 0,0,255 weight 5; **Heron VG Not Return** (System Classification does not contain `Return`) Halftone; **Heron VG Nothing** (Comments equals `HERON NO SUCH VALUE`) projection lines colour 255,0,0; **Heron VG Or** - one OR rule set, Comments equals `A` OR Comments equals `B` - with its **Visibility unticked** | ED2, ED3 |
| *plain* | "FloorPlan: Level 2" with nothing overridden, no filter and no view template | ED3 |

| # | Run | Look for |
|---|---|---|
| **ED1** | `python tools/batch-prove.py tools/jobs/report-category-overrides-all-categories-2026-10-15.yaml`, then read [`brain/proof-drafts/report-category-overrides.yaml`](../../brain/proof-drafts/README.md), `python brain/heron_validate.py accept report-category-overrides --by "Ajmal PS"` and set `heron-status: PROVEN` | positive (`allCategories` true): **Walls in `modelCategoryList` with colour 128,128,128, weight 1 and halftone and NO "in view" count** - the host has no wall - while `overrideList` does not name Walls; Doors `HIDDEN`; the Ducts sub-category in `subCategoryList` with 255,0,0; Reference Planes `HIDDEN` in `annotationCategoryList`; `elementOverrideList` one group, `2 x Ducts: projection lines colour 0,0,255`, with both ids. Negative (`allCategories` false, the same view): the four strings **empty**, and `findings`, `overriddenCategories` and `overrideList` what version 1 gave **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6 (DRAFT).** `REPORT_CATEGORY_OVERRIDES` moved on since this check was written. Run this item on version 6. |
| **ED2** | In the chat, the ED1 model in front and Level 1 open: *"Report the view filters on Level 1, full detail."* - the live card, `report-view-filters`, as the *Ready to run* block below says (changed 2026-12-27; it named the job of the retired card, whose switch was `everyFilter`) | positive (`everyFilter` true): four rows in the order the Filters tab lists them (on 2020 the heading says that release cannot give the order - compare by hand); Heron VG Supply catching **2**; Heron VG Not Return's rule **`NOT System Classification contains 'Return'`** - never plain `contains` - catching **2**; Heron VG Nothing **catches 0**; Heron VG Or's rule **bracketed with OR**, `Visibility OFF`. Negative (`everyFilter` false): `filterList` **empty** and the rest version 1's **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6 of `report-view-filters`.** `AUDIT_VIEW_FILTERS` (retired into `REPORT_VIEW_FILTERS`) moved on since this check was written. Run it as `report-view-filters`; the `audit-view-filters` run name no longer exists. |
| **ED3** | By hand, the same model, through `revit_read` | the second route: open Visibility/Graphics on Level 1 and read each row of ED1 and ED2 against the dialog - Model Categories, Annotation Categories, Filters. Then `REPORT_CATEGORY_OVERRIDES` with `allCategories` true on **Level 2**: only categories with host elements listed, each `V/G: no override`, and 0 sub-category and 0 annotation rows - **a version that read every Visible tick as set would list every category**. Then a sheet as the view: version 1's "does not accept graphic overrides" and every new string empty **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `REPORT_CATEGORY_OVERRIDES` and `REPORT_VIEW_FILTERS` moved on since this check was written. Both cards moved on; the by-eye reading is of the new versions. |
| **ED4** | **Record, do not assume:** Heron VG Or's `catches` with its Visibility unticked | the count reads **0 or 1**. `filterList` calls a count "host element(s) drawn here"; if a view-scoped collector still counts an element a hidden filter hides, that wording is wrong for a HIDDEN filter and is to be fixed - write the number in [row 5b-480](../fragment-issues/section-5b-rows-476-500.md) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6 of `report-view-filters`.** `AUDIT_VIEW_FILTERS` (retired into `REPORT_VIEW_FILTERS`) moved on since this check was written. The count with Visibility unticked is read by the live card now. |
| **ED5** | Revit 2021 or later (Snowdon Towers Sample HVAC's templated plans will do) | `filterList` in the dialog's order with **Enable Filter** on every row; on a view whose template owns the filters, the heading names the template; on a view whose template owns V/G, `modelCategoryList`'s heading names it too **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 6 of `report-view-filters`.** `AUDIT_VIEW_FILTERS` (retired into `REPORT_VIEW_FILTERS`) moved on since this check was written. The Revit 2021+ reading belongs to the live card. |
| **ED6** | **Two sources disagree - look, do not assume.** The same model's Level 1 plan, the link's Display Settings left By Host View | whether the LINKED walls draw grey 128,128,128 and halftone. [`SET_CATEGORY_GRAPHICS`](../../brain/fragments/set-category-graphics/fragment.yaml)'s routing comment says a category override on a linked job *"greys nothing"*, the host having no walls; the 21S10 plan overrides 77 categories its host draws almost none of, and that is the plan's grey background. Write which is true in [row 5b-480](../fragment-issues/section-5b-rows-476-500.md) - it decides whether `modelCategoryList`'s heading, which says such an override still acts on linked models, stands |

### Ready to run (2026-12-09)

Written by J10 in a cloud session with no Revit - **nothing here has been run.** `report-category-overrides`
is PROVEN at version 6 on Revit 2024 (Snowdon Towers Sample Architectural); `report-view-filters` at version
6 on Revit 2020. Build "Heron VG Study Test" and "Heron VG Study Link" first, as the table above says, on
**Revit 2020**. Both are reads: nothing is changed, no Keep box.

- **ED1 - a job file, proof on another release (2020).**

  ```bash
  python tools/batch-prove.py tools/jobs/report-category-overrides-all-categories-2026-10-15.yaml --release 2020 --dry-run
  python tools/batch-prove.py tools/jobs/report-category-overrides-all-categories-2026-10-15.yaml --release 2020 --session <pid>
  ```

  **Pass:** `PASS`, and in the run record: Walls in `modelCategoryList` grey 128,128,128, weight 1, halftone,
  no "in view" count; Doors HIDDEN; the Ducts sub-category 255,0,0; Reference Planes HIDDEN; one group
  *2 x Ducts: projection lines colour 0,0,255*. Negative: the four strings empty. **Fail:** any other verdict
  or any of those rows missing.
- **ED2 and ED4 - in the chat, "Heron VG Study Test" in front, Level 1 open.** Type: *"Report the view
  filters on Level 1, full detail."* **Pass:** four rows in the Filters-tab order (on 2020 the heading says
  the order cannot be read - compare by hand); Heron VG Supply catching 2; Heron VG Not Return's rule
  *NOT System Classification contains 'Return'* catching 2; Heron VG Nothing catching 0; Heron VG Or
  bracketed with OR, Visibility OFF. **ED4 - write down** Heron VG Or's count (0 or 1) on ED4 and row 5b-480.
- **ED3 - a look against ED1 and ED2.** Open Visibility/Graphics on Level 1 and read each row of ED1 and ED2
  against the Model Categories, Annotation Categories and Filters tabs. Then type: *"Report the category
  overrides of Level 2, all categories."* **Pass:** each listed category says no override, no sub-category
  or annotation rows. Then the same for a sheet: *"does not accept graphic overrides"*. **Fail:** any row
  that differs from the dialog.
- **ED5 - Revit 2024, Snowdon Towers Sample HVAC (a copy).** Open a plan that has a view template. Type:
  *"Report the view filters on this view, full detail"* and *"Report the category overrides of this view, all
  categories."* **Pass:** filters in the dialog's order, Enable Filter on every row, and the heading naming
  the template where the template owns filters or V/G. **Fail:** a template-owned view not named so.
- **ED6 - a look only.** "Heron VG Study Test", Level 1, the link's Display Settings By Host View: do the
  LINKED walls draw grey and halftone? Write yes or no on ED6 and row 5b-480. **Mostly answered by
  [PF4](group-pf.md) on Revit 2024, 2026-12-28:** a category override made in the host did act on a link shown
  By Host View - its walls turned red - so the heading stands and the card's comment is corrected. Whether
  halftone goes the same way was not looked at.
