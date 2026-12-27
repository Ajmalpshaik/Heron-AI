# Needs checking — Group TA

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TA - LINK_FAMILY_PARAMETER version 8 links what Revit allows and reports a read-only target as left out - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2016](https://github.com/Ajmalpshaik/Heron-AI/issues/2016) since 2026-12-18.**

**Why:** [row 5b-2262](../fragment-issues/row-5b-2262.md). Version 7 refused a whole by-category link when the
parameter was read-only on one element, so a connector that could be linked got nothing.
[`link-family-parameter`](../../brain/fragments/link-family-parameter/fragment.yaml) version 8 leaves that element
out whole, links the rest, and says which and why. Not compiled or run on this branch's machine against Revit -
everything below is owed, LOCAL, on Ajmal PS's PC.

**Where:** Revit 2024. **A scratch family only, never a job family:** from Metric Mechanical Equipment, two Supply
Air duct connectors set as in the row's family - the inlet with Loss Method *Specific Loss*, the outlet with Flow
Configuration *Calculated* - and a family parameter *Pressure_Drop* of the kind Pressure Drop holds. **Confirm
before running:** the inlet's Pressure Drop row in Properties has the Associate Family Parameter button live and
the outlet's is greyed. If the outlet's is not greyed, change its settings until it is and write down which
setting did it - that is not yet measured.

| ID | Do this | Pass looks like |
|---|---|---|
| **TA1** | **Partial link, rolled back then once KEPT.** `category=Duct Connector`, `system=Supply Air`, `links=Pressure Drop=Pressure_Drop` | Not refused: changed 1, matched 1, leftOut 1. linkReport: the inlet *"Pressure Drop not linked -> Pressure_Drop"*, the outlet *"LEFT OUT, nothing linked on it - ... (read-only)"*. Findings' second line starts *"NOT ALL LINKED"*. In the Family Editor the inlet's Pressure Drop row shows the link, the outlet's does not |
| **TA2** | The TA1 call again on the kept result | changed 0, alreadyLinked 1, leftOut 1 - the outlet still reported |
| **TA3** | **Negative:** `links=Pressure Drop=Pressure_Drop; Flow=No_Such_Parameter` | Refused whole - the missing family parameter AND the outlet's read-only sentence - nothing linked, the inlet included |
| **TA4** | **Negative:** `forms=6072` (the outlet's id), `links=Pressure Drop=Pressure_Drop` | Refused as forms= is today (a connector is none of what this links by id); nothing linked |
| **TA5** | Set the inlet as the outlet is (the same settings that grey its Pressure Drop, confirmed greyed), then the TA1 call | Refused with version 7's sentence, naming both connectors - nothing left to link |
| **TA6** | **Revit 2020** (D-131) | TA1 to TA5 answer the same |

### Run 2026-12-19, Revit 2024 (session 48708, add-in 0.5.0.0) - TA1 and TA3 PASS, rolled back

On a scratch copy of Autodesk's `rme_basic_sample_family` under `%TEMP%\heron-work\fb-prove`, never a job family:
duct connector 8253 (Supply Air, Preset, Loss Method set to *Specific Loss* with SET_FAMILY_CONNECTOR_ROLES) and a
second Supply Air duct connector 9215 made by ADD_FAMILY_CONNECTOR (Flow Configuration *Calculated*); the family's
own *Pressure Drop* parameter. Both legs through `validate --write`, rolled back:

- **TA1** - `changed 1, matched 1, leftOut 1`; linkReport *"id 8253: Pressure Drop not linked -> Pressure Drop
  (reads 18.0 Pa) || id 9215: LEFT OUT, nothing linked on it - Revit does not let "Pressure Drop" be linked to a
  family parameter here (read-only)"*; findings' second line *"NOT ALL LINKED: 1 element(s) were left out ..."*.
  The once-KEPT half and the Family Editor look were not taken.
- **TA3** - refused whole, `changed 0`: *"No family parameter is called "No_Such_Parameter". ... Revit does not let
  "Pressure Drop" be linked to a family parameter on Duct Connector (Supply Air) id 9215 - it is read-only there."*

Signed Ajmal PS on his standing word and promoted to PROVEN. **Still owed:** TA2, TA4, TA5, TA6 (Revit 2020).

### Run 2026-12-27, Revit 2024 - TA1 to TA5, with *Loss Coefficient* and a Number parameter

`link-family-parameter` v9 (DRAFT; the same as main's at `dba1e2284`), on a scratch family, run from the branch build
`f1f2c21a1`, whose `set-family-connector-roles` set the connectors up. Two Supply Air duct connectors on one box; made
first, **both read Flow Configuration *Calculated***. `ADD_FAMILY_PARAMETERS` cannot make a parameter of the kind
Pressure ([row 5b-2434](../fragment-issues/row-5b-2434.md)), so TA1 to TA4 used *Loss Coefficient* (TA5 used *Pressure Drop* itself) and a Number
parameter. Run by the session that had Revit open, written up by one that had none. No proof; nothing signed.

| ID | Result | Left |
|---|---|---|
| TA1 | **Part, PASS**, kept (inlet set to *Preset* with Loss Method *Coefficient*): `changed 1`, `matched 1`, `leftOut 1`, *NOT ALL LINKED: 1 element(s) were left out*, the outlet *LEFT OUT, nothing linked on it - ... (read-only)* | the rolled-back run first; the look in Properties |
| TA2 | **Part, PASS**: `changed 0`, `alreadyLinked 1`, the outlet reported again. The reply's outcome read KEPT ([row 5b-2431](../fragment-issues/row-5b-2431.md)) | the row's own parameter, *Pressure Drop* |
| TA3 | **PASS** again: `links=Loss Coefficient=...; Flow=No_Such_Parameter` refused whole, both reasons said | - (passed 2026-12-19) |
| TA4 | **Part, PASS**: `forms=` the outlet's id REFUSED - a connector is none of what it links by id | the row's own parameter, *Pressure Drop* |
| TA5 | **PASS.** With both connectors *Calculated*, `links=Pressure Drop=...` was refused naming both, *read-only there*. **So *Calculated* is the setting that greys Pressure Drop** - what this page said was not measured | the palette was not looked at to confirm it greyed |
| TA6 | NOT RUN | Revit 2020 |

Also seen: with Loss Method *Specific Loss* on the inlet, *Pressure Drop* linked to a Number parameter was refused - a
Number cannot drive a Pressure.
