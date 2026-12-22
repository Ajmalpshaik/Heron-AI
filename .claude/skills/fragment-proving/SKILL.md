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

**This page is the rules. The long cases stand beside it, word for word**, each to be read when its own line says
so: [job-files.md](job-files.md) · [night-run.md](night-run.md) · [other-release.md](other-release.md) ·
[other-proofs.md](other-proofs.md).

## Before anything else: only attempt what is unproven

```bash
python tools/check-signatures.py
grep -h '^heron-status:' brain/fragments/*/fragment.yaml | sort | uniq -c
python brain/heron_validate.py plan
```

**`check-signatures.py` comes first**: `accept` writes the proof and never writes `heron-status`, so a fragment can
be SIGNED and still read `DRAFT`. **UNUSED** means promote it now, never prove it again; **STALE** means the
code changed after signing, so prove it again. `batch-prove` refuses a fragment already PROVEN and says `ALREADY`; do
not build a job file that leans on the refusal to find out ([job-files.md](job-files.md)).

### A PUBLISH or ADMIN fragment is proved only through its switch

Such a card travels only as its own operation, and only while the owner's **Publish** or **Admin** switch is on
with **Changes** ([D-106](../../../docs/DECISIONS.md)). Ask him to turn it on in Settings; the guard refuses
writing it. `batch-prove` and `prove` **never send one**: `validate --allow-publish --write` does, by name. A
proof rolls the model back; **it does not unwrite a file**, so point an export at a scratch folder. **Arranging a
proof never needs one**, so a setup step of that risk is refused ([other-proofs.md](other-proofs.md)).

### A MODIFY fragment never runs as a read

Without `--write` a card declared `MODIFY` or above is refused before Revit is asked. To see its refusals, run it with
`--write` and no `--apply`: a rollback stands behind them. A read that comes back `read_changed_model` is **never
evidence for anything**: look at the model, remove what appeared, and record it on the row
([other-proofs.md](other-proofs.md)).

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

A rolled-back `link-files` run can leave the linked file open in Revit, and a link made after it reads as not
loaded. So prove a card that READS a link in a fresh Revit session, with the link kept once - **never after
rolled-back link runs in the same session** - and put link jobs LAST in a night's file
([other-proofs.md](other-proofs.md)).

## Writing a job file

Start from [`tools/jobs/example.yaml`](../../../tools/jobs/example.yaml).

For a backlog let [`tools/generate-jobs.py`](../../../tools/generate-jobs.py) write the file, and **work it one kind
of value at a time**: most cards are stopped by a value nobody had said, not by a thin model.

```bash
python tools/batch-prove.py my-jobs.yaml --dry-run    # check it, run nothing
python tools/batch-prove.py my-jobs.yaml              # run it
```

`--dry-run` reads the file against the fragment library and answers, before any fragment is sent, whether
every fragment exists, whether any is already proved, whether the setup chain is real, whether
`expect:` names something the fragment provides, and whether a negative case is arranged at all. It
prints the exact command each job would send. **Always dry-run first** — a batch of fourteen should
not discover on the eleventh that a name was mistyped on the first.

The dry run pings Revit once; it runs, reads and changes nothing. **What the shape of the file is doing** - each in
full in [job-files.md](job-files.md):

- **`defaults:`** carries the selection; a job overrides only what differs. **`setup:`** is run again before each
  phase, in order.
- **A need only the chain can fill wants `--keep-chain`**, or the setup's work is thrown away.
- **On a write proof every setup step that only reads comes before every step that CHANGES the model**, or the job
  is refused.
- **A setup step that CHANGES the model takes the run's own values, never `setup-set:`.**
- **A job with no `negative-set:` or `negative-in:` is refused.**

**Set `HERON_CLIENT_ID`** for anything driven from a command line. The lease identifies a *chat*, and
a command that exits leaves one held for five minutes, so the second call is refused. `batch-prove`
pins one id across the whole batch by itself; a hand-run `validate` or `prove` needs it set.

**A model is held by one conversation at a time** ([D-141](../../../docs/DECISIONS.md)). *"In use by another chat"*
after your own chat used it: call `revit_release` there first, or press **Free this model** in the Heron menu. A
series of hand-run commands shares one `HERON_CONVERSATION_ID`, and frees it with `heron_bridge_client.py release`
under the same id ([job-files.md](job-files.md)).

## A night run, with nobody at the keyboard

**The owner is asleep and can press nothing in Revit, so anything that waits for a press stops the night until
morning.** Run to the last job; what needs his hands goes on the morning list - **it never becomes a wait**. The
nine rules, with what each prevents, and the command are in [night-run.md](night-run.md): **read all of it before
the run.** In short:

1. **Prove on the rolled-back path only.** Never keep a change through the chat to prove something.
2. **Delete nothing to tidy up, and never close a changed model unsaved.**
3. **Make what the proof needs, inside the rolled-back run.** Never ask him to draw it.
4. **Select with Heron's own selection cards**, never by asking for a pick.
5. **A DRAFT helper is proved the same night**; a change kept through the chat is never a night's proof.
6. **On a scratch model, do not ask him in chat.** A real job model is never a night's model.
7. **A box comes up anyway:** `NOT RUN - needs his hands`, and the next job. Never wait on it, retry it or press it,
   and never widen the closer's list.
8. **One small model open at a time, and SAVED.** Never a large model, never many.
9. **One door all night** - the chat or the command line, never both, with `HERON_CLIENT_ID` on every command.

**Never write a wrapper round `batch-prove` for this - use `--unattended`**, with `--session` and `--report`. **Do not
close Revit** to free its memory: stop at about 13 GB and leave the rest for the morning.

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

**A sentence is judged only when it is declared `type: string` and `role: result`, and beside a count or a flag the
count decides** (D-51). The same words in both legs are `NEG NOT EMPTY`, **never a pass**. The runner cannot read
what a sentence says, so read the value the verdict quotes before signing ([job-files.md](job-files.md)).

Two shapes get past the count - a work counter (`comparedCount 22`) and an echo of the input. Name the real result
in the job file, `expect: differing`; or, better, put `role: accounting` on the one that is not a result.

**`expect:` NARROWS ONE THING ONLY - batch-prove's judgement of the POSITIVE.** The negative is still judged on every
`role: result`, and **`accept` never reads the job file at all** ([job-files.md](job-files.md)).

## Fragments that cannot come back empty

Some have no empty case in any model - `count-elements` describes whatever it is handed. Prove those by **tracking**
([D-53](../../../docs/DECISIONS.md)): the answer follows the input across several inputs. One at a time, with
`validate`, never in a batch ([other-proofs.md](other-proofs.md)).

## A run the modeller kept is the positive half

A MODIFY DRAFT that ran once through `try-once` and was **kept** is its own positive case
([D-120](../../../docs/DECISIONS.md)): prove the rest with `validate <fragment> --write --kept --negative-set
name=value`. **Only `try-once` writes that record** - a change kept through `revit_change` leaves none
([other-proofs.md](other-proofs.md)).

## A PROVEN fragment on another release, and a second route

A proof on 2024 is evidence about 2024 and no other release ([D-131](../../../docs/decisions/D-131.md)). In the Revit
of that release, `batch-prove.py jobs.yaml --release 2025 --session <pid>`, then `accept <fragment> --release 2025`.
Its record is `<fragment>@2025`, **never the proof's own**, so the record the proof was signed on is never
replaced; and a route already written is **never replaced**. **Whether a second route agrees is yours to read
before you sign.** `heron_matrix.py --fragments` marks where it shows, never from
`revit:`. Both flows are in [other-release.md](other-release.md).

## Which add-in and which Revit build a proof was taken on - `built_on:`

A run record carries the Revit build and the add-in file it ran on. **A proof without it is NOT RECORDED: never
stale, never current, and nothing re-stamps one** - it gets a build only by being run and signed again. Another
build is a flag, not a gate. `built_on` is copied from the run, **never typed** ([other-release.md](other-release.md)).

## Proving a SKILL - its plan, whole

Every step can be PROVEN and the skill still unproved. `batch-prove` cannot do it;
`python tools/run-skill.py <plan-job>.yaml` runs both legs and drafts, and a person signs with
`heron_plan_proof.py accept`. The negative must run to its last step: **one that stopped is NEGATIVE DID NOT RUN,
never a pass** ([other-proofs.md](other-proofs.md)).

## Honesty

- **A pass here is not a proof.** It means the evidence held. The signature is still owed, and it is a
  person's.
- **A fragment that fails in front of a model is recorded the same day**, with what was passed and what came back,
  verbatim: a row file of its own, with N from `python tools/next-id.py` - **never a line appended to a rows
  file** - and its GitHub issue in the same change, both by the
  [`heron-issue-recorder`](../../agents/heron-issue-recorder.md) agent ([other-proofs.md](other-proofs.md)).
- **Never record a phase that did not run.** A draft saying "with nothing selected it returned 0" when
  nothing checked is worse than no draft, because it looks like evidence.
