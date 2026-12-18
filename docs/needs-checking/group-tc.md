# Needs checking — Group TC

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TC - electrical kinds in ADD_FAMILY_PARAMETERS, pattern colour names in SET_MATERIAL_PROPERTIES, and SAVE_DOCUMENT's no-undo line - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2044](https://github.com/Ajmalpshaik/Heron-AI/issues/2044) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** three gaps met on 2026-12-03 building a real QPDC fan-coil family (Revit 2024) -
[row 5b-2287](../fragment-issues/row-5b-2287.md) (no electrical kind could be added),
[row 5b-2288](../fragment-issues/row-5b-2288.md) (*Surface Foreground Pattern Color* refused as a field) and
[row 5b-2289](../fragment-issues/row-5b-2289.md) (a save that changed nothing told the modeller to press Ctrl+Z).
[`add-family-parameters`](../../brain/fragments/add-family-parameters/fragment.yaml) version 5 and
[`set-material-properties`](../../brain/fragments/set-material-properties/fragment.yaml) version 5 are back to
DRAFT; the save line is server-side only. Compiled on this branch's machine for every Revit release, not run
against Revit - everything below is owed, LOCAL, on Ajmal PS's PC.

**Where:** a scratch family only, never a job family - from Metric Mechanical Equipment, saved to a scratch
folder, with one material in it. Revit 2024 first, then Revit 2020 where the row says so (D-131).

| ID | Do this | Pass looks like |
|---|---|---|
| **TC1** | **ADD_FAMILY_PARAMETERS, Revit 2024, KEPT.** `parameterNames=Heater_Apparent_Load`, `kind=Apparent Power`, `instance=true`, `parameterGroup=Electrical` | Added 1. `added` reads *Heater_Apparent_Load (<Apparent Power, as Revit labels it>, instance, ...)*. In Family Types it sits under Electrical and its value shows the apparent power unit (VA or kVA, as the units are set) |
| **TC2** | The same, one name each: `kind=Electrical Power`, `kind=Voltage`, `kind=Current`, `kind=Number of Poles` (and once `kind=apparent load`) | Each added, read back holding its kind as Revit labels it - Electrical Power may read *Power*, Voltage *Electrical Potential* - then Current and Number of Poles; Family Types shows a power, a voltage and a current unit as the units are set, and a whole number for the poles. Record the labels Revit printed |
| **TC3** | **Negative:** `kind=Wattage` and, separately, `kind=Power` | Refused, nothing added - the refusal lists Apparent Power, Electrical Power, Voltage, Current and Number of Poles among the kinds it takes |
| **TC4** | **Revit 2020** (the `ParameterType` route) | TC1 to TC3 answer the same |
| **TC5** | **SET_MATERIAL_PROPERTIES, Revit 2024, KEPT.** `fieldValues=Surface Foreground Pattern Color=35,35,35; Cut Background Pattern Colour=200,0,0` on the scratch material | Both set and read back; the Material Browser's Graphics tab shows the surface foreground pattern colour RGB 35-35-35 and the cut background pattern colour RGB 200-0-0 |
| **TC6** | **Negative:** `fieldValues=Surface Foreground Patern Color=1,2,3` (misspelt) | Refused, *"is not a field this sets"*; the material unchanged |
| **TC7** | **SAVE_DOCUMENT** after this branch's server is running: `closeWindow=true` on a family with NO unsaved changes, then (negative) on one WITH an unsaved change | First: outcome NOTHING CHANGED, and the save line ends *"Nothing in the model changed in this run, so there is nothing to undo - do not press Ctrl+Z for it."* - no *"one Ctrl+Z in Revit undoes it"* anywhere. Second: SAVED, in the add-in's own words, unchanged |
