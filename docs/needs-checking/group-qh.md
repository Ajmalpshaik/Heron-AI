# Needs checking — Group QH

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group QH - nine reading tools count what they pass over, WN-7 batch 1 (D-64) - DRAFT until proved (2026-11-24)

**Tracked as GitHub issue [#1346](https://github.com/Ajmalpshaik/Heron-AI/issues/1346) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**LOCAL work - it needs Revit on the owner's PC.** A cloud session cannot run any of it.

**Why:** [D-64](../decisions/D-64.md) - a reading tool that goes looking and can drop a candidate declares how many it
dropped. Its worklist is [row 5b-1909](../fragment-issues/row-5b-1909.md), work-note item WN-7 of issue
[#1005](https://github.com/Ajmalpshaik/Heron-AI/issues/1005); the list is
`python tools/check-revit-gate.py --list reporting`. This is batch 1 of that work: each card below passed over a
candidate whose read Revit refused - a circuit that would not give its loads, an area that would not say its scheme -
without a word, so a count could be short or a failed read could land in a "no" (*"on no panel"*, *"bare"*). Each now
counts it as an accounting output and says it in one sentence **only when the count is above 0**. Each card's C#
changed, so each is **DRAFT** with its version raised until its check below runs and Ajmal PS signs (D-30); a proof
already on a card is kept there as the record:

- [`REPORT_DESIGN_OPTIONS`](../../brain/fragments/report-design-options/fragment.yaml) **version 2** (was PROVEN) -
  `unresolvedElements`: elements whose design option would not read, in no option's count.
- [`FILTER_ELEMENTS_BY_TYPE`](../../brain/fragments/filter-elements-by-type/fragment.yaml) **version 3** (was PROVEN) -
  `unresolvedType`: the exemplar with no type D-64 names, whose `found: 0` read the same as a type nobody uses.
- [`REPORT_MASSES`](../../brain/fragments/report-masses/fragment.yaml) **version 2** (was PROVEN) - `skippedMasses`:
  elements of the Mass category that are not a mass family instance this reads.
- [`SELECT_BY_INSULATION`](../../brain/fragments/select-by-insulation/fragment.yaml) **version 3** (was PROVEN) -
  `unresolvedCoverings`: insulation or lining that would not say what it wraps, whose host read bare.
- [`SELECT_BY_ELECTRICAL_CIRCUIT`](../../brain/fragments/select-by-electrical-circuit/fragment.yaml) **version 4** (was
  PROVEN) - `unresolvedCircuits`: circuits that would not give their loads, whose loads read as on no circuit.
- [`REPORT_MEP_PRESSURE_DROP`](../../brain/fragments/report-mep-pressure-drop/fragment.yaml) **version 3** (was PROVEN)
  - `skippedSections`: sections that would not read, missing from the rows and the critical-path total.
- [`REPORT_PANEL_CIRCUITS`](../../brain/fragments/report-panel-circuits/fragment.yaml) **version 2** (was PROVEN) -
  `unresolvedCircuits`: circuits whose panel would not read, which version 1 listed ON NO PANEL.
- [`REPORT_AREA_VOLUME_COMPUTATIONS`](../../brain/fragments/report-area-volume-computations/fragment.yaml) **version 2**
  (was PROVEN) - `unresolvedAreas`: areas and area plans whose scheme would not read.
- [`REPORT_SPRINKLER_NETWORK`](../../brain/fragments/report-sprinkler-network/fragment.yaml) **version 3** (DRAFT) -
  `skippedConnectors`: piping connectors whose domain or type would not read, missing from the network. Run
  [Group PA](group-pa.md) first.

Not in this group, nothing to run: `REPORT_LEVEL_ELEVATIONS` version 6 declares `unreadable`, which its C# already
counted - no line of its C# changed; and `REPORT_WALL_ATTACHMENTS`' `unread` was already counted - the gate learned
the word ([`check-revit-gate.py`](../../tools/check-revit-gate.py)).

**What every check here looks for, the same rule each time:** the new count is always in the answer; its sentence is
there **only** when the count is above 0 (and for `REPORT_MASSES` and `FILTER_ELEMENTS_BY_TYPE` only on the empty
answer); and an answer with nothing passed over reads exactly as the version before. **Write each count down even when
it is 0** - nobody knows yet how often Revit refuses these reads on an ordinary model, and that number is what this
group is for. Arranging a model where Revit refuses one is not asked: no one knows how to make it do so. The one count
that CAN be made above 0 on purpose is `FILTER_ELEMENTS_BY_TYPE`'s - a room has no type (QH2).

Written in a cloud container with no Revit; every fragment compiles on 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-24). No routing words changed. **Nothing here has run in Revit.**

**The models are scratch copies, never a working model** - the ones each card's last proof or arrangement used, named
in the job file. The batch runs as one file:

```text
python tools/batch-prove.py tools/jobs/qh-wn7-batch1-revit2020-2026-11-24.yaml --dry-run
python tools/batch-prove.py tools/jobs/qh-wn7-batch1-revit2020-2026-11-24.yaml --session <process id>
```

Its dry run on 2026-11-24: 9 jobs, 9 WOULD RUN. Every run is a read: nothing changes and the undo list gains no entry.

| ID | Do this | Pass looks like |
|---|---|---|
| **QH1** | *`REPORT_DESIGN_OPTIONS` version 2 - Revit 2020. THE NEGATIVE FIRST.* A project with no design option; then Project2 with one option made by hand (Manage > Design Options, one set, one option, saved) | No option: version 1's *"this project has NO design options"* and nothing more, `unresolvedElements` 0. With the option: named under its set and marked primary, as version 1's proof; `unresolvedElements` written down (0 expected) and **no** *"would not say which design option they are in"* sentence while it is 0 **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `report-design-options` is DRAFT at version 2; the only proof on its card is version 1's (2026-09-13, Revit 2024.3, a workshared project with one option made by hand, and *Snowdon Towers* with none). Nothing runs version 2's `unresolvedElements`. **Run 2026-12-03 night (Revit 2024 build 24.3.60.12, Heron session 14440, add-in 0.4.0.0 built from main 0e055742, the owner's laptop, not Revit 2020 as this item asks; rolled back) - VERSION 2'S COUNT HELD; A CARD DEFECT FOUND.** No option: *Project1* (scratch, from the metric architectural template) - `optionCount` 0, finding *"this project has NO design options ..."* and nothing more, `unresolvedElements` 0. With options: *Snowdon Towers Sample Architectural* - `optionCount` 6, *Twisty Trellis* marked primary under *Bandstand Options*, `unresolvedElements` 0, and no *"would not say which design option"* sentence. Not signed: `activeOption` (always *Main Model* when no option is being edited) is filled on the project with no options, so the D-30 negative is never empty - recorded as a card defect (see the PR). Revit 2020 still owed. Run record `brain/proof-drafts/runs/report-design-options.json`. |
| **QH2** | *`FILTER_ELEMENTS_BY_TYPE` version 3 - round 8's arrangement on Project1.* The job's two legs; then BY HAND one room selected and handed in as the exemplar | The job: version 2's walls, `unresolvedType` 0, no *"has no type"* line. The room: `found` 0, `unresolvedType` 1, and the last line of `linkedMatches` *"The element given has no type, so nothing was searched for - found 0 is not "none of this type""* **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed, the room leg is unproved.** `filter-elements-by-type` is PROVEN at version 3 (signed 2026-11-26 by Ajmal PS, commit fcc95933): Revit 2020, *Night Rig 1126* (21,446 elements), session 50628. Its positive took a duct as the exemplar - `found 256`, `unresolvedType 0` - not version 2's walls; its negative was one element with a type (id 392168), `found 0`, `unresolvedType 0`. So the count at 0 is written down and the no-sentence half holds on that model. Not covered: a room handed in as the exemplar - `found 0`, `unresolvedType 1`, and the *"has no type"* line - the one count that CAN be made above 0 on purpose, which is what this item is for. |
| ~~**QH3**~~ | *`REPORT_MASSES` version 2 - P1102 MEP, round 2's arrangement. THE NEGATIVE FIRST.* `masses` NoSuchFamily; then every mass | Negative: version 1's *"No mass matched"*, `skippedMasses` written down, the *"passed over"* sentence there exactly when it is above 0. Every mass: version 1's six masses and lines, `skippedMasses` written down (0 expected), no such sentence |
| **QH4** | *`SELECT_BY_INSULATION` version 3 - Project2, round 1's arrangement.* Ducts, bare then insulated | Both legs as version 2's proof; `unresolvedCoverings` written down (0 expected) and **no** *"would not say what they wrap"* sentence while it is 0 **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed, the bare leg is answered.** `select-by-insulation` is PROVEN at version 3 (signed 2026-11-26, commit fcc95933): Revit 2020, *Night Rig 1126*, session 50628. Bare: `wantInsulated` false, 728 of 728 scanned BARE, `unresolvedCoverings 0`, no *"would not say what they wrap"* sentence. Insulated: `wantInsulated` true on `Ducts` gave 0 of 728 INSULATED, `unresolvedCoverings 0` - the rig has no insulation, so the insulated leg never found a covered element. Not covered: ducts that do carry insulation, which this item's *"bare then insulated"* needs. |
| ~~**QH5**~~ | *`SELECT_BY_ELECTRICAL_CIRCUIT` version 4 - Project1, round 13's arrangement. THE NEGATIVE FIRST.* `circuitKind` power with a name nothing has; then `circuitKind` none | Negative: version 3's *"0 element(s) across 0 circuit(s)"* and **no** *"would not give their loads"* sentence. None: version 3's element on no circuit, `unresolvedCircuits` written down (0 expected), no such sentence while it is 0 **PASSED - matched 2026-12-03 (R7, a cloud session, no Revit) to the card's proof; nothing was run again.** `select-by-electrical-circuit` is PROVEN at version 4 (signed 2026-11-26 by Ajmal PS, commit fcc95933): Revit 2020, *Night Rig 1126* (the *P1102 MEP* copy), session 50628. Negative: `circuitKind=power`, `circuitName=ZZZNOTHINGHERE` - *0 element(s) across 0 circuit(s) with kind containing 'power'...*, `unresolvedCircuits 0`, and only that and *No circuit matched* in `findings` - no *"would not give their loads"* sentence. None: `circuitKind` none - *7 of 973 element(s) with an electrical connector are on NO circuit*, `unresolvedCircuits 0`, no such sentence. The card writes that sentence only when the count is above 0 (`fragment.cs`, `if (unresolvedCircuits > 0)`). Not compared with version 3's single element on *Project1*: the rig held 7. |
| ~~**QH6**~~ | *`REPORT_MEP_PRESSURE_DROP` version 3 - Project1, round 8's arrangement.* Every system; then a name nothing has | Both as version 2's; `skippedSections` written down (0 expected) and no *"could not be read and are in neither the rows"* line under any system while it is 0 **PASSED - matched 2026-12-03 (R7, a cloud session, no Revit) to the card's proof; nothing was run again.** `report-mep-pressure-drop` is PROVEN at version 3 (signed 2026-11-26 by Ajmal PS, commit fcc95933): Revit 2020, *Night Rig 1126*, session 50628. Every system: 51 systems with hydraulics calculated, 0 uncalculated, `skippedSections 0`. A name nothing has (`ZZZ NO SUCH SYSTEM`): 0 systems calculated, `skippedSections 0`. The *"could not be read and are in neither the rows"* line is written only under a system whose unread count is above 0 (`fragment.cs`, `if (unreadHere > 0)`), so with the count at 0 there is none; the proof's 1,150 findings were not read line by line. Not compared line by line with version 2's. |
| ~~**QH7**~~ | *`REPORT_PANEL_CIRCUITS` version 2 - P1102 MEP, Revit's own MEP sample. THE NEGATIVE FIRST.* `panelName` NO-SUCH-PANEL; then empty | Negative: version 1's *"No circuit is fed from a panel named "NO-SUCH-PANEL""*, `unresolvedCircuits` 0. Empty: panels and circuits as Revit's panel schedules show them, `unresolvedCircuits` written down (0 expected) and no *"would not say which panel feeds them"* sentence while it is 0 |
| **QH8** | *`REPORT_AREA_VOLUME_COMPUTATIONS` version 2 - Project2 and Family1, round 3's arrangement.* | Family1: version 1's answer, `unresolvedAreas` 0. Project2: every line as version 1's, `unresolvedAreas` written down (0 expected) and no *"would not say which scheme they belong to"* sentence while it is 0 **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** `report-area-volume-computations` is PROVEN at version 2 (signed 2026-11-24, commit 02d6ab27) on Revit **2024**, and the proof records that its phases ran against different documents (*Night Rig 1124* for the positive, *M_Desk* - a family - for the negative; the active document was *M_Desk*). The positive read 2 area schemes (*Gross Building*, *Rentable*), each with 0 areas on 0 area plans, `unresolvedAreas 0`; the negative is *"the document in front, M_Desk, is a family"*, `unresolvedAreas 0`. So the family leg is answered in kind, but the project leg never met an area or an area plan, and this batch is a Revit 2020 batch. Not covered: *Project2* with areas, on Revit 2020. |
| ~~**QH9**~~ | *`REPORT_SPRINKLER_NETWORK` version 3 - P1102 MEP, after Group PA.* PA's two legs again | `networkJson` exactly as PA1's run gives it, `skippedConnectors` written down (0 expected) and no *"would not say their domain or type"* sentence while it is 0; the negative as PA2 (b), `skippedConnectors` 0 |

**Matched to the recorded proofs, 2026-12-03 (R7, a cloud session with no Revit; issue #1346).** Night 2026-11-26 (commit fcc95933) signed `filter-elements-by-type`, `select-by-insulation`, `select-by-electrical-circuit` and `report-mep-pressure-drop` PROVEN, and night 2026-11-24 (commit 02d6ab27) signed `report-area-volume-computations`; the results below record only the three signed by hand on 2026-11-26. Each item was read against the proof block on its card as `main` holds it; nothing was run again. Struck now: QH5 and QH6 (QH3, QH7 and QH9 were already). Still owed: QH1, QH2, QH4 and QH8; each says which part a proof answers. `report-design-options` is still DRAFT at version 2. No card moved since it was signed, so nothing here is a re-run. The count each of these exists to find - how often Revit refuses these reads - is 0 on every model run so far: `unresolvedCircuits`, `skippedSections`, `unresolvedCoverings`, `unresolvedAreas`, `unresolvedType` and the three already recorded.

### Results, 2026-11-26 - Revit 2020, session 32484, add-in 0.3.0.0 (file `df0d401c52ca05f4`), cards from main `02780d9a4`

**Arranged:** *P1102 MEP* - a fresh scratch copy of Revit 2020's `rme_advanced_sample_project.rvt` in
`%TEMP%\heron-work\p1102` (the installed sample untouched), nothing changed in it. Read-only runs. Proof job
[`qh-p1102-revit2020-...`](../../tools/jobs/qh-p1102-revit2020-2026-11-26.yaml) - **3 PASS** (report-masses v2,
report-panel-circuits v2, report-sprinkler-network v3), drafts waiting for the owner.

| Row | Result |
|---|---|
| QH3, run 2026-11-26 | **PASS** - negative `masses=NoSuchFamily`: *"No mass matched "NoSuchFamily" - an id, or words of its family or type name."*, `skippedMasses` 0, no *"passed over"* sentence. Every mass: **6** masses (*Sporthalle*, four *Giebel*, *Körper 1*), each with its volume, area and heights (*mass 579452 "Sporthalle1 : Sporthalle" (in-place): Gross Volume 2572.77 m3 ...*), `skippedMasses` 0, no such sentence. |
| QH7, run 2026-11-26 | **PASS** - negative `panelName=NO-SUCH-PANEL`: *"No circuit is fed from a panel named "NO-SUCH-PANEL" ..."*, `unresolvedCircuits` 0. Empty: *"19 panel(s), 155 circuit(s) on them, 34 circuit(s) on no panel."*, each panel with its circuits (*PANEL PP-1B - 4 circuit(s), connected load 3420 VA ...*), `unresolvedCircuits` 0, no *"would not say which panel feeds them"* sentence. Not compared line by line with Revit's own panel schedules. |
| QH9, run 2026-11-26 | **PASS** - `systemName=Fire Protection Wet 1`: `elementCount` **29**, as PA1's run, `skippedConnectors` 0, no *"would not say their domain or type"* sentence; `networkJson` not compared character by character with PA1's (that run's record is not in this checkout). Negative `ZZZ No Such System`: `elementCount` 0, *"No fire protection system is named "ZZZ No Such System" in this model."*, `skippedConnectors` 0. |

**Signed 2026-11-26 by Ajmal PS** (his typed word in chat, "Yes, sign four"; signature put on by the session): `report-masses` v2, `report-panel-circuits` v2 and `report-sprinkler-network` v3, card(s) PROVEN.

**`report-design-options` version 3, 2026-12-04 (row 5b-2167, on PR #1764, issue [#1767](https://github.com/Ajmalpshaik/Heron-AI/issues/1767); not run in Revit).** The contract alone changed: `activeOption` is `role: accounting`, so a project with no design options - `optionCount` 0 - can now read as empty. QH1 is run again on version 3 with the same two models and the same expectations. Revit 2020 first, as QH1 asks; on Revit 2024 (*Snowdon Towers Sample Architectural*, six options, and a scratch project with none) version 2 returned the right answer on both on 2026-12-03. **RUN 2026-12-04 on version 3, Revit 2024 (session 37336, add-in 0.4.0.0), by the command line (`validate`, a read) - PASS, SIGNED.** Positive on a scratch copy of *Snowdon Towers Sample Architectural*: *"6 design option(s). Currently editing: Main Model ..."*, each option under its set with `<primary>` on Twisty Trellis and Middle Stair, `unresolvedElements` 0 and no *"would not say which design option they are in"* sentence. Negative on *Project1*, a new project: *"this project has NO design options ..."*, `optionCount` 0 - now judged empty. Signed by Ajmal PS on his standing word; the card PROVEN at version 3. Still owed: the same on Revit 2020 (QH1 asked 2020 first; no 2020 model with a design option is on the PC - one made by hand in Manage > Design Options). Record `%TEMP%\heron-work\session-1204\qh\qh1-2024.json`.
