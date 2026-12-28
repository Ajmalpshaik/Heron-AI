# Needs checking — Group TG

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TG - ACTIVATE_DOCUMENT version 5 takes an open document's title and gives a reason on every road that ends not activated, and revit_show switches with the chat's pinned model closed - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2024](https://github.com/Ajmalpshaik/Heron-AI/issues/2024) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2281](../fragment-issues/row-5b-2281.md). On Revit 2024 on 2026-12-17 a chat pinned to a project the
modeller had closed could not switch to a family file (*"No open model saved at <the closed project>"*), and
[`ACTIVATE_DOCUMENT`](../../brain/fragments/activate-document/fragment.yaml) given an open family's TITLE answered
*"There is no file at ..."* with `outcome: ANSWERED`. The fix: `revit_show` aims `ACTIVATE_DOCUMENT` at no model and
leaves the pin as it was (`SESSION_SWITCHES`); the card, version 5 (DRAFT), takes a title exactly one open document
has and sets `problem` on every road that ends not activated; and `revit_show` says `outcome: REFUSED` for a run
whose results are empty and whose card gave a reason. It compiles on Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-18) and `tests/test_show_switch.py` passes. **Nothing here has been
run in Revit.**

**Where:** **LOCAL - Ajmal PS's PC, in a Heron chat, with the add-in and server from this branch's merge.** Revit
2024 first, then Revit 2020 (the card claims 2020 to 2027; D-131). **Scratch files only, never a job model**,
under `%TEMP%\heron-work\tg`:
- *TG Project.rvt* - a new project from the metric template, saved.
- *TG Family A.rfa* and *TG Family B.rfa* - two new Generic Model families, saved, both CLOSED to start.
- For TG4: a copy of *TG Family A.rfa* in a subfolder `same`, so two files share one name.

The cases are in the card's [`tests/cases.yaml`](../../brain/fragments/activate-document/tests/cases.yaml), version 5's.

| ID | Do this | Pass looks like |
|---|---|---|
| **TG1** | **Fault 1, as seen - THE NEGATIVE FIRST.** Open *TG Project*, *"use this model"*. Close *TG Project* in Revit (leave Project1 or another model open). Ask *"What are the level elevations?"* | Refused *"No open model saved at ...TG Project.rvt"* - a read of one model is still held by the closed pin (Article 12a): the pin did not slide |
| **TG2** | Then, the pin still on the closed project: *"Open the family file <full path of TG Family A.rfa>"* | `outcome: ANSWERED`; *TG Family A* in front; the reply says the model this chat is pinned to is unchanged and that *"use this model"* moves it. Then ask the level elevations again - still refused naming *TG Project*. **FAIL:** refused naming *TG Project* on the switch |
| ~~**TG3**~~ | **Fault 2a, the title.** With *TG Family A* and *TG Family B* both open, *TG Family B* in front: *"Bring TG Family A to the front"* - `documentPath` the TITLE *TG Family A* | `outcome: ANSWERED`, `activated` true, *TG Family A* in front, and a finding that the value is the title of one open document saved at its path |
| **TG4** | **Negatives of the title.** (a) Open the copy in `same` as well, then ask by the title *TG Family A*. (b) A new unsaved project (*Project2*), then ask by the title *Project2*. (c) Ask by *No Such Family* | Each `outcome: REFUSED`, nothing brought forward, the window in front unchanged: (a) `problem` *ambiguous title* naming both paths; (b) *never saved*, telling to click its tab; (c) *no file* - *"... and no document open in this Revit has that title"*. **FAIL:** any of them `outcome: ANSWERED`, or (a) bringing either forward |
| ~~**TG5**~~ | **The path road is unchanged.** *TG Family B* behind; ask with its FULL PATH; then the path of the document already in front | `activated` true, brought forward; then *"already in front"*, nothing reopened - as version 4 |
| **TG6** | **Revit 2020** | TG1 to TG5 answer the same |

**Promotion waits on TG1 to TG5.** TG6 is wanted but does not hold it back. The owner signs (D-30); nobody else
may. Row 5b-2258 (issue #2005, a family already open that Revit did not bring forward) is NOT this group's: if
TG3 or TG5 meets it, write what `problem` and the findings said into that row.

### Seen in passing, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

Not a run of these rows. ACTIVATE_DOCUMENT by full path brought scratch models forward many times (TG5's road), and by the TITLE *rac_basic_sample_family* answered `activated` true with *"... is not a file; it is the title of one open document, saved at ..."* (TG3's road). **Finding:** opening a copy saved in an older Revit, Revit's upgrade question (*TaskDialog_Views_Related_To_Analytical_Changed*) was answered Cancel and the reply said `OUTCOME UNKNOWN` - yet the model DID open, and the next call found it in front. TG1 and TG2 need a model closed by hand.

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TG3 | **PASS** (main `60ce409fc`): by its title one open family is brought forward, and the finding says it is a title and gives its path | - |
| TG4 | **Part, PASS**, (b) and (c) (main `60ce409fc`): a never-saved project by its title REFUSED, *never saved*; no such title REFUSED | (a), two files of one title |
| TG5 | **PASS** (main `60ce409fc`): by full path brought forward; again *already in front - nothing was changed* | - |
