# Needs checking — Group BB

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group BB - `write-element-parameters` version 4: a Yes/No parameter ticked or unticked (2026-09-27)

**Tracked as GitHub issue [#982](https://github.com/Ajmalpshaik/Heron-AI/issues/982) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**One fragment edited, not added, and it is DRAFT.**
[`write-element-parameters`](../../brain/fragments/write-element-parameters/fragment.yaml) -
WRITE_ELEMENT_PARAMETERS, FRG-PAR-003 - refused every Yes/No parameter until version 4: on 2026-09-27, in
"heron ai bulding" (Revit 2024, Heron session 46596), `Show_Clearance` on the 15 fan coil units
`TRG_MECH_EQP_Fan Coil Unit_FCU_R0 : FCU-01` (ids 930673-930687) came back `refused` 15, `written` 0, with
`value=No` and again with `value=0` ([row 5b-247](../FRAGMENT-ISSUES.md#)). Version 4 finds a tick box first,
takes Yes/No, True/False, On/Off, 1/0 or Ticked/Unticked, writes 1 or 0, reads it back with `AsInteger`, and
counts an element that already held the value in `alreadyThat`. Anything else is refused and `findings` names
the value and the words that are taken.

**What is already known, and it is NOT a proof.** Every fragment compiles on 2020 to 2027. The Yes/No test
asks `Definition.GetDataType()` against `SpecTypeId.Boolean.YesNo` on 2022 to 2027 and
`Definition.ParameterType` on 2020 and 2021 - both read from the reference assemblies of all eight releases,
neither run on a Revit. The version 4 code has not run on any model.

**Pick the chain, not the selection.** Every row feeds the fragment from `filter-elements-by-category` with
`category=Mechanical Equipment` and `levelId=none` (every level). Other chats share this Revit's selection.

| # | Check | Expected |
|---|---|---|
| **BB1** | **The working run, on the working model, Changes ON.** It is a chat run, not a proof. FIRST read `Show_Clearance` on the 15 units - the owner may already have unticked it by hand. Then `revit_change` WRITE_ELEMENT_PARAMETERS with `parameterName=Show_Clearance`, `value=No`, `expect_from` naming `filter-elements-by-category where category=Mechanical Equipment`. Then the same call again. If `revit_change` is refused, write down what it said and stop - do not find another way | First run: `written` 15 if they were ticked, or `written` 0 and `alreadyThat` 15 if the owner had already unticked them - write down which. `refused`, `snapped`, `unverified` and `findings` empty. Second run: `written` 0, `alreadyThat` 15, nothing changed. Read back: all 15 unticked |
| **BB2** | **The two legs ([D-30](../DECISIONS.md)), on a TEST COPY.** With `HERON_CLIENT_ID=heron-pc` set and the copy in front, read one unit's `Show_Clearance`, set the job's positive `value` to the OPPOSITE (the job says how), then `python tools/batch-prove.py tools/jobs/write-element-parameters-yes-no-heron-ai-bulding-2026-09-27.yaml --dry-run`, then without `--dry-run` | `PASS`. The positive: `written` 15, `alreadyThat`, `snapped` and `refused` empty. **The negative, `value=Maybe` on the same 15:** `written` 0, `refused` 15, one `findings` line naming 'Maybe' and the accepted words, and every box exactly as it was. Both legs rolled back - read three boxes afterwards |
| **BB3** | **The second route, THEN the signature.** On the working model after BB1, read `Show_Clearance` on three units in the Properties palette, or add it as a column to a Mechanical Equipment schedule. Write what was seen into the draft's `second_route`, and only then `python brain/heron_validate.py accept write-element-parameters --by "Ajmal PS"` and set `heron-status: PROVEN` | Unticked on every unit looked at - **seen on screen, not inferred from `written`**. The proof taken 2026-09-09 described version 2 and is kept only as a record until this replaces it |
| ~~**BB4**~~ | The other road to the same answer - Revit 2020 or 2021. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `Yes`: every element `written`, the box ticked in Properties. |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run. The card is now `write-element-parameters` **DRAFT version 9** (5b-2186): these rows run on version 9.

- **BB1** - chat, the working model *heron ai bulding*, Revit 2024, Changes on. Type: *"Read Show_Clearance on every Mechanical Equipment element."* Then: *"Untick Show_Clearance on every Mechanical Equipment element."* Then the same sentence once more. **Look at** `written` and `alreadyThat` on each reply. **Pass:** first reply `written` 15 (or `written` 0, `alreadyThat` 15 if already unticked - write down which), `refused`, `snapped`, `unverified`, `findings` empty; second reply `written` 0, `alreadyThat` 15. **Fail:** any `refused`, a count that is not 15, or the second reply writing again. If Heron refuses the change, write down its words and stop.
- **BB2** - job file, a TEST COPY. Read one unit's Show_Clearance in Properties, set the job's positive `value` to the opposite, then `python tools/batch-prove.py tools/jobs/write-element-parameters-yes-no-heron-ai-bulding-2026-09-27.yaml --dry-run < /dev/null` (J7 read: `1 job(s): 1 WOULD RUN`), then without `--dry-run`. **Pass:** `PASS`; the negative (`value=Maybe`) `refused` 15, one `findings` line naming 'Maybe'. **Fail:** any other verdict, or a box changed afterwards (read three).
- **BB3** - your eyes, after BB1. Select three fan coil units and read Show_Clearance in Properties, or add it as a column to a Mechanical Equipment schedule. **Pass:** unticked on every unit looked at. **Fail:** any ticked. Write what you saw into the draft's `second_route`; signing is your word only.

## Proven 2026-10-18 (Revit 2020, session 64176, the owner's scratch families Family3 and Family4)

Each by `validate --write`, both legs rolled back, then signed by Ajmal PS and set PROVEN by him. This group's other rows were NOT RUN that day.

- `write-element-parameters` - positive Family3, two forms picked by `select-family-forms`, *Visible=No*: `written` 2; negative *No Such Parameter*: `written` 0, both `absent`.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `WRITE_ELEMENT_PARAMETERS` reads PROVEN on its card, at version 6 - its `proof` block is signed by Ajmal PS,
2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 33624. So where this page calls a card named here
DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the
card. Whether BB1 to BB4 were what that proof ran is NOT sorted here: for the owner.
