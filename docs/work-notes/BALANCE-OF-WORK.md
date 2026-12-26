<!-- Heron-Agent:  none -->
<!-- Heron-Step:   18 -->
<!-- Heron-Status: DRAFT -->
<!-- Heron-Since:  0.1.0 -->
<!-- Heron-Layer:  docs -->
<!-- See docs/29-metadata-standard.md -->

# The balance of work

> **GENERATED 2026-12-26 22:48 by `python tools/balance-of-work.py --write`.**
> **If that stamp is not today, this page is history and not a work list.** Every figure
> below was read back out of the tool that owns it, and each row names the command that
> derives it. Nothing here is typed by hand, so where this page and a register disagree,
> the register is right and this page is out of date. Run it again.

**It is a work note, and it is meant to be deleted** — which is why it lives in
`work-notes/` and not in `docs/`. When a row below reaches zero, that row has no more
business here. When every row does, delete the file and the tool with it.

---

## What is left

| # | What is left | Count | Derive it with |
|---|---|---|---|
| 1 | **Fragments that have never met a model** — the largest single body of work left | **257** of **778** | `grep -h '^heron-status:' brain/fragments/*/fragment.yaml \| sort \| uniq -c` |
| 1a | — of those, never run **in this checkout** — see the warning below | **257** | `python tools/generate-jobs.py` |
| 1b | — of those, **ready to prove right now**, needing only a Revit session | **238** | `python tools/generate-jobs.py` |
| 1c | — of those, **structurally blocked**, each with a reason printed | **19** | `python tools/generate-jobs.py` |
| 2 | **Skills never proved** | **53** of **53** | `grep -h '^heron-status:' brain/skills/*.yaml \| sort \| uniq -c` |
| 3 | **Agents left to build** | **0** of **252** | `python tools/agent-count.py` |
| 3b | — and **deferred by a decision**, which is neither left nor done | **2** | `python tools/agent-count.py` |
| 4 | **Agent proofs drafted but unsigned** | **0** | `ls brain/agent-proof-drafts/*.yaml` |
| 5 | **Proving-register rows still open** | **3225** of **4268** | `python tools/owner-queue.py` |
| 6 | **Heron's own defects still open** | **4** of **1804** | `python tools/open-defects.py` |
| 7 | **Questions unanswered** | **29** | `python tools/check-docs.py` |
| 8 | **Proposals awaiting the owner** | **11** of **37** | `python tools/owner-queue.py` |
| 9 | **Signatures gone stale — proved, then the code moved under them** | **99** | `python tools/check-signatures.py` |
| 10 | **Everything waiting on the owner personally**, in every register `owner-queue.py` reads | **3293** | `python tools/owner-queue.py` |

> **ROWS 1a TO 1c ARE ABOUT THIS CHECKOUT, NOT ABOUT THE PROJECT.** They count what has never
> been run *here*, and `brain/proof-drafts/runs/` is gitignored, so every worktree starts almost
> empty. On 2026-09-19 the main checkout held **309** run records and a fresh worktree held
> **5** — the same library read as *14 ready* from one and *35 ready* from the other. **Regenerate
> this page from the checkout you will actually prove in**, and treat a figure generated
> anywhere else as meaningless. Row 1 itself is committed data and does not have this problem.

**Rows 1 and 5 are not the same work and neither contains the other.** A fragment is proved
against a model; a register row is a thing nothing has checked. A session that clears one can
leave the other untouched.

## Read the ids, not the count

Every drift this repository has caught was visible in a list and invisible in a total.

**Questions still open:** Q-108, Q-112, Q-113, Q-114, Q-115, Q-116, Q-117, Q-118, Q-119, Q-120, Q-121, Q-122, Q-123, Q-124, Q-125, Q-126, Q-127, Q-128, Q-129, Q-130, Q-131, Q-132, Q-133, Q-134, Q-135, Q-136, Q-137, Q-138, Q-139

**Defects still open** (`docs/FRAGMENT-ISSUES.md` section 5): 5b-1999, 5b-2295, 5b-2296, 5b-2298

> A row can still say OPEN after a later row has closed it — four did on 2026-09-16, and no
> pattern finds them. Reading beats grepping here.

**Proposals still open** (`docs/PROPOSALS.md`): F43, F46, F47, F48, F49, F50, F51, F52, F53, F54, F55

## Work notes still open, and what each is waiting for

A note is not finished when its work is finished. It is finished when the durable part of it
has moved somewhere permanent and the note itself has gone. These have not reached that point,
and the reason is the second column — read it before deleting one.

| Note | Why it is still here |
|---|---|
| `plans/rag/00-structure.md` | Active — the shape is decided, and parts are built |
| `plans/rag/01-requirements.md` | Active, partly built |
| `plans/rag/02-implementation.md` | Active, and some stages are built |
| `investigations/2026-09-17-risk-crossings-not-deterministic.md` | Active, and pinned open by a register |
| `investigations/2026-11-01-export-setups.md` | Looked finished on 2026-11-11, and one card has gone back to DRAFT since; retiring it is the owner's call |
| `investigations/2026-11-01-schedule-settings.md` | Nearly finished - all but one of its cards say PROVEN (read 2026-11-11) |
| `plans/family-modelling-2026-10-01.md` | Active - eight stacked pull requests built 2026-10-01, and a ninth 2026-10-02 |
| `plans/plugin-extension/README.md` | Active, and a folder of its own |
| `plans/building-loads-2026-10-04.md` | A plan whose code exists - not proven |
| `plans/sprinkler-panel-2026-10-04.md` | FINAL plan (its own banner), and its code exists - the panel is not proven |
| `plans/fire-water-and-spacing-2026-10-05.md` | FINAL plan (its own banner), and its code exists - not proven |
| `plans/sprinkler-layout-2026-10-06.md` | FINAL plan (its own banner), and its code exists - the panel is not proven |
| `plans/companion-model-dashboard-2026-11-01.md` | Active - built well past phase 1; its own table holds each row's state |
| `plans/revit-sitting-2026-11-14.md` | Active |
| `plans/windows-setup-2026-11-16.md` | Active - built 2026-11-16, and the releases from v0.2.0 carry the Setup, unsigned |
| `plans/claude-code-plugin-2026-11-27.md` | Yes on 2026-11-28 ([D-210](../decisions/D-210.md)); part 1 built - `tools/build-plugin.py` and its folder; published on the `plugin-release` branch as 0.4.0 (2026-12-01) and 0.5.0 (2026-12-04) |
| `handover/repair-round-2026-12-26.md` | Active |
| `plans/draft-proving-2026-12-15.md` | Overtaken in part; kept until its lines have a home |

---

## What this page deliberately does not cover

- **Whether anything above is a good idea.** It counts what is open, not what is worth doing.
- **Anything with no register.** If a piece of work is in nobody's list, it is in no row here
  either, and that is a gap in the registers rather than in this page.
- **The archive.** `docs/handover-archive/` is finished work kept on purpose and is never a
  balance.

