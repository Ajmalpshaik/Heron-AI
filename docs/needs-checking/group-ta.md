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
