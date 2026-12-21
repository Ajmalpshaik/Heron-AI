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

---

## 0. Say what the change is for, before you run anything

```bash
python tools/check-change.py --intent "one line saying exactly what should change" \
                             --area brain --risk low --base origin/main
```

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

**`test_routing_phrases.py` needs no install and waits on nobody since 2026-12-03.** Since D-203
(2026-11-26) Heron has one search, built in, the same on every machine, so the suite runs everywhere and
asks every guard. It exits 3 - WAITING on the owner, not a pass - only while each failure is a guard
recorded open on that search (`OPEN_ON_THE_ONE_SEARCH`, [row 5b-2053](../../../docs/fragment-issues/row-5b-2053.md));
the owner closed the last three as by design that day (`CLOSED_BY_DESIGN`, issue #1440), so the list is
empty and the suite came off CI's not-runnable list. **A failure exits 1 and is a finding**, very likely
a card's words you changed: run it on main's tree before reading it as the machine's - it answers the
same on every machine now. (Until D-203 it asked only the trained embedding model2vec, and exited 3
wherever that was absent.)

**Derive which ones, rather than reading a list here** — the same rule as the suite total four lines
up, and for the same reason it is written twice:

```bash
for t in tests/test_*.py; do python "$t" >/dev/null 2>&1; [ $? -eq 3 ] && echo "waiting $t"; done
python brain/heron_unit_test.py     # the sweep CI runs: every suite WAITING here, and why
```

No search of the suites' text answers this - they say *"could not run"* through `COULD_NOT_RUN`,
`SKIPPED`, `NO_SDK` and a bare `return 3`, so a grep for any one spelling misses most of them. The run
is the answer.

**They exit 3, not 1**, so `check-gaps.py` reports them as waiting rather than failing.

> **This was a table of FOUR named suites until 2026-09-21, and it had been wrong for longer than
> that.** `test_kernel.py`, `test_binding_note.py` and `test_stack_guard.py` each build and run a C#
> test host and each exits 3 without an SDK, and none of the three was ever added — so the sentence
> *"a fourth failure is probably yours"* below could send somebody hunting their own change over a
> missing `dotnet`. It is the third time this file has gone stale in the same way, under a warning
> about going stale in that way, which is why what replaces it is a COMMAND. The two installs above
> do not change when a suite is added; a list of names does.

**The fourth was this list's own missing row, and it cost a session.** `test_dotnet.py` was on nobody's
list and **crashed** with `KeyError: 'buildable'` on any machine with no SDK — because
`HERON-DEV-NET-006` refuses with `NO_DOTNET`, correctly, and the suite indexed that refusal anyway. So
the machine's missing SDK read as a broken repository, and `check-gaps.py` counted it UNFINISHED, which
is the bucket that means *somebody could fix this here*. Nobody could.

Fixed 2026-09-17 in the suite, never in the agent: it now proves the refusal, names the four claims it
is leaving unproven, and exits 3. **CI has an SDK and still proves all eight**, so the
known-**NOT-RUNNABLE** list in `gates.yml` is unchanged and must stay that way. (It was a
known-failure list until row 5b-49 taught the job to tell *could not run* from *failed*; this line
said the old name until 2026-09-21.)

**Install them rather than excusing them.** On 2026-09-15 a session treated all three as unavoidable
on Linux for weeks. They are not: the commands above take a few minutes on a fresh container and
**every suite then passes**. None of them ever needed Windows or Revit. If
a run reports suites waiting on those two installs, the honest next step is to install and re-run, not
to write "the known three".

> **This paragraph said "all 163 suites then pass" until 2026-09-17, when there were 199.** Measured
> 2026-09-12 and left to rot for five days while thirty-six suites were added. The rule it broke is
> four lines up this page — *derive the number, do not read a pass total here* — so the file was
> telling its reader to do the one thing its own prose had stopped doing. **No total is typed here
> now**, and `check-docs` cannot catch the next one: its pattern is `N test suites` and this said
> `N suites`. Widening it would fire on twenty legitimate subset counts elsewhere, so it stays
> narrow and this stays a sentence with no number in it.

Two wrinkles worth not re-discovering:

* `pip install --user mcp` alone leaves the SDK importable but **panicking** on some images —
  `pyo3_runtime.PanicException` out of the distro's `cryptography`. `pip install --user --upgrade
  cryptography cffi` fixes it (§4).
* The .NET SDK is an apt package (`dotnet-sdk-8.0`), but 2025–2027 need the **WindowsDesktop targets**
  that only `dotnet-sdk-10.0` carries — `tools/check-compile.py` says so itself when it skips them, and
  a skip is not a pass. Run `apt-get update` first; a stale index 404s on the .deb.

**CI has both since 2026-11-21, and keeps the main sweep without the SDK on purpose.** The tests job
in `.github/workflows/gates.yml` builds the bridge host with the command `test_bridge_roundtrip.py`
prints, and puts the MCP SDK - `requirements-lock.txt`, pinned and hashed, its Windows-only `pywin32`
left out - into a **venv of its own**. The sweep of every suite still runs on a Python with no SDK, so a
suite that starts needing it fails there rather than passing quietly; the suites that need it are then run
again on the venv, where an exit 3 fails the job. "They drag in native dependencies that break" was
measured that day rather than repeated: the lock installs on Linux from wheels alone, in seconds. The job
still **fails the build if a suite on its not-runnable list runs there after all**, so a suite that
starts running comes off that list in the same change - which is empty since 2026-12-03, when
`test_routing_phrases.py` came off it (row 5b-2053, issue #1440).

**Nothing else should fail on any machine.** `test_graph.py` and `test_reachable.py` were on this list
until 2026-09-12, when both were fixed rather than excused — each had a fixture describing a repository
that had moved on, and neither test's claim changed. `.github/workflows/gates.yml` holds the same list
and the two were removed from it in the same change.

**On Windows the list was WRONG until 2026-09-12, and silently.** `test_context.py` also failed there,
on one check, because it compared a source path against a hardcoded `/` while the value arrives
spelled `brain\fragments\...`. Nothing named it, so the machine showed three failures where this file
promised two. Fixed at the comparison — **on Linux, where the defect cannot appear** — and proved on the
owner's Windows PC on 2026-09-22, when every suite on disk exited 0 with its output redirected:
[NEEDS-CHECKING](../../../docs/NEEDS-CHECKING.md) **A14**, done.

**A failure that is NOT one of the waiting ones is probably yours — check this section first, then say
so either way.** A suite that exits **3** is waiting on a dependency; one that exits **1** is a
finding. If a waiting one starts passing, somebody installed something. If a failure appears only on
your operating system, suspect a path assumption before you suspect your change: that is twice now.
On Windows, suspect the output encoding as well — also twice now, and the subsection below tells it
from your change in one re-run. **And if it fails in the main folder while CI is green, look for a
session's worktree under `.claude/worktrees/`**: each is a whole copy of the repository that git never
lists and a walk of the disk does. Four tools read one as part of this tree until 2026-11-11
([row 5b-1539](../../../docs/FRAGMENT-ISSUES.md)); a walk that starts at the top of the checkout asks
`brain/heron_checkout.py` which folders are another checkout, and a new one should too.

This sentence counted to four until 2026-09-21. It does not count any more, for the reason the block
above gives - **the number changes every time a suite learns to say "could not run", and the exit code
says which kind of failure you are looking at without anybody maintaining a total.**

### On Windows, a suite that dies only when its output is redirected is not your change

**The loop above redirects every suite's output, and so do `check-gaps.py` and `change-evidence.py`.**
On Windows that is the one condition in which Python encodes `print` in the ANSI code page — cp1252 on
the owner's PC, which has no `✅`, `→` or `≥`. A console takes any character, because Python writes to
one through the Unicode console API, and Linux CI is UTF-8, so neither can show it. The suite dies with
`UnicodeEncodeError: 'charmap' codec can't encode character`, exits **1**, and reads exactly like a
regression in whatever you were changing — and every section after the crash never runs, so it cannot
even say how many checks it had.

**Twice so far, and both times the character came out of a document, not out of the suite.**
`test_ingest.py` printed a heading path joined with `→` ([NEEDS-CHECKING](../../../docs/NEEDS-CHECKING.md)
`A14`), and `test_decision_summary.py` quotes cells out of `docs/DECISIONS.md`, one of which carries a
tick.

**One re-run tells the two apart:**

```bash
python tests/test_x.py >/dev/null 2>&1; echo $?                # 1
PYTHONUTF8=1 python tests/test_x.py >/dev/null 2>&1; echo $?   # 0 — the encoding, not your change
```

**Fix it in the suite — never in the loop, and never by removing the character.** Setting `PYTHONUTF8`
for a sweep leaves the crash waiting for the next person who redirects by hand, and a character that
came out of a document comes back with the next arrow, degree sign or line of Arabic. The remedy is the
module-level block `test_ingest.py`, `test_decision_summary.py` and `tools/check-docs.py` already carry:
`sys.stdout` and `sys.stderr` reconfigured with `encoding="utf-8", errors="replace"`. **UTF-8 is what
stops the crash** — the character arrives intact, which is what `check-gaps` expects, since it decodes a
suite's output as UTF-8. `errors="replace"` is for a lone surrogate, the one thing UTF-8 cannot hold.

**The reading side has the same trap, and it is quieter.** A suite that runs a child with `text=True`
and no `encoding=` decodes what the child printed in cp1252 too. On Windows a byte cp1252 has no
character for does not raise: the reader thread dies, `stdout` comes back `None`, and the exit code is
untouched — so the suite fails one step later, on a `None` it did not expect. Pass `encoding="utf-8"`
wherever a suite reads what a child printed. The same `PYTHONUTF8=1` re-run exposes it.

Measured 2026-09-22 on the owner's PC: the same `print` of a tick and an arrow succeeded in a console
and died redirected, both to a file and to `/dev/null`; `test_decision_summary.py` as it stood before its
block exits **1** redirected and **0** with it; and a redirected run of every suite on disk found no other
that dies this way. **It came back on 2026-11-19** in `test_read_back.py` and `test_sheet_list.py`, two
suites written after that sweep without the block (issue #1055) - so a new suite that prints model text
carries the block from its first line.

### On Windows, a suite that talks to 127.0.0.1 may be talking through a filter

**The third Windows cause, after paths and encoding.** On the owner's PC a filtering program stands
between programs and 127.0.0.1 and **rewrites headers** - a `Content-Security-Policy` sent as
`default-src 'none'` arrives as the filter's own - and on the same machine about one connection in
eight resets when the server closes it (the filter's part in that was not separated). A suite with a
real server then dies with `ConnectionResetError [WinError 10054]` or `TimeoutError`, or fails a header
check, at a different place each run, on `main` too
([row 5b-1906](../../../docs/fragment-issues/row-5b-1906.md)). `test_companion.py` asks a bare server
with no Heron code in it first and **waits (exit 3)** on its server sections where that does not come
back whole every time; a new suite with a socket does the same, and never retries - a retried request
that had already been served (a one-time pairing code) fails a check for a reason that is not there.

## 2a. A fix is not proved until its test has been seen to FAIL

Adding a check that passes on the fixed code proves nothing: a check that asserts `True` passes too.
**Run the new checks against the code as it stood** — `git stash push -- <the files you changed>`, run
the suite, `git stash pop` — and read the failures. If none go red, the check is not testing the fix.

This caught a false green on 2026-09-21: an ordering check written as `text.find(a) < text.find(b)`
passed **loudest** when the guard it was checking had been deleted, because `str.find` returns `-1`
for a string that is not there.

### And the check must FAIL, not CRASH

**A check written against a name or a signature the old module may not have will raise instead of
failing**, and one traceback replaces every failure the section had to report — including the sections
after it, which never run at all.

It happened **four times on 2026-09-21 alone**, twice after the lesson had been written down:

| what the check named | what it raised | what was lost |
|---|---|---|
| `PATHS.UNCLASSIFIED` | `AttributeError` | 13 failures became 1 traceback ([5b-85](../../../docs/FRAGMENT-ISSUES.md)) |
| `CLS.JSON_STARTS` | `AttributeError` | 20 became 1 ([5b-88](../../../docs/FRAGMENT-ISSUES.md)) |
| `origin_allowed(a, b)` | `TypeError` | 13, and sections 4–8 never ran ([5b-89](../../../docs/FRAGMENT-ISSUES.md)) |
| `RL.PART` | `AttributeError` | 6, and the same ([5b-90](../../../docs/FRAGMENT-ISSUES.md)) |

**So ask before you call**, and make the absence itself one clean failure:

```python
word = getattr(MODULE, "NEW_NAME", None)
check(word is not None, "the module has a word for this at all")
if word is None:
    word = "whatever the fix will call it"   # so the checks below still RUN and FAIL
```

For a **signature** rather than a name, `FN.__code__.co_argcount` answers without calling, and works
on both Pythons. For a keyword the old function may not take, catch `TypeError` around that one call
and treat it as the failure it is — never let it end the section.

**The rule in one line: a section that cannot run is worth less than a section that fails, because
failures say how many and where, and a traceback says only that something went wrong.**

### And clear `__pycache__` between the break and the restore

A suite that loads a tool with `importlib.util.spec_from_file_location` leaves a `.pyc` behind, and
**CPython validates that cache against the source's mtime at one-second resolution**. So a break and
its restore inside the same second, with the **same file size**, can be served the stale bytecode —
and the run you are reading is not the code on disk.

Measured 2026-09-22 while proving `tests/test_check_intrusion.py` had teeth. The break was
`0.0` → `1.0` in one return, restored by copying the saved file back:

```
tools/__pycache__/check-intrusion.cpython-311.pyc   09:49:36.754
tools/check-intrusion.py                            09:49:36.760
```

Six milliseconds apart, identical length, so the cache was taken as current. The restored run went
**red on the broken behaviour with the correct source on disk**, and `inspect.getsource` printed the
correct source while the loaded function returned the broken answer.

**The dangerous direction is the other one**: a break served stale GOOD bytecode reads as *no red*,
and a break that produces no red is exactly what you would report as "the suite does not cover
this". `git stash push` / `git stash pop` is safer because it changes the file, but a same-length
edit is not safe even then. So:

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

## 3a. Routing evidence for a card's words - main against the branch

`check-change` says a card whose routing text changed owes `check-routing` and `check-intrusion`. Those
say every capability is still reachable; **what moved, sentence by sentence, is
`score-routing.py --sentences`** ([`tools/README.md`](../../../tools/README.md) has every flag). Rows
5b-481, 5b-485 and 5b-510 each built it by hand in a scratch folder; do not build it again.

```bash
WORK="$(mktemp -d)"     # rough work goes outside Heron's folder, never beside it (AGENTS.md); s.yaml goes here
git worktree add --detach "$WORK/main-wt" origin/main
python tools/score-routing.py --sentences "$WORK/s.yaml" --tree "$WORK/main-wt" --backend lexical --out "$WORK/main.json"
python tools/score-routing.py --sentences "$WORK/s.yaml" --backend lexical --compare "$WORK/main.json"
git worktree remove "$WORK/main-wt"
```

- **Freeze the sentences before you edit the card**, each with `want <CAPABILITY>`, `not-a-write` or
  `neutral`. A set written after the edit measures the edit's own words back.
- **Name the backend.** One: `lexical`, the search every PC, the owner's included, and CI share since
  D-203 removed `model` on 2026-11-26 (row 485 measured `+rerank` too, until D-201 removed the
  re-ranker). `--backend model` exits 2. A `--tree` from before D-203 still holds the trained encoder in
  its code, and a `lexical` run turns it off there, so main-against-branch measures one search on both
  sides.
- **The order of a card's utterances moves nothing.** It did while the re-ranker read a card's identity
  and its first eight (D-134, superseded by D-201); the words and nearness routes read them all.
- **A refused run is the point, not a nuisance.** Row 481's "both backends" were not the backends asked
  for, found later. The tool refuses to write, or to compare against, a run whose answers ran on
  another backend.
- **Every `bad` line is a finding to report**, and it exits 0 (D-100). Never reword a sentence to buy it
  back.
- **Trying wordings for an identity?** Build each in full and run `--sentences` on it. The offline
  re-scoring screen (`--identities`) went with the re-ranker it re-scored for (D-201).

## 4. The one that exits 1 on purpose

```bash
HERON_KNOWLEDGE=/tmp/heron-kb python tools/check-gaps.py
```

**`check-gaps` exits 1 while anything is UNFINISHED, and 0 when everything outstanding is only
WAITING.** Both are the tool working, and the distinction is the whole of it.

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

## 5. The seven that need something — and only ONE of them needs the owner's PC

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
grep -l '^heron-status: PROVEN' brain/fragments/*/fragment.yaml \
  | xargs grep -l '^ *risk: *MODIFY' | wc -l                                    # MODIFY that are PROVEN
python tests/test_stack_guard.py                                                # how many carry the guard
```

**Why, measured on 2026-10-04:** 15 of the last 30 first-parent merges on `main` changed the same
count sentences in `README.md`, `CONTRIBUTING.md`, `brain/README.md`, `docs/README.md`, docs/32 and
docs/33, so every fragment pull request conflicted with the next one - one conflicted twice in a day,
two others four times each. A typed count is a merge conflict with every other proving session.
`check-docs` §7 and `tests/test_library_total.py` still check any count that IS typed, so a number
that comes back is still held to the truth; a dated measurement (*"measured 2026-10-02: 163"*) stays
legal, because it is a record and nobody needs to update it.

### Adding a 5b row: a file of its own and its GitHub issue, in three steps

```bash
python tools/next-id.py     # take the 5b `next` it prints - free on main, every branch, every open pull request, every worktree
# write docs/fragment-issues/row-5b-<that number>.md: copy the newest row-5b-*.md, change its number (heading and first cell), its defect and its state
python tools/open-issue.py 5b-<that number> --kind fix --title "..." --happened "..." --expected "..." --create   # or --into N
```

**The third step is the owner's rule since 2026-11-20 ([D-187](../../../docs/DECISIONS.md)):** every new row -
and every new NEEDS-CHECKING check or group, and every new open question - is a GitHub issue **in the same
change**, and its line names the issue from the day it is written. The
[`heron-issue-recorder`](../../agents/heron-issue-recorder.md) agent takes all three steps, including whether
an open issue of the same subject and kind should take the row (`--into`). **Where GitHub cannot be reached,
`open-issue.py` exits 3 and writes nothing** - that is NOT RUN, never a pass: the row stays `OPEN`, the pull
request lists it under **Issues to open**, and the session that opens it runs
`python tools/open-issue.py <id> --record N`. A pull request that adds a row carries its issue's number or that
list - never neither. No line is added to the tables of
[`docs/fragment-issues/ISSUES.md`](../../../docs/fragment-issues/ISSUES.md): the row's own state is its link,
for the same reason as the paragraph below.

**That is all of the row. No other file is touched, and no index line is added** - the folder is the list, and
[`tools/register-text.py`](../../../tools/register-text.py) reads every `row-5b-N.md` back into the
register, in number order, for `open-defects.py` and every other reader. The file holds a heading that
names the row (`row 5b-1585` - the reader refuses a heading that names another), the note under it, the table's two header lines and the row's ONE line -
three cells, a literal pipe written as `\|`, exactly as a row in a rows file is written - and nothing
under it: the reader refuses a row's file with words below its table. A link to it
says *row 5b-1585* in its words and names the file - `row-5b-1585.md` from another row, the whole path
from anywhere else - and `check-docs` §12 fails on a link that reaches a file not holding its row.

**Never append a row to `docs/fragment-issues/section-5b-rows-401-425.md` again.** Until 2026-11-12
every new row went on the end of that one file, so a file named for rows 401 to 425 held every row
written after them, and **every
pair of branches that each added a row conflicted in it** - measured 2026-11-11: changed on both sides
in 17 of the 48 merges of the sixty days before, and on almost every merge of parallel work in one
session, each resolved by hand as "keep both, in number order"
([row 5b-1585](../../../docs/fragment-issues/row-5b-1585.md)). A row already in a rows file is
still **edited** there - its state changed, the row closed - and that is the only reason to open one.
`check-docs` §10 fails on a row from 5b-1585 on left in a rows file - a branch cut before the change
will have one - and one command moves it, with every link that names it, re-banding nothing:

```bash
python tools/split-register.py fragment-issues --new-rows            # what would move - writes nothing
python tools/split-register.py fragment-issues --new-rows --write    # move it
```

**Run it on the branch that appended the row, before that branch merges** - it then takes out only
lines no other branch has. Run on rows other open branches are still appending beside, it edits the
end of the file they all edit, which is the conflict again. **A branch cut before 2026-11-12 does
not know any of this**: its own `next-id.py` cannot see a row's file, so it can be given a number a
row's file already has. That is loud when it merges - `tests/test_open_defects.py` and `check-docs`
(HELD TWICE) name the number, or git stops on the file - and `renumber.py`, below, repairs it. It
happened to row 5b-1585 itself, written as 5b-1564, on the day it was written.

A row of **section 5** (found by proving, numbered on its own) still goes at the end of that section's
last rows file; it has no cut-over line on the page, and it is not where the merges stopped.

### The two conflicts that are left, and both are about an id

**One collision point is left on purpose, and one is what the row files are for.** Every pull request
that adds a NEEDS-CHECKING group puts its `## Group XX` heading and its one `**Its own file:**` line
after the last group in [`docs/NEEDS-CHECKING.md`](../../../docs/NEEDS-CHECKING.md). The index cannot be
generated: its early groups are in **dependency order** (A, K, J, R, B...), not letter order, and
other sections sit between them - only a person knows where a group belongs.
[`needs-checking-register.py`](../../../tools/needs-checking-register.py) is a reader by design, and
stays one. **Two branches that add different 5b rows no longer conflict at all**: each added a file
the other has not got. They conflict only when both took the same **number**, and then git stops on
the file by name - `CONFLICT (add/add): Merge conflict in docs/fragment-issues/row-5b-1589.md` -
which is the loud failure the layout was chosen for. **Never resolve that one by keeping both rows in
the one file, or by taking a side**: abort the merge and renumber, below.

**Before choosing a group, a 5b row, a `Q-nn` or a `D-nnn`, run `python tools/next-id.py`** - it prints the id free on main, on every branch, in every open pull request, in every open issue (an id an issue names before its branch is pushed, **NAMED IN AN ISSUE**, row 5b-1928) and in every worktree's working files on this machine, and names an id two of them add (**HELD TWICE**) or one main has taken from under this checkout or an open pull request (**TAKEN ON MAIN**), at any number. Take the `next` it prints, never a round number picked to stay clear: round numbers are how three pull requests came to hold 5b-540 at once. When it says the pull requests were **NOT READ** (no gh, or one not logged in), it has still read every branch - but TAKEN ON MAIN then judges this checkout alone. Run it again just before the pull request merges.

**Resolving the group-index conflict: keep BOTH sides, in order** - two-letter groups in letter order
(`BY` before `BZ`). Never take one side: a dropped group line leaves its `group-xx.md` on disk with
nothing pointing at it, and the group silently leaves the register. `check-docs` §10 fails on exactly
that - a `docs/needs-checking/group-*.md` its index never names. (A branch cut before 2026-11-12 can
still conflict at the end of `section-5b-rows-401-425.md` with rows numbered before 5b-1585: keep both,
in row-number order, as before - then no new row goes there.)
**If both sides took the same id - a group, a 5b row, a `Q-nn` or a `D-nnn`** - the side merging
second takes the next free one, and renames it with [`tools/renumber.py`](../../../tools/renumber.py)
**before it merges main**, so the merge has nothing to collide on. If the merge has already stopped,
`git merge --abort` first - the tool refuses while one is half done:

```bash
python tools/renumber.py --next                                   # the free id (next-id.py's answer)
python tools/renumber.py --from D-116 --to D-131 --dry-run        # every change it would make
python tools/renumber.py --from D-116 --to D-131                  # make them; Q-64, "Group EJ", 5b-489 the same
```

It renames only what this branch added since its merge-base with `origin/main` - headings, index rows,
anchors, items (`EJ1`), the row's number cell, every reference, and the files named for the id
(`decisions/D-116.md`, `group-ej.md`, and a 5b row's own `row-5b-489.md`, whose heading and first cell
move with its name) - and **never main's own use of the same id**. A renamed
decision's **Numbering:** line is history, so its words stay and the tool adds *"Renumbered from D-116
to D-131 on <date> with `tools/renumber.py`, because `main` had given D-116 to another decision
first"* (or names the branch that holds it); one with no Numbering line gets one under its Status line.
Do not rewrite that line by hand to say the new number was "found free". It stages nothing, and refuses
while a merge is half done. Exit **1** means it left something for you, named: a line of main's this
branch edited, a bare group letter, which can be a word, a decision with no Status line to write
its Numbering line under, or - where this branch COMMITTED the number before main gave it to another
decision - main's decision under the old number, with the title it must quote (row 5b-1923). Not `git grep`: a grep
cannot tell this branch's D-116 from main's. The gates still catch a clash left in:
`check-docs` a number defined twice, `check-decision-titles` a number reused with another title,
`tests/test_open_defects.py` a 5b number used twice - in one rows file, or in a rows file and a row's
own file - and two `group-xx.md` or two `row-5b-N.md` files collide as an add/add conflict.

## What this deliberately does not do

**It does not prove anything works.** Every gate above is a compiler or a text check.
[D-30](../../../docs/DECISIONS.md) needs a real named model, a positive case **and a negative one**, and
a staleness fingerprint — see [`fragment-proving`](../fragment-proving/SKILL.md). **A green board and a
proven fragment are different claims**, and this file only gets you the first.
