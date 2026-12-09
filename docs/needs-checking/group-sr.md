# Needs checking — Group SR

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SR - CREATE_WORKSET_3D_VIEWS version 2 takes out a view Revit will not name and reports its workset once - BUILT, NOT RUN IN REVIT (2026-12-09)

**Tracked as GitHub issue [#1858](https://github.com/Ajmalpshaik/Heron-AI/issues/1858) since 2026-12-09** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** version 1 kept a new 3D view whose name Revit refused, under Revit's default name, and listed its
workset both as already there and as made ([row 5b-2187](../fragment-issues/row-5b-2187.md), issue
[#1851](https://github.com/Ajmalpshaik/Heron-AI/issues/1851)) - found by reading the code.
[`create-workset-3d-views`](../../brain/fragments/create-workset-3d-views/fragment.yaml) version 2 deletes that
view in the same change and puts the workset in a new output, `notMade`, with Revit's reason. The card is DRAFT
and was never proved. Built in a cloud container with no Revit (session S8): compiles on Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-09); `tests/test_workset_view_name_refused.py` pins the text.
**Nothing here has run in Revit**, and which characters Revit refuses in a view name is NOT KNOWN from the code.

**Where:** any supported release, the add-in from `main` once this merges (`python tools/heron-ready.py`). A
**scratch copy** of a workshared model with two or more user worksets - the KN rig's `active-workset-kn` is the
one the batch-prove job files already name - never a live project. Every write below is Discarded.

| ID | Do this | Pass looks like |
|---|---|---|
| **SR1** | *A refused name.* CREATE_WORKSET_3D_VIEWS with `namePrefix` `HERON WS: ` (a colon). If Revit accepts the colon on that release, try `HERON WS {` then `HERON WS [`, and write down which character Revit refused | Every user workset in `notMade`, each saying Revit would not name a view and Revit's reason; `created` and `alreadyExisted` empty. Before Discard, the Project Browser shows **no** new 3D view - none under a default name such as `{3D} 1`. Record the kept reply's count of deleted elements, if it gives one. **FAIL:** a new view in the browser, or a workset in both `alreadyExisted` and `created` **NOT RUN 2026-12-09 (owner's laptop, a local session, Revit 2024 session 72052) - needs Ajmal.** No workshared scratch model is on this PC: the KN rig's `active-workset-kn` is no longer on disk, and `ACTIVATE_DOCUMENT` with `detach` true refused copies of the Snowdon Towers HVAC, Structural, Electrical and Plumbing samples of Revit 2024 as *"not a workshared model"*, opening nothing. Heron has no tool that turns worksharing on, and doing it by raw API would be a kept change outside a card. Owed: a scratch copy with worksharing on (Collaborate > Worksets, two or more user worksets, saved under `%TEMP%\heron-work`) - then SR1 to SR3. |
| **SR2** | *Negative - an accepted name.* The same model, `namePrefix` `HERON WS - ` | One view per user workset, named `HERON WS - <workset>`, each showing only its own workset; `notMade` empty **NOT RUN 2026-12-09 (owner's laptop, a local session, Revit 2024 session 72052) - needs Ajmal.** No workshared scratch model is on this PC: the KN rig's `active-workset-kn` is no longer on disk, and `ACTIVATE_DOCUMENT` with `detach` true refused copies of the Snowdon Towers HVAC, Structural, Electrical and Plumbing samples of Revit 2024 as *"not a workshared model"*, opening nothing. Heron has no tool that turns worksharing on, and doing it by raw API would be a kept change outside a card. Owed: a scratch copy with worksharing on (Collaborate > Worksets, two or more user worksets, saved under `%TEMP%\heron-work`) - then SR1 to SR3. |
| **SR3** | *A name already there.* Keep SR2's views (on the scratch copy only), then run SR2 again | Every workset in `alreadyExisted`; `created` and `notMade` both empty; no new view **NOT RUN 2026-12-09 (owner's laptop, a local session, Revit 2024 session 72052) - needs Ajmal.** No workshared scratch model is on this PC: the KN rig's `active-workset-kn` is no longer on disk, and `ACTIVATE_DOCUMENT` with `detach` true refused copies of the Snowdon Towers HVAC, Structural, Electrical and Plumbing samples of Revit 2024 as *"not a workshared model"*, opening nothing. Heron has no tool that turns worksharing on, and doing it by raw API would be a kept change outside a card. Owed: a scratch copy with worksharing on (Collaborate > Worksets, two or more user worksets, saved under `%TEMP%\heron-work`) - then SR1 to SR3. |
| **SR4** | Once SR1 to SR3 pass: a proof - positive SR2, negative SR1 - signed by the owner | `create-workset-3d-views` PROVEN at 2 **NOT RUN 2026-12-09** - waits on SR1 to SR3, and the signature is the owner's. |
