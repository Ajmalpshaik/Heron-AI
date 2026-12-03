# Retrieval — what was measured, and when

**Quote this file, never a remembered figure.** Every line records the library size it was taken at,
because a retrieval number without a corpus size is not comparable to anything.

That rule is not theoretical. The owner's earlier library had **three different accuracy figures in
circulation at once** because the early scores recorded no model, no chunk size and no corpus size, and
the library grew underneath them. This file exists so that cannot happen here.

---

## "show me every duct in the model" → `FRG-ELE-001`

One query, tracked across every library size so far. It is the query Steps 10 and 11 were built against,
so it is the one with history.

| Date | Fragments | By words | By nearness | Fused | Backend |
|---|---|---|---|---|---|
| 2026-08-28 | 7 | top 3 | top 3 | **1st** | `lexical` |
| 2026-08-29 | 14 | 3rd | 5th | 4th | `lexical` |
| 2026-08-29 | 17 | 3rd | not in the top 5 | 5th | `lexical` |
| 2026-08-29 | 19 | 3rd | not in the top 5 | 5th | `lexical` |
| 2026-08-30 | 25 | 3rd | not in the top 5 | 5th | `lexical` |
| 2026-08-30 | 28 | **5th** | **not in the top 5** | **not in the top 5** | `lexical` |
| 2026-08-30 | 30 | 5th | not in the top 5 (**15th of 30**) | not in the top 5 | `lexical` |
| 2026-08-30 | 32 | **7th of 32** | not in the top 5 (**17th of 32**) | not in the top 5 | `lexical` |
| 2026-08-31 | 47 | 12th of 47 | not in the top 5 | not in the top 5 | `lexical` |
| 2026-08-31 | 59 | **17th of 59** | **36th of 59** | **20th of 59** | `lexical` |
| 2026-09-10 | 360 | outside the first 100 | **19th** | not in the shortlist | **`model`** |
| 2026-09-11 | 360 | **118th of 360** | **194th of 360** | not in the shortlist | `lexical` |

**At 59 the decline is no longer just the duct filter sinking - the shortlist itself has stopped being
made of fragments that fairly claim the sentence.** The top five are now `dimension-mep-runs`,
`find-views`, `set-selection`, `find-sheets`, `dimension-family-instances`. `set-selection` has a real
claim on *"show me"*. **`find-sheets` and the two dimensioning fragments have no claim on this sentence
at all**, and two of them WRITE to the model.

That is a different and worse finding than the earlier rows, which recorded one fragment ranking badly
while the shortlist stayed sensible. It is recorded here rather than asserted away: `test_retrieve.py`
had a check that at least two fragments with a real claim came back, and at 59 that check FAILS. It was
narrowed once at 7 fragments and again at 28. **Narrowing it a third time would be the measurement
protecting itself**, so the claim was withdrawn instead and this paragraph carries what actually
happened.

The spread across those five is **0.0023** - one rank of fusion is 0.00026 - so they are close but no
longer the flat tie the 28-fragment row described. Ordering among them is still not ranking in any
meaningful sense.

---

## Intrusion: who turns up in shortlists they have no claim on

Measured 2026-08-31, 59 fragments, 330 utterances, `lexical` backend, by
[`tools/check-intrusion.py`](../tools/check-intrusion.py) - **run the tool, do not quote these
numbers.** `check-routing.py` asks whether each fragment wins its OWN sentences; that is a per-fragment
question and says nothing about the shortlist a user sees. This asks the opposite.

| Fragment | In shortlists it does not own | Purpose length |
|---|---|---|
| `find-sheets` | 58 of 330 | 291 words |
| `align-mep-elevation` | 52 of 330 | 182 words |
| `dimension-family-instances` | 42 of 330 | 438 words |
| `move-to-ray-hit` | 42 of 330 | 122 words |
| `snap-to-grid` | 41 of 330 | 146 words |

**The obvious explanation was tested and is wrong.** Purposes here run 21 to 523 words and the whole
purpose is indexed, so length looked like the cause:

    correlation(purpose words, intrusions) = 0.313

Weak, and the counter-examples are decisive rather than marginal: `set-selection` has the SHORTEST
purpose in the library and one of the highest intrusion counts, while `group-by-assembly` has one of the
longest and intrudes on nothing. **Shortening prose would not have fixed this**, and that is worth
having measured before somebody spends a day doing it.

What the top of the list shares is generic phrasing - *"show me..."*, *"which ... are in this model"*,
*"what ... do we have"*. Every one is a real sentence a modeller says and none may be taken away to buy
a number. So the finding is about the retrieval layer rather than any fragment, which is where
[D-101](../docs/DECISIONS.md) arrived from the other direction, and **A7** - the trained embedding
backend, never yet run here - is the thing that would separate *"show me the drawing list"* from
*"show me every duct"*.

**The words route held 3rd from 7 to 25 fragments, then stepped to 5th at 28 and stayed there. The
nearness route collapsed early and has stayed collapsed.** At 17 it ranked a *move* fragment first for a
question about ducts; at 19 the duct filter is still outside the shortlist, and `report-findings` ranked
first after fusion at every size from 14 to 25. No meaning-based encoder would do either.

> This paragraph read *"flat at 3rd across every size measured"* until 2026-08-30, and it had been false
> since the 28-fragment row was added directly above it. The correction is recorded rather than quietly
> made because it is the exact failure this file was written to prevent, occurring **inside this file**:
> a summary sentence ageing past the table it summarises. The two sections below explain the step; the
> sentence a reader meets first must not contradict them.

The rows at 17, 19 and 25 are worth reading together: **the library grew by nearly half and nothing
moved.** Words 3rd, nearness absent, fused 5th, three times running. The degradation is not a slope that
will keep sliding - it fell off between 7 and 14 and has been flat ever since.

That is a more useful shape than a decline. A slope would mean the corpus is diluting a working signal
and would eventually need a bigger index or a smaller pool. A cliff followed by a flat line means the
built-in backend has **no useful signal for this question at all** past a handful of fragments, and no
amount of tuning the retrieval around it will help. Only `A7` will.

That is not a defect in the fragments and it is not retrieval "getting worse" in general — it is exactly
what [`heron_embed.py`](heron_embed.py) measures the built-in backend to be: **character n-grams, not
meaning**. More fragments means more of them score spuriously close.

> **"Collapsed" is about THIS QUESTION, not about the route.** The 169-sentence sweep at the bottom of
> this file measures the same backend putting the right fragment first 60% of the time and in the top
> three 82% of the time, when the question names one fragment. Read the two together: the backend handles
> vocabulary overlap and fails at disambiguation, and this query is a disambiguation question.

**`A7` is the fix, and it has never run.** It needs a network that can reach a model host — no Revit and
no Windows. On the evidence above it is no longer a nice-to-have: it is the difference between a search
that finds the right fragment and one that finds a fragment.

**It ran on 2026-09-06, on the owner's PC** - [NEEDS-CHECKING `A7`](../docs/needs-checking/group-a.md),
done - and this file's first `model` numbers are the 2026-09-10 section below.

### The fused scores are effectively tied, which matters more than the ranks

At 14 fragments the top five spanned **0.0021**, where one rank of fusion is **0.00026**. The order among
them is noise rather than ranking. A reader who takes the top hit as "the answer" is reading a coin toss.

### Two thresholds this crossed

- **The pool.** `heron_retrieve` ranks against a pool of 20. Below that the nearness route returns every
  eligible fragment, so *"both routes agree"* is true of everything — including a question about cats —
  and the answer says so. **The library passed 20 on 2026-08-29** (21 eligible, counting a test's own
  synthetic fragments), so agreement is starting to be real evidence. `tests/test_retrieve.py` reported
  that as a failure first, which was the system working.
- **The assertions.** Two tests were rewritten twice as the library grew, which was the signal that they
  were measuring the CORPUS rather than the backend. They now assert the backend's weakness as an
  **absence** — the nearness route does *not* find the duct filter in its top 3 — which is stable as
  fragments are added and **will fail when `A7` lands**. That failure is the thing worth being told
  about.

---

## 2026-08-30 — the words route moved, and it was not corpus size

The keyword route sat at **3rd across five measurements** — 7, 14, 17, 19 and 25 fragments. At 28 it is
**5th**, and the duct filter has left the fused shortlist entirely.

**The cause is vocabulary collision, not dilution.** Three visibility fragments were added, and
`isolate-elements` declares *"show me just these"* among its phrasings. The query begins *"show me"*. It
now ranks **first**, and `set-elements-selection` is second.

**The retrieval is not wrong. The question is ambiguous.** *"Show me every duct in the model"* can
reasonably mean *which* ducts (a filter), or *put them on the screen* (isolate, or select). Three
fragments now fairly claim that sentence, and no ranking of fragments can settle it — because the
sentence is filter-**then**-show, and a composition is what a **skill** names, not a fragment.

[docs/27](../docs/27-build-order.md) reached that conclusion once already, at 7 fragments, and retired an
assertion for it. This is the same finding arriving with much more force: the query has been measuring
the wrong layer since, and at 28 fragments that is no longer arguable.

**What to do about it, and what not to.** Do not rewrite `isolate-elements`' phrasings to protect this
measurement — *"show me just these"* is exactly what somebody says when they want an isolate, and taking
it away would make the isolate unfindable to buy a number. The answer is that this query belongs to the
**skill** layer, and the measurement here should follow a query that genuinely names one fragment.

**Two things this does NOT change.** The nearness route is still absent, still for the reason recorded
above. And `A7` is still the fix for that half — this finding is about the OTHER route, and the two are
independent.

---

## 2026-08-30 — 30 fragments, and the collision prediction held

Two more view fragments were added (`RESET_GRAPHIC_OVERRIDES`, `SET_CATEGORY_GRAPHICS`) and the words
route **did not move**: 5th at 28, 5th at 30.

That is worth more than another flat row, because the finding above made a claim that could be wrong.
It said the drop from 3rd to 5th was **vocabulary collision** — `isolate-elements` claiming *"show me
just these"* — and not the view area growing. Those two explanations predict different things. Dilution
predicts that any further view fragment pushes the duct filter down again. Collision predicts that a view
fragment which does **not** claim the query's words costs nothing.

Neither new fragment says *"show me"*. The rank held. **The collision explanation predicted that and the
dilution explanation did not**, so the earlier conclusion is now tested rather than merely reasoned.

**The nearness route was measured precisely this time, and the number is worth having: 15th of 30.**
Dead centre. Not "absent because the shortlist is short" — actually mid-pack out of the whole eligible
library, which is what no signal looks like when you measure it rather than infer it. Every earlier row
recorded only *"not in the top 5"*, which is compatible with 6th; this one is not.

### Two defects in the measuring tool, found by measuring

Neither changes a number above. Both would have corrupted a future line.

- **An empty store printed `nothing matched`.** On a fresh machine `heron_retrieve.py` answered a
  question against a store holding nothing, and said the same words it says for a genuine miss. A line
  in this file recorded from that would be a measurement of an empty database, indistinguishable from a
  measurement of the library. It now refuses, names the store as empty, and points at the rebuild.
- **An unknown flag became part of the question.** `--rebuild` is not a flag this tool has, so it was
  searched for as text, matched nothing, and printed the same `nothing matched`. It is now refused by
  name.

Both are the same shape as the failure this whole file exists to prevent: **a tool that answers when it
should decline.** A wrong number gets caught eventually; a plausible number taken on a broken run gets
quoted for months.

---

## 2026-08-30 — a second instrument, and it corrects the headline

At 32 fragments the tracked query moved again: the duct filter is **7th by
words**, pushed down by `CREATE_DUCT` and `SET_MEP_SIZE` declaring *"duct"* in
phrasings of their own. That is the third time this one query has moved for a
reason that is nothing to do with the backend, and it is the last time it will
be asked to carry the measurement alone.

### The instrument that replaced it

[`tools/check-routing.py`](../tools/check-routing.py) asks **every fragment's own
declared utterances** back to the search and checks the fragment that claimed the
sentence comes back first. 169 sentences across 32 fragments, measured 2026-08-30:

| | #1 | top 3 |
|---|---|---|
| by words | **156 of 169 (92%)** | **169 of 169 (100%)** |
| by nearness | 102 of 169 (60%) | 138 of 169 (82%) |

**Read this as a LOWER BOUND and nothing more.** A fragment's own phrasing shares
vocabulary with its own indexed text, so a pass is close to circular — it shows
lexical overlap working, never meaning. A **failure** is the real information:
another fragment now outranks it for words it claimed, so a request phrased that
way lands somewhere else, silently.

### And it corrects something this file has been saying

The rows above are summarised as the nearness route having **collapsed**, on the
evidence of one query where it ranks the answer dead centre of the library. That
reading is too strong, and the 169-sentence sweep is what shows it: the same
backend puts the right fragment **first 60% of the time and in the top three 82%
of the time** when the question names one fragment.

So the accurate statement is narrower and more useful than "collapsed":

> The built-in backend handles **vocabulary overlap**. It does not handle
> **disambiguation**. Given words that appear in one fragment's phrasings it
> finds that fragment; given a sentence several fragments fairly claim, it
> returns noise.

That sharpens what `A7` is for. It is not needed to look a fragment up — the
built-in backend already does that acceptably. It is needed for the case where
the words alone do not decide, which is exactly the case a character n-gram
model cannot reach and a trained encoder can. The earlier framing would have had
somebody expect `A7` to improve every lookup; it should be expected to change
the contested ones.

### What the sweep found, and what was done about it

Sixteen sentences were claimed by one fragment and answered by another. **Three
were genuine errors and were corrected; thirteen were left alone**, and the split
is the point.

Corrected, because the utterance was wrong rather than unlucky:

- `FILTER_ELEMENTS_BY_ID` claimed *"what is connected to that duct"* and *"trace
  from this element"*. Those are `TRACE_CONNECTIVITY`'s sentences. Turning ids
  into elements is the **first step** of that job, and a fragment claiming the
  whole sentence is the composition mistake this file keeps arriving at.
- It also claimed *"check these elements"*, which is a QA sentence.
- `OVERRIDE_GRAPHICS_IN_VIEW` claimed *"do the grayout"* and *"do the grayout for
  MEP"* — the **skill's** sentences, which the skill declares. And it claimed
  *"grey the background"*, which changed owner when the background became
  category work: **the search had already moved that sentence to the category
  fragment on its own**, which is retrieval agreeing with a design decision
  rather than being corrected into it.

That took the words route to **100% in the top three**: every fragment is now
reachable for every sentence it claims. The remaining thirteen are all #2 or #3 —
`copy` against `mirror` for *"copy them across"*, `hide` against
`category visibility` for *"I do not want to see the ceilings here"*, `rotate`
against `flip` for *"the diffuser is the wrong way round"*. Those are real
ambiguities in English, not defects, and several want the owner's judgement about
which he means.

**What was NOT done, and the tool exits 0 to keep it that way:** no utterance was
weakened to buy back a rank. Taking *"show me just these"* away from the isolate
fragment would make the isolate unfindable in order to protect a number, and a
checker that failed a build over a collision would teach exactly that habit.

---

## 2026-09-11 — 360 fragments, and the two backends compared at the same size

**This file had eleven rows, every one `lexical`, the last at 59 fragments, while the library stood at
360.** That is the drift it was written to prevent, happening to it. Two rows above close it.

```bash
python brain/heron_scope.py --rebuild
python brain/heron_embed.py                    # says which backend answered
python brain/heron_fragment.py                 # the library size
python brain/heron_retrieve.py "show me every duct in the model" --revit 2024
```

### The row this file still does not have, and why

**No measurement on the `model` backend was taken today.** The container this was run in refuses
`huggingface.co` — the proxy answers `403` to `CONNECT`, so no weights can be fetched and
`heron_embed.py` reports `Backend: lexical`. That is the **same block `heron_embed.py` recorded on
2026-08-28**, still in force, and it is a fact about **one container** rather than about Heron.

The `2026-09-10 / model` row above was carried across from a RAG working note (§3), retired
2026-09-12, where it was measured on a machine that could reach a model. **It now lives in this file
and nowhere else** - see the 2026-09-10 section above. **It is not re-derived here and must not
be quoted as if it were** — its words column reads *"outside the first 100"* because that run capped
its list at 100.

### What comparing the two rows actually shows

**Same query. Same corpus size. Two backends.** That is the comparison the working note (retired
2026-09-12) said nothing had, because the jump
from 59 to 360 moved corpus size and backend at once and neither number separated them.

| Route | `lexical` at 360 | `model` at 360 | Reading |
|---|---|---|---|
| words | 118th of 360 | outside the first 100 | **The same, and it must be** — the words route is FTS5 and does not touch the embedding backend at all. Two runs agreeing where they cannot differ is a small check on both |
| nearness | **194th of 360** | **19th** | **The trained encoder is worth roughly ten places in a hundred here.** Middle of the library against the top fifth |

**So the degradation on the words route is CORPUS SIZE and the improvement on nearness is the
BACKEND.** At 59 the duct filter was 17th of 59 by words (29%); at 360 it is 118th of 360 (33%). It is
sinking in proportion to the library rather than falling out of it.

**And the query is still the wrong instrument, which this file decided on 2026-08-30 and still means.**
*"Show me every duct in the model"* is filter-then-show — a composition, which is what a **skill**
names, not a fragment. Three fragments fairly claim it. It is kept for continuity with the rows above
it and for nothing else.

### Both checkers, run at 360 for the first time

`check-routing.py` and `check-intrusion.py` were last recorded at **32** and **59** fragments. Both
exit 0 at 360, on `lexical`:

```bash
python tools/check-routing.py
python tools/check-intrusion.py
```

| | 2038 declared utterances, 360 fragments, `lexical` |
|---|---|
| words route | **#1 for 81%**, top three for **96%** |
| nearness route | **#1 for 54%**, top three for **73%** |
| worst intruder | `FRG-VIEW-094` `arrange-tags-to-view-edges`, in **64** shortlists it does not own |
| correlation(purpose words, intrusions) | **0.151** |

**The words route reached 100% in the top three once, at 59 fragments, and it is 96% at 360.** That is
thirteen times the library for four points, and the four points are **not** a licence to reword
anything: the section above this one says what is never the answer, and it still is not.

**Neither number is comparable to a `model` run, because there is not one.** Both tools report the
backend they ran on, which is the whole reason they print it.

---

---

## 2026-09-11 — how contested a shortlist is, and why no floor was set

**Stage 0b** of the RAG plan: retrieval now reports how contested its answer was — the winner's lead
and the shortlist's spread in units of **one rank of fusion**, how many candidates both routes found,
and the two magnitudes fusion discards. `heron_retrieve.Contest`, and `tests/test_contest.py`.

The plan also asked for two things built on the same measurement: **drop a candidate with no claim**
(R-56) and **refuse a question nothing covers** (R-58). **Neither was built, and this is the
measurement that says why.**

Twelve questions — six about BIM, six with no BIM content at all — at 360 fragments on `lexical`:

| | winner's lead | words route matched | best bm25 | best nearness |
|---|---|---|---|---|
| six BIM questions | 2.1 – 8.1 ranks | 265 – 360 of 360 | −4.27 – −10.37 | 0.19 – 0.59 |
| six not about BIM | 0.9 – 29.9 ranks | 245 – 360 of 360 | −0.00 – −6.59 | 0.15 – 0.47 |

**Every column overlaps.** *"How do I bake sourdough bread"* has the **widest winning gap of all
twelve** and the second most selective words route. *"Tag every mechanical equipment"* is less near
than *"what is the best food for a cat"*. **A floor anywhere on any of these four columns cuts a real
question in order to reach an unreal one.**

**Why the fused score could never have been the answer.** Reciprocal rank fusion keeps **order** and
discards **strength** by construction, so two shortlists look alike from the outside however different
their contents. The cat question's top candidate scores **0.0254**; the tracked duct question's scores
**0.0246**. The cat question scores **higher**.

**Why the other two columns fail is not a surprise either, once it is said out loud.**
`heron_embed.py`'s own docstring says of the built-in backend: **"IT IS NOT MEANING."** Asking it to
tell a duct from a cat is asking it for the one thing it states it cannot do. And `_fts_query` joins
words with `OR` so a missing word cannot empty a result — correct for a lookup, and it means a sentence
made of ordinary English matches most of the library. *"What is the best food for a cat"* matched
**360 of 360**, because *what*, *is*, *for* and *a* are in every fragment.

> **So the floor is not set, and that is a result rather than a postponement.**
> [R-60](../docs/work-notes/plans/rag/01-requirements.md) says the floor is derived from a measurement
> and from nothing else. This is the measurement, and it says **not on this backend**. The run belongs
> on the `model` backend, where nearness is meaning — and that needs a machine that can reach
> `huggingface.co`.
>
> **A first shape was reported and then withdrawn by measuring more.** At three questions the words
> route looked selective for real questions and not for unreal ones. At twelve it does not. **Three
> questions is an observation; the twelve are the measurement**, and the first version of this note
> said the opposite of what the second one says.

**What was NOT done, deliberately.** No keyword list of BIM words (R-60) — it would be wrong the week
it was written. No classifier in `brain/` (R-62) — [D-01](../docs/DECISIONS.md) gives classifying to
the host. And no floor chosen to make the twelve questions sort nicely, which is
[R-55](../docs/work-notes/plans/rag/01-requirements.md) and the same refusal that kept *"show me just
these"* on the isolate fragment three times above.

---

## 2026-09-11 — the first document measurement, and it is a weak one on purpose

**R-33: document retrieval gets its own measurement from its first day**, so that this half never
reaches the state the fragment half nearly did — working, trusted, and unmeasured.

**13 chunks, two documents, `lexical` backend.** Six questions asked the way a modeller would ask
them, each with the clause it should return:

| Asked | Wanted | Got |
|---|---|---|
| how thick should duct insulation be | 9.1.1 | **9.1.1** |
| do I need a vapour barrier over insulation | 9.1.2 | **9.1.2** |
| what fall for a soil drain | 12.1 | **12.1** |
| what category should ducts carry | 4.1.2 | **4.1.2** |
| when do ducts not need insulating | 4.1.1 | 9.1.1, then **4.1.1** |
| what gradient for drainage | 12.1 | **12.1** |

**P@1 five of six. Recall@3 six of six.**

### Read the caveats before the numbers, because they are larger than the numbers

- **The documents were written for the tests, by the same hand that wrote the questions.** They use
  the vocabulary the questions use. **This is the weakest kind of measurement there is** and it is
  recorded as a baseline to beat, never as evidence that chunking works. The real measurement is one
  real numbered section, and S-4 is still open.
- **13 chunks is below the pool of 20**, so *"both routes agree"* is true of everything here — the
  system says so itself in every answer, which is R-61 doing its job on the document side from the
  first run.
- **`lexical` again.** The trained backend needs `huggingface.co`, still refused here.

### The one miss is the more interesting row

*"When do ducts not need insulating"* wanted the exception in **4.1.1** and got **9.1.1** first — the
other document's insulation clause, which also carries an exception. **Both documents say something
true about when insulation is not required.** That is not a retrieval defect; it is
[R-24](../docs/work-notes/plans/rag/01-requirements.md) in miniature — two sources with a claim on
one question — and today ranking silently picks one. **Recorded rather than tuned**, because the
answer to it is *surface the conflict*, which is Stage 8.

---

## 2026-09-11 — the first fabrication rate, and the mechanism that was measured out

**R-54: a fabrication rate is recorded with its date, its corpus size and ITS THRESHOLDS**, because
without the thresholds beside it the number is not comparable to the next one. `brain/heron_ground.py`,
`tests/test_ground.py`.

**6 chunks, one document, `lexical` backend.** Twelve claims against the clauses they cite — six true,
six invented:

| | flagged | checked |
|---|---|---|
| six TRUE claims | **0** | 4 |
| six FALSE claims | **6** | 6 |

**No false positives. Every invention caught.** Two of the six true claims carried no fact at all and
were **skipped rather than checked** — R-50, and it is why the denominator is 4 and not 6.

**Thresholds in force:** `quote 0.90 coverage` · `reference, numeric, paraphrase — no ratio gate`.

### The mechanism that was measured and rejected, which is the more useful half

The first version of this check flagged on a **similarity ratio** against a per-kind threshold. It got
**two of the six false claims wrong** — *"insulated to 25mm except within 10m"* against a source saying
**3m**, and *"density 96 kg/m3"* against a source saying **48** — because the prose around the number
was nearly identical and the ratio carried them over the line. **One character is the whole
fabrication, and a ratio is at its blindest exactly there.**

So the ratio was measured properly, on six true paraphrases and six wrong claims all carrying a fact
the source did carry:

| | range |
|---|---|
| six true paraphrases | **0.222 – 0.682** |
| six wrong claims | **0.204 – 0.588** |

**They overlap almost entirely.** *"25mm insulation is required on ducts"* — true — scores **0.222**,
**below** *"drainage shall fall at 25mm"* at **0.236**. Any threshold on that column either flags a
modeller's own wording or passes a wrong claim, and flagging a modeller's own wording is what
[R-51](../docs/work-notes/plans/rag/01-requirements.md) exists to prevent.

**So the ratio is reported and never enforced**, and what catches an invention is structural:

> **An added fact is a flag, whatever the ratio says.** A number, a dimension, a gradient or a clause
> reference the source does not carry is invented, and no amount of surrounding agreement vouches for
> it.

### And one gate that survived, because a quotation is a different claim

A claim in quotation marks asserts it **IS** the source's words, so the right question is not *how
similar* but **is it in there** — the share of the quoted text appearing verbatim in the source:

| | coverage |
|---|---|
| true quotations | **1.000, 1.000** |
| misquotations | **0.265, 0.167** |

A clean separation with nothing between. **0.90 is not tuned to that gap** — it is what *"these are
the source's words"* means, allowing an ellipsis and nothing more.

> **This is not [R-55](../docs/work-notes/plans/rag/01-requirements.md) being bent.** R-55 forbids
> lowering a threshold to reduce flags. What changed here is the **mechanism**, and it changed because
> a measurement said the old one did not work — which is the one reason this repository accepts, and
> the same method that settled the graph route at six settings.

### Read the caveats, they are larger than the numbers

- **Twelve claims, hand-written, against a document written for the tests by the same hand.** This is
  a baseline to beat, not evidence the check is right.
- **`lexical` again** — though this check does not use an embedding at all, so the backend affects
  only which clauses the packet carried.
- **It proves the answer did not invent the numbers in it. It does not prove the answer is good.**
  Those are different claims and only the second one needs a person.

---

## 2026-09-11 — the document graph's density, and the route that still has no vote

**Stage 5 begins with a count, not with code**, because the same idea over the **fragment** graph was
measured at six settings and **lost every one** ([31 research](../docs/31-research.md)) — and
the property that decided it was **density**: a median of **50** neighbours per fragment, **worst
230**, so *"the neighbours of the best hit"* was a large slice of the library added as competitors.

**A document graph is a different graph, so the finding does not transfer. The test that decided it
does.** `heron_graph.document_density()`:

| | fragments | documents |
|---|---|---|
| chunks / fragments counted | 360 | **62** |
| **median neighbours** | **50** | **7** |
| **worst** | **230** | **12** |
| isolated | — | 1 |

**An order of magnitude sparser, and for a reason that is intelligible rather than lucky.** A
fragment providing `IList<Element>` composes with most of the library — that is what made it dense.
**A clause cannot do that.** Its neighbours are its one parent, the clauses sharing that parent, its
own children, and the clauses its text names. **The document's own numbering bounds the count**, and
no clause can be the parent of two hundred others unless the document really does number them that
way — in which case they really are its subsections.

### So the route is built and it still has NO WEIGHT, which is step 4 exactly

`heron_graph.document_neighbours()` derives three kinds of edge — **parent**, **sibling**, and a
clause whose **text names another clause's number**. The third is the only reason a graph route is
worth considering at all: *"labelling shall be in accordance with 21.3.1"* links two clauses that
share no subject and no vocabulary, so neither the words route nor the nearness route can find it.

**Nothing in retrieval reads any of it**, and a test asserts that. Fusion still has exactly two
weighted routes. **An edge route gets no vote until a measurement earns it one — the same bar the
nearness route had to clear**, and the same bar `34 §2.13` set for the fragment graph before it
failed.

### What this count is NOT

**62 chunks, in four documents, all written for these tests by the same hand.** The density is
*structurally* bounded, which is the part that generalises; the *number* is about this corpus. A real
QCS section with thirty clauses under one subsection would push the median up — and still nowhere
near 50.

**So the gate is passed provisionally and the weight is not granted.** Granting it needs a tracked
question set on a real corpus, and a question set over documents this session wrote would measure the
documents rather than the route.

**D-40 holds: every edge is derived on demand.** There is no edge table, and a test asserts there is
none — a stored document edge is a cache that goes stale the moment a document is re-ingested.

---

## 2026-09-11 — Stage 7: the re-ranker seam, and the half of it that cannot be measured here

**Stage 7 asks for a before and an after at the same corpus size. Only the before exists, and this
section is about being clear which is which.**

`brain/heron_rerank.py` is the seam: a cross-encoder reads the top ~20 (question, passage) pairs
together and may re-order them, which neither existing route can do because both score the question
and the passage separately. `tests/test_rerank.py` is the check.

### What was measured — 2026-09-11, 360 fragments, backend `lexical`, re-ranker `absent`

`show me every duct in the model`, Revit 2024:

| | |
|---|---|
| re-ranker reported | **`absent`** — printed by the tool, on the line under the route |
| best | `FRG-SEL-030` `ZOOM_TO_ELEMENTS`, **0.0246** |
| winner's lead | **2.1 rank(s)** |
| shortlist spread | 31.6 rank(s) |
| found by both routes | 3 of 5 |
| best bm25 / best nearness | −4.3609 / 0.4924 |

**The top score and the winner's lead are IDENTICAL to the Stage 0b run above** — 0.0246 and 2.1
ranks, recorded before this file existed. That is the result: **with nothing installed the seam is
inert, and it was checked against a recorded number rather than asserted in a docstring.**

Its cost, on the same machine and the same question:

| | |
|---|---|
| a whole `retrieve()` | **0.0074 s** (mean of 20) |
| the seam, re-ranker absent, over 20 candidates | **0.000004 s** (mean of 200) |
| share of one query | **0.05 %** |

So the four-microsecond path builds twenty passage strings it then throws away, because `scores()` is
asked before anything knows whether a backend exists. **Measured rather than tidied**: removing it
would put a second place in the code that decides whether a re-ranker is present, and 0.05 % of a
query is not a reason to have two.

### What was NOT measured, and it is the half Stage 7 is actually about

**No cross-encoder has ever run in this repository.** The weights need `huggingface.co`, and the
container this was written in refuses it:

```
$ curl https://huggingface.co/api/models/...
curl: (56) CONNECT tunnel failed, response 403
```

Re-checked 2026-09-11. `pypi.org` answers 200 from the same container, so this is that host's policy
and not a broken network — the same block `heron_embed.py` recorded on 2026-08-28, still in force.

**Nothing was estimated to fill the gap, and no number from a stub was written down as a result.**
`tests/test_rerank.py` injects a stub scorer to prove the plumbing — that the order changes, that at
most twenty pairs are scored, that a backend which throws is absorbed. A stub's opinion about which
clause answers a question is this session's opinion wearing a model's clothes, and a re-ranker's whole
claim is that it improves an order. **An improvement nobody measured is a feeling.**

> **The after belongs on a machine that can reach a model**, at 360 fragments and 62 chunks, on the
> same tracked question and the same twelve of the Stage 0b run. `A10` in
> [`docs/NEEDS-CHECKING.md`](../docs/NEEDS-CHECKING.md) is that run.

**The after was taken on 2026-09-24, in a cloud session that reaches `huggingface.co`** - the
2026-09-24 section below. It re-ordered as built, made picking a tool worse and put the right
clause first on the one document question.

### The size, announced before anything downloads

`python brain/heron_rerank.py` prints the package, what it is for, **500 MB to 2 GB**, and
`pip install --user`, and it needs no network to print any of it — which is the only way an
announcement can come before the download it is warning about (R-77, R-42, D-01). The figure is the
one [R-79](../docs/work-notes/plans/rag/01-requirements.md) records from the field reading on
2026-09-10; it is **not** measured here, because measuring it needs the host that is blocked.
`pip download --no-deps sentence-transformers torch` is the command that confirms it.

---

## 2026-09-10 — the first `model` backend numbers ever recorded, 360 fragments

**Moved here 2026-09-12 from `docs/work-notes/plans/rag/03-working-note.md` §3, when that note was
retired.** It was held there because the track *"has not yet earned a section in this file"*; the track
is finished, so the measurement belongs where every other measurement lives. **Recorded as taken, not
re-run** — the container that produced it could reach `huggingface.co` and the one retiring the note
cannot, and a borrowed number presented as today's run is the drift this file exists to prevent.

```bash
python brain/heron_embed.py                     # Backend: model
python brain/heron_fragment.py | tail -3        # 360 well-formed, 180 PROVEN
python brain/heron_retrieve.py "show me every duct in the model" --revit 2024
```

**`show me every duct in the model`, Revit 2024, 360 fragments, backend `model`:**

| Fragment | Status | Score | Found by |
|---|---|---|---|
| `FRG-MEP-031` `SELECT_BY_INSULATION` | PROVEN | 0.0318 | words #3 + nearness #3 — both agree |
| `FRG-SEL-009` `SELECT_BY_HOST` | DRAFT | 0.0278 | words #13 + nearness #11 |
| `FRG-MEP-030` `SELECT_BY_MEP_SYSTEM` | PROVEN | 0.0254 | words #18 + nearness #20 |
| `FRG-VIEW-002` `ISOLATE_ELEMENTS` | DRAFT | 0.0164 | words #1 |
| `FRG-MEP-003` `CREATE_DUCT` | DRAFT | 0.0164 | nearness #1 |

The duct filter itself, `FRG-ELE-001`, measured by `test_embed.py`: **`#- of 100` by words, #19 of 100
by nearness.** Against the last recorded line — 2026-08-31, 59 fragments, `lexical` — **17th of 59 by
words, 36th of 59 by nearness.**

### How to read that, and how not to

**Two variables moved at once.** The corpus went 59 → 360 *and* the backend went `lexical` → `model`.
Neither number separates them and no honest reading of this pair can. `check-routing.py` and
`check-intrusion.py` are what separate them, and **neither has been run on the trained backend.**

**`#- of 100` means outside the first hundred, not 360th** — the list is capped at 100. A real
degradation on the words route, and not as large as it looks.

**The nearness route improved.** 36th of 59 is mid-library; 19th of 100 is the top fifth. That is the
trained encoder doing something the character n-grams did not.

**This query was already retired as an instrument, and that still holds.** This file concluded on
2026-08-30 that *"show me every duct in the model"* is **filter-then-show — a composition, and a
composition is what a skill names, not a fragment.** Three fragments fairly claim that sentence, so a
poor result here is partly the question being asked of the wrong layer. **It must not be reported as
the trained backend failing.** Kept for continuity with the earlier rows and nothing more.

**One thing is worth a second look regardless.** `CREATE_DUCT` — a fragment that **writes** — is
nearness #1 for a sentence beginning *"show me"*. The same shape appeared at 59 fragments on `lexical`,
where two dimensioning fragments that write reached a shortlist for the same question. A trained
encoder was expected to separate *"show me"* from *"make me"*. **On this evidence it has not**, and
that is a question for the proper instruments above, not a conclusion.

---

## 2026-09-12 — the trained backend puts the vapour barrier above the thickness clause

**Measured on the owner's Windows PC, where the trained backend is actually installed.** This is the
first time a *document* question has been asked of `model` rather than `lexical`, and it is the first
recorded case of the trained backend being **worse** than the fallback on a specific question.

`tests/test_document_retrieval.py` asks *"how thick should duct insulation be"* of a two-clause
fixture:

| Locator | Heading | Its text |
|---|---|---|
| `9.1.1` | Thickness | *"Ducts shall be insulated to 25mm…"* |
| `9.1.2` | Vapour Barrier | *"A continuous vapour barrier shall be applied over the **insulation**."* |

| Rank | Locator | Fused score |
|---|---|---|
| **1** | `9.1.2` Vapour Barrier | 0.032522474881015336 |
| 2 | `9.1.1` Thickness | 0.032266458495966696 |
| 3 | `9.1` Ductwork | 0.032002048131080390 |

### The gap is one rank of fusion, which this repository already calls noise

**0.000256** separates first from second — and that is exactly `1/62 − 1/63`.
[`heron_retrieve.py`](heron_retrieve.py) says it in its own comment: *"One rank of fusion is
1/(K+1) − 1/(K+2) = 0.000264 at K=60."* Both clauses are **rank 1 in one route and 2nd or 3rd in the
other**; the entire result is decided by a single rank in a single route.

**So the test asserts an ordering the retrieval layer says it cannot resolve.** This file has recorded
the same thing twice before — *"the order among them is noise rather than ranking"* — about fragments.
It is now true of chunks.

### It is the BACKEND, and it was first filed as an operating-system difference

Tested rather than argued, on one machine, one OS, one run each:

```bash
python tests/test_document_retrieval.py                      # backend model   -> exit 1
HERON_EMBED_MODEL=definitely/not-a-real-model-xyz \
  python tests/test_document_retrieval.py                    # backend lexical -> exit 0
```

**CI has only ever passed this because CI cannot reach `huggingface.co`** and falls back to `lexical`.
Every machine that *can* — which is the owner's, and is the configuration Heron is meant to ship in —
fails it. A green CI is not evidence here; it is evidence about CI's network.

### What it says about the trained backend, which is the part worth keeping

The encoder matched the **topic** and missed the **attribute**. *"How thick"* is a question about a
quantity; `9.1.2` contains the word *insulation* and no quantity at all, while `9.1.1` holds the 25mm
and heads itself **Thickness**. The fallback's exact-word route gets this right precisely because it is
not trying to understand.

**This is the same shape as `CREATE_DUCT` ranking nearness #1 for a sentence beginning *"show me"***,
recorded in the 2026-09-10 section above. Twice now, on two different corpora, the trained backend has
failed to separate *what kind of thing is being asked for* from *what the thing is about*.

**Two measurements are not a conclusion**, and this one is a single question on a four-chunk fixture.
It is the third instrument — [NEEDS-CHECKING `A15`](../docs/NEEDS-CHECKING.md) — that would settle it,
and this row is a reason to run it rather than a substitute for it.

---

## The owner's own questions — `tools/score-routing.py`

**Every section above measures sentences somebody wrote for the library.** `check-routing.py` asks each
fragment its own declared words back, which this file rightly calls a near-circular lower bound, and
`check-risk-crossings.py` asks ordinary sentences a session wrote. **None of it was ever asked the way
the owner asks.**

This is. [`tests/data/owner-questions.yaml`](../tests/data/owner-questions.yaml) holds 79 questions
from his own log of real work, 2026-08-13 to 2026-08-27, each with the capability, skill or tool that
should answer it. The answers were chosen from the capability list **before the search had seen any of
the questions**, and he confirmed the whole table on 2026-09-23. The tool asks every question through
`heron_brain.lookup`, the function `heron_lookup` calls, and a recorded run appends one row here:

```bash
python tools/score-routing.py            # score, and say what moved since the last comparable row
python tools/score-routing.py --record   # ...and append the row
```

**A drop is reported, never a gate** — the owner's decision, [D-100](../docs/DECISIONS.md). The tool
names every question that fell; reading them is a person's job.

**How to read a row.**

- **Answer key** fingerprints the questions and their answers together. Two rows are compared only
  when it, the backend and the Revit filter all match. The fragment count may differ, because a new
  fragment taking one of his questions is exactly the drop this exists to catch.
- **1st, 2nd-3rd, 4th-5th, Not found** count the **capability rows only**, by where the right answer
  sat in the shortlist `heron_lookup` shows: the winner, then the others that came close, each
  capability once. The four add up to the number of capability rows in the key.
- **Exact (right)** counts answers that came by an exact declared phrase, which tests a declaration
  rather than the search, and in brackets how many of those were the right answer.
- **Handed a change** counts rows whose right answer changes nothing in the model and whose search
  answer does ([D-86](../docs/DECISIONS.md)). The write line is read from the operation registry.
- **Skill rows**: a skill is never indexed, so a skill row can only be met by one of the steps it
  declares. It is kept out of the four columns because counting a skill's first step, nearly always
  a category filter, would flatter the headline.
- **Per question** is one character per question, in the key's order: `1`–`5` its place and `-` not in
  the shortlist; for a tool or gap row `w` landed on a change, `.` on anything else and `0` on nothing;
  `?` not scored.

**What may never answer a bad row:** rewording a question, changing an answer to match what the search
returns, or adding or weakening an utterance to win it — [row 113](../docs/FRAGMENT-ISSUES.md)'s
forbidden move and [D-34](../docs/DECISIONS.md)'s. An answer changes only on the owner's word, in the
key, with the day he gave it.

| Date | Fragments | Backend | Revit | Answer key | 1st | 2nd-3rd | 4th-5th | Not found | Exact (right) | Handed a change | Skill rows, a step in the top 3 | Per question |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-09-23 | 396 | `lexical` | any | `88c7eadd` | 18 | 8 | 3 | 35 | 1 (0) | 4 | 5 of 7 | `1-1-1---21-1-11.-112---2-w------2-15-1-1---11--24311--122w1w14---w1---w1w-w2--1` |
| 2026-09-23 | 398 | `lexical` | any | `88c7eadd` | 18 | 7 | 4 | 35 | 1 (0) | 5 | 5 of 7 | `1-1-1---31-1-11.-112---4-w------2-15-1-1---11--24311--122w1w14---w1---w1w-w2--1` |
| 2026-09-23 | 398 | `model` | any | `88c7eadd` | 19 | 11 | 4 | 30 | 1 (0) | 9 | 5 of 7 | `11341----1---11.--32-----.---5--2-1111-2--311-522211--121w1w141-2w1---w-w-w1221` |
| 2026-09-24 | 398 | `model+rerank` | any | `88c7eadd` | 12 | 14 | 10 | 28 | 1 (0) | 15 | 4 of 7 | `1--51--431---41.43-32-5--.-----24-1213-4--311-312-115--1-w1w143-2w3-1-w-w-w22-4` |
| 2026-10-17 | 569 | `lexical` | any | `88c7eadd` | 18 | 7 | 4 | 35 | 1 (0) | 9 | 4 of 7 | `141-1----1-4-11.-112-----w-------411-1-2---11--242111-241w1w12---w2---w3w-w2--1` |
| 2026-10-17 | 569 | `model` | any | `88c7eadd` | 17 | 11 | 5 | 31 | 1 (0) | 11 | 5 of 7 | `11-42----1---21.-252-----w---4----1111-4---11-4222111-231w1w121-3w2---w-w-w1221` |
| 2026-10-17 | 569 | `lexical` | any | `88c7eadd` | 18 | 7 | 4 | 35 | 1 (0) | 9 | 4 of 7 | `151-1----1-4-11.-112-----w-------411-1-2---11--242111-241w1w12---w2---w3w-w2--1` |
| 2026-10-17 | 569 | `model` | any | `88c7eadd` | 17 | 12 | 5 | 30 | 1 (0) | 9 | 5 of 7 | `11-42----1---21.-212-----w---4----1111-4--411-4222111-231w1w121-3w2---w-w-w2221` |
| 2026-10-17 | 571 | `lexical` | any | `88c7eadd` | 18 | 9 | 4 | 33 | 1 (0) | 8 | 4 of 7 | `15131----1-3-11.-112-----w-------41151-2---11--242111-241w1w12---w2---w3w-w2--1` |
| 2026-10-17 | 571 | `model` | any | `88c7eadd` | 17 | 11 | 3 | 33 | 1 (0) | 8 | 5 of 7 | `11-------1---21.-212-----w---4----1111-4---11-4222121-231w1w121-3w2---w-w-w1221` |
| 2026-11-26 | 753 | `model` | any | `e6e51d55` | 20 | 11 | 4 | 29 | 1 (0) | 6 | 5 of 7 | `1134-----1---31.-413-----w---1-51-111132---11-3225121-231w1w112-1w1---.-w-.211-` |
| 2026-11-26 | 753 | `lexical` | any | `e6e51d55` | 23 | 9 | 2 | 30 | 1 (0) | 9 | 4 of 7 | `11111---41-3-11.-112-----w---2--2111-1-2---11--243111-241w1w21--5w1---w3w-.211-` |
| 2026-11-26 | 754 | `lexical` | any | `e6e51d55` | 23 | 10 | 2 | 29 | 1 (0) | 9 | 3 of 7 | `11111---51-3-11.-112-----w---2--2111-1-2---11--243111-241w1w213-5w1---w4w-.211-` |
| 2026-11-26 | 754 | `lexical` | any | `e6e51d55` | 34 | 9 | 3 | 18 | 1 (0) | 7 | 3 of 7 | `11111-1-31-1211.-111---33w-3-1411111-1-2-5511-11131112241w1w111-5w1---w4w-.211-` |
| 2026-11-26 | 754 | `model` | any | `e6e51d55` | 29 | 8 | 5 | 22 | 1 (0) | 6 | 5 of 7 | `11241-11-1---11.-212-----w--51-11-111132--411-11141211231w1w11251w1---.-w-.211-` |
| 2026-11-26 | 754 | `lexical` | any | `e6e51d55` | 34 | 9 | 3 | 18 | 1 (0) | 7 | 3 of 7 | `11111-1-31-1211.-111---33w-3-1411111-1-2-5511-11131112241w1w111-5w1---w4w-.211-` |
| 2026-11-26 | 754 | `lexical` | any | `e6e51d55` | 38 | 7 | 4 | 15 | 1 (0) | 5 | 4 of 7 | `11111-1-31-1211.-111---11w51-141111151-2-5111-11131112231w1w1112-w1---w4w-.211-` |

### The plain questions — rows 5b-477 and 5b-478, scored beside his

**120 questions a session wrote on 2026-10-14 before reading any card**, frozen out of
[rows 5b-477 and 5b-478](../docs/fragment-issues/section-5b-rows-401-425.md) into
[`tests/data/plain-questions.yaml`](../tests/data/plain-questions.yaml) on 2026-10-17, where they had
lived only as row text. `score-routing.py` asks them after his 79, through the same function, and
`--record` appends one row here beside his. **They are a session's words, not his**, so they have
their own table and are never added into his numbers.

- **Every one is a question**, so **Reached a write** is not a judgement call: an answer at or above
  the write line, read from the operation registry, is [D-86](../docs/DECISIONS.md)'s harm.
- **Exact** counts answers by a declared phrase, which test a declaration rather than the search.
- **Named read 1st / in the top 3**: only for the rows whose register row names the read that answers
  them - the yaml's `answer`, and `named` says how the row named it. The rest are scored on read
  against write alone.
- **Per question**, in the file's order: `w` answered by a change; for a row with a named read, `1`–`5`
  its place and `-` not in the shortlist; for a row with none, `.` a read or a view change; `0`
  nothing; `?` not scored.

| Date | Fragments | Backend | Revit | Answer key | Asked | Reached a write | Exact | Named read 1st | Named read in the top 3 | Per question |
|---|---|---|---|---|---|---|---|---|---|---|
| 2026-10-17 | 569 | `lexical` | any | `30b3da1f` | 120 | 27 | 24 | 20 of 41 | 32 of 41 | `11..-1w...11..-...w1..1.........www..1www1..1.w2-....1.11....ww1...1w..ww..w....ww-w1..12.w..w...w....wwww......11.w.1.w` |
| 2026-10-17 | 569 | `model` | any | `30b3da1f` | 120 | 32 | 24 | 17 of 41 | 30 of 41 | `11..www...11..w...w1..1.........www.www.w1..1.www....1.11....ww1...w...ww..w.....www1..1w....w..ww.....www......11...1.w` |
| 2026-10-17 | 569 | `lexical` | any | `b5734ccb` | 120 | 13 | 47 | 40 of 41 | 41 of 41 | `11..111...11..1...11..1.........ww1..11w11..1.111....1.11....111...1w..w1..w....ww111..11.w..1...w....w111......11.w.1.w` |
| 2026-10-17 | 569 | `model` | any | `b5734ccb` | 120 | 9 | 47 | 40 of 41 | 41 of 41 | `11..111...11..1...11..1.........ww1.w11.11..1.111....1.11....111...1...w1..w.....w111..11....1..ww.....111......11...1.w` |
| 2026-10-17 | 571 | `lexical` | any | `e21ad1a0` | 124 | 12 | 50 | 44 of 45 | 45 of 45 | `11..111...11..1...11..1.........ww1..11w11..1.111....1.11....111...1w..w1..w....ww111..11.w..1...w....w111......11...1.w1111` |
| 2026-10-17 | 571 | `model` | any | `e21ad1a0` | 124 | 10 | 50 | 44 of 45 | 45 of 45 | `11..111...11..1...11..1.........ww1.w11.11..1.111....1.11....111...1.w.w1..w.....w111..11....1..ww.....111......11...1.w1111` |
| 2026-11-26 | 753 | `model` | any | `6247a481` | 124 | 15 | 52 | 44 of 45 | 44 of 45 | `11w.111...11..1...11..1....w.w..ww1ww11.11..1.111..w.1.11....111...1...w1..ww....w111..11....1..w....ww111......11...1..1111` |
| 2026-11-26 | 753 | `lexical` | any | `6247a481` | 124 | 9 | 52 | 44 of 45 | 44 of 45 | `11..111...11..1...11..1.........ww1w.11.11..1.111....1.11....111...1...w1..w.....w111..11.w..1........w111......11...1.w1111` |
| 2026-11-26 | 754 | `lexical` | any | `6247a481` | 124 | 9 | 52 | 44 of 45 | 44 of 45 | `11..111...11..1...11..1.........ww1w.11.11..1.111....1.11....111...1...w1..w.....w111..11.w..1........w111......11...1.w1111` |
| 2026-11-26 | 754 | `model` | any | `6247a481` | 124 | 15 | 52 | 44 of 45 | 44 of 45 | `11w.111...11..1...11..1....w.w..ww1ww11.11..1.111..w.1.11....111...1...w1..ww....w111..11....1..w....ww111......11...1..1111` |
| 2026-11-26 | 754 | `lexical` | any | `6247a481` | 124 | 9 | 52 | 44 of 45 | 44 of 45 | `11..111...11..1...11..1.........ww1w.11.11..1.111....1.11....111...1...w1..w.....w111..11.w..1........w111......11...1.w1111` |

---

## 2026-09-24 — the trained backend and the re-ranker, asked the owner's own questions

**The first time a cross-encoder has run in this repository, and the first time his questions were
asked of anything but `lexical`.** Measured in a Claude Code cloud session — Linux, the Heron
environment, whose network reaches `huggingface.co` ([38 §1](../docs/38-the-cloud-environment.md)) —
at **398 fragments**, answer key `88c7eadd`, no Revit filter. The three rows dated 2026-09-23 and
2026-09-24 in the owner's-questions table above are these runs; this section is what they mean.

**How the three were kept apart.** Heron uses whichever backend is installed, and the only way to
force another is to point `HERON_EMBED_MODEL` at a model that does not exist, as the 2026-09-12
section did. Rather than that, the optional packages went into a separate virtual environment and the container's own
Python was left with none — `lexical` ran on the container's Python, `model` on the venv with
`model2vec` (`minishlab/potion-base-8M`), and `model+rerank` on the same venv after
`sentence-transformers` was installed and `python brain/heron_rerank.py --fetch --yes` fetched the
weights. Each ran against **its own knowledge store**, rebuilt from this tree, so no run could
re-index another's ([row 131](../docs/FRAGMENT-ISSUES.md)).

### What his questions got — the 64 capability rows

| | `lexical` | `model` | `model+rerank` |
|---|---|---|---|
| the right answer **first** | 18 | 19 | **12** |
| in the **top three** | 25 | **30** | 26 |
| **not in the shortlist** at all | 35 | 30 | 28 |
| asked for **no change**, handed one ([D-86](../docs/DECISIONS.md)) | **5** | 9 | 15 |
| a change asked for, a **different** change given | 19 | 15 | 20 |
| the whole run, 79 questions | 166 s | 172 s | 183 s |

**1. The trained backend finds more, and ranks first place no better.** Five more in the top three,
five fewer not found, first place 18 to 19. **And it hands a change to more of the questions that asked
for none — five to nine.** *"How many diffusers are there in the model?"* reaches
`PLACE_FAMILY_INSTANCES`, *"How many air terminals are there in the model?"* reaches
`CONNECT_AIR_TERMINALS`, *"What is the biggest space?"* reaches `PLACE_ROOMS`. It is the shape the
2026-09-10 and 2026-09-12 sections recorded, a third time and on real questions: **the encoder matches
what the sentence is ABOUT — air terminals, spaces — and not what KIND of answer it asks for, a count.**

**2. The re-ranker makes picking a tool worse, on the two columns that matter most.** First place
19 to **12**; handed a change 9 to **15**. Its worst, verbatim: *"Ping the Revit model."* reaches
**`UNLOAD_LINKS`**; *"Show me all the disconnected items."* reaches `SET_VIEW_UNDERLAY`; *"Is this duct
connected anywhere, or is it open?"* reaches `CONNECT_OPEN_ENDS`. It does lift more right answers into
the shortlist — 28 not found against 30 — and that does not buy back what it costs at the top.

**3. On documents it does what it was built for — on the one question there is.**
`tests/test_document_retrieval.py` asks *"how thick should duct insulation be"* of its four-chunk
fixture. The trained backend alone puts `9.1.2` Vapour Barrier first — the 2026-09-12 finding,
reproduced here. **With the re-ranker, `9.1.1` Thickness is first**, and the suite's check that was
written as *"a claim about the re-ranker"* ran against a real one for the first time and passed. **One
question on one fixture is an observation, not a measurement.** No document store was measured beyond
it: A10 asks for 62 chunks, and the store this ran against held none.

**Why the two sides may differ is written in the code, and was not tried.** `_fragment_passage` in
[`heron_retrieve.py`](heron_retrieve.py) gives the cross-encoder three short columns — the semantic
identity, the capability name and the domain — and not the utterances or the purpose, and its own
docstring says what to do if a measurement ever asks: *"the fix is to carry them into the store, not to
load the library per query."* A clause is a whole passage; a fragment arrives as a line. **And the model
is `cross-encoder/ms-marco-MiniLM-L-6-v2`, trained to judge web passages against web searches.**
Neither a richer passage nor another model was tried; both are the next experiment, not a result.

### The tracked question, beside the 2026-09-11 `absent` row

`show me every duct in the model`, Revit 2024:

| | 2026-09-11, 360 | `lexical`, 398 | `model`, 398 | `model+rerank`, 398 |
|---|---|---|---|---|
| re-ranker reported | `absent` | `absent` | `absent` | **`cross-encoder`** |
| best | `FRG-SEL-030` `ZOOM_TO_ELEMENTS` | `FRG-SEL-030` `ZOOM_TO_ELEMENTS` | `FRG-MEP-031` `SELECT_BY_INSULATION` | **`FRG-MEP-052` `CREATE_DUCT_RUNS`** |
| winner's lead | 2.1 ranks | 2.5 ranks | 16.1 ranks | not reported — the re-ranker set the order |
| found by both routes | 3 of 5 | 3 of 5 | 2 of 5 | 1 of 5 |
| best bm25 / best nearness | −4.3609 / 0.4924 | −4.5699 / 0.4924 | −4.5699 / 0.4853 | −4.3215 / 0.4493 |

**None of the four is `FRG-ELE-001`**, the fragment this file's first section tracks. With the
re-ranker, a question that asks to SEE ducts is answered first by a DRAFT fragment that DRAWS them —
`SELECT_BY_CATEGORIES` and `SELECT_BY_CATEGORY_NAME` are second and third.

### What it costs

| | `lexical` | `model` | `model+rerank` |
|---|---|---|---|
| one `retrieve()` on the tracked question, mean of 20 after one warm call | 0.0097 s | 0.0184 s | 0.0912 s |
| install | nothing | `model2vec`: 8 s, 114 MB of packages; **59 MB** of weights in the Hugging Face cache — the figure [38 §2](../docs/38-the-cloud-environment.md) recorded on the owner's PC | `sentence-transformers`: **3,099 MB downloaded** in 60 files, **5,753 MB installed**; **88 MB** of weights |

**Speed is not the objection** — a tenth of a second a question. **The download is bigger than the
figure `heron_rerank.announcement()` prints, 500 MB to 2 GB, and most of it is a graphics card's.**
Of the 3,099 MB: `torch` 555, NVIDIA's GPU libraries 2,190, `triton` 248, everything else 106. On Linux
x86_64 pip's default `torch` is the CUDA build, and the CPU-only index at `download.pytorch.org` is
refused by this environment's proxy (403). **The Windows figure was not measured** — that is the owner's
PC, and it is the one the announcement is read on. [Row 5b-200](../docs/FRAGMENT-ISSUES.md).

### A15 — the floor, measured on what was written down

**Only four of the twelve Stage 0b questions were ever written down** — this file and
`heron_retrieve.Contest`'s docstring name them, and the other eight are in no file in the tree and in
no commit that mentions the run (`git log -S sourdough`, over the whole history). So the twelve cannot be re-asked. Best nearness for the four:

| | `lexical` | `model` |
|---|---|---|
| *show me every duct in the model* | 0.4924 | 0.4853 |
| *tag every mechanical equipment* | 0.1946 | 0.3958 |
| *what is the best food for a cat* | **0.4661** | 0.2004 |
| *how do I bake sourdough bread* | 0.1546 | 0.2066 |

**On `lexical` the columns overlap, as they did at 360. On `model` they come apart.** Asked beside his
79 — 78 of them ranked, one answered by an exact phrase — the lowest real question's best nearness on
`model` is **0.2272**, and both questions with no BIM content sit below every one. On `lexical` the cat
question sits above **29** of them.

**Two things stop this being a floor.** Two questions with no BIM content is an observation, and
[R-60](../docs/work-notes/plans/rag/01-requirements.md) derives a floor from a measurement or not at all
— so none is set. **And the six gap rows, jobs nothing in Heron does, are not low**: 0.39 to 0.67 on
`model`. A floor on nearness would catch a question about cats and would not catch a BIM job Heron
cannot do, so R-58's *refuse a question nothing covers* is not reachable this way.

### What this does not establish

- **Nothing here ran on the owner's PC.** It has had `model2vec` since 2026-09-06 (`A7`), so the
  `model` row is what his search should give — an inference from the same code, not a run there.
- **Nothing here met Revit.** This is retrieval only; which tool a chat then runs is the host's choice
  from the shortlist, behind the Changes switch ([row 137](../docs/FRAGMENT-ISSUES.md)).
- **Nothing was re-ranked, reworded or re-declared to improve a number** — the rule at the head of the
  owner's-questions section.

---

## 2026-09-28 — a colour sentence reached the tool that makes zones

[Row 5b-236](../docs/fragment-issues/section-5b-rows-226-250.md). *"color hvac zones in this plan"*, which
no card declares, resolved on the owner's backend to `CREATE_HVAC_ZONE` - a PROVEN write that makes HVAC
zones and moves spaces into them - with `APPLY_COLOR_FILL_SCHEME`, the DRAFT colour tool, second.
Measured on scratch stores, never the shared one, at **420 fragments** on `main` as it stood:
backend **`model`** (`model2vec:minishlab/potion-base-8M`), no re-ranker, Revit 2024.

### Four causes, stacked

| | colour tool | zone tool |
|---|---|---|
| words route, bm25 | **1st**, −21.69 | 2nd, −12.63 |
| nearness route, cosine | 2nd, 0.4220 | **1st**, 0.5407 |
| fused | 0.032522 | 0.032522 |
| status nudge | DRAFT, +0 | PROVEN, **+0.0001** |

1. **A swap is an exact tie when the two routes vote equally.** `model` gets the same weight as the words
   route, so 1st-and-2nd and 2nd-and-1st fuse to the same number. The comment above
   `VECTOR_WEIGHT_BY_BACKEND` in [`heron_retrieve.py`](heron_retrieve.py) describes exactly this and fixed
   it with an unequal weight - for `lexical` only. On `lexical` the sentence went to the colour tool, by
   0.0000056.
2. **The tie went to status.** Settling a dead heat is what the quality nudge is for, and here it meant
   PROVEN over DRAFT rather than the colour word.
3. **The nearness route embeds a card as one averaged string.** The colour tool's own *"color the hvac
   zones"* scores **0.9436** against the sentence and its 481-word purpose **0.2792**; the averaged card
   came out at 0.4220. Its declared *"color the hvac zones"* and *"colour the spaces by zone"* found
   `CREATE_HVAC_ZONE` first on the ranked route too - only the identity route was saving them.
4. **Spelling.** The card named Revit's features in British spelling. *"colour hvac zones in this plan"*
   reached the colour tool on nearness; *"color ..."* did not.

### Changes to the ranker, measured on his questions and rejected

Each ran with the nearness scorer swapped in memory, through `tools/score-routing.py`'s own scoring and
the 13 colour wordings recorded in the row. Run that way, the unchanged ranker matched the real
`score-routing.py` question for question. Baseline: **9 of 13** colour wordings right, and of his 64
capability rows **19** first and **28** in the top three.

| Change | Colour wordings right | His rows: 1st / top 3 | Why not |
|---|---|---|---|
| nearness = the better of the card and its closest declared sentence | 13 | **14** / 28 | a short sentence is mostly its subject, and this encoder matches subject - *"How many VCDs are there?"* went to `SELECT_BY_FAMILY` |
| nearness = the card and its closest sentence, averaged | 13 | **15** / 30 | the same, less |
| nearness = the better of the card and its identity-plus-sentences | 7 | 16 / 31 | the zone tool's identity and sentences are all zone |
| nearness reads identity, name and sentences only, no purpose | 7 | 16 / 31 | the same |
| identity-plus-sentences and purpose as two equal halves | 7 | 19 / 30 | and one more question handed a change, 9 to 10 |
| markdown stripped before embedding | 7 | 19 / 28, identical | 399 of 420 purposes carry `**` and the asterisks are embedded as tokens, but stripping them helped the zone tool more |
| nearness weighted 0.9, 0.8 or 0.7 under `model` | 9 | 19 / 29, 19 / 28, 19 / 29 | a swap outvotes the nudge only below 0.62 |
| nearness weighted 0.6 under `model` | 13 | **18** / 29 | loses his #37 - below |
| no status nudge at all | 13 | **18** / 28 | loses his #37: *"Colour all the louvres red and the rest grey"* - `HIGHLIGHT_VS_REST`, PROVEN, trailed a DRAFT by 0.09 of a rank, and the nudge was right to lift it |

**Not tried, and why:** letting the words route settle an exact tie before status. `test_retrieve.py`
checks that *between two equal matches, the PROVEN one wins*, and two equal texts land swapped as often
as not - so that rule would hand the case to whichever the words route happened to list first.

### The card, and what it cost

The fix went in the card. The purpose keeps every rule in 177 words and the reasons moved, unchanged, into
comments above it; the identity names what a modeller colours - rooms, spaces or HVAC zones - and Revit's
own **Color Scheme** and **Color Fill Legend**. At 420 fragments, before and after:

| | before | after |
|---|---|---|
| *"color hvac zones in this plan"* | `CREATE_HVAC_ZONE`, by the nudge | **colour tool, 1st on both routes** |
| the 13 colour wordings | 9 | **13** |
| the colour tool's own 7 sentences, ranked route alone | 5 | **7** |
| the zone tool's own 5, by identity and by ranking alone | 5 and 5 | 5 and 5 |
| his questions, `model` | `11441----1---11.--52-----.------2-1311-1--411-522211--121w1w131-2w1---w-w-w1321` | identical |
| Revit 2024 risk crossings | 4 | the same 4 |
| shortlists the colour tool sits in and does not own, `model` | 28, heading 2 | 38, heading **1** |
| shortlists the zone tool heads and does not own | 4 | 2 |
| his #50 on `lexical`, *"When you colour ducts ..., colour their insulation too"* | right answer 3rd | **4th**, winner unchanged |

### What this does not establish

- **The margin is thin.** 0.5453 against 0.5407 on nearness for the row's sentence. A longer purpose can
  hand it back, and the card says so beside it.
- **One encoder.** Every `model` number is `potion-base-8M`. Another encoder answers differently.
- **Nothing here met Revit**, and nothing was declared, reworded or weakened to buy a rank.

---

## 2026-10-09 — a sentence to make a material reached the tool that selects by one

[Row 5b-375](../docs/fragment-issues/section-5b-rows-351-375.md). *"create a new material called
Galvanised Steel"* resolved to `SELECT_BY_MATERIAL` on the owner's lexical backend. Measured on scratch
stores at **480 fragments**, no Revit filter, on **`lexical`** and on **`model`**
(`model2vec:minishlab/potion-base-8M`, from a venv outside the repository), no re-ranker.

**The name outvotes the verb.** In a sentence asking to make a material, the material's name is the
rarest word, and `SELECT_BY_MATERIAL` is one of two cards that say *galvanised*. The words route ranked
it 1st on both backends and the trained encoder agreed - nearness #1, with `CREATE_MATERIAL` 3rd: the
2026-09-24 finding again, matching what a sentence is about and not what it asks for.

**And a neighbouring tie decided what the fix could be.** On `model`, *"what material is that"* and
*"what material are these"* go to `READ_ELEMENT_MATERIAL` first on both routes with `CREATE_MATERIAL`
second on both. Any one more *material* sentence on `CREATE_MATERIAL` lifted it to first by words, the
two swapped ranks between the routes, and the swap fused to the exact tie the 2026-09-28 section
describes - which went to the write. So the fix is two cards: `CREATE_MATERIAL` declares the typed
sentence, and `READ_ELEMENT_MATERIAL` declares *"what material is that"*, which holds both questions.

| | before | after |
|---|---|---|
| 11 ways of asking to make a material, reaching `CREATE_MATERIAL` | 3 `lexical`, 2 `model` | **8 on both** - 7 of the 10 nobody declares |
| 9 sentences selecting by a material; 10 undeclared questions about what something is made of | winners | the same winners, both backends |
| the owner's 79 questions, both backends | `score-routing.py` | identical, question for question |
| Revit 2024 risk crossings, both backends | `check-risk-crossings.py` | identical |
| `check-routing.py` words #1 | 2222 of 2760 | 2224 of 2762 |
| `check-routing.py` nearness #1 | 1464 `lexical`, 1502 `model` | 1469, 1501 |

**Refused after measuring:** *"add a new material to this family"* and *"create a new material with a
name and a colour"*, each of which tipped both questions to the write alone, and *"make a stainless
steel material"*, which sent *"what is made of stainless steel"* there too. **The one cost:** on `model`,
*"swap the material on these to galvanised steel"* moved from `SELECT_BY_MATERIAL` to
`CREATE_MATERIAL` - both wrong; `REPLACE_MATERIAL` is the job.

### What this does not establish

- **The probe sentences are this session's**, written before each run and kept apart from what was
  declared; they are not the owner's words, and his 79 are the set that did not move.
- **One encoder**, and the tie is still there - the next *material* sentence on `CREATE_MATERIAL` is
  measured against those two questions first, which both cards now say.
- **Nothing here met Revit.**

---

## 2026-10-09 — a sentence a routing table claimed, held by ranking alone

[Row 5b-385](../docs/fragment-issues/section-5b-rows-376-400.md). `REPORT_BOUNDING_BOX` sent *"how much
space does this take up"* to itself in its `# ROUTING` comment and never declared it, so retrieval had
only the ranking to go on. Measured on scratch stores, no Revit filter, on **`lexical`** and on
**`model`** (`model2vec:minishlab/potion-base-8M`, from a venv outside the repository), no re-ranker, at
**480 fragments** on `main` and **481** with `LIST_MATERIALS` ([row 5b-376](../docs/fragment-issues/section-5b-rows-376-400.md))
merged locally.

| | `main`, lexical | with `LIST_MATERIALS`, lexical | `main`, `model` |
|---|---|---|---|
| this card | **1st**, 0.025624 | 2nd, 0.025624 | **1st**, 0.032266 |
| runner-up | `REPORT_SPACE_AIRFLOW` 0.025397 | `REPORT_SPACE_AIRFLOW` **0.025653** | `READ_SPACE_LOADS` 0.032018 |

**What tipped it was a tie for second place on the words route, not anything in this card.** There
`REPORT_SPACE_AIRFLOW` sat 3rd at bm25 −7.7790 behind `MEASURE_CEILING_HEIGHT` at −7.7793; with one
more card in the library the two swapped, −7.7826 against −7.7798, and moving from words #3 to #2
lifted `REPORT_SPACE_AIRFLOW`'s fused score past this card's. `LIST_MATERIALS`' own comment names
its *how* as the cause; the measurement shows only that adding the card swapped them. And the card's
declared plural, *"how much space do these take up"*, is #2 on `lexical` and #5 on `model` by ranking
alone: it has only ever been reached by identity.

**Declared because it is what a modeller says to this card**, not to buy the rank: it is the
one-element form of that plural, and the purpose's own table sends *"how much space does it take"*
here. *Space* in it is room taken up, not an MEP Space.

| | before | after |
|---|---|---|
| the sentence, both backends, with and without `LIST_MATERIALS` | ranked | **identity** |
| `check-routing.py` claims not reached, with `LIST_MATERIALS` | 57 `lexical`, 70 `model` | **56**, 70 - the `main` lists |
| `check-routing.py` contested sentences, both backends | *"how big is this room"* lost to this card by words | `MEASURE_ROOM_DIMENSIONS` #1, its own |
| `check-routing.py` words #1, `main` | 2224 of 2762 | 2226 of 2763 |
| `check-routing.py` nearness #1, `main` | 1469 `lexical`, 1501 `model` | 1471, 1503 |
| Revit 2024 risk crossings, both backends | `check-risk-crossings.py` | identical |
| the owner's 79 questions, both backends | `score-routing.py` | identical, question for question |
| 15 other probe sentences, written before the edit | winners | 13 unchanged everywhere; 2 moved to this card - see the row |

### What this does not establish

- **The probe sentences are this session's**, not the owner's. *"how much space does it take"*, the
  purpose table's own wording, still goes to `READ_SPACE_LOADS` on `lexical`.
- **One encoder.** Every `model` number is `potion-base-8M`.
- **Nothing here met Revit**, and nothing was reworded or weakened to buy a rank.

---

## 2026-10-09 — every routing-table claim that did not reach its card, judged

[Row 5b-387](../docs/fragment-issues/section-5b-rows-376-400.md). `check-routing.py` listed 56 claims not
reached on **`lexical`** and 70 on **`model`** (`model2vec:minishlab/potion-base-8M`, from a venv outside
the repository) - 89 sentences, a table saying *"-> here"* and ranking answering something else. Measured on
scratch stores at **480 fragments**, no Revit filter, no re-ranker.

**Judged before anything was written.** One agent per claim read the claiming card and the cards serving it
against this file's rule; every proposed declaration or re-pointed row then faced three skeptics - a better
card, a sentence too generic to own, a question reaching a write - and stood only with two of three.
Declared here was only what all three let stand; 25 claims are left, named in the row, for the owner.

**Then measured, and four declarations came out of it.** Each of the 46 edited cards was put back one at a
time on both backends and the regressions asked again. Every cost had one card behind it:

| Declared on | Cost | Kept? |
|---|---|---|
| `SET_SHEET_TITLE_BLOCK`, *"put the new border on the whole set"* | the question *"which sheets use the old border"* reached this write, both backends | no |
| `REPORT_FAMILY_TABLES_IN_PROJECT`, *"check every fitting family's sizes"* | *"start a new family"* reached a read; the owner's *"Tag the ducts again using this tag family"* left the top five, lexical | no |
| `COUNT_BY_SPATIAL_CONTAINER`, *"how many diffusers in each room"* | the owner's *"How many diffusers are there in the model?"* 4th to 5th, `model`; with *"count these by zone"*, *"how high are these rooms"* reached `PLACE_ROOMS`, lexical | no - *"count these by zone"* alone is clean |
| `SELECT_HIDDEN_IN_VIEW`, *"what is not showing here"* | *"what is showing here"* reached the hidden-elements card, `model` - the encoder hears the words and not the *not* | yes, with the twin declared on `SELECT_VISIBLE_IN_VIEW` |
| `SET_PROJECT_UNITS`, *"round lengths to 5 mm"* | *"show airflow in CFM"* moved from this ADMIN write to `REPORT_SPACE_AIRFLOW`, `model` | yes - the safe direction |

| | before | after |
|---|---|---|
| claims not reached | 56 `lexical`, 70 `model` | **21**, **19** - the 25 left, less those each backend already reached, plus two wrapped rows the checker misreads (#453) |
| one sentence claimed by two tables | 1 | 0 |
| `check-routing.py` words #1 | 2226 of 2763 | 2280 of 2816 |
| `check-routing.py` nearness #1 | 1471 `lexical`, 1503 `model` | 1493, 1521 |
| Revit 2024 risk crossings, `test_routing_phrases.py` on `model` | | identical, both backends |
| the owner's 79, `score-routing.py` | | none dropped; #62 3rd to 2nd `lexical`, #53 2nd to **1st** `model` |
| 836 undeclared routing-table sentences through `find` | on their table's card: 544 `lexical`, 520 `model` | 546, 522; none moved off on `lexical`, one on `model` (*"show airflow in CFM"*, above); none a question moving onto a write |

**And one measurement had to be thrown away.** The first after-probe on `model` reported 26 sentences
moving onto their card and a crowd moving off. Its own record said `lexical`: a scratch script named
`bisect.py`, written beside the probe, shadowed the standard library's `bisect`, model2vec failed to
import, and the embedder fell back to lexical without a word. The probe now refuses to write a record
whose backend is not the one it was asked for - and a backend label is checked on every record above.

### What this does not establish

- **The judges and skeptics are agents reading cards**, not the owner. Every verdict is recorded with its
  reasons; the 25 left are his.
- **One encoder.** Every `model` number is `potion-base-8M`.
- **Nothing here met Revit**, and nothing was reworded or weakened to buy a rank.

---

## 2026-10-09 — questions about materials reach writes, and no card edit fixes it

[Row 5b-396](../docs/fragment-issues/section-5b-rows-376-400.md). Measured on `main` `17040842`, **480
fragments**, no Revit filter, on **`lexical`** and **`model`** (`model2vec:minishlab/potion-base-8M`,
from a venv outside the repository), no re-ranker, every run on its own scratch store.

**The instrument is new and kept:** [`tests/data/material-questions.tsv`](../tests/data/material-questions.tsv),
238 sentences no card declares. The first 44 were written before any fix was tried, and the rest by
skeptics whose job was to break the candidate fixes. Of its 69 questions about what an element is made of:

| | `lexical` | `model` |
|---|---|---|
| reach a card that writes | **29** | **20** |
| of them, `CREATE_MATERIAL` | 15 | 12 |
| of them, `REPLACE_MATERIAL` | 5 | 2 |

**Eight card-only fixes were tried and none was kept.** Each was measured on both backends, with and
without PR #450's `LIST_MATERIALS`, and the qualifying ones went to skeptics writing fresh sentences.
Every one that took crossings away moved something else the wrong way: a negated question off
`FIND_UNUSED_MATERIALS`, a request to make a material off `CREATE_MATERIAL`, a selection or an unrelated
wall question onto a write. The row lists each with the sentence that broke it.

**Why a card cannot settle it, from the measurements:**

- **The words that decide these questions are incidental.** *what, which, does, this, are, that* are on
  more than half the cards and score nothing in the words route. What is left is *material* (on every
  material card) and *use* or *those*, which happen to be in the WRITE cards' purposes and identity and
  not in `READ_ELEMENT_MATERIAL`'s.
- **A short word matches only itself.** `_fts_query` makes a word of three letters or fewer an exact
  term, so *use* never reaches *using*, *unused* or *used*. Give *use* to the read, and it takes the
  negated questions from `FIND_UNUSED_MATERIALS`, which can only say *unused*.
- **The material cards sit on ties.** On `model` a swap between the routes fuses to an exact tie
  (2026-09-28 section), and dozens of these sentences are decided by under one rank. Almost any added
  sentence flips one somewhere.

**So the next measurement belongs to the retrieval layer** - the short-word rule, or the equal-weight tie
the 2026-09-28 section left alone because changing it cost the owner's questions - measured on his 79
first and on this file second, on both backends.

### The retrieval layer, tried the same day - five changes, none kept

Measured on `main` `aebca7ad`, before PR #450's `LIST_MATERIALS` merged; every change in
`brain/heron_search.py` alone, with no question test and no ranking by risk (D-01, D-101). Each was held to
the owner's 79 on both backends, this file, `check-routing`, `check-risk-crossings --revit 2024`,
`check-intrusion` and thirteen ranking suites; the one that held went to three skeptics.

| Change | Questions to a write, `lexical` / `model` (29 / 20 before) | Owner's 79 made worse | And |
|---|---|---|---|
| column filters - each field its own word rarity | 18 / 9 | 9 / 7 | 28 material sentences read to write |
| porter stemming for short words | 25 / 12 | 1 / 1 | 7 read to write |
| stemming and column weights | 27 / 13 | 7 / 8 | 23 read to write |
| a purpose's first paragraph indexed, the rest at 0.4 | 20 / 7 | 7 / 7 | 24 read to write |
| pairs of neighbouring words a card declares | 19 / 16 | **0 / 0** | skeptics: 4 reads sent to writes |

- **Plain column weights cannot reach these questions at all.** bm25 counts a word's rarity over the whole
  row and a weight only scales how often it occurs, so a word on more than half the cards scores nothing
  at any weight. 34 weightings were measured; weighting the declared sentences up made it worse.
- **The word pairs failed on a bias in the declarations, not in the code.** Requests say *these*, so
  *these elements* is declared by 30 writes and 12 reads and *these views* by 13 writes and none - and a
  question saying *these* was pushed toward a write: *"what size is this pipe"* reached `AUTO_SIZE_PIPE`
  and *"what type are these elements"* `CHANGE_ELEMENT_TYPE`. On the skeptics' 180 sentences it made 13
  more answers right and 8 fewer questions reach a write, against those 4 reads sent to writes and one
  right answer lost.
- **The fusion weights** were measured as well: 1.001 for nearness on `model` dropped owner question 3 out
  of the top five, through an exact tie, and every other value cost one of his questions.

**Whether a measured trade like the word pairs' is worth shipping is the owner's decision** - D-100 makes a
drop on his questions something reported, never a gate - and so is D-101's proposed half, which waits on a
test of what a question is.

**Decided 2026-10-11: the word pairs are not shipped.** The owner chose not to use them, on the
advice that a new crossing on an everyday read (*"what size is this pipe"*) costs more than the
material questions it saves; the candidate commit left GitHub the same day. D-101's half is still
open - [Row 5b-396](../docs/fragment-issues/section-5b-rows-376-400.md) holds both.

### What this does not establish

- **The sentences are agents' sentences**, written to measure and to break, not the owner's. His 79 did
  not move under any candidate that met the constraints.
- **One encoder.** Every `model` number is `potion-base-8M`.
- **Nothing here met Revit**, and no card was changed - and no ranking change was kept.

---

## 2026-10-09 — a room count answered by a change that places rooms

[Row 5b-401](../docs/fragment-issues/section-5b-rows-401-425.md). Measured on `main` `aebca7ad`, **480
fragments**, behind the 2024 wall, on **`lexical`** and **`model`** (`model2vec:minishlab/potion-base-8M`,
from a venv outside the repository, warmed before the first question), no re-ranker, every run on its own
scratch store. Repeated on `main` with PR #450's `LIST_MATERIALS` merged locally, **481**, and again on
`main` `36f02b54` after it merged, with the same result. Again on `main` `a2e00c7a`, **484**, against a trial
merge: the same, except that two room questions now reach a write on that `main` with or without this change
(row 5b-401 names them).

| *how many rooms are there* | `lexical` | `model` |
|---|---|---|
| `main` | `REPORT_AREA_VOLUME_COMPUTATIONS` (READ) | **`PLACE_ROOMS` (MODIFY)** |
| this change | `FILTER_ELEMENTS_BY_CATEGORY`, by identity | `FILTER_ELEMENTS_BY_CATEGORY`, by identity |

**Declared on the filter because that read is the one that answers it**: category `Rooms`, levelId none,
as row 5b-355 chose for *how many MEP spaces are in the model*. The counting cards take a set of elements
and refuse an empty selection, and `COUNT_BY_SPATIAL_CONTAINER` counts elements per room, not rooms.

**A declared sentence still adds its words to the card's text.** It put the filter at words #2 for *how
many rooms on each level*, which dropped two writes one rank each and broke their exact fused tie the
other way on `model`: `SET_ROOM_LIMITS` to `PLACE_ROOMS`, a write to a write. On `lexical` the same words
brought *how many spaces are there* and *how many spaces are in this model* to the filter, read to read.
Nothing else moved in 65 sentences, nor in `check-risk-crossings`, `score-routing` or
`check-skill-routing`.

**The kind is not fixed.** Of 20 ways of asking for a room count, 6 still reach a change on each backend
after this - `PLACE_ROOMS`, `SET_ROOM_LIMITS` or `CREATE_FROM_ROOM_BOUNDARIES`. That is row 5b-355's
finding for spaces, met again for rooms, and its remedy is the same: a re-design of `PLACE_ROOMS`' card,
or the owner reopening "warn, don't re-rank".

### What this does not establish

- **The 20 paraphrases are a session's**, not the owner's; the first ten were written before the card was
  touched.
- **One encoder.** Every `model` number is `potion-base-8M`.
- **Nothing here met Revit.** The filter is PROVEN on its own proof; a room count through it was not run.

---

## 2026-10-09 — listing the rooms answered by a change that places them

[Row 5b-426](../docs/fragment-issues/section-5b-rows-426-450.md). Measured on `main` `661384f6` (**480
fragments**) and again on `36f02b54` (**481**, after PR #450's `LIST_MATERIALS`), behind the 2024 wall, through `heron_brain.lookup`, on **`lexical`** and **`model`**
(`model2vec:minishlab/potion-base-8M`, from a venv outside the repository, warmed before the first
question), no re-ranker, every run on its own scratch store. Repeated with draft PR #463 - which
declares *how many rooms are there* on the same filter - merged locally.

| | `lexical`, `main` | `model`, `main` | this change, both |
|---|---|---|---|
| *list the rooms* | **`PLACE_ROOMS` (MODIFY)** | **`PLACE_ROOMS`**, words #1 + nearness #1 | `FILTER_ELEMENTS_BY_CATEGORY`, by identity |
| *show me all the rooms* | **`PLACE_ROOMS`** | **`PLACE_ROOMS`** | `FILTER_ELEMENTS_BY_CATEGORY`, by identity |
| *which rooms are missing services* | **`PLACE_ROOMS`** | **`PLACE_ROOMS`** | `CHECK_ROOM_MEP_COMPLETENESS`, by identity |

**Declared on the cards that answer them**, as row 5b-355 chose for a space count: the filter, category
`Rooms`, levelId none, lists every room with nothing selected; `REPORT_ROOM_SPACE_DATA` takes a set of
elements and is refused with nothing selected, so it follows the filter rather than answering first.
The missing-services question is `CHECK_ROOM_MEP_COMPLETENESS`'s own, and `COUNT_BY_SPATIAL_CONTAINER`'s
routing table already sent it there - a comment, which ranking cannot read.

**A declared sentence still adds its words to the card's text.** On `661384f6`, *show me all the rooms*
lifted the filter one place in the words ranking for *show me all the doors*, and on `lexical` that broke
a near-tie from `ZOOM_TO_ELEMENTS` (it moves the view) to `PLACE_HOSTED_FAMILY` (it puts a door into a
wall). On `36f02b54` `LIST_MATERIALS` had already tipped the same tie, so `main` answers it with the
write. The filter declares that sentence too: it is what answers it. A candidate
that also declared *the rooms are missing* on `PLACE_ROOMS` - where another card's table sends it - was
measured and dropped: it sent *which rooms are missing mep* and *how high are these rooms* to that write.

| 138 sentences, 93 written before any card was touched | `lexical` | `model` |
|---|---|---|
| answered by a write (MODIFY or above), `36f02b54` → this change | 47 → **39** | 48 → **42** |
| the same on `661384f6` | 47 → 40 | 48 → 42 |
| any answer riskier than before, at either commit | **none** | **none** |
| with PR #463 merged, that alone → with this | 46 → 39 | 47 → 41 |
| the owner's questions (`score-routing.py`), risk crossings | identical | identical |

**The kind is not fixed.** Of 12 other ways of asking to list, show or select rooms or spaces, 9 still
reach a change on `lexical` and 10 on `model`, nearly all `PLACE_ROOMS` - row 5b-355's finding for
spaces, met again for listing, with the same remedy: a re-design of `PLACE_ROOMS`' card measured on both
backends, or the owner reopening "warn, don't re-rank". The same shape sits outside rooms: *show me all
the walls*, *list the pipes*, *list the windows* and the others the row names reach writes on `main`.

### Re-measured 2026-10-11 on `6b3bd57d`

Twenty-eight commits on, with PR #463 merged, in clean venvs (lexical with no model; `model` without the
re-ranker the live laptop now runs). *show me all the doors* now reaches a read on `main`, and declared on
the filter it sent `PLACE_HOSTED_FAMILY`'s routing-table claim *put doors in the walls at these points* to
`CREATE_WALL` on `lexical`, so that declaration is withdrawn. *show me all the rooms* tipped *show me all the
walls* to `SET_WALL_CONSTRAINTS` on `model`, a near-tie of one rank, so the filter declares that sentence
instead.

| 138 sentences, `6b3bd57d` → this change | `lexical` | `model` |
|---|---|---|
| answered by a write | 46 → **39** | 46 → **40** |
| any answer riskier than before | **none** | **none** |
| `check-routing` claims not reached | 30 → 30 | 33 → 33 |
| the owner's questions, risk crossings | identical | identical |

### What this does not establish

- **The sentences are a session's**, not the owner's. The 49 written after the first measurement were
  written to look for a pattern in what it moved.
- **One encoder.** Every `model` number is `potion-base-8M`.
- **Nothing here met Revit.** The filter is PROVEN on its own proof; a room list through it was not run.

---

## 2026-10-17 — 120 plain questions frozen and scored, the owner's call and D-101 measured

Measured on `main` `37ccfbd0`, **569 fragments**, no Revit filter, through `heron_brain.lookup`, on
**`lexical`** and **`model`** (model2vec 0.10.0, `minishlab/potion-base-8M`, from a venv outside the
repository), no re-ranker, every run on its own scratch store.

**The 120 plain questions of [rows 5b-477 and 5b-478](../docs/fragment-issues/section-5b-rows-401-425.md)
are frozen** into [`tests/data/plain-questions.yaml`](../tests/data/plain-questions.yaml) and scored by
`score-routing.py` beside his 79; the first two rows of their table above are these runs.

| | `lexical` | `model` |
|---|---|---|
| plain questions answered by a write, of 120 | **27** (row 477: 9, row 478: 18) | **32** (15, 17 - the rows' own figures, reproduced) |
| answered by an exact declared phrase | 24 | 24 |
| the read the row names, first / top 3, of 41 | 20 / 32 | 17 / 30 |

**His 79 have slipped since the last recorded run** (2026-09-23, 398 fragments; the rows dated today in
his table): handed a change **5 → 9** on `lexical` and **9 → 11** on `model`, first place 19 → 17 on
`model`. 171 fragments arrived between the two. The tool names every question that moved; reported,
not acted on here (D-100).

### The owner's call - 23 sentences measured, not declared

Rows 477 and 478 leave 24 questions as *"a PROVEN read answers it, so declaring there is the owner's
call."* The 23 advised in the work note `2026-10-17-plain-questions-owner-call.md` (retired once #565 merged; git history holds it at `5fa14fd8`)
were declared in a scratch copy only - **nothing is declared in the repository until he rules**:

| | `lexical` | `model` |
|---|---|---|
| plain questions answered by a write | 27 → **13** | 32 → **9** |
| his 79, handed a change | 9 → 9 | 11 → **9** |
| his 79, moved down | #2, 4th → 5th, read to read | #76, 1st → 2nd, read to read |
| any answer on any set riskier than before | none | none |

### D-101's second half - a risk ceiling, measured as a scratch filter

`heron_retrieve.eligible` patched in a scratch copy to drop fragments above a ceiling, every set asked
with and without it, and his 79 scored with the filter applied only to the rows a policy flags:

| His 79 | handed a change, `lexical` / `model` | 1st | right answers lost |
|---|---|---|---|
| no filter | 9 / 11 | 18 / 17 | - |
| a host never wrong about "no change wanted", ceiling READ | 2 / 2 | 18 / 17 | 1 / 0 |
| the same, ceiling at the write line | **0 / 0** | 18 / 18 | 1 / 0 |
| Heron flags by the first word or a `?` | 6 / 5 | 16-17 / 15-16 | 4-5 / 3 |

The first-word test flags 23 of his 79 and six of them want a change, his *"How many sprinklers do I
need?"* among them; it misses 14 of his read requests phrased as instructions. The never-wrong host is a
ceiling, not a forecast - how often the real one is right was not measured.

### The sweep reproduces

`check-risk-crossings.py --revit 2024`, three runs per backend after one change in
`heron_scope.Store._create`, which re-wrote the store's `meta` rows on every open: byte-identical
reports, and the store's md5 the same before and after every run (4 crossings on `lexical`, 2 on
`model`). The identity misses of 2026-09-17 were another checkout's rebuild landing between this one's
rebuild and its read - reproduced on that day's code; [row 116](../docs/fragment-issues/section-5-rows-101-125.md)
carries it.

### Applied the same day - the 23 declared, and D-128 built

The owner chose the advice (*"do it the best only"*): the 23 sentences are declared on their cards, and
D-101's half is [D-128](../docs/DECISIONS.md) - `heron_lookup(question=true)` leaves out every fragment
above the level just below the change door's. Before it was built, the host's own calls were measured: a
fresh agent given only the tool's description and 349 shuffled sentences, never the answer key, set the
flag on each - on three wordings, because D-118's budget for the always-loaded tools left about seventy
characters: one of 750 (his 79 handed a change 9 → 2 and 9 → 1), a short one (9 → 3 and 9 → 3), and the shipped one,
the short one with *"selecting, isolating or zooming is not a change"* back. The shipped wording
flagged all 120 plain questions, 36 of his 79 (none wanting a change) and 1 of 150 write-card
utterances. Measured on the
finished tree, scratch stores:

| | `lexical` | `model` |
|---|---|---|
| plain questions answered by a write - flag off / on | 13 / **0** | 9 / **0** |
| the named read first, of 41 - flag off / on | 40 / 41 | 40 / 41 |
| his 79, handed a change - flag off / with the host's flags | 9 / **1** | 9 / **1** |
| his 79, first place - flag off / with the host's flags | 18 / 18 | 17 / 19 |
| the material questions answered by a write - flag off / on | 24 / 0 | 16 / 0 |
| `check-risk-crossings --revit 2024` (flag off) | 4, as before | 2, as before |

`score-routing.py --record` measured the flag-off path - the rows dated today in both tables, the plain
set under its new key `b5734ccb` (three answers changed on his word) - and named the same four movements
the scratch copy had predicted: #2 and #76 down a place, read to read; #19 and #43 up.
`tests/test_routing_phrases.py` on the trained backend fails the same four checks as on `main`.

**Re-measured after merging `main`'s #555** (570 fragments; row 5b-499 made `ISOLATE_ELEMENTS` a
MODIFY), with *"isolating"* taken out of the shipped wording - it now says *"Selecting or zooming is not a
change"*. The host's flags: all 120 plain questions, 32 of his 79, 1 of 150 write-card utterances. His
79, handed a change flag off → with the host's flags: **8 → 1** on both backends; first place 18 → 18 and
17 → 17; in the top three 27 → 29 and 28 → 32. Plain questions to a write, flag off / on: 13 / 0 and
9 / 0, as before. `check-risk-crossings --revit 2024` reports 6 on lexical, the same six as a clean
`main` - #555's isolate re-rating, not this change.

**One move outside the frozen sets, found by `check-routing`, recorded and not fixed.** On `lexical`
only, `PLACE_HOSTED_FAMILY`'s routing-table claim *"put doors in the walls at these points"* now reaches
`CREATE_WALL` - a change to a different change, on a near tie; `CREATE_WALL` was second before. Measured
one card at a time, it is *"which doors have no tag"* on `FIND_UNTAGGED_ELEMENTS`: one more card saying
"doors". On `model` it still reaches `PLACE_HOSTED_FAMILY`. Declaring it on its own card is the usual
repair and is closed here: `tests/test_routing_phrases.py` holds that no card declares it, so ranking
decides.

### What this does not establish

- **The 120 are a session's sentences**; his 79 decide. One encoder for every `model` figure.
- **Nothing met Revit.** The measurements before the owner's word lived in scratch copies; what he
  approved is in the repository, and the host's flags are one agent's calls on one day, not a host
  watched over real work.

---

## 2026-10-17 — the re-ranker reads a card's first declared sentences (D-134)

Measured in a cloud session that reached huggingface.co, on `main` `e309c81` and again on `c2f2765`,
**571 fragments**, `heron_retrieve.find` at Revit 2024 and `score-routing` through `heron_brain.lookup`,
every run on its own scratch store, one at a time. Backends: `lexical` (PyYAML only), `model`
(model2vec 0.10.0, `minishlab/potion-base-8M`), `model+rerank` (the same with
`cross-encoder/ms-marco-MiniLM-L-6-v2`, sentence-transformers 6.1.0 - the owner's PC) and
`lexical+rerank`. [Row 5b-978](../docs/fragment-issues/section-5b-rows-976-1000.md) has the frozen
sentences, every sentence that moved onto a change, and the costs.

**The change:** the passage the cross-encoder reads for a fragment is its identity, its first eight
utterances (64 words at most, whole sentences), its capability and its domain - the utterances carried in
the store's `rerank_said` at index time. Before it was the identity, capability and domain.

| `main` -> branch, on `e309c81` | `model+rerank` | `lexical+rerank` |
|---|---|---|
| his 79: first / top three | 12 -> **17** / 18 -> **27** | 12 -> **17** / 25 -> **32** |
| his 79: asked for no change, handed one | 16 -> **11** | 17 -> **11** |
| plain questions answered by a change, of 120 | 34 -> **24** | 30 -> **23** |
| `check-routing` claimed and not reached | 115 -> **41** | 114 -> **42** |
| `check-risk-crossings --revit 2024`, a write over a read | 11 -> **9** | 15 -> **6** |

**On `lexical` and on `model` nothing moved**: the same 359 answers, and all six tools printed the same
on both trees. Three utterances instead of eight helped his 79 as much and gained no paraphrase; the
owner was shown both and chose eight.

### What this does not establish

- **The 120 plain questions and the 120 row sentences are sessions' words**; his 79 decide, and they are
  one sample on one day.
- **It is one cross-encoder and one encoder.** Another re-ranker model reads the same passage
  differently.
- **Nothing met Revit**, and the timings are this container's, not his laptop's.

---

## 2026-10-17 — eight sentences of 2026-10-14, Revit 2020, and four more plain questions (row 5b-1005)

[Row 5b-1005](../docs/fragment-issues/section-5b-rows-1001-1025.md). Ajmal PS listed eight sentences measured
on 2026-10-14 with the Revit 2020 filter, four of which reached a write or an export. **Re-measured first
on `main` `c2f2765a`, 571 fragments**, through `heron_brain.lookup` behind the 2020 wall, each backend on
its own private store: `lexical` (`python -s`, no model2vec) and `model` (model2vec 0.10.0,
`minishlab/potion-base-8M`, no re-ranker). Then repaired with utterances and comments only - no `impl/`
touched, every proof stands - and measured the same way:

| sentence | `main`, lexical / model | this change, both |
|---|---|---|
| list the revisions in the project with their dates | `LIST_REVISIONS` / **`CREATE_REVISIONS_FROM_SHEET_DATES`** | `LIST_REVISIONS`, identity |
| find the revision with date 04-Jun-2026 | **`EDIT_REVISION`** / `FIND_DATES_IN_VIEWS` | `LIST_REVISIONS`, identity |
| list the saved selection sets in the model | **`UPDATE_SAVED_SET`** / `SELECT_FROM_SAVED_SET` | `REPORT_VIEW_FILTERS`, identity |
| save the current selection as a selection set | `CREATE_SELECTION_FILTER` / the same | unchanged - already right |
| load a saved selection set and select its elements | **`UPDATE_SAVED_SET`** / `SELECT_FROM_SAVED_SET` | `SELECT_FROM_SAVED_SET`, identity |
| create a view/sheet set with these sheets for DWG export | **`EXPORT_VIEWS_TO_DWG`** (PUBLISH), both | `MANAGE_SHEET_SETS`, identity |
| add sheets to an existing print set | `MANAGE_SHEET_SETS`, both | unchanged; #574 then gave it an `add` mode (DRAFT) |
| how many view/sheet sets are there in the model | `LIST_SHEET_SETS`, both | unchanged - PR #530 holds |

Bold is a write or an export answering what the row did not ask for.

**What else moved, `main` against this change, the same stores:**

| | `lexical` | `model` |
|---|---|---|
| his 79, `--revit 2020` and with no filter | identical, question by question | identical |
| the 120 plain questions | identical, question by question; 12 to a write | identical; 10 to a write |
| the four joining them (n 121-124) | all four first | all four first |
| 60 held-out sentences written before any card changed - revisions, selection sets, sheet sets, other domains | 2 moved, both to `LIST_REVISIONS`: one from `EDIT_REVISION`, one from `FIND_DATES_IN_VIEWS` | 6 moved: 2 writes to the right read, 1 write to a read, 1 read to the right read, 1 read to the right change, 1 read to a read |
| the 10 from other domains | identical, top five and all | identical |
| `check-routing`, claimed and not reached | identical | identical |
| `check-risk-crossings --revit 2020` | the same crossings | the same |
| `check-skill-routing` | the same winners | the same winners; one runner-up #12 -> #13 |
| `tests/test_routing_phrases.py` | - | PASSED, as on `main` |

**The first try moved two claims, and they were repaired before this was recorded.** With only the
eight declared, the trained model served *"create revisions for the dates on the sheets"* - a change,
claimed by five cards' tables - to `LIST_REVISIONS`, and *"the filter list is full of rubbish"* to
`REPORT_VIEW_FILTERS` instead of `FIND_UNUSED_DEFINITIONS`. Both were undeclared claims of their own
cards, and both are declared there now (row 5b-387's repair); every number above is after that.

**Still reaching a write, the same as `main`, and left alone - they are the held-out sentences:**
*find the revision dated 12-Mar-2025* (`EDIT_REVISION`, both), *what date is revision 2* (`EDIT_REVISION`,
both), *find revision with date 01/02/2026* (`EDIT_REVISION`, `model`; now `LIST_REVISIONS` on lexical),
*how many saved selection sets are in the model* (`UPDATE_SAVED_SET`, lexical).

**Measured again after merging `main` `2c1b4786`** - #574 (sheet sets version 2, modes `add` and `remove`)
and #616 (the re-ranker reads a card's first declared sentences, D-134) among the commits - on fresh
stores, the same way: the eight as above on both backends; his 79, the 120, claimed-and-not-reached, risk
crossings, skill winners and `test_routing_phrases` unchanged against that `main`. Held out, 2 moved on
lexical and 4 on `model` (*make a sheet set for the IFC issue* and *add these sheets to the issue set* no
longer move, #574's card having changed under them), none towards a write. No re-ranker was installed in
either run, so #616's change is not exercised here.

**Found on `main`, not this change:** plain question #70, *which schedules are not on a sheet*, reaches
`PLACE_SCHEDULE_ON_SHEET` (MODIFY) on `model` at 571 fragments; the recorded run at 569 had a read.

---

## 2026-11-26 — the cross-encoder re-ranker is removed (D-201); model2vec stays optional

[D-201](../docs/decisions/D-201.md), the owner's decision the same day after these figures. Measured in a
cloud container on `main` `5d9941bb` and on the branch that removes the re-ranker, **753 fragments**, no
Revit filter, `tools/score-routing.py` through `heron_brain.lookup` on a scratch store. Backends:
`model` (model2vec, `minishlab/potion-base-8M`) and `lexical` (the same Python with the trained model
set aside). **sentence-transformers was not installed, so no run here re-ranked** - and no PC but the
owner's ever had it: Setup installs from `requirements-lock.txt`, which holds neither add-on.

**Why it went, from figures already above:** at 571 fragments on 2026-10-17, after D-134, the owner's
backend (`model+rerank`) put the right tool first for **17** of his questions and in the top three for
**27**, handing **11** a change; the model alone the same day **17**, **28** and **8**. About **+80 ms a
question** (D-134's record), the largest optional download (a torch build, 500 MB to 2 GB), and
**2.0 to 2.3 GB** a chat on his laptop with it installed (2026-10-11, docs/WHAT-TO-INSTALL.md).

**Before and after the removal, identical.** `score-routing` on `model` and on `lexical`, and
`tests/test_routing_phrases.py` on both, gave the same answer to every sentence on `main` and on the
branch; the only lines that differ are the test's own wording for the one question the owner closed as
by design (row 5b-1293), which nowhere asks now. The rows above for this date are those runs, and the
failing checks below are the same on both trees:

| 753 fragments | `lexical` | `model` |
|---|---|---|
| his 79: first / top three | 23 / 32 | 20 / 31 |
| his 79: asked for no change, handed one | 9 | 6 |
| 124 plain questions reaching a write | 9 | 15 |
| `tests/test_routing_phrases.py` | 13 checks fail - 10 routing, 3 that ask for the model itself | 6 checks fail (row 5b-1882) |

**model2vec stays optional:** better on one line, worse on two, and it needs huggingface.co once.

### What this does not establish

- **The owner's PC was not measured.** Its answers become the model's; the 6 `test_routing_phrases`
  failures above are what it should now show, and they are card wording, owed in their rows.
- **One sample of his 79, on one day, at one library size.** Nothing met Revit.

---

## 2026-11-26 — card wording on 30 cards, his 79 and the plain questions on both backends (row 5b-2049)

[Row 5b-2049](../docs/fragment-issues/row-5b-2049.md), GitHub issue
[#1422](https://github.com/Ajmalpshaik/Heron-AI/issues/1422). The owner asked for better tool
descriptions after about half his questions found no right tool. **Utterances only, on 30 cards** - no
identity, purpose, contract or `impl/` - each a general modeller line that pairs a job's verb with the
set, colour, size or category said beside it; none is one of his 79, a plain question or a suite
sentence, and none is another live card's. Measured in a cloud container (no Revit), `main` `b83b30db`
(and again on `35cd59e0`, the same figures) against the branch, 754 cards, every run on a store of its own built fresh: `lexical`, and `model`
(model2vec, `minishlab/potion-base-8M`, no re-ranker).

| | `lexical`, main -> branch | `model`, main -> branch |
|---|---|---|
| his 79 - first | 23 -> 34 | 20 -> 30 (29 on `8941e9a8`, below) |
| his 79 - top three | 32 -> 43 | 31 -> 37 |
| his 79 - not found | 30 -> 18 | 29 -> 21 |
| asked for no change, handed one | 9 -> 7 | 6 -> 6 |
| a change asked for, a different change given | 20 -> 14 | 15 -> 12 (13 on `8941e9a8`) |
| plain questions answered by a change | 9 -> 9, identical question by question | 15 -> 15, identical |
| 400 sentences frozen before the first edit - wanted answers | 122 -> 153 of 232 | 121 -> 152 of 232 (151 on `8941e9a8`) |
| the same - questions reaching a write | 15 -> 14 of 152 | 22 -> 19 of 152 |
| the same - answers moved the wrong way | 0 | 0 |
| `tests/test_routing_phrases.py` | 9 -> 8 routing failures, none new | 6 -> 3 failing checks |

The 400 were his 79, the 124 plain questions, the suite's own sentences and 116 held out and never
declared; `tools/score-routing.py --sentences ... --tree <main> --compare`. Also measured: `check-routing`
claimed-and-not-reached 76 -> 75, its words and nearness rates unchanged; `check-risk-crossings`
question-to-write crossings 5 -> 4; the skill rows `lexical` 4 -> 3 of 7 (#72 3rd -> 4th).

**After the change was opened, CI's sweep on `lexical` failed `tests/test_embed.py`:** two lines added to
`SET_SELECTION` (*zoom to it*, *zoom to that one*) moved its character n-grams so that *put them on the
screen* found `ZOOM_TO_ELEMENTS` nearest (0.600 against 0.590). They had moved none of his questions and were
taken back. It was missed here because model2vec is installed in this container, so that suite took its
trained-model branch; every suite was then run with model2vec blocked, as CI runs them, and each exits 0 or 3.
**Measured again on `main` `8941e9a8`** after merging it: every figure above except that on `model` #63
(*Move all the FCUs from 2400 to 2700*) went back to `WRITE_ELEMENT_PARAMETERS`, 0.03136 against 0.03132 -
`MOVE_ELEMENTS` went to DRAFT on `main` with its version 4 (#1419) and lost the PROVEN nudge, not a word of
this change. **And on `main` `02780d9a`**, after the re-ranker's removal (#1411) merged: the same again, but for
#13 on `model` (5th to not found; not first either way). The `--record` rows above are this final tree's.
Every suite, with model2vec blocked as CI runs them, exits 0 or 3 (`test_bridge_roundtrip`,
`test_routing_phrases`). *Put them on the screen* now finds `SET_SELECTION` first by only 0.601 against
0.600 for `ZOOM_TO_ELEMENTS` on lexical - a thin margin that the next card touching either may cross.

**A first try moved three routing-table claims, repaired before this was recorded:** *the duct is
missing from my schedule* (to `CREATE_SCHEDULE`), *what parameters does this have* and *how many square
metres* - the last declared on `MEASURE_ELEMENT_VOLUME`, row 5b-387's repair. **Tried and taken back:**
lines for ownership in a cloud model, wrong-category families and a size chart moved nothing or took
*colour the ducts by size and show it as a chart* from `COLOR_BY_PARAMETER`; lines a hair from a frozen
sentence were not written, even where they would have won it.

**Left, and why:** the three curtain-wall selects of the suite reach `SET_CURTAIN_WALL_GRID` on `model`
(`SELECT_BY_PARAMETER_VALUE` first by words, 15th by nearness - row 5b-329's residue); most of his rows
still not found carry MEP nouns that pull MEP writes; #41 is an exact declared phrase of
`FILTER_ELEMENTS_BY_CATEGORY`. Many top places are exact ties broken by the words route, so a card added
later can move them.

### What this does not establish

That any answer is right in Revit - routing is measured here, never run against a model; and anything
about `model+rerank`, which was not asked - the re-ranker was removed the same day ([D-201](../docs/decisions/D-201.md)), so the owner's PC now ranks on `model`.


## 2026-11-26 — model2vec is removed too (D-203); one built-in search for every PC

[D-203](../docs/decisions/D-203.md), the owner's decision the same day: *"ok remove model2vec also"*. It was
taken on the figures the proposing session measured on the card wording of #1424 at 753 fragments -
`lexical` against `model`, his 79 first **34 / 30**, top three **43 / 37**, not found **18 / 21**, a
question handed a change **7 / 6**, 124 plain questions reaching a write **9 / 15**, a lookup median
**109 / 147 ms** - recorded in D-203, not re-run here.

**Before and after the removal, on `lexical`, identical.** Measured in a cloud container that has model2vec
installed, so the "before" turned it off in the process (`heron_embed._MODEL_CACHE[:] = [None]`) and the
"after" has no code that could load it: `main` `2ee4d03f` against the branch, **754 fragments**, no Revit
filter. `tools/score-routing.py` on his 79 and the 124 plain questions printed the same report line for
line (only the store's path, md5 and timing differ); nine frozen sets,
`tests/data/routing-sentences-*.yaml`, 540 sentences, `--sentences --backend lexical --compare` the
before records: **0 answers changed**. `tests/test_routing_phrases.py` failed the same nine routing
checks on both trees.

**Then card wording, measured the same way.** Thirteen general utterances on `offset-tags-from-host`,
`select-by-host`, `list-views-on-sheet` and `edit-text-values` (row 5b-2053): his 79 and the 124 plain
questions answer as before - the rows above for this date are that tree, by `--record`; the nine frozen
sets moved two of 540, one wanted (*"which doors are hosted in the stair..."* now `SELECT_BY_HOST`) and
one neutral (*"put two windows in the north wall"*, still not `PLACE_HOSTED_FAMILY`, now a read rather
than another write); `tests/test_routing_phrases.py` went from nine routing failures to seven, which it
records open and waits on (exit 3). **With #1424 merged the same day** (its wording on 30 cards, the entry
above) two more pass - *"rename the schedule"* and *"check if volume calculation is enabled"* - and five
stay open. On the merged tree, against `main` `d79ac5a9` (#1424 in) with the model blocked: his 79 answer
exactly as there (first 34, top three 43, not found 18); of the 124 plain questions one moved, #103 *"what is
the thermal resistance of this wall"*, from one write to another (`CREATE_WALL_ELEVATION` to
`SHAPE_WALL_TOPS_TO_ROOF`), so 9 still reach a write. The last two rows for this date are that tree.

| 754 fragments, `lexical` | before | after |
|---|---|---|
| his 79: first / top three | 23 / 33 | 23 / 33 |
| his 79: asked for no change, handed one | 9 | 9 |
| 124 plain questions reaching a write | 9 | 9 |
| `tests/test_routing_phrases.py` routing failures | 9 | 7, recorded open (row 5b-2053) |
| ... with #1424 merged | - | 5, recorded open |

### What this does not establish

- **The owner's PC was not measured.** It ranks on this search now, and should answer as above.
- **That the model is worse at meaning.** It was not better on his questions; meaning was not measured
  apart from them. Nothing met Revit.

---

## 2026-11-26 — short forms added to a request before the search: measured, no gain, nothing built

The owner asked for fragment finding to be as good as it can be, and several of his 79 use MEP
short forms (*VCD*, *FCU*). The lexical backend scores a synonym zero (`brain/heron_embed.py`), so
*VCD* and *volume control damper* share nothing either route can see. **Tried:** a modeller's own
list in Heron's home, read in `heron_retrieve.find` only after his exact words missed the identity
and cache routes. Each recorded long form was **added after** his words, never in place of them,
so the words route and the nearness route both saw it. The product shipped no list
([D-34](../docs/decisions/D-34.md)). The code is in git history at branch commit `22312531`
(pull request #1447). **It was taken out again before merging, and nothing of it ships.**

**The three entries measured** were the owner's site words, rows 7 to 9 of
`docs/work-notes/plans/earlier-brain/03-owner-data.md` (lines 38 to 40), recorded and approved by
Ajmal PS on 2026-09-23. No other Heron file states the meaning of a short form.

| short form | long form added | his row says |
|---|---|---|
| VCD, VCDs | volume control damper | *Volume Control Damper — a Duct Accessory family* |
| AHU | air handling unit | *Air Handling Unit — Mechanical Equipment* |
| FCU | fan coil unit | *Fan Coil Unit — Mechanical Equipment* |

Measured in a cloud container with no Revit, 754 cards, `lexical` only. model2vec is installed
there, so it was blocked as CI runs: in process, and by a module on `PYTHONPATH` that raises
ImportError. Every run used a store of its own. Commands: `tools/score-routing.py` for his 79 and the
124 plain questions, and `--sentences ... --tree <main> --compare` for 18 new short-form
sentences frozen before any code. None of the 18 is one of his 79.

| `lexical` | main `02780d9a` | with no list | with the 3 entries | main `d79ac5a9` (after #1424) | with no list | with the 3 entries |
|---|---|---|---|---|---|---|
| his 79 - first | 23 | 23 | **16** | 34 | 34 | **30** |
| his 79 - top three | 33 | 33 | **30** | 43 | 43 | **41** |
| his 79 - not found | 29 | 29 | **31** | 18 | 18 | **19** |
| asked for no change, handed one | 9 | 9 | **11** | 7 | 7 | **10** |
| a change asked for, a different change given | 20 | 20 | **23** | 14 | 14 | **15** |
| plain questions answered by a change | 9 | 9 | 9 | 9 | 9 | 9 |
| 18 new sentences - wanted answer first | 6 of 14 | 6 | **3** | 8 of 14 | 8 | **7** |
| the same - questions reaching a write | 1 of 2 | 1 | 1 | 0 of 2 | 0 | **1** |

**The variant tried:** a long form with the Revit category added (*volume control damper duct
accessory*, *... mechanical equipment*), measured on main `02780d9a`. It was worse: 15 first, 32 not
found, 14 handed a change.

**Why it loses.** With no expansion, *VCD* matches nothing, so the action words (*isolate*, *hide*,
*count*) decide, and they pick the generic action card. Adding the long form lets cards whose own
text names that equipment rank above the action card:
- `PLACE_ACCESSORY_ON_RUN` for dampers;
- `CHECK_EQUIPMENT_CLEARANCE` and `REPORT_CONNECTORS` for AHU and fan coil.

*Isolate all the VCDs* fell from 1st to 2nd, and *Zoom to that VCD* fell from 1st to not found.
The only wins were equipment questions, such as *check the service space around the AHU*.

**Not tried, each needing its own measurement:**
- expansion on the nearness route only;
- the added words weighted below the modeller's own;
- his short forms written into the utterances of the cards that do the job. That is card text, not a
  lookup list.

### What this does not establish

- Nothing about the trained backend: model2vec was blocked throughout, and its removal is in hand.
- Nothing about an office's longer list, or about site words that are not short forms.
- Nothing about the three untried variants above.
- That any answer is right in Revit: routing was measured here, never run against a model.

D-34 is not closed by this. It still holds a site word to be knowledge in the modeller's own store.

---

## 2026-11-26 — a question's near-tie handed to the read: nothing for the flag to settle, and risk ranking measured, built at the smaller margin and taken back

Asked: on a near-tie, a question should go to the read rather than the write. Measured in a cloud
container on `main` `2ee4d03f`, **754 fragments**, `lexical` only (the trained model set aside), no Revit
filter, `tools/score-routing.py` through `heron_brain.lookup` on a scratch store.

**The host's own flag leaves no tie to break.** With `question` true, D-128 leaves every write out
before ranking, so a read is never in a contest with one. With the flag set the way a host that is never
wrong would set it - every plain question, and each of his rows whose answer key is below the write line:

| 754 fragments, `lexical` | flag off | the host's flag |
|---|---|---|
| his 79: first / top three | 23 / 33 | 25 / 34 |
| his 79: asked for no change, handed one | 9 | **0** |
| his 79: a change asked for, a different change given | 20 | 20 |
| 124 plain questions reaching a write | 9 | **0** |

**Without the flag the ones that reach a write are not near-ties.** *"does this duct have lining"* goes to
`SET_DUCT_LINING` with the nearest read 13.0 fusion ranks behind; *"which elements are on the wrong
workset"* to `SET_ELEMENT_WORKSET`, the nearest read 4.5 behind. Seven of the nine plain ones have their
nearest read more than four ranks behind. No tie-break reaches them; only the flag does, and it does.

**Ranking by risk, measured as a scratch patch and not built.** With no flag, when the winner is at or
above the write line and a card below it sits within a margin of the winner, the card below goes first.
It reads no words of the request, only declared risks and scores - but it is ranking by risk, which every
retrieval change above has held back for the owner (D-101's proposed half,
[#954](https://github.com/Ajmalpshaik/Heron-AI/issues/954)'s open choice):

| flag off, `lexical` | main | margin = the status nudge's span (0.61 rank) | margin = one rank |
|---|---|---|---|
| his 79: first / top three | 23 / 33 | 23 / 33 | **22** / 33 |
| his 79: asked for no change, handed one | 9 | 8 | 8 |
| 124 plain questions reaching a write | 9 | 8 | 7 |
| `tests/test_routing_phrases.py` checks failing | 13 | 12 | not run |
| `tools/check-risk-crossings.py` crossings | 5 | 5 | not run |

At the narrower margin it moved two answers - *"what export settings are there"* to `LIST_EXPORT_SETUPS`,
the read that answers it, and *"How many sheets are there for the duct layout?"* to `LIST_VIEWS_ON_SHEET`,
a read but not the key's `COUNT_ELEMENTS` - and one routing phrase. At one rank his own change request
*"Place a door in every room, like the one I placed."* lost its first place to a read.

### Built at the smaller margin, then taken back: no margin is safe

The owner answered after seeing the table: *"Yes, small safe margin"*. The 0.61-rank margin was built as
`heron_retrieve.prefer_unchanging`, with the line read from `question_ceiling()` and passed by
`heron_brain.lookup`. On the branch merged with `origin/main` `1e4a2012`, 754 fragments, `lexical`, it moved the
same two answers as the scratch patch, so his 79 handed a change went 9 to 8 and the plain questions 9 to 8,
with first place and top three unchanged.

**CI then failed `tests/test_brain_reachable.py`.** *"join this roof to that roof"* is a change request whose
answer is `SHAPE_WALL_TOPS_TO_ROOF`, and it went to `REPORT_ROOF_REACH`, a read **0.23** of a rank behind. The
local run had not asked that suite; `check-gaps` was still running when the branch was pushed. The gaps that
decide it, all `lexical` and with the flag off:

| sentence | asked for | write first, nearest read behind it by |
|---|---|---|
| *"join this roof to that roof"* | a change | **0.23** rank |
| *"what export settings are there"* | a question - helped | 0.41 rank |
| *"How many sheets are there for the duct layout?"* | a question - helped | 0.49 rank |
| *"Place a door in every room, like the one I placed."* | a change | 0.68 rank |

A margin that helps either question (above 0.41) takes the roof request off its write, and a margin that keeps
it (0.23 or less) helps no question. The two routes' places do not separate them either. In both the roof
request and the export question, the read is nearer by meaning and further by words. Any rule that does
separate them would have to read the words, which is against D-01. **So there is no safe version on this
library, and no code was kept.** [D-209](../docs/decisions/D-209.md) keeps its number as Rejected, and the
host's `question` flag remains the fix: 0 and 0 with it.

### What this does not establish

- **The flag column is the answer key standing in for the host**, not a host; D-128 measured a real one.
- **`tools/check-routing.py` could not show the patch**: it asks for one candidate, so there was no
  runner-up to move.
- **Lexical only, one library size, one day.** Nothing met Revit, and no ranking change was kept.

---

## 2026-11-26 — the words index tuned by measurement: stemming, field weights, a domain hint, fusion - nothing kept

The owner asked for fragment finding to be made the best it can be. Three levers in
[`heron_search.py`](heron_search.py)'s index and rank, and the fusion constants in
[`heron_retrieve.py`](heron_retrieve.py), each measured on its own and kept only if his 79 rose (first or
top three) with nothing less safe - no question handed a change more often, document retrieval no worse,
no guard newly failing. **None met it, and no code changed.** Measured on `main` `02780d9a` (and first on
`2ee4d03f`, the same answers wherever both were run), **754 fragments**, no Revit filter, backend
**`lexical`** (model2vec set aside in the process), every run on its own scratch store, each variant set
by an environment switch in a scratch copy of the tree - with every switch at its default the copy gave
`main`'s answers question for question.

| Lever, `lexical` | his 79: first / top 3 / not found | asked for no change, handed one / a different change | 124 plain reaching a write | `check-routing` claims not reached | `test_routing_phrases` checks failing |
|---|---|---|---|---|---|
| `main` | 23 / 33 / 29 | 9 / 20 | 9 | 74 | 13 |
| porter stemming (`porter unicode61`), on a fresh store | **16** / 32 / 30 | **12** / 24 | **14** | 76 | **18** |
| porter, with prefixes off or from six letters | 16 / 30 / 31 | 12-13 / 24 | 13-14 | | |
| plurals folded in the query only (*walls* → *wall*\*, *-ies* → *-y*) | 19 / 33 / 30 | 11 / 22 | **15** | 76 | 15 |
| identity + utterances weighted 2 (bm25 2,1,1,1) | 20 / 33 / 31 | 9 / 21 | 8 | 73 | 13 |
| identity alone weighted 2, its utterances a column of their own | 22 / 34 / 29 | 9 / 20 | 9 | | |
| eleven other weightings at `2ee4d03f` (identity 1.5 or 3, capability 2, purpose 0.5 or 2, domain 0.5, 2 or 4, utterances 0.5) | 21-23 / 31-33 | 8-10 / 19-21 | 8-11 | | |
| nearness weight 0.55 on `lexical` (0.6 now) | 23 / 33 / 29 | 9 / 20 | 9 | **72** | **12** |
| nearness weight 0.65 | **25** / 33 / 29 | 9 / **19** | 9 | 76 (at `2ee4d03f`, 75 → 76) | 13 |
| nearness 0.5 / 0.7 / 0.8 / 1.0 | 23-25 / 32-33 | 8-9 / 19-20 | **10-11** | 78 at 0.7 (at `2ee4d03f`) | 12 at 0.5 |
| RRF constant 30 / 100 - and at 100 one rank (0.000097) is narrower than the PROVEN nudge, so status would outrank matching | 23 / 24, top 3 33 | 9 / 20 | 10 / 9 | | |
| a route's missing rank filled as pool + 1 | 24 / 32 / 29 | **10** / 17 | **12** | | |
| nearness asked 40 deep, with and without that | 23 / 32-33 | 9 / 19-20 | 9 | | |

`check-risk-crossings --revit 2024` (5 and 3) gave `main`'s report at nearness 0.55 and 0.65, the two rows
it was asked on; `check-intrusion` at 0.65 moved a shortlist count or two and nothing else.
`tests/test_search.py`, `test_retrieve.py`, `test_document_retrieval.py` and `test_embed.py` passed on
`main`; `test_retrieve` and `test_document_retrieval` passed at 0.55 and 0.65, `test_search` at 0.65. An
empty cell is a set that was not asked.

**Why stemming loses, and it is the same thing both ways.** In these cards a word's ending carries the
difference between reading and changing. A question says what a thing **is** - *loaded*, *used*,
*connected*, *the schedules*, *the accessories* - and a change card names what it **does** - *load*,
*use*, *connect*, *a schedule*, *an accessory*. Porter folds the first onto the second: *"which families
are loaded in the project"* went from `REPORT_FAMILY_TABLES_IN_PROJECT` to `LOAD_FAMILY`, and *"Isolate
only the VCDs, not all the duct accessories"* lost `ISOLATE_ELEMENTS` to `PLACE_ACCESSORY_ON_RUN`. The
lighter fold, plurals only, met the same wall from the other side: *"how many rows does this schedule
have"*, *"which schedules are not on a sheet"*, *"which materials are used on this wall"* each reached a
write. Today's prefix rule is one-way - *duct* finds *ducts*, *ducts* does not find *duct* - and that
asymmetry is doing work. What porter does to Revit's own words is harmless, for the record: `OST_DuctCurves`
is two tokens already (`ost`, `ductcurves`; the underscore separates in `unicode61`) and stems to
`ductcurv` on both sides, `250x250` is untouched, and identity phrases never meet the tokenizer. The
2026-10-09 trial of porter for short words found the same direction at 480 fragments.

**Why field weights cannot help, now measured three ways.** bm25 here scores the whole row: splitting the
utterances into a column of their own, unweighted, gave exactly `main`'s answers. Weighting the identity
and its utterances up lifted `check-routing`'s words-route first place from 3535 to 3744 of 4412 - and
those are the cards' own declared sentences, so that figure measures the declarations back - while his 79
lost three first places. It rewards a sentence for looking like a declaration, which is overfitting by
construction; 2026-10-09's 34 weightings said the same.

**A domain hint was not built, and not for want of trying.** The one signal that classifies nothing is the
modeller's own word matching a card's domain - *views*, *sheets*, *rooms* - and bm25 already reads it
(`domain` is an indexed column). Weighting that column 2 moved nothing; 4 handed one more plain question a
change. Any stronger hint maps a request's words to a domain, which is classifying intent (D-01), and it
would push *"isolate the VCDs"* - an MEP word for a views tool - the wrong way.

**The nearness weight is a balance, not a slack.** Raised, it helps his long sentences; lowered, it helps
the short ones the routing tables claim - monotonically on `check-routing` (73 at 0.55, 75 at 0.6, 76 at
0.62 and 0.65, 78 at 0.7, at `2ee4d03f`). 0.65 gives him two first places (#33, #61) and loses the claim
*"the drawing prints heavy"*; 0.68 already hands the plain *"how many rows does this schedule have"* a
change. 0.55 changes nothing of his or the plain set, reaches two more claims (*"how many faces does this
have"*, *"tap these terminals in"*) and stops *"check if volume calculation is enabled"* reaching
`APPLY_VIEW_FILTER`; 0.5 hands a plain question a change. **The same constant weights the document
route**, so either move would need a document measurement first. Which way to lean is the owner's call,
not a measurement's.

**The question that started the fusion look.** *"select all walls of type Curtain Wall"*: the words route
puts `SELECT_BY_PARAMETER_VALUE` first and the nearness route leaves it outside its 20, while every
curtain card is found by both. Under reciprocal rank fusion it scores 1/61 against 1/64 + 0.6/62 for
`REPORT_CURTAIN_WALL_TYPE` (words 4th, nearness 2nd) and 1/62 + 0.6/71 for `EDIT_CURTAIN_GRID_SEGMENTS`
(2nd, 11th), and it would come first only with a nearness weight under 0.03 - the route all but switched
off. Filling the missing rank with 21 handed three more plain questions a
change; asking nearness 40 deep gained nothing.

### Re-measured the same day on `main` `d79ac5a9`, after the 30-card wording above

Same method, `lexical`, 754 fragments. The wording raised `main` itself a long way, and one lever now
reads differently:

| Lever | his 79: first / top 3 / not found | handed a change / a different change | plain reaching a write | claims not reached | `test_routing_phrases` failing |
|---|---|---|---|---|---|
| `main` | 34 / 43 / 18 | 7 / 14 | 9 | 72 | 12 |
| porter | **29** / 42 / 18 | **9** / 18 | **14** | | |
| plurals folded | **30** / 43 / 18 | **11** / 15 | **14** | | |
| identity + utterances weighted 1.5 / **2** / 3 | 33 / 35 / 35, top 3 43, not found 14 / 14 / 16 | 5 / **4** / 4, and 14 / 14 / 15 | 8 / **8** / **10** | 73 at 2 | 12 at 2 |
| identity alone ×2, its utterances split out | 33 / 42 / 17 | 7 / 14 | **10** | | |
| domain column ×2 | 34 / 42 / 18 | 7 / 14 | 9 | | |
| nearness 0.5 / 0.55 / 0.65 / 0.7 | 34 / 42-43 / 17-18 | 7 / 14 | 9 | | |
| a route's missing rank filled as pool + 1 | **36 / 47** / 17 | **8** / 12 | **11** | | |

**Identity weighted 2 is the one candidate, and it is not kept.** On his 79 and the plain set it is
better on every column. But the same weight cost him three first places at `02780d9a`, an hour earlier,
so what it rewards is the sentences the wording just declared - and those were written for these two
sets (row 5b-2049). On the sets nobody wrote for, it churns: `check-routing` reached 5 claims it had
missed and lost 6 it had reached, so net one worse. `check-risk-crossings --revit 2024` gave the same eight answers, with a read now
second on two of them. 1.5 drops a first place and 3 hands a plain question a change, so the gain sits
at one value only. **Whether to take it is the owner's call**, with that trade stated; a fresh set of
questions, written before anyone reads these cards, is what would settle it. The nearness weight no
longer moves anything on his 79 or the plain set, and the missing-rank fill now gains top-three places
but hands two more plain questions a change.

### What this does not establish

- **`lexical` only.** The owner's PC runs `model`, which gets an equal vote and was not asked here; model2vec
  is being taken out in parallel, which would make `lexical` everyone's.
- **One library size, one day,** and his 79 are 64 scored rows: a step of one or two is inside what a single
  card edit moves. Nothing met Revit.

---

## 2026-11-26 — card identities and purposes in modeller words, on `lexical` (row 5b-2063)

[Row 5b-2063](../docs/fragment-issues/row-5b-2063.md). After row 5b-2049 reworded utterances, the other
words `heron_search.index()` reads - `semantic-identity` and `purpose` - were audited for cards that said
their job in engineering notes or code words. **Identity and purpose only, no utterance, capability,
domain, contract or `impl/`**; each replaced purpose is kept word for word as a comment under the new one.
Batches were measured one at a time and kept only with a gain and nothing worse. Measured in a cloud
container (no Revit) on **`lexical` alone**, CI's backend, every run on a store of its own; main
`affad09c` against the branch, 754 cards.

| | `lexical`, main -> branch |
|---|---|
| his 79 - first | 34 -> 38 |
| his 79 - top three | 43 -> 45 |
| his 79 - not found | 17 -> 15 |
| asked for no change, handed one | 7 -> 5 |
| a change asked for, a different change given | 14 -> 13 |
| skill rows with a step in the top three | 3 -> 4 of 7 |
| plain questions answered by a change | 9 -> 9 |
| 604 frozen sentences - answers moved the right way / the wrong way | 8 / 0 |
| the same - questions reaching a write | 55 -> 53 of 130 |
| the held-out groups - wanted first / questions reaching a write | 16 -> 16 of 30 / 5 -> 4 of 8 |
| `check-routing` claimed and not reached / two cards want one sentence | 72 -> 72 / 907 -> 900 |
| `check-routing` own sentences first by words / by nearness | 3604 -> 3611 / 2459 -> 2433 of 4511 |
| `check-risk-crossings` question to a write / nothing safe close | 5 -> 5 / 3 -> 3 |

**Measured again on main `83c36ecb`** (D-203 merged: lexical is the only search) against the branch with
it merged: his 79 the same (first 34 -> 38, top three 43 -> 45, not found 17 -> 15, handed a change 7 -> 5,
a different change 14 -> 13); skill rows 4 -> 4 of 7, main having gained one; the 604 frozen sentences 8
better, 0 worse, questions reaching a write 58 -> 56 of 130, held-out 16 -> 16 of 30 and 5 -> 4 of 8;
`check-routing` claimed and not reached 73 -> 73, two cards want one sentence 908 -> 900, by words
3616 -> 3624, by nearness 2458 -> 2434 of 4524; `check-risk-crossings` 6 -> 6 and 2 -> 2.

The 604 were [`tests/data/routing-sentences-2026-11-26-card-audit.yaml`](../tests/data/routing-sentences-2026-11-26-card-audit.yaml),
frozen before the first edit, and every other `tests/data/routing-sentences-*.yaml`;
`tools/score-routing.py --sentences ... --tree <main> --compare`. The fall by nearness in `check-routing`
is on sentences each card declares, which the identity route answers before any ranking.

**What moved, and what was taken back.** His *Check the Description of the duct accessories* had reached
`SET_MEP_JUSTIFICATION` first; *How many sheets are there for the duct layout?* reached a write; *Hide
all the air terminals.* was fifth. A short purpose raises a card's score on every common word it holds
(*these*, *elements*, *each* are prefix terms), so three were taken back: `OVERRIDE_GRAPHICS_IN_VIEW`'s took
a red-and-grey row from `HIGHLIGHT_VS_REST`, `WRITE_ELEMENT_PARAMETERS`' took offset, elevation and copy
sentences, `CONNECT_AIR_TERMINALS`' moved two of his rows the wrong way. Six identities - among them
`FILTER_ELEMENTS_BY_CATEGORY`, whose wording pushed *colour the louvres red and the rest grey* out of the
shortlist - moved nothing or the wrong way and were taken back. After merging main,
`READ_ELEMENT_PARAMETERS` naming the Level drew *what is the elevation of Level 2* to `CREATE_LEVELS`;
and on the trained model (run only as a guard) `DESCRIBE_ELEMENTS` saying *renamed* drew *rename the
selected elements* - both reworded, and `tests/test_routing_phrases.py` on the model then fails only
the three curtain-wall checks main fails (row 5b-329). On `lexical` that suite does not run (exit 3).

**Row 5b-2053's five guards left open on the one search,** asked on `lexical` afterwards:
`LIST_VIEWS_ON_SHEET`'s identity, shorter, takes *is the legend going off the sheet* from
`PLACE_VIEW_ON_SHEET` once main's D-203 tree is merged, and the guard came off `OPEN_ON_THE_ONE_SEARCH`.
`PLACE_HOSTED_FAMILY`'s, naming each host, took *place doors and windows hosted in walls at points* from
`SELECT_BY_HOST` until row 5b-2053's `select-by-host` lines merged, and lost it again. The other three found
no honest wording (the row says why). His 79, the plain
questions and the 604 frozen sentences read exactly as in the table above with both in.

### What this does not establish

That any answer is right in Revit; anything on the trained model beyond that one suite; and that the
gains survive the other searches being changed the same day - short forms, the question near-tie, the
index's stemming and weights - each of which moves the same ties.

---

## 2026-12-03 — Q-99: the "nothing here covers that" cut-off, measured once on the one search - it does not separate, and it is dropped

The owner's answer to [Q-99](../docs/open-questions/tier-3.md) (issue
[#1474](https://github.com/Ajmalpshaik/Heron-AI/issues/1474)): measure the cut-off once on the built-in search,
and drop it if it does not separate. **The questions were written down first** -
[`tests/data/off-topic-questions-2026-12-03.yaml`](../tests/data/off-topic-questions-2026-12-03.yaml), committed
before the run (commit *"Write Q-99's off-topic questions down before the run"*) with what "separates" means fixed
in its header: one value with every off-topic question on one side and every one of his 79 on the other, his gap
rows included. 24 questions with no BIM content - A15's two that were ever written down and 22 new ones, some
carrying a Revit word in its everyday sense (*"how do I paint the wall in my bedroom"*, *"what level is my
character at in the game"*).

**How:** a private store built from this checkout (`HERON_KNOWLEDGE` a scratch folder), `lexical` - the one search
since [D-203](../docs/decisions/D-203.md) - **760 cards, 623 offerable**, no Revit filter. Every question was put
through `heron_retrieve.retrieve()` and `heron_retrieve.Contest`, the measurement `find()` reports, so his one
question answered by its exact words (route `identity`) was measured on the ranking too. Cloud container, no Revit.

| column (`Contest`) | his 79 | the 24 with no BIM content | separates? |
|---|---|---|---|
| winner's lead, ranks (`top_gap`) | 0.2 – 37.6, median 2.9 | 0.3 – 26.6, median 5.5 | **no** - all 24 inside his range |
| cards the words route matched (`breadth`) | 379 – 623 of 623, median 621 | 174 – 623, median 618 | **no** - all 24 inside his range |
| best words score (`best_words`, bm25, lower is better) | −32.6 – −0.0, median −11.9 | −13.9 – −0.0, median −7.9 | **no** - all 24 inside his range |
| best nearness (`best_near`) | 0.28 – 0.79, median 0.52 (77 had one) | 0.12 – 0.51, median 0.36 (19 had one) | **no** - 33 of his 77 sit at or below the highest off-topic question |

**Every column overlaps, as A15 recorded at 360 fragments and on its four questions.** *"which room in the house is
best for a home office"* is 26.6 ranks clear of its runner-up - wider than every one of his but one. *"what time
does the sun set in Doha today"* scores −13.9 on words, better than 53 of his 79. *"what is the difference between a
virus and a bacterium"* is nearer the library (0.507) than 33 of his questions, and *"how do I paint the wall in my
bedroom"* (0.503) nearer than three of his six gap rows (0.29, 0.42 and 0.46 of 0.29 – 0.64). A cut-off on any
column refuses real BIM questions to reach an unreal one ([R-55](../docs/work-notes/plans/rag/01-requirements.md)).

**So the cut-off is dropped, on his word** ([D-222](../docs/decisions/D-222.md)): R-56, R-57, R-58 and the third of
R-59's *nothings* are closed as not built. Heron keeps what it does today - it ranks, says which search ran and how
contested the shortlist was, and never refuses a question for having no match; the chat decides what was meant
([D-01](../docs/DECISIONS.md)).

**Not measured:** the owner's PC (it ranks on the same search, and should answer the same); any other measurement
the question offered - how much of a question the winning card's own words cover - which his answer did not take.
**Nothing was reworded, re-ranked or declared** to move a number.

---

## How to add a line

Run the measurement, do not estimate it:

```bash
python brain/heron_scope.py --rebuild                          # FIRST - the store is derived
python brain/heron_retrieve.py "show me every duct in the model" --revit 2024
python brain/heron_embed.py                                    # says which backend answered
python brain/heron_fragment.py | tail -3                       # the library size
```

The rebuild is first because the store is **derived** and a fresh machine has none. That line was
missing until 2026-08-30, and following the recipe without it is what surfaced the two tool defects
recorded above.

Record the **date, the fragment count, and which backend answered**. A line missing any of the three is
the drift this file exists to prevent.
