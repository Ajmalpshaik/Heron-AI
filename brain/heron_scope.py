# Heron-Agent:  HERON-RAG-LIB-001
# Heron-Step:   8
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
One knowledge store per scope, as one file each - Golden Rule 5 made physical.

    python brain/heron_scope.py              what exists, and where
    python brain/heron_scope.py --rebuild    re-index every scope from disk
    python brain/heron_scope.py --move-project-store OLD --to-key "KEY"
                                             move a project store named the
                                             way it was before 2026-11-15,
                                             a backup first (PROPOSALS F14)

Step 8 of docs/27-build-order.md.

WHY FILES AND NOT TABLES
------------------------
In a server, a scope is a column and separation is a WHERE clause somebody can
forget. As one file per scope it is the filesystem, and forgetting is not
available. D-23 chose this on the install constraint - Heron installs per-user
with no administrator rights, so a store needing a service breaks on exactly
the locked-down machines Heron is for - and Golden Rule 5 asks for the
separation to be PHYSICAL.

This is a commercial requirement before it is a technical one (docs/10 s2):
Project A and Project B routinely belong to different clients, often under NDA.
Leakage between them is a contractual breach, not an inconvenience.

THE ONE THING THIS FILE IS FOR
------------------------------
**A cross-scope query must be impossible to WRITE, not merely absent.** Two
things make that true rather than aspirational:

  1. open() takes ONE scope. There is no parameter anywhere that accepts two,
     so there is no call to write.
  2. ATTACH is refused. SQLite's ATTACH DATABASE is the one mechanism that
     could reach a second file through a connection that legitimately holds
     one, so every statement is checked for it and refused by name. Without
     this, rule 1 is a convention with a loophole.

THE INDEX IS DERIVED, NEVER AUTHORITATIVE (docs/05 s7, Golden Rule 11)
----------------------------------------------------------------------
Fragments live as files. Everything in these databases is a copy, put there to
be searched. **Deleting every .db must be a safe recovery action** that costs a
rebuild and loses nothing - `--rebuild` is that action, and the tests prove it
by deleting the lot and rebuilding.
"""

import io
import os
import re
import sys
import json
import shutil
import hashlib
import pathlib
import sqlite3
import contextlib
import datetime
import threading
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_fragment as FRAG                                 # noqa: E402
import heron_local_tools as LOCAL                            # noqa: E402

# docs/10 section 1. PROJECT is the only one that is per-something; the rest are
# one apiece.
GLOBAL = "global"
COMPANY = "company"
PROJECT = "project"
USER = "user"
TEMPORARY = "temporary"
EXPERIMENTAL = "experimental"

SCOPES = (GLOBAL, COMPANY, PROJECT, USER, TEMPORARY, EXPERIMENTAL)

SCOPE_MEANING = {
    GLOBAL:       "general Heron knowledge, shared with everyone",
    COMPANY:      "company standards and approved knowledge",
    PROJECT:      "one project only - never shared sideways",
    USER:         "working preferences and personal patterns, shared with nobody",
    TEMPORARY:    "short-term task context, discarded",
    EXPERIMENTAL: "unproven knowledge, quarantined",
}

# THE SAME SIX, IN A MODELLER'S WORDS (R-89, Golden Rule 1). A person putting a
# document in is told where it goes without learning what a scope is - never
# `GLOBAL`, `COMPANY`, `PROJECT`. The first three phrases are the owner's own,
# 2026-09-11: "just for me", "for the whole company", "for this project only".
# The company one says where it is kept as well, because a store is a file on
# THIS PC and "for the whole company" must not read as "sent to the company".
IN_PLAIN_WORDS = {
    GLOBAL:       "for every project on this PC",
    COMPANY:      "for the whole company - on this PC, in Heron's company "
                  "knowledge",
    PROJECT:      "for this project only",
    USER:         "just for me",
    TEMPORARY:    "for this task only, then thrown away",
    EXPERIMENTAL: "kept apart to try out - not trusted yet",
}


def in_plain_words(scope, project=None):
    """Where knowledge goes, said the way a modeller would say it (R-89)."""
    said = IN_PLAIN_WORDS.get(scope)
    if said is None:
        raise ValueError("'%s' is not a knowledge scope. There are: %s"
                         % (scope, ", ".join(SCOPES)))
    if scope == PROJECT and project:
        said = "%s (%s)" % (said, project)
    return said


SCHEMA_VERSION = 1

# Any statement that could reach a second database file. Checked as words, so
# a fragment whose text happens to contain "detach" in prose is not caught.
FORBIDDEN = re.compile(r"\b(attach|detach)\b", re.IGNORECASE)


# A statement that writes - the only kind that waits for another writer. This
# store is not a WAL one, so a read goes on beside a write until it is saved.
_WRITES = re.compile(r"\s*(?:insert|replace|update|delete|begin\s+immediate)\b", re.IGNORECASE)

#: How long one program waits for another to finish writing, in all, and how
#: long before it says that it is waiting. The whole minute is kept: it is what
#: protects a write (tests/test_scope_store.py, two chats building together).
WAIT_FOR_A_WRITER_S = 60
SAY_AFTER_S = 3

#: What is being waited for, in the words a lookup says it with.
ANOTHER_WRITES = ("another Heron chat, or another program on this PC, was writing to what "
                  "Heron knows")

#: Who is told about a wait, a thread at a time: each tool call has its own.
_TELL = threading.local()


class _Listener(object):
    """Who is told, and how long this call has waited so far - ONE clock for the
    whole call, however many waits it met, so what is told only ever grows."""

    def __init__(self, say):
        self.say = say
        self.waited = 0.0


def tell_waits(say):
    """Hand every wait on this thread to `say(seconds so far, for what)` - None
    stops it. Returns what was there before, to put back.

    A lookup waited up to a minute and said nothing (issue #2181): 26 seconds
    of silence looks like Heron hanging, and the reason is one sentence."""
    before = getattr(_TELL, "to", None)
    _TELL.to = say if say is None or isinstance(say, _Listener) else _Listener(say)
    return before


def waited():
    """The seconds this call has waited in all, finished waits and not."""
    to = getattr(_TELL, "to", None)
    return to.waited if to is not None else 0.0


def _tell(seconds, why=ANOTHER_WRITES):
    """This wait has gone on for `seconds` - said on top of the ones before it."""
    to = getattr(_TELL, "to", None)
    if to is None:
        return
    try:
        to.say(to.waited + seconds, why)
    except Exception:                          # noqa: BLE001 - a note is never the answer
        pass


def _waited(seconds):
    to = getattr(_TELL, "to", None)
    if to is not None:
        to.waited += seconds


@contextlib.contextmanager
def held(lock, why):
    """`lock`, taken as `with lock` takes it, and the wait for it said."""
    began = time.monotonic()
    while not lock.acquire(timeout=SAY_AFTER_S):
        _tell(time.monotonic() - began, why)
    _waited(time.monotonic() - began)
    try:
        yield
    finally:
        lock.release()


class CrossScopeRefused(Exception):
    """Raised when a statement tries to reach beyond its own scope file."""


class SharedStoreRefused(Exception):
    """Raised by rebuild() when the SHARED store would have to be built from
    cards that are not main's - see builds_from(). Its text is a plain
    sentence saying why and what to do, written to be shown as it stands."""


def _no_second_file(action, *_):
    """SQLite's authorizer: ATTACH and DETACH are denied at the engine, so the
    raw connection cannot open a second scope's file either. Everything else
    is allowed - this is a wall in one place, not a policy."""
    if action in (sqlite3.SQLITE_ATTACH, sqlite3.SQLITE_DETACH):
        return sqlite3.SQLITE_DENY
    return sqlite3.SQLITE_OK


# The columns of a `fragments` row, in the order `row_of` fills them. ONE list,
# because `put_fragment` writes a row and `refresh` compares one, and two
# spellings of the same row are how a field gets written and never compared.
ROW_FIELDS = ("id", "capability", "semantic_identity", "kind", "status",
              "domain", "risk", "folder", "revit")


def row_of(frag):
    """The row this card puts in the store, as a tuple in ROW_FIELDS order."""
    return (frag.id,
            frag.data.get("capability", ""),
            frag.semantic_identity or "",
            frag.kind or "",
            frag.status or "",
            frag.data.get("domain", ""),
            frag.data.get("risk", ""),
            FRAG.repo_relative(frag.folder, getattr(frag, "root", None)),
            ",".join(frag.supported))


def knowledge_dir():
    """<home>\\knowledge - %USERPROFILE%\\.heron\\knowledge on Windows (D-135).

    DATA rather than DERIVED, and the distinction is HeronPaths' own: this is
    the user's knowledge, it roams with them, and a cache wipe must never take
    it. Until D-135 it was %APPDATA%\\Heron\\knowledge, which a Microsoft Store
    Claude keeps a private copy of and a Reset of that app deletes; the home
    is `heron_paths.data_home()`. ONLY A NAME: asking carries nothing. The MCP
    server and heron-ready carry the old folder in, once, before they open
    the store (`heron_paths.home()`), so a suite or a tool that only asks
    never starts a copy on somebody's PC.
    HERON_KNOWLEDGE overrides it - which the tests use, and which is also the
    only way to run this on a machine with no home at all, where a good deal
    of Heron gets written.
    """
    override = os.environ.get("HERON_KNOWLEDGE")
    if override:
        return override
    import heron_paths as PATHS
    home = PATHS.data_home()
    return os.path.join(home, "knowledge") if home else None


def scope_path(scope, project_key=None):
    """The one file this scope lives in."""
    if scope not in SCOPES:
        raise ValueError(
            "%r is not a knowledge scope. Known: %s" % (scope, ", ".join(SCOPES)))

    base = knowledge_dir()
    if base is None:
        raise ValueError(
            "No HERON_DATA, no Windows profile and no HERON_KNOWLEDGE, so there is nowhere to keep "
            "knowledge. Set HERON_KNOWLEDGE to a folder.")

    if scope != PROJECT:
        return os.path.join(base, "%s.db" % scope)

    if not project_key:
        # Never a default. A project store with no project named is how one
        # client's knowledge lands in another's file, and D-33 says Heron does
        # not assume an input - it asks, once.
        raise ValueError(
            "The project scope needs a project key and was given none. Heron "
            "does not guess which project this is: guessing wrong writes one "
            "client's knowledge into another's file, which is a contractual "
            "breach rather than a bug (docs/10 section 2). Ask, then pass it.")

    return os.path.join(base, "projects", "%s.db" % store_name(project_key))


# PROPOSALS F14, decided 2026-11-15 by the owner's delegation: each project key
# becomes a code of its own, and the stores already on disk are moved by plan,
# with a backup - never by a guess. store_name() is the code; left_behind() and
# move_project_store() are the plan.
CODE_MARK = "~"     # a character _safe_key() never writes
CODE_CHARS = 12     # hex characters of the SHA-256 of the exact key
SLUG_CHARS = 64     # the readable part, cut short so a path stays short


def store_name(project_key):
    """A project store's file name, without `.db` - one per EXACT key.

    UNTIL 2026-11-15 IT WAS _safe_key() ALONE, which turns every character
    outside [A-Za-z0-9._-] into a hyphen - so 'Tower B', 'Tower/B' and
    'Tower-B' were ONE file, and scope_path()'s own refusal calls one client's
    knowledge in another's file a contractual breach (PROPOSALS F14). Now it
    is

        <the key reduced by _safe_key(), at most SLUG_CHARS long>
        ~
        <the first CODE_CHARS hex characters of the SHA-256 of the key>

    THE SLUG IS FOR A PERSON opening the folder and decides nothing. THE CODE
    IS THE KEY'S OWN: the SHA-256 of its UTF-8, exactly as given - no case
    folded, nothing trimmed. Two keys share a store only if they reduce to
    the same slug AND agree in the first 48 bits of their SHA-256.

    THE SAME FILE IN EVERY PROCESS AND ON EVERY OS. The name is ASCII, so no
    file system spells it differently, and its code is lower-case hex, so a
    Windows or macOS folder, which folds case, cannot fold two keys' codes
    into one. `CON~...db` is not a Windows device name; `CON.db` was.

    `~` IS A CHARACTER _safe_key() NEVER WRITES, so no name of this kind can
    be a name of the old kind: a store written before 2026-11-15 is never
    opened as one written since, and left_behind() can say which is which.
    """
    exact = str(project_key)
    code = hashlib.sha256(exact.encode("utf-8", "surrogatepass")).hexdigest()
    return "%s%s%s" % (_safe_key(exact)[:SLUG_CHARS], CODE_MARK,
                       code[:CODE_CHARS])


def _safe_key(project_key):
    """A project key, reduced to something that can be a filename.

    The key itself is the model's own id, Document.CreationGUID, which the
    add-in sends as `creationGuid` and DocumentPin.project_key returns (D-113).
    It survives save, rename and move. It is NOT the file name: naming a store
    after a file means renaming the file loses the knowledge, and the
    stale-name trap in docs/25 section 2a is the same mistake at a different
    layer.

    IT WAS THE PROJECT INFORMATION UniqueId UNTIL 2026-10-06, and this said
    that id is created with the document. It is created with the TEMPLATE, so
    every model made from one template shared one store (FRAGMENT-ISSUES
    5b-324). What was kept under it is asked about, never used:
    heron_earlier.

    SINCE 2026-11-15 IT IS NOT A STORE'S NAME ON ITS OWN: store_name() adds a
    code of the exact key, because this reduction sends different keys to
    one name (PROPOSALS F14). It is still the whole name of the files kept
    BESIDE a store - .hvac.json, .fire.json, .loads, .sprinkler,
    .sprinkler-layout, .dashboard, .earlier.json - which were not moved by
    that change, and of the store the old naming made, which left_behind()
    looks for.
    """
    return re.sub(r"[^A-Za-z0-9._-]", "-", str(project_key))[:120]


def left_behind(project_key):
    """The store the naming before 2026-11-15 gave this key, while that file
    is still on disk - or None. Only a look: nothing is opened.

    NOT NECESSARILY THIS KEY'S. That naming sent every key that reduces
    alike to the one file, so it may hold this project's knowledge,
    another's, or both - and its meta row names only the last key that
    opened it. So it is never used, opened, moved or renamed here. It is
    named, and move_project_store() is how a person who knows whose it is
    moves it (PROPOSALS F14).
    """
    if not project_key:
        return None
    base = knowledge_dir()
    if base is None:
        return None
    old = os.path.join(base, "projects", "%s.db" % _safe_key(project_key))
    return old if os.path.isfile(old) else None


def left_behind_notice(project_key, old):
    """What a person is told about a store left_behind() found - a plain
    paragraph, shown as it stands."""
    return (
        "A project store named the way Heron named them before 2026-11-15 is "
        "still on disk: %s. That naming turned every character outside "
        "A-Z, a-z, 0-9, '.', '_' and '-' into a hyphen, so 'Tower B', "
        "'Tower/B' and 'Tower-B' all wrote to one file - and this one may "
        "hold another project's knowledge as well as, or instead of, this "
        "project's (%r). It was left exactly as it is and nothing in it is "
        "used here; this project's own store is %s. If that file is this "
        "project's, move it with no Heron chat open - a backup is taken "
        "first:\n"
        "  python brain/heron_scope.py --move-project-store \"%s\" "
        "--to-key \"%s\"\n"
        "(PROPOSALS F14.)"
        % (old, str(project_key), os.path.basename(
            scope_path(PROJECT, project_key)),
           os.path.basename(old)[:-len(".db")], project_key))


# Each old file is reported once per process: a store is opened on every
# lookup, and a paragraph on every one would stop being read.
_REPORTED = set()


# ---------------------------------------------------------------------------
# The store
# ---------------------------------------------------------------------------

class Store(object):
    """One scope. One file. One connection.

    There is deliberately no way to hold two of these open against one query.
    Reaching a second scope means opening a second Store and doing the joining
    in Python, where it is visible, deliberate and loggable - which is what
    docs/10 section 2 rule 4 asks for when it says a cross-project search is an
    explicit, logged opt-in whose results say which project each answer is from.
    """

    def __init__(self, scope, project_key=None):
        self.scope = scope
        self.project_key = project_key
        self.path = scope_path(scope, project_key)

        # A STORE THE OLD NAMING MADE IS NAMED, NEVER TAKEN (PROPOSALS F14).
        # Looked for before the connect below creates this key's own file, and
        # on every open after it, because the old file is unclaimed knowledge
        # for as long as it is there - not only on the day the new one is made.
        self.left_behind = (left_behind(project_key)
                            if scope == PROJECT else None)
        self.notice = None
        if self.left_behind:
            self.notice = left_behind_notice(project_key, self.left_behind)
            if self.left_behind not in _REPORTED:
                _REPORTED.add(self.left_behind)
                sys.stderr.write(self.notice + "\n")

        # MADE WITHOUT LOOKING FIRST (row 5b-1520). Two chats opening a project
        # store together on one knowledge folder both saw no `projects/`, and
        # the second makedirs raised FileExistsError - the look-then-make row
        # 5b-1508's review found in library_store().
        folder = os.path.dirname(self.path)
        if folder:
            os.makedirs(folder, exist_ok=True)

        # WAIT FOR ANOTHER CHAT'S BUILD, DO NOT GIVE UP ON IT. Two chats that
        # start together on a new PC both build this store, and the second one
        # waits for the first. SQLite's own wait is 5 seconds; on a busy PC a
        # build takes longer, and the second chat was told Heron could not
        # open what it knows (seen 2026-12-22, tests/test_scope_store.py).
        self.db = sqlite3.connect(self.path, timeout=WAIT_FOR_A_WRITER_S)
        self.db.row_factory = sqlite3.Row
        # THE WALL, under the sentence. execute() refuses ATTACH by name so a
        # person reads why; but `db` is public and the DDL sites use it
        # directly, so the engine refuses too - every route, every statement
        # (row 5b-108).
        self.db.set_authorizer(_no_second_file)
        # ANOTHER PROGRAM SAVING WHAT IT WROTE stops readers too, for as long as
        # that takes. Met here, by a read, so it is waited for out loud.
        try:
            self._waited_for("SELECT 1 FROM sqlite_master LIMIT 1").fetchone()
            self._create()
        except BaseException:
            self.db.close()
            raise

    # -- the guard ----------------------------------------------------------

    def execute(self, sql, args=()):
        """Every statement goes through here, and none of them may ATTACH.

        SQLite will happily open a second database file through a connection
        that legitimately holds one. That is the single loophole in "one file
        per scope", so it is closed by name rather than by hoping nobody
        writes it.
        """
        if FORBIDDEN.search(sql):
            raise CrossScopeRefused(
                "This statement would reach outside the %s scope, and no "
                "statement may: ATTACH is how one connection reads a second "
                "database file, which is exactly the cross-scope query Golden "
                "Rule 5 exists to make impossible. Open a second Store instead, "
                "where the crossing is visible and can be logged."
                % self.scope)
        if self.db.in_transaction or not _WRITES.match(sql):
            return self.db.execute(sql, args)
        return self._waited_for(sql, args)

    def _waited_for(self, sql, args=()):
        """The first statement another program can hold up, waited for out loud.

        In turns, because SQLite says nothing while it waits: a short one,
        then longer ones up to the same minute as ever, telling after each.
        A refusal that comes back at once is not a wait - another connection
        cannot finish until this one lets go - so it is not tried again."""
        began = time.monotonic()
        turn = SAY_AFTER_S
        try:
            while True:
                self.db.execute("PRAGMA busy_timeout = %d" % int(turn * 1000))
                asked = time.monotonic()
                try:
                    return self.db.execute(sql, args)
                except sqlite3.OperationalError as why:
                    if "locked" not in str(why):
                        raise
                    now = time.monotonic()
                    left = WAIT_FOR_A_WRITER_S - (now - began)
                    if now - asked < turn / 2.0:
                        raise
                    if left <= 0.05:
                        raise sqlite3.OperationalError(
                            "database is locked - another Heron chat, or another program on this "
                            "PC, was still writing to what Heron knows after %d seconds. Nothing "
                            "is wrong with the model: ask again in a minute" % round(now - began)) from why
                    _tell(now - began)
                    turn = min(5.0, left)
        finally:
            _waited(time.monotonic() - began)
            self.db.execute("PRAGMA busy_timeout = %d" % (WAIT_FOR_A_WRITER_S * 1000))

    def _create(self):
        # The store carries a COPY of what the files say, so it can be searched.
        # It is never the only copy of anything - see this module's header.
        self.db.executescript("""
            CREATE TABLE IF NOT EXISTS meta (
                key   TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS fragments (
                id                TEXT PRIMARY KEY,
                capability        TEXT NOT NULL,
                semantic_identity TEXT NOT NULL,
                kind              TEXT NOT NULL,
                status            TEXT NOT NULL,
                domain            TEXT NOT NULL,
                risk              TEXT NOT NULL,
                folder            TEXT NOT NULL,
                revit             TEXT NOT NULL
            );
        """)
        # WRITTEN ONLY WHEN A VALUE DIFFERS - FRAGMENT-ISSUES row 116. These
        # three rows were INSERT OR REPLACEd and committed on EVERY open, so
        # every lookup was a write that changed no row and still moved the
        # file: measured 2026-10-17, a sweep on a store only it could reach
        # left every table equal and the md5 different, run after run - which
        # is what check-risk-crossings.py printed as "the store changed while
        # this ran". A read now leaves the file byte for byte as it was.
        wanted = [("scope", self.scope), ("schema", str(SCHEMA_VERSION))]
        if self.project_key:
            wanted.append(("project", str(self.project_key)))
        held = dict((row["key"], row["value"]) for row in
                    self.db.execute("SELECT key, value FROM meta").fetchall())
        for key, value in wanted:
            if held.get(key) != value:
                self.db.execute(
                    "INSERT OR REPLACE INTO meta (key, value) VALUES (?, ?)",
                    (key, value))
        self.db.commit()

    # -- contents -----------------------------------------------------------

    def put_fragment(self, frag):
        self.put_row(frag)
        self.db.commit()

    def put_row(self, frag):
        """put_fragment WITHOUT the commit, for a caller whose transaction
        commits the row together with what it records about the row -
        `refresh()`, where committing each on its own is a race (review of
        PR #353)."""
        self.execute(
            "INSERT OR REPLACE INTO fragments (%s) VALUES (?,?,?,?,?,?,?,?,?)"
            % ", ".join(ROW_FIELDS),
            row_of(frag))

    def fragments(self):
        return [dict(r) for r in self.execute(
            "SELECT * FROM fragments ORDER BY id").fetchall()]

    def count(self):
        return self.execute("SELECT COUNT(*) AS n FROM fragments").fetchone()["n"]

    def close(self):
        self.db.close()

    def __repr__(self):
        return "<Store %s %s>" % (self.scope, self.path)


def open_scope(scope, project_key=None):
    """The ONLY way in. One scope, never a list - there is no signature here
    that a cross-scope query could be written against."""
    return Store(scope, project_key)

# ---------------------------------------------------------------------------
# Resolving the scope - before retrieval, never by inference
# ---------------------------------------------------------------------------

def resolve(document=None, wanted=PROJECT):
    """Which scope, and which project. Returns (scope, project_key).

    docs/10 section 2 rule 2: the scope is resolved BEFORE retrieval, from the
    active Revit document, and is NEVER inferred by a model. So this takes
    facts and returns an answer or an error - it never picks a likely one.

    `document` is what the bridge reports about the open model, and the only
    field that matters here is its stable key. The document's NAME is
    deliberately not used: two models are routinely both called Project1 - it
    has already happened here - and naming a store after a file means renaming
    the file loses the knowledge.
    """
    if wanted not in SCOPES:
        raise ValueError("%r is not a knowledge scope" % wanted)

    if wanted != PROJECT:
        return wanted, None

    key = (document or {}).get("project_key")
    if not key:
        raise ValueError(
            "Project knowledge was asked for and no project is identified. "
            "Heron does not guess this and there is no default: the wrong "
            "guess writes one client's knowledge into another's store. Ask "
            "which model this is, once (D-33), then pass its key.")

    label = (document or {}).get("project_name")
    if label:
        remember_label(key, label)
    return PROJECT, key


# The label index. The KEY is identity; the label is only so a human opening
# the folder can tell which file is which. Exactly the split Step 7 made for
# fragments - an id that never changes, and a name that may.
def _labels_path():
    base = knowledge_dir()
    return os.path.join(base, "projects", "labels.json") if base else None


def remember_label(project_key, label):
    path = _labels_path()
    if not path:
        return
    os.makedirs(os.path.dirname(path), exist_ok=True)      # row 5b-1520, as above
    known = read_labels()
    # By the store's own name, which existing() reads back - so two keys that
    # reduce alike no longer overwrite each other's label either (F14).
    known[store_name(project_key)] = label
    io.open(path, "w", encoding="utf-8").write(
        json.dumps(known, indent=2, sort_keys=True))


def read_labels():
    path = _labels_path()
    if not path or not os.path.exists(path):
        return {}
    try:
        return json.loads(io.open(path, encoding="utf-8").read())
    except ValueError:
        # A corrupt label file loses nothing that matters - the keys are still
        # the filenames. Never let it stop Heron starting.
        return {}


# ---------------------------------------------------------------------------
# Rebuild - the proof that the index is derived
# ---------------------------------------------------------------------------

def rebuild(scope=GLOBAL, project_key=None, root=None):
    """Re-index every fragment on disk into one scope. Returns how many.

    Heron's own fragments are GLOBAL knowledge - they ship with it and belong
    to everyone. A project's own fragments would be rebuilt from that project's
    folder into its own store by the same function.

    WHICH CARDS is builds_from()'s answer for this store's own file, asked as
    the checkout `root` (this one by default): a private store's are this
    checkout's, and the SHARED store's are always the main checkout's, from
    whichever chat or worktree asks - rows 5b-404 and 136, the owner's
    "Always build from main" of 2026-10-21. Where main's cards are not on
    disk anywhere it writes nothing and raises SharedStoreRefused, saying why.
    """
    path = scope_path(scope, project_key)
    source = builds_from(path, root)
    if source is None:
        raise SharedStoreRefused(refused_because(root))
    cards, checkout = source
    # THE CARDS ARE MARKED BEFORE THEY ARE READ, so a card saved while this
    # runs carries a newer mark than the one recorded and `refresh` looks at
    # it again, rather than trusting a row read from the older bytes.
    marks = cards_on_disk(cards)
    raws = dict((name, _card(cards, name)) for name in marks)
    # Read AS THEIR CHECKOUT READS THEM, so a PROVEN card from the main
    # checkout keeps the proof fingerprint main takes (refreshes_from()).
    found, problems = FRAG.load_all(cards, checkout=checkout)
    good, rows_from = [], {}
    for frag in found.values():
        if not FRAG.validate(frag):
            good.append(frag)
            raw = raws.get(os.path.basename(frag.folder))
            if raw is not None:
                rows_from[os.path.basename(frag.folder)] = _digest(raw)
    # ALL OF IT OR NONE OF IT, as `refresh` writes. Each row was committed on
    # its own, and the first commit took the DELETE with it - so a rebuild that
    # stopped half-way, a PC switched off or a full disk, left a store holding
    # the first few cards. A lookup rebuilds only an EMPTY store, so in a
    # private one the rest stayed unknown. The cards are read and checked
    # above, holding no lock; every other chat keeps reading the old rows
    # until the new ones are whole.
    store = open_scope(scope, project_key)
    try:
        store.execute("BEGIN IMMEDIATE")
        try:
            store.execute("DELETE FROM fragments")
            for frag in good:
                store.put_row(frag)
            _record(store, _key(cards), marks, rows_from)
            store.db.commit()
        except BaseException:
            store.db.rollback()
            raise
        return store.count(), problems
    finally:
        store.close()


# ---------------------------------------------------------------------------
# Refresh - a card changed on disk reaches the store without a rebuild
# ---------------------------------------------------------------------------
#
# FRAGMENT-ISSUES row 5b-249. The search reads a card's purpose and utterances
# from the FILE on every open, but its semantic identity, status, capability,
# domain and risk from the store's ROW - and only `rebuild()` wrote rows, which
# `heron_brain._Open` calls only for an empty store. So a merged change to a
# card's identity was searched under the OLD identity beside the NEW purpose,
# for as long as nobody rebuilt: on 2026-09-28 PR #351 renamed FRG-VIEW-110 and
# "color hvac zones in this plan" still answered CREATE_HVAC_ZONE after the
# merge, until one row was put back by hand.
#
# WHAT IT DOES: rewrites the row of a card whose fragment.yaml is not the one
# the row was made from, when the row differs. Two records keep that cheap
# enough to run on every lookup. Per card folder, the stat marks of the cards
# last looked at - a stat walk costs milliseconds, and a card whose mark has
# not moved is not even opened. Per store, a digest of the bytes each row was
# made from - so a reader with no marks of its own reads bytes rather than
# parsing every card (seconds) to find they already match.
#
# WHAT IT NEVER DOES, AND WHY. It never rewrites a row that was made from the
# bytes on disk now, and in a PRIVATE store it never ADDS a row and never
# REMOVES one - that is what `rebuild()` is for. Each of those is somebody
# else's write it would undo: a suite that plants a DRAFT row in a throwaway
# store, or a session proving an unmerged card with the one row it put into
# the shared store and will take out again.
#
# THE SHARED STORE GAINS AND LOSES WHAT MAIN GAINS AND LOSES - row 5b-406.
# Until 2026-10-10 a merged NEW card needed `--rebuild` by hand on every PC,
# and the owner's store sat at 480 rows beside 481 cards with LIST_MATERIALS
# unreachable. `_library_moves()` below says which cards and rows part
# company, by folder name; only the shared store does anything with it, and
# only from a main checkout on branch main. `drift()` below still REPORTS
# where the store and the asking checkout's cards part company (row 5b-233):
# a worktree's own cards, a private store, a card that will not validate.
#
# AND THE SHARED STORE FOLLOWS THE MAIN CHECKOUT - row 131's race, and the
# reason for `refreshes_from()` below. Since 2026-10-21 everything that
# writes the store follows it, rebuild and both indexes too, through
# `builds_from()` (rows 136 and 5b-404).

CARDS_SEEN = "cards_seen:"      # + the card folder the marks describe
ROWS_FROM = "rows_from"

# BUMP THIS WHENEVER row_of() DERIVES A ROW DIFFERENTLY. The records above say
# "this row was made from these bytes", and without the version a code-only
# change to how a row is made would match every record the old code wrote and
# never reach a row - heron_search.INDEX_FORMAT's reason, one table over.
# Found by review on PR #353.
ROW_FORMAT = 1


def cards_on_disk(folder=None):
    """Each card's fragment.yaml as [mtime_ns, size], by folder name.

    A stat walk - no file is opened. Everything a row holds comes from
    fragment.yaml, so nothing else can change a row. A git checkout rewrites
    the files it changes and leaves the rest alone, which is exactly the set
    worth reading again.

    WHAT IT CANNOT SEE: a card replaced by different bytes of the same length
    with its old mtime kept - a copy that preserves timestamps, on top of a
    file of exactly the same size. git never does that; `--rebuild` is the
    answer when something else has. The alternative is reading every card on
    every lookup, and `heron_search.disk_status` makes the same trade.
    """
    folder = folder or FRAG.FRAGMENTS_DIR
    marks = {}
    if not os.path.isdir(folder):
        return marks
    # D-248: a local tool in use is marked from its local copy, and a new one
    # is walked beside the checkout's cards (heron_local_tools).
    for name in LOCAL.card_names(folder):
        mark = _mark(folder, name)
        if mark is not None:
            marks[name] = mark
    return marks


def _mark(folder, name):
    """One card's [mtime_ns, size], or None when it has no fragment.yaml."""
    try:
        stat = os.stat(os.path.join(LOCAL.card_folder(folder, name), "fragment.yaml"))
    except OSError:
        return None
    return [stat.st_mtime_ns, stat.st_size]


def _same_folder(a, b):
    """The same folder, however it is spelt - a junction or a symbolic link
    included, which is how a HERON_KNOWLEDGE naming the shared folder by
    another path would otherwise pass for private. Found by review on #353."""
    return os.path.normcase(os.path.realpath(a)) == \
        os.path.normcase(os.path.realpath(b))


def _key(folder):
    """The marks' key for one card folder, written one way on every OS."""
    return CARDS_SEEN + os.path.normcase(os.path.abspath(folder)).replace(
        os.sep, "/")


def _card(folder, name):
    """A card's fragment.yaml as bytes, or None when there is none to read."""
    try:
        with open(os.path.join(LOCAL.card_folder(folder, name), "fragment.yaml"),
                  "rb") as handle:
            return handle.read()
    except (IOError, OSError):
        return None


def _digest(raw):
    digest = hashlib.blake2b(digest_size=12)
    digest.update(("rows/%d/" % ROW_FORMAT).encode("utf-8"))
    digest.update(raw)
    return digest.hexdigest()


def _meta(store, key):
    """What `_record` kept under `key`, or None when there is none to trust.

    None - not {} - for a store written before this existed, or by another
    ROW_FORMAT: an absent record is not a clean one (D-52), so every card is
    looked at once.
    """
    row = store.execute(
        "SELECT value FROM meta WHERE key = ?", (key,)).fetchone()
    if row is None:
        return None
    try:
        value = json.loads(row["value"])
    except ValueError:
        return None
    if not isinstance(value, dict) or value.get("format") != ROW_FORMAT:
        return None
    kept = value.get("kept")
    return kept if isinstance(kept, dict) else None


def _record(store, key, marks, rows_from):
    """The marks last looked at, and which bytes each row came from.

    NOT COMMITTED HERE. The caller commits, so these records land in the same
    transaction as the rows they describe, or not at all.
    """
    for name, kept in ((key, marks), (ROWS_FROM, rows_from)):
        store.execute(
            "INSERT OR REPLACE INTO meta (key, value) VALUES (?, ?)",
            (name, json.dumps({"format": ROW_FORMAT, "kept": kept},
                              sort_keys=True)))
    # A worktree's marks outlive the worktree. They go when its folder does,
    # or the store would keep one record for every chat there ever was.
    for row in store.execute("SELECT key FROM meta WHERE key LIKE ?",
                             (CARDS_SEEN + "%",)).fetchall():
        if not os.path.isdir(row["key"][len(CARDS_SEEN):]):
            store.execute("DELETE FROM meta WHERE key = ?", (row["key"],))


def shared_dir():
    """The one knowledge folder every checkout on this machine reads, or None.

    knowledge under the home - `knowledge_dir()` with HERON_KNOWLEDGE left
    out, because a folder somebody pointed HERON_KNOWLEDGE at is theirs. Only
    a name: `data_home()`, which carries nothing, so asking which folder is
    shared never fills one.
    """
    import heron_paths as PATHS
    home = PATHS.data_home()
    return os.path.join(home, "knowledge") if home else None


# ---------------------------------------------------------------------------
# A developer's PC - an INSTALLED Heron steps aside for the developer's checkout
# ---------------------------------------------------------------------------
#
# D-167, AMENDED 2026-11-16 ON THE OWNER'S WORD: *"for me only it will from the
# project"*, then *"Yes, build it"*. The Setup puts an installed Heron - no .git
# at all - beside a developer's own checkout on the same PC, and an installed
# Heron counted itself the main checkout: on 2026-11-16 at 10:31 its Python side
# rebuilt the shared store from the program folder's cards (NEEDS-CHECKING OA2),
# and every chat on the PC read them. On a modeller's PC that is right - the
# installed Heron IS their Heron. On a developer's it is a second writer.
#
# THE NOTE. Every chat started from a git checkout leaves one line in Heron's
# data home naming that PC's main checkout - record_developer_checkout(). A
# modeller's PC never has a checkout, so never has the note. Where the note
# names a checkout that is still there, an installed Heron treats it exactly as
# a worktree treats its main checkout (main_checkout() below): the shared store
# follows that checkout's cards, built only while it is on main, and nothing is
# written from the installed folder's cards.

DEVELOPER_NOTE = "developer-checkout.json"


def developer_note_path():
    """Where the note is - Heron's data home - or None on a machine with none."""
    import heron_paths as PATHS
    home = PATHS.data_home()
    return os.path.join(home, DEVELOPER_NOTE) if home else None


def _is_checkout(folder):
    """A Heron git checkout: `.git` a FOLDER - never a worktree's file - with
    the card library in it."""
    return bool(folder) and os.path.isdir(os.path.join(folder, ".git")) \
        and os.path.isdir(os.path.join(folder, "brain", "fragments"))


def developer_checkout():
    """The developer checkout the note names, or None.

    None when there is no note, it does not read as one, or the folder it
    names is no longer a Heron git checkout - a moved or deleted folder is
    not followed, it is forgotten.
    """
    path = developer_note_path()
    if not path:
        return None
    try:
        with io.open(path, encoding="utf-8") as handle:
            note = json.loads(handle.read())
    except (IOError, OSError, ValueError):
        return None
    folder = note.get("checkout") if isinstance(note, dict) else None
    if not isinstance(folder, str) or not _is_checkout(folder):
        return None
    return folder


def steps_aside_for(root=None):
    """The developer checkout an INSTALLED Heron at `root` steps aside for, or
    None. Only a Heron with no `.git` at all steps aside - a checkout or a
    worktree is the developer's own work - and only for a checkout that is not
    itself."""
    root = root or ROOT
    if os.path.exists(os.path.join(root, ".git")):
        return None
    developer = developer_checkout()
    if developer is None or _same_folder(developer, root):
        return None
    return developer


def record_developer_checkout(root=None):
    """Leave the note naming this PC's main checkout. Returns that folder, or
    None when `root` is not a git checkout (an installed Heron never writes it)
    or there is nowhere to write. Rewritten only when it names another folder.
    Never raises: a chat must not stop because this note was not written."""
    root = root or ROOT
    try:
        if not os.path.exists(os.path.join(root, ".git")):
            return None
        main = main_checkout(root)
        if not _is_checkout(main):
            return None
        path = developer_note_path()
        if not path:
            return None
        current = developer_checkout()
        if current is not None and _same_folder(current, main):
            return main
        os.makedirs(os.path.dirname(path), exist_ok=True)  # row 5b-1520's shape
        temporary = path + ".writing"
        with io.open(temporary, "w", encoding="utf-8") as handle:
            handle.write(json.dumps({"checkout": os.path.abspath(main)}, indent=2))
        os.replace(temporary, path)
        return main
    except (IOError, OSError, ValueError):
        return None


def main_checkout(root=None):
    """The checkout a linked worktree was added from, or None.

    Git writes `.git` as a FILE in a linked worktree - one line naming its
    folder under the main repository's .git - and as a FOLDER in the checkout
    it was cloned into. That folder's `commondir` leads back to the main .git,
    whose parent is the main checkout. `root` itself when it is not a linked
    worktree: the main checkout, or an installed Heron with no .git at all -
    unless this PC's note names a developer checkout, which the installed
    Heron then follows as a worktree follows its main (steps_aside_for()).
    None when the pointers lead nowhere - a moved repository, a bare one.
    """
    root = root or ROOT
    pointer = os.path.join(root, ".git")
    if not os.path.exists(pointer):
        return steps_aside_for(root) or root
    if not os.path.isfile(pointer):
        return root
    try:
        line = io.open(pointer, encoding="utf-8").read().strip()
        if not line.startswith("gitdir:"):
            return None
        gitdir = os.path.join(root, line.split(":", 1)[1].strip())
        common = io.open(os.path.join(gitdir, "commondir"),
                         encoding="utf-8").read().strip()
    except (IOError, OSError):
        return None
    common = os.path.normpath(os.path.join(gitdir, common))
    if os.path.basename(common) != ".git":
        return None
    main = os.path.dirname(common)
    return main if os.path.isdir(os.path.join(main, "brain", "fragments")) \
        else None


def refreshes_from(root=None):
    """Where the rows of the store `knowledge_dir()` names are refreshed from.

    Returns (cards, checkout), or None for "nowhere":
      (this checkout's cards, None)   a PRIVATE store - HERON_KNOWLEDGE points
                                      somewhere of its own: a suite, a CI job,
                                      a session measuring on a scratch store.
      (main's cards, main)            the SHARED store, asked from anywhere.
      None                            the shared store, from a worktree whose
                                      main checkout cannot be found.

    FRAGMENT-ISSUES row 131: the shared store is ONE file every checkout on
    the machine reads, and a chat started in a worktree runs its own copy of
    the server - five were running on the owner's PC when this was written. A
    worktree's cards are that session's UNMERGED work, or a library older than
    main, and refreshing from them would push either into every other chat's
    answers. So the shared store follows the MAIN checkout, which a merge
    fast-forwards, and every chat reads the main checkout's cards to do it -
    a chat opened before a merge brings the row level as surely as one opened
    after. (The first version compared the asking checkout's own card with
    main's and refreshed only when they matched, which left exactly those
    older chats unable to; found by review on PR #353.)

    The main checkout's cards are read AS the main checkout reads them -
    `FRAG.load(folder, root=main)` - because a PROVEN card's proof
    fingerprint is taken over paths relative to the checkout, and read from
    here with this checkout's paths it would fail its own validation.
    """
    base = knowledge_dir()
    shared = shared_dir()
    if not base or not shared or not _same_folder(base, shared):
        return FRAG.FRAGMENTS_DIR, None
    main = main_checkout(root)
    if main is None:
        return None
    if _same_folder(main, FRAG.ROOT):
        return FRAG.FRAGMENTS_DIR, None
    return os.path.join(main, "brain", "fragments"), main


def on_main_branch(root=None):
    """True when `root` is a checkout of branch main, or has no git at all.

    Read from .git/HEAD rather than by running git - the server asks this at
    start-up, and a process per question is what start-up is short of. A
    linked worktree has a .git FILE, and is never the main checkout. Moved
    here from heron_brain on 2026-10-09 so that `rebuild_refusal()` below,
    which the lookup and the store checkers both ask, can read it - and
    `refresh()` asks it on every lookup into the shared store (row 5b-406).
    """
    root = root or ROOT
    dot_git = os.path.join(root, ".git")
    if not os.path.exists(dot_git):
        return True
    if not os.path.isdir(dot_git):
        return False
    try:
        with io.open(os.path.join(dot_git, "HEAD"), encoding="utf-8") as handle:
            head = handle.read().strip()
    except (IOError, OSError):
        return False
    return head == "ref: refs/heads/main"


def rebuild_refusal(root=None):
    """None when the store `knowledge_dir()` names may be rebuilt from this
    checkout - or prepared before anybody asks - and otherwise why not, as a
    phrase to follow "it is rebuilt only from the main checkout on branch
    main - ".

    ONE RULE, ASKED FROM TWO SIDES (row 5b-233). The lookup asked it to decide
    whether to warm the store at start-up and whether to advise a rebuild
    (heron_brain._store_warm_allowed). The store checkers asked a narrower one
    of their own - tools/check-routing.py's store_for_this_tree(), which
    tools/check-intrusion.py, score-routing.py and the measure-* tools call -
    and it let the MAIN FOLDER on a feature branch rebuild the shared store,
    because refreshes_from() names the main checkout there whatever its
    branch. That branch's cards then reached every chat's answers, which is
    the rebuild this exists to stop. Both sides call this now.

    The order is the test's own. refreshes_from() is asked FIRST, because it
    is the authority on whose cards the store follows and the suites plant it
    (tests/test_check_routing.py section 6): a store it names as the shared
    one, asked from somewhere that is not the main checkout, is refused
    however its folder is spelt. Then a private store - HERON_KNOWLEDGE
    pointing somewhere of its own, which is every suite and CI - is always
    allowed, on any branch. Only the shared store, from the main checkout,
    reads the branch.
    """
    base = knowledge_dir()
    if not base:
        return ("there is no knowledge folder here at all - no HERON_DATA, no "
                "Windows profile and no HERON_KNOWLEDGE")
    source = refreshes_from(root)
    if source is None:
        return "this is a worktree whose main checkout cannot be found"
    if source[1] is not None:
        return "this is not the main checkout (%s is)" % source[1]
    shared = shared_dir()
    if not shared or not _same_folder(base, shared):
        return None                       # a private store: nobody else reads it
    if not on_main_branch(root or FRAG.ROOT):
        return ("this is the main checkout, but on a branch that is not main - "
                "its cards may be unmerged")
    newer = newer_plugin_version(root)
    if newer is not None:
        return ("this is an older version of the Heron plugin - the newest one "
                "installed, %s, keeps the store every chat reads"
                % os.path.basename(newer))
    return None


# ---------------------------------------------------------------------------
# Whose cards a store is built from - ONE rule, by the store's own path
# ---------------------------------------------------------------------------
#
# ROWS 136 (the half left open) AND 5b-404, the owner's decision of
# 2026-10-21: "Always build from main". Every Code-tab chat runs Heron's
# server from its own folder, and refresh() already followed the main
# checkout for the shared store's ROWS (row 131). Everything else that
# writes the store did not: the search index and the vectors were made from
# the asking checkout's cards on every lookup whose cards differed from the
# last writer's (row 136), and the first open of an EMPTY shared store, and
# `--rebuild`, filled every row from the asking checkout (row 5b-404). So a
# worktree's unmerged words became every chat's answers. Now each of them -
# rebuild(), refresh(), heron_search.index(), heron_embed.index(),
# heron_brain._Open and this file's command line - asks builds_from(), and
# a private store is told its own checkout's cards, as before.

#: "Ask builds_from() for this store" - the default of the `source` that
#: heron_search.index() and heron_embed.index() take, because None there
#: already means "write nothing".
ASK = object()


def is_shared(path=None):
    """True when the store at `path` is one every checkout on this machine
    reads: its file is IN the shared knowledge folder, or in that folder's
    projects/ - where scope_path() puts the stores every chat opens. `path`
    is a store's own file (Store.path); None asks about the folder
    knowledge_dir() names, as refreshes_from() does.

    BY THE STORE'S OWN PATH, because that is what every chat shares - not by
    whichever variable was set when the question was asked. A store opened
    from a folder HERON_KNOWLEDGE names elsewhere is private, and keeps this
    checkout's cards: every suite, every CI job, every scratch measurement -
    and a folder of its own made INSIDE the shared one, which no other chat
    opens (review on PR #717: "anything under the shared folder" called it
    shared, refused it from a worktree, and check-routing's guard, which
    compares the folder itself, let the same rebuild through).
    """
    shared = shared_dir()
    if not shared:
        return False
    if path is None:
        base = knowledge_dir()
        return bool(base) and _same_folder(base, shared)
    folder = os.path.dirname(os.path.abspath(path))
    if _same_folder(folder, shared):
        return True
    return (os.path.basename(folder) == "projects"
            and _same_folder(os.path.dirname(folder), shared))


def builds_from(path=None, root=None):
    """(cards, checkout) the store at `path` is built, indexed and refreshed
    from - or None: WRITE NOTHING.

      (this checkout's cards, None)   a PRIVATE store (is_shared()).
      (main's cards, main)            the SHARED store, asked from a linked
                                      worktree whose main checkout is on main.
      (this checkout's cards, None)   the SHARED store, asked from the main
                                      checkout on main, or an installed Heron
                                      on a PC with no developer note - one
                                      that has it follows the checkout it
                                      names, as a worktree does (main's cards,
                                      main), D-167 amended 2026-11-16.
      None                            the SHARED store, when main's cards are
                                      not on disk anywhere: a worktree whose
                                      main checkout cannot be found, or a main
                                      checkout on a branch that is not main -
                                      asked from it or from a worktree.
      None                            the SHARED store, asked from an OLDER
                                      version of the Heron plugin while a newer
                                      one is installed beside it (row 5b-2082,
                                      D-223): the newest version's cards win,
                                      and an older chat reads, never writes.

    `root` is the asking checkout, this one by default. The cards come from
    refreshes_from(), which the suites plant; the branch is on_main_branch()'s
    answer for the checkout those cards are in.

    WHY NONE RATHER THAN THE NEAREST CARDS. A main checkout on a feature
    branch holds that branch's cards, and a worktree's are its session's
    unmerged work or a library older than main: building from either is the
    leak this exists to stop (row 5b-233). The store is left as it stands,
    which every chat already reads, until main's cards are back on disk.
    """
    if not is_shared(path):
        return FRAG.FRAGMENTS_DIR, None
    source = refreshes_from(root)
    if source is None:
        return None
    if not on_main_branch(source[1] or FRAG.ROOT):
        return None
    if newer_plugin_version(source[1] or root) is not None:
        return None
    return source


# ---------------------------------------------------------------------------
# Two versions of the Heron plugin at once - the newest one's cards win
# ---------------------------------------------------------------------------
#
# ROW 5b-2082, the owner's decision of 2026-12-03 (D-223, issue #1504):
# Claude Code installs each version of the Heron plugin into a folder of its
# own, named for the version, beside the others, and a chat opened before an
# update keeps the older version's server. Neither folder has a .git, so each
# server counted itself the installed Heron and refreshed the ONE shared store,
# and its search index, from its own cards - back and forth. The newest
# installed version's cards win, the rule Revit's panel already keeps for the
# saved-command runner (row 5b-2083, HeronCommandStore.NewestPluginVersion):
# an older chat still open reads the store and never writes it.

_VERSION_NAME = re.compile(r"^[0-9]+(\.[0-9]+){1,3}$")


def _version_key(name):
    """A folder name read as a version, comparable - or None. Read the way
    .NET's Version.TryParse reads it on the Revit side, two to four numbers,
    a part left out counting below 0, so both sides pick the same folder."""
    if not _VERSION_NAME.match(name or ""):
        return None
    parts = [int(part) for part in name.split(".")]
    return tuple(parts + [-1] * (4 - len(parts)))


def newer_plugin_version(root=None):
    """The newest installed version of the Heron plugin, when `root` is an
    OLDER version of it - or None: `root` is the newest, or no plugin version
    at all (a checkout, Setup's folder, a private store's suite).

    A folder beside `root` counts only when heron_commands.plugin_versions_folder
    says it is one - its own .claude-plugin/plugin.json names the version its
    folder is named for - and it carries its cards, so a half-written or foreign
    folder never takes the store. Never raises."""
    root = os.path.normpath(os.path.abspath(root or ROOT))
    try:
        import heron_commands
        versions = heron_commands.plugin_versions_folder(root)
        if versions is None:
            return None
        mine = _version_key(os.path.basename(root))
        best, best_key = None, mine
        for name in os.listdir(versions):
            key = _version_key(name)
            if key is None or best_key is None or key <= best_key:
                continue
            folder = os.path.join(versions, name)
            if (heron_commands.plugin_versions_folder(folder) is None
                    or not os.path.isdir(os.path.join(folder, "brain", "fragments"))):
                continue
            best, best_key = folder, key
        return best
    except (OSError, ImportError):
        return None


def refused_because(root=None):
    """Why the shared store is not built from here, as plain sentences - the
    text of SharedStoreRefused, shown to the person as it stands."""
    newer = newer_plugin_version(root)
    if newer is not None:
        return ("The shared knowledge store - the one every chat on this PC "
                "reads - follows the newest installed version of the Heron "
                "plugin, %s, and this chat runs an older one, %s. Nothing was "
                "written; this chat still reads the store. Open a new chat to "
                "run the newest version."
                % (os.path.basename(newer),
                   os.path.basename(os.path.normpath(os.path.abspath(root or ROOT)))))
    if refreshes_from(root) is None:
        why = "this is a worktree whose main checkout cannot be found"
        fix = "Open this chat from the main checkout"
    else:
        why = ("the main checkout is on a branch that is not main, so main's "
               "cards are not on disk anywhere")
        fix = "Switch the main checkout back to main and ask again"
    return ("The shared knowledge store - the one every chat on this PC "
            "reads - is built only from the main checkout's cards on branch "
            "main, and %s. Nothing was written. %s, or set HERON_KNOWLEDGE "
            "to a folder of your own for a private store." % (why, fix))


def _folder_name(folder):
    """A row's card folder, as the name its card has on disk. The row writes
    it against its checkout's root, with that system's separator - so only
    the last part is compared."""
    return (folder or "").replace("\\", "/").rstrip("/").rsplit("/", 1)[-1]


def _library_moves(store, cards, checkout, marks):
    """(missing, doomed): what `refresh()` adds to and takes from the store.

    `missing` - the card folders in `marks` that no row names. `doomed` -
    {folder name: [ids]} for the rows whose card folder has gone from `cards`
    altogether. Both empty unless every one of these holds, because each is a
    write somebody else would lose:

      THE SHARED STORE. A private one is a suite's, a CI job's or a
      measurement's, built with exactly the rows it wants.
      A MAIN CHECKOUT ON BRANCH MAIN, or an installed Heron. On a feature
      branch the main folder's cards are unmerged (row 5b-233), and a
      worktree's never reach here at all (`refreshes_from`, row 131).
      A LIBRARY THAT HOLDS A CARD. One that arrived empty is not one that
      removed everything - _Open's own rule, an empty library is not an
      empty answer - and would otherwise take every row with it.

    And a row is doomed only when it was MADE FROM MAIN'S CARD - the folder
    is in ROWS_FROM - and the folder itself has gone, not merely its
    fragment.yaml, which git writes anew when it changes. A row a session
    planted for its unmerged card was never made from main, and is left.

    By FOLDER NAME, from the stat walk `refresh()` already took and one read
    of the rows, so a lookup between two merges parses nothing. What a folder
    name cannot see: a card whose id changed inside its own folder. Its folder
    still has a row, so nothing is added, and `--rebuild` is still the answer.
    """
    if not marks:
        return set(), {}
    base, shared = knowledge_dir(), shared_dir()
    if not base or not shared or not _same_folder(base, shared):
        return set(), {}
    if not on_main_branch(checkout or FRAG.ROOT):
        return set(), {}
    by_folder = {}
    for row in store.execute("SELECT id, folder FROM fragments").fetchall():
        by_folder.setdefault(_folder_name(row["folder"]), []).append(row["id"])
    missing = set(name for name in marks if name not in by_folder)
    doomed = {}
    extra = [name for name in by_folder if name not in marks]
    if extra:
        made = _meta(store, ROWS_FROM) or {}
        for name in extra:
            if name in made and not os.path.isdir(LOCAL.card_folder(cards, name)):
                doomed[name] = by_folder[name]
    return missing, doomed


def refresh(store, root=None, walked=None):
    """Rewrite the rows whose card changed on disk - and in the shared store,
    add the cards main gained and drop the rows of cards it lost (row 5b-406,
    `_library_moves`). Returns the ids whose row it wrote or removed.

    `walked`, when given, is a dict this fills with the stat walk it took -
    keyed as `_key(folder)` - so `drift()` can compare the same cards without
    walking them a second time. Left empty when nothing was walked.

    Nothing is opened when no card's mark moved and no card is missing a row,
    which is every lookup between two merges. A card that loads and does not
    validate keeps the row it had: rebuild() would drop it, and a lookup that
    loses a working capability over a card that fails a check is worse than
    one answering from the version before. A NEW one that does not validate
    is not added - and in the shared store it is parsed again on each lookup
    until it does, because the file that finishes it may not be fragment.yaml.

    A CARD IS MARKED AS LOOKED AT ONLY WHEN ITS BYTES HAVE BEEN DEALT WITH.
    One that could not be READ or PARSED - a Windows lock, a file caught
    half-saved - is tried again on the next lookup rather than trusted to a
    mark that never met the bytes (D-48; review on PR #353). So is a card the
    store holds that parses and does not VALIDATE: a lookup racing a checkout
    that has written fragment.yaml but not yet tests/cases.yaml or the impl
    would otherwise never look again, because the files that finish the card
    do not move fragment.yaml's mark (second review on PR #353). A card the
    store does NOT hold is marked either way: in a private store it is never
    added, and in the shared store a card with no row is looked at whatever
    its mark says - which is also how a card an older lookup marked, before
    adding existed, still gets in.

    ONE SHORT TRANSACTION, AND EVERYTHING SLOW OUTSIDE IT. The cards are read
    and parsed holding no lock. Then, under BEGIN IMMEDIATE, the records and
    the rows are read again, each card is stat'ed again and left unmarked if
    its mark moved since it was read, the rows are written, and this reader's
    marks and digests are MERGED into the records as they stand now - and all
    of it commits at once. Before this, two chats refreshing the shared store
    while the main checkout was being fast-forwarded could interleave: one
    wrote a row from the card BEFORE the fast-forward after the other had
    recorded the marks and digest of the card AFTER it, and that row stayed
    stale until the card changed again (second review on PR #353). Every chat
    on the PC shares that store, so the transaction holds only stat calls, a
    read of the rows and the rows that changed.

    WHOSE CARDS is builds_from()'s answer for this store's own file - the one
    rule rebuild() and both indexes ask. Until 2026-10-21 this asked
    refreshes_from() alone, which names the main checkout's cards whatever
    branch it is on, so a card edited on a feature branch in the main folder
    rewrote the shared store's row for every chat; only adding and removing
    were held back (_library_moves). It writes nothing there now.
    """
    source = builds_from(getattr(store, "path", None), root)
    if source is None:
        return []
    cards, checkout = source
    key = _key(cards)

    marks = cards_on_disk(cards)
    if walked is not None:
        walked[key] = marks
    seen = _meta(store, key)
    missing, doomed = _library_moves(store, cards, checkout, marks)
    if seen == marks and not missing and not doomed:
        return []
    rows_from = _meta(store, ROWS_FROM) or {}
    # A row about to be dropped no longer holds its id: a card main moved to
    # a new folder is added under it in the same transaction.
    held = set(row["id"] for row in store.execute(
        "SELECT id FROM fragments").fetchall()) - \
        set(fid for ids in doomed.values() for fid in ids)

    # READ AND PARSE, HOLDING NO LOCK. A card worth recording is kept as its
    # name, the mark taken BEFORE its bytes were read, their digest, the card
    # (None when the row was made from these bytes) and whether it validates.
    looked = []
    for name, mark in sorted(marks.items()):
        moved = seen is None or seen.get(name) != mark
        if not moved and name not in missing:
            continue
        raw = _card(cards, name)
        if raw is None:
            continue                  # not marked: tried again next lookup
        digest = _digest(raw)
        if name not in missing and rows_from.get(name) == digest:
            looked.append((name, mark, digest, None, True))
            continue
        try:
            frag = FRAG.load(LOCAL.card_folder(cards, name), root=checkout)
            valid = not FRAG.validate(frag)
        except ValueError:
            continue
        except Exception:                      # noqa: BLE001 - deliberate
            # D-48, as load_all() has it: one card that fails in a way
            # load() did not turn into a ValueError costs that card, never
            # the lookup this runs inside.
            continue
        adding = name in missing and valid and frag.id and frag.id not in held
        if not moved and not adding:
            continue                  # marked already, and nothing to add
        if valid or not (frag.id and frag.id in held):
            looked.append((name, mark, digest, frag, valid))

    gone = seen is not None and any(name not in marks for name in seen)
    if not looked and not gone and not doomed:
        return []

    rewritten = []
    store.execute("BEGIN IMMEDIATE")
    done = False
    try:
        kept = dict((name, mark) for name, mark in
                    (_meta(store, key) or {}).items() if name in marks)
        now_from = _meta(store, ROWS_FROM) or {}
        for name, ids in sorted(doomed.items()):
            # Asked again under the lock: still made from main, still gone.
            if name not in now_from or os.path.isdir(LOCAL.card_folder(cards, name)):
                continue
            for fid in ids:
                row = store.execute("SELECT folder FROM fragments WHERE id = ?",
                                    (fid,)).fetchone()
                if row is not None and _folder_name(row["folder"]) == name:
                    store.execute("DELETE FROM fragments WHERE id = ?", (fid,))
                    rewritten.append(fid)
            now_from.pop(name, None)
        now_held = dict((row["id"], tuple(row[f] for f in ROW_FIELDS))
                        for row in store.fragments())
        for name, mark, digest, frag, valid in looked:
            if _mark(cards, name) != mark:
                continue              # saved again since it was read
            if frag is None:
                if now_from.get(name) == digest:
                    kept[name] = mark
                continue
            row = now_held.get(frag.id) if frag.id else None
            if row is None:
                if valid and name in missing:
                    store.put_row(frag)           # main gained it: row 5b-406
                    now_held[frag.id] = row_of(frag)
                    now_from[name] = digest
                    rewritten.append(frag.id)
                kept[name] = mark
                continue
            if not valid:
                continue
            if row != row_of(frag):
                store.put_row(frag)
                rewritten.append(frag.id)
            now_from[name] = digest
            kept[name] = mark
        _record(store, key, kept, now_from)
        store.db.commit()
        done = True
    finally:
        if not done:
            store.db.rollback()
    return rewritten


def drift(store, folder=None, walked=None):
    """(missing, extra): where the store and one checkout's cards part company.

    `missing` - the card folders in `folder` (this checkout's, by default) the
    store holds no row for, so no lookup can find them. `extra` - the rows
    whose card folder is not there, so an answer naming one cannot run from
    this checkout. Each a sorted list of folder names; both empty when they
    agree.

    FRAGMENT-ISSUES ROW 5b-233. `refresh()` adds and removes rows only in the
    shared store and only as main's cards do (row 5b-406), so a card this
    branch added, a private store, or a store rebuilt from another checkout
    leaves the lookup answering from a library that is not the one on disk -
    and until this, nothing in the lookup said so.
    tools/check-routing.py makes the same comparison by PARSING every card for
    its id, which a lookup cannot pay for (row 5b-271). This compares FOLDER
    NAMES: the row keeps its card's folder, and the stat walk `refresh()`
    already took names every card on disk - pass that walk in as `walked` and
    nothing is walked, read or parsed a second time.

    WHAT A FOLDER NAME CANNOT SEE: a card whose id changed inside its own
    folder. Its row still names the old id and the folder still matches;
    `check-routing` compares ids, and a rebuild puts it right. And a card
    that does not validate is never given a row, so it is reported as
    missing - which it is: no lookup can find it, and a rebuild names why.
    """
    folder = folder or FRAG.FRAGMENTS_DIR
    marks = (walked or {}).get(_key(folder))
    if marks is None:
        marks = cards_on_disk(folder)
    held = set()
    for row in store.execute("SELECT folder FROM fragments").fetchall():
        # The row's folder is written against its checkout's root, with that
        # system's separator - so only its last part is compared.
        held.add((row["folder"] or "").replace("\\", "/").rstrip("/")
                 .rsplit("/", 1)[-1])
    on_disk = set(marks)
    return sorted(on_disk - held), sorted(held - on_disk)


def existing():
    """Every scope file that is actually on disk, with its size."""
    base = knowledge_dir()
    if not base or not os.path.isdir(base):
        return []

    out = []
    for scope in SCOPES:
        if scope == PROJECT:
            continue
        p = os.path.join(base, "%s.db" % scope)
        if os.path.exists(p):
            out.append((scope, None, p, os.path.getsize(p)))

    projects = os.path.join(base, "projects")
    if os.path.isdir(projects):
        labels = read_labels()
        for name in sorted(os.listdir(projects)):
            if not name.endswith(".db"):
                continue
            key = name[:-3]
            out.append((PROJECT, labels.get(key, key),
                        os.path.join(projects, name),
                        os.path.getsize(os.path.join(projects, name))))
    return out


# ---------------------------------------------------------------------------
# The planned move - PROPOSALS F14, and nothing moves without it
# ---------------------------------------------------------------------------

MOVE_FLAG = "--move-project-store"
TO_KEY_FLAG = "--to-key"


def _holds_documents(path):
    """True when the store at `path` lists an ingested document or a chunk
    of one - and when that cannot be told: a store that will not open, or
    is locked, is not an empty one (D-52). Read only, through an address
    pathlib builds, as heron_earlier reads a store it must not write."""
    address = pathlib.Path(os.path.abspath(path)).as_uri() + "?mode=ro"
    try:
        db = sqlite3.connect(address, uri=True)
        try:
            tables = set(row[0] for row in db.execute(
                "SELECT name FROM sqlite_master WHERE type = 'table'"))
            for table in ("documents", "chunks"):
                if table in tables and db.execute(
                        "SELECT 1 FROM %s LIMIT 1" % table).fetchone():
                    return True
            return False
        finally:
            db.close()
    except sqlite3.Error:
        return True


def _sha256(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for block in iter(lambda: handle.read(1 << 20), b""):
            digest.update(block)
    return digest.hexdigest()


def move_project_store(old_slug, project_key, stamp=None):
    """Move a project store named the way it was before 2026-11-15 to the
    name `project_key` has now. Returns {moved_from, moved_to, backup,
    set_aside}.

    ONLY WHEN A PERSON NAMES BOTH. The old naming sent several keys to one
    file, so which key owns it is never worked out here (left_behind()). It
    must be a key that naming really sent to that file - so a typing slip
    cannot hand Tower A's file to Tower B - and the file must be a name of
    the old kind, not a store of now.

    IN THIS ORDER, and every refusal comes before the first write, raised
    as a ValueError whose text is a sentence to show as it stands:

      1. COPY the old file to <OLD>.db.<stamp>.backup beside it, and read
         the copy back - a copy that is not the same bytes is removed and
         nothing is moved.
      2. SET ASIDE a store already under the new name - the empty one
         opening the project made since 2026-11-15 - by renaming it to
         <new>.db.<stamp>.backup. Renamed, never deleted. One that lists an
         ingested document is refused instead: two stores of knowledge are
         a person's to merge, not this command's.
      3. MOVE the old file to the new name.

    Refused while a journal sits beside the old file - a write that is
    under way, or was cut short - and best run with no Heron chat open, so
    no store is held open while its file moves. Nothing is deleted.
    """
    key = "" if project_key is None else str(project_key)
    slug = str(old_slug or "")
    if not key.strip():
        raise ValueError(
            "Name the project key whose store this is, exactly, with %s. "
            "The old naming sent several keys to one file, so Heron does "
            "not work out whose it is." % TO_KEY_FLAG)
    if (not slug.strip() or slug in (".", "..") or "/" in slug
            or "\\" in slug or os.sep in slug):
        raise ValueError(
            "%r is not the name of a file in the projects folder. Give the "
            "old store's file name without '.db' - the report that named "
            "it gives it." % slug)
    if CODE_MARK in slug:
        raise ValueError(
            "%s.db is named the way stores have been named since 2026-11-15 "
            "(it carries '%s' and a code), so it is already some key's own "
            "store and is not moved." % (slug, CODE_MARK))
    if _safe_key(key) != slug:
        raise ValueError(
            "The old naming never sent the key %r to %s.db - it sent it to "
            "%s.db. Only a key that naming put in a file can be given that "
            "file, so nothing was moved." % (key, slug, _safe_key(key)))

    base = knowledge_dir()
    if base is None:
        raise ValueError(
            "No HERON_DATA, no Windows profile and no HERON_KNOWLEDGE, so "
            "there is no knowledge folder to move anything in.")
    old = os.path.join(base, "projects", "%s.db" % slug)
    if not os.path.isfile(old):
        raise ValueError("There is no %s in %s, so nothing was moved."
                         % (os.path.basename(old), os.path.dirname(old)))
    for journal in ("-journal", "-wal"):
        if os.path.exists(old + journal):
            raise ValueError(
                "%s%s is beside it: a write to that store is under way, or "
                "was cut short. Close every Heron chat and try again; "
                "nothing was moved." % (os.path.basename(old), journal))

    new = scope_path(PROJECT, key)
    if os.path.exists(new) and _holds_documents(new):
        raise ValueError(
            "%s, the store %r has had since 2026-11-15, already lists an "
            "ingested document, or could not be read to tell. Both files "
            "are kept as they are and nothing was moved: two stores of "
            "knowledge are a person's to merge." % (os.path.basename(new), key))

    stamp = stamp or datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    backup = "%s.%s.backup" % (old, stamp)
    aside = "%s.%s.backup" % (new, stamp) if os.path.exists(new) else None
    for taken in (backup, aside):
        if taken and os.path.exists(taken):
            raise ValueError("%s is already there, and a backup is never "
                             "written over. Nothing was moved; try again in "
                             "a second." % os.path.basename(taken))

    shutil.copy2(old, backup)
    if _sha256(backup) != _sha256(old):
        os.remove(backup)
        raise ValueError(
            "The copy of %s did not read back as the same bytes, so it was "
            "removed and nothing was moved." % os.path.basename(old))
    if aside:
        os.rename(new, aside)
    try:
        os.rename(old, new)
    except OSError:
        if aside:
            os.rename(aside, new)
        raise
    return {"moved_from": old, "moved_to": new, "backup": backup,
            "set_aside": aside}


def main(argv):
    # Rows 5b-2041 to 5b-2044: print safely on a cp1252 console.
    import heron_console
    heron_console.safe_streams()

    base = knowledge_dir()
    if not base:
        print("No HERON_DATA, no Windows profile and no HERON_KNOWLEDGE set, so there is nowhere")
        print("to keep knowledge. Set HERON_KNOWLEDGE to a folder.")
        return 1

    if argv[:1] == ["--rebuild"]:
        # FROM ANY CHECKOUT, THE SHARED STORE IS REBUILT FROM MAIN'S CARDS -
        # row 5b-404: this command filled it from whichever checkout typed
        # it. Where main's cards are not on disk it writes nothing and exits
        # 2, the code the store checkers give a refused shared store.
        try:
            count, problems = rebuild()
        except SharedStoreRefused as exc:
            print("NOT REBUILT. %s" % exc)
            return 2
        source = builds_from(scope_path(GLOBAL))
        for line in problems:
            print("  skipped: %s" % line)

        # THE SEARCH INDEX AND THE EMBEDDINGS ARE REBUILT HERE TOO, AND WERE NOT
        # UNTIL 2026-09-01. `rebuild()` above refills the fragments table and
        # nothing else, so this command left the identity table and the vectors
        # holding whatever the last run put there. Measured: after adding an
        # utterance and running ONLY this command, the new sentence resolved to
        # a DIFFERENT fragment - the stale index answered, confidently, by the
        # hybrid route, while the identity route that should have caught it
        # exactly had never heard of it.
        #
        # It went unseen because every tool that reads the index calls
        # SEARCH.index itself first - check-routing does, the brain does - so
        # the only person who could hit it was somebody rebuilding BY HAND and
        # then asking a question, which is exactly what this command is for and
        # exactly what its own help text told them to do.
        #
        # `rebuild()` is left cheap on purpose: it is a library function and a
        # caller that only wants the metadata should not pay for embeddings.
        # The command promises a re-index, so the command does one.
        indexed = None
        try:
            import heron_search as SEARCH
            import heron_embed as EMBED

            store = open_scope(GLOBAL)
            try:
                # `force=True` BECAUSE THIS IS THE EXPLICIT RECOVERY PATH.
                # `index()` skips when the library digest is unchanged, which
                # is right for the read path and wrong here: somebody typing
                # --rebuild has usually just deleted or damaged a store, and a
                # skip would hand them back the broken one. Found by review on
                # PR #198, which named this command by name.
                indexed, _ = SEARCH.index(store, force=True)
                EMBED.index(store)
                store.db.commit()
            finally:
                store.close()
        except Exception as exc:                        # noqa: BLE001
            print("  the fragments were rebuilt, but the search index was NOT:")
            print("  %s: %s" % (type(exc).__name__, exc))
            print("  Queries will answer from the OLD index until that is fixed.")

        print("Re-indexed %d fragment(s) into the global scope." % count)
        if source is not None:
            print("From the cards in %s%s." % (
                source[0], " - the main checkout's, because this store is the "
                "one every chat on this PC reads" if source[1] else ""))
        if indexed is not None:
            print("Searchable text and embeddings rebuilt for %d." % indexed)
        print()
        print("The global store is DERIVED from the cards: delete it and this puts it back.")
        print("No other store is rebuilt here - a project's .hvac.json and .fire.json are data.")
        return 0

    if argv[:1] == [MOVE_FLAG]:
        if len(argv) != 4 or argv[2] != TO_KEY_FLAG:
            print("Usage: python brain/heron_scope.py %s OLD %s \"EXACT KEY\""
                  % (MOVE_FLAG, TO_KEY_FLAG))
            print("OLD is the old store's file name without '.db', as the "
                  "report that named it gives it.")
            return 2
        try:
            done = move_project_store(argv[1], argv[3])
        except ValueError as exc:
            print("NOT MOVED. %s" % exc)
            return 1
        print("Backed up %s" % done["backup"])
        if done["set_aside"]:
            print("Set aside %s - the store opening this project had made "
                  "since 2026-11-15, renamed, not deleted" % done["set_aside"])
        print("Moved     %s" % done["moved_from"])
        print("      to  %s" % done["moved_to"])
        print("The project %r opens that store from now on. The backup is "
              "yours to delete once you are sure." % argv[3])
        return 0

    print("Knowledge lives in %s" % base)
    print()
    rows = existing()
    if not rows:
        print("  nothing yet - run --rebuild")
    named_before = 0
    for scope, label, path, size in rows:
        print("  %-13s %-28s %6d bytes" % (scope, label or SCOPE_MEANING[scope][:28], size))
        if scope == PROJECT and CODE_MARK not in os.path.basename(path):
            named_before += 1
    if named_before:
        print()
        print("  %d project store(s) above are named the way they were before "
              "2026-11-15," % named_before)
        print("  which sent different project keys to one file. Each is left "
              "as it is; %s" % MOVE_FLAG)
        print("  moves one to the key a person names, a backup first "
              "(PROPOSALS F14).")
    print()
    print("One file per scope, so a cross-scope query is not something anyone")
    print("can write - not something they are asked not to.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
