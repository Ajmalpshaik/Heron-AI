# Needs checking — Group SU

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SU - SET_ROUTING_PREFERENCE version 3 adds a rule and sets a rule's size range - PART A RUN IN REVIT 2024 (2026-12-11), DRAFT until signed

**Tracked as GitHub issue [#1997](https://github.com/Ajmalpshaik/Heron-AI/issues/1997) since 2026-12-11** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2227](../fragment-issues/row-5b-2227.md) and [row 5b-2228](../fragment-issues/row-5b-2228.md),
issue [#1995](https://github.com/Ajmalpshaik/Heron-AI/issues/1995). The fire-fighting family build (Revit 2024,
2026-12-10/11) wanted ONE pipe type, *FF - Steel Sch40 Threaded-Grooved*, to take threaded fittings at DN50
and below and grooved ones at DN65 and up - the owner's rule. Heron could only swap the part of a rule already
there, so the second rule in each group and the size ranges were left undone, and a segment swapped from
copper to steel kept copper's 6 - 200 mm. [`set-routing-preference`](../../brain/fragments/set-routing-preference/fragment.yaml)
version 3 adds `mode`: **add** puts a new rule at a position with its range, **size** sets a rule's range,
**swap** (or nothing) is version 2's job. A new rule's range is never guessed; a range that covers a size
another rule in the group covers is refused unless `allowOverlap`; the dialog's *Flange* is taken for the API's
MechanicalJoints. Version 2 was PROVEN (2026-11-13, Revit 2020, P1102 MEP); its C# moved, so it is DRAFT at
version 3. Built on the owner's laptop with no Revit connected to that session: compiles on Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-11); the rules for what is typed are compiled and asked by
`tests/test_binding_note.py`. **Nothing here has run in Revit.** What Revit's `PrimarySizeCriterion.All()`
reads as in numbers, whether the three-argument `AddRule` would take an index equal to the number of rules
(the card does not lean on it), and whether Revit itself counts a range's ends as inside it are not known from
the code - record what comes back.

**Where:** Revit 2024, **a scratch copy, never the owner's test project itself** - that one is open
with his unsaved work (his word through the fire-fittings session, 2026-12-11). Copy the SAVED file
*TRG_PFT_Fire Fittings Test.rvt* (his family library, `03_Fire_Fighting\02_Pipe_Fittings_Threaded_Grooved\03_Test_Model`)
on disk to `%TEMP%\heron-work\su\SU Routing Scratch.rvt` - a file copy, which does not touch the open
project - and open the copy, in front. It holds what he last saved, so SU0 first reads whether the pipe
type and the fittings are in it; if the type is not, duplicate any steel pipe type there as
*FF - Steel Sch40 Threaded-Grooved* and point its Elbows, Unions and Caps rules at the grooved parts
by hand before the run. The add-in from
`main` **after** the pull request that brings version 3 has merged - and pull request
[#1996](https://github.com/Ajmalpshaik/Heron-AI/pull/1996), which it sits on, before it - with
`python tools/heron-ready.py`. Changes ON in Heron's Settings. Every line with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`. **Part A rolls everything back;
Part B is the owner's changes, kept in his test project by the fire-fittings session, and can only run once the card is PROVEN
([D-117](../decisions/D-117.md)) - `revit_change` refuses a DRAFT's kept change.**

**One job file for the proof:** [`tools/jobs/routing-rule-add-and-size-su-2026-12-11.yaml`](../../tools/jobs/routing-rule-add-and-size-su-2026-12-11.yaml).

```bash
python tools/batch-prove.py tools/jobs/routing-rule-add-and-size-su-2026-12-11.yaml --dry-run
python tools/batch-prove.py tools/jobs/routing-rule-add-and-size-su-2026-12-11.yaml --session <pid>
```

The dry run was read on 2026-12-11 with no Revit connected: *WOULD RUN 1*. It does not catch a wrong name -
SU0 does.

**SU0's reads, as command lines** - written here, not run. One conversation id for the series, so the second
line can take what the first left; `--in` stands before the card's name.

```bash
export HERON_CLIENT_ID=heron-pc HERON_CONVERSATION_ID=su0
C="python mcp/client/heron_bridge_client.py fragment --in"

# the one pipe type the job names, and what each of its rules points at now
$C "SU Routing Scratch" select-types --set categories=Pipes --set "familyNameContains=Pipe Types" --set typeNameContains=Threaded-Grooved
$C "SU Routing Scratch" report-routing-preferences --expect-from select-types

# every loaded pipe fitting, as "Family : Type" - the threaded and grooved names
$C "SU Routing Scratch" select-types --set "categories=Pipe Fittings" --set familyNameContains=TRG_PFT --set typeNameContains=

python mcp/client/heron_bridge_client.py release
```

**SU2 to SU4 and SU11, rolled back, one at a time** - each writes its own record, so SU1's is not overwritten. `S` is
the same arrangement as the job file's.

```bash
export HERON_CLIENT_ID=heron-pc HERON_CONVERSATION_ID=su
mkdir -p "$TEMP/heron-work/su"
V="python mcp/client/heron_bridge_client.py validate --in SU\ Routing\ Scratch --write --setup select-types --setup set-selection"
S='--setup-set categories=Pipes --setup-set "familyNameContains=Pipe Types" --setup-set typeNameContains=Threaded-Grooved --negative-setup-set categories=Pipes --negative-setup-set "familyNameContains=Pipe Types" --negative-setup-set typeNameContains=Threaded-Grooved'

# SU2 - Segments maximum to 300, the minimum kept; negative: a maximum below the kept minimum
eval $V $S --set mode=size --set group=Segments --set ruleIndex=0 --set maxSize=300 \
  --negative-set mode=size --negative-set group=Segments --negative-set ruleIndex=0 --negative-set maxSize=5 \
  --out "$TEMP/heron-work/su/su2.json" set-routing-preference < /dev/null

# SU3 - the grooved elbow to 65 - 300; negative: minimum above maximum
eval $V $S --set mode=size --set group=Elbows --set ruleIndex=0 --set minSize=65 --set maxSize=300 \
  --negative-set mode=size --negative-set group=Elbows --negative-set ruleIndex=0 --negative-set minSize=300 --negative-set maxSize=65 \
  --out "$TEMP/heron-work/su/su3.json" set-routing-preference < /dev/null

# SU4 - a position that is not there; negative of the add's own range rule
eval $V $S --set mode=add --set group=Elbows --set "partName=TRG_PFT_Elbow_Threaded: Standard" --set ruleIndex=1 --set minSize=15 --set maxSize=50 --set allowOverlap=true \
  --negative-set mode=add --negative-set group=Elbows --negative-set "partName=TRG_PFT_Elbow_Threaded: Standard" --negative-set ruleIndex=3 --negative-set minSize=15 --negative-set maxSize=50 --negative-set allowOverlap=true \
  --out "$TEMP/heron-work/su/su4.json" set-routing-preference < /dev/null

# SU11 - the swap as version 2 did it, no mode and no sizes; negative: only a part of a name
eval $V $S --set group=Elbows --set ruleIndex=0 --set "partName=TRG_PFT_Elbow_Threaded: Standard" \n  --negative-set group=Elbows --negative-set ruleIndex=0 --negative-set partName=TRG_PFT_Elbow \n  --out "$TEMP/heron-work/su/su11.json" set-routing-preference < /dev/null

# SU12 - remove; negative: the only Segments rule
eval $V $S --set mode=remove --set group=Elbows --set ruleIndex=0 \
  --negative-set mode=remove --negative-set group=Segments --negative-set ruleIndex=0 \
  --out "$TEMP/heron-work/su/su12.json" set-routing-preference < /dev/null

# SU13 - move, in a group SU0 shows holding two rules (Junctions here); negative: a position not there
eval $V $S --set mode=move --set group=Junctions --set ruleIndex=1 --set toIndex=0 \
  --negative-set mode=move --negative-set group=Junctions --negative-set ruleIndex=0 --negative-set toIndex=5 \
  --out "$TEMP/heron-work/su/su13.json" set-routing-preference < /dev/null

# SU14 - the preferred junction type; negative: a word that is neither
eval $V $S --set mode=junction --set junctionType=Tap \
  --negative-set mode=junction --negative-set junctionType=Wye \
  --out "$TEMP/heron-work/su/su14.json" set-routing-preference < /dev/null

python mcp/client/heron_bridge_client.py release
```

### Part A - the proof, everything rolled back

| ID | Do this | Pass looks like |
|---|---|---|
| **SU0** | *The reads first - the names the job file assumes.* SU0's lines above | One pipe type found for *Pipe Types / Threaded-Grooved*. The routing preferences read for it: Elbows, Unions and Caps each one rule pointing at a `TRG_PFT_..._Grooved` part, covering every size; Segments one rule, *Steel, Carbon - Schedule 40*, 6 - 200 mm (as row 5b-2228 says). The threaded parts listed as `TRG_PFT_Elbow_Threaded : Standard`, `TRG_PFT_Coupling_Threaded : ...`, `TRG_PFT_Cap_Threaded : ...`. **Any name that differs: type what Revit shows into the job file and Part B before going on** |
| **SU1** | **The proof.** The job file above: add the threaded elbow at position 0 for 15 - 50 mm with `allowOverlap=true`; negative, 15 - 80 without it - it overlaps the grooved rule whether that covers every size or 65 - 300 | Positive: `rulesChanged` 1, *"added 'TRG_PFT_Elbow_Threaded: Standard' at position 0 for 15 - 50 mm; the group now holds 2 rule(s)"*. Negative: `rulesChanged` 0, *"rule 0, 'TRG_PFT_Elbow_Grooved: ...', covers ... and 15 - 80 mm overlaps it. Nothing was changed for this type"*. Both rolled back - the dialog still shows one Elbows rule. Draft written: `python brain/heron_validate.py draft set-routing-preference`. **Ajmal signs it, nobody else** |
| **SU2** | Segments rule 0, maximum 300, minimum left empty; negative maximum 5 | Positive: *"size range 6 - 200 mm -> 6 - 300 mm"* - the minimum kept. Negative: refused, *"with the side kept from its range (6 - 200 mm), its minimum, 6 mm, is larger than its maximum, 5 mm"*, nothing changed |
| **SU3** | Elbows rule 0, 65 - 300; negative 300 - 65 | Positive: *"size range All -> 65 - 300 mm"* - **record how the old range is written**: *All* if Revit's rule was All, else the numbers Revit holds. Negative: refused before any type is touched, *"its minimum, 300 mm, is larger than its maximum, 65 mm"* |
| **SU11** | **The swap, as version 2 did it** - no `mode`, no sizes: Elbows rule 0 to `TRG_PFT_Elbow_Threaded: Standard`; negative, `partName` *TRG_PFT_Elbow* (only a part of a name) | Positive: `rulesChanged` 1, the rule pointing at the threaded elbow with the range it had **carried, not changed** - the finding says the old part and the new, and no size. Negative: refused, *"No Elbows part is called 'TRG_PFT_Elbow' in this project. N name(s) came close"*, the close names listed, nothing changed. **This is the proof that version 3 did not break version 2's job** |
| **SU12** | **remove** Elbows rule 0; negative, the only Segments rule | Positive: *"removed rule 0, '...'; the group now holds 0 rule(s)"* and the warning that the type places no Elbows - rolled back. Negative: *"a type with none cannot be drawn. Nothing was removed"* |
| **SU13** | **move** Junctions rule 1 to 0 (two Junctions rules needed - SU0 says; if it holds one, any group SU0 shows with two); negative, `toIndex` 5 | Positive: *"moved '...' from position 1 to 0"*, its range carried. Negative: refused, naming the positions there are |
| **SU14** | **junction** Tap; negative, *Wye* | Positive: *"preferred junction type Tee -> Tap"* (alreadyCorrect if it already prefers Tap - then ask Tee). Negative: refused, Tee or Tap only |
| **SU15** | **REPORT_ROUTING_PREFERENCES version 2** on the type, read only | Every rule numbered from 0, as `ruleIndex` counts; *Preferred junction type:* read; Flange where version 1 wrote MechanicalJoints; the dialog agrees row for row. A READ, so it runs as a DRAFT |
| **SU4** | An add at position 1 (below the last, the two-argument `AddRule`), then position 3 | Positive: *"added ... at position 1 ... the group now holds 2 rule(s)"*, the threaded rule BELOW the grooved one. Negative: *"a new rule can go at position 0 (the top) to 1 (below the last), and 3 is not one of them"* |

### The run - 2026-12-11, Revit 2024 session 30004, add-in 0.5.0.0, on `SU Routing Scratch`

Part A was run on the scratch copy, opened by ACTIVATE_DOCUMENT while the owner's test project stayed open
behind it with unsaved changes. Its file time, 10:30:06, was read before, after the switch and after the
switch back: **unchanged** (row 5b-1851 not seen). Every leg was rolled back, and a REPORT afterwards read the
copy exactly as SU0 did. Run records under `%TEMP%\heron-work\su\` (`su2.json` ... `su16.json`).

**SU0 found the saved copy not as assumed above:** Segments one rule, 15 - 200 mm (not 6 - 200); Elbows
**two** rules - grooved 65 - 600 at 0, threaded 15 - 65 at 1, set by hand already; Junctions, Crosses,
Transitions, Unions and Caps one rule each at All; no Flange rule; preferred junction type Tee.

| ID | What ran | Came back |
|---|---|---|
| SU1 | job file; add threaded elbow at 0, 15 - 50, allowOverlap. Negative first run: 15 - 80, no allowOverlap | added at 0, group holds 3 rules; negative refused for the overlap with grooved 65 - 600 - but typesTouched 1, so batch-prove said NEG NOT EMPTY |
| SU1 again | the same positive; negative 80 to 15 (the job file now) | **PASS**: negative refused before any type, typesTouched 0 - the draft's only gap is "no second route", as version 2's signed proof |
| SU2 | Segments max 300; neg. max 5 | 15 - 200 -> 15 - 300; neg. refused, min 15 > max 5 |
| SU3 | Elbows rule 0 to 65 - 300; neg. 300 - 65 | **refused** for the overlap: threaded rule 1 ends at 65, the grooved would start at 65 - one size covered by both. Run again with allowOverlap: 65 - 600 -> 65 - 300; neg. refused |
| SU4 | add at 1; neg. at 3 | added at 1, 3 rules; neg. refused, "position 0 (the top) to 2 (below the last)" |
| SU11 | v2 swap rule 0 to threaded; neg. `TRG_PFT_Elbow` | swapped, 1 window carried; neg. "3 name(s) came close" |
| SU12 | remove Elbows rule 0; neg. the only Segments rule | removed, 1 rule left; neg. refused |
| SU13 | **move Elbows 1 -> 0** (Junctions holds one rule here); neg. toIndex 5 | moved, range carried; neg. "position 0 (the top) to 1 (the bottom)" |
| SU14 | junction Tap; neg. Wye | Tee -> Tap; neg. "Tee or Tap" |
| SU15 | REPORT version 2 | numbering, Flange, junction type right - but **an All rule printed as -3048...e29 to 3048...e29 mm** with a false "OUTSIDE this range" warning. Fixed in the pull request after #1998 (still version 2); SU15 is read again on it |
| SU16 | *added*: Unions rule 0, All -> 65 - 300 (what Part B keeps); neg. rule 1 | All -> 65 - 300; neg. "1 Unions rule(s)" |

### Part B - the owner's changes, kept - only after the card is PROVEN

**Read REPORT_ROUTING_PREFERENCES on the open test project first** - it holds changes the saved copy does
not, so its rules may differ from SU0's. On the saved copy, Elbows already has threaded 15 - 65 at rule 1, so
SU6 there is three steps and adds nothing: *size* rule 1 to max 50 (15 - 50), *size* rule 0 to 65 - 300, then
*move* rule 1 to 0. Unions and Caps are All: narrow the grooved rule first, or the add is refused for the overlap.

**Promotion waits on SU1 to SU4 and SU11 to SU15 all holding** - SU1 alone proves only the add; the size, swap, remove, move and junction jobs would be made usable in a chat on it. Once they hold and SU1's draft is signed, a session promotes the card in a small pull request, the owner merges it and the
Heron folder is brought up to date ([D-213](../decisions/D-213.md)'s checks first). Revit can stay open. Then,
in a chat, one sentence at a time, **in this order** - the grooved rule is narrowed BEFORE the threaded rule is
added above it, so no step overlaps another and none needs `allowOverlap`:

| ID | Say in the chat (pipe type *FF - Steel Sch40 Threaded-Grooved*) | Pass looks like |
|---|---|---|
| **SU5** | *"Set the Segments rule's maximum size to 300 mm"* - `mode` size, `group` Segments, `ruleIndex` 0, `maxSize` 300 | 6 - 300 mm; DN250 and DN300 pipes of that type get a segment |
| **SU6** | *"Set the grooved elbow rule to 65 - 300 mm"*, then *"Add TRG_PFT_Elbow_Threaded : Standard at the top of Elbows for 15 - 50 mm"* | Elbows: threaded 15 - 50 above grooved 65 - 300 |
| **SU7** | The same two for Unions: `TRG_PFT_Coupling_Grooved` to 65 - 300, then `TRG_PFT_Coupling_Threaded` added at the top for 15 - 50 | Unions: threaded above grooved, no overlap |
| **SU8** | The same two for Caps: `TRG_PFT_Cap_Grooved` to 65 - 300, then `TRG_PFT_Cap_Threaded` added at the top for 15 - 50 | Caps: threaded above grooved, no overlap |
| **SU9** | **The check.** REPORT_ROUTING_PREFERENCES on the type, the Routing Preferences dialog, then a DN25 run and a DN100 run of that type, each with an elbow and an open end capped | The report and the dialog agree with SU5 - SU8. The DN25 run gets threaded elbows and caps, the DN100 run grooved ones. Nothing between 50 and 65 mm needs a part - steel Schedule 40 has no size there; say so if this model's segment does |
| **SU10** | **Negative, kept path.** *"Add TRG_PFT_Elbow_Threaded : Standard at the top of Elbows for 15 - 80 mm"* | Refused: rule 1, the grooved elbow, covers 65 - 300 mm and 15 - 80 mm overlaps it. Nothing changed, nothing to keep |
