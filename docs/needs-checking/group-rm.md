# Needs checking — Group RM

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RM - ADD_FAMILY_CONNECTOR: sizeParameters left out for an electrical connector (2026-12-01)

**Tracked as GitHub issue [#1607](https://github.com/Ajmalpshaik/Heron-AI/issues/1607) since 2026-12-01** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2110](../fragment-issues/row-5b-2110.md), GitHub issue
[#1567](https://github.com/Ajmalpshaik/Heron-AI/issues/1567). The card says an electrical connector takes no size
and to type `sizeParameters` empty; left out, the binder refused it as a value *"the caller supplies"*. The fix is in
the card only: [`fragment.yaml`](../../brain/fragments/add-family-connector/fragment.yaml) - still version 10 and
PROVEN, `impl/` unchanged (it reads `(sizeParameters ?? "")`), its proof standing - marks `sizeParameters`
`optional: true` with `absent: ""`, the form of rows 5b-2065, 5b-2079 and 5b-2109. **None of it has run in Revit.**

**Where:** Revit 2020 - the owner's Windows PC; nothing in the cloud can run it. Heron from the branch that made
this group, or `main` once it merges, its add-in built from it. A scratch family, never a working one - any family
with a face to take the connector. Rolled back: Discard in Revit's Keep or Discard box. **Left out means not typed
at all** - not `sizeParameters=` and not `sizeParameters=""`, which is what already ran (row 5b-2076's test, runs
`wf-20261128-061316-0031-a533` and `wf-20261128-061322-0032-72ef`).

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RM1**~~ | **LOCAL, Revit 2020.** `ADD_FAMILY_CONNECTOR` for an electrical connector on a face of the scratch family, system "Power Balanced", `sizeParameters` **left out** (not typed). Rolled back | Runs; never refused as a value *"the caller supplies"*; the binding note says `sizeParameters` was not given, the card's own default; an electrical connector is made on that face, exactly as with `sizeParameters=""` typed. **FAIL:** refused in the *"caller supplies"* words - the add-in did not take `absent: ""` on this card; first check the Heron folder holds the fix, then it is a new 5b row (rows 5b-2065, 5b-2079 and 5b-2109, the same form, are then in doubt too) **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `add-family-connector` is PROVEN at version 10, signed 2026-11-30 (Revit 2020, *RI Connector Scratch 2*), but its proof ran a pipe connector with `sizeParameters` given - no electrical connector and `sizeParameters` was never left out. The card's change of 2026-12-01 (`optional: true`) came after that proof. Nothing on `main` covers this. **PASSED 2026-12-03 - Revit 2020 build 20191106_1200(x64), add-in 0.4.0 `f6b6b6a4`, a scratch copy of *Heron Prove Unit*; command line, rolled back.** `system=Power Balanced`, `form=` the 600 x 400 x 300 box's unique id `...-000009f9`, `facing=left`, `sizeParameters` not typed: the binding note reads *"sizeParameters not given - "", the card's own default (optional)"*; not refused as a value the caller supplies; *"Made a electrical connector, Power Balanced, no size, at X -300, Y 0, Z 150, pointing left (-X) ... read back from the connector."* Seen on the way, not a defect: `form=2553` (the element id) is refused *"No element in this family has the id "2553" given in form="* - the card takes a form's UNIQUE id, as its contract says. |
| ~~**RM2**~~ | **LOCAL, Revit 2020. Negative.** A duct connector (system "Supply Air") on a face, `sizeParameters` left out. Rolled back | No size is read from nothing: the connector is made at the default size or the card refuses it in its own words - write down which. Never a size taken from a parameter that was not named. **FAIL:** a size appears that no parameter was asked for **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** The 2026-11-30 proof's negative is `facing=up`, refused (no face points up), with `sizeParameters` given - not a duct connector with `sizeParameters` left out. Not covered. **PASSED 2026-12-03 - Revit 2020, the same family and build; command line, rolled back.** `system=Supply Air`, the same box `facing=front`, `sizeParameters` not typed (binding note *"sizeParameters not given - "", the card's own default"*): the card refuses in its own words - *"Nothing was made. A duct connector needs its size: two Length or Duct Size parameters for a rectangular port (width, then height) or one for a round one (the diameter). Without them it stays at Revit's one-foot placeholder, whatever face it is on."* No connector, no size taken from a parameter that was not named. |
