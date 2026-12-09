# Needs checking — Group OW

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group OW - what the add-in fixes of 2026-11-20 left behind, issue #1102: the bridge keeps listening when every pipe is in use, two models of one title are told apart, and the chat reads the run id, the rollback and the count the add-in now sends - BUILT, NOT RUN IN REVIT (2026-11-20)

**Tracked as GitHub issue [#1136](https://github.com/Ajmalpshaik/Heron-AI/issues/1136) since 2026-11-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** issue [#1102](https://github.com/Ajmalpshaik/Heron-AI/issues/1102) holds what the change for
issues #932 to #934 and #1057 left: the bridge's listener gave up after a minute with every pipe instance
in use and still said it was running ([row 5b-1900](../fragment-issues/row-5b-1900.md)); the binder took
the selection from a model of the same title ([row 5b-1902](../fragment-issues/row-5b-1902.md)), and the
answer called such a model *in front* ([row 5b-1927](../fragment-issues/row-5b-1927.md)); and the server
did not read the run id, the rollback or the count the add-in now sends
([row 5b-1901](../fragment-issues/row-5b-1901.md)). Fixed in a cloud container with no Revit. The C# compiles
for every release (`tools/check-compile.py`, the .NET 10 SDK); the server half runs here against stand-in
replies; **none of it has met a Revit**. The add-in must be rebuilt and Revit restarted before OW1 to OW3
(`python tools/heron-ready.py`); OW4 to OW6 need only the server, but a real add-in's replies.

| Change | Files | Row | Checks |
|---|---|---|---|
| The listener never gives up while the bridge runs | `BridgeServer.cs` | [5b-1900](../fragment-issues/row-5b-1900.md) | OW1 |
| The selection is bound only from the target model itself | `RevitFragment.cs` (`BindNeeds`) | [5b-1902](../fragment-issues/row-5b-1902.md) | OW2 |
| *In front* means the target model itself | `RevitFragment.cs` (`Report`) | [5b-1927](../fragment-issues/row-5b-1927.md) | OW3 |
| A wait's run id is said; a rollback that did not hold is OUTCOME UNKNOWN, one that held says so; a stopped read says its count | `heron_failure.py`, `heron_server_core.py`, `heron_mcp_server.py` | [5b-1901](../fragment-issues/row-5b-1901.md) | OW4, OW5, OW6 |

**Proved off Revit, 2026-11-20:** `tests/test_bridge_listener.py` and `tests/test_document_identity.py`
(the C# read as text) and `tests/test_failure_analysis.py`'s section *what the add-in says beside its code*
(the server against stand-in replies) - each new check seen to FAIL on the code as it stood. **Read as text,
not run:** every line that calls the Revit API or a named pipe.

**The models: scratch copies, never a working model.** For OW2 and OW3 the two copies of one project
saved under one file name that Group OS's OS9 uses, `%TEMP%\heron-work\or\a\Twin.rvt` and
`%TEMP%\heron-work\or\b\Twin.rvt`; for OW4 to OW6 any scratch model, as Group OS's OS4 to OS6 say. Read
the document name on every reply.

**Matched to the recorded proofs, 2026-12-03 (session R5, a cloud session with no Revit; issue #1136).** Each item below was read against its card as `main` (e6d56b1) holds it, and is struck only where a recorded run did the item's own case - positive and negative - or where the item says it is answered another way. Nothing was run on a model; no card, no proof and no signature was changed. None of these items has a card, and no run of any of them is on record. All stay owed.

| ID | Do this | Pass looks like |
|---|---|---|
| **OW1** | *Every pipe instance in use, then one comes free* - row 5b-1095's burst again on Windows: `tests/Heron.Bridge.TestHost` built for 2024 and driven by twenty threads at once, then hold sixteen connections open over a minute and open a seventeenth; close one | The add-in (or host) log says *"Every pipe instance is in use; trying again until one is"*, then once a minute *"Still no free pipe instance after N minute(s); still trying"* - never *"Bridge stopped listening"* - and the seventeenth connects within about a second of one closing; a ping then answers. **Negative:** the same with the bridge toggled off part way - it stops, and no later line says it is still trying. Write down whether run a's 60 s hang of row 5b-1095 came back **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. Needs Windows: `tests/Heron.Bridge.TestHost` built for 2024. |
| **OW2** | *A selection in a model of the same title, positive* - open `or\a\Twin.rvt` and `or\b\Twin.rvt` in one Revit (OS9 writes down whether Revit allows it); pin the chat to `a` (*use this model* with `a` in front), select two walls in `b`, bring `b` to the front, then `revit_read` a card that takes the selection - the chat aims it at `a` | Aimed at `a` while `b`, of the same title, is in front with its own selection: the selection is not bound - the binding note does not say `elements from the selection`, and the reply asks for the elements. **Negative:** the two walls selected in `a`, with `a` in front - bound from the selection, two walls **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. OS9, which writes down whether Revit allows two models of one title, is also unrun. |
| **OW3** | *In front, by identity* - with OW2's two models, a `revit_read` aimed at `a` while `b` is in front | The answer's `inFront` is **false**, and it says the model read is not the one on screen. **Negative:** aimed at the model in front - `inFront` true **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record (row 5b-1927's fix is on `main`, not run). |
| **OW4** | *A wait's run id, said* - Group OS's OS4: *Ask to Keep* ON, a small `revit_change` on a scratch model, the box left open past `revit.askTimeoutSeconds` | The chat's reply says *"Its run is wf-...: once Revit has finished it, heron_run_record run=wf-... says how it ended"*; press Keep, then `heron_run_record` with that id reads the run, KEPT. **Negative:** the same call answered at once - no such sentence **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record - Group OS's OS4, which this repeats, is still unstruck too. |
| **OW5** | *A rollback's word* - Group OS's OS6's write refusal (a MODIFY card that throws inside its run, asked to keep) | `outcome: ROLLED BACK - Heron did not keep it, and Revit's Heron said the rollback held - the model is as it was; ...`, and the model re-read is as it was. **Negative:** none can be forced safely on a real model - write down that no rollback that did not hold was met; the not-held path is proved off Revit only **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record - Group OS's OS6 is still unstruck too. |
| **OW6** | *A stopped read's count* - Group OS's OS6's read that throws, through `revit_read` | `outcome: NOT ANSWERED`, and the reply says *"Nothing in the model was changed: Heron counted N element(s) before this read and the same after it."* with N the model's count. **Negative:** a read refused before it runs (a card left without a value it needs) - no such sentence **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record - Group OS's OS6 is still unstruck too. |

### Ready to run (2026-12-09)

Written by session J19 in a cloud container with **no Revit - nothing below has run**; nothing is ticked or struck by it. No card is involved, so **no job file can settle these** - each is a look on the owner's PC. First `python tools/heron-ready.py` (the add-in rebuilt, Revit restarted). Scratch copies only: `%TEMP%\heron-work\or\a\Twin.rvt` and `...\or\b\Twin.rvt` for OW2 and OW3, any scratch model for OW4 to OW6.

| Check | Type or do | Look at | Pass / Fail |
|---|---|---|---|
| OW1 | No Revit. In a terminal in the Heron folder: `dotnet build tests/Heron.Bridge.TestHost -p:RevitVersion=2024`, then run the host (`dotnet run --project tests/Heron.Bridge.TestHost -- 2024 600`). Ask the chat to write a throwaway driver in `%TEMP%\heron-work\j19` (never in the Heron folder) that uses `connect()` and `call(..., "ping")` from `tests/test_bridge_roundtrip.py`: twenty threads at once, then sixteen connections held open over a minute, a seventeenth opened, one closed. Then the same with the bridge stopped part way | the host's console | Pass: *"Every pipe instance is in use; trying again until one is"*, then once a minute *"Still no free pipe instance after N minute(s); still trying"*, never *"Bridge stopped listening"*; the seventeenth connects within about a second of one closing, a ping answers. Negative: after the stop, no line says it is still trying. Write down whether the 60 s hang of row 5b-1095 came back. Fail: *"Bridge stopped listening"* while running |
| OW2 | Open both Twin.rvt in one Revit 2024 (write down if Revit allows it - OS9). With `a` in front: *"Use this model."* Select two walls in `b`, bring `b` to the front, then: *"Read the Mark of the selected walls."* | the binding note in the reply | Pass: the selection is NOT bound - no *"elements from the selection"*, the reply asks for the elements. Negative: select two walls in `a`, `a` in front, ask again - bound, two walls. Fail: `b`'s walls read as `a`'s |
| OW3 | Same two models, chat pinned to `a`, `b` in front: *"How many walls are in this model?"* | `inFront` and the wording | Pass: `inFront` false, says the model read is not the one on screen. Negative: `a` in front - `inFront` true |
| OW4 | Heron Settings: *Ask to Keep* ON. *"Add the comment OW4 to one wall."* Leave the Keep box open past `revit.askTimeoutSeconds` (300 s unless heron.config says otherwise), then press Keep. Then: *"What happened to run wf-...?"* (the id from the reply) | the first reply; `heron_run_record` | Pass: *"Its run is wf-...: once Revit has finished it, heron_run_record run=wf-... says how it ended"*, the record reads KEPT. Negative: the same answered at once - no such sentence. Turn Ask to Keep OFF after |
| OW5 | OS6's write refusal: ask the chat to pick a MODIFY card and a value its C# throws on (from the card's own refusal list), run with keep asked | the `outcome:` line; re-read the model | Pass: `outcome: ROLLED BACK - Heron did not keep it, and Revit's Heron said the rollback held - the model is as it was; ...`, model as it was. Negative: write down *"no rollback that did not hold was met"* - proved off Revit only |
| OW6 | OS6's read that throws, through `revit_read` (the chat picks one); then a read refused before it runs (a card missing a value it needs) | the `outcome:` line | Pass: `outcome: NOT ANSWERED` and *"Nothing in the model was changed: Heron counted N element(s) before this read and the same after it."* with N the model's count. Negative: no such sentence |
