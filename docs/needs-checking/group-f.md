# Needs checking — Group F

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group F — Steps 1-5 are no longer proven on this build

**Tracked as GitHub issue [#968](https://github.com/Ajmalpshaik/Heron-AI/issues/968) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**This group got more important on 2026-08-28, and it is not a leftover any more.**

Steps 1, 4 and 5 were proven in real Revit — but against a build that no longer exists. Step 6 modified
six files that those proofs covered:

| File | Belongs to | What changed |
|---|---|---|
| `HeronApplication.cs` | Step 1 | a third ribbon button |
| `Commands.cs` | Step 1 | the Emergency Stop command |
| `HeronConfig.cs` | Step 1 | `write.enabled` declared |
| `heron_bridge_client.py` | Step 1 | the response deadline is now derived, not constant |
| `RevitOperations.cs` | Step 4 | the gate, and a shared category resolver |
| `heron_mcp_server.py` | Step 5 | three new tools and a health rollup |

None of those changes has been compiled. **A proof against an older build is not a proof of this one**,
so until F3 passes, "Steps 1 to 5 are proven" describes history rather than the current code.

| ID | Do this | Pass looks like |
|---|---|---|
| **F1** | Restart Claude Code, ask to select ducts | The answer names the **session** as well as the document. Both models being called `Project1` is why |
| ~~**F2**~~ | Launch Revit 2027 | Unknown. The owner says his install does not work — find out whether that is the install or Heron **ANSWERED - struck 2026-12-03 (R1, a cloud session, no Revit; issue #968): it is not Heron.** Heron has run in Revit 2027 since: [EL7](group-el.md) (a family loaded, 35 elements added, no dialogs, rolled back), [EZ4](group-ez.md) (a runaway stopped `ran_too_long` at 50 s, rollback confirmed, `ping` 0 ms), [ET11](group-et.md) (CREATE_LEVEL kept and discarded in the Keep or Discard box) and [EO7](group-eo.md). None reproduces *"his install does not work"*. Nothing was run again. |
| **F3** | Re-run everything in [`HANDOVER.md`](../HANDOVER.md) §3 once, in one sitting | All still true against the current build |
