# Needs checking — Group EJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group EJ - Heron says it is still waiting for Revit: MCP progress notes during a long tool call (2026-10-17)

**Tracked as GitHub issue [#968](https://github.com/Ajmalpshaik/Heron-AI/issues/968) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Until 2026-10-17 a Heron tool waiting on Revit said nothing until Revit answered. A slow fragment, a family
build or a modeller answering a prompt in Revit can take minutes, and in that time the chat could not tell
a wait from a hang. [docs/04 §7.1](../04-heron-mcp.md#71-the-first-half-is-built--heron-says-it-is-still-waiting-2026-10-17)
has what was built.

**What changed.** `revit_change`, `revit_read`, `revit_building_loads`, `revit_sprinkler_hydraulics` and
`revit_sprinkler_layout` take the MCP SDK's `Context`, hidden from their arguments. While one of them waits
on Revit, the bridge client's join loop calls back every `WAIT_NOTE_S`
([`heron_bridge_client.py`](../../mcp/client/heron_bridge_client.py)), and the server sends an MCP progress
notification saying *"Waiting for Revit - N s so far. The modeller may be answering a prompt in Revit."* -
**only when the host sent a `progressToken`**. Nothing goes down the pipe: the add-in is unchanged and needs
no rebuild.

**What is tested and what is not run.** [`tests/test_mcp_stdio.py`](../../tests/test_mcp_stdio.py) runs the
real server over stdio against [`tests/support/slow_revit_server.py`](../../tests/support/slow_revit_server.py),
a stand-in Revit that takes the test's `SLOW_S` to answer: a host that sent a token gets a note every
`WAIT_NOTE_S`, with its token, rising progress and the words, and none after the answer; a host that sent
none gets nothing. Measured on Linux on 2026-10-17, SDK 2.2.0: a 90-second wait gave 8 notes, 10.0 s
apart, and the host with no token got none in 30 s. **It has never run in a real chat or against a real Revit**, and Claude
Code's docs do not say whether it sends a `progressToken` at all
([WHAT-TO-INSTALL §5a](../WHAT-TO-INSTALL.md#5a-when-a-revit-job-runs-long--claude-codes-own-limits)).

**A SCRATCH PROJECT, never a working model.** Any project with a few MEP Spaces, saved as *Heron Wait
Check.rvt*, in Revit 2020 first. Restart the Claude app first so it starts the new server.

| # | Run | Look for |
|---|---|---|
| **EJ1** | In a chat, a `revit_read` that takes longer than `WAIT_NOTE_S` - `revit_building_loads` on the scratch project, or a fragment's first run in a fresh Revit session, which compiles it | **The D-30 positive.** While it waits, Claude Code shows *"Waiting for Revit - N s so far ..."* on the tool line, N rising. Write down whether it showed at all: if nothing showed, Claude Code sent no `progressToken` and Heron rightly sent nothing - say so here, and that is the answer to WHAT-TO-INSTALL §5a's open question |
| **EJ2** | The same chat: `heron_lookup` on any sentence, and a `revit_levels` | **The D-30 negative.** No note - neither tool carries the callback, and both answer at once |
| **EJ3** | `revit_change` on a scratch-model change that shows a prompt in Revit, left unanswered for over a minute, then answered | Notes the whole time the prompt is open, then the change's own answer, and nothing after it. Undo the change |
| **EJ4** | EJ1 with the call running past two minutes | Claude Code moves it to a background task; `/tasks` shows the latest note; the answer still arrives |
| **EJ5** | EJ1 once on Revit 2024 and once on 2027 | The same. The notes are made outside Revit, so the release should not matter |

### The 2026-10-18 run

**On the owner's laptop, 2026-10-18.** Revit 2024.3 session 63712, and for the rows marked 2027 Revit 2027.3
session 22024, both on add-in `0.1.0+48230c8c` - `main`, Debug, deployed 08:45 local by this run with
`tools/deploy-addin.ps1` for 2024, 2026 and 2027. Revit 2020 session 55496 belonged to another chat and ran
`ab77d5fb`; **nothing here ran on Revit 2020.** Models, all scratch copies in `%TEMP%\heron-work\safety-1018\models`:
*Heron Safety 2024* (Autodesk's `rme_basic_sample_project.rvt`, via the move-rails chat's *Rails-X2*; 21,562
elements at open), *Heron Guard B 2024* (a copy of *Rails-S*, the Dynamo sample) and *Heron Safety 2027* (Revit
2027's `Snowdon Towers Sample HVAC.rvt`, links unresolved; 9,813 elements). Changes, Admin and Publish on except
where a row says. **The owner pressed every Keep, Discard, Esc, X and Undo himself;** nothing answered a box for
him. Undo lists were read with UI Automation, read-only. Throwaway probe fragments were made in `brain/fragments/`
for the session and deleted by name at the end - none is committed.

**Not run.** During ET4's keep (about 57 s with the box open, through `revit_change`) the owner was asked whether
the chat's tool line showed *"Waiting for Revit - N s so far"*; he had been watching Revit and the question did
not land. Nothing was recorded, so EJ1 to EJ5 stay **NOT RUN** - whether Claude Code sends a `progressToken` is
still open.

### Ready to run (2026-12-09)

*Written by session J4 (issue [#968](https://github.com/Ajmalpshaik/Heron-AI/issues/968)), a cloud session with no Revit - nothing was run and nothing here is a result. Each line is taken from its row above; the row wins where they differ. Write each result in the row's own place, never here.*

| Check | Type or run | Look at | PASS | FAIL |
|---|---|---|---|---|
| EJ1 | In a chat: *what are the building loads?* (`revit_building_loads` on the scratch project), or any fragment's first run in a fresh Revit session | the chat's tool line while it waits | *"Waiting for Revit - N s so far ..."*, N rising. If nothing shows, write that down - it answers WHAT-TO-INSTALL section 5a | - (no note is a recorded answer, not a fail) |
| EJ2 | Same chat: `heron_lookup` on any sentence, then *how many levels are there?* | the tool line | no note, both answer at once | a waiting note on either |
| EJ3 | Ask for a scratch-model change that shows a Revit prompt; leave it over a minute, then answer it; then Undo | the tool line, then the reply | notes while the prompt is open, then the change's answer, nothing after | notes after the answer, or no answer |
| EJ4 | EJ1 with the call running past two minutes | `/tasks` | moved to a background task, `/tasks` shows the latest note, the answer still arrives | the answer lost |
| EJ5 | EJ1 on Revit 2024 and on 2027 | the tool line | the same as EJ1 | a difference - write which release |
