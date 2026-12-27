# mcp/ — Part 2, Heron MCP

**The bridge between the AI host and Revit.** Runs *outside* Revit.

| | |
|---|---|
| Language | Python |
| Runs | as a normal process on the user's PC. **Off Windows** - a cloud session - it serves only its library tools (`heron_tools.LIBRARY`) and no `revit_` tool, because no Revit can be there ([D-132](../docs/DECISIONS.md)). With no knowledge folder named there, it keeps its index in a derived folder of its own, `heron_brain.library_store()` ([D-153](../docs/decisions/D-153.md), Proposed) |
| Changing it needs | no rebuild and no Revit restart — the chat closed and reopened, which starts a new server (rule 5) |
| Talks to | Claude Code over MCP (stdio) · the Revit add-in over a **local named pipe** |

## What's here

| | Does |
|---|---|
| `client/` | Bridge discovery and the pipe client (`heron_bridge_client.py`) — finds connected Revits, verifies each answers — and `heron_config.py`, the same settings file the add-in reads, read from this side. The client is a command line too; its header lists every command, among them `doctor`, `try-once` (a `DRAFT`'s one run behind Revit's Keep or Discard box, [D-119](../docs/DECISIONS.md)) and `stop` (stops Heron in one Revit until it restarts, [D-129](../docs/DECISIONS.md), [D-130](../docs/DECISIONS.md); with two Revits connected it needs `--session <pid>` and otherwise sends nothing, [row 5b-1094](../docs/fragment-issues/section-5b-rows-1076-1100.md)) |
| `server/` | The MCP server. [`heron_mcp_server.py`](server/heron_mcp_server.py) is the file a host starts — Step 3, extended since. Every tool is an `@server.tool()` function in one of the files `heron_tools.SERVER_FILES` lists: that entry file, which holds most of them, and since 2026-11-11 [`heron_inventory.py`](server/heron_inventory.py), the inventory reads from `revit_phases` to `revit_groups` ([row 5b-1555](../docs/fragment-issues/section-5b-rows-1551-1575.md)). What those files share - the server object, this chat's binding, pin and approval, the lock - is defined once, in [`heron_server_core.py`](server/heron_server_core.py). Since 2026-11-24 three more files on that list hold helpers moved out of the entry file whole and no tool - [`heron_fragment_values.py`](server/heron_fragment_values.py), [`heron_pinned_model.py`](server/heron_pinned_model.py) and [`heron_why_facts.py`](server/heron_why_facts.py), in the table [below](#the-modules-beside-the-server--as-built-2026-10-18). **Three of the tools are the doors to the fragment library** — `revit_read` (nothing above `ANALYZE`, no transaction open), `revit_show` (nothing above `EXECUTE`: select, zoom, open a view) and `revit_change` (any live capability - its status is a label the reply says, never a gate ([D-249](../docs/decisions/D-249.md)) - behind the *Changes* switch, inside one named `TransactionGroup`, and Revit asks Keep or Discard while *Ask to Keep* is on - a switch in Heron's Settings window since 2026-11-07, [D-150](../docs/decisions/D-150.md) - [D-126](../docs/DECISIONS.md), [D-138](../docs/DECISIONS.md); a capability declared `READ` or `ANALYZE` is refused there and sent to `revit_read`, [row 5b-1161](../docs/fragment-issues/section-5b-rows-1151-1175.md)). Each takes a capability, or the user's own words, and never a fragment's id ([docs/04 §8](../docs/04-heron-mcp.md)). **Each says how its call ended in one fixed word** - `outcome: KEPT`, `REFUSED`, `OUTCOME UNKNOWN` and the rest - on the second line of its reply and as `heron/outcome` in the result's `_meta`; the words are one table, `heron_server_core.OUTCOMES`, and the tools that say one are `heron_tools.STATES_OUTCOME` ([docs/04 §8.12](../docs/04-heron-mcp.md), [row 5b-1159](../docs/fragment-issues/section-5b-rows-1151-1175.md)). The other modules in the folder are in the table [below](#the-modules-beside-the-server--as-built-2026-10-18); list them with `ls server/` |
| [`companion/`](companion/README.md) | **The Heron Companion page** ([D-108](../docs/DECISIONS.md), [docs/40](../docs/40-heron-companion.md)). A small web server started inside this process when the chat calls `heron_companion`, on `127.0.0.1` only. It **shows** which Revit, model and view are in front, from the add-in's live file, and what the chat asked Heron to do; it holds the element table and the HVAC load, sprinkler hydraulic and sprinkler layout panels, whose Apply runs through `revit_change`'s own path. The selection card and the after-change tables are switched off and kept ([docs/40 §21.6](../docs/40-heron-companion.md)). It never talks to any AI and never prints to stdout |
| [`server/heron_tools.py`](server/heron_tools.py) | **What each tool can do, and the one place that says so.** Its risk is what the add-in's gate is checked against; the MCP safety labels a host sees (with what a tool keeps outside the model, `KEEPS`, and the title a modeller reads, `TITLES` - [D-202](../docs/decisions/D-202.md)), `revit_read`'s ceiling (nothing above `ANALYZE`) and `revit_show`'s (nothing above `EXECUTE`) are **derived** from it, never typed at a tool ([docs/04 §8](../docs/04-heron-mcp.md)). The list: `python server/heron_tools.py`; a served tool missing from it fails closed rather than defaulting to READ (`tests/test_tool_registry.py`). Two short lists live there too: `ALWAYS_LOADED`, the few tools a chat is given before it asks, held to a size budget ([D-118](../docs/DECISIONS.md)) - every other one is a search away - and `LIBRARY`, the only tools served off Windows ([D-132](../docs/DECISIONS.md)). **And which files the server's source is:** `SERVER_FILES`, one list, the entry file last. The server cannot be imported without the MCP SDK, so `heron_diagnose`, `tools/generate-api-docs.py` and the suites read its source instead - through `server_text()` (the listed files as one text) or `server_files()` (their paths, for a reader that must say which file), never by a path typed where it is read ([row 5b-1542](../docs/fragment-issues/section-5b-rows-1526-1550.md)). A file in `server/` that registers a tool and is not on the list fails `tests/test_tool_registry.py` |
| [`server/heron_brain.py`](server/heron_brain.py) | **The one place this side reaches `brain/`** — Step 14. It started with three tools on it — what Heron knows how to do, who provides a capability, and which capability a sentence needs — and there are more now. **Derive how many** rather than reading a figure here: `grep -c 'brain\.' server/heron_server_core.py server/heron_fragment_values.py server/heron_pinned_model.py server/heron_why_facts.py server/heron_inventory.py server/heron_mcp_server.py` counts the calls in each of the files `heron_tools.SERVER_FILES` lists - the entry file alone, which this line named until 2026-11-12, leaves out the core's since the split - and the tools are the `@server.tool()` functions around them |

## The tools in groups — as built (2026-10-18)

Every tool is on the server's side of the pipe. The ones that reach Revit cross it to the add-in, and the
add-in's gate decides by the owner's switches. The groups are a reading aid. The complete list, with each
tool's level, is `python server/heron_tools.py`. The doors and their rules, side by side, are
[docs/04 §8.0](../docs/04-heron-mcp.md#80-the-tools-at-a-glance--as-built-2026-10-18).

```mermaid
flowchart TD
    CC(["<b>Claude Code</b><br/>the host"])
    S["<b>Heron MCP server</b><br/>heron_mcp_server.py"]
    K["<b>Know the job</b><br/>heron_lookup · heron_method<br/>READ · also off Windows"]
    W["<b>Work it out</b><br/>heron_hvac · heron_fire · loads<br/>READ · ANALYZE"]
    R["<b>Read the model</b><br/>revit_read · revit_levels<br/>READ · ANALYZE"]
    SH["<b>Show on screen</b><br/>revit_show · select · isolate<br/>EXECUTE"]
    C["<b>Change the model</b><br/>revit_change · revit_apply_move · revit_undo_last<br/>MODIFY and above · needs Changes"]
    H["<b>Connect and check</b><br/>revit_health · revit_use_session · revit_release<br/>READ"]
    AD["<b>Heron add-in in Revit</b><br/>the gate reads the switches"]

    CC ==>|MCP · stdio| S
    S --> K
    S --> W
    S --> R
    S --> SH
    S --> C
    S --> H
    R ==>|named pipe · this PC| AD
    SH ==> AD
    C ==> AD
    H ==> AD
    W -.->|loads and sprinklers read the model| AD

    classDef host fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef brain fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    class CC host
    class S,K,W,R,SH,C,H brain
    class AD addin
```

<details>
<summary>Same thing as plain text</summary>

```text
Claude Code (host) --MCP, stdio--> Heron MCP server (heron_mcp_server.py)

  Know the job        heron_lookup, heron_method, ...      READ; heron_tools.LIBRARY is served off Windows too
  Work it out         heron_hvac, heron_fire, loads,       READ, ANALYZE; the loads and sprinkler tools
                      sprinklers                           read the model, none changes it
  Read the model      revit_read, revit_levels, ...        READ, ANALYZE
  Show on screen      revit_show, select, isolate          EXECUTE
  Change the model    revit_change, revit_apply_move,      MODIFY and above; needs Changes on.
                      revit_undo_last                      revit_undo_last sends Revit's own Undo for
                                                           Heron's last kept change (D-157)
                      revit_change with dry_run            runs it and rolls it back, for a job a rollback
                                                           takes back whole: MODIFY, or SUGGEST (D-155)
  Connect and check   revit_health, revit_use_session,     READ; revit_release frees this chat's
                      revit_release                        hold on a model (D-141)

Everything that reaches Revit --named pipe, this PC only--> Heron add-in, whose gate reads the switches
```

</details>

## The modules beside the server — as built (2026-10-18)

Besides `heron_tools.py` and `heron_brain.py`, which have rows above. *Used by* was found with `grep` on
2026-10-18 - the first two rows on 2026-11-11, when they were cut out of the entry file, and the three after them on 2026-11-24. A module only its
own command line and its tests reach is not called by a chat.

**A tool that moves to a file of its own** takes what it shares from `heron_server_core`, never from the entry
file; its file joins `heron_tools.SERVER_FILES` before the entry file; and the entry file imports it above its
`__main__` block. `tests/test_tool_registry.py` and `tests/test_api_docs.py` hold all three.

**Where that import stands is the order a host is served.** The SDK lists tools as they register, so a tool
file's tools land wherever its import line is. `heron_tools.served_order()` states the order meant - the entry
file's own tools first, as it defines them, then each other file's in `SERVER_FILES`' order - and reads it off
the source without looking at the import lines. `tests/test_mcp_serves.py` holds a real SDK's list to it, and
`tests/test_api_docs.py` holds the import lines to it as text, which CI can run.

| Module | What it does | Used by |
|---|---|---|
| `heron_server_core` | what every file of the server shares, one of each in a process: the server object (labelled from `heron_tools.TOOLS`), this chat's binding, pin and approval, the lock that keeps one conversation with Revit at a time, the Companion's activity line and the old-code refusal every tool call passes through, the words for how a call ended and the line a door's reply carries one on (`OUTCOMES`, since 2026-11-12), and `LIBRARY_ONLY` - whether this process serves the library alone ([D-132](../docs/DECISIONS.md)), which the entry file tells it with `started()` before the server object is made, because only that file knows it was run. No tool | the entry file, `heron_inventory`, `heron_pinned_model` and `heron_why_facts`. It imports none of them: the entry file runs as `__main__`, and importing it by name would run it a second time and register every tool twice |
| `heron_inventory` | the inventory reads, each one fixed operation in the add-in: `revit_phases`, `revit_levels`, `revit_worksets`, `revit_views`, `revit_view_image`, `revit_sheets`, `revit_rooms`, `revit_schedules`, `revit_families`, `revit_export_check`, `revit_imports`, `revit_annotation`, `revit_systems`, `revit_parameters`, `revit_groups`, and the helpers only they use | the entry file, which imports it last, above the block that runs the server, so the order a host is served is unchanged |
| `heron_fragment_values` | the values a fragment door sends and the lines it prints of what came back: `_values_array` (D-54, values cross as text; a line it cannot read is refused by name, `_values_refusal`), `_ignored_lines`, `_provides_lines`, and `_card_constants` - which values a card's own script set once from literals and never changed, named and not printed ([row 5b-2113](../docs/fragment-issues/row-5b-2113.md)). No tool; imports no file of the server | the entry file, which imports it near its top - a file with no tool registers nothing, so where it is imported changes nothing a host is served. Its callers are the doors, `revit_offer_settings`, `heron_commands` and `heron_checklist`, all still in the entry file |
| `heron_pinned_model` | the model this chat is pinned to: `SESSION_READS` and `_reads_the_session` (row 5b-1887), `_aim_at_pin`, `_read_pinned` (one list read, also after a Save As by hand), the model in front said once before any write (`_FRONT_SAID` to `_front_refusal`, issue #1031), and the open model's own record (`_why_no_project` to `_asks_project`, 5b-324, D-113). No tool; takes the pin from `heron_server_core` | the entry file, near its top, as above. Its callers are `revit_health`, the doors, `revit_undo_last`, the temporary isolate and the preview of a move (row 5b-2395), the knowledge and calculation tools and the Companion's panels in the entry file, and the inventory reads, which aim every request at the pin (row 5b-2389) |
| `heron_why_facts` | what `heron_why` judges by, read without asking Revit anything (`_announced`, `_why_facts`, its two lines), and what `revit_health` last heard from each Revit (`_SETTINGS_HEARD`, Q-70, D-166). No tool; takes the binding from `heron_server_core` | the entry file, near its top, as above. Its callers are `heron_why` and `revit_health`, both still in the entry file |
| `heron_prompts` | the slash commands a modeller starts a common job with - MCP prompts, each the sentence they would type anyway ([D-210](../docs/decisions/D-210.md) item 3, [docs/04 §8.13](../docs/04-heron-mcp.md)). A prompt only names a job and orders no tool call; one whose words name a tool this process does not serve is left out. `python server/heron_prompts.py` lists them. No tool, so not on `heron_tools.SERVER_FILES` | the entry file, which imports it below its last tool and calls `register` once |
| `heron_session` | one chat, one Revit ([docs/25 §3](../docs/25-multi-session-and-binding.md)) | the server |
| `heron_write` | the conversation half of writing: the model pin and the move's approval | the server |
| `heron_failure` | why a call failed, and whether to try again; never a blind retry | the server |
| `heron_run_records` | the short change report `revit_change` prints, and the run records `heron_run_record` pages from disk - and, since 2026-11-12, the read-back under the counts: each changed element's values old -> new ([D-156](../docs/decisions/D-156.md)), every value printed as one quoted line because it is the model's text, not Heron's ([row 5b-1595](../docs/fragment-issues/row-5b-1595.md)). Not run in Revit - [Group NS](../docs/needs-checking/group-ns.md) | the server |
| `heron_health` | is Heron working, as one verdict - and, since 2026-11-12, the one line `revit_health` prints under each connected Revit for what that Revit's own add-in says of *Ask to Keep* for a change made through `revit_change`: on, off, *does not say* for an older add-in that does not report it, or *could not read it* when no usable answer came - never the default ([docs/04 §4](../docs/04-heron-mcp.md), not yet run in Revit - [Group NP](../docs/needs-checking/group-np.md)) | the server (`revit_health`), `heron_diagnose` |
| `heron_diagnose` | self-diagnostics in one answer | the server (`heron_diagnose`), and its own command line |
| `heron_running_code` | whether this process still runs the Python on disk (rule 5) | the server |
| `heron_register` | registers the server with the host | its own command line and its tests |
| `heron_command_run` | runs ONE saved command on ONE named Revit, through `revit_change`'s or `revit_read`'s own body - what Revit's Heron panel starts ([docs/49](../docs/49-saved-commands-and-the-heron-panel.md), [D-151](../docs/decisions/D-151.md), Proposed). Added 2026-11-08; this table did not name it until 2026-11-11 | its own command line, which the add-in's panel starts; `heron_tools` and `brain/heron_commands.py` name it |
| `heron_runtime` | what Heron can do right now, and why not, in Revit words ([docs/04 §6b](../docs/04-heron-mcp.md)) | the server (`heron_why`, since 2026-11-15 - [PROPOSALS F1](../docs/PROPOSALS.md)); until then its tests only, on purpose |

Removed on 2026-11-24 because nothing imported them: `heron_workflow` ([D-199](../docs/decisions/D-199.md)), `heron_install_health` and `heron_discovery` ([D-200](../docs/decisions/D-200.md)). Git history keeps them.

## Rules for this folder

1. **Transport only.** No BIM logic, no knowledge, no decisions about what a duct is. Those belong in
   `brain/`. [docs/04](../docs/04-heron-mcp.md)

   **`heron_brain.py` does not bend this rule — it is what makes it affordable.** No knowledge lives
   here: that file opens a store, asks the registry and hands back rows. Every judgement about what a
   duct is stays in `brain/`, and every judgement about what the user meant stays in the host
   ([D-01](../docs/DECISIONS.md) — the Orchestrator is Claude Code, not this folder).

   It exists because until 2026-08-29 the rule was being kept by **having no route at all**: eight brain
   modules, seven fragments and ten skills, imported by nothing but their own tests, and therefore
   unreachable from any conversation. One named seam is what lets the rule hold without that.
2. **The discovery file is an address book**, not a status report. Static facts only; the document
   name is deliberately never stored — that is what caused the stale-name trap
   ([docs/25](../docs/25-multi-session-and-binding.md)).
3. **Never guess which Revit.** With more than one connected, send nothing until the user chooses.
4. **The user never sees a process number.** Version, project, availability — chosen by list number.

   > **As built (2026-10-18), not yet met.** The picker, `SessionBinding.describe` in
   > [`heron_session.py`](server/heron_session.py), shows the list number, the release,
   > `(session <pid>)` and the availability. So it shows the process number and names no project
   > ([docs/25 §2a](../docs/25-multi-session-and-binding.md)). Choosing by list number works.
5. **"Changing it needs nothing" is true of the NEXT chat, not this one.** A running server keeps the
   Python it started with. While any of its files has changed since it was loaded, every answer says to
   close and reopen the chat, and a tool that changes the model is refused
   ([`heron_running_code.py`](server/heron_running_code.py) has the decision; NEEDS-CHECKING
   [group EU](../docs/needs-checking/group-eu.md)).

## Fix things here when

Heron can't find Revit · the wrong session is picked · a stale entry lingers · the tool list is wrong ·
an MCP tool misbehaves.
