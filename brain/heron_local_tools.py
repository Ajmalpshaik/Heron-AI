# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-FRG-CRE-007
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
Local tools - a tool made or fixed in the middle of a job is used AT ONCE, by
every Heron chat on this PC, without waiting for its pull request (D-248).

    python brain/heron_local_tools.py                 what is in use, what stepped aside
    python brain/heron_local_tools.py use <folder>    put this checkout's card in use now
    python brain/heron_local_tools.py remove <folder> stop using the local copy

WHY THIS EXISTS
---------------
D-246 let an unproven tool run in a chat (D-249: as a proven one does). But a new or
fixed tool is written in a working copy of its own (D-189), and the modeller's
chat reads the MAIN Heron folder's cards, so it could not see the tool until
the pull request merged and the folder was brought up to date. The owner,
2026-12-20: "I don't want to wait for anything."

HOW IT WORKS
------------
`use` copies one card folder - fragment.yaml, impl/, tests/ - into
<Heron data>\\local-tools\\<folder>, sets its status to DRAFT (it is unproven,
and D-249 runs it as any tool, behind the same padlocks), and stamps it with a
fingerprint of the card it stands in front of in the main checkout - or "none"
for a card main has not got.

Everything that reads a card asks `card_folder()` here, and gets the local copy
while main's card is still EXACTLY what it was when the copy was made. The
moment main's card changes - the pull request merging, or anything else - the
local copy steps aside by itself and main's card is used. Nothing is deleted
and nobody has to remember to clean up; `remove` is there for a copy that
should stop now.

A TEST, A CHECK OR A GENERATOR NEVER READS THEM (issue #2197). What it says is
about this folder's cards, and a tool one PC has in use turned suites red and
was written into the generated guide. So a program in tests/ or tools/ gets
none once this module is loaded in it, and nor does anything it starts after
that - but for the few in AS_A_CHAT. A suite that starts a Heron program and
never loads this itself gets the same from tests/support/scratch_audit.plant().

THE LOCAL FOLDER IS DATA, OUTSIDE GIT. The main Heron folder is never written
(D-189), so its `pull --ff-only` (D-213) is never stopped by a local tool.
HERON_LOCAL_TOOLS overrides where it is - which the tests use. With no Heron
data folder at all (a machine with no profile), there are no local tools.
"""

import datetime
import hashlib
import io
import json
import os
import shutil
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

#: The file in a local copy that says what it stands in front of.
STAMP = ".heron-local.json"
#: The fingerprint written for a card the main checkout has not got.
NONE = "none"
#: The folder under the Heron data home.
FOLDER = "local-tools"

IN_USE = "in use"
MERGED = "merged"
STEPPED_ASIDE = "stepped aside"
BROKEN = "broken"
#: HERON_LOCAL_TOOLS set to this turns local tools off - for a gate that must
#: see the checkout's cards and nothing else.
OFF = "off"
#: The programs in tools/ that do read local tools: they run a card in Revit,
#: or say what a chat on this PC gets, so they must read what a chat reads.
#: generate-jobs.py writes the job batch-prove.py then runs on the same PC, so
#: the input names it writes must be those of the card that will run.
AS_A_CHAT = ("batch-prove.py", "generate-jobs.py", "heron-ready.py", "prove-agent.py",
             "prove-skill.py", "prove-tracking.py", "run-skill.py")


def reads_checkout_alone(program, root=ROOT):
    """True when `program`, the file Python was started with, is one of this
    checkout's tests or tools that must see its cards and nothing else."""
    if not program:
        return False
    folder, name = os.path.split(os.path.realpath(program))
    top = os.path.realpath(root)
    here = [os.path.normcase(os.path.join(top, one)) for one in ("tests", "tools")]
    return os.path.normcase(folder) in here and name.lower() not in AS_A_CHAT


# SAID IN THE ENVIRONMENT, ONCE, so a server or a tool that program starts reads
# the same cards it does. HERON_LOCAL_TOOLS already set is left as it is.
if (not (os.environ.get("HERON_LOCAL_TOOLS") or "").strip()
        and reads_checkout_alone(getattr(sys.modules.get("__main__"), "__file__", None))):
    os.environ["HERON_LOCAL_TOOLS"] = OFF


def _brain_on_path():
    """This module's own folder on sys.path, for the brain modules it asks."""
    here = os.path.join(ROOT, "brain")
    if here not in sys.path:
        sys.path.insert(0, here)


def local_root(environ=None):
    """The local tools folder, or None where there is nowhere to keep one."""
    env = os.environ if environ is None else environ
    chosen = (env.get("HERON_LOCAL_TOOLS") or "").strip()
    if chosen.lower() == OFF:
        return None
    if chosen:
        return chosen
    _brain_on_path()
    import heron_paths as PATHS
    home = PATHS.data_home(environ=env)
    return os.path.join(home, FOLDER) if home else None


def fingerprint(folder, status_blind=False):
    """One hash over every file of a card folder, or NONE when there is none.

    Paths are relative and written with "/", so the same card hashes the same
    on every machine; the stamp file and anything hidden are left out.
    `status_blind` reads fragment.yaml's top-level status line as if it were
    absent, and every file's CRLF as LF - how a local copy, always DRAFT, is
    told from its merged card, whatever line endings each checkout holds.
    """
    if not folder or not os.path.isfile(os.path.join(folder, "fragment.yaml")):
        return NONE
    digest = hashlib.sha256()
    entries = []
    for here, dirs, files in os.walk(folder):
        dirs[:] = sorted(d for d in dirs if not d.startswith(".") and d != "__pycache__")
        for name in files:
            if name.startswith("."):
                continue
            full = os.path.join(here, name)
            entries.append((os.path.relpath(full, folder).replace(os.sep, "/"), full))
    for rel, full in sorted(entries):
        digest.update(rel.encode("utf-8") + b"\0")
        with open(full, "rb") as handle:
            raw = handle.read()
        if status_blind:
            # LINE-ENDING BLIND (row 5b-2325): a Windows checkout with
            # core.autocrlf holds a merged card CRLF while the copy made from a
            # worktree is LF - the same tool, which must still read as merged.
            raw = raw.replace(b"\r\n", b"\n")
            if rel == "fragment.yaml":
                raw = b"".join(line for line in raw.splitlines(True)
                               if not line.startswith(b"heron-status:"))
        digest.update(raw)
        digest.update(b"\0")
    return digest.hexdigest()


def _stamp(local):
    """The stamp of one local copy as a dict, or None when it cannot be read."""
    try:
        with io.open(os.path.join(local, STAMP), encoding="utf-8") as handle:
            data = json.load(handle)
        return data if isinstance(data, dict) and data.get("based-on") else None
    except (IOError, OSError, ValueError):
        return None


def _state(cards, name, base=None):
    """(state, local folder or None, why) for one name in the local folder."""
    base = base or local_root()
    local = os.path.join(base, name) if base else None
    if not local or not os.path.isfile(os.path.join(local, "fragment.yaml")):
        return None, None, "no local copy"
    stamp = _stamp(local)
    if stamp is None:
        return BROKEN, local, "its %s is missing or unreadable" % STAMP
    main_card = os.path.join(cards, name) if cards else None
    now = fingerprint(main_card)
    if now == stamp.get("based-on"):
        return (IN_USE, local,
                "new - the main Heron folder has no such tool yet" if now == NONE else
                "in front of the main Heron folder's card until that card changes")
    if now != NONE and fingerprint(main_card, True) == fingerprint(local, True):
        return MERGED, local, "merged - the main Heron folder's card is this one now"
    return (STEPPED_ASIDE, local,
            "NOT USED - the main Heron folder's card changed after this copy was made, "
            "and is not this copy. Put it back with `use`, or make its pull request")


def card_folder(cards, name):
    """The folder a card is read from: the local copy while it is in use, else
    `cards`/`name`. `cards` is a checkout's brain/fragments folder."""
    try:
        state, local, _why = _state(cards, name)
    except (IOError, OSError):
        state, local = None, None
    if state == IN_USE:
        return local
    return os.path.join(cards, name)


def card_path(root, name, *rest):
    """A path inside one card, given a CHECKOUT root - the shape
    `os.path.join(root, "brain", "fragments", name, ...)` had everywhere."""
    return os.path.join(card_folder(os.path.join(root, "brain", "fragments"), name), *rest)


def in_use(cards):
    """{name: local folder} for every local copy in use in front of `cards`."""
    base = local_root()
    found = {}
    if not base or not os.path.isdir(base):
        return found
    for name in sorted(os.listdir(base)):
        if name.startswith("."):
            continue                    # a copy still being made by use()
        try:
            state, local, _why = _state(cards, name, base)
        except (IOError, OSError):
            continue
        if state == IN_USE:
            found[name] = local
    return found


def card_names(cards):
    """Every card folder name `cards` holds, then every local NEW card in use.

    THE CHECKOUT'S OWN NAMES COME FIRST, so where a new local card took an id
    a merged card also took, load_all() keeps the checkout's card and names
    the local one as the problem - a local tool never hides one of Heron's.
    """
    own = []
    if cards and os.path.isdir(cards):
        own = sorted(n for n in os.listdir(cards)
                     if os.path.isdir(os.path.join(cards, n)))
    seen = set(own)
    return own + [n for n in sorted(in_use(cards)) if n not in seen]


def report(cards):
    """[(name, state, why, stamp)] for every local copy, for a person to read."""
    base = local_root()
    rows = []
    if not base or not os.path.isdir(base):
        return rows
    for name in sorted(os.listdir(base)):
        if name.startswith(".") or not os.path.isdir(os.path.join(base, name)):
            continue
        state, local, why = _state(cards, name, base)
        if state:
            rows.append((name, state, why, _stamp(local) or {}))
    return rows


def _main_cards(checkout):
    """The MAIN checkout's cards folder - the one the modeller's chat reads."""
    _brain_on_path()
    import heron_scope as SCOPE
    main = SCOPE.main_checkout(checkout) or checkout
    return os.path.join(main, "brain", "fragments"), main


def _as_draft(path):
    """Rewrite a copied fragment.yaml's top-level status line to DRAFT,
    keeping the file's own line endings."""
    with io.open(path, encoding="utf-8", newline="") as handle:
        lines = handle.read().splitlines(True)
    for at, line in enumerate(lines):
        if line.startswith("heron-status:"):
            ending = line[len(line.rstrip("\r\n")):] or "\n"
            lines[at] = "heron-status: DRAFT" + ending
            break
    with io.open(path, "w", encoding="utf-8", newline="") as handle:
        handle.write("".join(lines))


def use(name, checkout=None):
    """Put this checkout's card `name` in use now. Returns (ok, sentence).

    THE COPY IS CHECKED, NOT THE SOURCE. A fixed tool that was PROVEN still
    carries the proof of the code it had, which fails the card check against
    the new code - the copy is DRAFT, which is what it is, and that is what
    is checked. It is built beside the folder and moved into place only once
    it passes, so a failed `use` leaves the copy in use before it untouched.
    """
    checkout = checkout or ROOT
    source = os.path.join(checkout, "brain", "fragments", name)
    if not os.path.isfile(os.path.join(source, "fragment.yaml")):
        return False, "There is no card '%s' in %s, so nothing was put in use." % (name, checkout)
    base = local_root()
    if not base:
        return False, ("This machine has no Heron data folder (no HERON_DATA, no Windows "
                       "profile), so there is nowhere to keep a local tool.")
    main_cards, main = _main_cards(checkout)
    if os.path.normcase(os.path.realpath(main_cards)) == \
            os.path.normcase(os.path.realpath(os.path.join(checkout, "brain", "fragments"))):
        return False, ("This IS the main Heron folder, which already reads its own cards. "
                       "Run this from the working copy the tool was made in.")
    _brain_on_path()
    import heron_fragment as FRAG
    os.makedirs(base, exist_ok=True)
    # Built under a dot-folder no listing reads, in a folder of the card's own
    # name - the card check asks that the folder IS the capability.
    staging = os.path.join(base, ".making", name)
    if os.path.isdir(staging):
        shutil.rmtree(staging)
    shutil.copytree(source, staging, ignore=shutil.ignore_patterns(".*", "__pycache__"))
    _as_draft(os.path.join(staging, "fragment.yaml"))
    try:
        problems = FRAG.validate(FRAG.load(staging, root=checkout))
    except ValueError as exc:
        problems = [str(exc)]
    if problems:
        shutil.rmtree(staging, ignore_errors=True)
        return False, ("'%s' does not pass the card check, so nothing was put in use:\n  %s"
                       % (name, "\n  ".join(problems[:10])))
    based_on = fingerprint(os.path.join(main_cards, name))
    with io.open(os.path.join(staging, STAMP), "w", encoding="utf-8") as handle:
        json.dump({"based-on": based_on,
                   "made": datetime.datetime.now().isoformat(timespec="seconds"),
                   "from": os.path.abspath(checkout),
                   "main": os.path.abspath(main)}, handle, indent=2)
    target = os.path.join(base, name)
    try:
        if os.path.isdir(target):
            shutil.rmtree(target)
        os.rename(staging, target)
    except OSError as exc:
        # A Windows lock - a chat reading the copy in use at this moment.
        return False, ("'%s' passed the card check but could not be put in place (%s). "
                       "Nothing else changed; run `use` again." % (name, exc))
    return True, ("'%s' is in use now in every Heron chat on this PC, as DRAFT. Its changes "
                  "are kept as any tool's are: Revit asks Keep or Discard only while Ask to "
                  "Keep is on in Heron's Settings (D-249). %s It stays until the "
                  "main Heron folder's card changes - its pull request merging - and then "
                  "steps aside by itself." % (name, "It is NEW - main has no such tool yet."
                                              if based_on == NONE else
                                              "It stands in front of main's card."))


def remove(name):
    """Stop using a local copy now. Returns (ok, sentence)."""
    base = local_root()
    target = os.path.join(base, name) if base else None
    if not target or not os.path.isdir(target):
        return False, "There is no local copy of '%s'." % name
    try:
        shutil.rmtree(target)
    except OSError as exc:
        return False, ("The local copy of '%s' could not be removed (%s); run `remove` again."
                       % (name, exc))
    return True, "The local copy of '%s' is gone; the main card is used." % name


def main(argv):
    if argv[:1] == ["use"] and len(argv) == 2:
        ok, said = use(argv[1])
    elif argv[:1] == ["remove"] and len(argv) == 2:
        ok, said = remove(argv[1])
    elif not argv:
        cards = _main_cards(ROOT)[0]
        rows = report(cards)
        print("Local tools in %s" % (local_root() or "(none - no Heron data folder)"))
        for name, state, why, stamp in rows:
            print("  %-40s %-14s %s%s" % (name, state, why,
                                          (" - made %s" % stamp["made"]) if stamp.get("made") else ""))
        if not rows:
            print("  none")
        return 0
    else:
        print(__doc__.strip().splitlines()[0])
        print("usage: heron_local_tools.py [use <folder> | remove <folder>]")
        return 2
    print(said)
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
