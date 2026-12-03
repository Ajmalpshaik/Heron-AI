# Needs checking — Group RG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-11-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RG - Heron's plugin from its own marketplace: the first release that fills plugin-release, and an install on a clean Windows user (2026-11-28)

**Tracked as GitHub issue [#1531](https://github.com/Ajmalpshaik/Heron-AI/issues/1531) since 2026-11-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-212](../decisions/D-212.md) publishes Heron's plugin from a `plugin-release` branch of this repository.
[`.claude-plugin/marketplace.json`](../../.claude-plugin/marketplace.json) on `main` sends Claude Code there, and
[`plugin-release.yml`](../../.github/workflows/plugin-release.yml) adds one commit to the branch when a person
publishes a release - section 11 of [the design](../work-notes/plans/claude-code-plugin-2026-11-27.md).

**What is done and what is not.** Run on 2026-11-28 in a Linux cloud container, Claude Code **2.1.332**, with no
sign-in: `claude plugin validate --strict` passed on the marketplace, on a scratch marketplace pointing at the
branch's layout, and on that layout. On a throwaway repository with the marketplace on `main` and `plugin-release`
written by [`tools/publish-plugin.py`](../../tools/publish-plugin.py), its source given as a git address at ref
`plugin-release`, `claude plugin marketplace add` and `claude plugin install heron@heron` installed 0.3.0 (63 MB in
Claude Code's plugin cache), and `claude plugin update heron@heron` moved it to 0.3.1. **Never run against GitHub,
and never on Windows** - no release has filled `plugin-release` yet. The design's other section 8 checks wait for
the parts they belong to: the SessionStart hook, and Setup's tick.

**The machine:** GitHub, for RG1; then a **clean Windows user** - one where Setup has not added Heron to Claude Code,
so that only the plugin can answer - with Claude Code and Python. No Revit is needed.

**Before RG1:** `v0.3.0` was published before the workflow existed, so the release that first fills the branch
raises `manifestVersion` in `platform/heron-products.json` and is tagged `v` and that number.

**Matched to GitHub's own record, 2026-12-03 (R9, a cloud session with no Revit and no Windows PC; issue #1531).** The release RG1 waits for has happened: **v0.4.0**, not a pre-release, published 2026-12-01 09:25 UTC, `manifestVersion` 0.4.0 - and GitHub records what RG1 asks. **Struck: RG1.** RG2, RG3 and RG5 need the clean Windows user and are no longer waiting on RG1; RG4 and RG6 wait on a release that does not exist yet.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RG1**~~ | Publish that release (not a pre-release), then open the *Plugin release* run it starts | Its *publish* job is green; `plugin-release` holds one commit, *"Heron plugin X.Y.Z - release vX.Y.Z"*, with no parent, and `.claude-plugin/plugin.json` at its root says that version. A FAIL - the push refused by the repository's rules, or a refusal from `publish-plugin.py` - is written here word for word **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1531) - PASSED.** Matched 2026-12-03 to GitHub's record by a read-only look (the API); nothing was run again. The *Plugin release* run 46616265338 (event `release`, 2026-12-01 09:25 UTC) ended success, both of its jobs success - *Build the plugin, validate it, make its commit - send nothing* and *Add the release's commit to plugin-release*. `plugin-release` holds exactly one commit, `15086a5`, *Heron plugin 0.4.0 - release v0.4.0*, with no parent, and `.claude-plugin/plugin.json` at its root says version 0.4.0. |
| **RG2** | After RG1 - the install line works only after the first release that fills `plugin-release` - on the clean Windows user: `claude plugin marketplace add Ajmalpshaik/Heron-AI`, then `claude plugin install heron@heron`, then a new chat and `/mcp` | Both commands succeed, `claude plugin list` shows `heron@heron` at the release's version, and `/mcp` shows `plugin:heron:heron` connected with Heron's tools **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1531) - STILL OWED.** No longer waiting on RG1 - the branch is filled; the version to expect is 0.4.0. It still needs a clean Windows user, and no install is recorded. |
| **RG3** | Right after RG2, the size of `%USERPROFILE%\.claude\plugins\marketplaces\heron` and of `%USERPROFILE%\.claude\plugins\cache\heron\heron\<version>` | Both numbers written here. The container's install cache was 63 MB for 0.3.0; GitHub's clone of `main` for the marketplace is the number nobody has **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1531) - STILL OWED.** Follows RG2; no size is recorded. |
| **RG4** | After the next release fills the branch: `claude plugin marketplace update heron`, then `claude plugin update heron@heron` | It says *updated from* the old version *to* the new one, and a new chat runs the new one. Auto-update stays off until section 9's third question is answered **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1531) - STILL OWED.** Waits on the NEXT release: only v0.4.0 has filled `plugin-release`, so there is nothing yet to update to. |
| **RG5** | `claude plugin uninstall heron@heron` | `%USERPROFILE%\.heron` and `%APPDATA%\Heron` are untouched - the same files, the same sizes **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1531) - STILL OWED.** Follows RG2; nothing recorded. |
| **RG6** | Revit's saved commands after an update - [row 5b-2083](../fragment-issues/row-5b-2083.md), section 8 check 4 of the design. Before RG4, save one command in a chat and leave that chat open. After RG4, with Revit open and **no new chat**, run the command from the Heron panel; then run it again after the old chat has been used once more. Both releases must carry the fix of 2026-12-01 | Both runs start `heron_command_run.py` from the **newest** version's folder under `%USERPROFILE%\.claude\plugins\cache\heron\heron` - Task Manager's *Command line* column shows it - and `%USERPROFILE%\.heron\commands\runner.json` names that folder as `versions`. Also written here: whether Claude Code removed the older version's folder, and when. A FAIL - the older folder's runner, or *"Heron does not know where its Python is yet"* - is row 5b-2083 come back **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1531) - STILL OWED.** v0.4.0 cannot be one of the two releases this item asks for. It was built from `2428a643`, and GitHub's compare puts that commit 24 commits behind `9f73045` - row 5b-2083's fix, merged 2026-12-01 11:54 UTC - so v0.4.0 does not carry it, and the item asks that both releases do. It needs two releases made after the fix; neither exists. |
| **RG7** | Two plugin versions at once - [row 5b-2082](../fragment-issues/row-5b-2082.md), [D-223](../decisions/D-223.md), section 8 check 5 of [the design](../work-notes/plans/claude-code-plugin-2026-11-27.md). Both releases must carry the fix of 2026-12-03. Before RG4, open a chat and ask Heron one question (*"which tools select by category"*), and leave that chat open. After RG4, open a **new** chat and ask the same; then ask again in the **old** chat, and once more in the new one | Every answer comes back - the old chat is not cut off mid-job. `python -c "import sys; sys.path.insert(0, r'<newest version folder>\brain'); import heron_scope as S; print(S.newer_plugin_version(r'<older version folder>'))"` names the newest version's folder, and the older chat's answers say nothing was rebuilt from it; `%USERPROFILE%\.heron\knowledge\global.db`'s modified time moves only when the new chat asks, never when the old one does. Also written here: whether Claude Code kept the older version's folder while its chat ran, and what that chat said if the folder went. A FAIL - the store's time moving on the old chat's question, or the old chat erroring - is row 5b-2082 come back |
