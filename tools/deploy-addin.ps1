# Heron-Agent:  HERON-REVIT-DEP-024
# Heron-Step:   1
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

<#
.SYNOPSIS
    Deploys the Heron add-in into Revit for the current user.

.DESCRIPTION
    Copies the built assemblies and the .addin manifest into

        %APPDATA%\Autodesk\Revit\Addins\<version>\

    Per-user, so it needs NO administrator rights - which matters when the
    target is a BIM modeller on a locked-down corporate machine
    (docs/07 section 5).

    THIS SCRIPT BUILDS NO HERON PATH (Q-58, decided 2026-11-15). Both folders
    it writes to - that one and the install backup below - are HeronPaths',
    written down in platform\heron-folders.json by the add-in's own path code
    and read here through Get-HeronFolder in HeronRevit.ps1. The list missing
    is a stop before anything is changed. tests/test_heron_folders.py fails
    when the list and the code disagree, or when this file spells a folder.

.PARAMETER RevitVersion
    Revit release to deploy for. Default 2024.

.PARAMETER Configuration
    Build configuration. Default Debug.

.PARAMETER FromFolder
    Deploy from THIS folder rather than searching for a build.

    For Stage 5: the installer downloads a release asset, verifies it against
    the published checksum, extracts it, and hands the folder here. That keeps
    one copy rule rather than two - R-31 - and every guard below still runs on
    what is in the folder, the runtime check included. A downloaded asset for
    the wrong release is refused exactly as a wrong local build is.

.PARAMETER Remove
    Uninstall instead of installing.

.PARAMETER Rollback
    Put back the install this script last replaced, and stop.

.EXAMPLE
    .\tools\deploy-addin.ps1 -RevitVersion 2024

.EXAMPLE
    .\tools\deploy-addin.ps1 -RevitVersion 2024 -Remove

.EXAMPLE
    .\tools\deploy-addin.ps1 -RevitVersion 2024 -Rollback

.NOTES
    Revit must be closed. Assemblies loaded into Revit cannot be unloaded,
    so an update always needs a restart (docs/07 section 7).

    ROLLBACK, AND WHY IT IS HERE RATHER THAN IN heron-backup.py
    ------------------------------------------------------------
    docs/07 section 7 rule 5 says rollback must be TESTED, not merely
    implemented. Until 2026-09-19 nothing in this repository could perform
    the test it demands. No file refuses a release for want of it any more:
    the module that did, brain's heron_update, was removed on 2026-11-24, so
    whoever publishes a release looks for the recorded test.

    tools/heron-backup.py covers the DATA class - `%APPDATA%\Heron`, the
    audit log, the settings and the knowledge. It has never touched the
    add-in, and the add-in is the PRODUCT class. So the one thing an update
    replaces was the one thing with no way back: this script overwrote the
    previous install with Copy-Item -Force and kept nothing.

    That is what the block below fixes. Before anything is overwritten, the
    install being replaced is copied aside, with a manifest recording what it
    was and when. -Rollback puts it back.

    WHERE THE COPY LIVES, and the honest limit of it. It goes in

        %LOCALAPPDATA%\Heron\install-backup\<version>\<product folder>\

    - HeronPaths.InstallBackup, read from platform\heron-folders.json -
    which is Heron's own folder rather than Autodesk's, so nothing here ever
    writes a stray file into the folder Revit scans for manifests. It is
    machine-local and NOT roamed: losing the profile or the disk loses it,
    and the way back from that is to build and deploy again from source.
    Calling it a backup of the product would overstate it - the product's
    real home is git. It is the previous install, kept so that an update
    which turns out badly has somewhere to go at the moment it is noticed.

    ONE deep only, deliberately. Two would need a policy for which to restore
    and a way to say so, and an update that has gone wrong twice running is
    not a case for a longer history - it is a case for rebuilding from source.

    THE DOWNLOAD MARK - added 2026-09-21, R-37. Windows stamps anything that
    came through a browser, and a marked assembly makes Revit refuse the
    add-in with a message naming nothing useful. Cleared on the deployed
    files. Harmless on a build made here; the case it is for is somebody who
    downloaded the repository as a zip.

    WHY IT STOPPED IS ALSO ONE LINE, "Not finished: ..." - row 5b-2393. Every
    refusal is a throw, and PowerShell folds the error it prints, so the
    installer showed only the end of a sentence. The trap below writes the
    whole reason on a line of its own first. The error is still thrown.

    ASCII ONLY. Windows PowerShell 5.1 reads a file with no BOM as ANSI, and
    tools\check-structure.py fails a non-ASCII .ps1 without one.
#>
[CmdletBinding()]
param(
    [string] $RevitVersion = "2024",
    [string] $Configuration = "Debug",
    [string] $Product = "heron-bridge",
    [string] $FromFolder = "",
    [switch] $Remove,
    [switch] $Rollback
)

$ErrorActionPreference = "Stop"

function Write-WhyItStopped {
    <#
    .SYNOPSIS
        The reason on ONE line, which the installer reads by its first words
        (PlainReason in WindowsAdapters.cs) - rows 5b-2387 and 5b-2393.
    .NOTES
        The build commands under a refusal are for a terminal and stay in the
        error; the way to put a kept install back is the way out, and stays.
    #>
    param([string] $Message)

    $said = @()
    $building = $false
    foreach ($line in ($Message -split "\r?\n")) {
        $text = $line.Trim()
        if ($text -like "dotnet *") {
            $building = $true
            if ($said.Count) { $said[-1] = $said[-1] -replace ':$', '.' }
            continue
        }
        if ($building -and $text -like ".\tools\*") { continue }
        $building = $false
        if ($text) { $said += $text }
    }
    Write-Host "Not finished: $($said -join ' ')"
}

# EVERY STOP COMES THROUGH HERE - a throw below, one in HeronRevit.ps1, or an
# error of Windows' own - so a refusal written tomorrow is told whole too.
# `break` hands the same error on: the exit code and what a terminal shows stay.
# One caught by a try below is not a stop, and does not come here.
trap { Write-WhyItStopped $_.Exception.Message; break }

$repoRoot = Split-Path -Parent $PSScriptRoot

. (Join-Path $PSScriptRoot "HeronRevit.ps1")

# WHICH PRODUCT, READ FROM THE LIST RATHER THAN WRITTEN HERE.
#
# This script deployed exactly one thing until 2026-09-21 - every path in it
# said Heron.Revit.Addin - and Stage 3 needs it to deploy any of them, because
# R-31 refuses a second copy of the copy rule. So the four facts that differ
# per product are looked up instead of typed:
#
#     folder      where the assemblies land under Addins\<version>\
#     addin       the manifest file Revit scans for
#     assembly    the DLL that must be there afterwards
#     project     where to find the build, derived from the assembly name
#
# THE DEFAULT IS THE ADD-IN THIS SCRIPT HAS ALWAYS DEPLOYED, and resolves to
# exactly the values that were hardcoded: folder Heron, Heron.addin,
# Heron.Revit.Addin.dll, revit\Heron.Revit.Addin. Running it with no -Product
# does today what it did yesterday.
#
# `folder` is NOT derived from the assembly name. heron-bridge's assembly is
# Heron.Revit.Addin.dll and its folder is Heron - that is the live layout on
# every machine Heron is installed on, and deriving it would move an existing
# install and orphan the copy Revit is already loading.
$productListPath = Join-Path $repoRoot "platform\heron-products.json"
if (-not (Test-Path $productListPath)) {
    throw "The Heron product list is not at $productListPath, so this cannot tell which files belong to '$Product'. The Heron files are incomplete - fetch them again."
}

$productList = (Get-Content $productListPath -Raw | ConvertFrom-Json).products
$chosen = $productList | Where-Object { $_.id -eq $Product } | Select-Object -First 1

if (-not $chosen) {
    $known = ($productList | Where-Object { $_.folder } | ForEach-Object { $_.id }) -join ", "
    throw "There is no Heron product called '$Product'. The ones that can be deployed are: $known."
}
if (-not $chosen.folder) {
    throw "'$($chosen.name)' is a tab built by its pieces, so there is nothing to deploy under that name. Deploy the pieces instead."
}

$productName     = $chosen.name
$productFolder   = $chosen.folder
$productAddin    = $chosen.addin
$productAssembly = $chosen.assembly
$productProject  = $productAssembly -replace '\.dll$', ''
$productProjPath = "revit\$productProject\$productProject.csproj"

# ONE OWNER FOR THIS PATH - HeronPaths.RevitAddins, asked through
# HeronRevit.ps1, dot-sourced above, which reads the list the add-in's path
# code wrote (Q-58). It was spelled here until 2026-09-21, and the installer
# was about to spell it a third time; HeronRevit.ps1 spelled it until
# 2026-11-16. A missing list stops here, before anything is changed.
$target   = Get-RevitAddinsFolder -RevitVersion $RevitVersion
$addinDir = Join-Path $target $productFolder
$manifest = Join-Path $target $productAddin

# Heron's own folder, never Autodesk's - see the -Rollback note in the header.
#
# ONE BACKUP PER PRODUCT PER RELEASE, and that is a CHANGE OF PATH made on
# 2026-09-21. It used to be Heron\install-backup\<version>; it is now
# Heron\install-backup\<version>\<folder>. Without the extra level, rolling
# back Heron Doc would restore whatever product was replaced last - and with
# several products installed, that is the AI Bridge landing on top of a newer
# one with nothing to say it happened.
#
# WHAT THAT COSTS ONCE: a backup written before this change sits at the old
# path and -Rollback will not find it. It fails cleanly, saying there is
# nothing to roll back to and how to deploy from source instead, and the next
# deploy writes a fresh one at the new path.
#
# AND FOR heron-bridge, THE NEW PATH LANDS ON THE OLD BACKUP'S CONTENTS.
# This said "No old backup is deleted or moved" until AA9's run on a real
# machine showed otherwise, and the exception is the product that matters
# most. The old layout put the backed-up folder at
# install-backup\<version>\Heron; the new backupDir for heron-bridge IS
# install-backup\<version>\Heron, because its productFolder is Heron. So
# the first new deploy writes over it, and the old Heron.addin and
# replaced.json are left orphaned one level up.
#
# NOTHING -Rollback COULD HAVE USED IS LOST - that backup was already
# unreachable, which is the line above - and it is all inside Heron's own
# folder. Every other product lands on a path the old layout never used.
# Recorded rather than tidied: reaching into a path this script no longer
# owns, to delete files, is a worse risk than the one it fixes. Row 5b-96.
#
# THE SAME FOLDER, NO LONGER SPELLED HERE - 2026-11-16, Q-58. It is
# HeronPaths.InstallBackup, read from the list the add-in's path code wrote;
# the release and the product folder are the two blanks it leaves. The list
# says Heron\install-backup\<release>\<folder> under the machine's own
# application data, which is the path this line built before.
$backupDir      = Get-HeronFolder -Name InstallBackup -Fill @{ release = $RevitVersion; folder = $productFolder }
$backupAddinDir = Join-Path $backupDir $productFolder
$backupManifest = Join-Path $backupDir $productAddin
$backupRecord   = Join-Path $backupDir "replaced.json"

# Revit holds a lock on loaded assemblies; deploying under it silently fails.
# Checked fresh here rather than trusting a caller: a build takes long enough
# that Revit can be opened in between, and this is the last gate before files
# are replaced.
#
# This now guards REMOVE AND ROLLBACK TOO, and did not before 2026-09-19.
# Remove-Item on an assembly Revit has loaded fails with a file-in-use error
# halfway through the folder, which leaves a partial install behind and reads
# as "the uninstall went wrong" rather than "close Revit first". Every path
# below replaces or deletes the same locked files, so they all want the same
# gate and the same sentence.
$blocked = Get-RevitBlockReason -RevitVersion $RevitVersion -Running (Get-RunningRevit)
if ($blocked) {
    $verb = if ($Remove) { "uninstall" } elseif ($Rollback) { "roll back" } else { "install" }
    throw "Cannot $verb for Revit ${RevitVersion}: $blocked. Close it and run this again - a loaded assembly cannot be replaced, so doing this now would half-finish and look like it worked."
}

function Save-PreviousInstall {
    <#
    .SYNOPSIS
        Copy the install about to be replaced, so -Rollback has somewhere to
        go. Silent and cheap when there is nothing installed yet.
    #>
    if (-not (Test-Path $addinDir)) { return }

    # BUILT ASIDE FIRST, AND THE OLD ONE IS NOT TOUCHED UNTIL IT IS WHOLE.
    #
    # It used to delete the previous backup and then copy into the empty
    # folder, which spends the only way back BEFORE the second one exists. A
    # copy that dies halfway - a full disk, a file something still has open,
    # a laptop lid closed - then leaves PART of an install where a whole one
    # was, with nothing anywhere saying so. Found 2026-09-21 by reading; it
    # is the shape of row 5b-31, here in the one script that is Heron's only
    # way back.
    #
    # NOT CALLED ATOMIC. The swap at the end is a rename inside one folder,
    # which is quick, and the copy that used to sit in that window is not.
    # That is the whole of the claim.
    $staging = "$backupDir.incomplete"
    if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $staging | Out-Null

    # NAMED APART from $backupAddinDir and friends on purpose. Assigning those
    # here would make function-local copies that shadow the script's, which
    # works and reads like a bug - and -Rollback and every message below still
    # want the real ones.
    $stagedAddinDir = Join-Path $staging $productFolder
    $stagedManifest = Join-Path $staging $productAddin
    $stagedRecord   = Join-Path $staging "replaced.json"

    Copy-Item $addinDir -Destination $stagedAddinDir -Recurse -Force
    if (Test-Path $manifest) { Copy-Item $manifest -Destination $stagedManifest -Force }

    # What it was, so a rollback can say what it is putting back rather than
    # just doing it. A restore nobody can read back is the same evidence as
    # no restore.
    $replacedDll = Join-Path $stagedAddinDir $productAssembly
    $record = [ordered]@{
        revitVersion = $RevitVersion
        replacedAt   = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
        assembly     = if (Test-Path $replacedDll) {
                           (Get-Item $replacedDll).VersionInfo.FileVersion
                       } else { $null }
        sha256       = if (Test-Path $replacedDll) {
                           (Get-FileHash $replacedDll -Algorithm SHA256).Hash
                       } else { $null }
        fileCount    = @(Get-ChildItem $stagedAddinDir -Recurse -File).Count
    }
    $record | ConvertTo-Json | Set-Content -Path $stagedRecord -Encoding UTF8

    # THE SWAP, and replaced.json above is what makes it safe to do now: it
    # is written last, so by this line the staged copy is complete. -Rollback
    # reads that file as the completion mark and refuses a folder without it.
    if (Test-Path $backupDir) { Remove-Item $backupDir -Recurse -Force }
    Move-Item $staging -Destination $backupDir -Force

    # Restore-PreviousInstall reads this: a backup made by THIS run is the one
    # a half-finished replace may put back. One left by an earlier run is not.
    $script:keptPrevious = $true

    Write-Host "  kept the install being replaced in $backupDir"
}

$script:keptPrevious = $false

function Restore-PreviousInstall {
    <#
    .SYNOPSIS
        After a replace that did not finish, put back what Save-PreviousInstall
        kept a moment ago, by itself - D-167. Returns one sentence saying what
        is in the folder now.

    .NOTES
        -Rollback is for an install that FINISHED and turned out bad. This is
        for one that stopped half-way: a file still open, a full disk, a copy
        that died. Until 2026-11-16 that case stopped and printed the
        -Rollback line, leaving a modeller with half an add-in until somebody
        typed it - and the Setup's modeller never opens a terminal.

        NOTHING HERE THROWS. It runs inside the catch of a deploy that already
        failed, and a second exception would hide the first one's sentence,
        which is the one that says what went wrong.
    #>
    if ($script:keptPrevious -and (Test-Path $backupRecord)) {
        # FILE BY FILE, AND A FILE STILL THERE AND UNCHANGED IS LEFT ALONE.
        # The commonest way here is a delete that stopped on a file something
        # holds open - Revit, or another program - and that file IS the old
        # install's own copy, so it needs nothing. Copying over it fails, and
        # a folder-wide Copy-Item stops at that failure even when told to
        # carry on: measured 2026-11-16 in a scratch folder, it left 17 of 29
        # files. So each file is compared, and only a missing or different one
        # is copied, each in its own try.
        $notBack = @()
        $sourceRoot = (Resolve-Path $backupAddinDir).Path
        foreach ($kept in @(Get-ChildItem $backupAddinDir -Recurse -File -ErrorAction SilentlyContinue)) {
            $rel  = $kept.FullName.Substring($sourceRoot.Length).TrimStart('\')
            $dest = Join-Path $addinDir $rel
            try {
                if ((Test-Path $dest) -and
                    ((Get-FileHash $dest -Algorithm SHA256).Hash -eq (Get-FileHash $kept.FullName -Algorithm SHA256).Hash)) {
                    continue
                }
                New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dest) | Out-Null
                Copy-Item $kept.FullName -Destination $dest -Force
            }
            catch {
                $notBack += $rel
            }
        }
        if (Test-Path $backupManifest) {
            try { Copy-Item $backupManifest -Destination $manifest -Force }
            catch { $notBack += $productAddin }
        }

        # READ BACK, NOT ASSUMED - the same rule as every other path here: the
        # assembly against the hash recorded when it was kept, and the count.
        $was = Get-Content $backupRecord -Raw -ErrorAction SilentlyContinue | ConvertFrom-Json
        $dll = Join-Path $addinDir $productAssembly
        $count = @(Get-ChildItem $addinDir -Recurse -File -ErrorAction SilentlyContinue).Count
        $same = $was -and $was.sha256 -and (Test-Path $dll) -and
                ((Get-FileHash $dll -Algorithm SHA256).Hash -eq $was.sha256) -and
                ($null -eq $was.fileCount -or $count -eq [int]$was.fileCount)
        if ($same -and (Test-Path $manifest) -and $notBack.Count -eq 0) {
            return "The install that was there before has been put back by itself: $count file(s), and its assembly reads the same as when it was kept."
        }
        return "Putting back the install that was there before did not finish either ($($notBack.Count) file(s) not put back), so do not start Revit $RevitVersion yet. It is still kept in $backupDir; close whatever has the files open, then put it back with:`n  .\tools\deploy-addin.ps1 -RevitVersion $RevitVersion -Product $Product -Rollback"
    }

    # NOTHING WAS INSTALLED BEFORE, so there is nothing to put back - only half
    # an add-in to take away, so that Revit does not find it and fail to load it.
    Remove-Item -Path $addinDir -Recurse -Force -ErrorAction SilentlyContinue
    if (Test-Path $manifest) { Remove-Item $manifest -Force -ErrorAction SilentlyContinue }
    if ((Test-Path $addinDir) -or (Test-Path $manifest)) {
        return "Nothing was installed for Revit $RevitVersion before, and the half-copied files could not all be taken away: $addinDir. Close whatever has them open, then delete that folder and $manifest."
    }
    return "Nothing was installed for Revit $RevitVersion before, and the half-copied files have been taken away."
}

function Get-AddinEntries {
    <#
    .SYNOPSIS
        Each add-in one manifest declares: its id, and the assembly it loads.
        A file that is not readable XML gives nothing - Revit would refuse it
        anyway, and judging another vendor's file is not this script's job.
    #>
    param([string] $Path)

    $raw = Get-Content -Path $Path -Raw -ErrorAction SilentlyContinue
    $xml = $raw -as [xml]
    if (-not $xml) { return @() }

    $found = @()
    foreach ($node in @($xml.SelectNodes("//AddIn"))) {
        $id = $node.SelectSingleNode("AddInId")
        if (-not $id) { $id = $node.SelectSingleNode("ClientId") }
        $asm = $node.SelectSingleNode("Assembly")
        $found += [pscustomobject]@{
            Id       = if ($id)  { $id.InnerText.Trim().Trim('{', '}') } else { "" }
            Assembly = if ($asm) { $asm.InnerText.Trim() }               else { "" }
        }
    }
    return $found
}

function Find-OtherCopy {
    <#
    .SYNOPSIS
        Every OTHER manifest Revit reads for this release that loads this
        product - by its add-in id or by its assembly's name - D-167.

    .NOTES
        EVERY FOLDER REVIT READS FOR THIS RELEASE. Per user is where Heron
        goes; the all-users ones come from HeronRevit.ps1, which asks the list
        HeronPaths wrote for every Revit path - Get-RevitAllUserAddinsFolders,
        read and never written.
        A second Heron in any of them is one Revit refuses, or loads twice, and
        the modeller is told only that it cannot run the external application.

        Heron's OTHER products are not copies: each has its own id and its own
        assembly, so neither test matches them.
    #>
    param([string[]] $OurIds)

    $folders = @($target) + @(Get-RevitAllUserAddinsFolders -RevitVersion $RevitVersion)

    $others = @()
    foreach ($folder in $folders) {
        if (-not (Test-Path $folder)) { continue }
        foreach ($file in @(Get-ChildItem -Path $folder -Filter *.addin -File -ErrorAction SilentlyContinue)) {
            if ($file.FullName -ieq $manifest) { continue }
            foreach ($entry in (Get-AddinEntries -Path $file.FullName)) {
                $sameId  = $entry.Id -and ($OurIds -contains $entry.Id)
                $leaf    = if ($entry.Assembly) { Split-Path -Leaf $entry.Assembly } else { "" }
                $sameDll = $leaf -ieq $productAssembly
                if ($sameId -or $sameDll) { $others += $file.FullName; break }
            }
        }
    }
    return $others
}

if ($Rollback) {
    if (-not (Test-Path $backupAddinDir)) {
        throw "Nothing to roll back to for Revit $RevitVersion. $backupDir holds no previous install of '$productName' - this script keeps one only from the moment it has replaced something, and it is machine-local, so a new profile or a cleared cache starts empty. Build and deploy from source instead:`n  dotnet build $productProjPath -c $Configuration -p:RevitVersion=$RevitVersion`n  .\tools\deploy-addin.ps1 -RevitVersion $RevitVersion -Product $Product"
    }

    # replaced.json IS THE COMPLETION MARK, not a nicety for the message.
    # Save-PreviousInstall writes it after the copy and nowhere else, so a
    # backup folder without it is one whose copy did not finish. This used to
    # treat a missing record as merely nothing to print and restore anyway -
    # and a restored HALF of an install passes both checks below, because the
    # main assembly is the first thing copied. Revit then refuses the add-in
    # and names nothing, which is the one symptom every other guard in this
    # script exists to keep away from a modeller.
    if (-not (Test-Path $backupRecord)) {
        throw "The backup at $backupDir is not complete - it holds no replaced.json, and that file is written only once the copy has finished. Putting back part of an install would leave Revit refusing to load '$productName' with nothing to say why, so nothing was changed. Build and deploy from source instead:`n  dotnet build $productProjPath -c $Configuration -p:RevitVersion=$RevitVersion`n  .\tools\deploy-addin.ps1 -RevitVersion $RevitVersion -Product $Product"
    }

    $was = Get-Content $backupRecord -Raw | ConvertFrom-Json

    # AND THE COUNT IT RECORDED, against what is actually there. The record
    # being present says the copy reached the end; this says nothing has been
    # removed from the folder since.
    $haveNow = @(Get-ChildItem $backupAddinDir -Recurse -File -ErrorAction SilentlyContinue).Count
    if ($null -ne $was.fileCount -and $haveNow -ne [int]$was.fileCount) {
        throw "The backup at $backupDir holds $haveNow file(s) and its own record says $($was.fileCount) were kept, so something has changed it since. Rather than put back an install that is not the one it claims to be, nothing was changed. Build and deploy from source instead:`n  dotnet build $productProjPath -c $Configuration -p:RevitVersion=$RevitVersion`n  .\tools\deploy-addin.ps1 -RevitVersion $RevitVersion -Product $Product"
    }

    Write-Host "Rolling back Revit $RevitVersion to the install replaced at $($was.replacedAt)"
    Write-Host "  assembly $($was.assembly), $($was.fileCount) file(s)"

    if (Test-Path $addinDir) { Remove-Item $addinDir -Recurse -Force }
    Copy-Item $backupAddinDir -Destination $addinDir -Recurse -Force
    if (Test-Path $backupManifest) { Copy-Item $backupManifest -Destination $manifest -Force }

    # Verify what was WRITTEN, for the same reason the deploy path does.
    $rolledDll = Join-Path $addinDir $productAssembly
    if (-not (Test-Path $rolledDll)) {
        throw "Rollback finished but $rolledDll is not there. Do not start Revit against this folder."
    }
    if (-not (Test-Path $manifest)) {
        throw "Rollback finished but $manifest is not there, so Revit would not find Heron at all."
    }

    Write-Host ""
    Write-Host "Rolled back to $addinDir"
    Write-Host "Restart Revit $RevitVersion - the version in memory is still the one you just left."
    return
}

if ($Remove) {
    # WHAT AN UNFINISHED REMOVAL LEFT IS CLEARED FILE BY FILE - row 5b-2387.
    # Get-HeronLeftover names the files that are Heron's; anything else in the
    # folder is somebody's own, is named, and stays, and so does the folder.
    #
    # NOTHING IS BACKED UP HERE, and that is the point: the copy kept by the
    # removal that did not finish is the whole install, and backing up what is
    # left of it would put a half in its place.
    #
    # WHY IT DID NOT FINISH IS THROWN, and the trap at the top puts it on one
    # line of its own, which is the one the installer shows.
    $left = Get-HeronLeftover -RevitVersion $RevitVersion -Folder $productFolder -Addin $productAddin -Assembly $productAssembly
    if ($left) {
        if ($left.Manifest) { Remove-Item -LiteralPath $left.Manifest -Force; Write-Host "Removed $($left.Manifest)" }

        $held = @()
        foreach ($file in $left.Files) {
            Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue
            if (Test-Path -LiteralPath $file) { $held += Split-Path -Leaf $file }
        }
        if ($held.Count -gt 0) {
            throw "$($held.Count) file(s) of '$productName' are still in $($left.Folder), because a program has them open: $($held -join ', '). Revit does not load them. Close that program, or restart Windows, then uninstall Heron again and it clears them."
        }

        # Folders deepest first, and only the empty ones.
        if (Test-Path -LiteralPath $left.Folder) {
            $dirs = @(Get-ChildItem -LiteralPath $left.Folder -Recurse -Directory -Force | Sort-Object { $_.FullName.Length } -Descending)
            foreach ($dir in @($dirs | ForEach-Object { $_.FullName }) + @($left.Folder)) {
                if (@(Get-ChildItem -LiteralPath $dir -Force).Count -eq 0) { Remove-Item -LiteralPath $dir -Force }
            }
        }

        Write-Host "Cleared what an unfinished removal left of $productName for Revit $RevitVersion."
        if ($left.Others.Count -gt 0) {
            # One line, and the installer reads it by these first words.
            Write-Host "Left in place, not Heron's: $($left.Others -join ', ') in $($left.Folder)"
        }
        return
    }

    # A FOLDER OF THAT NAME WITH NOTHING OF HERON'S IN IT IS NOT HERON'S.
    if (-not ((Test-Path $manifest) -and (Test-Path (Join-Path $addinDir $productAssembly)))) {
        Write-Host "$productName is not installed for Revit $RevitVersion, so nothing was removed."
        return
    }

    # Backed up first, so an uninstall is recoverable too. An uninstall is
    # the one action a user takes when something is already going wrong, and
    # it is the worst moment to discover there is no way back.
    Save-PreviousInstall

    # THE .addin FIRST, THE FOLDER AFTER, AND THAT ORDER IS KEPT ON PURPOSE - row
    # 5b-2387. Revit reads the .addin files as it starts and loads what they
    # name. One that starts between the two lines below finds no .addin, loads
    # nothing and holds nothing, and what is left is a folder it never looks in.
    # The other way round it would find an .addin naming a file that is gone, or
    # half gone, and complain at every start.
    Remove-Item $manifest -Force
    Write-Host "Removed $manifest"

    # SO A FOLDER THAT WILL NOT GO IS SAID, NOT THROWN AS WINDOWS' OWN WORDS.
    # Everything that can go goes; the next -Remove clears the rest, above.
    try { Remove-Item $addinDir -Recurse -Force }
    catch { Get-ChildItem $addinDir -Recurse -File -Force | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force -ErrorAction SilentlyContinue } }
    Remove-Item -LiteralPath $addinDir -Recurse -Force -ErrorAction SilentlyContinue
    if (Test-Path $addinDir) {
        $still = @(Get-ChildItem $addinDir -Recurse -File -Force | ForEach-Object { $_.Name })
        throw "'$productName' is out of Revit $RevitVersion - its .addin file is gone, so its tab does not come back - but its folder $addinDir could not be deleted: a program has something in it open$(if ($still.Count) { ' (' + ($still -join ', ') + ')' }). Close that program, or restart Windows, then uninstall Heron again and it clears the folder."
    }
    Write-Host "Removed $addinDir"
    Write-Host ""
    Write-Host "$productName uninstalled for Revit $RevitVersion. Restart Revit to unload it."
    Write-Host "Put it back with:  .\tools\deploy-addin.ps1 -RevitVersion $RevitVersion -Product $Product -Rollback"
    return
}

# Find the build output rather than assuming its shape. Directory.Build.props
# sets Platform=x64, so the path is bin\x64\$Configuration - but that is a
# build detail this script should not have to know.
#
# THE RELEASE IS PART OF THE PATH SINCE 2026-09-21, and that is the whole
# point of the OutputPath block in Directory.Build.props: each release builds
# into its own folder,
# so 2020, 2024 and 2027 can all be on disk at once and one press of Install
# can deploy every one of them. Before that they overwrote each other and only
# the last built could be installed - the owner hit it four times in a row.
#
# SO THIS ASKS FOR THE RELEASE IT WAS TOLD, rather than taking whatever was
# built most recently. Preferring the newest is what made a 2027 build the
# answer to a question about 2020. The runtime guard further down still
# catches a mismatch and always will - but a guard firing on every second
# install is a design telling you something, not a design working.
$projDir  = Join-Path $repoRoot "revit\$productProject"

# A FOLDER HANDED IN BEATS ANY SEARCH, and skips this whole block - Stage 5.
#
# The installer downloads a release asset, verifies it against the published
# checksum, extracts it, and names the folder here. There is no build on the
# machine to find and there does not need to be: what arrives is what a build
# would have produced, and R-31 says the copy rule lives in one place, so it
# is handed to this script rather than copied by a second one.
#
# EVERY GUARD BELOW STILL RUNS ON IT. The runtime check reads the assembly in
# this folder exactly as it reads a local build's, so a 2024 asset named for
# 2020 is refused here just as a 2024 build would be. Trusting a download
# because it was downloaded is how the wrong file reaches the Addins folder -
# R-12 says verified before use, and this is the second half of that.
if ($FromFolder) {
    if (-not (Test-Path $FromFolder)) {
        throw "There is no folder at $FromFolder, so there is nothing to install for Revit $RevitVersion. Nothing was changed."
    }
    if (-not (Test-Path (Join-Path $FromFolder $productAssembly))) {
        throw "$FromFolder holds no $productAssembly, so it is not a build of '$productName'. Rather than copy whatever is in there, nothing was changed."
    }
    $buildOut = (Resolve-Path $FromFolder).Path
    Write-Host "  from $buildOut (handed in, not searched for)"
}

# READ ONCE, FILTERED TWICE. Every build of this product on disk, whatever
# configuration it was made in - then the ones in the configuration asked for.
# The wider list is what lets the refusal below say "there IS a build for this
# release, in Debug" rather than only "there is none", which is trap 1 in this
# script's own history: the installer window always deploys Release, the dev
# flow builds Debug, and nine correct Debug builds sitting in a folder the
# window never opens read as "your change failed". Cost a full round trip on
# 2026-09-21.
$allBuilds = @()
$candidates = @()
if (-not $FromFolder) {
    $allBuilds = @(Get-ChildItem -Path (Join-Path $projDir "bin") -Recurse -Filter $productAssembly -ErrorAction SilentlyContinue)
    $candidates = @($allBuilds | Where-Object { $_.FullName -like "*$Configuration*" })
}

# The release folder, matched as a whole path segment. Without the separators
# "2020" would also match a folder called "2020-old", and -like has no word
# boundary of its own.
if (-not $FromFolder) {
    $buildOut = $candidates |
                Where-Object { $_.FullName -like "*\$RevitVersion\*" } |
                Sort-Object LastWriteTime -Descending |
                Select-Object -First 1 -ExpandProperty DirectoryName
}

# NO BUILD FOR THIS RELEASE IS A REFUSAL, NOT A SUBSTITUTION - 2026-09-21.
#
# Until now, finding nothing for the release it was asked about, this took ANY
# build it could see - the newest one anywhere under bin - and left the runtime
# guard below to decide. THE GUARD READS THE RUNTIME, NOT THE YEAR. Revit 2021,
# 2022, 2023 and 2024 all build net48, so one stale net48 leftover passes that
# guard for all four, deploys, and reports success. It is the class of defect
# A12 recorded: the wrong build installed, and nothing said.
#
# IT DID NOT BITE ON 2026-09-21 ONLY BECAUSE THE LEFTOVER WAS .NET 10, which
# the guard could tell apart from the two releases it was wrongly offered to.
# Luck, not a design.
#
# AND SINCE #242 THE FALLBACK BUYS NOTHING. Every release builds into its own
# folder, so a build made on a current checkout is always found by the search
# above. What the fallback reached for could only ever be a leftover from
# before that change, or from a caller passing its own -p:OutputPath - and
# neither of those is the release this run was asked about.
#
# So it refuses BY NAME, and says which command fixes it. A refusal a modeller
# can act on beats a success that installed the wrong thing.
if (-not $buildOut) {
    # WHAT IS ACTUALLY THERE, so the sentence can tell the two reasons apart:
    # this release was never built, or it was built in the other configuration.
    $sameRelease = @($allBuilds | Where-Object { $_.FullName -like "*\$RevitVersion\*" })

    if ($sameRelease.Count -gt 0) {
        $otherConfig = ($sameRelease | ForEach-Object { $_.DirectoryName } | Sort-Object -Unique) -join ", "
        throw "Revit $RevitVersion has been built, but not in $Configuration - what is on disk is in $otherConfig. The installer window always deploys Release, so a Debug build is invisible to it. Build this release in $Configuration and run this again:`n  dotnet build $productProjPath -c $Configuration -p:RevitVersion=$RevitVersion"
    }

    # THE FOLDERS, NOT THE FOLDER NAMES. Taking the last part of each path
    # reads well for bin\x64\Release\2024 and says "Release" for a flat
    # leftover that has no release in it at all - which is the one case this
    # sentence most needs to be clear about. A whole path is never ambiguous.
    $elsewhere = @($candidates |
                   Where-Object { $_.DirectoryName } |
                   ForEach-Object { $_.DirectoryName } |
                   Sort-Object -Unique)

    $alsoHere = if ($elsewhere.Count -gt 0) {
        " The $Configuration builds on disk are in: $($elsewhere -join ', ')."
    } else {
        " Nothing at all has been built here in $Configuration yet."
    }

    throw "There is no $Configuration build for Revit $RevitVersion under $projDir\bin, so there is nothing to install for that release.$alsoHere Heron will not put another release's build in its place: four of the eight releases share one .NET runtime, so a substitute can pass every check below and still be the wrong one. Build this release and run this again:`n  dotnet build $productProjPath -c $Configuration -p:RevitVersion=$RevitVersion"
}
if (-not $FromFolder) { Write-Host "  from $buildOut" }

# A BUILD OLDER THAN ITS CODE IS A REFUSAL - 2026-11-07.
#
# This script copies a build; it never makes one. Every guard above asks
# whether the build is for the right release and runtime, and none asked
# whether it is the code that is on disk now. On 2026-11-07 main was pulled
# with four merged changes in it and this ran straight after: it installed
# the 16:30 build into all four Revits, said "Deployed", and the new Settings
# button lost its icon because Settings.png had never been built. Only
# reading the installed DLL afterwards showed the old commit in it.
#
# TWO QUESTIONS, because MSBuild answers them differently. Code (.cs, a
# project file, Directory.Build.props) recompiles the assembly, so anything
# newer than the assembly means no build since. A picture under Resources is
# only copied, never compiled - comparing it with the assembly would refuse
# for ever after a picture-only change - so each one is compared with its own
# copy in the build folder instead. Only for a local build: a folder handed
# in (-FromFolder) has no source beside it to compare with.
if (-not $FromFolder) {
    $assemblyTime = (Get-Item (Join-Path $buildOut $productAssembly)).LastWriteTimeUtc

    # The product's project and every project it references, followed through
    # ProjectReference so a change in Heron.Core counts as well.
    $projects = New-Object System.Collections.Generic.List[string]
    $toRead = New-Object System.Collections.Generic.Queue[string]
    $toRead.Enqueue((Join-Path $repoRoot $productProjPath))
    while ($toRead.Count -gt 0) {
        $proj = [System.IO.Path]::GetFullPath($toRead.Dequeue())
        if ($projects.Contains($proj) -or -not (Test-Path $proj)) { continue }
        $projects.Add($proj)
        $projText = Get-Content -Raw -Path $proj
        foreach ($ref in [regex]::Matches($projText, 'ProjectReference\s+Include="([^"]+)"')) {
            $toRead.Enqueue((Join-Path (Split-Path -Parent $proj) $ref.Groups[1].Value))
        }
    }

    $newerCode = @()
    $props = Join-Path $repoRoot "Directory.Build.props"
    if ((Test-Path $props) -and (Get-Item $props).LastWriteTimeUtc -gt $assemblyTime) { $newerCode += $props }
    foreach ($proj in $projects) {
        $newerCode += @(Get-ChildItem -Path (Split-Path -Parent $proj) -Recurse -File -Include *.cs, *.csproj -ErrorAction SilentlyContinue |
                        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' -and $_.LastWriteTimeUtc -gt $assemblyTime } |
                        ForEach-Object { $_.FullName })
    }

    $staleResources = @()
    $resourceSourceDir = Join-Path $projDir "Resources"
    if (Test-Path $resourceSourceDir) {
        foreach ($picture in Get-ChildItem -Path $resourceSourceDir -File) {
            $built = Join-Path (Join-Path $buildOut "Resources") $picture.Name
            if (-not (Test-Path $built) -or $picture.LastWriteTimeUtc -gt (Get-Item $built).LastWriteTimeUtc) {
                $staleResources += "Resources\$($picture.Name)"
            }
        }
    }

    if ($newerCode.Count -gt 0 -or $staleResources.Count -gt 0) {
        $named = @($newerCode | Select-Object -First 3 | ForEach-Object { $_.Substring($repoRoot.Length + 1) }) + @($staleResources | Select-Object -First 3)
        $total = $newerCode.Count + $staleResources.Count
        throw "The build in $buildOut is older than the code beside it - $total file(s) changed since it was made, among them: $($named -join ', '). Installing it would put old Heron into Revit $RevitVersion and report success. Nothing was changed. Build this release and run this again:`n  dotnet build $productProjPath -c $Configuration -p:RevitVersion=$RevitVersion"
    }
    Write-Host "  the build is newer than every file it was made from"
}

# THE BUILD OUTPUT USED TO BE SHARED BETWEEN ALL EIGHT RELEASES, and that is
# why this guard exists. tools/check-compile.py builds 2020 through 2027, and
# until #242 every one of them wrote into the same folder - so running it left
# 2027's assemblies sitting where a deploy for Revit 2024 would find them, and
# deploying those produced exactly one symptom: "Revit cannot run the external
# application Heron AI", with nothing to say why. Found by doing it,
# 2026-09-08.
#
# SINCE #242 EACH RELEASE HAS ITS OWN FOLDER. The sentence above said "IS
# SHARED" until 2026-09-21 - it stopped being true in the commit that rewrote
# the lines directly over it, which is how a comment outlives the code it was
# written about. The search above now asks for the release it was told, and
# the block above it refuses rather than substituting, so that collision
# cannot happen on a current checkout at all.
#
# THE GUARD STAYS ANYWAY, and is not belt and braces: it is what catches a
# folder filled by hand, a caller passing its own -p:OutputPath, and a
# leftover from before that change.
#
# WHAT THIS USED TO DO, AND THE CASE IT COULD NOT SEE. Until 2026-09-20 this
# guard read the presence of a deps.json (".NET or .NET Framework?") and then
# that file's runtimeTarget (".NET 8 or .NET 10?"). Both are PROXIES for the
# runtime rather than the runtime itself, and between them they could not tell
# net472 from net48, because neither emits a deps.json at all. So a Revit 2024
# build deployed into the 2020 folder passed every check and reported success.
#
# That was written down as a known gap on 2026-09-19 (NEEDS-CHECKING A12) and
# it happened for real the next day: .NETFramework,Version=v4.8 sitting in
# Addins\2020, found by reading the deployed assembly rather than by anything
# here.
#
# SO THIS ASKS THE ASSEMBLY WHAT IT WAS BUILT FOR. Every Heron build stamps a
# TargetFrameworkAttribute - GenerateAssemblyInfo is on in
# Directory.Build.props - and that string IS the fact the two proxies were
# standing in for. One check now, covering all eight releases and the two
# pairs neither proxy could separate.
#
# READ AS BYTES, NEVER LOADED. Reflection would lock the file this script is
# about to replace, and Windows PowerShell runs on .NET Framework, which
# cannot load a .NET 10 assembly at all - so the release most worth checking
# is the one reflection could not check. The attribute is stored as plain
# UTF-8 in the metadata, so finding it costs a read and locks nothing.

function Get-AssemblyTargetFramework {
    <#
        Every distinct TargetFrameworkAttribute value in an assembly's bytes.

        Returns an array so the caller can tell "none" from "one" from "more
        than one" and refuse on anything but exactly one. Guessing which of
        two is the real one is how a guard becomes a coin toss.
    #>
    param([string] $Path)

    $bytes = [System.IO.File]::ReadAllBytes($Path)
    $text  = [System.Text.Encoding]::UTF8.GetString($bytes)

    return @([regex]::Matches($text, '\.NET(?:Framework|CoreApp),Version=v\d+(?:\.\d+)+') |
             ForEach-Object { $_.Value } |
             Sort-Object -Unique)
}

function Get-ExpectedTargetFramework {
    <#
        The release-to-runtime table, and it is Directory.Build.props's table.

        A release not listed there is an ERROR there and an error here, never
        a guess - Autodesk has moved the runtime twice already, at 2025 and at
        2027. The old guard treated anything past 2027 as .NET 10 and would
        have happily deployed a 2027 build for a release nobody has seen.
    #>
    param([int] $Release)

    if ($Release -eq 2020) { return ".NETFramework,Version=v4.7.2" }
    if ($Release -ge 2021 -and $Release -le 2024) { return ".NETFramework,Version=v4.8" }
    if ($Release -ge 2025 -and $Release -le 2026) { return ".NETCoreApp,Version=v8.0" }
    if ($Release -eq 2027) { return ".NETCoreApp,Version=v10.0" }
    return $null
}

function Get-RuntimeName {
    <# The same fact in words a person reads, for the message. #>
    param([string] $Tfm)

    if ($Tfm -match '^\.NETFramework,Version=v(.+)$') { return ".NET Framework $($Matches[1])" }
    if ($Tfm -match '^\.NETCoreApp,Version=v(.+)$')   { return ".NET $($Matches[1] -replace '\.0$', '')" }
    return $Tfm
}

$rebuildLine = "dotnet build $productProjPath -c $Configuration -p:RevitVersion=$RevitVersion"

$wantedTfm = Get-ExpectedTargetFramework -Release ([int]$RevitVersion)
if (-not $wantedTfm) {
    throw "Heron does not know which .NET runtime Revit $RevitVersion uses, so it will not guess which build to deploy. Supported today: 2020 to 2027. Confirm the runtime for that release against the Autodesk SDK and add it to Directory.Build.props and to Get-ExpectedTargetFramework in this script."
}

$mainAssembly = Join-Path $buildOut $productAssembly
if (-not (Test-Path $mainAssembly)) {
    throw "No $productAssembly in $buildOut, so there is nothing to check and nothing to deploy. Build for this release first:`n  $rebuildLine"
}

# @() AROUND THE CALL, and it is load-bearing. PowerShell UNROLLS a
# one-element array on its way out of a function, so the array built
# inside comes back as a bare string - whose .Count is also 1, so the
# check below still passes, and whose [0] is then the first CHARACTER.
# The first run of this guard refused correctly and said the build was
# made for ".", which is how that surfaced.
$foundTfm = @(Get-AssemblyTargetFramework -Path $mainAssembly)

if ($foundTfm.Count -eq 0) {
    throw "Could not tell which runtime the build in $buildOut was made for - it carries no target framework. Rather than deploy something Revit may refuse to load without saying why, build for this release and run this again:`n  $rebuildLine"
}

if ($foundTfm.Count -gt 1) {
    throw "The build in $buildOut names more than one runtime ($($foundTfm -join ', ')), so this cannot say which it really is. Delete $buildOut, then build for this release alone:`n  $rebuildLine"
}

if ($foundTfm[0] -ne $wantedTfm) {
    throw "The build in $buildOut was made for $(Get-RuntimeName $foundTfm[0]), but Revit $RevitVersion needs $(Get-RuntimeName $wantedTfm). Revit would refuse to load it and would not say why. Since 2026-09-21 each release builds into its own folder, so this means Revit $RevitVersion has never been built here - not that another release overwrote it. Build for this one and run this again:`n  $rebuildLine"
}

Write-Host "  built for $(Get-RuntimeName $wantedTfm), which is what Revit $RevitVersion needs"

# DERIVED FROM THE RELEASE, and no longer from whether a deps.json happens
# to be lying in the build folder. The copy step below and the check after
# it both need to know whether this release carries runtime metadata, and
# reading that off the file they are about to copy was circular - the
# comment further down still records the day that bit.
$isDotNet = $wantedTfm.StartsWith(".NETCoreApp")

# Point the manifest at the deployed assembly - WHICH MANIFEST, worked out here,
# before anything is replaced, because the second-copy check below reads its id.
#
# A HANDED-IN FOLDER BRINGS ITS OWN MANIFEST - row 5b-371. Every product copies
# its .addin into its build output, so a release asset carries it beside the
# assembly. A PC that unzipped heron-project.zip has no revit\ folder at all,
# and reading the manifest only from there refused every download with "the
# Heron files are incomplete" - after the assemblies had been copied. The copy
# in the folder is also the one built with what is being installed. A local
# build still reads the source tree's, exactly as before.
$manifestSource = Join-Path $repoRoot "revit\$productProject\$productAddin"
if ($FromFolder) {
    $handedIn = Join-Path $buildOut $productAddin
    if (Test-Path $handedIn) { $manifestSource = $handedIn }
}
if (-not (Test-Path $manifestSource)) {
    throw "$manifestSource is missing, so Revit would have a DLL it never looks at. The Heron files are incomplete - fetch them again."
}

# A SECOND COPY OF THIS ADD-IN, refused before anything is replaced - D-167.
# Two manifests loading one add-in is a state Revit settles by refusing one, or
# by loading both, and it names neither. Asked here, after every other check has
# passed and before the backup, so a refusal changes nothing at all.
$ourIds = @(Get-AddinEntries -Path $manifestSource | ForEach-Object { $_.Id } | Where-Object { $_ })
$otherCopies = @(Find-OtherCopy -OurIds $ourIds)
if ($otherCopies.Count -gt 0) {
    throw "Revit $RevitVersion already has another manifest that loads '$productName': $($otherCopies -join '; '). Two copies of one add-in make Revit refuse one of them or load both, and it says neither. Remove that manifest and the folder it points to - an all-users one needs whoever installed it - then run this again. Nothing was changed."
}

# The last moment at which the install being replaced still exists. Every
# check above has passed by now, so this copies only when a deploy is really
# about to happen - a run that threw on the wrong build flavour leaves the
# previous rollback point intact rather than spending it on a no-op.
Save-PreviousInstall

# REPLACE, NEVER COPY OVER - R-38, R-38b, R-38c, added 2026-09-21.
#
# Until now this created the folder with -Force and copied into it. Copying
# over an install leaves behind every file the OLD version shipped and the new
# one does not, and Revit loads what is in the folder rather than what the
# build produced. A helper assembly dropped in version 2 goes on being loaded
# by version 1's copy of it, and the symptom is a bug that was fixed months
# ago coming back on one machine and nowhere else.
#
# NOTHING IS RENAMED AND NO .old FOLDER IS EVER MADE. AJ Tools' installer
# renames the folder aside when it cannot delete it and sweeps up later; the
# owner ruled against that on 2026-09-21, because the copies pile up until
# nobody can tell which one Revit is loading. The install refuses while Revit
# is open instead - the guard above - so by here the files are not locked.
#
# IF THE DELETE DOES NOT FULLY SUCCEED, STOP - R-38b. A clean refusal is
# recoverable, and Save-PreviousInstall has already run, so the previous
# install is in the backup folder. A half removed install is what is NOT
# recoverable, so nothing is copied after a delete that did not finish.
#
# AND SINCE 2026-11-16 THE BACKUP GOES BACK BY ITSELF - D-167. Everything from
# here to the manifest is one replace: a throw anywhere inside it lands in the
# catch at the end, which puts back what Save-PreviousInstall kept (or, on a
# first install, takes the half-copied files away) and then throws the
# original sentence with what is there now added to it.
try {
if (Test-Path $addinDir) {
    # Never anything but this product's own folder under this release's Addins
    # directory. A path that is not exactly that is a bug in the product list,
    # not a folder to delete - and Remove-Item -Recurse -Force does not ask.
    $expected = Join-Path $target $productFolder
    if ($addinDir -ne $expected) {
        throw "Refusing to delete '$addinDir': it is not '$expected', which is where '$productName' is installed. Nothing was changed."
    }

    Remove-Item $addinDir -Recurse -Force -ErrorAction SilentlyContinue

    if (Test-Path $addinDir) {
        $left = @(Get-ChildItem $addinDir -Recurse -File -ErrorAction SilentlyContinue)
        throw "Could not fully remove the previous install of '$productName' at $addinDir - $($left.Count) file(s) are still there. Something has them open. NOTHING FURTHER WAS CHANGED."
    }
}

New-Item -ItemType Directory -Force -Path $addinDir | Out-Null

# Assemblies only. Never the Revit API DLLs - they are Autodesk's, are not
# redistributable, and Revit supplies them at runtime (docs/07 section 4).
Get-ChildItem -Path $buildOut -Filter *.dll |
    Where-Object { $_.Name -notlike "RevitAPI*" -and $_.Name -notlike "AdWindows*" } |
    ForEach-Object {
        Copy-Item $_.FullName -Destination $addinDir -Force
        Write-Host "  $($_.Name)"
    }

# Ribbon icons. IconLoader looks for them in Resources beside the assembly,
# so the folder has to travel with it - without them the buttons deploy blank.
$resourceSource = Join-Path $buildOut "Resources"
if (Test-Path $resourceSource) {
    $resourceTarget = Join-Path $addinDir "Resources"
    New-Item -ItemType Directory -Force -Path $resourceTarget | Out-Null
    Get-ChildItem -Path $resourceSource -File | ForEach-Object {
        Copy-Item $_.FullName -Destination $resourceTarget -Force
        Write-Host "  Resources\$($_.Name)"
    }
}

# The runtime metadata. A .NET build (Revit 2025+) emits deps.json - and for
# some project shapes runtimeconfig.json - naming the runtime and every
# dependency the host must resolve. THE ASSEMBLIES ALONE ARE NOT A DEPLOYMENT.
#
# This was missed until 2026-09-12: the check above USED TO read deps.json to
# decide whether the build was the right flavour, and then the copy took
# *.dll only, so the file the check had just relied on was left behind. A
# guard that passes while the thing it guards is broken is worse than no
# guard - it was the reason nobody looked here.
#
# That circularity is gone since 2026-09-20: the flavour comes from the
# assembly's own target framework, and deps.json is now only ever a file to
# copy. The paragraph stays because the lesson did not go with it.
#
# .NET Framework (2020-2024) emits neither, so there is nothing to copy and
# nothing to check. That is why this went unnoticed: 2024 is the release
# everything has been proved on.
if ($isDotNet) {
    $runtimeFiles = Get-ChildItem -Path $buildOut -Filter "*.json" |
                    Where-Object { $_.Name -like "*.deps.json" -or $_.Name -like "*.runtimeconfig.json" }

    if (-not $runtimeFiles) {
        throw "Revit $RevitVersion needs .NET runtime metadata and the build in $buildOut has none. Revit would load the assembly and fail to resolve its dependencies, reporting only that it cannot run the external application. Rebuild first:`n  $rebuildLine"
    }

    $runtimeFiles | ForEach-Object {
        Copy-Item $_.FullName -Destination $addinDir -Force
        Write-Host "  $($_.Name)"
    }
}

$pdb = Get-ChildItem -Path $buildOut -Filter *.pdb -ErrorAction SilentlyContinue
if ($Configuration -eq "Debug" -and $pdb) {
    $pdb | ForEach-Object { Copy-Item $_.FullName -Destination $addinDir -Force }
}

# THE DOWNLOAD MARK, cleared on the files Revit will actually load - R-37.
#
# Windows stamps anything that arrived through a browser with a zone marker,
# and Copy-Item carries that marker along with the file. A marked assembly
# makes Revit refuse the add-in with a message naming nothing useful, so the
# person looking at it has no way to tell what is wrong. AJ Tools' installer
# hit this and clears the marker twice; L1 in docs/work-notes/plans/
# plugin-extension/04-lessons-from-aj-tools.md.
#
# A build made on this machine carries no marker, so this is a no-op most of
# the time. It is not a no-op for somebody who downloaded the repository as a
# zip, which is how most people will first get Heron.
#
# SilentlyContinue because a missing marker is the normal case and is not a
# failure, and because the cmdlet is not worth stopping a good deploy over.
Get-ChildItem -Path $addinDir -File -Recurse | ForEach-Object {
    Unblock-File -Path $_.FullName -ErrorAction SilentlyContinue
}

# Verify what was WRITTEN, not what was intended. The deployed folder is what
# Revit reads, and every failure this script has caused looked like success at
# this point.
$deployedDll  = Join-Path $addinDir $productAssembly
$deployedDeps = Join-Path $addinDir ($productProject + ".deps.json")

if (-not (Test-Path $deployedDll)) {
    throw "Deployment finished but $deployedDll is not there. Nothing was installed."
}
if ($isDotNet -and -not (Test-Path $deployedDeps)) {
    throw "Deployment finished but $deployedDeps is not there, and Revit $RevitVersion needs it. Do not start Revit against this folder."
}

# Point the manifest at the deployed assembly - $manifestSource was worked out
# before the backup, above, because the second-copy check reads its id.
#
# Point the shipped manifest at where the assembly actually landed. The file
# in the repository names the DLL; the deployed one names the path under the
# release folder.
$needle      = "<Assembly>$productAssembly</Assembly>"
$replacement = "<Assembly>$productFolder\$productAssembly</Assembly>"
$manifestXml = Get-Content $manifestSource -Raw

# STRING.REPLACE DOES NOT FAIL WHEN IT MATCHES NOTHING. It hands back the
# string unchanged and says nothing, so a manifest that spells the assembly
# differently - a rename, a stray space, a line break inside the element -
# would deploy pointing at a DLL one folder up from where the file is. Revit
# would find the manifest, fail to find the assembly, and report only that it
# cannot run the external application.
#
# Until 2026-09-21 tools/check-package.py caught that by reading the literal
# out of this script and looking for it in Heron.addin. It could do that while
# the literal was a literal. The name now comes from the product list, so the
# check moved in here, where it can see the real value.
if (-not $manifestXml.Contains($needle)) {
    throw "$manifestSource does not contain '$needle', so pointing it at the deployed assembly would silently do nothing and Revit would look for '$productAssembly' in the wrong folder. The manifest and platform\heron-products.json disagree about what '$productName' builds. Nothing was written."
}

$manifestXml.Replace($needle, $replacement) | Set-Content -Path $manifest -Encoding UTF8

# And the manifest, which is the first file Revit reads. It is written here
# rather than copied, so it should carry no marker - cleared anyway, because
# the cost is nothing and the failure it prevents is unreadable.
Unblock-File -Path $manifest -ErrorAction SilentlyContinue
}
catch {
    # The replace above did not finish - put things back first, then say both:
    # what went wrong, and what is in the folder now. D-167.
    $why = $_.Exception.Message
    # Restore-PreviousInstall catches what it can; this catches what it
    # cannot, so the first sentence - what went wrong - is never lost.
    try { $now = Restore-PreviousInstall }
    catch { $now = "Putting back the install that was there before failed too ($($_.Exception.Message)). It is kept in $backupDir; put it back with:`n  .\tools\deploy-addin.ps1 -RevitVersion $RevitVersion -Product $Product -Rollback" }
    throw "$why`n$now"
}

Write-Host ""
Write-Host "Deployed to $addinDir"
Write-Host "Manifest    $manifest"
Write-Host ""
Write-Host "Next:"
Write-Host "  1. Start Revit $RevitVersion"
Write-Host "  2. Look for the $($chosen.tab) tab on the ribbon"
if ($Product -eq "heron-bridge") {
    Write-Host "     Ribbon > Heron > AI Bridge > Heron   (click to connect, click again to disconnect)"
    Write-Host "  3. python mcp\client\heron_bridge_client.py ping"
}
