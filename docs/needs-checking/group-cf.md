# Needs checking — Group CF

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CF - Area and Volume Computations: the whole dialog read, and set behind the Admin switch (2026-10-06)

**Tracked as GitHub issue [#995](https://github.com/Ajmalpshaik/Heron-AI/issues/995) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `set-area-volume-computations` is PROVEN at version 1 and has not moved (proof 2026-10-18, Project1, Revit 2020, rolled back). `report-area-volume-computations` went from version 1 to version 2 and is PROVEN there (proof 2026-11-24, on M_Desk and Night Rig 1124, Revit 2024). This page's *nothing has run in Revit* is out of date for both. CF1 and CF2 are struck; CF3 to CF8 were not run.

**NOTHING HERE HAS RUN IN REVIT.** Both tools were written on 2026-10-06 after a lookup found nothing
that reads or sets the dialog - the model *Heron loads test* needed Areas and Volumes before its Spaces
had volumes, and the owner set it by hand (row 5b-327). They compile on every release 2020 to 2027 and
were **DRAFT** when this was written (`set-area-volume-computations` is PROVEN version 1 now, signed 2026-10-18; `report-area-volume-computations` is PROVEN version 2, signed 2026-11-24 - the line above has the detail). The owner said the same day not to test them yet: *"keep it there, it is not like
tested"*.

`report-area-volume-computations` reads both tabs and asks for nothing. `set-area-volume-computations`
is **ADMIN** ([D-106](../decisions/D-106.md)) - it runs only while the owner's Admin switch and Changes
are on. So its proof goes through `validate --allow-publish --write`, never `batch-prove`, which sends
nothing declared ADMIN.

**What the proof needs, and why it is not any model:** a test project - **never** *Heron loads test* -
whose Volume Computations still reads **Areas only**, with a few placed, bounded Rooms or Spaces, and the
Gross Building and Rentable schemes; and any family open beside it for the negative. Run with `--in`
naming the project, `HERON_CLIENT_ID=heron-pc`, stdin closed (`</dev/null`). Read the settings with
CF1 first: a project already at Areas and Volumes cannot show CF2's positive.

| # | Run | Look for |
|---|---|---|
| ~~**CF1**~~ | `validate --in "<project>" --negative-in "<family>" report-area-volume-computations` (name last) - read only | Volume Computations and Room Area Computation in the dialog's words, every area scheme including one with no areas, each with its description, Gross Building marked, its area and area-plan counts; the counts of placed rooms and spaces with a volume. Negative: the family - `notAProject`, nothing else. Second route: the dialog itself **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `report-area-volume-computations` v2 proof 2026-11-24 (Night Rig 1124 with the family M_Desk, Revit 2024): positive read the project - Volume Computations *Areas only*, Room Area Computation *At wall finish*, two area schemes; negative the family, `notAProject` true and nothing else. That is this item's read and its negative. The card moved from version 1 to 2 after the item was written. |
| ~~**CF2**~~ | `validate --in "<project>" --allow-publish --write --set "settings=Volume Computations=Areas and Volumes" --negative-set "settings=Room Area Computation=<what CF1 read>" set-area-volume-computations` (name last) | Positive: `changed 1`, *Areas only -> Areas and Volumes* read back, and **a Space's volume above zero** - `spacesWithVolume` above the finding's "before" count. Negative: the setting already as asked - `changed 0`, `alreadyAsAsked 1`, `settingReport` empty, nothing written **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `set-area-volume-computations` is PROVEN at version 1 and has not moved (proof 2026-10-18, Project1, Revit 2020, rolled back): positive `changed 1`, negative `Areas only` asked of a project already at Areas only - `changed 0`, `alreadyAsAsked 1`. |
| **CF3** | CF1 again, straight after CF2 | **The model exactly as CF1 read it** - Areas only still. The rollback is checked by reading, never assumed - a rollback reported as done once left a rename in place ([row 19](../fragment-issues/section-5-rows-001-025.md)) |
| **CF4** | CF2's positive with `Room Area Computation=At wall center` added | The room setting read back moved, and what Revit reports for **Spaces** after it - do Spaces follow the one setting the dialog shows, or keep their own? Unmeasured on every release |
| **CF5** | `settings=New Area Scheme=Heron Proof : made by a proof` | **The first time `ElementTransformUtils.CopyElement` meets an area scheme in front of Heron.** The copy must come back ordinary (not Gross Building), named, described, with **no area plan and no area** brought along - the fragment refuses and rolls back if any came. Unmeasured: the API declares no way to create a scheme, and the copy route is the Revit API forum's, not seen here |
| **CF6** | `Rename Area Scheme=Rentable -> Rentable Heron` and `Area Scheme Description=Gross Building : <text>` | Both read back. **Which parameter holds a scheme's description is a guess** - `ALL_MODEL_DESCRIPTION` - and CF1 says *not read* beside every scheme if the guess is wrong. Fix the one lookup in both fragments before anything else is proved |
| **CF7** | the Admin switch OFF, then `revit_change` asking for Areas and Volumes | Refused by name - the Admin switch is off - and nothing sent. **The owner's switch, turned by him only** |
| **CF8** | CF1 and CF2 on **Revit 2020** and **2027** | The same answers. The members were looked up in each release's reference assembly; nothing was run there |

### Ready to run (2026-12-09)

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #907, row 5b-336.

- **Spaces and the volume switch (row 5b-336).** The question: do Spaces get a volume with Volume Computations
  at *Areas only*? `REPORT_ROOM_SPACE_DATA`'s purpose says yes; row 5b-336 says it was measured no. A saved
  scratch copy of a project with placed, bounded **Spaces** whose Area and Volume Computations reads *Areas
  only*. OWNER: name the copy and the release (Revit 2020 is where CF2 was proved). In a chat:
  1. *"Read the area and volume computations of this project."* Write down `volumeComputation` and
     `spacesWithVolume`.
  2. By hand: Architecture > Room & Area > Area and Volume Computations, set *Areas and Volumes*, OK.
  3. Ask the same sentence again. Write down `spacesWithVolume`.
  4. Undo the setting (Ctrl+Z), and ask once more - it must read *Areas only* again.
  Pass (the card is right): `spacesWithVolume` above 0 at step 1, the same at step 3. Fail (row 5b-336 is
  right): 0 at step 1 and above 0 at step 3 - then the card's purpose words (report-room-space-data,
  *"Spaces compute volume without that switch"*) are corrected by whoever owns the row; the proof stands.

**CF3 to CF8 (issue #995).** Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

Both cards are PROVEN (`report-area-volume-computations` v2, Revit 2024; `set-area-volume-computations` v1,
ADMIN, Revit 2020). The set card is ADMIN, so `batch-prove` never sends it: CF3 to CF7 are `validate` lines
or chat sentences on a **scratch test project whose Volume Computations reads Areas only** - never *Heron
loads test*. `HERON_CLIENT_ID=heron-pc`, `--in "<project>"` (`OWNER:` that project's title; `<family>` is any family open beside it), stdin closed (`< /dev/null`). The Admin switch
and Changes are the owner's to turn on in Heron's Settings.

- **CF3 (read, straight after CF2).** Run CF2's line from the table (`--allow-publish --write`, rolled back),
  then CF1's read: `python mcp/client/heron_bridge_client.py validate report-area-volume-computations --in "<project>" --negative-in "<family>" < /dev/null`.
  **PASS:** Volume Computations still *Areas only*, everything as the read before CF2. **FAIL:** *Areas and
  Volumes* - the rollback did not hold.
- **CF4.** CF2's positive with `Room Area Computation=At wall center` added to `settings`. Look at: the room
  setting read back and what Revit reports for Spaces after it. **RECORD** what Spaces do - no pass or fail is
  written for this one yet.
- **CF5.** `--set "settings=New Area Scheme=Heron Proof : made by a proof"`, rolled back. **PASS:** one new
  ordinary scheme, named and described, no area plan and no area. **FAIL:** anything copied with it (the card
  refuses and rolls back) - record the words.
- **CF6.** Two rolled-back runs: `--set "settings=Rename Area Scheme=Rentable -> Rentable Heron"`, then
  `--set "settings=Area Scheme Description=Gross Building : made by a proof"`. **PASS:** both read back. **FAIL:** *not read* beside a scheme - the description parameter guess
  is wrong; record it as a defect before anything else.
- **CF7 (chat, Admin OFF).** The owner turns Admin off in Settings. Type: *"set Volume Computations to Areas and
  Volumes"*. **PASS:** refused by name - the Admin switch is off - nothing sent, nothing in the undo list.
  **FAIL:** the setting changes.
- **CF8 - Revit 2020 (job file, D-131).**
  `python tools/batch-prove.py tools/jobs/report-area-volume-computations-cf-j12-2026-12-09.yaml --release 2020 --dry-run`
  then with `--session <pid>` and no `--dry-run`, Night Rig 1126 and Night Family open. Dry run here:
  `1 job(s): 1 WOULD RUN`. **PASS:** CF1's answers on 2020; the family `notAProject` and nothing else. The
  set card's 2020 half is already its proof (Project1, Revit 2020).
- **CF8 - Revit 2027: BLOCKED.** No Revit 2025 or later on the owner's PC as it stands (tools/jobs/README.md,
  draft-night-e).
