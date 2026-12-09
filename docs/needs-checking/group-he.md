# Needs checking — Group HE

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group HE - a new text note of several paragraphs, numbered, lettered or bulleted: `CREATE_TEXT_NOTE` version 2 (2026-10-17)

**Tracked as GitHub issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)).** Each owed item was read against the proof block on its card as `main` holds it, and against every other recorded run of that card in the register. Nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks. `CREATE_TEXT_NOTE` is version 2 and PROVEN (signed 2026-10-18, *Heron Safety 2024*, 21,569 elements, Revit 2024, session 63712) - the version this group names, so no item here is a re-run. Its proof ran one note, *HERON EM1*, with no list words given, kept once behind Keep or Discard ([Group EM](group-em.md) EM1), and a negative `listType Numbered` that made no note. That answers the positive half of HE7 and the negative half of HE4, and nothing in full. HE12 was struck already. **Still owed: HE1 to HE11 (the notes say which half is answered). Struck: none. Re-run on a new version: none.**

Found from [row 5b-520](../fragment-issues/section-5b-rows-501-525.md): `EDIT_TEXT_VALUES` version 4 learned to
keep a note's 1-2-3 numbering, but the tool that MAKES a note could still make only one paragraph with no
list - a chat's values arrive one per line, so a paragraph break could not even be typed. A GENERAL NOTES
block had to be made by hand. [Row 5b-930](../fragment-issues/section-5b-rows-926-950.md) has the finding.

**What changed.** [`CREATE_TEXT_NOTE`](../../brain/fragments/create-text-note/fragment.yaml) (FRG-VIEW-022, was
PROVEN, now DRAFT, version 2). `noteText` takes `\r` for a new paragraph (Enter), `\v` for a soft line break
(Shift+Enter) and `\\` for a backslash - the marks `EDIT_TEXT_VALUES` takes and `READ_ELEMENT_PARAMETERS`
shows. Two new inputs, both may be left out (`optional: true` with `absent:`, the mechanism from #545):
`listType` - None, Bullet, ArabicNumbers, LowerCaseLetters, UpperCaseLetters (or no list, bullets, numbers,
lowercase letters, uppercase letters), one for every paragraph or one per paragraph with commas between, the
last carrying on; left out, None. `listStartNumber` - the number the first numbered or lettered paragraph
takes; left out, 1. Refused before any note is made: a list word Revit has not got, more list words than
paragraphs, a start number that is not a whole number or is outside Revit's range, a start number on a note
with nothing numbered, and two different lists side by side (Autodesk's own rule: they would be one list).
Every paragraph's list is read back from the note; a note that reads back other than asked is in
`unverified`, never `created`. Two new outputs: `unverified` and `noteFormatting`. `EDIT_TEXT_VALUES` gains one declared sentence, *"turn this note into a numbered list"*, and no code: setting a list on a note that is already there is its version 5 mode `format` ([#586](https://github.com/Ajmalpshaik/Heron-AI/pull/586), Group FD).

**What is compiled, tested and not run.** Every fragment compiles on all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-17). Every Revit member was read off RevitAPI.xml and the
shipped RevitAPI.dll for each release. The fragment's own code was run in a cloud container against
stand-in types with the same member names - not Revit: 18 cases, every refusal above and every read-back
line, all as written in [`tests/cases.yaml`](../../brain/fragments/create-text-note/tests/cases.yaml); with
two refusals deleted, their two cases went red. That proves the logic, not Revit's answer. **Nothing has run
in Revit.** The add-in must be main's from #545 on, which binds `absent:`; an older one refuses the call for
the missing `listType`.

**A NEW SCRATCH PROJECT, never a working model and never any 4355-* model.** Revit 2020 first: a project
from the default metric template, saved as *Heron Note List Test.rvt*. Nothing drawn - the Level 1 floor
plan and the template's "2.5mm Arial" text type are all it needs; press the Default 3D View button once
so that `{3D}` exists for HE7. With `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null` on every line. Each `validate
--write` row is ROLLED BACK: look at the Level 1 plan after each anyway - no note may be left.

The client lines below are `python mcp/client/heron_bridge_client.py validate --in "Heron Note List Test"
--write ... create-text-note`, shortened to `validate ...`. Every one also needs `--set "view=FloorPlan:
Level 1" --set "at=0,0,0" --set "textTypeId=2.5mm Arial"` and the same three as `--negative-set`. Type the
marks in SINGLE quotes, so the shell leaves the backslashes alone.

| # | Run | Look for |
|---|---|---|
| **HE1** | `python tools/batch-prove.py tools/jobs/create-text-note-lists-2026-10-17.yaml` - a heading kept out of a numbered list against a bullet straight after a number | Positive: `created` 1, `noteFormatting` *"4 paragraph(s); read back 1 no list, 2-4 ArabicNumbers from 1"*. Negative: `created` null, `unverified` null, `refused` naming *paragraphs 1 and 2*, NO NOTE WAS MADE. **The D-30 pair for paragraphs and a list per paragraph** **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** The proof's cases are one paragraph with no list and a refused list word. Neither is the four-paragraph note with a heading kept out of a numbered list, nor the bullet-then-number refusal this item asks for. |
| **HE2** | *The kept run, once.* `heron_bridge_client.py try-once --in "Heron Note List Test" create-text-note` with HE1's positive values, then **Keep**. Double-click the note | On screen: GENERAL NOTES with no number, then 1. 2. 3.; *"FROM THIS DRAWING"* on its own line inside item 2 with no number of its own. In the text editor the list button shows Numbers on paragraphs 2-4 and none on 1. **The second route** - what nothing rolled back can show **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** The kept run on record (Group EM, EM1, Revit 2024, 2026-10-18) kept a one-paragraph note, *HERON EM1*, with no list - not HE1's four paragraphs. The numbering on screen and the editor's list button were never looked at. |
| **HE3** | `READ_ELEMENT_PARAMETERS` parameterName Text on HE2's kept note | `noteWording` shows the four paragraphs with `\r`, the `\v` inside paragraph 3, and the lists *1 no list, 2-4 ArabicNumbers* - the read tool agreeing with the make tool's own read-back **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** It reads HE2's kept note, which was never made. `READ_ELEMENT_PARAMETERS` is PROVEN at version 8 (2026-11-24, Revit 2024), but its proof read *Base Constraint* on six walls, not a text note. |
| **HE4** | One list for the whole note: `validate --set 'noteText=FIRST\rSECOND\rTHIRD' --set "listType=bullets" --set "listStartNumber=1" --negative-set 'noteText=FIRST\rSECOND\rTHIRD' --negative-set "listType=Numbered" --negative-set "listStartNumber=1"` | Positive: *"3 paragraph(s); read back 1-3 Bullet"*. Negative: `refused` names *'Numbered'* and the words Revit takes, nothing made **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** **Part answered - the negative half.** The proof's negative is this item's: `listType Numbered` refused naming *'Numbered'* and the words Revit takes, *NO NOTE WAS MADE* (Heron Safety 2024, Revit 2024, rolled back) - on two paragraphs, not the three written here. The positive (three bullets, read back *1-3 Bullet*) never ran. |
| **HE5** | A start number: `validate --set 'noteText=FIRST\rSECOND\rTHIRD' --set "listType=lowercase letters" --set "listStartNumber=3" --negative-set 'noteText=ONE PARAGRAPH' --negative-set "listType=Bullet" --negative-set "listStartNumber=5"` | Positive: *"1-3 LowerCaseLetters from 3"*. Negative: `refused` - *a bullet list ... has no number to start from*, nothing made **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** No recorded run of a start number, positive or negative. |
| **HE6** | *Revit's own range, an observation.* HE5's positive with `listStartNumber=100000`, then `0` | Each refused, nothing made; the refusal prints Revit's range *"(N to M)"* from GetMinimumListStartNumber and GetMaximumListStartNumber - **write both numbers down here**; nobody has read them off a running Revit **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** Nobody has read Revit's start-number range off a running Revit; the two numbers this item asks to write down are still unknown. |
| **HE7** | A version 1 caller: `validate --set "noteText=PROVIDE 300 CLEARANCE ABOVE"` and NO listType or listStartNumber; negative `--negative-set "view={3D}"` with the same text | Runs, never refused for a missing value; the binding note reads *listType not given - "None", the card's own default (optional)* and the same for listStartNumber, "1"; `created` 1, *"1 paragraph(s); read back 1 no list"* - version 1's note. Negative: *a text note is 2D annotation ...*, as version 1's proof **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** **Part answered - the positive half.** The proof's note was made with no `listType` and no `listStartNumber` given, bound as the card's own defaults *None* and *1*: `created` 1, *1 paragraph(s); read back 1 no list* (Heron Safety 2024, Revit 2024, 2026-10-18, kept once behind Keep or Discard, version 2 - the version this group names). The negative (`view={3D}` refused as 2D annotation) never ran on version 2: its unit case is in the card's `tests/cases.yaml`, which is not Revit. |
| **HE8** | Paragraph marks alone: `validate --set 'noteText=A\rB\r' --set "listType=numbers" --set "listStartNumber=1" --negative-set 'noteText=\r\v' --negative-set "listType=None" --negative-set "listStartNumber=1"` | Positive: *"2 paragraph(s); read back 1-2 ArabicNumbers from 1"* - the closing `\r` makes no empty third paragraph. Negative: *Revit rejects an empty note*, nothing made **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** No recorded run of paragraph marks alone, positive or negative. |
| **HE9** | *Autodesk's rule behind HE1's negative, by hand, an observation.* In Revit's own text editor, a new two-paragraph note: Bullets on paragraph 1, then Numbers on paragraph 2 | Write down what Revit does - both numbered, both bulleted, or one of each. The refusal rests on SetListType's remarks (*"a list type ... changed ... is propagated to all the paragraphs in that list"*); if Revit keeps one of each, the refusal is wrong and goes to row 5b-930 **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** An observation by hand in Revit's own text editor; nothing records it. |
| **HE10** | HE1, HE4, HE5 and HE7 on **Revit 2024** and **Revit 2027** | The same answers. Compiled for all eight releases here; what Revit DOES was measured on none **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** **Part answered, Revit 2024 only.** The version 2 proof ran on Revit 2024 and covers HE7's positive and a list-word refusal of HE4's kind (see those rows). HE1, HE5, the rest of HE4 and HE7's negative never ran on 2024, and nothing ran on 2027. |
| **HE11** | *Routing, on the owner's PC.* `heron_lookup` *"make a numbered note"*, *"put a bulleted note on the plan"*, *"turn this note into a numbered list"* | `CREATE_TEXT_NOTE` first for the first two, `EDIT_TEXT_VALUES` for the third (its mode format, #586). Measured in the cloud on the lexical and the trained backend, no re-ranker (row 5b-930); the re-ranked backends were not measured there. Also record what *"create a text note with a numbered list"* reaches: on lexical it went to `EDIT_TEXT_VALUES` because a DRAFT card loses PROVEN's tie-break *(2026-11-26: [D-201](../decisions/D-201.md) removed the re-ranker, so no re-ranked backend is owed; the PC ranks on `model`, which the cloud run above measured. Since [D-203](../decisions/D-203.md) the same day the PC ranks on `lexical`. The run on the PC stays owed.)* **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#985](https://github.com/Ajmalpshaik/Heron-AI/issues/985)) - STILL OWED.** A routing run on the owner's PC - the row says the cloud measurement stands and the PC's run stays owed. Nothing in this docs-only pass changes that. |
| ~~**HE12**~~ | The signature, on the owner's word only, after HE1 to HE10 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept create-text-note --by "Ajmal PS"`; then he says… |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `CREATE_TEXT_NOTE` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-18, on Heron Safety 2024 (21,569 elements), Revit 2024, session 63712. So where this page calls a card named
here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a statement
about the card. Whether HE1 to HE12 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written by J8 in a cloud session with no Revit - nothing here has been run.* Model: **Heron Note List Test**, a new scratch project from the default metric template, saved, with `{3D}` made once (Default 3D View button). Nothing drawn. Changes ON; Ask to Keep OFF except for HE2.

**HE1 and HE10 (Revit 2020, then 2027) - a batch,** the job file already on main (`create-text-note` version 2, the card's current version):

```bash
python tools/batch-prove.py tools/jobs/create-text-note-lists-2026-10-17.yaml --release 2020 --dry-run
python tools/batch-prove.py tools/jobs/create-text-note-lists-2026-10-17.yaml --release 2020 --session <pid>
python tools/batch-prove.py tools/jobs/create-text-note-lists-2026-10-17.yaml --release 2027 --session <pid>
```

On **Revit 2024** (the proof's release, so a batch says ALREADY) run HE1 by hand with HE1's values and `--out "%TEMP%/heron-work/j8/he1-2024.json"` - the line the dry run prints, with that `--out`.

**HE4, HE5, HE7, HE8 - by hand, rolled back.** Each is the `validate ...` line in its row above, run on Revit 2020 first, then (HE4, HE5, HE7) on 2024 and 2027 for HE10. Every line also takes `--session <pid> --set "view=FloorPlan: Level 1" --set "at=0,0,0" --set "textTypeId=2.5mm Arial"`, the same three as `--negative-set` (HE7's negative `view={3D}` replaces its `view`), `--out "%TEMP%/heron-work/j8/<row>-<release>.json"` and `< /dev/null`. Pass and fail are each row's *Look for*. After every line, look at Level 1: **no note may be left**.

**HE6 - an observation.** HE5's positive line with `listStartNumber=100000`, then with `0`. **Pass:** both refused, nothing made, the refusal prints *"(N to M)"* - write N and M on HE6. **Fail:** a note made.

**HE2 - the kept run (the card is PROVEN, so it goes through the chat, not `try-once`).** Ask to Keep ON, Level 1 open. Type in the chat:

> In Level 1 at 0,0 put a 2.5mm Arial text note with four paragraphs: GENERAL NOTES / ALL DIMENSIONS ARE IN MM / DO NOT SCALE, then a soft line break, FROM THIS DRAWING / SEE DETAIL A. No number on the first paragraph, the other three numbered 1 2 3.

Press **Keep**, then double-click the note. **Pass:** GENERAL NOTES with no number, then 1. 2. 3.; *FROM THIS DRAWING* on its own line inside item 2 with no number; the editor's list button shows Numbers on paragraphs 2-4 and none on 1. **Fail:** a number on the heading, a fourth number, or the soft break shown as a new numbered paragraph.

**HE3 - the read of HE2's note.** Select that note and type:

> read the Text of this note

**Pass:** `noteWording` shows four paragraphs with `\r`, the `\v` inside paragraph 3, and *1 no list, 2-4 ArabicNumbers*. **Fail:** any other list read back.

**HE9 - by hand only.** In Revit's own text editor make a two-paragraph note: Bullets on paragraph 1, then Numbers on paragraph 2. Write down what Revit shows - both numbered, both bulleted, or one of each. One of each means HE1's negative refusal is wrong (row 5b-930). Undo the note.

**HE11 - routing, on the PC.** In the chat type each, and ask only which tool it would use - run nothing:

> Using heron_lookup only, which tool answers "make a numbered note"? Then "put a bulleted note on the plan", "turn this note into a numbered list" and "create a text note with a numbered list".

**Pass:** `CREATE_TEXT_NOTE` first for the first two, `EDIT_TEXT_VALUES` for the third; write down what the fourth reaches.
