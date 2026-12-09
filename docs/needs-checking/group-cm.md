# Needs checking — Group CM

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CM - a new family or project from a template, saved where the caller says and opened in a window (2026-10-06)

**Tracked as GitHub issue [#977](https://github.com/Ajmalpshaik/Heron-AI/issues/977) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

`CREATE_FAMILY_DOCUMENT` version 2 saves the new family to the `savePath` the caller names (never over an
existing file), closes the windowless copy the API makes, and opens the saved file in a Revit window.
`CREATE_PROJECT_DOCUMENT` (new, FRG-DOC-039) does the same from a project template; its body is the
family one word for word, held level by `tests/test_new_document_twins.py`. Version 1 left the family in
memory - seen by no window and savable by nothing, because `SAVE_DOCUMENT` never invents a path - so the
parts of Rejin's pipe support were each started by hand ([row 5b-344](../fragment-issues/section-5b-rows-326-350.md)).
`CREATE_FAMILY_DOCUMENT` version 2 is **PROVEN - signed by Ajmal PS on 2026-10-06** on the CM5 record, on his word. `CREATE_PROJECT_DOCUMENT` is **PROVEN - signed by Ajmal PS on 2026-10-20** on the CM6 record.

**Run on 2026-10-06 on Revit 2024 (session 51820)** through `fragment --write` (rolled back - the group
only ever touched the document named by `--in`, and that document was never changed). Every new family
was saved in this session's scratchpad as `HeronNewFam_<letter>.rfa`; no `GM_PipeSupport_*` or `FamilyN`
document was written to. `REPORT_OPEN_DOCUMENTS` was read before and after every run.

| # | Run | Look for |
|---|---|---|
| ~~**CM1**~~ | fragment --in "Project2" create-family-document --write --set "templatePath=Metric Generic Model"… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CM2**~~ | the same with `savePath` = HeronNewFam_A.rfa again — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CM3**~~ | aimed at the document in front (`--in` its own title) — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **MEASURED 2026-10-06, three routes.** |
| ~~**CM4**~~ | `fragment activate-document --set "documentPath=<scratch>\HeronNewFam_G.rfa"` after CM3 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **RAN 2026-10-06:** |
| ~~**CM5**~~ | the record to sign: `validate --in "HeronNewFam_A" --negative-in "HeronNewFam_A" --write --allow-publish create-family-document --set "templatePath=Metric Generic Model" --set "savePath=<scratch>\HeronNewFam_P2.rfa" --negative-set "templatePath=Metric Generic Model" --negative-set "savePath=<scratch>\HeronNewFam_C.rfa"` - HeronNewFam_A and _B reopened first with ACTIVATE_DOCUMENT so the target was a scratch family behind the one in front | **RAN 2026-10-06, SIGNED:** positive saved HeronNewFam_P2 and it became the active window (families 14 to 15); negative refused the existing HeronNewFam_C.rfa, its time stamp still 21:26:04. Fingerprint e4496168a6640651. `heron_validate.py accept create-family-document --by "Ajmal PS"` on the owner's word; second route not run, as for version 1 - **Struck 2026-10-18:** signed, as it says - `create-family-document` PROVEN, fingerprint `e4496168a6640651` in its `fragment.yaml`. |
| ~~**CM6**~~ | `CREATE_PROJECT_DOCUMENT` with a project template by name, and with an existing `.rvt` | **RUN 2026-10-20, Revit 2020 - signed by Ajmal PS, PROVEN.** Run from `Project2`, a document behind the one in front, with the Admin switch on. Given the full path of `Systems-Default_Metric.rte`, it saved `IA Project Proof.rvt` in `%TEMP%\heron-work\materials-ia` and opened it in a window (`created` Document, `openNext` empty). A template named `No Such Template.rte` was refused - *"No template called ... the folder this Revit uses. Give the full path instead - nothing here picks a near match"* - and nothing was saved. The same day, run from the document IN FRONT, it saved `Materials IA Test.rvt` (Group IA's model) but opened no window and gave `openNext`. That is the card's own path, and `accept` read it as empty because `created` stays empty - so the proof is the run from behind, as CM5's was. **Not run:** a short template name, and an existing `.rvt` as the target. **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - RUN 2026-10-20 on Revit 2020 and signed by Ajmal PS as recorded in this row; the card was later merged into create-family-document on 2026-11-01; nothing was run again** |
| **CM7** | CM1 on **Revit 2020** and **2027** | **NOT RUN.** Compiled for all eight releases; `OpenAndActivateDocument(string)`, `NewFamilyDocument`, `NewProjectDocument(string)`, `SaveAs(string, SaveAsOptions)` read off the 2020 and 2027 reference assemblies |
| ~~**CM8**~~ | the two Idling handlers CM3 left registered | Revit holds them until it closes; if one ever fires it reopens HeronNewFam_E or _G, a scratch file. A Revit restart clears them **CLOSED 2026-12-09 (A6, a cloud audit, no Revit) - not a pass: the handlers lived only in Revit 2024 session 51820, and Revit 2024 has run since in other sessions (session 44252 on 2026-10-17, [group DA](group-da.md) DA4), so that Revit has closed and they are gone. Nothing was run here.** |

**Left open in Revit:** HeronNewFam_A, _B, _P1 and _P2 (after the CM5 run; _C, _D, _F and _G had been closed since) - scratch families, safe to close without saving.

### Ready to run (2026-12-09)

Written in a cloud session with no Revit - nothing here has been run.

**CM7 on Revit 2027:** `python tools/batch-prove.py tools/jobs/create-family-document-cm-revit2027-2026-12-09.yaml --release 2027 --dry-run` - ADMIN, so it prints the one `heron_bridge_client.py validate --allow-publish ...` command; type it with **Admin** and **Changes** on, from a scratch document that is NOT the one in front. Fill the paths first and put an existing `HeronNewFam_C.rfa` in `%TEMP%\heron-work\cm7`.

**Look after it, in Revit 2027:** **pass** - *HeronNewFam_2027.rfa* is on disk and open in its own window; the negative left *HeronNewFam_C.rfa*'s time stamp unchanged. **Fail:** no window, or the existing file overwritten. Close the new window without saving.

**CM7 on Revit 2020** is met at card level (the card's proof is Revit 2020). For the look, in chat: *"Make a new family from Metric Generic Model and save it as %TEMP%\heron-work\cm7\HeronNewFam_2020.rfa."* **Pass:** saved and opened in a window.
