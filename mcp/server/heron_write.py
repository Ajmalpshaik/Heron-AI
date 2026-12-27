#!/usr/bin/env python3
# Heron-Agent:  HERON-SES-PIN-005, HERON-KRN-HUM-018, HERON-MCP-SEC-011
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  bridge
# See docs/29-metadata-standard.md

"""
The conversation half of writing to a model.

Step 5 settled WHICH REVIT this chat is talking to. That is only half the
question, and Golden Rule 20 is about the other half: one Revit can hold
several projects open at once, and which one is in front changes the moment
the user clicks another window. A binding that stops at the session lets a
change land in the wrong building with every step individually correct.

So there are two pins, not one:

    SESSION   heron_session.py, Step 5   which Revit
    DOCUMENT  this file, Step 6          which model inside it

And there are two halves to the approval, deliberately in different places:

    THE MODEL'S HALF   RevitWrite, in the add-in. Holds the real preview,
                       re-counts against the live model immediately before
                       writing, and refuses if anything moved. It is the only
                       side that can see the model, so it is the only side
                       whose agreement means anything.

    THE CHAT'S HALF    here. Remembers what the USER was actually shown, so
                       an approval cannot be applied to something they never
                       saw. It is the only side that can see the conversation.

Neither is sufficient alone. The add-in cannot know whether a person read the
sentence; the chat cannot know whether the model has changed underneath it.
"""

import os
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "client"))

import heron_bridge_client as bridge          # noqa: E402

# --------------------------------------------------------------------- units

# Only units a modeller on this project actually says, and each one exact.
#
# Feet and inches are deliberately absent. Revit's internal unit is feet, so
# accepting them here would put the one number a user might mean in imperial
# right next to the one number the API means in imperial - and a mix-up
# between those two is a factor of 304.8 applied to a real model.
_UNITS = {
    "mm": 1.0,
    "millimetre": 1.0, "millimetres": 1.0,
    "millimeter": 1.0, "millimeters": 1.0,
    "cm": 10.0,
    "centimetre": 10.0, "centimetres": 10.0,
    "centimeter": 10.0, "centimeters": 10.0,
    "m": 1000.0,
    "metre": 1000.0, "metres": 1000.0,
    "meter": 1000.0, "meters": 1000.0,
}

# The same ceiling the Kernel enforces (HeronUnits.MaxMillimetres): 100 km.
# Checked on both sides on purpose - this side to say something useful to a
# person, the far side because the wire is not a place to extend trust.
MAX_MM = 100.0 * 1000.0 * 1000.0

_NUMBER = re.compile(r"^([+-]?(?:\d+\.?\d*|\.\d+))\s*([a-zA-Z]*)$")

# A comma used to GROUP THOUSANDS, and nothing else: one to three digits, then
# one or more groups of exactly three. "1,000" and "1,234,567.5" match; "1,5"
# and "2,54" do not, because those are a decimal comma or a typo and this
# function is not allowed to decide which.
_THOUSANDS = re.compile(r"^[+-]?\d{1,3}(?:,\d{3})+(?:\.\d+)?\s*[a-zA-Z]*$")


class BadDistance(Exception):
    """Not a distance Heron will act on, with the reason in the message."""


def parse_millimetres(text):
    """
    A distance as a person writes it, to a number of millimetres.

    Accepts "200", "200mm", "200 mm", "-50", "0.5 m", "20 cm". A bare number
    is millimetres, which is the house convention and what the user says.

    REFUSES rather than guesses, every time. A distance is the one input here
    that becomes a physical change to a building, and the failure mode of
    guessing is not an error message - it is a model that moved by a thousand
    times what was meant, and looks fine until somebody measures it.
    """
    if text is None:
        raise BadDistance("No distance was given. Say how far, like '200 mm'.")

    raw = str(text).strip()
    if not raw:
        raise BadDistance("No distance was given. Say how far, like '200 mm'.")

    # A COMMA IS NOT ALWAYS A THOUSANDS SEPARATOR, AND DELETING IT COSTS A
    # FACTOR OF TEN. This line used to be `.replace(",", "")` unconditionally,
    # so "1,5 m" - one and a half metres to most of Europe, and to plenty of
    # engineers on a Qatar job - became "15 m". Measured 2026-09-21:
    #
    #     "1,5 m"  -> 15000.0 mm        "1.5 m" -> 1500.0 mm      ten times
    #     "0,5 m"  ->  5000.0 mm        "0.5 m" ->  500.0 mm      ten times
    #     "2,54 cm"-> 2540.0 mm
    #
    # It passed every check below it: in range, not zero, not NaN. The only
    # thing between that and a real move was whether the user re-read their own
    # number in the preview. This function's own docstring names the failure -
    # "a model that moved by a thousand times what was meant, and looks fine
    # until somebody measures it" - and the comma was how it got there.
    #
    # A comma grouping thousands is unambiguous and still accepted; anything
    # else is REFUSED rather than guessed, which is this file's whole rule.
    # FRAGMENT-ISSUES section 5b, row 24.
    if "," in raw:
        if _THOUSANDS.match(raw):
            raw = raw.replace(",", "")
        else:
            raise BadDistance(
                "'%s' has a comma in it and Heron will not guess what it means. "
                "A comma is a decimal point in some countries and a thousands "
                "separator in others, and the difference is ten times the move. "
                "Write it with a point - '1.5 m' - or say it in millimetres." % text)

    cleaned = raw

    match = _NUMBER.match(cleaned)
    if not match:
        raise BadDistance(
            "'%s' is not a distance Heron can read. Try a number of millimetres, "
            "like '200 mm'." % text)

    number, unit = match.group(1), match.group(2).lower()

    if unit and unit not in _UNITS:
        if unit in ("ft", "feet", "foot", "in", "inch", "inches", "'", '"'):
            raise BadDistance(
                "Heron works in millimetres here, not feet or inches. Say it in mm - "
                "'200 mm' - so there is no doubt which unit the model moves by.")
        raise BadDistance(
            "Heron does not know the unit '%s'. Use mm, cm or m." % unit)

    try:
        millimetres = float(number) * _UNITS.get(unit or "mm", 1.0)
    except (ValueError, OverflowError):
        raise BadDistance("'%s' is not a distance Heron can read." % text)

    # float('nan') and float('inf') cannot reach here through the regex, but
    # the check stays: this value is one step from a transaction, and the cost
    # of the check is nothing against the cost of being wrong.
    if millimetres != millimetres or millimetres in (float("inf"), float("-inf")):
        raise BadDistance("'%s' is not a distance Heron can read." % text)

    if abs(millimetres) > MAX_MM:
        raise BadDistance(
            "%s is further than Heron will move anything in one go. If that is really "
            "what you meant, do it in smaller steps." % describe(millimetres))

    if abs(millimetres) < 0.001:
        raise BadDistance(
            "Moving something by zero would change nothing. Say how far to move it.")

    return millimetres


def describe(millimetres):
    """A distance written the way the user wrote it back to them: always mm."""
    rounded = round(millimetres, 3)
    if rounded == int(rounded):
        return "%d mm" % int(rounded)
    return ("%.3f" % rounded).rstrip("0").rstrip(".") + " mm"


def describe_vertical(millimetres):
    """
    A vertical move as a modeller says it: "up 200 mm", "down 50 mm".

    THE SIGN IS NOT THE READER'S JOB. The caller used to write " up " itself
    and pass the signed number to describe(), so asking to lower something
    produced *"This would move 9 ducts up -50 mm"*. It did the right thing and
    described it the way a programmer would.

    Mirrors HeronUnits.DescribeVerticalMove on the C# side, which words the
    same move in the add-in's own reply and in Revit's undo history. The two
    have to agree: the user reads the preview here and the undo entry there,
    about one operation.

    Zero keeps no direction - "0 mm" moves nowhere, and claiming "up" would
    name a direction the move does not have.
    """
    rounded = round(millimetres, 3)
    if rounded == 0:
        return describe(0)
    if rounded < 0:
        return "down " + describe(-millimetres)
    return "up " + describe(millimetres)


def skipped_sentence(count, reasons, done):
    """
    What a move left alone, under the reasons it was left alone for.

    REASONS is the reply's `skipReasons` - RevitWrite's Skips.Why(), which
    names only the reasons that happened: pinned, owned by someone else,
    changed in central since this copy reloaded, deleted in central. The chat
    used to print "pinned, or owned by another user" for all four, so an
    element skipped because central had moved on was reported under two
    reasons it did not have (row 5b-158). An add-in not yet redeployed sends
    no reasons, and keeps the sentence it always had.
    """
    verb = "were" if done else "would be"
    why = reasons or "pinned, or owned by another user"
    return "%s %s skipped - %s." % ("{:,}".format(count), verb, why)


# ----------------------------------------------------------- document pinning


def reported_elsewhere(capability, reply):
    """
    The write path's own words for the pin's refusal (FRAGMENT-ISSUES
    5b-1135): what the add-in reported doing, and that Heron is not showing
    it as this chat's.

    revit_change asks the pin about the REPLY, so by then the change has been
    sent and the add-in has answered. Today's add-in refuses a different model
    before its transaction group opens, and a write is aimed at the pinned
    model by name (D-74), so this is reached only behind an add-in too old to
    read `expectProject` - and there it follows a change that may have been
    KEPT. The verdict is the add-in's, whole and never shortened: it is the
    only side that saw whether the group held. Pure, so
    tests/test_document_pin.py runs it.
    """
    reply = reply if isinstance(reply, dict) else {}
    where = reply.get("document") or "the model in front"
    verdict = str(reply.get("verdict") or "").strip()
    did = ("The add-in reported: %s" % verdict if verdict else
           "The add-in did not say whether anything was kept.")
    return ("%s WAS SENT before Heron could tell, and it ran in %s. %s Heron is not "
            "showing that as this chat's work. Look at %s in Revit before anything "
            "else - a change kept there is one entry in that model's undo list."
            % (capability or "The change", where, did, where))


def undo_sent_elsewhere(reply):
    """
    The pin's refusal after `revit_undo_last`, in the shape 5b-1135 gave the
    write path (FRAGMENT-ISSUES 5b-1604): Revit's Undo WAS sent, and in which
    model.

    revit_undo_last asks the pin about the REPLY, so by then the add-in has
    answered `ok` - it posted Undo. Today's add-in refuses a model that is not
    the pinned one before it posts anything, so this is reached only behind an
    add-in that does not make that check - and there it followed an Undo that
    Revit has run by now. It ended "Nothing has been sent to Revit", which was
    false about the one thing a modeller needs to know: that their own last
    change in another model may be what went. Pure, so
    tests/test_document_pin.py runs it.
    """
    reply = reply if isinstance(reply, dict) else {}
    where = reply.get("document") or "the model in front"
    what = str(reply.get("undoing") or "").strip()
    for_what = (" The add-in reported it was for '%s'." % what) if what else ""
    return ("Revit's Undo WAS SENT before Heron could tell, in %s, and Revit runs it "
            "at once.%s Heron is not showing that as this chat's work. Look at %s in "
            "Revit before anything else: Ctrl+Y (Redo) there puts back what that Undo "
            "took." % (where, for_what, where))


# What the add-in's undo guard held straight after a keep (`undoState` on the
# kept reply, D-157), each to the one line a kept reply ends on. A state not
# here - and no state at all, from an add-in older than the field - says
# nothing: whether Heron can undo it is then not known, and is not guessed.
_UNDO_LINES = {
    "onTop": "To take this back: revit_undo_last sends Revit's own Undo for it, "
             "while Heron has seen nothing else change this model.",
    "nothing": "Nothing to take back: Revit counted no change from this job, so "
               "revit_undo_last would refuse - Ctrl+Z now may undo whatever was "
               "done before it.",
    "unsure": "Heron cannot take this back itself: revit_undo_last would refuse - "
              "%s. Revit's own undo list is the way.",
}

# The unsure line's ending when the reply does not show the job on that list
# (bridge.on_undo_list): the modeller is sent to look, never to press.
_UNDO_LIST_IS_THE_WAY = "Revit's own undo list is the way."
_LOOK_AT_THE_UNDO_LIST = ("This reply does not show anything of it on Revit's undo list: look "
                          "there before pressing Ctrl+Z, which could take back earlier work.")

# AND UNDER ANY OF THEM AFTER A PUBLISH JOB: "take this back" is of the model.
_SENT_OUT_STANDS = ("What this job wrote outside the model - a file, a save or a sync - stands: "
                    "no Undo takes it back.")

# What the unsure line says when the add-in gives no reason of its own.
_UNDO_UNSURE = "Heron missed something in this model"


def undo_line(reply, sent_out=False):
    """The line a KEPT reply ends on, saying whether Heron can still undo the
    change and naming the tool that does - or None when the add-in did not say
    (an add-in from before D-157's field). `sent_out` is a Publish job, whose
    file, save or sync no Undo reaches. Pure, so the suites call it."""
    line = _undo_state_line(reply, sent_out)
    return "%s %s" % (line, _SENT_OUT_STANDS) if line and sent_out else line


def _undo_state_line(reply, sent_out):
    if not isinstance(reply, dict):
        return None
    line = _UNDO_LINES.get(reply.get("undoState"))
    if line is None or "%s" not in line:
        return line
    # THE GUARD'S OWN REASON (`undoWhy`), so an Undo still outstanding is
    # said as what it is and not as "Heron missed something". One line:
    # the reason is the add-in's text, and nothing in it may start another.
    why = " ".join(str(reply.get("undoWhy") or "").split()).rstrip(".")
    if not bridge.on_undo_list(reply, sent_out):
        line = line.replace(_UNDO_LIST_IS_THE_WAY, _LOOK_AT_THE_UNDO_LIST)
    return line % (why or _UNDO_UNSURE)


class DocumentPin(object):
    """
    Document Pinning Agent. Which MODEL this chat is working on, inside the
    Revit session it is bound to.

    GOLDEN RULE 20, and the reason it exists is worth keeping in front of
    whoever edits this: every step can be individually correct and the change
    still lands in the wrong building. Nobody makes a mistake. The user clicks
    another open project between two messages, and Heron - following the
    active window, as every Revit tool does by default - does exactly what it
    was told, somewhere else.

    So the pin is set the first time this chat sees a document, and after that
    a DIFFERENT document is a refusal, not a silent retarget.
    """

    # The identity fields the add-in can send, MOST SPECIFIC FIRST, each with
    # the prefix its collapsed key carries. Read in this order everywhere, so
    # "which of these do both sides have" is one question with one answer.
    #
    # `creationGuid` IS THE MODEL'S OWN ID, and it replaced `projectKey` here
    # (FRAGMENT-ISSUES 5b-324, D-113). `projectKey` is the UniqueId of the
    # Project Information element, which a new project inherits from its
    # TEMPLATE: measured 2026-10-06, "Heron loads test" reported the same one
    # Project1, Project2 and PIPE.rvt had on 2026-09-15, while its
    # Document.CreationGUID was its own - and the 18 projects on the owner's
    # disk made from that template each carry a different one. Comparing the
    # shared id decided two of them were ONE model: a chat pinned to one read
    # the other, took its name, and filed its loads under the first one's.
    #
    # A model's CreationGUID follows it through Save As and a renamed file,
    # which is what the shared id was believed to do. So does a COPY's - two
    # copies of one model open at once still read as one here, as they did
    # before (5b-324 says so); a write is aimed at the pinned PATH (D-74), so
    # it still lands in the file the chat was pointed at.
    _FIELDS = (("creationGuid", "model:"),
               ("documentPath", "path:"),
               ("document", "title:"))

    # Sent beside the identity and kept with it, but never compared as
    # identity: the shared id is what the add-in's expectProject guard checks,
    # and what answers kept before D-113 were filed under (heron_earlier).
    _ALSO_KEPT = ("projectKey",)

    def __init__(self):
        self._key = None
        self._title = None
        # EVERY identity field of the pinned document, not just the winning
        # one. See check() for why keeping only the winner was the bug.
        self._seen = {}
        self._no_file = False

    @property
    def key(self):
        """The STABLE identity, which is what a scope store is named after.

        `title` is for showing a person which model is pinned. It is NOT
        identity - this class's own docstring says so, and says why: two Revit
        sessions here really did have two documents both called Project1.
        Three brain tools were passing `title` into `open_scope`'s
        `project_key` slot anyway, so a project store was named after a display
        name that changes when somebody renames a file. Found by a review
        2026-09-11, in the class written to prevent exactly this.
        """
        return self._key

    @property
    def project_key(self):
        """The key a PROJECT KNOWLEDGE STORE may be named after, or None.

        Deliberately narrower than `key`. A pin only has to tell two open
        models apart, so a path or a title will do; a store's NAME has to
        survive the file being renamed and must never be shared with a
        different model. The model's own id, Document.CreationGUID, does both,
        so only that is returned here.

        IT WAS THE PROJECT INFORMATION UniqueId UNTIL 5b-324, and this
        docstring said that id did both. It does not: a new project inherits
        it from its template, so every model made from one template shared
        one store - measured 2026-10-06, when "Heron loads test" was given
        Project2's design weather, set points and profiles without a question
        (D-113). That id is still on the pin, as `project_information_id`,
        and names no store.

        None means "not known yet", and every caller must treat it as a
        question to ask rather than a scope to skip: skipping the project
        store silently answers a project question out of the company standard
        and says nothing about it. It is ALSO None on Revit 2020 to 2023,
        which have no CreationGUID, and with an add-in older than D-113 -
        nothing is kept for such a model, rather than kept where every
        template-born project would find it.
        """
        if self._key and self._key.startswith("model:"):
            return self._key[len("model:"):]
        return None

    @property
    def project_information_id(self):
        """The UniqueId of the pinned model's Project Information element, as
        the add-in sent it in `projectKey` - or None.

        NOT AN IDENTITY, and named for what it is so nobody takes it for one:
        a new project inherits it from its template (5b-324). It is kept for
        two jobs only. The add-in's expectProject guard compares it, so it is
        what the server sends there (D-74 says that guard is no longer what
        keeps a write in the right model). And answers kept before D-113 were
        filed under it, so it is how heron_earlier finds them - to ASK about
        them, never to use them.
        """
        return self._seen.get("projectKey")

    @property
    def is_pinned(self):
        return self._key is not None

    def forget(self):
        self._key = None
        self._title = None
        self._seen = {}
        self._no_file = False

    @staticmethod
    def key_of(reply):
        """
        A document's identity as the add-in reports it.

        Title alone is NOT identity, and that is not theoretical here: the
        first live run of the selection tool had two Revit sessions with a
        model called Project1 open in each. The path distinguishes saved
        models; an unsaved one falls back to the title and is pinned as
        loosely as it deserves.

        `creationGuid` IS PREFERRED AND IT IS THE ONLY ONE A KNOWLEDGE SCOPE
        MAY BE NAMED AFTER (D-113). This returned a path-based key once, and
        three brain tools handed it to `open_scope`, so a project store was
        named after a FILE NAME: rename the file and the knowledge is gone.
        Found by a review 2026-09-11, and fixed by sending `projectKey`, the
        Project Information UniqueId - which turned out to be the TEMPLATE's,
        shared by every model made from it (5b-324, measured 2026-10-06). The
        model's own id, Document.CreationGUID, is what was meant all along.

        THE PATH AND TITLE FALLBACKS STAY, FOR PINNING ONLY. Golden Rule 20
        needs to tell two open models apart and any stable string does that.
        Naming a STORE is a different question with a stricter answer, which
        is why `project_key` above returns only the first of these.
        """
        seen = DocumentPin.identity_of(reply)
        for field, prefix in DocumentPin._FIELDS:
            if field in seen:
                return prefix + seen[field]
        return None

    @staticmethod
    def identity_of(reply):
        """
        EVERY identity field the add-in sent, by name. Missing ones absent.

        `key_of` collapses these to one string and throws the rest away, which
        is right for naming a thing and wrong for comparing two of them - see
        check(). A field sent as JSON null (Json.Str writes `"documentPath":
        null` for an unsaved model) names nothing, so it is absent here; that it
        WAS sent is read by _has_no_file. The shared
        `projectKey` is collected too, and never compared (_ALSO_KEPT).
        """
        if not reply:
            return {}
        found = {}
        names = [field for field, _ in DocumentPin._FIELDS] + list(DocumentPin._ALSO_KEPT)
        for field in names:
            value = reply.get(field)
            if value:
                found[field] = str(value)
        return found

    def _common(self, seen):
        """
        The most specific identity BOTH the pin and this reply carry, or None.

        This is the whole fix. Comparing collapsed keys compares whatever each
        side happened to win with, so one document answered for twice can
        produce two different strings.
        """
        for field, _ in self._FIELDS:
            if field in self._seen and field in seen:
                return field
        return None

    def _has_no_file(self, reply, field):
        """
        Is this the pinned FILE's title on a model that has no file?

        AN EMPTY PATH THAT WAS SENT IS AN ANSWER. The add-in sends
        `documentPath` in every reply that names the model, null for one never
        saved or detached, and leaves the field out when Revit would not give
        the path. A model saved to a file does not lose it while it is open, so
        a chat pinned to a file and a reply that says "no file" are about two
        models, whatever title they share. Before Revit 2024, and for every
        family, the title was all that was compared, and they passed as one.

        ASKED ONLY WHERE THE TITLE WOULD DECIDE (`field`): the model's own id,
        where both sides have it, still does. ONE WAY ONLY: a chat pinned to a
        model with no file is not refused when that model is saved. And a reply
        with no such field - an add-in older than it - has not answered.
        """
        return (field == "document" and bool(self._seen.get("documentPath"))
                and self._says_no_file(reply))

    @staticmethod
    def _says_no_file(reply):
        """Did this reply say that its model has no file? Not when it left the field out."""
        return "documentPath" in reply and not reply["documentPath"]

    @staticmethod
    def _same(field, held, seen):
        """
        Do two values of one identity field name the same thing?

        A PATH IS COMPARED WITHOUT ITS CAPITALS, as Windows does and as the
        add-in does when it looks for the pinned file (RevitFragment.Run). A
        file closed and opened again through a path typed another way is the
        same file; two files in two folders still differ.
        """
        if field == "documentPath":
            return held.lower() == seen.lower()
        return held == seen

    def check(self, reply, did=None, unsent=None):
        """
        Pin on first sight; afterwards, refuse a different document.

        Returns None when it is safe to carry on, or the refusal to show the
        user. Never raises: the caller is usually mid-sentence to a person.

        IT IS ASKED OF A REPLY, SO REVIT HAS ALREADY BEEN ASKED AND HAS
        ANSWERED (FRAGMENT-ISSUES 5b-594, 5b-1135). Both refusals ended
        "Nothing has been sent to Revit" until 2026-11-11, which was false
        every time this could run: the request had been sent, and only its
        answer was being withheld. So the refusal says that - Heron asked,
        Revit answered from the other model, and the answer is not shown. It
        does NOT say nothing changed: a tool that selects or isolates has
        acted by then, and says so itself. `did` is the write path's own
        sentence in place of that one (`reported_elsewhere`): what the add-in
        reported doing.

        `unsent` IS FOR A CALLER THAT ASKS BEFORE A CHANGE - the move's
        preview, the dashboard's Colour. Only a read has gone, and the change
        it was for has not: that caller says so in one plain sentence, added
        after the read's. "Nothing has been sent to Revit" used to say it for
        them, and was true of the change though never of the read.

        IT COMPARES LIKE WITH LIKE, WHICH IT DID NOT USED TO. The version
        before this one compared the collapsed keys `key_of` builds, so the
        answer depended on which fields a given reply happened to include
        rather than on which model it was about. Every operation sends
        `projectKey` except the fragment reply, which sent the title alone -
        so a chat pinned "project:<uid>" by any read tool, then read
        "title:Project1" back off every revit_change, and refused the write
        with a sentence naming THE SAME MODEL on both sides of the "but".
        revit_use_this_model could not clear it either: it repins from
        count_elements, which sends the key again. Reported 2026-09-15,
        against an unsaved model, where there was no path to stand in for the
        missing key. RevitFragment.Report now sends the identity like every
        other op; this side no longer depends on it having remembered to.

        THE GUARD IS NOT LOOSENED. Where both sides name a project key, that
        is still what decides; where both name a path, that is. A different
        one is still a refusal. What changes is only the case where one side
        did not say - and there the strongest thing both DID say answers,
        which is exactly the strength the protocol actually carried.
        """
        seen = self.identity_of(reply)
        if not seen:
            return None                     # nothing to pin against; say nothing

        title = reply.get("document") or "the open model"

        if self._key is None:
            self._seen = dict(seen)
            self._no_file = self._says_no_file(reply)
            self._key = self.key_of(reply)
            self._title = title
            return None

        field = self._common(seen)

        # A DIFFERENT SHARED ID STILL PROVES A DIFFERENT MODEL. The same one
        # proves nothing - every model made from one template carries it
        # (5b-324) - but two different ones cannot be one model, so it stays
        # as a refusal and only as one. Dropping it from the comparison let a
        # reply with no path and another model's id through on the title
        # alone; found by the review of this change, 2026-10-06.
        was_id, now_id = self._seen.get("projectKey"), seen.get("projectKey")
        other_id = bool(was_id and now_id and was_id != now_id)

        if field is None and not other_id:
            # Nothing in common, so nothing to disagree about. The same
            # silence as an unidentifiable reply above, for the same reason:
            # a refusal nobody could act on is worse than none.
            return None

        if field is not None and not other_id and not self._has_no_file(reply, field) \
                and self._same(field, self._seen[field], seen[field]):
            self._title = title             # a save can rename it; same document

            # WHAT A MATCH MAY TEACH THE PIN. Matching on a project key or a
            # path means this IS the same model, so a field this reply adds
            # can be believed - and a pin that started loose becomes one a
            # knowledge store may be named after. Matching on the title alone
            # proves nothing of the kind: two open models called Project1 is
            # the case this class exists for. So a title match is enough to
            # let the work through and never enough to name a store (D-33).
            if field != "document":
                for name, value in seen.items():
                    self._seen.setdefault(name, value)
                self._key = self.key_of(self._seen)
            return None

        was, now = self._title, title

        # WHAT HAPPENED, WHICH IS NEVER "NOTHING WAS SENT" (5b-1135): the
        # caller's own sentence on the write path, and otherwise the one thing
        # true of every reply this is asked about.
        after = did or (
            "Heron had already asked Revit, and Revit answered from %s. Heron is not "
            "showing that answer, because it is not about the model this chat works on."
            % ("the model in front" if was == now else now))
        if unsent and not did:
            after = "%s %s" % (after, unsent)

        # "HERON WILL NOT CHANGE A MODEL YOU DID NOT POINT IT AT" IS A PROMISE
        # ONLY BEFORE A CHANGE. After one - `did` - the add-in may have kept it
        # in the other model, so the promise is not made beside that report.
        promise = "" if did else " Heron will not change a model you did not point it at."

        # Deliberately does NOT say "click back to it". From here Heron cannot
        # tell whether the old model is still open or has been closed, and
        # sending someone to look for a model that is no longer there - at the
        # moment they are already unsure what just happened to their work - is
        # worse than saying less. The add-in CAN tell the two apart and does so
        # when it matters, which is at the point of writing (RevitWrite).
        if was == now:
            # A TRUE REFUSAL THAT READS LIKE THE BUG ABOVE. Two open models
            # really can share a name - it is why this class prefers a key to
            # a title - and then naming each side identifies neither. "Go back
            # to Project1" would be an instruction the user cannot carry out,
            # so this wording does not give it.
            return ("This chat has been working on a model called %s, and the model in "
                    "front in Revit now is a DIFFERENT one with the same name.%s\n\n"
                    "%s Bring back the one you were "
                    "working on, or say 'use this model' to move this chat onto the "
                    "one in front deliberately." % (was, promise, after))

        return ("This chat has been working on %s, but %s is in front in Revit now.%s"
                "\n\n"
                "%s Go back to %s if you meant that one, "
                "or say 'use this model' to move this chat onto %s deliberately."
                % (was, now, promise, after, was, now))

    @property
    def title(self):
        """The pinned document's name, or None when nothing is pinned.

        Public because the Context Manager needs it: docs/19 s1 lists "what
        project is active" as part of the situation, and the packet said
        "project: none named" on every request until this existed - while the
        add-in had known the name since the first count_elements. Read-only, so
        reading it can never move the pin.
        """
        return self._title

    @property
    def document_path(self):
        """The pinned document's file path, or None for an unsaved model.

        Public for the same reason `title` is, and for one more: a write is now
        AIMED at the pinned document rather than at whatever is in front, and a
        path is the one identity that tells two open models apart when they
        share a name. `title` alone cannot - this class exists because two
        sessions really did have a model called Project1 open in each.

        NOT `project_key`, deliberately, and that is the lesson of E11. What
        the add-in sent as the project key was `ProjectInformation.UniqueId`,
        which is inherited from the TEMPLATE: two blank projects and an
        unrelated model in another Revit release were all measured reporting
        the same one (NEEDS-CHECKING, Group E). This said it named a knowledge
        store well; it did not, for the same reason (5b-324, D-113). The
        model's own id that replaced it still cannot pick a document out of a
        list: two copies of one model open at once share it.
        """
        return self._seen.get("documentPath")

    @property
    def no_file(self):
        """
        True when the pinned model said it has no file, and none is known since.

        A request sends it on (row 5b-2398), so the add-in does not take a saved
        model of the same title for this one. Once a reply matched on the model's
        own id brings a path, or Heron's own Save As moved the pin, there is a
        file. A match on the title alone brings none: that may be another model.
        """
        return self._no_file and not self.document_path

    def repin(self, reply):
        """Move the pin, deliberately, because the user said so."""
        self._no_file = self._says_no_file(reply or {})
        self._seen = self.identity_of(reply)
        self._key = self.key_of(reply)
        self._title = reply.get("document") if reply else None
        return self._title

    def follow_save_as(self, reply):
        """
        Move the pin to the model's new name after a Save As THIS RUN DID of
        the pinned model, and return that name - or None, and the pin stays.

        OPEN-QUESTIONS Q-69, the owner's third point (answered 2026-11-16). A
        Save As renames the model. On Revit 2020 to 2023 - no CreationGUID -
        and for every family, a model never saved is pinned by its TITLE alone,
        so the reply after the save would read as ANOTHER model, and every call
        after it would be refused until the modeller said "use this model".

        SO IT FOLLOWS ONLY WHAT THE REPLY SAYS THIS RUN DID. The add-in builds
        the reply's identity before it saves - the model as the change was made
        - and puts the save's own result in `save`: kind "saveAs", done, and
        the new `document`, `documentPath` and `creationGuid`. The pin moves
        only when that reply names the PINNED model, on the strongest field
        both carry, and the save says it was done. A title match is enough
        here, though it is never enough to name a store: the request was AIMED
        at the pinned title, and the add-in refuses a title two open models
        share rather than pick one. Anything else - a plain Save, a Save As not
        done, a reply about another model, nothing pinned yet - moves nothing.

        It is `repin`, called by the one thing allowed to stand in for the
        user's word here: the add-in's report of the act the user asked for.
        """
        save = reply.get("save") if isinstance(reply, dict) else None
        if not isinstance(save, dict) or save.get("kind") != "saveAs" \
                or save.get("done") is not True:
            return None
        if self._key is None:
            return None
        before = self.identity_of(reply)
        field = self._common(before)
        if field is None or self._has_no_file(reply, field) \
                or not self._same(field, self._seen[field], before[field]):
            return None
        was_id, now_id = self._seen.get("projectKey"), before.get("projectKey")
        if was_id and now_id and was_id != now_id:
            return None
        title, path = save.get("document"), save.get("documentPath")
        if not title or not path:
            return None
        moved = dict(self._seen)
        moved["document"] = str(title)
        moved["documentPath"] = str(path)
        if save.get("creationGuid"):
            moved["creationGuid"] = str(save["creationGuid"])
        return self.repin(moved)


def after_close(reply):
    """
    The lines that say what the close after the run did - D-230: a test model
    this chat made, closed WITHOUT SAVING only after the modeller pressed
    "Close without saving" in Revit's own box. The words are the add-in's
    (`close.said`), the one side that saw whether Revit closed it. No `close`
    block in the reply: no lines.
    """
    close = reply.get("close") if isinstance(reply, dict) else None
    if not isinstance(close, dict):
        return []
    said = close.get("said")
    if said:
        return ["", str(said)]
    if close.get("closed") is True:
        return ["", "CLOSED WITHOUT SAVING. Its unsaved changes are gone; its file is as it "
                    "was last saved."]
    return ["", "NOTHING CLOSED. Revit's Heron did not say why."]


def after_save(pin, reply):
    """
    (reply, lines): what a change's reply says its SAVE did, and the reply as
    the rest of revit_change should read it - Q-69, answered 2026-11-16, and
    D-171: a save follows a Keep and a preview, never a Discard, and on a
    preview the change is rolled back while the save is not.

    THE WORDS ARE THE ADD-IN'S (`save.said`), as the verdict is: it is the one
    side that saw whether Revit saved. One line is added here only when the
    add-in sent none, and then only what is true of every save it reports done
    - that it cannot be undone.

    AFTER A SAVE AS THIS RUN DID, the pin follows the model to its new name
    (DocumentPin.follow_save_as), and the reply handed back names the model by
    that name and file - so nothing after this reads a model just saved as one
    that has never been. When the pin cannot follow, it stays, and the line
    says how the modeller moves the chat. No save in the reply: the reply
    unchanged and no lines.
    """
    save = reply.get("save") if isinstance(reply, dict) else None
    if not isinstance(save, dict):
        return reply, []

    lines = [""]
    said = save.get("said")
    if said:
        lines.append(str(said))
    elif save.get("done") is True and save.get("preview") is True:
        # D-171: A PREVIEW SAVES TOO, and the reply must never let "rolled back"
        # be read as "nothing changed on disk".
        lines.append("THE CHANGE WAS ROLLED BACK, AND THE SAVE WAS DONE - the model was saved "
                     "as it is now, without the change. A save cannot be undone.")
    elif save.get("done") is True:
        lines.append("SAVED. A save cannot be undone: Ctrl+Z takes back the change, never the "
                     "save.")
    else:
        lines.append("NOT SAVED. Revit's Heron did not say why.")

    if save.get("kind") == "saveAs" and save.get("done") is True:
        moved = pin.follow_save_as(reply)
        if moved:
            reply = dict(reply)
            for field in ("document", "documentPath", "creationGuid"):
                if save.get(field):
                    reply[field] = save[field]
            lines.append("This chat now works on %s, at %s: the Save As was this run's, of the "
                         "model this chat was pointed at, so Heron followed it - the same model "
                         "under its new name, not a different one (Q-69)."
                         % (moved, save.get("documentPath")))
        else:
            lines.append("This chat is still pointed at %s: Heron could not show that the model "
                         "saved as %s is the one this chat works on, so it did not follow the "
                         "new name. Say 'use this model' to move this chat onto it deliberately."
                         % (pin.title or "the model it was working on",
                            save.get("document") or "the new file"))
    return reply, lines


# THE ADD-IN'S SENTENCE FOR A KEPT CHANGE BESIDE A SAVE - HeronTrial.cs,
# After.Itself(), word for word, which says it only of a run Revit counted a
# change in. An add-in from before 2026-12-26 said it of every kept run
# (RevitFragmentSave.cs, ChangeState). tests/test_save_after_group.py reads it
# out of that file, so the two cannot drift apart unnoticed.
KEPT_CHANGE_SENTENCE = "The change itself was kept - one Ctrl+Z in Revit undoes it."
NO_UNDO_SENTENCE = ("Nothing in the model changed in this run, so there is nothing to undo - "
                    "do not press Ctrl+Z for it.")
# And the add-in's when Revit's own report of the run did not reach it: the door
# may still know that nothing was done, and then it is not left beside that.
NOT_TOLD_SENTENCE = ("Revit did not tell Heron whether this run changed anything in the model, so "
                     "look at Revit's Undo list before you press Ctrl+Z.")


def no_undo_after_empty_keep(word, lines):
    """
    What the save did, as after_save gave it - with the add-in's "The change
    itself was kept - one Ctrl+Z in Revit undoes it." said as NO_UNDO_SENTENCE
    when the door called this kept run NOTHING CHANGED or REFUSED. Row 5b-2289:
    on 2026-12-03 a SAVE_DOCUMENT that closed a family with no unsaved changes
    was NOTHING CHANGED, its verdict said "Do not press Ctrl+Z for it", and its
    save line then said one Ctrl+Z undoes it. The add-in knows only that the
    group was kept; the word is the door's (heron_server_core.kept_nothing,
    issue #1043), so it is put right here, where both are known. Any other
    word - None, KEPT - leaves the add-in's lines exactly as they came.
    """
    if word not in ("NOTHING CHANGED", "REFUSED"):
        return lines
    return [line.replace(KEPT_CHANGE_SENTENCE, NO_UNDO_SENTENCE)
                .replace(NOT_TOLD_SENTENCE, NO_UNDO_SENTENCE) for line in lines]


# WHAT ELSE A SAVE'S LINE SAYS OF CTRL+Z, each with what it becomes when the
# reply does not show the run on Revit's undo list. The first and the last are
# the add-in's (HeronTrial.cs, After), word for word, and
# tests/test_save_after_group.py reads them out of that file. The one between
# is what an add-in from before 2026-12-26 sends, and stays for as long as one
# may be installed.
NOT_SHOWN_TO_UNDO = (
    (KEPT_CHANGE_SENTENCE,
     "The change itself was kept, but this reply does not show anything of it on Revit's undo "
     "list - look there before pressing Ctrl+Z."),
    ("Ctrl+Z takes back the change, never the save, and ", ""),
    (": Ctrl+Z takes back the change, never the save.", "."),
)


def no_undo_not_shown(shown, lines):
    """What the save did, with no Ctrl+Z offered unless `shown` - the reply shows
    the run on Revit's undo list (bridge.on_undo_list). Pressed for a run that
    made no entry, it takes back the modeller's own earlier work."""
    if shown:
        return lines
    for was, now in NOT_SHOWN_TO_UNDO:
        lines = [line.replace(was, now) for line in lines]
    return lines


# ---------------------------------------------------------------- approval


class PendingApproval(object):
    """
    Human Approval Agent, chat side. What the user was shown, and therefore
    what they are able to approve.

    It holds the add-in's preview token rather than any description of the
    work. The token is what the add-in will check, so the two sides agree by
    construction instead of by both being written correctly.
    """

    def __init__(self):
        self._token = None
        self._summary = None

    @property
    def summary(self):
        return self._summary

    def offer(self, token, summary):
        self._token = token
        self._summary = summary

    def clear(self):
        self._token = None
        self._summary = None

    def take(self):
        """
        The token to send, once. Cleared as it is handed over.

        Single use on purpose. An approval is for one change: if the same
        token could be spent twice, "yes" said once would move the ducts
        200 mm and then 200 mm again, and the second move would look exactly
        as successful as the first.
        """
        token, self._token = self._token, None
        summary, self._summary = self._summary, None
        return token, summary
