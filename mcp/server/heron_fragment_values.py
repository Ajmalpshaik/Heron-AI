#!/usr/bin/env python3
# Heron-Agent:  HERON-MCP-SRV-001
# Heron-Step:   5
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  bridge
# See docs/29-metadata-standard.md

"""
The values a fragment door sends, and the lines it prints of what came back:

    _in_units          every number a card declares a unit for, in mm, m2 or
                       m3 and labelled - the one place a reply converts one
                       (row 5b-1158)
    _values_array      "name=value" lines into the {name, value} objects the
                       add-in reads (D-54: values cross as text); a line it
                       cannot read is a ValueError naming it, never dropped
    _values_refusal    that error as the doors' refusal, or None (5b-2226)
    _ignored_lines     the values a capability did not take, said as IGNORED
    _provides_lines    what a fragment left in its reply, as lines a person reads;
                       with `unprinted=True`, only the names it does not print -
                       the command line's `fragment` asks that (5b-2153)
    _script_constants  which of what it left its own script set once from
                       literals and never changed - named, not printed (5b-2113);
                       `_card_constants` asks it for one card on disk
    _only_kinds        which values are only the class of one element or setting
                       - named, not printed (5b-2488)

NOT RUN, AND NO TOOL HERE. The doors - revit_change, revit_read, revit_show -
call them all, and revit_offer_settings, heron_commands and heron_checklist
the first two. Every one of those stays in heron_mcp_server.py, which imports this
file near its top. A file that holds no tool registers nothing, so where it is
imported changes nothing a host is served (heron_tools.served_order).

WHY THEY ARE HERE. They sat in heron_mcp_server.py until 2026-11-24 and were
moved whole and unchanged, to make that file smaller. They need nothing from
any file of the server, so this one imports none - and never the entry file,
which runs as `__main__` and would run a second time.

The entry file imports each of them by name, so `heron_mcp_server._values_array`
is still there for a suite that reads it off that module.
"""


def _in_units(provides, entries, units):
    """
    (provides, entries) with every number the card declares a unit for shown
    in mm, m2 or m3 and labelled - THE ONE PLACE A REPLY CONVERTS A UNIT.

    Row 5b-1158, the owner's answer on issue #912, 2026-12-03: "each card says
    what unit each result is in; the reply converts to mm and m2 and labels
    them, in one place". `units` is heron_brain.result_units(folder) -
    {name: (unit, label, factor)}; a factor of None is a unit already metric,
    labelled and never converted. A value that is not a plain number - a
    count line, a sentence, "(null)" - is left exactly as it came, and so is
    every output the card gives no unit: never guessed. Revit's own figure is
    kept beside a converted one, so the conversion can be checked.

    A dictionary's entries (`providesEntries`) are converted entry by entry.
    """
    if not units:
        return provides, entries

    def number(text):
        try:
            value = float(str(text).strip())
        except (TypeError, ValueError):
            return None
        return value if value == value and abs(value) != float("inf") else None

    def shown(text, unit, label, factor):
        value = number(text)
        if value is None:
            return text
        if factor is None:
            return "%s %s" % (str(text).strip(), label)
        places = {"mm": 1}.get(label, 3 if label.endswith("\u00b3") else 2)
        converted = ("%.*f" % (places, value * factor)).rstrip("0").rstrip(".")
        return "%s %s (Revit's %s, in %s)" % (converted, label,
                                              str(text).strip(), unit)

    out = dict(provides) if isinstance(provides, dict) else provides
    if isinstance(out, dict):
        for name, (unit, label, factor) in units.items():
            if name in out:
                out[name] = shown(out[name], unit, label, factor)
    sent = dict(entries) if isinstance(entries, dict) else entries
    if isinstance(sent, dict):
        for name, (unit, label, factor) in units.items():
            table = sent.get(name)
            if isinstance(table, dict):
                sent[name] = dict((key, shown(value, unit, label, factor))
                                  for key, value in table.items())
    return out, sent


def _values_array(values):
    """
    "name=value" lines into the {name, value} objects the add-in reads.

    D-54: caller values cross as TEXT and are typed on the far side, where the
    model is. A view NAME is not a view until something looks it up, and only
    Revit can do that.

    A NEWLINE SEPARATES VALUES AND A SEMICOLON DOES NOT, which is the whole
    repair here. This line used to run every semicolon through a replace into
    a line break before splitting, so a value whose own text carries
    semicolons was torn into pieces.

    THAT IS EXACTLY WHAT `overrides` IS. OneOverride in RevitFragment.cs
    documents the separator it expects - "SEMICOLONS BETWEEN SETTINGS,
    because a colour is already three comma-separated numbers and a comma
    cannot do both jobs" - so the two sides disagreed about what a semicolon
    meant, and this side won:

        overrides=cut-line-colour=255,0,0; projection-line-colour=255,0,0

    arrived as `overrides` carrying ONLY `cut-line-colour=255,0,0`, plus a
    second value named `projection-line-colour` that matches no declared need
    and is dropped without a word. The caller is told the whole thing was
    applied. Found on 2026-09-22 against a real model: walls asked to go red
    stayed white through four separate writes, because the only setting that
    survived was whichever happened to be written first - and in a floor plan
    that was the projection colour, which a CUT wall never draws.

    The tool's own docstring has always said one "name=value" per line. This
    makes the code agree with it.

    A VALUE IN DOUBLE QUOTES KEEPS ITS OWN SPACES (rows 5b-215 and 5b-1475,
    decided by the owner on 2026-11-07). Every value is stripped, which is
    right for "view = Level 1" and wrong for a prefix or a find-and-replace
    whose space is the point: text="Warehouse - " arrived as "Warehouse -",
    the rename it drove left a leading space Revit dropped, and a rename that
    was done came back unverified. So a value written whole in one pair of
    double quotes arrives as exactly what is inside them - `replacement=""` is
    empty, `prefix=" L1"` keeps its space. Unquoted values are stripped as
    before, a quote inside a value or a lone quote is text, and a value that
    must carry its own quotes is written in a second pair: `""Level 1""`.

    A VALUE OF SEVERAL LINES GOES IN DOUBLE QUOTES, AND NO LINE IS DROPPED IN
    SILENCE (row 5b-2226). Until 2026-12-22 a line with no "=" was skipped, so
    a note of two lines reached Revit as its first line and was reported as
    done. Now the lines after an opened quote belong to that value until the
    quote closes at the end of a line - `note="first<newline>second"`, and
    inside a list too, `values=Note="first<newline>second"; Width=600`. A
    quote OPENS only where a value begins - after "=", ";", "," or nothing -
    so 5" pipe opens none; \\" inside an open one is a quote mark, as in
    HeronBindingNote.NamedEntries.

    ANYTHING ELSE IS A ValueError NAMING THE LINE: no "=", no name before it,
    or a quote whose end cannot be told while more lines follow. The doors
    ask `_values_refusal` first, so it is said and nothing is sent.
    """
    def opened(text, quoted=False):
        """(still open, what follows the last closing quote) after `text`."""
        before, after, at = "", "", 0
        while at < len(text):
            mark = text[at]
            if quoted:
                if mark == "\\" and text[at + 1:at + 2] == '"':
                    at += 1
                elif mark == '"':
                    quoted, before, after = False, mark, text[at + 1:].strip()
            elif mark == '"' and before in ("", ";", ",", "="):
                quoted = True
            elif not mark.isspace():
                before = mark
            at += 1
        return quoted, after

    def whole(text):
        return len(text) >= 2 and text[0] == '"' and text[-1] == '"'

    def shown(text):
        text = text.strip()
        return "'%s'" % (text if len(text) <= 80 else text[:77] + "...")

    out, unread = [], []
    lines = (values or "").splitlines()
    at = 0
    while at < len(lines):
        piece = lines[at].strip()
        at += 1
        if not piece:
            continue
        name, equals, text = piece.partition("=")
        name, text = name.strip(), text.strip()
        if not equals or not name:
            unread.append("line %d, %s, %s" % (
                at, shown(piece), "has no name before its '='" if equals else "has no '='"))
            continue
        several = False
        if '"' in text and not whole(text) and opened(text)[0] and any(l.strip() for l in lines[at:]):
            # THE QUOTE IS OPEN AT THE LINE'S END: the next lines are this
            # value's, to the one that closes it. Read from where the text
            # stood, so the line's own spaces stay.
            joined, end = lines[at - 1].split("=", 1)[1].lstrip(), at
            still, after = True, ""
            while still and end < len(lines):
                still, after = opened(lines[end], True)
                joined += "\n" + lines[end]
                end += 1
            if still or after[:1] not in ("", ";", ","):
                unread.append("line %d, %s, opens a double quote and where it closes cannot be told"
                              % (at, shown(piece)))
                if still:
                    break
                at = end
                continue
            text, at, several = joined.rstrip(), end, True
        if whole(text):
            text = text[1:-1]
            if several:
                text = text.replace('\\"', '"')
        out.append({"name": name, "value": text})
    if unread:
        raise ValueError("; ".join(unread))
    return out


def _values_refusal(values):
    """What a door says of `values` it cannot read whole, or None. Asked before
    anything is sent: half a value written and reported as done is the harm of
    row 5b-2226."""
    try:
        _values_array(values)
    except ValueError as why:
        return ("`values` could not be read whole, so nothing was sent to Revit: %s.\n"
                "Each value is one name=value on its own line. A value of several lines goes "
                "in double quotes, opened right after the '=' and closed at the end of its "
                "last line; a quote mark inside it is written \\\"." % why)
    return None


def _ignored_lines(undeclared, takeable):
    """
    What the reply says about a value no need declared - both doors, one copy.

    `bridge.undeclared_values` decides WHICH names were dropped (row 71's rule,
    in one place); this is only how that is said. revit_change and revit_read
    both print it, and two copies of the sentence would drift the way two
    copies of the rule once did.

    IT IS PRINTED WITH THE RESULT rather than before it, because the dangerous
    case is not the refusal - it is the clean success that did nothing by the
    name you typed.
    """
    if not undeclared:
        return []
    one = len(undeclared) == 1
    return [
        "",
        "  IGNORED: '%s' - %s not %s this capability takes, so %s dropped."
        % ("', '".join(undeclared),
           "is" if one else "are",
           "a value" if one else "values",
           "it was" if one else "they were"),
        "  It takes: %s"
        % (", ".join(takeable) if takeable else "no caller values at all"),
        "  A mistyped name and an invented one look the same here, so "
        "check the spelling before trusting what this run did.",
    ]


#: How a run ended, for the advice `_never_read_lines` gives. Only a run that
#: left the model as it was may be sent again.
RUN_AGAIN, RUN_KEPT, RUN_DISCARDED, RUN_UNKNOWN = "again", "kept", "discarded", "unknown"

#: AND THE TWO WHOSE WORK IS OUTSIDE THE MODEL, where no Undo reaches: a job
#: that wrote a file, saved or synced and was kept, and one whose part inside
#: the model was taken back while the rest stands.
RUN_SENT_OUT, RUN_LEFT_OUTSIDE = "sent out", "left outside"

_STANDS = ("What it did outside the model - a file written, a save or a sync, a document made, "
           "opened or closed - stands, and Undo cannot take it back. Its results in this reply, "
           "or the folder it was given, say where: look there first, and send nothing more "
           "until the user has.")


def _never_read_lines(names, needs, ended=RUN_AGAIN, inputs=None, undo=False):
    """
    What the reply says about a value typed for an input the capability never
    reads one for (issue #2159, row 5b-2004's rule at the chat's three doors).

    `elements` typed to DUPLICATE_VIEWS IS a name its card declares, so
    `_ignored_lines` had nothing to say - and Heron fills that input from an
    earlier step or the selection, never from what was typed. The reply then
    read "elements not given" about a value the chat had just given.
    `bridge.values_for_chain_needs` decides WHICH names; this is how it is said,
    with the way that does work. On a refusal as well as on a result, because a
    required input ends as "never supplied" there.

    `ended` DECIDES THE ADVICE, and "run this again" is only for a run that
    left the model as it was - a read, a dry run, a refusal, a change that
    changed nothing. A KEPT change already ran on what `inputs` names (the
    add-in's own `bound`), so a second run is a second change on top of it;
    one whose ending is not known may have run, and may still be running; and
    a Discard is the modeller's no, so nothing is offered to send again.

    `undo` IS WHETHER THE REPLY SHOWS THE JOB ON REVIT'S UNDO LIST
    (bridge.on_undo_list). Undo is advised only then: anywhere else it takes
    back the modeller's own earlier work, and it never removes a file.
    """
    if not names:
        return []
    kinds = dict((need.get("name"), (need.get("type") or "").replace(" ", ""))
                 for need in needs or [] if need)
    lists = [name for name in names if kinds.get(name) in
             ("IList<Element>", "List<Element>", "ICollection<Element>", "IEnumerable<Element>")]
    maps = [name for name in names if (kinds.get(name) or "").startswith("IDictionary<")]
    own = [name for name in names if name not in lists and name not in maps]
    lines = [""]
    if lists:
        lines.extend([
            "  IGNORED: what you typed for '%s' was not read. This capability takes %s only "
            "from an earlier step, or from what is selected in Revit."
            % ("', '".join(lists), "it" if len(lists) == 1 else "them")])
        find = ("ind them first through revit_read - a FIND_ capability by name, or "
                "FILTER_ELEMENTS_BY_ID with elementIds=<ids> - ")
        on = " - %s" % inputs if inputs else ""
        if ended == RUN_KEPT:
            lines.append(
                "  THE CHANGE ALREADY RAN AND WAS KEPT, on what Heron had instead%s. Check "
                "that those are the elements that were meant. %s" % (
                    on, "If they are not, Undo it in Revit before anything else is sent." if undo
                    else "This reply does not show anything of it on Revit's undo list, and "
                         "Undo could take back the user's own earlier work: look at the model "
                         "and at that list first, and send nothing more until then."))
        elif ended == RUN_SENT_OUT:
            lines.append("  THIS JOB ALREADY RAN, on what Heron had instead%s. %s%s" % (
                on, _STANDS, " It changed the model too: that part, and only that part, is on "
                             "Revit's undo list." if undo else ""))
        elif ended == RUN_LEFT_OUTSIDE:
            lines.append("  Nothing of it was kept in the model, but it ran, on what Heron had "
                         "instead%s. %s" % (on, _STANDS))
        elif ended == RUN_UNKNOWN:
            lines.append(
                "  If it ran, it was on an earlier step's elements or on the selection, not on "
                "what was typed. Look at the model first; send nothing more until that is known.")
        elif ended == RUN_DISCARDED:
            lines.append("  Nothing was kept. If the user asks for it another time, f" + find
                         + "and name that step in expect_from.")
        else:
            lines.append("  F" + find + "then run this again with expect_from naming that step.")
    if maps:
        lines.append("  IGNORED: what you typed for '%s' was not read. This capability takes %s "
                     "only from an earlier step."
                     % ("', '".join(maps), "it" if len(maps) == 1 else "them"))
    if own:
        lines.append("  IGNORED: what you typed for '%s' was not read. Heron fills %s itself."
                     % ("', '".join(own), "it" if len(own) == 1 else "them"))
    return lines


def _provides_lines(provides, entries=None, items=None, constants=None, units=None,
                    unprinted=False, record=None, whole=(), kinds=()):
    """
    What a fragment left behind, one aligned line each - both doors, one copy.

    The add-in's `Report` has already summarised every value - a collection
    arrives as its count and its first three names - so nothing here can
    carry the model in bulk (D-26). Empty when the fragment left nothing.

    A DICTIONARY ARRIVES AS ITS SIZE AND NOTHING ELSE, AND THE REPLY SAYS SO.
    `RevitFragment.Describe` renders one as "3 entry(ies)" - no first three,
    no "...", nothing to show anything was left behind - so a size read as
    the whole answer. Measured 2026-09-23 in Project1, Revit 2024:
    REPORT_CONNECTORS answered `connectorFacts 1 entry(ies)`, `connections 1
    entry(ies)` and `openConnectors 1 entry(ies)`, and where each connector
    sat and which way it faced never reached the chat. So every name that
    held something is named on one NOT SENT line, and neither the modeller nor
    the assistant takes a size for the contents. FRAGMENT-ISSUES 5b-195.

    SAID HERE, NOT IN THE ADD-IN. The same "N entry(ies)" is what every proof
    record carries and what heron_validate._as_count reads as a quantity, so
    words added in `Describe` would change every proof taken after them - and
    a change there costs a rebuild and a Revit restart on every release. It
    is recognised by its exact shape, a whole number and that one word, so a
    fragment's own sentence that happens to say "entry(ies)" is left alone.

    THE ENTRIES THEMSELVES TRAVEL BESIDE THE COUNT, SINCE 2026-10-22. The
    add-in's `Report` sends `providesEntries` - for every dictionary that
    holds something, EVERY entry as "key": "value" (its first twelve until
    2026-10-28, row 5b-1341), each side whole to 2,000 characters (cut at 60,
    as a summary's sample is, until 2026-11-20 - row 5b-194) - and
    `Describe` is left byte for byte as it was.
    `entries` is that field. Each entry prints on its own line under the
    count, "    14194: Yes", and a dictionary larger than what arrived says
    how many more it holds. Measured 2026-10-22 on Revit 2020 (session
    78736): READ_ELEMENT_PARAMETERS asked for one parameter on four connectors
    answered `values 4 entry(ies)` and `resolvedFrom 4 entry(ies)` and not one
    value reached the chat (FRAGMENT-ISSUES 5b-1325). NOT SENT is now said
    only of a dictionary whose entries did NOT arrive - an add-in from before
    this field - so an older add-in still says what it withheld.

    A VALUE THAT IS CODE, NOT DATA, IS NAMED AND NOT PRINTED. `Report` hands
    over every variable a fragment's script declared, and many hold a helper:
    a lambda (`Func`2`), `CultureInfo`, `BindingFlags`, a namespace string, or
    a list whose items print as `System.Int32[]`. None says anything about the
    model. Measured on a 107-form family on 2026-10-09: 29% of the 322,725
    characters revit_change returned were such lines - context every later
    turn carried (5b-407). They are recognised by shape and listed by NAME on
    one line, so nothing disappears unannounced. Only these go: a value the
    card does not declare is still printed when it holds data - 317 fragments'
    proofs show undeclared values that are real results (ids, counts, members),
    so "declared only" would have hidden answers.

    A LIST OF SENTENCES ARRIVES WHOLE BESIDE ITS SUMMARY, SINCE 2026-11-07.
    `Describe` shows a list as "N item(s) [a, b, c, ...]" - three items, each
    cut at 60 characters - and that line stays as it is. Where it hid
    something, the add-in sends `providesItems`: that list's text items,
    numbered, each in full (to 2,000 characters, the first 100). `items` is
    that field, and each prints on its own line under the count. Measured
    2026-11-07 on Revit 2024: APPLY_VISUAL_PRESET's finding "Replaced what
    '{3D}' had: Visual Style Hidden Line -> Realis..." - the sentence group
    MQ's MQ5 checks - could not be read anywhere (FRAGMENT-ISSUES 5b-1467).

    WHAT IS THE SCRIPT'S AND NOT THE MODEL'S IS NAMED, NOT PRINTED, AND ONE
    REPORT IS PRINTED ONCE, SINCE 2026-12-01 (row 5b-2113, issue #1576). One
    fan coil unit family build on Revit 2020 sent the chat 165 replies, and its
    context grew from about 127k to 648k tokens; SET_FAMILY_CONNECTOR_ROLES
    averaged 9,634 characters a reply. Four more shapes go, each said by name:

      - `constants`, the names `_script_constants` read as set once from
        literals in the card's own script and never changed - unit factors,
        field lists, lookup tables. Their own line names them. A name the card
        declares as an output is never among them.
      - a table whose entries hold a delegate's text (`System.Func`2[...]`
        inside a tuple, `typedKeys`, `tickKeys`), and an API handle printed as
        its type's name (`FamilyManager`, `Document`): code, on the code line.
      - a dictionary entry whose value is code (`List`1[System.String]`)
        prints its key and not the type's name.
      - a list item that is word for word another value printed in full here
        says so instead of printing it again; and one whose "; "-separated
        parts are, two or more, word for word parts of such a value names
        those parts - `[parts 2-4 of connectorReport, word for word]` - and
        prints only the parts that differ. A part that is only the END of X's
        part, after its "label: " head, says that - `[the end of part 1 of
        connectorReport, after its label, word for word]` - never "part 1". "Before: ..." beside the read-back
        keeps every connector that changed, whole.

    THE COMMAND LINE ASKS THE SAME RULE, SINCE 2026-12-03 (row 5b-2153).
    `unprinted=True` returns only the two lists the NOT PRINTED lines name -
    `(code, fixed)`, each sorted - and no lines. `heron_bridge_client.py
    fragment` asks it, so it hides exactly the names the chat hides. The rule
    stays inside this function because it is lifted and run alone by
    tests/test_read_door.py and tests/test_change_reporting.py.

    A LONG DICTIONARY STOPS AT 100 ENTRIES WHERE A RUN RECORD HOLDS THEM ALL,
    SINCE 2026-12-26 (row 5b-2267, issue #2022). Deleting 2,213 elements on
    Revit 2024 answered with about 165,000 characters, an id a line, and the
    outcome and what was refused were lost in it. `record` is the run id
    revit_change's reply named: with it, the first 100 entries are printed and
    the line under them says how many more there are and how to read them. 100
    is also the most the add-in sends of a list. The names in `whole` - the
    card's refusals - are never stopped. Only the printing stops; the reply's
    values are not touched.

    AND WHERE NO RECORD HOLDS THEM, PAST 100 AND 15,000 CHARACTERS, SINCE
    2026-12-27 (row 5b-2443). A read leaves no record, so until then it was
    never stopped (row 5b-1341), and FIND_DUPLICATE_ELEMENTS on 2,102 air
    terminals answered with 266,412 characters, nearly all of it the card's own
    working tables. The first 100 are always printed, and more while the table
    stays under 15,000 characters: 300 short values are still whole, because
    nothing else holds them. The line says so, and to read fewer at a time.

    REVIT'S CODE TAIL IS LEFT OFF A CARD'S SENTENCES (row 5b-2460): the
    "Parameter name: <word>" .NET puts on a line of its own under Revit's
    reason, or "(Parameter '<word>')". Only that shape, only in the outputs
    that hold a card's own sentences, and never where a table of this reply
    holds the same words - then it is the model's text, being quoted.

    A TABLE THAT HOLDS NOTHING BUT .NET TYPE NAMES GOES ON THE CODE LINE,
    keys and all - `(System.String[], System.Collections.Generic.Dictionary`2[...])`
    said nothing 2,100 times. A table where only some entries are code still
    prints those keys.

    ONE LONG TEXT IS CUT TOO, AND SO IS THE REPLY, SINCE 2026-12-27 (rows 5b-2488
    and 5b-2444): LIMITS below. `kinds` are the names whose value is only the
    KIND of thing they hold - "curve Duct" - named on one line.
    """
    if not isinstance(provides, dict) or not provides:
        return ([], []) if unprinted else []
    # EVERY NUMBER THE CARD GIVES A UNIT FOR, in mm, m2 or m3 and labelled
    # (row 5b-1158) - `units` is heron_brain.result_units(folder), converted
    # by `_in_units` before anything below reads a value.
    # Asked only when there are units, so the function still runs on its own
    # where a suite lifts it out of this file.
    if units:
        provides, entries = _in_units(provides, entries, units)

    def of_sentences(name):
        """An output that holds a card's own sentences, by name or by role:
        what was found, and what was refused, skipped, left or failed and why."""
        name = str(name)
        low = name.lower()
        return (name in ("findings", "report", "left") or low.startswith(("leftout", "leftalone"))
                or any(word in low for word in ("why", "refus", "skip", "fail", "problem", "reason"))
                or name in set(str(one) for one in whole or ()))

    def without_code_tail(text):
        import re

        def tail(match):
            said = match.group("said") or match.group("net")
            for name in entries if isinstance(entries, dict) else ():
                held = entries[name]
                if not of_sentences(name) and isinstance(held, dict) \
                        and any(said in str(value) for value in held.values()):
                    return match.group(0)
            # "...by that id.\r\nParameter name: x." has a full stop on both sides.
            double = match.string[:match.start()].endswith(".")
            return "" if double else match.group("stop")
        # A Revit text's own line mark is a bare \r, and .NET's is \r\n: one is
        # never taken for the other. Written out, it is the same four characters.
        return re.sub(r"\s*(?:(?:\r?\n|\\r\\n|\\n)\s*(?P<said>Parameter name: \w+)"
                      r"|(?P<net>\(Parameter '\w+'\)))(?!\w|\.\w)(?P<stop>\.?)", tail, text)

    def cleaned_table(held):
        """One table's entries, and its keys: `whyRefused` is keyed by the
        reason. Two reasons that differ only by the tail keep it, or one of
        them would be lost."""
        keys = [without_code_tail(str(key)) for key in held]
        if len(set(keys)) < len(held):
            keys = list(held)
        return dict((key, without_code_tail(value) if isinstance(value, str) else value)
                    for key, value in zip(keys, held.values()))

    def cleaned(sent):
        return dict((name, cleaned_table(held) if of_sentences(name) and isinstance(held, dict)
                     else held) for name, held in sent.items()) if isinstance(sent, dict) else sent

    provides = dict((name, without_code_tail(value) if isinstance(value, str)
                     and of_sentences(name) else value) for name, value in provides.items())
    entries, items = cleaned(entries), cleaned(items)

    def is_code(value):
        text = str(value).strip()
        head = text.split(" ", 1)[0]
        if head.isdigit() and text[len(head):].startswith(" item(s) ["):
            shown = text.split("[", 1)[1]
            return shown.startswith(("System.", "Autodesk.", "(System.",
                                     "(Autodesk.", "[System.", "[Autodesk."))
        if not text or " " in text:
            return False
        if "`" in text and text.split("`", 1)[0] in (
                "Func", "Action", "Predicate", "Comparison", "Converter",
                "Tuple", "ValueTuple", "KeyValuePair", "Lazy", "List",
                "HashSet", "Dictionary", "IEnumerable", "IList"):
            return True
        if text.startswith(("System.", "Autodesk.")):
            return True
        return text in ("FamilyManager", "FamilyItemFactory", "Document", "UIDocument",
                        "UIApplication", "Application", "FilteredElementCollector",
                        "Transaction", "SubTransaction", "TransactionGroup",
                        "CultureInfo", "BindingFlags", "RuntimeAssembly",
                        "RuntimeMethodInfo", "RuntimeType", "RuntimePropertyInfo",
                        "RuntimeFieldInfo", "RuntimeConstructorInfo", "Regex",
                        "StringBuilder", "StringComparer", "Stopwatch", "Random")

    def holds_delegate(text):
        text = str(text)
        return any(("System.%s`" % kind) in text for kind in
                   ("Func", "Action", "Predicate", "Comparison", "Converter"))

    def only_types(text):
        """True for a .NET type's name, or a tuple of nothing else - by shape:
        a word more, or a value beside the types, is data."""
        text = str(text).strip()
        if text.startswith("(") and text.endswith(")"):
            parts, level, start = [], 0, 1
            for at in range(1, len(text) - 1):
                if text[at] in "([":
                    level += 1
                elif text[at] in ")]":
                    level -= 1
                elif text[at] == "," and level == 0:
                    parts.append(text[start:at])
                    start = at + 1
            parts.append(text[start:-1])
            return all(only_types(part) for part in parts)
        return text.startswith(("System.", "Autodesk.")) and is_code(text) \
            and all(char.isalnum() or char in "._`[],+*&" for char in text)

    def table_of_code(name):
        """A dictionary or list the add-in sent whole, any of whose entries
        holds a delegate - a lookup of helpers, never data - or whose every
        entry is a type's name."""
        for sent_all in (entries, items):
            sent = sent_all.get(str(name)) if isinstance(sent_all, dict) else None
            if isinstance(sent, dict) and any(holds_delegate(key) or holds_delegate(value)
                                              for key, value in sent.items()):
                return True
            if isinstance(sent, dict) and sent and all(only_types(value)
                                                       for value in sent.values()):
                return True
        return False

    code = sorted(str(name) for name in provides
                  if is_code(provides[name]) or table_of_code(name))
    fixed_names = set(str(name) for name in (constants or ()))
    fixed = sorted(str(name) for name in provides
                   if str(name) in fixed_names and str(name) not in code)
    if unprinted:
        # ONLY THE NAMES, for the command line's `fragment` (row 5b-2153).
        return code, fixed
    only_kind = sorted(str(name) for name in provides if str(name) in set(kinds or ())
                       and str(name) not in code and str(name) not in fixed)
    data = dict((name, provides[name]) for name in provides
                if str(name) not in code and str(name) not in fixed
                and str(name) not in only_kind)

    def dictionary_size(value):
        """How many entries a value's "N entry(ies)" says, or None when it
        is not that exact shape - a fragment's own sentence is left alone."""
        words = str(value).strip().split(" ")
        if (len(words) == 2 and words[1] == "entry(ies)"
                and words[0].isdecimal()):
            return int(words[0])
        return None

    def list_size(value):
        """How many items a value's "N item(s)" summary says, or None."""
        text = str(value).strip()
        head = text.split(" ", 1)[0]
        if head.isdecimal() and text[len(head):].startswith(" item(s)"):
            return int(head)
        return None

    def items_arrived(name):
        """The text items the add-in sent whole for this list, in order - or
        None when none came."""
        if not isinstance(items, dict):
            return None
        sent = items.get(str(name))
        if not isinstance(sent, dict) or not sent:
            return None
        return sent

    def arrived(name):
        """The entries the add-in sent for this dictionary, in the order it
        sent them - or None when none came."""
        if not isinstance(entries, dict):
            return None
        sent = entries.get(str(name))
        if not isinstance(sent, dict) or not sent:
            return None
        return sent

    # LIMITS. On Revit 2024 two reads printed 807,915 and 2,983,916 characters,
    # nearly all of it one text of JSON that another part of Heron reads. Past
    # 15,000 characters a text of data shows how it starts, its length and which
    # of Heron's tools reads it whole; a text of lines stops at the end of a line
    # and says how many are left; a list of JSON rows stops where a table does.
    # Then the whole reply: past 60,000 the tables, lists and texts are given one
    # share, and what is shorter stays whole. A card's own sentences - what it
    # found, refused, skipped or failed - are never cut, `report` aside. ONLY THE
    # PRINTING STOPS: Heron's own tools read the reply's values, never this text
    # (tests/test_a_reply_has_a_limit.py).
    whole_names = set(str(one) for one in whole or ())
    rest_is = (" - the rest is in the run record: heron_run_record run=%s" % record if record
               else ", and no run record holds the rest. Read fewer at a time to see every one.")

    def long_text(name, text, most, width):
        """One text too long to print, cut where it can be read: a text of data
        shows how it starts, one of lines stops at the end of a line."""
        # "Read fewer", as under a table: a text comes from what was asked about.
        fewer = (" It is in the run record: heron_run_record run=%s" % record if record
                 else " Ask for fewer elements to see it all.")
        head = text.strip()
        if (head[:1], head[-1:]) in (("{", "}"), ("[", "]")) and '"' in head[:200]:
            reader = {"takeoffJson": "revit_building_loads", "geometryJson":
                      "revit_model_dashboard, with view3d=true", "dashboardJson": "revit_model_dashboard",
                      "networkJson": "revit_sprinkler_hydraulics", "layoutJson":
                      "revit_sprinkler_layout"}.get(name)
            return ["  %-*s  %s" % (width, name, " ".join(head[:300].split())),
                    "    ... data, {:,} characters in all, the first 300 shown.".format(len(text))
                    + (" Heron's own %s reads it whole." % reader if reader else fewer)]
        rows = text.replace("\r\n", "\n").split("\n")
        if len(rows) < 2:
            rows = text.replace("\\r\\n", "\\n").split("\\n")
        shown, taken = [], 0
        for row in rows:
            taken += len(row) + 5
            if taken > most:
                break
            shown.append(row)
        if not shown:
            return ["  %-*s  %s" % (width, name, text[:most]),
                    "    ... cut: {:,} characters in all, the first {:,} shown.".format(len(text), most)
                    + fewer]
        return ["  %-*s  %d line(s)" % (width, name, len(rows))] + ["    " + row for row in shown] + [
            "    ... %d more line(s) not printed, {:,} characters in all.".format(len(text))
            % (len(rows) - len(shown)) + fewer]

    def printed_with(share, unsafe):
        """(The lines, which names carry a [part N of X], which were cut) when
        no table, list or text is given more than `share` characters - None for
        their own limits alone. `unsafe` are the names cut before: what is cut
        cannot stand for another line."""
        # A LIST WHOSE EVERY LINE IS PRINTED ELSEWHERE IN THIS REPLY IS NAMED, NOT
        # PRINTED AGAIN (row 5b-1941, issue #1162). The add-in sends every list of
        # text a fragment leaves at its top level, so a card that joins one into an
        # output, or adds it into `findings`, printed each line two or three times -
        # 211 live cards had that shape, 171 of them PROVEN. Said here because it
        # is how the answer is printed: no card's code changes and no proof goes
        # stale. Where a line is printed is a text value, which arrives whole, or
        # another list printed in full - never a list's summary, whose three items
        # are cut at 60 characters. Only a list that arrived WHOLE qualifies: one
        # longer than what arrived has lines nobody here has seen. The longest is
        # kept first, so of two lists with the same lines one still prints, and
        # where a line is printed does not depend on which name sorts first.
        #
        # AND ONLY WHERE NOTHING IS LOST BY IT (row 5b-2720). On Revit 2024 the 15
        # rooms that are not enclosed were said to be "printed under candidates",
        # beside the 27 that are fine: which 15 was the one thing asked. So a list
        # is left out where the other place is the same list, or a text that holds
        # exactly these. Where the other place holds MORE, the reply says which
        # they are in it - their numbers there, or where they start and end in a
        # text - and prints short names, which read better than numbers. Where that
        # would be a guess, as with two items of the same words, they are printed.
        texts = dict((str(name), str(data[name])) for name in data
                     if list_size(data[name]) is None
                     and dictionary_size(data[name]) is None
                     and str(name) not in unsafe)
        written = {}
        printed_elsewhere = {}
        kept_lists = []

        def spelled(text):
            """`text` with its line breaks as line breaks: the doors hand a reply
            over with each one written out as two characters (heron_run_records
            .one_line), which would stand as a letter in front of the next line."""
            return str(text).replace("\r\n", "\n").replace("\\r\\n", "\n").replace("\\n", "\n")

        def squeezed(text, numbered):
            """`text` without its spaces - nor its numbers, where the lines are
            numbered - so two separators, or a piece ending in one, compare."""
            return "".join(char for char in text if char != " "
                           and not (numbered and char.isdecimal()))

        def ends_well(text, start, end, mark, numbered):
            """(True when nothing of the same run stands before `start`, the same
            after `end`), `mark` being what separates the lines."""
            head = text[:start].rstrip(" \t\n-*'\"[(")
            if numbered:
                bare = head.rstrip(".)")
                if bare != head and bare != bare.rstrip("0123456789"):
                    head = bare.rstrip("0123456789").rstrip(" \t\n-*'\"[(")
            # Nothing before it, a heading, or words with no separator among them.
            piece = text[max([0] + [text.rfind(stop, 0, start) + len(stop) for stop
                                    in (":", "\n", ". ") if stop in text[:start]]):start]
            clean = (not head or head.endswith(":")
                     or (mark != "" and "\n" not in mark and mark not in squeezed(piece, numbered)))
            rest = text[end:].lstrip(")]'\"")
            if rest[:1] == "." and "." not in mark and rest[1:2] in ("", " ", "\n"):
                rest = rest[1:]
                if mark and "\n" not in mark:
                    return clean, True
            return clean, (not rest.strip() or rest[:1] == ";" and mark == ","
                           or rest[:1] == "\n" and (rest[:2] == "\n\n" or "\n" not in mark
                                                   or not squeezed(rest, numbered).startswith(mark)))

        def joins(char):
            return char.isalnum() or char == "_"

        def stands_in(line, text):
            """True when `line` stands whole in `text` - "1" inside "1020206" is
            not "1", so a list of short values is never taken as printed. Plain
            string work, so the helper still runs on its own (no `re`)."""
            start = text.find(line)
            while start >= 0:
                end = start + len(line)
                if not (start > 0 and joins(text[start - 1])) \
                        and not (end < len(text) and joins(text[end])):
                    return True
                start = text.find(line, start + 1)
            return False

        def in_text(lines, text):
            """
            Where these lines stand one after another in `text`, in this order and
            with one separator between them: "" when they are all it holds there -
            the whole text, or a run with a heading before it and a stop after it -
            the words saying where they start and end when more of the same stands
            beside them, and None when they do not stand together.
            """
            lines = [spelled(line) for line in lines]
            lines = [line for line in lines if line.strip()]
            start = text.find(lines[0])
            while start >= 0:
                first, end, marks, numbered = start, start + len(lines[0]), [], False
                for line in lines[1:]:
                    after = text.find(line, end)
                    gap = text[end:after] if after >= 0 else ""
                    digits = any(char.isdecimal() for char in gap)
                    plain = squeezed(gap.replace(" and ", " "), True)
                    if not gap or len(gap) > 12 or any(char.isalnum() for char in plain) \
                            or (digits and plain[-1:] not in (".", ")")):
                        end = -1
                        break
                    numbered = numbered or digits
                    marks.append("and" if " and " in gap and plain in ("", ",") else plain)
                    end = after + len(line)
                # A SENTENCE'S LAST ONE: "1, 2 and 3".
                if end >= 0 and len(marks) > 1 and marks[-1] == "and":
                    marks.pop()
                whole = (end >= 0 and len(set(marks)) <= 1
                         and not (first > 0 and joins(text[first - 1]))
                         and not (end < len(text) and joins(text[end])))
                if whole:
                    mark = marks[0] if marks and marks[0] != "and" else ","
                    clean, stops = ends_well(text, first, end, mark, numbered)
                    if clean and stops:
                        return ""
                    opens = lines[0].split("\n")[0][:40].rstrip()
                    closes = lines[-1].split("\n")[0][:40].rstrip()
                    if text.find(opens) != first or (
                            len(lines) > 1 and text.find(closes, first + 1) != end - len(lines[-1])):
                        return None
                    return ", one after another from %s to %s" % (
                        '"%s"' % opens if text[:first].strip() else "its start",
                        '"%s"' % closes if text[end:].strip(" .)\n") else "its end")
                start = text.find(lines[0], start + 1)
            return None

        def whole_list(name):
            sent = items_arrived(name)
            count = list_size(data[name])
            if not sent or count is None or count != len(sent) or str(name) in unsafe:
                return None
            return sent

        def numbers_said(numbers):
            """"4-6, 9 and 12", in the order given."""
            runs = []
            for number in numbers:
                if runs and str(number).isdecimal() and str(runs[-1][1]).isdecimal() \
                        and int(number) == int(runs[-1][1]) + 1:
                    runs[-1][1] = number
                else:
                    runs.append([number, number])
            said = []
            for low, high in runs:
                if low == high:
                    said.append(str(low))
                elif int(high) == int(low) + 1:
                    said.extend([str(low), str(high)])
                else:
                    said.append("%s-%s" % (low, high))
            return said[0] if len(said) == 1 else ", ".join(said[:-1]) + " and " + said[-1]

        def where_printed(name):
            """What stands for this list's lines, or None: print them."""
            lines = [str(line) for line in whole_list(name).values()]
            if not any(line.strip() for line in lines):
                return None
            count, partly = len(lines), None
            held = dict((other, [str(line) for line in whole_list(other).values()])
                        for other in kept_lists)
            for other in texts:
                if other not in written:
                    written[other] = spelled(texts[other])
            # A LIST OF THREE OR FEWER IS NAMED ON ITS OWN LINE, just above: only the
            # rest of each sentence is looked up, so where it stands loses nothing -
            # while the start printed there is the start of one line only.
            if count <= 3 and all(line[:60] in str(data[name]) for line in lines) \
                    and len(set(line[:60] for line in lines)) == count:
                found_in = []
                for line in lines:
                    here = [other for other in sorted(texts)
                            if written[other].count(spelled(line[:60])) == 1
                            and stands_in(spelled(line), written[other])]
                    here = here or [other for other in kept_lists if line in held[other]
                                    and sum(one[:60] == line[:60] for one in held[other]) == 1]
                    if not here:
                        found_in = []
                        break
                    if here[0] not in found_in:
                        found_in.append(here[0])
                if found_in:
                    return ("its %d line(s) are printed under %s - not printed again."
                            % (count, " and ".join(found_in)))
            for other in sorted(texts):
                where = in_text(lines, written[other])
                if where == "":
                    return "its %d line(s) are printed under %s - not printed again." % (count, other)
                partly = partly or (where and "its %d line(s) are printed under %s%s - not printed "
                                    "again." % (count, other, where))
            for other in kept_lists:
                if held[other] == lines:
                    return ("its %d line(s) are the same as under %s - not printed again."
                            % (count, other))
            # SHORT NAMES ARE PRINTED: 15 rooms by name read better than 15 numbers
            # to look up, and cost about as much. A sentence costs more than that.
            if max(len(line) for line in lines) <= 60 and sum(len(line) + 9 for line in lines) <= 600:
                return None
            places = []
            if len(set(lines)) == count:
                for other in sorted(kept_lists, key=lambda o: -sum(line in held[o] for line in lines)):
                    numbers = list(whole_list(other))
                    found = [numbers[held[other].index(line)] for line in lines
                             if held[other].count(line) == 1]
                    if len(found) == count:
                        places = [(other, found)]
                        break
                if not places:
                    left = list(lines)
                    for other in kept_lists:
                        numbers = list(whole_list(other))
                        mine = [line for line in left if held[other].count(line) == 1]
                        if mine:
                            places.append((other, [numbers[held[other].index(line)] for line in mine]))
                            left = [line for line in left if line not in mine]
                    if left:
                        places = []
            if places:
                return "its %d line(s) are %s - not printed again." % (count, " and ".join(
                    "number%s %s under %s" % ("" if len(found) == 1 else "s", numbers_said(found), other)
                    for other, found in places))
            if partly and len(partly) < sum(len(line) + 9 for line in lines):
                return partly
            return None

        candidates = [name for name in data if whole_list(name)]
        for name in sorted(candidates, key=lambda n: (-len(whole_list(n)), str(n))):
            where = where_printed(name)
            if where:
                printed_elsewhere[str(name)] = where
            else:
                kept_lists.append(name)

        def said_once(line, owner):
            """(One list item, or what stands for it where it repeats a value
            printed whole in this reply - word for word, nothing summarised; and
            True when it stands for PARTS of that value.)"""
            if len(line) >= 80:
                for other in sorted(texts):
                    if other != owner and texts[other].strip() == line.strip():
                        return "[word for word %s, printed in this reply]" % other, False
            cut = line.rstrip()
            tail = "." if cut.endswith(".") and not cut.endswith("..") else ""
            parts = (cut[:-1] if tail else cut).split("; ")
            if len(parts) < 2:
                return line, False
            for other in sorted(texts):
                if other == owner:
                    continue
                ref = texts[other].rstrip()
                ref_parts = (ref[:-1] if ref.endswith(".") else ref).split("; ")

                def match(part):
                    """(index of X's part this is, True when it is that part's end
                    after its "label: " head - not the part word for word)."""
                    for j, whole_part in enumerate(ref_parts):
                        if whole_part == part:
                            return j, False
                    for j, whole_part in enumerate(ref_parts):
                        if whole_part.endswith(part) and whole_part[:-len(part)].endswith(": "):
                            return j, True
                    return None, False

                marks = []
                for k, part in enumerate(parts):
                    head, (j, ended) = "", match(part)
                    if j is None and k == 0 and ": " in part[:40]:
                        head, rest = part.split(": ", 1)
                        head += ": "
                        j, ended = match(rest) if len(rest) >= 40 else (None, False)
                    marks.append((j, head, ended))
                same = set(k for k, (j, _head, _ended) in enumerate(marks)
                           if j is not None and len(parts[k]) - len(marks[k][1]) >= 40)
                if len(same) < 2:
                    continue
                out, k = [], 0
                while k < len(parts):
                    j, head, ended = marks[k]
                    if k not in same:
                        out.append(parts[k])
                        k += 1
                        continue
                    if ended:
                        # Not X's part word for word: say what it is - the end of
                        # that part, after its label - and never fold it into a run.
                        out.append("%s[the end of part %d of %s, after its label, word for word]"
                                   % (head, j + 1, other))
                        k += 1
                        continue
                    last = k
                    while last + 1 in same and not marks[last + 1][1] \
                            and not marks[last + 1][2] \
                            and marks[last + 1][0] == marks[last][0] + 1:
                        last += 1
                    first_no, last_no = j + 1, marks[last][0] + 1
                    out.append("%s[%s of %s, word for word]" % (
                        head, "part %d" % first_no if first_no == last_no
                        else "parts %d-%d" % (first_no, last_no), other))
                    k = last + 1
                return "; ".join(out) + tail, True
            return line, False

        lines = [""]
        parted = []
        cut = set()
        if data:
            width = max(len(str(name)) for name in data)
            for name in sorted(data):
                text = str(data[name])
                whole = items_arrived(name)
                # NOT CUT: the card's sentences. `report` is often the whole answer
                # of a report card, so it is cut only when the reply is too long.
                kept = (of_sentences(name) or str(name) in whole_names) and str(name) != "report"
                most = 0 if kept else share if str(name) == "report" else min(share or 15000, 15000)
                if list_size(text) is None and dictionary_size(text) is None \
                        and most and len(text) > most:
                    cut.add(str(name))
                    lines.extend(long_text(str(name), text, most, width))
                    continue
                lines.append("  %-*s  %s" % (width, name, data[name]))
                where = printed_elsewhere.get(str(name))
                if where:
                    lines.append("    " + where)
                elif whole:
                    rows = all(str(whole[number]).lstrip()[:1] in ("{", "[") for number in whole)
                    most = 0 if kept else 15000 if rows and not share else share
                    taken, printed = 0, 0
                    for number in whole:
                        shown, in_parts = said_once(str(whole[number]), str(name))
                        taken += len(str(number)) + len(shown) + 7
                        if most and printed and taken > most:
                            cut.add(str(name))
                            break
                        if in_parts:
                            parted.append(str(name))
                        lines.append("    %s. %s" % (number, shown))
                        printed += 1
                    count = max(list_size(data[name]) or 0, len(whole))
                    if printed < len(whole):
                        lines.append("    ... and %d more: the first %d of %d are shown, to keep this "
                                     "reply short%s" % (count - printed, printed, count, rest_is
                                                        if not record or count == len(whole) else
                                                        " - the first %d are in the run record: "
                                                        "heron_run_record run=%s" % (len(whole), record)))
                    elif count > len(whole):
                        lines.append("    ... and %d more: the first %d of %d are shown."
                                     % (count - len(whole), len(whole), count))
                size = dictionary_size(data[name])
                sent = arrived(name) if size else None
                if not sent:
                    continue
                first = list(sent)
                if str(name) not in whole_names:
                    stop = min(100, len(first))
                    if not record:
                        taken = sum(len(str(key)) + len(str(sent[key])) + 7 for key in first[:stop])
                        while stop < len(first):
                            taken += len(str(first[stop])) + len(str(sent[first[stop]])) + 7
                            if taken > 15000:
                                break
                            stop += 1
                    if share and not kept:
                        taken = 0
                        for at, key in enumerate(first[:stop]):
                            taken += len(str(key)) + len(str(sent[key])) + 7
                            if at and taken > share:
                                stop = at
                                break
                    first = first[:stop]
                coded = [key for key in first if is_code(sent[key]) or only_types(sent[key])]
                for key in first:
                    if key not in coded:
                        lines.append("    %s: %s" % (key, sent[key]))
                if coded:
                    lines.append("    %s: each holds code rather than data - not printed."
                                 % ", ".join(str(key) for key in coded))
                if len(first) < len(sent) and not record:
                    lines.append("    ... and %d more: the first %d of %d are shown, and no run "
                                 "record holds the rest. Read fewer at a time to see every one."
                                 % (size - len(first), len(first), size))
                elif len(first) < len(sent):
                    lines.append("    ... and %d more: the first %d of %d are shown - %s in the run "
                                 "record: heron_run_record run=%s"
                                 % (size - len(first), len(first), size,
                                    "every one is" if size <= len(sent)
                                    else "the first %d are" % len(sent), record))
                elif size > len(sent):
                    lines.append("    ... and %d more: the first %d of %d are shown. "
                                 "Read fewer at a time to see every one."
                                 % (size - len(sent), len(sent), size))
        return lines, parted, cut

    def settled(share):
        unsafe = set()
        while True:
            lines, parted, cut = printed_with(share, unsafe)
            if cut <= unsafe:
                return lines, parted
            unsafe |= cut

    # THE WHOLE REPLY, 60,000 CHARACTERS (row 5b-2444): the most each may have
    # that keeps it under, found by halving. The card's sentences alone may be
    # longer; then every table still shows its start.
    lines, parted = settled(None)
    if sum(len(line) + 1 for line in lines) > 60000:
        low, high = 500, 60000
        best = settled(low)
        while high - low > 500:
            middle = (low + high) // 2
            tried = settled(middle)
            if sum(len(line) + 1 for line in tried[0]) <= 60000:
                low, best = middle, tried
            else:
                high = middle
        lines, parted = best
    if parted:
        lines.append("  A [part N of X] in %s is the Nth \"; \"-separated part of X, printed "
                     "in this reply - word for word. A [the end of part N of X, after its "
                     "label] is what follows the label (the words up to the first \": \") "
                     "of X's Nth part - not the whole part." % " and ".join(sorted(set(parted))))
    if code:
        lines.append("  NOT PRINTED, holding code rather than data: %s."
                     % ", ".join(code))
    if only_kind:
        lines.append("  NOT PRINTED, because the add-in sends only what kind of thing it is: %s."
                     % ", ".join("%s (%s)" % (name, str(provides[name]).strip()) for name in only_kind))
    if fixed:
        lines.append("  NOT PRINTED, set once in the card's script and never changed: %s."
                     % ", ".join(fixed))

    held = []
    for name in sorted(data):
        size = dictionary_size(data[name])
        if size and not arrived(name):
            held.append(str(name))
    if held:
        one = len(held) == 1
        lines.append("  NOT SENT: what is in %s. Only how many entries %s "
                     "reached this reply."
                     % (held[0] if one else
                        ", ".join(held[:-1]) + " and " + held[-1],
                        "it holds" if one else "each holds"))
    return lines


def _card_constants(source, card_path):
    """
    `_script_constants` for the card at `card_path` and the script the door
    sent - or nothing, when the card cannot be read or the reading fails. A
    reply is never stopped, or shortened, by this: what cannot be read for
    certain is printed whole, as before (row 5b-2113).
    """
    import io
    try:
        with io.open(card_path, "r", encoding="utf-8") as handle:
            card_text = handle.read()
    except (OSError, UnicodeDecodeError):
        return []
    try:
        return _script_constants(source, card_text)
    except Exception:                                  # noqa: BLE001 - see above
        return []


def _only_kinds(source, card_path, provides):
    """
    The names of `provides` whose value is only the KIND of thing they hold: the
    add-in's `Describe` sends a single element, line or setting as its class
    ("curve Duct"), where in a list the same element gives its name (row
    5b-2488). Its repair is there, in C#; until then the line says nothing.

    BY THE CARD AND THE SCRIPT, NEVER BY THE WORD ALONE: "Duct" can be a real
    answer. The value must be one bare word, and the name must be declared as
    something that is no text, number or list - in the card's contract, or at
    the left margin of the script. What cannot be read for certain is printed.
    """
    import io
    import re
    try:
        with io.open(card_path, "r", encoding="utf-8") as handle:
            card = handle.read()
    except (OSError, UnicodeDecodeError):
        return []
    plain = ("string", "bool", "int", "long", "double", "float", "decimal", "short", "byte", "char",
             "object", "dynamic", "var", "ElementId", "Guid", "DateTime")

    def is_thing(kind):
        kind = kind.strip().strip("'\"").rstrip("?").split(".")[-1]
        return bool(re.match(r"^[A-Za-z_]\w*$", kind)) and kind not in plain

    declared = {}
    for found in re.finditer(r"(?m)^    - name: (\w+)[^\n]*\n((?:      [^\n]*\n|\s*\n)*)", card):
        kind = re.search(r"(?m)^      type: ([^#\n]+)", found.group(2))
        if kind:
            declared.setdefault(found.group(1), kind.group(1).strip())
    out = []
    for name, value in (provides or {}).items():
        value = str(value).strip()
        if not re.match(r"^[A-Z]\w*$", value) or value in ("NaN", "Infinity"):
            continue
        name = str(name)
        if name in declared:
            if is_thing(declared[name]):
                out.append(name)
            continue
        made = re.search(r"(?m)^([A-Za-z_][\w.]*\??)\s+%s\s*(?:=(?!=)([^;]*))?;" % re.escape(name), source or "")
        if not made or made.group(1) in ("return", "else", "throw"):
            continue
        given = (made.group(2) or "").strip()
        if '"' in given:
            continue        # a text, whatever its last words are
        if is_thing(made.group(1)) or (made.group(1) == "var" and (
                re.match(r"^%s\s*\.\s*\w+$" % re.escape(value), given)
                or any(is_thing(cast) for cast in
                       re.findall(r"\bas\s+([A-Za-z_][\w.]*)\s*(?::\s*null\s*)?$", given)))):
            out.append(name)
    return sorted(out)


def _declared_outputs(card_text):
    """
    The names a card's `contract: provides:` declares, read from the card's
    text - or None when no such block can be found, and then nothing is ever
    left out as a constant (`_script_constants`).

    STDLIB AND HAND-READ, like heron_bridge_client.fragment_needs, because the
    server runs where PyYAML may not. tests/test_reply_size.py compares it with
    PyYAML across the whole library.
    """
    contract = provides = False
    names = set()
    for raw in (card_text or "").splitlines():
        line = raw.rstrip()
        stripped = line.strip()
        if not stripped or stripped.startswith("#"):
            continue
        indent = len(line) - len(line.lstrip())
        if indent == 0:
            if provides:
                break
            contract = stripped == "contract:"
            continue
        if not contract:
            continue
        if indent == 2:
            if provides:
                break
            provides = stripped == "provides:"
            continue
        if provides and stripped.startswith("- name:"):
            name = stripped[len("- name:"):].split("#", 1)[0].strip().strip("'\"")
            if name:
                names.add(name)
    return names if provides else None


def _reads_that_leave(cards, name, kind):
    """
    Every capability of `cards` (the paths of the cards) that ONLY READS and
    leaves `name` with the type `kind`, sorted - or None when there is none to read.

    ONLY A READ IS NAMED. A tool that changes the model can leave the same name -
    DIMENSION_ROOMS leaves `values`, a length per dimension it draws - and naming
    it as the way to fill an input would send a chat off to draw dimensions.
    Read by hand for `_declared_outputs`' reason. Opens every card, so it is
    asked under a refusal and nowhere else.
    """
    if not cards:
        return None
    found = []
    for path in cards:
        try:
            with open(path, encoding="utf-8") as card:
                text = card.read()
        except (OSError, UnicodeDecodeError):
            continue
        capability, reads, contract, provides, current = None, False, False, False, None
        for raw in text.splitlines():
            line = raw.split(" #", 1)[0].rstrip()
            stripped = line.strip()
            if not stripped or stripped.startswith("#"):
                continue
            indent = len(line) - len(line.lstrip())
            if indent == 0:
                if stripped.startswith("capability:"):
                    capability = stripped.split(":", 1)[1].strip()
                elif stripped.startswith("risk:"):
                    reads = stripped.split(":", 1)[1].strip().strip("'\"") in ("READ", "ANALYZE")
                contract, provides = stripped == "contract:", False
            elif contract and indent == 2:
                provides = stripped == "provides:"
            elif provides and stripped.startswith("- name:"):
                current = stripped.split(":", 1)[1].strip().strip("'\"")
            elif provides and stripped.startswith("type:") and current == name and reads \
                    and stripped.split(":", 1)[1].strip().strip("'\"").replace(" ", "") == kind:
                found.append(capability)
    return sorted(set(c for c in found if c))


def _only_from_a_step_lines(needs, said, cards):
    """
    Under "'values' was never supplied": that this input cannot be typed, and
    which tool leaves it (row 5b-2437) - or [] when no input `said` names is one.

    A MAP HERON FILLS FROM AN EARLIER STEP - a number per element, a text per
    element. The add-in's sentence says it was not supplied, so it was typed, as
    `<id>=10`, and typed again another way. An element list has its own line
    (`_by_id_lines`); a map marked `source: request` IS typed.
    """
    lines = []
    for need in needs or []:
        name = (need or {}).get("name")
        kind = ((need or {}).get("type") or "").replace(" ", "")
        if not kind.startswith("IDictionary<") or need.get("source") in ("request", "ambient"):
            continue
        if "'%s'" % name not in said and "'%s (" % name not in said:
            continue
        left = _reads_that_leave(cards, need.get("binds") or name, kind)
        lines.append("  '%s' cannot be typed: Heron takes it only from the step before, a "
                     "value for each element." % name)
        if left is None:
            lines.append("  Which tool leaves it could not be read.")
        elif left:
            lines.append("  Run %s through revit_read first, then this with expect_from "
                         "naming that step." % " or ".join(left))
        else:
            lines.append("  No tool that only reads the model leaves it yet, so this job cannot "
                         "be done through Heron: tell the user, and send nothing more for it.")
    return lines


def _script_constants(source, card_text):
    """
    The top-level variables of a card's C# script that are SET ONCE FROM
    LITERALS AND NEVER CHANGED - so what they hold is the script's, the same
    on every call, and says nothing about the model (row 5b-2113, issue #1576).

    `Report` hands back every variable a script declares, and a card keeps its
    unit factors and lookup tables there: `pascal 0.3048`, `perVolt
    10.7639104167097`, `halfMillimetre`, `shownAs` (6 lines), `fieldNames`
    (17 lines), `kindFields`, `everyKind`, `ductFlow id -1013405`. Measured on
    2026-12-01, a fan coil unit family build on Revit 2020: the chat carried
    them on every one of 165 calls.

    BY THE SCRIPT, NOT BY THE VALUE. `0.3048` or `id -1013405` can be a real
    answer; only the source can say it was typed there. A name counts only
    when ALL of these hold, and anything this cannot read for certain counts
    as data and is printed as before:

      - it is declared at the left margin, outside every brace - a variable
        `Report` can hand back - by `var`, a type or `const`, with one
        declarator;
      - what it is set to holds only literals, `new`, keywords, names that
        start with a capital (types and their static members, never the clock,
        a file or chance) and constants declared above it - no lowercase
        variable, so nothing read from the model, and no `=>` or `$"`;
      - it is not an empty `new X()`, which a script fills later;
      - nowhere in the script is it assigned, stepped, indexed into, passed by
        ref or out, or sent a method that changes a collection;
      - the card does not declare it as an output. A declared output is always
        printed, and with no `provides:` block read, nothing is left out.
    """
    import re

    declared = _declared_outputs(card_text)
    if declared is None or not source:
        return []

    # THE SCRIPT WITH ITS COMMENTS AND THE INSIDE OF EVERY TEXT BLANKED, same
    # length - so a brace, a word or an `=` inside a string is not code. An
    # interpolated string keeps its `$`, which makes what holds it impure.
    text = source
    out = []
    i, n = 0, len(text)
    while i < n:
        c = text[i]
        nxt = text[i + 1] if i + 1 < n else ""
        if c == "/" and nxt == "/":
            end = text.find("\n", i)
            end = n if end < 0 else end
            out.append(" " * (end - i))
            i = end
        elif c == "/" and nxt == "*":
            end = text.find("*/", i + 2)
            end = n if end < 0 else end + 2
            out.append("".join(ch if ch == "\n" else " " for ch in text[i:end]))
            i = end
        elif c == '"' or (c == "@" and nxt == '"') or (c == "$" and nxt in '"@'):
            start = i
            verbatim = False
            while i < n and text[i] in "$@":
                verbatim = verbatim or text[i] == "@"
                i += 1
            out.append(text[start:i] + '"')
            i += 1
            while i < n:
                if verbatim and text[i] == '"' and i + 1 < n and text[i + 1] == '"':
                    out.append("  ")
                    i += 2
                elif not verbatim and text[i] == "\\":
                    out.append("  ")
                    i += 2
                elif text[i] == '"':
                    break
                else:
                    out.append("\n" if text[i] == "\n" else " ")
                    i += 1
            out.append('"')
            i += 1
        elif c == "'":
            end = i + 1
            while end < n and text[end] != "'":
                end += 2 if text[end] == "\\" else 1
            out.append("'" + " " * max(0, min(end, n) - i - 1) + "'")
            i = end + 1
        else:
            out.append(c)
            i += 1
    code = "".join(out)[:n]

    declaration = re.compile(
        r"(?:const\s+)?(?:var|[A-Za-z_][\w.]*(?:<[^;=(){}]*>)?(?:\[\])*\??)"
        r"\s+([A-Za-z_]\w*)\s*=(?![=>])")
    not_a_type = ("return", "else", "case", "goto", "throw", "await", "yield",
                  "new", "using", "if", "while", "for", "foreach", "switch", "lock")
    allowed_words = ("new", "true", "false", "null", "string", "int", "double",
                     "float", "decimal", "long", "short", "byte", "bool", "char",
                     "object", "uint", "ulong", "ushort", "sbyte", "typeof",
                     "nameof", "default", "sizeof", "checked", "unchecked")
    unsteady = ("DateTime", "DateTimeOffset", "Guid", "Environment", "Random",
                "File", "Directory", "Path", "Process", "Stopwatch", "Thread",
                "Task", "Console", "AppDomain", "Activator", "Interlocked",
                "Timer", "TimeZoneInfo")
    changers = ("Add", "AddRange", "Insert", "InsertRange", "Remove", "RemoveAt",
                "RemoveAll", "RemoveRange", "RemoveWhere", "Clear", "Sort",
                "Reverse", "Push", "Pop", "Enqueue", "Dequeue", "TryAdd",
                "TryRemove", "UnionWith", "ExceptWith", "IntersectWith",
                "SymmetricExceptWith", "SetValue", "Fill", "Resize", "Set")

    found = []
    depth = 0
    position = 0
    for line in code.split("\n"):
        start = position
        position += len(line) + 1
        if depth == 0 and line[:1] not in (" ", "\t", ""):
            match = declaration.match(line)
            head = line.split(None, 1)[0] if line.split() else ""
            if match and head not in not_a_type:
                found.append((match.group(1), start + match.end()))
        for ch in line:
            if ch in "({[":
                depth += 1
            elif ch in ")}]":
                depth = max(0, depth - 1)

    constants = []
    for name, begin in found:
        if name in declared or name in constants:
            continue
        # What it is set to: up to the `;` that ends the statement.
        level, end = 0, begin
        while end < n:
            ch = code[end]
            if ch in "({[":
                level += 1
            elif ch in ")}]":
                level -= 1
            elif ch == ";" and level <= 0:
                break
            elif ch == "," and level == 0 and re.match(r"\s*[A-Za-z_]\w*\s*=(?![=>])", code[end + 1:end + 80]):
                end = -1        # a second declarator: `int a = 1, b = 2;`
                break
            end += 1
        if end < 0 or end >= n:
            continue
        value = code[begin:end].strip()
        if not value or "=>" in value or "$" in value:
            continue
        if re.match(r"^new\s[^({]*\(\s*\)$", value) or re.match(r"^new\s[^({]*\{\s*\}$", value) \
                or re.match(r"^new\s[^({\[]*\[[^\]]+\]$", value):
            continue        # empty, or an array made to a size - both filled later
        pure = True
        tokens = list(re.finditer(r"\d[\w.]*|[A-Za-z_]\w*|\S", value))
        for k, token in enumerate(tokens):
            word = token.group(0)
            if not (word[0].isalpha() or word[0] == "_"):
                continue
            if k > 0 and tokens[k - 1].group(0) == ".":
                continue
            if word in allowed_words or word in constants:
                continue
            if word[0].isupper() and word not in unsteady:
                continue
            pure = False
            break
        if not pure:
            continue
        # NEVER CHANGED, anywhere in the script.
        own = r"(?<![\w.])" + re.escape(name) + r"\b"
        changed = False
        for hit in re.finditer(own, code):
            if hit.end() <= begin and re.match(r"\s*=$", code[hit.end():begin]):
                continue        # the declaration itself
            # WHAT FOLLOWS THE NAME, past any index and member read - so
            # `placedBefore[0].Add(x)` and `table[k].Count += 1` are changes too.
            after = code[hit.end():hit.end() + 300]
            before = code[max(0, hit.start() - 40):hit.start()]
            member = None
            while True:
                step = re.match(r"\s*\[[^\]\n]*\]", after) or re.match(r"\s*\.\s*(\w+)", after)
                if not step:
                    break
                member = step.group(1) if step.re.groups else None
                after = after[step.end():]
            if re.match(r"\s*(=(?![=>])|\+=|-=|\*=|/=|%=|&=|\|=|\^=|<<=|>>=|\?\?=|\+\+|--)", after) \
                    or (member in changers and re.match(r"\s*\(", after)) \
                    or re.search(r"(\+\+|--|\bref\s|\bout\s)\s*$", before) \
                    or re.search(r"\bArray\s*\.\s*\w+\s*\(\s*$", before):
                changed = True
                break
            # HANDED WHOLE TO ONE OF THE SCRIPT'S OWN HELPERS, which may fill
            # it - `measureLines(countsBefore, placedBefore)`. A helper is a
            # lowercase name; `string.Join(", ", names)` and the like read only.
            if value.startswith("new") and re.match(r"\s*[,)]", after) \
                    and re.search(r"[(,]\s*$", code[max(0, hit.start() - 40):hit.start()]):
                level, back = 0, hit.start() - 1
                while back >= 0:
                    if code[back] == ")":
                        level += 1
                    elif code[back] == "(":
                        if level == 0:
                            break
                        level -= 1
                    back -= 1
                callee = re.search(r"([A-Za-z_]\w*)\s*$", code[max(0, back - 60):max(0, back)])
                word = callee.group(1) if callee else ""
                preceded = code[max(0, back - 60):max(0, back)][:callee.start(1)] if callee else ""
                if word and word[0].islower() and word not in allowed_words \
                        and not preceded.rstrip().endswith("."):
                    changed = True
                    break
        if not changed:
            constants.append(name)
    return sorted(constants)
