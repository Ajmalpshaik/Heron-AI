# Heron-Agent:  HERON-RAG-RNK-006
# Heron-Step:   11
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
Can each fragment still be found by its OWN declared words?

    python tools/check-routing.py
    python tools/check-routing.py --revit 2024
    python tools/check-routing.py --targets     # the one verdict, no store

WHAT THIS ASKS, AND WHY IT IS THE ONE RETRIEVAL QUESTION WORTH AUTOMATING
------------------------------------------------------------------------
Every fragment declares `utterances` - the sentences somebody would say to want
it. This asks each of those sentences back to the search and checks the fragment
that declared it comes back first.

It is a LOWER BOUND and it must be read as one. A fragment's own phrasing shares
vocabulary with its own indexed text, so passing proves very little. FAILING
proves something real: another fragment now outranks it for the words it claimed,
which means a request phrased that way lands somewhere else.

WHY IT EXISTS
-------------
Adding a fragment can make an EXISTING one unreachable, silently, and nothing
else in this repository would notice. It happened twice while the library was
being written and neither was visible at the time:

  * `isolate-elements` declared "show me just these", and the tracked retrieval
    query begins "show me". The duct filter dropped from 3rd to 5th.
  * `create-duct` and `set-mep-size` declared "duct" phrasings of their own, and
    it dropped again, out of the top five entirely.

Neither fragment was wrong to claim its words. That is the point: this is not a
list of defects, it is a list of PLACES TWO FRAGMENTS WANT THE SAME SENTENCE,
and a human has to decide which should win - or whether the sentence names a
composition, in which case it belongs to a SKILL and to neither fragment.

ONE CLASS OF COLLISION IS NOT A JUDGEMENT CALL
----------------------------------------------
Everything above treats every contest alike, and for a long time this tool did
too. It is wrong about one of them. When the sentence a READ fragment claims is
answered by a fragment that WRITES, the failure mode is not "the user gets the
wrong table" - it is "the user asked a question and the model changed". That is
the risk ladder crossing in the one direction that cannot be undone by reading
the answer again, and it deserves to be separated from two report fragments
squabbling over "show me the sizes".

So contests are now split. The plain list stays a judgement call and stays
exit 0. The crossing list is printed on its own, above it, with the two risk
levels named - because a person scanning thirty rows for a problem will not
spot that one of them routes a question into a MODIFY.

WHY IT IS NOT A GATE
--------------------
It exits 0 whatever it finds. A collision is a judgement, not a defect, and a
tool that failed a build over "two fragments both answer to 'grey the
background'" would be teaching people to weaken their own utterances to buy a
number. That is the one response ruled out in brain/retrieval-history.md: taking
"show me just these" away from the isolate fragment would make the isolate
unfindable in order to protect a measurement.

ONE PART OF IT IS A GATE: A ROUTING ROW THAT NAMES NOTHING
----------------------------------------------------------
Everything above is a ranking. This is not. A routing row that sends a
sentence on - `"rename the heading" -> SET_SCHEDULE_FIELD_FORMAT` - names a
capability, and either some fragment declares that capability or none does.
No store is asked, nothing is ranked, and there is no utterance anybody could
weaken to buy the answer back: the repair is to name the capability that does
the job. So a row whose `-> NAME` no fragment declares FAILS the run - exit 1,
whatever the report beside it says - and `--targets` gives that verdict alone,
from the files, with no knowledge store and no index. Reading every
fragment.yaml for it took 0.12 s in-process on the owner's PC on 2026-10-09.

Why a gate and not one more report line. Two such rows went into the library on
2026-09-06 - `-> PURGE_UNUSED_MATERIALS` in select-by-material and
`-> SET_SCHEDULE_FIELD_FORMAT` in add-schedule-combined-field - and this tool ran
on every pull request for the 33 days until a person noticed the first and
pull request #452 corrected it on 2026-10-09. A person found the second on
2026-09-27, recorded it as row 5b-232, and it was still there twelve days
later. A finding printed into a green run is not read; check-docs said the
same of its dead links before they failed its run. Reading every comment line
of every fragment.yaml on 2026-10-09 found those two and no other, so the gate
starts without a false alarm to excuse.

The two that were there when it was written went on KNOWN_DANGLING with the
reason each was waiting, and each came off when its row was repaired - by
pull requests #452 and #459. A listed row that stops dangling fails the run too,
until it comes off the list: a list that outlives its repair goes on excusing
the row if it ever comes back. Row 5b-388.

A SENTENCE TWO LIVE CARDS BOTH DECLARE FAILS THE SAME WAY (row 5b-473,
2026-11-20). The identity table keeps neither card for it, so it reaches
neither by its exact words; `shared_declarations()` reads it off the files, as
the rows above are read, and names both cards. None is shared on that day.

A MESSAGE IN A CARD'S C# THAT NAMES A RETIRED CAPABILITY (rows 5b-1363 and
5b-1365, 2026-12-04) fails the same way when the card is not PROVEN, and is
listed as WAITING when it is: the owner's "wait" of 2026-11-20 repoints a
PROVEN card's words with its next change of C#, and that change sends it to
DRAFT, where this catches it. `retired_names_in_messages()` reads the string
literals only - no modeller reads a comment.
"""

import contextlib
import hashlib
import os
import re
import sqlite3
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

FRAGMENTS = os.path.join(ROOT, "brain", "fragments")


def risk_of(store, fragment_id):
    """The declared risk of one fragment, or None if it is not in the store.

    Read from the scope rather than from disk: the store is what retrieval
    ranked, so a fragment edited but not re-indexed must be compared as the
    search actually saw it, not as the file now reads.
    """
    for row in store.fragments():
        if row["id"] == fragment_id:
            return row.get("risk")
    return None


def ids_on_disk():
    """The id of every fragment in this working tree.

    The IDS and not the COUNT - see the staleness check in
    store_for_this_tree() for the run that made the difference matter.
    """
    try:
        import yaml
    except ImportError:
        import heron_install as INSTALL
        sys.stderr.write("This needs PyYAML - in the Heron folder: %s\n"
                         % INSTALL.install_line("pip install --user pyyaml"))
        raise SystemExit(2)

    found = set()
    for name in sorted(os.listdir(FRAGMENTS)):
        path = os.path.join(FRAGMENTS, name, "fragment.yaml")
        if not os.path.exists(path):
            continue
        with open(path, encoding="utf-8") as fh:
            doc = yaml.safe_load(fh)
        if doc and doc.get("id"):
            found.add(doc["id"])
    return found


def describe_drift(store_ids, disk_ids, limit=4):
    """How the store and the working tree disagree, in words.

    "held 226 of 226" was the old message for a store holding a completely
    different library, which is why this names the fragments instead.
    """
    missing = sorted(disk_ids - store_ids)
    unexpected = sorted(store_ids - disk_ids)

    def few(ids):
        shown = ", ".join(ids[:limit])
        return shown + (", and %d more" % (len(ids) - limit) if len(ids) > limit else "")

    parts = []
    if missing:
        parts.append("%d on disk the store does not hold (%s)"
                     % (len(missing), few(missing)))
    if unexpected:
        parts.append("%d in the store that are not on disk (%s)"
                     % (len(unexpected), few(unexpected)))
    return "; ".join(parts) if parts else "the same ids in a different order"


# A routing-table claim: a quoted sentence opening a comment line in the LEFT
# column, then "-> here" in any case. A quote further in sits in another
# row's right-hand column, and is prose. The sentence may WRAP onto the
# comment lines below it, and onto nothing else - a quote that runs off the
# comment into YAML is not a claim. Several sentences may share one arrow,
# joined by " / ", and the group may break across a comment line. The arrow
# may sit after the closing quote or at the start of the NEXT comment line,
# never further down, and "here" follows it on the same line. A sentence
# never holds an arrow, so a row whose arrow comes before its closing quote
# is SPLIT_CLAIM's and never this one's. Anything else between the closing
# quote and the arrow is not a claim: that is how a measurement log reads
# ("x"  REPORT -> here).
_ROW = r'^#([ \t]{1,6})'
_SENTENCE = r'"(?:[^"\n-]|-(?!>)|\n[ \t]*#)+"'
_SLASH = r'[ \t]*(?:\n#[ \t]+)?/[ \t]*(?:\n#[ \t]+)?'
_HERE = r"->[ \t]*(?i:here)(?![\w'-])"
CLAIMED = re.compile(_ROW + r'(' + _SENTENCE
                     + r'(?:' + _SLASH + _SENTENCE + r')*)'
                     r'[ \t]*(?:\n[ \t]*#[ \t]*)?' + _HERE, re.M)

# A row whose arrow sits on the line BEFORE the one that closes its quote:
#   #   "one column with the type and the    -> here
#   #    mark together"
# The right-hand column shares both lines, so the sentence is held to what a
# table puts there: words one space apart with no arrow (a wider gap holds a
# log column or a NOT), a continuation directly under the sentence's first
# letter, and a closing quote that is that line's last, with no arrow after.
_WORDS = r'(?:[^"\s-]|-(?!>))+(?: (?:[^"\s-]|-(?!>))+)*'
SPLIT_CLAIM = re.compile(_ROW + r'"(' + _WORDS + r')[ \t]+' + _HERE
                         + r'[^"\n]*\n#\1 (' + _WORDS + r')"'
                         r'(?=[^"\n]*$)(?![^\n]*->)', re.M)


def _one_line(said):
    """A claimed sentence with each continuation's `#` and indentation gone."""
    return " ".join(re.sub(r"\n[ \t]*#", " ", said).split())


def routing_claims(text):
    """Every sentence a fragment.yaml's routing table claims, each on one line.

    Row 5b-382: a claim wrapped over two comment lines was captured WITH the
    newline and the next line's `#    `, so a declared utterance was searched
    with a `#` in it and listed as claimed and not reached. Each continuation's
    `#` and indentation go, and the whitespace collapses, before anything
    compares or searches the sentence.

    Row 5b-383: a claim whose `-> here` sat on the next comment line was not
    read at all, so it was never checked for reach or for a second table.

    Row 5b-384: nor were three more layouts - an arrow before the closing
    quote, several sentences sharing one arrow, and `-> HERE`.
    """
    text = text.replace("\r\n", "\n")
    found = [(m.start(), [_one_line(s)
                          for s in re.findall(r'"([^"]+)"', m.group(2))])
             for m in CLAIMED.finditer(text)]
    found += [(m.start(), [_one_line(m.group(2) + " " + m.group(3))])
              for m in SPLIT_CLAIM.finditer(text)]
    return [sentence for _, group in sorted(found)
            for sentence in group if sentence]


def stale_rows(store):
    """The ids whose row in STORE is not the row their card on disk would
    write - a changed identity, capability, domain, status or risk.

    Row 5b-229: the rebuild below fired only when the SET OF IDS differed, and
    the search reads a card's identity, capability and domain from the store's
    row, not the file. So an edited card was searched under its old words, and
    a routing result was printed over a library the store did not hold - the
    failure the comments in store_for_this_tree() exist to prevent, one step
    quieter. The rows are compared the way rebuild() writes them, from
    every card that validates."""
    import heron_fragment as FRAG
    import heron_scope as SCOPE
    found, _problems = FRAG.load_all()
    wanted = dict((frag.id, SCOPE.row_of(frag)) for frag in found.values()
                  if not FRAG.validate(frag))
    held = dict((row["id"], tuple(row[f] for f in SCOPE.ROW_FIELDS))
                for row in store.fragments())
    return sorted(fid for fid in wanted if fid in held and held[fid] != wanted[fid])


def retired(doc):
    """Has this card left the library - DEPRECATED or ARCHIVED?

    A RETIRED CARD ANSWERS NOTHING, SO ITS OWN WORDS ARE NOT ASKED BACK TO
    IT (2026-11-01). Retrieval offers no such card (heron_retrieve.OFFERABLE)
    and none claims a phrase by identity (heron_search.RETIRED_FRAGMENTS,
    imported here, never copied): a merged card's sentences reach the card it
    was merged into, which declares them itself. Asked back to the retired
    card, every one read as a sentence the card had lost - and every row of
    its routing table as CLAIMED AND NOT REACHED, and as claimed by two
    tables beside its successor's - when the successor answers them. Its
    utterances and its table stay on the card as the record; this report
    skips them. The status is read off the card, the authority; a card that
    does not say is live.
    """
    import heron_search as SEARCH
    status = str((doc or {}).get("heron-status") or "").strip().upper()
    return status in SEARCH.RETIRED_FRAGMENTS


def utterances(gone=None):
    """(fragment id, sentence) for every declared utterance of a LIVE card -
    a retired one's are skipped (retired()) - and every card's risk.

    `gone`, a set when given, is filled with every retired card's id, so a
    caller ranking against the store can leave those out of what it calls
    the winner - see report()."""
    try:
        import yaml
    except ImportError:
        import heron_install as INSTALL
        sys.stderr.write("This needs PyYAML - in the Heron folder: %s\n"
                         % INSTALL.install_line("pip install --user pyyaml"))
        raise SystemExit(2)

    out = []
    risk = {}
    for name in sorted(os.listdir(FRAGMENTS)):
        path = os.path.join(FRAGMENTS, name, "fragment.yaml")
        if not os.path.exists(path):
            continue
        with open(path, encoding="utf-8") as fh:
            doc = yaml.safe_load(fh)
        risk[doc["id"]] = doc.get("risk") or "?"
        if retired(doc):
            if gone is not None:
                gone.add(doc["id"])
            continue
        for said in doc.get("utterances") or []:
            out.append((doc["id"], said))
    return out, risk


# The ladder from the Constitution, lowest first. Position is what matters:
# a contest MATTERS when the winner sits higher than the loser, and matters
# most when the loser is READ - somebody asked a question.
LADDER = ["READ", "ANALYZE", "SUGGEST", "EXECUTE", "MODIFY", "PUBLISH", "ADMIN"]


def rung(level):
    """Where a risk level sits on the ladder; -1 for anything unrecognised."""
    return LADDER.index(level) if level in LADDER else -1


#: How long a check waits for another one's build before it says so and stops.
#: A build is seconds, or a minute on a busy PC.
WAIT_FOR_BUILD_S = 600


def _begin(turn):
    """True once `turn` holds the lock, False while another process does."""
    try:
        turn.execute("BEGIN EXCLUSIVE")
        return True
    except sqlite3.OperationalError as exc:
        if "locked" not in str(exc):
            raise
        return False


@contextlib.contextmanager
def one_build_at_a_time(folder, wait=None):
    """True while this process alone may build the store in `folder`; False
    when another check still held it after `wait` seconds.

    Issue #2217: two checks started together on one empty folder each cleared
    the rows the other was writing, and the second then found a store that did
    not match a rebuild it had just finished. The wait is SQLite's own, on a
    file in the temporary folder named for `folder`: Windows and Linux both let
    go of it when a check is stopped half-way, so no run is held by a dead one.
    Where that file cannot be made at all, a check goes on without a turn, as
    every check did before, and says so."""
    wait = WAIT_FOR_BUILD_S if wait is None else wait
    name = hashlib.sha256(os.path.normcase(os.path.realpath(folder))
                          .encode("utf-8", "replace")).hexdigest()[:16]
    turn = None
    try:
        try:
            turn = sqlite3.connect(os.path.join(tempfile.gettempdir(),
                                                "heron-store-build-%s.lock" % name),
                                   timeout=0, isolation_level=None)
            mine = _begin(turn)
            if not mine:
                sys.stderr.write("  (another check is building the store at %s - "
                                 "waiting for it)\n" % folder)
                turn.execute("PRAGMA busy_timeout = %d" % int(wait * 1000))
                mine = _begin(turn)
        except (sqlite3.Error, OSError) as exc:
            sys.stderr.write("  (two checks at once cannot be kept apart here - %s. "
                             "Run them one after the other)\n" % exc)
            mine = True
        yield mine
    finally:
        if turn is not None:
            turn.close()


def store_for_this_tree(what):
    """The GLOBAL store, holding exactly this working tree's library - or None,
    having said why on stdout or stderr, and the caller exits 2.

    `what` names the result a refusal is NOT ("routing result"), because the
    caller's numbers are what would be wrong.

    ONE HOME FOR THE THREE TESTS - the ids, the content and the shared store -
    because `tools/check-intrusion.py` asks the same store the same question
    and carried its own copy of it. That copy compared store.count() with the
    number of card folders, which is the test this one stopped using on
    2026-09-06 (see below), and it rebuilt the shared store from any checkout:
    the two holes rows 5b-229 and 5b-233 closed here, left open one file over.
    A second copy of a guard is how one of them stops being one.

    The same was true of score-routing.py, measure-brain.py and
    measure-routes.py, which rebuilt on an id mismatch with no content check
    and no shared-store refusal, and of measure-graph.py, which rebuilt only
    an EMPTY store with neither. All four call this since 2026-10-09. And the
    shared-store rule is not this file's either: it is
    heron_scope.rebuild_refusal(), which the lookup asks before it warms or
    advises a rebuild of the same store.

    And it is asked FIRST, before the store is opened, whatever the store
    holds - row 5b-1289, 2026-10-21. Until then it was asked only when the
    store did not match this tree, and a match is decided on ROWS: a card
    whose utterances or purpose alone differed from main's passed, and the
    caller's first open re-indexed the shared store from those words, which
    heron_search.index() reads from the running tree's files.
    """
    import heron_scope as SCOPE

    # NOT THE SHARED STORE, EXCEPT FROM THE MAIN CHECKOUT ON MAIN - rows
    # 5b-233 and 5b-1289, decided by the owner 2026-10-21: from a worktree or
    # a feature branch a measurer never touches it, not even to open it. One
    # store serves every checkout and every chat on the PC; rebuilt from a
    # worktree it put that branch's unmerged cards into every other session's
    # heron_lookup, and with its rows matching, the re-index still put the
    # branch's WORDS there. heron_scope.rebuild_refusal() is the rule, and the
    # lookup asks it too (heron_brain's _store_warm_allowed): a private store
    # always, the shared one only from the main checkout on branch main. With
    # no knowledge folder at all the rule refuses too; that case is left to
    # the open below exactly as before - it raises, and a caller that asks
    # knowledge_dir() first, as check-routing's own report() does, never
    # gets here with none.
    refused = SCOPE.rebuild_refusal() if SCOPE.knowledge_dir() else None
    if refused is not None:
        sys.stderr.write(
            "NOT RUN: the knowledge store at %s is the SHARED one every chat on\n"
            "this machine reads. It is rebuilt and re-indexed only from the main\n"
            "checkout on branch main - %s.\n"
            "Opened from here it would take this checkout's cards, and their\n"
            "words, into every other session's answers - even when its rows\n"
            "already match them (rows 5b-233 and 5b-1289).\n"
            "Point HERON_KNOWLEDGE at a scratch folder - an empty one is enough -\n"
            "and run this again.\n" % (SCOPE.knowledge_dir(), refused))
        return None

    if SCOPE.knowledge_dir() is None:
        return _matched_store(what)
    with one_build_at_a_time(SCOPE.knowledge_dir()) as mine:
        if mine:
            return _matched_store(what)
    sys.stderr.write(
        "NOT RUN: another check is still building the knowledge store at %s.\n"
        "This is not a %s, and nothing is wrong with the library. Run this\n"
        "again when the other check has finished.\n" % (SCOPE.knowledge_dir(), what))
    return None


def _matched_store(what):
    """store_for_this_tree()'s look, rebuild and second look, with no other
    check building the same store meanwhile."""
    import heron_scope as SCOPE

    # The stores are DERIVED (Golden Rule 11), so an empty one is a fresh machine
    # rather than damage, and a checker should run on a fresh machine without a
    # setup step. Rebuild rather than refuse - but rebuild EXPLICITLY, because
    # the one thing this must never do is print a routing result computed over
    # an empty library.
    # STALE counts as empty here, and that distinction cost a real run. A store
    # that simply has not seen the fragments added since it was last built
    # reports every one of them as rank #None - not "ranked badly", ABSENT - and
    # that reads as a routing catastrophe when nothing is wrong at all. It is
    # the same failure the empty case guards against, one step milder, and the
    # comment above already states the principle: never print a routing result
    # computed over a library this store does not actually hold.
    #
    # THE TEST IS THE IDS AND NOT THE COUNT, and that cost a run too. This
    # compared store.count() to the number of folders on disk until 2026-09-06.
    # One store - %USERPROFILE%\.heron\knowledge since D-135, %APPDATA%\Heron\knowledge
    # then - serves every checkout on the
    # machine, and three sessions building fragments in parallel (HANDOVER 9b)
    # each had a working tree of exactly 226 - so the count MATCHED while the
    # store held another session's library, no rebuild was triggered, and the
    # tool reported confidently on fragments that were not the ones on disk. It
    # printed "claimed and not reached: 14" on one run and "7 questions answered
    # by a writer" on another. Both were artefacts of the wrong library, and
    # both look exactly like a real result - which is the whole danger. A COUNT
    # IS NOT AN IDENTITY.
    disk_ids = ids_on_disk()
    store = SCOPE.open_scope(SCOPE.GLOBAL)
    store_ids = set(row["id"] for row in store.fragments())
    # AND THE CONTENT, NOT ONLY THE IDS - row 5b-229.
    edited = stale_rows(store) if store_ids == disk_ids else []
    if store_ids != disk_ids or edited:
        drift = (describe_drift(store_ids, disk_ids) if store_ids != disk_ids else
                 "%d card(s) edited since their row was written (%s)"
                 % (len(edited), ", ".join(edited[:4]) + (", and more" if len(edited) > 4 else "")))
        store.close()
        # The shared store from anywhere but the main checkout on main was
        # refused above, before this was opened. Until 2026-10-09 that rule
        # asked refreshes_from() alone, which names the main checkout
        # whatever its branch - so a feature branch checked out in the main
        # folder rebuilt the shared store from its own cards (row 5b-233).
        built, problems = SCOPE.rebuild()
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        store_ids = set(row["id"] for row in store.fragments())
        print("  (store did not match this working tree - %s; rebuilt %d%s)"
              % (drift, built,
                 "; %d problem(s)" % len(problems) if problems else ""))
        if store.count() == 0:
            store.close()
            print("  the store is STILL empty after a rebuild - nothing to route")
            print("  against, and this is not a %s. Check brain/fragments/." % what)
            return None
        if store_ids != disk_ids:
            # A rebuild that does not reconcile them means something is wrong
            # with the library itself - a fragment that will not load, most
            # likely. Refusing is the same principle as the empty case: the
            # numbers below would be computed over a library this store does
            # not hold, and they would look perfectly normal.
            print("  the store STILL does not match after a rebuild - %s."
                  % describe_drift(store_ids, disk_ids))
            print("  This is not a %s. Run `python brain/heron_fragment.py`." % what)
            store.close()
            return None
    return store


# A ROUTING ROW'S TARGET: the word right after `->`, when it is a capability's
# shape - capitals, digits and at least one underscore. `here`, `HERE`, `NOT`,
# `ALL`, `NOTHING` and `Net Lettable` are not that shape and are not targets;
# neither is a mixed-case Revit name, nor a capability named later in the
# prose that explains a target. A backtick either side is allowed.
TARGET = re.compile(r"\s*`?([A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+)(?![A-Za-z0-9_])")
DECLARED = re.compile(r"^capability:\s*['\"]?([A-Z0-9_]+)", re.M)

# A row knowingly left naming no capability, keyed (fragment folder, NAME),
# with the reason it is waiting. EMPTY since 2026-10-09: the two the gate found
# when it was written were repaired by pull requests #452 and #459. One whose
# row is repaired FAILS the run until it comes off this list - see
# targets_verdict.
KNOWN_DANGLING = {}


def routing_targets(text):
    """(line number, NAME) for every `-> NAME` in a fragment.yaml's comments.

    Read wherever a row puts it, because the rows wrap: after a sentence that
    is still open (`"what fields does this schedule  -> REPORT_SCHEDULE_...`
    with `#    have"` below), on the comment line under an arrow that ends its
    line, and after an arrow on a line of its own. Only comment lines - an
    arrow in a YAML value is prose about something else.
    """
    lines = text.split("\n")
    found = []
    for i, line in enumerate(lines):
        if not line.lstrip().startswith("#"):
            continue
        said = line.split("#", 1)[1]
        for arrow in re.finditer(r"->", said):
            rest, at = said[arrow.end():], i + 1
            if not rest.strip() and i + 1 < len(lines) \
                    and lines[i + 1].lstrip().startswith("#"):
                rest, at = lines[i + 1].split("#", 1)[1], i + 2
            name = TARGET.match(rest)
            if name:
                found.append((at, name.group(1)))
    return found


def dangling_targets(folder=None):
    """(targets read, [(fragment folder, line, NAME)] no fragment declares).

    The declared set is what `grep -h '^capability:'
    brain/fragments/*/fragment.yaml` prints, read the same way.
    """
    folder = folder or FRAGMENTS
    texts = {}
    for name in sorted(os.listdir(folder)):
        path = os.path.join(folder, name, "fragment.yaml")
        if os.path.exists(path):
            with open(path, encoding="utf-8") as fh:
                texts[name] = fh.read()
    declared = set()
    for text in texts.values():
        declared.update(DECLARED.findall(text))
    read, found = 0, []
    for name, text in sorted(texts.items()):
        for line, target in routing_targets(text):
            read += 1
            if target not in declared:
                found.append((name, line, target))
    return read, found


# A card's status and, on a retired one, the capability its `deprecated:`
# block names as the one that does its job now. Read off the text, as
# DECLARED is - no YAML parser, so the gate costs what the dangling one does.
STATUS = re.compile(r"^heron-status:\s*['\"]?([A-Za-z_]+)", re.M)
SUPERSEDED_BY = re.compile(r"^\s+superseded-by:\s*['\"]?([A-Z][A-Z0-9_]*)", re.M)


def successor_of(name, retired_caps, live):
    """The LIVE capability a retired one's job is done by now, following
    `superseded-by` through every card it names - a card merged into one that
    was itself merged later - or None when the chain ends in no live card, or
    goes round in a circle."""
    seen = set()
    while name not in live:
        if name in seen or name not in retired_caps:
            return None
        seen.add(name)
        name = retired_caps[name]
    return name


def retired_targets(folder=None):
    """[(fragment folder, line, NAME, successor)] for every routing row in a
    LIVE card whose `-> NAME` only a RETIRED card declares - DEPRECATED or
    ARCHIVED, heron_search.RETIRED_FRAGMENTS, imported and never copied.

    WHY THIS FAILS THE RUN, LIKE A NAME NOBODY DECLARES (2026-11-01). About a
    hundred merges retired 121 cards that day, and a row sending a sentence to
    one of them still passed dangling_targets(): the retired card still
    declares its capability, so the name was "declared". But retrieval offers
    no retired card (heron_retrieve.OFFERABLE), so the row points a reader at
    a tool Heron will never hand out. The repair is the same as for a dangling
    row - name the capability that does the job, which is the retired card's
    `superseded-by`, followed to a live card - and `successor` says it.

    A RETIRED CARD'S OWN ROWS ARE NOT READ. They are the record of what that
    card answered (Constitution Article 1), and the merge procedure leaves
    them as they were. A capability a live card also declares is live.
    """
    import heron_search as SEARCH
    folder = folder or FRAGMENTS
    texts = {}
    for name in sorted(os.listdir(folder)):
        path = os.path.join(folder, name, "fragment.yaml")
        if os.path.exists(path):
            with open(path, encoding="utf-8") as fh:
                texts[name] = fh.read()

    def is_retired(text):
        said = STATUS.search(text)
        return bool(said) and said.group(1).upper() in SEARCH.RETIRED_FRAGMENTS

    live, retired_caps = set(), {}
    for text in texts.values():
        gone = is_retired(text)
        heir = SUPERSEDED_BY.search(text) if gone else None
        for capability in DECLARED.findall(text):
            if gone:
                retired_caps[capability] = heir.group(1) if heir else None
            else:
                live.add(capability)
    found = []
    for name, text in sorted(texts.items()):
        if is_retired(text):
            continue
        for line, target in routing_targets(text):
            if target in retired_caps and target not in live:
                found.append((name, line, target,
                              successor_of(target, retired_caps, live)))
    return found


def csharp_strings(source):
    """[(line, text)] for every string literal in C# `source`, by the line it
    opens on - regular, interpolated (`$"..."`) and verbatim (`@"..."`, which
    may run over lines and doubles a quote) - with nothing taken from a `//`
    or `/* */` comment, nor from a character literal. The text is the literal
    as written, quotes and escapes included: enough to find a NAME in it."""
    found = []
    i, line, n = 0, 1, len(source)
    while i < n:
        ch = source[i]
        if ch == "\n":
            line += 1
            i += 1
        elif source.startswith("//", i):
            end = source.find("\n", i)
            i = n if end < 0 else end
        elif source.startswith("/*", i):
            end = source.find("*/", i + 2)
            end = n if end < 0 else end + 2
            line += source.count("\n", i, end)
            i = end
        elif ch == "'":
            j = i + 1
            while j < n and source[j] not in "'\n":
                j += 2 if source[j] == "\\" else 1
            i = j + 1
        elif ch == '"' or (ch in "@$" and source.startswith('"', i + 1)) \
                or source.startswith('$@"', i) or source.startswith('@$"', i):
            start = i
            prefix = ""
            while source[i] != '"':
                prefix += source[i]
                i += 1
            verbatim = "@" in prefix
            j = i + 1
            while j < n:
                if verbatim and source[j] == '"':
                    if source.startswith('""', j):
                        j += 2
                        continue
                    break
                if not verbatim and source[j] == "\\":
                    j += 2
                    continue
                if source[j] == '"' or (not verbatim and source[j] == "\n"):
                    break
                j += 1
            found.append((line, source[start:j + 1]))
            line += source.count("\n", start, j + 1)
            i = j + 1
        else:
            i += 1
    return found


def retired_names_in_messages(folder=None):
    """[(fragment folder, status, file under the card, line, NAME, successor)]
    for every string literal in a LIVE card's `impl/` C# that names a
    capability only a RETIRED card declares - the words a modeller reads in a
    refusal or a finding, sending him to a tool Heron never hands out.

    WHY (rows 5b-1363 and 5b-1365, issue #950). The merges of 2026-11-01
    retired 121 cards, and about thirty live cards' messages still named one
    of them. The owner's answer of 2026-11-20 was "wait": a PROVEN card's text
    is repointed the next time its C# changes, not before, because changing it
    sends a proven tool back to DRAFT for a word. Nothing remembered that
    "next time" but the rows themselves. So targets_verdict() FAILS the run on
    a card that is not PROVEN - its C# is being changed now, or it is unproved,
    and the repoint costs it nothing - and lists a PROVEN card's as waiting,
    which is the owner's "wait" kept by the gate rather than by a row. A PROVEN
    card whose C# changes goes to DRAFT (heron_apply lands it there), so its
    stale name fails on the change that owes the repoint.

    Comments are not read: no modeller sees them, and a reader of the code
    finds the retired card's `superseded-by` beside the name.
    """
    import heron_search as SEARCH
    folder = folder or FRAGMENTS
    texts = {}
    for name in sorted(os.listdir(folder)):
        path = os.path.join(folder, name, "fragment.yaml")
        if os.path.exists(path):
            with open(path, encoding="utf-8") as fh:
                texts[name] = fh.read()

    def status_of(text):
        said = STATUS.search(text)
        return said.group(1).upper() if said else ""

    live, retired_caps = set(), {}
    for text in texts.values():
        gone = status_of(text) in SEARCH.RETIRED_FRAGMENTS
        heir = SUPERSEDED_BY.search(text) if gone else None
        for capability in DECLARED.findall(text):
            if gone:
                retired_caps[capability] = heir.group(1) if heir else None
            else:
                live.add(capability)
    names = sorted(set(retired_caps) - live)
    if not names:
        return []
    pattern = re.compile(r"(?<![A-Z0-9_])(%s)(?![A-Z0-9_])"
                         % "|".join(re.escape(n) for n in names))
    found = []
    for name, text in sorted(texts.items()):
        status = status_of(text)
        if status in SEARCH.RETIRED_FRAGMENTS:
            continue
        impl = os.path.join(folder, name, "impl")
        for here, _dirs, files in sorted(os.walk(impl)):
            for leaf in sorted(files):
                if not leaf.endswith(".cs"):
                    continue
                path = os.path.join(here, leaf)
                with open(path, encoding="utf-8-sig") as fh:
                    source = fh.read()
                rel = os.path.relpath(path, os.path.join(folder, name))
                for line, literal in csharp_strings(source):
                    for hit in sorted(set(pattern.findall(literal))):
                        found.append((name, status, rel.replace(os.sep, "/"),
                                      line, hit,
                                      successor_of(hit, retired_caps, live)))
    return found


def shared_declarations(folder=None):
    """[(phrase, [fragment folders])] for every sentence two or more LIVE
    cards declare - a `semantic-identity` or an `utterances` line - keyed the
    way heron_search keys its identity table (`normalise`, imported, never
    copied).

    WHY THIS FAILS THE RUN (FRAGMENT-ISSUES row 5b-473, 2026-11-20). A
    sentence two cards declare is written into the identity table as
    `__ambiguous__` and resolves to NEITHER by its exact words, by design -
    so the declaration that was meant to settle it settles nothing, and the
    sentence falls through to ranking with nothing to say why. check-routing's
    ranking report lists the loser, never the cause. There is nothing to
    weaken here to buy a number back: the repair is to keep the sentence on
    the one card that does the job and take it off the other. Retired cards
    are passed over, as heron_search passes them over: they claim no phrase.
    Measured on 2026-11-20: no live pair shares one, so the gate starts
    without a false alarm to excuse.
    """
    import yaml
    import heron_search as SEARCH
    loader = getattr(yaml, "CSafeLoader", yaml.SafeLoader)
    folder = folder or FRAGMENTS
    claims = {}
    for name in sorted(os.listdir(folder)):
        path = os.path.join(folder, name, "fragment.yaml")
        if not os.path.exists(path):
            continue
        with open(path, encoding="utf-8") as fh:
            text = fh.read()
        said = STATUS.search(text)
        if said and said.group(1).upper() in SEARCH.RETIRED_FRAGMENTS:
            continue
        try:
            data = yaml.load(text, Loader=loader) or {}
        except yaml.YAMLError:
            continue                  # a card that does not parse is another gate's
        if not isinstance(data, dict):
            continue
        phrases = [data.get("semantic-identity")] + list(data.get("utterances") or [])
        for phrase in set(SEARCH.normalise(str(p)) for p in phrases if p):
            if phrase:
                claims.setdefault(phrase, []).append(name)
    return sorted((phrase, names) for phrase, names in claims.items()
                  if len(names) > 1)


def targets_verdict(found, known, read=None, retired=None, shared=None,
                    spoken=None):
    """Print the rows that name no capability, the live rows that name a
    retired one, the sentences two live cards declare, and the messages in a
    live card's C# that name a retired capability; 1 if any is new, a listed
    one was repaired, any row names a retired capability, any sentence is
    declared twice, or a card that is not PROVEN names a retired capability
    in a message (retired_names_in_messages()), else 0."""
    shared = list(shared or [])
    retired = list(retired or [])
    listed = set(known)
    new = [f for f in found if (f[0], f[2]) not in listed]
    waiting = [f for f in found if (f[0], f[2]) in listed]
    repaired = sorted(listed - set((f[0], f[2]) for f in found))

    def where(folder, line):
        return "brain/fragments/%s/fragment.yaml:%d" % (folder, line)

    print()
    counted = " - %d targets read" % read if read is not None else ""
    if not new and not repaired and not waiting:
        print("EVERY `-> NAME` IN A ROUTING ROW IS A CAPABILITY SOME FRAGMENT")
        print("DECLARES%s." % counted)
    elif not new and not repaired:
        print("NO ROUTING ROW NAMES AN UNDECLARED CAPABILITY BEYOND THE %d KNOWN"
              % len(waiting))
        print("BELOW%s." % counted)
    if new:
        print("A ROUTING ROW NAMES A CAPABILITY NO FRAGMENT DECLARES (%d) - THIS"
              % len(new))
        print("FAILS THE RUN:")
        print()
        for folder, line, target in new:
            print("  %-64s -> %s" % (where(folder, line), target))
        print()
        print("  A reader following the row finds nothing, and the next person")
        print("  to build that job may take the name as reserved. Point the row")
        print("  at the capability that does the job - `grep -h '^capability:'")
        print("  brain/fragments/*/fragment.yaml` lists them - or say in words")
        print("  that it is not built yet.")
    if waiting:
        print()
        print("KNOWN AND WAITING (%d) - on KNOWN_DANGLING, not failing:" % len(waiting))
        print()
        for folder, line, target in waiting:
            print("  %-64s -> %s" % (where(folder, line), target))
            print("  %-64s    %s" % ("", known[(folder, target)]))
    if repaired:
        print()
        print("ON KNOWN_DANGLING AND NO LONGER DANGLING (%d) - THIS FAILS THE RUN:"
              % len(repaired))
        print()
        for folder, target in repaired:
            print("  %s -> %s  (%s)" % (folder, target, known[(folder, target)]))
        print()
        print("  Take it off KNOWN_DANGLING in tools/check-routing.py. Left there,")
        print("  it goes on excusing that row if it ever comes back.")
    if retired:
        print()
        print("A LIVE CARD'S ROUTING ROW NAMES A RETIRED CAPABILITY (%d) - THIS"
              % len(retired))
        print("FAILS THE RUN:")
        print()
        for folder, line, target, heir in retired:
            print("  %-64s -> %s, now %s" % (
                where(folder, line), target,
                heir or "NO LIVE SUCCESSOR - its superseded-by names no live card"))
        print()
        print("  Retrieval offers no DEPRECATED or ARCHIVED card, so the row sends")
        print("  a reader to a tool Heron never hands out. Point it at the card")
        print("  named after `now` - the retired card's `superseded-by`, followed")
        print("  to a live card. A line that RECORDS what answered on a past date")
        print("  is history: write it without the arrow (`answered NAME`), never")
        print("  repoint it.")
    elif not new and not repaired:
        print("AND NO LIVE CARD'S ROUTING ROW NAMES A RETIRED CAPABILITY.")
    if shared:
        print()
        print("A SENTENCE TWO LIVE CARDS BOTH DECLARE (%d) - THIS FAILS THE RUN:"
              % len(shared))
        print()
        for phrase, names in shared:
            print("  %r" % phrase)
            print("      declared by %s" % ", ".join(names))
        print()
        print("  The identity table keeps neither: the sentence is written as")
        print("  ambiguous and reaches NEITHER card by its exact words, so the")
        print("  declaration settles nothing (row 5b-473). Keep it on the one")
        print("  card that does the job and take it off the other.")
    else:
        print("AND NO SENTENCE IS DECLARED BY TWO LIVE CARDS.")
    spoken = list(spoken or [])
    owed = [s for s in spoken if s[1] != "PROVEN"]
    held = [s for s in spoken if s[1] == "PROVEN"]

    def said_at(item):
        return "brain/fragments/%s/%s:%d" % (item[0], item[2], item[3])

    if owed:
        print()
        print("A CARD THAT IS NOT PROVEN TELLS THE MODELLER TO USE A RETIRED")
        print("CAPABILITY (%d) - THIS FAILS THE RUN:" % len(owed))
        print()
        for item in owed:
            print("  %-64s %s, now %s" % (
                said_at(item), item[4],
                item[5] or "NO LIVE SUCCESSOR - its superseded-by names no live card"))
        print()
        print("  A message in the card's C# names a tool Heron never hands out.")
        print("  Its C# is unproved or being changed, so repointing the name")
        print("  costs it nothing: name the card after `now` (rows 5b-1363 and")
        print("  5b-1365).")
    if held:
        print()
        print("WAITING (%d) - a PROVEN card's message names a retired capability;"
              % len(held))
        print("repointed with that card's next change of C#, on the owner's")
        print("\"wait\" of 2026-11-20 (rows 5b-1363 and 5b-1365). Not failing:")
        print()
        for item in held:
            print("  %-64s %s, now %s" % (said_at(item), item[4],
                                          item[5] or "no live successor"))
    return 1 if new or repaired or retired or shared or owed else 0


def main(argv):
    revit = None
    if "--revit" in argv:
        i = argv.index("--revit")
        # EXIT 2 AND A SENTENCE, NOT A TRACEBACK - the same rule the comment
        # below states for a missing knowledge store, applied to the flag
        # above it. `--revit` last on the line read `argv[i + 1]` and came
        # back as `IndexError: list index out of range`, which is exactly
        # what row 5b-71 was written to stop one statement lower down.
        if i + 1 >= len(argv) or argv[i + 1].startswith("-"):
            sys.stderr.write("--revit needs a release, e.g. --revit 2024. "
                             "Nothing was checked.\n")
            return 2
        revit = argv[i + 1]

    # THE GATE, READ BEFORE ANY STORE IS OPENED AND RULED ON AFTER THE REPORT.
    # It needs nothing but the files, so a missing or stale store cannot hide
    # it; and it prints last, so a failure is the final thing in a CI log and
    # not a screen above the report. Row 5b-388.
    read, found = dangling_targets()
    gone = retired_targets()
    twice = shared_declarations()
    spoken = retired_names_in_messages()
    if "--targets" in argv:
        return targets_verdict(found, KNOWN_DANGLING, read, gone, twice, spoken)
    code = report(revit)
    return targets_verdict(found, KNOWN_DANGLING, read, gone, twice,
                           spoken) or code


def report(revit):
    """Every ranking above - the part that is a report, and needs a store."""
    import heron_scope as SCOPE
    import heron_search as SEARCH
    import heron_embed as EMBED
    import heron_retrieve as RETRIEVE

    # NO STORE, NO CHECK - AND SAY SO IN ONE LINE RATHER THAN A TRACEBACK.
    # With no HERON_DATA, no Windows profile and no HERON_KNOWLEDGE there is nowhere to keep a
    # knowledge store, and heron_scope raises ValueError from four frames
    # down. Until 2026-09-21 that arrived as an unhandled traceback and exit
    # 1, while .github/workflows/gates.yml said of this tool and its pair
    # that they "say so rather than failing when there is none" - measured on
    # Linux with the variable unset, they did not say so and they did fail.
    # EXIT 2, which is the code this repository uses for "the tool could not
    # do its job": nothing was checked, so it is NOT a pass. Row 5b-71.
    if SCOPE.knowledge_dir() is None:
        sys.stderr.write(
            "COULD NOT RUN: no HERON_DATA, no Windows profile and no HERON_KNOWLEDGE, so there is\n"
            "nowhere to keep a knowledge store. Set HERON_KNOWLEDGE to a\n"
            "folder - an empty one is enough - and run this again.\n")
        return 2

    # THE STORE MUST HOLD THIS TREE'S LIBRARY - the ids, every row's content,
    # and never by rebuilding the shared store from a checkout that is not
    # main. All three live in store_for_this_tree() above, which
    # check-intrusion.py calls too; it says why when it refuses.
    store = store_for_this_tree("routing result")
    if store is None:
        return 2

    try:
        SEARCH.index(store)
        EMBED.index(store)

        # A RETIRED CARD IS NO RIVAL (2026-11-01). The store still indexes its
        # text - it is kept as the record - so both routes below still rank
        # it, and a merged card's own words found it first: the list at the
        # end named DEPRECATED cards as what "answers instead" for sentences
        # their successor answers, and the nearness counts were taken against
        # cards nothing offers. Left out of both rankings here, as
        # heron_retrieve's eligible set leaves them out of every lookup.
        gone = set()
        rows, risk = utterances(gone)
        if not rows:
            print("  no fragment declares an utterance - nothing to check")
            return 0

        size = store.count()
        words_first = words_top3 = near_first = near_top3 = 0
        taken = []

        for fid, said in rows:
            by_word = [h["id"] for h in SEARCH.keywords(store, said, limit=size)
                       if h["id"] not in gone]
            by_near = [i for i, _s in EMBED.nearest(store, said, limit=size)
                       if i not in gone]

            wr = by_word.index(fid) + 1 if fid in by_word else None
            nr = by_near.index(fid) + 1 if fid in by_near else None

            if wr == 1:
                words_first += 1
            if wr is not None and wr <= 3:
                words_top3 += 1
            if nr == 1:
                near_first += 1
            if nr is not None and nr <= 3:
                near_top3 += 1

            if wr != 1:
                taken.append((said, fid, wr, by_word[0] if by_word else "-"))

        total = len(rows)
        backend, _why = EMBED.backend()

        print("Fragments: %d   utterances: %d   backend: %s%s"
              % (size, total, backend, "   Revit %s" % revit if revit else ""))
        print()
        print("  by words     #1  %3d of %d  (%.0f%%)      top 3  %3d  (%.0f%%)"
              % (words_first, total, 100.0 * words_first / total,
                 words_top3, 100.0 * words_top3 / total))
        print("  by nearness  #1  %3d of %d  (%.0f%%)      top 3  %3d  (%.0f%%)"
              % (near_first, total, 100.0 * near_first / total,
                 near_top3, 100.0 * near_top3 / total))

        # A contest where the winner sits HIGHER on the risk ladder than the
        # fragment that claimed the sentence. The loser being READ is the case
        # that matters: a question routed into something that writes.
        crossing = [row for row in taken
                    if rung(risk.get(row[3], "?")) > rung(risk.get(row[1], "?"))
                    and rung(risk.get(row[1], "?")) >= 0]

        if not taken:
            print()
            print("Every fragment is ranked first for every sentence it claims.")
            print("That is a LOWER BOUND passing - a fragment's own words share")
            print("vocabulary with its own indexed text, so this proves the")
            print("library has no COLLISIONS, never that retrieval is good.")
            return 0

        # THE DANGEROUS SUBSET - a question the HOST would answer with a
        # fragment that CHANGES THE MODEL.
        #
        # Every collision above is a judgement, and most are harmless: two read
        # fragments arguing produce a slightly worse answer. This subset is
        # different in kind - a caller acting on the answer does not get a poor
        # reply to its question, it modifies the model in reply to one.
        #
        # IT CALLS `find`, WHICH IS WHAT THE HOST CALLS - AND IT TOOK TWO GOES
        # TO GET THAT RIGHT, WHICH IS THE POINT WORTH KEEPING.
        #
        # Written 2026-08-31 against `taken`, the KEYWORD ranking. It reported
        # sentences as answered by a writer when the host answered them
        # correctly - a claim about a route no caller uses.
        #
        # Corrected to `retrieve`, the fused stage. Still wrong, and less
        # obviously so: `retrieve` is fusion ALONE, while the host goes through
        # `find`, which tries the identity and cache short circuits FIRST. A
        # sentence that is a fragment's own declared utterance is answered by
        # identity and never reaches fusion at all - so the fused ranking said
        # "a writer wins" for a sentence the host resolves exactly right.
        #
        # THE RULE THIS LEAVES: a check that makes a claim about CONSEQUENCE
        # must call the same entry point the system calls, not the stage that
        # looks like it. The section above is a per-route diagnostic and says
        # so; this one says what would actually happen, so it has to ask the
        # thing that actually happens.
        risky = []
        for said, fid, _rank, _winner in taken:
            if risk_of(store, fid) != "READ":
                continue

            answer = RETRIEVE.find(store, said, limit=1)
            served = getattr(answer, "fragment_id", None)
            if not served or served == fid:
                continue                    # the host answers correctly
            if risk_of(store, served) in ("READ", None):
                continue

            risky.append((said, fid, "served", served))

        print()
        if not risky:
            print("NO QUESTION IS ANSWERED BY SOMETHING THAT WRITES - and read")
            print("what that green is worth before trusting it.")
            print()
            print("  This checks each fragment's OWN DECLARED utterances, and")
            print("  those are exactly the sentences `find` answers by IDENTITY -")
            print("  an exact declared phrasing is resolved before any ranking")
            print("  runs. So while the identity route holds, this section is")
            print("  empty BY CONSTRUCTION, and its emptiness says the identity")
            print("  route works - not that no question can reach a writer.")
            print()
            print("  THE REAL RISK SURFACE IS PARAPHRASE, which no fragment")
            print("  declares and this corpus therefore does not contain. What")
            print("  this does still catch: a declared question that stops being")
            print("  matched by identity, or two fragments declaring one sentence")
            print("  where the survivor writes.")
        else:
            print("A QUESTION ANSWERED BY SOMETHING THAT WRITES (%d):" % len(risky))
            print()
            for said, fid, _how, winner in risky:
                print("  %-44s %s (READ) loses; %s is SERVED"
                      % ('"' + said + '"', fid, winner))
            print()
            print("  Measured through `find` - the same entry point the host")
            print("  calls, identity and cache first. A caller acting on this")
            print("  answer does not get a poor reply to its question; it")
            print("  CHANGES THE MODEL in reply to one. Fix the read fragment's")
            print("  reach or the writer's wording; never leave it because the")
            print("  rank looks close.")

        # ------------------------------------------------------------------
        # A ROUTING TABLE IS A COMMENT, AND COMMENTS ARE NOT INDEXED.
        #
        # Added 2026-09-01, after OVERRIDE_GRAPHICS_IN_VIEW was found claiming
        # "make these red" in its routing table and never declaring it - so the
        # sentence resolved to GROUP_ELEMENTS. heron_search indexes
        # semantic-identity, the utterances, the capability, the domain and the
        # purpose. A table saying "-> here" records a DECISION that retrieval
        # cannot act on.
        #
        # The audit found 69 such claims across half the library, 23 of them
        # reaching the wrong fragment - including "zoom to these" building an
        # MEP fitting and "write that up" reaching a bulk parameter WRITE.
        #
        # Measured through `find`, the entry point the host calls, for the same
        # reason the risk section is: a claim about consequence must ask the
        # thing that actually happens.
        #
        # A claim on TWO tables is a different fault and is reported as one: two
        # comments disagreeing is invisible to every other check here.
        unheard = []
        claims = {}

        for name in sorted(os.listdir(FRAGMENTS)):
            path = os.path.join(FRAGMENTS, name, "fragment.yaml")
            if not os.path.exists(path):
                continue
            with open(path, encoding="utf-8") as fh:
                text = fh.read()

            import yaml
            doc = yaml.safe_load(text)
            fid = doc.get("id")
            # A retired card's table is its record, not a claim: it answers
            # nothing, and its successor holds the rows it still wants.
            if retired(doc):
                continue
            spoken = set((u or "").strip().lower() for u in (doc.get("utterances") or []))

            for sentence in routing_claims(text):
                claims.setdefault(sentence.lower(), set()).add(fid)

                if sentence.lower() in spoken:
                    continue

                answer = RETRIEVE.find(store, sentence, limit=1)
                served = getattr(answer, "fragment_id", None)
                if served == fid:
                    continue

                unheard.append((sentence, fid, served or "-"))

        contested = sorted((s, ids) for s, ids in claims.items() if len(ids) > 1)

        print()
        if not unheard and not contested:
            print("EVERY SENTENCE A ROUTING TABLE CLAIMS ACTUALLY REACHES IT.")
            print()
            print("  A routing table is a COMMENT and the index does not read")
            print("  one - it reads semantic-identity, the utterances, the")
            print("  capability, the domain and the purpose. So a table saying")
            print("  \"-> here\" is a decision retrieval cannot act on unless the")
            print("  sentence is ALSO an utterance, or something else carries it")
            print("  there. This says one of those is true for all of them.")
        else:
            if unheard:
                print("CLAIMED IN A ROUTING TABLE AND NOT REACHED (%d):" % len(unheard))
                print()
                for sentence, fid, served in unheard:
                    print("  %-44s %s claims it; %s is SERVED"
                          % ('"' + sentence + '"', fid, served))
                print()
                print("  The table records a decision; the index never saw it.")
                print("  Either declare the sentence as an utterance, or change")
                print("  the table - but do not leave the two disagreeing.")
            if contested:
                print()
                print("ONE SENTENCE CLAIMED BY TWO TABLES (%d):" % len(contested))
                print()
                for sentence, ids in contested:
                    print("  %-44s %s" % ('"' + sentence + '"', ", ".join(sorted(set(ids)))))
                print()
                print("  Two comments disagreeing, which no other check here can")
                print("  see. Decide which fragment owns it and drop the claim")
                print("  from the other.")

        print()
        print("SENTENCES TWO FRAGMENTS BOTH WANT (%d of %d):" % (len(taken), total))
        print()
        for said, fid, rank, winner in taken:
            print("  %-44s %s is #%-4s  %s answers instead"
                  % ('"' + said + '"', fid, rank, winner))
        print()
        print("MEASURED ON THE KEYWORD ROUTE ALONE - read that before acting.")
        print("`taken` is built from SEARCH.keywords, which is ONE HALF of the")
        print("fusion and is not what the host calls. `find` resolves an exact")
        print("declared phrasing by IDENTITY before any ranking runs, so a line")
        print("here can be a sentence the host already answers correctly.")
        print()
        print("  Check one before fixing it:")
        print("    heron_brain.lookup(\"the sentence\")  -> what the host does")
        print()
        print("  Written 2026-09-02, after this section misled two consecutive")
        print("  sessions into editing fragments to chase ranks that `find` was")
        print("  already getting right. The section above about writers says it")
        print("  measures through `find` and says so loudly; this one did not")
        print("  say anything, and looked like a defect list.")
        print()
        print("None of these is automatically a defect, and the exit code says so.")
        print("Three things one can be, and they need different answers:")
        print()
        print("  * the OTHER fragment is genuinely the better answer to that")
        print("    sentence - in which case the loser's utterance is wrong")
        print("  * the sentence names a COMPOSITION (filter then act), which no")
        print("    fragment can win and a SKILL should claim")
        print("  * a genuine collision, where one of the two must be reworded")
        print()
        print("What is NEVER the answer: weakening an utterance that is exactly")
        print("what somebody says, to buy back a rank. See brain/retrieval-history.md.")
        return 0
    finally:
        store.close()


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
