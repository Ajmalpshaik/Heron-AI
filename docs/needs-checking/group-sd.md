# Needs checking — Group SD

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SD - the which-Revit list names the project, a closed Revit stops the chat, try-once runs on the chat's lease, and four routing answers - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1702](https://github.com/Ajmalpshaik/Heron-AI/issues/1702) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-225](../decisions/D-225.md) and [D-226](../decisions/D-226.md), the owner's answers on issues
[#927](https://github.com/Ajmalpshaik/Heron-AI/issues/927) and [#928](https://github.com/Ajmalpshaik/Heron-AI/issues/928)
(rows 5b-1132, 5b-1157, 5b-1483, 5b-1161 and the five *"put it back"* rows). Built in a cloud container with no Revit
(session B12): `SessionBinding.describe` and `resolve` in [`heron_session.py`](../../mcp/server/heron_session.py),
`share_chat_lease` in [`heron_bridge_client.py`](../../mcp/client/heron_bridge_client.py), and three cards' routing
words. Held by [`tests/test_session_binding.py`](../../tests/test_session_binding.py) and
[`tests/test_try_once.py`](../../tests/test_try_once.py) section 4b, each seen to fail on the code as it stood; the
routing measured main against the branch on `lexical` in the container. **Nothing here has run in Revit.**

**Where:** the owner's Windows PC, Heron from `main` once this merges (`python tools/heron-ready.py`), a **scratch
copy** of any project. SD1 and SD2 need two Revits; SD3 needs a DRAFT MODIFY card that has never been kept.

| ID | Do this | Pass looks like |
|---|---|---|
| **SD1** | Open two Revit 2024s with a different project in each, then a third with the SAME project as one of them. In a new chat, ask anything that needs Revit | The list names each Revit's release and project: *"1) Revit 2024 - Tower A (free)"*. Only the two lines that would read alike carry *", session NNNN"*. **FAIL:** a process number on a line that already differs, or no project named on a Revit with a model open |
| **SD2** | One Revit open, no choice made: ask Heron something (it is used, assumed). Open a second Revit, then close the first. Ask again | Heron stops: *"The Revit this chat was using has closed ... Which one now? ... Nothing has been sent to Revit."* and lists the one left. **FAIL:** the request runs on the remaining Revit without that question (the old slide, row 5b-1157) |
| **SD3** | In a chat that called a Heron tool in the last minute, run `python mcp/client/heron_bridge_client.py try-once <a DRAFT MODIFY card>` from that chat's own shell, with no HERON_CLIENT_ID set | It reaches Revit and the Keep or Discard box opens - no *"in use by another chat"*. Afterwards the chat's next Heron call works at once. **FAIL:** `session_in_use` from the chat's own lease (row 5b-1483). A `model_in_use` refusal is the model hold, kept as it was: press **Free this model** and say so here |
| **SD4** | In a chat, say each: *"select all ducts"*, *"put it back"* right after a Heron change, *"unhide them"* after a hide, *"reset the colours"* after an override | *select all ducts*: the ducts are selected in Revit, through `revit_select_by_category`, whole model. *put it back*: Revit's own Undo (`revit_undo_last`), no second change. *unhide them*: `SHOW_ELEMENTS`. *reset the colours*: `RESET_GRAPHIC_OVERRIDES`. **FAIL:** any of them reaching another write |
