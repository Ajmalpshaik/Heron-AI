# Needs checking — Group PM

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PM - a dismissed warning names its elements, and a picture's longest side is the width asked - BUILT, NOT RUN IN REVIT (2026-11-21)

**Tracked as GitHub issue [#1214](https://github.com/Ajmalpshaik/Heron-AI/issues/1214) since 2026-11-21** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** issue [#1112](https://github.com/Ajmalpshaik/Heron-AI/issues/1112), rows
[5b-1889](../fragment-issues/row-5b-1889.md) and [5b-1890](../fragment-issues/row-5b-1890.md), both from field report
[#1051](https://github.com/Ajmalpshaik/Heron-AI/issues/1051) (Revit 2020, 2026-11-19). Ajmal PS allowed `revit/` for
these two rows on 2026-11-21. Built in a cloud container with no Revit: the add-in compiles for every release
(`tools/check-compile.py`, the .NET 10 SDK); the two rules run in `tests/Heron.FailureNote.TestHost`
(`tests/test_failure_note.py`, section 12) and the new `tests/Heron.Picture.TestHost` (`tests/test_picture_fit.py`),
which also read the Revit half as text; the chat's words run in `tests/test_mcp_serves.py` against a stand-in Revit.
**None of it has met a Revit.** Rebuild the add-in and restart Revit first (`python tools/heron-ready.py`). No
fragment card changed, so no proof went stale.

| Change | Files | Row | Checks |
|---|---|---|---|
| Every warning Heron dismisses - and every failure that stops a job - carries the ids Revit named (`ElementId.ToString()`). The verdict names the first 5 of each kind, *"(2 times, 4 elements, element ids 352621, 352622, 352630)"*; `warningsDismissed[].elementIds` lists up to 50, with `elementIdsMore` beside a list cut short; the run record's `warning` line lists them. A warning whose ids could not be read reads exactly as before | `HeronFailureNote.cs` (`Posted.Ids`, `Said.Ids`, `Listed`), `RevitFragment.cs` (`FailureDiscipline.Read`, `WithVerdict`), `mcp/server/heron_run_records.py` | [5b-1889](../fragment-issues/row-5b-1889.md) | PM1, PM2 |
| A picture that comes back taller than the width asked is exported again fitted on its height (`FitDirectionType.Vertical`), so its longest side is the width asked; the reply sends `pictureWidth`, `pictureHeight`, `fittedOn`, and `refitFailed` when Revit refused the second export (the first picture is then sent). The chat's first line says *"1000 px tall"* and one line says why | `HeronPicture.cs` (`Size`, `TooTall`), `RevitCapture.cs` (`Exported`, `ExportOnce`), `mcp/server/heron_inventory.py` | [5b-1890](../fragment-issues/row-5b-1890.md) | PM3, PM4 |
| In a FAMILY, `elements=` hides every model element that was not asked for and whose extent reaches out past a face of the section box, and names it (`hiddenCrossing`). What lies wholly inside the box stays. A project is unchanged | `HeronPicture.cs` (`ReachesOut`), `RevitCapture.cs` (`HideReachingOut`), `mcp/server/heron_inventory.py` | [5b-1890](../fragment-issues/row-5b-1890.md) | PM5, PM6 |

**The models: scratch copies, never a working model** - in `%TEMP%\heron-work\pm`. Revit 2020 first, where both
rows were seen; then Revit 2024. Every picture is a read (its group is always rolled back); PM1 and PM2 are run
through `validate --write`, rolled back. Read the document name on every reply.

**Matched to the recorded proofs, 2026-12-03 (session R6, a cloud session with no Revit; issue #1214).** All six items are add-in changes and no card changed, so no card proof can answer any of them. Nothing is struck; PM1 to PM6 are still owed.

| ID | Do this | Pass looks like |
|---|---|---|
| **PM1** | *A dismissed warning names its elements - Revit 2020, a scratch Generic Model family.* In a chat, `CREATE_FAMILY_FORMS`: one extrusion whose profile has one edge about 1000 mm long and 0.1 mm off horizontal (the field report's cause was a 0.1 mm rounding on 45-degree braces); rolled back. If Revit raises no *"slightly off axis"* warning, write that down and try 0.01 mm - Revit's threshold is not known here | The verdict says *"Revit raised 1 warning ... "Line in Sketch is slightly off axis ..." (N element(s), element id(s) ...)"*, and `warningsDismissed[0].elementIds` holds the same ids as strings. **Write down what each id names** - a form the reply lists, a sketch line, or nothing left in the family once the form is made (a sketch's lines may be consumed by it). The count beside them is as before. Then the same with three such forms in one call: each warning's ids say which of the three it is about **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded in any group, proof or job; the add-in code it checks is still on main (`HeronFailureNote.cs`, `RevitFragment.cs`). |
| **PM2** | *Negative - a write Revit raises nothing on, and a refusal.* The same family: one extrusion with a square profile (no warning); then one Revit refuses - an extrusion with a profile that crosses itself | The square one: no *"Revit raised"* sentence at all, `warningsDismissed` empty, `warnings` 0 - exactly as before. The refused one: *"Revit would not let it through: ..."* - write down whether it names element ids (it does only if Revit named failing elements), and that nothing was kept **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded; this is PM1's negative and runs in the same sitting. |
| **PM3** | *A tall picture fitted on its height - Revit 2020, a scratch copy of a tall, slim family* (the field report's rod hanger, about 760 x 140 mm, or any family much taller than wide). In a chat, `revit_view_image` `view` = *View 1*, `width` = 1000 | The first line says *"1000 px tall"*; a line says *"It is taller than it is wide, so it was fitted on its height: W x 1000 px"*; the picture shows the whole family, not a sliver past the chat's size. Write down W, and the 1000 x 5159 the same view gave before. *Again, nothing was changed* **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded in any group, proof or job; the add-in code it checks is still on main (`HeronPicture.cs`, `RevitCapture.cs`). |
| **PM4** | *Negative - a wide picture, and a plan.* A project's floor plan with its crop on and its annotation crop off, `width` = 1280; then a 3D view wider than tall | Both say *"1280 px wide"* and no line about being fitted on the height - exactly as before. The plan's *"Model position ..."* line is given as it was ([MX19](group-mx.md)); the picture's PNG is 1280 px wide **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded; this is PM3's negative and runs in the same sitting. |
| **PM5** | *A family's parts framed close up - Revit 2020, the PM3 family with a context slab* (an extrusion that runs well past the hanger on two sides). `revit_view_image` `elements` = the small parts' ids (two or three, as `REPORT_FAMILY_FORMS` names them) | *"Hidden from the picture, as they reach out of the frame and were not asked for: <slab id> (form)"* (or its subcategory) and *"They are still in the family."*; the picture shows the parts close up, not the slab. The slab is still in the family after (Revit's Undo list gains nothing). **Negative in the same family:** a small form lying wholly inside the parts' box, not asked for, is still in the picture and not named; and with the slab's own id added to `elements`, the slab is pictured, never hidden **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded; the code it checks is still on main (`HideReachingOut` in `RevitCapture.cs`). |
| **PM6** | *Negative - a project is unchanged.* A scratch copy of the project row 5b-1328 used (*rme_basic_sample_project*), `elements` = three ducts with a wall or a pipe running through the box round them | No *"reach out of the frame"* line, no `hiddenCrossing`; the wall or pipe is in the picture; a floor over the ducts is still hidden and named *"as they lie over them"*, as [row 5b-1328](../fragment-issues/section-5b-rows-1326-1350.md)'s fix does. **Write down** whether the picture zoomed out past the box to the wall - if it did, that is a new row for projects, not a FAIL here **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded; this is PM5's negative. |

**PM5 on Revit 2024, 2026-12-28: FAILED** in another scratch family. What reaches out was named as hidden and was drawn. Repaired in
code, not tested in Revit: [row 5b-2610](../fragment-issues/row-5b-2610.md), and [Group UV](group-uv.md) runs it again.

**After PM1 to PM6 pass**, rows 5b-1889 and 5b-1890 close, and issue #1112 is ticked for both.

### Ready to run (2026-12-09)

Written by session J23 in a cloud session with **no Revit - nothing here has run**. Add-in changes, not cards, so
no job file can run them. First `python tools/heron-ready.py` in the Heron folder, then restart Revit. Revit 2020
first, then Revit 2024. Scratch families and copies in `%TEMP%\heron-work\pm` only.

- **PM1 and PM2 (chat, a new Generic Model family, Revit 2020).** Type: *"Make one extrusion about 1000 mm long
  whose profile has one edge 0.1 mm off horizontal, with CREATE_FAMILY_FORMS, rolled back, and show me the verdict
  and warningsDismissed as they came back."* **Pass (PM1):** *"Revit raised 1 warning ... slightly off axis ...
  (N element(s), element id(s) ...)"* and `warningsDismissed[0].elementIds` the same ids. Write down what each id
  names. No warning raised: write that down and ask again at 0.01 mm. Then *"The same, three such extrusions in one
  call"* - each warning's ids say which one. Then (PM2) *"One extrusion with a square profile, rolled back"* -
  **pass:** no *"Revit raised"* sentence, `warningsDismissed` empty; and *"One extrusion whose profile crosses
  itself"* - **pass:** *"Revit would not let it through"*, nothing kept; write down whether ids were named.
- **PM3 (chat, a tall slim family, e.g. the rod hanger).** Open its View 1. Type: *"Show me View 1 at width 1000."*
  **Pass:** *"1000 px tall"*, a line *"It is taller than it is wide, so it was fitted on its height: W x 1000 px"*,
  the whole family in the picture. Write down W. **Fail:** *"1000 px wide"* and a sliver.
- **PM4 (chat, any project).** A floor plan with crop on and annotation crop off: *"Show me this plan at width
  1280."* Then a 3D view wider than tall, the same. **Pass:** both *"1280 px wide"*, no line about its height, and
  the plan's *"Model position ..."* line as before.
- **PM5 (chat, the PM3 family with a context slab running past it on two sides).** Type: *"List the forms in this
  family"* (REPORT_FAMILY_FORMS), then *"Show me a picture of just <the two or three small parts' ids>."* **Pass:**
  *"Hidden from the picture, as they reach out of the frame and were not asked for: <slab id> ..."* and *"They are
  still in the family."*; Edit > Undo gains nothing. Then a small form wholly inside the box stays in and is not
  named; and with the slab's id added, the slab is pictured, never hidden.
- **PM6 (chat, a scratch copy of rme_basic_sample_project).** Select three ducts with a wall or pipe through them
  and a floor over them. Type: *"Show me a picture of these three ducts."* **Pass:** no *"reach out of the frame"*
  line and no `hiddenCrossing`; the wall or pipe in the picture; the floor hidden and named *"as they lie over
  them"*. Write down whether the picture zoomed out to the wall - that is a new row, not a FAIL.
