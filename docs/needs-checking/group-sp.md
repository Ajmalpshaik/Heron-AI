# Needs checking — Group SP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SP - REPORT_FAMILY_CONNECTORS version 3 prints a family connector's Pressure Drop and Loss Coefficient - BUILT, NOT RUN IN REVIT (2026-12-04)

**Tracked as GitHub issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) since 2026-12-04** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`report-family-connectors` PROVEN, version 3. Where this page gives a card named here another status or
version, that was true when it was written. No check is struck by this: a card's proof is one recorded run,
and each row asks its own.

**Why:** in the Family Editor no read printed a connector's Pressure Drop or Loss Coefficient
([row 5b-2178](../fragment-issues/row-5b-2178.md), issue [#1826](https://github.com/Ajmalpshaik/Heron-AI/issues/1826)).
[`report-family-connectors`](../../brain/fragments/report-family-connectors/fragment.yaml) version 3 prints both in each duct
or pipe connector's row, after its Loss Method, with the family parameter driving each - looked up by domain exactly as
[`set-family-connector-roles`](../../brain/fragments/set-family-connector-roles/fragment.yaml) version 9 looks them up and
reads them back. The card was PROVEN at version 2 (2026-11-02, Revit 2020); its C# moved, so it is DRAFT at version 3
(D-30). Built in a cloud container with no Revit (session L2): compiles on Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-04); `tests/test_family_connector_pressure_drop.py` pins the text.
**Nothing here has run in Revit.**

**Where:** Revit 2020 first (version 2 was proved there, and Group IR's IR16 and IR19 measure which field a 2020 pipe
connector carries), the add-in from `main` once this merges (`python tools/heron-ready.py`). A **scratch** family saved
under `%TEMP%\heron-work\sp` - never the owner's own files. The writes below are rolled back or Discarded.

| ID | Do this | Pass looks like |
|---|---|---|
| **SP1** | *Pipe.* A scratch Pipe Accessories family with one pipe connector (Hydronic Supply). SET_FAMILY_CONNECTOR_ROLES "lossMethod=Specific Loss; pressureDrop=25000", then REPORT_FAMILY_CONNECTORS | The connector's row reads *"loss method Specific Loss"* then *"pressure drop 25000 Pa"* - the figure the write read back, and what Properties shows. **Negative:** an electrical connector in the same family - its row says nothing of a pressure drop or a coefficient |
| **SP2** | *Pipe coefficient.* The same connector, "lossMethod=Coefficient; lossCoefficient=0.5", then REPORT_FAMILY_CONNECTORS | The row reads *"loss coefficient 0.5"*. Record whether the pressure drop is still printed at Loss Method Coefficient (the card prints whatever field the connector carries) |
| **SP3** | *Duct.* A scratch Mechanical Equipment family with one duct connector, "lossMethod=Coefficient; lossCoefficient=0.3", then the report | The duct connector's row reads *"loss coefficient 0.3"*; any pressure drop it carries is printed in Pa as Properties shows it |
| **SP4** | *Driven.* The pipe connector's Pressure Drop associated with a family parameter (LINK_FAMILY_PARAMETER) | The row reads *"pressure drop ... Pa (<- that parameter)"* |
| **SP5** | *Version 2's paths unchanged.* Version 2's proof run on its own family (P1102 MEP Family, or a like scratch one) | Every other part of each row as version 2's proof recorded it, word for word, with only the new loss values added. **FAIL:** any other difference |
| ~~**SP6**~~ | Once SP1 to SP5 pass: a proof - positive and negative from the rows above - signed by the owner | `report-family-connectors` PROVEN at 3. **HELD 2026-12-05 - read back 2026-12-09 (session A40, a cloud audit, no Revit run here).** The card is PROVEN at version 3 ([`fragment.yaml`](../../brain/fragments/report-family-connectors/fragment.yaml) lines 3 and 21): proof dated 2026-12-05, signed Ajmal PS, Revit 2024 build 24.3.60.12, positive on *rme_advanced_sample_family* - 6 connectors, each duct and pipe row printing *"loss coefficient 0, pressure drop 0 Pa"* - negative on *rac_basic_sample_family*, 0 connectors (pull request [#1845](https://github.com/Ajmalpshaik/Heron-AI/pull/1845)). Its C# has not changed since. That proof was signed before SP1 to SP5 ran and carries only zero loss values: **SP1 to SP5 are still owed** as checks of the values themselves. |
