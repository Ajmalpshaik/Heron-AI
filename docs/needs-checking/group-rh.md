# Needs checking — Group RH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-11-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group RH - the job methods rewritten on the owner's standard on 2026-11-28: the family method run stage by stage with him, and the two tool steps that wrote down they have never been run (2026-11-28)

**Tracked as GitHub issue [#975](https://github.com/Ajmalpshaik/Heron-AI/issues/975) since 2026-11-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on 2026-11-28 the 51 job methods in [`brain/skills/`](../../brain/skills/) were rebuilt on the owner's standard
- the family method first ([#1503](https://github.com/Ajmalpshaik/Heron-AI/pull/1503), [#1508](https://github.com/Ajmalpshaik/Heron-AI/pull/1508)),
then the rest in [#1535](https://github.com/Ajmalpshaik/Heron-AI/pull/1535) to
[#1540](https://github.com/Ajmalpshaik/Heron-AI/pull/1540): a summary first and each stage when it starts, a Heron tool named
on every step with its status, a read-back and a picture, and a report after each stage. **Every one stays DRAFT until
it has been run on a real model with a negative case (D-30)** - the method's own head says so. The proof plans of the
families built before are NEEDS-CHECKING groups of their own (for one, Group IJ for the tag-family method); this group
holds what the rewrite added: the family method's first real run with the owner, and two steps of other methods that
their authors wrote down as *not measured* - one chat call that is handed two earlier answers, and a tool step on a
kind of element its proof never ran on.

**What is done and what is not.** Built and read in cloud containers with no Revit, 2026-11-28: every capability a
method names was checked against its card, every typed status against that card's `heron-status:` line, and the
served text of each method through `heron_method`'s own reply. **None of the rows below has been run in Revit or in a
chat on the owner's PC.**

**The machine:** the owner's Windows PC, **Revit 2020** (the release the family method is written against), on a
**saved scratch copy** - never a working model; every run rolled back unless the row says it is kept. **First, quit
and start the Claude app again** - the stage-by-stage `heron_method` is new Python, and a chat started before the
restart is served the old text (what reloads what: fragment C# live, Revit for add-in C#, the app for Python).

**Matched to the recorded proofs, 2026-12-03 (R9, a cloud session with no Revit; issue #975).** None of the three rows has been run, with the owner or alone. What each leans on: `group-and-count` v2 and `measure-run-quantities` v2 are PROVEN (2026-11-02, P1102 MEP, Revit 2020), `set-pin-state` v1 is PROVEN (2026-09-09, Snowdon, Revit 2024) - all on cases that are not the ones asked here. Nothing is settled.

| ID | Do this | Pass looks like |
|---|---|---|
| **RH1** | *The family method, run with the owner - stage by stage.* On a saved scratch copy of a Revit 2020 sample project, in a NEW chat after the app restart, ask for a small plain family - for example *"make a generic model box family, 600 wide, 400 deep, 300 high, saved in the scratch folder"* - and let the chat work through `heron_method` for `family-creation` without telling it the stages. Switch on what the method's Stage 0 asks for (Changes, Admin, and Publish for the save) when it says to | The chat calls `heron_method` with `job` `family-creation` and is given the **summary first** - the stage list with the `stage` id of each, and not the whole method; it then asks for **each stage by id as that stage starts**, in order, and not all at once. At every step it **names the Heron tool in words** and says whether its status is PROVEN or DRAFT as the method typed it. Stage 0 asks for what the request left out and does not guess it. The family is built and read back, a picture is taken (`revit_view_image`), a report follows each stage, and the last says COMPLETED, PARTIALLY COMPLETED or FAILED - truthfully. **Negative:** `heron_method` with `job` `family-creation` and `stage` `99` is refused with *"has no stage"* and the stage list; and the same request with no size and no name makes Stage 0 ask, not build. A FAIL - the whole method served at once, a stage skipped, a tool named that does not exist, a step with no tool - is written here word for word with the stage it was in **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #975) - STILL OWED.** No run of the family method with the owner is recorded. The method has changed since this group was written - `brain/skills/family-creation.yaml` on 2026-12-01 (the merge of #1602) and twice on 2026-12-03 (#1643, #1649 - the picture step: thin edges, framed elevation, the 3D side) - so run it on the method as `main` serves it now, in a chat started after the app restart. |
| **RH2** | *One chat call handed two earlier answers - `GROUP_AND_COUNT` with the sizes and the lengths* ([`size-breakdown`](../../brain/skills/size-breakdown.yaml) step 4, which says *"NOT MEASURED"*). On a scratch copy with ducts of at least three sizes, in a new chat: read the sizes (`READ_ELEMENT_PARAMETERS` on the ducts, step 2's read), then `MEASURE_RUN_QUANTITIES` on the same ducts, then ask for the length per size and watch what the chat passes to `GROUP_AND_COUNT` and how `expect_from` is used. Then the same with one duct that has no length | One of two honest answers, written word for word. **(a) It works:** one call to `GROUP_AND_COUNT` gets the `values` from the sizes' read and the `quantities` from the measuring call, and `totals` per size add up to `MEASURE_RUN_QUANTITIES`' own total. **(b) It cannot** - `expect_from` names one earlier call, or the reply refuses - and the reply says so; then the method's own fallback is followed and checked: the chat adds `lengthsMm` per size from step 2's values, **says that it did**, and the sums equal the measuring tool's total. **Negative:** the duct with no length is counted in `missing` for its size and is never treated as zero; `incomplete` says the total rests on partial data, on the same line as the number. Whichever it is, the method's step 4 is then changed to say what was seen (a row of its own) **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #975) - STILL OWED.** `size-breakdown` step 4 is unchanged since 2026-11-28 (#1540) and still says NOT MEASURED. `group-and-count` v2 is PROVEN (2026-11-02, P1102 MEP, Revit 2020), but its positive took `values` from one earlier call (10 ducts, `quantities` not given); no call has been handed the sizes and the lengths together. |
| **RH3** | *`SET_PIN_STATE` on a point cloud* ([`scan-to-bim`](../../brain/skills/scan-to-bim.yaml) Stage 2 step 2, which says its proof *"did not run on a point cloud"*). On a scratch copy with a small linked point cloud (an `.rcp` the owner has; link it origin to origin by hand, as the method says while `LINK_FILES` is DRAFT), select the cloud in a 3D view and run `SET_PIN_STATE` with `pinned` true through `revit_change`; then read it back in Revit (the cloud's Properties, Pinned; try to move it) | `changed` is **1**, `alreadySet` 0 and `refused` empty, and Revit shows the cloud pinned and will not move it. **Negative:** the same again - `changed` 0, `alreadySet` **1**; and a selection that includes something Revit will not pin (a type, not an instance) names it in `refused` and does not count it in `changed`. A FAIL - `changed` counts the cloud while Revit shows it unpinned, or Revit refuses the pin and the reply says nothing - is written here word for word, and `scan-to-bim`'s step goes back to the modeller's own PN **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #975) - STILL OWED.** `set-pin-state` v1 is PROVEN (2026-09-09, Snowdon, Revit 2024, rolled back): 307 ducts, `changed` 307; again with `pinned=false`, `alreadySet` 307, `changed` 0. No point cloud, no Revit 2020, and no element Revit refuses to pin was in it. |

**RH2, run in part on Revit 2024, 2026-12-28,** by the parent session of [Group VV](group-vv.md), on five pipes of three sizes. It is answer **(a), it works:** the
sizes read, then `MEASURE_RUN_QUANTITIES` naming that read, then `GROUP_AND_COUNT` naming the measuring call. It got both, and the totals add up. They were in
feet with nothing saying so ([row 5b-3016](../fragment-issues/row-5b-3016.md)); version 3 says the unit, and step 4 of the method is one call now, with no *NOT MEASURED*. **Owed:** the leg with an
element that has no length, in this chain. Revit 2024 is not the release this group names.
