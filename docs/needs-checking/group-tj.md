# Needs checking — Group TJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TJ - REPORT_FAMILY_PARAMETER_USE version 1 says what uses each family parameter and which drive nothing - PARTLY RUN ON REVIT 2024 (2026-12-19)

**Tracked as GitHub issue [#2018](https://github.com/Ajmalpshaik/Heron-AI/issues/2018) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Struck 2026-12-27 from the records on this page (nothing was run again): TJ2, TJ4, TJ5 and TJ7.** Written
by a session with no Revit: the results below record each PASS on Revit 2024, on *Heron TJ0 Rig*, on
`report-family-parameter-use` version 2, which has not moved since. The other rows are as they were.

**Why:** [row 5b-2290](../fragment-issues/row-5b-2290.md). During family housekeeping on 2026-12-13 Ajmal PS asked
for "unused lines, unused parameters, everything", and no tool said which family parameters drive nothing: it was
worked out by hand from three reports, and a parameter labelling a dimension between reference planes
(*Overall_Right*) could not be seen at all. [`report-family-parameter-use`](../../brain/fragments/report-family-parameter-use/fragment.yaml)
(new, DRAFT, READ) lists every family parameter with what uses it - another parameter's formula, a dimension label
with the two ends it measures named, an array's count, a linked form, nested or connector field - follows formula
chains, and splits the ones that drive nothing into information only, Material parameters no form uses, and
probably leftover, by the parameter's kind, never by its name. It re-reads `DELETE_FAMILY_PARAMETERS`' own
detection. Compiles on Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-18).

**Where:** Revit 2024 first (owed LOCAL, Ajmal PS's PC). **A scratch copy, never a working family.**

**One job file for the proof legs:** [`tools/jobs/family-parameter-use-tj-2026-12-18.yaml`](../../tools/jobs/family-parameter-use-tj-2026-12-18.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| **TJ0** | **Set up the copy, KEPT.** A disk copy of a family with two named reference planes and a solid extrusion, and a nested family and a connector (any duct or pipe accessory copy will do). Add and wire: *TJ_Width* (Length) labelling a dimension between two named planes; *TJ_Half* (Length) = *TJ_Width* / 2, labelling nothing; *TJ_Overall* (Length) = *TJ_Width* + 100, labelling a dimension; *TJ_Show* (Yes/No) on the extrusion's Visible; *TJ_Body_Material* on its Material; the nested family's Length linked to *TJ_Nested_Length*; the connector's Diameter or Width linked to *TJ_Diameter*; and, labelling nothing, *TJ_Spare_Material* (Material), *TJ_Airflow* (Air Flow), *TJ_Note* (Text), *TJ_Spare_Len* (Length), and two SHARED ones from any shared parameter file, *TJ_Shared_Material* (Material) and *TJ_Shared_Len* (Length); *TJ_Duct_Size* (Duct Size) labelling nothing; *TJ_Count* (Integer) as the count of an array; *TJ_Velocity* (Length) read only by a SHARED Air Flow *TJ_Shared_Flow* = *TJ_Velocity* * 1. Heron sets these up: ADD_FAMILY_PARAMETERS and ADD_FAMILY_SHARED_PARAMETERS, SET_FAMILY_FORMULA, LABEL_FAMILY_DIMENSION, LINK_FAMILY_PARAMETER - or start from a scratch copy of a family that already has a label, a formula, a nested link and a connector link | Each reads back in Family Types; save the copy |
| **TJ1** | **The read, by name.** `revit_read` capability REPORT_FAMILY_PARAMETER_USE, nameContains *TJ_* | *TJ_Width*, *TJ_Overall*, *TJ_Show*, *TJ_Body_Material*, *TJ_Nested_Length*, *TJ_Diameter* USED, each with its use; *TJ_Width*'s line names both reference planes **by name**, the dimension's reading and *TJ_Overall*'s formula; *TJ_Half* and *TJ_Spare_Len* in probablyLeftover; *TJ_Spare_Material* in unusedMaterials with its finding; *TJ_Airflow* and *TJ_Note* in informationOnly; *TJ_Shared_Material* in unusedMaterials (shared does not hide it); *TJ_Shared_Len* in informationOnly as "a shared Length"; *TJ_Duct_Size* in probablyLeftover; *TJ_Count* USED by its array; *TJ_Velocity* in informationOnly, feeding *TJ_Shared_Flow*; element count the same before and after |
| ~~**TJ2**~~ | **The chain.** Add *TJ_Chain* (Length) and set *TJ_Half* = *TJ_Chain* / 2; run TJ1 again | *TJ_Chain* in probablyLeftover, "read only by the formula of "TJ_Half", which drive(s) nothing"; *TJ_Width* still USED through its label **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, *Heron TJ0 Rig*, and again on version 2 (`tj1-fixed.json`). |
| **TJ3** | **The proof legs, rolled back.** The job file | Positive as TJ1; negative (*ZZZ_Not_A_Parameter*) parameterCount 0, scanned non-zero |
| ~~**TJ4**~~ | **Not a family.** With a project in front | notAFamily true and a finding saying so **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, *Project1* in front, on version 2 (`tj4-fixed.json`). |
| ~~**TJ5**~~ | **NOT ESTABLISHED, asked here:** a nested family instance whose **Label** (its type) is set to a Family Type parameter - is that parameter listed USED? It is read through `AssociatedParameters`, which has not been seen to carry it | Either USED with the nested family named, or DRIVES NOTHING - write down which; the second is a defect row **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, *Heron TJ0 Rig*: version 1 drove nothing (a defect), version 2 reported USED (`tj5-fixed.json`). |
| **TJ6** | **Revit 2020** (D-131) | TJ1 to TJ4 answer the same; the kinds print as 2020 names them; *TJ_Duct_Size* still in probablyLeftover (2020 calls the kind HVACDuctSize) |
| ~~**TJ7**~~ | **A type catalogue.** Save a *.txt* catalogue beside the copy naming *TJ_Width* and run TJ1 | typeCatalogue names the file and *TJ_Width*, and *TJ_Width*'s line says "set by the type catalogue" **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, *Heron TJ0 Rig*, and again on version 2 (`tj1-fixed.json`). |

**Promotion waits on TJ1 to TJ4 and TJ5's answer.** TJ6 and TJ7 are wanted but do not hold it back. The owner signs (D-30); nobody else may.

### Results, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

| Row | Result |
|---|---|
| TJ3 | **PASS** - on a disk copy of a QPDC flow bar family (*Heron TJ FlowBar Copy*), `nameContains` *Plenum_*: `parameterCount` 8, Plenum_Length / Plenum_Lift / Plenum_Mouth_Height USED by the nested plenum's Length / Elevation from Level / Face_Height; *ZZZ_Not_A_Parameter*: 0 |
| TJ0 to TJ2, TJ4 to TJ7 | NOT RUN - TJ0 is a kept setup |

REPORT_FAMILY_PARAMETER_USE stays DRAFT.

### Results, 2026-12-19 (afternoon) - Revit 2024 build 24.3.60.12, session 52332 (Revit restarted after the morning's 48708), add-in 0.5.0.0, scratch copies under %TEMP%\heron-work only

**TJ0 rig, KEPT and saved:** `%TEMP%\heron-work\tj\Heron TJ0 Rig.rfa`, a disk copy of the QPDC flow bar supply family (the morning's *Heron TJ FlowBar Copy*). Built through PROVEN cards only: `ADD_FAMILY_PARAMETERS` renamed *Inlet_1_Offset* -> *TJ_Width* (labels "Face Left" to "Inlet 1"), *Plenum_Length* -> *TJ_Nested_Length* (nested plenum Length), *Inlet_8_Offset* -> *TJ_Overall*, and added the rest; `SET_FAMILY_FORMULA` *TJ_Overall* = TJ_Width + 100 mm, *TJ_Half* = TJ_Width / 2; `EXTRUDE_BETWEEN_PLANES` a host box, `LINK_FAMILY_PARAMETER` its Visible = *TJ_Show*, Material = *TJ_Body_Material*; `ADD_FAMILY_CONNECTOR` a round Supply Air duct connector on it sized by *TJ_Diameter*; `ARRAY_FAMILY_FORMS` nested inlet collar 7650, count = *TJ_Count*. **Not as the row asks:** `Length` could not be renamed (shared - refused by name, nothing changed); shared ones are the QPDC file's *Casing_Material* (Material), *Unit_Height* (Length) and *Supply_Air_Width* (Duct Size), added without writing the file, in place of *TJ_Shared_Material* / *TJ_Shared_Len*; a NON-shared Duct Size *TJ_Duct_Size* was not made - `ADD_FAMILY_PARAMETERS` takes no Duct Size kind; *TJ_Velocity* / *TJ_Shared_Flow* not made - a Length times 1 is not an Air Flow, Revit would refuse that formula.

| Row | Result |
|---|---|
| TJ1 | **PASS** (`nameContains` *TJ_*, 13 of 93): USED - *TJ_Width* *"labels dimension 7629 from "Face Left" to "Inlet 1" in "Ref. Level" reading 1000; read by the formula of "TJ_Half" ...; read by the formula of "TJ_Overall" = TJ_Width + 100 mm"*, *TJ_Overall* (labels 7636, reading 1100), *TJ_Show* ("Visible" of 13452), *TJ_Body_Material* ("Material" of 13452), *TJ_Nested_Length* (nested Length), *TJ_Diameter* ("Diameter" of connector 13466), *TJ_Count* (*"the count of array 13527"*); probablyLeftover *TJ_Half*, *TJ_Spare_Len* (and *TJ_Velocity*, see above); unusedMaterials *TJ_Spare_Material*; informationOnly *TJ_Airflow*, *TJ_Note*. Shared: *Casing_Material* in unusedMaterials (*"a shared Material parameter no form ... uses"* - shared does not hide it); *Unit_Height* informationOnly *"a shared Length"*; *Supply_Air_Width* informationOnly *"a shared Duct Size"*. Element count 1,909 before and after |
| TJ2 | **PASS** - *TJ_Chain* added, *TJ_Half* = TJ_Chain / 2: *TJ_Chain* in probablyLeftover, *"read only by the formula of "TJ_Half", which drive(s) nothing"*; *TJ_Width* still USED through its label |
| TJ3 | PASS in the morning (above) |
| TJ4 | **PASS** - Project1 in front: `notAFamily` true, *"NOT a family document; 0 parameter(s) reported."*; 3,410 elements before and after |
| TJ5 | **NOT RUN** - setting a nested instance's Label to a Family Type parameter needs `ADD_FAMILY_TYPE_PARAMETER`, which is DRAFT, so Heron refuses it; owed by hand in Family Types |
| TJ6 | NOT RUN - Revit 2020 |
| TJ7 | **PASS** - `Heron TJ0 Rig.txt` beside the rig naming *TJ_Width* and *TJ_Spare_Len*: `typeCatalogue` *"Heron TJ0 Rig.txt sets 2 parameter(s): TJ_Width, TJ_Spare_Len"*; *TJ_Width*'s line ends *"set by the type catalogue"* |

REPORT_FAMILY_PARAMETER_USE stays DRAFT: promotion waits on TJ5's answer.

### TJ5, 2026-12-19 evening - Revit 2024, session 52332: NOT ARRANGED, the setup card refuses

Tried through `heron_bridge_client.py validate --write` on `Heron TJ0 Rig` (rolled back), first as a setup step before this card, then `add-family-type-parameter` (DRAFT, version 1) on its own: `parameterName` *TJ_Part_Type*, `instance` false, `elements` each of the three placed nested parts in turn (*TRG_ATR_Part_FlowBarPlenum*, *...DamperOBD*, *...TopInletSupply*), `category` *Generic Models*, *Air Terminals* and *Duct Accessories*. `FILTER_ELEMENTS_BY_ID` 7637 reads *"7637 Air Terminals - "TRG_ATR_Part_FlowBarPlenum: Standard""*, so the copy found is the placed plenum and its category was among those tried. Every Air Terminals / Generic Models try: *"Nothing was changed. "Standard" (...-00001dd5) has no type or profile Revit lets be linked to a family parameter - only a nested family's copy or a sweep's profile can be."* - said of a nested family's copy. Duct Accessories: *"No family of the Duct Accessories category is loaded into this family ... LOAD_FAMILY one first."* A finding against `add-family-type-parameter`, not this card: it refuses the very case it is for. **TJ5 stays NOT RUN** - owed by hand: Family Types > new Family Type parameter (Air Terminals), then the plenum's Label set to it, then read this card with `nameContains` on its name.

The setup-chain run first (`tj5.json`) reported *"0 parameter(s) reported of 94"* with `ok` true - it arranged nothing, so it is no answer and no draft is made from it.

### TJ5, 2026-12-19 night - Revit 2024 build 24.3.60.12, session 37140, add-in 0.5.0.0 (hash 5d9ab12a362000b5), on `Heron TJ0 Rig`, every run rolled back

**Arranged by hand by Ajmal PS** (the setup card refuses it, above): Family Types > new **Type** parameter *Plenum Type*, Family Type, category Air Terminals; the nested plenum (7637, *TRG_ATR_Part_FlowBarPlenum*, the only copy of it) selected and its **Label** set to *Plenum Type* in the Options Bar. Left unsaved.

| Row | Result |
|---|---|
| TJ5 on version 1 | **DRIVES NOTHING - a defect row.** `nameContains` *Plenum Type* (`tj5-hand.json`, run twice): *"Plenum Type [Family type: Air Terminals/type] - DRIVES NOTHING"*, in probablyLeftover - the list DELETE_FAMILY_PARAMETERS is handed |
| Why | Rolled-back diagnostics on 7637: *Plenum Type*'s `AssociatedParameters` is empty; `GetAssociatedFamilyParameter` gives nothing for any of the copy's fields, built-in or not, and `CanElementParameterBeAssociated` is false for Family and Type, Type, Type Id and Family. Revit keeps the link as a VALUE: the copy's hidden **Label** field, `ELEM_TYPE_LABEL`, holds *Plenum Type*'s own id (13573). The parameter's value (3838) equals the plenum's type, so it is not the evidence - a new Family Type parameter takes that type anyway |
| Fix, card version 2 | Every element's `ELEM_TYPE_LABEL` (looked up by name, so a Revit without it reads nothing rather than failing to compile) is matched to the family's parameters by id |
| TJ5 on version 2 | **PASS** (`tj5-fixed.json`): *"Plenum Type [Family type: Air Terminals/type] - USED: labels the type of nested "TRG_ATR_Part_FlowBarPlenum" (7637)"*, inUseCount 1; negative *ZZZ_Not_A_Parameter*: 0 of 95 |
| TJ1, TJ2, TJ7 on version 2 | **PASS** (`tj1-fixed.json`, `nameContains` *TJ_*, 14 of 95): the afternoon's answers unchanged - *TJ_Width* labels 7629 "Face Left" to "Inlet 1" reading 1000 and is set by the type catalogue, *TJ_Chain* "read only by the formula of "TJ_Half", which drive(s) nothing", *TJ_Count* the count of array 13527, *TJ_Diameter* connector 13466; negative 0 |
| TJ4 on version 2 | **PASS** (`tj4-fixed.json`): Project1 in front, `notAFamily` true, *"NOT a family document; 0 parameter(s) reported."* |

Run records in `%TEMP%\heron-work\tj\runs\`. **Follow-ups, not fixed here:** `DELETE_FAMILY_PARAMETERS` (PROVEN) re-uses the version 1 detection, so it would not refuse *Plenum Type* as in use; `ADD_FAMILY_TYPE_PARAMETER` (DRAFT) links through `CanElementParameterBeAssociated`, which Revit answers false for every nested copy's type field - setting `ELEM_TYPE_LABEL` may be its way. TJ6 (Revit 2020) is still NOT RUN and does not hold promotion.

**Signed 2026-12-19 night by Ajmal PS** (his typed "Yes, sign it"): REPORT_FAMILY_PARAMETER_USE version 2 PROVEN on Revit 2024, proof `tj5-final.json` (TJ5 positive, *ZZZ_Not_A_Parameter* negative), taken on the committed version 2 code. TJ6 (Revit 2020) still NOT RUN; no 2020 entry is recorded.

### The two follow-ups, 2026-12-19 late - Revit 2024 build 24.3.60.12, session 5480, add-in 0.5.0.0 (hash 5d9ab12a362000b5), on `Heron TJ0 Rig`, every run rolled back

Code: PR #2064, commit `ef6f7caf0` (DELETE_FAMILY_PARAMETERS version 3, ADD_FAMILY_TYPE_PARAMETER version 2). The rig was opened by ACTIVATE_DOCUMENT from the scratch file on disk, which has no *Plenum Type* (94 parameters); the hand-made Label of the run above was never saved. Each run below makes its own arrangement inside its rolled-back group.

| Row | Result |
|---|---|
| ADD_FAMILY_TYPE_PARAMETER v2, positive | **PASS** (`aftp-v2.json`): parameterName *Plenum Type*, Air Terminals, type, elements *TRG_ATR_Part_FlowBarPlenum*, typeValues *2Slot=TRG_ATR_Part_FlowBarGrille : Standard*. *"Plenum Type" - Family Type of Air Terminals, type, made now; linked: Standard (7637) by its Label; values: 2Slot = TRG_ATR_Part_FlowBarGrille : Standard."*, linked 1, carriersTaken `ELEM_TYPE_LABEL`. Revit took `Parameter.Set` on the hidden Label field - version 1 refused this copy |
| The Label drives - not only a stored value | **PASS**: with 2Slot (the rig's only family type) given the Grille, the plenum copy 7637 swapped to *TRG_ATR_Part_FlowBarGrille : Standard* after the regeneration - the card's own read: *"each type named swaps them: 2Slot: TRG_ATR_Part_FlowBarGrille : Standard"*. A value Revit only kept would not swap the copy |
| ADD_FAMILY_TYPE_PARAMETER v2, negative | **PASS**: category *Lighting Fixtures* - *"Nothing was changed. No family of the Lighting Fixtures category is loaded into this family ..."*, linked 0 |
| Read back with REPORT_FAMILY_PARAMETER_USE v2 | **PASS** (`tj5-readback-aftp.json`, ADD_FAMILY_TYPE_PARAMETER as setup in the same rolled-back group): *"Plenum Type [Family type: Air Terminals/type] - USED: labels the type of nested "TRG_ATR_Part_FlowBarPlenum" (7637)"*, 1 of 95; negative *ZZZ_Not_A_Parameter* 0 of 95 |
| DELETE_FAMILY_PARAMETERS v3, positive | **PASS** (`dfp-v3.json`, the same setup first): parameterNames *TJ_Velocity* (drives nothing) - deleted 1, read back gone |
| DELETE_FAMILY_PARAMETERS v3, negative - the TJ5 defect | **PASS**: parameterNames *Plenum Type*, unlabelFirst true - refused: *"Plenum Type" was NOT deleted, because it is the Label of the type of nested "TRG_ATR_Part_FlowBarPlenum" (7637) - select that copy and set its Label to <None> in the Options Bar first.* deleted 0, unlabelled 0. Version 2 found no use for it |
| Rig afterwards | Unchanged: 94 parameters, *TJ_Velocity* still there, no *Plenum Type* |
| ADD_FAMILY_TYPE_PARAMETER v2, the same call again | **PASS** (`aftp-v2-again.json`, the card itself as setup, then again with the same values): *"0 link(s) made and 1 already as asked"*, *"already in the family"*, the Label still read back |
| A copy already labelled with ANOTHER parameter | **NOT RUN** - a model-changing setup takes the run's own values, so the chain cannot make a second name; the refusal is in the code, untested |

How the rig was opened: Ajmal PS left Revit open with Project1 in front; this session opened the scratch file with ACTIVATE_DOCUMENT (DRAFT) through `heron_bridge_client.py fragment activate-document`, so *Heron TJ0 Rig* is now in front. Nothing is kept in it - close it without saving.

Run records in `%TEMP%\heron-work\tj\runs\` (`aftp-v2.json`, `dfp-v3.json`, `tj5-readback-aftp.json`, `aftp-v2-again.json`), copied to `brain/proof-drafts/runs/`; drafts made with `heron_validate.py draft` for both cards. **Not signed** - waits on Ajmal PS's typed yes. Not run: TJ6 (Revit 2020); no second route (Options Bar by hand). The methods that still call ADD_FAMILY_TYPE_PARAMETER "(DRAFT)" are left as they are until it is signed.

**Signed 2026-12-19 by Ajmal PS** (his typed "Yes, sign it and merge"): DELETE_FAMILY_PARAMETERS version 3 and ADD_FAMILY_TYPE_PARAMETER version 2 PROVEN on Revit 2024, proofs `dfp-v3.json` and `aftp-v2.json`, taken on the committed code. Revit 2020 (TJ6) still NOT RUN.
