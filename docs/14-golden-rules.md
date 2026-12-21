# 14 — Golden Rules

> The constitution of Heron AI.
>
> **Rules 1–15 are official**, from [Master Handover Baseline §78](00c-master-handover-baseline.md).
> They supersede the ten rules in [Part 1 §72](00-master-specification.md) — the baseline document
> expanded and renumbered them.
>
> **Rules 16–21 were accepted on 2026-08-28** by the owner, closing
> [Q-19](OPEN-QUESTIONS.md). They are now official and binding, on the same footing as 1–15.
>
> They were accepted *while Step 6 remained unproven*, and deliberately so: 16, 17, 20 and 21 are what
> Step 6 was built to obey, and a rule that only becomes binding once the code passes is not a rule the
> code was ever held to. Accepting them first is what makes the checking that follows a test of the
> code, rather than a negotiation about the standard.
> Rules 16–19 come from engineering review; **rules 20 and 21 come from the field** —
> failure modes observed in a working bridge ([field notes](00e-field-notes-proven-bridge.md)).
>
> Anything in this repository that contradicts a golden rule is a defect in the design, not a feature.

---

## At a glance — the 21 rules, and where the code holds each (2026-10-18)

A reading aid, not the rules: **the numbered text below governs**, and a one-line summary never
replaces it. *Held in code* names the place that refuses, or does what the rule asks, read in the
code on 2026-10-18. *Policy only* means no such place was found that day. A rule with no code behind it
binds all the same. Code that holds a rule is not proof that it works in Revit: that is
[NEEDS-CHECKING](NEEDS-CHECKING.md)'s.

| # | The rule, in one line | Held in code |
|---|---|---|
| 1 | The modeller thinks in BIM; Heron carries the technical part | Policy only. The server's instructions ask the chat to answer in Revit words ([`host.chat.yaml`](../brain/instructions/host.chat.yaml)), which is advice to a model, not a check |
| 2 | One agent, one primary job | Policy only |
| 3 | Reuse what is proven before making anything new | In part: a new fragment is refused `REUSE_EXISTS` when one already does the job (`author` in [`heron_generate.py`](../brain/heron_generate.py), run by the [`heron-fragment-author`](../.claude/agents/heron-fragment-author.md) subagent) |
| 4 | Never break a working Revit release | In part: CI compiles the add-in and every fragment for every release they claim (`tools/check-compile.py`, `tools/check-fragments-compile.py`). A compile is not a run: [Group EQ](needs-checking/group-eq.md) |
| 5 | Personal, company and project knowledge stay apart | One SQLite file per scope, and a store may not attach another (`_no_second_file` in [`heron_scope.py`](../brain/heron_scope.py)) |
| 6 | Experimental stays apart from production | **Broken on the record** ([D-249](decisions/D-249.md), after [D-246](decisions/D-246.md), which superseded [D-117](DECISIONS.md#d-117--a-change-is-kept-only-from-a-fragment-whose-proof-still-stands)): a fragment's status is a label and gates nothing - `revit_change` keeps a DRAFT's change exactly as a PROVEN one's (`keep_mode` in [`heron_bridge_client.py`](../mcp/client/heron_bridge_client.py)), and the reply names a kept change by a tool not proven. `try-once` stays apart, behind its own box |
| 7 | One agent creates, another validates | The proving tool never writes `heron-status`, leaves a draft's `by:` empty, and `accept` needs a person's name ([`heron_validate.py`](../brain/heron_validate.py)) |
| 8 | Background work never gets in the user's way | In part: Heron's banner in Revit never takes a click or the focus ([`HeronActivityBanner.cs`](../revit/Heron.Revit.Addin/HeronActivityBanner.cs)). The scheduler that would hold background work back was retired on 2026-11-24, as nothing called it (`heron_scheduler.py`, [D-198](decisions/D-198.md)) |
| 9 | High-risk actions need controlled approval | The add-in's gate: an undeclared operation is refused, then the emergency stop, then the risk the registry declares against the Changes, Admin and Publish switches (`Gate` in [`RevitOperations.cs`](../revit/Heron.Revit.Addin/RevitOperations.cs), [`HeronPermissions.cs`](../platform/Heron.Core/HeronPermissions.cs)) |
| 10 | Every important object has identity, version and lifecycle | CI's `tools/check-metadata.py` - the five-field header on every source file; a fragment card's `id`, `version` and `heron-status` are required (`REQUIRED` in [`heron_fragment.py`](../brain/heron_fragment.py)) |
| 11 | The index is never the source of truth | The stores are built from the files: an empty or stale one is rebuilt when the server starts ([`heron_brain.py`](../mcp/server/heron_brain.py)), and `python brain/heron_scope.py --rebuild` does it on purpose |
| 12 | Nothing private is published without a person's review | In part: a Revit export is PUBLISH and runs only while the owner's Publish switch is on ([D-107](DECISIONS.md#d-107--the-ifc-and-dwg-exports-are-publish-so-the-publish-switch-guards-every-export)), and while a job runs the run guard cancels a save, sync, export or print it did not ask for ([`HeronRunGuard.cs`](../revit/Heron.Revit.Addin/HeronRunGuard.cs)). Git push, pull requests and releases: policy only |
| 13 | Heron may propose changes to its core, never apply them | By how it is worked: a change to Heron is a pull request a person merges ([CONTRIBUTING.md](../CONTRIBUTING.md)). The Agent Creator that could only ever assign `PROPOSED` was retired on 2026-11-24, as nothing called it (`heron_creator.py`, [D-198](decisions/D-198.md)) |
| 14 | Every important autonomous operation is auditable | One append-only line per request, keyed by Workflow ID, kept under DATA and never pruned ([`HeronAudit.cs`](../platform/Heron.Core/HeronAudit.cs), written by the dispatcher); the brain keeps its own ([`heron_audit.py`](../brain/heron_audit.py)) |
| 15 | A part can be replaced without redesigning the whole | The three doors take a capability, never a fragment id (`revit_read`, `revit_show`, `revit_change` in [`heron_mcp_server.py`](../mcp/server/heron_mcp_server.py)) |
| 16 | One user action, one undo, per document | A change runs in one `TransactionGroup` named `Heron: <name>` ([`RevitFragment.cs`](../revit/Heron.Revit.Addin/RevitFragment.cs), [`RevitWrite.cs`](../revit/Heron.Revit.Addin/RevitWrite.cs)) |
| 17 | No unattended write without a preview or a proven fragment | `revit_change` keeps a DRAFT's change as a PROVEN one's ([D-249](decisions/D-249.md), rule 6's row). Revit's Keep or Discard box ([`HeronKeepQuestion.cs`](../revit/Heron.Revit.Addin/HeronKeepQuestion.cs)) is shown while Ask to Keep is on, and that switch is **off by default - the break recorded under rule 17** ([D-138](DECISIONS.md#d-138--the-keep-or-discard-question-gets-a-switch-on-the-ribbon-and-its-box-can-keep-the-rest-of-one-job-without-asking)). The run guard cancels a sync a job did not ask for |
| 18 | Generated code never touches a live model first | **Broken on the record** ([D-119](DECISIONS.md#d-119--a-draft-fragment-may-run-once-on-the-model-in-front-behind-a-keep-or-discard-prompt-in-revit-and-article-11-says-so), widened by [D-246](decisions/D-246.md) and [D-249](decisions/D-249.md)): a DRAFT's change from a chat is kept as a PROVEN one's; a new or fixed one runs dry on the modeller's model first (told to every chat, not enforced in code). A `try-once` run is still refused unless its model is in front - saved or not, since [D-250](decisions/D-250.md) - and Revit asks Keep or Discard (`AskRefusal` in [`RevitFragment.cs`](../revit/Heron.Revit.Addin/RevitFragment.cs)) |
| 19 | No text Heron reads may raise its permission | An operation's risk is declared in code and looked up by name, never read from a request (`HeronOperationRegistry` in [`HeronOperationRegistry.cs`](../platform/Heron.Core/HeronOperationRegistry.cs), asked by `Gate` in [`RevitOperations.cs`](../revit/Heron.Revit.Addin/RevitOperations.cs)); configuration has a `Load` and a `Save` and no `ApplyFromRequest` ([`HeronConfig.cs`](../platform/Heron.Core/HeronConfig.cs)) |
| 20 | Bind the document, not just the session | Before a fragment runs, the add-in refuses a model other than the one the chat has been working on ([`RevitFragment.cs`](../revit/Heron.Revit.Addin/RevitFragment.cs)); the move pins its document by identity ([`RevitWrite.cs`](../revit/Heron.Revit.Addin/RevitWrite.cs)); `tests/test_document_pin.py` |
| 21 | Re-read before acting; a preview expires | The move's preview expires (`preview_expired`), and its apply takes the element ids again just before writing and refuses if they changed (`model_moved_on` in [`RevitWrite.cs`](../revit/Heron.Revit.Addin/RevitWrite.cs)) |

---

## Official rules (1–15)

### 1. User focuses on BIM. Heron handles technical complexity.
The user is a BIM professional, not a programmer. If a feature requires them to think like a programmer, the feature is wrong.

### 2. One agent should have one primary responsibility.
`RevitEverythingAgent` is a defect. `Revit Selection Agent` is correct. Small responsibilities make the system testable, debuggable, replaceable and scalable.

### 3. Reuse proven knowledge before creating new knowledge.
Generation is the last resort, not the first move. Search first, always. This is also the platform's main cost control — see [19 §5](19-context-and-cost.md).

### 4. Never break a working Revit version unnecessarily.
A new API capability does not justify replacing code that works. Keep, extend, adapt, or version-branch — in that order of preference. Enforced by regression testing across every declared supported version ([13 §4](13-testing-and-quality.md)).

### 5. Knowledge from one scope must remain separate from another — personal, company, and project.
Enforced physically, not by convention — one store per scope. In consultancy work this is a contractual requirement, not a preference ([10 §2](10-memory-and-knowledge.md)).

**Project scope named explicitly, 2026-08-28** ([D-26](DECISIONS.md)), on Ajmal's instruction that *"project-based knowledge must be kept segregated and separated"*. This is a clarification, not a new rule: *one store per scope* always covered it, [22 §9](22-users-modes-and-extensibility.md) already stated that Project B does not inherit Project A's decisions, and [D-23](DECISIONS.md) makes each scope literally its own file. The wording named two of the three scopes and now names all three, because a rule should say what it does.

### 6. Experimental knowledge must remain separate from production knowledge.
Working once is not proof. The lifecycle exists to be walked. Nothing reaches `PRODUCTION` without passing its gates ([09 §5](09-skills-and-fragments.md)).

### 7. One agent creates; another agent validates.
No agent approves itself. Structurally enforced by the Agent HR pipeline — the builder is not the tester, the tester is not the deployer ([18 §6](18-agent-operating-system.md)).

### 8. Background work must not interfere with user work.
User tasks are always P0. Background work yields rather than merely ranking below ([21 §12](21-resilience-and-operations.md)). It should also stay invisible unless the user's attention is genuinely required.

### 9. High-risk actions require controlled approval.
Gated in code, at the boundary, not by instruction to a model. Agents receive only the permissions they require ([12](12-security-and-permissions.md)).

### 10. Every important object must have identity, version and lifecycle.
Agents, capabilities, fragments, skills, packages, knowledge. **Identity is an ID, never a filename** ([09 §4](09-skills-and-fragments.md)).

### 11. Vector DB is an index, not the canonical source of truth.
Canonical knowledge lives in controlled, human-readable, git-diffable storage. If the index is destroyed, Heron rebuilds it — so deleting it is always a safe recovery action ([21 §7](21-resilience-and-operations.md)).

### 12. No automatic external publishing of private knowledge.
Community submission, git push, pull requests, releases and exports all require explicit human review of the actual content being sent. Consent is never remembered ([10 §4](10-memory-and-knowledge.md)).

### 13. No uncontrolled self-modification of production architecture.
Heron may propose changes to its own core. It may not apply them. New agents reach `PROPOSED` on their own and go no further without a human ([06 §4](06-heron-platform.md), [18 §4](18-agent-operating-system.md)).

### 14. Every important autonomous operation must be auditable.
Append-only, structured, local, keyed by Workflow ID. This is what makes invisible background work acceptable rather than alarming ([12 §5](12-security-and-permissions.md), [21 §13](21-resilience-and-operations.md)).

### 15. The platform must be modular enough that individual agents, skills and fragments can be replaced without redesigning the entire system.
This is what the Capability Registry buys — callers depend on capabilities, never on agent names, so any provider can be swapped, split or retired without touching a workflow ([18 §2](18-agent-operating-system.md)).

---

## Additional official rules (16–21, accepted 2026-08-28)

Rules **16–19** come from reviewing all four specification documents against the reality of an AI that writes and executes code against **live client project models**. None of the four addresses them.

Rules **20–21** come from the field — failure modes actually observed in a working bridge ([field notes](00e-field-notes-proven-bridge.md)). They are not speculation; they happened.

### 16. One user action, one undo — per document.
Every model-modifying operation runs inside exactly one named `TransactionGroup`, assimilated on success and rolled back completely on failure. "Move ducts 200 mm up" appears in Revit's undo stack as a single entry, whatever happened internally.

**The limit is Revit's, not a choice.** `Transaction` and `TransactionGroup` each take exactly one `Document`. Read by reflection out of the **shipped** assemblies for **Revit 2020 and 2024** — both releases, every constructor, all four of them:

```text
TransactionGroup  ctor(Document, String)   ctor(Document)
Transaction       ctor(Document, String)   ctor(Document)
```

**Neither release offers an overload that spans two documents.** On 2027 the types are present but the constructor list was not read — its assembly is .NET 10 and could not be reflection-loaded here; what *is* proven there is that `new TransactionGroup(doc, name)` in [`RevitWrite.cs`](../revit/Heron.Revit.Addin/RevitWrite.cs) compiles on **all eight** releases 2020-2027 (`tools/check-compile.py`). So the single-`Document` constructor exists everywhere Heron runs; the exhaustive *absence* of a two-document overload is measured on 2020 and 2024 only. **That distinction is kept rather than rounded up**, because "no such overload exists" and "I did not find one" are different sentences and this file is where the difference matters. Each document keeps its own undo stack, so **a job touching two models cannot be one Ctrl+Z, and no design makes it one.**

**So a cross-model job says so before it starts** — *"this touches two models; undoing in Podium will not undo Tower A"* — and it says it **first**. Warning afterwards is the exact failure this rule exists to prevent: the user reaches for Ctrl+Z believing one press is enough, and half the work stays. See [D-47](DECISIONS.md).

*Why:* the user must always be able to reverse Heron with one keystroke, and must never be surprised about how far that keystroke reaches. Without the first, trust never forms; without the second, it forms and then breaks.

*Status of the second half:* **nothing in Heron writes to two documents today**, so the per-document limit currently costs nothing. It is written here now because the decision to allow cross-project jobs is taken ([D-47](DECISIONS.md)) and a rule that promises what Revit cannot deliver is worse than no rule.

### 17. No autonomous write to a live model without a preview or a proven fragment.
A `MODIFY` operation may run unattended only when it uses a `PRODUCTION` fragment. Anything less proven requires the user to see and accept a preview first.

**Includes: Heron never triggers Sync With Central on its own initiative.** That action affects every other user on the project and cannot be retracted.

*Why:* this is the rule that lets a BIM manager approve Heron for live project use.

**Broken once, on the record — [D-99](DECISIONS.md#d-99--a-change-asked-for-in-a-chat-is-kept-at-once-with-no-preview-and-article-9-says-so) — and mended by [D-126](DECISIONS.md#d-126--revit-asks-the-modeller-keep-or-discard-before-a-change-from-a-chat-is-kept).**
From 2026-09-23 a change the user asked for in a chat, through `revit_change`, was kept at once with no preview while the owner had Changes switched on. The owner chose it with the preview offered and recommended. **D-126 (accepted by the owner 2026-10-17) puts the preview back where the modeller already is:** the change runs inside one named `TransactionGroup`, Revit selects and isolates what it touched, and a dialog asks Keep or Discard — nothing is kept until they choose Keep. The rule is still broken in one place, on the record: the owner's switch for that question (`write.askBeforeKeeping`, *Ask to Keep* - on the ribbon since [D-138](DECISIONS.md#d-138--the-keep-or-discard-question-gets-a-switch-on-the-ribbon-and-its-box-can-keep-the-rest-of-one-job-without-asking), in Heron's Settings window since [D-150](decisions/D-150.md)) is **off by default** since D-138 — the owner, 2026-10-18: *"make the box off by default"* — and while it is off the change is kept at once as D-99 kept it. **And, with the question on, the modeller can answer it once for a job** (D-138, accepted by the owner 2026-10-18): the box's third link keeps that change and lets the same chat's next changes to the same model be kept without asking until ten minutes pass with none — given only by that click in Revit, never a publish, and each change still its own undo entry; since [D-249](decisions/D-249.md) a DRAFT's change comes under it as a PROVEN one's. [Article 9](../HERON_CONSTITUTION.md) says the same. Nothing else is excused by it.

> **As built (2026-12-20, [D-249](decisions/D-249.md), after [D-246](decisions/D-246.md)):** a fragment's status gates
> nothing - `revit_change` keeps a DRAFT's change exactly as a PROVEN one's (`keep_mode`), so with Ask to
> Keep off it is kept unseen as one undo entry, and the reply names it as not proven. The note below is
> how it stood from 2026-10-18 under D-117, kept as history.
>
> **As built (2026-10-18):** what the switch lets through is narrower than *"anything less proven"*.
> `revit_change` keeps a change only from a fragment whose own files say `PROVEN` or `PRODUCTION` and
> whose proof still describes its code; a `DRAFT` is refused there before anything is sent, and its change
> is kept only through its one run under rule 18's exception, which is always asked — evidence:
> [D-117](DECISIONS.md#d-117--a-change-is-kept-only-from-a-fragment-whose-proof-still-stands),
> `unproven_refusal` in [`heron_bridge_client.py`](../mcp/client/heron_bridge_client.py). A `PROVEN`
> fragment that is not yet `PRODUCTION` is still kept unseen while Ask to Keep is off, which is the break
> recorded above.

### 18. Generated code never touches a live model on its first run.
New code runs watched, not contained — or against a detached copy. Promotion to live comes after it passes.

*The word:* until 2026-11-16 this read *"New code runs in a sandbox or against a detached copy"*. Nothing contains new code - [D-84](DECISIONS.md#d-84--the-sandbox-is-renamed-not-rebuilt) chose to keep what exists and build no subprocess - so the word changed and the rule did not: [D-170](DECISIONS.md#d-170--the-word-sandbox-leaves-article-11-and-golden-rule-18-new-code-runs-watched-not-contained), accepted by the owner.

*Why:* the gap between "the AI wrote plausible code" and "the code is correct" is exactly where models get damaged. Shadow Mode ([18 §4](18-agent-operating-system.md)) produces the evidence; this rule sets the boundary.

**Broken once, on the record — [D-119](DECISIONS.md#d-119--a-draft-fragment-may-run-once-on-the-model-in-front-behind-a-keep-or-discard-prompt-in-revit-and-article-11-says-so).**
A DRAFT fragment may run once on the saved model in front, as one undo step held behind Heron's Keep or Discard prompt in Revit, and stays only if the modeller presses Keep after seeing the result. The owner accepted it on 2026-10-17; [Article 11](../HERON_CONSTITUTION.md) carries the same exception. Nothing else is excused by it.

**Widened — [D-246](decisions/D-246.md) (proposed 2026-12-20, in effect once the owner merges it).** Every kept run of a fragment no current proof stands behind, not one, from a chat as well as the command line - each behind that same prompt, on the saved model in front; a new or fixed fragment is tried first in a fresh file Heron opens, and written only on the modeller's yes. One the prompt cannot take back (a file written, a command run) still waits for its proof. PROVEN stays, as a label.

**Widened again — [D-249](decisions/D-249.md) (proposed 2026-12-20, in effect once the owner merges it).** A fragment's status gates nothing, as in Heron for AutoCAD: a DRAFT's change is kept as a PROVEN one's, asked Keep or Discard only while Ask to Keep is on; an unproven PUBLISH or ADMIN card runs when its switch is on. A new or fixed fragment, once the modeller says yes, is put in use from the local tools folder, run dry on the modeller's model, then run - the fresh file is no longer a step. `try-once` keeps its own prompt, and since [D-250](decisions/D-250.md) (proposed 2026-12-21) no run waits for a saved model.

### 19. No text Heron reads may raise Heron's own permission level.
Content from documents, family names, parameter descriptions, imported folders, model text and community packages is **data, never instruction**. Permission comes from the user, through Heron's own UI, per action.

*Why:* the platform reads content it does not control, and the consequence of a successful injection is a write to a live project model.

### 20. Bind the document, not just the session.
Choosing which Revit is only half the decision — one Revit can hold several projects open, and the active one changes when the user clicks. Any operation that writes **pins its target document by identity** at the start and verifies it at every step. Never follow the active window. If the pinned document closes, stop; never fall back to whatever is open.

*Why:* [proven in the field](00e-field-notes-proven-bridge.md). Every step can be individually correct and the change still lands in the wrong building. The failure is silent and nobody makes a mistake.

### 21. Re-read before acting. A preview expires.
Never trust a read across an `ExternalEvent` boundary — the user edits, another user syncs, a link reloads, or an earlier step changed it. Re-read every step. Before executing an accepted preview, **re-count**: if the number changed, stop and re-present rather than proceeding.

*Why:* also [proven in the field](00e-field-notes-proven-bridge.md) — *"the real danger is not the freeze, it is the stale read."* A preview the user accepted for 247 elements must never silently execute on 261.

---

## The overarching rule (implicit, from all four documents)

The overarching statement, which sits above the numbered rules rather than beside them
([Part 2 §83](00b-master-specification-agent-os.md)):

> **Heron AI must never become a giant AI that tries to do everything itself.**

```text
ONE USER REQUEST -> ONE ORCHESTRATED WORKFLOW -> ONLY REQUIRED AGENTS
-> ONLY REQUIRED KNOWLEDGE -> ONLY REQUIRED TOOLS -> VALIDATED RESULT
```

This is Rule 2 applied to the *whole workflow* rather than to a single component, and Rules 3, 8 and 15 are all consequences of it. Three independent lines of reasoning arrive here — the architectural argument ([02 §6](02-architecture-overview.md)), the cost argument ([Part 2 §59](00b-master-specification-agent-os.md)), and the modularity argument (§83 itself). When three routes reach the same conclusion, it is load-bearing.

---

## Renumbering note

The baseline document ([Part 3 §78](00c-master-handover-baseline.md)) changed the rule set. Recorded here so old references can be understood:

| Part 1 §72 | Baseline §78 | Change |
|---|---|---|
| 1, 2, 5, 6, 7, 8, 9, 10 | same numbers | wording refined; rule 8 shifted from *"remain invisible"* to *"must not interfere"* — visibility became performance |
| 3 — never break a working implementation | **4** | narrowed to "Revit version" |
| 4 — reuse proven fragments | **3** | broadened to "proven knowledge" |
| — | **11–15** | new: source of truth, no auto-publishing, no self-modification, auditability, modularity |

And the review-proposed rules:

| Previously proposed | Now |
|---|---|
| 11 — one undo | **16** |
| 12 — no autonomous write without preview | **17** |
| 13 — generated code never touches live model first | **18** |
| 14 — never sync, publish or share on own initiative | **absorbed into official 12**; the Sync With Central clause moved into 17 |
| 15 — no text may raise permission level | **19** |

All cross-references in this repository were remapped to the new numbering on 2026-08-27.

---

## How to use these rules

When a design decision is unclear, work down the list. The first rule that applies decides it.

When a rule must be broken, that is a **decision** — record it in [DECISIONS.md](DECISIONS.md) with the reasoning and the compensating control. Never break one silently.
