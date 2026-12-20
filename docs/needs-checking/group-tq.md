# Needs checking — Group TQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-20 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TQ - a tool made or fixed in a working copy is used at once from the local tools folder, and "Save before unproven tools" starts OFF (D-248) - BUILT, NOT RUN IN REVIT (2026-12-20)

**Tracked as GitHub issue [#2100](https://github.com/Ajmalpshaik/Heron-AI/issues/2100) since 2026-12-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-248](../decisions/D-248.md) (Proposed, 2026-12-20). A tool made or fixed in a working copy reached the
modeller's chat only after its pull request merged and the main Heron folder was brought up to date. New
[`heron_local_tools.py`](../../brain/heron_local_tools.py): `python brain/heron_local_tools.py use <folder>`, run in the
working copy, copies that card into `local-tools` under Heron's data home (`%USERPROFILE%\.heron` on Windows) as
DRAFT, stamped with a fingerprint of the main folder's card - or *none* for a new tool. Every reader of a card - the
store, `heron_lookup`, `heron_resolve`, `revit_change`, `revit_read`, the command line - then reads the local copy in
place of the main card, or beside the main cards for a new tool, until the main folder's card changes; then the copy
steps aside by itself (*merged*, or *stepped aside*). And "Save before unproven tools"
(`HeronPermissions._needsSavedModel`, [D-247](../decisions/D-247.md), [D-121](../decisions/D-121.md)) now starts OFF at
every Revit start, adds no unsaved-model sentence to a reply, and its Settings row flips with no question. New method
[`make-or-fix-a-tool`](../../brain/skills/make-or-fix-a-tool.yaml); [`host.chat.yaml`](../../brain/instructions/host.chat.yaml)
and [`AGENTS.md`](../../AGENTS.md) point at it.

**What has been checked, and where:** only in a Linux cloud container, on scratch folders -
`tests/test_local_tools.py`, `tests/test_save_before_unproven.py` and `tests/test_keep_question.py` PASS, and the
add-in compiled for Revit 2020 and 2026 with `dotnet build`. **Never run in a real Revit and never on Windows:** not
the `%USERPROFILE%\.heron` folder, not a modeller chat that is already running reading a copy made after it
started, not the Settings row, not the switch's state after a Revit start.

**Where:** Ajmal PS's Windows PC, Revit 2024 first. The working copy is a worktree of its own
([D-189](../decisions/D-189.md)); the main Heron folder is never written by hand. TQ2 and TQ3 on a fresh scratch file
Heron opens, never a working model; TQ4 to TQ6 on a scratch copy changed and left unsaved. Every run Discarded unless
said. Check `revit_health` for a running job first.

| ID | Do this | Pass looks like |
|---|---|---|
| **TQ1** | **Put in use.** In a worktree, make or fix a small MODIFY tool, then from that worktree `python brain/heron_local_tools.py use <folder>`, then `python brain/heron_local_tools.py` | `use` says the copy is made, DRAFT; the list names `<folder>` "in use" - *new* for a tool the main folder has not got, *in front of the main Heron folder's card* for a fix; the copy is in `local-tools\<folder>` under `%USERPROFILE%\.heron`; `git status` in the main Heron folder shows nothing changed |
| **TQ2** | **Seen by another chat, with no restart.** A SEPARATE modeller chat opened from the main Heron folder - neither it nor Revit restarted after TQ1: `heron_lookup` for the tool, then `revit_change` with it on the fresh file | `heron_lookup` finds it, status DRAFT, the worktree's text (for a fix: the fixed card, not main's); `revit_change` runs it and Revit shows the Keep or Discard box; Discard leaves the file as it was. A FAIL: the lookup finds nothing, or main's old card is the one run |
| **TQ3** | **Negative:** in the same chat, a tool with no local copy, by `heron_lookup` and `revit_change` | Its status and version are the main folder's card's, unchanged, and it runs as it did before TQ1; `python brain/heron_local_tools.py` does not name it |
| **TQ4** | **No save asked.** TQ2's run again on a scratch copy with unsaved changes, "Save before unproven tools" in Heron's Settings left as Revit started it | Settings shows the row OFF; the run goes ahead behind the box with no save asked, and the chat's reply has no sentence about an unsaved model |
| **TQ5** | **Negative: the switch ON.** Turn "Save before unproven tools" ON in Heron's Settings, then the same run on the same unsaved copy | No question shown when the row is flipped; the run is refused with `ask_needs_saved_model`, nothing run, the copy unchanged. Turned OFF again: no question either |
| **TQ6** | **Starts OFF.** Leave it ON, restart Revit, open Heron's Settings | The row is OFF again, and TQ4 answers the same |
| **TQ7** | **After the merge.** Once the tool's pull request has merged and the main Heron folder is brought up to date (D-213's checks first): `python brain/heron_local_tools.py`, then TQ2's lookup and run | The tool is listed *merged* - or *stepped aside* if its card was changed in review, which the list says; either way the lookup and the run are the main folder's card, with its status there, not the local DRAFT |
| **TQ8** | **Negative: the pull is never stopped.** Between TQ1 and TQ7, with a copy in use: `git status`, then `git pull --ff-only origin main`, in the main Heron folder ([D-213](../decisions/D-213.md)) | `git status` clean - nothing of `local-tools` in the main folder; the pull fast-forwards or says it is up to date, and is never refused because of a local tool |
| **TQ9** | **Revit 2020** ([D-131](../decisions/D-131.md)) | TQ2 and TQ4 to TQ6 answer the same |

Nothing here signs or promotes anything. D-248 is Proposed; the owner's read-back of it is separate from this group.
