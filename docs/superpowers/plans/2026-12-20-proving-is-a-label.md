# Proving is a label, not a lock - Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A fragment of any status may keep a change; an unproven or stale one keeps only behind Revit's Keep or Discard box; PROVEN and the signature stay as labels.

**Architecture:** One client helper decides the apply mode from `proof_status` (`"true"` for a PROVEN card whose proof stands, `"ask"` otherwise). `unproven_refusal` shrinks to what still cannot be kept. `cmd_fragment` and `revit_change` (single and server-built jobs) send the helper's mode. The add-in is unchanged: `"ask"` already forces the box, the saved-and-in-front checks and D-197.

**Tech Stack:** Python (mcp/client, mcp/server, brain), the repo's own test runner (`python tests/<file>.py`, all via `python brain/heron_unit_test.py`), Markdown docs.

**Spec:** `docs/superpowers/specs/2026-12-20-proving-is-a-label-design.md`

## Global Constraints

- No C# change; no file under `revit/` or `platform/` is edited.
- No card's `heron-status` changes; no `proof:` block is written.
- D-246 is written `Status: Proposed`; the owner reads it back before merge.
- An unproven card whose risk is not `MODIFY` (or whose risk is unreadable) is still refused, nothing sent.
- A status that could not be read is still refused ("could not tell" is not "proven").
- Short path (`RUNNABLE_UNASKED`, `_runs_as_matched`) and QA checklist PROVEN filter are unchanged.
- Tests that asserted the D-117 refusal are rewritten to assert D-246, never deleted.
- Every count in prose is derived, never typed (`check-docs.py`).

## Review Focus

1. A PROVEN card whose code moved (stale) is sent `"ask"`, not `"true"` - test in Task 1.
2. A card that says PROVEN with no proof block (row 5b-1154) is sent `"ask"` - test in Task 1.
3. A server-built job with one unproven step among proven ones is sent `"ask"` for the whole group - test in Task 2.
4. A dry run of a DRAFT is no longer refused (it keeps nothing) - test in Task 2.
5. A DRAFT declared PUBLISH or ADMIN is still refused with a reason naming D-246 - test in Task 1.

---

### Task 1: The client decides the apply mode

**Files:**
- Modify: `mcp/client/heron_bridge_client.py` (`KEEPABLE_STATUSES` comment, `unproven_refusal`, new `keep_mode`, `cmd_fragment` around `:2638` and `:2719`)
- Test: `tests/test_admin_publish.py` (`article_11`, `no_proof_at_all`, `held_on_purpose`), `tests/test_proof_build.py`, `tests/test_proof_scope.py`, `tests/test_command_line_code_values.py`

**Interfaces:**
- Produces: `keep_mode(found: dict | None) -> str` - `"true"` when `found["status"] in KEEPABLE_STATUSES and not found["stale"]`, else `"ask"`.
- Produces: `unproven_refusal(what: str, found: dict | None) -> str | None` - a refusal only when `found is None`, or the card is not keepable (non-keepable status or stale) and `found["risk"] != ONCE_RISK`. Otherwise `None`.

- [ ] Step 1: In `article_11`, assert: DRAFT/MODIFY -> `unproven_refusal is None` and `keep_mode == "ask"`; PROVEN fresh -> `None`, `"true"`; PROVEN stale/MODIFY -> `None`, `"ask"`; PROVEN no proof (5b-1154)/MODIFY -> `None`, `"ask"`; DRAFT/PUBLISH -> refusal containing `"D-246"`; `found=None` -> refusal containing `"could not be read"`. `no_proof_at_all` and `held_on_purpose` assert `keep_mode == "ask"` and no refusal for MODIFY.
- [ ] Step 2: `python tests/test_admin_publish.py` - expect FAIL (`keep_mode` undefined).
- [ ] Step 3: Implement `keep_mode`; cut `unproven_refusal` to the two refusals above (non-MODIFY wording: Revit's Keep or Discard box cannot take back a file or a command, so it waits for its proof - D-246). Rewrite both docstrings to D-246. In `cmd_fragment`, `args["apply"] = keep_mode(proof_of(name))` when writing and applying; keep the refusal call before it.
- [ ] Step 4: Run the four test files - PASS.
- [ ] Step 5: Commit.

### Task 2: revit_change sends the mode, for one step and for a job

**Files:**
- Modify: `mcp/server/heron_mcp_server.py` (`_gate_steps` `:1664-1704`, `revit_change` `:1914-1933`, args `:2049`, comments `:2311-2320`, `:3368-3391`)
- Test: `tests/test_mcp_serves.py` (`:2409`, `:2529`), `tests/test_read_door.py` (section 9), `tests/test_change_reporting.py` (`:185-205`, `:389`), `tests/test_outcome_line.py` (`:2192-2250`)

**Interfaces:**
- Consumes: `bridge.keep_mode`, `bridge.unproven_refusal` (Task 1).
- Produces: `_gate_steps(root, steps, dry_run) -> (specs, operation, refusal, unproven: bool)` - `unproven` True when any step's `keep_mode` is `"ask"`.

- [ ] Step 1: Rewrite the D-117 asserts: a DRAFT MODIFY write is sent with `"apply": "ask"` (fake bridge records the request); a PROVEN fresh write with `"true"`; a job with one DRAFT step sends `"ask"`; a dry run of a DRAFT is sent with no `apply` and no refusal. `test_change_reporting` finds the new call `bridge.keep_mode(` beside `bridge.unproven_refusal(`.
- [ ] Step 2: Run them - FAIL.
- [ ] Step 3: Implement: `apply = "ask"` if the card's or any step's `keep_mode` is `"ask"`, else `"true"`; refusal only from `unproven_refusal`; skip both on `dry_run`. Comments name D-246.
- [ ] Step 4: Run the four files - PASS.
- [ ] Step 5: Commit.

### Task 3: Wording served to the chat

**Files:**
- Modify: `mcp/server/heron_mcp_server.py` (`revit_change` docstring `:1741-1758` and `:1798-1802`; hand-backs `:1585-1612`, `:6244-6254`, `:6332-6341`, `:6414-6420`; `_how_it_runs` `held`), `mcp/server/heron_server_core.py:512`, `mcp/server/heron_failure.py:374-384`, `tools/generate-tool-catalogue.py:42-46,258-268`, `brain/heron_sheet_list.py:899-981`, the generated catalogue it writes
- Test: `tests/test_mcp_serves.py` (`:2190`, `:4048`), `tests/test_tool_catalogue.py:157`, `tests/test_sheet_list.py:336-361`, `tests/test_tool_sizes.py:131`

- [ ] Step 1: Tests expect "asked in Revit's Keep or Discard box (D-246)" where they expected "refuses ... until it is proved (D-117)"; `test_tool_sizes` expects "D-246" in the `revit_change` docstring instead of "Article 11"; sheet-list hands back `revit_change` for a DRAFT CREATE_SHEETS.
- [ ] Step 2: Run - FAIL.
- [ ] Step 3: Reword; keep the docstring within its budget (`python mcp/server/heron_tools.py --sizes`).
- [ ] Step 4: Run, regenerate the catalogue - PASS.
- [ ] Step 5: Commit.

### Task 4: The rulebook and every chat's instructions

**Files:**
- Create: `docs/decisions/D-246.md`
- Modify: `docs/DECISIONS.md` (index row + summary), `HERON_CONSTITUTION.md` (Articles 9 `:85`, 11 `:93-104`, 13 `:136`, Enforcement row `:220`, amendment line), `docs/14-golden-rules.md` (rule 18 row + text), `README.md:180,189`, `SECURITY.md:58-70`, `docs/guide/safety.md`, `docs/guide/what-is-proven.md`, `brain/README.md`, `AGENTS.md`, `.claude/agents/heron-fragment-author.md`, `.claude/skills/fragment-proving/SKILL.md`, `.claude/skills/heron-guard/SKILL.md` (the "D-117 checks before anything is kept" line), `brain/instructions/host.chat.yaml` (ask first; fresh-file test)
- Test: `python tools/check-docs.py`, `python tools/check-decision-titles.py`, `python tools/check-decision-sources.py`, `tests/test_instructions*.py` if present

- [ ] Step 1: Write D-246: Proposed; supersedes D-117 (the keep gate) and widens D-119 (one run -> every run of an unproven MODIFY card, from `revit_change` and the command line); keeps D-30 (what PROVEN means, the signature), D-121, D-126, D-142, D-197; compensating control = the forced Keep or Discard box; the ask-first and fresh-file rules; non-goals as in the spec; PR 2 named as owed.
- [ ] Step 2: Edit each file to say the same; the host instructions get two short lines within their budget.
- [ ] Step 3: Run the doc gates - PASS.
- [ ] Step 4: Commit.

### Task 5: Every gate, then the pull request

- [ ] Step 1: `python tools/check-change.py --intent "proving is a label, not a lock (D-246)" --area mcp --risk high`
- [ ] Step 2: The four gates, `git diff --check`, `python brain/heron_unit_test.py`, the other nine CI checks per `heron-ship`.
- [ ] Step 3: Push the branch; open the PR as draft-for-review, D-246 text quoted for the owner's read-back; record PR 2 ("PROVEN by use") as a register row + issue via `heron-issue-recorder`.
