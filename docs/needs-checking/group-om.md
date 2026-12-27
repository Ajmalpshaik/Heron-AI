# Needs checking — Group OM

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group OM - moving one filter up or down a view's filter list: `REORDER_VIEW_FILTERS`, DRAFT until proved (2026-11-19)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-19** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #987).** Struck: none new (OM2 to OM7 and OM9 were struck already). Still owed: OM1, OM8, OM10. `reorder-view-filters` is PROVEN at version 1 (signed 2026-11-20, *Ducts 1040*, **Revit 2024**, session 49656): positive `Vent` moved to row 1 of 3 on *FloorPlan: 1 - Mech*, order read back from Revit; negative a filter name not in the project, refused, nothing changed. The Revit 2020 half is what remains. Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

Asked for on Revit 2020 on 2026-11-19: a Duct Accessories filter set green, moved to the TOP of a view's
filter list, under two filters that also cover Duct Accessories and set black lines - where two filters set
the same thing on the same element, the higher one wins. No capability reordered a view's filters.

[`reorder-view-filters`](../../brain/fragments/reorder-view-filters/fragment.yaml) **version 1, DRAFT.**
Revit has no member that SETS the order on any release, so a move takes filters off the view and puts them
back, each one's row - overrides, Visibility, and from 2021 Enable Filter - read first, written back and
read back. It compiles on every release it claims (`tools/check-fragments-compile.py`, 2026-11-19, all
eight). **It has not run in Revit.** Nothing in the add-in changed: the card travels as source from the
checkout.

**What each release lets it check, and what these rows test:** from 2021 the order is Revit's own
(`GetOrderedFilters`), read before and read back after. On 2020 the API cannot read the Filters tab's order,
so the order before is the modeller's typed reading (`currentOrder`) and the order after is written, never
read back. Two things are stated only in the 2021-and-later references - that the plain list `GetFilters`
gives is sorted by id, and that `AddFilter` puts a filter at the BOTTOM - so on 2020 both are **assumed**
until OM10 measures them.

**The models are scratch copies of Revit's own samples, never a working model** - Revit 2024's
`Snowdon Towers Sample HVAC.rvt` copied under `%TEMP%\heron-work` (the job file's model), and for the 2020
rows a copy of a Revit 2020 sample (`rac_basic_sample_project.rvt` or the Systems template's sample) with
three or more filters put on one plan by `APPLY_VIEW_FILTER`. Every write below is rolled back -
`heron_bridge_client.py validate reorder-view-filters --write ...` - unless the row says kept. **This card,
DRAFT, has ONE kept run for version 1: `try-once`, on the modeller's own ask in the chat, on a saved scratch
copy with the view in front ([D-119](../decisions/D-119.md), [D-122](../decisions/D-122.md)) - OM8 takes it,
because on Revit 2020 the Filters tab by eye is the only check of the order there is.** `APPLY_VIEW_FILTER`
is PROVEN and may be kept through `revit_change` to arrange a row, in the scratch copy only.

| ID | Do this | Pass looks like |
|---|---|---|
| **OM1** | *Arrange, Revit 2024, nothing written.* On the Snowdon scratch copy, `REPORT_VIEW_FILTERS` with `viewName` = `FloorPlan: L2`. Write down the four filters in the order it numbers them, each one's row, and whether its heading says a view template controls them. From the same reply's project list, write down one filter that is in the project but NOT on L2. Open Visibility/Graphics > Filters on L2 and compare | The same four, in the same order, in the reply and in the Filters tab, and **no view template controlling L2's filters** (if one does, every positive here is refused - choose another plan and change the job file). Put the **row-4** name into `filterName` in `tools/jobs/reorder-view-filters-snowdon-2026-11-19.yaml` (it carries `Domestic`, the one name recorded on that view, as a placeholder) **Arranged 2026-11-20 on Revit 2024 (build 24.3.60.12, add-in 0.2.0.0), *Ducts 1040* - a file copy of `mg\Heron JX Ducts.rvt` (Heron's project from the mechanical template) in `%TEMP%\heron-work\issues-1120`, standing in for the Snowdon copy, which would not open through Heron (its links are not beside it, so Revit's 67-warning list came up and Heron answered it Cancel - [Group OI](group-oi.md) OI30); plan *FloorPlan: 1 - Mech*, for issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987):** `REPORT_VIEW_FILTERS viewName=FloorPlan: 1 - Mech` - *"3 filter(s), in the order Visibility/Graphics lists them"*: 1. 'Domestic', 2. 'Sanitary', 3. 'Vent' (all Enable ON, Visibility OFF, no overrides), no view template named as controlling them; in the project but not on the plan: 'Domestic Cold Water'. Three filters here, not four, so the 'row-4' filter of OM2-OM5 is row 3, 'Vent'. Not struck: the Filters tab was not compared by eye. **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #987) - still owed.** Arranged on *Ducts 1040*, not Snowdon, and the Filters tab was never compared by eye (as the note in this row says). Left open for that look; the card's proof read the order from Revit's own `GetOrderedFilters`. |
| ~~**OM2**~~ | Positive, Revit 2024, rolled back. python tools/batch-prove.py… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: `moved true`, `reAdded 3`, `orderVerified` "read back from Revit"… |
| ~~**OM3**~~ | Negative, Revit 2024 - the same run's second leg. `filterName` = `ZZZ NOT ON THIS VIEW`, a name no… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `moved false`, `orderBefore` and `orderAfter` EMPTY, `reAdded 0`, `refused` "No filter… |
| ~~**OM4**~~ | Negative, Revit 2024 - a filter in the project but not on the view, rolled back. `filterName` = the… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Refused "The filter '...' is in this project but is not on 'L2' (FloorPlan), so there is… |
| ~~**OM5**~~ | An override and an unticked Enable Filter survive the move - THE FIRST POSITIVE TO CHECK. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `moved true`, `reAdded 3`, and no throw - the row-2 filter is one of the three taken off… |
| ~~**OM6**~~ | A view whose template owns its filters. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | First: refused, naming the template and saying to ask again with the template as the view… |
| ~~**OM7**~~ | Revit 2020, NO `currentOrder`, three or more filters. On the 2020 scratch plan, `position` = `top`… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | First: refused - Revit 2020 cannot tell Heron the order in the Filters tab, so moving one… |
| **OM8** | *Revit 2020, WITH `currentOrder`, checked by eye - this card's one kept run.* Save the 2020 scratch copy and bring its plan to the front. Read the Filters tab top to bottom. On the modeller's ask: `python mcp/client/heron_bridge_client.py try-once reorder-view-filters --view "<the plan>" --set "view=<the plan>" --set "filterName=<the bottom filter>" --set position=top --set "currentOrder=<the tab's names, top to bottom, separated by commas>"` - the modeller presses **Keep** (**2026-12-27: `reorder-view-filters` is PROVEN, so `try-once` refuses it now - ask for the same move through `revit_change`, with *Ask to Keep* on so that the box still comes**). Open the Filters tab | The Filters tab shows the moved filter in row 1 and the others in the order typed, each row looking as it did. `orderVerified` "written, not readable on Revit 2020". **Write down what the tab shows** - it is the only check of the order on this release. A Discard leaves nothing behind and the run is not repeated for this version **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #987) - still owed.** The one kept run on Revit 2020, with `currentOrder`, checked in the Filters tab by eye: no recorded run. The card's proof is Revit 2024 only. |
| ~~**OM9**~~ | Revit 2020, a `currentOrder` that does not name the view's filters. Leave one filter out of… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Each refused, naming the filter missing or named twice. |
| **OM10** | *Revit 2020 probe - does the API's id order ever match the Filters tab, and does `AddFilter` append at the bottom?* On a fresh 2020 scratch plan carrying no filters, using three filters that already exist in the project: (1) **rolled back, in one call** - a scratch C# probe from the session's scratchpad (never a DRAFT applied by raw bridge) that adds the three NEWEST first and OLDEST last, out of id order, and returns `GetFilters()` in the order Revit gives it; (2) then the same three added the same way with `APPLY_VIEW_FILTER`, one call each, **kept in the scratch copy only**, and `REPORT_VIEW_FILTERS` (which on 2020 lists them as Revit returns them) read beside the Filters tab | **Write down all three orders.** The tab showing the order they were added (newest first) while the API gives oldest first confirms the API cannot be trusted for the order on 2020 - OM7's refusal is needed. The API giving the order added would mean 2020 CAN read it, and the card's 2020 half is stricter than it needs to be - a question for the owner, not a change made here. The tab showing each added filter at the BOTTOM confirms the assumption every 2020 move rests on; a filter appearing anywhere else means the 2020 half of the card is wrong and must refuse every 2020 move until mended **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #987) - still owed.** The Revit 2020 probe of `GetFilters` order and `AddFilter`: no recorded run. |

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit (session J17, issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987)). **Nothing here has run.** No job file: `reorder-view-filters` is PROVEN, so `batch-prove` answers ALREADY, and each check left is a look in Revit or the card's one kept run. Scratch copies only. Write each result into its row above.

- **OM1 - Revit 2024, a read, then a look.** Open *Ducts 1040* (`%TEMP%\heron-work\issues-1120`), or a fresh file copy of `mg\Heron JX Ducts.rvt`, with nothing else open. Type: *"Read the view filters on FloorPlan: 1 - Mech."* Then open Visibility/Graphics > Filters on that plan.
  **Pass:** the reply's numbered list (1 Domestic, 2 Sanitary, 3 Vent, as arranged 2026-11-20) is the tab's order top to bottom, and the tab shows no view template controlling the filters. **Fail:** any filter in another row, or a template named in the tab but not in the reply.
- **OM8 - Revit 2020, the card's one kept run (try-once), the Keep box.** A saved Revit 2020 scratch copy, a plan with three or more filters, the plan in front. `# OWNER: the plan's name, and its filters top to bottom as the Filters tab shows them.` Type: *"Move the filter `<bottom filter>` to the top of the filter list on `<plan>`. The Filters tab reads, top to bottom: `<A>, <B>, <C>`."* Press **Keep**. Open the Filters tab.
  **Pass:** the moved filter in row 1, the others in the order typed, each row's overrides, Visibility and Enable as before; the reply says the order was *written, not readable on Revit 2020*. **Fail:** any other order, or a row that lost an override. A Discard leaves nothing and is not repeated for version 1.
- **OM10 - Revit 2020 probe, needs a Heron session on the PC.** Step (1), the scratch C# probe, is a session's job, not a chat sentence - ask: *"Do OM10 step 1 from docs/needs-checking/group-om.md on the 2020 scratch copy, rolled back."* Step (2), on a plan with no filters, kept on the scratch copy: *"Apply the filter `<newest>` to `<plan>`."*, then the same for `<middle>`, then `<oldest>` - three sentences, in that order. `# OWNER: three filters already in the project, newest to oldest.` Then *"Read the view filters on `<plan>`."* and open the Filters tab.
  **Write down all three orders.** **Pass for the card:** the tab shows them in the order added (each new one at the BOTTOM). **Fail for the card:** a filter added anywhere but the bottom - the 2020 half must then refuse every move. The API order matching the tab is not a fail: it is a question for the owner.

**The proof is OM2 and OM3**, read with OM4 and OM5. Read `brain/proof-drafts/reorder-view-filters.yaml`
and the findings it quotes - the runner cannot read a sentence - then sign on the owner's word only:
`python brain/heron_validate.py accept reorder-view-filters --by "Ajmal PS"`. The second route is
Visibility/Graphics > Filters on the view, and `REPORT_VIEW_FILTERS` on it. **A Revit 2020 proof entry
(`proof.releases`) needs OM7 to OM10 first** - the request that started this was on Revit 2020.
