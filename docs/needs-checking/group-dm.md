# Needs checking — Group DM

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DM - MEP systems made and re-typed, panel circuits read, wires drawn, spaces kept in step with linked rooms (2026-10-12)

**Tracked as GitHub issue [#1001](https://github.com/Ajmalpshaik/Heron-AI/issues/1001) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `create-mep-system` went from version 1 to 2 (PROVEN 2026-11-02, Revit 2024) and `report-panel-circuits` from version 1 to 2 (PROVEN 2026-11-26); `sync-spaces-with-linked-rooms` is DRAFT at version 3 and `create-electrical-run` was retired on 2026-11-01 (commit d0d7ca68, #777). DM9 is listed by the issue as settled but is not: a card it names is DRAFT and another was retired unsigned.

On 2026-10-12 the owner asked for the Revit jobs Heron could not do yet to be built the Heron way -
general, widening an existing fragment where one nearly fits. The plan and its build list are in
`work-notes/plans/gap-fill-2026-10-12.md` *(retired 2026-12-04, row 5b-2146 - its rules in the `heron-fragment-author` agent, its limits in [52](../52-revit-ribbon-coverage.md#the-api-cannot-do-it-or-needs-another-api))*. This group is
its first batch, the MEP one: five jobs no fragment did.

**What was built - five new capabilities, after the nearest were weighed.**
`CREATE_MEP_SYSTEM` (FRG-MEP-062) makes one duct or piping system from equipment and the terminals or
fixtures it serves; `CREATE_MEP_SYSTEM_TYPE` makes a type, not a system. `SET_MEP_SYSTEM_TYPE`
(FRG-MEP-063) moves ducts, pipes, flex and whole systems to another system type; `CHANGE_ELEMENT_TYPE`
changes an element's own type, not its system. `REPORT_PANEL_CIRCUITS` (FRG-MEP-064) reads every
panel's circuits with Revit's own formatted loads; `SELECT_BY_ELECTRICAL_CIRCUIT` selects one circuit's
devices. `CREATE_WIRES` (FRG-MEP-065) draws wires in a plan, through points or device to device;
`CREATE_ELECTRICAL_RUN` draws tray and conduit. `SYNC_SPACES_WITH_LINKED_ROOMS` (FRG-GEO-062) makes and
renames spaces to match a linked model's rooms and lists spaces with no room; `PLACE_ROOMS` fills
enclosed areas with spaces but names none of them.

**Measured without Revit, 2026-10-12.** Every Revit API member used was read off `RevitAPI.xml` in the
Nice3point reference packages for all eight releases. All five compile on all eight
(`tools/check-fragments-compile.py`), pass the author gate (duplicate check, Matcher, `heron_generate`),
and the job file reads `5 WOULD RUN` under `batch-prove --dry-run`. **Nothing below has run in Revit.**

**What the code assumes and only Revit can say** - each is reported in the answer rather than refused:
that `MEPSystem.Add` takes terminals' connectors and a base equipment set after it holds; that a flex
duct's System Type parameter can be written when it has no set-system-type call; that a panel's
`AsValueString` totals are what its panel schedule prints; that `Wire.Create` lands an end on a device's
connector and reads back connected; and that a linked room's transformed height equals the host level's
`ProjectElevation` for every Elevation Base setting.

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DM1** | Arrange on **Revit 2024**: the scratch project the header of [`gap-fill-mep-2026-10-12.yaml`](../../tools/jobs/gap-fill-mep-2026-10-12.yaml) describes, saved as **Heron Gap Fill MEP Test** | the FCU and three diffusers on no system; three loose supply ducts; two loose cold water pipes; DB-1 with one circuit; three more sockets on no circuit; the rooms link and the empty link |
| **DM2** | `python tools/batch-prove.py tools/jobs/gap-fill-mep-2026-10-12.yaml`, PROJECT-TITLE filled | create-mep-system: `memberIds` 4 then `refused` with each diffuser in `skipped`. set-mep-system-type: `changedIds` 3 then `changed` 0, each pipe "a duct system type". report-panel-circuits: DB-1's circuit then an empty `schedule`. create-wires: a chain of wires then `made` 0 for the 3D view. sync-spaces: `created` 3 then 0. Look at the model afterwards - nothing left: rollback has failed on this PC before (BD1) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2.** `create-mep-system` moved on since this check was written. PROVEN 2026-11-02 on a general case; the gap-fill job file was not what ran. |
| **DM3** | By hand through `revit_change`, create-mep-system's positive kept | the System Browser shows one Supply Air system, the FCU as base equipment, the three diffusers on it; the same run again makes nothing **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2.** `create-mep-system` moved on since this check was written. PROVEN 2026-11-02 on a general case. |
| **DM4** | set-mep-system-type on a duct JOINED to the DM3 system | record what Revit does - refuses, or carries Return Air along the whole run. `report` names it either way |
| **DM5** | report-panel-circuits beside DB-1's panel schedule view | the same circuit numbers, load names, ratings and totals, in the project's units **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2.** `report-panel-circuits` moved on since this check was written. PROVEN 2026-11-26 on a general case. |
| **DM6** | create-wires through three points ending on a socket, snapMm 300 | one wire, its end on the socket and its start free - `looseEnds` 1 |
| **DM7** | sync-spaces kept; rename room 102 in the architectural model, reload, run with updateNames true; then delete room 103, reload, run again | `renamed` 1, then the old corridor's space in `orphans` and still in the model **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3 (DRAFT).** `sync-spaces-with-linked-rooms` moved on since this check was written. Run this item on version 3. |
| **DM8** | DM2 on **Revit 2020** and **2027**, the arrangement made again from that release's template | the same answers. Compiled on all eight releases; what Revit DOES was measured on none |
| **DM9** | The signatures, on the owner's word only, after DM2 to DM7 | `python brain/heron_validate.py accept <fragment> --by "Ajmal PS"` for each of the five **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** Not struck: `sync-spaces-with-linked-rooms` is DRAFT at version 3 (its signature is owed again after its run) and `create-electrical-run` was retired on 2026-11-01; only the cards that are PROVEN now (`create-mep-system`, `set-mep-system-type`, `create-wires`, `report-panel-circuits`) have a signature that stands. |

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. **All five cards are PROVEN now**
(`sync-spaces-with-linked-rooms` too, v3, proof 2026-12-05 on Revit 2024 - this page still calls it DRAFT),
so DM2 and DM8 are runs on another release (D-131), from one job file:
[`tools/jobs/j14-dm-gapfill-mep-revit2024-2020-2027-2026-12-09.yaml`](../../tools/jobs/j14-dm-gapfill-mep-revit2024-2020-2027-2026-12-09.yaml).
It replaces `gap-fill-mep-2026-10-12.yaml`, whose setup step `select-by-categories` is retired and refused.
Type the model's title where it says FILL IN first.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| **DM1** | Build the scratch the job file's header describes, in that release, save it as *Heron Gap Fill MEP Test* | The list in the header | Every item there | - |
| **DM2** | Revit 2024: `python tools/batch-prove.py tools/jobs/j14-dm-gapfill-mep-revit2024-2020-2027-2026-12-09.yaml --release 2024` | Each verdict; the model afterwards | `PASS` for the three proved on 2020 (`set-mep-system-type`, `report-panel-circuits`, `create-wires`); nothing left in the model | `NEG NOT EMPTY`, `POS EMPTY`, or anything left behind |
| **DM3** | Chat, Ask to Keep on. Select the FCU and three diffusers: *"make a Supply Air system from these"*. Keep. Then the same sentence again | System Browser | One Supply Air system, FCU as base equipment, three diffusers on it; the second run makes nothing | A second system, or a diffuser left off |
| **DM4** | On DM3's kept system, select one duct joined to it: *"change this duct to Return Air"* | The answer's `report`; System Browser | Recorded: refused, or Return Air carried along the run - and `report` names which | `report` silent about what Revit did |
| **DM5** | Open DB-1's panel schedule view beside the chat: *"list DB-1's circuits"* | Circuit numbers, load names, ratings, totals | The same as the schedule, in the project's units | Any number different |
| **DM6** | In the Level 1 plan: *"draw a wire through these three points to this socket, snap 300 mm"* (pick three points and one socket) | The wire's two ends | One wire; end on the socket, start free; `looseEnds` 1 | End not on the socket, or more than one loose end |
| **DM7** | Keep a sync: *"make spaces from the rooms in Heron Rooms Link"*. Rename room 102 in the link, reload, *"sync the spaces with the linked rooms and update the names"*. Delete room 103 in the link, reload, run again | `renamed`, `orphans`; the spaces in the model | `renamed` 1; then the old room's space in `orphans` and still in the model | The space deleted, or not named as an orphan |
| **DM8** | Revit 2020, then Revit 2027, each on a DM1 scratch from that release: the same file with `--release 2020`, then `--release 2027` | As DM2 | On 2020, `PASS` for `create-mep-system` and `sync-spaces-with-linked-rooms`; on 2027, `PASS` for all five | Any card failing on one release only - a release difference to record |
| **DM9** | After DM2 to DM8, **the owner only**: read each draft, then sign it the way the fragment-proving skill gives for another release | - | Signed by him | - |
