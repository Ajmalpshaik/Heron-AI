<!-- Heron-Agent:  none -->
<!-- Heron-Step:   18 -->
<!-- Heron-Status: DRAFT -->
<!-- Heron-Since:  0.1.0 -->
<!-- Heron-Layer:  docs -->
<!-- See docs/29-metadata-standard.md -->

# Proving the DRAFT cards - where each one stands, 2026-12-15

> **A work note, and meant to be deleted.** Written by a cloud session with no Revit, on the owner's
> ask to do everything toward proving the DRAFT cards that can be done without one. **Nothing here
> ran in Revit.** Every bucket was read from a dry run (`python tools/batch-prove.py <file> --dry-run
> --only <card>`, against each card's newest job file in `tools/jobs/`), which sends no fragment and
> reads no model. Run records are gitignored, so a card may already have a passing run on the PC that
> this checkout cannot see: **read `brain/proof-drafts/runs/` on the PC before running anything again.**
> Retire this note when every card below is PROVEN, or the buckets have moved enough that a fresh dry
> run is the better list.

Re-derive the list of DRAFT cards with
`grep -l '^heron-status: DRAFT' brain/fragments/*/fragment.yaml`. Each card's owed checks are in its
NEEDS-CHECKING group: `grep -l <card> docs/needs-checking/group-*.md`.

## 1. Ready - the job file runs as written; it needs Revit and the model it names

Open the model the job's `in:` names, as a scratch copy, then
`python tools/batch-prove.py <job file> --session <pid> --only <card>`, negative first. The job file is
the newest one in `tools/jobs/` that names the card.

`add-area-based-load`, `add-family-type-parameter`, `adjust-analytical-elements`,
`check-minimum-clearance`, `connect-air-terminals`, `create-property-line`, `create-rebar-shape`,
`create-workset-3d-views`, `flex-family` (version 5: [Group SY](../../needs-checking/group-sy.md), job
`draft-proving-sy-fne-2026-12-15.yaml`), `find-nearest-elements` (job `draft-proving-sy-fne-2026-12-15.yaml`
- its 2026-09-19 job named a retired setup step), `import-gbxml`, `insert-views-from-file`,
`link-files`, `list-materials`, `optimize-fabrication-lengths`, `place-column-rebar`, `place-reinforcement-symbols`,
`propose-levels-from-point-cloud`, `reload-links`, `rename-workset`, `report-active-workset`,
`report-element-ownership`, `report-fabrication-setup`, `report-linked-view-usage`,
`report-open-documents`, `report-structural-settings`, `report-wall-attachments`,
`run-heating-cooling-loads`, `set-active-workset`, `set-design-option`, `write-element-parameters`.

## 2. Blank - the job file waits on a value only the model can give

The dry run names each blank; the job's `# OWNER:` line says where to read it.

| Card | What is blank |
|---|---|
| `add-fabrication-hangers`, `place-fabrication-part` | the fabrication button (and service) - read off the MEP Fabrication Parts browser |
| `change-fabrication-service-size`, `convert-to-fabrication` | the fabrication service's exact name |
| `add-stairs-landing` | the run ids of Group LS's two hand-drawn L stairs |
| `check-panel-flatness` | the ids of Group QB's flat and twisted adaptive panels |
| `create-arc-length-dimension`, `create-radial-dimension` | the arc's id, and the scratch model's name (Group MA) |
| `place-fabric-reinforcement`, `place-fabric-sheet` | a fabric sheet type made by hand, and a point inside slab S1 (Group HY / KF) |
| `place-flow-arrows` | a loaded flow-arrow family's name |
| `place-span-direction-symbols` | the span direction symbol type |
| `repoint-view-reference` | the second section view and the reference's ids |

## 3. By name only - risk PUBLISH or ADMIN, never in a batch (D-106)

`export-model-to-nwc`, `publish-coordinates`, `set-worksharing-ownership`, `sync-with-central`. The
dry run prints each one's exact `validate --allow-publish` line; the owner's own switch in Revit
allows it, on a scratch or detached copy only.

## 4. Watched, or checked by hand - not a batch job

| Card | Why, and where it is written |
|---|---|
| `list-paper-sizes` | its negative is File > Print set to another printer by hand ([Group RS](../../needs-checking/group-rs.md)) |
| `refresh-view` | its effect exists only on screen - a tag showing the new value ([Group PR](../../needs-checking/group-pr.md)) |
| `check-air-terminal-systems` | needs Group PZ's four terminals A to D arranged by hand ([Group PZ](../../needs-checking/group-pz.md)) |
| `report-routing-preferences` | read against the Routing Preferences dialog on SU's scratch ([Group SU](../../needs-checking/group-su.md), SU15 and SU9) |
| `count-elements` | RU1 and RU2 passed 2026-12-05; RU3 (the same link placed twice) is owed, then RU4 signs ([Group RU](../../needs-checking/group-ru.md)) |
| `report-project-units` | it ran 2026-12-04 and read right, but cannot come back empty: proved by TRACKING (D-53) - three runs whose tables differ ([Group CJ](../../needs-checking/group-cj.md), CJ4) |

## 5. Structurally blocked - no run can prove it yet

| Card | Why |
|---|---|
| `show-analysis-heatmap` | it needs `values` (a number per element) from an earlier card, and no card hands on a result of that name - `generate-jobs.py` lists it unarrangeable. Measured values exist under other names (`velocity` from `measure-mep-velocity`, `weights` from `report-duct-weight`), so it waits on the chain mapping a result to `values`, or a chat run where the AI passes them |
