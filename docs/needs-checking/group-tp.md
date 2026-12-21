# Needs checking — Group TP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TP - DRAW_FAMILY_FILLED_REGION version 3 takes small arcs, WRITE_ELEMENT_PARAMETERS version 10 writes a colour - BUILT, NOT RUN IN REVIT (2026-12-20)

**Tracked as GitHub issue [#2090](https://github.com/Ajmalpshaik/Heron-AI/issues/2090) since 2026-12-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** Ajmal PS, building a logo as filled regions in a title block family on Revit 2024 (2026-12-20), found two
cards in the way. [`draw-family-filled-region`](../../brain/fragments/draw-family-filled-region/fragment.yaml)
refused two semicircles of radius 0.5 mm and a 0.4 mm circle as "not an arc" (row
[5b-2313](../fragment-issues/row-5b-2313.md)); [`write-element-parameters`](../../brain/fragments/write-element-parameters/fragment.yaml)
refused every value for a filled region type's "Foreground Pattern Color", "255" as "not a whole number" (row
[5b-2314](../fragment-issues/row-5b-2314.md)). Version 3 refuses an arc only for `Arc.Create`'s own documented
reasons - shorter than `ShortCurveTolerance`, two points within `VertexTolerance`, three points in a line - and
catches a curve Revit still refuses before anything is drawn. Version 10 finds a colour parameter by its built-in's
name and writes it with `Set(int)` from "R,G,B", "RGB r-g-b", "#RRGGBB" or Revit's whole number, read back as
R,G,B. Both compile on Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-20), and the two pure
readers run outside Revit (`tests/test_region_small_arcs.py`, `tests/test_write_colour_parameter.py`). **Nothing
here has been run in Revit.**

**Where:** Revit 2024 first (the owner's), then any other release. **A scratch family only, never a working
model:** a new title block family (or any 2D family - a detail item) under `%TEMP%\heron-work\tp`, holding one
filled region type with a solid fill (duplicate the template's, name it *TP Blue*). Commands from the worktree of
this change, `python mcp/client/heron_bridge_client.py ...`, one `HERON_CONVERSATION_ID` for the whole group;
`--write` alone is run and rolled back. With D-248 the same two cards can be put in use for every chat on the PC from that worktree (`python brain/heron_local_tools.py use draw-family-filled-region`, `... use write-element-parameters`); the checks below are still made from the worktree's command line.

| ID | Do this | Pass looks like |
|---|---|---|
| **TP1** | `fragment draw-family-filled-region --write --set "workPlane=<the family's view>" --set "regionType=TP Blue" --set "shapes=1060,100; arc 1060.5,100.5 1061,100; arc 1060.5,99.5 1060,100 \| circle 1070,100 0.4"` | Drawn (rolled back): 2 loops read back, about 5.65 mm of boundary; `refused` empty. Then the same with `--apply` - kept as any change is (Revit asks Keep or Discard only while *Ask to Keep* is on, D-249) - and LOOK: a dot 1 mm across and one 0.8 mm across, filled |
| ~~**TP2**~~ | **Negatives**, `--write`: shapes `0,0; arc 0.2,0.2 0.4,0; arc 0.2,-0.2 0,0`, then `0,0; arc 5,0 10,0; 10,10; 0,10`, then `circle 0,0 0.2` | Each refused, nothing drawn: "0.63 mm long, shorter than Revit's shortest curve"; "its three points are in a line"; "0.63 mm long". Record the vertex tolerance each says (the test assumed 0.16 mm) |
| ~~**TP3**~~ | **Revit's own refusal.** The smallest arc the rule lets through: two semicircles of radius 0.25 mm (`0,0; arc 0.25,0.25 0.5,0; arc 0.25,-0.25 0,0`, 0.785 mm each), `--write` | Either drawn, or refused naming the loop and Revit's words ("... that Revit would not make: ...") with nothing drawn - never an exception, never a region left behind. Record which |
| ~~**TP4**~~ | `fragment filter-elements-by-id --set "elementIds=<TP Blue's id>"`, then `fragment write-element-parameters --write --expect-from filter-elements-by-id --set "parameterName=Foreground Pattern Color" --set "value=21,81,153"` | `written` 1, nothing in snapped, refused or unverified; findings *"'Foreground Pattern Color' is a colour: 1 element(s) now hold 21,81,153 (Revit's number 10047765)"* and *"Revit reads its kind as '...'"* - **record that kind** |
| **TP5** | The same two calls with `value` *RGB 21-81-153*, *#155199*, *10047765*, *255*; then with `--apply` (kept as any change is, D-249) and open Edit Type | Each `written` 1, read back 21,81,153 (255: 255,0,0). Kept: the swatch shows RGB 021-081-153 |
| ~~**TP6**~~ | **Negatives**, `--write`: `value` *256,0,0*, then *-1,0,0*, then *blue* | `written` 0 each, refused: *"its red is 256, and each of red, green and blue is 0 to 255"*; *"'-1' is below 0"*; *"it is not three numbers"*. The type's colour unchanged |
| **TP7** | **Revit 2020** (D-131) | TP1 to TP6 answer the same; the kind TP4 records is a `ParameterType` name there |

### Run 2026-12-20 (night), Revit 2024 (session 4012, add-in 0.5.0.0) - on a scratch family only

Revit 2024 build 24.3.60.12. Scratch title block `%TEMP%\heron-work\tests-1220\TB Scratch A3.rfa` (from A3
metric.rft), view "Sheet"; *Ask to Keep* off, Changes on. Run by the parent session from this change's worktree with
`heron_bridge_client.py fragment ... --write` (rolled back), then `--apply` where a row keeps; the two card folders
were identical at `caf4c55dd` and `021e003e3`. Filled region type *TP Blue*, id 2605 (DUPLICATE_TYPE of "Filled
region 1"). Revit's tolerances read back: shortest curve 0.7803686370625 mm, **vertex 0.1595272235916 mm** (the test
assumed 0.16; `tests/test_region_small_arcs.py` now uses the value read).

| ID | Result | What came back |
|---|---|---|
| TP1 | PASS, rolled back and kept - **the look is owed** | 2 loops, 5.65 mm of boundary read back, `refused` empty; kept with `--apply`. The picture of the two dots is not yet seen, so TP1 stays unstruck |
| TP2 | PASS | 0.4 mm semicircle refused *"0.63 mm long, shorter than Revit's shortest curve, 0.78 mm"*; `0,0 / 5,0 / 10,0` refused *"three points are in a line ... vertex tolerance, 0.16 mm"*; circle r 0.2 refused *"0.63 mm long"*. Nothing drawn |
| TP3 | PASS - **Revit drew it** | r 0.25 semicircles (0.785 mm each): 1 loop, 1.57 mm, read back. The smallest arc the rule lets through is one Revit makes |
| TP4 | PASS | `written` 1, snapped 0, refused 0, unverified 0; *"1 element(s) now hold 21,81,153 (Revit's number 10047765)"*. **Kind: Revit reads it as '(nothing)'** - `GetDataType()` names no type for Foreground Pattern Color on 2024, so the card found the colour by its built-in's NAME, as written |
| TP5 | PASS - **the swatch is owed** | RGB 21-81-153, #155199, 10047765 -> 21,81,153; 255 -> 255,0,0; kept 21,81,153 with `--apply`. The Edit Type swatch is not yet seen, so TP5 stays unstruck |
| TP6 | PASS | 256,0,0 *"its red is 256"*; -1,0,0 *"'-1' is below 0"*; blue *"it is not three numbers"*; `written` 0 each |
| TP7 | NOT RUN | No Revit 2020 on the PC that night |

Neither card is signed: PROVEN is the owner's signature (D-30). Owed: the look for TP1 and TP5, TP7 on Revit 2020.
Raw answers: `%TEMP%\heron-work\tests-1220\group-TP-results.md`, `tp4-full.txt` (on the owner's PC, not in git).
