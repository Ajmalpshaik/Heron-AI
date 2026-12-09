# Needs checking — Group X

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group X — the SKILLS, and the one thing only the PC can answer — 2026-09-19

**Tracked as GitHub issue [#975](https://github.com/Ajmalpshaik/Heron-AI/issues/975) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**THIS WAS WRITTEN AS GROUP V, THEN W, AND IS X. THE REASON IS THE ROW BELOW IT.** A brief asked
for a "Group V" on 2026-09-19 when none existed — the thirteen it was after are
**[Group I2](group-i.md#i2--the-model-has-not-got-it-13)** — so this session took the free letter. Another
session took the same free letter the same afternoon for a larger sort, merged first, and keeps it.
Same hazard as the row numbers, one namespace along.

**Ten skills have been DRAFT since Step 14 and nothing could say why.**
[`tools/prove-skill.py`](../../tools/prove-skill.py) now asks, and measures every half that a machine
with no Revit can measure. It reports **BLOCKED 2, CROSSING 1, NOT UNDERSTOOD 6, UNDERSTOOD 1** —
and **it cannot print PROVEN**, because a skill is proved when a model has answered.
[`tests/test_skill_proving.py`](../../tests/test_skill_proving.py) pins that by reading the verdict
function's own returns.

**Everything below is what is left, and every row of it needs the PC.**

| | What to run, and what it would settle |
|---|---|
| **X1** | **The ten job files.** `tools/jobs/skills/<skill>-model-half.yaml`, one per skill, in `tools/jobs/example.yaml`'s shape, steps in an order that composes and `keep-chain: true` exactly where a need can only come down the chain. `python tools/batch-prove.py <file> --dry-run` first. **Read each header before running it** — it says how many of its own steps `batch-prove` will refuse as `ALREADY`, which for seven of the ten is all of them |
| **X2** | **And that refusal is the finding, not a fault — [row 141](../FRAGMENT-ISSUES.md).** `batch-prove` refuses **32 of the 37 steps**, correctly: each capability's own model half is already evidenced. What is NOT evidenced is the **composition**, and nothing in this repository can run one. `prove` in `mcp/client/heron_bridge_client.py` does run a chain — first fragment resets it, the rest continue, one lease — but calls `run_fragment_read` only, so the four MODIFY skills have no chain runner at all, and it judges nothing: no negative case, no draft, no signature. **Chain, write, judgement — no one runner has all three.** Each job file carries the `prove` command line for its own chain, which is as far as today's tooling reaches |
| **X3** | **Two skills need a hand on the mouse before their batch runs.** `check-connectivity` and `trace-system` both go through `trace-connectivity`, whose `start` is one PARTICULAR element. Select it in Revit and type `selected` in the blank — the add-in refuses if none or several are selected, so the batch has to be arranged around that one pick |
| **X4** | **`trace-system` cannot run its own plan at all — [row 142](../FRAGMENT-ISSUES.md).** It declares `REPORT_FINDINGS`, and neither `filter-elements-by-id` nor `trace-connectivity` provides the `findings` that fragment needs. Two plausible repairs, both the owner's, neither guessed at. **No Revit needed to decide it; a Revit needed to prove whichever is chosen** |
| **X5** | **The routing half is a RECORDING and will go stale.** `tools/jobs/skills/routing-2026-09-19.json` is what `prove-skill.py --routing-from` and the skill catalogue both read. Re-take it with `python tools/prove-skill.py --routing-to tools/jobs/skills/routing-<date>.json` — about twenty-five minutes for forty-three sentences — and **compare the index fingerprint before comparing any count** ([row 116](../FRAGMENT-ISSUES.md)). It needs no Revit, only time. **SINCE 2026-09-19 IT NO LONGER GOES STALE IN SILENCE** ([row 152](../FRAGMENT-ISSUES.md)): `ROUTING.words_moved()` compares the recording's PHRASES against the skills' own utterances - which needs no store, so it holds in CI - and a skill whose words have moved is `OUT OF DATE` on the page and in the tool, never `UNDERSTOOD`. **That does not re-take it**: what the check buys is that nobody reads a stale count as a clean one. The fingerprint still answers a different question - WHICH LIBRARY was asked. **RE-TAKEN 2026-09-19** as `routing-2026-09-19b.json`, and the comparison is worth keeping: the two stores' md5 **differ** and **not one of the 43 answers moved**, so the fingerprint is a poor test of whether a recording is still true ([row 152](../FRAGMENT-ISSUES.md)). The new one also carries what the RETRIEVER said about each answer ([row 157](../FRAGMENT-ISSUES.md)) - **24 of 43 sentences carry a complaint, 12 of them among the 24 that reach** |

### What is NOT waiting on the PC, and is waiting on a person

Three findings are one-line edits in `brain/fragments/`, which the session that found them was told
not to touch. They need no Revit at all — only whoever owns those files.

- **[Row 146](../FRAGMENT-ISSUES.md)** — seven sentences with an owner named per sentence. The repair
  is [row 116](../FRAGMENT-ISSUES.md)'s *declaring, not demoting*: one line added to one `utterances:`
  block, after which identity fires before ranking runs.
- **[Row 134](../FRAGMENT-ISSUES.md)** — *"change the insulation thickness"* is the dangerous one.
  `set-compound-layer-width` edits a wall, floor, roof or ceiling **TYPE**; `set-mep-insulation`
  edits what was handed in. A modeller means the pipe.
- **[Row 140](../FRAGMENT-ISSUES.md)** — four declarations in three skills name a capability that
  outranks the skill's own risk. **The obvious repair is the one that must not be taken**: raising
  the skill's risk removes it from `check-skill-routing.py`'s `ASKS_A_QUESTION`, and its crossings
  stop being reported.

**And four of [row 146](../FRAGMENT-ISSUES.md)'s crossings cannot be repaired by anybody's edit**,
because nothing in the library reads the thing: an MEP element's size, which workset an element is
on, an insulation thickness, and a view's scale. Those are fragments somebody has to write, and then
a Revit to prove them.

> **THE NUMBER COLLIDED TWICE MORE WHILE THIS WAS BEING WRITTEN, AND THEN THE LETTER DID.** This
> session's row was 147 against [PR #200](https://github.com/Ajmalpshaik/Heron-AI/pull/200), then 148
> against [PR #198](https://github.com/Ajmalpshaik/Heron-AI/pull/198), and is **150**; #198's own
> [row 149](../FRAGMENT-ISSUES.md) counts the same hazard four times in one day from the other side.
> Then this group, written as V, met a larger Group V from #198 - and its Group W as well, so it is X.
> [U4](group-u.md#group-u--a-review-found-six-things-in-group-ts-own-work-and-all-six-held) records it happening
> to row 118. **Nothing sees an in-flight branch**, so no local tool can prevent it, and announcing a
> number is only half a fix — it does not help when two sessions announce at the same hour. What
> actually held every time: **keep both, renumber the later one, and check for duplicates
> afterwards** — no row and no group has been lost yet.
**BUILT 2026-09-20, AND IT WAS SMALLER THAN THIS GROUP EXPECTED.** The judging
half already existed and nothing had ever produced one - see
[row 156](../FRAGMENT-ISSUES.md). `validate --vary NAME=a,b,c --vary-field FIELD`
is the running half, demonstrated end to end on `test projject` against
`filter-elements-by-category`: `Ducts 8`, `Pipes 2`, `Air Terminals 0`,
`Walls 28`, and `heron_validate draft` wrote a proper D-53 negative case from it.

**THE THREE FRAGMENTS ARE STILL NOT PROVED**, and that is the honest state: the
machinery exists, and each of them still needs an arrangement, a model and a
signature. What has changed is that they are now *provable*, which they were
not. Whoever takes them needs an input each answer genuinely depends on:

| fragment | what to vary | why that one |
|---|---|---|
| `trace-connectivity` | the `start` element | `reached` is seeded with it, so nothing else moves the answer - `elements` only feeds the GEOMETRIC route |
| `report-findings` | `whatWasChecked` / the checked set | its result is prose, so the tracked field has to be the sentence, and the sentence must differ per input |
| `describe-blank-parameters` | `parameterName` | its record already shows the shape - `blank 22, absent 0` against `blank 0, absent 22` - which is a tracking set nobody could record |

## Ready to run (2026-12-09)

*Written in a cloud session with no Revit; nothing was run. Nothing above is struck.*

**Read first, found on `main` 2026-12-09:** the chain runner X2 says is missing now exists -
`tools/run-skill.py` runs a skill's plan whole, both legs, and drafts a proof for a person to sign
(fragment-proving skill, *Proving a SKILL*). One plan job is on `main`: `tools/jobs/skills/count-elements-plan.yaml`.
**X4's repair was chosen:** `brain/skills/trace-system.yaml` lines 134-136 - REPORT_FINDINGS removed, the
owner's answer 2026-12-03 on issue #959. **X5 was re-taken** as `tools/jobs/skills/routing-2026-12-03.json`
(taken 2026-12-03T15:01Z, 760 fragments). The owner decides whether X4 and X5 are struck on that evidence.

- **X1 / X2 - the model halves and the one plan.** Every `tools/jobs/skills/*-model-half.yaml` dry-runs
  **REFUSED** today: each still carries `FILL IN` values (category, view, level) nobody has typed. On the PC,
  with a scratch model open:
  1. `python tools/run-skill.py tools/jobs/skills/count-elements-plan.yaml --dry-run` - REFUSED until
     `levelId` (values and negative_values) is typed: a level with the category for the positive, one with
     none for the negative.
  2. Type them, run it without `--dry-run`. **PASS:** both legs run to the last step and a draft is written;
     then `python brain/heron_plan_proof.py accept count-elements --by "Your Name"`. **FAIL:** a leg that
     stops (NEGATIVE DID NOT RUN), or the negative counting anything.
  3. For each other skill, type the model's values into its model-half file and
     `python tools/batch-prove.py tools/jobs/skills/<skill>-model-half.yaml --dry-run`; most steps will say
     `ALREADY` - that is X2's finding, not a fault.
- **X3 - one pick (`check-connectivity`, `trace-system`).** In Revit select ONE pipe or duct of a connected
  run, then run the skill's model half with `start: selected`. **PASS:** the walk starts from that element.
  **FAIL:** refused for none or several selected - re-pick exactly one.
- **X4 - nothing to run** unless the owner rejects the repair above; then a plan job for `trace-system`.
- **X5 - no Revit.** Only if the owner wants a fresh one:
  `python tools/prove-skill.py --routing-to tools/jobs/skills/routing-2026-12-09.json` (about 25 minutes);
  compare the index fingerprint before any count. **PASS:** no skill reads `OUT OF DATE`.

### Ready to run (2026-12-09)

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue [#909](https://github.com/Ajmalpshaik/Heron-AI/issues/909). Both checks are on the owner's PC; neither has a NEEDS-CHECKING row of its own, so they are kept here, beside row 146.

**Row 146, Revit half - `READ_ELEMENT_PARAMETERS` (PROVEN v8) finds Insulation Thickness on a real duct.** Any Revit release on the owner's PC, a saved scratch copy of a model with at least one duct that carries duct insulation (P1102 MEP or Snowdon Towers Sample HVAC, if one there is insulated - check first in Properties).
1. In Revit, select ONE insulated duct. Note the value Properties shows under *Insulation Thickness*.
2. Type in the chat: *"what is the insulation thickness of this duct"*
3. Then select one duct with NO insulation and type the same sentence.
- Look at: the reply's tool (it should be `READ_ELEMENT_PARAMETERS`, a read - no Keep box) and its `findings` line.
- **Pass:** the insulated duct reads the same thickness Properties shows, in the project's units; the bare duct reads blank or absent, not a made-up number. No Keep or Discard box appears.
- **Fail:** a write tool answers (`SET_MEP_INSULATION` or any Keep box), the value differs from Properties, or the parameter is reported absent on the insulated duct. Write the reply's `findings` line down word for word either way.

**Row 5b-233 - a chat's lookup answers from the right knowledge store.** No model needed. The owner's PC, Claude Code opened in the main Heron folder, on branch `main`, up to date.
1. Type in the chat: *"select all ducts"* - and before anything runs, ask: *"show me the full heron_lookup result, including store_drift"*.
2. Look at: the `store_drift` field of the lookup reply.
- **Pass:** `store_drift` is empty (null) on `main` in the main folder - the store and the cards match.
- **Fail:** it names cards missing or extra while the folder is clean on `main`; or the answer offers a tool `revit_change` then refuses as unknown.
- Optional negative, only in a separate worktree, never the main folder (D-189): on a branch that adds one card, the same ask should give a `store_drift` sentence naming that one card and telling you to set `HERON_KNOWLEDGE` to a scratch folder - the shared store must be left alone.

**Row 5b-1518 - the five job methods, from the chat (all DRAFT; issue [#908](https://github.com/Ajmalpshaik/Heron-AI/issues/908)).** No group holds them, and this group is the skills' own. A saved scratch copy, Revit 2024, Ask to Keep ON so every change shows Keep or Discard. One sentence each, in a new Heron chat:
- *"make the plans for every level"* (views-per-level, MODIFY)
- *"set up the rooms"* (room-setup, MODIFY)
- *"run a health audit and clean up"* (health-audit-cleanup, MODIFY)
- *"set up a new project"* (project-setup, ADMIN - the Admin switch on in Settings for this one only)
- *"issue a drawing package"* (issue-drawing-package, PUBLISH - the Publish switch on, output to a scratch folder)
- Look at: the chat finds the method through `heron_method`, asks its questions before any change, runs its steps in order, and reads back at the end.
- **Pass:** each step runs or is refused with its reason named; Discard leaves the model as it was; the closing report matches what Revit shows.
- **Fail:** a step skipped without a word, a change with no Keep box, or a report that disagrees with the model - write down the method, the step and the words.

**Row 5b-1561 - a reply flagged as an MCP error (issue [#908](https://github.com/Ajmalpshaik/Heron-AI/issues/908)). BLOCKED, not ready.** No Heron tool sets `isError` on purpose (`mcp/server/heron_server_core.py`: *"NEVER isError"*). The only flagged reply is the SDK's own, for a tool that raises before its request leaves, and nothing on the PC triggers that on demand. Before it can run, the owner decides whether a small throw-away test server in `%TEMP%\heron-work` that answers text with `isError` set may be built. Then, in a real chat: does the model see the text, and does the host call again?

**Row 5b-289 - the archway split (issue [#907](https://github.com/Ajmalpshaik/Heron-AI/issues/907)).** No group holds it; the hand check was in the note of `tools/jobs/create-room-separation-lines-project2-2026-10-09.yaml`. Revit 2024, a saved test copy of *Project2*, never the owner's file. `CREATE_ROOM_SEPARATION_LINES` is PROVEN v2, so its job file says ALREADY; this is a chat check with Ask to Keep ON. OWNER: read the two jamb points of the 900 mm kitchen-living opening off the plan, in mm.
1. Type: *"Draw a room separation line in FloorPlan: Level 1 from <x1,y1,0> to <x2,y2,0>."* Press **Keep**.
2. Type: *"Place a room at <a point in the half that has no room>"*. Press **Keep**.
3. Type the first sentence again with *"as a space separation line"*, and check the room schedule.
- **Pass:** the kitchen and living room are two rooms, each with its own area; the space line leaves the room schedule unchanged. Undo after each.
- **Fail:** one room still covers both, or a room changes because of the space line.

**Row 36 - may a schedule take a plan's name? (issue [#907](https://github.com/Ajmalpshaik/Heron-AI/issues/907)).** No group holds it. Revit 2024 (or 2020), a saved scratch copy; note the exact name of one floor plan (for example *1 - Mech*). `CREATE_SCHEDULE` v4 is PROVEN; one applied run, Ask to Keep ON.
1. Type: *"Make a sheet list called '<the floor plan's exact name>'."* Press **Keep**.
2. Look in the Project Browser and at the reply's findings.
- **Answer A:** two views now carry that name and no finding says *"already the name of another view"* - the catch at `brain/fragments/create-schedule/impl/any/fragment.cs:350` cannot fire for a plan's name; record that on row 36.
- **Answer B:** the schedule kept Revit's own name and the finding says so - the catch works.
- Either way, one Undo removes the schedule. Fail: more than one Undo is needed, or the reply's name differs from the Project Browser.
