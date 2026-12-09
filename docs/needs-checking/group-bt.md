# Needs checking — Group BT

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-02 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by hand, in the shape
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py) gives every group.

## Group BT - an HVAC answer asks a project's standards once, and keeps them for that project only (2026-10-02)

**Tracked as GitHub issue [#1004](https://github.com/Ajmalpshaik/Heron-AI/issues/1004) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #1004).** Struck: none. Still owed: BT1, BT2. No card is involved - `heron_hvac` is chat-side code - and no run against a key Revit itself reports is recorded anywhere. Read BT2 with [D-113](../decisions/D-113.md): the file is named by `Document.CreationGUID`, not the Project Information UniqueId, and on Revit 2020 to 2023 nothing is kept at all ([Group CK](group-ck.md), issue #996, owns those rows). Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

**The owner's PC, any Revit release, two models.** [D-111](../decisions/D-111.md): `heron_hvac` asks a
project's governing standards once and keeps them in `%APPDATA%\Heron\knowledge\projects\<key>.hvac.json`,
named by the Project Information UniqueId the open model reports. **What is already known, and it is NOT
a proof:** [`tests/test_hvac.py`](../../tests/test_hvac.py) section 7 holds the keeping, the replacing and
the refusal to guess, against stand-in project keys. **Nothing has run against the key Revit itself
reports**, which is the half that decides which file an answer lands in.

**Since [D-113](../decisions/D-113.md), 2026-10-06, the file is named by the model's own id,** `Document.CreationGUID`, not its Project Information UniqueId - every model made from one template reports the same one of those, and *Heron loads test* was given Project2's answers under it ([5b-324](../fragment-issues/section-5b-rows-301-325.md)). **Run BT2 with two models made from the SAME template:** that is the case the old key failed, unseen until that day. On Revit 2020 to 2023 nothing is kept at all; [Group CK](group-ck.md) holds those rows.

| # | Check | Expected |
|---|---|---|
| **BT1** | Open a model, ask Heron to count something in it, then ask `ventilation` for one office zone with the four standards given; ask again without them | The first answer says *kept for this project*, the second asks nothing and says *recorded for this project*, and one new file sits under `knowledge\projects\`, named by the model's own id - its `CreationGUID` since D-113, below; this said its Project Information UniqueId until then. **Negative:** in a new chat that has read nothing from the model, the same first request says *NOT KEPT* and writes no file **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. Run it on Revit 2024 or later: on 2020 to 2023 the expected "kept" never happens (Group CK's CK5). |
| **BT2** | Open a second model in the same Revit, say *use this model*, count something in it, and ask `ventilation` again | The four are asked afresh and nothing from the first model's file is used; a second file appears and the first is unchanged. **Negative:** back on the first model, nothing is asked **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. Needs two models made from the SAME template, on a release that has `CreationGUID` (2024 on). |

### Ready to run (2026-12-09)

Written by session J15 in a cloud session with no Revit. **Nothing here has run.** Revit 2024 or later (2020-2023 keep nothing - Group CK). Two scratch models made from the **same template**.

- **BT1 - in a chat.** Open model A. Type: *"How many ducts are in this model?"* then *"What ventilation does one office zone of 50 m2 with 5 people need? Ventilation standard 62.1-2022, energy standard 90.1-2022, QCS edition none, CIBSE beside ASHRAE false."* (the four `heron_hvac` asks for - D-111). Then ask the ventilation question again without them. **Pass:** first answer says *kept for this project*, second asks nothing and says *recorded for this project*; one new file under `knowledge\projects\` named by the model's `CreationGUID`. **Negative:** a NEW chat that has read nothing from the model, the same first question: *NOT KEPT*, no file. **Fail:** a file written by the negative, or the second answer asks again.
- **BT2 - same chat.** Open model B in the same Revit. Type: *"Use this model."*, *"How many ducts are in this model?"*, then the ventilation question. **Pass:** the four standards asked afresh; a second file appears; model A's file unchanged (time stamp). **Negative:** switch back to model A, ask again - nothing asked. **Fail:** model B answered with model A's standards.
