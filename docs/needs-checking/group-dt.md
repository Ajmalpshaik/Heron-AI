# Needs checking — Group DT

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-13 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DT - colour schemes: APPLY_COLOR_FILL_SCHEME version 2 and REPORT_COLOR_FILL_SCHEME, the read and the check (2026-10-13)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Found while styling the futuristic-house plans in Project2 (Revit 2020.2): Heron could not colour a plan
by room name, and `heron_lookup` offered three other tools. [Row 5b-447](../FRAGMENT-ISSUES.md) has the
measurements.

**What changed.** [`APPLY_COLOR_FILL_SCHEME`](../../brain/fragments/apply-color-fill-scheme/fragment.yaml)
version 2 (FRG-VIEW-110, widened, DRAFT): several views or a view template; a colour band (vivid, pastel,
neon) and/or a colour per value; a scheme named in `schemeToUse`, used if there and made by copying if not;
the legend beside the crop region, at a point in millimetres, or none; and `clearScheme`. Every new input
is EMPTY (the bool absent) for version 1's behaviour, and the one job file that runs the card passes them
empty. **New:** [`REPORT_COLOR_FILL_SCHEME`](../../brain/fragments/report-color-fill-scheme/fragment.yaml)
(FRG-VIEW-136, READ, DRAFT) - each view's scheme per category, every row and colour, the legends, and the
checks: a coloured plan with no legend, two rows in one colour, values shown with no row, rows nothing
uses, a template that holds the scheme. A new card rather than a widening because a read must run with no
transaction and no Changes switch; the card's comments say so.

**Both declare 2020 to 2027 and compile on all eight** (`tools/check-fragments-compile.py`). The writes are
2022 and later: 2020's API has no colour scheme type at all, 2021's has no legend, so those releases refuse
in plain words and change nothing.

**What was run, and it is NOT a proof of the colouring.** Revit 2020.2, a new scratch project "Project1"
(session 18392, 2026-10-13), never saved: walls and two rooms (Living, Kitchen) built with
`CREATE_WALL`, `PLACE_ROOM_AT_POINT` and `WRITE_ELEMENT_PARAMETERS`; the plan "1 - Mech" copied with
`DUPLICATE_VIEW` and renamed "Level 1 - Colour Test". On the copy, Rooms by Name: refused in plain words,
naming the model's 9 colour schemes and the steps in Revit's own dialog. Negatives, each refused before
any write: a parameter rooms do not carry, the Level 2 plan with no rooms, `colours` Kitchen=300,0,0,
`legend` beside, and `clearScheme`. **3,184 elements before and after.** `REPORT_COLOR_FILL_SCHEME` on the
copy and the original read 0 legends and said which scheme a view shows is not readable in 2020. A
scratch probe found the plan's "Color Scheme" property is a parameter with no value (`StorageType.None`)
and the scheme elements expose no category or parameter - there is no 2020 route to wire.

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DT1** | **Revit 2022 or later** (2024, 2026 and 2027 are on the PC): a scratch project with rooms; copy a plan with `DUPLICATE_VIEW`; `APPLY_COLOR_FILL_SCHEME` on the COPY, Rooms, Name, the three strings empty | `schemeApplied` true, `viewsChanged` 1, one row per room name with its RGB, `legendsInView` 1. Then `REPORT_COLOR_FILL_SCHEME` on the copy AND the original: the copy lists the same rows; the original reads as it did before **Proof read 2026-12-03 (R2, a cloud session, no Revit) - RE-RUN ON THE MERGED CARD. duplicate-view was merged into duplicate-views on 2026-11-01 (DEPRECATED), so this row's call cannot be made as written; if the case is still wanted it runs on duplicate-views.** **Deep read 2026-12-03 (D4, a cloud session, no Revit).** The apply half has a recorded run: `apply-color-fill-scheme` v2 is PROVEN (2026-10-23, Ajmal PS, N23 Snowdon HVAC 2024, Revit 2024, rolled back) - Spaces by Name on plan L2, `schemeApplied true`, `viewsChanged 1`, 20 rows with their RGB, `legendsInView 1`. It ran on Spaces, not Rooms, on the plan itself, not a copy. The report half never ran on a release that can read a scheme: `report-color-fill-scheme`'s one proof is Revit 2020, where it says the scheme cannot be read. Not struck. |
| **DT2** | The same copy, `colours` "pastel; Kitchen=255,200,200" | every row on the pastel steps and Kitchen 255,200,200, each read back; when another view shows the scheme, the colours go on a COPY and `findings` says so **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The v2 proof asked no colours (`askedColours 0`). |
| **DT3** | `schemeToUse` "TRG Rooms Presentation" with Name, run twice | made by copying the first time, USED the second - no "(2)" **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The v2 proof named no scheme (`namedExplicitly false`) and ran once. |
| **DT4** | `legend` "12000,4000" where a legend is already there, then `legend` none on a second plan | the legend moved to that point and read back; no legend placed on the second **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The v2 proof placed its legend by default (`legendMode default`); no point was given and no legend moved. |
| **DT5** | `clearScheme` true on the copy | the Rooms scheme reads back as none, the copy's Rooms legend gone, the scheme element still in the model, every other view unchanged **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The v2 proof ran with `clearScheme false`. |
| **DT6** | A plan whose view template holds the colour scheme; then the request naming THE TEMPLATE as the view | the plan refused naming the template and how many views follow it; the template takes the scheme, with a note that a template carries no legend **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The proof's plan L2 carries the view template Mechanical Plan and the scheme was applied on the plan (`schemeApplied true`). No template that holds the scheme, and no template named as the view. |
| **DT7** | The negatives on 2022+: a parameter rooms do not carry; the {3D} view; `clearScheme` on a plan with nothing to clear | each refused before any write, the element count unchanged **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The v2 proof's negative was a category the view cannot take (Walls: *It takes: Ducts, HVAC Zones, Pipes, Rooms, Spaces. Nothing was changed.*, Revit 2024). That is none of this item's three: a parameter rooms do not carry, the 3D view, `clearScheme` with nothing to clear. |
| **DT8** | `REPORT_COLOR_FILL_SCHEME`'s checks: delete the legend by hand, give two rows one colour | the missing legend and the shared colour each named in `findings` **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** `report-color-fill-scheme`'s only proof is Revit 2020 (2026-10-22, Heron Capture Test), where it reports that the scheme cannot be read. Its checks - a deleted legend, a shared colour - need Revit 2022 or later and never ran. |
| **DT9** | **Revit 2021** - no Revit 2021 is on this PC | the plain refusal, as on 2020. Compiled only **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No Revit 2021 on the PC and no recorded run of either card on 2021. Compiled only. |
| **DT10** | **After the merge**, with the main checkout fast-forwarded - the shared store then rewrites the changed card's row and adds the new one by itself (`heron_scope.refresh`, row 5b-406): `heron_lookup` "colour the rooms by name" with Revit 2020 connected | `APPLY_COLOR_FILL_SCHEME`, no longer filtered out; "which colour scheme does this view use" -> `REPORT_COLOR_FILL_SCHEME` **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** A reading from this container, not the item: `heron_lookup` for *colour the rooms by name* returned APPLY_COLOR_FILL_SCHEME (FRG-VIEW-110, PROVEN) and *which colour scheme does this view use* returned REPORT_COLOR_FILL_SCHEME (FRG-VIEW-136, PROVEN), both on the identity route. With no Revit here the version filter did not run, and *Revit 2020 connected* is the point of this item, so it is not struck. |
| ~~**DT11**~~ | The signatures, on the owner's word only, after DT1 to DT8 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept <fragment> --by "Ajmal PS"` for each Struck… |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck: none. Re-run on a new version: DT1 (the merged card, as R2 marked it). Still owed: DT2 to DT10. The one apply proof (`apply-color-fill-scheme` v2, Revit 2024) ran none of DT2 to DT8's cases.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `APPLY_COLOR_FILL_SCHEME` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-23, on N23 Snowdon HVAC 2024, Revit 2024, session 83588. `REPORT_COLOR_FILL_SCHEME` reads PROVEN on its card,
at version 1 - its `proof` block is signed by Ajmal PS, 2026-10-22, on Heron Capture Test (21,317 elements), Revit
2020, session 60544. So where this page calls a card named here DRAFT, or says nothing has run in Revit, that was true
when it was written and is out of date as a statement about the card. Whether DT1 to DT11 were what that proof ran is
NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **NOT RUN, nothing passed.** `apply-color-fill-scheme` is
PROVEN at version 2 on Revit 2024 (N23 Snowdon HVAC 2024, Spaces by Name); `report-color-fill-scheme` at version
1 on Revit 2020 only; `duplicate-view` is DEPRECATED - the chat uses `duplicate-views`. Every chat line on
**Revit 2024**, the scratch **"Rig 1040"** (the refit-room-elevations proof's model), never a working project,
**Ask to Keep ON**. First make sure it has **two rooms named Living and Kitchen** (DT's own names): name them
in Properties by hand, placing a second room if there is only one. If another 2024 scratch with rooms is used,
put its title in the job file's `in:` (an `# OWNER:` line).

- **DT1 - the chat, kept, then a job.** Type: *"duplicate the Level 1 floor plan and name the copy Level 1 -
  Colour Test"* - **Keep**. Then: *"colour the rooms by name in Level 1 - Colour Test"* - **Keep**. PASS:
  `schemeApplied` true, `viewsChanged` 1, one row per room name with its RGB, `legendsInView` 1 - write the rows
  down. FAIL: refused, or Level 1 itself coloured. Then the job (a new release for the report card, D-131):
  `python tools/batch-prove.py tools/jobs/j9-dt-report-color-fill-scheme-revit2024-2026-12-09.yaml --release 2024 --session <pid>`
  ([the file](../../tools/jobs/j9-dt-report-color-fill-scheme-revit2024-2026-12-09.yaml); dry run on 2026-12-09:
  `1 job(s): 1 WOULD RUN`). PASS: `PASS`; the copy's `report` lists the SAME rows and colours as the apply
  answer; Level 1 (the original) shows no scheme. FAIL: rows that differ, or Level 1 reads a scheme.
  Leave the copy kept for DT2 to DT8.
- **DT2 - the chat.** Type: *"colour Level 1 - Colour Test pastel, with Kitchen 255,200,200"*. PASS: every row on
  the pastel steps, Kitchen 255,200,200, each read back; if another view shows the same scheme, the answer says
  the colours went on a COPY of the scheme. FAIL: Kitchen another colour, or another view's colours changed
  without a word. Press **Discard**.
- **DT3 - the chat, twice.** Type: *"colour the rooms by name in Level 1 - Colour Test with the scheme TRG Rooms
  Presentation"* - **Keep**. Type it again - **Keep**. Open Edit Color Scheme. PASS: the first answer says the
  scheme was made by copying, the second that it was used; only one "TRG Rooms Presentation", no "(2)". FAIL: a
  second scheme. **Ctrl+Z** twice.
- **DT4 - the chat.** Type: *"move the colour fill legend in Level 1 - Colour Test to 12000,4000"* - **Keep**.
  PASS: the legend at that point and read back; one legend still. Then *"duplicate the Level 1 floor plan"* and
  *"colour the rooms by name in the new copy with no legend"* - **Keep**. PASS: coloured, no legend placed. FAIL:
  a legend placed, or the first legend not moved. **Ctrl+Z** back to DT1's state.
- **DT5 - the chat.** Type: *"take the colour scheme off Level 1 - Colour Test"* - **Keep**. PASS: Rooms reads back
  as none, the copy's legend gone, the scheme still in Edit Color Scheme, Level 1 and every other view unchanged.
  FAIL: the scheme deleted from the model, or another view changed. **Ctrl+Z**.
- **DT6 - by hand, then the chat.** View Templates: duplicate any plan template as "Heron DT Template", tick
  Color Scheme in its Include column, give it the Rooms scheme, and assign it to Level 1 - Colour Test. Type:
  *"colour the rooms by name in Level 1 - Colour Test"*. PASS: refused, naming Heron DT Template and how many views
  follow it. Then: *"colour the rooms by name in the view template Heron DT Template"* - **Keep**. PASS: the
  template takes the scheme, with a note that a template carries no legend. FAIL: the plan changed under its
  template. **Ctrl+Z** and remove the template by hand.
- **DT7 - the chat, three refusals.** Type: *"how many elements are in this model"*, then *"colour the rooms by
  Fire Rating in Level 1 - Colour Test"*, *"colour the rooms by name in the {3D} view"*, *"take the colour scheme
  off Level 1"*, then the count again. PASS: each refused before any write, saying why, and the count the same.
  FAIL: any one writes.
- **DT8 - by hand, then the chat.** In Level 1 - Colour Test delete the colour fill legend; in Edit Color Scheme
  give Living and Kitchen the same colour. Type: *"which colour scheme does Level 1 - Colour Test use - is
  anything wrong with it"*. PASS: the answer names the missing legend and the two rows sharing one colour. FAIL:
  either not named. Then **Ctrl+Z** or close without saving.
- **DT9 - cannot be made ready.** No Revit 2021 is on the PC and none is recorded anywhere.
- **DT10 - the chat, Revit 2020 the only Revit connected** (Heron's folder up to date). Type: *"colour the rooms
  by name"* and then *"which colour scheme does this view use"* - read the capability Heron picks, change nothing
  (Discard if asked). PASS: APPLY_COLOR_FILL_SCHEME for the first, not filtered out; REPORT_COLOR_FILL_SCHEME
  for the second. FAIL: another capability, or "not available on this release" for either.
