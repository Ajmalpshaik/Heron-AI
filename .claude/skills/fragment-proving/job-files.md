# Job files: the long cases

Beside [SKILL.md](SKILL.md), moved out of it word for word; "the five rules" and "above" mean that page. **Read
this before you write a job file with a `setup:`, and when a job is `REFUSED`, a value never arrives, or a
sentence is judged in a way you did not expect.**

## Why the signatures are read first

**`check-signatures.py` comes first, and the grep alone is not enough.** `accept` writes the proof and
never writes `heron-status` — so a fragment can be SIGNED and still read `DRAFT`, and the grep counts
it as unproved. On 2026-09-13 thirteen were in that state, the oldest six days old, and the owner
found it rather than a tool: *"becose i signed item i have to do again"*. Proving something he has
already signed spends the one input only he can give, twice, and the remaining count never moves.
The tool separates the two cases the grep merges — **UNUSED** (signed, nothing blocking, promote it
now) from **STALE** (the code changed after signing, so re-proving is correct). Row 44.

Picking names off a capability list, a to-do note or a conversation is how one batch came to be **15
of 16 fragments already PROVEN** — the run reported six passes and produced nothing. `batch-prove`
refuses a fragment at PROVEN or PRODUCTION and reports `ALREADY`, so the job file cannot repeat that
mistake; do not build one that leans on the refusal to find out.

**Proving a PROVEN fragment on ANOTHER Revit release is a different job**, with its own flag and its
own record - see [the section on it](other-release.md) below
([D-131](../../../docs/decisions/D-131.md)).

## A backlog: one kind of value at a time

**For a backlog, let [`tools/generate-jobs.py`](../../../tools/generate-jobs.py) write the file, and work it
one kind of value at a time.** It takes which fragments, whether each writes and every input name, spelled
as its contract spells it, from the library and the add-in's operation registry, and leaves the category,
the view and every value blank - so what is left to type is the values. The sweep of 2026-09-13 showed why the values
are the work: every DRAFT card then outstanding was run once on Revit 2024 against one standard selection,
positive half only and stdin closed - three minutes for 161 - and **135 of the 147 still outstanding were
stopped by a VALUE nobody had said** (a type, a template, a folder, a distance), each refusal naming which -
not by a thin model. So look one kind of value up once, then run every card that wants it. That sweep's map
was retired on 2026-11-19; its other lessons are below, in [`tools/batch-prove.py`](../../../tools/batch-prove.py)
and in [D-72](../../../docs/decisions/D-72.md).

## What a dry run asks of Revit

**A dry run is not silent towards Revit, and this line said it was until 2026-11-11** - *"before Revit
is touched"*. Since [row 5b-1403](../../../docs/FRAGMENT-ISSUES.md), when a job is otherwise runnable
the dry run asks **one thing** of each Revit in Heron's address book: whether it is there - a ping, the
one `heron_bridge_client.py list` sends, which the bridge answers itself with no lease taken - and reads
that Revit's release from the address book, so a card whose `revit:` list leaves the connected release
out is `REFUSED` here rather than after a wasted compile. **What it does not do is unchanged:** no
fragment is run, nothing in a model is read or changed, no Revit is claimed and nothing is written. With
no runnable job in the file it asks nothing at all, and its closing line says which of the two happened.

## What the shape of the file is doing

Three things the shape of the file is doing:

- **`defaults:` carries the selection, and a job overrides only what differs.** One arrangement typed
  once. Retyping it per job is how one copy comes to name a different view than the rest.
- **`setup:` is re-run before each phase, in order.** A rolled-back write clears the Revit selection,
  so the arrangement has to be re-made rather than made once. Only the first step resets the chain —
  step two consumes what step one left.
- **A need that can ONLY come from the chain wants `--keep-chain`, and without it the setup's work is
  thrown away.** The fragment under test resets the chain by default, *after* the setup steps filled
  it — so `group-and-count` asking for `values` was told *"no earlier fragment in this session left a
  value of that name"* while `read-element-parameters`, one step earlier in the same run, had just
  produced 25 of them. **Selection-shaped needs do not show this**, because `set-selection` writes
  Revit's own selection and a chain reset cannot touch that; every proof that chains
  `select-in-region → set-selection` works without the flag and hides the problem. With it:
  `values from read-element-parameters (25)`. The flag is deliberately opt-in — see `cmd_validate`
  and defect row 11 — because a kept chain outranks the selection. **A setup made only of steps that
  change the model still resets with the fragment**, before the add-in runs those steps, so a value an
  older fragment in the conversation left cannot outrank what they make; and what such a step makes under
  `created` is bound before a selection left in Revit. The binding note names the fragment that left
  each value ([rows 5b-2025 and 5b-2056](../../../docs/fragment-issues/row-5b-2056.md), not run in Revit).
- **On a write proof, every setup step that only reads comes before every step that CHANGES the
  model - or the job is refused.** A change step runs inside the fragment's own transaction group,
  after the read steps, so a selector typed after it looked at the model before the change existed:
  two text notes made, then `select-by-category-name`, handed on 0 (measured 2026-10-17, Revit 2020,
  [row 5b-520](../../../docs/fragment-issues/section-5b-rows-501-525.md)). Since
  [row 5b-917](../../../docs/fragment-issues/section-5b-rows-901-925.md) `validate --write` refuses
  that order before anything is sent, and `batch-prove --dry-run` says `REFUSED`. A selection of
  what a setup step MAKES cannot be arranged this way at all - the change step has to leave the
  value the fragment takes itself.
- **A setup step that CHANGES the model takes the run's own values, never `setup-set:`.** `validate`
  refuses the job before Revit is asked - *"setup values cannot reach a setup step that CHANGES the
  model"* - because such a step runs inside the fragment's own transaction group and the add-in binds it
  from the run's values; `batch-prove --dry-run` says `REFUSED` for it. Both only since
  [row 5b-917](../../../docs/fragment-issues/section-5b-rows-901-925.md): until then `validate` asked
  Revit for a count first and the dry run said `WOULD RUN`. Measured 2026-10-15 making a filter for `set-view-filter-categories` to edit
  (row 5b-481): what worked was ONE value list both steps read - the names they share (`filterNames`,
  `categories`, `parameterName`) must then mean the same for both - or arranging on something the model
  already holds. A read-only setup chain (`filter-elements-by-category`) takes `setup-set:` as before.
- **A job with no `negative-set:` or `negative-in:` is refused.** Without one, `validate` stops and
  waits for somebody at the keyboard, which in a batch is a hang. It is also the leg D-30 exists for.

## Who holds the model

**A model is held by one conversation at a time** ([D-141](../../../docs/DECISIONS.md)), and every
command line is a conversation of its own - so is the chat you run it from. A command hands back what it
held when it ends, and `batch-prove` at the end of its batch. **A chat that has just used the Heron tools
on the model holds it for three quiet minutes**, and a command line run from that chat is refused
*"Model 'X' is in use by another chat"* - nothing was sent. Call `revit_release` in the chat first, or
press **Free this model** in the Heron button's menu on the ribbon. For a series of
hand-run commands where one consumes what
another left (`--expect-from`), set **`HERON_CONVERSATION_ID`** to one value of your own for all of them:
the carried chain belongs to a conversation, and a series with it set is not handed back at each exit.
**Free it with `python mcp/client/heron_bridge_client.py release` run with the series' own
`HERON_CONVERSATION_ID`**, or **Free this model** in the Heron button's menu. The chat's `revit_release` cannot: it is
another conversation, and a hold is freed only by the conversation that took it
([row 5b-1993](../../../docs/fragment-issues/row-5b-1993.md) - before that fix `release` freed the lease alone).

## A sentence, and how it is judged

**A sentence is judged too, but only one declared `type: string` and `role: result`**: found when it says
something, nothing when it is empty or `(null)`, and read the same way in the negative - so the same words
in both legs are `NEG NOT EMPTY`, never a pass. Until 2026-10-11 a sentence was `POSITIVE UNREADABLE`
however well both legs held - `edit-revision`'s `changed`, [row 5b-411](../../../docs/fragment-issues/section-5b-rows-401-425.md).
**Beside a count or a flag, the count decides** (D-51): a sentence that reads back the state -
`set-material-properties`' `wasColour` (version 2, from the retired `set-material-colour`) - is filled whether or not anything changed, so with `fieldsChanged 0`
the positive is `POSITIVE EMPTY` however full the sentence. Naming the sentence alone in `expect:`
satisfies batch-prove and NOT `accept` - see the `expect:` paragraph below. A sentence the fragment always writes - a report that says *"nothing was
checked"* - is never empty in the negative; give it `role: accounting`, or prove the fragment by
tracking (below). **The runner cannot read what a sentence says**: `<none>` or *"no other revision was
renumbered"* counts as found, so read the value the verdict quotes before signing.

## A counter, or an echo, that gets past the count

Two shapes get past the count, and both were met on real runs:

- **A work counter the patterns miss.** `comparedCount 22` counts what was *looked at*.
- **An echo of the input.** `wanted 1 item(s) [Comments]` is the field the caller asked for, non-zero
  in both legs whatever the fragment does.

When a fragment has one, name the real result in the job file and the runner judges only that:

```yaml
  - fragment: compare-elements
    expect: differing
```

If a fragment's own contract is what is wrong — a work counter declared as a result — fix the contract.
`role: accounting` on the `provides` entry is the fragment saying so about itself, and it is worth more
than a line in a job file because every later run gets it too.

## What `expect:` does not reach

**`expect:` NARROWS ONE THING ONLY - batch-prove's judgement of the POSITIVE.** Measured 2026-10-15 on
`report-view-filters` and `set-view-filter-categories`: the NEGATIVE is still judged on every declared
`role: result`, and **`accept` never reads the job file at all** - it judges the draft on the contract
alone, count before sentence (D-51). So a job can read `PASS` in batch-prove and then be refused at
`accept` with `POSITIVE EMPTY`, or read `NEG NOT EMPTY` on a result `expect:` left out. What settles it:
a result that is always filled is `role: accounting` in the contract; and a project-wide count beside a
per-view sentence (`unusedFilters` beside `filterSettings`) needs a positive where the count is
non-zero and a negative where it is zero - usually two models, with `in:` and `negative-in:`.
