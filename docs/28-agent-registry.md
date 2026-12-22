# 28 — The Complete Agent Registry

> **Every agent, what it does, and when it gets built.**
>
> [08 — Agent Catalogue](08-agent-catalog.md) explains the *shape* of the agent organisation — tiers,
> departments, why the count is not frightening. **This document is the flat reference list.**
>
> Compiled from all four specification parts. Where a responsibility was only a name in the source, it
> has been written out here; those entries are marked **↗** and are proposals, not quotations.

---

## How to read this

| Column | Meaning |
|---|---|
| **ID** | Stable identity, per [Part 2 §5](00b-master-specification-agent-os.md). Format `HERON-{DEPT}-{ABBR}-{NNN}` |
| **Tier** | **T1** deterministic code, no model call · **T2** one scoped LLM call · **T3** agentic loop ([02 §6](02-architecture-overview.md)) |
| **Risk** | Highest permission level it can require ([12 §1](12-security-and-permissions.md)) |
| **Step** | Build step it first appears in ([27](27-build-order.md)). `—` = not in Phase 0/1 |

**Totals: 252 agents · 171 T1 · 61 T2 · 20 T3.**
Roughly two thirds never call a model at all. The totals, the department headings, the summary table
and the tier figures in prose are rewritten from the rows by `python tools/recount-agent-registry.py`,
never typed; `python tools/agent-count.py` fails when the line above disagrees with the rows, and is
the only place that says how many are built.

> **Correction, 2026-08-27:** an earlier version of this page stated 166. The departments actually
> summed to 196 — a straight arithmetic error on my part, caught when adding the agents below.
> The count is now computed from the rows rather than asserted.

## At a glance — each department's state

Read from `python tools/agent-count.py` on 2026-10-18. It sorts every row into one of four states:
**BUILT** (a source file's `Heron-Agent` header claims the id), **HOST** (Claude Code does the work -
[D-01](DECISIONS.md), [D-80](DECISIONS.md)), **DEFERRED** (a named decision says it cannot be built yet)
and **LEFT** (none of those - the only state that is work). On that day it printed nothing LEFT in any
department. **Built is not proven**: it says a file claims the id, not that the code has met a Revit
([37 §4](37-the-provider-adapter.md), [D-30](DECISIONS.md)). Re-run the command rather than trust this
table - it prints the numbers, which are not typed here.

| Department | State | Rows not built in this repository, and why |
|---|---|---|
| Orchestration & Communication | built, except the host's rows | Orchestrator, Intent, Communication / Persona, User Result - the host's ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) |
| Development | built, except the host's rows | Requirement, Planning, Architecture, Code Generation, Revit API Domain - the host's ([D-80](DECISIONS.md)) |
| Documentation | built, except the rows a decision defers | Release Notes, Change Log - deferred by [D-77](DECISIONS.md) until it is revisited |
| Revit Engineering · MEP Design Engineering · MCP / Bridge · Session & Bridge Management · Knowledge & RAG · Fragment Lifecycle · User & Personalization · Learning & Self-Growth · Skill Lifecycle · Import & Migration · Standards & BIM QA · Agent Lifecycle & HR · Kernel & Platform · Workspace & Folder Architecture · Naming & Taxonomy · GitHub · Installation & Update · Operations, Health & Resilience · Reporting & Output | every row built | - |

---

## 1. Orchestration & Communication — 6

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-ORC-MAIN-001` | Orchestrator | Understands the request, selects capability and agents, builds and runs the workflow, returns the result. **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT | T2 | — | 3 |
| `HERON-ORC-INT-002` | Intent Agent | Classifies what the user is asking for — command, question, debugging, development. **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT | T2 | READ | 4 |
| `HERON-ORC-PER-003` | Communication / Persona Agent | **RETIRED 2026-11-15 by [D-27](DECISIONS.md)**, as [PROPOSALS F19](PROPOSALS.md) decided on the owner's delegation, not yet read back to him - **and under [D-154](decisions/D-154.md) point 2 it needs his signature by name, which an AI session never gives (owner's answer 2026-12-03, [row 5b-1898](fragment-issues/row-5b-1898.md), issue [#1100](https://github.com/Ajmalpshaik/Heron-AI/issues/1100)): until he writes a line such as *"I retire HERON-ORC-PER-003, reason D-27 - Ajmal PS"*, the retirement is recorded on D-27 and waits for his signature**: there is no persona, so no agent chooses a voice. The row stays, as every retired agent's does (`HERON-AHR-RET-010`: archive, never delete). The reply in Heron's one voice is the host's, as `HERON-ORC-SUM-006` is, which is why the register still counts this row under HOST. As written: ~~Detects role and technical level;~~ chooses wording. BIM language out, not API calls. **Nothing detects role or technical level:** [D-27](DECISIONS.md) settled one voice, plain BIM language, with the answer's *shape* read from the request's shape, and the one place wording may change is Developer Mode, which is granted ([22 §2–§3](22-users-modes-and-extensibility.md)); the struck clause is [PROPOSALS F19](PROPOSALS.md). **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT | T2 | READ | 4 |
| `HERON-ORC-FAIL-004` | Failure Analysis Agent | Determines *why* something failed and routes it. Never blind-retries. **T1, not T2** — Heron's failures are its own bounded set of codes, so the classification is a table, and the one answer that must never be wrong is one a model should not be asked for ([D-21](DECISIONS.md)) | T1 | READ | 6 |
| `HERON-ORC-SUM-006` | **User Result Agent** | Compresses the whole internal chain — 12 agents, 37 tool calls, 4 retrievals, 3 tests — into what the user actually needs to read. *"Done. Selected all ducts, moved them 200 mm up, verified in Revit."* This is what makes simple-outside / complex-inside real ↗. **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT | T2 | READ | 4 |
| `HERON-ORC-FIX-005` | Fix Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Applies a targeted repair chosen by failure analysis | T3 | MODIFY | — |

## 2. Revit Engineering — 36

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-REVIT-CON-001` | Revit Connection Agent | Is a Revit session reachable and alive | T1 | READ | 1 |
| `HERON-REVIT-VER-002` | Revit Version Agent | Which Revit version this session is | T1 | READ | 1 |
| `HERON-REVIT-APP-003` | Revit Application Agent | Application-level API surface, open documents list | T1 | READ | 2 |
| `HERON-REVIT-DOC-004` | Revit Document Agent | Active and open documents, document state, save state | T1 | READ | 2 |
| `HERON-REVIT-TRN-005` | Revit Transaction Agent | Opens, commits and rolls back transactions. **Step 6, not 2** - it is a write mechanism, and the build order is explicit that one built before its safety rails is one that ships without them | T1 | MODIFY | 6 |
| `HERON-REVIT-TSA-006` | **Transaction Safety Agent** | One named `TransactionGroup` per operation; complete rollback on failure; document state integrity. Separate from general API logic ↗ | T1 | MODIFY | **6** |
| `HERON-REVIT-CTX-007` | **Revit Context Agent** | Gathers document, version, view, selection, links, worksets, phase, design option in one cheap pass ↗ | T1 | READ | 6 |
| `HERON-REVIT-SEL-008` | Revit Selection Agent | Reads and sets the selection set. **Signed proof of `select_by_category`, Revit 2020, 2026-11-13** - [`HERON-REVIT-SEL-008.yaml`](../brain/agent-proofs/HERON-REVIT-SEL-008.yaml) - run again on the owner's PC ([Group NM](needs-checking/group-nm.md) NM2, P1102 MEP, six categories, three of them empty) after it read STALE on 2026-11-11, and signed by Ajmal PS; ~~`check` reads it current.~~ **`check` read it current that day; on 2026-11-20 it reads it STALE again - `RevitOperations.cs` changed after the signing, on 2026-11-16 - so it is owed again on the owner's PC, [Group NM](needs-checking/group-nm.md) NM7 ([row 5b-1897](fragment-issues/row-5b-1897.md)).** Its fingerprint still covers `RevitOperations.cs` alone (`RevitTemporaryView.cs` is named on its `ONE FILE` line); the header stays `DRAFT` | T1 | EXECUTE | 4 |
| `HERON-REVIT-CAT-009` | Revit Category Agent | Resolves a BIM word to a category — "ducts" → `OST_DuctCurves` | T1 | READ | 4 |
| `HERON-REVIT-ELE-010` | Revit Element Agent | Element lookup, creation, deletion, geometry access | T1 | MODIFY | 4 |
| `HERON-REVIT-PAR-011` | Revit Parameter Agent | Reads and writes instance, type and shared parameters. **Built**, read-only - `read_parameters`. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-PAR-011.yaml`](../brain/agent-proofs/HERON-REVIT-PAR-011.yaml) - **and it reads STALE** (measured 2026-12-22): `RevitParameters.cs` changed on 2026-12-22, so it is owed again on the owner's PC ([row 5b-2345](fragment-issues/row-5b-2345.md)); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-FAM-012` | Revit Family Agent | Families, types, loading, placement. **Built 2026-09-17**, read-only — [`RevitFamilies.cs`](../revit/Heron.Revit.Addin/RevitFamilies.cs), `list_families`. **It will not load**: a family carries its own materials and loading one overwrites the project's, silently. Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-FAM-012.yaml`](../brain/agent-proofs/HERON-REVIT-FAM-012.yaml); the header stays `DRAFT`. **As built (2026-10-18): loading arrived as a fragment** - [`load-family`](../brain/fragments/load-family/fragment.yaml) (`LOAD_FAMILY`, MODIFY) carries this agent's id, refuses a same-named family unless a reload is asked for, and lists every material the load added or changed; its status is in its `fragment.yaml` | T1 | MODIFY | — |
| `HERON-REVIT-VIE-013` | Revit View Agent | Views, view templates, visibility. **Sheets belong to `SHT-029`** — both rows claimed them and the owner settled it on 2026-09-17. **Built 2026-09-17**, read-only — [`RevitViews.cs`](../revit/Heron.Revit.Addin/RevitViews.cs), `list_views`. Compiles 2020–2027. **Signed proof of `list_views`, Revit 2020, 2026-10-25** - [`HERON-REVIT-VIE-013.yaml`](../brain/agent-proofs/HERON-REVIT-VIE-013.yaml) - **and it reads STALE** (measured 2026-11-11): it was fingerprinted on `RevitCapture.cs`, which first changed after the signing on 2026-11-01 (`d0d7ca68`), and never on `RevitViews.cs`, where `list_views` is ([row 5b-1552](fragment-issues/section-5b-rows-1551-1575.md)); to be run again on the owner's PC, with the changes of 2026-12-21 to `list_views` - sheets are no longer counted as views ([row 5b-2345](fragment-issues/row-5b-2345.md)). **A picture of a view for the chat, 2026-10-17** — [`RevitCapture.cs`](../revit/Heron.Revit.Addin/RevitCapture.cs), `capture_view`, ANALYZE, its TransactionGroup always rolled back ([D-123](DECISIONS.md), Accepted 2026-10-17). Compiles 2020–2027. **Run in Revit 2024 on 2026-10-18** ([Group EX](needs-checking/group-ex.md), EX12): a named view's picture PASSED; the element-id half failed ([row 5b-1090](FRAGMENT-ISSUES.md)), and its fix is compiled, not run in Revit | T1 | MODIFY | — |
| `HERON-REVIT-WRK-014` | Revit Workset Agent | Worksets, element ownership, checkout state. Ownership failure is a normal outcome. **Built 2026-09-17**, read-only — [`RevitWorksets.cs`](../revit/Heron.Revit.Addin/RevitWorksets.cs), `list_worksets`. Ownership is sampled and the sample is stated. Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-WRK-014.yaml`](../brain/agent-proofs/HERON-REVIT-WRK-014.yaml); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-LNK-015` | Revit Link Agent | Linked models — read only; never modifies a link's source | T1 | READ | — |
| `HERON-REVIT-WRN-016` | Revit Warning Agent | Revit warnings and failure preprocessing; never silently swallows | T1 | READ | 6 |
| `HERON-REVIT-PRF-017` | Revit Performance Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Timing, element counts, operation cost limits | T1 | READ | — |
| `HERON-REVIT-EXP-018` | Revit Export Agent | Exports — IFC, DWG, PDF, images, schedules. **Safety half built 2026-09-17** — [`RevitExport.cs`](../revit/Heron.Revit.Addin/RevitExport.cs), `check_export`, registered Read. **Nothing leaves the model**; the doing half needs a destination and an overwrite decision and is deliberately absent. Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-EXP-018.yaml`](../brain/agent-proofs/HERON-REVIT-EXP-018.yaml) - **and it reads STALE** (measured 2026-12-22): `RevitExport.cs` changed on 2026-12-21, so it is owed again on the owner's PC ([row 5b-2345](fragment-issues/row-5b-2345.md)); the header stays `DRAFT` | T1 | PUBLISH | — |
| `HERON-REVIT-IMP-019` | Revit Import Agent | Imports and links external files in. **Built 2026-09-17**, read-only — [`RevitImports.cs`](../revit/Heron.Revit.Addin/RevitImports.cs), `list_imports`. **Nothing is imported**, and linked is told apart from imported. Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-IMP-019.yaml`](../brain/agent-proofs/HERON-REVIT-IMP-019.yaml) - **and it reads STALE** (measured 2026-12-22): `RevitImports.cs` changed on 2026-12-22, a comment only, so it is owed again on the owner's PC ([row 5b-2345](fragment-issues/row-5b-2345.md)); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-API-020` | Revit API Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Correct API, namespace, method, deprecations, transaction requirements for a novel operation | T2 | READ | — |
| `HERON-REVIT-ACI-034` | **API Change Intelligence Agent** | **RETIRED 2026-12-22 by [D-251](decisions/D-251.md)** - built, but nothing in Heron called it; `tools/api-changes.py` still lists what each release removed, and `tools/check-fragments-compile.py` compiles every fragment on every release it claims; its code and tests were removed (git history keeps them). Was: Continuously tracks what changed between Revit versions — deprecated and renamed APIs, changed methods, parameters, units, namespaces, and silent behavioural changes. Feeds Fragment Evolution before a version breaks something ↗ | T2 | READ | — |
| `HERON-REVIT-CMP-021` | Revit Compatibility Agent | Will this fragment run on this Revit version | T1 | READ | — |
| `HERON-REVIT-UI-022` | Revit UI Agent | Task dialogs, progress banner, the picker. **The picker lives in the chat, not in Revit** - that is where the question is being asked, and a second one inside Revit would be a copy nobody uses. **The progress banner is built** ([D-50](DECISIONS.md), 2026-09-06) - it waited for Step 6 as this row said it would, and Step 6 made jobs slow enough. It says whether Heron is READING or CHANGING, which nothing in Revit said before. **Compiles on all eight releases, 0 warnings** (`B5`, 2026-09-07); **seen on a screen in Revit since 2026-09-07** - `B6`-`B11` and `B13` passed, and the 150% display half of `B12`/`B17` is still owed ([Group B](needs-checking/group-b.md)) | T1 | READ | 5 |
| `HERON-REVIT-RIB-023` | Revit Ribbon Agent | Ribbon tab, panels, buttons. **No Emergency Stop button since 2026-09-06** ([D-46](DECISIONS.md)) | T1 | READ | 1 |
| `HERON-REVIT-DEP-024` | Revit Deployment Agent | Builds and deploys the add-in per version | T1 | ADMIN | 1 |
| `HERON-REVIT-UNI-035` | **Unit Conversion Agent** | Owns the boundary between Revit's internal **decimal feet** and everything a user says. Lengths, angles, areas, volumes. ~~Converts once, at one place,~~ **A point converts at the boundary, in the add-in ([D-67](DECISIONS.md)); every other length a caller types is millimetres and its own fragment converts it, because only the fragment knows which of its numbers are lengths ([D-71](DECISIONS.md); rewritten 2026-11-15, [PROPOSALS F20](PROPOSALS.md))** - and **states the unit in every result** ↗ | T1 | READ | 4 |
| `HERON-REVIT-RBK-036` | **Session Rollback Agent** | **RETIRED 2026-11-16 by [D-157](DECISIONS.md)**, on the owner's word: asked that day whether the old *"undo everything this session"* helper should be marked retired, kept as a record and not deleted, Ajmal PS answered *"Yes, both"* ([row 5b-1747](fragment-issues/row-5b-1747.md)). Superseded by `revit_undo_last` - one change, Heron's own last kept one, and only from the chat that made it ([D-175](DECISIONS.md)). The row stays, as every retired agent's does (`HERON-AHR-RET-010`: archive, never delete), and `heron_rollback.py` was kept at `Heron-Status: DEPRECATED` until [D-198](decisions/D-198.md) removed it on 2026-11-24, the day `python tools/agent-count.py` gained a RETIRED state, so this row counts RETIRED, not BUILT ([row 5b-1840](fragment-issues/row-5b-1840.md)). As written: ~~The panic button. Reverses **everything Heron did this session**, newest first, using the audit log's transaction groups.~~ **Since [D-157](DECISIONS.md) (Accepted 2026-11-12) Heron takes back one change only: its own last kept change, with Revit's own Undo, while that change is still on top of the undo list (`revit_undo_last`). A whole session, newest first, was D-157's rejected alternative - every undo past the first lands on an entry nothing can vouch for - and anything further back is the modeller's own Ctrl+Z** (rewritten 2026-11-15, [PROPOSALS F20](PROPOSALS.md)). Distinct from Transaction Safety, which owns one operation ↗ | T1 | MODIFY | — |
| `HERON-REVIT-HLT-025` | Revit Plugin Health Agent | Is Revit installed, add-in loaded, ribbon present, MCP connected, document open, tools registered | T1 | READ | 3 |
| `HERON-REVIT-SCH-026` | **Revit Schedule Agent** | Schedules — the way BIM people actually extract data. Read, create, modify, export ↗. **Built 2026-09-17**, read-only — [`RevitSchedules.cs`](../revit/Heron.Revit.Addin/RevitSchedules.cs), `list_schedules`. The rows themselves are `EXP-018`'s, at PUBLISH. Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-SCH-026.yaml`](../brain/agent-proofs/HERON-REVIT-SCH-026.yaml) - **and it reads STALE** (measured 2026-12-22): `RevitSchedules.cs` changed on 2026-12-21, so it is owed again on the owner's PC ([row 5b-2345](fragment-issues/row-5b-2345.md)); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-LVL-027` | **Revit Level & Grid Agent** | Levels and grids — the hosts almost everything depends on. Naming, elevation, extents ↗. **Built 2026-09-17**, read-only — [`RevitLevels.cs`](../revit/Heron.Revit.Addin/RevitLevels.cs), `list_levels`. Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-LVL-027.yaml`](../brain/agent-proofs/HERON-REVIT-LVL-027.yaml) - **and it reads STALE** (measured 2026-12-22): `RevitLevels.cs` changed on 2026-12-21, so it is owed again on the owner's PC ([row 5b-2345](fragment-issues/row-5b-2345.md)); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-RM-028` | **Revit Room & Space Agent** | Rooms, spaces, zones, areas. MEP loads and schedules depend on spaces existing and being bounded ↗. **Built 2026-09-17**, read-only — [`RevitRooms.cs`](../revit/Heron.Revit.Addin/RevitRooms.cs), `list_rooms`. **Redundant rooms are told apart from ones not enclosed**, counted and named, since 2026-12-21 (not yet run in Revit). Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-RM-028.yaml`](../brain/agent-proofs/HERON-REVIT-RM-028.yaml), of the code before that change, so it is owed again ([row 5b-2345](fragment-issues/row-5b-2345.md)); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-SHT-029` | **Revit Sheet Agent** | Sheets, numbering, titleblocks, revisions. Distinct from views ↗ — a decision since 2026-09-17, not a proposal. **Built 2026-09-17**, read-only — [`RevitSheets.cs`](../revit/Heron.Revit.Addin/RevitSheets.cs), `list_sheets`. Numbers are listed, not checked: Revit refuses a duplicate itself. Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-SHT-029.yaml`](../brain/agent-proofs/HERON-REVIT-SHT-029.yaml) - **and it reads STALE** (measured 2026-12-22): `RevitSheets.cs` changed on 2026-12-21, so it is owed again on the owner's PC ([row 5b-2345](fragment-issues/row-5b-2345.md)); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-SYS-030` | **Revit MEP System Agent** | Duct and pipe systems, connectors, system naming, connectivity — including unconnected elements ↗. **Built**, read-only - `list_systems`. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-SYS-030.yaml`](../brain/agent-proofs/HERON-REVIT-SYS-030.yaml); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-DIM-031` | **Revit Dimension & Annotation Agent** | Dimensions, tags, text, keynotes. *"Create dimensions"* is one of the founding examples ↗. **Built 2026-09-17**, read-only — [`RevitAnnotation.cs`](../revit/Heron.Revit.Addin/RevitAnnotation.cs), `list_annotation`. It finds the **overridden dimension**, which nothing in Revit lists. Compiles 2020–2027. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-DIM-031.yaml`](../brain/agent-proofs/HERON-REVIT-DIM-031.yaml) - **and it reads STALE** (measured 2026-12-22): `RevitAnnotation.cs` changed on 2026-12-04, so it is owed again on the owner's PC ([row 5b-2345](fragment-issues/row-5b-2345.md)); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-PHS-032` | **Revit Phase & Design Option Agent** | Phases and design options — both change what *"all ducts"* even means ↗. **Built**, read-only - `list_phases`. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-PHS-032.yaml`](../brain/agent-proofs/HERON-REVIT-PHS-032.yaml); the header stays `DRAFT` | T1 | MODIFY | — |
| `HERON-REVIT-GRP-033` | **Revit Group & Assembly Agent** | Groups and assemblies. They behave unusually and break naive element edits ↗. **Built**, read-only - `list_groups`. **Signed proof on record, Revit 2020, 2026-10-25** - [`HERON-REVIT-GRP-033.yaml`](../brain/agent-proofs/HERON-REVIT-GRP-033.yaml); the header stays `DRAFT` | T1 | MODIFY | — |

**[NOTE]** **What "signed proof on record" means in the rows above (2026-11-11).** A row that names a
file in [`brain/agent-proofs/`](../brain/agent-proofs/README.md) has one operation that ran in a real
Revit and that a person signed, by name. It is evidence about that operation on that release and
**it is not a status**: every add-in file's header still says `DRAFT`, because the fingerprint hashes
the whole file and editing the header would stale the proof that justified the edit
([row 5b-1340](fragment-issues/section-5b-rows-1326-1350.md), the owner's call). Until 2026-11-11 nine
of these rows still read *"never run in Revit"* and four said nothing, weeks after their proofs were
signed ([row 5b-1543](fragment-issues/section-5b-rows-1526-1550.md)). **`python tools/prove-agent.py check`
is the only answer to whether a proof still stands** - a row here is a dated sentence and that command
is not. A row with no such file has no signed run of its own - `list_links` (`LNK-015`), for one, has
never had one.

## 2a. MEP Design Engineering — 2 *(new department)*

**[NOTE]** Added 2026-10-02, top-down, on the owner's request: *"you have capability on the ducting ...
but you are not aware of the designing part ... study HAP and ASHRAE ... make it part of our project,
like airflow, duct sizing, diffuser sizing"*. Revit Engineering acts ON the model; this department
works out the numbers a modeller puts INTO it, and reads no model at all - which is why it is not a
Revit agent. `HERON-AHR-WFP-015` answered `ALREADY_A_CAPABILITY` -
`SET_AIR_TERMINAL_FLOW`, on word overlap - and that fragment says of itself *"it does not work out what
the flow should be"*, so the verdict was weighed and set aside, on the record, in
[41 §2](41-hvac-design.md).

**[NOTE]** The second row was added the same day on the owner's next request: *"same like that we
need to do the firefighting also ... sprinkler spacing minimum maximum ... number of sprinklers ...
one sprinkler this much pipe size ... combined sprinkler above and below ceiling"*. The Workforce
Planner answered `ALREADY_AN_AGENT` - the HVAC row, at 0.47, on the sentence frame the two rows were
first written to share - and, reworded, `ALREADY_A_CAPABILITY` - `READ_CEILING_GRID`, at 0.67, on
*ceiling* and *grid*. HVAC and fire protection are separate disciplines with separate standards and a
separate engineer of record, and reading a ceiling grid calculates nothing, so both verdicts were
weighed and set aside, on the record, in [42 §2](42-fire-protection-design.md).

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-MEP-HVD-001` | **HVAC Design Agent** | Calculates what an HVAC system needs before it is modelled - room cooling and heating loads, at the peak and month by month, supply airflow, ASHRAE 62.1 outdoor air, psychrometrics and coil loads, duct friction and sizing, index-run pressure and fan power, diffuser layout and selection, chilled-water flow and pipe sizing, and a fan coil or split unit chosen from its maker's catalogue - from the modeller's own design criteria, each answer carrying its equation and the standard it comes from. **Built 2026-10-02** - [`brain/heron_hvac.py`](../brain/heron_hvac.py) and [`brain/heron_psychro.py`](../brain/heron_psychro.py), served as `heron_hvac`. **It supplies no design value it was not given** ([D-33](DECISIONS.md)): a missing one is asked for, with the figure a standard lists OFFERED beside the question. Reads no model and changes nothing in it - the one thing it keeps is the governing standards a modeller gives, asked once ([D-111](DECISIONS.md)); its answers name the fragment that puts a result into Revit. **Not HAP**: a load here is a peak component estimate or an hour-by-hour steady sweep, not an hourly simulation with storage, and says so ↗ | T1 | READ | — |
| `HERON-MEP-FPD-002` | **Fire Protection Design Agent** | Sprinkler and fire protection design numbers to NFPA 13, BS EN 12845 or FM Global, whichever the project follows - a hazard class looked up and never decided, sprinkler spacing, count and layout, the design area, pipe schedules including sprinklers above and below a ceiling, the obstruction rules, a hydraulic solve of a tree or a grid, the water supply against a flow test, storage, fire pumps, standpipes, hose reels, extinguishers, detectors and temperature ratings - from the modeller's own design criteria, each answer carrying its method and its source. **Built 2026-10-02** - [`brain/heron_fire.py`](../brain/heron_fire.py), served as `heron_fire`, on the HVAC engine's answer machinery. **It supplies no design value it was not given** ([D-33](DECISIONS.md)), and **holds no figure it could not check**: a table cell nobody could confirm is left out and asked for. Reads no model and changes nothing in it - the one thing it keeps is the standards a modeller names, asked once ([D-111](DECISIONS.md)). **A design aid**: the fire consultant and the authority - QCDD in Qatar - approve every answer ↗ | T1 | READ | — |

## 3. MCP / Bridge — 12

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-MCP-SRV-001` | MCP Server Agent | Server lifecycle, stdio/SSE transport to the host | T1 | — | 1 |
| `HERON-MCP-CON-002` | MCP Connection Agent | Opens and holds the pipe to a Revit bridge | T1 | — | 1 |
| `HERON-MCP-REG-003` | MCP Tool Registry Agent | Which tools exist, their schemas, their declared risk level | T1 | — | 3 |
| `HERON-MCP-CFG-004` | MCP Configuration Agent | Server configuration and host registration | T1 | ADMIN | 3 |
| `HERON-MCP-HLT-005` | MCP Health Agent | Liveness and readiness of the bridge | T1 | READ | 3 |
| `HERON-MCP-AUT-006` | MCP Authentication Agent | Who may call — pipe ACLs, local-only enforcement | T1 | ADMIN | — |
| `HERON-MCP-VER-007` | MCP Version Agent | Protocol and Heron version reporting | T1 | — | 5 |
| `HERON-MCP-CMP-008` | MCP Compatibility Agent | Server / add-in / Revit version triangle; refuses cleanly on mismatch | T1 | — | 5 |
| `HERON-MCP-REC-009` | MCP Recovery Agent | Reconnect with backoff. Distinguishes transport faults from real failures | T1 | — | 5 |
| `HERON-MCP-LOG-010` | MCP Logging Agent | Structured request/response logging into the audit log | T1 | — | 4 |
| `HERON-MCP-DIS-012` | **MCP Discovery Agent** | **RETIRED 2026-11-24 by [D-200](decisions/D-200.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Finds **other** MCP servers installed on the machine, reads their tools, versions and capabilities, and registers them with the Tool Registry. Distinct from Bridge Discovery, which finds Revit sessions ↗. **As built (2026-10-18):** `heron_discovery.py` presents what it finds for a person to read, at `UNKNOWN` trust, and never writes into the Tool Registry - a foreign manifest adding to Heron's risk table is what [Golden Rule 19](14-golden-rules.md) forbids ([PROPOSALS F18](PROPOSALS.md)) | T1 | READ | — |
| `HERON-MCP-SEC-011` | MCP Security Agent | **Enforces the permission gate in the add-in.** ~~Returns `REQUIRES_CONFIRMATION` rather than executing~~ **Refuses a call above what the owner's switches allow, and the refusal names the switch ([D-106](DECISIONS.md)); a change the switches allow runs inside one TransactionGroup, and while Ask to Keep is on Revit asks Keep or Discard before it is kept ([D-126](DECISIONS.md), [D-138](DECISIONS.md)). No code returns `REQUIRES_CONFIRMATION`** (rewritten 2026-11-15, [PROPOSALS F20](PROPOSALS.md)) | T1 | ADMIN | **6** |

## 4. Session & Bridge Management — 5 *(field-derived)*

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-SES-DIS-001` | Bridge Discovery Agent | Reads `%LOCALAPPDATA%\Heron\bridges\*.json`, verifies each is alive, removes stale files ↗ | T1 | READ | 1 |
| `HERON-SES-LST-002` | Session List Agent | Builds the picker **live** — version, project, availability. Never a cached snapshot, never a PID shown ↗ | T1 | READ | 5 |
| `HERON-SES-BND-003` | Session Binding Agent | One chat, one Revit. Asks once, stays bound, **fails closed** when that session closes ↗ | T1 | READ | 5 |
| `HERON-SES-LEA-004` | Session Lease Agent | Prevents a second chat taking over mid-job. Scoped to the process. Never blocks a rollback ↗ | T1 | READ | **6** |
| `HERON-SES-PIN-005` | Document Pinning Agent | Pins the target document by identity for any write; verifies at every step ↗ | T1 | MODIFY | **6** |

## 5. Knowledge & RAG — 17

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-RAG-LIB-001` | RAG Librarian Agent | Decides *which scopes* to search before anything is searched | T1 | READ | — |
| `HERON-RAG-DIS-002` | Knowledge Discovery Agent | Finds potentially relevant knowledge | T1 | READ | — |
| `HERON-RAG-RET-003` | Retriever Agent | Retrieves candidates from the chosen scopes | T1 | READ | — |
| `HERON-RAG-FMT-004` | Fragment Matcher Agent | Matches the request against existing fragments | T2 | READ | — |
| `HERON-RAG-SMT-005` | Skill Matcher Agent | Finds applicable skills | T2 | READ | — |
| `HERON-RAG-RNK-006` | Ranking Agent | Fuses keyword and vector results; ranks by trust, version match and success rate | T1 | READ | — |
| `HERON-RAG-CTX-007` | Context Builder Agent | Assembles the minimal context an agent actually needs | T1 | READ | — |
| `HERON-RAG-EMB-008` | Embedding Agent | Creates embeddings — local model by default | T1 | READ | — |
| `HERON-RAG-VEC-009` | Vector Search Agent | Searches the vector index | T1 | READ | — |
| `HERON-RAG-IDX-010` | Index Manager Agent | Maintains indexes and their metadata | T1 | MODIFY | — |
| `HERON-RAG-RIX-011` | Re-index Agent | Re-indexes on change, by content hash not mtime | T1 | MODIFY | — |
| `HERON-RAG-DUP-012` | Ingest Duplicate Detection Agent | Finds duplicate knowledge at write time, not only at read time. **Renamed 2026-11-15** from *Duplicate Detection Agent*, the name `HERON-IMP-DUP-007` carries for another job ([Q-76](open-questions/tier-2.md), on the owner's delegation, not yet read back to him) | T1 | READ | — |
| `HERON-RAG-VAL-013` | Knowledge Validation Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Checks retrieved knowledge before it is used | T2 | READ | — |
| `HERON-RAG-CIT-014` | Citation / Source Agent | Tracks provenance. **No source, no claim** | T1 | READ | — |
| `HERON-RAG-CNF-015` | **Knowledge Conflict Agent** | Two sources disagree — compares version, source, trust, project context, test history. Asks the user when unsure ↗ | T2 | SUGGEST | — |
| `HERON-RAG-EVO-016` | Knowledge Evolution Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Restructures knowledge organisation when it stops fitting | T3 | MODIFY | — |
| `HERON-RAG-RSH-017` | **Research Agent** | Investigates a question Heron's own knowledge cannot answer — external docs, API references, standards, prior art. **Everything it returns carries a citation** ↗ | T3 | READ | — |

## 6. Fragment Lifecycle — 9

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-FRG-VAL-001` | Fragment Validation Agent | Logic, API, versions, dependencies, metadata, duplication, reusability | T2 | READ | — |
| `HERON-FRG-PRF-002` | Fragment Performance Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Success, failure, timing, user corrections, error frequency — **per Revit version** | T1 | READ | — |
| `HERON-FRG-SPL-003` | Fragment Split Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Decomposes a compound fragment. Only when ≥2 real consumers exist | T3 | SUGGEST | — |
| `HERON-FRG-MRG-004` | Fragment Merge Agent | Detects near-identical fragments; proposes merge, replace, keep separate or deprecate | T2 | SUGGEST | — |
| `HERON-FRG-EVO-005` | Fragment Evolution Agent | Decides KEEP / UPDATE / EXTEND / SPLIT / MERGE / BRANCH / DEPRECATE / ARCHIVE. Always proposes | T3 | SUGGEST | — |
| `HERON-FRG-REG-006` | Regression Testing Agent | **RETIRED 2026-11-24 by [D-200](decisions/D-200.md)** - built, but nothing in Heron called it; a fragment is built on every release by `tools/check-fragments-compile.py` and proved by `tools/batch-prove.py`; its code and tests were removed (git history keeps them). Was: Builds and tests every supported version; **rejects unsafe changes**; preserves the previous implementation | T1 | READ | — |
| `HERON-FRG-MTX-009` | **Compatibility Matrix Agent** | Owns the matrix itself — every fragment against every Revit version **and** its .NET runtime, with the status coming from **tests, never assumption**. The backbone of the 2020-to-latest commitment ↗ **Built 2026-09-07** — `brain/heron_matrix.py`, served as `heron_compatibility`. Four states, never merged: CLAIMED, COMPILES, PROVEN, unknown. The runtime per release is parsed out of `Directory.Build.props` rather than copied. Its first run: everything compiles on all eight releases, and every proof Heron holds stands on Revit 2024 alone | T1 | READ | — |
| `HERON-FRG-CRE-007` | **Fragment Creation Agent** | Authors a new fragment — identity, metadata, implementation, tests. Only after Fragment Matcher reports nothing reusable ↗. **Built in two halves:** `brain/heron_generate.py` is the gate and builds the card at DRAFT; the host agent `.claude/agents/heron-fragment-author.md` (twin in `.codex/`) searches, writes the implementation and its cases, compiles on every release and runs the routing checks - and holds no tool that reaches Revit (Article 11, `tests/test_agent_tools.py`). What it wrote runs only once the modeller says yes ([D-246](decisions/D-246.md)): put in use from the local tools folder, run dry on their model, then run through `revit_change`, kept as any change is whatever its status - or by `heron_bridge_client.py try-once`, once per version, behind its own Keep or Discard box ([D-119](DECISIONS.md), [D-122](DECISIONS.md), [D-248](decisions/D-248.md), [D-249](decisions/D-249.md)) | T3 | MODIFY | — |
| `HERON-FRG-UPD-008` | **Fragment Update Agent** | **Applies** what Fragment Evolution decided. Evolution decides; this one does it, and never to `PRODUCTION` without approval ↗ | T3 | MODIFY | — |

## 5a. User & Personalization — 3 *(new department)*

**[NOTE]** Added 2026-08-27. A genuine hole: the memory **scopes** were designed
([10](10-memory-and-knowledge.md)) but no agent owned the user's own. Persona chose *wording*; nothing
held the durable facts it was choosing from.

> **[D-27](DECISIONS.md), 2026-08-28:** there is no persona, so nothing reads these facts to choose how
> to speak. What survives is the harder half: a fact is **declared** by the person it is about, never
> inferred, and a mode is **granted** ([22 §3](22-users-modes-and-extensibility.md)) - which is what
> `heron_profile.py` held ([PROPOSALS F19](PROPOSALS.md)) until [D-198](decisions/D-198.md) retired it, 2026-11-24.

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-USR-PRO-001` | **User Profile Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Holds the durable facts: role, discipline, experience level, language, working style, technical depth. **State, not behaviour** ~~— Persona reads this to choose how to speak~~ ↗. **Since [D-27](DECISIONS.md) nothing reads it to choose wording** - each fact is one the person declared, never inferred, and a mode carries who granted it (`heron_profile.py`, [PROPOSALS F19](PROPOSALS.md)) | T1 | READ | — |
| `HERON-USR-MEM-002` | **User Memory Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Decides what is worth remembering, what expires, what must **never** be stored, and when an old preference is superseded. The judgement is the job ↗ | T2 | MODIFY | — |
| `HERON-USR-SKL-003` | **User Skill Manager** | Keeps this user's own learned skills separate from shared ones, and manages promotion upward. Personal stays personal until explicitly raised ↗ | T1 | MODIFY | — |

---

## 5b. Learning & Self-Growth — 4 *(new department)*

**[NOTE]** Continuous learning ran through all four specification parts and **no agent owned any of it.**
Fragment Performance measured, Knowledge Evolution restructured — but nothing watched real work and
turned it into knowledge. This is the loop that makes Heron self-growing rather than merely large.

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-LRN-OBS-001` | **Learning Observation Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Watches completed workflows, successes and failures alike. **Failure is the higher-value signal** ↗ | T1 | READ | — |
| `HERON-LRN-ANA-002` | **Learning Analysis Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Is this genuinely new and reusable, or a one-off? Frequency and corroboration, not novelty ↗ | T2 | READ | — |
| `HERON-LRN-EXT-003` | **Knowledge Extraction Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Turns an observed pattern into a candidate fragment, skill or rule — parameterised, not hard-coded to the numbers it happened to see ↗ | T3 | SUGGEST | — |
| `HERON-LRN-PRO-004` | **Learning Promotion Agent** | Walks new knowledge through the lifecycle gates. **One success is not proof**, and `PRODUCTION` still needs a human ↗ | T1 | SUGGEST | — |

---

## 6a. Skill Lifecycle — 6 *(new department)*

**[NOTE]** Fragments had a lifecycle department; skills did not. Skill work was scattered across three
others — Skill Matcher in RAG, Skill Extraction in Import, Skill Documentation in Documentation — and
nothing owned creating, updating, validating or scoring a skill. [Part 2 §29](00b-master-specification-agent-os.md)
(skill composition) and [§63](00b-master-specification-agent-os.md) (skill quality score) had no agent
at all. This department closes that.

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-SKL-RES-001` | **Skill Research Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Before building: does this skill already exist, what fragments would it need, what does the standard say ↗ | T2 | READ | — |
| `HERON-SKL-CRE-002` | **Skill Creation Agent** | **RETIRED 2026-11-24 by [D-200](decisions/D-200.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Authors a new skill — name, description, example utterances, required fragments, preconditions, risk level ↗ | T3 | MODIFY | — |
| `HERON-SKL-UPD-003` | **Skill Update Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Revises an existing skill without breaking callers. Enters the lifecycle at `DRAFT`, never straight to production ↗ | T3 | MODIFY | — |
| `HERON-SKL-VAL-004` | **Skill Validation Agent** | Metadata complete, fragments exist and are compatible, risk level correct, no duplicate skill ↗ | T2 | READ | — |
| `HERON-SKL-CMP-005` | **Skill Composition Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Builds skills from skills. Validates the graph is **acyclic**, and propagates the highest risk level upward ↗ | T2 | READ | — |
| `HERON-SKL-PRF-006` | **Skill Performance Agent** | **RETIRED 2026-11-24 by [D-200](decisions/D-200.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Success, user corrections, execution time, failure rate — **per Revit version**. Poor performers enter review ↗ | T1 | READ | — |

---

## 7. Import & Migration — 14

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-IMP-MAIN-001` | Import Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Owns the import pipeline end to end. **Never modifies the source folder** | T2 | MODIFY | — |
| `HERON-IMP-FIL-002` | File Discovery Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and D-25: libraries are studied and re-authored, never imported; its code and tests were removed (git history keeps them). Was: Walks the folder, identifies file types | T1 | READ | — |
| `HERON-IMP-CLS-003` | Content Classification Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and D-25: libraries are studied and re-authored, never imported; its code and tests were removed (git history keeps them). Was: Code, documentation, config, metadata, asset | T2 | READ | — |
| `HERON-IMP-FEX-004` | Fragment Extraction Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Pulls reusable implementation units out of existing code | T3 | READ | — |
| `HERON-IMP-SEX-005` | Skill Extraction Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Identifies user-facing capabilities in existing tooling | T3 | READ | — |
| `HERON-IMP-MEX-006` | Metadata Extraction Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Author, version, dependencies, target Revit versions | T2 | READ | — |
| `HERON-IMP-DUP-007` | Duplicate Detection Agent | Compares against existing knowledge before anything is created | T1 | READ | — |
| `HERON-IMP-CMP-008` | Compatibility Agent | **RETIRED 2026-11-24 by [D-200](decisions/D-200.md)** - built, but nothing in Heron called it, and D-25: libraries are studied and re-authored, never imported; which Revit releases a fragment works on is the Compatibility Matrix, `heron_matrix.py`; its code and tests were removed (git history keeps them). Was: Determines which Revit and .NET versions the import supports | T1 | READ | — |
| `HERON-IMP-MIG-009` | Migration Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Transforms imported content into Heron's architecture | T3 | MODIFY | — |
| `HERON-IMP-REN-010` | Rename Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Applies naming conventions to imported artefacts | T1 | MODIFY | — |
| `HERON-IMP-ARC-011` | Architecture Matching Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and D-25: libraries are studied and re-authored, never imported; its code and tests were removed (git history keeps them). Was: Places content where the architecture says it belongs | T2 | MODIFY | — |
| `HERON-IMP-VAL-012` | Validation Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Verifies the migrated result before it is saved | T1 | READ | — |
| `HERON-IMP-IDX-013` | Indexing Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and D-25: libraries are studied and re-authored, never imported; its code and tests were removed (git history keeps them). Was: Indexes the accepted result | T1 | MODIFY | — |
| `HERON-IMP-APR-014` | Approval Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and D-25: libraries are studied and re-authored, never imported; its code and tests were removed (git history keeps them). Was: Presents the manifest for human review. **Everything enters at `DISCOVERED`** | T1 | SUGGEST | — |

## 8. Standards & BIM QA — 14

**Six of these rows are one file with a noun in front.** `CMP-002`, `BIM-001`, `MOD-005`,
`QAQ-006`, `LOD-007` and `DOC-008` are all *cite the clauses about X*, so they are answered by
[`brain/heron_company.py`](../brain/heron_company.py) with a `subject`, not by five near-identical
files. Decided 2026-09-16, [D-76](DECISIONS.md), settling [F31](PROPOSALS.md) on
`HERON-AHR-WFP-015`'s ladder - keep, extend, adapt, version-branch.
`LOD-007` takes a **stage** as well, the one genuine difference of shape among them. Three of the
six are only PARTLY this file and each says so in its own answer, not only here.

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-STD-BIM-001` | BIM Standard Agent | Applies a stated BIM standard to a model. **Claimed 2026-09-16 under [D-76](DECISIONS.md)** - [`brain/heron_company.py`](../brain/heron_company.py) with `subject="bim"`. **The citing half only** - this row says *to a model* and nothing here opens one; checking the model is `HERON-QA-BIM-011`'s, and the answer says so itself rather than leaving a reader to assume | T2 | ANALYZE | — |
| `HERON-STD-CMP-002` | Company Standard Agent | The organisation's own approved standard. **Built** - [`brain/heron_company.py`](../brain/heron_company.py). It opens ONE scope, cites clauses in the words they were written in, and keeps HERON-RAG-RNK-006's four nothings apart rather than flattening them into one sentence. **Since [D-76](DECISIONS.md) it also answers the five rows below**, by `subject`; `subject=None` is this row and is unchanged character for character | T2 | ANALYZE | — |
| `HERON-STD-ISO-003` | ISO Standards Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: ISO 19650 and related. **Cites, never invents** | T2 | ANALYZE | — |
| `HERON-STD-NAM-004` | Naming Standard Agent | Naming rules for elements, views, sheets, files | T2 | ANALYZE | — |
| `HERON-STD-MOD-005` | Modeling Standard Agent | How things should be modelled — connections, elevations, practice. **Claimed 2026-09-16 under [D-76](DECISIONS.md)** - [`brain/heron_company.py`](../brain/heron_company.py) with `subject="modelling"`. **The citing half only** - connections and elevations are geometry inside Revit, which nothing on this side of the bridge can reach, and the answer says that in the answer | T2 | ANALYZE | — |
| `HERON-STD-QAQ-006` | QA/QC Standard Agent | The organisation's QA process requirements. **Claimed 2026-09-16 under [D-76](DECISIONS.md)** - [`brain/heron_company.py`](../brain/heron_company.py) with `subject="qa"`. It answers what the process REQUIRES; whether it was followed is a different job and the audit trail's, and building that would have been inventing a row nobody wrote | T2 | ANALYZE | — |
| `HERON-STD-LOD-007` | LOD Agent | Level of development / detail expected at this stage. **Claimed 2026-09-16 under [D-76](DECISIONS.md)** - [`brain/heron_company.py`](../brain/heron_company.py) with `subject="lod"`, **plus a `stage`** - the one genuine difference of shape among these six rather than of subject, so it is the only one given a parameter of its own. A stage handed to any other subject is REFUSED, never accepted and dropped | T2 | ANALYZE | — |
| `HERON-STD-DOC-008` | Documentation Standard Agent | Sheet, titleblock and annotation requirements. **Claimed 2026-09-16 under [D-76](DECISIONS.md)** - [`brain/heron_company.py`](../brain/heron_company.py) with `subject="documentation"`. **Mostly already done elsewhere** - sheet, titleblock and view NAMES are routed by `HERON-QA-BIM-011` to `HERON-STD-NAM-004`; what is left here is the clauses, and the answer says which half it gave | T2 | ANALYZE | — |
| `HERON-STD-PRJ-009` | Project Standard Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: This project's own rules — **outranks the company default**, and says so | T2 | ANALYZE | — |
| `HERON-STD-REF-010` | **Reference Model Profiler** | Infers a standard from a correctly delivered model. Extracts the profile, **discards the model** ↗ | T3 | READ | — |
| `HERON-STD-MET-014` | **Metadata & Policy Checker Agent** | Enforces the Heron metadata standard ([29](29-metadata-standard.md)) on everything Heron creates — every artefact declares its agent, step, status, version and layer. Also audits **the registry against the code**: an agent claimed by no file, or a file claiming no agent ↗. **Since [D-78](DECISIONS.md) it also carries `NAM-MET-006`.** Its boundary with `FRG-VAL-001` was already drawn in its own source and is not changed here: a fragment's card is validated by `brain/heron_fragment.py` and this tool does not read it, because one fact in two places is how the two drift apart | T1 | READ | 1 |
| `HERON-STD-PVL-013` | **Profile Validation Agent** | Checks a standard **inferred** from a reference model before it can be trusted. Tests it against a second delivered model, separates convention from coincidence, and surfaces the exceptions rather than flagging correct work as wrong ↗ | T2 | READ | — |
| `HERON-QA-BIM-011` | **BIM QA Agent** | Checks the *model*: naming, parameters, categories, families, levels, worksets, views, MEP connectivity ↗ | T2 | ANALYZE | — |
| `HERON-QA-CLS-012` | **Clash / Coordination Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Clash analysis, clearance, system coordination, linked-model coordination reports ↗ | T2 | ANALYZE | — |

## 9. Development — 21

**A Development agent acts on HERON ITSELF** - its projects, its brain, its tests, its bridge,
its package - and never on the artefact Heron builds. Decided 2026-09-16, [D-75](DECISIONS.md),
which settles [F27](PROPOSALS.md). So the fragment-side tools are NOT this department's, however
closely a row reads like them: `tools/check-fragments-compile.py` and `tests/golden/` belong to
the fragment pipeline. A row with no Heron-side file stays open rather than taking the nearest
fragment-side one.

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-DEV-REQ-001` | Requirement Agent | Turns a request into a buildable specification. **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT | T2 | — | — |
| `HERON-DEV-PLN-002` | Planning Agent | Sequences the work. **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT — **and this is the same sentence `ORC-MAIN-001` was already delegated for**, so the two rows may be one | T2 | — | — |
| `HERON-DEV-ARC-003` | Architecture Agent | Decides structure and placement within Heron's architecture. **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT — the mechanical half is `HERON-IMP-ARC-011`, which is built | T3 | — | — |
| `HERON-DEV-GEN-004` | Code Generation Agent | Writes code — **only after Fragment Matcher has reported**. **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT — the precondition stays mechanical and checkable | T3 | — | — |
| `HERON-DEV-CSH-005` | C# Agent | **RETIRED 2026-12-22 by [D-251](decisions/D-251.md)** - built, but nothing in Heron called it; Claude writes and reviews the C#, and `tools/check-compile.py`, `tools/check-api-surface.py` and `tools/check-signatures.py` check it; its code and tests were removed (git history keeps them). Was: C# language and idiom | T2 | — | — |
| `HERON-DEV-NET-006` | **.NET Compatibility Check Agent** | *Read-only.* Which target framework does this need, is it available, is the package set compatible, will it build on all supported versions ↗ | T1 | READ | — |
| `HERON-DEV-NUP-019` | **.NET Update Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: *Changes projects.* Retargets a framework, bumps packages, migrates project files. Regression matrix must pass before it is accepted ↗ | T1 | MODIFY | — |
| `HERON-DEV-NCR-020` | **.NET Project Creation Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: *Creates new.* Authors project files, target frameworks, references, build configuration for a new component ↗ | T1 | MODIFY | — |
| `HERON-DEV-RAP-007` | Revit API Domain Agent | Revit API knowledge for generation *(merge candidate with 005/006)*. **Provided by the host** ([D-01](DECISIONS.md), [D-80](DECISIONS.md)) — Claude Code is the agent host, so this is language work it already does. Not unbuilt; the register shows it under HOST, never under LEFT — and the checkable half is already [`heron_dotnet.py`](../brain/heron_dotnet.py), built (`heron_csharp.py`, the other, was retired by [D-251](decisions/D-251.md)) | T2 | — | — |
| `HERON-DEV-REV-008` | Code Review Agent | Architecture, API usage, error handling, transaction safety, duplication | T2 | — | — |
| `HERON-DEV-SEC-009` | Security Review Agent | Required for anything at MODIFY or above | T2 | — | — |
| `HERON-DEV-BLD-010` | Build Agent | Compiles across all target frameworks. **Claimed 2026-09-16 under [D-75](DECISIONS.md)** - [`tools/check-compile.py`](../tools/check-compile.py), which builds every project against every Revit version the machine can reach, 2020 to 2027, and found a real 2020-only error the first time it ran. The file predates the claim by weeks; what changed is that D-75 says which reading of this department governs, so the row and the file can finally be said to be the same thing. Its read-only half is imported from [`HERON-DEV-NET-006`](../brain/heron_dotnet.py) rather than kept a second time | T1 | — | — |
| `HERON-DEV-UNT-011` | Unit Test Agent | Runs unit tests. **Built 2026-09-17** - [`brain/heron_unit_test.py`](../brain/heron_unit_test.py), which sweeps every `tests/test_*.py` there is, discovered rather than listed. [D-75](DECISIONS.md) could not close this row on an existing file because the sweep was inline bash in `gates.yml`, which carries no header - so the file had to be written first. It reads exit **3 as WAITING rather than failing**, the distinction `check-gaps.py` draws, and carries each failure's last printed line so that three suites failing for one missing package reads as one finding rather than three. It runs; whether the change is good enough is for CI's jobs and the person who merges | T1 | — | — |
| `HERON-DEV-INT-012` | Integration Test Agent | Runs integration tests against a mocked Revit boundary. **Claimed 2026-09-18** — [`tests/test_bridge_roundtrip.py`](../tests/test_bridge_roundtrip.py) with `tests/Heron.Bridge.TestHost`, by the owner's ruling. [D-75](DECISIONS.md) called it *“allowed, awkward, and the owner's call”* because the candidates are layer `test`; the awkwardness is accepted rather than dodged, since a new file written only to be a tidier home for the claim is the agent explosion `AHR-WFP-015` refuses | T1 | — | — |
| `HERON-DEV-RVT-013` | Revit Test Agent | Runs tests **inside real Revit**. Code QA ≠ Revit QA. **Running half built 2026-09-09** - `tools/batch-prove.py`, which proves many fragments in one pass and judges BOTH halves of each: the negative came back empty *and* the positive moved a declared result off zero. It refuses a fragment already at PROVEN, because one batch spent a whole pass re-proving fifteen of them. The arranging is the hard half and stays a brief rather than code - `.claude/skills/fragment-proving/SKILL.md` - but its DERIVABLE part is `tools/generate-jobs.py`, which writes the job file's fragment list, write path, setup chain and exact input names out of the library, and leaves the category and the view blank because guessing those produced eleven confident meaningless results in one batch. Judging is `HERON-FRG-VAL-001`'s, imported rather than copied | T1 | READ | — |
| `HERON-DEV-RGR-014` | Regression Test Agent | Golden-file comparison across supported versions. **Built 2026-09-17** - [`brain/heron_buildmatrix.py`](../brain/heron_buildmatrix.py), against `brain/regression-matrix.json`. [D-75](DECISIONS.md) ruled the only candidates OUT (`tests/golden/` is the fragment side), leaving the row with no file at all, so the subject had to be named: **Heron's own build matrix** - what each release resolves to before anything is compiled, per target framework, .NET major, WindowsDesktop need and compile symbol. That is the *regression matrix* `DEV-NUP-019` in this same department already required to pass before a retarget is accepted. The baseline is committed and `--update` is deliberate: one regenerated per run compares the matrix against itself | T1 | — | — |
| `HERON-DEV-PRF-015` | Performance Agent | Execution time and resource cost. **Claimed 2026-09-17** — [`tools/measure-brain.py`](../tools/measure-brain.py), by the owner's ruling. The row's *“and resource cost”* decides it: that file measures both; `brain/heron_devperf.py`, retired since by [D-200](decisions/D-200.md), measured time only. [D-75](DECISIONS.md) saw the same thing and declined to rule on an inference, so it waited for a person | T1 | — | — |
| `HERON-DEV-EXP-021` | **Experiment Agent** | The scientist. Designs and runs a **comparison** where the right answer is not known yet — is v2 actually better than v1, does this approach beat that one, is the change worth keeping. Reports a verdict with evidence, not an opinion ↗ | T3 | READ | — |
| `HERON-DEV-QA-016` | QA Agent | **RETIRED 2026-12-22 by [D-251](decisions/D-251.md)** - built, but nothing in Heron called it; the `gates` job in `.github/workflows/gates.yml` is the gate and `tests/test_ci_gates.py` pins its list; its code and tests were removed (git history keeps them). Was: Final gate before approval. Never the implementer | T2 | — | — |
| `HERON-DEV-DOC-017` | Documentation Agent | Generates docs from registries and metadata | T1 | — | — |
| `HERON-DEV-REL-018` | Release Packaging Agent | Packages and releases. **Renamed 2026-11-15** from *Release Agent*, the name `HERON-GIT-REL-007` carries for tagging and publishing ([Q-76](open-questions/tier-2.md), on the owner's delegation, not yet read back to him) | T1 | PUBLISH | — |

## 10. Agent Lifecycle & HR — 17

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-AHR-GAP-001` | **Capability Gap Agent** | *"X is needed repeatedly and no capability covers it."* A read-only report over the audit log. **Built 2026-09-07** - `brain/heron_gaps.py`, served as the `heron_gaps` MCP tool. It splits failures into DEFECTS and CORRECT REFUSALS, because the loudest error in the trail on 2026-09-07 (`needs_unbound`, 38 of 176) was the executor behaving correctly, and counting it as a gap would commission a fragment that already exists. Its first run found 131 `compile_failed` on 2026-09-06 and none on 2026-09-07 | T1 | READ | — |
| `HERON-AHR-WFP-015` | **Workforce Planning Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: The agent that says **no**. Before anything is hired: does a capability already cover this, can an existing agent be extended, is this a fragment rather than an agent? **This is the guard against agent explosion** ↗ | T2 | SUGGEST | — |
| `HERON-AHR-SBX-016` | **Agent Sandbox Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: **Watches** a newly built agent's first run — the Revit door and the production scopes shut, every attempt to open one written down, the run marked so it can never count as evidence. **Watched, not contained**: it holds a cooperating agent and does not contain a hostile one, which is what [D-84](DECISIONS.md) settled rather than built ↗ | T1 | READ | — |
| `HERON-AHR-CON-017` | **Agent Contract Agent** | Owns the interface between agents: input and output schema, permissions, allowed tools, timeout, failure states, retry rules, version. Detects breaking contract changes across 252 agents ↗ | T1 | READ | — |
| `HERON-AHR-HR-002` | Agent HR Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Writes the job description — responsibility, capabilities, dependencies, tools | T2 | — | — |
| `HERON-AHR-ARC-003` | Agent Architect | **RETIRED 2026-11-24 by [D-200](decisions/D-200.md)** - built, but nothing in Heron called it, and a new agent is scaffolded with `tools/new-agent.py`; its code and tests were removed (git history keeps them). Was: Designs the agent and its contract | T3 | — | — |
| `HERON-AHR-BLD-004` | Agent Builder | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Implements it | T3 | — | — |
| `HERON-AHR-TRN-005` | Agent Trainer | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Supplies architecture, standards, security rules, approved examples | T2 | — | — |
| `HERON-AHR-CRT-006` | Agent Creator | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Owns the pipeline. **May only ever assign `PROPOSED`** | T3 | ADMIN | — |
| `HERON-AHR-MEN-014` | **Agent Mentor Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: The senior on the team. Pairs a new agent with the **proven agent that currently owns that capability**, compares their output through Shadow Mode, and explains *why* they diverged. Active only while the new agent is in `SHADOW` ↗ | T2 | READ | — |
| `HERON-AHR-VAL-013` | **Agent Validation Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: *Before activation:* is this agent correct, does it meet its contract, does it follow the architecture, does it duplicate an existing agent, is its risk level right. **Never the agent that built it** ↗ | T2 | ADMIN | — |
| `HERON-AHR-EVL-007` | Agent Evaluator | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: *After activation:* scores real performance against expectations | T2 | READ | — |
| `HERON-AHR-REG-008` | Agent Registry Agent | System of record for every agent | T1 | ADMIN | — |
| `HERON-AHR-OPT-009` | Agent Optimizer | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Improves an existing agent | T2 | SUGGEST | — |
| `HERON-AHR-RET-010` | Agent Retirement Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Retires with history preserved and rollback possible. **Archive, never delete** | T1 | ADMIN | — |
| `HERON-AHR-MON-011` | Architecture Monitor | Detects drift from the architecture | T2 | READ | — |
| `HERON-AHR-DEP-012` | Agent Deployment Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Activates an approved agent | T1 | ADMIN | — |

### The full hiring lifecycle, in company terms

**[NOTE]** Added 2026-08-27. The owner described the intended model as an engineering company: *the CEO
needs a role filled, HR hires, the new person does not know the company, so a senior teaches them.*
That is exactly what this department is for — set out here end to end so the mapping is explicit.

| Company | Heron | Agent |
|---|---|---|
| A role keeps going unfilled | A capability is needed repeatedly and nothing provides it | `Capability Gap` |
| The CEO says *"we need someone for this"* | The Orchestrator or the user asks directly | `Agent HR` |
| HR writes the job description | Responsibility, capabilities, dependencies, tools | `Agent HR` |
| The role is designed | Contract, inputs, outputs, risk level, tier | `Agent Architect` |
| The person is hired | The agent is implemented | `Agent Builder` |
| Induction — handbook, standards, security briefing | Architecture rules, coding and naming standards, approved fragments and skills | `Agent Trainer` |
| **A senior sits with them on the job** | **Paired with the proven agent, output compared, divergences explained** | **`Agent Mentor`** |
| Probation — real work, supervised, nothing shipped | `SHADOW` — runs on real requests, **output discarded** | `Agent Mentor` + `Agent Validation` |
| Sign-off by someone who did not hire them | Validation before activation, never by the builder | `Agent Validation` |
| Starts properly | `PRODUCTION` — **a human approves this transition** | `Agent Deployment` |
| Performance review | Success, corrections, rollbacks, per Revit version | `Agent Evaluator` |
| Coaching and development | Improving an existing agent | `Agent Optimizer` |
| Changing how the team works | Improving the workflow itself, not the people in it | `Workflow Optimizer` |
| Leaving — handover, records kept | Retired, replaced, archived. **Never deleted** | `Agent Retirement` |

**Two triggers into this pipeline, not one.** `Agent HR` accepts both:

- **Bottom-up** — `Capability Gap` sees the same unmet need recurring in the audit log. This is the
  honest one, because it comes from real usage rather than imagination.
- **Top-down** — the Orchestrator or the user says *"we need an agent for this."*

**[NOTE — where the company analogy stops]** A company can hire someone and let them start on Monday.
Heron cannot. `Agent Creator` **may only ever assign `PROPOSED`** ([Golden Rule 13](14-golden-rules.md)),
and a human approves activation. The mentor and the shadow period produce the *evidence*; a person still
signs. That is the one place where *"the user does BIM work, Heron does everything else"* is deliberately
broken, and it should stay broken.

### Heron is its own first customer

**[NOTE]** The owner's other point — *"these agents do our side work also, internally it will update and
upgrade, and their working ways also."* That is already the design, and it is worth naming:

| Serving the **BIM user** | Serving **Heron itself** |
|---|---|
| Revit Engineering · MCP / Bridge · Session · Knowledge & RAG · Skills · Fragments · Standards & BIM QA · Reporting | Development · Agent Lifecycle & HR · Documentation · GitHub · Workspace · Naming · Installation & Update · Operations |

Roughly half the organisation never touches a Revit model. It builds, tests, documents, deploys,
monitors and improves **Heron** — which is exactly how a real engineering company is staffed: people who
serve clients, and people who keep the firm running.

The self-improvement loop that connects them:

```text
User work -> audit log -> Capability Gap -> Agent HR -> new capability
     ^                                                        |
     +--------------- Evaluator / Optimizer <-----------------+
```

**Controlled, not autonomous.** Every arrow that changes production knowledge or activates an agent
passes a human gate. Heron proposes continuously; it promotes only with approval
([Golden Rule 6](14-golden-rules.md), [13](14-golden-rules.md)).

### The order the agents were built in - seams first

**Moved here on 2026-11-21 from the work note `agent-build-order-2026-09-13.md`** (retired 2026-11-24), written 2026-09-13 when
the owner asked for the order that makes each agent easier to build than the one before it - *"if we create
something it can be used for next creation easily"*. Every block it ordered is built: `python
tools/agent-count.py` reports none left, the two it does not build are deferred by
[D-77](DECISIONS.md), and those the host provides are listed by the same tool ([D-01](DECISIONS.md)).

> **Build the seams before the agents that plug into them.** An agent built before its seam exists
> invents one; twenty built that way are twenty private conventions, and the twenty-first can reuse none of
> them. So agents were ordered by **how many later agents could reuse each**, not by department or by how
> much each was wanted.

| Block | Built | What it is, and why it came there |
|---|---|---|
| 0 - the contract | 2026-09-13 | `HERON-AHR-CON-017`, [`brain/heron_contract.py`](../brain/heron_contract.py): what every agent declares, and a breaking contract change detected between versions. **Tier and risk are not declared in a contract** - this page carries them, and a second home is drift; **`retry.on-failures` must name the failures it retries** ([D-21](DECISIONS.md)). [`tools/new-agent.py`](../tools/new-agent.py) scaffolds the next agent from its row here, and is what made the blocks after it cheap |
| 1 - the kernel seams | 2026-09-14 | Instructions, model router, availability, budget, secrets, event bus - everything with a model call waited on these. None calls a model: under [D-01](DECISIONS.md) the host owns that |
| 2 - the agent spine | 2026-09-14 | Registry, Workforce Planning, sandbox, validation, deployment, retirement. **Workforce Planning is the agent that says no**, so it came before the agents it guards |
| 3 - the factory | 2026-09-14 | The eight of §10's hiring lifecycle, each built around what it refuses to do - in five cases the thing that would make its own numbers better. No agent approves itself ([Golden Rule 7](14-golden-rules.md)) |
| 4 - the departments | after | Each reusing the blocks above, with **Import & Migration and Standards & BIM QA last**, because their proof needs a model |

**Built is not proven.** Every block was code and offline tests on a machine with no Revit
([D-30](DECISIONS.md)): the machine gathers, a person signs.

---

## 11. Kernel & Platform — 19

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-KRN-CFG-001` | Configuration Manager | Versioned, auditable configuration. **A security boundary** | T1 | ADMIN | 1 |
| `HERON-KRN-IDN-002` | Identity Manager | Identity for every registered object | T1 | — | 1 |
| `HERON-KRN-PRM-003` | Permission Manager | Resolves permission level for an operation | T1 | ADMIN | 6 |
| `HERON-KRN-EVT-004` | Event Bus | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Internal events. Handlers notify, never perform MODIFY directly | T1 | — | — |
| `HERON-KRN-STA-005` | State Manager | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and the host runs the steps (D-01) and Heron makes one change per call; nothing imported it; its code and tests were removed (git history keeps them). Was: Task state and checkpoints | T1 | — | **6** |
| `HERON-KRN-LOG-006` | Logging / Audit Agent | Append-only structured audit, keyed by Workflow ID | T1 | — | 4 |
| `HERON-KRN-WFL-007` | Workflow Engine | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and the host runs the steps (D-01) and Heron makes one change per call; nothing imported it; its code and tests were removed (git history keeps them). Was: Ordering, retries, timeouts, rollback, checkpoints, resume. Never decides a retry itself — it asks `HERON-ORC-FAIL-004` | T1 | — | **6** |
| `HERON-KRN-CAP-008` | **Capability Registry Agent** | *"What can Heron currently do?"* Matched by capability, never agent name | T1 | — | — |
| `HERON-KRN-TOL-009` | Tool Registry Agent | Tools, schemas, declared risk levels | T1 | — | 3 |
| `HERON-KRN-MDL-010` | Model Router | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Declares reasoning intent; resolution is pluggable | T1 | — | — |
| `HERON-KRN-PRO-011` | Prompt / Instruction Registry | One versioned, testable home for all instructions | T1 | ADMIN | — |
| `HERON-KRN-TRU-019` | **Content Trust Agent** | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and the MCP server applies Golden Rule 19 in its own code; its code and tests were removed (git history keeps them). Was: Enforces [Golden Rule 19](14-golden-rules.md). Scans everything Heron **reads but does not control** — family names, parameter descriptions, model text, imported folders, community packages — for text addressed to the agent. Surfaces it to the user; never acts on it ↗ **T1 since 2026-11-21, was T2** ([row 5b-1177](fragment-issues/section-5b-rows-1176-1200.md)): it makes no model call, by design - asking a model whether untrusted text is an instruction hands the instruction to the thing it was written for (`heron_trust.py`). The owner left the tier to the session that settled the row | T1 | READ | — |
| `HERON-KRN-SEC-012` | Secret Manager | Credentials outside the workspace. Redaction on the way out | T1 | ADMIN | — |
| `HERON-KRN-DEP-013` | Dependency Graph Agent | Skills → fragments → API → runtime → packages. Makes blast radius computable | T1 | READ | — |
| `HERON-KRN-EVD-014` | Evidence Agent | Records *why* a decision was made. **No evidence, no MODIFY** | T1 | — | 6 |
| `HERON-KRN-WOP-016` | **Workflow Optimizer Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Improves *the way work is done*, not the agents doing it. Spots that a workflow always fails at the same stage, that two stages could merge, or that a step never changes the outcome ↗ | T2 | SUGGEST | — |
| `HERON-KRN-TOK-015` | **Token & Cost Budget Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: ~~Counts tokens **before** sending,~~ **Counts no tokens itself: Heron makes no model call, so spend is only what the host that made the call reports ([D-58](DECISIONS.md)). It** enforces per-request, per-session and background budgets, ~~and can force a cheaper model when a budget is tight~~ **and says when a budget is tight - choosing a cheaper model is the host's ([D-65](DECISIONS.md)); rewritten 2026-11-15, [PROPOSALS F20](PROPOSALS.md)**. Feeds the visible cost meter ↗ | T1 | — | — |
| `HERON-KRN-MAV-017` | **Model Availability & Fallback Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: ~~Is the provider actually reachable — auth, latency, context size, local or cloud. On failure, routes to the fallback~~ **Whether a provider is reachable, and the fallback when it is not, are the host's, which makes every call ([D-65](DECISIONS.md); rewritten 2026-11-15, [PROPOSALS F20](PROPOSALS.md)). It keeps the one clause D-65 leaves Heron: it reads that a result came from a fallback** **and marks the result as degraded**, so it never counts as evidence toward promotion ↗ | T1 | — | — |
| `HERON-KRN-HUM-018` | **Human Approval Agent** | Owns the one boundary Heron cannot cross alone. Asks the person, records who approved what and when, ~~scopes consent to that single action, and **never remembers it**~~ **and scopes a yes to one action, except where the owner's own settings say otherwise: with Ask to Keep off - the default - a change the switches allow is kept without a question, and with it on, the Keep box's third link keeps the rest of one job, for that chat on that model, held in memory until ten quiet minutes pass, while a publish is still asked every time. Anything a change deletes is asked whatever the switch says - a change from an unproven fragment no longer is, since [D-249](decisions/D-249.md) - and what Article 7 names still needs its own yes in the chat first** ([D-126](DECISIONS.md), [D-138](DECISIONS.md), [D-142](DECISIONS.md); rewritten 2026-11-15, [PROPOSALS F20](PROPOSALS.md)) ↗ | T1 | ADMIN | 6 |

## 12. Workspace & Folder Architecture — 12

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-WSP-ARC-001` | Workspace Architect Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Owns the physical structure | T2 | ADMIN | — |
| `HERON-WSP-CRE-002` | Folder Creation Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Creates the structure | T1 | MODIFY | — |
| `HERON-WSP-VAL-003` | Folder Validation Agent | Detects misplaced files | T1 | READ | — |
| `HERON-WSP-REP-004` | Folder Repair Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Corrects placement. Dry-run by default | T1 | MODIFY | — |
| `HERON-WSP-PLC-005` | File Placement Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and D-25: libraries are studied and re-authored, never imported; its code and tests were removed (git history keeps them). Was: Decides where a new artefact belongs | T2 | MODIFY | — |
| `HERON-WSP-TPL-006` | Template Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Workspace and project templates | T1 | MODIFY | — |
| `HERON-WSP-PTH-007` | Path Manager Agent | Product / data / derived separation enforced in code | T1 | — | 1 |
| `HERON-WSP-MIG-008` | Workspace Migration Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Schema and layout migrations. Idempotent, versioned, backed up | T1 | ADMIN | — |
| `HERON-WSP-CLN-009` | Cleanup Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Identifies unused artefacts. **Archives, never deletes** | T1 | MODIFY | — |
| `HERON-WSP-BAK-010` | Backup Agent | Backs up the data class. Not the derived index. **Built 2026-09-08** — `tools/heron-backup.py`. Written after measuring that nothing in the repository backed up anything: the audit trail is Heron's only record of what it has done and is not in git. Excludes rather than includes, so a file nobody anticipated is kept by default | T1 | — | — |
| `HERON-WSP-RST-011` | Restore Agent | Restore and rebuild. Must be tested, not merely implemented. **Built 2026-09-08**, in the same commit as the Backup Agent because docs/21 s8 calls an untested restore path a belief. `drill` does the round trip into scratch and compares content hashes both ways. Refuses without `--confirm`, refuses a backup that fails verification, and takes a safety copy of whatever it overwrites | T1 | ADMIN | — |
| `HERON-WSP-REG-012` | File Registry Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: What exists, where, and under which identity | T1 | — | — |

## 13. Naming & Taxonomy — 7

**`MET-006` folded into [`tools/check-metadata.py`](../tools/check-metadata.py) on 2026-09-16**
([D-78](DECISIONS.md), settling [F17](PROPOSALS.md)): three agents owned metadata validity across
two departments, and the third was a plain subset of the first. `tests/test_metadata_guard.py`
plants a missing field, an invalid layer and a claim on a row that does not exist, and requires the
guard to catch all three.

**This department is complete.** `NAM-GEN-001` was the last row and was blocked rather than
neglected: two documents disagreed about what a generated name is made of, and `NAM-VAL-002`
refused that one kind as `UNSTATED_CONVENTION` rather than guess, because a guess would silently
have BECOME the convention. The owner settled it on 2026-09-16 - [D-79](DECISIONS.md) - and the
shape now lives in [docs/29](29-metadata-standard.md), which already owned every other name in
this system.

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-NAM-GEN-001` | Naming Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Generates a predictable name from domain, capability, purpose, platform, component type, version. **Built 2026-09-16** - `brain/heron_naming.py`, beside the validator that checks its output with the same rule. The shape is [D-79](DECISIONS.md), settling [F15](PROPOSALS.md): six parts, version last, `mep-duct-insulation-check-revit-fitting-v1`. **The sixth part came from [docs/00c](00c-master-handover-baseline.md) s368 and this row is what was corrected**, because a part may be hyphenated the finished name cannot be split back, so `GEN-001` returns the parts it was handed and `VAL-002` says it checked the shape rather than the parts | T2 | — | — |
| `HERON-NAM-VAL-002` | Naming Validation Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Checks a name against the convention | T1 | READ | — |
| `HERON-NAM-REN-003` | Auto Rename Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Renames — **only after identity exists**, never before | T1 | MODIFY | — |
| `HERON-NAM-TAX-004` | Taxonomy Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Maintains the classification scheme | T2 | — | — |
| `HERON-NAM-KEY-005` | Keyword Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Search terms and ~~synonyms~~ **the site words a person recorded for them, each one looked up and correctable, never inferred** ([D-34](DECISIONS.md); rewritten 2026-11-15, [PROPOSALS F16](PROPOSALS.md), [F20](PROPOSALS.md)) — "duct", "ductwork", "supply air". **As built (2026-10-18):** no synonym table - [D-34](DECISIONS.md) forbids one. `heron_keywords.py` keeps words a **person** recorded as knowledge, looked up and correctable, never inferred ([PROPOSALS F16](PROPOSALS.md)) | T1 | — | — |
| `HERON-NAM-MET-006` | Metadata Agent | Metadata completeness and schema validity. **FOLDED 2026-09-16 into [`tools/check-metadata.py`](../tools/check-metadata.py) by [D-78](DECISIONS.md)** - both of the row's words are that tool's already: completeness is the five headers every artefact must declare, schema validity is the layer and the agent id being real ones. A third agent would be a third place for one rule, which is what every other finding in [F17](PROPOSALS.md)'s file is about. **The guarding half only** - nothing generates metadata | T1 | — | — |
| `HERON-NAM-REF-007` | Reference Update Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: After any rename or move: imports, references, metadata, registry, docs. **No broken references** | T1 | MODIFY | — |

## 14. GitHub — 10

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-GIT-MAIN-001` | GitHub Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Owns repository interaction | T1 | PUBLISH | — |
| `HERON-GIT-REP-002` | Repository Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Structure, remotes, settings | T1 | PUBLISH | — |
| `HERON-GIT-BRN-003` | Branch Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Branching strategy | T1 | MODIFY | — |
| `HERON-GIT-CMT-004` | Commit Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and the host writes commits; it only fed the retired release agent; its code and tests were removed (git history keeps them). Was: Stages and writes commits | T2 | MODIFY | — |
| `HERON-GIT-PR-005` | Pull Request Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Opens PRs — **explicit confirmation, every time** | T1 | PUBLISH | — |
| `HERON-GIT-ISS-006` | Issue Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Issues and triage | T1 | PUBLISH | — |
| `HERON-GIT-REL-007` | Release Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and releases are built by .github/workflows/release.yml and tools/build-release-assets.py; its code and tests were removed (git history keeps them). Was: Tags and publishes releases | T1 | PUBLISH | — |
| `HERON-GIT-VER-008` | Version Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and releases are built by .github/workflows/release.yml and tools/build-release-assets.py; its code and tests were removed (git history keeps them). Was: Semantic versioning and compatibility promises | T1 | — | — |
| `HERON-GIT-CHG-009` | Change Detection Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Detects upstream changes affecting fragments or skills | T1 | READ | — |
| `HERON-GIT-COM-010` | Community Contribution Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Prepares a submission. **Per-item human review of the actual payload** | T2 | PUBLISH | — |

## 15. Installation & Update — 13

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-INS-ORC-001` | Installation Orchestrator | Owns the install workflow | T1 | ADMIN | — |
| `HERON-INS-ENV-002` | Environment Detection Agent | Windows, Revit versions, .NET runtimes, storage, dependencies | T1 | READ | — |
| `HERON-INS-RVT-003` | Revit Installation Agent | Deploys the add-in per version, per-user, no admin rights | T1 | ADMIN | — |
| `HERON-INS-MCP-004` | MCP Installation Agent | Registers the MCP server with the host | T1 | ADMIN | — |
| `HERON-INS-DEP-005` | Dependency Agent | Checks and installs dependencies. **Confirm, never automatic** | T1 | ADMIN | — |
| `HERON-INS-CFG-006` | Configuration Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Writes initial configuration | T1 | ADMIN | — |
| `HERON-INS-BRN-007` | Brain Initialization Agent | Initialises knowledge stores | T1 | ADMIN | — |
| `HERON-INS-RAG-008` | RAG Initialization Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Creates vector store, indexes, embedding config | T1 | ADMIN | — |
| `HERON-INS-HLT-009` | Health Check Agent | Verifies the install end to end | T1 | READ | — |
| `HERON-INS-PKG-012` | **Package Manager Agent** | Optional Heron capabilities — skill packs, Revit tool packs, additional providers. Resolves dependencies, checks compatibility, installs, registers, and can uninstall cleanly. Named in ~~Part 4's mandatory list~~ **Part 1** - its platform list ([§7](00-master-specification.md)) and its Package System (§61) - and in Part 3's platform components ([00c §4](00c-master-handover-baseline.md)), and previously unowned ↗. Part 4's mandatory list does not name it. **Built by the installer** (`platform/Heron.Installer/`, `platform/heron-products.json`), which holds Heron's own products only; the resolver for packages from outside, `heron_packages.py`, was retired on 2026-12-22 by [D-251](decisions/D-251.md), as nothing called it | T1 | ADMIN | — |
| `HERON-INS-SUP-013` | **Supply Chain Security Agent** | Anything arriving from outside: verify source, package identity and version, scan dependencies, check hashes and signatures, detect modification. **The highest-severity surface in the platform** once packages can install themselves ↗ | T2 | ADMIN | — |
| `HERON-INS-EXT-011` | **External Tool Manager** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Optional tooling — AI CLIs, development utilities, additional MCP servers. Detect, check compatibility, **ask permission**, install, configure, verify, register. Never silent ↗ | T1 | ADMIN | — |
| `HERON-INS-ONB-010` | First-Run Onboarding Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Guides the user once, then gets out of the way | T2 | READ | — |

## 16. Operations, Health & Resilience — 12

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-OPS-SCH-001` | Background Scheduler Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: P0–P6 priority. User work always wins | T1 | — | — |
| `HERON-OPS-QUE-002` | Queue Manager | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Background work queue | T1 | — | — |
| `HERON-OPS-RES-003` | Resource Manager | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: CPU, RAM, disk, AI spend, **Revit responsiveness**. Pauses background work | T1 | — | — |
| `HERON-OPS-HLT-004` | Platform Health Agent | HEALTHY / WARNING / DEGRADED / FAILED across every component | T1 | READ | 3 |
| `HERON-OPS-DIA-005` | Self-Diagnostics Agent | *"Diagnose Heron"* — one clean report. **Built 2026-09-07** — `mcp/server/heron_diagnose.py`, served as `heron_diagnose`. It COMPOSES rather than reimplements: `heron_health` for the live picture, the brain seam for the knowledge layer, the Compatibility Matrix for releases, the Capability Gap report for history. Its contract is that it never raises — the first test written against it broke every probe in turn and got an exception each time, so the guard moved to the one place every probe passes through | T1 | READ | — |
| `HERON-OPS-HEA-006` | Self-Healing Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Repairs **derived** state freely; proposes everything else | T1 | MODIFY | — |
| `HERON-OPS-STP-007` | **Emergency Stop Agent** | Global halt. Sticky until Revit restarts. The ribbon button was removed on 2026-09-06 ([D-46](DECISIONS.md)); **since 2026-10-17 its trigger is the bridge's `stop` operation**, which also stops a fragment already running, rolled back, through the run clock ([D-129](DECISIONS.md)). Nothing over the bridge resumes it ↗ | T1 | READ | **6** |
| `HERON-OPS-SHD-012` | **Shadow Execution Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: The harness, not the teacher. Runs a candidate **in parallel** with the production one, captures both results, ~~and guarantees the candidate can modify nothing~~ **and promises no containment: nothing in Heron contains a running agent, so a candidate is watched, not contained ([D-84](DECISIONS.md); rewritten 2026-11-15, [PROPOSALS F20](PROPOSALS.md))**. Works for fragments and workflows, not only agents ↗. **As built (2026-10-18):** `heron_shadow.py` gives no such guarantee, because nothing in Heron contains a running agent ([D-84](DECISIONS.md)): it starts no process, runs neither side, refuses a shadow run whose constraints nothing enforces, and keeps a disagreement log rather than an agreement rate ([D-39](DECISIONS.md)) | T1 | READ | — |
| `HERON-OPS-SAF-008` | Safe Mode Agent | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Disables recent components, returns to last-known-good | T1 | ADMIN | — |
| `HERON-OPS-FLG-009` | Feature Flag Agent | Flags for staged rollout and shadow running | T1 | ADMIN | — |
| `HERON-OPS-UPD-010` | Update Agent | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and the installer's own update check (platform/Heron.Installer) is what runs; its code and tests were removed (git history keeps them). Was: Detects, downloads, migrates, validates, **rolls back** | T1 | ADMIN | — |
| `HERON-OPS-OBS-011` | Observability Agent | **RETIRED 2026-11-24 by [D-200](decisions/D-200.md)** - built, but nothing in Heron called it; the latency half is measured by `tools/measure-brain.py` and `heron_gaps.py`, as the row says; its code and tests were removed (git history keeps them). Was: **Latency, and the share of requests answered with no thinking at all.** Corrected 2026-09-09 ([D-58](DECISIONS.md)): this row used to read *"latency, token usage, model calls per request, cost per request"* and three of those four are things Heron cannot see — [D-01](DECISIONS.md) puts every model call in the host, and `heron_embed` runs locally with no tokens and no cost. **Token usage and cost per request are host-provided**, like the four orchestrator agents. **Model calls per request is replaced** by the number Heron can see and that [19 §5](19-context-and-cost.md) actually cares about: how often the cache or identity route answered, so no model was needed. The latency half is measured today by [`tools/measure-brain.py`](../tools/measure-brain.py) for the brain and `heron_gaps.py` for the Revit side | T1 | READ | — |

## 17. Documentation — 9

**Four of these were settled without writing an agent.** [F23](PROPOSALS.md) found that two had no
input yet and two would be a second place for one rule; [D-77](DECISIONS.md) deferred the first pair
and folded the second into [`tools/check-docs.py`](../tools/check-docs.py). The fold is the
**guarding** half only - nothing generates a README or an architecture doc, and nothing is scheduled
to. `tests/test_docs_guard.py` plants an error in each place those rows name and requires the guard
to find it, because a row closed by writing no code is exactly the kind of claim this repository
keeps discovering it believed.

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-DOC-API-001` | API Documentation Agent | Generated from tool schemas. **Built 2026-09-15** — `tools/generate-api-docs.py`. A Heron tool's schema is the decorated function's signature, so it **parses rather than imports** and works on a checkout with no MCP SDK. It names every **parameter no docstring explains**: two were, out of eighteen tools that all have docstrings | T1 | — | — |
| `HERON-DOC-AGT-002` | Agent Documentation Agent | Generated from the agent registry | T1 | — | — |
| `HERON-DOC-SKL-003` | Skill Documentation Agent | Generated from skill metadata. **Built 2026-09-15** — `tools/generate-skill-catalog.py`, the parallel to the fragment catalogue one layer up. Every skill with the words somebody actually says to reach it, and an **effective status**: the lowest rung on [09](09-skills-and-fragments.md)'s ladder among the fragments serving it. A card can say anything; the chain underneath is the fact. Reachability is per Revit release, never overall | T1 | — | — |
| `HERON-DOC-FRG-004` | Fragment Documentation Agent | Generated from fragment metadata. **Built 2026-09-08** — `tools/generate-fragment-catalog.py`, the parallel to the agent map one layer up. Every fragment on one searchable page, including whether its declared negative case can actually be run. It reported 0 stranded cases on its first run against a library holding 18, which is why a generator acquired a test | T1 | — | — |
| `HERON-DOC-REL-005` | Release Notes Agent | Release Notes Agent — structured notes per release. **DEFERRED 2026-09-16 by [D-77](DECISIONS.md)**: there are no releases, so it would be built against an imagined shape. **Unblocked by the first RELEASE tag** — that word is load-bearing, because on 2026-09-17 `git tag` returned two working-tree safety markers and the trigger as written had already fired on them. **As built (2026-10-18): the first release tag exists** - [`v0.1.0`](https://github.com/Ajmalpshaik/Heron-AI/releases/tag/v0.1.0), published 2026-10-08, its notes written from the template in [`release.yml`](../.github/workflows/release.yml) - so the trigger above has fired; the row stays deferred until D-77 is revisited, which is the owner's | T2 | — | — |
| `HERON-DOC-ARC-006` | Architecture Documentation Agent | Keeps architecture docs in step with the registries. **FOLDED 2026-09-16 into [`tools/check-docs.py`](../tools/check-docs.py) by [D-77](DECISIONS.md)** - that tool sweeps every markdown file in the repository (its first section prints how many), recomputes every count claim against its derived source and resolves every internal link. **The guarding half only**: it checks the architecture docs are true, and writes none of them. Proved by planting a dead anchor in [`docs/06`](06-heron-platform.md) and requiring it to be caught | T2 | — | — |
| `HERON-DOC-RDM-007` | README Agent | Keeps the README current. **FOLDED 2026-09-16 into [`tools/check-docs.py`](../tools/check-docs.py) by [D-77](DECISIONS.md)** - that tool reads `README.md` by name in four sections and enforces its counts against their derived source; its own comments record three occasions when the README was wrong and this is why it is not now. **The guarding half only**: nothing writes the README. Proved by planting a false count in it and requiring the guard to fail | T2 | — | — |
| `HERON-DOC-VAL-009` | **Documentation Validation Agent** | Do the documents match reality. Recomputes every stated count from its source, checks every internal link resolves, flags any figure asserted rather than derived ↗. **Since [D-77](DECISIONS.md) it also carries `ARC-006` and `RDM-007`.** A dead link had been FOUND and not failed on since 2026-08-31; wiring section 1 to the exit code that day turned up three, one of them a `D-30` anchor linked correctly ten times and wrongly once | T1 | READ | — |
| `HERON-DOC-CHG-008` | Change Log Agent | Added / Improved / Fixed / Deprecated per version. **DEFERRED 2026-09-16 by [D-77](DECISIONS.md)** - that day 683 files carried `Heron-Since: 0.1.0` and there was **one version**, so a change log would be a single section listing all of them: true and useless. **A second problem outlives the first**: `Fixed` and `Improved` cannot be told apart from a diff, and the only mechanical route is a word list over commit subjects, which is the synonym table [D-34](DECISIONS.md) refuses. Whoever builds this after the first tag needs a commit convention or the host under [D-01](DECISIONS.md) | T1 | — | — |

---

## Summary

| Department | Agents | T1 | T2 | T3 |
|---|---|---|---|---|
| Orchestration & Communication | 6 | 1 | 4 | 1 |
| Revit Engineering | 36 | 34 | 2 | 0 |
| **MEP Design Engineering** | **2** | 2 | 0 | 0 |
| MCP / Bridge | 12 | 12 | 0 | 0 |
| Session & Bridge Management | 5 | 5 | 0 | 0 |
| Knowledge & RAG | 17 | 11 | 4 | 2 |
| Fragment Lifecycle | 9 | 3 | 2 | 4 |
| **User & Personalization** | **3** | 2 | 1 | 0 |
| **Learning & Self-Growth** | **4** | 2 | 1 | 1 |
| **Skill Lifecycle** | **6** | 1 | 3 | 2 |
| Import & Migration | 14 | 7 | 4 | 3 |
| Standards & BIM QA | 14 | 1 | 12 | 1 |
| Development | 21 | 11 | 7 | 3 |
| Agent Lifecycle & HR | 17 | 6 | 8 | 3 |
| Kernel & Platform | 19 | 18 | 1 | 0 |
| Workspace & Folder Architecture | 12 | 10 | 2 | 0 |
| Naming & Taxonomy | 7 | 5 | 2 | 0 |
| GitHub | 10 | 8 | 2 | 0 |
| Installation & Update | 13 | 11 | 2 | 0 |
| Operations, Health & Resilience | 12 | 12 | 0 | 0 |
| Documentation | 9 | 6 | 3 | 0 |
| **Reporting & Output** | **4** | 3 | 1 | 0 |
| **Total** | **252** | **171** | **61** | **20** |

> ### Some of these need no building, and that is not the same as missing
>
> **The host provides the rows named below**, and this table counts them like any other row because they
> are part of the architecture — something *does* orchestrate, classify intent and write the reply.
> It is simply not a file in this repository.
>
> | department | the host's rows |
> |---|---|
> | Orchestration & Communication | Orchestrator, Intent, Persona, User Result |
> | Development | Requirement, Planning, Architecture, Code Generation, Revit API Domain |
>
> Every one is language and judgement work that Claude Code is already doing by the time it reads the
> request. Building them inside Heron would mean writing a worse copy of the thing that is already
> reading it. Decided as [D-01](DECISIONS.md) and settled again as [D-80](DECISIONS.md), which the
> owner raised himself in one sentence: *"you are its self the ai and thru ai we are acessing the
> heron so this ai can do this work am i right"*. He was.
>
> **They stay in the register rather than being deleted**, and the reason is recorded rather than
> assumed: `tools/agent-count.py` keeps HOST as a state of its own precisely because *"collapsing HOST into
> LEFT produces a to-do list with four items on it that will never be done — which is how this
> repository's own build-state page came to recommend building the Orchestrator."* Removing the rows
> is the same failure one step further on: the next reader finds nothing that orchestrates and builds
> one. `agent-count.py` also refuses a host exemption naming an agent the registry does not carry, so
> the two must agree.
>
> **Read the build state from `python tools/agent-count.py`**, never from this table. It reports BUILT,
> HOST, DEFER and LEFT in separate columns - HOST is where the count of these rows is printed - and only
> LEFT is work.


**[NOTE]** The distribution is the point. **171 of 252 agents never call a model** — they are ordinary
classes with a method or two. Of the rest, 61 make one scoped call and 20 run a real agentic loop.

Read that way, the platform is a normal application with about 171 services, 61 narrow model calls, and
20 genuine agentic workflows. That is a tractable system, not an intimidating one.

**Phase 0 and Phase 1 need 49 of these** — the ones carrying a step number in the tables above.
See [08](08-agent-catalog.md) and [27](27-build-order.md).

> **Correction, 2026-08-27:** this line said *"about 20"*, and [08](08-agent-catalog.md) said *"45 …
> the other 175"*. Counting the rows gives **46** (11 · 2 · 7 · 9 · 6 · 14 across steps 1–6), leaving
> **201**. Three wrong numbers about the same set, in two documents, none of them derived from the
> rows they describe. `tools/check-metadata.py` now counts the rows and fails if a sentence here
> disagrees, which is the only reason to trust the figure above over the three it replaces.

---

## Completeness audit

**[NOTE]** Run 2026-08-27. Method: take every capability named in the four specification parts, the
field notes and the Golden Rules, and check that **some agent owns it**. A requirement with no owner is
a gap; an agent with no requirement is bloat.

**Five gaps found and closed** — each traceable to a specific requirement that had no owner:

| Requirement | Source | Was owned by | Now |
|---|---|---|---|
| Unit convention, feet vs millimetres | [04 §6a](04-heron-mcp.md) | nobody | `Unit Conversion Agent` |
| *"Undo everything Heron did today"* | [PROPOSALS B3](PROPOSALS.md) | nobody — Transaction Safety owns one operation, not a session | `Session Rollback Agent` |
| No text Heron reads may raise its permission | [Golden Rule 19](14-golden-rules.md) | the rule existed; nothing detected an attempt | `Content Trust Agent` |
| Package manager | [Part 1 §7 and §61](00-master-specification.md) - this cell said Part 4's mandatory list until 2026-10-18, and that list does not name it | nobody | `Package Manager Agent` |
| Supply-chain security | [Part 4 §43](00d-additional-requirements.md) | nobody | `Supply Chain Security Agent` |

**Deliberately still unowned**, and correctly so:

| Requirement | Why no agent yet |
|---|---|
| Marketplace | Explicitly deferred ([ROADMAP](ROADMAP.md) Phase 7) until licensing and liability are settled. `Community Contribution` covers submission |
| AutoCAD / Navisworks / IFC / Rhino adapters | Deferred until Revit works properly. The Capability Registry is what will make them additive |
| Localization | Open question [Q-17](OPEN-QUESTIONS.md). English only until answered |
| Multi-user server, admin enforcement | [Q-32](OPEN-QUESTIONS.md) — company knowledge as a shared repository, not a server |

**Coverage as it stands:** every capability named in the specifications, every Golden Rule that can have
an enforcer, and every finding from the field notes now has exactly one owning agent — and every
creating agent has a named validator.

The registry is **complete against what has been specified.** It will grow again, but from the
Capability Gap report reading real usage — not from another pass through the documents.

---

## Every creator has a named validator

**[NOTE]** Added 2026-08-27 at the owner's instruction: *whatever the AI creates, there must be a
checking and validating agent for it.*

This is [Golden Rule 7](14-golden-rules.md) — *one agent creates, another validates* — made auditable.
The rule is only real if the pairing can be **checked**, so the pairs are listed. A creating agent with
no named validator is a defect in this registry, not an acceptable state.

| What is created | Created by | Validated by |
|---|---|---|
| Code | `Code Generation` | `Code Review` + `Security Review` + `Unit/Integration/Revit Test` + `QA` |
| A fragment | `Fragment Creation` | `Fragment Validation` |
| A changed fragment | `Fragment Update` | `Fragment Validation` + `Regression Testing` |
| A skill | `Skill Creation` | `Skill Validation` |
| A composed skill | `Skill Composition` | `Skill Validation` *(acyclic graph, risk propagation)* |
| An agent | `Agent Builder` | `Agent Validation` — **never the builder** |
| A project / build config | `.NET Project Creation` | `Build` + `Unit Test` |
| A migrated import | `Migration` | `Validation` *(Import)* |
| A folder structure | `Folder Creation` | `Folder Validation` |
| A name | `Naming` | `Naming Validation` + `Reference Update` |
| Knowledge structure | `Knowledge Evolution` | `Knowledge Validation` |
| **A report** | `Report Composition` + `Report Rendering` | **`Report Validation`** *(is it right)* + `Report Redaction` *(may it leave)* |
| **Documentation** | the other Documentation agents | **`Documentation Validation`** |
| **An inferred standard** | `Reference Model Profiler` | **`Profile Validation`** |
| A workflow change | `Workflow Optimizer` | `Experiment` *(is the new shape actually better)* |
| An experiment verdict | `Experiment` | **a human** — see below |

### The three that were missing, and why they matter

- **Report Validation.** `Report Redaction` gated whether a report may *leave*; nothing checked whether
  it was *true*. A report stating 47 failures when there are 52 is worse than no report, because it
  will be acted on and it looks authoritative.
- **Documentation Validation.** Documentation is generated from the registries, so when generation
  drifts, the documents lie confidently. **This page proved it:** it asserted 166 agents while its own
  departments summed to 196. Nothing would have caught that except a person adding up columns by hand.
  Recomputing every stated figure from its source is exactly this agent's job.
- **Profile Validation.** A standard inferred from a reference model is a **hypothesis**, not a
  standard. Without a validator, one project's mistake becomes the company rule.

### Where the chain stops

Validation cannot recurse forever — something must eventually be trusted. Two rules end it:

1. **A validator is never the creator.** That single constraint provides most of the value, at one hop.
2. **The chain terminates at a human**, at exactly one point: the `PROVEN → PRODUCTION` transition
   ([Golden Rule 6](14-golden-rules.md), [13](14-golden-rules.md)). Everything below that may be
   machine-validated; nothing becomes trusted-by-default without a person.

That is why no validator has a validator. The last check is a signature.

---

## Seniority — worker, pro, manager, scientist

**[NOTE]** Added 2026-08-27. The owner asked about *researcher, scientist, manager, worker, pro* agents.

Four of those five already exist — **as the tier system**, arrived at from the cost side rather than the
company side. Two independent routes reaching the same structure is a good sign, and the right response
is to **map the metaphor onto the existing vocabulary, not to add a second one**. Two names for one
concept is precisely the six-competing-vocabularies problem that
[24 — The Unified Trust Model](24-trust-model.md) exists to undo.

| Company role | Heron | Count | What it means in practice |
|---|---|---|---|
| **Worker** | **T1** — deterministic service | 171 | Does one job, the same way every time. No judgement, no model call, no cost |
| **Pro / skilled** | **T2** — one scoped model call | 61 | One judgement over ambiguous input, then out of the way |
| **Senior / lead** | **T3** — agentic loop | 20 | Owns a hard problem end to end, decides its own steps |
| **Manager** | **Orchestrator** + **Workflow Engine** | 2 | Decides *what* happens and ensures it *happens correctly*. Deliberately **not** one manager per department — [Part 2 §83](00b-master-specification-agent-os.md) forbids the extra hops |
| **Researcher** | `Research Agent` | 1 | Finds out what is already known. Everything it returns carries a citation |
| **Scientist** | `Experiment Agent` | 1 | Finds out what **nobody** knows yet — designs a comparison and reports a verdict with evidence |

### Why researcher and scientist are two agents, not one

The [split test](#when-to-split-an-agent-and-when-not-to) separates them cleanly, and the distinction is
real:

- **Research** answers *"what is already known?"* It retrieves — from documentation, standards, prior
  art, the knowledge base. Its failure mode is a **wrong citation**.
- **Experiment** answers *"which of these is actually better?"* It compares — two fragments, two
  approaches, before and after. Its failure mode is a **wrong conclusion**, which is worse, because it
  gets acted on.

Different tier (T2 vs T3), different failure mode, different consumers — Research serves the Brain,
Experiment serves Fragment Evolution and Agent Optimizer, which have no other way to answer *"is this
change worth keeping?"*

### Why there is no separate manager layer

A department head per department would add a hop to every request, for coordination the Orchestrator and
Workflow Engine already provide. [Part 2 §83](00b-master-specification-agent-os.md) is explicit:

> *ONE USER REQUEST → ONE ORCHESTRATED WORKFLOW → ONLY REQUIRED AGENTS*

Middle management is the thing that rule exists to prevent. If the Orchestrator ever becomes the
bottleneck the field notes predict, the fix is the **Capability Registry** doing more of the routing —
not a layer of managers between it and the work.

---

## When to split an agent, and when not to

**[NOTE]** Added 2026-08-27 after a good question: *should every kind of work get its own agent —
checking, updating, creating, all separate?*

Mostly yes, and the `.NET Agent` above was split into three for exactly that reason. But "separate verb,
separate agent" taken to its limit produces thousands of agents and a system nobody can hold in their
head. [Golden Rule 2](14-golden-rules.md) pulls one way; over-decomposition
([09 §6](09-skills-and-fragments.md)) pulls the other.

**Split when any of these differ. Do not split when none of them do:**

| Test | Why it matters |
|---|---|
| **Risk level** | Checking is `READ`; updating is `MODIFY`. One permission gate cannot serve both honestly — that alone justifies a split |
| **Consumers** | Compatibility checking is called constantly; project creation runs during scaffolding only. Different callers, different lifetimes |
| **Failure mode** | A wrong check gives a wrong answer. A wrong update breaks the build. They fail differently and are tested differently |
| **Tier** | If one half needs a model call and the other does not, splitting removes cost from the common path ([02 §6](02-architecture-overview.md)) |
| **Lifecycle** | If one half changes every Revit release and the other never changes, they should version independently |

**The .NET split passes on four of five** — risk, consumers, failure mode and lifecycle. That is why it
was done.

**A counter-example, so the rule has teeth:** `C# Agent`, `.NET Compatibility Check Agent` and
`Revit API Domain Agent` are all *"know a technical domain, answer questions about it."* Same risk, same
consumers, same tier, same failure mode. Those are marked as merge candidates
([08](08-agent-catalog.md)), not split further.

> **The list grows from real gaps, not from grammar.** A new agent should be traceable to something that
> was needed and had no owner — which is what the [Capability Gap Agent](#10-agent-lifecycle--hr--17)
> exists to detect.

---

## 17a. Reporting & Output — 4 *(new department)*

**[NOTE]** Added 2026-08-27 from a good question: *does producing a visual report need its own agent?*

Yes, and nothing covered it. The Documentation department documents **Heron itself**; nothing produced
output about **the user's model**. A standards check with 47 failures, a clash report, a model health
baseline or a *"what did Heron change?"* summary are all far more useful as a page than a paragraph.

**And a report is an egress surface.** A page carrying model data can leave the machine — which makes
this a [Golden Rule 12](14-golden-rules.md) concern, not a presentation concern. That is why redaction
is a separate agent with its own gate rather than a step inside rendering.

| ID | Agent | Does | Tier | Risk | Step |
|---|---|---|---|---|---|
| `HERON-RPT-CMP-001` | **Report Composition Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Decides *what goes in* and at what depth ~~for this reader — a modeller wants the 47 failures, a BIM manager wants the trend~~ **for this request** ([D-27](DECISIONS.md); rewritten 2026-11-15, [PROPOSALS F19](PROPOSALS.md)). Judgement, so a model call ↗. **As built (2026-10-18):** `heron_compose.py` follows [D-27](DECISIONS.md) instead - the shape of the answer comes from the shape of the **request** (a count, a breakdown, a narrowed set, a finished job, a comparison), not from the reader, and it calls no model ([PROPOSALS F19](PROPOSALS.md)). ~~The tier in this row is the register's, and changing it is the owner's~~ **T1 since 2026-11-21, was T2** ([row 5b-1177](fragment-issues/section-5b-rows-1176-1200.md)): it calls no model - the answer's shape comes from a table of request shapes (D-27). The owner left the tier to the session that settled the row | T1 | READ | — |
| `HERON-RPT-RND-002` | **Report Rendering Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Deterministic templates → page, PDF, schedule, CSV, image. **No model call** — data in, document out, same input same output ↗ | T1 | READ | — |
| `HERON-RPT-VAL-004` | **Report Validation Agent** | **RETIRED 2026-11-24 by [D-198](decisions/D-198.md)** - built, but nothing in Heron called it; its code and tests were removed (git history keeps them). Was: Does the report say what the data says. Counts match the query, nothing dropped silently, every figure traceable to its source. A report claiming 47 failures when there are 52 is worse than no report ↗ | T2 | READ | — |
| `HERON-RPT-RED-003` | **Report Redaction & Release Agent** | **RETIRED 2026-11-24 by [D-199](decisions/D-199.md)** - built, but nothing in Heron called it, and no report export called it; its code and tests were removed (git history keeps them). Was: The gate before a report can be shared or leave the machine. ~~Strips project identifiers,~~ **Strips nothing: project names, file names, content names and element data are fine in the conversation, and what [D-26](DECISIONS.md) keeps on the machine is the Revit files themselves - models, families, templates - which a report is refused for carrying, as it is for a credential (rewritten 2026-11-15, [PROPOSALS F20](PROPOSALS.md)). It** enforces scope, blocks confidential-project egress. **A report is an egress surface** ↗. **As built (2026-10-18):** it strips nothing - [D-26](DECISIONS.md) puts project names among what is fine in the conversation - and **refuses** instead: a Revit file attached, a credential in the text, more than one project, or a project that has not said it may leave (`heron_release.py`, [PROPOSALS F20](PROPOSALS.md)) | T1 | PUBLISH | — |

**Why three and not one** — the [split test](#when-to-split-an-agent-and-when-not-to), applied:

| Test | Result |
|---|---|
| **Risk** | Composition and rendering are `READ`. Redaction is a `PUBLISH` gate. **Differs** |
| **Tier** | Composition is judgement (T2). Rendering is templates (T1). **Differs** — and keeping rendering deterministic removes a model call from every report |
| **Failure mode** | Bad composition = wrong content. Bad rendering = broken page. Bad redaction = **client data leaves the building**. **Differs, severely** |
| **Consumers** | Rendering is reused by exports and documentation. Redaction is reused by the GitHub and Community agents. **Differs** |

Four of five. The split holds.

### On a separate "show widget" agent — **not required**

**[NOTE]** The same test says no, and it is worth recording why so it is not revisited.

An inline widget — a preview panel, a picker, a progress display — is the *same work* as a report at a
different size. Same risk, same consumers, same tier, same failure mode as rendering. The only distinct
decision is *"should this be shown visually or said in a sentence?"* — and that is presentation, which
~~already belongs to the **Communication / Persona Agent** (`HERON-ORC-PER-003`)~~ **is the host's, with
the answer's shape read from the request's ([D-27](DECISIONS.md)); `HERON-ORC-PER-003` is retired
([PROPOSALS F19](PROPOSALS.md), 2026-11-15)**.

Adding a widget agent would create exactly the near-duplicate the Fragment Merge Agent exists to
prevent. ~~The Persona Agent decides the format;~~ **The request's shape decides the format;** the
Rendering Agent produces it.

---

## Maintaining this list

This is a **document today and a generated artefact later**. Once the Agent Registry
([`HERON-AHR-REG-008`](#10-agent-lifecycle--hr--17)) exists, this page should be produced from it by the
Agent Documentation Agent rather than hand-maintained — otherwise it drifts within weeks
([06 §12](06-heron-platform.md)).

Entries marked **↗** have responsibilities written during review rather than quoted from a
specification. They are proposals and should be confirmed as each agent is built.

> **As built (2026-10-18):** the Agent Registry Agent is built - [`brain/heron_agents.py`](../brain/heron_agents.py)
> carries `HERON-AHR-REG-008` and assembles each agent's record from where it is already written - but
> this page is not generated from it: its rows are still written by hand. Its totals are recomputed from
> those rows by `python tools/recount-agent-registry.py`, and `python tools/agent-count.py` reads it
> against every source file's `Heron-Agent` header and exits 1 when the two disagree.
