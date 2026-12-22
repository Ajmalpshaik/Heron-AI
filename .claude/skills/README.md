# Project skills

Skills that ship **with this repository**, so anyone working on Heron — a contributor, or an AI
assistant helping one — gets the same house rules without being told them.

They are part of the product, not personal configuration. They are written for whoever is reading, name
no individual, and assume no knowledge of any other project.

| Skill | Covers |
|---|---|
| [revit-version-support](revit-version-support/SKILL.md) | Which Revit release needs which .NET runtime, how to build for one, and every API break from 2020 to the latest supported release |
| [revit-addin-conventions](revit-addin-conventions/SKILL.md) | Where code goes, the metadata header, the path rule, the Revit threading constraint, transactions and undo, how to word a message, and the checks to run |
| [revit-ribbon-and-windows](revit-ribbon-and-windows/SKILL.md) | Ribbon buttons, why one fails to appear, and the `ExternalEvent` pattern a modeless window must use to reach the Revit API without crashing Revit, and the brand every colour, font and icon comes from ([D-149](../../docs/decisions/D-149.md)) |
| [fragment-proving](fragment-proving/SKILL.md) | How to arrange a fragment's proof so the answer means something, the five mistakes that account for nearly every failed one, and how to run a batch of them |
| [heron-guard](heron-guard/SKILL.md) | **A hook, not a document.** Refuses an edit that would put the Revit vendor namespace outside `revit/` **at the moment the edit is proposed**, rather than when somebody remembers the sweep. Wired from [`../settings.json`](../settings.json), so it runs in **every** session and not only one that loaded the skill. Deny-tier, fails closed, `HERON_GUARD=off` turns it off |
| [heron-session](heron-session/SKILL.md) | **Hooks, not a document.** At every session start, one line: where the branch stands against `origin/main`, how many fragments are PROVEN and DRAFT, and - on any system but Windows - that no Revit can be reached and Heron serves only its library tools. Before a pull request is merged or marked ready, fetches `origin/main` and tells the AI which commits the branch does not have. Before a prompt marked LOCAL, in a cloud container, one line telling the AI to say so and stop. **Advice only — none ever blocks.** Wired from [`../settings.json`](../settings.json) like the guard. Also the diary every Heron hook writes one line per decision to, outside the repository, and `tools/hook-report.py` to read it |
| [heron-ship](heron-ship/SKILL.md) | **What to run before pushing, in what order, and which failures are the machine rather than the change** — stating a change's intent and its before/after evidence, the four gates you run and **every gate CI's `gates` job decides on** (listed in [`../../.github/workflows/gates.yml`](../../.github/workflows/gates.yml) - no count is typed here), the reports whose findings are questions, the checker whose exit code follows the unfinished list, and the checks that need something this container has not got - a tool, a store or the whole git history |

**`heron-ship` and `fragment-proving` are each a short page with files beside it.** `SKILL.md` holds the order,
the rules and every *never*, because it is read whole each time the skill loads; the long cases - what was
measured, what it cost - stand in the files beside it, and `SKILL.md` says when to read each. A new case goes in
the file beside, its rule in `SKILL.md`.

## What belongs here

A rule that is **specific to Heron** and would otherwise have to be rediscovered — the kind of thing
that costs someone an afternoon and then is forgotten before the next person hits it.

General Revit knowledge that any add-in author would already have does not belong here. Neither does
anything derivable by reading the code.

## Keeping them true

A skill that drifts from the code is worse than no skill, because it is believed.

> **Fix a skill the moment it is found to be wrong** - not in a follow-up task. A known-wrong skill left
> in place will be followed by the next person who reads it.

That applies to using one as much as to changing code: if guidance here turns out to be mistaken,
incomplete or stale while you are following it, correcting it is part of the task you are already doing.

The `skill-*` agents in [`../agents/`](../agents) carry that work, most of them working prototypes of
an agent already specified in [the registry](../../docs/28-agent-registry.md):

| Agent | For | Registry |
|---|---|---|
| `skill-author` | Writing a new skill, once nothing existing covers it | none - `HERON-FRG-CRE-007`, which it once claimed, is `heron-fragment-author` below |
| `skill-maintainer` | Correcting one that has drifted from the code | `HERON-FRG-EVO-005`, `HERON-FRG-UPD-008` |
| `skill-recorder` | Capturing what a session learned, before it is lost | `HERON-LRN-EXT-003` |

The same folder also holds `heron-*.md` files, and they are **a different kind of thing**: not house
rules for whoever works on Heron, but Heron's own agents for a modeller - the first is
`heron-model-auditor`, which audits the open model with Heron's read tools while the modeller keeps
working; `heron-fragment-author` writes a new Heron tool at DRAFT when nothing in the library does the
job, and runs it only once, behind Revit's Keep or Discard box, when the modeller asks (D-119). **Three more keep the fragment library itself in order**, and until 2026-11-11 this page did not name them: `heron-duplicate-checker` says whether two tools do the same job, by what they do rather than by name; `heron-fragment-edit-checker` reviews a change to a card or its C# before it is committed; and `heron-fragment-merger` makes one card of several that do one job and retires the rest as DEPRECATED. **`heron-issue-recorder` records a finding** - a defect, an owed Revit or PC check, a question for the owner - as a register entry and a GitHub issue in the same change, linked both ways, with `tools/open-issue.py` ([D-187](../../docs/DECISIONS.md)). They sit here only because this is where the host reads agents from.
[PROJECT-MAP](../../docs/PROJECT-MAP.md) says where they fit; `tests/test_agent_tools.py` holds what
they may call. **Every agent file here has a copy for a second host in `.codex/agents/`**, and
`tests/test_host_agents.py` fails until name, description and body agree - an edit to one is made to
both, by hand, because nothing generates either.

Finding and selecting a skill is **retrieval** - the read half, and part of RAG. **The host does it by itself**: it
puts every skill's name and description in the chat and opens the one that fits. A `skill-finder` agent did it
until 2026-12-22, when [D-251](../../docs/decisions/D-251.md) took it out. Creating, updating and
recording one is the **knowledge lifecycle** - the write half, and not RAG. The vector index belongs to
the read half only, and is deliberately not built yet: with this few skills, matching on the frontmatter
description finds the right one exactly, and [Golden Rule 11](../../docs/14-golden-rules.md) keeps the
index an index - the skills themselves are always the source of truth.

Where a skill and the repository's own checks disagree, **the checks win** — they are executable and the
prose is not:

```bash
python tools/check-docs.py
python tools/check-metadata.py
python tools/check-structure.py
python tools/check-package.py
python tests/test_bridge_roundtrip.py
```
