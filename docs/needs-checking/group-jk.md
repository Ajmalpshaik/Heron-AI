# Needs checking — Group JK

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group JK - an adaptive component's points turned to the host: `SET_ADAPTIVE_POINT_ORIENTATION` version 1 (2026-10-28)

**Tracked as GitHub issue [#994](https://github.com/Ajmalpshaik/Heron-AI/issues/994) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

A new card, [`set-adaptive-point-orientation`](../../brain/fragments/set-adaptive-point-orientation/fragment.yaml)
(FRG-GEO-074), written in a cloud session for the gap
[`adaptive-family-creation`](../../brain/skills/adaptive-family-creation.yaml) named: each placement point's
**Orientation** - *Instance (xyz)* by default, *Host and Loop System (xyz)* for a panel placed on a surface - was a
Properties choice no Heron tool set. The modeller's words: *"set the adaptive points orientation to host and loop
system"*, *"make the placement points orient to host"*, *"change adaptive point orientation to global xyz"*,
*"set point 1 orientation to instance"*.

**What Revit's API says.** Read 2026-10-28 with `tools/api-surface --members` over the reference assemblies of
2020 to 2027, the same on all eight: `AdaptiveComponentFamilyUtils.GetPointOrientationType` and
`SetPointOrientationType`, and the enum `AdaptivePointOrientationType` with ToHost, ToHostAndLoopSystem,
ToGlobalZthenHost, ToGlobalXYZ, ToInstanceZthenHost and ToInstance. The 2024 `RevitAPI.xml` (the only release
whose XML is cached here) says both calls are *"of an Adaptive Placement Point"* and throw when the id *"does
not correspond to an Adaptive Placement Point"*, that the default is ToInstance, and that the enum's items were
renamed in 2016 *"to better align the names with the corresponding text in the Revit UI"*. The six Properties
words the card prints - *Instance (xyz)*, *Instance (z) then Host (xy)*, *Host (xyz)*, *Host and Loop System
(xyz)*, *Global (xyz)*, *Global (z) then Host (xy)* - are [43](../43-building-revit-families.md)'s, SOURCED and
never seen on a screen: **an ASSUMPTION until JK5.**

**What is done and what is not.** It compiles for all eight releases (`tools/check-fragments-compile.py`,
2026-10-28, in the cloud); its four sentences reach it and it takes no other card's sentence
(`tools/check-routing.py`, a scratch store, the container's backend). The word and point-number reading was
run off Revit in a scratch harness: every phrasing above, Revit's own six, `1,2,3,4`, `1-4`, `1 to 4`,
`point 1`, `all` and empty read as meant, and `sideways`, `shape handle`, `1-x`, `4-1` and `all except 2` are
refused. **Nothing has met a Revit.** `revit_change` refuses it until JK13 is signed.

**What it does NOT do, by design.** A shape handle point is listed and never written - Revit's reference keeps
Orientation to placement points (JK7 records what Revit actually reads for one). Points are named by placement
number only. **No reader in the library answers *"what orientation are the adaptive points"***:
`REPORT_FAMILY_TEMPLATE`'s `pointList` gives numbers, ids and positions, not Orientation. That question must not
land on this write ([D-86](../DECISIONS.md)); on the container's backend it ranked this card first, as it
ranked `PLACE_ADAPTIVE_POINTS` (also a write) first before this card existed. **Widening
`REPORT_FAMILY_TEMPLATE` to read it is the owner's call** - it is PROVEN, and any change under its `impl/` makes
its proof stale. Until then the modeller reads Properties. **2026-10-29: the owner said yes** -
`REPORT_FAMILY_TEMPLATE` version 4 prints each point's Orientation in this card's words, DRAFT, and
[Group JQ](group-jq.md) proves it. JK12's question should now land there.

**The rig (JK0) - scratch, never a working family.** A new family from the metric *Generic Model Adaptive*
template with four placement points made and **kept** - `PLACE_ADAPTIVE_POINTS` *"0,0,0; 1000,0,0; 1000,1000,0;
0,1000,0"*, pointKind *placement*, through `revit_change` or by hand, never by a rolled-back proof run - **saved**
as *Heron JK Orientation.rfa* in `%TEMP%\heron-work\group-jk`, left open in front. A try-once needs a saved
model. The job file is [`tools/jobs/set-adaptive-point-orientation.yaml`](../../tools/jobs/set-adaptive-point-orientation.yaml)
(`--dry-run` reads it back and sends nothing: *WOULD RUN*, 2026-10-28). Every line below with
`HERON_CLIENT_ID=heron-pc` and `--session <process id>` when two Revits are connected.

| # | Run | Look for |
|---|---|---|
| **JK0** | *The rig, by hand.* As above | Four placement points numbered 1 to 4 beside them; the family saved |
| **JK1** | *Arrange - record the default.* Select each point; read Properties > Orientation | **Record** the words. Revit's reference says a new point is *Instance (xyz)*; if any reads otherwise, JK4's negative is arranged on what it does read |
| **JK2** | *Once, on the owner's yes only.* `python mcp/client/heron_bridge_client.py try-once set-adaptive-point-orientation --set "orientation=Host and Loop System" --set points=all` - Keep or Discard is his | `changed` 4; each point's Properties reads *Host and Loop System (xyz)*; one Ctrl+Z takes all four back. A KEPT run is the D-120 positive, and JK3 is then not run |
| **JK3** | *The positive, rolled back* (if JK2 was not kept). `python tools/batch-prove.py tools/jobs/set-adaptive-point-orientation.yaml --session <pid>`, its positive leg | `changed` 4; `changedPoints` *"point 1: Instance (xyz) -> Host and Loop System (xyz)"* and the same for 2, 3, 4; `pointOrientations` names 1 to 4 at Host and Loop System (xyz) |
| **JK4** | *The negative - a value that must not be touched.* The job's negative leg: `orientation=Instance`, `points=all` on the rig as JK1 read it. After a kept JK2 instead: `validate set-adaptive-point-orientation --write --kept --negative-set "orientation=Host and Loop System" --negative-set points=all` | `changed` 0, `alreadySet` 4, `changedPoints` empty, *"Every placement point asked for already reads ... - nothing was changed."* **FAIL:** any point rewritten |
| **JK5** | *Revit's words - the ASSUMPTION.* Rolled back (`validate --write`, no `--apply`), once for each: `host`, `host and loop system`, `global xyz`, `global z then host`, `instance z then host`, `instance` | **Record**, for each, the words Properties shows on a point set that way by hand, against the words `pointOrientations` printed. A difference is a FRAGMENT-ISSUES row and a wording change, not a pass |
| **JK6** | *One point, the others untouched.* Rolled back: `orientation=global xyz`, `points=1` | `changed` 1, point 1 at Global (xyz); points 2, 3 and 4 read as JK1 recorded |
| **JK7** | *A shape handle point.* Add one by hand or by `PLACE_ADAPTIVE_POINTS` *"500,500,300"*, pointKind *shape handle*, kept; then rolled back: `orientation=Instance (z) then Host (xy)`, `points=all` | `changed` 4; `pointOrientations` lists the shape handle point as not written. **Record** whether Revit read an Orientation for it (the card prints what it reads) and whether Properties shows an Orientation row for a shape handle point at all **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2.** `place-adaptive-points` moved on since this check was written. It went from version 1 to 2 and is PROVEN there (2026-11-23). |
| **JK8** | *Refusals, rolled back.* `points=9`; `orientation=sideways`; `points=shape handle`; then in a new family from the plain metric *Generic Model* template; then with a project in front | Each `changed` 0 and `refused` - naming the points 1, 2, 3, 4; Revit's six Orientations; placement points only; *not an adaptive component* with REPORT_FAMILY_TEMPLATE named; and in the project `notAFamily` true |
| **JK9** | *A pattern-based panel.* A new family from the metric *Curtain Panel Pattern Based* template, rolled back: `orientation=host`, `points=all` | **Record** whether it is refused as not an adaptive component, or its template points take an Orientation. It decides whether [`pattern-based-family-creation`](../../brain/skills/pattern-based-family-creation.yaml) names this tool - left alone until then |
| **JK10** | *What it does, by eye.* JK2's family (or the rig set by hand to Host and Loop System), loaded into a test project with a mass whose face is sloped; placed by clicking its four points on the face anticlockwise, then a second copy clockwise; then the same with the rig at Instance (xyz) | With Host and Loop System the panel lies on the face, and the clockwise copy is **flipped** - as the enum's remark says; with Instance (xyz) it does not follow the face. LOOKED AT |
| **JK11** | *It is kept in the family.* After JK2's Keep: save, close, open again | Each point still reads Host and Loop System (xyz) |
| ~~**JK12**~~ | *Routing, on the PC's backend.* The four sentences, and *"what orientation are the adaptive points"* | The four reach this card. **Record** where the question lands; it must not be run as a change **PASSED 2026-12-04 on the owner's laptop, no Revit - see the note at the end of this file.** |
| ~~**JK13**~~ | The signature, on the owner's word only, after JK3 (or JK2 kept) and JK4 pass — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept set-adaptive-point-orientation --by "Ajmal PS"`… |

A row that fails stays open; nothing in a row changes to make it pass. JK3 and JK4 on a second release (2024
or later) are a [D-131](../decisions/D-131.md) entry after the signature, not part of it.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SET_ADAPTIVE_POINT_ORIENTATION` reads PROVEN on its card, at version 1 - its `proof` block is signed by
Ajmal PS, 2026-11-02, on PHASES RAN AGAINST DIFFERENT DOCUMENTS: P1102 Tripod1, P1102 Light24 - active was Snowdon
Towers Sample Structural, Revit 2024, session 59960. So where this page calls a card named here DRAFT, or says nothing
has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether JK0 to
JK13 were what that proof ran is NOT sorted here: for the owner.

**JK12, run 2026-12-04 night, the owner's laptop (Windows 11, Python 3.12.10), no Revit: `tools/score-routing.py --backend lexical` and `heron_lookup` called directly, on a detached worktree of origin/main at 69d25efb5 with a scratch `HERON_KNOWLEDGE`. Since D-203 lexical is the PC's one search, so this is the run these rows owed - PASSED.** The four declared sentences reach `SET_ADAPTIVE_POINT_ORIENTATION` by identity; *"what orientation are the adaptive points"* reaches `REPORT_FAMILY_TEMPLATE` by identity - not run as a change. See [JQ8](group-jq.md) for the other phrasing.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session (J11) with no Revit - **nothing below has been run.** Owed: JK0 to JK11.
`set-adaptive-point-orientation` is PROVEN at version 1 on Revit 2024, so make the rig in **Revit 2020**: JK3 and JK4
are then one batch with `--release 2020` (the job file was written for 2020). `try-once` refuses a PROVEN card, so
JK2's kept run is a chat change with **Ask to Keep on**. Every command with `HERON_CLIENT_ID=heron-pc`, `--session <pid>`
when two Revits are open; `--write` without `--apply` is rolled back.

- **JK0, JK1 - by hand.** The rig as the text above says, *Heron JK Orientation.rfa*, saved, open in front. Select
  each point and write Properties > Orientation here (JK1).
- **JK3 and JK4 - the batch.** [`tools/jobs/set-adaptive-point-orientation.yaml`](../../tools/jobs/set-adaptive-point-orientation.yaml):
  `python tools/batch-prove.py tools/jobs/set-adaptive-point-orientation.yaml --release 2020 --dry-run`, then with
  `--session <pid>`. Dry run 2026-12-09: *1 job(s): 1 WOULD RUN*. **Pass/fail:** the JK3 and JK4 rows. If JK1 read
  something other than *Instance (xyz)*, the negative's `orientation` must be what JK1 read - change it in a copy.
- **JK2 - chat, Keep box, after JK3/JK4.** Ask to Keep **on**. Type: *"set the orientation of all adaptive points to
  Host and Loop System"*. **Pass:** Keep; each point's Properties reads *Host and Loop System (xyz)*; one Ctrl+Z takes
  all four back. Then JK11: Keep it again, save, close, open - each point still reads it.
- **JK5, JK6, JK8 - rolled back, by hand.** `python mcp/client/heron_bridge_client.py validate --in "Heron JK Orientation" --write --out "%TEMP%\heron-work\group-jk\<row>.json" --set "orientation=<value>" --set "points=<value>" set-adaptive-point-orientation`
  - JK5 once per orientation the row lists, `points=all` (write Revit's words beside Heron's each time); JK6
  `orientation=global xyz`, `points=1`; JK8 the row's five cases (the last two in a plain Generic Model family and
  with a project in front, each `--in` that document). It stops after the first leg asking for a negative: press
  **Ctrl+C**. **Pass/fail:** each row's *Look for*.
- **JK7 - shape handle.** Add one shape handle point by hand at 500,500,300 and keep it; then the JK5 line with
  `orientation=Instance (z) then Host (xy)`, `points=all`. **Pass:** `changed` 4, the shape handle listed as not
  written; write down what Properties shows for it.
- **JK9 - pattern-based.** A new *Curtain Panel Pattern Based* family, `orientation=host`, `points=all`. Write down
  whether it is refused or takes the value.
- **JK10 - by eye.** As the row says: the family loaded into a test project, placed on a sloped mass face clockwise
  and anticlockwise. **Pass:** with Host and Loop System the panel lies on the face and the clockwise copy is flipped;
  with Instance (xyz) it does not follow the face.
