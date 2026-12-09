# Needs checking — Group ST

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group ST - ADD_FAMILY_CONNECTOR version 11 refuses, not throws, Revit's own refusal, two openings, an off-centre ring and a tie Revit will not make - BUILT, NOT RUN IN REVIT (2026-12-09)

**Tracked as GitHub issue [#1434](https://github.com/Ajmalpshaik/Heron-AI/issues/1434) since 2026-12-09** - the issue of the row it checks; tick the group there when its checks are done. Every result stays in this file.

**Why:** [row 5b-2052](../fragment-issues/row-5b-2052.md). Version 9 made a port that will not fit come back
through `refused` ([row 5b-2051](../fragment-issues/row-5b-2051.md)), but three other cases in the same
`SubTransaction` still threw after rolling back, so each reached the host as `fragment_threw` - and a thrown
negative is not a proof's negative ([D-30](../DECISIONS.md)). The ties to the size parameters ran after the
`SubTransaction` committed and threw with the connector already made.
[`add-family-connector`](../../brain/fragments/add-family-connector/fragment.yaml) version 11 sets `refused` in all
of them, rolls the `SubTransaction` back, and ties inside it before it commits. Version 10 was PROVEN
(2026-11-30, Revit 2020); its C# moved, so it is DRAFT at version 11. Built in a cloud container with no Revit
(session S10): compiles on Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-09);
`tests/test_connector_refusals.py` pins the code. **Nothing here has run in Revit.** What Revit itself refuses,
and where it puts a connector on a face with holes, is not known from the code - so each item says what to
record, not only what passes.

**Where:** Revit 2020 first (version 10 was proved there), the add-in from `main` once this merges
(`python tools/heron-ready.py`). A **scratch** family saved under `%TEMP%\heron-work\st` - never the owner's own
files. Every run rolled back or Discarded.

| ID | Do this | Pass looks like |
|---|---|---|
| **ST1** | *Positive first - nothing that worked before has moved.* Version 10's proof again on a scratch copy: a pipe connector, Domestic Cold Water, `form=` the stub extrusion's id, `facing=left`, sizeParameters "Stub Dia"; then a rectangular Supply Air duct connector on a ring face with Length parameters smaller than its opening (Group QP's QP1 duct leg) | Both made as on version 10: the round 60 mm pipe connector with *"connector diameter <- Stub Dia"*; the duct connector tied to both parameters with the *"... mm clear each side"* finding. `sizedBy` lists every tie **NOT RUN 2026-12-09 (owner's laptop, a local session) - needs Ajmal.** Only Revit 2024 (session 72052) is open and connected on this PC; this group asks for Revit 2020 first. Revit 2020 is installed but not running, and a Revit started now has Changes OFF and its bridge not connected - both are the owner's to turn on. Not run on 2024 in its place. |
| **ST2** | **Negative (a).** A face Revit will not take this connector on - try a Fitting connector in a category that does not take one, then the version 3 joined face. Write down the first arrangement Revit refuses | `refused` *"Revit refused the ... connector on the face lying on ...: <Revit's own words> NOTHING from this call was kept."*, `connector` empty, no `fragment_threw`, no connector in the family. If Revit refuses none of them, say so - the case is then not reachable on that release **NOT RUN 2026-12-09 (owner's laptop, a local session) - needs Ajmal.** Only Revit 2024 (session 72052) is open and connected on this PC; this group asks for Revit 2020 first. Revit 2020 is installed but not running, and a Revit started now has Changes OFF and its bridge not connected - both are the owner's to turn on. Not run on 2024 in its place. |
| **ST3** | **Negative (b).** A 400 x 400 plate, Length parameters holding 100 and 100, two triangular cut-outs in opposite corners whose boxes both cover the plate's centre; "Supply Air" on the plate's face | `refused` *"The face on ... has 2 openings round the connector's centre, so which one is the port is not clear. NOTHING from this call was kept."*, no `fragment_threw`, no connector. If Revit puts the connector somewhere no box covers, record where and what came back **NOT RUN 2026-12-09 (owner's laptop, a local session) - needs Ajmal.** Only Revit 2024 (session 72052) is open and connected on this PC; this group asks for Revit 2020 first. Revit 2020 is installed but not running, and a Revit started now has Changes OFF and its bridge not connected - both are the owner's to turn on. Not run on 2024 in its place. |
| **ST4** | **Negative (c).** A 400 x 400 plate with one 200 x 200 opening centred 40 mm off the plate's centre, the centre still inside it; sizes 200 and 200; "Supply Air" on the plate's face | `refused` *"Revit put the connector 40 mm off the centre of the ring face's opening ... NOTHING from this call was kept."*, no `fragment_threw`, no connector. If Revit puts it at the opening's centre and it is made, record that - the case is then not what was read in the code **NOT RUN 2026-12-09 (owner's laptop, a local session) - needs Ajmal.** Only Revit 2024 (session 72052) is open and connected on this PC; this group asks for Revit 2020 first. Revit 2020 is installed but not running, and a Revit started now has Changes OFF and its bridge not connected - both are the owner's to turn on. Not run on 2024 in its place. |
| **ST5** | **Negative (tie), possibly unreachable.** A size parameter Revit will not tie to the connector - a reporting Length parameter first | One of: `refused` *"The connector's ... cannot be tied to ..."* or *"Revit would not tie the connector's ..."* with `sizedBy` empty and no connector; or an earlier refusal naming the parameter, before any connector is made. Never `fragment_threw`. Record which - it settles whether the tie refusal can be reached **NOT RUN 2026-12-09 (owner's laptop, a local session) - needs Ajmal.** Only Revit 2024 (session 72052) is open and connected on this PC; this group asks for Revit 2020 first. Revit 2020 is installed but not running, and a Revit started now has Changes OFF and its bridge not connected - both are the owner's to turn on. Not run on 2024 in its place. |
