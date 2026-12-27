# Needs checking — Group MM

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group MM - Manage > Mechanical Settings, Analyze > Energy Settings and Create Energy Model, and Insert > Import gbXML - read and change the duct and pipe settings and the energy settings for the whole model, build the energy analytical model, and import a gbXML file: `REPORT_MECHANICAL_SETTINGS`, `SET_MECHANICAL_SETTINGS`, `REPORT_ENERGY_SETTINGS`, `SET_ENERGY_SETTINGS`, `CREATE_ENERGY_MODEL`, `IMPORT_GBXML` (2026-11-02)

**Tracked as GitHub issue [#906](https://github.com/Ajmalpshaik/Heron-AI/issues/906) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #906).** Struck: none. Still owed: MM0 - MM8. Four cards are PROVEN at version 1 on **Revit 2020** or 2024 (`report-mechanical-settings`, 2026-11-13, P1102 MEP; `set-mechanical-settings` and `set-energy-settings`, 2026-11-14, P1102 MEP; `report-energy-settings`, 2026-11-14, *Heron MG Analytical*, Revit 2024) and `create-energy-model` at version 1 (2026-11-26, *Night Rig 1126*, Revit 2020); `import-gbxml` is still DRAFT with no proof. Each proof is the card's D-30 pair, on other cases than these items name, and none read a value against the dialog. Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

Asked for as three gaps on Revit's ribbon: *"Mechanical Settings: duct (and pipe) settings - read and set
DuctSettings values: connector separator, flat-on-top/bottom annotations, duct fitting annotation size, air
density/viscosity, rise/drop symbols"*, *"Energy settings (Analyze > Energy Settings) - read and set
EnergyDataSettings (building type, ground plane, project phase, analytical mode, export category) and, if the
API allows from a fragment, create the energy analytical model"* and *"gbXML import (Insert > Import gbXML)"*.
Nothing in Heron read or changed either dialog, built an energy model or imported gbXML: `brain/heron_retrieve.py`
on a scratch store of this tree (Revit 2024) sent the questions to `REPORT_STRUCTURAL_SETTINGS`,
`REPORT_ELECTRICAL_SETTINGS`, `REPORT_CONNECTORS` and `REPORT_DUCT_CONDUIT_SIZES` (reads of other things) and the
changes to `ADD_FAMILY_CONNECTOR`, `EDIT_MEP_SIZES`, `SET_SUN_SETTINGS`, `CREATE_ANALYTICAL_ELEMENTS`,
`IMPORT_IMAGE` and `LOAD_FAMILY`. `RUN_HEATING_COOLING_LOADS` (Revit 2027) reads four Energy Settings into its
report and sets none; it was not edited.

| What | Where | What it does |
|---|---|---|
| `REPORT_MECHANICAL_SETTINGS` (READ) | [`brain/fragments/report-mechanical-settings`](../../brain/fragments/report-mechanical-settings/fragment.yaml) | Reads Duct Settings and Pipe Settings in the names the write takes: annotation scale for single line fittings, fitting annotation size, air density and air dynamic viscosity, the rectangular / round / oval duct size prefix, separator and suffix, pipe size prefix and suffix, connector separator, flat on top / bottom, set up / down from center and bottom, centerline, rise/drop annotation size. `show` duct, pipe or all |
| `SET_MECHANICAL_SETTINGS` (ADMIN) | [`brain/fragments/set-mechanical-settings`](../../brain/fragments/set-mechanical-settings/fragment.yaml) | A table of `name=value` - text as written (`""` for empty), sizes in millimetres, density kg/m3, viscosity Pa-s. A name both pages have, given without "duct" or "pipe", is taken for `system` (duct, pipe or both) and refused naming both when there is none. The **rise/drop symbols** are refused by name - no Duct or Pipe Settings member on any release, Revit holds them on each system type |
| `REPORT_ENERGY_SETTINGS` (READ) | [`brain/fragments/report-energy-settings`](../../brain/fragments/report-energy-settings/fragment.yaml) | Reads Energy Settings in the names the write takes - building type, ground plane, project phase, analysis mode, export category and complexity, thermal properties, building envelope, construction class, service type, report type, use current view only (2024+), sliver space tolerance, grid cell size, core offset, perimeter zones, target glazing, energy model, heating credits - and whether there is an energy analytical model, with its counts |
| `SET_ENERGY_SETTINGS` (ADMIN) | [`brain/fragments/set-energy-settings`](../../brain/fragments/set-energy-settings/fragment.yaml) | A table of `name=value`. A choice is one of Revit's own on the release that runs (read with `Enum.GetNames`) and is put to Revit's own `Check...` method before anything is written; a level or phase by name; lengths in millimetres. The location is refused and sent to `SET_PROJECT_LOCATION` |
| `CREATE_ENERGY_MODEL` (MODIFY) | [`brain/fragments/create-energy-model`](../../brain/fragments/create-energy-model/fragment.yaml) | `EnergyAnalysisDetailModel.Create` from the Energy Settings as they are - `Create(Document)` on 2027, `EnergyModelType.AnalysisMode` on 2022-2026, building elements only on 2020-2021 (any other mode refused by name). Counts the analytical spaces, surfaces and openings; names a model already there and what became of it |
| `IMPORT_GBXML` (MODIFY) | [`brain/fragments/import-gbxml`](../../brain/fragments/import-gbxml/fragment.yaml) | `Document.Import(path, new GBXMLImportOptions())` inside the caller's transaction; every element new afterwards handed back and counted by category. A family, no file, a missing file or not .xml / .gbxml refused first |

Both settings writes: everything parsed before anything is written, so a bad entry changes nothing; a setting
**Revit** refuses is answered with Revit's own words, every setting already written in that call put back,
`refused` says NOTHING WAS CHANGED; a put-back that fails throws and the caller's transaction rolls back. `before`
and `after` read every setting back; one that reads back different throws.

**Why ADMIN.** Graded as `SET_STRUCTURAL_SETTINGS` and `SET_PROJECT_UNITS` are ([D-106](../DECISIONS.md)): both
dialogs are how the project is set up for everybody - every duct and pipe tag's separator and suffix, every duct
pressure loss Revit works out, and every energy model, gbXML export and loads run. So neither write can be sent
by `batch-prove` or `try-once`; each is proved by name with the owner's Admin switch on.
`CREATE_ENERGY_MODEL` and `IMPORT_GBXML` make elements and are MODIFY.

**What is done and what is not.** All six compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-02, a Linux container). Every Revit member was read off the shipped
assemblies of all eight with `tools/api-surface --members`; the per-release members are named in each card's
`compatibility-note`. **Nothing here has run in Revit.** All six are DRAFT. **Only Revit can settle**, and
MM3-MM7 record: whether the fitting and rise/drop annotation sizes and the energy lengths are held in feet, as
converted ([row 5b-1449](../fragment-issues/section-5b-rows-1426-1450.md)); whether Revit holds the glazing
percentage as 40 or 0.4, and what turning the energy model switch does by itself
([row 5b-1450](../fragment-issues/section-5b-rows-1426-1450.md)); what `EnergyAnalysisDetailModel.Create` does with
a model already there ([row 5b-1451](../fragment-issues/section-5b-rows-1451-1475.md)); and **whether the gbXML
import runs inside the host's transaction at all** - the assembly carries no "close the transaction" refusal for
it, but that is not a run ([row 5b-1452](../fragment-issues/section-5b-rows-1451-1475.md)).

**Routing.** Measured through `heron_retrieve.find` on fresh scratch stores of the tree at `0634fb7` and of this change, Revit 2024, with and without the host's question flag (the `READ` ceiling), over every declared utterance and routing-table sentence of the library and 26 probes. Every sentence the six cards declare reaches its card by identity; *"what are the mechanical settings"*, *"what are the energy settings"* and *"which phase is the energy analysis using"* reach the two reads with and without the flag. Two made-up questions reach a settings write without the flag (a read with it), two made-up requests still miss `SET_MECHANICAL_SETTINGS`, and *"put it back"* flipped again between two cards that do not claim it - [row 5b-1453](../fragment-issues/section-5b-rows-1451-1475.md), OPEN. *"make it mechanical equipment and work plane based"*, claimed by `SET_FAMILY_SETTINGS`' own table, moved on one intermediate store and is now declared there (card text only). A first draft pushed `tests/test_routing_phrases.py`'s *"put the duct tags above the ducts with a leader"* off `OFFSET_TAGS_FROM_HOST`; the two mechanical cards were reworded until it came back, and that suite fails exactly its known seven. `tools/check-routing.py`: no question answered by a write.

**The models - scratch, any one release 2020 to 2027.** Never a working model. Every run below is rolled back
except MM1's arrangement. The job file is
[`tools/jobs/mechanical-energy-gbxml-mm-2026-11-02.yaml`](../../tools/jobs/mechanical-energy-gbxml-mm-2026-11-02.yaml)
(the two reads, `CREATE_ENERGY_MODEL` and `IMPORT_GBXML`; `--dry-run` reads it back and sends nothing). Every line
below with `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **MM0** | *Open.* Any release 2020 to 2027. New projects saved under `%TEMP%\heron-work`: "Heron MM Mechanical" and "Heron MM gbXML" from the metric mechanical template, "Heron MM Energy" from the metric architectural template; any family saved as "Heron MM Family"; Changes and Admin on at the ribbon | The title bar names the scratch project **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** Nothing recorded. |
| **MM1** | *Arrange, and KEEP it.* In "Heron MM Mechanical" one tagged rectangular duct and one pipe on Level 1. In "Heron MM Energy" four walls, a floor and a roof enclosing one room on Level 1, a Level 2, Energy Settings' analysis mode "building elements". Save each. Export "Heron MM Energy" with File > Export > gbXML to `%TEMP%\heron-work\heron-mm.xml`; make `not-gbxml.xml` from any text file. Write down Mechanical Settings > Duct Settings and Pipe Settings, and Analyze > Energy Settings, by eye | The values recorded **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** The arrangement and the by-eye record of the dialogs; nothing recorded. |
| **MM2** | *REPORT_MECHANICAL_SETTINGS - D-30 pair.* The job file's first job | Positive (`show duct`): ductSettings as MM1 recorded. Negative (`show pipe`): ductSettings empty, pipeSettings filled **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** The card's proof tracked `show=duct` (19 settings), `show=pipe` (12) and `show=all` (31) on Revit 2020, P1102 MEP, which fits this pair. Not run: the comparison with MM1's by-eye record, which is not made. |
| **MM3** | *SET_MECHANICAL_SETTINGS, NEGATIVE FIRST.* `validate --in "Heron MM Mechanical" --allow-publish --write --set "settings=duct connector separator=#" --negative-set "settings=connector separator=#" set-mechanical-settings` (the fragment name goes last, after `--in`; the client ignores a line that puts it first); then by hand, rolled back, `duct fitting annotation size=5; air density=1.25 kg/m3`, `connector separator=/` with `system=both`, `duct rise drop symbol=Dot`, `duct fitting annotation size=3 in` | Negative: changed 0, *on both Duct Settings and Pipe Settings*, settings as MM1. Positive: changed 1, `after` *duct connector separator "#"*. **RECORD** that 5 mm reads back as 5 mm in the dialog (row 5b-1449) and that 1.25 kg/m3 shows as 1.25 in the project's units; the rise/drop symbol refused by name; inches refused **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** The proof's positive changed one setting and its negative was an unknown setting name (`changed 0`). Not run: this item's own negative (a name with no *duct* or *pipe*, refused on both pages) and the by-hand cases. |
| **MM4** | *REPORT_ENERGY_SETTINGS - D-30 pair.* The job file's second job | Positive: energySettings as MM1 recorded, energyModelExists false. **RECORD** the glazing percentage beside the dialog's (row 5b-1450). Negative (the family): settingsRead 0 **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** Run on 2026-11-14 night (Revit 2024, run record below) and signed: `settingsRead 19`, negative the family `settingsRead 0`. The one reading still owed is the glazing percentage against the dialog (row 5b-1450), which is why it stays. |
| **MM5** | *SET_ENERGY_SETTINGS, NEGATIVE FIRST.* `validate --in "Heron MM Energy" --allow-publish --write --set "settings=building type=office" --negative-set "settings=building type=spaceship" set-energy-settings` (the fragment name goes last, after `--in`; pick another type if the template already says office); then by hand, rolled back, `ground plane=Level 1; export category=spaces`, `target percentage glazing=40`, `location=London`, `sliver space tolerance=1 ft`, `energy model=<the opposite of MM1's>` | Negative: changed 0, *not one of Revit's choices* with Revit's list. Positive: changed 1, `after` *building type office*, the dialog shows Office. The glazing: 40% in the dialog. **RECORD** whether the energy model switch built or removed an energy model by itself (REPORT_ENERGY_SETTINGS afterwards) **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** The proof's positive changed one setting and its negative was an unknown setting name. Not run: this item's bad choice (*spaceship*) and the by-hand cases. |
| **MM6** | *CREATE_ENERGY_MODEL - D-30 pair, NEGATIVE FIRST.* The job file's third job; then by hand in a copy, the positive KEPT once and run again | Negative (the family): refused, nothing made. Positive: an energy model id, analyticalSpaces 1 or more, surfaces 6 or more. The second run: **RECORD** rebuilt in place, replaced, or a second model beside the first (row 5b-1451) **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** The card's D-30 pair is answered: positive on *Night Rig 1126*, Revit 2020, an energy model made (id 1021675, 94 analytical spaces, 1,002 surfaces, 84 openings), rolled back; negative the family, refused. Not run: the kept run and a second run, to record rebuilt, replaced or doubled (row 5b-1451). |
| **MM7** | *IMPORT_GBXML - D-30 pair, NEGATIVE FIRST.* The job file's fourth job, the two paths written out in full | Negative (`not-gbxml.xml`): Revit refuses, nothing kept. Positive (`heron-mm.xml`): imported lists the new elements, counted by category. **RECORD first whether Revit ran the import inside the host's transaction at all** (row 5b-1452) **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** `import-gbxml` has no proof. Nothing recorded. |
| **MM8** | *The second route.* Mechanical Settings > Duct Settings, Analyze > Energy Settings, Analyze > Create Energy Model and Insert > Import gbXML by hand on copies of the same saved files | The same values, the same counts, the same categories; one Ctrl+Z takes each Heron run back as one entry **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #906) - still owed.** The second route by hand. Nothing recorded. |

### Run record - 2026-11-14 night, Revit 2024 (session 3592), the owner asleep

`tools/jobs/structural-energy-settings-reads-revit2024-2026-11-14.yaml`, its second job, on *Heron MG Analytical*
(Heron-made, metric structural analysis template) in place of *Heron MM Energy* and *Heron Flag Test* in place of
*Heron MM Family*: `PASS`, draft written (gap *no second route*).

| # | Result | What was seen |
|---|---|---|
| MM4 | **PASS, one reading owed** | Positive `settingsRead 19`: *"Energy Settings - building type office; ground plane "Level 1"; project phase "New Construction"; analysis mode conceptual masses and building elements; ... sliver space tolerance 304.8 mm; analytical grid cell size 914.4 mm; core offset 4572 mm; divide perimeter zones yes; target percentage glazing 0 %; energy model no ..."* and *"This model holds no energy analytical model"*. Negative, the family: `settingsRead 0`, *"The document in front is a family. Energy Settings are a project's, so nothing was read."* **The glazing figure:** the card reads `PercentageGlazing` as a fraction (`CheckRangeOfPercentageGlazing(50.0)` false; Revit's note: *"not between 0.00 and 0.95"*) and prints it times 100 - so *0 %* is what this template holds. Whether Analyze > Energy Settings shows 0 % here is the owner's eye (row 5b-1450) |

**Signed 2026-11-15, as Ajmal PS, on the owner's word** (*"Yes, sign all ten"*), commit 6c3c49d3 - `report-energy-settings` PROVEN (MM4). The glazing figure is still for his eye.

### Run on Revit 2024, 2026-12-27 (evening)

Cards from main `dba1e2284`, on a scratch project, changes kept in it. Run by the session that had Revit open and
written up by one that had none, from its replies. **No run here is a proof: nothing is signed or promoted.** A row
not named here did not run.

| ID | Result | Left |
|---|---|---|

| MM3 | **Part, PASS.** `set-mechanical-settings` v1: `connector separator=#` REFUSED as on both Duct and Pipe Settings; `duct connector separator=#` `changed 1`, read back, kept | the by-hand cases (5 mm in the dialog, air density, rise/drop, inches) |
| MM5 | **Part, PASS.** `set-energy-settings` v1: `building type=spaceship` REFUSED with Revit's list; `building type=school or university` `changed 1`, read back, kept. A type the model already had read KEPT with nothing counted: that word is being repaired in another session | the by-hand cases, the dialog look, the energy model switch |
| MM6 | **Part.** `create-energy-model` v1: a model made (id 1595652, 185 surfaces, 19 openings, **0 analytical spaces** - the reply said nothing enclosed was found), kept. Run again: **REPLACED** - id 1595652 gone, 1595871 new, and the reply said so. That answers [row 5b-1451](../fragment-issues/section-5b-rows-1451-1475.md) on 2024 | a positive with 1 or more spaces; the family negative |

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

**MM7 runs from a job file** - the earlier two cannot (`C:\Users\you\...`, and FILL IN). Revit 2024, *Heron MM gbXML* open, heron-mm.xml and not-gbxml.xml made as MM1 says; check the three `# OWNER:` lines in the file first.

```bash
python tools/batch-prove.py tools/jobs/j2-ready-gbxml-insert-views-revit2024-2026-12-09.yaml --only import-gbxml --dry-run
python tools/batch-prove.py tools/jobs/j2-ready-gbxml-insert-views-revit2024-2026-12-09.yaml --only import-gbxml --session <pid>
```

**Look at:** the negative's refusal, then the positive's `imported` and the counts by category. **The answer first:** did Revit run the import inside Heron's transaction at all? A refusal saying it cannot is the result row 5b-1452 waits on (the card is then retired) - write it in MM7, not as a failed job.

Written by session J15 in a cloud session with no Revit. **Nothing here has run.** Any one release 2020-2027, the scratch files MM0 names.

- **MM0, MM1 - by hand.** As the rows say. Write the three dialogs down by eye before anything runs.
- **MM2, MM4, MM6 - chat, the cards are PROVEN.** *"Show the duct settings."* - every value = MM1's record (MM2). *"Show the energy settings."* - write the glazing percentage beside the dialog's (MM4, row 5b-1450). *"Create the energy model."* **Keep**, then the same again - write down rebuilt in place, replaced, or a second model (MM6, row 5b-1451).
- **MM3, MM5 - commands, Admin on in Settings.** Exactly the `validate` lines in the rows (negative first). **Pass:** negatives `changed 0` with the names/choices refused; positives `changed 1`. Record 5 mm, 1.25 kg/m3, 40% glazing as the dialog shows them.
- **MM7 - job file.** Type the two paths, then `python tools/batch-prove.py tools/jobs/j15-1004-import-gbxml-2026-12-09.yaml --dry-run`, then with `--session <pid>`. (The older `mechanical-energy-gbxml-mm-2026-11-02.yaml` names a user `you` in its paths.) **Pass:** negative refused, positive `imported` by category. Record whether the import ran inside the transaction (5b-1452).
- **MM8 - by hand.** The four dialogs on copies of the same files; same values and counts; one Ctrl+Z per Heron run.

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #906.

Only the items issue #906 owes: MM3 (row 5b-1449), MM4's glazing look and MM5 (row 5b-1450), MM6 (row 5b-1451).
All four cards are PROVEN, so no job file runs these; each is a hand command (rolled back) or a sentence in the
chat (Keep or Discard). Models: MM0's saved scratch projects "Heron MM Mechanical" and "Heron MM Energy", any
release 2020 to 2027 - write which. Changes **and Admin** on at the ribbon for the two settings writes. Every
command: in the Heron folder, after `set HERON_CLIENT_ID=heron-pc`, with `--session <pid>` when two Revits are
open. **`--in` goes before the fragment's name** - the commands in MM3 and MM5's rows above put it after, and the
client prints its usage and sends nothing.

- **MM3 - the negative and the positive, rolled back.**
  `python mcp/client/heron_bridge_client.py validate --in "Heron MM Mechanical" set-mechanical-settings --allow-publish --write --set "settings=duct connector separator=#" --negative-set "settings=connector separator=#"`.
  Pass: negative `changed 0`, refused naming both Duct and Pipe Settings; positive `changed 1`, `after` duct
  connector separator "#". Fail: the negative changes anything.
- **MM3 - 5 mm in the dialog (the look, row 5b-1449).** "Heron MM Mechanical" in front, type in the chat:
  *"Change Mechanical Settings with SET_MECHANICAL_SETTINGS: duct fitting annotation size=5"*. If the chat offers
  the read REPORT_MECHANICAL_SETTINGS instead, say *"no, the change, SET_MECHANICAL_SETTINGS"* (row 5b-1453).
  Press **Keep**. Open Manage > MEP Settings > Mechanical Settings > Duct Settings. Pass: Duct Fitting
  Annotation Size reads **5 mm**. Fail: any other number (1524 mm or 0.4 mm means a feet mistake) - write what it
  shows. Then Ctrl+Z once and check it is back to MM1's value.
- **MM4 - the glazing figure (owner's eye, row 5b-1450).** "Heron MG Analytical", Revit 2024 (the model MM4 ran
  on). Type: *"What are the energy settings?"* and note `target percentage glazing`. Open Analyze > Energy
  Settings. Pass: the dialog's Target Percentage Glazing is the same figure (0 % on that run).
  Fail: a different figure - write both.
- **MM5 - the bad choice, rolled back.**
  `python mcp/client/heron_bridge_client.py validate --in "Heron MM Energy" set-energy-settings --allow-publish --write --set "settings=building type=office" --negative-set "settings=building type=spaceship"`
  (if the template already says office, use another type). Pass: negative `changed 0`, "not one of Revit's
  choices" with Revit's list; positive `changed 1`. Fail: the negative writes anything.
- **MM5 - the energy model switch (row 5b-1450).** "Heron MM Energy" in front. Type *"What are the energy
  settings?"* and note `energy model` and whether an energy analytical model exists. Then: *"Change Energy
  Settings with SET_ENERGY_SETTINGS: energy model=<the opposite>"*, **Keep**, and *"What are the energy
  settings?"* again. Record: did an energy analytical model appear or go by itself? Pass: recorded either way, in
  Revit's counts. Then *"Change Energy Settings with SET_ENERGY_SETTINGS: target percentage glazing=40"*, Keep;
  Pass: Energy Settings shows 40 %. Fail: 0.4 % or 4000 %. Ctrl+Z after each.
- **MM6 - a second run (row 5b-1451).** A saved copy of "Heron MM Energy" (or of Night Rig 1126, Revit 2020,
  where the proof ran - its analysis mode is building elements). Type: *"Create the energy model from the energy
  settings."* **Keep.** Then *"What are the energy settings?"* - note the energy model's id and counts. Type the
  same create sentence again, **Keep**, and read again. Record one of three: **rebuilt in place** (same id),
  **replaced** (new id, one model), or **a second model beside the first**. Pass: one of the three recorded with
  the ids. Fail: Revit's error, or the reply's count disagreeing with the read.
