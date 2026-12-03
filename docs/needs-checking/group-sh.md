# Needs checking — Group SH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-03 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group SH - the installer's audit line - BUILT, NOT RUN ON WINDOWS (2026-12-03)

**Tracked as GitHub issue [#1713](https://github.com/Ajmalpshaik/Heron-AI/issues/1713) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the owner's answer of 2026-12-03 to WN-52 on issue [#1011](https://github.com/Ajmalpshaik/Heron-AI/issues/1011)
(Q-PE-15, R-27): *"the installer adds one plain line (install, remove or update, the version, the date) to the audit
log file by its path, still without Heron.Core."* Built in a cloud container (session B16):
[`platform/Heron.Installer/InstallAudit.cs`](../../platform/Heron.Installer/InstallAudit.cs), the folder read from the
`Audit` entry `HeronPaths` now writes into [`platform/heron-folders.json`](../../platform/heron-folders.json), through
`tools/HeronRevit.ps1`'s `Get-HeronFolder` (`HeronFolderList` in `WindowsAdapters.cs`). Proved without Windows in
`tests/test_installer_engine.py` (the audit lines, against a temporary folder) and `tests/test_heron_folders.py`.
**PowerShell, the real folder and the window's note have not run.**

**Where:** the owner's Windows PC, any Revit installed, Heron from `main` once this merges. No model.

| ID | Do this | Pass looks like |
|---|---|---|
| **SH1** | Run the Heron installer window, install for one Revit; run it again (an update); then Remove Heron | `%APPDATA%\Heron\audit\audit-YYYYMM.jsonl` gains three lines, each one JSON object with `"source": "installer"` - `"op": "install"`, then `"update"`, then `"remove"` - each with the product, its version from `heron-products.json` and the release. **FAIL:** no line, a line in another folder, or the window saying audit lines were lost while the folder is writable |
| **SH2** | `heron-install --uninstall` from a command prompt, Heron installed for one Revit | one `"op": "remove"` line added to the same file, and the command's report says nothing about lost lines |
