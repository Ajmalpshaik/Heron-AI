[Heron AI](../README.md) › [Documentation](README.md) › **Project map**

# Project map

**The fastest orientation in this repository.** Which folder owns what, where to start a change, and
which source wins when two disagree.

This file maps **code and folders**, not documents. For *which document covers what*, use the
[documentation front door](README.md).

| Section | Answers |
|---|---|
| [A. How a request travels](#a-how-a-request-travels) | The path from the modeller's words to the model, folder by folder |
| [B. Folder map](#b-folder-map) | What each folder owns, and what may depend on what |
| [C. Change map](#c-change-map--where-to-start) | *"I need to…"* → where to start |
| [D. Truth hierarchy](#d-truth-hierarchy--which-source-wins) | Which source wins when two disagree |
| [E. Routes by role](#e-routes-by-role) | What to read, in order, for each kind of reader |
| [F. Words used here](#f-words-used-here) | The terms that cause the most confusion |

---

## A. How a request travels

```mermaid
flowchart TD
    MO(["<b>The modeller</b><br/><i>select all ducts</i>"])
    CC["<b>Claude Code</b><br/>the host: conversation, intent, orchestration — D-01"]
    MS["<b>mcp/server/</b><br/>the tools and their gates — transport only, no BIM knowledge"]
    BR["<b>brain/</b><br/>which capability is wanted, which fragment provides it"]
    CL["<b>mcp/client/</b><br/>the pipe client — finds the Revit, never guesses"]
    BG["<b>revit/Heron.Bridge/</b><br/>the pipe server, with no Revit reference at all"]
    AD["<b>revit/Heron.Revit.Addin/</b><br/>inside Revit.exe — compiles and runs the fragment"]
    MT["<b>Revit's main thread</b><br/>the only thread the Revit API may be touched from"]
    MD(["<b>The model</b><br/>a read changes nothing · a change is one named undo entry · one audit line"])
    CP["<b>mcp/companion/</b><br/>a page beside Revit, this PC only"]

    MO --> CC
    CC -->|"MCP (stdio)"| MS
    MS <-->|"server/heron_brain.py — the one seam"| BR
    MS --> CL
    CL -->|"named pipe — local only, never a socket"| BG
    BG --> AD
    AD -->|"ExternalEvent"| MT
    MT --> MD
    MS -.-|"same process"| CP
    AD -.->|"live file"| CP

    classDef person fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef host fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef heron fill:#FD641A,stroke:#0F0F10,stroke-width:2px,color:#0F0F10
    classDef quiet fill:#F7F5F2,stroke:#0F0F10,stroke-width:1px,color:#0F0F10,stroke-dasharray:4 3
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:2px,color:#F7F5F2
    class MO,MD person
    class CC host
    class MS,BR,CL,BG,AD heron
    class MT revit
    class CP quiet
```

<details>
<summary>Same thing as plain text</summary>

```text
The modeller                "select all ducts"
   │
Claude Code                 the host: conversation, intent, orchestration   (D-01)
   │  MCP (stdio)
mcp/server/                 the tools and their gates — transport only, no BIM knowledge
   │  ⇅ server/heron_brain.py, the one seam     brain/   which capability, which fragment
mcp/client/                 the pipe client — finds the Revit, never guesses
   │  named pipe (local only, never a socket)
revit/Heron.Bridge/         the pipe server, with no Revit reference at all
   │
revit/Heron.Revit.Addin/    inside Revit.exe — compiles and runs the fragment
   │  ExternalEvent
Revit's main thread         the only thread the Revit API may be touched from
   │
The model                   a read changes nothing · a change is one named undo entry · one audit line

mcp/companion/              a page beside Revit, in the server's own process; reads the add-in's live file
```

</details>

**Four things this diagram is easy to misread:**

1. **The host decides what the user meant, not Heron** ([D-01](DECISIONS.md)). Heron resolves a
   *capability*; it never classifies intent.
2. **The host names a capability, never a fragment.** `revit_read`, `revit_show` and `revit_change` are
   the three doors to the library: each takes a capability, the server picks the fragment, and each
   refuses a fragment above its own ceiling ([04 §8](04-heron-mcp.md)).
3. **Resolving is not running.** The brain answering *"`FILTER_ELEMENTS_BY_CATEGORY`, provided by
   `filter-elements-by-category`"* has changed nothing.
   - A change goes through `revit_change` — or `revit_apply_move`, which applies a preview the
     modeller has already seen.
   - It runs only while `write.enabled`, the **Changes** switch in Heron's Settings window
     ([D-150](decisions/D-150.md)), is on; it defaults to `false`.
   - It runs inside one named `TransactionGroup`, and while **Ask to Keep** is on Revit asks the
     modeller Keep or Discard before anything is kept ([D-126](DECISIONS.md), [D-138](DECISIONS.md)).
4. **Off Windows the chain stops at `mcp/server/`.** No Revit can be there, so the server serves its
   library tools alone and no `revit_` tool ([D-132](DECISIONS.md)).

---

## B. Folder map

**These dependency rules are not prose — they are enforced** by
[`tools/check-structure.py`](../tools/check-structure.py), which fails the build if they are broken. It
reads its rules from one table in that file, `ALLOWED`, and checks C# project references and Python
imports against it.

```mermaid
flowchart TD
    TS["<b>tests/</b><br/>suites and test hosts"]
    TL["<b>tools/</b><br/>every gate and report"]
    DC["<b>docs/</b><br/>no code — checked by tools/"]

    subgraph PARTS ["The four product parts"]
        MC["<b>mcp/</b> — Python<br/>server · pipe client · Companion<br/>no BIM knowledge"]
        RV["<b>revit/</b> — C#<br/>loads into Revit.exe<br/>the only home of the Revit API"]
        BR["<b>brain/</b> — Python<br/>fragments · skills · retrieval<br/>runs on a PC with no Revit"]
        PL["<b>platform/</b><br/>paths · config · audit · lease<br/>depends on nothing"]
    end

    TS -.->|"may reach all four"| PARTS
    TL -.->|"reads brain/ and mcp/ — D-48"| PARTS
    TL -.-> DC
    MC ==> BR
    MC ==> PL
    BR ==> PL
    RV ==> PL
    MC x--x|"never imports — talks over a named pipe"| RV
    RV x--x|"never"| BR

    classDef quiet fill:#F7F5F2,stroke:#0F0F10,stroke-width:1px,color:#0F0F10,stroke-dasharray:4 3
    classDef heron fill:#FD641A,stroke:#0F0F10,stroke-width:2px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:2px,color:#F7F5F2
    classDef host fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    class TS,TL,DC quiet
    class MC,BR heron
    class RV revit
    class PL host
    style PARTS fill:#F7F5F2,stroke:#0F0F10,color:#0F0F10
```

**A thick arrow is *may depend on*.** A crossed line is a dependency the checker refuses in both
directions. `mcp/` and `revit/` still talk — over the named pipe while Revit runs, never by one importing
the other — which is why the brain can be run and tested on a PC with no Revit at all.

<details>
<summary>Same thing as plain text</summary>

```text
tests/     may reach all four parts
tools/     its scripts read brain/ and mcp/ (D-48, printed as a note); it checks docs/, which holds no code

mcp/       may depend on brain/ and platform/   never revit/  - it talks to Revit over a named pipe
brain/     may depend on platform/              never revit/, mcp/ - it runs on a PC with no Revit
revit/     may depend on platform/              never brain/, mcp/ - the only home of the Revit API
platform/  depends on nothing
```

</details>

| | May depend on | Never |
|---|---|---|
| `platform/` | **nothing** | anything |
| `revit/` | `platform` | `brain`, `mcp` |
| `brain/` | `platform` | `revit`, `mcp` |
| `mcp/` | `platform`, `brain` | `revit` |
| `tests/` | all four | — |
| `tools/` | C#: nothing. Its Python reads `brain/` and `mcp/` and is exempt on purpose: [D-48](DECISIONS.md) wants a gate to read the library through the brain rather than parse it again. `check-structure.py` prints which scripts do, as a note | — |

**Revit API types — anything from the vendor's Revit namespace — may appear only inside `revit/`.**
Anywhere else is a crossed boundary:

- the [`heron-guard`](../.claude/skills/heron-guard/SKILL.md) hook refuses the edit as it is proposed;
- `check-structure.py` fails the build on any code file that reached disk another way.

Both let `tools/` name it, because a checker has to be able to name what it checks.

### The four product parts

| Folder | Owns | Must not own | Start at | Gate after changing it |
|---|---|---|---|---|
| [`platform/`](../platform/README.md) | Kernel plumbing — paths, config, identity, audit, run records, lease, permissions, emergency stop, units — and the installer, its window and its command line | **Any BIM knowledge.** If a duct is named in here, the boundary is crossed | `Heron.Core/HeronPaths.cs` — the only thing that builds a Heron path | `check-structure.py` · `check-compile.py` |
| [`revit/`](../revit/README.md) | Everything loaded into `Revit.exe` — the ribbon, the Settings window and its switches, commands, the pipe server, the fragment executor, the Keep or Discard box, the run guard and run clock, the live file the Companion reads | Network of any kind. Business decisions that could live outside Revit | `Heron.Revit.Addin/HeronApplication.cs` (add-in entry) · `Heron.Bridge/BridgeServer.cs` (the pipe) | `check-compile.py` · `check-api-surface.py` · **a real Revit** |
| [`mcp/`](../mcp/README.md) | Transport between the host and Revit, the single seam to the brain, and the Companion page | BIM logic, knowledge, or any judgement about what the user meant | `server/heron_mcp_server.py` (the MCP entry) · `server/heron_tools.py` (every tool and its risk, and `SERVER_FILES`, the files the tools are in) · `client/heron_bridge_client.py` (the pipe client) · `server/heron_brain.py` (the **only** seam to `brain/`) · `companion/heron_companion.py` (the page) | `test_mcp_serves.py` · `test_served_claims.py` · `test_loads_finalize.py` — all three need the MCP SDK |
| [`brain/`](../brain/README.md) | Knowledge — fragments, skills, capabilities, retrieval, context, the graph, and the HVAC and fire-protection design engines | Anything that must import a Revit type. It has to stay runnable on a machine with no Revit | `heron_fragment.py` (what a fragment is) · `heron_retrieve.py` (the lookup) · `heron_capability.py` (ask for what you want done) | `heron_fragment.py` · `check-routing.py` · `check-fragments-compile.py` |

### The supporting folders

| Folder | Owns | Start at |
|---|---|---|
| [`tools/`](../tools/README.md) | Every gate, report and generator — the scripts that keep the prose honest | [`tools/README.md`](../tools/README.md), one section per tool |
| [`tests/`](../tests/README.md) | The suites, the golden library, the held-out question sets, and the .NET test hosts that run Heron's own C# with no Revit | [`tests/README.md`](../tests/README.md) — **read the exit codes section first** |
| `docs/` | Permanent specification, architecture, decisions and registers | [README.md](README.md) |
| [`docs/work-notes/`](work-notes/README.md) | Temporary operational work — what is going on right now | [work-notes/README.md](work-notes/README.md) |
| `.claude/` | House rules as skills, Heron's own background agents, and the development hooks — [below](#claude--house-rules-heron-agents-and-the-development-hooks) | [`.claude/skills/README.md`](../.claude/skills/README.md) · [`heron-session`](../.claude/skills/heron-session/SKILL.md) |
| `.codex/` | The same agents for a second host, pointing at the same skills - compare `ls .claude/agents .codex/agents` before assuming a `.claude` agent has its `.codex` copy. **A `.codex` copy carries no tool list**, so there the read-only rule is an instruction in the agent's text, not a restriction | `.codex/config.toml` |
| `.github/` | CI, plus the pull-request and issue templates, `CODEOWNERS` and `dependabot.yml` — [below](#github--ci) | [`workflows/gates.yml`](../.github/workflows/gates.yml) |
| `.claude-plugin/` | One file, `marketplace.json`: the marketplace a modeller's Claude Code installs Heron's plugin from. It names where the plugin is fetched - this repository's `plugin-release` branch - never what is in it ([D-212](decisions/D-212.md)) | `.claude-plugin/marketplace.json` |
| `.mcp.json` | Not a folder: the file that registers Heron's MCP server with the host, with the `HERON_CLIENT_ID` that `.codex/config.toml` must match | `.mcp.json` |

#### `.claude/` — house rules, Heron agents and the development hooks

- **The only tree of HOUSE RULES.** `brain/skills/` is Heron's own skills, the jobs it does for a
  modeller; the two share a word and nothing else.
- **`agents/heron-*.md` are not house rules.** They are Heron's own background agents, the *subagents*
  [D-01](DECISIONS.md) says Heron supplies, and they live here because this is the folder the host reads
  them from:
  - `heron-model-auditor` — the first;
  - `heron-fragment-author` — writes a new fragment at DRAFT when nothing in the library does the job;
  - `heron-duplicate-checker` — finds fragments doing the same job by what they do, before one is
    added or widened;
  - `heron-fragment-merger` — combines them into one that covers everything each did and deprecates the
    rest, on the owner's yes;
  - `heron-fragment-edit-checker` — reads a fragment change before it is committed;
  - `heron-issue-recorder` — records a finding (a defect, an owed Revit or PC check, a question for the
    owner) as a register entry and a GitHub issue in the same change, linked both ways, with
    [`tools/open-issue.py`](../tools/open-issue.py) ([D-187](DECISIONS.md)).
- **A background agent carries a read-only tool list, and an agent that writes files carries no tool
  that reaches Revit** — both held by `tests/test_agent_tools.py`.
- **`settings.json` wires the development hooks every session runs** — the boundary guard, the
  session-start line, the *has main moved?* note and the LOCAL-prompt-in-the-cloud note, each writing its
  decisions to a diary outside the repository. They are for developing Heron; a modeller never meets
  them.

#### `.github/` — CI

[`workflows/gates.yml`](../.github/workflows/gates.yml) is the job whose gates decide a pull request -
the four you run locally and the rest [`heron-ship`](../.claude/skills/heron-ship/SKILL.md) names.
Beside it:

- `windows.yml` — the installer's Windows half, and what only a Windows can show of Heron itself (its
  windows drawn, the remembered switches' seal), on a Windows runner with no Revit, for a pull request
  that touches one of them or `mcp/`;
- `weekly.yml` — did the outside world break the build while nobody pushed;
- `release.yml` — builds a release's assets;
- `plugin-release.yml` — when a person publishes a release, adds its plugin to the `plugin-release` branch, one commit, never forced; on a pull request that touches the plugin, rehearses and sends nothing ([D-212](decisions/D-212.md)).

---

## C. Change map — where to start

| I need to… | Start here | Then |
|---|---|---|
| Change what happens **inside Revit** | [`revit/README.md`](../revit/README.md) | `revit-addin-conventions` and `revit-ribbon-and-windows` skills. Remember: a loaded assembly cannot be unloaded — every change needs a Revit restart |
| Add or change a **fragment** | [`brain/README.md`](../brain/README.md) → `heron_fragment.py` | [09 — Skills & Fragments](09-skills-and-fragments.md). A re-authored fragment arrives **unproven** whatever it was elsewhere ([D-44](DECISIONS.md)) |
| **Prove** a fragment against a model | [`fragment-proving`](../.claude/skills/fragment-proving/SKILL.md) skill | [NEEDS-CHECKING.md](NEEDS-CHECKING.md). A proof needs a named model, a negative case and a fingerprint ([D-30](DECISIONS.md)) |
| Add or change an **MCP tool** | [`mcp/README.md`](../mcp/README.md) → `server/heron_tools.py` | [04 — Heron MCP](04-heron-mcp.md). Transport only — no BIM logic |
| Add or change a **job's method** — the steps of a job like building a family | [`brain/README.md`](../brain/README.md) → `skills/` | A skill names capabilities, never fragments, and `heron_method` hands it to the chat - a long one as a summary, then one stage at a time. `python brain/heron_skill.py` says whether every capability it needs is provided |
| Change the **Companion page** | [`mcp/companion/README.md`](../mcp/companion/README.md) | [40 — Heron Companion](40-heron-companion.md). It never talks to an AI, never prints, and never asks Revit through the pipe |
| Change **which Revit versions** are supported | [16 — Version Support](16-version-support-strategy.md) | `Directory.Build.props` maps release → runtime. `revit-version-support` skill has the API breaks |
| Understand **why** a design is the way it is | [DECISIONS.md](DECISIONS.md) | Then the numbered document for that area |
| Find out **what is not proven yet** | `python tools/check-gaps.py` | [NEEDS-CHECKING.md](NEEDS-CHECKING.md). Never read a count out of prose |
| **Continue unfinished work** | [HANDOVER.md](HANDOVER.md) | [work-notes/](work-notes/README.md) for anything active |
| Know **what to run before pushing** | [`heron-ship`](../.claude/skills/heron-ship/SKILL.md) skill | It names the four gates you run before pushing - and every gate CI's job of that name actually decides on, which [`.github/workflows/gates.yml`](../.github/workflows/gates.yml) lists - how to state a change's intent and capture its evidence, and the checks that need a machine this container has not got |

---

## D. Truth hierarchy — which source wins

**Two different questions**, and mixing them is how a defect gets promoted into policy.

```mermaid
flowchart LR
    subgraph AL ["What Heron is ALLOWED to do — top wins"]
        direction TB
        GR["<b>14 — Golden Rules</b><br/>21 rules"]
        CO["<b>The Constitution</b><br/>30 Articles · may not contradict a rule"]
        DE["<b>DECISIONS.md</b><br/>accepted decisions"]
        GR --> CO --> DE
    end
    subgraph AC ["What Heron ACTUALLY DOES — top wins"]
        direction TB
        CD["<b>The code</b><br/>and tool output from it"]
        PF["<b>A recorded proof</b><br/>named model · negative case · fingerprint"]
        MD["<b>Metadata</b><br/>a fragment's heron-status"]
        CD --> PF --> MD
    end
    IN["<b>The intent</b><br/>docs/00 to 00e and the numbered documents"]
    CX["<b>Only context</b><br/>registers · handover · work notes"]
    DE --> IN --> CX
    CD -.->|"a conflict is a DEFECT in the code,<br/>never a change to the rule"| AL

    classDef heron fill:#FD641A,stroke:#0F0F10,stroke-width:2px,color:#0F0F10
    classDef good fill:#3ECF8E,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef quiet fill:#F7F5F2,stroke:#0F0F10,stroke-width:1px,color:#0F0F10,stroke-dasharray:4 3
    class GR,CO,DE heron
    class CD,PF,MD good
    class IN,CX quiet
    style AL fill:#FFFFFF,stroke:#0F0F10,color:#0F0F10
    style AC fill:#FFFFFF,stroke:#0F0F10,color:#0F0F10
```

<details>
<summary>Same thing as plain text</summary>

```text
ALLOWED to do (top wins)       Golden Rules  >  Constitution  >  DECISIONS.md  >  the intent  >  context
ACTUALLY DOES (top wins)       the code and its tool output  >  a recorded proof  >  metadata
Where the two lists meet       code that breaks a rule is a defect; the rule is never edited to match it
```

</details>

### What Heron is *allowed* to do

1. [**14 — Golden Rules**](14-golden-rules.md) — 21 rules, all official.
2. [**HERON_CONSTITUTION.md**](../HERON_CONSTITUTION.md) — 30 Articles, binding. It is the run-time
   subset of the rules, and its own Amendment section says *"An Article may not contradict a Golden
   Rule"* ([D-43](DECISIONS.md)) — so where the two disagree, the rule wins and the Article is the defect.
3. [**DECISIONS.md**](DECISIONS.md) — accepted decisions. The Constitution and the Golden Rules win over
   it (its own header); it wins over the specification, the registers and every work note.

*This list put the Constitution first until 2026-10-18, against the Amendment section quoted above.*

**An implementation that conflicts with these is a defect.** Running code does not silently amend
policy, and a rule is never edited to match code that broke it.

### What Heron *actually does* right now

1. **The code**, and tool output derived from it — `heron_fragment.py`, `check-gaps.py`, `agent-count.py`.
2. **A recorded proof** against a named model, with a negative case and a fingerprint.
3. **Metadata** — a fragment's own `heron-status`.

These can correct an out-of-date sentence, and routinely do. But **a passing checker proves only what
it implements**: `check-structure.py` exiting 0 says the layering holds, not that the code is right.

### What explains the intent

Specifications and permanent architecture — the numbered documents, `docs/00`–`00e` and `docs/01`
onward; [Every document](guide/all-documents.md) says which of them are research or a design not yet
built.

- **Historical specifications keep their historical wording.** Where one is superseded, point at the
  deciding decision rather than rewriting the history.
- **The one exception is [D-139](DECISIONS.md#d-139--the-four-parts-of-the-specification-are-corrected-in-place-where-a-fact-is-wrong-or-an-accepted-decision-settled-it-and-the-original-words-stay-beside-the-correction)**,
  for the four parts `00` to `00d`: a wrong fact, or words an accepted decision settled, is corrected in
  place with the original kept beside it, struck through, and a dated note naming the evidence.
- A policy choice no decision has made is not corrected; it goes to [OPEN-QUESTIONS](OPEN-QUESTIONS.md).

### What is only context

Registers ([NEEDS-CHECKING](NEEDS-CHECKING.md), [FRAGMENT-ISSUES](FRAGMENT-ISSUES.md),
[OPEN-QUESTIONS](OPEN-QUESTIONS.md)), the [handover](HANDOVER.md), and everything in
[work-notes/](work-notes/README.md). Useful, dated, and never authority.

**A retrieval or vector index is a derived view, never canonical** — [Golden Rule 11](14-golden-rules.md).

### Authority and lifecycle are DIFFERENT questions, and this is where they get confused

**The four lists above rank files by AUTHORITY — which one wins when two disagree. They say nothing
about WHERE A FILE LIVES.** That is a second question with a different answer.

| The question | What it decides | The test |
|---|---|---|
| **Authority** | Which source wins in a disagreement | The four lists above |
| **Lifecycle** | Which folder the file lives in | **Is this file expected to be DELETED once its work is done?** |

It is a fair mistake to mix them, because the grouping invites it: *"only context"* puts
[FRAGMENT-ISSUES](FRAGMENT-ISSUES.md), [NEEDS-CHECKING](NEEDS-CHECKING.md),
[OPEN-QUESTIONS](OPEN-QUESTIONS.md), the [handover](HANDOVER.md) and everything in
[work-notes/](work-notes/README.md) on one line. **By authority they ARE one kind of thing. By lifecycle
they are two.**

- **`docs/work-notes/` is defined by its ending.** Its lifecycle is
  `active → blocked or completed → knowledge preserved → retired`, and *retired* means **deleted**. A
  note there is scaffolding: before it goes, the lasting part of it is moved *somewhere permanent*.
- **The registers are that somewhere.** `FRAGMENT-ISSUES`, `NEEDS-CHECKING`, `OPEN-QUESTIONS` and
  `PROPOSALS` are where a work note's knowledge goes to survive. They are never deleted, which is
  exactly why they do not live in the folder that empties itself. Putting them there would file the
  destination inside the bin.
- **So a file in `docs/` that WILL be deleted is in the wrong place**, and two were:
  `FRAGMENT-REVIEW-PLAN-CHATGPT-2026-09-07.md` and `PROMPT-fragment-validation-agent.md` moved to
  `work-notes/plans/` on 2026-09-10. Both are one-time jobs that end in deletion - and both ended
  there: the second on 2026-11-21, the first on 2026-12-04, each retired once its lasting parts were
  kept elsewhere.
- **[`HANDOVER.md`](HANDOVER.md) is the one deliberate exception, and it is not a quiet one.** Its own
  first line says *"It is a work note, not specification"* — true, and it stays in `docs/` anyway
  because it is the documented cold start and **sixteen files reference it, two of them tools**
  (at 2026-09-10). The reason, and the command that derives that number, are recorded in
  [work-notes/README](work-notes/README.md) rather than left to be rediscovered.

**Before moving anything on the strength of this section, read
[`work-notes/README.md`](work-notes/README.md) first** — it owns the list of what goes there, and the
answer is decided by that list, not by how operational a file feels.

### When two sources disagree

Record **both**, name the governing decision, name the observed evidence, and name who resolves it.
Do **not** pick whichever makes the cleanup easier, and do not close a policy conflict by yourself.

---

## E. Routes by role

| Role | Read, in order |
|---|---|
| [BIM modeller or coordinator](#bim-modeller-or-coordinator) | [Using Heron](guide/using-heron.md) → [01 — Vision & Principles](01-vision-and-principles.md) → [What is proven](guide/what-is-proven.md) → [NEEDS-CHECKING.md](NEEDS-CHECKING.md) |
| [BIM manager](#bim-manager) | [16 — Version Support](16-version-support-strategy.md) → [12 — Security & Permissions](12-security-and-permissions.md) → [HERON_CONSTITUTION.md](../HERON_CONSTITUTION.md) |
| [Developer](#developer) | This file's §B and §C → [`CONTRIBUTING.md`](../CONTRIBUTING.md) → the README of the folder you are changing → [`heron-ship`](../.claude/skills/heron-ship/SKILL.md) before you push |
| [AI agent](#ai-agent) | [**AGENTS.md**](../AGENTS.md) first |
| [Project owner](#project-owner) | [HANDOVER.md](HANDOVER.md) → [work-notes/](work-notes/README.md) → `python tools/check-gaps.py` |

### BIM modeller or coordinator

**What matters to you: read and write are different things, and what keeps you safe is the switch, not
the library.**

- Heron reads the model and changes nothing until the **Changes** switch is on, in Heron's Settings
  window ([D-150](decisions/D-150.md)) — `write.enabled`, **`false`** by default whatever the fragment
  says ([D-19](DECISIONS.md)).
- With it on, a change from the chat runs inside one named `TransactionGroup` that is one entry in
  Revit's undo list, whatever the capability's status - a label that gates nothing; a `PUBLISH` or
  `ADMIN` one also needs its own switch ([D-249](decisions/D-249.md), after [D-246](decisions/D-246.md), which
  superseded [D-117](DECISIONS.md)).
- While **Ask to Keep** is on, Revit shows the change and asks **Keep or Discard** before it is kept
  ([D-126](DECISIONS.md), [D-138](DECISIONS.md)).
- **All six rows of [Group D](needs-checking/group-d.md) passed on 2026-10-17 in Revit 2024** — `D3`,
  the tape measure on the move, read +200.0000 mm with the pinned control unmoved, and one Ctrl+Z put it
  back. Still owed: any other release, a duct joined to a fitting, and a failure forced mid-move
  (golden `G-12`).

A fragment marked `DRAFT` **is not proven as it stands** — it is new, or its code changed under its
proof. It runs and is kept as a `PROVEN` one is, and the reply says it is not proven, so check the
result ([D-249](decisions/D-249.md)). Derive how many are which
rather than believing any number typed here:

```bash
grep -h '^heron-status:' brain/fragments/*/fragment.yaml | sort | uniq -c
```

A proof is a recorded run against a **named real model**, with a case that was supposed to fail and
did. It is not a compile and not a passing test.

### BIM manager

[16 — Version Support](16-version-support-strategy.md) for what is supported ·
[12 — Security & Permissions](12-security-and-permissions.md) for approval and data scope ·
[HERON_CONSTITUTION.md](../HERON_CONSTITUTION.md) for the binding rules.

**Declared support and tested releases are not the same list**, and there are several tested lists
rather than one:

| What was tested | Releases | Evidence |
|---|---|---|
| **The compile gate**, on every push | 2020–2027 | `python tools/check-compile.py` |
| **The add-in deployed, loaded and its tab checked** on the owner's PC, 2026-09-19, on all three releases installed there | 2020, 2024, 2027 | [`A12` and `A13`](NEEDS-CHECKING.md) |
| **The add-in loaded on the owner's laptop**, 2026-10-17 — and on 2026 no fragment could run; the repair is in code and has not been run in Revit | 2020, 2024, 2026, 2027 | [Group EQ](needs-checking/group-eq.md) · [row 5b-575](fragment-issues/section-5b-rows-551-575.md) · [Group GW](needs-checking/group-gw.md) |
| **The Keep or Discard box and the rails around it**, 2026-10-18 | 2024, 2027 | [Group ET](needs-checking/group-et.md) |
| **Fragment proofs** — nearly every one names Revit 2020 or Revit 2024 | derived, never typed | the command at the top of [Group EQ](needs-checking/group-eq.md) |

- **Which release each fragment proof names is derived** by the command at the top of
  [Group EQ](needs-checking/group-eq.md), never typed here. Run on 2026-11-12 it named 2020, 2024, one
  proof on 2022 and one on 2026, and none on 2021, 2023, 2025 or 2027.
- **Some cards now carry a second release under `proof.releases`** ([D-131](DECISIONS.md)), each signed
  by Ajmal PS on 2026-11-12 for Revit 2024 beside a Revit 2020 proof, and each entry names its own model.
  `grep -l '^  - release:' brain/fragments/*/fragment.yaml` lists them (a bare `releases:` also matches a
  line of prose in one card's comment).
- This paragraph said *"proven on 2020 and 2024 only"* and *"no fragment yet carries a `proof.releases`
  entry"*, as measured on 2026-10-18, until 2026-11-12.

### Developer

This file's §B and §C → [`CONTRIBUTING.md`](../CONTRIBUTING.md) → the README of the folder you are
changing → the [`heron-ship`](../.claude/skills/heron-ship/SKILL.md) skill before you push. The short
version, with the route drawn: [Changing Heron](guide/changing-heron.md).

### AI agent

[**AGENTS.md**](../AGENTS.md) first. It is short and it is the only file written for you.

### Project owner

[HANDOVER.md](HANDOVER.md) answers *what is going on* ·
[work-notes/](work-notes/README.md) answers *what is being worked on* ·
`python tools/check-gaps.py` answers *what is genuinely unfinished versus only waiting for a machine*.

---

## F. Words used here

Full definitions: [15 — Glossary](15-glossary.md). The ones that cause the most confusion:

| Term | In one line |
|---|---|
| **Fragment** | One reusable unit of implementation — C# plus its card, `fragment.yaml`, in `brain/fragments/<name>/`. The thing that does the work |
| **Capability** | *What you want done*, named without naming who does it — `FILTER_ELEMENTS_BY_CATEGORY`. Skills and the chat ask for these, never for a fragment |
| **Skill** | What a user can ask for in their own words, in `brain/skills/`. Names capabilities, never fragments; a job of several steps is a skill, and `heron_method` hands it over (a long one a stage at a time). Not the house rules in `.claude/skills/` |
| **Door** | One of the three MCP tools a fragment is run through — `revit_read`, `revit_show`, `revit_change` — each with a ceiling on the risk it will run |
| **Host** | The AI application providing the conversation — Claude Code ([D-01](DECISIONS.md)). Not part of Heron |
| **MCP** | The tool interface between the host and Heron |
| **Bridge** | The local named pipe carrying a request into Revit. Never a network socket |
| **ExternalEvent** | The only safe way to reach the Revit API — it schedules work onto Revit's main thread |
| **Proof** | A recorded run against a **named real model**, with a negative case and a staleness fingerprint. A compile is not a proof; a passing test is not a proof ([D-30](DECISIONS.md)) |
| **Keep or Discard** | Revit's own question after a change from the chat, while **Ask to Keep** is on: nothing is kept until the modeller chooses Keep ([D-126](DECISIONS.md), [D-138](DECISIONS.md)) |

---

↑ [Documentation](README.md) · [Home](../README.md)
