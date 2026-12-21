---
name: fragment-proving
description: Use when proving fragments against a real Revit model - one at a time or a batch at once, overnight with nobody at the keyboard, or proving a fragment already PROVEN again on another Revit release, or adding its second route. Covers which fragments may be attempted at all, how to arrange a case so the answer means something, the five mistakes that account for nearly every failed proof (a selection too big, a positive case the model cannot fill, a category not visible in the view chosen, a value in the wrong units or shape, an answer given on a stale selection), how to write a job file for tools/batch-prove.py, how to read each verdict it reports, and what it deliberately cannot judge. Trigger on "prove this fragment", "prove a batch", "run fragments against the model", "why did the negative case fail", "arrange a proof", "batch-prove", "prove overnight", "while I sleep", or any work that ends in a proof draft.
---

# Proving fragments

A fragment is proved when it has been run against a real model and both halves held: it found
something when the model had it, and it found **nothing** when the model did not
([D-30](../../../docs/DECISIONS.md)). Compiling proves nothing. Running once proves nothing either — a
fragment that succeeds while doing nothing passes ten runs and a thousand.

**Since [D-249](../../../docs/decisions/D-249.md) a status is a label and gates nothing** ([D-246](../../../docs/decisions/D-246.md) made
PROVEN a label first). An unproven fragment of any risk is already used on a job, kept as any change is
after a dry run on the modeller's model; a proof is what makes it say PROVEN to the next reader. Nothing a
modeller does waits on this skill.

Two halves, and they belong to different people:

| | |
|---|---|
| **Arranging the case** | Which fragments, which selection, which values, and what makes the answer empty. **This document.** Nearly every failed proof is here |
| **Running and judging** | [`tools/batch-prove.py`](../../../tools/batch-prove.py). Mechanical, no judgement about the model |

Neither may sign. Accepting a draft is a person typing their own name
([`brain/proof-drafts/README.md`](../../../brain/proof-drafts/README.md)).

## Before anything else: only attempt what is unproven

```bash
python tools/check-signatures.py
grep -h '^heron-status:' brain/fragments/*/fragment.yaml | sort | uniq -c
python brain/heron_validate.py plan
```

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
own record - see [the section on it](#a-proven-fragment-on-another-release-and-a-second-route) below
([D-131](../../../docs/decisions/D-131.md)).

### A PUBLISH or ADMIN fragment is proved only through its switch

**Since [D-106](../../../docs/DECISIONS.md) (2026-09-28)** a fragment declared `PUBLISH` or `ADMIN`
travels only as its own operation - `run_fragment_publish` or `run_fragment_admin` - and Revit lets it
through only while the owner's **Publish** or **Admin** switch is on in Heron's Settings window
([D-150](../../../docs/decisions/D-150.md)), with **Changes**.

- `batch-prove` and `prove` never send one. `validate` refuses one unless it is given
  **`--allow-publish --write` together** - `--allow-publish` alone is refused, because the read path
  would have run an export past the Publish switch.
- **The switch is the owner's to turn on, in Settings.** Ask him. Since
  [D-166](../../../docs/decisions/D-166.md) the switches are held in Revit's memory, off at every Revit
  start, so a line in `heron.config` does nothing - and the `heron-guard` hook refuses writing one.
- A proof rolls the model back; **it does not unwrite a file.** An export proof leaves what it wrote -
  point it at a scratch folder.
- A setup step declared `PUBLISH` or `ADMIN` is refused whatever the flags: arranging a proof never
  needs one.
- **Every `export-*` is `PUBLISH`** since [D-107](../../../docs/DECISIONS.md): `export-model-to-ifc` and
  `export-views-to-dwg` declared `MODIFY` until 2026-09-28. A job file that proved one of them as
  `MODIFY` is refused now - `batch-prove` passes `--write` and never `--allow-publish`.

### A MODIFY fragment never runs as a read

**Since 2026-10-17** `fragment` and `validate` without `--write`, and every `prove`, refuse a fragment
or setup step declared `MODIFY` or above before Revit is asked. A read run of `place-nested-family`
(`place-family-instances` in a family since 2026-11-01, when it was merged there) reported Revit's refusal and still left a real instance in the family, twice
([row 5b-350](../../../docs/fragment-issues/section-5b-rows-326-350.md)). To see a MODIFY fragment's
refusals, run it with `--write` and no `--apply`: the same refusals, and a rollback behind them. A
NEEDS-CHECKING row that says "without `--write`" for a MODIFY fragment was written before this.

**A read that changes the model comes back `read_changed_model`**, naming how many elements appeared.
It is never evidence for anything: look at the model, remove what appeared, and record it on the row.

## The five rules

Each was learned by breaking it. The full account of every one, with what was passed and what came
back, is in [docs/FRAGMENT-ISSUES.md](../../../docs/FRAGMENT-ISSUES.md).

### 1. Prove on a small selection

A heavy write on a big selection is not a stronger test, it is a slower one — and **a timeout says
nothing at all about the fragment.** `set-mep-size` timed out on 307 ducts and sized all 22
immediately when retried on a smaller view.

Find the small one before starting, and put it in the job file's `defaults:`. In the sample HVAC
model, `filter-elements-by-category --set "inViewOnly=FloorPlan: M1"` gives 22 ducts where
`FloorPlan: L3` gives 307 (measured with `select-by-category-name`, merged into it on 2026-11-01). Every model has such a pair; look for it rather than assuming this one.

### 2. Ask for what the model has

D-30 is written about the negative case, so the **positive** quietly goes unarranged — and then the
positive is the empty half. That happened five times in one day: open duct ends asked for in a model
with none, a minimum slope nothing falls below, a coverage radius that leaves no gaps, a family
pattern nothing matches.

Before writing a value, know what the model would answer. A defect-finder needs the defect to exist:
on a clean model, build it on purpose or set the fragment aside as needing content this model lacks.

### 3. Check the category is visible where you select

The setup chain selects **in a view**. Sheets do not appear in a floor plan; levels do not appear in
their own plan. Twice the setup found nothing and the run read as a missing selection rather than as a
category that was never going to be there.

This applies to the negative case as much as the positive — the negative is a *different selection*,
not a cleared one (see rule 5's note below), and it has to be a selection that actually exists.

### 4. Match the input to the model's own units and shapes

`set-mep-size` was handed a width and a height for ducts that are **round**. An imperial model's ducts
come in diameters like 102, 152 and 203 mm, and a width on a round duct does nothing at all — which
reads as a fragment that ignored its input.

Ask what shape the thing is, and what units the model works in, before typing a number.

### 5. Read the binding note on the answer

Every reply says where its inputs came from — `elements from the selection (10)`. `find-overlapping-lines`
once answered on a **stale selection of ten equipment items** and looked perfectly healthy; only that
note gave it away.

If the count on the binding note is not the count you arranged, the answer is about something else.
Read it before reading the result.

### A card that reads a Revit link is proved in a FRESH Revit

**A rolled-back `link-files` run - as the fragment, or in any job's `setup:` - can leave the linked file
open in Revit as a link document**, and a link made after that read as not loaded to every link reader
([row 5b-1121](../../../docs/fragment-issues/section-5b-rows-1101-1125.md): thirteen left open after
eight rolled-back jobs; [row 5b-2066](../../../docs/fragment-issues/row-5b-2066.md): three after three).
The card cannot close them: RevitAPI.xml says `Document.Close` throws on a linked file. So, until
NEEDS-CHECKING [Group SM](../../../docs/needs-checking/group-sm.md) SM2 says whether Revit or the card
leaves them:

- Prove a card that READS a link (`check-link-coordinates`, `zoom-to-linked-elements`, `find-clashes`
  against a link, `sync-spaces-with-linked-rooms` and the like) in a fresh Revit session, with the link
  kept once - never after rolled-back link runs in the same session.
- Put link jobs LAST in a night's job file, and leave link readers for the next fresh session - at
  night Revit is not closed (*A night run*, below), so nothing after a link job is fresh.
- A `link-files` line that says *"ALREADY OPEN in this Revit as N document(s)"* means the session is not
  fresh: its answer is not evidence about a fresh link.

## Writing a job file

Start from [`tools/jobs/example.yaml`](../../../tools/jobs/example.yaml).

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

```bash
python tools/batch-prove.py my-jobs.yaml --dry-run    # check it, run nothing
python tools/batch-prove.py my-jobs.yaml              # run it
```

`--dry-run` reads the file against the fragment library and answers, before any fragment is sent, whether
every fragment exists, whether any is already proved, whether the setup chain is real, whether
`expect:` names something the fragment provides, and whether a negative case is arranged at all. It
prints the exact command each job would send. **Always dry-run first** — a batch of fourteen should
not discover on the eleventh that a name was mistyped on the first.

**A dry run is not silent towards Revit, and this line said it was until 2026-11-11** - *"before Revit
is touched"*. Since [row 5b-1403](../../../docs/FRAGMENT-ISSUES.md), when a job is otherwise runnable
the dry run asks **one thing** of each Revit in Heron's address book: whether it is there - a ping, the
one `heron_bridge_client.py list` sends, which the bridge answers itself with no lease taken - and reads
that Revit's release from the address book, so a card whose `revit:` list leaves the connected release
out is `REFUSED` here rather than after a wasted compile. **What it does not do is unchanged:** no
fragment is run, nothing in a model is read or changed, no Revit is claimed and nothing is written. With
no runnable job in the file it asks nothing at all, and its closing line says which of the two happened.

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

**Set `HERON_CLIENT_ID`** for anything driven from a command line. The lease identifies a *chat*, and
a command that exits leaves one held for five minutes, so the second call is refused. `batch-prove`
pins one id across the whole batch by itself; a hand-run `validate` or `prove` needs it set.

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

## A night run, with nobody at the keyboard

**The owner is asleep and can press nothing in Revit, so anything that waits for a press stops the
night until morning.** His rules for a night (Ajmal PS, 2026-11-14, repeated 2026-11-16) are below,
each with what it prevents. **Run to the last job.** What cannot be done without his hands goes on the
morning list - it never becomes a wait.

| | Rule | What it prevents |
|---|---|---|
| 1 | **Prove on the rolled-back path only** - `batch-prove --unattended` below, or `validate` without `--apply`. Never keep a change through the chat to prove something | The Delete box ([D-142](../../../docs/DECISIONS.md)) is raised only for a run that would KEEP - `apply`, whatever the card's status ([D-249](../../../docs/decisions/D-249.md)), or a `try-once` run - and it is raised **by measurement**: whatever Revit deleted counts, a wall's doors and a duct's fittings deleted along with what was asked included. A rolled-back proof is never asked, so even a `delete-*` card can be proved at night |
| 2 | **Delete nothing to tidy up, and never close a changed model unsaved.** A scratch family or project is the session's to save and to close, unasked (his word, 2026-11-16): save it with `save-document`, with `closeWindow` to close it too. Where that tool cannot, leave it open for the morning | Closing a changed document makes Revit ask *Save changes?*, which waits like any box. `save-document` is PUBLISH (his Publish switch), saves only a document that already has a file and is not the one Heron is working in, and closes only a window that is not in front ([its card](../../../brain/fragments/save-document/fragment.yaml)). A kept delete raises the box; unanswered, it closes after `revit.askTimeoutSeconds` (300 s unless `heron.config` says otherwise) as *no* - minutes lost, nothing done. Heron's add-in log, 2026-11-16 in `ny-scratch`: three Delete boxes answered `late`, `closed`, `timed_out`. Side effects count: `set-element-level` raised one that day for 2 elements |
| 3 | **Make what the proof needs, inside the rolled-back run.** No duct in the model: put a create card in the row's `setup:`, then prove the duct card on what it made. Never ask him to draw it. Only where `setup:` cannot carry it, make it once through the chat on the scratch model, somewhere nothing else stands | A positive case the model cannot fill (§2 above, *Ask for what the model has*). A set-up step that changes the model runs inside the fragment's own transaction group, so it is rolled back with it and never asked; it takes the run's own values, none of its own, and a read step typed after it is refused ([row 5b-917](../../../docs/fragment-issues/section-5b-rows-901-925.md)). **A kept create can raise the Delete box too:** on 2026-11-15 `create-wall` did for 7 elements and `place-hosted-family` for 18 - if it does, rule 7 |
| 4 | **Select with Heron's own selection cards**, never by asking for a pick | A pick needs his hands; a card selects the same set on every run |
| 5 | **A DRAFT helper is proved the same night.** Give it a job row of its own, then name it in the other row's `setup:` - two drafts for him to sign in the morning | `batch-prove` refuses a set-up step only by its risk (above MODIFY); a DRAFT set-up step has not yet been seen through it in a real Revit. Keeping a DRAFT's change through the chat keeps it in the model as any change is ([D-249](../../../docs/decisions/D-249.md)) - never a night's proof (rule 1); that is morning work |
| 6 | **On a scratch model, do not ask him in chat** - it is a model to throw away. A real job model (`4355-*`, or any he names) is never a night's model | His words, 2026-11-16: whatever the test needs on a scratch model, do it |
| 7 | **A box comes up anyway:** write `NOT RUN - needs his hands`, with the job and the box's title, on the morning list and go to the next job. Never wait on it, retry it or press it, and never widen the closer's list below | One box holding the rest of the night |
| 8 | **One small model open at a time, and SAVED** - a scratch model under `%TEMP%\heron-work`. Never a large model, never many; close each when its work is done | His PC has 16 GB. A model saved recently keeps Revit's *Project Not Saved Recently* box away, and that box blocks every call ([2026-11-14 night](../../../docs/handover-archive/2026-11-14-a-night-on-revit-2024-alone-scratch-models-heron-made-and-seven-defects.md)) |
| 9 | **One door all night** - the chat or the command line, never both, with `HERON_CLIENT_ID` set on every command | Each door takes Revit's five-minute lease - on the 2026-11-14 night even a call Heron refused took it - and the other door is locked out until it lapses ([row 5b-1662](../../../docs/fragment-issues/row-5b-1662.md)) |

**Before he sleeps, ask him for these, once:** *Ask to Keep* OFF in Heron's Settings; *Publish* ON if the
night will save a scratch model (rule 2); one small, saved scratch model open; and which Revit to use,
for `--session`.

**Memory is the one limit these rules do not remove.** Every NEW card compiled stays loaded in Revit:
on the 2026-11-14 night Revit 2024 went from 6.3 GB to 14.1 GB in under two hours, and the run stopped
there on purpose. **Plan a night as a budget of new compiles, not of hours** - a card already compiled
costs little to run again. Watch Revit's memory; at about 13 GB stop and put what is left on the
morning list. **Do not close Revit** to free it: Heron's bridge then needs him to connect it again.

**In the morning, hand him three things:** the morning list (every `NOT RUN` and why); the report; and
the sign list - read every positive case on it first for *"NOTHING WAS"*, *"Revit refused"*,
*"could not"* and *"threw"*, because a result that says so is not a pass however the verdict reads.

### The command

**Never write a wrapper round `batch-prove` for this - use `--unattended`.** A session wrote the same one
on 2026-10-21 and again on 2026-10-22; what it did is the tool's own now.

```bash
python tools/batch-prove.py night.yaml --dry-run                                         # first, as always
python tools/batch-prove.py night.yaml --unattended --session <pid> --report night.json  # then leave it
```

- **It waits out a Revit somebody else holds.** A job whose verdict is `DID NOT RUN` or `NO NEGATIVE`
  because another chat held the Revit or the model is asked again after 30 s, 25 tries in all. A verdict
  about the fragment - `POSITIVE EMPTY`, `PASS`, any other - is never asked again.
- **A busy Revit gets one window closed, and only one.** Revit 2020 puts up **"Virtual Memory - High
  Usage"** after about sixty jobs, and every job after it is refused `revit_busy`. The run closes that
  warning - by its exact title, with Windows' own close message - waits 10 s and asks again. **Every other
  window is left open and printed** - a Keep or Discard box is the modeller's question, and so is anything
  else Revit asks. Never widen the list; a dialog that keeps a night busy is reported for a person.
- **It hands the models back after each fragment**, so another chat can get in between.
- **What it found is on disk as it goes**: one line per fragment, with the time, in `batch-prove.log` in
  Heron's log folder (`%LOCALAPPDATA%\Heron\logs`, or `--log`), and `--report` rewritten after every
  fragment until it says `"finished": true`. Read the report in the morning, not the scrollback.
- **Pin `--session`.** The closer looks only at that Revit's windows; without it, at every Revit in the
  bridge's address book.

It runs nothing a batch would not run, signs nothing and keeps nothing - every run is rolled back as by
day. **The closer itself has not met a real Revit yet** ([Group IW](../../../docs/needs-checking/group-iw.md)).
Until IW1 passes, check in the morning that the log shows the warning closed when the night went busy.

## Reading the report

| Verdict | What it means | What to do |
|---|---|---|
| `WOULD RUN` | `--dry-run` only: the job is runnable as written | run it without `--dry-run` |
| `PASS` | both halves held | read the draft, then accept it under your own name |
| `ALREADY` | at PROVEN or PRODUCTION - with `--release`, already proved on THAT release | nothing. Remove it from the job file |
| `NOT PROVEN` | `--release` only: not PROVEN yet, or its proof is stale | prove it first, without `--release` |
| `WRONG RELEASE` | `--release` only: the record says it ran on another Revit | connect that release, or pin it with `--session`. The batch exits 1 |
| `WILL NOT RUN IN A BATCH` | risk `PUBLISH` or `ADMIN` - no batch sends one ([D-106](../../../docs/DECISIONS.md)) | prove it by name with the `validate --allow-publish ... --write` command the report prints, the owner's switch on (above). Nothing was sent to Revit |
| `POSITIVE EMPTY` | it ran and found nothing | **rule 2.** The arrangement is wrong, not the fragment |
| `POSITIVE UNREADABLE` | nothing it returned is a quantity | read the fragment's own source. Its results may need a `role:`; a sentence result needs `type: string` and `role: result` |
| `NEG NOT EMPTY` | the negative returned content | a **finding**. The fragment may be falling back to something it was not given |
| `NO NEGATIVE` | the second leg never ran | usually `needs_unbound` — the negative selection was empty. **Rule 3** |
| `DID NOT RUN` | the positive never ran | read the message - it is `validate`'s refusal, never the note about an undeclared value printed above it (row 5b-1942). Often a caller value the contract asks for; *"in use by another chat"* is the lease - wait it out, or run `--unattended` |
| `TIMEOUT` | Revit did not answer in time | **rule 1.** Retry on a smaller selection. It says nothing about the fragment |
| `REFUSED` / `NO FRAGMENT` | the job file cannot be run as written - or, since row 5b-1403, the card's own `revit:` list leaves out the Revit that is connected. Also (rows 5b-1980, 5b-1976): a setup step that is DEPRECATED or ARCHIVED, and *NOT RUNNABLE* - a need only another fragment can fill that no setup step before it provides | fix the file (a retired step names its successor; a missing provider goes first in `setup:`), or connect a release the card lists. No fragment was sent to Revit - for the release, Revit was pinged (above) |

**A run that would replace work stops first** (row 5b-1978): a real batch names, before sending anything, each run record or unsigned proof draft already there for a card - or a card named twice in the file - and exits 1 until `--replace` is given. `--dry-run` says it and carries on. The choice of which leg a card is signed on is the owner's ([Q-97](../../../docs/open-questions/tier-3.md)).

A failure is the tool's **output**, not an error — it exits 0 with fourteen failures and non-zero only
when the batch itself could not run: a `NO FRAGMENT`, a `REFUSED`, a `WRONG RELEASE`, or the library
changing under it. Set the failures aside and pass the clean ones.

## What the runner cannot judge, and where `expect:` comes in

It judges the positive by asking whether a **declared result moved off zero**, using the fragment's own
contract: names declared `role: accounting` are skipped. Nothing reads a name any more - the naming
patterns [`brain/heron_validate.py`](../../../brain/heron_validate.py) once guessed bookkeeping with were
replaced by the `role:` every provide now declares.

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

**`expect:` NARROWS ONE THING ONLY - batch-prove's judgement of the POSITIVE.** Measured 2026-10-15 on
`report-view-filters` and `set-view-filter-categories`: the NEGATIVE is still judged on every declared
`role: result`, and **`accept` never reads the job file at all** - it judges the draft on the contract
alone, count before sentence (D-51). So a job can read `PASS` in batch-prove and then be refused at
`accept` with `POSITIVE EMPTY`, or read `NEG NOT EMPTY` on a result `expect:` left out. What settles it:
a result that is always filled is `role: accounting` in the contract; and a project-wide count beside a
per-view sentence (`unusedFilters` beside `filterSettings`) needs a positive where the count is
non-zero and a negative where it is zero - usually two models, with `in:` and `negative-in:`.

## Fragments that cannot come back empty

Some fragments have no empty case in any model — `count-elements` describes whatever it is handed;
every Revit view hides something, so a visibility report always reports. For those, D-30's second leg
is met by **tracking** ([D-53](../../../docs/DECISIONS.md)): the answer follows the input exactly
across several different inputs. A fragment falling back to the active view or the whole model cannot
match five different counts.

That is not what `batch-prove` does. Prove those one at a time with `validate`, and let
`heron_validate` draft the tracking rows.

## A run the modeller kept is the positive half

**[D-120](../../../docs/DECISIONS.md), accepted 2026-10-17.** A MODIFY DRAFT that ran once on the
modeller's own saved model through `try-once` ([D-119](../../../docs/DECISIONS.md)) and was **kept** -
they saw the result in Revit and pressed Keep - is its positive case. The run is recorded at
`brain/proof-drafts/runs/<fragment>.once.json`. Prove the rest without running the positive again:

```bash
python mcp/client/heron_bridge_client.py validate <fragment> --write --kept --negative-set name=value
python brain/heron_validate.py draft <fragment> --from brain/proof-drafts/runs/<fragment>.json
```

- **The negative is arranged like any other** - the five rules above apply. It runs on the model as it
  is now, with the kept change in it, and is rolled back.
- **Refused when it cannot stand**: a run that was discarded, or code that has changed since it ran -
  the record carries a hash of what was sent. `draft` and `accept` refuse the same two.
- **Not with `--vary`**: D-53's first tracked input is a positive run, and here the positive is kept.
- **A run the card REFUSED, that changed nothing, does not use up the one run** (row 5b-2129,
  2026-12-02). With Ask to Delete off such a run still comes back KEPT, and until then one typed
  "600 mm" for "600" blocked every later try. The once record now carries `elements_changed` and
  `wrote_nothing`: put right what the refusal names and run `try-once` again. `validate --kept`
  refuses such a record as no evidence.
- `batch-prove` does not do this. It is one fragment at a time, and the signature is still a person's.
- **Only `try-once` writes the once record.** A change kept through `revit_change` or `fragment --write
  --apply`, whatever the card's status ([D-249](../../../docs/decisions/D-249.md)), leaves none, so `validate --kept` cannot
  use it yet - *PROVEN by use* is owed ([row 5b-2301](../../../docs/fragment-issues/row-5b-2301.md)).

## A PROVEN fragment on another release, and a second route

**[D-131](../../../docs/decisions/D-131.md), accepted 2026-10-17.** A proof on 2024 is evidence about 2024
and no other release. `proof:` stays the record that made the fragment PROVEN; each further release is one
entry of **`proof.releases`**, and nothing here ever rewrites `proof:` or writes `heron-status`.

**On one more release, as a batch.** In the Revit of that release, with the job file you would use anyway:

```bash
python tools/batch-prove.py jobs.yaml --release 2025 --dry-run        # check it, run nothing
python tools/batch-prove.py jobs.yaml --release 2025 --session <pid>  # run it
python brain/heron_validate.py review <fragment>@2025
python brain/heron_validate.py accept <fragment> --release 2025 --by "Your Name"
```

- **It runs only what is PROVEN elsewhere.** A fragment already proved on 2025 - by its proof or by a fresh
  entry - is `ALREADY`; a DRAFT, or a proof the code moved under, is `NOT PROVEN`.
- **Its run record and draft are `<fragment>@2025`**, never the proof's own, so the record the proof was
  signed on is never replaced.
- **Pin `--session`.** The record says which Revit it ran on, and a run on another release than
  `--release` is `WRONG RELEASE` - the batch exits 1, and `accept` refuses it too.
- **`accept --release` writes one entry** - release, date, your name, model, both cases and the
  fingerprint - and refuses a release already recorded, a draft against other code, and every evidence
  refusal `accept` makes. An entry whose fingerprint went stale is replaced by the new one.
- **The five rules above all apply.** A release is a different Revit, often a different model upgraded into
  it: arrange the case again on what that model has.

**One fragment at a time**, the same flow by hand - the record must be where `accept` reads it:

```bash
python mcp/client/heron_bridge_client.py validate --session <pid> \
    --out brain/proof-drafts/runs/<fragment>@2025.json --negative-set name=value <fragment>
python brain/heron_validate.py draft <fragment> --release 2025 --from brain/proof-drafts/runs/<fragment>@2025.json
```

**A second route on a PROVEN fragment** is written the same way, from a recorded run, and only where the
proof says NOT ESTABLISHED - a route already written is never replaced:

```bash
python mcp/client/heron_bridge_client.py validate --cross count_elements \
    --out brain/proof-drafts/runs/<fragment>@second-route.json --negative-set name=value <fragment>
python brain/heron_validate.py draft <fragment> --second-route --from brain/proof-drafts/runs/<fragment>@second-route.json
python brain/heron_validate.py accept <fragment> --second-route --by "Your Name"
```

The draft sets the route's answer beside the fragment's own from the same run. **Whether they agree is
yours to read before you sign** - a route that disagrees is a finding for
[FRAGMENT-ISSUES](../../../docs/FRAGMENT-ISSUES.md), not a route. **A person's route** - a schedule count,
the Project Browser, the Properties palette - has no recorded run, so it cannot be written this way and
`second_route` stays NOT ESTABLISHED; record what you saw on the NEEDS-CHECKING row instead.

**Where it shows:** `python brain/heron_matrix.py --fragments` marks `P` on the proof's release and on each
fresh entry's, and nowhere else - never from `revit:`, and only where a compiler has also agreed.

## Which add-in and which Revit build a proof was taken on - `built_on:`

The fingerprint says which C# was proved. It cannot say which Heron add-in ran it, or which build of Revit
answered - and either can change while the fragment stands still. So a run record now carries
**`built_on:`** - `revit_release`, `revit_build` (Revit's `VersionBuild`), `addin_version` and
`addin_hash` (the first 16 hex of the add-in DLL's SHA-256) - read from the add-in's own address-book
entry. `draft` copies it into the proof, `accept` writes it with your name, and `accept --release` into the
entry. **The rules, all in [`heron_fragment.py`](../../../brain/heron_fragment.py)'s `build_state`:**

- **A proof without it is NOT RECORDED** - every proof signed before it. Never stale, never current, and
  **nothing re-stamps one**: a proof gets a build only by being run and signed again.
- **Another add-in file or another Revit build of the same release is STALE for that build.** `draft` says
  so on its `build:` line, and `revit_read`, `revit_show` and `revit_change` add one line under the answer.
  A build is only compared with a build of the same release - another release is D-131's question.
- **A flag, not a gate.** `proof_is_stale` reads the fingerprint alone, and `keep_mode` (D-249) reads no
  status at all, so a new add-in build changes no run - the owner's answer, [D-174](../../../docs/decisions/D-174.md).
- **Re-proving on the new build is plain `accept`** - it signs a run on another build of the proof's own
  release in place of the old proof. A draft on the build the proof already records is still refused as a
  leftover, and a draft naming no build re-signs nothing. A draft whose `built_on` is not its run record's
  is refused: it is copied, never typed.
- **An add-in older than this records no build**, so its runs draft as NOT RECORDED. First check on the
  owner's PC that a real run record carries all four fields ([NEEDS-CHECKING group OF](../../../docs/needs-checking/group-of.md)).

## Proving a SKILL - its plan, whole

A skill is a composition, and its proof is not any fragment's: every step can be PROVEN and the skill
still unproved, because nothing yet says the first step hands the second what it needs. `batch-prove.py`
cannot do it - it refuses a PROVEN fragment, which most steps are. Use the skill runner (row 141):

```bash
python tools/run-skill.py tools/jobs/skills/count-elements-plan.yaml --dry-run   # refuses FILL IN; sends nothing
python tools/run-skill.py tools/jobs/skills/count-elements-plan.yaml             # both legs, then a draft
python brain/heron_plan_proof.py accept count-elements --by "Your Name"        # a PERSON signs a PASS
```

- **A plan job is not a batch-prove job.** `steps:` in the plan's order, each with `values` and, for the
  negative leg, `negative_values` merged over them; `expect: previous` on every step that takes the step
  before's output, so the add-in refuses a chain some other run left (row 148's stale selection); `setup:
  true` on a step that only arranges the model. The `*-model-half.yaml` files beside it are batch-prove's,
  for the steps that are still DRAFT.
- **The five rules above apply to the plan's first step and its last.** The negative is the same plan where
  the skill's answer must be nothing - a level with none of the category, not a cleared selection - and it
  must run to its last step: a negative that stopped is NEGATIVE DID NOT RUN, never a pass.
- **Every change is rolled back**, and a PUBLISH or ADMIN step refuses the plan. Whether a step after a
  rolled-back change sees it is NEEDS-CHECKING PH4 - until then, prefer plans whose write is the last step.
- **Signing promotes nothing.** The proof is written to `brain/skill-proofs/`; the skill stays DRAFT until
  the owner decides.

## Honesty

- **A pass here is not a proof.** It means the evidence held. The signature is still owed, and it is a
  person's.
- **A fragment that fails in front of a model belongs in
  [docs/FRAGMENT-ISSUES.md](../../../docs/FRAGMENT-ISSUES.md) the same day**, with what was passed to
  it and what came back, verbatim. The value of that list is that every row was observed rather than
  expected. **Where the row goes is on that page, under *Add to this file*:** a defect in Heron's own
  code or documents (section 5b) is a file of its own, `docs/fragment-issues/row-5b-N.md`, with N from
  `python tools/next-id.py` - never a line appended to a rows file, which is where every merge of
  parallel work used to stop. **And since 2026-11-20 every new row, and every check still owed, is a GitHub
  issue in the same change ([D-187](../../../docs/DECISIONS.md))** - the owner works the issue, not the
  register. The [`heron-issue-recorder`](../../agents/heron-issue-recorder.md) agent writes both and links
  them, with `tools/open-issue.py`.
- **Never record a phase that did not run.** A draft saying "with nothing selected it returned 0" when
  nothing checked is worse than no draft, because it looks like evidence.
