# Needs checking — Group JX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group JX - insulation taken off ducts, pipes and their fittings: `REMOVE_MEP_INSULATION` (2026-11-01)

**Tracked as GitHub issue [#1001](https://github.com/Ajmalpshaik/Heron-AI/issues/1001) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `remove-mep-insulation` is PROVEN at version 1 and has not moved (proof 2026-11-14, Revit 2024). JX2 and JX3 are struck as its D-30 pair; JX0 and JX1 are arrangements and stay. JX11 is already struck on main (the issue list is stale on it).

Asked for in the modeller's words: *"remove the insulation from these ducts"*, *"take the insulation off
these pipes and fittings"*, *"strip lagging from this run"*. Nothing in Heron removed insulation -
`SET_MEP_INSULATION` deletes the old layer only to put a new one on, and takes ducts and pipes alone;
`SELECT_BY_INSULATION` only reads; and `brain/heron_retrieve.py` on each sentence offered those two, the
clearance check, an offset and a category select.

| What | Where | What it does |
|---|---|---|
| `REMOVE_MEP_INSULATION` (MODIFY) | [`brain/fragments/remove-mep-insulation`](../../brain/fragments/remove-mep-insulation/fragment.yaml) | Revit's Remove Insulation on the selected ducts, pipes, fittings, accessories and flex - the insulation elements only, never the host and never lining; per host, how many went or that it had none |

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01, a Linux container). `InsulationLiningBase.GetInsulationIds`
and `HostElementId`, `Document.Delete(ICollection<ElementId>)`, `Element.GetDependentElements`,
`ViewSpecific`, `SubTransaction` and the eight duct and pipe categories were read off the shipped
assemblies of all eight with `tools/api-surface --members`. **Nothing here has run in Revit.** The card is
DRAFT. Its risk is MODIFY, as every delete in the library is graded; the confirmation Article 7 asks for
a delete is Revit's own box ([D-142](../DECISIONS.md)), so the card takes no `confirm`.

**Not known from the assemblies, and recorded here rather than guessed** (JX8 and JX9 measure them):
whether `GetDependentElements` on an insulation element names the tags on it, so that a tagged layer is
removed rather than put back (JX8); and whether `Document.Delete` on insulation ever hands back anything
beyond the insulation and its tags - the fragment puts that host back and names it if so (JX9).

**The model - Snowdon-scratch_ajmal.al in Revit 2024**, the owner's scratch copy of the sample HVAC
model `REMOVE_TAGS` was proved on. **Whether its ducts carry insulation is not known here.** Every run
rolled back. The job file is
[`tools/jobs/remove-mep-insulation-jx-2026-11-01.yaml`](../../tools/jobs/remove-mep-insulation-jx-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing). **Its room is left for JX1 to read** and is marked in the
file; until it is filled in, no room answers to it and the setup should stop there, before the remove
runs - expected, NOT RUN. Every line below with `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when
two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **JX0** | *Open.* Snowdon-scratch_ajmal.al open and in front in Revit 2024, **nothing selected**, Changes on at the ribbon | The title bar reads *Snowdon-scratch_ajmal.al* |
| **JX1** | *Read the arrangement.* `select-by-insulation` Ducts, `wantInsulated` true and then false, `countLiningAsInsulated` false | How many ducts are insulated and how many bare. Find a room holding **a few of each** - under twenty in all - and write its name into the job file. **If the model has no insulated ducts, say so here and stop**: arranging one by editing the model is not this group's to do |
| ~~**JX2**~~ | *Remove, the D-30 positive.* The job file's job | `removed` equal to the insulation on the insulated ducts of that room; `report` a line per duct *N insulation element(s) removed*; `select-by-insulation` in the same rolled-back group finds them bare **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `remove-mep-insulation` is PROVEN at version 1 (proof 2026-11-14, Heron JX Ducts, Revit 2024, positive and negative case recorded). This item is the card's D-30 pair; the proof ran on its own arrangement, not necessarily this item's names and values.  |
| ~~**JX3**~~ | *Its negative - THE FIRST CASE TO RUN.* The bare ducts of the same room | `removed` 0, *None of the N ... had insulation on it*, each named as having none; the insulated ducts of that room still insulated **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `remove-mep-insulation` is PROVEN at version 1 (proof 2026-11-14, Heron JX Ducts, Revit 2024, positive and negative case recorded). This item is the card's D-30 pair; the proof ran on its own arrangement, not necessarily this item's names and values.  |
| **JX4** | *Fittings.* Three insulated ducts and the insulated fittings between them, selected by hand, `validate remove-mep-insulation --write` | Each fitting a line of its own with its insulation removed. If the fittings carry none, record that |
| **JX5** | *Lining is never touched.* A lined duct with no insulation, selected by hand. If the model has none, record that - do not add lining to arrange it | `removed` 0, the duct named as having no insulation, and its lining still on it |
| **JX6** | *Insulation picked directly.* One piece of duct insulation Tab-selected on its own | `removed` 1, the line naming the duct it wrapped; the duct still there |
| **JX7** | *A wrong selection.* Four walls and an air terminal | `removed` 0, each named *cannot carry insulation, left alone* |
| **JX8** | *A tagged layer.* An insulated duct whose insulation carries a tag, if the model has one | **Record** whether the layer is removed with the tag counted, or put back as *Revit would also have deleted 1 other element(s)*. The second is safe and wrong, and is a row of its own |
| **JX9** | *What else Delete takes.* Read the run record of JX2 | **Record** any host put back with *would also have deleted*, and what Revit named |
| **JX10** | *Kept, through `try-once`, on the modeller's yes.* Remove, as JX2, on a saved copy | Keep: Revit's Delete box first ([D-142](../DECISIONS.md)), then Keep or Discard; afterwards a section through one duct shows no wrap - the second route |
| ~~**JX11**~~ | *Routing, on the owner's PC.* The routing paragraph below, measured again on `model+rerank` | The three sentences reach this card by identity, and *"remove these"* reaches `DELETE_ELEMENTS`. Any sentence the re-ranker moves to this card from another is a row of its own **CLOSED 2026-11-26** - [D-201](../decisions/D-201.md) (2026-11-26) removed the `+rerank` backends, so the run this row asked for on `model+rerank` can no longer be made anywhere, and the owner's PC now ranks on `model`. The run on `model` that answers its look-for is on record in the routing paragraph below, measured 2026-11-01 in a cloud container; it was not made again on 2026-11-26, and this is not a run on the PC. |

**Then sign**, on the owner's word only: `python brain/heron_validate.py accept remove-mep-insulation --by
"Ajmal PS"` once its positive and negative pass, and `heron-status` set to PROVEN in the same change. A
row that fails is recorded here and the card corrected; nothing in a row changes to make it pass.

**Routing, measured 2026-11-01 in a cloud container on its `model` backend, re-ranker absent** - the
owner's PC ranks with `model+rerank`, which is **NOT RUN** here and, since [D-201](../decisions/D-201.md) (2026-11-26), cannot be run anywhere: the re-ranker is removed and the PC ranks on `model`, the backend this was measured on; and since [D-203](../decisions/D-203.md) the same day it ranks on `lexical`, which this was not measured on. The three sentences above reach this card
by identity. *"remove these"*, which `DELETE_ELEMENTS`' routing table claims, reached `REMOVE_TAGS` ranked
before this card existed and this card once it did; it is declared on `DELETE_ELEMENTS` now and reaches it
by identity ([row 5b-1358](../fragment-issues/section-5b-rows-1351-1375.md)). *"remove insulation"*, *"strip
the insulation"* and *"remove the pipe insulation"* reach this card ranked; without it they reached
`SET_MEP_INSULATION`, and *"delete the insulation"* `DELETE_ELEMENTS`. **Two sentences nobody has
declared now reach this card ranked and would do the wrong thing here**, recorded rather than answered by
inventing utterances: *"remove the lining from this duct"* (before: `SELECT_BY_INSULATION`) - this card
never removes lining, so on a lined duct it removes nothing, but on a duct with both it would take the
insulation (**CLOSED 2026-11-01**: the modeller said it, and it is declared on `SET_DUCT_LINING`,
[Group JY](group-jy.md), which reaches it by identity; *"remove the lining"* and *"remove lining from these
fittings"* reach that card ranked, no longer this one); and *"remove these fittings"* (before: `MEASURE_FITTING_AREA`) - it would take the fittings'
insulation, not the fittings. A DRAFT is refused by `revit_change` ([D-117](../DECISIONS.md)), and either
would be asked in Revit's Delete box first. `DELETE_ELEMENTS` and `SET_MEP_INSULATION` are PROVEN; the
edit to each is outside `impl/`, so no fingerprint moved.

### Run record - 2026-11-14 night, Revit 2024 (session 3592), the owner asleep

Not on *Snowdon-scratch_ajmal.al*: the owner's word for the night was to draw what a test needs on a fresh scratch
model. *Heron JX Ducts* (`%TEMP%\heron-work\mg`), made by Heron with `CREATE_FAMILY_DOCUMENT` from Revit 2024's
`English\Mechanical-Default_Metric.rte`; four 600x400 *Rectangular Duct: Radius Elbows / Taps* on *Supply Air*,
Level 1 at 2700 mm, 4000 mm each, drawn and kept with `CREATE_MEP_RUNS` (`runsDrawn 4`, *"4 sized as asked"*) -
925621, 925623, 925625, 925627; `SET_MEP_INSULATION` *Duct Wrap* 25 mm kept on 925621 and 925623 (`insulated 2`).

| # | Result | What was seen |
|---|---|---|
| JX0, JX1 | **Arranged and read** | `SELECT_BY_INSULATION categories=Ducts wantInsulated=true`: *"2 of 4 scanned element(s) are INSULATED"* |
| JX2 | **PASS** | `validate remove-mep-insulation --write`, rolled back, 925621 and 925623: `removed 2`, *"Ducts "Radius Elbows / Taps" (id 925621): 1 insulation element(s) removed"* and the same for 925623; *"The ducts and pipes themselves are untouched, and so is any lining"* |
| JX3 | **PASS** | Negative 925625 and 925627: `removed 0`, *"had no insulation - nothing removed"* for each, refused *"None of the 2 ... had insulation on it - nothing was removed"*. After the rolled-back run `SELECT_BY_INSULATION` still reads *"2 of 4 scanned element(s) are INSULATED"* |
| JX4 | **NOT RUN** | No fittings in this arrangement |

Draft written (`remove-mep-insulation`, gap *no second route*); not signed. No Delete box: the add-in asks before a
delete only when the change is kept (`DeleteGate`, `apply \|\| asking`), and this run was rolled back.

**Signed 2026-11-15, as Ajmal PS, on the owner's word** (*"Yes, sign all ten"*), commit 6c3c49d3 - `remove-mep-insulation` PROVEN (JX2, JX3).

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. `remove-mep-insulation` is PROVEN at version 1 on Revit 2024 (Heron JX Ducts), so `batch-prove` says ALREADY for it on 2024 and no new job file is written: every check left is a side case or the kept route, run in the chat. Revit 2024, Snowdon-scratch_ajmal.al (or a saved copy of Heron JX Ducts where Snowdon lacks the item). In the chat answer **Discard** every time unless the check says Keep.

- **JX0.** Open Snowdon-scratch_ajmal.al in Revit 2024, nothing selected. Type: *"which model is open?"* PASS: the answer names Snowdon-scratch_ajmal.al. FAIL: another model - stop.
- **JX1.** Type: *"select the insulated ducts"*, then *"select the ducts with no insulation, not counting lining"*. Write down both counts and one room with a few of each (under twenty). PASS: both counts given. If there are no insulated ducts, write that here and stop - JX4 to JX10 then run on a copy of Heron JX Ducts.
- **JX4.** Select by hand three insulated ducts and the insulated fittings between them. Type: *"remove the insulation from these ducts and fittings"*. PASS: each fitting has its own line, insulation removed. If the fittings carry none, RECORD that. FAIL: a fitting left out of the report.
- **JX5.** Select one lined duct with no insulation. Type: *"remove the insulation from this duct"*. PASS: `removed` 0, named as having no insulation; its lining still on (check Properties > Lining Thickness). FAIL: the lining gone. None in the model: RECORD that - do not add lining.
- **JX6.** Tab-select one piece of duct insulation alone. Type: *"remove this insulation"*. PASS: `removed` 1, the line names the duct it wrapped; the duct still there.
- **JX7.** Select four walls and an air terminal. Type: *"remove the insulation from these"*. PASS: `removed` 0, each *cannot carry insulation, left alone*. FAIL: anything deleted.
- **JX8.** Only if the model has an insulated duct whose insulation is tagged: select it, type *"remove the insulation from this duct"*. RECORD whether the layer is removed with the tag counted, or put back as *Revit would also have deleted 1 other element(s)* (the second is safe but wrong - a new row).
- **JX9.** Read the JX4 and JX6 replies (and the proof's run record). RECORD any host put back with *would also have deleted*, and what Revit named. PASS: none.
- **JX10 (Keep).** On a saved copy, select the insulated ducts of the JX1 room. Type: *"remove the insulation from these ducts"*. Revit's Delete box comes first - say yes - then **Keep**. Cut a section through one duct. PASS: no wrap in the section; Ctrl+Z puts it all back in one step. FAIL: the duct itself changed, or two Undo steps needed.
