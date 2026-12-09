# Needs checking — Group BD

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group BD - `link-family-parameter`: an element already in a family linked to a family parameter, or unlinked, and read back (2026-09-28)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**One new general tool, built on 2026-09-28 because nothing in the library could do the job and widening the
nearest one would have made it a different job.**
[`link-family-parameter`](../../brain/fragments/link-family-parameter/fragment.yaml) - LINK_FAMILY_PARAMETER,
FRG-PAR-025, PROVEN as version 1 on 2026-09-29 and DRAFT as version 2 until BD6 re-proves it - is the Family Editor's "Associate Family Parameter" button for every element a call
names: a `category` as Revit or the Properties palette names it ("Duct Connector", "Extrusion", a nested
family's name) or `all`, a `system` classification for connectors or `all`, and `links` as
`ElementParameter=FamilyParameter` pairs, `none` to unlink. A family parameter that does not exist, or holds
another kind of value, is refused naming both parameters and both kinds before anything changes; every link
is read back, before and after, on one line; one already as asked is "already linked" and not counted. It
compiles on every release from 2020 to 2027. Why a new tool and not ADD_FAMILY_CONNECTOR widened: [row
5b-251](../FRAGMENT-ISSUES.md).

**The first use was already done by hand.** The owner moved the fan coil unit's two duct connectors from
`Designed_Supply_Air_Flow` / `Designed_Return_Air_Flow` to `Actual_Supply_Air_Flow` /
`Actual_Return_Air_Flow` in the Family Editor on 2026-09-28, before the tool existed. So the tool READ that
state rather than making it, and every write below was rolled back.

**The working run, 2026-09-28 - the evidence behind BD2's draft, not a proof.** The family
`TRG_MECH_EQP_Fan Coil Unit_FCU_R0`, open in the Family Editor from "heron ai bulding", Revit 2024, Heron
session 27288, reached with `validate --in` so no run could land on the project:

1. **Read with no transaction open** - Revit refuses any change, so the tool can only report: the supply
   connector (id 930423) *"Flow already linked to Actual_Supply_Air_Flow (reads 0.0 L/s)"*, the return
   connector (id 930424) *"Flow already linked to Actual_Return_Air_Flow (reads 0.0 L/s)"*, changed 0.
2. **The D-30 legs, rolled back:** `Flow=Designed_Supply_Air_Flow` on the supply connector - *"Flow
   Actual_Supply_Air_Flow -> Designed_Supply_Air_Flow (reads 250.0 L/s)"*, changed 1; `Flow=Unit_Length` -
   refused, *"\"Unit_Length\" (Length) cannot drive \"Flow\" (Air Flow) ... The ones that could drive it:
   Actual_Return_Air_Flow, Actual_Supply_Air_Flow, Designed_Fresh_Air_Flow, Designed_Return_Air_Flow,
   Designed_Supply_Air_Flow."*, changed 0.
3. **Unlink, rolled back:** `category=Duct Connectors` (a plural), `system=all`, `Flow=none` - both
   connectors *"-> not linked"*, changed 2. Its negative, `Flow=Chilled_Water_Flow`, a pipe flow of the same
   storage type, refused as *"(Flow) cannot drive \"Flow\" (Air Flow)"*.
4. **A solid, rolled back:** `category=Extrusion`, `Material=Casing_Material` - 8 matched, 3 already linked,
   5 changed, each reading `MECH_EQP_FCU_Galvanised Steel Sheet`; `Material=Unit_Length` refused ONCE for
   all 8, naming them.
5. **Refused before anything changed, no transaction open:** `system=Exhaust Air`, with what the family has
   (*"1 Duct Connector (Return Air), 1 Duct Connector (Supply Air), 1 Electrical Connector (Power Balanced),
   8 Extrusion, 1 Pipe Connector (Return Hydronic), 1 Pipe Connector (Sanitary), 1 Pipe Connector (Supply
   Hydronic)"*); `system=Suply Air`; `Flow=Actual_Supply_Air_Flw`; `Flow` on the extrusions (*"What can be
   linked there: Extrusion End, Extrusion Start, Material, Visible."*); and the project, `--in "heron ai
   bulding"`, `notAFamily` true. `system=Hydronic Supply` found the supply pipe connector (id 930466),
   *"Flow already linked to Chilled_Water_Flow (reads 0.9 L/s)"* - Revit's word order, where its enum says
   SupplyHydronic.
6. **Read back after everything:** both connectors still on the Actual parameters, and the eight
   extrusions' Material links exactly as read before the first write - Casing_Material on 930353, 930391 and
   930402, none on 930439, CHWS, Drain, CHWR and Electrical on the other four. Nothing was saved, loaded or
   kept.

*Note 2026-10-17, [row 5b-350](../fragment-issues/section-5b-rows-326-350.md): runs 1 and 5 leaned on
Revit refusing any change with no transaction open. That refusal is not the whole guarantee - a read run of
another fragment reported it and still left an element in the model - so the add-in now counts the model
around every read, and the command line refuses this fragment, declared MODIFY, without `--write`. Runs 1
and 5 stand as recorded; to repeat them, add `--write` and no `--apply`: the same refusals are seen, and the
run is rolled back.*

**2026-09-29, after Codex's review of [PR #356](https://github.com/Ajmalpshaik/Heron-AI/pull/356).** Four points,
all fixed before signing: a refusal from Revit part-way now says the call FAILED and is rolled back, not that
nothing was kept - the rollback is the host's and cannot be seen from the fragment; a category name is matched
exactly first, and a loose match that reaches two different sets of elements is refused; the same parameter
named twice in another case (`Flow=...; flow=...`) is refused; and the README's totals carry the date they
were derived. The code changed, so the proof was run again on the same family, session 27288: the positive
changed 1, `Unit_Length` refused, the unlink, the pipe-flow negative and the extrusion runs as on 2026-09-28,
`Flow=...; flow=...` refused, and the family read back exactly as found. Codex's second pass found two more,
also fixed: a blank `system` is refused rather than read as `all`, which on "Duct Connector" would have
relinked every connector; and a link that cannot be READ, before the change or after it, fails the call
instead of passing as "not linked". Run a third time on the family - the same answers, a blank `system`
refused, the family read back exactly as found - and **signed on the owner's word, as Ajmal PS, fingerprint
`ec38de660815c7c6`, with his own by-hand setting of the two links as the second route (BD1).** Codex's
second review also asked that the card not be PROVEN before that route was recorded; it was recorded first.

**Routing, measured rather than assumed.** The real `find` was asked 52 sentences on two scratch stores, one
built from the main checkout at `1e50db60`, one from this branch. The owner's two phrasings reach
LINK_FAMILY_PARAMETER by identity; on main the first reached SET_AIR_TERMINAL_FLOW, which writes a VALUE in a
project, and the second REPORT_CONNECTORS. No sentence that reached a read on main reaches this writer, and
none that reached ADD_FAMILY_CONNECTOR, SET_AIR_TERMINAL_FLOW or REPORT_CONNECTOR_LOADS by identity moved.
**Still wrong, and not made worse:** "which family parameter drives this connector's flow" and "which
parameter is the connector flow associated with" are questions, and reach this writer - on main they reached
SET_AIR_TERMINAL_FLOW and ADD_FAMILY_CONNECTOR, also writers. No read in the library answers them.

**2026-09-29, version 2: the review agent's four points ([row 5b-260](../FRAGMENT-ISSUES.md)).** Codex's usage limit
stopped a third review of [PR #356](https://github.com/Ajmalpshaik/Heron-AI/pull/356), and a review agent read the final code instead: no P1, four P2s, left for this
follow-up. **Three are fixed in the code, compiled on every release from 2020 to 2027, and not yet run on a
family:** every system classification Revit has is accepted but Undefined, so `Fitting` and `Global` - which the
refusal's own inventory could print - are no longer refused, and "Fire Protection Wet" reads as `FireProtectWet`;
with `category=all` and two links, the elements left out are said to *"lack at least one of"* the two and are named,
grouped by what each one lacks - in the finding, and in the refusal when "all" leaves nothing; and *"unless its Flow
Configuration is Preset"* is said only of a connector's own Flow, found by Revit's id for it. **The fourth is not
changed, because nobody has measured it** (BD5): if a connector's Width, Height or Diameter reads as a Duct Size or
Pipe Size, a Length family parameter is refused for it. RevitAPI.xml says Revit throws when the two types differ, so
the only unknown is whether Revit counts a Length and a Duct Size as one type. The code changed, so version 1's proof
no longer describes it: the card is version 2 and DRAFT until BD6, and version 1's proof block stays in it as a
record. **None of version 2 has met Revit:** the session that wrote it ran in the cloud, and the bridge is a Windows
named pipe. **Routing, measured on scratch stores, main against this branch:** `check-routing`'s keyword report moved
only for the better - one more declared sentence first by words, and "is this connector supply or return" first to
REPORT_CONNECTORS where this card took it - and `check-intrusion` moved one sentence on an unrelated tool. A longer
version note in the card's `purpose` had cost two sentences their top-3 place by nearness and moved "export the
quantities out" from one export tool to another, so the note in the card is one line and the detail is here.

> **2026-10-18 - where the card stands now, read off disk.** Version 2 is PROVEN: signed by Ajmal PS on
> 2026-10-03 with the family-editor proofs of PR #395, on a scratch family with Project1 as the negative - the
> `proof:` block in [its card](../../brain/fragments/link-family-parameter/fragment.yaml), fingerprint
> `98be486c00c237c2`. So *DRAFT until BD6* above describes 2026-09-29. That run was not BD6's: neither BD5's
> measurement nor BD6's refusals (a) to (c) on the fan coil family is recorded as run, so both rows stay open.

| # | Check | Expected |
|---|---|---|
| ~~**BD1**~~ | By hand, the second route. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **DONE 2026-09-29, by the owner's own hand-setting rather than a second look.** |
| ~~**BD2**~~ | The two legs for `link-family-parameter` (D-30) - signed 2026-09-29. With the family open in the… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `PASS` on `changed`: 1 moving the supply connector's Flow to `Designed_Supply_Air_Flow`… |
| **BD3** | **From a chat, once merged.** The card is NEW: since [row 5b-406](../fragment-issues/section-5b-rows-401-425.md) the first lookup after the main checkout is fast-forwarded adds it to the shared store, in a chat started after that change merged - one started before still needs `python brain/heron_scope.py --rebuild` from the main checkout. Then with the family in front: `heron_lookup` "link the supply connector flow to Actual_Supply_Air_Flow", and `revit_change LINK_FAMILY_PARAMETER` with `category=Duct Connector`, `system=Supply Air`, `links=Flow=Actual_Supply_Air_Flow` | The lookup names LINK_FAMILY_PARAMETER by identity. The change answers `changed 0`, `alreadyLinked 1` and prints `linkReport` WHOLE - *"Duct Connector (Supply Air) id 930423: Flow already linked to Actual_Supply_Air_Flow ..."* - and adds nothing that changes the family to Revit's undo list |
| **BD4** | **Revit 2020 and Revit 2027.** A parameter's kind is read through `Definition.ParameterType` and `LabelUtils.GetLabelFor` on 2020 and 2021, and `GetDataType` and `GetLabelForSpec` from 2022 - only 2024 has run. On a copy of any family with a duct connector, in each release: the read, and `Flow=` a length parameter - both with `--write` and no `--apply`, rolled back ([row 5b-350](../fragment-issues/section-5b-rows-326-350.md)). **NEEDS REAL REVIT 2020 and 2027** | The read answers "already linked" or "not linked" per connector; the length refused naming Length and the connector's flow kind in that release's words. A refusal that names a kind that could not be read means the reflection missed that release |
| **BD5** | **Measure a connector's size link BEFORE anything is changed for it - [row 5b-260](../FRAGMENT-ISSUES.md), point 1. NEEDS REAL REVIT 2024**, the fan coil family open in the Family Editor from "heron ai bulding". (a) Rolled back, and a record kept apart from the proof's: `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate --in "TRG_MECH_EQP_Fan Coil Unit_FCU_R0" link-family-parameter --write --out <a scratch file> --set "category=Duct Connector" --set "system=Supply Air" --set "links=Width=Unit_Length" --negative-set "category=Duct Connector" --negative-set "system=Supply Air" --negative-set "links=Flow=Unit_Length" < /dev/null` - `--write` and no `--apply`, so whatever it does is undone; `Diameter` in place of `Width` if that connector is round. (b) By hand, as BD1: select the supply duct connector, press the button at the end of its Width row in Properties, read which parameters the Associate Family Parameter dialog offers, and Cancel | (a) is either **refused naming Width's kind beside "(Length)"** - the kind Revit gives the connector's size, in its own words - or it **reaches Revit**, which makes the link inside the group and rolls it back, printing how Width stands: then the kinds agree, the review's point does not arise on this family, and that rolled-back run is Revit's own answer. (Written for a run with no `--write`, where this outcome was Revit refusing the link for want of a transaction; the command line refuses that for a MODIFY fragment since 2026-10-17 - [row 5b-350](../fragment-issues/section-5b-rows-326-350.md).) **Width reads Duct Size and (b) offers `Unit_Length`:** the refusal *"Revit links two parameters only when they hold the same kind of value"* is untrue here, and the code changes before BD6 - the length sizes read as one kind, or a mismatch of the same storage left to Revit, which throws and is rolled back. **(b) does not offer it:** the refusal is right, and nothing changes |
| **BD6** | **Re-prove version 2 on the same family - [row 5b-260](../FRAGMENT-ISSUES.md). NEEDS REAL REVIT 2024**, the family open from "heron ai bulding", and only after BD5 and any change it calls for: a change under `impl/` after this run makes it stale in turn. `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate --in "TRG_MECH_EQP_Fan Coil Unit_FCU_R0" link-family-parameter --write --set "category=Duct Connector" --set "system=Supply Air" --set "links=Flow=Designed_Supply_Air_Flow" --negative-set "category=Duct Connector" --negative-set "system=Supply Air" --negative-set "links=Flow=Unit_Length" < /dev/null` - no `--out`, so the record lands where `brain/heron_validate.py accept` reads it. Then the same `validate`, each with `--out` to a scratch file, `--write` and no `--apply` - rolled back; not without `--write`, which the command line refuses for a MODIFY fragment since 2026-10-17 ([row 5b-350](../fragment-issues/section-5b-rows-326-350.md)) - and a `--negative-set` that is refused: (a) `category=all`, `system=all`, `links=Flow=Actual_Supply_Air_Flow; Material=Casing_Material`; (b) `category=Duct Connector`, `links=Flow=Actual_Supply_Air_Flow`, with `system=Fitting`, then `system=Fire Protection Wet`; (c) if a connector's Flow Configuration is not Preset, its Flow, and any read-only connector parameter other than Flow. Last, the read-back: `category=Duct Connector`, `system=Supply Air`, `links=Flow=Actual_Supply_Air_Flow`, and `system=Return Air`, `links=Flow=Actual_Return_Air_Flow` | The proof: *"Flow Actual_Supply_Air_Flow -> Designed_Supply_Air_Flow"*, changed 1; `Unit_Length` refused naming Length and Air Flow, changed 0; Revit reports the group ROLLED BACK both times. (a) refused before anything changes, naming which of the two each element lacks - the extrusions "Flow", the duct connectors "Material". (b) refused as nothing matching on that system, with what the family has - never *"No system classification is called"*. (c) the Flow refusal carries *"unless its Flow Configuration is Preset"*, the other does not. The read-back: both *"already linked"*, changed 0 - supply on `Actual_Supply_Air_Flow`, return on `Actual_Return_Air_Flow` - and nothing saved, loaded or kept. Then `python brain/heron_validate.py draft link-family-parameter --from brain/proof-drafts/runs/link-family-parameter.json`, BD1's text - version 1's `second_route` - into the draft, and **only on the owner's word**, "sign it": `python brain/heron_validate.py accept link-family-parameter --by "Ajmal PS"` and `heron-status: PROVEN` **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901)) - OBSOLETE AS WRITTEN, not struck:** it re-proves and signs `link-family-parameter` version 2. The card is PROVEN version 7 now (2026-11-24, *TRG_Mechanical Equipment_Air Handling Unit_DX_SKM MAH-0202S2*, Revit 2020; a Revit 2024 entry from 2026-11-12), so the signing step is overtaken; the measured cases (a) to (c) have not been run on version 7. BD5 - whether Revit counts a Length and a Duct Size as one kind (row 5b-260 point 1) - is still owed and is not answered by either proof. |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `LINK_FAMILY_PARAMETER` reads PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS,
2026-11-12, on Heron Link Detail Test (1,503 elements), Revit 2020, session 33000; a `proof.releases` entry adds Revit
2024 (2026-11-12, Ajmal PS). So where this page calls a card named here DRAFT, or says nothing has run in Revit, that
was true when it was written and is out of date as a statement about the card. Whether BD3 to BD6 were what that proof
ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written in a cloud session with no Revit - nothing below has been run. Kept, ticked or struck: nothing. Work on a **copy** of the fan coil family (`TRG_MECH_EQP_Fan Coil Unit_FCU_R0`), never the one in "heron ai bulding".

- **BD3 - chat, Revit 2024**, the family open in the Family Editor. Type: *"link the supply connector flow to Actual_Supply_Air_Flow"*. Pass: the reply names LINK_FAMILY_PARAMETER; it answers changed 0, already linked 1, and prints the link line whole - "Duct Connector (Supply Air) id 930423: Flow already linked to Actual_Supply_Air_Flow ...". Look at Revit's Undo list: nothing new on it. Fail: a different tool, or anything changed.
- **BD4 - Revit 2027, the job file** (a copy of the same family, opened in 2027): `python tools/batch-prove.py tools/jobs/link-family-parameter-fcu-2026-09-28.yaml --release 2027 --session <2027 pid>`. Pass: positive changed 1, negative refused naming Length and Air Flow in 2027's words. Fail: a refusal naming a kind that could not be read.
- **BD4 - Revit 2020, chat**, a copy of any family with a duct connector. Type: *"link the supply duct connector's Flow to <a Length parameter of that family>"* - press **Discard** if the box shows. Pass: refused naming Length and the connector's flow kind. Then *"link the supply duct connector's Flow to <the flow parameter it already uses>"*. Pass: "already linked", changed 0.
- **BD5 - Revit 2024.** (a) is the command written in its row, unchanged (`--write`, no `--apply`, `--out` to a scratch file). (b) by hand: select the supply duct connector, press the small button at the end of its Width row in Properties, read which parameters the Associate Family Parameter dialog offers, press **Cancel**. Write down: what kind (a) says Width is, and whether (b) lists `Unit_Length`.
- **BD6 (a) to (c) - Revit 2024, on the card's version 7**, each the `validate` written in its row with `--out` to a scratch file, `--write`, no `--apply`. Pass: (a) refused naming what each element lacks; (b) refused with what the family has, never "No system classification is called"; (c) the Flow refusal carries "unless its Flow Configuration is Preset". The signing step in BD6 is overtaken (card PROVEN v7) - do not sign from this row.

## Ready to run (2026-12-09)

*Written by session J1, a cloud session with no Revit, from this file's rows and the cards - **nothing here was run**. Scratch copies only, never a live project. Record each result in this file's own row, as the row says; tick nothing here.*

**BD5 - measure a connector's size link** (issue #901, row 5b-260). Revit **2024**, the fan coil family open in the Family Editor from "heron ai bulding" - a scratch copy.
- **(a) From a terminal** - the row's own command, unchanged: `HERON_CLIENT_ID=heron-pc python mcp/client/heron_bridge_client.py validate --in "TRG_MECH_EQP_Fan Coil Unit_FCU_R0" link-family-parameter --write --out <a scratch file> --set "category=Duct Connector" --set "system=Supply Air" --set "links=Width=Unit_Length" --negative-set "category=Duct Connector" --negative-set "system=Supply Air" --negative-set "links=Flow=Unit_Length" < /dev/null` (`Diameter` for `Width` if that connector is round).
- **(b) By hand:** select the supply duct connector, press the button at the end of *Width* in Properties, read which parameters the Associate Family Parameter dialog offers, **Cancel**.
- **Answer:** (a) refused naming Width's kind beside "(Length)", or reached Revit and rolled back. **If (b) offers `Unit_Length`,** Heron's refusal is untrue here - record it on row 5b-260. **If (b) does not offer it,** the refusal is right.
