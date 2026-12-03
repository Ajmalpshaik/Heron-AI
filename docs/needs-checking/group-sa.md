# Needs checking — Group SA

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SA - open a model detached or with audit (ACTIVATE_DOCUMENT v4), and a list or key parameter written by its words with every refusal saying why (WRITE_ELEMENT_PARAMETERS v8) - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1696](https://github.com/Ajmalpshaik/Heron-AI/issues/1696) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** issue [#919](https://github.com/Ajmalpshaik/Heron-AI/issues/919), the owner's yes of 2026-12-03 to its
"Recommendation for Ajmal (Q2)" comment, for two rows. [Row 5b-475](../fragment-issues/section-5b-rows-451-475.md):
nothing opened a model detached from central or with audit. [Row 5b-1827](../fragment-issues/row-5b-1827.md): a wall's
Location Line written "Finish Face: Exterior", and again "2", came back refused with no reason (Revit 2024,
`Heron OC Tags`, [Group OC](group-oc.md) OC0 step 11). Built in a cloud container with no Revit (session B7):
[`activate-document`](../../brain/fragments/activate-document/fragment.yaml) version 4 takes `detach` (worksets kept)
and `audit` through Revit's ModelPath and OpenOptions overload, its detach prompt off, refuses a file already open and
detach on a file that is not workshared, and reads `detachedAfter` back from Revit.
[`write-element-parameters`](../../brain/fragments/write-element-parameters/fragment.yaml) version 8 writes a whole-number
parameter that shows words by one of its words - the choices read from the parameter itself, inside the job's
transaction, and put back before anything else, because Revit's API lists none - a key parameter by its Key Name, and
gives a reason for every element it turns down. Both were PROVEN and are DRAFT again, their old proofs kept on the cards
as the record. Both compile on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03); the rules are held in
`tests/test_open_detached_and_list_values.py`. **Nothing here has run in Revit.**

**Where:** Revit 2024 (any release will do; 2020 as well if at hand), the add-in from `main` once this merges
(`python tools/heron-ready.py`). **Scratch copies only, never a live project:** a workshared central saved as a scratch
copy (with no one else using it), a plain project that is not workshared, and a project with basic walls and rooms.
Each write is shown in Revit, which asks Keep or Discard.

| ID | Do this | Pass looks like |
|---|---|---|
| **SA1** | Another project in front. `ACTIVATE_DOCUMENT` with the CLOSED scratch central's path and `detach` true. Note the central file's time in Explorer first | `activated` true, `detachedAfter` TRUE, the detached model in front, and a finding that it was opened DETACHED with its worksets kept. The central file's time in Explorer has NOT moved, and no Revit dialog is left waiting. **FAIL:** `detachedAfter` false, a dialog waiting, or the central's time moved |
| **SA2** | `ACTIVATE_DOCUMENT` with a closed scratch project's path and `audit` true | `activated` true, the project in front, and a finding that Revit was asked to audit it - with NO claim of what the audit found. **FAIL:** the job hangs behind a dialog |
| **SA3** | *Negative.* `detach` true with the path of a project ALREADY OPEN - once in front, once behind | `activated` false, `problem` "already open", a finding to close it first, and NOTHING brought forward (`wasAlready` false). **FAIL:** the open project brought forward, or "detached" said of it |
| **SA4** | *Negative.* `detach` true with the path of the closed project that is NOT workshared | `activated` false, `problem` "not workshared", nothing opened. **FAIL:** the file opened |
| **SA5** | Neither option: `ACTIVATE_DOCUMENT` with a family in front and the project's path (version 3's case) | As version 3: `activated` true, the project in front, `detachedAfter` false and no line about detach or audit |
| **SA6** | One basic wall drawn on Wall Centerline. `WRITE_ELEMENT_PARAMETERS` `parameterName` "Location Line", `value` "Finish Face: Exterior"; Keep. Again on a second wall with "finish face exterior". Read each wall's ends with `REPORT_LOCATION` before and after | `written` 1 each; Properties shows Location Line = Finish Face: Exterior; the wall's faces have NOT moved (Revit moves its location line, not the wall); the Undo list has ONE Heron entry for each. **FAIL:** `written` 0, a wall moved, or two undo entries |
| **SA7** | *Negative.* The same wall: `value` "2", then "Middle" | `written` 0, the wall in `refused`, and a finding naming the value and EVERY choice Revit shows (Wall Centerline, Core Centerline, Finish Face: Exterior, ...). Location Line in Properties EXACTLY as before and the wall where it was - reading the choices put it back. **FAIL:** a refusal with no reason, or Location Line changed |
| **SA8** | Rooms, and a key schedule keyed on "Room Style" with a key "Office A" (`CREATE_KEY_SCHEDULE`, `ADD_KEY_SCHEDULE_ROWS`). `WRITE_ELEMENT_PARAMETERS` `parameterName` "Room Style", `value` "Office A"; then *negative*, `value` "Nope" | First: `written` = the rooms handed in, Properties shows Room Style = Office A. Second: `written` 0, `refused`, and a finding naming the key schedule and its keys. **FAIL:** a room changed by "Nope" |
| **SA9** | Every refusal says why. On walls: `parameterName` "Length" (read-only), "No Such Name" (absent), "Type Mark" (on the type) | One finding each: READ-ONLY; no parameter called that; and for Type Mark that they carry it on their TYPE. **FAIL:** any of them refused with no line |
| **SA10** | Write, once SA1 to SA5 pass: a proof for `activate-document` version 4, SA1 its positive case and SA3 its negative; once SA6 to SA9 pass, a proof for `write-element-parameters` version 8, SA6 positive and SA7 negative - each signed by the owner, and each card promoted | Both cards PROVEN at their new versions |
