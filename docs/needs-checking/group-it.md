# Needs checking — Group IT

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group IT - a selection that refuses a mode it does not know, takes the whole model when no view is named, and knows a connector by its name: `SELECT_BY_PARAMETER_VALUE` v3, `SELECT_BY_CATEGORIES` v3, `SELECT_OPENINGS` v3, the binder's absent View and category aliases (2026-10-22)

**Tracked as GitHub issue [#992](https://github.com/Ajmalpshaik/Heron-AI/issues/992) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `select-by-categories` was merged into `filter-elements-by-category` on 2026-11-01 (commit d0d7ca68, #777) and is DEPRECATED, so its run name no longer works; `filter-elements-by-category` is PROVEN at version 7 (2026-11-16, Heron OC Tags, Revit 2024) and `select-openings` at version 3 (2026-11-02). `create-line` was retired into `draw-family-detail-lines`. Every run in this group that names `SELECT_BY_CATEGORIES` is asked again of the live card.

From rows [5b-1319, 5b-1320 and 5b-1321](../fragment-issues/section-5b-rows-401-425.md). All three were seen on
Revit 2020 (session 78736) on 2026-10-22, in a chat building a nested floor-drain family: `matchMode=exact`
widened a selection that fed a delete to two reference planes, the plumbing fixtures could not be asked for
without naming a view, and a connector could only be named `OST_ConnectorElem`. None lost anything - the wider
selection was read before the delete. All three fixed the same day with no Revit:

| What | Where | What changed |
|---|---|---|
| `SELECT_BY_PARAMETER_VALUE` v3 | [`select-by-parameter-value`](../../brain/fragments/select-by-parameter-value/fragment.yaml) | READ. A `matchMode` the code does not know is refused before anything is scanned, naming contains, equals, begins, ends, notcontains and notequals; `exact` and `is` are read as equals. Version 2 fell through to contains in silence (5b-1319) |
| `SELECT_BY_CATEGORIES` v3, `SELECT_OPENINGS` v3 | [`select-by-categories`](../../brain/fragments/select-by-categories/fragment.yaml), [`select-openings`](../../brain/fragments/select-openings/fragment.yaml) | READ. `inViewOnly` is marked `optional: true`: left out, or given empty, it binds null - the whole model, which the code always read null as; a view named still narrows. Their code is unchanged, so each `proof-held:` says why the card is DRAFT (5b-1320) |
| The binder, an absent View | [`HeronBindingNote.cs`](../../revit/Heron.Revit.Addin/HeronBindingNote.cs), [`RevitFragment.cs`](../../revit/Heron.Revit.Addin/RevitFragment.cs), [`heron_fragment.py`](../../brain/heron_fragment.py) | `AbsentValue` binds an absent View marked optional to null; `EmptyMeansAbsent` reads a value given empty as absent, asked before the text is converted, wherever the card says what absent means. `CREATE_LINE`'s optional view, row 5b-227's case, binds null through the same rule; the Python mirror says the same, so the server no longer hands the call back for want of a view (5b-1320) |
| The binder, category names | [`RevitFragment.cs`](../../revit/Heron.Revit.Addin/RevitFragment.cs) | `CategoryAliases`: "Connector Elements", "Connectors" and "Connector" bind `OST_ConnectorElem`, whatever the capitals - asked after the name Revit shows and before the "OST_" guess, so every name that bound before binds the same value. No other name was added: nothing measured asks for one (5b-1321) |

**What is done and what is not.** [`tests/test_binding_note.py`](../../tests/test_binding_note.py) builds its host
and proves every absent and empty case - 9 of its checks were red on main's code, including the one that
held an optional View refused by name; [`tests/test_category_by_name.py`](../../tests/test_category_by_name.py)
reads the table and its place in the order - 8 new checks, red on main's code. The library compiles for
2020 to 2027 (`tools/check-fragments-compile.py`, 2026-10-22), the add-in builds for 2020
(`tools/check-compile.py 2020`, every project) and every Revit member it calls exists in every release
(`tools/check-api-surface.py`) - `OST_ConnectorElem` is in the 2020 and 2024 reference assemblies, read by
reflection on the owner's PC. **Nothing here has run in Revit.** The three cards are DRAFT, and a DRAFT
read still runs and says DRAFT, so none of the three tools is lost until the rows below are signed.

**What to restart.** IT0 to IT3 need nothing restarted - a fragment's C# is read live. IT4 to IT10 need the
add-in **built and deployed for Revit 2020 and Revit restarted** (the binder is in the add-in), and the
**Claude app restarted** (the server's mirror in `heron_fragment.py`; with the old one the call is handed
back for want of a view before Revit is asked, which reads like the fault unfixed).

**The models.** For IT0 to IT3 and IT9 to IT10, the floor-drain family of 2026-10-22 as it stands, or a
new family from Revit 2020's *Metric Generic Model.rft* with two reference planes named *Outlet Port* and
*Outlet Port Bore* (`CREATE_REFERENCE_PLANES`) and one connector on a face (`ADD_FAMILY_CONNECTOR`). For
IT4 to IT8, a project: Project2 on Revit 2020, as the 2026-10-18 proof of `SELECT_BY_CATEGORIES` used, with
a plan that draws fewer of a category than the model holds, and an opening or two. Run every row on
**Revit 2020**, then IT4 and IT9 again on the newest Revit on the PC.

| # | Run | Look for |
|---|---|---|
| ~~**IT0**~~ | Negative FIRST. SELECT_BY_PARAMETER_VALUE with parameterName=Name matchText=Outlet Port… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Refused "matchMode 'exactly' is not a way of matching this knows, so NOTHING was scanned. |
| ~~**IT1**~~ | The fault's own case. The same with `matchMode=exact` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `elements` 1 - Outlet Port alone - and the finding "1 of N scanned element(s) match Name… |
| ~~**IT2**~~ | `matchMode=is`, then `matchMode=EXACT` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The same answer as IT1, both times Struck 2026-11-13: PASSED - the verdict is in this… |
| ~~**IT3**~~ | `matchMode=contains` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | 2 - both planes, asked for by name; the finding reads `contains` Struck 2026-11-13… |
| **IT4** | *5b-1320's own case, add-in rebuilt.* `SELECT_BY_CATEGORIES` with `categories=Plumbing Fixtures includeLinks=false` and `inViewOnly` LEFT OUT, in the project | Runs. `found` is the whole model's count - compare a schedule of Plumbing Fixtures - and the binding note reads *"inViewOnly not given - null (optional)"* **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-categories` (retired into `filter-elements-by-category`) moved on since this check was written. The proof is a general Revit 2024 case; this item's `inViewOnly` or connector case was not run on it. |
| **IT5** | The same with `inViewOnly=` and nothing after it | The same count; the note reads *"inViewOnly given empty - null (optional)"* **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-categories` (retired into `filter-elements-by-category`) moved on since this check was written. The proof is a general Revit 2024 case; this item's `inViewOnly` or connector case was not run on it. |
| **IT6** | The same with `inViewOnly=FloorPlan: Level 1` - a plan that draws only some of them | Fewer than IT4: a view named still narrows, as version 2's proof measured **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-categories` (retired into `filter-elements-by-category`) moved on since this check was written. The proof is a general Revit 2024 case; this item's `inViewOnly` or connector case was not run on it. |
| **IT7** | *Negative.* `inViewOnly=No Such View` | Refused *"No view called "No Such View" ..."* - optional lets the view be left out, never lets a wrong name mean the whole model **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-categories` (retired into `filter-elements-by-category`) moved on since this check was written. The proof is a general Revit 2024 case; this item's `inViewOnly` or connector case was not run on it. |
| **IT8** | `SELECT_OPENINGS` with `inViewOnly` left out, then empty, in the project; then `CREATE_LINE` through `revit_change` with no `view`, `asDetail=false` and one pair of points (Discard it at Revit's question), and once more with `asDetail=true` and no `view` | Openings: the whole model's count both times, the note as IT4 and IT5. The model line: one drawn, `refused` empty. The detail line: nothing drawn, `refused` reading *"a detail line has to be drawn in a view, and no view was given"* - the code's own words, reached for the first time **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3 of `select-openings`.** `select-by-categories`, `create-line` (retired) and `select-openings` moved on since this check was written. `create-line` was retired into `draw-family-detail-lines`; run the `inViewOnly` left-out case on the live names. |
| **IT9** | *5b-1321's own case, add-in rebuilt.* In the family: `SELECT_BY_CATEGORIES` with `categories=Connector Elements includeLinks=false`, no view; then `categories=Connectors`; then `categories=connector` | Each binds - never *"is not a category Revit knows"* - and `found` is the family's connector count, each time **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-categories` (retired into `filter-elements-by-category`) moved on since this check was written. The proof is a general Revit 2024 case; this item's `inViewOnly` or connector case was not run on it. |
| **IT10** | *Negative.* `categories=Connector Thing` | Refused *""Connector Thing" is not a category Revit knows. Type what Visibility/Graphics shows ..."* - the table adds three words and nothing else **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-categories` (retired into `filter-elements-by-category`) moved on since this check was written. The proof is a general Revit 2024 case; this item's `inViewOnly` or connector case was not run on it. |

### Ready to run (2026-12-09)

**Written 2026-12-09 in a cloud session with no Revit - nothing below has been run, and no result is claimed.**
Every run names the LIVE card: `filter-elements-by-category` (version 7, PROVEN) for `SELECT_BY_CATEGORIES`,
`select-openings` (version 3, PROVEN) and `draw-family-detail-lines` (version 3, PROVEN, `lineKind` model or detail in a
project) for `CREATE_LINE`. All PROVEN, so no batch job applies. `C` is `python mcp/client/heron_bridge_client.py`,
from the Heron folder, `HERON_CLIENT_ID=heron-pc`, `--session <pid>` when two Revits are connected. Revit 2020, the
add-in deployed from `main` (any build after 2026-10-22). IT4-IT8 in Project2 (a scratch copy); IT9-IT10 in the
floor-drain family or the Generic Model family this group's models paragraph describes. Then IT4 and IT9 once on the
newest Revit on the PC.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| IT4 | `C fragment --in "Project2" filter-elements-by-category --set "categories=Plumbing Fixtures" --set includeLinks=false` (no `inViewOnly`) | the count; the binding note; a Plumbing Fixtures schedule | the whole model's count, equal to the schedule; note *inViewOnly not given - null (optional)* | a view's count; refused for want of a view |
| IT5 | the same with `--set "inViewOnly="` | count, note | the same count; *inViewOnly given empty - null (optional)* | refused, or 0 |
| IT6 | the same with `--set "inViewOnly=FloorPlan: Level 1"` | count | fewer than IT4 | the same as IT4 |
| IT7 | the same with `--set "inViewOnly=No Such View"` | refusal | refused *No view called "No Such View" ...* | the whole model's count |
| IT8 | `C fragment --in "Project2" select-openings`, then with `--set "inViewOnly="`. Then `C fragment --in "Project2" draw-family-detail-lines --set lineKind=model --set "shapes=path 0,0; 1000,0" --set subcategory=none --write`; then the same with `lineKind=detail` and no `view` | counts; `created`, `refused` | openings: the whole model both times, notes as IT4 and IT5. Model line: one drawn, `refused` empty (rolled back). Detail line: nothing drawn, refused naming that a detail line needs a view | a detail line drawn with no view |
| IT9 | In the family: `C fragment filter-elements-by-category --set "categories=Connector Elements" --set includeLinks=false`; then `categories=Connectors`; then `categories=connector` | `found` | each binds, `found` = the family's connector count each time | *is not a category Revit knows* |
| IT10 | the same with `--set "categories=Connector Thing"` | refusal | refused *"Connector Thing" is not a category Revit knows. Type what Visibility/Graphics shows ...* | it binds |

**Then sign** `select-by-parameter-value` version 3 on IT1 with IT0's negative, after IT2 and IT3 have
passed; `select-by-categories` version 3 on IT4 with IT7's negative, after IT5 and IT6; `select-openings`
version 3 on IT8's two runs with IT7's shape as its negative. Row 5b-1321 closes on IT9 and IT10, and row
5b-227's View case on IT8's line - both are the binder's, with no card to sign. A row that fails reopens its
row; nothing in a row changes to make it pass.

### Results - 2026-10-28, the owner's laptop: Revit 2020, session 33972 - IT0 to IT3 (`select-by-parameter-value` version 3)

**Run on a real project instead of the floor-drain family, and why.** The rows above are written against a
scratch family with planes named *Outlet Port* and *Outlet Port Bore* - a value that is a strict PREFIX of
another, which is what version 2 got wrong. The owner's project **4355-BHVD-3D-21S10-BL001A** (Revit 2020, 7
links, read only) has that shape already: its grids are named 1, 3 ... 10, 11, so "1" is a strict prefix of
"10" and "11". Arranging it there needed no new document - switching documents with the owner's real project
open was the thing avoided. Every run `validate`, `--in 4355-BHVD-3D-21S10-BL001A`, the negative a needle no
grid carries (`matchText=ZZZNOTHINGHERE`); add-in at 7bb93bca.

| # | Ran | Came back |
|---|---|---|
| IT0 | `matchMode=exactly` | **PASS.** Refused before scanning, both legs: *"matchMode 'exactly' is not a way of matching this knows, so NOTHING was scanned. Use contains, equals (or exact, is), begins, ends, notcontains or notequals"* |
| IT1 | `matchMode=exact`, `matchText=1`, `categories=Grids` (batch-prove) | **PASS.** `elements 1 item(s) [1]`, `mode equals`, *"1 of 15 scanned element(s) match Name equals '1'"* - grid 1 alone, never 10 or 11. Negative: `elements 0`, *"0 of 15 ... equals 'ZZZNOTHINGHERE'"* |
| IT2 | `matchMode=is`, then `matchMode=EXACT` | **PASS**, both: the same as IT1 - `elements 1 item(s) [1]`, `mode equals`; negatives 0 |
| IT3 | `matchMode=contains` | **PASS.** `elements 3 item(s) [1, 10, 11]`, `mode contains`, *"3 of 15 ... contains '1'"* - the widening exact must not do |
| IT-L | *Added on the owner's word: "maybe linked grid also".* IT1 with `includeLinks=True` | **PASS.** Host `elements 1 item(s) [1]`; `linksSearched 7`; `linkedMatches` *"7 link(s) read: 6 match(es), NOT selected"*, per link e.g. *"4355-AA3D-21S10-BL001A: 0 of 42 match"*, *"4355-BB3D-21S10-BL001A: 1 of 16 match"*; `nestedLinks 36` counted, not read. Negative: host 0, *"7 link(s) read: 0 match(es)"*. Nothing from a link was selected |

IT1's record is `brain/proof-drafts/runs/select-by-parameter-value.json`; the draft waits for the owner's
signature. IT4 to IT10 belong to the other two cards and the binder, and were not run here.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SELECT_BY_PARAMETER_VALUE` reads PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS,
2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 33624. `SELECT_OPENINGS` reads PROVEN on its card, at
version 3 - its `proof` block is signed by Ajmal PS, 2026-11-02, on PHASES RAN AGAINST DIFFERENT DOCUMENTS: P1102
ARCH, P1102 Family - active was P1102 ARCH, Revit 2020, session 59096. Of the other cards this group names:
`SELECT_BY_CATEGORIES` is DEPRECATED, superseded by `FILTER_ELEMENTS_BY_CATEGORY`. So where this page calls a card
named here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a
statement about the card. Whether IT0 to IT10 were what that proof ran is NOT sorted here: for the owner.
