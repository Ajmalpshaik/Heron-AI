# Needs checking — Group SQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SQ - an open that outlasts Heron's minute leaves a run record naming the dialog that stopped it - BUILT, NOT RUN IN REVIT (2026-12-09)

**Tracked as GitHub issue [#1696](https://github.com/Ajmalpshaik/Heron-AI/issues/1696) since 2026-12-09** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2168](../fragment-issues/row-5b-2168.md) (issue [#1768](https://github.com/Ajmalpshaik/Heron-AI/issues/1768)) - on Revit 2024
an open of a model saved in Revit 2020 got the answer `still_running` after 60 s, Heron's dialog rule then answered Revit's
`Dialog_Revit_DocWarnDialog` Cancel, and nothing the chat could read said so. Since 2026-12-09
[`RevitDispatcher.RunRecord`](../../revit/Heron.Revit.Addin/RevitDispatcher.cs) writes a run record for any job that
ends after its caller stopped waiting, element list or not, and
[`heron_run_records.page`](../../mcp/server/heron_run_records.py) prints the refusal in Revit's words and every dialog
with Heron's answer. Compiled for Revit 2020 to 2027 (`tools/check-compile.py`); `tests/test_run_records.py` section 16
pins the text. **Nothing here has run in Revit.** No card's C# changed: `ACTIVATE_DOCUMENT` keeps its proof.

**Where:** Revit 2024 first (where it was seen), the add-in from `main` once this merges (`python tools/heron-ready.py`),
`HERON_CLIENT_ID=heron-pc`. A **scratch** copy of a model saved in Revit 2020 under `%TEMP%\heron-work\sq` - never a live project.

| ID | Do this | Pass looks like |
|---|---|---|
| **SQ1** | ACTIVATE_DOCUMENT with `documentPath` the scratch Revit 2020 copy, on Revit 2024, with nothing else open but a scratch project | If it answers `still_running`: the answer names a run id, and once the add-in log shows the job ended, `heron_run_record run=<that id>` reads the record - how it ended, and each dialog Revit showed with *"answered Cancel, and the job stopped there"*. Record how long the open took. **Negative:** the same with `documentPath` `C:\nope\heron-missing-sq.rvt` - answered at once, *"There is no file at ..."*, no `still_running`, nothing brought forward |
| **SQ2** | Open the same scratch copy by hand in Revit 2024 (File > Open), and write down the words of every warning Revit shows while it upgrades | The words of `Dialog_Revit_DocWarnDialog`, if it appears - what [Q-120](../open-questions/tier-3.md) needs before anything but Cancel is answered. **Negative:** a model saved in Revit 2024 opened the same way shows no upgrade warning |
