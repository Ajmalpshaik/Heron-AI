# Needs checking — Group RK

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RK - three cards repaired after a fan coil unit build on Revit 2020: SET_FAMILY_TYPE_VALUES version 8, REPORT_CONNECTORS version 5, ADD_FAMILY_MODEL_TEXT version 4 - DRAFT until proved (2026-12-01)

**Tracked as GitHub issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) since 2026-12-01** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`set-family-type-values` PROVEN, version 8; `report-connectors` DRAFT, version 6; `add-family-model-text`
PROVEN, version 4. Where this page gives a card named here another status or version, that was true when it
was written. No check is struck by this: a card's proof is one recorded run, and each row asks its own. A
DRAFT is a label and not a gate since [D-249](../decisions/D-249.md), so no chat refuses a card for being
DRAFT.

**Why:** on 2026-12-01 a ducted fan coil unit family was built through Heron on Revit 2020 on the owner's PC and
tested in a project, `FCU-project-test`. Three answers came back wrong, each recorded with its repair in the same
change: a written 0.92 A read back as *"1 A"* ([row 5b-2117](../fragment-issues/row-5b-2117.md)); the unit's power
connector reported *"DomainElectrical, Invalid, size unavailable"* ([row 5b-2118](../fragment-issues/row-5b-2118.md));
and half-millimetre model text said to reach 233.25 mm through its plane, measured by the element's bounding box
([row 5b-2119](../fragment-issues/row-5b-2119.md)). These rows are the Revit run each repair is owed.

**What is done and what is not.** The three cards' code is changed on the branch that wrote this group. **Never run
in Revit.** Each card was PROVEN and its C# moved, so each is DRAFT - SET_FAMILY_TYPE_VALUES at version 8,
REPORT_CONNECTORS at version 5, ADD_FAMILY_MODEL_TEXT at version 4 - and `revit_change` refuses a DRAFT card until
its rows here are run and signed (D-117). All three COMPILE on every release 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-01) - the API surface
agreeing, not a proof.

**Every row is LOCAL - the owner's Windows PC, Revit 2020 first.** Nothing here can run in a cloud session.

**The models.** RK1, RK2, RK5 and RK6: a scratch family, never the working one - a copy of the fan coil unit family
or a new one from the Metric Generic Model template, saved in the session's scratch folder. RK3 and RK4: the
project `FCU-project-test` with the fan coil unit placed in it - a read only, nothing changed; a scratch copy if
the project is a job's.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RK1**~~ | **LOCAL, Revit 2020.** `SET_FAMILY_TYPE_VALUES` version 8 in the scratch family: a Current parameter (a shared one, as `Full_Load_Ampere` was) whose family display shows whole amperes - Manage > Project Units, Electrical, Current, rounding 0 decimal places - written `0.92 A`. Then `REPORT_FAMILY_PARAMETERS` on the same type | The read-back says *"0.92 A (the family shows it rounded as 1 A)"* - the held value first, the family's rounding named. `REPORT_FAMILY_PARAMETERS` reads 0.92 A. Write down the read-back's exact words. **FAIL:** *"1 A"* alone, as version 7 said - or any read-back that is not 0.92 **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch family *Heron Prove Unit* / project *Heron Prove Project*, through the command line; not the fan coil unit family or `FCU-project-test`, which this item names. *0.92 A (the family shows it rounded as 1 A)*, then `REPORT_FAMILY_PARAMETERS` read 0.92 A. `set-family-type-values` is PROVEN at version 8, signed by Ajmal PS 2026-12-02 (98c9142), positive the kept RK1 run. |
| ~~**RK2**~~ | **LOCAL, Revit 2020. Negative.** The same parameter written `2 A`; then a Length parameter of the same family written a value its display shows exactly (for example 300 mm) | *"2 A"* printed once, with no *"rounded"* words; the length reads back exactly as version 7 read it, with no *"rounded"* words. **FAIL:** a *"rounded"* clause where the display already shows the value, or a length read back in other words than before **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch family *Heron Prove Unit* / project *Heron Prove Project*, through the command line; not the fan coil unit family or `FCU-project-test`, which this item names. *2 A* and *300 mm* with no rounding words, rolled back. The card's proof negative is a different case (an unknown parameter name refused); this item's own negative is the one recorded here. |
| ~~**RK3**~~ | **LOCAL, Revit 2020.** `REPORT_CONNECTORS` version 5 on the placed fan coil unit (Mechanical Equipment) in `FCU-project-test` - its electrical connector, set in the family to Power Balanced, 230 V, 1 pole, on no circuit | The electrical connector reads *"DomainElectrical PowerBalanced, no profile, no size, ..."* - or whatever electrical system type Revit 2020 gives a connector on no circuit: **write it down as read**, word for word. **FAIL:** *"Invalid"* anywhere in that connector's line, or no system after *"DomainElectrical"* **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch family *Heron Prove Unit* / project *Heron Prove Project*, through the command line; not the fan coil unit family or `FCU-project-test`, which this item names. the electrical connector read *DomainElectrical PowerCircuit, no profile, no size ...* - Revit 2020's word for a connector on no circuit; the connector was at Revit's defaults (0 V, 1 pole), not 230 V. `report-connectors` is PROVEN at version 5, signed 2026-12-02. |
| ~~**RK4**~~ | **LOCAL, Revit 2020. Negative.** The same read, a duct connector on the same unit | *"DomainHvac <its system>, Round"* or *"Rectangular"*, then its size - exactly as version 4 read it. **FAIL:** any word of a duct connector's line changed **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch family *Heron Prove Unit* / project *Heron Prove Project*, through the command line; not the fan coil unit family or `FCU-project-test`, which this item names. the duct line read *DomainHvac SupplyAir, Rectangular, 1.969 x 1.312 ft* - the shape version 4 read. |
| **RK5** | **LOCAL, Revit 2020.** `ADD_FAMILY_MODEL_TEXT` version 4 in the scratch family: `depthMm=0.5` on `Center (Front/Back)` with `offsetMm=-231.5`, as on 2026-12-01. Then in the Family Editor, in a section or 3D view, measure the letters | Write down: whether the answer says the letters were *"measured on its solids"* or that Revit gave *"no solid"* - and, with no solid, that it says the depth was NOT measured and names the box as the element's, not the letters'; whether a *"placed a second time"* finding appears, and by how much; how deep the letters really stand and between which Y values; whether they stand against the plane at Y -231.5, where they were asked. **FAIL:** a box span said as the letters' depth, or letters that do not stand 0.5 mm deep at the plane **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** The wording half ran on 2026-12-02 (Revit 2020, *Heron Prove Unit*): *Revit gave no solid to measure ... the letters' depth was NOT measured*, box named as the element's, no *placed a second time* finding. The item also asks how deep the letters really stand - nobody measured that in the Family Editor; the results below say PARTLY. `add-family-model-text` is PROVEN at version 4 (signed 2026-12-02) on its 2 mm text, not this case. Owed: the look in the Family Editor. |
| **RK6** | **LOCAL, Revit 2020. Negative.** The same card, `depthMm=0.5` on a front-back reference plane with no `offsetMm` | The letters' thickness read on their solids, as version 3 read it - *"measured on its solids"*, 0.5 mm. **FAIL:** a *"no solid"* finding where version 3 measured solids **NOT STRUCK - the owner decides 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Run 2026-12-02 (Revit 2020, *Heron Prove Unit*): at 2 mm the letters were measured on their solids with version 3's numbers exactly; at the 0.5 mm this item asks, and at 1 mm, Revit 2020 gave no solid and the card said so. The results below call it PASS at 2 mm. The item's pass line says 0.5 mm measured on its solids, which Revit 2020 did not give - so it is not struck here. If the owner accepts 2 mm as the case, strike it. |

### Results - 2026-12-02: the owner's PC, Revit 2020 (build 20191106_1200), session 31660

**The models:** the scratch family *Heron Prove Unit* (new, `Metric Mechanical Equipment.rft`) and the scratch
project *Heron Prove Project*, both in `%TEMP%\heron-work\prove-ir-rj-rk-rl` - not the fan coil unit family nor
`FCU-project-test`. The family's Current parameter is the office's shared `Full_Load_Ampere` (GUID
20041c20-99b0-4f6e-a242-4fcc014e09e6), added through `ADD_FAMILY_PARAMETERS`; the family's Current units already
read *"Amperes (A), 0 decimal places"* (`SET_PROJECT_UNITS` said `alreadyThat`). **The route:** the command line.
**Nobody measured in the Family Editor or opened Properties;** what stands for that is said per row.

| ID | What came back | Verdict |
|---|---|---|
| RK1 | `SET_FAMILY_TYPE_VALUES` kept once by `try-once` (it made type *Unit A*): *"Full_Load_Ampere = 0.92 A (the family shows it rounded as 1 A) (was (new type))"*. `REPORT_FAMILY_PARAMETERS` then: *"Full_Load_Ampere [Double/type] = 0.92 A"*. The first try (*"600 mm"* where digits were wanted) was refused and wrote nothing, yet used up the one run - fixed in this change, [row 5b-2129](../fragment-issues/row-5b-2129.md) | **PASS** |
| RK2 | Rolled back, `values=Full_Load_Ampere=2 A; Duct Width=300`: *"Full_Load_Ampere = 2 A (was 0.92 A (the family shows it rounded as 1 A))"*, *"Duct Width = 300 mm (was 600 mm)"* - no rounding words on either new value | **PASS** |
| RK3 | `REPORT_CONNECTORS` on the placed unit 919514: *"DomainElectrical PowerCircuit, no profile, no size, at (0.984, 0, 3.773) ft, facing (1, 0, 0), OPEN (IsConnected flag: False)"* - Revit 2020 gives a connector on no circuit **PowerCircuit**. The family's connector was Power Balanced at Revit's defaults (0 V, 1 pole), not 230 V | **PASS** |
| RK4 | The duct line on the same unit: *"DomainHvac SupplyAir, Rectangular, 1.969 x 1.312 ft, at (0, 0, 4.265) ft, facing (0, 0, 1), OPEN (IsConnected flag: False)"* - the shape version 4's proof printed | **PASS** |
| RK5 | `depthMm=0.5` on `Center (Front/Back)`, `offsetMm=-231.5`: *"Row 1: Revit gave no solid to measure, so the letters' depth was NOT measured; the text's Depth reads 0.5 mm, as 0.5 mm was asked. Revit's bounding box for the element spans 241.5 mm through the plane (Y -473 to -231.5 mm) - the element's box, not the letters' depth. ..."*; no *"placed a second time"* finding. The box ends at Y -231.5, where asked. **How deep the letters really stand was not measured** - kept once by `try-once` as *"FCU-01"* (id 2607) in the saved scratch family for a look | **PARTLY** - wording PASS; the letters' real depth needs eyes in the Family Editor |
| RK6 | As written - 0.5 mm on the plane, no offset: *"Revit gave no solid to measure ..."*, box Y -10 to 0; at **1 mm** the same. At **2 mm**, as version 3's own proof (`pt-ahu`): *"Its letters reach X -0.27 to 188.36, Y -2 to 0, Z 299.37 to 340.18 mm - its left end where asked, measured on its solids."* - version 3's numbers exactly. So **Revit 2020 gives a model text a solid at 2 mm and none at 1 mm or 0.5 mm**; version 4 reads solids where Revit gives them | **PASS** at 2 mm; 0.5 mm and 1 mm recorded as Revit's (no solid) |

**Proof drafts** (local, in `brain/proof-drafts/`): `set-family-type-values` - positive the kept RK1 run (D-120),
negative *"Heron No Such Parameter 1202=5"* refused *"Nothing was written..."*; `report-connectors` - positive the
unit (Mechanical Equipment, 1 element), negative Levels (0 connections); `add-family-model-text` - positive the
2 mm text (solids measured), negative a plane that does not exist. Only gap on each: no second route. **Signing
is the owner's.** Answers row 5b-2119's three unknowns in part: Revit 2020 gives no solid at 0.5 mm; the 35 mm
re-placement did not recur (no *"placed a second time"*).
