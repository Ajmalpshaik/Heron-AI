# Needs checking — Group H

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group H — the lease (needs TWO chats and one Revit)

**Tracked as GitHub issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Changes behaviour proven in Step 1, so it is the group most likely to surprise you.

**Do `A4` first.** The round-trip test already covers the refusal, the `ping`/`info` exemption, the
`inUse`/`mine` reporting and that the first chat is never cut off — all without Revit. What is left here
is only what genuinely needs real Revits and real chats: the picker column, expiry over real time, the
button releasing it, and two Revits not interfering.

| ID | Do this | Pass looks like |
|---|---|---|
| **H1** | One chat, one Revit. Ask anything | Works exactly as before. The lease is claimed silently — you should notice nothing |
| **H2** | Open a **second** Claude chat, connect to the **same** Revit, ask anything | **Refused**, saying the Revit is in use by another chat and roughly when it frees. It must NOT cut the first chat off. *(Mostly covered by `A4` — this confirms it end to end through a real chat)* |
| **H3** | Go back to the **first** chat, ask again | Still works. It never lost its hold |
| **H4** | In the second chat, run `revit_health` | Shows the Revit — `ping`/`info` are lease-exempt, so *looking* must never claim it. *(The exemption itself is covered by `A4`; this checks the tool uses it)* |
| **H5** | Two Revits open, one held by another chat. Ask for the picker | The rows read `(free)` and `(in use by another chat, ~N min left)`. **This is the column that did not exist before** |
| **H6** | Leave the first chat idle over 5 minutes, then ask from the second | Now granted — the lease lapsed. An abandoned chat must not hold a Revit forever |
| **H7** | First chat holding it, press the **Heron button** to disconnect, then ask from the second | Granted immediately. Pressing the button releases it rather than making anyone wait out the timer |
| **H8** | Two chats, **different** Revits (2020 and 2024) | No interference at all. The lease is per process |
| **H9** | `revit_health` from a chat holding **nothing**, with a free Revit open. Then ask from a *second* chat | The second chat is **granted**. A health check must NOT have claimed the free Revit — that bug existed for one commit: it called `count_elements` on every session, which is not lease-exempt |
| **H10** | First chat mid-request, second chat connects and is refused. Watch the FIRST chat | It loses that one reply and recovers on the next. Known limitation, [docs/25](../25-multi-session-and-binding.md): the pipe is displaced at connect, before the lease can speak. If a **write** was in flight it must report the outcome as *unknown*, never as failed |
| **H11** | **A job waiting for the modeller keeps its chat's lease past `bridge.leaseMinutes`** ([row 5b-1745](../fragment-issues/row-5b-1745.md); the add-in rebuilt and redeployed from 2026-11-16). One Revit on a scratch project arranged as [NH0](group-nh.md), *Level 1* in front, `bridge.leaseMinutes` at its default 5, two terminals in the Heron folder. **A:** `set HERON_CLIENT_ID=h11-a`, then `python mcp/client/heron_bridge_client.py fragment pick-on-screen` - and leave Revit's prompt unanswered. **B,** at about 5 minutes 30 seconds, timed from A's start: `set HERON_CLIENT_ID=h11-b`, then `python mcp/client/heron_bridge_client.py list`, then `python mcp/client/heron_bridge_client.py count`. Then, before six minutes have passed, click one end of the line in Revit; once A has printed its point, B's `count` again | B's `list` reads `(in use by another chat, ~5 min left)`, and B's first `count` is **refused at once**, nothing sent - *This Revit is in use by another chat ... That chat's job is waiting for an answer in Revit - a box to answer, or a click ...*. A gets its point as in NH1 and hands the Revit back as it always has; B's second `count` then runs. **Before this change** B's first `count` took the lapsed lease and came back about 10 s later as `revit_busy`, and from then the Revit was B's: a request from A was refused `session_in_use` until B's lease lapsed. **A FAIL** is that old answer: check the add-in deployed is this one. The same holds for a Keep or Discard box or the delete box left open: all three waits go through `RevitDispatcher.AwaitingModeller` |

### Ready to run (2026-12-09)

*Written by session J4 (a cloud session, no Revit) for issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899). Nothing here was run. Every check above is still owed; this block only says what to type and what to look at. Write each result in its row above, as the register says.*

**Setup for H1-H10:** one Revit with a scratch copy open, Heron connected; two Claude chats opened in the Heron folder. H5 and H8 need a second Revit (H8: 2020 and 2024). Do [A4](group-a.md) first, as the group says.

| # | Type or do | Look at | PASS / FAIL |
|---|---|---|---|
| H1 | Chat 1: *"how many levels are in this model"* | Chat 1's reply | PASS: answered, nothing new seen. FAIL: any lease or "in use" wording |
| H2 | Chat 2, same Revit: *"how many levels are in this model"* | Chat 2's reply; then chat 1 | PASS: chat 2 refused, saying another chat is using it and roughly when it frees; chat 1 not cut off. FAIL: chat 2 gets an answer, or chat 1 broken |
| H3 | Chat 1 again: the same sentence | Chat 1's reply | PASS: answered. FAIL: refused |
| H4 | Chat 2: *"is Revit connected?"* (`revit_health`) | Chat 2's reply | PASS: the Revit is listed. FAIL: refused, or it claimed the Revit (chat 1 then refused) |
| H5 | Two Revits, one held by chat 1. Chat 2: *"which Revit is open?"* to get the picker | The picker rows | PASS: `(free)` and `(in use by another chat, ~N min left)`. FAIL: no in-use column |
| H6 | Leave chat 1 idle more than 5 minutes; then chat 2 asks the H1 sentence | Chat 2's reply | PASS: answered. FAIL: still refused |
| H7 | Chat 1 holding it; press the **Heron** button in Revit to disconnect; then chat 2 asks | Chat 2's reply | PASS: answered at once, no 5-minute wait. FAIL: refused until the timer |
| H8 | Chat 1 on Revit 2020, chat 2 on Revit 2024, both ask the H1 sentence | Both replies | PASS: both get an answer. FAIL: either refused |
| H9 | Chat 1 holding nothing, a free Revit open: chat 1 asks *"is Revit connected?"*; then chat 2 asks the H1 sentence | Chat 2's reply | PASS: chat 2 gets an answer. FAIL: refused - the health check claimed the Revit |
| H10 | Chat 1 mid-request (a long read); chat 2 connects and is refused; watch chat 1 | Chat 1's reply and its next one | PASS: at most that one reply lost, the next works; a write in flight reported as *unknown*, never *failed*. FAIL: chat 1 stays broken, or a write said failed |
| H11 | As the row: two terminals, `set HERON_CLIENT_ID=h11-a` then `python mcp/client/heron_bridge_client.py fragment pick-on-screen` (leave Revit's prompt); at about 5 min 30 s, `set HERON_CLIENT_ID=h11-b`, then `python mcp/client/heron_bridge_client.py list` and `python mcp/client/heron_bridge_client.py count`; click the line end before 6 min; B's `count` again | B's `list` and both `count`s | PASS: `(in use by another chat, ~5 min left)`, first `count` refused at once naming the job waiting in Revit; second `count` runs. FAIL: first `count` comes back `revit_busy` after about 10 s. OWNER: the NH0 scratch project, *Level 1* in front |
