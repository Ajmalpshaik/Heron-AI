#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Every value a caller types anywhere in the library has a hint, and no hint
offers a way to type something Revit refuses. Needs no Revit.

    python tests/test_how_to_type.py

WHY. `how_to_type` is the one copy of "what to write in this blank" - the
server prints it beside every value heron_resolve says a caller supplies, and
tools/generate-jobs.py prints it in every job file. Measured on 2026-09-22
across all 765 caller-supplied values, 58 distinct types:

  - 14 types got NO hint, including `double` (102 values) and `int` (27),
    where a modeller types "250mm" and FromRequest refuses it.
  - FOUR got a WRONG one. `IList<Reference>`, `IList<Color>` and both
    request-sourced dictionaries matched the generic list rule and were told
    "comma separated". Revit refuses a Reference by name, and splits the other
    three on SEMICOLONS - so following the hint was the one way guaranteed to
    fail.

The existing check in test_generate_jobs.py names five hand-picked shapes. A
hand-picked list is how the other 53 went unexamined.

WHAT IT PROVES
  1. Every caller-supplied type in the library has a hint, OR is named in
     NO_HINT_ON_PURPOSE with a reason. Read through heron_bridge_client's
     fragment_needs - the reader the server uses, which
     test_fragment_needs_reader.py already holds against PyYAML - so this is
     not a second parser with its own opinion of what a need is.
  2. Every type Revit refuses says CANNOT BE TYPED and never offers a
     separator. The refusals come from receivable() in generate-jobs.py, whose
     RECEIVABLE list test_generate_jobs.py already checks against the C#.
  3. The three semicolon-shaped types say SEMICOLONS and not "comma separated"
     - and the two dictionary hints carry NamedValues' OWN example strings,
     read out of RevitFragment.cs, so the hint and the refusal cannot disagree.
  4. The plain-value traps carry FromRequest's own words: "250, not 250mm" is
     read out of the C# and required in both number hints.
  5. Every NO_HINT_ON_PURPOSE entry has a reason AND still returns no hint, so
     the list cannot keep a type that has since been given one.
  6. brain/, mcp/server/ and mcp/client/ share no module name. heron_brain.py
     puts brain/ at sys.path[0], so a shared name is silently shadowed - the
     import succeeds, binds the wrong module and fails one layer later. It
     happened on 2026-09-22 to a module called heron_contract.
  7. The two guards closed PR #289 carried and nothing on main held: the
     override hint names every setting the add-in's own refusal lists (read
     out of RevitFragment.cs, not retyped), and heron_resolve reports an
     unreadable contract rather than printing it as nothing to type.
  8. A plain `Element` need is told what the add-in accepts for its NAME:
     `selected` for one particular element, a type by name only where the
     name ends the way IsTypeNeedName says a type's does - both read out of
     RevitFragment.cs - checked for every such need in the library, through
     heron_resolve's own contract block and generate-jobs' job lines, the two
     places the hint is printed. FRAGMENT-ISSUES row 5b-190.
 10. The note a card's author wrote above a need reaches the caller - under
     its row in heron_resolve's block, and under a refusal for values left
     out - so a `string` like an extrusion's profile is never just "string".
     FRAGMENT-ISSUES 5b-397.
  9. An `ElementId` need is told what the add-in accepts for its NAME: a name
     only where OneIdNamed has a rule for it, and otherwise CANNOT BE TYPED BY
     NAME and what binds anyway - a blank or `none` for one id, `selected` or
     a blank for a list. The table and those answers are read out of
     RevitFragment.cs, and every id need in the library is checked through
     how_to_type and heron_resolve's own contract block, and generate-jobs'
     printer is handed a made-up fragment holding each kind. The brain holds
     the one reader of the table and generate-jobs asks it. FRAGMENT-ISSUES
     row 5b-191.

WHAT IT CANNOT DO
  It does not prove a hint is TRUE beyond the strings it reads out of the C#.
  FromRequest is the authority and needs Revit to run. A refusal whose wording
  disagrees with a hint is a bug in how_to_type, not in whoever typed it.

  Clause 3 names its three types by hand. A NEW semicolon-shaped type would
  pass clause 1 on any non-empty hint, including a wrong "comma separated".
  Deriving the separator from the C# was considered and rejected: the split
  hides behind five different helper methods, and a parser that misread one
  would be a false green with a confident name.
"""

import importlib.util
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "tools"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

REVIT_FRAGMENT = os.path.join(ROOT, "revit", "Heron.Revit.Addin",
                              "RevitFragment.cs")
FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def load_generate_jobs():
    spec = importlib.util.spec_from_file_location(
        "generate_jobs", os.path.join(ROOT, "tools", "generate-jobs.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def caller_types(client):
    """Every caller-supplied type in the library, spaces stripped the way
    FromRequest strips them, with one fragment that asks for each."""
    found = {}
    fragments = os.path.join(ROOT, "brain", "fragments")
    for name in sorted(os.listdir(fragments)):
        needs = client.fragment_needs(
            os.path.join(fragments, name, "fragment.yaml")) or []
        for need in needs:
            if need.get("source") == "request":
                kind = (need.get("type") or "").replace(" ", "")
                found.setdefault(kind, name)
    return found


def modules(*parts):
    where = os.path.join(ROOT, *parts)
    return set(f[:-3] for f in os.listdir(where)
               if f.endswith(".py") and not f.startswith("__"))


def plain_element_needs(client):
    """(folder, need name, capability) for every caller-supplied need declared
    exactly `Element`. The capability is the folder in upper case, which is
    the naming rule heron_fragment's validator enforces."""
    found = []
    fragments = os.path.join(ROOT, "brain", "fragments")
    for name in sorted(os.listdir(fragments)):
        needs = client.fragment_needs(
            os.path.join(fragments, name, "fragment.yaml")) or []
        for need in needs:
            if (need.get("source") == "request"
                    and (need.get("type") or "").replace(" ", "") == "Element"):
                found.append((name, need.get("name"),
                              name.upper().replace("-", "_")))
    return found


def id_needs(client):
    """(folder, need name, type, capability) for every caller-supplied need
    whose type is an `ElementId` or a list of them - the shapes how_to_type's
    id rule answers."""
    found = []
    fragments = os.path.join(ROOT, "brain", "fragments")
    for name in sorted(os.listdir(fragments)):
        needs = client.fragment_needs(
            os.path.join(fragments, name, "fragment.yaml")) or []
        for need in needs:
            kind = (need.get("type") or "").replace(" ", "")
            if (need.get("source") == "request"
                    and re.search(r"\bElementId>?$", kind)):
                found.append((name, need.get("name"), kind,
                              name.upper().replace("-", "_")))
    return found


def method_body(csharp, signature):
    """One method of RevitFragment.cs, from its signature to the next one.
    Empty when the signature is missing, so a renamed method is a failed check
    rather than a traceback that ends the suite."""
    start = csharp.find(signature)
    if start < 0:
        return ""
    end = csharp.find(chr(10) + "        private static", start + 1)
    return csharp[start:end if end > start else len(csharp)]


def lift(text, names, space):
    """Top-level functions cut out of a module's source and defined in `space`.

    heron_mcp_server needs the MCP SDK to import, and CI leaves the SDK out on
    purpose - test_values_crossing.py says why a suite that imports it stops
    guarding anything. So the functions are run from their source text, which
    is still the code heron_resolve runs. None when one cannot be found.
    """
    ends = re.compile(chr(10) + r"(?=\S)")
    pieces = []
    for name in names:
        start = text.find(chr(10) + "def %s(" % name)
        if start < 0:
            return None
        end = ends.search(text, start + 1)
        pieces.append(text[start + 1:end.start() + 1 if end else len(text)])
    try:
        exec("".join(pieces), space)                          # noqa: S102
    except SyntaxError:
        return None
    return space


def note_of_need(lines, name):
    """The note heron_resolve prints under need `name`, or ""."""
    for at, line in enumerate(lines[:-1]):
        if line.split()[:1] == [name] and lines[at + 1].startswith(" " * 8):
            return lines[at + 1].strip()
    return ""


def main():
    import heron_bridge_client as CLIENT
    import heron_fragment as HF
    GJ = load_generate_jobs()

    # ASKED FOR, NOT ASSUMED - heron-ship s2a. Run against the code as it
    # stood before this change, the set does not exist; that must be ONE clean
    # failure and the rest of the suite must still run and report.
    silent = getattr(HF, "NO_HINT_ON_PURPOSE", None)
    check(silent is not None,
          "heron_fragment declares which types have no hint on purpose")
    if silent is None:
        silent = {}

    csharp = io.open(REVIT_FRAGMENT, encoding="utf-8").read()
    types = caller_types(CLIENT)

    # --- 1. every caller-supplied type has a hint, or a reason -------------
    print()
    print("Every value a caller types has something beside its blank")
    check(len(types) > 40,
          "the library declares %d distinct caller-supplied types - far fewer "
          "means the reader stopped finding them" % len(types))
    blank = sorted(kind for kind in types
                   if not HF.how_to_type(kind) and kind not in silent)
    check(not blank,
          "all %d are hinted or named with a reason%s" % (
              len(types), "" if not blank else " - BLANK: " + ", ".join(
                  "%s (%s)" % (kind, types[kind]) for kind in blank)))

    # --- 2. a refused type is never offered a way to type it ---------------
    print()
    print("A type Revit refuses says so, and offers no syntax")
    # `Element` is refused only when the need's NAME means one particular
    # element; as a TYPE it is typable and has its own test in
    # test_generate_jobs.py. receivable() needs the name to tell them apart,
    # and a type-level question cannot supply one.
    refused = sorted(kind for kind in types
                     if kind != "Element" and not GJ.receivable(kind)[0])
    # NO CARD MAY DECLARE ONE ANY MORE. EXPORT_MODEL_TO_IFC's `IFCVersion` was
    # the last, and its version 2 takes the schema as a name (row 5b-1402,
    # 2026-11-20). The rule below still holds for every type the binder
    # refuses, so with none declared it is checked on one the binder refuses
    # by name - so the section still RUNS, and fails if the refusal is lost.
    if not refused:
        print("  (no card declares a refused type - the rule is checked on IFCVersion, "
              "which the binder refuses on purpose)")
        check(not GJ.receivable("IFCVersion")[0],
              "IFCVersion is still refused by the binder, so the rule has a type to test")
        refused = ["IFCVersion"]
    for kind in refused:
        hint = HF.how_to_type(kind)
        check("CANNOT BE TYPED" in hint and "comma separated" not in hint,
              "%s says CANNOT BE TYPED and offers no separator: %r"
              % (kind, hint))

    # --- 3. the semicolon types say semicolons -----------------------------
    print()
    print("A value Revit splits on semicolons is not told commas")
    for kind in ("IList<Color>", "IDictionary<string,double>",
                 "IDictionary<string,string>"):
        hint = HF.how_to_type(kind)
        check("SEMICOLON" in hint.upper() and "comma separated" not in hint,
              "%s says semicolons, not commas: %r" % (kind, hint))

    # NamedValues builds its refusal around an example of each shape. Read
    # them out of the C# rather than retyping them, so a change on either
    # side goes red here instead of drifting.
    shown = re.findall(r'\\"([^"\\]*=[^"\\]*;[^"\\]*)\\"', csharp)
    numbers = next((s for s in shown if "Walls=" in s), None)
    texts = next((s for s in shown if "view=" in s), None)
    check(numbers and texts,
          "NamedValues' two example strings are in RevitFragment.cs: %r, %r"
          % (numbers, texts))
    check(numbers and numbers in HF.how_to_type("IDictionary<string,double>"),
          "the number-table hint carries NamedValues' own example")
    check(texts and texts in HF.how_to_type("IDictionary<string,string>"),
          "the text-table hint carries NamedValues' own example")
    # Row 5b-1994: a text value holding a semicolon is written in double
    # quotes, and the hint is where a host learns that before it is refused.
    check("double quotes" in HF.how_to_type("IDictionary<string,string>"),
          "the text-table hint says a value holding a ';' goes in double quotes")
    # Row 5b-1364: the same for a comma list of names - ListParts keeps a
    # quoted name whole - and a number list, which no name ever enters, is
    # not told it.
    for kind in ("IList<string>", "IList<View>", "IList<Category>"):
        hint = HF.how_to_type(kind)
        check("comma separated" in hint and "double quotes" in hint
              and '""Smith, John""' in hint,
              "%s says a name holding a comma goes in double quotes: %r" % (kind, hint))
    for kind in ("IList<int>", "IList<double>"):
        check("double quotes" not in HF.how_to_type(kind),
              "%s, a list of numbers, is not told about quoted names" % kind)

    # --- 4. the plain-value traps, in FromRequest's own words ---------------
    print()
    print("The traps a modeller walks into, in the add-in's own words")
    check("250, not 250mm" in csharp,
          "FromRequest refuses a unit with '250, not 250mm'")
    for kind in ("int", "double"):
        check("not 250mm" in HF.how_to_type(kind),
              "%s warns against typing the unit: %r"
              % (kind, HF.how_to_type(kind)))
    check("true or false" in HF.how_to_type("bool"),
          "bool says true or false, because bool.TryParse refuses yes")
    check("is red" in csharp and "255,0,0" in HF.how_to_type("Color"),
          "Color gives three numbers, as OneColour's refusal does")
    # WITH THE NEED'S NAME since row 5b-191: whether an id is typed as a name
    # at all is decided by the name, and clause 9 holds the rest to the C#.
    check("never" in HF.how_to_type("ElementId", "levelId"),
          "an ElementId the add-in has a rule for is a NAME, never its number")
    check("`selected`" in HF.how_to_type("IList<ElementId>"),
          "a LIST of ids also takes the word `selected`")
    check("refused" in HF.how_to_type("View3D"),
          "View3D says a plan is refused")
    for value in ("Duplicate", "WithDetailing", "AsDependent"):
        check(value in HF.how_to_type("ViewDuplicateOption"),
              "ViewDuplicateOption names %s" % value)

    # --- 5. the silent list is honest --------------------------------------
    print()
    print("A type named as silent on purpose really is, and says why")
    for kind, reason in sorted(silent.items()):
        check(bool(reason and reason.strip()),
              "%s carries a reason" % kind)
        check(not HF.how_to_type(kind),
              "%s still has no hint - an entry kept after one was added is "
              "stale" % kind)

    # --- 6. no module shadows another --------------------------------------
    print()
    print("No module name is shared across the three import roots")
    roots = {"brain": modules("brain"),
             "mcp/server": modules("mcp", "server"),
             "mcp/client": modules("mcp", "client")}
    names = sorted(roots)
    for i, one in enumerate(names):
        for two in names[i + 1:]:
            shared = sorted(roots[one] & roots[two])
            check(not shared, "%s and %s share no module name%s"
                  % (one, two, "" if not shared else " - " + ", ".join(shared)))

    # --- 7. the two guards PR #289 carried, kept when it closed --------------
    #
    # #289 was closed as a duplicate of #284, and these were the two checks it
    # had that nothing on main held. Carried here so closing it lost nothing.
    print()
    print("The override hint names every setting the add-in accepts")
    # THE HINT THAT COST FOUR REFUSALS. On 2026-09-22 the nine settings were
    # learned one refusal at a time; a trimmed hint would send the next caller
    # straight back there. The list is read out of the add-in's own refusal,
    # never retyped, so a tenth setting added in C# goes red here first.
    start = csharp.find("is not a graphic override Heron can set. It takes")
    end = csharp.find("separated with", start)
    region = csharp[start:end] if start >= 0 and end > start else ""
    flat = re.sub(r'"\s*\+\s*"', "", region).split("It takes", 1)[-1]
    settings = [s.strip(' -"') for s in re.split(r",|\band\b", flat)
                if s.strip(' -"')]
    check(len(settings) >= 5,
          "the add-in's refusal lists its override settings: %s" % settings)
    override = HF.how_to_type("OverrideGraphicSettings")
    for setting in settings:
        check(setting in override,
              "the OverrideGraphicSettings hint names %s" % setting)

    print()
    print("heron_resolve says so when it cannot read a contract")
    # A needs list that cannot be read must not print as an empty one: 77
    # fragments legitimately need nothing typed, so silence is already an
    # answer and a failure rendered as silence sends the caller back to
    # guessing. Read as TEXT, because importing the server needs the MCP SDK.
    sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
    import heron_tools as TOOLS
    server = TOOLS.server_text()
    # _contract_lines calls _by_id_lines since 2026-12-01. Lifted only where it
    # exists, so on the code as it stood before, section 10a FAILS by itself
    # rather than every section that lifts _contract_lines (heron-ship s2a).
    BY_ID = ["_by_id_lines"] if "\ndef _by_id_lines(" in server else []
    check("rather than listed short" in server,
          "an unreadable contract is reported, not printed as 'nothing to type'")

    # --- 8. a plain `Element` need is told what the add-in accepts -----------
    #
    # FRAGMENT-ISSUES row 5b-190. A plain `Element` is a type to build with or
    # one particular element, and only the need's NAME says which - so asked
    # with the type alone, how_to_type told every plain `Element` need in the
    # library to type a TYPE by name. Followed exactly on 2026-09-23 against
    # Project1 (`exemplar=M_Supply Diffuser: ...`), and OneElement refused it
    # and said to SELECT IT IN REVIT and pass `selected`. So each hint is held
    # to the add-in's own answers, read out of the C#: which need names mean a
    # type, which word means the selection, and what the refusal says to type.
    print()
    print("A plain `Element` need is told what the add-in accepts for it")

    # ASKED, NOT ASSUMED - heron-ship s2a. The one-argument function this
    # replaced is one clean failure here, and every check below still runs.
    takes_name = HF.how_to_type.__code__.co_argcount >= 2
    check(takes_name, "how_to_type is handed the need's name")

    def hint_for(name):
        return (HF.how_to_type("Element", name) if takes_name
                else HF.how_to_type("Element"))

    rule = re.search(r'EndsWith\("(\w+)",\s*StringComparison\.Ordinal\)',
                     method_body(csharp, "private static bool IsTypeNeedName"))
    check(rule is not None,
          "IsTypeNeedName in RevitFragment.cs decides by the need-name's ending")
    ending = rule.group(1) if rule else "Type"

    def add_in_says_type(name):
        return (name or "").endswith(ending)

    ours = getattr(HF, "is_type_need_name", None)
    check(ours is not None,
          "heron_fragment carries the add-in's rule for a type-named need")

    check('"selected"' in method_body(csharp,
                                      "private static bool IsSelectionWord"),
          "IsSelectionWord accepts `selected`, the word the hint names")
    refusal = method_body(csharp, "private static object OneElement")
    check("ONE PARTICULAR ELEMENT" in refusal
          and re.search(r"pass\W+selected", refusal) is not None,
          "and OneElement's refusal of a typed name says to pass `selected`")

    plain = plain_element_needs(CLIENT)
    check(plain, "the library declares plain `Element` needs to check")
    probes = [name for _folder, name, _cap in plain] + [
        "wallType", "Type", "type", "exemplar", "", None]
    if ours is not None:
        wrong = [name for name in probes if ours(name) != add_in_says_type(name)]
        check(not wrong, "heron_fragment's type-name rule is the add-in's "
                         "for every need name in the library%s"
              % ("" if not wrong else " - DISAGREES: %s" % wrong))

    for folder, name, _cap in plain:
        hint = hint_for(name)
        if add_in_says_type(name):
            check("element TYPE by name" in hint,
                  "%s's `%s` is named like a type and told to type one: %r"
                  % (folder, name, hint))
        else:
            check("`selected`" in hint and "TYPE by name" not in hint,
                  "%s's `%s` is told `selected`, never a type name: %r"
                  % (folder, name, hint))
    check("TYPE by name" not in hint_for(None),
          "with no name the hint is the particular element's, as in the add-in")
    check("element TYPE by name" in hint_for("wallType"),
          "and a need named like `wallType` is still told to type a TYPE")

    # THROUGH THE TWO PLACES THE HINT IS PRINTED, because the function was
    # never the whole defect: heron_resolve asked it without the name. So a
    # printer that forgets the name again goes red here, not in front of a
    # modeller.
    def element_row(lines, name):
        row = [line for line in lines if line.split()[:2] == [name, "Element"]]
        return row[0].strip() if row else "no row for it in %r" % lines

    def contract_lines(space, capability):
        try:
            return space["_contract_lines"](capability)
        except Exception as exc:                            # noqa: BLE001
            return ["(it raised %s: %s)" % (type(exc).__name__, exc)]

    space = lift(server, ["_cards_providing", "_fragment_for"] + BY_ID + ["_contract_lines"],
                 {"os": os, "io": io, "sys": sys, "bridge": CLIENT,
                  "_repo_root": lambda: ROOT})
    check(space is not None,
          "heron_resolve's contract block can be lifted out of the server")
    for folder, name, capability in (plain if space is not None else []):
        row = element_row(contract_lines(space, capability), name)
        check(add_in_says_type(name)
              or ("`selected`" in row and "TYPE by name" not in row),
              "heron_resolve %s prints `%s` as the add-in reads it: %s"
              % (capability, name, row))

    # A TYPE-NAMED `Element` IS THE CASE THE LIBRARY CANNOT SHOW - none is
    # declared today - and it is the one where a printer that drops the name
    # still goes wrong, because the safe default then says `selected` where a
    # type name is wanted. So both printers are handed a made-up fragment
    # holding one of each, through the same code they run for a real one.
    class TwoElements(object):
        slug = "two-elements"
        data = {"risk": "READ"}

        def needs(self):
            return [{"name": "host", "type": "Element", "source": "request"},
                    {"name": "wallType", "type": "Element",
                     "source": "request"}]

        def provides(self):
            return []

    class OneFragment(object):
        """The bridge's needs reader, answering for the made-up fragment."""
        @staticmethod
        def fragment_needs(_path):
            return TwoElements().needs()

        @staticmethod
        def card_path(root, name, *rest):
            # D-248: the server finds a card through the bridge's card_path;
            # no local tool here, so it is the checkout's own folder.
            return os.path.join(root, "brain", "fragments", name, *rest)

    alone = lift(server, BY_ID + ["_contract_lines"],
                 {"os": os, "io": io, "sys": sys, "bridge": OneFragment,
                  "_repo_root": lambda: ROOT,
                  "_fragment_for": lambda _capability: ("two-elements",
                                                        "DRAFT")})
    lines = contract_lines(alone, "TWO_ELEMENTS") if alone is not None else []
    typed, picked = element_row(lines, "wallType"), element_row(lines, "host")
    check("element TYPE by name" in typed,
          "heron_resolve hands the name through - `wallType` is told a "
          "type name: %s" % typed)
    check("`selected`" in picked and "TYPE by name" not in picked,
          "and `host` is told `selected`: %s" % picked)

    # ROW 5b-110. A reader that will not load is SAID, never an empty list -
    # which read as "it asks you for nothing". The import is refused for
    # heron_fragment alone, so the rest of the function runs as it would.
    import builtins
    real_import = builtins.__import__

    def refused(name, *args, **kwargs):
        if name == "heron_fragment":
            raise ImportError("planted: heron_fragment will not load")
        return real_import(name, *args, **kwargs)

    no_reader = lift(server, BY_ID + ["_contract_lines"],
                     {"os": os, "io": io, "sys": sys, "bridge": OneFragment,
                      "_repo_root": lambda: ROOT,
                      "_fragment_for": lambda _capability: ("two-elements", "DRAFT"),
                      "__builtins__": dict(vars(builtins), __import__=refused)})
    said = contract_lines(no_reader, "TWO_ELEMENTS") if no_reader is not None else []
    check(any("could not be listed" in line for line in said),
          "a fragment reader that will not load is said, not an empty needs list (5b-110): %s"
          % (said or "nothing at all"))

    job = GJ.job_block(TwoElements(), False, {})
    hosts = [line for line in job if line.strip().startswith("host:")]
    types_ = [line for line in job if line.strip().startswith("wallType:")]
    check(hosts and all("`selected`" in line and "TYPE by name" not in line
                        for line in hosts),
          "generate-jobs writes `selected` beside a particular element: %s"
          % hosts)
    check(types_ and all("Basic Wall" in line for line in types_),
          "and a type name beside a type-named one: %s" % types_)

    # --- 9. an `ElementId` need is told what the add-in accepts for its NAME -
    #
    # FRAGMENT-ISSUES row 5b-191 - clause 8's defect one type over. An id is
    # resolved by the need's NAME: OneIdNamed finds a level for `levelId` and a
    # sheet for `sheetId`, and refuses a name it has no rule for whatever is
    # typed. how_to_type answered the type alone, so every id need was told to
    # type a name, and four in the library have no rule. So the table, and what
    # binds without one, are read out of the C#, and every id need in the
    # library is held to them - through how_to_type, through heron_resolve's
    # own contract block, and through generate-jobs' printer on a made-up
    # fragment.
    print()
    print("An `ElementId` need is told what the add-in accepts for its name")

    one_id = method_body(csharp, "private static object OneIdNamed")
    table = set(re.findall(r'name == "([A-Za-z]+)"', one_id))
    check(len(table) > 10 and "levelId" in table,
          "OneIdNamed's table of id names is read out of RevitFragment.cs: "
          "%d names" % len(table))
    check("said.Length == 0" in one_id and '"none"' in one_id
          and "return ElementId.InvalidElementId;" in one_id,
          "and a blank or `none` binds NO element whatever the name, before "
          "the table is asked")
    single = re.search(r'if \(wanted == "ElementId"\)\s*return (\w+)\(', csharp)
    check(single is not None and single.group(1) == "OneIdNamed",
          "one id goes straight to OneIdNamed, so `selected` is just a name "
          "there, refused without a rule")
    opens = csharp.find('wanted == "IList<ElementId>"')
    closes = csharp.find('wanted == "IList<Element>"', opens + 1)
    listed = csharp[opens:closes] if 0 <= opens < closes else ""
    check(0 <= listed.find("IsSelectionWord(text)") < listed.find("OneIdNamed(")
          and "IsNullOrWhiteSpace(text)) return ids;" in listed,
          "a list takes `selected` before the table is asked, and a blank is "
          "an empty list")

    # ONE READER OF THE TABLE, IN THE BRAIN. Asked for rather than called, so
    # the code as it stood before is one clean failure here - and the checks
    # below still run, against the table this clause read itself.
    ours = getattr(HF, "id_need_names", None)
    check(ours is not None,
          "heron_fragment carries the add-in's table of id names")
    try:
        theirs = ours() if ours is not None else None
    except RuntimeError as exc:
        theirs = "it raised: %s" % exc
    check(theirs == table,
          "and reads the same names out of the C#%s"
          % ("" if theirs == table else " - IT READ: %r" % (theirs,)))
    check(ours is not None and GJ.id_need_names is ours,
          "generate-jobs asks the brain's reader, so there is one, not two")

    offers_a_name = ("the NAME of the thing", "NAMES, never numbers")

    def says_right(hint, name, kind):
        """The hint, or a printed row, says what the add-in does with it."""
        many = "<" in kind
        if name in table:
            return "CANNOT BE TYPED" not in hint and (
                offers_a_name[1] in hint if many else offers_a_name[0] in hint)
        if ("CANNOT BE TYPED BY NAME" not in hint
                or any(offer in hint for offer in offers_a_name)):
            return False
        if many:
            return "`selected`" in hint and "empty list" in hint
        return "`none`" in hint and "blank" in hint and "NO element" in hint

    ids = id_needs(CLIENT)
    check(ids, "the library declares caller-supplied id needs to check")
    blind = sorted("%s.%s" % (folder, name)
                   for folder, name, _kind, _cap in ids if name not in table)
    check(blind, "and some have no rule, so there is something to catch: %s"
          % blind)
    for folder, name, kind, _cap in ids:
        hint = (HF.how_to_type(kind, name) if takes_name
                else HF.how_to_type(kind))
        check(says_right(hint, name, kind),
              "%s's `%s` (%s) %s: %r"
              % (folder, name, kind,
                 "has a rule and is told a name" if name in table
                 else "has no rule and is told what binds instead", hint))
    check(says_right(HF.how_to_type("ElementId"), None, "ElementId"),
          "with no name one id gets the no-rule answer, as in the add-in: %r"
          % HF.how_to_type("ElementId"))
    check(says_right(HF.how_to_type("IList<ElementId>"), None,
                     "IList<ElementId>"),
          "and so does a list: %r" % HF.how_to_type("IList<ElementId>"))

    # TYPED IDS, FRAGMENT-ISSUES 5b-441. The add-in takes digits for ONE
    # id-list name, on a read, and the hint is read out of the same C#. Only
    # that name is offered digits; every other id need still hears "refuses
    # any name or number", which is still what the add-in does with it.
    typed_names = getattr(HF, "typed_id_need_names", None)
    check(typed_names is not None and typed_names() == {"elementIds"},
          "the add-in takes typed ids for `elementIds` alone: %r"
          % (typed_names() if typed_names else None))
    said = HF.how_to_type("IList<ElementId>", "elementIds") if takes_name else ""
    check("digits only" in said and "READ only" in said and "or number" not in said,
          "`elementIds` is told to type the ids as digits, on a read: %r" % said)
    for folder, name, kind, _cap in ids:
        if name == "elementIds" or not takes_name:
            continue
        check("digits only" not in HF.how_to_type(kind, name),
              "%s's `%s` is offered no digits" % (folder, name))

    def need_row(lines, name):
        row = [line for line in lines if line.split()[:1] == [name]]
        return row[0].strip() if row else "no row for it in %r" % lines

    for folder, name, kind, capability in (ids if space is not None else []):
        row = need_row(contract_lines(space, capability), name)
        check(says_right(row, name, kind),
              "heron_resolve %s prints `%s` as the add-in reads it: %s"
              % (capability, name, row))

    # A TABLE THAT CANNOT BE READ IS NOT A TABLE THAT SAYS YES. id_need_names
    # raises, and the hint must neither pass that on - it would end the
    # caller's heron_resolve - nor guess. Put back whatever was there, so
    # nothing after this reads the stand-in.
    def unreadable(*_args, **_kwargs):
        raise RuntimeError("a stand-in for an add-in that cannot be read")

    missing = object()
    kept = getattr(HF, "id_need_names", missing)
    HF.id_need_names = unreadable
    try:
        try:
            shown = [HF.how_to_type("ElementId", "levelId"),
                     HF.how_to_type("IList<ElementId>", "revisionIds")]
        except RuntimeError as exc:
            shown = ["it raised: %s" % exc]
    finally:
        if kept is missing:
            del HF.id_need_names
        else:
            HF.id_need_names = kept
    check(all("NOT KNOWN" in hint
              and not any(offer in hint for offer in offers_a_name)
              for hint in shown),
          "an add-in that cannot be read makes the hint say NOT KNOWN - no "
          "name offered, and no crash: %r" % shown)

    # GENERATE-JOBS' PRINTER, ON ONE MADE-UP FRAGMENT holding each kind.
    # heron_resolve's is held above, over the library, which has both kinds;
    # generate-jobs' is not run over the library here, so it is handed one of
    # each through the same code it runs for a real fragment. A printer that
    # dropped the name shows on the needs WITH a rule, which the no-name
    # answer calls untypeable.
    class FourIds(object):
        slug = "four-ids"
        data = {"risk": "READ"}

        def needs(self):
            return [{"name": "levelId", "type": "ElementId",
                     "source": "request"},
                    {"name": "parameterId", "type": "ElementId",
                     "source": "request"},
                    {"name": "categoryIds", "type": "ICollection<ElementId>",
                     "source": "request"},
                    {"name": "elementIds", "type": "IList<ElementId>",
                     "source": "request"}]

        def provides(self):
            return []

    job = GJ.job_block(FourIds(), False, {})
    for need in FourIds().needs():
        name, kind = need["name"], need["type"]
        lines = [line for line in job if line.strip().startswith(name + ":")]
        check(lines and all(says_right(line, name, kind) for line in lines),
              "generate-jobs writes `%s` (%s) as the add-in reads it: %s"
              % (name, "a rule" if name in table else "no rule", lines))

    # --- 10. what the CARD says about a value reaches the caller -------------
    #
    # FRAGMENT-ISSUES 5b-397. A type cannot carry a syntax: on 2026-10-09 a
    # chat building a fire alarm panel was shown `profile  string`, called the
    # capability empty, was refused with the value's name and nothing else, and
    # read brain/fragments/*/fragment.yaml to learn the loop syntax that sits in
    # the comment above that need. So the comment is lifted and printed under
    # the row, by heron_resolve's block and under a needs_request_values refusal.
    print()
    print("What the card says above a value reaches whoever must type it")

    notes_of = getattr(HF, "need_notes", None)
    check(notes_of is not None, "heron_fragment reads the notes above each need")
    extrusion = os.path.join(ROOT, "brain", "fragments", "create-family-extrusion",
                             "fragment.yaml")
    said = notes_of(extrusion) if notes_of is not None else {}
    profile = said.get("profile", "")
    check(all(part in profile for part in ("circle CX,CY R", "rect X1,Y1 X2,Y2",
                                           "polygon CX,CY R N", "arc MX,MY",
                                           "X,Z on a plane facing front")),
          "CREATE_FAMILY_EXTRUSION's `profile` note names every loop form and "
          "which two coordinates a plane uses: %r" % profile)
    check("doc" not in said,
          "a need with no comment above it has no note, rather than a borrowed one")

    import tempfile
    made = os.path.join(tempfile.mkdtemp(prefix="heron-need-notes-"),
                        "fragment.yaml")
    with io.open(made, "w", encoding="utf-8") as handle:
        handle.write("# top of file, not a need's\n"
                     "contract:\n"
                     "  # about the block, not a need\n"
                     "  needs:\n"
                     "    # first need, line one\n"
                     "    # and line two\n"
                     "    - name: first\n"
                     "      type: string\n"
                     "    - name: second\n"
                     "      type: string\n"
                     "    # third's own\n"
                     "    - name: third\n"
                     "      type: double\n"
                     "  provides:\n"
                     "    # a provide's note is not a need's\n"
                     "    - name: answer\n"
                     "      type: string\n")
    got = notes_of(made) if notes_of is not None else {}
    check(got == {"first": "first need, line one and line two",
                  "third": "third's own"},
          "notes belong to the need directly below them, a need with none has "
          "none, and nothing outside `needs` is read: %r" % (got,))
    check((notes_of(made + ".missing") if notes_of is not None else None) == {},
          "a card that cannot be read gives no notes, never a wrong one")

    # FRAGMENT-ISSUES 5b-1740: 99 cards write a need's note BELOW its name,
    # before its `type:`, and none of those notes was served.
    below = os.path.join(os.path.dirname(made), "below.yaml")
    with io.open(below, "w", encoding="utf-8") as handle:
        handle.write("contract:\n"
                     "  needs:\n"
                     "    - name: action\n"
                     "      # make | use - which one\n"
                     "      # and line two\n"
                     "      type: string\n"
                     "      # below type: the next need's, never this one's\n"
                     "    - name: parts\n"
                     "      type: string\n"
                     "    # above both\n"
                     "    - name: both\n"
                     "      # and below\n"
                     "      type: string\n"
                     "    - name: last\n"
                     "      type: string\n"
                     "    - name: bare\n"
                     "    # at the dash's indent: the next need's, never bare's\n"
                     "    - name: after\n"
                     "      type: string\n"
                     "  provides:\n"
                     "    - name: answer\n"
                     "      # a provide's note is not a need's\n"
                     "      type: string\n")
    got = notes_of(below) if notes_of is not None else {}
    check(got == {"action": "make | use - which one and line two",
                  "parts": "below type: the next need's, never this one's",
                  "both": "above both and below",
                  "after": "at the dash's indent: the next need's, never bare's"},
          "a note directly below a need's name is that need's, after any note above it; "
          "one below its `type:`, or at the dash's own indent, is still the next need's, "
          "and none is read from `provides`: %r" % (got,))
    # A note stops at a line that starts with HISTORY: what follows is why the
    # value came to be this way, kept for whoever edits the card.
    old = os.path.join(os.path.dirname(made), "history.yaml")
    with io.open(old, "w", encoding="utf-8") as handle:
        handle.write("contract:\n"
                     "  needs:\n"
                     "    # what to type\n"
                     "    # HISTORY. version 2 took a colour\n"
                     "    # and version 3 a name\n"
                     "    - name: above\n"
                     "      # said below\n"
                     "      # HISTORY - row 1\n"
                     "      type: string\n"
                     "    - name: below\n"
                     "      # HISTORY: all of it\n"
                     "      # still history\n"
                     "    # the next need's own\n"
                     "    - name: next\n"
                     "      type: string\n"
                     "    # HISTORYLESS is a word like any other\n"
                     "    - name: word\n"
                     "      type: string\n")
    got = notes_of(old) if notes_of is not None else {}
    check(got == {"above": "what to type said below", "next": "the next need's own",
                  "word": "HISTORYLESS is a word like any other"},
          "a note stops at a line that starts with HISTORY, and the next run of "
          "comments is read again: %r" % (got,))
    circuit = os.path.join(ROOT, "brain", "fragments", "set-circuit-naming-scheme",
                           "fragment.yaml")
    said = notes_of(circuit) if notes_of is not None else {}
    check("start slot" in said.get("parts", "") and "make | use" in said.get("action", ""),
          "SET_CIRCUIT_NAMING_SCHEME's `parts` word list, written below its name, is "
          "served: %r" % said.get("parts", "")[:80])

    if space is not None:
        block = contract_lines(space, "CREATE_FAMILY_EXTRUSION")
        joined = "\n".join(block)
        at = joined.find("profile ")
        check(at >= 0 and "polygon CX,CY R N" in joined[at:],
              "heron_resolve prints the profile note under the profile row")
        try:
            bare = space["_contract_lines"]("CREATE_FAMILY_EXTRUSION",
                                            separator=False, notes=False)
        except Exception as exc:                            # noqa: BLE001
            bare = ["(it raised %s: %s)" % (type(exc).__name__, exc)]
        check(bare and not any("polygon CX,CY R N" in line for line in bare),
              "and a runner-up in a candidate list is listed without notes")

    # ISSUE #2215. The note is the card's own comment, and part of it is for
    # whoever keeps the card: SELECT_BY_MATERIAL's refusal told a modeller
    # what "the binder" does, with a decision number and a register row.
    try:
        from heron_plain_notes import plain_note
    except ImportError:
        plain_note = None
    if space is not None:
        block = "\n".join(contract_lines(space, "SELECT_BY_MATERIAL"))
        check("True looks in the linked models too. Left out means the open "
              "model only." in block,
              "SELECT_BY_MATERIAL's `includeLinks` is said in plain words")
        check("the binder" not in block and "D-59" not in block
              and "5b-227" not in block and "HeronBindingNote" not in block,
              "and nothing written for Heron's developers is under it")
    tidy = plain_note or (lambda text: text)
    for wrote, wanted in (
            ('"X,Y; X,Y" from the origin. Feet by / 304.8 (D-20).',
             '"X,Y; X,Y" from the origin. Feet by / 304.8.'),
            ("Set it to flip them. `optional: true` is what lets it be left "
             "out (HeronBindingNote.AbsentValue).",
             "Set it to flip them. It may be left out."),
            ('Two marks, "D-12, D-14", one per door (upper case).',
             'Two marks, "D-12, D-14", one per door (upper case).')):
        check(tidy(wrote) == wanted, "%r is shown as %r" % (wrote, tidy(wrote)))
    left, changed = [], 0
    for folder in sorted(os.listdir(os.path.join(ROOT, "brain", "fragments"))):
        card = os.path.join(ROOT, "brain", "fragments", folder, "fragment.yaml")
        for name, text in (notes_of(card) if notes_of is not None
                           and os.path.isfile(card) else {}).items():
            shown = tidy(text)
            changed += shown != text
            if "HeronBindingNote" in shown or "`optional: true`" in shown \
                    or not shown.strip():
                left.append("%s.%s" % (folder, name))
    check(not left, "no card's note shown to a modeller says how the add-in "
          "binds a value, and none is emptied: %d note(s) made plain, left: %s"
          % (changed, ", ".join(left[:8]) or "none"))

    for door in ("revit_change", "revit_read", "revit_show"):
        body = re.search(r"\ndef %s\(.*?\n(?=\S)" % door, server, re.S)
        check(body is not None
              and "_ended(_failure_ended(failure), explain(failure))"
              in body.group(0)
              and "+ _what_to_type(failure, capability)" in body.group(0),
              "%s adds what to type under a refusal it hands back, after the "
              "label the add-in's reply decides" % door)
    told = lift(server, ["_what_to_type"],
                {"_contract_lines": lambda capability: ["", "  BLOCK FOR " +
                                                        capability]})
    if told is not None:
        class Refusal(object):
            def __init__(self, code):
                self.code = code
        check("BLOCK FOR CREATE_FAMILY_EXTRUSION" in
              told["_what_to_type"](Refusal("needs_request_values"),
                                    "CREATE_FAMILY_EXTRUSION"),
              "a refusal for values the caller left out carries the block")
        check(told["_what_to_type"](Refusal("compile_failed"), "X") == ""
              and told["_what_to_type"](None, "X") == "",
              "and no other failure does")
    else:
        check(False, "_what_to_type can be lifted out of the server")

    # --- 10a. elements known by id: the route, under the card and the refusal
    #
    # 2026-12-01 (rows 5b-2115, 5b-2116). Joining two known elements took
    # FILTER_ELEMENTS_BY_ID -> SET_SELECTION -> CONNECT_OPEN_ENDS, because
    # nothing said expect_from carries the filter's `elements` straight on.
    # The owner kept typed ids read-only, so the route is SAID instead - and
    # CREATE_MEP_RUNS' `runs` note now carries its format with examples.
    print()
    print("Elements known by id, and the runs format, reach the caller")
    by_id = "Elements you know by ID: run FILTER_ELEMENTS_BY_ID"
    block = contract_lines(space, "CONNECT_OPEN_ENDS") if space is not None else []
    check(any(by_id in line and 'expect_from="filter-elements-by-id where '
              'elementIds=' in line for line in block),
          "heron_resolve CONNECT_OPEN_ENDS names the by-id route: %r" % block[-1:])
    block = contract_lines(space, "FILTER_ELEMENTS_BY_ID") if space is not None else []
    check(block and not any(by_id in line for line in block),
          "and FILTER_ELEMENTS_BY_ID, which takes no elements, does not")
    block = contract_lines(space, "CREATE_MEP_RUNS") if space is not None else []
    runs_note = note_of_need(block, "runs")
    check("800x200: 0,-280,2943; 0,-1500,2943" in runs_note
          and "d20: -625,120,2870; -1200,120,2870" in runs_note
          and "write d20" in runs_note,
          "heron_resolve CREATE_MEP_RUNS prints the runs format with both "
          "examples under `runs`: %r" % runs_note[:120])
    check(not any(by_id in line for line in block),
          "and CREATE_MEP_RUNS, whose `elements` it MAKES, gets no by-id line")
    unbound = lift(server, ["_by_id_lines", "_what_to_type"],
                   {"os": os, "bridge": CLIENT, "_repo_root": lambda: ROOT,
                    "_fragment_for": (space or {}).get("_fragment_for"),
                    "_contract_lines": lambda capability: []})
    if unbound is not None and space is not None:
        class Unbound(object):
            code = "needs_unbound"
        said = unbound["_what_to_type"](Unbound(), "CONNECT_OPEN_ENDS")
        check(by_id in said,
              "a needs_unbound refusal from CONNECT_OPEN_ENDS names the by-id route: %r"
              % said[:80])
        check(unbound["_what_to_type"](Unbound(), "CREATE_MEP_RUNS") == "",
              "and one from a card with no element list says nothing more")
    else:
        check(False, "_what_to_type and _by_id_lines can be lifted out of the server")

    # --- 11. a text note's marks and its view's chain, where a chat reads ---
    #
    # FRAGMENT-ISSUES 5b-975. EDIT_TEXT_VALUES v4 takes \r, \v and \\ in a
    # note's wording and READ_ELEMENT_PARAMETERS v3 shows a note in the same
    # marks, and both said so only in YAML comments no chat sees. A chat's
    # values arrive one per line, so without the marks it cannot type a note
    # of two paragraphs. Said in the notes above each value, never in the
    # searched `purpose`, which would move routing.
    print()
    print("A text note's marks and the chain for one view reach the caller")

    def note_under(lines, name):
        for at, line in enumerate(lines[:-1]):
            if line.split()[:1] == [name] and lines[at + 1].startswith(" " * 8):
                return lines[at + 1].strip()
        return ""

    marks = ("\\r", "\\v", "\\\\")
    # FILTER_ELEMENTS_BY_CATEGORY since 2026-11-01: SELECT_VISIBLE_IN_VIEW, the
    # chain's first step, was merged into it, and both notes name it now.
    chain = ("FILTER_ELEMENTS_BY_CATEGORY", "category=Text Notes",
             "inViewOnly=<the view>",
             'expect_from="filter-elements-by-category"')
    for capability, folder, wants in (
            ("EDIT_TEXT_VALUES", "edit-text-values",
             (("field", chain), ("text", marks), ("replacement", marks))),
            ("READ_ELEMENT_PARAMETERS", "read-element-parameters",
             (("parameterName", marks + chain + ("parameterName=Text",)),))):
        block = contract_lines(space, capability) if space is not None else []
        for name, parts in wants:
            note = note_under(block, name)
            check(note and all(part in note for part in parts),
                  "heron_resolve %s prints under `%s` every one of %r: %r"
                  % (capability, name, parts, note))
        frag = HF.load(os.path.join(ROOT, "brain", "fragments", folder))
        searched = " ".join([str(frag.data.get("purpose") or "")]
                            + [str(u) for u in frag.utterances()])
        check(not any(mark in searched for mark in marks),
              "%s's searched purpose and utterances carry none of the marks"
              % capability)
        check(not any("THE COMMENT DIRECTLY ABOVE" in line for line in block),
              "%s's note about its notes sits above a value nobody types, "
              "and is never printed" % capability)

    print()
    if FAILURES:
        print("%d FAILURE(S):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("All clauses pass. A hint that is PRESENT and consistently shaped is")
    print("not proved TRUE - FromRequest is the authority, and it needs Revit.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
