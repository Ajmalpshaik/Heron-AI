# The repair round of 2026-12-26 - what is still open

> **Active.** Working from it: the session that runs the round, and whoever takes the Revit checks after it.
> **Closed when** the add-in built from the newest main is installed on the owner's PC, and Groups
> [UB](../../needs-checking/group-ub.md), [UC](../../needs-checking/group-uc.md) and [UE](../../needs-checking/group-ue.md) have been run or belong to
> their issues alone.
> Then this file is deleted: everything lasting is already in the places named below.

**What this is.** One session splits the filed faults over several parts. Each part has its own worktree, its own pull request and
an independent review, and they are merged one after another. The round's pull requests carry the label
`session-20261226`, which says at any time what is in main and what is open:
`gh pr list --label session-20261226 --state all`.

**In main, when this was written on 2026-12-27:** #2232 to #2248, #2260, #2268 to #2270, #2280, #2281, #2283 to #2287, #2292 to #2296, #2298
to #2302, #2304, #2307, #2311, #2312, #2315 to #2319, and the pull request that carries this note. #2282 is in main too and does not carry the label.

**The last seven parts**

| Part | Pull request | What it did |
|---|---|---|
| WORDS2 | [#2300](https://github.com/Ajmalpshaik/Heron-AI/pull/2300) | the words of 23 tool cards, so that plain sentences find the right tool; its rows say what is still wrong |
| SMALL | [#2302](https://github.com/Ajmalpshaik/Heron-AI/pull/2302) | the installer's refusals shown whole, a fourth fabrication tool the compile check reads, 60 saved proving jobs, Replace Material |
| REFUSE | [#2299](https://github.com/Ajmalpshaik/Heron-AI/pull/2299) | a tool's own no told as a refusal only where that is certain; the other stops stay faults on purpose |
| PIN | [#2301](https://github.com/Ajmalpshaik/Heron-AI/pull/2301) | a list is read from the model the chat works on, not from the one in front |
| PIN2 | [#2307](https://github.com/Ajmalpshaik/Heron-AI/pull/2307) | isolate, hide, reset and the preview of a move refuse before they act when the chat's model is not in front; the test sweep refuses a word it does not know |
| PIN3 | [#2311](https://github.com/Ajmalpshaik/Heron-AI/pull/2311) | Select and Zoom in the Activity pane go by the file a change was made in |
| PIN4 | [#2312](https://github.com/Ajmalpshaik/Heron-AI/pull/2312) | a chat on a model never saved is not taken to a saved one of the same name; closing a model behind another of its name |

**REMEMBER**, [#2288](https://github.com/Ajmalpshaik/Heron-AI/pull/2288): Heron always keeps the switches as they are left, for every user.
The owner answered on 2026-12-27, and [D-254](../../decisions/D-254.md) is accepted. Its checks are UC14 to UC20 and UC22 in
[Group UC](../../needs-checking/group-uc.md), TS1 and PR1.

**Later on 2026-12-27**

| Part | Pull request | What it did |
|---|---|---|
| REC5 | [#2315](https://github.com/Ajmalpshaik/Heron-AI/pull/2315) | the results of the Revit checks of 27 December |
| TIDY | [#2316](https://github.com/Ajmalpshaik/Heron-AI/pull/2316) | check lists and saved jobs say what each card reads today |
| PANE | [#2317](https://github.com/Ajmalpshaik/Heron-AI/pull/2317) | the report of family size tables stops in time; Select and Zoom take only what can be picked |
| SEARCH | [#2318](https://github.com/Ajmalpshaik/Heron-AI/pull/2318) | a name typed between quotes no longer chooses the tool |
| OUTCOME | [#2319](https://github.com/Ajmalpshaik/Heron-AI/pull/2319) | a refusal that hands back the old value reads REFUSED, not KEPT |

**The add-in.** 0.5.0, built from main `9c8ab8b09`, was installed on the owner's PC on 2026-12-27, on Revit 2020, 2024, 2026 and 2027.
PANE changed the add-in after that, so **main has a newer one that is not installed.**

**Not in main then**

| Part | What | Why it waits |
|---|---|---|
| Two proofs | see *What waits for the owner* | each takes a proven tool back to DRAFT until a new run is signed |

**Where everything is kept**

| What | Where |
|---|---|
| What changed, in plain words | [CHANGELOG](../../../CHANGELOG.md), *Repaired on 2026-12-26* |
| What a real Revit must show, and the cards to prove again | [Group UB](../../needs-checking/group-ub.md) first, then [Group UC](../../needs-checking/group-uc.md) and [Group UE](../../needs-checking/group-ue.md) |
| What a test PC must show | [Group UD](../../needs-checking/group-ud.md) - never on the PC somebody works on |
| Rows fixed, partly fixed or left | their own state cells: `grep -lE "2026-12-2[67]" docs/fragment-issues/row-5b-*.md` |
| New findings | rows [5b-2359](../../fragment-issues/row-5b-2359.md) to [5b-2408](../../fragment-issues/row-5b-2408.md), each with its issue |

**What ran in Revit:** the first round, on Revit 2024 alone. Part of Groups UB and UC in the night of 26 December, with the add-in from
main `f0afca3de`; then part of Groups UB, UC and UE on 27 December, with the one from `9c8ab8b09`. All on scratch projects that were
not workshared. The results are in those three files and prove no tool. **Not run in Revit:** #2317 and #2319. **No real install or uninstall was run
as a check of Group UD.** Left: the rest of the three groups, Revit 2020, 2026 and 2027, a workshared model, and the proofs to sign.

**What waits for the owner**

- Whether uninstalling Heron should delete the saved switches. Today it does not: [D-254](../../decisions/D-254.md), *Not decided here*.
- [D-252](../../decisions/D-252.md) and [D-253](../../decisions/D-253.md), both Proposed, and [D-255](../../decisions/D-255.md), Proposed: when a refusal
  that hands back the old value reads REFUSED.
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
- His yes before the add-in with #2317 is installed, with Revit closed.
- Whether a question that only the question flag brings to a reading tool counts as repaired: [Q-119](../../open-questions/tier-3.md),
  issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930). It asks it for one
  other sentence; option (a), yes, is proposed, and for rows 5b-1924, 5b-2174 and the question of 5b-2217 too.

**Proofs owed, each run in Revit and signed by the owner**

- **Every one of the add-in's own reads.** Their signed proofs are all stale: `python tools/prove-agent.py check` names them.
- **Every tool that went from PROVEN to DRAFT in the round.** The list, with versions and the command that makes it, is *Cards to
  prove again* in [Group UC](../../needs-checking/group-uc.md); it is kept there alone. They still run meanwhile.

**Being repaired now**

- Nothing. OUTCOME was the last part.

**Left to repair, nothing waiting for the owner**

- **Sentences that no wording of a card can win.** They need the question flag, or a change in the search: whether a linked model
  bounds rooms ([row 5b-1924](../../fragment-issues/row-5b-1924.md)), the four duct accessories ([row 5b-2174](../../fragment-issues/row-5b-2174.md)) and a template's discipline ([row 5b-2217](../../fragment-issues/row-5b-2217.md)).
- **Four sentences with a name in quotes** that got a wrong report before #2318 get a wrong changing tool now: [row 5b-2402](../../fragment-issues/row-5b-2402.md).
- **Three smaller findings of 27 December:** commands in the check lists that name a retired card ([row 5b-2403](../../fragment-issues/row-5b-2403.md)), a false alarm of
  heron-guard ([row 5b-2404](../../fragment-issues/row-5b-2404.md)), and the time limit of the model geometry report ([row 5b-2405](../../fragment-issues/row-5b-2405.md)).
- **The outcome line, two cases left:** a change by a tool whose only result is a yes/no can read NOTHING CHANGED
  ([row 5b-2407](../../fragment-issues/row-5b-2407.md), it needs a decision), and a refused size table import does not read REFUSED ([row 5b-2408](../../fragment-issues/row-5b-2408.md)).
- **The other plain sentences still wrong** are in the state cells of rows 5b-1924 and 5b-2049, and in the texts of [#2300](https://github.com/Ajmalpshaik/Heron-AI/pull/2300)
  and [#2318](https://github.com/Ajmalpshaik/Heron-AI/pull/2318).
- **Five saved proving jobs** whose old step has no live tool that takes the same values, and the blanks in others, filled when a
  round runs that job: [row 5b-2350](../../fragment-issues/row-5b-2350.md).

**Order from here:** the rest of Groups UB, UC and UE with the owner on Revit 2024, then 2020, 2026 and 2027 - a sample or a scratch
model, never a job. UE46 to UE49 need the add-in built from a main with #2317: he says yes, closes Revit, and it is installed. What is left of UE35,
and the second half of UE40, need an older add-in put back first, or a test PC that has one, so they wait.
Group UD is for a test PC, whenever there is one. The two held proofs wait for his word and hold up none of this.

**What to do better next time**

- The first repair of a tool that feeds a delete was not enough: the duplicate finder needed three reviews before no wrong
  element could reach one. Ask of every such change *what different thing could still be handed on?*
- A new sentence in the search words can make a delete run at once on the selection. Read every new wording of a tool that
  deletes against what is selected at that moment.
- A picture that hides grids writes to them, and in a shared model a write borrows them from the others.
- A flag that says *Revit waits for you* needs an end as well as a start. Three wrong sentences came from flags nothing cleared.
- A figure said to be the cause is measured before the repair: the memory was in the compilation, not in the references.
