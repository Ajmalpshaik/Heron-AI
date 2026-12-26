# The repair round of 2026-12-26 - what is still open

> **Active.** Working from it: the session that runs the round, and whoever takes the Revit checks after it.
> **Closed when** the new add-in is installed on the owner's PC, and [Group UC](../../needs-checking/group-uc.md) has been run or
> belongs to its issue alone.
> Then this file is deleted: everything lasting is already in the places named below.

**What this is.** One session splits the filed faults over several parts. Each part has its own worktree, its own pull request and
an independent review, and they are merged one after another. The round's pull requests carry the label
`session-20261226`, which says at any time what is in main and what is open:
`gh pr list --label session-20261226 --state all`.

**In main, when this was written on 2026-12-26:** #2232 to #2248, #2260, #2268 to #2270, #2280, #2281 and #2283 to #2285. #2282 is in main
too and does not carry the label.

**Running then, each on its branch `session/<name>-20261226`**

| Part | What | Where |
|---|---|---|
| LEFT | small leftovers, retired jobs archived | [#2287](https://github.com/Ajmalpshaik/Heron-AI/pull/2287) |
| READERS | a list read from another open file of the same name is refused | [#2286](https://github.com/Ajmalpshaik/Heron-AI/pull/2286) |
| ENGINE | how the add-in counts, waits and names what stopped a job | no pull request yet |
| CARDS5 | the rest of [row 5b-2360](../../fragment-issues/row-5b-2360.md) | no pull request yet |
| REMEMBER | the switches always kept, its decision D-254 | [#2288](https://github.com/Ajmalpshaik/Heron-AI/pull/2288), a draft that **waits for the owner** |

**Where everything is kept**

| What | Where |
|---|---|
| What changed, in plain words | [CHANGELOG](../../../CHANGELOG.md), *Repaired on 2026-12-26* |
| What a real Revit must show, and the cards to prove again | [Group UB](../../needs-checking/group-ub.md) first, then [Group UC](../../needs-checking/group-uc.md) and [Group UE](../../needs-checking/group-ue.md) |
| What a test PC must show | [Group UD](../../needs-checking/group-ud.md) - never on the PC somebody works on |
| Rows fixed, partly fixed or left | their own state cells: `grep -l "2026-12-26" docs/fragment-issues/row-5b-*.md` |
| New findings | rows [5b-2359](../../fragment-issues/row-5b-2359.md) to [5b-2388](../../fragment-issues/row-5b-2388.md), each with its issue |

**What ran in Revit:** part of Groups UB and UC, on Revit 2024 in the night of 26 December, with the add-in built from main
`f0afca3de`, on scratch projects that were not workshared. The results are in those two files and prove no tool. **Nothing merged
after it has run in Revit, and no real install or uninstall was run.**

**What waits for the owner**

- The merge of #2288, with the question in its decision: for every user, or only by choice.
- [D-252](../../decisions/D-252.md) and [D-253](../../decisions/D-253.md), both Proposed.
- Two proofs held on branches, not lost: `session/READS-held-20261226` (`SELECT_UNENCLOSED_ROOMS`) and
  `session/REPORTS2-held-20261226` (`REPORT_EXTERNAL_REFERENCES`). Each sends a proven tool that a starter checklist uses back
  to DRAFT until a new run is signed; both the change and the signature are his.
- How many dashboard reads Heron keeps: [row 5b-2348](../../fragment-issues/row-5b-2348.md).
- What the installer does with a build folder Windows will not open: [row 5b-2362](../../fragment-issues/row-5b-2362.md).
- His yes before the new add-in is installed, with Revit closed.

**Order from here:** the open parts are merged, the merged main is tested again, the owner says yes and closes Revit, install, then
Groups UB, UC and UE with him on Revit 2024 and then 2020 - a sample or a scratch model, never a job.

**What to do better next time**

- The first repair of a tool that feeds a delete was not enough: the duplicate finder needed three reviews before no wrong
  element could reach one. Ask of every such change *what different thing could still be handed on?*
- A new sentence in the search words can make a delete run at once on the selection. Read every new wording of a tool that
  deletes against what is selected at that moment.
- A picture that hides grids writes to them, and in a shared model a write borrows them from the others.
