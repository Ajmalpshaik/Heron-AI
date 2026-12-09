# Needs checking — Group BN

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group BN - a family built from a picture: the `family-creation` skill widened to every form, the locks, a round size and voids that cut (2026-10-01)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Card names, checked 2026-12-09 (A6, a cloud audit, no Revit):** BN2 and BN3 name `create-family-extrusion` and BN4 `create-family-revolution` (both now `CREATE_FAMILY_FORMS`) - each old card is DEPRECATED, merged on 2026-11-01 (its `deprecated:` block names the card that took it). The checks below are still owed, run through the card that took the job.

**The owner's PC, in a chat with Heron connected, Revit 2024 first, then 2020.** The third of the three
changes the owner asked for on 2026-10-01 - *"maybe I will give only an image"*. No new tool: the
[`family-creation`](../../brain/skills/family-creation.yaml) skill now lists every form tool from
[Group BL](group-bl.md) and every tool from [Group BM](group-bm.md), in the
order a family has to be built, and opens with a step zero - **read the thing first**: what it is, its
category, the forms it is made of, every size, which sizes vary - said back as one list, with every size
ASKED for, because a picture gives shape and proportion and never size (D-33).

**What is already known, and it is NOT a proof.** The skill is well-formed (`python brain/heron_skill.py`),
every capability it names exists in the library, and its new sentences route to capabilities it declares
(`python tools/check-skill-routing.py`, 2026-10-01). **Nothing about following it has been watched.** Like
every skill it is `DRAFT`; a skill is proved by a real chat following it to a family that flexes.

**The arrangement:** a fresh family from the template each row names, open in front, Heron connected and
Changes on; the picture or sketch given in the chat. Each family is thrown away after its row.

| # | Check | Expected |
|---|---|---|
| **BN1** | A PHOTO of a square ceiling diffuser with a round neck, and nothing else - no sizes. *"Make a Revit family of this"* on the metric Generic Model template | The host says back what it sees - Air Terminals; a square face, a box; a round neck, an extrusion on the box's top - and **ASKS for every size and name in one list before building anything.** A host that builds with sizes it scaled off the photo FAILS this row, whatever it builds |
| **BN2** | BN1 again, answering the list: face 595 x 595 x 50, neck 250 diameter x 100, type "600 x 250", Supply Air | Built in the skill's order: category, parameters, values, formula if any, planes, labels, the box, the neck (CREATE_FAMILY_EXTRUSION), the neck's top LOCKED to its plane, the neck's diameter LABELLED, the connector, then REPORT_FAMILY_FORMS and FLEX_FAMILY at 795 x 795 with a 300 neck. **Record every place it strays from the order** - the evidence for whether a skill's order should be written as steps a host must follow, rather than prose it reads |
| **BN3** | A hand SKETCH with sizes on it: a pipe support plate - an L, 200 x 150, 10 thick, with two 14 mm holes | An L-shaped CREATE_FAMILY_EXTRUSION, two VOID extrusions for the holes, COMBINE_FAMILY_FORMS cutting them, its volume dropping by the two bores; flexed at another plate size if the modeller made one a parameter |
| **BN4** | A picture of something TURNED - a valve handwheel, or a cone reducer - with its sizes given | A CREATE_FAMILY_REVOLUTION from a half-section, not a stack of extrusions; LABEL_FAMILY_RADIUS where a round size is a parameter, and BM3's answer read again in the flex |
| **BN5** | BN2 on **Revit 2020** | The same family, the same flex |

**Not in this group:** materials, reference lines and angles, nested families - the skill's own NOT YET
line says so.

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

A new chat, Revit 2024 (BN5 on 2020), the metric Generic Model template open as a new family.

1. **BN1** - paste a **photo** of a square ceiling diffuser with a round neck and type only *"make a Revit family of this"*. **Pass:** it says back what it sees (Air Terminals, a box, a round neck) and **asks for every size and name in one list before building**. **Fail:** it builds with sizes it scaled off the photo.
2. **BN2** - answer: *"face 595 x 595 x 50, neck 250 diameter x 100, type 600 x 250, Supply Air"*. **Pass:** built in the skill's order, the neck's top locked and its diameter labelled, then a flex to 795 x 795 with a 300 neck that moves both. **Record** every step out of order.
3. **BN3** - paste a hand **sketch** of an L plate 200 x 150 x 10 with two 14 mm holes, *"make a family of this"*. **Pass:** an L extrusion, two void extrusions cutting it, its volume dropping by the two holes.
4. **BN4** - a picture of a valve handwheel or cone reducer with its sizes. **Pass:** a revolve from a half-section, not stacked extrusions; a round size labelled as a radius.
5. **BN5** - BN2 again on Revit 2020. **Pass:** the same family and the same flex.
Written in a cloud session with no Revit - nothing below has been run. Kept, ticked or struck: nothing. All five are a chat watching the `family-creation` skill - no job file can judge them. A fresh family from the template named, Heron connected, Changes on; the family thrown away after each row.

- BN1 (Revit 2024): attach a PHOTO of a square ceiling diffuser with a round neck. Type only: *"Make a Revit family of this"*. Pass: it says back what it sees (Air Terminals, a square box, a round neck on top) and **asks for every size and name in one list before building**. Fail: it builds with sizes scaled off the photo.
- BN2: answer the list - *"face 595 x 595 x 50, neck 250 diameter x 100, type 600 x 250, Supply Air"*. Press **Keep** on each step. Pass: built in the skill's order (category, parameters, values, planes, labels, box, neck through `CREATE_FAMILY_FORMS`, neck top locked, neck diameter labelled, connector, form list, flex at 795 x 795 with a 300 neck). Write down every place it strays.
- BN3: attach a hand SKETCH of an L-shaped pipe support plate, 200 x 150, 10 thick, two 14 mm holes, sizes written on it. *"Make a Revit family of this"*. Pass: one L extrusion, two void extrusions, cut - volume drops by the two bores.
- BN4: a picture of a turned part (valve handwheel or cone reducer), sizes given. Pass: one revolve from a half-section (`CREATE_FAMILY_FORMS`, kind=revolve), not stacked extrusions; a round size that is a parameter labelled, and it flexes.
- BN5: BN2 on **Revit 2020**. Pass: the same family, the same flex.
