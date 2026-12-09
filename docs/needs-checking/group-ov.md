# Needs checking — Group OV

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group OV - a resumed chat takes back its model, health names who holds it and which model a change goes to, the panel's outcome line, and two add-in fixes (2026-11-20)

**Tracked as GitHub issue [#1123](https://github.com/Ajmalpshaik/Heron-AI/issues/1123) since 2026-11-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** issues [#1033](https://github.com/Ajmalpshaik/Heron-AI/issues/1033), [#1031](https://github.com/Ajmalpshaik/Heron-AI/issues/1031),
[#1043](https://github.com/Ajmalpshaik/Heron-AI/issues/1043), [#953](https://github.com/Ajmalpshaik/Heron-AI/issues/953),
[#952](https://github.com/Ajmalpshaik/Heron-AI/issues/952) and [#1082](https://github.com/Ajmalpshaik/Heron-AI/issues/1082),
worked in a cloud container with no Revit on 2026-11-20. **What is tested and not run:** every project
compiles for Revit 2020 to 2027 (`tools/check-compile.py`); the hold's rule is run without Revit by
`tests/Heron.ModelHold.TestHost`; the bridge's `info` on the wire by `tests/test_bridge_roundtrip.py`; the chat side by `tests/test_model_hold.py`, `tests/test_session_binding.py`,
`tests/test_outcome_line.py`, `tests/test_delete_box.py` and `tests/test_category_by_name.py`. **Nothing here
has run in Revit.**

**What changed, in one line each:**

- **[D-188](../decisions/D-188.md), #1033** - the MCP server's conversation is made from the Claude app's own
  name for the chat, so a chat the app resumes after a restart takes back the model it held.
- **Row [5b-1645](../fragment-issues/row-5b-1645.md)** - the bridge's `info` says who holds the model in front
  (looked at, never claimed), and `revit_health` says *"the model in front is in use by another chat"* where
  it said *"(free)"*.
- **#1031** - `revit_health` names the model this chat is pinned to when it is not the one in front, and
  `revit_change` says so once, before its first write, for each pair of models (D-74 still aims the write at
  the pinned model).
- **#1043** - the Commands panel's answer carries the outcome line (in `main` since #1064; only the run is
  owed here).
- **Row [5b-1865](../fragment-issues/row-5b-1865.md)** - a second set named by category whose collector
  faults is refused, never read as an empty category.
- **Row [5b-1830](../fragment-issues/row-5b-1830.md)** - the run made again after Delete in Heron's delete
  box is bound from the selection the first run was bound from.
- **Row [5b-2100](../fragment-issues/row-5b-2100.md)** (added 2026-12-01) - and that second run binds from
  the three names the host always has, not from the set the first run's bind left, so the selection it put
  back is taken; what the first run was handed is emptied before it. OV6 could not pass without this.

**Setup.** Update the checkout to the branch of this change (or `main` once it is merged), run
`python tools/heron-ready.py`, and start Revit. One Revit with **two saved scratch models** open - *A* and
*B* - never a live project. Two chats opened after the update - **chat 1** and **chat 2**. Changes ON for
OV3, OV4, OV6 and OV7.

**Matched to the recorded proofs, 2026-12-03 (session R5, a cloud session with no Revit; issue #1123).** Each item below was read against its card as `main` (e6d56b1) holds it, and is struck only where a recorded run did the item's own case - positive and negative - or where the item says it is answered another way. Nothing was run on a model; no card, no proof and no signature was changed. None of these items has a card: they test the add-in and the server, and no run of any of them is written anywhere on `main`. OV1's box is ticked in issue #1123 with no result in this file. All stay owed.

| # | Run | Look for |
|---|---|---|
| **OV1** | *A resumed chat (#1033, D-188).* Chat 1 asks one question about *A*. Within a minute, quit the Claude app, open it again and RESUME chat 1 - the same conversation, not a new one. Ask it about *A* again at once | Answered, not refused. **The negative:** a NEW chat 2, asked about *A* in the same minute, is refused *"Model 'A' is in use by another chat"* - two chats are still two. If chat 1 is refused after the resume, the app gave the resumed chat a new session id, and that is the finding **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** The box is ticked in issue #1123, but no run is written here or anywhere else on `main` (a search for OV1 finds only D-188's pointer to this row). Not struck: write the Revit release, the model, the date and the negative's answer, then strike it - or untick the box. |
| ~~**OV2**~~ | *Health says who holds the model (5b-1645).* Chat 2 asks a question about *A* with *A* in front. Chat 1, which has not used this Revit yet, asks *"is Revit connected?"* | `revit_health` lists that Revit *"(the model in front is in use by another chat, ~3 min left)"*, not *"(free)"*. **The negative:** chat 2 says it is done (`revit_release`), and chat 1's health then says *"(free)"* **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. The fix (row 5b-1645) is on `main`; the add-in has to be built from `main`. **RUN 2026-12-03 on Revit 2020 (session 17256, add-in 0.4.0.0 built from `main` 0e055742), the sample model "Night Rig 1126" in front - HELD.** The holder was a command-line series (`HERON_CONVERSATION_ID=s1203-ovA`), which is a conversation of its own, reading that model. This chat's `revit_health` then said *"Revit 2020, session 17256 - (the model in front is in use by another chat, ~3 min left) - open model: Night Rig 1126"*. **Negative:** the series let go with `heron_bridge_client.py release --session 17256` under its own id; this chat's `revit_health` then said *"(free) - open model: Night Rig 1126"*. Two differences from the row as written: the holder was a command-line series and not a second chat window, and the asking chat had used this Revit earlier that day (it held nothing at the time). |
| **OV3** | *Health and the pin agree (#1031).* Chat 1 asks a question about *A*, so it is pinned to *A*. Bring *B* to the front. Ask chat 1 `revit_health`, then a small PROVEN change - duplicate a wall type, say | Health names *B* in front and says *"This chat works on A ... A change from this chat goes to A, not to the model in front"*. The change then runs in *A* - asked once by health, so not refused. In a NEW chat pinned to *A* with *B* in front and no health asked, the first change is refused *"... Nothing was sent to Revit"* naming both, and the same request again runs in *A*. **The negative:** with *A* in front, nothing is said and nothing refused **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. |
| **OV4** | *The Commands panel's outcome line (#1043).* Save the 2026-11-18 command - `DUPLICATE_TYPE` with the ambiguous bare name `Generic - 300mm` - and run it from Heron's Commands panel | Its answer shows `outcome: NOTHING CHANGED` (or `REFUSED`) on its second line, and no *"was KEPT"*. **The negative:** a saved command that does change something shows `outcome: KEPT` **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. |
| **OV5** | *A second set by category reads as before (5b-1865).* `CHECK_ROOM_MEP_COMPLETENESS` with rooms selected and `devices` = a category the model has, then one it has none of | The first answers as it did before this change; the second answers with an empty second set, not a refusal. The fault the change refuses cannot be made to happen on purpose - this row only shows the ordinary path did not move **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. `check-room-mep-completeness` is PROVEN at version 2 (2026-10-18, Revit 2020, *Project1*), but that proof is older than row 5b-1865's add-in change, so it does not show that the ordinary path did not move. |
| **OV6** | *The run made again after Delete (5b-1830).* OE7 and OE9's kept halves as [Group OE](group-oe.md) writes them - a `try-once` that raises Heron's delete box - pressing **Delete** | The second run binds and the Keep or Discard box comes up; no `needs_unbound`. **The negative:** **Don't delete** deletes nothing and keeps nothing **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. It could not pass until row 5b-2100's fix, merged on `main` 2026-12-01 (#1596): run OV6 and OV7 together, on an add-in built after that. |
| **OV7** | *The second run takes the selection again (5b-2100).* OV6, run with the element to delete **selected in Revit** and nothing else naming it - so the card's element need is filled from the selection on both runs - pressing **Delete**. Then once with the card's element need marked optional, if the library has such a deleting card | The Keep or Discard box comes up, and the reply's binding line says the elements came *"from the selection"* on the second run too; **no `needs_unbound`** and no *"not given - none (optional)"*. Kept, the element is gone; **Undo** puts it back. **The negative:** with nothing selected and no earlier run in the chat, the first run is refused `needs_unbound` before any delete box - the bind did not quietly find something. **Not covered here:** a kept run that carries write setup steps (`setup` in the request) shares the fix, but no chat tool is known to send one on a kept run - write down if one does **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record (added 2026-12-01 with the fix); run it with OV6. |

**After the runs:** write each result into this file - Revit release, model, date, what came back - and
strike an id at both ends (`~~**OV1**~~`) when it held. A failure stays, says what failed, and a wrong piece
of code becomes a row in the register.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit (session J18, issue [#1123](https://github.com/Ajmalpshaik/Heron-AI/issues/1123)). **Nothing here has been run.** No check in this group is a card's proof, so there is no `batch-prove` job file: every check is the chat and your eyes. Before any of them: `python tools/heron-ready.py` on `main`, restart Revit, open two SAVED scratch models *A* and *B* (never a job model), open two NEW chats. *Ask to Keep* ON for OV3, OV4, OV6, OV7. Write each result into the table above - release, model, date, what came back.

- **OV1 - resumed chat.** Chat 1, type: *"how many walls are in A?"*. Within a minute quit the Claude app, open it, RESUME chat 1 (from its history, not a new chat), type: *"and how many doors in A?"*. Then in a NEW chat 2, the same minute: *"how many walls are in A?"*. **Pass:** chat 1 replies to each question; chat 2 is refused *"Model 'A' is in use by another chat"*. **Fail:** chat 1 refused after the resume (write that down - the app gave it a new id), or a reply in chat 2.
- **OV3 - health and the pin.** Chat 1: *"how many walls are in A?"*. Click *B* to the front. Chat 1: *"is Revit connected?"*, then *"duplicate the wall type Generic - 200mm as OV3 Test"*. Then a NEW chat pinned to *A* the same way, *B* in front, no health asked: the same duplicate, twice. **Look at:** Type Selector in *A* and in *B*. **Pass:** health names *B* in front and says a change goes to *A*; the type appears in *A* only; in the new chat the first ask is refused *"... Nothing was sent to Revit"* naming both models, the second runs in *A*. **Negative:** *A* in front - nothing said, nothing refused. Undo each kept type with Ctrl+Z.
- **OV4 - Commands panel outcome line.** In Heron's Commands panel save a command `DUPLICATE_TYPE` with type name `Generic - 300mm` (ambiguous, bare) and run it from the panel. **Pass:** second line `outcome: NOTHING CHANGED` (or `REFUSED`), no *"was KEPT"*. **Negative:** a saved command that does change something (a wall type duplicated under a new name) shows `outcome: KEPT`; Ctrl+Z it.
- **OV5 - second set by category.** Select the rooms of one level. Chat: *"check these rooms have their electrical fixtures"* (a category the model has), then the same with *"...their sprinklers"* (a category it has none of - say which you chose). **Pass:** first answers as before; second answers with an empty second set, **not** a refusal. **Fail:** the second is refused.
- **OV6 and OV7 - run again after Delete (together).** On a scratch copy, select ONE plain duct and nothing else. Chat: *"delete this duct"*. Heron's Delete box comes: press **Delete**. **Look at:** the reply's binding line, then the Keep or Discard box. **Pass:** the second run binds *"from the selection"*, no `needs_unbound`, no *"not given - none (optional)"*; Keep - the duct is gone; Ctrl+Z puts it back. **Negative (OV6):** the same, press **Don't delete** - nothing deleted, nothing kept. **Negative (OV7):** a NEW chat, nothing selected: *"delete the selected duct"* - refused `needs_unbound` before any Delete box. OV6 as its row is written names [Group OE](group-oe.md)'s OE7 and OE9 kept halves: when the OE rig is open, run those as Group OE writes them too - the duct above is the same path on any scratch model.
