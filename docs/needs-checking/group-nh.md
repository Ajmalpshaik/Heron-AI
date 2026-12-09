# Needs checking — Group NH

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NH - the modeller clicks in Revit to answer the chat: `PICK_ON_SCREEN` (2026-11-11)

**Tracked as GitHub issue [#992](https://github.com/Ajmalpshaik/Heron-AI/issues/992) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Found missing on 2026-11-11: the owner wants to work by chat with very few clicks in Revit, and nothing in Heron
let the modeller click to answer the chat - a point had to be typed as three millimetre numbers
([D-67](../decisions/D-67.md)). `PICK_ON_SCREEN` is new, DRAFT, and asks for one point for each call. Why it
stops at a point and at one click, and what the add-in does with a click that comes late, is
[FRAGMENT-ISSUES row 5b-1507](../fragment-issues/section-5b-rows-1501-1525.md) and
[Q-86](../open-questions/tier-2.md).

| What | Where | What it does |
|---|---|---|
| `PICK_ON_SCREEN` version 1 (EXECUTE) | [`brain/fragments/pick-on-screen`](../../brain/fragments/pick-on-screen/fragment.yaml) | Puts Revit into its own pick mode, waits for ONE click in the view in front, and hands the point back in millimetres as [D-67](../decisions/D-67.md) writes one. Esc cancels. Changes nothing in the model |

**What is done and what is not.** The card compiles on all eight releases, 2020 to 2027, with the whole library
(`tools/check-fragments-compile.py`, 2026-11-11, a cloud container with no Revit). **Nothing here has run in
Revit - every row below is NEEDS REAL REVIT.** The batch half is
[`tools/jobs/pick-on-screen-nh-2026-11-11.yaml`](../../tools/jobs/pick-on-screen-nh-2026-11-11.yaml), read back by
`--dry-run` as 1 WOULD RUN.

**And the wait it needs, since 2026-11-16 ([Q-86](../open-questions/tier-2.md), decided 2026-11-15).** The card
carries the label `waitsForModeller`, and for a card that carries it the add-in holds its timers as it does for
the Keep or Discard box: the run clock is paused for the card's code, the dispatcher waits
`revit.askTimeoutSeconds` more (300 as installed) and says `awaiting_click` in words of its own if even that runs
out, and the chat's side waits as long. Built and compiled for all eight releases in a cloud container, held by
`tests/test_person_wait.py` - **not run in Revit**. Every row below needs the add-in rebuilt and redeployed from
2026-11-16 or later: one built before does not know the label and refuses the card before anything is asked.

**Somebody is at Revit for every row.** The card waits for a click, so none of this runs overnight or
`--unattended`. Click as soon as the status bar asks, except in NH9 and NH12 to NH14, which are slow on purpose.

**The model - a SAVED scratch project, never a working model.** File, New, Project, the metric architectural
template, saved as "Heron Pick Test" under `%TEMP%\heron-work\pick`, **Revit 2024**. Every call with
`HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null`. The card
opens no transaction, so nothing is rolled back and nothing is kept: the model must read the same after every row.

**The arrangement (NH0), by hand:** in the floor plan "Level 1", Architecture, Model Line, one straight line
drawn 5000 mm long (type 5000 while drawing) - a model line, not a wall, so its two ends are the only things an
endpoint snap can land on; View, Schedules, Schedule/Quantities, Walls, OK, named "Wall Schedule"; the default 3D
view "{3D}" opened once and left with no work plane set; Manage, Snaps, Endpoints ticked. Save.

| # | Run | Look for |
|---|---|---|
| **NH0** | *Open and arrange, save,* as above | The title bar names the scratch project; the line measures 5000 with Revit's own Measure Between Two References |
| **NH1** | *The batch job* - `python tools/batch-prove.py tools/jobs/pick-on-screen-nh-2026-11-11.yaml`. Positive: "Level 1" in front - when the status bar reads "Heron: click the point - Esc to cancel", click one end of the line. Negative: "Wall Schedule" in front - click nothing | **Does Revit enter pick mode at all from Heron's request, and does it come to the front by itself** - the first thing this group learns. Positive: clicked 1; pointMm one point with z 0; cancelled false; refused empty; viewName "Level 1". Negative: no prompt ever appears; clicked 0; pointMm empty; refused names "Wall Schedule" as a Schedule |
| **NH2** | *Esc* - `python mcp/client/heron_bridge_client.py fragment pick-on-screen` with "Level 1" in front; press Esc when the prompt appears | An answer, not a failure: clicked 0, pointMm empty, cancelled true, refused empty, findings "The modeller cancelled the pick ..." |
| **NH3** | *The answer follows the click* - the same command twice, one end of the line and then the other | Two different points, 5000 mm apart along the line - never the first call's point handed back again |
| **NH5** | *A view with no work plane* - "{3D}" in front, the same command | Revit's own refusal in `refused`, with the advice to set a work plane; clicked 0. **If Revit takes the click instead, record which plane `findings` names** - the card's words about such a view are then wrong and are corrected |
| **NH5b** | *The model behind* - a second project open and in front, the call aimed at the scratch project with `fragment --in "Heron Pick Test" pick-on-screen` | refused "This model is not the one in front in Revit ..."; no prompt |
| **NH6** | *The handover* - NH3's two points joined with "; ", into `PLACE_FAMILY_INSTANCES` as `points`, a loaded furniture type, level "Level 1", `--write` and no `--apply` | Taken as typed: two instances, one on each end of the line, then rolled back. No number re-keyed |
| **NH7** | *The second route* - select the line; `REPORT_LOCATION`; and Revit's Measure Between Two References between the two ends | The two ends `REPORT_LOCATION` gives are NH3's two points, to the snap; Measure reads 5000, the distance between them |
| ~~**NH8**~~ | ~~*SLOW* ([Q-86](../open-questions/tier-2.md)) - the same command; let the prompt sit past `revit.operationTimeoutSeconds` (60 as installed), then click~~ **SUPERSEDED by NH12** - on 2026-11-16 the card took the label `waitsForModeller` and the add-in its hold, so a click after a minute is expected to reach the card; an add-in built before refuses the card outright, so this row can no longer be run as written | ~~**Read from the code, not yet seen:** before the click the chat is told Revit is still working on the request and not to repeat it; Revit stays in pick mode; the click's point reaches nobody and no answer follows. Write down the words the chat was given and what Revit did. A limit of the add-in, not a pass or a fail of the card~~ |
| **NH9** | *SLOW, BUT INSIDE THE WAIT* (Q-86) - the same command; click about 55 seconds after the request was sent, past the run clock's budget as installed and inside the add-in's wait | The point comes back as in NH1, waitedSeconds about 55 - the card has no loop, so nothing asks the run clock after the click. **If the chat is told the job ran out of time instead, record its words** - the card's reading of the add-in is then wrong |
| **NH10** | *From the chat* - in a Heron chat on the scratch project, with "Level 1" in front: "I will click the point in Revit" | `heron_lookup` names `PICK_ON_SCREEN` and its answer says Revit waits several minutes for the click; `revit_show` runs it with Changes off; the chat says the point it was given and that the card is DRAFT. Esc: the chat says the pick was cancelled and does not ask Revit again by itself. Then NH12 from the chat: where the host shows progress, it reads "Waiting for you to click in Revit - N s so far" rather than "Waiting for Revit" |
| **NH11** | *Two more releases* - NH1 and NH2 again on Revit 2020 and on the newest release installed | The same answers. A pick is the modeller's own Revit doing the work, and the releases run on different .NET |
| **NH12** | *A CLICK AFTER MORE THAN A MINUTE REACHES ITS TOOL* ([Q-86](../open-questions/tier-2.md), the add-in rebuilt and redeployed from 2026-11-16) - the same command; let the prompt sit about 90 seconds, past `revit.operationTimeoutSeconds` (60 as installed), then click one end of the line | **Read from the code, not yet seen:** the point comes back as in NH1, `waitedSeconds` about 90; the command is never told Revit is "still working" and never that the job "ran out of time"; Heron's banner is not over the view while Revit waits, and comes back with the outcome. The trail (`audit-YYYYMM.jsonl`) has one successful `run_fragment_read` of `pick-on-screen`. **If the command is told `still_running` at about 60 seconds, the hold did not reach the dispatcher - record the words** |
| **NH13** | *A SLOW SERIES OF CLICKS IS NOT A RUNAWAY JOB* (Q-86) - three calls one after another, each clicked 70 to 90 seconds after its prompt: one end of the line, the other end, the first end again | Three points, the first and third the same and 5000 mm from the second; none of the three answers says "ran out of time", "a loop that never ends" or "still working"; three successful runs in the trail. Then NH9 again on this add-in: about 55 seconds, past the run clock's budget, answers the same |
| **NH14** | *PAST EVEN THE LONGER WAIT* (Q-86) - the same command; leave the prompt past `revit.operationTimeoutSeconds` plus `revit.askTimeoutSeconds` (six minutes as installed), then press Esc. And once, the change path: Changes on in Heron's Settings, `--write` on the same command (no `--apply`), then Changes off again | **Read from the code, not yet seen:** at about six minutes the command is told `awaiting_click` - Revit is still waiting for the click, Heron has stopped waiting, press Esc and ask again - never Keep or Discard's words; Revit stays in pick mode until the Esc, and the banner comes back when it ends. With `--write`: refused `waits_on_change_path` before anything is asked (with Changes off it is `write_disabled` first, which says nothing about this) - no prompt in Revit, nothing run. Record the words of both |

### Ready to run (2026-12-09)

**Written 2026-12-09 in a cloud session with no Revit - nothing below has been run, and no result is claimed.**
`pick-on-screen` is PROVEN (signed 2026-12-05 on NH1, NH2, NH3 and part of NH12, above), so `batch-prove` answers
ALREADY for [`tools/jobs/pick-on-screen-nh-2026-11-11.yaml`](../../tools/jobs/pick-on-screen-nh-2026-11-11.yaml) and
no batch job applies. NH0, NH1, NH2 and NH3 are owed only as the rows' own words: the 2026-12-05 run held them on
"S1205 Blank", not "Heron Pick Test" - the owner decides whether that run settles them; if not, run them as written.
Somebody is at Revit for every row. `C` is `python mcp/client/heron_bridge_client.py`, from the Heron folder,
`HERON_CLIENT_ID=heron-pc`, `--session <pid>` when two Revits are connected. Revit 2024, "Heron Pick Test" as NH0 makes it.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| NH5 | "{3D}" in front (no work plane set): `C fragment pick-on-screen` | `refused`, `clicked` | Revit's refusal with the advice to set a work plane; `clicked` 0 | Revit takes the click - then RECORD which plane `findings` names |
| NH5b | Open a second project and leave it in front: `C fragment --in "Heron Pick Test" pick-on-screen` | the reply; Revit's status bar | refused *This model is not the one in front in Revit ...*; no prompt | a prompt in the other model |
| NH6 | NH3's two points joined with "; ": `C fragment --in "Heron Pick Test" place-family-instances --set "points=<p1>; <p2>" --set "symbol=<a loaded furniture type>" --set "level=Level 1" --write` (OWNER: a furniture type the scratch project has loaded) | `placed` | two instances, one at each end of the line, rolled back; no number re-typed | positions off the line ends |
| NH7 | Select the line; *"where is this element"* in the chat (`REPORT_LOCATION`); then Measure Between Two References between its two ends | the two ends; the measure | the ends are NH3's two points, to the snap; Measure reads 5000 | another point |
| NH9 | `C fragment pick-on-screen`; click about 55 s after the prompt | `waitedSeconds`; the reply | the point back, `waitedSeconds` about 55 | told the job ran out of time - RECORD the words |
| NH10 | Heron chat, "Level 1" in front: *"I will click the point in Revit"*; click. Again, press Esc. Then let one prompt sit 90 s | the chat's words; its progress line | the chat names `PICK_ON_SCREEN`, says Revit waits several minutes, runs it through `revit_show` with Changes off, gives the point. Esc: says cancelled, does not ask again by itself. Waiting: *Waiting for you to click in Revit - N s so far* where the host shows progress | it asks Revit again after Esc |
| NH11 | NH1 and NH2 on Revit 2020 and on the newest Revit installed: `python tools/batch-prove.py tools/jobs/pick-on-screen-nh-2026-11-11.yaml --release <2020 or the newest> --dry-run`, then with `--session <pid>` (somebody at Revit to click); then `C fragment pick-on-screen` and Esc | the same fields | the same answers as on 2024 | a different answer on another .NET |
| NH12 | `C fragment pick-on-screen`; click about 90 s after the prompt | `waitedSeconds`; the banner; `audit-YYYYMM.jsonl` | the point, `waitedSeconds` about 90; never *still working* or *ran out of time*; banner off while waiting; one successful `run_fragment_read` in the trail | `still_running` at about 60 s - RECORD the words |
| NH13 | Three calls, each clicked 70-90 s after its prompt: one end, the other end, the first end again; then NH9 once more | the three points; the trail | first and third the same, 5000 mm from the second; none says *ran out of time*, *a loop that never ends* or *still working*; three successful runs | any of those words |
| NH14 | `C fragment pick-on-screen`; leave the prompt about six minutes, then Esc. Then Changes ON in Heron's Settings, `C fragment pick-on-screen --write`, then Changes OFF | the replies | at about six minutes `awaiting_click` - never Keep or Discard's words; Revit stays in pick mode until Esc. With `--write`: refused `waits_on_change_path`, no prompt. RECORD both | any prompt on the `--write` run |

**What would make the card PROVEN** ([D-30](../decisions/D-30.md)): NH1 with both legs holding, drafted and
signed by a person. NH2 to NH7 are the cases a batch cannot judge and are read by eye. NH9 and NH12 to NH14
measure the wait Q-86 is about and do not hold the proof up.

**Run 2026-12-05 evening, Revit 2024 (session 9636, scratch "S1205 Blank", "L1 - Architectural" in front), the owner at Revit.** NH1 positive and NH2 (Esc) as one `validate`: the click came back `clicked 1`, `pointMm` *"5885, 3900, 0"*, waited 12.6 s; the Esc `cancelled true`, `clicked 0`, `pointMm` empty, *"The modeller cancelled the pick ..."*. **NH3:** across the runs every answer followed its click - *"5885, 3885, 0"*, *"115, 3885, 0"*, *"100, 115, 0"*, *"5885, 3900, 0"*, never a point handed back twice. **NH12 in part:** the first click came 93.5 s after its prompt, past the 60 s operation timeout, and the point came back (`waitedSeconds` 93.5). Signed by Ajmal PS on his standing word; `pick-on-screen` PROVEN. NH5, NH5b, NH6, NH7, NH9 to NH11, NH13, NH14 not run.

### Ready to run (2026-12-09)

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #908.

**Model for every item:** a saved scratch copy, Revit 2024 - "Heron Pick Test" arranged as NH0 (a 5000 mm model
line in "Level 1", "Wall Schedule", "{3D}" with no work plane, Endpoints snap on). Every command is run from the
Heron folder with `HERON_CLIENT_ID=heron-pc`, `--session <pid>` when two Revits are open, and `< /dev/null`.
`pick-on-screen` is PROVEN, so `batch-prove` says ALREADY for it - each item is a hand command or the chat.
The card changes nothing: the model must read the same after every item.

- **NH1 negative - a schedule in front.** "Wall Schedule" in front, then
  `python mcp/client/heron_bridge_client.py fragment pick-on-screen`. Click nothing.
  Look at: the answer, and Revit's status bar.
  Pass: no "Heron: click the point" prompt; `clicked 0`, `pointMm` empty, `refused` names "Wall Schedule" as a schedule.
  Fail: a prompt appears, or a point comes back.
- **NH5 - a view with no work plane.** "{3D}" in front, the same command.
  Pass: `refused` holds Revit's own refusal and the advice to set a work plane; `clicked 0`.
  Fail: Revit takes a click - then write down which plane `findings` names (the card's words are then wrong).
- **NH5b - the model behind.** Open a second project and leave it in front;
  `python mcp/client/heron_bridge_client.py fragment --in "Heron Pick Test" pick-on-screen`.
  Pass: refused "This model is not the one in front in Revit ..."; no prompt. Fail: a prompt in either model.
- **NH6 - the handover.** Run NH3 again (two calls, one click on each end of the line), then
  `python mcp/client/heron_bridge_client.py fragment place-family-instances --write --set "points=<point 1>; <point 2>" --set "symbol=<OWNER: a loaded furniture type, Family : Type>" --set "level=Level 1"` (no `--apply`).
  Pass: `placed 2`, one on each end of the line, then rolled back - the points used exactly as typed. Fail: placed elsewhere, or anything kept.
- **NH7 - the second route.** Select the line, ask the chat "where is this line" (`REPORT_LOCATION`), and measure the
  two ends with Revit's Measure Between Two References.
  Pass: the two ends match NH3's two points; Measure reads 5000. Fail: any point differs beyond the snap.
- **NH9 - a click at about 55 s.** "Level 1" in front, the same command; click one end about 55 s after sending it.
  Pass: the point comes back, `waitedSeconds` about 55. Fail: told the job ran out of time - write down the words.
- **NH10 - from the chat.** In a Heron chat on the scratch project, "Level 1" in front, type:
  "I will click the point in Revit". Click one end. Then the same sentence again, and press Esc.
  Pass: the chat finds `PICK_ON_SCREEN`, says Revit waits several minutes, gives the point; after Esc it says the
  pick was cancelled and does not ask Revit again by itself. Where progress shows, it reads
  "Waiting for you to click in Revit - N s so far". Fail: a change path, a retry after Esc, or "Waiting for Revit".
- **NH11 - two more releases.** NH1 (both legs) and NH2 (Esc) on Revit 2020 and on the newest release installed,
  each on its own saved scratch project arranged as NH0.
  Pass: the same answers as on 2024. Fail: any other answer - write down the release and the words.
- **NH12 (the rest) - a click at about 90 s.** The same command; wait about 90 s, then click.
  Look at: the answer, Heron's banner while Revit waits, and this month's `audit-YYYYMM.jsonl` in Heron's log folder.
  Pass: the point comes back, `waitedSeconds` about 90; never "still working" or "ran out of time"; no banner over
  the view while waiting; one successful `run_fragment_read` of `pick-on-screen` in the trail.
  Fail: any of those words, or no line in the trail.
- **NH13 - three slow clicks.** Three calls in a row, each clicked 70-90 s after its prompt: one end, the other end,
  the first end again. Then NH9 once more.
  Pass: three points, the first and third the same and 5000 mm from the second; no "ran out of time", "a loop
  that never ends" or "still working"; three successful runs in the trail. Fail: any of those.
- **NH14 - past the longer wait, and the change path.** The same command; leave the prompt about six minutes
  (operation timeout plus ask timeout), then press Esc. Then turn Changes on in Heron's Settings, run the same
  command with `--write` (no `--apply`), and turn Changes off again.
  Pass: at about six minutes the command is told `awaiting_click` (press Esc and ask again), never Keep or Discard's
  words; Revit stays in pick mode until Esc. With `--write`: refused `waits_on_change_path` before any prompt.
  Fail: Keep/Discard words, Revit leaves pick mode by itself, or a prompt on the `--write` run.
