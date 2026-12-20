# 40 — Heron Companion: a window beside the chat that shows what Heron does and lets you edit a table

> **Status now: BUILT, NOT PROVEN - Phases 1, 2 and 3 are in the code, allowed by [D-108](decisions/D-108.md)
> and [D-109](decisions/D-109.md), with five panels added since: Loads (§21.5), Sprinkler Hydraulic
> Calculation (§21.7), Sprinkler Layout (§21.8), the Model Dashboard (§21.10) and the QA Checklist
> (§21.22). What was built, and how it differs from the design below, is §21. The paragraph that
> follows is the status this document was written with.**
>
> **What has run in Revit**, all of it Revit 2024: NEEDS-CHECKING [group BK](needs-checking/group-bk.md)
> row BK6 (BK1 and BK2's positive halves, on *Project1*) and row BK13 (BK10 and BK11 PASSED, on a test
> copy of *heron ai bulding*); §21.4's two Load buttons on 2026-09-30, with one fault left open; and the
> Loads panel in [Group CC](needs-checking/group-cc.md) on 2026-10-06. **Still NOT RUN:** BK7, BK8, BK9,
> BK12, BK11's stale-row negative, both Sprinkler panels, the Model Dashboard past its first opening
> (JT22, PART, Revit 2024, 2026-11-01 - [group JT](needs-checking/group-jt.md); its buttons, and version 3
> of its 3D read in [group JU](needs-checking/group-ju.md), are owed), the QA Checklist
> ([group MV](needs-checking/group-mv.md)), and the Companion button on the code of
> [D-136](decisions/D-136.md) - BK14, which FAILED on 2026-10-18 on D-135's code (§21.8).
>
> **Status when written: A DESIGN, NOT A DECISION. Nothing here is built.** Written 2026-09-29 as Phase 0 of the
> owner's Companion request. No decision number has been spent on it — the decision it needs is drafted
> in §19 and is filed only on the owner's word, the way [36](36-remembering-between-steps.md) was.
> **Phase 1 does not start until the owner has answered the questions in §18**, because §2 lists
> places where the request and Heron's own rules disagree, and those are the owner's to settle, not this
> document's.
>
> **Since then - read §21 first.** Question 1 was answered yes on 2026-09-29 and filed as
> [D-108](decisions/D-108.md). Every other question was answered the same day, and the owner narrowed
> what the tables are for - §21.1. What was then built is §21.2 and §21.3.
>
> **Since 2026-12-20 ([D-249](decisions/D-249.md), after [D-246](decisions/D-246.md)) no Apply is refused for want of a
> proof.** A fragment's status is a label and gates nothing: a DRAFT writer's change runs through
> `revit_change`'s body and is kept exactly as a PROVEN one's, asked Keep or Discard only while *Ask to
> Keep* is on, and an unproven `PUBLISH` or `ADMIN` one runs when its switch is on. The two notes below
> are how it stood under D-117, kept as history.
>
> **Checked 2026-10-18 - two of the page's writes were refused that day, before anything reached Revit
> (§21.9).** The Table's Apply and the Loads panel's Finalize write through `SET_PARAMETER_VALUES_BY_ID`,
> which went to version 3 and back to DRAFT on 2026-10-17 (#583; its proof was owed in
> [group FE](needs-checking/group-fe.md)), and Finalize's diffusers through `SET_AIR_TERMINAL_FLOW`, DRAFT
> that day; `revit_change`, whose body every Apply uses, keeps a change only from a PROVEN fragment since
> [D-117](decisions/D-117.md). The Sprinkler Layout's Apply (`PLACE_FAMILY_INSTANCES`) was not
> affected. Nothing above about what HAS run changes: those runs were before 2026-10-17.
>
> **Read again 2026-11-11, in a cloud container - both proofs are signed, and neither write has been run
> from the page since.** Both cards' `heron-status` lines read PROVEN and `python tools/check-signatures.py`
> lists neither as stale, so D-117 no longer refuses the two writes
> ([row 5b-1129](fragment-issues/section-5b-rows-1126-1150.md)). That is a refusal gone, not a run: NOT RUN.
> Whether a writer is PROVEN today is on its card - read it there, never here.

---

## At a glance

**How the page works.** Each chat's MCP server serves the page on `127.0.0.1`, from `mcp/companion/`. The
add-in writes a small live file - which Revit, which model, which view - and the page reads it, never the
pipe. Anything the page changes in the model goes through `revit_change`'s own body. The **Companion**
button on the ribbon serves nothing: it reads the note a chat left and opens that address
([D-109](decisions/D-109.md)).

```mermaid
flowchart TD
    U(["<b>Modeller</b><br/>a browser on this PC"])
    CC["<b>Claude Code</b><br/>one chat"]
    MS["<b>Heron MCP server</b> · Python<br/>one per chat<br/>serves the page · mcp/companion/"]
    BR["<b>Heron Brain</b><br/>every number, colour and question"]
    CP["<b>Companion page</b><br/>127.0.0.1 · a port Windows picks<br/>panels and tables"]
    NOTE[("<b>Note for the button</b><br/>%TEMP%\Heron\companion<br/>D-135, D-136")]
    LIVE[("<b>Live file</b><br/>%LOCALAPPDATA%\Heron\live<br/>Revit · model · view")]
    BTN["<b>Companion button</b><br/>Heron tab · D-109"]
    AD["<b>Heron add-in</b> · C#<br/>the gate · HeronLiveState"]
    RV["<b>Revit model</b>"]

    CC ==>|MCP| MS
    MS <-->|hooks| BR
    U <==>|reads · edits · Apply| CP
    CP ==>|"/api · cookie + header"| MS
    MS ==>|"Apply · Finalize · Place<br/>revit_change's own body"| AD
    AD ==>|one named undo entry| RV
    AD -.->|writes when something changes| LIVE
    LIVE -.->|read · never the pipe| MS
    MS -.->|the keeper refreshes it| NOTE
    NOTE -.->|read| BTN
    BTN -.->|opens the address only| CP

    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef host fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef brain fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:1.5px,color:#F7F5F2
    classDef plat fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10,stroke-dasharray:4 3
    class U,NOTE,LIVE user
    class CC host
    class MS,BR brain
    class AD,BTN addin
    class RV revit
    class CP plat
```

**Built, not proven.** Solid arrows carry a change; dotted ones only show or find something. Every write
from the page meets what a chat's change meets: the Changes switch, the pinned model, one named undo
entry, and Revit's Keep or Discard box while *Ask to Keep* is on ([D-126](decisions/D-126.md),
[D-138](decisions/D-138.md)). What has run is in [group BK](needs-checking/group-bk.md) and the table below;
the Companion button FAILED in Revit on D-135's code and D-136's fix is NOT RUN (BK14,
[HF4](needs-checking/group-hf.md)). Checked against `mcp/companion/heron_companion.py` (`live_dir`,
`companion_dir`, `keep`), `HeronCompanionCommands.cs` and `_apply_change`, `_apply_table`,
`_loads_finalize` and `_sprinkler_layout_place` in `mcp/server/heron_mcp_server.py`.

<details>
<summary>Same thing as plain text</summary>

```text
Claude Code (one chat)
   |  MCP
Heron MCP server (Python, one per chat)  <-> Heron Brain: every number, colour, question
   |  serves the page on 127.0.0.1, a port Windows picks  (mcp/companion/)
   |  the keeper refreshes a note:  %TEMP%\Heron\companion  (D-135, D-136)
   |
Companion page (the modeller's browser)
   |  /api, with the cookie and the custom header
   |  Apply / Finalize / Place  ->  revit_change's own body  ->  Heron add-in (the gate)
   |                                                             -> Revit model, one named undo entry
   |
Live file  %LOCALAPPDATA%\Heron\live   written by the add-in when the model or view changes;
                                       read by the MCP server, never through the pipe
Companion button (Heron tab, D-109)    reads the note, opens the address - serves nothing
```

</details>

**The page's panels, and where each stands** - read on 2026-10-18 from `static/index.html`,
`heron_tools.COMPANION_ACTIONS` and the NEEDS-CHECKING groups named:

| Panel | Opened by | What it does | Changes the model? | Has it run in Revit? |
|---|---|---|---|---|
| **Revit** strip | always shown, from the live file | which Revit, model and view are in front | No - reads a file | BK1's positive half PASSED (BK6, *Project1*, Revit 2024, 2026-09-29); its negative is owed |
| **HVAC Load Calculation** ([44](44-building-loads-from-the-model.md)) | `revit_building_loads` | each Space's cooling and heating load, the model's checks, a 3D view of the faces; Recalculate, The take-off is right, Report | **Finalize** - `companion_loads_finalize`, `MODIFY`. Refused on 2026-10-18 (§21.9); both writers' cards read PROVEN since, and Finalize has not been run again | PART - [group CC](needs-checking/group-cc.md), *Heron loads test*, Revit 2024, 2026-10-06; CC8, CC13, CC22 and CC24 FAILED - [44](44-building-loads-from-the-model.md)'s status says which are fixed |
| **Sprinkler Hydraulic Calculation** ([46](46-sprinkler-hydraulics-from-the-model.md)) | `revit_sprinkler_hydraulics` | K-factors, fittings, criteria, remote area with Suggest; Calculate, The network is right, Report, 3D view | No - phase 1 has no Finalize | NOT RUN - [group CE](needs-checking/group-ce.md) |
| **Sprinkler Layout** ([47](47-sprinkler-layout-from-the-model.md)) | `revit_sprinkler_layout` | each selected room's plan, heads OK or FAIL; Preview, then Apply one level at a time | **Apply** - `companion_sprinkler_place`, `MODIFY`, through `PLACE_FAMILY_INSTANCES` (PROVEN) | NOT RUN - [group CG](needs-checking/group-cg.md) |
| **Table** (§8, §21.3) | `revit_edit_table` | elements and their parameters; edit the white cells, Apply | **Apply** - `companion_table_apply`, `MODIFY`. Refused on 2026-10-18 (§21.9); its writer's card reads PROVEN since, and Apply has not been run again | BK11 PASSED on sheets (BK13, *heron ai bulding* test copy, Revit 2024, 2026-09-29), before version 3; its stale-row negative and BK12 are owed |
| **Activity** - the corner button | every tool call this chat makes | time, tool, the answer's first line, how it ended | No - kept in memory | NOT RUN - BK9 |
| **Changes you can adjust** - switched off 2026-10-04, kept (§21.6) | a settings change from the chat; Load filters, Load category colours | the values a change used, as a table; Apply again | **Apply again** - `companion_apply`, `MODIFY` | BK10 PASSED (BK13); the Load buttons ran 2026-09-30 with one filter fault open (§21.4) |
| **Selected** - switched off 2026-10-04, kept (§21.6) | was always shown, from the live file | the selection by category | No | BK2's positive half PASSED (BK6) |
| **Model Dashboard** (§21.10 to §21.18) and **QA Checklist** (§21.22, [50](50-qa-checklists.md)) - added 2026-11-01 and 2026-11-08, after this table was read | `revit_model_dashboard` · `heron_checklist`, or the page's own Run | the model counted part by part, a 3D view; saved checks run in one go | Dashboard: **Colour the view** and **Clear colours** only, `MODIFY`; Select and Isolate are on screen only. Checklist: no - it reads | Dashboard: JT22 PART (Revit 2024, 2026-11-01), the rest owed - groups [JT](needs-checking/group-jt.md), [JU](needs-checking/group-ju.md). Checklist: NOT RUN - [group MV](needs-checking/group-mv.md) |
| *The Companion button* - in Revit, not on the page | the ribbon | opens the address a chat left | No | BK14 and HF4 FAILED 2026-10-18 on D-135's code ([row 5b-1100](fragment-issues/section-5b-rows-1076-1100.md)); D-136's fix and BK7 NOT RUN |

---

## 0. The idea in Revit words

Today you type in Claude Code, Claude calls Heron, and Revit changes. You cannot see what Heron read or
changed except by reading the chat, and every small correction is another message.

**The Companion is a web page on your own PC, open beside Revit.** It does three things:

1. **Shows what Revit is doing now** — which model, which view, what you have selected.
2. **Shows what Claude asked Heron to do** — each read and each change, with the result, as a list.
3. **Gives you an editable table when Claude opens one.** Think of a Revit schedule with an extra
   column you can type into. Claude opens *"Ducts in this view — Current colour — New colour"* with
   one call. You change the cells. You press **Apply**. Revit changes, as one entry in Revit's undo
   list. Claude is not asked, and no tokens are spent on your edits.

**What the Companion never does:** it never talks to Claude or any AI, never reads your Claude login,
and never opens Revit to the network. It is a viewer and an editor. The chat stays the only place
you talk to Heron.

---

## 1. What was asked, and the rules it must keep

**The goal, confirmed:** a local page (localhost now, perhaps a desktop window later) that sits between
Claude and Revit and gives (1) live Revit status and selection, (2) every Heron action Claude takes,
(3) an editable table Claude opens with **one** tool call whose edits go to Revit with **no** Claude
involvement, and (4) an undo for every change made from the table.

**The owner's hard rules for it**, each checked against the code in this document:

| Rule | Where this design keeps it |
|---|---|
| Never sends chat or prompts to any AI; never uses a Claude login, token or API key | §5 — the Companion has no code that reaches Claude; its only doors are the page and the pipe Heron already uses |
| Follows AGENTS.md, the Constitution, PROJECT-MAP and every folder README | §2 lists every place they disagree with the request, rather than choosing |
| Revit's API only inside `revit/` | §15 — the only Revit code is one new file in `revit/Heron.Revit.Addin/` and two fragments in `brain/fragments/` (fragments are compiled inside Revit by the add-in, as every fragment already is) |
| The same write gate, no second weaker path | §8.4 — Apply sends the same operation `revit_change` sends, `run_fragment_write`, through the same add-in gate |
| One named transaction per user action, so Ctrl+Z works | §10 — one Apply is one fragment run, one `TransactionGroup`, one undo entry |
| Localhost only, protected from other websites | §11 |
| Existing tools, pipe protocol and Revit 2020 → latest unbroken | §15 — no existing tool changes behaviour; no pipe message changes in Phases 1–3 |
| Replies to Claude are short | §13 — each new tool answers in one or two lines |

---

## 2. Where the request and Heron's rules disagree — the owner decides these

**AGENTS.md: "Where framing and the specification disagree, the specification wins" — and a policy
conflict is left open, never closed by whoever is building.** These are the conflicts found. None is
resolved here; each has a recommendation and a question in §18.

| # | The request says | Heron's rule says | Source | Recommendation |
|---|---|---|---|---|
| **C1** | Build a separate window the modeller works in | *"The modeller works with Heron in the Claude chat, as D-01 chose"*, and D-01's *"nothing is being built for it"* stands again since Talk was removed | [D-105](decisions/D-105.md), [D-01](decisions/D-01.md) | **A new decision is needed before any code.** The Companion is not Talk: it carries no words to Claude, so the failure that removed Talk (a message taken and lost, NEEDS-CHECKING row AS4) cannot happen here. But it IS a second place to work with Heron, and D-105 closed that door on 2026-09-27. Only the owner reopens it. Draft in §19 |
| **C2** | A localhost web page that can cause Revit changes | D-02 chose named pipes *over* localhost HTTP because HTTP *"brings port conflicts, firewall prompts, and requires authentication or any local process could drive Revit"* | [D-02](decisions/D-02.md) | Keep D-02 exactly as it is — **Revit still opens no socket**. The HTTP server lives in the Python MCP process and binds `127.0.0.1` only. The three costs D-02 named are answered in §11 (port 0, loopback only so no firewall prompt, a per-session secret). The decision in §19 must say so in writing |
| **C3** | Track the selection on Revit's Idling event | *"`Idling` is used only for a lightweight liveness heartbeat"* | [D-09](decisions/D-09.md) | Revit **2023 and later** have a `SelectionChanged` event and need no Idling at all. **Measured** by reading the shipped reference assemblies: `SelectionChangedEventArgs` is present in RevitAPIUI for 2023, 2024, 2025, 2026 and 2027 and absent for 2020, 2021 and 2022. Only 2020–2022 need an Idling check, throttled. That is an amendment to D-09 and goes in the §19 decision |
| **C4** | *"Before applying: re-check elements; **skip and report** stale rows"* | Article 12c: *"re-count — if the number changed, **stop and re-present**. A preview accepted for 247 elements must never execute on 261"* | [Constitution 12c](../HERON_CONSTITUTION.md), [Golden Rule 21](14-golden-rules.md) | **Follow 12c: if any row is stale, change nothing, mark the stale rows, and let the modeller press Apply again.** One extra click. Skipping silently-changed rows and applying the rest is exactly the "preview that expired" 12c forbids. Rows that were never changeable (a linked element, an element owned by someone else in a workshared model) are different — they are known when the table opens and are shown greyed, never offered |
| **C5** | An **Undo button** per applied action | Heron's server tells every chat: *"Taking a change back is Revit's own Undo … Never make a second change to reverse the first"*. The Revit API has no safe way to press Revit's Undo for the user | [D-99](decisions/D-99.md) (the rule's table), the MCP server's instructions | **No Undo button that writes a reversing change.** Each Apply is one undo entry; the Companion says *"Press Ctrl+Z once in Revit to take this back — the entry is named …"* and warns when that entry is no longer on top. See §10 |
| **C6** | *"Color" = per-element override in the active view, projection line + surface pattern colour* | The owner's own colour standard is **per duct system, by view filter**, on **projection AND cut** lines and surfaces (Supply Air blue 0,0,255 · Return Air magenta 255,0,255 · Exhaust Air saddle brown 139,69,19). The library routes *"these, now"* to per-element overrides and *"the colour standard for this project"* to view filters | the owner's system table (2026-09-27); `create-view-filter` and `create-view-filters-by-value` routing; `override-graphics-in-view` routing | **NEEDS_REVIEW.** V1 as requested (per element, active view) is a legitimate *"these, now"* tool and the library already has that meaning. But it is not how the owner's standard colours a system, and a table of per-element colours could drift from the standard. Recommend V1 colours **projection line, surface foreground and cut line + cut foreground together** (what `highlight-vs-rest` and `color-by-parameter` already do), and leave system colours to the filters. Question in §18 |
| **C7** | Transaction named *"Heron Companion: Color 12 ducts"* | Every fragment write today is named `"Heron: " + <fragment folder name>` | `RevitFragment.cs` line 532 | **NEEDS_REVIEW.** Naming it differently needs a small add-in change (an optional label on the request). Without it the undo entry reads *"Heron: set-element-overrides-by-id"*. §10 and §18 |
| **C8** | Put the UI server "somewhere" | `mcp/` is **"Transport only. No BIM logic"** | [mcp/README.md](../mcp/README.md) rule 1 | The Companion server holds **no BIM knowledge**: what a column means, and what "colour" means in Revit, lives in the two fragments. The server moves rows between the page and the pipe. That fits `mcp/` as a new sub-folder `mcp/companion/`, with a row in `mcp/README.md`. §4.4 |
| **C9** | Table edits change the model | Article 9: a `MODIFY` from a non-`PRODUCTION` fragment needs *"a preview the user has accepted"*. D-99's exception covers **only `revit_change` from a chat** and says *"a new tool that changes a model needs a preview, or a decision of its own"* (as written then; D-99 is superseded by [D-126](decisions/D-126.md) and its switch by [D-138](decisions/D-138.md)) | [Constitution Art. 9](../HERON_CONSTITUTION.md), [D-99](decisions/D-99.md) | **The table IS the preview**: each row shows the element, its current value and its new value, the count of changed rows is on the Apply button, and pressing Apply is the acceptance — then 12c re-checks before anything is written. This keeps Article 9 rather than excepting it. The §19 decision records it |
| **C10** | Claude opens a table of every duct | A fragment's reply is **cut to three items per list** and a dictionary to a count | `RevitFragment.cs` `Describe`, lines 4698–4759 | Not a rule conflict, a technical blocker. The table's read fragment returns its rows as **one JSON string** — the workaround `report-category-overrides` and `create-view-filters-by-rule` already use — so no add-in change is needed. If the central reply fix lands first, the table uses that instead. §8.2 |

---

## 3. How it works today — the flow the Companion has to fit into

```text
The modeller types           "make these ducts red"
   |
Claude Code                  decides what was meant (D-01). Heron never classifies intent
   |  MCP over stdio
mcp/server/heron_mcp_server.py   ONE process PER CHAT, started by Claude Code
   |   revit_change(capability, values)
   |   1. finds the fragment folder from the capability          _fragment_for
   |   2. refuses a PUBLISH/ADMIN fragment unless allowed          bridge.risk_refusal
   |   3. names the operation from the fragment's OWN card         bridge.write_operation
   |      -> run_fragment_write for MODIFY and below
   |   4. any status alike; only an unreadable card refused       bridge.keep_mode, unproven_refusal (D-249)
   |   5. reads the fragment's C# source and its contract (needs)
   |   6. binding.resolve()  -> which Revit (docs/25; never guessed)
   |   7. _aim_at_pin(args)  -> document + documentPath of the PINNED model (D-74)
   |   8. session.request(op, source, needs, values, apply="true", idempotent=False)
   |   9. session.close()    -> the connection is dropped after every tool call
   |  named pipe  heron.<version>.<pid>   (local only; ACL = this Windows user; per-session token)
revit/Heron.Bridge/BridgeServer.cs
   |   token check -> ping/info/release answered here -> LEASE claim (D-22) -> hand to the add-in
revit/Heron.Revit.Addin/RevitDispatcher.cs     queue, banner "READING"/"CHANGING" (D-50), audit line
   |  ExternalEvent (D-09) — Revit's own thread
RevitOperations.Gate(op)     the op's risk from HeronOperationRegistry, by NAME
   |   run_fragment_write is MODIFY -> refused unless the owner's Changes switch is ON
   |   (write.enabled, read fresh by HeronPermissions.Allows, D-19)            -> "write_disabled"
RevitFragment.Run            compiles the C#, finds the pinned document by path then title,
   |                         TransactionGroup("Heron: <fragment>")
   |                         apply=true -> Ask to Keep on: Revit's Keep or Discard box (D-126), unless
   |                                       this job's "keep the rest" still holds (D-138)
   |                                       Keep -> Assimilate (one undo entry); anything else -> RollBack
   |                                       Ask to Keep off, the default: Assimilate at once
   |                         otherwise RollBack (D-55)
The model
```

*Brought to the code on 2026-10-18:* step 4 and the Keep or Discard lines were added since this was
written (D-117 on 2026-10-17, D-126 and D-138), and the line numbers it carried were taken out - they had
moved. Every name is a function or class in the code today; `bridge.` is
[`mcp/client/heron_bridge_client.py`](../mcp/client/heron_bridge_client.py).

**How a write is approved today, in order:** the owner's **Changes** switch (`write.enabled`, off by
default, read inside the add-in) - on the ribbon when this was written, in Heron's Settings window since
2026-11-07 with the other switches ([D-150](decisions/D-150.md)); **Admin** and **Publish** switches for
those levels ([D-106](decisions/D-106.md)); the operation's risk read **by name** from the registry — nothing
on the wire says how dangerous a request is ([Golden Rule 19](14-golden-rules.md)); the pin
(Article 12b); one named `TransactionGroup` rolled back on any failure (Article 8). `revit_change`
keeps a change at once while *Ask to Keep* is off, the default, and shows Revit's Keep or
Discard box while it is on ([D-126](decisions/D-126.md), [D-138](decisions/D-138.md); D-99's "no
preview" is superseded); `revit_apply_move` keeps its
preview, one-use approval and re-count (`PendingApproval`, `heron_write.py`). Article 7's
"explicit yes for bulk parameter writes" is carried only by the chat's instructions today —
[FRAGMENT-ISSUES row 5b-161](FRAGMENT-ISSUES.md).

**Two facts about the pipe decide where the Companion can live:**

1. **The newest connection takes the pipe.** `BridgeServer` keeps two pipe instances: one serving,
   one waiting. When a second client connects, the first one's pipe is disposed
   (`ListenLoopAsync`). If the first had a request in flight, **Revit still finishes
   the work, but the answer is lost** — the client reports `unknown_outcome` and must not retry a
   write (`heron_bridge_client.py`, `request`).
   *As built (2026-10-18): no longer so for an answer in flight.* Since 2026-10-14
   ([row 5b-458](fragment-issues/section-5b-rows-451-475.md), run on Revit 2020) a connection displaced
   while Revit is still answering keeps its pipe until that answer is written; one only waiting is
   dropped at once, as before, and the bridge holds up to 16 instances (`PipeInstances`). The newest
   connection still takes the session, so §4's reasoning stands.
2. **The lease decides who may send anything** ([D-22](decisions/D-22.md), `HeronLease.cs`): one
   client id per Revit, renewed on every request, five minutes by default. The owner runs every
   door with the same id, `HERON_CLIENT_ID=heron-pc`, so the owner's own chats do not refuse each other —
   which also means **they can displace each other mid-request** (the comment in
   `heron_bridge_client.py` above `CLIENT_ID` says this trade was accepted).

---

## 4. Where the Companion lives

### 4.1 The two options the request named

**(a) A web server inside the MCP server process.** Each chat's MCP process starts its own small web
server.

**(b) One long-lived Companion process that owns the only Revit connection**; the MCP servers and the
page both go through it.

| | (a) inside each MCP process | (b) one broker owning the pipe |
|---|---|---|
| **Pipe displacement** | None added. The page's requests go through **the same process, the same client id, one at a time** behind a lock — the pipe never sees a second client | None, by construction — but only because every chat's tools now go through the broker |
| **Port conflict** | None. Each server asks Windows for any free port (port 0) | One fixed port to find, or a discovery file; a second broker must refuse to start |
| **When Claude Code closes** | The MCP process ends, the page's server ends, and the page says so. An unapplied table is lost | The broker and page stay up |
| **Changes to existing tools** | None. The tools stay exactly as they are | **Every Revit tool's transport changes**: `mcp/client` talks to the broker, not the pipe. That is a new IPC layer beside [D-02](decisions/D-02.md) and a new always-running program to install, start and update ([D-90](decisions/D-90.md)–[D-96](decisions/D-96.md)) |
| **Lease (D-22)** | Unchanged | The broker is one client for all chats, so a second chat is no longer refused — D-22's protection is gone for everyone, not only for the owner's own id |
| **Size of change** | Small, all in Python except the live-state file | Large, and it touches the part of Heron with the most field proof |

### 4.2 Why a plain (a) that asks Revit through the pipe is still wrong

If the page asked Revit for the selection every 200 ms through the pipe, then every 200 ms:

- the add-in would raise its **READING banner** ([D-50](decisions/D-50.md)) — the screen would flicker
  for as long as the page was open;
- a job would be queued onto **Revit's own thread** through the ExternalEvent — the same thread that
  draws the screen, so the page would slow the modeller down ([Golden Rule 8](14-golden-rules.md),
  Article 26);
- if it were a separate process, it would **displace the chat's pipe** — exactly why D-104 rejected
  polling the pipe for Talk.

### 4.3 Recommended: (a), with the live view read from a file, not the pipe

```text
            REVIT.EXE
            ├─ Heron add-in (unchanged pipe, dispatcher, gate)
            └─ NEW  HeronLiveState ── writes ──► %LOCALAPPDATA%\Heron\live\<pid>.json
                    (SelectionChanged 2023+, Idling-throttled 2020–2022,            ▲
                     ViewActivated, DocumentChanged, DocumentClosing)               │ reads (no pipe,
                                                                                    │  no Revit thread)
CLAUDE CODE ──stdio──► MCP SERVER PROCESS (one per chat) ────────────────────────────┤
                        ├─ every existing tool, unchanged                           │
                        ├─ NEW activity recorder (watches its own tool calls)        │
                        └─ NEW mcp/companion  http://127.0.0.1:<any free port>  ◄───┘
                             ├─ GET  live state  ◄── the file above
                             ├─ GET  activity    ◄── the recorder
                             ├─ GET  table       ◄── rows held in memory
                             └─ POST apply ──► same bridge object, same client id, one lock
                                                ──► run_fragment_write ──► pipe ──► gate ──► Revit
BROWSER (Edge/Chrome) ◄── the modeller
```

*This is the design as recommended on 2026-09-29.* What was built differs in two places: the selection
is watched on `Idling` on every release, not `SelectionChanged` (§21.2), and since 2026-10-04 not at all
(§21.6); and the page grew the Loads and Sprinkler panels and the Companion button's note. The diagram
**At a glance** is the page as built.

**Why this and not (b):**

- **It changes no existing tool and no pipe message.** The only way the page reaches Revit is the
  path `revit_change` already takes, from inside the same process.
- **The live view costs Revit almost nothing.** Revit writes a small file only when something changes;
  the page reads the file. No banner, no queue, no lease.
- **Nothing displaces anything.** The Companion never opens a second pipe connection. Within one
  process, a chat's tool call and an Apply wait for each other on one lock, so they cannot collide.
- **The costs are stated, not hidden:** the page lives only as long as the chat that opened it
  (§4.5), and two chats open means two Companions, each showing its own chat's activity.

### 4.4 Which folder

**`mcp/companion/`**, a new sub-folder beside `client/` and `server/`, named in
[`mcp/README.md`](../mcp/README.md). `tools/check-structure.py` places layers by top folder, and `mcp`
may depend on `platform` and `brain` — the Companion needs neither directly; it reuses
`mcp/client` and `mcp/server` helpers. A new top-level folder was considered and rejected: it would
need a new layer in `check-structure.py`, a new row in [PROJECT-MAP](PROJECT-MAP.md) §B, and it would
still have to live inside the MCP process to avoid the pipe problems in §4.2.

**No BIM logic goes in it.** The column list, what "colour" means, how a value is read and written —
all of that is in the two fragments (§8). The page renders column **types** (text, number, colour,
choice) and nothing else.

### 4.5 What happens when …

| Event | What the modeller sees |
|---|---|
| Claude Code closes | The page turns grey: *"The chat that opened this Companion has closed. Nothing more can be applied from this page. Open a new one from the chat."* An unapplied table is lost — nothing was sent |
| A second chat opens | It gets its own Companion on its own port, only when asked. The first is untouched |
| Revit closes | The live file is deleted on shutdown; the page shows *"Revit is not connected"*. A table open for that Revit can no longer be applied, and says why |
| The pinned model closes | Apply is refused before anything is sent (`document_closed`, already in `heron_failure.py`) |
| Changes is OFF | Apply is refused by the add-in (`write_disabled`) and the page shows the existing message naming the ribbon switch |
| Another chat holds this Revit | Apply is refused (`session_in_use`, D-22); the page says so. Nothing was sent |
| Revit is busy (a dialog open, mid-command) | `revit_busy` — *"Revit is waiting for you to finish"* — nothing ran |

---

## 5. The rule the Companion cannot break: it never talks to an AI

- **No code path to Claude.** The Companion's server has two doors: HTTP from the page on
  `127.0.0.1`, and the existing bridge client to Revit. It imports nothing that speaks MCP outward,
  reads no Claude credential, and makes no outbound network call. `tests/` gets a test that fails if
  `mcp/companion/` imports `urllib.request`, `http.client`, `socket.create_connection`, `requests`, or
  anything named for a model provider.
- **The page loads nothing from the internet.** All HTML, script and style ship in `mcp/companion/`;
  the page's Content-Security-Policy is `default-src 'self'`, so a browser would refuse even a
  mistaken external load.
- **Claude learns only what a tool returns to it.** When the modeller applies an edit, Claude is not
  told. That is the point (no tokens) and it has a consequence: Claude's picture of the model is out
  of date until it reads again — which Golden Rule 21 already requires it to do. A short
  `heron_companion` status call (§13) lets Claude ask *"what did the modeller change?"* in one line.

---

## 6. Phase 1 — the live view

### 6.1 What Revit writes

A new add-in class, `HeronLiveState`, keeps **one file per Revit process**:
`%LOCALAPPDATA%\Heron\live\<pid>.json`, beside `bridges\` (the discovery folder), under Heron's
**derived** area — throwaway state, never user data ([D-17](decisions/D-17.md), [D-31](decisions/D-31.md)).
The path is added to `HeronPaths` (the only thing that builds a Heron path) and mirrored in the Python
client the way `DISCOVERY_DIR` already is.

It is written with `HeronAtomicWrite.WriteAllText` (write a temp file, then replace), so the page never
reads half a file.

| When | Revit event | Versions |
|---|---|---|
| The selection changes | `UIApplication.SelectionChanged` | 2023 → latest (measured, §2 C3) |
| The selection changes | `Idling`: at most every 200 ms, compare the selection's id list with the last one; write only if different | 2020, 2021, 2022 only — a version adapter, as [revit/README](../revit/README.md) rule 4 requires |
| The view or model in front changes | `ViewActivated` (already subscribed, `HeronApplication.cs` line 191) | all |
| The model was edited | `DocumentChanged` — only a counter goes up, no ids | all |
| A model closes / Revit shuts down | `DocumentClosing` (already subscribed) / `OnShutdown` — the file is deleted | all |

**Cost rules** (Golden Rule 8): nothing is written unless something changed; writes are throttled to
one per 200 ms; the category tally stops at 5,000 elements and says *"5,000+"*; the id list stops at
200. **The real cost on a big selection is NOT_VERIFIED** — it is measured on a named model as part of
Phase 1's proof.

**No network, no pipe, no transaction, no model change.** Reading the selection and the active view
needs no transaction. A setting `ui.liveState` (default **on**, like `ui.activityBanner`) switches it
off; it is declared in both halves of the config, as row 5b-29 requires of every setting.

### 6.2 What the page shows

*Connected to Revit 2024 · Model: heron ai bulding · View: Level 1 - Mechanical (Floor Plan) ·
Selected: 24 — Ducts 18, Duct Fittings 6 · updated 2 s ago · model edited since the table was read: no*

When no live file exists: *"Revit is not connected to Heron — press the Heron button in Revit."*
When several Revits are live, the page shows the one this chat is bound to (`binding`), never a guess
(Article 12a).

---

## 7. Phase 2 — the activity log

Every Heron tool call this chat makes appears as a line: **time · tool · one-line summary · OK /
refused / failed / handed back · how long**. For example:
*14:02:11 · revit_change · OVERRIDE_GRAPHICS_IN_VIEW ran in heron ai bulding · OK · 1.8 s*.

- **Where it comes from:** the `_Labelled` subclass that already wraps every `@server.tool()` - in
  `heron_server_core.py` since 2026-11-11, in `heron_mcp_server.py` before - records the tool's name, start, end and the **first line** of its reply
  (capped at 200 characters) into an in-memory ring of the last 500 calls. It uses
  `functools.wraps`, so each tool's signature — which `tests/test_mcp_serves.py` reads back from the
  real SDK — is unchanged. A fault in the recorder is caught and dropped; it can never change a tool's
  answer.
- **How it ended is the tool's to say** ([FRAGMENT-ISSUES row 5b-274](FRAGMENT-ISSUES.md)):
  `revit_read`, `revit_change` and `revit_apply_move` pass it to `record(outcome=...)` - **OK** or
  **failed** from the add-in's reply, **refused** for a refusal on either side, and **handed back**
  when the words path sends the candidates back to the chat and nothing to Revit. Since
  [row 5b-389](FRAGMENT-ISSUES.md) every other `revit_*` tool says it too: **refused** when it stopped
  before anything was sent - several Revits connected and none chosen among them. Those that send
  the add-in one request label its reply the way the three doors label theirs (`_ended_by_reply`),
  except `revit_use_session`, which is **OK** once the choice is made (its count only names the model);
  `revit_health` is **OK** for a report and **failed** when it cannot read its own session list, and
  the four that hand back `revit_read`'s answer hand back its label too. Only a call whose tool
  said nothing is still read from its first line, as before; a tool run inside another never labels
  the outer one's line unless the outer tool hands that answer back as its own.
- **What it does not show:** anything another chat or a command-line run did. The add-in's audit
  trail (`audit-YYYYMM.jsonl`, one line per request, all clients) has that, and a later step can show
  it read-only. **NEEDS_REVIEW** whether V1 should include it.
- **Nothing new is written to disk.** The audit trail already records every request that reached
  Revit (Golden Rule 14); the recorder is display only.

---

## 8. Phase 3 — the editable table

### 8.1 How it opens

Claude calls **`revit_edit_table`** once:

```text
revit_edit_table(kind="colour", category="Ducts", scope="view")
  -> "Table opened in Heron Companion: 24 ducts in Level 1 - Mechanical. Edit it there."
```

The rows go to the page. **Claude receives the one line above**, nothing more.

### 8.2 How the rows are read — a new READ fragment

**`READ_ELEMENT_TABLE`** (new, `risk: READ`, starts `DRAFT`), run through `run_fragment_read` exactly
as `revit_read` runs a fragment: no transaction, so Revit refuses a change, and the add-in counts the model
around every read, because that refusal once let an element through ([row 5b-350](fragment-issues/section-5b-rows-326-350.md)); it works with
Changes OFF.

- **Inputs:** `elements` (the selection, or the chain), `view` (by name, as `"ViewType: Name"`, the way
  `OneView` already resolves one), `columns` (a list such as `system, projection-line-colour`),
  `maxRows` (default 2,000).
- **Scope `view`** collects the category's elements **visible in that view** (a view-scoped collector,
  so what the view hides is not listed — and the page says so).
- **Output:** one string `tableJson` (§12.3), because a list output is cut to three items (§2 C10).
- **Per row:** element id and UniqueId, category, family and type, and each requested column's
  **current value** plus whether it is **editable**, with the reason when it is not (a linked element,
  owned by another user, a view that does not allow overrides — `AreGraphicsOverridesAllowed`).
- **General from day one.** A column has a type — `text`, `number`, `colour`, `choice` — and a
  reader. Colour is the first reader; a parameter reader (instance first, then type, display units,
  the way `read-element-parameters` reads) is the second, in a later step.

**Why a new fragment rather than widening one:** `read-graphic-overrides` (PROVEN when this was
decided - its card says what it is now) reads the right
values but returns them as sentences, and changing its output would change what its proof describes.
`read-element-parameters` (the same) reads parameters but returns a count. A new reader that **calls the
same API the same way** leaves both proofs intact. **NEEDS_REVIEW** against the owner's rule *"widen
an existing fragment first"*.

### 8.3 What the modeller sees

| ☐ | Element | Type | System | Current colour | New colour |
|---|---|---|---|---|---|
| ☐ | 351204 | TRG_Rect Duct | SA-01 | ■ none (by view) | [ picker ] |
| ☐ | 351229 | TRG_Rect Duct | RA-02 | ■ 255,0,255 | [ picker ] |
| ✕ | 351310 | TRG_Rect Duct | SA-01 | — linked element, cannot change here | |

- A **colour picker** per row, **fill down** for a selected block of rows, and **Select in Revit**
  (runs the PROVEN `set-selection` — EXECUTE, not a change).
- The Apply button always carries the count: **Apply 12 changes**.
- Rows that cannot be changed are shown greyed with the reason, never offered.
- For parameter columns later: `Mark` and `Type Mark` never get fill-down — the owner's rule that Mark
  stays unique.

### 8.4 What Apply does, step by step

1. **The page sends only changed rows** (id, UniqueId, the value it showed as current, the new value).
2. **The Companion server re-checks locally:** the table still belongs to the bound Revit and the
   pinned model; the rows are within the table; each colour is three whole numbers 0–255.
3. **The same checks `revit_change` makes, by calling the same functions — never a copy:**
   `bridge.risk_refusal(root, folder, switched=True)`, `bridge.write_operation(root, folder)`,
   `bridge.undeclared_values(...)`, `binding.resolve()`, `_aim_at_pin(args)`. These move out of
   `revit_change` into one shared helper so both callers use one copy (the refactor keeps
   `revit_change`'s behaviour byte-for-byte; a test holds that).
4. **One request:** `run_fragment_write` with the write fragment, `apply="true"`,
   `idempotent=False`, the pinned `document` and `documentPath`, under the process's bridge lock.
5. **In Revit**, unchanged machinery: token, lease, the **Changes switch** gate, the pinned model, the
   CHANGING banner, one `TransactionGroup`, the audit line.
6. **Inside the write fragment, before it writes anything (Article 12c):** every row's element must
   still exist, be in the same model, and still have the **current value the table showed**. If any
   row fails, the fragment changes nothing and returns the stale rows. The page marks them and asks
   the modeller to look and press Apply again (§2 C4).
7. **The result** comes back to the page (changed, stale, refused — with Revit's own words where it
   refused) and into the activity log. Each changed row is **read back** in the same run and shows
   the value Revit now holds, not the value that was asked for.

### 8.5 The new write fragment

**`SET_ELEMENT_OVERRIDES_BY_ID`** (new, `risk: MODIFY`, starts `DRAFT`): one run, many elements, **a
different value per element**, merged into each element's existing override.

- **Why new:** no fragment takes a per-element colour map today. `override-graphics-in-view` (DRAFT)
  applies **one** settings object to every element and **replaces** each element's whole override —
  its header says so; turning it into a per-element merge would change what it is for.
  `color-by-parameter` merges, but chooses the colours itself.
- **What it sets for a colour (V1, pending §2 C6):** projection line colour; surface foreground
  pattern colour **with the solid fill pattern** (a colour with no pattern shows nothing); and — if
  the owner agrees — cut line and cut foreground too. **Merges**: starts from
  `GetElementOverrides`, so an element's halftone, weight or transparency survive. Insulation and
  lining follow the duct they wrap, the library's standing rule.
- **Refuses:** a view where `AreGraphicsOverridesAllowed` is false; a linked element; a stale row
  (the whole run, §8.4 step 6).

### 8.6 What Claude gets back

Nothing, unless it asks. `heron_companion` (§13) answers *"2 applies since the table opened: 12
ducts recoloured in Level 1 - Mechanical; 1 refused (Changes was off)."*

---

## 9. What "colour" means in V1

**Per element, in one named view, as a graphic override** — the owner's request. The view is the one
the table was opened for, **named on the page and pinned**: if the modeller switches views before
pressing Apply, the colours still go to the view the table showed, the same way a write is aimed at
the pinned model rather than the one in front ([D-74](decisions/D-74.md)).

**NEEDS_REVIEW (§2 C6):** which of the four colour members; and whether the Companion should also
offer a *system* colour table that edits the owner's view filters instead — the lasting way the owner's
standard colours a system.

---

## 10. Phase 4 — undo

**Revit's own Ctrl+Z covers it, by design.** One Apply is one fragment run, one `TransactionGroup`
assimilated, one entry in Revit's undo list ([D-55](decisions/D-55.md), Article 8). After each Apply
the page says:

*"Changed 12 ducts in Level 1 - Mechanical. To take it back, press Ctrl+Z once in Revit — the entry
is named 'Heron: set-element-overrides-by-id'. If you have done anything in Revit since, undo that
first."*

- **No Undo button that makes a second, reversing change** — Heron's own instructions forbid it
  (§2 C5), and it would leave two entries where the modeller expects none.
- **No button that presses Revit's Undo for you.** The API has no supported way, and it would undo
  whatever is on top — possibly the modeller's own last action.
- **The page can tell when the entry is probably no longer on top**: the live file's edit counter
  (§6.1) moves when anything else changes the model, and the page then adds *"You have made other
  changes since — Ctrl+Z will undo those first."*
- **Undo entry name — §2 C7.** An optional `label` on the request (for example
  *"Heron Companion: colour 12 ducts"*), read by `RevitFragment.Run` and used only as display text,
  capped at 60 characters, always starting `Heron`. An older add-in ignores the key. That is an
  add-in change and a Revit restart; **the owner chooses** whether it is worth it.

**Refresh:** when the edit counter moves while a table is open, the page shows *"The model changed
since this table was read — Refresh"*. Refresh re-runs the READ fragment (one pipe call, the READING
banner shows once). Never automatic — the page does not reach Revit on its own.

---

## 11. Protecting the page from other programs and websites

The threat: any website open in the same browser, or any program on the PC, trying to make Heron
change the model through the Companion.

| Protection | How |
|---|---|
| **Not on the network** | Binds `127.0.0.1` only, never `0.0.0.0`. Windows Firewall does not prompt for a loopback-only listener |
| **No port clash** | Port 0: Windows picks a free port each time |
| **A secret per Companion** | 32 random bytes from `secrets`, made when the server starts. The browser is opened **by the MCP process itself** at `http://127.0.0.1:<port>/open#<one-time code>`; the page trades the one-time code (valid once, for 2 minutes) for a cookie `HttpOnly; SameSite=Strict; Path=/`, and the address bar is cleared. The secret never appears in a tool reply, so it never reaches Claude's context or a transcript |
| **DNS rebinding** | Every request's `Host` must be exactly `127.0.0.1:<port>` or `localhost:<port>`; anything else is refused before it is read |
| **Other websites** | Every `POST` must carry `Origin` equal to the Companion's own origin **and** a custom header (`X-Heron-Companion`), which a cross-site form cannot send and a cross-site script cannot send without a CORS pre-flight the server never answers. No CORS header is ever sent |
| **Clickjacking the Apply button** | `X-Frame-Options: DENY` and CSP `frame-ancestors 'none'` |
| **Script injection from model text** | Element and type names are model text — data, never instruction ([Golden Rule 19](14-golden-rules.md)). The page inserts them with `textContent`, never `innerHTML`; CSP forbids inline script |
| **The MCP protocol itself** | The MCP server speaks to Claude Code over **stdout**. The web server must never print: its request logging is switched off and anything it reports goes to stderr. A test starts the server, makes requests, and fails if one byte reached stdout |

**What this does not stop, said plainly:** a program already running as the same Windows user can read
that user's files and could find a way in — the same limit the pipe's discovery file lives with
(`BridgeServer.cs` header, D-104). **The Apply button is a person's action by design, but it is not
proof of a person:** an AI agent on the same PC with browser or screen control could press it, just as
it could press the Changes switch on the ribbon. The gate that holds either way is the Changes switch
inside Revit.

---

## 12. Message formats

### 12.1 The live file (Revit → page), format 1

```json
{
  "format": 1,
  "pid": 23816, "revitVersion": "2024",
  "updatedUtc": "2026-09-29T10:02:11Z",
  "document": { "title": "heron ai bulding", "path": "D:\\Models\\heron ai bulding.rvt" },
  "view": { "name": "Level 1 - Mechanical", "type": "FloorPlan", "id": 312 },
  "selection": {
    "count": 24,
    "categories": { "Ducts": 18, "Duct Fittings": 6 },
    "ids": [351204, 351229],
    "idsTruncated": false,
    "countCapped": false
  },
  "editCounter": 41
}
```

### 12.2 The page's HTTP API (all JSON; all need the cookie; `POST` also needs `Origin` and `X-Heron-Companion`)

| Method and path | Returns / does |
|---|---|
| `GET /` | The page |
| `GET /open` | Trades the one-time code for the cookie, then shows the page |
| `GET /api/state` | `{ revit: <live file or null>, bound: bool, chatAlive: true }` — the page asks once a second |
| `GET /api/activity?since=<n>` | Activity lines after sequence number `n` |
| `GET /api/table` | The open table: `{ tableId, view, columns, rows, openedUtc, editCounterAtRead }` |
| `POST /api/table/apply` | `{ tableId, changes: [{ id, uniqueId, column, was, value }] }` → §12.4 |
| `POST /api/table/refresh` | Re-runs the read; returns the new table |
| `POST /api/select` | `{ ids: [...] }` → selects them in Revit (`set-selection`, EXECUTE) |

### 12.3 The table, as the READ fragment returns it (`tableJson`)

```json
{
  "format": 1,
  "view": "FloorPlan: Level 1 - Mechanical",
  "columns": [
    { "key": "system", "label": "System", "type": "text", "editable": false },
    { "key": "colour", "label": "Colour", "type": "colour", "editable": true }
  ],
  "rows": [
    { "id": 351204, "uniqueId": "…", "category": "Ducts", "type": "TRG_Rect Duct",
      "values": { "system": "SA-01", "colour": null }, "editable": true },
    { "id": 351310, "uniqueId": "…", "category": "Ducts", "type": "TRG_Rect Duct",
      "values": { "system": "SA-01", "colour": null }, "editable": false,
      "why": "a linked element - change it in its own model" }
  ],
  "truncated": false, "hiddenByView": "elements the view hides are not listed"
}
```

A colour is `"R,G,B"`, three whole numbers 0–255 — the form every colour input in Heron already takes
(`OneColour`, `RevitFragment.cs` lines 3372–3399). `null` means no override.

### 12.4 Apply (page → Companion server → fragment → page)

The server turns the changes into the write fragment's values, one `name=value` per line as
`revit_change` does:

```text
view=FloorPlan: Level 1 - Mechanical
rows=351204|<uniqueId>|none|0,0,255;351229|<uniqueId>|255,0,255|0,0,255
```

The fragment's reply, returned to the page:

```json
{ "applied": true, "changed": 12, "stale": [], "refused": [],
  "readBack": [{ "id": 351204, "colour": "0,0,255" }],
  "undoEntry": "Heron: set-element-overrides-by-id",
  "verdict": "<the add-in's own verdict line>" }
```

or, when any row is stale, `"applied": false` with the stale rows listed and nothing changed.

---

## 13. New MCP tools and their risk levels

Declared in `mcp/server/heron_tools.py` `TOOLS`, the one place a tool's risk lives; the MCP safety
labels are derived from it as for every tool.

| Tool | Risk | Add-in operation | What it does | Reply to Claude |
|---|---|---|---|---|
| `heron_companion` | `READ` | none | Starts this chat's Companion if it is not running, opens it in the browser, and answers what has happened on it | *"Heron Companion is open in your browser."* or a one-line summary of applies |
| `revit_edit_table` | `ANALYZE` | `run_fragment_read` | Runs `READ_ELEMENT_TABLE`, holds the rows for the page, opens the Companion | *"Table opened in Heron Companion: 24 ducts in Level 1 - Mechanical."* |
| `revit_sprinkler_hydraulics` | `ANALYZE` | `run_fragment_read` | Runs `REPORT_SPRINKLER_NETWORK`, solves the system in the brain, opens the Sprinkler panel ([46](46-sprinkler-hydraulics-from-the-model.md)). Writes nothing | The demand and pressure at the source, the governing head, or what is still to ask |
| `revit_sprinkler_layout` | `ANALYZE` | `run_fragment_read` | Runs `REPORT_SPRINKLER_LAYOUT_SPACES` on the selected rooms, lays them out in the brain, opens the Sprinkler Layout panel ([47](47-sprinkler-layout-from-the-model.md)). Places nothing - the page's Apply (`companion_sprinkler_place`, `MODIFY`) does, one level at a time | How many rooms were laid out and how many heads are ready, or what is still to ask |

**The Apply action is not an MCP tool** — Claude cannot call it. Its risk is still declared in one
place: a `COMPANION_ACTIONS` table in `heron_tools.py` with `companion_apply` at `MODIFY` through
`run_fragment_write`. **Selecting rows in Revit is NEEDS_REVIEW:** `set-selection` is `EXECUTE`, but
a fragment can only be sent today through `run_fragment_read` (which it would exceed) or
`run_fragment_write` (which needs Changes ON just to select). `tests/test_tool_registry.py` gets a case
that every Companion action appears there with a risk.

The names follow the existing prefixes: `revit_*` touches Revit, `heron_*` does not.

---

## 14. What is reused, widened, or new

| Need | Already exists | Use |
|---|---|---|
| Read the selection | `read-selection` (READ_SELECTION, PROVEN); the executor fills `elements` from the selection | **Reused** by `revit_edit_table` with `scope=selection` |
| Select rows in Revit | `set-selection` (SET_SELECTION, PROVEN, EXECUTE) | **Reused** — which door it goes through is §13's open point |
| Read current overrides | `read-graphic-overrides` (its status is on its card) — sentences, not rows | Its API calls are **re-used in method** by the new reader; the fragment itself is untouched |
| Write one override to many | `override-graphics-in-view` (DRAFT), `highlight-vs-rest` (PROVEN), `color-by-parameter` (DRAFT) | Not suitable — one value for all, or colours chosen by the fragment. **New** `SET_ELEMENT_OVERRIDES_BY_ID` |
| Read parameters for many | `read-element-parameters` (its status is on its card) — count only in the reply; bridge `read_parameters` — real rows, per category, max 500 | Later parameter columns reuse its reading rule inside `READ_ELEMENT_TABLE` |
| Write a parameter per element | `import-parameter-values` (DRAFT) — per element, from a CSV file | Later: **widen** it to take rows from the request as well as a CSV (the "widen first" rule) |
| Colour as text | `OneColour` in the executor: `"R,G,B"` | **Reused**, no new format |
| Colour-by-standard | `create-view-filter`, `create-view-filters-by-value`, `apply-view-filter` | Not V1; a possible later "system colours" table (§9) |
| The write path and its checks | `revit_change`: `risk_refusal`, `write_operation`, `undeclared_values`, `binding`, `_aim_at_pin`, `analyse`/`explain` | **Reused** through one shared helper (§8.4 step 3) |
| Plain-language errors | `heron_failure.py`: `write_disabled`, `session_in_use`, `revit_busy`, `document_closed`, `no_such_document`, `model_moved_on` … | **Reused** — the page shows the same sentences the chat would |
| Atomic file write | `HeronAtomicWrite` (platform) | **Reused** for the live file |
| Which model is in front | `ViewActivated` / `DocumentClosing` handlers in `HeronApplication.cs` | **Extended** to also feed `HeronLiveState` |
| Undo | One `TransactionGroup("Heron: " + name)` per run | **Reused**; optional label §10 |

---

## 15. Files, by phase

**Phase 0 (this document):** `docs/40-heron-companion.md` (new) · `docs/README.md` (one index row).

| Phase | Create | Change | Needs a Revit restart |
|---|---|---|---|
| **1 — live view** | `revit/Heron.Revit.Addin/HeronLiveState.cs` · `mcp/companion/heron_companion.py` (server) · `mcp/companion/static/index.html`, `companion.js`, `companion.css` · `mcp/companion/README.md` · `tests/test_companion_security.py` · `tests/test_companion_live.py` · a Revit-free test host for the live-state tally and throttle | `revit/Heron.Revit.Addin/HeronApplication.cs` (subscribe, version adapter) · `platform/Heron.Core/HeronPaths.cs` (`Live`) · `platform/Heron.Core/HeronConfig.cs` + `mcp/client/heron_config.py` (`ui.liveState`) · `mcp/server/heron_mcp_server.py` + `heron_tools.py` (`heron_companion`) · `mcp/README.md` · `revit/README.md` · `docs/DECISIONS.md` + `docs/decisions/` (the §19 decision, once accepted) · `docs/NEEDS-CHECKING.md` (a new group) | **Yes**, all three installed releases |
| **2 — activity** | `tests/test_companion_activity.py` | `mcp/server/heron_server_core.py` (`_Labelled` records) · `mcp/companion/*` | No — Python only; the Claude app restarts the MCP server |
| **3 — table** | `brain/fragments/read-element-table/` · `brain/fragments/set-element-overrides-by-id/` (each `fragment.yaml`, `impl/any/fragment.cs`, proof plan) · `tests/test_companion_table.py` | `mcp/server/heron_mcp_server.py` (`revit_edit_table`; the shared write helper) · `heron_tools.py` (`revit_edit_table`, `COMPANION_ACTIONS`) · `tests/test_tool_registry.py` · `mcp/companion/*` · the fragment store row for each new card (never `--rebuild` the shared store) | No — fragments are compiled at run time |
| **4 — undo and polish** | — | `mcp/companion/*` · optionally `RevitFragment.cs` (the undo `label`, §10) | Only if the label is chosen |

**Not changed in any phase:** the pipe protocol and `BridgeServer.cs`; `HeronLease`; `HeronPermissions`
and every switch default; `HeronOperationRegistry` (no new add-in operation); every existing MCP tool's
behaviour; `.claude/settings.json` and its hooks; the Revit version targets.

---

## 16. Test plan

### 16.1 Automated, no Revit (CI and the owner's PC)

| Test | Proves |
|---|---|
| `test_companion_security.py` | Binds `127.0.0.1` only; wrong `Host` refused; `POST` without `Origin`/custom header refused; one-time code works once and expires; no CORS headers; frame headers present; **nothing written to stdout** |
| `test_companion_live.py` | Reads a live file; a missing, half-written or foreign-`pid` file is refused cleanly; the bound session is the one shown |
| `test_companion_activity.py` | Every tool is still registered with an unchanged signature; a recorder fault never changes a reply |
| `test_companion_table.py` | Only changed rows are sent; a colour outside 0–255 is refused before any request; the request built for Apply has exactly the keys `revit_change` sends (`apply`, `document`, `documentPath`, `expectProject`, `idempotent=False`) and the same operation from the card; unpinned or unbound → refused, nothing sent; the lock serialises a tool call and an Apply |
| `test_tool_registry.py` (extended) | The two new tools and every Companion action have a declared risk; labels match |
| No-outbound test | `mcp/companion/` imports nothing that reaches a network or a model provider |
| The four gates and CI's thirteen | `check-docs`, `check-metadata`, `check-structure`, `check-package`, then CI's `check-signatures`, `check-licence`, `check-narrow-errors`, `check-secrets`, `check-products`, `check-decision-titles`, `check-decision-sources`, `check-routing`, `check-intrusion` |
| `check-compile.py` | `HeronLiveState.cs` compiles on every release 2020–2027, with the `SelectionChanged` adapter taking the Idling branch for 2020–2022. **A compile is not a proof** |
| `check-fragments-compile.py`, `check-routing.py` | The two new fragments compile and do not steal routing from existing cards (compare `find` on a scratch store against main) |
| `tools/check-change.py`, `tools/change-evidence.py` | The diff touched only the areas each phase declared; before/after evidence recorded — a change with no evidence is not a pass |

**As built, the four `test_companion_*` files above are one suite** - [`tests/test_companion.py`](../tests/test_companion.py): `test_live_files` (the live file), `test_server` (the protection checks), `test_activity` (the activity list), `test_tables` (the element table) and `test_no_way_to_an_ai` (no outbound reach). The activity list is also exercised through the MCP SDK's own dispatch in [`tests/test_mcp_serves.py`](../tests/test_mcp_serves.py) section 11. None of the four names in the tables of sections 15 and 16.1 exists as a file; they were the plan (FRAGMENT-ISSUES row 5b-390).

### 16.2 Real Revit — a new NEEDS-CHECKING group, letter assigned when built

Every row names the model and the release. **Everything here is NOT_VERIFIED until run.**

| Row | Check | Negative case |
|---|---|---|
| L1 | Select 3 ducts in Revit 2024 → the page shows 3 within a second, categories right | Select nothing → the page shows 0, not the old 3 |
| L2 | The same in Revit 2020 (the Idling branch) | Leave Revit idle 5 minutes → no file writes when nothing changes (file time unchanged) |
| L3 | Select ~5,000 elements → Revit stays responsive; the page says 5,000+ | Close the model → the page says no model; the file is gone |
| T1 | Open a colour table for ducts in a plan, recolour 3, Apply → one undo entry, 3 ducts coloured, read back by `read-graphic-overrides` | Changes switch OFF → refused, nothing changed, message names the switch |
| T2 | Stale row: open the table, change one duct's colour by hand in Revit, then Apply | Whole apply refused, that row marked, nothing changed (12c) |
| T3 | Pinned view: open the table in Level 1, switch Revit to Level 2, Apply | The colours land in Level 1, not Level 2 |
| U1 | After T1, one Ctrl+Z → all 3 back to before | Make another change in Revit after Apply → the page warns Ctrl+Z will undo that first |

Fragments are proved the usual way ([fragment-proving](../.claude/skills/fragment-proving/SKILL.md)):
a named test model (the owner's *heron ai bulding* test copy, or `Snowdon-scratch`), a positive and a
negative case, a staleness fingerprint ([D-30](decisions/D-30.md)).

### 16.3 Manual tests for the owner, one per phase

**Phase 1 — live view.** (1) Open Revit 2024 and your test copy. Press the Heron button. (2) In the
chat, ask *"open the Heron Companion"*. Your browser opens a page. (3) Select three ducts. Within a
second the page should say *Selected: 3 — Ducts 3*. (4) Switch to another view; the page should name
it. **Negative:** press Esc to clear the selection — the page must say *0*, not keep showing 3. Then
close the model — the page must say no model is open.

**Phase 2 — activity.** (1) Ask the chat *"how many ducts are there"*. A line appears on the page with
the tool, the answer's first line and *OK*. (2) Ask for something that is refused (turn Changes OFF
and ask it to colour something). **Negative:** the page must show *refused* with the reason, not *OK*.

**Phase 3 — the table.** (1) Turn Changes ON. (2) Ask the chat *"open a colour table for the ducts in
this view"*. The chat should answer in one line; the table appears on the page. (3) Give three ducts
blue, press **Apply 3 changes**. (4) In Revit the three ducts turn blue, and Edit → Undo shows one
entry. **Negative:** open the table again, then in Revit change one of those ducts' colour by hand
(right-click → Override Graphics in View → By Element), then press Apply on the page. Nothing should
change, and the page should mark that duct as changed in Revit since the table was read.

**Phase 4 — undo.** (1) After an Apply, press Ctrl+Z once in Revit. All the ducts go back.
**Negative:** Apply, then move any element in Revit, then look at the page — it must warn that Ctrl+Z
will undo the move first.

---

## 17. Risks

| Risk | How bad | What reduces it |
|---|---|---|
| **The owner's own chats share one client id**, so two chats can displace each other mid-request — the Companion adds a new moment for that (an Apply while another chat works) | An Apply's answer lost → `unknown_outcome`; the page must say *"check the model before trying again"* and never retry | Same as today between two chats; D-22's id note records the trade. The page never retries a write |
| **Carried values are shared per Revit** — an Apply resets the chain, so a chat mid-chain (`expect_from`) is refused and must re-run | A refusal, never a wrong write | The page's Apply goes through `chain: reset` like every `revit_change`; the chat's `expect_from` catches it |
| **Claude's view goes stale** after table edits | Claude might describe colours that changed | Rule 21: Claude re-reads before acting; `heron_companion` summarises what changed |
| **Model text in the page** (a type named like a script) | Injection in the page | `textContent` only; CSP forbids inline script |
| **Idling on 2020–2022 costs Revit time** | A slower Revit | 200 ms throttle, write only on change, measured in L2/L3 |
| **The page lives only as long as the chat** | An unapplied table lost when Claude Code closes | Stated on the page; nothing half-applied, because nothing is sent until Apply |
| **A same-user program or agent presses Apply** | A change the modeller did not make | The Changes switch in Revit still gates it; one Ctrl+Z still undoes it |
| **Revit refuses a view override** (a view template, a schedule, a sheet) | Rows not editable | The reader marks them with the reason before the modeller edits; **whether a view template blocks element overrides is NOT_VERIFIED** and is a proof row |
| **The two new fragments are unproven** | A wrong write on a live model | Article 11: first runs on a test copy. An Apply goes through `revit_change`, which keeps a change from a fragment that is not PROVEN as it keeps a PROVEN one's, and its reply names it as not proven ([D-249](decisions/D-249.md), after [D-246](decisions/D-246.md), which superseded [D-117](DECISIONS.md#d-117--a-change-is-kept-only-from-a-fragment-whose-proof-still-stands)) |
| **`tableJson` in one string** is a workaround | Large tables slow; a format two places must agree on | `maxRows` 2,000; `format: 1`; replaced by the central reply fix when that lands |

---

## 18. Questions for the owner — asked one at a time, in this order

1. **Reopen the door D-105 closed?** The Companion is a second place to work with Heron. It never
   carries words to Claude, so Talk's failure cannot happen, but D-105 says *"the modeller works with
   Heron in the chat only"*. **Yes** files the decision in §19; **no** stops here.
2. **Stale rows (C4):** refuse the whole Apply and mark the stale rows (Article 12c, recommended), or
   skip them and apply the rest (your original wording, which would need 12c amended)?
3. **Colour (C6):** projection line + surface only (your wording), or also cut line + cut pattern like
   your system standard (recommended)?
4. **Undo name (C7):** keep *"Heron: set-element-overrides-by-id"* (no add-in change), or add a label
   so it reads *"Heron Companion: colour 12 ducts"* (a small add-in change and a Revit restart)?
5. **Activity from other chats (§7):** this chat's calls only (recommended for V1), or also every
   request any chat or command sent to this Revit, from the audit trail?
6. **Widen or new (§8.2, §8.5):** two new fragments (recommended, keeps two PROVEN fragments' proofs
   intact), or widen `read-graphic-overrides` and `override-graphics-in-view`?
7. **Selecting rows in Revit (§13):** leave it out of V1 (recommended), or send it through the write
   door so it needs Changes ON?

---

## 19. The decision this needs — DRAFT, not filed

> **Title:** *The modeller can see and edit Heron's work in a local Companion page, and the chat stays
> the only place the modeller talks to Heron*
>
> **Supersedes:** D-105's point 2 *only as far as* "works with Heron in the chat only" — the chat
> stays the only place to **talk** to Heron. **Amends:** D-09 (a selection watch on Idling for Revit
> 2020–2022 only). **Keeps:** D-01, D-02 (Revit still opens no socket), D-19, D-22, D-99, D-106,
> Articles 7, 8, 9, 12a–c.
>
> **Decision.** (1) Each chat's MCP server may serve a Companion page on `127.0.0.1`, on request,
> protected as §11 says. (2) The page never sends anything to any AI. (3) Revit publishes a read-only
> live-state file; nothing reads Revit's state through the pipe for the page. (4) A change from the
> page goes through the same operation, gate, switches, pin and single undo entry as `revit_change`.
> (5) **The table is the preview Article 9 requires**: current and new values shown, count on the
> button, Apply is the acceptance, and Article 12c's re-check refuses the whole Apply when any row is
> stale. (6) Taking a change back is Revit's own Ctrl+Z.
>
> **Why this is not Talk (D-105 point 4).** Talk carried the modeller's words into a chat and lost one.
> The Companion carries no words anywhere; its failure modes are a page that stops updating or an
> Apply that is refused, and both are visible on the page.

---

## 20. What this Phase 0 did not do

- **No code was written or changed.** Only this document and its index row.
- **Nothing was run against Revit.** Every Revit behaviour described is **NOT_VERIFIED**. The one
  measurement taken is the `SelectionChanged` presence per release, read from the Revit SDK reference
  packages in this PC's NuGet cache, one per release.
- **No decision number was spent**, no register row was added, and no question was filed in
  [OPEN-QUESTIONS](OPEN-QUESTIONS.md) — §18 is asked in the chat first, one question at a time.

---

## 21. Decided since this was written

| Date | Question | Answer | Recorded as |
|---|---|---|---|
| 2026-09-29 | 1 - reopen the door D-105 closed? | **Yes** - *"YES YOU CAN DO IT"* | [D-108](decisions/D-108.md), accepted. §19's draft is filed there; it leaves question 2 open and holds Article 12c as it stands |

| 2026-09-29 | 2 - a stale row | **A** - change nothing, mark the stale rows, Apply again (Article 12c as it stands) | this section |
| 2026-09-29 | 3 to 7 | **The recommendation in each**, offered to the owner as *"use your recommendations"*: colour on projection **and** cut; undo entry keeps its current name; this chat's activity only; two new fragments; no Select-in-Revit button in V1 | this section |

### 21.1 What the tables are for - the owner's scope, 2026-09-29

The owner corrected the design in two ways, in the owner's words: *"not all the changes"* - and the table
appears **by itself**, not only when Claude opens one.

**A table comes with a SETTINGS or PARAMETER change, and with a schedule-style list:**

| Kind | The owner's example | What the page shows |
|---|---|---|
| Colour and graphics | *"change all the category graphics to red"* | A small table of what was just set - e.g. **Ducts - line 255,0,0 - surface 255,0,0** - with a colour picker. Apply runs the same capability again with the new values |
| Parameters | an instance parameter set on some elements | The elements and the parameter's value, editable |
| A schedule-style list | *"give me the schedule for the FCUs"* | The chat answers in one line; the page shows the FCUs with their parameters, and the changeable ones (instance parameters) are editable |

**No table for layout work.** Duct layouts, diffuser layouts, moving, placing and routing are
changed in the chat or in Revit, never from the page: *"from the UI we cannot change it, that
function no need"*.

**What that changes in this design:**

- **§8.1 - the table also opens by itself.** After a change through `revit_change` whose fragment is
  a colour, graphics or parameter setting, the MCP process builds the table from the values that
  change used - no extra Claude call, so no tokens beyond the change itself. Which fragments qualify
  is declared on each card (`fragment.yaml`, for example `companion: settings`), never guessed from a
  fragment's name; a card without it gets no table. `fragment.yaml` sits outside a proof's seal, so
  adding the field does not make a proof stale.
- **Apply on an after-change table re-runs the same capability with the edited values** - the same
  operation, gate, switches, pin and single undo entry as `revit_change`. It is a new change, so it
  is a new entry in Revit's undo list, and the page says so.
- **§8.2's element table is the schedule-style list**, and its first real use is parameters (the FCU
  example), not only colour. Writing a value per element widens `import-parameter-values` to take
  rows from the request (§14). `Mark` and `Type Mark` never get fill-down.
- **Category-level colour is its own kind of row.** *"Category graphics"* is `SET_CATEGORY_GRAPHICS`
  (PROVEN) - one row per category, not per element.

**Still to settle when it is built, and recorded rather than decided here:** whether Apply on an
after-change table is covered by D-108 point 6 (the table is the preview) or needs the rolled-back
preview run first ([D-55](decisions/D-55.md)) to show counts before keeping. The table shows the
values that will be sent; for a category colour that is the whole change, for a parameter on many
elements it is not the count.

### 21.2 Phase 1, as built (2026-09-29)

**One change from §6.1:** the selection is watched on `Idling` on **every** release, not on
`SelectionChanged` for 2023 and later. The version branch that needed failed
`tools/check-api-surface.py`, and the house rule prefers what every release has - [D-108](decisions/D-108.md)
point 4 records the revision. **The `ui.liveState` setting of §6.1 was not added:** the file is written
only while the Heron button is connected, and that button is the switch.

Built: `HeronLiveState.cs` and the `live` folder in `HeronPaths`; `mcp/companion/` and the
`heron_companion` tool (READ); `tests/test_companion.py`. **Not yet run in Revit** - NEEDS-CHECKING
[group BK](needs-checking/group-bk.md).

### 21.3 Phases 2 and 3, as built (2026-09-29)

The owner asked for the rest the same day: *"you can do that phase 2 and 3"*.

- **The Companion button and switch** - [D-109](decisions/D-109.md). A button on the Heron tab opens the
  page; its arrow turns the Companion off without touching Heron. While on, each chat keeps its page
  ready and leaves a note the button reads. *Since 2026-11-08 the button has no arrow: the on/off is the
  Companion row in Heron's Settings window ([D-150](decisions/D-150.md), as amended).*
- **Phase 2, the activity list** (§7): every tool call this chat makes, in memory only, through the one
  wrapper every tool already passes.
- **Phase 3, settings** (§21.1): a change through a card marked `companion: settings`, whose inputs are
  all typed values, leaves its values as a table; **Apply again** runs the same capability through
  `_change`, revit_change's one body. Eight cards are marked. The §21.1 question - is this a preview
  without counts? - is answered by the rule itself: every input is on the table, so the values ARE the
  whole change.
- **Phase 3, the element table** (§8): `revit_edit_table` (ANALYZE) reads the elements through
  `READ_ELEMENT_TABLE` (FRG-PAR-026) - the selection or what an earlier fragment left - and the
  page's Apply writes the edited cells in one `SET_PARAMETER_VALUES_BY_ID` run (FRG-PAR-027; both were
  DRAFT when this was built, and each one's status since is on its card),
  which writes NOTHING unless every row still holds what the table showed. **Parameters only** in this
  release: the per-element colour writer of §8.5 was not built, because the owner's scope (§21.1) asks
  for parameters and schedules, and colour already has its settings table.
- **Not built:** Refresh of an element table (ask the chat to open it again); a Select-in-Revit button
  (§18 question 7).

**Proved without Revit:** `tests/test_companion.py`; a stand-in session driving the real server end to
end; and the page itself, driven in a browser with sample data - edit two cells, Apply, the read-back
shown; change a colour, Apply again. **Not yet run in Revit** - [group BK](needs-checking/group-bk.md)
rows BK7 to BK12.

**Restyled 2026-09-29, the page files only** (`index.html`, `companion.css`, and how `companion.js` draws its results): same requests, same behaviour, still nothing loaded from the internet. One addition the owner asked for: drag a colour swatch onto another row's swatch to copy it there - it only fills in that box; nothing is sent until **Apply again**. Also: a **Family** column; **drag a cell onto another in its column** to copy its value, like the colours, or drag the square that shows at a cell's corner to **fill up or down like Excel** (neither on Mark or Type Mark, per 21.1); a card changed from another tab is redrawn, or, holding unsent edits, keeps them and says so; a light / dark switch in the header; and the activity list moved into a small button in the corner, like a chat bubble, that opens into the full list - still a record, not a chat.

**Codex's third review of #362, 2026-09-30 - nine notes, all fixed.** A card or table now records which Revit session holds its model as well as the title and path, so two unsaved `Project1`s cannot be confused; a table's rows and its model are read in one locked step; no settings table is offered before a model is pinned; which inputs name the THING a table is about is the card's own `companion-subject` line, never guessed from a value; the activity list reads failure only from a Revit-facing tool's first line; a table refused for one stale row keeps every edit typed; starting and stopping the page are one step each; the Revit button picks the newest chat by when it started, not the note's heartbeat; and renaming the active view refreshes the page. Still **NOT_VERIFIED** in Revit for the two add-in changes until the add-in is redeployed.

**Codex's fourth review, 2026-09-30 - five notes, all fixed.** The model guard now asks which Revit is live at Apply time instead of trusting the chat's cached one; a change Revit did not take (a formula-driven global parameter, say) leaves no table; a row refused as changed in Revit takes Revit's current value as its new baseline, so Apply again can pass; a note from an older Heron never outranks a newer chat's; and a live-file write that failed is tried again on the next Idling.

**Codex's fifth review, 2026-09-30 - five notes, all fixed.** A member of a model group whose parameter does not vary across groups is not editable in a table, and the writer refuses it too - one row must never change every copy of a group; numbers are checked against the value Revit stores as well as the rounded text; Mark and Type Mark are recognised by what they are, in any Revit language; a change Revit kept only part of leaves no table; and a card the chat replaces while you have unsent values in it stays on the page, saying so, until dismissed.

**Codex's sixth review, 2026-09-30 - four notes, all fixed.** A table read that the model pin refuses is never opened; "0 item(s)" is read as nothing, so a successful category change gets its table again; a settings table missing one of its inputs is not offered; and switching the page off forgets that a page was open, so the next table opens a new tab.

**Codex's seventh review, 2026-09-30 - four notes, all fixed.** A settings Apply is checked again once it holds Revit, so a card the chat replaced while it waited is refused; only the live server's page counts as seen; a name the fragment does not take never becomes a row; and a lost answer is reported as an unknown outcome - look at the model and its undo list - never as "nothing was sent". No further Codex round was asked for before merging; anything a later review finds is a follow-up.

### 21.4 Load from Revit and Clear tables (2026-09-30)

The owner asked for the tables to come from the page itself, not from the chat each time: *"can we
add the fixed tools ... if it will come all the filters like that"*. Three buttons sit at the top of
**Changes you can adjust**:

- **Load filters** reads the view active in Revit with `REPORT_VIEW_FILTERS` and offers one
  `APPLY_VIEW_FILTER` table per filter, with `keepOtherSettings=true` and `solidFill` blank.
- **Load category colours** reads it with `REPORT_CATEGORY_OVERRIDES` and offers one
  `SET_CATEGORY_GRAPHICS` table per category that carries an override. A category with none is not
  shown - there is nothing to read back for it.
- **Clear tables** forgets every table. Nothing reaches Revit.

Both loads READ only, through `revit_read` with no transaction open, under the same lock and pin as
a chat's call; Apply on the tables they leave is the ordinary Apply. The readers parse the one
string each fragment returns (`filterSettings`, `overrideList`), so **a change to either fragment's
wording must be matched in `filter_cards` / `category_cards`** - `tests/test_companion.py` holds
the text a real view returned. A part the parser does not recognise is left off the table, never
guessed, and with other settings kept it is left as it is. The table limit rose from 10 to 30 so a
view's filters do not push each other off the page.

Why `solidFill` is blank: a hand-offered filter table on 2026-09-30 carried `solidFill=true`, which
the fragment refuses (it takes surface, cut or both), so every Apply came back NOTHING CHANGED while
the audit log said ok.

**Run in Revit 2024 on 2026-09-30** (heron ai bulding, `{3D}`): both Load buttons read the view about
thirty times and nine category Applies were kept. **One fault is open:** after three filter Applies
the three filters in `{3D}` had no override at all, while the same values sent through `revit_change`
applied correctly. Two other chats were driving the same Revit with their own Companion pages, and
the audit log does not say which client sent a write, so the cause is not established. A filter
Apply from this page, read back, is owed before this is relied on.

### 21.5 The Loads panel and its 3D view (2026-10-04)

A fourth kind of content, on the owner's word: the **Loads** panel of [docs/44](44-building-loads-from-the-model.md)
- a building's loads per Space, the checks on the model, Recalculate, Report, **The take-off is right**
and Finalize - with a **3D view of the very faces the loads were worked out from** (docs/44 section 12).
It keeps this page's rules: the panel holds data and calls hooks the MCP server sets; every number,
colour and legend is made in `brain/`; Finalize writes through `revit_change`'s own body; the 3D view is
a renderer of Heron's own (`static/loads3d.js`), so nothing is loaded from the internet.

### 21.6 The page after the owner's first test (2026-10-04)

The owner built a three-room test building in Revit, calculated it, and looked at the page. He decided
four things, and every one is built:

- **The page is the HVAC Load Calculation.** The panel is named for what it is - an HVAC load
  calculation: each Space's cooling (AC) load and heating load, by ASHRAE methods, a peak estimate and not
  an hourly simulation like HAP - so the next panels can be named the same way (a fire fighting
  hydraulic calculation, a plumbing water supply calculation). It leads with the four steps (calculate,
  check the take-off, report, write into Revit), then the building's figures, the checks and the 3D
  take-off, then the inputs above the results - one column, never side by side
  (inside the Loads workspace still; the page's frame changed in §21.16).
- **What is selected, and the Changes tables, are SWITCHED OFF - and KEPT.** The Selected card, the
  Changes tables (21.1 to 21.4) and the colour books that paint them are off the page. Their sections
  sit in `index.html` inside templates, which show nothing and run nothing; their code stays in
  `companion.js` behind `SHOW_SELECTION` and `SHOW_CHANGES`, both false. On the server, `SHOW_CHANGES`
  in `heron_companion.py` stops the three places a table was made - a settings change made in the chat,
  the page's Load buttons, and `revit_offer_settings`, which now says the tables are off. **Nothing keeps
  working for them in the background:** the add-in's `HeronLiveState.WatchSelection` is false, so Idling
  reads no selection at all and looks once a second for the model and the view alone; the live file
  carries `"selection": null`. That last part takes effect when the add-in is next deployed. To bring
  either back: set its switch true and move its section out of its template.
- **Report asks where.** A Windows folder window opens where the last report of the project went; the
  folder is kept per project, and the sheet goes straight into it, the run's id in every file name.
- **The sheet opens in the browser.** "Open report" and "Open PDF" open the files that report wrote, in
  a tab of their own, through a key only the paired page holds. The sheet is served so it can run no
  script and sit in no frame.

The 3D view now turns the way the mouse moves, as Revit's orbit does.

### 21.7 The Sprinkler Hydraulic Calculation panel (2026-10-04)

The next panel named the same way, on the owner's word: **Sprinkler Hydraulic Calculation**, from
[docs/46](46-sprinkler-hydraulics-from-the-model.md). One fire protection system read from the model, the
checks on it, the K-factor of each sprinkler type to confirm, the criteria and the fittings' equivalent
lengths with the standard's figure offered beside each, the remote area as ticks with a **Suggest**, then
Calculate, **The network is right** and Report - and a 3D view of the pipes and heads the solve used
(`static/sprinkler3d.js`, Heron's own renderer). The same rules hold: the panel holds data and calls the
hooks the MCP server sets; every number, colour, question and offer is made in `brain/`. **It writes
nothing to Revit** - phase 1 has no Finalize, so it has no `COMPANION_ACTIONS` row. The card shares the
Loads panel's styles.

### 21.8 The Sprinkler Layout panel, and where the Companion button looks (2026-10-06 to 2026-10-18)

> **As built (2026-10-18):**
>
> - **The Sprinkler Layout panel** ([docs/47](47-sprinkler-layout-from-the-model.md) §7, #418): the
>   rooms, each room's plan, then Preview and Apply one level at a time. **Unlike §21.7's panel it
>   writes** - its Apply is `companion_sprinkler_place`, a `COMPANION_ACTIONS` row at `MODIFY` in
>   [`heron_tools.py`](../mcp/server/heron_tools.py), through `revit_change`'s own body. NOT RUN in Revit -
>   [group CG](needs-checking/group-cg.md).
> - **The chat's note the Companion button reads** moved from §21.3's `%LOCALAPPDATA%\Heron\companion`
>   to the user's temporary folder, `%TEMP%\Heron\companion` ([D-135](decisions/D-135.md), #641), so a
>   Microsoft Store Claude's private copy of AppData cannot hide it; and both halves now step out of
>   Revit's own GUID-named temporary folder to find that one ([D-136](decisions/D-136.md), #657). The live
>   file stays in `%LOCALAPPDATA%\Heron\live\` (§6.1). Pressed in Revit 2024 on 2026-10-18 on D-135's code:
>   FAIL ([row 5b-1100](fragment-issues/section-5b-rows-1076-1100.md)); D-136's fix is NOT RUN IN REVIT -
>   [BK14](needs-checking/group-bk.md), [HF4](needs-checking/group-hf.md).

### 21.9 What changed under the page on 2026-10-17 and 18, checked 2026-10-18

Nothing in `mcp/companion/` changed; two decisions about every change from a chat reached the page,
because each of its writes runs `revit_change`'s own body (`_apply_change`, `_apply_table`,
`_loads_finalize`, `_sprinkler_layout_place` in `mcp/server/heron_mcp_server.py`).

| Since | What it means on the page | Evidence |
|---|---|---|
| 2026-10-17, [D-117](decisions/D-117.md) (#547) | A change is kept only from a PROVEN fragment. **The Table's Apply and the Loads panel's Finalize are refused before anything is sent:** `SET_PARAMETER_VALUES_BY_ID` is version 3 and DRAFT since #583 the same day - its proof is owed in [group FE](needs-checking/group-fe.md) - and Finalize's diffusers go through `SET_AIR_TERMINAL_FLOW`, DRAFT with no proof. The Sprinkler Layout's Apply is not affected | `revit_change`, called with each in a cloud container on 2026-10-18, refused it: *"... is DRAFT - no recorded proof stands behind its code ... Nothing was sent to Revit."*; `PLACE_FAMILY_INSTANCES` reads PROVEN (version 3, proof dated 2026-10-17). Recorded as [row 5b-1129](fragment-issues/section-5b-rows-1126-1150.md), open |
| 2026-10-18, [D-138](decisions/D-138.md) (#660) | With *Ask to Keep* on - off by default - Revit asks Keep or Discard for a write from the page as for one from the chat ([D-126](decisions/D-126.md)) | the [README](../mcp/companion/README.md)'s *Changes* row; compiled 2020-2027, **NOT RUN IN REVIT** |

Neither is a new defect of the page: the refusal is Article 11 doing its job. The Table and Finalize work
again when their fragments are PROVEN - [group FE](needs-checking/group-fe.md) for
`SET_PARAMETER_VALUES_BY_ID`, [group AQ](needs-checking/group-aq.md) for `SET_AIR_TERMINAL_FLOW`.

**Read again 2026-11-12, in a cloud container:** `SET_AIR_TERMINAL_FLOW` reads PROVEN on its proof of
2026-10-18. `SET_PARAMETER_VALUES_BY_ID` was signed PROVEN on 2026-11-02 (version 7) and is **DRAFT again
at version 8** since 2026-11-11 - a key with a `*` names many - until
[group NG](needs-checking/group-ng.md) proves it (each card's own header and `proof` block). So the
Table's Apply and Finalize are refused again until then, and neither has been run from the page.

**One thing the chat was told was wrong until 2026-11-11**
([row 5b-1133](fragment-issues/section-5b-rows-1126-1150.md)): the `heron_companion` tool's reply said the
page *"shows the model, the view and the selection ... and changes nothing"*. The Selected card is off
since §21.6, and the page's Apply, Finalize and Place change the model under the same switches as a chat.
The reply and the tool's description say that now - what changes nothing is opening the page - and
`tests/test_companion.py` holds both to it. Tested without Revit; the page was not opened on a PC for it.

### 21.10 The Model Dashboard panel (2026-11-01)

A fifth kind of content, on the owner's word - *"Check always this as a referance and buld the conpnaiban
app with this and what are the ideas you have you can add that aslo okkey"* - with
[BIMLens](https://github.com/IbrahimFahdah/BIMLens) as the reference for ideas. **Studied, never
imported:** its repository holds a README only, with no code and no licence, so nothing of its code,
name, wording or look is in Heron ([D-25](decisions/D-25.md)). One part of how it works is refused - its
page is served from the internet and calls the PC; this page stays served from the PC (README rule 1).
Every idea, phased, is in the work note
[`companion-model-dashboard-2026-11-01`](work-notes/plans/companion-model-dashboard-2026-11-01.md).

**What it shows.** `revit_model_dashboard` (ANALYZE, through `run_fragment_read`) reads the model once
with `REPORT_MODEL_DASHBOARD` - one pass, one JSON string, no transaction - and `brain/heron_model_dashboard.py`
makes everything on the panel:

- **Tiles** - model elements, worksets, warnings, views, sheets, families, Revit links, CAD files, rooms.
- **Bars** - elements by category, by level and by workset; warnings by kind, an error's bar in the error
  colour; views by type. Past twelve bars the rest fold into *Others*.
- **Worth a look** - error warnings, warnings, rooms and Spaces not placed or not enclosed, empty sheets,
  families and group types never placed, CAD imported rather than linked, Revit links not loaded or not
  pinned, closed worksets, elements on no level, then the plain counts: views with no template, views
  off every sheet, in-place families. Each row says why it costs time and where Revit shows it, and
  **Copy IDs** puts its element ids on the clipboard, semicolon-separated, for Manage > Inquiry > Select
  by ID - the page changes nothing in Revit, not even the selection.
- **Refresh** - the modeller's press reads the model again (`_dashboard_refresh`, under the lock every
  tool call holds, the pin's refusal standing). Never on a timer (README rule 3); one read at a time.

**It keeps this page's rules.** The panel holds data and calls one hook; every number, colour and line is
made in `brain/`; model text reaches the page through `textContent`. It writes nothing, so it has no
`COMPANION_ACTIONS` row. **A count, never a verdict** - `heron_modelqa`'s rule: no row calls a model
compliant, clean or healthy, and there is no score. A part the read could not reach is shown as *not
read*, never as zero.

**Proved without Revit:** `tests/test_model_dashboard.py` (the brain), `tests/test_companion.py`'s
Dashboard group (the panel, its routes behind the pairing, Refresh under the lock and never on a timer),
and `tests/test_mcp_serves.py` (served with the SDK's Context; refused when the Companion is off).
**The panel is not run in Revit.** `REPORT_MODEL_DASHBOARD` was DRAFT when this was written, its proof on
a named model with its negative case then owed; its status since is on its card, and a proof of the card
is not a run of the panel.

### 21.11 Select in Revit and Isolate from the Model Dashboard (2026-11-01)

**§18 question 7 asked again, and answered.** §21's table recorded *no Select-in-Revit button in V1*. The
Model Dashboard's plan put the button in its phase 2 and asked the owner first; the owner answered
*"DO IT UNITLE FINISH CONTINEWSLY"*, and then, asked plainly, **confirmed it in the owner's own words on
2026-11-01: *"yes allow select button"*.** §18 question 7 now reads *yes, from the Model Dashboard* - the
three buttons below, on screen only; taking them out would be one revert.

Each *Worth a look* row with element ids gets **Select in Revit** and **Isolate in view**, and the panel
gets **Reset isolate**. **On screen only - nothing in the model changes:**

| Button | What runs | Declared |
|---|---|---|
| Select in Revit | `FILTER_ELEMENTS_BY_ID` with the row's ids (READ, PROVEN) through `revit_read`'s body, then `SET_SELECTION` on what it found (EXECUTE, PROVEN) through `revit_show`'s body | `companion_dashboard_select`, EXECUTE |
| Isolate in view | `revit_isolate_temporary`'s body - Revit's Temporary Hide/Isolate in the active view ([group ES](needs-checking/group-es.md)) | `companion_dashboard_isolate`, EXECUTE |
| Reset isolate | `revit_reset_temporary`'s body | `companion_dashboard_reset`, EXECUTE |

**The page names a row, never ids.** `DashboardPanel.show` takes the row's key and sends the ids its own
read found, so a page - or anything else that reaches the port - cannot hand Revit ids the read did not
find. `_dashboard_show` runs under the lock every tool call holds and only on the model the dashboard was
read from (`_moved_since`); otherwise it sends nothing and says *press Refresh*. One action at a time,
shared with Refresh. A typed id the model no longer holds makes `FILTER_ELEMENTS_BY_ID` refuse the whole
call, naming it, so nothing is selected rather than part of the row.

**Proved without Revit:** `tests/test_companion.py`'s Dashboard group - the hook gets the panel's ids and
identity, not the page's; a row with no ids, an unknown action and a gone chat send nothing; every route
behind the pairing. **Not run in Revit** - with the panel's own read, owed in [group JT](needs-checking/group-jt.md).

### 21.12 The Model Dashboard grows: parameters filled, a filter, since the last read, print, CSV and a demo (2026-11-01)

The rest of the plan's phases 2 and 4 that need no new decision, built the same day on the owner's word
(*"DO IT UNITLE FINISH CONTINEWSLY"*). Each idea came from the BIMLens study
([work note](work-notes/plans/companion-model-dashboard-2026-11-01.md)) and is Heron's own.

- **Parameters filled.** `revit_model_dashboard` takes `parameters` - *"Mark, Fire Rating"* - and the
  panel has a box for them that Refresh sends. `REPORT_MODEL_DASHBOARD` counts, per category, how many
  elements have each one **filled, empty, or not at all** - `heron_modelqa`'s three states, never merged:
  empty is a value nobody typed, missing is a parameter the category does not carry. Each parameter left
  empty becomes a *Worth a look* row whose ids Select and Isolate use.
- **A filter** - words, and the row's state. The page's own: it hides rows and bars on what the brain
  already sent, and reads nothing from Revit.
- **Since the last read.** With a project key (D-113), each read is kept beside the project's other
  answers - **numbers only**, no element ids or names - and the next read lists what moved: elements,
  warnings, sheets, rooms, families, and the ten categories that moved most. A part not read in either
  read is never compared; with nowhere to keep it, the panel says so and is shown all the same.
- **Print / PDF and CSV.** Print shows the dashboard alone, without its buttons - Save as PDF is the
  browser's. The CSV is made in the page from what the brain sent; a cell that starts like a formula
  (`= + - @`) is prefixed, so a spreadsheet shows model text and never runs it.
- **The demo.** The empty panel offers *Try the demo*: an invented model made in `brain/` through a hook
  the server sets. It is marked DEMO, never kept or compared, never replaces a read of the modeller's
  model, and nothing on it reaches Revit - not even Reset.

**Not built, and why:** *the model has changed - Refresh* needs the add-in to watch for changes, which
amends [D-09](decisions/D-09.md) a second time (D-108 allowed `Idling` for the selection and nothing
else) - the owner's decision, asked in the work note. A whole-model 3D view is phase 6.

**Proved without Revit:** `tests/test_model_dashboard.py` and `tests/test_companion.py`; the page driven
in Chromium with sample data - the fill table, the filter, the CSV download and the print view.
**Not run in Revit** - the fill-rate's run is owed in [group JT](needs-checking/group-jt.md).

### 21.13 A 3D view of the model in the Model Dashboard (2026-11-01)

Asked by the owner: *"3D VIEWS ALOS ADD IN THE COMPANION APP ??"* - the plan's phase 6, and the idea
BIMLens shows as its 3D viewer, re-made Heron's way.

- **The read.** `REPORT_MODEL_GEOMETRY` (READ, DRAFT) reads the shapes at coarse detail, within a triangle
  limit: by default **what Revit's active 3D view shows** - its section box and hidden categories
  respected, and temporary hide expected to be (row JU12 measures it), so the modeller decides how much is
  read - or the whole model. Metres, by the
  fixed factor, so every release reads the same. Nothing in the model changes.
- **The brain.** `brain/heron_model_view.py` checks every triangle names a point its element has - a
  damaged read is refused whole, never drawn half right - and decides every colour: fixed ones for the
  categories a modeller reads by colour (ducts blue, pipes green, sprinklers red), an even hue step for
  the rest, the same colour for the same category every time. What the limit left out is said.
- **The page.** `static/model3d.js` is Heron's own WebGL - no library, nothing from the internet, like the
  Loads and Sprinkler panels' 3D views. Drag to turn, right-drag or Shift to pan, wheel to zoom, Fit.
  **A click picks an element** - a second pass paints each element in its own colour code and the pixel
  under the click names it - and shows its category and id with **Select in Revit** and **Copy ID**.
  **Show in 3D** on a *Worth a look* row lights its elements up and fades the rest.
- **Load 3D** - *active 3D view* or *whole model* - is the modeller's own press, under the lock every tool
  call holds, never on a timer; `revit_model_dashboard` takes `view3d` for the chat. The shapes are held
  apart from the rest of the panel and fetched only when they change - they can be megabytes. A click's
  Select sends only an id the panel's own 3D read found. Not on the DEMO, which has no shapes.

**Proved without Revit:** `tests/test_model_view.py` (the brain - damaged reads refused, colours stable
and distinct); `tests/test_companion.py`'s Dashboard group (the routes behind the pairing, the shapes kept
out of the state, Select by the 3D read's own ids); and the page driven in headless Chromium - drawn,
turned, an element picked and highlighted. **Not run in Revit**: the fragment's proof is owed in
[group JU](needs-checking/group-ju.md).

**Recorded for the owner, not decided here** (from the fragment's author):
- **How big a read is.** About 5 MB at the default limit of 150,000 triangles, estimated near 17 MB at the
  500,000 ceiling. Through the dashboard it stays on the page; asked through `revit_read` directly, all of
  it is printed into the chat - the card says so.
- **Revit's 60-second stop - answered: *"Yes, stop at ~40 s"*.** Version 2 watches the clock
  (`Environment.TickCount`, in every release's core library) and **stops itself at `timeLimitSeconds`, 40 by
  default**, handing back what it has drawn, largest elements first; `stopped` says which limit ended the
  read - `triangles` or `time` - and the page says so. Refused below 5 or above 55. With the default 60 s
  `revit.operationTimeoutSeconds` the add-in stops a fragment at 50 s, so a limit above about 45 s will
  usually lose to that stop and return nothing - row JU17 records which comes first.
- **The active-view scope uses the view's own detail level**, because Revit refuses `Options.View` and
  `Options.DetailLevel` together; pipes and ducts that come back as lines are read again at Fine (JU6).

### 21.14 Colour Revit's active view from the Model Dashboard (2026-11-01)

The plan's phase 5, first part, on the owner's *"CONTINEW UNTILE ALL FINISH"* - BIMLens's *colour the model
by a chart*, re-made the Heron way. **It is a change** - to the active view's graphics, never to an
element's data:

- **Colour the view** - type a parameter as Revit shows it (*System Type*, *Fire Rating*, *Level*).
  `FILTER_ELEMENTS_BY_CATEGORY` with `inViewOnly` reads what the active view shows (READ - it took
  over `SELECT_VISIBLE_IN_VIEW`, merged into it on 2026-11-01); `COLOR_BY_PARAMETER` gives
  every distinct value its own colour, the same colours every run, a blank its own group (MODIFY, PROVEN).
- **Clear colours** - `RESET_GRAPHIC_OVERRIDES` on the same elements (MODIFY, PROVEN). A category's own
  colour is not touched; only the per-element ones come off.

Both run `revit_change`'s own body (`_dashboard_colour`): the gate, the Changes switch, the pin, **one named entry in Revit's undo list**, and Revit's Keep or Discard while *Ask to
Keep* is on (D-126). The page asks the modeller first; only on the model the dashboard was read from;
never on the DEMO. Declared `companion_dashboard_colour` and `companion_dashboard_clear_colours`, MODIFY.

**Not built from phase 5, and why:** *fix from a row* (fill a parameter, rename to the standard, move to
a workset) needs `SET_PARAMETER_VALUES_BY_ID` PROVEN first (version 8 is DRAFT until
[group NG](needs-checking/group-ng.md) is run; read 2026-11-12) and the owner's word on which fixes; *purge unused families* is destructive - Article 7 asks the owner's yes
for that exact job, so it is not offered as a button.

**Proved without Revit:** `tests/test_companion.py` - the hook gets the parameter and the read's model,
the demo and an empty name change nothing, the route is behind the pairing, the server goes through
`revit_change` under the lock. **Not run in Revit** - group JT row JT27.

### 21.15 "The model has changed - press Refresh" (2026-11-01)

The plan's last phase-2 item, on the owner's word ([D-147](decisions/D-147.md), amending D-09): *"Yes, add
it"*. The add-in **counts** every committed change to each model on Revit's `DocumentChanged` - nothing
read, nothing written in the event - and the once-a-second `Idling` check writes the count for the model
in front to the live file as `changes`. The dashboard keeps the count at its read (`live_changes`, right
after a good read); on the state poll the page already makes, it shows *The model has changed in Revit
since this read - press Refresh* once the live count is higher for the same model. **It never refreshes by
itself**, and it asks Revit nothing. Heron's own changes count too - a colour from the page, a change from
the chat - since the page then shows the model as it was before them.

Until the add-in is redeployed the live file has no `changes` and the page shows no note - never a wrong
one. **Compiled 2020-2027** (`tools/check-compile.py`, `tools/check-api-surface.py`); **not run in Revit** -
[group JT](needs-checking/group-jt.md) row JT28.

### 21.16 The page redesigned: a sidebar, one workspace at a time, desktop only (2026-11-01)

On the owner's word - *"redesign completely ... it should be user friendly and easily understandable ...
we will not use the companion app on mobile, so you can remove the mobile version"*. **What changed is the
page's frame, not what any panel does or says it does:** every route, hook, number and rule is as before.

- **Workspaces, not one long scroll.** The five panels used to stack in one column about 10,800 px tall.
  A dark sidebar now lists them - Model Dashboard, HVAC Loads, Sprinkler Hydraulics, Sprinkler Layout,
  Element Table - and one is shown at a time (Alt+1 to Alt+5 also switch). Each says `Empty`, `Ready` or
  `New` beside its name. A workspace that gets its first data while the open one is empty is opened for
  you; otherwise it is only marked `New`, never pulled in front of what the modeller is doing. The
  Sprinkler Hydraulic and Sprinkler Layout panels are no longer hidden until the chat opens them - they are
  always in the sidebar, empty until then.
- **Always in sight.** A bar across the top keeps which Revit, which model, which view and how long ago,
  with the connection pill; the model name is clipped with its full text in a tooltip.
- **A workspace says what it is before it has anything.** Each empty workspace shows three plain steps
  and the sentence to say in the chat, with a Copy button. The Model Dashboard's demo button is there too.
- **Long workspaces get a "Jump to" row** of links to their own headings (built from what is on screen).
- **Activity** is a button in the sidebar that opens a drawer on the right (Esc closes it), no longer a
  bubble over the page.
- **Look** (*replaced by §21.19, the brand's colours*)**:** soft cards on a pale page, one neon-blue accent (`#00AEEF`; buttons and links use a darker blue
  so white text on them reads), orange for warnings only, red for danger only, green for done. Segoe UI,
  Consolas for ids. Light and dark, from Windows or the sidebar switch.
- **Desktop only.** Every phone and tablet rule is gone (the `max-width` and `pointer: coarse` queries, the
  touch-action rules, the viewport tag). The one adjustment left is for a window snapped to half a
  monitor: under 1280 px the sidebar keeps only its icons, and under 900 px the page scrolls sideways.
- **The owner's 2026-10-04 "one column, never side by side" (§21.6) still holds inside the Loads
  workspace** - inputs above results. What it ruled out for the whole page is replaced by the sidebar.

**Proved without Revit:** `tests/test_companion.py` passes, with a new group for the frame (five
workspaces, one at a time, no phone rule left). Looked at in headless Chromium against sample data in every
workspace, in light and dark, at 1440 and 1000 px wide. **A fault the redesign made, found that way and
fixed:** a 3D view drawn while its workspace was hidden had no size, so it stayed blank when the workspace
was opened; showing a workspace now tells the views to draw again. The Loads and Sprinkler 3D views were
then seen drawing (software WebGL, sample buildings). **Not seen:** the Model Dashboard's own 3D view in
the new frame (it needs a real 3D read), and anything in Revit's browser or on the owner's PC.

### 21.17 The 3D view's own tools (2026-11-07)

On the owner's word - *"you can update like also like this [BIMLens] ... in the companion it need to come
like this also 3D views dashboards like this"*. The 3D view of §21.13 gets the tools BIMLens's viewer has,
re-made Heron's way. **All of them are the page's alone: nothing is read from Revit, nothing in Revit
changes, and no new route or `COMPANION_ACTIONS` row was added.**

- **A toolbar over the view** - **Fit**; **Top** (looks down, like a plan), **Front** (from the south),
  **Side** (from the east) and **3D** (the usual corner view); **Zoom to lit** frames whatever a row, a bar
  or a click lit up.
- **Cut** - a slider that hides everything above a height, to look inside a storey. The height it shows
  is in metres from Revit's internal origin (the read's `offset` added back). *off* draws everything.
- **Categories on and off** - the legend under the view is now a switch: a click hides or shows that
  category, **Only** shows it alone, **Show all categories** brings them back. A hidden category is
  neither drawn nor picked - both the draw and the pick pass honour it.
- **Save picture** - a PNG of exactly what is on screen, made in the browser and saved on this PC.
- **Full screen** - the view fills the screen; Esc comes back.
- The duplicate **Fit** beside *Load 3D* went to the toolbar; *Clear highlight* stays there.

A new 3D read starts with every category shown and no cut. The colours are still the brain's
(`heron_model_view`); the page only hides, cuts and frames.

**Proved without Revit:** `tests/test_companion.py`'s Dashboard group (the tools are there, the view
fetches only its own shapes, a hidden category is honoured by both passes, the legend is the switch);
and the page driven in headless Chromium against an invented three-storey model - Top, the cut at 6.00 m,
walls hidden, ducts alone, show all, zoom to one lit element, and a picture saved (`Heron 3D view.png`),
no page error. **Not seen** in Revit's browser or on the owner's PC, nor on a real model's 3D read.

### 21.18 Rooms as volumes, colour by material, and a tidier dashboard (2026-11-07)

On the owner's word - *"add rooms as volumes and material colours also and make the model dashbord also
good"*. The two 3D ideas left over from BIMLens's viewer, and the dashboard page made easier to read.

**The read changed, so it is DRAFT again.** `REPORT_MODEL_GEOMETRY` version 3 (group JU, rows JU18 to JU22):

- **Rooms as volumes** - an optional `rooms` draws placed Rooms and MEP Spaces as the closed shell Revit
  computes for each (`ClosedShell`), from the whole model because a 3D view shows no rooms, left out by the
  section box like everything else. An unplaced or unenclosed room has no shell and is counted, never drawn.
- **Each face's material** - every triangle carries its face's material, or the category's where the face
  has none (Revit's *By Category*), listed once with its **shading colour** (Graphics > Shading in the
  Material Browser - what a Shaded view shows) and its transparency.

The C# moved, so the 2026-11-02 proof is stale: the card is back at DRAFT until JU18, JU20 and JU21 pass on a
named model, with the earlier rows run again. It compiles on all eight releases, 2020 to 2027.

**The brain** (`heron_model_view`) checks every material index names one the read listed - a damaged read is
refused whole - keeps a damaged colour in its place with a grey stand-in, and makes the material legend
(by triangles covered) and the rooms count. A version-2 read still draws, by category only.

**The page:**
- **Rooms and spaces as volumes** - a tick box beside *Load 3D*, on by default; the rooms are drawn
  see-through in the brand's Accent orange (D-149 - spaces too, kept apart in the legend), so what stands inside them still shows. They appear in the
  category legend marked *see-through* and can be hidden or shown alone like any category.
- **Colour by Category | Material** - Material colours every face in its material's shading colour, glass
  and other transparent materials see-through, with a material legend. Greyed out for a read with no
  materials.
- **See-through drawing** - a solid pass, then a see-through pass that writes no depth. A click picks the
  solid element under it first; a room answers only where nothing solid is. The near plane now follows the
  model, so faces a few centimetres apart no longer flicker (some browsers give only 16 bits of depth).
- **The dashboard, reordered** - the 3D view now comes right under the tiles and charts, not under the
  long *Worth a look* list; the canvas sits inside its own section, under its buttons. *Worth a look* opens
  with one line of counts (worth a look, counts only, not read, found nothing) - counts of rows, never a
  verdict - lays its rows in two columns, and folds the checks that found nothing under one line (the
  filter opens it). Each part has a clear heading; the subtitle said twice is said once.

**Proved without Revit:** `tests/test_model_view.py` (materials and volumes read, a material the read did
not list refused, a damaged colour kept in place, the room's volume not counted as a material) and
`tests/test_companion.py` (the rooms option reaches the hook only as an exact `true`; the page state carries
the material legend, never each element's materials). Driven in headless Chromium against an invented
three-storey model with brick, concrete, glass and six rooms: category and material colouring, rooms and
glass see-through with no stripes, a cut into the ground floor, picks of a window, a wall and a floor, and
the reordered page, with no page error. **A fault found that way and fixed:** the page's 3D summary did not
carry the material fields, so *Material* stayed greyed out. **Not run in Revit**, and not seen on a real
model's read.

**Later the same day - brand colours for rooms and spaces.** On the owner's *"use brand colours for rooms
and spaces"* (D-149): the soft green and blue were not in the brand palette, so rooms and spaces are now
drawn in **Accent** (`#FD641A`), see-through - a see-through brand colour is in the palette, a new hex is
not. Success, Warning and Error mean a state and Accent Light is only a gradient's end, so none of them;
Ink and Mist each vanish on one of the page's two themes. Rooms and spaces share the colour and stay apart
in the legend, each hidden or shown alone. `tools/check-brand.py` no longer names either colour.

### 21.19 The Companion page in the brand's colours (2026-11-07)

On the owner's word - *"use brand colours for the whole companion page"* ([D-149](decisions/D-149.md),
[`docs/brand`](brand/README.md)). It replaces §21.16's *Look* line (a neon-blue accent on a pale blue-grey
page): every colour the page itself draws is now one of the brand kit's, or one of them see-through.

- **Light page:** Mist background, White cards, Ink text (secondary text Ink at 72 %, quiet text 55 %,
  lines 14 %, as the brand's status design sets them). **Dark page:** Ink background, Surface cards, Mist
  text at the same strengths.
- **The sidebar is Ink** in both themes, with Mist text; the workspace you are in is marked in Accent.
- **The logo** in the sidebar is the brand's heron mark (`docs/brand/heron-mark-white.svg`, inlined - the
  page loads nothing from elsewhere), White on an Accent tile like the brand's orange app icon; the home-made
  "H" is gone.
- **Accent** (`#FD641A`) is the one highlight - the main buttons (White text on them, as the kit says),
  focus rings, links, "you are here", the logo mark. **Success**, **Warning** and **Error** only mean done,
  needs attention and failed. On the light page a status colour used for *text* is mixed with Ink so it
  stays readable; on the dark page it is drawn as the kit draws it.
- **The Model Dashboard's charts** draw their bars in Ink (the theme's text colour), *Others* fainter and a
  bar of errors in Error, so Accent stays the one highlight. *Worth a look* is Warning, *none found*
  Success, a plain count and a part not read see-through Ink. The page draws Ink as the theme's own text
  colour - Ink on the light page, Mist on the dark one - because that is what the brand says Ink is for.
- **The 3D views:** the pick highlight is Accent, pass / fail / missing are Success / Error / Warning,
  labels are Ink on White, and the Model Dashboard 3D background is Mist (Ink on the dark page).
- **Kept outside the palette, on the owner's answer** - asked before the work: the 3D views' category
  colours (ducts blue, pipes green...), treated as the model's colours; the default paint colour; and the
  renderers' grey fallbacks. Listed in [`docs/brand` - Not the brand](brand/README.md).

**Proved without Revit:** every Companion and brain test passes; `tools/check-brand.py` names nothing in the
Companion's page files but the colours listed as outside the palette; and the page was looked at in
headless Chromium, light and dark. **Not seen** in Revit's browser or on the owner's PC.

### 21.20 Tabs instead of one long page - the page made easy to use (2026-11-07)

On the owner's word - *"it is not user friendly ... make it a powerful, user friendly thing ... everything you
can rearrange"*. **What the page does is unchanged: every route, hook, number and rule is as before.** What
changed is how it is laid out, after looking at every workspace full of sample data:

| Workspace | Before | After |
|---|---|---|
| Model Dashboard | one scroll of about 3,000 px | **Overview · Issues · 3D view · Parameters** - the Overview fits a screen |
| HVAC Loads | about 2,000 px | **Results · 3D take-off · Inputs · Checks** |
| Sprinkler Hydraulics | about 5,000 px, a two-line *Jump to* row, tables cut off at the right | **Design inputs · Remote area & spacing · Fire water · 3D · Checks** |

- **A workspace's header stays** - its title, which model and when, the steps (Calculate, Check, Report...),
  the key figures and the main buttons - and the rest is in tabs, one job each. The tab bar sticks under the
  top bar while a long tab scrolls. A tab says when something needs a look: *Issues 11*, *Checks 1* (a
  failed check). The tab you were on is remembered per workspace, in this browser only. *Jump to* is gone
  from these three; Sprinkler Layout and the Element Table are short and keep it.
- **The tabs only show and hide what each panel already drew** (`TABS` and `tabsSync` in `companion.js`):
  nothing is read from Heron or Revit, they run on no timer of their own, and they hide with a class so a
  panel's own `hidden` is never touched. A panel that redraws gets its tabs back before the next paint.
- **The Model Dashboard, rearranged:** the header row keeps Refresh, Reset isolate, Print / PDF and Download
  CSV. *Extra charts* (the board) moved under the charts it adds and reads the model at once when chosen - the
  modeller's own press, never a timer. The parameters to check moved into **Parameters**, with their own
  *Check these* button, beside *Colour Revit's active view*. The search moved into **Issues** and searches the
  rows there; the *11 worth a look · 3 counts only · 3 found nothing* chips are buttons that filter the list.
  **Show in 3D** opens the 3D tab.
- **The 3D tab is laid out as a viewer:** the drawing takes the room - the height of the window - and its
  controls sit in a panel beside it: *Colour by*, the categories as a list (hide, show, Only), what was
  picked, and the read's figures.
- **Input tables wrap like a form:** in Sprinkler Hydraulics and Sprinkler Layout a long *Why* or *A standard
  offers* wraps in its column; only a box to type in keeps its width. Before, the last column was squeezed
  to a few letters and every row stood a dozen lines tall.
- **HVAC Loads:** clicking a Space's name opens the 3D take-off tab with that Space alone.

**Proved without Revit:** `tests/test_companion.py` passes with a new group for the tabs (each workspace's
tabs, nothing read and no timer, the bar never counted as a part, Show in 3D opens the 3D tab, no *Jump to*
where there are tabs). The page was driven in headless Chromium with sample data in the dashboard, loads and
sprinkler workspaces - every tab of each opened and measured, the tab bar seen sticking, a chip filtering the
rows, light and dark, 1440 and 1000 px wide - with no page error. **Faults found that way and fixed:** the tab
bar counted itself as part of the Overview and hid with it; and drawn inside a panel's box it stopped
sticking at that box's end, so the boxes now take no part in the layout. **Not seen** in Revit's browser or on
the owner's PC.

### 21.21 Sprinkler Layout, the Element Table and the frame made easy to use (2026-11-07)

On the owner's word - *"make sprinkler layout and element table user friendly too ... all whatever inside the
companion app"*. The rest of §21.20's work: the two workspaces it left as they were, and the page's frame.
**Every route, hook, number and rule is as before.**

- **Sprinkler Layout - one card a room.** The rooms were a table, with their plans in a separate row of
  drawings underneath, matched up by name. Now each room is a card: its name, level and heads already there,
  its result (*asked*, *skipped*, a pass or a fail, and how many new heads) with an edge in Success, Warning
  or Error; its plan beside its three answers - hazard class, ceiling height, branch angle - each with what
  the model holds under it; why it was skipped; and *Each head, as NFPA 13 measures it*. The fields and what
  they are bound to are unchanged.
- **Element Table - an action bar.** Pinned under the top bar: **Find** (an element id or any value - it hides
  the rows that do not hold the words, reading nothing), how many rows show, **Discard edits** (puts every
  cell back; nothing is sent) and **Apply N change(s)** - no longer a long scroll down. The bar's edge turns
  Accent while there are edits. The header row sticks inside the table, which is now the height of the
  window. A *Category*, *Family* or *Type* column no row fills is left out; the element id always shows.
  **Fill-down never fills a row the search hides** - what is changed is what is seen; an edit made before a
  search is kept and still applied.
- **The frame:** with no Revit connected the top bar says *No Revit connected* in one line, not four dashes;
  and the *Jump to* row is gone from every workspace - the big ones have tabs (§21.20), the rest are short.

**Proved without Revit:** `tests/test_companion.py` passes with a new group (the bar, Find and Discard read
and send nothing - only Apply reaches Revit; fill-down skips hidden rows; empty fixed columns left out; one
card a room with its bindings kept; the one-line top bar). Driven in headless Chromium with sample data: a
cell edited, *access* found - 5 of 14 rows, *Apply 1 change(s)*; three room cards with their plans; no page
error. **Not seen** in Revit's browser or on the owner's PC.

### 21.22 The QA Checklist workspace (2026-11-08)

On the owner's word - *"QAQC Checklist. We need it ... We can add also in the companion app also"* - a sixth
workspace, **QA Checklist**, beside the Model Dashboard. Designed and recorded in
[docs/50](50-qa-checklists.md) ([D-152](decisions/D-152.md), proposed); what it adds to the page:

- **What it shows:** the modeller's saved checklists, **Run**, and the last run's rows - the sentence, the
  rule, the value read, PASS, FAIL or NOT RUN as a badge in the brand's Success, Error and Warning, and why.
  CSV and Print / PDF as the dashboard makes them, from the rows Heron sent.
- **Run is a read, pressed:** `ChecklistPanel.run` calls the server's `_checklist_run_page`, which reads the
  model check by check through `revit_read`'s own body. **The lock every tool call holds is taken for each
  check's read only**, so the pipe is never held longer than the dashboard's one read. One run at a time; a
  second press is told so in words. Each row reaches the page as it is done.
- **Select in Revit is §21.11's route**: `ChecklistPanel.show` sends `_dashboard_show` the ids the run
  found, through `_checklist_show` for its own refusal words - the page names the row's number and the run's
  token, never ids - and only for a row whose ids all arrived, of the run the page still shows.
- **One run at a time, chat and page:** a chat's `heron_checklist` run claims the same busy flag.
- **Routes:** `GET /api/checklist`, `POST /api/checklist/run` and `/api/checklist/show`, each behind
  `_api_ok` - the cookie, the header and, for a POST, the page's Origin.

**Proved without Revit:** `tests/test_companion.py`'s QA Checklist group. **Not run in Revit** -
[group MV](needs-checking/group-mv.md).

### 21.23 Duplicate Marks on the Model Dashboard (2026-12-03)

On the owner's yes to *"duplicate marks only"* (WN-70, issue
[#1013](https://github.com/Ajmalpshaik/Heron-AI/issues/1013), 2026-12-03) - phase 2's last read row; rule
checks, zoom to and clicking a bar stay held. A seventh board, **Duplicate marks** (`board=marks`), made of
the read the dashboard already makes: `REPORT_MODEL_DASHBOARD`'s breakdowns (§21.12), one a category -
doors, windows, mechanical and electrical equipment, plumbing and lighting fixtures, air terminals and
sprinklers - grouped by the Mark itself (`ALL_MODEL_MARK`, so in any Revit language). No new fragment and
no C# change.

- **A duplicate is a Mark two or more elements of ONE category share** - the way Revit's own warning
  judges it; a door and a window both marked 1 are not one. **A blank is not a duplicate**: a Mark nobody
  typed is counted by the fill-rate (§21.12), never here - `FIND_DUPLICATE_VALUES`' rule.
- **Each category is a row worth a look**: how many elements share a Mark, the first five marks with their
  counts, and the ids for Select and Isolate. A category the read could not make says **not read**, never
  *none found*. The board's charts keep only the marks used twice or more.
- **Decided in** `brain/heron_model_dashboard.py` (`BOARDS`, `DUPLICATE_BOARDS`, `duplicate_rows`); the page
  draws what comes back.

**Proved without Revit:** `tests/test_model_dashboard.py`'s duplicate-marks test - a blank and a mark on one
door are left out, a category not read is said. **Not run in Revit** - NEEDS-CHECKING
[Group SI](needs-checking/group-si.md), SI3.
