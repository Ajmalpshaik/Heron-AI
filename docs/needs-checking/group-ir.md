# Needs checking — Group IR

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group IR - a connector's tick boxes, above all Allow Slope Adjustments: `SET_FAMILY_CONNECTOR_ROLES` version 4 and `REPORT_FAMILY_CONNECTORS` version 2 (2026-10-22)

**Tracked as GitHub issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`set-family-connector-roles` PROVEN, version 11; `report-family-connectors` PROVEN, version 3. Where this
page gives a card named here another status or version, that was true when it was written. No check is
struck by this: a card's proof is one recorded run, and each row asks its own.

Tracked as GitHub issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) since 2026-12-04: check IR20 - tick it there.

Tracked as GitHub issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) since 2026-12-04: check IR19 - tick it there.

Tracked as GitHub issue [#1640](https://github.com/Ajmalpshaik/Heron-AI/issues/1640) since 2026-12-03: check IR18 - tick it there.

Tracked as GitHub issue [#1575](https://github.com/Ajmalpshaik/Heron-AI/issues/1575) since 2026-12-01: check IR17 - tick it there.

Tracked as GitHub issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) since 2026-12-01: check IR16 - tick it there.

Tracked as GitHub issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) since 2026-11-30: check IR15 - tick it there.

From [row 5b-1317](../fragment-issues/section-5b-rows-1301-1325.md). On 2026-10-22 the owner built a nested
floor-drain family through Heron on Revit 2020 - four Sanitary pipe connectors, one DN82 outlet and three
DN50 inlets - and asked whether to tick *Allow Slope Adjustments* on them. Yes: drain pipes are laid to a
fall. Nothing in Heron could tick it, so he ticked the four by hand. His instruction: the existing tool,
widened, never a second one.

**What was built, by widening - no new capability.** `SET_FAMILY_CONNECTOR_ROLES` version 4 (FRG-MEP-055)
takes in `settings`: `allowSlopeAdjustments=yes|no` on a PIPE connector; `utility=yes|no`; `angle=90` on a
fitting's connector (duct, pipe, cable tray, conduit); `flowFactor=0.5` and a preset `presetFlow=12 L/s` (m3/h
and cfm too) on a duct or pipe connector - angle, flow factor and flow each a value, a `[family parameter]`
or both, as the electrical values are; and `powerFactorState=Lagging|Leading` on an electrical connector.
A key another domain's connector has not got is refused in one sentence naming the connector and its
domain. `REPORT_FAMILY_CONNECTORS` version 2 (FRG-MEP-057) prints them in the same row, and the electrical
values with them. Version 3's proof (Revit 2020, 2026-10-18, Group DD) and version 1's (2026-10-21) are
kept as records; both cards read DRAFT until signed here.

**Measured without Revit, 2026-10-22.** The seven built-in parameters and `PowerFactorStateType` are on
every release 2020 to 2027 with one value each (`tools/api-surface --members BuiltInParameter`); their
labels are the Revit 2020 API reference's. The angle and flow factors - radians, cubic feet per second -
are checked against the running Revit's own `UnitUtils` before anything is written, as the voltage's is.
Routing was measured on four backends, main against the branch, on a frozen sentence set.
**Nothing below has run in Revit.** The arrangement is in
[`set-family-connector-ticks-2026-10-22.yaml`](../../tools/jobs/set-family-connector-ticks-2026-10-22.yaml).

**Two things only Revit can say.** Whether a pipe connector's box is the element's own parameter
(`RBS_ADJUSTABLE_CONNECTOR` on the `ConnectorElement`), which the API reference names and a project reads
back as the placed connector's `AllowsSlopeAdjustments`; and which domains' connectors carry a Utility box
at all - version 4 asks any connector and refuses by name one that has none.

Never on the owner's own families. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two
Revits are connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| ~~**IR1**~~ | Arrange on Revit 2020: File, New, Family, Metric Mechanical Equipment.rft, saved as Heron Connector… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | one box, two Sanitary pipe connectors, one duct connector. |
| ~~**IR2**~~ | `python tools/batch-prove.py tools/jobs/set-family-connector-ticks-2026-10-22.yaml`, FAMILY-TITLE filled | positive: `changed` two entries *"Allow Slope Adjustments no -> yes"*, connectorReport **"slope adjustments allowed"** on both pipe connectors, two findings quoting what Revit shows - record them whole. negative (the duct connector): refused *'duct connector NNNN on "Duct Face" is a duct connector - Allow Slope Adjustments is a pipe connector's'*, `changed` empty, the box as it was. A positive refused *"has no Allow Slope Adjustments in this Revit"* means the box is NOT the element's own parameter - stop, record it as a new row, nothing else here can pass **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - PASS recorded in this group (batch-prove, 2026-10-24, Revit 2020): positive changed 2, negative refused for a duct connector; the card has since moved to version 7 (PROVEN 2026-12-02) - this check held on the version it asked for; nothing was run again** |
| **IR3** | By hand through `revit_change`, IR2's positive kept; select the outlet connector in the Family Editor | Properties: **Allow Slope Adjustments ticked** - the second route. Then `"allowSlopeAdjustments=no"` on "Outlet Face": `changed` *"yes -> no"*, Properties unticked, the report reading "no slope adjustments" on it and "slope adjustments allowed" on the inlet |
| **IR4** | `"allowSlopeAdjustments=yes"` again on "Outlet Face" after IR3; then on the electrical connector of DD1's family (Heron Connector Load Test) | the first: *"was already ticked"* when it is, else set; the second refused *'... is an electrical connector - Allow Slope Adjustments is a pipe connector's'*, nothing changed |
| **IR5** | `"utility=yes"` with connectors "all" on IR1's family, then on DD1's electrical connector | each connector that carries the box reads **"utility"** in its row and Properties show Utility ticked; one that has none is refused *"has no Utility in this Revit"* and the whole call changes nothing. **Record which domains carry it** - the card says "any connector" until this says otherwise. Then `"utility=no"` puts them back |
| ~~**IR6**~~ | `"flowConfiguration=Preset; presetFlow=12 L/s"` on "Outlet Face"; then `"flowConfiguration=System; flowFactor=50%"` on "Duct Face" | the pipe row reads *"flow configuration Preset, preset flow 12 L/s"* and the finding quotes Revit's Flow in the family's units; the duct row *"flow configuration System, flow factor 0.5"*. **A flow shown as 0.34 L/s or 423.8 L/s is the factor wrong**; the UnitUtils check should have refused it first. Then `"presetFlow=100 m3/h"` reads 27.778 L/s and `"presetFlow=250 cfm"` 117.987 L/s **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - PASS recorded in this group (Revit 2020): Preset 12 L/s and the unit readings, the duct flow factor refused cleanly; the card has since moved to version 7 (PROVEN 2026-12-02) - this check held on the version it asked for; nothing was run again** |
| **IR7** | A Metric Pipe Fitting family, Part Type Elbow, two Fitting pipe connectors on "Inlet" and "Outlet" (the mep-fitting method's steps 1 to 6) and a type Angle parameter; `"angle=90 [Angle]"` with connectors "all" | both rows read *"angle 90 degrees (<- Angle)"*, Angle holds 90 in the current type, the connector's associate button shows Angle; `FLEX_FAMILY` at Angle 45 moves the outlet. Then `"angle=45"` alone on a connector already driven: refused naming the family parameter and LINK_FAMILY_PARAMETER - the rule the electrical values follow |
| **IR8** | `"angle=90"` on IR1's Sanitary outlet connector - not a fitting's | set and read back, **or** refused *"has no Angle in this Revit"*: record which. The card prints an angle only on a Fitting connector; if Revit carries one on every pipe connector, the read's rule stands and only this row's answer is recorded |
| **IR9** | The refusals: `"powerFactorState=Lagging"` on "Outlet Face" (a pipe connector); `"angle=90"` on DD1's electrical connector; `"allowSlopeAdjustments=maybe"`; `"presetFlow=12 L/s; presetFlow=13 L/s"`; `"presetFlow=-5 L/s"`; a project in front | each refused with its sentence - the first two naming the connector and its domain - `changed` empty, nothing written; the project `notAFamily` true |
| **IR10** | `"powerFactorState=Leading"` on DD1's electrical connector, then `"powerFactorState=Lagging"` | the row reads *"power factor state Leading"*, then *"Lagging"*; Properties agree each time |
| ~~**IR11**~~ | `"lossCoefficient=0.5"` on "Outlet Face" - a PIPE connector, which version 3 never tried (its proof was a duct) | set and read back, **or** refused *"has no Loss Coefficient in this Revit"* - then a pipe connector's field is `RBS_PIPE_FITTING_LOSS_KFACTOR_PARAM` ("K Coefficient"), a new row, and the card's `lossCoefficient` owes a pipe route **STRUCK 2026-12-09 - RUN, nothing left to run: the pipe route it found missing is owed in row 5b-2157 ([#1743](https://github.com/Ajmalpshaik/Heron-AI/issues/1743)), not here. RUN 2026-12-03 - REFUSED, so the second answer: a pipe route is owed.** Owner's laptop, Revit 2020 (Heron session 17256, add-in 0.4.0.0, main 0e055742), scratch family *Heron Prove Unit*, CLI `fragment ... --write`, rolled back; card version 8. The family has no "Outlet Face", so the Domestic Cold Water pipe connector 2582 (Loss Method Not Defined). `settings=lossCoefficient=0.5`: refused *"Nothing was changed. pipe connector 2582 has no Loss Coefficient in this Revit."* Then `settings=lossMethod=Coefficient; lossCoefficient=0.5` in ONE call - the way `pressureDrop` needs its loss method - refused the same, before anything was written (`wantLossMethod Coefficient`, `changed` 0). So the card looks for the duct connector's coefficient on a pipe connector; the pipe connector's field (most likely `RBS_PIPE_FITTING_LOSS_KFACTOR_PARAM`, "K Coefficient" - not looked up in RevitLookup) has no route. Output `%TEMP%\heron-work\session-1203\out\ir11.txt`, `ir11b.txt`. Recorded as a new row, [5b-2157](../fragment-issues/row-5b-2157.md) - issue [#1743](https://github.com/Ajmalpshaik/Heron-AI/issues/1743). |
| **IR12** | `REPORT_FAMILY_CONNECTORS` on IR1's family after IR2 kept, and on DD1's family | every pipe row carries its slope box either way, the duct row nothing of it; DD1's electrical row reads its voltage, poles, load, power factor, power factor state and load classification - the values version 1 never printed |
| **IR13** | IR2, IR6 and IR12 on **Revit 2024** and **2027** - the ForgeTypeId side of every reflected unit and group | the same answers. Compiled on all eight releases; what Revit does was measured on none |
| ~~**IR14**~~ | The signatures, on the owner's word only, after IR2, IR3, IR6 and IR12 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept set-family-connector-roles --by "Ajmal PS"` and… |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run. Revit 2020 unless a row says otherwise; IR1's family *Heron Connector Ticks Test* (and DD1's *Heron Connector Load Test*). Press **Discard** unless a row says Keep. IR11 already has a result written in its row (2026-12-03) - nothing to run for it.

| # | Type in the chat, or run | Look at - pass | Fail |
|---|---|---|---|
| IR3 | The untick half: *"Untick Allow Slope Adjustments on the Outlet Face connector."* Press **Keep** | `changed` "yes -> no"; Properties unticked; report "no slope adjustments" on it, "slope adjustments allowed" on the inlet | box still ticked |
| IR4 | *"Tick Allow Slope Adjustments on Outlet Face."* Then the same on Box Top in Heron Connector Load Test | first "was already ticked" or set; second refused "is an electrical connector" | the electrical one changed |
| IR5 | *"Tick Utility on all connectors."* Then on Box Top. Then *"untick Utility on all connectors"* | each that carries it reads "utility", Properties ticked; one with none refused, whole call changes nothing. Write which domains carry it | a part-done call |
| IR7 | Build a Metric Pipe Fitting elbow (Part Type Elbow, two Fitting connectors on Inlet and Outlet, a type Angle). *"Set angle 90 driven by Angle on all connectors."* then *"Flex Angle to 45."* then *"set angle 45 on Inlet"* | both rows "angle 90 degrees (<- Angle)"; flex moves the outlet; the last refused naming Angle and LINK_FAMILY_PARAMETER | angle not driven |
| IR8 | *"Set angle 90 on the Outlet Face connector."* | set, or refused "has no Angle in this Revit" - write which | - |
| IR9 | The three not run on 2026-10-24: *"set two preset flows 12 L/s and 13 L/s on Outlet Face"*, *"set angle 90 on Box Top"* (DD1's family), and any setting with a project in front | each refused with its sentence, `changed` empty; project `notAFamily` true | anything written |
| IR10 | On Box Top: *"Set power factor state Leading."* then *"Lagging."* | row reads Leading, then Lagging; Properties agree | - |
| IR12 | *"Report the connectors"* on Heron Connector Load Test | the electrical row reads voltage, poles, load, power factor, its state and load classification | a value missing |
| IR13 | Revit 2027: `python tools/batch-prove.py tools/jobs/j7-ir-revit2027-2026-12-09.yaml --release 2027 --session <pid> < /dev/null` (fill `# OWNER:`), then IR6 in the chat: *"On Outlet Face set flow configuration Preset, preset flow 12 L/s"*, then 100 m3/h and 250 cfm. Revit 2024: both cards were proved there, so batch-prove says ALREADY - run IR2, IR6 and IR12 in the chat | 12 L/s, 27.778 L/s, 117.987 L/s; IR2 and IR12 as on 2020 | any difference |

**Then** row 5b-1317 can close, and the family method's step 11 line about a drain's connectors loses
its "DRAFT until Group IR passes".

### Results - 2026-10-24, the owner's laptop: Revit 2020, session 94928

The scratch family *Heron Connector Ticks Test* (`%TEMP%\heron-work\group-ir`, Metric Mechanical Equipment.rft):
the IR1 box, two Sanitary pipe connectors (round 50, *Pipe Size*) on *Outlet Face* and *Inlet Face*, a Supply Air
duct connector (600 x 300, *Box Length* x *Box Depth*) on *Duct Face*, all through PROVEN tools. Every row rolled
back unless it says kept. Asked for by the owner to set his volume control damper's two duct connectors to Fitting.

| # | What came back | State |
|---|---|---|
| IR1 | `REPORT_FAMILY_CONNECTORS`: both pipe rows *"... flow Bidirectional, flow configuration Calculated, no slope adjustments ..."*, the duct row nothing of slope | **PASS** |
| IR2 | `batch-prove`: PASS. Positive `changed` 2, connectorReport *"... slope adjustments allowed ..."* on both pipe connectors; negative refused *"Nothing was changed. duct connector 2566 on "Duct Face" is a duct connector - Allow Slope Adjustments is a pipe connector's."*, `changed` empty | **PASS** |
| IR3 | The second route. IR2's positive run once for real by `try-once` on the saved scratch family; the owner pressed **Keep**, selected the *Outlet Face* connector and read in Properties: **Allow Slope Adjustments ticked** (his words, 2026-10-24). The untick half was not run | **PASS** (tick) |
| IR6 | *"flowConfiguration=Preset; presetFlow=12 L/s"* on *Outlet Face*: *"preset flow 12 L/s"* (and flow direction read *In* after it); *"100 m3/h"* read **27.778 L/s**; *"250 cfm"* read **117.987 L/s**. *"flowConfiguration=System; flowFactor=50%"* on the DUCT connector refused: *"duct connector 2566 on "Duct Face"'s Flow Factor is read-only on a Supply Air connector - Revit works it out from the connector's other values."* - a duct's flow factor is not settable on a Supply Air connector in Revit 2020; the card's flowFactor holds for a pipe connector only until a duct case is found that takes it | **PASS** (flow factor on a duct: recorded, refused cleanly) |
| IR9 | *"powerFactorState=Lagging"* on a pipe connector: *"... is a pipe connector - Power Factor State is an electrical connector's."*; *"allowSlopeAdjustments=maybe"*: *"Allow Slope Adjustments takes yes or no, not "maybe"."*; *"presetFlow=-5 L/s"*: *"Flow "-5 L/s" is not a flow, 0 or more ..."* - each `changed` empty. Not run: the two-flows row, a project in front, DD1's electrical connector | **PASS** (part) |
| IR12 | IR1's read and every row above: pipe rows carry the slope box either way, the duct row nothing of it | **PASS** on IR1's family; DD1's family not run |
| - | *"system=Fitting; flowDirection=Bidirectional"* on the duct connector, the owner's case: `changed` *"system Supply Air -> Fitting"*, report *"duct connector 2566 ... Fitting ... flow Bidirectional ... angle 0 degrees"* | **PASS** |

The proof draft is batch-prove's IR2, fingerprint `ef654c3c5f1453e8`. Not run: IR4, IR5, IR7, IR8, IR10, IR11, IR13
(Revit 2024 and 2027), and `REPORT_FAMILY_CONNECTORS`' own signature.

### Added 2026-11-30 - IR15: version 5's four values left out ([row 5b-2109](../fragment-issues/row-5b-2109.md))

One thing this group's runs never asked. On 2026-11-30, on the owner's PC (Revit 2020, through the chat),
three `SET_FAMILY_CONNECTOR_ROLES` calls that gave only `connectors` and `settings` were refused before
anything ran - `primary` and `links` named as values *"the CALLER supplies"*. Typed empty, the same three
calls ran and were kept: runs `wf-20261130-165318-0042-d923`, `wf-20261130-165319-0043-98bb` and
`wf-20261130-165320-0044-b34d`. The fix is in the card only, by pull request
[#1569](https://github.com/Ajmalpshaik/Heron-AI/pull/1569), which closes issue [#1566](https://github.com/Ajmalpshaik/Heron-AI/issues/1566):
[`fragment.yaml`](../../brain/fragments/set-family-connector-roles/fragment.yaml) - still version 5 and
PROVEN, `impl/` unchanged, its proof standing - marks `connectors`, `settings`, `primary` and `links`
`optional: true` with `absent: ""`, so a value left out binds empty text, which the run already reads as
not asked. **None of it has run in Revit.**

**Where:** Revit 2020 only - the owner's Windows PC; nothing in the cloud can run it. Heron from the branch
of pull request #1569, or `main` once it merges, its add-in built from it. IR1's scratch family *Heron Connector
Ticks Test* (or a fresh one arranged as IR1: two pipe connectors on "Outlet Face" and "Inlet Face") for (a),
(c) and (d); for (b), DD1's *Heron Connector Load Test* and its electrical connector on "Box Top" (or an
electrical connector added to IR1's family with `ADD_FAMILY_CONNECTOR`). Every run rolled back - Discard in
Revit's Keep or Discard box, or the command line without `--apply`. **Left out means not typed at all** - not
`primary=` and not `primary=""`, which is what already ran. Through the chat (`revit_change`), the route the
three refused calls took, or the command line with the group's settings above; write down which route:

```bash
C="python mcp/client/heron_bridge_client.py fragment --in"
$C "Heron Connector Ticks Test" set-family-connector-roles --write --set "connectors=Outlet Face, Inlet Face" --set "settings=flowDirection=In" < /dev/null
```

| # | Run | Look for |
|---|---|---|
| **IR15** | Revit 2020: `SET_FAMILY_CONNECTOR_ROLES` version 5 with the values a call does not ask for LEFT OUT (row 5b-2109), each part rolled back. **(a)** connectors "Outlet Face, Inlet Face", settings "flowDirection=In", `primary` and `links` left out. **(b)** connectors "Box Top" (DD1's electrical connector), settings "voltage=400 V; poles=3; apparentLoad=230 kVA; powerFactor=0.85", `primary` and `links` left out. **(c)** primary alone - the pipe connector plane that is NOT primary now (`REPORT_FAMILY_CONNECTORS` says which) - with `connectors`, `settings` and `links` left out. **(d)** the negative: connectors "Port Middle", where no connector lies on such a plane, settings "flowDirection=In", `primary` and `links` left out | **(a)** runs, never refused as values *"the CALLER supplies"*; the binding note says `primary` and `links` were not given (the card's own default); both connectors read flow **In**; the primary and the links as they were. **(b)** runs; connectorReport reads 400 V, 3 poles, 230 kVA, power factor 0.85; the primary and the links unchanged. **(c)** `changed` says that connector was *"made primary"* and it reads **PRIMARY**; no connector's settings and no link changed - write down what the other pipe connector reads after. **(d)** refused **by the card**, naming the family's connectors, nothing changed - not by the binder in the *"CALLER supplies"* words. **A FAIL proves something:** (a), (b) or (c) refused in the *"CALLER supplies"* words means the add-in did not take the card's `absent: ""` - first check the Heron folder holds the fix (the card's purpose says *"ANY OF `connectors`, `settings`, `primary` AND `links` MAY BE LEFT OUT"*); if it does, the binder does not honour `absent: ""` on a text value, rows 5b-2065 and 5b-2079 (the same form) are in doubt too, and it is a new 5b row. (d) refused in the binder's words means the negative never reached the card - not a pass **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #901) - STILL OWED, one question already answered.** The card is PROVEN at version 7 (Ajmal PS, 2026-12-02, Revit 2020, *Heron Prove Unit*, session 31660; the proof's fingerprint equals today's code). Both of its proof runs left `primary` and `links` out - the record reads *primary not given - "", the card's own default (optional)* and the same for `links` - and neither was refused as values *the CALLER supplies*: the positive (the Hydronic Supply pipe connector, loss method and pressure) ran and was kept once, and the negative (the electrical connector 2583) was refused by the card in its own words. So this item's FAIL clause - does the add-in take the card's `absent: ""` - is answered yes for a call that gives `connectors` and `settings`. Not covered: (a)'s `flowDirection=In` on two pipe connectors, (b)'s electrical values, (c) `primary` alone with `connectors`, `settings` and `links` all left out, and (d)'s *Port Middle*. |

**Not run either, and not made a check of its own:** the same sweep gave `optional: true` with `absent:` to
needs on other cards whose C# already read empty as not asked - each named FIXED in
[`tests/test_left_out_values.py`](../../tests/test_left_out_values.py) - and none of those left-out calls has
been run in Revit. **Not asked here:** Revit 2021 to 2027; a call leaving out all four (the card's read mode,
a case in its `tests/cases.yaml`).

### Added 2026-12-01 - IR16: version 6's Pressure Drop on a pipe connector ([row 5b-2111](../fragment-issues/row-5b-2111.md))

Another thing this group's runs never asked: `pressureDrop`. On 2026-12-01, on the owner's PC (Revit 2020,
through the chat, a fan coil unit family), `SET_FAMILY_CONNECTOR_ROLES` version 5 refused `pressureDrop=25000`
on a Hydronic Supply pipe connector - *"has no Pressure Drop in this Revit"* - with `lossMethod=Specific Loss` in
the same call and again after Specific Loss was kept; `LINK_FAMILY_PARAMETER` found the connector's Pressure Drop
by its name and linked it. Version 5 asked every connector for `RBS_PRESSURE_DROP`, and checked the pressure
before the call's own loss method was written. Version 6 (FRG-MEP-055, DRAFT; version 5's proof kept as a
record) looks a connector's Pressure Drop up by its domain - a pipe connector's `RBS_PIPE_PRESSUREDROP_PARAM`
first, a duct connector's `RBS_PRESSURE_DROP` first, then the other "Pressure Drop" parameters of the Revit 2020
API reference, the first the connector has as a number - with one lookup for the check, the write and the
read-back; it looks the pressure up again after a `lossMethod` in the same call is written, and rolls the whole
call back if the connector still has none. An electrical connector stays refused. **None of it has run in Revit.**

**Where:** Revit 2020 only - the owner's Windows PC; nothing in the cloud can run it. Heron from the branch of
pull request [#1573](https://github.com/Ajmalpshaik/Heron-AI/pull/1573), which carries row 5b-2111's fix, or `main` once it merges, its add-in built from it. A scratch
Mechanical Equipment family from `Metric Mechanical Equipment.rft`, in `%TEMP%\heron-work\group-ir` - never a
job model and never the owner's own family - with a Hydronic Supply pipe connector (round, Flow Configuration
Preset), a duct connector and an electrical connector; IR1's *Heron Connector Ticks Test* with those added by
`ADD_FAMILY_CONNECTOR` will do. Every part rolled back unless the owner chooses Keep. Through the chat
(`revit_change`), the route the refused calls took, or the command line in IR15's form; write down which route.
IR15 (issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901)) asks for the same kind of family and
can be run in the same sitting.

| # | Run | Look for |
|---|---|---|
| **IR16** | Revit 2020: `SET_FAMILY_CONNECTOR_ROLES` version 6's `pressureDrop` (row 5b-2111), each part rolled back unless the owner chooses Keep. **(a)** the Hydronic Supply pipe connector, settings "lossMethod=Specific Loss; pressureDrop=25000", in ONE call. **(b)** after (a) kept, or on a pipe connector already at Specific Loss: "pressureDrop=12000" alone. **(c)** "pressureDrop=25000" alone on a pipe connector whose Loss Method is Not Defined. **(d)** the negative: "pressureDrop=25000" on the ELECTRICAL connector. **(e)** the duct connector: "lossMethod=Specific Loss; pressureDrop=50". **(f)** the rollback: a pipe connector at Not Defined, "lossMethod=Coefficient; pressureDrop=25000" in ONE call | **(a)** runs; `changed` says Loss Method **Specific Loss** and Pressure Drop **25000 Pa**; the connector's Properties show Loss Method Specific Loss and Pressure Drop 25000 Pa (25 kPa). A finding names the Revit parameter written (*"Pressure Drop is Revit's ..."*) - write it down: it settles which of the three a pipe connector carries. **(b)** runs; the read-back and the connector's Properties both read **12000 Pa**. **(c)** either refused before anything changes - *"has no Pressure Drop in this Revit while its Loss Method reads Not Defined - give lossMethod=Specific Loss in the same call"*, with the connector's number values - or failed and rolled back, its Pressure Drop *"read-only while its Loss Method reads Not Defined"*; nothing changed either way - write down which. **(d)** refused before anything changes - *"is an electrical connector - Pressure Drop is a duct or pipe connector's"* - nothing changed (version 5 said *"has no Pressure Drop"*: that wording means the add-in is not version 6). **(e)** record what it does - set and read back, or refused, in its words: Group BZ's BZ6 asks this of a duct connector and is NOT RUN, so this is its first measurement. **(f)** fails, and the WHOLE call rolls back: afterwards the Loss Method still reads **Not Defined** in Properties and in `REPORT_FAMILY_CONNECTORS` - the one path where the loss method is written before the pressure fails. A Loss Method left at Coefficient is a FAIL. **A FAIL proves something:** (a) or (b) refused *"has no Pressure Drop"* means neither the pipe connector's two built-in "Pressure Drop" parameters nor one by that name is the one - the refusal lists the connector's number values; RevitLookup the connector, write down which parameter its Properties "Pressure Drop" is, and that is a new 5b row. (a) refused as read-only after the loss method was written means Revit 2020 does not make the Pressure Drop writable in the call that sets Specific Loss - record it in Revit's words. **Then**, and only on the owner's word, after the proof draft: `python brain/heron_validate.py accept set-family-connector-roles --by "Ajmal PS"` **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #901) - (a) to (e) SETTLED, (f) STILL OWED.** The results are already in this file (the section *Results - 2026-12-02, IR16 and IR17*; the owner's PC, Revit 2020, *Heron Prove Unit*): (a), (b), (c) and (d) PASS, (e) RECORDED - a duct connector takes it. The card is PROVEN at version 7 (signed 2026-12-02 on IR16(a) kept and IR16(d); fingerprint equals today's code); this item asked version 6, and version 7 changed only Flow Configuration. **The row is not struck, for (f) alone:** the failure and the words came back and Loss Method read Not Defined afterwards, but that run was itself a rolled-back `--write`, so it cannot show that the card's own rollback held - the results table says so. To close it: run (f) once as a kept run on the saved scratch copy (`try-once`), then read connector 2582's Loss Method in Properties and in `REPORT_FAMILY_CONNECTORS`. Not Defined passes; Coefficient is a FAIL. **(f) RUN 2026-12-03 - held on Heron's read; the Properties look is the owner's, so not struck.** Owner's laptop, Revit 2020 (session 17256, add-in 0.4.0.0, main 0e055742), *Heron Prove Unit*, card version 8, CLI, rolled back. Pipe connector 2582 (Domestic Cold Water, Loss Method Not Defined), `settings=lossMethod=Coefficient; pressureDrop=25000`: the call threw *"pipe connector 2582's Pressure Drop is read-only while its Loss Method reads Coefficient - set lossMethod in the same call to the one that uses it. The call failed, and Heron rolls the whole call back."*; `report-family-connectors` straight after reads 2582 with no loss method named - the card names one only when it is not Not Defined (2580 reads *"loss method Specific Loss"*) - so the Loss Method was NOT left at Coefficient. Also re-run on version 8 the same night, all as 2026-12-02: (a) on 2580, already at Specific Loss in the saved family, `changed` *"Pressure Drop 25000 Pa"*, finding *"Pressure Drop is Revit's RBS_PIPE_PRESSUREDROP_PARAM"*; (b) 12000 on 2580 alone - set; (c) 25000 alone on 2582 at Not Defined - threw *"read-only while its Loss Method reads Not Defined"*, rolled back; (d) on electrical 2583 - refused *"is an electrical connector - Pressure Drop is a duct or pipe connector's"*; (e) duct 2579 - Loss Method Not Defined -> Specific Loss and Pressure Drop 50 Pa, *"Revit's RBS_PRESSURE_DROP"*. Output `%TEMP%\heron-work\session-1203\out\ir16*.txt`. Strike IR16 once the owner sees 2582's Loss Method read Not Defined in Properties. |

**Not asked here:** Revit 2021 to 2027; `lossCoefficient` on a pipe connector, which may have the same shape
and is IR11's question. Version 6 changed only its order - with `lossMethod` in the same call it is now
written after Revit regenerates, and a coefficient missing then fails in Heron's words - and that order is
untested (a RECORD case in the card's `tests/cases.yaml`).

### Added 2026-12-01 - IR17: version 7's Flow Configuration "Fixture Units" on a pipe connector ([row 5b-2112](../fragment-issues/row-5b-2112.md))

On 2026-12-01, on the owner's PC (Revit 2020, through the chat, a fan coil unit family), `SET_FAMILY_CONNECTOR_ROLES`
refused `flowConfiguration=Fixture Units` on a Sanitary pipe connector - *"not one of Calculated, Preset, System,
Demand on a pipe connector"* (run `wf-20261201-082943-0152-e297`) - and kept `flowConfiguration=Demand` (run
`wf-20261201-082946-0153-c989`). Fixture Units is what Revit's Properties show; Demand is only the API's name.
Version 7 (FRG-MEP-055, DRAFT) takes Fixture Units, still takes Demand, and names it Fixture Units in every reply.
**None of it has run in Revit.**

**Where:** Revit 2020 only - the owner's Windows PC; nothing in the cloud can run it. Heron from the branch of the
pull request [#1601](https://github.com/Ajmalpshaik/Heron-AI/pull/1601), which carries row 5b-2112's fix (stacked on [#1573](https://github.com/Ajmalpshaik/Heron-AI/pull/1573)),
or `main` once both merge, its add-in built from it. A scratch Mechanical Equipment family from
`Metric Mechanical Equipment.rft`, in `%TEMP%\heron-work\group-ir` - never a job model and never the owner's own
family - with a Sanitary pipe connector (round, Flow Configuration Calculated) and a duct connector; IR16's family
will do, and IR16 and IR17 can be run in the same sitting. Every part rolled back unless the owner chooses Keep.
Through the chat (`revit_change`), the route the refused call took; write down which route.

| # | Run | Look for |
|---|---|---|
| ~~**IR17**~~ | Revit 2020: `SET_FAMILY_CONNECTOR_ROLES` version 7's Flow Configuration (row 5b-2112), each part rolled back unless the owner chooses Keep. **(a)** the Sanitary pipe connector, settings "flowConfiguration=Fixture Units". **(b)** the same connector back at Calculated, settings "flowConfiguration=Demand". **(c)** the negative: the DUCT connector, settings "flowConfiguration=Fixture Units". **(d)** the negative: the Sanitary connector, settings "flowConfiguration=Fixture Unit Count" | **(a)** runs; `changed` says Flow Configuration Calculated -> **Fixture Units**; the connector's row and its Properties read Flow Configuration Fixture Units. **(b)** runs; `changed` and the row say **Fixture Units**, not Demand. **(c)** refused before anything changes - not one of Calculated, Preset, System on a duct connector - nothing changed. **(d)** refused before anything changes, the list naming Calculated, Preset, System, **Fixture Units** and never Demand - nothing changed. **A FAIL proves something:** (a) refused means the word did not reach Demand - write down the refusal's words; a reply reading Demand means a place still shows the enum's name - write down which. **Then**, and only on the owner's word, with IR16 done too, after the proof draft: `python brain/heron_validate.py accept set-family-connector-roles --by "Ajmal PS"` **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch family *Heron Prove Unit*, rolled back, through the command line - parts (a) to (d) each PASS, the negatives (c) and (d) refused before anything changed. `set-family-connector-roles` is PROVEN at version 7, signed by Ajmal PS 2026-12-02 (commit 98c9142, PR #1633), positive IR16(a), negative IR16(d). Two defects found in the run are row 5b-2131, not this check (open pull request #1644 adds version 8 and check IR18 - IR18 is not on `main`, so it is not matched here). |

**Not asked here:** Revit 2021 to 2027.

### Results - 2026-12-02, IR16 and IR17: the owner's PC, Revit 2020 (build 20191106_1200), session 31660

**The route:** the command line - `mcp/client/heron_bridge_client.py fragment ... --write` (rolled back) from the
worktree at `main` eb162e816 - because the chat that ran it held older Python and refused every change. The
family: a new scratch *Heron Prove Unit* from `Metric Mechanical Equipment.rft`, saved in
`%TEMP%\heron-work\prove-ir-rj-rk-rl`, built through PROVEN tools: a 600 x 400 x 300 box and three 50 mm stubs,
a Supply Air duct connector 2579 (600 x 400), Hydronic Supply pipe connector 2580 (d20), Sanitary 2581 (d25),
Domestic Cold Water 2582 (d20) - all three Flow Configuration **Calculated**, not Preset - and a Power Balanced
electrical connector 2583. Every part below was rolled back except IR16(a), which was also kept once by `try-once`
(Ask to Delete off, so no box - nobody looked at it in Revit). **Properties were not opened by anyone:** the
read-backs below are the card's own (inside its run) and, where named, an independent `READ_ELEMENT_PARAMETERS`
on the kept connector.

| # | What came back, word for word | Verdict |
|---|---|---|
| IR16(a) | 2580, *"lossMethod=Specific Loss; pressureDrop=25000"* in one call: `changed` *"pipe connector 2580: Loss Method Not Defined -> Specific Loss."*, *"pipe connector 2580: Pressure Drop 25000 Pa."*; finding *"pipe connector 2580's Pressure Drop is Revit's RBS_PIPE_PRESSUREDROP_PARAM."* - **a pipe connector carries `RBS_PIPE_PRESSUREDROP_PARAM`**. Kept once, then read independently: *"Pressure Drop": 2580: 25000.0 Pa (instance)*, *"Loss Method": 2580: Specific Loss (instance)* | **PASS** |
| IR16(b) | 2580, after (a) kept, *"pressureDrop=12000"*: `changed` *"pipe connector 2580: Pressure Drop 12000 Pa."*, refused (null) - the card's own read-back check (it fails the call when the value does not read back) passed; no independent read | **PASS** |
| IR16(c) | 2582 at Not Defined, *"pressureDrop=25000"*: failed and rolled back - *"pipe connector 2582's Pressure Drop is read-only while its Loss Method reads Not Defined - set lossMethod in the same call to the one that uses it. The call failed, and Heron rolls the whole call back."* - the **read-only** form of the two | **PASS** |
| IR16(d) | 2583, *"pressureDrop=25000"*: refused *"Nothing was changed. electrical connector 2583 is an electrical connector - Pressure Drop is a duct or pipe connector's."*, `changed` 0 - version 6's words | **PASS** |
| IR16(e) | Duct 2579, *"lossMethod=Specific Loss; pressureDrop=50"*: **set** - `changed` *"Loss Method Not Defined -> Specific Loss."*, *"Pressure Drop 50 Pa."*; finding *"duct connector 2579's Pressure Drop is Revit's RBS_PRESSURE_DROP."* - BZ6's first measurement: a duct connector takes it | **RECORDED** (set) |
| IR16(f) | 2582, *"lossMethod=Coefficient; pressureDrop=25000"*: failed - *"pipe connector 2582's Pressure Drop is read-only while its Loss Method reads Coefficient ... The call failed, and Heron rolls the whole call back."* Afterwards, read independently: *"Loss Method": 2582: Not Defined (instance)*. The run was itself a rolled-back `--write`, so this shows the call failed, not separately that the card's own rollback held | **PASS** (the failure) |
| IR17(a) | 2581, *"flowConfiguration=Fixture Units"*: `changed` *"pipe connector 2581: Flow Configuration Calculated -> Fixture Units."*; its read-back row *"... flow In, flow configuration Fixture Units ..."* - **Revit also turned Flow from Bidirectional to In, and `changed` does not say so** ([row 5b-2131](../fragment-issues/row-5b-2131.md)) | **PASS** |
| IR17(b) | 2581, *"flowConfiguration=Demand"*: `changed` and row read **Fixture Units**, as (a). The reply still prints the field `wantFlowConfiguration  Demand` - the input echoed ([row 5b-2131](../fragment-issues/row-5b-2131.md)) | **PASS** |
| IR17(c) | Duct 2579, *"flowConfiguration=Fixture Units"*: refused *"Nothing was changed. Flow Configuration "Fixture Units" is not one of Calculated, Preset, System on a duct connector."* | **PASS** |
| IR17(d) | 2581, *"flowConfiguration=Fixture Unit Count"*: refused *"... is not one of Calculated, Preset, System, Fixture Units on a pipe connector."* - no Demand | **PASS** |

**The proof draft** (local, `brain/proof-drafts/set-family-connector-roles.yaml`): positive = IR16(a)'s kept run
(D-120, `validate --write --kept`), negative = IR16(d), rolled back. Only gap: no second route. **Signing is the
owner's**, from the worktree that holds the draft: `python brain/heron_validate.py accept set-family-connector-roles --by "Ajmal PS"`.

### Added 2026-12-03 - IR18: version 8 lists every setting that changed ([row 5b-2131](../fragment-issues/row-5b-2131.md))

IR17(a) on 2026-12-02 found that setting the Sanitary pipe connector's Flow Configuration to Fixture Units also
turned its Flow from Bidirectional to In, and `changed` named only the Flow Configuration; IR17(b) found
`wantFlowConfiguration  Demand` printed though Fixture Units was set. Version 8 (FRG-MEP-055, DRAFT) reads every
connector's settings before and after the call, adds each one that changed without being asked to `changed`,
marked *"not asked; Revit changed it itself in this call"*, and prints the Flow Configuration asked
(`askedFlowConfiguration`) beside the one set (`flowConfigurationSet`). **None of it has run in Revit.**

**Where:** Revit 2020 - the owner's Windows PC; nothing in the cloud can run it. Heron from `main` once the pull
request for row 5b-2131 merges, its add-in built from it. IR16/IR17's scratch *Heron Prove Unit* family in
`%TEMP%\heron-work` will do - never a job model. Every part rolled back unless the owner chooses Keep. Write
down the route (chat or command line).

| # | Run | Look for |
|---|---|---|
| ~~**IR18**~~ | Revit 2020: `SET_FAMILY_CONNECTOR_ROLES` version 8 (row 5b-2131), each part rolled back. **(a)** the Sanitary pipe connector at Flow Bidirectional, Flow Configuration Calculated: settings "flowConfiguration=Fixture Units". **(b)** the same connector set back: settings "flowConfiguration=Demand". **(c)** the negative: the Hydronic Supply pipe connector, settings "description=Inlet" | **(a)** `changed` holds *"Flow Configuration Calculated -> Fixture Units."* AND a line *"Flow Direction Bidirectional -> In - not asked; Revit changed it itself in this call."*; the read-back row reads flow In; no other connector gains a "not asked" line. **(b)** the reply prints `askedFlowConfiguration Demand` and `flowConfigurationSet Fixture Units`, and a finding *"... Flow Configuration: asked "Demand", set Fixture Units ..."*. **(c)** `changed` holds the one line *"described "Inlet""* and NO line marked "not asked" - a setting with no side change lists only itself; write down every line it holds. **A FAIL proves something:** (a) with no "not asked" line means Revit moved the Flow after the card's last read, or not at all this time - write down the row's flow; (c) with a "not asked" line means a setting reads differently after a regeneration though nothing moved it - write down which, and it is a new 5b row. **Then**, and only on the owner's word, after the proof draft: `python brain/heron_validate.py accept set-family-connector-roles --by "Ajmal PS"` **PASSED 2026-12-03 - Revit 2020 build 20191106_1200(x64), add-in 0.4.0 `f6b6b6a4` (main `0e055742`), the owner's laptop, a scratch copy of *Heron Prove Unit* (`%TEMP%\heron-work\session-1203\fam`), opened with `activate-document`; route: command line `fragment ... --write`, each part rolled back.** Before: 2581 Sanitary *flow Bidirectional, flow configuration Calculated*; 2580 Hydronic Supply the same. **(a)** `changed` 2 lines: *"pipe connector 2581: Flow Configuration Calculated -> Fixture Units."* and *"pipe connector 2581: Flow Direction Bidirectional -> In - not asked; Revit changed it itself in this call."*; the read-back row reads *flow In, flow configuration Fixture Units*; no other connector has a "not asked" line. **(b)** `askedFlowConfiguration Demand`, `flowConfigurationSet Fixture Units`, finding *"pipe connector 2581's Flow Configuration: asked "Demand", set Fixture Units - the word Revit's Properties show for it."* (the same two `changed` lines as (a)). **(c)** `changed` 1 line, exactly *"pipe connector 2580: described "Inlet"."* - no line marked "not asked". **Proof run for signing** (`validate --write`, rolled back): positive as (a); negative `connectors=2583 settings=pressureDrop=25000` - `changed` 0, refused *"Nothing was changed. electrical connector 2583 is an electrical connector - Pressure Drop is a duct or pipe connector's."* Run record and unsigned draft `brain/proof-drafts/set-family-connector-roles.yaml` (both git-ignored, on the owner's PC); NOT signed - the owner's word is owed. **SIGNED 2026-12-03 by Ajmal PS** (his typed *"yes, sign set-family-connector-roles"*; `heron_validate.py accept --by "Ajmal PS"`), and the card set to PROVEN at version 8. |

**Not asked here:** Revit 2021 to 2027; whether Revit moves Flow for any other Flow Configuration, or on a Domestic
Cold Water or Hydronic connector.

### Added 2026-12-04 - IR19: version 9's Loss Coefficient on a pipe connector ([row 5b-2157](../fragment-issues/row-5b-2157.md))

IR11 on 2026-12-03 found `"lossCoefficient=0.5"` refused on the Domestic Cold Water pipe connector 2582 - *"has no
Loss Coefficient in this Revit"* - and the same with `lossMethod=Coefficient` in one call, before the loss method was
written: version 8 asked every connector for the duct connector's `RBS_LOSS_COEFFICIENT`. Version 9 (FRG-MEP-055,
DRAFT) looks it up by domain - a pipe connector's `RBS_PIPE_FITTING_LOSS_KFACTOR_PARAM` ("K Coefficient") first,
then `RBS_LOSS_COEFFICIENT`, then its own built-in number named "Loss Coefficient" or "K Coefficient" - in the
report, the check, the write and the read-back, and with `lossMethod` in the same call looks it up only after the
loss method is written and Revit regenerates. A finding names the parameter written. **None of it has run in Revit.**

**Where:** Revit 2020 - the owner's Windows PC; nothing in the cloud can run it. Heron from `main` once the pull
request for row 5b-2157 merges, its add-in built from it. IR16-IR18's scratch *Heron Prove Unit* family in
`%TEMP%\heron-work` will do - never a job model. Every part rolled back unless the owner chooses Keep. Write down
the route (chat or command line).

| # | Run | Look for |
|---|---|---|
| **IR19** | Revit 2020: `SET_FAMILY_CONNECTOR_ROLES` version 9 (row 5b-2157), each part rolled back unless the owner chooses Keep. **(a)** the Domestic Cold Water pipe connector at Loss Method Not Defined: settings "lossMethod=Coefficient; lossCoefficient=0.5" in ONE call. **(b)** after (a) kept, or on a pipe connector already at Coefficient: "lossCoefficient=0.8" alone. **(c)** "lossCoefficient=0.5" alone on a pipe connector at Loss Method Not Defined. **(d)** the negative: "lossCoefficient=0.5" on the ELECTRICAL connector. **(e)** the duct connector: "lossMethod=Coefficient; lossCoefficient=0.5" | **(a)** runs; `changed` says Loss Method Not Defined -> **Coefficient**, then Loss Coefficient **0.5**; the connector's Properties show Loss Method Coefficient and 0.5. A finding names the Revit parameter written (*"Loss Coefficient is Revit's ..."*) - write it down: it settles which one a pipe connector carries. **(b)** runs; the read-back and Properties both read **0.8**; the loss method unchanged. **(c)** either refused before anything changes - *"has no Loss Coefficient in this Revit while its Loss Method reads Not Defined - give lossMethod=Coefficient in the same call"*, with the connector's number values - or failed and rolled back as *"read-only while its Loss Method reads Not Defined"*; nothing changed either way - write down which. **(d)** refused before anything changes - *"is an electrical connector - Loss Coefficient is a duct or pipe connector's"* - nothing changed (version 8 said *"has no Loss Coefficient"*: that wording means the add-in is not version 9). **(e)** set and read back 0.5, the finding naming `RBS_LOSS_COEFFICIENT` - the duct side as before. **A FAIL proves something:** (a) refused or failed *"has no Loss Coefficient"* means neither of the two built-in parameters nor one by those names is the one - the words list the connector's number values; RevitLookup the connector, write down which parameter its Properties coefficient is, and that is a new 5b row. (a) failed as read-only after the loss method was written means Revit 2020 does not make it writable in the call that sets Coefficient - record it in Revit's words. **Then**, and only on the owner's word, after the proof draft: `python brain/heron_validate.py accept set-family-connector-roles --by "Ajmal PS"` |
| **IR20** | *`SET_FAMILY_CONNECTOR_ROLES` version 10's one message (2026-12-04, rows [5b-1363](../fragment-issues/section-5b-rows-1351-1375.md) and [5b-1365](../fragment-issues/section-5b-rows-1351-1375.md), issue [#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950)) - LOCAL, Revit 2020, a scratch family, rolled back.* A connector value driven by a family parameter name the family does not have, of a kind Revit cannot add there. **Negative:** the same with a family parameter the family has, of the right kind | Refused for that connector, naming **ADD_FAMILY_PARAMETERS** as the card that adds one from the shared parameter file. **FAIL:** the refusal names ADD_FAMILY_SHARED_PARAMETERS (version 9's words). **Record** the kind tried; if Revit adds the parameter instead, the message is not reached - record that. Negative: driven, no refusal. IR19 is asked of **version 10** now: its C# changed in this message only |

**Not asked here:** Revit 2021 to 2027; the pipe Loss Method Table.
