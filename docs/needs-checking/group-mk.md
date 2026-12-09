# Needs checking — Group MK

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group MK - Insert > Point Cloud and Manage Images > Reload - link a point cloud, and reload images from their files or Reload From another file: `LINK_FILES` widened, `RELOAD_IMAGES` (2026-11-02)

**Tracked as GitHub issue [#991](https://github.com/Ajmalpshaik/Heron-AI/issues/991) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for as two gaps on Revit's ribbon: *"Link point cloud and link IFC"* (Insert tab) and *"Reload images (Manage
Images > Reload)"*. No card did either: a grep of every fragment's C# that day for `PointCloudType`,
`PointCloudInstance`, `CreateFromIFC` and `ImageType` `Reload`, `ReloadFrom` and `CanReload` found none, and
`brain/heron_retrieve.py` (Revit 2024, a scratch store) sent *"link this point cloud"* to `ADD_REVISION_CLOUD` and
*"reload the images"* to `LOAD_FAMILY`. heron-duplicate-checker's method (`heron_duplicates.look`: 0 already here)
found look-alikes only: `RELOAD_LINKS` reloads or unloads Revit links and never an image, `IMPORT_IMAGE` brings a new
image in, `LIST_IMAGES` reads Manage Images. **Linking a file is `LINK_FILES`' job**, so it is widened (DRAFT on main
and here; version 2) rather than joined by a second card; reloading an image is a write and `LIST_IMAGES` a read, so it
is a new card. **An IFC link is not built** - see below.

| What | Where | What it does |
|---|---|---|
| `LINK_FILES` version 2 (MODIFY) | [`brain/fragments/link-files`](../../brain/fragments/link-files/fragment.yaml) | Version 1 unchanged - Revit and CAD links, one file, several or a folder, origin or shared, the already-linked left out and named. **Added: a point cloud** - a named `.rcp` or `.rcs` makes a point cloud type and one instance **origin to origin**, in one SubTransaction so a refused instance leaves no type behind, read back by id with its file's found status. **A folder still gathers only Revit and CAD files**, so a folder linked before links the same files now. **By shared coordinates a point cloud is named and not linked** ([row 5b-1441](../fragment-issues/section-5b-rows-1426-1450.md)), and **an `.ifc` file is named and not linked** ([row 5b-1440](../fragment-issues/section-5b-rows-1426-1450.md)) |
| `RELOAD_IMAGES` (MODIFY) | [`brain/fragments/reload-images`](../../brain/fragments/reload-images/fragment.yaml) | Manage Images' two buttons. **Reload**: the images `names` names (";"-separated, exact) - or, left out, every image - read again from their own files with their own page and resolution; a saved rendering, an image with no file path, and one whose file Revit cannot read (`CanReload`) are **left as they were and named** in `skipped`. **Reload From**: **one** named image from `fromPath` and, for a PDF, `page` (left out, its own), keeping its source, relative or absolute path and DPI; anything but one image named is refused with the names there are. Read back after a regenerate: on 2021 on each image's status and pixel size **before and after**, and one that reads *Failed to load* is not counted; Reload From reads back the file name. **Revit 2020 reloads, but refuses Reload From by name** - its image's DPI cannot be read there |

**What is done and what is not.** Both compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-02, a Linux container). Read off the shipped assemblies with
`tools/api-surface --members`: `PointCloudType.Create(Document, string, string)`, `GetPath` and `FoundStatus`, and
`PointCloudInstance.Create(Document, ElementId, Transform)` are the same 2020 to 2027 (`PointCloudFoundStatus` gains
`Invalid` in 2025); `ImageType` `Reload`, `ReloadFrom(ImageTypeOptions)`, `CanReload`, `Path`, `PathType` and
`PageNumber` are 2020 to 2027, while `Source`, `Status`, `Resolution` and the pixel sizes, and the `ImageTypeOptions`
constructor taking an `ImageTypeSource`, are 2021 on. **`RevitLinkType.CreateFromIFC` is present 2020 to 2027 but
links only the Revit file Revit's IFC importer writes from the `.ifc`** - RevitAPI.xml calls it *"one of a series of
steps"*, the rest in the IFC add-in - so a fragment cannot link an IFC, and none pretends to
([row 5b-1440](../fragment-issues/section-5b-rows-1426-1450.md), OPEN). **Nothing here has run in Revit.** Both cards
are DRAFT. **Only Revit can settle**: the engine name `PointCloudType.Create` wants for a ReCap file (the card passes
the extension, `rcp` or `rcs`, as RevitAPI.xml says - *"the file extension or engine identifier"*); where Revit's own
*Auto - By Shared Coordinates* puts a scan, which decides row 5b-1441; whether `ImageType.Path` holds the full path
after Reload From with a relative path kept; and what `CanReload` says for a linked image whose file was renamed -
MK2 to MK5 check them.

**Routing.** Measured through `heron_retrieve.find` on fresh scratch stores of the tree at `79a709d` and of this change (`model` backend; no Revit filter, 2020 and 2024; with and without the host's question flag), over every declared utterance, identity and routing-table sentence of every live card and 22 probes (5,084 sentences). Every sentence the two cards declare reaches them by identity; *"link this point cloud"* moved from `ADD_REVISION_CLOUD` to `LINK_FILES`, and *"reload the images"* from `LOAD_FAMILY` to `RELOAD_IMAGES`. The first draft took *"what images are loaded in this model"* on the keyword route and *"are the images loaded"* without the flag from `LIST_IMAGES`; both are back with it after rewording the write's purpose and saying in `LIST_IMAGES`' purpose that it reads whether each image is loaded ([row 5b-1442](../fragment-issues/section-5b-rows-1426-1450.md), FIXED). *"which images need reloading"*, nobody's words, still reaches the write without the flag, and three point cloud and IFC probes reach writes exactly as they did before ([row 5b-1443](../fragment-issues/section-5b-rows-1426-1450.md), OPEN). `tools/check-routing.py` on a scratch store: no question answered by a write, the same 66 routing-table sentences unreached, two contests fewer; `tests/test_routing_phrases.py` fails exactly its known seven.

**The models.** Two scratch projects on Revit 2024, new from the metric architectural template, saved under
`%TEMP%\heron-work`, never a working model - **`links-mk`**, nothing linked, with a small ReCap project `scan.rcp`
and a copy of any small `.ifc` as `structure.ifc` in `%TEMP%\heron-work\link-mk` (the owner's own test files, never a
client's); and **`images-reload`**, arranged as `RELOAD_IMAGES`' cases say: `site.png` imported and `plans.pdf` page 2
imported, each placed once in "Level 1", `logo.png` linked and placed once; saved and closed, then outside Revit
`site.png` painted green at the same size and `logo.png` renamed. Every write here is ROLLED BACK unless the modeller
keeps it. The job file is
[`tools/jobs/point-cloud-reload-images-mk-2026-11-02.yaml`](../../tools/jobs/point-cloud-reload-images-mk-2026-11-02.yaml)
(`--dry-run` reads it back and sends nothing); its paths are the owner's PC's `%TEMP%`. Every line below with
`HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **MK1** | *Arrange.* Make `links-mk` and `images-reload` and their files as above, and save each | Manage Links empty in `links-mk`; Manage Images in `images-reload` listing site.png, the plans page and logo.png, logo.png's file not found and site.png still RED |
| **MK2** | *Point cloud - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's first job, `--write`, rolled back | Negative, `structure.ifc`: linked 0, *"structure.ifc: an IFC file is not linked here - ..."*, Manage Links unchanged. Positive, `scan.rcp`: linked 1, one point cloud in `linkedIds`, *"scan.rcp: linked, origin to origin, a point cloud, its file found."*, Manage Links' Point Clouds tab listing it. **RECORD Revit's refusal word for word if `PointCloudType.Create` rejects the engine name `rcp`** - the card is corrected before any proof **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3 (DRAFT).** `link-files` moved on since this check was written. It was PROVEN at version 2 on 2026-11-14 (P1102 MEP, Revit 2020, an `.rvt` linked, negative a missing file) and went back to DRAFT at version 3 on 2026-11-20; the point-cloud case was not run. |
| **MK3** | *Point cloud, by hand with `validate --write`, rolled back.* `scan.rcp` with `placement shared`; MK2's positive KEPT once with `try-once` in a scratch copy, then run again; the folder `link-mk` with one `.rvt` added; then Insert > Point Cloud, *Auto - By Shared Coordinates*, in a copy whose shared coordinates are moved 10 m east (Manage > Coordinates > Specify Coordinates at Point) | Shared refused by name, nothing linked; the second run `alreadyLinked` scan.rcp, one cloud; the folder links the `.rvt` only - no point cloud, no IFC. **RECORD where Revit's own shared placement puts the scan** (row 5b-1441) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3 (DRAFT).** `link-files` moved on since this check was written. Same as MK2. |
| **MK4** | *Reload - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's second job, `--write`, rolled back | Negative, `logo.png`: reloaded 0, skipped *"Revit cannot reload it from ... Left as it was."*, and **site.png still RED in Level 1**. Positive, `site.png`: reloaded 1, report *"... reloaded, ... - now Loaded, <w> x <h> px (was ...)"*, the square GREEN **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** `reload-images` is PROVEN at version 1 and has not moved (2026-11-16, night-scratch, Revit 2024): positive reloaded 1 image, negative a name that is not in the model. This item's negative is an image Revit cannot reload (`logo.png`) and its positive turns a red square green; neither was run. |
| **MK5** | *Every image and Reload From, by hand with `validate --write`, rolled back.* `names` left out; `names "site.png"`, `fromPath` site-v2.png; `names "site.png; logo.png"` with the same `fromPath`; `names "no such image"`; Revit 2020 with `fromPath` | Every image: reloaded 2, logo.png skipped. Reload From: reloaded 1, the square BLUE, Manage Images' Path site-v2.png. Two names: refused, *"Reload From takes ONE image ..."*. The unknown name listed with the names there are. 2020: refused by name, nothing reloaded. `names` left out never read as an image called "all", `fromPath` left out never as a file called "none" |
| **MK6** | *The second route.* Insert > Point Cloud, *Auto - Origin to Origin*, and Manage Images > Reload and Reload From, by hand on copies of the same saved files | The same place in a 3D view and the same Point Clouds row; the same colours and Path; one Ctrl+Z takes each run back as one entry |

### Ready to run (2026-12-09)

*Written 2026-12-09 (J10, a cloud session, no Revit; nothing was run).* `link-files` is DRAFT at version 3 - its job is
in [`stale-reprove-2026-12-03.yaml`](../../tools/jobs/stale-reprove-2026-12-03.yaml) block B2. `reload-images` is
PROVEN at version 1, so `batch-prove` answers `ALREADY` for it and MK4 and MK5 are chat runs, each Discarded.

- **MK1** - by hand, Revit 2024: make `links-mk` and `images-reload` and their files exactly as *The models* above
  says, and save each. Pass: Manage Links empty in `links-mk`; Manage Images in `images-reload` lists site.png, the plans
  page and logo.png, logo.png not found, site.png still RED.
- **MK2** - `links-mk` in front, Ask to Keep off:
  `python tools/batch-prove.py tools/jobs/stale-reprove-2026-12-03.yaml --only link-files --session <2024 pid>` -
  dry run 2026-12-09: *1 job(s): 1 WOULD RUN*. Pass: PASS - negative `linked 0` and *"structure.ifc: an IFC file is
  not linked here"*; positive `linked 1`, one point cloud. If Revit refuses the engine name `rcp`, copy its words into
  this row.
- **MK3** - in a scratch copy of `links-mk`, in a chat: *"Link %TEMP%\heron-work\link-mk\scan.rcp by shared
  coordinates."* Pass: refused by name, nothing linked. Then *"Link scan.rcp origin to origin"* - Keep; ask the same
  again - pass: *already linked*, one cloud. Then *"Link every file in the link-mk folder"* with one `.rvt` added there
  - Discard after reading: only the `.rvt` linked. Then by hand Insert > Point Cloud, Auto - By Shared Coordinates, in a
  copy whose coordinates are moved 10 m east: write down where Revit puts the scan (row 5b-1441).
- **MK4** - `images-reload` in front. Type: *"Reload the image logo.png."* Pass: reloaded 0, logo.png skipped *"Revit
  cannot reload it ... Left as it was"*, site.png still RED. Then *"Reload the image site.png."* Before Keep or Discard
  look at Level 1: the square is GREEN and the report says *now Loaded*. Then **Discard**.
- **MK5** - same model: *"Reload all images."* (pass: reloaded 2, logo.png skipped); *"Reload site.png from
  site-v2.png"* (make `site-v2.png` first, as `reload-images`' tests/cases.yaml says - the same size, blue - beside site.png; pass: the square BLUE,
  Manage Images' Path site-v2.png); *"Reload site.png and logo.png from site-v2.png"* (pass: refused, *"Reload From
  takes ONE image"*); *"Reload the image no such image"* (pass: the names there are listed). Discard each. On Revit 2020,
  Reload From: refused by name.
- **MK6** - by hand on copies of the same saved files: Insert > Point Cloud, Auto - Origin to Origin; Manage Images >
  Reload and Reload From. Pass: the same place in 3D and the same Point Clouds row as MK2/MK3; the same colours and Path
  as MK4/MK5; one Ctrl+Z takes each run back.
