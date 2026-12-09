# Needs checking — Group NP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NP - `revit_health` says, under each connected Revit, whether that Revit will ask Keep or Discard: the add-in's `info` answer now carries the Ask to Keep switch (2026-11-12)

**Tracked as GitHub issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (session R1, R1, a cloud session, no Revit; issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899)).** Struck: NP1, NP2, NP4, NP6, NP7 - each has a PASS in the 2026-11-14 run record below, Revit 2020. Still owed: NP3 (two Revits at once - NOT RUN, one Revit on the PC), NP8 (NOT RUN, no fair arrangement), NP9 to NP14 (added 2026-11-16, no record).

The owner's *Ask to Keep* switch ([D-126](../decisions/D-126.md), [D-138](../decisions/D-138.md), in Heron's
Settings window since [D-150](../decisions/D-150.md)) is read inside the add-in at the moment a change is
kept, and it was sent to nobody. A chat could not say beforehand *"Revit will ask you to Keep or Discard"*
or *"this is kept at once, and Undo takes it back"*; it learned which only afterwards, from the verdict.

On 2026-11-12 the add-in's `info` answer ([`BridgeServer.cs`](../../revit/Heron.Bridge/BridgeServer.cs))
gained one optional field, `askToKeep`, from `HeronPermissions.AsksBeforeKeeping` - the reader the
executor decides by, which loads the settings on every call. `info` takes no lease and no model, so asking
claims nothing, and nothing on the wire can set the switch. `revit_health` prints one line under each
connected Revit ([`heron_health.py`](../../mcp/server/heron_health.py) `ask_to_keep_line`): the switch is
ON, it is off, *this Revit's Heron does not say* (an add-in that answered and sent no such field), or *Heron
could not read it from this Revit just now* (no usable answer). The protocol number is unchanged: a client
that does not know the field ignores it, and neither of the last two lines is ever a default.

**On and off are said of a change made through `revit_change`, and name what is different** - corrected the
same day, after a review found the first wording untrue of four kinds of change: `revit_apply_move` never
reads the switch and keeps the preview it showed ([D-138](../decisions/D-138.md) item 9); an export, save or
sync has left the model before the box opens, so neither Discard nor Undo takes it back
([D-126](../decisions/D-126.md)); a delete is asked in its own Delete box whatever the switch says
([D-142](../decisions/D-142.md)); and a change Revit counted nothing in, or the rest of a job the modeller
chose to keep, is kept unasked.

**Built, compiled for every supported release, NOT YET RUN IN REVIT.**

| What changed | Held without Revit by | What that cannot see |
|---|---|---|
| `info` carries `askToKeep`, read at the moment of the call | [`tests/test_bridge_roundtrip.py`](../../tests/test_bridge_roundtrip.py), *Ask to Keep, said by info*: the real bridge, a settings file of its own, the switch flipped under a running host - Linux only | the Windows settings folder, the real Settings window writing the file, and a real Revit's add-in |
| The client reads true, false, *not sent* or *not read*, and the four lines | [`tests/test_ask_to_keep_health.py`](../../tests/test_ask_to_keep_health.py) | which of them a real Revit sends |
| `revit_health` says the line under each Revit | [`tests/test_mcp_serves.py`](../../tests/test_mcp_serves.py), the real tool against four stand-in Revits | a real reply, and how the lines read in a chat |

**What the line does not say, recorded and not built** ([row 5b-1586](../fragment-issues/row-5b-1586.md)):

- **A settings file the add-in could not read is reported as off.** `HeronConfig.Load` gives the defaults when
  the file cannot be read, so `info` says `false`. The executor reads through the same call and would keep
  without asking at that instant, so the line matches what Revit would do - but it is the default, not the
  owner's setting, and it is not *does not say*.
- **A job's *keep the rest* grant is not reported.** The ON line names it in words; whether one is held now
  lives in the add-in (`HeronKeepGrant`) and `info` does not carry it.
- **No tool description tells a chat the line exists.** The always-loaded descriptions are at their budget
  ([D-118](../decisions/D-118.md)), so `revit_health`'s was not lengthened. The four methods that said *no Heron tool tells a chat how it
  stands* - `parameters-csv-round-trip`, `cad-to-mep`, `sheets-from-excel`, `reinforce-concrete` - name
  `revit_health` now, and still say to ask the modeller where its line could not say.
- **`tests/test_keep_question.py` counts the settings key's bare name as text**, so a keyword-argument send
  under another spelling would pass it. The new suite reads the Python for `askToKeep` as a string, a keyword
  or a name; the older check is unchanged.

**The PC.** A **SAVED scratch copy** of a sample model, never the owner's own file; NP4 keeps two small
changes in it. Rough work goes in `%TEMP%\heron-work\np`, never beside Heron. **Run NP3 first**: it needs one
Revit release still running the add-in as it was before this change, so deploy the new add-in to **one**
release only (`tools/deploy-addin.ps1`), run NP3, then deploy to the rest. Restart the Claude app after
pulling, so the chat runs the new server. The switch is turned in Revit - *Heron > AI Bridge > Settings*, the
*Ask to Keep* row - and never by editing `heron.config`.

| # | Run | Look for |
|---|---|---|
| ~~**NP1**~~ | *Positive - on is said on.* In the Revit with the new add-in, turn **Ask to Keep ON** in Settings. In the chat ask *"is Heron connected?"* | Under that Revit's numbered line, one line that starts **`Ask to Keep is ON in this Revit right now`** and says a change made through `revit_change` is shown in Revit's Keep or Discard box. Exactly one such line for that Revit **PASSED - struck 2026-12-03 (R1, a cloud session, no Revit; issue #899) on the 2026-11-14 run record, Revit 2020 on the laptop (session 26612, add-in built from 10334996):** switch ON, one line under that Revit, starting *"Ask to Keep is ON in this Revit right now"*. The line's *"Different for"* clause was reworded on 2026-11-23 ([D-197](../decisions/D-197.md): *"a delete while Ask to Delete is on"*); its start and meaning are unchanged. Nothing was run again. |
| ~~**NP2**~~ | *Negative - off is said off, with nothing restarted.* Straight after NP1, turn **Ask to Keep off** in Settings (answer *Stop asking*). Do **not** restart Revit or the chat. Ask *"is Heron connected?"* again | The line now starts **`Ask to Keep is off in this Revit right now`** and says a change made through `revit_change` is kept at once, as one entry in Revit's Undo list. If it still says ON, the add-in answered from an earlier read and the row fails. Turn it ON and ask once more: ON again **PASSED - struck 2026-12-03 (R1, a cloud session, no Revit; issue #899) on the 2026-11-14 run record, Revit 2020 on the laptop (session 26612, add-in built from 10334996):** switch off (*Stop asking*), *"Ask to Keep is off in this Revit right now"*, turned ON again and the ON line again, nothing restarted. The line's *"Different for"* clause was reworded on 2026-11-23 ([D-197](../decisions/D-197.md): *"a delete while Ask to Delete is on"*); its start and meaning are unchanged. Nothing was run again. |
| **NP3** | *An older Heron does not say - run first.* Two Revits connected: one release with the new add-in, one still on the add-in from before 2026-11-12. Ask *"is Heron connected?"* | Under the older one: **`Ask to Keep: this Revit's Heron does not say which way the switch is set`**, and that its add-in is older. It must not say ON, and must not say off - whichever way the switch really is. Under the newer one: its true state. Note both releases and both add-in versions in the result |
| ~~**NP4**~~ | *The line is true of what happens next.* In the scratch copy, with Changes on. Ask to Keep **ON**: ask *"is Heron connected?"*, read the line, then ask the chat for a level `NP On`. Then Ask to Keep **off**: ask *"is Heron connected?"* again, read the line, then ask for a level `NP Off` | ON: the Keep or Discard box comes up before anything is kept, as the line said; press **Discard** and nothing is kept. Off: no box, the level is kept at once, and Revit's Undo list has one new entry that takes it back. A box after the off line, or none after the ON line, fails the row **PASSED - struck 2026-12-03 (R1, a cloud session, no Revit; issue #899) on the 2026-11-14 run record, Revit 2020 (session 26612), *P1102 MEP*, the scratch copy, not saved:** ON - the box came, Discard rolled back (`outcome: ROLLED BACK`, no new undo entry); off - `NP Off` kept at once with no box, one *"Heron: create-levels"* entry. The line's *"Different for"* clause was reworded on 2026-11-23 ([D-197](../decisions/D-197.md): *"a delete while Ask to Delete is on"*); its start and meaning are unchanged. Nothing was run again. |
| ~~**NP5**~~ | Asking takes nothing. A second chat connected to the same Revit and holding it (it has just read… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The first chat's reply carries the Ask to Keep line for that Revit and says it is in use… |
| ~~**NP6**~~ | *On the laptop, whose Claude app keeps its own copy of the settings ([Q-70](../open-questions/tier-2.md)).* A Revit the owner started himself. Turn Ask to Keep ON in it, ask *"is Heron connected?"*, then open the copy of `heron.config` under the app's `LocalCache` and read `write.askBeforeKeeping` | The line says **ON** - what that Revit's own Settings show - whatever the copy holds. Record both values. This row does not settle Q-70: the write-gate line is still read from the server's file **PASSED - struck 2026-12-03 (R1, a cloud session, no Revit; issue #899) on the 2026-11-14 run record, Revit 2020 on the laptop (session 26612, add-in built from 10334996):** the line said ON as Revit's own Settings did, while the Claude app's private copy held `write.askBeforeKeeping = false`; both values recorded, Q-70 not settled by it, as the row says. Nothing was run again. |

| ~~**NP7**~~ | *What the ON line says is different, is.* Ask to Keep **ON**, Changes on, the scratch copy. (a) select two walls and ask the chat to delete them; (b) ask the chat to move the ducts 200 mm - preview, then apply | (a) a **Delete** box of its own, naming how many go; after **Delete** no Keep or Discard box follows. (b) the preview is shown, the apply is kept, and **no** Keep or Discard box comes up. Either one arriving in the Keep or Discard box means the line's list is wrong **PASSED - struck 2026-12-03 (R1, a cloud session, no Revit; issue #899) on the 2026-11-14 run record, Revit 2020 (session 26612), *P1102 MEP*:** (a) a delete came with Revit's own Delete box and no Keep or Discard box after it; (b) `revit_apply_move` kept as one undo step with no box. D-197 (2026-11-23) added an *Ask to Delete* switch, ON by default, so the delete half holds at the default; with it off the Delete box is not shown (Group PR's). The line's *"Different for"* clause was reworded on 2026-11-23 ([D-197](../decisions/D-197.md): *"a delete while Ask to Delete is on"*); its start and meaning are unchanged. Nothing was run again. |
| **NP8** | *A Revit that cannot answer is not called old.* With the new add-in connected, make its answer unusable for one check - the simplest way found on the day; say which - and ask *"is Heron connected?"* | If the Revit is still listed, its line is **`Ask to Keep: Heron could not read which way the switch is set from this Revit just now`** and does not say its add-in is older. If no way to arrange it is found, **NOT RUN**, said so - `tests/test_mcp_serves.py` holds the sentence against a stand-in |

**Then** the group closes on NP1 to NP8. A row that fails reopens the change; nothing in a row changes to
make it pass. NP6 can only be run on a PC with a packaged Claude app; on any other it is **NOT RUN**, said so.

### Added 2026-11-16 - Q-70: Revit says its own settings file and Changes, Admin and Publish; `revit_health` states them and says when the chat's copy differs

[Q-70](../open-questions/tier-2.md) was decided on 2026-11-15, on the owner's delegation: *Revit reports its own
switches and settings file; the connection check states them as Revit has them and warns when the chat's copy
differs.* NP6 above is the reason - the chat's shell reads the Claude app's copy under the same name as the file
Revit wrote.

**Narrowed the same day by [D-166](../decisions/D-166.md), before any row below had run.** Q-70 was first built with
the add-in reading Changes, Admin and Publish from the file it named, and with the chat's copy of the three compared
against Revit's. D-166 holds the three in Revit's memory, off whenever Revit starts and in no file, so when the two
branches were merged on 2026-11-16 that half was dropped and the rows below were rewritten to what is built - none
had been run. What is built now:

- The add-in's `info` ([`BridgeServer.cs`](../../revit/Heron.Bridge/BridgeServer.cs)) carries `settingsFile` (the
  full path the add-in reads) and `settingsFileFound` beside `askToKeep`, and Changes, Admin and Publish as
  `changes`, `admin` and `publish` from Revit's memory (D-166's fields, with `changesLocked` and the rest). Only
  read: nothing in `info` saves, and nothing on a request chooses what is said.
- Under each connected Revit `revit_health` prints its Ask to Keep line and D-166's switches line - *Changes ..,
  Admin .., Publish .. in this Revit right now* - and **one more line only when the chat's own copy is not the
  file that Revit reads** - by name, by whether either side found it, or by Ask to Keep, the one switch D-166
  left in the file ([`heron_health.py`](../../mcp/server/heron_health.py) `settings_lines`). With one file, no
  line names a file. That line names both files, which Group OB's OB4 may read as a failure:
  [row 5b-1836](../fragment-issues/row-5b-1836.md), the owner's to say.
- The rollup's write gate is Changes as the Revits that said have it, naming them; with none, no answer - never the
  chat's copy, which holds no switch. An older add-in gets one line, *this Revit's Heron does not report its
  settings file*, beside D-166's line for an add-in that does not report its switches.
- `heron_why` asks Revit nothing still (PROPOSALS F1): it judges the switches by what that Revit last told
  `revit_health`, and says how long ago; with no word, as off, the way every Revit starts, and says it assumed so.

**Built, compiled for every supported release, NOT YET RUN IN REVIT.** Held without Revit by
[`tests/test_config_and_health.py`](../../tests/test_config_and_health.py) (the add-in's words as text, the client's
reader, the lines - same file, differing Ask to Keep, differing path, older add-in - and the write gate's source),
[`tests/test_mcp_serves.py`](../../tests/test_mcp_serves.py) (the real tool against four stand-in add-ins, a chat's
copy saying `write.enabled = true` moving nothing, and `heron_why` judging by what was heard),
[`tests/test_runtime_snapshot.py`](../../tests/test_runtime_snapshot.py) and
[`tests/test_bridge_roundtrip.py`](../../tests/test_bridge_roundtrip.py) (the real bridge, a settings file of its
own, the file named, and the three switches written ON into it under a running host and still said off - Linux
only). **What it cannot see:** two files under one name that hold the same Ask to Keep - nothing differs, so no
second line; and the waiting times, which the add-in reads once at start-up and does not report.

**The PC - the laptop, whose Claude app keeps its own copy of `%APPDATA%\Heron`.** The same scratch copy and
rough-work folder as above. **Run NP12 first**, as NP3: deploy the new add-in to **one** release only
(`tools/deploy-addin.ps1`), run NP12 on another release still on the add-in from before this change, then deploy
to the rest. Restart the Claude app after pulling. Switches are turned in Revit, *Heron > AI Bridge > Settings*,
never by editing either `heron.config`; the app's copy -
`%LOCALAPPDATA%\Packages\AnthropicPBC.Claude_fnn82j28hfe8t\LocalCache\Roaming\Heron\config\heron.config` on
2026-11-14 - is only **read**, from outside the app (the owner's own Terminal or Explorer, not the chat's shell,
which sees the copy under the real name).

| # | Run | Look for |
|---|---|---|
| **NP9** | *Positive - Revit's own switches and file, said.* A Revit the owner started himself, the new add-in. In Settings turn **Changes on**, Admin and Publish off. Ask *"is Heron connected?"* | Under that Revit, after its Ask to Keep line: **`Changes ON, Admin off, Publish off in this Revit right now.`** If the chat's copy is the file this Revit reads, nothing more; if not, the NP10 line - record which, and the path it names. The rollup carries **`Changes is ON in Revit <release>, session <pid>, as that Revit has it`**. Turn Changes **off**, ask again with nothing restarted: `Changes off`, and no write-gate warning |
| **NP10** | *The laptop's case - the chat's copy differs, said in one line.* The same Revit. Read the app's copy's `write.askBeforeKeeping` from outside the app, then turn Ask to Keep in Revit to the **opposite** of what the copy holds. Ask *"is Heron connected?"* | Under that Revit one more line: **`This chat's own copy of the settings file differs from this Revit's, though both are named <path>: they disagree on Ask to Keep (this Revit: .., this chat's: ..)`**, ending that this Revit reads its own file. If the chat's path comes out naming `LocalCache`, the line names both files instead: record which. No such line while the copy differs fails the row, and so does one naming Changes, Admin or Publish |
| **NP11** | *Negative - one file, nothing more said.* Close that Revit. Start Revit **from the chat's shell** (it reads the app's copy, Q-70's table), press the Heron button, turn Ask to Keep **on** in its Settings. Ask *"is Heron connected?"* | **No settings line at all** under that Revit: this Revit's file is the chat's copy. Read the copy from outside the app: `write.askBeforeKeeping = true`. A line naming a settings file here fails the row. If no Revit can be started from the chat's shell, **NOT RUN**, said so |
| **NP12** | *An older Heron does not report - run first.* A Revit on the add-in from before this change. Ask *"is Heron connected?"* | Under it, after the Ask to Keep line as NP3 found it: **`Settings file: this Revit's Heron does not report its settings file`**, and that its add-in is older; no file named for it. On an add-in from before D-166 too, D-166's line that it does not report Changes, Admin and Publish, and a write gate that is not the warning - never the chat's copy |
| **NP13** | *`heron_why` believes Revit, and asks it nothing.* Run straight after NP9, with that Revit still open and Changes on, and no other `revit_health` in between: ask the chat *why can't you create a level?* | The answer's `switches` line: **`Changes on, Admin off, Publish off - as Revit <release> (session <pid>) said it holds them, when revit_health asked it ... ago`**, and the reason is **not** that Changes is off. Turn Changes off, ask `revit_health` once, ask again: the reason is Changes, and the sentence says it was Revit's word. With no `revit_health` since the chat started, the line says the switches were **assumed, not said**. Each ends *Nothing was sent to Revit.* |
| **NP14** | *Asking reads, and writes nothing.* Note the **Modified** time of Revit's own `heron.config` and of the app's copy (from outside the app). With no switch pressed, ask *"is Heron connected?"* three times | Both times unchanged, and neither file's text changed. Either one moved fails the row |

**Then** the Q-70 rows close on NP9 to NP14 and Q-70's run is done. A row that fails reopens the change; nothing
in a row changes to make it pass. NP10 and NP11 need a PC with a packaged Claude app; on any other they are
**NOT RUN**, said so. (NP13 did too until D-166 narrowed it.)

### Run record - 2026-11-13, NP3, Revit 2020 on the laptop

**Arranged differently from the row, and said so.** NP3 asks for two Revits connected at once. This PC holds
one Revit at a time (16 GB; the owner's rule for this sitting), so NP3 ran as **two halves on one release**,
the older add-in first and the newer one after it, each on the saved scratch copy *P1102 MEP*
(`%TEMP%\heron-work\prove-1102`). The add-in reports `0.2.0.0` in both, so the builds are told apart by the
deployed `Heron.Revit.Addin.dll`: 2026-11-10 08:10 for the older, 2026-11-13 18:48:25 (+03:00) for the newer
(built from `main` at 10334996, deployed to Revit 2020 only with `tools/deploy-addin.ps1 -RevitVersion 2020`).

| Half | Revit, session, add-in | `revit_health` said under that Revit | Result |
|---|---|---|---|
| Older | Revit 2020, session 4504, add-in of 2026-11-10 | `Ask to Keep: this Revit's Heron does not say which way the switch is set - its Heron add-in is older than this chat's and does not report it. Look in Revit, under Heron > AI Bridge > Settings.` Neither ON nor off | **PASS** |
| Newer | Revit 2020, session 41776, add-in of 2026-11-13 | `Ask to Keep is off in this Revit right now: a change made through revit_change is kept at once, with no Keep or Discard box, as one entry in Revit's Undo list.` - then the three kinds of change that are different (delete, export/save/sync, dry run). The owner's switch was off; not turned for this row | **PASS** |
| Both at once | two Revits listed in one answer, each with its own line | - | **NOT RUN** - one Revit at a time on this PC. `tests/test_mcp_serves.py` holds the two lines side by side against stand-ins |

The newer add-in's first start stopped at Revit's *Security - Unsigned Add-In* box; the owner answered it.
Revits 2024, 2026 and 2027 were built from the same commit and **not** deployed in this run.

### Run record - 2026-11-14, NP1, NP2 and NP6, Revit 2020 on the laptop

Revit 2020, session 26612, the add-in deployed on 2026-11-13 (built from 10334996). The owner turned the switch
himself in *Heron > AI Bridge > Settings*, one step at a time; `revit_health` was read after each step. Nothing
was restarted between the readings.

| # | Result | What was seen |
|---|---|---|
| NP1 | **PASS** | Switch ON: one line under that Revit - *"Ask to Keep is ON in this Revit right now: a change made through revit_change is shown in Revit's Keep or Discard box and kept only on Keep. Different for: a job the modeller chose in that box to keep the rest of, and a change Revit counted nothing in (both kept unasked); a delete (asked in its own Delete box instead); an export, save or sync ...; a dry run ...; and revit_apply_move ..."* |
| NP2 | **PASS** | Switch off, the owner answering *Stop asking* in the box *"Stop asking Keep or Discard? Changes from a chat are kept at once"*: *"Ask to Keep is off in this Revit right now: a change made through revit_change is kept at once, with no Keep or Discard box, as one entry in Revit's Undo list ..."*. Turned ON again: the ON line again. No restart of Revit or the chat |
| NP6 | **PASS** | The line said **ON**, as Revit's own Settings showed. The Claude app's private copy, `%LOCALAPPDATA%\Packages\AnthropicPBC.Claude_fnn82j28hfe8t\LocalCache\Roaming\Heron\config\heron.config`, holds `write.askBeforeKeeping = false`, dated 2026-10-23 - and from this chat's shell `%APPDATA%\Heron\config\heron.config` reads that same copy, so the shell cannot see the file Revit wrote. Both values recorded; Q-70 not settled by it |

**NP5, the same sitting - FAIL on one sentence, PASS on the rest.** A second chat (`np5-second`) read the
selection on *P1102 MEP*, and the add-in logged *"Model hold: 'P1102 MEP' is now held by chat np5-seco."* This
chat's `revit_health` then carried the Ask to Keep ON line for that Revit - and called it *"(free)"*, not in
use by another chat: the column reads the session lease, not the model hold
([row 5b-1645](../fragment-issues/row-5b-1645.md)). The hold itself held - this chat's `READ_SELECTION` was
refused *"Model 'P1102 MEP' is in use by another chat"* - and the second chat's next read was answered, not
cut off.

**NP4 and NP7, the same sitting, after the Claude app was restarted** (this chat on the code it has; Revit 2020
session 26612; *P1102 MEP*, the scratch copy, not saved).

| # | Result | What was seen |
|---|---|---|
| NP4 | **PASS** | Ask to Keep ON, the ON line read first; `revit_change CREATE_LEVELS names=NP On, elevations=9000`: Revit's box *"Keep what Heron just did? 'create-levels' ran in P1102 MEP. Revit counts 1 element added ..."*; the owner pressed **Discard** - `outcome: ROLLED BACK`, *"The modeller chose Discard in Revit, so NOTHING WAS KEPT ... there is no new undo entry"*, and `revit_levels` afterwards listed the four levels only. Ask to Keep off (*Stop asking*), the off line read; `NP Off` at 9500: `outcome: KEPT`, **no box** (the owner), and the top of Revit's Undo list read *"Heron: create-levels"* (the owner) |
| NP7 | **PASS** | Ask to Keep ON. (a) Two basic walls, 573595 and 573320, by `FILTER_ELEMENTS_BY_ID`, then `DELETE_ELEMENTS`: Revit's own box *"Delete 459 elements from P1102 MEP?"* - Walls 2, Doors 9 and Automatic Sketch Dimensions 37 going with the walls, Mechanical Equipment 1, Automatic Sketch Dimensions 410; the owner pressed **Delete**; `outcome: KEPT`, one undo step, and **no Keep or Discard box after it** (the owner). (b) `revit_preview_move ducts 200`: *"This would move 730 ducts up 200 mm in P1102 MEP"*; on the owner's yes, `revit_apply_move`: *"Moved 682 ducts up 200 mm ... 33 did NOT move at all ... inside a group ... 15 moved, but not the full distance"*, one undo step *"Heron: move ducts up 200 mm"*, **no box of any kind** (the owner) |

Asked by phrase, *"delete these two walls"* looked up `DISALLOW_JOIN` first and `DELETE_ELEMENTS` third
([row 5b-1646](../fragment-issues/row-5b-1646.md)); the delete above was asked by capability. **Left in Group NP:**
NP3 with two Revits at once, and NP8.

**NP8, the same sitting - NOT RUN.** No way was found on the PC to make one connected Revit's `info` answer
unusable for a single check while it stays listed - short of editing the add-in, blocking its pipe, or
stopping Revit mid-answer, none of which is a fair arrangement on the owner's own Revit while he works in it.
`tests/test_mcp_serves.py` holds the sentence *"Ask to Keep: Heron could not read which way the switch is set
from this Revit just now"* against a stand-in, as the row says.

### Ready to run (2026-12-09)

*Written by session J4 (issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899)), a cloud session with no Revit - nothing was run and nothing here is a result. Each line is taken from its row above; the row wins where they differ. Write each result in the row's own place, never here.*

| Check | Type or run | Look at | PASS | FAIL |
|---|---|---|---|---|
| NP3 | Two Revits: one on the new add-in, one on an add-in from before 2026-11-12. Ask *is Heron connected?* | each Revit's Ask to Keep line | older: *Ask to Keep: this Revit's Heron does not say which way the switch is set*, add-in older; newer: its true state. Write both releases and add-in versions | the older one saying ON or off |
| NP8 | New add-in; make one answer unusable (say how), ask *is Heron connected?* | that Revit's line | *Ask to Keep: Heron could not read which way the switch is set from this Revit just now*, not called older. No way found = NOT RUN, said so | it is called older |
| NP9 | A Revit the owner started, new add-in; Settings: Changes on, Admin and Publish off. *is Heron connected?*; then Changes off and ask again | the lines under that Revit, the rollup | *Changes ON, Admin off, Publish off in this Revit right now.*; rollup *Changes is ON in Revit <release>, session <pid>, as that Revit has it*; then `Changes off`, no write-gate warning. Record whether the NP10 line showed and its path | a switch reported wrongly |
| NP10 | Read the app copy's `write.askBeforeKeeping` from outside the app; set Ask to Keep in Revit the opposite; *is Heron connected?* | one extra line | *This chat's own copy of the settings file differs from this Revit's ... they disagree on Ask to Keep (this Revit: .., this chat's: ..)* (or both files named if `LocalCache`) | no such line, or one naming Changes, Admin or Publish |
| NP11 | Close that Revit; start Revit from the chat's shell, press the Heron button, Ask to Keep on; *is Heron connected?* | lines under it; the copy from outside | no settings line; copy reads `write.askBeforeKeeping = true`. Cannot start from the shell = NOT RUN | a line naming a settings file |
| NP12 | A Revit on the add-in from before this change; *is Heron connected?* | lines under it | *Settings file: this Revit's Heron does not report its settings file*, add-in older, no file named (pre-D-166: D-166's line too) | a file named for it, or the chat's copy used |
| NP13 | Straight after NP9, Changes on: *why can't you create a level?*; Changes off, `revit_health` once, ask again; and in a fresh chat with no `revit_health` | the `switches` line | *Changes on, Admin off, Publish off - as Revit <release> (session <pid>) said it holds them ...*, reason not Changes; then reason is Changes, Revit's word; fresh chat: *assumed, not said*. Each ends *Nothing was sent to Revit.* | the reason is Changes while it is on |
| NP14 | Note the Modified time of Revit's `heron.config` and the app's copy; ask *is Heron connected?* three times | both times and texts | unchanged | either file moved |
