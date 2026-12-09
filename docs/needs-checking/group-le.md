# Needs checking — Group LE

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group LE - a steel connection of a named type between beams and columns: `PLACE_STRUCTURAL_CONNECTIONS` (2026-11-01)

**Tracked as GitHub issue [#997](https://github.com/Ajmalpshaik/Heron-AI/issues/997) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for in the modeller's words: *"add a base plate connection to these column bases"* and *"put a shear
plate connection between this beam and column"* - Revit's Steel > Connection (Structure > Connection on 2020).
No card placed one (a grep of every fragment's C# that day for `StructuralConnection`: nothing).
`ATTACH_COLUMNS` attaches a column base to a footing, `COPE_FRAMING` cuts a beam end round a column, and
`CONNECT_OPEN_ENDS` and `CONNECT_AIR_TERMINALS` join pipes and ducts - look-alikes. *"change these
connections to Clip angle"* is `CHANGE_ELEMENT_TYPE`'s, which already changes any element's type - see
[Group LD](group-ld.md).

| What | Where | What it does |
|---|---|---|
| `PLACE_STRUCTURAL_CONNECTIONS` (MODIFY) | [`brain/fragments/place-structural-connections`](../../brain/fragments/place-structural-connections/fragment.yaml) | Places a **connection of a named connection type** - `layout` together (the default): ONE connection joining every member handed in, which must touch one another (boxes within 50 mm), else nothing is placed and the member touching none is named; `layout` each: one connection on **each member alone**, such as a base plate on each column. The column is put first, as the primary member. **The type is never guessed** - none named, nothing placed and the loaded types listed. A grid or anything that is not structural framing, a column, wall, floor or foundation is named and never handed to Revit; a connection handed in is left alone; members a connection already joins are skipped and named (`alreadyConnected`); Revit's refusal is passed on in its words. Each connection is read back - in the model, of the type asked, joining what was asked - before it is kept (`created`, `report`). **Never deletes** a connection or a member; plates, bolts and welds are the type's own |

**One of a pair.** `REPORT_STRUCTURAL_CONNECTIONS` ([Group LD](group-ld.md)) answers every question about
connections and their types, so none reaches this write.

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01, a Linux container). Read off the shipped assemblies with
`tools/api-surface --members`: `StructuralConnectionHandler.Create(Document, IList<ElementId>, ElementId)` is
present 2020-2027 and is the only overload called. The one without a type is deprecated in 2021 and gone from
2022; the one with input points is 2021 on; and **the one taking a type name as a string makes a custom type
and deletes the elements handed in** (RevitAPI.xml 2020 and 2027) - never called. **Nothing here has run in
Revit.** The card is DRAFT. **Only Revit can settle** which member each connection type wants as primary (the
column is put first here), which end a single-member connection lands on, and whether 50 mm finds a beam
framing into a column face with Revit's cutback - LE3 to LE5 check them.

**Routing.** Measured through `heron_retrieve.find` on the same scratch stores as Group LD. *"add a base plate connection to these column bases"* and *"put a shear plate connection between this beam and column"* reach this card without the flag (`ATTACH_COLUMNS`, and `PLACE_BOUNDARY_CONDITIONS` or `PLACE_STRUCTURAL_LOADS`, before) and `REPORT_STRUCTURAL_CONNECTIONS` with it. No sentence any other card declares or claims moved to this card. The probes *"add a connection between this beam and column"* and *"connect these beams to the column with a shear plate"* reach it too (a write before each); *"put base plates on these columns"* still reaches `ATTACH_COLUMNS` and *"is this connection approved"*, a question, reaches this card without the flag - nobody's words, so not declared ([row 5b-1386](../fragment-issues/section-5b-rows-1376-1400.md)).

**The model - Group LD's copy saved before any connection was drawn, `steel-le`** (LD1), never a working model.
Every write here is ROLLED BACK unless the modeller keeps it. The job file is
[`tools/jobs/place-structural-connections-le-2026-11-01.yaml`](../../tools/jobs/place-structural-connections-le-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **LE1** | *Arrange.* Open `steel-le`; `REPORT_STRUCTURAL_CONNECTIONS` with `show` types; load a base plate and a shear plate type in Connection Settings if missing, and save. Where the types are called otherwise, the job file's `connectionType` changes | No connection in the model; the loaded types written down |
| **LE2** | *The D-30 positive, and its negative - THE NEGATIVE FIRST.* The job file, `--write`, rolled back | Negative, the grids, `layout` each: `created` none, each grid named as not a structural member, refused *Nothing handed in is a structural framing, column, wall, floor or foundation*. Positive, the columns C1 and C2, "Base plate", `layout` each: `created` 2, each "joins 1" with its end, read back of that type |
| **LE3** | *Together, and the primary.* B1 and C1 selected, the shear plate type, `layout` left out | One connection, "joins 2", C1 first as primary - compare with Revit's own Steel > Connection on the same pair in a 3D view (the second route) |
| **LE4** | *Apart.* B1 and C2 selected, the same type | `created` none; refused names C2 as touching none of B1 and points at `layout` each |
| **LE5** | *Never doubled, never guessed.* LE3 kept once with `try-once`, then LE3 again; then B1 and C1 with `connectionType` left out; then "Moment end plate" | `alreadyConnected` 1 naming the kept connection; nothing placed with no type, every type listed; no type of that name, with the list |
| **LE6** | *Revit 2024 or later.* LE2 and LE3 on a project made the same way in that release | The same answers |

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit (J13, issue #997). **Nothing here was run.** `place-structural-connections` is PROVEN (proof 2026-12-05, S1205 Blank, Revit 2024) - so LE6's LE2 half on Revit 2024 is already that proof. Model: `steel-le` (Group LD's copy saved before any connection, Revit 2020), never a working model. Every command with `HERON_CLIENT_ID=heron-pc`, `--session <pid>` when two Revits are open, and `< /dev/null`.

- **LE1 - Revit 2020, read and arrange.** `python mcp/client/heron_bridge_client.py fragment --in "steel-le" report-structural-connections --set show=types`. Load a base plate and a shear plate type in Connection Settings if missing. Save.
  - PASS: no connection in the model; the loaded types written down. **Type the base plate type's exact name into `tools/jobs/j13-le-steel-le-revit2020-2026-12-09.yaml` (both FILL IN lines) - the one OWNER blank here.**
- **LE2 - Revit 2020, job file.** `python tools/batch-prove.py tools/jobs/j13-le-steel-le-revit2020-2026-12-09.yaml --release 2020 --session <pid>` - refused until LE1's name is typed in.
- **LE3 - together, and the primary.** Select B1 and C1. `python mcp/client/heron_bridge_client.py validate --in "steel-le" --write --set "connectionType=<the shear plate type>" --negative-set "connectionType=Moment end plate" place-structural-connections` (type the shear plate name from LE1)
  - PASS: positive - one connection, "joins 2", C1 first as primary; compare with Steel > Connection placed by hand on the same pair in a 3D view, then Ctrl+Z. Negative - no type of that name, nothing placed, the list given (also LE5's last case). FAIL: two connections, or B1 as primary where Revit's own puts C1.
- **LE4 - apart.** Select B1 and C2. `python mcp/client/heron_bridge_client.py validate --in "steel-le" --write --set "connectionType=<the shear plate type>" --negative-set "connectionType=<the shear plate type>" --negative-set layout=each place-structural-connections`
  - PASS: positive `created` none, refused naming C2 as touching none of B1 and pointing at `layout` each. FAIL: a connection made between members that do not touch.
- **LE5 - never doubled, never guessed.** B1 and C1 selected, in the chat: *"put a <shear plate type> connection between this beam and column"*. Keep. Then the same sentence again; then *"put a connection between this beam and column"* with no type.
  - PASS: first - one connection; second - `alreadyConnected` 1 naming it, nothing new; no type - nothing placed, every type listed. FAIL: a second connection, or a type picked for you.
- **LE6 - Revit 2024 or later.** LE2's pair is the proof; owed: LE3 above on a project made the same way in Revit 2024 - the same answers.
