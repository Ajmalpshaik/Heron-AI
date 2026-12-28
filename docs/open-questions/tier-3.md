# Open questions — Tier 3

> One section of [the register](../OPEN-QUESTIONS.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every section's place in it, are on that page.** What is
> written for this section goes in this file. [`tools/register-text.py`](../../tools/register-text.py)
> reads it back into the register for every tool that reads the register, so it is seen exactly
> as it was seen there. Written by [`tools/split-register.py`](../../tools/split-register.py).

## Tier 3 — Needed soon

### ✅ Q-53 — What checks the licence of knowledge Heron imports, before Heron's users redistribute it? → **A gate that reads the files** *(asked and answered 2026-09-09)*

Found by reading [`K-Dense-AI/scientific-agent-skills`](https://github.com/K-Dense-AI/scientific-agent-skills)
at file level ([31 research](../31-research.md)), and it is not hypothetical — it is a live
example of the failure.

**Its README says the project is MIT and that you may *"modify, distribute, and use freely."* Four of
its 163 skills carry `© 2025 Anthropic, PBC. All rights reserved.`** A fifth is MIT under a different
copyright holder. Nothing on the landing page says so; only listing the licence files does. **Their own
skill scanner checks security and never looks at a licence.**

**Heron is walking into the same position.** [17](../17-open-source-and-distribution.md) publishes Heron
under Apache 2.0 ([D-08](../DECISIONS.md)); [09](../09-skills-and-fragments.md) plans **community packages**,
which [Golden Rule 19](../14-golden-rules.md) already names as a source Heron reads. So Heron will import
knowledge somebody else wrote, and Heron's users will redistribute what Heron ships.

**At the time this was asked, none of Heron's tools mentioned a licence.** `check-metadata.py` checks headers,
`check-structure.py` checks boundaries, `check-docs.py` checks claims. Nothing checks what an imported
package permits.

**Three shapes:**

1. **A declared field.** A package manifest names its licence, and `check-metadata.py` refuses one that
   does not — the same shape as the header rule that already works. Cheapest, and it trusts the
   declaration.
2. **A gate with an allow-list.** Only licences compatible with Apache 2.0 may be imported, checked by
   a tool. Stronger, and it needs a list somebody maintains.
3. **Nothing, and say so.** Imports are the user's responsibility, stated plainly in
   [17](../17-open-source-and-distribution.md) rather than left unsaid.

**What is not in doubt:** [Golden Rule 12](../14-golden-rules.md) already stops Heron publishing private
knowledge automatically. Nothing yet stops Heron *carrying* somebody else's knowledge under a licence
its users cannot honour, and the difference between those two is the whole question.

**Answer: A GATE, AND ITS ONE RULE IS READ THE FILES — 2026-09-09. See
[D-66](../DECISIONS.md).** [`tools/check-licence.py`](../../tools/check-licence.py), exits 1 on a finding.

**The rule comes straight from the failure.** Nobody lied: the top-level claim and the file-level truth
were different, and only listing the files showed it. So the tool walks every file of every fragment and
skill, finds the markers **in the content**, and compares them with what the unit declared. It keeps
**unmarked** apart from **clean** — *"no evidence of a problem"* and *"evidence of no problem"* are
different findings, and merging them is the tool that project already has.

**Today: 370 units, all clean, exit 0.** Which on its own proves nothing — so
[`tests/test_licence_check.py`](../../tests/test_licence_check.py) rebuilds the exact failure and checks
each marker is caught: a reservation of rights nested under a folder declaring `source: OFFICIAL`, an
incompatible name, a compatible one, and Heron's own copyright. **A licence checker that has only ever
seen a clean library is a plausible zero ([D-52](../DECISIONS.md)) wearing a gate's clothes.**

**It also locks a false positive.** The first pattern matched `rule.GetCriterion(c) as
PrimarySizeCriterion` and reported that fragment as somebody else's work. `(c)` now counts only next to
a year — **a licence tool that cries wolf is a tool somebody turns off**, and this one would have been
turned off over a cast.


---

### ✅ Q-52 — Should the composition graph become a third retrieval stream? → **No. Measured.** *(asked and answered 2026-09-09)*

Found by reading [`rohitg00/agentmemory`](https://github.com/rohitg00/agentmemory) at file level
([31 research](../31-research.md)). It fuses **three** streams — BM25, vector and a graph —
by weighted RRF at `RRF_K = 60`. [`heron_retrieve.py`](../../brain/heron_retrieve.py) fuses **two**, at the
same constant, chosen independently. [`heron_graph.py`](../../brain/heron_graph.py) exists and is not one
of them; its only production caller is [`check-gaps.py`](../../tools/check-gaps.py).

**The obvious repair is probably wrong, and that is why this is a question.** agentmemory's graph stream
expands *entities found in the query* — a recall widener, closer to Heron's keyword route than to
anything else. Heron's graph answers a different question: `composes_into` / `composes_from`, derived
from the contracts, *A provides what B needs*.

**That is a composition graph, not an entity graph.** Fusing it into retrieval mixes *"which fragment
answers this request"* with *"which fragment goes next to that one"*, and a strong helper could outrank
the fragment that actually answers — `set-selection` beating the filter whose output it selects.

**Three shapes:**

1. **Leave it.** Retrieval answers one question and the graph answers another, and keeping them apart
   is why neither is confused today.
2. **A third fused stream**, weighted low, so composition settles near-ties and cannot overturn a
   clearly better match — which is exactly the reasoning already written into
   [`heron_retrieve.py`](../../brain/heron_retrieve.py)'s status nudge.
3. **A second answer, not a fused one:** the best match is returned, and *what composes with it* is
   returned beside it, labelled. No ranking is touched and the modeller gets the next step named.

**This one can be measured rather than argued.** [`measure-routes.py`](../../tools/measure-routes.py) gives
the before, and [D-39](../DECISIONS.md) already requires a disagreement to be analysed rather than
counted.

**AND SOMEBODY HAS MEASURED IT — added 2026-09-09 from
[`garrytan/gbrain`](https://github.com/garrytan/gbrain)** ([31 research](../31-research.md)),
which the owner named the same day. It reports **+31.4 points P@5 from the graph stream** over its own
graph-disabled variant and over vector-only RAG, on a 240-page corpus.

**It also changes which comparison this question should have been making.** The caution above is about
`agentmemory`'s graph, which widens recall by expanding *entities in the query*. **gbrain's edges are
derived from references already in the content, deterministically, with no model call** — which is
[D-40](../DECISIONS.md) word for word, and what [`heron_graph.py`](../../brain/heron_graph.py) already does
from the contracts. **The closer analogue is the one reporting the large lift.**

**What does not transfer is the number.** Their corpus is prose about people and companies, where an
edge is a cross-reference between documents. Heron's is fragments, where an edge means *this one's
output fits that one's input*. **Take the direction as evidence and the magnitude as nothing.** Shape 2
or 3 above is now the more likely answer, and it is still a measurement to run rather than a decision to
take on somebody else's corpus.

**Answer — measured on 2026-09-09 with [`tools/measure-graph.py`](../../tools/measure-graph.py). It is
NO for shape 2, and the measurement does not touch shape 3.**

The answer key is each fragment's own `semantic-identity` — 360 questions whose right answer is known
because nobody wrote it to make retrieval look good. Four query shapes, three degraded on purpose,
because a graph can only help where the answer is **not** already first.

| shape | P@1 today | P@1 with the graph | |
|---|---|---|---|
| `exact` | **95.6%** | 94.4% | −1.1 |
| `no-first` | **93.1%** | 92.2% | −0.8 |
| `content` | **90.4%** | 89.0% | −1.4 |
| `half` | **70.8%** | 69.2% | −1.7 |

**Six settings were tried and all six lost** — weights 0.05, 0.10 and 0.30 against 1, 3 and 5 seeds.
The gentlest costs 1.1 points of P@1; the strongest costs 14. **P@5 never improved at any setting**, so
the graph did not even widen recall, which is the one thing it was supposed to be good at.

**And the reason is in the graph, not in the fusion:**

> neighbours per fragment: **median 50, worst 230**, and none at all for 68 of them.

**gbrain's graph is sparse and Heron's is dense.** A page mentions three people; a fragment providing
`IList<Element>` composes with every fragment that needs one — most of the library. So *"the neighbours
of the best hit"* is not a signal here, it is a large slice of the library added as competitors. **That
is what does not transfer, and it is a property of the corpus rather than of the idea.**

**Two honest limits on this number.** The vector route ran on the `lexical` backend, not the trained
one — which makes the baseline *weaker*, so a stronger baseline can only make the graph's job harder,
and the conclusion is robust in the direction that matters. And the answer key is easy: a real modeller
never types a fragment's declared sentence. **Both point the same way.** A re-run on the owner's PC now
costs about fifteen seconds.

**Shape 3 is untouched and still open as an idea** — returning *what composes with the best match*,
labelled, beside the answer rather than fused into the ranking. Nothing measured here bears on it,
because it changes no ranking. If it is ever wanted it is a separate question, not this one.

---

### ✅ Q-51 — What guards the path from retrieval to context, on the day Heron indexes text it did not write? → **Stamp it. Provenance, not scanning** *(asked 2026-09-09, answered 2026-09-20)*

Found by reading [`ruvnet/ruflo`](https://github.com/ruvnet/ruflo) at file level
([31 research](../31-research.md)). Its `agentdb-retrieval-guard.ts` scans every chunk
coming back from vector search **before** it is assembled into a prompt, and reports 93–100% undefended
attack success against poisoned memory entries.

**Heron already enforces [Golden Rule 19](../14-golden-rules.md) where it counts, and that half is done.**
Risk comes from the operation registry inside the add-in, never from the request — no text arriving on
the pipe can raise Heron's permission level.

**The half not yet faced.** Rule 19 governs what text may *authorise*; it says nothing about the text
itself travelling upward. Heron makes no model calls ([D-01](../DECISIONS.md), [D-58](../DECISIONS.md)), so
Heron cannot be injected — **Heron is the carrier**. [`heron_context.py`](../../brain/heron_context.py)
assembles parts, stamps each with `source`, and hands them to the host.

Today that is safe for a reason with an expiry date: **every source is Heron's own** — the request, the
fragment library, its tests, the API surface. The exception is already written into the part list:

```python
STANDARD = "standard"        # the clauses cited - source does not exist yet
```

**That source is exactly what the RAG work creates** — project standards, specifications, family
descriptions, imported packages. Retrieval becoming useful and Heron carrying text it did not write are
the same event, so the guard belongs in the design of the index rather than bolted on after it.

**Three shapes, and they are not equivalent:**

1. **Mark, do not scan.** Every part already carries `source`; a part from an indexed document is
   labelled untrusted and the host decides. Cheapest, honest, and it puts the judgement where
   [D-01](../DECISIONS.md) already puts the model.
2. **Scan and flag.** Heron screens retrieved text and annotates what looks like an instruction. Needs a
   pattern library Heron would have to own and keep current.
3. **Scan and refuse.** Strict mode. A false positive silently drops the clause a modeller needed, which
   is the plausible-zero failure this repository legislates against.

**One detail worth keeping whatever is chosen**, because it is not obvious: ruflo **flags oversized
chunks rather than truncating them** — truncating lets an attacker pad a payload past the scanner's own
window.

**What is not in doubt:** a retrieved clause is data. The question is only whether Heron says so, and to
whom.

**NOT NOW — and there is now a tripwire that says when. Owner's call, 2026-09-09.**

**The guard stays unbuilt, deliberately.** Every part Heron carries today comes from a source Heron
wrote: the caller's own request, the fragment library, its test cases, the executor's import list. A
scanner written against no corpus is a scanner written against a guess — and the same day supplied the
evidence rather than the opinion, when [`Q-52`](../OPEN-QUESTIONS.md)'s +31.4 from somebody else's corpus
lost at all six settings against Heron's own.

**What was built instead is [`tests/test_carried_sources.py`](../../tests/test_carried_sources.py)** — a
tripwire, not a guard. It asserts that **every part, on every path, at every depth, has a source that is
one of Heron's own labels or a file inside this repository.** 2,160 parts checked; all of them Heron's.

**It fires the day that stops being true**, and its failure message says so in as many words: *this is
probably not a bug, it is Q-51 becoming live — decide the guard now, with the index rather than after
it.* It also watches the two places the change would show first: the `STANDARDS` path still refusing for
want of a clause store, and `heron_context.py` still carrying the countdown comment
`STANDARD = "standard"  # the clauses cited - source does not exist yet`.

**Checked against what it will actually meet**, rather than assumed: a QCS clause reference, an imported
community package, a specification PDF on the user's disk, and text read out of a Revit model are all
classified **foreign**; the request, the capability, a fragment and the import list are all classified
**Heron's**. Eight of eight. **A tripwire that cannot trip is decoration.**

**It reads no part's body and looks for no pattern in one.** It cannot tell a safe clause from a hostile
one and does not pretend to. It answers one question — *is Heron still only carrying its own words?* —
which is the question whose answer changing is what makes this one urgent.

**So this question stays open on purpose**, and it is no longer something anybody has to remember.

**ANSWERED 2026-09-20 by the owner: shape 1, mark and do not scan.**

Every part carrying text Heron did not write is **stamped with its source**, and Heron **attributes
rather than asserts** - *"the supplier's datasheet says yes"*, never a bare *"yes"*. **No chunk scanner
is built.**

**The owner was given the drawing-office form of it and chose on that:** a stamp is
**FOR INFORMATION ONLY - NOT FOR CONSTRUCTION**. You still read the sheet; you know what it is and
whose it is. The worked example was a supplier datasheet whose own small print claims QCS approval,
asked back later as fact.

**Half of this already exists** - `heron_context.py` stamps each part with `source` - so what is owed
is the ATTRIBUTION half: the rule that a part stamped as somebody else's may not be spoken in Heron's
own voice. Shapes 2 and 3 are refused, not deferred.

---

### ✅ Q-54 — Is the cloud-embedding opt-in worth building, or is it a switch nobody will turn on? → **Build it, and split by CONTENT TYPE rather than by scope** *(asked 2026-09-10, answered 2026-09-20)*

**Carried in as `Q-D` from `docs/work-notes/plans/rag/03-working-note.md` §5 when that note was
retired.** It was the note's only home and a work note is deleted at the end of its life, so it comes
here rather than going with it.

[D-24](../DECISIONS.md) already says **local by default, cloud opt-in per scope** — and
[Q-11](tier-2.md#-q-11--local-or-cloud-embeddings) is where that was settled. **This is the sharper question
that survived it:** there is **no opt-in path and no per-scope setting**, so the choice D-24 describes
cannot currently be made at all. That is `R-30`.

Given [D-26](../DECISIONS.md) allows project content in the cloud, the opt-in may be worth building — or
it may be a switch with no user.

*Cheapest honest answer if unsure:* leave it unbuilt and **record that decision**, rather than building
a switch nobody turns on. An unbuilt setting that is written down is cheaper than a built one that is
not used, and either is better than a specification promising a choice the code cannot offer.

**ANSWERED 2026-09-20 by the owner - and the answer changes the SHAPE of the question.**

[D-24](../DECISIONS.md) frames the opt-in **per scope**. The owner's rule is **per content type**, and he
asked for the earlier position to be changed outright: *"in our previous decision also we need to
change - it was never give anything cloud."*

| | Cloud |
|---|---|
| **Documents** - PDFs, specs, standards, **and client project documents** | **May go.** Asked specifically about client tender documents and consultant drawing sets and he said yes, all of them |
| **Revit models, families, model data** | **Never leave the PC** |

**Two things he asked while deciding, answered at the time and recorded because the answers bound the
decision:**

**"More context means better answers and no hallucination - am I right?"** Half right, and the
counter-example is in this repository: [row 114](../FRAGMENT-ISSUES.md) is Heron telling him **twice**
there was no condensate drain in a model holding **63** such elements, with full model access. More
RELEVANT context reduces hallucination. It does not remove it, and more is not automatically better -
which is why retrieval takes the top ~20 and re-ranks rather than sending everything.

**"It will not go to GitHub - am I right?"** **Correct, and verified against `.gitignore` rather than
asserted.** Three layers: the store lives in `%APPDATA%\Heron\knowledge`, outside the repository;
the databases are ignored; and the SOURCE documents are blocked by extension - `*.pdf`, `*.docx`,
`*.xlsx`. The file's own comment says why it is permanent: *"A fork propagates and GitHub caches, so
this one is permanent if it happens once."*

**What he accepted as the cost:** everything in means the superseded revision goes in too, and Heron
will answer from it confidently. He was told this plainly before answering.

---

### ✅ Q-55 — May an INGEST read another scope? → **Yes — and it must carry the PRACTICE, not only the count** *(asked 2026-09-11, answered 2026-09-20)*

**Carried in as `Q-E` from `docs/work-notes/plans/rag/03-working-note.md` §5 when that note was
retired.**

[docs/20 §4](../20-knowledge-trust-and-conflict.md) asks for conflict detection **at write time** as well
as read time, with a good reason: resolving a conflict once, at ingest, is far cheaper than resolving
it on every query, and it stops the knowledge base accumulating contradictions in the first place.

**It cannot be built without answering a contractual question first.** At read time the crossing is
already authorised — a host asked one question of two named scopes, and `librarian()` opens each on its
own. **At write time nothing has been asked of anybody.** Finding a conflict at ingest means reading
ANOTHER scope while writing into this one, and [D-33](../DECISIONS.md) makes cross-scope a **contractual**
matter rather than a technical one.

*Worth saying out loud:* the read-time version already crosses, and deliberately keeps that crossing to
**a number and a clause number, never a clause**. A write-time version could hold to the same limit.
Whether it may happen at all is still the owner's call.

**ANSWERED 2026-09-20 by the owner - and he asked for MORE than this question offered.**

The question offered the read-time limit: **a number and a clause number, never a clause.** The owner
declined that ceiling. He wants Heron to **remind him with the actual prior practice, by project**:

> *"In Project A you used 700mm ceiling void. Do you want the same here?"*

So an INGEST **may** read another scope, and the crossing **carries the practice**, not only the count.
His words: *"it need to remember to me - in project one we did like this, so do you need to do like
that. AI need to tell me and remind me."*

**One reservation, put to him at the time and recorded rather than resolved:** this is safe because it
is HIM - he worked on both projects and already knows both, so Heron is reminding him of his own work.
**The day a second person uses Heron**, someone could be shown a client's practice having never worked
for that client. **Revisit on the first multi-user install**, not before.

---

### ✅ Q-56 — What actually contains a new agent while it runs? → **Nothing more than today — and the word "sandbox" goes** *(asked 2026-09-14, answered 2026-09-20)*

`HERON-AHR-SBX-016`'s row asks it to run a newly built agent "in isolation — never against a live
model, never able to write production knowledge". What is built runs the agent as ordinary Python **in
the supervising process**, and every rule it enforces goes through the `world` object it hands over.

**An agent that cooperates is held. An agent that does not is not held at all** — it can call `open()`,
import the bridge, reach into globals, or delete files, and nothing in the module is in its way. The
review that found this put it plainly: only agents that voluntarily route access through `world.write()`
or `world.revit()` are restricted.

That is most of the value and none of the guarantee. The accident — a new agent reaching for Revit
because nobody told it not to — is contained, recorded and reported, and that is what a first run
usually produces. A *hostile* or badly broken agent is not contained, and the word "sandbox" implies it
is.

**The question is which of these Heron is buying**, because they are different pieces of work:

| | |
|---|---|
| **Watch, and record what it tried** | what exists. Cheap, useful, honest if it says so |
| **Contain it** | a separate process with its ambient capabilities removed — no filesystem it was not given, no network, no imports it was not handed — and a real timeout, since the same subprocess is also the only way to stop a runaway agent |

**Why it is not just built:** an OS-isolated runner is a component in its own right, it has to work on
Windows where the modeller is, and half-doing it inside this module would leave something that *looks*
finished. [Golden Rule 11](../14-golden-rules.md) — untested code never touches a live model — is the rail
that matters most here, and it holds today because `write.enabled` is `false` and nothing generated has
ever run near a model.

*Cheapest honest answer if unsure:* say so in the module and the register row — **"watched, not
contained"** — and leave the subprocess until an agent is actually being generated by
`HERON-AHR-BLD-004`. The gap is written at the top of `brain/heron_sandbox.py` either way.

**ANSWERED 2026-09-20 by the owner: the cheapest honest answer, which this question itself proposed.**

**Watch, and record what it tried.** What exists stays; **no subprocess isolation is built.** It holds
only agents that cooperate, and that is exactly the honest accident a first run usually produces.

**And the word goes.** *"Sandbox"* must be replaced with **"watched, not contained"** in the module and
in the `HERON-AHR-SBX-016` register row. The owner chose the option whose whole point is that the name
stops promising what the code does not do - so the rename is the deliverable here, not a tidy-up.

---

### ✅ Q-50 — Should a preview select the elements it is about to change? → **Yes, both sets, capped at 500** *(asked and answered 2026-09-09)*

Found by reading [`affaan-m/ECC`](https://github.com/affaan-m/ECC) at file level
([31 research](../31-research.md)). Its `plan-canvas` skill opens a plan **in the human's
browser** so they can point at the element they mean instead of describing it, and its own reason is
that *"move this, change that"* is easier pointed at than typed.

**For a modeller the browser is the wrong canvas and the right one is already open.** Heron's preview
today is a sentence — *"would move 34 ducts up 200 mm in Tower-A, skipping 6."* Everything needed to
show it instead is already in memory: [`RevitWrite.cs`](../../revit/Heron.Revit.Addin/RevitWrite.cs) holds
`preview.Ids` and `preview.Skipped` when the preview is offered, and
[`set-selection`](../../brain/fragments/set-selection/) already exists.

**The second half is the better half.** Selecting the *skipped* set shows what Heron decided not to
touch — which is `Q-46` answered by showing rather than by wording, and no sentence carries it as well
as thirty highlighted ducts.

**Why it is a question and not a fix.** Three reasons, and each is a real objection:

1. It changes a **confirmation path**, and [Golden Rule 9](../14-golden-rules.md) says that path is gated
   in code, not improved on initiative.
2. Changing the selection **destroys the selection the modeller had**, which on a busy day is the thing
   they spent two minutes building. It may need to be offered rather than done.
3. A preview that highlights 4,000 elements is not a preview, it is a mess. There is a count above which
   showing is worse than telling, and nobody has said what it is.

**A second half arrived the same day**, from the index at
[31 research](../31-research.md): the **"approve with changes"** pattern — *"modifying
tool input before execution… the reference design for safe-by-default harnesses that don't simply block
or permit."*

**Heron's approval is binary on purpose**, and that stays: the token is minted for one preview, a
non-matching token is refused, and the set is re-counted against the live model before anything moves.
**But binary is about the token, not about the conversation.** A modeller who says *"yes, but 150 not
200"* starts the whole request again today. The Heron-shaped version is not executing something
modified — it is **taking the correction and producing a new preview at once**, guarantee intact. That
is a better question than "should the preview select things", and it may be the same answer.

**Answer: YES — 2026-09-09. See [D-60](../DECISIONS.md).** The owner: *"yes I think it's good."* Asked
where showing stops being better than telling, he set the number himself: **500**.

**The three objections are answered one at a time, because each was real.**

**1. [Golden Rule 9](../14-golden-rules.md) is not touched, and that is a fact about what changes rather
than a promise.** The confirmation path is the token: minted for one preview, refused when it does not
match, and the set re-counted against the live model before anything moves. **Selecting elements writes
nothing and mints nothing.** It changes what the modeller can see while deciding, which is the one thing
Rule 9 was never guarding. A preview that highlights and a preview that does not must accept and refuse
exactly the same tokens, and that is testable rather than asserted.

**2. The modeller's own selection is saved first and put back.** Nobody said this; it is the safe
default and it is recorded here as such so it can be overruled. A selection built over two minutes on a
busy federated model is work, and destroying it to show a preview trades one annoyance for a worse one.
So the current selection is captured before the preview highlights anything and restored when the
preview is declined or expires. **Accepting is the one case where it is not restored** — after a change
lands, the elements that changed are what the modeller wants selected.

**3. 500, and above it Heron tells instead of shows.** Roughly one busy MEP level. Above the cap the
preview stays the sentence it is today and says why: *"4,120 elements — too many to highlight."*
**The cap is a setting with 500 as its default**, not a constant, because the number that is a mess on a
laptop on site is not the number that is a mess on a workstation.

**Both sets are selected, and the skipped one is the half that earns this.** *"Would move 34 ducts up
200 mm in Tower-A, skipping 6"* — the 6 are the sentence nobody reads carefully. Thirty highlighted
ducts and six in a second colour is `Q-46` answered by showing instead of by wording. The cap applies to
each set on its own: a job that skips 4 out of 4,120 can still show the 4.

**The "approve with changes" half stays open, and stays out of this decision.** Taking *"yes, but 150
not 200"* and producing a new preview at once is a better question than this one and it is a different
change — the guarantee holds only because the token is minted fresh, so it is a new preview, never a
modified execution. It is not part of D-60 and it is not answered here.


---

### ✅ Q-49 — Should Heron's gates run automatically, or stay checks a person remembers? → **YES, as a hook in a skill** *(asked and answered 2026-09-09)*

Found by reading [`affaan-m/ECC`](https://github.com/affaan-m/ECC) at file level
([31 research](../31-research.md)). Its `hooks/hooks.json` registers **PreToolUse** hooks
that run before a tool does and can refuse it. **Heron has no `.claude/settings.json` and no hooks of
any kind.**

Heron holds the rules — `check-structure.py` refuses `Autodesk.Revit` outside `revit/`,
`check-metadata.py` refuses a file without a header, `check-docs.py` refuses a broken link — but every
one of them runs **only when a person types it**. This repository has already paid for that once: four
binding rules were described as proposals in `README.md` for eight days
([32 §4](../32-master-architecture-reconciliation.md)) because nothing checked the sentence on the day it
went stale.

**What is not in doubt:** the rules are right and they are cheap. What is in doubt is whether the
enforcement belongs to Heron at all — hooks are a **host** mechanism, and [D-01](../DECISIONS.md) gives the
host orchestration. A `.claude/settings.json` in this repository is a convenience for whoever develops
Heron; it is not part of what a modeller installs, and it must never be confused with one.

**Three shapes:**

1. **Nothing.** The gates are run before a push, and the discipline holds because the person is careful.
   It has held for 34 commits.
2. **A pre-commit hook**, which is git's and belongs to the repository rather than to any agent.
3. **A `.claude/settings.json` PreToolUse hook**, which is the host's and only helps whoever uses that
   host.
4. **The hook declared in a skill's own frontmatter** — found on 2026-09-09 in
   [`garrytan/gstack`](https://github.com/garrytan/gstack) ([31 research](../31-research.md)),
   whose `careful`, `freeze` and `guard` skills each carry their `PreToolUse` entry inline. **The guard
   installs with the capability**, so the two cannot drift apart, and
   [`.claude/skills/`](../../.claude/skills/) already exists here. This is the best of the four.

**If the answer is yes, three traps come with it**, each of which silently turns a hook into
decoration. All three are quoted from `freeze/bin/check-freeze.sh`, which learned them the hard way:

- **The decision must be nested under `hookSpecificOutput`.** *"Claude Code ignores a top-level
  `permissionDecision`, which silently no-ops the block."*
- **A hook that dies is read as permission.** *"Any unexpected non-zero death… would otherwise exit with
  no decision JSON, which Claude Code treats as non-blocking — the edit proceeds."* Their fix is an
  `EXIT` trap that emits a deny.
- **Polarity is a decision.** *"freeze is a DENY-tier hook, so an unreadable payload DENIES (fail
  closed)… **a boundary that fails open is not a boundary**."* Their `careful` is ask-tier and fails the
  other way, deliberately.

**Answer — the owner, 2026-09-09: *"yes add the hooks"*.** Shape 4, which was the recommendation.

**Built as [`.claude/skills/heron-guard/`](../../.claude/skills/heron-guard/SKILL.md)** — one hook, one
rule: the Revit vendor namespace outside `revit/` is **refused at the moment the edit is proposed**,
rather than when somebody remembers the sweep.

**One rule and not five, deliberately.** Not metadata headers, not links, not counts. **A hook with
false positives is a hook somebody turns off**, and then the boundary is gone along with the noise.
`check-structure.py` still runs the full sweep and still owns everything else it checks.

**All three traps honoured, and each is asserted in
[`tests/test_heron_guard.py`](../../tests/test_heron_guard.py):** the decision is nested under
`hookSpecificOutput`; **a crash denies** rather than being read as permission; the polarity is deny-tier
and fails closed. **Plus a fourth thing gstack also ships and the question did not name** — `HERON_GUARD=off`,
because a fail-closed hook that cannot be turned off is one bad edit from a repository nobody can work
in.

**Two adaptations rather than a copy** ([D-25](../DECISIONS.md)): it is **Python, not bash**, because Heron
is developed on Windows where a bash hook would simply not run; and the pattern is **built from parts**,
because `check-structure.py` greps file text and would otherwise fail the hook for containing the string
it exists to forbid — which is exactly how a docstring in `heron_context.py` broke the same rule the
same day.

**And it is for developing Heron. It is not part of what a modeller installs** — hooks are the host's
mechanism, [D-01](../DECISIONS.md) gives the host orchestration, and nothing in it reaches a model, a
fragment, or a user.

**2026-09-23 — the wiring moved from shape 4 to shape 3, and the answer stands.** A hook declared in a
skill's frontmatter is registered only when the skill is invoked, so the guard ran only in sessions that
had loaded `heron-guard` — proven on 2026-09-22, when the script refused a forbidden edit piped into it
by hand and the same edit made through the editor in a normal session went through. It is wired from a
committed [`.claude/settings.json`](../../.claude/settings.json) now, which every session reads, and the
skill declares no hook so it runs once. *Yes, the gates run automatically* is unchanged; only where the
hook is declared did.

---

### ✅ Q-48 — Should a fragment that READS look inside loaded links? → **Yes, when the modeller asks for it** *(asked and answered 2026-09-09)*

[`tools/check-revit-gate.py`](../../tools/check-revit-gate.py) asked question 8 of the fourteen — *are
linked documents handled correctly?* — of all 360 fragments. **62 of them collect from the host document,
declare a reading risk, and say nothing about links anywhere.**

**This is the one finding on that list that is about what a modeller sees rather than about code.** In
Qatar MEP work a model is federated as a matter of course: the architecture is a link, the structure is
a link, and frequently the MEP a coordinator is checking is a link too. A fragment that collects only
the host returns a **confident smaller number**, and nothing in the answer says a link was skipped.
[`HANDOVER.md`](../HANDOVER.md) has already hit this from the other side while proving — some cases have to
be **drawn in the host** because the model's content is linked.

**The 45 fragments that WRITE are correctly excluded and that is an API fact, not a judgement.** A
linked element belongs to another document and cannot be changed through this one; you would have to
open the linked file. So a writer collecting the host only is not under-reaching in the way a reader is.

**Why it is a question and not a fix.** Three answers, and they are genuinely different products:

1. **Per fragment.** Each declares whether it reads links. Honest, and it is 62 edits plus a rule for
   every fragment written afterwards.
2. **A platform rule.** Reading spans loaded links by default, and a fragment opts out. One decision,
   but it changes what **every existing recorded proof measured** — a count taken on the host is not the
   count the same fragment would return afterwards, so [D-30](../DECISIONS.md) fingerprints would be
   answering a different question than the one they were signed for.
3. **The caller chooses**, as an input the way [D-54](../DECISIONS.md) made a view an input. Most flexible,
   and it adds a need to 62 contracts.

**What is NOT in doubt:** an answer that silently omits linked elements is the plausible-zero failure
this repository already legislates against — the same shape as `FILTER_ELEMENTS_BY_CATEGORY` reporting
`unresolvedLevel` so a broken lookup cannot read as a clean count. Whatever is decided, **the answer has
to say whether links were included.**

`python tools/check-revit-gate.py --list links` names the 62.

**Independent evidence arrived on 2026-09-09**, from
[`tirth8205/code-review-graph`](https://github.com/tirth8205/code-review-graph) read at file level
([31 research](../31-research.md)). Its `uncertainty.py` exists because *"a bare
`result_count: 0` is ambiguous — it can mean **this graph cannot see that relationship**."* Same failure,
different industry, and they reached it with no knowledge of Heron. A fragment that collects the host
and stays silent about links is that sentence exactly.

**Answer: THE MODELLER DECIDES, JOB BY JOB — 2026-09-09. See [D-59](../DECISIONS.md).** Reading 3,
in the owner's own words: *"modeller will decide and he know if need to check from linked model or this
model, they know."*

**That rejects reading 2 for the reason the question already gave.** A platform rule that spans links by
default would change what every recorded proof measured — a count taken on the host is not the count the
same fragment returns afterwards — so every [D-30](../DECISIONS.md) fingerprint would be answering a
question it was never signed for. Nothing is re-proved to add a feature.

**And it rejects reading 1, which is the less obvious half.** Per-fragment declaration is honest but it
takes the choice away from the person who has the model open. The same fragment is wanted both ways on
different days: *how many ducts on Level 2* is a host question when the modeller is checking their own
work and a federated one when they are checking a coordination issue. A fragment that decided once
cannot serve both, and the modeller would have to know which of two fragments to ask for — which is
exactly the knowledge [09](../09-skills-and-fragments.md) exists to stop them needing.

**So it arrives as an input, the way [D-54](../DECISIONS.md) made a view an input.** Two fields, and the
second is not optional:

| Field | Where | What it is |
|---|---|---|
| `includeLinks` | `needs`, `source: request` | The modeller's call. **Absent means host only** — the behaviour every existing proof measured |
| `linksSearched` | `provides` | How many linked documents were actually read. **0 with `includeLinks` set means "you asked, none are loaded"**, which is [D-52](../DECISIONS.md)'s rule again |

**The second field is the part that answers the question's own warning.** *"Whatever is decided, the
answer has to say whether links were included."* A boolean echo of the input would not say it — it would
repeat what was asked for, not what happened. A count says both.


---

### ✅ Q-47 — There are two capability-gap paths and only one of them can ever fire → **Wire it up, for the missing case only** *(asked and answered 2026-09-09)*

[`tools/check-reachable.py`](../../tools/check-reachable.py) found it, and the shape is `Q-43`'s exactly:
**`heron_capability.want()` is called from two tests and from no production code.**

It is the only writer of the `capabilities_wanted` table. Its own docstring says what that costs:

> This is what turns *"we have no fragment for that"* from a **silence** into a **finding**.

So the table is always empty, and `heron_capability.gaps(store)` can only ever return what its caller
passes in `required=`.

**The live path is a different one, and it works.** `heron_brain.catalogue()` computes gaps from the
**skills' own declared `missing` capabilities**, never from `capabilities_wanted`. That is what
`heron_capabilities` reports and what `tests/test_brain_reachable.py` checks, and it is sound —
this entry originally suspected that test of passing for the wrong reason, and it does not.

**So the question is which path is the real one.** Two mechanisms answer *"what does somebody need
that nobody provides"*, one derived from skills and one stored on request. [D-40](../DECISIONS.md) is the
rule they are measured against: *an edge is derived before it is stored; store one only when it cannot
be computed from an artifact on demand.* A skill's requirement is computable and is computed. A
**request** for something no skill declares is not computable from any artifact — which is the case
`want()` exists for, and the one that never happens because nothing calls it.

Three ways out, and they are genuinely different:

1. **Wire `want()` up** — a lookup that resolves to nothing records what was asked for. That makes the
   stored half real, and makes `heron_gaps`'s *"things Heron could not do"* answerable from wants as
   well as from failures.
2. **Delete it** — accept that the derived path is the whole answer and stop carrying a table nothing
   fills. Cheapest, and it loses the case above.
3. **Leave it** — and then it should be written down as deliberate, the way the Workflow Engine's
   is in [`HANDOVER.md`](../HANDOVER.md), so the next tool that finds it does not raise it again.

**Answer: WIRE IT UP, AND ONLY FOR THE CASE THAT IS GENUINELY MISSING — 2026-09-09. See
[D-63](../DECISIONS.md).** Reading 1, at `heron_brain.resolve()`.

**[D-40](../DECISIONS.md) points at it rather than away.** A skill's requirement is computable and is
computed. A request for a capability **no artifact declares** cannot be derived by any pass over the
library, because it is not in the library — only somebody asking reveals it. That is the case `want()`
exists for.

**The distinction that makes this one line and not a judgement call was already in that function:**

| What `resolve()` found | Recorded? |
|---|---|
| A provider exists, this release is not on its list | **No** |
| Nobody provides it at all | **Yes** |

**The first row is the important half.** A version wall is not a missing capability. Recording it would
put something on the gap report **that already exists**, and Agent HR would commission a fragment to
build it twice — precisely the failure `heron_gaps.py` was corrected for, where the loudest error in the
trail is the executor behaving correctly.

**What is recorded is Heron's own capability name, never the user's sentence.** And a failed *lookup* is
still not recorded: it has no capability name, only words, and putting a sentence in that column would
make it a different table wearing the same name.


---

### ✅ Q-44 — Should the brain record its own answers in the audit trail? → **Yes, in its own file** *(asked and answered 2026-09-09)*

**The trail only knows what reached Revit.** `HeronAudit` is C# in the add-in, so a request answered
entirely by the brain — `heron_resolve`, `heron_lookup`, `heron_capabilities` — leaves **no record at
all**. [`tools/measure-routes.py`](../../tools/measure-routes.py) can therefore report the STRUCTURAL route
share (the library asked its own phrasings) and never the LIVE one (what people actually typed), which
is the only half that says anything about real use.

[19 §7](../19-context-and-cost.md) asks for exactly this and names where it should go:

> written into the same audit log rather than a separate telemetry system — one append-only record,
> many readers.

**Why it is a question.** That file is written by C# in the add-in and would then also be written by
Python in the MCP server — **two processes appending to one file that is deliberately never pruned**
([`HeronAudit`](../../platform/Heron.Core/HeronAudit.cs)). Interleaved writes, a partial line, and a
reader that must survive both are a design, not a patch. The alternatives are a second file the readers
join (two homes for one fact) or nothing (and the LIVE half stays unmeasurable for ever).

[Golden Rule 14](../14-golden-rules.md) — *every important autonomous operation must be auditable* — points
at doing it. Deciding **which fragment answers a request** is not a small operation.

**Answer: YES, AND THE ANSWER WAS ALREADY IN THE READER — 2026-09-09. See [D-62](../DECISIONS.md).**

**One file per writer, in one directory, merged at read time.** `heron_gaps.read()` globs the audit
directory for `audit-*.jsonl`, skips a bad line rather than dying on it, and **sorts every entry by
`at`**. It has always merged files and does not care how many there are or who wrote them.
`audit-brain-YYYYMM.jsonl` matches that glob, so **nothing downstream changed** — not the reader, not
[`heron-backup.py`](../../tools/heron-backup.py), not `heron_validate.py`, and not one line of C#.

**That is not the "second file the readers join" the question warned about.** There is one home, the
directory. Two files are how two processes write into it with no shared lock, which is the problem that
made this a question rather than a patch.

**What is never written there: the user's sentence.** The live route share needs the route and whether
it resolved. It does not need the words, and this file is append-only and never pruned
([12 §5](../12-security-and-permissions.md)). The wording lives in the utterance cache instead — a local store,
a different lifetime, and one a person can delete without losing the trail.

**A refusal is recorded as `ok: false` with its reason**, because a trail holding only the successes
makes a capability nobody provides look like one nobody asked for — and that is exactly the line the
Capability Gap Agent reads.

**It cannot break a request.** `_audit()` returns a no-op if the module will not import, and `record()`
returns False rather than raising when there is nowhere to write — which on Linux with no `APPDATA` is
every call. A logger that can break the request it was only supposed to describe has the priority
backwards.

**It does not claim `HERON-MCP-LOG-010`.** That row says *keyed by Workflow ID*, and every line goes out
with an empty `workflow`. [D-58](../DECISIONS.md)'s precedent, in the same words.


---

### ✅ Q-45 — Do the Model Router and Fallback belong in Heron at all? → **The degraded rule stays, the routing goes** *(asked and answered 2026-09-09)*

[19 §3](../19-context-and-cost.md) and [19 §4](../19-context-and-cost.md) specify a Model Router (task →
model class) and a Fallback (provider unreachable → route elsewhere, and **mark the result degraded**).
Neither exists.

[D-58](../DECISIONS.md) has just established that **Heron makes no model calls** — [D-01](../DECISIONS.md)
puts every one of them in the host, and `heron_embed` runs locally with no tokens and no cost. On that
reasoning a router here would route nothing.

**But not all of it is the host's.** *"Mark the result degraded, so it never counts as evidence toward
promotion"* is a **trust** rule, and trust is Heron's ([24](../24-trust-model.md), [D-30](../DECISIONS.md)).
`HERON-KRN-MAV-017` in [28](../28-agent-registry.md) carries exactly that clause.

So the question is a split, not a yes or no: **does Heron keep the degraded-result rule and hand the
routing to the host, or do both sections retire?** Answering it decides whether two specified
components get built or struck — and leaving it open is how a specification quietly accumulates
sections nobody will ever implement.

**Answer: THE SPLIT — 2026-09-09. See [D-65](../DECISIONS.md).** Routing goes to the host, the
degraded-result rule stays with Heron.

**The kept clause is not a leftover; it is the only one of the three that was ever Heron's.** Choosing a
model class and re-routing round a dead provider are operational choices about a resource Heron does not
hold. *"Never counts as evidence toward promotion"* is a statement about **what may be believed**, and
belief is what [24](../24-trust-model.md) and [D-30](../DECISIONS.md) govern. `HERON-KRN-MAV-017` keeps that
clause and loses the rest.

**Why a degraded run cannot promote anything.** [D-30](../DECISIONS.md) needs a positive case, a negative
case, a named model and a staleness fingerprint. A result produced after a provider fell over is missing
the one thing a proof is for — the guarantee that what ran is what was meant to run. Promoting on it
would make the lifecycle decorative, which is the same sentence [`heron_search.py`](../../brain/heron_search.py)
uses about running a DRAFT fragment off an exact word match.

**[19 §3–§4](../19-context-and-cost.md) are marked as the host's rather than struck.** A reader who finds
a section missing re-specifies it. A specification that quietly loses a section teaches nothing; one
that says who owns it teaches the boundary — [D-58](../DECISIONS.md)'s lesson, on a second row.


---

### ✅ Q-46 — Is "reports nothing it turned down" a defect class or a design spread? → **A rule, fired only on the empty answer** *(asked and answered 2026-09-09)*

[`tools/check-revit-gate.py`](../../tools/check-revit-gate.py) asks question 14 of the fourteen — *is
rollback/error reporting clear?* — and **143 of 360 fragments name nothing they refused, skipped or
could not resolve.**

[D-52](../DECISIONS.md) is the rule it is measured against: *a count of what was turned down is not a count
of what was found.* And the library's own best fragments treat it as load-bearing —
`FILTER_ELEMENTS_BY_CATEGORY` reports `unresolvedLevel` precisely so a broken level lookup reads as
*"12 found, 12 with no level"* instead of as a plausible zero.

**143 was too many to be a defect list and too many to dismiss**, so the rule was looked for in the
library's own practice rather than reasoned about — and it is there, clearly:

| | reports a refusal | silent |
|---|---|---|
| a fragment that **WRITES** | **172** | 30 |
| a fragment that **READS** | 45 | **113** |

**85% against 28%.** The norm exists and it is not uniform: naming what you refused is already what a
writing fragment does. Reading is where the silence lives, and reading is where the plausible zero does
too.

**So the question was narrowed to the shape [D-52](../DECISIONS.md) is actually about — a fragment that
GOES LOOKING and can DROP something on the way — and it is now 59.** One that counts a list it was
handed cannot skip anything, however silent it is.

**A worked example from those 59, and it is not hypothetical.** `filter-elements-by-type` returns
`found: 0` when its exemplar has no type, and **nothing in the answer separates that from "there are
none of this type."** That is exactly why `FILTER_ELEMENTS_BY_CATEGORY` reports `unresolvedLevel` — so
a broken lookup reads as *"12 found, 12 with no level"* rather than as a plausible zero. One fragment in
the library already solved this; 59 have not.

**What is left to decide is the rule, not the list:** must every fragment that collects and drops name
what it dropped, and does that become a validator rule the way the contract's shape is
([`heron_fragment.py`](../../brain/heron_fragment.py)), or guidance? A validator rule means 59 edits and
every future fragment held to it.

`python tools/check-revit-gate.py --list reporting` names them.

**A cheaper answer arrived on 2026-09-09**, from
[`tirth8205/code-review-graph`](https://github.com/tirth8205/code-review-graph) read at file level
([31 research](../31-research.md)). The reason to hesitate here is cost — every fragment
naming what it turned down makes every answer longer. **They measured it the other way round:**

> One short sentence on the empty case is therefore a **token saving, not a cost**: it replaces a
> multi-thousand-token fallback search with roughly thirty tokens of honesty.

And three choices make that hold, all three available here:

1. **Attach the marker only when the result is empty** — so *"every response that carries results stays
   byte-identical to before."* Nothing already working gets longer.
2. **Hard-cap it.** Honesty with a ceiling cannot grow into a paragraph.
3. **Keep the blind-spot list as data, not conditionals**, and delete an entry when the gap closes —
   which is [D-54](../DECISIONS.md) built into the structure instead of relied on as a discipline.

**So the choice above may not be "59 edits or guidance".** A third shape exists: one rule that fires
only on the empty case, capped, applied once.

**Answer: A RULE, AND THE THIRD SHAPE — 2026-09-09. See [D-64](../DECISIONS.md).** Not 59 hand
edits and not guidance.

**The dropped-count is a declared output**, and *that one exists* is the rule — never that a particular
word does. `unresolvedLevel`, `skipped`, `refused` all satisfy it, because what was dropped varies by
fragment. A rule about the word would be a naming convention wearing a correctness rule's clothes.

**The marker rides only on the empty answer**, so every answer that carries results stays byte-identical
to today. Nothing that already works gets longer, which is what made the cost objection dissolve rather
than be traded off. **Capped**, so honesty cannot grow into a paragraph.

**It is checked today and validated later, and that order is deliberate.**
[`check-revit-gate.py`](../../tools/check-revit-gate.py)'s question 14 now reads the **contract** as well
as the code — declare a dropped-count in `provides` and it passes even where the code reads silent. The
59 are a checked worklist and every fragment written afterwards meets the same question on the same run.
Putting it in [`heron_fragment.validate()`](../../brain/heron_fragment.py) today would make 59 fragments
invalid and fail every gate in the repository on a library that is not broken. **`validate()` is where
it moves once the 59 are cleared, and moving it is how the worklist is declared finished.**


---

### ✅ Q-43 — What may be written into the utterance cache, and by what? → **Only a run that came back** *(asked and answered 2026-09-09)*

**Found by building, not by reading.** [`tools/measure-routes.py`](../../tools/measure-routes.py) parses
the tree for real calls to `heron_search.remember()` — the only function that writes the utterance
cache — and finds exactly one, in [`tests/test_search.py`](../../tests/test_search.py). **No production
code calls it.** Not `ask()`, not `find()`, not any MCP tool.

So route 2 can never fire for a real user. The cache is built, tested, indexed, and permanently empty.

That matters because of where the specification puts it. [19 §5](../19-context-and-cost.md) makes it
**step 1** of the pipeline that must run before any model is invoked, and [19 §6](../19-context-and-cost.md)
calls it *"the one that pays for itself faster than any of the others"*.

**Why this is a question and not a patch.** The obvious wiring — have `find()` call `remember()` with
whatever it just returned — is the dangerous one:

| | |
|---|---|
| A keyword answer is a **candidate**, not a decision | `heron_search.py` says so in its own words: *"a candidate, never a decision"* |
| Caching it makes the guess **permanent** | the next identical wording returns by route 2 and **never searches at all** |
| The wrong answer then looks like the fast answer | which is the confident-wrong-retrieval failure [05 §4](../05-heron-brain.md) built the keyword layer to avoid |

**So the real question is what counts as confirmed.** Candidates, none of them obviously right:

1. **The fragment actually ran and returned a result.** Strongest evidence, and it only exists after
   execution — so nothing is cached for a request that was merely resolved.
2. **The user accepted the candidate** — but [D-01](../DECISIONS.md) puts that conversation in the host,
   which does not call back into the brain today.
3. **The identity route resolved it** — safe, and worthless: those already answer in one lookup, so
   caching them saves nothing.

**Also unanswered: what invalidates it.** [19 §6](../19-context-and-cost.md) names `SkillCreated`,
`FragmentApproved` and project change. `recall()` already deletes a row whose fragment has vanished,
which is the *deleted* case only — a fragment that is **edited** keeps its id and its stale cache entry.

**Answer: A COMPLETED RUN, AND NOTHING ELSE — 2026-09-09. See [D-61](../DECISIONS.md).** Candidate 1,
and the other two fail on their own terms rather than on preference: **the user accepted it** is a rule
nothing can evaluate, because [D-01](../DECISIONS.md) puts that conversation in the host and the host does
not call back; **the identity route resolved it** is safe and worthless, because those already answer in
one lookup.

**The decision is in the signature, not in this paragraph.** `remember(store, text, fragment_id,
evidence)`, and **`evidence` has no default**. A default would make the safe call and the dangerous call
look identical at the call site, and the dangerous one is what somebody reaches for while wiring this up
in a hurry. Anything but `RAN` raises `NotEvidence`. Six values were tried in
[`tests/test_search.py`](../../tests/test_search.py) — `keywords`, `hybrid`, `identity`, `cache`, `None`,
`""` — and none of them wrote a row.

**Staleness is answered with [D-30](../DECISIONS.md)'s own hash rather than a second mechanism.** The row
carries the fragment's `fingerprint()` from the moment it was written, and `index()` calls
`forget_stale()`. Re-indexing is when Heron re-reads the files, so re-indexing is when a row written
against the old bytes dies. A cached wording and a recorded proof go out of date for the same reason and
must not be able to disagree about when. The check is deliberately **not** in `recall()`: route 2 is the
fast route, and hashing implementation files on it would spend the saving it exists to make.

**The cache is still empty, and the reason changed.** The evidence only exists after a run, a run
happens in the add-in, and **no workflow id crosses the seam into the brain** — so nothing can join a
wording to a run that succeeded. [`measure-routes.py`](../../tools/measure-routes.py) was corrected in the
same change per [D-54](../DECISIONS.md): it used to say *"where remember() should be called from is a real
decision"*, and that decision is now made. **One seam remains and it is named.**


---

### 🟡 Q-16 — Which existing repositories are imported first?

`AJ-Tools`, `PyRevit-Tools`, `AEB-Tools` — which are in scope for the first knowledge import, and roughly
how many tools/fragments do they hold?

Note: some are private and may contain client-specific work. Anything imported must be reviewed before it
can reach a public repository.

→ [10 §5](../10-memory-and-knowledge.md)

**Answer: all of them, as reference — and none of them is imported. See [D-25](../DECISIONS.md).**
Ajmal, 2026-08-28: *"use them as a reference only ... In our Heron AI, it should be written completely
from scratch ... study each and every line, word by word, and create it as a new file."*

This answers a different question than the one asked, and the difference matters: there is **no import
pipeline to build**, and the duplicate detection an import would have needed largely goes with it. The
question of *which first* dissolves — reading is cheap and carries no risk; only re-authoring costs
anything, and that is decided one capability at a time.

The confidentiality note above is resolved by the same decision rather than by review: nothing is copied,
so no client-specific content can arrive by being carried across.

**Answer:**

---

### 🟡 Q-17 — Interface language

English only, or does Heron need to understand instructions in other languages used on site?

**Answer: Heron's own wording is English; understanding the user is not Heron's job at all. See
[D-34](../DECISIONS.md).**

Two questions here, not one. Asked the first, Ajmal chose **English only for now** — and declined the
*"built ready for Arabic"* option, so no translation scaffolding is written either. The cost of adding it
later is a pass over every user-facing message, and that is the accepted price rather than a hidden one.

**The second half answers itself.** Heron never interprets language: that happens in the host before
Heron is called ([D-01](../DECISIONS.md)). A request in Arabic, in mixed Arabic and English, or dictated
roughly, already works. So Heron builds no phrase list and no parser for near-misses — that would be a
worse copy of something the host already does, needing maintenance forever.

A **site word that means a Revit word** is a third thing and is not a language problem: it is knowledge,
it belongs in the knowledge store, and Phase 2 owns it. Meanwhile an unfamiliar term is a **question**,
never a quiet reinterpretation — [D-33](../DECISIONS.md).

**Measured 2026-11-26, and nothing was built.** A list of the modeller's own short forms was tried, read
before the search. It added each recorded long form after his words: the owner's *VCD*, *AHU* and *FCU*
from his approved site words. On `lexical` it lost. His 79 fell from 34 first to 30, and the questions
handed a change rose from 7 to 10. A long form names the equipment, so it pulls the cards named after
that equipment above the generic action card. The numbers, the variant tried and the follow-ups not
tried are in [`brain/retrieval-history.md`](../../brain/retrieval-history.md), section *2026-11-26 —
short forms added to a request before the search*. This leaves D-34 as it stands: a site word is still
knowledge for the modeller's own store, and how such knowledge should reach the search is still open.

---

### 🟡 Q-18 — Can community packages contain executable code?

Installing a package means running third-party code inside Revit, inside the user's project. Signing,
source allowlist, version pinning — or declarative skills/fragments only, no executables?

Now a real security question rather than a hypothetical one, since anyone can publish.

→ [06 §10](../06-heron-platform.md)

**Answer: yes, code is allowed — and an unapproved fragment is REFUSED, not warned about. See
[D-35](../DECISIONS.md).** Ajmal chose *"yes, but only after review and approval"*.

Under [D-28](../DECISIONS.md) a fragment is C# compiled and run inside Revit, so a shared fragment is
executable code by construction — this was never a hypothetical.

**The decision is written around the way that choice fails, not around the way it works.** A gate that
depends on somebody remembering to look decays: submissions outpace reading, a backlog forms, and
*approved* quietly comes to mean *nobody objected*. That is the option he rejected, reached by drift. So
there is **no warning dialog** — a warning hands the decision to the person least able to judge it and
most likely to click through. Unapproved does not run.

**Approval and proof are the same gate**, which is what makes the reviewer's job finite: the record
required is the one [D-30](../DECISIONS.md) already demands, and a submission without a negative case is
returned rather than reviewed.

**One thing must be built now:** the fragment format carries an approval record from its first version.
Retrofitting provenance into a format already in use touches every file.

---

### 🟡 Q-20 — What is the v1 definition of done?

*Recommendation:* "select all ducts" and "move them 200 mm up" working end-to-end, on one Revit version,
with undo, audit log and a preview — and nothing else.

→ [ROADMAP.md](../ROADMAP.md)

**Answer: v1 ships with both — it answers questions AND can change the model. See
[D-32](../DECISIONS.md).** Asked which job he wanted first, Ajmal chose **answering questions about the
model**. Asked whether v1 must also change things, he answered **"it must change things too"**.

Those are not in conflict: **first-to-use and finished are different things.** Answering questions is the
daily work and the half already proven, so it is what gets used first — but a Heron that cannot change
anything is a report tool, not the product.

So the recommendation above stands after all, widened: v1 is select-and-move *plus* the questions. Writing
stays **off by default** ([D-19](../DECISIONS.md)), which is about the setting a user turns on, not about
whether the capability ships.

**Recorded as read-only first and reversed within the hour** — see D-32, where the reversal is kept in
view rather than tidied away.

---

### ✅ Q-59 — Are `EXPORT_MODEL_TO_IFC` and `EXPORT_VIEWS_TO_DWG` PUBLISH, so that they need the Publish switch? → **Both PUBLISH** *(found 2026-09-19, asked and answered 2026-09-28)*

**Two fragments write a file out of the model and declare `risk: MODIFY`:**
[`export-model-to-ifc`](../../brain/fragments/export-model-to-ifc/fragment.yaml) and
[`export-views-to-dwg`](../../brain/fragments/export-views-to-dwg/fragment.yaml). Every other export in the
library declares `PUBLISH`.

**Since [D-106](../DECISIONS.md) that difference decides which switch guards them.** A `PUBLISH` fragment
needs the owner's Publish switch as well as Changes; a `MODIFY` one needs Changes alone. So with Changes on,
a chat can export IFC or DWG with Publish off - and a batch walking the library alphabetically can reach
both, which is the one thing the batch guard exists to prevent for `export-*`.
[`tests/test_admin_publish.py`](../../tests/test_admin_publish.py) names the two, so a third cannot join
them unnoticed.

**Found in [FRAGMENT-ISSUES section 6](../fragment-issues/section-6.md) on 2026-09-19**, which said *"one of
the two is mis-declared"* - comparing `export-model-to-ifc` (`MODIFY`) with `export-model-to-nwc`
(`PUBLISH`), neither of which changes the model - and that the question was owed here. It was never
written until now. [Row 5b-254](../FRAGMENT-ISSUES.md) records it again.

**Both sides.** `MODIFY` reads as *changes the model*, and neither fragment does. `PUBLISH` is what
[docs/12 §1](../12-security-and-permissions.md) calls *leaves the machine - export*, and it is what the
Publish switch now covers. Nothing written anywhere argues for `MODIFY`. **Recommendation: declare both
`PUBLISH`** - one line in each card, and both are DRAFT, so no proof moves. Not done in D-106's change,
because which level an operation carries is the owner's decision, not a tidy-up. **Ajmal resolves it.**

**Answer: BOTH `PUBLISH` — 2026-09-28. See [D-107](../DECISIONS.md).** The owner: *"make both exports
PUBLISH for Q-59"*. One line in each card, and both were DRAFT, so no proof moved. Every export in the
library now needs the Publish switch as well as Changes, no batch reaches either of them, and
[`tests/test_admin_publish.py`](../../tests/test_admin_publish.py) names no exception any more.

---

### ✅ Q-92 — When a proof was taken on another Heron add-in build or another Revit build, should a change from that fragment still be kept, or refused until it is proved again? → **Kept, and said - shape 1** *(found 2026-11-16, asked and answered 2026-11-16)*

**What happened.** A proof now records which add-in and which Revit build it was taken on - `built_on:`,
beside the fingerprint ([`heron_fragment.py`](../../brain/heron_fragment.py) `BUILT_ON_FIELDS`). When
either moves, the proof is **stale for that build**: `heron_validate.py draft` says so, and `revit_read`,
`revit_show` and `revit_change` add one line under the answer. It came from idea #10 of the research note on
[Ajmalpshaik/Heron-AI#877](https://github.com/Ajmalpshaik/Heron-AI/pull/877).

**What it does not do.** [D-117](../decisions/D-117.md) refuses to keep a change from a fragment whose proof
no longer describes its CODE - the fingerprint, read from the card alone. A proof on another build is
**not** refused there: it is a flag. Every proof signed before 2026-11-16 records no build and is NOT
RECORDED, so today nothing changes for any of them.

**The question, in a modeller's words: after Heron's add-in is updated, should a tool proved on the old
add-in still change the model from a chat?**

1. **Yes - say it, do not refuse,** as it now does. **Cost:** a change is kept on a build nobody proved it
   on; the line under the answer is all that says so.
2. **No - refuse a kept change until it is proved again on the new build.** **Cost:** every add-in
   update stops every proven change that recorded a build until each is re-proved - a new build hashes
   differently even when nothing it runs moved.
3. **Refuse only when Revit's build moved, flag when only the add-in did.** **Cost:** two rules to
   explain, and an add-in change that does matter is only flagged.

**Nothing is recommended.** Shape 1 is what is built. Shape 2 is what D-30's *"a proof can go stale"* reads
as at its strictest; how often the add-in is rebuilt decides what it would cost.

**Answer: shape 1 - said under the answer, never refused. See [D-174](../DECISIONS.md).** Ajmal PS,
2026-11-16, in conversation: *"Keep it a flag, accept Q-92 shape 1"*. D-117's refusal stays on the
fingerprint alone.

---

### ✅ Q-93 — Checking a folder of models overnight: in the modeller's Revit one model at a time, or a separate Revit for each model? → **Shape 1, in the one Revit Heron is connected to; opening read-only is a read** *(new, 2026-11-17, answered 2026-11-19)*

**Where it comes from.** Item 7 of the build order in [research note 51](../31-research.md),
which the owner asked to be built one by one: *"many models overnight, read only - one report at the end"*.
Checking each item against Heron before building it found two things the build cannot decide alone.

**What Heron has today.** A QA checklist runs on the model in front ([D-152](../decisions/D-152.md)). The
only tool that opens other files in the background is `UPGRADE_FAMILY_FILES` - PROVEN, and **PUBLISH**,
because it saves what it opens. A fragment that runs too long is stopped by its run clock
([D-129](../decisions/D-129.md)), and an open of a large model is one long Revit call no check can
interrupt. Every document a job opens is watched by the run guard.

**The question, in a modeller's words: when Heron checks every model in a folder overnight, where should
it open them?**

1. **In your Revit, one model at a time** - opened in the background, detached, no worksets opened, read,
   closed without saving; the chat sends one model per call and writes one report at the end.
   **Cost:** your Revit is busy for the whole run; a dialog a model raises on opening stops that model;
   one very large model can outlast the run clock. Smaller to build: the background open is a mechanism
   Heron already has proven, and every safety rule stays as it is.
2. **A separate Revit for each model**, started by a small supervisor program that keeps going after a
   crash and resumes after a restart. **Cost:** a large build - a program that starts Revit with nobody at
   the keyboard, answers or refuses its dialogs, and kills it if it hangs; a Revit licence in use per
   model while it runs; and an unsigned Heron add-in makes Revit ask *Load or not* at every start, which
   stops an unattended run until signing is settled ([Q-77](tier-2.md)).
3. **Not built yet** - run the checklist on each model by hand, as today.

**And under shapes 1 and 2, one more:** opening another project file changes no model and saves nothing.
Is that a **read** - allowed with Changes off - or does it need Publish, as the family upgrade does?

**Recommended: shape 1, with opening read-only counted as a read** - the smaller build, on a mechanism
already proven, nothing saved anywhere. The owner decides; nothing is built until then.

**Tracked as GitHub issue [#1038](https://github.com/Ajmalpshaik/Heron-AI/issues/1038) since 2026-11-19** - the owner answers there.

**Held for a discussion, 2026-11-17.** The owner, in conversation: *"7 i have detaild explanation this we
will do it later we need to discus abouth this"*. He has a fuller plan of his own; this question waits for
it, and nothing is built or proposed for item 7 until that discussion.

**Answer: shape 1, and opening a model read-only is a read. See [D-181](../DECISIONS.md).** Ajmal PS,
2026-11-19, in conversation, written on [#1038](https://github.com/Ajmalpshaik/Heron-AI/issues/1038):

1. **Where the models open: in the one Revit the modeller connected Heron to, one model at a time** - his
   words: *"in one Revit because I have to connect the Heron on that Revit ... which Revit I given to AI, in
   that Revit"*. Never a second Revit started for it.
2. **Opening a model read-only, reading it and closing it without saving counts as a read**, so it is allowed
   with Changes off. Publish is not needed, because nothing is saved anywhere.

**Nothing is built by this answer.** The overnight folder check - research note 51's item 7 - is a later build
job of its own, started only when the owner asks for it. These two answers are what that build starts from;
whether his fuller plan of 2026-11-17 adds to them is his to say when it starts.

---

### ✅ Q-94 — Heron's usage counter: does it keep the question you typed, or only a count against the clause it answered from? → **Only the clause and a count** *(found 2026-09-12, carried here 2026-11-20, answered 2026-11-20)*

**Where it comes from.** [D-70](../decisions/D-70.md) settled, on the owner's yes of 2026-09-12, that Heron
keeps a **counter** of how often each standard clause answers a question - a clause id and a count, per
scope, deletable, never sent - so that ranking can learn which clauses are used. Its own section *What this
does NOT settle* says the rest: *"Keeping the sentences a person typed is a materially different thing from
keeping a tally against a clause number ... storing the question text needs its own answer."* The question
was written down in the work note `work-notes/plans/next-steps-2026-09-12.md` (B1) and never put to the
owner; it moved here when that note was retired on 2026-11-20 (WN-22, issue
[#1007](https://github.com/Ajmalpshaik/Heron-AI/issues/1007)), because a question must never live only in a
work note. Nothing is built either way: the counter itself is R-16 and R-25 of
[`rag/01-requirements.md`](../work-notes/plans/rag/01-requirements.md), tracked as WN-12 of
[#1006](https://github.com/Ajmalpshaik/Heron-AI/issues/1006).

**The question, in a modeller's words: when you ask Heron about a standard, should it remember only that
clause 5.3 was used once more, or also the words you typed?**

1. **Only the clause and a count** - what D-70 already covers. **Cost:** Heron can learn which clauses are
   used, but never which questions led to them, so a wrong answer cannot be traced back to how it was asked.
2. **The clause, the count and the question text,** on this PC only, deleted with the counter, never sent.
   **Cost:** the sentences you type - which can name a project, a client or a room - are kept on disk.

**Nothing is recommended.** Shape 1 is what D-70 covers; shape 2 is new, and it is the half with the privacy
consequence. Whoever builds R-25 stores the clause id and the count until this is answered.

**Answer:** shape 1 - only the clause and its counts; the question's words are never kept. The owner's
words, 2026-11-20, answering question 1 on pull request [#1096](https://github.com/Ajmalpshaik/Heron-AI/pull/1096):
*"yes to all four on the usage counter, build it"* - the fourth of the four, as the pull request put it, was
*"Your question's words are not stored - only the clause and the counts"*. Recorded as [D-191](../decisions/D-191.md) item 4 and built in
pull request [#1135](https://github.com/Ajmalpshaik/Heron-AI/pull/1135). The answer was written here on
2026-11-21, when this question was found still reading open.

**Done 2026-12-03 (WN-39, issue [#1009](https://github.com/Ajmalpshaik/Heron-AI/issues/1009))** - the answer above, then overtaken: [D-205](../decisions/D-205.md) (2026-11-26) removed the usage counter entirely.

---

### ✅ Q-95 — The cloud index for documents: which service makes it, and does the switch stay off until you turn it on? *(asked 2026-11-20 on pull request #1096, carried here 2026-11-21)*

**Tracked as GitHub issue [#1009](https://github.com/Ajmalpshaik/Heron-AI/issues/1009) since 2026-11-21** - the owner answers there.

**Where it comes from.** Q-54, above in this file,
was answered *"build it, and split by content type"*, and [D-82](../decisions/D-82.md) records the line:
documents may go to the cloud, Revit models, families and model data never leave the PC. That is R-30 of
[`rag/01-requirements.md`](../work-notes/plans/rag/01-requirements.md), tracked as WN-13 of issue
[#1006](https://github.com/Ajmalpshaik/Heron-AI/issues/1006). **It is not built, on purpose**: no decision
names the service a document would be sent to, and none says in so many words that the switch is off until
you turn it on. Both were asked on pull request
[#1096](https://github.com/Ajmalpshaik/Heron-AI/pull/1096) (its question 2), which merged unanswered, so
the question comes here rather than living only in a merged pull request.

**The question, in a modeller's words: when Heron may send a document's text to the cloud to index it, which
service does that - and is it switched off until you switch it on yourself?**

1. **Which service.** It needs an account and a key on your PC, and it is your choice - Heron does not pick
   one for you. Nothing is sent anywhere until it is named.
2. **Off until you switch it on**, and the switch says in plain words *"your document text is sent to
   <service> to be indexed - your Revit models never are."* **Recommended: yes** - it is what D-24 kept
   (local is the default) and what D-82 keeps.

**Nothing is built until both are answered.** Until then every document is indexed on this PC only, as
today.

**Answer:** name no service; documents stay indexed on this PC only, and the cloud switch is not built. The owner's
words, 2026-12-03, accepting as written the recommendations on issue
[#1009](https://github.com/Ajmalpshaik/Heron-AI/issues/1009#issuecomment-7381538972) and
[#1006](https://github.com/Ajmalpshaik/Heron-AI/issues/1006#issuecomment-7381552312): *"Keep the switch off by
default: yes. Do not name a service yet. Keep indexing every document on this PC, as it works today. Name a service
only if local search proves too slow on a real document set."* Recorded as [D-239](../decisions/D-239.md) item 1 by
session B15. R-30 (WN-13) stays unbuilt, on purpose.

---

### ✅ Q-96 — Adding a document to Heron's knowledge from the chat, in one step: build it? *(asked 2026-11-20 on pull request #1096, carried here 2026-11-21)*

**Tracked as GitHub issue [#1009](https://github.com/Ajmalpshaik/Heron-AI/issues/1009) since 2026-11-21** - the owner answers there.

**Where it comes from.** R-90 of [`rag/01-requirements.md`](../work-notes/plans/rag/01-requirements.md)
says adding a document is **one obvious action**: you never type a path, name a database or choose a
folder. Half of it is built - Heron decides where the store is, and tells you in your words where a
document went (*"for the whole company - on this PC"*, R-89). **The other half is not:** adding a document
is still a typed command with a file path in it, `python brain/heron_ingest.py <file> --scope company`,
and no Heron tool lets the chat do it. That is WN-20 of issue
[#1006](https://github.com/Ajmalpshaik/Heron-AI/issues/1006). It was asked on pull request
[#1096](https://github.com/Ajmalpshaik/Heron-AI/pull/1096) (its question 3), which merged unanswered.

**The question, in a modeller's words: should you be able to say *"add this PDF for the whole company"* in
the chat, and Heron adds it - instead of typing a command?**

**Recommended: yes.** The tool would read only the one file you name, write only Heron's own knowledge store
on this PC, send nothing anywhere and touch nothing in Revit; it would say first, in your words, where the
document goes and that your file is left untouched (R-91), exactly as the typed command does now. **Cost:**
one more tool the chat can call, and it reads a file from your PC - only the one you name, never a search of
your folders.

**Nothing is built until this is answered.** The typed command stays the way in.

**Answer:** yes, build it. The owner's words, 2026-12-03, accepting as written the recommendations on issue
[#1009](https://github.com/Ajmalpshaik/Heron-AI/issues/1009#issuecomment-7381538972) and
[#1006](https://github.com/Ajmalpshaik/Heron-AI/issues/1006#issuecomment-7381552312): *"Yes, build it. It reads
only the one file named. It says first, in plain words, where the document goes (which scope, on this PC), waits
for your OK, then writes only Heron's own store on this PC. It sends nothing anywhere and touches nothing in
Revit."* Recorded as [D-239](../decisions/D-239.md) items 2 to 4 and built by session B15 as the chat tool
`heron_add_document` (`brain/heron_ingest.py` `add_from_chat`; held by `tests/test_knowledge_rules.py` section 8
and `tests/test_mcp_serves.py`). The typed command stays as it was.

---

### 🔵 Q-97 — When one tool has two proving runs waiting, which one should its proof be signed on? *(asked 2026-11-21, row 5b-1978)*

**Tracked as GitHub issue [#1254](https://github.com/Ajmalpshaik/Heron-AI/issues/1254) since 2026-11-21** - the owner answers there.

**Where it comes from.** Heron's batch proving keeps **one** run record and **one** proof draft per tool,
and a signed proof describes one positive-and-negative pair. On 2026-11-21 three tools were found with more
than one run waiting for them - [row 5b-1978](../fragment-issues/row-5b-1978.md) has the files and lines,
read from the repository, nothing run in Revit:

1. **Make sheets** (`CREATE_SHEETS`). Group OZ owes the *sheets from a table* run, written when the tool
   was version 4; Group PE owes the *placeholder sheets* run of version 5, which is the tool as it now
   stands. Whichever is run second replaces the first, and a proof drafted from OZ's run would describe
   code that has changed since.
2. **Extend a roof to meet another roof** (`EXTEND_ROOF_TO_ROOF`). Three job files prove it - Revit 2024
   and Revit 2020 among them.
3. **Line style and family reference planes** (`CREATE_LINE_STYLE`, `SET_FAMILY_PLANE_REFERENCE`, Group OK).
   Each already has an unsigned proof draft on your PC from a run you KEPT on *Column Scratch 1044* on
   2026-11-20. Running the new OK job files replaces those drafts.

**The question, in a modeller's words: for each of these, which run do you want the proof signed on?**

- **Make sheets.** **Recommended:** version 5's placeholder run (PE3) is the proof, because it is the tool
  as it stands; the table run (OZ) is run afterwards as a check of its own and written down in Group OZ,
  not signed.
- **Roof to roof.** **Recommended:** the first proof on the release Group OY names, and each other release
  run with `--release` (which keeps its own record, `extend-roof-to-roof@2020`), never two runs on the same
  release back to back without a draft read between them.
- **Group OK.** **Recommended:** review and sign the drafts already on your PC first
  (`python brain/heron_validate.py review <tool>`); run the new OK job files only if those drafts are gone.

**Nothing is changed until this is answered.** Until then each of these is run one at a time, with the draft
read and signed or set aside before the next run of the same tool.

**Answer:** the run Revit actually checked, for the tool as it stands - run whatever Revit check a tool still needs,
read its draft, then sign it PROVEN, one run of a tool at a time. The owner's words, 2026-11-26, in conversation:
*"if its need to chek the revit chek that and sing make it proven"*. Recorded as [D-204](../decisions/D-204.md) item 2.

---

### 🔵 Q-98 — How should two tools that can never come back empty be proved - Refresh view and Report level elevations? *(asked 2026-11-23, row 5b-1969)*

**Tracked as GitHub issue [#1305](https://github.com/Ajmalpshaik/Heron-AI/issues/1305) since 2026-11-23** - the owner answers there.

**Where it comes from.** D-30 asks every proof for a second leg that comes back empty. Two tools have none
that can be arranged, and nothing to vary either, so D-53 tracking cannot follow them
([row 5b-1969](../fragment-issues/row-5b-1969.md), read from the files, nothing run in Revit):

1. **Refresh view** (`REFRESH_VIEW`). It takes no input, and its one prescribed negative, *a run with no
   screen*, cannot be arranged - the add-in always gives a card a screen.
2. **Report level elevations** (`REPORT_LEVEL_ELEVATIONS`). It always writes a line, even *"this model has no
   levels"*, and its only input is the *includeLinks* switch, so there is nothing for tracking to follow.

**The question, in a modeller's words: for these two, is a by-hand reading beside the proof enough to sign
on - you watch the tag change on screen for Refresh view, and read the storeys line against Manage > Levels
for Report level elevations - or do you want them left unproved until a check can be built?**

- **Recommended:** a by-hand reading is enough for both, written down on the proof with the Revit release and
  the model, because the effect of each is something you can see and no run record could show more.

**Nothing is changed until this is answered.** Until then neither is put in a batch job.

**Answer:** a by-hand reading is enough for both, written on the proof with the Revit release, the model and the
date. The owner's words, 2026-11-26, in conversation: *"Check by hand is enough"*. Recorded as
[D-204](../decisions/D-204.md) item 1.

---

### ✅ Q-99 — Heron's search has no "nothing here covers that" cut-off, and the measurement it was waiting for can no longer be made. Measure it on the built-in search, change what is measured, or drop it? → **Measure it once on the built-in search; it overlapped, so it is dropped** *(asked 2026-11-26, after D-203, answered 2026-12-03)*

**Tracked as GitHub issue [#1474](https://github.com/Ajmalpshaik/Heron-AI/issues/1474) since 2026-11-26** - the owner answers there.

**Where it comes from.** Two requirements of the knowledge search,
[R-56 and R-58](../work-notes/plans/rag/01-requirements.md), want a **confidence floor**: a candidate
with no real claim on the question is dropped rather than ranked last (R-56), and a question nothing in
Heron covers is refused by name rather than answered with a confident shortlist (R-58). R-57, and the third
of R-59's three *nothings*, stand on them. [R-60](../work-notes/plans/rag/01-requirements.md) says the floor
comes from a measurement and from nothing else, and [R-55](../work-notes/plans/rag/01-requirements.md) forbids
moving a threshold to make a result look better. All of them were **blocked on measuring that floor on the
trained model search** - [NEEDS-CHECKING row A15](../needs-checking/group-a.md), carried in as `W-8`.
[D-203](../decisions/D-203.md) removed the trained model on 2026-11-26, so that measurement **cannot be made
any more**: Heron's one search is the built-in one. Read from the files, nothing run:

1. **On the built-in search the questions overlap.** A15 records that at 360 fragments it did not separate a
   BIM question from a question about cats - twelve questions, every column overlapping, *"how do I bake
   sourdough bread"* holding the widest winning gap - and that on the four questions written down it still
   overlaps. Its reasons are structural: the fused score keeps order and drops strength, and the built-in
   search's own description says it is not meaning.
2. **On the trained model the four were apart** (2026-09-24), but A15 already said that was not a floor: two
   questions with no BIM content are an observation, and six of your 79 - jobs nothing in Heron does - scored
   higher than either, so a floor on nearness would have caught a question about cats and not a BIM job
   Heron cannot do.
3. **Until this is answered the search has no floor** - [`brain/heron_retrieve.py`](../../brain/heron_retrieve.py)
   and [`brain/heron_conflict.py`](../../brain/heron_conflict.py) say so where they rank - and A15, R-56 and
   R-58 stay open on a run that no PC can make.

**The question, in a modeller's words: when a modeller asks Heron something it knows nothing about, should
Heron still try to say *"nothing here covers that"* - and if so, measured how?**

- **Measure it on the built-in search.** Write the questions with no BIM content in a file first, ask them
  beside your 79, and record every column (A15's own closing condition). A15's figures say it will most
  likely overlap; R-60 counts that fail as an answer - the floor cannot be had this way.
- **Change what is measured.** Keep R-56 and R-58, but measure something other than nearness on the one
  search - for one, how much of the question the winning card's own words cover - and write the new
  measurement into R-60 before it is run.
- **Drop it.** R-56, R-57, R-58 and R-59's third *nothing* are closed as not built by your decision, A15 is
  closed with them, and Heron keeps what it does today: it ranks, says which search ran, and never refuses
  a question for having no match.
- **Recommended, from what is recorded:** the first, because it is the one A15 already names and needs no
  network - and if it overlaps, as A15's figures say it will, the second or the third is chosen then, with the
  figures in front of you.

**Nothing is changed until this is answered.** Until then A15 stays open, R-56 to R-58 stay blocked, and the
search ranks without a floor, as today. **Not checked:** no question was asked of the search for this entry;
every figure above is A15's, from [`brain/retrieval-history.md`](../../brain/retrieval-history.md).


**Answer:** measure once, then drop it if it overlaps - on 2026-12-03, the owner, in the orchestrator session [session_01XqSwbbbLRrDrYMdyH9WQiX](https://claude.ai/code/session_01XqSwbbbLRrDrYMdyH9WQiX), relayed to [issue #1474](https://github.com/Ajmalpshaik/Heron-AI/issues/1474#issuecomment-7381542178): *"accept every recommendation in the 'Recommendation for Ajmal (Q7)' comment above, as written"* - the recommendation being *"Measure once on the built-in search; if it does not separate BIM questions from off-topic ones, drop the cut-off (close R-56, R-57, R-58 and R-59's third 'nothing' as not built)."* Promoted as [D-222](../decisions/D-222.md). **What was done:** 24 questions with no BIM content were written to [`tests/data/off-topic-questions-2026-12-03.yaml`](../../tests/data/off-topic-questions-2026-12-03.yaml) and committed before they were asked, then asked beside his 79 on the built-in search (760 cards, 623 offerable, no Revit). **None of `Contest`'s four columns separates them** - on nearness 33 of his 77 sit at or below the highest off-topic question; figures in [`brain/retrieval-history.md`](../../brain/retrieval-history.md), 2026-12-03. So the cut-off is dropped: R-56, R-57, R-58 and R-59's third *nothing* are closed as not built in [the requirements](../work-notes/plans/rag/01-requirements.md). Nothing Heron does changes - it had no cut-off before. Docs only; no code, no Revit.

---

### ✅ Q-100 — Every Heron install carries your PC's name, "ajmal-pc", as its client id. Change it to a neutral one, such as "heron-pc"? → **Change it to "heron-pc", in a pull request of its own** *(asked 2026-11-27, in the plugin-directory follow-up, answered 2026-12-03)*

**Tracked as GitHub issue [#1488](https://github.com/Ajmalpshaik/Heron-AI/issues/1488) since 2026-11-27** - the owner answers there.

**Where it comes from.** [`.mcp.json`](../../.mcp.json) sets `HERON_CLIENT_ID` to `"ajmal-pc"` - your PC's
name. It is the [D-22](../DECISIONS.md) lease identity, *one person, one id*. Heron's Setup copies it onto
every modeller's PC: [`platform/Heron.Installer/ClaudeCodeEntry.cs`](../../platform/Heron.Installer/ClaudeCodeEntry.cs)
reads it with `ClientIdIn(...)` (the call that reads `.mcp.json`, near line 257) and `Add` writes it into the
user-scope Claude Code entry (near line 131). So every install sends Revit your PC's name. It does no harm -
the lease is held per Revit, on one PC - but it is your name in somebody else's install, and the
plugin-directory check of 2026-11-26 asked for that value to be neutral. Read from the files, nothing run:

1. **The documented proof commands give the old value.** The job files in [`tools/jobs/`](../../tools/jobs/README.md),
   their README and most NEEDS-CHECKING group files give their commands as `HERON_CLIENT_ID=ajmal-pc python ...`
   (`git grep -l "HERON_CLIENT_ID=ajmal-pc" | wc -l` counts the files; `git grep -l "ajmal-pc"` lists every
   file that names it). With a different value in `.mcp.json`, those commands would be refused the lease while
   your chat holds it (D-22).
2. **Your own install keeps the old value until Setup runs again.** The user-scope entry already on your PC says
   `"ajmal-pc"`; with a new value in the Heron folder, a chat opened in the Heron folder and a chat opened anywhere
   else would send two ids and race for the lease - the exact thing `ClientIdIn`'s own comment says it is there
   to prevent.
3. **Two tests read the value.** [`tests/test_model_hold.py`](../../tests/test_model_hold.py) checks the literal
   `"ajmal-pc"` in `.mcp.json` (near line 569) and sets it itself (near line 194);
   [`tests/test_commands.py`](../../tests/test_commands.py) compares the lease's person with `.mcp.json`'s value
   (near lines 305 to 311).

**The question, in a modeller's words: should every Heron install go on sending your PC's name, or a neutral
name that is the same for everybody?**

- **Change it, in one pull request of its own.** `.mcp.json`, the documented commands, the tests' literal,
  [`.codex/config.toml`](../../.codex/config.toml) and, since 2026-11-28, the Claude Code plugin's
  [`platform/Heron.Plugin/.mcp.json`](../../platform/Heron.Plugin/.mcp.json) (both carry the same value -
  `tests/test_config_and_health.py` fails while one differs, and `tools/build-plugin.py` refuses to build) change together, and then
  Setup is run again on your PC - a PC check, owed after it merges.
- **Leave it.** It stays `"ajmal-pc"`; nothing changes, and every install goes on carrying your PC's name.
- **Recommended:** change it, to a value such as `"heron-pc"`, in its own pull request.

**Nothing is changed until this is answered.** It was not changed in the follow-up that found it, because a
change of the value alone would break the documented commands and race your own install. **Not checked:** no
command was run with another value; nothing was run in Revit or on your PC; whether the comments that quote
`"ajmal-pc"` - in `mcp/client/heron_bridge_client.py`, `revit/Heron.Revit.Addin/HeronKeepGrant.cs` and
[D-141](../decisions/D-141.md) - should change with it was not looked at.


**Answer:** change it to `heron-pc`, one pull request, and Setup run again - on 2026-12-03, the owner, in the orchestrator session [session_01XqSwbbbLRrDrYMdyH9WQiX](https://claude.ai/code/session_01XqSwbbbLRrDrYMdyH9WQiX), relayed to [issue #1488](https://github.com/Ajmalpshaik/Heron-AI/issues/1488#issuecomment-7381542547): *"accept every recommendation in the 'Recommendation for Ajmal (Q7)' comment above, as written"* - the recommendation being *"Change it to `heron-pc`, in one pull request of its own"*, then Setup run again on his PC once, the same day it merges. Promoted as [D-224](../decisions/D-224.md). **What changed:** `.mcp.json`, `platform/Heron.Plugin/.mcp.json` and `.codex/config.toml` send `heron-pc`; the documented commands in `tools/jobs/`, the NEEDS-CHECKING groups, docs 38 and 40 and the PC-proving note say `HERON_CLIENT_ID=heron-pc`; the comments in `heron_bridge_client.py`, `HeronKeepGrant.cs` and doc 25 name both values; [`tests/test_model_hold.py`](../../tests/test_model_hold.py) checks all three files send `heron-pc` and none names a PC (4 checks fail on the old files). Not rewritten: decisions (D-141), register rows, the review ledger and one recorded run result (EZ3), which keep the id of the time. **Owed on your PC:** NEEDS-CHECKING [OA21](../needs-checking/group-oa.md) - run Setup again the day it merges.

---

### ✅ Q-101 — Articles 9 and 12c reach every chat word for word, in developer words, and leave the chat's rules almost no room. Amend them into Revit words, let a chat be given its own wording of them, or leave them? → **Amend them in the Constitution, in Revit words** *(asked 2026-11-28, row 5b-2080, answered 2026-11-28)*

**Tracked as GitHub issue [#1499](https://github.com/Ajmalpshaik/Heron-AI/issues/1499) since 2026-11-28** - the owner answers there.

**Where it comes from.** Every chat that reaches Heron is told `host.chat` before its first tool call -
[`brain/instructions/host.chat.yaml`](../../brain/instructions/host.chat.yaml), with Articles 7, 8, 9, 10, 12,
12a, 12b, 12c, 14 and 27 assembled **word for word** from [`HERON_CONSTITUTION.md`](../../HERON_CONSTITUTION.md);
only their citations are left out (`citations: leave-out`). A copy or a rewording is refused on purpose, in two
places: the copy rule in [`brain/heron_instructions.py`](../../brain/heron_instructions.py) (`validate`, near
line 376) refuses an instruction whose own text shares any eight words in a row with any Article
(`COPY_WINDOW`), and [`tests/test_outcome_line.py`](../../tests/test_outcome_line.py) (near line 2708) checks
that every word of every Article a chat is given arrives, in order. Both rest on the Constitution's own
*Enforcement* section (near line 246): the Articles are assembled from that file *"so there is one source and
no copies to drift"*. Found 2026-11-28 while fixing [row 5b-2080](../fragment-issues/row-5b-2080.md) (issue
[#1497](https://github.com/Ajmalpshaik/Heron-AI/issues/1497)), by a second session reading the whole assembled
text with you. Read from the files; nothing run in Revit.

Three things a modeller's chat is given read in developer words, not Revit words:

1. **Article 9 is about a quarter of the whole**, and it speaks of a `TransactionGroup`, a `PRODUCTION`
   fragment, *"D-126, superseding D-99's exception"*, D-138 and *"a DRAFT's one run"*. In Revit words it says:
   Revit selects what changed and asks Keep or Discard; nothing is kept until Keep; Discard, Esc or closing the
   box takes it back; with *Ask to Keep* off the change is kept at once, as one entry in the undo list. Those
   words are an illustration, not a proposed text - a shorter wording still has to carry every part of the
   Article: the preview's *what will change, how many, what is skipped*, the box's third link that keeps the
   rest of one job unasked, and the publish and DRAFT runs that are still asked.
2. **Article 9's *"the owner's switch for that question"*** reads, to any modeller who is not Heron's owner,
   as somebody else's switch. It is the modeller's own *Ask to Keep*, in Heron's Settings window
   ([D-150](../decisions/D-150.md)). Article 9 also still says *"on the ribbon"* - that is
   [row 5b-1533](../fragment-issues/section-5b-rows-1526-1550.md), open in issue
   [#915](https://github.com/Ajmalpshaik/Heron-AI/issues/915), and yours to amend either way.
3. **Article 12c's *"`ExternalEvent` boundary"*** is a code word a modeller's chat does not need. And the line
   that introduces the Articles, *"Rules you may not violate, from HERON_CONSTITUTION.md:"* (`compose` in
   `brain/heron_instructions.py`, near line 296), names a file in Heron's own folder, which the same
   instructions tell a chat never to read for a Revit job.

**Why it matters now.** Claude Code gives a chat only the first 4,096 characters of a server's instructions
(row 5b-2080). After that row's fix, `python mcp/server/heron_tools.py --sizes` gives `host.chat` as 3,785
characters, and its budget in [`tests/test_tool_sizes.py`](../../tests/test_tool_sizes.py) is the cap less a
300-character margin (`HOST_INSTRUCTIONS_CAP`, `HOST_INSTRUCTIONS_MARGIN`, near lines 91 and 99) - 3,796, so
11 characters are left. The margin is not spare room: off Windows the server puts its no-Revit line in front
(298 characters, row 5b-2080), and [`tests/test_mcp_stdio.py`](../../tests/test_mcp_stdio.py) holds that form to
the cap itself. The ten Articles are 3,041 of the 3,785 and Article 9 alone is 1,005 - measured 2026-11-28 with
`compose("host.chat")` and `_without_citations` in `brain/heron_instructions.py`. So an amendment that makes
any of these Articles longer by more than a few words, or one more sentence of house rules for a chat, fails
that budget on its pull request. Row 5b-1533's own amendment - a few words, with D-150 named - would most
likely not fit either; that was not tried. Shorter Articles in Revit words would read better to a modeller
**and** give room back.

**The question, in a modeller's words: should the rules every chat is given be written in Revit words - and if
so, by changing the Constitution's own words, or by letting a chat be given its own wording of them?**

- **(a) Amend Articles 9 and 12c in `HERON_CONSTITUTION.md`** into words a modeller reads - an amendment, yours
  alone, recorded as a decision with its reasoning (the Constitution's *Amendment* section). The copy rule and
  the word-for-word test stay as they are. **Cost:** Heron's own change agent is given Articles 9 and 12c from
  the same file ([`brain/instructions/agent.modify.yaml`](../../brain/instructions/agent.modify.yaml)), so it is
  given the new words too; and `host.chat`'s own cases (near the end of `host.chat.yaml`, *"Article 9 arrives
  with how revit_change meets it"* and the one after it) look for *"D-126"*, *"the owner's switch for that"*,
  *"D-138"*, *"third link"* and *"one run are still asked"*, so they change with it.
- **(b) A decision that a chat may be given its own wording of an Article**, held to the Article by a test of
  its meaning - which the copy rule and the word-for-word test refuse today. The Constitution's Articles stay as
  written. **Cost:** two wordings of one rule, which is what the *Enforcement* sentence above gives as the
  reason Articles are assembled, so that sentence may need amending too; and a test of meaning has to be
  designed, because what exists checks words.
- **(c) Leave them as they are.** Nothing changes: every chat goes on being given Articles 9 and 12c in
  developer words, and its rules keep the room they have.

No option is recommended here: the session that found this was asked to record the choices, not to pick one.

**Nothing is changed until this is answered.** Until then the Articles are given word for word, as today, and
a change that takes `host.chat` past its budget fails `tests/test_tool_sizes.py`. **Not checked:** no rewording
was written or measured, so how much room (a) or (b) would give back is not known; nothing was run in Revit or
in a real chat for this entry, and whether a modeller's chat actually misreads *"the owner's switch"* was not
tried; the 3,785 and the 11 are the branch that fixes row 5b-2080, measured before it merged - on `main` at
`addd1539`, `host.chat` is still 4,635.

**Answer:** (a), on 2026-11-28 - the owner chose *"Reword the Articles (Recommended)"* in the session [session_01XqSwbd2UYtLBpfWTEdD2hu](https://claude.ai/code/session_01XqSwbd2UYtLBpfWTEdD2hu). [D-211](../decisions/D-211.md) amends Article 9 in plain words - and says *Ask to Keep* is in Heron's Settings (D-150; row 5b-1533) - and Article 12c's *"across an `ExternalEvent` boundary"* becomes *"from an earlier step"*, meaning unchanged. Every chat still gets the Articles word for word, from the one file. The room it freed went to a paragraph on the modeller's scope in `host.chat`.

---

### ✅ Q-102 — Heron's family method colours every family's reference planes by your own standard: outline and centre planes green, all the rest gray. Keep that for every modeller, or make it an option? → **(c) Heron's default, said once at the start of each family; the modeller can say no** *(asked 2026-11-28, from the family method rebuild, answered 2026-12-03)*

**Tracked as GitHub issue [#1516](https://github.com/Ajmalpshaik/Heron-AI/issues/1516) since 2026-11-28** - the owner answers there.

**Where it comes from.** [`brain/skills/family-creation.yaml`](../../brain/skills/family-creation.yaml), the method `heron_method` serves for building a family, carries *"THE OWNER'S STANDING RULE FOR PLANE COLOURS (2026-11-17), every family"* (near line 196 on main `820745f3`): the outline planes (Left, Right, Front, Back, Top, Bottom) and both centre planes stay on *Reference Planes* itself, Revit's default green; every other plane goes on a gray subcategory of it, *Secondary References*, 128,128,128, made once with `CREATE_LINE_STYLE` and applied with `otherPlanesSubcategory` in `SET_FAMILY_PLANE_REFERENCE`, and again after any later step that makes a plane. It ends *"Only where the modeller says otherwise for a family, ask; never drop the rule silently."* The cards carry the same rule in their header comments - [`set-family-plane-reference`](../../brain/fragments/set-family-plane-reference/fragment.yaml) version 2 (*"The owner's standing rule, 2026-11-17: in every family ..."*) and [`create-line-style`](../../brain/fragments/create-line-style/fragment.yaml). It is your office standard, given on 2026-11-17 in your own words, and it applies to every family Heron builds for **every** modeller who uses it.

**Why it is asked now.** On 2026-11-28 you decided Heron gets no glossary of one site's words, because *"this is not for me only, this is for everyone"* (recorded in [row 5b-2076](../fragment-issues/row-5b-2076.md)). This is the same ground: a rule of yours, built into the method everybody gets. [D-27](../decisions/D-27.md) says Heron's defaults are *"defaults, not law"*, because *"one person's preferences cannot be the product's"*, and [Q-22](answered.md) answered *Everyone* for who Heron is for. The method's rebuild on your own family standard (pull request #1503, merged 2026-11-28) keeps this rule word for word, marked as yours, **while your decision is pending**. Found by the session recording the leftovers of 2026-11-28; read from the method and the cards, and nothing run in Revit.

**The question, in a modeller's words: when Heron builds a family for someone else, should its reference planes come out in your green-and-gray colours without being asked?**

- **(a) Keep it for everyone.** Every family Heron builds has the gray *Secondary References* subcategory and your colour split, as today; a modeller whose office wants something else says so, and the method asks. **Cost:** a modeller who has never heard of the rule gets a subcategory and a colour they did not choose, in every family.
- **(b) Make it an option**, on for you and a stated default for the rest - the default itself (on or off) is part of what you decide. **Cost:** somewhere has to hold the choice for each modeller and the method has to read it before it colours the first plane; where Heron keeps such choices was not looked at, and the cards would still hold your rule as their own wording.
- **(c) Something else** - for example, the rule stays but Heron tells the modeller once, at the start, that it is applied.

No option is recommended here: the session that found this was asked to record the choices, not to pick one.

**Nothing is changed until this is answered.** Until then the method keeps your rule for every family, as today. **Not checked:** how other modellers' offices colour reference planes; whether any other method (for example the mass-family one) carries the rule - a search of `brain/skills/` for *Secondary References* found only `family-creation.yaml`; which of #1503's stages would change under each option.


**Answer:** (c), on 2026-12-03 - the owner, in the orchestrator session [session_01XqSwbbbLRrDrYMdyH9WQiX](https://claude.ai/code/session_01XqSwbbbLRrDrYMdyH9WQiX), accepting as written the recommendation on [issue #1516](https://github.com/Ajmalpshaik/Heron-AI/issues/1516#issuecomment-7381543428): *"Q-102: (c) - keep green/gray as Heron's default, say it once at the start, modeller can say no."* Promoted as [D-236](../decisions/D-236.md). **What changed (text only, no C#, no card's status):** `family-creation` Stage 2 item 6 calls the colours *Heron's default plane colours* (D-27: defaults, not law), not *the owner's standing rule*; Stage 0 item 7's one list says them once for the family and that the modeller can say no, and a no leaves every plane on Reference Planes for that family; the six other family methods that pointed at the rule (`detail-`, `profile-`, `door-window-`, `hosted-`, `line-based-`, `mep-fitting-`, `structural-family-creation`) say *Heron's default* too; the header comments of [`set-family-plane-reference`](../../brain/fragments/set-family-plane-reference/fragment.yaml) and [`create-line-style`](../../brain/fragments/create-line-style/fragment.yaml) say the same. No method's own sentences changed. **Not built:** a place that keeps one modeller's choice from family to family - none was asked for; the no is said again for each family.
---

### ✅ Q-103 — Every Heron job method names the card's status beside each step, except three that a test forbids it in. One rule for all 51: change the test, or take the status out of the other 48? → **(a) Show it everywhere, held to the card by a test** *(asked 2026-11-28, from the method rewrite, answered 2026-12-03)*

**Tracked as GitHub issue [#1549](https://github.com/Ajmalpshaik/Heron-AI/issues/1549) since 2026-11-28** - the owner answers there.

**Where it comes from.** The rewrite of 2026-11-28 put every job method on your standard, whose model is [`family-creation`](../../brain/skills/family-creation.yaml): every numbered step is followed by `-> CAPABILITY (STATUS)`, so a chat reads at the step whether the tool is PROVEN (it runs through `revit_change`) or DRAFT (it is refused until proved, D-117). The other 48 methods do that, and `tests/test_skills.py` section 9 checks every `(PROVEN)` they type against that card's own `heron-status:`. Three methods do **not**: [`annotate-a-view`](../../brain/skills/annotate-a-view.yaml), [`system-colours`](../../brain/skills/system-colours.yaml) and [`hvac-spaces-and-zones`](../../brain/skills/hvac-spaces-and-zones.yaml), because `tests/test_brain_reachable.py` (near lines 1068 to 1115 on main `259654990`) fails any of the three whose steps type a status in brackets - its message is *"no step types a card's status in brackets - the list served after the method carries it"*, a check from before the standard. The sessions that rewrote them said so in their pull requests ([#1537](https://github.com/Ajmalpshaik/Heron-AI/pull/1537) for the second and third - *"the claim is kept; the other 11 type (STATUS) as the standard asks"* - and [#1539](https://github.com/Ajmalpshaik/Heron-AI/pull/1539) for the first) and kept the test as it was. Nothing is broken today: the list `heron_method` serves after each method carries every status, for all three. **The split is a difference between methods that a chat and a modeller meet.**

**Why it is asked.** Your standard (*"a Heron tool named on every step"*) did not say whether the status goes in the step's own line. The test says it should not, for these three, and its reason - a status typed into text goes stale when a card is proved or sent back - is the same for all 51; section 9 is what catches a stale one in the other 48.

**The question, in a modeller's words: should every method show each tool's status in its steps, or should none of them?**

- **(a) Show it everywhere.** The test's check is taken out for the three (or changed to hold a typed status to its card, as section 9 does), and the three get `(STATUS)` on their steps. One shape for all 51, as your standard reads. **Cost:** three more methods whose steps can go stale and are held to the card by a test.
- **(b) Show it nowhere in the steps.** The 48 lose `(STATUS)` from every step and section 9's check of it goes; the list after the method is the one place. **Cost:** a rewrite of 48 methods that were just made to your standard, and the status is no longer where a chat reads the step.
- **(c) Leave it as it is** - three methods without it, 48 with. **Cost:** two shapes, and the next method written has to be told which it is.

No option is recommended here: the session that found this was asked to record the choices, not to pick one.

**Nothing is changed until this is answered.** **Not checked:** how the three read to a chat without the status (the served list carries it; nothing was run in a chat); whether any other test pins the absence of a typed status for another method; the test's own history, beyond its message.


**Answer:** (a), on 2026-12-03 - the owner, in the orchestrator session [session_01XqSwbbbLRrDrYMdyH9WQiX](https://claude.ai/code/session_01XqSwbbbLRrDrYMdyH9WQiX), accepting as written the recommendation on [issue #1549](https://github.com/Ajmalpshaik/Heron-AI/issues/1549#issuecomment-7381544369): *"Q-103: (a) - status on every step in all 51; change the old test to check it against the card."* Promoted as [D-237](../decisions/D-237.md). **What changed:** `annotate-a-view`, `system-colours` and `hvac-spaces-and-zones` type `(STATUS)` beside every capability after a step's `->` - each the status on its card on 2026-12-03 - and their *HOW TO READ IT* says so as the other methods' does. The check in [`tests/test_brain_reachable.py`](../../tests/test_brain_reachable.py) that forbade a typed status in the three **was changed on this answer, not to make a red test pass**: it now asks that every capability after a `->`, and every step the check names, types a status, and that every typed `(PROVEN)` is a PROVEN card - the direction [`tests/test_skills.py`](../../tests/test_skills.py) section 9 holds for the rest - with a planted step that fails it. Run on the three methods as `main` held them, it fails all three (6 checks). No card changed status.
---

### ✅ Q-104 — One of the methods' own sentences, *"check the GFA and FAR of this massing against the brief"*, uses two abbreviations. Spell them out, keep them, or give both? → **(c) Both - the GFA/FAR sentence kept, a spelled-out one added** *(asked 2026-11-28, from the final sweep, answered 2026-12-03)*

**Tracked as GitHub issue [#1550](https://github.com/Ajmalpshaik/Heron-AI/issues/1550) since 2026-11-28** - the owner answers there.

**Where it comes from.** [`massing-study`](../../brain/skills/massing-study.yaml) lists, among the sentences that should offer it, *"check the GFA and FAR of this massing against the brief"* (line 302 on main `259654990`). On 2026-11-28 you decided Heron gets **no** glossary of site words or abbreviations - *"this is not for me only, this is for everyone"* - and that the host cleans a request into plain words before Heron searches; that decision is recorded in [row 5b-2076](../fragment-issues/row-5b-2076.md) as the reason for its first and second sentences being *recorded, not fixed*. It says nothing about the words of a method's own sentences. The final-sweep session ([#1541](https://github.com/Ajmalpshaik/Heron-AI/pull/1541)) spelled both out in the method's Stage 4 (*gross floor area (GFA)*, *floor area ratio (FAR, the plot ratio)*) and **left the sentence as it was**, because rewording a sentence moves what the search finds for it. A scan run for this question over the 234 own sentences of the 51 methods finds 17 that hold an all-capitals word: `CAD` (four, in `cad-to-mep`, one with `MEP`), `MEP` (one more, in `mep-grayout`), `HVAC` (three, in `hvac-spaces-and-zones`), `IFC` (three), `PDF` and `DWG` (two, in `issue-drawing-package`), `CSV`, `BIM` (two, in `scan-to-bim`) and this one's `GFA` and `FAR`. The others are file formats and the names of the trades or the job; this is the only one that abbreviates a measured quantity. Run today on `main` (`heron_brain.lookup`, Revit 2020, a scratch store, lexical): this sentence's first card is `CHECK_REBAR_AGAINST_SPEC`, and it names `massing-study` and `reinforce-concrete`.

**The question, in a modeller's words: when a method's own sentence says GFA and FAR, should Heron say gross floor area and floor area ratio instead?**

- **(a) Spell them out in the sentence** - *"check the gross floor area and floor area ratio of this massing against the brief"* - and measure the routing before and after. **Cost:** the words moved, in a direction nobody has measured; a modeller who types GFA is then reached only by the host's cleaning.
- **(b) Keep GFA and FAR** - they are the words an architect or an MEP modeller types, and the host's cleaning already turns a stray abbreviation into plain words. **Cost:** a method sentence with the one kind of word your 2026-11-28 decision keeps out of Heron.
- **(c) Both** - the abbreviated sentence stays and a spelled-out one is added beside it. **Cost:** one more sentence to carry for the method, and the same question for any other sentence that abbreviates.

No option is recommended here: the session that found this was asked to record the choices, not to pick one.

**Nothing is changed until this is answered.** **Not checked:** the routing under (a) or (c) - no sentence was reworded; whether the host's cleaning turns *GFA* and *FAR* into plain words (that is the host's, not seen here); the 17 other all-capitals sentences' own routing; any sentence on a card, not a method.


**Answer:** (c), on 2026-12-03 - the owner, in the orchestrator session [session_01XqSwbbbLRrDrYMdyH9WQiX](https://claude.ai/code/session_01XqSwbbbLRrDrYMdyH9WQiX), accepting as written the recommendation on [issue #1550](https://github.com/Ajmalpshaik/Heron-AI/issues/1550#issuecomment-7381544876): *"Q-104: (c) - keep the GFA/FAR sentence and add the spelled-out one; measure routing first."* **What changed:** [`massing-study`](../../brain/skills/massing-study.yaml) keeps *"check the GFA and FAR of this massing against the brief"* and adds *"check the gross floor area and floor area ratio of this massing against the brief"* beside it. **Measured first** (`tools/score-routing.py --sentences`, lexical, `main` at `896be0e1` against the branch, 71 frozen sentences - every utterance of the methods this change touched, the new sentence and two plain ones): **0 answers changed, 0 bad**; and the methods `heron_brain.lookup` names, asked the same way on both trees: **0 changed** - all four floor-area sentences name `massing-study` on both. The new sentence's first card is `REPORT_MASSES`; the GFA one's is still `CHECK_REBAR_AGAINST_SPEC` on both trees, recorded as [row 5b-2144](../fragment-issues/row-5b-2144.md), not fixed. **Not a rule:** it sets nothing for the 16 other all-capitals sentences, which are file formats and trade names, so no decision was written.
---

### ✅ Q-105 — Before the yes on a delete, may Heron try the delete and put it back, so the number it asks about is Revit's own? → **(a) Yes - the job methods try the delete first** *(asked 2026-12-01, row 5b-2061, answered 2026-12-03)*

**Tracked as GitHub issue [#1604](https://github.com/Ajmalpshaik/Heron-AI/issues/1604) since 2026-12-01** - the owner answers there.

**Where it comes from.** [Row 5b-2061](../fragment-issues/row-5b-2061.md), issue [#1463](https://github.com/Ajmalpshaik/Heron-AI/issues/1463). On 2026-11-26, Revit 2020, a scratch copy of the MEP sample: [`REPORT_ELEMENT_DEPENDENCIES`](../../brain/fragments/report-element-dependencies/fragment.yaml) said the model's 78 rooms take 78 elements with them; Revit's own delete took **81** - the rooms and three elements with no category that no list named. The job methods ask the yes on the report's number (`goesTotal`), and [`DELETE_ELEMENTS`](../../brain/fragments/delete-elements/fragment.yaml) then tries the delete, puts it back, sees 81, deletes nothing and names the 81 - so the yes is asked a second time, with the right number. Nothing goes wrong, but the first yes names a wrong count.

**Why the report cannot fix this by itself.** It is a read, and a read opens no transaction - Heron refuses one that tries ([D-115](../decisions/D-115.md); the check is in the add-in's run path). It can only add up what Revit lists element by element, and here Revit's list held nothing for any room. Only a delete that is tried and rolled back counts what Revit really takes. Version 4 of the report (2026-12-01) no longer calls an element *standalone* when Revit would not give its list, and no longer says its number is Revit's - but on that model it would still say 78.

**The question, in a modeller's words: should the first yes on a delete already name Revit's own count?**

- **(a) Yes - try the delete before asking.** The job methods run `DELETE_ELEMENTS` once as a preview through `revit_change` (Revit deletes, Heron reads what went by category, and puts it all back - nothing kept), then ask the yes on that number and send the real delete with it as `expectedCount`. Uses what exists; changes the methods, not the read path. **Cost:** one more step in every delete method, and Revit runs the delete twice.
- **(b) Yes - let the report try it.** `REPORT_ELEMENT_DEPENDENCIES` runs only as a change from then on, tries the delete inside it and rolls it back. **Cost:** a read tool becomes a change tool, against the rule that a read opens no transaction.
- **(c) No - keep it as it is.** The report counts what Revit lists; `DELETE_ELEMENTS` stops and names the real count when Revit takes more, and the yes is asked again. **Cost:** on a model like this one, every such delete asks twice.

**Recommended: (a)** - it gives the right number at the first yes without changing what a read may do. The session that found this did not make the change: it moves every delete method, which is your call.

**Nothing is changed until this is answered.** **Not checked:** what the three no-category elements are, and whether one room alone takes any of them or only the last ones do (NEEDS-CHECKING [Group QT](../needs-checking/group-qt.md), QT6); whether a preview of a DRAFT `DELETE_ELEMENTS` through `revit_change` is put back without a Keep or Discard box on every release.

**Answer:** (a), on 2026-12-03 - the owner, in the orchestrator session [session_01XqSwbbbLRrDrYMdyH9WQiX](https://claude.ai/code/session_01XqSwbbbLRrDrYMdyH9WQiX), relayed to [issue #1604](https://github.com/Ajmalpshaik/Heron-AI/issues/1604#issuecomment-7376325939): *"(a) - job methods preview DELETE_ELEMENTS first, so the first yes already names Revit's own count, then ask"*. Promoted as [D-214](../decisions/D-214.md). **What changed:** every job method that deletes with `DELETE_ELEMENTS` - `delete-by-id`, `builders-work-layout`, `health-audit-cleanup` (steps 7 and 9), `replace-in-place-family` (Stage 10), and the deletes in passing in `family-creation` and `structural-family-creation` - now runs it first through `revit_change` with `dry_run=true` and the same `expect_from`, asks the yes on that run's `deleted` count, and sends the delete with `expectedCount=` that count after the find again. `REPORT_ELEMENT_DEPENDENCIES` stays a read and still names what goes; its `goesTotal` is no longer the count asked on. The yes before the delete, Revit's Delete box (D-142) and the `expectedCount` stop are unchanged. [`tests/test_delete_preview_methods.py`](../../tests/test_delete_preview_methods.py) holds it, and fails on the methods as they were. **Not run in Revit:** NEEDS-CHECKING [Group QT](../needs-checking/group-qt.md), QT7 (issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898)) - that the dry run is put back with no box on 2020 and 2024 and the real delete's count is the dry run's. **Left as it was:** deletes by other tools - `REMOVE_TAGS`, `EDIT_REVISION_CLOUDS`, a view filter deleted from the project - do not go through `DELETE_ELEMENTS` and were not part of this question; `DELETE_ELEMENTS`' own card still says the count comes from `goesTotal` ([row 5b-2136](../fragment-issues/row-5b-2136.md), issue [#1669](https://github.com/Ajmalpshaik/Heron-AI/issues/1669)).

---

### ✅ Q-106 — In a family, should Move elements LIFT a form itself, by changing its own start and end, when a plain move leaves it where it was? → **(b) Move only says why; lifting a form is a separate tool if ever wanted** *(asked 2026-12-01, from row 5b-2054, answered 2026-12-03)*

**Tracked as GitHub issue [#1609](https://github.com/Ajmalpshaik/Heron-AI/issues/1609) since 2026-12-01** - the owner answers there.

**Where it comes from.** [Row 5b-2054](../fragment-issues/row-5b-2054.md), issue [#1445](https://github.com/Ajmalpshaik/Heron-AI/issues/1445). On Revit 2020 (NEEDS-CHECKING [Group QS](../needs-checking/group-qs.md), QS2, QS3, QS8), in a scratch family, two free extrusions sketched on *Ref. Level* moved 100 mm sideways with [`MOVE_ELEMENTS`](../../brain/fragments/move-elements/fragment.yaml) but not at all 100 mm up, and boxes locked to reference planes did not go up either. So your fan body still cannot be lifted 240 mm onto its stand this way. Version 6 of the card (2026-12-01) now **says why** - a form is most likely held to the plane it is sketched on - and names the next step (its Extrusion Start and Extrusion End, or moving that plane). **It still does not lift anything.**

**The question, in a modeller's words: when you ask Heron to move a family's forms up or down and they stay put, should Heron change each form's own start and end for you, so the form goes up - or only tell you, as it does now?**

- **(a) Lift it** - for an extrusion, add the vertical part of the move to its Extrusion Start and Extrusion End when the form is sketched on a level; say each one it changed. **Cost:** a move tool that changes a form's own settings is a different job from moving; a form locked to reference planes or driven by a labelled parameter would fight it, and every kind of form (blend, sweep, revolve) needs its own rule - none of which has been seen in Revit.
- **(b) Only say why** - as version 6 does; the lift is done in Properties or by moving the plane. **Cost:** your fan-body job stays a manual step.

No option is recommended here: the session that found this was asked to record the choice, not to make it.

**Nothing is changed until this is answered.** **Not checked:** the Revit rule itself (that a form is held to its sketch plane by the API move), a form on a vertical plane, a blend, sweep or revolve, Revit 2021 to 2027, and your fan family.


**Answer:** (b), on 2026-12-03 - the owner, in the orchestrator session [session_01XqSwbbbLRrDrYMdyH9WQiX](https://claude.ai/code/session_01XqSwbbbLRrDrYMdyH9WQiX), accepting as written the recommendation on [issue #1609](https://github.com/Ajmalpshaik/Heron-AI/issues/1609#issuecomment-7381545323): *"Q-106: (b) - Move only says why; lifting a form is a separate tool if ever wanted."* Promoted as [D-238](../decisions/D-238.md). **Nothing changed for it:** pull request #1620 (`MOVE_ELEMENTS` version 6) already says why a family form did not go up and names the next step, and lifts nothing. The fan-body lift stays one manual step - Extrusion Start and End in Properties, or moving the sketch plane. `MOVE_ELEMENTS` stays DRAFT until NEEDS-CHECKING [Group QS](../needs-checking/group-qs.md) (QS2, QS3, QS8) is run on version 6.
---

### 🟡 Q-107 — "Check the model before I export IFC" reaches the IFC export, a PUBLISH. May the first step of the IFC readiness method claim it, so the method is offered instead? *(asked 2026-12-01, row 132)*

**Tracked as GitHub issue [#1623](https://github.com/Ajmalpshaik/Heron-AI/issues/1623) since 2026-12-01** - the owner answers there.

**Where it comes from.** [Row 132](../fragment-issues/section-5-rows-126-150.md), issue [#959](https://github.com/Ajmalpshaik/Heron-AI/issues/959). The [`ifc-export-readiness`](../../brain/skills/ifc-export-readiness.yaml) skill lists *"check the model before I export IFC"* first among the words a modeller says. On lexical, the one search since [D-203](../DECISIONS.md), it reaches `EXPORT_MODEL_TO_IFC` (PUBLISH, DRAFT) - and so do *"check my model before exporting to IFC"*, *"is the model OK to send as IFC"*, *"what will go wrong when I export to IFC"* and *"is the model ready for the IFC export"*. Because no capability the method needs is among the answers, the method is **not offered** for any of them. A skill's own words cannot change this: a method is offered only through a capability it needs that a lookup returned ([`methods_for`](../../brain/heron_skill.py)), and only a card's own sentences resolve a request by identity.

**Why nobody has declared it.** [D-86](../DECISIONS.md) says a sentence is declared on the read that answers it, and no single read answers this one - the whole sweep does. The nearest read is the method's first step, [`REPORT_LEVEL_ELEVATIONS`](../../brain/fragments/report-level-elevations/fragment.yaml) (DRAFT): each level's Building Story tick, which is how the exporter makes its storeys. It answers part of the question, not all of it. Row 132 left it for you on 2026-11-21.

**What was measured (2026-12-01, lexical, main `9f730456` against a scratch copy with the one sentence added; 714 sentences - every committed routing set, with this session's, de-duplicated; nothing was committed):**

- **(a) Declare the sentence on `REPORT_LEVEL_ELEVATIONS`.** One answer changed that this edit caused: the sentence, `EXPORT_MODEL_TO_IFC` (PUBLISH) -> `REPORT_LEVEL_ELEVATIONS` (READ). Nothing moved to a worse tool. The lookup then names the method, and the card is DRAFT, so the answer says *offered, not run*. **Cost:** the lookup says "would need the level report" for a request that asks for the whole sweep, so a host that skips the method line reads one step as the answer. The four other sentences above still reach the export.
- **(b) Declare it on `CHECK_MODEL_STANDARDS`** (the method's step 6, PROVEN, which already declares *"is this model ready to submit"*). The sentence and *"check the model before the IFC goes out"* reach it, but one neighbour moved (*"which parameters are still empty"*, `DESCRIBE_BLANK_PARAMETERS` -> `REPORT_FILTERABLE_PARAMETERS`, read to read). **Cost:** it is PROVEN, so *"may run without asking"* - a host can run a naming check and call it the IFC check.
- **(c) Leave it.** The sentence keeps reaching the export; its card is DRAFT and `revit_change` refuses a DRAFT change, so nothing is exported, and the lookup already says *check this is a change you meant to make*. **Cost:** the method is never offered for these five sentences.

**The question, in a modeller's words: when someone says "check the model before I export IFC", should Heron answer with the level report and name the IFC readiness method beside it?**

**Recommended: (a)** - the one change that fixes the sentence without moving another, on a DRAFT card that cannot run unasked. It is a card edit on a report that another session was changing the same day, so it was not made here.

**Nothing is changed until this is answered.** **Not checked:** the model and neither backend but lexical (no encoder since D-203); what a host does with the method line - that is the host's; the other four sentences above under (a) - a card holds one sentence each, and declaring all five is the same question five times.

**Answer:** (a), on 2026-12-03 - the owner on issue [#1623](https://github.com/Ajmalpshaik/Heron-AI/issues/1623): *"(a) - declare "check the model before I export IFC" on REPORT_LEVEL_ELEVATIONS, the IFC method's first step"*. Done by session S43 on branch `claude/s43-q108-a`: the sentence is the last of [`REPORT_LEVEL_ELEVATIONS`](../../brain/fragments/report-level-elevations/fragment.yaml)' utterances, with a comment naming this answer. `heron_brain.lookup` of it now answers `REPORT_LEVEL_ELEVATIONS` (READ) by identity and names `ifc-export-readiness` beside it; on main it answered `EXPORT_MODEL_TO_IFC` (PUBLISH) and named no method. The four neighbours above stay undeclared, as (a) chose, and still reach the export - a DRAFT PUBLISH that `revit_change` refuses. Measured together with Q-108's shorter purpose on the same card: `tools/score-routing.py --sentences`, lexical, main `7c88bfa` against the branch, 5,462 sentences - 0 answers moved the wrong way; against main `0e05574` after merging it, one - a words tie between two other cards, repaired by declaring it on the read ([row 5b-2138](../fragment-issues/row-5b-2138.md)); 0 against main `896be0e`. Q-108 has the numbers. A one-sentence choice, not a rule, so no decision is added.

---

### 🟡 Q-108 — "Select the level called Level 3" reaches a tool that CREATES levels, and words alone cannot move it. Make the select tool's long description shorter, or declare such sentences one by one? *(asked 2026-12-01, from rows 5b-2124 and 5b-2125)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-01** - the owner answers there.

**Where it comes from.** [Row 5b-2124](../fragment-issues/row-5b-2124.md) and [row 5b-2125](../fragment-issues/row-5b-2125.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). On the one search every PC uses ([D-203](../decisions/D-203.md)), *"select the level called Level 3"* reaches `CREATE_LEVELS` and *"pick the grid named B"* `CREATE_LINEAR_DIMENSION` - both changes. The tool that does the job, [`SELECT_BY_PARAMETER_VALUE`](../../brain/fragments/select-by-parameter-value/fragment.yaml), already says in its description that a level or grid picked by its name is "Name equals that text". Session S26 added four example sentences to it on 2026-12-01 and measured: even when it is first by words, it is 13th by nearness, so the creating tool still wins. Its description is long - several pages of rules - and the search compares one summary of the whole card, so a few sentences barely move it. The same limit keeps `SET_ELEMENT_MATERIAL` from *"make these doors timber"* ([row 5b-2123](../fragment-issues/row-5b-2123.md)) and `PLACE_HOSTED_FAMILY` hanging on to *"put a door in the wall"* by a hair ([row 5b-2122](../fragment-issues/row-5b-2122.md)).

**The question, in a modeller's words: when a tool's description is so long that the search cannot find it from a short request, should Heron shorten that description, or keep it and add the exact request it missed?**

- **(a) Shorten the description** - move the long rules of `SELECT_BY_PARAMETER_VALUE` out of the text the search reads, into a note beside it (the card already keeps one rule there for this reason), and measure every sentence before and after. **Cost:** a change to the card's contract text, not just its words; the card's routing moves for every sentence, so it needs a full measurement and may move other answers.
- **(b) Declare the exact sentences** - write *"select the level called Level 3"* and *"pick the grid named B"* into the card, so the search matches them word for word. **Cost:** it fixes only those two wordings; *"pick the level named Roof"* and the next modeller's own words still miss, and the test sentences stop testing anything.
- **(c) Leave it** - a selection that reaches a change still stops at Revit's Keep or Discard box. **Cost:** the modeller is offered the wrong tool.

**Recommended: (a)** - it is the only one that helps wordings nobody has written down yet, and the card already shows the way.

**The same limit, found again 2026-12-03 (session S30, issues [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956), [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956) and [#1612](https://github.com/Ajmalpshaik/Heron-AI/issues/1612)).** On the same search, each of these reads is FIRST or near first by words for a question it answers, and too far down by nearness to win, so the question reaches a change: `LIST_REVISIONS` for *"what numbering does revision C use"* (4th to 6th by nearness; `DELETE_REVISION_NUMBERING_SEQUENCE` answers), `LIST_LINKED_MODELS` for *"is the architectural link set to room bounding"* (7th; `SET_LINK_ROOM_BOUNDING`), `READ_ELEMENT_PARAMETERS` for *"how thick is the insulation on these pipes"* (11th; `SET_MEP_INSULATION`), `REPORT_CURTAIN_ELEMENTS` for *"list the curtain systems in the model"* (outside the shortlist; `RUN_SYSTEMS_ANALYSIS`), and `REPORT_WALL_ATTACHMENTS` for *"tell me if the walls meet the roof"* (3rd; `SHAPE_WALL_TOPS_TO_ROOF`). One or two lines on each were measured and taken back - they moved nothing, or tipped another sentence ([rows 5b-1924](../fragment-issues/row-5b-1924.md), [5b-2028](../fragment-issues/row-5b-2028.md), [5b-2122](../fragment-issues/row-5b-2122.md)). An answer of (a) here would be asked of these cards too, each measured on its own.

**The same limit, found again 2026-12-03 (session S38, issues [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956), [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956) and [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956)).** Each sentence below reaches the wrong card on the same search; the card that answers it is first or near first by words and far down by nearness, and the lines tried on it moved nothing or tipped another sentence, so they were taken back ([rows 5b-1946](../fragment-issues/row-5b-1946.md), [5b-2049](../fragment-issues/row-5b-2049.md), [5b-2076](../fragment-issues/row-5b-2076.md)). Rank overall, then by words and by nearness ("none" = outside the shortlist of 20), on branch `claude/s38-routing-batch-4`, with each card's purpose length in words:

| Sentence | Reaches | Card that answers it (purpose) | Rank · words · nearness |
|---|---|---|---|
| *"what is the elevation of Level 2"* | `CREATE_LEVELS` | `REPORT_LEVEL_ELEVATIONS` (~1,000) | 3rd · 2 · 6 |
| *"at what height is Level 4"* | `CREATE_LEVELS` | `REPORT_LEVEL_ELEVATIONS` | 2nd · 2 · 3 |
| *"are the detail lines in this family locked"* | `LOCK_FAMILY_LINES_TO_PLANES` | `REPORT_FAMILY_FORMS` (~580) | 4th · 3 · 7 |
| *"is the arrow line locked to the plane"* | `LOCK_FAMILY_LINES_TO_PLANES` | `REPORT_FAMILY_FORMS` | 11th · 5 · none |
| *"read me the wording of the selected notes"* | `EDIT_TEXT_VALUES` | `READ_ELEMENT_PARAMETERS` | 3rd · 1 · none |
| *"put a footprint roof on the top level"* | `SHAPE_WALL_TOPS_TO_ROOF` | `CREATE_FLOOR` (~390) | 2nd · 1 · 11 |
| *"add a roof by footprint over this outline"* | `SLOPE_ROOF_EDGES` | `CREATE_FLOOR` | 3rd · 2 · 20 |
| *"set the elevation of Level 3 to 6000"* | `CREATE_LEVELS` | `WRITE_ELEMENT_PARAMETERS` (~550) | 2nd · 4 · 4 |
| *"give this family type the keynote 08 71 00"* | `REPORT_KEYNOTE_FILE` | `SET_FAMILY_TYPE_VALUES` (~890) | 4th · 9 · 5 |
| *"what duct size is this"* | `EDIT_MEP_SIZES` | `REPORT_DUCT_CONDUIT_SIZES` (~80) | 2nd · 1 · 10 |
| his #13 *"Change the 250x250 ducts to RGB(185,193,186) in the view ..."* | `AUTO_SIZE_MEP` | `OVERRIDE_GRAPHICS_IN_VIEW` (~190) | 2nd · 1 · none |
| his #37 *"Colour all the louvres red and the rest grey ..."* | `SET_CATEGORY_GRAPHICS` | `HIGHLIGHT_VS_REST` (~240) | 4th · 1 · none |
| his #50 *"When you colour ducts or duct accessories, colour their insulation too."* | `APPLY_COLOR_FILL_SCHEME` | `HIGHLIGHT_VS_REST` | 3rd · 1 · 9 |
| his #39 *"How do I stop ducts overlapping the ceiling?"* | `MEASURE_CEILING_HEIGHT` | `FIND_CLASHES` (~490) | 9th · 1 · none |
| his #76 *"Find the VCDs."* | `FIND_VIEWS` | `SELECT_BY_PARAMETER_VALUE` (~570) | 2nd · 1 · none |
| his #31 *"These four duct accessories are not on any duct layout plan ..."* | `FIT_MEP_JOINTS` | `FIND_VIEWS_SHOWING_ELEMENT` (~140) | 3rd · 2 · none |
| his #8 *"What is the biggest space?"* | `READ_SPACE_LOADS` | `REPORT_ROOM_SPACE_DATA` (~360) | 6th · 2 · none |

**Not every card here is long** - `REPORT_DUCT_CONDUIT_SIZES`, `FIND_VIEWS_SHOWING_ELEMENT` and `OVERRIDE_GRAPHICS_IN_VIEW` are short, and the owner's long sentences are far by nearness to many cards - so an answer of (a) would not reach all of them; each would be measured on its own. The ranks come from `heron_retrieve.retrieve` on a store built from the branch, lexical; the first pick from `tools/score-routing.py --sentences`, 1,562 sentences, origin/main `2abfe1d` against the branch.

**Nothing is changed until this is answered.** **Not checked:** what (a) moves on the other cards' sentences; the owner's PC (it ranks on the same search and should answer the same).

**Answered, being applied - the question stays open until every long read card above has been measured on its own.** The owner on issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930), 2026-12-03: *"Yes - shorten the purpose text of the long read cards so short questions can reach them (Q-108). The change is measured main vs branch with 0 bad routing moves."* - that is (a). Each card is shortened and measured in its own change; whoever measures the last one writes its Answer paragraph and promotes the rule into [DECISIONS.md](../DECISIONS.md).

- **Session S43, 2026-12-03 - `SELECT_BY_PARAMETER_VALUE` (purpose 572 -> 192 words) and `REPORT_LEVEL_ELEVATIONS` (1,016 -> 67).** The old text is kept word for word as a comment under each purpose, where the search does not read it; impl/ is unchanged, so each card keeps its state and version (words only - [`heron-fragment-edit-checker`](../../.claude/agents/heron-fragment-edit-checker.md)). Measured with `tools/score-routing.py --sentences`, lexical, main `7c88bfa` against the branch, on 5,462 sentences: [`tests/data/routing-sentences-2026-12-03-s43.yaml`](../../tests/data/routing-sentences-2026-12-03-s43.yaml) (44, frozen before any card was edited), every other committed set, the owner's 79, the plain questions, `tests/test_routing_phrases.py`'s sentences and every declared sentence of every live card, de-duplicated. **21 answers changed - 8 wanted, 0 bad, 13 neutral**; wanted 4,887 -> 4,894 of 5,086; questions reaching a change 75 -> 74 of 335. The owner's 79 answer the same on both (first 41, top three 49). Repaired: *"do our grids match the architect's link"* (was `ACQUIRE_COORDINATES`, ADMIN), *"check the copy monitored levels against the structural model"*, *"is the architect's Level 2 at the same height as mine"*, *"show me all the levels and grids"* (each was a change) and *"check the model before I export IFC"* (Q-107) now reach `REPORT_LEVEL_ELEVATIONS`; *"select the grid called A"* and *"pick out the lights whose Comments say emergency"* reach the select card. **Measured again after merging main `0e05574`** (S44's five cuts, #1681), 5,478 sentences: **22 changed - 9 wanted, 1 bad, 12 neutral**; wanted 4,896 -> 4,903 of 5,095; questions reaching a change 74 -> 73 of 341; the owner's 79 the same on both (first 42, top three 49). The bad one is not either card's sentence: *"check if automatically embed is enabled on this curtain wall"* goes from `REPORT_CURTAIN_WALL_TYPE` to `SET_CURTAIN_WALL_EMBED`, a change - the two are 0.003 apart by words on main and bm25 divides by the library's average length, so S44's cuts and these together tie them; either card cut alone keeps the read first. Recorded as [row 5b-2138](../fragment-issues/row-5b-2138.md), issue [#1682](https://github.com/Ajmalpshaik/Heron-AI/issues/1682), and repaired in the same change on the coordinator's word: the sentence is declared on `REPORT_CURTAIN_WALL_TYPE`, the read that answers it (D-86). **Final measurement, main `896be0e` against the branch, 5,478 sentences: 20 changed - 8 wanted, 0 bad, 12 neutral**; wanted 4,896 -> 4,903 of 5,095; questions reaching a change 74 -> 73 of 341; the owner's 79 the same on both.
- **What it showed about (a).** Shortening is not enough for every card. *"Select the level called Level 3"* and *"pick the grid named B"* still reach `CREATE_LEVELS` and `CREATE_LINEAR_DIMENSION`: with even an EMPTY purpose the select card stays 10th by nearness for the first (measured offline with the search's own encoder over every live card), because its 47 utterances - VCDs, curtain walls, ducts - now set its vector, not its purpose. *"What is the elevation of Level 2"*, *"at what height is Level 4"* still reach `CREATE_LEVELS`, and four grid-against-link questions still miss the datum card, each now reaching a read (Q-108's table and [row 5b-2058](../fragment-issues/row-5b-2058.md)). And a shorter purpose raises the card's WORDS score on every sentence that shares a word with it (bm25 favours a short text): the first cut, 130 words, sent *"set the Comments of the selected lights to check"* and *"change the Description parameter of these grilles"* off `WRITE_ELEMENT_PARAMETERS`, until "selected" and "parameter" were kept out of the purpose and it was left at 192 words. Each card shortened after this one needs the same full measurement, not a spot check.

---

### 🟡 Q-109 — Should a standards packet also read the pinned project's own documents - each under its own label, or with the project's rule put first - once the model's id is proven in Revit? *(asked 2026-12-03, from WN-8 of issue [#935](https://github.com/Ajmalpshaik/Heron-AI/issues/935))*

**Tracked as GitHub issue [#1634](https://github.com/Ajmalpshaik/Heron-AI/issues/1634) since 2026-12-03** - the owner answers there.

**Where it comes from.** WN-8 of issue [#935](https://github.com/Ajmalpshaik/Heron-AI/issues/935): item 5 of the PC queue of 2026-09-09, *"the project knowledge scope"* ([the archived handover](../handover-archive/2026-11-24-the-long-handover-kept-whole-when-handover-was-cut-to-one-page.md)). Read in the code 2026-12-03, not run: `_Open._prepare` in [`heron_brain.py`](../../mcp/server/heron_brain.py) opens only the GLOBAL store (`SCOPE.open_scope(SCOPE.GLOBAL)`, twice - the open and the reopen after a rebuild). That is right for the tool library, which is one library for every project ([10 §2](../10-memory-and-knowledge.md#2-project-context-isolation)). It also means `heron_context` reads document clauses from the GLOBAL store alone, and its situation part says `knowledge scope: global` on every packet: a document a modeller kept *"for this project only"* never reaches a standards packet. `heron_standards` already reads the project's store when it is given the pinned model's key - one store open at a time, each answer under its own label, no winner chosen ([`heron_conflict.py`](../../brain/heron_conflict.py)).

**What is decided, and what is not.** [10 §2](../10-memory-and-knowledge.md#2-project-context-isolation) rule 2: the scope is resolved from the active Revit model before anything is read. [20 §2](../20-knowledge-trust-and-conflict.md#2-knowledge-hierarchy): project knowledge comes first and must never silently replace the company default - and as built that order is named and **not applied**. Nothing says whether a context packet reads one scope or several, or which comes first. The key that names a project's store is the model's own id ([D-113](../decisions/D-113.md), still **Proposed**), which Revit 2020 to 2023 do not have ([Q-60](tier-2.md)). That it stays the same across a save, a rename and a move of the model is NEEDS-CHECKING [A11](../needs-checking/group-a.md), issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899), **never run in Revit**.

**The question, in a modeller's words: when the chat is pinned to a project that has its own documents, should Heron's standards packet read them too - and if so, beside the company and general ones, or ahead of them?**

- **(a) Both, each under its own label** - the packet reads the general store as today, then the pinned project's store, and shows the project's clauses as their own part, saying which project they came from; no winner, as `heron_standards` does. Where the model has no id (Revit 2020 to 2023, an old add-in) the packet says the project's documents were not read. **Cost:** a second store opened per packet; waits for A11 to pass in Revit and D-113 to be accepted.
- **(b) Project first** - the same two reads, and the project's clause is put ahead, the packet saying it differs from the company default (20 §2 applied). **Cost:** the first place the order is applied, against today's rule that nothing picks a winner; the same wait as (a).
- **(c) Leave it** - project documents reach a chat only through `heron_standards`; the packet keeps saying `knowledge scope: global`. **Cost:** a standard kept for this project is never in the packet the host plans from.

**Recommended: (a)** - it keeps one project's knowledge in its own store and its own label, matches what `heron_standards` already does, and decides no winner the owner has not chosen.

**Nothing is changed until this is answered, and A11 has passed.** **Not checked:** any of it in Revit; whether any other brain tool that opens the store through `_Open` needs the project's documents too.

**Answer:** (a), on 2026-12-03 - the owner, on [issue #1634](https://github.com/Ajmalpshaik/Heron-AI/issues/1634#issuecomment-7376326360): *"(a) - a standards packet reads both stores, each under its own label, no winner - built only after check A11 (#899) passes on a real Revit (Q-109). Until then nothing changes."* Recorded as [D-215](../decisions/D-215.md). **Nothing is built yet: it waits on [A11](../needs-checking/group-a.md) (issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899)) passing on a real Revit.** Until then the packet reads the general store alone and says `knowledge scope: global`, as today.

---

### 🟡 Q-110 — The family method is named beside hundreds of requests that never say "family". Offer it only when the request says "family", and name a second method only when it matches as well as the first? *(asked 2026-12-03, from row 5b-2094)*

**Tracked as GitHub issue [#1637](https://github.com/Ajmalpshaik/Heron-AI/issues/1637) since 2026-12-03** - the owner answers there.

**Where it comes from.** [Row 5b-2094](../fragment-issues/row-5b-2094.md), issue [#1544](https://github.com/Ajmalpshaik/Heron-AI/issues/1544). `heron_lookup` names up to two job methods beside its answer ([`heron_skill.methods_for`](../../brain/heron_skill.py)): any method that uses one of the tools the search returned and shares one word with the request. The family method [`family-creation`](../../brain/skills/family-creation.yaml) uses many tools and its example sentences say *material*, *duct*, *connector*, *equipment*, *parameter* and *no*, so it is named beside *"what connectors does this pump have"*, *"list the materials in this model"* and *"make a schedule of the mechanical equipment"*. On 2026-12-03 (session S33, main `98c91421`, the one search every PC uses, no Revit) 1570 requests were run through `heron_brain.lookup` - every question and sentence in `tests/data` and every method's own example sentences - and **227 that never say "family" named the family method**: 166 through the word *material*, 41 through *duct*. *"Which toilet has no exhaust"* is fixed by this change (the tool it linked through is held back - nothing else moved).

**What was measured for the rest, replayed over the same 1570 requests:**

- Holding more of its tools back - the row's own finding, again: each tool held back frees the place and another method takes it.
- **A rule for every method** - a request must share a word of the method's name, or one most of its example sentences say: 634 or 617 requests move, and 12 or 11 of the methods' own example sentences stop naming their method. Refused, as row 5b-2090 refused the same kind of rule.
- **The family method only for a request that says "family"** (every one of its 13 example sentences says it): it is named 309 times, then 83, and no method loses its own sentence. But in 35 requests another method takes the freed second place - *mass-family-creation* beside *"list the materials in this model"*, *tag-family-creation* beside *"make a schedule of the mechanical equipment"*. The same word rule on every family method is refused: 10 of their own example sentences would lose their method, because they do not say "family" (*"make a pipe tee fitting that works with routing preferences"*).
- **A second method only when it shares as many of the request's words as the first**: alone, 484 requests keep one method in place of two, nothing new is named, no method loses its own sentence; the family method 309 to 205.
- **The two together**: 641 requests move, the family method 309 to 43, 18 requests that named a method name none, and a few still gain another family method (*mass-family-creation* in 3).

**Already true without a change:** a request the host marks as a question (`heron_lookup` with `question` true, and every lookup `revit_read` makes) is never named a method that changes the model ([D-128](../decisions/D-128.md), row 5b-650). Asked that way, *"what connectors does this pump have"*, *"list the materials in this model"* and *"which toilet has no exhaust"* already name no family method. *"Make a schedule of the mechanical equipment"* is a change, so the rule does not reach it.

**The question, in a modeller's words: when you ask Heron something that is not about building a family, the family method still shows beside the answer. How strict should Heron be about which job methods it names?**

- **(a) The family method only when you say "family".** A new line on the method lists the word a request must say; only the family method gets it. **Cost:** a request like *"make an air terminal with a duct connector"* (no word "family") loses the method, and the freed second place goes to another weak match in 35 of the 1570.
- **(b) (a), and a second method only when it matches as well as the first.** **Cost:** most answers name one method, not two - 641 requests change - and 18 that named a weak method name none.
- **(c) Leave it.** The host's question mark already clears the three questions. **Cost:** a change request like the schedule one keeps the family method beside it, and so do the 227.

**Recommended: (b)** - (a) alone only moves the problem to another method, which is what this row was opened for; the second-place rule is what stops that.

**Nothing is changed until this is answered.** **Not checked:** the owner's PC (it ranks on the same search and should answer the same); any Revit release but the lookup's default; the live lookup after (a) or (b) - both were measured by replaying `methods_for` over the recorded lookups, which reproduced the live run with no difference; whether a host sets `question` the way the tool asks.

**Answer:** (b), on 2026-12-03 - the owner, on [issue #1637](https://github.com/Ajmalpshaik/Heron-AI/issues/1637#issuecomment-7376324750): *"(b) - offer the family method only when the request says 'family', and name a second method only when it matches as well as the first (Q-110)."* Recorded as [D-216](../decisions/D-216.md) and built the same day by session S45 (row [5b-2094](../fragment-issues/row-5b-2094.md), issue [#1544](https://github.com/Ajmalpshaik/Heron-AI/issues/1544)): a method's `offered-when-said` lists the words a request must say, and [`methods_for`](../../brain/heron_skill.py) names a second method only when it shares as many of the request's words as the first. **One step past (a)'s wording, said plainly:** with only `family-creation` held to "family", `mass-family-creation` took the freed place beside *"list the materials in this model"* and `tag-family-creation` beside *"make a schedule of the mechanical equipment"* - the move this question was asked to stop. So the twelve other methods that build a family hold to "family" too, each with one word of its own where one of its own sentences does not say it (*adaptive*, *component*, *mass*, *fitting*, *pattern*, *profile*). If you want `family-creation` alone, those twelve lines are deleted and nothing else changes. **Measured** (`heron_brain.lookup`, 1600 requests - every question and sentence in `tests/data` and every method's own example sentences - `origin/main` `7c88bfa2` against the branch, lexical, no Revit): no request's answer moved; no method lost one of its own sentences; the family method is named 296 times, then 40, every one a request that says "family" (222 of the 296 did not); answers naming two methods 873, then 297; requests naming any method 1154, then 1105; 632 requests' methods changed. The row's three requests name no family method: *"what connectors does this pump have"* none, *"list the materials in this model"* `visualise-a-view`, *"make a schedule of the mechanical equipment"* `drawing-set`. **Cost, as the question said:** a tie still names two weak methods (*"we do not have a brass material yet, make one"*: `visualise-a-view` and `scan-to-bim`), and a misspelt family request (*"creat famly of a box"*) names none.

---

### ✅ Q-111 — Elements a step took from a linked model are refused by every next step. Let a reading tool that says so take them, in the link's own model and with the link's placement - or leave the refusal? → **(a), only a reading tool whose card says so** *(asked 2026-12-03, from row 75 part (3), answered 2026-12-03)*

**Tracked as GitHub issue [#1650](https://github.com/Ajmalpshaik/Heron-AI/issues/1650) since 2026-12-03** - the owner answers there.

**Where it comes from.** [Row 75](../fragment-issues/section-5-rows-051-075.md) ([full row](../fragment-issues-archive/proving-defects-051-075.md#row-75)), issue [#932](https://github.com/Ajmalpshaik/Heron-AI/issues/932), part (3): *"a carried value usable in its own document - a build"*. Read in the code 2026-12-03 (session S41, main `2abfe1d1`), not run, no Revit. Today `RevitFragment.Remember` keeps a carried element list as ids, with the TITLE of any other model they came from (`Chain.Elsewhere`); the binder refuses that need by name before anything is looked up (`HeronBindingNote.CarriedFromElsewhere`, `needs_unbound`, *NOTHING WAS BOUND*). So *"select the beams in the structural link"* ([`select-from-link`](../../brain/fragments/select-from-link/fragment.yaml), PROVEN) works alone, and *"... then list their sizes"* is refused at the second step. That refusal is safe and stays whatever is chosen here. Part (3) asks for the next step to be able to USE those elements, and the row does not say how. Three things it leaves open:

- **Which tools may take them.** A linked model cannot be changed from the host, and a tool written for this model may look an element up by its number in this model (`doc.GetElement`). Counted 2026-12-03 over the cards not DEPRECATED: 87 READ cards take an element list from the chain, and 42 of them call `doc.GetElement` somewhere in their C# (not read whether on the handed-in element); 199 cards that are not READ take one.
- **Where the elements are.** A link placed with an offset or a rotation has its elements in its own coordinates. `select-from-link` already hands on `linkTransform`; no consumer reads it.
- **Which copy of the link.** One linked file placed twice is one model and two placements. `select-from-link` names one placement (a name matching several is refused), and the chain keeps only the model's title.

**The question, in a modeller's words: after Heron picks elements inside a linked model, should the next tool be able to read them - their sizes, parameters, where they are - or should Heron keep refusing and say so?**

- **(a) Only a reading tool that says it can.** A card's need may say it takes elements from a linked model; only a READ card may say so, and only after its C# is read for `doc.GetElement` and coordinates. The chain keeps which link placement the elements came from (its id, and the linked model by identity as row 5b-1164 did for the host - never a title); the binder looks the ids up in THAT model and hands the tool the link's placement beside them. Every other tool keeps today's refusal, word for word. **Cost:** a new contract word and a change to the binder and the chain; each card that opts in is a change of its own, back to DRAFT with a Revit run owed (a linked model placed with a rotation, and the same file placed twice).
- **(b) Every reading tool takes them.** The same binder change, with no word on the card. **Cost:** a READ card that looks an element up in this model, or measures against this model's geometry without the link's placement, gives a wrong answer with no refusal - the failure row 75 was opened for.
- **(c) Leave the refusal.** Linked elements are reached only by tools that open the link themselves (`select-from-link`, `copy-from-link`, `find-clashes` with links asked for). **Cost:** a two-step job on a linked model - pick, then read - stays impossible; row 75 part (3) is closed as not wanted.

**Recommended: (a)** - it lets the jobs that are safe happen, keeps the refusal for everything else, and never lets a tool see a linked element it was not written for.

**Nothing is changed until this is answered.** **Not checked:** any of it in Revit; which of the 87 READ cards would be safe to opt in (each needs its C# read); whether `Selection.GetReferences` (2023 and later) is the right way to take a linked element from a selection - that is row 5b-202's subject, issue [#935](https://github.com/Ajmalpshaik/Heron-AI/issues/935), not this question.

**Answer:** (a), on 2026-12-03 - *"(a) - a reading tool takes an element from a linked model only when its card opts in (Q-111)"*, the owner's answer relayed by his orchestrator session in [issue #1650](https://github.com/Ajmalpshaik/Heron-AI/issues/1650#issuecomment-7376325176). Promoted to [D-217](../decisions/D-217.md). Built the same day by session S46, not run in Revit: a need says `linked: read` (only on a READ card, only an element list handed on - checked by `heron_fragment.linked_problems`); on a read the add-in looks the carried ids up in that link's own model through the placement the chain recorded (the link instance's id and the linked model's key, never a title), and a `linked: placement` need is handed that placement. A file linked twice is read only when the step's own `linkTransform` names one placement; otherwise the opted-in card is refused, saying so. Every other card keeps the refusal word for word. The first card to opt in is `count-elements` (version 2, held at DRAFT with its unchanged proof): it reads `elements.Count` and nothing else. The Revit runs owed are NEEDS-CHECKING [Group RU](../needs-checking/group-ru.md), issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905).

---

### 🟡 Q-112 — Three read methods end by selecting what they found in Revit. Is that selection step also allowed in a read method, like a report step is? *(asked 2026-12-03, from row 140)*

**Tracked as GitHub issue [#1706](https://github.com/Ajmalpshaik/Heron-AI/issues/1706) since 2026-12-03** - the owner answers there.

**Where it comes from.** [Row 140](../fragment-issues/section-5-rows-126-150.md), issue [#959](https://github.com/Ajmalpshaik/Heron-AI/issues/959). The owner answered row 140 on 2026-12-03 ([D-244](../decisions/D-244.md)): a QA sweep that ends in a sentence is a READ that reports, and a step that changes nothing - REPORT_FINDINGS, DESCRIBE_BLANK_PARAMETERS, SUGGEST and below - is allowed in a READ or ANALYZE method. `tools/prove-skill.py` no longer names those. **What the answer did not cover:** since 2026-11-28 `check-connectivity` (ANALYZE), `find-blank-parameters` (READ) and `trace-system` (ANALYZE) also list `SET_SELECTION` (EXECUTE) in their needs - the step that selects what was found, through `revit_show`. It changes what is selected on screen, not the model. `python tools/prove-skill.py --plan-only` still names it in all three: *"SET_SELECTION is EXECUTE, 2 rung(s) above this skill's own ANALYZE"*.

**Already true without a change:** a skill's declared risk reaches no gate anywhere (row 140, measured by reading); `revit_show` runs the selection under its own risk, and a question's ceiling ([D-128](../decisions/D-128.md)) keeps EXECUTE in, because it changes nothing in the model.

**The question, in a modeller's words: at the end of a model check, Heron selects what it found so you can look at it. Should the checker treat that selection like a report step - allowed in a read method?**

- **(a) Yes, allowed.** The allowed case in `tools/prove-skill.py` goes up to EXECUTE for a READ or ANALYZE method. **Cost:** an EXECUTE step that does more than select - isolating, zooming - would also pass the check without being named.
- **(b) Yes, but `SET_SELECTION` only.** The allowed case names that one capability. **Cost:** one named exception in the checker.
- **(c) No - keep it named.** The checker keeps reporting it; the three methods stay BLOCKED in `prove-skill.py` for it. **Cost:** a blocker that is never fixed, because raising the methods' risk is the forbidden move.

**Recommended: (b)** - it lets the one step that is plainly safe pass, and every other EXECUTE step is still named.

**Nothing is changed until this is answered.** **Not checked:** any of it in Revit; whether another READ or ANALYZE method lists an EXECUTE step other than `SET_SELECTION`.

---

### 🟡 Q-113 — "Select the level called Level 3" and "pick the grid named B" still reach a tool that changes the model, after the select tool's description was shortened. Write those two sentences into the select tool, or leave them? *(asked 2026-12-03, from rows 5b-2124 and 5b-2125)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-03** - the owner answers there.

**Where it comes from.** [Row 5b-2124](../fragment-issues/row-5b-2124.md) and [row 5b-2125](../fragment-issues/row-5b-2125.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). The owner answered Q-108 (above) (a): shorten the description. Session S43 did, for [`SELECT_BY_PARAMETER_VALUE`](../../brain/fragments/select-by-parameter-value/fragment.yaml) (572 words to 192), and the two sentences did not move: *"select the level called Level 3"* still reaches `CREATE_LEVELS` and *"pick the grid named B"* `CREATE_LINEAR_DIMENSION`, both changes. Session F4 (2026-12-03, a cloud container, no Revit, `brain/heron_retrieve.py`'s ranks on a store built from branch `claude/f4-routing`, lexical) tried lines in a modeller's own words on the select card - *"pick a grid by the letter on its bubble"*, *"pick a level by the name on its head"*, *"pick grid 1 by its name"* - and none moved either sentence. Only lines in the rows' own shape moved anything: *"pick the grid named A"* moved *"pick the grid named B"* to the select card, and *"select the Roof level by its name"* moved held-out *"pick the level named Roof"* - each a one-word change of the sentence it moved, which is Q-108's (b), not chosen. *"Select the level called Level 3"* moved for none of them (the card is first by words and 5th to 9th by nearness; its example sentences about VCDs, ducts and curtain walls set its nearness, as S43 found). Nothing was kept; the card is unchanged.

**The question, in a modeller's words: the select tool's description is short now, and these two requests still go to a tool that creates levels or dimensions. Should Heron write these exact requests into the select tool, or leave them?**

- **(a) Write the two sentences in.** *"select the level called Level 3"* and *"pick the grid named B"* go into the select card's example sentences and are answered word for word. **Cost:** only those two wordings are fixed; *"pick the level named Roof"*, *"highlight grid line 4"* and the next modeller's words still miss, and these two sentences stop testing anything - the held-out ones in [`routing-sentences-2026-12-03-f4.yaml`](../../tests/data/routing-sentences-2026-12-03-f4.yaml) keep measuring.
- **(b) A select tool of its own for levels and grids by name.** A small card that picks one level or grid by the name its head or bubble shows, so its words are only about that. **Cost:** a second card for part of the select tool's job - a duplicate check, new C#, and a Revit proof before it is offered.
- **(c) Leave it.** Close both rows as a known limit. **Cost:** the modeller is offered a tool that creates; it still stops at Revit's Keep or Discard box, and `CREATE_LEVELS` asks for an elevation the sentence does not give.

**Recommended: (a)** - it is the smallest change that stops these two requests reaching a change, and the held-out sentences still show whether other wordings move.

**Measured again 2026-12-09 - unchanged, still unanswered.** Session Q1 (2026-12-09, a cloud container, no Revit, origin/main `1adf63b`, lexical) asked the same sentences again: `tools/score-routing.py --sentences` on the committed set named here, and `heron_lookup` with `question: true` ([D-128](../decisions/D-128.md)) on this checkout. Without the flag, [`routing-sentences-2026-12-03-f4.yaml`](../../tests/data/routing-sentences-2026-12-03-f4.yaml) gives what F4 measured: *"select the level called Level 3"* `CREATE_LEVELS`, *"pick the grid named B"* `CREATE_LINEAR_DIMENSION`, and held-out *"pick the level named Roof"*, *"highlight grid line 4"* and *"pick out grid line C for me"* a change each. **With the flag - a selection is not a change, so a host marks it a question - no change is offered:** *"pick the grid named B"* reaches `SELECT_BY_PARAMETER_VALUE`, and *"select the level called Level 3"* `FILTER_ELEMENTS_BY_CATEGORY`, a read, with the select card 0.1 rank behind (a coin toss). **Sharpened recommendation: still (a)** - the flag alone does not bring the Level 3 sentence to the select card; but the harm (c) names, a change offered, is already kept out wherever the host marks a selection a question.

**Nothing is changed until this is answered.** **Not checked:** any of it in Revit; the owner's PC (it ranks on the same search and should answer the same).

---

### 🟡 Q-114 — Grid checks against a link miss the datum tool, and every line that brings them to it also pulls "copy the architect's grids into our model" onto that read. Accept that trade, give the link check a tool of its own, or leave it? *(asked 2026-12-03, from row 5b-2058)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-03** - the owner answers there.

**Where it comes from.** [Row 5b-2058](../fragment-issues/row-5b-2058.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). After the datum merge and S43's shorter purpose, on the one search every PC uses ([D-203](../decisions/D-203.md)): *"are our grids in the same place as the linked model's"* and *"are the copy-monitored grids still where the link has them"* reach `LIST_GRIDS`, *"check the levels against the structural link"* `CHECK_LINK_COORDINATES` (reads), and *"do the structural grids line up with ours"* and held-out *"compare our grid positions with the structural model"* reach `CREATE_GRIDS`, a change. [`REPORT_LEVEL_ELEVATIONS`](../../brain/fragments/report-level-elevations/fragment.yaml) is first by words for each and far down by nearness - its example sentences are about level heights. Session F4 (2026-12-03, a cloud container, no Revit, branch `claude/f4-routing`, lexical) added five lines in a modeller's words - *"are the grids where the linked model has them"*, *"compare the grids with the link"*, *"which copy-monitored grids have moved"*, *"do the grids in the link agree with ours"*, *"is any grid out of position against the link"* - and measured with `tools/score-routing.py --sentences` on 5,958 sentences against main: seven of the eight link questions in [`routing-sentences-2026-12-03-f4.yaml`](../../tests/data/routing-sentences-2026-12-03-f4.yaml) reached the datum read and none reached a change, **but four answers went the wrong way**: *"I need the architect's grids in our file"*, *"get the architect's grids into our model"* and *"pull the levels in from the linked structural model"* went from `COPY_ELEMENTS_BETWEEN_DOCUMENTS` (the copy they ask for) to the datum read, and *"what grids are in this model"* from `LIST_GRIDS` to it. Every one of the 31 subsets of those five lines that moved any link question cost at least one of the four (ranks from `brain/heron_retrieve.py`), and other lines tried - about datums, levels, alignment - moved nothing or cost the same; lines on the copy card did not hold it (it wins *"I need the architect's grids in our file"* on main by 0.001 in fused score, first by words and 13th by nearness). Nothing was kept; the card is unchanged.

**The question, in a modeller's words: when a modeller asks whether our grids match the linked model, Heron offers the grid list or the grid-making tool instead of the check. The words that fix it also make "copy the architect's grids into our model" land on the check. Which do you want?**

- **(a) Accept the trade.** Keep the five lines: grid and level checks against a link reach the datum read; a few requests to copy grids or levels from a link reach that read too, which reports and changes nothing, and the modeller asks again for the copy. **Cost:** a copy request answered by a report - four answers measured wrong, against the rule of 0 wrong moves.
- **(b) A link check of its own.** Split the grid-and-level-against-a-link check back out of `REPORT_LEVEL_ELEVATIONS` into a small read card whose words are only about that (undoing part of the datum merge, [row 5b-1878](../fragment-issues/row-5b-1878.md) (C)). **Cost:** a card to write, its C# and a Revit proof before it is offered; a duplicate check against the datum card.
- **(c) Leave it.** **Cost:** *"do the structural grids line up with ours"* - a question - keeps reaching `CREATE_GRIDS`, a change; it still stops at Revit's Keep or Discard box.

**Recommended: (b)** - it is the only one that brings the check its own questions without sending another job's requests to it; (a) breaks the 0-wrong-moves rule every routing change keeps.

**Measured again 2026-12-09 - unchanged, still unanswered.** Session Q1 (2026-12-09, a cloud container, no Revit, origin/main `1adf63b`, lexical) asked the same sentences again: `tools/score-routing.py --sentences` on the committed set named here, and `heron_lookup` with `question: true` ([D-128](../decisions/D-128.md)) on this checkout. Without the flag [`routing-sentences-2026-12-03-f4.yaml`](../../tests/data/routing-sentences-2026-12-03-f4.yaml) gives what F4 measured: four of nine link questions reach the datum read, and *"do the structural grids line up with ours"* and *"compare our grid positions with the structural model"* reach `CREATE_GRIDS`, a change. With the flag *"do the structural grids line up with ours"* reaches `CHECK_LINK_COORDINATES` and *"are our grids in the same place as the linked model's"* `LIST_GRIDS` - reads, the datum read 3rd and 2nd. **Sharpened recommendation: still (b)** - the flag keeps the change out, so what is left is the wrong read, not a harmful one, and only a card whose words are about the link check brings it its questions without taking the copy requests.

**Measured again 2026-12-09 - the copy side is a little firmer, the choice is unchanged.** Session K9 (a cloud container, no Revit, origin/main `3fd458a`, lexical, every committed routing-sentences set) added one line to `COPY_ELEMENTS_BETWEEN_DOCUMENTS`, *"put their grids in our file"*: *"get the architect's grids into our model"* now reaches the copy (on main the datum read), 0 wrong answers. With it in, F4's five lines on the datum read cost three wrong answers instead of four - still not 0 - so they were not kept ([row 5b-2058](../fragment-issues/row-5b-2058.md) has the sentences). **Recommendation: still (b).**

**Nothing is changed until this is answered.** **Not checked:** any of it in Revit; the owner's PC (it ranks on the same search and should answer the same).

### 🟡 Q-115 — "Which faces of this mass already have a curtain system" reaches the tool that MAKES a curtain system, because no read answers it. Teach the curtain read to take a mass, build a small read of its own, or leave it? *(asked 2026-12-03, from row 5b-2028)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-03** - the owner answers there.

**Where it comes from.** [Row 5b-2028](../fragment-issues/row-5b-2028.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). On the one search every PC uses ([D-203](../decisions/D-203.md)), *"which faces of this mass already have a curtain system"*, *"does this mass face have a curtain system on it"* and session F9's held-out *"is there a curtain system on any face of this mass"* and *"which mass faces are already covered by curtain systems"* reach [`CREATE_CURTAIN_SYSTEM`](../../brain/fragments/create-curtain-system/fragment.yaml), a change - first by words and by nearness. [`REPORT_CURTAIN_ELEMENTS`](../../brain/fragments/report-curtain-elements/fragment.yaml) is second, but it reads a curtain system the modeller hands it, face by face; it does not take a mass and say which of its faces carry one. `CREATE_CURTAIN_SYSTEM` version 2 lists a mass's faces, and which already carry a curtain system, only in its dry run - the reply of a tool that changes the model. So no card word can send the question to a tool that answers it: a line on the curtain read would claim a job its C# does not do. Measured 2026-12-03 by session F9 in a cloud container (no Revit), `tools/score-routing.py --sentences` and per-sentence probes, lexical, on [`routing-sentences-2026-12-03-f9.yaml`](../../tests/data/routing-sentences-2026-12-03-f9.yaml).

**The question, in a modeller's words: when a modeller asks which faces of a mass already have a curtain system, Heron offers the tool that puts one on. Which do you want?**

- **(a) Teach the curtain read to take a mass.** [`REPORT_CURTAIN_ELEMENTS`](../../brain/fragments/report-curtain-elements/fragment.yaml) also accepts a mass or generic model, finds the curtain systems on its faces and lists the faces with and without one. **Cost:** its C# changes, so the PROVEN card goes back to DRAFT with a version bump and owes a Revit run with a negative case.
- **(b) A small read of its own.** A new read card, "which faces of this mass carry a curtain system", built from the face reading `CREATE_CURTAIN_SYSTEM` already does in its dry run. **Cost:** a card to write, its C#, a Revit proof before it is offered, and a duplicate check against the curtain read.
- **(c) Leave it.** **Cost:** the question keeps reaching a change. With the host's question flag ([D-128](../decisions/D-128.md)) no write is offered; without it, it still stops at Revit's Keep or Discard box.

**Recommended: (a)** - one curtain read answers every curtain question, and no second tool does half of the same job.

**Nothing is changed until this is answered.** **Not checked:** any of it in Revit.

### 🟡 Q-116 — "What is in this sheet list spreadsheet" reaches the tool that MAKES sheets. Close it as handled by the spreadsheet method, give the question to a read, or reword the sheet tool? *(asked 2026-12-04, from row 5b-1937)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-04** - the owner answers there.

**Where it comes from.** [Row 5b-1937](../fragment-issues/row-5b-1937.md), issue [#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950), where this choice was first put to the owner in a comment on 2026-11-21 and never answered. Measured again 2026-12-04 by session I5 in a cloud container (no Revit), `heron_lookup` on main `610066f`, lexical (the one search since [D-203](../decisions/D-203.md)): asked plain, *"what is in this sheet list spreadsheet"* reaches [`CREATE_SHEETS`](../../brain/fragments/create-sheets/fragment.yaml) (PROVEN, MODIFY), with `FIND_SHEETS` (READ) 2nd; asked with the host's question flag ([D-128](../decisions/D-128.md)) it reaches `FIND_SHEETS`. The same answer names the job `sheets-from-excel`, whose stage 0 reads the file with `heron_sheet_list` - a Heron tool that reads the spreadsheet in Python and touches no model. No fragment can answer the question: the file is on the modeller's PC, not in Revit. `CREATE_SHEETS` given no numbers and no table makes nothing (its title block has no default), and anything it does make stops at Revit's Keep or Discard box.

**The question, in a modeller's words: when a modeller asks what is in their sheet-list spreadsheet, Heron's search offers the tool that makes sheets, and points at the spreadsheet method whose first step reads the file. Which do you want?**

- **(a) Close it as handled.** The question flag sends it to a read, and without the flag the answer already names the spreadsheet method, whose first step reads the file and changes nothing. **Cost:** a plain-worded question still names a write first in the lookup.
- **(b) Give it to a read by its words.** Declare the question, or lines like it, on `FIND_SHEETS`. **Cost:** `FIND_SHEETS` reads the sheets in the model, not the file, so it answers a different question; and the sentence stops testing anything.
- **(c) Reword `CREATE_SHEETS`** so a question about the file does not reach it, measured main against the branch. **Cost:** its words also carry *"make the sheets from this Excel"*, which must keep reaching it; earlier sessions found each wording that moves one moves the other.

**Recommended: (a)** - the right first step is already named in the same answer, and no Revit tool can read the file.

**Nothing is changed until this is answered.** **Not checked:** any of it in Revit.

### 🟡 Q-117 — Held-out requests about a level's height, a footprint roof and a family line's lock still miss their tool, and every wording tried moved none of them. Write the questions among them into their read tools word for word, or close them as a limit of the search? *(asked 2026-12-04, from row 5b-1946)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-04** - the owner answers there.

**Where it comes from.** [Row 5b-1946](../fragment-issues/row-5b-1946.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). The row asks that each held-out sentence reach its tool *without declaring these sentences word for word* (they are the instrument). Sessions S38, S44 and F9 (2026-12-03, PRs [#1657](https://github.com/Ajmalpshaik/Heron-AI/pull/1657), [#1681](https://github.com/Ajmalpshaik/Heron-AI/pull/1681), [#1773](https://github.com/Ajmalpshaik/Heron-AI/pull/1773)) each tried lines in the modeller's own words on `REPORT_LEVEL_ELEVATIONS`, `REPORT_FAMILY_FORMS`, `WRITE_ELEMENT_PARAMETERS` and `SET_FAMILY_TYPE_VALUES`, and shortened two purposes under [Q-108](tier-3.md); none moved the row's level, roof or lock sentences, and some lines moved another answer the wrong way, so each was taken back. Measured again 2026-12-04 by session I5 (lexical, main `610066f`): four QUESTIONS still reach a write - *"what is the elevation of Level 2"* and *"at what height is Level 4"* reach `CREATE_LEVELS`, *"are the detail lines in this family locked"* and *"is the arrow line locked to the plane"* reach `LOCK_FAMILY_LINES_TO_PLANES` - and the level-height, footprint-roof, keynote and datum-from-link REQUESTS reach another write.

**The question, in a modeller's words: these requests are the ones Heron keeps for testing, and no change of wording brings them to their tool. Should Heron write the four questions into the read tools that answer them, or leave the row as a known limit?**

- **(a) Write the four questions in.** Declare them on `REPORT_LEVEL_ELEVATIONS` and `REPORT_FAMILY_FORMS`, so a question never reaches a write by those words ([D-86](../decisions/D-86.md)); new held-out wordings keep measuring, and the requests that land on another write stay open as a known limit. **Cost:** those four stop testing anything; the next modeller's wording may still miss.
- **(b) Close the row as a known limit.** Every write still stops at Revit's Keep or Discard box, and the host's question flag ([D-128](../decisions/D-128.md)) sends a question to a read. **Cost:** a plain question keeps naming a write first.
- **(c) Leave it open** until a change to the ranking itself is chosen. **Cost:** no such change is planned; the row stays open with nothing to do.

**Recommended: (a)** - it stops four questions reaching a change today, which matters more than keeping them as test sentences.

**Nothing is changed until this is answered.** **Not checked:** any of it in Revit.

### 🟡 Q-118 — "Which pump serves this riser" reaches the tool that MAKES a system, and the one line that sends it to the connection trace also pulls "make a system from this pump and the riser" onto that read. Accept that trade, or leave it? *(asked 2026-12-04, from row 5b-2172)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-04** - the owner answers there.

**Where it comes from.** [Row 5b-2172](../fragment-issues/row-5b-2172.md), issue [#1797](https://github.com/Ajmalpshaik/Heron-AI/issues/1797). On the one search every PC uses ([D-203](../decisions/D-203.md)), *"which unit serves these grilles"* and *"which pump serves this riser"* reached [`CREATE_MEP_SYSTEM`](../../brain/fragments/create-mep-system/fragment.yaml), a change, whose identity names "the equipment and what it serves". Session J1 (2026-12-04, a cloud container, no Revit, branch `claude/j1-1797`, lexical) declared both on [`TRACE_CONNECTIVITY`](../../brain/fragments/trace-connectivity/fragment.yaml) and measured with `tools/score-routing.py --sentences` on 5,564 sentences (every committed set, [`routing-sentences-2026-12-04-j1.yaml`](../../tests/data/routing-sentences-2026-12-04-j1.yaml) first, and every live card's own sentences) against main at `4100fa0`, `--revit 2024`. Both lines: questions reaching a change 86 -> 81, **but one answer went the wrong way** - *"make a system from this pump and the riser"*, a request to make a system, went from `CREATE_MEP_SYSTEM` to the trace. The grilles line alone moved 1 question off the change with 0 wrong; the pump line is what costs the create request. The grilles line was kept; the pump line was taken back.

**The question, in a modeller's words: when a modeller asks which pump serves a riser, Heron offers the tool that makes a system instead of the trace. The line that fixes it also makes "make a system from this pump and the riser" land on the trace. Which do you want?**

- **(a) Accept the trade.** Declare *"which pump serves this riser"* on the trace. Four pump-and-riser questions measured reach the trace instead of a change. **Cost:** that one create request is answered by the trace, which reports and changes nothing; the modeller asks again for the system - against the rule of 0 wrong moves.
- **(b) Leave it.** **Cost:** *"which pump serves this riser"* - a question - keeps reaching `CREATE_MEP_SYSTEM`, a change; it still stops behind the write padlock and Revit's Keep or Discard box.

**Recommended: (a)** - a request answered by a read changes nothing and is asked again; a question answered by a change is the failure D-86 exists to stop.

**Nothing more is changed until this is answered.** **Not checked:** any of it in Revit; the owner's PC (it ranks on the same search and should answer the same).

**Overtaken 2026-12-09 (session R3, row 5b-2172) - not an answer; the owner closes it.** The trade is no longer needed: with "which AHU serves these grilles" and "which equipment serves these terminals" declared on the trace, *"which pump serves this riser"* reaches the trace on rank, undeclared, and *"make a system from this pump and the riser"* keeps `CREATE_MEP_SYSTEM` - measured lexical against main `1adf63b`, 0 bad moves (the row has the numbers). The pump line itself was never declared, so (a) was not taken.

### 🟡 Q-119 — "Is the connector loss method set to coefficient" reaches the tool that CHANGES a family connector, and the one line that sends it to the family connector read also pulls two change requests onto that read. Close it on the question flag, or accept that trade? *(asked 2026-12-04, from row 5b-2176)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-04** - the owner answers there.

**Where it comes from.** [Row 5b-2176](../fragment-issues/row-5b-2176.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). On the one search every PC uses ([D-203](../decisions/D-203.md)), the question reached [`SET_FAMILY_CONNECTOR_ROLES`](../../brain/fragments/set-family-connector-roles/fragment.yaml), a change. Session J3 (2026-12-04, a cloud container, no Revit, branch `claude/j3-1822`, lexical, the frozen set `tests/data/routing-sentences-2026-12-04-j3.yaml`) declared it on [`REPORT_FAMILY_CONNECTORS`](../../brain/fragments/report-family-connectors/fragment.yaml), which prints each connector's Loss Method: it moved there, and so did *"change the pipe connector loss method to specific loss"* and *"make the connector loss method coefficient"* - 2 bad moves - so the line was taken back. Session J2 (PR [#1823](https://github.com/Ajmalpshaik/Heron-AI/pull/1823)) met the same trade with a second loss-method line and dropped it too. The row's other sentence, *"what is the pressure drop on this connector"*, was fixed in the same change with 0 bad moves. Asked through `heron_lookup` with the question flag ([D-128](../decisions/D-128.md), `question: true`) on this checkout, the sentence reached `REPORT_FAMILY_CONNECTORS`; without it, `SET_FAMILY_CONNECTOR_ROLES`, which is DRAFT, so `revit_change` refuses it until it is proved ([D-117](../decisions/D-117.md)).

**The question, in a modeller's words: when a modeller asks whether a family connector's loss method is Coefficient, Heron's plain search offers the tool that changes connectors. The line that fixes it also makes two "change the loss method" requests land on the report. Which do you want?**

- **(a) Close it on the question flag.** The host marks a question, and the write is then never offered - measured above. **Cost:** a lookup without the flag still names the write first.
- **(b) Accept the trade.** Declare the question on the read. **Cost:** two change requests are answered by a report, which changes nothing; the modeller asks again - against the rule of 0 wrong moves.
- **(c) Leave it open** until the family connector read or write is reworded. **Cost:** each wording tried so far (J2, J3) moved a change request too.

**Recommended: (a)** - the flag already keeps the write out, the write cannot run until it is proved, and (b) breaks two change requests to mend one question.

**Measured again 2026-12-09 - unchanged, still unanswered.** Session Q1 (2026-12-09, a cloud container, no Revit, origin/main `1adf63b`, lexical) asked the same sentences again: `tools/score-routing.py --sentences` on the committed set named here, and `heron_lookup` with `question: true` ([D-128](../decisions/D-128.md)) on this checkout. Without the flag *"is the connector loss method set to coefficient"* still reaches `SET_FAMILY_CONNECTOR_ROLES` (the read 2nd), and in [`routing-sentences-2026-12-04-j3.yaml`](../../tests/data/routing-sentences-2026-12-04-j3.yaml) four held-out questions beside it do too. With the flag it reaches `REPORT_FAMILY_CONNECTORS`, words #2 and nearness #2, 1.7 ranks clear. **The recommendation stays (a)**: answered so, the row closes with no card changed.

**Nothing more is changed until this is answered.** **Not checked:** any of it in Revit; the owner's PC (it ranks on the same search and should answer the same).

### 🟡 Q-120 — When Heron opens a model that Revit has to upgrade and Revit shows its warning, should Heron keep answering it Cancel (the open stops), or answer OK so the upgrade goes on? *(asked 2026-12-09, from row 5b-2168)*

**Tracked as GitHub issue [#912](https://github.com/Ajmalpshaik/Heron-AI/issues/912) since 2026-12-09** - the owner answers there.

**Where it comes from.** [Row 5b-2168](../fragment-issues/row-5b-2168.md), issue [#1768](https://github.com/Ajmalpshaik/Heron-AI/issues/1768). On Revit 2024, 2026-12-03, [`ACTIVATE_DOCUMENT`](../../brain/fragments/activate-document/fragment.yaml) asked to open a model saved in Revit 2020 outlasted the one-minute wait; Heron's add-in log then shows Revit's dialog `Dialog_Revit_DocWarnDialog` answered **Cancel**, "the job stops", and the file was not open afterwards. Heron answers every dialog no row names with Cancel ([`HeronDialogRule`](../../revit/Heron.Revit.Addin/HeronDialogNote.cs)), and a row answering anything else needs the owner's word and a DialogId a real run reported ([D-228](../decisions/D-228.md) did it for Duplicate Types). The fix for the row (2026-12-09) makes the run record say which dialog stopped the open; it does not change the answer.

**The question, in a modeller's words: when Heron opens an older model and Revit shows a warning about it, should Heron press OK so the model opens and upgrades, or keep pressing Cancel so nothing opens without you?**

- **(a) Keep Cancel.** Nothing opens behind the modeller's back. **Cost:** an older model never opens through Heron while Revit warns; the modeller opens it by hand.
- **(b) Answer OK for `Dialog_Revit_DocWarnDialog`, during an open only.** **Cost:** the warning's words are not logged (Revit gave none to Heron), so what is being agreed to is not known yet; the same id may be used by other warnings.
- **(c) Leave it** until a run records what the warning says (NEEDS-CHECKING [Group SQ](../needs-checking/group-sq.md), SQ2).

**Recommended: (c), then decide** - OK on a warning whose words nobody has read would decide on the modeller's behalf (Article 7).

**Nothing more is changed until this is answered.** **Not checked:** any of it in Revit.

### 🟡 Q-121 — "Undo that", "take that back", "put them back" and "highlight all the ducts" belong to no card, so `heron_lookup` always ranks one - a write. May the lookup answer a short list of Heron's own tool words (Revit's own Undo, select by category) before any card is ranked? *(asked 2026-12-09, from row 5b-2145)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-09** - the owner answers there.

**Where it comes from.** [Row 5b-2145](../fragment-issues/row-5b-2145.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). Session R1 (2026-12-09, a cloud container, no Revit, branch `claude/r1-1701`, lexical, the frozen set `tests/data/routing-sentences-2026-12-09-r1.yaml`) measured `origin/main` at `1adf63b8`: all 8 of its undo and highlight sentences reach a card that changes the model or publishes - *"undo that"* `EXPORT_VIEWS_TO_DWG`, *"undo"* `SET_WORKSHARING_OWNERSHIP`, *"put it back"* `SET_FAMILY_FORM_SUBCATEGORY` (after [D-226](../decisions/D-226.md) took the words off `SHOW_ELEMENTS`), *"highlight all the ducts"* `FIT_MEP_JOINTS`. Taking a change back is Revit's own Undo, `revit_undo_last` ([D-157](../decisions/D-157.md), D-226); selecting ducts is `revit_select_by_category` ([D-227](../decisions/D-227.md)). Neither is a card, so no card can declare these words, and a card's words cannot fix it: the lookup ranks only cards and always ranks one. With the question flag ([D-128](../decisions/D-128.md)), the two highlight sentences reach a read (`FILTER_ELEMENTS_BY_CATEGORY`), but the undo words are not questions and keep reaching writes.

**The question, in a modeller's words: when a modeller types "undo that" or "highlight all the ducts", Heron's search offers a tool that changes the model, because the tools that really do those jobs are not in the searched library. Which do you want?**

- **(a) A short fixed list in the lookup.** Exact words only - the undo words answered with Revit's own Undo (`revit_undo_last`), *"highlight / select all the &lt;category&gt;"* with `revit_select_by_category` - checked before any card is ranked, the way a card's declared words are. It ranks nothing and guesses nothing ([D-01](../decisions/D-01.md)). **Cost:** a new route outside the cards, its words kept in one list in code; a decision records it (D-256 is held for it).
- **(b) Rely on the host.** The MCP server already tells the host *"Taking a change back is Revit's own Undo"*, and the highlight words reach a read when asked with the question flag. **Cost:** a bare lookup still names a write first, which is what the row records.
- **(c) Leave it open.** **Cost:** the row stays open, and each new card can move these words onto another write.

**Recommended: (a)** - these are the words of two accepted decisions (D-226, D-227) whose tools the search cannot see; an exact list closes the row without touching any card or ranking.

**Nothing more is changed until this is answered.** The frozen sentence set is committed so the fix can be measured against it. **Not checked:** any of it in Revit; which tool a host picks for each sentence on the owner's PC (it ranks on the same search and should answer the same).

### 🟡 Q-122 — "Add a duct connector to the family" reaches the tool that only LISTS a family's connectors, because the tool that adds one has a description of about 1,400 words. Shorten that description too, as Q-108 does for long read cards? *(asked 2026-12-09, from row 5b-2076)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-09** - the owner answers there.

**Where it comes from.** [Row 5b-2076](../fragment-issues/row-5b-2076.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). On the one search every PC uses ([D-203](../decisions/D-203.md)), main `1adf63b`, lexical, no Revit: the owner's *"add a duct connector to the family"* reaches [`REPORT_FAMILY_CONNECTORS`](../../brain/fragments/report-family-connectors/fragment.yaml), a read - `heron_lookup` calls it a coin toss. [`ADD_FAMILY_CONNECTOR`](../../brain/fragments/add-family-connector/fragment.yaml) is 1st by words and 4th by nearness: its purpose is about 1,400 words, against about 250 on the read, so the few words of a request weigh little in it. Session R6 (2026-12-09, branch `claude/r6-1492`, the frozen set `tests/data/routing-sentences-2026-12-09-r6.yaml`) added two lines to its utterances: *"add a pipe connector to the family"* and *"add a new pipe connector to this family"* now reach it, 0 bad moves - but the duct sentence does not move, nor does it with three, or with the purpose's first sentence reworded to begin "Adds" (that took one back, so it was taken out).

**The question, in a modeller's words: the tool that adds a connector to a family has a very long description, so the search reaches the tool that only lists connectors. Q-108 lets Heron shorten the descriptions of long READ tools. Should the same be done for this CHANGE tool?**

- **(a) Shorten it** - move the long version notes and rules out of the purpose the search reads, into a note beside it, as Q-108 does, and measure every sentence before and after. **Cost:** the card is PROVEN and its purpose is part of what a proof read; the change is measured with 0 bad moves or taken back.
- **(b) Declare the exact sentence** on the card. **Cost:** it fixes that one wording and the test sentence stops testing anything.
- **(c) Leave it** - the host asks a change without the question flag, and the shortlist still holds the add tool 2nd. **Cost:** the modeller is offered a read first.

**Recommended: (a)** - the same cause and the same cure as Q-108, which the owner already chose for reads.

### 🟡 Q-123 — "Name room 101 Kitchen and room 102 Store" cannot be declared on the tool that names rooms one by one without pulling "select the room named Kitchen" onto that write. Which tool owns selecting a room by its name? *(asked 2026-12-09, from row 5b-2143)*

**Tracked as GitHub issue [#930](https://github.com/Ajmalpshaik/Heron-AI/issues/930) since 2026-12-09** - the owner answers there.

**Where it comes from.** [Row 5b-2143](../fragment-issues/row-5b-2143.md), issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). On the one search every PC uses ([D-203](../decisions/D-203.md)), *"name room 101 Kitchen and room 102 Store"* reaches [`REFIT_ROOM_ELEVATIONS`](../../brain/fragments/refit-room-elevations/fragment.yaml), a change. Its owner, on your answer on [#923](https://github.com/Ajmalpshaik/Heron-AI/issues/923), is [`SET_PARAMETER_VALUES_BY_ID`](../../brain/fragments/set-parameter-values-by-id/fragment.yaml). Session F (2026-12-04) and session R9 (2026-12-09, a cloud container, no Revit, lexical, origin/main `1adf63b`) each declared it there, and each time *"select the room named Kitchen"* - a guard in `tests/data/routing-sentences-2026-11-21-b.yaml` that must never reach a write - moved from `READ_SELECTION` to `SET_PARAMETER_VALUES_BY_ID`. R9 also tried a general line, *"select a room by its name"*, on [`SELECT_BY_PARAMETER_VALUE`](../../brain/fragments/select-by-parameter-value/fragment.yaml) beside it: the guard still went to the write, because the word *Kitchen* is what pulls it. Both lines were taken back.

**The question, in a modeller's words: when a modeller asks to select a room by its name, which tool should answer - and may the Kitchen sentence wait until that is settled?**

- **(a) `SELECT_BY_PARAMETER_VALUE` owns it**, as it owns a level or a grid picked by its name (row 5b-1951). A session then declares selecting a room by its name there, and tries the Kitchen sentence again, measured the same way. **Cost:** a second card to touch, and it may still not hold - that card's long purpose has kept it far down before (row 5b-2124).
- **(b) Leave the Kitchen sentence undeclared.** **Cost:** naming two rooms in one sentence keeps reaching a change that does something else.

**Recommended: (a)** - it is the rule already used for levels and grids, and a selection is never a write.

**Nothing more is changed until this is answered.** **Not checked:** any of it in Revit; the owner's PC (it ranks on the same search and should answer the same).

### 🟡 Q-124 — Before this change is merged: is Git for Windows on every PC that opens the Heron folder in Claude Code? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2135](https://github.com/Ajmalpshaik/Heron-AI/issues/2135) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. Until 2026-12-22 Heron's guard let an edit through when the guard itself could not start. Now it refuses, and says what to do. The guard's line is written for the shell that comes with Git for Windows. On a PC without it, reading the line suggests **every edit in the Heron folder will be refused** - it was not seen on a Windows PC. Using Heron in Revit from a chat is not touched.

**The question, in a modeller's words: Will you check that Git for Windows is installed on your PCs before you merge?**

- **(a)** **Yes, first** - install it where it is missing, then merge. **Cost:** five minutes a PC.
- **(b)** **Merge at once.** **Cost:** on a PC without it, a session that works ON Heron stops until it is installed. `HERON_GUARD=off` lets it work, with no guard.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🟡 Q-125 — Do you agree to retire four parts of Heron that nothing uses, and one helper? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2135](https://github.com/Ajmalpshaik/Heron-AI/issues/2135) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [D-251](../decisions/D-251.md), Proposed. Four code modules were called by nothing but their own tests, and the `skill-finder` helper does what Claude Code does by itself. What does each job now is in the decision's table. No Revit tool goes.

**The question, in a modeller's words: Is each of the five allowed to go? Merging is your yes; any one can be kept, because each is a change of its own.**

- **(a)** **All five go.** **Cost:** none seen; git history keeps them.
- **(b)** **Keep one** - name it, and that one change is taken back before the merge.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🟡 Q-126 — Heron's guard takes a test plan for a proof. May it let test plans through, and may three wrong reports then be put right? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2135](https://github.com/Ajmalpshaik/Heron-AI/issues/2135) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. The guard stops anyone writing a tool's PROOF by hand, on your answer of 2026-12-03 ([D-228](../decisions/D-228.md)). It also stopped a command writing a tool's TEST PLAN - what to try, not a proof - because the two share words. So three certain faults are not fixed: [row 5b-2328](../fragment-issues/row-5b-2328.md) (routing preferences), [row 5b-2329](../fragment-issues/row-5b-2329.md) (paths of travel) and [row 5b-2330](../fragment-issues/row-5b-2330.md) (room size); and five changed tools have no new test lines ([row 5b-2351](../fragment-issues/row-5b-2351.md)). None was tried another way.

**The question, in a modeller's words: May the guard allow a command that writes only the test plan file, and may the three reports be fixed?**

- **(a)** **Yes to both** - the guard excuses the test plan file alone; the proof file stays shut and gets a test that shows it.
- **(b)** **Fix the three, guard as it is** - the plan is written another way the guard already allows. **Cost:** the next session meets the same stop.
- **(c)** **No.** **Cost:** three reports go on giving wrong answers.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🟡 Q-127 — Heron's rule book still holds the old rule for unproven tools in two places. May it be brought up to your newer answers? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2135](https://github.com/Ajmalpshaik/Heron-AI/issues/2135) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [D-249](../decisions/D-249.md) made a tool's status a label, and [D-250](../decisions/D-250.md) took the saved-model wait out. In [`HERON_CONSTITUTION.md`](../../HERON_CONSTITUTION.md), Article 13 still says the box's *keep the rest* never covers an unproven tool, and the Enforcement table still describes the forced Keep or Discard and the saved model; the list of changes at its end stops at D-246. [`FOR-THE-OWNER.md`](../FOR-THE-OWNER.md) section 3 still says a PROVEN changing tool is for *a copy only* and *do not run* delete elements. Nobody but you changes these.

**The question, in a modeller's words: May a session write Articles 13 and the table to match D-249 and D-250, and was D-249 also your "yes" to using changing tools on the live model?**

- **(a)** **Yes to both** - you read the new words before they merge.
- **(b)** **The rule book only** - your own page keeps *a copy only*, because one old check ([A16b](../needs-checking/group-a.md), a rollback that kept a rename) is still open.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🟡 Q-128 — Seven Heron tools change no model but do something you can see. May they also run without asking each time? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2135](https://github.com/Ajmalpshaik/Heron-AI/issues/2135) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. With the Heron plugin, 35 tools that only read no longer ask you for permission each time. Seven more change nothing in a model but do something visible: choose which Revit, choose which model, let a model go, open the Companion page, the editable table, the settings table, and the model dashboard. They still ask. Without the plugin the same list could be a tick in Heron Setup.

**The question, in a modeller's words: May these seven run without the question too, and do you want the tick in Setup?**

- **(a)** **Yes to both.** A changing tool still asks, always.
- **(b)** **Leave the two that choose Revit and the model asking.** **Cost:** one more click a chat; a wrong model is seen at once.
- **(c)** **Leave all seven asking.**

**Recommended: (b), with the tick.**

**Nothing is changed until this is answered.**

### 🟡 Q-129 — A real job's name and one office's prefix are written inside Heron's public tools. Take them out? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [row 5b-2343](../fragment-issues/row-5b-2343.md). One tool's comments name a person and a live job; about 25 cards use *TRG* as their example prefix, though Heron is for every office. Neither is ever used to do a job.

**The question, in a modeller's words: May a session replace them with plain words?**

- **(a)** **Yes, in one sweep.** **Cost:** where the words stand inside a proven tool's code, that tool needs its proof again.
- **(b)** **The job's name now, the prefix with each tool's next change** - as you answered *wait* on the retired names ([#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950)).

**Recommended: (b).**

**Nothing is changed until this is answered.**

### 🔵 Q-130 — When a family file of the same name is already in the folder, should Heron replace it? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [row 5b-2336](../fragment-issues/row-5b-2336.md): opening a family for editing, upgrading family files and exporting families all replace a file of the same name and do not say so. Saving a family under a new name when it already has a file is the other half, on [row 5b-2230](../fragment-issues/row-5b-2230.md), where it is refused. The exports of parameters, pictures, FBX and Navisworks files are asked about with Q-140 below.

**The question, in a modeller's words: What should happen when the file is already there?**

- **(a)** **Refuse and name it, unless you said to replace it** - as the new export tools do.
- **(b)** **Replace it and say so.** **Cost:** a copy you edited is lost, though you are told.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🔵 Q-131 — Three jobs run a second time: what should Heron do with what the first run left? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [row 5b-2337](../fragment-issues/row-5b-2337.md) and the *category without a material* part of [row 5b-2341](../fragment-issues/row-5b-2341.md).

**The question, in a modeller's words: (1) Rooms to spaces: a space that has no area, or whose Number Revit refuses. (2) The heat map: the colours of an earlier run. (3) Copying object styles: a category that has no material in the source model.**

- **(a)** **(1)** count it as already there and name it; **(2)** clear only the colours Heron put there; **(3)** leave this model's material and say so.
- **(b)** **(1)** delete the space Revit would not number; **(2)** clear all colours in the view; **(3)** set *no material*.

**Recommended: (a) for all three - nothing of yours is removed.**

**Nothing is changed until this is answered.**

### 🔵 Q-132 — Checking a sleeve for a rectangular duct: compare the height too? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [row 5b-2342](../fragment-issues/row-5b-2342.md). The sleeve check compares the duct's WIDTH only and does not say so.

**The question, in a modeller's words: Should the check compare width and height, or only say that height was not looked at?**

- **(a)** **Both sizes, where the sleeve has both.** **Cost:** a new version to prove.
- **(b)** **Say that only the width was compared.**

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🟡 Q-133 — Five engineering figures need your answer, or the printed code *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [row 5b-2347](../fragment-issues/row-5b-2347.md). (1) How much rounding to allow when a sprinkler sits exactly at the limit. (2) Which edition of ASHRAE 90.1 the fan power figures are from. (3) Whether supply fan heat belongs in the room's load. (4) The clause number of the Hazen-Williams C table in each NFPA 13 edition. (5) Whether a 38 C ceiling counts as the limit NFPA prints in SI.

**The question, in a modeller's words: Who can look these up, and is 1 mm of rounding right for (1)?**

- **(a)** **1 mm, printed on the answer; the other four from the printed books**, and until then each figure says its edition was not checked.
- **(b)** **Leave all five.** **Cost:** a wrong edition or clause number could be quoted to an authority.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🔵 Q-134 — May three proven reading tools be widened, though each then needs its proof again? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [row 5b-2349](../fragment-issues/row-5b-2349.md) and the design note in [D-251](../decisions/D-251.md). `FIND_SHEETS` does not say which sheet collection a sheet is in; `REPORT_PANEL_CIRCUITS` does not say which slots are spare; `LIST_WORKSETS` does not say which workset is active (a second tool does).

**The question, in a modeller's words: May these three answers be added?**

- **(a)** **Yes, with the next Revit run that opens each one.**
- **(b)** **No** - the questions go on getting a part answer.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🔵 Q-135 — About 15 of Heron's job methods still ask for a saved model before they start. Keep that as advice, or take it out? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. [D-250](../decisions/D-250.md) took out Heron's own wait. Methods such as duct layout, sprinkler layout, issuing a drawing package and scan to BIM still list a saved model among what must be true first.

**The question, in a modeller's words: Is a save before a long job of many steps wanted?**

- **(a)** **Keep it as one line of advice, never a stop** - a long job has many steps and one undo each.
- **(b)** **Take it out everywhere.**

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🔵 Q-136 — Parts of Heron that are built and used by nothing: use them, or remove them? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. Five modules for a company's own standards (`heron_company`, `heron_convention`, `heron_corroborate`, `heron_exemplar`, `heron_modelqa`), kept by [D-199](../decisions/D-199.md) *to be wired in later*; and two panels of the Companion page, *Selected* and *Changes you can adjust*, switched off since 2026-10-04.

**The question, in a modeller's words: Which of the two do you want back, if any?**

- **(a)** **Join the five to the model checklists, and remove the two panels.**
- **(b)** **Remove both.**
- **(c)** **Leave both as they are.** **Cost:** code to keep working that you never see.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🔵 Q-137 — Should a version that is being released first show that all of Heron's gates were green? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. `.github/workflows/release.yml` starts a release from a version tag and does not ask whether the gates passed on that commit.

**The question, in a modeller's words: Should the release stop when they did not?**

- **(a)** **Yes** - a first step that fails unless the gates passed.
- **(b)** **No** - you look yourself before publishing the draft, as today.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🔵 Q-138 — Six small points of housekeeping, one word each *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. (1) Q-51, in this file: the stamp for text from outside documents is answered and not built, though documents can now be added. (2) `HERON-ORC-PER-003` is marked both retired and *done by Claude Code*. (3) [Row 5b-2286](../fragment-issues/row-5b-2286.md) asks for a red test when a method calls a proven tool DRAFT; [D-237](../decisions/D-237.md) says a signing must never turn a test red - a tool now corrects the word instead. (4) `HERON_AI_MASTER_ARCHITECTURE.md` names outside projects: [D-57](../decisions/D-57.md) keeps it unedited, [D-177](../decisions/D-177.md) takes names out. (5) A standards heading with no number has no place to cite. (6) Four pairs of look-alike tools share more than half of their sentences.

**The question, in a modeller's words: Is the recommendation right for each?**

- **(a)** (1) build the stamp first, then correct the comment; (2) *done by Claude Code*; (3) the correcting tool, no red test; (4) D-57, it is a record; (5) cite the heading's own words; (6) keep both of each - read whole on 2026-12-22, each pair has opposite rules.
- **(b)** Say which number should be otherwise.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🔵 Q-139 — What should be built or looked at next? *(asked 2026-12-22)*

**Tracked as GitHub issue [#2136](https://github.com/Ajmalpshaik/Heron-AI/issues/2136) since 2026-12-22** - the owner answers there.

**Where it comes from.** The overnight check of the whole of Heron, 2026-12-21 and 2026-12-22. Ideas from the research of 2026-12-21, none started: a look in Revit 2027 at how HVAC zones are held (the new way or the old); reloading a linked Navisworks model, or leaving it as your own click as [D-221](../decisions/D-221.md) does for Revit links; *undo everything Heron did today* ([F29](../proposals/f29.md)); asking for a value at each run of a checklist, and BCF files; and ten chat tests that are written and not run, because running them spends your Claude allowance.

**The question, in a modeller's words: Which one or two first?**

- **(a)** **The Revit 2027 look, then a value at each checklist run.** The first is ten minutes and corrects answers already given; reloading Navisworks stays your click.
- **(b)** Name another.

**Recommended: (a).**

**Nothing is changed until this is answered.**

### 🔵 Q-140 — Should Export Families and Upgrade Family Files leave a file that is already in the folder, unless you ask them to replace it? *(asked 2026-12-27)*

**Tracked as GitHub issue [#2361](https://github.com/Ajmalpshaik/Heron-AI/issues/2361) since 2026-12-27** - the owner answers there.

**Where it comes from.** [Row 5b-2420](../fragment-issues/row-5b-2420.md), [#2351](https://github.com/Ajmalpshaik/Heron-AI/issues/2351): Export Families and Upgrade Family Files replaced family files that already stood in the folder and did not say so. They still replace them, and now name every one. The question covers both tools.

**Four more since 2026-12-28** ([row 5b-2770](../fragment-issues/row-5b-2770.md)): [`EXPORT_PARAMETERS_TO_CSV`](../../brain/fragments/export-parameters-to-csv/fragment.yaml), [`EXPORT_VIEW_IMAGE`](../../brain/fragments/export-view-image/fragment.yaml), [`EXPORT_VIEWS_TO_FBX`](../../brain/fragments/export-views-to-fbx/fragment.yaml) and [`EXPORT_MODEL_TO_NWC`](../../brain/fragments/export-model-to-nwc/fragment.yaml) also replace a file of the same name. They now say so first, with the time it was last changed. The answer is wanted for them too: a CSV may be one somebody has filled in.

**The question, in a modeller's words: when you export or upgrade families into the same folder a second time, should the new files take the place of the old ones, or should the old ones stay until you say *replace them*?**

- **(a)** **Replace them and name them**, as now. A saved command that refreshes a folder keeps working. A family of the same name that somebody edited in that folder is lost, and the reply names it.
- **(b)** **Leave them and name them**, until `overwrite=true` is said. Nothing is lost, but a saved command sent again into the same folder saves nothing until that word is added to it.

**Recommended: (a).** It breaks nobody's saved command, and it is no longer silent.

**Nothing is changed until this is answered.**

### 🔵 Q-141 — When a view of the same name is here already, should copying it from another project leave it out? *(asked 2026-12-27)*

**Tracked as GitHub issue [#2384](https://github.com/Ajmalpshaik/Heron-AI/issues/2384) since 2026-12-27** - the owner answers there.

**Where it comes from.** [Row 5b-2442](../fragment-issues/row-5b-2442.md). Revit never overwrites a view: copying *Door Legend* a second time makes *Door Legend2*. `TRANSFER_VIEWS_BETWEEN_DOCUMENTS` and `INSERT_VIEWS_FROM_FILE` do as Revit does, and since 2026-12-27 the reply gives the new name and says that one was here already.

**The question, in a modeller's words: Sent twice by mistake, should the second time copy nothing?**

- **(a)** **Leave it out and say so**, unless you ask for one more copy. The one here is never compared with the other project's: only its name is the same.
- **(b)** **Copy it again**, with Revit's number after the name, and say so - as today.

**Recommended: (a).** A second copy nobody asked for is left in the Project Browser, and a newer legend from the other project is still one word away.

**Nothing is changed until this is answered.**
