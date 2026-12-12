# Needs checking — Group SV

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SV - LOCK_FORM_SKETCH_TO_PLANES version 2 locks a revolve's axis line to the plane it lies on - BUILT, NOT RUN IN REVIT (2026-12-12)

**Tracked as GitHub issue [#2001](https://github.com/Ajmalpshaik/Heron-AI/issues/2001) since 2026-12-12** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2255](../fragment-issues/row-5b-2255.md). Ajmal PS, building a threaded fire-fighting
elbow on Revit 2024 on 2026-12-12, needed the bend - a revolve - to keep its axis on the plane
*Bend Center*, which the parameter *Bend Radius* moves. No tool tied the axis to the plane:
[`lock-form-sketch-to-planes`](../../brain/fragments/lock-form-sketch-to-planes/fragment.yaml) version 1
looked only at the sketch's profile curves and answered *"Nothing in the form's sketch lies on Bend Center"*.
Version 2 also finds the revolve's axis line (`Revolution.Axis`) and locks it where both its ends lie on the
plane, through the reference `LABEL_FAMILY_RADIUS` has aligned to a plane since its version 2 (read back locked
on Revit 2020 and 2024 - [Group IS](group-is.md), IS1 and IS5-like, rolled back). Also new for every form: no
OTHER form of the family may move during the locks, and a dimension Revit adds beside them is said. Version 1
was PROVEN (2026-11-10, Revit 2020, [Group NA](group-na.md)); its C# moved, so it is DRAFT at version 2.
Built on the owner's laptop with no Revit turn taken: compiles on Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-12). **Nothing here has run in Revit.**

**Row 5b-1333 is why SV2 to SV4 exist.** On Revit 2020 a plane made for a revolve carried three unlabelled
forms 200 mm with it at the first size change, through automatic sketch dimensions Revit had tied to it, and
`FLEX_FAMILY` - which reads the family as one box - did not see it. So a lock is not proved by the lock alone:
the size is changed at three values and **every form** is read, once without the lock and once with it, and
the two must agree for every form but the revolve.

**Where:** Revit 2024 (the owner's one Revit), the add-in from `main` once this merges
(`python tools/heron-ready.py`), Changes ON. **A scratch copy, never the owner's elbow file** - his
*TRG_PFT_Elbow_Threaded.rfa* in `%TEMP%\heron-work\elbow-fresh` is his work in progress. Copy the SAVED file
on disk to `%TEMP%\heron-work\sv\SV Elbow Axis.rfa` - a file copy, which does not touch the open family - and
open the copy, in front. Every line with `HERON_CLIENT_ID=heron-pc` and `< /dev/null`. **Ask the owner for the
Revit turn first** - one Revit, and the elbow session may be using it.

**One job file for the proof:** [`tools/jobs/lock-revolve-axis-sv-2026-12-12.yaml`](../../tools/jobs/lock-revolve-axis-sv-2026-12-12.yaml)
- it is REFUSED until SV0's id is typed into it (row [5b-2155](../fragment-issues/row-5b-2155.md)).

| ID | Do this | Pass looks like |
|---|---|---|
| **SV0** | *The reads, and the negative's plane.* On the copy: `REPORT_FAMILY_FORMS` (every form); `REPORT_FAMILY_PARAMETERS`; then `CREATE_REFERENCE_PLANES` - *"SV Off Axis"*, parallel to *Bend Center* and 10 mm from it, KEPT on the copy | The bend revolve found (its id ends `-00000b9d` in the owner's file - type the whole id into the job file); *Bend Center* named once; *Bend Radius* driven by *Nominal Diameter* through a formula, the types 15, 25 and 50 mm. Write down every form's id and extents at the current type |
| **SV1** | **The proof, rolled back.** The job file: lock the revolve to *Bend Center*; negative, *SV Off Axis* | Positive: `locked` ONE - *"the revolve's axis from (...) to (...) to "Bend Center" (in <an elevation>)"*; no *"Locking moved"* refusal; **record any *"Revit added N dimension(s)"* finding whole**. Negative: `refused` *"Nothing was locked. Nothing in the form's sketch lies on "SV Off Axis" - no straight line in it, no circle's centre on it, not the revolve's axis. Nearest: the revolve's axis 10 mm off ..."*, nothing locked. If Revit refuses the axis reference in the positive, record its words: the reference that held on Revit 2024 in IS5-like then did not hold here |
| **SV2** | **A - the sizes WITHOUT the lock.** On the copy, nothing locked: `SET_FAMILY_TYPE_VALUES` (or the type switched) to Nominal Diameter 15, then `REPORT_FAMILY_FORMS` every form; the same at 25 and at 50; then put the type back | Three readings of every form's extents, one per size. Nothing to pass - this is the yardstick for SV4. Record whether the revolve's bend already moves with *Bend Radius* unlocked (it should not) |
| **SV3** | **The lock KEPT on the copy** - the card's one try-once for version 2 ([D-117](../decisions/D-117.md)), Keep in Revit's box | `locked` one, as SV1; the finding *"The revolve's axis now moves with its plane ..."*; in Edit Revolve the Axis Line shows a closed padlock to *Bend Center*. Record any dimension Revit added |
| **SV4** | **B - the same sizes WITH the lock.** SV2's three sizes again, `REPORT_FAMILY_FORMS` every form at each, then the type put back | **Every form but the bend revolve reads exactly as in SV2 at the same size** (half a millimetre) - nothing else moved with the axis. The revolve now follows: its bend centre at Y = *Bend Radius* at each size (read the revolve's extents, and look in Edit Revolve once). The family builds at all three - no *"Can't create revolve"*. A form that differs from SV2 is row 5b-1333 again: write down which, by how much, and the dimensions Revit added in SV3 |
| **SV5** | **A revolve with a profile line on its axis** (a drum or a bell) in a new scratch family, `%TEMP%\heron-work\sv\SV Drum.rfa`: a plane through the axis; lock to it | Two locks in one call - the profile line on the axis AND the revolve's axis - both read back locked. Run it a second time: both said as already locked, nothing new, nothing refused |
| **SV6** | **Version 1's cases again** - the card's C# moved, so its old proof no longer covers it. [Group NA](group-na.md)'s scratch family rebuilt on Revit 2024 and its job file [`lock-form-sketch-na-2026-11-10.yaml`](../../tools/jobs/lock-form-sketch-na-2026-11-10.yaml) run with `--release 2024` | NA1 to NA3 answer as on 2026-11-10: four path lines locked; the circle's centre locked to two planes; *"Ring Left, Spigot Y"* refused with nothing locked; *"Ref. Level"* refused as not square to the path. No *"Locking moved"* refusal on a family that has more than one form |

**Promotion waits on SV1, SV3, SV4 and SV6.** SV5 is wanted but does not hold it back. The owner signs
(D-30); nobody else may. The elbow session takes the lock into his own file only after that - or Ajmal PS
locks the axis by hand in Edit Revolve meanwhile.
