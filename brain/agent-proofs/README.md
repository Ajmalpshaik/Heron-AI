<!-- Heron-Agent:  none -->
<!-- Heron-Step:   17 -->
<!-- Heron-Status: DRAFT -->
<!-- Heron-Since:  0.1.0 -->
<!-- Heron-Layer:  brain -->
<!-- See docs/29-metadata-standard.md -->

# Agent proofs — evidence somebody signed

One file per add-in agent, keyed by its id, written by
[`tools/prove-agent.py`](../../tools/prove-agent.py) when a person accepted a draft under their own
name.

**These sit beside [`../agents/`](../agents/), which holds the CONTRACTS, and the pairing is
deliberate: the contract is the promise and the proof is the evidence.** Two files, one key, neither
pretending to be the other.

## Why they are not inside the agent

A fragment carries its `proof:` block inside its own `fragment.yaml`. An add-in agent is a `.cs` file
and cannot. So the proof lives here — and the tool that writes it **refuses any path under `revit/`**,
which is what makes *"it never promotes an agent"* a property of the code's reach rather than of its
good intentions.

## The signed proof is the status

**Since 2026-12-03 an add-in agent's status is read off its proof here, and its `.cs` header's
`Heron-Status:` line does not decide** - the owner's answer on issue #913
([row 5b-1340](../../docs/fragment-issues/section-5b-rows-1326-1350.md)). Until then the status was that
header line, and the fingerprint hashes the file it is in, so promoting an agent staled the very proof
that justified it: no add-in agent ever read PROVEN. Now an agent wholly in the add-in reads **PROVEN**
while a proof here is signed by a person and `check` reads it current, and **DRAFT** otherwise, with the
reason - `python brain/heron_agents.py <id>` prints it as `state_from` and `state_why`. Nobody edits a
header to promote one, and the tool that writes these still cannot reach `revit/`. An agent that also has
a file outside the add-in keeps its header's status, because these proofs watch only the add-in's files.

## Reading one

```
python tools/prove-agent.py check      which proofs have gone stale
```

`fingerprint` is a hash of the agent's source, normalised to `/` separators and `\n` line endings. If
the source changes, `check` reports **STALE** — an answer about code that has since moved on, which is
different from a wrong answer. **Measured 2026-10-18, `check` reported every proof here STALE**; all
fifteen were run again on Revit 2020 and signed on 2026-10-25, and `check` is the only answer to
whether they still are. Which agents have a proof at all: `ls brain/agent-proofs/*.yaml` - the file name
is the agent's id in [the registry](../../docs/28-agent-registry.md).

The normalisation is not cosmetic. The fragment side learned it on 2026-09-06, when all sixteen proven
fragments reported STALE the first time they were read on a different operating system. None of them
was.

## One proof watches every file that claims the agent

**Since 2026-12-03 a new draft fingerprints every file in the add-in that claims the agent**, and names
them as `sources:` - the owner's answer on issue #913
([row 5b-1552](../../docs/fragment-issues/section-5b-rows-1551-1575.md)). A change in any of them, or a
file added to or taken from that list, reads **STALE**: a change anywhere can change what was proved, and
stale is the safe direction. Shared files such as `RevitOperations.cs` will stale proofs more often; each
is run again on the PC, never edited.

**A record signed before that day names one `source:` and is read the old way**, against that file - it
is never rewritten. For one that several files claim, `check` says so on a line of its own:

```
ONE FILE HERON-REVIT-VIE-013 - `list_views` was signed on ...; ... also claim this agent, and a change there does not show here
```

A proof whose signed file is gone, or no longer claims the agent, reads **STALE**, and its line names
the file it was signed on and what became of it - never another file read in its place. The `ONE FILE`
line moves no exit code; it goes away when that agent is next run and signed.

**A stale proof is run again, never edited.** On the PC, with Revit open on a saved scratch copy:
`track` for an agent that describes a model (two sessions, two different models) or `vary` for one that
takes an input, then `review`, then `accept --by` with the owner's own name -
[`../agent-proof-drafts/README.md`](../agent-proof-drafts/README.md) has each command, and
`python tools/prove-agent.py check` lists the ones that are stale today;
[Group NM](../../docs/needs-checking/group-nm.md) has the ones it listed on 2026-11-11.

**A record names its models, its sessions and - from 2026-12-03 - the Revit release each session
reported**, as `releases:` and beside each model ([row 5b-1546](../../docs/fragment-issues/section-5b-rows-1526-1550.md) (b)).
The fifteen signed before then name none; *"Revit 2020"* for the 2026-10-25 run is in this page and in
that pull request.

## What every proof carries

`moved` is the argument. A `list_*` agent has no negative case — it describes whatever model it is
handed — so [D-30](../../docs/DECISIONS.md)'s second leg is met by [D-53](../../docs/DECISIONS.md)
**tracking**: the answer must follow the input across two different models. An agent falling back to a
cached document would report the same numbers whatever it was given.

`gaps` is what the run could not establish. **Read it first.**
