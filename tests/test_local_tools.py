#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Local tools - D-248: a tool made or fixed in the middle of a job is used at
once, by every Heron chat on the PC, without waiting for its pull request.

    python tests/test_local_tools.py

WHAT IS PROVED HERE, ON SCRATCH FOLDERS
---------------------------------------
  1. A local copy stands in front of the main card while that card is
     exactly what it was when the copy was made - card_folder, card_path,
     the client's card_path, and load_all() all read the local copy.
  2. A NEW local tool is listed beside the main cards, after them.
  3. The moment the main card changes, the local copy steps aside by itself:
     MERGED when main's card is now the same tool, STEPPED ASIDE otherwise.
  4. A new local tool whose id a main card also holds never hides the main
     card - load_all() keeps main's and names the local one as the problem.
  5. `use` copies the card, sets it to DRAFT, stamps it, and refuses a card
     that fails the card check and a run from the main folder itself.
  6. HERON_LOCAL_TOOLS=off turns every local tool off.
  7. A test, a check or a guide generator reads none of this PC's local tools, and
     nor does what it starts; a proving tool, the readiness check and anything
     run from another folder still do (issue #2197). Asked of a small made-up
     checkout and home, with HERON_LOCAL_TOOLS not set at all.

None of it proves a chat on the owner's PC then runs the tool in Revit. The
PR says what the PC owes.
"""

import io
import json
import os
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_local_tools as LOCAL                                 # noqa: E402
import heron_fragment as FRAG                                     # noqa: E402
import heron_bridge_client as BRIDGE                              # noqa: E402

SAMPLE = "add-beam-annotations"
OTHER = "acquire-coordinates"

FAILURES = []


def set_endings(folder, ending):
    """Rewrite every file under `folder` with one kind of line ending."""
    for here, _dirs, files in os.walk(folder):
        for name in files:
            if name.startswith("."):
                continue
            full = os.path.join(here, name)
            with open(full, "rb") as fh:
                raw = fh.read().replace(b"\r\n", b"\n")
            with open(full, "wb") as fh:
                fh.write(raw.replace(b"\n", ending))


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def section(title):
    print("")
    print(title)


def status_of(folder):
    with io.open(os.path.join(folder, "fragment.yaml"), encoding="utf-8") as fh:
        for line in fh:
            if line.startswith("heron-status:"):
                return line.split(":", 1)[1].strip()
    return None


def append(path, text):
    with io.open(path, "a", encoding="utf-8", newline="") as fh:
        fh.write(text)


#: One program: where it would read local tools, then the same asked by a
#: program it starts from another folder - a chat's server, say.
ASKS = """
import os, subprocess, sys
sys.path.insert(0, os.path.join(%r, "brain"))
import heron_local_tools as LOCAL
print(LOCAL.local_root() or "none")
if len(sys.argv) > 1:
    sys.stdout.flush()
    subprocess.call([sys.executable, sys.argv[1]])
"""


def asked_from(root, home, where, chosen=None):
    """[what root/where is told, what the program it starts is told]."""
    env = dict(os.environ, HERON_DATA=home, PYTHONDONTWRITEBYTECODE="1")
    env.pop("HERON_LOCAL_TOOLS", None)
    if chosen:
        env["HERON_LOCAL_TOOLS"] = chosen
    for rel in (where, "mcp/server/serves.py"):
        path = os.path.join(root, *rel.split("/"))
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with io.open(path, "w", encoding="utf-8") as fh:
            fh.write(ASKS % root)
    done = subprocess.run([sys.executable, os.path.join(root, *where.split("/")),
                           os.path.join(root, "mcp", "server", "serves.py")],
                          env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          timeout=120)
    return done.stdout.decode("utf-8", "replace").split("\n")[:2]


def main():
    scratch = tempfile.mkdtemp(prefix="heron-local-tools-")
    old_env = os.environ.get("HERON_LOCAL_TOOLS")
    try:
        main_root = os.path.join(scratch, "main")
        work_root = os.path.join(scratch, "work")
        local = os.path.join(scratch, "local-tools")
        main_cards = os.path.join(main_root, "brain", "fragments")
        work_cards = os.path.join(work_root, "brain", "fragments")
        for cards in (main_cards, work_cards):
            os.makedirs(cards)
            for name in (SAMPLE, OTHER):
                shutil.copytree(os.path.join(ROOT, "brain", "fragments", name),
                                os.path.join(cards, name))
        os.environ["HERON_LOCAL_TOOLS"] = local
        LOCAL._main_cards = lambda checkout: (main_cards, main_root)

        section("1. A fixed tool is used at once, in front of main's card")
        fixed_cs = os.path.join(work_cards, SAMPLE, "impl", "any", "fragment.cs")
        append(fixed_cs, "\n// the fix\n")
        ok, said = LOCAL.use(SAMPLE, checkout=work_root)
        check(ok, "use() puts the fixed tool in use: %s" % said.split(" - ")[0])
        copy = os.path.join(local, SAMPLE)
        check(os.path.isfile(os.path.join(copy, LOCAL.STAMP)), "the copy is stamped")
        check(status_of(copy) == "DRAFT", "the copy is DRAFT")
        check("only while Ask to Keep is on" in said and "shown in Revit behind" not in said,
              "use() says a change is asked Keep or Discard only while Ask to Keep is on "
              "(D-249, row 5b-2324)")
        with open(os.path.join(work_cards, SAMPLE, "fragment.yaml"), "rb") as fh:
            source_crlf = b"\r\n" in fh.read()
        with open(os.path.join(copy, "fragment.yaml"), "rb") as fh:
            copy_bytes = fh.read()
        check((b"\r\n" in copy_bytes) == source_crlf and b"heron-status: DRAFT" in copy_bytes,
              "the copy's fragment.yaml keeps the source's own line endings (row 5b-2325)")
        check(status_of(os.path.join(main_cards, SAMPLE)) == "PROVEN",
              "the main folder's card is not written")
        check(LOCAL.card_folder(main_cards, SAMPLE) == copy,
              "card_folder reads the local copy for main's cards")
        check(LOCAL.card_path(main_root, SAMPLE, "impl", "any", "fragment.cs")
              == os.path.join(copy, "impl", "any", "fragment.cs"),
              "card_path sends the fixed C#")
        check(BRIDGE.card_path(main_root, SAMPLE, "fragment.yaml")
              == os.path.join(copy, "fragment.yaml"),
              "the client's card_path - what revit_change sends - reads it too")
        check(LOCAL.card_folder(main_cards, OTHER) == os.path.join(main_cards, OTHER),
              "a tool with no local copy is read from main")
        found, problems = FRAG.load_all(main_cards, checkout=main_root)
        loaded = [f for f in found.values() if os.path.basename(f.folder) == SAMPLE]
        check(loaded and os.path.normcase(loaded[0].folder) == os.path.normcase(copy),
              "load_all - the store and every lookup - reads the local copy")
        check(not problems, "and loads every card with no problem (%s)" % problems[:1])
        check(LOCAL.card_folder(work_cards, SAMPLE) == os.path.join(work_cards, SAMPLE),
              "the working copy, whose card is the newer edit, reads its own")

        section("2. A new tool is listed beside main's, after them")
        new = "zz-local-test"
        shutil.copytree(os.path.join(work_cards, OTHER), os.path.join(work_cards, new))
        yaml_path = os.path.join(work_cards, new, "fragment.yaml")
        with io.open(yaml_path, encoding="utf-8") as fh:
            text = fh.read()
        old_id = [l for l in text.splitlines() if l.startswith("id:")][0]
        text = text.replace(old_id, "id: FRG-DOC-999", 1)
        old_cap = [l for l in text.splitlines() if l.startswith("capability:")][0]
        text = text.replace(old_cap, "capability: ZZ_LOCAL_TEST", 1)
        with io.open(yaml_path, "w", encoding="utf-8", newline="") as fh:
            fh.write(text)
        ok, said = LOCAL.use(new, checkout=work_root)
        check(ok and "NEW" in said, "use() puts a new tool in use and says it is new")
        names = LOCAL.card_names(main_cards)
        check(names[-1] == new and names[:-1] == sorted([SAMPLE, OTHER]),
              "card_names: main's names first, the new one after")
        check(new in BRIDGE.card_names(main_cards), "the client lists it too")
        found, problems = FRAG.load_all(main_cards, checkout=main_root)
        check("FRG-DOC-999" in found, "load_all finds the new tool")

        section("3. Main's card changing steps the local copy aside")
        shutil.rmtree(os.path.join(main_cards, SAMPLE))
        shutil.copytree(os.path.join(work_cards, SAMPLE), os.path.join(main_cards, SAMPLE))
        state = dict((n, s) for n, s, _w, _st in LOCAL.report(main_cards))
        check(state.get(SAMPLE) == LOCAL.MERGED,
              "the fix merged (main's card is the same tool, any status): MERGED")
        check(LOCAL.card_folder(main_cards, SAMPLE) == os.path.join(main_cards, SAMPLE),
              "and main's card is read")
        # Row 5b-2325: a Windows checkout (core.autocrlf) holds the merged card
        # CRLF while the copy from a worktree is LF, or the other way round -
        # every file of it, not only fragment.yaml. Still the same tool.
        for main_end, copy_end in ((b"\r\n", b"\n"), (b"\n", b"\r\n")):
            set_endings(os.path.join(main_cards, SAMPLE), main_end)
            set_endings(os.path.join(local, SAMPLE), copy_end)
            state = dict((n, s) for n, s, _w, _st in LOCAL.report(main_cards))
            check(state.get(SAMPLE) == LOCAL.MERGED,
                  "main's card %s, the copy %s, every file: still MERGED"
                  % ("CRLF" if main_end == b"\r\n" else "LF",
                     "CRLF" if copy_end == b"\r\n" else "LF"))
        append(os.path.join(main_cards, SAMPLE, "impl", "any", "fragment.cs"),
               "\n// changed in review\n")
        state = dict((n, s) for n, s, _w, _st in LOCAL.report(main_cards))
        check(state.get(SAMPLE) == LOCAL.STEPPED_ASIDE,
              "a real change to main's card, endings apart: STEPPED ASIDE")
        append(os.path.join(main_cards, OTHER, "fragment.yaml"), "\n")
        shutil.copytree(os.path.join(main_cards, OTHER), os.path.join(local, OTHER))
        append(os.path.join(local, OTHER, "impl", "any", "fragment.cs"), "\n// a fix of its own\n")
        with io.open(os.path.join(local, OTHER, LOCAL.STAMP), "w", encoding="utf-8") as fh:
            json.dump({"based-on": "an older card"}, fh)
        state = dict((n, s) for n, s, _w, _st in LOCAL.report(main_cards))
        check(state.get(OTHER) == LOCAL.STEPPED_ASIDE,
              "main's card moved on to something else: STEPPED ASIDE, and said")
        check(LOCAL.card_folder(main_cards, OTHER) == os.path.join(main_cards, OTHER),
              "and main's card is read")
        os.remove(os.path.join(local, OTHER, LOCAL.STAMP))
        state = dict((n, s) for n, s, _w, _st in LOCAL.report(main_cards))
        check(state.get(OTHER) == LOCAL.BROKEN, "a copy with no stamp is BROKEN, never used")
        shutil.rmtree(os.path.join(local, OTHER))

        section("4. A new local tool never hides a main card with its id")
        shutil.copytree(os.path.join(work_cards, new), os.path.join(main_cards, "aa-merged-elsewhere"))
        found, problems = FRAG.load_all(main_cards, checkout=main_root)
        check(found.get("FRG-DOC-999") is not None and
              os.path.basename(found["FRG-DOC-999"].folder) == "aa-merged-elsewhere",
              "main's card keeps the id")
        check(any(new in p for p in problems), "the local one is named as the problem")
        shutil.rmtree(os.path.join(main_cards, "aa-merged-elsewhere"))

        section("5. use() refuses what it should")
        broken = "broken-card"
        os.makedirs(os.path.join(work_cards, broken))
        with io.open(os.path.join(work_cards, broken, "fragment.yaml"), "w",
                     encoding="utf-8") as fh:
            fh.write("id: FRG-DOC-998\n")
        ok, said = LOCAL.use(broken, checkout=work_root)
        check(not ok and not os.path.isdir(os.path.join(local, broken)),
              "a card that fails the card check is not put in use")
        ok, said = LOCAL.use(OTHER, checkout=main_root)
        check(not ok and "main Heron folder" in said, "nor anything run from the main folder")
        ok, said = LOCAL.remove(new)
        check(ok and new not in LOCAL.card_names(main_cards), "remove() stops a copy now")

        section("6. HERON_LOCAL_TOOLS=off turns every local tool off")
        LOCAL.use(new, checkout=work_root)
        os.environ["HERON_LOCAL_TOOLS"] = "off"
        check(LOCAL.local_root() is None and new not in LOCAL.card_names(main_cards),
              "off: no local tool is read")

        section("7. A test, a check or a generator reads this folder's cards alone")
        root, home = os.path.join(scratch, "copy"), os.path.join(scratch, "home")
        shutil.copytree(os.path.join(ROOT, "brain"), os.path.join(root, "brain"),
                        ignore=lambda _at, names: [n for n in names if not n.endswith(".py")])
        kept = os.path.join(home, LOCAL.FOLDER)

        def told(where, chosen=None):
            return [line.strip() for line in asked_from(root, home, where, chosen)]

        for where in ("tests/test_anything.py", "tools/check-anything.py",
                      "tools/generate-anything.py"):
            got = told(where)
            check(got == ["none", "none"], "%s and what it starts read no local "
                  "tool (%s)" % (where, got))
        for where in ("tools/batch-prove.py", "tools/generate-jobs.py", "tools/heron-ready.py",
                      "mcp/server/a_chat.py", "elsewhere/tests/mine.py"):
            got = told(where)
            check(got == [kept, kept], "%s reads them as a chat does (%s)" % (where, got))
        got = told("tests/test_anything.py", chosen=local)
        check(got == [local, local], "a folder asked for by name is always the one "
              "read (%s)" % got)
    finally:
        if old_env is None:
            os.environ.pop("HERON_LOCAL_TOOLS", None)
        else:
            os.environ["HERON_LOCAL_TOOLS"] = old_env
        shutil.rmtree(scratch, ignore_errors=True)

    print("")
    if FAILURES:
        print("FAIL - %d check(s) failed" % len(FAILURES))
        return 1
    print("PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
