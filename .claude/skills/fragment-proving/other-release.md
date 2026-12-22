# Another release, a second route, and the build a proof was taken on

Beside [SKILL.md](SKILL.md), moved out of it word for word; "the five rules above" are that page's. **Read this
before you prove a PROVEN fragment again, add a route to it, or act on a `build:` line.**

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
