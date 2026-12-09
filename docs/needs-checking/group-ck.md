# Needs checking — Group CK

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CK - a project's answers kept under the model's own id, and the template's id asked about (2026-10-06)

**Tracked as GitHub issue [#996](https://github.com/Ajmalpshaik/Heron-AI/issues/996) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Built 2026-10-06 for [FRAGMENT-ISSUES 5b-324](../fragment-issues/section-5b-rows-301-325.md) under
[D-113](../decisions/D-113.md). Tested without Revit - [`test_document_pin.py`](../../tests/test_document_pin.py),
[`test_earlier_answers.py`](../../tests/test_earlier_answers.py) and the 5b-324 section of
[`test_mcp_serves.py`](../../tests/test_mcp_serves.py) - and NOT YET RUN IN REVIT.** What was measured in
Revit before it was built is in D-113: one read of `Document.CreationGUID` on *Heron loads test*. **Before
any row: the add-in rebuilt and deployed to every installed release, Revit restarted, and the Claude app
restarted** - the new id travels from the add-in, and an add-in older than this sends none. Every row
reads or keeps answers in Heron's own knowledge folder; **none writes to a model.** The owner's files under
`%APPDATA%\Heron\knowledge\projects\` named `8764c510-57b7-44c3-bddf-266d86c26380-0000c160*` are only ever
read: write down their dates and sizes before CK1 and compare after CK3.

| # | Run | Look for |
|---|---|---|
| **CK1** | **The model that found it** - Revit 2024, *Heron loads test* open. Ask Heron to count the ducts, then *"calculate the loads for this building"* | The chat's answer begins **EARLIER ANSWERS - NOT USED HERE** (the Companion's Loads panel shows the same question in its result line after a Recalculate - it does not print the opening answer), listing *Project2* (4 HVAC standards, its load runs, room profiles Office and Reception) and *Heron loads test* (the runs of 2026-10-06), and saying none of it was used. The loads questions are asked - design weather, set points, profiles - and no *Reception* profile appears unless he gives one. **Negative:** the knowledge folder gains nothing named `8764c510...` and every such file has its old date and size |
| **CK2** | **His answer** - he says which name, if any, is *Heron loads test*, and Heron is asked to use it (`heron_earlier_answers`) | A name: *"Copied what was kept for ..."*, and files named `c95db604-0abd-4bc5-9ebd-3ece37b3ce52...` appear beside the old ones - the model's own id, as read in D-113. *None*: *"Recorded: none ..."* and nothing copied. **Negative:** ask for the loads again - the EARLIER ANSWERS heading does not come back, and a second answer is refused |
| **CK3** | **A second model from the same template** - a new project from the default template (or any of his own test projects), counted, then `heron_hvac` *ventilation* | The four standards are asked afresh - not the ones CK1 or CK2 kept - and the EARLIER ANSWERS question is asked for this model too. **Negative:** back in *Heron loads test*, nothing is asked twice |
| **CK4** | **A copy keeps its answers** - two copies of one model one after the other, e.g. `D:\Ajmal\Heron-Proving\Snowdon-scratch.rvt` then `Snowdon-E24-detached.rvt`: count something in the first, answer the four HVAC standards; then *use this model* on the second and ask the same | The second is NOT asked the standards - D-113 measured that copies of one model carry one id, and this is that measurement through the API. **Negative:** CK3's model, from a template, was asked |
| **CK5** | **Revit 2020** - `Desktop\PIPE.rvt` open, counted, then `heron_hvac` *ventilation* with the four standards given | **NOTHING IS KEPT FOR THIS MODEL** and why: Revit 2020 has no id of its own for a model. No new file under `projects\`. **Negative:** the same request in Revit 2024 on CK3's model keeps them |
| **CK6** | **The pin** - pinned to *Heron loads test*, click into CK3's model, ask Heron to select all ducts | The other model's ducts ARE selected - the add-in's own guard still compares the template's id (5b-324, *not fixed here*) - and Heron says so: *"Heron SELECTED ... in <other> before it could tell ..."*, naming both models, never *"Nothing has been sent to Revit"*. **Negative:** the pin stays on *Heron loads test* - ask for the loads again and it is that model's answer |

### Ready to run (2026-12-09)

Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

**No job file.** Every CK row is Heron's own knowledge folder and the chat, not a fragment proof - `batch-prove` cannot settle any of them. **Before CK1:** the add-in rebuilt and deployed for Revit 2020 and 2024, Revit restarted, the Claude app restarted. Write down the date and size of every file under `%APPDATA%\Heron\knowledge\projects\` named `8764c510-57b7-44c3-bddf-266d86c26380-0000c160*`. Nothing here changes a model.

- **CK1** (Revit 2024, *Heron loads test* open, a fresh chat)
  1. Type: *"count the ducts"*, then *"calculate the loads for this building"*.
  2. Look at: the opening of Heron's answer, then `projects\` in Explorer.
  3. PASS: the answer starts **EARLIER ANSWERS - NOT USED HERE**, lists *Project2* and *Heron loads test*, says none was used; the loads questions are asked; no file named `8764c510...` added or changed. FAIL: no such heading, a *Reception* profile offered unasked, or an `8764c510...` file changed.
- **CK2** (same chat)
  1. Type: *"use the earlier answers from Heron loads test"* (or *"none of those is this model"*).
  2. PASS: *"Copied what was kept for ..."* and new files named `c95db604-0abd-4bc5-9ebd-3ece37b3ce52...` (or *"Recorded: none ..."*, nothing copied). Then type *"calculate the loads for this building"* again: no EARLIER ANSWERS heading. FAIL: the heading comes back, or a second answer is taken.
- **CK3** (Revit 2024, a new project from the default template)
  1. Type: *"count the walls"*, then *"check the ventilation for this model"*.
  2. PASS: the four HVAC standards asked afresh, and the EARLIER ANSWERS question asked for this model. Back in *Heron loads test*, nothing asked twice. FAIL: CK1's or CK2's answers reused.
- **CK4** (Revit 2024, two copies of one model, e.g. `D:\Ajmal\Heron-Proving\Snowdon-scratch.rvt` then `Snowdon-E24-detached.rvt`)
  1. In the first: *"count the ducts"*, *"check the ventilation for this model"*, answer the four standards.
  2. Open the second, type *"use this model"*, then the same ventilation sentence.
  3. PASS: the second is NOT asked the standards. FAIL: asked again.
- **CK5** (Revit 2020, `Desktop\PIPE.rvt`)
  1. Type: *"count the pipes"*, then *"check the ventilation for this model"*, giving the four standards.
  2. PASS: **NOTHING IS KEPT FOR THIS MODEL** with the reason (Revit 2020 has no model id); no new file under `projects\`. FAIL: a file written.
- **CK6** (Revit 2024, pinned to *Heron loads test*, CK3's model open beside it)
  1. Click into CK3's model, type *"select all ducts"*.
  2. PASS: Heron says *"Heron SELECTED ... in <other> before it could tell ..."*, naming both models; never *"Nothing has been sent to Revit"*. Then *"calculate the loads"* answers for *Heron loads test*. FAIL: no warning, or the pin moved.
