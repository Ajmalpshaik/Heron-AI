# Needs checking — Group BE

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group BE - D-59's first batch: eleven reading tools look inside linked models when asked (2026-09-28)

**Tracked as GitHub issue [#991](https://github.com/Ajmalpshaik/Heron-AI/issues/991) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Written for the D-59 batch at version 2 of each card (2026-09-28). Every proof on a live card here ran with `includeLinks` false (`linkDocs 0`), so none read a linked model, which is what this group exists to check. Cards that moved on since: `select-by-parameter-value` v5, `filter-elements-by-category` v7, `select-unenclosed-rooms` v3, `count-by-spatial-container` v3 - all PROVEN, host-only. Retired on 2026-11-01 (commit d0d7ca68, #777): `select-by-category-name` and `select-by-categories` into `filter-elements-by-category`, `select-by-numeric-parameter` into `select-by-parameter-value`, `list-levels` into `report-level-elevations`. `select-by-connection-status`, `report-door-room-links` and `select-in-region` are still version 2 (PROVEN 2026-10-18 and 2026-10-21, host-only), as is BE13 (nested link). Nothing is struck.

**[D-59](../decisions/D-59.md) built for the eleven reading fragments the owner runs most, ranked from the
September audit log on his PC.** Each takes `includeLinks` - absent means this model only, exactly what its
proof measured - and reports `linksSearched`, the number of linked FILES actually read, and
`linkedMatches`, what was found there as text. **Nothing from a link is ever selected or carried to the next
step**: the chain looks carried ids up in the host, and a linked id that happens to be in use there binds an
unrelated element ([row 75](../FRAGMENT-ISSUES.md)). Why and what was decided: [row 5b-253](../FRAGMENT-ISSUES.md).

**Every one of them compiles on all eight releases and none has been run.** Ten were `PROVEN` and went back to
`DRAFT` as version 2, because their proofs describe code that no longer runs ([D-30](../DECISIONS.md));
`report-door-room-links` was already `DRAFT`.

**BE1 comes first and the rest cannot pass without it.** Before this change the add-in REFUSED any request
value left out ([row 5b-227](../FRAGMENT-ISSUES.md)), so a tool that took `includeLinks` stopped running for
everyone who did not know the switch was there - `report-areas` has been in that state since it gained the
switch ([row 5b-252](../FRAGMENT-ISSUES.md)). The add-in now binds an absent `bool` marked `optional: true`
to `false`. **That is a C# change: it needs the add-in built, deployed and Revit restarted.** The fragments
alone reach Revit on the next call; the binder does not.

**The model is `Snowdon-scratch_ajmal.al`**, which has six links, the architectural one holding the doors,
walls and rooms. A second, **link-free model** is the negative case for every row - check Manage Links on it first, because nothing here knows which of his models have none.

| ID | Do this | Pass looks like |
|---|---|---|
| **BE1** | Build and deploy the add-in, restart Revit, and run `select-by-category-name` with `categoryName=Ducts` and **no** `includeLinks` | It RUNS - no `needs_request_values` - and returns the same 307 ducts version 1's proof did. The binding note names `includeLinks` as not given and bound false. `linksSearched 0`, and `linkedMatches` starts `Host model only - links not read`. **If it refuses, the add-in in Revit is older than this change** **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-category-name` (retired into `filter-elements-by-category`) moved on since this check was written. Run it with the live name. |
| **BE2** | `select-by-category-name`, `categoryName=Doors`, `includeLinks=true`. Then again with `inViewOnly` set to a plan that shows the architectural link | Without the view: `elements` exactly what the host-only run gives, `linksSearched` the number of loaded link FILES (not placements), and the architectural link's line carrying its door count - check it against a door schedule opened IN that link. With the view: a smaller linked count, the doors that plan draws. **Negative:** the link-free model with `includeLinks=true` reads `Links asked for, NONE loaded - host only`, not the host-only sentence **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-category-name` (retired into `filter-elements-by-category`) moved on since this check was written. Run it with the live name. |
| **BE3** | `select-by-categories`, `Doors` and `Walls`, `includeLinks=true` | `elements` and `perCategory` unchanged from the host-only run; the link's line shows its own `Doors N, Walls M`. Walls on Snowdon: [row 75](../FRAGMENT-ISSUES.md) measured 1128 in the architectural link, so that is the number to expect. **Negative:** as BE2 **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-categories` (retired into `filter-elements-by-category`) moved on since this check was written. Run it with the live name. |
| **BE4** | `select-by-numeric-parameter`, `Walls`, `Unconnected Height gt 0`, `includeLinks=true` | `elements` unchanged; the link's line reads `N of M match` with M its wall count. **Negative:** a parameter name nothing carries - every link line says all M lack it **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5 of `select-by-parameter-value`.** `select-by-numeric-parameter` (retired into `select-by-parameter-value`) moved on since this check was written. Run it with the live name. |
| **BE5** | `select-by-parameter-value`, `Doors`, `Family contains Door`, `includeLinks=true` | As BE4, with the link's doors matched by their family name. This is the one whose TYPE lookup moved from the host to the element's own document - a linked door matched by `Family` at all is the evidence that moved correctly **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `select-by-parameter-value` moved on since this check was written. PROVEN 2026-11-24 with `includeLinks` false. |
| **BE6** | `filter-elements-by-category`, `Doors`, a host level whose name exists in the architectural link, `includeLinks=true` | `elements` unchanged; the link's line reads `N on a level named '<name>'`, N matching a door schedule in the link filtered to that level. **Negative:** a host level whose name the link does not have - the link's count is 0, and says which name it looked for **Positive held 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), *House Scratch 1042* (a copy of `rac_basic_sample_project.rvt`) with *Datum Link 1036.rvt* - a second copy of the same file - linked origin to origin and then moved 100 mm up, for issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905),** with Walls standing in for Doors: `FILTER_ELEMENTS_BY_CATEGORY category=Walls levelId=Level 2 includeLinks=true` - host found 31 (as host-only), linksSearched 1, *"Datum Link 1036: 31 on a level named 'Level 2'"*, *"Linked elements are counted here, never selected"*. Not struck: no link-schedule cross-check, and the negative (a level name the link lacks) cannot be made with two copies of one file. **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7.** `filter-elements-by-category` moved on since this check was written. PROVEN 2026-11-16 with `includeLinks` false; the positive recorded in this row (2026-11-20, Revit 2020, House Scratch 1042) is a separate run; the negative is still owed. |
| **BE7** | `list-levels`, `includeLinks=true` | The host's levels as before, then each link's levels in height order. Where a link is placed higher or lower, a line gives the host-origin figure - check one against a section cut through both **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 8 of `report-level-elevations` (DRAFT).** `list-levels` (retired into `report-level-elevations`) moved on since this check was written. Run it with the live name. |
| **BE8** | `select-by-connection-status`, `Ducts`, `wantOpenEnds=false`, `includeLinks=true` | `elements` unchanged; each link with ducts reports its joined-of-scanned count. A link with none reads `0 of 0` |
| **BE9** | `select-unenclosed-rooms`, `includeRooms=true`, `includeLinks=true` | The host lists unchanged; each faulty LINKED room named with its number and `NOT PLACED` or `NOT ENCLOSED`. Make one on purpose in the architectural link first - an unplaced room from its schedule - so the positive has something to find **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `select-unenclosed-rooms` moved on since this check was written. PROVEN 2026-10-18 with `includeLinks` false. |
| **BE10** | Select the host ducts, run `count-by-spatial-container` with `containerKind=room`, `includeLinks=true` | THE CASE D-59 EXISTS FOR. Host-only puts every duct `(in no room)`; with links they land under `<link> :: <room>`. `placed + unplaced` still equals the ducts handed in. Pick three and check the room by eye in plan **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `count-by-spatial-container` moved on since this check was written. PROVEN 2026-11-24 with `includeLinks` false. |
| **BE11** | `report-door-room-links` with a host door or two selected, `includeLinks=true` | The host doors as before, then a line per link: its door count, the phase used, and every door whose From/To disagrees with the geometry. **Flip one door in the link first** and confirm it is the one reported |
| **BE12** | `select-in-region`, a volume around one floor of the architectural link, `includeLinks=true`, once with `exact=false` and once with `exact=true` | `elements` unchanged. The link's count from the box test is at least the exact test's - the box is looser. On a link placed at an angle, a line says the box was looser still |
| **BE13** | Any one of the above with `includeLinks=true` on a model where a link is LINKED INSIDE A LINK (attach) | The nested link is NOT read, and the last lines say `N link placement(s) nested inside those links were NOT read`. The owner decided on 2026-09-28 to keep nested links counted and unread for now ([row 5b-253](../FRAGMENT-ISSUES.md)); this row checks the count is right |

**What cannot be answered here.** Every row needs a Revit. What was checked without one: the eleven compile
on 2020 to 2027, and the binder's new rule is run in `tests/Heron.BindingNote.TestHost` through
`tests/test_binding_note.py`.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `REPORT_DOOR_ROOM_LINKS` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-21, on MEP Night Test, Revit 2020, session 68704. So where this page calls a card named here DRAFT, or says
nothing has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether
BE1 to BE13 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written 2026-12-09 (J10, a cloud session, no Revit; nothing was run).* Every card in this group is PROVEN host-only, so
`batch-prove` answers `ALREADY` and no job file can carry these rows: the linked half is read **in a chat**, by eye.
Nothing here changes the model. **Set up once:** Revit 2024, `Snowdon-scratch_ajmal.al` in front (six links - Manage
Links shows them all *Loaded*), Heron connected. **Negative model:** a Revit 2024 project with no links - `S1205 Blank`,
the link-free model `check-link-coordinates`' proof used on 2026-12-05 (check Manage Links is empty first). In every
answer read the binding note first: it must say `includeLinks` given and `true`, and `linksSearched` must be the number
of link FILES, not placements. **Fail, every row:** a host count that moves when links are added; anything from a link
selected in Revit; a link line on the link-free model that does not read *"Links asked for, NONE loaded"*.

- **BE1** (binder, needs nothing linked) - type: *"Select all ducts in this model."* Pass: it runs - no question back about
  `includeLinks` - the binding note says `includeLinks` not given, bound false, `linksSearched 0`, and the linked line
  starts *"Host model only - links not read"*. Fail: Heron asks for `includeLinks`, or refuses.
- **BE2** - type: *"Select all doors, and look inside the linked models too."* Then: *"Do the same, only in the plan
  view <a plan that shows the architectural link>."* Look at: the architectural link's line - its door count against a
  Door Schedule opened in that link. Pass: host `elements` the same as without the links; with the view, a smaller linked
  count. Negative: the same sentence on the link-free model reads *"Links asked for, NONE loaded - host only"*.
- **BE3** - type: *"Select all doors and walls, including the links."* Pass: host counts unchanged; the architectural link's
  line shows its own Doors N and Walls M - walls about 1128 (row 75). Negative: as BE2.
- **BE4** - type: *"Select walls whose Unconnected Height is greater than 0, including the links."* Pass: the link line
  reads *N of M match*, M its wall count. Negative: *"Select walls whose Heron No Such Param is greater than 0, including
  the links"* - every link line says all M lack it.
- **BE5** - type: *"Select doors whose Family contains Door, including the links."* Pass: linked doors matched by family
  name at all - that is the evidence. Fail: the link line reads 0 while the link has doors.
- **BE6** - type: *"Select the doors on Level 1, including the links."* (a host level whose name the link also has).
  Pass: the link line reads *N on a level named 'Level 1'*, N matching the link's Door Schedule filtered to that level.
  Negative: a host level name the link lacks - the link count is 0 and names the level it looked for.
- **BE7** - type: *"List the levels, including the linked models."* Pass: host levels as before, then each link's levels
  in height order; a moved link gives a host-origin figure - check one in a section. (`report-level-elevations`; BH6's
  positive held 2026-11-20 on Revit 2020.)
- **BE8** - type: *"Select the ducts that are connected at both ends, including the links."* Pass: host unchanged; each
  link with ducts gives *joined of scanned*; a link with no ducts reads *0 of 0*.
- **BE9** - first, in the architectural link (open it, or Edit its room schedule), leave one room unplaced. Then type:
  *"Find rooms that are not placed or not enclosed, including the links."* Pass: that linked room named, with its number
  and NOT PLACED.
- **BE10** - select the host ducts in one plan, then type: *"Count these ducts by room, including the linked rooms."*
  Pass: they land under *<link> :: <room>*, not *(in no room)*; placed + unplaced = ducts handed in. Pick three and check
  the room in plan.
- **BE11** - in the link, flip one door first and note its mark. Select a host door, type: *"Check the doors' From and To
  rooms, including the links."* Pass: a line per link with its door count, the phase, and the flipped door reported.
- **BE12** - type: *"Select everything in a box around Level 2 of the architectural link, including the links"* - once
  loose, once with *"exact"*. Pass: the loose linked count is at least the exact one.
- **BE13** - needs a host whose link holds a link of its own (attached) - no such model is named yet: OWNER - name one.
  Then BE2's sentence. Pass: the last lines say *"N link placement(s) nested inside those links were NOT read"* with N
  matching Manage Links' nested rows.
