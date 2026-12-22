# Heron-Agent:  none
# Heron-Step:   none
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The gates that decide a pull request are all still in gates.yml.

    python tests/test_ci_gates.py

A gate that LEAVES .github/workflows/gates.yml makes every merge easier and
nothing goes red: the job simply has one step fewer. A test that pinned the list
went with the module it tested (D-199, 2026-11-24), and until this file nothing
replaced it.

THE LIST IS TYPED HERE ON PURPOSE. Everywhere else in Heron a list is read from
the file that owns it; a pin read from the file it pins can never disagree with
it. Taking a gate away means editing this list too, where a reviewer sees it.

WHAT IT DOES NOT SAY: that a gate is any good, or that GitHub is set to refuse a
merge when the job is red. That is a branch setting and no file here holds it.
"""

import io
import os
import re
import sys

try:
    import yaml
except ImportError:
    print("COULD NOT RUN - PyYAML is not installed. This is exit 3, not a pass.")
    sys.exit(3)

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORKFLOW = os.path.join(ROOT, ".github", "workflows", "gates.yml")
JOB = "gates"

GATES = (
    "check-docs",
    "check-metadata",
    "check-structure",
    "check-package",
    "check-signatures",
    "check-licence",
    "check-narrow-errors",
    "check-secrets",
    "check-products",
    "check-decision-titles",
    "check-decision-sources",
    "check-routing",
    "check-intrusion",
)

# One line of a step that is nothing but the gate: `python tools/<name>.py` and
# its arguments. Anything after it that could swallow the exit code - `|| true`,
# a pipe, `; true`, a trailing `&` - makes the line not match, and the gate reads
# as missing. A line that only mentions a checker does not match either.
RUNS = re.compile(r"^python\s+tools/(check-[a-z-]+)\.py(\s+[^|;&]*)?$")

FAILURES = []


def check(condition, what):
    print("  %s %s" % ("ok   " if condition else "FAIL ", what))
    if not condition:
        FAILURES.append(what)


def deciding(text):
    """The check-* tools whose failure fails the gates job, in order."""
    job = yaml.safe_load(text)["jobs"][JOB]
    if job.get("continue-on-error") or "if" in job:
        return []
    found = []
    for step in job["steps"]:
        # A step that may be skipped, or whose failure is forgiven, decides
        # nothing. Nor does one that turned off bash's stop-at-first-failure.
        if step.get("continue-on-error") or "if" in step:
            continue
        lines = [line.strip() for line in str(step.get("run") or "").splitlines()]
        if any(re.match(r"set\s+\+e", line) for line in lines):
            continue
        for line in lines:
            hit = RUNS.match(line)
            if hit:
                found.append(hit.group(1))
    return found


def main():
    text = io.open(WORKFLOW, encoding="utf-8").read()
    found = deciding(text)

    print("EVERY GATE DECIDES THE JOB")
    for name in GATES:
        check(name in found, "%s runs in the %s job and a failure of it fails "
                             "the job" % (name, JOB))
        check(os.path.isfile(os.path.join(ROOT, "tools", name + ".py")),
              "  and tools/%s.py is there to run" % name)

    print()
    print("AND NO GATE IS UNNAMED")
    extra = [name for name in found if name not in GATES]
    check(not extra, "every check-* the job runs is named in GATES here%s"
          % ("" if not extra else " - add %s in the same change"
             % ", ".join(extra)))
    on = yaml.safe_load(text)
    on = on.get("on", on.get(True)) or {}
    check("pull_request" in on, "and the workflow runs on every pull request")
    check(not (on.get("pull_request") or {}),
          "with no filter that would let some pull requests past it")

    print()
    print("IT CAN FAIL - the ways a gate stops deciding, tried on a copy")
    whole = "        run: python tools/check-secrets.py\n"
    check(text.count(whole) == 1, "the line the copies change is there once")
    for how, instead in (
            ("taken out", "        run: echo done\n"),
            ("forgiven with || true",
             "        run: python tools/check-secrets.py || true\n"),
            ("piped, which hides its exit code",
             "        run: python tools/check-secrets.py | tail -5\n"),
            ("marked continue-on-error",
             whole + "        continue-on-error: true\n"),
            ("put behind an if", whole + "        if: github.ref == 'x'\n"),
            ("only mentioned", "        run: echo python tools/check-secrets.py\n")):
        got = deciding(text.replace(whole, instead))
        check("check-secrets" not in got and len(got) == len(found) - 1,
              "%s: the gate reads as missing, and only that one" % how)
    more = deciding(text.replace(whole, whole + "\n      - name: new\n"
                                 "        run: python tools/check-new-thing.py\n"))
    check("check-new-thing" in more, "a gate added is seen, so it must be named")

    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for what in FAILURES:
            print("        %s" % what)
        return 1
    print("PASSED - the %d gates are in gates.yml's %s job and each decides it."
          % (len(GATES), JOB))
    return 0


if __name__ == "__main__":
    sys.exit(main())
