# Needs checking — Group JM

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group JM - a curtain system laid on the faces of a mass: `CREATE_CURTAIN_SYSTEM` version 1 (2026-10-28)

**Tracked as GitHub issue [#994](https://github.com/Ajmalpshaik/Heron-AI/issues/994) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `create-curtain-system` went from version 1 to version 2 on 2026-11-24 and is DRAFT (its last proof is version 1, 2026-11-01, TEST MASS, Revit 2020). JM9's PASS is recorded in this file on version 1 and is struck. JM0 is not struck: the file records *NOT RUN - the rig above was used instead*.

A new card, [`create-curtain-system`](../../brain/fragments/create-curtain-system/fragment.yaml) (FRG-ELE-127),
written in a cloud session for the modeller's *"put a curtain system on the faces of this mass"*, *"make a
facade on the mass faces"* and *"curtain system by face on the side faces of mass Tower A"*. Nothing in the
library made a curtain system: `CREATE_WALL` draws a curtain WALL along a line, and `DIVIDE_FAMILY_SURFACE`
divides a surface inside the mass family.

**What it does.** Revit's Curtain System by Face, in the project: a curtain system of a type named in the
request, on the faces of a placed mass or generic model - the selected one, or one named by its id, family
name, *Family : Type* or Mark. The faces are the upright ones unless the request says *top* or *all*. One
`Document.Create.NewCurtainSystem2(ReferenceArray, CurtainSystemType)` per host; every refusal before the
first write; then each curtain system read back - its type, its curtain grids (one per face, the API
reference says), and on each grid the U and V grid lines, panels and mullions Revit holds.

**What is done and what is not.** It compiles for all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-28, in the cloud); every Revit member it calls was read off
the reference assemblies of all eight with `tools/api-surface`. Its three sentences reach it on this
container's trained backend, and *"how many panels are on this curtain system"* reaches
`REPORT_CURTAIN_ELEMENTS`, a read. **Nothing has met a Revit.** `revit_change` refuses it until JM12 is
signed.

**The assumptions this group settles - none of them is known from the cloud:**

- that Revit takes the face references read the way the card reads them - through the family's own
  geometry (`GeometryInstance.GetSymbolGeometry()`, no transform), which the API reference names as the
  geometry fit for creating elements on (JM1, JM2);
- whether a **generic model that is not a mass** takes a curtain system - the API reference says
  *"masses or generic models"*, and nothing has run it (JM5);
- which of a face's two grid directions Revit calls U, and whether its counts are the derived ones (JM2);
- what Revit does with a second curtain system on faces that already carry one - the card counts and names
  curtain systems standing in the host's outline (`alreadyNear`) but cannot read which faces they sit on (JM8).

**The rig (JM0) - scratch, never a working model.** The owner's Project1 (Revit 2020, DefaultMetric),
**saved** as *Heron JM Curtain.rvt* in `%TEMP%\heron-work\group-jm` - a run needs a saved model. On Level 1
(elevation 0), by hand, nothing selected:

| What | How |
|---|---|
| *Heron JM Tower* | Massing & Site > In-Place Mass, named *Heron JM Tower*; a rectangle from (0, 30000) to (18000, 42000) mm, Create Form, 30000 mm high. Its Mark *Tower A*. Four upright faces - two 18000 x 30000, two 12000 x 30000 - a top and an underside |
| *Heron JM Box* | An in-place **Generic Model** named *Heron JM Box*: an extrusion 6000 mm square from (30000, 30000) to (36000, 36000), 6000 mm deep |
| *Heron JM 1500* | Type Properties of the model's curtain system type > Duplicate, *Heron JM 1500*: Grid 1 and Grid 2 Layout Fixed Distance, Spacing 1500; every mullion None |
| *Heron JM Wall* | One *Basic Wall: Generic - 200mm*, 5000 mm long, well clear of both; its Mark *Heron JM Wall* - the negative's element |

**The numbers are derived, not remembered.** 1500 divides every face's length (18000, 12000, 30000, 6000),
its half (9000, 6000, 15000, 3000) and every corner's distance from the project origin (0, 30000, 36000,
42000), so each count holds whether Revit lays a grid from a face's edge, its centre or the origin. 18000 mm
at 1500 is 12 panels and 11 lines between them; 12000 is 8 and 7; 30000 is 20 and 19; 6000 is 4 and 3.

[`tools/jobs/create-curtain-system.yaml`](../../tools/jobs/create-curtain-system.yaml) runs JM2 and JM9
together (`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected; a by-hand row is
`python mcp/client/heron_bridge_client.py validate --write --set ... create-curtain-system` - `--write`
without `--apply`, so it is rolled back.

| # | Run | Look for |
|---|---|---|
| **JM0** | *The rig, by hand*, as above, saved | The four things in the table; nothing selected **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** Not struck although the issue lists it as settled: this file records *JM0 NOT RUN - the rig above was used instead*, so no rig was made as written. |
| **JM1** | *The one kept run (D-119), on the owner's yes only.* `python mcp/client/heron_bridge_client.py try-once create-curtain-system --set "host=Heron JM Tower" --set "curtainSystemType=Heron JM 1500"`, a 3D view showing the tower in front, the model saved first | The same answer as JM2; in the view, glass on the four sides and none on the top; the owner chooses Keep or Discard. A Keep is the positive half of the proof (D-120) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2 (DRAFT).** `create-curtain-system` moved on since this check was written. Run this item on version 2. |
| ~~**JM2**~~ | The positive, rolled back. python tools/batch-prove.py tools/jobs/create-curtain-system.yaml… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `created` 1, `facesAsked` 4, `facesTaken` 4, `alreadyNear` 0, `refused` null; `readBack`… |
| ~~**JM3**~~ | The top. JM2 with `faces=top` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `facesAsked` 1, `facesTaken` 1; one grid of 11 and 7 lines, 96 panels Struck 2026-11-13… |
| ~~**JM4**~~ | Every face. JM2 with `faces=all` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `facesAsked` 6, `facesTaken` 6 - the underside included, as the card says; 992 panels… |
| **JM5** | *A generic model - the assumption.* `host=Heron JM Box`, faces left out | **Not known which:** four grids of 3 and 3 lines and 16 panels each, or the call failed in Revit's own words with nothing kept. Either is the finding **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2 (DRAFT).** `create-curtain-system` moved on since this check was written. Run this item on version 2. |
| **JM6** | *The three ways to the host.* The tower selected and `host` left out; `host=Tower A` (its Mark) with nothing selected; `host=<the tower's element id>` | Each the same answer as JM2; the binding note names *elements from the selection (1)* on the first **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2 (DRAFT).** `create-curtain-system` moved on since this check was written. Run this item on version 2. |
| **JM7** | *The other end of the range.* JM2 on Revit 2024, the rig saved from 2020 and upgraded | The same answer - one implementation for every release **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2 (DRAFT).** `create-curtain-system` moved on since this check was written. Run this item on version 2. |
| ~~**JM8**~~ | A second one on the same faces - only if JM1 was kept. JM2 again, rolled back, on the tower that… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `alreadyNear` 1 and a finding naming JM1's id; record what Revit did - a second curtain… |
| ~~**JM9**~~ | *The negative - the D-30 negative.* Its negative leg: `host=Heron JM Wall`, the same type | `created` empty, `facesAsked` 0, `readBack` empty; `refused` names the Walls element *Basic Wall : Generic - 200mm*, Mark *Heron JM Wall*, as not a mass or a generic model, ending *NOTHING WAS MADE*; the wall as it was **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Recorded in this file: *JM9 PASS, rolled back* - `host=347005`, a basic wall, refused with `created` empty and `facesAsked` 0; that was version 1, so the version 2 run (JM1) still owes its own negative. |
| **JM10** | *The other refusals, by hand, each rolled back.* The wall selected and `host` left out; `curtainSystemType=Heron JM Not A Type`; `faces=sloped`; nothing selected and `host` left out | Each refused before anything is made: by the wall's category; with the names of the curtain system types the model has, *Heron JM 1500* among them; naming vertical, top and all; *"Nothing is selected and no host was named"* **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2 (DRAFT).** `create-curtain-system` moved on since this check was written. Run this item on version 2. |
| ~~**JM11**~~ | Routing, on the PC's backend. Ask `heron_lookup` the modeller's three sentences, then "how many… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The three reach `CREATE_CURTAIN_SYSTEM`; the three questions reach… |
| ~~**JM12**~~ | The signature, on the owner's word only, after JM1 (kept) or JM2, and JM9 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept create-curtain-system --by "Ajmal PS"`, and… |

A row that fails stays open; nothing in a row changes to make it pass.

### Results - Revit 2020, 2026-11-01

**Not run on JM0's rig.** Run in the owner's scratch *TEST MASS* (Revit 2020, session 6588), on the mass of the
7-floor building built there that day: *TRG_Mass_Acrobatic_7F*, a LOADED conceptual mass family (not an in-place
mass) of three extrusions - 32000 x 20000 x 7600, 40000 x 16000 x 7200 turned 12 degrees, 30000 x 14000 x 10800
turned -10 degrees - placed at 0,0,0 on Level 1 (instance 351071). The type was the template's own
*Curtain System : 1500 x 3000mm*, so none of JM2's derived counts apply. Code run: fingerprint `2b413376a70ffcfa`.

| # | Result | What it read |
|---|---|---|
| JM0 | NOT RUN | The rig above was used instead |
| JM1 | NOT RUN | Nothing kept - the building's faces already carry glass walls |
| JM2 | PASS, rolled back | `validate --write`, `host=351071`, faces left out: `created` 1, `facesAsked` 12, `facesTaken` 12, `alreadyNear` 0, `refused` null; readBack *"12 face(s) asked, 2547.2 m2 (its faces: 12 vertical, 3 top, 3 underside)"* - the three blocks' perimeters times their heights, 790.4 + 806.4 + 950.4 m2 - and twelve grids, mullions 0 on each (the type has none). The model counted 6,816 elements before and after |
| JM3 to JM8 | NOT RUN | |
| JM9 | PASS, rolled back | `host=347005` (a *Basic Wall : Generic - 200mm*): `created` empty, `facesAsked` 0, refused *"Walls 347005 "Basic Wall : Generic - 200mm" is not a mass or a generic model - Revit puts a curtain system on their faces only. A curtain WALL drawn along a line is CREATE_WALL's. NOTHING WAS MADE."* |
| JM10, JM11 | NOT RUN | |
| JM12 | PASS | `accept create-curtain-system --by "Ajmal PS"` in his own terminal on his word *"Yes, I sign it"*; PROVEN in the same change |

Still owed: JM1, JM3 to JM8 (top, all faces, a generic model host, the three ways to a host, Revit 2024, a
second system on the same faces), JM10 and JM11. Which of U and V holds the upright lines is not recorded:
the read back above was cut short by the command line after grid 7.

### More results - Revit 2020, 2026-11-01, later the same day

The same rig as above (*TEST MASS*, mass 351071, *Curtain System : 1500 x 3000mm*), every leg `validate --write`
with `--in "TEST MASS"` and rolled back; the records name TEST MASS for every leg.

| # | Result | What it read |
|---|---|---|
| JM3 | PASS | `faces=top`: `facesAsked` 3, `facesTaken` 3, *"3 face(s) asked, 1700 m2"* - the three blocks' plans, 640 + 640 + 420 |
| JM4 | PASS | `faces=all`: `facesAsked` 18, `facesTaken` 18, *"5947.2 m2"* - 2547.2 upright + 1700 tops + 1700 undersides, the underside included as the card says |
| JM8 | PASS - recorded | `--setup create-curtain-system`, then the same again on the same faces: `created` 1, `alreadyNear` 1, finding *"1 curtain system(s) already stand within the outline of Mass..."*, no refusal - **Revit made a second curtain system over the first** |
| JM10 | PASS, two of four | *"No curtain system type called "Heron JM Not A Type" in this model. It has "Curtain System : 1500 x 3000mm". NOTHING WAS MADE."*; `faces=sloped`: *""sloped" is not a kind of face this knows - say vertical ..., top, or all ... NOTHING WAS MADE."* The two selection cases (the wall selected, nothing selected) NOT RUN |
| JM11 | PASS | `heron_lookup` on the PC's backend: the three requests reach `CREATE_CURTAIN_SYSTEM` (identity); *"how many panels are on this curtain system"* (question), *"how much glass is in this facade"* and *"what is this facade made of"* reach `REPORT_CURTAIN_ELEMENTS`, a read |

Still owed: JM1 (a kept run), JM5 (a generic model host - none in this model), JM6 (host by selection and by
Mark), JM7 (Revit 2024), JM10's two selection cases.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session (J11) with no Revit - **nothing below has been run.** Owed: JM0, JM1, JM5, JM6,
JM7, JM10. `create-curtain-system` is PROVEN at **version 2** on Revit 2024 (2026-12-05, S1205 Blank); every result
above is version 1's. `try-once` refuses a PROVEN card, so JM1's kept run goes through the chat with **Ask to Keep
on**. Every command with `HERON_CLIENT_ID=heron-pc` and `--session <pid>` when two Revits are open.

- **JM0 - by hand, first.** The rig as the table above says, in Revit 2020, saved as *Heron JM Curtain.rvt*. Nothing
  selected.
- **Version 2 on Revit 2020 - the batch (JM2 and JM9 again, the base for JM5, JM6, JM10).**
  [`tools/jobs/jm-ready-revit2020-2026-12-09.yaml`](../../tools/jobs/jm-ready-revit2020-2026-12-09.yaml):
  `python tools/batch-prove.py tools/jobs/jm-ready-revit2020-2026-12-09.yaml --release 2020 --dry-run`, then with
  `--session <pid>`. Dry run 2026-12-09: *1 job(s): 1 WOULD RUN*. **Pass/fail:** its note - 4 faces, 800 panels;
  the wall refused, nothing made.
- **JM5, JM6, JM10 - rolled back, by hand.** `python mcp/client/heron_bridge_client.py validate --in "Heron JM Curtain" --write --out "%TEMP%\heron-work\group-jm\<row>.json" --set "curtainSystemType=Heron JM 1500" <values> create-curtain-system`
  with: JM5 `--set "host=Heron JM Box"`; JM6 the tower selected and no host, then `--set "host=Tower A"` with nothing
  selected, then `--set "host=<the tower's id>"`; JM10 the wall selected and no host, `--set "curtainSystemType=Heron JM Not A Type"`
  with the tower, and nothing selected and no host. **Pass:** each row's *Look for* - JM5 is a finding either way;
  JM6 the same answer as JM2 three times; JM10 each refused, NOTHING WAS MADE. **Fail:** anything left in the model.
- **JM1 - chat, Keep box.** Ask to Keep **on**, the model saved, a 3D view of the tower in front. Type: *"put a
  curtain system of type Heron JM 1500 on the side faces of mass Tower A"*. **Look at:** glass on the four sides,
  none on top. **Pass:** the JM2 answer, then Keep; one Ctrl+Z takes it away. **Fail:** the top glazed, or a second
  undo needed.
- **JM7 - Revit 2024.** Version 2's own proof is already a Revit 2024 run (S1205 Blank), not JM0's rig - whether that
  settles JM7 is the owner's call. To run it on the rig: save JM0 into Revit 2024, then the JM5 line above with
  `--set "host=Heron JM Tower"`. **Pass:** the JM2 answer word for word.
- **Where a by-hand `validate` above has no `--negative-set`**, it stops after its first leg and asks you to arrange
  a negative and press Enter. These rows read the first leg only: press **Ctrl+C** there. `--write` without
  `--apply` rolls every leg back.
