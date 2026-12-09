# Needs checking — Group DW

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-13 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DW - a different value on each element, matched by any parameter value: `SET_PARAMETER_VALUES_BY_ID` version 2 takes a room's Number, a sheet's Sheet Number or a Mark as the key (2026-10-13)

**Tracked as GitHub issue [#907](https://github.com/Ajmalpshaik/Heron-AI/issues/907) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

[FRAGMENT-ISSUES row 5b-459](../fragment-issues/section-5b-rows-451-475.md). Giving 13 rooms 13 names took 26
calls, a find and a write per room, because a reply cannot carry element ids. `SET_PARAMETER_VALUES_BY_ID`
(FRG-PAR-027) was widened rather than a card added: a first row `key=<parameter>|in=<categories>` in the `rows`
it already takes, then `<key value>|<parameter>=<value>` per element. No new input. Id rows are version 1's code.

**Measured on Revit 2020 only, 2026-10-13, Project1 (a scrap model, session 33484)**, on 13 test rooms of
3 x 3 m drawn for it on Level 1 at Y 40000..43000 mm: the 13 named in ONE call keyed on Number, read back three
ways; a key matching all 13 (Name `Room`) and a key matching two (Number `12`) refused with nothing written for
that row, read back; a row Revit turned one value down for kept none of its values, read back; and five kinds of
id rows answered identically through main's code and this branch's. The rolled-back proof run is recorded
(fingerprint `10df47f9b61a2f16`) - a copy is in the main checkout's `brain/proof-drafts/runs/` and in
`%TEMP%\heron-work\spv27\keep`. Every fragment compiles on all eight releases.

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| ~~**DW1**~~ | DONE 2026-10-13 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | the draft's fingerprint is the card's (python brain/heron_fragment.py --show… |
| **DW2** | Through `revit_change` once merged and the Claude app restarted (this chat's Heron ran the main checkout's code, so the runs above went through the bridge client from the worktree): `rows=key=Number\|in=Rooms;1\|Name=...` on a test copy | the same answer as the bridge run - `resultJson` format 2, every `readBack` value the name asked |
| ~~**DW3**~~ | Sheets — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | each sheet matched once and renamed, read back by `FIND_SHEETS`; a sheet number held by… | | | | | |
| ~~**DW4**~~ | Doors and Windows together — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | the `W1` row refused naming both ids; every other row written HELD 2026-11-20 on Revit… | | | |
| **DW5** | The Companion's element table Apply (docs/40 section 8.4) on a test copy, after merging | unchanged from version 1: a stale cell stops the whole Apply, an unchanged table writes every edited cell |
| **DW6** | DW2 on **Revit 2024** and **Revit 2027** | the same answers - an element id is 64-bit from 2024, and this card never builds one from a number. Compiled on every declared release; what Revit DOES was measured on 2020 only |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run. `set-parameter-values-by-id` is PROVEN at version 11, signed on Revit 2024 (a Levels case).

- **DW2** - chat, a TEST COPY of Project1 with the 13 test rooms, Changes on. Type: *"Set the Name of room Number <one of the 13> to Heron DW2, matching rooms by their Number."* **Pass:** one written; `resultJson` format 2; the `readBack` value is the name asked; Properties shows it. **Fail:** another room changed, or the bridge run's answer differs. Ctrl+Z.
- **DW5** - your eyes, a test copy. The Companion's element table: edit two cells, Apply; then edit one cell, change that element in Revit by hand, Apply again. **Pass:** the first Apply writes every edited cell; the second stops whole on the stale cell, nothing written. **Fail:** a partial write.
- **DW6** - job file [`j7-dw-keyed-rooms-revit2027-2026-12-09.yaml`](../../tools/jobs/j7-dw-keyed-rooms-revit2027-2026-12-09.yaml), `--release 2027` (fill its 1 `OWNER` room Number). J7 dry-run: `1 job(s): 1 WOULD RUN`. **Pass:** PASS - positive `written` 1, the negative refused naming *Heron No Such Room*. On **2024** the card is already proven, so `--release 2024` answers ALREADY: run DW2 above on 2024 instead.
