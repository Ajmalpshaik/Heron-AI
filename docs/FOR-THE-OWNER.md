# For the owner

> | | |
> |---|---|
> | **Type** | Permanent page. **Structure only — it carries no list.** |
> | **For** | Ajmal PS, and anyone doing the updating |
> | **Authority** | None. Every register named below wins over this page |
> | **Status** | Live. Opened 2026-09-12 |
> | **Never** | **Do not type a list of items into this file.** See [§6](#6-why-this-page-holds-no-list) |

**Everything waiting on you, in one place, without this page holding a list that can go stale.**

---

## 1. Run this first

```bash
python tools/owner-queue.py
```

It reads [OPEN-QUESTIONS](OPEN-QUESTIONS.md), [NEEDS-CHECKING](NEEDS-CHECKING.md) and
[PROPOSALS](PROPOSALS.md) **as they are right now** and groups everything waiting on you by *what you
need in front of you*. It decides nothing, changes nothing, and always exits 0 — a list of work
waiting on a person is not a build failure.

**Each line is a summary. The register it names is the authority** — open the row before acting on it.

**Two things it leaves out, and says so at its foot:** open defects in
[FRAGMENT-ISSUES](FRAGMENT-ISSUES.md), which no bucket holds, and the plans in `docs/work-notes/plans/`,
which are schedules. The same foot prints how many fragments are still `DRAFT` against how many are
proved, counted from disk as it runs.

**Two more things, and this page only points at them** (re-pointed 2026-11-24, when HANDOVER.md was cut
to one page):

- **What to run on your PC with Revit open, in order** - the tool's *REVIT OPEN* bucket lists every row,
  and that list is the order. The older numbered list, with the model and release for each, is kept in
  [the long handover's top section](handover-archive/2026-11-24-the-long-handover-kept-whole-when-handover-was-cut-to-one-page.md#where-this-stands-right-now--read-this-then-9a-or-9).
- **What waits for your word and is on no line of the tool** - a decision still *Proposed* above all, which
  the tool does not read ([row 5b-1582](fragment-issues/row-5b-1582.md)), and PROVEN tools whose known
  defects are held for your yes - was the newest table of
  [the long handover's section 8](handover-archive/2026-11-24-the-long-handover-kept-whole-when-handover-was-cut-to-one-page.md#8-what-is-waiting-on-the-owner).

---

## 2. The buckets, and what each one means

> **This heading said *"The five buckets"* until 2026-09-16 and the table under it had SIX rows,
> matching the six `tools/owner-queue.py` defines.** A typed number, on the page whose
> [§6](#6-why-this-page-holds-no-list) is titled *why this page holds no list*. It is not a list
> of items, which is what that section forbids - it is a count of the buckets those items fall
> into, and it went stale the same way. **The number is gone; the rows are the answer.** Derive
> them from the tool rather than from here:
>
> ```bash
> grep -oE '^    \("[A-Z][^"]+"' tools/owner-queue.py
> ```

The tool sorts by **what you must have in front of you**, because that is what decides whether a thing
can be done this morning or not at all. **A bucket with nothing in it is not printed**, so a run can show
fewer headings than the table below — on 2026-10-18 *ONE DOCUMENT* printed nothing.

**What is waiting on you, and where it comes from** — read from `BUCKETS`, `classify()` and the three
readers in [`tools/owner-queue.py`](../tools/owner-queue.py). No counts here: the tool prints them.

```mermaid
flowchart LR
    OQ["<b>OPEN-QUESTIONS</b><br/>questions with no answer"]
    PR["<b>PROPOSALS</b><br/>proposals not marked done"]
    NC["<b>NEEDS-CHECKING</b><br/>rows not struck through"]
    TOOL["<b>python tools/owner-queue.py</b><br/>sorts each row by what it needs<br/>always exits 0"]
    B1(["<b>A DECISION</b><br/>nothing but you"])
    B2(["<b>ONE DOCUMENT</b><br/>a numbered spec"])
    B3(["<b>REVIT OPEN</b><br/>Revit, usually a model"])
    B4(["<b>THE PC</b><br/>Windows, no Revit"])
    B5(["<b>A NETWORK</b><br/>reaches huggingface.co"])
    B6(["<b>UNCLASSIFIED</b><br/>read the row"])

    OQ ==> TOOL
    PR ==> TOOL
    NC ==> TOOL
    W{"a NEEDS-CHECKING row —<br/>what do its words name?"}

    TOOL -->|every question and proposal| B1
    TOOL --> W
    W -->|Revit| B3
    W -->|on the PC · Windows| B4
    W -->|huggingface| B5
    W -->|a numbered document| B2
    W -->|none of these| B6

    classDef user fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef host fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef brain fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef addin fill:#FD641A,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:1.5px,color:#F7F5F2
    classDef plat fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10,stroke-dasharray:4 3
    class OQ,PR,NC user
    class TOOL,W brain
    class B1,B2 host
    class B3 revit
    class B4 addin
    class B5 plat
    class B6 user
```

<details>
<summary>Same thing as plain text</summary>

```text
OPEN-QUESTIONS  (questions with no answer)   --+
PROPOSALS       (proposals not marked done)  --+--> python tools/owner-queue.py  (always exits 0)
NEEDS-CHECKING  (rows not struck through)    --+
                                                     |
    every open question and proposal  ------------>  A DECISION     nothing but you
    a NEEDS-CHECKING row, by its own words           REVIT OPEN     mentions Revit (and not "no Revit")
    and its group's heading, tested in this order:   THE PC         "on the PC", "owner's PC", Windows, setup.ps1
                                                     A NETWORK      huggingface, sentence-transformers, "reach a model"
                                                     ONE DOCUMENT   "document" with "numbered" or "clause"
                                                     UNCLASSIFIED   none of those - read the row
```

</details>

| Bucket | What it needs | What to do with it |
|---|---|---|
| **A DECISION** | Nothing but you | Every open question and every proposal not marked done — the questions [D-139](DECISIONS.md) put to you from the specification land here like any other. Answer it in the register it came from. An answer in chat is lost; an answer in the file is a decision |
| **ONE DOCUMENT** | A numbered specification | **This unblocks more than anything else.** See [§4](#4-the-one-thing-that-unblocks-the-most) |
| **REVIT OPEN** | Revit, and usually a model | Say *"Revit is open"* and **which model** — that decides what can be proved |
| **THE PC** | Windows. No Revit | Runnable any time you are at the machine |
| **A NETWORK** | A machine that can reach `huggingface.co` | Your PC can. This container cannot, and never could |
| **UNCLASSIFIED** | The tool could not tell | **Read the row.** A queue that silently drops an item is worse than no queue |

---

## 3. What you can safely use TODAY

**This is the part that is not a task.** Heron is usable now, on one condition.

| | Safe on a live project? |
|---|---|
| Fragments that are **`PROVEN`** and **`READ`** | **Yes.** A `READ` fragment cannot modify a model — that is enforced, not promised. **Safe means it cannot change the model, not that every answer is right:** a read repaired since its proof is `DRAFT` until it is proved again, and its reply says so. Known wrong answers are listed by `python tools/open-defects.py` |
| Fragments that are **`PROVEN`** and **`MODIFY`** | **A copy only**, until the owner says otherwise. The rollback check built 2026-10-17 passed every rollback row run in Revit 2024 and 2027 on 2026-10-18, on scratch copies — EO1, EO2, EO4, EO5 (its second half; the first could not be arranged apart) and, on 2027, EO7; a refused move (EO6) was not arranged, and nothing ran on 2020 ([Group EO](needs-checking/group-eo.md)) — but a rollback that reported success and kept a rename anyway ([A16b](needs-checking/group-a.md)) has never been run again and is still open |
| `delete-elements` | **No. Do not run it** until the owner says otherwise. It wiped a model twice on 2026-09-09 and the second hung Revit hard enough to need a forced close ([section 1c](fragment-issues/section-1c.md)). It has since been proved on a test model with the elements counted before and after ([row 55](fragment-issues/section-5-rows-051-075.md)), and its `heron-status` now reads `PROVEN` — whether that lifts this rule is the owner's call, because a delete can take far more than it was handed. Since 2026-10-18 Revit shows what would go and asks first — *Delete N elements?* — unless *Ask to Delete* is off ([D-142](decisions/D-142.md), [D-197](decisions/D-197.md)) |
| Fragments that are **`DRAFT`** | They run as the row for their risk says: a status gates nothing ([D-249](decisions/D-249.md)). A dry run shows what a change would do, and the reply says `DRAFT` — check the result |

Derive the counts rather than reading them here:

```bash
for f in brain/fragments/*/fragment.yaml; do
  printf '%s %s\n' "$(grep -m1 '^heron-status:' "$f" | awk '{print $2}')" \
                   "$(grep -m1 '^risk:' "$f" | awk '{print $2}')"
done | sort | uniq -c | sort -rn
```

**If a write ever looks wrong: close the model WITHOUT saving.** Three rollback failures are on record
— the worst took a model from 9,628 elements to 3,966 — and in every one the file on disk was fine. The
damage stays in the live session. That is the difference between a bug and a data-loss bug.

**How a change from a chat is kept — your switches in Heron's Settings window** (the *Settings* button on
the Heron tab; they were on the ribbon itself until 2026-11-07, [D-150](decisions/D-150.md)). Nothing changes the model
unless **Changes** is on ([D-19](DECISIONS.md)); **Admin** and **Publish** guard their own kinds of job
([D-106](DECISIONS.md)). **Ask to Keep** decides whether Revit shows you the change first
([D-126](DECISIONS.md), [D-138](DECISIONS.md)): **off by default**, and then a change is kept at once as
one named entry in Revit's undo list; **on**, Revit selects what changed and asks *Keep* or *Discard*,
and nothing stays until you press Keep. The box's third link keeps the change and the rest of that chat's
job on that model without asking, until ten quiet minutes pass. Even under that grant, a publish, a
delete and a `try-once` run are asked. **Built for 2020 to 2027; the Ask to Keep switch itself has
not been run in Revit yet** ([Group HG](needs-checking/group-hg.md)) — the Keep or Discard box it turns on was, in Revit 2024 and 2027 on
2026-10-18 ([Group ET](needs-checking/group-et.md)). **Since 2026-11-12 the chat can tell you which way
the switch is set before it changes anything:** ask *"is Heron connected?"* and one line under each Revit
says Ask to Keep is on or off, read from that Revit itself. Built for 2020 to 2027 and **not yet run in
Revit**; it needs the add-in rebuilt and deployed ([Group NP](needs-checking/group-np.md)).

---

## 4. The one thing that unblocks the most

**One real numbered specification document.** A company standard if one is numbered, otherwise one QCS
section. **Numbered is the only hard condition**, because clause numbers are what make a citation
testable.

Every test document so far was written to be easy. This single item settles whether the chunker, the
citation path and the refusal behaviour survive a genuine specification — and it replaces an invented
clause number the plan has carried since the start.

**A register row asks for it since 2026-11-19:** `OO1` in [Group OO](needs-checking/group-oo.md) of
NEEDS-CHECKING, so `owner-queue.py` shows it under *ONE DOCUMENT* ([FRAGMENT-ISSUES row
5b-1180](fragment-issues/section-5b-rows-1176-1200.md)). Until then it lived only in the plan
`work-notes/plans/next-steps-2026-09-12.md` (A3, blocking its S-4 and W-7) — a work note, which §5 says
is never the only home of an owner's item. That note was retired on 2026-11-20 (WN-22), and the GitHub
issue that tracks the ask, [#1009](https://github.com/Ajmalpshaik/Heron-AI/issues/1009) (WN-38), now
points at OO1.

---

## 5. Where everything lives

**Two kinds of file, and the difference decides whether it can be deleted.**

| | Kind | Holds | Deleted? |
|---|---|---|---|
| [DECISIONS.md](DECISIONS.md) | Register | What was decided, and why | **Never.** Append-only |
| [OPEN-QUESTIONS.md](OPEN-QUESTIONS.md) | Register | What nobody has answered | **Never** |
| [NEEDS-CHECKING.md](NEEDS-CHECKING.md) | Register | Claims nothing has proved | **Never** |
| [FRAGMENT-ISSUES.md](FRAGMENT-ISSUES.md) | Register | Fragments that misbehave, and the queue | **Never** |
| [PROPOSALS.md](PROPOSALS.md) | Register | Reviewed gaps, risks and ideas | **Never** |
| [HANDOVER.md](HANDOVER.md) | Work note | Where the last session stopped | Stays — it is the cold start |
| [handover-archive/](handover-archive/README.md) | Archive | Finished sittings, one file each | Kept, never read to work |
| [work-notes/](work-notes/README.md) | Work notes | Plans somebody is executing | **Yes — that is the test** |

**On your PC, Heron's own files are in these places** ([D-135](DECISIONS.md), [D-136](DECISIONS.md)):
the add-in's settings (`heron.config`) and its audit trail in `%APPDATA%\Heron`; the brain's knowledge
store, each project's memory and its audit in `%USERPROFILE%\.heron`, where a Reset of the Store Claude
app cannot reach them; the Companion's notes in `%TEMP%\Heron\companion`; and what belongs to this PC
alone - bridges, logs, run records and the install a rollback goes back to - in `%LOCALAPPDATA%\Heron`
([D-17](DECISIONS.md), `HeronPaths.Derived`). This said *"three places"* until 2026-10-18 and left the
last one out.
`python brain/heron_paths.py --where` names the brain's home on the PC it runs on and the old places it
was carried from, and
[WHAT-TO-INSTALL §6](WHAT-TO-INSTALL.md#6-where-everything-lives-on-your-pc) has the rest.

**The rule that matters: a question, a decision or an unproven claim must NEVER live only in
`work-notes/`.** That folder's lifecycle ends in deletion. On 2026-09-12 a work note was found holding
two unanswered questions while `OPEN-QUESTIONS.md` said one question was open — deleting it would have
destroyed both.

---

## 6. Why this page holds no list

**Every stale claim found on 2026-09-12 was a typed list.**

| The sentence | What was true |
|---|---|
| `OPEN-QUESTIONS.md` — *"1 open"* | three were open |
| `NEEDS-CHECKING.md` — *"two rows have been added: `A10` and `A11`"* | six had been |
| `HANDOVER.md` §1–§3 — *"the repository is private… 7 fragments, all DRAFT… 17 suites"* | public, 360 fragments, 197 proven, 57 suites |

None of them was ever wrong when written. Each was written once and never re-derived, and each was read
and believed by later sessions — **one of which added a row and left the sentence saying "two" in the
same change.**

So this page carries the **structure** and `tools/owner-queue.py` carries the **content**. If you find
yourself about to type a list of items here, that is the failure above, beginning again.

> **The repository's own rule, and it is older than this page:** *name the command that derives it,
> never the number.*

---

## 7. The line that governs everything

**Green is not proven.** [D-30](DECISIONS.md) — the machine gathers evidence, **a person signs it**.

Every measurement not taken at your PC was taken on a Linux container with no Revit, and **no compiler
and no test in this repository can tell you whether a duct moves 200 millimetres or 200 feet.**

That is not pessimism about the tooling. It is the reason [§3](#3-what-you-can-safely-use-today) has
more than one row.
