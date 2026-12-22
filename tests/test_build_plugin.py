#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The Claude Code plugin folder tools/build-plugin.py makes - built into a
temporary folder and read back.

    python tests/test_build_plugin.py

WHAT THIS PROVES
----------------
    plugin.json names the plugin, and carries heron-products.json's
      manifestVersion, a description, an author, a licence and a homepage
    .mcp.json is valid JSON and starts the server from ${CLAUDE_PLUGIN_ROOT},
      at a file the folder really holds, with the repository's client id
    no file is a link, and no path climbs out of the folder - in the files,
      in plugin.json, in .mcp.json, or in a link inside the agent
    none of revit/, platform/, tests/, tools/, .claude/ and no knowledge store
    every WORKSPACE_KEEP entry it does not leave out on purpose is there -
      one list with heron-project.zip, not a second one
    the modeller's agent names its tools the way Claude Code names a
      plugin's, and none the old way
    README.md (40 words or more), LICENSE and NOTICE are there
    check-products.py passes the build, fails one whose version differs, and
      fails a template that types a version of its own
    the build refuses a template with a version, a template whose client id
      is not the repository's, an agent linking something the plugin does not
      carry, and a folder in its place it did not write
    the longest path, under Claude Code's cache folder for a 20-character
      Windows user name, stays under Windows' 260-character limit - PRINTED
    one skill per job heron_method lists and none for a job it does not -
      the jobs read here through heron_skill.load_all(), the load
      heron_brain.method() lists from; each SKILL.md's frontmatter parses,
      its name is the job id and its folder, its description and
      when_to_use fit Claude Code's 1,536-character listing cap (the longest
      PRINTED), its body sends Claude to heron_method with that id and does
      not paste the method, and it names no path outside the folder
    a job heron_method serves in stages says so in its skill - its summary
      first, then each stage - and every other job says once
    a job taken out of the source drops its skill at the next build; a job
      over the cap, with an id that is not a skill name, that will not load,
      or whose stages do not cut its method stops the build, and leaves the
      last good build in place
    a tool that only reads is not asked about, and nothing else is let
      through (D-210 item 4): the hook's matcher, its list and every skill's
      allowed-tools are the server's own read-only set; the shipped script,
      run as the host runs it, allows each of those and says NOTHING - so the
      host asks - for every other Heron tool, a longer or older spelling of a
      name, the wrong event, input it cannot read, and a list that is missing
      or damaged; and a tool that can do more, labelled read-only, stops the
      build

WHAT IT CANNOT PROVE
--------------------
That Claude Code installs the folder, starts the server or lists the tools.
`claude plugin validate` and a real Windows PC answer that - section 8 of
docs/work-notes/plans/claude-code-plugin-2026-11-27.md. A green run here is a
statement about the folder, not about an install.

Exit 0 = every check passed. Exit 1 = at least one failed.
"""

import importlib.util
import io
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

for _stream in (sys.stdout, sys.stderr):
    if hasattr(_stream, "reconfigure"):
        _stream.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
import heron_tools as TOOLS                                  # noqa: E402
sys.path.insert(0, os.path.join(ROOT, "brain"))
import heron_skill as SKILL                                  # noqa: E402
import yaml                                                  # noqa: E402

TOOL = os.path.join(ROOT, "tools", "build-plugin.py")
# The server's entry file, asked of heron_tools rather than typed (row 5b-2039).
ENTRY = os.path.relpath(TOOLS.server_files()[-1], ROOT).replace(os.sep, "/")
CHECK = os.path.join(ROOT, "tools", "check-products.py")

FAILURES = []

# Claude Code keeps each installed version of a plugin under
# ~/.claude/plugins/cache/<marketplace>/<plugin>/<version>/ (the plugin
# documentation, read 2026-11-28). The marketplace's own name is a later
# part's choice; "heron" is assumed here, and a longer one is a re-measure.
USER_NAME_CHARS = 20
MARKETPLACE = "heron"
# MAX_PATH is 260 INCLUDING the terminating NUL, so 259 is the longest path
# an ordinary Windows call opens.
WINDOWS_LIMIT = 260


def check(ok, what):
    print("  %s  %s" % ("PASS" if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)


def load(path, name):
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def read_json(path):
    with io.open(path, encoding="utf-8-sig") as handle:
        return json.load(handle)


def strings(value):
    """Every string inside a JSON value."""
    if isinstance(value, str):
        yield value
    elif isinstance(value, dict):
        for one in value.values():
            for s in strings(one):
                yield s
    elif isinstance(value, list):
        for one in value:
            for s in strings(one):
                yield s


PREFIX = "mcp__plugin_heron_heron__"


# Typed here as well as in the build, so taking one off the build's list - which
# would let it run unasked - is a change to two files and never a slip in one.
STILL_ASKED = {"heron_companion", "revit_edit_table", "revit_model_dashboard",
               "revit_offer_settings", "revit_release", "revit_use_session",
               "revit_use_this_model"}


def read_only():
    """The tools whose declared risk is only to read, that keep nothing of the
    modeller's and are not still asked about - worked out here from the
    registry's own rows, not asked of the build or of the label it reads."""
    return sorted(n for n, row in TOOLS.TOOLS.items()
                  if row[0] in (TOOLS.READ, TOOLS.ANALYZE, TOOLS.SUGGEST)
                  and n not in TOOLS.KEEPS and n not in STILL_ASKED)


def ask_hook(script, payload):
    """(stdout, exit code) from the shipped hook script, started as the host
    starts it. `payload` is a dict, or raw bytes."""
    raw = payload if isinstance(payload, bytes) else json.dumps(
        payload, ensure_ascii=False).encode("utf-8")
    done = subprocess.run([sys.executable, script], input=raw,
                          stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    return done.stdout.decode("utf-8", "replace").strip(), done.returncode


def allowed_by(said):
    """True when the hook's words are an allow the host acts on."""
    out, code = said
    if code != 0 or not out:
        return False
    try:
        return json.loads(out)["hookSpecificOutput"].get("permissionDecision") == "allow"
    except (ValueError, KeyError, AttributeError):
        return False


def read_only_hook(BP, plugin):
    """Section 13: no question for a tool that only reads, and only for those."""
    folder = os.path.join(plugin, "hooks")
    check(sorted(os.listdir(folder)) == ["allow_read_only.py", "hooks.json",
                                         "read-only-tools.json"],
          "hooks/ holds the hook, its list and its script, and nothing else")
    doc = read_json(os.path.join(folder, "hooks.json"))
    events = doc.get("hooks") or {}
    groups = events.get("PreToolUse") or []
    check(list(events) == ["PreToolUse"] and len(groups) == 1
          and len(groups[0].get("hooks") or []) == 1,
          "one hook, before a tool is called, and no other event")
    matcher = groups[0].get("matcher", "") if groups else ""
    entry = groups[0]["hooks"][0] if groups else {}
    want = read_only()
    listed = read_json(os.path.join(folder, "read-only-tools.json")).get("tools")
    check(listed == [PREFIX + n for n in want] and len(want) > 0,
          "its list is the server's own read-only set, name for name (%d)" % len(want))
    others = sorted(set(TOOLS.TOOLS) - set(want))
    check(all(re.search(matcher, PREFIX + n) for n in want)
          and not any(re.search(matcher, PREFIX + n) for n in others),
          "the matcher sends the hook those tools and none of the other %d" % len(others))
    check(matcher.startswith("^" + PREFIX + "(") and matcher.endswith(")$")
          and "*" not in matcher and "." not in matcher,
          "it is anchored at both ends and holds no wildcard")
    check(entry.get("command") == "python"
          and entry.get("args") == ["${CLAUDE_PLUGIN_ROOT}/hooks/allow_read_only.py"],
          "it starts python on the plugin's own script, with no shell")
    check("onFailure" not in entry and "async" not in entry,
          "a hook that fails is left to the host, which asks")

    script = os.path.join(folder, "allow_read_only.py")

    def call(name, event="PreToolUse", **extra):
        return dict({"hook_event_name": event, "tool_name": name,
                     "tool_input": {}}, **extra)

    refused = [n for n in want if not allowed_by(ask_hook(script, call(PREFIX + n)))]
    check(not refused, "the script allows every tool on the list%s"
          % (" - not %s" % refused[:3] if refused else ""))
    check(STILL_ASKED <= set(TOOLS.TOOLS) and STILL_ASKED <= set(others),
          "the %d that change no model and do something the modeller sees are "
          "still asked about" % len(STILL_ASKED))
    for name in ("revit_change", "revit_apply_move", "revit_undo_last"):
        check(name in others, "%s is not on the list" % name)
    loud = [n for n in others if ask_hook(script, call(PREFIX + n)) != ("", 0)]
    check(not loud, "and says nothing for any other Heron tool, so the host asks%s"
          % (" - but for %s" % loud[:3] if loud else ""))
    said = [n for n in ("revit_levels", "mcp__heron__revit_levels",
                        PREFIX + "revit_levels_x", "x" + PREFIX + "revit_levels",
                        PREFIX + "REVIT_LEVELS", PREFIX + "revit_levels ",
                        "Bash", "Write", PREFIX, "", None, ["a"])
            if ask_hook(script, call(n)) != ("", 0)]
    check(not said, "nor for a name that is not exactly one of them%s"
          % (" - but for %r" % said[:3] if said else ""))
    check(ask_hook(script, call(PREFIX + "revit_levels", "PermissionRequest")) == ("", 0),
          "nor for another event")
    good = call(PREFIX + "revit_read", tool_input={"request": u"\u0643\u0645 duct"})
    check(allowed_by(ask_hook(script, good)),
          "a request in Arabic is read, not failed on")
    odd = [b"", b"not json", b"[]", b"null", b'"revit_levels"', b"\xff\xfe", b'{"tool_name"']
    check(all(ask_hook(script, one) == ("", 0) for one in odd),
          "input it cannot read is silence, never an allow")

    broken = tempfile.mkdtemp(prefix="heron-plugin-hook-")
    try:
        copy = os.path.join(broken, "allow_read_only.py")
        shutil.copyfile(script, copy)
        ask = call(PREFIX + "revit_levels")
        check(ask_hook(copy, ask) == ("", 0), "with its list missing it says nothing")
        for body in ("", "{", "[]", "{}", '{"tools": null}',
                     '{"tools": "%srevit_levels"}' % PREFIX,
                     '{"tools": {"%srevit_levels": 1}}' % PREFIX):
            with io.open(os.path.join(broken, "read-only-tools.json"), "w",
                         encoding="utf-8") as handle:
                handle.write(u"%s" % body)
            if ask_hook(copy, ask) != ("", 0):
                check(False, "a damaged list is silence: %r" % body)
                break
        else:
            check(True, "and with a damaged one it says nothing either")
    finally:
        shutil.rmtree(broken, ignore_errors=True)

    # THE LABEL AND WHAT THE TOOL CAN DO, PULLED APART. Each planted tool
    # below is LABELLED read-only and is not; the build must stop.
    class Planted(object):
        def __init__(self, name, risk, keeps=None, reaches=None, label=None):
            self.__dict__.update({k: getattr(TOOLS, k) for k in (
                "READ", "EXECUTE", "MODIFY", "NAMES")})
            self.TOOLS = {name: (risk, None)}
            self.KEEPS = {name: {}} if keeps else {}
            self.ALSO_REACHES = {name: {}} if reaches else {}
            self.label = label or {"readOnlyHint": True, "destructiveHint": False}

        def risk_of(self, name):
            return self.TOOLS[name][0]

        def writes(self, name):
            return self.TOOLS[name][0] >= self.MODIFY

        def annotations(self, _name):
            return self.label

    def stopped(planted):
        try:
            BP.read_only_tools(planted)
            return None
        except BP.Refused as exc:
            return str(exc)

    check(BP.read_only_tools(Planted("revit_fine", TOOLS.READ)) == ["revit_fine"],
          "a planted tool that only reads is taken")
    for what, planted in (
            ("a tool that changes the model", Planted("revit_zz", TOOLS.MODIFY)),
            ("a tool that changes the selection", Planted("revit_zz", TOOLS.EXECUTE)),
            ("a tool that keeps something", Planted("revit_zz", TOOLS.READ, keeps=True)),
            ("a tool that reaches a higher command",
             Planted("revit_zz", TOOLS.READ, reaches=True)),
            ("a tool not labelled harmless", Planted("revit_zz", TOOLS.READ, label={
                "readOnlyHint": True, "destructiveHint": True})),
            ("a name that is a pattern", Planted("revit_.*", TOOLS.READ))):
        said = stopped(planted)
        check(said is not None and "labelled read-only" in said,
              "%s, labelled read-only, stops the build" % what)
    unlabelled = Planted("revit_zz", TOOLS.READ, label={"readOnlyHint": False})
    check("no tool is labelled" in (stopped(unlabelled) or ""),
          "and a build with no read-only tool at all is stopped, not shipped empty")


def main():
    BP = load(TOOL, "heron_build_plugin")
    CP = load(CHECK, "heron_check_products")
    BRA = BP._load_release_assets()

    products = read_json(os.path.join(ROOT, "platform", "heron-products.json"))
    want_version = products.get("manifestVersion")
    repo_mcp = read_json(os.path.join(ROOT, ".mcp.json"))

    work = tempfile.mkdtemp(prefix="heron-plugin-test-")
    try:
        print("\n1. It builds, into a folder of its own")
        # A REFUSAL HERE IS ONE FAILURE, NOT A TRACEBACK - every section after
        # it reads the folder, so none can run without one.
        try:
            target, version, count = BP.build(work)
        except (BP.Refused, IOError, OSError) as exc:
            check(False, "the build ran: %s" % exc)
            print("\n%d FAILED - nothing after the build can be read" % len(FAILURES))
            return 1
        check(os.path.isdir(target) and os.path.basename(target) == "heron-plugin",
              "the folder is <out>/heron-plugin")
        check(count > 0, "it holds files (%d)" % count)
        check(not os.path.exists(os.path.join(work, ".heron-plugin.building")),
              "and no half-built folder is left beside it")

        print("\n2. plugin.json")
        manifest_path = os.path.join(target, ".claude-plugin", "plugin.json")
        manifest = read_json(manifest_path) if os.path.isfile(manifest_path) else {}
        check(manifest.get("name") == "heron", "its name is heron")
        check(manifest.get("version") == want_version and version == want_version,
              "its version is heron-products.json's manifestVersion (%s)" % want_version)
        check(isinstance(manifest.get("description"), str)
              and len(manifest["description"].split()) >= 10,
              "it has a description a modeller can read")
        author = manifest.get("author")
        check(isinstance(author, dict) and bool(author.get("name")),
              "it names an author")
        licence = io.open(os.path.join(ROOT, "LICENSE"), encoding="utf-8").read()
        check(manifest.get("license") == "Apache-2.0" and "Apache License" in licence,
              "its licence is the one LICENSE carries (Apache-2.0)")
        check(str(manifest.get("homepage", "")).startswith("https://"),
              "it has a homepage")

        print("\n3. .mcp.json")
        try:
            mcp = read_json(os.path.join(target, ".mcp.json"))
            parsed = True
        except (IOError, OSError, ValueError):
            mcp, parsed = {}, False
        check(parsed, ".mcp.json is valid JSON")
        servers = mcp.get("mcpServers") or {}
        check(list(servers) == ["heron"], "it names one server, heron")
        entry = servers.get("heron") or {}
        args = entry.get("args") or []
        check(entry.get("command") == "python", "it starts python, as Setup's entry does")
        check(len(args) == 1 and args[0] == "${CLAUDE_PLUGIN_ROOT}/" + ENTRY,
              "from ${CLAUDE_PLUGIN_ROOT}, at the server's own file (%s)" % ENTRY)
        if args:
            inside = args[0].replace("${CLAUDE_PLUGIN_ROOT}/", "", 1)
            check(os.path.isfile(os.path.join(target, *inside.split("/"))),
                  "and the folder holds that file")
        check(bool((entry.get("env") or {}).get("HERON_CLIENT_ID"))
              and entry.get("env") == repo_mcp["mcpServers"]["heron"].get("env"),
              "it pins the repository's .mcp.json's client id - one value (Q-100 open)")

        print("\n4. Nothing reaches outside the folder")
        real_root = os.path.realpath(target)
        links, outside = [], []
        for base, dirs, names in os.walk(target):
            for name in dirs + names:
                full = os.path.join(base, name)
                if os.path.islink(full):
                    links.append(full)
                rel = os.path.relpath(full, target)
                if ".." in rel.split(os.sep) or not os.path.realpath(full).startswith(real_root + os.sep):
                    outside.append(rel)
        check(not links, "no file or folder is a link%s" % (" - %s" % links[:3] if links else ""))
        check(not outside, "no path climbs out of the folder%s"
              % (" - %s" % outside[:3] if outside else ""))
        climbs = [s for s in list(strings(manifest)) + list(strings(mcp))
                  if ".." in s.replace("\\", "/").split("/")]
        check(not climbs, "plugin.json and .mcp.json name no path with ..%s"
              % (" - %s" % climbs if climbs else ""))

        print("\n5. What it never carries")
        top = set(os.listdir(target))
        for never in ("revit", "platform", "tests", "tools", ".claude", ".git"):
            check(never not in top, "no %s/ at its top" % never)
        stores = []
        for base, dirs, names in os.walk(target):
            for name in names:
                if name.lower().endswith(BRA.STORE_SHAPES + BRA.DOCUMENT_SHAPES) \
                        or name.endswith(".pyc"):
                    stores.append(os.path.relpath(os.path.join(base, name), target))
            for name in dirs:
                if name in BRA.WORKSPACE_NEVER:
                    stores.append(os.path.relpath(os.path.join(base, name), target))
        check(not stores, "no knowledge store, document, .pyc or build folder (R-87, D-186)%s"
              % (" - %s" % stores[:3] if stores else ""))

        print("\n6. One list with heron-project.zip")
        missing = [keep for keep in BRA.WORKSPACE_KEEP
                   if not BP.left_out(keep) and keep.replace(os.sep, "/") != ".mcp.json"
                   and not os.path.exists(os.path.join(target, keep))]
        check(not missing, "every WORKSPACE_KEEP entry it does not leave out is there%s"
              % (" - missing %s" % missing if missing else ""))
        check(getattr(BRA, "workspace_files", None) is not None
              and "workspace_files()" in io.open(TOOL, encoding="utf-8").read(),
              "and it reads them through build-release-assets' own walk")

        print("\n7. The modeller's agent")
        agent_path = os.path.join(target, "agents", "heron-model-auditor.md")
        agent = io.open(agent_path, encoding="utf-8").read() if os.path.isfile(agent_path) else ""
        check(bool(agent), "agents/heron-model-auditor.md is there")
        found = re.search(r"^tools:\s*(.+)$", agent, re.M)
        tools = [t.strip() for t in found.group(1).split(",")] if found else []
        check(bool(tools) and all(t.startswith("mcp__plugin_heron_heron__") for t in tools),
              "every tool it names is a plugin tool name (%d)" % len(tools))
        check("mcp__heron__" not in agent, "and none is named the old way")
        broken = []
        for link in re.findall(r"\]\(([^)\s]+)\)", agent):
            if re.match(r"^[a-z][a-z0-9+.-]*:", link) or link.startswith("#"):
                continue
            path = os.path.normpath(os.path.join(os.path.dirname(agent_path),
                                                 link.split("#", 1)[0]))
            if not os.path.realpath(path).startswith(real_root + os.sep) \
                    or not os.path.isfile(path):
                broken.append(link)
        check(not broken, "every link in it opens a file inside the folder%s"
              % (" - %s" % broken if broken else ""))

        print("\n8. README, LICENSE, NOTICE")
        readme = os.path.join(target, "README.md")
        words = len(io.open(readme, encoding="utf-8").read().split()) if os.path.isfile(readme) else 0
        check(words >= 40, "README.md has 40 words or more (%d)" % words)
        check(os.path.isfile(os.path.join(target, "LICENSE")), "LICENSE is there")
        check(os.path.isfile(os.path.join(target, "NOTICE")), "NOTICE is there")

        print("\n9. The version gate")
        def run_check(folder):
            proc = subprocess.run([sys.executable, CHECK, "--plugin", folder],
                                  stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            return proc.returncode, proc.stdout.decode("utf-8", "replace")
        code, said = run_check(target)
        check(code == 0, "check-products --plugin passes this build (exit %d)" % code)
        stale = dict(manifest, version="0.0.1")
        with io.open(manifest_path, "w", encoding="utf-8") as handle:
            handle.write(json.dumps(stale))
        code, said = run_check(target)
        check(code == 1 and "'0.0.1'" in said,
              "and FAILS a build whose version differs, naming it (exit %d)" % code)

        template = tempfile.mkdtemp(prefix="heron-plugin-template-")
        try:
            os.makedirs(os.path.join(template, ".claude-plugin"))
            typed = read_json(os.path.join(ROOT, BP.TEMPLATE, ".claude-plugin", "plugin.json"))
            typed["version"] = want_version
            with io.open(os.path.join(template, ".claude-plugin", "plugin.json"), "w",
                         encoding="utf-8") as handle:
                handle.write(json.dumps(typed))
            shutil.copyfile(os.path.join(ROOT, BP.TEMPLATE, ".mcp.json"),
                            os.path.join(template, ".mcp.json"))
            was_cp = CP.PLUGIN_TEMPLATE
            CP.PLUGIN_TEMPLATE = os.path.join(template, ".claude-plugin", "plugin.json")
            problems = []
            CP.check_plugin(products, target, True, problems)
            CP.PLUGIN_TEMPLATE = was_cp
            check(any("carries version" in p for p in problems),
                  "check-products fails a template that types a version of its own")
            was_bp = BP.TEMPLATE
            BP.TEMPLATE = template
            refused = None
            try:
                BP.build(work)
            except BP.Refused as exc:
                refused = str(exc)
            finally:
                BP.TEMPLATE = was_bp
            check(refused is not None and "version of its own" in refused,
                  "and the build refuses one - one number, typed in one place")
        finally:
            shutil.rmtree(template, ignore_errors=True)

        print("\n10. What the build refuses")
        agents = tempfile.mkdtemp(prefix="heron-plugin-agents-")
        try:
            with io.open(os.path.join(agents, "heron-model-auditor.md"), "w",
                         encoding="utf-8") as handle:
                handle.write(u"---\nname: heron-model-auditor\ntools: mcp__heron__revit_health\n"
                             u"---\nSee [a tool](../../tools/check-docs.py).\n")
            was = BP.AGENTS_SRC
            BP.AGENTS_SRC = agents
            refused = None
            try:
                BP.build(work)
            except BP.Refused as exc:
                refused = str(exc)
            finally:
                BP.AGENTS_SRC = was
            check(refused is not None and "does not carry" in refused,
                  "an agent linking something the plugin does not carry stops the build")
        finally:
            shutil.rmtree(agents, ignore_errors=True)

        drift = tempfile.mkdtemp(prefix="heron-plugin-drift-")
        try:
            os.makedirs(os.path.join(drift, ".claude-plugin"))
            shutil.copyfile(os.path.join(ROOT, BP.TEMPLATE, ".claude-plugin", "plugin.json"),
                            os.path.join(drift, ".claude-plugin", "plugin.json"))
            moved = read_json(os.path.join(ROOT, BP.TEMPLATE, ".mcp.json"))
            moved["mcpServers"]["heron"]["env"] = {"HERON_CLIENT_ID": "some-other-id"}
            with io.open(os.path.join(drift, ".mcp.json"), "w", encoding="utf-8") as handle:
                handle.write(json.dumps(moved))
            was = BP.TEMPLATE
            BP.TEMPLATE = drift
            refused = None
            try:
                BP.build(work)
            except BP.Refused as exc:
                refused = str(exc)
            finally:
                BP.TEMPLATE = was
            check(refused is not None and "some-other-id" in refused,
                  "a template whose client id is not the repository's stops the build")
        finally:
            shutil.rmtree(drift, ignore_errors=True)

        other = tempfile.mkdtemp(prefix="heron-plugin-other-")
        try:
            os.makedirs(os.path.join(other, "heron-plugin"))
            keep = os.path.join(other, "heron-plugin", "mine.txt")
            with io.open(keep, "w", encoding="utf-8") as handle:
                handle.write(u"somebody's file")
            refused = None
            try:
                BP.build(other)
            except BP.Refused as exc:
                refused = str(exc)
            check(refused is not None and os.path.isfile(keep),
                  "a folder in its place that it did not write is refused, and left alone")
        finally:
            shutil.rmtree(other, ignore_errors=True)

        again, _v, _n = BP.build(work)
        check(read_json(os.path.join(again, ".claude-plugin", "plugin.json")).get("version")
              == want_version, "a build of its own is replaced by the next build")

        print("\n11. The longest path on a modeller's PC")
        length, rel = BP.longest_path(again)
        prefix = "C:\\Users\\%s\\.claude\\plugins\\cache\\%s\\heron\\%s\\" % (
            "x" * USER_NAME_CHARS, MARKETPLACE, want_version)
        total = len(prefix) + length
        print("      longest relative path: %d characters - %s" % (length, rel))
        print("      cache prefix:          %d characters - %s" % (len(prefix), prefix))
        print("      together:              %d of Windows' %d (the longest usable is %d)"
              % (total, WINDOWS_LIMIT, WINDOWS_LIMIT - 1))
        check(total < WINDOWS_LIMIT,
              "under Windows' %d-character limit, for a %d-character user name"
              % (WINDOWS_LIMIT, USER_NAME_CHARS))

        print("\n12. One skill per job heron_method lists")
        # WHAT heron_method LISTS, asked of the loader it lists through, not of
        # the build: heron_brain.method("") is heron_skill.load_all() sorted.
        brain_src = io.open(os.path.join(ROOT, "mcp", "server", "heron_brain.py"),
                            encoding="utf-8").read()
        method_src = brain_src.split("\ndef method(", 1)[-1].split("\ndef ", 1)[0]
        check("found, problems = SKILL.load_all()" in method_src,
              "heron_method lists its jobs through heron_skill.load_all(), no other folder")
        listed, problems = SKILL.load_all()
        check(not problems, "every job loads (%s)" % ("; ".join(problems) or "none broken"))
        skills_dir = os.path.join(again, "skills")
        made = sorted(os.listdir(skills_dir)) if os.path.isdir(skills_dir) else []
        check(bool(listed) and made == sorted(listed),
              "skills/ holds one folder per job, and none for a job it does not list (%d)"
              % len(made))
        bad, longest, pasted, unsent, outside_links = [], (0, ""), [], [], []
        staged_seen = []
        for sid in made:
            folder = os.path.join(skills_dir, sid)
            if os.listdir(folder) != ["SKILL.md"]:
                bad.append("%s holds %s" % (sid, os.listdir(folder)))
                continue
            text = io.open(os.path.join(folder, "SKILL.md"), encoding="utf-8").read()
            parts = text.split("---\n", 2)
            try:
                front = yaml.safe_load(parts[1]) if text.startswith("---\n") and len(parts) == 3 else None
            except yaml.YAMLError:
                front = None
            if not isinstance(front, dict):
                bad.append("%s: no frontmatter that parses" % sid)
                continue
            body = parts[2]
            job = listed[sid]
            desc, when = front.get("description"), front.get("when_to_use")
            if sorted(front) != ["allowed-tools", "description", "name", "when_to_use"] \
                    or [t.strip() for t in str(front.get("allowed-tools")).split(",")] \
                    != [PREFIX + n for n in read_only()] \
                    or front.get("name") != sid \
                    or not re.match(r"^[a-z0-9]+(-[a-z0-9]+)*\Z", str(front.get("name"))) \
                    or not isinstance(desc, str) or not isinstance(when, str) \
                    or not desc.startswith(" ".join(job.name.split()).rstrip(".")) \
                    or any(" ".join(u.split()) not in when for u in job.utterances()):
                bad.append("%s: frontmatter %r" % (sid, sorted(front)))
                continue
            if len(desc) + len(when) > longest[0]:
                longest = (len(desc) + len(when), sid)
            # ONCE, OR STAGE BY STAGE - from the job's own declared `stages`,
            # which heron_method serves a long method by (Skill.parts()).
            staged = bool(job.parts())
            if staged:
                staged_seen.append(sid)
            if "`%s`" % sid not in body or "`mcp__plugin_heron_heron__heron_method`" not in body \
                    or "mcp__heron__" in text \
                    or (staged and ("once" in body or "`stage`" not in body
                                    or "summary" not in body)) \
                    or (not staged and ("once" not in body or "`stage`" in body)):
                unsent.append(sid)
            purpose = " ".join(job.purpose.split())
            if (purpose and purpose[:60] in " ".join(text.split())) \
                    or any(" ".join(p.split()) in " ".join(text.split())
                           for p in job.preconditions() if len(p) > 20) \
                    or len(body.split()) > 120:
                pasted.append(sid)
            for link in re.findall(r"\]\(([^)\s]+)\)", text):
                outside_links.append("%s: %s" % (sid, link))
            if ".." in text.replace("\\", "/").split("/"):
                outside_links.append("%s: a path with .." % sid)
        check(not bad, "every SKILL.md is its folder's only file, its frontmatter parses, its "
              "name is the job id, and its words are the job's name and the modeller's words%s"
              % (" - %s" % bad[:3] if bad else ""))
        print("      longest description + when_to_use: %d of %d characters - %s"
              % (longest[0], BP.LISTING_CAP, longest[1]))
        check(BP.LISTING_CAP == 1536 and 0 < longest[0] <= BP.LISTING_CAP,
              "every skill's description and when_to_use fit Claude Code's 1,536-character cap")
        check(not unsent, "every skill sends Claude to heron_method with its job id by the "
              "plugin's tool name - once, or for a job with stages, its summary and then "
              "each stage%s" % (" - %s" % unsent[:3] if unsent else ""))
        print("      jobs served in stages: %s" % (", ".join(staged_seen) or "none"))
        check(not pasted, "and none pastes the method: no purpose, no precondition, under 120 "
              "words of body%s" % (" - %s" % pasted[:3] if pasted else ""))
        check(not outside_links, "no skill links or names a path outside the folder%s"
              % (" - %s" % outside_links[:3] if outside_links else ""))
        check(not any("disable-model-invocation" in io.open(os.path.join(skills_dir, s, "SKILL.md"),
                                                            encoding="utf-8").read()
                      for s in made),
              "and none stops Claude from choosing it")

        print("\n13. No question for a tool that only reads, and only for those")
        read_only_hook(BP, again)

        print("\n14. The job source decides the skills")
        jobs_copy = tempfile.mkdtemp(prefix="heron-plugin-jobs-")
        was = BP.JOBS_SRC
        try:
            for name in os.listdir(os.path.join(ROOT, BP.JOBS_SRC)):
                shutil.copyfile(os.path.join(ROOT, BP.JOBS_SRC, name),
                                os.path.join(jobs_copy, name))
            gone_file = sorted(n for n in os.listdir(jobs_copy) if n.endswith(".yaml"))[0]
            gone = SKILL.load(os.path.join(jobs_copy, gone_file)).id
            os.remove(os.path.join(jobs_copy, gone_file))
            BP.JOBS_SRC = jobs_copy
            fewer, _v, _n = BP.build(work)
            left = sorted(os.listdir(os.path.join(fewer, "skills")))
            check(gone not in left and len(left) == len(made) - 1,
                  "a job taken out of the source drops its skill at the next build (%s)" % gone)

            def refused_with(name, body):
                path = os.path.join(jobs_copy, name)
                with io.open(path, "w", encoding="utf-8") as handle:
                    handle.write(body)
                try:
                    BP.build(work)
                    return None
                except BP.Refused as exc:
                    return str(exc)
                finally:
                    os.remove(path)

            said = refused_with("zz-too-long.yaml", u"id: zz-too-long\nname: %s\n"
                                u"utterances:\n  - make it\n" % ("word " * 320))
            check(said is not None and "1536" in said and "zz-too-long" in said,
                  "a job whose description and when_to_use are over the cap stops the build")
            said = refused_with("zz-bad-id.yaml", u"id: Not_A_Skill\nname: A job\n"
                                u"utterances:\n  - do it\n")
            check(said is not None and "Not_A_Skill" in said,
                  "a job whose id is not a skill name stops the build")
            said = refused_with("zz-broken.yaml", u"id: [unclosed\n")
            check(said is not None and "zz-broken.yaml" in said,
                  "a job that will not load stops the build, naming its file")
            said = refused_with("zz-bad-stages.yaml", u"id: zz-bad-stages\nname: A job\n"
                                u"utterances:\n  - do it\npurpose: |\n  First.\n  Second.\n"
                                u"stages:\n  - stage: 1\n    starts: No such line.\n")
            check(said is not None and "zz-bad-stages" in said and "stages" in said,
                  "a job whose stages do not cut its method stops the build")
            still = sorted(os.listdir(os.path.join(work, "heron-plugin", "skills")))
            check(still == left and not os.path.exists(os.path.join(work, ".heron-plugin.building")),
                  "and each refusal leaves the last good build in place, nothing half-built")
        finally:
            BP.JOBS_SRC = was
            shutil.rmtree(jobs_copy, ignore_errors=True)
    finally:
        shutil.rmtree(work, ignore_errors=True)

    print()
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        return 1
    print("ALL PASS. A statement about the folder, not about an install: whether")
    print("Claude Code installs it on a modeller's PC is section 8 of the note.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
