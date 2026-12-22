# The two merge conflicts that are left, and both are about an id

Beside [SKILL.md](SKILL.md) §6a, moved out of it word for word. **Read this when a merge stops on
`docs/NEEDS-CHECKING.md` or a `row-5b-N.md`, or when two branches took one id.**

**One collision point is left on purpose, and one is what the row files are for.** Every pull request
that adds a NEEDS-CHECKING group puts its `## Group XX` heading and its one `**Its own file:**` line
after the last group in [`docs/NEEDS-CHECKING.md`](../../../docs/NEEDS-CHECKING.md). The index cannot be
generated: its early groups are in **dependency order** (A, K, J, R, B...), not letter order, and
other sections sit between them - only a person knows where a group belongs.
[`needs-checking-register.py`](../../../tools/needs-checking-register.py) is a reader by design, and
stays one. **Two branches that add different 5b rows no longer conflict at all**: each added a file
the other has not got. They conflict only when both took the same **number**, and then git stops on
the file by name - `CONFLICT (add/add): Merge conflict in docs/fragment-issues/row-5b-1589.md` -
which is the loud failure the layout was chosen for. **Never resolve that one by keeping both rows in
the one file, or by taking a side**: abort the merge and renumber, below.

**Before choosing a group, a 5b row, a `Q-nn` or a `D-nnn`, run `python tools/next-id.py`** - it prints the id free on main, on every branch, in every open pull request, in every open issue (an id an issue names before its branch is pushed, **NAMED IN AN ISSUE**, row 5b-1928) and in every worktree's working files on this machine, and names an id two of them add (**HELD TWICE**) or one main has taken from under this checkout or an open pull request (**TAKEN ON MAIN**), at any number. Take the `next` it prints, never a round number picked to stay clear: round numbers are how three pull requests came to hold 5b-540 at once. When it says the pull requests were **NOT READ** (no gh, or one not logged in), it has still read every branch - but TAKEN ON MAIN then judges this checkout alone. Run it again just before the pull request merges.

**Resolving the group-index conflict: keep BOTH sides, in order** - two-letter groups in letter order
(`BY` before `BZ`). Never take one side: a dropped group line leaves its `group-xx.md` on disk with
nothing pointing at it, and the group silently leaves the register. `check-docs` §10 fails on exactly
that - a `docs/needs-checking/group-*.md` its index never names. (A branch cut before 2026-11-12 can
still conflict at the end of `section-5b-rows-401-425.md` with rows numbered before 5b-1585: keep both,
in row-number order, as before - then no new row goes there.)
**If both sides took the same id - a group, a 5b row, a `Q-nn` or a `D-nnn`** - the side merging
second takes the next free one, and renames it with [`tools/renumber.py`](../../../tools/renumber.py)
**before it merges main**, so the merge has nothing to collide on. If the merge has already stopped,
`git merge --abort` first - the tool refuses while one is half done:

```bash
python tools/renumber.py --next                                   # the free id (next-id.py's answer)
python tools/renumber.py --from D-116 --to D-131 --dry-run        # every change it would make
python tools/renumber.py --from D-116 --to D-131                  # make them; Q-64, "Group EJ", 5b-489 the same
```

It renames only what this branch added since its merge-base with `origin/main` - headings, index rows,
anchors, items (`EJ1`), the row's number cell, every reference, and the files named for the id
(`decisions/D-116.md`, `group-ej.md`, and a 5b row's own `row-5b-489.md`, whose heading and first cell
move with its name) - and **never main's own use of the same id**. A renamed
decision's **Numbering:** line is history, so its words stay and the tool adds *"Renumbered from D-116
to D-131 on <date> with `tools/renumber.py`, because `main` had given D-116 to another decision
first"* (or names the branch that holds it); one with no Numbering line gets one under its Status line.
Do not rewrite that line by hand to say the new number was "found free". It stages nothing, and refuses
while a merge is half done. Exit **1** means it left something for you, named: a line of main's this
branch edited, a bare group letter, which can be a word, a decision with no Status line to write
its Numbering line under, or - where this branch COMMITTED the number before main gave it to another
decision - main's decision under the old number, with the title it must quote (row 5b-1923). Not `git grep`: a grep
cannot tell this branch's D-116 from main's. The gates still catch a clash left in:
`check-docs` a number defined twice, `check-decision-titles` a number reused with another title,
`tests/test_open_defects.py` a 5b number used twice - in one rows file, or in a rows file and a row's
own file - and two `group-xx.md` or two `row-5b-N.md` files collide as an add/add conflict.
