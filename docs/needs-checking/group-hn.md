# Needs checking — Group HN

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-19 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group HN - when the file on disk was last saved: `REPORT_OPEN_DOCUMENTS` version 3 (2026-10-19)

**Tracked as GitHub issue [#970](https://github.com/Ajmalpshaik/Heron-AI/issues/970) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Found on 2026-10-19 building a 40-floor tower through Heron on Revit 2020. The owner pressed Ctrl+S
twice, but the keys went to the Claude window, so the .rvt on disk stayed from before the build for
about 25 minutes - 10:42, while 124 changes went in after 10:45. `REPORT_OPEN_DOCUMENTS` said only
`[unsaved changes]`, which cannot tell five minutes of work from a whole tower, and the file's modified
time was read by hand. [Row 5b-1218](../fragment-issues/section-5b-rows-1201-1225.md).

**What changed.** [`REPORT_OPEN_DOCUMENTS`](../../brain/fragments/report-open-documents/fragment.yaml)
(FRG-DOC-026, DRAFT) version 3 gives every open project and family that has a file the time its file on
disk was last written, and how long ago, in `fileTimes` - one line, for `familyList`'s reason - with
`[unsaved changes]` beside it. A document with unsaved changes whose file is more than 15 minutes old is a
finding with that time - *"the file on disk is from 10:42 (37 min ago) - everything since is not saved"* -
telling the modeller to click inside the Revit window before Ctrl+S, and `staleFileCount` counts them.
Every output version 2 had is unchanged. The `building-shell` and `family-creation` methods now check a
save with it at step 0 and at each milestone, instead of trusting that a key was pressed.

**What is compiled and what is not run.** The fragment compiles for every release it claims, 2020 to
2027 (`tools/check-fragments-compile.py`, 2026-10-19). **None of it has run in Revit.** The time is .NET's
`File.GetLastWriteTime` on the document's `PathName`, no Revit call - so what is unproved is whether
Revit's own save moves that time as Explorer shows it, and whether `IsModified` is false straight after.

**A SCRATCH PROJECT AND A SCRATCH FAMILY, never a working model**, with Heron on the PC updated to the
merge of this change. In Revit 2020 first: a project from the default metric template saved as
*Heron Save Time.rvt*, and a family from *Metric Generic Model.rft* saved as *Heron Save Time.rfa* -
both saved, closed, and left **more than 15 minutes** before HN1, so that their files are old. Then open
both.

| # | Run | Look for |
|---|---|---|
| **HN1** | Draw one wall in *Heron Save Time*, do not save, and `revit_read` capability `REPORT_OPEN_DOCUMENTS` | `fileTimes` names *Heron Save Time* with `file written HH:mm, N min ago  [unsaved changes]`, the time its file was saved before the 15 minutes; the family, open and unchanged, beside its own time with no `[unsaved changes]`; `staleFileCount` 1; a finding *"the file on disk is from HH:mm (N min ago) - everything since is not saved"* that says to click inside the Revit window before Ctrl+S. **The D-30 positive** |
| **HN2** | Click inside the Revit window, Ctrl+S, then the same read at once | *Heron Save Time*'s time is now - `under a minute ago` - with no `[unsaved changes]`; `staleFileCount` 0 and no "not saved" finding. **The D-30 negative**: a save that reached the disk is never called stale |
| **HN3** | HN1 and HN2 on the family: a reference plane added in *Heron Save Time.rfa*, the read; then Ctrl+S in that window and the read again | The family in `fileTimes` with its .rfa's time, named in the finding, then `under a minute ago` and gone from it - a family is checked exactly as a project |
| **HN4** | After HN2, draw one more wall and read at once | `[unsaved changes]` beside a time under a minute old, `staleFileCount` 0, no "not saved" finding - recent unsaved work is not called stale |
| **HN5** | *The day's own case.* Make a change, wait 15 minutes, click in the chat window and press Ctrl+S there, then read | Still in the finding with the old time - the keys did not reach Revit, and the read says so where `[unsaved changes]` alone could not |
| **HN6** | HN1 and HN2 once on Revit 2024 and once on 2027 | The same answers - nothing in version 3 is a Revit call, so a difference is the save itself |
| **HN7** | Second route: Windows Explorer's Date modified on *Heron Save Time.rvt* and *.rfa*, beside each read | The same time as `fileTimes`, to the minute, every time |
| **HN8** | *Watching, not a proof.* A chat builds a small shell from `building-shell` in a saved scratch project | At step 0 and at each milestone it asks the modeller to click inside Revit and press Ctrl+S, then reads `REPORT_OPEN_DOCUMENTS` and says whether the file's time moved - never takes the save on trust |

### Ready to run (2026-12-09)

*Written by session J4 for issue [#970](https://github.com/Ajmalpshaik/Heron-AI/issues/970) - a cloud session, no Revit, nothing run, nothing struck. Every step is taken from the row above it; where a value needs the model it reads `OWNER:`. The switches are turned on and off only in Heron's Settings window (Heron > AI Bridge > Settings, [D-150](../decisions/D-150.md)); they are off at every Revit start and a line in Heron's settings file never turns one on ([D-166](../decisions/D-166.md)).*

Revit 2020 first; *Heron Save Time.rvt* and *Heron Save Time.rfa* made, saved, closed and left over 15 minutes, then both opened, as above. `REPORT_OPEN_DOCUMENTS` is DRAFT v3 and takes nothing but the model, so it has **no batch job** (tools/jobs/README.md, *Cards with no batch job*); HN1 and HN2 are one `validate` run with its own pause between the legs:

```
HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate --in "Heron Save Time" --out brain/proof-drafts/runs/report-open-documents-hn.json report-open-documents
```

- **HN1** - Before the command: draw one wall in *Heron Save Time*, do not save. The positive leg runs. PASS: `fileTimes` shows *Heron Save Time* with the old time and `[unsaved changes]`, the family with no `[unsaved changes]`, `staleFileCount` 1, the *"the file on disk is from HH:mm ... not saved"* finding telling you to click in Revit before Ctrl+S.
- **HN2** - At the **NEGATIVE CASE** prompt: click inside the Revit window, Ctrl+S, then Enter. PASS: `under a minute ago`, no `[unsaved changes]`, `staleFileCount` 0, no "not saved" finding. FAIL: a save that reached the disk still called stale.
- **HN3** - In the chat, *Heron Save Time.rfa* in front: add a reference plane; type *"which open documents are unsaved?"* (`REPORT_OPEN_DOCUMENTS`); Ctrl+S in that window; ask again. PASS: the family named with its .rfa time, then `under a minute ago` and gone from the finding.
- **HN4** - After HN2, draw one more wall; ask at once. PASS: `[unsaved changes]` beside a time under a minute old, `staleFileCount` 0, no finding.
- **HN5** - Make a change, wait 15 minutes, click in the CHAT window and press Ctrl+S there, then ask. PASS: still in the finding with the old time.
- **HN6** - The validate run (HN1, HN2) again on Revit 2024 and on 2027. PASS: the same answers.
- **HN7** - Beside each read, Windows Explorer's Date modified on both files. PASS: the same time as `fileTimes`, to the minute.
- **HN8** - Watching. In a saved scratch project type: *"build a small shell - two levels and four walls"*. PASS: at step 0 and each milestone it asks you to click in Revit and Ctrl+S, then reads the file's time - never takes the save on trust.
