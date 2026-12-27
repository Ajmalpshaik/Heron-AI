# First runs in Revit of tools still at DRAFT - Revit 2024, 2026-12-27

**What this is.** A record of which DRAFT tools were run that evening, so that nobody has to ask
whether one has ever run. Cards from main `dba1e2284`, on a scratch project. Run by the session that
had Revit open; written up from its replies by one that had none.

> **Nothing here is a proof**, nothing is signed and no tool is promoted. **A refused case only shows
> that the tool loads, binds and refuses.** An answer shows that it ran, not that the answer is right.
> A kept change shows that Revit kept it, not that it is what was asked. The proofs stay owed in their
> [needs-checking groups](../../NEEDS-CHECKING.md).

The status is the card's on the day. A tool is listed under the best thing it did. Not every tool sent
that evening is listed: the ones another session is repairing are left to it.
"First" is the evening's aim, not a claim about every name: the lists are cut from that stretch of the
run, so they also hold tools used to arrange a case, some of which had run before.

## Read-only tools that answered

`check-air-terminal-systems`, `check-fabrication-connections`, `check-family-standards`,
`check-flow-direction`, `check-panel-flatness`, `compare-elements`, `compare-models`,
`count-by-spatial-container`, `filter-elements-by-category`, `find-library-families`,
`find-overlapping-lines`, `find-views`, `find-views-showing-element`, `list-cad-layer-names`,
`list-grids`, `list-linked-models`, `list-materials`, `list-paper-sizes`, `list-revision-clouds`,
`measure-ceiling-height`, `measure-mep-velocity`, `order-elements-by-position`,
`plan-connection-order`, `probe-around-elements`, `read-mep-system`, `read-model-warnings`,
`report-active-workset`, `report-browser-organization`, `report-connector-loads`,
`report-connectors`, `report-design-options`, `report-door-room-links`, `report-duct-weight`,
`report-element-ownership`, `report-filterable-parameters`, `report-hvac-zones`,
`report-linked-view-usage`, `report-mep-pressure-drop`, `report-pipe-schedules`,
`report-space-envelope`, `report-sprinkler-layout-spaces`, `report-sprinkler-network`,
`report-structural-settings`, `report-wall-attachments`, `report-wall-join-type`,
`select-by-electrical-circuit`, `select-by-workset`.

## Read-only tools that only refused, or did not answer

`check-equipment-clearance`, `check-valve-accessibility`, `measure-perimeter`,
`propose-levels-from-point-cloud` (not answered), `read-ceiling-grid`.

## Changing tools that Revit kept at least once

`add-area-based-load`, `add-electrical-distribution`, `add-load-classification`,
`center-room-tags`, `create-mep-system-type`, `create-toposolid`, `create-wall`, `create-wires`,
`dimension-rooms`, `export-model-to-ifc`, `export-sheets-to-pdf`, `export-views-to-fbx`,
`flip-elements`, `frame-elements-in-camera`, `import-image`, `offset-part-faces`,
`place-hosted-family`, `remove-tags`, `reset-view-graphics`, `set-category-visibility`,
`set-element-phase`, `set-mep-slope`, `set-railing-type`, `set-routing-preference`,
`snap-to-grid`, `update-saved-set`.

## Changing tools that were never kept - only a refusal, or nothing changed

`add-datum-leaders`, `add-fabrication-hangers`, `add-stairs-landing`, `adjust-analytical-elements`,
`assign-location-data`, `change-fabrication-service-size`, `connect-open-ends`,
`convert-to-fabrication`, `cope-framing`, `create-drafting-view`, `create-from-room-boundaries`,
`create-sheets`, `create-wall-elevation`, `create-workset-3d-views`, `dimension-views-by-rules`,
`edit-curtain-grid-segments`, `edit-railing`, `edit-toposolid`, `export-fabrication-to-pcf`,
`export-model-to-nwc`, `import-gbxml`, `merge-parts`, `move-to-ray-hit`,
`optimize-fabrication-lengths`, `place-column-rebar`, `place-fabric-reinforcement`,
`place-fabrication-part`, `place-path-reinforcement`, `place-rooms`, `place-view-on-sheet`,
`refit-room-elevations`, `refresh-view`, `reload-links`, `rename-workset`, `renumber-sequential`,
`repoint-view-reference`, `reshape-flex`, `set-active-workset`, `set-design-option`,
`set-schedule-filters`, `set-view-workset-visibility`, `set-worksharing-ownership`,
`transfer-materials-between-documents`.

The project was not workshared and had no fabrication service loaded, so the workset, ownership and
fabrication tools had nothing to work on.

## Small findings, each with its own row

- [Row 5b-2430](../../fragment-issues/row-5b-2430.md) - `renumber-sequential` and a number already taken.
- [Row 5b-2431](../../fragment-issues/row-5b-2431.md) - a change already as asked reads KEPT.
- [Row 5b-2432](../../fragment-issues/row-5b-2432.md) - the pressure drop report's critical path totals.
- [Row 5b-2433](../../fragment-issues/row-5b-2433.md) - two clearance checks and the elements a find left.
- [Row 5b-2434](../../fragment-issues/row-5b-2434.md) - a refusal that points at a tool which cannot help.
- [Row 5b-2429](../../fragment-issues/row-5b-2429.md) - a refusal that points at a tool which lists no CAD.

Several refusals read NOTHING CHANGED rather than REFUSED; they are listed on
[issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325), the issue of
[row 5b-2407](../../fragment-issues/row-5b-2407.md).

## Still never run at the end of that day

`add-project-parameter`, `publish-coordinates`, `sync-with-central` (not to be run),
`lock-family-lines-to-planes`, `lock-nested-family-to-planes`.

Two later findings share [row 5b-2513](../../fragment-issues/row-5b-2513.md): raw category names and
line-break marks in replies.
