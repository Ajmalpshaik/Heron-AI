# The tests: the long cases

Beside [SKILL.md](SKILL.md), moved out of it word for word; a `§` below is a section there. **Read this when a
suite waits or fails for a reason you cannot name, or before you prove a fix by breaking it.**

## Which suites wait, and the list that kept going stale (§2)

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

## A check that passed on nothing, and one that crashed instead of failing (§2a)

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
