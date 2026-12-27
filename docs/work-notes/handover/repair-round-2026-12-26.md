# The repair round of 2026-12-26 - what is still open

> **Active.** Working from it: the session that runs the round, and whoever takes the Revit checks after it.
> **Closed when** the new add-in is installed on the owner's PC, and [Group UC](../../needs-checking/group-uc.md) has been run or
> belongs to its issue alone.
> Then this file is deleted: everything lasting is already in the places named below.

**What this is.** One session splits the filed faults over several parts. Each part has its own worktree, its own pull request and
an independent review, and they are merged one after another. The round's pull requests carry the label
`session-20261226`, which says at any time what is in main and what is open:
`gh pr list --label session-20261226 --state all`.

**In main, when this was written on 2026-12-27:** #2232 to #2248, #2260, #2268 to #2270, #2280, #2281, #2283 to #2287, #2292 to #2296, #2298
to #2302, #2304 and #2307, and the pull request that carries this note. #2282 is in main too and does not carry the label.

**The last six parts**

| Part | Pull request | What it did |
|---|---|---|
| WORDS2 | [#2300](https://github.com/Ajmalpshaik/Heron-AI/pull/2300) | the words of 23 tool cards, so that plain sentences find the right tool; its rows say what is still wrong |
| SMALL | [#2302](https://github.com/Ajmalpshaik/Heron-AI/pull/2302) | the installer's refusals shown whole, a fourth fabrication tool the compile check reads, 60 saved proving jobs, Replace Material |
| REFUSE | [#2299](https://github.com/Ajmalpshaik/Heron-AI/pull/2299) | a tool's own no told as a refusal only where that is certain; the other stops stay faults on purpose |
| PIN | [#2301](https://github.com/Ajmalpshaik/Heron-AI/pull/2301) | a list is read from the model the chat works on, not from the one in front |
| PIN2 | [#2307](https://github.com/Ajmalpshaik/Heron-AI/pull/2307) | isolate, hide, reset and the preview of a move refuse before they act when the chat's model is not in front; the test sweep refuses a word it does not know |
| PIN3 | [#2311](https://github.com/Ajmalpshaik/Heron-AI/pull/2311) | Select and Zoom in the Activity pane go by the file a change was made in |

REFUSE, PIN, PIN2 and PIN3 changed the add-in, so **the add-in is built again from the newest main before it is installed.**

**Not in main then**

| Part | What | Why it waits |
|---|---|---|
| REMEMBER | the switches always kept, its decision D-254 | [#2288](https://github.com/Ajmalpshaik/Heron-AI/pull/2288), a draft: **the owner decides** |
| Two proofs | see *What waits for the owner* | each takes a proven tool back to DRAFT until a new run is signed |

**Where everything is kept**

| What | Where |
|---|---|
| What changed, in plain words | [CHANGELOG](../../../CHANGELOG.md), *Repaired on 2026-12-26* |
| What a real Revit must show, and the cards to prove again | [Group UB](../../needs-checking/group-ub.md) first, then [Group UC](../../needs-checking/group-uc.md) and [Group UE](../../needs-checking/group-ue.md) |
| What a test PC must show | [Group UD](../../needs-checking/group-ud.md) - never on the PC somebody works on |
| Rows fixed, partly fixed or left | their own state cells: `grep -l "2026-12-26" docs/fragment-issues/row-5b-*.md` |
| New findings | rows [5b-2359](../../fragment-issues/row-5b-2359.md) to [5b-2399](../../fragment-issues/row-5b-2399.md), each with its issue |

**What ran in Revit:** part of Groups UB and UC, on Revit 2024 in the night of 26 December, with the add-in built from main
`f0afca3de`, on scratch projects that were not workshared. The results are in those two files and prove no tool. **Nothing merged
after it has run in Revit, and no real install or uninstall was run.**

**What waits for the owner**

- The merge of #2288, with the question in its decision: for every user, or only by choice.
- [D-252](../../decisions/D-252.md) and [D-253](../../decisions/D-253.md), both Proposed.
- Two proofs held on branches, not lost: `session/READS-held-20261226` (`SELECT_UNENCLOSED_ROOMS`) and
  `session/REPORTS2-held-20261226` (`REPORT_EXTERNAL_REFERENCES`). Each sends a proven tool that a starter checklist uses back
  to DRAFT until a new run is signed; both the change and the signature are his.
- Whether Heron refuses to delete a pinned element. It says which are pinned now, and deletes them all the same:
  [row 5b-2359](../../fragment-issues/row-5b-2359.md), issue [#2249](https://github.com/Ajmalpshaik/Heron-AI/issues/2249).
- Where a section made "through this" cuts: [row 5b-2331](../../fragment-issues/row-5b-2331.md), issue
  [#2119](https://github.com/Ajmalpshaik/Heron-AI/issues/2119).
- Whether an STL export that needs an updated Revit 2021 is accepted: [row 5b-2352](../../fragment-issues/row-5b-2352.md).
- What *"check the room tags"* asks for: which rooms carry a tag, or where the tags sit. Until he says, it reaches a tool that moves
  tags: [row 5b-2143](../../fragment-issues/row-5b-2143.md).
- How many dashboard reads Heron keeps: [row 5b-2348](../../fragment-issues/row-5b-2348.md).
- What the installer does with a build folder Windows will not open: [row 5b-2362](../../fragment-issues/row-5b-2362.md).
- His yes before the new add-in is installed, with Revit closed.

**Proofs owed, each run in Revit and signed by the owner**

- **Every one of the add-in's own reads.** Their signed proofs are all stale: `python tools/prove-agent.py check` names them.
- **Every tool that went from PROVEN to DRAFT in the round.** The list, with versions and the command that makes it, is *Cards to
  prove again* in [Group UC](../../needs-checking/group-uc.md); it is kept there alone. They still run meanwhile.

**Being repaired now**

- Nothing. PIN3 was the last part.

**Left to repair, nothing waiting for the owner**

- **Sentences that no wording of a card can win.** They need the question flag, or a change in the search: whether a linked model
  bounds rooms ([row 5b-1924](../../fragment-issues/row-5b-1924.md)), the four duct accessories ([row 5b-2174](../../fragment-issues/row-5b-2174.md)), a template's discipline ([row 5b-2217](../../fragment-issues/row-5b-2217.md)), and a copy of a view
  given by two quoted names (issue [#2162](https://github.com/Ajmalpshaik/Heron-AI/issues/2162)).
- **Two sentences that got a wrong report before get a wrong changing tool now**: *"change these walls to another type"*
  (`WRITE_ELEMENT_PARAMETERS`) and *"put 'Level 3 riser' into the Comments of these pipes"* (`CAP_OPEN_PIPE_ENDS`). No card declares
  them, so Heron shows the tool and does not start it: [row 5b-2394](../../fragment-issues/row-5b-2394.md), issue
  [#2303](https://github.com/Ajmalpshaik/Heron-AI/issues/2303).
- **The other plain sentences still wrong** are in the state cells of rows 5b-1924 and 5b-2049, and in the text of [#2300](https://github.com/Ajmalpshaik/Heron-AI/pull/2300).
- **Two places that still go by a model's name.** A chat on a model never saved can reach a saved project of the same name once its own is
  closed, for a change too: [row 5b-2398](../../fragment-issues/row-5b-2398.md), issue
  [#2309](https://github.com/Ajmalpshaik/Heron-AI/issues/2309). Closing a model behind another one of its name makes the banner forget the
  one in front: [row 5b-2399](../../fragment-issues/row-5b-2399.md), issue [#2310](https://github.com/Ajmalpshaik/Heron-AI/issues/2310).
- **Five saved proving jobs** whose old step has no live tool that takes the same values, and the blanks in others, filled when a
  round runs that job: [row 5b-2350](../../fragment-issues/row-5b-2350.md).

**Order from here:** the merged main is tested again; the add-in is built from it; the owner says yes and closes Revit; install; then
Groups UB, UC and UE with him on Revit 2024 and then 2020 - a sample or a scratch model, never a job. UE35 and the second half of UE40 come before the install.
Group UD is for a test PC, whenever there is one. #2288 and the two held proofs wait for his word and hold up none of this.

**What to do better next time**

- The first repair of a tool that feeds a delete was not enough: the duplicate finder needed three reviews before no wrong
  element could reach one. Ask of every such change *what different thing could still be handed on?*
- A new sentence in the search words can make a delete run at once on the selection. Read every new wording of a tool that
  deletes against what is selected at that moment.
- A picture that hides grids writes to them, and in a shared model a write borrows them from the others.
- A flag that says *Revit waits for you* needs an end as well as a start. Three wrong sentences came from flags nothing cleared.
- A figure said to be the cause is measured before the repair: the memory was in the compilation, not in the references.
