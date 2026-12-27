#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The batch runner, checked without Revit.

    python tests/test_batch_prove.py

WHY THIS HAS A TEST WHEN generate-agent-map.py DOES NOT. Same reason
`tests/test_catalog.py` does: this one CONCLUDES. It decides whether a fragment's
positive case did any work and whether its negative came back empty, and both of
those judgements were got wrong once already - on 2026-09-09, in the throwaway
script this replaced, which passed two fragments that had done nothing at all.

The two holes are the first two tests, and they are written from the fragments
that fell through them:

  * `read-graphic-overrides` left an `OverrideGraphicSettings` OBJECT, and
    "unreadable, therefore non-zero, therefore it worked" passed a fragment
    whose only real result was 0 in both legs.
  * `check-flow-direction` returned `jointsChecked 15` and
    `bidirectionalSkipped 25`, which count work done rather than things found,
    while `bothIn` and `bothOut` were 0 in both legs.

Every case here runs on a synthetic run record. That is not a shortcut: judging
is exactly the half that needs no Revit, which is why it is the half that can
have tests at all.
"""

import copy
import io
import json
import os
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "tools"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_fragment as HF                                       # noqa: E402

# tools/batch-prove.py is not an importable module name - the hyphen is right
# for a command and wrong for an import - so it is loaded by path, the same way
# a person runs it.
try:
    import importlib.util as _util

    def _load(path, name):
        spec = _util.spec_from_file_location(name, path)
        module = _util.module_from_spec(spec)
        spec.loader.exec_module(module)
        return module
except ImportError:                                          # pragma: no cover
    import imp

    def _load(path, name):
        return imp.load_source(name, path)


BP = _load(os.path.join(ROOT, "tools", "batch-prove.py"), "batch_prove")

# NO CASE HERE ASKS THE REVIT ON THIS PC WHICH RELEASE IT IS. Since row
# 5b-1403 `main` asks the client which Revit is connected before the first
# runnable job - a ping - and a suite must never reach the Revit running on
# this PC (row 5b-461). So for every case the answer is "none known"; the
# case that tests the rule gives its own stand-in, and tests the real
# function, kept here, against a list.
REAL_CONNECTED_RELEASE = getattr(BP, "connected_release", None)
BP.connected_release = lambda session=None: None

# NOR DOES ANY CASE HAND MODELS BACK TO IT (row 5b-1510). `main` ends every
# real run with `free_models`, which asks BRIDGE.discover() of the real
# address book - a ping to every Revit listed there, a stale entry pruned -
# and sends `release_models` to each live one. So for every case it is a
# stand-in that writes down what it was asked; a case that tests the
# hand-back gives its own. And the guard tests/test_mcp_serves.py uses
# watches this process from here, refusing a pipe open, so a case that finds
# another way to the Revit on this PC is a FAIL at the end, not a ping.
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import live_revit_guard as LIVE_GUARD                               # noqa: E402
WATCH = LIVE_GUARD.Guard.around(BP.BRIDGE).install()
HANDED_BACK = []
BP.free_models = lambda conversation, session=None: HANDED_BACK.append(conversation)

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


# A CHECKOUT OF CARDS FOR THE FAKES. `job_refusal` asks the client's own
# `risk_refusal`, which reads `risk:` off a card on disk - and a fragment with
# no card is refused as an unreadable risk, exactly as `validate` refuses it.
# So every fake carries one, READ unless the test says otherwise.
CARDS = tempfile.mkdtemp(prefix="heron-batch-cards-")


class FakeFragment(object):
    """Only what the judge reads: a slug, a status, a contract and a card."""

    def __init__(self, slug, provides, status="DRAFT", risk="READ"):
        self.slug = slug
        self.status = status
        self._provides = provides
        self.folder = os.path.join(CARDS, "brain", "fragments", slug)
        if not os.path.isdir(self.folder):
            os.makedirs(self.folder)
        with io.open(os.path.join(self.folder, "fragment.yaml"), "w",
                     encoding="utf-8") as fh:
            fh.write(u"risk: %s\n" % risk)

    def provides(self):
        return self._provides


def record(positive=None, negative=None, positive_ok=True, negative_ok=True,
           positive_error=None, negative_error=None):
    phases = []
    if positive is not None or positive_error:
        phases.append({"phase": "positive",
                       "ok": positive_ok and not positive_error,
                       "provides": positive or {},
                       "error": positive_error, "message": positive_error})
    if negative is not None or negative_error:
        phases.append({"phase": "negative",
                       "ok": negative_ok and not negative_error,
                       "provides": negative or {},
                       "error": negative_error, "message": negative_error})
    return {"fragment": "sample", "phases": phases}


# ---------------------------------------------------------------------------
# Hole 2 - a fragment that did nothing must not pass
# ---------------------------------------------------------------------------

def test_unreadable_is_not_evidence_of_work():
    print("An unreadable value is not evidence the fragment did anything")

    # read-graphic-overrides, exactly as it came back. `overrides` renders as a
    # bare type name, and `withOverride` - the only thing that counts - was 0.
    frag = FakeFragment("read-graphic-overrides", [
        {"name": "overrides", "type": "OverrideGraphicSettings"},
        {"name": "findings", "type": "IList<string>"},
        {"name": "withOverride", "type": "int"},
    ])
    both = {"overrides": "OverrideGraphicSettings",
            "findings": "1 item(s) [no view overrides found]",
            "withOverride": "0"}

    verdict, why = BP.judge(record(positive=both, negative=both), frag)
    check(verdict == BP.POSITIVE_EMPTY,
          "an object plus a zero count reads as EMPTY, not as work (%s)" % verdict)

    # And with NOTHING readable at all, the honest answer is that we cannot tell -
    # which is a different fact from "it returned zero", and also not a pass.
    only_object = FakeFragment("sample", [
        {"name": "overrides", "type": "OverrideGraphicSettings"}])
    verdict, why = BP.judge(
        record(positive={"overrides": "OverrideGraphicSettings"},
               negative={"overrides": "OverrideGraphicSettings"}), only_object)
    check(verdict == BP.POSITIVE_UNREADABLE,
          "nothing readable is UNREADABLE, and still not a pass (%s)" % verdict)


def test_a_flag_that_flips_is_evidence_and_one_that_does_not_is_not():
    print("A boolean result counts only when the two legs disagree")

    # apply-view-filter, exactly as declared: ONE result, and it is a bool.
    # `_as_count` reads a boolean as zero on purpose, so before 2026-09-15 this
    # fragment was POSITIVE EMPTY however well it was arranged - no view, no
    # filter and no override could have answered it, because the judge was not
    # reading the value at all.
    frag = FakeFragment("apply-view-filter", [
        {"name": "applied", "type": "bool"},
        {"name": "findings", "type": "IList<string>"},
    ])

    # The real run, 2026-09-15 on Snowdon-scratch: `Model Linking` took the
    # filter, `Project View` refused it in Revit's own words.
    verdict, why = BP.judge(record(
        positive={"applied": "true",
                  "findings": "1 item(s) ['ABL - General Lighting' is now on 'Model Linking']"},
        negative={"applied": "false",
                  "findings": "1 item(s) ['ABL - General Lighting' could not be applied]"}), frag)
    check(verdict == BP.PASS,
          "true against false is the comparison D-30 asks for (%s)" % verdict)
    check("applied" in (why or ""),
          "and the verdict NAMES the flag that flipped: %r" % why)

    # THE HALF THAT MATTERS MORE. report-global-parameters answers
    # `allowed: true` in BOTH legs, because the document permits globals either
    # way. Counting that as content would make an empty answer impossible for
    # it to demonstrate, which is the whole reason a boolean reads as zero.
    same = {"allowed": "true", "globalCount": "0"}
    steady = FakeFragment("report-global-parameters", [
        {"name": "allowed", "type": "bool"},
        {"name": "globalCount", "type": "int"},
    ])
    verdict, why = BP.judge(record(positive=same, negative=same), steady)
    check(verdict == BP.POSITIVE_EMPTY,
          "a flag true in both legs stays EMPTY - it is not evidence (%s)" % verdict)

    # And a flag the contract calls bookkeeping is not evidence either, however
    # it moves. D-52: the evidence it LOOKED is never a thing it FOUND.
    booked = FakeFragment("sample", [
        {"name": "ran", "type": "bool", "role": "accounting"},
        {"name": "found", "type": "int"},
    ])
    verdict, why = BP.judge(record(positive={"ran": "true", "found": "0"},
                                   negative={"ran": "false", "found": "0"}), booked)
    check(verdict == BP.POSITIVE_EMPTY,
          "an accounting flag flipping proves nothing (%s)" % verdict)


def test_a_thing_made_is_evidence_when_it_appears():
    print("A creator's one result is evidence when it is there, then gone (5b-1114)")

    # create-area-plan as measured 2026-10-18 on Revit 2020: its one declared
    # result is the view it made, rendered as a type name. `positive_worked`
    # reads that as UNREADABLE; `accept` rescued it with `_result_appeared`,
    # and this judge did not, so a probe read POSITIVE UNREADABLE.
    frag = FakeFragment("create-area-plan", [
        {"name": "created", "type": "View"},
        {"name": "findings", "type": "IList<string>"},
    ])
    made = {"created": "ViewPlan", "findings": "1 item(s) [made 'Area Plan 1']"}
    none = {"created": "(null)", "findings": "1 item(s) [no area scheme named 'X']"}
    verdict, why = BP.judge(record(positive=made, negative=none), frag)
    check(verdict == BP.PASS,
          "a view made in the positive and none in the negative is the contrast D-30 asks for (%s)"
          % verdict)

    # The same rescue never fires on a negative that did not run: a refused
    # leg gives nothing back, which is not "gone".
    verdict, why = BP.judge(record(positive=made, negative_error="refused"), frag)
    check(verdict != BP.PASS,
          "a refused negative is not a contrast (%s)" % verdict)

    # Nor on the thing being there in both legs - a working object, or a
    # creator that answers the same whatever it is given.
    verdict, why = BP.judge(record(positive=made, negative=made), frag)
    check(verdict != BP.PASS,
          "the same thing in both legs is not evidence (%s)" % verdict)


def test_a_sentence_result_is_read_as_found_or_nothing():
    print("A result declared as a STRING is found when it says something")

    # EDIT_REVISION version 2, as declared: `changed` is ONE joined string so
    # the reply prints every column, and it is the only result. Row 5b-411:
    # on 2026-10-10 (Project2 scratch, Revit 2020) both legs held and the
    # runner said POSITIVE UNREADABLE, because it could only read a count.
    # `changed` below is the positive's own value from that row. The
    # negative's `alreadyThat` and the `revisionName` are stand-ins: the row
    # records only that the negative named the description and the date.
    frag = FakeFragment("edit-revision", [
        {"name": "changed", "type": "string", "role": "result"},
        {"name": "alreadyThat", "type": "string", "role": "accounting"},
        {"name": "nowIssued", "type": "bool", "role": "accounting"},
        {"name": "revisionName", "type": "string", "role": "accounting"},
        {"name": "findings", "type": "string"},
        {"name": "refused", "type": "string", "role": "accounting"},
    ])
    positive = {"changed": "issued by (blank) -> 'M.Sagheer'; issued to "
                           "(blank) -> 'A.Rahmani'; issued",
                "alreadyThat": "", "nowIssued": "true",
                "revisionName": "Seq. 2 'For review'",
                "findings": "Seq. 2 'For review' is issued", "refused": ""}
    negative = {"changed": "",
                "alreadyThat": "description 'For review'; date '2026-10-10'",
                "nowIssued": "true", "revisionName": "Seq. 2 'For review'",
                "findings": "Seq. 2 'For review' is issued", "refused": ""}

    verdict, why = BP.judge(record(positive=positive, negative=negative), frag)
    check(verdict == BP.PASS,
          "a sentence in the positive and nothing in the negative is a PASS (%s)"
          % verdict)
    check((why or "").startswith("positive: changed issued by"),
          "and the verdict names it: %r" % why)
    check(BP.positive_worked({"provides": positive}, frag)[0] is None,
          "the signing gate's own question agrees: the positive found something")

    # EMPTY IS NOTHING, however it arrives.
    for nothing in ("", "  ", "(null)"):
        quiet = dict(positive, changed=nothing)
        verdict, _ = BP.judge(record(positive=quiet, negative=negative), frag)
        check(verdict == BP.POSITIVE_EMPTY,
              "`changed %r` found nothing (%s)" % (nothing, verdict))

    # ACCOUNTING IS NEVER EVIDENCE, sentence or not. `alreadyThat` filled and
    # `changed` empty is exactly what a second identical run answers (D-52) -
    # so a positive that IS the negative's answer must not pass.
    verdict, _ = BP.judge(record(positive=dict(negative), negative=negative), frag)
    check(verdict == BP.POSITIVE_EMPTY,
          "an accounting sentence is not a result (%s)" % verdict)

    # THE COUNTS DECIDE (D-51), and a sentence never outranks them. Found by
    # review before merging: set-material-colour declares `changed: int`
    # beside `wasColour` and `nowColour`, which read back the colour whether
    # or not anything changed. Asked for the colour a material already has,
    # it changes nothing, `changed` is 0 - and with both colours filled the
    # sentence reading alone would have PASSED it.
    colour = FakeFragment("set-material-colour", [
        {"name": "changed", "type": "int", "role": "result"},
        {"name": "wasColour", "type": "string", "role": "result"},
        {"name": "nowColour", "type": "string", "role": "result"},
        {"name": "alreadyThat", "type": "bool", "role": "accounting"},
    ])
    same_colour = {"changed": "0", "wasColour": "200,120,60",
                   "nowColour": "200,120,60", "alreadyThat": "true"}
    not_found = {"changed": "0", "wasColour": "", "nowColour": "",
                 "alreadyThat": "false"}
    verdict, why = BP.judge(record(positive=same_colour, negative=not_found),
                            colour)
    check(verdict == BP.POSITIVE_EMPTY,
          "a zero count beside a filled sentence is EMPTY (%s: %s)"
          % (verdict, why))
    check(BP.positive_worked({"provides": same_colour}, colour)[0]
          == BP.POSITIVE_EMPTY,
          "and the signing gate's question says the same")
    verdict, _ = BP.judge(record(positive=dict(same_colour, changed="1"),
                                 negative=not_found), colour)
    check(verdict == BP.PASS, "a count that moved still passes (%s)" % verdict)
    # A flag is the fragment saying whether it worked, so it decides too: a
    # refused request with `changed false` and the category read back filled.
    category = FakeFragment("set-family-category", [
        {"name": "changed", "type": "bool", "role": "result"},
        {"name": "category", "type": "string", "role": "result"},
    ])
    verdict, _ = BP.judge(record(
        positive={"changed": "false", "category": "Generic Models"},
        negative={"changed": "false", "category": ""}), category)
    check(verdict == BP.POSITIVE_EMPTY,
          "a false flag beside a filled sentence is EMPTY (%s)" % verdict)
    # And `expect:` naming the sentence alone is a person saying it is the
    # result - the escape hatch for a fragment whose count means something else.
    verdict, _ = BP.judge(record(positive=same_colour, negative=not_found),
                          colour, expect=["nowColour"])
    check(verdict == BP.PASS,
          "`expect: nowColour` judges the sentence alone (%s)" % verdict)

    # ONLY A DECLARED `role: result`. A string the contract never called a
    # result - no role at all - stays unreadable rather than counting.
    unsaid = FakeFragment("sample", [{"name": "summary", "type": "string"}])
    verdict, _ = BP.judge(record(positive={"summary": "three ducts sized"},
                                 negative={"summary": ""}), unsaid)
    check(verdict == BP.POSITIVE_UNREADABLE,
          "a string with no `role: result` is still not read as found (%s)"
          % verdict)

    # A SENTENCE IN BOTH LEGS IS A FINDING, NOT A PASS - the negative is
    # judged by the same reading as the positive.
    verdict, why = BP.judge(record(positive=positive,
                                   negative=dict(negative, changed="issued")),
                            frag)
    check(verdict == BP.NEG_NOT_EMPTY,
          "a result string in the negative is content (%s)" % verdict)
    check(why == "the negative returned changed issued",
          "and it says what came back, even one word: %r" % why)

    # THE HOLE A ONE-SIDED FIX WOULD OPEN. A one-word string such as
    # `SupplyAir` matches the shape of a bare type name, which the negative
    # used to skip as a helper object. Read as found in the positive and
    # skipped in the negative, the same word in both legs would have PASSED.
    kind = FakeFragment("create-mep-system-type", [
        {"name": "classification", "type": "string", "role": "result"}])
    same = {"classification": "SupplyAir"}
    verdict, _ = BP.judge(record(positive=same, negative=same), kind)
    check(verdict != BP.PASS,
          "the same word in both legs is never a pass (%s)" % verdict)
    verdict, _ = BP.judge(record(positive=same,
                                 negative={"classification": ""}), kind)
    check(verdict == BP.PASS,
          "a word in the positive and nothing in the negative is (%s)" % verdict)

    # `expect:` STILL DECIDES WHAT IS JUDGED. Naming the result reads it as a
    # sentence; naming an accounting string does not make it evidence.
    verdict, _ = BP.judge(record(positive=positive, negative=negative), frag,
                          expect=["changed"])
    check(verdict == BP.PASS, "`expect: changed` passes (%s)" % verdict)
    verdict, _ = BP.judge(record(positive=negative, negative=negative), frag,
                          expect=["alreadyThat"])
    check(verdict == BP.POSITIVE_UNREADABLE,
          "`expect: alreadyThat` is still accounting, still unreadable (%s)"
          % verdict)


def test_counts_and_ids_read_as_they_did():
    print("ElementIds, item counts and (null) are read exactly as before")

    # An ElementId arrives as its number, a creator that declined as "(null)".
    made = FakeFragment("create-level", [
        {"name": "created", "type": "ElementId", "role": "result"}])
    verdict, _ = BP.judge(record(positive={"created": "312345"},
                                 negative={"created": "(null)"}), made)
    check(verdict == BP.PASS, "an id against (null) passes (%s)" % verdict)
    verdict, _ = BP.judge(record(positive={"created": "(null)"},
                                 negative={"created": "(null)"}), made)
    check(verdict == BP.POSITIVE_EMPTY, "(null) in both is EMPTY (%s)" % verdict)

    # A collection arrives as "N item(s) [...]".
    found = FakeFragment("sample", [
        {"name": "found", "type": "IList<ElementId>", "role": "result"}])
    verdict, _ = BP.judge(record(positive={"found": "3 item(s) [1, 2, 3]"},
                                 negative={"found": "0 item(s)"}), found)
    check(verdict == BP.PASS, "3 item(s) against 0 item(s) passes (%s)" % verdict)
    verdict, _ = BP.judge(record(positive={"found": "0 item(s)"},
                                 negative={"found": "0 item(s)"}), found)
    check(verdict == BP.POSITIVE_EMPTY, "0 item(s) in both is EMPTY (%s)" % verdict)

    # A sentence that is not declared a string is still not a quantity.
    verdict, _ = BP.judge(record(positive={"found": "three ducts"},
                                 negative={"found": "0 item(s)"}), found)
    check(verdict == BP.POSITIVE_UNREADABLE,
          "a sentence where a list was declared is UNREADABLE (%s)" % verdict)


def test_a_work_counter_is_not_a_finding():
    print("A count of what was looked at is not a count of what was found")

    # check-flow-direction, as declared after 2026-09-09.
    frag = FakeFragment("check-flow-direction", [
        {"name": "bothOut", "type": "IList<string>"},
        {"name": "bothIn", "type": "IList<string>"},
        {"name": "jointsChecked", "type": "int", "role": "accounting"},
        {"name": "bidirectionalSkipped", "type": "int", "role": "accounting"},
    ])
    both = {"bothOut": "0 item(s)", "bothIn": "0 item(s)",
            "jointsChecked": "15", "bidirectionalSkipped": "25"}

    verdict, why = BP.judge(record(positive=both, negative=both), frag)
    check(verdict == BP.POSITIVE_EMPTY,
          "declared accounting never counts as work (%s)" % verdict)

    # THE PATTERNS DO NOT CATCH AN ECHO OF THE INPUT, and pretending otherwise
    # would be the more comfortable test. add-schedule-fields provides `wanted` -
    # the field names the CALLER asked for - which is 1 in both legs and is not
    # a finding. Nothing in the contract or in the naming says so.
    #
    # What saves it is that an echo is non-zero in the NEGATIVE too, so the
    # second leg refuses the job. The verdict then reads NEG NOT EMPTY when the
    # real defect is `added 0` in both legs - honest, and pointing one step to
    # the side of the truth.
    undeclared = FakeFragment("add-schedule-fields", [
        {"name": "added", "type": "int"},
        {"name": "alreadyPresent", "type": "int"},
        {"name": "unknownField", "type": "IList<string>"},
        {"name": "wanted", "type": "IList<string>"},
    ])
    both = {"added": "0", "alreadyPresent": "0", "unknownField": "0 item(s)",
            "wanted": "1 item(s) [Comments]"}
    verdict, why = BP.judge(record(positive=both, negative=both), undeclared)
    check(verdict == BP.NEG_NOT_EMPTY,
          "an input echo passes the positive, and the negative catches it (%s)"
          % verdict)

    # `expect:` is what names the defect properly, and this is the case the
    # skill tells the next session to reach for it on.
    verdict, why = BP.judge(record(positive=both, negative=both), undeclared,
                            expect=["added"])
    check(verdict == BP.POSITIVE_EMPTY,
          "`expect: added` says plainly that it added nothing (%s)" % verdict)


def test_a_working_positive_passes_and_a_full_one_is_named():
    print("A fragment that did something says what it did")

    frag = FakeFragment("check-sleeve-size", [
        {"name": "undersized", "type": "IList<ElementId>"},
        {"name": "findings", "type": "IList<string>"},
        {"name": "scanned", "type": "int"},
    ])
    verdict, why = BP.judge(record(
        positive={"undersized": "22 item(s)", "findings": "22 item(s)",
                  "scanned": "22"},
        negative={"undersized": "0 item(s)", "findings": "1 item(s)",
                  "scanned": "0"}), frag)
    check(verdict == BP.PASS, "both halves held (%s)" % verdict)
    check("undersized" in why, "the report names the result that moved: %s" % why)


def test_expect_beats_the_patterns():
    print("`expect:` is where a person's knowledge of the fragment goes")

    # comparedCount is a work counter the naming patterns do NOT catch, so
    # without `expect:` this fragment passes on having looked at things.
    frag = FakeFragment("compare-elements", [
        {"name": "differing", "type": "IDictionary<string, IList<string>>"},
        {"name": "identicalCount", "type": "int"},
        {"name": "comparedCount", "type": "int"},
    ])
    phases = record(positive={"differing": "0 entry(ies)", "identicalCount": "0",
                              "comparedCount": "22"},
                    negative={"differing": "0 entry(ies)", "identicalCount": "0",
                              "comparedCount": "0"})

    verdict, _ = BP.judge(phases, frag)
    check(verdict == BP.PASS,
          "left to the patterns, comparedCount 22 reads as work (%s)" % verdict)

    verdict, why = BP.judge(phases, frag, expect=["differing"])
    check(verdict == BP.POSITIVE_EMPTY,
          "named explicitly, `differing` was 0 and the job did not pass (%s)"
          % verdict)


def test_the_negative_is_still_judged():
    print("The negative leg is judged by heron_validate, not by a second copy")

    frag = FakeFragment("sample", [{"name": "found", "type": "IList<ElementId>"}])
    verdict, why = BP.judge(record(positive={"found": "22 item(s)"},
                                   negative={"found": "9 item(s)"}), frag)
    check(verdict == BP.NEG_NOT_EMPTY,
          "a negative that returns content is a FINDING (%s)" % verdict)
    check("9 item(s)" in why, "and it says what came back: %s" % why)

    verdict, why = BP.judge(record(positive={"found": "22 item(s)"},
                                   negative_error="needs_unbound"), frag)
    check(verdict == BP.NO_NEGATIVE,
          "a negative that never ran leaves D-30's second leg missing (%s)"
          % verdict)


def test_the_positive_is_reported_first():
    print("When both halves are wrong, the POSITIVE is the headline")

    frag = FakeFragment("sample", [{"name": "found", "type": "IList<ElementId>"}])
    verdict, why = BP.judge(record(positive={"found": "0 item(s)"},
                                   negative={"found": "9 item(s)"}), frag)
    check(verdict == BP.POSITIVE_EMPTY,
          "a fragment that found nothing makes its own negative meaningless (%s)"
          % verdict)
    check("negative did not come back empty" in why,
          "and the negative's problem is still carried: %s" % why)


def test_no_reply_is_reported_as_a_timeout():
    print("Revit not answering is a timeout, and says nothing about the fragment")

    frag = FakeFragment("set-mep-size", [{"name": "sized", "type": "int"}])
    verdict, why = BP.judge(record(positive_ok=False, positive_error="no_reply"),
                            frag)
    check(verdict == BP.TIMEOUT, "no_reply is a TIMEOUT (%s)" % verdict)

    # ROW 5b-1167 (b): a read that was SENT and lost its answer has a code of
    # its own since 2026-11-21, `answer_lost`, where it was None - which the
    # proving client wrote down as `no_reply`. Same event, same verdict.
    verdict, why = BP.judge(record(positive_ok=False, positive_error="answer_lost"),
                            frag)
    check(verdict == BP.TIMEOUT, "answer_lost is a TIMEOUT too (%s)" % verdict)
    verdict, why = BP.judge(record(positive={"sized": "3"}, negative_error="answer_lost"),
                            frag)
    check(verdict == BP.TIMEOUT, "in the negative leg as in the positive (%s)" % verdict)


# ---------------------------------------------------------------------------
# Hole 1 - finished work is never re-proved
# ---------------------------------------------------------------------------

def test_every_proven_fragment_in_the_library_is_refused():
    print("A dry run over every PROVEN fragment reports ALREADY and runs nothing")

    found, _ = HF.load_all()
    library = dict((frag.slug, frag) for frag in found.values())
    proven = sorted(slug for slug, frag in library.items()
                    if frag.status in BP.FINISHED)

    check(len(proven) > 0,
          "the library has %d fragment(s) at PROVEN or PRODUCTION" % len(proven))

    # DERIVED, NEVER TYPED. A committed job file naming today's proven fragments
    # would stop testing anything the day one of them is demoted, and would say
    # nothing about the ones promoted since. The library is the list.
    workspace = tempfile.mkdtemp(prefix="heron-batch-")
    try:
        job_file = os.path.join(workspace, "already-proven.yaml")
        with io.open(job_file, "w", encoding="utf-8") as fh:
            fh.write(u"defaults:\n  negative-set:\n    categoryName: Sheets\n")
            fh.write(u"jobs:\n")
            for slug in proven:
                fh.write(u"  - fragment: %s\n" % slug)

        jobs, problems = BP.read_jobs(job_file)
        check(not problems, "the job file reads cleanly")
        check(len(jobs) == len(proven),
              "all %d job(s) were read" % len(proven))

        verdicts = [BP.job_refusal(job, library)[0] for job in jobs]
        wrong = [job["fragment"] for job, verdict in zip(jobs, verdicts)
                 if verdict != BP.ALREADY]
        check(not wrong,
              "every one reports ALREADY%s"
              % ("" if not wrong else " - except %s" % ", ".join(wrong[:5])))

        report = os.path.join(workspace, "findings.json")
        code = BP.main([job_file, "--dry-run", "--report", report])
        check(code == 0, "the dry run exits 0 - finished work is not an error")

        findings = json.loads(io.open(report, encoding="utf-8").read())
        check(all(r["verdict"] == BP.ALREADY for r in findings["results"]),
              "and the written findings say ALREADY for every one")
        check(findings["dry_run"] is True, "the findings record that it was a dry run")

        # NOTHING WAS PROMOTED. The whole point of the refusal is that these
        # fragments are not touched at all - so their proofs are still theirs.
        after, _ = HF.load_all()
        moved = [f.slug for f in after.values()
                 if library[f.slug].status != f.status]
        check(not moved, "no fragment's heron-status moved%s"
              % ("" if not moved else " - %s did" % ", ".join(moved)))
    finally:
        shutil.rmtree(workspace)


# ---------------------------------------------------------------------------
# The job file itself - refusals that happen before Revit is touched
# ---------------------------------------------------------------------------

def test_a_value_still_reading_fill_in_is_refused():
    print("A job whose values still read FILL IN is refused, naming each (row 5b-2155)")

    library = {"sample": FakeFragment("sample", [{"name": "found"}])}

    def job(**over):
        base = {"fragment": "sample", "setup": [],
                "set": {"categoryName": "Ducts"},
                "negative-set": {"categoryName": "Sheets"},
                "write": False, "cross": None, "in": None, "negative-in": None,
                "expect": None, "timeout": 60}
        base.update(over)
        return base

    verdict, why = BP.job_refusal(job(), library)
    check(verdict is None, "THE CONTROL: the same job with real values is runnable")

    words = "FILL IN - a material the model's elements hold"
    for key in ("set", "negative-set", "setup-set", "negative-setup-set"):
        verdict, why = BP.job_refusal(job(**{key: {"materialName": words}}), library)
        check(verdict == BP.REFUSED, "FILL IN in `%s` is refused (%s)" % (key, verdict))
        check(why and ("`%s` materialName" % key) in why and "FILL IN" in why,
              "and the refusal names the key and the value: %s" % why)

    for key in ("in", "negative-in"):
        verdict, why = BP.job_refusal(job(**{key: "FILL IN"}), library)
        check(verdict == BP.REFUSED, "FILL IN as `%s` is refused (%s)" % (key, verdict))

    verdict, why = BP.job_refusal(
        job(set={"a": "FILL IN", "b": "FILL IN - two"}), library)
    check(why is not None and why.startswith("2 value(s)"),
          "two placeholders are both named, not only the first: %s" % why)

    # THE DRY RUN, END TO END. Before the fix it printed WOULD RUN.
    workspace = tempfile.mkdtemp(prefix="heron-batch-")
    try:
        job_file = os.path.join(workspace, "fill-in.yaml")
        with io.open(job_file, "w", encoding="utf-8") as fh:
            fh.write(u"jobs:\n  - fragment: sample\n    set:\n"
                     u"      materialName: \"FILL IN - a material\"\n"
                     u"    negative-set:\n      materialName: ZZZ\n")
        jobs, problems = BP.read_jobs(job_file)
        check(not problems and len(jobs) == 1, "the job file reads")
        verdicts = [BP.job_refusal(j, library)[0] for j in jobs]
        check(verdicts == [BP.REFUSED], "and its job is REFUSED, not WOULD RUN (%s)" % verdicts)
    finally:
        shutil.rmtree(workspace, ignore_errors=True)


def test_an_angle_bracket_placeholder_and_a_repeated_key_are_refused():
    print("A <you> placeholder and a key written twice are refused (rows 5b-2210, 5b-2211)")

    library = {"sample": FakeFragment("sample", [{"name": "found"}])}

    def job(**over):
        base = {"fragment": "sample", "setup": [],
                "set": {"categoryName": "Ducts"},
                "negative-set": {"categoryName": "Sheets"},
                "write": False, "cross": None, "in": None, "negative-in": None,
                "expect": None, "timeout": 60}
        base.update(over)
        return base

    verdict, why = BP.job_refusal(job(set={"file": "C:/Users/<you>/a.rvt"}), library)
    check(verdict == BP.REFUSED, "`<you>` in a value is refused (%s)" % verdict)
    check(why and "sample" in why and "file" in why and "<you>" in why,
          "and the refusal names the job, the key and the value: %s" % why)
    for key in ("in", "negative-in"):
        verdict, why = BP.job_refusal(job(**{key: "<project title>"}), library)
        check(verdict == BP.REFUSED, "`<project title>` as `%s` is refused" % key)
    verdict, why = BP.job_refusal(job(set={"rule": "a < b and c > d", "n": "x<5"}), library)
    check(verdict is None, "THE CONTROL: a bare < or > is not a placeholder (%s)" % verdict)
    verdict, why = BP.job_refusal(job(set={"loc": "Link.rvt : 2 : location <Not Shared>",
                                           "pat": "<Solid fill>"}), library)
    check(verdict is None, "THE CONTROL: Revit's own <Not Shared> / <Solid fill> are real values (%s)" % verdict)

    workspace = tempfile.mkdtemp(prefix="heron-batch-")
    try:
        angle = os.path.join(workspace, "angle.yaml")
        with io.open(angle, "w", encoding="utf-8") as fh:
            fh.write(u"jobs:\n  - fragment: sample\n    set:\n"
                     u"      file: C:/Users/<you>/a.rvt\n"
                     u"    negative-set:\n      file: ZZZ\n")
        report = os.path.join(workspace, "findings.json")
        out = io.StringIO()
        real, sys.stdout = sys.stdout, out
        try:
            BP.main([angle, "--dry-run", "--report", report])
        finally:
            sys.stdout = real
        check("WOULD RUN" not in out.getvalue(), "the dry run does not say WOULD RUN")

        twice = os.path.join(workspace, "twice.yaml")
        with io.open(twice, "w", encoding="utf-8") as fh:
            fh.write(u"defaults:\n  set:\n    a: 1\n"
                     u"defaults:\n  set:\n    a: PROJECT-TITLE\n"
                     u"jobs:\n  - fragment: sample\n")
        jobs, problems = BP.read_jobs(twice)
        check(jobs == [] and problems and "defaults" in problems[0]
              and "twice" in problems[0],
              "two `defaults:` blocks read no job, and the problem names the key: %s"
              % problems)
        nested = os.path.join(workspace, "nested.yaml")
        with io.open(nested, "w", encoding="utf-8") as fh:
            fh.write(u"jobs:\n  - fragment: sample\n    set:\n      a: 1\n      a: 2\n")
        jobs, problems = BP.read_jobs(nested)
        check(jobs == [] and problems and "`a`" in problems[0],
              "a key written twice inside a job is refused too: %s" % problems)
        code = BP.main([twice, "--dry-run"])
        check(code == 1, "the dry run exits 1 on a repeated key (%s)" % code)
    finally:
        shutil.rmtree(workspace, ignore_errors=True)


def test_a_job_with_no_negative_arrangement_is_refused():
    print("A job that would stop and wait at the keyboard is refused instead")

    library = {"sample": FakeFragment("sample", [{"name": "found"}])}
    job = {"fragment": "sample", "setup": [], "set": {}, "negative-set": {},
           "write": False, "cross": None, "in": None, "negative-in": None,
           "expect": None, "timeout": 60}

    verdict, why = BP.job_refusal(job, library)
    check(verdict == BP.REFUSED, "refused before anything is sent (%s)" % verdict)
    check("negative-set" in why, "and it says how to fix it: %s" % why)

    job["negative-set"] = {"categoryName": "Sheets"}
    verdict, why = BP.job_refusal(job, library)
    check(verdict is None, "with a negative arrangement it is runnable")

    # A NEGATIVE THAT DIFFERS ONLY IN THE ARRANGEMENT IS STILL A NEGATIVE.
    # FRAGMENT-ISSUES row 149: `negative-setup-set` gives the setup chain its
    # own values, and this check did not know about it - so a job whose two
    # legs differ only in how they were ARRANGED was refused here, before the
    # client was ever called, with a message naming the two keys it did know.
    # The client's own half of that bug had already been repaired and this one
    # still said no, which is why it was found by RUNNING such a job rather
    # than by reading either file.
    job["negative-set"] = {}
    job["negative-setup-set"] = {"categories": "Floors"}
    verdict, why = BP.job_refusal(job, library)
    check(verdict is None,
          "a negative that differs ONLY in its setup chain is runnable too")

    check("negative-setup-set" in BP.job_refusal(
              {"fragment": "sample", "setup": [], "set": {}, "negative-set": {},
               "write": False, "cross": None, "in": None, "negative-in": None,
               "expect": None, "timeout": 60}, library)[1],
          "and the refusal names all three ways to say it, not two")

    # AND A JOB DICT WITHOUT THE KEY AT ALL MUST NOT CRASH. It is optional by
    # design, and every fixture written before today leaves it out.
    bare = {"fragment": "sample", "setup": [], "set": {},
            "negative-set": {"categoryName": "Sheets"}, "write": False,
            "cross": None, "in": None, "negative-in": None,
            "expect": None, "timeout": 60}
    verdict, _ = BP.job_refusal(bare, library)
    check(verdict is None, "a job dict missing the optional key reads as absent")


def test_a_negative_that_would_hand_the_chain_the_wrong_values_is_refused():
    print("A setup chain with its own values needs them on the negative leg too")
    # Row 5b-242: the client gives the negative leg's chain
    # `negative_setup_values or using or values` - the NEGATIVE-SET, never the
    # positive's `setup-set`. A job whose chain needs other values than its
    # fragment was refused on the negative leg before the fragment ran, and
    # the dry run said WOULD RUN.
    library = {"sample": FakeFragment("sample", [{"name": "found"}]),
               "find-schedules": FakeFragment("find-schedules", [{"name": "schedules"}])}
    job = {"fragment": "sample", "setup": ["find-schedules"],
           "setup-set": {"nameContains": "Air Terminal Schedule"},
           "set": {"fieldNames": "Flow"}, "negative-set": {"fieldNames": "Family and Type"},
           "negative-setup-set": {}, "write": True, "cross": None, "in": None,
           "negative-in": None, "expect": None, "timeout": 60}
    verdict, why = BP.job_refusal(job, library)
    check(verdict == BP.REFUSED and "negative-setup-set" in (why or ""),
          "`setup-set` and `negative-set` with no `negative-setup-set` is refused, naming the key (%s)" % why)
    job["negative-setup-set"] = {"nameContains": "Air Terminal Schedule"}
    check(BP.job_refusal(job, library)[0] is None, "given its own chain values, it runs")
    job["setup-set"], job["negative-setup-set"] = {}, {}
    check(BP.job_refusal(job, library)[0] is None,
          "and a chain with no values of its own reads the negative-set, as it always did")


class FakeCard(FakeFragment):
    """A stand-in that also has a contract's needs, for the binding check."""

    def __init__(self, slug, needs, risk="READ"):
        FakeFragment.__init__(self, slug, [{"name": "found"}], risk=risk)
        self._needs = needs

    def needs(self):
        return self._needs


def test_a_leg_that_would_leave_a_value_unbound_is_refused():
    print("A leg whose values leave a card without one it needs is refused")
    # Row 5b-1931: the client hands the negative leg the `negative-set` INSTEAD
    # of the `set`, card and chain alike, so a negative-set carrying only the
    # varied value left the select-in-region chain without its region and the
    # card without its view - and the dry run said WOULD RUN.
    request = lambda name, type_="string", **more: dict(
        {"name": name, "type": type_, "source": "request"}, **more)
    library = {
        "region": FakeCard("region", [request("minMm", "XYZ"),
                                      request("maxMm", "XYZ"),
                                      request("exact", "bool", optional=True)]),
        "extender": FakeCard("extender", [
            {"name": "doc", "type": "Document"},
            request("view3d", "View3D"),
            request("maxExtendMm", "double", optional=True, absent="NaN"),
            {"name": "elements", "type": "IList<Element>"}]),
    }
    region = {"minMm": "0,0,0", "maxMm": "1,1,1"}
    base = {"fragment": "extender", "setup": ["region"],
            "set": dict(region, view3d="{3D}", maxExtendMm="10000"),
            "negative-set": {"maxExtendMm": "500"}, "write": False,
            "cross": None, "in": None, "negative-in": None, "expect": None,
            "timeout": 60}
    verdict, why = BP.job_refusal(base, library)
    check(verdict == BP.REFUSED and "negative leg" in (why or "")
          and "minMm" in why and "maxMm" in why and "'region'" in why,
          "a negative-set with only the varied value is refused, naming the "
          "chain's unbound region (%s)" % why)
    check("REPLACES" in (why or "") and "5b-1931" in (why or ""),
          "and it says why: the negative-set replaces the set")

    job = dict(base, **{"negative-set": dict(region, maxExtendMm="500")})
    verdict, why = BP.job_refusal(job, library)
    check(verdict == BP.REFUSED and "the fragment" in (why or "")
          and "view3d" in why and "maxExtendMm" not in why.split(" - ")[1],
          "with the region repeated, the card's own unbound view is named - "
          "and a value its card may leave out is not (%s)" % why)

    job = dict(base, **{"negative-set": dict(region, view3d="{3D}", maxExtendMm="500")})
    check(BP.job_refusal(job, library)[0] is None,
          "every value repeated in the negative-set: runnable")

    job = dict(base, **{"negative-set": {"view3d": "{3D}", "maxExtendMm": "500"},
                        "negative-setup-set": region})
    check(BP.job_refusal(job, library)[0] is None,
          "the region given to the chain by negative-setup-set instead: runnable")

    job = dict(base, set={"view3d": "{3D}"},
               **{"negative-set": dict(region, view3d="{3D}")})
    verdict, why = BP.job_refusal(job, library)
    check(verdict == BP.REFUSED and "positive leg" in (why or "")
          and "`set:`" in why and "REPLACES" not in why,
          "and a positive leg missing a value is refused too, told to give it in "
          "`set:` (%s)" % why)

    job = dict(base, **{"negative-set": {}, "negative-in": "Other model"})
    check(BP.job_refusal(job, library)[0] is None,
          "a negative arranged in another model runs on the set's values: runnable")


def test_a_retired_card_is_refused_naming_its_successor():
    print("A DEPRECATED or ARCHIVED card is refused, naming the card that took its job")
    # Row 5b-1934: 154 jobs in tools/jobs/ read WOULD RUN for cards merged away
    # on 2026-11-01, and 4 were refused for a value their successor now takes.
    # A retired card is offered by nothing and can never be promoted
    # (heron_fragment.can_promote: DEPRECATED and ARCHIVED sit after PROVEN), so
    # a batch run of one is a draft nobody can sign.
    retired = FakeFragment("old-card", [{"name": "found"}], status="DEPRECATED")
    retired.data = {"deprecated": {"date": "2026-11-01",
                                   "superseded-by": "NEW_CAPABILITY"}}
    archived = FakeFragment("older-card", [{"name": "found"}], status="ARCHIVED")
    library = {"old-card": retired, "older-card": archived,
               "live-card": FakeFragment("live-card", [{"name": "found"}])}
    base = {"fragment": "old-card", "setup": [], "set": {},
            "negative-set": {"categoryName": "Sheets"}, "write": False,
            "cross": None, "in": None, "negative-in": None, "expect": None,
            "timeout": 60}
    verdict, why = BP.job_refusal(base, library)
    check(verdict == BP.REFUSED and "DEPRECATED since 2026-11-01" in (why or "")
          and "NEW_CAPABILITY" in why,
          "a DEPRECATED card is refused, with its date and successor (%s)" % why)
    verdict, why = BP.job_refusal(dict(base, fragment="older-card"), library)
    check(verdict == BP.REFUSED and "ARCHIVED" in (why or "") and "instead" not in why,
          "an ARCHIVED one too, and with no successor named, none is invented (%s)" % why)
    check(BP.job_refusal(dict(base, fragment="live-card"), library)[0] is None,
          "and a live DRAFT card is not")


def test_a_retired_setup_step_is_refused_naming_its_successor():
    print("A DEPRECATED or ARCHIVED setup step is refused as a retired card under test is")
    # Row 5b-1980: the card under test was checked for its status (row 5b-1934)
    # and a setup step only for being a fragment and for its risk, so a job
    # whose setup named the DEPRECATED select-by-category-name read WOULD RUN.
    step = FakeFragment("old-step", [{"name": "elements"}], status="DEPRECATED")
    step.data = {"deprecated": {"date": "2026-11-01",
                                "superseded-by": "FILTER_ELEMENTS_BY_CATEGORY"}}
    older = FakeFragment("older-step", [{"name": "elements"}], status="ARCHIVED")
    library = {"old-step": step, "older-step": older,
               "live-step": FakeFragment("live-step", [{"name": "elements"}]),
               "sample": FakeFragment("sample", [{"name": "found"}])}
    base = {"fragment": "sample", "setup": ["live-step", "old-step"], "set": {},
            "negative-set": {"categoryName": "Sheets"}, "write": False,
            "cross": None, "in": None, "negative-in": None, "expect": None,
            "timeout": 60}
    verdict, why = BP.job_refusal(base, library)
    check(verdict == BP.REFUSED and "'old-step'" in (why or "")
          and "DEPRECATED since 2026-11-01" in why
          and "FILTER_ELEMENTS_BY_CATEGORY" in why,
          "a DEPRECATED setup step is refused, by name, with its date and successor (%s)"
          % why)
    verdict, why = BP.job_refusal(dict(base, setup=["older-step"]), library)
    check(verdict == BP.REFUSED and "ARCHIVED" in (why or "") and "instead" not in why,
          "an ARCHIVED one too, and with no successor named, none is invented (%s)" % why)
    check(BP.job_refusal(dict(base, setup=["live-step"]), library)[0] is None,
          "and a live step is not")

    # THE FILE A NEW JOB IS COPIED FROM must not teach a retired step.
    jobs, problems = BP.read_jobs(os.path.join(ROOT, "tools", "jobs", "example.yaml"))
    found, _ = HF.load_all()
    real = dict((frag.slug, frag) for frag in found.values())
    named = set(step_name for job in jobs for step_name in job["setup"])
    retired = sorted(n for n in named if n in real and real[n].status in BP.RETIRED)
    check(not problems and named and not retired,
          "tools/jobs/example.yaml names no retired setup step (%s)"
          % (", ".join(retired) or ", ".join(sorted(named))))


class NeedyFragment(FakeFragment):
    """A fake with a contract: the needs it declares and the provides it makes."""

    def __init__(self, slug, needs, provides):
        FakeFragment.__init__(self, slug, provides)
        self._needs = needs

    def needs(self):
        return self._needs


def test_a_need_only_another_fragment_can_fill_must_be_filled_by_the_setup():
    print("A dry run says NOT RUNNABLE when no setup step provides what only a fragment can")
    # Row 5b-1976: the dry run asked that each setup step EXISTS and never that
    # what the card needs from another fragment is handed on by one of them.
    # show-analysis-heatmap needs `values`, a table only another card makes,
    # and read WOULD RUN on filter-elements-by-category + set-selection.
    table = "IDictionary<ElementId, double>"
    library = {
        "pick": NeedyFragment("pick", [{"name": "doc", "type": "Document"}],
                              [{"name": "elements", "type": "IList<Element>"}]),
        "measure": NeedyFragment(
            "measure", [{"name": "elements", "type": "IList<Element>"}],
            [{"name": "values", "type": table}]),
        "paint": NeedyFragment(
            "paint", [{"name": "elements", "type": "IList<Element>"},
                      {"name": "values", "type": table}], [{"name": "painted"}]),
        "renamed": NeedyFragment(
            "renamed", [{"name": "amounts", "type": table, "binds": "values"}],
            [{"name": "found"}]),
        "maybe": NeedyFragment(
            "maybe", [{"name": "boundary", "type": "IList<Curve>",
                       "optional": "true"}], [{"name": "found"}]),
        "needs-boundary": NeedyFragment(
            "needs-boundary", [{"name": "boundary", "type": "IList<Curve>"}],
            [{"name": "found"}]),
        "plain": FakeFragment("plain", [{"name": "found"}]),
    }
    base = {"fragment": "paint", "setup": ["pick"], "set": {},
            "negative-set": {"categoryName": "Sheets"}, "write": False,
            "cross": None, "in": None, "negative-in": None, "expect": None,
            "timeout": 60}

    verdict, why = BP.job_refusal(base, library)
    check(verdict == BP.REFUSED and "NOT RUNNABLE" in (why or "")
          and "`values`" in why and "the fragment" in why,
          "a chain that leaves no `values` is NOT RUNNABLE, naming the need (%s)" % why)
    check(BP.job_refusal(dict(base, setup=["pick", "measure"]), library)[0] is None,
          "the same card after a step that provides it: runnable")
    plain = dict(base, fragment="plain")
    check(BP.job_refusal(dict(plain, setup=["paint", "measure"]), library)[0]
          == BP.REFUSED
          and BP.job_refusal(dict(plain, setup=["measure", "paint"]), library)[0] is None,
          "a step is read against the steps BEFORE it: the order is the run's")
    verdict, why = BP.job_refusal(dict(base, setup=["pick", "paint"],
                                       fragment="plain"), library)
    check(verdict == BP.REFUSED and "setup step 'paint'" in why,
          "a setup step with the same gap is named as a step (%s)" % why)
    check(BP.job_refusal(dict(base, fragment="renamed", setup=["measure"]),
                         library)[0] is None,
          "a need that `binds:` another name is filled by that name's provide")
    verdict, why = BP.job_refusal(dict(base, fragment="renamed", setup=["pick"]),
                                  library)
    check(verdict == BP.REFUSED and "as `values`" in (why or ""),
          "and refused naming the bound name when it is missing (%s)" % why)
    check(BP.job_refusal(dict(base, fragment="paint", setup=[]), library)[0] is not None
          and "values" in BP.job_refusal(dict(base, setup=[]), library)[1],
          "an element list is the selection's to fill, so only `values` is named")
    check(BP.job_refusal(dict(base, fragment="maybe", setup=[]), library)[0] is None,
          "an optional curve list the add-in binds empty is not a gap")
    check(BP.job_refusal(dict(base, fragment="needs-boundary", setup=[]),
                         library)[0] == BP.REFUSED,
          "the same list, not optional, is")
    check(BP.job_refusal(dict(base, fragment="plain", setup=[]), library)[0] is None,
          "a card that needs nothing from another fragment is not asked")

    # AND THE JOB THAT SAID WOULD RUN, against the real library.
    found, _ = HF.load_all()
    real = dict((frag.slug, frag) for frag in found.values())
    jobs, problems = BP.read_jobs(os.path.join(
        ROOT, "tools", "jobs", "p1102-round16-revit2024-hvac-2026-11-02.yaml"))
    # THE CARD THIS WAS FOUND ON NO LONGER HAS THE GAP. Version 3 of
    # show-analysis-heatmap reads a named parameter itself (row 5b-2463), so
    # `values` may be left out and its job is not refused for it. The rule is
    # held by group-and-count, which can only take what another card reads - as
    # it would be asked while it is a DRAFT, because it is proven.
    counts = copy.copy(real["group-and-count"])
    counts.data = dict(counts.data, **{"heron-status": "DRAFT"})
    real["group-and-count"] = counts
    heatmap = [j for j in jobs if j["fragment"] == "show-analysis-heatmap"]
    verdict, why = (BP.job_refusal(dict(heatmap[0], fragment="group-and-count"), real)
                    if heatmap else (None, None))
    check(not problems and verdict == BP.REFUSED and "NOT RUNNABLE" in (why or "")
          and "`values`" in why,
          "group-and-count on that chain is NOT RUNNABLE, naming `values` (%s)"
          % (why or "")[:110])
    verdict, why = BP.job_refusal(heatmap[0], real) if heatmap else (BP.REFUSED, None)
    check("`values`" not in (why or "") and bool(heatmap),
          "show-analysis-heatmap in p1102-round16 is not refused for `values` any more (%s)"
          % (why or "it may run")[:110])


def test_the_job_file_is_checked_against_the_contract():
    print("A mistyped name in the job file is caught before Revit is touched")

    library = {"sample": FakeFragment("sample", [{"name": "found"}]),
               "select-by-category-name": FakeFragment("select-by-category-name", [])}
    base = {"fragment": "sample", "setup": [], "set": {},
            "negative-set": {"categoryName": "Sheets"}, "write": False,
            "cross": None, "in": None, "negative-in": None, "expect": None,
            "timeout": 60}

    job = dict(base, expect=["fnud"])
    verdict, why = BP.job_refusal(job, library)
    check(verdict == BP.REFUSED, "`expect: fnud` is refused (%s)" % verdict)
    check("found" in why, "and the fragment's real provides are named: %s" % why)

    job = dict(base, setup=["select-by-category-name", "set-slection"])
    verdict, why = BP.job_refusal(job, library)
    check(verdict == BP.REFUSED, "a setup step that is not a fragment is refused")

    job = dict(base, cross="elements")
    verdict, why = BP.job_refusal(job, library)
    check(verdict == BP.REFUSED, "an unknown cross-check is refused")

    job = dict(base, fragment="no-such-fragment")
    verdict, why = BP.job_refusal(job, library)
    check(verdict == BP.NO_FRAGMENT, "an unknown fragment is NO FRAGMENT")


def test_an_admin_or_publish_fragment_is_never_sent_by_a_batch():
    print("An ADMIN or PUBLISH fragment is its own bucket, never WOULD RUN")
    # Row 5b-440. `validate` without --allow-publish refuses these (D-106
    # point 6: no batch sends one), and the dry run never asked - it said
    # WOULD RUN for add-family-shared-parameters at risk: ADMIN, and the real
    # run came back DID NOT RUN.
    base = {"fragment": "admin-sample", "setup": [], "set": {"a": "1"},
            "negative-set": {"a": "2"}, "write": False, "cross": None,
            "in": None, "negative-in": None, "expect": None, "timeout": 60}
    library = {"admin-sample": FakeFragment("admin-sample", [], risk="ADMIN"),
               "publish-sample": FakeFragment("publish-sample", [],
                                              risk="PUBLISH"),
               "modify-sample": FakeFragment("modify-sample", [],
                                             risk="MODIFY"),
               "odd-sample": FakeFragment("odd-sample", [], risk="LAUNCH")}

    word = getattr(BP, "NOT_IN_A_BATCH", None)
    check(word is not None, "the runner has a verdict for this at all")
    if word is None:
        word = "WILL NOT RUN IN A BATCH"   # so the checks below still RUN and FAIL

    verdict, why = BP.job_refusal(base, library)
    check(verdict == word, "an ADMIN fragment is %s (%s)" % (word, verdict))
    why = why or ""
    check("risk ADMIN" in why, "and it names the risk: %s" % why)
    check("validate --allow-publish" in why and "--write" in why,
          "and the command that does send it, with --allow-publish and --write")
    check("admin-sample" in why.split("`")[1] if why.count("`") >= 2 else False,
          "and that command names the fragment")
    check("Admin" in why, "and the switch that has to be on in Revit")

    verdict, why = BP.job_refusal(dict(base, fragment="publish-sample"), library)
    check(verdict == word and "risk PUBLISH" in (why or ""),
          "a PUBLISH fragment is the same bucket (%s)" % verdict)

    check(BP.job_refusal(dict(base, fragment="modify-sample"), library)[0] is None,
          "a MODIFY fragment is still runnable - only the levels above are held")

    verdict, _ = BP.job_refusal(dict(base, fragment="odd-sample"), library)
    check(verdict == BP.REFUSED, "a risk nobody knows is REFUSED (%s)" % verdict)

    # A SETUP STEP ABOVE MODIFY IS NEVER SENT, WHATEVER THE FLAGS - `validate`
    # asks `risk_refusal` of every step with no switch. So a job with one is
    # REFUSED outright, behind a runnable fragment and an ADMIN one alike: the
    # by-name command would fail on the step too.
    library["no-card-step"] = FakeFragment("no-card-step", [])
    os.remove(os.path.join(library["no-card-step"].folder, "fragment.yaml"))
    for step, risk in (("admin-sample", "ADMIN"), ("publish-sample", "PUBLISH")):
        for fragment in ("modify-sample", "admin-sample"):
            verdict, why = BP.job_refusal(
                dict(base, fragment=fragment, setup=[step]), library)
            check(verdict == BP.REFUSED and step in (why or "")
                  and ("risk %s" % risk) in (why or ""),
                  "a setup step at %s behind %s is REFUSED, naming the step and "
                  "its risk (%s)" % (risk, fragment, verdict))
    verdict, why = BP.job_refusal(
        dict(base, fragment="modify-sample", setup=["no-card-step"]), library)
    check(verdict == BP.REFUSED and "no-card-step" in (why or ""),
          "a setup step whose risk cannot be read is REFUSED (%s)" % verdict)
    check(BP.job_refusal(dict(base, fragment="modify-sample",
                              setup=["modify-sample"]), library)[0] is None,
          "a MODIFY setup step is still runnable")

    # A JOB DICT MISSING THE OPTIONAL KEYS MUST NOT CRASH THE REFUSAL. The
    # command it prints is built from them, and job_refusal is called with
    # partial dicts by design.
    try:
        verdict, _ = BP.job_refusal({"fragment": "admin-sample", "setup": [],
                                     "negative-set": {"a": "2"},
                                     "negative-in": None, "expect": None,
                                     "cross": None}, library)
        check(verdict == word, "a partial job dict gets the same verdict")
    except (KeyError, TypeError) as exc:
        check(False, "a partial job dict crashed the refusal: %r" % exc)

    # AND THE BATCH ITSELF: a dry run says so, the exit code stays 0 - the job
    # file is not broken, a batch is the wrong way to send it - and a real run
    # sends nothing, because the refusal comes before `run_one`.
    sent = []
    real_run_one, real_load_all = BP.run_one, BP.HF.load_all
    workspace = tempfile.mkdtemp(prefix="heron-batch-")
    try:
        job_file = os.path.join(workspace, "admin.yaml")
        with io.open(job_file, "w", encoding="utf-8") as fh:
            fh.write(u"jobs:\n  - fragment: admin-sample\n"
                     u"    set: {a: 1}\n    negative-set: {a: 2}\n")
        BP.HF.load_all = lambda *a, **k: ({"x": library["admin-sample"]}, [])
        BP.run_one = lambda *a, **k: sent.append(a) or (None, BP.DID_NOT_RUN, "")
        for flags in (["--dry-run"], []):
            report = os.path.join(workspace, "findings.json")
            code = BP.main([job_file, "--report", report] + flags)
            findings = json.loads(io.open(report, encoding="utf-8").read())
            label = "dry run" if flags else "real run"
            check([r["verdict"] for r in findings["results"]] == [word],
                  "the %s reports %s, not WOULD RUN" % (label, word))
            check(code == 0, "the %s exits 0 (%s)" % (label, code))
        check(not sent, "and nothing was ever handed to `validate`")
    finally:
        BP.run_one, BP.HF.load_all = real_run_one, real_load_all
        shutil.rmtree(workspace)


def test_defaults_merge_key_by_key():
    print("One selection written once, and a job overrides only what differs")

    workspace = tempfile.mkdtemp(prefix="heron-batch-")
    try:
        path = os.path.join(workspace, "jobs.yaml")
        with io.open(path, "w", encoding="utf-8") as fh:
            fh.write(u"defaults:\n"
                     u"  setup: [select-by-category-name, set-selection]\n"
                     u"  set:\n    categoryName: Ducts\n"
                     u"    inViewOnly: \"FloorPlan: M1\"\n"
                     u"  negative-set:\n    categoryName: Sheets\n"
                     u"jobs:\n"
                     u"  - fragment: a\n"
                     u"  - fragment: b\n    set:\n      toleranceMm: 25\n")
        jobs, problems = BP.read_jobs(path)
        check(not problems, "the file reads cleanly")
        check(jobs[1]["set"] == {"categoryName": "Ducts",
                                 "inViewOnly": "FloorPlan: M1",
                                 "toleranceMm": 25},
              "the second job kept the shared selection and added its own value")
        check(jobs[0]["setup"] == ["select-by-category-name", "set-selection"],
              "and inherited the setup chain")
    finally:
        shutil.rmtree(workspace)


def test_the_command_line_is_one_the_client_actually_parses():
    """THE TEST THAT EARNED ITS PLACE. Written after every job in the example
    file came back with the client's usage text instead of a run.

    `--in`, `--negative-in`, `--cross` and `--out` are read POSITIONALLY: the
    client walks pairs off the front of what is left and then requires exactly
    one bare token. Put the fragment name first and none of the four is ever
    seen - so the line looks perfectly reasonable, parses to nothing, and the
    only way to find out is to spend a Revit session on it.

    So the line is handed to the client's own `main`, with `cmd_validate`
    replaced. Nothing connects, nothing is discovered, and the parser is the
    real one rather than a reading of it.
    """
    print("The line this builds is one heron_bridge_client can parse")

    if os.name != "nt":
        # The client refuses on the first line off Windows - named pipes - so
        # the parser below is unreachable there. Skipped rather than faked.
        print("  NOT CHECKED: off Windows the client refuses before parsing")
        return

    import heron_bridge_client as CLIENT

    captured = {}

    def capture(name, **kwargs):
        captured["fragment"] = name
        captured.update(kwargs)
        return 0

    real, CLIENT.cmd_validate = CLIENT.cmd_validate, capture
    try:
        jobs, problems = BP.read_jobs(os.path.join(ROOT, "tools", "jobs",
                                                   "example.yaml"))
        check(not problems, "the shipped example job file still reads cleanly")

        for job in jobs:
            captured.clear()
            argv = BP.validate_command(job, "out.json")
            code = CLIENT.main(["heron_bridge_client.py"] + argv[2:])
            check(code == 0 and captured.get("fragment") == job["fragment"],
                  "%s parses, and reaches cmd_validate as itself" % job["fragment"])

        # And the values arrive whole, not split at the space in a view name.
        last = captured
        views = [v["value"] for v in (last.get("values") or [])
                 if v["name"] == "inViewOnly"]
        check(views == ["FloorPlan: M1"],
              "a view name with a space arrives in one piece: %r" % views)
        check([s for s in (last.get("setup") or [])] ==
              ["filter-elements-by-category", "set-selection"],
              "the setup chain arrives in order")
        check(last.get("out") == "out.json", "--out is seen at all")
        check(last.get("negative_values"),
              "the negative case's own values arrive separately")
    finally:
        CLIENT.cmd_validate = real


def test_a_value_with_a_space_is_quoted_when_printed():
    print("The line the dry run prints can be pasted into a shell")

    line = BP.readable_command(["validate", "x", "--set", "inViewOnly=FloorPlan: M1"])
    check('"inViewOnly=FloorPlan: M1"' in line,
          "a value holding a space is quoted: %s" % line)


# ---------------------------------------------------------------------------
# --unattended - a night with nobody at the keyboard
# ---------------------------------------------------------------------------
#
# WHAT `validate` PRINTS WHEN IT NEVER REACHED THE MODEL. Each is the sentence
# the add-in or the client prints, laid out as the client prints it - the
# lease's as FRAGMENT-ISSUES section 3i quotes it from a batch on 2026-09-09.
# The last test reads every marker back out of the file that prints it, so a
# sentence reworded there fails here rather than a night later.

OPENING = ("Could not identify the active model:\n  %s\n"
           "Refusing to record evidence about a model that will not name itself.\n")

LEASE_HELD = OPENING % (       # HeronLease.Claim, refused - session_in_use
    "This Revit is in use by another chat, so Heron has refused rather than "
    "taking it over mid-job. Nothing was sent to Revit.\nIt frees up after "
    "about 4 minute(s) without activity there, or immediately if that chat "
    "disconnects from the Heron button.")

MODEL_HELD = ("Model 'Materials IA Test' is in use by another chat. It is free "
              "when that chat says it is done, after 3 quiet minutes, or with "
              "Free this model on the Heron ribbon - at the latest in about 2 "
              "minutes from now. Nothing was sent to the model.")   # HeronModelHold.InUse

BUSY = ("Revit is busy and did not take the request. A dialog may be open, or "
        "a command may be running. Finish what is open in Revit and ask again.")

KEEP_TITLE = "Heron - keep this change?"    # HeronKeepQuestion.Title, read back below


def phase(name, error=None, message=None, provides=None):
    return {"phase": name, "ok": error is None, "error": error,
            "message": message, "provides": provides or {}}


def test_unattended_asks_again_only_when_revit_was_never_reached():
    print("--unattended asks again when Revit was held or busy, and never after a verdict")
    frag = FakeFragment("unattended-sample", [{"name": "found", "role": "result"}])

    # NOTHING WAS WRITTEN, so the verdict is DID NOT RUN on the first line
    # of what `validate` said - and the reason is on the line after it.
    first = LEASE_HELD.splitlines()[0]
    check(BP.retry_reason(BP.DID_NOT_RUN, first + "\n" + LEASE_HELD) == BP.HELD,
          "the lease held by another chat is waited out")
    check(BP.retry_reason(BP.DID_NOT_RUN, first) == BP.HELD,
          "and so is the opening's first line alone - all the wrapper ever saw")
    busy = OPENING % BUSY
    check(BP.retry_reason(BP.DID_NOT_RUN, busy.splitlines()[0] + "\n" + busy) == BP.BUSY,
          "a busy Revit is BUSY, though its refusal opens the same way")

    # A RECORD WAS WRITTEN AND A PHASE WAS REFUSED - judged as without the flag.
    cases = [
        ("the positive refused model_in_use",
         {"phases": [phase("positive", "model_in_use", MODEL_HELD)]}, BP.DID_NOT_RUN, BP.HELD),
        ("the positive refused revit_busy",
         {"phases": [phase("positive", "revit_busy", BUSY)]}, BP.DID_NOT_RUN, BP.BUSY),
        ("the negative refused model_in_use",
         {"phases": [phase("positive", provides={"found": "3"}),
                     phase("negative", "model_in_use", MODEL_HELD)]}, BP.NO_NEGATIVE, BP.HELD),
        ("the negative refused session_in_use",
         {"phases": [phase("positive", provides={"found": "3"}),
                     phase("negative", "session_in_use", "refused")]}, BP.NO_NEGATIVE, BP.HELD),
        ("the negative refused revit_busy",
         {"phases": [phase("positive", provides={"found": "3"}),
                     phase("negative", "revit_busy", BUSY)]}, BP.NO_NEGATIVE, BP.BUSY),
        ("a value the contract asks for, never given",
         {"phases": [phase("positive", "needs_request_values",
                           "this needs 'categoryName'")]}, BP.DID_NOT_RUN, None),
        ("a pass",
         {"phases": [phase("positive", provides={"found": "3"}),
                     phase("negative", provides={"found": "0"})]}, BP.PASS, None),
        # JUDGED, SO NEVER ASKED AGAIN. The positive found nothing before the
        # negative was refused: that is a finding about the arrangement, and
        # the held negative rides along in its detail.
        ("a positive that found nothing, the negative held",
         {"phases": [phase("positive", provides={"found": "0"}),
                     phase("negative", "model_in_use", MODEL_HELD)]}, BP.POSITIVE_EMPTY, None),
    ]
    for label, rec, expected_verdict, expected_reason in cases:
        verdict, why = BP.judge(rec, frag)
        if expected_verdict is not None:
            check(verdict == expected_verdict,
                  "%s reads %s (%s)" % (label, expected_verdict, verdict))
        else:
            check(verdict not in BP.NOTHING_JUDGED,
                  "%s is judged - %s" % (label, verdict))
        check(BP.retry_reason(verdict, why) == expected_reason,
              "%s: asked again as %s" % (label, expected_reason))

    for verdict in (BP.TIMEOUT, BP.POSITIVE_EMPTY, BP.NEG_NOT_EMPTY, BP.PASS):
        check(BP.retry_reason(verdict, LEASE_HELD + BUSY) is None,
              "%s is never asked again, whatever the text says" % verdict)


def _printed_by(function, *args):
    """What `function` prints, as `validate` would show it to batch-prove."""
    import contextlib
    out = io.StringIO()
    with contextlib.redirect_stdout(out):
        function(*args)
    return out.getvalue()


def _run_one_saying(output):
    """`run_one` on a `validate` that printed OUTPUT and wrote no record.

    The run-records folder is a scratch one for the call, because `run_one`
    deletes the record it is about to ask for before it asks."""
    class Said(object):
        returncode = 1
        stdout = output.encode("utf-8")

    job = {"fragment": "note-then-refusal-sample", "setup": [], "keep-chain": False,
           "set": {}, "negative-set": {}, "setup-set": {}, "negative-setup-set": {},
           "write": True, "cross": None, "in": None, "negative-in": None,
           "expect": None, "timeout": 60, "note": None}
    runs = tempfile.mkdtemp(prefix="heron-batch-runs-")
    real = (BP.RUNS, BP.subprocess.run)
    BP.RUNS = runs
    BP.subprocess.run = lambda *a, **k: Said()
    try:
        record_, verdict, why = BP.run_one(job, dict(os.environ), session="35160")
    finally:
        BP.RUNS, BP.subprocess.run = real
        shutil.rmtree(runs, ignore_errors=True)
    return record_, verdict, why


def test_a_did_not_run_reason_is_the_refusal_not_a_note_above_it():
    """ROW 5b-1942. Seen on the owner's PC on 2026-11-21: `--session 35160`,
    not unattended, reported `DID NOT RUN  convert-to-flex-duct  'ductType' is
    not this fragment's - setup step create-mep-runs takes it` - the note
    `report_undeclared` prints before Revit is touched, which never refuses
    (row 5b-228). The refusal was the lease, printed under it, and the same job
    PASSED under --unattended once the lease lapsed. `run_one` took the first
    line `validate` printed as the reason.

    The notes here are not typed: they are what the client's own
    `report_undeclared` prints, so a note reworded there is still a note here.
    """
    print("DID NOT RUN gives the refusal as its reason, never a note printed above it")
    notes = {
        "a value a setup step takes": _printed_by(
            BP.BRIDGE.report_undeclared, "convert-to-flex-duct",
            [{"name": "ductType", "value": "Default"}],
            [{"name": "flexType", "type": "string", "source": "request"}],
            {"ductType": "create-mep-runs"}),
        "a value nothing declares": _printed_by(
            BP.BRIDGE.report_undeclared, "convert-to-flex-duct",
            [{"name": "maxSteps", "value": "200"}],
            [{"name": "flexType", "type": "string", "source": "request"}]),
        "a value nothing declares, on a card that takes none": _printed_by(
            BP.BRIDGE.report_undeclared, "convert-to-flex-duct",
            [{"name": "maxSteps", "value": "200"}], []),
    }
    for label, note in sorted(notes.items()):
        check(note.strip() != "", "the client still prints a note for %s" % label)

    lease = LEASE_HELD.splitlines()[1].strip()
    refusals = [
        ("the lease held by another chat", LEASE_HELD, lease),
        ("a model held by another chat", OPENING % MODEL_HELD, MODEL_HELD),
        ("a busy Revit", OPENING % BUSY, BUSY),
        ("no Revit connected",
         "No Revit is connected. Press Heron on the ribbon to connect first.\n",
         "No Revit is connected. Press Heron on the ribbon to connect first."),
    ]
    for label, note in sorted(notes.items()):
        for what, refusal, reason in refusals:
            _, verdict, why = _run_one_saying(note + refusal)
            check(verdict == BP.DID_NOT_RUN,
                  "%s under %s: DID NOT RUN (%s)" % (what, label, verdict))
            check(why == reason,
                  "%s under %s: the reason is the refusal, not the note - %r"
                  % (what, label, why))

    # THE RETRY RULE STILL READS THE REASON ALONE, so a refusal that is now the
    # reason is waited out on its own words - not only on the transcript.
    _, verdict, why = _run_one_saying(notes["a value a setup step takes"] + LEASE_HELD)
    check(BP.retry_reason(verdict, why) == BP.HELD,
          "the lease, as the reason alone, is still waited out (%r)"
          % BP.retry_reason(verdict, why))
    _, verdict, why = _run_one_saying(notes["a value a setup step takes"]
                                      + OPENING % BUSY)
    check(BP.retry_reason(verdict, why) == BP.BUSY,
          "a busy Revit, as the reason alone, is still BUSY (%r)"
          % BP.retry_reason(verdict, why))

    # AN OPENING REFUSAL THAT NAMES NO HOLDER keeps its heading with its reason,
    # so the line still says what was being asked when Revit said no.
    _, _, why = _run_one_saying(OPENING % "Revit did not answer at all.")
    check(why == "Could not identify the active model: Revit did not answer at all.",
          "an opening refusal reads as the heading and its reason - %r" % why)

    # NOTHING BUT A NOTE is still reported, and called a note, never a refusal.
    _, verdict, why = _run_one_saying(notes["a value a setup step takes"])
    check(verdict == BP.DID_NOT_RUN and "ductType" in (why or "")
          and "only a note" in (why or ""),
          "a run that printed only a note says so - %r" % why)
    _, _, why = _run_one_saying("")
    check(why == "validate recorded nothing and said nothing",
          "and one that printed nothing still says that - %r" % why)


def test_unattended_waits_and_stops_at_the_limit():
    print("--unattended waits 30 s when held, 10 s when busy, and gives up at the limit")
    import argparse
    args = argparse.Namespace(session="4242", verbose=False, release=None)
    job = {"fragment": "unattended-sample", "expect": None}
    real_prove = BP.prove
    try:
        def scripted(answers):
            calls = []

            def fake(job, library, env, args, transcript=None):
                said, verdict, why = answers[min(len(calls), len(answers) - 1)]
                calls.append(1)
                if transcript is not None and said:
                    transcript.append(said)
                return verdict, why
            return fake, calls

        lease = (LEASE_HELD, BP.DID_NOT_RUN, LEASE_HELD.splitlines()[0])
        busy = (OPENING % BUSY, BP.DID_NOT_RUN, "Could not identify the active model:")
        passed = ("", BP.PASS, "positive: found 3")

        waits, closed = [], []
        BP.prove, calls = scripted([lease, lease, passed])
        verdict, why, tries = BP.prove_unattended(
            job, {}, {}, args, wait=waits.append,
            close=lambda pids: closed.append(pids) or [])
        check((verdict, tries) == (BP.PASS, 3) and waits == [30, 30] and not closed,
              "held twice, then a pass: three tries, two 30 s waits, nothing closed "
              "(%s, %d, %s)" % (verdict, tries, waits))

        waits, closed = [], []
        BP.prove, calls = scripted([busy, passed])
        verdict, why, tries = BP.prove_unattended(
            job, {}, {}, args, wait=waits.append,
            close=lambda pids: closed.append(pids) or ["closed it"])
        check((verdict, tries) == (BP.PASS, 2) and waits == [10] and closed == [[4242]],
              "busy once: the closer is asked about Revit 4242 alone, one 10 s wait "
              "(%s, %d, %s, %s)" % (verdict, tries, waits, closed))

        waits = []
        BP.prove, calls = scripted([lease])
        verdict, why, tries = BP.prove_unattended(
            job, {}, {}, args, wait=waits.append, close=lambda pids: [],
            attempts=BP.ATTEMPTS)
        check(tries == BP.ATTEMPTS == len(calls) and len(waits) == BP.ATTEMPTS - 1,
              "held every time: %d tries and no more" % BP.ATTEMPTS)
        check(verdict == BP.DID_NOT_RUN and why == LEASE_HELD.splitlines()[0],
              "and the last try's own verdict stands: %s %s" % (verdict, why))

        waits = []
        BP.prove, calls = scripted([("", BP.POSITIVE_EMPTY, "found 0")])
        verdict, _, tries = BP.prove_unattended(job, {}, {}, args, wait=waits.append)
        check((verdict, tries, waits) == (BP.POSITIVE_EMPTY, 1, []),
              "a finding is reported at once, never asked again")

        def broken(*a, **k):
            raise ValueError("a record nobody could read")
        BP.prove = broken
        verdict, why, tries = BP.prove_unattended(job, {}, {}, args, wait=waits.append)
        check(verdict == BP.DID_NOT_RUN and "ValueError" in why and tries == 1,
              "a job that raises is that job's DID NOT RUN, not the night's end: %s" % why)
    finally:
        BP.prove = real_prove


def test_the_closer_closes_revits_memory_warning_and_nothing_else():
    print("The closer posts WM_CLOSE to the memory warning alone, and prints the rest")
    warning = BP.MEMORY_WARNING
    check(warning == "Virtual Memory - High Usage",
          "it is looking for Revit's own title: %s" % warning)
    windows = [
        {"hwnd": 1, "pid": 4242, "name": warning, "owned": True},
        {"hwnd": 2, "pid": 4242, "name": KEEP_TITLE, "owned": True},
        {"hwnd": 3, "pid": 4242, "name": warning.lower(), "owned": True},
        {"hwnd": 4, "pid": 4242, "name": warning + " (2)", "owned": True},
        {"hwnd": 5, "pid": 9999, "name": warning, "owned": True},
        {"hwnd": 6, "pid": 4242, "owned": False,
         "name": "Autodesk Revit 2020 - [Materials IA Test - Floor Plan: Level 1]"},
        {"hwnd": 7, "pid": 4242, "name": "", "owned": True},
    ]
    posted = []
    lines = BP.close_memory_warning([4242], windows=windows,
                                    post=lambda hwnd: posted.append(hwnd) or True)
    check(posted == [1], "WM_CLOSE went to the exact warning on Revit 4242 alone: %s" % posted)
    check(any(line.startswith("closed") and warning in line for line in lines),
          "and it says so")
    for name in (KEEP_TITLE, warning.lower(), warning + " (2)"):
        check(any("left as it is" in line and '"%s"' % name in line for line in lines),
              "%s is left open and printed for a person" % name)
    check(not any("9999" in line for line in lines),
          "another process's windows are neither closed nor printed")

    posted = []
    lines = BP.close_memory_warning([4242], windows=windows[1:2],
                                    post=lambda hwnd: posted.append(hwnd) or True)
    check(not posted and any("nothing was closed" in line for line in lines),
          "with only the Keep or Discard box up, nothing is closed")

    if not BP.ON_WINDOWS:
        lines = BP.close_memory_warning([4242])
        check(lines and lines[0].startswith("not on Windows"),
              "off Windows it says so and closes nothing: %s" % lines)


def test_the_log_has_one_line_per_fragment():
    print("The log gets the time, the fragment, its verdict and why's first line")
    workspace = tempfile.mkdtemp(prefix="heron-batch-log-")
    try:
        log = os.path.join(workspace, "logs", "batch-prove.log")
        BP.append_log(log, BP.fragment_line(
            "set-railing-type", BP.DID_NOT_RUN, LEASE_HELD, tries=3),
            when="2026-10-23 03:14:07")
        BP.append_log(log, BP.fragment_line(
            "read-room-tags", BP.PASS, u"positive: names R�om 1"),
            when="2026-10-23 03:15:00")
        lines = io.open(log, encoding="utf-8").read().splitlines()
        check(lines[0] == ("2026-10-23 03:14:07  set-railing-type  DID NOT RUN  "
                           "Could not identify the active model:  (after 3 tries)"),
              "one line, the first line of why, and the tries: %s" % lines[0])
        check(len(lines) == 2 and u"�" in lines[1] and "(after" not in lines[1],
              "a U+FFFD from Revit is written, not a crash; one try says nothing")
    finally:
        shutil.rmtree(workspace)


def test_an_unattended_batch_logs_reports_and_hands_back_each_fragment():
    print("An unattended batch: a line and a report after each fragment, models handed back")
    library = {"night-one": FakeFragment("night-one", [{"name": "found", "role": "result"}]),
               "night-two": FakeFragment("night-two", [{"name": "found", "role": "result"}]),
               "night-done": FakeFragment("night-done", [], status="PROVEN")}
    workspace = tempfile.mkdtemp(prefix="heron-batch-night-")
    real = (BP.prove, BP.HF.load_all, BP.free_models, BP.HELD_WAIT)
    real_client = BP.BRIDGE.CLIENT_ID
    freed, seen, job_ids, handback_ids = [], [], [], []
    try:
        job_file = os.path.join(workspace, "night.yaml")
        with io.open(job_file, "w", encoding="utf-8") as fh:
            fh.write(u"defaults:\n  set: {a: 1}\n  negative-set: {a: 2}\n"
                     u"jobs:\n  - fragment: night-one\n  - fragment: night-done\n"
                     u"  - fragment: night-two\n")
        answers = {"night-one": [(LEASE_HELD, BP.DID_NOT_RUN, "Could not identify the active model:"),
                                 ("", BP.PASS, "positive: found 3")],
                   "night-two": [("", BP.POSITIVE_EMPTY, "found 0")]}

        def fake(job, lib, env, args, transcript=None):
            job_ids.append(env.get("HERON_CLIENT_ID"))
            said, verdict, why = answers[job["fragment"]].pop(0)
            if transcript is not None and said:
                transcript.append(said)
            report = os.path.join(workspace, "findings.json")
            if os.path.isfile(report):
                seen.append(len(json.loads(io.open(report, encoding="utf-8").read())["results"]))
            return verdict, why

        BP.prove = fake
        BP.HF.load_all = lambda *a, **k: (dict(library), [])
        def hand_back(conversation, session=None):
            freed.append(conversation)
            handback_ids.append(BP.BRIDGE.CLIENT_ID)

        BP.free_models = hand_back
        BP.BRIDGE.CLIENT_ID = "a-random-id-from-import"
        BP.HELD_WAIT = 0
        log = os.path.join(workspace, "night.log")
        report = os.path.join(workspace, "findings.json")
        code = BP.main([job_file, "--unattended", "--log", log, "--report", report])

        lines = io.open(log, encoding="utf-8").read().splitlines()
        check(code == 0, "the batch exits 0 (%s)" % code)
        check(len(lines) == 5 and "3 job(s), unattended" in lines[0]
              and lines[-1].split("  ", 1)[1].startswith("finished:"),
              "the log opens, has one line per fragment, and closes: %d line(s)" % len(lines))
        check("night-one  PASS" in lines[1] and "(after 2 tries)" in lines[1],
              "a fragment that waited once says so: %s" % lines[1])
        check("night-done  ALREADY" in lines[2],
              "a fragment never sent still has its line: %s" % lines[2])
        check(len(freed) == 3 and len(set(freed)) == 1,
              "models handed back after each sent fragment and at the end: %d" % len(freed))
        check(seen == [2],
              "the report held the first two fragments before the third ran: %s" % seen)
        # Row 5b-1656: the hand-back between fragments was sent under the id fixed
        # at import - a random one - and took the lease the next job needed.
        check(job_ids and set(handback_ids) == set(job_ids) and len(set(job_ids)) == 1,
              "the hand-back is sent under the jobs' own client id: jobs %s, hand-back %s"
              % (sorted(set(job_ids)), sorted(set(handback_ids))))
        findings = json.loads(io.open(report, encoding="utf-8").read())
        check(findings["finished"] and findings["unattended"]
              and [r["verdict"] for r in findings["results"]]
              == [BP.PASS, BP.ALREADY, BP.POSITIVE_EMPTY],
              "and the last report is the whole night, marked finished")
    finally:
        BP.prove, BP.HF.load_all, BP.free_models, BP.HELD_WAIT = real
        BP.BRIDGE.CLIENT_ID = real_client
        shutil.rmtree(workspace)


def test_a_run_that_would_replace_a_record_or_an_unsigned_draft_says_so_first():
    print("A real run names the run record and unsigned draft it would replace, and stops")
    # Row 5b-1978: one run record and one proof draft are kept per card, so a
    # second leg, a second job file or a draft from a KEPT run was replaced by
    # the next run and nothing said so.
    library = {"leg-card": FakeFragment("leg-card", [{"name": "found", "role": "result"}]),
               "fresh-card": FakeFragment("fresh-card", [{"name": "found", "role": "result"}]),
               "twice-card": FakeFragment("twice-card", [{"name": "found", "role": "result"}]),
               "done-card": FakeFragment("done-card", [], status="PROVEN")}
    workspace = tempfile.mkdtemp(prefix="heron-batch-replace-")
    real = (BP.prove, BP.HF.load_all, BP.free_models, BP.RUNS, BP.HV.DRAFTS_DIR)
    sent = []
    try:
        runs = os.path.join(workspace, "runs")
        os.makedirs(runs)
        BP.RUNS, BP.HV.DRAFTS_DIR = runs, workspace
        for name in ("leg-card.json", "done-card.json"):
            io.open(os.path.join(runs, name), "w").write(u"{}")
        io.open(os.path.join(workspace, "leg-card.yaml"), "w").write(u"draft: 1\n")

        job_file = os.path.join(workspace, "legs.yaml")
        with io.open(job_file, "w", encoding="utf-8") as fh:
            fh.write(u"defaults:\n  set: {a: 1}\n  negative-set: {a: 2}\n"
                     u"jobs:\n  - fragment: leg-card\n  - fragment: fresh-card\n"
                     u"  - fragment: done-card\n  - fragment: twice-card\n"
                     u"  - fragment: twice-card\n")

        def fake(job, lib, env, args, transcript=None):
            sent.append(job["fragment"])
            return BP.PASS, "positive: found 3"

        BP.prove = fake
        BP.HF.load_all = lambda *a, **k: (dict(library), [])
        BP.free_models = lambda conversation, session=None: None

        found = BP.would_replace(BP.read_jobs(job_file)[0], library)
        names = dict((n, " ".join(w)) for n, w in found)
        check(sorted(names) == ["leg-card", "twice-card"],
              "only a runnable card with something there, or named twice, is listed: %s"
              % sorted(names))
        check("runs" in names["leg-card"] and "leg-card.json" in names["leg-card"]
              and "proof draft" in names["leg-card"] and "unsigned" in names["leg-card"],
              "a record and an unsigned draft are each named (%s)" % names["leg-card"])
        check("job 4" in names["twice-card"],
              "a card named twice in one file names the earlier job, by its place (%s)"
              % names["twice-card"])
        check("done-card" not in names,
              "a finished card is never sent, so it replaces nothing")
        real_refusal, BP.job_refusal = BP.job_refusal, lambda *a, **k: (None, None)
        try:
            # --release's names are <card>@<year>: the proof's own record is not in the way.
            released = BP.would_replace(BP.read_jobs(job_file)[0], library, "2025")
        finally:
            BP.job_refusal = real_refusal
        check([n for n, _ in released] == ["twice-card"],
              "with --release the names are <card>@<year>, and a record of the "
              "proof's own is not in the way: %s" % [n for n, _ in released])

        out = io.StringIO()
        import contextlib
        with contextlib.redirect_stdout(out):
            code = BP.main([job_file])
        said = out.getvalue()
        check(code == 1 and not sent,
              "a real run with something to replace stops and sends nothing "
              "(exit %s, sent %s)" % (code, sent))
        check("REPLACE" in said and "leg-card" in said and "twice-card" in said
              and "--replace" in said and "Nothing was sent to Revit" in said,
              "and says by name what, and how to go on")

        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            BP.main([job_file, "--dry-run"])
        check("REPLACE" in out.getvalue() and "unless `--replace` is given" in out.getvalue()
              and not sent,
              "a dry run says the same, goes on, and still sends nothing")

        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            code = BP.main([job_file, "--replace"])
        check(sent == ["leg-card", "fresh-card", "twice-card", "twice-card"]
              and "going on" in out.getvalue(),
              "--replace goes on, and runs the cards: %s" % sent)

        del sent[:]
        for leftover in os.listdir(runs):
            os.remove(os.path.join(runs, leftover))
        os.remove(os.path.join(workspace, "leg-card.yaml"))
        single = os.path.join(workspace, "single.yaml")
        with io.open(single, "w", encoding="utf-8") as fh:
            fh.write(u"defaults:\n  set: {a: 1}\n  negative-set: {a: 2}\n"
                     u"jobs:\n  - fragment: leg-card\n  - fragment: fresh-card\n")
        with contextlib.redirect_stdout(io.StringIO()):
            code = BP.main([single])
        check(sent == ["leg-card", "fresh-card"] and code == 0,
              "with nothing there a batch runs as it always did: %s" % sent)
    finally:
        BP.prove, BP.HF.load_all, BP.free_models, BP.RUNS, BP.HV.DRAFTS_DIR = real
        shutil.rmtree(workspace)


def test_the_three_jobs_with_a_negative_that_is_not_a_different_case_are_gone():
    print("The three old job files no longer arrange a negative that is the same case")
    # Row 5b-1977: three older job files arranged a negative that made the same
    # thing as the positive and still dry-ran WOULD RUN. They are removed from
    # those files, and the replacement files name the same cards.
    wrong = [("p1102-round7-arch-2026-11-02.yaml", "convert-cad-to-directshape",
              "fix-p1102-arch-revit2020-2026-11-21.yaml"),
             ("sweep-project1.yaml", "create-workset-3d-views",
              "fix-project1-work-revit2024-2026-11-21.yaml"),
             ("p1102-round2-reads-2026-11-02.yaml", "describe-blank-parameters",
              "fix-p1102-mep-revit2020-2026-11-21.yaml")]
    folder = os.path.join(ROOT, "tools", "jobs")
    for old, card, fixed in wrong:
        old_jobs, old_problems = BP.read_jobs(os.path.join(folder, old))
        new_jobs, new_problems = BP.read_jobs(os.path.join(folder, fixed))
        check(not old_problems and card not in [j["fragment"] for j in old_jobs],
              "%s no longer holds %s" % (old, card))
        check(not new_problems and card in [j["fragment"] for j in new_jobs],
              "and %s does" % fixed)

    # The shape of each wrong one, read off the replacement: no negative that
    # clears a value, none that shares the positive's `category` with the
    # selection's.
    jobs, _ = BP.read_jobs(os.path.join(folder, "fix-project1-work-revit2024-2026-11-21.yaml"))
    job = [j for j in jobs if j["fragment"] == "create-workset-3d-views"][0]
    check(job["negative-in"] and job["negative-set"].get("namePrefix")
          == job["set"].get("namePrefix") != "",
          "create-workset-3d-views' negative is another model, never a cleared prefix")
    jobs, _ = BP.read_jobs(os.path.join(folder, "fix-p1102-arch-revit2020-2026-11-21.yaml"))
    job = [j for j in jobs if j["fragment"] == "convert-cad-to-directshape"][0]
    check(job["set"].get("category") == "Generic Models"
          and "category" not in (job["setup-set"] or {})
          and (job["setup-set"] or {}).get("categoryName") == "Roofing Detail.dwg",
          "convert-cad-to-directshape keeps the import's name and the shapes' category apart")


def test_every_marker_is_still_what_its_source_prints():
    print("Every marker --unattended reads is still in the file that prints it")
    sources = {
        "in use by another chat": [
            os.path.join(ROOT, "platform", "Heron.Core", "HeronLease.cs"),
            os.path.join(ROOT, "revit", "Heron.Revit.Addin", "HeronModelHold.cs")],
        "session_in_use": [os.path.join(ROOT, "revit", "Heron.Bridge", "BridgeServer.cs")],
        "model_in_use": [os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitOperations.cs")],
        "Could not identify the active model": [
            os.path.join(ROOT, "mcp", "client", "heron_bridge_client.py")],
        "revit_busy": [os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitDispatcher.cs")],
        "Revit is busy": [os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitDispatcher.cs")],
        KEEP_TITLE: [os.path.join(ROOT, "revit", "Heron.Revit.Addin", "HeronKeepQuestion.cs")],
    }
    markers = set(BP.HELD_ELSEWHERE) | set(BP.REVIT_BUSY)
    check(markers <= set(sources), "every marker has a source to check against")
    for marker, paths in sorted(sources.items()):
        for path in paths:
            text = io.open(path, encoding="utf-8").read()
            check(marker in text, "%r is printed by %s" % (marker, os.path.basename(path)))
    for sentence, marker in ((LEASE_HELD, "in use by another chat"),
                             (MODEL_HELD, "in use by another chat"), (BUSY, "Revit is busy")):
        check(marker in sentence, "the test's own copy carries %r" % marker)


class StandInRevit(object):
    """A connected Revit that runs nothing and writes down what it was asked."""

    pid = 4242

    def __init__(self, revit_version):
        self.revit_version = revit_version
        self.sent = []
        self.closed = False

    def request(self, op, **kwargs):
        self.sent.append(op)
        return {"ok": False, "message": "a stand-in Revit - nothing runs here"}

    def release(self):
        pass

    def close(self):
        self.closed = True


def test_a_card_is_not_sent_to_a_release_it_leaves_out():
    print("A card is not sent to a Revit release its own `revit:` list leaves out")
    # Row 5b-1403. `report-analytical-model` (2023 on) and `attach-walls` (2025
    # on) were sent to Revit 2020: the dry run said WOULD RUN, and each spent a
    # compile to come back `compile_failed`, which the card had already said.
    import contextlib
    import heron_bridge_client as CLIENT

    # ASK BEFORE CALLING - heron-ship 2a. None of these names exists on the
    # code as it stood, and a traceback would replace every failure below.
    releases = getattr(CLIENT, "fragment_releases", None)
    rule = getattr(CLIENT, "excluded_release_refusal", None)
    batch_rule = getattr(BP, "connected_refusal", None)
    check(releases is not None, "the client reads a card's `revit:` list")
    check(rule is not None, "the client has a refusal for a release the card leaves out")
    check(batch_rule is not None, "the runner asks it before a job is sent")
    check(REAL_CONNECTED_RELEASE is not None, "the runner asks which Revit is connected")
    if releases is None:
        releases = lambda path: None                       # noqa: E731
    if rule is None:
        rule = lambda root, name, revit_version: None      # noqa: E731
    if batch_rule is None:
        batch_rule = lambda frag, connected: (None, None)  # noqa: E731

    late = FakeFragment("late-sample", [{"name": "found", "role": "result"}])
    card = os.path.join(late.folder, "fragment.yaml")
    with io.open(card, "a", encoding="utf-8") as fh:
        fh.write(u'revit: ["2023", "2024", "2025"]\n')
    silent = FakeFragment("silent-sample", [{"name": "found", "role": "result"}])

    check(releases(card) == ["2023", "2024", "2025"],
          "the list is read off the card: %r" % (releases(card),))
    check(releases(os.path.join(silent.folder, "fragment.yaml")) is None,
          "a card with no `revit:` line reads as None, not as an empty list")

    said = rule(CARDS, "late-sample", "2020") or ""
    check(said != "", "Revit 2020 is refused for a card that starts at 2023")
    check("late-sample" in said and "2020" in said,
          "the refusal names the card and the connected release: %r" % said[:90])
    check("2023, 2024, 2025" in said, "and the card's own releases")
    # THE WORDS ARE EXACT. To know the release, both callers have pinged the
    # Revits in the address book - so "Nothing was sent to Revit", which this
    # refusal said at first, was untrue of the run that printed it. It says
    # what was NOT done, and the one thing that was asked.
    check("No fragment was sent to Revit" in said
          and "nothing in a model was read or changed" in said,
          "and says no fragment was sent and nothing in a model was read or changed")
    check("Nothing was sent to Revit" not in said and "asked only whether it is there" in said,
          "without claiming nothing was sent - Revit was asked whether it is there")
    check(not [m for m in tuple(BP.HELD_ELSEWHERE) + tuple(BP.REVIT_BUSY) if m in said],
          "and --unattended does not read it as a reason to ask again")
    check(rule(CARDS, "late-sample", "2024") is None,
          "a release the card lists is not refused")
    check(rule(CARDS, "late-sample", None) is None
          and rule(CARDS, "late-sample", "") is None,
          "no Revit to name is not a refusal - nothing is guessed")
    check(rule(CARDS, "silent-sample", "2020") is None,
          "a card whose list cannot be read is not refused on a guess")

    verdict, why = batch_rule(late, "2020")
    check(verdict == BP.REFUSED and "2023, 2024, 2025" in (why or ""),
          "the runner's verdict is REFUSED, with the client's words (%s)" % verdict)
    check(batch_rule(late, "2025") == (None, None), "and nothing for a release it lists")
    check(batch_rule(late, None) == (None, None), "and nothing when no Revit is known")

    # WHICH REVIT - the real function, on a list in place of the address book.
    # One Revit is the answer; two are a question unless --session names one;
    # none, or an address book that cannot be read, is "not known".
    if REAL_CONNECTED_RELEASE is not None:
        old, new = StandInRevit("2020"), StandInRevit("2025")
        new.pid = 5151
        real_discover = BP.BRIDGE.discover
        try:
            for live, session, want, what in (
                    ([old], None, "2020", "one Revit connected is the one"),
                    ([old, new], None, None, "two and no --session is not known"),
                    ([old, new], "5151", "2025", "two and --session is the one named"),
                    ([old], "9999", None, "a --session that is not connected is not known"),
                    ([], None, None, "no Revit connected is not known")):
                for one in (old, new):
                    one.sent, one.closed = [], False
                BP.BRIDGE.discover = lambda prune=True, live=live: (list(live), [], [], [])
                got = REAL_CONNECTED_RELEASE(session)
                check(got == want, "%s (%r)" % (what, got))
                check(all(one.closed for one in live) and not any(one.sent for one in live),
                      "  every bridge it opened is closed, and nothing was asked of one")

            def broken(prune=True):
                raise OSError("the address book could not be read")
            BP.BRIDGE.discover = broken
            check(REAL_CONNECTED_RELEASE(None) is None,
                  "an address book that cannot be read costs the answer, not the batch")
        finally:
            BP.BRIDGE.discover = real_discover

    # THE BATCH ITSELF: the dry run no longer says WOULD RUN, the real run
    # hands nothing to `validate`, and a job the connected Revit can take is
    # still runnable. The Revit is a stand-in - nothing here reaches a pipe.
    sent, asked = [], []
    real = (BP.run_one, BP.HF.load_all, BP.free_models, BP.connected_release)
    workspace = tempfile.mkdtemp(prefix="heron-batch-")
    try:
        job_file = os.path.join(workspace, "release.yaml")
        with io.open(job_file, "w", encoding="utf-8") as fh:
            fh.write(u"defaults:\n  set: {a: 1}\n  negative-set: {a: 2}\n"
                     u"jobs:\n  - fragment: late-sample\n  - fragment: silent-sample\n")
        BP.HF.load_all = lambda *a, **k: ({"x": late, "y": silent}, [])
        BP.run_one = lambda job, *a, **k: sent.append(job["fragment"]) or (
            None, BP.DID_NOT_RUN, "")
        BP.free_models = lambda conversation, session=None: None
        BP.connected_release = lambda session=None: asked.append(session) or "2020"
        for flags in (["--dry-run"], []):
            sent[:], asked[:] = [], []
            report = os.path.join(workspace, "findings.json")
            printed = io.StringIO()
            with contextlib.redirect_stdout(printed):
                code = BP.main([job_file, "--report", report, "--session", "4242"]
                               + flags)
            findings = json.loads(io.open(report, encoding="utf-8").read())
            label = "dry run" if flags else "real run"
            if flags:
                # WHAT THE DRY RUN SAYS OF ITSELF. It printed "nothing will be
                # sent to Revit" and "Nothing was sent to Revit" while pinging
                # every Revit in the address book: the words are held to what
                # the run does.
                said_of_itself = " ".join(printed.getvalue().lower().split())
                check("nothing will be sent to revit" not in said_of_itself
                      and "dry run. nothing was sent to revit" not in said_of_itself,
                      "a dry run that asked which Revit is connected does not say "
                      "nothing was sent")
                check("no fragment is run" in said_of_itself
                      and "nothing in a model is read or changed" in said_of_itself,
                      "its mode line says what is not done: no fragment run, nothing "
                      "in a model read or changed")
                check("ping" in said_of_itself and "whether it is there" in said_of_itself,
                      "and what is asked of Revit: whether it is there, a ping")
                check("no fragment was run" in said_of_itself
                      and "was asked one thing, once: whether it is there" in said_of_itself,
                      "and its closing line says the same of what it did")
            verdicts = [r["verdict"] for r in findings["results"]]
            check(verdicts[:1] == [BP.REFUSED],
                  "the %s reports REFUSED for the card that leaves 2020 out (%s)"
                  % (label, verdicts[:1]))
            check("2020" in (findings["results"][0]["why"] or ""),
                  "the %s names the connected release" % label)
            check(verdicts[1:] == [BP.WOULD_RUN if flags else BP.DID_NOT_RUN],
                  "the %s still takes the job the connected Revit can run (%s)"
                  % (label, verdicts[1:]))
            check(code == 1, "the %s exits 1 - the job file cannot run as written (%s)"
                  % (label, code))
            check("late-sample" not in sent,
                  "the %s never hands the refused card to `validate`" % label)
            check(asked == ["4242"],
                  "the %s asks which Revit is connected once, for the pinned session: %s"
                  % (label, asked))

        # A DRY RUN WITH NOTHING RUNNABLE ASKS NOTHING, AND MAY SAY SO. Only
        # finished work in the file: no job gets as far as the question, so
        # "Nothing was sent to Revit" is true of this run and is still said.
        done = FakeFragment("done-sample", [], status="PROVEN")
        BP.HF.load_all = lambda *a, **k: ({"z": done}, [])
        with io.open(job_file, "w", encoding="utf-8") as fh:
            fh.write(u"defaults:\n  set: {a: 1}\n  negative-set: {a: 2}\n"
                     u"jobs:\n  - fragment: done-sample\n")
        asked[:] = []
        printed = io.StringIO()
        with contextlib.redirect_stdout(printed):
            BP.main([job_file, "--dry-run"])
        check(asked == [], "a dry run with no runnable job asks no Revit anything: %s" % asked)
        check("Dry run. Nothing was sent to Revit" in printed.getvalue()
              and "was asked one thing" not in printed.getvalue(),
              "and its closing line says nothing was sent - true of that run")
    finally:
        BP.run_one, BP.HF.load_all, BP.free_models, BP.connected_release = real

    # AND `validate` ITSELF, which the batch runs and a person runs by hand:
    # refused once the Revit is bound and before anything is asked of it. The
    # card is the library's own - a DRAFT at READ that leaves a release out -
    # derived, so it cannot go stale.
    found, _ = HF.load_all()
    span = set(year for frag in found.values() for year in frag.supported)
    partial = sorted((frag for frag in found.values()
                      if frag.status == "DRAFT" and frag.data.get("risk") == "READ"
                      and frag.supported and span - set(frag.supported)),
                     key=lambda frag: frag.slug)
    check(len(partial) > 0,
          "the library has a DRAFT read that leaves a release out (%d)" % len(partial))
    saved = (CLIENT.refuse_off_windows, CLIENT.discover, CLIENT._prompt)
    try:
        CLIENT.refuse_off_windows = lambda: False
        CLIENT._prompt = lambda: ""
        for frag in partial[:1]:
            left_out = sorted(span - set(frag.supported))[0]
            for version, refused in ((left_out, True), (frag.supported[0], False)):
                revit = StandInRevit(version)
                CLIENT.discover = lambda prune=True, revit=revit: ([revit], [], [], [])
                out = io.StringIO()
                with contextlib.redirect_stdout(out):
                    code = CLIENT.cmd_validate(
                        frag.slug, out=os.path.join(workspace, "never-written.json"))
                if not refused:
                    check(revit.sent[:1] == ["count_elements"],
                          "validate on Revit %s, which the card lists, goes on to "
                          "Revit: %s" % (version, revit.sent[:1]))
                    continue
                check(revit.sent == [],
                      "validate %s on Revit %s asks nothing of Revit: %s"
                      % (frag.slug, version, revit.sent))
                check(code == 2, "and exits 2, a refusal (%s)" % code)
                check(version in out.getvalue()
                      and ", ".join(frag.supported) in out.getvalue(),
                      "naming the connected release and the card's own")
                check(revit.closed, "and closes the bridge it opened")
    finally:
        CLIENT.refuse_off_windows, CLIENT.discover, CLIENT._prompt = saved
        shutil.rmtree(workspace)


def test_a_long_run_is_told_to_restart_revit():
    """Row 5b-1110: about 110 jobs on one Revit 2020 filled its memory, the
    last jobs failed and the chat crashed. Until what holds the memory is
    found, a job file longer than the row's safe stretch says, before it
    starts, to restart Revit part-way. A short one says nothing."""
    print("A long run is told to restart Revit part-way (row 5b-1110)")
    limit = BP.LONG_RUN_JOBS
    check(BP.long_run_advice(limit) is None,
          "a run of %d jobs adds no line" % limit)
    line = BP.long_run_advice(limit + 1) or ""
    check("5b-1110" in line and "restart Revit" in line,
          "a run of %d jobs names the row and says to restart Revit (%r)" % (limit + 1, line))
    check(str(limit) in line, "and says after how many jobs (%r)" % line)


def main():
    for test in (test_unreadable_is_not_evidence_of_work,
                 test_a_flag_that_flips_is_evidence_and_one_that_does_not_is_not,
                 test_a_thing_made_is_evidence_when_it_appears,
                 test_a_sentence_result_is_read_as_found_or_nothing,
                 test_counts_and_ids_read_as_they_did,
                 test_a_work_counter_is_not_a_finding,
                 test_a_working_positive_passes_and_a_full_one_is_named,
                 test_expect_beats_the_patterns,
                 test_the_negative_is_still_judged,
                 test_the_positive_is_reported_first,
                 test_no_reply_is_reported_as_a_timeout,
                 test_every_proven_fragment_in_the_library_is_refused,
                 test_a_job_with_no_negative_arrangement_is_refused,
                 test_a_negative_that_would_hand_the_chain_the_wrong_values_is_refused,
                 test_a_leg_that_would_leave_a_value_unbound_is_refused,
                 test_a_retired_card_is_refused_naming_its_successor,
                 test_a_retired_setup_step_is_refused_naming_its_successor,
                 test_a_need_only_another_fragment_can_fill_must_be_filled_by_the_setup,
                 test_the_job_file_is_checked_against_the_contract,
                 test_a_value_still_reading_fill_in_is_refused,
                 test_an_admin_or_publish_fragment_is_never_sent_by_a_batch,
                 test_defaults_merge_key_by_key,
                 test_the_command_line_is_one_the_client_actually_parses,
                 test_a_value_with_a_space_is_quoted_when_printed,
                 test_unattended_asks_again_only_when_revit_was_never_reached,
                 test_a_did_not_run_reason_is_the_refusal_not_a_note_above_it,
                 test_unattended_waits_and_stops_at_the_limit,
                 test_the_closer_closes_revits_memory_warning_and_nothing_else,
                 test_the_log_has_one_line_per_fragment,
                 test_an_angle_bracket_placeholder_and_a_repeated_key_are_refused,
                 test_an_unattended_batch_logs_reports_and_hands_back_each_fragment,
                 test_a_run_that_would_replace_a_record_or_an_unsigned_draft_says_so_first,
                 test_the_three_jobs_with_a_negative_that_is_not_a_different_case_are_gone,
                 test_every_marker_is_still_what_its_source_prints,
                 test_a_card_is_not_sent_to_a_release_it_leaves_out,
                 test_a_long_run_is_told_to_restart_revit):
        test()
        print("")

    shutil.rmtree(CARDS, ignore_errors=True)

    # ROW 5b-1510, ASKED LAST: every case has run by now.
    print("No case reached the Revit on this PC (row 5b-1510)")
    touched = WATCH.touched()
    check(not touched, "nothing listed the real discovery folder or opened a Revit's pipe (%s)"
          % LIVE_GUARD.summary(touched))
    check(len(HANDED_BACK) > 0,
          "and every real run's hand-back went to the stand-in (%d)" % len(HANDED_BACK))
    print("")

    if FAILURES:
        print("%d failure(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("The batch runner judges both halves, and refuses finished work.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
