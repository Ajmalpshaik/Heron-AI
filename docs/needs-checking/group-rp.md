# Needs checking — Group RP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RP - a comma inside double quotes stays in one list item; SET_ELEMENT_MATERIAL version 3 names the live card - DRAFT until proved (2026-12-01)

**Tracked as GitHub issue [#1621](https://github.com/Ajmalpshaik/Heron-AI/issues/1621) since 2026-12-01** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** two rows of GitHub issue [#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950), worked in a cloud
container with no Revit.

- [Row 5b-1364](../fragment-issues/section-5b-rows-1351-1375.md) items 2 and 3 - **the add-in's binder**. Every
  comma list was split on every comma (`RevitFragment.Parts`), so a name holding a comma - a view filter called
  *"Smith, John"* - bound as two names. It now asks `HeronBindingNote.ListParts`: an item written whole in double
  quotes keeps its commas and spaces, `\"` inside it is a quote, an unquoted list splits exactly as before, and a
  quote opened and never closed - or text after a closing quote - is refused, *"NOTHING WAS BOUND"*. The rule
  `NamedEntries` already keeps for a semicolon list (row 5b-1994). Proved without Revit in
  `tests/Heron.BindingNote.TestHost` (`CommaList`) and `tests/test_binding_note.py`. **Through `revit_change` a
  value written whole in quotes loses its outer pair first** (`_values_array`, rows 5b-215 and 5b-1475), so ONE
  quoted name alone is typed in two pairs - `""Smith, John""`.
- [Row 5b-1363](../fragment-issues/section-5b-rows-1351-1375.md) item 4 - [`SET_ELEMENT_MATERIAL`](../../brain/fragments/set-element-material/fragment.yaml)
  **version 3**, was PROVEN v2: one sentence - nothing handed in - named the retired SELECT_BY_CATEGORY_NAME and now
  names FILTER_ELEMENTS_BY_CATEGORY. Nothing else in its C# moved; its fingerprint did, so it is DRAFT (D-30).

The add-in and every fragment compile on 2020 to 2027 (`tools/check-compile.py`, `tools/check-fragments-compile.py`,
2026-12-01). **Nothing here has run in Revit.**

**Where:** Revit 2020 on the owner's Windows PC, the add-in built from the branch that made this group, or `main`
once it merges (`python tools/heron-ready.py`). A **scratch copy** with ducts and some structural columns - never a
working model - and a scratch family for RP6. Every write is **Discarded** in Revit's Keep or Discard box. RP1 to RP3
are typed **in a chat with Heron through `revit_change`**, exactly as written - a PowerShell command line can change
quotes before Python sees them.

| ID | Do this | Pass looks like |
|---|---|---|
| **RP1** | **LOCAL, Revit 2020.** `revit_change` `CREATE_VIEW_FILTER` with `filterName=""HERON Smith, John""`, `categoryIds=Ducts`, `parameterName=Comments`, `matchValue=HERON`. Discard | ONE filter made, named *HERON Smith, John* - `created` names it, and Manage, Filters shows it before Discard. **FAIL:** a filter named *HERON Smith* or *"HERON Smith, John"* with its quotes, or a refusal of *2 filter name(s) and 1 value(s)* - the binder still splits at the comma; first check the add-in was rebuilt from this branch |
| **RP2** | **LOCAL, Revit 2020. Negative - an unquoted list splits as before.** The same with `filterName=HERON Smith, John` (no quotes). Discard | Refused *"2 filter name(s) and 1 value(s) were given ..."*; no filter made. **FAIL:** a filter named *HERON Smith, John* - an unquoted comma no longer splits, which every other list relies on |
| **RP3** | **LOCAL, Revit 2020. Negative - a quote never closed.** The same with `filterName="HERON Smith, John` (an opening quote only). | Refused by the binder, *"An item in the list opens a double quote and never closes it ... NOTHING WAS BOUND"*; no filter made. **FAIL:** a filter made under any name |
| **RP4** | **LOCAL, Revit 2020. `SET_ELEMENT_MATERIAL` version 3's sentence.** Nothing selected, `material=Glass` | Refused; nothing changed. **Record** who refused: the binder, for `elements` (then the card's sentence cannot be reached this way, and that is written here), or the card - its sentence naming FILTER_ELEMENTS_BY_CATEGORY and SELECT_TYPES, never SELECT_BY_CATEGORY_NAME |
| **RP5** | **LOCAL, Revit 2020. `SET_ELEMENT_MATERIAL` version 3 - the D-30 positive.** Structural columns selected, `material=Glass`, `materialParameter=Structural Material`. Discard | As version 2's proof: `writtenIds` the columns, `materialAssignReport` *"... 'Structural Material' <By Category> -> Glass"* a line each, `alreadyAsAsked` 0 |
| **RP6** | **LOCAL, Revit 2020. `SET_ELEMENT_MATERIAL` version 3 - the negative.** Walls selected, `material=Glass`, `materialParameter=Structural Material`; then the scratch family in front, any form selected, `material=Glass` | Walls: every one in `skippedElements`, *"no material parameter called 'Structural Material'"*, `writtenIds` 0. Family: refused naming LINK_FAMILY_PARAMETER and SET_FAMILY_TYPE_VALUES, as QP8; nothing changed |
