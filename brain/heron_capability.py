# Heron-Agent:  HERON-KRN-CAP-008
# Heron-Step:   12
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
The Capability Registry - ask for what you want done, never for who does it.

    python brain/heron_capability.py                 what exists, and the gaps
    python brain/heron_capability.py FILTER_ELEMENTS_BY_CATEGORY

Step 12 of docs/27-build-order.md, and the roadmap calls it the highest-leverage
single piece in the phase.

WHAT IT IS FOR (docs/18 s2)
---------------------------
Without it, whatever plans the work has to know which fragment does what - so it
accumulates domain knowledge, which is the monolith both specifications forbid.
With it, the planner matches a REQUEST to a CAPABILITY and never learns what a
duct is. Fragments become replaceable, retirement is safe, and a capability with
no provider IS the capability gap - no separate report needed.

ALMOST ALL OF IT IS DERIVED, AND THAT IS D-40 APPLIED
-----------------------------------------------------
"An edge is derived before it is stored. Store an edge only when it cannot be
computed from an artifact on demand."

A fragment already declares its capability, its contract, its risk and the Revit
releases it supports. So the registry does NOT store providers, contracts,
platform support or status - it computes them from the fragments every time it
is rebuilt. What is left stored is the little that nothing underneath carries.

WHY RISK IS DERIVED AND NOT DECLARED HERE
-----------------------------------------
Risk already has two homes in this repository - mcp/server/heron_tools.py for
what an MCP TOOL may do, and each fragment.yaml for what a FRAGMENT does. Giving
the registry a third declaration would guarantee that one day two of them
disagree and nobody knows which is true.

So a capability's risk is **the highest risk among its providers**, computed.
And when two providers of one capability declare DIFFERENT risks, that is
reported as a defect rather than resolved quietly: a thing that reads and a
thing that modifies are not two implementations of one capability, whatever
they have been named. That check is the reason deriving beats declaring here -
a declared value would have hidden exactly this.
"""

import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_scope as SCOPE                                   # noqa: E402
import heron_fragment as FRAG                                 # noqa: E402
import heron_search as SEARCH                                 # noqa: E402

# Ordered least to most dangerous. Same vocabulary as the tool registry and the
# fragment header, deliberately - a third spelling of one idea is a third thing
# to keep in step.
RISK_ORDER = ("READ", "ANALYZE", "SUGGEST", "EXECUTE", "MODIFY", "PUBLISH",
              "ADMIN")

# docs/02 section 4. A fragment is plain deterministic code, so a capability
# provided only by fragments is T1 by construction. The tier is STORED rather
# than derived because nothing beneath it carries the fact - and it is the one
# question the planner asks before selecting anything: can this be done without
# a model call?
TIERS = ("T1", "T2", "T3")

# Trust order for choosing between providers. docs/18 says "ordered by trust
# score"; until a score exists, the lifecycle IS the trust - it is the only
# evidence in the system that anybody has watched the thing work.
TRUST = {
    "PRODUCTION": 6, "PROVEN": 5, "VALIDATED": 4, "TESTING": 3,
    "DRAFT": 2, "DISCOVERED": 1, "DEPRECATED": 0, "ARCHIVED": -1,
}


class Capability(object):
    def __init__(self, name, rows):
        self.name = name
        self.rows = rows                      # provider rows, best first

    @property
    def providers(self):
        return [r["id"] for r in self.rows]

    @property
    def risk(self):
        """The highest risk any provider carries. Derived, never declared."""
        worst = None
        for row in self.rows:
            here = row["risk"]
            if here not in RISK_ORDER:
                continue
            if worst is None or RISK_ORDER.index(here) > RISK_ORDER.index(worst):
                worst = here
        return worst

    @property
    def domain(self):
        return self.rows[0]["domain"] if self.rows else None

    @property
    def revit(self):
        """Releases EVERY provider supports - an intersection, not a union.

        A union would claim the capability works on 2027 because one provider
        does, and then hand back a provider that does not. The honest answer to
        "can Heron do this on 2027" is "only where every way it knows of doing
        it works there"; per-provider support is still on each row for the
        retrieval filter to use.
        """
        sets = [set((r["revit"] or "").split(",")) - {""} for r in self.rows]
        if not sets:
            return []
        keep = sets[0]
        for other in sets[1:]:
            keep &= other
        return sorted(keep)

    @property
    def status(self):
        """The BEST status among providers - what this capability can be
        trusted to at its best, not on average."""
        return self.rows[0]["status"] if self.rows else None

    def __repr__(self):
        return "<Capability %s %s %d provider(s)>" % (
            self.name, self.risk, len(self.rows))


# ---------------------------------------------------------------------------
# Building the registry
# ---------------------------------------------------------------------------

def ensure_tables(store):
    """The stored half. Small on purpose - everything else is computed."""
    store.db.executescript("""
        CREATE TABLE IF NOT EXISTS capabilities (
            name  TEXT PRIMARY KEY,
            tier  TEXT NOT NULL,
            note  TEXT NOT NULL DEFAULT ''
        );
        CREATE TABLE IF NOT EXISTS capabilities_wanted (
            name TEXT PRIMARY KEY,
            why  TEXT NOT NULL
        );
    """)
    store.db.commit()


def rebuild(store):
    """Note every capability the fragments provide. Returns how many.

    Does not delete a capability whose providers have gone: that is precisely
    the gap docs/18 wants visible, and deleting it would erase the evidence
    that anybody ever wanted it.
    """
    ensure_tables(store)
    seen = set(row["capability"] for row in store.fragments() if row["capability"])
    # ONLY THE NEW ONES ARE WRITTEN. This runs at every open, and an INSERT OR
    # IGNORE that adds nothing still takes the store's write lock - so every
    # lookup waited, up to a minute, for any program that was writing, with
    # nothing of its own to write (issue #2181).
    known = set(row["name"] for row in store.execute(
        "SELECT name FROM capabilities").fetchall())
    for name in sorted(seen - known):
        store.execute(
            "INSERT OR IGNORE INTO capabilities (name, tier, note) "
            "VALUES (?, 'T1', ?)",
            (name, "provided by fragments, which are deterministic code"))
    if seen - known:
        store.db.commit()
    return len(seen)


# How several reasons for one capability are kept in one column. The table
# holds one row per capability by design - the gap is the NAME, and that is
# what docs/18 says is the finding - so the reasons share the cell rather
# than the row. Distinct ones only: the common caller is a loop over every
# skill, which would otherwise write the same sentence on every run.
WHY_JOIN = "; "


def wanted_by(why):
    """The distinct reasons in one stored `why`, in the order they arrived."""
    found = []
    for part in str(why or "").split(WHY_JOIN):
        part = part.strip()
        if part and part not in found:
            found.append(part)
    return found


def want(store, name, why):
    """Record that something NEEDS this capability, whether or not it exists.

    This is what turns "we have no fragment for that" from a silence into a
    finding. A skill written in Step 14 that needs a capability nobody has
    built says so here, and the gap report reads it.

    EVERY REASON IS KEPT, and that is the whole point of the function. It
    used to be `ON CONFLICT DO UPDATE SET why = ?`, so the last caller won
    and the earlier ones were gone. MEASURED 2026-09-21: three different
    things wanting TRACE_DUCT_SYSTEM - two named skills and a user asking by
    name - left ONE reason, and it was the least useful of the three.
    `heron_brain.resolve()` writes the generic "asked for by name and no
    fragment provides it", so one person asking erased which skills were
    blocked. The more people asked, the less the gap report could say about
    who needed it, which is backwards. Golden Rule 14. Row 5b-94.
    """
    ensure_tables(store)
    why = str(why or "").strip()
    if not why:
        # A want with no reason is still a want - the NAME is the finding -
        # but it must not blank a reason somebody else gave.
        why = "wanted, with no reason recorded"
    row = store.execute(
        "SELECT why FROM capabilities_wanted WHERE name = ?", (name,)).fetchone()
    if row is None:
        store.execute(
            "INSERT INTO capabilities_wanted (name, why) VALUES (?,?)",
            (name, why))
    else:
        reasons = wanted_by(row["why"])
        if why not in reasons:
            reasons.append(why)
            store.execute(
                "UPDATE capabilities_wanted SET why = ? WHERE name = ?",
                (WHY_JOIN.join(reasons), name))
    store.db.commit()


# ---------------------------------------------------------------------------
# Resolution - the whole point
# ---------------------------------------------------------------------------

def resolve(store, name, revit=None):
    """Who can do this. Returns a Capability, or None if nobody can.

    Providers are ordered by TRUST first - the lifecycle status, which is the
    only evidence in the system that somebody watched it work - then by version,
    newest first, then by id so the order never depends on luck.

    THE CALLER NEVER NAMES A FRAGMENT. That is the entire point: add a second
    provider, retire the first, split one into three, and every call site here
    is unchanged because no call site ever mentioned one.
    """
    rows = []
    on_disk = _statuses_on_disk(store)
    for row in store.execute("SELECT * FROM fragments WHERE capability = ? ORDER BY id",
                             (name,)).fetchall():
        row = dict(row)
        if revit is not None:
            supported = set((row["revit"] or "").split(","))
            if str(revit) not in supported:
                continue
        row["status"] = _no_better_than_disk(row["id"], row["status"], on_disk)
        rows.append(row)

    if not rows:
        return None

    # TRUST, THEN VERSION, NEWEST FIRST, THEN ID - as the sentence above says,
    # in `order_providers`, which the revit_ doors use too (row 5b-1131).
    return Capability(name, order_providers(rows))


def provider_order(row):
    """
    THE ONE ORDER A CAPABILITY'S PROVIDERS ARE CHOSEN IN - `resolve`'s, and
    the revit_ doors' (mcp/server/heron_mcp_server.py `_fragment_for`, row
    5b-1131), each over its own source: the store here, the card files
    there. TRUST first, then version, newest first (the owner, 2026-11-20:
    *"keep newer version first"*, row 5b-1862), then id - so the order never
    depends on luck. `row` has "status", "id" and, where read, "version".
    """
    return (-TRUST.get(row.get("status"), 0), -(row.get("version") or 0),
            row.get("id") or "")


def order_providers(rows):
    """
    `rows` sorted by `provider_order`, in place, and returned. The store
    holds no version, so it is read from each card on disk (`folder`) - only
    when there is more than one provider to order. The sort had trust and id
    alone until 2026-11-20, so two providers at one status were ordered by id
    whatever their versions (row 5b-1862).
    """
    if len(rows) > 1:
        for row in rows:
            row["version"] = _version_on_disk(row.get("folder"))
    rows.sort(key=provider_order)
    return rows


def _version_on_disk(folder):
    """The card's own top-level `version:` as a number, or 0 when the card
    cannot be read or says none - so a provider whose version is unknown is
    ordered after every one whose version is known, never ahead of it."""
    if not folder:
        return 0
    path = os.path.join(ROOT, folder, "fragment.yaml")
    try:
        with open(path, encoding="utf-8") as handle:
            for line in handle:
                if line.startswith("version:"):
                    value = line.split(":", 1)[1].split("#", 1)[0].strip().strip("\"'")
                    return int(value) if value.isdigit() else 0
    except (IOError, OSError, UnicodeDecodeError):
        return 0
    return 0


def _statuses_on_disk(store):
    """What every card's own file says its status is, read ONCE FOR AN OPEN
    STORE - and a store is opened for one call and closed after it.

    THE LIST OF CAPABILITIES ASKED FOR EACH ONE, AND EACH ASK WALKED EVERY CARD:
    778 walks of 778 cards, 42 seconds of a 45-second heron_capabilities on the
    owner's PC (2026-12-26). What may RUN is not decided from this - that is
    heron_search.may_run_unasked, which asks the disk every time (row 127).
    """
    held = getattr(store, "_statuses_on_disk", None)
    if held is None:
        held = store._statuses_on_disk = SEARCH.disk_statuses()
    return held


def _no_better_than_disk(fid, index_status, statuses):
    """The status to trust: the index's, never above the fragment's own file.

    FRAGMENT-ISSUES 5b-189. `heron_resolve` answered *"best state PROVEN"* for
    four fragments that had been DRAFT on disk since #309, because the status
    came from the store - a cache that one `global.db` shares across every
    worktree (row 131). Row 127 closed the same hole in `ask()` and
    `heron_retrieve.find()`; this is the third route, and it covers
    `heron_capabilities` too, which reads the same function.

    IT CAN ONLY EVER LOWER, the same one-way rule as `may_run_unasked`. The
    hazard is a cache vouching for more than the file does. Where the index is
    the stricter of the two, or the file says nothing, the index stands -
    absence is a legitimate state for a store built from another root.
    """
    on_disk = statuses.get(fid)
    if on_disk is None:
        return index_status
    if TRUST.get(on_disk, 0) < TRUST.get(index_status, 0):
        return on_disk
    return index_status


def best_provider(store, name, revit=None):
    """One fragment id, or None. The shortest way to ask."""
    got = resolve(store, name, revit)
    return got.providers[0] if got else None


# ---------------------------------------------------------------------------
# The checks that make deriving worth it
# ---------------------------------------------------------------------------

def problems(store):
    """Everything wrong with the registry as it stands."""
    found = []
    by_capability = {}
    for row in store.fragments():
        by_capability.setdefault(row["capability"], []).append(row)

    for name, rows in sorted(by_capability.items()):
        risks = sorted(set(r["risk"] for r in rows if r["risk"]))
        if len(risks) > 1:
            found.append(
                "%s has providers declaring DIFFERENT risks (%s). A thing that "
                "reads and a thing that modifies are not two implementations of "
                "one capability, whatever they have been named - split them"
                % (name, ", ".join(risks)))

        kinds = sorted(set(r["kind"] for r in rows if r["kind"]))
        if len(kinds) > 1:
            found.append(
                "%s is provided by both a %s and a %s. One capability, one "
                "shape - a caller composing against it cannot know which it "
                "will get" % (name, kinds[0], kinds[1]))
    return found


def gaps(store, required=None):
    """Capabilities somebody needs and nobody provides.

    docs/18: "A capability with no provider IS the capability gap." No separate
    report, no separate list to keep in step - the absence is the finding.
    """
    ensure_tables(store)
    # PROVIDED BY A LIVE CARD. A capability whose only providers are retired
    # (DEPRECATED, ARCHIVED) is a gap: retrieval offers none of them, so a
    # method that still needs it would quietly run a card the library has
    # retired - or, through the search, reach nothing at all. Counting it as
    # provided kept every method green after its card was merged away (found
    # 2026-11-01 merging duplicate cards; the methods are repointed instead).
    have = set(row["capability"] for row in store.fragments()
               if row["capability"]
               and row["status"] not in SEARCH.RETIRED_FRAGMENTS)

    wanted = {}
    for row in store.execute(
            "SELECT name, why FROM capabilities_wanted").fetchall():
        wanted[row["name"]] = row["why"]
    for name in (required or []):
        wanted.setdefault(name, "asked for by the caller")

    return sorted((name, why) for name, why in wanted.items()
                  if name not in have)


def main(argv):
    # Rows 5b-2041 to 5b-2044: print safely on a cp1252 console.
    import heron_console
    heron_console.safe_streams()

    store = SCOPE.open_scope(SCOPE.GLOBAL)
    try:
        count = rebuild(store)

        if argv:
            name = argv[0]
            got = resolve(store, name)
            if got is None:
                print("%s - NO PROVIDER. That is the capability gap." % name)
                return 1
            print("Capability  %s" % got.name)
            print("Risk        %s   (derived from its providers, never declared)"
                  % got.risk)
            print("Domain      %s" % got.domain)
            print("Revit       %s   (every provider, not any)"
                  % (", ".join(got.revit) or "none in common"))
            print("Best status %s" % got.status)
            print("Providers   in trust order")
            for row in got.rows:
                print("   %-14s %-11s %s" % (row["id"], row["status"], row["kind"]))
            return 0

        print("%d capability(ies) in the global scope" % count)
        print()
        for name in sorted(set(r["capability"] for r in store.fragments())):
            got = resolve(store, name)
            print("  %-32s %-8s %d provider(s)"
                  % (name, got.risk or "?", len(got.rows)))

        wrong = problems(store)
        if wrong:
            print()
            for line in wrong:
                print("  PROBLEM  %s" % line)

        missing = gaps(store)
        if missing:
            print()
            for name, why in missing:
                print("  GAP      %-32s %s" % (name, why))
        print()
        print("A caller asks for a capability and never names a fragment.")
        print("That is what lets one be replaced without touching anything.")
        return 1 if wrong else 0
    finally:
        store.close()


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
