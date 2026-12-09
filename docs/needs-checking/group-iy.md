# Needs checking — Group IY

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group IY - a simplify counts only the toposolids it changed: `EDIT_TOPOSOLID` version 2 (2026-10-23)

**Tracked as GitHub issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `edit-toposolid` went from version 2 to version 3 (merged cards, 2026-11-01) and is PROVEN there: proof 2026-11-02, Snowdon Towers Sample Site (5,394 elements), Revit 2024, rolled back, signed. Its positive is this group's positive and its negative is this group's negative, case for case. IY1 to IY5 are struck on it. IY6 (Revit 2025 and 2027) and DR9 (Group DR, Revit 2025) are still owed.

From [row 5b-1331](../fragment-issues/section-5b-rows-1326-1350.md). On Revit 2024.3 (session 83588), in *N23
Snowdon Site 2024* - a copy of Revit 2024's `Snowdon Towers Sample Site.rvt`, 10 toposolids - a rolled-back
simplify to 50% answered *"10 toposolid(s) edited (simplify) and read back."* and `resultIds` 10, while its own
report read *"toposolid 1264746: 2399 shape point(s) before, 1293 after."* and, for the other nine, *"0 shape
point(s) before, 0 after."* Version 1 counted every toposolid it touched.

**What changed - the simplify route only.** [`impl/any/fragment.cs`](../../brain/fragments/edit-toposolid/impl/any/fragment.cs)
still counts the shape points before and after `Simplify`, and now counts a toposolid as edited, and puts it in
`resultIds`, only when that count changed. One whose count did not change is named in the report - *"toposolid
N: nothing to simplify - 0 shape points, left as it was."*, or *"toposolid N: unchanged - M shape point(s)
before and after."* - and the first finding adds *"K toposolid(s) unchanged - the shape point count did not
change."* Excavate, unexcavate, split and smooth are as version 1 had them. **Nothing here has run in Revit.**

**The model - scratch, never a working project.** A new copy of Revit 2024's
`Snowdon Towers Sample Site.rvt` saved as `%TEMP%\heron-work\toposolid-iy\IY Snowdon Site 2024.rvt`, opened
in **Revit 2024**. The job file is [`tools/jobs/edit-toposolid-iy-2026-10-23.yaml`](../../tools/jobs/edit-toposolid-iy-2026-10-23.yaml)
(`--dry-run` reads it back and sends nothing). Every run is `validate --write` - rolled back, the model left as
it was. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and
`< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| ~~**IY1**~~ | *Arrange.* The copy open and in front. In Revit, Select All Instances > In Entire Project on one toposolid, then on one wall | 10 toposolids and 10 walls, as the night's copy held. Other counts: write them down - the expectations below are then 1 edited and the rest named **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** The proof's arrangement is this item's: ten toposolids and ten walls of the Snowdon Towers Sample Site, the call handed all ten (*elements from filter-elements-by-category (10)*). |
| ~~**IY2**~~ | `python tools/batch-prove.py tools/jobs/edit-toposolid-iy-2026-10-23.yaml` | The binding note on both legs reads *"elements from select-by-categories (10)"*. A smaller number means the arrangement failed, not the card **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** The proof is this job's two legs on that model: the simplify at 50 handed ten toposolids, and the same call handed the walls; the binding note reads *elements from filter-elements-by-category (10)* (the old select-by-categories having been merged into it). |
| ~~**IY3**~~ | *The positive - the D-30 positive.* IY2's positive leg | **`resultIds` 1 - toposolid 1264746 - and `edited` 1.** Its report line *"toposolid 1264746: 2399 shape point(s) before, ... after."*, about half after (1293 on the night). The other nine each *"toposolid N: nothing to simplify - 0 shape points, left as it was."*, none of them in `resultIds`. The first finding *"1 toposolid(s) edited (simplify) and read back. 9 toposolid(s) unchanged - the shape point count did not change."* **FAIL:** `resultIds` 10, or *"10 toposolid(s) edited"* - version 1's answer **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Proof positive, 2026-11-02, Revit 2024: `edited` 1, `resultIds` 1 [1264746], *2399 shape point(s) before, 1293 after*, the other nine *nothing to simplify - 0 shape points, left as it was*, `unchanged` 9, none of them in `resultIds` - exactly this item's expectation, and not version 1's ten. |
| ~~**IY4**~~ | *The negative - the D-30 negative.* IY2's negative leg, the walls | `resultIds` 0, `edited` 0; each wall *"N: not a toposolid."*; the first finding *"0 toposolid(s) edited (simplify) and read back."* with no unchanged count after it **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Proof negative, same run: the walls handed in, `edited` 0, `resultIds` 0, every wall *not a toposolid*, *0 toposolid(s) edited (simplify)*. |
| ~~**IY5**~~ | *Nothing kept.* IY2 once more, then Undo in Revit | The positive's line for 1264746 reads *2399 shape point(s) before* again - the first run's simplify was rolled back, not kept. Undo has nothing from either run **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** The proof ran inside a transaction group that Revit reported ROLLED BACK; nothing was kept. |
| **IY6** | *Not needed to sign, if the PC has them.* The same copy opened (and so upgraded) in Revit 2025 and 2027: IY3 and IY4 | The same answers |

**Then sign** `edit-toposolid` on IY3/IY4, on the owner's word only - `python brain/heron_validate.py accept
edit-toposolid --by "Ajmal PS"`. One signature covers the card's code as it stands; the excavate, split and
smooth routes are still [Group DR](group-dr.md) **DR9**'s, on Revit 2025, and the signature says nothing about
them until DR9 runs. A row that fails reopens 5b-1331; nothing in a row changes to make it pass.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `EDIT_TOPOSOLID` reads PROVEN on its card, at version 3 - its `proof` block is signed by Ajmal PS,
2026-11-02, on Snowdon Towers Sample Site (5,394 elements), Revit 2024, session 59960. So where this page calls a card
named here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a
statement about the card. Whether IY1 to IY6 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

**IY6 - BLOCKED on the owner's PC as it stands** (Revit 2020 and 2024 on 2026-12-03). Ready for the day
Revit 2025 or 2027 is installed: the scratch copy "IY Snowdon Site 2024" opened, and so upgraded, in it.

    python tools/batch-prove.py tools/jobs/edit-toposolid-iy-j12-2026-12-09.yaml --release 2025
    python tools/batch-prove.py tools/jobs/edit-toposolid-iy-j12-2026-12-09.yaml --release 2027

Dry run 2026-12-09: `1 job(s): 1 WOULD RUN` for each release. PASS: the same answers as on 2024 - resultIds 1
(toposolid 1264746), the nine others *nothing to simplify*; the walls each *not a toposolid*. The older
`edit-toposolid-iy-2026-10-23.yaml` now selects through FILTER_ELEMENTS_BY_CATEGORY too (`select-by-categories` was retired), so it no longer refuses on a retired step.

**DR9** (Group DR) is the same release's chat work - excavate, unexcavate, split, smooth on Revit 2025 - and
waits with it.
