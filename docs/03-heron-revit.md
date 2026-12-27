# 03 — Heron Revit (Part 1)

> Derived from [Master Specification](00-master-specification.md) §4 (Part 1), §11, §12, §13, §24.
> **[NOTE]** blocks are engineering commentary added during review. This document carries the
> hardest technical constraints in the whole platform — read it before designing anything else.

---

## 1. Responsibility

Everything that directly touches Revit: the add-in, ribbon, connection, document, views, elements, parameters, transactions, families, worksets, links, warnings, selection, model operations, the Revit API itself, Revit versions, and deployment.

## 1a. What actually goes inside Revit — and why it is tiny

**[NOTE]** Added 2026-08-27 from the owner's question: *inside Revit it installs only a small file, and
the whole brain works outside — right?* Yes. Measured, at Step 1:

| Assembly | Size | What it does |
|---|---|---|
| `Heron.Revit.Addin.dll` | ~15 KB | Ribbon, Connect, Status. Step 2 adds the `ExternalEvent` handler |
| `Heron.Bridge.dll` | 12.5 KB | The named-pipe server |
| `Heron.Core.dll` | 9.5 KB | Paths, config, identity |

**Under 40 KB inside Revit.** No RAG, no vector store, no fragments, no skills, no model calls, no
knowledge of what a duct is.

> **As built (2026-10-18):** the table above is the Step 1 measurement, and the add-in has grown since.
> **It now compiles and runs fragments.** The library stays outside, in `brain/fragments/`. When a
> fragment runs, its C# crosses the pipe, and the add-in compiles it in Revit's process with Roslyn
> ([D-28](DECISIONS.md#d-28--generated-code-is-c-compiled-at-run-time-in-process),
> [`RevitFragment.cs`](../revit/Heron.Revit.Addin/RevitFragment.cs)). On Revit 2025 and later the
> compiler ships beside the add-in as `Heron.Scripting` ([revit/README](../revit/README.md)). The
> add-in also holds the Settings window and its switches ([D-150](decisions/D-150.md)), the Keep or
> Discard box, the run clock, the run guard and the dialog watch. Take its size from a build, never from this table. **What still holds:** no RAG, no
> vector store, no skills, no model calls, and no knowledge of what a duct is beyond the fragment it is
> handed.

### Why it must stay this small

Three reasons, and each is a real constraint rather than a preference:

1. **An assembly loaded into Revit cannot be unloaded.** Every change to the add-in needs a Revit
   restart ([07 §7](07-installation-and-update.md)). Whatever lives here is the most expensive code in
   the platform to change, so as little as possible should live here.
2. **It must be built once per Revit generation** — `net472`, `net48`, `net8.0-windows`,
   `net10.0-windows` ([16](16-version-support-strategy.md)). Everything inside Revit is multiplied by
   the version matrix. Everything outside is written once.
3. **It runs inside Revit's process.** A crash here takes Revit down with the user's model open. Small
   and dull is a safety property.

> **Put as little as possible inside Revit, because everything inside Revit is expensive to change,
> multiplied by the version matrix, and dangerous when wrong.**

### One correction — **the add-in never touches the network**

The owner's phrasing was *"that MCP connecting to the cloud"*. The add-in connects to **nothing**. It
opens a **local named pipe** and waits.

Verified rather than asserted: there is no `HttpClient`, `WebRequest`, `Socket`, `TcpClient` or any
`System.Net` type anywhere in `Heron.Revit.Addin` or `Heron.Bridge`. A named pipe has **no network
surface at all** ([D-02](DECISIONS.md)) — that was the reason for choosing it over localhost HTTP.
Check it again with
`grep -rn 'HttpClient\|WebRequest\|TcpClient\|System\.Net\.' revit --include=*.cs | grep -v /obj/`.

```text
CLOUD                  the model provider  -  only if configured that way
   |  HTTPS            and only Claude Code ever speaks to it
CLAUDE CODE            host, on the user's PC
   |  MCP (stdio, local)
HERON MCP SERVER       Python, on the user's PC  <- THE BRAIN LIVES HERE
   |                   also serves the Companion page, 127.0.0.1 only (D-108)
   |  named pipe (local only, no network)
HERON ADD-IN           C#, inside Revit.exe      <- no network; compiles the fragment it is sent
   |  ExternalEvent
REVIT
```

**The Companion does not change this** ([D-108](DECISIONS.md#d-108--the-modeller-can-see-and-edit-herons-work-in-a-local-companion-page-and-the-chat-stays-the-only-place-to-talk-to-heron)).
Its web server runs in the chat's MCP process, on `127.0.0.1`. The add-in only writes a small state
file for it. The ribbon's Companion button hands the page's address to Windows, as a link in a dialog
does, and opens no socket itself
([`HeronCompanionCommands.cs`](../revit/Heron.Revit.Addin/HeronCompanionCommands.cs)).

**What this buys, and it is worth more than it looks:**

- The add-in **cannot phone home**, by construction rather than by policy. There is no code path that
  could, and a reviewer can verify that in a minute.
- On a restricted or air-gapped network, **the Revit half works unchanged**. Only the model provider
  needs reaching, and with local models ([Q-11](OPEN-QUESTIONS.md)) even that stops being true.
- A contractor's IT department can be told, accurately: *the thing installed into Revit opens no
  sockets, listens on no ports, and talks only to another process on the same machine.* That is a
  sentence worth being able to say ([12 §4](12-security-and-permissions.md)).

### What is deliberately outside

RAG, vector store, fragments, skills, memory, learning, the capability registry, the orchestrator,
standards, reporting — **all of it runs outside Revit**, in Python, where it can be changed without a
Revit restart, written once instead of per version, and crash without taking anyone's model with it.
The fragment *library* is outside too. Only the one fragment being run is compiled inside Revit, and a
changed fragment needs no Revit restart.

---

## 2. Revit Agent Department

| Agent | Responsibility | Likely tier |
|---|---|---|
| Revit Connection Agent | Is Revit reachable, is a session live | T1 |
| Revit Document Agent | Active document, open documents, doc state | T1 |
| Revit Application Agent | Application-level API surface | T1 |
| Revit UI Agent | UI-thread concerns, dialogs, task dialogs | T1 |
| Revit Ribbon Agent | Ribbon tab, panels, buttons | T1 |
| Revit Selection Agent | Read and set selection | T1 |
| Revit Element Agent | Element CRUD, geometry access | T1 |
| Revit Category Agent | Category resolution and mapping | T1 |
| Revit Parameter Agent | Read/write parameters, shared params | T1 |
| Revit Family Agent | Families, types, loading, placement | T1 |
| Revit View Agent | Views, sheets, view templates | T1 |
| Revit Workset Agent | Worksets, ownership, sync | T1 |
| Revit Link Agent | Linked models, coordination | T1 |
| Revit Transaction Agent | Transactions and transaction groups | T1 |
| Revit Warning Agent | Warnings, failure handling | T1 |
| Revit Performance Agent | Timing, element counts, cost limits | T1 |
| Revit Export Agent | Export operations | T1 |
| Revit Import Agent | Import operations | T1 |
| Revit API Agent | API knowledge and correct usage | T2 |
| Revit Version Agent | Which Revit versions are installed / targeted | T1 |
| Revit Compatibility Agent | Will this fragment run on this version | T1/T2 |
| Revit Deployment Agent | Build and deploy the add-in | T1 |

## 3. Revit Plugin Health

The **Revit Plugin Health Agent** verifies:

- Is Revit installed?
- Is the required Revit version available?
- Is the Heron Add-in installed?
- Is the Add-in loaded?
- Is the ribbon available?
- Is the MCP connection active?
- Is the correct MCP version running?
- Is the Revit document available?
- Are required tools registered?

**[NOTE]** Health must be a **single structured object** with one overall verdict plus per-check detail, not a wall of text. It is consumed by the installer, by the self-healing system, by the user-facing "is Heron working?" answer, and by the failure analyser. One shape, four consumers.

> **As built (2026-10-18):** [`heron_health.assess()`](../mcp/server/heron_health.py) gives one state for
> each part and one overall: HEALTHY, WARNING, DEGRADED or FAILED. No Revit connected is a WARNING, not
> a failure. The chat reaches it through `revit_health`, and `heron_diagnose` asks every layer in turn
> for *"diagnose Heron"*. A bridge on another protocol version is refused with *"Restart that Revit to
> finish updating"* ([04 §5](04-heron-mcp.md#5-note-version-compatibility-triangle)).

---

## 4. **[NOTE — CRITICAL]** The Revit API threading constraint

**This is the constraint the entire platform is built around, and the master specification does not mention it.**

The Revit API can only be called:

- from the **Revit main thread**, and
- inside a **valid Revit API context** — i.e. within an `IExternalCommand.Execute`, an `IExternalEventHandler.Execute`, an `Idling` handler, or a document/application event handler.

An MCP server is a **separate process**. It cannot call the Revit API. Not from a background thread, not by holding a `Document` reference, not ever. Attempting it throws `InvalidOperationException` or corrupts the session.

### Consequence

Every single Revit operation must be **marshalled back onto the Revit main thread**. The standard mechanism is:

```mermaid
flowchart TD
    EP["External process<br/><i>the MCP server</i>"]
    LI["Heron Add-in listener<br/><i>background thread inside Revit.exe</i>"]
    EV["ExternalEvent.Raise()<br/><i>one event, one queue — RevitDispatcher.cs</i>"]
    HA["IExternalEventHandler.Execute(UIApplication)<br/><i>do the real Revit work here</i>"]
    RS(["result → back through IPC → MCP → AI"])

    EP -->|"IPC — see §5"| LI
    LI -->|"enqueue request"| EV
    EV -->|"Revit calls back on the main thread, in API context"| HA
    HA --> RS

    classDef host fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:1.5px,color:#F7F5F2
    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    class EP host
    class LI,EV addin
    class HA revit
    class RS user
```

<details>
<summary>Same thing as plain text</summary>

```text
External process (MCP server)
        |
        |  IPC (see §5)
        v
Heron Add-in listener (background thread inside Revit.exe)
        |
        |  enqueue request
        v
ExternalEvent.Raise()       one event, one queue - RevitDispatcher.cs
        |
        |  Revit calls back on the main thread, in API context
        v
IExternalEventHandler.Execute(UIApplication)
        |
        |  do the real Revit work here
        v
result -> back through IPC -> MCP -> AI
```

</details>

### Rules this forces

1. **One request queue, one `ExternalEvent`, one handler.** Not one event per operation — Revit has a limited appetite for registered external events, and a single queue makes ordering, cancellation and timeouts tractable.
2. **Every operation is asynchronous from the caller's point of view.** The MCP tool call returns after the round-trip completes; the tool layer must own timeouts.
3. **`ExternalEvent.Raise()` is a request, not a guarantee.** Revit fires it when idle. If a modal dialog is open, or the user is mid-command, nothing happens until they finish. Heron must detect and surface "Revit is busy" rather than hanging.
4. **Nothing may block the Revit main thread.** No synchronous waits inside the handler. A long operation reports progress and yields.
5. **Never cache a `Document` or `Element` across handler invocations.** Cache `UniqueId` strings and re-resolve. See §7.

**[NOTE]** An alternative to `ExternalEvent` is the `Idling` event, which lets Heron poll a queue. It is more forgiving about API context but fires constantly and is easy to abuse into a performance problem. Recommendation: `ExternalEvent` as the primary mechanism, `Idling` only for lightweight liveness/heartbeat. Tracked as [Q-4](OPEN-QUESTIONS.md).

> **As built (2026-10-18):** Q-4 is answered: `ExternalEvent`, one queue, one handler
> ([D-09](DECISIONS.md#d-09--revit-thread-marshalling-externalevent),
> [`RevitDispatcher.cs`](../revit/Heron.Revit.Addin/RevitDispatcher.cs)). `Idling` does two light jobs.
> Once a second it writes which model and view are in front, for the Companion
> ([D-108](DECISIONS.md#d-108--the-modeller-can-see-and-edit-herons-work-in-a-local-companion-page-and-the-chat-stays-the-only-place-to-talk-to-heron)
> point 4). It has read no selection since 2026-10-04, when the owner took the Selected card off the
> page (`WatchSelection` is false in
> [`HeronLiveState.cs`](../revit/Heron.Revit.Addin/HeronLiveState.cs),
> [40 §21.6](40-heron-companion.md#216-the-page-after-the-owners-first-test-2026-10-04)). It also ends
> a job's *keep the rest* grant once its ten quiet minutes are up
> ([D-138](DECISIONS.md#d-138--the-keep-or-discard-question-gets-a-switch-on-the-ribbon-and-its-box-can-keep-the-rest-of-one-job-without-asking)
> item 8). The Ask to Keep button whose label that kept current left the ribbon on 2026-11-07
> ([D-150](decisions/D-150.md)), so no button is repainted.
>
> - **Rule 3 is built.** The dispatcher keeps two waits apart. *Never picked up* means Revit is busy
>   (`revit.busyTimeoutSeconds`). *Started but not finished* means the work is slow
>   (`revit.operationTimeoutSeconds`). While a tool waits, the server tells the host that the wait goes
>   on ([04 §7.1](04-heron-mcp.md#71-the-first-half-is-built--heron-says-it-is-still-waiting-2026-10-17)).
>   A fragment that never ends is stopped by the run clock it carries
>   ([D-129](DECISIONS.md#d-129--a-fragment-that-never-ends-is-stopped-by-a-run-clock-it-carries-and-the-bridge-can-stop-heron-again)).
> - **Rule 4 has one deliberate exception.** Revit's Keep or Discard box
>   ([D-126](DECISIONS.md#d-126--revit-asks-the-modeller-keep-or-discard-before-a-change-from-a-chat-is-kept))
>   is shown inside the handler, with the transaction group still open, so the handler waits for the
>   modeller. The bridge gives such a job `revit.askTimeoutSeconds` on top of its operation timeout.

---

## 5. **[NOTE — CRITICAL]** Transport between the MCP server and the add-in

The spec assumes the bridge works but never defines it. Options:

| Transport | Pros | Cons |
|---|---|---|
| **Named pipes** (`\\.\pipe\heron`) | Windows-native, fast, no port conflicts, local-only by construction, ACL-securable | Windows-only (fine — Revit is Windows-only) |
| **Localhost HTTP / WebSocket** | Trivial to debug, any language, easy streaming | Port conflicts, firewall prompts, must bind `127.0.0.1` only, needs auth or any local process can drive Revit |
| **gRPC over localhost** | Typed contracts, streaming, codegen | Heavier, more moving parts |
| **File/socket hybrid** | Simple | Latency, polling, fragile |

**Recommendation: named pipes**, with the add-in as the pipe *server* (it has the longer lifetime and owns the Revit session) and the MCP server as the client. Local-only by construction removes an entire class of security problem, and pipe ACLs restrict access to the current user.

**Multi-instance problem:** a user can have Revit 2023 and Revit 2025 open at the same time, or two documents in one Revit. The pipe name must therefore encode the Revit version and process ID (`heron.{version}.{pid}`), and Heron must handle "which Revit do you mean?" as a first-class case — either by asking, or by binding to the session that has focus.

Tracked as decision **D-02**, [Q-2](OPEN-QUESTIONS.md).

> **As built (2026-10-18):** [D-02](DECISIONS.md#d-02--mcp--add-in-transport-named-pipes) accepted named
> pipes, and they were built as recommended. The add-in is the pipe server
> ([`BridgeServer.cs`](../revit/Heron.Bridge/BridgeServer.cs)), limited to the current user. The pipe is
> named `heron.{version}.{pid}` ([`BridgeIdentity.cs`](../revit/Heron.Bridge/BridgeIdentity.cs)). On
> *"which Revit?"*, the build asks and never guesses by focus: with more than one Revit connected,
> nothing is sent until the modeller chooses
> ([Constitution Article 12a](../HERON_CONSTITUTION.md), [25](25-multi-session-and-binding.md)). A
> second chat is refused rather than allowed to take over
> ([D-22](DECISIONS.md#d-22--a-second-chat-is-refused-not-allowed-to-take-over)).

---

## 6. **[NOTE — CRITICAL]** Undo, transactions, and the one-Ctrl+Z guarantee

The user must always be able to undo anything Heron did with **one** undo.

> **[Part 4 §12](00d-additional-requirements.md) adds a dedicated Transaction Safety Agent** —
> responsible for transaction handling, closure, rollback, failure handling and document state,
> **separate from general Revit API logic**. That separation is correct: transaction discipline is a
> safety concern, not an API concern, and giving it its own agent means it is testable in isolation and
> impossible to skip.
>
> The agent is the *vehicle*. The rule below is what it must guarantee — and none of the four
> specification documents states it.

Proposed hard rule, to become Golden Rule 16:

> Every Heron operation that modifies the model runs inside exactly one `TransactionGroup`, assimilated on success, named after what the user asked for.

So "move ducts 200 mm up" appears in Revit's undo stack as a single entry reading **"Heron: Move ducts 200 mm up"**, regardless of how many transactions the implementation used internally.

Rules:

1. Read-only operations open **no** transaction.
2. A failed operation **rolls back completely**. No partial model changes, ever.
3. `TransactionGroup.Assimilate()` on success; `RollBack()` on any failure.
4. Never leave a transaction open across an `ExternalEvent` boundary.
5. Failure handling (`IFailuresPreprocessor`) is explicit — silently swallowing Revit warnings is how models get quietly corrupted.

> **As built (2026-10-18):** the proposed rule is now
> [Golden Rule 16](14-golden-rules.md#16-one-user-action-one-undo--per-document) and
> [Constitution Article 8](../HERON_CONSTITUTION.md). `run_fragment_write` opens one `TransactionGroup`
> named `Heron: <name>` and assimilates it only when the change is kept
> ([`RevitFragment.cs`](../revit/Heron.Revit.Addin/RevitFragment.cs)). A fragment that must work in one
> of Revit's edit modes opens its own transactions inside that group
> ([D-112](DECISIONS.md#d-112--a-fragment-that-must-work-in-one-of-revits-edit-modes-opens-its-own-transactions-inside-herons-group),
> still **Proposed**: the code does it, and the owner has not yet accepted the decision).
> Before the group is kept, Revit may ask the modeller Keep or Discard (§10). A change kept without the
> box, under D-138's grant, is still its own group and its own undo entry.

---

## 7. **[NOTE]** Element identity across calls

`ElementId` is **not stable**. It is per-document and per-session, and it changes on copy/paste, on some sync operations, and between the central and local file.

- Use `Element.UniqueId` (a GUID-based string) for anything Heron stores, remembers, or sends across the IPC boundary.
- Resolve `UniqueId → Element` inside the handler, on demand.
- **Revit 2024 changed `ElementId` to 64-bit.** `ElementId.IntegerValue` was deprecated in favour of `ElementId.Value` (`long`). Any code targeting both 2023 and 2024+ needs conditional compilation or reflection. This is a concrete, immediate example of the reverse-compatibility problem in §11 of the spec.

---

## 8. Version & runtime matrix

> **[D-05](DECISIONS.md), 2026-08-27: Heron supports Revit 2020 through the latest release, and every future release.**
>
> Full strategy — multi-targeting, adapter layer, build matrix, test tiering, annual release routine —
> is in **[16 — Version Support Strategy](16-version-support-strategy.md)**. The summary below is the
> constraint; that document is the plan.

**[NOTE — must verify, do not guess]** The spec correctly says the matrix must be **determined from the build environment, not guessed**. Below is the *starting hypothesis to verify against the installed SDKs* — it must not be treated as fact until checked.

| Revit | Runtime (to verify) | Notes |
|---|---|---|
| 2020 | .NET Framework 4.7.2 | |
| 2021 | .NET Framework 4.8 | |
| 2022 | .NET Framework 4.8 | |
| 2023 | .NET Framework 4.8 | |
| 2024 | .NET Framework 4.8 | `ElementId` becomes 64-bit |
| 2025 | .NET 8 | **Hard runtime break** |
| 2026 | .NET 8 | |
| 2027 | unknown | Do not assume |

### The .NET 8 break is the biggest single compatibility fact in the project

Revit 2025 moved from .NET Framework to .NET. **One assembly cannot target both.**

**Settled approach:** multi-targeting from a single source tree —
`<TargetFrameworks>net48;net8.0-windows</TargetFrameworks>` — with per-version compilation symbols and
all version-conditional code confined to an adapter layer. Branch-per-version is explicitly rejected:
a fix would have to be cherry-picked into seven branches forever, and Golden Rule 4 would become
unverifiable because there would be no single thing to test.

**Sequencing:** supporting all eight versions is a requirement of the finished platform, not of the
first commit. The vertical slice is built and proven on **one** version with the multi-target structure
already in place, then the second runtime is added, then the rest fan out. See
[16 §8](16-version-support-strategy.md).

> **As built (2026-10-18):** the hypothesis table is confirmed in [16 §1](16-version-support-strategy.md),
> and Revit 2027 runs on .NET 10. The source tree is one, as settled, but it is built **once per
> release** rather than through a `<TargetFrameworks>` list: `dotnet build -p:RevitVersion=20xx`, with
> [`Directory.Build.props`](../Directory.Build.props) mapping each release to its runtime (`HeronTfm`)
> and its compile symbols. CI's job *"The C# compiles, 2020 to 2027"*
> ([`gates.yml`](../.github/workflows/gates.yml)) runs `tools/check-compile.py` on every pull request
> and every push to `main`. A compile is not a proof, though. Which releases a real Revit has loaded
> the add-in on, and proved fragments on, is [NEEDS-CHECKING Group EQ](needs-checking/group-eq.md).

---

## 9. **[NOTE]** Worksharing / central models

Real projects are worksharing-enabled. Heron will hit:

- elements **owned by another user** → modification fails
- elements **not yet checked out** → needs a checkout request
- **sync with central** while Heron is mid-operation
- **workset visibility** hiding elements Heron expects to find

The Revit Workset Agent must handle ownership as a normal, expected outcome — not an error. And Heron must **never** trigger a Sync With Central on its own initiative. That is a `PUBLISH`-level action at minimum.

> **As built (2026-10-18):** both halves are now Constitution Articles: 10 (never sync, publish or share
> on Heron's own initiative) and 12 (ownership is a normal outcome). Article 10 has code behind it.
> While a job runs, the run guard cancels a save, sync, export or print that the job's operation does
> not allow ([`HeronRunGuard.cs`](../revit/Heron.Revit.Addin/HeronRunGuard.cs),
> [`HeronRunPolicy.cs`](../revit/Heron.Revit.Addin/HeronRunPolicy.cs)). A publish runs only while the
> owner's Publish switch is on
> ([D-106](DECISIONS.md#d-106--admin-and-publish-each-get-a-switch-of-their-own-and-only-the-owner-turns-them-on),
> [D-107](DECISIONS.md#d-107--the-ifc-and-dwg-exports-are-publish-so-the-publish-switch-guards-every-export)).
> What the run guard has done in a real Revit is
> [NEEDS-CHECKING Group EX](needs-checking/group-ex.md).

---

## 10. Preview before modify — **now an official requirement**

> **[Part 4 §11](00d-additional-requirements.md) — Simulation / Dry Run.**
> *"I found 126 ducts. This operation will modify 126 elements."*

Permission levels (§54) gate *whether* an action may run. They do not tell the user *what it will do*.
Part 4 closes that gap independently, and it is the same mechanism proposed here during review.

Any `MODIFY`-level model operation supports a **dry run** that reports the intended effect without opening a transaction:

```text
Heron: This will move 247 ducts up by 200 mm.
       12 of them are owned by another user and will be skipped.
       Proceed?
```

This is cheap to build, catches the majority of "the AI did something unexpected to my model" incidents, and is the single feature most likely to make BIM professionals trust the tool.

The [trust model](24-trust-model.md) makes it mechanical rather than discretionary: a level-3
(`SHADOW`/`PROVEN`) fragment may only `MODIFY` **with a preview the user accepts**; unattended `MODIFY`
requires level 4 (`PRODUCTION`).

> **As built (2026-10-18): the preview is the run itself, shown in Revit before it is kept.** A
> fragment's preview is its own run, rolled back
> ([D-55](DECISIONS.md#d-55--a-fragments-preview-is-the-run-itself-rolled-back)). For a change asked for
> in a chat, Revit runs it inside the open group. It selects and isolates what changed, and asks the
> modeller **Keep** or **Discard**. Only Keep keeps it
> ([D-126](DECISIONS.md#d-126--revit-asks-the-modeller-keep-or-discard-before-a-change-from-a-chat-is-kept),
> which superseded D-99's *kept at once*). Whether the box is shown is the owner's *Ask to Keep* switch
> - in Heron's Settings window since 2026-11-07, [D-150](decisions/D-150.md) - **off by default**. Off, a change is kept at once as one undo entry, as D-99 recorded.
> On, one click can keep the rest of a job without asking
> ([D-138](DECISIONS.md#d-138--the-keep-or-discard-question-gets-a-switch-on-the-ribbon-and-its-box-can-keep-the-rest-of-one-job-without-asking)).
> A change that deletes is asked with its own *Delete N elements?* box while *Ask to Delete* is on, its
> state at every Revit start ([D-142](decisions/D-142.md), [D-197](decisions/D-197.md)) until the modeller's press of Heron
> puts it back as he left it ([D-253](decisions/D-253.md), Proposed, and [D-254](decisions/D-254.md), accepted).
> A fragment's status gates nothing: a DRAFT's change is asked or kept exactly as a PROVEN one's ([D-249](decisions/D-249.md)). A publish is asked whenever Ask to Keep is on, even under a job's
> grant, and with the switch off it is kept at once like any other change (`askToKeep` and
> `UnderTheGrant` in [`RevitFragment.cs`](../revit/Heron.Revit.Addin/RevitFragment.cs)). The move tools keep their own preview
> (`revit_preview_move`, then `revit_apply_move`). No fragment is `PRODUCTION`, and
> `revit_change` keeps a change from any fragment still in the library the same way, and an unproven
> `PUBLISH` or `ADMIN` card runs when its switch is on ([D-249](decisions/D-249.md), after
> [D-246](decisions/D-246.md), which superseded [D-117](DECISIONS.md#d-117--a-change-is-kept-only-from-a-fragment-whose-proof-still-stands)).
> **Evidence:** the box was run on the owner's laptop in Revit 2024 and 2027 on 2026-10-18
> ([NEEDS-CHECKING Group ET](needs-checking/group-et.md), *"The 2026-10-18 run"*). The Ask to Keep
> switch itself has not run in Revit ([Group HG](needs-checking/group-hg.md)).

---

## 10a. Revit Context Agent (Part 4 §13)

Heron should automatically know: active document · Revit version · active view · selected elements ·
linked models · worksets · view type · phase · design option · active user.

**[NOTE]** *"This removes unnecessary questions"* — which is [Golden Rule 1](14-golden-rules.md) applied
to conversation. A tool that asks *"which document?"* when exactly one is open has failed the user
principle, however correct the question is.

Context should be gathered **once per request, cheaply, on the Revit thread**, and passed down — not
re-queried by every agent that needs it. It is also the natural input to the
[Context Manager](19-context-and-cost.md), which decides what each agent actually receives, and to
scope resolution ([10 §2](10-memory-and-knowledge.md)) — the active document determines the project
scope, and that must never be inferred by a model.

---

## 11. Deployment

The add-in is deployed as a `.addin` manifest plus assemblies, per Revit version:

```text
%ProgramData%\Autodesk\Revit\Addins\<version>\    (all users)
%AppData%\Autodesk\Revit\Addins\<version>\        (current user)
```

**[NOTE]** Prefer the **per-user** location — it needs no administrator rights, which matters when the target user is a BIM modeller on a locked-down corporate machine. Requiring admin at install time will stop adoption dead in a large contractor's IT environment.

> **As built (2026-10-18):** decided as
> [D-90](DECISIONS.md#d-90--install-stays-per-user-and-never-asks-for-administrator-rights): install
> stays per-user and never asks for administrator rights. The installer is in
> [`platform/`](../platform/README.md), and [07](07-installation-and-update.md) owns the detail. From
> Revit 2027 the all-users folder above moves to `C:\Program Files\Autodesk\Revit\Addins\<version>\`.
> The per-user folder Heron uses does not move
> ([`revit-version-support`](../.claude/skills/revit-version-support/SKILL.md)).

**[NOTE]** Assemblies loaded into Revit cannot be unloaded. Updating Heron's add-in requires a **Revit restart**. The update system (§10) must know this and say so plainly rather than appearing to have updated something that has not changed in memory.

---

## 12. Reverse compatibility (§11 of spec)

When a newer Revit API capability appears:

1. Can the existing implementation still work? → **keep it**
2. Can the capability be added without touching old paths? → **add it**
3. Is an adapter required? → **adapter**
4. Only if none of the above → **version-specific implementation**

Every change runs the [Regression Testing](13-testing-and-quality.md) matrix across all declared supported versions before it can be promoted.
