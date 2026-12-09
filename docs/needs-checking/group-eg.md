# Needs checking — Group EG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-15 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group EG - a tag turned as well as moved: `OFFSET_TAGS_FROM_HOST` version 2 (2026-10-15)

**Tracked as GitHub issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for on 2026-10-15 on a real project (Revit 2020, a BIM 360 model that is never written to for a proof):
the cut-out tags in a builders-work plan were to sit inside the building, with no leader, and *"same
orientation as the opening"* - Horizontal for openings in east-west walls, Vertical for the one in a
north-south wall. [`OFFSET_TAGS_FROM_HOST`](../../brain/fragments/offset-tags-from-host/fragment.yaml)
(FRG-VIEW-113) moved all five and took the leaders off, but nothing in the library set a tag's orientation -
only `COPY_TAGS_TO_REPLACEMENTS` copies one - so the owner turned the last tag by hand.
[Row 5b-484](../fragment-issues/section-5b-rows-476-500.md) has the finding.

**What changed.** Version 2 takes five optional switches, and with none of them it is version 1:
`orientHorizontal`, `orientVertical`, `orientModel` or `orientToHost` - one choice, two at once refused - and
`keepHead`, which leaves each head where it is so a tag can be turned without moving it. `orientToHost` reads
the way the tag's element runs in the view: a family's hand direction (along the wall for a door or an opening
hosted in one), else its facing turned a quarter, else the line of a duct, pipe or wall, else the wall an
opening is cut in. Each tag is turned before its head is placed, and its orientation is read back; one Revit
keeps the other way is put back whole. The card stays **DRAFT** - it was never proved, so no proof went stale,
and Group AY's rows still decide version 1's behaviour.

**What each release allows**, read off the reference assemblies one release at a time on 2026-10-15
(`tools/api-surface --members`): an element tag's `TagOrientation` takes Horizontal and Vertical on every
release 2020 to 2027, and **Model only from 2022** - the enum has no such value on 2020 and 2021, so asking
an element tag for Model there is refused and the tag left as it was. **A room, space or area tag's own
orientation takes Horizontal, Vertical and Model on every release 2020 to 2027.** Whether Revit then
accepts a value for a given tag family is in no assembly; it is what the read-back and these rows find out.

**Compiled for every release 2020 to 2027.** The job file's dry run reads all three jobs runnable, and Group
AY's version 1 job still reads runnable with none of the new switches in it.

**FIRST RUN IN REVIT, 2026-10-15 - ON THE REAL PROJECT, SO NOT THE PROOF.** The session that asked for
version 2 ran the card as committed (`f4cd49ea`) the same day, on the owner's word, from a copy in its scratch
root through the bridge client - not the live server - on model 4355-BHVD-3D-21P60-ST001I in Revit 2020
(session 3460), view *PLAN AT EL. +115.292__Builders Work Layouts 3*: tag 6650538 (a Generic Model tag on
opening 6650523, in a north-south wall), chained from `filter-elements-by-id`, with
`tagCategories=Generic Model Tags`, both offsets 0, `addLeader=keep`, `orientVertical=true` and
`keepHead=true`. As that session reported it (not re-read here): rolled back first, *"1 tag(s) changed with
each head left where it was ... turned Vertical. 1 turned"*, every head within 0 mm; then kept, `turned` 1,
and read back separately - the head unchanged at (1067220, 931902) and the orientation Vertical. **What it
does not settle:** a real model, which the proof must not be; `orientVertical`, not `orientToHost`; one tag;
and no negative case. EG1 to EG7 below still decide it.

**THE TEST PROJECT IS A NEW ONE, NEVER THE REAL PROJECT.** The header of
[`tools/jobs/offset-tags-from-host-orientation-2026-10-15.yaml`](../../tools/jobs/offset-tags-from-host-orientation-2026-10-15.yaml)
says how to make it: four walls as a rectangle on an unrotated Level 1 plan, a door in the middle of each,
the four door tags Horizontal with no leader, and one tagged room. **Ask the owner before opening it** in a
Revit that has the real project open, and have him Synchronize with Central first.

**Matched to the recorded proof, 2026-12-03 (D1, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)).** `offset-tags-from-host` is PROVEN at version 2 (Ajmal PS 2026-10-18, commit 73408ddf), but **its signed run never turned a tag**: the positive left `orientHorizontal`, `orientVertical`, `orientModel`, `orientToHost` and `keepHead` out (`turned 0`), and the negative was Room Tags handed in. So the PROVEN word on the card rests on version 1's behaviour and the turning this group added is unproved. All seven items are still owed; nothing was run again.

| # | Run | Look for |
|---|---|---|
| **EG1** | The job file's first job: the four door tags, `orientVertical` and `keepHead`; the negative gives `orientVertical` and `orientHorizontal` together | `turned` 4, `report` "0 Horizontal, 4 Vertical" and every head within 0 mm of where it was; the negative refused before any tag is touched, naming both switches, `moved` 0 **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed proof of version 2 (Ajmal PS, 2026-10-18, commit 73408ddf; Project1, Revit 2020, session 2648) never turned a tag: its positive left every orientation switch out (`orientVertical false`, `orientToHost false`, `keepHead false`, `turned 0`, each tag "turned as it was"), and its negative was a tag handed in with `tagCategories=Room Tags` (`otherCategory 1`, nothing moved). So PROVEN on this card rests on version 1's behaviour; the turning this group added is not proved. The only turning run on record is the 2026-10-15 chat run on the real project (one Generic Model tag, `orientVertical` with `keepHead`, `turned 1`, no negative), which is not a proof and not four door tags. The both-switches refusal never ran. |
| **EG2** | The second job: the room tag, `orientVertical` and `keepHead`; the negative asks it to follow its room (`orientToHost`) | `turned` 1, "1 Vertical" - a room tag turned on Revit 2020; the negative `noDirection` 1 and `moved` 0 **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed proof of version 2 (Ajmal PS, 2026-10-18, commit 73408ddf; Project1, Revit 2020, session 2648) never turned a tag: its positive left every orientation switch out (`orientVertical false`, `orientToHost false`, `keepHead false`, `turned 0`, each tag "turned as it was"), and its negative was a tag handed in with `tagCategories=Room Tags` (`otherCategory 1`, nothing moved). So PROVEN on this card rests on version 1's behaviour; the turning this group added is not proved. No room tag was turned. |
| **EG3** | The third job, which writes the proof draft: the four door tags, `orientToHost` and `keepHead`; the negative hands the same four in with `tagCategories=Room Tags` | `turned` 2 and `alreadyThere` 2, "2 Horizontal, 2 Vertical", `offAxis` 0, `noDirection` 0; the negative `otherCategory` 4, nothing turned **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed proof of version 2 (Ajmal PS, 2026-10-18, commit 73408ddf; Project1, Revit 2020, session 2648) never turned a tag: its positive left every orientation switch out (`orientVertical false`, `orientToHost false`, `keepHead false`, `turned 0`, each tag "turned as it was"), and its negative was a tag handed in with `tagCategories=Room Tags` (`otherCategory 1`, nothing moved). So PROVEN on this card rests on version 1's behaviour; the turning this group added is not proved. `orientToHost` never ran. The negative half is matched in shape only: the proof's negative handed a door tag in with `tagCategories=Room Tags` and read `otherCategory 1`, nothing turned - this row's is four tags, `otherCategory 4`. |
| **EG4** | The second route, THEN the signature: in a chat run of EG3's positive on the same new project (kept, not rolled back), look at the plan and select each door tag | the WEST and EAST walls' door tags read up the sheet and Properties says Orientation **Vertical**; the SOUTH and NORTH ones read across and say **Horizontal** - **read on screen, not inferred from `turned`**. Write what was seen into the draft's `second_route`, then `python brain/heron_validate.py accept offset-tags-from-host --by "Ajmal PS"` and set `heron-status: PROVEN` **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signature was given (commit 73408ddf) before this reading was done, and on a proof that never turned a tag (see EG1), so the card's `second_route` still reads NOT ESTABLISHED and nothing on screen has been compared with `turned`. This row's reading is the open half. |
| **EG5** | The real job's shape, a chat run on the same new project: the door tags with `offsetRightMm=0`, `offsetUpMm=-8`, `addLeader=false` and `orientToHost` | every tag moved 8 mm below its door on paper AND turned the way its wall runs, no leader, every head within 0 mm of its target - the head is placed after the turn **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed proof of version 2 (Ajmal PS, 2026-10-18, commit 73408ddf; Project1, Revit 2020, session 2648) never turned a tag: its positive left every orientation switch out (`orientVertical false`, `orientToHost false`, `keepHead false`, `turned 0`, each tag "turned as it was"), and its negative was a tag handed in with `tagCategories=Room Tags` (`otherCategory 1`, nothing moved). So PROVEN on this card rests on version 1's behaviour; the turning this group added is not proved. No head-after-turn case with `offsetUpMm=-8` ran. |
| **EG6** | `orientModel` on the door tags, `keepHead` - a chat run on Revit 2020 | every one in `refused`, the reason saying an element tag has no Model orientation before 2022, nothing moved or turned. On a Revit 2022 or later the same run must read back **Model** instead - owed until one is on this PC **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed proof of version 2 (Ajmal PS, 2026-10-18, commit 73408ddf; Project1, Revit 2020, session 2648) never turned a tag: its positive left every orientation switch out (`orientVertical false`, `orientToHost false`, `keepHead false`, `turned 0`, each tag "turned as it was"), and its negative was a tag handed in with `tagCategories=Room Tags` (`otherCategory 1`, nothing moved). So PROVEN on this card rests on version 1's behaviour; the turning this group added is not proved. `orientModel` on Revit 2020 never ran; the Revit 2022 or later half has no release to run on yet. |
| **EG7** | A duct drawn at 30 degrees in a plan, tagged; its tag with `orientToHost` and `keepHead` | turned Horizontal, the nearer, and named in `offAxis` with "30 degrees off the view's right" **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed proof of version 2 (Ajmal PS, 2026-10-18, commit 73408ddf; Project1, Revit 2020, session 2648) never turned a tag: its positive left every orientation switch out (`orientVertical false`, `orientToHost false`, `keepHead false`, `turned 0`, each tag "turned as it was"), and its negative was a tag handed in with `tagCategories=Room Tags` (`otherCategory 1`, nothing moved). So PROVEN on this card rests on version 1's behaviour; the turning this group added is not proved. No duct at 30 degrees was tagged. |

### Ready to run (2026-12-09)

*Written by J8 in a cloud session with no Revit. Nothing here was run; nothing is struck.* Use the new **Heron Tag Turn** project in Revit 2020, never the real BIM 360 project. Set `HERON_CLIENT_ID=heron-pc`. For the chat lines, **Ask to Keep ON**; press **Discard** unless the line says Keep.

- **EG1, EG2, EG3 - command line, Revit 2020.** The card is PROVEN on 2020, but its proof never turned a tag, and batch-prove reads it ALREADY. So run the three `validate` lines in the header of [`j8-eg-offset-tags-turn-revit2020-2026-12-09.yaml`](../../tools/jobs/j8-eg-offset-tags-turn-revit2020-2026-12-09.yaml), one at a time. That file replaces `offset-tags-from-host-orientation-2026-10-15.yaml`, whose three jobs are refused for the retired select-by-category-name. **Pass** is in each row's Look for, e.g. EG1: `turned` 4, "0 Horizontal, 4 Vertical", and its negative refused naming both switches. **Fail:** a negative that turns a tag, or a head that moved.
- **EG4 - chat, KEEP, then your eyes.** Select the four door tags and type *"turn these tags to follow their doors, keep the heads where they are"*. Press **Keep**. Select each tag and read Orientation in Properties. **Pass:** the west and east door tags read up the sheet and say **Vertical**; the south and north ones read across and say **Horizontal**. **Fail:** any one the other way. Write what you saw on the EG4 row.
- **EG5 - chat.** Type *"put the door tags 8 mm below their doors with no leader, turned the way each wall runs"*. **Pass:** every tag 8 mm below its door on paper, turned to its wall, no leader, every head within 0 mm. **Fail:** a tag turned but not moved, or moved but not turned.
- **EG6 - chat, Revit 2020.** Type *"set the door tags to Model orientation, keep the heads where they are"*. **Pass:** every tag in `refused`, the reason saying an element tag has no Model orientation before 2022, nothing moved. **Fail:** anything turned. The 2022-or-later half is owed until a Revit 2022 or later is on this PC (Model then read back).
- **EG7 - chat.** Draw a duct at 30 degrees in the plan, tag it, select the tag and type *"turn this tag to follow its duct, keep the head"*. **Pass:** turned Horizontal, and named in `offAxis` with "30 degrees off the view's right". **Fail:** turned Vertical, or not named.
