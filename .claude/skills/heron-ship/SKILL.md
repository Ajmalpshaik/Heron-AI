---
name: heron-ship
description: What to run before pushing Heron, in what order, and which failures are the machine rather than the change. Use before any commit or push, when a gate or test fails and it is not obvious whether the change caused it, or when asked whether the work is ready. Covers stating the change's intent and capturing its before/after evidence, the four gates you run before pushing and the thirteen CI actually decides on, the reports whose findings are questions, how to measure what a card's routing words moved - main against the branch on a named backend, the checker whose exit code follows the unfinished list, the seven checks that need something this container has not got - a tool, a store or the whole git history, why no derived count is typed in prose, where a new 5b defect row is written (a file of its own, and its GitHub issue in the same change), and how to resolve a merge conflict in the NEEDS-CHECKING group index or between two branches that took the same id.
allowed-tools:
  - Bash
  - Read
---

# Before you push

**The rule this skill exists for:** *a check that has to be remembered is a check that is skipped on the
day it matters.* Every tool below is documented one at a time in
[`tools/README.md`](../../../tools/README.md). **What was written nowhere is which to run, in what
order, and — the part that costs an hour when it is missing — which failures mean the machine rather
than the change.**

**This page is the order and the rules. The long cases stand beside it, word for word**, each to be read when
its own line says so: [gates.md](gates.md) · [tests.md](tests.md) · [windows.md](windows.md) ·
[routing-evidence.md](routing-evidence.md) · [registers.md](registers.md) ·
[merge-conflicts.md](merge-conflicts.md). A number in any of them was **measured, not estimated**, and says the
day; a total is a command, because **a prose total is a cache with no invalidation**.

## 0. Say what the change is for, before you run anything

```bash
python tools/check-change.py --intent "one line saying exactly what should change" \
                             --area brain --risk low --base origin/main
```

It names any file in neither those parts nor a part they may depend on, and **refuses to call a change with no
evidence a pass** - so run it once early, and once at the end with `--evidence after.json`, which
`tools/change-evidence.py capture --out before.json --tests all` and then `--against before.json` make. Give
`--base origin/main` on a branch whose work is committed, and read the `Scope:` line
([gates.md](gates.md)). `NO CHANGE MEASURED` is an honest answer.

## 1. The four that must pass

Fast, and they fail loudest. Run these first — a broken link or a missing header is cheaper to fix
before the tests than after.

```bash
python tools/check-docs.py        # ~4 s on a quiet container (2026-09-23); far longer on a busy PC
python tools/check-metadata.py    # ~0.1 s
python tools/check-structure.py   # ~0.2 s
python tools/check-package.py     # ~0.1 s
```

**A non-zero exit from any of these is your change.** They need no environment, no compiler and no
knowledge store.

- **`check-docs`** - broken links, and every count that can be derived. When it says `DRIFT`, the sentence is
  wrong, not the code.
- **`check-structure`** - the layering, and the Revit vendor namespace only inside `revit/` or `tools/`. **It
  greps file text, so a comment or a fixture counts**: use another vendor prefix in fixtures, and describe the
  API rather than spelling it.
- **`check-metadata`** - every source file's header.
- **`check-package`** - the delivery questions; the only reader of `Heron.addin`.

`python tools/check-dependencies.py` is a fifth, about the machine and not the change: run it after a fresh
clone or when a suite fails like an absent import. The long account of each is in [gates.md](gates.md).

### THESE FOUR ARE NOT WHAT DECIDES THE PULL REQUEST. THIRTEEN DO.

`.github/workflows/gates.yml` has a job named **"The gates that must pass"**, and it runs **thirteen**
commands under `bash -e` — so a non-zero exit from **any** of them turns the PR red. The four above
are four of the thirteen. The other nine are:

```bash
python tools/check-signatures.py       # a signature left unused - signed, still DRAFT (a stale proof is only reported)
python tools/check-licence.py          # a licence header, and what may not be redistributed
python tools/check-narrow-errors.py    # an sqlite3.OperationalError handler that swallows without narrowing (D-52)
python tools/check-secrets.py          # a credential shape in a tracked file, or a tracked file .gitignore's Secrets block refuses (D-143)
python tools/check-products.py         # the manifest the installer reads, which nothing compiles
python tools/check-decision-titles.py  # a decision number that stopped meaning its decision
python tools/check-decision-sources.py # an Accepted decision from D-206 on whose yes links nowhere it can be read (D-206)
HERON_KNOWLEDGE=$(mktemp -d) python tools/check-routing.py    # every capability still reachable, and every routing row names one
HERON_KNOWLEDGE=$(mktemp -d) python tools/check-intrusion.py  # one fragment crowding out another
```

**What each failure means, in one line** - the whole of each is in [gates.md](gates.md):

- **`check-routing`** exits 1 when a routing row, or a message in the C# of a live card that is not PROVEN, names a
  capability no live card has, or two live cards declare one sentence. After any `fragment.yaml` edit run
  `python tools/check-routing.py --targets`: it needs no store.
- **Point both `HERON_KNOWLEDGE` ones at a scratch folder, on Windows too.** Without it they exit **2** from a
  worktree or a branch - that is the guard on the store every live chat reads, not your change.
- **`check-decision-titles`** needs the whole history: `git fetch --unshallow` first.
- **`check-decision-sources`**: from D-206 on an Accepted decision links where the owner said yes; a yes with no
  link is written `**Status:** Proposed`.
- **`check-products`** guards the installer's manifest: a duplicate `addInId`, a `partOf` typo, a stale list.

## 2. The tests

```bash
for t in tests/test_*.py; do python "$t" >/dev/null 2>&1 || echo "FAIL $t"; done
```

**Changed a card's words, status or proof? Run `python tools/generate-tool-catalogue.py` and commit
what it wrote** (since 2026-11-22). The Revit tool catalogue under `docs/guide/` is committed for
modellers to read, and `tests/test_tool_catalogue.py` fails while it is behind the cards. Two branches
that both regenerated it conflict there: run the tool again on the merged tree. **A card's status changed?
Run `python tools/sync-method-statuses.py --write` too** (since 2026-12-21): a job method types the status
beside each capability it names ([D-237](../../../docs/decisions/D-237.md)), and the tool puts each right from
its card.

Derive the number — `ls tests/test_*.py | wc -l`. Do not read a pass total here either. What matters is
that the failures **do not share a reason**, because a lump total is how a real regression hides.

**Some cannot run in full without an optional dependency, and they prove nothing either way.**
**TWO INSTALLS COVER ALL OF THEM**, and that is the part worth remembering rather than the list:

| needs | |
|---|---|
| the **MCP SDK** | `pip install --user mcp` |
| a **.NET SDK** | `apt-get update && apt-get install -y dotnet-sdk-10.0` - then `test_bridge_roundtrip.py` wants one build of its test host, and its own message prints the command |

**Which ones wait here is a run, never a list** - and `test_routing_phrases.py` needs no install, so a failure
of it is a finding, very likely a card's words you changed:

```bash
for t in tests/test_*.py; do python "$t" >/dev/null 2>&1; [ $? -eq 3 ] && echo "waiting $t"; done
python brain/heron_unit_test.py     # the sweep CI runs: every suite WAITING here, and why
                                    # not on a Windows PC with Revit open: a chat there sees the test host
```

**A suite that exits 3 is waiting on a dependency; one that exits 1 is a finding, and probably yours** - say so
either way. **Install them rather than excusing them**: both take minutes, and every suite then runs. Before
you call a failure the machine's:

- **It fails only on your operating system** - suspect a path assumption, then the output encoding:
  `PYTHONUTF8=1 python tests/test_x.py >/dev/null 2>&1; echo $?` giving 0 is the encoding, not your change. Fix
  it in the suite - **never in the loop, and never by removing the character** ([windows.md](windows.md)).
- **It talks to 127.0.0.1 on the owner's PC** - a filter there rewrites headers and resets connections. The suite
  asks a bare server first and waits, and **never retries** ([windows.md](windows.md)).
- **It fails in the main folder while CI is green** - look for a session's worktree under `.claude/worktrees/`.
- **The MCP SDK imports but panics** - `pip install --user --upgrade cryptography cffi` ([tests.md](tests.md)).

## 2a. A fix is not proved until its test has been seen to FAIL

Adding a check that passes on the fixed code proves nothing: a check that asserts `True` passes too.
**Run the new checks against the code as it stood** — `git stash push -- <the files you changed>`, run
the suite, `git stash pop` — and read the failures. If none go red, the check is not testing the fix.

**And the check must FAIL, not CRASH.** Written against a name or a signature the old module has not got, it raises,
and one traceback replaces every failure the section had. **So ask before you call** -
`getattr(MODULE, "NEW_NAME", None)`, `FN.__code__.co_argcount` - make the absence itself one clean failure, and
never let it end the section. `text.find(a) < text.find(b)` passes loudest when `a` is gone: check for -1 first.

**Clear `__pycache__` between every break and every restore**: a same-length edit inside one second can be served
the stale bytecode, and a break that produces no red reads as "the suite does not cover this"
([tests.md](tests.md)).

```bash
rm -rf tools/__pycache__ brain/__pycache__      # between every break and every restore
```

## 3. The reports — a finding is a question, not a failure

These **exit 0 whatever they find**. Read them; do not treat a hit as a break.

```bash
python tools/check-reachable.py    # ~0.5 s  built, and no production code calls it
python tools/check-revit-gate.py   # ~1.7 s  the fourteen Revit questions, as a list
python tools/agent-count.py        # ~0.05 s the register reconciles
python tools/hook-report.py        # how often each hook in .claude/settings.json decided, and what it said
```

The hooks run themselves; `hook-report.py` says whether they are firing. If the session-start line says the
branch is behind `origin/main`, bring main in before anything on this page. `check-revit-gate`'s two large
standing hits are a spread, not a defect list ([gates.md](gates.md)).

## 3a. Routing evidence for a card's words - main against the branch

`check-change` says a card whose routing text changed owes `check-routing` and `check-intrusion`. What MOVED,
sentence by sentence, is this - the whole of it, worktree and all, in [routing-evidence.md](routing-evidence.md):

```bash
python tools/score-routing.py --sentences "$WORK/s.yaml" --tree "$WORK/main-wt" --backend lexical --out "$WORK/main.json"
python tools/score-routing.py --sentences "$WORK/s.yaml" --backend lexical --compare "$WORK/main.json"
```

**Freeze the sentences before you edit the card. Name the backend. Every `bad` line is a finding to report:
never reword a sentence to buy it back.** Rough work goes outside Heron's folder, never beside it.

## 4. The one that exits 1 on purpose

```bash
HERON_KNOWLEDGE=/tmp/heron-kb python tools/check-gaps.py
```

**`check-gaps` exits 1 while anything is UNFINISHED, and 0 when everything outstanding is only
WAITING.** Both are the tool working, and the distinction is the whole of it.

*"Waiting is not failing — but a waiting item is still UNPROVEN."* **Read the buckets, not the exit code, and do not
report either value as a break** - and read that code with `code=$?` on its own line: after a pipe you get the
pipe's.

## 5. The seven that need something — and only ONE of them needs the owner's PC

Not failures: exit 2 or 3 with `COULD NOT RUN` or `NOT RUN` and the reason. **A knowledge store**: `check-routing`,
`check-intrusion` - set `HERON_KNOWLEDGE`. **`dotnet`**: `check-fragments-compile`, `check-api-surface`,
`check-compile` - an exit 1 there is a real failure. **The whole git history**: `check-decision-titles`. **A real
Revit and the owner**: `batch-prove`.

**The .NET ones need one apt package, not the owner's PC**: `apt-get update && apt-get install -y
dotnet-sdk-10.0` - 10, not 8, for the WindowsDesktop targets of 2025-2027. **On a PC with Revit,
`check-compile` leaves .NET 10 binaries that Revit 2024 refuses** - redeploy after it ([gates.md](gates.md)).

## 6. Then the branch

- **Never push to `main`.** Work on the session's branch and open a **draft** pull request.
- Rebuilt anything under `revit/`? **Redeploy the add-in**, and check the framework first (§5).
- Changed a count anybody states in prose? `check-docs` already told you. Fix the sentence - and
  the fix is to **take the number out**, not to re-type it (§6a).

## 6a. No typed derived count in prose, where a new row goes, and how to merge the registers

**Never type a count a command can derive** - fragments `PROVEN` / `DRAFT`, the library's total,
`MODIFY` fragments `PROVEN`, fragments carrying the stack guard. Write the sentence without the number
and name the command instead:

```bash
grep -h '^heron-status:' brain/fragments/*/fragment.yaml | sort | uniq -c        # PROVEN / DRAFT / total
```

### Adding a 5b row: a file of its own and its GitHub issue, in three steps

```bash
python tools/next-id.py     # take the 5b `next` it prints - free on main, every branch, every open pull request, every worktree
# write docs/fragment-issues/row-5b-<that number>.md: copy the newest row-5b-*.md, change its number (heading and first cell), its defect and its state
python tools/open-issue.py 5b-<that number> --kind fix --title "..." --happened "..." --expected "..." --create   # or --into N
```

**That is all of the row**: its own file, its issue in the same change, no index line and no other file. The
[`heron-issue-recorder`](../../agents/heron-issue-recorder.md) agent does all three steps. Where GitHub cannot
be reached `open-issue.py` exits 3 and writes nothing - **that is NOT RUN, never a pass**: the row stays `OPEN`
and the pull request lists it under **Issues to open**. A pull request that adds a row carries its issue's
number or that list - **never neither**. **Never append a row to
`docs/fragment-issues/section-5b-rows-401-425.md` again**; one left there is moved by
`tools/split-register.py`. What the file holds, and the repair, is in [registers.md](registers.md).

### The two conflicts that are left, and both are about an id

**Before choosing a group, a 5b row, a `Q-nn` or a `D-nnn`, run `python tools/next-id.py`** and take the `next` it
prints, **never a round number picked to stay clear**. Run it again just before the pull request merges.

- **The group index of `docs/NEEDS-CHECKING.md`: keep BOTH sides, in order** - `BY` before `BZ`. **Never take one
  side**: the dropped group silently leaves the register.
- **Two branches took one number** (an add/add conflict on `row-5b-N.md`): **never resolve that one by keeping
  both rows in the one file, or by taking a side.** `git merge --abort`, then the side merging second runs
  `python tools/renumber.py --from <old> --to <next>` before it merges main. It renames only what this branch
  added, and **never main's own use of the same id**. Do not rewrite the Numbering line it writes.

Read [merge-conflicts.md](merge-conflicts.md) before either.

## What this deliberately does not do

**It does not prove anything works.** Every gate above is a compiler or a text check.
[D-30](../../../docs/DECISIONS.md) needs a real named model, a positive case **and a negative one**, and
a staleness fingerprint — see [`fragment-proving`](../fragment-proving/SKILL.md). **A green board and a
proven fragment are different claims**, and this file only gets you the first.
