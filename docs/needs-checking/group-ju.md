# Needs checking — Group JU

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-11-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group JU - the model's 3D geometry as triangles for the Companion's 3D model view: `REPORT_MODEL_GEOMETRY` (2026-11-01)

**Tracked as GitHub issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for by the owner on 2026-11-01: a 3D view of the model in the Heron Companion's Model Dashboard
([docs/40](../40-heron-companion.md) section 21.10 to 21.12; the plan's phase 6), drawn by Heron's own
WebGL renderer. Nothing in Heron handed back geometry a renderer can draw - `heron_retrieve` for *"model
geometry for the dashboard"*, *"show the model in 3D"* and *"3D view of the model in the companion"*
offered `REPORT_ELEMENT_GEOMETRY` (one element's shape in numbers), `CREATE_3D_VIEW` (a new Revit view, a
write) and the dashboard's counts, and the Matcher found nothing for the capability. The geometry walk is
`REPORT_ELEMENT_GEOMETRY`'s and the triangulation `REPORT_GEOMETRY_COMPLEXITY`'s, re-used.

| What | Where | What it does |
|---|---|---|
| `REPORT_MODEL_GEOMETRY` (READ) | [`brain/fragments/report-model-geometry`](../../brain/fragments/report-model-geometry/fragment.yaml) | one JSON string, `geometryJson` format 1: per placed model element, its category and its triangles in metres, the vertices made small by subtracting one `offset` (the middle of what is drawn). Scope: the **active 3D view** - its section box, hidden categories and hidden elements honoured - or, with no 3D view active or `wholeModel` true, the whole model at Coarse. Optional `categories` (BuiltInCategory names, an unknown one refused) and `maxTriangles` (150000 left out, above 500000 refused). Largest elements first; the budget stops the reading and `leftOut` counts what it left. Links, CAD, rooms and spaces are not drawn and `notRead` says how many. A pipe or duct that is only a line at the first detail level is read again at Fine. **Version 2 (2026-11-01):** it watches its own time - an optional `timeLimitSeconds` (40 left out; below 5 or above 55 refused) stops the reading as the budget does, the element being read and every one after it left out, and the JSON gains `stopped`: `"triangles"`, `"time"` or `null`, with a `capped` line *"time: stopped at N s; ..."* for the clock. `format` stays 1 |

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01), and every Revit member it calls was read off the shipped
assemblies of all eight (`tools/api-surface --members`), each with one signature 2020 to 2027. Version 2,
the same day, compiles on all eight too and adds no Revit member: its clock is `Environment.TickCount`,
because a fragment script references mscorlib and not `System.dll`, where `Stopwatch` lives on the .NET
Framework releases (2020 to 2024). **Nothing here has run in Revit.** The card is DRAFT. The brain module that reads the JSON, the Companion panel and
the renderer are the owner's, built beside it on the same branch, and are not part of this group.

**The model - a copy, never a working project.** Revit 2024: a **fresh** copy of
`Snowdon Towers Sample HVAC.rvt` - its building is in its six Revit links, so the host holds the ducts, air
terminals and mechanical equipment. The job file is
[`tools/jobs/report-model-geometry-2026-11-01.yaml`](../../tools/jobs/report-model-geometry-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`. **The fragment reads the active
view of the model in FRONT** - arrange each row by bringing the view named to the front first; `--in` reads
a model without bringing it forward.

| # | Run | Look for |
|---|---|---|
| **JU0** | *Arrange, by hand, saved in the copy.* The Snowdon copy in front. Duplicate `{3D}`, name it `Heron empty box`, turn on its Section Box and drag the box wholly clear of the building - nothing inside it; leave that view active and save | The view in the Project Browser, its box empty on screen |
| ~~**JU1**~~ | The D-30 positive. The job file's leg - wholeModel=true, maxTriangles=20000 - with Heron empty… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `triangles` above 0 and at most 20000; `scope` `"whole model"`, no `active view:` line… |
| **JU2** | *Its negative - the first case to run.* The job file's leg - `wholeModel=false` - the same view active | `triangles` 0; `scope` `"active 3D view 'Heron empty box'"`; `elements` `[]` and `categories` `[]` - **never null** - `offset` `[0,0,0]`, `elementsRead` 0, `noGeometry` 0, `leftOut` 0, `capped` `[]`, `stopped` `null`. Not one of JU1's ids. **FAIL:** any element - the scope fell back to the whole model, or the section box was not honoured |
| **JU3** | *The positive the owner asked for.* `{3D}` active and untouched: `python mcp/client/heron_bridge_client.py fragment report-model-geometry` - nothing set | `triangles` above 0; `scope` `"active 3D view '{3D}'"`; `categories` holds Ducts, Duct Fittings, Air Terminals and Mechanical Equipment, sorted by name; a `links:` line in `notRead` for the links the view shows, and **no** link's element among the ids; an air terminal's `v` plus `offset` lands where its Properties place it, to the millimetre; `stopped` `null` unless a limit was met. Record `triangles`, `elementsRead`, `noGeometry`, `leftOut`, `stopped` and the `findings` line *"Read in N s of the 40 s limit"* |
| **JU4** | *How long it takes.* JU3's time on the reply, then `--set wholeModel=true` with the default budget, timed | Both recorded with their `triangles`, `elementsRead`, `stopped` and `findings`' *"Read in"* seconds - the reply's time less that is the extent pass and the JSON's writing, which the clock cannot cut short. The add-in stops a fragment at `revit.operationTimeoutSeconds` (60 s by default) and a stopped read hands back nothing - the whole model is the case to watch, and the active 3D view with a section box is the way to keep it small |
| **JU5** | *The budget.* `{3D}` active, `--set maxTriangles=2000` | `triangles` at most 2000 and above 0; `leftOut` above 0; `stopped` `"triangles"`; the one `capped` line names 2000 and `leftOut`; the elements drawn are among the longest in the view - equipment and main ducts, not grilles |
| **JU6** | *Pipes and ducts at Coarse.* `{3D}` set to Coarse in its View Control Bar, then JU3 again | Ducts drawn as tubes - with triangles, not in `noGeometry` - and `findings` has the line counting elements that were *only lines at the view's detail level* and were read again at Fine. **If ducts come back in `noGeometry` with no such line, Revit gave a solid at Coarse after all, or gave nothing** - record which, and correct the card's note |
| **JU7** | *No 3D view active.* A floor plan in front (`M1`, or any plan), nothing set | `scope` `"whole model"`; `notRead`'s first line *"active view: '<the plan>' is not a 3D view, so the whole model was read - open a 3D view first to draw only what it shows"*; `triangles` above 0 |
| **JU8** | *One category, capitals wrong on purpose.* `{3D}` active, `--set categories=ost_ductcurves` | `categories` `["Ducts"]` and nothing else; every id a duct; `triangles` below JU3's |
| **JU9** | *The refusals.* `--set categories=OST_Wals`, then `--set maxTriangles=600000` | Both **refused** before anything is read: the first names `'OST_Wals'` and how a category is spelt, the second names the limit of 500000; no `geometryJson` either time |
| **JU10** | *A category the view hides.* `{3D}` with Ducts unticked in its Visibility/Graphics, `--set categories=OST_DuctCurves` | `triangles` 0, `elements` `[]`; `findings` says Ducts (OST_DuctCurves) has nothing in the active 3D view '{3D}'. Tick Ducts back on after |
| **JU11** | *An annotation category, and a category only the link holds.* `{3D}` active, `--set categories=OST_DuctTags`; then `--set wholeModel=true --set categories=OST_Walls` (first check a Walls schedule in the host is empty) | Duct Tags: `triangles` 0, `notRead` *"categories: Duct Tags (OST_DuctTags) is not a model category, so nothing of it is drawn"* - answered, not refused. Walls: `triangles` 0, `findings` says Walls has nothing in the whole model - **the link's walls are never drawn** |
| **JU12** | *What Revit does at the section box, and with temporary hide.* In `{3D}`, a section box cutting through a duct run; then one air terminal hidden with Temporary Hide/Isolate | Record both: whether a duct crossing the box comes back **whole or cut** at the box (the card says whole, unmeasured), and whether the temporarily hidden terminal is **left out** (its id absent). The card's notes are corrected to what is seen |
| **JU13** | *The second route.* On JU3's run: `FILTER_ELEMENTS_BY_CATEGORY` (which `SELECT_BY_CATEGORY_NAME` was merged into on 2026-11-01) with `categoryName=Ducts`, `inViewOnly` `{3D}`, then `REPORT_BOUNDING_BOX` on the elements JU3 drew | The ducts selected = the ducts drawn plus their share of `noGeometry` and `leftOut`; the combined box's middle is `offset`, within the few millimetres an extent is wider than its solid. **A disagreement is a FRAGMENT-ISSUES row**, never a rounding |
| **JU14** | *The brain reads it.* JU3's `geometryJson` through `brain/heron_model_view.py` | It reads whole, and each `notRead` and `capped` line is shown as the page says |
| **JU15** | *Version 2: the clock stops it - the case that matters for it.* A floor plan or `{3D}` in front: `--set wholeModel=true --set maxTriangles=500000 --set timeLimitSeconds=5` - the budget too high to stop it first | `stopped` `"time"`; `leftOut` above 0; one `capped` line *"time: stopped at 5 s; N element(s) left out - the largest were drawn first"*, N being `leftOut`, and no `triangles:` line; `len(elements) + noGeometry + leftOut = elementsRead`; the reply carries `geometryJson` - **never "stopped, rolled back"**. Record the reply's time beside `findings`' *"Read in"* seconds. If the extent pass alone took 5 s, `elements` is `[]` and `leftOut` = `elementsRead`, still `stopped` `"time"` - record it. **If it comes back `stopped` `null`**, the whole model read in under 5 s: record the time, and repeat on a larger model |
| **JU16** | *Version 2's refusals.* `--set timeLimitSeconds=4`, then `--set timeLimitSeconds=56` | Both **refused** before anything is read, each naming the limits 5 and 55; no `geometryJson` either time |
| **JU17** | *Above what the default timeout allows - recorded, not a pass or fail.* With `revit.operationTimeoutSeconds` at its default 60: `--set wholeModel=true --set maxTriangles=500000 --set timeLimitSeconds=55` on the largest model to hand | Which stop came first: the fragment's own (`stopped` `"time"`, an answer) or the add-in's at 50 s - a sixth of 60 kept for the rollback (`HeronRunClock.BudgetFor`) - which hands back nothing. The card says the add-in's comes first above about 45 s; this row is what shows it, and why 40 is the default |
| **JU18** | *Version 3: rooms as volumes - the case that matters for it.* An architectural copy with placed rooms (the Snowdon host has none - its building is linked; `rac_basic_sample_project` or the owner's own), `{3D}` active: `--set rooms=true` | `categories` holds Rooms and `volumes` names its index; each placed, enclosed room in the view's phase is an element with its room's id and triangles, `m` `-1`; a room not placed or not enclosed is in `noGeometry`, never drawn; `findings` has *"N room(s) and space(s) in scope: M drawn as volumes"*; a room's `v` plus `offset` spans its level to its upper limit. On the Companion: *Rooms and spaces as volumes* ticked, Load 3D - the rooms drawn see-through, what stands inside them still seen |
| **JU19** | *Version 3: rooms left out.* The same view, nothing set | No Rooms in `categories`, `volumes` `[]`, and `notRead`'s *"rooms and spaces:"* line counts them - version 2's answer |
| **JU20** | *Version 3: materials.* JU18's run, a wall, a door and a window beside Revit's Material Browser | `materials` lists each material on their faces once, `colour` the Graphics > Shading colour and `transparency` the same number; a wall of one material has a single `m`; the door has one `m` per triangle with more than one index; glass has its transparency; a face painted with the Paint tool is drawn in its paint (expected, not known). On the Companion: *Colour by Material* matches a Shaded view of the same model |
| **JU21** | *Version 3's negative.* `--set rooms=true` with `Heron empty box` active, its section box clear of the building | `triangles` 0; `elements`, `volumes` and `materials` all `[]` - no room drawn |
| **JU22** | *Version 3's cost.* JU4's whole-model run again with `--set rooms=true` | `triangles`, `elementsRead` and the *"Read in"* seconds beside JU4's - what reading every face's material and the room shells added |

**Then sign**, on the owner's word only: `python brain/heron_validate.py accept report-model-geometry --by
"Ajmal PS"` once JU1, JU2, JU3 and JU15 pass - and, for version 3, JU18, JU20 and JU21 - and `heron-status` set to PROVEN in the same change. A row that
fails is recorded here and the card corrected; nothing in a row changes to make it pass.

**Routing, measured 2026-11-01 in a cloud container on its `model` backend, re-ranker absent** - the owner's
PC ranks with `model+rerank`, which is **NOT RUN** here and, since [D-201](../decisions/D-201.md) (2026-11-26), cannot be run anywhere: the re-ranker is removed and the PC ranks on `model`, the backend this was measured on; and since [D-203](../decisions/D-203.md) the same day it ranks on `lexical`, which this was not measured on. `heron_retrieve.find` answers *"show the model in
3D"*, *"3D view of the model in the companion"* and *"model geometry for the dashboard"* with this card by
identity, and the paraphrases *"show me the model in 3d in the companion"* and *"draw the model in the
dashboard"* on the hybrid route; *"what is this element's geometry"* still reaches `REPORT_ELEMENT_GEOMETRY`,
*"how complex is this family"* and *"how much geometry does this family carry"* `REPORT_GEOMETRY_COMPLEXITY`,
*"make a new 3d view"*, *"create a 3d view"* and *"open the 3d view"* `CREATE_3D_VIEW`, and *"model
dashboard"* `REPORT_MODEL_DASHBOARD`. *"Show the model in 3D"* reached `CREATE_3D_VIEW` (a write) before
this card; both cards carry the row. Three paraphrases moved here, each from a card that answered them
worse and none onto a write: *"view the model in 3d"* (was `CREATE_3D_VIEW`), *"show the building in 3d"*
(was `REPORT_SPACE_ENVELOPE`) and *"show the 3d view"* (was `OPEN_RENDER_DIALOG` - in Revit words it may
mean *open the {3D} view*, `OPEN_VIEW`'s job, which reached it neither before nor after: a question for the
owner). `check-routing` against a run taken before the card: no question reaches a write, the card takes
no other card's declared sentence, and one new contest - *"model geometry for the dashboard"* ranks
`REPORT_MODEL_DASHBOARD` first **on the keyword route alone**; both cards carry the row.

**What the reply carries, estimated off the code on 2026-11-01, not measured.** About 30 to 40 bytes a
triangle - roughly 5 MB at the default budget and 17 MB at 500000. A provided string crosses whole, with no
cap on the way back (`REPORT_MODEL_DASHBOARD`'s notes, JT). **Asked through `revit_read`, all of it is
printed into the chat**: the Companion's model view is the reader this is for.

### Results - Revit 2024, 2026-11-01

The same copy as Group JT's results above, its six links loaded; `Heron empty box` duplicated from `{3D}` by the
owner and active. `batch-prove --unattended --session 15400` on the job file, code fingerprint
`8bb18c685e11efdc`; the run record names Snowdon for both legs.

| # | Result | What it read |
|---|---|---|
| JU0 | NOT DONE | The view made and active (`revit_views`: active view *Heron empty box*, ThreeD). Its Section Box was not confirmed on and clear, and the copy was not saved - see JU2 |
| JU1 | PASS | `triangles` 19988, at most 20000; `scope` `"whole model"`; one `capped` line, *"triangles: the budget of 20000 was reached; 4226 element(s) left out - the largest were drawn first"*; `stopped` `"triangles"`; 219 elements + `noGeometry` 238 + `leftOut` 4226 = `elementsRead` 4683; every `c` indexes `categories` (["Ducts"]) and every `t` is below its `v` length / 3; *"Read in 0.1 s of the 40 s limit"* |
| JU2 | NOT JUDGED - arrangement | batch-prove `NEG NOT EMPTY`: `triangles` 19988, `scope` `"active 3D view 'Heron empty box'"`, `elementsRead` 4631, the same 219 ids as JU1, and **no** line *"... lie wholly outside its section box and were not drawn"*. The card writes that line whenever its box test leaves anything out, and here it left nothing out - so the view's Section Box was off or still held the building. Run again with the box ticked and dragged clear: **if the owner confirms it was on and clear for this run, this row is a FAIL** and a FRAGMENT-ISSUES row |
| JU3 | NOT RUN | Revit was closed before `{3D}` was made active |

Still owed: JU0 with the box confirmed, then JU2, JU3 and JU15. The run's draft
(`brain/proof-drafts/report-model-geometry.yaml`, on the PC) carries the failed negative - **not to be signed**.

### Later - 2026-11-02: proved and signed, on another model

`REPORT_MODEL_GEOMETRY` was proved on 2026-11-02 and signed by Ajmal PS - Revit 2024, session 57392, on
*Project2*, the negative a category the model has none of (`OST_Planting`) rather than an empty section box -
with the same code fingerprint `8bb18c685e11efdc` as the run above ([#795](https://github.com/Ajmalpshaik/Heron-AI/pull/795));
the card's `proof:` block holds that run. So the *not to be signed* line above is about the 2026-11-01 draft only,
and is kept as that day's record. The section-box half of JU2 - whether the *"outside its section box"* line is
written when the box is clear of the building - was not read by that proof and is still unmeasured.

### Version 3 - 2026-11-07: rooms as volumes, and each face's material

On the owner's *"add rooms as volumes and material colours also"* ([docs/40 §21.18](../40-heron-companion.md)).
An optional `rooms` (false left out) draws placed Rooms and MEP Spaces as their volumes - `Room.ClosedShell`
and `Space.ClosedShell`, collected from the whole model because a 3D view shows no rooms, left out by the
section box like everything else - and names their categories in a new `volumes`. Every triangle now carries
its face's material (`Face.MaterialElementId`, a Mesh's `MaterialElementId`, else the category material),
listed once in a new `materials` with its shading colour (`Material.Color`) and `Transparency`; an element's
`m` is one index or one per triangle. **The C# moved, so the 2026-11-02 proof is stale and the card is DRAFT
again**; `format` stays 1. It compiles on all eight releases, 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-11-07). **Nothing of version 3 has run in Revit** - rows JU18 to JU22 above are owed, with JU1 to JU3 and
JU15 run again on the new code.

### Ready to run (2026-12-09)

*Written by session J4 (a cloud session, no Revit) for issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899). Nothing here was run. Every check above is still owed; write each result in its row above.*

**No batch job.** `REPORT_MODEL_GEOMETRY` is PROVEN version 3, so `python tools/batch-prove.py tools/jobs/report-model-geometry-2026-11-01.yaml --dry-run` reports `1 ALREADY`. Its `proof:` block (2026-11-14, Ajmal PS, *P1102 STR*, Revit 2020) holds one whole-model positive with `maxTriangles` 2000 and one negative with `categories=OST_Furniture`, both with `rooms` false. It does not show the section-box negative (JU2), an active `{3D}` (JU3, JU5, JU6, JU8, JU10, JU12), the clock (JU15-JU17) or rooms and materials (JU18-JU22), so every row stays owed. Run each row by hand.

**Setup:** Revit 2024, a fresh Snowdon copy with its six links beside it (OWNER: the copy's path), JU0 arranged and saved. Every line: in the Heron folder, `set HERON_CLIENT_ID=heron-pc`, then the command; add `--session <pid>` when two Revits are connected. Bring the view named to the front first. Base command: `python mcp/client/heron_bridge_client.py fragment report-model-geometry`. The exact PASS values are in each row above.

| # | Arrange | Add to the base command | PASS / FAIL in one line |
|---|---|---|---|
| JU0 | Duplicate `{3D}` as `Heron empty box`, Section Box on, drag it wholly clear of the building, leave it active, **save** | - | PASS: the view in the Browser, box empty on screen. Write down that the box was ticked and clear - JU2 is judged on it |
| JU2 | `Heron empty box` active | `--set wholeModel=false` | PASS: `triangles` 0, `elements` `[]`, `categories` `[]`, `stopped` `null`. FAIL: any element (a FRAGMENT-ISSUES row) |
| JU3 | `{3D}` active, untouched | nothing | PASS: `triangles` > 0, scope `active 3D view '{3D}'`, the four MEP categories, a `links:` line, no link ids; one air terminal's `v`+`offset` matches its Properties. Record the *"Read in"* line |
| JU4 | JU3, then | `--set wholeModel=true` | Recorded, not judged: both times and *"Read in"* seconds |
| JU5 | `{3D}` | `--set maxTriangles=2000` | PASS: `triangles` 1-2000, `leftOut` > 0, `stopped` `"triangles"`, one `capped` line |
| JU6 | `{3D}` at Coarse | nothing | PASS: ducts with triangles and the *only lines at the view's detail level* finding. Else record what came back |
| JU7 | A floor plan in front | nothing | PASS: scope `"whole model"`, first `notRead` line names the plan as not 3D |
| JU8 | `{3D}` | `--set categories=ost_ductcurves` | PASS: `categories` `["Ducts"]` only |
| JU9 | any | `--set categories=OST_Wals`; then `--set maxTriangles=600000` | PASS: both refused before reading, naming the category spelling and 500000 |
| JU10 | `{3D}`, Ducts unticked in V/G | `--set categories=OST_DuctCurves` | PASS: `triangles` 0 and the finding naming Ducts. Tick Ducts back on |
| JU11 | `{3D}`; a Walls schedule in the host shows none | `--set categories=OST_DuctTags`; then `--set wholeModel=true --set categories=OST_Walls` | PASS: Duct Tags answered, not refused, *not a model category*; Walls `triangles` 0 |
| JU12 | `{3D}` with a section box cutting a duct run; then one air terminal Temporary Hide | nothing | Recorded: duct whole or cut at the box; hidden terminal's id absent or present |
| JU13 | After JU3: `python mcp/client/heron_bridge_client.py fragment filter-elements-by-category --set categoryName=Ducts --set "inViewOnly=ThreeD: {3D}"`, then `fragment report-bounding-box` on JU3's elements | - | PASS: ducts selected = drawn + their `noGeometry` and `leftOut`; box middle = `offset` within a few mm. A disagreement is a FRAGMENT-ISSUES row |
| JU14 | JU3's `geometryJson` text saved to a file | no command line: the module has none - pass the text to `heron_model_view.view()` (`brain/heron_model_view.py`) from a Python prompt in `brain/` | PASS: reads whole, `notRead`/`capped` shown |
| JU15 | A plan or `{3D}` | `--set wholeModel=true --set maxTriangles=500000 --set timeLimitSeconds=5` | PASS: `stopped` `"time"`, `leftOut` > 0, the `time:` capped line, an answer - never *rolled back* |
| JU16 | any | `--set timeLimitSeconds=4`; then `--set timeLimitSeconds=56` | PASS: both refused naming 5 and 55 |
| JU17 | the largest model to hand (OWNER: which) | `--set wholeModel=true --set maxTriangles=500000 --set timeLimitSeconds=55` | Recorded: which stop came first |
| JU18 | An architectural copy with placed rooms (OWNER: which - the row names `rac_basic_sample_project` or the owner's own), `{3D}` | `--set rooms=true` | PASS: Rooms in `categories` and `volumes`, `m` `-1`, unplaced/unenclosed rooms in `noGeometry`; the Companion's *Rooms and spaces as volumes* draws them see-through |
| JU19 | the same view | nothing | PASS: no Rooms, `volumes` `[]`, the *rooms and spaces:* `notRead` line |
| JU20 | JU18's run, a wall, a door and a window beside the Material Browser | (JU18's reply) | PASS: `materials` once each with colour and transparency; glass transparent; Companion *Colour by Material* matches a Shaded view |
| JU21 | `Heron empty box` active | `--set rooms=true` | PASS: `triangles` 0; `elements`, `volumes`, `materials` all `[]` |
| JU22 | as JU4 | `--set wholeModel=true --set rooms=true` | Recorded beside JU4 |
