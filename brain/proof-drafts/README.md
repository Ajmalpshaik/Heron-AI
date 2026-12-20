<!-- Heron-Agent:  HERON-FRG-VAL-001 -->
<!-- Heron-Step:   17 -->
<!-- Heron-Status: DRAFT -->
<!-- Heron-Since:  0.1.0 -->
<!-- Heron-Layer:  brain -->
<!-- See docs/29-metadata-standard.md -->

# Proof drafts — evidence waiting for a person

Everything in this folder was written by the **Fragment Validation Agent**
([`brain/heron_validate.py`](../heron_validate.py)). None of it is a proof yet.

A draft is what came back when a fragment was run: what it returned, what it returned when it should
have returned nothing, and whether a second route agreed. It is arranged into the shape
[D-30](../../docs/DECISIONS.md) asks for, and then it stops — because the last step is a judgement no
machine can make. **Is that answer right for this building?**

**A fresh checkout holds only this README.** Drafts (`*.yaml`) and the raw run records under `runs/` - which
[`tools/batch-prove.py`](../../tools/batch-prove.py) and [`tools/prove-tracking.py`](../../tools/prove-tracking.py)
write, and [`tools/generate-jobs.py`](../../tools/generate-jobs.py) reads to skip what has already been run - are
both gitignored, so an empty folder means nothing has been run *on this machine*, not that nothing was ever run.

## A run the modeller kept

`runs/<fragment>.once.json` is different from the rest: it is a DRAFT's **one run on the modeller's own
saved model**, through `heron_bridge_client.py try-once`, where Revit showed the result and asked **Keep
or Discard** ([D-119](../../docs/DECISIONS.md)). A kept one is the positive case of the proof
([D-120](../../docs/DECISIONS.md)): the bridge client's `validate <fragment> --write --kept` runs only the negative, rolled back,
and writes the ordinary `runs/<fragment>.json` with the kept run in the positive's place. `heron_validate.py`'s `draft` and
`accept` refuse it if it was discarded, or if the fragment's code has changed since it ran.

**Only `try-once` writes this record.** Since [D-246](../../docs/decisions/D-246.md) an unproven card's
change also runs through `revit_change` behind the same Keep or Discard box, but a change kept that way
leaves no `once.json`, so `validate --kept` cannot use it as the positive case yet - *PROVEN by use* is
owed ([row 5b-2301](../../docs/fragment-issues/row-5b-2301.md)).

## A further release, and a second route

`<fragment>@2025.yaml` and `runs/<fragment>@2025.json` are a fragment already PROVEN, run again on **one
more Revit release** - by `batch-prove --release 2025`, or by hand with `validate --out` that path. Signing
one with `accept <fragment> --release 2025 --by "Your Name"` adds one entry to the fragment's
`proof.releases` and leaves its `proof:` as it was signed. `<fragment>@second-route.yaml` and
`runs/<fragment>@second-route.json` are the same for a **second route** (`validate --cross`), signed with
`accept <fragment> --second-route`, which fills only a `second_route` that says NOT ESTABLISHED
([D-131](../../docs/decisions/D-131.md)). They carry their own names so the record a proof was signed on is
never replaced, and they are gitignored like the rest.

## Why they live here and not in the fragment

The agent has **no write path into `brain/fragments/`**. `write_draft` refuses a path under the library,
so "it never sets `heron-status`" is a property of the folder layout rather than of the code being
careful. Clash detection lists the clashes; the engineer decides which are real and signs the drawing.
The machine never signs.

The second reason is smaller and still real: the search, the graph and the routing checks all read
`brain/fragments/`. Unreviewed prose sitting in there would be indexed and retrieved as though it were
settled.

The cost is that one fact has two homes until somebody accepts it, which is exactly what
[docs/29](../../docs/29-metadata-standard.md) warns about — so `accept` **deletes the draft** as it
records the proof, and the split is temporary by construction.

## Reading one

```
python brain/heron_validate.py review              every draft
python brain/heron_validate.py review report-level-elevations  one of them
```

Read `gaps:` first. It is the list of things the run could **not** establish, and a draft with gaps is a
job half done, not a proof with footnotes. `by:` is empty in every draft — deliberately. The field is
required by the validator, so a draft pasted into a fragment without a person's name on it fails loudly
instead of quietly counting as proven.

## Accepting one

```
python brain/heron_validate.py accept report-level-elevations --by "Ajmal PS"
```

Your name **is** the signature — D-30: *"whoever ran it records it, under their name and the date, not a
tick."* This writes the `proof:` block into the fragment and **leaves `heron-status` exactly as it was**.
Promoting the fragment is a separate, deliberate act, and it is yours.

## What to do with a draft you do not believe

Delete the file. Nothing depends on it, and rejecting a draft costs nothing. That is the whole design:
**if the agent produces three hundred drafts and most get rejected, it has made the backlog worse** —
somebody now has to read three hundred wrong things instead of proving three hundred right ones. It is
built to do ten well.

## How to know the agent is working

Moved here on 2026-11-21 from the brief it was built from (`docs/work-notes/plans/PROMPT-fragment-validation-agent.md`,
retired that day - git history holds it). **Not by a count of drafts.** Three things:

1. A person reviewing a draft **accepts it unchanged** more often than not.
2. Some drafts say **"I could not establish this"** in `gaps:` and name why. An agent that never reports
   an unknown is not looking.
3. A draft's fingerprint makes `tests/test_golden.py` call the proof **STALE** once the fragment's C#
   changes - and only then. `python brain/heron_validate.py restamp` exists because a fingerprint once
   hashed Windows' paths and line endings and called sixteen good proofs stale on Linux.
