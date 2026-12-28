# Needs checking — Group VM

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VM - what uses a value is worked out again, and a refusal says what is known - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2598](https://github.com/Ajmalpshaik/Heron-AI/issues/2598) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on Revit 2024 a size looked up in a size table kept the old table's size after the table's name was changed in every type
([row 5b-2578](../fragment-issues/row-5b-2578.md), issue [#2466](https://github.com/Ajmalpshaik/Heron-AI/issues/2466)); one element handed to `GROUP_ELEMENTS` read *NOTHING CHANGED*
([row 5b-2870](../fragment-issues/row-5b-2870.md)); and `SET_CATEGORY_VISIBILITY` called a view template *the usual reason* without reading it ([row 5b-2871](../fragment-issues/row-5b-2871.md)).
`TAG_AREAS` and `SET_AIR_TERMINAL_FLOW` gave ids and no reason ([row 5b-2509](../fragment-issues/row-5b-2509.md), issue
[#2424](https://github.com/Ajmalpshaik/Heron-AI/issues/2424)). All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027, and each card runs whole against a stand-in in
`tests/test_type_values_work_out_their_users.py`, `tests/test_stands_where_asked.py` and `tests/test_areas_and_flows_say_why.py`.
How an answer opens is held in `tests/test_state_results.py`. **Nothing here is a proof.**

**Where, VM1 to VM9:** a new scratch family with two types, two size tables *A* and *B* of one column, a Text parameter `Table` = *A*, a
length `L` with a `size_lookup` through `Table`, and a length `M` = `L` + 20 mm. **VM10 to VM18:** a scratch copy of a sample project. Every
change through `revit_change`, one Undo after each, nothing saved. Revit 2024 first, then 2020, then 2027.

| ID | Do this | Pass looks like |
|---|---|---|
| | *What uses a value* - `SET_FAMILY_TYPE_VALUES` | |
| **VM1** | **The other table, every type.** `typeName=all`, `values=Table=B` | `L` and `M` read *B*'s size in both types. The answer says *Also worked out again*, with both and what they give. Both formulas read as before |
| **VM2** | **One type.** The same with one type's name | That type reads *B*'s size, the other still *A*'s. The same sentence |
| **VM3** | *Must be refused:* **a table the family does not hold.** `Table=NoSuchTable`, for every type, then for one | Refused before anything is written, with *A* and *B* named. `Table` and `L` as they were |
| **VM4** | *Must be refused:* **no name at all.** `Table=` with nothing after it | Refused as VM3 |
| **VM5** | **The name in another case.** *b* for *B* | **Write down** what Revit does. Either `L` reads *B*'s size, or nothing is kept. Never kept with `L` at the old size |
| **VM6** | **Through another parameter.** `Table` = `Table2`, a second Text parameter. `Table2=B`; then, *must keep nothing*, `Table2=NoSuchTable` | *B*'s size, with `Table`, `L` and `M` named. Then nothing is kept, and the tables held are named |
| **VM7** | *Must not change:* **a text nothing uses,** every type; then the same in a family with no size table | Written, as before. No word of a formula |
| **VM8** | **A length that a formula uses,** every type | What uses it follows, and is named |
| **VM9** | **A size that drives a form.** A labelled dimension on `L` between two planes; VM1 again | The form follows in both types, or nothing is kept and the answer says which dimension does not |
| | *How an answer opens* - `GROUP_ELEMENTS` | |
| **VM10** | *Must be refused:* **one element alone;** then three, with a name another group has | REFUSED both times, with the reason. No group is made |
| **VM11** | **Three elements,** no name | KEPT, with the group's name |
| | *Is it the template* - `SET_CATEGORY_VISIBILITY` | |
| **VM12** | *Must be refused:* **the template holds it.** A view whose template has *V/G Overrides Annotation* ticked: hide *Duct Tags* | Refused, with Revit's words, the template's name and *holds V/G Overrides Annotation* |
| **VM13** | **The template leaves it.** The same row unticked in the template, the same call | Switched, `changed` 1. If Revit refuses it all the same, the answer says the template is not the reason. *V/G Overrides Model* is still ticked: hide *Ducts*, and that one is refused by its name |
| **VM14** | **An imported drawing** in the view of VM12: hide it. Then a sub-category of *Ducts* | The drawing is switched, or the answer says that whether the template holds it was not read. The sub-category is refused as *V/G Overrides Model* |
| | *Why it was left* - `TAG_AREAS`, `SET_AIR_TERMINAL_FLOW` | |
| **VM15** | **An area of a linked model** with one of this model, if one can be handed in. `TAG_AREAS` | `tagged` 1. `notPlacedWhy` says the other belongs to another model, with its id. If it cannot be handed in, say so: NOT RUN |
| **VM16** | *Must not change:* **two areas of this model,** no tag yet | `tagged` 2, `notPlacedWhy` empty |
| **VM17** | *Must be left:* **a read-only flow.** `SET_AIR_TERMINAL_FLOW`, a file with a terminal that takes its flow and one whose flow parameter has a formula in its family | The first changed. The second in `refused`, and `refusedWhy` names the parameter and says it is read-only |
| **VM18** | *Must not change:* **two terminals that take it** | `changed` 2, both flows read back, `refusedWhy` empty |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch family of four types with two size tables and on a scratch project, at 69f46cbea.
Since then one sentence changed: VM6's refusal ended with Revit's *Parameter name: formula*, and now keeps Revit's first line alone.
Revit 2020 and Revit 2027: NOT RUN.

| ID | Result |
|---|---|
| VM1 | **PASS.** `L` 222 and `M` 242 at once, from 111 and 131, in every type, and both are said with their formulas as they were |
| VM2 | **PASS.** One type back to *A*: 111 and 131, said |
| VM3 | **PASS,** both ways. Refused before anything is written, the two tables named |
| VM4 | **PASS** |
| VM5 | **Revit takes a table's name in another case:** KEPT, and `L` reads the right size |
| VM6 | **PASS.** `Table`, `L` and `M` named and right, 222 and 242. *NoSuchTable*: rolled back, the tables named, the values as before |
| VM7 | **PASS,** both; the family with no size table for one type |
| VM8 | **PASS.** 300 in every type, and *Q gives 600 mm* is said |
| VM9 | NOT RUN |
| VM10 | **PASS,** both: REFUSED with the reason |
| VM11 | **PASS.** KEPT |
| VM12 | **PASS.** *Duct Tags* refused with the template and *V/G Overrides Annotation* named; *Walls* the same with *V/G Overrides Model* |
| VM13 | **PASS for the switch.** Unticked: KEPT, `changed` 1. *Ducts* after it: not reported |
| VM14 | NOT RUN |
| VM15 | NOT RUN, and neither is an area Revit itself refuses |
| VM16 | **PASS.** `notPlacedWhy` empty. A wall is named in `notAreas`, and a floor plan is REFUSED |
| VM17 | NOT RUN |
| VM18 | **PASS** with three terminals, read back. A wall is named in `notATerminal`, and `refusedWhy` is empty |
