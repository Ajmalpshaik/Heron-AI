# The gates, one by one: the long cases

Beside [SKILL.md](SKILL.md), moved out of it word for word; a `§` below is a section there. **Read this when
one of the thirteen gates, `check-gaps` or a tool that needs something exits non-zero and SKILL.md's line on
it is not enough**, or before you change what a gate says.

## Where this skill came from, and why its counts are commands

Adapted from `garrytan/gstack`'s `ship` ([31 research](../../../docs/31-research.md)),
which does the same job for a web product: merge the base branch, run the tests, review the diff, bump
the version. **Heron's version is different because Heron's failures are different** — some of its
checks need a compiler, a knowledge store or the whole git history that a container may not have (§5),
and some of its suites cannot run without an optional install (§2). Confusing any of those for a
regression is the mistake this file prevents.

Every number here was **measured, not estimated**, and says the day it was measured. The set measured on
2026-09-09 had four gone stale by the time anyone read them again — which is why the counts below are
commands wherever a command can produce them.

**And it happened a third time, to this file, while that sentence was sitting in it.** On 2026-09-17
two of the counts below still read **163 suites** against a real 199, and one said **three** suites
cannot run here where the table in §2 says four. A rule written down is not a rule kept: the drift
this paragraph exists to warn about went on happening one line under the warning. Both totals are
commands now, and the sentence to hold onto is the register's — **a prose total is a cache with no
invalidation**.

## The change's intent and its evidence (§0)

It compares the diff against the parts the change said it would touch, and names any file that is in
neither those parts nor a part they may depend on. **It refuses to call a change with no evidence a
pass**, so it is run twice: once early to see the scope, once at the end with `--evidence`.

```bash
python tools/change-evidence.py capture --out before.json --tests all   # before
python tools/change-evidence.py capture --out after.json --tests all --against before.json
python tools/check-change.py --intent "..." --area brain --risk low --base origin/main --evidence after.json
```

**Give `--base origin/main` on a branch whose work is committed.** With no `--base` the tool judges
uncommitted files; on a clean tree it falls back to the branch against `origin/main` and says so under
`Scope:` - read that line. A pass whose `Scope:` line says only uncommitted files were looked at, and
none exist, compared no file ([row 5b-2097](../../../docs/fragment-issues/row-5b-2097.md)).

`change-evidence` never changes anything — it measures, compares, and rules `KEEP`, `REVERT` or
**`NO CHANGE MEASURED`**, which is the honest answer for a change whose effect nothing it can see moved.

## The four that must pass (§1)

- **`check-docs`** — broken links, and **every count that can be derived**: open questions, test suites,
  the MCP tool total. It fails on a *stated* number that disagrees with a *derived* one. When it says
  `DRIFT`, the sentence is wrong, not the code. **Since 2026-09-23 it also fails** on a file in `tools/`
  or a skill folder its README never names, and on a control character, double-encoded text or a
  merge-conflict marker in any tracked file — **except** inside a PROVEN fragment's `impl/`, which it
  reports as *waiting* because the fix makes the proof stale. With no git it says that section did
  **not run**, which is not a pass.
- **`check-structure`** — the layering, and the adapter boundary: the Revit vendor namespace only inside
  `revit/` or `tools/`. **It greps file text, so a comment counts.**
  [`heron-guard`](../heron-guard/SKILL.md) now refuses that one at edit time; this still catches
  everything else and anything that reached disk another way.

  **The way this actually fires is a FIXTURE or a COMMENT, four times in one session on 2026-09-15.**
  Writing a `brain/` agent about imported pyRevit code, or about what a clash check would need, the
  natural thing to type is the real namespace — in a demo folder's fake `script.py`, in a test's
  "a .txt that holds code", in a docstring explaining what cannot be done here. Every one was caught and
  every one was the gate being right: the fixture only ever needed *code*, not *Revit* code, and the
  prose can say "the Revit API's own solid-intersection filter" without naming it. Reach for a different
  vendor prefix in fixtures, and describe the API rather than spelling it.
- **`check-metadata`** — every source file's header.
- **`check-package`** — the delivery questions, and it is the only thing in the repository that reads
  `Heron.addin`. An entry class that no longer exists, an assembly the project does not build, or a
  `<ManifestSettings>` element (which **crashes Revit 2025 and older**) all leave every other gate on
  this page green and cost a modeller the whole add-in.

**A fifth is not on that list, and should be**: `python tools/check-dependencies.py`. It exits 1 only
when a **required** package is missing, so it says nothing about your change — it says whether this
machine can run Heron at all. Run it after a fresh clone, after touching `requirements.txt` or
`requirements-optional.txt`, and when a suite fails for a reason that smells like an absent import. A
missing **optional** package exits 0 on purpose: silent degradation is the designed behaviour, and a
checker that failed on one would be arguing with the requirement that allows it.

## The other nine (§1)

**`check-routing` fails a build on its own since 2026-10-09, and needs no store to do it.** A routing
row whose `-> NAME` no fragment's `capability:` line declares exits **1** - the one part of that tool
that is not a ranking, so the rest stays a report. **Since 2026-11-01 so does a LIVE card's row whose
`-> NAME` only a retired (DEPRECATED or ARCHIVED) card declares** - retrieval never offers that card;
point the row at its `superseded-by`, which the failure names. A retired card's own rows are its record
and are not read. **Since 2026-11-20 so does a sentence two LIVE cards both declare** (an identity or
an utterance): the identity table keeps neither, so it reaches neither card by its exact words - keep it
on the card that does the job ([row 5b-473](../../../docs/FRAGMENT-ISSUES.md)). **Since 2026-12-04 so does a
message in the C# of a live card that is not PROVEN naming a retired capability** - a refusal or finding
sending the modeller to a tool Heron never hands out; a PROVEN card's is listed as WAITING, repointed
with that card's next change of C# on the owner's "wait" (rows 5b-1363 and 5b-1365). Change a PROVEN
card's C# and its old names fail your run: repoint them in the same change. `python tools/check-routing.py --targets` gives that
verdict alone, from the files: run it after editing any `fragment.yaml` comment or utterance, because it is not one
of the four and CI would otherwise be first to say. A row knowingly left dangling sits on
`KNOWN_DANGLING` in the tool with its reason - the list is empty today; **repairing one means taking it
off that list in the same change**, or the run fails on the entry that outlived its row. [Row 5b-388](../../../docs/FRAGMENT-ISSUES.md).

**`check-products` was added on 2026-09-21 and had never run anywhere** — not in CI, not in
`check-gaps` — while `platform/heron-products.json` said of itself *"Checked by
tools/check-products.py. Run it after every edit to this file."* It guards the three mistakes nothing
else can see: a **duplicate `addInId`** (*"a LOAD FAILURE, not a warning, and nothing in source ever
looks wrong"*), a **`partOf` typo** (a tick vanishes from the installer with no error), and a **stale
revit list** (the installer *"SILENTLY installed nothing at all on three releases"*).
[Row 5b-77](../../../docs/FRAGMENT-ISSUES.md).

**This was measured the expensive way on 2026-09-21** ([row 5b-70](../../../docs/FRAGMENT-ISSUES.md)):
all four gates green locally, pushed, and `check-routing` exited **2** because a comment edited inside
a `PROVEN` fragment's `impl/` broke D-30's fingerprint. Nothing a contributor is told to run would have
caught it.

**The two with `HERON_KNOWLEDGE` need somewhere to put a knowledge store** and exit **2** saying so
when there is none — an empty folder is enough, and CI makes one. **Set it on Windows too.**
Heron's home answers there (`%USERPROFILE%\.heron`, D-135), but with the ONE store every checkout and every live Heron chat
on the machine reads: until 2026-10-08, when `check-routing` found that store did not hold your
branch's fragments it rebuilt it from your branch, and from then on every other session's
`heron_lookup` named your unmerged fragments ([row 5b-233](../../../docs/FRAGMENT-ISSUES.md), measured
2026-09-27). **From a worktree, or from the MAIN folder with any branch but `main` checked out, both
now refuse, exit 2, whatever the shared store holds**, before opening it, and say to set
`HERON_KNOWLEDGE`; so a 2 there is this, not your change. The
rule is `heron_scope.rebuild_refusal()`, the one the lookup asks before it warms that store; the
main folder on a branch was let through until 2026-10-09. (`check-intrusion` had no guard of its own
until 2026-10-09, and rebuilt on a COUNT; it calls `check-routing`'s guard now, and so do
`score-routing`, `measure-brain`, `measure-routes` and `measure-graph` - and since 2026-10-21
`check-skill-routing`, `prove-skill` when it asks, and `check-risk-crossings --shared`, which asked
nothing and re-indexed the shared store from a worktree's unmerged card,
[row 5b-1288](../../../docs/FRAGMENT-ISSUES.md).) **Whatever it holds** is since 2026-10-21 too: the
guard asked the rule only when the store's rows did not match this tree, so a card changed only in
its words - an utterance, a purpose - passed, and the open re-indexed the shared store from those
words ([row 5b-1289](../../../docs/FRAGMENT-ISSUES.md)). **Point every one of them at a scratch folder
anyway**: from the main folder on `main` they still rebuild the shared store, which every live chat
reads. If a store was rebuilt from a branch before this, put it back from the main checkout on `main`
with `python brain/heron_scope.py --rebuild`.

**`check-decision-titles` needs the whole git history** and exits **2** in a shallow clone, saying so:
it reads what each decision was FIRST written as, and a clone cut short cannot show that. A cloud
session starts from one - measured 2026-09-23, 51 commits - so run `git fetch --unshallow` first. CI's
gates job fetches the whole history for it, and passes `--published HEAD` - on a pull request the merge
commit, so **the branch's own history counts** (issue #1056, option 2, since 2026-11-20). A branch that
renumbers its decision because main took the number - `tools/renumber.py`, §6a - or rewords a title it
wrote, fails its own pull request until the `**Numbering:**` lines are there: the moved decision names the
number it had (renumber.py writes that one), and the decision now under the old number quotes the branch's
title if the branch wrote first. Run it with no flag on the branch, main merged in, and you see what CI
sees. It was `HEAD^1` until then, which let such a branch pass and turned every pull request after it red.

**`check-decision-sources` fails a decision you write Accepted with no link to where the owner said yes**
(since 2026-11-26, [D-206](../../../docs/decisions/D-206.md)). From D-206 on, the `**Accepted:**` line links a pull
request or issue of this repository by its full URL, or the claude.ai session he gave it in; a bare `#N` or a
commit's sha does not count. A yes you heard only in your own chat, with no such link, is written
`**Status:** Proposed` for him or the coordinator to confirm - that passes. D-00 to D-205 are grandfathered;
`--all` reports them. It reads the files only, so it runs anywhere.

## The reports, and the hooks (§3)

**The hooks are not on this page's list of things to run, because nobody runs them** — since
2026-09-23 [`.claude/settings.json`](../../settings.json) runs [`heron-guard`](../heron-guard/SKILL.md)
before every edit and [`heron-session`](../heron-session/SKILL.md) at every session start, before every
prompt, and before a merge or a "ready". If the session-start line says the branch is behind
`origin/main`, bring main in before anything on this page: a gate run on a stale base answers a question nobody asked.
`hook-report.py` is how you find out whether they are firing at all.

`check-revit-gate`'s two large standing hits are **linked documents** (its question 8) and **rollback /
refusal reporting** (question 14) — [`Q-48`](../../../docs/OPEN-QUESTIONS.md) and
[`Q-46`](../../../docs/OPEN-QUESTIONS.md), both answered 2026-09-09: a reader looks inside links when the
modeller asks for it, and naming what was turned down is a rule fired only on an empty answer. The tool
calls each count *a spread*, not a defect list. Question 7 names a short list of fragments handed a view
that still collect from the whole model - each a question for a person. **None of them is new and none
is yours.** **Read the tool's own numbers rather than ones written here**: it said 62 and 59 until
2026-09-21, when they were 67 and 64, because the figures move with every fragment added. Derive
`check-reachable`'s count the same way, for the same reason.

## `check-gaps`, and the two suites that landed in the wrong bucket (§4)

**It exits 0 on a plain container now, and getting there took two fixes rather than an excuse.** This
file used to give the reason for a non-zero exit as *"218 fragments have never met a Revit model"*;
those fragments moved to the **WAITING** bucket, and what was left was two suites landing in
**UNFINISHED** — the bucket that means *somebody could fix this here* — for an absent optional
dependency that nobody here could install into the repository.

Both were the same defect, one layer apart, and both are fixed in the suites rather than in the agents
they test:

| | was | now |
|---|---|---|
| `test_dotnet.py` | **crashed**, `KeyError: 'buildable'`, having indexed `HERON-DEV-NET-006`'s correct `NO_DOTNET` refusal | proves the refusal, names the four claims it leaves unproven, exits 3 |
| `test_served_claims.py` | exited **1**, so `check-gaps` could not tell it from a real failure | exits 3, and says what to install |

**The second one needed `BaseException`, not `ImportError`, and that is not defensive coding.** Measured
on 2026-09-17: `pip install --user mcp` on this image leaves the SDK importable but **panicking** —
`pyo3_runtime.PanicException` out of the distro's `cryptography`, under a missing `_cffi_backend`. An
`except ImportError` catches none of it and the suite dies with a traceback exactly as before.
`pip install --user --upgrade cryptography cffi` clears it, and then both suites run in full and pass.

Its own closing line is the sentence to keep: *"Waiting is not failing — but a waiting item is still
UNPROVEN."* **Read the buckets, not the exit code, and do not report either value as a break.**

> **Read this tool's exit code with `code=$?` on its own line.** `python tools/check-gaps.py | tail -50;
> echo $?` reports **`tail`'s** exit code, which is always 0 — and on 2026-09-12 that turned this very
> section into a claim that the gate passes. Two characters, in the optimistic direction.

## The seven that need something, and what each says (§5)

Not failures. They need a tool, and the error says which.

| | needs | error you will see |
|---|---|---|
| `check-routing.py`, `check-intrusion.py` | a knowledge store | `COULD NOT RUN: no HERON_DATA, no Windows profile and no HERON_KNOWLEDGE`, exit 2 - or, from a worktree or a branch, `NOT RUN: the knowledge store at ... is the SHARED one` (§1) |
| `check-fragments-compile.py`, `check-api-surface.py` | **`dotnet`** | ``NOT RUN - there is no `dotnet` on PATH``, exit 3 |
| `check-compile.py` | **`dotnet`** | `NOT RUN - no .NET SDK on this machine (... 'dotnet')`, exit 3 - it printed `FAIL` and exited **1** until 2026-11-11 ([row 5b-1183](../../../docs/FRAGMENT-ISSUES.md)); an exit 1 from it now means a project does not compile, or a `.csproj` on disk that nothing builds |
| `check-decision-titles.py` | the **whole git history** | `NOT RUN - this clone's history is cut short (shallow)` |
| `batch-prove.py` | **a real Revit**, and the owner | — |

The first two run fine with a store: `export HERON_KNOWLEDGE=/tmp/heron-kb`. The history one runs after
`git fetch --unshallow`.

## What the .NET checks need, and what they showed (§5)

**This section said the middle three "are the owner's PC" until 2026-09-17, and that was WRONG — the
same shape of mistake as §2's "the known three".** They need a .NET SDK, which is one apt package, and
nothing about Windows or Revit. Measured on a plain Linux container that day:

```bash
apt-get update && apt-get install -y dotnet-sdk-10.0     # ~2 minutes
```

| | result |
|---|---|
| `check-compile.py` | **every project on all 8 releases, 2020–2027** - the tool prints the count and the projects by name; this row said **5** until 2026-09-21, when it was **8**, three rows above the one that already says to derive a total for exactly this reason |
| `check-fragments-compile.py` | **every fragment on every release each one claims** - derive the total with `ls brain/fragments \| wc -l`, because this row said 372 for three days after it was 395 |
| `check-api-surface.py` | **every Revit member Heron calls exists in every release** |
| `tests/test_bridge_roundtrip.py` | **passes**, after the one build its own failure message prints |

**Install `dotnet-sdk-10.0`, not 8.0.** 2025–2027 need the WindowsDesktop targets that only 10 carries,
and it builds the older releases too — one package covers the whole span.

**`check-api-surface.py` needed a one-line fix before it would run**, and the reason generalises:
`tools/api-surface/ApiSurface.csproj` targets `net8.0`, so on a machine carrying only the .NET 10
runtime it refused to start — *"You must install or update .NET to run this application … The following
frameworks were found: 10.0.12"*. The machine best set up to build Heron was the one that could not run
the tool that checks it. It now carries `<RollForward>LatestMajor</RollForward>`.

**`check-compile` has a trap worth knowing: it builds 2020–2027 into one folder and the newest wins, so
running it leaves .NET 10 binaries that Revit 2024 refuses.** `deploy-addin.ps1` guards this now rather
than trusting whoever ran it. **That trap is why this matters on the owner's PC and not here** — a
container with no Revit has nothing to break, so the compile gates are cheaper to run here than there.
