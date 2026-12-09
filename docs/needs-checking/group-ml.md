# Needs checking — Group ML

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group ML - Modify > Justification, Annotate > Tread Number and Manage > Project Parameters > Remove - set and read where beams and braces sit on their line, place tread or riser numbers on a stair run, and remove a project parameter: `SET_FRAMING_JUSTIFICATION`, `REPORT_FRAMING_JUSTIFICATION`, `PLACE_STAIR_TREAD_NUMBERS`, `REMOVE_PROJECT_PARAMETER` (2026-11-02)

**Tracked as GitHub issue [#998](https://github.com/Ajmalpshaik/Heron-AI/issues/998) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for as three gaps on Revit's ribbon: *"beam / brace justification - set and read the structural framing
yz-justification, y/z offsets and start/end level offsets"*, *"stair tread/riser numbers - place tread or riser
numbers on a stair run in a view"* and *"remove a project parameter - Manage > Project Parameters > Remove"*. No
card did any of them: a grep of every fragment's C# that day for `YZ_JUSTIFICATION`, the `*_OFFSET_VALUE`
parameters and `STRUCTURAL_BEAM_END0_ELEVATION` found only `COPY_ELEMENTS` (which reads the level offsets to copy
a beam), for `NumberSystem` none, and for `BindingMap` `Remove` none. `brain/heron_retrieve.py` (Revit 2024, a
scratch store) sent *"set beam justification to top"* to `PLACE_BEAM_REBAR`, *"add tread numbers to the stair"* to
`CREATE_STAIRS` and *"remove the project parameter Fire Rating"* to `WRITE_ELEMENT_PARAMETERS`.
heron-duplicate-checker's method (`heron_duplicates.look`: 0 already here for each) found look-alikes only:
`SET_FRAMING_END_EXTENSION` (end extension and join cutback - left out here, as asked), `SET_MEP_JUSTIFICATION`
(ducts and pipes), `READ_ELEMENT_PARAMETERS` and `WRITE_ELEMENT_PARAMETERS` (one parameter named exactly),
`TAG_ELEMENTS_IN_VIEW` (tags, not tread numbers), and `ADD_PROJECT_PARAMETER`,
`TRANSFER_PROJECT_PARAMETERS_BETWEEN_DOCUMENTS` and `DELETE_FAMILY_PARAMETERS` (bind, copy, or delete in a
family - none removes a project parameter). So four new cards: the request's *"set and read"* is a write and a
read, because a question never reaches a write ([D-86](../DECISIONS.md)).

| What | Where | What it does |
|---|---|---|
| `SET_FRAMING_JUSTIFICATION` (MODIFY) | [`brain/fragments/set-framing-justification`](../../brain/fragments/set-framing-justification/fragment.yaml) | On the beams and braces handed in: yz Justification uniform or independent, y Justification origin / left / center / right, z Justification origin / top / center / bottom, y and z Offset Value in millimetres - on a Uniform member the one value, on an Independent one its Start, End or both (`whichEnd`, left out both; start or end on a Uniform member refused, naming `yzJustification independent`) - and Start / End Level Offset. Each value left out is left as it is; at least one must be given. yz is set first and regenerated, because it decides which settings apply. **Every choice is checked against the word Revit shows** after it is written: the numbers (Uniform 0, Independent 1; y Left 0, Center 1, Origin 2, Right 3; z Top 0, Center 1, Origin 2, Bottom 3) are not on any page read here, and a different word of the same choice puts the old value back and refuses ([row 5b-1445](../fragment-issues/section-5b-rows-1426-1450.md)). Every value is read back after one regeneration, before and after in the answer. Extension and join cutback are never touched |
| `REPORT_FRAMING_JUSTIFICATION` (READ) | [`brain/fragments/report-framing-justification`](../../brain/fragments/report-framing-justification/fragment.yaml) | One line per beam or brace: yz Justification, then its y and z Justification and Offset Value (Start and End of each when Independent), then Start and End Level Offset - each choice in Revit's own word (`AsValueString`), lengths in millimetres, a parameter it does not carry as *absent*. Anything not structural framing is named in `notFraming` |
| `PLACE_STAIR_TREAD_NUMBERS` (MODIFY) | [`brain/fragments/place-stair-tread-numbers`](../../brain/fragments/place-stair-tread-numbers/fragment.yaml) | One NumberSystem per stair run in one plan, elevation or section (left out, the active view) - the runs handed in, or every run of a stair handed in; a sketch-based stair, a non-stair and a 3D view or sheet refused by name; a run already numbered in that view left alone and named. Each run inside a SubTransaction of its own. `numbers` tread (default) or riser, set by Revit's own word in Tag Type ([row 5b-1446](../fragment-issues/section-5b-rows-1426-1450.md)); `reference` left / center / right / left or right quarter (default center), `justify` front / center / back and `displayRule` all / odd / even / start and end (left out, Revit's own). `startNumber`: the numbers' own Start Number where Revit 2027 gives one that can be set, otherwise the stair's *Tread/Riser Start Number*, which numbers that stair in every view - the report says which. A multistorey stair is placed on the level the plan is cut on when it is one of its placement levels, or on its only one; otherwise refused naming the levels. Each set read back on its run in that view |
| `REMOVE_PROJECT_PARAMETER` (**ADMIN**) | [`brain/fragments/remove-project-parameter`](../../brain/fragments/remove-project-parameter/fragment.yaml) | One project parameter by its exact name. **Only with `confirm` repeating the name** (Article 7, as `DELETE_REVISION_NUMBERING_SEQUENCE` and `DELETE_REVISION` take it); without it, nothing is removed and the answer counts what would go - the elements in its bound categories holding a value (`valuesLost`), the categories, the schedules that show it and the view filters that use it (`alsoAffected`). No match, a match only in other capitals, and two parameters of one name are refused with the names there are; a family is refused, naming `DELETE_FAMILY_PARAMETERS`. A parameter that is not shared is deleted with `Document.Delete`, which takes its binding, and what else Revit deleted is counted; a **shared** parameter's binding is removed with `BindingMap.Remove` and its definition kept, because a loaded family may carry it ([row 5b-1447](../fragment-issues/section-5b-rows-1426-1450.md)). Read back: gone from the bindings, or not counted as removed |

**Why ADMIN, when every element delete in the library is MODIFY.** `DELETE_FAMILY_PARAMETERS`' card gives the
library's rule - MODIFY for a change inside the document, *"and ADMIN is project setup"* - and
[D-106](../decisions/D-106.md) names what ADMIN guards: *"changes to how the project is set up: a project or global
parameter"*. `ADD_PROJECT_PARAMETER` and `TRANSFER_PROJECT_PARAMETERS_BETWEEN_DOCUMENTS`, the two cards that bind
one, are both ADMIN. Taking a binding away is the same change backwards and loses data, so it sits behind the same
Admin switch - and the switch never says yes on the owner's behalf, so `confirm` carries Article 7 as well. No
batch and no `try-once` sends an ADMIN card; it is proved by name, ML6.

**What is done and what is not.** All four compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-02, a Linux container). Every Revit member was read off the shipped
assemblies of all eight with `tools/api-surface --members`, named in each card's `compatibility-note`;
`StructuralFramingUtils` has no justification member on any release (its ten methods are end joins, end
references and `FlipEnds`), so the parameters are the API; `BuiltInParameter.NUMBER_SYSTEM_START_NUMBER` is 2027
only and is looked up by name at run time. **Nothing here has run in Revit.** All four are DRAFT. **Only Revit can
settle**, and ML2 to ML6 record: the numbers behind each justification choice (row 5b-1445); which Tag Type number
means Riser, and whether Revit 2027 numbers from the numbers' own Start Number or the stair's (row 5b-1446);
whether `NumberSystem.Create` takes a section view; and what `Document.Delete` of a parameter that is not shared
does to the schedule column that showed it (row 5b-1447).

**Routing.** Measured through `heron_retrieve.find` on fresh scratch `HERON_KNOWLEDGE` stores of the tree at `987161b` and of this change (`model` backend, re-ranker absent; no Revit filter, 2020 and 2024; with and without the host's question flag, ceiling EXECUTE), over every declared utterance, identity and routing-table sentence of every live card and 16 probes (5,084 sentences before, 5,095 after). Every sentence the four cards declare reaches its card by identity. Without the flag, no declared or claimed sentence of another card moved but *"set the justification"*, which `SET_MEP_JUSTIFICATION`'s table claims and which went from `MANAGE_SHEET_SETS` to `REPORT_FRAMING_JUSTIFICATION`; with the flag, twenty-six moved between cards under the question ceiling, recorded and not tuned. The first draft took `SET_MEP_JUSTIFICATION`'s *"set the justification on these ducts"* and three *remove* sentences on the keyword route, and the probe *"what is the z justification of this beam"* reached the write; rewording the two identities and purposes, and building the read the request asked for, fixed all of them ([row 5b-1444](../fragment-issues/section-5b-rows-1426-1450.md), FIXED). Two stair questions nobody has said still reach the tread number write without the flag, as they reached `CREATE_STAIRS` before; *"what project parameters are in this model"* still reaches `TRANSFER_PROJECT_PARAMETERS_BETWEEN_DOCUMENTS` without it, unchanged ([row 5b-1448](../fragment-issues/section-5b-rows-1426-1450.md), OPEN). `tools/check-routing.py` on a scratch store: exit 0, no question answered by a write, the same routing-table sentences unreached; `tests/test_routing_phrases.py` fails exactly its known seven.

**The models.** Three scratch projects on Revit 2024, saved under `%TEMP%\heron-work`, never a working model:
**`framing-ml`** from the default structural template - on Level 2 a steel beam B1 between two structural columns
at Revit's defaults, a beam B2 set to yz Justification Independent by hand, and a structural column C1;
**`stairs-ml`** from the metric architectural template - a component stair S1 of one straight run from Level 1 to
Level 2 with its railings, and a U-shaped stair S2 of two runs, nothing numbered; and **`params-ml`** from the
metric architectural template - four basic walls on Level 1, two text instance project parameters on Walls,
`HERON_ML_TEMP` (shared, from a scratch shared parameter file under `%TEMP%\heron-work`) with "a" typed on two
walls and `HERON_ML_KEEP` (not shared) with "a" on three, and a wall schedule "ML Walls" with a `HERON_ML_KEEP`
column. Every write here is ROLLED BACK unless the modeller keeps it. The job file is
[`tools/jobs/framing-justification-tread-numbers-ml-2026-11-02.yaml`](../../tools/jobs/framing-justification-tread-numbers-ml-2026-11-02.yaml)
(`--dry-run` reads it back and sends nothing; the ADMIN card is not in it). Every line below with
`HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **ML1** | *Arrange.* Make `framing-ml`, `stairs-ml` and `params-ml` as above, write every id down with Manage > IDs of Selection into the job file in place of its placeholders, and save each. Changes on at the ribbon; Admin on only for ML6 | B1's Properties: yz Justification Uniform, y Center, z Top, offsets 0; S1 with no numbers in Level 1; Manage > Project Parameters listing both parameters |
| **ML2** | *Justification - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's first job, `--write`, rolled back | Negative, column C1: changed 0, *"not structural framing ..."*, nothing changed. Positive, B1 `zJustification bottom`: changed 1, *"z Justification: Top -> Bottom, read back"*. **RECORD the word Revit shows** - a refusal *"Revit shows '...' for the number Heron took to mean bottom"* means the card's numbers are corrected before any proof (row 5b-1445) |
| **ML3** | *Justification by hand with `validate --write`, rolled back, and the read.* B1 with `yzJustification independent`, `whichEnd start`, `zOffsetMm -100`; B1 with `startLevelOffsetMm 300` and `endLevelOffsetMm 300`; B1 with `zJustification bottom` and `whichEnd start` (Uniform); every value left out; `yJustification` each of origin, left, center, right on B2 with `whichEnd end`. Then the job file's second job (the read), and the read on B2 | Independent then Start z Offset -100 mm, read back; both level offsets 300 mm; the Uniform start refused naming `yzJustification independent`; nothing given refused. **RECORD the four y words Revit shows.** The read's lines match Properties word for word, B2's with Start and End values |
| **ML4** | *Tread numbers - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's third job, `--write`, rolled back | Negative, S1's railing: placed 0, *"not a stair or a stair run"*, no numbers. Positive, S1's run in Level 1: placed 1, *"Tread numbers placed in 'Level 1' ..."*, the numbers visible on S1 and nowhere else |
| **ML5** | *Tread numbers by hand with `validate --write`, rolled back.* S2 (the stair) with `numbers riser`, `reference left`, `displayRule odd`; S1's run with `startNumber 5`, on 2024 and on 2027; S1's run in a section through it; S1's run in `{3D}`; S1's run after ML4's positive was KEPT once with `try-once` in a scratch copy; a multistorey copy of S1 (Modify > Multistory Stairs > Connect Levels, Level 3) in Level 1 and in Level 2 | Two runs numbered as risers, odd only, on the left - **RECORD the Tag Type words** if refused (row 5b-1446); the start at 5 on both releases - **RECORD on 2027 which start Revit used** and whether the stair's own value changed; the section placed or Revit's refusal recorded; 3D refused by name; the kept run *already numbered ... left alone*; the multistorey stair numbered on the level the plan cuts **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903)) - the card moved, the item did not:** `PLACE_STAIR_TREAD_NUMBERS` is PROVEN version 1 now (signed on his word, commit 06068f9c, 2026-11-16; proof Revit 2024, *rig*, session 8292, one run numbered, a negative with Railings). The Revit 2027 start number, a section and `{3D}`, and the multistorey copy are not in that proof - still owed. |
| **ML6** | *Remove a project parameter - ADMIN, by name, THE NEGATIVE FIRST.* With Admin and Changes on: `validate --in "params-ml" --allow-publish --write --set "parameterName=HERON_ML_KEEP" --set "confirm=HERON_ML_KEEP" --negative-set "parameterName=HERON_ML_KEEP" --negative-set "confirm=HERON_ML_TEMP" remove-project-parameter` (the fragment name goes last, after `--in`); then by hand, rolled back, `HERON_ML_TEMP` confirmed, `heron_ml_keep`, `No Such Parameter`, and any name in a family | Negative: removed false, valuesLost 3, alsoAffected the schedule, *"... NOTHING WAS REMOVED."*, both parameters still listed with every value. Positive: removed true, valuesLost 3, *"... deleted from the project with its binding ... Read back: no longer a project parameter."* **RECORD what happened to the "ML Walls" column** (row 5b-1447). The shared one: binding removed, definition kept; the capitals and unknown names refused with the names there are; the family refused naming `DELETE_FAMILY_PARAMETERS` |
| **ML7** | *The second route.* Modify > Justification on B1, Annotate > Tread Number on S1's run in Level 1, and Manage > Project Parameters > Remove on `HERON_ML_KEEP`, by hand on copies of the same saved files | The same section, the same numbers in the same place, the same list and schedule; one Ctrl+Z takes each run back as one entry |

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

Revit 2024 (ML5's start number also on 2027), the saved scratch projects `framing-ml` and `stairs-ml` from ML1, B1, B2, C1, S1 and S2's ids as ML1 wrote them into [`framing-justification-tread-numbers-ml-2026-11-02.yaml`](../../tools/jobs/framing-justification-tread-numbers-ml-2026-11-02.yaml). The cards are PROVEN, so `batch-prove` says ALREADY - run these in the chat.

1. **ML2** - select column C1, *"set this beam's z justification to bottom"*. **Pass:** changed 0, *"not structural framing"*. Then B1, the same sentence. **Look at:** Properties > z Justification. **Pass:** changed 1, *"Top -> Bottom, read back"*. **Record the word Revit shows.** **Discard**.
2. **ML3** - on B1, one at a time, **Discard** after each: *"set yz justification independent, start end, z offset -100"*; *"set start and end level offset 300"*; *"set z justification bottom at the start end"* (**Pass:** refused, naming yz independent). On B2 *"set y justification origin / left / center / right at the end"* - **Record the four y words Revit shows** in Properties. Then *"report the justification of these beams"* on B1 and B2 - **Pass:** the lines match Properties word for word.
3. **ML5** - in `stairs-ml`: S2 *"number this stair's risers, reference left, odd only"*; S1's run *"place tread numbers starting at 5"* on 2024 **and** on 2027 (**Record** which start 2027 used and whether the stair's own value changed); S1's run in a section through it (**Record** placed or Revit's refusal); in `{3D}` (**Pass:** refused by name); a multistorey copy (Connect Levels to Level 3) in Level 1 and Level 2. **Discard** after each. **Fail:** numbers on the wrong side, or a 3D view accepted.

Written by J13 in a cloud session with no Revit; nothing here has run. `set-framing-justification` and `report-framing-justification` are PROVEN at version 1 on Revit 2020; `place-stair-tread-numbers` and `remove-project-parameter` (ADMIN) on Revit 2024. Models: `framing-ml`, `stairs-ml`, `params-ml`, Revit 2024. Commands from the Heron folder in Git Bash, `--session <pid>` added when two Revits are open; each `--write` run is rolled back. `<B1>`, `<B2>`, `<S1 run>` and the like are the ids ML1 writes down (OWNER).

- **ML1** - make the three projects as the row says, write every id down (Manage > IDs of Selection), and type B1's and C1's ids over the four `FILL IN` values in `tools/jobs/j13-ml-framing-ml-revit2024-2026-12-09.yaml`. Save each. Pass: B1's Properties read yz Justification Uniform, y Center, z Top, offsets 0.
- **ML2** - a job file: `python tools/batch-prove.py tools/jobs/j13-ml-framing-ml-revit2024-2026-12-09.yaml --release 2024 --session <pid>` (its first job). Record the word Revit shows for bottom.
- **ML3** - on `framing-ml`, rolled back; `B=(--setup filter-elements-by-id --setup-set elementIds=<B1> --negative-setup-set elementIds=<C1>)` pasted first:
  - `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate set-framing-justification --write --keep-chain "${B[@]}" --set yzJustification=independent --set whichEnd=start --set zOffsetMm=-100 --negative-set yzJustification=independent --negative-set whichEnd=start --negative-set zOffsetMm=-100 < /dev/null` - pass: Independent, then Start z Offset -100 mm read back.
  - `... --set startLevelOffsetMm=300 --set endLevelOffsetMm=300` (both legs) - pass: both offsets 300 mm.
  - `... --set zJustification=bottom --set whichEnd=start` (both legs) - pass: refused, naming `yzJustification independent`.
  - `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate set-framing-justification --write --keep-chain "${B[@]}" < /dev/null` - nothing given; pass: refused.
  - On B2 (`elementIds=<B2>`), `whichEnd=end` with `yJustification` each of origin, left, center, right - write down the four words Revit shows.
  - The read is the second job of the same job file; then read B2 in the chat: select B2, *What is the justification of this beam?* Pass: the words match Properties, with Start and End values.
- **ML4** - the D-30 pair on 2024 is already in the card's proof (`proof.positive_case` and `negative_case`, 2026-11-16, `built_on` 2024). Nothing to run for the pair.
- **ML5** - on `stairs-ml`, rolled back, `T=(--setup filter-elements-by-id --setup-set elementIds=<S1 run> --negative-setup-set elementIds=<S1 railing>)`:
  - `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate place-stair-tread-numbers --write --keep-chain --setup filter-elements-by-id --setup-set elementIds=<S2> --negative-setup-set elementIds=<S1 railing> --set "view=Level 1" --set numbers=riser --set reference=left --set displayRule=odd --negative-set "view=Level 1" < /dev/null` - pass: two runs numbered as risers, odd only, on the left. If refused, write down the Tag Type words.
  - `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate place-stair-tread-numbers --write --keep-chain "${T[@]}" --set "view=Level 1" --set startNumber=5 --negative-set "view=Level 1" < /dev/null` - on 2024, then on 2027: pass: the numbers start at 5. On 2027 write down which start Revit used and whether the stair's own value changed.
  - The same with `view=<a section through S1>` (OWNER: the section's name) - write down placed or Revit's refusal; with `view={3D}` - pass: refused by name.
  - Kept once in the chat on a scratch copy (select S1's run, *Add tread numbers to this stair run in Level 1*, **Keep**), then the `T` line again - pass: *already numbered ... left alone*.
  - A multistorey copy of S1 (Modify > Multistory Stairs > Connect Levels, Level 3): the `T` line with its run id, in `view=Level 1` and in `view=Level 2` - pass: numbered on the level the plan cuts.
- **ML6** - ADMIN: use session J3's lines below. The row's own command, fragment name first, is refused by the client (*"Which fragment?"*, J3, 2026-12-09).
- **ML7** - by hand on copies of the saved files: Modify > Justification on B1, Annotate > Tread Number on S1's run in Level 1, Manage > Project Parameters > Remove on `HERON_ML_KEEP`. Pass: the same section, numbers and list as Heron gave, and one Ctrl+Z takes each back as one entry. Fail: any difference.

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #907, row 5b-1447.
`REMOVE_PROJECT_PARAMETER` is PROVEN at version 1 (2026-12-05, *S1205 Blank*, Revit 2024) on other cases, and it
is ADMIN, so no batch sends it. Revit 2024, *params-ml* - the saved scratch project of "The models" above
(`HERON_ML_TEMP` shared, `HERON_ML_KEEP` not shared, schedule *ML Walls* with a `HERON_ML_KEEP` column).
Changes ON, and Admin ON in Heron's Settings for ML6 only - the owner turns it on. `$env:HERON_CLIENT_ID="heron-pc"`.

- **ML6 - the D-30 pair, negative first.** In PowerShell in the Heron folder:
  `python mcp/client/heron_bridge_client.py validate --in "params-ml" --out "%TEMP%\heron-work\j3\ml6.json" --allow-publish --write --set "parameterName=HERON_ML_KEEP" --set "confirm=HERON_ML_KEEP" --negative-set "parameterName=HERON_ML_KEEP" --negative-set "confirm=HERON_ML_TEMP" remove-project-parameter`
  The fragment name goes LAST: the ML6 row's own line, with the name first, is refused by the client before
  Revit is asked (*"Which fragment?"*, tried here 2026-12-09). Rolled back.
  Pass: negative `removed` false, `valuesLost` 3, `alsoAffected` names *ML Walls*, *"... NOTHING WAS REMOVED."*;
  positive `removed` true, `valuesLost` 3, *"... Read back: no longer a project parameter."*
  Fail: anything removed on the negative, or a different count.
- **ML6 - the schedule column, by eye (row 5b-1447's question).** A rolled-back run shows nothing, so in a chat:
  *"Remove the project parameter HERON_ML_KEEP from this project."* Answer the confirm with the exact name,
  press **Keep**, open *ML Walls* and look at its columns. Write down, word for word, what Revit showed: the
  column gone, or still there and empty. Then Undo once, and check the parameter and its three values are back.
  Then, rolled back, the shared one (`HERON_ML_TEMP`), `heron_ml_keep` and `No Such Parameter`.
  Pass: what Revit did is written on the row; one Undo brings everything back. Fail: Undo does not bring it back.
- **ML7 - the second route.** On a copy of *params-ml*: Manage > Project Parameters, pick `HERON_ML_KEEP`,
  **Remove**. Read Revit's own warning word for word, press OK, open *ML Walls*. Then Ctrl+Z.
  Pass: the same list and the same schedule as ML6's kept run; one Ctrl+Z takes it back.
  Fail: Revit's Remove leaves something ML6 did not (or the other way round) - write both down.
