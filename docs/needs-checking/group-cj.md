# Needs checking — Group CJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CJ - the project's site, True North and units: set behind the Admin switch, and read (2026-10-06)

**Tracked as GitHub issue [#996](https://github.com/Ajmalpshaik/Heron-AI/issues/996) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `set-project-location` and `set-project-units` are PROVEN at version 1 (proof 2026-10-06, Project2, Revit 2024), signed by Ajmal PS on 2026-10-07 at his word (this file, CJ1); `report-location` is PROVEN at version 5 (2026-11-16, Revit 2024); `report-project-units` is DRAFT at version 1. CJ1, CJ2, CJ3 and CJ5 are struck on the Revit 2020 run of 2026-10-06 (session 63748) this file records. The CC4, CC12 and CC23 ids in the issue's list have no row in this file (they belong to the loads group).

**Four tools, built 2026-10-06 for the setup a building-loads run reads** ([row
5b-322](../fragment-issues/section-5b-rows-301-325.md)): `set-project-location` and `set-project-units`
(both **ADMIN**, [D-106](../decisions/D-106.md)), `report-project-units`, and `report-location`
**version 4**. All four compile on every release 2020 to 2027. **The two setters are PROVEN** - signed
by Ajmal PS on 2026-10-07 at his word (CJ1); the two reads are **DRAFT**.

**What has run, and where.** Scratch *Project2* (a new project from a metric template, never saved),
Revit 2024, session 51820, every change rolled back or put back - *Heron loads test* untouched:

- **Both setters, rolled back, positive and negative** - Boston to Doha by coordinates with UTC+03:00
  and True North 30 East; W and L/s to Btu/h and CFM; each value read back. Negatives: a city Revit's
  list lacks, a unit Revit does not offer for Cooling Load - refused, nothing changed. Edge cases, all
  rolled back: a city from Revit's list (Riyadh), latitude alone, True North with no side, daylight
  saving asked for (read-only in the API), an unknown key, a name three disciplines share, a new unit
  with no symbol named, a rounding change, the decimal symbol.
- **The second route, by the owner:** after the same values were kept, Manage > Location showed Doha's
  coordinates, UTC+03:00 and *Angle from Project North to True North: 30.00 deg East*, and Manage >
  Project Units showed Btu/h and CFM. Both put back with the tools and read back identical.
- **Both readers, four states each** - as the template left it, the Doha/Btu/h state, a third (Riyadh,
  12.5 West; kW, CFM, metres), and put back - each reading what was set, the units table changing in
  exactly the rows set and no other. REPORT_LOCATION was fed Project2's two levels (`--setup
  list-levels --keep-chain`), because the add-in Revit had loaded still refuses it with nothing
  selected.

**Then on Revit 2020** (2026-10-06, session 63748, a new never-saved *Project1*, the add-in from this
change installed for 2020 only - Revit 2024 untouched): **REPORT_LOCATION with NOTHING selected** bound
*elements not given - none (optional)* and answered with the site alone, then followed three kept
states (Doha 30 East, Riyadh 12.5 West, put back); **both units tools ran Revit 2020's UnitType route**
for the first time - 120 unit types, and W to Btu/h, L/s to CFM set, read back and rolled back,
*Horsepower* refused; and SET_PROJECT_LOCATION rolled back as on 2024, True North's sign the same. The
put-back matched in everything but the weather station, which Revit chose afresh (*SOUTH WEYMOUTH* for
*53158_2004*) - the API cannot set it. **CJ1 is done; CJ2, CJ3 and CJ5 have run, and the two reads'
signatures are still owed.**

Run every row on a scratch project with `--in`, `HERON_CLIENT_ID=heron-pc` and stdin closed
(`</dev/null`). The setters need `--allow-publish --write`, and the owner's Admin and Changes switches
on; `batch-prove` sends nothing declared ADMIN.

| # | Run | Look for |
|---|---|---|
| ~~**CJ1**~~ | The owner reads the drafts `brain/proof-drafts/set-project-location.yaml` and `set-project-units.yaml` (on his PC; drafts are not committed) and, if he agrees, `python brain/heron_validate.py accept <name> --by "Ajmal PS"` | Each proof names Project2, Revit 2024, session 51820, a rolled-back positive and a refused negative, and the dialog as the second route. **Signing is the owner's**, never an agent's **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** This file: both setters *signed by Ajmal PS on 2026-10-07 at his word*; the cards read PROVEN at version 1. |
| ~~**CJ2**~~ | **After the add-in from this change is deployed and Revit restarted**: `validate report-location --in "<scratch>"` with NOTHING selected and no setup | `bound` says *elements not given - none (optional)*; `locations` empty; `site` the whole site and True North. On an add-in older than this change the same run is refused - *elements was never supplied* - which is what it did on 2026-10-06 **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** This file's Revit 2020 run of 2026-10-06 (session 63748, a new Project1) read the site with nothing selected; `report-location` is PROVEN (version 5, 2026-11-16, Revit 2024). |
| ~~**CJ3**~~ | CJ2 with the site changed and put back (`fragment --write --apply set-project-location` on the scratch, then the original values), as on 2026-10-06 | The site follows each state; put back, it reads back identical. With CJ2, the evidence REPORT_LOCATION v4 is signed on **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** This file's run of 2026-10-06 changed the site and put it back (*as on 2026-10-06*), read back identical; `set-project-location` is PROVEN at version 1. |
| **CJ4** | REPORT_PROJECT_UNITS signed on the 2026-10-06 states, or the same three states again on another scratch | The table changing in exactly the rows set, and identical when put back. Second route: Manage > Project Units **2026-12-04 night (Revit 2024 build 24.3.60.12, session 14440, add-in 0.4.0.0 from main 0e055742; reads only) - THE READ TRACKS THE DOCUMENT; NOT SIGNED.** `validate`: *Project1* (metric template, unsaved) read 137 unit types in 7 disciplines through the ForgeTypeId route - *"Common: Length = Millimeters"*, *"Area = Square meters (m²)"*; *Snowdon Towers Sample Architectural* read its own - *"Common: Length = Feet and fractional inches"*, *"Area = Square feet (SF)"*. `accept` refuses that pair: *"the negative case came back with content, so it is a FINDING rather than a proof"* - every project has a units table, so this card has no empty negative and needs this row's change-and-put-back states (or the owner's word on how a tracking card is signed). Record `rpu.json` in the night's scratch folder. **Read 2026-12-15 (a cloud session, no Revit; nothing run):** the owner's word is not needed for this - a card that cannot come back empty is proved by TRACKING ([D-53](../decisions/D-53.md)), which `heron_validate` already signs: three or more runs whose answers differ, written as the record's `tracking` rows (`brain/heron_validate.py`, the tracking check; the [`fragment-proving`](../../.claude/skills/fragment-proving/SKILL.md) skill, *Fragments that cannot come back empty*). Here: the metric *Project1*, *Snowdon Towers Sample Architectural*, and a scratch with HVAC Cooling Load, Heating Load and Air Flow set to Btu/h and CFM - the three tables must differ in exactly the rows that differ. |
| ~~**CJ5**~~ | Both units tools on **Revit 2020** - `validate report-project-units` and `set-project-units --allow-publish --write --set "settings=Cooling Load=Btu/h"` | `findings` says *Revit 2020's UnitType names* - the enum route, which no Revit has run. Labels in Revit 2020's own words; the discipline from UnitGroup **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** This file's Revit 2020 run of 2026-10-06 ran both units tools through the enum route and recorded Revit 2020's own words; `set-project-units` is PROVEN at version 1. `report-project-units` is DRAFT. |
| **CJ6** | All four on **Revit 2027** (.NET 10) | The same answers as 2024. Revit 2027 added `SiteLocation.SetLatitudeAndLongitude`; the tool does not use it |
| **CJ7** | `true north=30 East` on a scratch whose **project base point is moved away** from the internal origin | The base point's shared E/N/elevation unchanged (the turn is about it), the survey point's shared position moved, both read back by REPORT_LOCATION. A turn that moved the base point throws and rolls back |
| **CJ8** | The setters on a **workshared** scratch | Either the change read back, or Revit's own refusal in the reply and nothing changed |
| **CJ9** | The Admin switch **OFF**, then `revit_change` asking to set the site | Refused by name - the Admin switch is off - and nothing sent. **The owner's switch, turned by him only** |
| **CJ10** | **The loads' first uses**, on a scratch or a copy - never *Heron loads test* itself: **CC23** with the template's Boston site (the loads must FAIL naming `doha-0.4`), then `set-project-location` to Doha and the loads again, then put back; **CC12** with `set-project-units` Btu/h and CFM, Finalize, then put back; **CC4** with `true north=30 East` - [row 5b-345](../fragment-issues/section-5b-rows-326-350.md)'s sign was fixed in `azimuth_deg` on 2026-10-07 (PR #433), so this can run | CC23's FAIL and then pass; CC12's symbols exactly *Btu/h* and *CFM*, as REPORT_PROJECT_UNITS prints them; CC4's wall facing project north at bearing **330** for *30 East* |

### Ready to run (2026-12-09)

Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

**No job file.** `set-project-location` and `set-project-units` are ADMIN: `batch-prove` sends nothing declared ADMIN. `report-project-units` (DRAFT v1) is a tracking card - its job in `draft-night-a-reads-nightrig-revit2020-2026-12-03.yaml` was already refused by `accept` on 2026-12-04 (NEG NOT EMPTY), so CJ4 is done by hand below. Every row on a **scratch project**, never *Heron loads test*. The owner turns **Admin** and **Changes** on in Heron's Settings himself (D-166). Ask to Keep on, so every change shows Keep or Discard.

- **CJ4** - REPORT_PROJECT_UNITS tracking (Revit 2024, a new scratch project from the metric template)
  1. Type: *"what are the project units"*. Note the HVAC rows.
  2. Type: *"set the project units: Cooling Load and Heating Load to Btu/h, Air Flow to CFM"* - press **Keep**.
  3. Type: *"what are the project units"* again.
  4. Type: *"set Cooling Load and Heating Load back to W and Air Flow to L/s"* - **Keep**; read once more.
  5. Look at: Manage > Project Units, HVAC discipline, after steps 2 and 4.
  6. PASS: step 3 shows exactly those three rows as Btu/h and CFM and every other row as in step 1; step 4 reads identical to step 1; the dialog agrees. FAIL: any other row changed, or the read repeats the old table.
- **CJ6** - Revit 2027 - **BLOCKED**: no Revit 2025+ on the owner's PC as it stands (`tools/jobs/README.md`, draft-night-e). When there is: CJ4's steps plus *"where is this project"* and *"set the project location to Doha, UTC+03:00, True North 30 East"* - PASS is the same answers as Revit 2024.
- **CJ7** - base point moved (Revit 2024 scratch; move the Project Base Point away from the internal origin by hand first, note its E/N/Elevation)
  1. Type: *"set True North to 30 degrees East"* - **Keep**.
  2. Type: *"where is this project"*.
  3. PASS: the base point's shared E/N/elevation unchanged, the survey point's moved, both read back. FAIL: the base point moved, or an error not rolled back. Then Undo (Ctrl+Z) once.
- **CJ8** - workshared scratch (a workshared local, e.g. Group KN's `active-workset-kn`)
  1. Type: *"set the project location to Doha"*, then *"set Cooling Load to Btu/h"*.
  2. PASS: each change read back, or Revit's own refusal in the reply and nothing changed. FAIL: a partial change. Discard after looking.
- **CJ9** - Admin OFF (the owner turns it off in Settings)
  1. Type: *"set the project location to Doha"*.
  2. PASS: refused by name - the Admin switch is off - nothing sent to Revit. FAIL: anything sent, or a Keep/Discard box appears.
- **CJ10** - the loads' first uses (a copy of a loads model, never *Heron loads test*)
  1. **CC23:** with the template's Boston site, *"calculate the loads for this building"* - PASS: it FAILS naming `doha-0.4`. Then *"set the project location to Doha"* (Keep), loads again - passes. Then put back and Keep.
  2. **CC12:** *"set Cooling Load to Btu/h and Air Flow to CFM"* (Keep), loads, Finalize - PASS: symbols exactly *Btu/h* and *CFM*, as *"what are the project units"* prints them. Put back.
  3. **CC4:** *"set True North to 30 degrees East"* (Keep), loads - PASS: the wall facing project north at bearing **330**. Put back.
