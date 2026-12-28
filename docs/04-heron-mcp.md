# 04 — Heron MCP (Part 2)

> Derived from [Master Specification](00-master-specification.md) §5, §14.
> **[NOTE]** blocks are engineering commentary added during review.

---

## 1. Responsibility

The controlled communication bridge between the AI layer and the Revit environment.

MCP Server, MCP tools, tool registration, connection management, request routing, authentication, health monitoring, connection recovery, capability discovery, MCP version compatibility.

**The MCP layer must not accumulate business logic.** It transports and validates. It does not decide what a duct is.

## 2. MCP Agent Department

| Agent | Responsibility | Tier |
|---|---|---|
| MCP Connection Agent | Establish and hold the connection to Revit | T1 |
| MCP Server Agent | Server lifecycle | T1 |
| MCP Tool Registry Agent | Which tools exist, their schemas | T1 |
| MCP Configuration Agent | Server configuration | T1 |
| MCP Health Agent | Liveness and readiness | T1 |
| MCP Authentication Agent | Who may call | T1 |
| MCP Version Agent | Protocol and Heron version | T1 |
| MCP Compatibility Agent | Client/server/add-in version matching | T1 |
| MCP Recovery Agent | Reconnect, replay, backoff | T1 |
| MCP Logging Agent | Structured request/response logging | T1 |
| MCP Security Agent | Permission enforcement at the boundary | T1 |

**[NOTE]** Every agent in this department is T1 — deterministic code. Nothing in the transport layer should ever require a model call. If it does, the logic is in the wrong layer.

---

## 3. **[NOTE]** Tool granularity — the central MCP design decision

There are two opposite ways to expose Revit through MCP, and the choice shapes everything.

### Option A — Thin, generic tools (few, powerful)

```text
revit_query(filter)        -> elements
revit_modify(operation)    -> result
revit_execute(script)      -> result
```

- Very flexible; the AI composes behaviour.
- **Dangerous:** `revit_execute` with arbitrary code is effectively remote code execution against the user's live project model.
- Hard to permission meaningfully — one tool covers both "count the ducts" and "delete the building".
- Poor for the Fragment system: nothing reusable is captured.

### Option B — Thick, specific tools (many, narrow)

```text
revit_select_by_category(category)
revit_move_elements(uniqueIds, vector)
revit_get_parameter(uniqueIds, parameterName)
revit_set_parameter(uniqueIds, parameterName, value)
```

- Each tool has a clear risk level and a clear permission gate.
- Each maps naturally onto a **Fragment**.
- Testable, cacheable, auditable.
- Costs more to build; the tool list grows.

**Recommendation: Option B as the contract, with a strictly gated escape hatch.**

The generic `revit_execute` capability should exist only:

- in **Developer Persona**,
- behind an explicit `ADMIN` permission,
- and ideally **never against a live project model** without a preview or a detached copy.

Tracked as decision **D-03**, [Q-5](OPEN-QUESTIONS.md).

**[NOTE]** There is a second reason to prefer B. MCP tool schemas are sent to the model on every request. A catalogue of 300 fine-grained Revit tools is a large, permanent context cost. The mitigation is **capability discovery** (already in the spec §5): expose a small stable core set plus a `heron_find_capability` search tool, and register the specific tool only once it is actually needed. This should be designed in from the start, not retrofitted.

> **As built (2026-10-18):** [D-03](DECISIONS.md#d-03--mcp-tool-granularity-thick-and-specific) accepted
> Option B. The tool surface is a list of thick, specific tools; `python mcp/server/heron_tools.py`
> prints it with each tool's risk. The fragment library is not one tool per fragment. It is reached
> **by capability** through three doors, `revit_read`, `revit_show` and `revit_change` (§8.1, §8.9), and
> never by code or fragment id. The library's own fragment is what runs. `heron_lookup` is the search
> tool this note asks for, and `heron_method` hands over a job of several steps (§8.7). The small core
> set is `heron_tools.ALWAYS_LOADED`, given to every chat at start; the host's own tool search finds
> the rest (§8.6). No generic `revit_execute` exists. The nearest thing is `revit_change` running a
> library fragment declared `ADMIN`, which works only while the owner's Admin switch is on
> ([D-106](DECISIONS.md#d-106--admin-and-publish-each-get-a-switch-of-their-own-and-only-the-owner-turns-them-on)).

---

## 4. **[NOTE]** Where the permission gate lives

Permission enforcement must happen **at the MCP boundary, in the add-in**, not only in the AI layer.

Reason: the AI layer is a persuadable component. Prompt injection through an imported document, a model comment, a family name, or a shared parameter description could in principle induce the model to call a destructive tool. The boundary that enforces "delete requires confirmation" must be code the model cannot talk its way past.

Concretely:

1. Every tool declares a **risk level** in its registry entry.
2. The add-in enforces the gate — high-risk tools return `REQUIRES_CONFIRMATION` and a description of the intended effect, rather than executing.
3. Confirmation is granted by the **user**, through a UI Heron controls, and is scoped to that one call.
4. The audit log records the request, the gate decision and the confirmation.

This is the practical implementation of Golden Rule 9.

**What was built differs, and §8 says where.** No tool returns `REQUIRES_CONFIRMATION`. The add-in's
gate is one switch per risk level: Changes (`write.enabled`, off by default,
[D-19](DECISIONS.md#d-19--writing-is-off-by-default-until-the-write-path-has-met-a-real-revit)), Admin
and Publish ([D-106](DECISIONS.md#d-106--admin-and-publish-each-get-a-switch-of-their-own-and-only-the-owner-turns-them-on)).
The confirmation is Revit's own **Keep or Discard** box. It appears after the run, while the
transaction group is still open, so Discard takes the whole change back
([D-126](DECISIONS.md#d-126--revit-asks-the-modeller-keep-or-discard-before-a-change-from-a-chat-is-kept),
superseding [D-99](DECISIONS.md#d-99--a-change-asked-for-in-a-chat-is-kept-at-once-with-no-preview-and-article-9-says-so)'s
*kept at once*). It is shown while the owner's *Ask to Keep* switch is on, and that switch is **off by
default**. Off, `revit_change` keeps its change at once, as D-99 recorded
([D-138](DECISIONS.md#d-138--the-keep-or-discard-question-gets-a-switch-on-the-ribbon-and-its-box-can-keep-the-rest-of-one-job-without-asking)).
A fragment's status gates nothing: a DRAFT's change is asked or kept exactly as a PROVEN one's
([D-249](decisions/D-249.md)). A publish is asked whenever *Ask to Keep* is on, even under a job's
*keep the rest* grant; while the switch is off it is kept at once like any other change.

> **As built (2026-10-18), corrected:** this paragraph said *"A DRAFT's one run and a publish are always
> asked"*. In [`RevitFragment.cs`](../revit/Heron.Revit.Addin/RevitFragment.cs) the box goes up only when
> the run is a DRAFT's one run (`apply: ask`) or when `askToKeep` (`apply && AsksBeforeKeeping()`) is
> true. A publish only stops the grant from covering it (`UnderTheGrant`, `HeronKeepGrant.AlwaysAsked`).
> **Seen in Revit 2024.3 and 2027.3 on 2026-10-18**, on scratch models, with the switch then on by
> default: Keep kept one undo entry, and Discard, Esc and the close button each kept nothing
> ([NEEDS-CHECKING Group ET](needs-checking/group-et.md), rows ET2, ET3, ET5, ET11, ET13). The *Ask to
> Keep* button and the grant have **not** run in Revit ([Group HG](needs-checking/group-hg.md)).

> **As built (2026-11-12) - a chat can ask which it is, before the change.** The switch is read inside the
> add-in and was sent to nobody, so a chat learned whether Revit asked only afterwards, from the verdict.
> The add-in's lease-exempt `info` answer ([`BridgeServer.cs`](../revit/Heron.Bridge/BridgeServer.cs)) now
> carries `askToKeep` - `HeronPermissions.AsksBeforeKeeping`, read at the moment of the call - and
> `revit_health` prints one line under each connected Revit: *Ask to Keep is ON* (a change made through
> `revit_change` is shown in Revit's Keep or Discard box and kept only on Keep), *Ask to Keep is off* (kept at
> once, one entry in Revit's Undo list), *this Revit's Heron does not say* for an add-in that answered and
> sent no such field, or *Heron could not read it from this Revit just now* when no usable answer came -
> never the default ([`heron_health.py`](../mcp/server/heron_health.py) `ask_to_keep_line`). **On and off are
> said of `revit_change` and name what is different**, as the paragraph above does: a delete is asked in its
> own Delete box whatever the switch says ([D-142](decisions/D-142.md)), an export, save or sync is done
> before the box opens, a change Revit counted nothing in and the rest of a job the modeller chose to keep
> are kept unasked, and `revit_apply_move` never reads the switch - it keeps the preview it showed. It is
> said and never set: no request carries it, and the executor still reads the switch for itself when it
> keeps. An optional field, so the protocol number stands. It is the switch alone - whether a job's *keep
> the rest* grant is held now is not reported, and a settings file the add-in could not read is reported as
> off, the default the executor would act on at that instant.
> `revit_health`'s description does not mention the line: the six always-loaded descriptions are at their
> budget (§8.8). Four methods in `brain/skills/` send the chat there since the same day -
> `parameters-csv-round-trip`, `cad-to-mep`, `sheets-from-excel`, `reinforce-concrete`; this sentence said
> *"not reworded yet"* until then - and still say to ask the modeller where the line could not say; any other
> method that speaks of the switch is found with `grep -l "Ask to Keep" brain/skills/*.yaml`. Its write-gate line was read
> from the server's own copy of the settings until 2026-11-16. Since then Changes, Admin and Publish are held in Revit's
> memory and in no file ([D-166](decisions/D-166.md)): `info` carries them as `changes`, `admin` and `publish`, and,
> after [Q-70](open-questions/tier-2.md) (decided 2026-11-15), `settingsFile` and `settingsFileFound` for the settings
> still in the file. `revit_health` prints the switches under each Revit, and one more line only when the chat's own
> copy is not that file ([row 5b-1836](fragment-issues/row-5b-1836.md)), and the write gate is Changes as the Revits that said have it - no answer when none did, never the chat's
> copy; not run in Revit, Group NP NP9 to NP14. Held without Revit by
> [`tests/test_ask_to_keep_health.py`](../tests/test_ask_to_keep_health.py); **built, not yet run in Revit**
> ([Group NP](needs-checking/group-np.md)).

---

## 5. **[NOTE]** Version compatibility triangle

Three independently versioned pieces must agree:

```text
Heron MCP Server  <---->  Heron Revit Add-in  <---->  Revit itself
       ^
       |
   MCP protocol version / AI client
```

A user will end up with a new MCP server and an old add-in — this is the most common real-world failure mode, because the add-in requires a Revit restart to update and the server does not.

Requirements:

- The add-in advertises its version on connect.
- The server refuses to operate outside a declared compatible range, with a clear message: *"Heron add-in in Revit 2024 is version 0.3.1, this Heron needs 0.4.x. Restart Revit to finish updating."*
- Never silently degrade. A half-updated pair that mostly works is worse than a clean refusal.

> **As built (2026-10-18):** the gate is the **protocol number**, not a version range. The add-in
> writes its add-in version and protocol version where the client reads them
> ([`BridgeIdentity.cs`](../revit/Heron.Bridge/BridgeIdentity.cs)). The client refuses a bridge whose
> protocol differs from its own `PROTOCOL_VERSION`, with *"Restart that Revit to finish updating. Heron
> will not talk to it until the two agree"*
> ([`heron_bridge_client.py`](../mcp/client/heron_bridge_client.py), `report_mismatched`). The add-in
> version is shown by `heron_version` and gates nothing.

---

## 6. **[NOTE]** Failure and recovery behaviour

The MCP Recovery Agent must distinguish clearly between:

| Condition | Correct response |
|---|---|
| Revit not running | Tell the user. Do not retry in a loop. |
| Revit running, add-in not loaded | Health check + install/repair guidance. |
| Add-in loaded, pipe not answering | Bounded reconnect with backoff. |
| Pipe answering, Revit busy (modal dialog, user mid-command) | Wait with a visible "Revit is busy" state, then time out cleanly. |
| Operation ran and failed inside Revit | Not a transport failure — pass the real error up to Failure Analysis. |

The spec's rule applies at every level: **do not blindly retry the same failed action.** Retry is correct only for transport-level faults, never for a Revit operation that genuinely failed.

> **As built (2026-10-18):** failure analysis is a table, not a model call
> ([D-21](DECISIONS.md#d-21--failure-analysis-is-a-table-not-a-model-call),
> [`heron_failure.py`](../mcp/server/heron_failure.py)). In the add-in, *busy* and *slow* are two
> different waits ([03 §4](03-heron-revit.md)). An unknown outcome on an operation that can write is
> never classified as retryable. A modeller's **Discard** is never retried: it is their answer, not a
> fault ([D-126](DECISIONS.md#d-126--revit-asks-the-modeller-keep-or-discard-before-a-change-from-a-chat-is-kept)
> item 4, [Article 25](../HERON_CONSTITUTION.md)).
>
> **Since 2026-11-12 the three doors say which of these it was in one fixed word** - `outcome: REFUSED`,
> `ROLLED BACK`, `OUTCOME UNKNOWN` and the rest - on a line of the reply and in the result's `_meta`
> (§8.12). The table is still what decides; the word is how a chat reads it without reading sentences.

---

## 6b. **[NOTE]** Unavailable, unsupported and not-detected are three different answers

§6 separates five failure conditions because collapsing them produces one useless sentence. The same
rule applies one level up, to the question *"can Heron do this right now?"*, and it was not being
applied.

[`heron_capability.resolve()`](../brain/heron_capability.py) returns `None`, correctly, for reasons that
are not alike: nothing provides the capability at all · something does, but not on this Revit release ·
something does, and nothing has told Heron which release this is · something does, and the trust gate
will not permit it · something does, and there is no Revit connected to run it in.

**A planner given `None` can only say "I cannot".** The five sentences a modeller needs are completely
different — a capability gap, a version answer, a button to press, a setting to change, and *"nothing
has told me which Revit this is"* — and only the last four are actionable.

So the verdict carries its reason. [`mcp/server/heron_runtime.py`](../mcp/server/heron_runtime.py) turns
the five into named outcomes beside `AVAILABLE`, and two properties of it are the part worth keeping
rather than the vocabulary:

**Every fact arrives as an argument.** It discovers nothing itself, exactly as
[`heron_health.assess()`](../mcp/server/heron_health.py) does, which is what makes it testable on a
machine with no Revit, no bridge and no config — and that is the only way it was ever going to be tested.

**Not detected is not unavailable.** If nothing has said which Revit is in front of Heron, whether a
2027-only provider applies is *unknown*, not *no*. Reporting unknown as a refusal is a guess presented
as a finding, and it is what makes a platform feel broken when it is merely uninformed. The order the
verdicts are decided in follows from that: the certain facts answer first, and a release nobody has
stated cannot answer before a provider list that genuinely has nothing.

**Nothing offered it as a tool until 2026-11-15**, deliberately — that changed the risk table in §4's
sense and was a decision with a human in it. [`PROPOSALS.md` F1](PROPOSALS.md) was decided that day on
the owner's delegation, not read back to him: **`heron_why`**, `READ` with no operation, served off Windows
as well, hands the modeller the reason in Revit words and what to do about it. It asks Revit nothing — the
release and whether a Revit is there come from the address book Revit writes when the Heron button is
pressed, never a ping, and the switches from what that Revit last told `revit_health`, since
[D-166](decisions/D-166.md) holds them in Revit's memory and in no file (with no word, they are taken as off,
the way every Revit starts, and it says so) — and says where each fact came from. Not run in Revit.

---

## 6a. **[NOTE]** Units — fix the convention at the tool boundary

Revit stores lengths internally in **decimal feet**, regardless of what the user sees on screen.
Surveyed Revit MCP servers take **millimetres** at the tool boundary and convert
([31 research](31-research.md)).

Heron must fix this explicitly, because a silent unit mismatch is the classic wrong-by-304.8 error and
it is silent right up until someone looks at the model.

**Rules:**

1. **Tool schemas declare the unit in the parameter name or description**, always — `offsetMm`, not
   `offset`.
2. **Conversion happens once, at the add-in boundary**, never scattered through fragments.
3. **Results state the unit they are reporting in.** *"Moved 247 ducts up 200 mm"*, never *"moved 247
   ducts up 200"*.
4. **The preview shows the unit** ([Golden Rule 17](14-golden-rules.md)) — it is the last point at which
   a human can catch a factor-of-1000 mistake.
5. **Never infer the unit from the user's phrasing.** *"Move it up 200"* is ambiguous and must be
   clarified, not guessed — the same principle as never guessing which Revit
   ([25 §3](25-multi-session-and-binding.md)).

**[NOTE]** Angles, areas and volumes have the same problem and are easier to get wrong because they are
less often checked by eye. The convention should cover every unit type, not just length.

---

## 7. **[NOTE]** Long-running operations

Some operations legitimately take minutes (large model export, a standards check across 200k elements). MCP tool calls should not simply block for that long.

Design for it from the start:

- Long operations return a **job id** immediately.
- `heron_job_status(jobId)` polls; progress flows back to the user as `Working... 40%`.
- The Revit-side handler must yield between chunks so Revit stays responsive.
- Every job is cancellable, and cancellation rolls back the transaction group.

If this is not designed in early it becomes very expensive to retrofit, because it changes every tool signature.

### 7.1 The first half is built — Heron says it is still waiting (2026-10-17)

**What is built is the "still working" note, and nothing else in the list above.** No job id, no
`heron_job_status`, no percentage, no cancelling. A tool still blocks until Revit answers; what changed
is that the host is told, while it blocks, that the wait goes on.

**And when Heron stops waiting before Revit has finished, the reply says so in a word** - `outcome: STILL
RUNNING`, with what a chat can do today: not send it again, and ask the modeller what Revit shows
(§8.12, 2026-11-12). It names no run to follow, because none comes back yet
([row 5b-1159](fragment-issues/section-5b-rows-1151-1175.md)).

- **The tools that send a fragment carry the SDK's `Context`**: `revit_change`, `revit_read`, `revit_show`
  (§8.9), `revit_building_loads`, `revit_sprinkler_hydraulics`, `revit_sprinkler_layout` and
  `heron_checklist`'s run ([docs/50](50-qa-checklists.md)) — the ones
  that send a fragment and can wait
  minutes on a slow fragment, a family build, or a modeller answering a prompt in Revit. The SDK finds
  `ctx` by its type, through `_recorded`'s `functools.wraps`, and leaves it out of every tool's arguments.
- **The bridge client's join loop does the timing.** `Bridge.request(..., on_wait=)` hands the callback
  to `_read_line`, which calls it every `WAIT_NOTE_S` with the seconds waited, until the answer or the
  deadline. The server's callback (`_waiting`) sends an MCP progress notification with
  `anyio.from_thread.run`, because the SDK runs a plain tool on a worker thread. The words are
  `WAITING_ON_REVIT` in `heron_mcp_server.py`.
- **Only a host that sent a `progressToken` is told** (`_progress_token`): no token, no callback, and
  the wait runs exactly as it did before.
- **A fault in a note never costs the answer.** The client drops the callback for the rest of that read.
- **Nothing goes down the pipe.** The protocol is unchanged, and Revit is asked nothing more.

The same, as one call, read from `_waiting` and `_progress_token` in `heron_mcp_server.py` and
`Bridge._read_line` in `heron_bridge_client.py`:

```mermaid
sequenceDiagram
    participant H as Claude Code
    participant S as Heron MCP server
    participant B as Bridge client
    participant R as Heron add-in, in Revit
    H->>S: revit_change (or another tool that sends a fragment), with a progressToken
    Note over S: no progressToken - no callback, and the wait is silent as before
    S->>B: Bridge.request(..., on_wait=_waiting(ctx))
    B->>R: one request line down the pipe
    loop every WAIT_NOTE_S, until the answer or the deadline
        B-->>S: on_wait(seconds waited)
        S-->>H: MCP progress notification, WAITING_ON_REVIT
    end
    R->>B: one answer line
    B->>S: the answer
    S->>H: the tool's result
```

<details>
<summary>Same thing as plain text</summary>

```text
Claude Code -> Heron MCP server    a tool that sends a fragment, with a progressToken
                                   (no token: no callback, and the wait is as silent as before)
server -> bridge client            Bridge.request(..., on_wait=_waiting(ctx))
bridge client -> add-in            one request line down the pipe - nothing more is ever sent
  every WAIT_NOTE_S, until the answer or the deadline:
    bridge client -> server        on_wait(seconds waited)
    server -> Claude Code          an MCP progress notification, WAITING_ON_REVIT
add-in -> bridge client            one answer line
server -> Claude Code              the tool's result
```

</details>

`tests/test_mcp_stdio.py` holds it over real stdio, on any system, against
`tests/support/slow_revit_server.py` — the real server in front of a Revit that takes the test's `SLOW_S`
seconds to answer:
a note every `WAIT_NOTE_S` for the host that asked, none for the host that did not. **What Claude Code
does with the notes** — the docs read on 2026-10-17 — is in
[WHAT-TO-INSTALL §5a](WHAT-TO-INSTALL.md#5a-when-a-revit-job-runs-long--claude-codes-own-limits). **Seeing
one in a real chat with a real Revit** is [NEEDS-CHECKING Group EJ](needs-checking/group-ej.md).

**The follow-up, not built: a heartbeat from Revit itself.** The note today says only that *this side*
is still waiting. It cannot say whether Revit is working, has queued the request behind something else,
or is showing the modeller a prompt — only the add-in knows that. Having the add-in write a heartbeat line
down the pipe while it works would let the note say which, but every reader of the pipe expects exactly
one line per request, so it is a change to the protocol and needs a `PROTOCOL_VERSION` bump on both sides
(`heron_bridge_client.PROTOCOL_VERSION`, and the add-in's). The job id, `heron_job_status` and cancelling
in the list above are still not built either.

---

## 8. **[NOTE]** What every chat gets from the server — built 2026-09-23

Four things, each derived from something that already owned the answer, so none of them is a second copy
to drift. The tool list itself is `python mcp/server/heron_tools.py`, never a list typed here.

### 8.0 The tools at a glance — as built (2026-10-18)

> **As built (2026-12-20, [D-249](decisions/D-249.md), after [D-246](decisions/D-246.md)):** a fragment's status
> gates nothing. `revit_change` sends every card with `"apply": "true"` (`keep_mode` in
> [`heron_bridge_client.py`](../mcp/client/heron_bridge_client.py)), so a DRAFT's change is kept exactly as a
> PROVEN one's - asked Keep or Discard only while *Ask to Keep* is on. An unproven `PUBLISH`, `ADMIN` or
> `EXECUTE` card runs when its switch is on; `unproven_refusal` refuses only a card whose file could not
> be read. A kept change by a tool not proven carries one reply line naming it. The diagram and table
> below say so.

The library of fragments is reached through **three doors**, each taking a capability or the modeller's
own words, never a fragment's id or raw code. A fourth way in, `try-once`, is a command line and not a
chat tool.

```mermaid
flowchart TD
    U(["<b>Modeller</b><br/><i>select the ducts on level 1</i>"])
    CC["<b>Claude Code</b><br/>picks the door"]
    LIB["<b>Fragment library</b><br/>each card: code · risk · proof<br/><i>heron_lookup searches it</i>"]
    RD["<b>revit_read</b><br/>nothing above ANALYZE<br/>Changes off is fine"]
    SH["<b>revit_show</b><br/>nothing above EXECUTE<br/>selection · zoom · view"]
    CH["<b>revit_change</b><br/>a DRAFT as a PROVEN · D-249<br/>needs Changes"]
    AU(["<b>Fragment author</b><br/>when the modeller asks"])
    TO["<b>try-once</b> · command line<br/>a DRAFT's one run · D-119"]
    AD["<b>Heron add-in</b><br/>the gate reads the switches"]
    RV["<b>Revit</b><br/>the model"]

    U ==>|plain language| CC
    CC -.-|which capability?| LIB
    CC -->|a question| RD
    CC -->|show me| SH
    CC -->|a change| CH
    AU --> TO
    RD -->|no transaction open| AD
    SH -->|no transaction open| AD
    CH ==>|one named TransactionGroup| AD
    TO ==>|one named TransactionGroup · always asked| AD
    AD ==> RV

    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef host fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef brain fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:1.5px,color:#F7F5F2
    class U,AU user
    class CC host
    class LIB,RD,SH,CH,TO brain
    class AD addin
    class RV revit
```

<details>
<summary>Same thing as plain text</summary>

```text
Modeller -- plain language --> Claude Code (picks the door; heron_lookup searches the fragment library)

  a question  -> revit_read    nothing above ANALYZE, Changes off is fine  -> no transaction open
  show me     -> revit_show    nothing above EXECUTE: selection, zoom,      -> no transaction open
                               open a view
  a change    -> revit_change  a DRAFT kept as a PROVEN one (D-249),       -> one named TransactionGroup
                               needs Changes

Fragment author, when the modeller asks (D-122)
              -> try-once      command line, a DRAFT's one run (D-119)      -> one named TransactionGroup,
                                                                               always asked Keep or Discard

all four -> Heron add-in (the gate reads the switches) -> Revit, the model
```

</details>

**The four ways in, side by side.** Read from `heron_tools.door_refusal`, `revit_change` in
[`heron_mcp_server.py`](../mcp/server/heron_mcp_server.py), `cmd_try_once` in
[`heron_bridge_client.py`](../mcp/client/heron_bridge_client.py) and `RevitFragment.Run`.

| Way in | Runs a fragment declared | Transaction | Switch it needs | Proof it needs | A `DRAFT` |
|---|---|---|---|---|---|
| `revit_read` | `READ`, `ANALYZE` | none open; the add-in counts the model before and after ([row 5b-350](fragment-issues/section-5b-rows-326-350.md)) | none | none; the answer says how far it is proven | runs when the chat names its capability or the modeller's exact words match it ([D-249](decisions/D-249.md), §8.5), and says DRAFT |
| `revit_show` | anything up to `EXECUTE`: the selection, the camera, the active view | none open; counted the same way | none | none | runs when named, and says DRAFT ([D-117](DECISIONS.md#d-117--a-change-is-kept-only-from-a-fragment-whose-proof-still-stands) items 3 and 4) |
| `revit_change` | `MODIFY`; `PUBLISH` and `ADMIN` each as an operation of its own ([D-106](DECISIONS.md#d-106--admin-and-publish-each-get-a-switch-of-their-own-and-only-the-owner-turns-them-on)) | one named `TransactionGroup`, one undo entry | Changes; and Publish or Admin for those two levels | none - the status is a label; only a card whose file could not be read is refused ([D-249](decisions/D-249.md)) | runs as a `PROVEN` card does: asked Keep or Discard only while *Ask to Keep* is on, and a `PUBLISH` or `ADMIN` one when its switch is on; the reply names it as not proven |
| `try-once`, command line only | `MODIFY` only | one named `TransactionGroup` | Changes | must be `DRAFT`; once per version kept | its one run, always asked Keep or Discard, on the model in front ([D-119](DECISIONS.md#d-119--a-draft-fragment-may-run-once-on-the-model-in-front-behind-a-keep-or-discard-prompt-in-revit-and-article-11-says-so); no save first since [D-250](decisions/D-250.md)) |

The read and show doors also refuse code that writes to disk, and code that opens a transaction of its
own (§8.9).

**`revit_change` has a floor since 2026-11-11.** A fragment declared `READ` or `ANALYZE` is refused there
before anything is sent, and the refusal names `revit_read`: until then it ran as a change - behind the
Changes switch, in a transaction group, in front of the Keep box
(`heron_tools.below_refusal`, [row 5b-1161](fragment-issues/section-5b-rows-1151-1175.md)). **`EXECUTE` and
`SUGGEST` still run through it**, which the table's row does not show: a saved command above `ANALYZE` is
run that way ([49 §2](49-saved-commands-and-the-heron-panel.md)), and the row stays open for them.

**`revit_change` takes `dry_run` since 2026-11-12** ([D-155](decisions/D-155.md)) - false unless the chat
sets it. True sends the same request with no `apply` field, which the add-in reads as *run it, then roll
it back* (D-55's preview): nothing is kept, Revit asks no Keep or Discard, and no delete box
([D-142](decisions/D-142.md)). **What it guarantees is the add-in's to say, and the reply says only that:**

- **It can only keep less.** The Changes switch and the pinned model refuse a dry run exactly as they
  refuse the change; a card's status refuses neither ([D-249](decisions/D-249.md)).
- **Only a job a rollback takes back whole.** A card declared `EXECUTE`, `PUBLISH` or `ADMIN`, and any
  card that declares `noTransactionOpen`, is refused before anything is sent
  (`heron_tools.dry_run_refusal`): a view opened, a tab closed, a file written or an export made is not
  in a transaction, so a rollback does not return it. The refusal names `revit_show` where that door
  runs the card. **Since 2026-12-27 a `MODIFY` card may say it too**, in one top-level line, `no-dry-run:`,
  with the reason in plain words: Revit keeps a heat map's colours outside its undo, and a dry run that
  cleared one lost it ([row 5b-2463](fragment-issues/row-5b-2463.md)). The add-in itself still runs such a job sent without `apply` - the proving tools depend
  on it ([row 5b-1594](fragment-issues/row-5b-1594.md)).
- **"Rolled back" is the add-in's verdict, never the request's.** The reply opens `DRY RUN: ... was
  tried in ... and rolled back.` and says the model is as it was **only** when the add-in's verdict is a
  rollback that held; its word is then `ROLLED BACK` (§8.12). Otherwise it opens `DRY RUN NOT CONFIRMED`,
  prints the add-in's verdict whole, says nothing of how to keep the change, and its word is `OUTCOME
  UNKNOWN` ([row 5b-1591](fragment-issues/row-5b-1591.md), [row 5b-1592](fragment-issues/row-5b-1592.md)).
- **A dry run is not approval.** Keeping the change is a second call without `dry_run`, only when the
  user says to; that run is asked about in Revit or kept at once as *Ask to Keep* says, and its own
  counts are the ones that describe it.
- **A dry run replaces what the chat had carried** for `expect_from`, as every run does. Its reply says
  the earlier call must be run again before the kept run. **And nothing a run that was taken back left
  is handed on** ([Q-89](open-questions/tier-2.md), decided 2026-11-15, built 2026-11-16, **not run in
  Revit**): a call at any of the three doors whose `expect_from` names this chat's dry run, or a change
  the modeller discarded, is refused before anything is sent, saying what was taken back and what to run
  instead (`heron_run_records.TakenBack`); and the add-in refuses the same expectation itself,
  `chain_taken_back`, for a run only Revit saw end or a server older than the rule
  ([row 5b-1612](fragment-issues/row-5b-1612.md)).
- **What this tool cannot read is refused before anything is sent** (2026-12-27, **not run in Revit**):
  a named step that left nothing this tool takes, where the selection would have been used instead, or
  text where numbers are read ([row 5b-2464](fragment-issues/row-5b-2464.md), `heron_chain_fit.py`);
  elements typed for an input only a step or the selection fills, at any of the three doors; and on
  `revit_change` a name the tool does not take ([row 5b-2465](fragment-issues/row-5b-2465.md)).

**And a write's reply carries a read-back** ([D-156](decisions/D-156.md)): under the counts, each changed
element's values old -> new - every element Revit counted as modified for a dry run, up to the add-in's
limit, and only what was selected beforehand for a change that keeps. **Every value is the model's text,
so it is printed as data**: one quoted line, with a line break, a quote or a control character written
out rather than sent ([row 5b-1595](fragment-issues/row-5b-1595.md)); a read-back Heron cannot read
costs one line and never the reply ([row 5b-1597](fragment-issues/row-5b-1597.md)). **The same holds for
everything else the three doors print of an answered reply** - the model's title, the inputs line, the
verdict, a fragment's values, a category in the change report: each is one line, a line break in it
written `\n`, and a value of one line reads exactly as it did (`heron_run_records.as_data`,
[row 5b-1596](fragment-issues/row-5b-1596.md), which stays open for a failure's own message and for the
tools that are not doors). **Built, compiled for
every release `tools/check-compile.py` covers, and not run in Revit**
([Group NS](needs-checking/group-ns.md), [Group NT](needs-checking/group-nt.md)).
Tested without Revit.

**The tools in groups.** The groups are a reading aid. Every tool's level, and the complete list, is
`python mcp/server/heron_tools.py`; the table names the main tools of each group, not all of them.

| Group | What it is for | Level, from `heron_tools.TOOLS` | What it needs | Main tools |
|---|---|---|---|---|
| **Know the job** | which capability fits the words; a job's method, a long one stage by stage; standards and clauses | `READ`, and sends nothing to Revit | nothing. The ones named in `heron_tools.LIBRARY` are also served off Windows, and `heron_check` is not one of them ([D-132](DECISIONS.md#d-132--off-windows-the-heron-server-serves-its-library-alone-and-no-revit-tool)) | `heron_lookup`, `heron_method`, `heron_resolve`, `heron_capabilities`, `heron_standards`, `heron_check`, `heron_why` - why Heron cannot do one capability, and what the modeller can do (§6b) |
| **Work it out** | HVAC and fire protection calculations | `READ` for `heron_hvac` and `heron_fire`, arithmetic on the values given; `ANALYZE` for the three that read the model first | nothing, and none of them changes the model. Writing a result back is the Companion page's Apply, at `MODIFY` (`heron_tools.COMPANION_ACTIONS`) | `heron_hvac`, `heron_fire`, `revit_building_loads`, `revit_sprinkler_hydraulics`, `revit_sprinkler_layout` |
| **Read the model** | answer a question about the model this chat works on, or the one in front when there is none yet | `READ`, `ANALYZE` | a connected Revit; Changes may be off | `revit_read` (door); fixed readers such as `revit_levels`, `revit_views`, `revit_sheets`, `revit_rooms`, `revit_parameters`, `revit_worksets`; `revit_view_image` |
| **Show on screen** | select, zoom, open a view, isolate for now | `EXECUTE` | a connected Revit; Changes may be off | `revit_show` (door), `revit_select_by_category`, `revit_isolate_temporary`, `revit_reset_temporary` |
| **Change the model** | keep a change | `MODIFY`; `PUBLISH` and `ADMIN` through `revit_change` only | Changes; Publish or Admin as well for those levels | `revit_change` (door); `revit_preview_move` (`ANALYZE`) then `revit_apply_move`; `revit_undo_last`, which makes no change of its own - it sends Revit's own Undo for Heron's last kept change, only while Heron has seen nothing change that model since ([D-157](decisions/D-157.md)), and with `check_only` sends nothing and needs no switch |
| **Connect and check** | which Revit, which model, is Heron working | `READ` | nothing | `revit_health`, `revit_use_session`, `revit_use_this_model`, `heron_version`, `heron_diagnose`, `heron_companion` |
| **Saved commands** | keep a job as a named command; list, show, delete ([docs/49](49-saved-commands-and-the-heron-panel.md)) | `READ` - writes only the modeller's own command files | nothing. Running one is `revit_change` or `revit_read`, from the chat or from Revit's Heron panel | `heron_commands` |
| **QA checklists** | keep checks in the modeller's words as a named checklist; list, show, save, a starter, run, delete ([docs/50](50-qa-checklists.md)) | `ANALYZE` through `run_fragment_read` - `revit_read`'s own level, because `run` reads the model check by check through it; the rest writes only the modeller's own checklist files | a connected Revit to run; Changes may be off. Each check runs whatever its tool's status, and its row says when that tool is not proven ([D-249](decisions/D-249.md)) | `heron_checklist` |
| **Read a file** | a sheet register in an .xlsx or .csv on the modeller's PC, for making the sheets ([31 research](31-research.md#11-still-owed)) | `READ` - reads the file, sends nothing to Revit | the file. Making the sheets is `revit_change` with what it hands back - kept as any change is, whatever the card's status ([D-249](decisions/D-249.md)); the command line and `try-once` are printed too | `heron_sheet_list` |

`heron_tools.ALWAYS_LOADED` names the few a chat is given before it asks (§8.6); every other tool is one
search away.

### 8.1 A door that only reads — `revit_read`

The add-in has had `run_fragment_read` since [D-28](DECISIONS.md): it runs a fragment with **no transaction
open**, so Revit refuses a change, and the add-in counts the model around every read - a read that moved it
is answered `read_changed_model`, never as a read ([row 5b-350](fragment-issues/section-5b-rows-326-350.md)).
It is declared `ANALYZE`, below the read-only ceiling —
so it runs with **Changes OFF**. Until this tool nothing but the command line sent it, and a chat could
reach a read only through `revit_change`, with Changes ON, inside a transaction.

- **Its ceiling is its own declared risk.** `revit_read` is `ANALYZE` because its operation is, and
  `heron_tools.door_refusal` refuses any fragment declared above that — `EXECUTE` included, because a
  fragment that only changes the selection needs no transaction and Revit would not stop it. An
  unreadable risk is refused too. The refusal comes **before** any session is bound or any code is read.
- **It aims at the pinned model** through the same helper `revit_change` uses (`_aim_at_pin`), and says
  so when that model is not the one in front.
- **It says how far what it ran is proven**, read from the fragment's own files: `PROVEN` on a named
  model and unchanged since, `PROVEN` but its code has moved (so the proof is stale — [D-30](DECISIONS.md)),
  or never proved.
- **It is not the generic executor [D-03](DECISIONS.md#d-03--mcp-tool-granularity-thick-and-specific)
  rules out.** It takes a capability, never code: the source that runs is the library's own fragment,
  with its declared risk and its proof.

`tests/test_read_door.py` holds the ceiling over every fragment in the library, and
`tests/test_mcp_serves.py` calls the tool through a real SDK against a stand-in Revit.

### 8.2 `revit_change` keeps its change at once — and says so

> **As built (2026-12-20, [D-249](decisions/D-249.md), after [D-246](decisions/D-246.md)):** a fragment's status
> gates nothing. `revit_change` keeps a DRAFT's change exactly as a PROVEN one's - asked Keep or Discard
> only while *Ask to Keep* is on - and an unproven `PUBLISH` or `ADMIN` card runs when its switch is on.
> The note below is how it stood under D-117, kept as history.
>
> **As built (2026-10-18):** D-99 is superseded. Since
> [D-126](DECISIONS.md#d-126--revit-asks-the-modeller-keep-or-discard-before-a-change-from-a-chat-is-kept),
> Revit can ask the modeller **Keep** or **Discard** before a change is kept. Since
> [D-138](DECISIONS.md#d-138--the-keep-or-discard-question-gets-a-switch-on-the-ribbon-and-its-box-can-keep-the-rest-of-one-job-without-asking),
> the owner's *Ask to Keep* switch - in Heron's Settings window since 2026-11-07,
> [D-150](decisions/D-150.md) - decides whether it does, and the switch is **off by default**. Off, the behaviour below is what runs. Since
> [D-117](DECISIONS.md#d-117--a-change-is-kept-only-from-a-fragment-whose-proof-still-stands),
> `revit_change` keeps a change only from a fragment whose proof still stands. A DRAFT gets D-119's one
> run, which is always asked. The section below is kept as it was written on 2026-09-23.

The owner chose on 2026-09-23 to keep `revit_change` changing at once rather than add a preview
([D-99](DECISIONS.md#d-99--a-change-asked-for-in-a-chat-is-kept-at-once-with-no-preview-and-article-9-says-so)),
and Article 9 carries it as its one recorded exception. D-99 names what stands in for the preview. It
also records what it does **not** change: **Article 7** still asks for explicit confirmation of a
destructive change, and on this path nothing in code asks for it —
[FRAGMENT-ISSUES row 5b-161](FRAGMENT-ISSUES.md).

### 8.3 The rules reach the AI — the server's instructions

The server is built with **instructions**: the Instruction Registry's `host.chat`
([`brain/instructions/host.chat.yaml`](../brain/instructions/host.chat.yaml)), with the Constitution's
Articles **assembled at start-up, never copied** ([23 §9](23-heron-kernel.md)). A host reads them once
per chat, so they are short — `tests/test_instructions.py` holds a word budget — and they carry three
house rules beside the Articles: take a change back with **Revit's own Undo**, never with a reversing
change; a passing check means the model meets the values checked, **never "compliant"** — the engineer or
the authority decides; and **an unfamiliar word is looked up, and asked about** when nothing records it
([D-33](DECISIONS.md#d-33--heron-never-assumes-an-input-it-asks--and-it-asks-once),
[D-34](DECISIONS.md#d-34--herons-own-wording-is-english-understanding-the-user-is-not-herons-job)).

**Since 2026-11-12 the Articles reach a chat without their citations** — the *(Golden Rule N)* line that
closes one, and the targets of its links — **and with every word of the rule.** `host.chat` declares
`citations: leave-out`, and `heron_instructions._without_citations` leaves them out at assembly. A chat is
told never to read Heron's folder, so it could follow neither, and paid for each in every chat.
[`HERON_CONSTITUTION.md`](../HERON_CONSTITUTION.md) is not edited, and Heron's own agents are given their
Articles as the file has them. The room it made, inside the same word budget, went to one paragraph: a
reply from `revit_change`, `revit_read` or `revit_show` carries a line starting `outcome:`, and that
line, not the wording around it, says how the request ended (§8.12,
[row 5b-1562](fragment-issues/section-5b-rows-1551-1575.md)).

**Since 2026-11-28 they are held in characters as well as words, because the host cuts them.** Claude
Code gives a chat only the first 4,096 characters of a server's instructions
([its MCP page](https://code.claude.com/docs/en/mcp), *Tool search for MCP server authors*), and
`host.chat` had grown to 4,635: on the owner's PC the end of Article 12c and all of Articles 14 and 27
reached no chat ([row 5b-2080](fragment-issues/row-5b-2080.md)). The Articles still arrive word for word
and take most of that room, so the house rules were reworded shorter, none dropped, and the one on a
question that asks only whether Revit is connected now lives only in `revit_health`'s description,
which every chat with Revit is given up front (§8.6). `tests/test_tool_sizes.py` holds the whole, as
assembled, to the cap less a margin, and `tests/test_mcp_stdio.py` holds the off-Windows form a real
server serves, its no-Revit line in front, to the cap itself. A Claude Code older than v2.1.296 cuts at
2,048 ([row 5b-2081](fragment-issues/row-5b-2081.md)).
[`tests/test_outcome_line.py`](../tests/test_outcome_line.py) section 8 holds both halves: the paragraph
is there, and each Article's words are all there, in order.

**The same day, the room for the modeller's scope came from Article 9** ([D-211](decisions/D-211.md)).
Article 9 carried, in developer words, how a change from a chat meets it; the owner had it reworded in
the Constitution itself, in plain words, with its meaning, its exception and its compensating control
kept - so the chat still gets it word for word from the one source, and nothing is copied. The 276
characters that freed went to one new house-rule paragraph, for every modeller who installs Heron: work
on the modeller's selection, or the active view for *"these"*; change only what was asked and report other
problems unfixed; keep hosts, constraints and connections, replace nothing silently, clean nothing
unasked; and after a change, check what its reply counted.

If they cannot be assembled the server **still starts**, and says so in the same place the rules would
have been. The Constitution's Enforcement table now says which Articles reach every chat this way and
which do not, and the registry test fails when the two disagree.

### 8.4 Safety labels — advice to the host, never the gate

Every tool carries MCP's `readOnlyHint`, `destructiveHint`, `idempotentHint` and `openWorldHint`, and a
**title** a modeller can read, **read off `heron_tools` as it registers** — never typed at a tool:

| Risk | Read-only | Destructive | Idempotent |
|---|---|---|---|
| `READ`, `ANALYZE`, `SUGGEST` | yes | no | yes |
| `EXECUTE` | no | no | yes |
| `MODIFY`, `PUBLISH`, `ADMIN` | no | yes | **no** — asking twice can do the work twice |

**Since [D-202](decisions/D-202.md):**

- **A tool that keeps something the modeller gave or chose is not read-only**, whatever its risk:
  `heron_tools.KEEPS` names each one and what it keeps — saved commands, checklists, a project's
  governing standards, a loads or sprinkler job's answers. One that can
  delete or replace the modeller's own thing (saved commands, checklists) is **destructive**; one that
  adds another record on every call is **not idempotent**. A record Heron keeps of its own working — the
  audit trail, a gap note, a picture written and deleted — does not count.
- **`openWorldHint` is false** for every tool, because `heron_tools.OPEN_WORLD` is empty: Heron talks to
  a Revit on this PC, to its own files and to the Companion page on `127.0.0.1`, and
  `tests/test_tool_registry.py` holds that no file of the server imports a network client. Until D-202 it
  was left unset, which a host reads as *open*.
- **`EXECUTE` stays not read-only**, judged rather than assumed: selecting, zooming and Temporary
  Hide/Isolate change nothing in the model, but they replace what the modeller has selected or isolated
  on screen. Not destructive, because nothing they change is kept.
- **The title** is `heron_tools.TITLES`, served on the tool and in its labels; a tool the server
  registers without one fails `tests/test_tool_registry.py`.

A host may call a read-only tool without asking, which is why a **write labelled read-only** is the one
wrong label that matters, and why the labels are derived rather than written. **The gate stays in the
add-in (§4).**

**A description says when its tool is used, and never orders a call** (D-202): *"a question is
`revit_read`'s"*, not *"use `revit_read`"*; *"Use it when ..."*, not *"Call this BEFORE ..."*.
`tests/test_tool_registry.py` fails on a description that does.

### 8.5 One request, fewer turns — built 2026-09-30

**The cost was the turns, not the brain.** One chat request was four tool calls — `heron_lookup`, then
`heron_resolve` for what to type, then `revit_read` or `revit_change`, then a read to check — and each
call is a whole host turn of seconds. On top of that, every lookup re-parsed every `fragment.yaml`
before it searched: measured 1.87 s of a 1.95 s `heron_lookup`, where the search itself took 13 ms.

What changed, and what did not:

- **`revit_read` and `revit_change` take `request`**, the user's own words, in place of `capability`.
  As built then, they ran in that one call **only** when the words were a phrasing a `PROVEN` capability declares (the
  identity route with its run-unasked permission, `heron_search.may_run_unasked`) **and** every value it
  needs is in `values`. Anything else — a `DRAFT` exact match, a ranked guess, a missing value — sends
  **nothing** to Revit and hands back the candidates, **every one** with what it needs typed. Two more
  hand it back too (review on PR #369): a card still marked `PROVEN` whose **code changed since its
  proof** (D-30), and a match where the fragment the door would run is **not the provider** the words
  were matched to. **Never a score
  margin:** `heron_retrieve.Contest` measured that a wide lead does not separate a real question from
  an unreal one, and a threshold set here would be the dial D-33 forbids. **D-01 holds:** an exact
  declared phrasing leaves no meaning to decide, and every other case goes back to the host.
  **Since 2026-12-20 ([D-249](decisions/D-249.md)):** the words run off any card still in the library
  (any status before `DEPRECATED`), not only a `PROVEN` one, so a `DRAFT` exact match and a proof older
  than its code no longer hand back; the index and the file must still agree the card is live (row 127).
- **`heron_lookup` now carries what to type** for its top match, so `heron_resolve` is no longer a
  step of its own.
- **`heron_fragment.load` keeps a card's parse** until the file's bytes change (a content hash, never
  the mtime), and hands every caller a copy.
- **Every gate is where it was**, called in the same order: `risk_refusal`, `door_refusal`, the
  Changes switch in the add-in, the pinned model, one undo entry, D-99. The words path only chooses the
  capability; the door does the rest exactly as if the host had named it.

Measured in a container with no Revit — the bridge stubbed at the point a request would cross
(`tests/test_mcp_serves.py` §10 holds the behaviour). The sample: *select all ducts*, *how many doors on
level 1*, *set Comments on selected pipes to X*, *list sheets with no views*, *colour supply ducts blue*,
and one exact proven phrasing, *how many metres of duct is there*. A write's count includes the host's
read to check it:

| | tool calls, a read | tool calls, a write | Heron-side time, per request |
|---|---|---|---|
| before | 3 | 4 | 3.7 – 4.1 s |
| after, exact proven phrasing | **1** | 2 — derived, not measured: no write in the sample was one | ~0.09 s |
| after, anything else | 2 | 3 | ~0.09 s |

**NEEDS REAL REVIT:** the time Revit itself takes, and the host's own turn time, were not measured here.

### 8.6 A chat starts ready — built 2026-10-01

**What the owner asked:** *"when a chat starts the first time, agents check things like levels - that is
OK - but it also thinks and does other things. It should start the first-time checks as soon as
possible; for the rest, why do we need to check?"* Revit was never the wait: `revit_levels` answered in
0.11 - 0.14 s every time below. What a chat waited on was Heron's own start-up, one search turn, and
words that had nothing to do with Revit.

**Measured on the owner's PC with Revit 2024 open on *heron ai bulding*** - a fresh server each run, the
same store, three runs each, `revit_levels` read-only (the select was not run, so as not to replace a
selection he was working with):

| first `heron_lookup`, asked this long after the server is ready | `main` | this change |
|---|---|---|
| at once | **3 of 3 never answered** (cut off at 200 s) | 5.3 - 7.6 s |
| 8 s | 6.0 - 7.4 s | 1.8 - 2.3 s |
| 15 s | 7.1 - 7.5 s | 1.8 s |

A chat's first Heron call comes 5 - 12 s after the modeller's first message (twelve Revit chats read
back from the transcripts), and the server starts when the chat opens, so the middle row is the
ordinary case.

**What changed:**

- **The server freezes no more when it is asked straight away** (row 5b-272). The encoder's warm-up
  thread loaded numpy's DLL; a lookup on the event loop asked Revit its version, which starts a reader
  thread; Windows cannot start a thread while another holds its loader lock, and the two waited on each
  other. A stack dump of a frozen `main` shows exactly that. `heron_embed.warm()` now loads numpy on the
  calling thread first (0.24 - 0.36 s), after which the whole encoder loads in 0.7 - 0.8 s instead of
  9 - 14 s.
- **The encoder loads from the copy on disk** (`heron_embed._on_disk`) - no request to the hub, which
  waited out its timeout in four starts of five.
- **The store is prepared before anybody asks** (`heron_brain.warm_store`): the one-time part of a
  lookup - every card parsed, rows refreshed, the first encoder pass - runs on a background thread
  behind the encoder, and a lookup arriving meanwhile waits for it rather than doing it twice. **Only**
  for a private store, an install with no git, or the main checkout on branch `main`: a worktree's
  cards are unmerged work and the shared store is every chat's (rows 131, 136).
- **A few tools are given to the chat before it asks** - the lookup, the read and change doors and the
  first-time checks (the show door came later and is one search away, §8.9); `heron_tools.ALWAYS_LOADED` is the list, never this sentence - served with Claude Code's documented
  `_meta["anthropic/alwaysLoad"]`. Most Revit chats spent their first turn searching for a Heron tool
  (5 - 10 s). The cost is about 9,000 characters of descriptions in every chat (measured since by a
  command, §8.8); every other tool is still one search away, and nothing about what a tool may do
  changes.
- **A connection check is answered and nothing more is done.** The owner, 2026-10-01: when he asks
  first whether Heron is connected he wants that answer and then to say what is next - *"only need to
  check the connected or not"*. `revit_health`'s own description says so - and until 2026-11-28 the
  chat's rules (`host.chat`) said it too, until that room went to the Articles the host was cutting
  off (§8.3, [row 5b-2080](fragment-issues/row-5b-2080.md)); `tests/test_tool_sizes.py` keeps the
  description's sentence. Its WARNING about Changes being on is unchanged: it is a safety notice.
- **The developer's session line is silent in a modeller's chat** - the main checkout on `main` - and
  runs no git there ([`heron-session`](../.claude/skills/heron-session/SKILL.md)).

**Not changed, and why:** every gate; the per-lookup check that the cards have not moved - it still
cost about 2 s a lookup on this PC, not the 0.09 s §8.5 measured in a container, and fixing it reopened
#369's content-not-mtime choice (row 5b-271, **fixed 2026-10-09** - §8.7); the owner's own plugins and
settings, which are his.

**NEEDS REAL REVIT, IN A REAL CHAT:** the seconds from a modeller's first message to the first answer,
which includes Claude's own turns - [A21](needs-checking/group-a.md).

### 8.7 A new PC as quick as the old one — built 2026-10-09

**What the owner reported, 2026-10-08:** on a new laptop the first *"create a family"* took more than
seven minutes, where the office PC takes one or two, and the chat was seen reading `.md`, Python and C#
files. Investigated in a container with no Windows PC and no Revit; [row 5b-378](FRAGMENT-ISSUES.md) has
the whole of it.

**The cause Heron owned:** no tool handed over a job's METHOD. `heron_lookup` answered *"create a
family"* with one ranked capability, and the fifteen ordered steps of building a family lived only in
`brain/skills/family-creation.yaml` and [43](43-building-revit-families.md). The office PC's Claude Code
remembers Heron; a new one does not, so it read them off disk.

- **`heron_method`** — a READ tool, given to every chat at start (`heron_tools.ALWAYS_LOADED`), that
  hands over one job's method: what must be true first, the steps in order, and every capability
  it uses with its risk and status on this Revit. Empty, it lists every job.
  **A long method comes one stage at a time (2026-11-28, the owner's choice "One stage at a time").**
  `family-creation`, rebuilt on the owner's family standard, came to about 82,000 characters in one
  reply - near what a host takes from one tool before it cuts the end off, and the end is the rules and
  the report. A skill now may declare `stages`: the purpose lines its parts start at, checked by
  `heron_skill.validate` (`Skill.parts`). Asked with no `stage`, such a method is served a SUMMARY - it
  says first that it is not the method, then what must be true first, every stage with its id, size and
  how many capabilities it names, and every line of the method outside its stages (how to read it, the
  objective, the rules, the report). With `stage` - its id, a number, *"stage 3"*, or a word one heading
  alone has - it is that stage's whole text and the capabilities it names, each with its status here;
  anything else is refused with the list. The summary and the stages together hold every line of the
  purpose (`tests/test_skills.py` §11, `tests/test_mcp_serves.py` §22). A method that declares no
  stages is served whole, word for word as before.
- **`heron_lookup` and every `request=` hand-back name the jobs an answer is one step of**
  (`heron_skill.methods_for`): a skill is named only when it NEEDS a capability retrieval returned, and
  the words of the request only order those (D-01). A need the skill lists under `not-offered-by` - a
  tool it uses along the way, such as the family method's duct run in its project test - is still served
  with it but never names it ([row 5b-2090](fragment-issues/row-5b-2090.md)). Not for an exact declared phrasing that may run on
  its own - that request is one step.
- **The chat's rules say it** (`host.chat`): a job of several steps has its method in `heron_method`, and
  Heron's own folder is never read to work out a Revit job. The top of [`AGENTS.md`](../AGENTS.md) - which
  Claude Code reads when there is no `CLAUDE.md` - says the same, and what to do when no `heron` tool is
  listed at all.
- **`tools/heron-ready.py`** builds, once per PC, what a first chat would otherwise build while the
  modeller waits - the knowledge store, the search model - and names every missing package with its
  command ([WHAT-TO-INSTALL 1a](WHAT-TO-INSTALL.md)).
- **A lookup opens no file when nothing moved** (row 5b-271): 1,440 opens to 0 per lookup, measured in a
  container. On the owner's PC those opens were about 1 s of every 2 s lookup - derived, not measured.

**Left for the owner:** a committed `.claude/settings.json` could approve the `heron` server and allow
the read-only Heron tools without a prompt on every new PC. That widens Claude Code's own permissions,
which is his decision and not an agent's.

**MEASURED 2026-10-09 on the new laptop** - Windows 11, Revit 2024, Claude Code 2.1.293, `claude-opus-5-5`
at effort *xhigh* on every request; [row 5b-378](FRAGMENT-ISSUES.md) names the sources. The chat called
`heron_method` before any file read, then read `fragment.yaml` for how to write a value
([row 5b-397](https://github.com/Ajmalpshaik/Heron-AI/pull/462), open in #462). A fire alarm control
panel, 22 extrusions, took 367 s from request to finish; a duty/standby pump set, 107 forms, 792 s.
On 2026-10-09 Revit's own time across all 180 fragment runs was 17.2 s, Heron and the MCP client added a
median 0.68 s a batch, and about 93% of the active time was the model's own turns - extended thinking alone about
609 s. **Nothing on the laptop was broken.** What lengthened those turns and is Heron's: the `revit_change`
hand-back, 322,725 characters across the two builds and about 70% of it helpers and a repeated trailer
([row 5b-407](fragment-issues/section-5b-rows-401-425.md)), and one form per call
([Q-62](OPEN-QUESTIONS.md)).

**NOT MEASURED:** the office PC's minutes for the same family, and the model, effort level and fast-mode
setting its chat runs - which this section never considered and `heron-ready --snapshot` does not record
([Q-61](OPEN-QUESTIONS.md)).

**THE `revit_change` HAND-BACK IS A SHORT CHANGE REPORT SINCE 2026-10-17** ([row 5b-407](fragment-issues/section-5b-rows-401-425.md)).
Each reply says what Revit reported the write changed - added, modified and deleted, by category, a
setup step's apart from the fragment's - and names a **run record**, one file per write under
`HeronPaths.Runs` holding every element id and the whole reply, which `heron_run_record` pages back from
disk without Revit. The KEPT paragraph is printed once per batch of calls and the add-in's one sentence,
carrying the undo rule whole, on the rest; a value the last reply of the same capability showed word for
word is counted rather than printed again. Replayed through the real tool, 172 kept changes shaped from
`CREATE_FAMILY_EXTRUSION`'s code went from 213,332 characters to 160,364, 24.8% less. **NOT RUN IN REVIT** - whether
`DocumentChanged` reaches every commit the write path makes is [Group EV](needs-checking/group-ev.md).

**MEASURED 2026-10-11 on the same laptop** - a 165-form generator (156 extrusions, 5 sweeps, 4 revolves)
built in one chat, `claude-opus-5-5` at effort *xhigh* on every request. 1,423 s from request to finish,
and the model's own turns were 95% of it; one planning turn before the first form took 617 s and 60,600
thinking tokens. Revit's own time over the 198 fragment runs of 2026-10-11 was 23.5 s, two-thirds of it
seven fragments compiling on their first run. Heron's server added a median 24 ms to each call outside Revit (38 to 75 ms
measured from the transcript, which adds Claude Code's handling). The search index ran in one call, a
`heron_lookup` of about 0.44 s: every `revit_change` named its capability, which skips retrieval. **The
trained model and re-ranker installed on 2026-10-10 did not measurably slow family builds** - four builds
on each side of the install, 9.47 s a form before and 9.90 after, well inside either side's spread (7.28 to
16.03 s before, 8.62 to 16.45 after), the model's share 93% both times. Their cost is memory
([WHAT-TO-INSTALL §2](WHAT-TO-INSTALL.md)).

**Calls sent together run one at a time, and that is on purpose.** Every tool call holds the server's one
`_revit_lock` (taken in `_recorded`; its comment reads *ONE CONVERSATION WITH REVIT AT A TIME*), so a batch
of ten `revit_change` calls sent in parallel queues in the server: in 173 back-to-back pairs none overlapped,
and the gaps between them came to about 7.2 s over the whole build. Revit would line them up anyway - the
add-in has one ExternalEvent and one queue (`RevitDispatcher.cs`) - so taking the lock away could save at
most those seconds, and would lose what it guards: a second pipe connection displacing the first and losing
its answer ([40 §4](40-heron-companion.md)). One case costs more, read from the code and not seen in this
build: a `heron_resolve`, `heron_method` or `heron_lookup` that arrives while the knowledge store is still
being prepared waits for it inside the lock (`_PREPARING`, `mcp/server/heron_brain.py`), and every other
tool call waits behind it. The lever Heron has is fewer calls, not parallel ones: `CREATE_FAMILY_FORMS`
(DRAFT that day, [Q-62](OPEN-QUESTIONS.md); `PROVEN` since 2026-10-17, below) builds many forms in one. Two small per-call costs the measurement found
are rows [5b-427 and 5b-428](fragment-issues/section-5b-rows-401-425.md); the sweep's shape note that #472
left short is [5b-429](fragment-issues/section-5b-rows-426-450.md).

**NOT MEASURED:** what the 617 s turn spent its thinking on - the thinking text is not stored - and the
office PC ([Q-61](OPEN-QUESTIONS.md)).

**THE NEXT RE-TIMING IS TAKEN THE SAME WAY - built 2026-10-17.** Both measurements above were worked out
by hand from the chat's transcript and the add-in's audit trail, the files [row 5b-378](FRAGMENT-ISSUES.md)
names. [`tools/time-family-build.py`](../tools/time-family-build.py) does that hand's work: given the
chat's `.jsonl` and `audit-YYYYMM.jsonl` it prints request to finish, the model's share, thinking tokens
and seconds, the model and effort the chat ran, the Heron calls and the `revit_change` hand-back, Revit's
own time and its first runs, Heron's time around Revit a batch and a call, and forms built and seconds a
form - each with the file and lines it was read from, and **NOT MEASURED** for what those files cannot
show, never an estimate. Heron's server alone is one of those: it keeps each call's seconds in memory
(`heron_companion.Activity`), so the server figure above came from the MCP client's log, which the tool
does not read. [`tests/test_time_family_build.py`](../tests/test_time_family_build.py) holds it to
synthetic transcripts shaped like both builds, with a negative case. **Not yet run on the owner's two
transcripts**, which are on the laptop; its first real use is the re-timing of `CREATE_FAMILY_FORMS`
([D-116](DECISIONS.md)).

**MEASURED 2026-10-17 - one `CREATE_FAMILY_FORMS` call and the fragment warm-up; the chat re-timing NOT
RUN.** On the laptop's Revit 2024.3 one call built 109 forms - a list the size of the pump set - in 3,536 ms
of Revit's own time, rolled back ([Group DA](needs-checking/group-da.md), DA5), where the pump set's 107 forms
one call each had taken 11 batches ([row 5b-378](FRAGMENT-ISSUES.md)). The warm-up took the first fragment
after a Revit start from 4,329 ms to 1,214 ms - OFF against ON, `report-family-forms`, each read a minute
after connecting, the cached run 2 to 4 ms either way ([D-56](decisions/D-56.md)'s baseline: 5,193 ms cold).
A family built by a chat with `CREATE_FAMILY_FORMS` is **NOT RUN**: when this was measured `revit_change`
ran a PROVEN capability only ([D-117](decisions/D-117.md), superseded by [D-246](decisions/D-246.md) and then [D-249](decisions/D-249.md), under which
a DRAFT card's change is kept as a PROVEN one's), so `tools/time-family-build.py` has still not timed a build. The group's results say which add-in each run
used and why the warm-up's switch was read from the Claude app's own copy of `heron.config`
([row 5b-1004](fragment-issues/section-5b-rows-1001-1025.md)).

**MEASURED 2026-10-17, LATER THE SAME DAY - a family built by a chat with `CREATE_FAMILY_FORMS`, timed by
`tools/time-family-build.py`.** Both cards were PROVEN by then ([pull request #624](https://github.com/Ajmalpshaik/Heron-AI/pull/624)).
The laptop's Revit 2024.3 (release 2024.3.6, session 51856), on the add-in whose files are dated 16:33Z that
day - the one DA2 and the warm-up ran on. The owner asked for *"Pump. Just pump. But. Little bit detailed."*
The chat made the family file from `Metric Mechanical Equipment` (`CREATE_FAMILY_DOCUMENT`) and six materials
in one call. It then built a fixed end-suction pump set in five `CREATE_FAMILY_FORMS` calls, one per group -
base frame, pump body, nozzles, shaft and coupling, motor - and made three `COMBINE_FAMILY_FORMS` cuts: the
anchor holes, the suction bore and the discharge bore. Then it looked, as the family method's step 13 says:
`REPORT_FAMILY_FORMS` read 44 forms of 44 and 3 cuts, and `View 1` was pictured. No connectors:
`ADD_FAMILY_CONNECTOR` was DRAFT. The tool read the chat's transcript and the add-in's `audit-202610.jsonl`,
over the window from the owner's request to the picture (`--since 2026-10-17T17:53:25.525Z --until
2026-10-17T18:01:24.569Z`):

| | |
|---|---|
| request to finish | 479.0 s; waiting on the person 0 s |
| the model's own turns | 357.0 s, 74.5%. Thinking 284.3 s and 24,103 tokens; the longest turn 135.4 s (12,653 thinking tokens), the one that worked out every part before the first group. `claude-opus-5-5`, effort *xhigh*, standard speed on all 28 requests |
| tool calls | 122.1 s; 24 Heron calls, 11 of them `revit_change`, whose hand-back came to 28,698 characters |
| Revit's own time | 101.6 s over 18 fragment runs, median 3,044 ms; the 9 first runs in the session 71.4 s |
| Heron's time around Revit | a median 0.439 s a call (middle half 0.341 to 0.529 s; range 0.314 to 3.475 s, 20 calls) |
| Heron's server alone | **NOT MEASURED** - the tool's own reason: the server keeps each call's seconds in memory only |
| forms built, seconds a form | **NOT MEASURED** - the five replies print `formCount` 4, 10, 10, 6 and 14, and the tool reads none of them ([row 5b-1030](fragment-issues/section-5b-rows-1026-1050.md)) |

**Most of Revit's own time here was the owner's.** Every kept write showed [D-126](DECISIONS.md)'s *"Keep
what Heron just did?"* box, and the audit's `ms` runs round the whole job, box included. Revit's journal
(`journal.0016.txt`) has ten boxes in the window, every one answered *"Keep it"*: 24.8 s and 24.0 s for the
first two - the materials and the first group, the two runs the audit times at 26,570 and 26,140 ms - and 1.6
to 6.4 s for the other eight, 80.9 s in all. The tool cannot see a box and counts it as Revit's
([row 5b-1031](fragment-issues/section-5b-rows-1026-1050.md)). The 2026-10-09 and 2026-10-11 builds ran before
D-126 had a box, so they compare with this one on the model's share and on Heron's time around Revit, not on
Revit's own time. The transcript and the audit as read are kept at `%TEMP%\heron-work\pump-1017\` on the
laptop, so the tool can be run on them again once row 5b-1030 is fixed.

**RE-RUN 2026-10-18 - the same build, on the tool with rows 5b-1030 and 5b-1031 fixed** ([pull requests
#634](https://github.com/Ajmalpshaik/Heron-AI/pull/634) and [#635](https://github.com/Ajmalpshaik/Heron-AI/pull/635)).
`tools/time-family-build.py` as on `main` at `e7c0301e`, on the same transcript, audit and window, with
`--journal journal.0016.txt --journal-utc-offset +03:00` added. As it prints them: **forms built 44**, read
from the five `CREATE_FAMILY_FORMS` replies; **seconds a form 10.9 s**, request to finish over forms built;
**Revit's own time less the boxes 20.7 s** of 101.6 s (the 9 first runs 16.3 s of 71.4 s), from ten Keep boxes
inside the chat's runs, every one *"Keep it"*, 80.9 s - the count read from the journal by hand above. Heron's
server alone is still **NOT MEASURED**, for the reason above. Every other figure in the table came out the
same but the `revit_change` hand-back, 28,190 characters, not 28,698: the first run counted each escaped
newline and quote in Heron's wrapped reply twice (row 5b-1030), and the tool as it stood at `5d99a553` still
prints 28,698 and no form on the same files.

### 8.8 What the tool list costs a chat — built 2026-10-17

**What the owner asked:** cut what Heron's tool list costs in every chat. [D-03](DECISIONS.md) accepted
the cost in so many words - *"MCP tool schemas cost context on every request"* - and mitigated it with a
small core set, which since §8.6 is `heron_tools.ALWAYS_LOADED`. Nothing measured what that set or any
other tool cost; §8.6's *about 9,000 characters* was a sentence.

- **`python mcp/server/heron_tools.py --sizes`** prints every tool's description, input schema and whole
  served JSON, largest first, with the ALWAYS_LOADED totals and the size of the instructions every chat
  is given. Descriptions are read off the source with `ast` and need no SDK; schemas are written by the
  SDK and say **NOT MEASURED** without one. `--json` is for a machine, and
  [`change-evidence.py`](../tools/change-evidence.py) now records the description totals in every capture.
- **[`tests/test_tool_sizes.py`](../tests/test_tool_sizes.py)** holds the ALWAYS_LOADED descriptions
  together, and every tool alone, to a budget - and holds that no trim drops an argument's name or the
  sentences the two doors stand on, because a budget teaches people to cut words to buy the number back
  (D-100's first reason). **It is a gate: a tool over budget stops a pull request -
  [D-118](DECISIONS.md#d-118--a-tool-description-over-its-budget-stops-a-pull-request)**, the owner's
  answer of 2026-10-17 to the question D-100 settled the other way for the routing score.
- **The description served is the docstring cleaned, on every Python.** Python 3.12 - the owner's - served
  every line indented four spaces, so the same list cost more on his PC than in a container
  ([row 5b-491](fragment-issues/section-5b-rows-476-500.md)).
- **What left a description is said where it is needed**, and kept as a comment under the docstring,
  which no host is served:

  | what | where the host hears it now |
  |---|---|
  | `expect_from`'s `where k=v` form, and why empty is the safe default | `_contract_lines`, under any capability that takes a value from the fragment before it |
  | D-106's Admin and Publish switches, and what each covers | the refusal names the switch that is off (`heron_failure`); one line in `revit_change` says so, and not to route round it |
  | Articles 7, 9 and 10 in full | `host.chat`, every chat's instructions; `revit_change` keeps a one-line pointer to 7 and 10 |
  | `heron_hvac` and `heron_fire`'s lists of calculations | the catalogue an empty `calculation` returns |
  | the questions an ASK ONCE answer asks | that answer, which names them |
  | the full `inputs` shapes of the loads and sprinkler tools | their top-level keys stay; every question names its own path or its project or profile |

**MEASURED 2026-10-17 through the SDK's own `list_tools`**, 45 tools, characters:

| | `main`, Python 3.12 (the owner's) | `main`, Python 3.13 | this change, either |
|---|---|---|---|
| every description | 47,170 | 44,246 | **36,560** |
| the whole list as served | 69,349 | 66,425 | **58,394** |
| ALWAYS_LOADED's six descriptions | 7,258 | 6,814 | **4,292** |
| ALWAYS_LOADED as served | 10,595 | 10,151 | **7,546** |

The ten largest descriptions, read off the source (so without 3.12's indentation):

| tool | before | after |
|---|---|---|
| `revit_change` | 2,870 | 1,309 |
| `heron_fire` | 2,349 | 1,375 |
| `revit_sprinkler_hydraulics` | 2,075 | 1,412 |
| `revit_building_loads` | 2,008 | 1,325 |
| `revit_sprinkler_layout` | 1,826 | 1,211 |
| `heron_hvac` | 1,773 | 1,094 |
| `revit_read` | 1,520 | 1,040 |
| `heron_check` | 1,256 | 808 |
| `revit_export_check` | 1,201 | 650 |
| `heron_research` | 1,190 | 690 |

SDK 2.3.0 on Python 3.12.3 and 2.2.0 on 3.13.16, in a cloud container. *As served* is the tool's whole JSON
- name, description, input schema, output schema, safety labels and `_meta`; what reaches the model is at
least the name, description and input schema, and the rest is the host's to pass or not. Run
`python mcp/server/heron_tools.py --sizes` for today's figures rather than reading these.

**Not changed, and why:**

- **The Companion ANALYZE tools as `heron_method` jobs** - `revit_building_loads`, the two sprinkler tools,
  `revit_edit_table`. Considered and not done: none is in ALWAYS_LOADED, so each costs a chat only once a
  search loads it, and each opens a Companion panel and hands it the reply, which a method - a list of
  steps for the chat to run - cannot do. Removing a tool the modeller's chats call is the owner's decision.
- **Every tool was served with an `outputSchema`, and every answer twice - changed 2026-12-21.** Each tool
  is declared `-> str`, so the SDK listed a schema for it - 6,343 characters across the list - and sent
  each answer as text and again as `structuredContent`. Which copy a host shows its model is measured now:
  in Claude Code a `heron_lookup` answer reached the model as the structured copy, one escaped line with
  every line break written `\n`. So the server asks the SDK for the text alone (`structured_output=False`,
  in `heron_server_core._Labelled`): no output schema is listed, and an answer arrives as the lines Heron
  laid out. How the call ended is in the result's `_meta` (§8.12).
- **`host.chat`** - [`tests/test_instructions.py`](../tests/test_instructions.py) already holds its word
  budget, and since 2026-11-28 [`tests/test_tool_sizes.py`](../tests/test_tool_sizes.py) holds its
  characters to what the host delivers (§8.3).

**NOT MEASURED, AND IT NEEDS A REAL CHAT:** whether Claude Code chooses the right Heron tool as often from
the shorter descriptions. Nothing in a container can show it.

### 8.9 A door that only shows — `revit_show`, and the temporary isolate — built 2026-10-17

**What was wrong:** *"show me / zoom to / isolate these"* needed Changes ON. The add-in's gate has always
let `EXECUTE` through with Changes off — `HeronPermissions.ReadOnlyCeiling` is `Execute`, *"changes what is
shown, never what exists"*, and [12 §1](12-security-and-permissions.md) gives `EXECUTE` *"change selection,
open a view, zoom"* and no confirmation. Only this side held it back: §8.1's door is `ANALYZE`, so an
`EXECUTE` fragment reached Revit only through `revit_change`, inside the write path's transaction
([row 5b-497](fragment-issues/section-5b-rows-476-500.md)).

- **`revit_show` is the third door.** It sends `run_fragment_show`, declared `EXECUTE` in the add-in and
  routed to the read door's executor with **no transaction open** — so Revit refuses a change to the
  model, and the add-in counts the model around the run as it does a read
  ([row 5b-350](fragment-issues/section-5b-rows-326-350.md)) - and what an `EXECUTE` fragment can change is
  the selection, the camera and the active view.
  Its ceiling is its own row, through the same `door_refusal`: `MODIFY` and above are refused before
  anything is sent. `revit_read` still refuses an `EXECUTE` fragment, and its refusal now sends the chat
  here rather than to `revit_change`.
  Everything else is §8.1's: the pin, the proof line, the words path, `expect_from`.
- **It is one search away, not given before the chat asks.** `heron_tools.ALWAYS_LOADED`'s six left less
  of §8.8's budget than a door's description takes when this was built - `python mcp/server/heron_tools.py
  --sizes` prints what they cost today - and raising the budget is [D-118](DECISIONS.md)'s to decide. `revit_read`'s
  refusal of an `EXECUTE` capability names it, and its description was trimmed to fit its own budget.
  So do `revit_change`'s two refusals a screen-only job meets first - not proven, and Changes off - and
  `heron_method`'s list of a job's capabilities says `EXECUTE` runs through it.
- **Revit's Temporary Hide/Isolate needs a transaction, so it is not a fragment.** `revit_isolate_temporary`
  and `revit_reset_temporary` call FIXED operations, `isolate_temporary`, `hide_temporary` and
  `reset_temporary` (`RevitTemporaryView.cs`): one transaction round `IsolateElementsTemporary`,
  `IsolateCategoriesTemporary`, `HideElementsTemporary`, `HideCategoriesTemporary` or
  `DisableTemporaryViewMode`, in the active view, taking element ids - Revit's number or a family form's
  long id - or BIM category words. `mode=hide` is Revit's own HH, sent as its own operation so an older
  add-in refuses it rather than isolating ([row 5b-2024](fragment-issues/row-5b-2024.md)). A
  transaction opened for fragment code with Changes off would be a write path with no switch in front of
  it; these open one for Revit's temporary-view calls and nothing a caller sends.
- **A DRAFT runs here and says DRAFT, as a read does.** Proof never decided a run that keeps nothing:
  [D-117](DECISIONS.md)'s items 3 and 4 left a read and a show unasked, and since [D-249](decisions/D-249.md) a fragment's status gates no
  run at all. The show door opens no transaction, so it keeps nothing in the model.
- **Inside a link, too, with no question first.** [Article 7](../HERON_CONSTITUTION.md) asks for
  confirmation before *"anything touching a linked model"*, and selecting or zooming to linked elements is
  not touching it — the owner's answer to [Q-65](OPEN-QUESTIONS.md), [D-124](DECISIONS.md). So
  `ZOOM_TO_LINKED_ELEMENTS` runs through `revit_show` like any other `EXECUTE` fragment.

**Two things a risk word cannot say, and both doors with the switches off refuse them** (rows
[5b-591](fragment-issues/section-5b-rows-576-600.md) and [5b-592](fragment-issues/section-5b-rows-576-600.md)):
code that writes to disk - `heron_tools.disk_refusal`, at `revit_read` and `revit_show`, before a session
is bound - and code that opens a transaction of its own, which the add-in refuses on the read and show
paths and under `noTransactionOpen` (`Heron.Core`'s `HeronSourceScan`). Both read the code with comments
and strings blanked, and neither sees what is done through reflection.

**Opening a view, and what still needs Changes ([D-125](DECISIONS.md)):** `OPEN_VIEW` declares
`noTransactionOpen` - *run me with none open* - which the show door lets through, where the edit-scope need
it declared until then was refused ([row 5b-498](fragment-issues/section-5b-rows-476-500.md)). A fragment
whose code needs Heron's transaction is declared `MODIFY`, so `ISOLATE_ELEMENTS` goes through `revit_change`
with Changes on, and the show door's refusal names `revit_isolate_temporary` for Changes off
([row 5b-499](fragment-issues/section-5b-rows-476-500.md)).

`tests/test_read_door.py` section 10 holds the show door over every fragment in the library,
`tests/Heron.Kernel.TestHost` section 9 runs the gate over every switch combination, and
`tests/test_mcp_serves.py` calls all three tools through a real SDK. **None of it had run in Revit when this
was written** — [NEEDS-CHECKING Group ES](needs-checking/group-es.md).

> **As built (2026-10-18): first run in Revit.** Group ES ran on the owner's laptop, Revit 2024.3, on the
> scratch model *Heron Safety 2024*. `revit_show` selected and zoomed to the ducts of one plan; it was not
> refused for Changes, and the element count and the Undo list were unchanged (ES1). It refused a
> `MODIFY` fragment before sending it (ES2 part a, ES11). It opened a view with Changes off (ES9). The
> temporary isolate refused a bad request (ES4).
> **Found:** every `revit_isolate_temporary` and `revit_reset_temporary` adds an entry to Revit's Undo
> list, with Changes off (ES3). Whether Ctrl+Z ends the isolate was not answered. **Not run:** the link
> rows ES5 to ES8 and ES16 (the model has no links), the rest of the group, and Revit 2020.

### 8.10 What a chat is not offered — built 2026-10-17

- **Off Windows, the library alone**
  ([D-132](DECISIONS.md#d-132--off-windows-the-heron-server-serves-its-library-alone-and-no-revit-tool)).
  A cloud session has no named pipe and no Revit. The server registers only `heron_tools.LIBRARY` there,
  so no `revit_` tool appears, and its instructions open by saying no Revit can be reached
  (`LIBRARY_ONLY` in `heron_server_core.py`). On Windows every tool is served, as before.
  `tests/test_mcp_stdio.py` and `tests/test_tool_registry.py` hold it.
- **A question is never offered a change**
  ([D-128](DECISIONS.md#d-128--a-request-the-host-calls-a-question-is-never-offered-a-capability-that-changes-the-model)).
  When the host calls a request a question, it passes `question` to `heron_lookup`. Every capability
  above the level just below the change door's is then left out, the identity route included, and the
  answer says how many were left out ([`heron_retrieve.py`](../brain/heron_retrieve.py)). The host
  decides that it is a question; Heron does not
  ([D-01](DECISIONS.md#d-01--execution-host-claude-code-plugin)).
- **Each door that does not write looks the user's words up under a ceiling** — built 2026-11-21.
  `revit_read` asks them as a question (D-128 above). `revit_show` asks them under its own declared
  risk, EXECUTE, read from the tool registry, so no card it would refuse is ranked or listed, and its
  hand-back says how many were left out
  ([row 5b-1951](fragment-issues/row-5b-1951.md)). And because a question keeps EXECUTE in its
  ranking while `revit_read` runs nothing above ANALYZE, an EXECUTE card in the read door's list is
  marked *run it with revit_show, not revit_read*
  ([row 5b-1961](fragment-issues/row-5b-1961.md)). `revit_change` still ranks everything.

### 8.11 What a lookup says of each capability — built 2026-11-11

A chat learned that a capability was `DRAFT` from `revit_change`'s refusal, one turn after choosing it:
on a ranked answer `heron_lookup` printed the capability and its provider, and nothing about how far it
is proved, what it may do, or which door runs it.

- **Every capability a lookup lists carries its status, its risk and the door that runs it** - the
  best match on three lines of its own (`status`, `risk`, `run with`), each runner-up on its one line.
  The status is the card's own, read with `heron_brain.proof_status`, the answer `revit_change` refuses
  on; a `PROVEN` card whose code moved after its proof reads `PROVEN but STALE`
  ([D-30](DECISIONS.md#d-30--a-fragment-is-promoted-by-one-recorded-proof-not-by-a-count-of-runs)).
  **That line is seen only from a knowledge store built before the code moved** - staged 2026-11-11 on
  a scratch copy of the library, in the same process and in a new one. A store built afterwards does not
  hold such a card at all: the lookup then answers with another capability and says the store does not
  match the checkout. The
  door is asked of the registry, never typed: `revit_read` up to its ceiling, `revit_show` up to its
  own unless the card's code writes a file, `revit_change` for the rest (`_lookup_door`). Which folder
  declares which capability is read once and kept while no card's name, modified time or size has
  changed (`_folders_by_capability`), so the lines cost a stat of each card and no open. **What that
  saves on the owner's PC has not been measured**: [row 5b-271](fragment-issues/section-5b-rows-251-275.md)
  is where opening every card was found to be a lookup's cost there.
- **Where `revit_change` would refuse it, the line says so** - since [D-249](decisions/D-249.md) only a card
  whose file could not be read; a DRAFT runs as a PROVEN card does - the client's own `unproven_refusal`
  and `keep_mode`, asked and not copied (`_how_it_runs`, `_held_words`).
- **Nothing is ranked, hidden or floored by any of it.** The list is the brain's, in the brain's order;
  which capability the user meant stays the host's to decide
  ([D-01](DECISIONS.md#d-01--execution-host-claude-code-plugin), [D-65](decisions/D-65.md),
  [D-100](decisions/D-100.md)). `tests/test_mcp_serves.py` section 17 holds all three.
- **The refusal itself names what comes next, and only what exists.** It states the card's risk.
  Since [D-249](decisions/D-249.md) no card is refused for want of a proof - an unproven `ADMIN`, `PUBLISH`
  or `EXECUTE` card runs when its switch is on - and only a card whose file could not be read is
  refused, since its risk, and so its switch, is unknown. It points at no other capability:
  `revit_change`'s description forbids trying one to get round a refusal.
  `tests/test_admin_publish.py` section 7 holds it.
- **The two closing paragraphs are said whole once per server process, and in one line after - and
  `heron_capabilities` says both whole every time.**
  `heron_lookup`, `heron_resolve` and `heron_capabilities` ended every answer with which door runs what
  and how much is proved, and `heron_method` a job's method with the first: the same words each time,
  measured 2026-11-11 over stdio off Windows at 28% of a lookup's reply and 36% of a resolve's. The
  first of `heron_lookup`, `heron_resolve` and `heron_method` to answer in a process still carries them
  whole (`_SAID_IN_FULL` in `heron_mcp_server.py`). **The one line stands on its own, because once a
  process is not once a reader:** `.mcp.json` starts one server for a whole Claude Code session, which
  outlives a cleared or compacted conversation and answers a subagent too, so the short form says the
  limits itself, points at nothing said before, and names `heron_capabilities` for the full text.
  **The line is never dropped:** every answer still hands
  back that a change is gated and how many capabilities are `PROVEN`, which
  `tests/test_brain_reachable.py` and `tests/test_mcp_serves.py` hold. The tools outside those four say
  their line whole, as before. `tests/test_mcp_serves.py` section 18 and `tests/test_mcp_stdio.py` hold
  it. Measured the same way at this change, 2026-11-11: a lookup of a sentence nothing declares went
  from 3,113 characters to 2,399 with its three new lines, and a resolve from 2,947 to 1,982.
- **How many are `PROVEN` is counted over the cards still in the library.** The sentence counted every
  `fragment.yaml`, so its *"the other N are not"* took each retired card for a capability nobody had
  proved ([row 5b-1521](fragment-issues/section-5b-rows-1501-1525.md)). Which statuses retire a card is
  the brain's to say (`heron_brain.retired_statuses`); `tests/test_served_claims.py` holds the sentence
  to the files.
- **`heron_resolve` says why it has no release to filter by, in the lookup's words.** It was typed
  *"No Revit is connected"* whatever was found - off Windows, where none can be reached
  ([D-132](DECISIONS.md#d-132--off-windows-the-heron-server-serves-its-library-alone-and-no-revit-tool)),
  and with several Revits connected and none chosen
  ([row 5b-1506](fragment-issues/section-5b-rows-1501-1525.md)).
- **Recorded, not repaired.** The list a door hands back for the user's own words (`request`) still
  names each capability's risk and not its status
  ([row 5b-1523](fragment-issues/section-5b-rows-1501-1525.md)). And the first lookup of a server that
  has just started ranks nearness as noise while calling it the trained model; asked again, the same
  words rank properly ([row 5b-1522](fragment-issues/section-5b-rows-1501-1525.md)).

### 8.12 How a call ended, in one fixed word — built 2026-11-12

Every reply was prose. How a call ended **was** worked out — `_ended`, `heron_failure`'s outcomes, the
add-in's own `verdictKind` — and shown to the Companion's activity list alone, so a chat told *kept* from
*refused* from *nobody knows* by reading sentences
([row 5b-1159](fragment-issues/section-5b-rows-1151-1175.md)). It got that wrong more than once: a refusal
read as success, and *"never ran"* said of an answer that was lost.

- **The three doors say it on one line** — `revit_change`, `revit_read` and `revit_show` — **and so
  does `revit_undo_last`**, since 2026-11-12, and **`revit_apply_move`**, since 2026-11-19
  ([row 5b-1563](fragment-issues/section-5b-rows-1551-1575.md)) (`heron_tools.STATES_OUTCOME`). **Since
  2026-11-20 the inventory reads, the single-purpose tools and `revit_offer_settings` say it too**, each
  return read against the table: a good reply `ANSWERED`, no Revit to ask `NOT RUN`, an answer from
  another model withheld `REFUSED`, a selection or an isolate already made there `OUTCOME UNKNOWN`.
  `revit_view_image` answers with a picture, so no line carries its word. **Since 2026-11-21 the tools
  that open a Companion panel and `heron_checklist` say it too**: a panel opened `ANSWERED`, a read that
  did not answer its own word, an answer from another model or the Companion switched off `REFUSED`,
  Heron's own working stopped after a good read `NOT ANSWERED`; a checklist run `ANSWERED` when any
  check answered, and otherwise its checks' word. And `revit_health`, `revit_links` and
  `revit_use_session` the same day ([row 5b-1945](fragment-issues/row-5b-1945.md)): a report or a
  choice made `ANSWERED`, nowhere to send it `NOT RUN`. **A saved
  command run from Revit's Commands panel carries the same line**, set by the same function from the
  door's own word (`heron_command_run.py`, issue [#1043](https://github.com/Ajmalpshaik/Heron-AI/issues/1043) - not yet run in Revit). And a change Revit kept in
  which nothing changed closes on its word, never on the add-in's *"was KEPT"*. The line is `outcome: `, a
  word, and what the word means and what to do next:

  ```text
  ADD_CURTAIN_GRID_LINES ran in Project1.
  outcome: KEPT - Revit kept this call's transaction; the result lines say what, if anything, it changed
    inputs: all as given
  ...
  ```

  ```text
  Heron has nothing that does 'NO_SUCH_CAPABILITY_AT_ALL', so nothing has been sent to Revit. Ask heron_lookup ...
  outcome: NOT RUN - nothing ran in Revit and nothing needs undoing; choose or fix what the reply names, then ask again
  ```

  Both are a door's own reply against the suite's stand-in Revit, cut short where the dots are.

- **Every line stands alone.** A chat is told to go by the line and not by the wording around it (§8.3),
  and some replies say nothing more — a change that came back `ok` with no verdict says only that it ran.
  So what follows the word leans on no sentence of the reply.

- **One vocabulary, in one table** — `heron_server_core.OUTCOMES`: each word, what its line goes on to
  say, and what it means. Nothing else decides a word.

  | Word | Said when | Read from |
  |---|---|---|
  | `KEPT` | a change ran and Revit kept its transaction — not a claim that anything changed | the add-in's `verdictKind` is `kept` and no field beside it says otherwise — never `ok` alone |
  | `NOTHING CHANGED` | a change Revit kept in which nothing changed: Revit reported no change, and every result the capability declares read zero - so there is nothing to undo. Anything found, made or changed - a partial result - stays `KEPT` | the add-in's `verdictKind` is `kept`, its `changes` report (with `events` and `witnessed`) counted nothing with none unreadable, and every `role: result` on the card reads zero - `kept_nothing`, [D-168](decisions/D-168.md), [row 5b-1657](fragment-issues/row-5b-1657.md) |
  | `ANSWERED` | a read or a show ran to its end and answered - not when the capability itself said no and found or did nothing, which is `REFUSED`; or `revit_undo_last` with `check_only` said whether Undo would be sent, and sent nothing | the door's own last return |
  | `NOT ANSWERED` | a read stopped before it answered: its code threw, or Heron's clock or a Revit dialog stopped it. Nothing is rolled back, because no transaction was open | `heron_failure`'s `rolled_back`, at `revit_read` |
  | `REFUSED` | Heron or Revit looked at what was asked and said no, or Heron would not show an answer from another model, or the capability itself said no and made nothing in a change Revit kept - or, at `revit_show`, an EXECUTE capability that said no and did nothing - or a capability that reads, whose every result is empty and which said why it did not answer - or a dry run whose rollback held and which the capability itself said no to ([row 5b-2992](fragment-issues/row-5b-2992.md)) | `_ended("refused")`, or `heron_failure`'s `refused` for a code it has a row for, or `kept_nothing` for a card's own `refused` - or, where it has none, the text it declares `role: refusal`, such as a size table's `problem` ([row 5b-2408](fragment-issues/row-5b-2408.md)) - with every result zero - past a filled one only where the card marks it `state: true`, what the model holds whatever was done, and no result flag is raised ([D-168](decisions/D-168.md), [row 5b-1635](fragment-issues/row-5b-1635.md)), or `shown_refusal` at `revit_show` for an EXECUTE card's own `refused` or `problem` with every result empty and no flag of its raised ([row 5b-2281](fragment-issues/row-5b-2281.md)), or `read_refusal` for a reading card's own `refused` with every result empty ([issue #2265](https://github.com/Ajmalpshaik/Heron-AI/issues/2265)) |
  | `NOT RUN` | nothing said no: there was no capability by that name or those words, no Revit session to send it to, Heron's library could not be read, or Revit was busy or held by another chat | the door, `_ended("handed_back")`, or `heron_failure`'s `never_ran` |
  | `ROLLED BACK` | a change was not kept: it failed part way, Heron stopped it, the modeller pressed Discard, or it was asked as a dry run - and where Revit counted no change in one, its line says there was nothing to change | `heron_failure`'s `rolled_back` at `revit_change`, or a Discard or a dry run whose `rolledBack` is true |
  | `STILL RUNNING` | Revit took it and has not finished, or is still asking the modeller; or `revit_undo_last` sent Revit's Undo, which Revit runs after the reply - sent, not yet done | `heron_failure`'s `running`; the add-in's own `sent` at `revit_undo_last` |
  | `OUTCOME UNKNOWN` | the answer was lost, too large, unreadable or not an object; the failure is one Heron has no row for; a rollback was not confirmed, or a verdict contradicts itself; it ran - or Undo was sent - in a model this chat does not work on; a show stopped part way; the door broke after its request had left, or did not say how it ended | `heron_failure`'s `unknown`, and everything the rows above do not claim |

  **`REFUSED` or `NOT RUN`:** `REFUSED` when Heron or Revit looked at what was asked and said no to it;
  `NOT RUN` when nothing said no. So nothing by that name is `NOT RUN` whether the capability was named or
  the modeller's words were. **And not "not sent":** some of what `NOT RUN` covers was sent — Revit was
  busy, or another chat held the model — and the add-in answered before anything ran.

- **A word never says more than the code that returned knew.**
  - `KEPT` is never said of an `ok` that names no verdict, never while Revit is still asking Keep or
    Discard (that is `STILL RUNNING`), never of a Discard, and never of a verdict the fields beside it
    contradict. It claims the transaction and nothing else: a fragment that found nothing to change is
    `KEPT` too, so the line says *"what, if anything, it changed"* and promises no undo step.
  - `ROLLED BACK` says what is known — **Heron asked Revit to roll the whole job back** — and not that it
    held. An error reply from the add-in carries no field for that
    ([row 5b-1559](fragment-issues/section-5b-rows-1551-1575.md) — C#, and a real Revit).
  - **A dry run is `ROLLED BACK` only on the add-in's verdict that its rollback held** - the reader a
    Discard's reply goes through (`_change_outcome`). One that did not hold, one Revit did not confirm,
    and a reply that says `kept` to a request sent without `apply` are `OUTCOME UNKNOWN`. Until
    2026-11-12 a dry run said no word at all, so a good one read `OUTCOME UNKNOWN`
    ([row 5b-1592](fragment-issues/row-5b-1592.md)).
  - **A dry run that held carries its own words after the word**, `ROLLED_BACK_AS_ASKED` beside the
    table: *asked as a dry run ... Revit's Heron said the rollback held*. The table's line ends *"once
    what stopped it is fixed"*, and nothing stopped a dry run.
  - **So does a keep Revit counted no change in** (`unchanged`, D-160 item 4; since 2026-12-28,
    [row 5b-2833](fragment-issues/row-5b-2833.md)), `ROLLED_BACK_NOTHING_TO_KEEP`: *there was nothing to
    keep; sending it again would change nothing again*. The word stays `ROLLED BACK`. Not where the run
    left something outside the model.
  - **So does an Admin or Publish job refused after its code ran** (since 2026-11-21,
    [row 5b-1933](fragment-issues/row-5b-1933.md)). Heron's clock, a stop, a Revit dialog, the run guard
    or a throw can end one part way: its group in the model is rolled back, or - [D-192](decisions/D-192.md) -
    it had none, and a file it wrote or a document it made, saved or closed is outside both. The add-in's
    refusal says so in `outsideStands`, and `ranOutsideTheModel` for a job with no group, and the line's
    words after ROLLED BACK say that part still stands and that sending the job again would do it twice -
    `ROLLED_BACK_OUTSIDE_HELD`, `ROLLED_BACK_OUTSIDE_ASKED` or `ROLLED_BACK_NO_GROUP` beside the table. The
    word itself is unchanged. Not yet run in Revit.
  - **A reply has one line that starts `outcome:`, whatever it quotes.** A door's reply can quote text
    Heron did not write - a refusal's message, a fragment's exception. Any other line that starts the way
    the outcome line does is set in by two spaces, with every word kept
    ([row 5b-1596](fragment-issues/row-5b-1596.md)).
  - **It is said only where something was open to roll back.** `heron_failure` calls `fragment_threw`,
    `ran_too_long` and `dialog_refused` rolled back whichever operation they came from; on the read and
    show paths no transaction is open. There the same failure is `NOT ANSWERED` for a read, and `OUTCOME
    UNKNOWN` for a show, whose selection or view may stand as the run left it.
  - **Every failure code `heron_failure` has no row for is `OUTCOME UNKNOWN`, at every door** — and so is
    nothing coming back at all. On a read the classifier files such a code under `refused`, which answers
    *may this be asked again* and not *did anything run*: `handler_failed` is raised by the bridge after
    the job may have run ([row 5b-1560](fragment-issues/section-5b-rows-1551-1575.md)).
  - **A door that breaks after its request has left still answers.** Heron's own code raising once Revit
    has been asked used to reach the host as the SDK's bare *"Error executing tool"* — which says nothing
    of a change that may have been made, and is what a chat sends again. From the line the request leaves
    on, the door answers `OUTCOME UNKNOWN` itself, names the kind of fault and not its text, and writes
    the traceback to the server's own log. Raised before anything was sent, it is the SDK's to report, as
    it always was.
  - **It fails closed.** A door that returns without saying how it ended is `OUTCOME UNKNOWN`, never
    guessed to have worked.

- **Where the line stands: the reply's second line**, directly under its opening sentence. Not the
  first and not the last, because both ends of a door's reply were already held by
  `tests/test_mcp_serves.py`: a kept change to a model never saved **opens** with the *NEVER SAVED*
  warning, and a hand-back **closes** on the sentence naming the door to call again. Neither assertion
  was edited.

- **And in the result's `_meta`, for a host that reads fields.** The same word is `heron/outcome` there,
  read back off the reply's own line (`outcome_of`) so the two cannot disagree. A host does not show
  `_meta` to its model, so the line in the text stays the one a chat goes by. From 2026-11-12 to
  2026-12-21 the word stood beside `result` in the structured content; that second copy of the reply is
  no longer sent (§8.8). An SDK 1.x result has no `_meta` to carry it, and there the text alone says it.

- **Never `isError`.** The SDK sets that itself, for a tool that raised. A refusal is Heron working; and
  the MCP schema says of the flag only that it lets the model *"see that an error occurred and
  self-correct"* — trying again is the one thing a chat must not be invited to do with an outcome nobody
  knows. What each host does with a flagged result is **not measured**
  ([row 5b-1561](fragment-issues/section-5b-rows-1551-1575.md)).

- **Additive.** Take the line out and the reply is, character for character, what the door's body
  returned. The line is added where every tool call already passes (`_recorded`), so the Companion's page
  and Revit's Heron panel — which run a door's body through `_through` — read exactly what they read
  before, and the activity list still shows the reply's own first sentence and the label the tool gave.

- **The chat is told, in its instructions** (§8.3): a door's reply carries a line starting `outcome:`,
  and that line, not the wording around it, says how the request ended.

[`tests/test_outcome_line.py`](../tests/test_outcome_line.py) holds all of it against a stand-in Revit:
a word for each ending through the real tool functions, every return of the three doors it can force
(and a list of those it cannot), the line taken out again, and the SDK's own dispatch. It was seen to
fail before the code was written — and again before each correction a review asked for — and run on the
SDK installed here and on the one [`requirements-lock.txt`](../requirements-lock.txt) pins. **None of it
has met a real Revit**: which reply the add-in sends for each ending is the C#'s.

**Not built, and recorded:**

- **A run that is still going carries no id to follow** — the second half of
  [row 5b-1159](fragment-issues/section-5b-rows-1151-1175.md), which needs the add-in to send one and a
  real Revit to show it. Until then the line says what a chat can do: not send it again, and ask the
  modeller what Revit shows. A fragment that never ends is stopped by its own run clock
  ([D-129](DECISIONS.md#d-129--a-fragment-that-never-ends-is-stopped-by-a-run-clock-it-carries-and-the-bridge-can-stop-heron-again)).
- **Only the tools on `heron_tools.STATES_OUTCOME`.** Since 2026-11-21 every tool that says `_ended`
  is on it but `revit_view_image`, which answers with a picture. A tool joins when its returns have
  been read against the table, because each one's "ok" is a different fact
  ([row 5b-1563](fragment-issues/section-5b-rows-1551-1575.md)). `revit_undo_last` joined that way on
  2026-11-12 ([row 5b-1610](fragment-issues/row-5b-1610.md)): Undo sent is `STILL RUNNING`, never
  `KEPT`; each refusal `REFUSED`, a chat pinned to no model among them; no session, or an add-in
  older than the tool, `NOT RUN`; no answer, or an Undo sent in a model this chat does not work on,
  `OUTCOME UNKNOWN`. Tested without Revit.
- **A sent Undo holds every other job back for a moment, and is not forgotten after it**
  ([D-157](decisions/D-157.md)'s dated note, [row 5b-1605](fragment-issues/row-5b-1605.md)). Revit
  runs a posted Undo after Heron's request returns, on whichever model is on screen then. So for a
  short wait (`HeronUndoGuard.SentWait`) the add-in refuses any job from `EXECUTE` up - `revit_show`,
  `revit_change`, a second `revit_undo_last`, in any model and from any chat - with `undo_pending`,
  which is `NOT RUN`: *"Heron sent Revit's Undo for 'x' in 'Tower' at 14:33 and has not seen Revit
  run it yet, so nothing was run ..."*. A read goes on. After the wait jobs run again, but until
  Revit reports an undo in that model a change kept there ends *"Heron cannot take this back
  itself: revit_undo_last would refuse - an Undo Heron sent earlier has not been seen to run; it may
  still run and take this change ..."*. **The posting operation is `undo_own` since 2026-11-16**
  ([Q-88](open-questions/tier-2.md): only the chat that made a change may undo it), not the first
  build's `undo_last` nor `undo_guarded`: a Revit still running an add-in built before answers
  `unknown_op`, and the chat is told its Heron is older and that nothing was sent. Not run in Revit
  ([Group NU](needs-checking/group-nu.md)).
- **Which copy a host shows its model** was measured on 2026-12-21: the structured one, in Claude Code. So
  only the text is sent now (§8.8), and it carries the word.

### 8.13 Slash commands for common jobs — MCP prompts, built 2026-11-28

A host lists a server's **prompts** as commands, and running one puts its text in the chat as the
modeller's own turn ([D-210](decisions/D-210.md) item 3). Each of Heron's is the sentence a modeller
would type anyway, in Revit words:

| Prompt | Title | What it asks |
|---|---|---|
| `check-model` | Check my model | what in the open model will cost the modeller time - reads only |
| `build-family` | Build a family | a new family, a step at a time; optional `family`, what kind in one word |
| `revit-connected` | Is Revit connected? | whether Heron reaches Revit, and which model it would work on |
| `what-heron-can-do` | What can Heron do? | the jobs Heron knows, and how much is proven |

The list, the titles and every word are [`heron_prompts.PROMPTS`](../mcp/server/heron_prompts.py) -
`python mcp/server/heron_prompts.py` prints them; where this table differs, the file is right.

- **A prompt only names a job.** It decides nothing ([D-01](decisions/D-01.md)) and orders no tool
  call ([D-202](decisions/D-202.md)): the host reads it as it reads any turn, and decides.
  `tests/test_tool_registry.py` holds every prompt's words to the same rule as a tool's description.
- **It names only a tool this server serves.** Off Windows that is the library alone (§8.10), so a
  prompt whose words name any other tool is left out at start-up, with a line on stderr saying so -
  never listed and then refused. `tests/test_mcp_stdio.py` asks a real server over stdio for every prompt, with
  and without its argument, and holds both negative cases: the check finds such a prompt, and
  `register` leaves it out.
- **The command's name follows the server's.** Claude Code lists a prompt as
  `/servername:promptname (MCP)`, and `/mcp__servername__promptname` runs it too
  ([its MCP page](https://code.claude.com/docs/en/mcp), *Use MCP prompts as commands*, read
  2026-11-28). For today's user-scope `heron` server that is `/heron:check-model`. Under the plugin
  the server is `plugin:heron:heron`, and **the exact command name there is a PC check, not a claim**.
- **One word to an argument.** Claude Code splits what follows a command on spaces, so `family` asks
  for one word - `door`, `tag`, `fitting` - and, left out, the prompt asks the modeller instead.
- **No size budget moves.** Prompts are listed on their own, not in the instructions (§8.3) or any
  tool's description, and `python mcp/server/heron_tools.py --sizes` printed the same before and after
  this change.

**Seen in a headless Claude Code, 2026-11-28** - `claude -p` 2.1.332 in a Linux cloud container, with the
server from `main` at `219f1928` given by `--mcp-config` under the user-scope entry's name, `heron`. The
session listed every prompt:
`mcp__heron__check-model`, `mcp__heron__build-family`, `mcp__heron__revit-connected` and
`mcp__heron__what-heron-can-do`. `/mcp__heron__build-family door` ran as a command with `door` as its
argument, and `/mcp__heron__build-family` with nothing after it ran too. `/mcp__heron__no-such-prompt` was
not a command and was answered as an ordinary message. **`/heron:build-family door` was not run as a
command there** - it went to the chat as plain words - so the `/heron:` form is the `/` menu's, which a
headless run has not got.

**And under the plugin, the same day** - the folder `tools/build-plugin.py` builds, loaded with
`claude -p --plugin-dir`: the server connected as `plugin:heron:heron` and every prompt was listed as
`mcp__plugin_heron_heron__<prompt>`. `/mcp__plugin_heron_heron__build-family door` ran with `door` as its
argument, and the chat went on to the door and window family method. **A prompt is there only once the server
has connected**: it was still starting when the session opened, and the same command sent as the first message
was answered as not installed.

**Not yet seen in the `/` menu of an interactive chat on the owner's PC:** the names it shows, for the
user-scope server and under the plugin, and that a prompt picked from it runs.
[Group RE](needs-checking/group-re.md), issue [#1521](https://github.com/Ajmalpshaik/Heron-AI/issues/1521).
