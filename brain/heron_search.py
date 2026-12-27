# Heron-Agent:  HERON-RAG-RET-003, HERON-RAG-IDX-010
# Heron-Step:   9
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
Finding a fragment by the exact words somebody typed.

    python brain/heron_search.py "select all ducts"

Step 9 of docs/27-build-order.md. Keywords BEFORE meaning, deliberately.

WHY EXACT WORDS COME FIRST (docs/05 s4)
---------------------------------------
BIM requests are full of tokens that must match exactly and that embeddings
handle worst: OST_DuctCurves, RBS_DUCT_BOTTOM_ELEVATION, a shared-parameter
GUID, "Revit 2024". Semantic search returns the NEARLY right parameter with
confidence, and in a system that can modify a model, nearly right is worse than
nothing. So this layer exists first and answers on its own wherever it can.

THREE ROUTES, AND ask() SAYS WHICH ONE ANSWERED
-----------------------------------------------
  identity   the request IS a fragment's canonical phrasing, or a capability's
             own name. One lookup, no search, no model call. The 400th "select
             all ducts" should cost what the 1st did minus the thinking
  cache      this exact wording was resolved before. Also one lookup - it is
             what the user actually says, rather than what the fragment is
             called
  keywords   FTS5 over the scope, ranked. The ordinary path

The route is reported rather than hidden, because "did it think, or did it
remember" is the question anybody debugging this will ask first.

ONLY THE IDENTITY ROUTE MAY RUN WITHOUT ASKING
----------------------------------------------
And only on a card still in the library - RUNNABLE_UNASKED, every status
before DEPRECATED. It was PROVEN and PRODUCTION alone until D-249, which made
a status a label that gates nothing. The cache
returns a CANDIDATE, never a decision: it records what was resolved before,
including what a human accepted, and replaying that silently would let one
accepted guess harden into a habit.

THE CACHE IS A CACHE
--------------------
Losing it costs a slower lookup and nothing else. It is the one thing in a
scope store that is not derivable from the files on disk, which is exactly why
it may never be the reason an answer is right.
"""

import io
import os
import re
import hashlib
import sqlite3
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_scope as SCOPE                                   # noqa: E402
import heron_fragment as FRAG                                 # noqa: E402
import heron_local_tools as LOCAL                            # noqa: E402

# THE STATUSES A CARD MAY RUN BY ON AN EXACT IDENTITY MATCH, WITHOUT ASKING -
# every status a card is still in the library at, read off docs/09's ladder:
# everything before DEPRECATED. D-249: a card's status is a label, as in Heron
# for AutoCAD, and gates nothing - the padlocks, Ask to Keep, Ask to Delete, a
# dry run and Revit's Undo are the safety. It was PROVEN and PRODUCTION alone
# until then, so a DRAFT the modeller's own words named exactly cost the host
# a turn to choose what was already chosen.
RUNNABLE_UNASKED = FRAG.STATUSES[:FRAG.STATUSES.index("DEPRECATED")]

# The statuses a card leaves the library by, read off docs/09's ladder rather
# than typed: everything from DEPRECATED on. Such a card claims no exact
# phrasing in the identity table - see index().
RETIRED_FRAGMENTS = FRAG.STATUSES[FRAG.STATUSES.index("DEPRECATED"):]

# FTS5's own syntax characters. A user typing "300x300 duct?" is asking a
# question, not writing a query, and an unescaped ? or - is a syntax error
# rather than a poor result - which would read to them as Heron being broken.
_FTS_UNSAFE = re.compile(r'[^\w\s]', re.UNICODE)


def normalise(text):
    """One phrasing, one key. Case, spacing and trailing punctuation are not
    what makes two requests different."""
    return re.sub(r"\s+", " ", (text or "").strip().lower()).rstrip(".!?")


# Text between a pair of quote marks. A mark straight after a letter or a digit
# opens nothing, so 12" x 8" is two sizes in inches, 10' long is in feet, and
# the apostrophe in "the architect's link" is an apostrophe.
_QUOTED = re.compile(
    r'''(?<![\w"])"([^"]*)"(?!\w)'''
    r'''|\u201c([^\u201d]*)\u201d'''
    r'''|\u2018([^\u2019]*)\u2019(?!\w)'''
    r'''|(?<![\w'])'([^']+)'(?!\w)''')


def _on_a_card(store, name):
    """Whether some card writes this name - these words, these capitals."""
    words = _FTS_UNSAFE.sub(" ", name).split()
    if not words or not name[:1].isupper():
        return False
    spelt = re.compile(r"(?<!\w)%s(?!\w)" % r"\s+".join(
        re.escape(part) for part in name.split()))
    rows = store.execute(
        "SELECT * FROM fragment_text WHERE fragment_text MATCH ?",
        ('"%s"' % " ".join(words),))
    return any(spelt.search(str(value)) for row in rows for value in tuple(row))


def without_quoted(store, text):
    """(the sentence the two searches read, what was left out of it).

    WHAT A MODELLER PUTS IN QUOTES IS A NAME OR A NOTE OF HIS OWN, and it says
    nothing about which tool he wants: "is there a view called 'Delete Later'"
    was answered with DELETE_ELEMENTS, and "select the ducts whose Comments say
    'remove insulation'" with the tool that removes it. So the quoted words are
    left out of the ranking, and only of the ranking: a phrase a card declares,
    and a tool's own name, are matched on the whole sentence before this runs.

    A NAME A CARD WRITES STAYS. Revit's own words are quoted too - untick "Room
    Bounding", the "Base Offset" of these walls - and those do say the job. It
    must start with a capital and be written the same on the card, which tells
    "Room Bounding" from a comment that happens to read "remove insulation".

    This is spelling, not meaning: nothing here decides what was asked for
    (D-01). A sentence that is ONLY quoted text is read whole, as before.
    """
    text = text or ""
    dropped = []

    def judge(match):
        name = next(g for g in match.groups() if g is not None).strip()
        if _on_a_card(store, name):
            return match.group(0)
        if name:
            dropped.append(name)
        return " "

    kept = _QUOTED.sub(judge, text)
    if not dropped or not _FTS_UNSAFE.sub(" ", kept).split():
        return text, []
    return re.sub(r"\s+", " ", kept).strip(), dropped


def _fts_query(text):
    """A user's sentence, as something FTS5 will accept.

    Every word becomes a prefix term joined by OR, so a partial word still
    matches and a missing word does not empty the result. Punctuation is
    dropped rather than escaped: it carries no meaning in a lookup and every
    one of these characters means something to FTS5.
    """
    terms = []
    for word in _FTS_UNSAFE.sub(" ", text or "").split():
        if not word:
            continue
        # PREFIX MATCHING ONLY WHERE A PREFIX MEANS SOMETHING.
        #
        # The point of a prefix is to catch word endings - duct, ducts,
        # ducting. A word of three characters or fewer has no stem worth
        # matching: "in*" hits instance, internal, insulation; "me*" hits
        # measure, member, metadata; "the*" hits there, these, thermal. Every
        # one of those is a false hit, and enough of them together outrank the
        # one word in the sentence that actually carried meaning.
        #
        # This was invisible with two fragments and wrong with seven: "show me
        # every duct in the model" ranked the SELECTION fragment above the duct
        # filter, because five stopword prefixes outvoted one real term. Found
        # by the library growing, which is the only way this class of defect
        # ever shows up.
        terms.append('"%s"*' % word if len(word) > 3 else '"%s"' % word)
    return " OR ".join(terms)


class Answer(object):
    """What a lookup found, and how."""

    def __init__(self, route, fragment_id=None, candidates=None, autorun=False,
                 note="", contest=None, backends=None):
        self.route = route                 # identity | cache | keywords | nothing
        self.fragment_id = fragment_id
        self.candidates = candidates or []
        self.autorun = autorun
        self.note = note

        # HOW CONTESTED THIS ANSWER WAS - a heron_retrieve.Contest, or None on
        # the routes that do not rank anything (identity, cache, nothing).
        # Carried rather than folded into `note` because a number a caller can
        # read is worth more than a sentence it has to parse back out.
        self.contest = contest

        # WHICH OPTIONAL BACKENDS ACTUALLY RAN ON THIS ANSWER, recorded by the
        # route that ran them and never re-derived afterwards. Asking a
        # backend whether it is INSTALLED, after the search, answers a
        # different question: a warm-up finishing between the search and the
        # question labels a lexically-answered query "model". It was live.
        # Found by a review 2026-09-11.
        #
        # None on the routes that record nothing, which a caller reads as "not
        # said" rather than as "not used".
        self.backends = backends

    def __repr__(self):
        return "<Answer %s %s%s>" % (self.route, self.fragment_id or "-",
                                     " AUTORUN" if self.autorun else "")


# ---------------------------------------------------------------------------
# The index
# ---------------------------------------------------------------------------

def ensure_tables(store):
    """FTS5 over what the scope knows, plus the utterance cache."""
    store.db.executescript("""
        CREATE VIRTUAL TABLE IF NOT EXISTS fragment_text USING fts5(
            id UNINDEXED,
            semantic_identity,
            capability,
            domain,
            purpose
        );
        CREATE TABLE IF NOT EXISTS utterances (
            utterance   TEXT PRIMARY KEY,
            fragment_id TEXT NOT NULL,
            hits        INTEGER NOT NULL DEFAULT 1,
            fingerprint TEXT
        );
        CREATE TABLE IF NOT EXISTS identities (
            phrase      TEXT PRIMARY KEY,
            fragment_id TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS index_state (
            name   TEXT PRIMARY KEY,
            digest TEXT NOT NULL
        );
    """)
    # A store built before D-61 has the table without the column. ADD COLUMN is
    # the whole migration: an existing row keeps a NULL fingerprint, and
    # forget_stale() treats NULL as "written before anyone was checking" and
    # drops it. Losing a cache row costs one lookup; keeping one that no longer
    # matches its fragment is the failure this column exists to stop.
    try:
        store.db.execute("ALTER TABLE utterances ADD COLUMN fingerprint TEXT")
    except sqlite3.OperationalError as exc:
        if "duplicate column" not in str(exc):
            raise
    store.db.commit()


# The two separators the digest below joins with. Written as code points
# rather than as escapes because they must never be confused with anything a
# fragment could legitimately contain: UNIT SEPARATOR between the fields of one
# row, RECORD SEPARATOR between rows. A comma would have made "a,b" and "a","b"
# hash the same.
FIELD_SEP = chr(31)
ROW_SEP = chr(30)

# BUMP THIS WHENEVER `index()` DERIVES ANYTHING DIFFERENTLY - what goes into
# `fragment_text`, how a phrase is normalised, how a clash is resolved.
#
# WITHOUT IT A CODE-ONLY REPAIR NEVER TAKES EFFECT. The digest is computed from
# the fragment rows and the files, so an upgrade that changes this function
# without changing a single fragment still matches the digest the PREVIOUS
# version wrote - and `_Open` never passes `force=True`, so the old tables
# would be served until some unrelated fragment happened to change. Named by
# review on PR #198.
#
# 3: `rerank_said`, the utterances a re-ranker reads beside a card's identity.
# 4: `rerank_said` is gone with the re-ranker (D-201) - dropped on the next
#    re-index, so a store built at 3 is rebuilt once and sheds it.
INDEX_FORMAT = 4


def library_digest(store, cards=None):
    """What `index()` would read, hashed without parsing any of it.

    `cards` is the card folder `index()` reads - this checkout's by default,
    the main checkout's for the shared store (heron_scope.builds_from, rows
    136 and 5b-404).

    TWO HALVES, BECAUSE `index()` READS TWO SOURCES. The store supplies the
    fragment ROWS - id, semantic identity, capability, domain - and the files
    supply the prose, the purpose and the utterances. A digest over the files
    alone would call a temporary store built for a test identical to the global
    one, because both read the same folder off disk.

    THE FILES ARE HASHED AS BYTES AND NEVER PARSED. `FRAG.load_all()` is the
    expensive half of indexing - measured 2026-09-19 at 3.27s for 395 fragments
    against 0.33s to read and hash the same files - so deciding whether to
    parse must not itself cost a parse. Bytes rather than mtime, for the reason
    docs/05 s7 and `heron_embed.index` both give: a git checkout moves every
    file's mtime without changing a character.

    AND SINCE ROW 5b-271 THEY ARE NOT EVEN READ WHEN NOTHING MOVED. Each file
    goes in as `heron_fragment.file_mark()` - the hash of its bytes, re-read
    only when its stat has changed - so the digest is still about content and
    a quiet lookup opens no file at all. On the owner's PC this function was
    1.08 s of a 2.1 s lookup.
    """
    digest = hashlib.blake2b(digest_size=16)
    digest.update(("search-index/%d" % INDEX_FORMAT + ROW_SEP).encode("utf-8"))

    for row in store.fragments():
        digest.update((FIELD_SEP.join([
            row["id"] or "", row["semantic_identity"] or "",
            row["capability"] or "", row["domain"] or ""]) + ROW_SEP)
            .encode("utf-8"))

    root = cards or FRAG.FRAGMENTS_DIR
    if os.path.isdir(root):
        # D-248: a local tool in use is hashed from its local copy.
        for name in LOCAL.card_names(root):
            folder = LOCAL.card_folder(root, name)
            if not os.path.isdir(folder):
                continue
            digest.update((name + FIELD_SEP).encode("utf-8"))
            try:
                digest.update(FRAG.file_mark(
                    os.path.join(folder, "fragment.yaml"))[0])
                # THE IMPLEMENTATION COUNTS, AND LEAVING IT OUT BROKE SOMETHING
                # THIS FUNCTION DOES NOT OWN. Found by review on PR #198.
                # `index()` also calls `forget_stale()`, which drops cached
                # wordings whose fragment FINGERPRINT has moved - and D-61
                # computes that fingerprint from the IMPLEMENTATION, precisely
                # so that editing the C# invalidates evidence recorded against
                # it. Hashing only `fragment.yaml` meant an impl edit left the
                # digest unchanged, the skip was taken, `forget_stale` never
                # ran, and the cache kept answering from wordings confirmed
                # against code that no longer exists. A fragment .cs is LIVE -
                # it is sent on every call - so that window had no end.
                for release, mark in _impl_marks(folder):
                    digest.update(release.encode("utf-8"))
                    digest.update(mark)
            except (IOError, OSError):
                # A folder with no readable fragment.yaml is a REAL state -
                # load_all() records it as a problem and carries on - so it has
                # to hash to something stable rather than be skipped, or such a
                # folder appearing and disappearing would not move the digest.
                digest.update(b"unreadable")
            digest.update(ROW_SEP.encode("utf-8"))
    return digest.hexdigest()


def _impl_marks(folder):
    """[(release folder, file_mark)] for each `impl/*/fragment.cs`, in name
    order - what `glob` matched before row 5b-271, without its per-folder cost.
    A release folder with no fragment.cs is skipped, as the glob skipped it; a
    file that is there and cannot be read raises, as reading it did."""
    impl = os.path.join(folder, "impl")
    try:
        releases = sorted(os.listdir(impl))
    except OSError:
        return []
    marks = []
    for release in releases:
        if release.startswith("."):
            continue                    # glob's "*" never matched a dot-name
        try:
            mark = FRAG.file_mark(os.path.join(impl, release, "fragment.cs"))[0]
        except (FileNotFoundError, NotADirectoryError):
            continue
        marks.append((release, mark))
    return marks


def index(store, force=False, source=SCOPE.ASK):
    """Rebuild the searchable text from the fragments the scope holds.

    Reads the fragment files for their purpose - the store keeps the metadata,
    the file keeps the prose, and duplicating the prose into the store would be
    a second copy to keep in step.

    IT DOES NOTHING WHEN NOTHING HAS CHANGED, AND THAT IS A CORRECTNESS FIX
    RATHER THAN A SAVING. FRAGMENT-ISSUES row 136: `heron_brain._Open` calls
    this on EVERY lookup, and this function opened with `DELETE FROM
    identities`. The knowledge store is ONE file for every checkout on the
    machine, so asking Heron a question from one worktree silently replaced
    what Heron knew with that worktree's opinion - measured 2026-09-19, six
    phrases confirmed present by name and gone after a single lookup from a
    tree that did not declare them. EVERY READER WAS A WRITER.

    THE SIBLING ALREADY HAD THE DISCIPLINE AND THIS HALF WAS MISSED.
    `heron_embed.index` has been content-hashed per row since docs/05 s7, and
    `_Open`'s own docstring says indexing is content-hashed ON BOTH ROUTES.
    That sentence was true of the embedding and false here - which is exactly
    why a reader reassured about COST would never go looking for a DELETE.

    WHAT IT DOES NOT FIX, AND MUST NOT BE READ AS FIXING: two trees whose
    fragments genuinely DIFFER still hash differently, so each still rebuilds
    from its own files. A routing repair is durable only once every tree on the
    machine declares it, which means MERGED. What this removes is the
    destruction in the case where there was nothing to destroy - which is every
    lookup in a shipped Heron, where there is one tree and it does not change
    between questions.

    THAT HALF WAS CLOSED ON 2026-10-21, for the store where it mattered - the
    SHARED one, every chat on the PC reads. The owner chose "Always build from
    main": the cards read here are `source`, which defaults to
    heron_scope.builds_from()'s answer for this store's own file - the main
    checkout's cards for the shared store, from whichever checkout asks, so
    every chat hashes the same files and the index is written once per change
    on main, never back and forth between trees. A private store
    (HERON_KNOWLEDGE of its own) still reads this checkout's cards. `source`
    None - main's cards are not on disk anywhere - writes nothing at all, and
    the store is served as it stands. A worktree's unmerged words reach a
    lookup only through a store of its own.

    Returns `(written, skipped)`, matching `heron_embed.index` - a skip is
    `(0, rows)` and a rebuild is `(rows, 0)`, so `heron_index._counts` reports
    what actually happened rather than reading a bare number as work done.

    `force=True` rebuilds regardless, matching `heron_embed.index` - but never
    from cards builds_from() refused.
    """
    ensure_tables(store)

    if source is SCOPE.ASK:
        source = SCOPE.builds_from(getattr(store, "path", None))
    if source is None:
        row = store.execute(
            "SELECT COUNT(*) AS n FROM fragment_text").fetchone()
        return 0, (row["n"] if row else 0)
    cards, checkout = source

    want = library_digest(store, cards)
    held = None if force else _already_indexed(store, want)
    if held:
        return 0, held

    # THE LOCK FIRST, THEN THE QUESTION AGAIN. Two chats opening one empty store
    # both get this far. The second waits here until the first is done, finds
    # the work done, and does none of it - where it would have written every
    # card a second time, and the table takes any number of rows for one card.
    # One transaction to the end: what goes wrong half-way leaves the old index.
    store.execute("BEGIN IMMEDIATE")
    try:
        want = library_digest(store, cards)
        held = None if force else _already_indexed(store, want)
        if held:
            store.db.rollback()
            return 0, held
        indexed = _write_index(store, cards, checkout, want)
        store.db.commit()
    except BaseException:
        store.db.rollback()
        raise
    # (written, skipped), MATCHING `heron_embed.index`. It used to return a
    # bare count, and `heron_index._counts` reads a scalar as
    # `(written, 0)` - so the moment this function learned to skip, every
    # no-op call reported that it had REWRITTEN the whole library while the
    # vector index beside it correctly reported nothing. An audit that says
    # the opposite of what happened is worse than no audit. Found by review
    # on PR #198.
    return indexed, 0


def _already_indexed(store, want):
    """How many cards the index holds when it is `want`'s and whole; else None.

    THE DIGEST ALONE IS NOT ENOUGH. It says the INPUT is unchanged, and
    the caller needs the OUTPUT to be there. A store whose rows were
    cleared by hand, or left empty by a write that did not finish,
    matches its own digest perfectly and answers nothing - so the skip is
    taken only when there is something to skip TO.

    BOTH TABLES, NOT ONE. `identities` is an INDEPENDENT output and it is
    the one `short_circuit()` reads; checking only `fragment_text` meant
    that a dropped or half-restored identity table matched its digest,
    `ensure_tables()` recreated it EMPTY, and the skip returned without
    rebuilding it - so every exact-phrase route stayed missing while the
    declarations sat in the files, and even an explicit rebuild would not
    have brought them back. Found by review on PR #198.

    AND ONE ROW A CARD, NO MORE AND NO FEWER. A store two writers filled at once
    held every card twice under a digest that matched: a top ten of five cards,
    for good. Counted against the cards, it is built again at the next open.
    """
    have = store.execute(
        "SELECT digest FROM index_state WHERE name = 'search'").fetchone()
    if not have or have["digest"] != want:
        return None
    rows = store.execute(
        "SELECT (SELECT COUNT(*) FROM fragment_text) AS texts, "
        "(SELECT COUNT(*) FROM identities) AS ids").fetchone()
    if rows["ids"] and rows["texts"] == store.count():
        return rows["texts"]
    return None


def _write_index(store, cards, checkout, want):
    """The whole index, written again inside the caller's transaction."""
    store.execute("DELETE FROM fragment_text")
    store.execute("DELETE FROM identities")
    # A store indexed before D-201 holds the re-ranker's table; nothing reads it.
    store.execute("DROP TABLE IF EXISTS rerank_said")

    on_disk, _ = FRAG.load_all(cards, checkout=checkout)

    # D-61. The searchable text is rebuilt from the files every time, so a
    # fragment whose purpose changed is searched correctly the moment this
    # runs. The CACHE is the one thing that would survive that unchanged, and
    # it is the one thing that answers WITHOUT SEARCHING. Forgetting the rows
    # written against bytes that have since changed belongs here, in the same
    # pass, for the same reason.
    #
    # on_disk is handed over rather than reloaded: load_all() is the expensive
    # part and D-24 says re-indexing must stay free.
    _forget_stale(store, on_disk)

    indexed = 0

    for row in store.fragments():
        frag = on_disk.get(row["id"])
        purpose = (frag.data.get("purpose", "") if frag else "")
        said = frag.utterances() if frag else []

        # The utterances go into the searchable text as well as into the
        # identity table. They carry the words a modeller actually uses -
        # "ducts", "OST_DuctCurves", "on level 2" - none of which appear in a
        # capability named for the general case.
        store.execute(
            "INSERT INTO fragment_text (id, semantic_identity, capability, "
            "domain, purpose) VALUES (?,?,?,?,?)",
            (row["id"], " ".join([row["semantic_identity"]] + said),
             row["capability"], row["domain"], purpose))

        # A RETIRED CARD CLAIMS NO SENTENCE. A DEPRECATED or ARCHIVED card is
        # kept so its record is never destroyed, not so it can answer - and
        # its words are the ones its successor took over when the two were
        # merged. Left in this table, each of them would clash with the
        # successor's copy and turn the phrase `__ambiguous__`: the sentence
        # the merge moved would reach NEITHER card by its exact words. The
        # file's status is read, because the file is the authority.
        if frag is not None and frag.status in RETIRED_FRAGMENTS:
            indexed += 1
            continue

        for phrase in [row["semantic_identity"]] + said:
            key = normalise(phrase)
            if not key:
                continue
            clash = store.execute(
                "SELECT fragment_id FROM identities WHERE phrase = ?",
                (key,)).fetchone()
            if clash and clash["fragment_id"] != row["id"]:
                # Two fragments claiming one phrasing cannot both be the
                # short-circuit answer for it. Neither is, and the sentence
                # falls through to the ranked search where a human can see
                # both - which is the honest outcome, not the tidy one.
                store.execute("DELETE FROM identities WHERE phrase = ?", (key,))
                store.execute(
                    "INSERT OR REPLACE INTO identities (phrase, fragment_id) "
                    "VALUES (?, ?)", (key, "__ambiguous__"))
                continue
            if clash and clash["fragment_id"] == "__ambiguous__":
                continue
            store.execute(
                "INSERT OR REPLACE INTO identities (phrase, fragment_id) "
                "VALUES (?,?)", (key, row["id"]))
        indexed += 1

    # AFTER the work and never before. A digest written first tells the next
    # reader the table is current while this one is still filling it, and a
    # crash in between leaves a store that skips a rebuild it never did.
    store.execute(
        "INSERT OR REPLACE INTO index_state (name, digest) VALUES ('search', ?)",
        (want,))
    # WHICH TREE THIS CAME FROM. The store is ONE file for every checkout on
    # the machine, so a rebuild replaces what Heron knows with the opinion of
    # whichever worktree asked last - FRAGMENT-ISSUES row 131, where a
    # fragment edit that had been verified live was ABSENT again minutes
    # later with nothing run but `grep`, because two other trees were up and
    # neither carried it. This function knew both paths all along and
    # recorded neither, so nothing anywhere could name the winner.
    #
    # IT RECORDS AND DOES NOT REFUSE. Whether a scope should be per-worktree,
    # or whether this should decline to rebuild from a tree that is not the
    # one the store was built for, is the open policy question row 131 leaves
    # to the owner - and a library function that started refusing would
    # settle it by accident. Naming the tree is the half that cannot break a
    # caller, which is row 71's rule one layer down.
    #
    # THE OWNER SETTLED IT ON 2026-10-21 - "Always build from main" - and the
    # rule is heron_scope.builds_from(), asked above: what is recorded here
    # is the card folder this index was really made from, the main
    # checkout's for the shared store whichever checkout asked.
    store.execute(
        "INSERT OR REPLACE INTO index_state (name, digest) "
        "VALUES ('search_root', ?)",
        (os.path.abspath(cards).replace(os.sep, "/"),))

    return indexed


# ---------------------------------------------------------------------------
# The three routes
# ---------------------------------------------------------------------------

_ON_DISK = {"signature": None, "by_id": {}}


def indexed_from(store):
    """The fragment folder the store was last rebuilt from, or None.

    None is a LEGITIMATE answer and not an error: a store written before this
    was recorded has no row, and saying so is different from naming a tree.
    D-52's rule - an absent measurement is not a clean one.

    Nobody is refused on the strength of this. It exists so that a sweep
    printing the store's fingerprint can also print WHOSE fragments are in
    it, which FRAGMENT-ISSUES row 131 is the cost of not knowing.
    """
    try:
        row = store.execute(
            "SELECT digest FROM index_state WHERE name = 'search_root'"
        ).fetchone()
    except sqlite3.OperationalError as exc:
        # THE NORMAL CASE IS THE TABLE NOT BEING THERE YET, and only that.
        # Anything else is a broken store, and swallowing it would answer
        # "no tree recorded" about a store that cannot be read at all - the
        # plausible zero D-52 exists to stop.
        if "no such table" not in str(exc):
            raise
        return None
    return row["digest"] if row else None


def _disk_signature(root=None):
    """A cheap fingerprint of every fragment.yaml - 395 stat() calls, ~3 ms."""
    root = root or FRAG.FRAGMENTS_DIR
    marks = []
    try:
        for name in LOCAL.card_names(root):
            path = os.path.join(LOCAL.card_folder(root, name), "fragment.yaml")
            try:
                marks.append((name, os.stat(path).st_mtime_ns))
            except OSError:
                continue
    except OSError:
        return None
    return tuple(marks)


def disk_status(fid, root=None):
    """The `heron-status:` ON DISK for one fragment id, or None. For many ids
    in one call, take `disk_statuses` once: each call here walks every card's
    modified time again (row 127 is why it must)."""
    return disk_statuses(root).get(fid)


def disk_statuses(root=None):
    """The `heron-status:` ON DISK of every fragment, by id. {} when the cards
    could not be read. The map is never changed after it is returned: a card
    that moves makes a new one, for the next caller.

    FRAGMENT-ISSUES ROW 127, AND THE POINT IS WHICH SOURCE IS AUTHORITATIVE.
    `short_circuit` reads a fragment's status out of the `fragments` table -
    the INDEX - and `heron_lookup` then says *"X is PROVEN, so it may run
    without asking"*. On 2026-09-19 it said exactly that about a fragment that
    had been demoted to DRAFT the same morning, and closed the same reply with
    a 312/83 total derived live from disk. One reply, two sources, and the
    stale one was carrying an AUTHORISATION.

    THE INDEX IS NOT AT FAULT FOR BEING STALE - it is a cache, and
    [row 116](../docs/FRAGMENT-ISSUES.md) and [row 136](../docs/FRAGMENT-ISSUES.md)
    already record that one `global.db` serves every worktree and is rebuilt
    wholesale by whoever asks last. What is at fault is reading a PERMISSION
    from a cache when the file it caches is on the same disk.

    SO WHY NOT `FRAG.load_all()`, WHICH IS ALREADY THE AUTHORITY? Measured:
    **1.95 s**, because it parses every contract. A lookup cannot pay that. A
    SHALLOW read of the two top-level lines this needs costs **9 ms** for all
    395, and a stat walk to know whether even that is needed costs 3 ms - so
    the map is built once and rebuilt only when a file actually changes. Same
    answer as the authority gives, at a thousandth of the price.

    An id that is not in it is unknown, or could not be read, and every caller
    treats that as "do not grant" - see `may_run_unasked`.
    """
    signature = _disk_signature(root)
    if signature is None:
        return {}
    if _ON_DISK["signature"] != signature:
        found = {}
        base = root or FRAG.FRAGMENTS_DIR
        for name, _mark in signature:
            path = os.path.join(LOCAL.card_folder(base, name), "fragment.yaml")
            this_id, this_status = None, None
            try:
                with io.open(path, encoding="utf-8") as handle:
                    for line in handle:
                        # TOP LEVEL ONLY. `id:` appears indented inside the
                        # contract on some fragments, and taking the first
                        # match anywhere would read a need's name as the
                        # fragment's.
                        if line.startswith("id:"):
                            this_id = line.split(":", 1)[1].strip()
                        elif line.startswith("heron-status:"):
                            this_status = line.split(":", 1)[1].strip()
                        elif line.startswith("contract:"):
                            break
            except (IOError, OSError):
                continue
            if this_id and this_status:
                found[this_id] = this_status
        _ON_DISK["signature"] = signature
        _ON_DISK["by_id"] = found
    return _ON_DISK["by_id"]


def may_run_unasked(fid, index_status, root=None):
    """(autorun, note). Permission needs BOTH the index and the disk to call
    the card live - in the library, not retired (D-249).

    IT CAN ONLY EVER WITHHOLD, AND IT WITHHOLDS ON ONE THING: the two sources
    DISAGREEING about whether the card is live. The index is a cache; the
    fragment's own file is the authority (FRAGMENT-ISSUES row 127), so a card
    the index still holds and its file has retired is offered, not run. Two
    live statuses that differ - a fixed tool in the local tools folder at
    DRAFT while the index, built from main, still says PROVEN (D-248) - are
    no disagreement here: under D-249 the status is a label, and either one
    would run.

    **Absence is a LEGITIMATE state**: a store can be built from another root,
    or from rows that never had a file (`tests/test_search.py` indexes a
    synthetic `FRG-QA-900` with `folder='x'` and no file anywhere). Where the
    disk says nothing, the index stands.
    """
    on_disk = disk_status(fid, root)

    if index_status in RUNNABLE_UNASKED and (on_disk is None
                                             or on_disk in RUNNABLE_UNASKED):
        return True, "%s is %s, so it may run without asking" % (fid,
                                                                 index_status)

    if index_status in RUNNABLE_UNASKED:
        return False, ("%s matched exactly, and the index says %s while the "
                       "fragment's own file says %s. The FILE is the authority "
                       "and the index is a cache, so it is offered, not run - "
                       "re-index to clear this (FRAGMENT-ISSUES row 127)"
                       % (fid, index_status, on_disk))

    return False, ("%s matched exactly but is %s - retired from the library, "
                   "so it is offered, not run" % (fid, index_status))


def as_capability(text):
    """`text` spelt as a capability's name would be, or None when no name can
    be spelt that way. "add family connector", "Add_Family_Connector" and
    "ADD_FAMILY_CONNECTOR" are one name; one word alone is never read as one."""
    name = re.sub(r"[\s_-]+", "_", normalise(text)).strip("_").upper()
    return name if "_" in name and FRAG.CAPABILITY_PATTERN.match(name) else None


def by_name(store, text, keep=None):
    """(fragment_id, status) of the live card whose CAPABILITY this text names,
    or (None, None).

    FRAGMENT-ISSUES ROW 5b-2240. A name was ranked like any sentence, by the
    words it shares: ADD_FAMILY_CONNECTOR and SET_FAMILY_CONNECTOR_ROLES both
    answered REMOVE_FAMILY_CONNECTOR, a delete, and 62 of the 631 live names
    written exactly reached some other tool (measured 2026-12-21). `keep` is
    the caller's eligible ids: of two cards that provide one capability, one
    offered here comes first.
    """
    name = as_capability(text)
    if name is None:
        return None, None
    rows = [dict(r) for r in store.execute(
        "SELECT id, status, folder FROM fragments WHERE capability = ?",
        (name,)).fetchall()]
    rows = [r for r in rows if (r["status"] or "").upper() not in RETIRED_FRAGMENTS]
    if not rows:
        return None, None
    if len(rows) > 1:
        import heron_capability as CAP       # it imports this module
        rows = CAP.order_providers(rows)
    offered = [r for r in rows if keep is None or r["id"] in keep]
    row = (offered or rows)[0]
    return row["id"], row["status"]


_SUPERSEDED_BY = re.compile(r"^\s+superseded-by:\s*['\"]?([A-Z][A-Z0-9_]*)",
                            re.MULTILINE)


def merged_into(store, text, keep=None):
    """(old name, new name, fragment_id, status) when this text names a RETIRED
    capability and its card says which one took the job, else None.

    The other half of row 5b-2240: a retired name reached whatever shared its
    words - SELECT_BY_NUMERIC_PARAMETER answered REMOVE_PROJECT_PARAMETER -
    while its own card says `superseded-by:`. OFFERED, NEVER RUN: the caller
    named another tool, whose values this one may not take. And only when it is
    written as a name, with its underscores: "set view scale" is what somebody
    says, and stays a sentence, ranked like any other.
    """
    old = name = as_capability(text) if "_" in (text or "") else None
    seen = set()
    while name and name not in seen:
        seen.add(name)
        fid, status = by_name(store, name, keep)
        if fid:
            return (old, name, fid, status) if name != old else None
        row = store.execute("SELECT folder FROM fragments WHERE capability = ?",
                            (name,)).fetchone()
        if not row:
            return None
        try:
            with io.open(os.path.join(ROOT, row["folder"], "fragment.yaml"),
                         encoding="utf-8") as handle:
                found = _SUPERSEDED_BY.search(handle.read())
        except (IOError, OSError, UnicodeDecodeError):
            return None
        name = found.group(1) if found else None
    return None


def merged_note(moved):
    """What a reader is told about merged_into()'s answer."""
    old, new, _fid, status = moved
    return ("%s was merged into %s (%s), so that is the one offered. It is not "
            "run on the old name - check the values it takes" % (old, new, status))


def short_circuit(store, text, keep=None):
    """Route 1. The request IS a fragment's canonical phrasing, or a live
    capability's own name (by_name, where `keep` is explained).

    Returns (fragment_id, status) or (None, None). No search runs, and nothing
    is asked of a model - docs/05 s4: the common case should cost one lookup.

    A DECLARED PHRASE IS READ FIRST, so a card that declares another's name in
    plain words keeps them; none does today.
    """
    row = store.execute(
        "SELECT fragment_id FROM identities WHERE phrase = ?",
        (normalise(text),)).fetchone()
    if not row:
        return by_name(store, text, keep)
    if row["fragment_id"] == "__ambiguous__":
        # Ambiguous is a miss on purpose. Two fragments answering to one
        # sentence means the short circuit has no right answer, and picking
        # one would be the confident-wrong failure this layer exists to avoid.
        return None, None

    got = store.execute("SELECT status FROM fragments WHERE id = ?",
                        (row["fragment_id"],)).fetchone()
    if not got:
        # The identity table outlived its fragment. Treat as a miss rather than
        # returning an id nothing backs.
        return None, None
    return row["fragment_id"], got["status"]


def recall(store, text):
    """Route 2. This exact wording was resolved before."""
    row = store.execute(
        "SELECT fragment_id, hits FROM utterances WHERE utterance = ?",
        (normalise(text),)).fetchone()
    if not row:
        return None, 0

    alive = store.execute("SELECT 1 FROM fragments WHERE id = ?",
                          (row["fragment_id"],)).fetchone()
    if not alive:
        # The fragment is gone. A cache must never resurrect it.
        store.execute("DELETE FROM utterances WHERE utterance = ?",
                      (normalise(text),))
        store.db.commit()
        return None, 0
    return row["fragment_id"], row["hits"]


# WHAT COUNTS AS EVIDENCE THAT A WORDING RESOLVED CORRECTLY. D-61 answers
# Q-43, and this tuple is the answer rather than a description of it.
#
# THE ONLY ONE ACCEPTED IS `RAN`. A keyword hit is a CANDIDATE, never a
# decision - this file says so in its own header and in ask()'s note - and
# caching a candidate makes the guess permanent: the next identical wording
# returns by route 2 and never searches at all, so a wrong answer becomes the
# FAST answer. That is precisely the confident-wrong-retrieval failure the
# keyword layer was built to avoid, and wiring find() to remember() would have
# built it in one line.
#
# The identity route is not here either, for the opposite reason: it already
# answers in one lookup, so caching it saves nothing and only adds a row that
# can go stale.
RAN = "ran"


class NotEvidence(Exception):
    """Something tried to cache a guess."""


def remember(store, text, fragment_id, evidence):
    """
    Record that this wording resolved to this fragment. Requires evidence.

    `evidence` HAS NO DEFAULT ON PURPOSE. A default would make the safe call
    and the dangerous call look identical at the call site, and the dangerous
    one is the one somebody reaches for when they are wiring this up in a
    hurry. Every caller has to say what it knows, out loud, in the argument.

    The fingerprint of the fragment's implementation is stored with the row.
    recall() does not check it - route 2 is the fast route and hashing files on
    it would be the wrong trade - forget_stale(), which index() calls, does.
    """
    if evidence != RAN:
        raise NotEvidence(
            "the utterance cache takes %r and nothing else, and %r is not it. "
            "A wording may be remembered once the fragment it resolved to has "
            "RUN AND COME BACK - not because retrieval ranked it first. "
            "Caching a candidate turns a guess into the fast path (D-61, "
            "Q-43)." % (RAN, evidence))

    ensure_tables(store)
    key = normalise(text)
    mark = _fingerprint_of(store, fragment_id)

    store.execute(
        "INSERT INTO utterances (utterance, fragment_id, fingerprint) "
        "VALUES (?,?,?) "
        "ON CONFLICT(utterance) DO UPDATE SET hits = hits + 1, "
        "fragment_id = ?, fingerprint = ?",
        (key, fragment_id, mark, fragment_id, mark))
    store.db.commit()


def _fingerprint_of(store, fragment_id):
    """
    The hash of one fragment's implementation, loading ONE folder.

    MEASURED, not assumed. The first version called FRAG.load_all() here, which
    reads EVERY fragment file to use one of them: remember() took 1,522 ms.
    The store already knows this fragment's folder, and loading that one folder
    costs 3.6 ms with the hash itself at 0.2 - so remember() now takes 5.5 ms,
    277 times less, on a path a modeller is waiting on.

    The saving is not why this is written down. The obvious version LOOKED
    fine: load_all() is what index() calls, it was already imported, and the
    cost only appears if somebody times it. That is the shape worth keeping.
    """
    row = store.execute("SELECT folder FROM fragments WHERE id = ?",
                        (fragment_id,)).fetchone()
    if not row or not row["folder"]:
        return None
    folder = row["folder"]
    if not os.path.isabs(folder):
        folder = os.path.join(FRAG.ROOT, folder)
    try:
        frag = FRAG.load(folder)
    except Exception:
        # A fragment the store lists and the disk has lost. recall() already
        # refuses to serve one whose row is gone from `fragments`; this is the
        # other half - remember nothing rather than remember it unmarked, which
        # forget_stale() would drop on the next index anyway.
        return None
    return frag.fingerprint() if frag else None


def forget_stale(store, on_disk=None):
    """
    Drop every cached wording whose fragment is no longer what it was.

    recall() already handles the DELETED fragment - a cache must never
    resurrect one. This is the case it could not see: a fragment that is
    EDITED KEEPS ITS ID, so the row still points at something real and still
    answers, with the wording somebody confirmed against code that has since
    changed underneath it.

    Re-indexing is when Heron re-reads the files, so re-indexing is when a row
    written against the old bytes should die. The hash is Fragment.fingerprint()
    - the same one D-30 uses to call a proof stale - because a cached wording
    and a recorded proof go out of date for exactly the same reason and should
    not be able to disagree about when.

    A NULL fingerprint is a row from before this existed. It is dropped rather
    than trusted: one lookup is a cheap price for never serving a row nobody
    was checking.
    """
    ensure_tables(store)
    if on_disk is None:
        if not store.execute("SELECT 1 FROM utterances LIMIT 1").fetchone():
            return 0
        on_disk, _ = FRAG.load_all()
    dropped = _forget_stale(store, on_disk)
    if dropped:
        store.db.commit()
    return dropped


def _forget_stale(store, on_disk):
    """forget_stale(), COMMITTING NOTHING - making a table commits, and so did
    this, half-way through index() writing (ensure_tables is its caller's)."""
    rows = store.execute(
        "SELECT utterance, fragment_id, fingerprint FROM utterances").fetchall()
    dropped = 0
    for row in rows:
        frag = on_disk.get(row["fragment_id"])
        now = frag.fingerprint() if frag else None
        if row["fingerprint"] is None or now is None or now != row["fingerprint"]:
            store.execute("DELETE FROM utterances WHERE utterance = ?",
                          (row["utterance"],))
            dropped += 1
    return dropped


def keywords(store, text, limit=5):
    """Route 3. FTS5 over the scope, best first.

    Each row carries FTS5's own `rank` as `score`. It is bm25, so it is
    NEGATIVE and more negative is better. It is a MAGNITUDE, which the
    position in this list is not: reciprocal rank fusion keeps the order and
    throws the strength away by design, so this column is the only place the
    words route's own opinion of how well it matched survives at all.

    Nothing ranks on it. It is reported (heron_retrieve.Contest) so that a
    floor can one day be derived from a measurement instead of invented.
    """
    ensure_tables(store)          # asked before indexing is a normal order
    query = _fts_query(text)
    if not query:
        return []
    rows = store.execute(
        "SELECT t.id, t.rank AS score, f.capability, f.status, f.kind "
        "FROM fragment_text t JOIN fragments f ON f.id = t.id "
        "WHERE fragment_text MATCH ? ORDER BY rank LIMIT ?",
        (query, limit)).fetchall()
    return [dict(r) for r in rows]


def ensure_chunk_table(store):
    """FTS5 over the ingested documents. Separate from `fragment_text`.

    A DIFFERENT TABLE, NOT A WIDER ONE. A fragment and a clause have nothing
    in common to index - a fragment has a capability and a domain, a clause
    has a locator and a heading path - and one table with both sets of columns
    half empty would rank on the emptiness.
    """
    store.db.executescript("""
        CREATE VIRTUAL TABLE IF NOT EXISTS chunk_text USING fts5(
            id UNINDEXED,
            document_id UNINDEXED,
            locator,
            heading_path,
            text
        );
    """)
    store.db.commit()


def index_chunks(store):
    """Rebuild the searchable text for every ingested chunk.

    THE HEADING PATH IS AN INDEXED COLUMN, which is R-66 on the words side:
    a question that uses a SECTION's vocabulary rather than the clause's own
    can still reach the clause, because the section's words are in the row.

    Returns the number indexed. Zero when nothing has been ingested, which is
    the normal state of a fresh scope rather than a fault.
    """
    ensure_chunk_table(store)
    rows, digest, current = _clauses(store)
    if current:
        return len(rows)
    # The lock, then the question again - index()'s rule, for the same table
    # shape: two chats must not each fill it.
    store.execute("BEGIN IMMEDIATE")
    try:
        rows, digest, current = _clauses(store)
        if not current:
            store.execute("DELETE FROM chunk_text")
            for row in rows:
                store.execute(
                    "INSERT INTO chunk_text (id, document_id, locator, heading_path, "
                    "text) VALUES (?,?,?,?,?)",
                    (row["id"], row["document_id"], row["locator"] or "",
                     row["heading_path"] or "", row["text"] or ""))
            store.execute(
                "INSERT OR REPLACE INTO meta (key, value) "
                "VALUES ('chunk_text_fingerprint', ?)", (digest,))
        store.db.commit()
    except BaseException:
        store.db.rollback()
        raise
    return len(rows)


def _clauses(store):
    """(rows, digest, whether `chunk_text` is already these) - what there is to
    index and whether it has been. No clauses table reads as nothing to do."""
    try:
        rows = store.execute(
            "SELECT id, document_id, locator, heading_path, text "
            "FROM chunks").fetchall()
    except sqlite3.OperationalError as exc:
        # ONLY "THE TABLE IS NOT THERE". A locked database or a missing column
        # was read as "nothing has ever been ingested", so index_chunks()
        # returned 0 and LEFT ANY EXISTING chunk_text IN PLACE - retrieval then
        # went on answering from stale clauses with nothing saying the rebuild
        # had failed. The THIRD copy of this pattern: heron_retrieve.documents()
        # was corrected in one review round and heron_graph in another, and
        # this one did not get either fix. Found by a review 2026-09-11.
        if "no such table" not in str(exc):
            raise
        return [], None, True            # nothing has ever been ingested here

    # FREE WHEN NOTHING CHANGED, and it was NOT until 2026-09-11.
    #
    # mcp/server/heron_brain.py calls this on EVERY request - a catalogue
    # lookup, a fragment search, anything - and this function deleted the whole
    # FTS table and reinserted every chunk each time, with a comment at the
    # call site claiming it cost nothing when unchanged. That was true of the
    # embedding half, which is content-hashed, and never true of this half.
    # Found by a review.
    #
    # The fingerprint is over the ids and the text, so a re-ingest that changes
    # a clause changes it, and a re-open that changes nothing does not. It is
    # kept in `meta`, in the scope's own file, like every other derived fact.
    digest = hashlib.blake2b(
        "\n".join("%s\t%s" % (row["id"], row["text"] or "") for row in rows)
        .encode("utf-8"), digest_size=16).hexdigest()
    # AND THE DERIVED TABLE IS COUNTED, not assumed. The first version of
    # this skipped on the fingerprint alone, which keys on the SOURCE - so
    # emptying `chunk_text` and asking for a rebuild got a no-op and a silently
    # unsearchable store. Golden Rule 11 says deleting a derived thing is a
    # safe recovery action, and a rebuild that declines to rebuild breaks
    # exactly that. tests/test_document_retrieval.py deletes the table and
    # caught it inside a minute.
    have = store.execute(
        "SELECT value FROM meta WHERE key = 'chunk_text_fingerprint'"
    ).fetchone()
    built = store.execute("SELECT COUNT(*) AS n FROM chunk_text").fetchone()["n"]
    return rows, digest, bool(have and have["value"] == digest and built == len(rows))


# A document may be OFFERED at these. RETIRED is excluded the same way
# DEPRECATED is for fragments: the row survives so a record is never destroyed,
# not so it can be handed back as an answer.
OFFERABLE_DOCUMENTS = ("DRAFT", "REVIEWED")


def chunk_keywords(store, text, limit=5, statuses=OFFERABLE_DOCUMENTS):
    """Route 3, over documents. Same FTS5 treatment, a different corpus.

    THE LIFECYCLE FILTER IS IN THE QUERY, BEFORE THE LIMIT, and that is a
    correction rather than a preference. It used to return whatever ranked
    highest and let the caller drop the retired ones afterwards - so a document
    with a long retained history could fill the whole fetched window with its
    own old revisions, and the CURRENT standard, ranking just below them,
    disappeared behind it. Growing the window (`_until_filled`) softened that
    and could still hit its ceiling. Filtering here means the window is full of
    offerable rows to begin with. Found by a review 2026-09-11.
    """
    ensure_chunk_table(store)
    query = _fts_query(text)
    if not query:
        return []
    try:
        rows = store.execute(
            "SELECT t.id, t.rank AS score, t.document_id, t.locator "
            "FROM chunk_text t JOIN documents d ON d.id = t.document_id "
            "WHERE chunk_text MATCH ? AND d.status IN (%s) "
            "ORDER BY rank LIMIT ?" % ",".join("?" * len(statuses)),
            (query,) + tuple(statuses) + (limit,)).fetchall()
    except sqlite3.OperationalError as exc:
        # No `documents` table means nothing was ever ingested, which is a
        # normal state and not a fault. Anything else is.
        if "no such table" not in str(exc):
            raise
        return []
    return [dict(r) for r in rows]


def chunk_breadth(store, text, statuses=None):
    """How many chunks the words route matches at all. The document twin of
    match_breadth, and it means the same thing: a route that matched
    everything has ranked everything.

    `statuses` NARROWS IT TO THE SAME CORPUS THE CALLER COUNTED AS ELIGIBLE,
    and leaving it out was a defect rather than a default. Contest compares
    this number against `eligible`, which is offerable chunks only - while
    this counted every row in the index, RETIRED revisions included. A
    document with a long retained history therefore pushed breadth above
    eligible and the report said "the words route ranked the whole library"
    about a query that had selected one clause out of it. Found by a review
    2026-09-11. Two counts are only comparable over one corpus.
    """
    ensure_chunk_table(store)
    query = _fts_query(text)
    if not query:
        return 0
    if not statuses:
        row = store.execute(
            "SELECT COUNT(*) AS n FROM chunk_text WHERE chunk_text MATCH ?",
            (query,)).fetchone()
        return row["n"] if row else 0
    try:
        row = store.execute(
            "SELECT COUNT(*) AS n FROM chunk_text t "
            "JOIN documents d ON d.id = t.document_id "
            "WHERE chunk_text MATCH ? AND d.status IN (%s)"
            % ",".join("?" * len(statuses)),
            (query,) + tuple(statuses)).fetchone()
    except sqlite3.OperationalError as exc:
        # No `documents` table means nothing was ever ingested. Anything else
        # is a broken store and must not read as a breadth of zero.
        if "no such table" not in str(exc):
            raise
        return 0
    return row["n"] if row else 0


def match_breadth(store, text, keep=None):
    """How many fragments the words route matches AT ALL, not the top few.

    THE NUMBER THAT SHOWS A ROUTE HAS STOPPED BEING SELECTIVE. _fts_query
    joins the words with OR so that a missing word cannot empty the result -
    which is right for a lookup, and means a sentence made mostly of ordinary
    English matches most of the library. Measured 2026-09-11 at 360
    fragments: "what is the best food for a cat" matched 360 of 360, because
    "what", "is", "for" and "a" are in every fragment.

    A route that matched everything has ranked everything, and a rank out of
    everything is not evidence. Reported, never ranked on.

    IT COSTS ONE QUERY, NOT A SECOND SEARCH - and the filter below made it
    dearer, which is recorded rather than glossed. Measured 2026-09-11 at 360
    fragments: as a bare COUNT it was 0.35 ms against a 9.6 ms lookup (3.6%);
    fetching the matched ids to intersect them costs 0.83 ms against a 6.4 ms
    lookup, so 13% of a call. Counting in SQL with an `id IN (...)` list was
    measured at 0.86 ms - no cheaper - so the Python intersection stays,
    because it is also right when the index holds a row the fragment table no
    longer has. Worth measuring rather than assuming: A8 in NEEDS-CHECKING.md
    records a Heron tool call that sat for thirty minutes because nobody
    timed an import.

    `keep` IS THE CALLER'S ELIGIBLE SET, AND WITHOUT IT THE TWO NUMBERS WERE
    NOT COMPARABLE. Contest reads breadth against `eligible`, which is what
    heron_retrieve.eligible() left after status, Revit version, domain and
    kind were applied - while this counted matches across the WHOLE index. A
    release with 20 eligible fragments, a query matching one of them and 20
    fragments declared for another Revit version, and `breadth >= eligible`
    turned true: the report then said the words route had ranked the entire
    eligible library when it had selected one row out of it. Found by a
    review 2026-09-11. The filter is a Python walk rather than a WHERE, so
    the ids come back and the intersection is counted here.
    """
    ensure_tables(store)
    query = _fts_query(text)
    if not query:
        return 0
    if keep is None:
        row = store.execute(
            "SELECT COUNT(*) AS n FROM fragment_text WHERE fragment_text MATCH ?",
            (query,)).fetchone()
        return row["n"] if row else 0
    rows = store.execute(
        "SELECT id FROM fragment_text WHERE fragment_text MATCH ?",
        (query,)).fetchall()
    return len([r for r in rows if r["id"] in keep])


def live_keywords(store, text, limit=5):
    """keywords(), with every RETIRED card left out - what this route SHOWS.

    A DEPRECATED or ARCHIVED card is kept as a record, offered by no route
    (heron_retrieve.OFFERABLE) and claiming no phrase (index()). The ranked
    lookup filters it through its eligible set; the words-only command line
    below printed it as a candidate - a merged card's own words found it
    first, and the card it was merged into, the one that answers, came after
    it or not at all (2026-11-01). The status is the index row's, which
    refresh() copies from the card's file.

    THE WINDOW GROWS until `limit` live rows are found or the matches run out,
    as heron_retrieve's _until_filled does: taking `limit` and dropping the
    retired ones would show fewer candidates than were asked for while live
    matches sat just below.
    """
    size = max(int(limit or 0), 1)
    while True:
        found = keywords(store, text, size)
        live = [row for row in found
                if (row.get("status") or "").upper() not in RETIRED_FRAGMENTS]
        if len(live) >= limit or len(found) < size:
            return live[:limit]
        size *= 2


def ask(store, text, limit=5):
    """One question, one Answer, and it says which route produced it."""
    ensure_tables(store)

    fid, status = short_circuit(store, text)
    if fid:
        # ROW 127. The index is a cache; the fragment's own file is the
        # authority, and a PERMISSION may not be read from the cache alone.
        allowed, told = may_run_unasked(fid, status)
        return Answer("identity", fid, autorun=allowed, note=told)

    moved = merged_into(store, text)
    if moved:
        return Answer("identity", moved[2], note=merged_note(moved))

    fid, hits = recall(store, text)
    if fid:
        return Answer("cache", fid, note="seen %d time(s) before; a candidate, "
                                         "never a decision" % hits)

    found = live_keywords(store, text, limit)
    if not found:
        return Answer("nothing", note="no fragment matched these words")
    return Answer("keywords", found[0]["id"], candidates=found,
                  note="%d candidate(s) by keyword" % len(found))


def main(argv):
    # Rows 5b-2041 to 5b-2044: print safely on a cp1252 console.
    import heron_console
    heron_console.safe_streams()

    if not argv:
        print(__doc__.strip().splitlines()[0])
        print()
        print('  python brain/heron_search.py "select all ducts"')
        return 2

    # A FLAG THIS TOOL DOES NOT HAVE BECAME PART OF THE QUESTION. Every
    # argument is joined into the sentence that is asked, so
    # `heron_search.py "how thick is duct insulation" --top 5` printed
    # "Asked:  how thick is duct insulation --top 5" and answered it - a typo
    # searched for, and its miss reported as a measured result rather than as
    # a typo. That is heron_retrieve.main's recorded reason for refusing
    # unknown flags by name, one module along. REFUSED BEFORE THE STORE IS
    # OPENED, so a typo costs nothing. Row 5b-112.
    unknown = [word for word in argv if word.startswith("-")]
    if unknown:
        print("  not a flag this tool has: %s" % " ".join(unknown))
        print('  python brain/heron_search.py "select all ducts"')
        print("  this tool takes a question and no flags at all")
        return 2

    store = SCOPE.open_scope(SCOPE.GLOBAL)
    try:
        # FRAGMENT-ISSUES row 5b-249: the rows first, because the index reads
        # identity, status, capability, domain and risk from them. _Open,
        # heron_retrieve.py and heron_context.py do the same, and this entry
        # point opens the same store (second review on PR #353).
        SCOPE.refresh(store)
        # UNPACKED, because `index()` returns a PAIR now. It returned a bare
        # count until FRAGMENT-ISSUES row 136 taught it to skip, and this line
        # then handed a tuple to `%d` - so the advertised entry point at the
        # top of this file ended in TypeError on EVERY successful run. Found by
        # review on PR #198. A change to a return type is not finished until
        # its own command line has been run.
        n, unchanged = index(store)
        text = " ".join(argv)
        answer = ask(store, text)
        print("Asked:  %s" % text)
        print("Route:  %s" % answer.route)
        print("Found:  %s" % (answer.fragment_id or "nothing"))
        print("        %s" % answer.note)
        for c in answer.candidates:
            print("          %-14s %-28s %s" % (c["id"], c["capability"], c["status"]))
        print()
        print("%d fragment(s) indexed in the global scope%s."
              % (n if n else unchanged,
                 "" if n else " - unchanged, so nothing was rewritten"))
        return 0
    finally:
        store.close()


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
