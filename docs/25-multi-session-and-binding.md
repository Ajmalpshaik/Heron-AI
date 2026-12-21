# 25 — Multi-Session, Document Binding & Stale Reads

> Derived from [Field Notes — Proven Bridge Behaviour](00e-field-notes-proven-bridge.md), behaviour proven live
> 2026-08-20 in a **working implementation**.
> **[NOTE]** blocks are engineering commentary added during review.
>
> This document carries more weight than most in this repository, because it describes what a real
> bridge already does rather than what a specification hopes for. Where it disagrees with a design
> document, **it wins**.

---

## 1. What the working bridge already proves

Five things the four specification documents either got wrong, left open, or never mentioned — all
settled here by evidence:

| # | Proven | Consequence for Heron |
|---|---|---|
| 1 | **Per-process pipes work; a single shared pipe does not.** Before 2026-08-20 every Revit tried to use one shared line and the second Revit simply refused to start | [D-02](DECISIONS.md) is confirmed — pipe name must carry the process id. This was a real failure, not a hypothetical |
| 2 | **The AI's script runs on the thread that draws the screen. While it runs, Revit is genuinely frozen. No add-in can change that** | **[A1](PROPOSALS.md) confirmed from the field.** The Revit API threading constraint — absent from all four specifications — is real, and their own working code hit it |
| 3 | **If the user is mid-command, the AI cannot interrupt. It waits** | Confirms `ExternalEvent.Raise()` is a request, not a guarantee ([03 §4](03-heron-revit.md)). "Revit is busy" is a normal state, not an error |
| 4 | **The whole session list is a connect-time snapshot.** It is written once, when Connect is clicked, and never updates | The list must be **built live at ask-time**, not read from a cache. See §2a |
| 5 | **One Revit can hold several projects open**, and commands land on whichever window is in front — which changes when the user clicks | Choosing the *Revit* is only half the problem. See §4 — this is the most dangerous finding in the note |
| 6 | **The list never shows which Revit another chat is already using.** *"The information exists in Revit, it is just never written down where I can see it"* | The lease (§3) is not only a safety mechanism — it is the missing data that makes the list honest |
| 7 | **Making Revit not freeze cannot be done.** Working around it needs a whole separate process, already recorded as out of scope | Settled. Do not chase it. See §6a |

**[NOTE]** Point 2 deserves emphasis. Four specification documents, several hundred sections, and the
single hardest constraint in the platform never appears in any of them — but it is written plainly in a
note describing software that already works. That is the difference between designing a system and
running one, and it is why these field notes are treated as authoritative here.

---

## 2. Bridge discovery — the piece [D-02](DECISIONS.md) was missing

> Each Revit hosts its own private line named after its process number, and advertises itself in
> a per-process file under the bridge directory — in Heron, `%LOCALAPPDATA%\Heron\bridges\<pid>.json`.

**[NOTE]** [D-02](DECISIONS.md) settled the *transport* (named pipes, per-PID naming) but never said how
the client **finds** the pipes. Named pipes cannot be enumerated usefully. The working bridge answers it:
a **discovery directory** — one small JSON file per live bridge, named by PID.

Adopted for Heron, with additions the field notes imply but do not state:

```text
%LOCALAPPDATA%\Heron\bridges\<pid>.json
```

Each file should carry:

| Field | Why |
|---|---|
| `pid` | The identity. Everything else can change; this cannot |
| `pipeName` | What to connect to |
| `revitVersion` | Mixed versions run side by side — the client must know which it is talking to |
| `addinVersion` | The version triangle in [04 §5](04-heron-mcp.md) |
| `startedAt` | Distinguishes a fresh session from a stale file |
| `protocolVersion` | So an old add-in and a new server refuse cleanly |

**[NOTE - changed during implementation, 2026-08-27]** The directory moved from `%APPDATA%`
(Roaming) to `%LOCALAPPDATA%` (Local) while building Step 1.

Roaming AppData **synchronises between machines** in a domain environment - which is exactly where
Heron's users work. A discovery file announcing process 24156 would follow the user to a different PC,
where that process does not exist. The client would try it, fail, and prune it, so the system
self-heals - but it is noise that never needed to exist.

Runtime state belongs to the **machine**, not to the person. Preferences and learned skills roam;
a live process id does not. Enforced by `HeronPaths` ([D-17](DECISIONS.md)).

**Two rules the field notes make necessary:**

1. **Do not put the document name in the discovery file.** That is exactly what produced the stale-name
   trap (§1.4). The document is queried live, on demand, or not at all.
2. **A JSON file is not proof the bridge is alive.** Revit crashes without cleaning up. The client must
   verify the PID is running *and* the pipe answers before listing a session as available — and remove
   the stale file when it does not.

> **As built (2026-10-18):** off Windows there is nothing to discover. The bridge is a Windows named
> pipe, so in a cloud session the Heron server serves its library tools alone and declares no `revit_`
> tool at all ([D-132](DECISIONS.md)).

---

## 2a. The session list — static facts in the file, dynamic facts on demand

> *"The list is written once, when you first click Connect. It never updates."*
>
> *"You close BL006A, open BL003A, and the list still says BL006A. This actually happened on 20 Aug.
> You'd be picking from a list that lies to you — at exactly the moment where being wrong is most
> expensive."*

**[NOTE — this corrects §1.4 of an earlier draft of this document.]** The stale name is a *symptom*.
The cause is that the entire list is a snapshot taken at connect time. Fixing the name field alone would
leave the same class of bug waiting in every other field.

One principle fixes all of it:

| Kind of fact | Where it lives | Examples |
|---|---|---|
| **Static** — true for the life of the process | The discovery file | `pid`, `pipeName`, `revitVersion`, `addinVersion`, `protocolVersion`, `startedAt` |
| **Dynamic** — can change at any moment | **Queried live, every time the list is built** | open documents, active document, lease state, health |

The discovery file is an **address book**, not a status report. It tells the client *where* the bridges
are. Everything about what a bridge is currently *doing* is asked of the bridge, at the moment the
question is asked.

That single rule removes both traps at once: the name cannot go stale because it is never stored, and
availability becomes reportable because it is fetched rather than remembered.

### Building the list costs one round trip per bridge

Discovery enumerates the files; the client then pings each live bridge in parallel for its current
document and lease state. Bridges that do not answer are dropped from the list **and their stale files
removed**. On a machine running three or four Revits this is milliseconds, and it is the one moment in
the whole platform where being wrong is most expensive — worth paying for.

### What the user sees — never process numbers

> *"Stop showing you process numbers like `39344`."*

```text
1) Revit 2024 — Tower A     (free)
2) Revit 2020 — Podium      (in use)
```

The user says `1`. Heron does the rest.

**[NOTE]** This corrects a mistake in the earlier draft, which said *"PID is the identity"* without
qualification. Both halves are true, of different audiences:

| | Identity used |
|---|---|
| **Internally** — binding, leases, pipe names, audit log | **PID.** Never the document name |
| **To the user** — the picker, confirmations, results | **Revit version + project + availability**, chosen by list number |

A process number is meaningless to a BIM modeller and asking them to read one is a small violation of
[Golden Rule 1](14-golden-rules.md). The list should show what they actually recognise — which building
they are working on — while Heron binds to the PID underneath.

**Requirements for that display:**

- **Project name comes from the live query**, never from the file. That is the whole point.
- **`(free)` / `(in use)` comes from the lease** (§3). Without a lease there is nothing truthful to show,
  which is why [Q-36](OPEN-QUESTIONS.md) is a display question as much as a safety one.
- **If a Revit holds several projects open, say so** — `Revit 2024 — Tower A (+2 more projects)` — because
  picking the Revit is only half the decision (§4).
- **List numbers are per-question, not identities.** They are never reused across prompts and never
  stored.

> **As built (2026-12-03) — the owner's answer to [row 5b-1132](fragment-issues/section-5b-rows-1126-1150.md)
> ([D-225](DECISIONS.md), issue [#927](https://github.com/Ajmalpshaik/Heron-AI/issues/927)).** The picker is
> `SessionBinding.describe` in [`heron_session.py`](../mcp/server/heron_session.py). Each row is the list
> number, the Revit release, **the model in front** - from the lease-exempt `info` (`open_model_named`), or
> *no model named* when the add-in sends none - and the lease state from `availability` in
> [`heron_bridge_client.py`](../mcp/client/heron_bridge_client.py): `(free)`, `(in use by this chat)`,
> `(in use by another chat, ~N min left)` or `(availability unknown)`. **The process number is shown only
> to break a tie**: two lines that would otherwise read the same - two Revit 2024s with one project, or
> with none named - each add `, session <pid>`, and no other line carries one. Choosing by list number
> works: `revit_use_session` takes the number or the session id. Held by
> [`tests/test_session_binding.py`](../tests/test_session_binding.py); not yet seen on a PC with two
> Revits open ([Group SD](needs-checking/group-sd.md) SD1). Until 2026-12-03 each row showed
> `(session <pid>)` and no project.

---

## 3. Session binding — one chat, one Revit

Proven behaviour, adopted wholesale:

| Situation | Behaviour |
|---|---|
| One Revit connected | Bind automatically. Never ask |
| Two or more connected | **Nothing is sent to Revit at all** until the user chooses. Never guess |
| Already bound | Every command goes there. A third Revit opening later does **not** re-ask |
| The bound Revit closes | **Stop and say so.** Never slide onto a different session |
| Chat A → Revit 1, chat B → Revit 2 | Independent. No interference |
| Chat A **and** chat B → the same Revit | **The second is refused**, and told why. Since Step 6 a lease decides this ([D-22](DECISIONS.md)) — the newer connection still takes the *pipe*, but not the right to use it. Before that they fought and the last speaker cut the other off mid-job |

> **As built (2026-10-18) — one model, one chat at a time ([D-141](DECISIONS.md), the owner's design).**
> The last row holds between two **people**, not between one person's chats. The lease is held by the
> request's `client` id, and `.mcp.json` sends the same one from every chat on the PC (`heron-pc` since
> [D-224](decisions/D-224.md), `ajmal-pc` before), so
> the owner's own chats never refused each other - and shared what the add-in kept for one chat. Since
> D-141 every request also carries the chat's own `conversation` id, and the add-in **holds a model for
> the chat whose request ran against it**:
>
> | Situation | Behaviour |
> |---|---|
> | Chat A and chat B, same Revit, **different models** | Both work. One chat may hold several models |
> | Chat A and chat B, same Revit, **the same model** | **The second is refused** before anything runs: *"Model 'X' is in use by another chat ... Nothing was sent to the model."* `model_in_use`, never ran |
> | Chat A goes quiet, says it is done, or the modeller presses **Free this model** | The model is free at once (done, the button) or after `bridge.modelHoldMinutes` quiet minutes, 3 by default. Chat B never has to close chat A, and chat A can come back later |
> | The model closes, or Revit does | The hold is gone - it lives in memory only |
>
> The lease stays exactly as it is, per Revit and per person. The carried chain and the D-138 Keep grant
> are now each chat's own. Revit's thread still runs one job at a time (§6). The rule is
> `HeronModelHold`, claimed in `RevitOperations.Run` after the gate; not yet run in Revit -
> [Group HK](needs-checking/group-hk.md).

**[NOTE]** *"Nothing is sent to Revit at all until you say which one — the AI is not allowed to guess"*
is the correct default and it should be a hard rule, not a preference. Guessing which project to modify
is the single worst thing this platform could do. It belongs in the
[Constitution](../HERON_CONSTITUTION.md).

**[NOTE]** *"The Revit you chose closes → everything stops. It never slides onto a different project"*
is equally important and easy to get wrong. A naive implementation that re-runs discovery on
disconnection would silently rebind to whatever is left — and the user's next command would land on
someone else's model. The binding must be **explicit, sticky, and fail closed**.

### A binding the user never made is not sticky

**[NOTE]** **Field-proven, and absent from every specification.** *"Explicit, sticky, fail closed"*
above covers a session the user actually chose. It says nothing about the far more common case: one
Revit was open, so the client simply used it. That is an **assumption**, not a choice, and the two must
not be treated alike.

Track **how** the current session was arrived at, and the four cases resolve differently:

| How it was bound | What changes | What must happen |
|---|---|---|
| Assumed — only one was open | a second Revit appears | **Ask.** The user never chose this one |
| Assumed — only one was open | it closes | **Stop and say so** - *"the Revit you were using closed - which one now?"* - the same as a choice. [Article 12a](../HERON_CONSTITUTION.md) stands ([D-225](DECISIONS.md), row 5b-1157); until 2026-12-03 this row said *quietly take the remaining one*, against the Article |
| **Chosen** by the user | more Revits appear | Keep their choice. Do not ask again |
| **Chosen** by the user | it closes | **Stop and say so.** Never slide onto another project |

Without that distinction, *"sticky"* is implemented as *"keep whatever we picked first"* — and opening
a second Revit mid-conversation leaves every later command silently going to the first one. That is the
wrong-model failure this whole document exists to prevent, arriving through the mechanism meant to stop
it. **Found by running it, not by reasoning about it.**

Whichever way it refuses, the refusal must say **"nothing has been sent to Revit"** in as many words.
The user's first thought on any refusal is *did it half-do something?*, and answering that unasked is
the difference between a safe stop and a frightening one.

The mechanism is built in [Step 5](27-build-order.md), in
[`heron_session.py`](../mcp/server/heron_session.py).

### Which Revit — the whole rule as one picture, as built (2026-10-18)

This is `SessionBinding.resolve` in [`heron_session.py`](../mcp/server/heron_session.py), asked before
every call that reaches a Revit. It is [Article 12a](../HERON_CONSTITUTION.md) and
[Golden Rule 20](14-golden-rules.md) in code.

```mermaid
flowchart TD
    Q(["A Heron call<br/>that needs Revit"])
    N0{"Any Revit<br/>connected?"}
    NONE["Nothing sent<br/>press Heron on the ribbon"]
    B{"This chat already<br/>bound to one?"}
    LIVE{"Still<br/>connected?"}
    CH{"You chose it,<br/>or it is the only one?"}
    N{"How many<br/>connected?"}
    USE["Use that Revit<br/>every call goes there"]
    ASK["Nothing sent<br/>Heron lists them by number"]
    STOP["Stop and say so<br/>never slide onto another"]

    Q --> N0
    N0 -->|none| NONE
    N0 -->|yes| B
    B -->|no| N
    B -->|yes| LIVE
    LIVE -->|yes| CH
    CH -->|yes| USE
    CH -->|"no: assumed, and<br/>another appeared"| ASK
    LIVE -->|"no, it closed<br/>chosen or assumed"| STOP
    N -->|"one · assumed"| USE
    N -->|"more than one"| ASK
    ASK -.->|"you choose · revit_use_session"| USE

    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef brain fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:1.5px,color:#F7F5F2
    class Q,NONE,ASK,STOP user
    class N0,B,LIVE,CH,N brain
    class USE revit
```

<details>
<summary>Same thing as plain text</summary>

```text
A Heron call that needs Revit
  Any Revit connected?           none -> nothing sent; press Heron > AI Bridge > Heron on the ribbon
  This chat already bound?
    no  -> how many connected?   one          -> use it (ASSUMED, not chosen)
                                 more than one -> nothing sent; Heron lists them by number
    yes -> still connected?
             yes -> chosen by you, or the only one?  yes -> use it
                                                     no  -> it was assumed and another Revit has
                                                            appeared: nothing sent, Heron lists them
             no  -> had you chosen it?               yes -> STOP and say so; never slide onto another
                                                     no  -> it was assumed: STOP and say so too
                                                            (Article 12a, D-225 - this counted again
                                                            and took the one left until 2026-12-03)

From the list you choose with revit_use_session (a list number or a session id). That is CHOSEN:
it stays bound while other Revits come and go. Choosing also moves the model pin to that Revit's
model in front, and drops anything pending from the old model.
Every refusal says "Nothing has been sent to Revit" in as many words.
```

</details>

Every case is run without Revit by `tests/test_session_binding.py`. The case *two connected, none chosen*
was met on the owner's PC on 2026-09-19, with sessions 20472 and 36908 live
([FRAGMENT-ISSUES row 130](fragment-issues/section-5-rows-126-150.md)).

### What the lease protects — **per process, not per document**

**[NOTE]** A natural assumption, and a wrong one: *"two chats on the same Revit are fine as long as
each talks about a different model."* They are not.

The contention is at the **bridge**, not the document. Both chats connect to the same named pipe on the
same Revit process, so the second still displaces the first regardless of which model each is discussing.
Two models open does not make two sessions.

> **One Revit is one door.** Two chats cannot walk through it at once, even heading for different rooms.

So the lease is scoped to the **Revit process (PID)** — the same unit as the pipe, the discovery file and
the session binding. One lease per Revit, held by one chat, covering everything that Revit has open.

The conflict matrix, stated once:

| Setup | Conflict | Why |
|---|---|---|
| Chat A → Revit 2020 · chat B → Revit 2024 | **No** | Different processes, different pipes |
| Chat A → Revit 2020, no other chat | **No** | One holder |
| Chat A → Revit 2024 · chat B → the **same** Revit 2024, **different models** | **Yes** | Same process, same pipe, same lease |
| Chat A → one Revit holding two models, both handled by that one chat | **No** | One holder. But document pinning still applies — see §4 |

> **As built (2026-10-18):** between two of the **same person's** chats this matrix is not what decides -
> they send one `client` id and share the lease. Since [D-141](DECISIONS.md) the **model** decides: two
> of their chats on different models of one Revit both work, and two on the same model are one at a
> time (§3 above). Between two people the lease still refuses the second, as the matrix says.

**[NOTE]** Two documents in one Revit are also **not parallel**. They share the single Revit thread
(§6), so work on one freezes the other. Two models is not two workers. Real concurrency only exists
across two Revit processes — which is the same conclusion as §6a reaches from the freeze side.

**[NOTE]** One consequence for the UI: selection is per-document. If Heron sets a selection in a model
that is not in front, the operation succeeded but the user will not *see* it until they switch to that
model. Any result reporting a selection should name the document it applies to — which
[Golden Rule 20](14-golden-rules.md) requires anyway.

### The one thing Heron should improve

> Chat A and chat B on the same Revit **fight**. Whichever speaks last takes over and cuts the other
> off. It is not a queue — a job running mid-way gets chopped.

This is the working bridge's known limitation, and the reason for the standing rule
*"don't go to Revit, another session is running."*

**[NOTE]** Nothing is corrupted, because each chat reconnects on its next call — but a half-finished job
being *chopped* is a genuine hazard once Heron can write to models. Chopping a read is harmless.
Chopping a `MODIFY` mid-transaction is not, and under [Golden Rule 16](14-golden-rules.md) it must roll
back cleanly rather than leave a partial change.

Three options, in increasing cost:

| Option | Behaviour | Assessment |
|---|---|---|
| **A. Warn only** | Detect the takeover, tell both chats plainly | Cheapest. Matches today's behaviour but stops it being silent |
| **B. Lease** *(recommended)* | A chat holds a short renewable lease. A second chat is **refused** with *"Revit 24312 is in use by another session"* rather than taking over | Small change, removes the hazard entirely. Fail closed, consistent with §3's binding rules |
| **C. Queue** | The second chat waits its turn | Sounds nicer, behaves worse — an invisible queue means a command runs minutes later against a model that has since changed. That is the stale-read problem (§5) with extra steps |

**Recommendation: B.** And a lease must never block a `MODIFY` **rollback** — cleanup always wins over
the lease, or an interrupted transaction could be stranded.

> **Correction, 2026-08-28, after building it.** *"Removes the hazard entirely"* above is too strong,
> and the gap is in the transport rather than in the lease.
>
> The pipe is displaced **when a second chat connects** — before any request arrives, and therefore
> before the lease can be consulted, because the chat id travels in the request body and there is
> nothing to identify the caller at connect time. So a second chat is refused, but the first chat's
> **in-flight request is still lost**.
>
> What that costs, precisely: the first chat loses one reply, reconnects on its next call, and keeps its
> lease. If it was mid-write, the operation itself is unaffected — it runs on Revit's own thread and the
> pipe closing does not reach it — but the answer is lost, so the chat is told the outcome is unknown
> and to check the model. Which is correct, and is still a worse experience than not being interrupted.
>
> Closing it properly means holding both pipes open until the lease has spoken, which is a change to the
> **proven** transport layer (`MaxServerInstances` is 2 precisely so preemption works). Not attempted
> from a machine that cannot compile it. The lease removes the **takeover**; it narrows rather than
> eliminates the **interruption**.

> **Correction, 2026-10-13 - the lost reply was not "one", and it is closed now.** On 2026-10-13 a chat
> sent nine `CREATE_WALL` calls at once and two came back *"the answer was lost"*; all nine had built
> their walls, and the add-in logged two displacements in that second
> ([FRAGMENT-ISSUES 5b-458](FRAGMENT-ISSUES.md)). Measured on a stand-in host running the real bridge
> sources: one chat sending one request at a time, with a second process merely **pinging** the same
> Revit every 150 ms, got 0 of 30 answers back - so "the first chat loses one reply" understated it.
> Every connection, from any process, cut off whatever answer was owed at that moment.
>
> **What changed, and what did not.** The newest connection still takes the session, and a displaced
> connection that is only waiting for its next request is still dropped at once. A displaced connection
> whose request **Revit is still running** now keeps its pipe until the answer is written, then
> closes, so the chat is told what happened. That is "holding both pipes open" for exactly as long as an
> answer is owed, and no longer: the lease is untouched, and the pipe's instance limit is 16
> (`PipeInstances` in [`BridgeServer.cs`](../revit/Heron.Bridge/BridgeServer.cs)) so that the
> finishing pipe, the newcomer and the next listener can exist together. Measured afterwards on the
> same stand-in: every one of the 30 came back. **What is left:** a request that reaches an idle pipe in the instant
> it is displaced is not run at all - read in the code (`Connection.TryBeginAnswer` in
> [`BridgeServer.cs`](../revit/Heron.Bridge/BridgeServer.cs)), not measured on Windows. The client
> cannot see that, so it does not call it safe: since row 5b-1167 a request that was sent and lost its
> answer comes back `answer_lost` for a read and `unknown_outcome` for a change - outcome unknown,
> never *"nothing ran"*. **It is not rare under a burst, and the rate this line gave was wrong:** it said *1 or 2 of 20*
> when twenty connections arrive in the same instant, measured on the Linux stand-in. On Windows, on
> 2026-10-18 ([row 5b-1095](fragment-issues/section-5b-rows-1076-1100.md)), twenty in one instant
> under one client lost **2 to 7 answers in every 20** - closed with no answer, or refused a pipe
> instance - and once one call hung for the full 60 s and the next rounds could not connect at all.
> That hang is not reproduced or explained; row 5b-1095 owns it. One candidate, read in the code and
> not run, is fixed: with every pipe instance in use for a minute the listener used to stop for good
> while the bridge still said it was running ([row 5b-1900](fragment-issues/row-5b-1900.md)); it now
> keeps trying. Whether that WAS the hang is still not established (NEEDS-CHECKING
> [Group OW](needs-checking/group-ow.md) OW1). Whether a request that came back with
> no answer ran at all cannot be seen from the client.

**[NOTE]** The addendum note makes the case for a lease stronger than safety alone:

> *"The list doesn't say which Revit another chat is already using. Nothing shows it. That's why you
> have to tell me 'don't go to Revit, another session is running' — the information exists in Revit,
> it is just never written down where I can see it."*

The standing rule *"don't go to Revit, another session is running"* is a **human being used as a
lock**. The user is manually carrying state the machine already has and simply never surfaces.

A lease removes that job from the user twice over — it prevents the collision, **and** it is the
thing that makes `(free)` / `(in use)` truthful in the picker (§2a). Without a lease there is no
honest availability column to show, and the user goes on being the lock.

Tracked as [Q-36](OPEN-QUESTIONS.md), answered: option B, built in Step 6 as
[`HeronLease`](../platform/Heron.Core/HeronLease.cs) ([D-22](DECISIONS.md)).

---

## 4. Document binding — **the most dangerous finding**

> One Revit can hold several projects open. Picking the Revit is only half of it — commands land on
> whichever project window is in front, and that changes when you click.

**[NOTE]** This is the sharpest hazard in the entire repository, and no specification document mentions
it.

The failure is completely silent and entirely plausible:

```text
1. User binds chat to Revit pid 24312.                    Tower-A.rvt is in front.
2. User says "move all ducts up 200 mm".
3. While Heron works, the user clicks over to Tower-B.rvt to check something.
4. Heron's next step resolves "the active document" -> Tower-B.rvt.
5. 247 ducts move in the wrong building.
```

Every step was individually correct. Nobody made a mistake. The model was still damaged.

### Rules adopted

1. **Session binding is not document binding.** They are two separate decisions and Heron must make both.
2. **For any operation that writes, the document is pinned by identity at the start** — and every
   subsequent step **verifies** it, rather than re-resolving "whatever is active now".
3. **Pin by `Document.PathName` plus a document GUID**, never by window title or by "active".
   Title is display text; it is not identity.
4. **If the pinned document is no longer open, stop.** Do not fall back to the active one. Same rule as
   a closed session — fail closed.
5. **If the pinned document is open but not active**, that is fine — the Revit API can address a
   non-active document directly. What is never acceptable is *silently following* the user's clicking.
6. **Reads may use the active document**, but the result must **state which document it read**.
   *"Found 126 ducts in Tower-A.rvt"* is safe; *"Found 126 ducts"* is not.

> **As built (2026-10-18):** a write is **aimed** at the pinned model rather than guarded against the
> one in front. `revit_change` sends the pinned model's path and title with every request; the add-in
> matches the **path alone** when there is one, and the title only for a model never saved, refusing a
> title two open models share (`ambiguous_document`) or a model no longer open (`no_such_document`)
> before anything runs — [D-74](DECISIONS.md), still *Proposed*, and `RevitFragment.Run`. So rule 3's
> *"never by window title"* is kept for a saved model and not for an unsaved one. The model's own id is
> `Document.CreationGUID`, readable on Revit 2024 and later, and a project's kept answers are filed under
> it ([D-113](DECISIONS.md), accepted 2026-12-03); the Project Information `UniqueId` is not identity, because a
> new project inherits it from its template. [`DocumentPin`](../mcp/server/heron_write.py) holds all
> three. **NEEDS REAL REVIT:** E16 to E18 in [Group E](needs-checking/group-e.md), which would show the
> aiming in front of a model, have not been run.
>
> **Seen since, 2026-10-18:** row ET5 of [Group ET](needs-checking/group-et.md) on Revit 2024.3 had the
> scratch model *Heron Guard B 2024* in front. It sent `CREATE_DUCT` through `revit_change` to *Heron
> Safety 2024* by name. The duct was kept in *Heron Safety 2024*, and B's element count was the same
> before and after. That is E16's shape on one release; E16 to E18 themselves are still not run. The
> switched-model refusal and `use this model` were seen on Revit 2024 on 2026-09-17
> ([Group B](needs-checking/group-b.md), row B14: PASS).

### Which model — as built (2026-10-18)

[`DocumentPin`](../mcp/server/heron_write.py) pins the first model a chat's answer names. After that,
what happens depends on the tool. The three doors are **aimed** at the pinned model (`_aim_at_pin` in
[`heron_mcp_server.py`](../mcp/server/heron_mcp_server.py), `RevitFragment.Run`). Every other `revit_`
tool reads the model in front and is **checked** against the pin (`pinned.check`).

```mermaid
flowchart TD
    M(["A call reaches<br/>the bound Revit"])
    P{"This chat has<br/>a pinned model?"}
    FIRST["Runs in the model in front<br/>its answer pins it"]
    W{"Which tool?"}
    OPEN{"Pinned model<br/>still open?"}
    NSD["Refused before it runs<br/>no_such_document"]
    FRONT{"Model in front is<br/>the pinned one?"}
    REF["Refused<br/>go back, or say use this model"]
    UTM["revit_use_this_model<br/>re-pins to the model in front"]
    RUN["Runs<br/>the answer names the model"]

    M --> P
    P -->|no| FIRST
    P -->|yes| W
    W -->|"revit_read · revit_show<br/>revit_change"| OPEN
    OPEN -->|"yes · aimed at it,<br/>in front or not · D-74"| RUN
    OPEN -->|no| NSD
    W -->|"the other revit_ tools"| FRONT
    FRONT -->|yes| RUN
    FRONT -->|no| REF
    REF -.->|you say so| UTM

    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef brain fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:1.5px,color:#F7F5F2
    class M,NSD,REF user
    class P,W,FRONT brain
    class OPEN addin
    class FIRST,RUN,UTM revit
```

<details>
<summary>Same thing as plain text</summary>

```text
A call reaches the bound Revit
  No model pinned yet -> runs in the model in front; its answer pins it
                         (DocumentPin: creationGuid, then path, then title)
  A model pinned:
    revit_read, revit_show, revit_change -> AIMED at the pinned model (D-74)
        still open, in front or not -> runs there; the answer names it
        no longer open             -> refused before it runs: no_such_document, naming what is open
        two open with its title, never saved -> refused: ambiguous_document
    every other revit_ tool -> reads the model in front, then checks it against the pin
        the same model -> the answer, naming the model
        another model  -> refused: "go back to X, or say 'use this model'"
                          revit_use_this_model re-pins to the model in front and drops anything
                          pending from the old one
```

</details>

**[NOTE]** Rule 6 costs one clause in a sentence and eliminates a whole class of confusion. It is the
same instinct as the Evidence System ([23 §6](23-heron-kernel.md)) — say what you acted on.

This becomes an addition to the [Constitution](../HERON_CONSTITUTION.md) and a candidate Golden Rule.

---

## 5. The stale read — **a hazard the specifications never named**

> The real danger is not the freeze, it is the stale read: the AI reads the model, you change something,
> and a later step acts on the old picture. That is why every step re-reads instead of trusting what it
> saw a minute ago.

**[NOTE]** This is an excellent piece of hard-won insight and it generalises further than the note
claims. The model can change between two steps for at least four reasons:

| Cause | Applies |
|---|---|
| The user edits between steps | Always — they share the machine |
| Another user syncs from central | Worksharing models |
| Heron's own earlier step changed it | Any multi-step operation |
| A linked model reloads | Coordination workflows |

**Rules adopted:**

1. **Never trust a read across an `ExternalEvent` boundary.** Each handler invocation re-reads.
   This is the general form of the existing rule *"never cache a `Document` or `Element` across
   handler invocations"* ([03 §7](03-heron-revit.md)) — it is not just object references that go stale,
   it is the whole picture.
2. **Store `UniqueId`, re-resolve every time.** Already the rule; the field notes explain *why* it
   matters beyond ID stability.
3. **A preview is a promise with a shelf life.** *"This will move 247 ducts"* is only true at the moment
   it was computed. Before executing, **re-count**. If the number changed, stop and re-present rather
   than proceeding. A preview the user accepted for 247 elements must not silently execute on 261.
4. **Read and write in the same handler invocation where possible.** The gap between reading and writing
   is exactly where the model changes. Closing that gap costs nothing and removes the race.

**[NOTE]** Point 3 is the important one, and it is where the stale read collides with
[Golden Rule 17](14-golden-rules.md). A preview that is not re-validated at execution time is worse than
no preview — it gives the user confidence in a number that is no longer true.

> **As built (2026-10-18):** rule 3 is code for the move, the one change that has a preview to approve
> (`revit_preview_move`, then `revit_apply_move`). In
> [`RevitWrite.cs`](../revit/Heron.Revit.Addin/RevitWrite.cs) the approval carries the preview's token.
> A preview older than `PreviewLifetime` is refused `preview_expired`. Before moving, the add-in looks
> for the previewed elements again: any gone or newly appeared is refused `model_moved_on`, *"The model
> changed since that preview ... Nothing was changed."* `revit_change` has no preview to expire. The
> modeller judges what they see in Revit's Keep or Discard box while *Ask to Keep* is on
> ([12 §3a](12-security-and-permissions.md)).

---

## 6. Turn-taking and the freeze

> Revit does one thing at a time, and the AI's script runs on the same thread that draws the screen.
> While it runs, Revit is genuinely frozen. No add-in can change that.

Observed in practice:

- Most jobs finish in **one or two seconds**, with a banner while they run.
- **Mid-command, the AI cannot interrupt** — a half-drawn wall or an open dialog makes it wait.
- **Genuine side-by-side work only exists across two Revits**, never inside one.

**[NOTE]** Three design consequences:

1. **Show the banner.** The working bridge already does. A frozen application with no explanation reads
   as a crash; the same freeze with a banner reads as progress. This is the cheapest trust feature in
   the platform.
2. **Chunk long operations and yield.** A 5,000-element operation done in one handler invocation freezes
   Revit for minutes. Broken into chunks that yield between them, the user keeps a responsive
   application — and each chunk re-reads, which also addresses §5.
3. **"Revit is busy" is a first-class state**, not an error. It is what happens when the user is
   mid-command, and it should be reported as *"waiting for you to finish"* rather than as a failure.
   [04 §6](04-heron-mcp.md).

> **As built (2026-10-18):** points 1 and 3 are built. Point 2 is not.
>
> | | As built | Where |
> |---|---|---|
> | The banner | shown over Revit while a job runs, on by default (`ui.activityBanner`) | [`HeronActivityBanner.cs`](../revit/Heron.Revit.Addin/HeronActivityBanner.cs), [`HeronConfig.cs`](../platform/Heron.Core/HeronConfig.cs) |
> | Revit busy | Revit did not take the request within `revit.busyTimeoutSeconds`: `revit_busy`, *"Finish what is open in Revit and ask again"*, nothing sent | [`RevitDispatcher.cs`](../revit/Heron.Revit.Addin/RevitDispatcher.cs) |
> | Still working | taken but not finished within `revit.operationTimeoutSeconds`: `still_running`, *"do not repeat the request"* | `RevitDispatcher.cs` |
> | A job that never ends | stopped by the run clock inside that wait and rolled back ([D-129](DECISIONS.md#d-129--a-fragment-that-never-ends-is-stopped-by-a-run-clock-it-carries-and-the-bridge-can-stop-heron-again)) | [21 §4](21-resilience-and-operations.md) |
> | Chunk and yield | **not built.** A job holds Revit's thread until it ends; nothing splits it | — |

---

## 6a. The freeze is out of scope — settled

> *"Making Revit not freeze **can't be done**. Revit runs one thing at a time by design — working around
> it needs a whole separate process, and my own code already records that decision as out of scope.
> Chasing it would be a lot of work for something that will still break."*
>
> *"**The second-Revit answer is the real one.**"*

**[NOTE]** Adopted as a scope decision, and worth recording explicitly so nobody re-opens it later.

The theoretical workaround — running Revit's work in a separate process, or driving several documents
concurrently — fights the Revit API's fundamental design. It is a large amount of work with a poor
success rate, and it would remain fragile across eight Revit versions ([D-05](DECISIONS.md)).

**Heron does not attempt it.** What it does instead, and what actually solves the user's problem:

| Instead of removing the freeze | Heron does this |
|---|---|
| Make Revit responsive during work | **Keep jobs short** — most finish in one or two seconds |
| Hide the freeze | **Show a banner.** A frozen app with no explanation reads as a crash; the same freeze with a banner reads as progress |
| Interrupt the user mid-command | **Wait.** *"Waiting for you to finish"* is a normal state, not an error |
| Fake concurrency inside one Revit | **Chunk and yield** so long jobs do not freeze it for minutes - *not built as of 2026-10-18: a job holds Revit's thread until it ends (§6)* |
| Pretend side-by-side work is possible | **Tell the user to open a second Revit.** Real parallel work exists across two Revits, never inside one |

That last row is the actual product answer, and it should be said plainly in the docs and in the UI
rather than left for users to discover.

---

## 6b. Cross-document work — the trade-off that decides the setup

**[NOTE]** A real BIM workflow the four specifications never mention: **comparing two models**, or
**borrowing from one model into another** — a family, a type, a set of elements from a tower model
needed in a school model.

This is ordinary Revit API work. `ElementTransformUtils.CopyElements` copies elements between two open
documents; family symbols can be copied or loaded across; comparison is reading both and diffing.

**But it has a hard constraint that interacts directly with everything above:**

> The Revit API can only reach documents open in the **same Revit process**. It cannot copy or compare
> across two separate Revit windows — different processes, no shared API surface.

That produces a trade-off the user must actually choose between:

| Setup | Parallel work | Cross-document work |
|---|---|---|
| **Two Revits** — one model each | ✅ Genuinely side-by-side (§6a) | ❌ **Impossible.** Separate processes |
| **One Revit** — both models open | ❌ One thread; they take turns (§3) | ✅ Copy, compare, borrow families |

**You cannot have both at once.** Heron should say so plainly when the user's request implies one or
the other:

- *"Work on this while the AI does that"* → **two Revits**
- *"Take that family from Tower A into School B"* → **one Revit, both models open**

### What this requires of Heron

1. **Cross-document operations are a distinct capability**, not a variant of a single-document one. They
   take a **source** document and a **destination** document, and both must be pinned
   ([Golden Rule 20](14-golden-rules.md)) — the pinning problem doubles rather than disappearing.
2. **The transaction belongs to the destination document.** The source is read-only throughout.
3. **Report what did not copy.** Elements needing hosts absent from the target (levels, grids, walls),
   view-specific elements (dimensions, tags), and system family types already present with a different
   definition all fail or transform. Silently dropping them is the worst outcome — the user believes
   the copy is complete.
4. **Duplicate type names need a policy**, decided before the operation and stated in the preview:
   use the destination's existing type, or bring the source's in renamed.
5. **Comparison is read-only and safe**, and is a strong early capability — it needs no transaction, no
   `MODIFY` permission, and answers a question BIM coordinators ask constantly.

**[NOTE]** Model comparison deserves attention as a product feature, not just a mechanism. *"What
changed between this model and last week's?"* and *"how does the subcontractor's model differ from
ours?"* are daily coordination questions currently answered by hand or by expensive tooling. It is
read-only, needs no code generation, and fits [PROPOSALS B2 and B8](PROPOSALS.md).

---

## 7. Practical capacity

> No technical limit, only memory. On a 64 GB machine, **three or four Revits at once is comfortable**;
> five works if the models are small.

**[NOTE]** Useful for the Resource Manager ([23 §10](23-heron-kernel.md)): the constraint is RAM, and the
right behaviour is to watch actual memory rather than enforce a count. It also reinforces the
recommendation to prefer *Revit closed* for heavy background work
([11 §7](11-orchestration-and-workflows.md)) — background indexing competing with four open Revits is
the worst case for both.

---

## 8. What Heron inherits from the working bridge

The earlier connector work is already the reference implementation ([D-06](DECISIONS.md)). This note shows the bridge
problem is not only solved but **debugged** — the multi-instance failure was found and fixed in the
field, which is a year of pain Heron does not have to repeat.

Carried forward:

- Per-PID named pipes ✅ *(already [D-02](DECISIONS.md))*
- Discovery via one `<pid>.json` per bridge — in Heron `%LOCALAPPDATA%\Heron\bridges\<pid>.json` (§2) ✅
  **new — closes a gap in D-02**
- Two pipe server instances per bridge — one serving, one listening — so a new connection is instant ✅
  *(more in Heron since 2026-10-13 — `PipeInstances` in [`BridgeServer.cs`](../revit/Heron.Bridge/BridgeServer.cs)
  — so a displaced pipe can finish writing an answer it owes, §3)*
- Explicit user connect per Revit; an unconnected Revit is invisible ✅
- One chat, one Revit; ask once; never guess; fail closed on disconnect ✅ *(and since
  [D-141](DECISIONS.md), one model, one chat at a time - §3)*
- Progress banner during execution ✅

Changed:

- **Session takeover → lease** *(§3, [Q-36](OPEN-QUESTIONS.md))* — refuse rather than chop a running job
- **Document pinning for writes** *(§4)* — the gap the field notes identify but the old bridge does not
  yet close
- **Preview re-validation before execution** *(§5)* — required by [Golden Rule 17](14-golden-rules.md)
- **No document name in the discovery file** *(§2)* — removes the stale-name trap at its source
- **The session list is built live at ask-time** *(§2a)* — static facts in the file, dynamic facts on
  demand. Fixes the whole class of staleness rather than one field
- **The picker shows version, project and availability — never a process number** *(§2a)*
- **`(free)` / `(in use)` shown in the picker** *(§2a, §3)* — stops the user having to act as the lock

> **As built (2026-10-18):** each item under *Changed* is in code — the lease in
> [`HeronLease.cs`](../platform/Heron.Core/HeronLease.cs), the pin in `DocumentPin`, the live list in
> `SessionBinding.sessions`, the availability column in `availability` — with two exceptions. The picker
> named no project and showed the process number until 2026-12-03, when it was put right ([D-225](DECISIONS.md), §2a). Preview re-validation covers the move, the
> one change with a preview (§5).

Explicitly **not** attempted:

- **Removing the Revit freeze** *(§6a)*. Settled as out of scope. Short jobs, a banner, chunk-and-yield,
  and a second Revit are the real answers
