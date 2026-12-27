#!/usr/bin/env python3
# Heron-Agent:  HERON-MCP-REG-003
# Heron-Step:   3
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  bridge
# See docs/29-metadata-standard.md

"""
MCP Tool Registry. Which tools this server offers, and what each one can do.

docs/12 section 71: *risk level is declared in the tool registry, not decided
per call.* This is the MCP half of that. The add-in holds the other half
(`HeronOperationRegistry`) and the two must agree - a test asserts it by
reading the C# directly, because a rule kept in two languages by good
intentions is a rule that will eventually be kept in only one.

WHICH HALF IS THE BOUNDARY. Not this one. This file runs OUTSIDE Revit, in a
process the add-in does not trust and cannot verify. Everything here is for
the user's benefit - refusing early, and being able to answer "which of these
can change my model?" by reading a table instead of reading the code. The
enforcement that matters happens in the add-in, on the far side of the pipe,
where it cannot be bypassed by anything on this side being wrong or replaced.

Stating that plainly matters, because a registry that looks like a gate
invites somebody to treat it as one.

WHAT EACH TOOL COSTS A CHAT is answered here too, by measurement:

    python mcp/server/heron_tools.py --sizes
"""

import ast
import io
import json
import os
import re
import sys

# The seven levels of docs/12 section 1, in order of what they cost if wrong.
# The boundary that matters sits between EXECUTE and MODIFY.
READ = 0
ANALYZE = 1
SUGGEST = 2
EXECUTE = 3
MODIFY = 4
PUBLISH = 5
ADMIN = 6

NAMES = {
    READ: "READ", ANALYZE: "ANALYZE", SUGGEST: "SUGGEST", EXECUTE: "EXECUTE",
    MODIFY: "MODIFY", PUBLISH: "PUBLISH", ADMIN: "ADMIN",
}

# tool name -> (declared risk, the bridge operation it calls or None)
#
# The operation matters as much as the risk: it is what lets the test compare
# this table against the add-in's. A tool's risk must equal the risk of the
# operation it invokes - if it does not, one of the two files is wrong about
# what the tool does, and which one is wrong is not knowable from either side
# alone.
TOOLS = {
    "revit_health":             (READ,    None),
    "heron_version":            (READ,    None),
    "revit_use_session":        (READ,    "count_elements"),
    "revit_use_this_model":     (READ,    "count_elements"),

    # D-141: the chat says it is done with a model, and the add-in frees this
    # conversation's own hold on it - one model or all. READ: it hands back a
    # claim and reads and changes nothing in any model, like `release`.
    "revit_release":            (READ,    "release_models"),
    "revit_select_by_category": (EXECUTE, "select_by_category"),

    # Linked models (HERON-REVIT-LNK-015). READ: it lists what the model
    # already links to and reads only the linked documents Revit already has
    # open. Nothing is loaded, unloaded or reloaded - the register's row is
    # "never modifies a link's source".
    "revit_links":              (READ,    "list_links"),
    "revit_phases":             (READ,    "list_phases"),
    "revit_systems":            (READ,    "list_systems"),

    # Parameters (HERON-REVIT-PAR-011). READ, although that agent's register
    # row is MODIFY: the column is the highest level the ROW can require, and
    # this operation reads. A parameter WRITE will be its own entry at its own
    # risk, because the risk is looked up by name and one name must mean one
    # thing.
    "revit_parameters":         (READ,    "read_parameters"),

    # Groups and assemblies (HERON-REVIT-GRP-033). READ, same reasoning as
    # the two above. It is the PRE-FLIGHT for the write tools: an element in
    # a group carries an edit into every placement of that group's type, and
    # Revit raises nothing when a move of one shifts nothing.
    "revit_groups":             (READ,    "list_groups"),

    # Levels and grids (HERON-REVIT-LVL-027). READ, same reasoning as the two
    # above. Renaming a level or moving its elevation drags every element
    # hosted on it, so a write will be its own entry at its own risk.
    "revit_levels":             (READ,    "list_levels"),

    # Worksets and ownership (HERON-REVIT-WRK-014). READ: it lists what the
    # worksets are and samples who owns what. Nothing is created, opened,
    # closed, borrowed or relinquished.
    "revit_worksets":           (READ,    "list_worksets"),

    # Views and sheets (HERON-REVIT-VIE-013, HERON-REVIT-SHT-029). READ.
    # SHT-029 OWNS sheets - both rows claimed them and the owner settled it on
    # 2026-09-17. Applying a view template changes what everybody sees in that
    # view; renumbering a sheet breaks every reference pointing at it across
    # the whole set. Neither is done here.
    "revit_views":              (READ,    "list_views"),
    "revit_sheets":             (READ,    "list_sheets"),

    # A picture of one view, for the chat to look at its own work (D-123).
    # ANALYZE, because that is what `capture_view` is declared in the add-in:
    # given element ids it makes a temporary 3D view inside a TransactionGroup
    # the add-in ALWAYS rolls back, with no apply flag anywhere to keep it.
    # NOT an export, and deliberately not named export-*: the picture goes
    # into Heron's own Derived folder, comes back in the reply and is deleted
    # there, which is not the "shared location" Article 10 and D-107 mean.
    "revit_view_image":         (ANALYZE, "capture_view"),

    # Rooms and spaces (HERON-REVIT-RM-028). READ. Placing a room, deleting an
    # unplaced one or moving a boundary all change somebody's area schedule,
    # which on most jobs is a contractual document.
    "revit_rooms":              (READ,    "list_rooms"),

    # Schedules (HERON-REVIT-SCH-026). READ - which schedules EXIST and what
    # governs them. Their ROWS belong to the export agent at PUBLISH.
    "revit_schedules":          (READ,    "list_schedules"),

    # Families and types (HERON-REVIT-FAM-012). READ, and deliberately NOT a
    # load: loading a family merges one document into another and its materials
    # overwrite the project's, silently, with no count moving.
    "revit_families":           (READ,    "list_families"),

    # Export readiness (HERON-REVIT-EXP-018). READ although that agent's row is
    # PUBLISH: the column is the highest level the ROW can require, and asking
    # whether an export WOULD be sound requires none of it. Nothing is written,
    # printed or sent. The export itself is a separate entry at PUBLISH.
    "revit_export_check":       (READ,    "check_export"),

    # What came in from outside (HERON-REVIT-IMP-019). READ. Importing is not
    # an operation here: an import is copied INTO the model and its layers and
    # text styles remain after the import itself is deleted.
    "revit_imports":            (READ,    "list_imports"),

    # Dimensions, tags, text (HERON-REVIT-DIM-031). READ. An overridden
    # dimension is the thing it exists to find.
    "revit_annotation":         (READ,    "list_annotation"),
    "revit_preview_move":       (ANALYZE, "preview_move"),
    "revit_apply_move":         (MODIFY,  "move_elements"),

    # THE SECOND WRITER, and the first that is not a preview being applied.
    #
    # revit_apply_move above can only finish something the user already saw:
    # a preview is taken, shown, and the token spent once. This one carries a
    # fragment straight to Revit and KEEPS what it did, which is a different
    # shape of risk and is why it is stated separately here rather than folded
    # in beside the move.
    #
    # What stands between it and the model is Changes - the owner's switch in
    # Heron's Settings, held in Revit's memory since D-166 - checked by
    # HeronPermissions inside the add-in, not here.
    # The gate lives on the far side of the pipe on purpose: a client deciding
    # its own permission is not a permission.
    #
    # NO PREVIEW WAS A DECISION RATHER THAN A SILENCE - D-99, 2026-09-23 - and
    # D-126 supersedes it: Revit shows the change and asks the modeller Keep
    # or Discard before it is kept, inside the add-in, under the owner's
    # write.askBeforeKeeping - off by default since D-138. Nothing in this row
    # decides whether it asks.
    #
    # ITS ROW IS ITS OWN LEVEL, AND ALSO_REACHES BELOW SAYS WHAT ELSE IT CAN
    # SEND (D-106): a PUBLISH or ADMIN fragment goes as its own operation.
    "revit_change":             (MODIFY,  "run_fragment_write"),

    # THE READ-ONLY DOOR (package C2, 2026-09-23). The same executor as the
    # row above, reached through `run_fragment_read`, which opens NO
    # transaction - so Revit refuses a change the fragment attempts, and the
    # add-in counts the model around every read because that refusal once let
    # an element through (row 5b-350) - and it runs with Changes OFF because
    # the add-in's gate lets ANALYZE through without the switch.
    #
    # ANALYZE, because that is what `run_fragment_read` is declared in
    # HeronOperationRegistry.cs, and a tool's risk must equal its operation's
    # (tests/test_tool_registry.py). It is also the door's own ceiling: the
    # tool refuses to send a fragment whose declared risk is above it, read
    # from this row rather than from a second list.
    #
    # Until this row, every READ and ANALYZE fragment - most of them PROVEN -
    # could be reached from a chat only through revit_change: with Changes
    # ON, through the executor that opens a transaction. A question needed
    # write permission.
    "revit_read":               (ANALYZE, "run_fragment_read"),

    # THE SHOW DOOR (2026-10-17). The read door's executor and the read door's
    # guarantee - `run_fragment_show` opens NO transaction, so Revit refuses
    # a change, and the add-in counts the model around it (row 5b-350) - one
    # level higher, so a fragment that selects, zooms or opens a view runs
    # with Changes OFF. The add-in's read-only ceiling is EXECUTE ("changes
    # what is shown, never what exists"); until this row only the MCP side
    # held EXECUTE back, because revit_read's ceiling is its own ANALYZE and
    # revit_change needs Changes.
    #
    # EXECUTE, because that is what `run_fragment_show` is declared in
    # HeronOperationRegistry.cs, and door_refusal reads the ceiling from this
    # row - so a MODIFY fragment is refused here before anything is sent.
    "revit_show":               (EXECUTE, "run_fragment_show"),

    # Revit's own Temporary Hide/Isolate in the active view, and its reset.
    # EXECUTE through FIXED operations in the add-in, never a fragment: a
    # temporary isolate needs a transaction, and opening one for fragment code
    # with Changes off would be a write path with no switch in front of it.
    # The view's saved visibility is untouched.
    "revit_isolate_temporary":  (EXECUTE, "isolate_temporary"),
    "revit_reset_temporary":    (EXECUTE, "reset_temporary"),

    # Revit's own Undo for Heron's last kept change (D-157). MODIFY, because it
    # takes a change out of the model and needs Changes ON. The add-in posts
    # Undo only while it saw Heron's change land and has seen nothing change
    # that model since - Revit has no API that reads its undo list, so that is
    # all that is known. With `check_only` it sends `undo_own_check` instead,
    # which the add-in declares READ: it posts nothing, and answers with
    # Changes off. The tool stays MODIFY - its risk is the most it can do.
    #
    # ONLY THE CHAT THAT MADE A CHANGE MAY UNDO IT (Q-88, 2026-11-16). The
    # add-in records which chat kept each change - the conversation every
    # request of this server process carries (D-141) - and refuses every other
    # chat, in the same request that would post. Ctrl+Z in Revit still works.
    #
    # THE OPERATION IS `undo_own` - NOT THE FIRST BUILD'S `undo_last` (row
    # 5b-1604), NOR `undo_guarded`, which an add-in built before Q-88 answers
    # by posting for whichever chat's change is on top. An add-in that knows
    # only an older name answers `unknown_op`, nothing is posted, and the chat
    # is told that Revit's Heron is older. One request, no window.
    "revit_undo_last":          (MODIFY,  "undo_own"),

    # The brain, reachable. These three read what Heron KNOWS - the skills, the
    # capability registry and the fragment library - and none of them sends
    # anything to Revit, which is why every operation here is None.
    #
    # READ rather than ANALYZE, and the line is worth stating because it is not
    # obvious: retrieval ranks and fuses, which feels like analysis, but nothing
    # here looks at the user's MODEL. It reads files that shipped with Heron.
    # Risk is about what a tool can reach, not about how clever it is.
    "heron_capabilities":       (READ,    None),
    "heron_resolve":            (READ,    None),
    "heron_lookup":             (READ,    None),
    # A job's method - a skill's ordered steps - so a chat is handed
    # how a family is built instead of reading the skill file off disk.
    "heron_method":             (READ,    None),
    # WHY Heron cannot do one capability (PROPOSALS F1, decided 2026-11-15 on
    # the owner's delegation, not read back): heron_runtime's verdict in
    # Revit words. READ and no operation for the reason of the four above -
    # and it does not even ping: it reads the library, this PC's settings
    # file and the address book Revit writes, and sends nothing to Revit.
    "heron_why":                (READ,    None),

    # The Context Manager (docs/19 s1-s2). READ and no operation for the same
    # reason as the three above: it assembles what an agent would be GIVEN and
    # sends nothing to Revit. Worth stating because "context" sounds like it
    # reaches into the model - it does not. The situation part carries the
    # release and the project NAME, which are already in every answer Heron
    # gives, and nothing else about the document.
    "heron_context":            (READ,    None),

    # The grounding check (HERON-RAG-CIT-014, docs/05 s8). READ, and the
    # operation is None for the same reason: it sends nothing to Revit. It
    # takes a draft the HOST wrote and the clauses Heron already holds, and
    # reports where the two disagree.
    #
    # READ rather than anything higher even though a DRAFT crosses into it,
    # because the draft goes nowhere: it is compared in this process, against
    # this machine's own store, with no model and no network (R-47), and the
    # only thing that comes back is a report. And it can never change an
    # answer - R-53 forbids a rewrite, which is what keeps a checker from
    # quietly becoming an editor.
    "heron_check":              (READ,    None),

    # The multi-scope standards answer (HERON-RAG-LIB-001 and
    # HERON-RAG-CNF-015, docs/20). READ, and the operation is None - it sends
    # nothing to Revit and reads only this machine's own knowledge stores.
    #
    # IT OPENS MORE THAN ONE SCOPE AND THAT IS WORTH SAYING HERE, because it is
    # the only tool that does. It does not POOL them: each is asked on its own
    # and answers under its own label, which is the wall D-33 and Golden Rule 5
    # describe. What crosses between them is a number and a clause number.
    "heron_standards":          (READ,    None),

    # Stage 9's two (HERON-RAG-RSH-017, docs/28). READ, operation None, and
    # for these two that is a stronger claim than for the others: the Research
    # agent is the one part of this plan whose NAME suggests reaching outside,
    # and it does not. heron_research says what Heron's own knowledge missed
    # and what an outside answer must carry; heron_research_check reports on
    # the CITATIONS of what came back. Neither opens a socket - the host has
    # the model and the network (D-01), and tests/test_research.py asserts the
    # absence of a fetch rather than trusting this comment.
    "heron_research":           (READ,    None),
    "heron_research_check":     (READ,    None),

    # HVAC design (HERON-MEP-HVD-001, docs/41). READ, operation None: it is
    # arithmetic over the values the caller hands it - loads, airflow,
    # ASHRAE 62.1 outdoor air, duct and pipe sizes, diffusers, fan power - and
    # it reads no model. The one thing it keeps is a project's governing
    # standards once the modeller has said them (D-111): one small file per
    # project in Heron's OWN knowledge folder, the kind of bookkeeping the
    # project label index already does on a read - never the model, never a
    # file of the modeller's. Its answers NAME the fragments that would put a
    # result into Revit; sending one is revit_change's, at revit_change's own
    # level.
    "heron_hvac":               (READ,    None),

    # Fire protection design (HERON-MEP-FPD-002, docs/42). READ, operation
    # None, for every reason heron_hvac is: arithmetic over the values the
    # caller hands it - hazard classes, sprinkler spacing and counts, pipe
    # schedules, hydraulics, supply, pumps, standpipes - reading no model. Its
    # one kept thing is a project's governing standards (D-111), in that
    # project's own FIRE record in Heron's knowledge folder, never a file of
    # the modeller's. Its answers NAME the fragments that would put a result
    # into Revit; sending one is revit_change's.
    "heron_fire":               (READ,    None),

    # Answers kept under the id every template-born project shares
    # (FRAGMENT-ISSUES 5b-324, D-113). READ, operation None, for every reason
    # heron_hvac is: it reads no model and sends nothing to Revit. On the
    # modeller's word it COPIES that model name's earlier answers into the
    # open model's own files, in Heron's own knowledge folder - the same kind
    # of bookkeeping heron_hvac's kept standards are - and moves, rewrites or
    # deletes nothing that was there.
    "heron_earlier_answers":    (READ,    None),

    # One named document into Heron's knowledge, from the chat (R-90, Q-96,
    # D-239). READ, no operation, for every reason heron_earlier_answers is:
    # it reads no model and sends nothing to Revit. It reads the ONE file the
    # modeller names and, only on a second call after their OK, writes that
    # document's clauses into Heron's own knowledge store on this PC - the
    # file itself is never moved, changed or copied (R-91), and nothing
    # leaves the PC (D-239 item 1).
    "heron_add_document":       (READ,    None),

    # The Capability Gap report (HERON-AHR-GAP-001, docs/06 s6). READ, and the
    # operation is None for the same reason as the three above - it sends
    # nothing to Revit. What it reads is Heron's OWN audit trail, which is a
    # file under the user's data.
    #
    # Worth stating because the trail is not shipped content like the others:
    # it carries document names, and docs/12 s5 says it "contains project
    # information and must obey the same egress rules as everything else". It
    # stays READ rather than rising a level because naming the model an answer
    # came from is already this repository's rule, not a new exposure - but a
    # future field carrying element ids or parameter values would change that
    # judgement, and whoever adds one should revisit this line.
    "heron_gaps":               (READ,    None),

    # The run records (FRAGMENT-ISSUES 5b-407). READ, no operation: it pages a
    # file the add-in wrote under HeronPaths.Runs - every element a change
    # touched, and the whole reply revit_change only summarised - and sends
    # nothing to Revit. Like heron_gaps it reads Heron's own trail, which names
    # documents and element ids; an id says which element, never what is in
    # it, and the reply it pages is one this chat was already sent in short.
    "heron_run_record":         (READ,    None),

    # The Compatibility Matrix (HERON-FRG-MTX-009). READ, no operation:
    # it reads the fragment files, the build's runtime table and the last
    # compile record. Nothing here reaches a model or a Revit session.
    "heron_compatibility":      (READ,    None),

    # Self-Diagnostics (HERON-OPS-DIA-005). READ, and no operation of its
    # own - it composes what the other readers already report. It does
    # reach the bridge, through revit_health's own discovery, but it asks
    # nothing of a model and can change nothing.
    "heron_diagnose":           (READ,    None),

    # The Companion page (D-108, docs/40). READ, no operation: it opens a page
    # on 127.0.0.1 that reads the add-in's live status FILE - never the pipe -
    # and in Phase 1 the page changes nothing. When the page learns to apply
    # an edited table, that action gets its own row here at MODIFY, through
    # run_fragment_write, and this row stays READ.
    "heron_companion":          (READ,    None),

    # Saved commands (docs/49). READ, no operation: it saves, lists, shows and
    # deletes the modeller's own command files under the data home and
    # reaches no Revit. Running one is revit_change or revit_read, at their
    # own levels - from the chat, or from Revit's panel through the runner
    # (PANEL_ACTIONS below).
    "heron_commands":           (READ,    None),

    # QA checklists (docs/50, D-152). ANALYZE through run_fragment_read,
    # exactly revit_model_dashboard's level: list, show, save and delete touch
    # only the modeller's own checklist files, and `run` reads the model check
    # by check through revit_read's own body - one READ or ANALYZE capability
    # each, never above (the store refuses a check above ANALYZE, and the read
    # door refuses it again on every run). The Companion page's Run is the
    # same run, so - as the dashboard's Refresh - it has no COMPANION_ACTIONS
    # row; its Select in Revit is the dashboard's own companion_dashboard_select.
    "heron_checklist":          (ANALYZE, "run_fragment_read"),

    # The sheet register reader (docs/48 s5 item 7). READ, no operation: it
    # reads the .xlsx or .csv the modeller names - a file on their own PC -
    # and hands back the rows and the `sheets` value CREATE_SHEETS takes
    # (CREATE_SHEETS_FROM_TABLE's until it was merged there, 2026-11-21). It
    # reaches no Revit and writes nothing; making the sheets is revit_change.
    "heron_sheet_list":         (READ,    None),

    # The Companion's editable table (docs/40 section 8). ANALYZE through
    # run_fragment_read, exactly revit_read's level: it reads the elements
    # into a table and changes nothing. Writing the edited cells is the
    # page's companion_table_apply below, never this tool.
    "revit_edit_table":         (ANALYZE, "run_fragment_read"),

    # Building loads (docs/44). ANALYZE through run_fragment_read, exactly
    # revit_edit_table's level: it reads every Space's take-off with
    # REPORT_SPACE_ENVELOPE, calculates in the brain, and changes nothing.
    # Writing the loads back is the page's companion_loads_finalize below.
    "revit_building_loads":     (ANALYZE, "run_fragment_read"),

    # Sprinkler hydraulics (docs/46). ANALYZE through run_fragment_read,
    # exactly revit_building_loads' level: it reads one fire protection
    # system with REPORT_SPRINKLER_NETWORK, solves it in the brain, and
    # changes nothing. Phase 1 writes nothing back, so it has no page action.
    "revit_sprinkler_hydraulics": (ANALYZE, "run_fragment_read"),

    # Sprinkler layout (docs/47). The same level: it reads the rooms with
    # REPORT_SPRINKLER_LAYOUT_SPACES and lays them out in the brain, placing
    # nothing. Placing is the page's companion_sprinkler_place below.
    "revit_sprinkler_layout":   (ANALYZE, "run_fragment_read"),

    # The Model Dashboard (docs/40 s21.10). The same level: it reads the
    # model once with REPORT_MODEL_DASHBOARD, makes the tiles, charts and
    # worth-a-look rows in the brain, and changes nothing. The page's Refresh
    # is the same read, so it has no COMPANION_ACTIONS row.
    "revit_model_dashboard":    (ANALYZE, "run_fragment_read"),

    # Puts a settings capability's CURRENT values on the Companion page as an
    # editable table, sending nothing to Revit. READ, no operation. The
    # page's Apply is companion_apply below, at MODIFY - never this tool.
    "revit_offer_settings":     (READ,    None),
}


# WHAT THE COMPANION PAGE CAN DO THAT THE CHAT CANNOT CALL (D-108, docs/40
# section 13). Not MCP tools - the host never sees them - but their risk is
# declared here, the one place a risk lives. companion_apply runs a settings
# change again with the modeller's values through revit_change's own body,
# so it is exactly revit_change's level and operation.
COMPANION_ACTIONS = {
    "companion_apply":          (MODIFY,  "run_fragment_write"),
    # The edited cells of an element table, in one SET_PARAMETER_VALUES_BY_ID
    # run through the same body: revit_change's level and operation.
    "companion_table_apply":    (MODIFY,  "run_fragment_write"),
    # The Loads panel's Finalize (docs/44 s6): the Spaces' loads and airflow
    # through the table's own Apply, then the diffusers' flows - each through
    # revit_change's body. Recalculate and Report touch no model - the brain
    # works on the take-off the panel holds - so they have no row.
    "companion_loads_finalize": (MODIFY,  "run_fragment_write"),
    # The Sprinkler Layout panel's Apply (docs/47 s6): one level of a
    # previewed layout through PLACE_FAMILY_INSTANCES, in revit_change's body.
    # Preview touches no model - the brain works on the rooms the panel holds.
    "companion_sprinkler_place": (MODIFY, "run_fragment_write"),
    # The Model Dashboard's row buttons (docs/40 s21.11): what is on screen
    # only, never the model. Select reads the row's ids with
    # FILTER_ELEMENTS_BY_ID, then selects through revit_show's body - EXECUTE
    # at its highest. Isolate and Reset are revit_isolate_temporary's and
    # revit_reset_temporary's own bodies and operations.
    "companion_dashboard_select":  (EXECUTE, "run_fragment_show"),
    "companion_dashboard_isolate": (EXECUTE, "isolate_temporary"),
    "companion_dashboard_reset":   (EXECUTE, "reset_temporary"),
    # Colour the view / Clear colours (docs/40 s21.14): a CHANGE to the active
    # view's graphics - COLOR_BY_PARAMETER or RESET_GRAPHIC_OVERRIDES on what
    # FILTER_ELEMENTS_BY_CATEGORY found with inViewOnly (SELECT_VISIBLE_IN_VIEW
    # until 2026-11-01), through revit_change's own body. MODIFY,
    # exactly revit_change's level and operation.
    "companion_dashboard_colour":        (MODIFY, "run_fragment_write"),
    "companion_dashboard_clear_colours": (MODIFY, "run_fragment_write"),
}


# WHAT REVIT'S HERON PANEL CAN RUN (docs/49). Not MCP tools - a click in
# Revit starts mcp/server/heron_command_run.py, which runs ONE saved command
# through revit_change's or revit_read's own body - so each is exactly that
# tool's level and operation, and PUBLISH and ADMIN are never saved as a
# command at all (heron_commands refuses them).
PANEL_ACTIONS = {
    "panel_command_change":     (MODIFY,  "run_fragment_write"),
    "panel_command_read":       (ANALYZE, "run_fragment_read"),
}


# WHAT A TOOL CAN ALSO SEND, BEYOND ITS OWN ROW - D-106, 2026-09-28.
#
# revit_change sends a fragment as the operation its OWN declared risk names:
# `run_fragment_write` for Modify and below - its row above - and one
# operation each for the two levels over it. The add-in's gate reads each of
# those at its own level and refuses it unless the owner's switch for that
# level is on in Revit, with Changes.
#
# A TABLE, NOT A SECOND RISK IN THE ROW, because the row's property - a tool's
# risk equals its operation's - is what tests/test_tool_registry.py holds the
# two languages to, and this keeps it true for every operation a tool can
# reach rather than for one of them. The client carries the same pairs as
# SWITCHED_OPERATIONS, which is what actually picks the operation; the test
# holds the two copies to each other and to the add-in.
ALSO_REACHES = {
    "revit_change": {
        PUBLISH: "run_fragment_publish",
        ADMIN: "run_fragment_admin",
    },
}


# THE TOOLS A CHAT IS GIVEN BEFORE IT ASKS, so its first Heron call is not
# preceded by a turn spent searching for the tool. With many MCP servers
# connected, Claude Code defers every tool behind a ToolSearch step; on the
# owner's PC that step came first in most Revit chats read back from the
# transcripts on 2026-10-01, about 5-10 s before the first Heron call. A tool
# named here is served with `_meta["anthropic/alwaysLoad"]`, which Claude
# Code documents as loading that one tool at session start
# (code.claude.com/docs/en/mcp, "Exempt a server from deferral").
#
# FEW, ON PURPOSE. Every tool here is paid for in context in every chat,
# asked or not - about 9,000 characters of descriptions for these five,
# measured 2026-10-01 (what they cost today is `--sizes` below, and
# tests/test_tool_sizes.py holds them to a budget) - and every other tool is
# still one search away. The two doors and the lookup cover almost any
# request (#369); health and levels
# are the first-time checks a modeller's chat makes. Loading a tool's
# description changes nothing about what it may do: its risk and labels above
# are unchanged, and the host still asks before a tool it was told can write.
#
# heron_method joined them on 2026-10-09: a lookup that names a job with a
# method sends the host straight to it, and a deferred tool there costs the
# search turn this list exists to save - on the one request, a family, where
# a chat with no memory of Heron otherwise read the method off disk.
#
# revit_show, the third door, is NOT here, and that was measured rather than
# chosen: when it was written these six left less of tests/test_tool_sizes.py's
# ALWAYS_LOADED_BUDGET than a door's description takes - `--sizes` below says
# what they cost today. Raising the budget is a decision (D-118). A chat finds
# it one search away, and the refusals and the method list that name it.
ALWAYS_LOADED = ("heron_lookup", "heron_method", "revit_read", "revit_change",
                 "revit_health", "revit_levels")


# WHAT A MACHINE WITH NO REVIT IS SERVED (Q-67, D-132). Off Windows there is
# no named pipe and no Revit - a cloud session is the case - and the server
# registers these and nothing else, so the host's list itself says there is
# no Revit here: no revit_ tool appears. Each reads files that shipped with
# Heron and is declared READ with no operation above; tests/test_tool_registry.py
# holds that, and that every Heron tool the fragment-author agent is given is
# here. On Windows this list changes nothing - every tool is served.
#
# The five the owner said yes to, by name. A tool joins only by a decision:
# the next one that sends nothing to Revit is not added because it could be.
#
# heron_why joined on 2026-11-15 by PROPOSALS F1's decision - taken on the
# owner's delegation and not read back to him, so his word overrules it -
# which put it "beside heron_capabilities". Off Windows its answer is the one
# a cloud session most needs: no Revit on this machine, and what it would
# take on the modeller's PC.
LIBRARY = ("heron_capabilities", "heron_lookup", "heron_method",
           "heron_resolve", "heron_standards", "heron_why")


# THE TOOLS WHOSE EVERY ANSWER SAYS HOW THE CALL ENDED, IN ONE FIXED WORD
# (FRAGMENT-ISSUES row 5b-1159): the three doors to the fragment library. The
# words and what each means are heron_server_core.OUTCOMES, and that file says
# where the line stands in a reply and why.
#
# THREE, AND NOT EVERY TOOL THAT SAYS `_ended`. A door's every return was read
# against the vocabulary before it joined, because a word here must never say
# more than the code that returned knew. "ok" from another tool is a different
# fact each time - a panel opened, a session bound, a preview shown - and a
# tool joins when its own returns have been read the same way, never because
# the line would be easy to add.
#
# AND revit_undo_last, SINCE 2026-11-12 (row 5b-1610), joined by those steps:
# every return read against the table. Undo posted is STILL RUNNING - Revit
# took it and runs it after the reply - never KEPT and never "done"; a check
# that sent nothing is ANSWERED; each refusal REFUSED; no session NOT RUN; no
# answer, or an Undo sent in a model this chat does not work on, OUTCOME
# UNKNOWN. It is not a door to the library, so the doors are still three.
#
# AND revit_apply_move, SINCE 2026-11-19 (row 5b-1563), by the same steps: the
# other tool that keeps a change. A move made and kept is KEPT, its lines
# saying how many moved and which did not; nothing approved REFUSED; no
# session NOT RUN; a classified failure its own word; a fault after the
# request left OUTCOME UNKNOWN.
STATES_OUTCOME = ("revit_change", "revit_read", "revit_show", "revit_undo_last",
                  "revit_apply_move",
                  # THE INVENTORY READS AND THE SINGLE-PURPOSE TOOLS (row
                  # 5b-1563, 2026-11-20): every return read against
                  # heron_server_core.OUTCOMES - ANSWERED for a good reply
                  # (`_ended_by_reply`), NOT RUN with no Revit to ask, REFUSED
                  # for an answer from another model that is withheld, OUTCOME
                  # UNKNOWN for a selection or an isolate made there (the
                  # label `_ended` is given after the reply). revit_view_image answers with a
                  # picture, not text, so no line can carry its word.
                  "revit_phases", "revit_levels", "revit_worksets", "revit_views",
                  "revit_sheets", "revit_rooms", "revit_schedules", "revit_families",
                  "revit_export_check", "revit_imports", "revit_annotation",
                  "revit_systems", "revit_parameters", "revit_groups",
                  "revit_select_by_category", "revit_isolate_temporary",
                  "revit_reset_temporary", "revit_preview_move", "revit_release",
                  "revit_use_this_model",
                  # And revit_offer_settings: a refusal REFUSED, no capability by
                  # that name NOT RUN, a table offered ANSWERED - nothing is sent
                  # to Revit from it.
                  "revit_offer_settings",
                  # THE TOOLS THAT OPEN A COMPANION PANEL, AND heron_checklist
                  # (row 5b-1563's last part, 2026-11-21): a panel opened is
                  # ANSWERED; a read that did not answer is the read's own word;
                  # an answer from another model or the Companion switched off
                  # REFUSED; Heron's working stopped after a good read NOT
                  # ANSWERED. A checklist run says its checks' word.
                  "revit_edit_table", "revit_building_loads",
                  "revit_sprinkler_hydraulics", "revit_sprinkler_layout",
                  "revit_model_dashboard", "heron_checklist",
                  # AND THE THREE ROW 5b-1563 NEVER LISTED (row 5b-1945): a
                  # report or a choice made ANSWERED, nowhere to send it NOT RUN;
                  # revit_links ends as the inventory reads do.
                  "revit_health", "revit_links", "revit_use_session")


class NotDeclared(Exception):
    """A tool nobody declared. Never treated as harmless."""


def risk_of(tool):
    """
    The declared risk of a tool.

    Raises rather than defaulting. There is no sensible default risk, and a
    caller that has not declared its tool has a bug that should be loud rather
    than quietly permissive.
    """
    if tool not in TOOLS:
        raise NotDeclared(
            "'%s' is not declared in the MCP tool registry. Add it to TOOLS "
            "with its risk level - being absent is a refusal, not a risk of zero."
            % tool)
    return TOOLS[tool][0]


def operation_of(tool):
    """The bridge operation a tool calls, or None if it calls none."""
    if tool not in TOOLS:
        raise NotDeclared("'%s' is not declared in the MCP tool registry." % tool)
    return TOOLS[tool][1]


def writes(tool):
    """
    Can this tool change the model?

    Used at the call site to decide how a failure is classified, so that
    `writes` is never a hand-typed True sitting next to a declaration that
    says otherwise.
    """
    return risk_of(tool) >= MODIFY


def level_named(name):
    """
    The level a risk WORD names - "READ", "modify" - or None.

    For a fragment's own `risk:` line, which is a word on disk rather than a
    tool in this table. None means "not a level", and a caller must treat it
    as a refusal: a risk nobody can read is not a risk of zero.
    """
    wanted = (name or "").strip().upper()
    for level, word in NAMES.items():
        if word == wanted:
            return level
    return None


def door_refusal(door, declared, capability):
    """
    Why one fragment may not go through one tool - or None when it may.

    `door` is a tool in TOOLS. `declared` is the fragment's own `risk:` word
    as the client's reader found it, or None when it could not be read.

    THE CEILING IS THE DOOR'S OWN DECLARED RISK, read from this table rather
    than typed a second time. revit_read is ANALYZE because the operation it
    calls, `run_fragment_read`, is ANALYZE in the add-in - so a fragment
    declared above ANALYZE does not go through it. That refuses EXECUTE as
    well as MODIFY, and it has to: a fragment that only changes the SELECTION
    needs no transaction, so the one guarantee the read door stands on - Revit
    refuses a model change made outside one - would not cover it.

    revit_show is EXECUTE because `run_fragment_show` is, so the same rule
    lets the selection, the camera and the active view through it and still
    refuses MODIFY and above. What it adds to the read door's guarantee is
    exactly what EXECUTE is declared to do: UI state, never the model. That
    holds inside a linked model too - selecting or zooming to linked elements
    is not touching the link, so it asks for no confirmation (D-124).

    AN UNREADABLE RISK IS REFUSED, for the reason the client's `risk_refusal`
    gives: "I could not tell" and "it is fine" must not collapse into one
    answer on a path that runs code in somebody's model.

    BE HONEST ABOUT WHAT THIS IS - the same caveat as that function's. It
    stops a MISTAKE. The add-in never sees a fragment's own risk (FRAGMENT-
    ISSUES row 9 records why it is not sent), so a caller that skipped this
    server could put anything through run_fragment_read. What holds for every
    caller is two things, and the first is NOT a guarantee on its own: Revit
    refuses a change made outside a transaction - yet row 5b-350 is a read run
    of place-nested-family (PLACE_FAMILY_INSTANCES in a family since
    2026-11-01, when it was merged there) that reported that refusal and still left a
    real instance in the family, twice, cause not established (NEEDS-CHECKING
    CP1).
    So the add-in also counts the model before and after every read run and
    answers one that moved it `read_changed_model`, never as a read. That
    second check sees an element that appeared or disappeared and a model newly
    marked changed - not an edit in place in a model already unsaved.

    Pure - no file, no Revit, no SDK - so tests/test_read_door.py runs every
    outcome, and runs it over every fragment in the library, where CI can.
    """
    level = level_named(declared)
    if level is None:
        return ("'%s' does not say what risk it carries in a form Heron can read, "
                "so it will not be run. Nothing has been sent to Revit." % capability)

    ceiling = risk_of(door)
    if level <= ceiling:
        return None

    within = " and ".join(NAMES[n] for n in sorted(NAMES) if n <= ceiling)
    if level <= EXECUTE:
        # NOT revit_change: a capability that changes nothing that exists
        # does not need the Changes switch, and sending the chat there for it
        # is how "show me these" came to need write permission.
        instead = ("A capability declared %s changes nothing that exists, and "
                   "revit_show runs it - with Changes off, and no transaction "
                   "open." % NAMES[level])
    elif level <= MODIFY:
        instead = ("A change belongs to revit_change, and that needs Changes "
                   "switched on in Heron's Settings in Revit.")
        # THE ONE MODIFY JOB A SHOW REQUEST IS USUALLY AFTER. Revit's temporary
        # isolate needs a transaction, so ISOLATE_ELEMENTS is MODIFY (D-125);
        # the fixed operation does it with Changes off. Said only for an
        # isolate: under any other change it would read as a way round the
        # refusal, which no refusal here may offer.
        if door == "revit_show" and "ISOLATE" in (capability or "").upper():
            instead += (" To isolate elements in the active view with Changes "
                        "off, revit_isolate_temporary does it.")
    else:
        # D-106: the level has its own switch now, and saying which one is
        # the whole of the way forward.
        switch = "Admin" if level == ADMIN else "Publish"
        instead = ("A capability declared %s belongs to revit_change, and that "
                   "needs %s switched on in Heron's Settings in Revit, with Changes."
                   % (NAMES[level], switch))
    return ("'%s' is declared %s, and %s runs nothing above %s - %s only. "
            "Nothing has been sent to Revit. %s"
            % (capability, NAMES[level], door, NAMES[ceiling], within, instead))


def below_refusal(door, declared, capability):
    """
    Why one fragment is BELOW what a writing door is for - or None when the
    door may run it. The floor to `door_refusal`'s ceiling, read from the
    same table and never typed a second time.

    revit_change HAD A CEILING AND NO FLOOR (FRAGMENT-ISSUES 5b-1161). The
    client's `risk_refusal` lets every runnable risk through and
    `write_operation` sends each as `run_fragment_write`, so a capability
    that only READS, asked for through revit_change, ran as a change: behind
    the Changes switch, PROVEN or refused, inside a transaction group, and
    Revit could ask Keep or Discard about a change that is not one. The read
    door runs it with every switch off and no transaction open, so that is
    where it is sent - `revit_read`'s own ceiling decides, whatever that
    becomes.

    A DOOR THAT DOES NOT WRITE HAS NO FLOOR. revit_show runs a READ as
    harmlessly as revit_read does - no switch, no transaction - so only a
    door declared MODIFY or above answers here.

    EXECUTE AND SUGGEST ARE NOT REFUSED, AND THAT IS RECORDED RATHER THAN
    DECIDED HERE. Row 5b-1161 asks for everything below MODIFY to be sent
    away. Three things stand on revit_change running an EXECUTE today: a
    saved command whose capability is above ANALYZE is run through
    revit_change (docs/49 section 2, D-151) and the Heron panel has no show
    door; D-125 item 1 defines how the WRITE path runs a `noTransactionOpen`
    fragment such as OPEN_VIEW; and OPEN_FAMILY_FOR_EDITING, EXECUTE, is
    refused by revit_show for writing to disk (row 5b-591), so sending it
    there would be a refusal that names a door which refuses too. The row
    stays open for them.

    An unreadable risk answers None: it is `risk_refusal`'s to refuse, and
    revit_change asks that first. Pure, so tests/test_read_door.py runs it
    over every fragment in the library.
    """
    level = level_named(declared)
    if level is None or not writes(door):
        return None
    reader = "revit_read"
    if level > risk_of(reader):
        return None
    return ("'%s' is declared %s, which changes nothing in the model, and %s is for "
            "changes: there it would run as one - behind the Changes switch, inside a "
            "transaction group, where Revit can ask Keep or Discard about a change "
            "that is not one. Nothing has been sent to Revit. %s runs it - with "
            "Changes off, and no transaction open."
            % (capability, NAMES[level], door, reader))


#: The need a card declares to run with NO transaction open (D-125) - the
#: add-in's RevitFragment.NoTransactionNeed, held to its spelling by
#: tests/test_read_door.py.
NO_TRANSACTION_NEED = "noTransactionOpen"


def dry_run_refusal(declared, needs, capability, outside=None):
    """
    Why one fragment may not be asked of revit_change as a DRY RUN (D-155) -
    or None when it may.

    `declared` is the fragment's own `risk:` word and `needs` its
    `contract.needs`, both as the client's readers found them on this disk
    (heron_bridge_client.fragment_risk, fragment_needs) - None for either
    when it could not be read.

    A DRY RUN IS THE CHANGE ITSELF, ROLLED BACK, AND A ROLLBACK TAKES BACK
    WHAT REVIT'S TRANSACTIONS HOLD AND NOTHING ELSE. So a dry run is only
    for a job whose whole effect is inside the add-in's transaction group:

      PUBLISH          an export, a save or a sync is done once it runs.
                       D-155 item 3, and the sentence it gave.
      ADMIN            refused by the same item, in words of its own (#2164).
      EXECUTE          it acts on the screen or the session - a view opened,
                       a tab closed, another document brought to the front -
                       and OPEN_FAMILY_FOR_EDITING, declared EXECUTE, saves a
                       family to disk (row 5b-591). None of that is in a
                       transaction, so none of it comes back.
      noTransactionOpen  whatever the risk: the card says it runs with no
                       transaction open (D-125), so nothing it does is in
                       what is rolled back.
      no-dry-run       the card's own line, `outside` here: a MODIFY job Revit
                       keeps outside its undo. A heat map's colours stayed
                       after a rollback, and one cleared in a dry run was
                       lost (row 5b-2463).

    UNTIL 2026-11-12 THE DOOR TESTED THE OPERATION'S NAME, which is
    `run_fragment_write` for an EXECUTE card as for a MODIFY one. Every
    PROVEN EXECUTE card - `grep -l '^risk: EXECUTE' brain/fragments/*/
    fragment.yaml` lists them, and each one's `heron-status:` is in the
    same file - went to Revit as a dry run and came back "tried ... and
    rolled back" (found in review of #861; not run in Revit).

    AN UNREADABLE RISK OR CONTRACT IS REFUSED, for `door_refusal`'s reason:
    "I could not tell" must never read as "a rollback takes it all back".
    READ, ANALYZE and SUGGEST are not this function's: the first two are
    `below_refusal`'s, asked before it, and a card that proposes changes
    nothing a rollback would have to return.

    IT NAMES NO OTHER DOOR. Which door runs an EXECUTE card - revit_show, or
    none for one that writes a file - is the server's to say, card by card.

    BE HONEST ABOUT WHAT THIS IS - `door_refusal`'s caveat again. It stops a
    MISTAKE made through this server. The add-in never sees a card's risk,
    and still runs whatever it is sent without `apply` and rolls back what
    it can: the proving tools depend on exactly that.

    Pure, so tests/test_read_door.py runs every outcome and the library.
    """
    level = level_named(declared)
    if level is None:
        return ("'%s' does not say what risk it carries in a form Heron can read, so "
                "Heron cannot tell whether a rollback takes back all it does. Nothing "
                "has been sent to Revit." % capability)
    if level > PUBLISH:
        # AN ADMIN JOB GETS ITS OWN REASON (issue #2164). It shared Publish's -
        # "an export, a save or a sync" - and most Admin jobs are none of those:
        # a project parameter added stays in the model, and its kept run says
        # Undo takes it back. D-155 item 3 refuses it either way.
        return ("'%s' is an Admin job - it sets up the whole project, or makes, opens or "
                "closes a file - and a dry run cannot take one back for certain: rolling the "
                "model back does not undo a file made, opened or closed, so Heron does not "
                "try any Admin job that way. To look before you change, ask through "
                "revit_read for what the project has now. Nothing has been sent to Revit."
                % capability)
    if level > MODIFY:
        return ("'%s' is a Publish job, and a dry run cannot take one "
                "back - an export, a save or a sync is done once it runs, and "
                "rolling the model back does not undo it. Nothing has been "
                "sent to Revit." % capability)
    if level == EXECUTE:
        return ("'%s' is declared EXECUTE: it acts on the screen or the session, not "
                "inside a transaction, and a dry run takes back only what Revit's "
                "transactions hold - a view it opened, a tab it closed or a file it "
                "wrote would stand. Nothing has been sent to Revit." % capability)
    if needs is None:
        return ("'%s' could not be read with certainty - its contract is unclear, so "
                "Heron cannot tell whether a rollback takes back all it does. Nothing "
                "has been sent to Revit." % capability)
    if any(isinstance(need, dict) and need.get("name") == NO_TRANSACTION_NEED
           for need in needs):
        return ("'%s' declares %s: it runs with no transaction open (D-125), so "
                "nothing it does is inside what a dry run rolls back. Nothing has "
                "been sent to Revit." % (capability, NO_TRANSACTION_NEED))
    if outside is not None:
        return ("Nothing has been sent to Revit. A dry run of '%s' cannot be taken back. %s"
                % (capability, outside or "Its card says so. Ask for the change itself."))
    return None


# WHAT A FRAGMENT'S CODE WRITES TO DISK, read as code: comments and string
# literals blanked first, so a header that names SaveAs is not a SaveAs.
#
# THE READ AND SHOW DOORS RUN WITH EVERY SWITCH OFF, and what they promise is
# that only the screen can change. A file written is more than that - saving,
# exporting and printing are Publish's (D-106) - and no transaction is needed
# to write one, so Revit's refusal of a change outside a transaction does not
# stop it. OPEN_FAMILY_FOR_EDITING, declared EXECUTE, writes a family to a
# folder with OverwriteExistingFile on: through revit_show it would have
# replaced a .rfa on disk with Changes, Admin and Publish all off. Row 5b-591.
#
# IT STOPS A FRAGMENT THAT SAYS WHAT IT DOES. A write through reflection or
# another assembly is not seen - the same limit HeronSourceScan states for the
# add-in's transaction check.
_DISK_WRITE = re.compile(
    r"\.(SaveAs|Save|SaveAsFamily|SaveAsCloudModel|Export|ExportImage|Print|SubmitPrint"
    r"|SynchronizeWithCentral)\s*\("
    r"|\bFile\.(Write\w*|Append\w*|Copy|Move|Delete|Create\w*|OpenWrite|Replace)\s*\("
    r"|\bDirectory\.(CreateDirectory|Delete|Move)\s*\("
    r"|\bnew\s+(?:System\.IO\.)?(StreamWriter|FileStream)\s*\(")


def code_only(source):
    """
    `source` with every C# comment and string or character literal blanked,
    lines kept - the Python half of Heron.Core's HeronSourceScan.CodeOnly.
    Regular, verbatim (@"..."), interpolated ($"...") and both.
    """
    if not source:
        return source or ""
    out = []
    i, n = 0, len(source)
    while i < n:
        c = source[i]
        nxt = source[i + 1] if i + 1 < n else ""
        if c == "/" and nxt == "/":
            while i < n and source[i] != "\n":
                out.append(" ")
                i += 1
            continue
        if c == "/" and nxt == "*":
            out.append("  ")
            i += 2
            while i < n and not (source[i] == "*" and i + 1 < n and source[i + 1] == "/"):
                out.append("\n" if source[i] == "\n" else " ")
                i += 1
            if i < n:
                out.append("  ")
                i += 2
            continue
        start, verbatim = i, False
        while i < n and source[i] in "$@":
            verbatim = verbatim or source[i] == "@"
            i += 1
        if i < n and source[i] == '"' and (i > start or c == '"'):
            out.append(" " * (i - start + 1))
            i += 1
            while i < n:
                if verbatim and source[i] == '"' and i + 1 < n and source[i + 1] == '"':
                    out.append("  ")
                    i += 2
                    continue
                if not verbatim and source[i] == "\\" and i + 1 < n:
                    out.append("  ")
                    i += 2
                    continue
                if source[i] == '"':
                    out.append(" ")
                    i += 1
                    break
                out.append("\n" if source[i] == "\n" else " ")
                i += 1
            continue
        i = start
        if c == "'":
            out.append(" ")
            i += 1
            while i < n and source[i] not in "'\n":
                if source[i] == "\\" and i + 1 < n:
                    out.append(" ")
                    i += 1
                out.append(" ")
                i += 1
            if i < n and source[i] == "'":
                out.append(" ")
                i += 1
            continue
        out.append(c)
        i += 1
    return "".join(out)


def writes_to_disk(source):
    """The first call in `source` that writes to disk, as written - or None."""
    found = _DISK_WRITE.search(code_only(source or ""))
    return found.group(0).rstrip("( ") if found else None


def disk_refusal(door, capability, source):
    """
    Why `door` - a door that runs with every switch off - will not run this
    source, or None. Pure, so tests/test_read_door.py runs it over the library.
    """
    found = writes_to_disk(source)
    if found is None:
        return None
    return ("'%s' writes to disk - its code calls %s - and %s runs only what "
            "changes nothing beyond the screen, with every switch off. Nothing has "
            "been sent to Revit. Saving, exporting and printing are Publish's "
            "(D-106), behind the owner's own switch."
            % (capability, found.lstrip("."), door))


# THE REVIT CALLS REFUSED WHILE THE DOCUMENT IS MODIFIABLE - row 5b-2269.
# Each throws "The active document is currently modifiable" (or "Close the
# transaction before calling EditFamily") when a transaction is open, and the
# change door opens one round every card that declares nothing else. Found by
# name in the code, as `_DISK_WRITE` is, so a comment or a string naming one
# does not count.
_REFUSED_IN_TRANSACTION = re.compile(r"\.(OpenAndActivateDocument|EditFamily)\s*\(")

#: The needs that say how a card runs with no transaction open round it: D-125's
#: none-open-in-the-group, D-192's no group at all, and D-112's own edit scope.
_RUNS_WITHOUT_TRANSACTION = (NO_TRANSACTION_NEED, "noGroupOpen", "editScopeFailures")


def transaction_refusal(declared, needs, source, capability):
    """
    Why revit_change will not send this EXECUTE card - its code makes a Revit
    call refused while a transaction is open, and nothing it declares keeps one
    from being opened round it - or None when it may go.

    ROW 5b-2269. `revit_change` sent ACTIVATE_DOCUMENT, declared EXECUTE, as a
    change: inside a transaction, where Revit refused `OpenAndActivateDocument`
    with "The active document is currently modifiable" and the chat read
    NOTHING CHANGED for a job revit_show does in one call. revit_read turns an
    EXECUTE card away before anything is sent; this door sent it.

    NARROWER THAN ROW 5b-1161, ON PURPOSE. That row (issue #927) asks the owner
    whether everything below MODIFY leaves this door, and `below_refusal` says
    what stands on EXECUTE running here: saved commands, OPEN_VIEW under D-125,
    OPEN_FAMILY_FOR_EDITING. None of them is caught: this refuses only a card
    that CANNOT run here, because the call it exists to make is refused inside
    a transaction and it declares none of `_RUNS_WITHOUT_TRANSACTION`.

    NOT "RUN IT WITH NO TRANSACTION" INSTEAD. `noTransactionOpen` keeps the
    group, and `OpenAndActivateDocument` inside one threw "An internal error
    has occurred" on Revit 2024 (OPEN_FAMILY_FOR_EDITING's NY3, row 5b-1820);
    `noGroupOpen` is for an Admin or a Publish job only (D-192).

    `declared` is the card's `risk:` word, `needs` its contract needs as the
    client reads them (None when unreadable - `risk_refusal` and the door's own
    contract check refuse that), `source` its C#. Pure, so
    tests/test_read_door.py runs it over the library.
    """
    if level_named(declared) != EXECUTE or needs is None:
        return None
    names = set()
    for need in needs:
        name = need.get("name") if isinstance(need, dict) else need
        if name:
            names.add(name)
    if names.intersection(_RUNS_WITHOUT_TRANSACTION):
        return None
    found = _REFUSED_IN_TRANSACTION.search(code_only(source or ""))
    if found is None:
        return None
    return ("'%s' is declared EXECUTE and its code calls %s, which Revit refuses while "
            "a transaction is open - \"The active document is currently modifiable\". "
            "revit_change runs every change inside one, so it would only fail there. "
            "Nothing has been sent to Revit. revit_show runs it - with Changes off, and "
            "no transaction open." % (capability, found.group(1)))



# THE SAFETY LABELS MCP LETS A SERVER PUT ON A TOOL, in the protocol's own
# spelling. A host reads them to decide what it may call without asking - and
# a host that is told nothing assumes the worst: not read-only, destructive,
# not idempotent, reaching the open world. So an unlabelled tool is safe, and
# a WRONG label is the only real danger: a write marked read-only is one a
# host may run unasked.
#
# THAT IS WHY THEY ARE DERIVED HERE AND NEVER TYPED AT A TOOL. The risk in
# TOOLS is what the add-in's gate is checked against; a label typed beside a
# decorator would be a second declaration of the same fact, free to drift.
# Two more facts go into them since D-202, each declared once, below: what a
# tool KEEPS outside the model, and whether it reaches past this PC.
#
#   read-only    below EXECUTE, and not in KEEPS: READ, ANALYZE and SUGGEST
#                change nothing in the model - docs/12 section 1: observe,
#                compute, propose - and a tool that keeps the modeller's own
#                things is not read-only for that (D-202)
#   destructive  MODIFY and above - the boundary docs/12 draws, and the one
#                `writes()` already answers - and a tool in KEEPS that can
#                replace or delete a thing the modeller kept
#   idempotent   everything that does not write, but for a tool in KEEPS that
#                adds something new on every call. Asking a read twice costs
#                nothing; asking a write twice can do the work twice, which is
#                exactly why the bridge client sends writes idempotent=False
#   open world   only a tool in OPEN_WORLD, and none is (D-202). Until D-202
#                it was left unset, which a host reads as open.
#
# EXECUTE IS NEITHER READ-ONLY NOR DESTRUCTIVE, and that was judged, not
# assumed: selecting, zooming and Temporary Hide/Isolate change nothing in the
# model, but they replace what the modeller has selected or isolated in the
# Revit in front of them, and a host that runs a read-only tool unasked would
# do that unasked. Not destructive, because nothing they change is kept: Reset
# Temporary Hide/Isolate, a new selection or closing the model puts it back.
#
# THE LABELS ARE ADVICE TO THE HOST. The gate is the add-in's, on the far side
# of the pipe, and nothing here moves it.
CAUTIOUS = {"readOnlyHint": False, "destructiveHint": True, "idempotentHint": False,
            "openWorldHint": True}


# WHAT A TOOL KEEPS OUTSIDE THE MODEL, ON THE MODELLER'S WORD (D-202). Risk
# says what a tool can do to the MODEL, and every tool here is READ or ANALYZE
# by that measure - rightly, for the gate. But each also keeps something the
# modeller gave or chose, in Heron's own folder on this PC, and a later answer
# depends on it: a host must not call one unasked as if it kept nothing.
#
# A RECORD HERON KEEPS OF ITS OWN WORKING IS NOT ONE OF THESE, and the line is
# drawn on purpose: the audit trail every call writes, a capability noted as
# wanted for the gap report (heron_resolve), the dashboard's last numbers kept
# to compare with (revit_model_dashboard), a picture written and deleted again
# (revit_view_image), a table put on the Companion page (revit_edit_table,
# revit_offer_settings). None of those is the modeller's to lose.
#
# Each row: what it keeps, read off its code on 2026-11-26; `removes` when it
# can replace or delete a thing the modeller kept (destructive); `every_call`
# when asking again adds another (not idempotent).
KEEPS = {
    "heron_hvac": {
        "keeps": "the project's governing standards once the modeller has said "
                 "them (D-111); a changed answer replaces the old one, which "
                 "stays in the record's history (heron_designbasis)",
        "removes": False, "every_call": False},
    "heron_fire": {
        "keeps": "the project's governing fire standards, as heron_hvac keeps "
                 "its own (D-111)",
        "removes": False, "every_call": False},
    "heron_earlier_answers": {
        "keeps": "a copy of the earlier answers the modeller says are this "
                 "model's, or that none are; the old files stay, and a model "
                 "answers once (D-113)",
        "removes": False, "every_call": False},
    "heron_add_document": {
        "keeps": "the named document's clauses in Heron's knowledge store for "
                 "the place the modeller said, and one line in that store's "
                 "list of documents - only on the second call, after their "
                 "OK; the file itself is never copied, and adding it again "
                 "unchanged reuses what is kept (heron_ingest.add_from_chat)",
        "removes": False, "every_call": False},
    "revit_building_loads": {
        "keeps": "each finished run with the answers it was given, for the "
                 "project - a new run file on every call "
                 "(heron_building_loads.save)",
        "removes": False, "every_call": True},
    "revit_sprinkler_hydraulics": {
        "keeps": "the project's fire standards once said, and each finished "
                 "run with its answers - a new run file on every call "
                 "(heron_sprinkler_run.save)",
        "removes": False, "every_call": True},
    "revit_sprinkler_layout": {
        "keeps": "the project's sprinkler standard once said, and the job's "
                 "answers (heron_sprinkler_layout.save_inputs)",
        "removes": False, "every_call": False},
    "heron_commands": {
        "keeps": "the modeller's saved commands: save, replace=true and "
                 "delete write and remove their files (heron_commands)",
        "removes": True, "every_call": False},
    "heron_checklist": {
        "keeps": "the modeller's checklists - save, replace=true and delete - "
                 "and each finished run, so the next says what changed; "
                 "report=true writes Excel and HTML files (heron_checklists)",
        "removes": True, "every_call": True},
}

# THE TOOLS THAT REACH PAST THIS PC (D-202): none. Every Heron tool talks to a
# Revit on this PC through its named pipe, to Heron's own files, or to the
# Companion page on 127.0.0.1 - and heron_research says in its own words that
# Heron does not fetch: the host has the network (D-01). The one download a
# tool can set off is the library encoder's weights, ONCE, on a machine that
# has never held them (brain/heron_embed.py): a part being installed, not
# where the tool reaches, and the same for every tool that searches.
# tests/test_tool_registry.py holds that no file of the server imports a
# network client; a tool that needs one joins this list in the same change.
OPEN_WORLD = ()


def annotations(tool):
    """
    The MCP safety labels for one tool, read off its declared risk, what it
    keeps outside the model (KEEPS) and whether it reaches past this PC
    (OPEN_WORLD).

    A tool nobody declared gets CAUTIOUS - the worst reading of every label,
    which is also what a host assumes of a tool with none. That is not a
    default risk (risk_of still refuses to invent one); it is the one label
    that cannot let a host call something unasked.
    """
    try:
        risk = risk_of(tool)
    except NotDeclared:
        return dict(CAUTIOUS)
    kept = KEEPS.get(tool)
    return {
        "readOnlyHint": risk < EXECUTE and kept is None,
        "destructiveHint": risk >= MODIFY or bool(kept and kept["removes"]),
        "idempotentHint": not writes(tool) and not (kept and kept["every_call"]),
        "openWorldHint": tool in OPEN_WORLD,
    }


# WHAT A MODELLER SEES A TOOL CALLED (D-202). MCP lets a host show a tool by a
# title rather than by its name, and a name - revit_isolate_temporary - is a
# code word. Short, in Revit words, and saying what the tool does to the
# model where it does anything: a host that asks "allow Change the Revit
# model?" has asked the right question. Declared once, here, for the reason
# the labels are; tests/test_tool_registry.py fails on a tool without one.
TITLES = {
    "revit_health":               "Check the Revit connection",
    "heron_version":              "Heron and add-in versions",
    "revit_use_session":          "Choose which Revit to work in",
    "revit_use_this_model":       "Work on the model in front",
    "revit_release":              "Free a model for another chat",
    "revit_select_by_category":   "Select elements by category",
    "revit_links":                "List linked models",
    "revit_phases":               "List phases and design options",
    "revit_systems":              "List duct and pipe systems",
    "revit_parameters":           "Read element parameters",
    "revit_groups":               "List groups and assemblies",
    "revit_levels":               "List levels and grids",
    "revit_worksets":             "List worksets and who owns what",
    "revit_views":                "List views",
    "revit_sheets":               "List sheets",
    "revit_view_image":           "Take a picture of a view",
    "revit_rooms":                "List rooms, spaces and areas",
    "revit_schedules":            "List schedules",
    "revit_families":             "List families and types",
    "revit_export_check":         "Check an export before it is made",
    "revit_imports":              "List imported and linked files",
    "revit_annotation":           "List dimensions, tags and text",
    "revit_preview_move":         "Preview moving elements",
    "revit_apply_move":           "Move elements (after a preview)",
    "revit_change":               "Change the Revit model",
    "revit_read":                 "Read from the Revit model",
    "revit_show":                 "Show elements in Revit",
    "revit_isolate_temporary":    "Temporarily isolate or hide",
    "revit_reset_temporary":      "Reset temporary hide/isolate",
    "revit_undo_last":            "Undo Heron's last change",
    "heron_capabilities":         "What Heron can do",
    "heron_resolve":              "What to give a capability",
    "heron_lookup":               "Find the capability for a request",
    "heron_method":               "The steps of a multi-step job",
    "heron_why":                  "Why Heron cannot do something",
    "heron_context":              "What a request would be given",
    "heron_check":                "Check an answer against its clauses",
    "heron_standards":            "Ask each standards source",
    "heron_research":             "What Heron's standards do not cover",
    "heron_research_check":       "Check an outside answer's citations",
    "heron_hvac":                 "HVAC design calculations",
    "heron_fire":                 "Fire protection calculations",
    "heron_earlier_answers":      "Answers kept for a shared template",
    "heron_add_document":         "Add a document to Heron's knowledge",
    "heron_gaps":                 "What failed or was slow lately",
    "heron_run_record":           "Everything a change did",
    "heron_compatibility":        "Which Revit versions work",
    "heron_diagnose":             "Find what is wrong with Heron",
    "heron_companion":            "Open the Heron Companion",
    "heron_commands":             "Saved commands",
    "heron_checklist":            "QA checklists",
    "heron_sheet_list":           "Read a sheet list from Excel",
    "revit_edit_table":           "Open an editable parameter table",
    "revit_building_loads":       "Heating and cooling loads",
    "revit_sprinkler_hydraulics": "Sprinkler hydraulic calculation",
    "revit_sprinkler_layout":     "Plan a sprinkler layout",
    "revit_model_dashboard":      "Model dashboard",
    "revit_offer_settings":       "Offer settings as a table",
}


def title_of(tool):
    """The title a host shows for a tool, or None for one nobody titled -
    which tests/test_tool_registry.py fails on, rather than this inventing
    one from the name."""
    return TITLES.get(tool)


def describe():
    """
    Every tool and what it can do, worst first.

    This is the answer to "which of Heron's tools can change my model?" - the
    question that could not be answered from a table before this file existed.
    """
    rows = sorted(TOOLS.items(), key=lambda item: (-item[1][0], item[0]))
    width = max(len(name) for name in TOOLS)
    lines = []
    for name, (risk, op) in rows:
        mark = "  <- CHANGES THE MODEL" if risk >= MODIFY else ""
        lines.append("  %-*s  %-8s%s" % (width, name, NAMES[risk], mark))
        # AND WHAT ELSE IT CAN SEND, on the line under it - the answer to
        # "which tools can change my model" is incomplete without it (D-106).
        for level in sorted(ALSO_REACHES.get(name, {})):
            lines.append("  %-*s  %-8s  also, as %s - only while the owner's %s "
                         "switch is on" % (width, "", NAMES[level],
                                           ALSO_REACHES[name][level],
                                           "Admin" if level == ADMIN else "Publish"))
    return "\n".join(lines)


# WHAT THE TOOL LIST COSTS A CHAT - D-03's accepted cost, measured rather than
# typed. "MCP tool schemas cost context on every request": every tool in
# ALWAYS_LOADED is in every chat's context before the modeller types, and
# every other tool joins it the moment a search loads it. The count was typed
# in prose once (the comment on ALWAYS_LOADED: about 9,000 for five,
# 2026-10-01), and on 2026-10-17 the six there measured 6,802 off the source -
# so the sizes are a command, as the inventory is.
#
# THE DESCRIPTION IS READ OFF THE SOURCE, with ast, so it needs no SDK and
# runs in CI - and it is EXACTLY what a host is served, because the server
# hands the SDK `inspect.cleandoc` of the docstring (_Labelled.tool), which is
# what ast.get_docstring returns. Before 2026-10-17 the SDK was handed the raw
# docstring, which Python 3.12 - the owner's - keeps indented four spaces a
# line, so the same tool cost more on his PC than in a 3.13 container.
# tests/test_mcp_serves.py holds the two to each other through a real SDK.
#
# THE SCHEMA AND THE WHOLE TOOL need the SDK, because the SDK writes the
# schema from the signature at run time. Without one they are NOT MEASURED,
# and said to be, never reported as zero.
#
# WHICH FILES ARE THE SERVER'S SOURCE - ONE LIST, AND EVERY READER ASKS IT.
#
# The server cannot be imported without the MCP SDK, which CI leaves out on
# purpose, so whatever holds it to a rule there READS it: `descriptions`
# below, heron_diagnose, tools/generate-api-docs.py and every suite that
# checks a tool's body as text. Until 2026-11-11 each of them typed the path
# of the one file the server is, so no function could move to a second file
# without every reader being edited in the same change (FRAGMENT-ISSUES row
# 5b-1542). The path has one owner now. A file joins the server's source by
# joining this list and by nothing else, and tests/test_tool_registry.py
# fails on a file in this folder that registers a tool and is not on it.
#
# THE ORDER IS THE ORDER THE TEXT IS READ IN, AND THE ENTRY FILE IS LAST - the
# one a host starts (.mcp.json). It ends in the `if __name__ == "__main__"`
# block that runs the server and does not return, so everything the server
# defines is above that block: in the one text as in the one file.
#
# NOT ONE FILE SINCE 2026-11-11 (row 5b-1555). heron_server_core.py is first:
# what every file of the server shares - the server object, this chat's
# state, what every tool call passes through - and no tool. A file that holds
# tools goes between it and the entry file, which imports each of them:
# heron_inventory.py is the inventory reads, revit_phases to revit_groups.
# So does a file of helpers the entry file moved out and imports near its top
# - heron_fragment_values.py, heron_pinned_model.py and heron_why_facts.py
# since 2026-11-24. They hold no tool, so they register nothing and their
# place in the list changes nothing a host is served; they are on it because
# the suites read those helpers as text, through server_text().
#
# AND THE LIST'S ORDER IS HALF OF THE ORDER A HOST IS SERVED THE TOOLS IN. The
# SDK lists tools in the order they register, which for a tool in another
# file is wherever the entry file's import of that file stands - one line,
# and moving it to the top of the file reordered every chat's tool list while
# every suite passed (review of row 5b-1555). So the rule is written down, in
# `served_order` below: the entry file's own tools first, as it defines them,
# then each other file's, in this list's order. The entry file imports the
# tool files below its last tool, in that order, and two suites hold it there.
SERVER_FILES = ("heron_server_core.py", "heron_fragment_values.py", "heron_pinned_model.py",
                "heron_why_facts.py", "heron_inventory.py", "heron_mcp_server.py")


def server_files():
    """
    The server's source files as paths, in SERVER_FILES' order - for a reader
    that parses each file alone, or must say WHICH file a thing is in. The
    last is the entry file.
    """
    here = os.path.dirname(os.path.abspath(__file__))
    return [os.path.join(here, name) for name in SERVER_FILES]


def server_text(errors="strict"):
    """
    The server's source as ONE text - for a reader that searches it.

    Every listed file, in order, with two blank lines between one file and the
    next: what ends a top-level function in this folder, so a reader that cuts
    a function there stops at the end of its file. While the list holds one
    file, this is that file's text to the character.

    A listed file that cannot be read RAISES, as `open` does: a server read
    one file short would pass every check that looks for something absent.
    `errors` is `open`'s own - heron_diagnose passes "replace", because a
    probe must not stop at a byte.
    """
    text = ""
    for path in server_files():
        with io.open(path, encoding="utf-8", errors=errors) as fh:
            part = fh.read()
        text = text.rstrip("\n") + "\n\n\n" + part if text else part
    return text


def descriptions(path=None):
    """
    {tool: the description a host is served} for every `@server.tool()` - in
    every file of SERVER_FILES, each parsed alone, or in the one file at `path`.
    """
    found = {}
    for one in ([path] if path else server_files()):
        with io.open(one, encoding="utf-8") as fh:
            tree = ast.parse(fh.read(), one)
        for node in tree.body:
            if isinstance(node, ast.FunctionDef) and any(
                    ast.unparse(d) == "server.tool()" for d in node.decorator_list):
                found[node.name] = ast.get_docstring(node) or ""
    return found


def tool_files():
    """The listed files that hold a tool, by name, in SERVER_FILES' order - a
    file that only holds what the others share is not one of them."""
    return [name for name, path in zip(SERVER_FILES, server_files()) if descriptions(path)]


def served_order():
    """
    Every tool by name, in the order a host is served them - read off the
    source, so it needs no SDK.

    THE RULE (the comment on SERVER_FILES has why): the entry file's own
    tools, in the order that file defines them, then every other listed
    file's, file by file in the list's order. It does not look at where the
    entry file imports a tool file, and that is the point: this is what the
    order is MEANT to be, tests/test_mcp_serves.py holds a real SDK's list to
    it, and tests/test_api_docs.py holds the import lines to it as text.
    """
    files = server_files()
    return (list(descriptions(files[-1]))
            + [name for path in files[:-1] for name in descriptions(path)])


def served_tools():
    """
    (every tool as the SDK serves it, as protocol JSON, None) - or (None, why)
    when no SDK can serve them here.

    BaseException, for the reason tests/test_mcp_serves.py gives: a broken SDK
    install raises a native panic that is not an Exception, and a size report
    must say it could not measure rather than die with a traceback.
    """
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    try:
        import asyncio
        import heron_mcp_server as served
        listed = asyncio.run(served.server.list_tools())
        return [t.model_dump(by_alias=True, exclude_none=True, mode="json")
                for t in listed], None
    except BaseException as why:                            # noqa: BLE001
        if isinstance(why, KeyboardInterrupt):
            raise
        return None, "%s: %s" % (type(why).__name__, why)


def instructions_size():
    """(characters of host.chat every chat is given, None) - or (None, why)."""
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    try:
        import heron_brain
        return len(heron_brain.host_instructions()), None
    except Exception as why:                                # noqa: BLE001
        return None, "%s: %s" % (type(why).__name__, why)


def sizes(served=None, path=None):
    """
    What each tool costs, largest first, and the totals a budget is held to.

    `served` is served_tools()'s list, or None to measure descriptions only.
    A size that was not measured is None, never 0.
    """
    by_name = dict((t.get("name"), t) for t in (served or []))
    rows = []
    for name, text in descriptions(path).items():
        tool = by_name.get(name)
        rows.append({
            "tool": name,
            "always_loaded": name in ALWAYS_LOADED,
            "description": len(text),
            "schema": (len(json.dumps(tool.get("inputSchema") or {}))
                       if tool is not None else None),
            "whole": len(json.dumps(tool)) if tool is not None else None,
        })
    rows.sort(key=lambda r: (-(r["whole"] or r["description"]), r["tool"]))

    def total(key, only_always=False):
        picked = [r[key] for r in rows if r["always_loaded"] or not only_always]
        return None if any(v is None for v in picked) else sum(picked)

    return {
        "tools": rows,
        "description": total("description"),
        "whole": total("whole"),
        "always_loaded_description": total("description", True),
        "always_loaded_whole": total("whole", True),
    }


def print_sizes(as_json=False):
    """`--sizes`: every tool's cost and the totals, derived on the spot."""
    served, why = served_tools()
    report = sizes(served)
    report["instructions"], unread = instructions_size()
    report["not_measured"] = dict((k, v) for k, v in (("schemas", why),
                                                      ("instructions", unread)) if v)
    if as_json:
        print(json.dumps(report, indent=2, sort_keys=True))
        return 0

    def say(value, absent="-"):
        return absent if value is None else "{:,}".format(value)

    print("What each MCP tool costs a chat, in characters, largest first.")
    print("* is in ALWAYS_LOADED: in every chat's context before the modeller types.")
    print()
    width = max(len(r["tool"]) for r in report["tools"])
    print("  %-*s  %11s  %7s  %7s" % (width + 2, "tool", "description", "schema", "whole"))
    for r in report["tools"]:
        print("  %-*s  %11s  %7s  %7s" % (width + 2, r["tool"] + (" *" if r["always_loaded"] else ""),
                                          say(r["description"]), say(r["schema"]), say(r["whole"])))
    print()
    print("  %d tools. Descriptions %s; the whole list as served %s."
          % (len(report["tools"]), say(report["description"]),
             say(report["whole"], "NOT MEASURED")))
    print("  ALWAYS_LOADED, %d tools: descriptions %s; as served %s."
          % (len(ALWAYS_LOADED), say(report["always_loaded_description"]),
             say(report["always_loaded_whole"], "NOT MEASURED")))
    print("  The instructions every chat is given (host.chat): %s."
          % say(report["instructions"], "NOT MEASURED"))
    for what, reason in sorted(report["not_measured"].items()):
        print()
        print("  NOT MEASURED - %s: %s" % (what, reason))
        if what == "schemas":
            brain = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(
                os.path.abspath(__file__)))), "brain")
            if brain not in sys.path:
                sys.path.insert(0, brain)
            import heron_install as INSTALL
            print("  The descriptions above are read off the source and need no SDK;")
            print("  a schema is written by the SDK, so it needs one:  %s"
                  % INSTALL.install_line("pip install --user mcp"))
    print()
    # THE FILES THAT HOLD A TOOL, not every listed file: one of them holds only
    # what the others share, and has no docstring a description was read from.
    print("Descriptions from %s's own docstrings; schemas and the whole"
          % " and ".join(tool_files()))
    print("tool from the SDK's own list. The budget is tests/test_tool_sizes.py.")
    return 0


def main(argv=None):
    """
    Print the registry. THE INVENTORY IS DERIVED, NEVER TYPED.

    Two places in this repository listed the MCP tools in prose - brain's
    README said "four" and this server's own module header listed seven - and
    adding `heron_check` and `heron_standards` left both of them wrong, on
    exactly the descriptions a reviewer reads to find out what Heron can
    reach and what it can change. A hand-typed list of callable surfaces is a
    security claim with a half-life. Found by a review 2026-09-11.

    So both now name this command instead, and this is the one place the
    answer lives:

        python mcp/server/heron_tools.py

    And what each one costs a chat, the same way:

        python mcp/server/heron_tools.py --sizes [--json]
    """
    argv = sys.argv[1:] if argv is None else argv
    if "--sizes" in argv:
        return print_sizes(as_json="--json" in argv)
    print("Every MCP tool Heron declares, worst first. %d in all." % len(TOOLS))
    print()
    print(describe())
    print()
    print("Derived from heron_tools.TOOLS, which is what the server enforces.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
