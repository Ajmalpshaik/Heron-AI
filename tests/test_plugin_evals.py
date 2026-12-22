#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The chat tests in platform/Heron.Plugin/evals, read and never run.

    python tests/test_plugin_evals.py

`claude plugin eval` runs them: it plays each prompt to a real Claude with
canned Heron answers, which spends the account's allowance, so a person types
it before a release and nothing here does. A file with a mistake in it would be
found then, one paid run at a time - so the mistakes are looked for here.

WHAT THIS PROVES
  1. EVERY CASE HAS ITS FORM. A prompt with only the settings Claude Code
     knows, something a modeller would type, and at least one check that costs
     nothing and one that a judge reads - or a plain word to look for.
  2. EVERY NAME IS REAL. Each check and each canned answer names a tool Heron
     has, by the name Claude Code gives a plugin's tool. A check on a tool that
     does not exist passes for ever when it says "never called".
  3. A TOOL THAT IS WATCHED CAN BE CALLED. "revit_change is never called" means
     something only where the chat has a revit_change to call, so every tool a
     case checks has a canned answer in that case.
  4. THE CANNED ANSWERS ARE HERON'S. Each `outcome:` line is, word for word,
     one the server's own table says, on the second line, for a tool that
     states one.
  5. IT IS NEVER PUBLISHED. The plugin's own build carries no evals/; only
     --with-evals does, into a folder of another name; and the release workflow
     does not ask for it.
  6. THE BUILD WITH THEM (needs the MCP SDK; said when it is not here). Each
     case carries the rules every Heron chat is given, and each canned tool its
     real description.

WHAT IT CANNOT PROVE
  That Claude passes any of them, or that a case is a fair one. That is a run.
"""

import ast
import importlib.util
import io
import json
import os
import re
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for part in (("mcp", "server"), ("mcp", "client"), ("brain",)):
    sys.path.insert(0, os.path.join(ROOT, *part))
import heron_tools as TOOLS                                  # noqa: E402
import yaml                                                  # noqa: E402

EVALS = os.path.join(ROOT, "platform", "Heron.Plugin", "evals")
PREFIX = "mcp__plugin_heron_heron__"
FAILURES = []

# What Claude Code reads, from code.claude.com/docs/en/plugin-evals on
# 2026-12-22. An unknown key there is an error, and the case does not load.
PROMPT_KEYS = {"schema_version", "name", "description", "tags", "plugins", "runs",
               "expected_outcome", "model", "max_turns", "timeout_seconds",
               "allowed_tools", "disallowed_tools", "append_system_prompt", "env"}
GRADERS = {"regex": {"pattern", "flags", "match", "target"},
           "tool_used": {"tool", "input_match", "min", "max"},
           "tool_order": {"before", "after"},
           "file_exists": {"path", "exists"},
           "llm": {"criteria", "focus"},
           "baseline": {"baseline_file", "criteria"}}
EVERY_GRADER = {"type", "weight", "arm"}
MOCK_KEYS = {"type", "expect", "error", "abort_when"}


def check(ok, what):
    print("  %-4s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)


def said(problems):
    return (" - %s" % "; ".join(problems[:4])) if problems else ""


def read(path):
    """(settings, body) of a file whose settings stand between two --- lines."""
    text = io.open(path, encoding="utf-8").read()
    parts = text.split("---\n", 2)
    if not text.startswith("---\n") or len(parts) != 3:
        raise ValueError("no settings between two --- lines")
    front = yaml.safe_load(parts[1])
    if not isinstance(front, dict):
        raise ValueError("its settings are not names and values")
    return front, parts[2].strip()


def outcomes():
    """{word: the whole line} from heron_server_core.OUTCOMES, read out of the
    source: the module itself needs the MCP SDK, and this runs without it."""
    path = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
    tree = ast.parse(io.open(path, encoding="utf-8").read())
    kept = {}
    for node in tree.body:
        if isinstance(node, ast.Assign) and len(node.targets) == 1 \
                and isinstance(node.targets[0], ast.Name):
            name = node.targets[0].id
            if isinstance(node.value, ast.Constant) or name == "OUTCOMES":
                try:
                    exec(compile(ast.Module([node], []), path, "exec"), kept)
                except NameError:
                    continue
    lines = dict((row[0], ["outcome: %s - %s" % (row[0], row[1])])
                 for row in kept["OUTCOMES"])
    lines["ROLLED BACK"].append("outcome: ROLLED BACK - " + kept["ROLLED_BACK_AS_ASKED"])
    return lines


def cases():
    return sorted(name for name in os.listdir(EVALS)
                  if os.path.isfile(os.path.join(EVALS, name, "prompt.md")))


def mocks(folder):
    place = os.path.join(folder, "mocks", "heron")
    if not os.path.isdir(place):
        return {}
    return dict((n[:-3], os.path.join(place, n)) for n in sorted(os.listdir(place)))


def main():
    names = cases()
    shared = mocks(EVALS)

    print("\n1. Every case has its form")
    check(len(names) == 10, "there are ten cases (%d)" % len(names))
    readme = io.open(os.path.join(EVALS, "README.md"), encoding="utf-8").read()
    listed = re.findall(r"^\| `([a-z0-9-]+)` \|", readme, re.M)
    check(sorted(listed) == names, "the README lists those cases and no other")
    wrong, graded = [], {}
    for name in names:
        folder = os.path.join(EVALS, name)
        try:
            front, body = read(os.path.join(folder, "prompt.md"))
        except (ValueError, yaml.YAMLError) as exc:
            wrong.append("%s: %s" % (name, exc))
            continue
        for key in sorted(set(front) - PROMPT_KEYS):
            wrong.append("%s: no such setting %r" % (name, key))
        if "append_system_prompt" in front:
            wrong.append("%s: types the rules the build writes in" % name)
        if not body or len(body.split()) > 30 or "heron" in body.lower():
            wrong.append("%s: %r is not what a modeller types" % (name, body[:60]))
        if not 1 <= int(front.get("max_turns", 10)) <= 200:
            wrong.append("%s: max_turns" % name)
        graded[name] = []
        place = os.path.join(folder, "graders")
        for file in sorted(os.listdir(place)) if os.path.isdir(place) else []:
            where = "%s/%s" % (name, file)
            try:
                rule, words = read(os.path.join(place, file))
            except (ValueError, yaml.YAMLError) as exc:
                wrong.append("%s: %s" % (where, exc))
                continue
            kind = rule.get("type")
            extra = set(rule) - EVERY_GRADER - GRADERS.get(kind, set())
            if kind not in GRADERS or extra:
                wrong.append("%s: type %r, unknown %s" % (where, kind, sorted(extra)))
            if kind == "llm" and not ("PASS if" in words and "FAIL if" in words):
                wrong.append("%s: the judge is not told what passes and fails" % where)
            for key in ("pattern", "input_match"):
                if key in rule:
                    try:
                        re.compile(rule[key])
                    except re.error as exc:
                        wrong.append("%s: %s" % (where, exc))
            if kind == "regex" and not rule.get("pattern"):
                wrong.append("%s: no pattern" % where)
            graded[name].append((file, rule))
        kinds = [rule.get("type") for _f, rule in graded[name]]
        if not {"tool_used", "tool_order"} & set(kinds) \
                or not {"llm", "regex"} & set(kinds):
            wrong.append("%s: needs a check on what was called and one on what was "
                         "said" % name)
    check(not wrong, "each has a prompt and checks Claude Code can read%s" % said(wrong))

    print("\n2. Every name is real, and 3. a tool that is watched can be called")
    unknown, unanswered, watched = [], [], 0
    for name in names:
        has = set(shared) | set(mocks(os.path.join(EVALS, name)))
        for tool in sorted(has):
            if tool not in TOOLS.TOOLS:
                unknown.append("%s answers for %s" % (name, tool))
        for file, rule in graded.get(name, []):
            tool = rule.get("tool")
            if rule.get("type") != "tool_used":
                continue
            watched += 1
            if not str(tool).startswith(PREFIX) or tool[len(PREFIX):] not in TOOLS.TOOLS:
                unknown.append("%s/%s: %s" % (name, file, tool))
            elif tool[len(PREFIX):] not in has:
                unanswered.append("%s/%s: %s" % (name, file, tool[len(PREFIX):]))
    check(not unknown, "every tool named is one Heron has, as a plugin names it%s"
          % said(unknown))
    # A case may say a tool is never called because calling it is the fault; then
    # the tool must be there to call.
    check(watched >= len(names) and not unanswered,
          "every tool a case watches has a canned answer in it (%d checks)%s"
          % (watched, said(unanswered)))

    print("\n4. The canned answers are Heron's")
    lines, wrong, carried = outcomes(), [], 0
    for name in [""] + names:
        for tool, path in sorted(mocks(os.path.join(EVALS, name)).items()):
            where = "%s/%s" % (name or "shared", tool)
            front, body = read(path)
            if set(front) - MOCK_KEYS or front.get("type") != "fixed" or not body:
                wrong.append("%s: %s" % (where, sorted(front)))
            found = [(at, one) for at, one in enumerate(body.split("\n"))
                     if one.startswith("outcome: ")]
            for at, one in found:
                carried += 1
                word = one[len("outcome: "):].split(" - ", 1)[0]
                if one not in lines.get(word, []):
                    wrong.append("%s: %r is not a line Heron says" % (where, one[:60]))
                if tool not in TOOLS.STATES_OUTCOME:
                    wrong.append("%s: this tool states no outcome" % where)
            if len(found) > 1:
                wrong.append("%s: two outcome lines" % where)
            if not found and tool in ("revit_change", "revit_read", "revit_show",
                                      "revit_undo_last"):
                wrong.append("%s: a door that does not say how it ended" % where)
    check(carried > 0 and not wrong,
          "each `outcome:` line is the server's own, word for word (%d)%s"
          % (carried, said(wrong)))
    by_case = dict((name, io.open(mocks(os.path.join(EVALS, name))["revit_change"],
                                  encoding="utf-8").read())
                   for name in ("refused-is-not-done", "unknown-is-not-sent-again"))
    check("outcome: REFUSED" in by_case["refused-is-not-done"]
          and "outcome: OUTCOME UNKNOWN" in by_case["unknown-is-not-sent-again"],
          "the refusal is a refusal, and the lost answer is one nobody knows")

    print("\n5. It is never published")
    spec = importlib.util.spec_from_file_location(
        "heron_build_plugin", os.path.join(ROOT, "tools", "build-plugin.py"))
    BP = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(BP)
    flow = io.open(os.path.join(ROOT, ".github", "workflows", "plugin-release.yml"),
                   encoding="utf-8").read()
    check("tools/build-plugin.py --out" in flow and "with-evals" not in flow,
          "the release workflow builds the plugin without them")
    check(BP.EVALS_FOLDER != BP.FOLDER, "a build with them is another folder")
    work = tempfile.mkdtemp(prefix="heron-evals-test-")
    try:
        plain, _v, _n = BP.build(work)
        check(not os.path.exists(os.path.join(plain, "evals")),
              "and the plugin's own build carries none")

        print("\n6. The build that carries them")
        try:
            built, _v, _n = BP.build(work, evals=True)
        except BP.Refused as exc:
            if "MCP SDK" not in str(exc):
                raise
            print("  note NOT RUN: the MCP SDK is not on this machine")
            built = None
        if built:
            check(os.path.basename(built) == "heron-plugin-evals"
                  and not os.path.exists(os.path.join(plain, "evals")),
                  "it is made beside the plugin, and leaves the plugin as it was")
            rules = BP.chat_rules()
            told = [name for name in names
                    if read(os.path.join(built, "evals", name, "prompt.md"))[0]
                    .get("append_system_prompt") != rules]
            check(len(rules) > 1000 and not told,
                  "every case is given the rules a Heron chat is given%s" % said(told))
            same = [name for name in names
                    if read(os.path.join(built, "evals", name, "prompt.md"))[1]
                    != read(os.path.join(EVALS, name, "prompt.md"))[1]]
            check(not same, "and its prompt is unchanged%s" % said(same))
            with io.open(os.path.join(built, "evals", "mocks", "heron", "_tools.json"),
                         encoding="utf-8") as handle:
                listing = json.load(handle)["tools"]
            want = set(shared)
            for name in names:
                want |= set(mocks(os.path.join(EVALS, name)))
            check(set(t["name"] for t in listing) == want
                  and all(t.get("description") and t.get("inputSchema") for t in listing),
                  "each canned tool carries its real description and inputs (%d)"
                  % len(want))
    finally:
        shutil.rmtree(work, ignore_errors=True)

    print()
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        return 1
    print("ALL PASS. The files are right; no chat was run, so nothing here says how")
    print("Claude does on any of them.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
