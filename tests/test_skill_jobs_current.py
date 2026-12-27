#!/usr/bin/env python3
# Heron-Agent:  HERON-SKL-VAL-004
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A skill job file names only cards that are live - row 5b-1956 - and so do the
other job files, 5b-2350.

    python tests/test_skill_jobs_current.py

WHAT HAPPENED
-------------
The ten job files in tools/jobs/skills/ were written by tools/prove-skill.py on
2026-09-19 and never again. On 2026-11-01 select-by-category-name was merged
into filter-elements-by-category and retired (DEPRECATED), and every one of
the ten still arranged its setup with it - a person following one on the PC
would send a retired card, or be refused, with nothing here saying so.

WHAT THIS HOLDS
---------------
  1. Every fragment a skill job file names - in `defaults.setup`, as a job's
     `fragment`, or in a job's own `setup` - is a card in the library, and
     none is DEPRECATED or ARCHIVED.
  2. Every `*-model-half.yaml` names a skill Heron has, and each job's
     fragment provides a capability that skill declares.
  3. Each file carries the generator's current sentence about running the
     composition - tools/run-skill.py - and not the one from before it.
  4. Of the other job files in tools/jobs/ (not archive/, which keeps the
     retired cards' own): each fragment and set-up step named is a card in the
     library, and no live card's job is arranged by a retired step - but for
     the five in LEFT_REFUSED, each with a line in the file saying why (row
     5b-2350). Eight files named `create-duct-runs`, a card the library had not
     held since it was renamed, and 73 live jobs a retired step.

WHAT IT DOES NOT HOLD
---------------------
That a file is byte for byte what prove-skill.py writes today. The plans move
with every card that changes, and a gate on that would turn unrelated pull
requests red; regenerating is `python tools/prove-skill.py --plan-only --jobs
<folder>`, and this suite is what catches a file left naming a retired card.
"""

import glob
import io
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except AttributeError:
    pass

import yaml                                                    # noqa: E402

import heron_fragment as HF                                    # noqa: E402
import heron_skill as SKILL                                    # noqa: E402

FAILURES = []
RETIRED = ("DEPRECATED", "ARCHIVED")
JOBS = os.path.join(ROOT, "tools", "jobs", "skills")

# (file, fragment): the step's live card does not take the job's values as they
# are, and the job says so where it stands. A sixth is a question, not a line.
LEFT_REFUSED = {
    ("c4-heron-c3-test-2026-09-23.yaml", "find-clashes"),
    ("revit2020-scratch-round5-2026-10-18.yaml", "report-mirrored-instances"),
    ("revit2020-scratch-round5-2026-10-18.yaml", "report-areas"),
    ("revit2020-scratch-round6-2026-10-18.yaml", "report-areas"),
    ("revit2020-scratch-round7-2026-10-18.yaml", "select-unenclosed-rooms"),
}


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def named(job):
    """Every fragment slug the job file names, with where."""
    out = []
    defaults = job.get("defaults") or {}
    for slug in defaults.get("setup") or []:
        out.append((slug, "defaults.setup"))
    for number, row in enumerate(job.get("jobs") or [], 1):
        if not isinstance(row, dict):
            continue
        if row.get("fragment"):
            out.append((row["fragment"], "job %d" % number))
        for slug in row.get("setup") or []:
            out.append((slug, "job %d setup" % number))
    return out


def main():
    found, _ = HF.load_all()
    by_slug = dict((f.slug, f) for f in found.values())
    skills = SKILL.load_all()[0]
    files = sorted(glob.glob(os.path.join(JOBS, "*-model-half.yaml")))
    check(files, "there are skill job files to read (%d)" % len(files))

    print("1. every card a job file names is live")
    for path in files:
        job = yaml.safe_load(io.open(path, encoding="utf-8").read()) or {}
        bad = []
        for slug, where in named(job):
            frag = by_slug.get(slug)
            if frag is None:
                bad.append("%s (%s): no such card" % (slug, where))
            elif frag.status in RETIRED:
                bad.append("%s (%s): %s" % (slug, where, frag.status))
        check(not bad, "%s - %s" % (os.path.basename(path), "; ".join(bad) or "every card live"))

    print("2. each job serves the skill the file is for")
    for path in files:
        skill_id = os.path.basename(path)[:-len("-model-half.yaml")]
        skill = skills.get(skill_id)
        if skill is None:
            check(False, "%s names no skill Heron has" % os.path.basename(path))
            continue
        job = yaml.safe_load(io.open(path, encoding="utf-8").read()) or {}
        needs = set(skill.needs())
        stray = [row.get("fragment") for row in job.get("jobs") or []
                 if isinstance(row, dict) and row.get("fragment") in by_slug
                 and by_slug[row["fragment"]].data.get("capability") not in needs]
        check(not stray, "%s - every job is a capability %s declares%s"
              % (os.path.basename(path), skill_id, (": not %s" % stray) if stray else ""))

    print("3. each says where the composition is run")
    for path in files:
        text = io.open(path, encoding="utf-8").read()
        check("tools/run-skill.py" in text and "NOTHING HERE RUNS" not in text,
              "%s points at tools/run-skill.py" % os.path.basename(path))

    print("4. the other job files name live cards, and are arranged by live steps")
    rounds = sorted(glob.glob(os.path.join(ROOT, "tools", "jobs", "*.yaml")))
    unknown, arranged, left = [], [], set()
    for path in rounds:
        base = os.path.basename(path)
        job = yaml.safe_load(io.open(path, encoding="utf-8").read()) or {}
        for slug, where in named(job):
            if slug not in by_slug:
                unknown.append("%s %s: %s" % (base, where, slug))
        shared = (job.get("defaults") or {}).get("setup") or []
        for row in job.get("jobs") or []:
            card = by_slug.get(row.get("fragment")) if isinstance(row, dict) else None
            if card is None or card.status in RETIRED:
                continue
            setup = row["setup"] if "setup" in row else shared
            old = [s for s in setup or [] if s in by_slug and by_slug[s].status in RETIRED]
            if not old:
                continue
            if (base, row["fragment"]) in LEFT_REFUSED:
                left.add((base, row["fragment"]))
            else:
                arranged.append("%s %s: %s" % (base, row["fragment"], ", ".join(old)))
    check(rounds, "there are job files to read (%d)" % len(rounds))
    check(not unknown, "every card they name is in the library%s"
          % ("" if not unknown else " - NOT: " + "; ".join(unknown)))
    check(not arranged, "no live card's job is arranged by a retired step%s"
          % ("" if not arranged else " - %d ARE: %s" % (len(arranged), "; ".join(arranged[:6]))))
    check(left == LEFT_REFUSED, "the jobs left refused are the ones named here%s"
          % ("" if left == LEFT_REFUSED else " - no longer: %s" % sorted(LEFT_REFUSED - left)))

    print("")
    if FAILURES:
        print("%d failure(s)." % len(FAILURES))
        return 1
    print("Every job file names only cards there are, and is arranged by live ones.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
