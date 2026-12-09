# Needs checking — Group LH

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group LH - a panel schedule template made, or a panel's schedule switched to one: `SET_PANEL_SCHEDULE_TEMPLATE` (2026-11-02)

**Tracked as GitHub issue [#1001](https://github.com/Ajmalpshaik/Heron-AI/issues/1001) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #1001).** Struck: none. Still owed: LH1 - LH6. `set-panel-schedule-template` is PROVEN at version 1 (signed 2026-11-13, P1102 MEP, **Revit 2020**): `make` *Heron Branch* from *Branch Panel*, `changed 1`; negative, a source template that does not exist, refused, `changed 0`; both rolled back. That is the card's D-30 pair, but not LH2's cases. Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

Asked for in the modeller's words: *"what panel schedule templates are in this model"*, *"make a new panel
schedule template from Branch Panel called DB Standard"* and *"set panel DB-1 to use the DB Standard
template"* - Revit's Manage > Panel Schedule Templates, and Change Template on an open panel schedule. No card
made a template or switched one: a grep of `brain/fragments` that day for `PanelScheduleTemplate.Create`,
`CopyFrom` and `GenerateInstanceFromTemplate` found nothing. `CREATE_PANEL_SCHEDULES` picks an existing
template for a schedule view it is **making** and skips a panel that has one - it never makes a template and
never switches one; `REPORT_PANEL_CIRCUITS` reads circuits - look-alikes, not duplicates.

| What | Where | What it does |
|---|---|---|
| `SET_PANEL_SCHEDULE_TEMPLATE` (MODIFY) | [`brain/fragments/set-panel-schedule-template`](../../brain/fragments/set-panel-schedule-template/fragment.yaml) | `action` **make**: a new panel schedule template, a **copy of one the model has** (`fromTemplate`, exact name) under the modeller's name (`templateName`) - `Create` with the source's kind and layout, then `CopyFrom`. `action` **apply**: the **panel schedule** of each panel selected or named by Panel Name (`panelName`) switched to a template the model has (`GenerateInstanceFromTemplate`). No template or panel name is guessed: one not there exactly is refused with the names listed, one differing in capitals named and not taken, two panels with one name both named and neither touched. A new name already used, a panel already on the template, a template of another kind and a panel with **no schedule yet** are skipped and named - making a schedule is `CREATE_PANEL_SCHEDULES`'. Templates, or each schedule's template, before and after; a read-back that disagrees throws, so the whole change rolls back. Never renames, overwrites or deletes |
| `REPORT_ELECTRICAL_SETTINGS` (READ), widened | [`brain/fragments/report-electrical-settings`](../../brain/fragments/report-electrical-settings/fragment.yaml) | A sixth list, `show` **templates**: each panel schedule template's kind (branch panel, switchboard, data panel), the default, and the panel schedules on it by name (`panelScheduleTemplates`). Its other lists are [Group KU](group-ku.md)'s |

**One of a pair.** `REPORT_ELECTRICAL_SETTINGS` answers every question about the templates - which there are,
their exact names and kinds, which schedules use each - so none reaches the write (D-86).

**What is done and what is not.** Both compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-02, a Linux container). Read off the shipped assemblies with
`tools/api-surface --members`: `PanelScheduleTemplate.Create(Document, PanelScheduleType, PanelConfiguration,
string)`, `CopyFrom(Document, PanelScheduleTemplate)`, `GetPanelScheduleType`, `GetTableData`, `IsDefault`,
`IsValidType` and `IsValidPanelConfiguration`, `PanelScheduleData.PanelConfiguration`, and
`PanelScheduleView.GenerateInstanceFromTemplate(ElementId)`, `GetTemplate`, `GetPanel` and
`IsPanelScheduleTemplate` are the same 2020 to 2027. A template is an `Element`, not an `ElementType`, so it
has no `Duplicate`; and no parameter on a panel holds its template - the template belongs to the panel's
schedule view. **Nothing here has run in Revit.** Both cards are DRAFT. **Only Revit can settle** whether
`CopyFrom` carries the source's name over (the name is read back and set again if it does), whether a copy
keeps the source's columns and sections, and what `GenerateInstanceFromTemplate` does to the schedule view
it is called on - the same view or a new one (the panel's schedule is found again either way) - LH2 to LH4.

**Routing.** Measured through `heron_retrieve.find` on fresh scratch stores of the tree at `e827736` without
the change and with it (`model` backend, re-ranker absent; no Revit filter, 2020, 2024 and 2025; every declared
utterance and routing-table sentence in the library, 4,363 with the probes), with and without the host's
question flag. The question reaches `REPORT_ELECTRICAL_SETTINGS` with and without the flag
(`REPORT_PANEL_CIRCUITS` before); the two commands reach the write without it (`REPORT_PANEL_CIRCUITS`, a read,
before). Without the flag no other sentence moved. With it, six write sentences that no read can own -
`CREATE_BEAM_SYSTEM`'s, `CREATE_VIEW_FILTER`'s, `SET_SCHEDULE_SORT_GROUP`'s, `SET_SCHEDULE_OPTIONS`',
`SET_SCHEDULE_APPEARANCE`'s, `SET_SCHEDULE_FILTERS`' and `UPGRADE_FAMILY_FILES`' - moved from one read to
another, or to an ANALYZE or EXECUTE card; none reaches its claimant on either tree. Probes nobody said, so not
declared: *which panel schedule template does DB-1 use* and *change the template on this panel schedule* reach
the write without the flag and `REPORT_PANEL_CIRCUITS` with it.

**The model - Group KU's scratch project** (`electrical-settings-ku`, [KU1](group-ku.md)) in Revit 2020,
never a working model. The job file is
[`tools/jobs/set-panel-schedule-template-lh-2026-11-02.yaml`](../../tools/jobs/set-panel-schedule-template-lh-2026-11-02.yaml)
(`--dry-run` reads it back and sends nothing). Every write is **rolled back** (`validate --write`) except
the one `try-once`, which the modeller keeps or discards. `REPORT_ELECTRICAL_SETTINGS` with `show` templates
before and after every row. Every line below with `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when
two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **LH1** | *Arrange.* In KU's project, write down the panel schedule templates (Manage > Panel Schedule Templates > Manage Templates) - the job file assumes one named **Branch Panel**; place two branch panelboards, Panel Name **DB-1** and **DB-2**; make a panel schedule for DB-1 only; save | The templates the electrical template ships, and DB-1's schedule on one of them **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** The arrangement; nothing recorded. |
| **LH2** | *The D-30 positive, and its negative - THE NEGATIVE FIRST.* The job file's first job | Negative, a new template named **Branch Panel**: `changed` 0, skipped *A panel schedule template is already named "Branch Panel" - left as it is, nothing made.*, `before` and `after` the same. Positive, **DB Standard** from Branch Panel: `changed` 1, *"DB Standard" (branch panel)* in `after`, and opened in Revit it has Branch Panel's columns and sections - and its own name, not "Branch Panel" **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** Not struck, although the card is PROVEN: the positive made a template from *Branch Panel* but did not open it in Revit, and the negative was an unknown source template, not the taken name this item asks (skipped, `changed 0`). |
| **LH3** | *Switching a schedule.* With DB Standard kept once (`try-once`, in a scratch copy): `action` apply, `panelName` DB-1, `templateName` DB Standard; then DB-1 selected with `panelName` left out, `templateName` Branch Panel | `changed` 1 each time; DB-1's schedule opened in Revit shows the template switched; Project Browser > Panel Schedules still ONE schedule for DB-1 **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** `action` apply has no recorded run. |
| **LH4** | *Never guessed, never made.* `action` apply with `panelName` DB-2 (no schedule); `templateName` ZZNOTEMPLATE; the switchboard template the model ships on DB-1; `action` make with `fromTemplate` left out; `action` rename | DB-2 skipped - *has no panel schedule yet* - and no schedule made; refused naming the model's templates; skipped - *a switchboard template and ... a branch panel one*; refused - never guessed; refused - not one of the two things this does. `changed` 0 for each **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** One leg is near the proof's negative (an unknown template), but this item's five cases were not run. |
| **LH5** | *The read.* The job file's second job | Negative, ZZNOTEMPLATE: `panelScheduleTemplates` 0 and *Nothing in the lists read has a name containing "ZZNOTEMPLATE"*. Positive: every template LH1 wrote down, its kind, the default, DB-1's schedule named under its template **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** `report-electrical-settings` is PROVEN at version 2, but its proof read voltages and distribution systems, not panel schedule templates, and not ZZNOTEMPLATE. |
| **LH6** | *Revit 2026 or 2027.* LH2 and LH3's first case again on a project from that release's template | The same answers **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** Needs a Revit 2026 or 2027 project. Nothing recorded. |

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. `set-panel-schedule-template` and `report-electrical-settings` are PROVEN on Revit 2020, so the 2020 job file says ALREADY for both; the 2020 checks are single commands. Each `--write` without `--apply` is ROLLED BACK. Every command with `HERON_CLIENT_ID=heron-pc` set. Model: `electrical-settings-ku` (Group KU), Revit 2020.

| # | Do | Pass | Fail |
|---|---|---|---|
| LH1 | By hand: Manage > Panel Schedule Templates > Manage Templates - write the names down (the commands assume **Branch Panel**); place two branch panelboards, Panel Name **DB-1** and **DB-2**; make a panel schedule for DB-1 only; save | DB-1 has a schedule, DB-2 none | - |
| LH2 | Negative first: `python mcp/client/heron_bridge_client.py fragment set-panel-schedule-template --write --set action=make --set "fromTemplate=Branch Panel" --set "templateName=Branch Panel"`. Then in the chat, on a saved copy: *"make a new panel schedule template from Branch Panel called DB Standard"* - **Keep** if Revit asks, open it in Manage Templates | Negative: `changed` 0, skipped "already named \"Branch Panel\"". Positive: `changed` 1; DB Standard has Branch Panel's columns and sections and its own name | Negative makes a copy; positive named "Branch Panel" or missing sections |
| LH3 | With DB Standard kept (LH2): chat *"set panel DB-1 to use the DB Standard template"* - **Keep** if Revit asks. Then select DB-1 and type *"switch this panel's schedule to the Branch Panel template"* - **Keep** if Revit asks | `changed` 1 each time; DB-1's schedule shows the template switched; Project Browser > Panel Schedules still ONE schedule for DB-1 | A second DB-1 schedule appears, or the template not switched |
| LH4 | Five commands, each `python mcp/client/heron_bridge_client.py fragment set-panel-schedule-template --write` plus: `--set action=apply --set panelName=DB-2 --set "templateName=Branch Panel"`; `--set action=apply --set panelName=DB-1 --set templateName=ZZNOTEMPLATE`; `--set action=apply --set panelName=DB-1 --set "templateName=<the switchboard template LH1 wrote>"`; `--set action=make --set "templateName=X"` (no fromTemplate); `--set action=rename` | `changed` 0 every time: DB-2 has no schedule yet; ZZNOTEMPLATE refused with names; switchboard vs branch skipped; never guessed; rename not one of the two | Any `changed` above 0, or a schedule made for DB-2 |
| LH5 | Negative first: `python mcp/client/heron_bridge_client.py fragment report-electrical-settings --set show=templates --set nameContains=ZZNOTEMPLATE`; then `python mcp/client/heron_bridge_client.py fragment report-electrical-settings --set show=templates` | Negative: `panelScheduleTemplates` 0, "Nothing in the lists read ...". Positive: every template LH1 wrote, its kind, the default, DB-1's schedule under its template | Negative lists anything |
| LH6 | Revit 2026 or 2027 only: the file in Group KU's KU5 line, job `set-panel-schedule-template` - type its three FILL IN first (the 2026 branch template's name). LH3's first case again in the chat | PASS, and LH3 as on 2020 | Any other verdict |
