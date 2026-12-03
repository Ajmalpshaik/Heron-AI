# Needs checking — Group RR

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RR - two new reads, REPORT_ROOM_LIMITS and REPORT_HVAC_ZONES - DRAFT until proved (2026-12-03)

**Tracked as GitHub issue [#1639](https://github.com/Ajmalpshaik/Heron-AI/issues/1639) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-224](../fragment-issues/section-5b-rows-201-225.md), GitHub issue
[#955](https://github.com/Ajmalpshaik/Heron-AI/issues/955), worked in a cloud container with no Revit. Plain questions
about HVAC zones and about how high rooms go reached writes, because no read answered them. Two reads were made:
**REPORT_ROOM_LIMITS** ([card](../../brain/fragments/report-room-limits/fragment.yaml)) says where each room or space
stops at the top - Upper Limit, Limit Offset, the top above its floor - and whether it reaches the underside of the
floor or roof of this model over its location point, found by cutting a vertical line with the slab's solid;
**REPORT_HVAC_ZONES** ([card](../../brain/fragments/report-hvac-zones/fragment.yaml)) reads every HVAC zone - its level,
the spaces in it, its outdoor air option in Revit's words, and every parameter it carries as the Properties palette
shows it. Both compile on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03). **Nothing here has run in
Revit.** The job file is [`tools/jobs/room-limits-hvac-zones-rr-2026-12-03.yaml`](../../tools/jobs/room-limits-hvac-zones-rr-2026-12-03.yaml).

**Where:** Revit 2020 on the owner's Windows PC, the add-in built from `main` once this merges
(`python tools/heron-ready.py`). A **scratch copy** of the owner's test model, arranged as each card's
`tests/cases.yaml` says - never a working model. Both are reads: nothing is kept or discarded.

| ID | Do this | Pass looks like |
|---|---|---|
| **RR1** | **LOCAL, Revit 2020.** Level 1 at 0 and Level 2 at 4000 mm, a 300 mm floor on Level 2 over three rooms on Level 1: A at Upper Limit Level 2, Limit Offset -300; B at Level 1, 2700; C at Level 2, 0. Select A, B and C; `revit_read` `REPORT_ROOM_LIMITS` - *"which rooms go up to the slab"* | `reachesSlab` [A], `stopsShort` [B], `throughSlab` [C]; `gapsMm` A 0, B 1000, C -300; each slab named is the Level 2 floor, its underside 3700 mm above the floor; every Upper Limit and Limit Offset matches the Properties palette. **FAIL:** any room in another list, or a gap off by the floor's thickness - the top or the underside measured from the wrong face **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-room-limits` and `report-hvac-zones` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RR2** | **LOCAL, Revit 2020. Negative - the slab a room stands on is not over it.** A room on Level 2, standing on the Level 2 floor, with no floor or roof above it in this model | `noSlabAbove` holds it; `reachesSlab`, `stopsShort` and `throughSlab` are empty. **FAIL:** the room named as reaching or set through the Level 2 floor **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-room-limits` and `report-hvac-zones` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RR3** | **LOCAL, Revit 2020. Negative - not a room.** Two walls and a door selected; the same read | `notSpatial` holds all three, every other list empty **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-room-limits` and `report-hvac-zones` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RR4** | **LOCAL, Revit 2020.** Two HVAC zones made in Revit (Analyze > Zone): ZONE 1 with two spaces, its outdoor air option set so its own figures are used and Outdoor Air per Person 10 L/s; ZONE 2 with one space, left as Revit made it; one space in no zone. Nothing selected; `revit_read` `REPORT_HVAC_ZONES` - *"show the settings of the hvac zones"* | `zones` holds ZONE 1, ZONE 2 and the Default zone; `spaceCounts` 2, 1 and the spaces in no zone; `outdoorAir` and every value in `settings` read in the same words and units as each zone's Properties palette, ZONE 1's Outdoor Air per Person 10 L/s. **FAIL:** a value in other units or other words than the palette, or a space counted in the wrong zone **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-room-limits` and `report-hvac-zones` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RR5** | **LOCAL, Revit 2020. Negative - a space is not a zone.** Two MEP spaces and a duct selected, no zone | `zones` empty and `notZones` holds all three. **FAIL:** any zone read **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-room-limits` and `report-hvac-zones` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RR6** | **LOCAL, Revit 2027.** RR4 again on Revit 2027, where the zone's typed properties are gone and Zone.Spaces is marked obsolete | The same lists as on 2020, read through the parameters. **FAIL:** a refusal or an empty `settings` - write down what 2027's zone category holds **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-room-limits` and `report-hvac-zones` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RR7** | **LOCAL, Revit 2020 then 2024. `REPORT_HVAC_ZONES` version 2 - outdoor air Revit ignores** ([D-222](../decisions/D-222.md), row 5b-225, issue [#922](https://github.com/Ajmalpshaik/Heron-AI/issues/922)). RR4's arrangement, then ZONE 2's Outdoor Air per Person set to 10 L/s with its outdoor air option left as Revit made it (From Space Type). Nothing selected; the same read - *"which zones have outdoor air that revit ignores"* | `ignoredOutdoorAir` [ZONE 2], its line *"REVIT IGNORES THIS ZONE'S OUTDOOR AIR (Outdoor Air per Person 10 L/s) until the option is From Zone - nothing was changed"*; ZONE 1 (From Zone) not in it; ZONE 2's option still From Space Type in its Properties palette afterwards. **Then clear ZONE 2's figure** and read again: `ignoredOutdoorAir` empty. **Write down the option's integer** as the read shows it in `settings` - the card takes 1 as From Zone, from the probe of 2026-09-25. **FAIL:** ZONE 1 flagged, ZONE 2 missed, or the option changed by the read. Built 2026-12-03 (session B9, a cloud session) - **NOT RUN** |
