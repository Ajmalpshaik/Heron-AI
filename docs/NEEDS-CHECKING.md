# Needs checking — the register

> | | |
> |---|---|
> | **Type** | **Permanent register.** Append-only, and **never deleted** — this is where work notes empty into |
> | **For** | Anyone about to believe a green gate — **this is the list of what nothing has proved** |
> | **Authority** | A row here **outranks any claim that something works**. Green is not proven — [D-30](DECISIONS.md) |
> | **Waiting on you?** | `python tools/owner-queue.py` — **never a list typed on this page** |
> | **Adding to it** | A row names the **command**, the **machine it needs**, and what **pass looks like** — including what a FAIL would prove, which is worth the same. **Its ID is bold, and used once in the register** — this page and every group's file — look for the letters in every form, bold, backticks and plain, before a new group takes them: `python tools/needs-checking-register.py | grep` searches all of it. **A results table names the row's ID in plain text, and a row that passed is struck at both ends** — the three readers of the register count by the bold ID, so anything else is a check the owner's queue cannot see, sees twice, or shows him again after it passed. FRAGMENT-ISSUES row 5b-156. **Since 2026-11-20 a new check or group is a GitHub issue in the same change** ([D-187](DECISIONS.md)): the group's file carries *Tracked as GitHub issue #N since <date>* under its heading, and a check added to a group another issue tracks gets a plain line naming its own - never a second bold copy of its id. The [`heron-issue-recorder`](../.claude/agents/heron-issue-recorder.md) agent does it, with `python tools/open-issue.py <group or check> --create` |
> | **Its numbers** | **Do not read the stated totals as today's.** Derive the Group A ids: `grep -oE '\*\*A[0-9]+[a-z]?\*\*|~~\*\*A[0-9]+[a-z]?\*\*~~' docs/needs-checking/group-a.md | grep -oE 'A[0-9]+[a-z]?' | sort -uV` - until 2026-10-18 it read `A[0-9]+`, which cannot see `A16b`: the `R1b` lesson below, again |
> | **Where each group lives** | Since 2026-09-23 **each group is its own file**, `needs-checking/group-x.md` — [Group A's](needs-checking/group-a.md), for one — and this page keeps the rules and, where each group was, its heading and a line naming its file. **A new row goes in its group's file.** A new group is written here in full, as always, and `python tools/split-needs-checking.py --write` moves it into its own file - write its links relative to `docs/`, and after the split put back any other group file it rewrote, which it can ([row 5b-363](fragment-issues/section-5b-rows-351-375.md)). Every tool reads this page and its groups as ONE text, exactly as it read the single file: `python tools/needs-checking-register.py` prints it |
> | **Done checks** | A row whose ID is struck through at both ends keeps its line in the register — the struck ID, a title, the opening of its result — and its full text moves to [`needs-checking-archive/`](needs-checking-archive/README.md). **Nothing is deleted, and a struck row that says something is still owed stays in full.** `python tools/archive-needs-checking.py` says what would move - it ended in a traceback from 2026-11-12 until [FRAGMENT-ISSUES row 5b-1583](fragment-issues/row-5b-1583.md) was fixed on 2026-11-16 |

> **Read [FOR-THE-OWNER.md](FOR-THE-OWNER.md) first if you are the owner.** It is the one page that
> says what is waiting on you, across every register, without holding a list of its own.

> **Since 2026-11-07 the four switches are in Heron's Settings window ([D-150](decisions/D-150.md)).**
> A row below that says to press **Changes**, **Admin**, **Publish** or **Ask to Keep** on the ribbon
> means: open **Heron > AI Bridge > Settings** and press that switch's state there. What each switch
> asks and does is unchanged; its padlock picture is beside it in the window, no longer on the ribbon.
> **Since 2026-11-08 the Companion's switch is there too** (D-150's amendment): a row that says to use
> the arrow under **Companion** means the **Companion** row in Settings; the Companion button has no arrow.
> **Free this model** is in the **Heron** button's menu.

> **Since 2026-12-03 the client id is `heron-pc`** ([D-224](decisions/D-224.md), Q-100): a command in any group is
> run with `HERON_CLIENT_ID=heron-pc`, the id `.mcp.json` sends. The groups' commands were changed that day; a run
> recorded before it was made with `ajmal-pc`, the id of the time, and where a result names that id it is kept.

> **Since 2026-12-20 a tool's status stops nothing** ([D-249](decisions/D-249.md): built, its record still says
> Proposed). Many groups were written before that. Where one says that `revit_change` refuses a DRAFT, that a DRAFT runs
> only by `try-once`, that the command line refuses `--apply` for a DRAFT, or that a change waits for a signature, it was
> true when it was written and is not now. A DRAFT runs as a PROVEN tool does, behind the same switches, *Ask to Keep* and
> *Ask to Delete*. `try-once` is still there, for a change by a DRAFT; it refuses a PROVEN tool. What a check asks, and
> what a proof needs, did not change. **This one note stands for all of them; the pages are not edited one by one.** To
> find them: `grep -rlE "refuses (a|that) (DRAFT|card)|try-once" docs/needs-checking`.

> **This page does not quote its own totals.** A count typed in its prose outlived the rows
> beneath it again and again, each time because a hand updated the rows it touched and left the sentence to somebody else.
> Derive them. The Group A ids, the half that keeps moving:
> `grep -oE '\*\*A[0-9]+[a-z]?\*\*|~~\*\*A[0-9]+[a-z]?\*\*~~' docs/needs-checking/group-a.md | grep -oE 'A[0-9]+[a-z]?' | sort -uV`
> and everything that is waiting, by what it needs: `python tools/owner-queue.py`.
>
> **What it recorded** - the owner's 2026-08-28 instruction that checking is a record rather than a gate (no Revit for a
> week, so Phase 2 went on and `write.enabled` stayed `false`), what changed that day (the C# compiles and the bridge
> runs without Windows), and each drift of a typed total - is in [`needs-checking/register-history.md`](needs-checking/register-history.md).
> **Almost everything in this register is still UNPROVEN, and a struck row is not automatically a passed one.**

---

## How this file works

**It is the single register.** [`HANDOVER.md`](HANDOVER.md) §6 points here rather than keeping its own
copy, because two lists of the same thing drift and this repository has been bitten by that more than
once.

**The register at a glance** - one text in many files, and the life of one row. Every tool reads this page
and its group files back as one text; a row's bold ID is what each of them counts.

```mermaid
flowchart LR
  IDX["NEEDS-CHECKING.md<br/>the rules, one heading per group"] --> RD["tools/needs-checking-register.py<br/>reads them back as one text"]
  GRP["needs-checking/group-x.md<br/>each group's rows"] --> RD
  RD --> OQ["owner-queue.py<br/>what waits on the owner"]
  RD --> CG["check-gaps.py<br/>WAITING bucket"]
  RD --> BW["balance-of-work.py"]
  RD --> CD["check-docs.py"]
  RD --> AR["archive-needs-checking.py"]
```

```mermaid
flowchart LR
  W["Row written<br/>bold ID - open"] --> R{"Run on the machine<br/>the row names"}
  R -- PASS --> S["ID struck at both ends<br/>dated, evidence named"]
  R -- "FAIL or part" --> O["Result written in the row<br/>ID stays open"]
  O --> R
  W -- "retired or superseded" --> C["ID struck as CLOSED<br/>not passed"]
  S --> A["archive-needs-checking.py<br/>moves the full text to the archive"]
  C --> A
  A -. "says something is still owed" .-> K["kept here in full"]
```

**Unproven FRAGMENTS are the one thing that does not get rows here** — for that same reason, not as an
exception to it. Every fragment carries its own `heron-status` and its own proof, and
`python brain/heron_fragment.py` lists them with what each still owes. Copying that list into this file
would create exactly the second list this paragraph warns about, and it would go stale first: fragments
are added and promoted far more often than register rows change. **A fragment below `PROVEN` has never
met a model** — that is what the status means, it is machine-checked, and it needs no row here to be
true.

**Every item has an ID** — `A1`, `D3` — so it can be named in a message without describing it again.
Say *"A1 passed"* or *"D3 failed, here is what it said"* and that is enough.

**They are in dependency order.** Nothing in D can be attempted before A passes. Work down, not around.

**Each item states what PASS actually looks like**, because "it seemed to work" is how an untested claim
becomes a proven one without anything being proven.

**A merge conflict at the end of the group list is two new groups, not a choice.** Keep both, in
letter order; `check-docs` fails on a group file the index no longer names. The recipe is
[`heron-ship` §6a](../.claude/skills/heron-ship/SKILL.md).

**Delete an item only when it has passed** — not when it has been read, and not when the code looks
right. Add an item every time something is built away from Revit.

> **2026-10-18: read *delete* as *strike*.** This line is older than the register's own rules at the top
> of this page: an item that passed is struck at both ends and keeps its line, its full text moves to
> [`needs-checking-archive/`](needs-checking-archive/README.md), and **nothing is deleted**.

> **A failure here is expected and is not bad news.** Code that no compiler has read almost never
> builds first go. Each item names one thing to look at so a failure is a five-minute fix rather than
> an afternoon of reading. Send the exact message and it gets fixed.

---

## Group A — does it build, and does the bridge work

**Its own file:** [`needs-checking/group-a.md`](needs-checking/group-a.md)

## Group K — the agent spine, which has only ever run here

**Its own file:** [`needs-checking/group-k.md`](needs-checking/group-k.md)

## Group J — the executor's inputs (needs Revit, and something selected)

**Its own file:** [`needs-checking/group-j.md`](needs-checking/group-j.md)

## Group R — read the decisions back (no Revit needed)

**Its own file:** [`needs-checking/group-r.md`](needs-checking/group-r.md)

## Group B — does Revit still load

**Its own file:** [`needs-checking/group-b.md`](needs-checking/group-b.md)

## Group C — the gate, before anything can move

**Its own file:** [`needs-checking/group-c.md`](needs-checking/group-c.md)

## Group D — the move itself

**Its own file:** [`needs-checking/group-d.md`](needs-checking/group-d.md)

## Group E — the refusals

**Its own file:** [`needs-checking/group-e.md`](needs-checking/group-e.md)

## Group F — Steps 1-5 are no longer proven on this build

**Its own file:** [`needs-checking/group-f.md`](needs-checking/group-f.md)

## Group H — the lease (needs TWO chats and one Revit)

**Its own file:** [`needs-checking/group-h.md`](needs-checking/group-h.md)

## Group L — linked models (needs Revit and a model that links something)

**Its own file:** [`needs-checking/group-l.md`](needs-checking/group-l.md)

## Group M — phases and design options (needs Revit and a real job file)

**Its own file:** [`needs-checking/group-m.md`](needs-checking/group-m.md)

## Group N — duct and pipe systems, and what is connected to nothing (needs Revit and a real MEP model)

**Its own file:** [`needs-checking/group-n.md`](needs-checking/group-n.md)

## Group P — parameters, and the two ways the answer is confidently wrong (needs Revit and a real model)

**Its own file:** [`needs-checking/group-p.md`](needs-checking/group-p.md)

## Group S — groups and assemblies, and the edit that lands in twelve places (needs Revit)

**Its own file:** [`needs-checking/group-s.md`](needs-checking/group-s.md)

## Group G — hard to force, do last

**Its own file:** [`needs-checking/group-g.md`](needs-checking/group-g.md)

## When everything above has passed

Step 6 is finished, and not before. At that point:

1. Change the default in `HeronPermissions` **only if you want writing on by default** — and
   [D-19](DECISIONS.md) says why the answer is probably still no.
2. Delete the "never run" banners in `RevitWrite.cs` and `heron_mcp_server.py`.
3. Move the proven rows into [`HANDOVER.md`](HANDOVER.md) §3, under *proven against a real Revit*.
4. **Do not delete this file.** That instruction was written on 2026-08-28, when this was a
   123-line Step 6 checklist and deleting it was the whole plan. It is now a **permanent
   register** — one of the four places a retiring work note's knowledge goes to survive
   ([`PROJECT-MAP.md` §D](PROJECT-MAP.md), [`work-notes/README.md`](work-notes/README.md)) — and
   a register that deletes itself files the destination inside the bin. **What ends is the Step 6
   content, not the file:** once step 3 has moved those rows out, this one holds whatever is
   unproven next.

---

## Group T — what `prove-agent.py track` cannot see, found 2026-09-19

**Its own file:** [`needs-checking/group-t.md`](needs-checking/group-t.md)

## Group I — the twenty-three that were tried and never passed, sorted by WHY

**Its own file:** [`needs-checking/group-i.md`](needs-checking/group-i.md)

## Group U — a review found six things in Group T's own work, and all six held

**Its own file:** [`needs-checking/group-u.md`](needs-checking/group-u.md)

## Group V — all 66 unproven fragments, sorted by WHY, read off disk 2026-09-19

**Its own file:** [`needs-checking/group-v.md`](needs-checking/group-v.md)

## Group W — three fragments stand between the skills and three more proofs

**Its own file:** [`needs-checking/group-w.md`](needs-checking/group-w.md)

## Group X — the SKILLS, and the one thing only the PC can answer — 2026-09-19

**Its own file:** [`needs-checking/group-x.md`](needs-checking/group-x.md)

## Group Y — what tracking proved, and the two walls it hit, 2026-09-20

**Its own file:** [`needs-checking/group-y.md`](needs-checking/group-y.md)

## Group Z - the renamed ribbon and the Bridge Status window, 2026-09-20

**Its own file:** [`needs-checking/group-z.md`](needs-checking/group-z.md)

## Group AA - Stage 2 of the installer plan: can two Heron tabs live in one Revit? 2026-09-21

**Its own file:** [`needs-checking/group-aa.md`](needs-checking/group-aa.md)

## Group AB - Stages 3 and 4 of the installer: the engine, and the window nobody has seen 2026-09-21

**Its own file:** [`needs-checking/group-ab.md`](needs-checking/group-ab.md)

## Group AG - the background Model Auditor, `heron-model-auditor` ([PR #298](https://github.com/Ajmalpshaik/Heron-AI/pull/298))

**Its own file:** [`needs-checking/group-ag.md`](needs-checking/group-ag.md)

## Group AH - the MCP server's read-only door, its rules and its labels (package C2, 2026-09-23)

**Its own file:** [`needs-checking/group-ah.md`](needs-checking/group-ah.md)

## Group AI - the development hooks, on the owner's PC ([PR #308](https://github.com/Ajmalpshaik/Heron-AI/pull/308))

**Its own file:** [`needs-checking/group-ai.md`](needs-checking/group-ai.md)

## Group AJ - Revit traps seen elsewhere, written into the fragments they affect (earlier-brain plan, package C4)

**Its own file:** [`needs-checking/group-aj.md`](needs-checking/group-aj.md)

## Group AK - the cloud setup script, pasted into the environment again (2026-09-23)

**Its own file:** [`needs-checking/group-ak.md`](needs-checking/group-ak.md)

## Group AL - duct routing in three calls: draw every run, fit every joint, join (2026-09-24)

**Its own file:** [`needs-checking/group-al.md`](needs-checking/group-al.md)

## Group AM - `report-connectors` in a chat: every connector in full, its system, and what a reply did not send (2026-09-23)

**Its own file:** [`needs-checking/group-am.md`](needs-checking/group-am.md)

## Group AN - family creation, from an empty template to a flexed family (2026-09-24)

**Its own file:** [`needs-checking/group-an.md`](needs-checking/group-an.md)

## Group AO - `tag-rooms`, `place-hosted-family` version 2 and `set-room-limits`: room tags on a plan's rooms, doors into the wall found at each point, and room tops tied to a level (2026-09-24)

**Its own file:** [`needs-checking/group-ao.md`](needs-checking/group-ao.md)

## Group AP - what three downloaded skill sets raised: a pitched roof, a name two parameters share, and two claims to settle (2026-09-24)

**Its own file:** [`needs-checking/group-ap.md`](needs-checking/group-ap.md)

## Group AQ - `set-air-terminal-flow`: each air terminal's design flow, written through the parameter its duct connector names (2026-09-25)

**Its own file:** [`needs-checking/group-aq.md`](needs-checking/group-aq.md)

## Group AR - a curtain wall's grid and mullions: set on the type, read back off the wall (2026-09-25)

**Its own file:** [`needs-checking/group-ar.md`](needs-checking/group-ar.md)

## Group AS - Talk: from Revit into the open chat, with the selection saved (2026-09-27)

**Its own file:** [`needs-checking/group-as.md`](needs-checking/group-as.md)

## Group AT - `set-schedule-field-totals`: "Calculate totals" switched on for a schedule's columns (2026-09-27)

**Its own file:** [`needs-checking/group-at.md`](needs-checking/group-at.md)
## Group AV - `apply-color-fill-scheme`: a plan's colour scheme and its Color Fill Legend (2026-09-27)

**Its own file:** [`needs-checking/group-av.md`](needs-checking/group-av.md)

## Group AU - `center-viewports-on-sheets`: each sheet's viewport moved to the centre of its title block (2026-09-27)

**Its own file:** [`needs-checking/group-au.md`](needs-checking/group-au.md)

## Group AW - `revit_sheets` counts schedules: a sheet carrying only a schedule is not empty (2026-09-27)

**Its own file:** [`needs-checking/group-aw.md`](needs-checking/group-aw.md)

## Group AX - `create-view-filters-by-rule` and `set-view-filter-categories`: named view filters from a parameter name and a category list, and their categories set afterwards (2026-09-27)

**Its own file:** [`needs-checking/group-ax.md`](needs-checking/group-ax.md)

## Group AY - `offset-tags-from-host`: every tag moved a set paper distance off its own element (2026-09-27)

**Its own file:** [`needs-checking/group-ay.md`](needs-checking/group-ay.md)

## Group AZ - `create-sheet-list` version 2: a view list as well as a sheet list, and only the placed views (2026-09-27)

**Its own file:** [`needs-checking/group-az.md`](needs-checking/group-az.md)

## Group BA - the Sheet Issues/Revisions dialog from chat: every column, Move, Merge, Delete, Numbering and the arc length (2026-09-28)

**Its own file:** [`needs-checking/group-ba.md`](needs-checking/group-ba.md)

## Group BB - `write-element-parameters` version 4: a Yes/No parameter ticked or unticked (2026-09-27)

**Its own file:** [`needs-checking/group-bb.md`](needs-checking/group-bb.md)

## Group BC - `apply-view-filter` and `report-view-filters` version 2: every control of a view's Filters tab, set and read back per filter (2026-09-28)

**Its own file:** [`needs-checking/group-bc.md`](needs-checking/group-bc.md)

## Group BD - `link-family-parameter`: an element already in a family linked to a family parameter, or unlinked, and read back (2026-09-28)

**Its own file:** [`needs-checking/group-bd.md`](needs-checking/group-bd.md)

## Group BE - D-59's first batch: eleven reading tools look inside linked models when asked (2026-09-28)

**Its own file:** [`needs-checking/group-be.md`](needs-checking/group-be.md)

## Group BF - the Admin and Publish switches: refused by name while off, a project parameter bound with Admin on, refused again once it is off (2026-09-28)

**Its own file:** [`needs-checking/group-bf.md`](needs-checking/group-bf.md)

## Group BG - D-59's second batch: ten more reading tools look inside linked models when asked (2026-09-28)

**Its own file:** [`needs-checking/group-bg.md`](needs-checking/group-bg.md)

## Group BH - D-59's third batch: seven more reading tools look inside linked models when asked (2026-09-28)

**Its own file:** [`needs-checking/group-bh.md`](needs-checking/group-bh.md)

## Group BI - D-59's fourth batch: six coordination checks look inside linked models when asked (2026-09-29)

**Its own file:** [`needs-checking/group-bi.md`](needs-checking/group-bi.md)

## Group BJ - D-59's fifth batch: four ray and reach checks see linked ceilings, walls and structure when asked (2026-09-29)

**Its own file:** [`needs-checking/group-bj.md`](needs-checking/group-bj.md)

## Group BK - the Heron Companion, Phase 1: a page beside Revit shows the model, the view and the selection (2026-09-29)

**Its own file:** [`needs-checking/group-bk.md`](needs-checking/group-bk.md)

## Group BL - family forms: an extrusion of any shape, a revolve, a blend, a sweep and a swept blend, solid or void (2026-10-01)

**Its own file:** [`needs-checking/group-bl.md`](needs-checking/group-bl.md)

## Group BM - what makes a family's forms parametric and makes a void cut: join and cut, face locks, a round size labelled, visibility, subcategory, and a list of the forms (2026-10-01)

**Its own file:** [`needs-checking/group-bm.md`](needs-checking/group-bm.md)

## Group BN - a family built from a picture: the `family-creation` skill widened to every form, the locks, a round size and voids that cut (2026-10-01)

**Its own file:** [`needs-checking/group-bn.md`](needs-checking/group-bn.md)

## Group BO - one form's material: linked to a family material parameter, or set to a material, one form at a time (2026-10-01)

**Its own file:** [`needs-checking/group-bo.md`](needs-checking/group-bo.md)

## Group BP - one form's Visible, angles and extrusion ends linked to parameters; Is Reference and Defines Origin on planes (2026-10-01)

**Its own file:** [`needs-checking/group-bp.md`](needs-checking/group-bp.md)

## Group BQ - plan symbols drawn as symbolic lines, and one form repeated in a row with its count a parameter (2026-10-01)

**Its own file:** [`needs-checking/group-bq.md`](needs-checking/group-bq.md)

## Group BR - a nested family placed in a family, locked to its planes, and its type's parameters linked (2026-10-01)

**Its own file:** [`needs-checking/group-br.md`](needs-checking/group-br.md)

## Group BS - the family's own settings (Work Plane-Based, Shared, Always Vertical) and the office's shared parameters in a family (2026-10-01)

**Its own file:** [`needs-checking/group-bs.md`](needs-checking/group-bs.md)

## Group BT - an HVAC answer asks a project's standards once, and keeps them for that project only (2026-10-02)

**Its own file:** [`needs-checking/group-bt.md`](needs-checking/group-bt.md)

## Group BU - a fire protection answer keeps a project's standards in its own fire record, and its figures need a person with the standards (2026-10-02)

**Its own file:** [`needs-checking/group-bu.md`](needs-checking/group-bu.md)

## Group BV - every other kind of family: the template report, hosted, line-based, pattern-based, adaptive, profile and detail families, a Family Type parameter, flip controls, filled regions, a type catalog, a connector's primary flag and links, and a light source (2026-10-02)

**Its own file:** [`needs-checking/group-bv.md`](needs-checking/group-bv.md)

## Group BW - `place-room-at-point` measures a space after Revit regenerates, so an enclosed space is no longer called not enclosed (2026-10-03)

**Its own file:** [`needs-checking/group-bw.md`](needs-checking/group-bw.md)

## Group BX - a stair between two levels, and the opening over it, through Revit's stair edit mode (2026-10-03)

**Its own file:** [`needs-checking/group-bx.md`](needs-checking/group-bx.md)

## Group BY - deleting family parameters by name, refused while anything still uses them (2026-10-04)

**Its own file:** [`needs-checking/group-by.md`](needs-checking/group-by.md)

## Group BZ - every setting of a family connector already made, Global included, and a list of a family's connectors (2026-10-04)

**Its own file:** [`needs-checking/group-bz.md`](needs-checking/group-bz.md)

## Group CA - family parameters switched between type and instance, in the order their formulas allow (2026-10-04)

**Its own file:** [`needs-checking/group-ca.md`](needs-checking/group-ca.md)

## Group CB - checking an MEP family will connect and resize, in the Family Editor, before it is loaded (2026-10-04)

**Its own file:** [`needs-checking/group-cb.md`](needs-checking/group-cb.md)

## Group CC - building loads from the model: the take-off, the loads written back, and their read-back (2026-10-04)

**Its own file:** [`needs-checking/group-cc.md`](needs-checking/group-cc.md)

## Group CD - what the five downloaded skill files left behind: nine fragments and a recipe (2026-10-04)

**Its own file:** [`needs-checking/group-cd.md`](needs-checking/group-cd.md)

## Group CE - sprinkler hydraulics from the model: the network read, the K-factors, and the solve (2026-10-04)

**Its own file:** [`needs-checking/group-ce.md`](needs-checking/group-ce.md)

## Group CF - Area and Volume Computations: the whole dialog read, and set behind the Admin switch (2026-10-06)

**Its own file:** [`needs-checking/group-cf.md`](needs-checking/group-cf.md)

## Group CG - sprinkler layout from the model: the rooms read, the heads placed, and their height (2026-10-06)

**Its own file:** [`needs-checking/group-cg.md`](needs-checking/group-cg.md)

## Group CH - PLACE_HOSTED_FAMILY version 4: a family into the roof, floor or ceiling at each point, and a window that faces out (2026-10-06)

**Its own file:** [`needs-checking/group-ch.md`](needs-checking/group-ch.md)

## Group CI - family type values: a material by its name and a URL as text (2026-10-06)

**Its own file:** [`needs-checking/group-ci.md`](needs-checking/group-ci.md)

## Group CJ - the project's site, True North and units: set behind the Admin switch, and read (2026-10-06)

**Its own file:** [`needs-checking/group-cj.md`](needs-checking/group-cj.md)

## Group CK - a project's answers kept under the model's own id, and the template's id asked about (2026-10-06)

**Its own file:** [`needs-checking/group-ck.md`](needs-checking/group-ck.md)

## Group CL - family types renamed and deleted in the Family Editor (2026-10-06)

**Its own file:** [`needs-checking/group-cl.md`](needs-checking/group-cl.md)

## Group CM - a new family or project from a template, saved where the caller says and opened in a window (2026-10-06)

**Its own file:** [`needs-checking/group-cm.md`](needs-checking/group-cm.md)

## Group CN - reload a family over the loaded one: LOAD_FAMILY version 2 (2026-10-06)

**Its own file:** [`needs-checking/group-cn.md`](needs-checking/group-cn.md)

## Group CO - family parameters renamed in place, formulas and labels read back with the new names (2026-10-06)

**Its own file:** [`needs-checking/group-co.md`](needs-checking/group-co.md)

## Group CP - nested families: a read run that left an element, formula Yes/No values, hidden bodies in a box, and how a work-plane family stands (2026-10-07)

**Its own file:** [`needs-checking/group-cp.md`](needs-checking/group-cp.md)

## Group CQ - deleting a family parameter that labels a dimension: the label taken off first, when asked (2026-10-06)

**Its own file:** [`needs-checking/group-cq.md`](needs-checking/group-cq.md)

## Group CR - a connector deleted from the family being edited (2026-10-07)

**Its own file:** [`needs-checking/group-cr.md`](needs-checking/group-cr.md)

## Group CS - a nested part made in its own window and brought back into the host family (2026-10-07)

**Its own file:** [`needs-checking/group-cs.md`](needs-checking/group-cs.md)

## Group CT - groups in the family being edited: GROUP_ELEMENTS version 2 (2026-10-07)

**Its own file:** [`needs-checking/group-ct.md`](needs-checking/group-ct.md)

## Group CU - a parametric coil spring: swept blend labels, a nested family arrayed up, its last copy locked (2026-10-07)

**Its own file:** [`needs-checking/group-cu.md`](needs-checking/group-cu.md)

## Group CV - one smooth freeform form: a loft through sections, a sweep along a 3D path (2026-10-07)

**Its own file:** [`needs-checking/group-cv.md`](needs-checking/group-cv.md)

## Group CW - a family's forms picked by id, kind or material, to select or delete (2026-10-08)

**Its own file:** [`needs-checking/group-cw.md`](needs-checking/group-cw.md)

## Group CX - every material a project or family holds, listed by name, class and id (2026-10-09)

**Its own file:** [`needs-checking/group-cx.md`](needs-checking/group-cx.md)

## Group CY - every distinct date typed on the sheets, all sheets, nothing selected (2026-10-10)

**Its own file:** [`needs-checking/group-cy.md`](needs-checking/group-cy.md)

## Group CZ - a revision for each date typed on the sheets, put on the sheets that carry it, in one call (2026-10-11)

**Its own file:** [`needs-checking/group-cz.md`](needs-checking/group-cz.md)

## Group DA - many extrusions and revolves in one call, one undo entry (2026-10-11)

**Its own file:** [`needs-checking/group-da.md`](needs-checking/group-da.md)

## Group DB - a family's OmniClass Number read, set, cleared and checked against Revit's own list (2026-10-11)

**Its own file:** [`needs-checking/group-db.md`](needs-checking/group-db.md)

## Group DC - 3D model text placed in a family, on a named plane, one undo entry (2026-10-12)

**Its own file:** [`needs-checking/group-dc.md`](needs-checking/group-dc.md)

## Group DD - an electrical connector's voltage, poles, apparent load and power factor, set or driven by a family parameter (2026-10-12)

**Its own file:** [`needs-checking/group-dd.md`](needs-checking/group-dd.md)

## Group DE - a family parameter replaced in place by the office's shared parameter (2026-10-12)

**Its own file:** [`needs-checking/group-de.md`](needs-checking/group-de.md)

## Group DF - a shared parameter definition created in the shared parameter file first, then added or replaced (2026-10-12)

**Its own file:** [`needs-checking/group-df.md`](needs-checking/group-df.md)

## Group DG - every tag on an old element made again on the element that replaced it, in every view (2026-10-12)

**Its own file:** [`needs-checking/group-dg.md`](needs-checking/group-dg.md)

## Group DH - element ids typed back into Heron, through a read that names each one (2026-10-12)

**Its own file:** [`needs-checking/group-dh.md`](needs-checking/group-dh.md)

## Group DI - an element's full parameter record by GUID, with where it stands and its tags (2026-10-12)

**Its own file:** [`needs-checking/group-di.md`](needs-checking/group-di.md)

## Group DJ - every size_lookup in a family checked against the tables it names (2026-10-12)

**Its own file:** [`needs-checking/group-dj.md`](needs-checking/group-dj.md)

## Group DK - walls, grids, lines and reference planes a fraction of a degree off an axis turned onto it (2026-10-12)

**Its own file:** [`needs-checking/group-dk.md`](needs-checking/group-dk.md)

## Group DL - text note wording, spot and keynote reads, datum elbows, line and fill patterns, line styles, dimensions by value (2026-10-12)

**Its own file:** [`needs-checking/group-dl.md`](needs-checking/group-dl.md)

## Group DM - MEP systems made and re-typed, panel circuits read, wires drawn, spaces kept in step with linked rooms (2026-10-12)

**Its own file:** [`needs-checking/group-dm.md`](needs-checking/group-dm.md)

## Group DN - views and sheets: 3D cameras, cut planes read and moved, browser organisation, templates compared, link display, room elevations refitted, viewport types and title lines, assemblies (2026-10-12)

**Its own file:** [`needs-checking/group-dn.md`](needs-checking/group-dn.md)

## Group DO - model and file setup: files linked, link paths switched, links' shared coordinates checked, material textures read, unused images found (2026-10-12)

**Its own file:** [`needs-checking/group-do.md`](needs-checking/group-do.md)

## Group DP - modelling: walls attached, faces painted, mass floors, wall sweeps, fascias, gutters and slab edges, reference plane lengths, radial grids (2026-10-12)

**Its own file:** [`needs-checking/group-dp.md`](needs-checking/group-dp.md)

## Group DQ - structural coping, beam systems and supports, analytical model, areas, railings, parts, toposolids, carbon, CAD import, library search, family preview, geometry, beam openings (2026-10-12)

**Its own file:** [`needs-checking/group-dq.md`](needs-checking/group-dq.md)

## Group DR - dimensions through faces, slab and terrain shape, toposolid tools, railing edits and types, divided surfaces, adaptive placement, copying between documents, purge (2026-10-13)

**Its own file:** [`needs-checking/group-dr.md`](needs-checking/group-dr.md)

## Group DS - widenings of DRAFT cards: grid intersections, unenclosed areas, face hosting found by a ray and on links, tray and conduit connectors, material assets, CAD coordinates, distances within a radius, filters of several rules, and ordering by position (2026-10-13)

**Its own file:** [`needs-checking/group-ds.md`](needs-checking/group-ds.md)

## Group DT - colour schemes: APPLY_COLOR_FILL_SCHEME version 2 and REPORT_COLOR_FILL_SCHEME, the read and the check (2026-10-13)

**Its own file:** [`needs-checking/group-dt.md`](needs-checking/group-dt.md)

## Group DU - a layer's material and function: `SET_COMPOUND_LAYER_WIDTH` version 2 sets a wall, floor, roof or ceiling type's layer material, function and width, finds a layer by function, reads and checks (2026-10-13)

**Its own file:** [`needs-checking/group-du.md`](needs-checking/group-du.md)

## Group DV - door tags in a plan, a sub-category switched in a view, and which side of a wall its dimensions go (2026-10-13)

**Its own file:** [`needs-checking/group-dv.md`](needs-checking/group-dv.md)

## Group DW - a different value on each element, matched by any parameter value: `SET_PARAMETER_VALUES_BY_ID` version 2 takes a room's Number, a sheet's Sheet Number or a Mark as the key (2026-10-13)

**Its own file:** [`needs-checking/group-dw.md`](needs-checking/group-dw.md)

## Group DX - copying a storey onto other levels: `COPY_ELEMENTS` version 2, Paste Aligned to Selected Levels with a turn per level (2026-10-14)

**Its own file:** [`needs-checking/group-dx.md`](needs-checking/group-dx.md)

## Group DY - a family's own subcategory given a colour, a weight and a pattern: `CREATE_LINE_STYLE` version 2, `familyCategory` (2026-10-14)

**Its own file:** [`needs-checking/group-dy.md`](needs-checking/group-dy.md)

## Group DZ - Object Styles read back: `LIST_CATEGORIES` version 2, each category's and subcategory's line colour, weights and pattern (2026-10-14)

**Its own file:** [`needs-checking/group-dz.md`](needs-checking/group-dz.md)

## Group EA - the saved View/Sheet Sets read back: `LIST_SHEET_SETS`, every set's sheets and views, and the empty ones (2026-10-14)

**Its own file:** [`needs-checking/group-ea.md`](needs-checking/group-ea.md)

## Group EB - a wall's Base Offset read beside its level: `READ_ELEMENT_LEVEL` version 2 (2026-10-14)

**Its own file:** [`needs-checking/group-eb.md`](needs-checking/group-eb.md)

## Group EC - the gap pass of 2026-10-14: what the library could not do, and the tools written for it (2026-10-14)

**Its own file:** [`needs-checking/group-ec.md`](needs-checking/group-ec.md)

## Group ED - a view's whole Visibility/Graphics read back: `REPORT_CATEGORY_OVERRIDES` and `AUDIT_VIEW_FILTERS` version 2 (2026-10-15)

**Its own file:** [`needs-checking/group-ed.md`](needs-checking/group-ed.md)

## Group EE - an existing view filter renamed and its rule changed in place: `SET_VIEW_FILTER_CATEGORIES` version 2 (2026-10-15)

**Its own file:** [`needs-checking/group-ee.md`](needs-checking/group-ee.md)

## Group EF - a family instance dimensioned by its own references and faces: `CREATE_LINEAR_DIMENSION` version 3 (2026-10-15)

**Its own file:** [`needs-checking/group-ef.md`](needs-checking/group-ef.md)

## Group EG - a tag turned as well as moved: `OFFSET_TAGS_FROM_HOST` version 2 (2026-10-15)

**Its own file:** [`needs-checking/group-eg.md`](needs-checking/group-eg.md)

## Group EH - a reference inside a loaded link: `CREATE_LINEAR_DIMENSION` version 4 (2026-10-15)

**Its own file:** [`needs-checking/group-eh.md`](needs-checking/group-eh.md)

## Group EI - the families open in the Family Editor, and a value a card may leave out: `REPORT_OPEN_DOCUMENTS` version 2 and `REPORT_FAMILY_FORMS` version 2 (2026-10-16)

**Its own file:** [`needs-checking/group-ei.md`](needs-checking/group-ei.md)

## Group EJ - Heron says it is still waiting for Revit: MCP progress notes during a long tool call (2026-10-17)

**Its own file:** [`needs-checking/group-ej.md`](needs-checking/group-ej.md)

## Group EK - up to 50 elements described fully in one read, by typed ids and inside a link: `REPORT_PARAMETER_INVENTORY` version 3 (2026-10-17)

**Its own file:** [`needs-checking/group-ek.md`](needs-checking/group-ek.md)

## Group EL - a Revit dialog met inside a job is answered, never waited on: `HeronDialogWatch` (2026-10-17)

**Its own file:** [`needs-checking/group-el.md`](needs-checking/group-el.md)

## Group EM - a DRAFT run once on the live model, behind Keep or Discard: `"apply": "ask"` and `try-once` (2026-10-17)

**Its own file:** [`needs-checking/group-em.md`](needs-checking/group-em.md)

## Group EN - a big build is saved first: step 0 of `building-shell` and `drawing-set`, the family method's closing line, and the one measurement `Q-69` asks for (2026-10-17)

**Its own file:** [`needs-checking/group-en.md`](needs-checking/group-en.md)

## Group EO - a rollback that takes the last kept job's work is said, and a rollback whose additions still stand is not called complete (2026-10-17)

**Its own file:** [`needs-checking/group-eo.md`](needs-checking/group-eo.md)

## Group EP - one install does everything: Heron's Python side after the add-in, and the Store-Claude refusal (2026-10-17)

**Its own file:** [`needs-checking/group-ep.md`](needs-checking/group-ep.md)

## Group EQ - "2020 → latest" backed by evidence: the add-in loaded on every release, and a core set proved on each (2026-10-17)

**Its own file:** [`needs-checking/group-eq.md`](needs-checking/group-eq.md)

## Group ER - a picture of a view, handed to the chat: `capture_view` and `revit_view_image` (2026-10-17)

**Its own file:** [`needs-checking/group-er.md`](needs-checking/group-er.md)

## Group ES - "show me / zoom to / isolate these" with Changes OFF: `revit_show`, the temporary isolate, and `ZOOM_TO_LINKED_ELEMENTS` (2026-10-17)

**Its own file:** [`needs-checking/group-es.md`](needs-checking/group-es.md)

## Group ET - Revit asks Keep or Discard before a change from a chat is kept: D-126 (2026-10-17)

**Its own file:** [`needs-checking/group-et.md`](needs-checking/group-et.md)

## Group EU - Heron says when its own code changed under a chat, and changes nothing until the chat is reopened (2026-10-17)

**Its own file:** [`needs-checking/group-eu.md`](needs-checking/group-eu.md)

## Group EV - what a write changed, counted from Revit's own DocumentChanged, and the run record that keeps every id (2026-10-17)

**Its own file:** [`needs-checking/group-ev.md`](needs-checking/group-ev.md)

## Group EX - the run guard: a running job cannot save, sync, export or print what its operation does not allow (2026-10-17)

**Its own file:** [`needs-checking/group-ex.md`](needs-checking/group-ex.md)

## Group EY - the family method looks at what it built: `revit_show` and `revit_view_image` in a family, and `family-creation` step 13 (2026-10-17)

**Its own file:** [`needs-checking/group-ey.md`](needs-checking/group-ey.md)

## Group EZ - a fragment that never ends: the run clock, and a stop sent over the bridge (2026-10-17)

**Its own file:** [`needs-checking/group-ez.md`](needs-checking/group-ez.md)

## Group FA - sheet sets v2: sheets added to and taken out of an existing set, the print range put back, and two sets holding the same sheets flagged: `MANAGE_SHEET_SETS` and `LIST_SHEET_SETS` version 2 (2026-10-17)

**Its own file:** [`needs-checking/group-fa.md`](needs-checking/group-fa.md)

## Group FB - the sheets of one revision, latest on the sheet or not, and a typed list of sheet numbers: `FIND_SHEETS_BY_REVISION_OR_NUMBER` (2026-10-17)

**Its own file:** [`needs-checking/group-fb.md`](needs-checking/group-fb.md)

## Group FC - put one view where another is, on every sheet it is on: `PLACE_VIEW_ON_SHEET` version 2 (2026-10-17)

**Its own file:** [`needs-checking/group-fc.md`](needs-checking/group-fc.md)

## Group FD - a text note's numbering, bullets, indent and bold set through Heron: `EDIT_TEXT_VALUES` mode format, and the read that checks it (2026-10-17)

**Its own file:** [`needs-checking/group-fd.md`](needs-checking/group-fd.md)

## Group FE - change a value and keep a face where it is: `SET_PARAMETER_VALUES_BY_ID` version 3, `keepFace` (2026-10-17)

**Its own file:** [`needs-checking/group-fe.md`](needs-checking/group-fe.md)

## Group FG - which sheets a view is on, each box on the paper, and boxes off the title block or over each other: `LIST_VIEWS_ON_SHEET` version 2 (2026-10-17)

**Its own file:** [`needs-checking/group-fg.md`](needs-checking/group-fg.md)

## Group FP - a family placed at the height asked when its insertion point is not its own level: PLACE_FAMILY_INSTANCES version 3 (2026-10-17)

**Its own file:** [`needs-checking/group-fp.md`](needs-checking/group-fp.md)

## Group FU - one Object Styles row by name: `LIST_CATEGORIES` version 3, `categories` narrows the answer, a missing name gets the nearest names (2026-10-17)

**Its own file:** [`needs-checking/group-fu.md`](needs-checking/group-fu.md)

## Group FY - every column of a schedule in one call, and a heading turned back to horizontal: `SET_SCHEDULE_APPEARANCE` version 3 (2026-10-17)

**Its own file:** [`needs-checking/group-fy.md`](needs-checking/group-fy.md)

## Group GC - one family swapped for another, whatever each one's hosting: the method `replace-in-place-family` widened (2026-10-17)

**Its own file:** [`needs-checking/group-gc.md`](needs-checking/group-gc.md)

## Group GH - what each element passes through in the links, and a parameter against its thickness: `FIND_CLASHES` version 3 (2026-10-17)

**Its own file:** [`needs-checking/group-gh.md`](needs-checking/group-gh.md)

## Group GP - copies that stay on their workset: `COPY_ELEMENTS` version 3, the workset chosen and read back (2026-10-17)

**Its own file:** [`needs-checking/group-gp.md`](needs-checking/group-gp.md)

## Group GW - Heron's own C# compiler on a .NET Revit, whatever another add-in loaded first (2026-10-17)

**Its own file:** [`needs-checking/group-gw.md`](needs-checking/group-gw.md)

## Group HE - a new text note of several paragraphs, numbered, lettered or bulleted: `CREATE_TEXT_NOTE` version 2 (2026-10-17)

**Its own file:** [`needs-checking/group-he.md`](needs-checking/group-he.md)

## Group HF - Heron's data out of a Store Claude's copy, and the Companion's note where Revit looks: D-135 on a real PC (2026-10-18)

**Its own file:** [`needs-checking/group-hf.md`](needs-checking/group-hf.md)

## Group HG - the Ask to Keep switch, and one Keep per job: D-138 (2026-10-18)

**Its own file:** [`needs-checking/group-hg.md`](needs-checking/group-hg.md)

## Group HK - one model, one chat at a time, and Free this model: D-141 (2026-10-18)

**Its own file:** [`needs-checking/group-hk.md`](needs-checking/group-hk.md)

## Group HL - anything a kept change deletes is asked in Revit first: D-142 (2026-10-18)

**Its own file:** [`needs-checking/group-hl.md`](needs-checking/group-hl.md)

## Group HM - a wall and a slab edge along an arc: CREATE_WALL and CREATE_FLOOR version 2 (2026-10-19)

**Its own file:** [`needs-checking/group-hm.md`](needs-checking/group-hm.md)

## Group HN - when the file on disk was last saved: `REPORT_OPEN_DOCUMENTS` version 3 (2026-10-19)

**Its own file:** [`needs-checking/group-hn.md`](needs-checking/group-hn.md)

## Group HO - PLACE_STRUCTURAL_FAMILY v4: a beam is refused, a placement with no geometry is a failure (2026-10-19)

**Its own file:** [`needs-checking/group-ho.md`](needs-checking/group-ho.md)

## Group HP - SET_PARAMETER_VALUES_BY_ID v5: a level's name, and Revit's question about its views (2026-10-19)

**Its own file:** [`needs-checking/group-hp.md`](needs-checking/group-hp.md)

## Group HS - CREATE_STAIRS v4: one riser more, Revit's words, side stringers, nothing left behind (2026-10-19)

**Its own file:** [`needs-checking/group-hs.md`](needs-checking/group-hs.md)

## Group HT - FLIP_ELEMENTS v2: a flipped door's From and To Room follow its swing (2026-10-19)

**Its own file:** [`needs-checking/group-ht.md`](needs-checking/group-ht.md)

## Group HX - wall finishes by room: `CREATE_FROM_ROOM_BOUNDARIES` version 2 (2026-10-19)

**Its own file:** [`needs-checking/group-hx.md`](needs-checking/group-hx.md)

## Group HY - rebar: thirteen DRAFT tools that place and read reinforcement (2026-10-19)

**Its own file:** [`needs-checking/group-hy.md`](needs-checking/group-hy.md)

## Group HZ - a material, a level or a family type by name, and a type by key: the three parameter writers (2026-10-19)

**Its own file:** [`needs-checking/group-hz.md`](needs-checking/group-hz.md)

## Group IA - materials: every tab of the Material Browser, material adding, and giving elements a material (2026-10-20)

**Its own file:** [`needs-checking/group-ia.md`](needs-checking/group-ia.md)

## Group IB - rendering: render settings, sun, display options, a framing camera, Revit's Render dialog and the read-back (2026-10-20)

**Its own file:** [`needs-checking/group-ib.md`](needs-checking/group-ib.md)

## Group IC - the visualiser: a whole look in one call, what a look would do, and the method a visualisation artist follows (2026-10-20)

**Its own file:** [`needs-checking/group-ic.md`](needs-checking/group-ic.md)

## Group IF - cinematic camera shots: `FRAME_ELEMENTS_IN_CAMERA` version 3 (2026-10-20)

**Its own file:** [`needs-checking/group-if.md`](needs-checking/group-if.md)

## Group IG - a combined schedule column: separator between parts, edited in place, moved, read open (2026-10-21)

**Its own file:** [`needs-checking/group-ig.md`](needs-checking/group-ig.md)

## Group IH - one schedule filter rule changed, the others kept: `SET_SCHEDULE_FILTERS` and `REPORT_SCHEDULE_DEFINITION` version 2 (2026-10-21)

**Its own file:** [`needs-checking/group-ih.md`](needs-checking/group-ih.md)

## Group II - which shared parameter file Revit is set to, what is in it, and its GUIDs against the family in front: `REPORT_SHARED_PARAMETER_FILE` (2026-10-21)

**Its own file:** [`needs-checking/group-ii.md`](needs-checking/group-ii.md)

## Group IJ - labels in tag, annotation and title block families: `REPORT_FAMILY_LABELS`, `SET_FAMILY_LABEL_LAYOUT`, `COPY_LABELS_FROM_FAMILY` and the `tag-family-creation` method (2026-10-21)

**Its own file:** [`needs-checking/group-ij.md`](needs-checking/group-ij.md)

## Group IK - a lighting fixture's light source, all of it Heron's: every family type, the Light Source tick, position and aim, a wattage, loss factor, dimming and filter (2026-10-21)

**Its own file:** [`needs-checking/group-ik.md`](needs-checking/group-ik.md)

## Group IL - a label's or text note's TYPE read and changed in millimetres, copied and switched: `REPORT_TEXT_TYPES` and `SET_TEXT_TYPE` (2026-10-21)

**Its own file:** [`needs-checking/group-il.md`](needs-checking/group-il.md)

## Group IM - the interior camera inside its room, the close-range picture on the elements' middle, and a sun's time on the site's clock: `FRAME_ELEMENTS_IN_CAMERA` version 4 and `REPORT_RENDER_SETTINGS` version 2 (2026-10-21)

**Its own file:** [`needs-checking/group-im.md`](needs-checking/group-im.md)

## Group IN - a still sun's time through the PC's own time zone: `SET_SUN_SETTINGS` v2, `APPLY_VISUAL_PRESET` v3, `REPORT_VISUAL_PRESET` v3 (2026-10-21)

**Its own file:** [`needs-checking/group-in.md`](needs-checking/group-in.md)

## Group IO - one form of a family pictured and read on its own: `revit_view_image` with `elements` in a family, and `REPORT_FAMILY_FORMS` version 3 (2026-10-22)

**Its own file:** [`needs-checking/group-io.md`](needs-checking/group-io.md)

## Group IP - a form pictured by the id the form tools give it: `revit_view_image` with `elements` takes a UniqueId (2026-10-22)

**Its own file:** [`needs-checking/group-ip.md`](needs-checking/group-ip.md)

## Group IQ - model text that lands where asked (`ADD_FAMILY_MODEL_TEXT` version 2), and a sprinkler layout that says why it asks (2026-10-22)

**Its own file:** [`needs-checking/group-iq.md`](needs-checking/group-iq.md)

## Group IR - a connector's tick boxes, above all Allow Slope Adjustments: `SET_FAMILY_CONNECTOR_ROLES` version 4 and `REPORT_FAMILY_CONNECTORS` version 2 (2026-10-22)

**Its own file:** [`needs-checking/group-ir.md`](needs-checking/group-ir.md)

## Group IS - a revolve's radius labelled on Revit 2020, both references checked before Revit is asked: `LABEL_FAMILY_RADIUS` version 5 (2026-10-22)

**Its own file:** [`needs-checking/group-is.md`](needs-checking/group-is.md)
## Group IT - a selection that refuses a mode it does not know, takes the whole model when no view is named, and knows a connector by its name: `SELECT_BY_PARAMETER_VALUE` v3, `SELECT_BY_CATEGORIES` v3, `SELECT_OPENINGS` v3, the binder's absent View and category aliases (2026-10-22)

**Its own file:** [`needs-checking/group-it.md`](needs-checking/group-it.md)
## Group IU - a dictionary's entries reach the chat (`providesEntries`, `READ_ELEMENT_PARAMETERS` version 5), and the end a flex would move (`LABEL_FAMILY_DIMENSION` version 2) (2026-10-22)

**Its own file:** [`needs-checking/group-iu.md`](needs-checking/group-iu.md)

## Group IV - a family's connectors hidden from a picture of its forms: `revit_view_image` with `elements` in a family (2026-10-22)

**Its own file:** [`needs-checking/group-iv.md`](needs-checking/group-iv.md)

## Group IW - a night with nobody at the keyboard: `batch-prove --unattended` waits out a held Revit and closes only Revit's memory warning (2026-10-23)

**Its own file:** [`needs-checking/group-iw.md`](needs-checking/group-iw.md)

## Group IX - the floor over the ducts hidden from a picture of them: `revit_view_image` with `elements` in a project (2026-10-23)

**Its own file:** [`needs-checking/group-ix.md`](needs-checking/group-ix.md)

## Group IY - a simplify counts only the toposolids it changed: `EDIT_TOPOSOLID` version 2 (2026-10-23)

**Its own file:** [`needs-checking/group-iy.md`](needs-checking/group-iy.md)

## Group IZ - a hexagon whose size across the flats follows a parameter: `EXTRUDE_POLYGON_BETWEEN_PLANES` version 1 (2026-10-24)

**Its own file:** [`needs-checking/group-iz.md`](needs-checking/group-iz.md)

## Group JA - a duct port on a flange ring, sized by its opening: `ADD_FAMILY_CONNECTOR` version 5 (2026-10-24)

**Its own file:** [`needs-checking/group-ja.md`](needs-checking/group-ja.md)

## Group JB - a nested part that came in upside down flips its work plane: `FLIP_ELEMENTS` version 3 (2026-10-24)

**Its own file:** [`needs-checking/group-jb.md`](needs-checking/group-jb.md)

## Group JC - Cast Shadows ticked once and copied to other views through a view template: `COPY_GRAPHIC_DISPLAY_OPTIONS` version 1 (2026-10-24)

**Its own file:** [`needs-checking/group-jc.md`](needs-checking/group-jc.md)

## Group JD - every entry reaches the chat, and one subcategory's style copied on its own: `READ_ELEMENT_PARAMETERS` version 6, the add-in's `providesEntries`, `TRANSFER_OBJECT_STYLES_BETWEEN_DOCUMENTS` version 2 (2026-10-28)

**Its own file:** [`needs-checking/group-jd.md`](needs-checking/group-jd.md)

## Group JE - three sheets moved onto another title block family in one call: `SET_SHEET_TITLE_BLOCK` version 2 (2026-10-28)

**Its own file:** [`needs-checking/group-je.md`](needs-checking/group-je.md)

## Group JF - a parameter named by its GUID when two shared parameters carry one name: `SET_PARAMETER_VALUES_BY_ID` version 6 (2026-10-28)

**Its own file:** [`needs-checking/group-jf.md`](needs-checking/group-jf.md)

## Group JG - a wall that starts above its level: `CREATE_WALL` version 3, `baseOffset` (2026-10-28)

**Its own file:** [`needs-checking/group-jg.md`](needs-checking/group-jg.md)

## Group JH - a duct or pipe fitting built by the method end to end, and the four fitting facts the research left UNSURE: `mep-fitting-family-creation` deepened (2026-10-28)

**Its own file:** [`needs-checking/group-jh.md`](needs-checking/group-jh.md)

## Group JI - curtain panels changed by where they sit on one wall - a row, a column, a floor line: `SET_CURTAIN_PANEL_TYPE` version 1 (2026-10-28)

**Its own file:** [`needs-checking/group-ji.md`](needs-checking/group-ji.md)

## Group JJ - one curtain wall's own grid lines, added by position or in equal panels: `ADD_CURTAIN_GRID_LINES` version 1 (2026-10-28)

**Its own file:** [`needs-checking/group-jj.md`](needs-checking/group-jj.md)

## Group JK - an adaptive component's points turned to the host: `SET_ADAPTIVE_POINT_ORIENTATION` version 1 (2026-10-28)

**Its own file:** [`needs-checking/group-jk.md`](needs-checking/group-jk.md)

## Group JL - a divided surface already there, changed: its grid rotated for a diamond pattern, offset, cut at the levels: `SET_DIVIDED_SURFACE_LAYOUT` version 1 (2026-10-28)

**Its own file:** [`needs-checking/group-jl.md`](needs-checking/group-jl.md)

## Group JM - a curtain system laid on the faces of a mass: `CREATE_CURTAIN_SYSTEM` version 1 (2026-10-28)

**Its own file:** [`needs-checking/group-jm.md`](needs-checking/group-jm.md)

## Group JN - a duct or pipe fitting's own rules checked before it is loaded: `CHECK_FAMILY_STANDARDS` version 4 (2026-10-28)

**Its own file:** [`needs-checking/group-jn.md`](needs-checking/group-jn.md)

## Group JO - a massing study from block to building: `REPORT_MASSES`, `SET_MASS_FLOOR_USAGE`, `REMOVE_MASS_FLOORS`, `CREATE_WALLS_BY_FACE` and the `massing-study` and `mass-family-creation` methods (2026-10-28)

**Its own file:** [`needs-checking/group-jo.md`](needs-checking/group-jo.md)

## Group JP - a curtain system type's Grid 1 and Grid 2, and its mullions, set by the curtain wall setters: `SET_CURTAIN_WALL_GRID` version 3, `SET_CURTAIN_WALL_MULLIONS` version 2 (2026-10-29)

**Its own file:** [`needs-checking/group-jp.md`](needs-checking/group-jp.md)

## Group JQ - an adaptive component's points read back with their Orientation: `REPORT_FAMILY_TEMPLATE` version 4 (2026-10-29)

**Its own file:** [`needs-checking/group-jq.md`](needs-checking/group-jq.md)

## Group JR - how many different panel sizes a curtain wall has, within a tolerance: `REPORT_CURTAIN_ELEMENTS` version 2 (2026-10-29)

**Its own file:** [`needs-checking/group-jr.md`](needs-checking/group-jr.md)

## Group JS - a phase filter made by name and the phase filters read: `CREATE_PHASE_FILTER`, `REPORT_PHASE_FILTERS` (2026-10-31)

**Its own file:** [`needs-checking/group-js.md`](needs-checking/group-js.md)

## Group JT - the whole model counted part by part for the Companion's Model Dashboard: `REPORT_MODEL_DASHBOARD` (2026-11-01)

**Its own file:** [`needs-checking/group-jt.md`](needs-checking/group-jt.md)

## Group JU - the model's 3D geometry as triangles for the Companion's 3D model view: `REPORT_MODEL_GEOMETRY` (2026-11-01)

**Its own file:** [`needs-checking/group-ju.md`](needs-checking/group-ju.md)

## Group JV - a circuit that already exists, edited: `EDIT_ELECTRICAL_CIRCUIT` (2026-11-01)

**Its own file:** [`needs-checking/group-jv.md`](needs-checking/group-jv.md)

## Group JW - a duct or piping system that already exists, edited: `EDIT_MEP_SYSTEM` (2026-11-01)

**Its own file:** [`needs-checking/group-jw.md`](needs-checking/group-jw.md)

## Group JX - insulation taken off ducts, pipes and their fittings: `REMOVE_MEP_INSULATION` (2026-11-01)

**Its own file:** [`needs-checking/group-jx.md`](needs-checking/group-jx.md)

## Group JY - lining added to, changed on and taken off ducts and their fittings: `SET_DUCT_LINING` (2026-11-01)

**Its own file:** [`needs-checking/group-jy.md`](needs-checking/group-jy.md)

## Group JZ - a wall foundation put under each selected wall: `CREATE_WALL_FOUNDATION` (2026-11-01)

**Its own file:** [`needs-checking/group-jz.md`](needs-checking/group-jz.md)

## Group KA - the saved export setups and View/Sheet Sets: `LIST_EXPORT_SETUPS`, `MANAGE_EXPORT_SETUPS`, `SET_EXPORT_SETUP_OPTIONS`, `CHECK_SHEET_SETS_BY_PARAMETER`, and `MANAGE_SHEET_SETS` with nothing selected, its copy mode and its by-parameter mode (2026-11-01)

**Its own file:** [`needs-checking/group-ka.md`](needs-checking/group-ka.md)

## Group KB - a foundation slab from typed corners: `CREATE_FOUNDATION_SLAB` (2026-11-01)

**Its own file:** [`needs-checking/group-kb.md`](needs-checking/group-kb.md)

## Group KC - a truss along typed lines: `CREATE_TRUSS` (2026-11-01)

**Its own file:** [`needs-checking/group-kc.md`](needs-checking/group-kc.md)

## Group KD - columns attached to a selected target: `ATTACH_COLUMNS` (2026-11-01)

**Its own file:** [`needs-checking/group-kd.md`](needs-checking/group-kd.md)

## Group KE - rebar couplers on bar ends or between two bars: `PLACE_REBAR_COUPLERS` (2026-11-01)

**Its own file:** [`needs-checking/group-ke.md`](needs-checking/group-ke.md)

## Group KF - one fabric sheet at a point in a slab or wall: `PLACE_FABRIC_SHEET` (2026-11-01)

**Its own file:** [`needs-checking/group-kf.md`](needs-checking/group-kf.md)

## Group KG - duct and pipe placeholders, drawn and converted: `CREATE_MEP_PLACEHOLDER`, `CONVERT_MEP_PLACEHOLDERS` (2026-11-01)

**Its own file:** [`needs-checking/group-kg.md`](needs-checking/group-kg.md)

## Group KH - area tags in an area plan: `TAG_AREAS` (2026-11-01)

**Its own file:** [`needs-checking/group-kh.md`](needs-checking/group-kh.md)

## Group KI - material tags and multi-category tags: `TAG_MATERIAL_OR_MULTI_CATEGORY` (2026-11-01)

**Its own file:** [`needs-checking/group-ki.md`](needs-checking/group-ki.md)

## Group KJ - a Material Takeoff schedule view of one category: `CREATE_MATERIAL_TAKEOFF` (2026-11-01)

**Its own file:** [`needs-checking/group-kj.md`](needs-checking/group-kj.md)

## Group KK - the schedule settings Heron could not set: a column's units, min/max, multiple-values text and font; footers, blank lines, per-level sorting and the grand total title; column order and insert; the schedule's own switches; header groups; more kinds of schedule; key rows; split schedules (2026-11-01)

**Its own file:** [`needs-checking/group-kk.md`](needs-checking/group-kk.md)

## Group KL - the span direction of structural floors: `SET_FLOOR_SPAN_DIRECTION` (2026-11-01)

**Its own file:** [`needs-checking/group-kl.md`](needs-checking/group-kl.md)

## Group KM - span direction symbols in a plan, Revit 2025 and later: `PLACE_SPAN_DIRECTION_SYMBOLS` (2026-11-01)

**Its own file:** [`needs-checking/group-km.md`](needs-checking/group-km.md)

## Group KN - the active workset: `SET_ACTIVE_WORKSET` (2026-11-01)

**Its own file:** [`needs-checking/group-kn.md`](needs-checking/group-kn.md)

## Group KO - which workset is active: `REPORT_ACTIVE_WORKSET` (2026-11-01)

**Its own file:** [`needs-checking/group-ko.md`](needs-checking/group-ko.md)

## Group KP - which way a structural floor spans: `REPORT_FLOOR_SPAN_DIRECTION` (2026-11-01)

**Its own file:** [`needs-checking/group-kp.md`](needs-checking/group-kp.md)

## Group KQ - which rebar numbers each partition uses: `REPORT_REBAR_NUMBERING` (2026-11-01)

**Its own file:** [`needs-checking/group-kq.md`](needs-checking/group-kq.md)

## Group KR - change Revit's rebar numbers: `EDIT_REBAR_NUMBERING` (2026-11-01)

**Its own file:** [`needs-checking/group-kr.md`](needs-checking/group-kr.md)

## Group KS - one multi-rebar annotation across bars in a view: `PLACE_MULTI_REBAR_ANNOTATION` (2026-11-01)

**Its own file:** [`needs-checking/group-ks.md`](needs-checking/group-ks.md)

## Group KT - spot coordinates in a view: `ADD_SPOT_COORDINATES` (2026-11-01)

**Its own file:** [`needs-checking/group-kt.md`](needs-checking/group-kt.md)

## Group KU - which voltages, distribution systems, load classifications and demand factors a model has: `REPORT_ELECTRICAL_SETTINGS` (2026-11-01)

**Its own file:** [`needs-checking/group-ku.md`](needs-checking/group-ku.md)

## Group KV - add a voltage type or a distribution system: `ADD_ELECTRICAL_DISTRIBUTION` (2026-11-01)

**Its own file:** [`needs-checking/group-kv.md`](needs-checking/group-kv.md)

## Group KW - add a load classification or a demand factor: `ADD_LOAD_CLASSIFICATION` (2026-11-01)

**Its own file:** [`needs-checking/group-kw.md`](needs-checking/group-kw.md)

## Group KX - which sizes the duct, conduit and cable tray size lists hold: `REPORT_DUCT_CONDUIT_SIZES` (2026-11-01)

**Its own file:** [`needs-checking/group-kx.md`](needs-checking/group-kx.md)

## Group KY - add or remove sizes in a duct size list, a pipe segment, a conduit standard or the cable tray sizes: `EDIT_MEP_SIZES` (2026-11-01)

**Its own file:** [`needs-checking/group-ky.md`](needs-checking/group-ky.md)

## Group KZ - which load cases, loads and boundary conditions a model has: `REPORT_STRUCTURAL_LOADS` (2026-11-01)

**Its own file:** [`needs-checking/group-kz.md`](needs-checking/group-kz.md)

## Group LA - add a structural load case: `CREATE_LOAD_CASE` (2026-11-01)

**Its own file:** [`needs-checking/group-la.md`](needs-checking/group-la.md)

## Group LB - point, line and area loads in a load case: `PLACE_STRUCTURAL_LOADS` (2026-11-01)

**Its own file:** [`needs-checking/group-lb.md`](needs-checking/group-lb.md)

## Group LC - fixed, pinned or roller boundary conditions: `PLACE_BOUNDARY_CONDITIONS` (2026-11-01)

**Its own file:** [`needs-checking/group-lc.md`](needs-checking/group-lc.md)

## Group LD - which steel connections and connection types a model has: `REPORT_STRUCTURAL_CONNECTIONS` (2026-11-01)

**Its own file:** [`needs-checking/group-ld.md`](needs-checking/group-ld.md)

## Group LE - a steel connection of a named type between beams and columns: `PLACE_STRUCTURAL_CONNECTIONS` (2026-11-01)

**Its own file:** [`needs-checking/group-le.md`](needs-checking/group-le.md)

## Group LF - which images and PDF pages a model holds: `LIST_IMAGES` (2026-11-02)

**Its own file:** [`needs-checking/group-lf.md`](needs-checking/group-lf.md)

## Group LG - a PDF page or a picture imported into a view: `IMPORT_IMAGE` (2026-11-02)

**Its own file:** [`needs-checking/group-lg.md`](needs-checking/group-lg.md)

## Group LH - a panel schedule template made, or a panel's schedule switched to one: `SET_PANEL_SCHEDULE_TEMPLATE` (2026-11-02)

**Its own file:** [`needs-checking/group-lh.md`](needs-checking/group-lh.md)

## Group LI - a circuit naming scheme made, or the project's circuit naming set: `SET_CIRCUIT_NAMING_SCHEME` (2026-11-02)

**Its own file:** [`needs-checking/group-li.md`](needs-checking/group-li.md)

## Group LJ - the path of travel lines in a floor plan and their lengths: `REPORT_PATHS_OF_TRAVEL` (2026-11-02)

**Its own file:** [`needs-checking/group-lj.md`](needs-checking/group-lj.md)

## Group LK - path of travel lines drawn from rooms or points to a named exit: `CREATE_PATHS_OF_TRAVEL` (2026-11-02)

**Its own file:** [`needs-checking/group-lk.md`](needs-checking/group-lk.md)

## Group LL - reference planes drawn in a project from a named grid or level: `CREATE_PROJECT_REFERENCE_PLANES` (2026-11-02)

**Its own file:** [`needs-checking/group-ll.md`](needs-checking/group-ll.md)

## Group LM - a view's work plane set to a named level, reference plane or grid, shown or hidden, and read: `SET_VIEW_WORK_PLANE`, `REPORT_VIEW_WORK_PLANE` (2026-11-02)

**Its own file:** [`needs-checking/group-lm.md`](needs-checking/group-lm.md)

## Group LN - a shaft opening cut between two named levels, and a wall's own rectangular opening: `CREATE_SHAFT_OPENING`, `CREATE_OPENING` widened (2026-11-02)

**Its own file:** [`needs-checking/group-ln.md`](needs-checking/group-ln.md)

## Group LO - MEP fabrication: the configuration and loaded services read, design ducts and pipes converted to fabrication parts of a named service, and Optimize Lengths: `REPORT_FABRICATION_SETUP`, `CONVERT_TO_FABRICATION`, `OPTIMIZE_FABRICATION_LENGTHS` (2026-11-02)

**Its own file:** [`needs-checking/group-lo.md`](needs-checking/group-lo.md)

## Group LP - a rigid duct turned into flex between the same two fittings, and Connect Into with a fixture's right connector: `CONVERT_TO_FLEX_DUCT`, `CONNECT_INTO_MAIN` (2026-11-02)

**Its own file:** [`needs-checking/group-lp.md`](needs-checking/group-lp.md)

## Group LQ - parallel copies of a pipe or conduit run, side by side or above or below it, with the elbows re-made: `CREATE_PARALLEL_RUNS` (2026-11-02)

**Its own file:** [`needs-checking/group-lq.md`](needs-checking/group-lq.md)

## Group LR - dimension types read, and one changed or copied under a new name - text size, font, tick mark, units format, colour: `REPORT_DIMENSION_TYPES`, `SET_DIMENSION_TYPE` (2026-11-02)

**Its own file:** [`needs-checking/group-lr.md`](needs-checking/group-lr.md)

## Group LS - an L-shaped, U-shaped or spiral stair by component placed from a point, and a landing added between two runs of a stair already made: `CREATE_SHAPED_STAIRS`, `ADD_STAIRS_LANDING` (2026-11-02)

**Its own file:** [`needs-checking/group-ls.md`](needs-checking/group-ls.md)

## Group LT - a roof by extrusion, its profile sketched on a named reference plane or along a grid and extruded between a start and an end: `CREATE_EXTRUSION_ROOF` (2026-11-02)

**Its own file:** [`needs-checking/group-lt.md`](needs-checking/group-lt.md)

## Group LU - Revit's heating and cooling loads, run on the model with its own Energy Settings, a loads report made and each space's calculated loads read back: `RUN_HEATING_COOLING_LOADS` (2026-11-02)

**Its own file:** [`needs-checking/group-lu.md`](needs-checking/group-lu.md)

## Group LV - Manage > Project Information written - project number, client name, address, building name, status or an added shared parameter, each by its exact name and read back: `SET_PROJECT_INFORMATION` (2026-11-02)

**Its own file:** [`needs-checking/group-lv.md`](needs-checking/group-lv.md)

## Group LW - Modify > Cut Geometry and Uncut Geometry in a project - one element cut by a named cutting element, a void family or another solid, each pair read back - and the read of what cuts what: `CUT_GEOMETRY`, `REPORT_GEOMETRY_CUTS` (2026-11-02)

**Its own file:** [`needs-checking/group-lw.md`](needs-checking/group-lw.md)

## Group LX - Structure > Rebar in any concrete host - one bar or set of a named shape fitted into a box, or a bar sketched through points, of a named bar type, read back: `PLACE_REBAR` (2026-11-02)

**Its own file:** [`needs-checking/group-lx.md`](needs-checking/group-lx.md)

## Group LY - Modify > Wall Joins - butt, miter or square off where the walls handed in meet, each corner read back - the read of the join type at each wall end, and structural framing's start / end extension and join cutback by the end: `SET_WALL_JOIN_TYPE`, `REPORT_WALL_JOIN_TYPE`, `SET_FRAMING_END_EXTENSION` (2026-11-02)

**Its own file:** [`needs-checking/group-ly.md`](needs-checking/group-ly.md)

## Group LZ - Annotate > Keynoting Settings - load the keynote file the modeller names by its full path, or reload the one loaded, absolute or relative, with Revit's load result and the file and entry count read back - and the keynote file named by a read of its own: `LOAD_KEYNOTE_FILE`, `REPORT_KEYNOTE_FILE` (2026-11-02)

**Its own file:** [`needs-checking/group-lz.md`](needs-checking/group-lz.md)

## Group MA - Annotate > Arc Length - an arc length dimension along a curved wall, curved beam or arc line, Revit 2025 and later: `CREATE_ARC_LENGTH_DIMENSION` (2026-11-02)

**Its own file:** [`needs-checking/group-ma.md`](needs-checking/group-ma.md)

## Group MB - Manage > Object Styles - one category's or subcategory's projection and cut line weight, line colour, line pattern and material, for the whole model, read back before and after: `SET_OBJECT_STYLE` (2026-11-02)

**Its own file:** [`needs-checking/group-mb.md`](needs-checking/group-mb.md)

## Group MC - Annotate > Beam Annotations - on each beam in a plan, in one go, a beam tag at its start, middle or end and spot elevations on its top or bottom at its ends, beams already tagged left alone: `ADD_BEAM_ANNOTATIONS` (2026-11-02)

**Its own file:** [`needs-checking/group-mc.md`](needs-checking/group-mc.md)

## Group MD - Manage > Transfer Project Standards - fill patterns, line patterns, text, dimension, wall, floor, roof, ceiling, filled region, grid and level types from another open project, this project's kept where a name is already here: `TRANSFER_PROJECT_STANDARDS` (2026-11-02)

**Its own file:** [`needs-checking/group-md.md`](needs-checking/group-md.md)

## Group ME - Analyze > Load Combinations - add load combinations from factored load cases, with their state and type, and list the combinations a model has: `CREATE_LOAD_COMBINATION`, `REPORT_STRUCTURAL_LOADS` widened (2026-11-02)

**Its own file:** [`needs-checking/group-me.md`](needs-checking/group-me.md)

## Group MF - Manage > Structural Settings and Structure > Reinforcement Settings - read both dialogs, and change either for the whole model, read back before and after: `REPORT_STRUCTURAL_SETTINGS`, `SET_STRUCTURAL_SETTINGS`, `SET_REINFORCEMENT_SETTINGS` (2026-11-02)

**Its own file:** [`needs-checking/group-mf.md`](needs-checking/group-mf.md)

## Group MG - Analyze > Analytical Model - draw analytical members, panels and links, move or redraw an analytical line or outline without moving the element, and tie an analytical element to its physical one: `CREATE_ANALYTICAL_ELEMENTS`, `ADJUST_ANALYTICAL_ELEMENTS`, `ASSOCIATE_ANALYTICAL_ELEMENTS` (2026-11-02)

**Its own file:** [`needs-checking/group-mg.md`](needs-checking/group-mg.md)

## Group MH - MEP fabrication parts changed to another service or size, hung with a named hanger button, and placed one at a time from a named button: `CHANGE_FABRICATION_SERVICE_SIZE`, `ADD_FABRICATION_HANGERS`, `PLACE_FABRICATION_PART` (2026-11-02)

**Its own file:** [`needs-checking/group-mh.md`](needs-checking/group-mh.md)

## Group MI - Electrical Settings > Wiring Types and the electrical analytical model - add a wire type by its material, rating and insulation, an area-based load type in W/m2 put on the selected spaces, and power distribution nodes connected to the node that feeds them: `ADD_WIRE_TYPE`, `ADD_AREA_BASED_LOAD`, `ADD_ELECTRICAL_ANALYTICAL_NODE` (2026-11-02)

**Its own file:** [`needs-checking/group-mi.md`](needs-checking/group-mi.md)

## Group MJ - Massing & Site before toposolids and the property line - make a toposurface from survey points, add a building pad at a level or a subregion on a toposurface, and draw a property line through points or from a table of distances and bearings: `CREATE_TOPOSURFACE`, `CREATE_PROPERTY_LINE` (2026-11-02)

**Its own file:** [`needs-checking/group-mj.md`](needs-checking/group-mj.md)

## Group MK - Insert > Point Cloud and Manage Images > Reload - link a point cloud, and reload images from their files or Reload From another file: `LINK_FILES` widened, `RELOAD_IMAGES` (2026-11-02)

**Its own file:** [`needs-checking/group-mk.md`](needs-checking/group-mk.md)

## Group ML - Modify > Justification, Annotate > Tread Number and Manage > Project Parameters > Remove - set and read where beams and braces sit on their line, place tread or riser numbers on a stair run, and remove a project parameter: `SET_FRAMING_JUSTIFICATION`, `REPORT_FRAMING_JUSTIFICATION`, `PLACE_STAIR_TREAD_NUMBERS`, `REMOVE_PROJECT_PARAMETER` (2026-11-02)

**Its own file:** [`needs-checking/group-ml.md`](needs-checking/group-ml.md)

## Group MM - Manage > Mechanical Settings, Analyze > Energy Settings and Create Energy Model, and Insert > Import gbXML - read and change the duct and pipe settings and the energy settings for the whole model, build the energy analytical model, and import a gbXML file: `REPORT_MECHANICAL_SETTINGS`, `SET_MECHANICAL_SETTINGS`, `REPORT_ENERGY_SETTINGS`, `SET_ENERGY_SETTINGS`, `CREATE_ENERGY_MODEL`, `IMPORT_GBXML` (2026-11-02)

**Its own file:** [`needs-checking/group-mm.md`](needs-checking/group-mm.md)

## Group MN - Structure > Rebar Shape, Annotate > Symbol > Area, Path and Fabric Reinforcement Symbols, and Architecture > Stair > Create Sketch - make a rebar shape from its segments and bends, put Revit's reinforcement symbols on area and path reinforcement and fabric sheets, and sketch a stair from its boundaries and riser lines: `CREATE_REBAR_SHAPE`, `PLACE_REINFORCEMENT_SYMBOLS`, `CREATE_SHAPED_STAIRS` widened (2026-11-02)

**Its own file:** [`needs-checking/group-mn.md`](needs-checking/group-mn.md)

## Group MO - Modify > Offset, Insert > Insert from File, Analyze > Systems Analysis and Manage > Coordinates > Publish Coordinates - offset a chain of lines as a copy or a move with its corners joined, insert drafting views, legends or 2D elements from a file that is not open, start Revit's Systems Analysis, and publish this model's coordinates into a link: `OFFSET_LINE_CHAIN`, `INSERT_VIEWS_FROM_FILE`, `RUN_SYSTEMS_ANALYSIS`, `PUBLISH_COORDINATES` (2026-11-03)

**Its own file:** [`needs-checking/group-mo.md`](needs-checking/group-mo.md)

## Group MP - Manage > Sheet Issues/Revisions and revision clouds - swap a sheet's last revision, read every cloud, move or delete clouds of one revision on chosen sheets, and check each sheet's revisions: `SET_SHEET_REVISIONS` fixed and widened, `LIST_REVISIONS` widened, `LIST_REVISION_CLOUDS`, `EDIT_REVISION_CLOUDS` (2026-11-07)

**Its own file:** [`needs-checking/group-mp.md`](needs-checking/group-mp.md)

## Group MQ - the visualiser's answer no longer says a 3D view is not one, and names what a preset replaced: `APPLY_VISUAL_PRESET` v4, `REPORT_VISUAL_PRESET` v4 (2026-11-07)

**Its own file:** [`needs-checking/group-mq.md`](needs-checking/group-mq.md)

## Group MR - renaming views on as-built sheets: a placed floor plan `FIND_VIEWS` could not find, and a done rename `EDIT_TEXT_VALUES` called unverified - `FIND_VIEWS` v3, `EDIT_TEXT_VALUES` v9, `RENUMBER_SEQUENTIAL` v3, and quoted values keep their spaces (2026-11-07)

**Its own file:** [`needs-checking/group-mr.md`](needs-checking/group-mr.md)

## Group MS - saved commands and the Heron panel: a kept job saved from the chat and run again from a panel docked in Revit (2026-11-08)

**Its own file:** [`needs-checking/group-ms.md`](needs-checking/group-ms.md)

## Group MT - tagging many views in one pass by a rule per category, each tag placed clear of the other tags: `TAG_VIEWS_BY_RULES` (2026-11-08)

**Its own file:** [`needs-checking/group-mt.md`](needs-checking/group-mt.md)

## Group MU - dimensioning the MEP runs of many plans in one pass by a rule per category, each run measured to the nearest grid, wall, column or run: `DIMENSION_VIEWS_BY_RULES` (2026-11-08)

**Its own file:** [`needs-checking/group-mu.md`](needs-checking/group-mu.md)

## Group MV - QA checklists: checks in the modeller's words saved from the chat, run in one go from the chat and from the Companion's QA Checklist page (2026-11-08)

**Its own file:** [`needs-checking/group-mv.md`](needs-checking/group-mv.md)

## Group MW - a duct or pipe system drawn as a single-line schematic on a new drafting view, labelled with Revit's own size, flow and pressure drop: `DRAW_MEP_SCHEMATIC` (2026-11-08)

**Its own file:** [`needs-checking/group-mw.md`](needs-checking/group-mw.md)

## Group MX - the lines on named layers of a CAD drawing drawn as real ducts or pipes with their fittings, sized from tags read off a picture: `DRAW_MEP_FROM_CAD` and the `cad-to-mep` method (2026-11-09)

**Its own file:** [`needs-checking/group-mx.md`](needs-checking/group-mx.md)

## Group MY - the sheets of a spreadsheet sheet register made in one call, on their title block, with Drawn By, Checked By and the other columns filled in: `CREATE_SHEETS_FROM_TABLE`, the `heron_sheet_list` tool and the `sheets-from-excel` method (2026-11-09)

**Its own file:** [`needs-checking/group-my.md`](needs-checking/group-my.md)

## Group MZ - rebar from a spec: the placed bars checked against the spec's confirmed values, each as meets, does not meet or not checked: `CHECK_REBAR_AGAINST_SPEC` and the `reinforce-concrete` method extended (2026-11-09)

**Its own file:** [`needs-checking/group-mz.md`](needs-checking/group-mz.md)

## Group NA - a form's SKETCH locked to named planes - a sweep's path lines, a circle's centre: `LOCK_FORM_SKETCH_TO_PLANES` (2026-11-10)

**Its own file:** [`needs-checking/group-na.md`](needs-checking/group-na.md)

## Group NB - a nested DETAIL ITEM locked to named planes in the plan it is drawn in: `LOCK_NESTED_FAMILY_TO_PLANES` version 3, now version 4 (2026-11-11)

**Its own file:** [`needs-checking/group-nb.md`](needs-checking/group-nb.md)

## Group NC - a 2D family's lines and filled region edges locked to named planes, along and by their ends: `LOCK_FAMILY_LINES_TO_PLANES` (2026-11-11)

**Its own file:** [`needs-checking/group-nc.md`](needs-checking/group-nc.md)

## Group ND - a family's 2D side read back - lines, regions, nested families, and what is locked, labelled and linked to each: `REPORT_FAMILY_FORMS` version 5 (2026-11-11)

**Its own file:** [`needs-checking/group-nd.md`](needs-checking/group-nd.md)

## Group NE - a family's 2D linked to a Yes/No by id, and an angle labelled between two planes: `LINK_FAMILY_PARAMETER` version 4 and `LABEL_FAMILY_DIMENSION` version 3 (2026-11-11)

**Its own file:** [`needs-checking/group-ne.md`](needs-checking/group-ne.md)

## Group NF - a family's 2D side through five widened cards: a detail item placed and arrayed in a family view, a symbolic line's detail levels, lines on a subcategory, an arc's radius labelled: `PLACE_DETAIL_COMPONENTS` v2, `ARRAY_FAMILY_FORMS` v4, `SET_FAMILY_FORM_VISIBILITY` v2, `SET_FAMILY_FORM_SUBCATEGORY` v2, `LABEL_FAMILY_RADIUS` v6 (2026-11-11)

**Its own file:** [`needs-checking/group-nf.md`](needs-checking/group-nf.md)

## Group NG - one value, blank or filled, into MANY types in ONE call: `SET_FAMILY_TYPE_VALUES` version 5 in a family, `SET_PARAMETER_VALUES_BY_ID` version 8 in a project (2026-11-11)

**Its own file:** [`needs-checking/group-ng.md`](needs-checking/group-ng.md)

## Group NH - the modeller clicks in Revit to answer the chat: `PICK_ON_SCREEN` (2026-11-11)

**Its own file:** [`needs-checking/group-nh.md`](needs-checking/group-nh.md)

## Group NI - three repairs to the proving tools that only a PC with Revit can watch: a card refused on a release its own list leaves out, the client's output on Windows, and two suites that reach the live Revit (2026-11-11)

**Its own file:** [`needs-checking/group-ni.md`](needs-checking/group-ni.md)

## Group NJ - parameters out to a CSV and back: `SET_PARAMETER_VALUES_BY_ID` from a file has no run in Revit on record, and what was read off the two cards' code (2026-11-11)

**Its own file:** [`needs-checking/group-nj.md`](needs-checking/group-nj.md)

## Group NK - PROVEN reads that gave a wrong answer, repaired in code and DRAFT again until each is proved: the cards of rows 5b-1128, 5b-393, 5b-323, 5b-351, 5b-352, 5b-154 and 5b-203 (2026-11-11)

**Its own file:** [`needs-checking/group-nk.md`](needs-checking/group-nk.md)

## Group NL - cards that were PROVEN, change the model and could report a wrong result as a success, repaired in code and back to DRAFT: `SET_ROUTING_PREFERENCE` version 2, `ADD_PROJECT_PARAMETER` version 3 and `CREATE_ASSEMBLY` version 2 (2026-11-11)

**Its own file:** [`needs-checking/group-nl.md`](needs-checking/group-nl.md)

## Group NM - two add-in agent proofs read STALE and are run again, and the proof tool now says which file a proof was signed for (2026-11-11)

**Its own file:** [`needs-checking/group-nm.md`](needs-checking/group-nm.md)

## Group NN - a reference plane at an angle: `CREATE_REFERENCE_PLANES` version 2 (2026-11-12)

**Its own file:** [`needs-checking/group-nn.md`](needs-checking/group-nn.md)

## Group NO - a family connector's shape changed, and a connector moved onto a reference plane: `SET_FAMILY_CONNECTOR_ROLES` version 5 (2026-11-11)

**Its own file:** [`needs-checking/group-no.md`](needs-checking/group-no.md)

## Group NP - `revit_health` says, under each connected Revit, whether that Revit will ask Keep or Discard: the add-in's `info` answer now carries the Ask to Keep switch (2026-11-12)

**Its own file:** [`needs-checking/group-np.md`](needs-checking/group-np.md)

## Group NQ - an arc's or a circle's CENTRE locked to named planes in a 2D family: `LOCK_FAMILY_LINES_TO_PLANES` version 3 (2026-11-12)

**Its own file:** [`needs-checking/group-nq.md`](needs-checking/group-nq.md)

## Group NR - three everyday MEP jobs given a method, none run in Revit: annotate a view, colour a view by system, spaces and zones from the architect's link (2026-11-12)

**Its own file:** [`needs-checking/group-nr.md`](needs-checking/group-nr.md)

## Group NS - a write's values before and after: `readBack` (2026-11-12)

**Its own file:** [`needs-checking/group-ns.md`](needs-checking/group-ns.md)

## Group NT - a dry run from the chat: `revit_change` with `dry_run` (2026-11-12)

**Its own file:** [`needs-checking/group-nt.md`](needs-checking/group-nt.md)

## Group NU - Heron undoes its own last change: `revit_undo_last` (2026-11-12)

**Its own file:** [`needs-checking/group-nu.md`](needs-checking/group-nu.md)

## Group NV - a QA check's failing ids whole, and its severity, clause and history (2026-11-12)

**Its own file:** [`needs-checking/group-nv.md`](needs-checking/group-nv.md)

## Group NW - an empty keep left out of the undo list, late answers and stopping a job, the activity pane, and the pipe hardened (2026-11-12)

**Its own file:** [`needs-checking/group-nw.md`](needs-checking/group-nw.md)

## Group NX - the defects found proving on 2026-11-13, repaired in code and not yet run (2026-11-13)

**Its own file:** [`needs-checking/group-nx.md`](needs-checking/group-nx.md)

## Group NY - the delete box that names and closes, OPEN_FAMILY_FOR_EDITING's route, and the Glass a family load reports (2026-11-15)

**Its own file:** [`needs-checking/group-ny.md`](needs-checking/group-ny.md)

## Group NZ - a symbol legend: one legend component per door, window or fixture type, copied from the one the legend holds, each read back with its name beside it: `PLACE_LEGEND_COMPONENTS` (2026-11-15)

**Its own file:** [`needs-checking/group-nz.md`](needs-checking/group-nz.md)

## Group OA - the Setup a modeller downloads: one file, per user, every Revit year present, uninstall from Installed apps (2026-11-16)

**Its own file:** [`needs-checking/group-oa.md`](needs-checking/group-oa.md)

## Group OB - Changes, Admin and Publish held in Revit, off at every start, and never turned on by a file: D-166 layers 1 and 2 (2026-11-16)

**Its own file:** [`needs-checking/group-ob.md`](needs-checking/group-ob.md)

## Group OC - tags, move and schedules from the villa 2 field reports, repaired in code and not yet run: rows 5b-1707, 5b-1730, 5b-1731, 5b-1732, 5b-1733 and 5b-1736 (2026-11-16)

**Its own file:** [`needs-checking/group-oc.md`](needs-checking/group-oc.md)

## Group OD - OPEN_FAMILY_FOR_EDITING reads what is in front, a picture of a region of a plan, and a store warning that names what to do (2026-11-16)

**Its own file:** [`needs-checking/group-od.md`](needs-checking/group-od.md)

## Group OE - roofs, walls, levels and delete from field reports #852 to #854: slope the edges chosen, a wall's top shaped to the roof, a column's top level, and the walls a delete detaches: `SLOPE_ROOF_EDGES`, `SHAPE_WALL_TOPS_TO_ROOF`, `SET_ELEMENT_LEVEL`, `DELETE_ELEMENTS` (2026-11-16)

**Its own file:** [`needs-checking/group-oe.md`](needs-checking/group-oe.md)

## Group OF - a proof records which Heron add-in and which Revit build it was taken on, and says so when either moves: `built_on:` (2026-11-16)

**Its own file:** [`needs-checking/group-of.md`](needs-checking/group-of.md)

## Group OG - a wall's top shaped to the roof above it by editing its profile, on Revit 2022 to 2024, doors and windows kept, a sketch that does not follow the roof: `SHAPE_WALL_TOPS_TO_ROOF` (2026-11-16) - SUPERSEDED 2026-11-17 by Group OE

**Its own file:** [`needs-checking/group-og.md`](needs-checking/group-og.md)

## Group OH - a built-in parameter by Revit's name for it, an architectural column's top and a turn when placing, a type duplicated from itself, and a rotation said in degrees (2026-11-16)

**Its own file:** [`needs-checking/group-oh.md`](needs-checking/group-oh.md)

## Group OI - a night on Revit 2024 with the owner asleep: DRAFT cards proved on a scratch project, everything they need made inside the rolled-back run (2026-11-16)

**Its own file:** [`needs-checking/group-oi.md`](needs-checking/group-oi.md)

## Group OJ - a setting-out check: this model's grids and levels against one linked model's, within a tolerance: `CHECK_DATUMS_AGAINST_LINK` (2026-11-17)

**Its own file:** [`needs-checking/group-oj.md`](needs-checking/group-oj.md)

## Group OK - reference planes on a coloured subcategory: CREATE_LINE_STYLE version 3 and SET_FAMILY_PLANE_REFERENCE version 2, DRAFT until proved (2026-11-17)

**Its own file:** [`needs-checking/group-ok.md`](needs-checking/group-ok.md)

## Group OL - what wrote a document to disk when `ACTIVATE_DOCUMENT` left it, and the read-back that now says so (2026-11-18)

**Its own file:** [`needs-checking/group-ol.md`](needs-checking/group-ol.md)

## Group OM - moving one filter up or down a view's filter list: `REORDER_VIEW_FILTERS`, DRAFT until proved (2026-11-19)

**Its own file:** [`needs-checking/group-om.md`](needs-checking/group-om.md)

## Group ON - ASSIGN_LOCATION_DATA version 3: room or space name and number into two parameters, a space tested by its boundary, rooms in a link when asked, DRAFT until proved (2026-11-19)

**Its own file:** [`needs-checking/group-on.md`](needs-checking/group-on.md)

## Group OO - the owner's real specification for the knowledge store: the chunker, the citation and the refusal on a genuine one (2026-11-19)

**Its own file:** [`needs-checking/group-oo.md`](needs-checking/group-oo.md)

## Group OP - the owner's answers of 2026-11-19/20 in code: an empty `absent:` binds, replies carry dictionary entries whole, three one-reason refusals become one string, and a rollback that cannot take a job back says so (2026-11-20)

**Its own file:** [`needs-checking/group-op.md`](needs-checking/group-op.md)

## Group OQ - seven tools changed on the owner's answers of 2026-11-19/20: tag gaps on paper, the dashboard's subcategories, a link's settings, reloading with no undo, spaces with no area, Object Styles' material, revision numbers that do not move - DRAFT until proved (2026-11-20)

**Its own file:** [`needs-checking/group-oq.md`](needs-checking/group-oq.md)

## Group OR - MEP, view, filter and picture tools fixed for issues #942, #943, #951, #1053, #1058, #935 and #1060 - DRAFT until proved (2026-11-20)

**Its own file:** [`needs-checking/group-or.md`](needs-checking/group-or.md)

## Group OS - the add-in's own fixes for issues #932, #932, #934 and #1057: the move quotes Revit under one workflow id and tells template-born models apart, a refusal says whether its rollback held, a run still waiting names its run, an undo reaches the run record, the bridge caps an answer, the chain belongs to a model - BUILT, NOT RUN IN REVIT (2026-11-20)

**Its own file:** [`needs-checking/group-os.md`](needs-checking/group-os.md)

## Group OT - thirteen family-editor tools repaired from issues #944, #944, #1029 and #1051, and five measurements the rows still owe - DRAFT until proved (2026-11-20)

**Its own file:** [`needs-checking/group-ot.md`](needs-checking/group-ot.md)

## Group OU - model tools fixed on 2026-11-20 for issues #935-#950, #935 and two rows of that day's Revit runs: links, shared parameter names, floors, doors, roofs, parts, loads, rooms and a level's rename - some cards PROVEN again, the rest DRAFT; still owed: every item not struck below (2026-11-20)

**Its own file:** [`needs-checking/group-ou.md`](needs-checking/group-ou.md)

## Group OV - a resumed chat takes back its model, health names who holds it and which model a change goes to, the panel's outcome line, and two add-in fixes (2026-11-20)

**Its own file:** [`needs-checking/group-ov.md`](needs-checking/group-ov.md)

## Group OW - what the add-in fixes of 2026-11-20 left behind, issue #1102: the bridge keeps listening when every pipe is in use, two models of one title are told apart, and the chat reads the run id, the rollback and the count the add-in now sends - BUILT, NOT RUN IN REVIT (2026-11-20)

**Its own file:** [`needs-checking/group-ow.md`](needs-checking/group-ow.md)

## Group OX - a job that works only outside the model opens no transaction group in it (D-192): a new family from a chat, and an export of families - BUILT 2026-11-20; OX1 and OX2's positive RUN ON REVIT 2024 2026-11-21, OX2's negative and OX3 to OX5 owed

**Its own file:** [`needs-checking/group-ox.md`](needs-checking/group-ox.md)

## Group OY - EXTEND_ROOF_TO_ROOF, a roof by extrusion extended to meet another roof by rays: the owner's other way to Join/Unjoin Roof - DRAFT until proved (2026-11-20)

**Its own file:** [`needs-checking/group-oy.md`](needs-checking/group-oy.md)

## Group OZ - CREATE_SHEETS version 4, the sheets of a table and of typed numbers made by one card: CREATE_SHEETS_FROM_TABLE merged in, with D-193's three rules - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-oz.md`](needs-checking/group-oz.md)

## Group PA - REPORT_SPRINKLER_NETWORK version 2: a ceiling-hosted sprinkler's level read from its Schedule Level, as FILTER_ELEMENTS_BY_CATEGORY reads it - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-pa.md`](needs-checking/group-pa.md)

## Group PB - four family-editor tools repaired from issue #1111: divided-surface counts under Revit's own names, a loop that crosses itself, and lists no longer printed twice - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-pb.md`](needs-checking/group-pb.md)

## Group PC - an Admin or Publish job stopped part way says its outside work stands, a read that commits a transaction is refused, every fragment job notes Revit's memory, and the log names who takes the pipe - BUILT, NOT RUN IN REVIT (2026-11-21)

**Its own file:** [`needs-checking/group-pc.md`](needs-checking/group-pc.md)

## Group PD - row 106: is a clearance check slow on a real MEP model? One timed run before any fix is written (2026-11-21)

**Its own file:** [`needs-checking/group-pd.md`](needs-checking/group-pd.md)

## Group PE - five cards changed for issues #950, #935, #1112 and #1114, and a read of the open models that answers whatever the pin - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-pe.md`](needs-checking/group-pe.md)

## Group PF - job methods and a skill's plan, run where Revit is: a plan that stops at a failed step, no write method beside a question, builders work, general notes and the casework template (2026-11-21)

**Its own file:** [`needs-checking/group-pf.md`](needs-checking/group-pf.md)

## Group PG - REPORT_ROOF_SLOPES, the pitch of each roof read edge by edge, changing nothing - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-pg.md`](needs-checking/group-pg.md)

## Group PH - the skill runner's first runs: a job method's plan run whole, both legs, judged and signed by a person (2026-11-21)

**Its own file:** [`needs-checking/group-ph.md`](needs-checking/group-ph.md)

## Group PI - CREATE_GRIDS version 4: what was made is said in findings, and refused holds a refusal and nothing else - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-pi.md`](needs-checking/group-pi.md)

## Group PJ - COPY_ELEMENTS version 6: a copy by an offset asked with the offset alone, the three level values left out - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-pj.md`](needs-checking/group-pj.md)

## Group PK - eight reading tools count what they pass over (D-64, work-note item WN-7) - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-pk.md`](needs-checking/group-pk.md)

## Group PL - a carried id list naming elements here and not here is refused whole, and a read whose answer was lost says it reached Revit - BUILT, NOT RUN IN REVIT (2026-11-21)

**Its own file:** [`needs-checking/group-pl.md`](needs-checking/group-pl.md)

## Group PM - a dismissed warning names its elements, and a picture's longest side is the width asked - BUILT, NOT RUN IN REVIT (2026-11-21)

**Its own file:** [`needs-checking/group-pm.md`](needs-checking/group-pm.md)

## Group PN - REPORT_CATEGORY_OVERRIDES version 6: a whole-dialog read that failed says NOT READ, never "shown" or "no override" - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-pn.md`](needs-checking/group-pn.md)

## Group PO - ADD_FAMILY_CONNECTOR version 7: only a face that faces out, and at the point given, counts - DRAFT until proved (2026-11-21)

**Its own file:** [`needs-checking/group-po.md`](needs-checking/group-po.md)

## Group PP - a central model opened beside is not saved, a nested part kept upright says so, the session list names a wait, and the camera's eye on the sample house - BUILT, NOT RUN IN REVIT (2026-11-21)

**Its own file:** [`needs-checking/group-pp.md`](needs-checking/group-pp.md)

## Group PQ - the folded pattern-based panel: a tip point pushed off a point's plane, its Offset linked to Tip Depth, and the two divided-surface tools on Revit 2020 - DRAFT until proved (2026-11-22)

**Its own file:** [`needs-checking/group-pq.md`](needs-checking/group-pq.md)

## Group PR - Ask to Delete: the switch off stops Revit's Delete box and a DRAFT's Keep or Discard - BUILT, NOT RUN IN REVIT (2026-11-23)

**Its own file:** [`needs-checking/group-pr.md`](needs-checking/group-pr.md)

## Group PX - a box's id from EXTRUDE_BETWEEN_PLANES, and an Integer or Yes/No formula read back by SET_FAMILY_FORMULA - DRAFT until proved (2026-11-23)

**Its own file:** [`needs-checking/group-px.md`](needs-checking/group-px.md)

## Group PV - a family just saved reads as unsaved: what in Revit marks it changed, and the refusal that now names the file's time - BUILT, NOT RUN IN REVIT (2026-11-23)

**Its own file:** [`needs-checking/group-pv.md`](needs-checking/group-pv.md)

## Group PW - ARRAY_FAMILY_FORMS version 6: a form already in an array, or in a group, is refused in a sentence, not thrown - DRAFT until proved (2026-11-23)

**Its own file:** [`needs-checking/group-pw.md`](needs-checking/group-pw.md)

## Group PT - a quoted value in a `name=value; name=value` list keeps its semicolon - BUILT, NOT RUN IN REVIT (2026-11-23)

**Its own file:** [`needs-checking/group-pt.md`](needs-checking/group-pt.md)

## Group PS - a kept delete names what went: every deleted id's category and name, read before it went, and a form's own sketches counted together: `DELETE_ELEMENTS` version 3 - BUILT, NOT RUN IN REVIT (2026-11-23)

**Its own file:** [`needs-checking/group-ps.md`](needs-checking/group-ps.md)

## Group PU - LOAD_FAMILY version 4: each material compared with itself by id, never with another of its name - PROVEN; still owed: the same-named materials, PU1 to PU3 (2026-11-23)

**Its own file:** [`needs-checking/group-pu.md`](needs-checking/group-pu.md)

## Group PZ - CONNECT_AIR_TERMINALS version 3: the duct chosen from the ones that fit, and joined read off the partners - DRAFT until proved (2026-11-23)

**Its own file:** [`needs-checking/group-pz.md`](needs-checking/group-pz.md)

## Group QA - what an arrangement step made inside a write that stopped part way is never bound by the next request - BUILT, NOT RUN IN REVIT (2026-11-23)

**Its own file:** [`needs-checking/group-qa.md`](needs-checking/group-qa.md)

## Group PY - a wrong divided-surface pattern is refused, not thrown, and a pipe segment's size list that will not read is never "no sizes" - DRAFT until proved (2026-11-23)

**Its own file:** [`needs-checking/group-py.md`](needs-checking/group-py.md)

## Group QE - LINK_FAMILY_PARAMETER version 7: a plain element id in `forms` names the element, as its unique id does - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qe.md`](needs-checking/group-qe.md)

## Group QC - CHANGE_ELEMENT_TYPE version 3: every refused element says why - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qc.md`](needs-checking/group-qc.md)

## Group QB - four facade tools: a curtain grid line or segment removed, a grid line or mullion moved, a mullion's join, a panel's flatness - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qb.md`](needs-checking/group-qb.md)

## Group QD - REPORT_WALL_ATTACHMENTS: which walls are attached to a roof, read and never changed - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qd.md`](needs-checking/group-qd.md)

## Group QF - a sheet named by its number, one of two same-named parameters selected, a refused value never thrown - BUILT, NOT RUN IN REVIT (2026-11-24)

**Its own file:** [`needs-checking/group-qf.md`](needs-checking/group-qf.md)

## Group QG - Automatically Embed: REPORT_CURTAIN_WALL_TYPE version 2 reads it, SET_CURTAIN_WALL_EMBED ticks it - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qg.md`](needs-checking/group-qg.md)

## Group QI - temporary HIDE in the active view, and a form's long id taken by the hide and the isolate - PARTLY RUN ON REVIT 2020 (2026-11-26) AND 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-qi.md`](needs-checking/group-qi.md)

## Group QH - nine reading tools count what they pass over, WN-7 batch 1 (D-64) - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qh.md`](needs-checking/group-qh.md)

## Group QJ - REPORT_ROOF_REACH: does one roof reach another, measured with rays and changed nothing; and a duct's and a pipe's offset written by WRITE_ELEMENT_PARAMETERS - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qj.md`](needs-checking/group-qj.md)

## Group QO - seven reading tools count what they pass over, WN-7 batch 2 (D-64) - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qo.md`](needs-checking/group-qo.md)

## Group QM - CREATE_CONCEPTUAL_FORM version 2: a loft Revit refuses says what is in the profiles - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qm.md`](needs-checking/group-qm.md)

## Group QN - the Changes question opens in front of Settings, and a press that changed nothing is said - BUILT, NOT RUN IN REVIT (2026-11-24)

**Its own file:** [`needs-checking/group-qn.md`](needs-checking/group-qn.md)

## Group QP - connector sized by Duct Size and Pipe Size and taken in a ring's bore, model text measured on its letters, a freeform answer naming the live material tool - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qp.md`](needs-checking/group-qp.md)

## Group QR - PROPOSE_LEVELS_FROM_POINT_CLOUD version 1: candidate levels from a linked point cloud - DRAFT until proved (2026-11-25)

**Its own file:** [`needs-checking/group-qr.md`](needs-checking/group-qr.md)

## Group QS - MOVE_ELEMENTS version 4: a family's own forms and lines moved in the Family Editor, a type still refused - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-qs.md`](needs-checking/group-qs.md)

## Group QU - REPORT_CURTAIN_ELEMENTS version 3: a curtain system read face by face, curtain walls word for word as before - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-qu.md`](needs-checking/group-qu.md)

## Group QW - the Delete box announced: a preview that deletes says the box is coming and what goes by category, and a box that closed by itself says TIMED OUT with the time it had - NOT RUN (2026-11-26)

**Its own file:** [`needs-checking/group-qw.md`](needs-checking/group-qw.md)

## Group QK - CREATE_CURTAIN_SYSTEM version 2: a curtain system on chosen mass faces - sloped, by number, all but some - never over a face already glazed - DRAFT until proved (2026-11-24)

**Its own file:** [`needs-checking/group-qk.md`](needs-checking/group-qk.md)

## Group QQ - the rest of the night of 2026-11-24 on Revit 2024: nine MEP and view-filter cards on Night Ducts 1124, and two arrangements owed - NOT RUN (2026-11-24)

**Its own file:** [`needs-checking/group-qq.md`](needs-checking/group-qq.md)

## Group QT - REPORT_ELEMENT_DEPENDENCIES version 2: every dimension in every view that a delete takes or cuts - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-qt.md`](needs-checking/group-qt.md)

## Group QV - a delete whose count is not the one the yes named stops before anything goes: `DELETE_ELEMENTS` version 4 - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-qv.md`](needs-checking/group-qv.md)

## Group QX - MEASURE_DISTANCE version 3 and MEASURE_AVAILABLE_FALL version 2: the two elements selected in Revit, or two ids typed - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-qx.md`](needs-checking/group-qx.md)

## Group QY - CHECK_MINIMUM_CLEARANCE version 5 (vertical clearance merged in), CHECK_SLEEVE_SIZE version 3 and PROPOSE_MEP_OPENINGS version 3 - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-qy.md`](needs-checking/group-qy.md)

## Group QZ - D-207's name rules: CHECK_FAMILY_STANDARDS v5 reads a name pattern as a * wildcard, CREATE_GRIDS v5 and CREATE_LEVELS v3 skip a name already taken and make the rest - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-qz.md`](needs-checking/group-qz.md)


## Group RA - REPORT_LEVEL_ELEVATIONS version 7, the one datum tool: CHECK_DATUMS_AGAINST_LINK merged in, copy-monitored levels and grids, a link placed twice refused until its copy is named - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-ra.md`](needs-checking/group-ra.md)

## Group RC - CREATE_SHEETS version 6: the copy job takes a bad copy back - a copy whose number or name Revit refuses is not kept, and is listed with Revit's words - PROVEN; still owed: the copy job's take-back, RC0 to RC5 (2026-11-26)

**Its own file:** [`needs-checking/group-rc.md`](needs-checking/group-rc.md)

## 2026-09-21 — STAGE 5 IS BUILT, and nothing has ever been downloaded from GitHub

**Its own file:** [`needs-checking/group-ac.md`](needs-checking/group-ac.md)

## 2026-09-22 — STAGE 7: UNINSTALL IS THE SAME WINDOW, and the dangerous part was not the deleting

**Its own file:** [`needs-checking/group-ad.md`](needs-checking/group-ad.md)

## 2026-09-22 — THE DOOR EXISTS NOW: `heron-install`

**Its own file:** [`needs-checking/group-ae.md`](needs-checking/group-ae.md)

## 2026-09-22 — ONE DOWNLOAD, BOTH DOORS, AND AN UPDATE CHECK THAT ONLY CHECKS

**Its own file:** [`needs-checking/group-af.md`](needs-checking/group-af.md)

## Group RB - no office's name built into Heron: starter materials with no default prefix, and two material refusals and the view-filter refusals with a neutral example - PROVEN; still owed: the prefix and the refusal wording, RB3 to RB5 (2026-11-26)

**Its own file:** [`needs-checking/group-rb.md`](needs-checking/group-rb.md)

## Group RD - four reports given an answer that can read empty: DESCRIBE_BLANK_PARAMETERS v2, REPORT_ELEMENT_DEPENDENCIES v3, REPORT_CONSTRAINTS v3, REPORT_LEVEL_ELEVATIONS v8 - DRAFT until proved (2026-11-26)

**Its own file:** [`needs-checking/group-rd.md`](needs-checking/group-rd.md)

## Group RE - Heron's slash commands in a real Claude Code chat: its MCP prompts listed under `/`, one run, its one-word argument passed (D-210 item 3) - on the owner's Windows PC, no Revit needed - BUILT, NOT SEEN IN A CHAT (2026-11-28)

**Its own file:** [`needs-checking/group-re.md`](needs-checking/group-re.md)

## Group RF - Heron's jobs as Claude Code skills, in a real chat on the owner's Windows PC (2026-11-28)

**Its own file:** [`needs-checking/group-rf.md`](needs-checking/group-rf.md)

## Group RG - Heron's plugin from its own marketplace: the first release that fills plugin-release, and an install on a clean Windows user (2026-11-28)

**Its own file:** [`needs-checking/group-rg.md`](needs-checking/group-rg.md)

## Group RH - the job methods rewritten on the owner's standard on 2026-11-28: the family method run stage by stage with him, and the two tool steps that wrote down they have never been run (2026-11-28)

**Its own file:** [`needs-checking/group-rh.md`](needs-checking/group-rh.md)

## Group RI - ADD_FAMILY_CONNECTOR version 10: the connector on the form's own face, no reference plane made for it - DRAFT until proved (2026-11-29)

**Its own file:** [`needs-checking/group-ri.md`](needs-checking/group-ri.md)

## Group RJ - CREATE_MEP_RUNS version 4 joins a run's ends to the connector it is drawn onto, and CONNECT_OPEN_ENDS by id with no selection step - DRAFT until proved (2026-12-01)

**Its own file:** [`needs-checking/group-rj.md`](needs-checking/group-rj.md)

## Group RK - three cards repaired after a fan coil unit build on Revit 2020: SET_FAMILY_TYPE_VALUES version 8, REPORT_CONNECTORS version 5, ADD_FAMILY_MODEL_TEXT version 4 - DRAFT until proved (2026-12-01)

**Its own file:** [`needs-checking/group-rk.md`](needs-checking/group-rk.md)

## Group RL - shorter replies from the doors: a card's constants and code tables named, one report printed once - one family build on the owner's PC (2026-12-01)

**Its own file:** [`needs-checking/group-rl.md`](needs-checking/group-rl.md)

## Group RM - ADD_FAMILY_CONNECTOR: sizeParameters left out for an electrical connector (2026-12-01)

**Its own file:** [`needs-checking/group-rm.md`](needs-checking/group-rm.md)

## Group RN - CONVERT_CAD_TO_DIRECTSHAPE version 2: each skip counted for its own reason, and no empty direct shape left - DRAFT until proved (2026-12-01)

**Its own file:** [`needs-checking/group-rn.md`](needs-checking/group-rn.md)

## Group RO - checks left owed by rows closed or answered in the 2026-12-01 tidy: a real chat's instructions, a camera view in a family, and six open questions from the duplicate merges (2026-12-01)

**Its own file:** [`needs-checking/group-ro.md`](needs-checking/group-ro.md)

## Group RP - a comma inside double quotes stays in one list item - the add-in's binder (2026-12-01)

**Its own file:** [`needs-checking/group-rp.md`](needs-checking/group-rp.md)

## Group RQ - a family's pictures: a scale fitted to the frame for thin edges, an elevation framed on its forms, and the side a 3D picture looks from - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-rq.md`](needs-checking/group-rq.md)

## Group RR - two new reads, REPORT_ROOM_LIMITS and REPORT_HVAC_ZONES - DRAFT until proved (2026-12-03)

**Its own file:** [`needs-checking/group-rr.md`](needs-checking/group-rr.md)

## Group RS - LIST_CAD_LAYER_NAMES and LIST_PAPER_SIZES: two new reads for questions that were handed a change - DRAFT until proved (2026-12-03)

**Its own file:** [`needs-checking/group-rs.md`](needs-checking/group-rs.md)

## Group RT - REPORT_DATUM_EXTENTS and REPORT_MATERIAL_USERS: two more reads for questions that were handed a change - DRAFT until proved (2026-12-03)

**Its own file:** [`needs-checking/group-rt.md`](needs-checking/group-rt.md)

## Group RU - a linked model's elements read by a card that opts in (`linked: read`), and refused by every card that does not - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-ru.md`](needs-checking/group-ru.md)

## Group RV - CREATE_FLOOR structural, CREATE_PLAN_VIEW structural plan, SET_MEP_INSULATION on fittings, accessories and flex: three PROVEN cards widened on the owner's word (#919) - DRAFT until run (2026-12-03)

**Its own file:** [`needs-checking/group-rv.md`](needs-checking/group-rv.md)

## Group RW - the door report's two facts, place-rooms' two repairs and room tags read as tags (issue #923) - DRAFT until proved (2026-12-03)

**Its own file:** [`needs-checking/group-rw.md`](needs-checking/group-rw.md)

## Group RX - MOVE_ANNOTATION version 4: a model element refused, naming MOVE_ELEMENTS - DRAFT until proved (2026-12-03)

**Its own file:** [`needs-checking/group-rx.md`](needs-checking/group-rx.md)

## Group RY - PLACE_FAMILY_INSTANCES version 9: a wall-hosted family refused in a project, naming PLACE_HOSTED_FAMILY - DRAFT until proved (2026-12-03)

**Its own file:** [`needs-checking/group-ry.md`](needs-checking/group-ry.md)

## Group RZ - three family cards changed on the owner's answers on issue #920: a dimension relabelled, a cut solid's volume, a view named by kind or id - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-rz.md`](needs-checking/group-rz.md)

## Group SA - open a model detached or with audit (ACTIVATE_DOCUMENT v4), and a list or key parameter written by its words with every refusal saying why (WRITE_ELEMENT_PARAMETERS v8) - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-sa.md`](needs-checking/group-sa.md)

## Group SB - LIST_PROJECT_PARAMETERS: a read for "what project parameters are in this model" - DRAFT until proved (2026-12-03)

**Its own file:** [`needs-checking/group-sb.md`](needs-checking/group-sb.md)

## Group SC - a device in the ceiling void counts in the room below: FILTER_ELEMENTS_IN_ROOM, CHECK_ROOM_MEP_COMPLETENESS and COUNT_BY_SPATIAL_CONTAINER - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-sc.md`](needs-checking/group-sc.md)

## Group SD - the which-Revit list names the project, a closed Revit stops the chat, try-once runs on the chat's lease, and four routing answers - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-sd.md`](needs-checking/group-sd.md)

## Group SF - D-228, how the add-in guards changes: a move takes the selection first, Revit's own deletions listed apart, Duplicate Types keeps this project's types, and the guard on a card's status - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-sf.md`](needs-checking/group-sf.md)

## Group SH - the installer's audit line - BUILT, NOT RUN ON WINDOWS (2026-12-03)

**Its own file:** [`needs-checking/group-sh.md`](needs-checking/group-sh.md)

## Group SI - a scope box on grids, levels and reference planes, a curtain system type read back, and the Model Dashboard's duplicate marks - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-si.md`](needs-checking/group-si.md)

## Group SG - the owner's answers of 2026-12-03 on #912 to #914 in code: two success notes out of `refused`, a refusal role, result units, agent proofs that watch every file and name their release, and proofs that cover the card's contract - BUILT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-sg.md`](needs-checking/group-sg.md)

## Group SJ - CHECK_MINIMUM_CLEARANCE version 6 and FIND_NEAREST_ELEMENTS version 3: a second set by ids, `against` - DRAFT until proved (2026-12-03)

**Its own file:** [`needs-checking/group-sj.md`](needs-checking/group-sj.md)

## Group SE - COUNT_BY_SPATIAL_CONTAINER names each element's room, and REPORT_FAMILY_FORMS' join line on a family with a real join - NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-se.md`](needs-checking/group-se.md)
## Group SK - CLOSE_TEST_MODEL: a test model Heron made in this chat closed without saving, only after Revit's own box - DRAFT, NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-sk.md`](needs-checking/group-sk.md)

## Group SL - result units, the second pass: lengths, areas, volumes and angles declared on more cards - RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-sl.md`](needs-checking/group-sl.md)

## Group SM - LINK_FILES' link read after Keep, the documents a rolled-back link leaves open, and the two elements SET_ELEMENT_LEVEL's delete box counted - NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-sm.md`](needs-checking/group-sm.md)

## Group SN - issue #935's four open rows: which round or hooked tie Revit takes, and which material read throws - NOT RUN IN REVIT (2026-12-03)

**Its own file:** [`needs-checking/group-sn.md`](needs-checking/group-sn.md)

## Group SO - a chat asking to sync with central, with Changes on and Publish off - NOT RUN IN REVIT (2026-12-04)

**Its own file:** [`needs-checking/group-so.md`](needs-checking/group-so.md)

## Group SP - REPORT_FAMILY_CONNECTORS version 3 prints a family connector's Pressure Drop and Loss Coefficient - BUILT, NOT RUN IN REVIT (2026-12-04)

**Its own file:** [`needs-checking/group-sp.md`](needs-checking/group-sp.md)

## Group SQ - an open that outlasts Heron's minute leaves a run record naming the dialog that stopped it - BUILT, NOT RUN IN REVIT (2026-12-09)

**Its own file:** [`needs-checking/group-sq.md`](needs-checking/group-sq.md)

## Group SR - CREATE_WORKSET_3D_VIEWS version 2 takes out a view Revit will not name and reports its workset once - BUILT, NOT RUN IN REVIT (2026-12-09)

**Its own file:** [`needs-checking/group-sr.md`](needs-checking/group-sr.md)

## Group SS - changes sent back-to-back while a Keep or Discard box is open: one box at a time - BUILT, NOT RUN IN REVIT (2026-12-09)

**Its own file:** [`needs-checking/group-ss.md`](needs-checking/group-ss.md)

## Group ST - ADD_FAMILY_CONNECTOR version 11 refuses, not throws, Revit's own refusal, two openings, an off-centre ring and a tie Revit will not make - BUILT, NOT RUN IN REVIT (2026-12-09)

**Its own file:** [`needs-checking/group-st.md`](needs-checking/group-st.md)

## Group SU - SET_ROUTING_PREFERENCE version 3 adds a rule and sets a rule's size range - PART A RUN IN REVIT 2024 (2026-12-11), DRAFT until signed

**Its own file:** [`needs-checking/group-su.md`](needs-checking/group-su.md)

## Group SV - LOCK_FORM_SKETCH_TO_PLANES version 2 locks a revolve's axis line to the plane it lies on - BUILT, NOT RUN IN REVIT (2026-12-12)

**Its own file:** [`needs-checking/group-sv.md`](needs-checking/group-sv.md)

## Group SW - CREATE_FAMILY_REFERENCE_LINE version 1 turns an elbow's end on a reference line, and CREATE_FAMILY_FORMS version 6 sketches on its planes - PROVEN ON REVIT 2024 (2026-12-12), Revit 2020 owed

**Its own file:** [`needs-checking/group-sw.md`](needs-checking/group-sw.md)

## Group SX - PLACE_FAMILY_INSTANCES version 10 nests a family on a reference line's own plane, and it turns with the line - PROVEN ON REVIT 2024 (2026-12-12), Revit 2020 owed

**Its own file:** [`needs-checking/group-sx.md`](needs-checking/group-sx.md)

## Group SY - FLEX_FAMILY version 5 says a labelled angle's mismatch in degrees - DRAFT, run owed on Revit 2024 and 2020

**Its own file:** [`needs-checking/group-sy.md`](needs-checking/group-sy.md)

## Group SZ - COPY_FILLED_REGION_TYPE version 1 copies a filled region type from an open project into the family in front - BUILT, NOT RUN IN REVIT (2026-12-15)

**Its own file:** [`needs-checking/group-sz.md`](needs-checking/group-sz.md)

## Group TC - electrical kinds in ADD_FAMILY_PARAMETERS, pattern colour names in SET_MATERIAL_PROPERTIES, and SAVE_DOCUMENT's no-undo line - BUILT, NOT RUN IN REVIT (2026-12-18)

**Its own file:** [`needs-checking/group-tc.md`](needs-checking/group-tc.md)

## Group TA - LINK_FAMILY_PARAMETER version 8 links what Revit allows and reports a read-only target as left out - BUILT, NOT RUN IN REVIT (2026-12-18)

**Its own file:** [`needs-checking/group-ta.md`](needs-checking/group-ta.md)

## Group TD - LABEL_FAMILY_DIMENSION version 5 and LABEL_FAMILY_RADIUS version 8 refuse a Duct Size or Pipe Size parameter by its kind's name, and whether Revit takes one on a dimension at all - BUILT, NOT RUN IN REVIT (2026-12-18)

**Its own file:** [`needs-checking/group-td.md`](needs-checking/group-td.md)

## Group TE - three small fixes from the gate valve build: a missing save folder, unique ids typed for FILTER_ELEMENTS_BY_ID, and `=` in connector links - PARTLY RUN ON REVIT 2024 AND 2020 (2026-12-19)

**Its own file:** [`needs-checking/group-te.md`](needs-checking/group-te.md)

## Group TG - ACTIVATE_DOCUMENT version 5 takes an open document's title and gives a reason on every road that ends not activated, and revit_show switches with the chat's pinned model closed - BUILT, NOT RUN IN REVIT (2026-12-18)

**Its own file:** [`needs-checking/group-tg.md`](needs-checking/group-tg.md)

## Group TH - CREATE_MEP_RUNS version 5 names the systems Revit removes as its joints merge them, and REPORT_CONNECTORS version 6 grades an electrical connector as one - BUILT, NOT RUN IN REVIT (2026-12-18)

**Its own file:** [`needs-checking/group-th.md`](needs-checking/group-th.md)

## Group TI - four fixes from the Victaulic coupling run: revit_change sends ACTIVATE_DOCUMENT to revit_show, FIT_MEP_JOINTS version 4 names the routing rule's part, SET_ROUTING_PREFERENCE version 4 warns of a part with no connectors, REPORT_ROUTING_PREFERENCES version 3 reads every type when nothing is selected - PARTLY RUN ON REVIT 2024 (2026-12-19 to 2026-12-21)

**Its own file:** [`needs-checking/group-ti.md`](needs-checking/group-ti.md)

## Group TJ - REPORT_FAMILY_PARAMETER_USE version 1 says what uses each family parameter and which drive nothing - PARTLY RUN ON REVIT 2024 (2026-12-19)

**Its own file:** [`needs-checking/group-tj.md`](needs-checking/group-tj.md)

## Group TB - EDIT_TEXT_VALUES version 11 renames a TAG's family through field Family - PARTLY RUN ON REVIT 2024 (2026-12-19 and 2026-12-27)

**Its own file:** [`needs-checking/group-tb.md`](needs-checking/group-tb.md)

## Group TM - RESHAPE_FLEX version 1 reshapes a flex duct or flex pipe in place, ends kept joined, with a smooth "make it flow" shape - BUILT, NOT RUN IN REVIT (2026-12-20)

**Its own file:** [`needs-checking/group-tm.md`](needs-checking/group-tm.md)

## Group TN - LINK_FAMILY_PARAMETER version 9 links a text note's or a label's Visible by id - BUILT, NOT RUN IN REVIT (2026-12-20)

**Its own file:** [`needs-checking/group-tn.md`](needs-checking/group-tn.md)

## Group TO - input traps and a filled region type list from the title block session: LIST_FILLED_REGION_TYPES, EDIT_REVISION, EDIT_TEXT_VALUES, SET_FAMILY_FORMULA, DUPLICATE_TYPE, CREATE_TEXT_NOTE - PARTLY RUN ON REVIT 2024 (2026-12-20 to 2026-12-27)

**Its own file:** [`needs-checking/group-to.md`](needs-checking/group-to.md)

## Group TP - DRAW_FAMILY_FILLED_REGION version 3 takes small arcs, WRITE_ELEMENT_PARAMETERS version 10 writes a colour - BUILT, NOT RUN IN REVIT (2026-12-20)

**Its own file:** [`needs-checking/group-tp.md`](needs-checking/group-tp.md)

## Group TQ - a tool made or fixed in a working copy is used at once from the local tools folder, "Save before unproven tools" starts OFF (D-248), and a status gates nothing (D-249) - BUILT, NOT RUN IN REVIT (2026-12-20)

**Its own file:** [`needs-checking/group-tq.md`](needs-checking/group-tq.md)

## Group TR - SET_DEFAULT_VIEW_TEMPLATE version 1 sets the view template a view type gives every new view - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-tr.md`](needs-checking/group-tr.md)

## Group TS - "Save before unproven tools" is taken out: no Settings row, and no run of any tool waits for a saved model (D-250) - BUILT, NOT RUN IN REVIT (2026-12-21)

**Its own file:** [`needs-checking/group-ts.md`](needs-checking/group-ts.md)

## Group TT - safety first: Heron's own buttons, boxes, undo words and reads in Revit, changed in the overnight check - BUILT, NOT RUN IN REVIT (2026-12-22)

**Its own file:** [`needs-checking/group-tt.md`](needs-checking/group-tt.md)

## Group TU - tools that could have lost work: files, whole-model settings and half-made changes - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-tu.md`](needs-checking/group-tu.md)

## Group TV - MEP tools: sizes, checks, connections, spaces and zones - BUILT, NOT RUN IN REVIT (2026-12-22)

**Its own file:** [`needs-checking/group-tv.md`](needs-checking/group-tv.md)

## Group TW - sheets, views, schedules, rooms and tags - BUILT, NOT RUN IN REVIT (2026-12-22)

**Its own file:** [`needs-checking/group-tw.md`](needs-checking/group-tw.md)

## Group TX - the family editor: an element named by its number, small arcs, and labels on a formula - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-tx.md`](needs-checking/group-tx.md)

## Group TY - exports, structure, models and reports - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-ty.md`](needs-checking/group-ty.md)

## Group TZ - nine new tools and Navisworks links - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-tz.md`](needs-checking/group-tz.md)

## Group UA - on the Windows PC: the guard, Setup, the plugin, Excel and the Companion page - BUILT, NOT RUN ON WINDOWS (2026-12-22)

**Its own file:** [`needs-checking/group-ua.md`](needs-checking/group-ua.md)

## Group UB - a dry run that deletes views, types or families leaves them in the model (D-252) - PARTLY RUN ON REVIT 2024 (2026-12-26 and 2026-12-27)

**Its own file:** [`needs-checking/group-ub.md`](needs-checking/group-ub.md)

## Group UC - everything the 2026-12-26 round changed that a real Revit must show, most dangerous first - PARTLY RUN ON REVIT 2024 (2026-12-26 and 2026-12-27)

**Its own file:** [`needs-checking/group-uc.md`](needs-checking/group-uc.md)

## Group UD - installing, updating and removing Heron with a real Setup - BUILT, NOT RUN (2026-12-26)

**Its own file:** [`needs-checking/group-ud.md`](needs-checking/group-ud.md)

## Group UE - what the last repairs of 2026-12-26 changed in Heron's replies, windows and tools - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-ue.md`](needs-checking/group-ue.md)

## Group UF - the wall, floor, room, opening and curtain wall tools of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-uf.md`](needs-checking/group-uf.md)

## Group UG - the view, filter, crop, reference mark, line and exploded view tools of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-ug.md`](needs-checking/group-ug.md)

## Group UH - the family tools of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-uh.md`](needs-checking/group-uh.md)

## Group UI - pipe sizes, values by id, the shared parameter file, default types, pipe fluids and fabrication services of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-ui.md`](needs-checking/group-ui.md)

## Group UJ - Create Similar and the two rebar tools of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-uj.md`](needs-checking/group-uj.md)

## Group UK - what a run on Revit 2024 found on 2026-12-27, repaired - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-uk.md`](needs-checking/group-uk.md)

## Group UL - drafting views and legends copied from another project or a file, once and whole - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-ul.md`](needs-checking/group-ul.md)

## Group UM - answers that did not say what happened, and a material swap that lost the core, repaired on 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-um.md`](needs-checking/group-um.md)

## Group UN - the heat map, and a tool told to use what an earlier one found, 2026-12-27 - PARTLY RUN on Revit 2024

**Its own file:** [`needs-checking/group-un.md`](needs-checking/group-un.md)

## Group UO - placing tools that changed a project they placed nothing in, and reports with no units, repaired on 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-uo.md`](needs-checking/group-uo.md)

## Group UR - refusals that say why, and counts that hold only what they say - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-ur.md`](needs-checking/group-ur.md)

## Group US - duct, pipe and tray sizes, two reads that stop in time, and a room that is not enclosed, repaired on 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Its own file:** [`needs-checking/group-us.md`](needs-checking/group-us.md)

## Group VB - dimensions, stacked tags, title blocks and view tools that do what they say, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vb.md`](needs-checking/group-vb.md)

## Group UT - moves, turns and refusals that are read back and say why, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-ut.md`](needs-checking/group-ut.md)

## Group VH - couplers, walls by face, keynotes, and refusals that read as refused, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vh.md`](needs-checking/group-vh.md)

## Group VD - exports that replace a file, copied tags, previews, and answers that say what was read, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vd.md`](needs-checking/group-vd.md)

## Group UU - what was not done is told as not done, with the real reason, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-uu.md`](needs-checking/group-uu.md)

## Group VC - lists that say which ones, and reasons that are told, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vc.md`](needs-checking/group-vc.md)

## Group UV - schedule filters by type, level and number, and answers that say what is so, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-uv.md`](needs-checking/group-uv.md)

## Group VF - an error from Revit is not proof that nothing moved, and eight smaller answers, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vf.md`](needs-checking/group-vf.md)

## Group VJ - refusals that give the reason, element numbers taken as ids, and spots on a beam that stands alone, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vj.md`](needs-checking/group-vj.md)

## Group UZ - a tool that refuses says REFUSED, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-uz.md`](needs-checking/group-uz.md)

## Group VL - rebar hooks at both ends, and round columns, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vl.md`](needs-checking/group-vl.md)

## Group VT - a hole and a sleeve sized for the slant, and copies that keep their system, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vt.md`](needs-checking/group-vt.md)

## Group UW - a picture of a family's parts shows only those parts, and a pick inside a link is named - BUILT, NOT RUN IN REVIT (2026-12-28)

**Its own file:** [`needs-checking/group-uw.md`](needs-checking/group-uw.md)

## Group VO - the ceiling under a valve, what a 3D view hides, and the level of a valve, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vo.md`](needs-checking/group-vo.md)

## Group VM - what uses a value is worked out again, and a refusal says what is known - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vm.md`](needs-checking/group-vm.md)

## Group VQ - a view filter on a size, a number, a level or a yes/no, and numbers that are there already - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vq.md`](needs-checking/group-vq.md)

## Group VN - a no that reads as a no, links that have a place, and a room's own height, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vn.md`](needs-checking/group-vn.md)

## Group VR - a door in the middle of a wall, open ends that are named, insulation that is no joint, a door from its point alone, a level for each piece, and a tag that prints nothing, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vr.md`](needs-checking/group-vr.md)

## Group VW - one name in Properties is one parameter, and a number that is taken is said in words, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vw.md`](needs-checking/group-vw.md)

## Group VZ - a 3D view's picture that shows the building, a room by its name or its number, a move that never takes the view for a link, a picture round a tag, and the words of a box that stopped a job, repaired on 2026-12-28 - NOT RUN

**Its own file:** [`needs-checking/group-vz.md`](needs-checking/group-vz.md)

## Group VV - a demolition taken back, an accessory at each point, metres for each size, and answers that open with what was asked, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vv.md`](needs-checking/group-vv.md)

## Group VK - a floor's outline that keeps its dimensions, hidden rooms, and answers that say why once, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vk.md`](needs-checking/group-vk.md)

## Group VS - tees and crosses on a main that is there, falls, circuits, and names as Properties shows them, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vs.md`](needs-checking/group-vs.md)

## Group UX - an accessory with side ports stands right or is refused, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-ux.md`](needs-checking/group-ux.md)

## Group UY - everyday tools say what they really did, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-uy.md`](needs-checking/group-uy.md)

## Group VP - which way it measured, open ends told, a square crop, a PDF for each sheet, and across a duct, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vp.md`](needs-checking/group-vp.md)

## Group VA - reports and sizes that were wrong, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-va.md`](needs-checking/group-va.md)

## Group VU - the whole offset, a dry run that is refused, line styles by the name you see, and a sheet that is not there, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vu.md`](needs-checking/group-vu.md)

## Group VX - a zone that needs a space, a storey that is not a slab, tags already in the middle, and a filter for a name to come, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vx.md`](needs-checking/group-vx.md)

## Group VY - one wall that will not take its new top, a cell joined to its neighbour, a duct with no face, and names that are said, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-vy.md`](needs-checking/group-vy.md)

## Group WA - bars in the slab, arms that fall to the drain, dimensions on the side asked, and answers that name what they found, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Its own file:** [`needs-checking/group-wa.md`](needs-checking/group-wa.md)
