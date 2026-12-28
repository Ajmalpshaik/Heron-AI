# tests/

**What is here, how to run it, and how to read an exit code.**

This is local orientation only. The testing *model* — the eight levels, what each is for — is
[docs/13](../docs/13-testing-and-quality.md). The *order to run things in before pushing* is the
[`heron-ship`](../.claude/skills/heron-ship/SKILL.md) skill. Neither is repeated here.

## What is here

| | |
|---|---|
| `test_*.py` | The suites. One file per subject, each runnable on its own, each printing what it checked rather than a dot |
| [`support/live_revit_guard.py`](support/live_revit_guard.py) | **Not a suite**, and in a folder of its own because every `.py` directly in `tests/` is one (the sweep, `brain/heron_unit_test.py`, runs `tests/test_*.py` and nothing else) - what a suite imports so that it never reaches the Revit running on this PC. An audit hook refuses any named-pipe open, in the suite and in a child it starts, and records any read of the real discovery folder, so the suite can fail on it. `test_mcp_serves.py` and `test_mcp_stdio.py` opened a live Revit's pipe on every run and passed until 2026-10-14 ([row 5b-461](../docs/FRAGMENT-ISSUES.md)). A suite that asks which Revits are connected points the client at an empty folder and installs this |
| [`support/scratch_audit.py`](support/scratch_audit.py) | **Not a suite** - what every suite that names `HERON_KNOWLEDGE` calls once, at module level: `scratch_audit.plant()` points `HERON_AUDIT` at a scratch folder for the whole run, and `plant(data=True)` `HERON_DATA` as well, for a suite that opens a store with `HERON_KNOWLEDGE` taken away. Both go back and the folder goes at exit. A planted store does not move its audit lines: with nothing planted they went into the owner's real brain audit, which is never pruned and which the gaps report reads as requests ([row 5b-1070](../docs/fragment-issues/section-5b-rows-1051-1075.md)). `test_audit_planted.py` holds every suite to it |
| [`support/card_stand_in.py`](support/card_stand_in.py) | **Not a suite** - what a suite calls to run a card's own `fragment.cs` against small stand-in classes with .NET and no Revit: it puts the whole of the C# into the harness the suite gives it, builds it, and hands back one answer per case. The framework, the project file and *exit 3 when .NET cannot build here* are `test_delete_reply.py`'s. A folder of older cards on the command line shows the suite failing on them. What Revit itself does stays NEEDS REAL REVIT |
| [`support/slow_revit_server.py`](support/slow_revit_server.py) | **Not a suite** - what `test_mcp_stdio.py` starts as a child: the real MCP server over stdio, on any system, in front of a stand-in Revit that takes its time to answer. Only the pipe is replaced, so the bridge client's join loop and the server's progress notes are the real code ([docs/04 §7.1](../docs/04-heron-mcp.md#71-the-first-half-is-built--heron-says-it-is-still-waiting-2026-10-17)) |
| [`golden/cases.py`](golden/cases.py) | **The Golden Test Library** — a permanent record of what Heron has been *proven* to do, run again after every major change ([docs/13 §2b](../docs/13-testing-and-quality.md)) |
| [`data/owner-questions.yaml`](data/owner-questions.yaml) | **The owner's own questions**, from his log of real work, each with the capability, skill or tool that should answer it — chosen from the capability list, never from what the search returns, and confirmed by him. [`tools/score-routing.py`](../tools/score-routing.py) scores Heron's search against it and `test_score_routing.py` holds it honest. **A question here is never reworded and an answer changes only on his word** |
| [`data/plain-questions.yaml`](data/plain-questions.yaml) | **Plain questions frozen out of FRAGMENT-ISSUES rows** on 2026-10-17, where they lived only as row text: the 120 of rows 5b-477 and 5b-478, which a session wrote before reading any card, and the four of row 5b-1005 the owner asked to join them. Every one is a question; where the row names the read that answers it, that read is the `answer`. `score-routing.py` asks them beside his and never mixes the two; `test_score_routing.py` section 8 checks them word for word against the rows |
| [`data/text-note-questions.tsv`](data/text-note-questions.tsv) | **Held-out sentences about what a text note says, one-value questions and change requests on the same words**, frozen on 2026-10-17 before any wording of `READ_ELEMENT_PARAMETERS`' identity was tried (FRAGMENT-ISSUES row 5b-1007). No suite reads it: it is asked through `heron_brain.lookup` before and after a change to that card, `EDIT_TEXT_VALUES`, `CREATE_TEXT_NOTE` or the date readers. **No sentence in it is ever declared on a card** |
| [`data/material-questions.tsv`](data/material-questions.tsv) | **Held-out sentences about materials** - questions, and requests to make, select or swap one - each tagged with the card it should reach, written 2026-10-09 for FRAGMENT-ISSUES row 5b-396 before any fix was tried, and widened by sentences written to break each candidate fix. No suite reads it: it is asked through `heron_brain.lookup` on a scratch store before and after a change to a material card. A session's sentences, not the owner's, and **never declared on a card** |
| `Heron.*.TestHost/` | The C# hosts that link Heron's own C# **by source** and run it with no Revit, no Windows and no model. `Bridge` stands in for the add-in so the named-pipe round trip can be tested, and has to be built before `test_bridge_roundtrip.py` can say anything; `Kernel`, `StackGuard` and `BindingNote` each have a runner in this folder (`StackGuard` has two: `test_fragment_symbols.py` also builds it once per Revit release, to hold the release symbols a fragment is compiled with - [row 5b-181](../docs/FRAGMENT-ISSUES.md); `BindingNote`'s also copies one fragment's own name rule, unchanged, out of `set-routing-preference` and compiles it into the host beside the binder's - [row 5b-1120](../docs/fragment-issues/section-5b-rows-1101-1125.md)), `Banner` is a WPF program: its `windows` mode lays out Bridge Status, Settings, a switch's question and the Commands pane on small screens, added 2026-12-26 - by `test_windows_fit.py`, on Windows only - and its `shots` and `freeze` modes are still run by hand - `Installer` is run by `test_installer_engine.py`, `FailureNote` - the fragment write path's failure rule, added 2026-09-23 - by `test_failure_note.py`, `DialogNote` - how a Revit dialog met inside a job is answered, added 2026-10-17 - by `test_dialog_note.py` ([row 5b-300](../docs/fragment-issues/section-5b-rows-276-300.md)), `RollbackWitness` - whether a rollback held and whether it took the last kept job's work, added 2026-10-17 - by `test_rollback_witness.py`, `KeepQuestion` - Revit's Keep or Discard question, D-126, added 2026-10-17, and since 2026-10-18 D-138's grant to keep the rest of one job without asking (`HeronKeepGrant.cs`) and D-142's delete box (`HeronDeleteQuestion.cs`, whose wiring `test_delete_box.py` reads) - by `test_keep_question.py`, `ChangeReport` - what a write changed, counted from Revit's DocumentChanged, added 2026-10-17 - by `test_change_report.py`, `RunGuard` - the run guard's policy, which holds Constitution Article 10 while a job runs, added 2026-10-17 - by `test_run_guard.py`, `CommandStore` - how the Heron panel reads a saved command and quotes the runner's command line, added 2026-11-08 ([docs/49](../docs/49-saved-commands-and-the-heron-panel.md)) - by `test_command_store.py`, `Folders` - the folder list the install scripts read, which `HeronPaths` writes ([Q-58](../docs/open-questions/tier-2.md)), added 2026-11-16 - by `tools/heron-folders.py` and `test_heron_folders.py`, `ModelHold` - one model held for one chat at a time, [D-141](../docs/DECISIONS.md), added 2026-10-19 and not named here until 2026-11-11 - by `test_model_hold.py`, `CloseQuestion` - who may be asked to close a test model without saving and the words of that box, [D-230](../docs/decisions/D-230.md), with the record of the test models Heron made in each chat, added 2026-12-03 - by `test_close_test_model.py`, and `ScriptIsolation` - another add-in's newer Roslyn loaded into the default context first and Heron still compiling on its own, added 2026-10-17 - by `test_script_isolation.py` ([row 5b-575](../docs/fragment-issues/section-5b-rows-551-575.md)); it plays Revit itself, so it links `HeronScriptHost.cs` and imports the add-in's `Heron.Scripting.targets` rather than linking the engine. Derive them: `ls -d tests/Heron.*.TestHost` |

Derive the count; do not read one here:

```bash
ls tests/test_*.py | wc -l          # how many suites
python tests/test_fragment_store.py # run one
python tools/check-gaps.py          # run them all, sorted into unfinished vs waiting
```

## The three exit codes

This is the part that is easy to get wrong, and it is written down nowhere else.

| Exit | Means | Treat as |
|---|---|---|
| **0** | Every check passed | **PASS** |
| **1** | A check failed | **FAIL** — investigate it |
| **3** | The suite **could not run** for want of an optional dependency, or **ran and is waiting on the owner**, and says which | **NOT RUN** / **WAITING** — it proves nothing either way |

**Exit 3 is deliberate and is not a pass.** `test_mcp_serves.py` uses it when the MCP SDK is absent.
(`test_routing_phrases.py` used it when the trained embedding was absent, until D-203 removed that
embedding on 2026-11-26. It runs on the one built-in search everywhere now, and exits 3 for a second
reason: **waiting on the owner** - every guard is asked, and while each failure is one of the guards
recorded open in [row 5b-2053](../docs/fragment-issues/row-5b-2053.md) it waits rather than passes; any
other failure exits 1. None is open since 2026-12-03, when the owner closed the last three as by design
(issue #1440), so it exits 0 or 1 today.)
A suite waiting on anything but a package prints one line, `WAITING-ON: <who> - <why>`;
`tools/check-gaps.py` files it under that and says it ran. A suite that exits 3 and prints no such line
is read as missing a package ([row 5b-2064](../docs/fragment-issues/row-5b-2064.md)).
`tools/check-gaps.py` reads 3 as *waiting* rather than counting it green. A suite
that cannot run must never be allowed to look like one that ran.

**Every suite that cannot run says so with 3** - `test_bridge_roundtrip.py` and `test_served_claims.py`
included; the first carries the reason in its own source — *"EXIT 3, NOT 1, AND THE DIFFERENCE IS THE
WHOLE OF FRAGMENT-ISSUES ROW 162"*.

That matters more than a tidy sentence: **CI splits on the exit code**, so a suite that came back
1 where 3 was expected would be a failure rather than a skip. **On the Windows runner a 3 fails the job**
([`windows.yml`](../.github/workflows/windows.yml)): that workflow exists to be the machine those suites
wait for, so *could not run* there is a fault, not a skip. Read the output anyway — an exit code
says *whether* something ran, never *why* it broke.

## The four states, and where `check-gaps.py` puts each

**Four states, never merged** ([AGENTS.md](../AGENTS.md)): PASS · FAIL · NOT RUN · NEEDS REAL REVIT. The
first three are a suite's exit code; the fourth is something no suite can say, because nothing in this
folder proves a model changed. Read from `check_tests()`, `check_fragments()`, `check_register()` and
`main()` in [`tools/check-gaps.py`](../tools/check-gaps.py).

```mermaid
flowchart LR
    SU["<b>a suite</b><br/>tests/test_*.py"]
    P(["<b>PASS</b> · exit 0"])
    F(["<b>FAIL</b> · exit 1<br/>or any code but 0 and 3"])
    H(["<b>HUNG</b><br/>past SUITE_TIMEOUT"])
    N(["<b>NOT RUN</b> · exit 3<br/>could not run here"])
    CK["one of the four gates fails<br/>a Step 7+ with no module or test<br/>a broken fragment library"]
    RV["<b>NEEDS REAL REVIT</b><br/>an open NEEDS-CHECKING row<br/>a fragment below PROVEN"]
    UN["<b>UNFINISHED</b><br/>could be done here, today<br/>check-gaps exits 1"]
    WA["<b>WAITING</b><br/>needs a machine this is not<br/>does not touch the exit code"]
    OK(["counted in neither"])

    SU --> P & F & H & N
    P --> OK
    F ==> UN
    H ==> UN
    CK ==> UN
    N -.-> WA
    RV -.-> WA

    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef brain fill:#3ECF8E,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#F5A524,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#FF5A4E,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef plat fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10,stroke-dasharray:4 3
    class SU,CK,OK user
    class P brain
    class F,H,UN revit
    class N,WA plat
    class RV addin
```

<details>
<summary>Same thing as plain text</summary>

```text
a suite (tests/test_*.py)
  exit 0  PASS      -> counted in neither list
  exit 1  FAIL      -> UNFINISHED   could be done here, today (any code but 0 and 3)
  HUNG (past SUITE_TIMEOUT) -> UNFINISHED
  exit 3  NOT RUN   -> WAITING      needs an optional dependency this machine has not got,
                                    or the suite printed WAITING-ON: and names who (the owner)

also UNFINISHED: one of the four gates fails, a Step 7+ with no module in brain/ or no test,
                 a fragment library or capability registry that does not hold together
also WAITING:    NEEDS REAL REVIT - an open NEEDS-CHECKING row, or a fragment below PROVEN;
                 a row that names the owner, Windows, a network or a cloud session waits on that instead

check-gaps.py exits 1 while UNFINISHED holds anything, 0 otherwise. WAITING never changes it.
```

</details>

| State | How it shows | `check-gaps.py` files it under | A pass? |
|---|---|---|---|
| **PASS** | A suite exits 0 | Neither list — printed `ok` | Yes, for what the suite checks. Never a proof against a model |
| **FAIL** | A suite exits 1 - or any code but 0 and 3 - or does not return in time (`HUNG`) | **UNFINISHED** | No — the change, not the machine |
| **NOT RUN** | A suite exits 3, saying what it lacks | **WAITING** — *an optional dependency*, or what its `WAITING-ON:` line names (the owner's decision) | No. Proves nothing either way |
| **NEEDS REAL REVIT** | No suite says it. An open row in [NEEDS-CHECKING](../docs/NEEDS-CHECKING.md), or a fragment below `PROVEN` | **WAITING** — *a real Revit*, or whatever the row's own words name | No. Owed a recorded run on a named model ([D-30](../docs/DECISIONS.md)) |

## `check-gaps.py` runs every suite on disk

It skips none: it runs every `tests/test_*.py` it finds, one after another. A suite that cannot run here
says so with 3 and is filed under *waiting*; one that does not return within its time limit is named as
`HUNG` and counted unfinished.

Derive both rather than reading either here:

```bash
ls tests/test_*.py | wc -l     # suites on disk
python tools/check-gaps.py     # what it ran, sorted into unfinished vs waiting
```

## A suite that reads the MCP server asks `heron_tools` where it is

`import heron_mcp_server` needs the MCP SDK, which CI's gates job leaves out, so a suite that holds a
tool's body to a rule reads the server's source as text. **It never types the path.**
[`mcp/server/heron_tools.py`](../mcp/server/heron_tools.py) owns the list of the files that source is,
`SERVER_FILES`, and hands it over two ways:

```python
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
import heron_tools as TOOLS

text = TOOLS.server_text()          # every listed file as one text, the entry file last
for path in TOOLS.server_files():   # the same files as paths: to parse each alone, or to say which file
    ...
```

Until 2026-11-11 each of those suites built the path of the one file the server is, so no function could
move out of it without all of them being edited in the same change
([row 5b-1542](../docs/fragment-issues/section-5b-rows-1526-1550.md)). **What the list cannot do for a
suite:** one that cuts from one named `def` to another still assumes both are in one file, in that order;
and a check of the module header or of the `if __name__ == "__main__"` block is about the entry file,
`TOOLS.server_files()[-1]`, not about the text's first or last lines.

**The source is more than one file since 2026-11-11**
([row 5b-1555](../docs/fragment-issues/section-5b-rows-1551-1575.md)), and three things follow for a suite:

- **Cut a function at its own end** - the next line back at the margin, or the two blank lines that end a
  top-level function, which is also what `server_text()` puts between two files. *"To the next
  `@server.tool()`"* is a boundary only while a tool follows in the same file: for the last tool of a file the
  cut runs on into the next file, or to the end of the text. `test_companion.py` read `heron_companion` that
  way.
- **A name a suite REBINDS is rebound on the module that reads it.** A suite that imports the server and
  stands in its watch on its own code sets `RUNNING` on the module `_old_code` is defined in, not on the entry
  module: `sys.modules[type(module.server).__module__]` finds it without naming a file
  (`test_mcp_serves.py`, `shared()`). Set on the entry module, the stand-in changes nothing the server does.
- **The order of the text is not the order tools are served in.** The entry file is last in the text and
  imports the tool files as it loads, so a tool in another file registers where that import stands. A suite
  that needs the served order asks `heron_tools.served_order()`, which states it - never the text's own order.
  `test_mcp_serves.py` holds a real SDK's list to that, and `test_api_docs.py` the entry file's import lines.
- **Whether the server serves the library alone is said by the entry file, not worked out.** A suite that
  starts the server some other way than by its path - `runpy`, `exec` - is still served the library alone off
  Windows when it runs the entry file as `__main__`, and every tool when it imports it.
  `test_mcp_stdio.py` starts it each way; `test_data_home.py` holds the Windows half with no process.

## Before you change a test

**Never edit a test until it passes.** A red test is a claim about the code; making the claim quieter
does not make the code right. If a suite is genuinely testing the wrong thing, say so and re-base it
deliberately — `test_embed` and `test_retrieve` were re-based against a changed backend, which is a
different act from editing until green, and it was recorded as such.

**A suite that needs a real Revit is not a unit test.** Nothing in this folder proves a model changed.
That evidence lives in [`NEEDS-CHECKING.md`](../docs/NEEDS-CHECKING.md) and the proving workflow, and
a compile or a green suite is not a substitute for it ([D-30](../docs/DECISIONS.md)).
