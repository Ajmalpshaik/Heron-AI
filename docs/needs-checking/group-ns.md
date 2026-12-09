# Needs checking — Group NS

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NS - a write's values before and after: `readBack` (2026-11-12)

**Tracked as GitHub issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

[D-156](../decisions/D-156.md) puts each changed element's old and new values on a write's reply. **It
compiles for 2020 to 2027, every Revit member it calls exists in every release
(`tools/check-api-surface.py`), and the comparing runs without Revit** (`tests/test_read_back.py`, whose
checks were seen to fail on the code before the change). **None of it has run in Revit.**

**Repaired the same day, after an independent review** ([row 5b-1595](../fragment-issues/row-5b-1595.md),
[row 5b-1597](../fragment-issues/row-5b-1597.md), [row 5b-1598](../fragment-issues/row-5b-1598.md) and
[row 5b-1599](../fragment-issues/row-5b-1599.md)): one value is one line of the reply whatever it holds, a
read-back Heron cannot read costs one line and never the reply, the words claim only what was read, and
a parameter is paired across the two reads by its own id - so one a type change took away or brought is
said as removed or added, and a name two parameters share is printed `Name (id N)`. NS2 and NS4 below
say what the reply says now, and NS7 to NS12 are new. The chat's half is run by `tests/test_read_back.py` section 9 and the pairing by
`tests/Heron.ReadBack.TestHost`; **none of it has run in Revit**, and an add-in built before the repair
pairs by read order still.

**The model:** a saved scratch project copied for the purpose - never the owner's own work. Changes ON.

| ID | Do this | Pass looks like |
|---|---|---|
| **NS1** | Select three ducts, then ask for a PROVEN change that raises their offset - a **dry run** first (D-155) | `before -> after: 3 of 3`, each duct's offset old -> new in the project's units, and `from the dry run`. The model is unchanged afterwards |
| **NS2** | The same change, **kept** | The same three lines, `mode` selection. Any other element Revit counted - a fitting the ducts are joined to - is counted *not read*, with the sentence saying why: *a kept change reads only what was selected before it ran*, and the limit. **No line sends the chat to run it again as a dry run** |
| **NS3** | *The negative:* a dry run of a change that touches one element, on a model where nothing else moves | Only that element is listed. **No other element shows a difference** - if one does with no real change, a parameter's text moves by itself and D-156's "What is not known" is answered the bad way |
| **NS4** | Move a wall that has a hosted door, as a dry run | The wall's `Location` old -> new. The door, if Revit counts it, is either listed with its own moved location or counted *no difference in any value Heron reads* - never silently left out, and with no cause given for it |
| **NS5** | A dry run that changes 50 or more elements on a large model | The reply still comes back; note how much longer it took than the same run before this change. 50 read, the rest counted *not read* |
| **NS6** | Discard a change in the Keep or Discard box (*Ask to Keep* ON) | **No read-back** on the reply - the Discard's own verdict only |
| **NS7** | *A text value of several lines.* Give one element a Multiline Text parameter - or paste two lines into its Comments - and run a dry run that changes that value. Then the same with a value holding a double quote and `->` | The value is on **ONE line** of the reply, inside its quotes, its line break written `\n` and its quote `\"`. **No line of the reply starts with any of the value's own words.** *The negative:* a one-line value reads exactly as Revit's Properties palette shows it |
| **NS8** | *Revit 2020 and 2021, where `AsValueString` is least known.* On each: a dry run that changes a text parameter (Comments), a Yes/No instance parameter, and a level parameter (a duct's Reference Level), on one element | Each shows old -> new in words a modeller knows - the text, `Yes`/`No`, the level's name - **or record exactly what it shows instead**: `1`/`0`, an id, or `""`. A text parameter that changed never reads `""` -> `""`. *The negative:* the two of the three parameters a second run does not change show no difference |
| **NS9** | *Two parameters with one name.* Add a project parameter named `Comments` to Ducts, beside Revit's own. A dry run that changes ONLY the project parameter's value, run three times | **Exactly one value differs each time, and it is the same one each time** - shown as `Comments (id N)` with the project parameter's own id, the same on all three runs; Revit's own is never shown as changed. *The negative:* a dry run that changes neither shows no difference under either. If the id shown moves between runs, or the built-in one is shown changing, the pairing by id did not hold - a 5b row is owed |
| **NS10** | *An imperial project.* NS1 on a project in feet and fractional inches | The offset reads as the project shows it - `7' - 0"` - with its inch mark written `\"` inside the quotes, on one line. `Location` is still in millimetres: that one is Heron's own, and the reply says `mm`. *The negative:* a duct whose offset did not change shows no difference - a length that rounds differently before and after would show one |
| **NS11** | *A large selection, for the time it costs.* Select 500 elements or more on a large model and keep a change to them; then the same change with nothing selected | The reply comes back both times. **Note the seconds each took**, against the same change on an add-in from before D-156 if one is to hand. `read` is the add-in's limit (`HeronReadBack.MostRead`), the rest are counted *not read* with that limit said. *The negative:* with nothing selected the read-back is ONE line saying none of them was selected |
| **NS12** | *A type change, where the SET of parameters differs between the two reads.* A dry run that changes one duct from a rectangular type to a round one - or one family instance to a type of another family - on an element whose old and new types carry different parameters | The type's own value old -> new. **Each parameter only the old type had reads `value -> (none)`, each only the new one has reads `(none) -> value`, and no parameter that kept its value is shown as changed** - whatever names the two types' parameters share. *The negative:* the same element changed to another type of the SAME family shows no `(none)` on either side. If a value that did not change is shown against another's, pairing is not by id - a 5b row is owed |
| **NS13** | *Asked, did not change ([row 5b-1903](../fragment-issues/row-5b-1903.md), [D-196](../decisions/D-196.md)), added 2026-11-21.* On a scratch plan, pin one of three ducts (Modify > Pin). (a) `MOVE_ELEMENTS` handed the three by id, up 200 mm, as a **dry run**. (b) The same, **kept** through the box (*Ask to Keep* ON). (c) `TAG_ELEMENTS_IN_VIEW` handed the same three in that plan, rolled back. (d) **Negative:** unpin it, then (a) again | (a) and (b): the reply's *asked, did not change: 1 of the 3 element(s) this job was handed* names the pinned duct by id and *Ducts*, and the two that moved are on the `before -> after` lines; `MOVE_ELEMENTS`'s own `blocked` names the same duct. Write down whether Revit refused the pinned one with a message or left it in silence - D-196 says this is not known. (c): all three listed as asked, did not change, and the line says it is Revit's count - a tag changes no host. (d): no *asked, did not change* line at all |

### Ready to run (2026-12-09)

*Written by session J4 for issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) - a cloud session, no Revit, nothing run, nothing struck.* Taken from the rows above. A saved scratch project copy, Changes ON, the add-in built after the repair of rows 5b-1595 to 5b-1599 (an older one pairs by read order). Read the reply's `before -> after` lines in each.

- **NS1** - Select three ducts; *"raise the offset of these ducts by 100 mm - dry run first"* (OWNER: the amount). PASS: `before -> after: 3 of 3`, each offset old -> new in project units, `from the dry run`; model unchanged.
- **NS2** - The same, kept. PASS: the same three lines, `mode` selection; any joined fitting counted *not read* with *a kept change reads only what was selected before it ran*; no line sends the chat to run it again as a dry run.
- **NS3** - Negative: a dry run touching one element on a model where nothing else moves. PASS: only that element listed. FAIL: another element shows a difference.
- **NS4** - *"move this wall 500 mm as a dry run"* on a wall hosting a door. PASS: the wall's `Location` old -> new; the door listed with its own location or counted *no difference in any value Heron reads* - never silently left out.
- **NS5** - A dry run changing 50+ elements on a large model. PASS: reply comes back; 50 read, the rest *not read*; write down the seconds.
- **NS6** - Ask to Keep ON; a change, press **Discard**. PASS: no read-back on the reply, only the Discard verdict.
- **NS7** - Put two lines into one element's Comments; dry run changing it. Then a value holding `"` and `->`. PASS: ONE line, quoted, `\n` and `\"`; no reply line starts with the value's own words. Negative: a one-line value reads as the Properties palette shows it.
- **NS8** - Revit 2020 and 2021: one dry run changing Comments, a Yes/No instance parameter and a duct's Reference Level. PASS: text, `Yes`/`No`, the level's name - or write down exactly what shows (`1`/`0`, an id, `""`). Negative: a second run that changes two fewer shows no difference on them.
- **NS9** - Add a project parameter `Comments` to Ducts; a dry run changing only it, three times. PASS: one value differs each time, shown `Comments (id N)` with the same id all three runs; Revit's own never shown changed. FAIL: id moves or the built-in one changes - a 5b row is owed.
- **NS10** - NS1 on a feet-and-inches project. PASS: offset as the project shows it (`7' - 0"`), inch mark `\"`, one line; `Location` in `mm`. Negative: an unchanged duct shows no difference.
- **NS11** - Select 500+ elements on a large model; keep a change; then the same with nothing selected. PASS: both replies come back, seconds written down; `read` at the add-in's limit, rest *not read*; with nothing selected ONE line saying none was selected.
- **NS12** - Dry run changing one duct from a rectangular type to a round one. PASS: type old -> new; old-only parameters `value -> (none)`, new-only `(none) -> value`, unchanged ones not shown. Negative: a type of the SAME family shows no `(none)`.
- **NS13** - On a scratch plan, pin one of three ducts. (a) *"move these three ducts up 200 mm, dry run"* handed by id; (b) the same kept through the box (Ask to Keep ON); (c) *"tag these three ducts in this view"*, rolled back; (d) unpin, (a) again. PASS: (a)(b) *asked, did not change: 1 of the 3 element(s) ...* naming the pinned duct and *Ducts*; `blocked` names it too; write down whether Revit refused it with a message or in silence. (c) all three asked, did not change, said as Revit's count. (d) no such line.
