# Needs checking — Group LL

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group LL - reference planes drawn in a project from a named grid or level: `CREATE_PROJECT_REFERENCE_PLANES` (2026-11-02)

**Tracked as GitHub issue [#992](https://github.com/Ajmalpshaik/Heron-AI/issues/992) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Since this group was written: `create-project-reference-planes` is PROVEN at version 1 (last proof 2026-11-13, P1102 MEP, Revit 2020). LL2 is struck as the card's D-30 pair.

Asked for in the modeller's words: *"draw a reference plane along grid B in this plan"*, *"add a reference plane
named Ceiling Datum 2700 above Level 1"* and *"add reference planes at 600 centres here"* - Revit's Architecture >
Work Plane > Ref Plane, in a project. No card drew one: a grep of every fragment's C# that day for
`NewReferencePlane` found it only in family cards. `CREATE_REFERENCE_PLANES` (PROVEN) makes planes in the family
being edited and refuses a project in its own code - its proof's negative case is that refusal on Project1 - so
this is a separate job, not a second tool for one; `SET_REFERENCE_PLANE_LENGTH` sets the length of planes already
there and makes none - look-alikes, not duplicates.

| What | Where | What it does |
|---|---|---|
| `CREATE_PROJECT_REFERENCE_PLANES` (MODIFY) | [`brain/fragments/create-project-reference-planes`](../../brain/fragments/create-project-reference-planes/fragment.yaml) | Draws reference planes **in a project**, set out from **one grid or level named by the modeller - never guessed**: none named, or a name nothing has, makes nothing and lists the grids and levels. **From a straight grid**: vertical planes along it ("0") or parallel to it, in **mm east** of it (north of one running east-west), drawn in a **plan**. **From a level**: horizontal planes in **mm above** it, drawn in a **section or elevation**, 10 m either side of the view's middle. `planes` "name=mm; mm" and/or `spacingMm` with `count` for equal centres. The view named, or **the view in front**; a template, an arc grid and a kind of view the planes cannot be drawn in are **refused by name**. A **name already used**, a name given twice and a place a plane **already lies** are **skipped and named**, the rest made. **Never moves, renames or deletes.** Each plane **read back** - facing, distance from the datum, name - and one that does not read back as asked rolls the whole call back (`created`, `skipped`, `report`, `refused`). A family in front is refused, naming `CREATE_REFERENCE_PLANES` |

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-02, a Linux container). Read off the shipped assemblies with
`tools/api-surface --members`: `ItemFactoryBase.NewReferencePlane(XYZ, XYZ, XYZ, View)`, `ReferencePlane.Name`,
`Normal` and `GetPlane`, `Grid.Curve` and `IsCurved`, `Level.ProjectElevation`, the `View` members it reads and
`BuiltInParameter.DATUM_TEXT` are the same 2020 to 2027. **Nothing here has run in Revit.** The card is DRAFT.
**Only Revit can settle** whether `NewReferencePlane` with a section as its view and the view direction as its
cut vector gives a horizontal plane in a project as it does in the Family Editor; whether `ProjectElevation` is
the height a plane drawn in a section lands at when the project base point is moved; and what Revit says to a
plane name set twice - LL2 to LL4 check them.

**Routing.** Measured through `heron_retrieve.find` on fresh scratch stores before and after (`model` backend, no
re-ranker; no filter, Revit 2020, 2024 and 2025, with and without the host's question flag), over every declared
sentence, every routing-table claim and ten probes. The three sentences reach this card by identity - before,
`DRAW_FAMILY_DETAIL_LINES`, `MEASURE_CEILING_HEIGHT` and `SET_FAMILY_PLANE_REFERENCE`. No declared sentence and no
routing-table claim changed card without the question flag. With it, six change sentences of write cards
reshuffled between two reads each - change requests asked as questions, which no write may answer either way.
`tools/check-routing.py` (its own scratch store): no question answered by a write, every routing row names a
card, one new contest on the keyword route alone - *"put a ceiling at 2700"*, `CREATE_FLOOR`'s, answered by
identity through `find` and written in both cards. The modeller's work-plane sentences - *set the work plane to
Level 2*, *show the work plane in this view*, *which work plane is this view on* - reach this card by ranking,
the question too without the flag; nothing sets, shows or reads a view's work plane yet
([row 5b-1392](../fragment-issues/section-5b-rows-1376-1400.md), OPEN).

**The model - `refplane-ip`**, a scratch project from the default architectural template, saved under
`%TEMP%\heron-work`, never a working model. Every write here is ROLLED BACK unless the modeller keeps it. The job
file is
[`tools/jobs/create-project-reference-planes-ll-2026-11-02.yaml`](../../tools/jobs/create-project-reference-planes-ll-2026-11-02.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **LL1** | *Arrange.* `refplane-ip`: levels "Level 1" at 0 and "Level 2" at 4000 mm; grids "A" 0,0 to 0,20000 mm and "B" 6000,0 to 6000,20000 mm; "Section 1" looking north across both; one reference plane "Existing RP" drawn along grid A. Save | Two grids, one reference plane |
| ~~**LL2**~~ | *The D-30 positive, and its negative - THE NEGATIVE FIRST.* The job file, `--write`, rolled back | Negative, `{3D}`: nothing made, refused *"{3D}" is a ThreeD view. A reference plane along a grid is drawn in a plan*. Positive, datum "B", planes "0" in "Level 1": `created` 1, `skipped` empty, the row *an unnamed plane along grid B* **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `create-project-reference-planes` is PROVEN at version 1 and has not moved (proof 2026-11-13, P1102 MEP, Revit 2020, rolled back): positive drew planes, negative refused; these are the card's own D-30 pair, though not the `{3D}` and grid values named here. |
| **LL3** | *Heights, spacing, never guessed.* Datum "Level 1", planes "Ceiling Datum=2700" in "Section 1"; datum "B", `spacingMm` 600, `count` 5 in "Level 1"; the datum left out; datum "Level 1" in the floor plan | A horizontal plane 2700 above Level 1, its Name "Ceiling Datum"; five planes 600 apart east of B; the third refused listing grids A, B and both levels; the fourth refused listing "Section 1" |
| **LL4** | *Skipped, never twice; the second route.* Datum "A", planes "New RP=0; Other=1000"; datum "A", planes "Existing RP=3000"; a plane drawn by hand with Pick Lines at 600 off grid B beside the one made here; one Ctrl+Z | New RP skipped naming Existing RP, Other made; the second makes nothing and names the name in use; Existing RP not moved or renamed; 0 between the hand-drawn plane and this one; one undo takes every plane the run made |

### Ready to run (2026-12-09)

**Written 2026-12-09 in a cloud session with no Revit - nothing below has been run, and no result is claimed.**
`create-project-reference-planes` is PROVEN (version 1), so `batch-prove` answers ALREADY for
[`tools/jobs/create-project-reference-planes-ll-2026-11-02.yaml`](../../tools/jobs/create-project-reference-planes-ll-2026-11-02.yaml);
every row is by hand. `C` is `python mcp/client/heron_bridge_client.py`, from the Heron folder,
`HERON_CLIENT_ID=heron-pc`, `--session <pid>` when two Revits are connected; `--write` with no `--apply` is rolled back.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| LL1 | Make `refplane-ip` by hand exactly as the LL1 row says; save | Project Browser, the plan | two grids, two levels, "Existing RP" along grid A | - fix before LL3 |
| LL3 | `C fragment --in "refplane-ip" create-project-reference-planes --set "view=Section 1" --set "datum=Level 1" --set "planes=Ceiling Datum=2700" --write`; `--set "view=Level 1" --set datum=B --set spacingMm=600 --set count=5`; no datum; `--set "view=Level 1" --set "datum=Level 1" --set "planes=Ceiling Datum=2700"` | `created`, `refused` | 1st one horizontal plane 2700 above Level 1 named "Ceiling Datum"; 2nd five planes 600 apart east of B; 3rd refused listing A, B, Level 1, Level 2; 4th refused naming "Section 1" | a datum guessed; a plane at the wrong height |
| LL4 | In a scratch copy, Ask to Keep off: chat *"draw reference planes along grid A named New RP at 0 and Other at 1000"*; then *"a reference plane named Existing RP 3000 east of grid A"*; then *"a reference plane 600 east of grid B"* and one drawn by hand with Pick Lines 600 off grid B; Ctrl+Z once after a Heron run | the answers; Existing RP; a dimension between the two planes; the Undo list | New RP skipped naming Existing RP, Other made; the second makes nothing and names the name in use; Existing RP not moved or renamed; 0 between the hand plane and Heron's; one Ctrl+Z takes every plane the run made | Existing RP renamed or moved; two undo steps |
