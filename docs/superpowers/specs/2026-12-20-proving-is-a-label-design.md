# Proving is a label, not a lock - design

**Date:** 2026-12-20 · **Owner:** Ajmal PS · **Decision:** D-246 (proposed) · **Status:** design agreed with
the owner on a voice call, 2026-12-20; D-246's text is read back to him before the pull request merges.

## Intent - in the owner's words

Today a tool (fragment) that is new, or that changed because a mistake was found in the middle of a job,
cannot keep a change in the model until it is proved, signed, put in a pull request and merged. The owner
waits half an hour or more each time. He wants that stage gone: a fixed or new tool is tested in a fresh
file, then used on his job at once, and the pull request follows in the background for him to merge.
Heron's other safety checks already cover the risk. PROVEN and the signature **stay as a label**, so a new
person can see what is proven - the label never stops work. Before fixing or making a tool, the AI **asks
him first**, in one line.

## Goals

1. A fragment of any status may keep a change from `revit_change` and from `fragment --write --apply`.
2. A fragment that is not PROVEN, or whose proof its code has moved past, always keeps **behind Revit's
   Keep or Discard box** - the box `try-once` already shows (`"apply": "ask"`, D-119).
3. PROVEN, DRAFT, stale and the signature stay as labels, said in every reply as today.
4. Every chat is told: ask before fixing or making a tool; test a new or fixed tool in a fresh file Heron
   opens (never the modeller's model) before it is used on the modeller's model.
5. The rulebook says so: D-246, Article 11, Golden Rule 18, Articles 9 and 13's mentions of "a DRAFT's one
   run", the Enforcement row.

## Non-goals (this pull request)

- **The automatic "PROVEN by use" label** - a second pull request. Today's proof checker requires a
  negative case and a second route, rejects "model" in a signer's name, and a card that fails it drops out
  of search (`heron_scope.py` store build); and writing a card in the modeller's main Heron folder would
  dirty it and stop its `pull --ff-only`. It needs its own proof kind and its own design.
- The short path that runs a matched phrasing without naming the capability (`RUNNABLE_UNASKED`) stays
  PROVEN-only. A DRAFT is reached by naming it.
- The QA checklist's PROVEN-only reads stay as they are.
- A DRAFT declared PUBLISH, ADMIN or EXECUTE is still refused: Revit's Keep or Discard cannot unwrite a
  file or a command, and `"ask"` exists only on the Modify path (D-119 item 2).
- The add-in (C#) does not change, so no Revit restart and no rebuild for any release.

## Anti-goals

- An unproven change kept with nobody looking while *Ask to Delete* is ON. (With it OFF the owner has
  already chosen D-197: kept unasked, and the reply says nobody looked. Unchanged.)
- A change to the modeller's real job model from a fix nobody tested first.
- A fix built or merged without the owner's yes.

## Approaches considered

| | What | Trade-off | Picked |
|---|---|---|---|
| A | Drop the gate; unproven cards send `"apply": "true"` like proven ones | Simplest, but with *Ask to Keep* off (the default) an untested change is kept unseen | no |
| **B** | **Drop the gate; unproven cards send `"apply": "ask"`** | Reuses D-119's box, saved-model and front-model checks unchanged in the add-in; no C# change. Costs: the model must be saved, and the box's "keep the rest of this job" link does not cover an unproven tool | **yes** |
| C | Keep the gate, make proving faster | Still a wait and a PR before use - what the owner asked to remove | no |

How the fix reaches the job (owner's choice, "C" on the call): the fix is made in its own working copy
(worktree); that copy's command line - `python mcp/client/heron_bridge_client.py fragment <name> --write
--apply` - reads the worktree's card and sends its code, so the fixed tool runs on the job at once. The
pull request opens afterwards; the owner merges; the next session has it.

## What changes

- `mcp/client/heron_bridge_client.py`: `unproven_refusal` refuses only what still cannot be kept - a status
  that could not be read, and an unproven card whose risk is not MODIFY. A new helper says the apply mode:
  `"true"` for a PROVEN card whose proof stands, `"ask"` for everything else. `cmd_fragment` uses it.
- `mcp/server/heron_mcp_server.py`: `revit_change` (one step and a server-built job's steps) uses the same
  helper; its description, the lookup and resolve hand-backs, and their comments stop saying "refused until
  proved" and say "asked in Revit's Keep or Discard box".
- Wording served elsewhere that says the old rule: the tool catalogue generator, the sheet-list hand-back,
  the failure glossary - each reworded, no behaviour beyond the above.
- Tests that asserted the D-117 refusal are rewritten to assert D-246 - kept behind `"ask"` - not deleted.
- `.claude/agents/heron-fragment-author.md`, the host instructions served to every chat, `AGENTS.md`,
  `fragment-proving` skill: the ask-first rule, the fresh-file test, use at once.
- Docs: D-246 record + index row; Constitution Articles 9, 11, 13, Enforcement row and amendment line;
  Golden Rule 18; README and security pages that state the D-117 rule.

## Left to the builder

Exact wording of each reply; which tests need new fixtures; whether `try-once` text points to the new path.

## The owner's own working notes (his memory, not this repo)

Two of his standing notes say "start a defect session at once" and "prove it and open the PR, no asking".
Under D-246 the AI asks first. They are updated only on his yes.
