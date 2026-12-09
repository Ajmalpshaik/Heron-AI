# Needs checking — Group M

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group M — phases and design options (needs Revit and a real job file)

**Tracked as GitHub issue [#995](https://github.com/Ajmalpshaik/Heron-AI/issues/995) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

`HERON-REVIT-PHS-032` — [`revit/Heron.Revit.Addin/RevitPhases.cs`](../../revit/Heron.Revit.Addin/RevitPhases.cs).
Compiles on 2020–2027, 0 warnings, 2026-09-15. **Tracked against two models 2026-09-19 and signed** ([`brain/agent-proofs/HERON-REVIT-PHS-032.yaml`](../../brain/agent-proofs/HERON-REVIT-PHS-032.yaml)) - so it is no longer NEVER RUN. That proof is D-53 tracking and it is NOT these rows: the cases below are still unchecked, and tracking says the answer follows the model, not that any one of them is right. Read-only — nothing here sets a view's
phase or activates an option, because both change what everybody else on the job sees in that view.

Use a real job file: one with Existing and New Construction at least, and ideally one design option set.
A single-phase model with no options proves nothing, and the tool says so rather than pretending.

| ID | Do this | Pass looks like |
|---|---|---|
| **M1** | Open a phased model and ask Heron *"what phases does this model have?"* | Every phase in Manage → Phasing is listed, in the same order. Order matters: Existing comes before New Construction and a list that reorders them is the finding |
| **M2** | Add the `created` counts across all phases, plus `withNoPhase` | It should equal `placedElements`. If it does not, an element is being counted in two phases or in none, and the breakdown cannot be trusted |
| **M3** | Compare `placedElements` against `count_elements` for the same model | **The same number.** Both claim to collect placed elements and exclude types |
| **M4** | A model with a design option set holding two options | Both options are listed, each naming its set, and exactly one is marked `primary` |
| **M5** | Add the `elements` across all options, plus `inMainModel` | It should equal `placedElements`. This is the check that says whether the breakdown is a partition or an overlap — **and the answer deliberately asserts nothing about how a collector treats a non-primary option**, so M5 is what settles it |
| **M6** | Note the active view, then check `viewPhase` and `viewPhaseFilter` | They match what the view's Properties palette shows. A number read off a plan has been through both |
| **M7** | Switch the active view to one on a different phase and ask again | `viewPhase` changes and the phase COUNTS do not — the counts are of the model, not of the view. If the counts move, the collector is view-scoped and the whole answer means something else |
| **M8** | A model with demolished elements | `demolished` is non-zero on the phase they were demolished in, not on the one they were built in |

**Why this group exists at all:** the same reason as Group L. A count given without its phase and its
design option is a number a person will act on. On a real job the Existing phase holds the survey, New
Construction holds the work, and an option set can hold two complete alternative arrangements of the
same shafts — and *"all ducts"* means something different in each.

---

### Ready to run (2026-12-09)

Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

M1 to M8 are answers of the read-only `revit_phases` tool, not a fragment, so no job file applies. All are
chat questions on a **scratch copy of a real job file** with Existing and New Construction, one design
option set with two options, and some demolished elements (`OWNER:` name the copy). Nothing changes the
model; Ask to Keep does not matter.

1. **M1.** Type: *"what phases does this model have?"* Open Manage > Phasing beside it.
   **PASS:** every phase listed, in the dialog's order. **FAIL:** missing or reordered.
2. **M2 and M3.** Type: *"how many elements are created in each phase, and how many have no phase?"*, then
   *"how many elements are in this model?"* **PASS:** the phase counts plus `withNoPhase` equal
   `placedElements`, and `placedElements` equals the element count. **FAIL:** either sum off.
3. **M4 and M5.** Type: *"what design options does this model have, and how many elements are in each?"*
   **PASS:** both options listed under their set, exactly one `primary`; option counts plus `inMainModel`
   equal `placedElements`. **FAIL:** a second primary, or the sum off - record which way.
4. **M6 and M7.** Note the active view's Phase and Phase Filter in Properties. Type: *"what phase is this
   view on?"* Switch to a view on another phase and ask again. **PASS:** `viewPhase` and `viewPhaseFilter`
   match Properties; on the second view `viewPhase` changes and the phase counts do not. **FAIL:** the counts
   move.
5. **M8.** Type: *"how many elements were demolished, by phase?"* **PASS:** `demolished` non-zero on the phase
   they were demolished in (check one element's Phase Demolished in Properties). **FAIL:** counted on the
   phase they were built in.
