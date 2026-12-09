# Needs checking — Group RU

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RU - a linked model's elements read by a card that opts in (`linked: read`), and refused by every card that does not - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1671](https://github.com/Ajmalpshaik/Heron-AI/issues/1671) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-217](../decisions/D-217.md), the owner's answer (a) to [Q-111](../open-questions/tier-3.md) - [row 75](../fragment-issues/section-5-rows-051-075.md)
part (3), issue [#932](https://github.com/Ajmalpshaik/Heron-AI/issues/932). Built in a cloud container with no Revit
(session S46): the chain now keeps which link placement a list of one linked model's elements was read through, and the
binder looks those ids up in that link's own model for a need whose card says `linked: read`, on a read only. The first
and only card to say so is [`count-elements`](../../brain/fragments/count-elements/fragment.yaml) (`COUNT_ELEMENTS`,
version 2, held at DRAFT with its unchanged proof). Every other card keeps row 75's refusal word for word. The add-in
compiles on 2020 to 2027 (`tools/check-compile.py`, 2026-12-03); the pure rules are checked in
`tests/test_binding_note.py`. **Nothing here has run in Revit.**

**Where:** Revit 2024 (any release will do), the add-in from `main` once this merges (`python tools/heron-ready.py`).
A **scratch copy** of a host model with a structural link loaded - Snowdon-scratch_ajmal.al with *Snowdon Towers
Sample Structural* is the model `select-from-link` was proved on. Every step is a read; nothing is changed.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RU1**~~ | One chat, two reads. `SELECT_FROM_LINK` linkName "Structural", categories Structural Framing; then `COUNT_ELEMENTS` with nothing selected | `count` equals the number `select-from-link` reported (its first finding); the binding note reads *"elements from select-from-link, read in the linked model '...Structural...' (Q-111) (N)"*. **FAIL:** a refusal saying NOTHING WAS BOUND, or a count that differs |
| ~~**RU2**~~ | *Negative.* The same two steps, but the second is a READ card that did not opt in - `DESCRIBE_ELEMENTS` | Refused, *NOTHING WAS BOUND*, in row 75's words (*"...those elements belong to '...Structural...', not to ..."*) - exactly as before this change. **FAIL:** anything described |
| **RU3** | The same file placed twice. Link the structural file a second time, moved 10 m. `SELECT_FROM_LINK` naming ONE placement by its whole name, then `COUNT_ELEMENTS` | The count is read through the placement named - the binding note names it - because the `linkTransform` the first step handed on matches that placement only. **FAIL:** the other placement named. A refusal saying the file is linked here 2 times is safe but means placements are not being told apart: record it |
| **RU4** | Write, once RU1 to RU3 pass: a proof for `count-elements` version 2 with RU1 as its positive case and RU2 as its negative, signed by the owner; remove its `proof-held:` and promote it | `count-elements` PROVEN at version 2 |

**Run 2026-12-05, Revit 2024, session 14992, on Revit's own "Snowdon Towers Sample HVAC" (command line).** RU1 **PASS**: `SELECT_FROM_LINK` Structural Framing in the structural link handed on 942, and `COUNT_ELEMENTS` counted 942 - the binding note read *"elements from select-from-link, read in the linked model 'Snowdon Towers Sample Structural.rvt : Structure : location <Not Shared>' (Q-111) (942)"*; Structural Columns the same way gave 74. RU2 **PASS**: `DESCRIBE_ELEMENTS` refused, *NOTHING WAS BOUND*. **RU3 NOT RUN** (the same file linked twice was not arranged), so `count-elements` stays DRAFT with its `proof-held:`.

**RU3, 2026-12-05 night: still NOT RUN.** A link made in "S1205 Blank" by `link-files` stays unloaded (Group OU, OU5), and loading it is the owner's click (D-221); Snowdon HVAC, whose structural link is loaded, would have taken Revit past the night's memory stop. Owed on a fresh Revit: in Snowdon HVAC, `COPY_ELEMENTS` the structural link instance 10 m, then RU3.

**Audit 2026-12-09 (A34, a cloud session, no Revit; docs only, nothing run).** RU1 and RU2 struck: their PASS is the run of 2026-12-05 above (Revit 2024, Snowdon Towers Sample HVAC). RU3 and RU4 still owed - `count-elements` reads DRAFT at version 2 with its `proof-held:` on `main`.
