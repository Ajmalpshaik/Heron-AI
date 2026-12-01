# Changelog

What changed in each release of Heron AI, newest first, in plain words. Each release's page on
[GitHub Releases](https://github.com/Ajmalpshaik/Heron-AI/releases) carries the files, their SHA-256
checksums, and exactly what was run before it was published. Versions are `major.minor.patch`; while
Heron is `0.x`, a minor step can change how things work.

**The counts below are what each tag held**, frozen with it. Any one can be checked with
`git grep -h '^heron-status:' <tag> -- 'brain/fragments/*/fragment.yaml' | sort | uniq -c`; what holds
today is the same command on `main`, and the [Revit tool catalogue](docs/guide/revit-tool-catalogue.md).

---

## v0.4.0 - 2026-12-01

**The release that proves more tools than it sets back, gives a chat Heron's job methods step by step,
and makes Heron's chat side a Claude Code plugin.** 150 pull requests were merged between the v0.3.0
tag and this release's own pull request (`git log --first-parent v0.3.0..` lists them) - every one is
listed at the end of this section.

### More tools usable in a chat

- **62 tools went from DRAFT to PROVEN**, each proved against a real Revit model and signed by the owner
  or on his word, on Revit 2020 and Revit 2024 ([#1274](https://github.com/Ajmalpshaik/Heron-AI/pull/1274), [#1275](https://github.com/Ajmalpshaik/Heron-AI/pull/1275), [#1324](https://github.com/Ajmalpshaik/Heron-AI/pull/1324),
  [#1335](https://github.com/Ajmalpshaik/Heron-AI/pull/1335), [#1361](https://github.com/Ajmalpshaik/Heron-AI/pull/1361), [#1385](https://github.com/Ajmalpshaik/Heron-AI/pull/1385), [#1431](https://github.com/Ajmalpshaik/Heron-AI/pull/1431),
  [#1450](https://github.com/Ajmalpshaik/Heron-AI/pull/1450), [#1481](https://github.com/Ajmalpshaik/Heron-AI/pull/1481), and fixes proved in their own pull request: [#1273](https://github.com/Ajmalpshaik/Heron-AI/pull/1273),
  [#1436](https://github.com/Ajmalpshaik/Heron-AI/pull/1436), [#1437](https://github.com/Ajmalpshaik/Heron-AI/pull/1437), [#1470](https://github.com/Ajmalpshaik/Heron-AI/pull/1470)). **9 went back from PROVEN to DRAFT** because their code
  was changed - fixed or widened - and changed code is proved again before a chat may use it to change a
  model (D-30).
- **At this tag: 538 PROVEN, 79 DRAFT, 137 retired** (v0.3.0: 482, 129, 135). Every PROVEN tool's proof
  still matches its code, so all 538 are usable in a chat; of the 79 DRAFT, 26 only read or only change
  what is shown and still run, saying DRAFT, and 53 are refused until proved (v0.3.0: 36 and 93) - the
  [Revit tool catalogue](docs/guide/revit-tool-catalogue.md) marks each one.
- **Proved on which Revit:** 311 tools carry a standing proof on Revit 2020, 235 on Revit 2024, and 1 on
  Revit 2026 (v0.3.0: 259, 231, 1). None is proved on 2021, 2022, 2023, 2025 or 2027.

### New for a modeller

- **Job methods, one stage at a time.** For a job of several steps - building a family, laying out
  terminals, setting up a model - `heron_method` gives the steps in order, what must be true first and
  the tool for each step, and serves a long method summary-first, then stage by stage
  ([#1508](https://github.com/Ajmalpshaik/Heron-AI/pull/1508), [#1529](https://github.com/Ajmalpshaik/Heron-AI/pull/1529), [#1533](https://github.com/Ajmalpshaik/Heron-AI/pull/1533)). The family methods follow the
  owner's own family standard ([#1503](https://github.com/Ajmalpshaik/Heron-AI/pull/1503), [#1535](https://github.com/Ajmalpshaik/Heron-AI/pull/1535), [#1536](https://github.com/Ajmalpshaik/Heron-AI/pull/1536)),
  and MEP, building, drawing and model-health jobs have methods too
  ([#1537](https://github.com/Ajmalpshaik/Heron-AI/pull/1537), [#1538](https://github.com/Ajmalpshaik/Heron-AI/pull/1538), [#1539](https://github.com/Ajmalpshaik/Heron-AI/pull/1539), [#1540](https://github.com/Ajmalpshaik/Heron-AI/pull/1540)), with
  scan-to-BIM from a linked point cloud ([#1398](https://github.com/Ajmalpshaik/Heron-AI/pull/1398)).
- **Slash commands for common jobs** in a Claude chat with Heron ([#1522](https://github.com/Ajmalpshaik/Heron-AI/pull/1522), [#1534](https://github.com/Ajmalpshaik/Heron-AI/pull/1534)).
- **Heron's chat side as a Claude Code plugin** ([D-210](docs/decisions/D-210.md)) - the chat side,
  its job methods as plugin skills and its slash commands, in one versioned package
  ([#1507](https://github.com/Ajmalpshaik/Heron-AI/pull/1507), [#1520](https://github.com/Ajmalpshaik/Heron-AI/pull/1520), [#1525](https://github.com/Ajmalpshaik/Heron-AI/pull/1525), [#1532](https://github.com/Ajmalpshaik/Heron-AI/pull/1532)). It is
  published from a `plugin-release` branch of this repository by
  [`plugin-release.yml`](.github/workflows/plugin-release.yml) when a release is published
  ([#1527](https://github.com/Ajmalpshaik/Heron-AI/pull/1527), [D-212](docs/decisions/D-212.md), still
  **Proposed**). **This is the first release that can fill that branch**, so the plugin has never been
  installed from GitHub or on Windows ([Group RG](docs/needs-checking/group-rg.md), issue
  [#1531](https://github.com/Ajmalpshaik/Heron-AI/issues/1531)). The Revit add-in still comes only from
  the Setup, and the plugin is **not** for a PC where the Setup's *Add Heron to Claude Code* tick already
  added Heron - both would start.
- **New tools, all DRAFT until proved:** candidate levels from a linked point cloud
  ([#1400](https://github.com/Ajmalpshaik/Heron-AI/pull/1400), not run in Revit), walls attached to a roof
  ([#1331](https://github.com/Ajmalpshaik/Heron-AI/pull/1331)), how far a roof reaches
  ([#1364](https://github.com/Ajmalpshaik/Heron-AI/pull/1364)) and curtain-panel flatness
  ([#1321](https://github.com/Ajmalpshaik/Heron-AI/pull/1321)). **Four new facade tools are new and
  proved:** curtain grid segments, moving a curtain grid line, mullion joins
  ([#1321](https://github.com/Ajmalpshaik/Heron-AI/pull/1321)) and a curtain wall type's Automatically Embed
  ([#1350](https://github.com/Ajmalpshaik/Heron-AI/pull/1350)), all signed in [#1481](https://github.com/Ajmalpshaik/Heron-AI/pull/1481).
- **Two jobs, one tool each:** one clearance tool, every pipe through a sleeve, openings round insulation
  ([#1456](https://github.com/Ajmalpshaik/Heron-AI/pull/1456)); and levels and grids checked against a link
  inside the level report ([#1465](https://github.com/Ajmalpshaik/Heron-AI/pull/1465)). The two tools they
  replace are retired.
- **Temporary hide in the active view** (Revit's HH) ([#1358](https://github.com/Ajmalpshaik/Heron-AI/pull/1358)).
- **A privacy page for office IT** - what stays on the PC, every connection Heron makes, and where it
  keeps files ([#1489](https://github.com/Ajmalpshaik/Heron-AI/pull/1489), [docs/guide/privacy.md](docs/guide/privacy.md)).

### Fixed from field reports

- **Family tools repaired after real family builds** - an AHU on Revit 2020 among them: forms, arrays,
  formulas, connectors, parameters, Number of Poles in family types
  ([#1292](https://github.com/Ajmalpshaik/Heron-AI/pull/1292), [#1298](https://github.com/Ajmalpshaik/Heron-AI/pull/1298), [#1326](https://github.com/Ajmalpshaik/Heron-AI/pull/1326),
  [#1334](https://github.com/Ajmalpshaik/Heron-AI/pull/1334), [#1375](https://github.com/Ajmalpshaik/Heron-AI/pull/1375), [#1384](https://github.com/Ajmalpshaik/Heron-AI/pull/1384), [#1391](https://github.com/Ajmalpshaik/Heron-AI/pull/1391),
  [#1436](https://github.com/Ajmalpshaik/Heron-AI/pull/1436), [#1437](https://github.com/Ajmalpshaik/Heron-AI/pull/1437), [#1569](https://github.com/Ajmalpshaik/Heron-AI/pull/1569)).
- **Deleting is checked twice:** a kept delete names what went, a count the modeller's yes named is
  checked before anything goes, and that stop is a refusal, not a crash
  ([#1287](https://github.com/Ajmalpshaik/Heron-AI/pull/1287), [#1442](https://github.com/Ajmalpshaik/Heron-AI/pull/1442), [#1470](https://github.com/Ajmalpshaik/Heron-AI/pull/1470)).
- **Moving, loading, types, sheets and names:** move a family's own forms, and a zero move is refused
  ([#1419](https://github.com/Ajmalpshaik/Heron-AI/pull/1419), [#1487](https://github.com/Ajmalpshaik/Heron-AI/pull/1487)); loading a family compares
  materials properly ([#1286](https://github.com/Ajmalpshaik/Heron-AI/pull/1286)); every element a type change
  refuses says why ([#1329](https://github.com/Ajmalpshaik/Heron-AI/pull/1329)); the sheet copy job takes a bad
  copy back ([#1472](https://github.com/Ajmalpshaik/Heron-AI/pull/1472)); a sheet found by its number
  ([#1340](https://github.com/Ajmalpshaik/Heron-AI/pull/1340)); one name rule across tools, `*` wildcards, and
  grids and levels skip a taken name ([D-207](docs/decisions/D-207.md), [#1458](https://github.com/Ajmalpshaik/Heron-AI/pull/1458)).
- **Reports and checks:** two measuring tools take two selected elements or two typed ids
  ([#1454](https://github.com/Ajmalpshaik/Heron-AI/pull/1454)); the dependency report counts dimensions in other
  views ([#1429](https://github.com/Ajmalpshaik/Heron-AI/pull/1429)); curtain systems read face by face
  ([#1430](https://github.com/Ajmalpshaik/Heron-AI/pull/1430)); four reports can come back empty, so a proof can
  show their negative case ([#1485](https://github.com/Ajmalpshaik/Heron-AI/pull/1485)).
- **"Unsaved" right after a save** is Revit's flag, and the refusal now names the file's time
  ([#1294](https://github.com/Ajmalpshaik/Heron-AI/pull/1294)); Heron's command lines print on a Windows console
  without crashing ([#1406](https://github.com/Ajmalpshaik/Heron-AI/pull/1406), [#1421](https://github.com/Ajmalpshaik/Heron-AI/pull/1421)).

### Safer and clearer in Revit

- **Ask to Delete** - a switch in Settings, on at every Revit start. Turned off (it asks first), Revit's
  Delete box and a DRAFT tool's Keep or Discard are not shown, and the chat asks in words instead ([D-197](docs/decisions/D-197.md),
  [#1277](https://github.com/Ajmalpshaik/Heron-AI/pull/1277)); a Delete box closed unanswered, or one that closed
  by itself, is said as such, never as the modeller's choice
  ([#1310](https://github.com/Ajmalpshaik/Heron-AI/pull/1310), [#1433](https://github.com/Ajmalpshaik/Heron-AI/pull/1433)).
- **The Changes switch cannot be missed:** its *Turn Changes on?* question opens in front of Settings, and
  Settings says when a press changed nothing ([#1369](https://github.com/Ajmalpshaik/Heron-AI/pull/1369)).
- **Every chat gets the modeller's scope in plain words** - their selection or the active view, only what
  was asked, the model kept whole - and the Constitution's Articles 9 and 12c are in Revit words
  ([D-211](docs/decisions/D-211.md), [#1519](https://github.com/Ajmalpshaik/Heron-AI/pull/1519), [#1524](https://github.com/Ajmalpshaik/Heron-AI/pull/1524)).
  Those rules fit what Claude Code delivers to a chat ([#1500](https://github.com/Ajmalpshaik/Heron-AI/pull/1500)), and
  `heron-ready` checks for a Claude Code new enough to give a chat all of them
  ([#1509](https://github.com/Ajmalpshaik/Heron-AI/pull/1509)).
- **Releasing a model from the command line frees this chat's holds on it**
  ([#1284](https://github.com/Ajmalpshaik/Heron-AI/pull/1284)).
- **No office's name is built into Heron** - neutral examples, no default prefix ([#1468](https://github.com/Ajmalpshaik/Heron-AI/pull/1468)).

### Asking in your own words

- **One search, built in, the same on every PC.** The re-ranker and the trained search model are removed
  ([D-201](docs/decisions/D-201.md), [D-203](docs/decisions/D-203.md), [#1411](https://github.com/Ajmalpshaik/Heron-AI/pull/1411),
  [#1449](https://github.com/Ajmalpshaik/Heron-AI/pull/1449)); the built-in search was tuned by measurement
  ([#1459](https://github.com/Ajmalpshaik/Heron-AI/pull/1459)). A PC that had either can delete its files -
  [What to install](docs/WHAT-TO-INSTALL.md) says which.
- **More requests reach the right tool:** card wording from the owner's tool-finding tests
  ([#1313](https://github.com/Ajmalpshaik/Heron-AI/pull/1313), [#1424](https://github.com/Ajmalpshaik/Heron-AI/pull/1424), [#1471](https://github.com/Ajmalpshaik/Heron-AI/pull/1471), [#1502](https://github.com/Ajmalpshaik/Heron-AI/pull/1502));
  a chat is told to tidy the modeller's words - typos, short forms - before it looks a tool up
  ([#1501](https://github.com/Ajmalpshaik/Heron-AI/pull/1501)); every Heron tool has a title and says whether it reads or writes ([#1446](https://github.com/Ajmalpshaik/Heron-AI/pull/1446)).

### Under the hood

- **Idle code retired:** agents and modules nothing in Heron called, and their code removed
  ([D-198](docs/decisions/D-198.md), [D-199](docs/decisions/D-199.md), [D-200](docs/decisions/D-200.md),
  [#1368](https://github.com/Ajmalpshaik/Heron-AI/pull/1368), [#1374](https://github.com/Ajmalpshaik/Heron-AI/pull/1374), [#1386](https://github.com/Ajmalpshaik/Heron-AI/pull/1386)); the usage
  counter removed on the owner's word ([D-205](docs/decisions/D-205.md), [#1464](https://github.com/Ajmalpshaik/Heron-AI/pull/1464)); the
  MCP server split into topic modules ([#1389](https://github.com/Ajmalpshaik/Heron-AI/pull/1389)).
- **An owner's yes links where it can be read**, and a gate refuses a decision that does not
  ([D-206](docs/decisions/D-206.md), [#1448](https://github.com/Ajmalpshaik/Heron-AI/pull/1448)).
- **`heron-project.zip` carries CHANGELOG, LICENSE, NOTICE, DISCLAIMER and SECURITY**
  ([#1270](https://github.com/Ajmalpshaik/Heron-AI/pull/1270)).
- **The version is 0.4.0** in `Directory.Build.props`, the bridge client and
  `platform/heron-products.json` - whose `manifestVersion` is also the plugin's version.

### Still owed

- **Not signed.** No code-signing certificate yet; the Setup's name says `unsigned` ([D-173](docs/decisions/D-173.md), [D-190](docs/decisions/D-190.md)).
- **No published Setup's own build has been seen loading in a Revit.** v0.3.0's Setup was checked file
  by file and not installed into one (check OA13 in [Group OA](docs/needs-checking/group-oa.md)); the
  one Setup build seen loading is an earlier build of 2026-11-16, in Revit 2020 (OA5). The v0.4.0 release
  notes say what was run with its Setup. Heron's add-in, deployed from a build, ran in Revit 2020 and
  2024 for every proof above.
- **Revit 2021, 2022, 2023 and 2025 have never been run.** On 2026 and 2027 Heron is built and was
  installed by v0.2.0's Setup, with one tool proved on 2026 and none on 2027.
- **Ask to Delete ([D-197](docs/decisions/D-197.md)) is recorded as built, not yet run in Revit.**
- **The plugin:** never installed from GitHub or on Windows (Group RG); [D-212](docs/decisions/D-212.md)
  is Proposed; auto-update stays off until the owner answers it; and the plugin carries the same client
  id as the Setup's Claude Code entry, which [Q-100](docs/open-questions/tier-3.md) asks to make neutral
  (issue [#1488](https://github.com/Ajmalpshaik/Heron-AI/issues/1488)).

<details>
<summary>Every pull request merged between v0.3.0 and this release (150)</summary>

- [#1268](https://github.com/Ajmalpshaik/Heron-AI/pull/1268) 2026-11-22 - Rows for two findings from the v0.3.0 release
- [#1269](https://github.com/Ajmalpshaik/Heron-AI/pull/1269) 2026-11-22 - v0.3.0 verification: the Setup's build has still not loaded in a Revit (OA13)
- [#1270](https://github.com/Ajmalpshaik/Heron-AI/pull/1270) 2026-11-22 - heron-project.zip carries CHANGELOG, LICENSE, NOTICE, DISCLAIMER and SECURITY (5b-1988)
- [#1273](https://github.com/Ajmalpshaik/Heron-AI/pull/1273) 2026-11-23 - Folded pattern panel: tip point off a point's plane, Offset linked to Tip Depth (Group PQ)
- [#1274](https://github.com/Ajmalpshaik/Heron-AI/pull/1274) 2026-11-23 - PLACE_FAMILY_INSTANCES v8: proved on Revit 2020, signed
- [#1275](https://github.com/Ajmalpshaik/Heron-AI/pull/1275) 2026-11-23 - Prove and sign eight family and placement tools on Revit 2020
- [#1277](https://github.com/Ajmalpshaik/Heron-AI/pull/1277) 2026-11-23 - Ask to Delete: owner switch that stops Revit's Delete box and a DRAFT's Keep or Discard (D-197)
- [#1281](https://github.com/Ajmalpshaik/Heron-AI/pull/1281) 2026-11-23 - Rows 5b-1991 and 5b-1992: Keep boxes read as Discard, Delete box closed unanswered
- [#1284](https://github.com/Ajmalpshaik/Heron-AI/pull/1284) 2026-11-23 - Row 5b-1993: command-line release frees this conversation's model holds
- [#1286](https://github.com/Ajmalpshaik/Heron-AI/pull/1286) 2026-11-23 - LOAD_FAMILY v4: compare project materials by element id, not name (row 5b-1995)
- [#1287](https://github.com/Ajmalpshaik/Heron-AI/pull/1287) 2026-11-23 - DELETE_ELEMENTS v3: a kept delete names what went, read before it went (row 5b-1996)
- [#1288](https://github.com/Ajmalpshaik/Heron-AI/pull/1288) 2026-11-23 - Row 5b-1994: a quoted value in a name=value; list keeps its semicolon
- [#1292](https://github.com/Ajmalpshaik/Heron-AI/pull/1292) 2026-11-23 - ARRAY_FAMILY_FORMS v6: refuse a form already in an array or group, instead of throwing
- [#1293](https://github.com/Ajmalpshaik/Heron-AI/pull/1293) 2026-11-23 - Replace-family method and SELECT_BY_PARAMETER_VALUE card: name at least one category (row 5b-1997)
- [#1294](https://github.com/Ajmalpshaik/Heron-AI/pull/1294) 2026-11-23 - "Unsaved" right after a save is Revit's flag, not Heron's: the refusal now names the file's time (row 5b-1999, Group PV)
- [#1298](https://github.com/Ajmalpshaik/Heron-AI/pull/1298) 2026-11-23 - Give EXTRUDE_BETWEEN_PLANES's box id, read SET_FAMILY_FORMULA's Integer and Yes/No values back
- [#1299](https://github.com/Ajmalpshaik/Heron-AI/pull/1299) 2026-11-23 - [S3] Tooling tidy-ups and docstrings
- [#1301](https://github.com/Ajmalpshaik/Heron-AI/pull/1301) 2026-11-24 - Row 5b-2002: ARRAY_FAMILY_FORMS said PROVEN over unproven version 6 (fixed on main by #1302)
- [#1302](https://github.com/Ajmalpshaik/Heron-AI/pull/1302) 2026-11-23 - [S3] ARRAY_FAMILY_FORMS v6 back to DRAFT - main's check-routing red
- [#1304](https://github.com/Ajmalpshaik/Heron-AI/pull/1304) 2026-11-23 - [S1] Batch-prove and job-generator fixes
- [#1309](https://github.com/Ajmalpshaik/Heron-AI/pull/1309) 2026-11-23 - [S4] Checklist rows and negatives that cannot run
- [#1310](https://github.com/Ajmalpshaik/Heron-AI/pull/1310) 2026-11-24 - Row 5b-1991, part: only a pressed Discard is called the modeller's choice
- [#1313](https://github.com/Ajmalpshaik/Heron-AI/pull/1313) 2026-11-23 - [S2] Routing misses
- [#1314](https://github.com/Ajmalpshaik/Heron-AI/pull/1314) 2026-11-23 - [S6] Cloud-doable rows from the umbrella fix issues
- [#1315](https://github.com/Ajmalpshaik/Heron-AI/pull/1315) 2026-11-23 - [S5] C# refusals: divide-surface pattern, pipe segment sizes
- [#1317](https://github.com/Ajmalpshaik/Heron-AI/pull/1317) 2026-11-23 - [S7] Carried-value request mark (row 5b-1743)
- [#1318](https://github.com/Ajmalpshaik/Heron-AI/pull/1318) 2026-11-24 - Row 5b-1996: link row 5b-1990, which is on main now
- [#1319](https://github.com/Ajmalpshaik/Heron-AI/pull/1319) 2026-11-24 - ARRAY_FAMILY_FORMS v6: say version 5 was PROVEN, now that #1275 is on main (wording only)
- [#1321](https://github.com/Ajmalpshaik/Heron-AI/pull/1321) 2026-11-24 - [S9] Facade tools (WN-11)
- [#1324](https://github.com/Ajmalpshaik/Heron-AI/pull/1324) 2026-11-24 - Prove and sign EXTRUDE_BETWEEN_PLANES v2, SET_FAMILY_FORMULA v2, ARRAY_FAMILY_FORMS v6 on Revit 2020
- [#1326](https://github.com/Ajmalpshaik/Heron-AI/pull/1326) 2026-11-24 - SET_FAMILY_FORMULA v3: Revit's formula refusal comes back as refused, not thrown
- [#1329](https://github.com/Ajmalpshaik/Heron-AI/pull/1329) 2026-11-24 - CHANGE_ELEMENT_TYPE v3: every refused element says why (row 5b-2011)
- [#1331](https://github.com/Ajmalpshaik/Heron-AI/pull/1331) 2026-11-24 - [S10] Read card: walls attached to a roof
- [#1334](https://github.com/Ajmalpshaik/Heron-AI/pull/1334) 2026-11-24 - LINK_FAMILY_PARAMETER v7: accept a plain element id in forms
- [#1335](https://github.com/Ajmalpshaik/Heron-AI/pull/1335) 2026-11-24 - Prove and sign COPY_VIEW_FILTERS v3 on Revit 2020
- [#1340](https://github.com/Ajmalpshaik/Heron-AI/pull/1340) 2026-11-24 - Rows 5b-2015/2016/2017: a sheet by its number, a doubled parameter by its second name, a refused value never thrown
- [#1341](https://github.com/Ajmalpshaik/Heron-AI/pull/1341) 2026-11-24 - Row 5b-2002: version 6 is proved by #1324; the row is FIXED
- [#1347](https://github.com/Ajmalpshaik/Heron-AI/pull/1347) 2026-11-24 - [S11] WN-7 batch 1: dropped-count markers
- [#1348](https://github.com/Ajmalpshaik/Heron-AI/pull/1348) 2026-11-24 - Rows 5b-2018 to 5b-2022: five findings from the Tower 171 sessions, each with its issue; 5b-1484 seen again
- [#1350](https://github.com/Ajmalpshaik/Heron-AI/pull/1350) 2026-11-24 - [S12] Curtain wall type report reads Automatically Embed; embed write lands
- [#1352](https://github.com/Ajmalpshaik/Heron-AI/pull/1352) 2026-11-24 - Docs clean-up: one-page HANDOVER, one research note, finished archive rows removed
- [#1354](https://github.com/Ajmalpshaik/Heron-AI/pull/1354) 2026-11-24 - Job files: ten STALE cards re-run on Revit 2024 (2026-11-24) - five wait for your signature
- [#1355](https://github.com/Ajmalpshaik/Heron-AI/pull/1355) 2026-11-24 - [S13] Retire the agent-build-order work note (#1225)
- [#1358](https://github.com/Ajmalpshaik/Heron-AI/pull/1358) 2026-11-24 - Row 5b-2024: temporary HIDE in the active view (Revit's HH), and a form's long id
- [#1359](https://github.com/Ajmalpshaik/Heron-AI/pull/1359) 2026-11-26 - Rows 5b-2025/2026: move-annotation's stale selection and model elements (issues #933, #917)
- [#1361](https://github.com/Ajmalpshaik/Heron-AI/pull/1361) 2026-11-24 - Prove and sign LINK_FAMILY_PARAMETER v7 (Revit 2020)
- [#1362](https://github.com/Ajmalpshaik/Heron-AI/pull/1362) 2026-11-26 - Row 5b-2027: Level read and Level export disagree on the same elements (#1360)
- [#1364](https://github.com/Ajmalpshaik/Heron-AI/pull/1364) 2026-11-24 - [S14] Duct offset and roof reach: decided and routed
- [#1367](https://github.com/Ajmalpshaik/Heron-AI/pull/1367) 2026-11-24 - [S16] Curtain system on chosen mass faces, never doubled
- [#1368](https://github.com/Ajmalpshaik/Heron-AI/pull/1368) 2026-11-24 - Retire 78 agents nothing in Heron called, and remove their code (D-198)
- [#1369](https://github.com/Ajmalpshaik/Heron-AI/pull/1369) 2026-11-24 - [S15] Changes switch cannot be missed; loft names why it failed
- [#1374](https://github.com/Ajmalpshaik/Heron-AI/pull/1374) 2026-11-24 - Retire 14 more idle agents and remove their code (D-199)
- [#1375](https://github.com/Ajmalpshaik/Heron-AI/pull/1375) 2026-11-24 - Rows 5b-2029 and 5b-2030: Number of Poles written in family types; Shared needs a group
- [#1383](https://github.com/Ajmalpshaik/Heron-AI/pull/1383) 2026-11-24 - [S11] WN-7 batch 2: dropped-count markers
- [#1384](https://github.com/Ajmalpshaik/Heron-AI/pull/1384) 2026-11-24 - Three family tools fixed after an AHU family build on Revit 2020 (rows 5b-2031 to 5b-2034)
- [#1385](https://github.com/Ajmalpshaik/Heron-AI/pull/1385) 2026-11-26 - Night 2026-11-24: cards proved on Revit 2024 and signed on the owner's word
- [#1386](https://github.com/Ajmalpshaik/Heron-AI/pull/1386) 2026-11-24 - [S1] Retire idle modules nothing calls (D-200)
- [#1389](https://github.com/Ajmalpshaik/Heron-AI/pull/1389) 2026-11-24 - [S3] Split heron_mcp_server.py into topic modules
- [#1391](https://github.com/Ajmalpshaik/Heron-AI/pull/1391) 2026-11-26 - SET_FAMILY_FORMULA v4: formulaSet count so the set path can be signed
- [#1392](https://github.com/Ajmalpshaik/Heron-AI/pull/1392) 2026-11-26 - Row 5b-2037: ASSIGN_LOCATION_DATA success summary moves from refused to findings
- [#1395](https://github.com/Ajmalpshaik/Heron-AI/pull/1395) 2026-11-24 - [S4] new-agent refuses retired and deferred rows; record typed-path suites
- [#1396](https://github.com/Ajmalpshaik/Heron-AI/pull/1396) 2026-11-24 - [S2] Shorten DECISIONS.md and NEEDS-CHECKING.md to index pages
- [#1397](https://github.com/Ajmalpshaik/Heron-AI/pull/1397) 2026-11-24 - Session note for 2026-11-24: docs cut and idle agents retired
- [#1398](https://github.com/Ajmalpshaik/Heron-AI/pull/1398) 2026-11-26 - Add a scan-to-bim method: link a point cloud, read it in sections and slices, build to it
- [#1400](https://github.com/Ajmalpshaik/Heron-AI/pull/1400) 2026-11-26 - PROPOSE_LEVELS_FROM_POINT_CLOUD: candidate levels from a linked point cloud (DRAFT, NOT RUN in Revit)
- [#1406](https://github.com/Ajmalpshaik/Heron-AI/pull/1406) 2026-11-26 - heron_validate.py prints safely on a cp1252 console (row 5b-2040)
- [#1407](https://github.com/Ajmalpshaik/Heron-AI/pull/1407) 2026-11-26 - ASSIGN_LOCATION_DATA back to DRAFT: version 4 code, version 3 proof
- [#1408](https://github.com/Ajmalpshaik/Heron-AI/pull/1408) 2026-11-26 - [S5] Suites read the server through server_text() (#1394)
- [#1409](https://github.com/Ajmalpshaik/Heron-AI/pull/1409) 2026-11-26 - Group ON: owed check ON12 for ASSIGN_LOCATION_DATA version 4
- [#1411](https://github.com/Ajmalpshaik/Heron-AI/pull/1411) 2026-11-26 - [S1] Remove the cross-encoder re-ranker, keep model2vec
- [#1414](https://github.com/Ajmalpshaik/Heron-AI/pull/1414) 2026-11-26 - Row 5b-2035: SELECT_BY_MATERIAL and SET_ELEMENT_MATERIAL name LINK_FAMILY_PARAMETER
- [#1417](https://github.com/Ajmalpshaik/Heron-AI/pull/1417) 2026-11-26 - [S8] Remove resign-machine-proofs; fold archive-handover's live helpers into archive-fragment-issues
- [#1418](https://github.com/Ajmalpshaik/Heron-AI/pull/1418) 2026-11-26 - CREATE_LINE_STYLE: colour, weight and patternName may be left out (row 5b-2047)
- [#1419](https://github.com/Ajmalpshaik/Heron-AI/pull/1419) 2026-11-26 - MOVE_ELEMENTS v4: move a family's own forms, and route move requests to it (rows 5b-2046, 5b-2048)
- [#1420](https://github.com/Ajmalpshaik/Heron-AI/pull/1420) 2026-11-26 - [W1-A] Close out fixes already done on main
- [#1421](https://github.com/Ajmalpshaik/Heron-AI/pull/1421) 2026-11-26 - Command lines print safely on a cp1252 console (#1402-#1405); 14 code-fixed rows marked FIXED
- [#1423](https://github.com/Ajmalpshaik/Heron-AI/pull/1423) 2026-11-26 - [W1-B] Three cards' negatives can come back empty (#1242)
- [#1424](https://github.com/Ajmalpshaik/Heron-AI/pull/1424) 2026-11-26 - [S3] Card wording so more questions reach the right tool
- [#1425](https://github.com/Ajmalpshaik/Heron-AI/pull/1425) 2026-11-26 - [S4] README: modellers install with Setup, the repository is for developers
- [#1426](https://github.com/Ajmalpshaik/Heron-AI/pull/1426) 2026-11-26 - [S5] Owed routing checks ask for the model, not the removed re-ranker (row 5b-2045)
- [#1429](https://github.com/Ajmalpshaik/Heron-AI/pull/1429) 2026-11-26 - [F3] The dependency report counts dimensions in other views (#1278)
- [#1430](https://github.com/Ajmalpshaik/Heron-AI/pull/1430) 2026-11-26 - Curtain report reads curtain systems face by face (row 5b-2028, #1365) - DRAFT, Group QU owed
- [#1431](https://github.com/Ajmalpshaik/Heron-AI/pull/1431) 2026-11-26 - Revit 2020 runs 2026-11-26: six tools signed PROVEN, groups PT/PX/PY/QP/QI written up, 2 defects
- [#1433](https://github.com/Ajmalpshaik/Heron-AI/pull/1433) 2026-11-26 - Delete box announced on a dry run; a box that closed by itself says TIMED OUT (#1280)
- [#1436](https://github.com/Ajmalpshaik/Heron-AI/pull/1436) 2026-11-26 - set-family-type-values v7: a quoted text value keeps its spaces (row 5b-2050, #1285)
- [#1437](https://github.com/Ajmalpshaik/Heron-AI/pull/1437) 2026-11-26 - ADD_FAMILY_CONNECTOR v9: a port that will not fit is refused, not thrown (row 5b-2051)
- [#1438](https://github.com/Ajmalpshaik/Heron-AI/pull/1438) 2026-11-26 - Owner's answer on #954: six question rows closed as covered by D-128
- [#1439](https://github.com/Ajmalpshaik/Heron-AI/pull/1439) 2026-11-26 - Owner's answers 2026-11-26: View 1, sheet copies, two proof questions (D-204)
- [#1441](https://github.com/Ajmalpshaik/Heron-AI/pull/1441) 2026-11-26 - [S7b] A question's near-tie goes to the read tool - no safe margin, nothing built (D-209 rejected)
- [#1442](https://github.com/Ajmalpshaik/Heron-AI/pull/1442) 2026-11-26 - DELETE_ELEMENTS v4: a count the yes named is checked before anything goes (#1278)
- [#1446](https://github.com/Ajmalpshaik/Heron-AI/pull/1446) 2026-11-26 - [S2] Tool titles and read/write hints on every Heron tool
- [#1447](https://github.com/Ajmalpshaik/Heron-AI/pull/1447) 2026-11-26 - [S7a] Short-form expansion measured: no gain, nothing built
- [#1448](https://github.com/Ajmalpshaik/Heron-AI/pull/1448) 2026-11-26 - D-206: an owner's yes links where it can be read, and a CI gate refuses one that does not (#1262 items 2-3, row 5b-1986)
- [#1449](https://github.com/Ajmalpshaik/Heron-AI/pull/1449) 2026-11-26 - [S6] Remove model2vec: one lexical search for every modeller
- [#1450](https://github.com/Ajmalpshaik/Heron-AI/pull/1450) 2026-11-26 - Revit 2020 runs 2026-11-26 (batch 2): groups QS, QE, PJ; row 5b-2054 (2 drafts to sign)
- [#1451](https://github.com/Ajmalpshaik/Heron-AI/pull/1451) 2026-11-26 - CREATE_FLOOR v4 and CREATE_EXTRUSION_ROOF v2 back to DRAFT - owner's "Re-run, then sign" (row 5b-1967)
- [#1454](https://github.com/Ajmalpshaik/Heron-AI/pull/1454) 2026-11-26 - [H4] Two measuring cards take two elements: selected, or two ids typed (row 5b-2006, #1308)
- [#1455](https://github.com/Ajmalpshaik/Heron-AI/pull/1455) 2026-11-26 - Row 5b-2014 closed: the re-ranked backend is gone, and lexical and model answer with a read (#1333)
- [#1456](https://github.com/Ajmalpshaik/Heron-AI/pull/1456) 2026-11-26 - [H5] One clearance tool, every pipe through a sleeve, openings round insulation (#1088 MEP half)
- [#1458](https://github.com/Ajmalpshaik/Heron-AI/pull/1458) 2026-11-26 - [H6] D-207 name rules: family name patterns are * wildcards; grids and levels skip a taken name (row 5b-1879, #1088)
- [#1459](https://github.com/Ajmalpshaik/Heron-AI/pull/1459) 2026-11-26 - [S7c] Search index tuned by measurement (stemming, field weights)
- [#1464](https://github.com/Ajmalpshaik/Heron-AI/pull/1464) 2026-11-26 - [H1] Remove the usage counter on the owner's word (D-205, supersedes D-191)
- [#1465](https://github.com/Ajmalpshaik/Heron-AI/pull/1465) 2026-11-26 - [H6] One datum tool: CHECK_DATUMS_AGAINST_LINK merged into REPORT_LEVEL_ELEVATIONS v7, copy-monitored datums (row 5b-1878 (C), #1088) - stacked on #1458
- [#1467](https://github.com/Ajmalpshaik/Heron-AI/pull/1467) 2026-11-26 - Session note 2026-11-26: owner decisions by quiz, six helpers
- [#1468](https://github.com/Ajmalpshaik/Heron-AI/pull/1468) 2026-11-26 - No office's name built into Heron: neutral examples, no default prefix (row 5b-2062)
- [#1470](https://github.com/Ajmalpshaik/Heron-AI/pull/1470) 2026-11-26 - DELETE_ELEMENTS v5: the count stop is refused, not thrown (row 5b-2060)
- [#1471](https://github.com/Ajmalpshaik/Heron-AI/pull/1471) 2026-11-26 - [S7d] Card identity, purpose and domain audited for finding
- [#1472](https://github.com/Ajmalpshaik/Heron-AI/pull/1472) 2026-11-26 - [H7] CREATE_SHEETS v6: the copy job takes a bad copy back (row 5b-1935, #1156)
- [#1475](https://github.com/Ajmalpshaik/Heron-AI/pull/1475) 2026-11-26 - Record: check-gaps exit-3 label after D-203; confidence floor question after model2vec removal
- [#1481](https://github.com/Ajmalpshaik/Heron-AI/pull/1481) 2026-11-27 - Night 2026-11-26 Revit 2020: 46 cards signed and PROVEN, job files, eleven defect rows (5b-2065 to 5b-2075)
- [#1485](https://github.com/Ajmalpshaik/Heron-AI/pull/1485) 2026-11-27 - Four reports can now read empty, so their negative leg can be shown (#1477, #1478, #1480)
- [#1486](https://github.com/Ajmalpshaik/Heron-AI/pull/1486) 2026-11-27 - SAVE_DOCUMENT: saveAsPath and documentPath may be left out (row 5b-2065)
- [#1487](https://github.com/Ajmalpshaik/Heron-AI/pull/1487) 2026-11-27 - MOVE_ELEMENTS v5: refuse a zero offset instead of counting it as moved (row 5b-2069)
- [#1489](https://github.com/Ajmalpshaik/Heron-AI/pull/1489) 2026-11-28 - P1: privacy page for office IT, three example requests, by-hand install points at the lock
- [#1490](https://github.com/Ajmalpshaik/Heron-AI/pull/1490) 2026-11-28 - P2: standards copyright check - figures cited, no standard's text reproduced
- [#1491](https://github.com/Ajmalpshaik/Heron-AI/pull/1491) 2026-11-28 - P3 design: Heron's chat side as a versioned Claude Code plugin (for the owner's yes)
- [#1495](https://github.com/Ajmalpshaik/Heron-AI/pull/1495) 2026-11-28 - [S4] Family method: SAVE_DOCUMENT is PROVEN
- [#1496](https://github.com/Ajmalpshaik/Heron-AI/pull/1496) 2026-11-28 - Record the 2026-11-28 tool-finding test: 11 routing misses, 3 small defects, and its sentence set
- [#1500](https://github.com/Ajmalpshaik/Heron-AI/pull/1500) 2026-11-28 - Every chat's rules fit what the host delivers: host.chat under Claude Code's 4,096-character cap (row 5b-2080)
- [#1501](https://github.com/Ajmalpshaik/Heron-AI/pull/1501) 2026-11-28 - [S2] Host cleans the modeller's words before lookup
- [#1502](https://github.com/Ajmalpshaik/Heron-AI/pull/1502) 2026-11-28 - [S3] Card wording for the 2026-11-28 modeller misses
- [#1503](https://github.com/Ajmalpshaik/Heron-AI/pull/1503) 2026-11-28 - [S5] Family method on the owner's standard, a tool on every step
- [#1507](https://github.com/Ajmalpshaik/Heron-AI/pull/1507) 2026-11-28 - P4: Heron's chat side built as a Claude Code plugin folder (nothing published)
- [#1508](https://github.com/Ajmalpshaik/Heron-AI/pull/1508) 2026-11-28 - [S6] heron_method serves a long method one stage at a time
- [#1509](https://github.com/Ajmalpshaik/Heron-AI/pull/1509) 2026-11-28 - heron-ready checks Claude Code is 2.1.296 or later, which gives a chat all of Heron's rules (row 5b-2081)
- [#1517](https://github.com/Ajmalpshaik/Heron-AI/pull/1517) 2026-11-28 - [S7] Record the 2026-11-28 leftover findings and close the fixed rows
- [#1518](https://github.com/Ajmalpshaik/Heron-AI/pull/1518) 2026-11-28 - Q-100: the plugin template's .mcp.json changes with the client id
- [#1519](https://github.com/Ajmalpshaik/Heron-AI/pull/1519) 2026-11-28 - P5: Article 9 in plain words, and every chat gets the modeller's scope (D-211, Proposed)
- [#1520](https://github.com/Ajmalpshaik/Heron-AI/pull/1520) 2026-11-28 - P7: Heron's job methods as plugin skills (generated, one source)
- [#1522](https://github.com/Ajmalpshaik/Heron-AI/pull/1522) 2026-11-28 - P6: slash commands for common jobs (MCP prompts)
- [#1524](https://github.com/Ajmalpshaik/Heron-AI/pull/1524) 2026-11-28 - Articles 9 and 12c in Revit words, D-211 accepted: Ask to Keep is in Heron's Settings, and 12c loses its code word
- [#1525](https://github.com/Ajmalpshaik/Heron-AI/pull/1525) 2026-11-28 - Plugin follow-up: D-210 accepted, installed-Heron answers corrected (rows 5b-2084, 5b-2091)
- [#1527](https://github.com/Ajmalpshaik/Heron-AI/pull/1527) 2026-11-28 - P8: Heron's plugin published from a plugin-release branch (nothing released yet)
- [#1528](https://github.com/Ajmalpshaik/Heron-AI/pull/1528) 2026-11-28 - [A1] Cross-drive relpath in batch-prove, and three stale card texts
- [#1529](https://github.com/Ajmalpshaik/Heron-AI/pull/1529) 2026-11-28 - [A3] Docs and hand-backs say a long method comes summary-first
- [#1530](https://github.com/Ajmalpshaik/Heron-AI/pull/1530) 2026-11-28 - A session brings the main Heron folder up to date itself, after its checks (D-213, Proposed)
- [#1532](https://github.com/Ajmalpshaik/Heron-AI/pull/1532) 2026-11-28 - P7 follow-up: a staged job's skill asks for its summary, then each stage
- [#1533](https://github.com/Ajmalpshaik/Heron-AI/pull/1533) 2026-11-28 - [A2] A method is offered only for requests it fits; family method needs complete
- [#1534](https://github.com/Ajmalpshaik/Heron-AI/pull/1534) 2026-11-28 - P6 follow-up: the prompts seen in a headless Claude Code, and the plan note
- [#1535](https://github.com/Ajmalpshaik/Heron-AI/pull/1535) 2026-11-28 - [S8a] Family methods on the owner's standard (hosted, door/window, lighting, line-based, MEP fitting, structural, replace)
- [#1536](https://github.com/Ajmalpshaik/Heron-AI/pull/1536) 2026-11-28 - [S8b] Family methods on the owner's standard (adaptive, detail, mass, pattern-based, profile, tag)
- [#1537](https://github.com/Ajmalpshaik/Heron-AI/pull/1537) 2026-11-28 - [S9] MEP job methods on the owner's standard
- [#1538](https://github.com/Ajmalpshaik/Heron-AI/pull/1538) 2026-11-28 - [S11] Building and model-setup job methods on the owner's standard
- [#1539](https://github.com/Ajmalpshaik/Heron-AI/pull/1539) 2026-11-28 - [S10] Drawing and view job methods on the owner's standard
- [#1540](https://github.com/Ajmalpshaik/Heron-AI/pull/1540) 2026-11-28 - [S12] Model health and data job methods on the owner's standard
- [#1541](https://github.com/Ajmalpshaik/Heron-AI/pull/1541) 2026-11-28 - [F1] Final sweep of 2026-11-28: hidden note rules, stale card headers, proofreading
- [#1552](https://github.com/Ajmalpshaik/Heron-AI/pull/1552) 2026-11-28 - [R1] Record the last findings of 2026-11-28
- [#1565](https://github.com/Ajmalpshaik/Heron-AI/pull/1565) 2026-12-01 - Record audit findings 5b-2100 to 5b-2108 (#1556 to #1564)
- [#1569](https://github.com/Ajmalpshaik/Heron-AI/pull/1569) 2026-12-01 - [5b-2109] Connector roles: primary and links may be left out, and the sweep for that shape
- [#1554](https://github.com/Ajmalpshaik/Heron-AI/pull/1554) 2026-12-01 - Family creation: the owner's plane and connector rules; connectors on a form's own face

</details>

---

## v0.3.0 - 2026-11-22

**The release that tells a modeller what Heron can do and how to install it, after a week of field
reports fixed.** 119 pull requests were merged between the v0.2.0 tag and this release's own pull
request - every one is listed at the end of this section.

### New for a modeller

- **The [Revit tool catalogue](docs/guide/revit-tool-catalogue.md)** - every live tool, by job: what it
  does, how you reach it, what to select and say, what you get, and the Revit releases it is built for
  and proved on. Written by `tools/generate-tool-catalogue.py` from the tool cards and the ribbon code,
  so nothing on it is typed by a person, and a test fails when it falls behind the cards.
- **[Installing Heron](docs/guide/install.md)** - the install from download to first request, which
  Revit releases were actually run, turning on changes, troubleshooting, updating and removing.
- **The README is a landing page** with short guide pages ([#1092](https://github.com/Ajmalpshaik/Heron-AI/pull/1092)),
  and an Install section for modellers now the "please do not install" notice is gone
  ([D-190](docs/decisions/D-190.md), [#1132](https://github.com/Ajmalpshaik/Heron-AI/pull/1132)).
- **New tools, all DRAFT until proved:** extend a roof to meet another roof
  ([#1147](https://github.com/Ajmalpshaik/Heron-AI/pull/1147), [#1168](https://github.com/Ajmalpshaik/Heron-AI/pull/1168)),
  report roof slopes ([#1192](https://github.com/Ajmalpshaik/Heron-AI/pull/1192)), move a view filter up
  or down its list ([#1027](https://github.com/Ajmalpshaik/Heron-AI/pull/1027)), and check levels and
  grids against a linked model. **Shape wall tops to the roof** is new and proved
  ([#890](https://github.com/Ajmalpshaik/Heron-AI/pull/890)).
- **"Make sheets" and "make sheets from a spreadsheet" are one tool**, CREATE_SHEETS v4
  ([D-193](docs/DECISIONS.md), [#1157](https://github.com/Ajmalpshaik/Heron-AI/pull/1157)).
- **Location data** - a room's or space's name and number into two parameters, with linked rooms when
  asked: ASSIGN_LOCATION_DATA v3, DRAFT ([#1050](https://github.com/Ajmalpshaik/Heron-AI/pull/1050)).

### Fixed from field reports

- **Tools repaired after the owner's reports** from real jobs: tags, moves and schedules
  ([#887](https://github.com/Ajmalpshaik/Heron-AI/pull/887)); parameters, placement and types
  ([#889](https://github.com/Ajmalpshaik/Heron-AI/pull/889)); roofs, wall tops and deleting
  ([#890](https://github.com/Ajmalpshaik/Heron-AI/pull/890)); MEP, view, filter and picture tools
  ([#1107](https://github.com/Ajmalpshaik/Heron-AI/pull/1107)); 21 model tools
  ([#1101](https://github.com/Ajmalpshaik/Heron-AI/pull/1101)); family-editor tools and connector faces
  ([#1108](https://github.com/Ajmalpshaik/Heron-AI/pull/1108), [#1236](https://github.com/Ajmalpshaik/Heron-AI/pull/1236));
  view filters read from the view template ([#1133](https://github.com/Ajmalpshaik/Heron-AI/pull/1133));
  flex duct and camera framing ([#1134](https://github.com/Ajmalpshaik/Heron-AI/pull/1134)); a ceiling
  sprinkler's level ([#1173](https://github.com/Ajmalpshaik/Heron-AI/pull/1173)).
- **A fixed tool goes back to DRAFT until it is proved again**, because a proof is about the code it was
  taken on (D-30). So this release has **fewer** usable tools than v0.2.0, not more: 65 cards went from
  PROVEN back to DRAFT with their fixes, and 23 were proved and signed on Revit 2024
  ([#1016](https://github.com/Ajmalpshaik/Heron-AI/pull/1016), [#1178](https://github.com/Ajmalpshaik/Heron-AI/pull/1178), [#1186](https://github.com/Ajmalpshaik/Heron-AI/pull/1186)).
  At this tag: **482 PROVEN, 129 DRAFT, 135 retired** (v0.2.0: 524, 83, 134).
- **Asking in your own words reaches the right tool more often** - plain questions no longer land on a
  tool that writes, and many requests that missed now reach their tool
  ([#1140](https://github.com/Ajmalpshaik/Heron-AI/pull/1140), [#1183](https://github.com/Ajmalpshaik/Heron-AI/pull/1183),
  [#1190](https://github.com/Ajmalpshaik/Heron-AI/pull/1190), [#1199](https://github.com/Ajmalpshaik/Heron-AI/pull/1199),
  [#1258](https://github.com/Ajmalpshaik/Heron-AI/pull/1258) and others below).

### Safer and clearer in Revit

- **Every answer ends with one outcome word**, so a chat cannot report a refusal as a success
  ([#1064](https://github.com/Ajmalpshaik/Heron-AI/pull/1064), [#1109](https://github.com/Ajmalpshaik/Heron-AI/pull/1109), [#1181](https://github.com/Ajmalpshaik/Heron-AI/pull/1181)).
- **A refusal says whether the rollback held**; a read that would commit a change is refused; a stopped
  Admin or Publish job says its outside work stands ([#1105](https://github.com/Ajmalpshaik/Heron-AI/pull/1105), [#1182](https://github.com/Ajmalpshaik/Heron-AI/pull/1182), [#1211](https://github.com/Ajmalpshaik/Heron-AI/pull/1211)).
- **The bridge keeps listening, and two open models with the same title are told apart**
  ([#1146](https://github.com/Ajmalpshaik/Heron-AI/pull/1146)).
- **A tool is skipped on a Revit release it does not claim** ([#1195](https://github.com/Ajmalpshaik/Heron-AI/pull/1195)),
  and **a tool held at DRAFT on purpose is refused as held, with its reason** ([#1255](https://github.com/Ajmalpshaik/Heron-AI/pull/1255)).
- **A write's read-back says "asked, did not change"** for elements Revit left as they were
  ([#1238](https://github.com/Ajmalpshaik/Heron-AI/pull/1238)).

### Under the hood

- **Search compares vectors in plain Python; `sqlite-vec` is removed** ([D-194](docs/DECISIONS.md), [#1189](https://github.com/Ajmalpshaik/Heron-AI/pull/1189)).
- **`opentelemetry-api` 1.44.0 -> 1.45.2** in the lock, for two security advisories ([#897](https://github.com/Ajmalpshaik/Heron-AI/pull/897)).
- **Every new finding becomes a GitHub issue at once** ([D-187](docs/DECISIONS.md), [#1097](https://github.com/Ajmalpshaik/Heron-AI/pull/1097)),
  and the defect and check registers were moved to issues and archived ([#961](https://github.com/Ajmalpshaik/Heron-AI/pull/961), [#1017](https://github.com/Ajmalpshaik/Heron-AI/pull/1017), [#1020](https://github.com/Ajmalpshaik/Heron-AI/pull/1020), [#1232](https://github.com/Ajmalpshaik/Heron-AI/pull/1232)).
- **CI builds the bridge test host and runs the MCP suites on the pinned lock** ([#1229](https://github.com/Ajmalpshaik/Heron-AI/pull/1229)).
- **The version is 0.3.0** in `Directory.Build.props`, the bridge client and `platform/heron-products.json`.

### Still owed

- **Not signed.** No code-signing certificate yet; the Setup's name says `unsigned` ([D-173](docs/decisions/D-173.md), [D-190](docs/decisions/D-190.md)).
- **The v0.3.0 Setup itself** - the release notes say what was run with it and what was not.
- **Revit 2021, 2022, 2023 and 2025 have never been run.** On 2026 and 2027 Heron is built and was
  installed by v0.2.0's Setup, with next to no tool proved on them; Revit loading a Setup's own build is
  still to be checked.

<details>
<summary>Every pull request merged between v0.2.0 and this release (119)</summary>

- [#871](https://github.com/Ajmalpshaik/Heron-AI/pull/871) 2026-11-17 - Register cleanup, fragment-issue fixes, the owner's decisions recorded, and every decided item built
- [#886](https://github.com/Ajmalpshaik/Heron-AI/pull/886) 2026-11-16 - Repair rows 5b-1750, 5b-1710, 5b-1711: family in front read back, a region of a plan, a store warning that names what to do
- [#887](https://github.com/Ajmalpshaik/Heron-AI/pull/887) 2026-11-16 - Field reports #853/#854: tags, move and schedules repaired - six cards back to DRAFT, Group OC to prove them
- [#889](https://github.com/Ajmalpshaik/Heron-AI/pull/889) 2026-11-16 - Field report #853: parameters, placement and types - rows 5b-1703 to 5b-1708, five cards back to DRAFT, Group OB
- [#890](https://github.com/Ajmalpshaik/Heron-AI/pull/890) 2026-11-16 - Field reports #852-#854: slope chosen roof edges, wall tops shaped to the roof, column top level, walls a delete detaches - Group OE (DO NOT MERGE until proven)
- [#895](https://github.com/Ajmalpshaik/Heron-AI/pull/895) 2026-11-16 - Rows 5b-1739, 5b-1740 and 5b-1821: circuit-naming asks when two parameters share a word, need notes below a name are served, run records say the door's word
- [#897](https://github.com/Ajmalpshaik/Heron-AI/pull/897) 2026-11-16 - opentelemetry-api 1.44.0 -> 1.45.2 in requirements-lock.txt, for Dependabot alerts 1 and 2 (GHSA-xcq7-p3pf-p88h, GHSA-mf5v-w3w3-f6cg)
- [#961](https://github.com/Ajmalpshaik/Heron-AI/pull/961) 2026-11-16 - Open defect rows moved to 63 GitHub issues (#898-#960), finished rows closed
- [#1010](https://github.com/Ajmalpshaik/Heron-AI/pull/1010) 2026-11-18 - Research note 51 and its build order: QA reports, office checklists, Group Policy, provenance; D-177 to D-180
- [#1016](https://github.com/Ajmalpshaik/Heron-AI/pull/1016) 2026-11-17 - Night 2026-11-16/17 on Revit 2024: Group OI - 21 DRAFT cards proved and signed by Ajmal PS, rows 5b-1841..1843
- [#1017](https://github.com/Ajmalpshaik/Heron-AI/pull/1017) 2026-11-16 - Questions, NEEDS-CHECKING groups and work-note items tracked as GitHub issues (#962-#1015)
- [#1018](https://github.com/Ajmalpshaik/Heron-AI/pull/1018) 2026-11-16 - Archive tools: NEEDS-CHECKING layout no longer crashes (5b-1583, 5b-1752); moved rows can be archived
- [#1019](https://github.com/Ajmalpshaik/Heron-AI/pull/1019) 2026-11-17 - Sitting 2026-11-16/17: Groups OF, OB, EO, NV on Revit 2024 - 6 PASS, 2 NEEDS REVIEW, the rest NOT RUN with why, row 5b-1844 (records only)
- [#1020](https://github.com/Ajmalpshaik/Heron-AI/pull/1020) 2026-11-17 - Archive: 509 finished or GitHub-tracked defect rows and 169 struck checks moved out of the two big registers
- [#1021](https://github.com/Ajmalpshaik/Heron-AI/pull/1021) 2026-11-19 - refit-room-elevations v2: find the elevation marker's room through a floor plan (row 5b-1859, repairs 5b-1843)
- [#1022](https://github.com/Ajmalpshaik/Heron-AI/pull/1022) 2026-11-19 - Row 5b-1847: plain "add a wall" sentences reach CREATE_WALL - repairs row 5b-1844
- [#1023](https://github.com/Ajmalpshaik/Heron-AI/pull/1023) 2026-11-19 - Reference planes on a coloured subcategory: widen CREATE_LINE_STYLE and SET_FAMILY_PLANE_REFERENCE (both DRAFT)
- [#1024](https://github.com/Ajmalpshaik/Heron-AI/pull/1024) 2026-11-19 - Row 5b-1850: FRAME_ELEMENTS_IN_CAMERA measures the eye from the lowest level, not the busiest
- [#1025](https://github.com/Ajmalpshaik/Heron-AI/pull/1025) 2026-11-19 - Row 5b-1851: an unasked save when ACTIVATE_DOCUMENT switches - v3 reads it back
- [#1026](https://github.com/Ajmalpshaik/Heron-AI/pull/1026) 2026-11-19 - D-166 is built, not yet run in Revit: its Owed section and the D-19, D-106, D-150 lines say so
- [#1027](https://github.com/Ajmalpshaik/Heron-AI/pull/1027) 2026-11-19 - REORDER_VIEW_FILTERS at DRAFT: move one filter up or down a view's filter list
- [#1037](https://github.com/Ajmalpshaik/Heron-AI/pull/1037) 2026-11-19 - Group OK: tracked as GitHub issue #1034
- [#1045](https://github.com/Ajmalpshaik/Heron-AI/pull/1045) 2026-11-19 - Issues #1036, #1038, #1039 for what #1010 left owed: Group OJ, Q-93, row 5b-1848
- [#1046](https://github.com/Ajmalpshaik/Heron-AI/pull/1046) 2026-11-19 - Row 5b-1850 moves to issue #908: the camera fix's Revit run is owed there
- [#1048](https://github.com/Ajmalpshaik/Heron-AI/pull/1048) 2026-11-19 - Row 5b-1700 moved to issue #910: its one open question is the owner's
- [#1049](https://github.com/Ajmalpshaik/Heron-AI/pull/1049) 2026-11-19 - Row 5b-1851 and Group OL: tracked as GitHub issue #1035
- [#1050](https://github.com/Ajmalpshaik/Heron-AI/pull/1050) 2026-11-20 - ASSIGN_LOCATION_DATA v3: room or space name and number into two parameters, storey checked, linked rooms when asked - DRAFT
- [#1061](https://github.com/Ajmalpshaik/Heron-AI/pull/1061) 2026-11-20 - Tick what #871 finished, and bring ISSUES.md up to date
- [#1064](https://github.com/Ajmalpshaik/Heron-AI/pull/1064) 2026-11-20 - Chat-side outcome words, server fixes and job methods (#1043, #952, #953, #960)
- [#1065](https://github.com/Ajmalpshaik/Heron-AI/pull/1065) 2026-11-20 - Stage 2: #1032 resolve names a retired tool's replacement; #937, #1015, #1007 registers and work notes tidied
- [#1068](https://github.com/Ajmalpshaik/Heron-AI/pull/1068) 2026-11-20 - Fix 15 rows of issues #936, #938, #939, #940: register tools, gates, test sweep, brain
- [#1073](https://github.com/Ajmalpshaik/Heron-AI/pull/1073) 2026-11-20 - Revit runs 2026-11-20: #814, #1030 closed; #1042, #1044, #899, #904, #909, #1036 runs (rows 5b-1870, 1871, 1876, 1881, 1882)
- [#1074](https://github.com/Ajmalpshaik/Heron-AI/pull/1074) 2026-11-20 - Owner's answers in code: empty absent binds, dictionary entries whole, one-reason refusals as strings, honest rollback verdict (#1041, #912, #911)
- [#1075](https://github.com/Ajmalpshaik/Heron-AI/pull/1075) 2026-11-20 - Owner's answers for #1038, #916, #911 and #925; return card v10 skips a blank cell first
- [#1076](https://github.com/Ajmalpshaik/Heron-AI/pull/1076) 2026-11-20 - Seven Revit tools changed on the owner's answers: #924, #921, #926 (5b-1427, 5b-414)
- [#1084](https://github.com/Ajmalpshaik/Heron-AI/pull/1084) 2026-11-20 - Rows 5b-472, 5b-1548, 5b-1671: one QA label, stale DRAFT words, roof joins (#926, #918)
- [#1085](https://github.com/Ajmalpshaik/Heron-AI/pull/1085) 2026-11-20 - After #1068: owner's answer on 5b-1162, new rows moved to issues #1081-#1083, PC runs NI7 and NI8 tracked
- [#1086](https://github.com/Ajmalpshaik/Heron-AI/pull/1086) 2026-11-20 - Revit runs 2026-11-20, part 2: HP1-HP5, BB4, DW3, DW4, JG3 held; row 5b-1221 finding
- [#1091](https://github.com/Ajmalpshaik/Heron-AI/pull/1091) 2026-11-20 - Revit runs 2026-11-20, part 3: BC5, EE7, NG6, CL9, CL10 held; EE8 (b), CL11 2020 half
- [#1092](https://github.com/Ajmalpshaik/Heron-AI/pull/1092) 2026-11-20 - Docs: README becomes a landing page, with short linked guide pages and brand diagrams
- [#1093](https://github.com/Ajmalpshaik/Heron-AI/pull/1093) 2026-11-20 - Revit runs 2026-11-20, part 4: NP5, BZ7 held; CI6 Material half
- [#1094](https://github.com/Ajmalpshaik/Heron-AI/pull/1094) 2026-11-20 - Register tidy-up: #1066 recorded, next-steps note retired, spec parts 00-00d read whole, sheets duplicate check (#937 #1007 #1015 #1066 #1072 #1080)
- [#1096](https://github.com/Ajmalpshaik/Heron-AI/pull/1096) 2026-11-20 - Knowledge library rules (#1006): version check, add-on sizes, packet confidence, licence and BIM-standard records, plain words
- [#1097](https://github.com/Ajmalpshaik/Heron-AI/pull/1097) 2026-11-20 - Every new finding is a GitHub issue at once (D-187): open-issue tool and heron-issue-recorder agent
- [#1098](https://github.com/Ajmalpshaik/Heron-AI/pull/1098) 2026-11-20 - Windows-PC test fixes: three suites (#1055) and the routing suites on the trained model (#958)
- [#1101](https://github.com/Ajmalpshaik/Heron-AI/pull/1101) 2026-11-20 - Fix 21 model tools for #946-#950, #1005, 5b-1881 and 5b-1221 - all DRAFT, Group OU
- [#1105](https://github.com/Ajmalpshaik/Heron-AI/pull/1105) 2026-11-20 - Add-in fixes for #932, #933, #934, #1057: refusals say whether the rollback held, waits name their run, undo reaches the run record, bridge caps an answer
- [#1106](https://github.com/Ajmalpshaik/Heron-AI/pull/1106) 2026-11-20 - Fix seven register, proof, gate and resolver issues (#1056, #1062, #1067, #1071, #1081, #1083)
- [#1107](https://github.com/Ajmalpshaik/Heron-AI/pull/1107) 2026-11-20 - MEP, view, filter and picture tools: fixes for #942, #943, #951, #1053, #1058, #935, #1060 (DRAFT until Group OR runs)
- [#1108](https://github.com/Ajmalpshaik/Heron-AI/pull/1108) 2026-11-20 - Family-editor fixes: 13 tools back to DRAFT with Group OT, tall geometry in columns, connector face pick (#944, #945, #1029, #1028, #1051, #1044)
- [#1109](https://github.com/Ajmalpshaik/Heron-AI/pull/1109) 2026-11-20 - Chat-side outcome words, the model hold after a restart, health and the pin, two add-in fixes (#952 #953 #960 #1031 #1033 #1043 #1082)
- [#1120](https://github.com/Ajmalpshaik/Heron-AI/pull/1120) 2026-11-20 - Revit 2024 runs: OI28, OM2-OM6, DX4, EA2, DH9/ER10 2024 halves; 5b-1842 cause
- [#1124](https://github.com/Ajmalpshaik/Heron-AI/pull/1124) 2026-11-20 - Routing: the last two renames on the owner's backend (#958, row 5b-1882)
- [#1129](https://github.com/Ajmalpshaik/Heron-AI/pull/1129) 2026-11-20 - Track rows 5b-1884 and 5b-1923 in #1125; record the owner's answer on 5b-1862
- [#1131](https://github.com/Ajmalpshaik/Heron-AI/pull/1131) 2026-11-20 - D-187 write-backs for #1101's findings: issues #1126, #1128, #1130
- [#1132](https://github.com/Ajmalpshaik/Heron-AI/pull/1132) 2026-11-20 - README: modellers can install now - an Install section for the unsigned v0.2.0 (D-190)
- [#1133](https://github.com/Ajmalpshaik/Heron-AI/pull/1133) 2026-11-20 - View filter template checks read from the template: APPLY_VIEW_FILTER v3 and COPY_VIEW_FILTERS v3 (rows 5b-1916, 5b-1917)
- [#1134](https://github.com/Ajmalpshaik/Heron-AI/pull/1134) 2026-11-20 - convert-to-flex-duct v2 (#1119), frame-elements-in-camera v8 (5b-1870), Group JB always vertical (5b-1883)
- [#1135](https://github.com/Ajmalpshaik/Heron-AI/pull/1135) 2026-11-21 - Usage counter (#1006 WN-12, D-191): which clauses helped, on the modeller's word, nudging less than one rank
- [#1137](https://github.com/Ajmalpshaik/Heron-AI/pull/1137) 2026-11-20 - Docs tidy-up: PROJECT-MAP names heron-issue-recorder, Status links point at What is proven, stale words of rows 5b-1892/1894/1895/1897 (#1113 #1117 #1099)
- [#1139](https://github.com/Ajmalpshaik/Heron-AI/pull/1139) 2026-11-20 - Tool fixes: bare-catch share, code read as links, one tree per score-routing run (#1122, #1095, #1089)
- [#1140](https://github.com/Ajmalpshaik/Heron-AI/pull/1140) 2026-11-20 - Routing: plain questions off writes, requests to their tools, two lookup checks (#954-#959, #1039, #1054, #1078)
- [#1141](https://github.com/Ajmalpshaik/Heron-AI/pull/1141) 2026-11-20 - Row 5b-1882 part 1: the owner's insulation question reaches READ_ELEMENT_PARAMETERS
- [#1146](https://github.com/Ajmalpshaik/Heron-AI/pull/1146) 2026-11-20 - Issue #1102: the bridge keeps listening, same-title models told apart, the chat reads the add-in's new fields
- [#1147](https://github.com/Ajmalpshaik/Heron-AI/pull/1147) 2026-11-20 - EXTEND_ROOF_TO_ROOF (DRAFT): a roof by extrusion extended to meet another roof, measured by rays (#1087)
- [#1148](https://github.com/Ajmalpshaik/Heron-AI/pull/1148) 2026-11-20 - Diagrams in the other docs move to the brand palette - colours only (#1116, D-149)
- [#1150](https://github.com/Ajmalpshaik/Heron-AI/pull/1150) 2026-11-21 - D-192 (Proposed): a new family and an export of families open no transaction group in the model (#1121, #941)
- [#1152](https://github.com/Ajmalpshaik/Heron-AI/pull/1152) 2026-11-21 - Row 5b-1882 tracked as issue #1127 (D-187 housekeeping after #1140)
- [#1154](https://github.com/Ajmalpshaik/Heron-AI/pull/1154) 2026-11-21 - Checking-tool fixes: row_links, batch-prove legs and retired cards, next-id reads issues (#1138, #1149, #1153, #1145)
- [#1155](https://github.com/Ajmalpshaik/Heron-AI/pull/1155) 2026-11-21 - The owner's delegated choices: NO6 is a Revit run, the ribbon note becomes docs/52, two agents are T1 (#1015 #1007 #937)
- [#1157](https://github.com/Ajmalpshaik/Heron-AI/pull/1157) 2026-11-21 - "Make sheets" and "Make sheets from a spreadsheet" become one tool: CREATE_SHEETS v4 (DRAFT), D-193 (#1080)
- [#1168](https://github.com/Ajmalpshaik/Heron-AI/pull/1168) 2026-11-21 - Roof by footprint extended from 2022 (EXTEND_ROOF_TO_ROOF v2, DRAFT); door and roof questions reach their reads (#1143, #1130, #1078)
- [#1171](https://github.com/Ajmalpshaik/Heron-AI/pull/1171) 2026-11-21 - batch-prove gives the refusal as DID NOT RUN's reason; ACTIVATE_DOCUMENT is offered for opening a file by path (rows 5b-1942, 5b-1943)
- [#1173](https://github.com/Ajmalpshaik/Heron-AI/pull/1173) 2026-11-21 - REPORT_SPRINKLER_NETWORK v2: a ceiling sprinkler's level from Schedule Level (#1126); Group PD for row 106
- [#1178](https://github.com/Ajmalpshaik/Heron-AI/pull/1178) 2026-11-21 - Revit 2024 runs 2026-11-21: OI31 and Group OY pass, OU21/OU22 on 2024, four faults recorded
- [#1179](https://github.com/Ajmalpshaik/Heron-AI/pull/1179) 2026-11-21 - Record row 5b-1952: questions about a Revit file by its path miss READ_MODEL_FILE_INFO (#1177)
- [#1180](https://github.com/Ajmalpshaik/Heron-AI/pull/1180) 2026-11-21 - No-Revit fixes for #950, #1005, #1112, #1114: five cards DRAFT (Group PE), open-documents read answers whatever the pin
- [#1181](https://github.com/Ajmalpshaik/Heron-AI/pull/1181) 2026-11-21 - Every tool that labels its ending says an outcome word; the doors and heron_resolve choose a provider in one order (#952 #953 #1033 #1043)
- [#1182](https://github.com/Ajmalpshaik/Heron-AI/pull/1182) 2026-11-21 - Add-in: a stopped Admin/Publish job says its outside work stands; a read that commits is refused; memory and pipe-client log lines (#1151, #932)
- [#1183](https://github.com/Ajmalpshaik/Heron-AI/pull/1183) 2026-11-21 - Routing: a level's elevation, a roof by footprint, filter order, joins, spreadsheet return and datum copy reach their tools (#1158 #1159 #1054, part of #956 #1039)
- [#1184](https://github.com/Ajmalpshaik/Heron-AI/pull/1184) 2026-11-21 - Skills, job methods and two tool messages (#959, #960, #1125)
- [#1185](https://github.com/Ajmalpshaik/Heron-AI/pull/1185) 2026-11-21 - Family tools for #1111: divided-surface counts, a loop crossing itself, lists printed twice - all DRAFT, Group PB
- [#1186](https://github.com/Ajmalpshaik/Heron-AI/pull/1186) 2026-11-21 - Group OX on Revit 2024: OX1 and OX2 pass (D-192)
- [#1189](https://github.com/Ajmalpshaik/Heron-AI/pull/1189) 2026-11-21 - Search: name a card the model cuts before its job (5b-320); D-194 - vectors compared in plain Python, sqlite-vec removed (5b-1171, 5b-1955); 5b-107 closed
- [#1190](https://github.com/Ajmalpshaik/Heron-AI/pull/1190) 2026-11-21 - Routing words: questions that reached a write now reach the read (#1130 fixed; #954, #955, #1078, #1127 partly)
- [#1191](https://github.com/Ajmalpshaik/Heron-AI/pull/1191) 2026-11-21 - A level's elevation goes to the PROVEN write: row 5b-1938's sentences move to WRITE_ELEMENT_PARAMETERS (5b-1950 part, 5b-1947 tried)
- [#1192](https://github.com/Ajmalpshaik/Heron-AI/pull/1192) 2026-11-21 - REPORT_ROOF_SLOPES (DRAFT), a read for a roof's pitch; roof count and touching questions reach reads (#1161)
- [#1193](https://github.com/Ajmalpshaik/Heron-AI/pull/1193) 2026-11-21 - Object-style material questions reach LIST_CATEGORIES more often (#1188, half repaired)
- [#1195](https://github.com/Ajmalpshaik/Heron-AI/pull/1195) 2026-11-21 - The doors skip a card that does not claim the Revit in front (row 5b-1131, #953)
- [#1198](https://github.com/Ajmalpshaik/Heron-AI/pull/1198) 2026-11-21 - A skill runner (row 141), and the ten skill job files made current (row 5b-1956)
- [#1199](https://github.com/Ajmalpshaik/Heron-AI/pull/1199) 2026-11-21 - Routing, the rest of #956: keynote, text-note wording, viewports and walls not joining fixed; 1832, 1946, 1950 moved on
- [#1205](https://github.com/Ajmalpshaik/Heron-AI/pull/1205) 2026-11-21 - Grids say what they made in findings, an offset copy needs only the offset, a list printed twice is named (#1174, #1175, #1162)
- [#1206](https://github.com/Ajmalpshaik/Heron-AI/pull/1206) 2026-11-21 - Issues #944 and #945: the Revit checks rows 5b-1351 and 5b-1702 still owe, and OT29 and OT30 brought up to date
- [#1208](https://github.com/Ajmalpshaik/Heron-AI/pull/1208) 2026-11-21 - Open items of #935, #1057, #1006: an owed Revit reading (OR29), the owner's questions recorded (Q-95, Q-96), Q-94 answered, open-issue.py finds colour-marked questions
- [#1210](https://github.com/Ajmalpshaik/Heron-AI/pull/1210) 2026-11-21 - Job methods say each card's real status; builders work step 5 keeps the face (#960)
- [#1211](https://github.com/Ajmalpshaik/Heron-AI/pull/1211) 2026-11-21 - A lost read answer says it reached Revit; a carried id list mixing two models is refused; D-195 Proposed for Finalize (#932, #933, #934)
- [#1212](https://github.com/Ajmalpshaik/Heron-AI/pull/1212) 2026-11-21 - WN-7 (#1005): eight reading tools count what they pass over (D-64) - all DRAFT, Group PK
- [#1215](https://github.com/Ajmalpshaik/Heron-AI/pull/1215) 2026-11-21 - Warnings name their elements; a picture's longest side is the width asked (5b-1889, 5b-1890, #1112) - Group PM
- [#1223](https://github.com/Ajmalpshaik/Heron-AI/pull/1223) 2026-11-21 - Row 132: three skill sentences reach the read that answers them (#959)
- [#1224](https://github.com/Ajmalpshaik/Heron-AI/pull/1224) 2026-11-21 - Issue #1028: no save-helper model - the family in front is saved after the group; family checks owed
- [#1226](https://github.com/Ajmalpshaik/Heron-AI/pull/1226) 2026-11-21 - Show door offers only what it runs (#1176); file-info, roof pitch and object-style routing (#1177, #1187, #1188); #1039 and #1169 measured
- [#1228](https://github.com/Ajmalpshaik/Heron-AI/pull/1228) 2026-11-21 - House-rule skills checked against main: four corrected, one defect recorded (row 5b-1963, #1222)
- [#1229](https://github.com/Ajmalpshaik/Heron-AI/pull/1229) 2026-11-21 - CI tests job: build the bridge host, run the MCP SDK suites on the pinned lock - not-runnable list 10 -> 1
- [#1230](https://github.com/Ajmalpshaik/Heron-AI/pull/1230) 2026-11-21 - Job methods stop serving a closed GUID gap and three stale status lines (#960, row 5b-1981)
- [#1232](https://github.com/Ajmalpshaik/Heron-AI/pull/1232) 2026-11-21 - Register audit: every owed group tracked by an open issue, done checks taken off (D-187)
- [#1235](https://github.com/Ajmalpshaik/Heron-AI/pull/1235) 2026-11-21 - Work notes: three finished notes retired, every open item linked to its issue
- [#1236](https://github.com/Ajmalpshaik/Heron-AI/pull/1236) 2026-11-21 - ADD_FAMILY_CONNECTOR v7 - only a face facing out, at the point given, counts (#1029); #1051 closed out, item D fixed (#1227) - DRAFT, Group PO
- [#1237](https://github.com/Ajmalpshaik/Heron-AI/pull/1237) 2026-11-21 - Gate knows a declared dropped count; category overrides says NOT READ on a failed read
- [#1238](https://github.com/Ajmalpshaik/Heron-AI/pull/1238) 2026-11-22 - Row 5b-1903, D-196: a write's read-back says "asked, did not change" for handed elements Revit did not change (closes #1057)
- [#1239](https://github.com/Ajmalpshaik/Heron-AI/pull/1239) 2026-11-21 - Status pages after the merges of 2026-11-21: handover, balance of work, README's proven line
- [#1240](https://github.com/Ajmalpshaik/Heron-AI/pull/1240) 2026-11-22 - Thirteen open 5b rows moved to issues; five fixed (5b-1833, 1834, 1837, 1838, 1883) with Group PP
- [#1241](https://github.com/Ajmalpshaik/Heron-AI/pull/1241) 2026-11-21 - Review of the 2026-11-21 merges: stale text corrected, retired cards refused by two report tools, one owner decision recorded (5b-1967)
- [#1255](https://github.com/Ajmalpshaik/Heron-AI/pull/1255) 2026-11-21 - A tool held at DRAFT on purpose is refused as held, with its reason (row 5b-1960, #1209)
- [#1256](https://github.com/Ajmalpshaik/Heron-AI/pull/1256) 2026-11-21 - Row 132: record the owner's-PC re-ranker result (#1223)
- [#1257](https://github.com/Ajmalpshaik/Heron-AI/pull/1257) 2026-11-21 - Job files for every DRAFT card whose NEEDS-CHECKING group had none, per release and model, with an index (OY6-OY8 included) - not run
- [#1258](https://github.com/Ajmalpshaik/Heron-AI/pull/1258) 2026-11-21 - Routing words: duct tags, load units, area schemes and doors in a wall reach their tool; 5b-1832 fixed (#955, #956, #958, #1127)
- [#1261](https://github.com/Ajmalpshaik/Heron-AI/pull/1261) 2026-11-21 - PC run: re-ranked routing for rows 5b-1548, 5b-1671, 5b-472 (#1090)
- [#1263](https://github.com/Ajmalpshaik/Heron-AI/pull/1263) 2026-11-22 - Row 5b-1986 (#1262): a decision marked Accepted on words the owner did not say
- [#1264](https://github.com/Ajmalpshaik/Heron-AI/pull/1264) 2026-11-22 - Housekeeping 2026-11-22: branches cleared, one stale pointer fixed

</details>

---

## v0.2.0 - 2026-11-16

**One file to install.** `HeronSetup-0.2.0-unsigned.exe` puts Heron into every Revit on the PC, 2020 to
2027, for your own Windows user, with no administrator rights, and adds Heron to **Settings › Apps ›
Installed apps** with Uninstall ([D-167](docs/decisions/D-167.md)). Its window is Heron's own branded
installer, with two ticks: *Set up Heron's AI side too* and *Add Heron to Claude Code*.

- Run on the owner's PC on 2026-11-16: installed into Revit 2020, 2024, 2026 and 2027, its Python side
  said READY, and Uninstall took everything back out. Revit 2021, 2022, 2023 and 2025 not run.
- Not signed. At this tag: 524 PROVEN, 83 DRAFT, 134 retired.
- [Release page](https://github.com/Ajmalpshaik/Heron-AI/releases/tag/v0.2.0).

## v0.1.0 - 2026-10-08

**The first release**, published on the owner's word so a new teammate could install Heron.
`heron-project.zip` holds the Heron folder with `HeronInstaller.exe` at its top; the installer
downloads the add-in for each Revit ticked and checks every file against `checksums.txt`. Python and
its packages were set up by hand. Not signed. At this tag: 321 PROVEN, 158 DRAFT.
[Release page](https://github.com/Ajmalpshaik/Heron-AI/releases/tag/v0.1.0).
