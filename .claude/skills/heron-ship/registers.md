# A new 5b row, and why it is a file of its own

Beside [SKILL.md](SKILL.md) §6a, moved out of it word for word. **Read this before you add a register row, or
when a gate finds a row left in a rows file.**

## The commands that give the counts

```bash
grep -h '^heron-status:' brain/fragments/*/fragment.yaml | sort | uniq -c        # PROVEN / DRAFT / total
grep -l '^heron-status: PROVEN' brain/fragments/*/fragment.yaml \
  | xargs grep -l '^ *risk: *MODIFY' | wc -l                                    # MODIFY that are PROVEN
python tests/test_stack_guard.py                                                # how many carry the guard
```

## Why no count is typed in prose

**Why, measured on 2026-10-04:** 15 of the last 30 first-parent merges on `main` changed the same
count sentences in `README.md`, `CONTRIBUTING.md`, `brain/README.md`, `docs/README.md`, docs/32 and
docs/33, so every fragment pull request conflicted with the next one - one conflicted twice in a day,
two others four times each. A typed count is a merge conflict with every other proving session.
`check-docs` §7 and `tests/test_library_total.py` still check any count that IS typed, so a number
that comes back is still held to the truth; a dated measurement (*"measured 2026-10-02: 163"*) stays
legal, because it is a record and nobody needs to update it.

## The three steps, and what the row's file holds

**The third step is the owner's rule since 2026-11-20 ([D-187](../../../docs/DECISIONS.md)):** every new row -
and every new NEEDS-CHECKING check or group, and every new open question - is a GitHub issue **in the same
change**, and its line names the issue from the day it is written. The
[`heron-issue-recorder`](../../agents/heron-issue-recorder.md) agent takes all three steps, including whether
an open issue of the same subject and kind should take the row (`--into`). **Where GitHub cannot be reached,
`open-issue.py` exits 3 and writes nothing** - that is NOT RUN, never a pass: the row stays `OPEN`, the pull
request lists it under **Issues to open**, and the session that opens it runs
`python tools/open-issue.py <id> --record N`. A pull request that adds a row carries its issue's number or that
list - never neither. No line is added to the tables of
[`docs/fragment-issues/ISSUES.md`](../../../docs/fragment-issues/ISSUES.md): the row's own state is its link,
for the same reason as the paragraph below.

**That is all of the row. No other file is touched, and no index line is added** - the folder is the list, and
[`tools/register-text.py`](../../../tools/register-text.py) reads every `row-5b-N.md` back into the
register, in number order, for `open-defects.py` and every other reader. The file holds a heading that
names the row (`row 5b-1585` - the reader refuses a heading that names another), the note under it, the table's two header lines and the row's ONE line -
three cells, a literal pipe written as `\|`, exactly as a row in a rows file is written - and nothing
under it: the reader refuses a row's file with words below its table. A link to it
says *row 5b-1585* in its words and names the file - `row-5b-1585.md` from another row, the whole path
from anywhere else - and `check-docs` §12 fails on a link that reaches a file not holding its row.

**Never append a row to `docs/fragment-issues/section-5b-rows-401-425.md` again.** Until 2026-11-12
every new row went on the end of that one file, so a file named for rows 401 to 425 held every row
written after them, and **every
pair of branches that each added a row conflicted in it** - measured 2026-11-11: changed on both sides
in 17 of the 48 merges of the sixty days before, and on almost every merge of parallel work in one
session, each resolved by hand as "keep both, in number order"
([row 5b-1585](../../../docs/fragment-issues/row-5b-1585.md)). A row already in a rows file is
still **edited** there - its state changed, the row closed - and that is the only reason to open one.
`check-docs` §10 fails on a row from 5b-1585 on left in a rows file - a branch cut before the change
will have one - and one command moves it, with every link that names it, re-banding nothing:

```bash
python tools/split-register.py fragment-issues --new-rows            # what would move - writes nothing
python tools/split-register.py fragment-issues --new-rows --write    # move it
```

**Run it on the branch that appended the row, before that branch merges** - it then takes out only
lines no other branch has. Run on rows other open branches are still appending beside, it edits the
end of the file they all edit, which is the conflict again. **A branch cut before 2026-11-12 does
not know any of this**: its own `next-id.py` cannot see a row's file, so it can be given a number a
row's file already has. That is loud when it merges - `tests/test_open_defects.py` and `check-docs`
(HELD TWICE) name the number, or git stops on the file - and `renumber.py`, below, repairs it. It
happened to row 5b-1585 itself, written as 5b-1564, on the day it was written.

A row of **section 5** (found by proving, numbered on its own) still goes at the end of that section's
last rows file; it has no cut-over line on the page, and it is not where the merges stopped.
