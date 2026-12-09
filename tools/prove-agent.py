# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
The proof path for ADD-IN agents - the one thing 26 of them have never had.

    python tools/prove-agent.py sessions
    python tools/prove-agent.py track HERON-REVIT-LVL-027 --operation list_levels --first 36860 --second 64416
    python tools/prove-agent.py track HERON-REVIT-LVL-027 --operation list_levels --first 36860 --second 64416 --third 51204
    python tools/prove-agent.py review
    python tools/prove-agent.py review HERON-REVIT-LVL-027
    python tools/prove-agent.py accept HERON-REVIT-LVL-027 --by "Ajmal PS"

WHY THIS EXISTS: EVERY ADD-IN AGENT IS DRAFT, AND NONE OF THEM CAN STOP BEING
------------------------------------------------------------------------------
Measured 2026-09-18: all 26 `.cs` files in `revit/Heron.Revit.Addin/` carry
`Heron-Status: DRAFT`, including agents built weeks earlier and run against
real models many times. Not one has ever been promoted, and the reason is
structural rather than neglect - the whole proving apparatus is fragment
shaped. `tools/batch-prove.py` reads `brain/fragments/*/fragment.yaml`;
`brain/heron_validate.py`, the drafts in `brain/proof-drafts/` and
`tools/check-signatures.py` are all per-fragment. An add-in operation has no
route at all.

Ten agents were proved by hand on 2026-09-17 against two models. Nothing in
the repository records that, because there was nowhere to record it. This is
the nowhere.

THE THREE RULES ARE COPIED FROM THE FRAGMENT PATH, NOT REINVENTED
-------------------------------------------------------------------
1. **The machine never signs.** `by:` is required and written EMPTY. A draft
   that reaches a proof without a person's name fails loudly instead of
   counting as proven quietly.

2. **The prover has no write path into what it proves.** `write_draft` refuses
   any path under `revit/`, so "it never promotes an agent" is a property of
   the code's reach rather than of its good intentions. The fragment side
   enforces the same thing by folder layout and says so in
   `brain/proof-drafts/README.md`.

3. **`gaps:` is read first.** It lists what the run could NOT establish. A
   draft with gaps is a job half done, not a proof with footnotes.

WHY TRACKING INSTEAD OF A NEGATIVE CASE
-----------------------------------------
[D-30](../docs/DECISIONS.md) wants a positive case and a negative one. A
`list_*` agent has no negative case in any model: it describes whatever
document it is handed, so there is no input that makes it correctly return
nothing. `fragment-proving` names the substitute for exactly this shape, and
it is [D-53](../docs/DECISIONS.md) TRACKING: **the answer must follow the
input.**

An agent that fell back to a cached `Document`, to the active view, or to the
whole session would report the same numbers whatever model was in front of it.
Running it against TWO models and requiring the answer to MOVE is what rules
that out. One model proves nothing; it is the second that carries the argument.

So `track` needs two live Revit sessions with different models open, and
refuses if the two report the same document.

WHERE A PROOF LIVES, AND WHY NOT IN THE AGENT
-----------------------------------------------
A fragment carries its `proof:` block inside its own `fragment.yaml`. An
add-in agent is a `.cs` file and cannot. So proofs go to
`brain/agent-proofs/<ID>.yaml`, one per agent, beside `brain/agents/<ID>.yaml`
which holds the CONTRACT.

That pairing is deliberate: **the contract is the promise and the proof is the
evidence**, two files with one key, and neither pretending to be the other.

THE FINGERPRINT NORMALISES, AND THAT IS NOT COSMETIC
------------------------------------------------------
It hashes the agent's source with `/` separators and `\\n` line endings. The
fragment side learned this the expensive way on 2026-09-06: hashing raw bytes
and the operating system's own path spelling made the number a fact about
Windows rather than about the code, and ALL SIXTEEN proven fragments reported
STALE the first time they were read in a Linux container. None of them was.

A staleness gate that cries wolf sixteen times out of sixteen stops being read,
which is the one habit this repository cannot afford.
"""

import argparse
import hashlib
import io
import os
import re
import sys
import datetime

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

DRAFTS = os.path.join(ROOT, "brain", "agent-proof-drafts")
PROOFS = os.path.join(ROOT, "brain", "agent-proofs")
REGISTRY = os.path.join(ROOT, "docs", "28-agent-registry.md")

NOT_ESTABLISHED = "NOT ESTABLISHED"

DRAFT_HEADER = {
    "heron-agent": "none",
    "heron-step": 17,
    "heron-status": "DRAFT",
    "heron-since": "0.1.0",
    "heron-layer": "brain",
}


def w(s):
    """stdout that survives a console that is not UTF-8."""
    sys.stdout.write(s.encode("ascii", "replace").decode("ascii"))


# --------------------------------------------------------------------------
# what the repository already knows

def registry_agents():
    """Every agent id in docs/28, with its name."""
    agents = {}
    if not os.path.exists(REGISTRY):
        return agents
    for line in io.open(REGISTRY, encoding="utf-8"):
        if not line.startswith("| `HERON-"):
            continue
        cols = [c.strip() for c in line.split("|")]
        if len(cols) < 4:
            continue
        agents[cols[1].strip("`")] = re.sub(r"\*\*|↗", "", cols[2]).strip()
    return agents


def claimants(agent_id):
    """Every add-in file claiming this agent, in name order.

    Anchored to a header comment, the same way agent-count.py and
    check-metadata.py find a claim - a regex in the body of a file is not a
    declaration.
    """
    base = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
    if not os.path.isdir(base):
        return []
    header = re.compile(r"^\s*//\s*Heron-Agent\s*:\s*(.+?)\s*$")
    found = []
    for name in sorted(os.listdir(base)):
        if not name.endswith(".cs"):
            continue
        path = os.path.join(base, name)
        with io.open(path, encoding="utf-8", errors="replace") as fh:
            for i, line in enumerate(fh):
                if i > 40:
                    break
                m = header.match(line)
                if not m:
                    continue
                claimed = [a.strip() for a in m.group(1).split(",")]
                if agent_id in claimed:
                    found.append(path)
                    break
    return found


def _code(path):
    """A .cs file's text with its comments taken out."""
    with io.open(path, encoding="utf-8", errors="replace") as fh:
        text = fh.read()
    return re.sub(r"//[^\n]*|/\*.*?\*/", "", text, flags=re.S)


def source_of(agent_id, operation=None):
    """The add-in file a NEW draft is fingerprinted on, or None.

    The file a draft names as `source:` - where its operation is. Since
    2026-12-03 the FINGERPRINT is over every claiming file (fingerprint_all);
    before then it covered only this one. With one file claiming the agent it is
    that file. With several, it is the one the OPERATION is in, found the way
    the add-in itself finds it and never by a name that happens to match:

        the dispatcher's   case "list_views":   hands the work to a class -
                           return RevitViews.List(app);
        and the file claiming the agent that DECLARES that class is the one;
        or the file claiming the agent that holds the `case` itself.

    Until 2026-11-11 it was the first file in name order whatever the
    operation, so HERON-REVIT-VIE-013's proof of `list_views` was fingerprinted
    on RevitCapture.cs (row 5b-1552). An operation that cannot be tied to one
    claiming file still falls back to the first - `uncovered()` names the
    rest, and a draft carries them as a gap, so the fallback is never silent.
    """
    found = claimants(agent_id)
    if not found:
        return None
    if len(found) == 1 or not operation:
        return found[0]

    base = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
    case = re.compile(r'case\s+"%s"\s*:(.{0,400})' % re.escape(str(operation)),
                      re.S)
    called, holders = set(), []
    for name in sorted(os.listdir(base)):
        if not name.endswith(".cs"):
            continue
        path = os.path.join(base, name)
        match = case.search(_code(path))
        if not match:
            continue
        holders.append(path)
        # up to the next case: the class this one hands the work to
        body = re.split(r"\bcase\s+\"", match.group(1))[0]
        called.update(re.findall(r"\b([A-Z]\w+)\s*\.\s*[A-Z]\w*\s*\(", body))

    declares = [path for path in found
                if any(re.search(r"\bclass\s+%s\b" % re.escape(one), _code(path))
                       for one in called)]
    if len(declares) == 1:
        return declares[0]
    holding = [path for path in found if path in holders]
    if len(holding) == 1 and not declares:
        return holding[0]
    return found[0]


def uncovered(agent_id, source):
    """The files claiming this agent that `source`'s fingerprint leaves out.

    Repository paths with `/`. HERON-REVIT-VIE-013's proof of `list_views`
    was signed on RevitCapture.cs, which sorts first, while `list_views` is
    in RevitViews.cs - so that proof read STALE when the picture code changed
    and would have read current through any change to the listing itself.
    Saying which files a fingerprint does not see is the least a reader is
    owed. Since 2026-12-03 a NEW draft fingerprints every claiming file
    (`fingerprint_all`, row 5b-1552), so this is read only for a record
    signed before then, which names one `source:` and is never rewritten.
    """
    here = os.path.abspath(source) if source else None
    return [os.path.relpath(path, ROOT).replace(os.sep, "/")
            for path in claimants(agent_id)
            if os.path.abspath(path) != here]


def uncovered_gap(agent_id, source):
    """The gap line a draft carries for the files above, or None."""
    rest = uncovered(agent_id, source)
    if not rest:
        return None
    return ("THE FINGERPRINT COVERS ONE FILE: %s. %s also claim%s this agent, "
            "and a change there will not make this proof read stale. If the "
            "operation run here is in one of them, this proof is watching the "
            "wrong file"
            % (os.path.relpath(source, ROOT).replace(os.sep, "/"),
               ", ".join(rest), "s" if len(rest) == 1 else ""))


def signed_source(agent_id, body):
    """The file a recorded proof was signed for, or None.

    The record's own `source:` when that file is still there and still claims
    the agent - a proof is an answer about the file somebody signed for, so a
    second file claiming the agent later must not move the comparison onto
    itself by sorting first. Anything else falls back to `source_of`, which is
    what every record written before this was read against.
    """
    recorded = str(body.get("source") or "").strip()
    if recorded:
        path = os.path.join(ROOT, *recorded.split("/"))
        known = [os.path.abspath(p) for p in claimants(agent_id)]
        if os.path.abspath(path) in known:
            return path
    return source_of(agent_id)


def fingerprint(path):
    """One hash over the source's CONTENT, normalised.

    `/` separators and `\\n` line endings, for the reason this module's own
    docstring records: a fingerprint that encodes the operating system is a
    fact about the machine rather than about the code, and it makes every
    proof unverifiable anywhere else.
    """
    if not path or not os.path.isfile(path):
        return None
    with io.open(path, "rb") as fh:
        raw = fh.read()
    text = raw.decode("utf-8", "replace").replace("\r\n", "\n").replace("\r", "\n")
    rel = os.path.relpath(path, ROOT).replace(os.sep, "/")
    h = hashlib.sha256()
    h.update(rel.encode("utf-8"))
    h.update(b"\0")
    h.update(text.encode("utf-8"))
    return h.hexdigest()[:16]


def fingerprint_all(agent_id):
    """(hash, [repository paths]) over EVERY file that claims the agent.

    ONE PROOF WATCHES EVERY FILE THAT CLAIMS THE AGENT - the owner's answer
    on issue #913, 2026-12-03 (row 5b-1552). A change in any of them can
    change what was proved, and STALE is the safe direction: a proof read
    current through a change to the file its operation is in is the danger
    the row found. Each file is hashed as `fingerprint` hashes one -
    repository path, `/` separators, `\\n` endings - in path order, so the
    number is a fact about the code and not about the machine. A draft
    written from that day records the files as `sources:`; a record without
    them is read the old way, against its one `source:` (signed proofs are
    never rewritten).
    """
    files = claimants(agent_id)
    if not files:
        return None, []
    rels = sorted(os.path.relpath(path, ROOT).replace(os.sep, "/")
                  for path in files)
    h = hashlib.sha256()
    for rel in rels:
        with io.open(os.path.join(ROOT, *rel.split("/")), "rb") as fh:
            raw = fh.read()
        text = raw.decode("utf-8", "replace").replace("\r\n", "\n").replace("\r", "\n")
        h.update(rel.encode("utf-8"))
        h.update(b"\0")
        h.update(text.encode("utf-8"))
        h.update(b"\0")
    return h.hexdigest()[:16], rels


def recorded_sources(body):
    """The `sources:` a whole-agent record names, or None for an old one."""
    value = (body or {}).get("sources")
    if isinstance(value, list) and value:
        return sorted(str(one).strip() for one in value)
    return None


def release_of(bridge):
    """The Revit release a session reports, as `Revit 2024`, or None.

    Row 5b-1546 (b): a signed agent proof named its models and no release,
    while a fragment's proof carries `proof.releases` (D-131). The release is
    the one the session itself reports, as batch-prove records it - never
    typed, never guessed."""
    value = str(getattr(bridge, "revit_version", "") or "").strip()
    return ("Revit %s" % value) if value else None


def judge(agent, body):
    """(verdict, detail) for one recorded proof, read against the tree now.

    verdict is CURRENT, STALE or NO FILE. `detail` is a dict: `why` (a
    sentence for a STALE one), `orphaned` (old records whose signed file is
    gone), and `rest` (files an OLD one-file record does not see).
    """
    detail = {"why": "", "orphaned": None, "rest": [], "read_as": None}
    signed = recorded_sources(body)
    if signed is not None:
        now, files = fingerprint_all(agent)
        if not files:
            return "NO FILE", detail
        if files != signed:
            added = [f for f in files if f not in signed]
            gone = [f for f in signed if f not in files]
            detail["why"] = ("the files claiming it are not the ones it was "
                             "signed on%s%s" % (
                                 "; now also %s" % ", ".join(added) if added else "",
                                 "; no longer %s" % ", ".join(gone) if gone else ""))
            return "STALE", detail
        if now != body.get("fingerprint"):
            detail["why"] = ("a file claiming it changed after the proof was "
                             "signed (%s)" % ", ".join(files))
            return "STALE", detail
        return "CURRENT", detail

    # AN OLD ONE-FILE RECORD, read against the file it was SIGNED for
    # (row 5b-1552's first half).
    source = signed_source(agent, body)
    if source is None:
        return "NO FILE", detail
    read_as = os.path.relpath(source, ROOT).replace(os.sep, "/")
    detail["read_as"] = read_as
    recorded = str(body.get("source") or "").strip()
    if recorded and recorded != read_as:
        # THE FILE IT WAS SIGNED ON IS NOT THERE TO READ - gone, or it
        # stopped claiming the agent - so signed_source() fell back to a
        # file this proof was never of. That is stale whatever a hash
        # says, and every line about it names the file that WAS signed,
        # never the one read in its place.
        gone = not os.path.isfile(os.path.join(ROOT, *recorded.split("/")))
        detail["orphaned"] = (recorded,
                              "is gone" if gone else
                              "no longer claims this agent",
                              [read_as] + uncovered(agent, source))
        return "STALE", detail
    detail["rest"] = uncovered(agent, source)
    if fingerprint(source) != body.get("fingerprint"):
        detail["why"] = "its source changed after the proof was signed"
        return "STALE", detail
    return "CURRENT", detail


def proof_state(agent_id):
    """What an ADD-IN agent's status is: its signed proof, read now.

    THE SIGNED PROOF IS THE STATUS - the owner's answer on issue #913,
    2026-12-03 (row 5b-1340). Until then the status was the `Heron-Status:`
    line in the agent's `.cs` header, and `fingerprint` hashes that file, so
    editing the line to PROVEN made the very proof that justified it read
    STALE: no add-in agent could ever be promoted. Now the header line does
    not decide. An add-in agent reads PROVEN while a proof in
    brain/agent-proofs/ is signed by a person (`by:` not empty) and is
    CURRENT; anything else reads DRAFT, with the reason.

    Returns {"state": "PROVEN" or "DRAFT", "why": str, "proof": path or None}.
    """
    path = proof_path(agent_id)
    if not os.path.isfile(path):
        return {"state": "DRAFT", "why": "no signed proof", "proof": None}
    rel = os.path.relpath(path, ROOT).replace(os.sep, "/")
    body = read_yaml(path) or {}
    if not str(body.get("by") or "").strip():
        return {"state": "DRAFT", "why": "its proof is not signed",
                "proof": rel}
    verdict, detail = judge(agent_id, body)
    if verdict == "CURRENT":
        return {"state": "PROVEN",
                "why": "a current proof signed by %s on %s"
                       % (body.get("by"), body.get("date") or "?"),
                "proof": rel}
    if verdict == "NO FILE":
        return {"state": "DRAFT", "why": "nothing in revit/ claims it",
                "proof": rel}
    why = detail.get("why") or "the file it was signed on moved"
    return {"state": "DRAFT", "why": "its proof is STALE - %s" % why,
            "proof": rel}


# --------------------------------------------------------------------------
# talking to Revit

def bridges(client_id=None):
    """Every live Revit the bridge can see.

    A TOOL may import the client; `brain` may not, and docs/02 section 7 says so - which is
    the whole reason this file is in tools/ rather than brain/, following
    tools/batch-prove.py rather than inventing a new arrangement.

    WHY THE CLIENT ID IS AN ARGUMENT, AND WHY IT DEFAULTS TO A DISTINCT ONE
    ------------------------------------------------------------------------
    The lease identifies a CHAT, one per Revit process (D-22). A tool running
    under its own id is a second chat as far as Heron is concerned, so every
    request to a Revit some chat is already using comes back `session_in_use` -
    which is the lease doing exactly its job, not a fault.

    Measured 2026-09-18: nine agents in a row refused, because the chat driving
    this had bound itself to one of the two sessions moments earlier to answer
    a question about rooms.

    So `--client-id` exists. Passing the id the chat uses makes the tool the
    SAME chat rather than a competing one, and the refusals stop. It is opt-in
    and not the default, because sharing an id means a proof run can land in
    the middle of somebody's conversation with the same Revit - which is
    exactly what the lease is for. The operator decides, knowing both.
    """
    os.environ["HERON_CLIENT_ID"] = client_id or os.environ.get(
        "HERON_CLIENT_ID", "heron-prove-agent")
    import heron_bridge_client as C
    live = C.discover()[0]
    return live


def parse_args(pairs):
    """`["category=Pipes"]` to `{"category": "Pipes"}`.

    Values stay STRINGS. The bridge and the add-in already agree on how to
    read a category name or a number out of one, and guessing a type here
    would put a third opinion between them.
    """
    out = {}
    for pair in pairs or ():
        if "=" not in pair:
            raise ValueError("--arg wants KEY=VALUE, and %r has no '='." % pair)
        key, value = pair.split("=", 1)
        key = key.strip()
        if not key:
            raise ValueError("--arg %r has an empty name." % pair)
        out[key] = value
    return out


def ask(bridge, operation, op_args=None):
    """Send one operation and return the reply, or a refusal dict."""
    try:
        return bridge.request(operation, op_args=op_args or None)
    except Exception as why:                                  # noqa: BLE001
        return {"ok": False, "error": "no_answer", "message": str(why)}


def describe(reply):
    """A model, named the way every Heron answer names one.

    The size comes from whichever key the operation happens to use - `count`
    from `count_elements`, `placedElements` from the list agents. Asked in
    order rather than assumed: the first draft looked only for
    `placedElements` and printed `(? elements)` against a reply that carried
    `count = 3513`, which is a tool describing its own ignorance as the
    model's.
    """
    for key in ("count", "placedElements", "elements", "total"):
        if isinstance(reply.get(key), (int, float)):
            return "%s (%s elements)" % (reply.get("document") or "(unnamed)",
                                         "{:,}".format(reply[key]))
    return reply.get("document") or "(unnamed)"


# --------------------------------------------------------------------------
# the draft

def draft_path(agent_id):
    return os.path.join(DRAFTS, "%s.yaml" % agent_id)


def proof_path(agent_id):
    return os.path.join(PROOFS, "%s.yaml" % agent_id)


def write_draft(agent_id, draft):
    """Write a draft. Refuses any path inside revit/.

    The refusal is the point. This tool cannot promote an agent because it
    cannot reach the file that would carry the promotion - the same guarantee
    brain/heron_validate.py gets from the fragment library's layout, expressed
    here as a check because the folders do not do it for us.
    """
    path = draft_path(agent_id)
    forbidden = os.path.join(ROOT, "revit")
    if os.path.abspath(path).startswith(os.path.abspath(forbidden) + os.sep):
        raise ValueError(
            "refusing to write a draft inside revit/. This tool has no write "
            "path into the add-in, and that is what makes 'it never promotes "
            "an agent' a guarantee rather than a promise.")
    body = dict(DRAFT_HEADER)
    body.update(draft)
    wrong = unwritable(body)
    if wrong:
        raise ValueError(wrong)
    if not os.path.isdir(DRAFTS):
        os.makedirs(DRAFTS)
    with io.open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(as_yaml(body))
    return path


def as_yaml(body):
    """A small, predictable YAML writer.

    Hand-rolled rather than imported, because `yaml` is an OPTIONAL dependency
    here (requirements-optional.txt) and a proof tool that cannot run on a
    plain checkout is a proof tool nobody runs. The shape written is flat
    strings, numbers and one list - nothing that needs a real emitter.
    """
    out = []
    for key, value in body.items():
        if isinstance(value, bool):
            out.append("%s: %s" % (key, "true" if value else "false"))
        elif isinstance(value, (int, float)):
            out.append("%s: %s" % (key, value))
        elif isinstance(value, list):
            out.append("%s:" % key)
            for one in value:
                out.append("  - %s" % quoted(str(one)))
        elif value is None:
            out.append("%s: ''" % key)
        else:
            out.append("%s: %s" % (key, quoted(str(value))))
    return "\n".join(out) + "\n"


def quoted(text):
    """Single-quoted YAML, with the one escape that form needs."""
    return "'%s'" % text.replace("'", "''")


def read_yaml(path):
    """Read back what as_yaml wrote. Flat keys only, which is all this uses."""
    if not os.path.isfile(path):
        return None
    return parse_yaml(io.open(path, encoding="utf-8"))


def parse_yaml(lines):
    """The reading rules, applied to any lines.

    SPLIT OUT SO A WRITE CAN BE CHECKED BEFORE IT HAPPENS. `unwritable` below
    renders a body and reads it straight back through this, in memory, so a
    value that will not survive the round trip is caught while both copies
    still exist.

    A LINE IT DOES NOT RECOGNISE IS SKIPPED, AND THAT IS WHY THE CHECK IS
    NEEDED. The skip is right for a file a person has annotated; it is
    dangerous only because `as_yaml` can PRODUCE such a line - a value
    carrying a line break writes a second line that is not a key, so the
    value comes back truncated and nothing anywhere says so.
    """
    body = {}
    key = None
    for line in lines:
        line = line.rstrip("\n")
        if line.startswith("  - ") and key:
            body.setdefault(key, [])
            if isinstance(body[key], list):
                body[key].append(unquoted(line[4:]))
            continue
        m = re.match(r"^([A-Za-z0-9_-]+):\s*(.*)$", line)
        if not m:
            continue
        key, raw = m.group(1), m.group(2)
        body[key] = [] if raw == "" else unquoted(raw)
    return body


def unquoted(text):
    text = text.strip()
    if len(text) >= 2 and text[0] == "'" and text[-1] == "'":
        return text[1:-1].replace("''", "'")
    return text


def _as_read(value):
    """What `value` looks like once as_yaml has written it and read_yaml read it."""
    if isinstance(value, list):
        return [str(one) for one in value]
    if value is None:
        return ""
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, (int, float)):
        return str(value)
    return str(value)


def unwritable(body):
    """The first field that would not survive being written and read back.

    IN MEMORY, AND BEFORE ANYTHING IS WRITTEN OR DELETED. `quoted` escapes
    the apostrophe that single-quoted YAML needs and nothing else, so a value
    carrying a LINE BREAK writes a second line that `parse_yaml` does not
    recognise - and a line it does not recognise is skipped.

    MEASURED 2026-09-22, signing a real draft with `--by "Ajmal<newline>PS"`:
    the tool printed `signed by Ajmal / PS`, exited 0, wrote `by: 'Ajmal` into
    the proof, AND DELETED THE DRAFT. The signature is the scarcest input this
    library has; that run spent one on a record that cannot be made again
    without two Revit sessions and the two models they had open.

    Worse, the second line can be a KEY. `--by "Ajmal<newline>heron-status:
    PROVEN"` put `PROVEN'` into the proof's own status, three lines below
    where `cmd_accept` had deliberately set DRAFT and printed *"Promoting it
    is a separate, deliberate act."*

    Nothing here guesses at an escape. A value this writer cannot represent
    is refused by name, which is the honest half of a small writer.
    """
    back = parse_yaml(as_yaml(body).split("\n"))
    for key, value in body.items():
        if back.get(key) != _as_read(value):
            return ("%r cannot be written to this file as given. It goes in "
                    "as %r and reads back as %r - so the record would not say "
                    "what you typed. Nothing was written."
                    % (key, value, back.get(key)))
    return None


# --------------------------------------------------------------------------
# commands

def cmd_sessions(args):
    """What Revit sessions are visible, and what each has open."""
    live = bridges(args.client_id)
    if not live:
        w("No Revit is connected. Open one and click the Heron button.\n")
        return 1
    w("\n%d Revit session(s) connected:\n\n" % len(live))
    for b in live:
        reply = ask(b, "count_elements")
        if reply.get("ok"):
            w("  %-10s %s\n" % (getattr(b, "pid", "?"), describe(reply)))
        else:
            w("  %-10s %s - %s\n" % (getattr(b, "pid", "?"),
                                     reply.get("error"),
                                     (reply.get("message") or "")[:70]))
    w("\nTracking needs TWO, with DIFFERENT models open.\n")
    return 0


def cmd_track(args):
    """Run one agent against two models - or three - and draft the proof."""
    agents = registry_agents()
    if args.agent not in agents:
        w("'%s' is not in %s. An agent starts as a row there.\n"
          % (args.agent, os.path.relpath(REGISTRY, ROOT)))
        return 1

    source = source_of(args.agent, getattr(args, "operation", None))
    if source is None:
        w("Nothing in revit/Heron.Revit.Addin/ claims '%s', so there is no\n"
          "add-in agent to prove. This tool is for the add-in half only.\n"
          % args.agent)
        return 1

    # A THIRD MODEL, FOR AN AGENT THAT READS THE WHOLE MODEL (row 5b-2195).
    # D-53 asks the answer to follow the input across SEVERAL inputs, and the
    # fragment gate refuses fewer than three. `vary` gives an agent that takes
    # an argument its third input; an agent that reads the whole model has no
    # argument to vary, so its third input is a third model. Optional: left
    # out, `track` runs and drafts exactly as it did.
    third_id = getattr(args, "third", None)
    wanted = [args.first, args.second] + ([third_id] if third_id else [])
    if len(set(str(x) for x in wanted)) != len(wanted):
        w("The same session is named twice. Each model is a different "
          "session.\nNothing was drafted.\n")
        return 1

    live = {str(getattr(b, "pid", "")): b for b in bridges(args.client_id)}
    for want in wanted:
        if str(want) not in live:
            w("No connected Revit has session %s. `sessions` lists them.\n" % want)
            return 1

    first, second = live[str(args.first)], live[str(args.second)]
    third = live[str(third_id)] if third_id else None

    # THE MODEL IS NAMED WITH ITS SIZE, WHATEVER OPERATION WAS RUN.
    #
    # The fragment proofs record `model: PIPE (3,332 elements), Revit 2020,
    # session 8084` - the size is part of naming WHICH model, because two
    # files can share a title and a proof against the wrong one is worse than
    # no proof. Most list agents report their own element count, but
    # `list_rooms` reports rooms, so asking the operation alone produced
    # `test projject (size not reported elements)`. One extra cheap call, and
    # the record names the model properly every time.
    where_a = describe(ask(first, "count_elements"))
    where_b = describe(ask(second, "count_elements"))
    where_c = describe(ask(third, "count_elements")) if third else None

    # THE SAME ARGUMENTS GO TO BOTH MODELS, AND THAT IS THE WHOLE POINT.
    #
    # Tracking asks whether the ANSWER follows the MODEL. Varying the input
    # between the two runs would let a different answer come from the
    # different input rather than from the different model, which is the one
    # thing this file exists to rule out. So `--arg` is parsed once and sent
    # twice, unchanged.
    #
    # WHY IT EXISTS. `track` sent a bare operation, and three operations
    # refuse without an argument - `read_parameters` answers `no_category`,
    # `select_by_category` answers `operation_failed`. Measured 2026-09-19:
    # HERON-REVIT-PAR-011 could not be tracked at all, then moved 0 -> 2
    # elements and 0 -> 99 parameters the moment `category=Pipes` was handed
    # to it by hand. The agent was never the problem; there was no box to
    # type in.
    try:
        op_args = parse_args(args.arg)
    except ValueError as why:
        w("%s\n" % why)
        w("Nothing was drafted.\n")
        return 1

    a = ask(first, args.operation, op_args)
    b = ask(second, args.operation, op_args)
    c = ask(third, args.operation, op_args) if third else None

    runs = [("first", a, args.first), ("second", b, args.second)]
    if third:
        runs.append(("third", c, third_id))
    for label, reply, session in runs:
        if not reply.get("ok"):
            w("The %s run (session %s) was refused: %s - %s\n"
              % (label, session, reply.get("error"),
                 (reply.get("message") or "")[:100]))
            w("Nothing was drafted.\n")
            return 1

    # THE ONE REFUSAL THAT MATTERS. Two readings of the SAME model prove
    # nothing at all about whether the answer follows the input - they are one
    # case run twice, and a fragment that succeeds while doing nothing passes
    # ten runs and a thousand.
    names = [(r.get("document") or "?") for _, r, _ in runs]
    if len(set(names)) != len(names):
        w("Two sessions have the SAME model open (%s).\n"
          % ", ".join(names))
        w("Tracking needs two DIFFERENT models: the whole argument is that the\n"
          "answer MOVED to match the input. Two readings of one model cannot\n"
          "show that. Nothing was drafted.\n")
        return 1

    moved, same = compare(a, b)
    # THE THIRD MODEL IS READ AGAINST BOTH OTHERS. An answer that moved
    # between the first two but came back on the third as a copy of one of
    # them is the case a third model exists to catch.
    moved_ac, same_ac = compare(a, c) if third else ([], [])
    moved_bc, same_bc = compare(b, c) if third else ([], [])

    gaps = []
    if third and not (moved_ac and moved_bc):
        gaps.append(
            "THE THIRD MODEL DID NOT MOVE THE ANSWER: against the %s model "
            "every comparable number is identical. Three models were run but "
            "only two different answers came back, so this is the evidence of "
            "two models, not three"
            % ("first" if not moved_ac else "second"))

    # THIN TRACKING IS NOT STRONG TRACKING, AND THE FIRST VERSION OF THIS FILE
    # COULD NOT TELL THEM APART.
    #
    # Proved against LVL-027 on 2026-09-18: one number moved (onNoLevel, 3,497
    # -> 3,529) and FIVE held the same, because both models happen to hold two
    # levels and no grids. The draft read as a clean result. It is not one - an
    # agent that reported a constant `levelCount: 2` whatever it was handed
    # would produce exactly that row, and the single moving number is the only
    # thing standing between this evidence and no evidence at all.
    #
    # No threshold is invented. The RATIO is stated and the reader judges,
    # because how much movement is enough depends on the two models somebody
    # chose - which is a fact about the arrangement, not about the agent.
    if moved and len(moved) < len(same):
        gaps.append(
            "TRACKING IS THIN: %d number(s) moved and %d held the same. The "
            "ones that held are consistent with an agent reading the model AND "
            "with one that ignores it, so the argument rests on the %d that "
            "moved. Two models with more between them would carry it further"
            % (len(moved), len(same), len(moved)))

    if not moved:
        gaps.append(
            "NOTHING MOVED between the first two models - every comparable number is "
            "identical. That is not a pass: it is what an agent falling back to "
            "a cached document or the active view would also produce. Either "
            "the two models genuinely hold the same counts, in which case a "
            "third model is needed, or the agent is not reading the one it was "
            "given")
    gaps.append(
        "a negative case in D-30's original sense was not run, and could not "
        "be: this agent describes whatever model it is handed, so no input "
        "makes it correctly return nothing. D-53 tracking is the substitute "
        "and it is what the two runs above are")
    # EVERY FILE CLAIMING THE AGENT IS FINGERPRINTED (row 5b-1552), so no
    # file goes unwatched and there is no ONE FILE gap to carry any more.
    whole, every = fingerprint_all(args.agent)

    draft = {
        "agent": args.agent,
        "name": agents[args.agent],
        "operation": args.operation,
        # THE ARGUMENTS ARE PART OF THE TEST AND WERE MISSING FROM IT.
        # `--arg category=Ducts` decides what the agent is even asked about,
        # and a proof recording only the operation cannot be reproduced or
        # judged: a later run against a different category would be
        # indistinguishable from this one. Recorded as it was typed.
        "arguments": ", ".join("%s=%s" % (k, v)
                               for k, v in sorted(op_args.items())) or "(none)",
        "date": datetime.date.today().isoformat(),
        "by": "",
        "source": os.path.relpath(source, ROOT).replace(os.sep, "/"),
        "sources": every,
        "fingerprint": whole,
        "first_model": "%s, %s, session %s" % (
            where_a, release_of(first) or "release not reported", args.first),
        "second_model": "%s, %s, session %s" % (
            where_b, release_of(second) or "release not reported", args.second),
        "releases": ", ".join(sorted({release_of(s) for s in
                                      (first, second, third)
                                      if s is not None and release_of(s)}))
                    or NOT_ESTABLISHED,
        "moved": ", ".join("%s: %s -> %s" % (k, x, y) for k, x, y in moved[:12])
                 or NOT_ESTABLISHED,
        "held_same": ", ".join("%s: %s" % (k, v) for k, v in same[:8]) or "(none)",
    }
    if third:
        draft["third_model"] = "%s, %s, session %s" % (
            where_c, release_of(third) or "release not reported", third_id)
        draft["moved_first_third"] = ", ".join(
            "%s: %s -> %s" % (k, x, y) for k, x, y in moved_ac[:12]) \
            or NOT_ESTABLISHED
        draft["moved_second_third"] = ", ".join(
            "%s: %s -> %s" % (k, x, y) for k, x, y in moved_bc[:12]) \
            or NOT_ESTABLISHED
    draft["gaps"] = gaps
    path = write_draft(args.agent, draft)
    w("\nDrafted %s\n" % os.path.relpath(path, ROOT).replace(os.sep, "/"))
    w("  %d number(s) moved, %d held the same.\n" % (len(moved), len(same)))
    if third:
        w("  third model: %d moved against the first, %d against the second.\n"
          % (len(moved_ac), len(moved_bc)))
    w("\nRead it, then sign it under your own name:\n")
    w("  python tools/prove-agent.py accept %s --by \"Your Name\"\n" % args.agent)
    w("\nA draft is not a proof. The last step is a judgement no machine makes.\n")
    return 0


# Keys that are the ENVELOPE rather than the answer. `document` is the model's
# own name - the input - and counting it would make every run pass.
ENVELOPE = ("ok", "document", "projectKey", "reads", "placedElements")

# `elements` is skipped ONLY where it is the scalar total, never where it is the
# answer itself. It sat in ENVELOPE unconditionally until 2026-09-19, which was
# right while this function read numbers only and wrong the moment it started
# descending into lists: `read_parameters` and `list_groups` BOTH return their
# per-element answer under that exact name, so two models with equal totals and
# completely different contents compared as "nothing moved". A skip inherited
# from the old behaviour, quietly cancelling the new one.
SCALAR_ONLY_SKIP = ("elements",)

# How far into a list to look, and how many of its items. A reply that lists
# 3,000 elements should not produce 3,000 rows of evidence; the first few
# settle the question, and the LENGTH of the list is compared whatever it is.
LIST_ITEMS = 5


def _scalars(item, prefix, into_moved, into_same, other):
    """Compare one list item's own fields against the matching item.

    NAMES COUNT HERE, AND THEY DO NOT AT THE TOP LEVEL. The distinction is
    not a fudge: at the top level a string is nearly always the document
    name, which is what was ASKED. Inside a list it is a thing the agent
    FOUND in the model, which is what was ANSWERED. `linkedCad[0].name`
    is the answer and nothing else.
    """
    if not isinstance(item, dict) or not isinstance(other, dict):
        if item != other:
            into_moved.append((prefix, item, other))
        else:
            into_same.append((prefix, item))
        return
    for key in sorted(set(item) & set(other)):
        x, y = item.get(key), other.get(key)
        if isinstance(x, bool) or isinstance(y, bool):
            continue
        if not isinstance(x, (int, float, str)) or not isinstance(y, (int, float, str)):
            continue
        where = "%s.%s" % (prefix, key)
        if x != y:
            into_moved.append((where, x, y))
        else:
            into_same.append((where, x))


def compare(a, b):
    """Which answers moved between two replies, and which did not.

    TOP LEVEL: only NUMBERS, and only keys both replies carry. A string that
    differs up here is usually the document name, which is the input rather
    than the answer, and counting it as movement would make every run pass.

    INSIDE A LIST: the length, and then each item's own numbers AND names.
    Added 2026-09-19, because reading only the top level was quietly losing
    two agents that plainly do read the model:

      IMP-019   `linkedCadCount` is 1 in both models, so nothing moved - while
                `linkedCad[0].name` held `box.dwg` against
                `Project1 - Section - Section 1.dwg`. The count of one CAD
                link against one CAD link was the only thing this function
                was allowed to see.

      LVL-027   both models hold two levels named the same at the same
                elevations, so every top-level number held but `onNoLevel`.
                Inside `levels[]`: 8 and 8 elements against 29 and 7. The
                per-level counts are the agent's actual answer, and they move
                in BOTH directions at once - which is harder to fake than a
                single total, not easier.

    A list is compared POSITIONALLY, and that is a real limit rather than an
    oversight: two models may list the same things in a different order, and
    a positional comparison would call that movement. It is the right default
    because every reply seen so far sorts its list, and because the failure
    mode is a draft that looks STRONGER than it is - so the gap text, and a
    person, still have to read it. Row T1 of docs/NEEDS-CHECKING.md.
    """
    moved, same = [], []
    for key in sorted(set(a) & set(b)):
        if key in ENVELOPE:
            continue
        x, y = a.get(key), b.get(key)
        if isinstance(x, bool) or isinstance(y, bool):
            continue
        if key in SCALAR_ONLY_SKIP and not (isinstance(x, list)
                                            and isinstance(y, list)):
            continue

        if isinstance(x, list) and isinstance(y, list):
            where = "%s[]" % key
            if len(x) != len(y):
                moved.append((where, len(x), len(y)))
            else:
                same.append((where, len(x)))
            for i in range(min(len(x), len(y), LIST_ITEMS)):
                _scalars(x[i], "%s[%d]" % (key, i), moved, same, y[i])
            continue

        if not isinstance(x, (int, float)) or not isinstance(y, (int, float)):
            continue
        if x != y:
            moved.append((key, x, y))
        else:
            same.append((key, x))
    return moved, same



# --------------------------------------------------------------------------
# varying the ARGUMENT instead of the model

MIN_TRACKING_ROWS = 3

# Numbers in a reply that ECHO THE REQUEST rather than describe what was
# found, per operation - read off the add-in's own source, never guessed.
# `select_by_category` answers `categories` with how many category names the
# request held (`wanted.Count` in RevitOperations.cs), so a category the model
# has none of answers `categories: 1, selected: 0`. The empty test below asked
# every number to be zero, never saw that as empty, and HERON-REVIT-SEL-008's
# signed proof says no input came back empty when three did (row 5b-1339).
# An echoed number stays in the tracking row as evidence; it only cannot make
# an answer non-empty. An operation not named here is judged on every number,
# as before.
REQUEST_ECHO = {
    "select_by_category": ("categories",),
}


def empty_answer(operation, numbers):
    """True when nothing in a reply's numbers says something was found.

    `numbers` are the reply's numeric keys outside the envelope. A reply with
    none, or whose only numbers echo the request, is empty; otherwise every
    number left must be zero.
    """
    echo = REQUEST_ECHO.get(operation, ())
    found = [v for k, v in numbers.items() if k not in echo]
    return all(v == 0 for v in found)


def cmd_vary(args):
    """Run one agent on ONE model across several values of one argument.

    WHY THIS EXISTS, AND IT IS NOT A CONVENIENCE.

    `track` proves an agent reads the model by opening two models and asking
    whether the answer moved. It takes exactly two, and on 2026-09-19 nine
    agents were signed on that basis - while `brain/heron_validate.py`, judging
    the SAME decision for a fragment, refuses two in these words:

        "the tracking set has only 2 row(s). D-53 asks for the answer to
         follow the input across SEVERAL different inputs; two cannot
         show that."

    One decision, two tools, two different bars, and nothing comparing them.
    A review found it; the seven signatures that rest on the lower bar are a
    separate question from this code.

    THE INPUT IS NOT ALWAYS THE MODEL. For an agent driven by an argument -
    `read_parameters` with a category, `select_by_category` with a category -
    the thing D-53 calls the input is the ARGUMENT. Varying it across three
    values on one model is a truer reading of "the answer follows the input"
    than opening a third file, and it needs no second Revit, which matters on
    a machine where the other session belongs to somebody else.

    IT ALSO SETTLES THE OTHER HALF. `track`'s draft says no input makes these
    agents correctly return nothing - and that is false for exactly this
    family: a category the model has none of returns an honest empty answer.
    That is D-30's negative leg, and it was sitting one argument away the
    whole time. Include such a value and the draft records it as one.
    """
    agents = registry_agents()
    if args.agent not in agents:
        w("'%s' is not in %s. An agent starts as a row there.%s"
          % (args.agent, os.path.relpath(REGISTRY, ROOT), "\n"))
        return 1
    source = source_of(args.agent, getattr(args, "operation", None))
    if not source:
        w("No add-in source declares %s.%s" % (args.agent, "\n"))
        return 1

    values = [v.strip() for v in args.arg_values.split(",") if v.strip()]
    if len(values) < MIN_TRACKING_ROWS:
        w("--arg-values has %d value(s). D-53 asks for the answer to follow "
          "the input across SEVERAL different inputs, and this file reads "
          "that as at least %d - the same number brain/heron_validate.py "
          "enforces for a fragment.%s"
          % (len(values), MIN_TRACKING_ROWS, "\n"))
        return 1

    live = dict((str(getattr(b, "pid", "")), b) for b in bridges(args.client_id))
    if str(args.session) not in live:
        w("No Revit session %s. Connected: %s%s"
          % (args.session, ", ".join(sorted(live)) or "(none)", "\n"))
        return 1
    bridge = live[str(args.session)]
    where = describe(ask(bridge, "count_elements"))

    rows, refusals, empty = [], [], []
    for value in values:
        reply = ask(bridge, args.operation, {args.arg_name: value})
        if not reply.get("ok"):
            refusals.append((value, reply.get("error"),
                             (reply.get("message") or "")[:90]))
            continue
        numbers = dict((k, v) for k, v in reply.items()
                       if isinstance(v, (int, float))
                       and not isinstance(v, bool) and k not in ENVELOPE)
        rows.append({"input": "%s=%s" % (args.arg_name, value),
                     "value": ", ".join("%s: %s" % (k, numbers[k])
                                        for k in sorted(numbers)) or "(nothing numeric)"})
        if empty_answer(args.operation, numbers):
            empty.append(rows[-1]["input"])

    for value, error, message in refusals:
        w("  %s=%s was REFUSED: %s - %s%s"
          % (args.arg_name, value, error, message, "\n"))
    if len(rows) < MIN_TRACKING_ROWS:
        w("Only %d value(s) ran. A refused value is not a tracking row - it "
          "shows the agent never looked, not that it looked and found "
          "nothing. Nothing was drafted.%s" % (len(rows), "\n"))
        return 1

    distinct = set(r["value"] for r in rows)
    gaps = []
    if len(distinct) < 2:
        gaps.append(
            "EVERY value came back the same. An agent ignoring its input "
            "produces exactly that, which is what tracking exists to rule "
            "out - vary the input until the answer moves")
    if empty:
        gaps.append(
            "D-30's NEGATIVE LEG WAS RUN AND IS RECORDED: %s returned an "
            "empty answer, so this agent does have an input that makes it "
            "correctly return nothing. That is a real negative case and not "
            "a D-53 substitute" % empty[0])
    else:
        gaps.append(
            "no input in this set came back empty, so D-30's negative leg is "
            "met by D-53 tracking rather than by an empty case. If the model "
            "has a value of this argument it holds none of, adding it would "
            "be stronger")
    # EVERY FILE CLAIMING THE AGENT IS FINGERPRINTED (row 5b-1552), so no
    # file goes unwatched and there is no ONE FILE gap to carry any more.
    whole, every = fingerprint_all(args.agent)

    draft = {
        "agent": args.agent,
        "name": agents[args.agent],
        "operation": args.operation,
        "arguments": "%s varied across %s" % (args.arg_name, ", ".join(values)),
        "date": datetime.date.today().isoformat(),
        "by": "",
        "source": os.path.relpath(source, ROOT).replace(os.sep, "/"),
        "sources": every,
        "fingerprint": whole,
        "first_model": "%s, %s, session %s" % (
            where, release_of(bridge) or "release not reported", args.session),
        "releases": release_of(bridge) or NOT_ESTABLISHED,
        "second_model": "(not used - the INPUT was varied, not the model)",
        "moved": "; ".join("%s -> %s" % (r["input"], r["value"]) for r in rows),
        "held_same": "(n/a - this is an input-varied tracking set)",
        "tracking": rows,
        "gaps": gaps,
    }
    path = write_draft(args.agent, draft)
    w("%sDrafted %s%s" % ("\n", os.path.relpath(path, ROOT).replace(os.sep, "/"), "\n"))
    w("  %d input(s) ran, %d distinct answer(s).%s" % (len(rows), len(distinct), "\n"))
    for r in rows:
        w("    %-28s %s%s" % (r["input"], r["value"][:80], "\n"))
    w("%sRead it, then sign it under your own name:%s" % ("\n", "\n"))
    w("  python tools/prove-agent.py accept %s --by \"Your Name\"%s" % (args.agent, "\n"))
    return 0


def cmd_review(args):
    """Read a draft, gaps first."""
    if not os.path.isdir(DRAFTS):
        w("No drafts. Run `track` first.\n")
        return 0
    names = sorted(n[:-5] for n in os.listdir(DRAFTS) if n.endswith(".yaml"))
    if args.agent:
        names = [n for n in names if n == args.agent]
        if not names:
            w("No draft for %s.\n" % args.agent)
            return 1
    if not names:
        w("No drafts. Run `track` first.\n")
        return 0
    for name in names:
        body = read_yaml(draft_path(name))
        w("\n%s  %s\n" % (name, body.get("name", "")))
        w("  operation   %s\n" % body.get("operation"))
        w("  first       %s\n" % body.get("first_model"))
        w("  second      %s\n" % body.get("second_model"))
        if body.get("third_model"):
            w("  third       %s\n" % body.get("third_model"))
            w("  1st->3rd    %s\n" % body.get("moved_first_third"))
            w("  2nd->3rd    %s\n" % body.get("moved_second_third"))
        w("  moved       %s\n" % body.get("moved"))
        w("  held same   %s\n" % body.get("held_same"))
        gaps = body.get("gaps") or []
        w("  gaps        %d\n" % len(gaps))
        for one in gaps:
            w("      - %s\n" % one)
        w("  signed by   %s\n" % (body.get("by") or "NOBODY YET"))
    w("\nRead `gaps` first. A draft with gaps is a job half done.\n")
    return 0


def cmd_accept(args):
    """Sign a draft into a proof. The name is the signature."""
    body = read_yaml(draft_path(args.agent))
    if body is None:
        w("No draft for %s. Run `track` first.\n" % args.agent)
        return 1
    if not args.by.strip():
        w("--by is empty. D-30 records a proof under a person's NAME, not a "
          "tick.\n")
        return 1

    body["by"] = args.by.strip()
    body["date"] = datetime.date.today().isoformat()
    # The RECORD file's own header, not the agent's status - the agent's
    # status is read from this record by proof_state (row 5b-1340).
    body["heron-status"] = "DRAFT"

    # REFUSE BEFORE ANYTHING MOVES. The draft below is deleted on the way
    # out, so a write that quietly mangles a field would take the evidence
    # with it - and a signature is not something a person can simply give
    # again, because the two models it was given against have moved on.
    wrong = unwritable(body)
    if wrong:
        w("%s\n" % wrong)
        w("The draft is untouched. Sign it again with a name this file can "
          "write.\n")
        return 1

    if not os.path.isdir(PROOFS):
        os.makedirs(PROOFS)
    with io.open(proof_path(args.agent), "w", encoding="utf-8",
                 newline="\n") as fh:
        fh.write(as_yaml(body))

    # AND READ THE FILE ON DISK BACK BEFORE DESTROYING THE OTHER COPY. The
    # guard above rules out what this writer cannot represent; this rules out
    # everything else - a short write, a full disk, an encoding the platform
    # would not take.
    back = read_yaml(proof_path(args.agent))
    if not back or back.get("by") != body["by"]:
        w("The proof was written but does not read back as signed by %r.\n"
          % body["by"])
        w("The draft is untouched, so nothing is lost. Look at %s.\n"
          % os.path.relpath(proof_path(args.agent), ROOT).replace(os.sep, "/"))
        return 1

    os.remove(draft_path(args.agent))

    w("\nRecorded %s\n"
      % os.path.relpath(proof_path(args.agent), ROOT).replace(os.sep, "/"))
    w("  signed by %s\n" % body["by"])
    w("\nThe draft is gone - one fact, one home.\n")
    # THE SIGNED PROOF IS THE STATUS since 2026-12-03 (row 5b-1340): the
    # agent's `.cs` header is not edited, by this tool or by hand, and the
    # register reads PROVEN for as long as this proof stays current.
    state = proof_state(args.agent)
    w("The agent now reads %s in the register (%s). Its `.cs` header is not\n"
      "edited: the signed proof is the status, and it lasts while the proof\n"
      "stays current - `python tools/prove-agent.py check`.\n"
      % (state["state"], state["why"]))
    return 0


def cmd_check(_args):
    """Which recorded proofs have gone stale."""
    if not os.path.isdir(PROOFS):
        w("No proofs recorded yet.\n")
        return 0
    stale, fine, missing, partial, orphaned, why = [], [], [], [], {}, {}
    for name in sorted(os.listdir(PROOFS)):
        if not name.endswith(".yaml"):
            continue
        agent = name[:-5]
        body = read_yaml(proof_path(agent))
        verdict, detail = judge(agent, body)
        if verdict == "NO FILE":
            missing.append(agent)
            continue
        if detail["orphaned"]:
            orphaned[agent] = detail["orphaned"]
        if verdict == "STALE":
            stale.append(agent)
            why[agent] = detail["why"]
        else:
            fine.append(agent)
        if detail["rest"] and not detail["orphaned"]:
            partial.append((agent, detail["read_as"], body.get("operation"),
                            detail["rest"]))
    w("\n%d proof(s): %d current, %d STALE, %d whose source is gone\n"
      % (len(fine) + len(stale) + len(missing), len(fine), len(stale),
         len(missing)))
    for agent in stale:
        if agent in orphaned:
            recorded, became, now_claim = orphaned[agent]
            w("  STALE    %s - the file it was signed on, %s, %s; %s claim%s "
              "the agent now, and no signed proof is of %s\n"
              % (agent, recorded, became, ", ".join(now_claim),
                 "s" if len(now_claim) == 1 else "",
                 "it" if len(now_claim) == 1 else "them"))
            continue
        w("  STALE    %s - %s\n"
          % (agent, why.get(agent) or "its source changed after the proof "
             "was signed"))
    for agent in missing:
        w("  NO FILE  %s - nothing in revit/ claims it any more\n" % agent)
    # NOT A VERDICT, AND IT MOVES NO EXIT CODE. A fingerprint is of one file;
    # an agent several files claim is only partly watched, and a reader told
    # "current" is owed the names of the files nobody is watching.
    for agent, signed, operation, rest in partial:
        w("  ONE FILE %s - `%s` was signed on %s; %s also claim%s this agent, "
          "and a change there does not show here\n"
          % (agent, operation or "?", signed, ", ".join(rest),
             "s" if len(rest) == 1 else ""))
    if stale or missing:
        w("\nA stale proof is not a wrong answer - it is an answer about code "
          "that has since moved on.\n")
        return 1
    return 0


def main(argv=None):
    parser = argparse.ArgumentParser(
        description="Prove an add-in agent against real models, D-53 tracking.")
    sub = parser.add_subparsers(dest="command")

    sessions = sub.add_parser("sessions",
                              help="what Revit sessions are visible")
    sessions.add_argument("--client-id", default=None,
                          help="identify as this chat - see bridges()")

    track = sub.add_parser("track", help="run one agent against two models, or three")
    track.add_argument("agent")
    track.add_argument("--operation", required=True,
                       help="the add-in operation, e.g. list_levels")
    track.add_argument("--first", required=True, help="first session id")
    track.add_argument("--second", required=True, help="second session id")
    track.add_argument("--third", default=None,
                       help="third session id - a third model, for an agent "
                            "that reads the whole model (D-53, NEEDS-CHECKING U6)")
    track.add_argument("--arg", action="append", default=[], metavar="KEY=VALUE",
                       help="an operation argument, repeatable. The SAME "
                            "arguments go to both models - see cmd_track()")
    track.add_argument("--client-id", default=None,
                       help="identify as this chat, so a Revit the chat is "
                            "already using does not refuse. See bridges()")

    review = sub.add_parser("review", help="read drafts, gaps first")
    review.add_argument("agent", nargs="?")

    accept = sub.add_parser("accept", help="sign a draft into a proof")
    accept.add_argument("agent")
    accept.add_argument("--by", required=True, help="your name - the signature")

    vary = sub.add_parser(
        "vary", help="run one agent on ONE model across several values of one "
                     "argument - D-53 tracking where the INPUT is the argument")
    vary.add_argument("agent")
    vary.add_argument("--operation", required=True,
                      help="the add-in operation, e.g. read_parameters")
    vary.add_argument("--session", required=True,
                      help="which Revit. One is enough - the model does not vary")
    vary.add_argument("--arg-name", required=True, metavar="KEY",
                      help="the argument to vary, e.g. category")
    vary.add_argument("--arg-values", required=True, metavar="A,B,C",
                      help="at least three values, comma separated. Include one "
                           "the model has none of and D-30's negative leg is "
                           "recorded as a real empty case")
    vary.add_argument("--client-id", default=None,
                      help="identify as this chat. See bridges()")

    sub.add_parser("check", help="which recorded proofs have gone stale")

    args = parser.parse_args(argv)
    if not args.command:
        parser.print_help()
        return 0
    return {
        "sessions": cmd_sessions,
        "track": cmd_track,
        "vary": cmd_vary,
        "review": cmd_review,
        "accept": cmd_accept,
        "check": cmd_check,
    }[args.command](args)


def hand_back():
    """Free the models this command held, the way the bridge client's own
    command line does (`hand_back_models`, D-141).

    Each run of this tool is a conversation of its own, so a model it asked
    about stayed held until the add-in's quiet timeout and the NEXT command
    was refused *"in use by another chat"* - by this one (row 5b-1338). The
    client's rule is kept whole: with HERON_CONVERSATION_ID set the
    conversation is borrowed and nothing is handed back, and only Revits this
    process asked about a model are told. A run that never opened a bridge
    has nothing to give back.
    """
    client = sys.modules.get("heron_bridge_client")
    if client is not None and callable(getattr(client, "hand_back_models", None)):
        client.hand_back_models()


def run(argv=None):
    """main(), then hand back what it held - however it ended."""
    try:
        return main(argv)
    finally:
        hand_back()


if __name__ == "__main__":
    sys.exit(run())
