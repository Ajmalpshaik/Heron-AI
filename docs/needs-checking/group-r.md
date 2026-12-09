# Needs checking — Group R

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group R — read the decisions back (no Revit needed)

**Tracked as GitHub issue [#975](https://github.com/Ajmalpshaik/Heron-AI/issues/975) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Not a test — a conversation**, and the only item in this file that is not about code behaving. It is
here because this file is what gets opened at the PC, and a review nobody is reminded of does not happen.

| ID | Do this | Done looks like |
|---|---|---|
| ~~**R1**~~ | Read D-23 to D-27 back to Ajmal — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **DONE 2026-08-29 — and it covered D-23 to D-43, not just the five.** |
| **R1b** | Show him **[D-14](../DECISIONS.md), the trust model**, working on a screen with his own fragments in it | He agreed the direction on 2026-08-28 — *"yes, but show me it working at the PC first"* — so D-14 stays **Proposed** until he has seen it. Use the framing that worked: a family has **a maker** and **an approval status**, and nobody would put those on one dropdown. Phase 2 may be designed against the two axes meanwhile; it may not be called settled |
| ~~**R2**~~ | Pay particular attention to D-26 and D-32 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **DONE 2026-08-29.** |
| **R3** | Give somebody who has **never seen this repository** only `README.md`, `AGENTS.md` and [`docs/PROJECT-MAP.md`](../PROJECT-MAP.md), and ask them the five below. Record which document they found each in, and how long it took | **The cold read, and it is the LAST thing the 2026-09-10 housekeeping run left open** (its §28.7). The five: **(a)** what is Heron for, and who is it for; **(b)** how many fragments are proven, and what command derives that; **(c)** which folder owns the Revit add-in, and what must never go in it; **(d)** where does work in progress live, and where did the last session stop; **(e)** what must be run before pushing. **All five were answered from those three documents alone**, every one FOUND EASILY, no question NOT FOUND — so the routes hold and the answers exist. **But the reader had already worked in this repository for a long session, and this row asks for a stranger.** That is the whole point of it and it is why nobody inside a working session can close it — the 2026-09-12 reviewer declined it for the same reason, one step further removed. Pass looks like: a person with no prior exposure finds all five, and anything they could not find is written down as a route to repair rather than as their failure |

**R1 and R2 are done; R1b needs a screen and R3 needs a stranger.** The review happened *after* Phase 2 was built rather than
before, which is weaker than intended and was the owner's own call to override. Worth recording that it
changed nothing: twenty-one decisions read back, twenty-one confirmed. The two that had been reversed
within hours on the day did not move again.

## Ready to run (2026-12-09)

*Written in a cloud session with no Revit; nothing was run. Nothing above is struck.*

- **R1b** - at the PC, open [D-14](../DECISIONS.md) beside the Heron Companion's library page (or
  `python brain/heron_agents.py` on one of his own fragments) and show the two axes on one card: **who made it**
  and **its approval status** (`heron-status`). Ask him: *"Is this the trust model you want - maker and
  approval as two separate things?"* **PASS:** he says yes - write his words and the date under this block;
  D-14 can then be moved from Proposed by him. **FAIL:** he asks for a change - write it down; D-14 stays
  Proposed.
- **R3** - give a person who has **never seen this repository** only `README.md`, `AGENTS.md` and
  `docs/PROJECT-MAP.md`. Ask the five questions (a) to (e) in R3's row, word for word. For each write: found
  or not found, which document, minutes taken. **PASS:** all five found. **FAIL** is still useful: each
  question not found is a route to repair, recorded as a row, never as the reader's failure.
