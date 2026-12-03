# Needs checking — Group SJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in this
> file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back into the
> register for every tool that reads the register.

## Group SJ - CHECK_MINIMUM_CLEARANCE version 6 and FIND_NEAREST_ELEMENTS version 3: a second set by ids, `against` - DRAFT until proved (2026-12-03)

**Tracked as GitHub issue [#1716](https://github.com/Ajmalpshaik/Heron-AI/issues/1716) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the owner's answer on issue [#917](https://github.com/Ajmalpshaik/Heron-AI/issues/917), 2026-12-03, accepting
the recommendation for [row 135](../fragment-issues/section-5-rows-126-150.md): *"Add an optional second set by ids,
the same way Find Clashes takes "against", to check-minimum-clearance and find-nearest-elements. One set stays the
default."* Both cards were PROVEN; their C# changed, so both are DRAFT until one Revit run each (D-30):

- `CHECK_MINIMUM_CLEARANCE` version 6 - `against`, element ids from the request (the selection, as Find Clashes
  takes it; left out, `none`). Given, every element handed in is measured against those ids' elements only - the
  pairs WITHIN the set handed in are not measured - and the first findings line after the count says *"Second set:
  the N element(s) given in `against`"*. Left out, version 5's answer exactly, *"Second set: `targets`"*.
- `FIND_NEAREST_ELEMENTS` version 3 - the same `against`; given, the nearest is searched among its elements only.
  New `measuredAgainst` says which second set was searched. `doc` is a new ambient need, to look the ids up in.

An id in `against` that is not in this model is counted and said - never dropped in silence, and never a reason to
measure the one set against itself instead. Each card's `tests/cases.yaml` holds the cases, each marked *Group SJ*;
these rows are the run.

**What is done and what is not.** Built and compiled for 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-12-03), on Linux with no Revit. `tests/test_second_set_by_ids.py` holds the card and the C# as text. **Never
run in Revit.** Not known until a run: that `against: selected` binds the selection while `elements` comes from a
filter in the same call, through `revit_read` - the binder's rule is Find Clashes' `against`, which is PROVEN on it.

**The model: scratch, never a working one** - Revit 2024 or 2020. `sj-scratch`: new from the mechanical template.
Two ducts `D-1`, `D-2` side by side 50 mm apart, a beam `B-1` 80 mm above `D-1` and 400 mm above nothing else, and
three air terminals `T-1` to `T-3` with two FCUs `F-1`, `F-2` placed so `F-1` is nearest `T-1` and `T-2`, and `F-2`
nearest `T-3`. Write each element's id here before the run.

| ID | Do this | Pass looks like |
|---|---|---|
| **SJ1** | **Negative, first.** `CHECK_MINIMUM_CLEARANCE` on Ducts, `against` left out, `defaultClearance` 100 | Version 5's answer: the `D-1` - `D-2` pair at about 50 mm; *"Second set: `targets`"*. Nothing about `against` changes a run that does not name it |
| **SJ2** | Select `B-1`. `CHECK_MINIMUM_CLEARANCE` on Ducts, `against` selected, `defaultClearance` 100 | ONE pair, `D-1` to `B-1`, about 80 mm against 100; the `D-1` - `D-2` pair NOT reported; *"Second set: the 1 element(s) given in `against`"*. Check the 80 mm against a section |
| **SJ3** | **Negative.** The same with `defaultClearance` 50 | `tooClose` empty, `pairsChecked` 2 - checked, and clear. Never *"fewer than two measurable elements"* |
| **SJ4** | **Negative.** `FIND_NEAREST_ELEMENTS` on the three terminals, metric `centre`, `against` left out | Version 2's answer - each terminal's nearest is another terminal; `measuredAgainst` names `targets` |
| **SJ5** | Select `F-1` and `F-2`. `FIND_NEAREST_ELEMENTS` on the three terminals, metric `centre`, `against` selected | `T-1` and `T-2` paired with `F-1`, `T-3` with `F-2` - never a terminal; `measuredAgainst` *"the 2 element(s) given in `against`"*. Check two by eye on the plan |
