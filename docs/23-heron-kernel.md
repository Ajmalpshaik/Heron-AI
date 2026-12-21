# 23 — Heron Kernel & Workflow Engine

> Derived from [Master Requirements Part 4](00d-additional-requirements.md) §1–§8, §20–§26, §36, §48.
> **[NOTE]** blocks are engineering commentary added during review.
>
> The Kernel is the largest structural addition in Part 4 and the one that most changes how the
> code will be laid out.

---

## 1. The Kernel

```mermaid
flowchart TB
    M01["Configuration"] --- K
    M02["Identity"] --- K
    M03["Permissions"] --- K
    M04["Event Bus"] --- K
    M05["Agent Registry"] --- K
    M06["Skill Registry"] --- K
    M07["Fragment Registry"] --- K
    K(["<b>Heron Kernel</b><br/><i>every module talks<br/>through it, never<br/>to each other</i>"])
    K --- M08["Tool Registry"]
    K --- M09["Memory Manager"]
    K --- M10["Workflow Manager"]
    K --- M11["State Manager"]
    K --- M12["Logging"]
    K --- M13["Security"]

    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef plat fill:#FFFFFF,stroke:#0F0F10,stroke-width:2px,color:#0F0F10
    class K plat
    class M01,M02,M03,M04,M05,M06,M07,M08,M09,M10,M11,M12,M13 user
```

<details>
<summary>Same thing as plain text</summary>

```text
Heron Kernel
├── Configuration      ├── Memory Manager
├── Identity           ├── Workflow Manager
├── Permissions        ├── State Manager
├── Event Bus          ├── Logging
├── Agent Registry     └── Security
├── Skill Registry
├── Fragment Registry
└── Tool Registry
```

</details>

> Every module communicates **through the Kernel** instead of directly depending on every other module.

**[NOTE]** This is the right call and it is worth being explicit about why, because "add a kernel" can
easily become "add a god object" — the exact thing [Golden Rule 2](14-golden-rules.md) forbids.

The distinction that keeps it healthy:

| The Kernel **does** | The Kernel **must never** |
|---|---|
| Hold the registries | Know what a duct is |
| Route events | Contain BIM logic |
| Resolve permissions | Contain Revit API code |
| Manage state and checkpoints | Decide *which* fragment is best (that is the RAG layer) |
| Provide identity, config, logging | Perform work itself |

**The Kernel is plumbing, not intelligence.** If a BIM concept ever appears inside it, the boundary has
been crossed. A useful test: the Kernel should compile and pass its tests with **no Revit knowledge
present at all** — which is already required by [D-06](DECISIONS.md), since the Kernel is Python and
cannot reference `Autodesk.Revit.*` anyway.

### Why it matters more than it looks

Without a Kernel, N modules can depend on N other modules — the dependency graph grows quadratically
and "replace the fragment store" eventually means touching thirty files. With one, every module depends
on the Kernel and nothing else. That is what makes [Golden Rule 15](14-golden-rules.md) —
*"agents, skills and fragments can be replaced without redesigning the system"* — achievable rather
than aspirational.

**[NOTE — interaction with [D-01](DECISIONS.md)]** Heron runs as a Claude Code plugin, and Claude Code
already provides conversation, subagent orchestration and tool routing. The Kernel does **not** duplicate
those. It owns what Claude Code has no opinion about: Heron's registries, Heron's permission model,
Heron's state and checkpoints, Heron's event bus and Heron's logging. The two compose cleanly —
Claude Code is the *host*, the Kernel is Heron's *spine*.

> **As built (2026-10-18): the parts exist, and there is no single Kernel object that every module talks
> through.**
>
> - **The C# half is [`platform/Heron.Core`](../platform/README.md).** It holds configuration, identity,
>   permissions, paths, the audit trail, the lease, the emergency stop, units, run records and the Tool
>   Registry (`HeronOperationRegistry`). It has no Revit reference, and
>   [`tests/Heron.Kernel.TestHost`](../tests/Heron.Kernel.TestHost/Program.cs) runs it with none. So the
>   test above holds, though this half is C#, not the Python the paragraph assumed. It sits at the bottom
>   of the stack and depends on nothing.
> - **The Python half is separate modules,** each DRAFT: the event bus
>   `heron_events.py`, the workflow engine
>   `heron_workflow.py`, the instruction registry
>   [`heron_instructions.py`](../brain/heron_instructions.py), feature flags
>   [`heron_flags.py`](../brain/heron_flags.py), the resource manager
>   `heron_resources.py` and the model router
>   `heron_router.py`. **2026-11-24:** the event bus, the workflow engine, the resource manager and the
>   router were retired and their code removed, by [D-198](decisions/D-198.md) and [D-199](decisions/D-199.md), because nothing called
>   them. The notes below that name one say what was built then.
> - **The registries are derived from files, not held**
>   ([D-40](DECISIONS.md#d-40--the-dependency-graph-is-sqlite-and-an-edge-is-derived-before-it-is-stored)).
>   Capabilities come from [`heron_capability.py`](../brain/heron_capability.py), skills from
>   [`heron_skill.py`](../brain/heron_skill.py), fragments from
>   [`heron_fragment.py`](../brain/heron_fragment.py), MCP tools from `heron_tools.TOOLS` and agents from
>   [28](28-agent-registry.md).
>
> Modules import one another directly. What holds the layering is
> [`tools/check-structure.py`](../tools/check-structure.py), which fails the build when one part depends on
> another it must not. Whether every module should go through one Kernel is left to the owner.

---

## 2. The five registries

| Registry | Answers | Detail |
|---|---|---|
| **Capability Registry** | *"What can I currently do?"* | [18 §2](18-agent-operating-system.md) |
| **Agent Registry** | *"Who can do it, and how well?"* | [18 §3](18-agent-operating-system.md) |
| **Skill Registry** | *"What can the user ask for?"* | [09](09-skills-and-fragments.md) |
| **Fragment Registry** | *"How is it actually implemented?"* | [09](09-skills-and-fragments.md) |
| **Tool Registry** | *"What may be called, at what risk level?"* | [04](04-heron-mcp.md) |

**[NOTE]** Part 4 §2's capability entry is worth quoting because it shows all five joining up:

| Field | Value | Resolved by |
|---|---|---|
| Capability | Select Ducts | |
| Provider | Revit Selection Agent | Agent Registry |
| Implementation | Fragment X | Fragment Registry |
| Skill | MEP Selection | Skill Registry |
| Supported | Revit 2020-2027 | |
| Status | PROVEN | lifecycle, see 24 |

One row, five registries, and it answers *"can I do this, with what, how well, on this Revit version?"*
in a single lookup. That lookup is the first step of the cost pipeline in
[19 §5](19-context-and-cost.md) — and it costs no model call at all.

---

## 3. Workflow Engine — separate from the Orchestrator

> The Orchestrator should not manually control every step.

The Workflow Engine manages: sequential tasks · parallel tasks · dependencies · retries · failures ·
approvals · timeouts · rollback · **checkpoints**.

**[NOTE]** Separating these two is a real improvement over the earlier documents, where the Orchestrator
did both. The split is:

| Component | Decides |
|---|---|
| **Orchestrator** | *What* should happen — which capability, which agents, which knowledge |
| **Workflow Engine** | *That it happens correctly* — ordering, retries, timeouts, rollback, resumption |

This is the difference between a plan and a plan's execution. Keeping them apart means the retry logic
is written once, in one place, rather than reinvented inside every multi-step workflow — and it keeps
the Orchestrator thin, which [Golden Rule 2](14-golden-rules.md) requires.

> **As built (2026-10-18):** the Orchestrator is the host
> ([D-01](DECISIONS.md#d-01--execution-host-claude-code-plugin)). For a job of several steps, Heron hands
> the host the method through `heron_method`: what must be true first, the steps in order, and each
> capability with its risk ([04 §8.7](04-heron-mcp.md#87-a-new-pc-as-quick-as-the-old-one--built-2026-10-09)).
> The Workflow Engine with checkpoints is `heron_workflow.py`
> (DRAFT). No tool the server serves calls it yet: `grep -l 'heron_workflow' mcp/server/*.py` prints
> nothing - the tools have been in more than one file since 2026-11-11 (`heron_tools.SERVER_FILES`).
> **2026-11-24:** it was retired and its code removed by [D-199](decisions/D-199.md).

---

## 4. Checkpoints and resume — **the most practically valuable item in Part 4**

```text
Step 1 ✓   Step 2 ✓   Step 3 ✓   Step 4 FAILED
```

> After fixing Step 4: **continue from Step 4**, not restart everything.

**[NOTE]** This matters enormously for the new-tool pipeline, which is 18 stages
([11 §3](11-orchestration-and-workflows.md)). Failing at Build and discarding twelve stages of
completed work is both expensive and demoralising — and it is expensive in *real money*, since several
of those stages are T3 agentic loops.

Requirements for checkpoints to actually work:

1. **Every stage output is persisted**, not held in memory. A Revit crash mid-workflow must not lose it.
2. **Checkpoints are content-addressed** — if an earlier stage's *input* changed, its cached output is
   invalid and the stage re-runs. Otherwise "continue" silently builds on stale work.
3. **Checkpoints are scoped to a Workflow ID** ([21 §13](21-resilience-and-operations.md)), so the audit
   log and the checkpoint store share one key.
4. **A paused workflow is visible.** The user should be able to ask *"what is Heron waiting on?"* and
   get an answer, rather than discovering a task silently died three days ago.

Together with §20 Task Memory, this makes *"Continue."* a first-class command.

---

## 5. Agent communication protocol — extended

Part 4 §4 extends the Part 2 message shape:

| Direction | Fields |
|---|---|
| **In** | Task · Context · Input · Required Output · Constraints · Knowledge · Permissions · **Deadline** |
| **Out** | Status · Result · **Evidence** · Errors · **Confidence** · Changes · **Next Action** |

**[NOTE]** Three of these are new and each earns its place:

- **`Permissions` in, explicitly** — the agent is *told* what it may do, rather than assuming. This is
  §57's least-privilege made concrete, and it pairs with the boundary enforcement in
  [12 §3](12-security-and-permissions.md): the agent is told, *and* the add-in enforces. Belt and braces.
- **`Deadline` in** — makes timeouts a contract term rather than an afterthought. Essential once the
  Workflow Engine owns timeouts.
- **`Evidence` out** — see §6 below. The single best addition in Part 4.

---

## 6. Evidence System — **the best idea in Part 4**

> *"This fragment was selected because it supports Revit 2020–2027 and has 98 successful executions."*

**[NOTE]** This is what turns Heron from a black box into something a professional can actually trust
with a deliverable. A BIM coordinator asked to sign off on a model does not need to see the agent chain
— but they absolutely need to be able to ask *"why did it pick that?"* and get a real answer.

It is also cheap: every field in that sentence already exists in the registries. Evidence is a
**rendering of data Heron already has**, not new machinery.

Evidence should be recorded for: which capability matched · which fragment was chosen and why · which
knowledge scope it came from · what its trust level and success history are · what was rejected and
why · which permission decisions were made.

**[NOTE]** Evidence and Confidence (§5) work together, and the document is right that
**confidence must not replace validation**:

```text
AI confidence + Technical validation + Testing
```

High confidence with no evidence is exactly the failure mode to design against — a model asserting
something plausible with nothing behind it. Requiring evidence alongside confidence makes the assertion
checkable. Recommendation: **for any `MODIFY` operation, an answer with no evidence is refused, not
downgraded.**

> **As built (2026-10-18):** an answer from `revit_read` or `revit_show` says how far the fragment it
> ran is proven. It is `PROVEN` on a named model and unchanged since, or `PROVEN` with its code moved
> since the proof, or never proved
> ([04 §8.1](04-heron-mcp.md#81-a-door-that-only-reads--revit_read)). A kept change names a **run
> record** that holds every element id and the whole reply, and `heron_run_record` reads it back without
> Revit ([`HeronRuns.cs`](../platform/Heron.Core/HeronRuns.cs)). A fragment's status gates nothing: a
> DRAFT's change is kept exactly as a PROVEN one's ([D-249](decisions/D-249.md), after [D-246](decisions/D-246.md), which
> superseded [D-117](DECISIONS.md#d-117--a-change-is-kept-only-from-a-fragment-whose-proof-still-stands)).

---

## 7. Immutable provenance

**Fragment F-001**

| Version | Change |
|---|---|
| v1.0 | Created |
| v1.1 | Revit 2021 fix |
| v1.2 | Revit 2023 support |
| v1.3 | Performance improvement |

> **Never silently overwrite important knowledge.**

**[NOTE]** This is [Golden Rule 4](14-golden-rules.md) and [Golden Rule 10](14-golden-rules.md) applied
to storage. If fragments are stored as files in git ([09 §4](09-skills-and-fragments.md)), most of this
comes free — git *is* an immutable provenance store, and a fragment's history is `git log` over its
folder.

That is a strong argument for the file-based fragment format over a database-only one: provenance,
diffing, review and rollback all arrive without being built.

> **As built (2026-10-18):** fragments are files in git, and a fragment's history is `git log` over its
> folder ([09 §4](09-skills-and-fragments.md#4-knowledge-identity-30)). A proof carries the fingerprint
> of the code it proved, so a change to the code makes the proof stale, and the reply says so
> ([D-30](DECISIONS.md#d-30--a-fragment-is-promoted-by-one-recorded-proof-not-by-a-count-of-runs)).

---

## 8. AI Model Abstraction Layer — **resolves an open tension**

```text
Heron AI Interface -> Model Router -> Provider Adapter -> Model
```

> Do not hard-code Heron around one AI provider.

**[NOTE — this closes [Q-30](OPEN-QUESTIONS.md)]**

The tension recorded in [D-11](DECISIONS.md) was that a Heron-owned Model Router duplicates Claude Code,
which already chooses the model. The abstraction layer resolves it cleanly, because it separates two
things that were conflated:

| Layer | Owner |
|---|---|
| **Heron AI Interface** — *"this task needs strong reasoning"* | Heron. Always. |
| **Provider Adapter** — *"which model, from which provider"* | The host, when hosted; Heron, for its own batch work |

Heron declares **intent**; resolution is pluggable. Under [D-01](DECISIONS.md) Claude Code resolves
conversational work, and Heron's Python side can resolve its own batch work (embedding, classification,
bulk scoring) through the same interface — without either half hard-coding a model id.

This also makes §25's local/cloud routing a configuration choice rather than an architectural one,
which matters directly for the confidentiality question ([Q-12](OPEN-QUESTIONS.md)): a project marked
confidential selects a local provider adapter, and nothing above that layer needs to know.

> **As built (2026-10-18):** `heron_router.py` (DRAFT) declares the intent
> and chooses who chooses, never a model. Heron makes no model call of its own
> ([D-58](DECISIONS.md#d-58--heron-measures-what-it-can-see-and-the-cost-meter-belongs-to-the-host)).
> Its batch work, the embeddings, runs on the machine with no provider at all
> ([D-24](DECISIONS.md#d-24--embeddings-are-computed-locally-by-default),
> [D-26](DECISIONS.md#d-26--the-model-file-is-never-uploaded)). One provider adapter is built,
> `heron_provider.py` (DRAFT): a local Ollama on `127.0.0.1` only. Nothing
> in `brain/` or `mcp/server/` imports it, and it has not met a provider
> ([37](37-the-provider-adapter.md)). **2026-11-24:** both were retired and their code removed by
> [D-198](decisions/D-198.md); the host alone chooses the model.

---

## 9. Prompt / Instruction Registry

> Do not scatter prompts throughout the code.

A controlled registry for system instructions · agent instructions · skill instructions · coding rules ·
BIM language rules — **versioned and tested**.

**[NOTE]** Underrated, and cheap to do from day one. Scattered prompts are the single most common reason
an AI system becomes unmaintainable: behaviour changes and nobody can find which string caused it.

Three properties worth designing in:

1. **Versioned**, so a behaviour change is a diff with an author and a date.
2. **Testable** — each instruction has evaluation cases ([13](13-testing-and-quality.md)), so a
   "small wording improvement" that breaks intent detection is caught.
3. **Composable** — the [Constitution](../HERON_CONSTITUTION.md) rules relevant to an agent are
   assembled into its instructions from one source, rather than copy-pasted into each.

> **As built (2026-10-18):** built as [`brain/instructions/`](../brain/instructions/), with
> `host.chat`, `agent.base`, `agent.read` and `agent.modify`, and
> [`heron_instructions.py`](../brain/heron_instructions.py), which validates them and runs their cases.
> `host.chat` is every chat's server instructions. The Constitution's Articles are assembled into it at
> start-up, never copied, and [`tests/test_instructions.py`](../tests/test_instructions.py) holds its word
> budget ([04 §8.3](04-heron-mcp.md#83-the-rules-reach-the-ai--the-servers-instructions)).

---

## 10. Resource Manager

Monitors CPU · RAM · disk · AI usage · vector DB load · **Revit responsiveness**.

> If Revit is busy, background jobs reduce or pause automatically.

**[NOTE]** Revit responsiveness is the important signal and the least obvious one. Revit is
single-threaded for API work and heavily single-threaded for regeneration; a machine can look idle on
CPU while Revit is unresponsive to the user.

Practical measures: time since last successful `ExternalEvent` execution, and whether a modal dialog is
open. Both are already needed by the health system ([03 §3](03-heron-revit.md)) and by the "Revit is
busy" state ([04 §6](04-heron-mcp.md)). One signal, three consumers.

> **As built (2026-10-18):** `heron_resources.py` (DRAFT) reads CPU, RAM
> and disk where the platform offers them, and reports what it cannot see as unmeasured (*retired
> 2026-11-24 by [D-198](decisions/D-198.md)*). *Revit is busy*
> is answered in the add-in instead: the dispatcher tells a request Revit never picked up from one still
> running ([03 §4](03-heron-revit.md#4-note--critical-the-revit-api-threading-constraint)).

---

## 11. Feature flags

```text
SmartDimensioning = OFF
ExperimentalRAG   = ON
NewAgentSystem    = TEST
```

**[NOTE]** Feature flags pair naturally with **Shadow Mode** ([18 §4](18-agent-operating-system.md)) and
with **Safe Mode** ([21](21-resilience-and-operations.md)): a flag set to `TEST` is how a shadow-mode
component gets exercised on real requests without its output being used, and Safe Mode is a flag sweep
back to last-known-good.

They are also configuration, and therefore a security boundary
([21 §9](21-resilience-and-operations.md)) — flipping a flag is `ADMIN`, and no text Heron reads may
flip one ([Golden Rule 19](14-golden-rules.md)).

> **As built (2026-10-18):** [`heron_flags.py`](../brain/heron_flags.py) (DRAFT) holds the three states,
> refuses any other word, and lets only a person move a flag. The switches a modeller actually meets
> are the add-in's: Changes, Admin, Publish and Ask to Keep, in Heron's Settings window since
> 2026-11-07 ([D-150](decisions/D-150.md); on the ribbon until then)
> ([22 §3](22-users-modes-and-extensibility.md#3-the-three-modes)).
