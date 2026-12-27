# 12 — Security, Permissions & Audit

> Derived from [Master Specification](00-master-specification.md) §53–55.
> **[NOTE]** blocks are engineering commentary added during review.

---

## 1. Permission levels

```text
READ
ANALYZE
SUGGEST
EXECUTE
MODIFY
PUBLISH
ADMIN
```

Normal BIM operations can be automated. High-risk operations require confirmation.

**[NOTE]** Proposed concrete mapping:

| Level | Meaning | Confirmation | Examples |
|---|---|---|---|
| `READ` | Observe only | none | count elements, read parameters, list views |
| `ANALYZE` | Compute over what was read | none | clash summary, standards check, model statistics |
| `SUGGEST` | Propose a change without applying it | none | "these 12 ducts breach the standard, here is the fix" |
| `EXECUTE` | Non-destructive model action | none | change selection, open a view, zoom |
| `MODIFY` | Changes the model | **preview + confirm** | move elements, set parameters, place families |
| `PUBLISH` | Leaves the machine | **explicit, per action** | git push, PR, release, community submission, export to a shared location |
| `ADMIN` | Changes Heron itself | **explicit, per action** | install package, modify core config, activate an agent, run arbitrary code |

The important boundary is `EXECUTE | MODIFY`. Everything above it changes something the user cares about and cannot always undo.

**[NOTE]** Built 2026-10-17: `EXECUTE` runs with Changes off from a chat — `revit_show`, and Revit's
temporary isolate as fixed operations ([04 §8.9](04-heron-mcp.md)). A selection or a zoom inside a linked
model is the same: not touching the link, so no confirmation ([D-124](DECISIONS.md)). **First seen in
Revit on 2026-10-18** (Revit 2024.3). A selection and a zoom through `revit_show` were not refused for
Changes and left the element count and the Undo list as they were (ES1). A view opened with Changes off
(ES9). Revit's temporary isolate, with Changes off, **does** add an Undo entry (ES3). Sources:
[NEEDS-CHECKING Group ES](needs-checking/group-es.md). The linked-model rows were not run.

> **As built (2026-10-18):** the seven levels are `HeronRisk` in
> [`HeronPermissions.cs`](../platform/Heron.Core/HeronPermissions.cs) and the same seven in
> [`heron_tools.py`](../mcp/server/heron_tools.py); `python mcp/server/heron_tools.py` lists every MCP
> tool with its level, and no tool declares `SUGGEST`. The *Confirmation* column is met by switches the
> owner sets in Heron's Settings window (on Revit's ribbon until 2026-11-07, [D-150](decisions/D-150.md)), read inside the add-in and all off by default in
> [`HeronConfig.cs`](../platform/Heron.Core/HeronConfig.cs): **Changes** (`write.enabled`) for
> `MODIFY` and above ([D-19](DECISIONS.md)), and **Admin** (`admin.enabled`) and **Publish**
> (`publish.enabled`), each on top of Changes ([D-106](DECISIONS.md)). As built, `PUBLISH` is a Revit
> export, print, save, sync or worksharing-ownership change, and `ADMIN` is a project-wide setting -
> project, shared or global parameters, worksets, units, the project's location and coordinates - or a
> new project or family file — not the git, release and package actions the table names. Which
> fragments carry each: `grep -l '^risk: ADMIN' brain/fragments/*/fragment.yaml`, and the same for
> `PUBLISH`. With Changes on, a change
> asked for in a chat is kept at once as one undo entry unless **Ask to Keep** (`write.askBeforeKeeping`,
> off by default) is on, when Revit shows it and asks Keep or Discard ([D-126](DECISIONS.md),
> [D-138](DECISIONS.md)) — so `MODIFY`'s *preview + confirm* is the owner's switch, recorded as a break
> of [Golden Rule 17](14-golden-rules.md).

### 1a. The ladder and its switches — as built (2026-10-18)

This section adds pictures and tables beside the rule above. It does not change the rule. Read from
`HeronRisk` and `HeronPermissions.Allows` in
[`HeronPermissions.cs`](../platform/Heron.Core/HeronPermissions.cs), the defaults in
[`HeronConfig.cs`](../platform/Heron.Core/HeronConfig.cs), and `heron_tools.TOOLS`.

```mermaid
flowchart TD
    R["<b>READ</b><br/>count, list, read values<br/><i>no switch</i>"]
    A["<b>ANALYZE</b><br/>work out from what was read<br/><i>no switch</i>"]
    S["<b>SUGGEST</b><br/>propose, not apply<br/><i>no switch · no tool declares it</i>"]
    E["<b>EXECUTE</b><br/>selection, zoom, open a view<br/><i>no switch</i>"]
    M["<b>MODIFY</b><br/>a change to the model"]
    P["<b>PUBLISH</b><br/>export, print, save, sync"]
    AD["<b>ADMIN</b><br/>project-wide settings, worksets,<br/>a new project or family file"]

    R --> A --> S --> E
    E ==>|"the boundary · Changes on"| M
    M -->|"and Publish on"| P
    M -->|"and Admin on"| AD

    classDef brain fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#F5A524,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#FF5A4E,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    class R,A,S,E brain
    class M addin
    class P,AD revit
```

<details>
<summary>Same thing as plain text</summary>

```text
READ      count, list, read values           no switch
ANALYZE   work out from what was read        no switch
SUGGEST   propose, not apply                 no switch   (no tool declares it)
EXECUTE   selection, zoom, open a view       no switch   <- HeronPermissions.ReadOnlyCeiling
======================= the boundary =======================
MODIFY    a change to the model              Changes
PUBLISH   export, print, save, sync          Changes AND Publish
ADMIN     project-wide settings, worksets,   Changes AND Admin
          a new project or family file
```

</details>

**Each level, as built.** The *From a chat* column comes from `python mcp/server/heron_tools.py`, which
lists every tool with its level.

| Level | As built, it is | Switch it needs | From a chat, through |
|---|---|---|---|
| `READ` | count, list and read values; Heron's own library | none | `revit_read`, the fixed readers such as `revit_levels`, every `heron_` tool |
| `ANALYZE` | working out from what was read; a picture of a view | none | `revit_read`, `revit_view_image`, the loads and sprinkler tools |
| `SUGGEST` | proposing without applying | none | no tool declares it. A fragment declared `SUGGEST` is under `revit_show`'s ceiling and above `revit_read`'s |
| `EXECUTE` | the selection, the camera, the active view | none: `ReadOnlyCeiling` | `revit_show`, `revit_select_by_category`, `revit_isolate_temporary`, `revit_reset_temporary` |
| `MODIFY` | a change to the model | **Changes** | `revit_change`, `revit_apply_move`, the Companion page's Apply, and `revit_undo_last` - Revit's own Undo for Heron's last kept change ([D-157](decisions/D-157.md)). Its `check_only` sends nothing, is a `READ` operation in the add-in (`undo_own_check`), and needs no switch; the posting operation is `undo_own`, and only the chat that made a change may undo it ([Q-88](open-questions/tier-2.md)) - `undo_guarded` and `undo_check`, which a chat opened before that still sends, are `READ` refusals that post nothing |
| `PUBLISH` | an export, a print, a save, a sync with central, a change of worksharing ownership | **Changes and Publish** | `revit_change`, sent as `run_fragment_publish` |
| `ADMIN` | a project, shared or global parameter, a workset, the project's units, location or coordinates, a new project or family file | **Changes and Admin** | `revit_change`, sent as `run_fragment_admin` |

> **Since [D-166](decisions/D-166.md) (2026-11-16), Changes, Admin and Publish are not in `heron.config`.**
> `HeronPermissions` holds them in this Revit's memory, set only by pressing ON in Heron's Settings window,
> and all three are **off whenever Revit starts**; each Revit holds its own, and its `info` reply says which
> are on. **Heron keeps them as the modeller leaves them** ([D-253](decisions/D-253.md), Proposed, and
> [D-254](decisions/D-254.md), accepted): they and Ask to Delete come back when he presses Heron on the ribbon to connect, from one file sealed
> for his Windows user that only his own press in Settings writes - never at the start itself, never in a Revit where a chat has already had anything run, and
> never past the ceiling below. A line naming one in `heron.config` is ignored, like any key Heron does not declare, and no
> refusal names the file any more - only Settings. Ask to Keep is still in `heron.config`. Layer 1 of
> D-166, the heron-guard hook, refuses a write or command that would turn one on in the file. Layer 3 is
> an administrator's ceiling: `HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Heron`, DWORDs `AllowChanges`,
> `AllowAdmin` and `AllowPublish` - 0 holds that switch off on this PC, 1 or missing lets the modeller turn
> it on, no key is no ceiling, and a key Heron cannot read holds all three off. **Not yet run in Revit** -
> [Group OB](needs-checking/group-ob.md). IT sets it from Group Policy or Intune with the templates in
> [`platform/policy/`](../platform/policy/README.md) (built 2026-11-17, not run on a domain).

**The five switches.** Each is a row of Heron's Settings window - *Heron > AI Bridge > Settings* on
Revit's ribbon - with its state as the button; until 2026-11-07 the first four were each a button on the ribbon itself
([D-150](decisions/D-150.md)). The add-in reads them fresh on every call. Nothing in a request can set them ([Golden Rule 19](14-golden-rules.md)).

| Button | Held in | Default | What it does | Decision |
|---|---|---|---|---|
| **Changes** | this Revit's memory since D-166 - `write.enabled` in `heron.config` until then | off at every Revit start | lets `MODIFY` through, and must be on under Publish and Admin | [D-19](DECISIONS.md#d-19--writing-is-off-by-default-until-the-write-path-has-met-a-real-revit) |
| **Publish** | this Revit's memory since D-166 - `publish.enabled` until then | off at every Revit start | lets `PUBLISH` through, only while Changes is on | [D-106](DECISIONS.md#d-106--admin-and-publish-each-get-a-switch-of-their-own-and-only-the-owner-turns-them-on) |
| **Admin** | this Revit's memory since D-166 - `admin.enabled` until then | off at every Revit start | lets `ADMIN` through, only while Changes is on | D-106 |
| **Ask to Keep** | `write.askBeforeKeeping` in `heron.config` | off | lets nothing through. While on, Revit shows a change and asks Keep or Discard before keeping it | [D-126](DECISIONS.md#d-126--revit-asks-the-modeller-keep-or-discard-before-a-change-from-a-chat-is-kept), [D-138](DECISIONS.md#d-138--the-keep-or-discard-question-gets-a-switch-on-the-ribbon-and-its-box-can-keep-the-rest-of-one-job-without-asking) |
| **Ask to Delete** | this Revit's memory, and no file may hold it | **on** at every Revit start | lets nothing through. While on, Revit asks *Delete N elements?* before a kept change that deletes, and Keep or Discard before a `try-once` run is kept. Off, neither box is shown, and the chat's yes in words is the only one | [D-197](decisions/D-197.md), [D-142](decisions/D-142.md) |

**What has met Revit.** On 2026-10-18, on Revit 2024.3 and the scratch model *Heron Safety 2024*, the
owner turned Changes, Admin and Publish off on the ribbon. A `create-duct` then came back
`write_disabled` and a `save-document` came back `publish_disabled`. With Publish on, the same
`save-document` had saved the file. Sources: [NEEDS-CHECKING Group ES](needs-checking/group-es.md), the note under its table, and
[Group EX](needs-checking/group-ex.md) row EX1. Every combination of the three switches is run without
Revit by `tests/Heron.Kernel.TestHost` section 8, and section 9 runs every combination with the show
door. The *Ask to Keep* button has **not** run in Revit
([Group HG](needs-checking/group-hg.md)).

---

## 2. High-risk operations (§53)

Deleting files · deleting Revit elements · purge · replacing code · modifying GitHub repositories · pushing code · publishing releases · changing configuration · installing external packages.

**[NOTE]** Additions to that list, drawn from what actually goes wrong in Revit work:

| Operation | Why |
|---|---|
| **Sync With Central** | Pushes changes to every other user on the project. Never automatic. |
| **Delete / purge unused** | Frequently irreversible in practice, and removes things other users depend on. |
| **Bulk parameter write** | One wrong value across 5,000 elements is a very bad afternoon. |
| **Family reload / replace** | Affects every instance in the model. |
| **Workset changes** | Affects other users' visibility and ownership. |
| **Changing view templates** | Silently changes every view using the template — often noticed only at print. |
| **Anything that touches a linked model** | Not your model to modify. |

---

## 3. Where the gate is enforced — **confirmed by Part 4 §29**

> ```text
> AI -> Permission Layer -> Tool Validation -> MCP -> Revit
> ```
>
> *"The AI requests an operation; the platform decides whether that operation is allowed."*
> — [Part 4 §29](00d-additional-requirements.md)

**The permission gate must live in the Revit add-in, not in the AI layer.**

The AI layer is a persuadable component. Heron reads content it does not control: imported documents, family names, shared parameter descriptions, model text notes, community fragments. Any of those can carry text aimed at the model. Prompt injection through a family name is an unusual attack, but the consequence — a `MODIFY` or `ADMIN` call on a live project model — is severe enough to design against.

Therefore:

1. Risk level is declared in the **tool registry**, not decided per call.
2. The **add-in** enforces the gate. A high-risk tool returns `REQUIRES_CONFIRMATION` plus a description of the intended effect. It does not execute.
3. Confirmation comes from the **user**, through UI Heron controls, scoped to **that one call**.
4. The model cannot grant itself permission, cannot mark a call pre-approved, and cannot escalate its own level.
5. All of it is logged.

Stated as a rule: **no text Heron reads may ever raise Heron's own permission level.**

> **As built (2026-10-18):** points 1, 4 and 5 hold — risk is declared per tool in
> [`heron_tools.py`](../mcp/server/heron_tools.py) and per operation in
> [`HeronOperationRegistry.cs`](../platform/Heron.Core/HeronOperationRegistry.cs), the add-in decides in
> `HeronPermissions.Allows()`, and every request is a line in the audit trail (§5). Points 2 and 3 are
> met differently: **no code returns `REQUIRES_CONFIRMATION`**. A call above what the switches allow is
> refused, and the refusal names the switch (`HeronPermissions.RefusedBy`). The confirmation is the
> owner's switch - in Heron's Settings window since [D-150](decisions/D-150.md) - and, while Ask to Keep is on, Revit's Keep or Discard box for that one
> change ([D-126](DECISIONS.md), [D-138](DECISIONS.md)); nothing in a request can set either
> ([Golden Rule 19](14-golden-rules.md)).

### 3a. How a change asked for in a chat is decided — as built (2026-10-18)

This section adds a picture beside the rule above. It does not change the rule. The order is the
code's: the card is read on the chat's side before anything is sent - since [D-249](decisions/D-249.md) its status
gates nothing, and only a card whose file could not be read is refused - and the switches are checked
inside Revit. Checked
against `revit_change` in
[`heron_mcp_server.py`](../mcp/server/heron_mcp_server.py) (`risk_refusal`, `unproven_refusal`, `keep_mode`),
`cmd_try_once` in [`heron_bridge_client.py`](../mcp/client/heron_bridge_client.py), `Gate` in
[`RevitOperations.cs`](../revit/Heron.Revit.Addin/RevitOperations.cs), and `Run` in
[`RevitFragment.cs`](../revit/Heron.Revit.Addin/RevitFragment.cs).

```mermaid
flowchart TD
    A(["A change asked for in a chat<br/><i>revit_change</i>"])
    D(["A DRAFT's one run<br/><i>try-once</i> · command line · D-119"])
    P{"Card's file<br/>could be read? · D-249"}
    X1["Refused<br/>nothing sent to Revit"]
    C{"Changes on?<br/>write.enabled · D-19"}
    L{"PUBLISH or ADMIN:<br/>its own switch on? · D-106"}
    X2["Refused in Revit<br/>names the switch that is off"]
    T["Runs inside one named<br/>TransactionGroup"]
    K{"Ask to Keep on?<br/>D-126 · D-138"}
    B{"Keep or Discard?<br/>the box in Revit"}
    KEEP["Kept<br/>ONE undo entry: Heron: name"]
    RB["Rolled back<br/>the model as it was"]

    A --> P
    P -->|no| X1
    P -->|"yes · DRAFT or PROVEN alike"| C
    D --> C
    C -->|no| X2
    C -->|yes| L
    L -->|"no"| X2
    L -->|"yes, or a MODIFY"| T
    T -->|"a change from a chat"| K
    T -->|"a try-once run · always"| B
    K -->|"off · the default"| KEEP
    K -->|on| B
    B -->|"Keep"| KEEP
    B -->|"Discard · Esc · close"| RB

    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef brain fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:1.5px,color:#F7F5F2
    class A,D,X1,X2,RB user
    class P brain
    class C,L,T,K,B addin
    class KEEP revit
```

<details>
<summary>Same thing as plain text</summary>

```text
A change asked for in a chat (revit_change)
  1. Card's file could be read? (D-249)                                 - checked on the chat's side
       no  -> refused, nothing sent to Revit
       yes -> sent with "apply": "true", DRAFT or PROVEN alike: its status is a label
  2. Changes on? (write.enabled, D-19)                                   - checked inside Revit
       no  -> refused, naming the switch
  3. PUBLISH or ADMIN: its own switch on as well? (D-106)
       no  -> refused, naming the switch
  4. Runs inside one named TransactionGroup
  5. Ask to Keep on? (write.askBeforeKeeping, D-126, D-138)            - any status
       off (the default) -> kept at once
       on  -> the Keep or Discard box in Revit
  6. Keep               -> kept: ONE undo entry, "Heron: <name>"
     Discard, Esc, close -> rolled back, the model as it was

A DRAFT's one run (try-once, command line only, D-119)
  MODIFY and DRAFT only, once per version kept, on the model in front
  -> Changes on? -> runs inside one named TransactionGroup -> the box, always -> Keep or rolled back

Also, not drawn:
  - Before the switches, the gate refuses anything at MODIFY or above while Heron is stopped (21 §4).
  - With Ask to Keep on, the box's third link "Keep, and keep the rest of this job without asking"
    keeps this chat's next changes to the same model without the box, until ten minutes pass with
    none (HeronKeepGrant.IdleLimit). A publish is still asked.
  - A change Revit counted nothing in is kept without the box, and its answer says so.
  - With the owner's Ask to Delete switch off (D-197), a try-once run is kept without the box too.
  - A kept change by a tool not proven carries one reply line naming it (D-249).
  - A dry run (revit_change with dry_run, D-155) takes steps 2 to 4 and is then rolled back: never
    kept, so never asked at step 5 and never shown the delete box (D-249). It is refused before step 1 for
    a PUBLISH, ADMIN or EXECUTE fragment and for one that declares noTransactionOpen - a rollback
    does not return what was done outside a transaction. Not run in Revit (NEEDS-CHECKING Group NT).
  - After the box, the switches are read again; one turned off meanwhile rolls the change back
    (permission_withdrawn).
```

</details>

**Seen in Revit on 2026-10-18** (Revit 2024.3 and 2027.3, scratch models, with the box then on by
default): Keep kept one undo entry, and Discard, Esc and the close button each kept nothing
([NEEDS-CHECKING Group ET](needs-checking/group-et.md), rows ET2, ET3, ET5, ET11, ET13). A change Revit
counted nothing in was kept without the box (ET10). The *Ask to Keep* button and the job's grant have
**not** run in Revit ([Group HG](needs-checking/group-hg.md)). A `DRAFT`'s one run through `try-once`
was also seen the same day ([Group EM](needs-checking/group-em.md), EM1 to EM6 on 2024 and 2027). Keep
was kept, Discard and Esc were rolled back, an unsaved model or one not in front was refused before
anything ran, and a version already kept was refused by the command line. The unsaved-model refusal is
gone since [D-250](decisions/D-250.md) (2026-12-21); the other two stand.

---

## 4. **[NOTE]** Data confidentiality — the question that decides deployability

Every request potentially sends project content — element names, parameter values, family names, project identifiers, sometimes drawing content — to a model provider.

For BIM consultancy work, and especially for government or defence projects in Qatar and the wider region, this is frequently prohibited by contract.

Three positions, and the choice must be deliberate:

| Position | Meaning | Consequence |
|---|---|---|
| **Cloud only** | All reasoning via a hosted model API | Best quality. Unusable on restricted projects. |
| **Local only** | Local model, local embeddings, no egress | Deployable anywhere. Lower reasoning quality, real hardware cost. |
| **Hybrid, per project** | Project metadata sets the policy | Best fit for reality. Requires the policy to be enforced in code. |

~~**Recommendation: hybrid, enforced structurally.**~~ **DECIDED 2026-08-28 — and the answer does not sit in any row of the table above.** See [D-26](DECISIONS.md).

The table asks *which content may leave*. The rule Ajmal actually set draws the line at **the file, not the information**: a `.rvt`, an `.rfa`, a family or project template is **never** uploaded — partly confidentiality, and partly that it is hundreds of megabytes and no useful answer needs it. Project names, element data, sizes, room names, engineering reasoning and code are the work, and they travel like any other conversation with an assistant.

**Two things from the strict reading survive on their own merits**, and both are worth keeping: embeddings stay **local**, now on the re-indexing argument rather than the confidentiality one ([D-24](DECISIONS.md)); and a tool **answers a question, never returns the model**, which is as much about a useful answer as a private one.

**Unchanged and permanent:** Heron's own replies *are* the conversation, so they reach the host by its design — the paragraph opening this section stands and always will. [Q-40](OPEN-QUESTIONS.md) asked whether identifiers should be redacted before Heron says them; the answer is **no**, for exactly the reason above.

Also needed regardless of position:

- A plain statement of **what is sent, to whom, and when**, that a user can show their client.
- **Redaction** of identifiers before anything leaves.
- **Zero-retention** confirmation from the provider where the deployment requires it.
- An honest answer to *"does using Heron breach our NDA?"* — the person deploying it will be asked.

Tracked as [Q-12](OPEN-QUESTIONS.md), answered on 2026-08-28 as [D-26](DECISIONS.md). The plain
statement the first bullet asks for is [DISCLAIMER — What Heron sends where](../DISCLAIMER.md); the
second bullet's redaction is not built, because [Q-40](OPEN-QUESTIONS.md)'s answer was no. **Asked again 2026-11-17 for folder paths
alone, and answered the same way:** [D-180](decisions/D-180.md), not accepted - a path is a location, not the
model, so it travels as before.

---

## 5. Audit log (§55)

Recorded for every important action: user request · selected agents · selected fragment · execution · result · errors · changes · approvals · version · timestamp.

**[NOTE]** Additions:

| Field | Why |
|---|---|
| **Document identity** | Which model, which project, which Revit version |
| **Permission decision** | What was gated, what was confirmed, by whom |
| **Element identities touched** | `UniqueId` list — the only way to answer "what did Heron change?" later |
| **Transaction group name** | Ties the log entry to the Revit undo stack |
| **Model call count and cost** | Makes spend visible instead of surprising |
| **Duration per stage** | Feeds performance work and the Capability Gap Agent |

Storage: append-only, structured (JSONL), rotated, and **local**. The audit log contains project information and must obey the same egress rules as everything else.

The audit log is what makes the "invisible background work" of §2.2 acceptable rather than alarming. Invisible on screen, fully recorded on disk. This is now [Golden Rule 14](14-golden-rules.md).

> **As built (2026-10-18):** [`HeronAudit.cs`](../platform/Heron.Core/HeronAudit.cs) writes one JSON
> line per request, keyed by Workflow ID, under the data folder, and **never prunes it** — not rotated,
> on purpose, because the trail must outlive an update and a reinstall. What is pruned is derived: the
> verbose add-in log (`log.retainDays`) and each write's full detail in
> [`HeronRuns.cs`](../platform/Heron.Core/HeronRuns.cs) (`runs.retainDays`). The brain writes its own
> audit file ([D-62](DECISIONS.md)), since [D-135](DECISIONS.md) under `%USERPROFILE%\.heron\audit`
> rather than beside the add-in's in `%APPDATA%\Heron\audit`, and one reader, `heron_gaps.read`, reads
> both.

---

## 5a. Secret management (Part 4 §30)

> API keys, GitHub tokens and credentials must **never** be stored inside fragments, skills, prompts,
> source code or logs.

**[NOTE]** This becomes urgent rather than theoretical once the repository is public
([D-07](DECISIONS.md)). Anything committed to a public repository is compromised permanently — history
persists, forks propagate.

Requirements:

1. **A credential store** outside the workspace, in the **data** class ([06 §2](06-heron-platform.md)) —
   Windows Credential Manager or DPAPI-protected local storage. Never a file in the repo tree.
2. **Redaction on the way out.** The audit log, error messages, evidence records and anything shown to a
   model pass through a redactor. A token that reaches a log has already leaked.
3. **Secrets are never a fragment input.** A fragment that needs credentials receives a *handle*, and the
   Kernel resolves it at call time.
4. **Pre-commit scanning**, as a second layer — see [17 §2](17-open-source-and-distribution.md).

This is Article 17 of the [Constitution](../HERON_CONSTITUTION.md).

> **As built (2026-10-18):** items 2 and 3 are [`brain/heron_secrets.py`](../brain/heron_secrets.py) — a
> handle that never prints its value, and one redactor that the brain's commit, release, repository,
> import, sandbox and memory paths called - most of those agents were retired on 2026-11-24 ([D-198](decisions/D-198.md),
> [D-199](decisions/D-199.md)), and what uses its shapes today is `heron_security.py`, `tools/check-secrets.py` and
> `tools/open-issue.py`. Item 1's store reaches that module as an injected backend, and
> **no Credential Manager or DPAPI backend exists in the code**; the add-in's audit line does not pass
> through the redactor. Item 4 was **not built** when this note was written: no pre-commit hook or tool
> in this repository scanned for secrets. Searched 2026-10-18 (`grep -rln "CredentialManager\|ProtectedData\|DPAPI"`, the hooks in
> `.claude/settings.json`, and `tools/`).
>
> **Item 4, the same day ([D-143](DECISIONS.md)):** [`tools/check-secrets.py`](../tools/check-secrets.py)
> is a gate CI runs on every pull request. It reads the redactor's own shapes and the Secrets block of
> [`.gitignore`](../.gitignore), so the two layers cannot disagree about what a credential looks like. It
> runs in CI rather than as a pre-commit hook, so it stops a merge, not a local commit, and it does not
> read git history.

---

## 6. **[NOTE]** Safety rules specific to an AI that edits live models

Proposed additions to the Golden Rules, in [14](14-golden-rules.md):

> **16.** Every model-modifying operation runs in exactly one named `TransactionGroup`. One user action, one undo.

> **17.** No autonomous write to a live project model without either a preview the user accepted, or a proven PRODUCTION fragment. Heron never triggers Sync With Central on its own initiative.

> **18.** Generated code never executes against a live model on its first run. Sandbox, or detached copy, first.

> **19.** No text Heron reads may raise Heron's own permission level.

These four are what separate a tool a BIM manager will approve for use on live projects from one they will ban after the first incident.

> **As built (2026-10-18):** all four were accepted on 2026-08-28 and are official — [14](14-golden-rules.md)
> holds their current wording, and records rule 17 as broken on the record by the owner's Ask to Keep
> switch ([D-99](DECISIONS.md), then [D-126](DECISIONS.md) and [D-138](DECISIONS.md)) and rule 18 by a
> `DRAFT` fragment's one run behind Keep or Discard ([D-119](DECISIONS.md)).

The fifth originally proposed here — *"Heron never syncs, publishes or shares on its own initiative"* — is now **official Golden Rule 12** ([Baseline §78](00c-master-handover-baseline.md)). Its Revit-specific half, Sync With Central, moved into rule 17 above.
