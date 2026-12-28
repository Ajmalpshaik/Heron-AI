# Needs checking — Group QD

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group QD - REPORT_WALL_ATTACHMENTS: which walls are attached to a roof, read and never changed - DRAFT until proved (2026-11-24)

**Tracked as GitHub issue [#993](https://github.com/Ajmalpshaik/Heron-AI/issues/993) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Tracked as GitHub issue - number written here once it is opened.** The checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**LOCAL work - it needs Revit on the owner's PC.** A cloud session cannot run any of it.

**Why:** [row 5b-1924](../fragment-issues/row-5b-1924.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956).
*"which walls are attached to the roof"* reached `SHAPE_WALL_TOPS_TO_ROOF` or `ATTACH_WALLS` - two writes - because no
read said which walls are attached. [`REPORT_WALL_ATTACHMENTS`](../../brain/fragments/report-wall-attachments/fragment.yaml)
(FRG-ELE-180, READ, version 1) is that read. From Revit 2025 it names the element each wall end is attached to
(`Wall.GetAttachmentIds`); on 2020 to 2024 Revit says only THAT an end is attached (the read-only *Top is Attached* /
*Base is Attached* values), so those walls are listed apart and the answer says the roof cannot be confirmed there.
A wall that could not be read is named and never counted as not attached (D-52).

**Not yet run anywhere.** Compiles for Revit 2020 to 2027 (`tools/check-fragments-compile.py`, cloud container,
2026-11-24). Not tested in Revit.

**The model: a scratch project, never a working model** - `qd-attach`, the default architectural template (metric),
saved under `%TEMP%\heron-work\qd`. Arranged by hand, as [`tools/jobs/wall-attachments-qd-2026-11-24.yaml`](../../tools/jobs/wall-attachments-qd-2026-11-24.yaml)
says: walls A to D in a 10000 x 8000 rectangle on Level 1 (Unconnected 4000), a roof by footprint R over them at
Level 2, a floor F at Level 2 over wall D alone; A and B Attach Top to R, D Attach Top to F, C free; a fifth wall E away
from the rest, free. Write down every wall's *Top is Attached* and *Base is Attached* from Properties before the run.
Made once in Revit 2026 and once in Revit 2024 (the same steps).

| ID | Do this | Pass looks like |
|---|---|---|
| **QD1** | Make the arrangement above and save it, on Revit 2026 | Properties: A, B, D *Top is Attached* ticked; C, E not; every *Base is Attached* off **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** A setup; nothing has run it. |
| **QD2** | *Positive, Revit 2026.* `python tools/batch-prove.py tools/jobs/wall-attachments-qd-2026-11-24.yaml --session <2026 pid>` - wall A alone | `attachedToRoof` holds A; the report *"Walls <A> ...: top attached to Roofs <R> ..."*; nothing changed (no new entry in the undo list) **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `report-wall-attachments` is still DRAFT at version 1, the version this group names, with no proof block. Nothing has run this item. |
| **QD3** | *Negative, Revit 2026.* The same run's negative - wall E alone | `attachedToRoof` empty, `wallsRead` 1, `unread` empty; *"not attached to anything at its top or its base"*. Not called attached **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `report-wall-attachments` is still DRAFT at version 1, the version this group names, with no proof block. Nothing has run this item. |
| **QD4** | *Revit 2026, by hand through `revit_read`:* the roof R alone, then wall D and R together | R alone: A and B in `attachedToRoof`, D counted as *attached to something else*. D and R: `attachedToRoof` empty, *"not attached to the roof selected - attached to Floors <F>"*, and *"Roofs <R> ...: no wall read is attached to it"* **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `report-wall-attachments` is still DRAFT at version 1, the version this group names, with no proof block. Nothing has run this item. |
| **QD5** | *Revit 2024,* the 2024 copy, R selected | `attachedToRoof` EMPTY; `attachedTargetUnread` A, B and D; the answer opens *"... BEFORE REVIT 2025 REVIT DOES NOT SAY WHAT A WALL IS ATTACHED TO"*, and says R could not be checked against. Wall C alone: *"not attached to anything"* **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `report-wall-attachments` is still DRAFT at version 1, the version this group names, with no proof block. Nothing has run this item. |
| **QD6** | *Routing, on the PC (`model`, re-pointed 2026-11-26: this row asked for `model+rerank`, and [D-201](../decisions/D-201.md) removed the re-ranker):* `heron_lookup` *"which walls are attached to the roof"* on 2024 and on 2026 *(Re-pointed again 2026-11-26: [D-203](../decisions/D-203.md) removed `model` as well, so the PC ranks on `lexical`, the one search every PC and CI share - the run owed is on `lexical`, and its search half is the same answer in any checkout of the same commit.)* | `REPORT_WALL_ATTACHMENTS` first; *"attach these walls to the roof"* still `ATTACH_WALLS` on 2026 and `SHAPE_WALL_TOPS_TO_ROOF` on 2024 **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** **The search half was measured here, and its 2024 half did not hold.** `python tools/score-routing.py --sentences <a three-sentence set> --backend lexical --revit 2026` and `--revit 2024`, origin/main `e6d56b1d`, 760 fragments, 2026-12-03 (D-203: the one built-in search is the same answer in any checkout of the same commit). *"which walls are attached to the roof"* -> `REPORT_WALL_ATTACHMENTS` first on 2024 and on 2026 - holds. *"attach these walls to the roof"*: 2026 `ATTACH_WALLS` first - holds; **2024 `REPORT_WALL_ATTACHMENTS` (READ) first and `SHAPE_WALL_TOPS_TO_ROOF` second - does not hold**, the item asks for the write. Recorded as [row 5b-2135](../fragment-issues/row-5b-2135.md), [issue #1663](https://github.com/Ajmalpshaik/Heron-AI/issues/1663). Not struck: the 2024 half is open until that row is answered. The frozen set `tests/data/routing-sentences-2026-11-24-wall-attachments.yaml` has release-blind expectations (it wants `ATTACH_WALLS`, which Revit 2024 does not offer), so its 2024 misses are not all this. |

**Matched to the recorded proofs, 2026-12-03 (R7, a cloud session with no Revit; issue #993).** `report-wall-attachments` has no proof block - it is DRAFT at version 1 and no night run touched it - so QD1 to QD5, which need Revit 2026 and 2024, are all still owed and none is struck. QD6 is the one item a cloud session can partly answer: see it. Nothing here is a re-run and nothing is obsolete.

**Idle run 2026-12-07, Revit 2024 (build 24.3.50.51, add-in 0.2.0.0), session 18416, on a modeller's practice model (12,515 elements before and after; its file name holds personal data, so it is not written here), read through `revit_read`.** Not QD5 as written, which wants the made walls A to D, so nothing is struck - but the same reading on a real model, its 7 roofs selected. `report-wall-attachments` version 1: `wallsRead` 188, `attachedToRoof` EMPTY, `attachedTargetUnread` 121, `notAttached` 67, `unread` 0; the first finding says 121 of the 188 walls have a top or base attached, *BUT BEFORE REVIT 2025 REVIT DOES NOT SAY WHAT A WALL IS ATTACHED TO*. That is what QD5 expects on 2024. **No proof can follow from a 2024 run:** the card's one `role: result`, `attachedToRoof`, is always empty there, so QD2 and QD3 need Revit 2025 or later.

**Closing:** once QD2 and QD3 pass and Ajmal PS signs the proof, the card's `proof:` block is written and it leaves
DRAFT; row 5b-1924's walls-to-roof part names the release, model and date; each id here struck at both ends.
