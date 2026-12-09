# Needs checking — Group NB

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NB - a nested DETAIL ITEM locked to named planes in the plan it is drawn in: `LOCK_NESTED_FAMILY_TO_PLANES` version 3, now version 4 (2026-11-11)

**Tracked as GitHub issue [#979](https://github.com/Ajmalpshaik/Heron-AI/issues/979) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

On 2026-11-11 (Revit 2020) four nested `Diffuser Flow Arrow_DRAFT` detail items in the owner's square diffuser
family, placed with `PLACE_FAMILY_INSTANCES` on "Ref. Level" and turned with `ROTATE_ELEMENTS`, refused every
lock with "The nested family has no extent to read back" - Revit gives a view-based instance no box outside a
view - and the owner locked them by hand with Align. The card was widened, so it is DRAFT again at version 3;
why, and what is not known yet, is [FRAGMENT-ISSUES row 5b-1492](../fragment-issues/section-5b-rows-1476-1500.md).

**Version 4, the same day, after NB1 failed.** NB1's positive (Revit 2020, session 37656, the scratch family below)
threw the same "The nested family has no extent to read back": version 3 knew a detail item only by its owner
view, and a detail item placed with `PLACE_FAMILY_INSTANCES` on "Ref. Level" - the only way Heron places one in a
family - goes down on the level's plane and has NO owner view. Version 4 also knows a detail item by its category
(Detail Items) or its family's View Based placement, and locks one with no owner view in the floor plan of the
level it sits on (an elevation for one on a vertical plane), saying which in a finding. Everything below now
tests **version 4**; why, and what is still not known, is
[row 5b-1494](../fragment-issues/section-5b-rows-1476-1500.md).

**`--negative-set` REPLACES the values, it does not add to them.** Repeat `instance=` in it, or the negative leg
stops at `needs_request_values` and never runs - which is what happened to NB1's first negative.

| What | Where | What it does |
|---|---|---|
| `LOCK_NESTED_FAMILY_TO_PLANES` version 4 (MODIFY) | [`brain/fragments/lock-nested-family-to-planes`](../../brain/fragments/lock-nested-family-to-planes/fragment.yaml) | A nested family whose `OwnerViewId` names a view - a detail item - is locked IN that view (not the first floor plan or elevation, as a model family is), and only to a plane seen edge-on there; it is read back by its insertion point (`GetTransform().Origin`) and, where Revit gives one, its box in that view. Version 4: a detail item with NO owner view (known by its category Detail Items or its View Based family) is locked in the floor plan of its level, or an elevation for one on a vertical plane. A model family takes exactly the path of version 2 |

**What is done and what is not.** The card compiles on all eight releases, 2020 to 2027, with the whole library
(`tools/check-fragments-compile.py`, 2026-11-11, the owner's PC). Every new Revit member is in the card's
compatibility note, looked up with `tools/api-surface --members`. **Nothing here has run in Revit.**
*Out of date since 2026-11-11: NB1 to NB3 ran and passed on version 4 and the card was signed PROVEN - the run recorded
below the table. Written 2026-11-12, from that record.*

**The model - a SAVED scratch family, never the owner's open families.** File, New, Family, the metric Generic
Model template, saved as "Heron Detail Lock Test" under `%TEMP%\heron-work\detail-lock`, Revit 2020; and a
detail item from the metric Detail Item template - a 600 mm arrow, its tail at the origin pointing +X - saved
beside it and loaded. Every line with `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| ~~**NB0**~~ | *Open and arrange, KEEP it.* In the scratch family: planes "Arrow Front" and "Arrow Back" (facing front-back, 390 mm either side of Center (Front/Back)), labelled EQ with a length "Arrow Span" (780); the arrow placed in "Ref. Level" with `PLACE_FAMILY_INSTANCES`, turned 90 degrees with `ROTATE_ELEMENTS`, moved with its tail on "Arrow Front" and its line on Center (Left/Right). Record its id. Save | The title bar names the scratch family; the arrow, selected, shows no padlock **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the family was opened, arranged and kept in the run of 2026-11-11 (Revit 2020, session 44624) that passed NB1 to NB3; nothing was run again** |
| ~~**NB1**~~ | *The D-30 negative FIRST, then the positive.* Rolled back. Negative: `--negative-set "instance=<id>" --negative-set "locks=Center (Front/Back)=Ref. Level"` - `instance` repeated. Positive: `locks=Center (Front/Back)=Center (Left/Right)`. **First run 2026-11-11 on version 3: the positive threw "no extent to read back", the negative did not run (row 5b-1494)** | Negative: refused before anything is locked - the side faces left-right, the level up-down - and **NOT** "no extent to read back". Positive: a finding that the detail item belongs to no view and is locked in "Ref. Level"; one lock, "(in Ref. Level)", the insertion point unmoved - **if Revit refuses to align a detail item's reference in its owner view through the API, that is the first thing this group learns** and the card is changed, not proved **PASSED 2026-11-11 on version 4, Revit 2020 (session 44624) - the run recorded below; the card signed PROVEN that day.** |
| ~~**NB2**~~ | A plane it does not lie on. Rolled back: `instance=<id>`, `locks=Center (Front/Back)=Arrow Back` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Revit's own refusal named with "move the nested family onto the plane first"; the call… |
| ~~**NB3**~~ | FOLLOW, kept. NB1's positive and a second lock on the arrow's own plane at its tail (`Left`, if the… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The arrow's insertion point read back 300 and 600 mm from Center (Front/Back) - it… |
| **NB4** | *A model family, unchanged.* Version 2's positive on a nested 3D box (tests/cases.yaml, the first positive), rolled back | Two sides locked in the floor plan, its extent unchanged - the path a model family took before version 3 |
| **NB5** | *Second route.* By hand on a copy: Align in "Ref. Level", the plane, the arrow's plane, the padlock; flexed side by side with NB3 | The two copies read back the same at every size |

**Before the owner's own family.** The first run on `KDF Square Diffuser - Supply - Detailed_DRAFT.rfa` is his
choice, through `try-once`, behind Revit's Keep or Discard. Its four arrows were locked BY HAND on 2026-11-11:
locking them again through Heron makes a second alignment beside each, which is not measured here - release the
hand locks first, or run it only on arrows placed afresh.

**Run 2026-11-11, ~13:00-13:05 local - version 4, NB1, NB2 and NB3 PASS** (Revit 2020, session 44624, the scratch family
"Heron Detail Lock Test", 1,529 elements; arrow id 3036 / `931ee163-891c-4259-9427-fb96141d1c74-00000bdc` at (0, -390),
turned 90). NB1 through `validate --write`: negative `locks=Center (Front/Back)=Ref. Level` refused before anything was
locked - "faces left-right where it stands, and Ref. Level faces up-down" - and NOT "no extent to read back"; positive:
"a detail item that belongs to no view ... locked in Ref. Level", one lock, Center (Front/Back) to "Center (Left/Right)".
NB2 (`locks=Center (Left/Right)=Arrow Back`, a parallel plane 780 mm off): Revit's own "not geometrically aligned",
named with "move the nested family onto the plane first", rolled back. NB3 through `try-once`, KEPT by the owner: two
locks - Center (Front/Back) to "Center (Left/Right)", Center (Left/Right) to "Arrow Front" (record
`brain/proof-drafts/runs/lock-nested-family-to-planes.once.json`, local); "Arrow Span" 600 read the arrow at (0, -300),
1,200 at (0, -600) - it followed; set back to 780. `validate --write --kept` then ran the negative again (refused, as
NB1). **The control, on the owner's diffuser the same day:** its four nested arrows, placed by PLACE_FAMILY_INSTANCES
and never locked, stayed at +-476 mm when 150x150 moved the "Arrow" planes to +-183.3 - a nested detail item does not
follow a plane by itself, so the lock is what moved the scratch arrow. **Not run:** NB4 (a 3D nested family on version 4),
NB5 (the hand route), any release but 2020.

**SIGNED 2026-11-11 by Ajmal PS - `LOCK_NESTED_FAMILY_TO_PLANES` version 4 is PROVEN** on NB3's kept run with NB1's
negative (the proof block in the card). Still open, not blocking: NB4, NB5.

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit - nothing here has run. `LOCK_NESTED_FAMILY_TO_PLANES` is PROVEN v4 on
Revit 2020, so `batch-prove` answers ALREADY for it; NB4 and NB5 are run by hand.* Revit 2020, the saved scratch
family "Heron Detail Lock Test". **Free this model** on the ribbon before a command line.

- **NB4 - a model family on version 4 (command line, rolled back).** The card's first `tests/cases.yaml` positive:
  first, in chat, KEEP a nested box: **"In Heron Detail Lock Test, place one nested Generic Model box with its own
  centre planes Center (Left/Right) and Center (Front/Back) at 0,0,0 on Ref. Level, and give me its id."** Then:
  `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate --in "Heron Detail Lock Test" lock-nested-family-to-planes --write --set "instance=<BOX-ID>" --set "locks=Center (Left/Right)=Center (Left/Right); Center (Front/Back)=Center (Front/Back)" --negative-set "instance=<BOX-ID>" --negative-set "locks=Center (Left/Right)=Center (Front/Back)" < /dev/null`
  (the negative is the cases file's: a side facing left-right against a plane facing front-back). **Pass:** two
  sides locked in the floor plan, the box's extent unchanged; the negative refused before anything is locked.
  **Fail:** "no extent to read back", or a detail-item finding for a 3D box.
- **NB5 - second route, by hand on a copy:** Save As "Heron Detail Lock Test - hand"; in Ref. Level, Align the
  arrow's centre plane to "Center (Left/Right)" and its tail to "Arrow Front", close both padlocks. Set "Arrow
  Span" 600, then 1200, in both files. **Pass:** the arrow sits at (0, -300) and (0, -600) in both. **Fail:** the
  copies differ, or the hand-locked arrow does not move.
