# Needs checking — Group SO

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-04 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group SO - a chat asking to sync with central, with Changes on and Publish off - NOT RUN IN REVIT (2026-12-04)

**Tracked as GitHub issue [#1014](https://github.com/Ajmalpshaik/Heron-AI/issues/1014) since 2026-11-16, as its item WN-76** - tick WN-76 in that issue when SO1 is done. Every result stays in this file.

**Why:** moved here on 2026-12-04 from the earlier-brain plan's PC page (`work-notes/plans/earlier-brain/05-pc-proving.md`, its §3 row *PR #299*), when that folder was retired under [row 5b-2146](../fragment-issues/row-5b-2146.md) (issue [#1712](https://github.com/Ajmalpshaik/Heron-AI/issues/1712)). The check was written for PR [#299](https://github.com/Ajmalpshaik/Heron-AI/pull/299) of 2026-09-22 (row 5b-155): `revit_change` never called `risk_refusal`, so with Changes on a chat could run a PUBLISH or ADMIN fragment the command line refused. **The code has moved on since, and this check is written against it as read on 2026-12-04:** since [D-106](../decisions/D-106.md) `revit_change` calls `bridge.risk_refusal(root, folder, switched=True)` (`mcp/server/heron_mcp_server.py`), which lets a PUBLISH or ADMIN fragment through the client, and the add-in refuses its operation unless the owner's own switch for that level - **Publish** for `SYNC_WITH_CENTRAL` - is on. An unreadable or unknown risk is still refused in the client, before anything is sent. Never run in Revit in either shape.

**A scratch copy of a workshared central, never a project anyone works on.** If the refusal fails, the sync happens - so the central is a throwaway.

| # | Check | Expected |
|---|---|---|
| **SO1** | Heron's Settings: **Changes on, Publish off**. In a chat, on a local copy of a scratch central: *"sync with central"*. Then, in the same chat, one ordinary PROVEN change (rename one view), and Undo it. **Negative:** the same sync asked with **Changes off** | The sync is **refused, and the refusal names the Publish switch**; Revit's Synchronize log shows **no** sync from this session; the central's file time is unchanged. The ordinary change then runs and is kept as one undo. With Changes off the sync is refused too, naming Changes. **Fail** if any sync reaches the central |

### Ready to run (2026-12-09)

Written by session J15 in a cloud session with no Revit. **Nothing here has run.** A local copy of a **throwaway** workshared central.

- **SO1 - in a chat.** Settings: **Changes on, Publish off**. Type: *"Sync with central."* **Pass:** refused, naming the Publish switch; Collaborate > Synchronize log shows no sync; the central's file time unchanged. Then: *"Rename the view Level 1 to Level 1 SO test."* - Keep - one Ctrl+Z puts it back. **Negative:** Settings: Changes off, *"Sync with central."* - refused, naming Changes. **Fail:** any sync reaches the central.
