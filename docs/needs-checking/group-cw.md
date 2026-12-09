# Needs checking — Group CW

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CW - a family's forms picked by id, kind or material, to select or delete (2026-10-08)

**Tracked as GitHub issue [#978](https://github.com/Ajmalpshaik/Heron-AI/issues/978) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

The form tools (`CREATE_FAMILY_EXTRUSION`, `_REVOLUTION`, `_BLEND`, `_SWEEP` and the rest) answer with each
form's id as `formId`, and on 2026-10-08 the owner, building a family in Revit 2024, needed several of those
forms SELECTED to delete or edit them - and Heron had no way ([row 5b-370](../fragment-issues/section-5b-rows-351-375.md)).
`SELECT_BY_MATERIAL` with `categories=Generic Models` in a Generic Model family answered *0 of 0 scanned*;
`SET_SELECTION` and `DELETE_ELEMENTS` take what is selected; `FILTER_ELEMENTS_BY_ID` refuses typed ids by
design.

**What was built.** New `SELECT_FAMILY_FORMS` (FRG-SEL-034, DRAFT, READ): forms of the family open in the
Family Editor, by the ids the form tools gave back, or by kind and side as `REPORT_FAMILY_FORMS` narrows
("all", "void", "solid, revolve"); an id that is not a form of this family refuses the WHOLE call, every bad
one named, and nothing is carried. Its forms go on to `SET_SELECTION` or `DELETE_ELEMENTS` with
`expect_from select-family-forms` - both PROVEN and NOT touched. `SELECT_BY_MATERIAL` becomes version 3
(still DRAFT): in a family it scans every form whatever the category list says.

**Why a form never passed a category filter, measured 2026-10-08 (Revit 2024, a scratch probe kept outside
the repository, read only):** a form with no subcategory has `Category` **null**; a form on a subcategory
has the SUBCATEGORY as its category ("Ring", id 2944, parent Generic Models). Neither passes a filter for
`Generic Models`. A form whose Material field is <By Category> answers `GetMaterialIds` with nothing.

Compiled for Revit 2020 to 2027 on 2026-10-08. **Every run below was on Revit 2024, session 9240, in
`FormSelectProof`** - a family made for this group by `CREATE_FAMILY_DOCUMENT` from *Metric Generic Model*,
saved to `%TEMP%\heron-work\form-select-18b06da1\FormSelectProof.rfa`, never one of the owner's open
families. Kept in it, unsaved: a solid extrusion (`...-00000b64`, Glass), a void extrusion (`...-00000b6b`)
and a solid revolve (`...-00000b70`, subcategory Ring) - every id starts
`f1a0a03f-f7c5-41b6-ac99-cf8e6dd840de`. The job file is
[`family-forms-by-id-2026-10-08.yaml`](../../tools/jobs/family-forms-by-id-2026-10-08.yaml).

With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null`
on every line.

| # | Run | Look for |
|---|---|---|
| ~~**CW1**~~ | validate --in "FormSelectProof" select-family-forms --set "forms=<b64>, <b70>" --negative-set… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | positive: `elements` 2, solid extrusion ...b64 \|\| solid revolve ...b70, `scanned` 3. |
| ~~**CW2**~~ | validate --in "FormSelectProof" select-by-material --set materialName=Glass --set… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | positive: `elements` 1 (the extrusion), 1 of 3 scanned, and the family line - all 3 forms… |
| ~~**CW3**~~ | `fragment --in "FormSelectProof" select-family-forms --set forms=void`; then `forms=revolve, void` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `elements` 1, the void alone; then 0 with nothing refused - 3 looked at, none a void… |
| ~~**CW4**~~ | `forms=cylinder`; then `forms=void, <b6b>` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | refused - neither an id in this family nor a kind or side; then refused - ids OR kind and… |
| ~~**CW5**~~ | `fragment --in "Project2" select-family-forms --set forms=all` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `notAFamily` true, refused, `elements` 0. |
| ~~**CW6**~~ | the job it exists for: CW1's positive, then `fragment --in "FormSelectProof" set-selection --expect-from select-family-forms`, then `read-selection` | `selectedCount` 2, and the read-back the same two - element numbers 2916 and 2928, which are b64 and b70. **RAN 2026-10-08.** The window in front was another family, so it was reached by name; **OWED:** the owner to bring FormSelectProof in front and see the two highlighted **OBSOLETE 2026-12-09 (A6, a cloud audit) - `select-family-forms` is DEPRECATED, merged into `REPORT_FAMILY_FORMS` on 2026-11-01 (its `deprecated:` block, `brain/fragments/select-family-forms/fragment.yaml`); handing forms on to SET_SELECTION is now that card's, PROVEN at version 8 (signed 2026-12-04, qs-free, Revit 2020), whose positive records the forms handed on as `elements`. The owner's look is CW9.** |
| ~~**CW7**~~ | forms=<b6b>, then fragment --in "FormSelectProof" delete-elements --write --expect-from… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | ROLLED BACK; `askedFor` 1, `deleted` 5, `alsoWent` 4 - the void and its sketch. |
| **CW8** | `SELECT_BY_MATERIAL` on a PROJECT, main's code and this branch's side by side | the same answer, no family line. **RAN 2026-10-08 on Project2** (8 categories, 3 scanned, 0 of 'Default'): identical. A project with real materials is **OWED** |
| **CW9** | the second route: Manage > Select by ID in FormSelectProof with 2916 and 2928, compared with what CW6 highlighted (now: what `REPORT_FAMILY_FORMS` with those two ids hands to SET_SELECTION - `select-family-forms`, which CW6 ran, was merged into it on 2026-11-01) | the same two forms. **OWED - the owner's eyes** |
| ~~**CW10**~~ | the signatures | `python brain/heron_validate.py accept select-family-forms --by "Ajmal PS"` and the same for `select-by-material`, on the CW1/CW2 records, on the owner's word only, after CW6 and CW9 **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - select-by-material is PROVEN at version 5, signed by Ajmal PS on 2026-11-26 (pt-ahu, Revit 2020), and select-family-forms was merged into report-family-forms on 2026-11-01 so its signature no longer applies; CW9 (the owner's eyes) stays owed** |
| **CW11** | CW1 to CW7 on **Revit 2020** and **2027** | The same answers. Every API member it calls reads the same 2020 to 2027 (api-surface) and both compile on all eight releases; what Revit DOES was measured on 2024 only - including the null category, which is the reason for version 3 |

**Through the chat** (`revit_read` / `revit_change`) the new capability needs its row in the shared
knowledge store, which the rebuild from main after merging gives it; until then `heron_resolve` answers
*Nothing provides SELECT_FAMILY_FORMS*.

**Routing, measured 2026-10-08 on scratch stores - not proof.** Against main's library, both search backends, 35 sentences: *select the forms with these ids in the family*, *select the voids in this family so I can delete them*, *select forms by their unique ids* and *delete the forms with these ids from the family* now reach it on both, where they reached `REPORT_FAMILY_FORMS`, `DELETE_ELEMENTS` or `SET_FAMILY_FORM_VISIBILITY`; no neighbour's own sentence moves. The first wording took *select by family name* from `SELECT_BY_FAMILY` and *how many forms are in this family* from `REPORT_FAMILY_FORMS`; reworded, both are back. **One moves the wrong way and is recorded, not tuned:** *get rid of these forms* - the sentence `DELETE_ELEMENTS` says to ASK about - reaches this card, where it reached `REPORT_FAMILY_FORMS` (trained) or `HIDE_ELEMENTS` (lexical); none of the three is that job, and this one changes nothing.

### Ready to run (2026-12-09)

**Written in a cloud session, no Revit - nothing here has run.** CW11's Revit 2027 half is a job file:
`python tools/batch-prove.py tools/jobs/form-select-release-cw-2026-12-09.yaml --release 2027` (dry run first;
its header has the arrangement and the three ids to type). Its Revit 2020 half is the cards' own proofs
(`report-family-forms` on qs-free, `select-by-material` on pt-ahu). The rest needs the chat or your eyes:

**CW8 - a project with real materials.** Open a scratch copy of a sample project that has walls of a named
material (a Revit sample's own, never a live project), in front. Type:

> Select every element made of Concrete - Cast-in-Place, in the walls and floors.

(use a material the project really has). **Pass:** a number above 0, the categories scanned named, and **no
family line** in the answer. **Fail:** 0 where the project plainly has that material, or a line about family forms.

**CW9 - the second route, by eye.** In `FormSelectProof` (the CW11 arrangement, kept), type:

> Report the forms with ids <solid extrusion id>, <revolve id> and select them.

Note which two highlight. Then clear the selection, Manage > Select by ID, type the same two element numbers,
OK. **Pass:** the same two forms highlight both times. **Fail:** a different form, or only one, either way.
