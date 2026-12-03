# Needs checking — Group RP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RP - a comma inside double quotes stays in one list item - the add-in's binder (2026-12-01)

**Tracked as GitHub issue [#1621](https://github.com/Ajmalpshaik/Heron-AI/issues/1621) since 2026-12-01** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-1364](../fragment-issues/section-5b-rows-1351-1375.md) items 2 and 3, GitHub issue
[#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950), worked in a cloud container with no Revit. **The add-in's
binder** split every comma list on every comma (`RevitFragment.Parts`), so a name holding a comma - a view filter
called *"Smith, John"* - bound as two names. It now asks `HeronBindingNote.ListParts`: an item written whole in double
quotes keeps its commas and spaces, `\"` inside it is a quote, an unquoted list splits exactly as before, and a quote
opened and never closed - or text after a closing quote - is refused, *"NOTHING WAS BOUND"*. The rule `NamedEntries`
already keeps for a semicolon list (row 5b-1994). Proved without Revit in `tests/Heron.BindingNote.TestHost`
(`CommaList`) and `tests/test_binding_note.py`. **Through `revit_change` a value written whole in quotes loses its
outer pair first** (`_values_array`, rows 5b-215 and 5b-1475), so ONE quoted name alone is typed in two pairs -
`""Smith, John""`. No card changed; the add-in and every fragment compile on 2020 to 2027 (`tools/check-compile.py`,
`tools/check-fragments-compile.py`, 2026-12-01). **Nothing here has run in Revit.**

**Where:** Revit 2020 on the owner's Windows PC, the add-in built from the branch that made this group, or `main`
once it merges (`python tools/heron-ready.py`). A **scratch copy** with ducts - never a working model. Every write is **Discarded** in Revit's Keep or Discard box. RP1 to RP3
are typed **in a chat with Heron through `revit_change`**, exactly as written - a PowerShell command line can change
quotes before Python sees them.

| ID | Do this | Pass looks like |
|---|---|---|
| **RP1** | **LOCAL, Revit 2020.** `revit_change` `CREATE_VIEW_FILTER` with `filterName=""HERON Smith, John""`, `categoryIds=Ducts`, `parameterName=Comments`, `matchValue=HERON`. Discard | ONE filter made, named *HERON Smith, John* - `created` names it, and Manage, Filters shows it before Discard. **FAIL:** a filter named *HERON Smith* or *"HERON Smith, John"* with its quotes, or a refusal of *2 filter name(s) and 1 value(s)* - the binder still splits at the comma; first check the add-in was rebuilt from this branch **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** The add-in binder change (d76e666, 2026-12-01) has no Revit run on `main`. `create-view-filter` is PROVEN at version 6 (2026-11-24, Revit 2024, *Night Rig 1124*) - a run from before the change, with no quoted list. Unchanged. |
| **RP2** | **LOCAL, Revit 2020. Negative - an unquoted list splits as before.** The same with `filterName=HERON Smith, John` (no quotes). Discard | Refused *"2 filter name(s) and 1 value(s) were given ..."*; no filter made. **FAIL:** a filter named *HERON Smith, John* - an unquoted comma no longer splits, which every other list relies on **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** The add-in binder change (d76e666, 2026-12-01) has no Revit run on `main`. `create-view-filter` is PROVEN at version 6 (2026-11-24, Revit 2024, *Night Rig 1124*) - a run from before the change, with no quoted list. Unchanged. |
| **RP3** | **LOCAL, Revit 2020. Negative - a quote never closed.** The same with `filterName="HERON Smith, John` (an opening quote only). | Refused by the binder, *"An item in the list opens a double quote and never closes it ... NOTHING WAS BOUND"*; no filter made. **FAIL:** a filter made under any name **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** The add-in binder change (d76e666, 2026-12-01) has no Revit run on `main`. `create-view-filter` is PROVEN at version 6 (2026-11-24, Revit 2024, *Night Rig 1124*) - a run from before the change, with no quoted list. Unchanged. |
