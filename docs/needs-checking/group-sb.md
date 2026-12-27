# Needs checking — Group SB

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SB - LIST_PROJECT_PARAMETERS: a read for "what project parameters are in this model" - DRAFT until proved (2026-12-03)

**Tracked as GitHub issue [#1639](https://github.com/Ajmalpshaik/Heron-AI/issues/1639) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`list-project-parameters` PROVEN, version 1. Where this page gives a card named here another status or
version, that was true when it was written. No check is struck by this: a card's proof is one recorded run,
and each row asks its own.

**Why:** [row 5b-1448](../fragment-issues/section-5b-rows-1426-1450.md), GitHub issue
[#929](https://github.com/Ajmalpshaik/Heron-AI/issues/929). On 2026-12-03 the owner said *"what project parameters are
in this model"* is a modeller's own question, and no tool in the library listed project parameters - the three that
read the project's parameter bindings all change them (ADMIN). Built in a cloud container with no Revit (session B13):
the new read [`list-project-parameters`](../../brain/fragments/list-project-parameters/fragment.yaml)
(`LIST_PROJECT_PARAMETERS`, DRAFT v1) lists what Manage > Project Parameters shows - each parameter by name, instance
or type, shared (with its GUID) or not, whether its value can vary by group instance, and the categories it is bound
to - narrowed to part of a name when one is given. A family is answered as having no project parameters. It does not
read the parameter's group or data type, and says why in its card.

It compiles on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03); measured main against the branch with
`tools/score-routing.py --sentences` on lexical, the owner's sentence moved to it and nothing moved the wrong way.
**Nothing here has run in Revit.**

**Where:** any release, the add-in from `main` once this merges (`python tools/heron-ready.py`). A **scratch copy**
of a new project - never a working model. The card is READ and opens no transaction. Job file:
[`tools/jobs/list-project-parameters-sb-2026-12-03.yaml`](../../tools/jobs/list-project-parameters-sb-2026-12-03.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| **SB1** | Arrange: a new project from the metric architectural template; in Manage > Project Parameters add *"Heron Probe Text"* (not shared, instance, Walls and Doors), *"Heron Probe Type"* (not shared, type, Doors) and *"Heron Probe Shared"* (shared, from a scratch shared parameter file, instance, Ducts). Save as `project-parameters-sb`. Open any loadable family in the Family Editor and save it as `project-parameters-sb-family` | Both files saved and open in one Revit |
| **SB2** | *Negative first.* `LIST_PROJECT_PARAMETERS`, `nameContains` *Heron Probe*, in the family | `parameterCount` 0, `totalInModel` 0, *"This is a family, and a family has no project parameters"*. **FAIL:** any parameter listed, or a bare zero with no reason |
| **SB3** | The same in `project-parameters-sb`. Then open Manage > Project Parameters | `parameterCount` 3; each probe with the instance or type, shared or not shared, and the categories SB1 gave it; the shared one's GUID the same as in the shared parameter file; `sharedCount` 1; `totalInModel` the number of rows the dialog lists |
| **SB4** | The same project, `nameContains` *ZZZ NO SUCH NAME*. Then Edit > Undo's list | `parameterCount` 0, `totalInModel` as in SB3, the finding names the part asked for and the total; nothing from any run in the undo list |
| ~~**SB5**~~ | Write, once SB2 to SB4 pass: a proof for `list-project-parameters` version 1 with SB3 as its positive case and SB2 as its negative, signed by the owner | `list-project-parameters` PROVEN at version 1 **OBSOLETE 2026-12-09 (A36, a cloud session, no Revit) - superseded, not passed. `list-project-parameters` is already PROVEN at version 1 (`brain/fragments/list-project-parameters/fragment.yaml`, proof 2026-12-03, *Night Rig 1126*, Revit 2020, signed Ajmal PS): all 7 project parameters listed, and `nameContains` "no such name" giving 0 of 7. That proof did not use SB1's probes, the family case or Manage > Project Parameters, so SB1 to SB4 stay owed as their own checks.** |
