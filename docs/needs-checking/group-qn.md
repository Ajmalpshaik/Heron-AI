# Needs checking — Group QN

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group QN - the Changes question opens in front of Settings, and a press that changed nothing is said - BUILT, NOT RUN IN REVIT (2026-11-24)

**Tracked as GitHub issue [#1370](https://github.com/Ajmalpshaik/Heron-AI/issues/1370) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**LOCAL work - it needs Revit on the owner's PC.** A cloud session cannot run any of it.

**Why:** [row 5b-2019](../fragment-issues/row-5b-2019.md), issue [#1343](https://github.com/Ajmalpshaik/Heron-AI/issues/1343).
On Revit 2024 (Tower 171) Changes did not stay on twice. Every Heron window was owned by Revit's main window, so
the *Turn Changes on?* question was a sibling of the Settings window, not its child, and could open behind it; an
Esc pressed at a window that would not answer then answered the hidden question *leave it off*. Changed in
`revit/Heron.Revit.Addin`, compiled for Revit 2020 to 2027 (`tools/check-compile.py`), **not tested in Revit**:

- `HeronWindowStyle.ShowModal` - a Heron window opened while another is up is owned by it, centred on it, and
  brought to the front once drawn (never Topmost). The Settings window and every switch question use it.
- `HeronSettingsWindow.Press` - a press after which the switch reads as it did before, with nothing failed, shows
  an amber line: *"Changes is still OFF - nothing changed. To change it, press OFF again and answer the question
  that opens in front of this window."*
- The refusal and `revit_health`'s line say where the switch is inside Settings - *Changes at the top, then Admin,
  then Publish; the button beside it reads OFF* (kernel test and `tests/test_config_and_health.py`).

Run on any model - nothing in the model changes; restart Revit first so all three switches are off.

**Matched to the recorded proofs, 2026-12-03 (session R8, a cloud session with no Revit; issue #1370).** Group QN is about the add-in's windows, so no card proof can answer it. Searched `docs/`, `tools/` and `brain/` for any run record of QN1 to QN6 outside this file: none. All six items are still owed; nothing is struck.

| ID | Do this | Pass looks like |
|---|---|---|
| **QN1** | Heron > AI Bridge > Settings; press **OFF** beside Changes. | *Turn Changes on?* opens **on top of and centred on** the Settings window. Click on Revit behind, then on Settings: the question stays in front of Settings. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code, not a card: no proof exists to match, and no run record of it exists outside this file. |
| **QN2** | With the question open, press **Esc**. | The question closes; Settings shows the amber line *"Changes is still OFF - nothing changed. ..."*; the row still reads OFF. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code, not a card: no proof exists to match, and no run record of it exists outside this file. |
| **QN3** | Press OFF beside Changes again, choose **Turn on**. | The row reads ON (red); no amber line. `revit_health` says *Changes ON, Admin off, Publish off*. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code, not a card: no proof exists to match, and no run record of it exists outside this file. |
| **QN4** | Press OFF beside Admin, choose **Leave off**. | Amber line *"Admin is still OFF - nothing changed. ..."*; `revit_health` still says *Admin off*. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code, not a card: no proof exists to match, and no run record of it exists outside this file. |
| **QN5** | Ask a chat to change something with Changes off. | The refusal says *"Changes at the top, then Admin, then Publish ... reads OFF: press it"*. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code, not a card: no proof exists to match, and no run record of it exists outside this file. |
| **QN6** | *Admin and Publish stay off* - row 5b-2019's finding. Restart Revit; in Settings press OFF beside Changes, then press **Esc** at the question. Then `revit_health`. | Changes, Admin and Publish all read OFF in Settings and in `revit_health`. The code turns Admin or Publish on only from its own row's question; ON here would be a defect - record it as a new row. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** This is add-in code, not a card: no proof exists to match, and no run record of it exists outside this file. |

### Ready to run (2026-12-09)

Prepared 2026-12-09 in a cloud session with no Revit (J31) - **NOT RUN, nothing here is a result.** No job file
can settle these: they are the add-in's windows, so they are the owner's eyes. Any model, any release - **restart
Revit first** so Changes, Admin and Publish are all OFF. Write the release and the date into each row above.

| Check | Do | Pass | Fail |
|---|---|---|---|
| QN1 | Heron > AI Bridge > Settings; press OFF beside Changes. Click on Revit behind, then on Settings | *Turn Changes on?* opens on top of Settings, centred on it, and stays in front of Settings | It opens behind Settings, off-centre, or drops behind |
| QN2 | With that question open, press **Esc** | The question closes; amber line *"Changes is still OFF - nothing changed. ..."*; the row reads OFF | No amber line, or the row reads ON |
| QN3 | Press OFF beside Changes again; choose **Turn on**. Then in the chat: *"Heron health"* | Row reads ON (red), no amber line; `revit_health` says *Changes ON, Admin off, Publish off* | Row still OFF, or Admin/Publish on |
| QN4 | Press OFF beside Admin; choose **Leave off**. Then *"Heron health"* | Amber line *"Admin is still OFF - nothing changed. ..."*; health still *Admin off* | No amber line, or Admin on |
| QN5 | Restart Revit (all OFF). In the chat, select any wall: *"Set this wall's Comments to QN5."* | Refused, saying *"Changes at the top, then Admin, then Publish ... reads OFF: press it"*; nothing changed | Written, or a refusal without where the switch is |
| QN6 | Restart Revit. Settings > press OFF beside Changes > **Esc** at the question. Then *"Heron health"* | Changes, Admin and Publish all OFF in Settings and in `revit_health` | Admin or Publish ON - a defect: record it as a new row (D-187) |
