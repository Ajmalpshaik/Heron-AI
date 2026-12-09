# Needs checking — Group BG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group BG - D-59's second batch: ten more reading tools look inside linked models when asked (2026-09-28)

**Tracked as GitHub issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Written at version 2 of each card (2026-09-28). Every proof on a live card here ran with `includeLinks` false (`linkDocs 0`), so none read a linked model, which is what this group exists to check. Moved on since: `filter-elements-by-type` v3, `select-by-insulation` v3, `select-by-material` v5, `list-grids` v4, `select-openings` v3 (all PROVEN, host-only). Retired on 2026-11-01 (commit d0d7ca68, #777): `select-by-family` into `select-by-parameter-value`, `select-by-level` and `select-without-level` into `filter-elements-by-category`. `select-by-mep-system` and `select-by-phase` are still version 2 (PROVEN 2026-10-18, host-only). Nothing is struck.

**The same shape as [Group BE](group-be.md), on ten more fragments** - `includeLinks` (absent means this model
only), `linksSearched` (linked FILES read) and `linkedMatches` (what was found there, as text). Nothing from a
link is selected or carried ([row 75](../FRAGMENT-ISSUES.md)); nested links are counted and not read, on the
owner's word of 2026-09-28. Why these ten, and what was decided: [row 5b-256](../FRAGMENT-ISSUES.md).

**All ten compile on all eight releases and none has been run.** Nine were `PROVEN` and went back to `DRAFT`
as version 2 ([D-30](../DECISIONS.md)); `select-openings` was already `DRAFT`.

**BE1 must pass first** - it is the add-in change that lets `includeLinks` be left out, and every row here
depends on it. The model is `Snowdon-scratch_ajmal.al`; the negative case for every row is a model with no
links, checked in Manage Links first.

| ID | Do this | Pass looks like |
|---|---|---|
| **BG1** | `filter-elements-by-type` with one host element selected as the exemplar, `includeLinks=true`. Pick a type the architectural link also uses | `elements` unchanged from the host-only run; the link's line reads `N of '<family> : <type>'`, N matching a schedule of that type opened in the link. A type the link does not use reads `0`. With a view on Revit 2020-2022: `Links NOT read` **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `filter-elements-by-type` moved on since this check was written. PROVEN 2026-11-26 with `includeLinks` false. |
| **BG2** | `select-by-family`, `familyName=Door`, `includeLinks=true` | `elements` and `matchedFamilies` unchanged; the link's line gives its count and the families it hit **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5 of `select-by-parameter-value`.** `select-by-family` (retired into `select-by-parameter-value`) moved on since this check was written. Run it with the live name. |
| **BG3** | `select-by-level`, a host level whose NAME the link also has, `categories=Walls`, `includeLinks=true` | `elements` unchanged; the link's line reads `N on a level named '<name>'`. **Negative:** a level name the link lacks gives `0` on that line **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-by-level` (retired into `filter-elements-by-category`) moved on since this check was written. Run it with the live name. |
| **BG4** | `select-by-mep-system`, `matchOn=type`, a system type an MEP link uses, `includeLinks=true` | `elements` unchanged; each link's `N of M match`. A link with no ducts or pipes reads `0 of 0` |
| **BG5** | `select-by-insulation`, `Ducts`, `wantInsulated=true`, `includeLinks=true` | `elements` unchanged; each link's insulated count, checked against the insulation schedule opened in that link **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `select-by-insulation` moved on since this check was written. PROVEN 2026-11-26 with `includeLinks` false. |
| **BG6** | `select-by-material` with a material that exists ONLY in the architectural link, `categories=Walls`, `includeLinks=true` | THE CASE THIS BATCH EXISTS FOR: the host findings say no material has that name, and the link's line gives its count. A link without it reads `no material called '<name>'` **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `select-by-material` moved on since this check was written. PROVEN 2026-11-26 with `includeLinks` false. |
| **BG7** | `list-grids`, `includeLinks=true` | The host grids as before, then each link's grids in the same letter-then-number order. Check one direction against the plan; on a link placed rotated, the direction must be the one seen in THIS model **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `list-grids` moved on since this check was written. PROVEN 2026-10-18 with `includeLinks` false. |
| **BG8** | `select-by-phase`, `createdPhaseName` a phase the link has, `categories=Walls`, `includeLinks=true` | `elements` unchanged; the link's count. **Negative:** a phase name only the host has - the link's line says it has no such phase and lists its own |
| **BG9** | `select-without-level`, `categories=Walls,Doors`, `includeLinks=true` | `elements` unchanged; each link's `N of M have no level` **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 7 of `filter-elements-by-category`.** `select-without-level` (retired into `filter-elements-by-category`) moved on since this check was written. Run it with the live name. |
| **BG10** | `select-openings`, `includeLinks=true`, then again with a plan view | `elements` and `byKind` unchanged; each link's openings per kind. With the view, fewer - the ones that plan draws. On Revit 2020-2022 with the view: `Links NOT read` **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `select-openings` moved on since this check was written. PROVEN 2026-11-02 with `includeLinks` false. |

**What cannot be answered here.** Every row needs a Revit. What was checked without one: the ten compile on
2020 to 2027, and every suite passes.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SELECT_OPENINGS` reads PROVEN on its card, at version 3 - its `proof` block is signed by Ajmal PS,
2026-11-02, on PHASES RAN AGAINST DIFFERENT DOCUMENTS: P1102 ARCH, P1102 Family - active was P1102 ARCH, Revit 2020,
session 59096. So where this page calls a card named here DRAFT, or says nothing has run in Revit, that was true when
it was written and is out of date as a statement about the card. Whether BG1 to BG10 were what that proof ran is NOT
sorted here: for the owner.

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

`Snowdon-scratch_ajmal.al` (a scratch copy), Revit 2024, BE1 passed first. Every card here is PROVEN on its host-only run, so `batch-prove` says ALREADY: run each row in the chat with `revit_read` - a read, nothing to Keep. Check in Manage Links that the link is Loaded, and in the 3D view used that it is visible.

- **Each row, twice:** the row's sentence *with* "**including linked models**" (e.g. *"select the walls of this type including linked models"*), then the same without it. **Pass:** the host answer (`elements` and its counts) **the same both times**, and with links a `linkedMatches` line per link as the row says. **Fail:** a linked element selected or carried, or the host answer changed.
- **The negative:** the same sentence in a model with no links (checked in Manage Links). **Pass:** no `linkedMatches` line, `linksSearched` 0.
- **Record** each link's line word for word in the row, beside what the link itself shows (its schedule, tab-picked element or plan dimension).

*Written 2026-12-09 (J10, a cloud session, no Revit; nothing was run).* Every card in this group is PROVEN host-only, so
`batch-prove` answers `ALREADY` and no job file can carry these rows: the linked half is read **in a chat**, by eye.
Nothing here changes the model. **Set up once:** Revit 2024, `Snowdon-scratch_ajmal.al` in front (six links - Manage
Links shows them all *Loaded*), Heron connected. **Negative model:** a Revit 2024 project with no links - `S1205 Blank`,
the link-free model `check-link-coordinates`' proof used on 2026-12-05 (check Manage Links is empty first). In every
answer read the binding note first: it must say `includeLinks` given and `true`, and `linksSearched` must be the number
of link FILES, not placements. **Fail, every row:** a host count that moves when links are added; anything from a link
selected in Revit; a link line on the link-free model that does not read *"Links asked for, NONE loaded"*.

- **BG1** - select one host door whose type the architectural link also uses, then type: *"Select every element of this
  type, including the links."* Pass: the link line reads *N of '<family> : <type>'*, N matching that type in a schedule
  opened in the link; a type the link does not use reads 0.
- **BG2** - type: *"Select elements whose family name contains Door, including the links."* Pass: host unchanged; the
  link line gives its count and the families it hit.
- **BG3** - type: *"Select the walls on Level 1, including the links."* Pass: the link line reads *N on a level named
  'Level 1'*. Negative: a level name only the host has gives 0 on that line.
- **BG4** - type: *"Select the ducts on system type Supply Air, including the links."* (a system type an MEP link uses).
  Pass: each link's *N of M match*; a link with no ducts or pipes reads *0 of 0*.
- **BG5** - type: *"Select the insulated ducts, including the links."* Pass: each link's insulated count matches a Duct
  Insulation Schedule opened in that link.
- **BG6** - find a wall material that is only in the architectural link (Manage > Materials in the link). Type:
  *"Select walls with material <that name>, including the links."* Pass: the host says no material has that name; the
  link line gives its count; a link without it reads *no material called '<name>'*.
- **BG7** - type: *"List the grids, including the linked models."* Pass: host grids as before, then each link's grids in
  the same order; one direction checked against the plan.
- **BG8** - type: *"Select walls created in phase <a phase the link has>, including the links."* Pass: the link's count.
  Negative: a phase only the host has - the link line says it has no such phase and lists its own.
- **BG9** - type: *"Select walls and doors that have no level, including the links."* Pass: each link's *N of M have no
  level*.
- **BG10** - type: *"Select the openings, including the links."* then again *"in the plan <a plan>"*. Pass: each link's
  openings per kind; with the view, fewer.
