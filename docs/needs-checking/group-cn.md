# Needs checking — Group CN

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CN - reload a family over the loaded one: LOAD_FAMILY version 2 (2026-10-06)

**Tracked as GitHub issue [#980](https://github.com/Ajmalpshaik/Heron-AI/issues/980) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

`LOAD_FAMILY` version 2 reloads a family that is already in the project or family document:
`reload=true` is Revit's *Overwrite the existing version*, and `reload=true` with `overwriteValues=true` is
*Overwrite the existing version and its parameter values*. Without `reload` a loaded family is still refused
by name. Built for [row 5b-347](../fragment-issues/section-5b-rows-326-350.md) under
[D-114](../decisions/D-114.md): the add-in supplies the ambient need `familyLoadOptions`, so **nothing here
can run until the add-in is redeployed** for every Revit release and Revit restarted.

**Compiled 2020 to 2027** (`tools/check-fragments-compile.py`, every fragment ok; the add-in built for all
eight releases). [`tests/test_fragment_ambient.py`](../../tests/test_fragment_ambient.py) holds the add-in
and the brain to the same ambient names and the `reload` switch to off-unless-typed. **Nothing has run in
Revit.** The proof is on scratch families made for it, never on the owner's `GM_PipeSupport_*` files.

| # | Run | Look for |
|---|---|---|
| **CN1** | Make scratch family A (one type, a length parameter) and save it; load it into scratch family B with `load-family --write` | **Not run.** `created` set, `reloaded` "no - ... loaded new", A's type in `typesAdded` |
| **CN2** | Edit A (change the parameter's value, add a second type), SAVE it; in B run `familyPath=<A> reload=true`, rolled back | **Not run.** `reloaded` "version", the old type in `typesKept`, the new type in `typesAdded`; the old type's value still B's (Overwrite the existing version keeps them) |
| **CN3** | CN2 with `overwriteValues=true` | **Not run.** `reloaded` "version and values"; the old type's value reads back as A's file |
| **CN4** | the negative: CN2's arrangement with `reload` left off | **Not run.** REFUSED naming A, saying reload=true would overwrite it; nothing loaded |
| **CN5** | `reload=true` with A unchanged since the last load | **Not run.** refused: same version, nothing to overwrite, SAVE an edit first. Whether Revit returns false or true here is what this row measures |
| **CN6** | A material in A sharing a name with one in B, a different colour | **Not run.** the material listed in `materialsChanged` as before -> after (the 2026-09-16 Copper case) |
| **CN7** | a SHARED nested family, reloaded into a host | **Not run.** `OnSharedFamilyFound` reached (`FamilySource.Family`), the file's version taken |
| **CN8** | the same into a PROJECT, then on Revit 2020 and 2027 | **Not run.** the same answers |
| ~~**CN9**~~ | the signature | **Owed** - on the owner's word only **Struck 2026-11-13:** signed - `LOAD_FAMILY` PROVEN at version 3, `proof:` dated 2026-10-07 by Ajmal PS, fingerprint `c8b1a12395f8b156`, in its `fragment.yaml`. That signature is what this row asked for; it does not stand for any other row of this group. |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run.

Two NEW scratch families, as the job file's header says: *Heron CN Reload A* (one type T1, type length *Heron CN Len* = 100, saved to `%TEMP%\heron-work\j7\`) and *Heron CN Reload B* in front. Every hand line below is run in Git Bash from the Heron folder with `HERON_CLIENT_ID=heron-pc`, `< /dev/null`, and `A="<A's full path>"`; each is rolled back and writes its record to `%TEMP%\heron-work\j7\`, never over the card's proof. `load-family` is PROVEN on 2020, so on 2020 these are hand lines, not a batch.

| # | Do | Pass | Fail |
|---|---|---|---|
| CN1 | B with nothing loaded: `python mcp/client/heron_bridge_client.py validate --in "Heron CN Reload B" --out "$TEMP/heron-work/j7/cn1.json" --write --set "familyPath=$A" --negative-set "familyPath=C:\nope\none.rfa" load-family` | `created` set, `reloaded` "no - ... loaded new", T1 in `typesAdded`; negative refused, nothing loaded | anything else, or B holds A afterwards |
| set-up | In the chat: *"Load the family Heron CN Reload A into this family."* - press **Keep**. Then open A, set Heron CN Len to 200, add a type T2, **save** A, close it | - | - |
| CN2 + CN4 | `validate --in "Heron CN Reload B" --out "$TEMP/heron-work/j7/cn2.json" --write --set "familyPath=$A" --set reload=true --negative-set "familyPath=$A" --negative-set reload=false load-family` | positive `reloaded` "version", T1 in `typesKept`, T2 in `typesAdded`, T1's Heron CN Len still 100; negative REFUSED naming A and saying reload=true would overwrite it | a value of 200 on T1, or the negative loads |
| CN3 | CN2's line with `--set overwriteValues=true` (out `cn3.json`) | `reloaded` "version and values"; T1's Heron CN Len reads 200 | 100 on T1 |
| CN5 | In the chat: *"Reload Heron CN Reload A into this family and overwrite the existing version."* - **Keep**. Then CN2's line again (out `cn5.json`) | refused: same version, nothing to overwrite, save an edit first. Write down Revit's own return (false or true) from the reply | a reload reported as done |
| CN6 | Add a material *Heron CN Copper* to A (red) and one of the same name to B (blue); save A; CN3's line (out `cn6.json`) | `materialsChanged` lists *Heron CN Copper: blue -> red* | the change not listed |
| CN7 | Tick **Shared** on A (Family Category and Parameters), save, load A into B (Keep) and B into a new scratch project; edit A, save; in the project run CN2's line with `--in "<project>"` | the add-in log shows `OnSharedFamilyFound` reached (`FamilySource.Family`) and the file's version taken | the shared nested family keeps its old version |
| CN8 | A new scratch project: CN1 and CN2's lines with `--in "<project>"`. Then Revit 2027: the arrangement again, and `python tools/batch-prove.py tools/jobs/j7-cn-load-family-reload-2026-12-09.yaml --release 2027 --session <pid>` | the same answers as above | any answer that differs - record it |
