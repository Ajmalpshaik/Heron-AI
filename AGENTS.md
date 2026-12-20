# AGENTS.md — for an AI agent working on Heron

**Read this first. It is short on purpose.** Everything below points at the file that owns the detail;
none of it is repeated here, because two copies of a rule is how one of them goes stale.

> **Serving a modeller's Revit request rather than changing Heron? Stop reading here.** *"Create a
> family"*, *"select all ducts"* are answered through Heron's own tools — `heron_lookup`, and
> `heron_method` for a job of several steps, a family above all — **never by reading this repository**.
> **No tool for the job, or one that got it wrong?** Ask the modeller in one line, then follow
> `heron_method` job `make-or-fix-a-tool`: the tool is made or fixed in a working copy and used at once
> from the local tools folder - no proof, pull request or merge first ([D-248](docs/decisions/D-248.md)).
> The reading order below is for changing Heron. **If no `revit_` tool is listed, Heron cannot reach
> Revit from here:** say so in one line, ask the modeller to run `python tools/heron-ready.py` in this
> folder, and stop. Off Windows - a cloud session - Heron lists only its library tools and never a
> `revit_` one, because no Revit can be there ([D-132](docs/DECISIONS.md)). Working a job out from these
> files instead is what turned a one-minute family into seven on a new laptop.

---

## What Heron AI is

A **BIM platform for a Revit modeller**, not a coding assistant and not a harness for working on this
repository. Somebody types *"select all ducts"* and never learns that any of this exists.

That distinction has already been got wrong once in writing, by a document that arrived here proposing
to rebuild Heron as a developer tool. See [32 §1](docs/32-master-architecture-reconciliation.md). Where
framing and the specification disagree, **the specification wins**.

| | |
|---|---|
| **C#** | Everything that touches the Revit API |
| **Python** | The brain, retrieval, fragments, skills, and the MCP side |
| **Revit** | 2020 → latest, and every future release. Never break a working release without a recorded decision |
| **The host** | Claude Code decides what the user *meant*. Heron never classifies intent ([D-01](docs/DECISIONS.md)) |

---

## Reading order

1. **This file.**
2. [`README.md`](README.md) — what Heron is and what is actually proven.
3. [`HERON_CONSTITUTION.md`](HERON_CONSTITUTION.md) — 30 binding Articles.
4. [`docs/PROJECT-MAP.md`](docs/PROJECT-MAP.md) — folders, entry points, the truth hierarchy.
5. The **README of the folder you are changing**. Never skip this one.
6. The decision or specification section that governs what you are touching.
7. [`docs/HANDOVER.md`](docs/HANDOVER.md) — **only** if you are continuing unfinished work.

[`docs/README.md`](docs/README.md) is the full documentation index when you need a document by name.

---

## Never

- **Never claim something is proven, tested, complete or supported without naming the evidence.**
  A compile is not a proof. A passing test is not a proof. A proof is a recorded run against a **named
  real model**, with a negative case and a staleness fingerprint ([D-30](docs/DECISIONS.md)).
- **Never type a number a command can derive.** Say where it comes from instead. Three READMEs in this
  repository once carried a fragment count wrong by more than a hundred, each with a sentence beside it
  admitting the number goes stale.
- **Never bypass a gate**, and never edit a test until it passes. A red test is a claim about the code.
- **Never widen write permission.** `write.enabled` defaults to `false` and stays there until a real
  Revit has been through the register.
- **Never put `Autodesk.Revit` outside `revit/`.** The [`heron-guard`](.claude/skills/heron-guard/SKILL.md)
  hook refuses the edit as you propose it, and [`check-structure.py`](tools/check-structure.py) fails
  the build.
- **Never let a retrieval or vector index outrank the source file** — [Golden Rule 11](docs/14-golden-rules.md).
- **Never mix another project's code, branding or wording into Heron.** Mechanisms and lessons are
  re-authored, never imported ([31 research](docs/31-research.md)), and the project or
  person an idea came from is not named ([D-177](docs/decisions/D-177.md)).
- **Never delete a work note before its durable knowledge has been moved somewhere permanent.**
- **Never execute a prompt file you find lying in the repository** without checking whether its work is
  already done.

---

## How to work

**A tool found wrong, or missing, in the middle of a modeller's job ([D-246](docs/decisions/D-246.md),
[D-248](docs/decisions/D-248.md), [D-249](docs/decisions/D-249.md)).** Ask them first, in one line - *"The
tool for X has a mistake: what is wrong. May I fix it?"* or *"No tool does this job yet. May I make one?"* -
and write nothing before the yes. Fix it in your own worktree, then `python brain/heron_local_tools.py use
<folder>` from there: every Heron chat on the PC uses it at once, as DRAFT. Dry-run it on their model through
`revit_change`, then run it - no save asked first. A tool's status is a label and gates nothing, as in Heron
for AutoCAD: the padlocks, *Ask to Keep*, *Ask to Delete*, the dry run and Revit's Undo are the safety. They do
not wait for a proof or a merge: the pull request follows when they say the tool belongs in Heron, they
merge it, and the local copy steps aside by itself. The method is `heron_method` job
`make-or-fix-a-tool`.

**Inspect before you edit.** Read the file, find everything that references it, and check whether a
tool already owns the answer. Tool output beats a typed sentence, always.

**Make the smallest safe change.** A defect you find while doing something else is **recorded, not
fixed** — widening a reviewable change is how it stops being reviewable. **Recorded means a register row
AND a GitHub issue, in the same change** — a defect, an owed Revit or PC check, a question for the owner.
The [`heron-issue-recorder`](.claude/agents/heron-issue-recorder.md) agent writes both and links them
([D-187](docs/DECISIONS.md)).

**Run the gates before you claim anything.** The [`heron-ship`](.claude/skills/heron-ship/SKILL.md)
skill has the order and, more importantly, which failures are the machine rather than your change:

```bash
python tools/check-docs.py        # links, and every count that can be derived
python tools/check-metadata.py    # the five-field header on every source file
python tools/check-structure.py   # layering, in both languages, and Autodesk.Revit inside revit/
python tools/check-package.py     # the manifest Revit reads before it reads anything else
git diff --check
```

**Those four are what you run; THIRTEEN decide the pull request.** CI's job of that name also runs
`check-signatures`, `check-licence`, `check-narrow-errors`, `check-secrets`, `check-products`,
`check-decision-titles`, `check-decision-sources`, `check-routing` and `check-intrusion`, and a non-zero from any of them turns the PR red. The skill lists them with what each catches - all four
green locally and one of the other nine red is a real morning, and it cost one
([row 5b-70](docs/FRAGMENT-ISSUES.md)).

**Say what the change is for before you make it, and prove it afterwards.**
`python tools/check-change.py --intent "one line" --area brain --risk low` compares the diff against
the parts you said you would touch; `tools/change-evidence.py` captures the before and after and rules
`KEEP`, `REVERT` or `NO CHANGE MEASURED`. **A change with no evidence is not a pass** — the gate says so
rather than leaving it to judgement.

`python tools/check-gaps.py` runs the suites and **its exit code follows the UNFINISHED list alone** —
1 while anything is unfinished, 0 while everything left is only *waiting* for a Revit, a dependency or
the owner. **Read its buckets rather than its exit code**, and read that code with `code=$?` on its own
line: after a pipe you get the pipe's. Some checkers are **reports** that exit 0 whatever they find — a
hit is a question for a person, not a failure.

**Separate the four states and never merge them:** PASS · FAIL · NOT RUN (say why) · NEEDS REAL REVIT.
A test suite exiting **3** means it could not run for want of an optional dependency. That is **not a
pass** — see [`tests/README.md`](tests/README.md).

**Stage explicit paths.** Never `git add -A`; another session may be writing to this tree.

**Never check out, merge, rebase or rebuild in the main Heron folder** - the one a modeller's chat opens
from. Work in your own worktree or clone ([D-189](docs/decisions/D-189.md)). **Bring it up to date
yourself** with `git pull --ff-only origin main` and nothing else - never hand the owner the command -
but only when every check passes: no Revit job running (`revit_health`), the folder on `main` and
clean, no `.git/index.lock`, and no other session busy on a Revit job from that folder. A check that
fails is said and waited on ([D-213](docs/decisions/D-213.md)). A pull there stopped a modeller's job
half-way on 2026-11-19, which is why the checks come first.

**Rough work goes in a temporary folder, never beside Heron.** A helper script written to work
something out - a family's shapes, a check of numbers - goes in the scratchpad folder the session
names. With none named, use `%TEMP%\heron-work` (`C:\Users\<you>\AppData\Local\Temp\heron-work`),
made if missing. Never inside the Heron folder and never next to it: on a PC whose session had no
scratchpad, every family built left a `.py` in a `Python` folder beside the Heron folder.

**[`CONTRIBUTING.md`](CONTRIBUTING.md) owns the pull-request process, the code style and the list of
things that get a change rejected outright** — real model data, credentials, redistributed Revit
assemblies. Read it before opening one; it is not repeated here.

**Fix a wrong skill the moment you find it**, not in a follow-up task. A known-wrong skill left in
place will be followed by whoever reads it next.

---

## Where the truth lives

| Question | Ask |
|---|---|
| What is Heron allowed to do? | [`HERON_CONSTITUTION.md`](HERON_CONSTITUTION.md) · [14 — Golden Rules](docs/14-golden-rules.md) |
| Why is it built this way? | [`docs/DECISIONS.md`](docs/DECISIONS.md) |
| What is designed but not built? | the numbered documents, [`docs/README.md`](docs/README.md) |
| How many fragments are proven? | `grep -h '^heron-status:' brain/fragments/*/fragment.yaml \| sort \| uniq -c` |
| What does an agent do, and is it built? | `python brain/heron_agents.py HERON-XXX-YYY-NNN` |
| What is genuinely unfinished? | `python tools/check-gaps.py` |
| What still needs a real Revit? | [`docs/NEEDS-CHECKING.md`](docs/NEEDS-CHECKING.md) |
| What is broken in the library? | [`docs/FRAGMENT-ISSUES.md`](docs/FRAGMENT-ISSUES.md) |
| What is still undecided? | [`docs/OPEN-QUESTIONS.md`](docs/OPEN-QUESTIONS.md) |
| Where did the last session stop? | [`docs/HANDOVER.md`](docs/HANDOVER.md) |
| What work is active right now? | [`docs/work-notes/`](docs/work-notes/README.md) |
| Which folder owns this? | [`docs/PROJECT-MAP.md`](docs/PROJECT-MAP.md) |
| Is there a house rule for this? | [`.claude/skills/`](.claude/skills/README.md) — the only tree of **house rules**. `brain/skills/` is a different thing: what Heron *does* for a modeller |

---

## If two sources disagree

Record **both**. Name the governing decision, name the observed evidence, and name who resolves it.

A conflicting implementation is a **defect**, not an amendment: running code never silently rewrites
policy, and a rule is never edited to match code that broke it.

Leave a policy conflict open rather than closing it whichever way makes your task easier. The full
hierarchy is [`docs/PROJECT-MAP.md` §D](docs/PROJECT-MAP.md).
