# Needs checking — Group RJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group RJ - CREATE_MEP_RUNS version 4 joins a run's ends to the connector it is drawn onto, and CONNECT_OPEN_ENDS by id with no selection step - DRAFT until proved (2026-12-01)

**Tracked as GitHub issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) since 2026-12-01** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `create-mep-runs`
PROVEN, version 7; `connect-open-ends` DRAFT, version 2. Where this page gives a card named here another
status or version, that was true when it was written. No check is struck by this: a card's proof is one
recorded run, and each row asks its own. A DRAFT is a label and not a gate since
[D-249](../decisions/D-249.md), so no chat refuses a card for being DRAFT.

**Why:** on 2026-12-01 the owner had Heron build a ducted fan coil unit family on Revit 2020 and test its
connectors in a scratch project. Each connector test took 4-5 Heron calls where 1-2 would do: a run drawn from
exactly a connector's point was left unjoined ([row 5b-2114](../fragment-issues/row-5b-2114.md)), joining known
elements by id went through a selection that is not needed ([row 5b-2115](../fragment-issues/row-5b-2115.md)), and
the `runs` format was found by being refused ([row 5b-2116](../fragment-issues/row-5b-2116.md)). The three are fixed
in the change that wrote this group; these rows are the run that proves them.

**What is done and what is not.** [`CREATE_MEP_RUNS`](../../brain/fragments/create-mep-runs/fragment.yaml)
(FRG-MEP-052) is at version 4 with an optional `joinEnds`; its C# changed, so it is DRAFT and `revit_change`
refuses it until this group is run and signed (D-117). Its `tests/cases.yaml` holds the version 4 cases. The
route by id for [`CONNECT_OPEN_ENDS`](../../brain/fragments/connect-open-ends/fragment.yaml) is words only, in
`mcp/server/heron_mcp_server.py` (`_by_id_lines`); that card's code is untouched and it stays PROVEN. **Nothing
here has been run in Revit** - it was written in a cloud session. The C# compiled against all eight releases' reference assemblies, 2020 to 2027, with `tools/check-fragments-compile.py` on 2026-12-01; a compile is not a proof.

**The model: a scratch project, never a client one** - Revit 2020 first, with the fan coil unit family of
2026-12-01 placed in it (an 800 x 200 duct connector, a 20 mm pipe connector). The points below are the ones
used on 2026-12-01; **read the unit's real connector points first and use those.**

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RJ1**~~ | `CREATE_MEP_RUNS` with runs `800x200: 0,-280,2943; 0,-1500,2943` - its first point on the unit's duct connector - and `joinEnds` true | `joined` 1, the unit named in `joints` with the size and the gap; the far end named in `endsOpen` as a free end. In Revit, Select Connected (Tab) from the duct reaches the unit **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch project *Heron Prove Project* with *Heron Prove Unit* placed, through the command line. `joined` 1, the unit named, the far end a free end; the joint then read back from the unit, `IsConnected` True (kept once). Select Connected was not pressed by anyone - the joint was read with `REPORT_CONNECTORS` on the unit (*IsConnected flag*) instead. `create-mep-runs` is PROVEN at version 4, signed by Ajmal PS 2026-12-02 (98c9142) - the card's current version. |
| ~~**RJ2**~~ | The same for a pipe: runs `d20: -625,120,2870; -1200,120,2870`, its first point on the unit's pipe connector, `joinEnds` true | `joined` 1, the unit named; Select Connected from the pipe reaches the unit **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch project *Heron Prove Project* with *Heron Prove Unit* placed, through the command line. `joined` 1, the unit named, d20, gap 0 mm. The pipe joint was read from the card's own read-back only, with no independent read. Select Connected was not pressed by anyone - the joint was read with `REPORT_CONNECTORS` on the unit (*IsConnected flag*) instead. |
| ~~**RJ3**~~ | **Negative:** RJ1 with `joinEnds` left out | `joined` 0, the answer says *"NOTHING IS CONNECTED"*, as version 3; Select Connected from the duct does not reach the unit **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch project *Heron Prove Project* with *Heron Prove Unit* placed, through the command line. `joinEnds` left out: `joined` 0, *NOTHING IS CONNECTED*. Select Connected was not pressed by anyone - the joint was read with `REPORT_CONNECTORS` on the unit (*IsConnected flag*) instead. |
| ~~**RJ4**~~ | **Negative:** a `600x200` run on the 800 x 200 connector's point, `joinEnds` true | Not joined: `joined` 0, the end named in `endsOpen` with the unit and the size that did not match. Nothing else changed **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch project *Heron Prove Project* with *Heron Prove Unit* placed, through the command line. the 600x200 run on the 600x400 connector: `joined` 0, `endsOpen` names the unit and the size that did not match (the connector read was 600 x 400, not the 800 x 200 written here). |
| ~~**RJ5**~~ | **Negative:** a pipe run (`d20`) drawn onto the duct connector's point, `joinEnds` true | Not joined: the end named in `endsOpen` with the domain that did not match **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch project *Heron Prove Project* with *Heron Prove Unit* placed, through the command line. a pipe run on the duct connector: not joined, `endsOpen` names the domain mismatch (in the API's words, DomainHvac / DomainPiping). |
| **RJ6** | When RJ1 to RJ5 pass: sign the version 4 proof on its record (D-30, `brain/heron_validate.py accept`), so the card can return to PROVEN; then the release ladder, Revit 2021 to 2027, as the card claims | The proof signed by the owner, the card PROVEN; each release's result written here, a release not reached said so **STILL OWED - half done 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Signed: the version 4 proof was signed by Ajmal PS 2026-12-02 (98c9142) and `create-mep-runs` is PROVEN. Owed: the release ladder, Revit 2021 to 2027 - recorded below as NOT RUN, and no later run is on `main`. |
| ~~**RJ7**~~ | `FILTER_ELEMENTS_BY_ID` with `elementIds=<duct id>,<unit id>` through `revit_read`, then `CONNECT_OPEN_ENDS` with `expect_from="filter-elements-by-id where elementIds=<the same ids>"` - on an unjoined duct end at the unit's connector | Joined, with **no** `SET_SELECTION` step: two calls. Select Connected from the duct reaches the unit **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): Revit 2020 (build 20191106_1200), scratch project *Heron Prove Project* with *Heron Prove Unit* placed, through the command line. `FILTER_ELEMENTS_BY_ID` then `CONNECT_OPEN_ENDS` with `expect_from`, no `SET_SELECTION`: `connected` 1, kept; the unit read joined (`IsConnected` True). `connect-open-ends` is unchanged (PROVEN version 1) - this route is the door's words, not its code. |
| ~~**RJ8**~~ | **Negative:** `CONNECT_OPEN_ENDS` through `revit_change` with nothing selected and no `expect_from` | Refused, nothing changed: the `needs_unbound` reply, and under it the line *"Elements you know by ID: run FILTER_ELEMENTS_BY_ID ..."* naming the two-call route. `heron_resolve` for `CONNECT_OPEN_ENDS` shows the same line, and its `runs` words for `CREATE_MEP_RUNS` show the format with both examples **PASSED - matched 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** Not run again. Results of 2026-12-02 are in this file (below): the refusal with the *Elements you know by ID* line, `heron_resolve` showing the same line and the `runs` words. It was called as the door's own Python function in a fresh process, not through the chat, because that chat held older code - say so if the owner wants it seen in a chat. |

### Results - 2026-12-02: the owner's PC, Revit 2020 (build 20191106_1200), session 31660

**The model:** a scratch project, *Heron Prove Project* (the owner's blank Project1, saved to
`%TEMP%\heron-work\prove-ir-rj-rk-rl`), with the scratch family *Heron Prove Unit* (see Group IR's results of
the same day) placed once at 0,0,1000 on Level 1 as element 919514. Its connectors in the project: duct 600 x
400 at 0,0,1300 pointing up; Hydronic Supply d20 at -200,0,950 pointing down. Types *Rectangular Duct: Radius
Elbows / Taps* and pipe type *Standard*. **The route:** the command line (`heron_bridge_client.py`), every run
rolled back except where kept is said. **Select Connected was not pressed by anyone:** the connection is read with
`REPORT_CONNECTORS` on the unit instead.

| ID | What came back | Verdict |
|---|---|---|
| RJ1 | `runs=600x400: 0,0,1300; 0,0,2500`, `joinEnds` true: `joined` 1, *"run 1, first point (919519) joined to 919514 Mechanical Equipment "Unit A" - 600x400, gap 0 mm"*, `endsOpen` *"run 1, last point: nothing open within 2 mm - a free end"*. Kept once by `try-once` (duct 919570, no box - Ask to Delete off), then read from the unit: *"DomainHvac SupplyAir, Rectangular ... joined to 919570 (IsConnected flag: True)"* | **PASS** |
| RJ2 | `runs=d20: -200,0,950; -200,0,300`, Hydronic Supply, `joinEnds` true: `joined` 1, *"... joined to 919514 Mechanical Equipment "Unit A" - d20, gap 0 mm"*, the far end a free end. Rolled back; no independent read of the pipe joint | **PASS** (the card's read-back) |
| RJ3 | RJ1 without `joinEnds`: `joined` 0, `joints` 0, summary *"... NOTHING IS CONNECTED - sharing a point is not a joint in Revit ..."* | **PASS** |
| RJ4 | `runs=600x200: ...` on the 600 x 400 connector, `joinEnds` true: `joined` 0, `endsOpen` *"run 1, first point: not joined - 919514 is 600x400 and this is 600x200 - a size or shape change is a fitting, not a joint"* | **PASS** |
| RJ5 | `runs=d20: 0,0,1300; ...` (a pipe) on the duct connector, `joinEnds` true: `endsOpen` *"run 1, first point: not joined - 919514 is DomainHvac and this is DomainPiping"* - right, though in the API's words rather than duct and pipe | **PASS** |
| RJ6 | The proof draft (local, `brain/proof-drafts/create-mep-runs.yaml`): by TRACKING (D-53) with `joinEnds` true, the first point on the unit's duct connector each time - `segments` 1, 2, 3 for 2, 3 and 4 points, `joined` 1 in all three. **Signed by Ajmal PS 2026-12-02 on his word, card PROVEN** (PR #1633); the release ladder (2021 to 2027) was not reached | **PASS** (signed); 2021-2027 **NOT RUN** |
| RJ7 | The RJ1 duct disconnected from the unit with `DISCONNECT_CONNECTORS` (PROVEN, kept; the unit then read *"OPEN (IsConnected flag: False)"*), then two calls: `FILTER_ELEMENTS_BY_ID elementIds=919570,919514` and `CONNECT_OPEN_ENDS` with `expect_from "filter-elements-by-id where elementIds=919570,919514"` - kept: `connected` 1, *"919570 joined to 919514 - 600x400, gap was 0.0 mm"*; the unit read *"joined to 919570 (IsConnected flag: True)"*. No `SET_SELECTION`. `CONNECT_OPEN_ENDS` also needs `maxGapMm` and `sizeToleranceMm` (here 2 and 1); its first try without them was refused `needs_request_values` | **PASS** |
| RJ8 | `revit_change(capability="CONNECT_OPEN_ENDS")`, nothing selected, no `expect_from` - **called as the door's own Python function in a fresh process** (`heron_mcp_server.revit_change`), because this session's chat refused every change for running older code: *"Cannot run: 'elements (IList<Element>)' was never supplied. Nothing is selected in Revit ..."*, `outcome: REFUSED`, and under it *"Elements you know by ID: run FILTER_ELEMENTS_BY_ID with elementIds=<ids> through revit_read first, then this with expect_from="filter-elements-by-id where elementIds=<the same ids>" - no selection step. ..."*. `heron_resolve CONNECT_OPEN_ENDS` (in the chat) shows the same line; `heron_resolve CREATE_MEP_RUNS` shows the `runs` words with both examples | **PASS** |

**Signing is the owner's**, from the worktree that holds the draft: `python brain/heron_validate.py accept create-mep-runs --by "Ajmal PS"`.

### Seen in use - 2026-12-18: Revit 2024, not a proof (RJ6 still owed)

Reported by the owner's QPDC family session of 2026-12-18 (Revit 2024, *Project5*, session 10896):
`CREATE_MEP_RUNS` drew six pipes, DN15 to DN50, each 1 m, and all six were **KEPT and read back at their
sizes**. This is a use in a real chat, **not a proof run**: no negative case, no run record and no fingerprint
were taken, so it does not count under D-30 and nothing is added to the card's `releases:`. It does say the
Revit 2024 rung of **RJ6** is likely to pass when it is run. Written 2026-12-18 by the session that brought the
family methods into line with the owner's standing rules; nothing was sent to Revit by it.
