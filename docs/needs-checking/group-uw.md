# Needs checking — Group UW

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group UW - a picture of a family's parts shows only those parts, and a pick inside a link is named - BUILT, NOT RUN IN REVIT (2026-12-28)

**Tracked as GitHub issue [#2481](https://github.com/Ajmalpshaik/Heron-AI/issues/2481) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2610](../fragment-issues/row-5b-2610.md), issue [#2208](https://github.com/Ajmalpshaik/Heron-AI/issues/2208): on
Revit 2024 a family's connectors and the parts round the one asked for were named as hidden and were drawn. And
[row 5b-2612](../fragment-issues/row-5b-2612.md): a door picked inside a link was answered *Nothing is selected in Revit*. Both
repaired by a session with no Revit. [Row 5b-2614](../fragment-issues/row-5b-2614.md), a refusal that did not say which input was
empty, [row 5b-2615](../fragment-issues/row-5b-2615.md), a revision found by its full name alone, and
[row 5b-2616](../fragment-issues/row-5b-2616.md), a 3D view refused by the name Heron writes, are checked here too.

**What was checked without Revit:** the add-in compiles for Revit 2020 to 2027; the rule for what may be said to be hidden runs in
`tests/test_picture_fit.py`, and the words for a linked pick and for an input's name in
`tests/test_binding_note.py`. **Nothing here is a proof.**

**First: this is add-in code.** Install this build with Revit closed. Until then the old add-in answers, and the checks below fail as
they did before.

**Where, UW1 to UW9:** a new scratch family, or a scratch copy, **never a job's family**: about twelve forms, one of them small, two
nested parts, three connectors on faces away from the small form. **UW10 to UW17:** a scratch project with a linked model that has
doors. Nothing is saved. Revit 2024 first, then 2020, then 2027.

| ID | Do this | Pass looks like |
|---|---|---|
| | *A picture of a family's parts* | |
| **UW1** | **One small part, in 3D.** `revit_view_image` with `elements=[the small form]`, `width=900`; again with `side=front-right` | The small form fills the picture and is not cut. No connector symbol anywhere. *Hidden from the picture* names only things that are not in it, and *Connectors not asked for are not drawn* gives the three ids. **Write down** if it says of a connector that Revit does not list it, and whether it is drawn. This is also the first picture of a view in this mode that was never opened |
| **UW2** | **The same part from the front.** `view=Front`, `around=[the small form]` | The part fills the picture, no connector symbol, and the connectors are said to be left out. No *The picture is not the region's shape* |
| **UW3** | **No frame of Revit's round it.** Look at the edges of the UW1 and UW2 pictures | No coloured *Temporary Hide/Isolate* border and no such words in the picture |
| **UW4** | **What stays is still there.** `elements=` two forms with a third small one wholly between them, not asked for | The third is in the picture, and is not named as hidden |
| **UW5** | *Must not be hidden:* **a connector asked for.** `elements=[the small form],[one connector]`; then the connector alone; then `view=Front`, `around=` the same two | The connector is in the picture, or it is named as left out with a reason, as Revit 2020 did (*has no extent in the model*). Never an empty picture, and never in the list of connectors not drawn while it is drawn |
| **UW6** | **The family's own view is as it was.** Hide one form by hand with *Temporary Hide/Isolate* in the Front view, then UW2 again; then *Reset Temporary Hide/Isolate* | The Front view still has its own frame and its one hidden form after the picture, and the reset brings that form back. **Write down** whether the form is in the picture |
| **UW7** | **Nothing is kept.** Before and after UW1 to UW5: the number of elements, of views and of 3D views, and the Undo list | The same numbers. The Undo list has nothing new |
| **UW8** | *Must not change:* **a project.** The same calls on the add-in before and on this one, on a copy of Revit's own sample: three ducts under a slab by `elements=`; a small region of a plan with long grids by `around=` | The same pictures and the same words, no *Connectors* sentence. The slab is hidden and named |
| **UW9** | **Revit 2020 and Revit 2027.** UW1, UW2 and UW5 on each | The same. On 2020 **write down** whether anything is named as *still drawn* that is not in the picture: that would mean its list does not follow a temporary hide |
| | *A pick inside a link* | |
| **UW10** | **One door of the link**, picked with Tab by hand. COUNT_ELEMENTS on the selection; then two doors of it, READ_ELEMENT_PARAMETERS | Still refused. It says *What is selected in Revit is inside a linked model*, *1 element in* and the link's name, then 2; never *Nothing is selected*. A pick of one door counts as one |
| **UW11** | **One wall of this model and two doors of the link together.** COUNT_ELEMENTS; then DISPLACE_ELEMENTS as a dry run with only the door picked | It counts 1, and the inputs line says 2 elements in that link were left out. The dry run does nothing to the door, and its inputs line names it |
| **UW12** | *Must not change, Revit 2024 and 2027:* **nothing selected at all**, then one wall of this model alone. COUNT_ELEMENTS | The old words, *Nothing is selected in Revit, and no earlier fragment in this session left a value of that name*; then 1, with no word about links |
| **UW13** | **Revit 2020**, UW10 again; then nothing selected, still with the link; then nothing selected in a model with no link | The first two: it says Revit cannot tell Heron whether something inside a linked model is selected, and claims neither. **Write down** if a linked pick is counted as 1 element there: then Revit 2020 gives the link itself. Without a link: the old words |
| | *Which input was empty* | |
| **UW14** | **Two lists of points, one empty.** PLACE_HOSTED_FAMILY as a dry run with `points` typed and `toRoomAt=` empty; then `toRoomAt=1,2`; then both typed right | Refused twice: *'toRoomAt' was given empty: No points were given*, then *'toRoomAt':* and what is wrong with it. Never a word that `points` is missing. The third goes on as before |
| | *A revision, and the names there are* | |
| **UW15** | **A revision by its other words.** A scratch project with four revisions, two of one description. SET_SHEET_REVISIONS on one sheet as a dry run, `revisionIds` as the description of one, then *4*, *revision 4*, *Seq. 4*, its date and its full name; once with numbering Per Project, once Per Sheet. Then the description two share; then a word none has | The same revision each time. The shared one is refused with both named. The last lists the four, as *Seq. 4 'For issue'* and the date |
| **UW16** | **The names there are.** A tool that takes a level with *level 1* typed for *Level 1*; one that takes a wall type with a letter wrong | Refused as before, and nothing bound. The level's list has *Level 1* first. The wall type's has at most 10, the near one first, and how many more. The answer comes without a wait |
| **UW17** | **A 3D view by the name Heron writes.** MOVE_TO_RAY_HIT as a dry run, `view3d` as *ThreeD: 3D Ortho*, *3D View: 3D Ortho*, *3D Ortho*, its element id, and the default *{3D}*. Then a floor plan's name, then a 3D view template's | The five are taken, each the view meant. The last two are refused: the plan is named as *FloorPlan: ...*, *not a 3D view*; the template as *a view template*. Both list the 3D views there are, no template among them |
