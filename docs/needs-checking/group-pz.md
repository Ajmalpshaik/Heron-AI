# Needs checking — Group PZ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PZ - CONNECT_AIR_TERMINALS version 3: the duct chosen from the ones that fit, and joined read off the partners - DRAFT until proved (2026-11-23)

**Tracked as GitHub issue [#1312](https://github.com/Ajmalpshaik/Heron-AI/issues/1312) since 2026-11-23** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**LOCAL work - it needs Revit on the owner's PC.** A cloud session cannot run any of it.

**Why:** work-note item WN-79 of issue [#1005](https://github.com/Ajmalpshaik/Heron-AI/issues/1005) - C05 of
the fragment review plan *(retired 2026-12-04, row 5b-2146 - its lasting part in [09 §6](../09-skills-and-fragments.md#6-fragment-split--merge--evolution))*. Version 2 of
[`CONNECT_AIR_TERMINALS`](../../brain/fragments/connect-air-terminals/fragment.yaml) took a terminal's first End
connector whatever its domain, let the `IsConnected` flag decide both the skip and the result, and chose the
nearest duct before asking whether it could take the terminal. **Version 3** taps Air Terminals only (by
category), uses the terminal's duct connector, reads *joined* off the physical partners in `AllRefs` (the rule
`REPORT_CONNECTORS` uses - not the terminal itself, not an `MEPSystem`), filters the ducts first - a straight
duct, not on the opposite air system - then takes the nearest within `maxDistanceMm`, and after the tap counts a
terminal only when it is joined to THAT duct, directly or through the one fitting between them. A sprinkler or
fixture head's skip and join read the partners too. Its C# changed, so it is **DRAFT** until this group runs and
Ajmal PS signs (D-30). The version 2 proof stays on the card as the record.

**Not yet run anywhere.** Compiled for Revit 2020 to 2027 (`tools/check-fragments-compile.py`, in a cloud
container, 2026-11-23). **Not known, and what PZ1 settles first:** what Revit puts in the terminal connector's
`AllRefs` after `ConnectAirTerminalOnDuct` - a takeoff fitting whose other side reaches the duct, or the duct
itself. If it is neither, version 3 refuses every good tap as *"does not reach duct N"*: write down what the
terminal is joined to, and that is a fix to the card, not a pass.

**The model: a scratch copy, never the working model** - a sample project with ductwork saved as
`%TEMP%\heron-work\pz\pz-project.rvt`. Revit 2020 first, then 2024. Every run is Undone after.

| ID | Do this | Pass looks like |
|---|---|---|
| **PZ1** | *Positive - the ordinary tap.* Two supply diffusers under one supply duct, `ducts=Ducts`, `maxDistanceMm` 1500, Keep. `REPORT_CONNECTORS` on the diffusers after | `connected 2`, each `tapped into <the duct>`; `REPORT_CONNECTORS` shows each diffuser's duct connector joined to a takeoff (or the duct) and none in `flagDisagrees`. Write down what each diffuser is joined to. Undo **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** The card is still DRAFT at version 3, the version this group names. Its proof block is version 2's (2026-11-02, *Project2*, Revit 2024): `connected 2`, each *tapped into 1201669, 498 mm away* - the version 2 code, which read *joined* off the flag. Nothing recorded runs version 3's join read, so what a diffuser is joined to after the tap is still unknown. |
| **PZ2** | *Negative - a nearer duct of the wrong system.* One supply diffuser with a RETURN duct about 300 mm from its connector and a SUPPLY duct about 900 mm from it, `maxDistanceMm` 1500, Keep | Tapped into the SUPPLY duct; its finding says the return duct was passed over, *"it is return air and the terminal is supply air"*. Version 2 tapped the return duct. Undo **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** Nothing recorded runs this case; version 2's proof has no return duct. |
| **PZ3** | *Negative - only the wrong system in reach.* The same diffuser with the supply duct out of reach (`maxDistanceMm` 500) | No tap made: the diffuser in `noDuctNear`, the finding naming the return duct as passed over; nothing in `moved`, and nothing in the model changed **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** Nothing recorded runs this case; version 2's negative (`maxDistanceMm=10`, 0 tapped) had no wrong-system duct in reach, so it does not answer the passed-over finding. |
| **PZ4** | *Negative - not an air terminal.* A fan coil unit or AHU (Mechanical Equipment with a duct spigot) handed in with one diffuser | The equipment in `refused` as *"not an air terminal"*, untouched; the diffuser tapped. Undo **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** Nothing recorded runs this case; no equipment was handed in. |
| **PZ5** | *Regression - a head still branches.* One pendent sprinkler 600 mm beside a straight wet main 500 mm above it, `ducts=Pipes`, `maxDistanceMm` 1500, Keep | `branched 1`, riser and arm drawn and joined at the head - the head's join now read off its partners. Run again: the head in `alreadyConnected`. Undo **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed.** Nothing recorded runs this case on version 3 - the head's join is now read off its partners. |

**Version 4, 2026-12-03 (session B9, a cloud session with no Revit; issue [#922](https://github.com/Ajmalpshaik/Heron-AI/issues/922), [D-231](../decisions/D-231.md)).** The owner's answers on rows 5b-187 and 5b-1570: `connect-air-terminals` is **version 4**, still DRAFT. **Nothing moves a terminal:** each tap is made in its own SubTransaction and the terminal read again after a regeneration - more than 1 mm from where it was, or turned, and that tap is rolled back, the terminal named in `needsDrop` with *"It needs a drop (flex or rigid), not a direct tap"*; a tap Revit accepts that does not join the terminal to the duct chosen is rolled back too. **`CONNECT_INTO_MAIN` is merged in and DEPRECATED:** a fixture's one open connector whose system is the main's, and `created`. A new read, **`CHECK_AIR_TERMINAL_SYSTEMS`** ([card](../../brain/fragments/check-air-terminal-systems/fragment.yaml), DRAFT), flags a terminal joined to another air system. PZ1 to PZ5 now run version 4 and their pass is unchanged, except that PZ1's diffusers must sit where Revit need not move them. **Group LP's LP3 to LP5 are run here too** - its job file's two Connect Into jobs name `connect-air-terminals` since this change - and count as PZ8 to PZ10. All three cards compile for Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03). **Nothing below has met Revit.**

| ID | Do this | Pass looks like |
|---|---|---|
| **PZ6** | *Negative - THE ROW 5b-187 ARRANGEMENT, RUN FIRST, Revit 2024.* Three `M_Supply Diffuser: 600 x 600 Face 300 x 300 Connection` under 400 x 300 ducts whose underside is at 2850 mm: one at 2300 under the supply duct, one at 2748 with its neck touching it, one at 2300 under the return duct; `ducts=Ducts`, `maxDistanceMm` 1000, Keep. Spot elevations on all three, and the number of duct fittings in the model, before and after | The two at 2300 NOT tapped: each in `needsDrop` and in `refused` *"Revit would move it 550.0 mm ... the tap was TAKEN BACK ... needs a drop (flex or rigid), not a direct tap"*; their spot elevations still 2300; no fitting added for them. The one at 2748 in `needsDrop` too if Revit still lifts it 101.6 mm, else tapped with `moved` empty. Nothing joined to the return duct. **FAIL:** any spot elevation changed, or a fitting left for a terminal in `needsDrop`. Undo |
| **PZ7** | *Positive - a terminal Revit need not move.* One diffuser whose connector already touches the underside of a supply duct, the same run | `connected 1`; `created` the tap fitting's id, named in the finding; `needsDrop` and `moved` empty. If it is taken back at a fraction of a millimetre over, write the figure down for the owner - never change the 1 mm. Undo |
| **PZ8** | *LP3 on version 4.* The LP job file's second job (`connect-air-terminals`, `connect-lp`), `--write`, rolled back - THE NEGATIVE FIRST | Negative, `maxDistanceMm` 10: the diffuser in `noDuctNear`, `created` empty. Positive: `connected 1`, `created` the takeoff's id - or the diffuser in `needsDrop` if Revit would move it; write down which |
| **PZ9** | *LP4 on version 4.* The LP job file's third job (`connect-air-terminals`, `sink-lp`), `--write`, rolled back - THE NEGATIVE FIRST | Negative, `ducts` "Ducts": nothing drawn, *no straight pipe was handed in as a main*. Positive: riser and arm from the SANITARY connector on the Sanitary pipe's type and system, their ids in `created`; cold and hot still open |
| **PZ10** | *LP5 on version 4 - never guessed.* `sink-lp-two`, the sink selected, `ducts` "Pipes", `maxDistanceMm` 1500, `--write`, rolled back | Nothing drawn; `refused` names the sink's three connectors and both systems - *hand in the one main its connector belongs on*; `created` empty |
| **PZ11** | *`CHECK_AIR_TERMINAL_SYSTEMS`, positive - RUN FIRST.* A scratch copy with a Supply Air and a Return Air duct side by side: supply diffuser A on the supply duct and return grille C on the return duct, both by Revit's own Connect Into; supply diffuser B joined to the return duct (PZ6's arrangement on version 3, or Connect Into by hand); supply diffuser D placed and joined to nothing. Nothing selected; `revit_read` - *"is any supply diffuser on a return duct"* | `mismatched` [B], its finding naming the duct or takeoff *"on return air"*; `checkedTerminals` A, B, C; `notJoined` [D]. **Write down what `REPORT_CONNECTORS` shows for B's connector and the duct's** - the read depends on Revit giving the two sides different systems. **FAIL:** B not flagged, or A or C flagged |
| **PZ12** | *`CHECK_AIR_TERMINAL_SYSTEMS`, negative.* A and C selected | `mismatched` EMPTY, `checkedTerminals` A and C. **FAIL:** either flagged |
| **PZ13** | *`CHECK_AIR_TERMINAL_SYSTEMS`, negative - not a terminal.* A duct and a fan coil unit selected | `notTerminals` holds both; nothing else read |

**Matched to the recorded proofs, 2026-12-03 (R7, a cloud session with no Revit; issue #1312).** `connect-air-terminals` is DRAFT at version 3, the version this group names; the only proof on its card is version 2's (2026-11-02). No night run since has touched it, and no later group runs it (Group AJ and Group LP name it only as the version 2 record; the "version 3" Group LP speaks of was moved out to `CONNECT_INTO_MAIN` and is a different change). All five items are still owed, none struck; each says what the old proof does not cover.

**Signing, once PZ1 to PZ5 pass:** the card's proof is written by `tools/batch-prove.py` with the owner, and
`heron-status` set to PROVEN in the same change - never by a session, and never on a working model.
