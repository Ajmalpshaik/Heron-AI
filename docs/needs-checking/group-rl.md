# Needs checking — Group RL

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RL - shorter replies from the doors: a card's constants and code tables named, one report printed once - one family build on the owner's PC (2026-12-01)

**Tracked as GitHub issue [#1595](https://github.com/Ajmalpshaik/Heron-AI/issues/1595) since 2026-12-01** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Not yet tracked as a GitHub issue** - open it with `python tools/open-issue.py RL --create` in the change that
adds this file. Every result stays in this file.

**Why:** [row 5b-2113](../fragment-issues/row-5b-2113.md), issue [#1576](https://github.com/Ajmalpshaik/Heron-AI/issues/1576).
On 2026-12-01 one fan coil unit family build on Revit 2020 took about 24 minutes, about 88% of it the AI's own time over
about 104 round trips, while the chat's context grew from about 127k to 648k tokens. The doors' reply formatter,
`_provides_lines` in [`mcp/server/heron_fragment_values.py`](../../mcp/server/heron_fragment_values.py), now names
instead of printing: a value the card's own script set once from literals and never changed (`_script_constants`),
a table whose entries hold a delegate (`typedKeys`, `tickKeys`), an API handle (`fm FamilyManager`), a dictionary
entry whose value is a .NET type's name; and it prints a list item that repeats another value of the reply - whole,
or in `"; "`-separated parts - once.

**What is done and what is not.** Measured in a cloud container with no Revit, by
[`tests/test_reply_size.py`](../../tests/test_reply_size.py): a SET_FAMILY_CONNECTOR_ROLES reply for six connectors,
shaped from the card's proof record and script, went from 11,204 characters to 3,724, every connector's read-back,
change, finding and id still in it; over the library, no value a card declares as an output is ever left out, and
the constants compared across the proof records' runs printed the same, release aside. **Not run in a chat, on a
real model, or on any Revit release.** The shapes are reconstructed; the 2026-12-01 transcript is on the owner's PC.

**The machine:** LOCAL - the owner's Windows PC, **Revit 2020**, a **saved scratch** family, never a working model.
**First, quit and start the Claude app again** - this is Python on the chat side, and a chat started before the
restart is served the old formatter.

| ID | Do this | Pass looks like |
|---|---|---|
| **RL1** | *One family build with connectors, in a NEW chat after the app restart.* Build a small MEP family the way the 2026-12-01 fan coil unit was built - `CREATE_FAMILY_FORMS`, `ADD_FAMILY_PARAMETERS`, `ADD_FAMILY_CONNECTOR` for at least four connectors, then `SET_FAMILY_CONNECTOR_ROLES` at least twice (one call changing a system or a description), `SAVE_DOCUMENT`. Keep the transcript. | **PASS** - each `SET_FAMILY_CONNECTOR_ROLES` reply prints the read-back once under `connectorReport`; `findings` says `[word for word connectorReport, printed in this reply]` for the repeat and `Before:` shows the changed connector whole, and for the rest `[the end of part 1 of connectorReport, after its label, word for word]` where the part is only the end of connectorReport's part 1 after its *"5 connector(s), read back: "* label, and `[parts N-M of connectorReport, word for word]` where it is the part exactly; `typedKeys`, `tickKeys`, `fm` are on the *holding code* line and `pascal`, `perVolt`, `shownAs` on the *set once in the card's script* line; the AI never asks for a value it was not shown, and the build finishes with the family read back as asked. Record each capability's reply size beside the 2026-12-01 averages (SET_FAMILY_CONNECTOR_ROLES 9,634, CREATE_FAMILY_FORMS 5,220, SAVE_DOCUMENT 3,034, ADD_FAMILY_PARAMETERS 2,972). **FAIL** - a value the AI needed was named and not printed (say which, and what it had to do to get it), or a `[part N of X]` does not match X's Nth part word for word, or a `[the end of part N of X, after its label]` is not what follows the label of X's Nth part. Either is a defect of `_provides_lines` or `_script_constants`, not of a card. **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run (see the results below). One thing changed on `main`: the blocker those results name is gone - `set-family-connector-roles` is PROVEN at version 7, signed 2026-12-02, so `revit_change` takes it. Open pull request #1644 raises it to version 8, DRAFT, which would block the build again until that is signed - check the card's state first. It still needs a new chat after an app restart. |

### Results - 2026-12-02: RL1 NOT RUN; the formatter on one real reply

**RL1 - NOT RUN.** It needs a new chat after an app restart, and its build needs `SET_FAMILY_CONNECTOR_ROLES`
through `revit_change`, which refuses that card while it is DRAFT (D-117) - its proof is drafted
(Group IR's results, 2026-12-02) and waits for the owner's signature. Run RL1 after he signs.

**What was measured instead** (no chat; the doors' formatter run by hand on a real reply): the kept
`SET_FAMILY_CONNECTOR_ROLES` run of 2026-12-02 (Revit 2020, scratch family *Heron Prove Unit*, 5 connectors -
IR16(a)) passed through `_provides_lines` as it is now and as it was before #1598: **6,086 characters before,
4,201 after.** `connectorReport` printed whole once; finding 3 *"[word for word connectorReport, printed in this
reply]"*; `Before:` *"[part 1 of connectorReport, word for word]; pipe connector 2580, ... ; [parts 3-5 of
connectorReport, word for word]"*; `fm` and the card's lookups on the *holding code* line; `halfMillimetre`,
`pascal`, `perVolt`, `shownAs` on the *set once* line. **One mismatch, RL1's own FAIL condition:** the Before's
part 1 is *"duct connector 2579, Supply Air, ..."* while connectorReport's part 1 is *"5 connector(s), read back:
duct connector 2579, Supply Air, ..."* - the formatter matches a part after a *"label: "* head on purpose, but the
legend says the part is X's Nth part word for word. Recorded as [row 5b-2130](../fragment-issues/row-5b-2130.md).

**2026-12-03 - the mismatch is fixed in code, RL1 still NOT RUN** ([row 5b-2130](../fragment-issues/row-5b-2130.md),
[#1631](https://github.com/Ajmalpshaik/Heron-AI/issues/1631)): a part that is only the end of X's part after its
*"label: "* head is now printed `[the end of part N of X, after its label, word for word]`, never `[part N of X]`,
and the legend line says what each form stands for. `tests/test_reply_size.py` rebuilds the `Before:` line from its
short forms and `connectorReport`'s own parts and gets the line that was sent. That is the formatter on the test's
own reply, not RL1: RL1 still needs a new chat after an app restart and the card signed.
