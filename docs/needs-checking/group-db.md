# Needs checking — Group DB

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-11 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group DB - a family's OmniClass Number read, set, cleared and checked against Revit's own list (2026-10-11)

**Tracked as GitHub issue [#980](https://github.com/Ajmalpshaik/Heron-AI/issues/980) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

On 2026-10-10 a DN50 PN16 gate valve family (Pipe Accessories, Revit 2024) was built through Heron, and
the modeller set its OmniClass Number by hand: `SET_FAMILY_SETTINGS` refused it and no lookup found
anything ([row 5b-422](../fragment-issues/section-5b-rows-401-425.md)). The owner's rules for the repair:
reuse or widen before adding, build it general - every category, every classification field - and
read, set, change, clear and check, not only set.

**What was built, by widening - no new capability.** `SET_FAMILY_SETTINGS` v2 (FRG-DOC-036) takes
"OmniClass Number" - "Classification Number" from Revit 2026 - and writes only a code Revit's own
taxonomy file files under the family's category; anything else is refused with that category's codes
listed, and blank, `none` or `clear` empties it. It reads the code back, all or nothing, and reports
whether Revit filled the title, the title was written from the file, or Revit holds it read-only.
`REPORT_FAMILY_TEMPLATE` v2 (FRG-DOC-037) shows the number and title among the family's settings and
lists the file's codes for the category in `classificationCodes`. `CHECK_FAMILY_STANDARDS` v3
(FRG-QA-021) flags a blank code (a WARN in a family, counted in a project unless `requiredParameters`
names it), a code not in the file, and one filed under another category or none; it checks each
type's Assembly Code against the document's Assembly Code table and its Keynote against the keynote
table, and a missing table is NOT CHECKED. Assembly Code and Keynote keep their setters,
`SET_FAMILY_TYPE_VALUES` in a family and `SET_PARAMETER_VALUES_BY_ID` in a project. The eight family
methods classify right after `SET_FAMILY_CATEGORY`. The two PROVEN cards went back to DRAFT, their
old proofs kept as records.

**Measured without Revit, 2026-10-11.** The built-in parameters were renamed at 2026 with their
numbers kept (`OMNICLASS_CODE` -1002502 is `CLASSIFICATION_CODE` there), so the code finds the name
the running Revit has. The taxonomy is a TAB-separated file no API reads, `OmniClassTaxonomy.txt` to
2025 and `Classification_Taxonomy.txt` from 2026, read from `Application.CurrentUsersDataFolderPath`
only; on Revit 2026 and 2027 it is a 14-line sample ([row 5b-423](../fragment-issues/section-5b-rows-401-425.md)).
All three compile on Revit 2020 to 2027 (`tools/check-fragments-compile.py`), and the eight new
sentences reach their own card on both retrieval backends. **Nothing below has run in Revit.** The
arrangements and commands are in the three job files:
[`set-family-settings-omniclass-2026-10-11.yaml`](../../tools/jobs/set-family-settings-omniclass-2026-10-11.yaml),
[`report-family-template-omniclass-2026-10-11.yaml`](../../tools/jobs/report-family-template-omniclass-2026-10-11.yaml) and
[`check-family-standards-classification-2026-10-11.yaml`](../../tools/jobs/check-family-standards-classification-2026-10-11.yaml),
each read by `batch-prove --dry-run` as 1 WOULD RUN.

Never on the owner's own families - the fire damper and the gate valve open on 2026-10-11 are his and
unsaved. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and
`< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DB1** | Arrange on Revit 2024, from the metric templates: **Heron OmniClass Valve Test** (Pipe Accessory, OmniClass Number blank), **Heron OmniClass Wrong Valve** (Pipe Accessory, OmniClass Number 23.30.10.00 set by hand - a Doors code), **Heron OmniClass Project** (Architectural, the wrong valve loaded) and **Heron OmniClass Clean Project** (Architectural, only the valve test loaded, once its number is set). Save each | the arrangement each job file names. Read the clean project's `offStandard` first with `CHECK_FAMILY_STANDARDS` and empty values: it must be 0 before the run, or re-arrange |
| **DB2** | `python tools/batch-prove.py tools/jobs/set-family-settings-omniclass-2026-10-11.yaml` | positive: `changed` 1, settingReport *OmniClass Number (blank) -> 23.65.55.14.14 Isolation Valves for Liquid Services* and **which title outcome it names** - the first evidence of whether an API write fills OmniClass Title. negative (23.30.10.00): refused naming **Doors**, the 21 Pipe Accessories codes listed, `changed` 0. Look at Family Category and Parameters afterwards anyway - rollback has failed on this PC before (BD1) |
| **DB3** | By hand through `revit_change` on the valve test: the positive twice; *OmniClass Number=23.99.99.99*; *OmniClass Number=clear*; with the code set again, *OmniClass Number=* (nothing after the equals) | `alreadySet` 1 the second time; 23.99.99.99 refused as not in the file, nothing changed; both clears leave it blank, read back. The last settles whether an empty value reaches the fragment as "" (the add-in's NamedValues keeps it, by reading) and whether `Parameter.Set("")` clears |
| **DB4** | The same call with **Heron OmniClass Project** in front | `notAFamily` true, the refusal naming `OPEN_FAMILY_FOR_EDITING` and `LOAD_FAMILY`, nothing changed |
| **DB5** | The second route: Family Category and Parameters in the valve test after DB2's positive is kept | the OmniClass Number and Title Revit shows are the ones the answer reported |
| **DB6** | `python tools/batch-prove.py tools/jobs/report-family-template-omniclass-2026-10-11.yaml`, with the valve test's number set to 23.65.55.14.14 | positive: `classificationCodes` 21 codes, 23.65.55.14.14 among them, and the per-user file's path; templateReport's settings showing the number and title. negative (the project): `notAFamily` true, `classificationCodes` empty. Then a new Detail Item family: it must SAY the file gives Detail Items no code, not come back empty |
| **DB7** | `python tools/batch-prove.py tools/jobs/check-family-standards-classification-2026-10-11.yaml` | positive: `offStandard` 1 or more, the wrong valve's row *filed under Doors in the classification file, not Pipe Accessories* with its fix, `classificationReport` counting it and naming the file. negative (clean project): `offStandard` 0. **If the row says NOT CHECKED instead**, a loaded family's type does not carry the OmniClass Number in its own parameters - an answer to this group, not a failure of the card: read which of the type or its family carries it |
| **DB8** | `CHECK_FAMILY_STANDARDS` through `revit_read` in the Family Editor on each family of DB1, and on a Detail Item family with the number blank | the wrong valve FAIL *filed under Doors*; the valve test PASS; the Detail Item NOT CHECKED. And whether a family document holds an Assembly Code table and a keynote table: a type's Assembly Code reads NOT CHECKED where it does not |
| **DB9** | In the clean project, give one loaded type an Assembly Code that is not in the project's Assembly Code table, through `SET_PARAMETER_VALUES_BY_ID`, then DB7's command against that project | that type off standard, *not in the Assembly Code table*. And whether `ClassificationEntry.CategoryId` is ever filled from the Uniformat file - the *entry for another category* check fires only if it is |
| **DB10** | DB2 and DB6 on **Revit 2026** or **2027**, the arrangement made again from that release's templates | the labels read *Classification Number* and *Classification Title*; a code refused as the SAMPLE file Revit ships, with the path; `classificationCodes` saying the same. And whether Revit 2026 reads its classification file from anywhere else - an Options setting, Revit.ini - [row 5b-423](../fragment-issues/section-5b-rows-401-425.md) |
| **DB11** | DB2, DB6 and DB7 on **Revit 2020** | the same answers as on 2024 for 23.65.55.14.14 and 23.30.10.00, which the 2020 file files the same way - but it differs from 2024's in 45 rows and gives Pipe Accessories **22** codes, not 21 (read 2026-10-11), so the lists are 2020's own. Compiled on all eight releases; what Revit DOES was measured on none |
| ~~**DB12**~~ | The signatures, on the owner's word only, each after its own run and its second route — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept set-family-settings --by "Ajmal PS"`, the same for… |
| **DB13** | First use, not proof: on the owner's word, after DB2 has passed, his DN50 PN16 gate valve gets *OmniClass Number=23.65.55.14.14* through `revit_change` | the number and title read back in Family Category and Parameters. The family is his to save |
| **DB14** | **Does the number survive a commit, a subcategory, a save and a reopen?** [Row 5b-437](../fragment-issues/section-5b-rows-426-450.md): on 2026-10-12, Revit 2020, a number this card wrote read blank about five minutes later with no Heron call between. On **Revit 2020**, from the IMPERIAL Generic Model template, arrange **Heron OmniClass Save Test**: `SET_FAMILY_SETTINGS` *Category=Mechanical Equipment* (`SET_FAMILY_CATEGORY` before 2026-11-01), two extrusions, saved. Then one call per step, with `REPORT_FAMILY_TEMPLATE` read after **every** step: `SET_FAMILY_SETTINGS` *OmniClass Number=23.75.10.24.21.27.27*; `SET_FAMILY_FORM_SUBCATEGORY` both extrusions on a new subcategory *Heron Test Part*; save by hand (Ctrl+S); close the family; reopen it; read. The negative arrangement: the same family again with no subcategory call. Then both on **Revit 2024** | the first step at which the number reads blank - after the set commits, after the subcategory, after the save, or after the reopen - and the extrusions' subcategory at that same step: a blank number with the extrusions still on *Heron Test Part* rules out Undo. Family Category and Parameters showing what the read shows. If the number survives every step, repeat with the owner's earlier sequence before the set - `SET_PROJECT_UNITS`, `ADD_FAMILY_PARAMETERS` (was `ADD_FAMILY_SHARED_PARAMETERS`), `SET_FAMILY_FORMULA`, `FLEX_FAMILY` - before calling row 5b-437 an Undo. Never on the owner's family. **Run once 2026-10-12 on Revit 2020 in a family with NO types: the number survived every step** (row 5b-437 has the reads). Still owed: the same in a family with two types, a shared parameter and a formula; the negative arrangement; and Revit 2024 **Proof read 2026-12-03 (R2, a cloud session, no Revit) - RE-RUN ON THE MERGED CARD. set-family-category was merged into set-family-settings on 2026-11-01 (DEPRECATED), so this row's call cannot be made as written; if the case is still wanted it runs on set-family-settings.** **Rewritten 2026-12-03 (G2, a cloud session, no Revit; row 5b-437, issue #944):** the arrangement now names the live cards - `SET_FAMILY_SETTINGS` *Category=* (version 4 took `SET_FAMILY_CATEGORY`'s job) and `ADD_FAMILY_PARAMETERS` (which took `ADD_FAMILY_SHARED_PARAMETERS`'s) - so the row can be run as written. What it owes is unchanged: a family with two types, a shared parameter and a formula; the negative arrangement; and Revit 2024. |
| **DB15** | **Does `REPORT_FAMILY_TEMPLATE` v3 read the family's length units right?** On 2026-10-12, Revit 2020, an outdoor unit family was built in a template whose Length showed Feet and fractional inches; the geometry was right and every dimension read in feet and inches, found only afterwards. v3 (FRG-DOC-037) puts a units line on `templateReport` and a finding when it is not metric, and the eleven family methods check it at step 0. Compiles on Revit 2020 to 2027; **nothing has run in Revit.** On **Revit 2020**, arrange **Heron Units Imperial Test** (a new family from the IMPERIAL Generic Model template) and **Heron Units Project**, then run [`report-family-template-units-2026-10-12.yaml`](../../tools/jobs/report-family-template-units-2026-10-12.yaml). By hand after: a family from the METRIC Generic Model template, and `REPORT_PROJECT_UNITS` on both families. Then both families on **Revit 2024**. Never on the owner's families | the imperial family's units line reading *Feet and fractional inches*, its rounding as Manage > Project Units shows it, and *IMPERIAL*, with the finding naming `SET_PROJECT_UNITS` and a Metric template; the metric family reading *Millimeters* and *metric* with NO units finding; the project reporting nothing; `REPORT_PROJECT_UNITS`'s Common: Length row naming the same unit as the units line in each; the same on 2024 **Proof read 2026-12-03 (R2, a cloud session, no Revit) - RE-RUN ON VERSION 5. This item names report-family-template version 3; the card has moved on to version 5 (PROVEN 2026-11-24). The proof read for version 5 was not matched to this item's own case, so it is not struck - run it on version 5.** |

## The run of 2026-10-18 (Revit 2020, Family4) - the OmniClass half, NOT the DB job file

`validate --write`, rolled back, on Family4 (Duct Accessories, OmniClass Number blank): `OmniClass Number=23.75.70.11.14.14` - `changed 1`, *OmniClass Number (blank) -> 23.75.70.11.14.14 Dampers for Air Ductwork - Revit filled OmniClass Title*; negative `OmniClass Number=none` on the blank family - `changed 0`, `alreadySet 1`. Run record kept outside the repository; the card's proof is the Work Plane-Based pair ([Group BS](group-bs.md)). DB1-DB8 as written - Revit 2024, the valve test families, the job file - were NOT RUN.
