# Needs checking — Group TN

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TN - LINK_FAMILY_PARAMETER version 9 links a text note's or a label's Visible by id - BUILT, NOT RUN IN REVIT (2026-12-20)

**Tracked as GitHub issue [#2080](https://github.com/Ajmalpshaik/Heron-AI/issues/2080) since 2026-12-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2322](../fragment-issues/row-5b-2322.md). Version 8 refused a title block's text note by id
(`forms=3009`, `links=Visible=Scale_NTS`) as none of the kinds it links by id, though Revit's own Associate
Family Parameter button sits on that text's Visible row. [`link-family-parameter`](../../brain/fragments/link-family-parameter/fragment.yaml)
version 9 takes any `TextElement` by id - a text note, and a label - and changes no other check. Compiled on
this branch's machine; not run against Revit - everything below is owed, LOCAL, on Ajmal PS's PC. Put version 9
in use from this branch's worktree with `python brain/heron_local_tools.py use brain/fragments/link-family-parameter`
(D-248) - or run its command line - on the scratch families below only, never a working model. Since D-249 its
DRAFT status gates nothing: a kept change is asked Keep or Discard only while *Ask to Keep* is on, so a run meant
to leave nothing is a dry run (`--write` without `--apply`).

**Where:** Revit 2024. **Two scratch families only, never a job family, each closed without saving at the end:**

- **(A) a title block** - New Family, *Titleblocks*, *A3 metric*. Family Types: a Yes/No parameter
  **Scale_NTS** and a Length parameter **Border_Gap**. Place one **text note** "NTS" (any text type) and one
  **label** (Label tool, any sheet field, e.g. Sheet Number). Read both ids (Manage > IDs of Selection, or
  Heron's read tools).
- **(B) a generic model** - New Family, *Metric Generic Model*. A Yes/No parameter **Show_Note**; in the
  Ref. Level plan one **text note** and one **reference plane**.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**TN1**~~ | (A) `forms=<text note id>`, `links=Visible=Scale_NTS` | changed 1, matched 1; linkReport *"Text Note id N: Visible not linked -> Scale_NTS (reads Yes)"*. In the Family Editor the text's Visible row shows the associated-parameter mark and the button opens on Scale_NTS |
| ~~**TN2**~~ | (A) `forms=<label id>`, same links | changed 1; linkReport names it *"Label id N"*. **This is the owed measurement**: that Revit hands a label over as a `TextElement` that is not a `TextNote`. If it is refused as *"none of what this links by id"*, record the class the refusal implies and reopen row 5b-2322 |
| ~~**TN3**~~ | (A) both ids in one call, `links=Visible=Scale_NTS`, after TN1 and TN2 were kept | changed 0, alreadyLinked 2 |
| ~~**TN4**~~ | (A) `forms=<label id>`, `links=Visible=none` | changed 1, *"Visible Scale_NTS -> not linked"*; the value it read is kept |
| **TN5** | **Negative, kind:** (A) `forms=<text note id>`, `links=Visible=Border_Gap` | Refused naming both kinds - Border_Gap (Length) cannot drive Visible (Yes/No) - and Scale_NTS as one that could; nothing linked |
| **TN6** | **Negative, mixed ids:** (B) `forms=<text note id>,<reference plane id>`, `links=Visible=Show_Note` | Refused whole: the plane named as none of what this links by id, the sentence listing *"a text note, a label"*; the text note NOT linked |
| **TN7** | (B) `forms=<text note id>`, `links=Visible=Show_Note` | changed 1, *"Text Note id N"* - a text note in a model family's plan, not only in an annotation family. If Revit refuses the link here (*"Revit does not let "Visible" be linked"*), that is Revit's answer for a model family's text, recorded, not a failure of TN1 |
| ~~**TN8**~~ | **Second route.** Keep TN1 in (A), open a NEW scratch project, Load into Project from (A) without saving it, put it on a sheet, and toggle Scale_NTS in its Properties | The NTS text shows with Scale_NTS ticked and is gone with it clear. (The Family Editor still draws an element whose Visible is off, so the check is in a project.) Close both without saving |
| ~~**TN10**~~ | (A) **By category, not id:** `category=Label`, `system=all`, `links=Visible=Scale_NTS` | The label taken by the word *Label* (version 8 named a label with no category by its class, *Text Element*) - linked, or *already linked* after TN1-TN3; the text note NOT taken |
| **TN9** | **Revit 2020** (D-131) | TN1 to TN6 answer the same |

### Run 2026-12-20 night, Revit 2024 (session 4012) - scratch families only

Revit 2024 build 24.3.60.12, add-in 0.5.0.0; the card was LINK_FAMILY_PARAMETER version 9 from this branch's worktree
at 55699913e, run by the parent session. (A) a title block from *A3 metric.rft*: Yes/No Scale_NTS, Length Border_Gap
(type, Graphics), text note "NTS" id 2637 (Text: 8mm) on the sheet. **The template holds no label and no Heron tool
places one, so every label row waits for a label placed by hand.** (B) a generic model from *Metric Generic
Model.rft*: Yes/No Show_Note, text note "NOTE" id 2915 in the Ref. Level plan, reference plane "TN Plane" id 2916.
Nothing is struck: no row was run whole.

| Row | Result | What came back |
|---|---|---|
| TN1 | **PASS** | dry run, then `--apply`: changed 1, linkReport *"Text Note id 2637: Visible not linked -> Scale_NTS (reads Yes)"*, read back |
| TN2 | NOT RUN | no label in (A) |
| TN3 | **PASS, the text half only** | after TN1 was kept: changed 0, alreadyLinked 1; the label half waits for a label |
| TN4 | NOT RUN | needs a label |
| TN5 | **PASS** | refused: *"Border_Gap" (Length) cannot drive "Visible" (Yes/No) on Text Note id 2637 ... The ones that could drive it: Scale_NTS.* changed 0 |
| TN6 | **PASS** | `forms=2915,2916`: refused whole, "TN Plane" named as none of what this links by id, the list naming *"a text note, a label"*; changed 0 |
| TN7 | **REVIT REFUSES - recorded, as the row allows** | *"No parameter called "Visible" on Text Note id 2915. What can be linked there: ."* A model family's text note has no Visible. The empty list after the colon was a wording defect: fixed after this run - the sentence now says *"Nothing on it can be linked to a family parameter."* (tests/cases.yaml, TN7). **Owed: TN7 again on the fixed card**, for the new sentence |
| TN8 | NOT RUN | the load-into-project route was not run that night |
| TN9 | NOT RUN | no Revit 2020 on hand |
| TN10 | NOT RUN | needs a label |

### Re-run 2026-12-20 night, Revit 2024 (session 4012) - TN7 on the fixed sentence

The card from this branch's worktree at 25693834f, run by the parent session on (B) GM Scratch, text note id 2915,
`links=Visible=Show_Note`, rolled back: changed 0, refused *"Nothing was changed. No parameter called "Visible" on
Text Note id 2915. Nothing on it can be linked to a family parameter."* **TN7: Revit refuses (a model family's text
note has no Visible), as the row allows; the wording PASSES** - no empty list after a colon. The rows still owed are
unchanged: TN2, the label half of TN3, TN4, TN10 (a label placed by hand), TN8, TN9.

### Later run on Revit 2024, 2026-12-27 (seventh batch)

Main `3d712269f`, `LINK_FAMILY_PARAMETER` version 9 on a copy of an Autodesk title block. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TN1 | **PASS** again, on the title block | - |
| TN2 | **PASS.** A label was taken by its id | - |
| TN3 | **PASS**, the label half too | - |
| TN4 | **PASS** | - |
| TN8 | **PASS.** On a sheet, with two pictures: the Yes/No is on the instance, and the labels and one text note go when it is clear; the notes not linked stay | - |
| TN10 | **PASS.** 10 labels taken by the word *Label*, and none of the 6 text notes | - |
