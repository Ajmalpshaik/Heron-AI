# Needs checking — Group BX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group BX - a stair between two levels, and the opening over it, through Revit's stair edit mode (2026-10-03)

**Tracked as GitHub issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**The owner's PC, Revit 2024, on a SAVED COPY of Project2.** Asked for in the school chat on 2026-10-03 -
*"make the stair also"* - when no tool in the library could make a stair:

- [`create-stairs`](../../brain/fragments/create-stairs/fragment.yaml) - `CREATE_STAIRS`, FRG-ELE-076
- the add-in change that lets it run at all: [D-112](../decisions/D-112.md)

**What is already known, and it is NOT a proof.** Measured on Project2 (Revit 2024, session 41260),
rolled back, nothing kept: inside the add-in's own transaction a `StairsEditScope` reads `IsPermitted`
false and refuses to start; a shaft from Level 1 to Level 2 over Stair 1 removed nothing from either
slab, and a floor opening in the Level 2 slab removed 8 m3. The fragment compiles on all eight releases
and the add-in on 2020, 2024 and 2027 (2026-10-03), and every stair member it calls was read in the
reference assemblies of all eight. **The new add-in has not been in a Revit.** The proof plan is
[`tools/jobs/create-stairs-project2-2026-10-03.yaml`](../../tools/jobs/create-stairs-project2-2026-10-03.yaml).

| # | Check | Expected |
|---|---|---|
| **BX1** | The add-in from this change deployed for 2024 and Revit restarted (Project2 SAVED first - it was unsaved on 2026-10-03), then the job file's positive case | A stair edit mode starts inside Heron's TransactionGroup - **record whether it does**; that is D-112's open question **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** Not struck although the issue lists it as settled: this file records no result for it, and the proof it leans on (2026-10-22) is Revit 2020, not the 2024 deployment this prerequisite names. |
| **BX2** | The positive case: Monolithic Stair, u, 1500 mm runs, entry north, first run east, start offset 1500, cut opening | 23 risers of 173.9 mm (12 + 11), two runs, one landing at the south end, an opening in the Level 2 slab over it; checked in 3D and a section, then Ctrl+Z ONCE removes all of it |
| ~~**BX3**~~ | The negative case: stair type `Spiral Feature Stair` | Refused naming the six loaded types; nothing made **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `create-stairs` is PROVEN at version 4 and has not moved (proof 2026-10-22, Heron Capture Test, Revit 2020, rolled back): the negative was `stairType=Spiral Feature Stair`, refused, `created` none. |
| **BX4** | The same values sent as a READ | Refused by the add-in (D-112), nothing run |
| **BX5** | Straight, entry south, first run centre, 1200 mm, start offset 300, no opening | One run of 23 risers along the hall, no landing |
| **BX6** | A stair whose base level is NOT at 0 ([5b-445](../fragment-issues/section-5b-rows-426-450.md)), version 2: base Level 2, top Level 3, Monolithic Stair, u, run width 1100, entry south, first run west, start offset 0, cut opening, in a hall whose base is above 0 | Made, not refused: two runs and one landing, every riser at or under the type's maximum, the plan extent inside the hall, an opening in the Level 3 slab over it; then the levels swapped is refused with nothing made. **Run once 2026-10-13 on Revit 2020.2, on the owner's UNSAVED working model and KEPT** (stair 348438, 20 risers of 180 mm, opening 348538) - read back four minutes before Revit was closed WITHOUT SAVING, so the stair is gone; no run record and no saved copy, so not this check |
| **BX7** | The railings that come with the stair ([5b-455](../fragment-issues/section-5b-rows-451-475.md)): after BX2 (before its Ctrl+Z) and after BX5, `SELECT_BY_CATEGORY_NAME` categoryName=Railings in a 3D view, and each railing's type and host in Properties | Railings made by Revit with the stair, of the model's default stair railing type, hosted by the stair - **record how many and of what type**; on Revit 2020.2 (2026-10-13, Project1, rolled back) every stair had two: on a U one between the runs and one round the outside, on a straight one each side. One Ctrl+Z removes them with the stair **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903)) - RE-RUN ON THE SUCCESSOR, not struck:** `SELECT_BY_CATEGORY_NAME` is DEPRECATED (2026-11-01) and cannot be asked by that name; its job moved to `FILTER_ELEMENTS_BY_CATEGORY`, PROVEN version 7 (2026-11-16, Revit 2024), which takes `category=Railings` the same way. The railing count after a stair is still unrecorded on 2021 to 2027. |
| **BX8** | **Version 3 names the railings in its answer** ([5b-455](../fragment-issues/section-5b-rows-451-475.md)): BX2 and BX5 again on `CREATE_STAIRS` version 3, each first as a PREVIEW - which runs it and rolls all of it back (D-112) - and only then kept on the saved test copy; then BX3. Read the answer's `railings` and its findings, then count as BX7 does. Compiled for 2020 to 2027 on 2026-10-13. **The preview half ran 2026-10-13 on Revit 2020** (Project1, rolled back, nothing kept - [5b-455](../fragment-issues/section-5b-rows-451-475.md)): the U and the straight stair each named 2 railings of type `1100mm`, and a refused stair named none. **The kept run is still owed** | BX2 and BX5: `railings` holds as many ids as BX7 counts, and they are the same railings, each hosted by the stair - 2 on Revit 2020.2; one finding reads *"Revit added 2 railings of type '<the model's default stair railing type>' with the stair"*. BX3: refused as before, `railings` empty and no finding beginning "Revit added". If 2024 is not at hand, Project1 on Revit 2020.2 with `Cast-In-Place Stair`, where 5b-455 measured two railings of type `1100mm`, is the same check |

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

Revit 2024 on a **saved copy of Project2** (or Project1 on 2020.2, as BX8 allows). `CREATE_STAIRS` is PROVEN v4 - run in the chat.

1. **BX2** - *"make a Monolithic Stair from Level 1 to Level 2: U shape, 1500 mm runs, entry north, first run east, start offset 1500, and cut the opening in the slab above"*. **Look at:** 3D and a section. **Pass:** 23 risers of 173.9 mm (12 + 11), two runs, a landing at the south end, an opening in the Level 2 slab. Then **Keep** and **one Ctrl+Z** - **Pass:** stair, railings and opening all gone. **Fail:** no opening, or Ctrl+Z needs more than one press.
2. **BX7** - after BX2 is kept (before its Ctrl+Z), in a 3D view: *"select all railings"*. **Look at:** each railing's type and host in Properties. **Record** how many and what type; **Pass:** made with the stair, hosted by it.
3. **BX8** - BX2 and then a straight stair (*"entry south, first run centre, 1200 mm, start offset 300, no opening"*): read the answer's `railings`. **Pass:** as many ids as BX7 counts, and a finding *"Revit added 2 railings of type '...' with the stair"*. Keep each on the saved copy. Then a stair with type *Spiral Feature Stair* - **Pass:** refused, `railings` empty, no *"Revit added"* finding.

Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

`create-stairs` is PROVEN at version 4 on Revit 2020 only (2026-10-22). Revit 2024 is the release this group
names. **Model for all of it:** a **saved test copy** of *Project2*, Revit 2024, with the current add-in
deployed and Revit restarted.

**BX1 and BX2's rolled-back half - a job file.** Reused as it stands (its values are Project2's own):

    python tools/batch-prove.py tools/jobs/create-stairs-project2-2026-10-03.yaml --release 2024

Dry run 2026-12-09 (`--release 2024 --dry-run`): `1 job(s): 1 WOULD RUN`. BX1 PASS: the positive makes a
stair at all - a stair edit mode started inside Heron's transaction group (D-112). FAIL: refused *not
permitted to start*. BX2 PASS: 23 risers of 173.9 mm, 2 runs, 1 landing, one opening; negative refused
naming the six loaded types.

**BX4 - as a read.** Take the `validate ...` line that dry run prints, drop `--write`, and run it with
`python mcp/client/heron_bridge_client.py`. PASS: refused before Revit is asked, nothing run.

**The chat (BX2 kept, BX5 to BX8).** Heron Settings **Ask to Keep on**. Count Stairs and Railings in
`{3D}` first.

1. **BX2 kept.** Type: *"make a Monolithic Stair from Level 1 to Level 2, U shape, 1500 mm runs, in the hall
   215,35062 to 7438,42438, entry north, first run east, start offset 1500, cut the opening"*. Press
   **Keep**. Look in 3D and a section: 23 risers, two runs, a landing at the south end, an opening in the
   Level 2 slab. Before Undo do step 3.
2. **BX5.** The same hall: *"... straight, entry south, first run centre, 1200 mm wide, start offset 300, no
   opening"*. PASS: one run of 23 risers, no landing.
3. **BX7 and BX8 - railings.** After each kept stair type *"select the railings in this view"* in `{3D}` and
   read each railing's type and host in Properties. PASS: the answer's `railings` lists the same ids, all
   hosted by the stair, and a finding *"Revit added N railings of type '...' with the stair"*. Record N and
   the type.
4. Then **one Undo** per stair removes stair, opening and railings together. FAIL: anything left.
5. **BX6** needs a Level 3 and a hall whose base is above 0 - Project2's levels are not recorded here.
   Base Level 2, top Level 3, U, run width 1100, entry south, first run west, start offset 0, cut opening:
   made, risers at or under the type's maximum, opening in Level 3; then base and top swapped: refused,
   nothing made.
