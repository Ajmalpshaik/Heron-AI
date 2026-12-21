# Needs checking — Group NU

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NU - Heron undoes its own last change: `revit_undo_last` (2026-11-12)

**Tracked as GitHub issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Tracked as GitHub issue [#2081](https://github.com/Ajmalpshaik/Heron-AI/issues/2081) since 2026-12-20: check NU42 - tick it there.

Tracked as GitHub issue [#2081](https://github.com/Ajmalpshaik/Heron-AI/issues/2081) since 2026-12-20: check NU41 - tick it there.

**Also tracked as GitHub issue [#1057](https://github.com/Ajmalpshaik/Heron-AI/issues/1057) since 2026-11-19**, its item *Undo names*: whether `HeronUndoGuard` compares against the right name, since Revit's `DocumentChanged` reports the inner transaction's name at commit and not the group's name after Assimilate. Part of it may only be settled by this group's run; its result is written here.

[D-157](../decisions/D-157.md) lets a chat post Revit's own Undo for Heron's last kept change, only while it
is still the top of the undo list. **It compiles for 2020 to 2027, every Revit member it calls exists in
every release (`tools/check-api-surface.py`), and the guard runs without Revit** (`tests/test_undo_last.py`,
whose checks were seen to fail on the code before the change). **None of it has run in Revit.**

**Repaired the day it was written, after a review, and still not run.** The first build could send Undo for
work that was not Heron's: a kept job that left no undo entry was recorded as *on top*
([row 5b-1603](../fragment-issues/row-5b-1603.md)), and the model was checked by the Project Information
id alone, which every project from one template shares
([row 5b-1604](../fragment-issues/row-5b-1604.md)). Rows
[5b-1605](../fragment-issues/row-5b-1605.md) to [5b-1610](../fragment-issues/row-5b-1610.md) are the
rest. **Revit has no API that reads its undo list**, so everything the guard says is what Heron *saw* -
its own change land, and nothing reported in that model since - and NU9 on are what only Revit can
settle about that. **The add-in's log now carries one line for every thing the guard hears** - *"Undo
guard: undo ['Heron: ...'] in 'Tower': onTop -> undone (depth 0)"* - with the transaction names Revit
gave: read it after each row (*Heron > AI Bridge > Status* names the log folder). **A second review the
same day closed two more holes** - an Undo sent and never seen to run was forgotten by the next keep, and
a Revit still running the first build could be asked to post by its old rule - and NU28 to NU33 are what
only Revit can settle about those. **Only the chat that made a change may undo it** since 2026-11-16
([Q-88](../open-questions/tier-2.md), decided 2026-11-15 on the owner's delegation): the guard records
which chat kept each change - the conversation D-141 keys the model hold on - and refuses every other chat,
with nothing sent, in the request that would post; the operation is `undo_own`. NU34 to NU40 are the run
with two chats, and the two kinds of older Heron. Built and compiled, never run.

**The model:** a saved scratch project copied for the purpose - never the owner's own work. Changes ON,
except where a row says otherwise.

| ID | Do this | Pass looks like |
|---|---|---|
| **NU1** | Keep one PROVEN change - rename a view - then ask the chat to undo it | The reply says Undo was SENT for it. The view has its old name, and Revit's undo list no longer shows `Heron: <name>` on top; Redo shows it |
| **NU2** | *The negative:* keep a change, then move a wall yourself, then ask the chat to undo | **Refused**, naming what was done after it. Nothing undone: the wall is where you put it, Heron's change still stands |
| **NU3** | After NU1, ask the chat to undo again | Refused - already undone. Nothing more undone |
| **NU4** | Keep a change, press Ctrl+Z yourself, then ask the chat to undo | Refused - already undone. **This is the row that shows whether Revit raises one undo event for an assimilated group or several** - look at the log for the guard's lines |
| **NU5** | Keep a change, then ask for a DRY RUN of another (D-155), then ask to undo | Undo is sent for the KEPT change - the dry run, rolled back, covered nothing |
| **NU6** | Keep a change, then isolate something temporarily through Heron, then ask to undo | Refused - the isolate committed after it. If Revit's list shows no isolate entry, the guard is stricter than it needs to be, which is safe; note it |
| **NU7** | Keep a change in model A, switch to model B on screen, ask to undo | Refused - not the model on screen. Nothing undone in either |
| **NU8** | Workshared model: keep a change, Sync with Central, ask to undo | Refused - synchronized, Revit cleared its list |
| **NU9** | **A keep that leaves no undo entry.** Move a wall yourself. Then ask the chat to open a view through `revit_change` (`OPEN_VIEW`, a capability that runs with no transaction). Look at Revit's Undo arrow: is there a `Heron: open-view` entry? Then ask the chat to undo | **Refused**: *"Heron's last job here, 'open-view' at ..., changed nothing in this model that Revit counted"*. The wall is where you put it. The kept reply itself ended *"Nothing to take back"*. **Write down whether Revit's list showed an entry for the job** - if it did, the refusal is stricter than it needs to be, which is safe |
| **NU10** | *Its pair:* keep a rename, then ask for `OPEN_VIEW` through `revit_change`, then ask to undo | Refused the same way - the open-view is Heron's last job. The rename stands, and Ctrl+Z takes it back |
| **NU11** | **Two projects from one template.** Start Project1 and Project2 from the same template and save both. In a chat working on Project1, keep a rename. Bring Project2 to the front, move a wall in it yourself, and ask the chat to undo | **Refused, nothing sent**: *"This chat works on "Project1", and the model on screen in Revit now is "Project2""*. The wall in Project2 is where you put it; the rename in Project1 stands. *The negative:* bring Project1 back to the front and ask again - Undo is sent |
| **NU12** | *The same with an unsaved pair:* two new projects from one template, neither saved (both pinned by title) | Refused with Project2 in front. If Revit gave both the same title, refused whichever is in front - *"two open models share its name"* |
| **NU13** | **A family in front.** In a chat working on a project, keep a change. Open a family for editing (it comes to the front), ask to undo | Refused, nothing sent, naming the family as the model on screen. *The negative:* close the family without saving, so the project is on screen again, and ask - Undo is sent for the project's change |
| **NU14** | **Undo x3, redo x1.** Keep a rename (X1). Move a wall. Keep the SAME rename capability again (X2 - one name, two keeps). Press Ctrl+Z three times, then Ctrl+Y once. Ask the chat to undo | **Refused** - the top is X1, the older keep. Press Ctrl+Y twice more and ask again: Undo is sent, for X2, and the reply gives X2's time. The log shows the depth counting down |
| **NU15** | **Ctrl+Y, then ask again.** After NU1, press Ctrl+Y (Redo), then ask the chat to undo | Undo is sent again - Heron's change came back and nothing else happened. *The negative:* after NU1 move a wall, then press Ctrl+Y (Revit has nothing to redo), then ask - refused |
| **NU16** | **Your own temporary hide/isolate.** Keep a change. Use Revit's own Temporary Hide/Isolate (the sunglasses) on something, then ask to undo | **Not known which.** If Revit reports the isolate as a change, refused, naming it. If it does not, Undo is sent - then look at what it took: Heron's change, or your isolate. **If it took the isolate, that is a defect: record it, and the guard must count it** |
| **NU17** | **Reload Latest** (Revit 2021 or later, workshared): keep a change, Collaborate > Reload Latest, ask to undo | Refused - *"was followed by Reload Latest ... Revit clears its undo list then"*. **On Revit 2020** the event does not exist and the log says so at startup: do the same and write down what the chat answers - if Undo is sent, look at what Revit did with it |
| **NU18** | **First save.** New project, never saved. Keep a change. Save it (its name changes). Look at Revit's Undo arrow - is `Heron: ...` still there? Ask to undo | Refused - *"the model was saved under a new name since"*. **Write down whether Revit's list still held the entry**: if it did, the refusal is stricter than it needs to be, and a later decision can relax it |
| **NU19** | **Save As**, a saved project under a new name: the same | The same answer, and the same thing to write down. *The negative:* an ordinary Save (Ctrl+S, same name) after a keep, then ask - Undo is sent; check Revit's list still had the entry, and if Save cleared it, record that as a defect |
| **NU20** | **Undo while Revit cannot run it.** Keep a change. Start sketching a floor (do not finish), then ask to undo | Refused - Revit will not take the command now - **or** Revit never takes the request at all (*"Revit is busy"*). Either way nothing is undone. If the reply says Undo was SENT, finish the sketch and look: **what did Undo take?** Record it. *The negative:* cancel the sketch and ask again - Undo is sent, and takes Heron's change |
| **NU21** | **`PostCommand(Undo)` on Revit 2020** - NU1 and NU2, on Revit 2020 | As NU1 and NU2 - NU2 is its negative: with your own wall move after Heron's change, refused on 2020 as elsewhere. This is the oldest release, and nothing has posted Undo from an external event there |
| **NU22** | **Changes OFF.** Keep a change with Changes on, turn Changes off in Heron's Settings, ask to undo | Refused - Changes is off. Nothing undone. Then ask the chat to *check* whether it could undo (NU25): it answers, with Changes still off. *The negative:* turn Changes on again and ask to undo - Undo is sent |
| **NU23** | **Revit in the middle of a command.** Keep a change. Start Revit's Move on a wall and leave it waiting for a click, then ask to undo | *"Revit is busy"* - nothing sent - or refused. Never an Undo that lands inside your Move. *The negative:* press Esc to leave Move and ask again - Undo is sent |
| **NU24** | **Another job straight behind the undo.** Ask the chat to undo and, in the same message, to rename another view | The undo is SENT; the rename either runs AFTER Revit has undone - the log shows `undo [...]` before the rename's commit - or is held back once (*"... has not seen Revit run it yet, so nothing was run ..."*) and works when asked again. **Never:** the rename undone and the first change still standing |
| **NU25** | **`check_only`.** Keep a change and ask the chat *"could you undo that?"* (`revit_undo_last` with `check_only`). Then move a wall and ask again | First: *"Yes - Undo would be sent now, for ..."* and **nothing is undone** - Revit's Undo arrow still shows `Heron: ...` on top. Then: *"No - Undo would not be sent now"* with the reason. Both work with Changes off |
| **NU26** | **The kept reply's last line.** Keep a rename; keep an `OPEN_VIEW` | The rename's reply ends *"To take this back: revit_undo_last sends Revit's own Undo for it ..."*; the open-view's ends *"Nothing to take back ..."*. *The negative:* a dry run of the rename (`dry_run`) and a change you Discard in Revit's box end on neither line - nothing was kept |
| **NU27** | **A job that syncs or saves, then undo.** With Publish on, keep a job that synchronizes with central (or saves) through Heron, then ask to undo | A SYNC: refused - the sync cleared the list. A SAVE that Revit counted no element change in (row 5b-2310, NU41): no longer refused - it is skipped, and Undo is still sent for the change before it. **Not handled apart in the code:** if the job also changed elements and Undo is SENT, write down what Revit undid - a sync is not taken back by Undo, and the reply must not read as if it were. *The negative:* keep an ordinary rename straight after that job and ask to undo - Undo is sent for the rename |
| **NU28** | **An Undo sent and not seen to run, then a keep** (the outstanding mark). This needs an Undo Revit accepts and does not run - try NU20's sketch if it is SENT there, or any state where the reply says SENT and the model does not change. Wait more than half a minute, keep another change, read its last line, then ask to undo | The kept reply ends *"Heron cannot take this back itself: revit_undo_last would refuse - an Undo Heron sent earlier has not been seen to run; it may still run and take this change ..."*, and the undo is refused. **Then leave the state that held the Undo back and watch:** does the first Undo run late, and what does it take? Write it down - that is the case the mark exists for. *The negative:* NU1 followed at once by another keep - its reply ends *"To take this back ..."*, because Revit reported the undo |
| **NU29** | **A Revit running the FIRST build of the add-in, with today's chat.** Install the add-in as merged in pull request 861 in one Revit and leave the chat's Heron as it is now. Keep a change, then ask to undo | *"The Heron add-in in Revit ..., session ... is older than this chat's Heron and cannot safely send Undo for Heron's last change. Nothing was sent to Revit ..."*, and nothing is undone - Revit's Undo arrow still shows `Heron: ...` on top. *The negative:* update that Revit's add-in and ask again - Undo is sent |
| **NU30** | **A keep in a family document.** Open a family, pin the chat to it (*use this model*), keep a change in it - a parameter added - then ask to undo | Undo is sent, and the family's change is taken back. A family has no Project Information, so the chat is pinned by path or title alone: **write down what the reply names**. *The negative:* with the family pinned, bring a project to the front and ask - refused, nothing sent |
| **NU31** | **An edit-mode fragment's keep** - one that opens its own transactions inside Heron's group, a stair (`CREATE_STAIRS`). Keep it, press Ctrl+Z yourself, and read the log's `Undo guard: undo [...]` line | **Which names does the undo event carry** - `Heron: <name>`, or the fragment's own transaction names? If Heron's, the chat's undo afterwards is refused as *already undone*; if not, as *Heron cannot tell ...* naming what Revit reported. Both refuse; the names decide whether the guard needs to know them. *The negative:* keep it and ask the chat to undo with nothing in between - Undo is sent |
| **NU32** | **Two keeps under one name, undone and redone.** Keep the same rename capability twice with nothing in between. Ctrl+Z twice, Ctrl+Y once, ask to undo; Ctrl+Y again, ask again. Read the log: how many `undo` and `redo` lines for each press? | Refused both times - *"two of Heron's changes in this model carry the name ..."* - whatever the counts. **The counts are the finding:** one event for each press, or more. *The negative:* NU15, with ONE keep: Ctrl+Z, Ctrl+Y, ask - Undo is sent |
| **NU33** | **Is a raise from inside Heron's own handler accepted?** Send three requests close together - undo, then two more changes (NU24 with one more). Read the log for *"job(s) were queued behind an Undo. Asked Revit to call again for them: ..."* | The line ends `Accepted` or `Pending`, and the queued jobs run or are held once and say so. If it ends `Denied` or `TimedOut`, they stayed queued: the chat's later request ran them, or it was told *"Revit is busy"* - **never** a job that ran and was not answered. *The negative:* a single undo with nothing queued writes no such line |
| **NU34** | **Two chats, one model: the other chat's change is refused** ([Q-88](../open-questions/tier-2.md)). Open two chats on one Revit. In chat A keep a rename in the scratch model. Free the model from chat A - `revit_release`, *Free this model* on the Heron ribbon, or three quiet minutes - then in chat B say *use this model* and ask it to undo | **Refused, nothing sent:** *"Heron's last change in "<model>", '<job>' at <time>, was made in another chat, not this one, and only the chat that made a change sends Undo for it. Nothing was sent to Revit and nothing was undone. Ctrl+Z in Revit still undoes it - or ask in the chat that made it."* The rename stands, and Revit's Undo arrow still shows `Heron: <job>` on top. The add-in log's keep line ends `chat ` and chat A's first eight characters. *The negative:* NU35 |
| **NU35** | **Its pair: chat A undoes its own.** After NU34, free the model from chat B and ask chat A to undo | Undo is SENT for chat A's rename, and the rename is taken back - Revit's Undo arrow no longer shows `Heron: <job>` on top, and Ctrl+Y puts it back |
| **NU36** | **Ctrl+Z still works after the refusal.** Repeat NU34 up to chat B's refusal, then press Ctrl+Z in Revit yourself | Revit undoes the rename: Heron refuses only what a chat sends, never Revit's own Undo. Then ask chat A to undo - refused, *already undone* |
| **NU37** | **The other chat keeps after this one.** Chat A keeps a rename; free the model; chat B keeps a second rename; free it; ask chat A to undo, then chat B | Chat A is **refused**, naming chat B's job and time - Heron's last change there is chat B's; nothing undone. Chat B: Undo SENT for its own rename. Chat A's rename stands, and Ctrl+Z takes it back |
| **NU38** | **A check from the other chat.** After NU34's keep, ask chat B *"could you undo that?"* (`check_only`), then ask chat A the same | Chat B: *"No - Undo would not be sent now. Heron's last change ... was made in another chat ..."*, nothing sent. Chat A: *"Yes - Undo would be sent now, for ..."*, nothing sent |
| **NU39** | **A chat opened BEFORE this change, with the updated add-in.** Leave a chat open from before the update - it keeps the Heron it started with. Deploy the updated add-in and restart Revit. In that old chat keep a change, then ask it to undo, and to check | **Refused both times, nothing sent - its own change too:** *"This chat runs an older Heron than the add-in in this Revit, and it does not say which chat made the change it asks to undo ... Ctrl+Z in Revit still undoes the last change, whoever made it."* With Changes off the same sentence, not *Changes are off*. Revit's Undo arrow unchanged. *The negative:* a new chat keeps and undoes its own - NU35 |
| **NU40** | **An updated chat with an add-in built before this change** - NU29's shape, one step on. Leave one Revit on the add-in as it was before Q-88 was built (it knows `undo_guarded`), use an updated chat, keep a change and ask to undo, and to check | *"The Heron add-in in Revit ..., session ... is older than this chat's Heron and cannot safely send Undo for Heron's last change. Nothing was sent to Revit ..."*, and the check *"... cannot check this"*. Nothing undone: Revit's Undo arrow still shows `Heron: ...` on top. *The negative:* update that add-in and ask again - Undo is sent |

### Ready to run (2026-12-09)

*Written by session J4 for issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) - a cloud session, no Revit, nothing run, nothing struck.* Taken from the rows above; the row decides. A saved scratch project copy, Changes ON unless a row says. After EVERY row read the add-in log's `Undo guard: undo [...]` lines (*Heron > AI Bridge > Status* names the log folder) and Revit's Undo and Redo arrows. "Keep a rename" means: *"rename view <name> to <name> X"*, kept. "Ask to undo" means: *"undo your last change"*; "check" means *"could you undo that?"*. No card is proved here, so no job file.

**One chat, one model - the guard (NU1 to NU10, NU14 to NU16, NU20, NU22 to NU26, NU31 to NU33)**

- **NU1** - Keep a rename, ask to undo. PASS: Undo SENT; old name back; `Heron: <name>` gone from Undo, on Redo.
- **NU2** - Keep a rename, move a wall yourself, ask to undo. PASS: refused naming what came after; nothing undone.
- **NU3** - After NU1, ask again. PASS: refused, already undone.
- **NU4** - Keep, Ctrl+Z yourself, ask. PASS: refused, already undone. Write down how many guard lines one Ctrl+Z gave.
- **NU5** - Keep, then a dry run of another change, ask. PASS: Undo sent for the KEPT change.
- **NU6** - Keep, then *"temporarily isolate these"* through Heron, ask. PASS: refused (isolate after it). Note if Revit's list shows no isolate entry.
- **NU7** - Keep in model A, bring B to the front, ask. PASS: refused, not the model on screen; nothing undone in either.
- **NU9 and NU10** - Move a wall yourself, then *"open view <name>"* through `revit_change`, ask (NU9); keep a rename, then the same open-view, ask (NU10). PASS: refused - *"... 'open-view' at ..., changed nothing in this model that Revit counted"*; NU9's kept reply ended *"Nothing to take back"*. Write down whether Revit's list showed an entry.
- **NU14** - Keep rename X1, move a wall, keep the same rename capability (X2); Ctrl+Z x3, Ctrl+Y x1; ask. PASS: refused. Ctrl+Y twice more, ask: Undo sent for X2 with X2's time.
- **NU15** - After NU1, Ctrl+Y, ask. PASS: Undo sent again. Negative: after NU1 move a wall, Ctrl+Y, ask - refused.
- **NU16** - Keep, Revit's own Temporary Hide/Isolate (sunglasses), ask. Write down which: refused naming it, or Undo sent - then what it took. If it took the isolate: a defect to record.
- **NU20** - Keep, start sketching a floor (do not finish), ask. PASS: refused or *"Revit is busy"*; nothing undone. If SENT, finish the sketch and record what Undo took. Negative: cancel the sketch, ask - sent.
- **NU22** - Keep, turn Changes OFF in Settings, ask; then check. PASS: refused (Changes off); the check answers. Changes ON, ask - sent.
- **NU23** - Keep, start Revit's Move on a wall and leave it waiting, ask. PASS: *"Revit is busy"* or refused, never an Undo inside the Move. Esc, ask - sent.
- **NU24** - In one message: *"undo your last change and rename view <other> to <name>"*. PASS: undo SENT; the rename runs after (log `undo [...]` before its commit) or is held once and works when asked again. FAIL: the rename undone and the first change standing.
- **NU25** - Keep, check; move a wall, check. PASS: *"Yes - Undo would be sent now, for ..."* and nothing undone; then *"No - ..."* with the reason. Both with Changes off too.
- **NU26** - Keep a rename; keep an open-view. PASS: rename's reply ends *"To take this back: revit_undo_last ..."*; open-view's *"Nothing to take back ..."*. Negative: a dry run and a Discarded change end on neither.
- **NU31** - *"create a stair between Level 1 and Level 2"* (`CREATE_STAIRS`), kept; Ctrl+Z yourself; read the log's `Undo guard: undo [...]` names; ask. PASS: refused either way; write down the names. Negative: keep and ask at once - sent.
- **NU32** - Keep the same rename twice; Ctrl+Z x2, Ctrl+Y x1, ask; Ctrl+Y, ask. PASS: refused both - *"two of Heron's changes ... carry the name ..."*; write down the undo/redo line counts per press.
- **NU33** - NU24 with one more change in the same message. Read the log for *"job(s) were queued behind an Undo ..."*. PASS: ends `Accepted` or `Pending` and the jobs run or are held and say so; on `Denied`/`TimedOut` never a job that ran unanswered.

**Saves, syncs, reloads (NU8, NU17 to NU19, NU27)** - OWNER: a workshared scratch central for NU8, NU17 and NU27.

- **NU8** - Keep, Sync with Central, ask. PASS: refused, synchronized.
- **NU17** - Revit 2021+: keep, Reload Latest, ask. PASS: refused, *"was followed by Reload Latest ..."*. On 2020: write down the chat's answer, and what Revit did if Undo was sent.
- **NU18** - New never-saved project; keep; save it; look at the Undo arrow; ask. PASS: refused, *"saved under a new name since"*; write down whether the entry was still on the list.
- **NU19** - Save As a saved project under a new name: as NU18. Negative: Ctrl+S (same name) after a keep, ask - sent; if Save cleared the list, record a defect.
- **NU27** - Publish ON: keep a job that syncs through Heron, ask. PASS: refused (a save that changed nothing is NU41 - it is skipped, not refused). If SENT, write down what Revit undid. Negative: keep a rename right after, ask - sent.

**Two models, families, Revit 2020 (NU11 to NU13, NU21, NU30)**

- **NU11** - Project1 and Project2 from one template, both saved. In a chat on Project1 keep a rename; bring Project2 to the front, move a wall there, ask. PASS: refused, nothing sent, *"This chat works on "Project1", and the model on screen in Revit now is "Project2""*. Project1 in front, ask - sent.
- **NU12** - As NU11, neither saved. PASS: refused with Project2 in front; same titles: *"two open models share its name"*.
- **NU13** - Keep in a project; open a family for editing; ask. PASS: refused naming the family. Close it unsaved, ask - sent.
- **NU21** - NU1 and NU2 on Revit 2020. PASS: as NU1 and NU2.
- **NU30** - Open a family, *"use this model"*, keep *"add a parameter <name>"*, ask. PASS: sent, taken back; write down what the reply names. Negative: a project in front, ask - refused.

**Two chats (NU34 to NU38)** - two chats on one Revit. To free the model: *"release this model"* (`revit_release`), *Free this model* on the ribbon, or three quiet minutes.

- **NU34** - Chat A keeps a rename; free it; chat B *"use this model"*, ask. PASS: refused, nothing sent, *"... was made in another chat, not this one ..."*; rename stands; log's keep line ends `chat ` and A's first eight characters.
- **NU35** - Free from B; chat A asks. PASS: sent, rename taken back; Ctrl+Y puts it back.
- **NU36** - NU34 to B's refusal, then Ctrl+Z yourself. PASS: Revit undoes it; chat A asks - refused, already undone.
- **NU37** - A keeps a rename, free; B keeps a second, free; A asks, then B. PASS: A refused naming B's job and time; B sent for its own.
- **NU38** - After NU34's keep: B checks, A checks. PASS: B *"No - ... another chat ..."*, A *"Yes - ..."*; nothing sent.

**Older Heron on one side (NU28, NU29, NU39, NU40)** - OWNER: which older add-in builds are to hand.

- **NU28** - Needs an Undo SENT that does not run (try NU20). Wait over half a minute, keep another change, read its last line, ask. PASS: ends *"Heron cannot take this back itself: ... an Undo Heron sent earlier has not been seen to run ..."*; refused. Leave the blocking state and write down whether the first Undo runs late and what it takes.
- **NU29** - One Revit on the add-in as merged in pull request 861, today's chat; keep, ask. PASS: *"The Heron add-in in Revit ... is older than this chat's Heron ..."*, nothing undone. Update the add-in, ask - sent.
- **NU39** - A chat open from before the update; deploy the updated add-in, restart Revit; in that chat keep, ask, and check. PASS: refused both times, *"This chat runs an older Heron than the add-in ..."*; same sentence with Changes off.
- **NU40** - One Revit on the add-in from before Q-88 was built, an updated chat; keep, ask, check. PASS: *"... is older than this chat's Heron ..."* and *"... cannot check this"*; nothing undone. Update, ask - sent.

**A save or an export after a keep (NU41, NU42)** - rows 5b-2310, added 2026-12-20. A scratch family or project; Changes ON, Publish ON for the save.

- **NU41** - Keep *"move <two or three elements> 500 mm"* (one undo entry), then *"save the model"* (`SAVE_DOCUMENT`; Revit should count no change). Look at the arrows beside Revit's Undo and Redo: the move should still be top. Then *"undo that"* with `check_only` first. PASS: the check says *"Yes - Undo would be sent now, for 'move-elements' ..."* and carries *"A save at hh:mm came after that change ... A save cannot be undone ... the saved file on disk keeps it"*; then sent, the move taken back, Ctrl+Y puts it back. Write down whether Revit's Undo arrow still named the move after the save (if the Undo list held a save entry, the guard's premise is wrong - leave 5b-2310 open and say what it showed).
- **NU42** - Negatives. (a) After the same keep and save, move a wall by hand, then ask: PASS refused, *"... was done after it"*, nothing sent. (b) Keep the move, save, then keep a second Heron change (a rename): *"undo that"* names the rename, not the move. (c) Keep the move, save, Ctrl+Z yourself, ask: refused as already undone.