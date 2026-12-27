#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
Compile every fragment's C#, against every Revit release it claims, with no
Revit and no Windows.

    python tools/check-fragments-compile.py              every declared release
    python tools/check-fragments-compile.py 2020 2024    just these
    python tools/check-fragments-compile.py --keep       leave the build tree

WHY THIS EXISTS
---------------
`tools/check-compile.py` compiles the hand-built projects - it says how many,
and this sentence deliberately does not. Until this file, **nothing
compiled the fragments** - and a fragment is C# that will one day be handed to
Roslyn and run inside Revit (D-28). So the library's whole point, the part that
does the work, was the one part no compiler had ever read.

That gap is not hypothetical here. Compiling the projects for the first time
found `Document.CreationGUID` missing in Revit 2020 - it built clean on 2024,
and reading had passed over it twice. The fragments have had neither a compiler
nor a Revit, which is strictly worse.

The cost of finding it here is a minute. The cost of finding it at the PC is a
round trip through Revit, and the owner's time is the scarce thing.

A FRAGMENT IS A SNIPPET, SO IT IS COMPILED INSIDE A HARNESS
-----------------------------------------------------------
`impl/*/fragment.cs` is not standalone: it assumes names are in scope and leaves
names behind for whatever is composed after it (D-29). So each one is wrapped in
a method whose PARAMETERS ARE ITS DECLARED `needs`, generated from the contract
rather than guessed.

AND THE CONTRACT IS CHECKED, NOT JUST THE SYNTAX
------------------------------------------------
After the snippet, each name the contract `provides` is assigned to a local of
the declared type. So a fragment that promises `IList<Element> elements` and
leaves something else - or leaves nothing of that name at all - FAILS. That is a
contract drift check, and it is the half worth more than the syntax: a snippet
that compiles while breaking its promise is exactly the fragment that composes
into something broken later, far from here.

NO COMPILER ON THIS MACHINE IS "NOT RUN", AND NOT RUN IS NOT A FAILURE
-----------------------------------------------------------------------
It shells out to `dotnet build`. Measured 2026-09-22 on a container with no
.NET SDK: `FileNotFoundError: [Errno 2] No such file or directory: 'dotnet'`
and exit 1 - a traceback, which is none of AGENTS.md's four states, at the
same exit code as "a fragment does not compile". A reader, or a script,
could not tell a broken library from a machine with no compiler on it.

`.github/workflows/gates.yml` already knew, and worked around it rather than
fixing it: the step lives in a different job, and the comment beside it says
"it shells out to `dotnet build` with no guard: the gates runner has no SDK
and it would fail there for the wrong reason".

So the SDK is looked for first, and its absence exits 3 - the same code
tests/README.md gives a suite that could not run for want of an optional
dependency, and it is NOT a pass. `load_fragments()` already did this for
PyYAML one function down; this is the same courtesy for the larger
dependency.

OBSOLETE CALLS ARE A REPORT, NEVER A FAILURE
--------------------------------------------
Revit marks a member obsolete one or more releases before it takes it away. The
compiler says so as a WARNING, and this tool read only errors, so nobody saw
it: Revit 2027 alone gave dozens, in fragments that all compile. It is the
earliest word of a break in the NEXT release, so each one is printed at the end
with the fragment, the lines and the releases that say it. The exit code does
not move - an obsolete call works today.

WHAT IT STILL CANNOT DO
-----------------------
It proves the API surface agrees. It says NOTHING about behaviour - whether the
filter finds the right elements, whether a duct moves 200 mm or 200 feet. That
needs a real model, it is D-30's proof with a negative case, and no compiler
will ever stand in for it.
"""

import argparse
import datetime
import json
import io
import os
import re
import shutil
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

# Generated under the repo ON PURPOSE: Directory.Build.props maps a Revit
# release to its runtime, and that mapping is D-05's single home. A project
# built outside the tree would not see it, and copying the table in here would
# be a second copy to keep in step - the failure this repository keeps having.
BUILD = os.path.join(ROOT, "build", "fragment-check")

USINGS = [
    "System",
    "System.Collections.Generic",
    "System.Linq",
    "Autodesk.Revit.ApplicationServices",
    "Autodesk.Revit.DB",
    # Rooms live here. Added 2026-09-01 for FILTER_ELEMENTS_IN_ROOM, which
    # needs Room.IsPointInRoom - the API designed for exactly that question.
    # The alternative was hand-rolling point-in-polygon over the boundary
    # segments, which is precisely how an L-shaped room gets answered wrongly,
    # and that is the case the fragment exists to get right.
    #
    # THIS LIST IS A CONTRACT WITH UNBUILT WORK. It declares what a fragment
    # may assume is in scope, so D-28's in-process Roslyn executor must supply
    # the same set. A namespace added here and not there compiles green and
    # fails at the PC.
    "Autodesk.Revit.DB.Architecture",
    "Autodesk.Revit.DB.Mechanical",
    "Autodesk.Revit.DB.Plumbing",
    "Autodesk.Revit.DB.Electrical",
    "Autodesk.Revit.DB.Structure",
    "Autodesk.Revit.UI",
    # Extensible storage - the data an add-in writes INTO the file, which is
    # invisible everywhere in Revit's own interface. Added 2026-09-06 for
    # REPORT_ADDIN_DATA. There is no way to reach a Schema without naming its
    # namespace, and writing it out in full inside the fragment is worse than
    # declaring it here: tools/check-structure.py forbids `Autodesk.Revit` in
    # brain/ precisely so a fragment can only use what THIS LIST says it has.
    # A fully-qualified name smuggles in a namespace the executor was never
    # told to supply - green here, missing at the PC.
    #
    # A namespace whose types a fragment could reach ANOTHER way does not
    # belong here. The Revit exceptions namespace was deliberately NOT added
    # for COMPARE_MODELS: it matches the two exception type NAMES instead,
    # which needs nothing declared.
    "Autodesk.Revit.DB.ExtensibleStorage",
    # Revit's analysis visualisation - the gradient overlay with a legend that
    # a value per element is painted with. Added 2026-09-06 for
    # SHOW_ANALYSIS_HEATMAP. Like extensible storage above, there is no way to
    # reach a spatial field manager or a display style without naming this
    # namespace, and writing it out in full inside a fragment is worse:
    # tools/check-structure.py forbids `Autodesk.Revit` in brain/ exactly so a
    # fragment can only use what THIS LIST says it has. Adding it here is a
    # promise the executor must keep too.
    "Autodesk.Revit.DB.Analysis",
    # Revit's appearance assets - what a Realistic view and a rendering draw a
    # material with. Added 2026-10-20 for SET_MATERIAL_APPEARANCE and
    # CREATE_STARTER_MATERIALS (D-146): editing an asset needs its edit scope,
    # and creating one from Revit's library needs the asset-type enum, and
    # neither can be reached without naming this namespace. Reading an asset
    # by `var` (REPORT_MATERIAL_TEXTURES) was the way round it until a
    # fragment had to WRITE one. A promise the executor must keep too.
    "Autodesk.Revit.DB.Visual",
    # Point clouds - the filter a linked scan's points are read through. Added
    # 2026-11-25 for PROPOSE_LEVELS_FROM_POINT_CLOUD: the points themselves are
    # reached by `var`, but a filter is made only by the static factory class
    # in this namespace, and no other route builds one. A promise the executor
    # must keep too.
    "Autodesk.Revit.DB.PointClouds",
]

# ONLY WHERE THE API HAS THEM (row 5b-2352). A `using` of a namespace the API
# has no type in is a compile error in every fragment, and a year is no proof:
# an update can add a part. So the add-in asks the RevitAPI that is loaded, and
# this tool asks the compiler the same of the API it builds against (there()).
# The add-in holds the same names as WhereThere; tests/test_fragment_imports.py
# compares both. Four tools reached these by a name in text, which no compile
# can read.
USINGS_WHERE_THERE = [
    # Fabrication - the fabrication parts and the settings they are made from.
    "Autodesk.Revit.DB.Fabrication",
    # Coordination models linked into a project.
    "Autodesk.Revit.DB.ExternalData",
]

CSPROJ = """<Project Sdk="Microsoft.NET.Sdk">
  <!-- GENERATED by tools/check-fragments-compile.py. Not tracked; not edited. -->
  <PropertyGroup>
    <TargetFramework>$(HeronTfm)</TargetFramework>
    <AssemblyName>Heron.FragmentCheck</AssemblyName>
    <RootNamespace>Heron.FragmentCheck</RootNamespace>
    <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
    <!-- A fragment legitimately leaves names for a later fragment to use, so
         "assigned but never used" is not a defect here. Everything else is. -->
    <NoWarn>$(NoWarn);CS0219;CS0168</NoWarn>
    <!-- The compilation symbols come from Directory.Build.props, which
         reaches this project because it is generated INSIDE the repository -
         the same file that supplies $(HeronTfm) above. A second copy of the
         five DefineConstants lines stood here until 2026-10-08 and appended
         every symbol twice; removed with the results measured identical on all
         eight releases and each symbol shown once by msbuild (row 5b-134). -->
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Nice3point.Revit.Api.RevitAPI" Version="$(RevitVersion).*" ExcludeAssets="runtime" />
    <PackageReference Include="Nice3point.Revit.Api.RevitAPIUI" Version="$(RevitVersion).*" ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
"""


RESULTS = os.path.join(ROOT, "build", "compile-results.json")


def record(versions, outcomes, fragments):
    """
    Write down what the compiler actually found, so something else can read it.

    Until now this tool printed and exited. That made every result a thing a
    person had seen once and could only repeat from memory - and the
    Compatibility Matrix Agent (HERON-FRG-MTX-009) is required to take its
    status from TESTS, NEVER ASSUMPTION. There was no test result on disk to
    take it from, so the matrix would have had nothing to read but the claims
    in the fragment files, which is the assumption it exists to replace.

    Under build/, which .gitignore already excludes: this is evidence about ONE
    run on ONE machine with one SDK installed, and committing it would turn a
    local measurement into a claim the repository makes about everybody's.
    """
    payload = {
        "at": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "tool": "tools/check-fragments-compile.py",
        "fragments": len(fragments),
        "versions": {},
    }
    for version in versions:
        ok, failures, count = outcomes[version][:3]
        obsolete = outcomes[version][3] if len(outcomes[version]) > 3 else []
        payload["versions"][version] = {
            "ok": bool(ok),
            "claimed_by": count,
            "failed": [fid for fid, _ in failures],
            "obsolete": sorted(set("%s %s" % (o["fragment"], o["member"])
                                   for o in obsolete)),
        }
    try:
        directory = os.path.dirname(RESULTS)
        if not os.path.isdir(directory):
            os.makedirs(directory)
        io.open(RESULTS, "w", encoding="utf-8").write(
            json.dumps(payload, indent=2, sort_keys=True))
        return RESULTS
    except (IOError, OSError):
        # Never fail the compile because the record could not be written. The
        # compile result is the answer; this file is a convenience for later.
        return None


def no_compiler():
    """Why the compiler cannot be reached, or None if it can.

    ASKED BEFORE ANYTHING IS GENERATED, so "there is no SDK here" never
    arrives as a traceback from the middle of a build and never shares an
    exit code with "a fragment does not compile". Those are two different
    answers and AGENTS.md keeps four states apart for exactly this reason.
    """
    if shutil.which("dotnet") is None:
        return ("there is no `dotnet` on PATH, so nothing was compiled and "
                "nothing is claimed about whether the fragments do")
    return None


def load_fragments():
    """(id, folder, revit list, needs, provides, impl path) for each fragment."""
    try:
        import yaml
    except ImportError:
        sys.path.insert(0, os.path.join(ROOT, "brain"))
        import heron_install as INSTALL
        sys.stderr.write("This needs PyYAML - in the Heron folder: %s\n"
                         % INSTALL.install_line("pip install --user pyyaml"))
        raise

    found = []
    for name in sorted(os.listdir(FRAGMENTS)):
        folder = os.path.join(FRAGMENTS, name)
        manifest = os.path.join(folder, "fragment.yaml")
        if not os.path.isfile(manifest):
            continue
        data = yaml.safe_load(io.open(manifest, encoding="utf-8").read())
        contract = data.get("contract") or {}

        impl_root = os.path.join(folder, "impl")
        if not os.path.isdir(impl_root):
            continue
        for variant in sorted(os.listdir(impl_root)):
            source = os.path.join(impl_root, variant, "fragment.cs")
            if not os.path.isfile(source):
                continue
            found.append({
                "id": data.get("id") or name,
                "folder": name,
                "variant": variant,
                "source": source,
                "revit": [str(v) for v in (data.get("revit") or [])],
                "needs": contract.get("needs") or [],
                "provides": contract.get("provides") or [],
            })
    return found


def handed_over():
    """The symbols the add-in hands a fragment, read from its own source, or
    None when that cannot be read. Never a second list."""
    path = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "HeronFragmentSymbols.cs")
    try:
        with io.open(path, encoding="utf-8") as handle:
            return set(re.findall(r'symbols\.Add\("(\w+)"\)', handle.read())) or None
    except (OSError, UnicodeDecodeError):
        return None


def unknown_symbols(fragments, known):
    """["folder: line N, SYMBOL"] for each #if or #elif naming what is not handed over.

    ROW 5b-2435. A symbol nobody defines is not a compile error: its branch is
    left out on every release, so this gate said ok eight times over a call no
    compiler had read, and Revit 2024 was told it had no such call.
    """
    found = []
    for fragment in fragments:
        with io.open(fragment["source"], encoding="utf-8") as handle:
            for number, line in enumerate(handle, 1):
                directive = re.match(r"\s*#\s*(?:if|elif)\b(.*)", line)
                if not directive:
                    continue
                names = re.findall(r"[A-Za-z_]\w*", directive.group(1).split("//", 1)[0])
                for name in sorted(set(names) - known - {"true", "false"}):
                    found.append("%s: line %d, %s" % (fragment["folder"], number, name))
    return found


def not_there(out, names):
    """The NAMES whose probe the compiler said names nothing.

    CS0234 is "does not exist in the namespace", CS0246 "could not be found".
    Any other failure - no package, no network - is not an answer to this
    question, so the name stays and the real build says what is wrong.
    """
    gone = []
    for at, name in enumerate(names):
        if re.search(r"Probe_%d\.cs\(\d+,\d+\): error CS02(?:34|46)\b" % at, out):
            gone.append(name)
    return gone


def there(version, names=None):
    """Which of NAMES the API of this release has, asked of the compiler."""
    names = USINGS_WHERE_THERE if names is None else names
    where = os.path.join(BUILD, "%s-probe" % version)
    shutil.rmtree(where, ignore_errors=True)
    os.makedirs(where)
    for at, name in enumerate(names):
        io.open(os.path.join(where, "Probe_%d.cs" % at), "w",
                encoding="utf-8").write("using %s;\n" % name)
    project = os.path.join(where, "FragmentProbe.csproj")
    io.open(project, "w", encoding="utf-8").write(CSPROJ)
    run = subprocess.run(
        ["dotnet", "build", project, "-p:RevitVersion=%s" % version,
         "-v", "quiet", "--nologo"],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, cwd=ROOT)
    gone = not_there(run.stdout.decode("utf-8", "replace"), names)
    shutil.rmtree(where, ignore_errors=True)
    return [name for name in names if name not in gone]


def harness(fragment, also=()):
    """One fragment, wrapped so a compiler can read it. ALSO is what there()
    found this release's API to have beside USINGS.

    `#line` points the compiler back at the fragment's own file, so an error
    reads as brain/fragments/x/impl/any/fragment.cs(42) rather than naming a
    generated file the reader has never seen and cannot fix.
    """
    body = io.open(fragment["source"], encoding="utf-8").read()
    # ABSOLUTE, and it has to be. A repo-relative #line built fine on net472
    # and net48 and failed on every net8/net10 release with CS1504 "source file
    # could not be opened" - the newer compiler resolves the path itself rather
    # than only printing it, and resolves it against the project rather than the
    # working directory. Found by running all eight releases instead of one.
    relative = os.path.abspath(fragment["source"]).replace("\\", "/")
    safe = re.sub(r"[^A-Za-z0-9]", "_", "%s_%s" % (fragment["id"], fragment["variant"]))

    params = ", ".join("%s %s" % (n["type"], n["name"]) for n in fragment["needs"])

    after = []
    for provided in fragment["provides"]:
        # THE CONTRACT CHECK. A promise of IList<Element> that leaves a
        # different type, or leaves nothing of that name, stops being a
        # documentation error and becomes a compiler error.
        after.append("            %s __provides_%s = %s;"
                     % (provided["type"], provided["name"], provided["name"]))
        after.append("            GC.KeepAlive(__provides_%s);" % provided["name"])

    return (
        "// GENERATED by tools/check-fragments-compile.py - do not edit.\n"
        + "".join("using %s;\n" % u for u in list(USINGS) + list(also))
        + "\nnamespace Heron.FragmentCheck\n{\n"
        + "    internal static class Check_%s\n    {\n" % safe
        + "        internal static void Run(%s)\n        {\n" % params
        + '#line 1 "%s"\n' % relative
        + body.rstrip("\n") + "\n"
        + "#line default\n"
        + ("\n".join(after) + "\n" if after else "")
        + "        }\n    }\n}\n"), safe


# CS0618 is a use of a member marked obsolete with a message, CS0612 one without.
OBSOLETE = re.compile(r"\((\d+),\d+\): warning CS061[28]: (.*?)(?: \[[^\[\]]*\])?$")
QUOTED = re.compile(r"^'(.+?)' is obsolete(?:: '(.*)')?")


def blamed_fragment(line, by_file, safe_names):
    """The fragment id a compiler line is about, or None."""
    flat = line.replace("\\", "/")
    for source, fid in by_file.items():
        if source in flat:
            return fid
    for safe, fid in safe_names.items():
        if safe + ".cs" in flat:
            return fid
    return None


def read_output(out, by_file, safe_names):
    """(failures, obsolete) out of what `dotnet build` printed.

    failures  [(fragment id, the line)]
    obsolete  [{fragment, line, member, says}] - a report, never a failure
    """
    failures, obsolete, seen = [], [], set()
    for line in out.splitlines():
        tidy = line.strip()
        if tidy in seen:          # MSBuild repeats the summary at the end
            continue
        seen.add(tidy)
        if ": error " in line:
            failures.append((blamed_fragment(tidy, by_file, safe_names) or "?", tidy))
            continue
        found = OBSOLETE.search(tidy)
        if not found:
            continue
        named = QUOTED.match(found.group(2))
        obsolete.append({
            "fragment": blamed_fragment(tidy, by_file, safe_names) or "?",
            "line": int(found.group(1)),
            "member": named.group(1) if named else found.group(2),
            "says": (named.group(2) if named else "") or "",
        })
    return failures, obsolete


def obsolete_report(outcomes, fragments):
    """The lines that say which fragments call what Revit means to remove.

    One entry per fragment and member, with the releases that say it, so a call
    obsolete in three releases is one finding and not three.
    """
    names = dict((f["id"], f["folder"]) for f in fragments)
    found = {}
    for version in sorted(outcomes):
        for one in outcomes[version][3]:
            key = (names.get(one["fragment"], one["fragment"]), one["member"])
            entry = found.setdefault(key, {"lines": set(), "on": [], "says": ""})
            entry["lines"].add(one["line"])
            entry["says"] = one["says"] or entry["says"]
            if version not in entry["on"]:
                entry["on"].append(version)
    if not found:
        return ["No fragment calls anything these releases mark obsolete."]
    said = ["OBSOLETE CALLS - %d in %d fragment(s). They compile and work today; a"
            % (len(found), len(set(name for name, _ in found))),
            "later Revit may take the member away. A report: the exit code does not move."]
    before = None
    for (name, member) in sorted(found):
        entry = found[(name, member)]
        if name != before:
            said.append("  %s" % name)
            before = name
        said.append("    %s  - Revit %s, line %s"
                    % (member, ", ".join(entry["on"]),
                       ", ".join(str(n) for n in sorted(entry["lines"]))))
        if entry["says"]:
            said.append("        %s" % re.sub(r"</?p>", "", entry["says"])[:220])
    return said


def build(version, fragments, keep):
    """Compile every fragment that claims this release.

    Returns (ok, failures, how many claim it, obsolete calls)."""
    want = [f for f in fragments if version in f["revit"]]
    if not want:
        return True, [], 0, []

    where = os.path.join(BUILD, version)
    shutil.rmtree(where, ignore_errors=True)
    os.makedirs(where)

    also = there(version)
    print("  %s  the API has, beside the usual imports: %s"
          % (version, ", ".join(n.rsplit(".", 1)[-1] for n in also) or "none of the others"))
    by_file, safe_names = {}, {}
    for fragment in want:
        text, safe = harness(fragment, also)
        path = os.path.join(where, "%s.cs" % safe)
        io.open(path, "w", encoding="utf-8").write(text)
        by_file[os.path.relpath(fragment["source"], ROOT).replace("\\", "/")] = fragment["id"]
        safe_names[safe] = fragment["id"]

    io.open(os.path.join(where, "FragmentCheck.csproj"), "w",
            encoding="utf-8").write(CSPROJ)

    run = subprocess.run(
        ["dotnet", "build", os.path.join(where, "FragmentCheck.csproj"),
         "-p:RevitVersion=%s" % version, "-v", "quiet", "--nologo"],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, cwd=ROOT)
    out = run.stdout.decode("utf-8", "replace")

    # WHICH FRAGMENT. An error inside the snippet names the fragment's own file
    # (the #line directive above); an error in the generated wrapper names the
    # wrapper, whose filename carries the id. Matching on "fragment.cs" alone
    # blamed whichever fragment happened to be first in the dictionary - every
    # path ends in that name.
    failures, obsolete = read_output(out, by_file, safe_names)

    if not keep:
        shutil.rmtree(where, ignore_errors=True)
    return run.returncode == 0, failures, len(want), obsolete


def main():
    parser = argparse.ArgumentParser(add_help=True)
    parser.add_argument("versions", nargs="*")
    parser.add_argument("--keep", action="store_true",
                        help="leave the generated project for inspection")
    args = parser.parse_args()

    fragments = load_fragments()
    if not fragments:
        print("No fragments with an impl/ found. Nothing to compile.")
        return 1

    declared = sorted(set(v for f in fragments for v in f["revit"]))
    versions = args.versions or declared
    unknown = [v for v in versions if v not in declared]
    if unknown:
        print("No fragment claims Revit %s. Declared: %s"
              % (", ".join(unknown), ", ".join(declared)))
        return 2

    # A BRANCH NO RELEASE COMPILES, before any of them is compiled (row 5b-2435).
    known = handed_over()
    if known is None:
        print("NOT CHECKED: which symbols an #if may name - the add-in's own list,")
        print("HeronFragmentSymbols.cs, could not be read.")
        print()
    strays = unknown_symbols(fragments, known) if known else []
    if strays:
        print("FAILED - an #if names a symbol the add-in never hands a fragment, so its")
        print("branch is compiled on no release and nothing below would say so:")
        for stray in strays:
            print("    " + stray)
        print("It hands over: %s." % ", ".join(sorted(known)))
        return 1

    # LAST, AND ON PURPOSE. Everything above can be answered without an SDK -
    # an empty library and a release nobody claims are argument questions, and
    # a machine with no compiler should still get those answers.
    missing = no_compiler()
    if missing:
        print("NOT RUN - %s." % missing)
        print()
        print("This needs the .NET SDK: https://dotnet.microsoft.com/download")
        print("NOT RUN is not a pass and it is not a failure. Exit 3 says so,")
        print("which is the code tests/README.md gives a suite that could not")
        print("run - exit 1 here means a fragment does NOT compile, and the")
        print("two must never be read as the same answer.")
        return 3

    print("%d fragment implementation(s) across %d release(s)."
          % (len(fragments), len(versions)))
    print()

    bad = []
    outcomes = {}
    for version in versions:
        ok, failures, count, obsolete = build(version, fragments, args.keep)
        outcomes[version] = (ok, failures, count, obsolete)
        print("Revit %s  %s  (%d fragment(s) claim it)"
              % (version, "ok  " if ok else "FAIL", count))
        for fid, line in failures:
            print("    %-14s %s" % (fid, line))
        if not ok:
            bad.append(version)

    written = record(versions, outcomes, fragments)
    print()
    if written:
        print("Result recorded in %s - brain/heron_matrix.py reads it."
              % os.path.relpath(written, ROOT).replace(os.sep, "/"))
        print()

    for line in obsolete_report(outcomes, fragments):
        print(line)
    print()

    if bad:
        print("FAILED on %s." % ", ".join(bad))
        print("A fragment that does not compile cannot be proven against a")
        print("model, so this is worth fixing before the machine is in front")
        print("of you rather than after.")
        return 1

    print("Every fragment compiles on every release it claims.")
    print()
    print("That is the API surface agreeing, and the contract being kept -")
    print("each fragment leaves what it promised, at the declared type. It is")
    print("NOT evidence that any of them DOES the right thing: that needs a")
    print("real model and a proof with a negative case (D-30).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
