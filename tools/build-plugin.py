#!/usr/bin/env python3
# Heron-Agent:  HERON-INS-PKG-012
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
Build Heron's chat side as a Claude Code plugin folder. It publishes nothing.

    python tools/build-plugin.py                  writes dist/heron-plugin/
    python tools/build-plugin.py --out <folder>   writes <folder>/heron-plugin/
    python tools/build-plugin.py --list           says what would go in, writes nothing
    python tools/build-plugin.py --with-evals     the same plugin with its chat tests,
                                                  in dist/heron-plugin-evals/ - never
                                                  the folder that is published

WHY THIS EXISTS
---------------
The owner said yes on 2026-11-28 to Heron's chat side - the MCP server, the
brain, its skills - arriving as a versioned Claude Code plugin (D-210, and
docs/work-notes/plans/claude-code-plugin-2026-11-27.md). Claude Code copies
each version of a plugin into a folder of its own, and every path a plugin
names must stay inside that folder. So the plugin is BUILT as one folder,
never pointed at this repository. This is part 1 of that build: the folder.
No marketplace file, no release workflow and no Setup change are made here -
those are later parts, each its own pull request. Item 4 of D-210, the jobs
heron_method holds offered as skills, is generated here too (below).

WHAT GOES IN, AND WHERE EACH PART COMES FROM
-------------------------------------------
    the files heron-project.zip ships   tools/build-release-assets.py's
                                        workspace_files() - its WORKSPACE_KEEP
                                        list, WORKSPACE_NEVER and the R-87 and
                                        D-186 refusals. ONE list and one walk,
                                        so the download and the plugin cannot
                                        drift apart. Entries under a folder in
                                        LEFT_OUT are not copied (below).
    .claude-plugin/plugin.json          platform/Heron.Plugin's, with `version`
                                        written here from heron-products.json's
                                        `manifestVersion` - one number, typed in
                                        one place. check-products.py fails a
                                        built folder whose version differs.
    .mcp.json                           platform/Heron.Plugin's, which starts
                                        the server from ${CLAUDE_PLUGIN_ROOT}.
                                        It takes the place of the repository's
                                        own .mcp.json, which starts it from a
                                        relative path. It pins the same client
                                        id as the repository's .mcp.json, and
                                        the build refuses one that differs -
                                        today's value, until Q-100 (#1488) is
                                        answered.
    agents/<name>.md                    .claude/agents/<name>.md for each agent
                                        in MODELLER_AGENTS, with every Heron
                                        tool name rewritten to the name Claude
                                        Code gives a plugin's tool, and every
                                        relative link re-aimed from its new
                                        folder. A link to anything the plugin
                                        does not carry stops the build.
    skills/<job>/SKILL.md               GENERATED, one per job heron_method
                                        lists - brain/heron_skill.py's
                                        load_all(), the same load
                                        heron_brain.method() lists them from.
                                        Never a hand-kept copy of a method:
                                        each skill is the job's id, its name
                                        and the modeller's words for it from
                                        the job's own file, and a body that
                                        sends Claude to heron_method before
                                        the first step - once, or, for a job
                                        that declares `stages`, for its
                                        summary and then each stage as it
                                        starts. A job that will not load, an id
                                        that is not a skill name, or a
                                        description and when_to_use over
                                        Claude Code's listing cap stops the
                                        build. A job taken out of brain/skills
                                        takes its skill with it at the next
                                        build, because every build is new.

    hooks/hooks.json                    GENERATED: one hook that lets a tool
    hooks/read-only-tools.json          which only reads run without a question
    hooks/allow_read_only.py            each time (D-210 item 4). The list is
                                        every tool heron_tools.annotations()
                                        labels read-only - the label the server
                                        serves - less the few in STILL_ASKED,
                                        and is never typed. A tool that
                                        can change the model, change what is
                                        selected or shown, or keep something of
                                        the modeller's stops the build if it is
                                        ever labelled so. Anything not on the
                                        list, and any fault in the hook, is
                                        asked as before. The same list goes into
                                        each job skill as `allowed-tools`, for a
                                        PC where the hook cannot start. The
                                        script is platform/Heron.Plugin's.

THE CHAT TESTS (--with-evals)
-----------------------------
platform/Heron.Plugin/evals holds what a modeller might type and what a good
answer must do, with canned Heron answers in the place of a Revit. Claude Code
runs them with `claude plugin eval`, which spends the account's allowance, so
nothing here runs them. They go into a build of their own folder,
heron-plugin-evals, with two things read from the server as it is now: the
real description and inputs of each tool that has a canned answer
(evals/mocks/heron/_tools.json), and the rules every Heron chat is given when
it starts, as each case's `append_system_prompt` - a canned server gives none.
This build needs the MCP SDK; the plugin's own build does not.

LEFT OUT, AND WHY
-----------------
`revit/`, `platform/`, `tests/`, `tools/` and `.claude/` - the add-in comes
from Setup, and the rest is for developing Heron (section 3 of the note).
WORKSPACE_KEEP also names files under `tools/` and `platform/` for the
download's installers; those stay in heron-project.zip and are not copied
here - `--list` names each one. No knowledge store is ever copied (R-87,
unchanged).

WHAT THIS CANNOT TELL YOU
-------------------------
Whether Claude Code installs it, starts the server or shows the tools on a
modeller's PC. `claude plugin validate dist/heron-plugin` checks the manifest,
the paths and each MCP entry; the PC checks are section 8 of the note. A
built folder is not an install and must never be reported as one.

Exit 0 = built (or listed). Exit 1 = refused, and it says why. A refusal
leaves no half-built folder: the build is made beside the target and moved
into place only once it is whole, and a refusal before that point leaves an
earlier build as it was.
"""

import argparse
import importlib.util
import io
import json
import os
import re
import shutil
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

# The relpath that never raises. AGENTS_SRC can be pointed at a folder on another
# drive than the checkout (a scratch folder on C:, the checkout on D:) and the raw
# call raises there - a link then reads as one the plugin does not carry, and is
# refused in words, rather than crashing.
import heron_relpath as RELPATH                                 # noqa: E402

TEMPLATE = os.path.join("platform", "Heron.Plugin")
MANIFEST = os.path.join("platform", "heron-products.json")
REPO_MCP = ".mcp.json"
AGENTS_SRC = os.path.join(".claude", "agents")

FOLDER = "heron-plugin"
PLUGIN_JSON = os.path.join(".claude-plugin", "plugin.json")
PLUGIN_MCP = ".mcp.json"

# The plugin root as Claude Code names it inside .mcp.json. Every path the
# server's entry names starts with it, so nothing reaches outside the folder.
PLUGIN_ROOT_VAR = "${CLAUDE_PLUGIN_ROOT}"

# Top-level folders the plugin never carries - section 3 of the note.
LEFT_OUT = ("revit", "platform", "tests", "tools", ".claude")

# The agents a MODELLER uses. The rest of .claude/agents is for developing
# Heron - writing fragments, recording defects - and stays out.
MODELLER_AGENTS = ("heron-model-auditor",)

# How Heron's tools are named when the server is registered in .mcp.json, and
# the prefix Claude Code gives a plugin's server instead:
# mcp__plugin_<plugin>_<server>__ (code.claude.com/docs/en/mcp, read 2026-11-28).
REPO_TOOL_PREFIX = "mcp__heron__"

# THE JOBS heron_method HOLDS. heron_brain.method() lists what
# heron_skill.load_all() finds in brain/skills; the build reads the same
# folder through the same loader. Named here only so a test can point the
# build at a copy.
JOBS_SRC = os.path.join("brain", "skills")
SKILLS_OUT = "skills"

# Claude Code cuts a skill's `description` and `when_to_use`, counted
# together, at this many characters in the skill listing it gives the AI
# (code.claude.com/docs/en/skills, read 2026-11-28). Past it the words never
# reach the AI, so a job whose words do not fit stops the build.
LISTING_CAP = 1536

# A skill's `name` is the job's id: lowercase words joined by hyphens, which
# is also the folder it sits in, so /heron:<id> names it.
SKILL_NAME = re.compile(r"^[a-z0-9]+(-[a-z0-9]+)*\Z")

# The folders the build writes itself. A shipped file under one of them would
# be mixed into what the build generates, so it stops the build.
HOOKS_OUT = "hooks"
GENERATED = (".claude-plugin", "agents", SKILLS_OUT, HOOKS_OUT)

# The hook that answers for a tool that only reads, and the list it reads. The
# script is a file of the template's; the other two are written by the build.
HOOK_SCRIPT = "allow_read_only.py"
HOOK_LIST = "read-only-tools.json"
HOOK_SECONDS = 10

# The chat tests, and the folder a build that carries them is given. ANOTHER
# FOLDER, NOT A FLAG ON THE SAME ONE: what is published is FOLDER, so a build
# with tests in it can never be sitting where the release looks.
EVALS = "evals"
EVALS_FOLDER = "heron-plugin-evals"

# LABELLED READ-ONLY AND STILL ASKED ABOUT. None of these changes the model, and
# each does something the modeller sees: which Revit or model Heron works in, a
# page opened or filled for them. Whether they may go unasked is the owner's
# word, not this file's; until it is given they are asked about as before.
STILL_ASKED = ("heron_companion", "revit_edit_table", "revit_model_dashboard",
               "revit_offer_settings", "revit_release", "revit_use_session",
               "revit_use_this_model")

# A tool's name as the server registers it. The matcher is a regular
# expression, so a name that could mean anything else in one is refused.
TOOL_NAME = re.compile(r"^[a-z][a-z0-9_]*\Z")

VERSION_SHAPE = re.compile(r"^\d+\.\d+\.\d+([-+][0-9A-Za-z.-]+)?\Z")
MD_LINK = re.compile(r"\]\(([^)\s]+)\)")


class Refused(Exception):
    """The build stops. Its text says why, and what to do."""


def _load_release_assets():
    """tools/build-release-assets.py as a module - its name has a hyphen."""
    path = os.path.join(ROOT, "tools", "build-release-assets.py")
    spec = importlib.util.spec_from_file_location("heron_build_release_assets", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def _read_json(rel):
    full = os.path.join(ROOT, rel)
    try:
        with io.open(full, encoding="utf-8-sig") as handle:
            return json.load(handle)
    except (IOError, OSError) as exc:
        raise Refused("cannot read %s: %s" % (rel, exc))
    except ValueError as exc:
        raise Refused("%s is not valid JSON: %s" % (rel, exc))


def manifest_version():
    """heron-products.json's `manifestVersion` - the plugin's one version."""
    version = _read_json(MANIFEST).get("manifestVersion")
    if not isinstance(version, str) or not VERSION_SHAPE.match(version):
        raise Refused("%s has no manifestVersion of the shape 1.2.3 (found %r), "
                      "so the plugin has no version to carry" % (MANIFEST, version))
    return version


def plugin_manifest(version):
    """The template's plugin.json with `version` written in, second."""
    template = _read_json(os.path.join(TEMPLATE, PLUGIN_JSON))
    if "version" in template:
        raise Refused(
            "%s carries a version of its own (%r). The build writes it from %s's "
            "manifestVersion, so a typed copy is only a number that goes stale - "
            "take it out." % (os.path.join(TEMPLATE, PLUGIN_JSON),
                              template["version"], MANIFEST))
    name = template.get("name")
    if not isinstance(name, str) or not re.match(r"^[a-z0-9][a-z0-9-]*\Z", name):
        raise Refused("%s names no plugin in kebab-case (found %r)"
                      % (os.path.join(TEMPLATE, PLUGIN_JSON), name))
    out = {"name": name, "version": version}
    for key, value in template.items():
        if key != "name":
            out[key] = value
    return out


def mcp_entry():
    """The template's .mcp.json, its `env` held to the repository's own."""
    template = _read_json(os.path.join(TEMPLATE, PLUGIN_MCP))
    servers = template.get("mcpServers")
    if not isinstance(servers, dict) or len(servers) != 1:
        raise Refused("%s must name exactly one server"
                      % os.path.join(TEMPLATE, PLUGIN_MCP))
    (server, entry), = servers.items()
    for arg in entry.get("args") or []:
        if not isinstance(arg, str) or not arg.startswith(PLUGIN_ROOT_VAR + "/") \
                or ".." in arg.replace("\\", "/").split("/"):
            raise Refused("%s: the argument %r does not start at %s, or climbs out "
                          "of it - every path a plugin names stays inside its folder"
                          % (os.path.join(TEMPLATE, PLUGIN_MCP), arg, PLUGIN_ROOT_VAR))
    # ONE CLIENT ID PER PERSON, PINNED BY EVERY DOOR THAT STARTS THE SERVER
    # (D-22, row 5b-51) - tests/test_config_and_health.py finds every such
    # file and holds them to the same value, so the template pins it too. A
    # template whose env has drifted from the repository's is refused here
    # rather than shipped: until Q-100 (#1488) is answered both carry today's.
    repo = _read_json(REPO_MCP).get("mcpServers", {}).get(server)
    if not isinstance(repo, dict):
        raise Refused("%s has no '%s' server to compare the env with" % (REPO_MCP, server))
    if entry.get("env") != repo.get("env"):
        raise Refused("%s's env %r is not %s's %r - the client id is one value, "
                      "set the same in every file that starts the server"
                      % (os.path.join(TEMPLATE, PLUGIN_MCP), entry.get("env"),
                         REPO_MCP, repo.get("env")))
    return server, {"mcpServers": {server: dict(entry)}}


def tool_prefix(plugin, server):
    """The prefix Claude Code gives a plugin's MCP tools."""
    return "mcp__plugin_%s_%s__" % (plugin, server)


def _tool_registry():
    """mcp/server/heron_tools.py - the labels the server serves its tools with."""
    server = os.path.join(ROOT, "mcp", "server")
    if server not in sys.path:
        sys.path.insert(0, server)
    import heron_tools
    return heron_tools


def read_only_tools(registry=None):
    """
    Every tool the server labels read-only, sorted, less STILL_ASKED: the tools
    the modeller is not asked about (D-210 item 4).

    THE LABEL ALONE IS NOT TAKEN ON TRUST. It is worked out from the tool's
    declared risk, and here that risk, what the tool keeps and what else it can
    reach are asked again - so a label that came loose from them stops the
    build, and never becomes a change nobody was asked about.
    """
    registry = registry or _tool_registry()
    names = []
    for name in sorted(registry.TOOLS):
        label = registry.annotations(name)
        if label.get("readOnlyHint") is not True:
            continue
        why = None
        if registry.risk_of(name) >= registry.EXECUTE or registry.writes(name):
            why = "its declared risk is %s" % registry.NAMES.get(
                registry.risk_of(name), registry.risk_of(name))
        elif label.get("destructiveHint") is not False:
            why = "it is not labelled as doing no harm"
        elif name in registry.KEEPS:
            why = "it keeps something of the modeller's"
        elif name in registry.ALSO_REACHES:
            why = "it can reach a command of a higher risk"
        elif not TOOL_NAME.match(name):
            why = "its name is not lowercase letters, digits and underscores"
        if why:
            raise Refused("the tool %s is labelled read-only and %s. A tool that "
                          "does more than read is always asked about - put the "
                          "label right in mcp/server/heron_tools.py." % (name, why))
        if name not in STILL_ASKED:
            names.append(name)
    if not names:
        raise Refused("no tool is labelled read-only, so the plugin's hook would "
                      "have nothing to answer for - mcp/server/heron_tools.py")
    return names


def hook_files(prefix, names):
    """(hooks.json, the list) as the plugin carries them, from one list of names."""
    hooks = {
        "description": "Heron tools that only read are not asked about each time. "
                       "Every other Heron tool is asked as before.",
        "hooks": {"PreToolUse": [{
            # ANCHORED, AND NAME BY NAME. The host tests a matcher like this
            # anywhere in the name, so without ^ and $ a longer name would pass.
            "matcher": "^%s(%s)$" % (prefix, "|".join(names)),
            # `args`, so python is started directly: no shell, and so the same on
            # a Windows PC with no Git Bash. No `onFailure`: a hook that fails
            # leaves the host to ask, which is what a failure here must do.
            "hooks": [{
                "type": "command",
                "command": "python",
                "args": ["%s/%s/%s" % (PLUGIN_ROOT_VAR, HOOKS_OUT, HOOK_SCRIPT)],
                "timeout": HOOK_SECONDS,
            }],
        }]},
    }
    listed = {
        "about": "Generated by Heron's plugin build from the server's own "
                 "read-only labels. Never edited by hand.",
        "tools": [prefix + name for name in names],
    }
    return hooks, listed


def served_tools(names):
    """
    The server's own listing of `names`, as a host is given it. The server's
    file is loaded, not started: every tool is listed, on any system, and
    nothing reaches a Revit.
    """
    _tool_registry()
    try:
        import asyncio
        import heron_mcp_server
        listed = asyncio.run(heron_mcp_server.server.list_tools())
    except ImportError as exc:
        raise Refused("the chat tests carry each tool's real description, which "
                      "is read through the MCP SDK: %s" % exc)
    found = dict((tool.name, tool.model_dump(mode="json", by_alias=True,
                                             exclude_none=True))
                 for tool in listed)
    missing = sorted(set(names) - set(found))
    if missing:
        raise Refused("the chat tests have an answer for %s, and Heron serves no "
                      "tool of that name" % ", ".join(missing))
    return [found[name] for name in sorted(names)]


def chat_rules():
    """The words every Heron chat is given before its first tool call."""
    _tool_registry()
    import heron_brain
    try:
        return heron_brain.host_instructions()
    except heron_brain.BrainUnavailable as why:
        raise Refused("the rules every Heron chat is given cannot be read: %s" % why)


def add_evals(stage, server):
    """Copy the chat tests into `stage`, with what is read from the server."""
    source = os.path.join(ROOT, TEMPLATE, EVALS)
    target = os.path.join(stage, EVALS)
    shutil.copytree(source, target, ignore=shutil.ignore_patterns("results"))
    mocked = set()
    rules = json.dumps(chat_rules(), ensure_ascii=False)
    for base, _dirs, names in os.walk(target):
        if os.path.basename(base) == server \
                and os.path.basename(os.path.dirname(base)) == "mocks":
            mocked.update(n[:-3] for n in names if n.endswith(".md"))
        if "prompt.md" not in names:
            continue
        path = os.path.join(base, "prompt.md")
        with io.open(path, encoding="utf-8") as handle:
            text = handle.read()
        if not text.startswith("---\n") or "\nappend_system_prompt:" in text:
            raise Refused("%s has no frontmatter, or says append_system_prompt "
                          "itself - the build writes it" % path)
        with io.open(path, "w", encoding="utf-8", newline="\n") as handle:
            handle.write("---\nappend_system_prompt: %s\n%s" % (rules, text[4:]))
    _write_json(os.path.join(target, "mocks", server, "_tools.json"),
                {"tools": served_tools(mocked)})


def left_out(rel):
    """True when `rel` (a path inside the workspace) is under LEFT_OUT."""
    first = rel.replace("\\", "/").split("/", 1)[0]
    return first in LEFT_OUT


def _inside(rel):
    """A relative path that stays inside its root: not absolute, no `..`."""
    parts = rel.replace("\\", "/").split("/")
    return not os.path.isabs(rel) and ".." not in parts and rel not in ("", ".")


def _agent_text(name, prefix, shipped):
    """One agent's file as the plugin carries it."""
    src = os.path.join(ROOT, AGENTS_SRC, name + ".md")
    try:
        text = io.open(src, encoding="utf-8").read()
    except (IOError, OSError) as exc:
        raise Refused("cannot read the agent %s: %s" % (src, exc))

    text = text.replace(REPO_TOOL_PREFIX, prefix)

    here = os.path.join(ROOT, AGENTS_SRC)

    def aim(match):
        target = match.group(1)
        if re.match(r"^[a-z][a-z0-9+.-]*:", target) or target.startswith("#"):
            return match.group(0)
        path, _, anchor = target.partition("#")
        repo_rel = RELPATH.relpath(os.path.normpath(os.path.join(here, path)), ROOT)
        repo_rel = repo_rel.replace(os.sep, "/")
        if repo_rel not in shipped:
            raise Refused(
                "the agent %s links %s, which the plugin does not carry. Link "
                "something that ships with it, or take the link out."
                % (name, target))
        new = os.path.relpath(repo_rel, "agents").replace(os.sep, "/")
        return "](%s%s)" % (new, ("#" + anchor) if anchor else "")

    return MD_LINK.sub(aim, text)


def _skill_library():
    """brain/heron_skill.py - the loader heron_method lists its jobs through."""
    brain = os.path.join(ROOT, "brain")
    if brain not in sys.path:
        sys.path.insert(0, brain)
    try:
        import heron_skill
    except ImportError as exc:
        raise Refused("the jobs heron_method holds are read through "
                      "brain/heron_skill.py, which needs PyYAML: %s" % exc)
    return heron_skill


def jobs():
    """
    Every job heron_method lists, in id order. A job file that will not load
    stops the build: heron_method would leave it out without a word, and a
    plugin built then would quietly lose a job.
    """
    found, problems = _skill_library().load_all(os.path.join(ROOT, JOBS_SRC))
    if problems:
        raise Refused("a job in %s will not load, so its skill cannot be made: %s"
                      % (JOBS_SRC.replace(os.sep, "/"), "; ".join(problems)))
    return [found[key] for key in sorted(found)]


def _flat(value):
    """One line of plain text: every run of whitespace one space."""
    return " ".join(str(value or "").split())


def _skill_text(job, prefix, reads):
    """
    One job's SKILL.md and the length of its listing words. Never the method
    itself: heron_method serves that, so the skill only says to ask for it.
    """
    where = os.path.basename(job.path)
    sid = job.id
    if not isinstance(sid, str) or not SKILL_NAME.match(sid):
        raise Refused("the job %r (%s) has an id that is not lowercase words "
                      "joined by hyphens, so it cannot be a skill's name"
                      % (sid, where))
    name = _flat(job.name).rstrip(".")
    words = [w for w in (_flat(u) for u in job.utterances()) if w]
    if not name or not words:
        raise Refused("the job %s (%s) has no name or no words a modeller says "
                      "for it, so its skill would have nothing to be found by"
                      % (sid, where))
    description = ("%s. A Revit job of several steps; Heron holds its whole "
                   "method." % name)
    when = ("When the modeller asks for this job, in words like: %s."
            % "; ".join('"%s"' % w for w in words))
    # A LONG JOB COMES IN STAGES (heron_skill's Skill.parts(), which
    # heron_brain.method() serves from): a summary first, then one stage per
    # call. The skill says which, from the job's own declared `stages`.
    try:
        staged = bool(job.parts())
    except ValueError as exc:
        raise Refused("the job %s (%s) declares stages that do not cut its "
                      "method: %s" % (sid, where, exc))
    listing = len(description) + len(when)
    if listing > LISTING_CAP:
        raise Refused("the job %s (%s): its description and when_to_use come to "
                      "%d characters, over Claude Code's listing cap of %d - the "
                      "words past it would never reach the AI. Shorten its name "
                      "or its words." % (sid, where, listing, LISTING_CAP))
    text = "\n".join([
        "---",
        "name: %s" % sid,
        "description: %s" % json.dumps(description, ensure_ascii=False),
        "when_to_use: %s" % json.dumps(when, ensure_ascii=False),
        # The same tools the plugin's hook answers for, and no other: for the
        # turn this skill is used in, they are not asked about.
        "allowed-tools: %s" % ", ".join(prefix + name for name in reads),
        "---",
        "",
        "# %s" % name,
        "",
        "This job's method comes from Heron, not from this file: the steps "
        "in order, what must be true first, and each capability it uses with its "
        "risk.",
        "",
        _ask(sid, prefix, staged),
        "",
        "<!-- Generated by Heron's plugin build from the job %s. Change the "
        "job, never this file. -->" % sid,
        "",
    ])
    return text, listing


def _ask(sid, prefix, staged):
    """The sentence that sends Claude to heron_method for this job."""
    tool = "in this plugin the tool is `%sheron_method`" % prefix
    if staged:
        return ("Before the first step, call `heron_method` with `job` set to "
                "`%s` - %s. The method is long: the first call gives its "
                "summary, then pass `stage` as each stage starts. "
                "Follow what it returns, in its order. Do not read Heron's own "
                "folder to work the job out." % (sid, tool))
    return ("Before the first step, call `heron_method` once, with `job` set to "
            "`%s` - %s - and follow what it returns, in its order. Do not read "
            "Heron's own folder to work the job out." % (sid, tool))


def job_skills(prefix, reads):
    """[(job id, SKILL.md text, listing length)], one per job heron_method lists."""
    out = []
    for job in jobs():
        text, listing = _skill_text(job, prefix, reads)
        if REPO_TOOL_PREFIX in text:
            raise Refused("the skill %s names a tool %s... - a plugin's tools are "
                          "named %s..." % (job.id, REPO_TOOL_PREFIX, prefix))
        out.append((job.id, text, listing))
    return out


def plan():
    """
    (files, dropped): every (source, path in the plugin) to copy, and every
    WORKSPACE_KEEP path left out with why. Raises Refused, or the IOError
    workspace_files() raises for a store or a document (R-87, D-186).
    """
    assets = _load_release_assets()
    template_files = set([PLUGIN_MCP.replace(os.sep, "/")])
    files, dropped = [], []
    for source, rel in assets.workspace_files():
        norm = rel.replace(os.sep, "/")
        if left_out(norm):
            dropped.append((norm, "under %s/, which the plugin never carries"
                            % norm.split("/", 1)[0]))
            continue
        if norm in template_files:
            dropped.append((norm, "replaced by %s's own"
                            % TEMPLATE.replace(os.sep, "/")))
            continue
        if not _inside(norm):
            raise Refused("%s is not a path inside the plugin folder" % rel)
        if norm.split("/", 1)[0] in GENERATED:
            raise Refused("%s is under %s/, which the build writes itself - it "
                          "would be mixed into what is generated there"
                          % (rel, norm.split("/", 1)[0]))
        if os.path.islink(source):
            raise Refused("%s is a symbolic link; the plugin carries files only" % rel)
        files.append((source, norm))
    return files, dropped


def _previous_build(path):
    """True when `path` is a folder this tool wrote - safe to replace."""
    marker = os.path.join(path, PLUGIN_JSON)
    if not os.path.isfile(marker):
        return False
    try:
        with io.open(marker, encoding="utf-8") as handle:
            return json.load(handle).get("name") == _read_json(
                os.path.join(TEMPLATE, PLUGIN_JSON)).get("name")
    except (IOError, OSError, ValueError):
        return False


def _write_json(path, doc):
    with io.open(path, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(json.dumps(doc, indent=2, ensure_ascii=False) + "\n")


def build(out_dir, evals=False):
    """Build <out_dir>/heron-plugin - or, with `evals`, the same plugin and its
    chat tests in <out_dir>/heron-plugin-evals. Returns (path, version, file
    count). A refusal leaves the last good build in its place."""
    version = manifest_version()
    manifest = plugin_manifest(version)
    server, mcp = mcp_entry()
    prefix = tool_prefix(manifest["name"], server)
    files, _dropped = plan()
    shipped = set(rel for _source, rel in files)
    agents = [(name, _agent_text(name, prefix, shipped)) for name in MODELLER_AGENTS]
    for name, text in agents:
        if REPO_TOOL_PREFIX in text:
            raise Refused("the agent %s still names a tool %s... after the rewrite"
                          % (name, REPO_TOOL_PREFIX))
    reads = read_only_tools()
    hooks, listed = hook_files(prefix, reads)
    script = os.path.join(ROOT, TEMPLATE, HOOKS_OUT, HOOK_SCRIPT)
    if not os.path.isfile(script):
        raise Refused("%s is not there, so hooks.json would name a script the "
                      "plugin does not carry" % script)
    skills = job_skills(prefix, reads)

    folder = EVALS_FOLDER if evals else FOLDER
    target = os.path.join(out_dir, folder)
    if os.path.exists(target) and not _previous_build(target):
        raise Refused("%s exists and is not a plugin folder this tool built - move "
                      "it, and build again. Nothing was written." % target)

    stage = os.path.join(out_dir, "." + folder + ".building")
    if os.path.exists(stage):
        shutil.rmtree(stage)
    os.makedirs(stage)
    try:
        for source, rel in files:
            dest = os.path.join(stage, *rel.split("/"))
            parent = os.path.dirname(dest)
            if not os.path.isdir(parent):
                os.makedirs(parent)
            shutil.copyfile(source, dest)

        os.makedirs(os.path.join(stage, ".claude-plugin"))
        _write_json(os.path.join(stage, PLUGIN_JSON), manifest)
        _write_json(os.path.join(stage, PLUGIN_MCP), mcp)

        os.makedirs(os.path.join(stage, "agents"))
        for name, text in agents:
            with io.open(os.path.join(stage, "agents", name + ".md"), "w",
                         encoding="utf-8", newline="\n") as handle:
                handle.write(text)

        os.makedirs(os.path.join(stage, HOOKS_OUT))
        shutil.copyfile(script, os.path.join(stage, HOOKS_OUT, HOOK_SCRIPT))
        _write_json(os.path.join(stage, HOOKS_OUT, "hooks.json"), hooks)
        _write_json(os.path.join(stage, HOOKS_OUT, HOOK_LIST), listed)

        if evals:
            add_evals(stage, server)

        for sid, text, _listing in skills:
            place = os.path.join(stage, SKILLS_OUT, sid)
            os.makedirs(place)
            with io.open(os.path.join(place, "SKILL.md"), "w",
                         encoding="utf-8", newline="\n") as handle:
                handle.write(text)

        if os.path.exists(target):
            shutil.rmtree(target)
        os.rename(stage, target)
    except BaseException:
        shutil.rmtree(stage, ignore_errors=True)
        raise

    count = sum(len(names) for _base, _dirs, names in os.walk(target))
    return target, version, count


def longest_path(root):
    """(length, relative path) of the longest file path under `root`, spelt
    with backslashes as Windows spells it."""
    best = (0, "")
    for base, _dirs, names in os.walk(root):
        for name in names:
            rel = os.path.relpath(os.path.join(base, name), root).replace(os.sep, "\\")
            if len(rel) > best[0]:
                best = (len(rel), rel)
    return best


def main():
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")

    parser = argparse.ArgumentParser(description=__doc__,
                                     formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--out", default="dist",
                        help="the folder heron-plugin/ is written into (default: dist)")
    parser.add_argument("--list", action="store_true",
                        help="say what would go in and what is left out; write nothing")
    parser.add_argument("--with-evals", action="store_true",
                        help="also carry the chat tests, in a folder of their own "
                             "(%s) - never the one that is published" % EVALS_FOLDER)
    args = parser.parse_args()

    try:
        if args.list:
            version = manifest_version()
            files, dropped = plan()
            print("Heron plugin %s - what would go in (nothing written)\n" % version)
            print("  %d files from WORKSPACE_KEEP (tools/build-release-assets.py)" % len(files))
            print("  %s, with version %s" % (PLUGIN_JSON.replace(os.sep, "/"), version))
            print("  %s, from %s" % (PLUGIN_MCP, TEMPLATE.replace(os.sep, "/")))
            for name in MODELLER_AGENTS:
                print("  agents/%s.md, from %s" % (name, AGENTS_SRC.replace(os.sep, "/")))
            found = jobs()
            print("  %s/<job>/SKILL.md, one per job heron_method lists (%d, from %s)"
                  % (SKILLS_OUT, len(found), JOBS_SRC.replace(os.sep, "/")))
            print("  %s/, so %d tools that only read are not asked about each time"
                  % (HOOKS_OUT, len(read_only_tools())))
            print("\nLeft out:")
            for rel, why in dropped:
                print("  %-36s %s" % (rel, why))
            return 0

        out = args.out if os.path.isabs(args.out) else os.path.join(ROOT, args.out)
        if not os.path.isdir(out):
            os.makedirs(out)
        target, version, count = build(out, evals=args.with_evals)
    except (Refused, IOError, OSError) as exc:
        print("REFUSED: %s" % exc)
        return 1

    length, rel = longest_path(target)
    made = sorted(os.listdir(os.path.join(target, SKILLS_OUT)))
    print("Built the Heron plugin %s in %s - %d files." % (version, target, count))
    print("Skills: %d, one per job heron_method lists." % len(made))
    print("Not asked about each time: the %d tools that only read. Every other tool "
          "is asked as before." % len(read_only_tools()))
    print("Longest path inside it: %d characters (%s)." % (length, rel))
    print("Check it with:  claude plugin validate %s" % target)
    if args.with_evals:
        print("\nThe chat tests are in it, and were NOT RUN. Running them spends this "
              "account's\nClaude allowance:  claude plugin eval %s --ablation none "
              "--runs 1" % target)
    print("\nNOTHING WAS PUBLISHED. This is a folder on this machine; installing it on")
    print("a modeller's PC is section 8 of docs/work-notes/plans/claude-code-plugin-2026-11-27.md.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
