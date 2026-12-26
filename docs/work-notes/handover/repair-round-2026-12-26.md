# The repair round of 2026-12-26 - what is still open

> **Active.** Working from it: the session that runs the round, and whoever takes the open part after it.
> **Closed when** pull requests [#2247](https://github.com/Ajmalpshaik/Heron-AI/pull/2247) and
> [#2248](https://github.com/Ajmalpshaik/Heron-AI/pull/2248) are merged and their lines are in the changelog and in Group UC, the new
> add-in is installed on the owner's PC, and [Group UC](../../needs-checking/group-uc.md) has been run or belongs to its issue alone.
> Then this file is deleted: everything lasting is already in the places named below.

**What happened.** One session split the filed faults over several parts, each in its own worktree with its own pull
request and an independent review, and merged them one after another. No Revit was run. The round's pull requests carry the label
`session-20261226`: `gh pr list --label session-20261226 --state all`.

**Where everything is kept**

| What | Where |
|---|---|
| What changed, in plain words | [CHANGELOG](../../../CHANGELOG.md), *Repaired on 2026-12-26* |
| What a real Revit must show, and the cards to prove again | [Group UC](../../needs-checking/group-uc.md), after [Group UB](../../needs-checking/group-ub.md) |
| Rows fixed, partly fixed or left | their own state cells: `grep -l "2026-12-26" docs/fragment-issues/row-5b-*.md` |
| New findings | rows [5b-2359](../../fragment-issues/row-5b-2359.md) to [5b-2369](../../fragment-issues/row-5b-2369.md), each with its issue |
| Two decisions, both Proposed | [D-252](../../decisions/D-252.md) and [D-253](../../decisions/D-253.md) |

**Order from here:** merge the two open parts, test the merged main again, the owner closes Revit, **ask him before the
install**, install, then Group UB and Group UC with him on Revit 2024 and then 2020 - a sample or a scratch model, never a job.

**Held on branches, not lost:** `session/REPORTS2-held-20261226` (`REPORT_EXTERNAL_REFERENCES`) and `session/READS-held-20261226`
(`SELECT_UNENCLOSED_ROOMS`). Each would send a proven tool that a starter checklist uses back to DRAFT, which is the owner's to say.

**What to do better next time**

- The first repair of a tool that feeds a delete was not enough: the duplicate finder needed three reviews before no wrong
  element could reach one. Ask of every such change *what different thing could still be handed on?*
- A new sentence in the search words can make a delete run at once on the selection. Read every new wording of a tool that
  deletes against what is selected at that moment.
- A picture that hides grids writes to them, and in a shared model a write borrows them from the others.
