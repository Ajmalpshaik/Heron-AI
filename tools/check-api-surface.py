# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
Check every Revit API member Heron uses against every supported release.

    python tools/check-api-surface.py                 2020 through 2027
    python tools/check-api-surface.py 2025 2026       just those

WHY IT EXISTS — it reads what the releases actually ship
-------------------------------------------------------
`tools/check-compile.py` is the stronger check and should be run first. This
was written while that gate stopped at Revit 2024 off Windows, leaving the
newest three releases with nothing checking them at all.

That gap closed on 2026-08-28 - the compile gate now reaches 2020 through 2027
anywhere, given an SDK carrying the WindowsDesktop targets (docs/30 section 2a).
This is therefore no longer the only cover for those releases, and is still
worth running, because it answers a question a compile does not: it reads the
SHIPPED assemblies for all eight releases at once, where a compile reads the
NuGet reference packages for the single release it is building.

It remains the sharpest tool for the failure that has actually happened here:
**a member that simply does not exist in a release.** `Document.CreationGUID`
compiled clean on 2024 and does not exist on 2020; it had been read several
times and survived every reading.

It works by reading the COMPILED add-in's reference tables — exactly the types
and members the code calls, not what a regex over the source can find — and
looking each one up in that release's shipped reference assemblies from NuGet.

WHAT IT DOES NOT DO
-------------------
**Matching is by name.** A member that still exists but changed SIGNATURE
passes here and would fail a real compile. So this SUPPLEMENTS check-compile.py
and never replaces it: where a release can be compiled, compiling is the
better answer.

And as ever, neither one says anything about behaviour. `D3` in
NEEDS-CHECKING.md — move the ducts, then measure one — is still what catches a
unit error.

VALIDATE IT BEFORE TRUSTING A CLEAN RESULT
------------------------------------------
A checker that finds nothing is evidence about the checker until it has been
shown to catch something. Put `doc.CreationGUID` back into
`RevitWrite.DocumentKey()`, build for 2024, run this against 2020, and it must
report the missing member. That is how this tool was accepted in the first
place, and it is worth repeating after any change to it.
"""

import io
import os
import shutil
import subprocess
import sys
import urllib.request
import zipfile

sys.path.insert(0, os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "brain"))

import heron_dotnet as NET  # noqa: E402

# THE ONE LIST OF RELEASES HERON CLAIMS, read where check-compile.py reads it
# (PROPOSALS F2). This file typed its own copy until 2026-11-15.
ALL_VERSIONS = NET.RELEASES

# The add-in is the only assembly that references Revit at all - Heron.Bridge
# and Heron.Core are Revit-free by construction, which check-structure.py
# enforces. So there is exactly one thing to read.
BUILD_VERSION = "2024"

# THE RELEASE IS A FOLDER IN THE PATH since 2026-09-21 - Directory.Build.props
# gives every release its own, so 2020, 2024 and 2027 can sit on disk together
# rather than overwriting one another. This reads the one it just built, named
# rather than guessed, so it can never end up measuring a different release's
# assembly and reporting the answer as if it were this one's.
#
# .props, AND NOT A .targets FILE - this line named a .targets one until
# 2026-09-21, and no such file exists in this repository. Directory.Build.props
# says in capitals why it has to be .props: OutDir and ProjectDepsFilePath are
# both derived from OutputPath BEFORE a .targets file is imported, so setting
# it there was measured leaving the assemblies in the new folder and the
# deps.json in the old, with Revit 2027 refusing to load. A wrong pointer sends
# the next reader down the one dead end that was written up so nobody would
# walk it again. tests/test_deploy_script.py derives the check from this file,
# so the next wrong pointer is caught rather than read.
ADDIN = os.path.join("revit", "Heron.Revit.Addin", "bin", "x64", "Debug",
                     BUILD_VERSION, "Heron.Revit.Addin.dll")

TOOL_DIR = os.path.join("tools", "api-surface")
CACHE = os.path.join(TOOL_DIR, ".assemblies")     # gitignored: bin/obj rules do not cover it

FEED = "https://api.nuget.org/v3-flatcontainer"
PACKAGES = ["nice3point.revit.api.revitapi", "nice3point.revit.api.revitapiui"]


def newest_release(package, year):
    """The newest non-preview package for that Revit year."""
    url = "%s/%s/index.json" % (FEED, package)
    with urllib.request.urlopen(url, timeout=60) as fh:
        body = fh.read().decode("utf-8")
    found = []
    for chunk in body.replace('"', " ").replace(",", " ").split():
        if chunk.startswith(year + ".") and "preview" not in chunk:
            found.append(chunk)
    if not found:
        return None
    # Sort numerically, not lexically: 2024.10 is newer than 2024.9.
    return sorted(found, key=lambda v: [int(p) if p.isdigit() else 0
                                        for p in v.split(".")])[-1]


def fetch(year):
    """Put that release's reference assemblies in the cache. Returns the dir."""
    target = os.path.join(CACHE, year)
    if os.path.isdir(target) and os.listdir(target):
        return target
    os.makedirs(target, exist_ok=True)

    for package in PACKAGES:
        version = newest_release(package, year)
        if version is None:
            print("   no published %s for Revit %s" % (package, year))
            continue
        url = "%s/%s/%s/%s.%s.nupkg" % (FEED, package, version, package, version)
        local = os.path.join(target, "package.zip")
        urllib.request.urlretrieve(url, local)
        with zipfile.ZipFile(local) as zf:
            for name in zf.namelist():
                # ref/ holds the reference assemblies; lib/ would be the real
                # ones, which are Autodesk's and not ours to carry around.
                if name.endswith(".dll") and "/ref/" in "/" + name:
                    data = zf.read(name)
                    out = os.path.join(target, os.path.basename(name))
                    with io.open(out, "wb") as fh:
                        fh.write(data)
        os.remove(local)
    return target


def main():
    # HELP IS PRINTED AND AN UNKNOWN FLAG IS REFUSED (issue #2205). A word
    # starting with a dash was dropped, the list of releases was then empty,
    # and empty means all of them - so --help began a build of every release.
    if "-h" in sys.argv[1:] or "--help" in sys.argv[1:]:
        print(__doc__.strip())
        return 0
    flags = [a for a in sys.argv[1:] if a.startswith("-")]
    if flags:
        print("This takes Revit releases and no flag but --help: %s" % ", ".join(flags))
        print("Nothing was built.")
        return 2
    wanted = sys.argv[1:] or ALL_VERSIONS
    unknown = [v for v in wanted if v not in ALL_VERSIONS]
    if unknown:
        print("Heron does not know these releases: %s" % ", ".join(unknown))
        return 2

    # NOT RUN IS EXIT 3, NOT 1 - row 5b-150. With no `dotnet` this raised a
    # FileNotFoundError traceback and exited 1, the code a missing member
    # uses, so "Heron calls an API Revit 2020 does not have" and "this machine
    # has no .NET" read the same. Asked after the argument question, as
    # api-changes.py and check-fragments-compile.py ask theirs.
    if shutil.which("dotnet") is None:
        print("NOT RUN - there is no `dotnet` on PATH, so the add-in cannot be "
              "built or read and nothing is claimed about any release.")
        print("          apt-get install -y dotnet-sdk-10.0 (heron-ship section 5)")
        return 3

    # BUILD THE ADD-IN FIRST, AND ALWAYS FOR THE SAME RELEASE.
    #
    # This tool reads ONE compiled binary and checks its Revit references against
    # every release. That only means anything if the binary was built for a KNOWN
    # release - and until 2026-09-06 it read whatever happened to be on disk.
    #
    # check-compile.py builds this same add-in for all eight releases in turn and
    # leaves it built for the LAST one, 2027. So running the checkers in their
    # documented order left a 2027 binary here, and this tool then reported
    # `Autodesk.Revit.UI.ItemData` - a 2025+ type - MISSING on 2020 to 2024. A
    # real finding about that binary, and a false one about Heron: the add-in is
    # built per release (Directory.Build.props), so a 2027 binary never reaches
    # Revit 2020.
    #
    # An answer that changes with what ran before it is not a gate. Build it here.
    if "--no-build" not in sys.argv:
        print("Building the add-in for Revit %s (one binary, read against all)..."
              % BUILD_VERSION)
        addin = subprocess.run(
            ["dotnet", "build", os.path.join("revit", "Heron.Revit.Addin"),
             "-p:RevitVersion=%s" % BUILD_VERSION, "--nologo", "-v", "q"],
            stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        if addin.returncode != 0:
            print(addin.stdout.decode("utf-8", "replace"))
            print("FAIL  the add-in did not build for Revit %s." % BUILD_VERSION)
            return 1

    if not os.path.exists(ADDIN):
        print("FAIL  %s not found - it is what gets read." % ADDIN)
        print("      dotnet build revit/Heron.Revit.Addin -p:RevitVersion=%s"
              % BUILD_VERSION)
        return 1

    print("Building the reader...")
    built = subprocess.run(
        ["dotnet", "build", TOOL_DIR, "--nologo", "-v", "q"],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        print(built.stdout.decode("utf-8", "replace"))
        return 1

    print("Fetching reference assemblies (cached in %s)..." % CACHE)
    dirs = []
    for year in wanted:
        try:
            d = fetch(year)
        except Exception as exc:                     # noqa: BLE001 - report, do not mask
            print("   Revit %s: could not fetch (%s)" % (year, exc))
            continue
        if os.listdir(d):
            dirs.append(d)
        else:
            print("   Revit %s: no assemblies found" % year)

    if not dirs:
        print("NOT RUN - no reference assemblies could be fetched or found in")
        print("          %s - is the network reachable? Nothing was checked." % CACHE)
        return 3

    print()
    run = subprocess.run(["dotnet", "run", "--project", TOOL_DIR, "--no-build",
                          "--", ADDIN] + dirs,
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    print(run.stdout.decode("utf-8", "replace").rstrip())

    if run.returncode != 0:
        print("A missing member is a real cross-version defect. Prefer a member")
        print("that exists on every release over a #if that hides one that does")
        print("not - see .claude/skills/revit-version-support/SKILL.md.")
        return 1

    print("Every Revit member Heron calls exists in every release checked.")
    print("Matching is by NAME - a changed signature would pass here and fail a")
    print("real compile, so run tools/check-compile.py too wherever it can run.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
