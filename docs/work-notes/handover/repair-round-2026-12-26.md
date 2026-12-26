# The repair round of 2026-12-26 - what is still open

> **Active.** Working from it: the session that runs the round, and whoever takes the Revit checks after it.
> **Closed when** the new add-in is installed on the owner's PC, and [Group UC](../../needs-checking/group-uc.md) has been run or
> belongs to its issue alone.
> Then this file is deleted: everything lasting is already in the places named below.

**What this is.** One session splits the filed faults over several parts. Each part has its own worktree, its own pull request and
an independent review, and they are merged one after another. The round's pull requests carry the label
`session-20261226`, which says at any time what is in main and what is open:
`gh pr list --label session-20261226 --state all`.

**In main, when this was written on 2026-12-27:** #2232 to #2248, #2260, #2268 to #2270, #2280, #2281, #2283 to #2287 and #2292 to #2296,
and the pull request that carries this note. #2282 is in main too and does not carry the label.

**Not in main then**

| Part | What | Why it waits |
|---|---|---|
| WORDS2 | the words that find a tool, and the tool catalogue | still running on `session/WORDS2-20261226`, no pull request yet |
| REMEMBER | the switches always kept, its decision D-254 | [#2288](https://github.com/Ajmalpshaik/Heron-AI/pull/2288), a draft: **the owner decides** |
| Two proofs | see *What waits for the owner* | each takes a proven tool back to DRAFT until a new run is signed |

**Where everything is kept**

| What | Where |
|---|---|
| What changed, in plain words | [CHANGELOG](../../../CHANGELOG.md), *Repaired on 2026-12-26* |
| What a real Revit must show, and the cards to prove again | [Group UB](../../needs-checking/group-ub.md) first, then [Group UC](../../needs-checking/group-uc.md) and [Group UE](../../needs-checking/group-ue.md) |
| What a test PC must show | [Group UD](../../needs-checking/group-ud.md) - never on the PC somebody works on |
| Rows fixed, partly fixed or left | their own state cells: `grep -l "2026-12-26" docs/fragment-issues/row-5b-*.md` |
| New findings | rows [5b-2359](../../fragment-issues/row-5b-2359.md) to [5b-2393](../../fragment-issues/row-5b-2393.md), each with its issue |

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
- How many dashboard reads Heron keeps: [row 5b-2348](../../fragment-issues/row-5b-2348.md).
- What the installer does with a build folder Windows will not open: [row 5b-2362](../../fragment-issues/row-5b-2362.md).
- His yes before the new add-in is installed, with Revit closed.

**Proofs owed, each run in Revit and signed by the owner**

- **Every one of the add-in's own reads.** Their signed proofs are all stale: `python tools/prove-agent.py check` names them.
- **Every tool that went from PROVEN to DRAFT in the round.** The list, with versions and the command that makes it, is *Cards to
  prove again* in [Group UC](../../needs-checking/group-uc.md); it is kept there alone. They still run meanwhile.

**Left to repair, nothing waiting for the owner**

- A list is read from the model in front, not from the chat's own: [row 5b-2389](../../fragment-issues/row-5b-2389.md).
- The installer can show only the end of a long refusal: [row 5b-2393](../../fragment-issues/row-5b-2393.md).
- Saved proving jobs that name a retired step or an old name: [row 5b-2350](../../fragment-issues/row-5b-2350.md).
- A fifth fabrication tool the compile check cannot read: [row 5b-2352](../../fragment-issues/row-5b-2352.md).

**Order from here:** WORDS2 is merged, the merged main is tested again, the owner says yes and closes Revit, install, then
Groups UB, UC and UE with him on Revit 2024 and then 2020 - a sample or a scratch model, never a job.

**What to do better next time**

- The first repair of a tool that feeds a delete was not enough: the duplicate finder needed three reviews before no wrong
  element could reach one. Ask of every such change *what different thing could still be handed on?*
- A new sentence in the search words can make a delete run at once on the selection. Read every new wording of a tool that
  deletes against what is selected at that moment.
- A picture that hides grids writes to them, and in a shared model a write borrows them from the others.
- A flag that says *Revit waits for you* needs an end as well as a start. Three wrong sentences came from flags nothing cleared.
- A figure said to be the cause is measured before the repair: the memory was in the compilation, not in the references.
