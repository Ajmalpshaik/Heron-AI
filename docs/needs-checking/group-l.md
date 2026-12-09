# Needs checking — Group L

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group L — linked models (needs Revit and a model that links something)

**Tracked as GitHub issue [#991](https://github.com/Ajmalpshaik/Heron-AI/issues/991) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

`HERON-REVIT-LNK-015` — [`revit/Heron.Revit.Addin/RevitLinks.cs`](../../revit/Heron.Revit.Addin/RevitLinks.cs).
Compiles on 2020–2027, 0 warnings, 2026-09-15. **Never run.** Read-only, so nothing here can damage a
model — but every claim below is a claim about an API surface, not about behaviour.

Use a real job file: one with an architectural or structural link, and ideally one broken link.

| ID | Do this | Pass looks like |
|---|---|---|
| **L1** | Open a model with links and ask Heron *"what links does this model have?"* | Every link in Manage Links is listed, with the same names. A link Revit shows and Heron does not is the finding |
| **L2** | Compare `hostElements` against `count_elements` for the same model | **The same number.** If they differ, one of the two collectors is not doing what its comment says |
| **L3** | Unload one link in Manage Links, ask again | That link reads `unloaded` and its element count reads **not known**, never `0`. Revit's own Manage Links still shows it as unloaded afterwards — Heron must not have reloaded it |
| **L4** | Rename or move a linked file on disk, reopen the host, ask again | The link reads `not found`. This is the status a real job hits most often |
| **L5** | A model with one link placed twice | `linkTypes` is 1 and `placements` is 2. They are different facts and the answer must not merge them |
| **L6** | A nested link (a link inside a link) | It is listed and marked `[nested]`. A nested link is not attached to this model, so *"reload it"* is answered somewhere else |
| **L7** | Check the path shown | It matches what Manage Links shows — including the `RSN://` or BIM 360 form for a server model, not a raw internal path |

---

### Ready to run (2026-12-09)

*Written 2026-12-09 (J10, a cloud session, no Revit; nothing was run).* This group reads Heron's own links tool, not a
fragment card, so there is no job file - every row is a chat question and a look at Manage Links. Read only. Use a
SCRATCH copy of a model that links something - `Snowdon-scratch_ajmal.al` (Revit 2024, six links) - and, for L3 and L4,
a copy you can break.

- **L1** - type: *"What links does this model have?"* Look at Manage Links beside it. Pass: every row there is in the
  answer with the same name. Fail: a link Revit shows that Heron does not.
- **L2** - then type: *"How many elements are in this model?"* Pass: the same number as the links answer's
  `hostElements`.
- **L3** - in Manage Links, Unload one link. Ask L1's question again. Pass: that link reads *unloaded* and its count
  *not known*, never 0; Manage Links still shows it unloaded afterwards.
- **L4** - close the copy, rename one linked file on disk, reopen, ask again. Pass: that link reads *not found*.
- **L5** - copy one link instance (Ctrl+C, Paste) so one link is placed twice. Ask again. Pass: `linkTypes` 1 and
  `placements` 2 for it. Ctrl+Z after.
- **L6** - needs a link that holds a link of its own (Attachment) - OWNER: name a model that has one. Pass: the nested
  link is listed and marked *[nested]*.
- **L7** - compare each path shown with Manage Links' Saved Path column. Pass: the same text; a server model shows its
  `RSN://` or cloud form.
