#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The Fragment Validation Agent, checked without Revit and without a bridge.

    python tests/test_validate_agent.py

WHAT THESE ACTUALLY TEST, AND IT IS THE POINT OF THE SPLIT. Running fragments
against a model is the client's job and needs Windows, Revit and a lease. JUDGING
what came back is this agent's job, and every one of those judgements is
testable on a machine with no Revit on it - which is where it was written.

The four that matter most are the four refusals. A safety rule nobody tested is
a comment.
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

import heron_fragment as HF                                       # noqa: E402
import heron_validate as HV                                       # noqa: E402

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


# ---------------------------------------------------------------------------

SAMPLE = """heron-agent: HERON-REVIT-LVL-027
heron-step: 15
heron-status: DRAFT
heron-since: 0.1.0
heron-layer: brain

id: FRG-TST-001
semantic-identity: "a sample used only by the tests"
kind: filter
domain: revit.levels
capability: SAMPLE_CAPABILITY
version: 1
source: OFFICIAL
risk: READ

purpose: >
  A sample.

contract:
  needs:
    - name: doc
      type: Document
  provides:
    - name: elements
      type: IList<Element>

revit: ["2020", "2021", "2022", "2023", "2024", "2025", "2026", "2027"]
runtime: [net472, net48, net8.0-windows, net10.0-windows]
tests: tests/

# ROUTING - this comment is load-bearing and must survive every write.
#
#   "sample this"  -> here
#   "not this"     -> somewhere else

utterances:
  - sample this
"""


def write_run_record(workspace, slug, positive=None, negative=None):
    """The structured evidence `accept` re-reads, beside the draft it describes.

    A draft is prose for a person. The record is the numbers the fragment
    actually returned, and it is what decides whether the positive found
    anything and the negative found nothing - the two questions a signature
    is worth nothing without.
    """
    runs = os.path.join(workspace, "drafts", "runs")
    if not os.path.isdir(runs):
        os.makedirs(runs)
    phases = []
    if positive is not None:
        phases.append({"phase": "positive", "provides": positive})
    if negative is not None:
        phases.append({"phase": "negative", "provides": negative})
    path = os.path.join(runs, slug + ".json")
    with io.open(path, "w", encoding="utf-8") as fh:
        fh.write(json.dumps({"fragment": slug, "phases": phases},
                            indent=1, ensure_ascii=False))
    return path


def make_fragment(folder, text=SAMPLE, source="// nothing\n"):
    os.makedirs(os.path.join(folder, "impl", "any"))
    with io.open(os.path.join(folder, "fragment.yaml"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(folder, "impl", "any", "fragment.cs"), "w",
                 encoding="utf-8") as fh:
        fh.write(source)
    return HF.load(folder)


def test_reachability():
    print("What can be reached, and what honestly cannot")
    library = HV.load_library()
    table = HV.providers(library)

    routes = {}
    for frag in library:
        route, _ = HV.route_for(frag, table)
        routes[route] = routes.get(route, 0) + 1

    check(sum(routes.values()) == len(library),
          "every fragment gets exactly one route")
    check(routes.get(HV.WRITE_PATH, 0) > 0,
          "fragments that can change the model are routed out of scope")
    check(routes.get(HV.NEEDS_VALUES, 0) > 0,
          "fragments waiting on a value from the request are named, not run")

    # The two shapes the whole plan rests on, checked against real fragments
    # rather than against the counts.
    levels = [f for f in library if f.slug == "list-levels"][0]
    check(HV.route_for(levels, table)[0] in (HV.STANDALONE, HV.PROVED, HV.RE_PROVE),
          "list-levels needs nothing but the document")

    counters = [f for f in library if f.slug == "count-elements"]
    if counters:
        route, _ = HV.route_for(counters[0], table)
        # PROVED and RE_PROVE are accepted for the same reason list-levels
        # accepts them above: `route_for` answers "what is worth doing to this
        # fragment NEXT", and a fragment carrying a proof is answered PROVED
        # before its inputs are ever considered. Asserting FROM_SELECTION here
        # was really asserting that count-elements is still unproven, which
        # stopped being true on 2026-09-07 (D-53) and turned a passing suite
        # red on somebody else's good news.
        check(route in (HV.FROM_SELECTION, HV.PROVED, HV.RE_PROVE),
              "count-elements takes one set of elements, so a selection can "
              "feed it - unless it is already proved")


def test_plan_is_ordered_and_honest():
    print("The plan")
    library = HV.load_library()
    entries = HV.build_plan(library)
    check(entries, "the plan is not empty")

    positions = [HV.PRIORITY.index(e["route"]) for e in entries]
    check(positions == sorted(positions), "entries come out in priority order")

    check(all(e["negative_case"] for e in entries),
          "every entry says how its negative case would be arranged")
    check(not any(e["route"] in (HV.WRITE_PATH, HV.PROVED) for e in entries),
          "nothing that writes, and nothing already proven, is scheduled")


def test_a_retired_card_is_not_worth_running():
    # ROW 5B-2183. The plan listed DEPRECATED cards among the ones "worth
    # running now" - more than half of them - though nothing offers a retired
    # card and batch-prove refuses one. Built here from a sample, so the check
    # does not wait on the library still holding a retired card.
    print("A retired card is left out of the plan")
    workspace = tempfile.mkdtemp()
    try:
        live = make_fragment(os.path.join(workspace, "live"))
        retired = []
        for status in ("DEPRECATED", "ARCHIVED"):
            text = SAMPLE.replace("heron-status: DRAFT", "heron-status: " + status)
            text = text.replace("FRG-TST-001", "FRG-TST-%03d" % (2 + len(retired)))
            retired.append(make_fragment(
                os.path.join(workspace, status.lower()), text=text))
        check([f.status for f in retired] == ["DEPRECATED", "ARCHIVED"],
              "the samples really are retired")
        library = [live] + retired
        slugs = [e["slug"] for e in HV.build_plan(library)]
        check(slugs == [live.slug],
              "the plan lists the live card and no retired one: %s" % slugs)
        every = HV.build_plan(library, include_all=True)
        marked = [e for e in every if e["status"] in ("DEPRECATED", "ARCHIVED")]
        check(len(marked) == len(retired),
              "`plan --all` still lists each retired card")
        check(all(e["note"].startswith("retired (") for e in marked),
              "and says it is retired")
    finally:
        shutil.rmtree(workspace, ignore_errors=True)

    library = HV.load_library()
    check(not [e for e in HV.build_plan(library)
               if e["status"] in ("DEPRECATED", "ARCHIVED")],
          "the real plan holds no retired card")


def test_a_draft_never_signs_itself():
    print("A draft is evidence, not a signature")
    workspace = tempfile.mkdtemp()
    try:
        frag = make_fragment(os.path.join(workspace, "sample"))
        record = {
            "run_record": "test",
            "date": "2026-09-06",
            "model": "a test model",
            "phases": [
                {"phase": "positive", "ok": True, "provides": {"count": 5}},
                {"phase": "negative", "ok": True, "provides": {"count": 0}},
            ],
        }
        draft = HV.draft_from_record(frag, record)

        check(draft["proof-draft"]["by"] == "",
              "the drafted proof is UNSIGNED - `by` is empty on purpose")
        check(HF.PROOF_REQUIRED and "by" in HF.PROOF_REQUIRED,
              "and `by` is one of the fields heron_fragment requires")
        check("5" in draft["proof-draft"]["positive_case"],
              "the positive case quotes what actually came back")
        check("0" in draft["proof-draft"]["negative_case"],
              "the negative case quotes what actually came back")
        check(HV.NOT_ESTABLISHED in draft["proof-draft"]["second_route"],
              "a second route that was not run is NOT ESTABLISHED, never invented")
        check(any("second route" in g for g in draft["gaps"]),
              "and the gap is listed for a person to see")
    finally:
        shutil.rmtree(workspace)


def test_a_negative_case_that_is_not_empty_is_a_finding():
    print("A negative case that comes back full")
    workspace = tempfile.mkdtemp()
    try:
        frag = make_fragment(os.path.join(workspace, "sample"))
        record = {
            "date": "2026-09-06", "model": "m",
            "phases": [
                {"phase": "positive", "ok": True, "provides": {"count": 5}},
                # The defect D-30 exists for: it should have returned nothing.
                {"phase": "negative", "ok": True, "provides": {"count": 5}},
            ],
        }
        draft = HV.draft_from_record(frag, record)
        check("WARNING" in draft["proof-draft"]["negative_case"],
              "a negative case returning content is flagged in the draft itself")
        check(any("returned content" in g for g in draft["gaps"]),
              "and recorded as a gap rather than read as a pass")

        # The conservative reading: an unrecognised shape must NOT read as empty.
        check(not HV.looks_empty({"provides": {"names": ["a"]}}),
              "a non-empty list does not read as empty")
        check(HV.looks_empty({"provides": {"count": 0, "found": []}}),
              "zeros and empty lists do read as empty")
        check(not HV.looks_empty({"provides": {}}),
              "a phase that recorded nothing does not count as an empty answer")
    finally:
        shutil.rmtree(workspace)


def test_a_missing_phase_is_never_filled_in():
    print("A run that did not happen")
    workspace = tempfile.mkdtemp()
    try:
        frag = make_fragment(os.path.join(workspace, "sample"))
        draft = HV.draft_from_record(frag, {"date": "d", "model": "m", "phases": []})
        for leg in ("positive_case", "negative_case", "second_route"):
            check(HV.NOT_ESTABLISHED in draft["proof-draft"][leg],
                  "%s says NOT ESTABLISHED when nothing ran" % leg)
        check(len(draft["gaps"]) == 3, "all three gaps are reported")
    finally:
        shutil.rmtree(workspace)


def test_the_write_refusals():
    print("The refusals")
    workspace = tempfile.mkdtemp()
    try:
        # 1. A draft may not be written into the fragment library.
        original = HV.DRAFTS_DIR
        HV.DRAFTS_DIR = os.path.join(HV.ROOT, "brain", "fragments", "sneaky")
        refused = False
        try:
            HV.write_draft("sneaky", {})
        except ValueError:
            refused = True
        finally:
            HV.DRAFTS_DIR = original
        check(refused, "writing a draft inside brain/fragments/ is refused")
        check(not os.path.exists(os.path.join(HV.ROOT, "brain", "fragments", "sneaky")),
              "and nothing was created there")

        # 2. accept needs a person's name.
        code, message = HV.accept("anything", "")
        check(code != 0 and "name" in message, "accept without a name is refused")

        # 3. An incomplete draft cannot be accepted.
        frag = make_fragment(os.path.join(workspace, "sample"))
        HV.DRAFTS_DIR = os.path.join(workspace, "drafts")
        try:
            HV.write_draft("sample", {"fragment": "sample", "proof-draft": {
                "date": "2026-09-06", "by": "", "model": "m",
                "positive_case": "it returned 5",
                "negative_case": "",          # the leg D-30 exists for
                "second_route": "none",
                "fingerprint": frag.fingerprint()}})
            code, message = HV.accept("sample", "A Person", library=[frag])
            check(code != 0 and "negative_case" in message,
                  "a draft missing its negative case cannot be accepted")
        finally:
            HV.DRAFTS_DIR = original
    finally:
        shutil.rmtree(workspace)


def test_accept_records_a_proof_and_leaves_the_status_alone():
    print("What accept does, and what it must never do")
    workspace = tempfile.mkdtemp()
    original = HV.DRAFTS_DIR
    try:
        folder = os.path.join(workspace, "sample")
        frag = make_fragment(folder)
        HV.DRAFTS_DIR = os.path.join(workspace, "drafts")

        HV.write_draft("sample", {"fragment": "sample", "proof-draft": {
            "date": "2026-09-06", "by": "", "model": "a test model",
            "positive_case": "returned count 5",
            "negative_case": "returned count 0 on an empty selection",
            "second_route": "count_elements agreed",
            "fingerprint": frag.fingerprint()}})

        # THE RUN RECORD, because accept now RE-READS the evidence rather than
        # trusting the draft's prose. The sentences above are written for a
        # person; the numbers below are what can be judged, and a draft whose
        # numbers cannot be found is refused.
        #
        # Added 2026-09-12 with that check. It is the fixture that changed, not
        # the claim: "a complete draft is accepted" now means a draft whose
        # evidence still says something, which is what it always should have.
        write_run_record(workspace, "sample",
                         positive={"elements": 5},
                         negative={"elements": 0})

        code, message = HV.accept("sample", "A Person", library=[frag])
        check(code == 0, "a complete draft is accepted: %s" % message)

        after = HF.load(folder)
        check(after.status == "DRAFT",
              "THE STATUS IS UNTOUCHED - accept never promotes")
        check(after.proof is not None, "the proof is recorded")
        check(after.proof.get("by") == "A Person",
              "signed by the person who typed their name, not by the agent")
        check(not HF.proof_problems(after),
              "and the recorded proof satisfies heron_fragment's own rules")

        text = io.open(os.path.join(folder, "fragment.yaml"),
                       encoding="utf-8").read()
        check("# ROUTING - this comment is load-bearing" in text,
              "THE ROUTING COMMENTS SURVIVED - the write is surgical, not a dump")
        check('"not this"' in text, "every routing line survived, not just the header")
        check("utterances:" in text and "sample this" in text,
              "and nothing after the proof was lost")

        check(not os.path.exists(HV.draft_path("sample")),
              "the draft is removed once accepted, so one fact has one home again")
    finally:
        HV.DRAFTS_DIR = original
        shutil.rmtree(workspace)


def test_a_card_that_no_longer_reads_is_put_back():
    print("accept puts the card back when it cannot be read with the proof in")

    # Row 5b-2348. The other writer, _write_into_proof, already did.
    workspace = tempfile.mkdtemp()
    drafts, load = HV.DRAFTS_DIR, HF.load
    try:
        folder = os.path.join(workspace, "sample")
        frag = make_fragment(folder)
        path = os.path.join(folder, "fragment.yaml")
        before = io.open(path, "rb").read()
        HV.DRAFTS_DIR = os.path.join(workspace, "drafts")
        HV.write_draft("sample", {"fragment": "sample", "proof-draft": {
            "date": "2026-12-26", "by": "", "model": "a test model",
            "positive_case": "returned count 5",
            "negative_case": "returned count 0 on an empty selection",
            "second_route": "count_elements agreed",
            "fingerprint": frag.fingerprint()}})
        write_run_record(workspace, "sample", positive={"elements": 5},
                         negative={"elements": 0})

        def unreadable(where, *args, **kwargs):
            if io.open(path, "rb").read() != before:
                raise ValueError("planted: the card does not read")
            return load(where, *args, **kwargs)

        HF.load = unreadable
        try:
            code, message = HV.accept("sample", "A Person", library=[frag])
        except ValueError as exc:
            code, message = None, "it raised: %s" % exc
        HF.load = load
        check(code == 1 and "does not read" in message,
              "it is refused, with why: %r %s" % (code, message))
        check(io.open(path, "rb").read() == before,
              "and the card is byte for byte as it was")
        check(os.path.exists(HV.draft_path("sample")),
              "and the draft is kept, so it can be signed once the card reads")
    finally:
        HV.DRAFTS_DIR, HF.load = drafts, load
        shutil.rmtree(workspace)


def test_a_sentence_result_at_the_signing_gate():
    print("accept and draft read a sentence result the way batch-prove does")

    # Row 5b-411. A contract whose result is a sentence, beside a count that
    # says whether anything changed - the shape of set-material-colour.
    text = SAMPLE.replace(
        "    - name: elements\n      type: IList<Element>\n",
        "    - name: changed\n      type: int\n      role: result\n"
        "    - name: nowColour\n      type: string\n      role: result\n")
    words = SAMPLE.replace(
        "    - name: elements\n      type: IList<Element>\n",
        "    - name: changed\n      type: string\n      role: result\n"
        "    - name: alreadyThat\n      type: string\n      role: accounting\n")

    def signed(folder_text, positive, negative):
        workspace = tempfile.mkdtemp()
        original = HV.DRAFTS_DIR
        try:
            frag = make_fragment(os.path.join(workspace, "sample"), folder_text)
            HV.DRAFTS_DIR = os.path.join(workspace, "drafts")
            HV.write_draft("sample", {"fragment": "sample", "proof-draft": {
                "date": "2026-10-11", "by": "", "model": "a test model",
                "positive_case": "returned something",
                "negative_case": "returned nothing",
                "second_route": "none exists",
                "fingerprint": frag.fingerprint()}})
            write_run_record(workspace, "sample", positive=positive,
                             negative=negative)
            return HV.accept("sample", "A Person", library=[frag])
        finally:
            HV.DRAFTS_DIR = original
            shutil.rmtree(workspace)

    code, message = signed(words, {"changed": "issued by (blank) -> 'M.Sagheer'",
                                   "alreadyThat": ""},
                           {"changed": "", "alreadyThat": "description 'IFI'"})
    check(code == 0, "a sentence found against nothing is signable: %s" % message)

    # A ONE-WORD SENTENCE IN THE NEGATIVE IS CONTENT, even beside a zero
    # count. `Red` has the shape of a bare type name; read without the
    # contract's string results it is skipped as a helper object, `changed 0`
    # is all that is left, and the negative reads empty.
    code, message = signed(text, {"changed": "1", "nowColour": "Red"},
                           {"changed": "0", "nowColour": "Red"})
    check(code != 0, "a one-word sentence in the negative is refused: %s"
          % message)

    # THE HOLE REVIEW FOUND. Before 2026-10-11 the gate's own comparison
    # rescue signed this: `nowColour` present in the positive, gone in the
    # negative - while `changed` 0 said nothing had changed at all.
    code, message = signed(text, {"changed": "0", "nowColour": "200,120,60"},
                           {"changed": "0", "nowColour": ""})
    check(code != 0, "a zero count beside a filled sentence is refused: %s"
          % message)

    # The draft's own warning reads a one-word sentence in the negative too.
    workspace = tempfile.mkdtemp()
    try:
        frag = make_fragment(os.path.join(workspace, "sample"), text)
        positive = {"phase": "positive", "ok": True,
                    "provides": {"changed": "1", "nowColour": "Red"}}
        draft = HV.draft_from_record(frag, {"date": "d", "model": "m", "phases": [
            positive, {"phase": "negative", "ok": True,
                       "provides": {"changed": "0", "nowColour": "Red"}}]})
        check("WARNING" in draft["proof-draft"]["negative_case"],
              "a one-word sentence in the negative is flagged in the draft")
        draft = HV.draft_from_record(frag, {"date": "d", "model": "m", "phases": [
            positive, {"phase": "negative", "ok": True,
                       "provides": {"changed": "0", "nowColour": ""}}]})
        check("WARNING" not in draft["proof-draft"]["negative_case"],
              "and an empty one is not")
    finally:
        shutil.rmtree(workspace)


def test_accept_and_batch_prove_rescue_the_same_records():
    print("accept rescues a positive only where batch-prove does: a thing made (row 5b-1863)")

    # Row 5b-1863. `accept` rescued a POSITIVE UNREADABLE whenever a declared
    # value was text in the positive and empty in the negative - any text.
    # batch-prove's judge, since row 5b-1114, rescues only a value rendered
    # as a type name: the thing a creator made. One record, two verdicts.
    listed = SAMPLE.replace(
        "    - name: elements\n      type: IList<Element>\n",
        "    - name: elements\n      type: IList<ElementId>\n")
    loose = SAMPLE.replace(
        "    - name: elements\n      type: IList<Element>\n",
        "    - name: summary\n      type: string\n")
    made = SAMPLE.replace(
        "    - name: elements\n      type: IList<Element>\n",
        "    - name: created\n      type: MechanicalSystemType\n")

    def signed(folder_text, positive, negative, negative_ok=True):
        workspace = tempfile.mkdtemp()
        original = HV.DRAFTS_DIR
        try:
            frag = make_fragment(os.path.join(workspace, "sample"), folder_text)
            HV.DRAFTS_DIR = os.path.join(workspace, "drafts")
            HV.write_draft("sample", {"fragment": "sample", "proof-draft": {
                "date": "2026-11-20", "by": "", "model": "a test model",
                "positive_case": "returned something",
                "negative_case": "returned nothing",
                "second_route": "none exists",
                "fingerprint": frag.fingerprint()}})
            runs = os.path.join(workspace, "drafts", "runs")
            os.makedirs(runs)
            with io.open(os.path.join(runs, "sample.json"), "w", encoding="utf-8") as fh:
                fh.write(json.dumps({"fragment": "sample", "phases": [
                    {"phase": "positive", "ok": True, "provides": positive},
                    {"phase": "negative", "ok": negative_ok, "provides": negative}]}))
            return HV.accept("sample", "A Person", library=[frag])
        finally:
            HV.DRAFTS_DIR = original
            shutil.rmtree(workspace)

    check(callable(getattr(HV, "things_made", None)),
          "heron_validate has the one question both judges ask (things_made)")

    code, message = signed(listed, {"elements": "three ducts"}, {"elements": "0 item(s)"})
    check(code != 0, "a sentence where a list was declared is refused, as batch-prove "
          "refuses it: %s" % message)
    code, message = signed(loose, {"summary": "three ducts sized"}, {"summary": ""})
    check(code != 0, "an undeclared string holding words is refused, as batch-prove "
          "refuses it: %s" % message)

    # The rescue the rule exists for still stands: create-mep-system-type,
    # measured 2026-09-13 - the type it made, against (null).
    code, message = signed(made, {"created": "MechanicalSystemType"}, {"created": "(null)"})
    check(code == 0, "a thing made in the positive and gone in the negative is signable: %s"
          % message)
    code, message = signed(made, {"created": "MechanicalSystemType"}, {"created": "(null)"},
                           negative_ok=False)
    check(code != 0, "but not when the negative did not run - nothing back is not 'gone': %s"
          % message)


def test_a_negative_that_did_not_run_is_said_so():
    print("accept says a negative that did not run did not run (row 5b-1884)")

    # Row 5b-1884. A run record whose negative was refused - `ok: false`,
    # nothing provided - was refused at the signing gate, rightly, in the words
    # for a negative that FOUND something: "the negative case came back with
    # content". `looks_empty` returns False for a phase that provides nothing,
    # on purpose ("no count to judge"), so the last test answered for a leg
    # that never ran. batch-prove's judge names the same record by
    # phase_failure(); the signing gate must say what happened, not send the
    # person signing to look for content that was never returned.
    listed = SAMPLE.replace(
        "    - name: elements\n      type: IList<Element>\n",
        "    - name: elements\n      type: IList<ElementId>\n")
    workspace = tempfile.mkdtemp()
    original = HV.DRAFTS_DIR
    try:
        frag = make_fragment(os.path.join(workspace, "sample"), listed)
        HV.DRAFTS_DIR = os.path.join(workspace, "drafts")
        HV.write_draft("sample", {"fragment": "sample", "proof-draft": {
            "date": "2026-11-21", "by": "", "model": "a test model",
            "positive_case": "returned three",
            "negative_case": "returned nothing",
            "second_route": "none exists",
            "fingerprint": frag.fingerprint()}})
        runs = os.path.join(workspace, "drafts", "runs")
        os.makedirs(runs)
        negative = {"phase": "negative", "ok": False, "error": "refused",
                    "message": "the view named has no such category"}
        with io.open(os.path.join(runs, "sample.json"), "w", encoding="utf-8") as fh:
            fh.write(json.dumps({"fragment": "sample", "phases": [
                {"phase": "positive", "ok": True,
                 "provides": {"elements": "3 item(s) [1, 2, 3]"}},
                negative]}))
        code, message = HV.accept("sample", "A Person", library=[frag])
    finally:
        HV.DRAFTS_DIR = original
        shutil.rmtree(workspace)

    check(code != 0, "a record whose negative did not run is still refused: %s" % message)
    check("came back with content" not in message,
          "and not in the words for a negative that found something")
    check("did not run" in message,
          "it says the negative did not run")
    check(HV.phase_failure(negative) in message,
          "in phase_failure's words, as batch-prove's judge says it: %s"
          % HV.phase_failure(negative))


def test_an_unsigned_draft_cannot_pass_validation():
    print("The last line of defence")
    workspace = tempfile.mkdtemp()
    try:
        folder = os.path.join(workspace, "sample")
        frag = make_fragment(folder)
        # Somebody pastes a draft straight in, and marks it PROVEN by hand.
        text = io.open(os.path.join(folder, "fragment.yaml"), encoding="utf-8").read()
        text = text.replace("heron-status: DRAFT", "heron-status: PROVEN")
        spliced = HV.splice_proof(text, {
            "date": "2026-09-06", "by": "", "model": "m",
            "positive_case": "returned 5",
            "negative_case": "returned 0 when it should have",
            "second_route": "something",
            "fingerprint": frag.fingerprint()})
        io.open(os.path.join(folder, "fragment.yaml"), "w",
                encoding="utf-8").write(spliced)

        problems = HF.proof_problems(HF.load(folder))
        check(any("by" in p for p in problems),
              "an unsigned proof at PROVEN fails validation loudly")
    finally:
        shutil.rmtree(workspace)


def test_restamp_refuses_a_genuinely_stale_proof():
    print("Re-stamping, and the one it must refuse")
    workspace = tempfile.mkdtemp()
    try:
        folder = os.path.join(workspace, "sample")
        make_fragment(folder)
        text = io.open(os.path.join(folder, "fragment.yaml"), encoding="utf-8").read()
        text = text.replace("heron-status: DRAFT", "heron-status: PROVEN")
        text = HV.splice_proof(text, {
            "date": "2026-09-06", "by": "A Person", "model": "m",
            "positive_case": "p", "negative_case": "n", "second_route": "s",
            "fingerprint": "0000000000000000"})
        io.open(os.path.join(folder, "fragment.yaml"), "w",
                encoding="utf-8").write(text)
        frag = HF.load(folder)

        # This fragment is not in git at all, so "did the code move after the
        # proof?" cannot be answered - and unknown must count as YES.
        check(HV.implementation_changed_after(frag),
              "a fragment git cannot speak for is treated as genuinely stale")
        rows, refused = HV.restamp(library=[frag], apply_changes=False)
        check(not rows and refused == ["sample"],
              "so restamp refuses it rather than making it look fresh")

        # And a proof with no date at all is refused for the same reason.
        frag.data["proof"]["date"] = ""
        check(HV.implementation_changed_after(frag),
              "a proof with no date cannot be shown to still hold")
    finally:
        shutil.rmtree(workspace)

    # SAME DAY COUNTS AS AFTER, which is the hole this guard had until
    # 2026-09-09. A proof carries a date and no time, so a change committed
    # hours after its own proof used to read as "did not move" - which is
    # exactly how set-view-section-box kept a PROVEN status against code that
    # had changed. Derived from git rather than hard-coded, so it cannot rot.
    tracked = "brain/heron_fragment.py"
    same_day = subprocess.run(
        ["git", "log", "-1", "--format=%ad", "--date=short", "--", tracked],
        cwd=HV.ROOT, capture_output=True, text=True).stdout.strip()
    if same_day:
        class SameDay(object):
            proof = {"date": same_day}
            def proof_files(self):
                return [tracked]
        check(HV.implementation_changed_after(SameDay()),
              "a change committed the SAME DAY as the proof counts as after "
              "(%s), because a date cannot be ordered against an hour"
              % same_day)


def test_the_fingerprint_is_about_content_only():
    print("The fingerprint")
    workspace = tempfile.mkdtemp()
    try:
        lf = make_fragment(os.path.join(workspace, "lf"), source="a\nb\n")
        crlf = make_fragment(os.path.join(workspace, "crlf"), source="a\r\nb\r\n")
        # The folders differ, so compare the content hash the way proof_files
        # feeds it: same relative shape, different line endings only.
        check(lf.fingerprint() is not None, "a fingerprint is produced")

        import hashlib

        def hashed(frag, sep, ending):
            digest = hashlib.sha256()
            for path in frag.proof_files():
                digest.update(path.replace("\\", "/").replace("/", sep).encode())
                data = io.open(os.path.join(HF.ROOT, path), "rb").read()
                digest.update(data if ending == "raw" else data.replace(b"\r\n", b"\n"))
            return digest.hexdigest()[:16]

        check(hashed(lf, "/", "lf") == lf.fingerprint(),
              "the recipe is normalised separators and normalised line endings")
        check(hashed(crlf, "/", "lf") == crlf.fingerprint(),
              "and a CRLF working copy produces the same number as an LF one")

        changed = make_fragment(os.path.join(workspace, "changed"), source="a\nc\n")
        check(changed.fingerprint() != lf.fingerprint(),
              "REAL content changes still change the fingerprint")
    finally:
        shutil.rmtree(workspace)


def test_audit_reading_says_what_it_cannot_say():
    print("The audit log")
    workspace = tempfile.mkdtemp()
    try:
        path = os.path.join(workspace, "audit-202609.jsonl")
        with io.open(path, "w", encoding="utf-8") as fh:
            fh.write(json.dumps({"op": "run_fragment_read", "ok": True}) + "\n")
            fh.write(json.dumps({"op": "run_fragment_read", "ok": False,
                                 "error": "needs_request_values"}) + "\n")
            fh.write(json.dumps({"op": "count_elements", "ok": True}) + "\n")
            fh.write("{truncated\n")        # an append-only log, read mid-write
        newer = os.path.join(workspace, "audit-202610.jsonl")
        with io.open(newer, "w", encoding="utf-8") as fh:
            fh.write(json.dumps({"op": "run_fragment_write", "ok": False,
                                 "fragment": "create-sheets",
                                 "error": "failed"}) + "\n")
        named = HV.summarise_audit(HV.read_audit([path, newer]))
        check(named["by_fragment"] == {"create-sheets": 1}
              and named["attributable_to_a_fragment"] == 1
              and named["failed"] == 2,
              "a failure whose line names its fragment is counted against it, "
              "and the one that names none is not")

        summary = HV.summarise_audit(HV.read_audit([path]))
        check(summary["entries"] == 3, "a truncated last line costs one line, not the file")
        check(summary["ok"] == 2 and summary["failed"] == 1, "outcomes are counted")
        check(summary["by_error"].get("needs_request_values") == 1,
              "failures are grouped by what Revit actually said")
        check(summary["attributable_to_a_fragment"] == 0,
              "AND IT SAYS PLAINLY that no failure in an older log, whose "
              "lines name no fragment, can be tied to one")
    finally:
        shutil.rmtree(workspace)


def test_a_second_route_written_as_one_sentence():
    print("A case file's second route, as a list or as one folded sentence:")

    class Stand:
        def __init__(self, route):
            self.route = route

        def cases(self):
            return {"second_route": self.route}, None

    sentence = ("A schedule of the same category with that parameter as a field\n"
                "and a Contains filter set to the same text, counted\n")
    routes = HV.declared_second_route(Stand(sentence))
    check(routes == ["A schedule of the same category with that parameter as a field "
                     "and a Contains filter set to the same text, counted"],
          "one sentence is ONE route, whole - not its first letter (row 5b-511)")

    routes = HV.declared_second_route(Stand(["the Project Browser",
                                             {"given": "a Revit schedule"}]))
    check(routes == ["the Project Browser", "a Revit schedule"],
          "a list still gives one route per row, a dict row by its given")


def test_review_prints_on_a_cp1252_console():
    # ROW 5B-2040. `review` died half-way on the owner's PC, 2026-11-26: a
    # draft held a 'Δ' and a cp1252 console cannot encode it, so every draft
    # after it went unread. The stream here is cp1252 as that console is.
    print("review prints a non-ASCII draft on a cp1252 console (row 5b-2040)")
    workspace = tempfile.mkdtemp()
    original_dir, original_out = HV.DRAFTS_DIR, sys.stdout
    try:
        HV.DRAFTS_DIR = os.path.join(workspace, "drafts")
        os.makedirs(HV.DRAFTS_DIR)
        path = os.path.join(HV.DRAFTS_DIR, "sample-delta.yaml")
        written = u"note: \"Δ offset of 3°\"\nafter: the end\n".encode("utf-8")
        with io.open(path, "wb") as fh:
            fh.write(written)
        console = io.TextIOWrapper(io.BytesIO(), encoding="cp1252")
        sys.stdout = console
        try:
            code = HV.main(["review"])
            console.flush()
            shown = console.buffer.getvalue()
        except UnicodeEncodeError as error:
            code, shown = "crashed: %s" % error, b""
        finally:
            sys.stdout = original_out
        check(code == 0, "review ran to the end (got %r)" % (code,))
        check(b"the end" in shown, "the text after the non-ASCII character was printed")
        check(u"Δ".encode("utf-8") in shown,
              "the character itself was printed, not dropped")
        with io.open(path, "rb") as fh:
            check(fh.read() == written, "the draft file on disk is byte for byte unchanged")
    finally:
        HV.DRAFTS_DIR = original_dir
        sys.stdout = original_out
        shutil.rmtree(workspace, ignore_errors=True)


def main():
    for test in (test_reachability,
                 test_plan_is_ordered_and_honest,
                 test_a_retired_card_is_not_worth_running,
                 test_a_draft_never_signs_itself,
                 test_a_negative_case_that_is_not_empty_is_a_finding,
                 test_a_missing_phase_is_never_filled_in,
                 test_the_write_refusals,
                 test_accept_records_a_proof_and_leaves_the_status_alone,
                 test_a_card_that_no_longer_reads_is_put_back,
                 test_a_sentence_result_at_the_signing_gate,
                 test_accept_and_batch_prove_rescue_the_same_records,
                 test_a_negative_that_did_not_run_is_said_so,
                 test_an_unsigned_draft_cannot_pass_validation,
                 test_restamp_refuses_a_genuinely_stale_proof,
                 test_the_fingerprint_is_about_content_only,
                 test_audit_reading_says_what_it_cannot_say,
                 test_a_second_route_written_as_one_sentence,
                 test_review_prints_on_a_cp1252_console):
        test()
        print("")

    if FAILURES:
        print("%d failure(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("The Fragment Validation Agent behaves, and refuses what it must.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
