# Needs checking — Group QW

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in this
> file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back into the
> register for every tool that reads the register.

## Group QW - the Delete box announced: a preview that deletes says the box is coming and what goes by category, and a box that closed by itself says TIMED OUT with the time it had - NOT RUN (2026-11-26)

**Tracked as GitHub issue [#1435](https://github.com/Ajmalpshaik/Heron-AI/issues/1435) since 2026-11-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** seen 2026-11-22 on Revit 2024.3, model `Tower 171.rvt`: making a curtain system on 14 faces of a mass
would also delete 49 elements, so Heron's Delete box ([`HeronDeleteQuestion`](../../revit/Heron.Revit.Addin/HeronDeleteQuestion.cs),
D-142) came up. Nobody had been told to expect it, nobody answered in time, it closed by itself, and nothing was
made or deleted; the 49 ids the dry run had listed no longer existed when looked up ([row 5b-1992](../fragment-issues/row-5b-1992.md),
issue [#1280](https://github.com/Ajmalpshaik/Heron-AI/issues/1280)). Fixed in code 2026-11-26:

- A **preview** (dry run) that Revit counts deletions in now carries `deleteAhead`, `deleteAheadByCategory`,
  `deleteAheadMadeAndGone` and `deleteAheadSays`, read AFTER the preview's rollback
  ([`RevitFragmentDelete.cs`](../../revit/Heron.Revit.Addin/RevitFragmentDelete.cs) `WithDeleteAhead`): the
  elements back in the model are counted by category, and an id that names nothing - made by the change itself
  and removed by it again - is counted apart, never listed. The chat prints `deleteAheadSays` first
  ([`heron_run_records.verdict_line`](../../mcp/server/heron_run_records.py)): kept, Revit will show the Delete
  box for them - or, with Ask to Delete off, it will not and the chat's word is the yes (D-197).
- A box that **closed by itself** now says *"TIMED OUT, NOT ANSWERED - nothing was made and nothing was
  deleted"* and how long it had to be answered (`revit.askTimeoutSeconds`, 300 s by default).

**What is done and what is not.** The add-in compiles; `tests/test_delete_box.py` section 8,
`test_keep_question.py`, `test_ask_to_delete.py` and `test_rollback_witness.py` pass. **Never run in Revit.**
That a preview's deleted ids are back in the model after its rollback, and that the curtain-system case's ids are
the change's own, are expected, not seen. **Owed to the owner, not decided here:** whether 300 seconds is long
enough for a change this size.

**The model: scratch** - Revit 2024 (the release it was seen on), a copy of a sample model or a new project with
one mass. Every run is a dry run or answered as the row says.

**Matched to the recorded proofs, 2026-12-03 (session R8, a cloud session with no Revit; issue #1435).** Group QW is the add-in's Delete box, so no card proof can answer it, and no run of it is recorded. All five items are still owed; nothing is struck.

| ID | Do this | Pass looks like |
|---|---|---|
| **QW1** | **Negative, first.** A dry run of a change that deletes nothing - rename one view | No `deleteAhead` on the reply, and the chat's line reads exactly as before **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code (`RevitFragmentDelete.cs`, `HeronDeleteQuestion.cs`, `heron_run_records.py`), not a card: no proof exists to match, and no run record of it exists outside this file. **RUN 2026-12-03 on Revit 2020 (session 17256, add-in 0.4.0.0 built from `main` 0e055742), the sample "P1102 MEP" - the Heron half HELD.** `rename-elements` by the command line, rolled back, renamed one floor plan ("QW1 Level 1 HVAC Plan"): `renamed 1`, nothing refused, and no delete-ahead sentence or field anywhere in the reply (the word "delete" does not appear in it). **Not struck:** the chat's line was not seen - the command line prints its own reply, and this chat's Heron server was older than the change, so "reads exactly as before" in a chat is still owed. |
| **QW2** | A dry run of a change that deletes elements already in the model - change one wall's type to one that loses its hosted door, or delete two walls with doors | `deleteAhead` equals what Revit counted, `deleteAheadByCategory` names each category with its count, `deleteAheadMadeAndGone` 0, and the chat's first line is `deleteAheadSays` **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code (`RevitFragmentDelete.cs`, `HeronDeleteQuestion.cs`, `heron_run_records.py`), not a card: no proof exists to match, and no run record of it exists outside this file. **RUN 2026-12-03 - FAILED.** Revit 2020 (build 20191106_1200), add-in 0.4.0.0 from `main` at `0e055742`, session 17256, scratch model *P1102 MEP* (a copy of Revit 2020's `rme_advanced_sample_project.rvt`), command line, rolled back, Ask to Delete off: `delete-elements` on two walls (573298, 573299, no `--apply`). The command line printed the AHEAD line (`deleteAheadSays`) - *"Kept, this change would also delete 190 elements - 187 Automatic Sketch Dimensions, 2 Walls, 1 Mechanical Equipment. ..."* - but Revit's own trial of the same delete (the card's `deleted`) took 7: Walls 2 and Automatic Sketch Dimensions 5, no equipment. So `deleteAhead` does not equal what Revit counted; `deleteAheadMadeAndGone` 0 is inferred from the sentence, not printed. Recorded as row [5b-2158](../fragment-issues/row-5b-2158.md), issue [#1744](https://github.com/Ajmalpshaik/Heron-AI/issues/1744). |
| **QW3** | A dry run of `CREATE_CURTAIN_SYSTEM` on mass faces where it removes elements it made (the row's case) | Write down `deleteAhead` and `deleteAheadMadeAndGone`: the ones not in the model after the rollback are counted apart, never listed by id **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code (`RevitFragmentDelete.cs`, `HeronDeleteQuestion.cs`, `heron_run_records.py`), not a card: no proof exists to match, and no run record of it exists outside this file. It also needs `create-curtain-system`, DRAFT at version 2. |
| **QW4** | With Ask to Delete off (Heron's Settings), QW2 again | `deleteAheadSays` says Revit will not ask and the chat's word is the yes **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code (`RevitFragmentDelete.cs`, `HeronDeleteQuestion.cs`, `heron_run_records.py`), not a card: no proof exists to match, and no run record of it exists outside this file. **Seen 2026-12-03 in QW2's run (Revit 2020, P1102 MEP, command line, rolled back), where Ask to Delete was off - the wording held, the count did not.** The AHEAD sentence ended *"Ask to Delete is off in Heron's Settings, so Revit will not ask: the chat's word is the yes - ask the modeller in words before sending it (D-197)."* - this item's pass line. But it named 190 elements where Revit deleted 7, which is QW2's failure (row [5b-2158](../fragment-issues/row-5b-2158.md)). Not struck: run again once 5b-2158 is fixed, and seen in a chat. |
| **QW5** | Keep QW2's change (Ask to Delete on) and do not answer the Delete box; set `revit.askTimeoutSeconds` to 60 in heron.config first | The box closes by itself after 60 s; nothing deleted; the reply's `deleteAsking` says *"TIMED OUT, NOT ANSWERED"* and *"the box had 60 seconds to be answered"*. Put the setting back **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code (`RevitFragmentDelete.cs`, `HeronDeleteQuestion.cs`, `heron_run_records.py`), not a card: no proof exists to match, and no run record of it exists outside this file. |
