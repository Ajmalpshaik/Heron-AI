# Needs checking — Group MF

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group MF - Manage > Structural Settings and Structure > Reinforcement Settings - read both dialogs, and change either for the whole model, read back before and after: `REPORT_STRUCTURAL_SETTINGS`, `SET_STRUCTURAL_SETTINGS`, `SET_REINFORCEMENT_SETTINGS` (2026-11-02)

**Tracked as GitHub issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`set-reinforcement-settings` PROVEN, version 1; `set-structural-settings` PROVEN, version 1;
`report-structural-settings` DRAFT, version 1. Where this page gives a card named here another status or
version, that was true when it was written. No check is struck by this: a card's proof is one recorded run,
and each row asks its own.

Asked for in the modeller's words: *"what are the structural settings"*, *"set the beam symbolic cutback
distance to 50 mm"*, *"set the brace symbol to show above and below"*, *"change the column connection symbol
plan offset"*, *"what are the reinforcement settings"*, *"turn on rebar shape defines hooks"*, *"set the rebar
rounding to 5 mm"*, *"include hooks in rebar shape definition"*. Nothing in Heron read or changed either
dialog: `brain/heron_retrieve.py` on a scratch store sent the two questions to `SET_VIEW_UNDERLAY` and
`PLACE_AREA_REINFORCEMENT` (writes) without the host's question flag, and the changes to
`SET_FRAMING_END_EXTENSION`, `SET_VIEW_UNDERLAY`, `PLACE_STRUCTURAL_CONNECTIONS`, `LIST_REBAR_TYPES` and
`CREATE_REBAR_BAR_TYPE`. `LIST_REBAR_TYPES` (PROVEN) reads one Reinforcement Setting beside the rebar types
and was left untouched; `SET_FRAMING_END_EXTENSION` shortens chosen beams, which is not the symbolic cutback.

| What | Where | What it does |
|---|---|---|
| `REPORT_STRUCTURAL_SETTINGS` (READ) | [`brain/fragments/report-structural-settings`](../../brain/fragments/report-structural-settings/fragment.yaml) | Reads **both dialogs** in the names the two writes take: symbolic cutback distance (brace, beam/truss, column), brace parallel line offset, show brace above / below with their symbols, kicker brace symbol, boundary condition symbol spacing and the four boundary condition symbols, loads display scaling (2024+), steel boundary setback (2026+); hooks and end treatments in the rebar shape definition, host structural rebar, rebar presentation in view and section, rebar and fabric rounding with methods and the unit Revit holds them in, varying length suffix, numbering. Says the Connection Symbols are not readable through the API |
| `SET_STRUCTURAL_SETTINGS` (ADMIN) | [`brain/fragments/set-structural-settings`](../../brain/fragments/set-structural-settings/fragment.yaml) | A table of `name=value` - cutbacks, parallel line offset and symbol spacing in millimetres, show brace above / below / both, the brace, kicker and boundary condition symbol types by name, loads display scaling (2024+). A **connection symbol** is refused by name - no API on any release - and sent to the dialog |
| `SET_REINFORCEMENT_SETTINGS` (ADMIN) | [`brain/fragments/set-reinforcement-settings`](../../brain/fragments/set-reinforcement-settings/fragment.yaml) | A table of `name=value` - hooks and end treatments in the rebar shape definition, host structural rebar, rebar presentation in view / section, rebar and fabric total / segment length rounding in millimetres (`rebar rounding` = both) and their methods, the varying length suffix |

Both writes: everything parsed before anything is written, so a bad entry changes nothing; a setting **Revit**
refuses is answered with Revit's own words, every setting already written in that call put back, `refused`
says NOTHING WAS CHANGED; a put-back that fails throws and the caller's transaction rolls back. `before` and
`after` read every setting back; one that reads back different throws.

**Why ADMIN.** Graded as `SET_PROJECT_UNITS` and `SET_AREA_VOLUME_COMPUTATIONS` are
([D-106](../DECISIONS.md)): both dialogs are how the project is set up for everybody - every plan view's
framing symbols, which Rebar Shape every new bar is matched to, the length every rebar schedule prints. So
neither write can be sent by `batch-prove` or `try-once`; each is proved by name with the owner's Admin
switch on.

**What is done and what is not.** All three compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-02, a Linux container). Every Revit member was read off the
shipped assemblies of all eight with `tools/api-surface --members`; the per-release members are named in
each card's `compatibility-note`. **Nothing here has run in Revit.** All three are DRAFT. **Only Revit can
settle**, and MF2-MF4 record: whether the cutback distances and parallel line offset are model lengths in
feet (as converted) rather than paper distances; which unit the rounding manager names and whether the
rounding values are held in it; Revit's words when it refuses *include hooks in rebar shape definition* in a
model with rebar; and what a family document gives the read.

**Routing.** Measured through `heron_retrieve.find` on fresh scratch stores of the tree at `65062d4` and of
this change, Revit 2024, with and without the host's question flag (the `READ` ceiling), over every declared
utterance and routing-table sentence of a live card and fourteen probes (4,459 sentences). Every sentence the
three cards declare reaches its card by identity; the two questions reach `REPORT_STRUCTURAL_SETTINGS` with
and without the flag. No other card's declared sentence lost the card it reached. Four made-up question
probes reach the writes without the flag (the read with it), and *"put it back"* flipped again between two
cards that do not claim it - [row 5b-1433](../fragment-issues/section-5b-rows-1426-1450.md), OPEN.

**The model - a scratch project from the metric structural template, any release.** Never a working model.
Every run below is rolled back except MF1's arrangement. The job file is
[`tools/jobs/structural-settings-mf-2026-11-02.yaml`](../../tools/jobs/structural-settings-mf-2026-11-02.yaml)
(the read only; `--dry-run` reads it back and sends nothing). Every line below with
`HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **MF0** | *Open.* Any release 2020 to 2027, a new project from the metric structural template saved as "Heron MF Structure"; a beam family saved as "Heron MF Beam Family"; Changes and Admin on at the ribbon | The title bar names the scratch project |
| **MF1** | *Arrange, and KEEP it.* One beam, one brace and one column on Level 2. Save. A copy "Heron MF Rebar" with one bar in a concrete beam (`PLACE_BEAM_REBAR`). `REPORT_STRUCTURAL_SETTINGS` in each - write down every value | The values recorded, and the same in the two dialogs |
| **MF2** | *The read's D-30 pair.* The job file | Positive: both strings read as the dialogs show. Negative (the family): **record** what Revit gives |
| **MF3** | *SET_STRUCTURAL_SETTINGS, NEGATIVE FIRST.* `validate set-structural-settings --in "Heron MF Structure" --allow-publish --write --set "settings=beam/truss cutback=50" --negative-set "settings=beam/truss cutback=50 ft"`; then `show brace=above and below`, `column connection symbol plan offset=10`, a name twice, `loads display scaling=yes` | Negative: changed 0, *not a distance in millimetres*, settings as MF1. Positive: changed 1, `after` *beam/truss cutback 50 mm*; the beam's line at Coarse stops 50 mm short. The connection symbol refused by name. **Record** whether 50 mm reads back as 50 mm **Run 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), not *Heron MF Structure* but *House Scratch 1042* (a copy of the ARCHITECTURAL sample `rac_basic_sample_project.rvt`), for issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903), Admin on, every run rolled back** (`validate --allow-publish --write`, then `fragment`): negative `beam/truss cutback=50 ft` - changed 0, refused *"beam/truss cutback \"50 ft\" is not a distance in millimetres. NOTHING WAS CHANGED."*; positive `beam/truss cutback=50` - changed 1, `before` *"... beam/truss cutback 2.5 mm ..."*, `after` *"... beam/truss cutback 50 mm ..."* - **50 mm reads back as 50 mm**; `show brace=above and below` changed 2; `column connection symbol plan offset=10` refused *"Revit's Connection Symbols ... cannot be set through the Revit API on any release 2020-2027 ..."*; a name twice refused *"beam/truss cutback is named more than once, so NOTHING WAS CHANGED"*; `loads display scaling=yes` refused *"is Revit 2024 and later. NOTHING WAS CHANGED."* Not struck: no beam here, so the line at Coarse was not looked at. |
| **MF4** | *SET_REINFORCEMENT_SETTINGS, NEGATIVE FIRST.* `validate set-reinforcement-settings --in "Heron MF Structure" --allow-publish --write --set "settings=rebar rounding=5" --negative-set "settings=rebar rounding=5 in"`; then in "Heron MF Rebar" `include hooks in rebar shape definition=<the opposite of MF1's>` | Negative: changed 0, nothing changed. Positive: both rebar roundings *5 mm*, and Structure > Reinforcement Settings > Rounding shows 5 mm - **record** the unit the read names. The rebar model: **record** Revit's refusal, and that nothing changed **Run 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), not *Heron MF Structure* but *House Scratch 1042* (a copy of the ARCHITECTURAL sample `rac_basic_sample_project.rvt`), for issue [#903](https://github.com/Ajmalpshaik/Heron-AI/issues/903), Admin on, every run rolled back:** negative `rebar rounding=5 in` - changed 0, refused *"rebar rounding \"5 in\" is not a rounding in millimetres. NOTHING WAS CHANGED."*; positive `rebar rounding=5` - **Revit refused it here**: *"Revit refused rebar total length rounding = 5 mm: IsActiveOnElement property is false. NOTHING WAS CHANGED - nothing had been written yet."* (`before` read *"include hooks in rebar shape definition yes; ... host structural rebar yes ..."*). On an architectural sample the rounding is not active; MF0's structural template is still the place for the positive. Not struck. |
| **MF5** | *The read's tracking negative.* MF3's and MF4's positives as a rolled-back setup, then `REPORT_STRUCTURAL_SETTINGS` | Exactly beam/truss cutback 50 mm and the two rebar roundings 5 mm changed, every other value as MF1 |

### Run record - 2026-11-14 night, Revit 2024 (session 3592), the owner asleep

`tools/jobs/structural-energy-settings-reads-revit2024-2026-11-14.yaml`, its first job: `REPORT_STRUCTURAL_SETTINGS` on
*Heron MG Analytical* (Heron-made from Revit 2024's metric structural analysis template, `%TEMP%\heron-work\mg`) in
place of *Heron MF Structure*, and Group NK's scratch family *Heron Flag Test* in place of *Heron MF Beam Family*.
Verdict `NEG NOT EMPTY` - as the job file foresaw.

| # | Result | What was seen |
|---|---|---|
| MF2 | **Recorded, as the row asks - not a proof** | Positive, the project: `settingsRead 32`, *"Structural Settings - Symbolic cutback distance: brace cutback 2.5 mm, beam/truss cutback 2.5 mm, column cutback 1.5 mm \| Brace symbols: parallel line offset 2.5 mm, show brace above yes (brace above symbol 'M_Connection-Brace-Parallel: M_Connection-Brace-Parallel') ..."* and *"Reinforcement Settings - General: include hooks in rebar shape definition yes ..."*. Negative, the family: **Revit gives a family structural settings too** - `settingsRead 16`, *"brace cutback 1.06 mm, beam/truss cutback 1.06 mm, column cutback 1.19 mm ... brace above symbol none ..."*, no reinforcement string. A third document, *Heron Reads Test* (architectural template): `settingsRead 32`, *"brace cutback 2.5 mm, beam/truss cutback 2.5 mm, column cutback 1.5 mm ... show brace above no (brace above symbol none)"*. Three documents, three different answers - each read from the document asked, none fallen back to another. The dialog figures are the owner's eye (Manage > Structural Settings) |
| MF5 | **NOT RUN** | The tracking setup is `SET_STRUCTURAL_SETTINGS` and `SET_REINFORCEMENT_SETTINGS`, both ADMIN, and a setup step declared ADMIN is refused whatever the flags |

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit (J13, issue #903). **Nothing here was run.** No job file: `report-structural-settings` (DRAFT) cannot come back empty in a project, so its negative is TRACKING (D-53) - a change made under it - and the two writes are ADMIN (PROVEN 2026-11-14, P1102 STR, Revit 2020), which `batch-prove` never sends and a setup step may not be. The 2026-11-02 job file's negative (the family) was run on 2026-11-14 and gives `settingsRead 16`, so it cannot be a D-30 negative. Any release 2020-2027; Revit 2020 is the release the writes are proved on. Every command with `HERON_CLIENT_ID=heron-pc`, `--session <pid>` when two Revits are open, and `< /dev/null`.

- **MF0 - by hand.** New project from the metric STRUCTURAL template, saved as "Heron MF Structure" under `%TEMP%\heron-work`; a beam family saved as "Heron MF Beam Family". On the ribbon: Changes and Admin ON.
  - PASS: the title bar names Heron MF Structure.
- **MF1 - by hand, then a read.** One beam, one brace and one column on Level 2. Save. Save a copy "Heron MF Rebar" and, there, put one bar in a concrete beam (by hand, Structure > Rebar, or `PLACE_BEAM_REBAR` through the chat with Keep). Save. In each project: `python mcp/client/heron_bridge_client.py fragment --in "Heron MF Structure" report-structural-settings` (then `--in "Heron MF Rebar"`).
  - PASS: every value written down, and the same as Manage > Structural Settings and Structure > Reinforcement Settings show.
- **MF2 - the read, positive.** The MF1 read on "Heron MF Structure" IS the positive: compare `structuralSettings` and `reinforcementSettings` with the two dialogs, value by value. Its negative is MF5.
  - FAIL: any value the dialog shows differently, or a unit that is not the dialog's.
- **MF3 - what is left: the look.** On "Heron MF Structure", Admin ON, in the chat: *"set the beam symbolic cutback distance to 50 mm"*. Keep. In "FloorPlan: Level 2" at Coarse look at the beam's single line.
  - PASS: the line stops 50 mm short of the column. FAIL: no change, or a change of 50 mm on paper (scaled), not 50 mm in the model. Then Ctrl+Z.
- **MF4 - the positive on a structural template, and the rebar model.**
  - `python mcp/client/heron_bridge_client.py validate --in "Heron MF Structure" --allow-publish --write --set "settings=rebar rounding=5" --negative-set "settings=rebar rounding=5 in" set-reinforcement-settings`
  - `python mcp/client/heron_bridge_client.py validate --in "Heron MF Rebar" --allow-publish --write --set "settings=include hooks in rebar shape definition=<the opposite of MF1's>" --negative-set "settings=rebar rounding=5 in" set-reinforcement-settings` - type MF1's opposite (yes or no) in place of the brackets.
  - PASS: negative `changed` 0; positive both rebar roundings 5 mm, and Structure > Reinforcement Settings > Rounding shows 5 mm - write down the unit the read names. In "Heron MF Rebar": Revit's refusal written down word for word, and nothing changed. FAIL: "IsActiveOnElement property is false" again on the structural template (then the rounding is off in that template too - record it).
- **MF5 - the read's tracking negative.** On "Heron MF Structure": run the MF1 read; then in the chat *"set the beam symbolic cutback distance to 50 mm"* and *"set the rebar rounding to 5 mm"*, Keep both; run the read again; then Ctrl+Z twice and run it a third time.
  - PASS: between run 1 and 2 exactly beam/truss cutback 50 mm and the two rebar roundings 5 mm changed, every other value the same; run 3 equals run 1. FAIL: any other value moved, or a value that did not follow the change.
