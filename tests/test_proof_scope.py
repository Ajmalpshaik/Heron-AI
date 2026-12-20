#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a proof covers: the card's contract, the Revit release and the path it
ran on - row 5b-1153, the owner's answer on issue #914, 2026-12-03.

    python tests/test_proof_scope.py

WHAT IT HOLDS
  1. THE CONTRACT IS IN THE FINGERPRINT OF A NEW PROOF. A proof that records
     `covers: implementation and contract` reads STALE when the card's
     contract changes; an OLD proof, with no `covers:`, does not - so no
     PROVEN card drops the day this lands. A comment in the card is not a
     change.
  2. A NEW DRAFT RECORDS WHAT IT COVERS AND THE PATH IT RAN ON, from the run
     record; a record that names no path leaves `path:` out, never guessed.
  3. THE CLIENT'S RUN RECORD NAMES ITS PATH - write with --write, read without.
  4. THE RELEASE AND THE PATH ARE SAID, NEVER REFUSED. Under an answer from a
     Revit release no proof names, or on a path the proof never took, one
     sentence is added; the same release and path add nothing; a proof that
     records no path says nothing about one; and D-117's gate does not refuse.

Every fragment here is written into a temporary folder. Nothing touches the
library, and nothing here proves anything on any Revit.
"""

import io
import json
import os
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))

import heron_fragment as HF                                       # noqa: E402
import heron_validate as HV                                       # noqa: E402
import heron_bridge_client as BRIDGE                              # noqa: E402
import scratch_audit                                              # noqa: E402

scratch_audit.plant()

FAILURES = []
WAITING = []
COVERS = getattr(HF, "PROOF_COVERS_CONTRACT", "implementation and contract")


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


CARD = """heron-agent: HERON-REVIT-LVL-027
heron-step: 15
heron-status: PROVEN
heron-since: 0.1.0
heron-layer: brain

id: FRG-TST-SCP
semantic-identity: "a sample used only by the proof scope tests"
kind: filter
domain: revit.levels
capability: SAMPLE_SCOPE_CAPABILITY
version: 1
source: OFFICIAL
risk: READ

purpose: >
  A sample.

contract:
  needs:
    - name: doc
      type: Document
    - name: limit
      type: int
      source: request
      default: %(default)s
  provides:
    - name: elements
      type: IList<Element>
      role: result

proof:
  date: '2026-09-10'
  by: A Person
  model: a test model (100 elements), Revit 2024, session 1
  positive_case: returned elements 5 on a selection of five walls
  negative_case: returned elements 0 on a selection holding no walls at all
  second_route: NOT ESTABLISHED - no second route was run
%(extra)s  fingerprint: "%(fingerprint)s"

revit: ["2020", "2021", "2022", "2023", "2024", "2025", "2026", "2027"]
runtime: [net472, net48, net8.0-windows, net10.0-windows]
tests: tests/
# %(comment)s

utterances:
  - sample this
"""


def write_card(folder, covers=False, path=None, default="10", comment="a note"):
    impl = os.path.join(folder, "impl", "any")
    if not os.path.isdir(impl):
        os.makedirs(impl)
        with io.open(os.path.join(impl, "fragment.cs"), "w", encoding="utf-8") as fh:
            fh.write(u"// the sample's code\n")
    extra = ""
    if covers:
        extra += "  covers: %s\n" % COVERS
    if path:
        extra += "  path: %s\n" % path
    card = os.path.join(folder, "fragment.yaml")

    def render(fingerprint):
        return CARD % {"default": default, "extra": extra,
                       "fingerprint": fingerprint, "comment": comment}

    with io.open(card, "w", encoding="utf-8") as fh:
        fh.write(render("pending"))
    frag = HF.load(folder)
    method = getattr(frag, "fingerprint")
    try:
        fingerprint = method(COVERS) if covers else method()
    except TypeError:
        fingerprint = method()
    with io.open(card, "w", encoding="utf-8") as fh:
        fh.write(render(fingerprint))
    return HF.load(folder)


def rewrite(frag, **changes):
    """The same card with its contract default or a comment changed and
    its recorded fingerprint KEPT, as an edit after the proof would."""
    path = os.path.join(frag.folder, "fragment.yaml")
    text = io.open(path, encoding="utf-8").read()
    for old, new in changes.items():
        text = text.replace(old, new)
    io.open(path, "w", encoding="utf-8").write(text)
    return HF.load(frag.folder)


def test_contract_in_fingerprint():
    print("1. The contract is in the fingerprint of a new proof, and of no old one")
    top = tempfile.mkdtemp(prefix="heron-scope-")
    try:
        new = write_card(os.path.join(top, "new"), covers=True)
        old = write_card(os.path.join(top, "old"))
        check(not new.proof_is_stale() and not old.proof_is_stale(),
              "control: both proofs read current as signed")
        new2 = rewrite(new, **{"default: 10": "default: 99"})
        old2 = rewrite(old, **{"default: 10": "default: 99"})
        check(new2.proof_is_stale(),
              "a NEW proof reads STALE when the card's contract default changes")
        check(not old2.proof_is_stale(),
              "an OLD proof (no covers:) does not - no PROVEN card drops today")
        new3 = rewrite(new2, **{"default: 99": "default: 10", "a note": "another note"})
        check(not new3.proof_is_stale(),
              "a comment changed and the contract put back is not a change")
    finally:
        shutil.rmtree(top, ignore_errors=True)


def test_draft_records_scope():
    print("2. A new draft records what it covers and the path it ran on")
    top = tempfile.mkdtemp(prefix="heron-scope-")
    try:
        frag = write_card(os.path.join(top, "sample"))
        record = {"run_record": "x.json", "fragment": "sample", "date": "2026-12-03",
                  "model": "a test model (100 elements), Revit 2024, session 9",
                  "path": "write",
                  "phases": [
                      {"phase": "positive", "ok": True, "provides": {"elements": 5},
                       "document": "a test model"},
                      {"phase": "negative", "ok": True, "provides": {"elements": 0},
                       "document": "a test model"}]}
        draft = (HV.draft_from_record(frag, record) or {}).get("proof-draft") or {}
        check(draft.get("covers") == COVERS,
              "it covers the implementation and the contract: %r" % draft.get("covers"))
        check(draft.get("path") == "write", "it names the path from the record")
        try:
            want = frag.fingerprint(COVERS)
        except TypeError:
            want = None
        check(draft.get("fingerprint") == want and want != frag.fingerprint(),
              "its fingerprint takes the contract in")
        record.pop("path")
        again = (HV.draft_from_record(frag, record) or {}).get("proof-draft") or {}
        check("path" not in (again or {}),
              "a record that names no path leaves path: out - never guessed")
    finally:
        shutil.rmtree(top, ignore_errors=True)


def test_client_record_names_path():
    print("3. The client's run record names its path")
    source = io.open(BRIDGE.__file__, encoding="utf-8").read()
    check('"path": "write" if writing else "read"' in source,
          "the run record says write with --write and read without")


def test_said_never_refused():
    print("4. The release and the path are said, never refused")
    try:
        import heron_brain as BRAIN
    except Exception as exc:                                # noqa: BLE001
        WAITING.append("heron_brain could not be imported here: %s" % exc)
        print("  NOT RUN  heron_brain could not be imported: %s" % exc)
        return
    line_of = getattr(BRAIN, "proof_scope_line", None)
    check(line_of is not None, "the brain has the line for a proof's release and path")
    if line_of is None:
        return
    top = tempfile.mkdtemp(prefix="heron-scope-")
    real_root = BRAIN.ROOT
    try:
        base = os.path.join(top, "brain", "fragments")
        write_card(os.path.join(base, "read-proved"), covers=True, path="read")
        write_card(os.path.join(base, "no-path"), covers=True)
        BRAIN.ROOT = top
        said = {
            "other release": line_of("SAMPLE", "read-proved", {"revit_release": "2020"}, "read"),
            "same": line_of("SAMPLE", "read-proved", {"revit_release": "2024"}, "read"),
            "other path": line_of("SAMPLE", "read-proved", {"revit_release": "2024"}, "write"),
            "no path recorded": line_of("SAMPLE", "no-path", {"revit_release": "2024"}, "write"),
            "release unknown": line_of("SAMPLE", "read-proved", {}, "read"),
        }
        found = BRAIN.proof_status("read-proved")
    finally:
        BRAIN.ROOT = real_root
        shutil.rmtree(top, ignore_errors=True)
    check("Revit 2024" in said["other release"] and "Revit 2020" in said["other release"],
          "a release no proof names is said, naming both: %s" % said["other release"])
    check(said["same"] == "", "the release and path it was proved on add nothing")
    check("write path" in said["other path"] and "read path" in said["other path"],
          "a path the proof never took is said: %s" % said["other path"])
    check(said["no path recorded"] == "",
          "a proof that records no path says nothing about one")
    check(said["release unknown"] == "",
          "a session that cannot say its release adds nothing")
    check(found and BRIDGE.unproven_refusal("SAMPLE", found) is None
          and getattr(BRIDGE, "keep_mode", lambda f: None)(found) == "true",
          "and it keeps unasked - neither refused nor sent behind Revit's box (D-246)")


def main():
    for test in (test_contract_in_fingerprint, test_draft_records_scope,
                 test_client_record_names_path, test_said_never_refused):
        try:
            test()
        except Exception as exc:                            # noqa: BLE001
            check(False, "%s could not run: %s: %s"
                  % (test.__name__, type(exc).__name__, exc))
        print("")
    if FAILURES:
        print("%d failure(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    if WAITING:
        print("COULD NOT RUN IN FULL - nothing failed, and this is not a pass:")
        for why in WAITING:
            print("  - %s" % why)
        return 3
    print("A new proof covers its contract; a release or path it never ran on "
          "is said, never refused.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
