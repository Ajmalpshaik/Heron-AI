# Needs checking — Group SK

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SK - CLOSE_TEST_MODEL: a test model Heron made in this chat closed without saving, only after Revit's own box - DRAFT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `close-test-model`
PROVEN, version 1. Where this page gives a card named here another status or version, that was true when it
was written. No check is struck by this: a card's proof is one recorded run, and each row asks its own.

**Why:** [D-230](../decisions/D-230.md), the owner's answer on issue [#1063](https://github.com/Ajmalpshaik/Heron-AI/issues/1063)
(2026-12-03): close-without-saving only for a test model Heron made in this chat, named by the modeller, never the window
in front, and asked first in Revit's own box like the Delete box ([D-142](../decisions/D-142.md)). Built in a cloud
container with no Revit (session B19): the new DRAFT card [`close-test-model`](../../brain/fragments/close-test-model/fragment.yaml)
(`CLOSE_TEST_MODEL`, ADMIN, `noGroupOpen`), the run guard's record of the files a job started and saved where nothing was
(`HeronMadeModels`), and the add-in's *"Close '<model>' without saving?"* box (`RevitFragmentClose.cs`). The add-in
compiles on 2020 to 2027 (`tools/check-compile.py`, 2026-12-03); the box's rule and words are run without Revit by
`tests/test_close_test_model.py` and `tests/Heron.CloseQuestion.TestHost`. **Nothing here has run in Revit.**

**Where:** Revit 2024 first, then Revit 2020; the add-in from `main` once this merges (`python tools/heron-ready.py`).
Admin switched on in Heron's Settings. Every model is a **scratch** one under `%TEMP%\heron-work\rw\`, made for this
test - never a working model. Do SK1 to SK6 **in one chat**, in order, without restarting Revit (the record is held in
memory only). Read each result off the reply's `close` block AND off Revit's open windows.
The proof plan is [`tools/jobs/close-test-model-sk-2026-12-03.yaml`](../../tools/jobs/close-test-model-sk-2026-12-03.yaml):
an Admin card is never run in a batch (D-106), so its dry run names the command that proves it by name -
`heron_bridge_client.py validate --allow-publish --write --set modelName=RW_Test --negative-set modelName=RW_Mine close-test-model`.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**SK1**~~ | `CREATE_FAMILY_DOCUMENT` - template *Metric Generic Model*, savePath `%TEMP%\heron-work\rw\RW_Test.rfa`. Add one extrusion to RW_Test by hand and do not save it. Bring another model to the front (any scratch project) | RW_Test is open in a window, with unsaved changes; the add-in log has *"Run guard recorded 'RW_Test' as a test model made in chat ..."* **Held 2026-12-05 evening, Revit 2024 - see the run below:** *S1205N CloseTest* made by `CREATE_FAMILY_DOCUMENT` and left with unsaved changes; the log line was not quoted, but SK2 closed it, which the card refuses for a model the run guard did not record. |
| ~~**SK2**~~ | *Positive.* `CLOSE_TEST_MODEL` modelName `RW_Test` (Heron aimed at the model in front). In the box, read it, then press **Close without saving** | The box is titled *"Close 'RW_Test' without saving?"*, quotes the chat's words, says it has UNSAVED CHANGES and that the file is not touched; Keep it open is the default. After the press: the `close` block `closed: true`, `answer: close`; RW_Test is gone from the open windows; reopened from disk, RW_Test has NO extrusion. **FAIL:** a close with no box, or the file changed on disk **Held 2026-12-05 evening, Revit 2024 - see the run below (SK2 PASS on *S1205N CloseTest*).** |
| **SK3** | *Negative - a model Heron did not make.* Open any scratch project from disk by hand (File > Open), draw one wall, do not save; bring another model to the front. `CLOSE_TEST_MODEL` modelName = that project's title | `closed: false`, `refused: not_made_here`, NO box shown; the project still open with its unsaved wall. **FAIL:** any box, or the project closed |
| **SK4** | *Negative - the window in front.* Make RW_Test2 the SK1 way, keep it IN FRONT, and send `CLOSE_TEST_MODEL` modelName `RW_Test2` aimed (`--in`) at another open model | `closed: false`, `refused: in_front`, NO box shown; RW_Test2 still open in front |
| **SK5** | *Negative - the box's cancel.* Bring another model to the front so RW_Test2 is behind; `CLOSE_TEST_MODEL` modelName `RW_Test2`; press **Keep it open**. Then again, pressing **Esc** | Each time `closed: false`, `answer: keep_open` then `box_closed`, `closeAsking` ending *NOTHING WAS CLOSED*; RW_Test2 still open with what it had. **FAIL:** anything closed |
| **SK6** | *Negative - another chat.* From a SECOND chat, `CLOSE_TEST_MODEL` modelName `RW_Test2` | `closed: false`, `refused: not_made_here`, its words saying it was made in ANOTHER chat; no box |
| **SK7** | *The deadline.* `CLOSE_TEST_MODEL` modelName `RW_Test2` and leave the box unanswered past *"At HH:MM this box closes by itself"* | The box closes by itself; `answer: timed_out`, nothing closed; or, if the chat stopped waiting first, `awaiting_close_answer` and nothing closed. Revit takes the next request. If the box does NOT close itself, record that (as NY2 was for the Delete box) |
| **SK8** | The same SK2 on **Revit 2020** | As SK2 |
| ~~**SK9**~~ | Write, once SK2 to SK6 pass: a proof for `close-test-model` version 1 with SK2 as its positive case and SK3 as its negative, signed by the owner, and promote it | `close-test-model` PROVEN at version 1 **Settled 2026-12-09 (audit, no run): PROVEN at version 1 on main**, proof 2026-12-05 on *S1205 Blank*, Revit 2024, session 9636 (`brain/fragments/close-test-model/fragment.yaml`, `proof:`), on SK2 and the SK4-type negative in the run below - not SK3. SK3 to SK8 stay owed. |

**Run 2026-12-05 evening, Revit 2024 (session 9636), the owner at Revit.** SK1 by the command line under one `HERON_CONVERSATION_ID` (the conversation that later closed it): *S1205N CloseTest* made from Metric Generic Model.rft by `CREATE_FAMILY_DOCUMENT`, a reference plane added; on bringing *S1205 Blank* to the front Revit SAVED the family left behind, unasked (file written at the switch - row 5b-1851, seen again), so a second plane was added to leave it with unsaved changes. **SK2 PASS:** the owner pressed **Close without saving**; *"CLOSED ... 'S1205N CloseTest' IS CLOSED, and its unsaved changes are gone"*; the file's time unchanged (the second plane never written). **SK4-type negative PASS:** modelName *S1205 Blank*, the model the request was aimed at - refused *"Heron never closes the model it works in"*, `closeAsked false`, no box. Signed by Ajmal PS on his standing word; `close-test-model` PROVEN. SK3, SK5 to SK7 not run.
