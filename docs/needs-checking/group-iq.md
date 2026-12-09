# Needs checking — Group IQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group IQ - model text that lands where asked (`ADD_FAMILY_MODEL_TEXT` version 2), and a sprinkler layout that says why it asks (2026-10-22)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

From rows [5b-1315 and 5b-1316](../fragment-issues/section-5b-rows-401-425.md). Both were seen on Revit 2020
(session 40628) on 2026-10-22, in a chat building families and laying out sprinklers: a transformer family's
numbers *1* and *2* stood 2.5 m in front of their plates, and a sprinkler layout on four Spaces could not go on
because every sprinkler type loaded was a hosted one and the reply never said so. Both fixed the same day with
no Revit:

| What | Where | What changed |
|---|---|---|
| `ADD_FAMILY_MODEL_TEXT` v2 | [`add-family-model-text`](../../brain/fragments/add-family-model-text/fragment.yaml) | MODIFY. Each text is measured once placed - its left end, centre or right end against `at`, its foot against the baseline, its back against the plane plus `offsetMm`. One that missed by more than half a millimetre is placed again moved by the miss; one that still misses by a millimetre refuses the whole call. Version 1 printed the miss in its answer and kept it (5b-1315) |
| `revit_sprinkler_layout` | [`heron_sprinkler_layout.py`](../../brain/heron_sprinkler_layout.py), [`heron_mcp_server.py`](../../mcp/server/heron_mcp_server.py) | READ. The chat's answer gives each question with its why: a hosted type says it is hosted, and with no level-based type loaded the family to load is named - `Fire Protection\Sprinklers\M_Sprinkler - Pendent.rfa`. `spaces` takes UniqueIds with `;` or commas between; element ids are refused by name before Revit is asked (5b-1316) |

**What is done and what is not.** The library compiles for 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-10-22). [`tests/test_sprinkler_layout.py`](../../tests/test_sprinkler_layout.py) has four new checks that
fail on main's code and pass on this change. **Nothing here has run in Revit.** `ADD_FAMILY_MODEL_TEXT` is DRAFT,
so `revit_change` refuses it until IQ1 is signed; its version 1 proof stays in the card as a record. **Which way
Revit reads the point `NewModelText` is given is not known** - version 2 does not assume one; IQ1's finding line
is the measurement. Restart the Claude app for the sprinkler change (Python); the fragment's C# is read live.

**The family.** A scratch family, never a working one: a new family from Revit 2020's *Metric Generic
Model.rft*, saved as *Heron IQ Text.rfa* in `%TEMP%\heron-work\group-iq`. In it, through `revit_change` with
`CREATE_FAMILY_FORMS`: a solid box *"rect -1000,-2560 1000,0"* on Ref. Level from 0 to 1200 - its front face at
Y -2560, the plates' face of the day. Run every row on **Revit 2020**, then IQ1 again on the newest Revit on the
PC.

| # | Run | Look for |
|---|---|---|
| **IQ0** | *Negative FIRST.* `texts` = `text=PANEL workPlane=Center (Front Back) at=0,400 heightMm=40 depthMm=2` - a plane the family has not got | Refused naming row 1 and listing the family's planes; `textCount` 0; no Model Text type made; Undo unchanged |
| **IQ1** | *The fault's own case.* `text=1 workPlane=Center (Front/Back) at=-650,510 heightMm=100 depthMm=3 align=center offsetMm=-2560` | `placed` reads its letters at **Y -2560 to -2563** (version 1: -5120 to -5123) and **centred on X -650** - their X extent about equal either side of it (version 1: -650 to -542.32), ending *"its centre where asked, measured"*. **Copy the finding *"Row 1: Revit put the letters ... from where they were asked"* into the run record whole** - or that there was none: it is how Revit read the point. **Look** at the Front elevation: the 1 on the box's face, centred where asked |
| **IQ2** | No offset, on the named plane: `text=PANEL workPlane=Center (Front/Back) at=0,400 heightMm=40 depthMm=2 align=right` | *"sketched on the plane itself"*; its X extent ends at 0 within a millimetre; Y 0 to -2 |
| **IQ3** | *A named plane away from the origin.* Make a reference plane *IQ Face* at Y -2560 facing front (`CREATE_REFERENCE_PLANES`), then `text=2 workPlane=IQ Face at=650,510 heightMm=100 depthMm=3 align=center` | Its letters at Y -2560 to -2563, centred on X 650 - whether on the plane itself or a work plane of its own, said. Any finding of a first placing that missed is copied whole |
| **IQ4** | *The other axis.* `text=TOP workPlane=Ref. Level at=0,-1280 heightMm=50 depthMm=2 align=center offsetMm=1200` | Its letters at Z 1200 to 1202, centred on X 0; read from the top in the Ref. Level plan |
| **IQ5** | IQ1 and IQ3's rows in one call | `textCount` 2 in ONE undo entry |
| **IQ6** | *The sprinkler case (5b-1316).* A scratch MEP project with four Spaces and only `M_Sprinkler - Pendent - Hosted` loaded; the four Spaces selected; `revit_sprinkler_layout` with `inputs` naming that type as `job.type` | The answer's *"Still to answer: job.type - M_Sprinkler - Pendent - Hosted: ... is a WorkPlaneBased family - it needs a face ... None of the N sprinkler type(s) loaded is level-based ... Revit's US Metric library has Fire Protection\Sprinklers\M_Sprinkler - Pendent.rfa"*. Nothing placed |
| **IQ7** | *The family named is level-based.* Load `M_Sprinkler - Pendent.rfa` from Revit 2020's US Metric library, `Fire Protection\Sprinklers`; run IQ6 again with its type | The type's placement reads `OneLevelBased` in the Companion's type list, and the rooms preview. **If it reads anything else, `LEVEL_BASED_FAMILY` names the wrong family** - reopen row 5b-1316 |
| **IQ8** | *Which rooms.* `spaces` = the four Spaces' element ids, commas between; then their UniqueIds, commas between, with nothing selected | The first refused before Revit is asked, each id named, *"Select those Spaces in Revit and ask again with `spaces` empty"*; the second reads all four rooms |

**Then sign** `add-family-model-text` version 2 on IQ1 with IQ0's negative, after IQ1 to IQ5 have passed; close
row 5b-1316 on IQ6 to IQ8 - the sprinkler change is Heron's Python, not a fragment, so there is no card to
sign. A row that fails reopens its row; nothing in a row changes to make it pass.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `ADD_FAMILY_MODEL_TEXT` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-22, on N22 M_Downlight - Recessed Can, Revit 2020, session 60544. So where this page calls a card named here
DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the
card. Whether IQ0 to IQ8 were what that proof ran is NOT sorted here: for the owner.

### Row 5b-1351's read-back - which reading is wrong (added 2026-11-21)

**Written in a cloud container (no Revit) - nothing here has run.** [Row 5b-1351](../fragment-issues/section-5b-rows-1351-1375.md)
(issue [#944](https://github.com/Ajmalpshaik/Heron-AI/issues/944)): on Revit 2020, 2026-10-31, eight texts 1 mm deep
on offset planes read back as reaching from the plane out to twice the offset - 1131.5 mm deep - while a picture
showed them flat on their plates. Both `ADD_FAMILY_MODEL_TEXT`'s landing check and its *"Its letters reach"* line
read `get_BoundingBox(null)`, and nothing says yet whether that box or the letters' solid is wrong, so **no tool
changes before these two run.** Both use tools Heron already has: `MEASURE_ELEMENT_VOLUME` with `detail=edges`
prints, for each element, Revit's box (`get_BoundingBox(null)`) and then every edge of its solid read at Fine detail;
`REPORT_BOUNDING_BOX` reads the same box on its own. The family is this group's *Heron IQ Text.rfa*, on **Revit
2020** first, then the newest Revit on the PC. Keep each text long enough to measure it, then Undo.

| # | Run | Look for |
|---|---|---|
| **IQ9** | *Row 5b-1351's own case.* `ADD_FAMILY_MODEL_TEXT` `texts` = `text=1 workPlane=Center (Front/Back) at=1500,400 heightMm=30 depthMm=1 align=center offsetMm=-1124` - the row's front texts, clear of the family's box at X -1000 to 1000 - and Keep. With the text selected after the call: `MEASURE_ELEMENT_VOLUME` `detail=edges`; `REPORT_BOUNDING_BOX`; by hand, Selection Box (BX) on the text in the family's 3D view; `revit_view_image` of the text from the left. Then Undo | Write down side by side, in Y: the `placed` line's *"Its letters reach"*, and whether it says *"placed a second time"*; the box from both cards; the lowest and highest Y of the solid's edges; the depth of the section box; where the picture puts the letters. **The edges at about Y -1124 to -1125 while the box reaches about -2255: the box is wrong, and the fix is to measure the solid** - the `landing` and thickness checks in `add-family-model-text`. **The edges reaching about -2255 as well: the geometry itself is out there**, the box is not to blame, and the row stays open with that written in it **Read again 2026-12-03 (G5, a cloud session, no Revit; nothing run; row 5b-1351, issue #944): as written, this cannot decide on Revit 2020.** [Group RK](group-rk.md) RK6 (2026-12-02, Revit 2020, *Heron Prove Unit*) found that Revit 2020 gives a model text a solid at 2 mm deep and none at 1 mm or 0.5 mm, and `MEASURE_ELEMENT_VOLUME` reads only the element's solids (`get_Geometry`), so at `depthMm=1` its edges come back empty and there is nothing to set beside the box. **Run it twice:** as written at `depthMm=1`, where the letters' depth is measured by hand with Revit's Measure tool in a section through the text; and the same text and offset at `depthMm=2`, where the box is set beside the solid's edges as written. The decision above comes from the 2 mm run; the 1 mm run says whether the letters really stand 1 mm deep at the plane. Since version 4 the `placed` line names the element's box as *"(no solid - not the letters' depth)"* where Revit gives no solid, so read that wording, not *"Its letters reach"* alone |
| **IQ10** | *IQ9's negative - no offset.* The same text with no `offsetMm`, so it is sketched on *Center (Front/Back)* itself, then the same four readings | The box, the edges and the picture agree - Y 0 to -1 within half a millimetre - with no thickness finding and nothing placed a second time. **If the box and the edges disagree here too**, the box is wrong for every model text and not only an offset one: write that down, because it widens the fix **Read again 2026-12-03 (G5, no Revit; row 5b-1351):** for the reason under IQ9 (RK6 - no solid at 1 mm on Revit 2020), run this negative at `depthMm=2` as well, so the edges have a solid to come from |

A result is written in this file and in row 5b-1351's state, release, family and date with it. Nothing in a row
changes to make it pass.

### Ready to run (2026-12-09)

**Written in a cloud session, no Revit - nothing here has run.** `ADD_FAMILY_MODEL_TEXT` is PROVEN v4 on Revit
2020, so `batch-prove` answers ALREADY there and no job file is written; Group DC's job file carries the
2024 and 2027 release proofs. Every row here is a chat in **Heron IQ Text.rfa** (the arrangement above),
Revit 2020. Press **Discard** (or Undo) after each unless it says Keep.

- **IQ0:** *"Add model text PANEL on Center (Front Back) at 0,400, 40 mm high, 2 mm deep."* **Pass:** refused,
  row 1 named, the family's planes listed, no Model Text type made.
- **IQ1:** *"Add model text 1 on Center (Front/Back) at -650,510, 100 mm high, 3 mm deep, centred, offset
  -2560."* **Pass:** letters at Y -2560 to -2563, centred on X -650; copy the *"Row 1: Revit put the letters
  ..."* finding whole (or say there was none). Look at Front: the 1 on the box face. Then IQ1 again on the
  newest Revit on the PC.
- **IQ2:** *"Add model text PANEL on Center (Front/Back) at 0,400, 40 mm high, 2 mm deep, right aligned."*
  **Pass:** "sketched on the plane itself", right end at X 0, Y 0 to -2.
- **IQ3:** *"Make a reference plane IQ Face at Y -2560 facing front"* (Keep), then *"Add model text 2 on IQ
  Face at 650,510, 100 mm high, 3 mm deep, centred."* **Pass:** Y -2560 to -2563, centred on X 650.
- **IQ4:** *"Add model text TOP on Ref. Level at 0,-1280, 50 mm high, 2 mm deep, centred, offset 1200."*
  **Pass:** Z 1200 to 1202, centred on X 0, reads from the top in the Ref. Level plan.
- **IQ5:** IQ1's and IQ3's texts in one sentence. **Pass:** two texts, ONE Undo entry.
- **IQ6 to IQ8** (a scratch MEP project, four Spaces, only *M_Sprinkler - Pendent - Hosted* loaded, Spaces
  selected): *"Lay out sprinklers in the selected spaces with M_Sprinkler - Pendent - Hosted."* **Pass:** the
  answer says the type is Work Plane-Based, none loaded is level-based, and names
  `Fire Protection\Sprinklers\M_Sprinkler - Pendent.rfa`; nothing placed. Load that file and ask again:
  **Pass:** placement reads OneLevelBased and the rooms preview. Then the four Spaces by element id, commas
  between: **Pass:** refused before Revit is asked, each id named; by UniqueId: all four read.
- **IQ9 and IQ10:** follow their rows above, **each twice - at 1 mm and at 2 mm deep** (G5's note). After each
  text: *"Measure the volume of the selected text with edges"*, *"Report its bounding box"*, BX by hand in 3D,
  *"Show me a picture of it from the left."* Write the Y numbers side by side; the 2 mm run decides.
