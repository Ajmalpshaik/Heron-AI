#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The duct, pipe, wire and system tools see every joint, make the kind that was
asked for, and never take an unknown word as a yes. Held in the C# and the cards
of twelve tools, read as text.

    python tests/test_mep_joints_and_words.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES rows 5b-2332 and 5b-2334 (issue #2119), 5b-2337 (issue #2120),
5b-2341 (issue #2121) and 5b-2342 (issue #2122). A branch tapped into a main was
not disconnected and nothing was said; a fall was put on the wrong end because a
word was not known; a wire style nobody has was drawn as an arc.

Nothing here runs Revit. What a tap's connector does when it is let go, or what
a ray meets at distance 0, is each card's proof, owed. What this holds is each
rule the change makes, so that undoing one reads FAIL. 56 of the 57 checks failed
on the code before the change (main, 2026-12-26); the other holds something that
must not change, the text CHECK_FLOW_DIRECTION reports.
"""

import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

passes = [0]
failures = []


def check(ok, what):
    if ok:
        passes[0] += 1
        print("  PASS  " + what)
    else:
        failures.append(what)
        print("  FAIL  " + what)


def text_of(slug, *parts):
    path = os.path.join(ROOT, "brain", "fragments", slug, *parts)
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def code_of(slug):
    """The C# with its comment lines gone and every run of blanks one space, so
    a rule is found in what runs and never in a sentence about it."""
    lines = [line for line in text_of(slug, "impl", "any", "fragment.cs").splitlines()
             if not line.strip().startswith("//")]
    return re.sub(r"\s+", " ", " ".join(lines))


def outputs(slug):
    """{output name: its lines} under the card's `provides:`."""
    card = text_of(slug, "fragment.yaml")
    block = re.split(r"(?m)^  provides:\n", card, maxsplit=1)[1]
    block = re.split(r"(?m)^(?=[a-z#])", block, maxsplit=1)[0]
    found = {}
    for part in re.split(r"(?m)^    - name: ", block)[1:]:
        name, _, rest = part.partition("\n")
        found[name.strip()] = rest
    return found


def at_least(slug, version):
    now = int(re.search(r"(?m)^version: (\d+)", text_of(slug, "fragment.yaml")).group(1))
    check(now >= version, "%s: its version was raised with its C# (%d or later)" % (slug, version))


def declares(slug, name, role):
    check("role: " + role in outputs(slug).get(name, ""),
          "%s: `%s` is declared, as %s" % (slug, name, role))


def in_order(code, *pieces):
    """Every piece is there, each after the one before it."""
    at = -1
    for piece in pieces:
        at = code.find(piece, at + 1)
        if at < 0:
            return False
    return True


def disconnect():
    slug = "disconnect-connectors"
    code = code_of(slug)
    at_least(slug, 2)
    declares(slug, "nothingToDisconnect", "accounting")
    check("if (mine.ConnectorType != ConnectorType.End) continue;" not in code
          and "mine.ConnectorType != ConnectorType.Curve" in code,
          "%s: a tap on this element's side is a joint" % slug)
    check("if (other.ConnectorType != ConnectorType.End) continue;" not in code
          and "other.ConnectorType != ConnectorType.Curve" in code,
          "%s: and a tap on the other side is too" % slug)
    check(in_order(code, "joints.Add(Tuple.Create(mine, other, other.Owner.Id));",
                   "foreach (var joint in joints)", "mine.DisconnectFrom(other);"),
          "%s: every joint is listed before the first is broken" % slug)
    check("!mine.IsValidObject || !other.IsValidObject || !mine.IsConnectedTo(other)" in code,
          "%s: a connector that went with its tap is not asked anything" % slug)
    check(in_order(code, "mine.DisconnectFrom(other);",
                   "if (mine.IsValidObject && other.IsValidObject && mine.IsConnectedTo(other))",
                   "disconnected++;"),
          "%s: a break is read back before it is counted" % slug)
    check("element as FabricationPart" in code,
          "%s: a fabrication part's own connectors are read" % slug)
    check("no connectors were found on it" in code and "it is joined to nothing" in code,
          "%s: an element with nothing to disconnect is named" % slug)


def hvac_zone():
    slug = "create-hvac-zone"
    code = code_of(slug)
    at_least(slug, 3)
    check("findings" in outputs(slug), "%s: `findings` is declared" % slug)
    check('GetProperty("IsDefaultZone")' in code and "!isTheDefaultZone(before)" in code,
          "%s: the project's Default zone is not another zone" % slug)
    check('refused.Add(string.Format("{0} space(s)' not in code
          and code.count('string.Format("{0} space(s)') >= 2
          and not [said for said in re.findall(r"refused\.Add\((?:[^;\"]|\"[^\"]*\")*;", code) if "{0} space(s)" in said],
          "%s: what was done is never in `refused`" % slug)
    check("removed HVAC zone creation from the API" not in code,
          "%s: it does not say Revit has no call left - 2027 has another" % slug)
    # Version 4 (row 5b-2334): on Revit 2027 a zone is made, of a type that is named.
    at_least(slug, 4)
    route = code[code.find("#if REVIT2027_OR_GREATER"):code.find("#else")]
    check("GenericZone.CreateSpaceBased(doc, chosen[0].Id" in route
          and "SystemZoneElementType.CreateSpaceBased" not in code,
          "%s: Revit 2027 makes the zone of the type named, and never makes a type" % slug)
    check("askedType.Length == 0" in route and "chosen.Count != 1" in route
          and route.count("+ typeList") + route.count(", typeList))") == 2,
          "%s: no type named, or one not there, is refused naming the types there are" % slug)
    check("made.GetSpaceIds()" in route and "if (still.Contains(id)) inBoth++;" in route,
          "%s: what is in the new zone, and what left another, is read back" % slug)
    given = re.search(r"- name: zoneType\n(?:      .*\n)+", text_of(slug, "fragment.yaml"))
    check(given and "optional: true" in given.group(0) and 'absent: ""' in given.group(0),
          "%s: zoneType may be left out - Revit 2020 to 2026 needs none" % slug)
    # Version 5 (row 5b-3055): how it behaves is run in tests/test_tags_zones_and_templates_run.py.
    at_least(slug, 5)
    check("made.AddSpaces(going)" in route, "%s: Revit 2027 adds to a zone that is there by its own call" % slug)


def system_type():
    slug = "create-mep-system-type"
    code = code_of(slug)
    at_least(slug, 3)
    clash = code.find("ALREADY the abbreviation of another")
    check(clash > 0 and "refused.Add" not in code[clash - 120:clash]
          and "clashNote = string.Format(" in code[clash - 120:clash],
          "%s: an abbreviation set as asked is not refused" % slug)
    check("if (clash && abbreviationSet)" in code and 'note += ". " + clashNote' in code,
          "%s: the clash is said in `note`, and only when it was set" % slug)


def ray_hit():
    slug = "move-to-ray-hit"
    code = code_of(slug)
    at_least(slug, 2)
    declares(slug, "alreadyThere", "accounting")
    check("if (away <= 0 || away > maxDistance) continue;" not in code,
          "%s: a surface at distance 0 is not dropped unasked" % slug)
    check("if (away <= OnIt)" in code and "if (side < 0) continue;" in code
          and "unit.Negate()" in code and "away <= 0 " not in code,
          "%s: and one it is leaving, like the floor under it, still is - rounding allowed for" % slug)
    check("Math.Abs(travel) < OnIt" in code,
          "%s: on it is the same distance where it is asked and where the move is made" % slug)
    check("findings" in outputs(slug) and "if (bestSide == 0) oneFace.Add(element.Id);" in code
          and "gives only one face" in code,
          "%s: a surface with one face, which could be either, is said" % slug)
    check(in_order(code, "alreadyThere.Add(element.Id); continue;",
                   "ElementTransformUtils.MoveElement(", "snapped++;"),
          "%s: a move of nothing is not made and not counted" % slug)


def slope():
    slug = "set-mep-slope"
    code = code_of(slug)
    at_least(slug, 2)
    check('anchor != "start" && anchor != "end" && anchor != "low" && anchor != "high"' in code,
          "%s: an unknown end to hold is refused" % slug)
    check("if (!(slopeRatio > 0) || double.IsInfinity(slopeRatio))" in code
          and "double.IsNaN(maxEndMoveMm)" in code,
          "%s: a ratio not above 0, and a limit that is no number, are refused" % slug)
    check(in_order(code, "foreach (var element in elements) { if (!asked) break;",
                   "location.Curve = fixedEnd == a ? Line.CreateBound(a, target) : Line.CreateBound(target, b);"),
          "%s: and nothing is moved when one of them is" % slug)
    check('if (anchor.Length == 0) { anchor = "low";' in code,
          "%s: an empty value still holds the lower end" % slug)
    check(in_order(code, "foreach (var element in elements)", "if (endNotNamed && sloped > 0)",
                   "No end to hold was named"),
          "%s: and that is said only when a run was sloped" % slug)
    after = code.split("step.Commit();")[-1].split("findings.Add(string.Format(")[0]
    check("try {" in after and "catch (Exception)" in after and "get_Parameter" in after,
          "%s: a slope that will not read back does not make a done run refused too" % slug)
    check(code.count("step.RollBack();") == 3 and code.count("step.Commit();") == 1,
          "%s: a run that did not land is put back as it was" % slug)


def wires():
    slug = "create-wires"
    code = code_of(slug)
    at_least(slug, 2)
    check('style == "" || style == "arc" || style == "chamfer" || style == "straight"' in code
          and in_order(code, "else if (!styleKnown) refusal =", "Wire.Create("),
          "%s: an unknown wiring style is refused before a wire is drawn" % slug)
    check("it is arc or chamfer (straight is chamfer)" in code
          and "straight" in text_of(slug, "fragment.yaml").split("- name: wiringStyle")[0][-300:],
          "%s: the refusal and the card name every word it takes" % slug)
    check("points != null && points.Count == 1" in code,
          "%s: one point alone is said not to have been used" % slug)


def routing_preferences():
    slug = "copy-routing-preferences"
    code = code_of(slug)
    at_least(slug, 3)
    check(in_order(code, "wantedJunction = sourceManager.PreferredJunctionType;",
                   "manager.AddRule(group, rebuilt);",
                   "manager.PreferredJunctionType = wantedJunction.Value;", "step.Commit();"),
          "%s: tee or tap is copied with the Junctions rules, in the same step" % slug)
    check("if (after == partIds.Count && junctionHeld)" in code,
          "%s: and read back before it is counted" % slug)


def counts_before():
    for slug, version, asked, silent_when in (
            ("add-electrical-distribution", 3,
             "if (settings != null && (isVoltage || isDistribution)) { readLists(); before.AddRange(",
             '(!counted ? ""'),
            ("add-load-classification", 2,
             "if (isLoad || isFactor) { readLists(); before.AddRange(",
             '(!isLoad && !isFactor ? ""')):
        code = code_of(slug)
        at_least(slug, version)
        check(asked in code and "if (refused.Count == 0) readLists();" not in code
              and "if (refused.Count == 0) { readLists();" not in code,
              "%s: the count before is read when a run is refused too" % slug)
        check(silent_when in code,
              "%s: and no count is given where none was read" % slug)
    code = code_of("add-load-classification")
    check(code.count("wholeOrNothing(() =>") == 2 and "step.RollBack();" in code,
          "add-load-classification: an item Revit would not finish is taken out again")


def flow_direction():
    slug = "check-flow-direction"
    code = code_of(slug)
    at_least(slug, 2)
    check('a + "/" + connector.Id' in code and 'b + "/" + other.Id' in code
          and "if (!seen.Add(key)) continue;" not in code,
          "%s: a joint is known by its two connectors, not its two elements" % slug)
    check("if (other.Owner is MEPSystem) continue;" in code,
          "%s: the system a connector belongs to is not a joint" % slug)
    check('string key = string.CompareOrdinal(a, b) <= 0 ? a + " | " + b' in code,
          "%s: what is reported is still the two element ids" % slug)
    check("name(bothOut, key);" in code and "name(bothIn, key);" in code
          and "another joint between the same two" in code,
          "%s: a second bad joint between the same two is told from the first" % slug)


def mep_system():
    slug = "read-mep-system"
    code = code_of(slug)
    at_least(slug, 2)
    declares(slug, "systemAbbreviation", "result")
    check("RBS_DUCT_PIPE_SYSTEM_ABBREVIATION_PARAM" in code
          and "if (!string.IsNullOrEmpty(abbreviation)) systemAbbreviation[element.Id]" in code,
          "%s: the abbreviation is read, and never given as an empty text" % slug)


def openings():
    slug = "audit-mep-openings"
    code = code_of(slug)
    at_least(slug, 3)
    # The loop alone, to its own closing brace: what comes after it has breaks of its own.
    after = code.split("foreach (var pair in services)")[-1]
    depth, end = 0, len(after)
    for at, mark in enumerate(after):
        depth += {"{": 1, "}": -1}.get(mark, 0)
        if mark == "}" and depth == 0:
            end = at
            break
    loop = after[:end]
    check("throughCount++;" in loop and "break;" not in loop,
          "%s: every service through an opening is counted" % slug)
    check('" more"' in code and 'through.Add("...")' not in code
          and "throughCount, string.Join" in code,
          "%s: six are named and the rest are a number" % slug)


def main():
    for part in (disconnect, hvac_zone, system_type, ray_hit, slope, wires, routing_preferences,
                 counts_before, flow_direction, mep_system, openings):
        try:
            part()
        except (KeyError, IndexError, AttributeError) as why:
            check(False, "%s could not be asked: %r" % (part.__name__, why))
    print("\n%d passed, %d failed" % (passes[0], len(failures)))
    for failure in failures:
        print("  FAIL  " + failure)
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
