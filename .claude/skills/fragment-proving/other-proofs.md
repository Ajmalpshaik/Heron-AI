# Cases of their own: PUBLISH and ADMIN, MODIFY, a link reader, no empty case, a kept run, a skill

Beside [SKILL.md](SKILL.md), moved out of it word for word; "the five rules above" are that page's. **Read the one
that names your fragment before you arrange it.**

## A PUBLISH or ADMIN fragment is proved only through its switch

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

## A MODIFY fragment never runs as a read

**Since 2026-10-17** `fragment` and `validate` without `--write`, and every `prove`, refuse a fragment
or setup step declared `MODIFY` or above before Revit is asked. A read run of `place-nested-family`
(`place-family-instances` in a family since 2026-11-01, when it was merged there) reported Revit's refusal and still left a real instance in the family, twice
([row 5b-350](../../../docs/fragment-issues/section-5b-rows-326-350.md)). To see a MODIFY fragment's
refusals, run it with `--write` and no `--apply`: the same refusals, and a rollback behind them. A
NEEDS-CHECKING row that says "without `--write`" for a MODIFY fragment was written before this.

**A read that changes the model comes back `read_changed_model`**, naming how many elements appeared.
It is never evidence for anything: look at the model, remove what appeared, and record it on the row.

## A card that reads a Revit link is proved in a FRESH Revit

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
modeller's own model through `try-once` ([D-119](../../../docs/DECISIONS.md)) and was **kept** -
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

## Where a failure in front of a model is written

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
