# Heron-Agent:  HERON-INS-ENV-002
# Heron-Step:   1
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

<#
.SYNOPSIS
    Environment detection - which Revit is installed, which is open, and
    where its add-ins go.

.DESCRIPTION
    Dot-source this rather than repeating the checks. Two scripts asking the
    same question in two slightly different ways is how they end up
    disagreeing about whether it is safe to install.

    The rule this exists to enforce: Revit holds a lock on every assembly it
    has loaded, so an add-in cannot be replaced underneath a running Revit.
    Copying anyway half-updates and looks like it worked, which is the worst
    of the possible outcomes - the user gets a mix of old and new code and no
    error to explain it (docs/07).

    The check is PER VERSION. Revit 2024 being open says nothing about
    whether it is safe to install for 2020, and refusing everything because
    one Revit is open is a needless obstacle on a machine with three
    installed.

    NOTHING HERE EVER CLOSES REVIT, and nothing that uses it may either.

    An open Revit almost certainly has a model in it, and that model almost
    certainly has unsaved work. Closing it to make an install proceed would
    destroy hours of somebody's modelling to save them one click. There is no
    flag for it, no -Force, and no "it looked idle" - the only correct
    behaviour is to detect it, name the release, say what to close, and stop.

    Detect, report, refuse. The decision to close a model belongs to the
    person who has it open, always.
#>

function Get-AutodeskRevitRecord {
    <#
    .SYNOPSIS
        Autodesk's own record of where each Revit release was installed -
        one Release and Folder per Revit that is really there. READ ONLY.
    .DESCRIPTION
        Revit's installer writes the folder it used into the registry, under
        SOFTWARE\Autodesk\Revit\<year>\<product>, as InstallationLocation.
        That is the one place that knows a Revit put on another drive, which
        the look under Program Files never finds (row 5b-2380).

        NO YEAR AND NO PRODUCT CODE IS TYPED HERE (D-05): every four-digit key
        is read, and every product under it that names a folder. The product
        key carries a language, so spelling one out would find one country's
        Revit.

        A RECORD IS BELIEVED ONLY WHEN Revit.exe IS IN THE FOLDER. An uninstall
        can leave the record behind. Revit LT is passed over: it loads no
        add-ins.

        A registry that cannot be read is no record, never an error - the look
        under Program Files still stands.
    .PARAMETER Revit
        The SOFTWARE\Autodesk\Revit key, already open. Left out, the real one
        is opened for reading; a test hands in one of its own.
    #>
    param($Revit)

    $records = @()
    try {
        if ($null -eq $Revit) {
            # The 64-bit view by name: Revit is 64-bit only, and a 32-bit
            # PowerShell would be shown a different SOFTWARE.
            $machine = [Microsoft.Win32.RegistryKey]::OpenBaseKey(
                [Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
            $Revit = $machine.OpenSubKey("SOFTWARE\Autodesk\Revit", $false)
        }
        if ($null -eq $Revit) { return @() }

        foreach ($year in @($Revit.GetSubKeyNames())) {
            if ($year -notmatch '^\d{4}$') { continue }
            $release = $Revit.OpenSubKey($year)
            if ($null -eq $release) { continue }

            foreach ($name in @($release.GetSubKeyNames())) {
                # One product at a time: a folder on a drive that is gone, or
                # a value that is no path, loses that record and no other.
                try {
                    $product = $release.OpenSubKey($name)
                    if ($null -eq $product) { continue }
                    $folder = [string]$product.GetValue("InstallationLocation")
                    if (-not $folder) { continue }
                    if ([string]$product.GetValue("ProductName") -match '\bLT\b') { continue }
                    # .NET's own calls, because Join-Path stops on a drive
                    # letter this PC does not have.
                    if (-not [IO.File]::Exists([IO.Path]::Combine($folder, "Revit.exe"))) { continue }
                    $records += [PSCustomObject]@{ Release = $year; Folder = $folder }
                } catch { continue }
            }
        }
    } catch { }
    return @($records)
}

function Get-InstalledRevit {
    <#
    .SYNOPSIS
        Every Revit release installed on this machine, oldest first.
    .DESCRIPTION
        Discovered, never from a fixed list of years - a hardcoded upper bound
        makes the next Revit release invisible to Heron's own installer, and
        D-05 promises 2020 to latest, permanently.

        TWO LOOKS, and a release found by either is installed: Autodesk's own
        record, which knows a Revit on another drive, and the folders under
        Program Files, which stand when the record is missing.
    #>
    $found = @(Get-AutodeskRevitRecord | ForEach-Object { $_.Release })

    $autodesk = Join-Path ${env:ProgramFiles} "Autodesk"
    if (Test-Path $autodesk) {
        $found += @(Get-ChildItem -Path $autodesk -Directory -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match '^Revit (\d{4})$' -and (Test-Path (Join-Path $_.FullName "Revit.exe")) } |
            ForEach-Object { $_.Name.Substring(6) })
    }

    return @($found | Sort-Object -Unique)
}

function Get-HeronFolder {
    <#
    .SYNOPSIS
        One of the folders the install scripts need, read from the list the
        add-in's own path code wrote: platform\heron-folders.json.
    .DESCRIPTION
        NOTHING HERE BUILDS A HERON PATH, and that is Q-58, decided on
        2026-11-15. platform/README.md rule 3 says HeronPaths is the only thing
        that may, and a .ps1 cannot call a C# class - it runs before any Heron
        assembly is on the PC. So HeronPaths writes the folders down
        (tests/Heron.Folders.TestHost, through tools/heron-folders.py --write)
        and this reads them. tests/test_heron_folders.py fails when the list
        and the code disagree, and when a script spells a folder itself.

        Each entry names a Windows special folder and the parts under it. The
        special folder is resolved with [Environment]::GetFolderPath, the call
        HeronPaths makes, so the script and the add-in name one folder even
        where an environment variable says otherwise.

        STOPS, BY NAME, when the list is missing or does not have the folder
        asked for. Guessing a path instead is the second owner Q-58 removes.
        Nothing has been changed by then: every caller asks before it copies.
    .PARAMETER Name
        The folder's name in the list - RevitAddins, InstallBackup.
    .PARAMETER Fill
        The blanks the entry has, by name - @{ release = "2024" }. A value that
        could step out of its folder is refused.
    #>
    param(
        [Parameter(Mandatory = $true)][string] $Name,
        [hashtable] $Fill = @{}
    )

    # Beside the tools folder this file sits in - a checkout and an unzipped
    # heron-project.zip have the same shape (tools/build-release-assets.py).
    $listPath = Join-Path (Split-Path -Parent $PSScriptRoot) "platform\heron-folders.json"
    if (-not (Test-Path $listPath)) {
        throw "Heron's folder list is not at $listPath, so this cannot tell where '$Name' is, and nothing was changed. The Heron files are incomplete - fetch them again."
    }

    $list = Get-Content $listPath -Raw | ConvertFrom-Json
    $entry = $null
    if ($list.folders) { $entry = $list.folders.PSObject.Properties[$Name] }
    if (-not $entry) {
        throw "Heron's folder list at $listPath has no folder called '$Name', so nothing was changed. The Heron files do not match each other - fetch them again."
    }
    $entry = $entry.Value

    try {
        $special = [Environment+SpecialFolder]([string]$entry.under)
    } catch {
        throw "Heron's folder list names '$($entry.under)' for '$Name', which is not a Windows folder this PowerShell knows, so nothing was changed. Fetch the Heron files again."
    }
    $path = [Environment]::GetFolderPath($special)
    if (-not $path) {
        throw "Windows has no $($entry.under) folder for this account, so '$Name' has nowhere to be and nothing was changed. Run this as the person who uses Revit on this PC."
    }

    foreach ($part in @($entry.parts)) {
        $filled = [string]$part
        foreach ($key in $Fill.Keys) {
            $value = [string]$Fill[$key]
            if ($value -match '[\\/]' -or $value -eq '..' -or $value -eq '.' -or $value -eq '') {
                throw "'$value' is not a $key this can put in a folder name, so nothing was changed."
            }
            $filled = $filled.Replace("{$key}", $value)
        }
        if ($filled -match '[{}]') {
            throw "Heron's folder list wants '$filled' filled in for '$Name' and nothing was given for it, so nothing was changed."
        }
        $path = Join-Path $path $filled
    }
    return $path
}

function Get-RevitAddinsFolder {
    <#
    .SYNOPSIS
        Where Revit scans for add-in manifests, for one release.
    .DESCRIPTION
        PER USER, never all-user. docs/07 section 5: the target is a BIM
        modeller on a locked-down corporate machine, so Heron promises an
        install that needs no administrator. ProgramData and Program Files
        are the paths that break that promise, and Revit 2027 moved the
        all-user location from one to the other - which is why naming them is
        not enough on its own and neither ever appears here.

        ONE OWNER, AND SINCE 2026-11-16 IT IS HeronPaths.RevitAddins. This
        function spelled the path until then - deploy-addin.ps1 had built it
        itself and the installer was about to build a third copy in C# on
        2026-09-21, which tools/check-structure.py refused. Both still ask
        here; this asks the list HeronPaths wrote (Get-HeronFolder, Q-58). The
        folder belongs to Autodesk rather than to Heron - other vendors'
        add-ins sit in it - so nothing may ever treat it as Heron's to clear.

        NOT CREATED. A release nobody has installed has no Addins folder, and
        making one would leave a folder behind and answer no question.

        THE ALL-USERS FOLDERS ARE ASKED OF THE SAME LIST, BELOW, AND ONLY TO BE
        READ - Get-RevitAllUserAddinsFolders, added 2026-11-16 for the
        second-copy check (D-167). Heron still never installs there.
    .PARAMETER RevitVersion
        The four-digit release, as a string.
    #>
    param([Parameter(Mandatory = $true)][string] $RevitVersion)

    return (Get-HeronFolder -Name RevitAddins -Fill @{ release = $RevitVersion })
}

function Get-HeronLeftover {
    <#
    .SYNOPSIS
        What an unfinished removal left of one product in one Revit release, or
        nothing. READ ONLY - row 5b-2387.
    .DESCRIPTION
        A removal takes the .addin file first and the folder after it, so a file
        something holds open leaves a folder Revit never looks in, and a look
        for a whole install says Heron is not there. This is the other look. The
        installer asks it before an uninstall (WindowsAdapters.cs), and
        deploy-addin.ps1 -Remove deletes what it names and nothing else.

        ONLY THIS PRODUCT'S OWN FOLDER, IN THE FOLDER REVIT SCANS, AND ONLY
        FILES KNOWN TO BE HERON'S. The Addins folder is Autodesk's and holds
        other people's add-ins, and a folder called Heron with no .addin beside
        it is no proof of anything. A file is Heron's when it is

          called Heron.<something>.dll, .pdb or .json, or
          of a kind Heron ships AND the same bytes as the copy the removal kept
          before it began (HeronPaths.InstallBackup). Every removal keeps that
          copy first, so what a half-finished one left is always in it.

        Everything else is returned under Others, to be named and left alone.
        An empty folder counts only when such a copy was kept.

        A LONE .addin COUNTS TOO, when it names this product's assembly and the
        assembly is gone: that one makes Revit complain at every start.
    .OUTPUTS
        Nothing when the product is whole or not there at all; else one object:
        Folder, Files (full paths), Others (names inside the folder), Manifest
        (the lone .addin's path, or $null).
    #>
    param(
        [Parameter(Mandatory = $true)][string] $RevitVersion,
        [Parameter(Mandatory = $true)][string] $Folder,
        [Parameter(Mandatory = $true)][string] $Addin,
        [Parameter(Mandatory = $true)][string] $Assembly
    )

    $addins   = Get-RevitAddinsFolder -RevitVersion $RevitVersion
    $dir      = Join-Path $addins $Folder
    $manifest = Join-Path $addins $Addin

    $hasManifest = Test-Path -LiteralPath $manifest -PathType Leaf
    if ($hasManifest -and (Test-Path -LiteralPath (Join-Path $dir $Assembly) -PathType Leaf)) { return }

    $lone = $null
    if ($hasManifest) {
        $points = "<Assembly>$Folder\$Assembly</Assembly>"
        if ((Get-Content -LiteralPath $manifest -Raw -ErrorAction SilentlyContinue) -like "*$points*") { $lone = $manifest }
    }

    $files  = @()
    $others = @()
    $empty  = $false
    $item   = Get-Item -LiteralPath $dir -Force -ErrorAction SilentlyContinue
    # A link to somewhere else is somebody's own arrangement, never followed.
    if ($item -and $item.PSIsContainer -and -not ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        $kept = Get-HeronFolder -Name InstallBackup -Fill @{ release = $RevitVersion; folder = $Folder }
        # replaced.json is written last, so without it the copy is not whole.
        $keptWhole = Test-Path -LiteralPath (Join-Path $kept "replaced.json") -PathType Leaf
        $keptDir   = Join-Path $kept $Folder

        foreach ($file in @(Get-ChildItem -LiteralPath $item.FullName -Recurse -File -Force -ErrorAction SilentlyContinue)) {
            $inside = $file.FullName.Substring($item.FullName.Length).TrimStart('\')
            $ours   = $inside -match '^Heron\.[^\\]*\.(dll|pdb|json)$'
            if (-not $ours -and $keptWhole -and $inside -match '^([^\\]+\.(dll|pdb|json)|Resources\\[^\\]+\.png)$') {
                $same = Join-Path $keptDir $inside
                if ((Test-Path -LiteralPath $same -PathType Leaf) -and (Get-Item -LiteralPath $same -Force).Length -eq $file.Length) {
                    # ONE THAT CANNOT EVEN BE READ is held shut by a program: it
                    # stays Heron's by name and size, and the delete then says so.
                    $here = Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256 -ErrorAction SilentlyContinue
                    $ours = (-not $here) -or ($here.Hash -eq (Get-FileHash -LiteralPath $same -Algorithm SHA256).Hash)
                }
            }
            if ($ours) { $files += $file.FullName } else { $others += $inside }
        }
        $empty = $keptWhole -and $files.Count -eq 0 -and $others.Count -eq 0
    }

    if (-not $lone -and $files.Count -eq 0 -and -not $empty) { return }

    [pscustomobject]@{ Folder = $dir; Files = $files; Others = $others; Manifest = $lone }
}

function Get-HeronLeftoverProduct {
    <#
    .SYNOPSIS
        The ids of the products an unfinished removal left something of in one
        Revit release - Get-HeronLeftover, asked of every product in
        platform\heron-products.json that has a folder.
    #>
    param([Parameter(Mandatory = $true)][string] $RevitVersion)

    $listPath = Join-Path (Split-Path -Parent $PSScriptRoot) "platform\heron-products.json"
    foreach ($one in @((Get-Content -LiteralPath $listPath -Raw | ConvertFrom-Json).products)) {
        if (-not $one.folder) { continue }
        if (Get-HeronLeftover -RevitVersion $RevitVersion -Folder $one.folder -Addin $one.addin -Assembly $one.assembly) { $one.id }
    }
}

function Get-RevitAllUserAddinsFolders {
    <#
    .SYNOPSIS
        The all-users folders Revit ALSO reads manifests from, for one release -
        TO BE READ, NEVER WRITTEN.
    .DESCRIPTION
        HERON NEVER INSTALLS HERE, and nothing may use this to do so: writing
        either needs administrator rights, which Heron promises not to need
        (docs/07 section 5). It exists for one reader, deploy-addin.ps1's
        second-copy check (D-167): a Heron manifest an administrator put in one
        of these is a second copy Revit refuses or loads twice, and the
        modeller is told only that it cannot run the external application.

        BOTH, FOR EVERY RELEASE. Revit 2020 to 2026 read ProgramData; 2027
        moved the all-users folder to Program Files (the revit-version-support
        skill). Returning both costs one missing folder, and guessing which a
        future release reads is the mistake Directory.Build.props refuses.

        ASKED, NOT SPELLED, since 2026-11-16: HeronPaths.RevitAllUserAddins owns
        both, and its list names each by the special folder it starts at
        (Get-HeronFolder, Q-58). This function spelled them from ProgramData and
        ProgramFiles until then; tests/test_heron_folders.py fails when a name
        asked here is not in the list, or the list has one not asked here.

        NOT CREATED, for the same reason as above.
    .PARAMETER RevitVersion
        The four-digit release, as a string.
    #>
    param([Parameter(Mandatory = $true)][string] $RevitVersion)

    return @(
        (Get-HeronFolder -Name RevitAllUserAddinsCommonApplicationData -Fill @{ release = $RevitVersion }),
        (Get-HeronFolder -Name RevitAllUserAddinsProgramFiles -Fill @{ release = $RevitVersion })
    )
}

function Get-RunningRevit {
    <#
    .SYNOPSIS
        Every Revit currently open, with the release each one is.
    .DESCRIPTION
        Version comes from the executable path, which is the only thing that
        reliably distinguishes one running Revit from another: the release
        Autodesk's own record gives for that folder, and otherwise the year
        written in the path. The record is asked first, because a Revit on
        another drive can sit in a folder that names no year, or the wrong
        one. Where it cannot be read - a process this account cannot query - Version is
        $null, and callers must treat that as "unproven", never as "safe".

        Matches the process named exactly Revit, so the worksharing monitor
        and the accelerator are correctly ignored: they hold no lock on the
        add-in.
    #>
    $found = @()
    $records = $null
    foreach ($proc in @(Get-Process -Name "Revit" -ErrorAction SilentlyContinue)) {
        $path = $null
        try { $path = $proc.Path } catch { $path = $null }

        $version = $null
        if ($path) {
            if ($null -eq $records) { $records = @(Get-AutodeskRevitRecord) }
            $folder = [IO.Path]::GetDirectoryName($path)
            foreach ($record in $records) {
                if ($record.Folder.TrimEnd('\', '/') -ieq $folder) { $version = $record.Release; break }
            }
            if (-not $version -and $path -match 'Revit[ _]?(\d{4})') { $version = $matches[1] }
        }

        $found += [PSCustomObject]@{
            Version   = $version
            ProcessId = $proc.Id
            Path      = $path
        }
    }
    return @($found)
}

function Get-RevitBlockReason {
    <#
    .SYNOPSIS
        Why installing for this release is unsafe right now, or $null if it
        is safe.
    .PARAMETER RevitVersion
        The release about to be installed for.
    .PARAMETER Running
        The result of Get-RunningRevit. Pass it in rather than re-reading, so
        one report describes one moment.
    #>
    param(
        [Parameter(Mandatory = $true)] [string] $RevitVersion,
        $Running
    )

    # An empty array handed to a parameter arrives as $null, and @($null) is a
    # one-element array holding nothing. Without this filter, "no Revit open"
    # read as "one Revit open, release unknown" and blocked every install.
    $open = @(@($Running) | Where-Object { $null -ne $_ })

    # An unidentifiable Revit blocks everything. It might be this one, and a
    # guess that lands wrong produces a silently half-updated install.
    foreach ($r in $open) {
        if ($null -eq $r.Version) {
            return "a Revit is open (process $($r.ProcessId)) and its release could not be determined, so no version can be replaced safely"
        }
    }

    foreach ($r in $open) {
        if ($r.Version -eq $RevitVersion) {
            return "Revit $RevitVersion is open (process $($r.ProcessId))"
        }
    }

    return $null
}

function Format-RunningRevit {
    <#
    .SYNOPSIS
        The open releases as one readable phrase, for a message to a person.
    #>
    param($Running)

    $list = @(@($Running) | Where-Object { $null -ne $_ })
    if ($list.Count -eq 0) { return "none" }

    return (($list | ForEach-Object {
        if ($_.Version) { "Revit $($_.Version)" } else { "Revit (release unknown)" }
    } | Sort-Object -Unique) -join ", ")
}

function Get-PythonStatus {
    <#
    .SYNOPSIS
        Is Python present, and does it have the MCP package and PyYAML?
    .DESCRIPTION
        Heron's MCP server is Python (D-06, Q-39), so Python is a prerequisite
        and not an optional extra. It was never written down as one, which is
        how a prerequisite becomes a surprise on somebody else's machine.

        Two packages are asked for, not one. The MCP package is what the
        server is served by; PyYAML is the one package requirements.txt calls
        REQUIRED, and installing mcp does not bring it (row 5b-201). Asking
        for mcp alone passed a PC on which every question to Heron's
        knowledge then answered "needs PyYAML".

        NONE OF THIS NEEDS ADMINISTRATOR RIGHTS, which is the part worth
        knowing on a locked-down company laptop: the Microsoft Store build and
        winget both install Python per-user, into AppData, and pip installs
        into a per-user site-packages folder.

        Returns an object rather than printing, so the caller decides how loud
        to be about it.
    #>
    $result = [PSCustomObject]@{
        Found     = $false
        Command   = $null
        Version   = $null
        HasMcp    = $false
        HasYaml   = $false
        PerUser   = $false
    }

    foreach ($candidate in @("python", "py")) {
        $exe = (Get-Command $candidate -ErrorAction SilentlyContinue)
        if (-not $exe) { continue }
        try {
            $version = & $candidate --version 2>&1 | Select-Object -First 1
        } catch { continue }
        if ($LASTEXITCODE -ne 0 -or -not $version) { continue }

        $result.Found = $true
        $result.Command = $candidate
        $result.Version = "$version".Trim()

        # Where it lives says whether it needed admin to get there.
        try {
            $where = & $candidate -c "import sys; print(sys.executable)" 2>$null
            $result.PerUser = ("$where" -like "*\AppData\*")
        } catch { }

        try {
            & $candidate -c "import mcp" 2>$null | Out-Null
            $result.HasMcp = ($LASTEXITCODE -eq 0)
        } catch { }

        try {
            & $candidate -c "import yaml" 2>$null | Out-Null
            $result.HasYaml = ($LASTEXITCODE -eq 0)
        } catch { }
        break
    }

    return $result
}

function Write-PythonAdvice {
    <#
    .SYNOPSIS
        Says exactly what to install, in commands that need no admin rights.
    #>
    param($Python)

    if (-not $Python.Found) {
        Write-Host "    Python is not installed. Heron's MCP server needs it." -ForegroundColor Yellow
        Write-Host "    Install it for yourself only - no administrator rights required:"
        Write-Host "        winget install Python.Python.3.12 --scope user" -ForegroundColor White
        Write-Host "    or get it from the Microsoft Store, which is also per-user."
        Write-Host "    Then run this again."
        return $false
    }

    # Both are named in one go: a PC missing both would otherwise be sent round
    # twice (row 5b-201). ONE line installs both - requirements-lock.txt's own,
    # every version pinned and hashed, the file HeronInstaller.exe installs
    # from. Unpinned, `pip install mcp` pulled a cryptography that broke on
    # import on 2026-09-16 (row 5b-944). The lock is for Python 3.11 to 3.14,
    # as its header says, so a Python outside that is told so first.
    $missing = @()
    if (-not $Python.HasYaml) { $missing += "PyYAML" }
    if (-not $Python.HasMcp)  { $missing += "the MCP package" }
    if ($missing.Count -gt 0) {
        $verb = if ($missing.Count -gt 1) { "are" } else { "is" }
        Write-Host "    Python is here ($($Python.Version)) but $($missing -join ' and ') $verb not." -ForegroundColor Yellow
        if ("$($Python.Version)" -notmatch '^Python 3\.(1[1-4])(\.|$)') {
            Write-Host "    Heron's pinned packages are for Python 3.11 to 3.14 - install one for yourself first:"
            Write-Host "        winget install Python.Python.3.12 --scope user" -ForegroundColor White
            Write-Host "    then, in a NEW terminal, in the Heron folder:"
        } else {
            Write-Host "    Install into your own profile, in the Heron folder - no administrator rights required:"
        }
        Write-Host "        $($Python.Command) -m pip install --user --require-hashes -r requirements-lock.txt" -ForegroundColor White
        Write-Host "    Then run this again."
        return $false
    }

    return $true
}
