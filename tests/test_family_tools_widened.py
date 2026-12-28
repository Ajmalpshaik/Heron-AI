#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What the family tools were widened with on 2026-12-27, run without Revit.

    python tests/test_family_tools_widened.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
  SET_FAMILY_FORMULA  issue #2157 - a family with 42 formulas took 42 calls and 42
                      entries in Revit's Undo list. A list of them is one call.
  COMBINE_FAMILY_FORMS  issue #2214 - a refusal named the solid, never the void.
  REPORT_FAMILY_FORMS   issue #2216 - the size said was of the forms as drawn, the
  FLEX_FAMILY           voids with them. The size left once they have cut, in the
                        current type and in each type.
  SELECT_LOADED_FAMILY  issue #2211 - a new card: nothing picked a loaded family by
                        its name, so one was deleted by its place in a list.
  SET_FAMILY_CONNECTOR_ROLES  row 5b-2251 - one call gave every connector the same
                        settings, so each connector of a coupling took its own call.
  LABEL_FAMILY_RADIUS   row 5b-2224 - a plain blend's base and top circles were
                        refused, so a cone could not follow a parameter.
  LOCK_FORM_SKETCH_TO_PLANES  row 5b-2223 - "profiles" after a swept blend locks its
                        two end shapes, which drifted off the path.
  SET_FAMILY_FORM_ENDS  issue #2213 - a new card: a form 0.1 mm too deep was deleted
                        and built again, for nothing changed the ends of one.

HOW IT RUNS WITHOUT REVIT
-------------------------
The rules touch no Revit type and are marked "RUN WITHOUT REVIT" in each card.
They are compiled as they stand there and run on made-up values. What Revit is
asked, and in what order, is read as text.

WHAT IT CANNOT SAY: what Revit does. NOT RUN in any Revit.
"""

import glob
import importlib.util
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "region_small_arcs", os.path.join(HERE, "test_region_small_arcs.py"))
REGION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REGION)

check = REGION.check

# A list of formulas, and the family it is for.
FORMULA_HELPERS = """
var own = new List<string> { "Width", "Height", "Neck Top", "Neck", "Size = Big", "Label", "Kit", "A", "B", "LA", "LB", "LC", "LD", "LE", "LF" };
// "LB=LA / 2|LC=LD * 2" as rows, and the names in the order they are set in, or worked out again in.
Func<string, List<string[]>> asRows = text => text.Split('|').Select(r => new[] { r.Substring(0, r.IndexOf('=')), r.Substring(r.IndexOf('=') + 1) }).ToList();
Func<string, string> ordered = text => string.Join(",", setOrder(asRows(text), own).Select(i => asRows(text)[i][0]));
Func<string, string, string> again = (set, text) => string.Join(",", workedAgain(set.Split(',').ToList(), asRows(text), own));
Func<string, string> listed = text =>
{
    var problems = new List<string>();
    var pairs = formulaPairs(text, own, problems);
    return string.Join(" | ", pairs.Select(p => p[0] + " <- " + p[1])) + (problems.Count > 0 ? " !! " + string.Join("; ", problems) : "");
};
// Things that are taken only once others have been: `needs` says which.
Func<string, string> rounds = needs =>
{
    var asks = needs.Split(',');
    var taken = new List<string>();
    var tries = 0;
    var left = takeInRounds(asks.Length, i =>
    {
        tries++;
        if (asks[i] == "never" || (asks[i] != "" && !taken.Contains(asks[i]))) return "refused at try " + tries;
        taken.Add(i.ToString());
        return null;
    });
    return string.Join("", taken) + "/" + string.Join(";", left.OrderBy(l => l.Key).Select(l => l.Key + " " + l.Value));
};
"""

# A void clear of a solid, and what is said of the voids one at a time.
VOID_HELPERS = """
Func<string, string, string> clear = (a, b) =>
{
    var gap = clearBy(a.Split(',').Select(double.Parse).ToArray(), b.Split(',').Select(double.Parse).ToArray());
    return gap == null ? "not clear" : gap.Item1 + gap.Item2;
};
var bad = new[] { "void A", "Revit leaves out solid S", "0.04 mm from a face" };
var good = new[] { "void B", null, "" };
"""

REACH_HELPERS = """
Func<string, double[]> box = t => t.Split(',').Select(v => double.Parse(v) / 304.8).ToArray();
Func<string> grown = () =>
{
    var reach = noReach();
    takeIn(reach, 1, -2, 3); takeIn(reach, -4, 5, 3);
    return string.Join(",", reach);
};
"""
TYPE_HELPERS = """
Func<string, string> asked = t => { var names = typesAsked(t); return names == null ? "values" : names.Count + ":" + string.Join("|", names); };
"""

PICK_HELPERS = """
var loaded = new List<string[]>
{
    new[] { "Bracket A", "101", "aa-1" }, new[] { "Bracket A Wide", "102", "aa-2" },
    new[] { "Tag", "103", "aa-3" }, new[] { "TAG", "104", "aa-4" },
};
Func<string, string> pick = asked =>
{
    var went = whichFamilies(asked, loaded);
    return string.Join(",", went.Item1) + "/" + went.Item2;
};
"""

WHERE_HELPERS = """
// "f:A,B;A:C" - what each stands in; the outermost of what f is in.
Func<string, string> outer = text =>
{
    var rows = text.Split(';').Select(r => r.Split(':')).ToDictionary(r => r[0], r => r[1].Split(',').Where(n => n != "").ToList());
    return string.Join(",", outermost("f", id => rows.ContainsKey(id) ? rows[id] : new List<string>()));
};
Func<string, bool, double, string> where = (text, angle, now) =>
{
    var went = endAsked(text, angle, now);
    return went.Item1.HasValue ? Math.Round(went.Item1.Value, 6).ToString(System.Globalization.CultureInfo.InvariantCulture) : went.Item2;
};
// Where it lay, its ends then; where it lies, its ends now. "" is a place Revit gave none for.
Func<string, double[]> pair = t => t == "" ? null : t.Split(',').Select(double.Parse).ToArray();
Func<string, string, string, string, string> stood = (before, was, after, now) =>
{
    var went = stoodStill(pair(before), pair(was), pair(after), pair(now), 0.01);
    return went.HasValue ? went.Value ? "stayed" : "moved" : "not known";
};
// "a 100 90;b 5 ?" - a name, its volume before and after, "?" where none was read.
Func<string, string> volumes = text =>
{
    var went = volumesSaid(text.Split(';').Where(r => r != "").Select(r => r.Split(' ')).Select(r => Tuple.Create(r[0],
        r[1] == "?" ? (double?)null : double.Parse(r[1]), r[2] == "?" ? (double?)null : double.Parse(r[2]))).ToList());
    return went.Item1 + " / " + went.Item2 + " / " + string.Join(", ", went.Item3);
};
"""

END_HELPERS = """
Func<string, string, string> uses = (first, rows) => string.Join(",", usesAny(first.Split(',').ToList(),
    rows.Split('|').Select(r => r.Split('=')).ToList(), new List<string> { "Gap", "Rim", "Rim Radius", "Lip", "RX", "XD" }));
Func<string, string> ended = text => { var went = formAndEnd(text); return went.Item1 + "/" + went.Item2; };
Func<string, double[]> box = t => t.Split(',').Select(v => double.Parse(v) / 304.8).ToArray();
Func<string, string, int, string> shifted = (a, b, along) => { var went = formShift(box(a), box(b), along); return went.Item1 + "/" + went.Item2; };
"""

SET_HELPERS = """
Func<string, string> whom = entry => { var w = forWhom(entry); return (w.Item1 ?? "every one named") + " / " + w.Item2; };
// Rows as "id,id>key=value" or ">key=value" for every connector named; a key's part before "-" is its one word.
Func<string, string, string> parted = (named, rows) =>
{
    var went = settingSets(named.Split(',').Where(n => n != "").ToList(), rows.Split(';').Select(r => Tuple.Create(
        r[0] == '>' ? null : r.Substring(0, r.IndexOf('>')).Split(',').ToList(), r.Substring(r.IndexOf('>') + 1))).ToList(),
        s => s.Split('=')[0].Split('-')[0]);
    return string.Join(" | ", went.Item1.Select(x => string.Join(",", x.Item1) + " gets " + string.Join(" + ", x.Item2)))
        + (went.Item2.Count > 0 ? " !! " + string.Join("; ", went.Item2) : "");
};
"""

# (card, what must be in a marked region of it, helpers,
#  [(what it holds, the C# asked, what it must say)])
PARTS = [
    ("set-family-formula", ("formulaPairs", "takeInRounds", "quotesIn", "usedIn", "setOrder", "workedAgain"), "#2157", FORMULA_HELPERS, [
        ("two pairs, in the order given", r'listed("Neck Top = Height + 60 mm; Width = 600 mm")',
         "Neck Top <- Height + 60 mm | Width <- 600 mm"),
        ("a semicolon inside brackets parts nothing",
         r'listed("Width = size_lookup(Label; \"W\"; 1; Height); Height = 5")',
         'Width <- size_lookup(Label; "W"; 1; Height) | Height <- 5'),
        ("nor one inside a quoted text", r'listed("Label = \"a; b = c\"; Width = 5")',
         'Label <- "a; b = c" | Width <- 5'),
        ("nothing after the equals sign clears", 'listed("Width =; Height = 5")', "Width <-  | Height <- 5"),
        ("only the first equals sign parts name and formula", 'listed("Width = if(Kit = 1, 2, 3); Height = 5")',
         "Width <- if(Kit = 1, 2, 3) | Height <- 5"),
        ("the longest name of the family's own is the one read", 'listed("Neck Top = 1; Neck = 2")',
         "Neck Top <- 1 | Neck <- 2"),
        ("a name that holds an equals sign is read whole", 'listed("Size = Big = 1; Width = 2")',
         "Size = Big <- 1 | Width <- 2"),
        ("a name the family has not got is kept, to be said by name", 'listed("Wdth = 1; Height = 2")',
         "Wdth <- 1 | Height <- 2"),
        ("a name given twice is said", 'listed("Width = 1; Width = 2")',
         'Width <- 1 | Width <- 2 !! "Width" is given twice'),
        ("text that is no pair is said", 'listed("Width = 1; Height / 5")',
         'Width <- 1 !! "Height / 5" does not read as a parameter, an equals sign and its formula'),
        ("a bracket left open is said", 'listed("Width = (1 + 2; Height = 3")',
         "Width <- (1 + 2; Height = 3 !! a bracket is opened and never closed"),
        ("a quote left open is said", r'listed("Label = \"a; Height = 3")',
         'Label <- "a; Height = 3 !! a quote is opened and never closed'),
        ("a mark after a digit is inches, and opens no quote", r'listed("A = 1\' 6\"; B = A")', "A <- 1' 6\" | B <- A"),
        ("two of them do not make a quoted text between them", r'listed("A = 6\"; B = 8\"")', 'A <- 6" | B <- 8"'),
        ("nor inside brackets", r'listed("A = if(B > 6\", 8\", 4\"); B = 2")', 'A <- if(B > 6", 8", 4") | B <- 2'),
        ("a quote that was opened closes after a digit too", r'listed("\"Length 2\" = 5; Width = 3")',
         '"Length 2" <- 5 | Width <- 3'),
        ("and so does a text", r'listed("Label = \"Size 2; old\"; Width = 3")', 'Label <- "Size 2; old" | Width <- 3'),
        ("the names a formula uses, whole, the longest that fits", 'string.Join(",", usedIn("Neck Top + Width / 2 - Widths", own))',
         "Neck Top,Width"),
        ("and none in quotes", r'string.Join(",", usedIn("if(Kit = 1, \"Width\", Label)", own))', "Kit,Label"),
        ("but one after an inch mark is", r'string.Join(",", usedIn("6\" + Width", own))', "Width"),
        ("a formula is set after the one it uses", 'ordered("LB=LA / 2|LC=LD * 2|LD=LA / 4")', "LB,LD,LC"),
        ("and through one between", 'ordered("LB=LC|LC=LD|LD=LA")', "LD,LC,LB"),
        ("those that use none of each other stay as given", 'ordered("LD=LA|LB=LA|LC=")', "LD,LB,LC"),
        ("a ring keeps its order, for Revit to refuse", 'ordered("LB=LC|LC=LB")', "LB,LC"),
        ("worked out again: what uses one that was set", 'again("LB,LC,LD", "LB=LA / 2|LC=LD * 2|LD=LA / 4")', "LC"),
        ("and what was in the family already, through each other, each after what it uses",
         'again("LD", "LF=LE + 1|LE=LD + 1|LB=LA")', "LE,LF"),
        ("and nothing when nothing uses them", 'again("LB", "LB=LA / 2|LD=LA")', ""),
        ("a semicolon at the end adds nothing", 'listed("Width = 1; Height = 2;")', "Width <- 1 | Height <- 2"),
        ("things that need nothing are taken in order", 'rounds(",,")', "012/"),
        ("one that needs a later one is taken on the next round", 'rounds("2,0,")', "201/"),
        ("one never taken ends it, with its last refusal", 'rounds(",never,3,")',
         "032/1 refused at try 7"),
        ("two that need each other end it", 'rounds("1,0,")', "2/0 refused at try 4;1 refused at try 5"),
    ]),
    ("combine-family-forms", ("clearBy", "voidsSaid"), "#2214", VOID_HELPERS, [
        ("a box clear in one direction", 'clear("0,0,0,1,1,1", "3,0,0,4,1,1")', "X2"),
        ("clear in two is said by the larger", 'clear("0,0,0,1,1,1", "3,0,6,4,1,7")', "Z5"),
        ("boxes that touch are not clear", 'clear("0,0,0,1,1,1", "1,0,0,2,1,1")', "not clear"),
        ("nor is one inside the other", 'clear("0,0,0,9,9,9", "3,3,3,4,4,4")', "not clear"),
        ("the void that fails is named, with where, and the one that cuts apart from it",
         "voidsSaid(null, new List<string[]> { bad, good }, 0)",
         " WHICH VOID: the void A cannot cut on its own (Revit leaves out solid S) - 0.04 mm from a face. What is "
         "measured here may be why; Revit does not say. Moving that side of the void a millimetre or two is worth "
         "trying. These cut on their own: void B."),
        ("when each cuts alone, it is said to be the two together",
         "voidsSaid(null, new List<string[]> { good }, 3)",
         " EACH VOID CUTS ON ITS OWN, so it is two or more of them together that fail: void B. 3 more void(s) were "
         "not tried one at a time."),
        ("solids that fail without a void: nothing is said of the one void", 'voidsSaid("left out S", new List<string[]> { bad }, 0)',
         " THE SOLIDS DO NOT GO TOGETHER EVEN WITHOUT A VOID - left out S. So no void was tried, and this says nothing "
         "about the 1 named: put the solids right first."),
        ("nor of several, tried or not", 'voidsSaid("left out S", new List<string[]> { bad, good }, 3)',
         " THE SOLIDS DO NOT GO TOGETHER EVEN WITHOUT A VOID - left out S. So no void was tried, and this says nothing "
         "about the 5 named: put the solids right first."),
    ]),
    ("report-family-forms", ("takeIn", "reachSaid", "countedSaid"), "#2216", REACH_HELPERS, [
        ("nothing taken in says nothing", "reachSaid(noReach(), noReach())", ""),
        ("each point stretches it", "grown()", "-4,-2,3,1,5,3"),
        ("a finished size, exact", 'reachSaid(box("-400,-100,0,400,100,200"), box("-400,-100,0,400,100,200"))',
         "X -400 to 400, Y -100 to 100, Z 0 to 200 mm - 800 x 200 x 200 mm"),
        ("a curved side that may reach further is said, with how far",
         'reachSaid(box("-400,-100,0,400,100,200"), box("-400,-101.5,0,400,100,200"))',
         "X -400 to 400, Y -100 to 100, Z 0 to 200 mm - 800 x 200 x 200 mm, read from points on its faces: a curved "
         "side may reach up to 1.5 mm further"),
        ("and where that is not known it is said too", 'reachSaid(box("0,0,0,1,1,1"), null)',
         "X 0 to 1, Y 0 to 1, Z 0 to 1 mm - 1 x 1 x 1 mm, read from points on its faces, so a curved side may read a "
         "little small"),
        ("what the size is made of", "countedSaid(2, 1, 0, 0, 0, 0)",
         "; voids left out, cuts applied, solids and nested parts as shown at Fine: 2 solid(s) alone, 1 join(s) or cut(s), "
         "0 nested 3D part(s)"),
        ("nested parts, one hidden, and one of which it is not known", "countedSaid(0, 1, 2, 1, 1, 0)",
         "; voids left out, cuts applied, solids and nested parts as shown at Fine: 0 solid(s) alone, 1 join(s) or cut(s), "
         "2 nested 3D part(s), and 1 left out as hidden by its Visible or its Visibility Settings. NOT READ: whether 1 of "
         "them show at all, a join with a hidden solid in it or a part whose Visible Revit did not give, so they are in it; "
         "whether a nested part's own Visibility Settings show it at Fine, so it is in it"),
        ("everything hidden", "countedSaid(0, 0, 0, 3, 0, 0)", "nothing shows at Fine: every solid and nested part here is "
                                                              "hidden, by its Visible or its Visibility Settings"),
        ("no body given is not nothing there", "countedSaid(0, 0, 0, 0, 0, 1)",
         "NOT READ: 1 solid(s) or cut(s) Revit gave no body for, so not in this size"),
        ("and a family with no 3D says nothing", "countedSaid(0, 0, 0, 0, 0, 0)", ""),
    ]),
    ("flex-family", ("takeIn", "reachSaid", "countedSaid"), "#2216", REACH_HELPERS, [
        ("nothing taken in says nothing", "reachSaid(noReach(), noReach())", ""),
        ("each point stretches it", "grown()", "-4,-2,3,1,5,3"),
        ("a finished size, exact", 'reachSaid(box("-400,-100,0,400,100,200"), box("-400,-100,0,400,100,200"))',
         "X -400 to 400, Y -100 to 100, Z 0 to 200 mm - 800 x 200 x 200 mm"),
        ("a curved side that may reach further is said, with how far",
         'reachSaid(box("-400,-100,0,400,100,200"), box("-400,-101.5,0,400,100,200"))',
         "X -400 to 400, Y -100 to 100, Z 0 to 200 mm - 800 x 200 x 200 mm, read from points on its faces: a curved "
         "side may reach up to 1.5 mm further"),
        ("and where that is not known it is said too", 'reachSaid(box("0,0,0,1,1,1"), null)',
         "X 0 to 1, Y 0 to 1, Z 0 to 1 mm - 1 x 1 x 1 mm, read from points on its faces, so a curved side may read a "
         "little small"),
        ("what the size is made of", "countedSaid(2, 1, 0, 0, 0, 0)",
         "; voids left out, cuts applied, solids and nested parts as shown at Fine: 2 solid(s) alone, 1 join(s) or cut(s), "
         "0 nested 3D part(s)"),
        ("nested parts, one hidden, and one of which it is not known", "countedSaid(0, 1, 2, 1, 1, 0)",
         "; voids left out, cuts applied, solids and nested parts as shown at Fine: 0 solid(s) alone, 1 join(s) or cut(s), "
         "2 nested 3D part(s), and 1 left out as hidden by its Visible or its Visibility Settings. NOT READ: whether 1 of "
         "them show at all, a join with a hidden solid in it or a part whose Visible Revit did not give, so they are in it; "
         "whether a nested part's own Visibility Settings show it at Fine, so it is in it"),
        ("everything hidden", "countedSaid(0, 0, 0, 3, 0, 0)", "nothing shows at Fine: every solid and nested part here is "
                                                              "hidden, by its Visible or its Visibility Settings"),
        ("no body given is not nothing there", "countedSaid(0, 0, 0, 0, 0, 1)",
         "NOT READ: 1 solid(s) or cut(s) Revit gave no body for, so not in this size"),
        ("and a family with no 3D says nothing", "countedSaid(0, 0, 0, 0, 0, 0)", ""),
    ]),
    ("flex-family", ("typesAsked",), "#2216", TYPE_HELPERS, [
        ("every type", 'asked(" Types ")', "0:"),
        ("the types named, each once", 'asked("types: A; B 200;A;")', "2:A|B 200"),
        ("none named after the colon", 'asked("types:")', "0:"),
        ("a trial of values is still one", 'asked("Width=900; Depth=500 | Width=400")', "values"),
        ("a parameter called Types is a value too", 'asked("Types=3")', "values"),
        ("and nothing at all is not a list of types", "asked(null)", "values"),
    ]),
    ("select-loaded-family", ("whichFamilies", "usesSaid"), "#2211", PICK_HELPERS, [
        ("a whole name, not a part of a longer one", 'pick("Bracket A")', "0/"),
        ("capitals and .rfa do not matter, and the order asked is kept", 'pick("bracket a wide.rfa; Bracket A;")', "1,0/"),
        ("capitals decide where two names differ by them", 'pick("TAG")', "3/"),
        ("and where they do not decide, nothing is picked", 'pick("tag")',
         '/2 families answer to "tag": "Tag" (id 103), "TAG" (id 104) - give the id of the one meant.'),
        ("the number Revit shows, or the long id", 'pick("104; aa-1")', "3,0/"),
        ("named twice, handed on once", 'pick("Tag; 103")', "2/"),
        ("a part of a name picks nothing and lists what has it", 'pick("bracket")',
         '/No loaded family is named "bracket" - these have it in their name: "Bracket A" (id 101), "Bracket A Wide" '
         '(id 102).'),
        ("nothing placed and nothing that chooses it", "usesSaid(0, new List<string[]>(), true)", "nothing placed"),
        ("nothing placed, and chosen by a Family Type parameter",
         'usesSaid(0, new List<string[]> { new[] { "Handle", "Large" }, new[] { "Handle", "Extra" } }, true)',
         'nothing placed, BUT CHOSEN by the Family Type parameter "Handle" in type "Large", "Extra"'),
        ("placed and chosen", 'usesSaid(3, new List<string[]> { new[] { "Handle", "Large" } }, true)',
         '3 placed, and chosen by the Family Type parameter "Handle" in type "Large"'),
        ("a parameter not read is said", "usesSaid(0, new List<string[]>(), false)",
         "nothing placed; whether a Family Type parameter chooses it was NOT READ"),
        ("one bad name refuses them all", 'pick("Bracket A; Nowhere")', '/No loaded family is named "Nowhere".'),
        ("no name", 'pick(" ; ")', "/No family was named. Give its name as the Project Browser shows it, with "
                                   "semicolons between several."),
    ]),
    ("set-family-connector-roles", ("forWhom", "settingSets"), "row 5b-2251", SET_HELPERS, [
        ("a plain setting is for every connector named", 'whom("flowDirection=In")', "every one named / flowDirection=In"),
        ("one before a colon is for that connector", 'whom("3130: flowDirection=In")', "3130 / flowDirection=In"),
        ("or for the ones listed there", 'whom("3130, Port Left:flip")', "3130, Port Left / flip"),
        ("a colon after the equals sign is part of the value", 'whom("description=Note: outlet")',
         "every one named / description=Note: outlet"),
        ("a plane whose own name has a colon", 'whom("Level: Top:flip=true")', "Level: Top / flip=true"),
        ("nothing for one connector is one set, as before", 'parted("1,2", ">flow=In;>system=Global")',
         "1,2 gets flow=In + system=Global"),
        ("each its own", 'parted("", "1>flow=In;2>flow=Out")', "1 gets flow=In | 2 gets flow=Out"),
        ("some for all and some for one, in the order written", 'parted("1,2", ">system=Global;1>flow=In;2>flow=Out")',
         "1 gets system=Global + flow=In | 2 gets system=Global + flow=Out"),
        ("connectors listed together are one set", 'parted("", "1>flow=In;2>flow=In;3,4>flow=Out")',
         "1 gets flow=In | 2 gets flow=In | 3,4 gets flow=Out"),
        ("a connector not named gets only its own", 'parted("1", ">system=Global;2>flow=Out")',
         "1 gets system=Global | 2 gets flow=Out"),
        ("a connector named and given nothing is in no set", 'parted("1,2", "2>flow=Out")', "2 gets flow=Out"),
        ("one setting twice for one connector is said, whichever names were used",
         'parted("1,2", ">flow=In;2>flow-direction=Out")',
         "1 gets flow=In | 2 gets flow=In + flow-direction=Out !! 2 (flow=In, flow-direction=Out)"),
    ]),
    ("label-family-radius", ("formAndEnd", "formShift", "usesAny"), "row 5b-2224", END_HELPERS, [
        ("what uses a parameter that reads the geometry, and what uses that", 'uses("Gap", "Lip=Rim + 10|Rim=Gap / 2|RX=XD / 2")', "Rim,Lip"),
        ("a reporting parameter nothing uses excuses nothing", 'uses("Gap", "Lip=Rim + 10|Rim=RX + 10|RX=XD / 2")', ""),
        ("the longer name is the one read", 'uses("Rim", "Lip=Rim Radius + 10|RX=Rim")', "RX"),
        ("a form that lies where it lay", 'shifted("0,0,0,100,100,300", "0,0,0,100,100,300", 2)', "False/"),
        ("one the label moved along its own direction", 'shifted("0,0,0,100,100,300", "0,0,300,100,100,600", 2)',
         "True/Z 300 to 600 mm, where it lay at 0 to 300 mm"),
        ("one made longer by it", 'shifted("0,0,0,100,100,300", "0,0,-5,100,100,300", 2)',
         "True/Z -5 to 300 mm, where it lay at 0 to 300 mm"),
        ("a size across it may change round its middle", 'shifted("0,0,0,100,100,300", "-5,-5,0,105,105,300", 2)', "False/"),
        ("but a middle that moved is said", 'shifted("0,0,0,100,100,300", "0,20,0,100,120,300", 2)', "False/its middle by 20 mm in Y"),
        ("and with no direction known, every way", 'shifted("0,0,0,100,100,300", "0,0,300,100,100,600", -1)',
         "False/its middle by 300 mm in Z"),
        ("a form alone is as it was", 'ended(" 9659268 ")', "9659268/"),
        ("and its top", 'ended("9659268 Top")', "9659268/top"),
        ("bottom is the base", 'ended("selected bottom")', "selected/base"),
        ("both ends", 'ended("9659268  both")', "9659268/both"),
        ("the word alone is no form's end", 'ended("top")', "top/"),
        ("nothing given", "ended(null)", "/"),
    ]),
    ("lock-form-sketch-to-planes", ("formAndProfiles",), "5b-2223", """
Func<string, string> profiled = text => formAndProfiles(text).Item1 + "/" + formAndProfiles(text).Item2;
""", [
        ("the form alone, as before", 'profiled("9659268")', "9659268/False"),
        ("a swept blend's end shapes", 'profiled(" 9659268  Profiles ")', "9659268/True"),
        ("of the one selected", 'profiled("selected profiles")', "selected/True"),
        ("the word alone names no form", 'profiled("profiles")', "profiles/False"),
        ("nothing given", "profiled(null)", "/False"),
    ]),
    ("set-family-form-ends", ("endAsked", "startFirst", "unitDoubted", "stoodStill", "outermost", "volumesSaid"), "#2213", WHERE_HELPERS, [
        ("the join a form is in", 'outer("f:A")', "A"),
        ("one that names itself, as Revit 2024 gave it", 'outer("f:A;A:A")', "A"),
        ("two joins, each naming itself", 'outer("f:A,B;A:A;B:B")', "A,B"),
        ("a join inside a join: the outer one, once", 'outer("f:A,B;A:A,C;B:C;C:C")', "C"),
        ("two that name each other still give one", 'outer("f:A;A:B;B:A")', "B"),
        ("in nothing", 'outer("f:")', ""),
        ("an end moved and the other stayed", 'stood("0,300", "0,300", "0,457.2", "0,457.2")', "stayed"),
        ("the whole form went with it", 'stood("0,300", "0,300", "300,757.2", "0,457.2")', "moved"),
        ("a work plane at the top, both ends given: it turned over where it was told to",
         'stood("0,300", "0,-300", "300,757.2", "0,457.2")', "stayed"),
        ("the same, and it did not follow", 'stood("0,300", "0,-300", "0,457.2", "0,457.2")', "moved"),
        ("a place that is not as long as the ends say after it", 'stood("0,300", "0,300", "0,300", "0,457.2")', "moved"),
        ("a place Revit gave none for is not known", 'stood("", "0,300", "0,457.2", "0,457.2")', "not known"),
        ("nor one that never agreed with the ends", 'stood("0,500", "0,300", "0,457.2", "0,457.2")', "not known"),
        ("joined to nothing, nothing is said", 'volumes("")', " /  / "),
        ("a volume that is the same", 'volumes("X 100 100")',
         "; they are joined to the same forms, and what that leaves has the same volume /  / "),
        ("one that changed is told, before and after, with the void that may miss", 'volumes("X 90000 100000;Y 5 5")',
         "; they are joined to the same forms, and what that leaves has changed / THE VOLUME CHANGED of X: 90000 -> 100000 mm\u00b3. "
         "A void that no longer reaches its solid stays joined to it all the same, so look that each cut is still there. / "),
        ("one not read is never the same", 'volumes("X 100 ?;Y 5 5")',
         "; they are joined to the same forms, and what that leaves was not read /  / the volume of X"),
        ("and is said beside one that changed", 'volumes("X ? 5;Y 5 6").EndsWith("still there. / the volume of X") ? "yes" : "no"', "yes"),
        ("a number is millimetres", 'where("150", false, 100)', "150"),
        ("and a place, below the work plane too", 'where("-25 mm", false, 100)', "-25"),
        ("a step from where it is", 'where("by 50", false, 100)', "150"),
        ("a step back", 'where("by -0.1 mm", false, 100)', "99.9"),
        ("inches", r'where("6 in", false, 0) + " " + where("6\"", false, 0)', "152.4 152.4"),
        ("feet and inches", r'where("1\' 6\"", false, 0) + " " + where("-1\'-6.5\"", false, 0) + " " + where("2 ft", false, 0)',
         "457.2 -469.9 609.6"),
        ("metres", 'where("0.5 m", false, 0)', "500"),
        ("degrees", 'where("90", true, 0) + " " + where("by 15 deg", true, 90)', "90 105"),
        ("a plus sign could mean either, so it is asked", 'where("+50", false, 100)',
         '"+50" could be a place or a step. Write "50" for the place, or "by 50" to go that much further.'),
        ("a length is no angle", 'where("50 mm", true, 0)', '"50 mm" is not an angle in degrees - "90", or "by 15".'),
        ("words are no length", 'where("longer", false, 0)',
         '"longer" is not a length - "150" is millimetres; "6 in" and "1\' 6\"" are read too, and "by 50" is a step.'),
        ("metres typed for millimetres are asked about", 'unitDoubted("0.15", 100, 0.15)',
         'would make it 0.15 mm deep, where it is 100 mm now. A number alone is millimetres. If that is what you mean, '
         'write the unit too: "0.15 mm".'),
        ("and millimetres for metres", '(unitDoubted("150000", 100, 150000) ?? "taken").Substring(0, 13)', "would make it"),
        ("a thin sheet with its unit is taken", 'unitDoubted("0.5 mm", 100, 0.5) ?? "taken"', "taken"),
        ("and a small step", 'unitDoubted("by -0.1", 100, 99.9) ?? "taken"', "taken"),
        ("and a thin form made a little thinner", 'unitDoubted("0.5", 2, 0.5) ?? "taken"', "taken"),
        ("moved past its old end, the end goes first", 'startFirst(0, 100, 150) ? "start" : "end"', "end"),
        ("onto its old end too", 'startFirst(0, 100, 100) ? "start" : "end"', "end"),
        ("else the start", 'startFirst(0, 100, 20) ? "start" : "end"', "start"),
        ("and a form that runs down the other way", 'startFirst(0, -100, -150) ? "start" : "end"', "end"),
    ]),
]


def fragment(card):
    path = os.path.join(REGION.ROOT, "brain", "fragments", card, "impl", "any", "fragment.cs")
    return REGION.read(path) if os.path.exists(path) else ""


def main():
    print("The family tools as widened on 2026-12-27")
    program, asked = [], []
    for card, names, issue, helpers, rows in PARTS:
        blocks = [b for b in REGION.marked(fragment(card)) if any("> %s =" % n in b for n in names)]
        whole = "\n".join(blocks)
        missing = [n for n in names if "> %s =" % n not in whole]
        check(not missing, "%s: %s - %s marked RUN WITHOUT REVIT" % (
            issue, card, " and ".join(names) if not missing else "NO " + ", ".join(missing)))
        if missing:
            continue
        program += ["{", whole, helpers]
        for name, code, wanted in rows:
            program.append('Console.WriteLine("RUN|%d|" + (%s));' % (len(asked), code))
            asked.append((issue, name, wanted))
        program.append("}")

    code = re.sub(r"//[^\n]*", "", fragment("set-family-formula"))
    check(len(re.findall(r"\.SetFormula\(", code)) == 1 and "setFormula(target, wantedFormula);" in code,
          "#2157: a formula is set in one place, for one and for a list")
    kept = code.find("all.Commit();")
    check(0 < code.find("all.Start();") < kept < code.find("all.RollBack();", max(kept, 0)),
          "#2157: a list is one step, kept whole or put back whole")

    listed = code[code.find("var left = takeInRounds("):kept]
    check(0 < listed.find("took = true;") < listed.find("doc.Regenerate();") < listed.find("if (took)\n") < listed.find("throw new"),
          "#2157: a family Revit could not rebuild stops the whole list, and is not tried again")

    # Version 8: one piece, for a list and for one formula alone.
    again = code[code.find("var again = workedAgain("):code.find("tellWorkedOut = ")]
    check(0 < again.find('setFormula(fm.get_Parameter(name), "");') < again.find("setFormula(fm.get_Parameter(name), text);")
          < again.find("doc.Regenerate();") < again.find("exactIn(") < again.find("now.SequenceEqual(last)")
          < again.find("if (!agree") < again.find("throw new", again.find("if (!agree")),
          "#2157: what uses a formula set here is worked out again, read twice, and kept only when both readings agree")
    check(listed.count("throw new") == 1 and code.count("= workOutAgain(") == 2 and "= workOutAgain(" in listed
          and 0 < again.count("all.RollBack();") == again.count("throw new"),
          "#2157: and whatever stops that takes the whole list back first")

    single = code[code.find("setFormula(target, wantedFormula);"):code.find("if (severalAsked)\n")]
    check(0 < single.find("tookIt = true;") < single.find("doc.Regenerate();") < single.find("if (tookIt)")
          < single.find("throw new") < single.find("aboutLookups()"),
          "#2157: so does one formula, before the size tables are looked into")
    flexed = re.sub(r"//[^\n]*", "", fragment("flex-family"))
    flexed = flexed[flexed.find("var between = new SubTransaction(doc);"):]
    check(0 < flexed.find("rebuilding = true;") < flexed.find("doc.Regenerate();") < flexed.find("if (rebuilding)")
          < flexed.find("throw new") < flexed.find("over = "),
          "#2216: and a flex, when the family's own values cannot be rebuilt between trials")

    code = re.sub(r"//[^\n]*", "", fragment("combine-family-forms"))
    tried = code[code.find("Func<Element, string> triedWith"):code.find("List<Element> leftOut;")]
    check("alone.RollBack();" in tried and "Commit" not in tried,
          "#2214: a void tried alone is always taken back")
    check(0 < tried.find("rebuilding = true;") < tried.find("doc.Regenerate();") < tried.find("if (rebuilding)") < tried.find("throw new"),
          "#2214: and a family Revit could not rebuild stops the looking")

    check("voidParts.Take(solidsAlone == null ? voidsTried : 0)" in code,
          "#2214: and none is tried when the solids fail without one")

    def measuring(slug):
        text = fragment(slug)
        begin = text.find("// VERSION 10 (issue #2216): HOW FAR A FINISHED SHAPE REACHES")
        end = text.find("// ---- END OF WHAT")
        return text[begin:end] if 0 <= begin < end else None
    check(measuring("report-family-forms") is not None and measuring("report-family-forms") == measuring("flex-family"),
          "#2216: both cards measure a finished shape with the same text")

    code = re.sub(r"//[^\n]*", "", fragment("label-family-radius"))
    check("!(target is Blend)" in code and "plainBlend.BottomSketch" in code and "plainBlend.TopSketch" in code,
          "row 5b-2224: a blend is taken, and both its sketches are read")
    check("After the label the blend's " in code,
          "row 5b-2224: and the blend's own circle is read again after the label")

    check(0 < code.find("var layAt = ") < code.find("doc.FamilyManager.SetFormula(parameter, null);")
          < code.find("doc.FamilyManager.SetFormula(parameter, formulaKept);") < code.find("formShift(layAt, liesNow"),
          "row 5b-2224: where the form lies is read before anything is written, and after everything")

    aside = code[code.find("heldBefore = everyValue();"):]
    check(0 < aside.find("doc.FamilyManager.SetFormula(parameter, null);") < aside.find("doc.FamilyManager.SetFormula(parameter, formulaKept);")
          < aside.find("otherwise = readOtherwise();") < aside.find("doc.FamilyManager.SetFormula(p, text);")
          < aside.find("do not read what they did") < aside.find("labelledWith(parameter)"),
          "row 5b-2414: every value is read before a formula is set aside, and again once it is back")

    # row 5b-2414: Revit 2024 answers IsDeterminedByFormula false for a length with a
    # formula, so no tool may go by that alone.
    read_too = re.compile(r"!string\.IsNullOrEmpty\((\w+)\.Formula\) \|\| \1\.IsDeterminedByFormula\b")
    alone = lambda text: len(re.findall(r"IsDeterminedByFormula", read_too.sub("", re.sub(r"//[^\n]*", "", text))))
    check(alone("if (p.IsDeterminedByFormula) return;") == 1 and alone("var x = q.Formula == null || p.IsDeterminedByFormula;") == 1
          and alone("p => !string.IsNullOrEmpty(p.Formula) || p.IsDeterminedByFormula;") == 0,
          "row 5b-2414: the search below finds the property used alone")
    # Every file, for a tool may have one C# file a release.
    sources = sorted(glob.glob(os.path.join(REGION.ROOT, "brain", "fragments", "**", "*.cs"), recursive=True))
    bare = [os.path.relpath(path, REGION.ROOT) for path in sources if alone(REGION.read(path))]
    check(len(sources) > 100 and not bare, "row 5b-2414: no tool goes by IsDeterminedByFormula alone" + (" - " + ", ".join(bare) if bare else ""))

    code = re.sub(r"//[^\n]*", "", fragment("set-family-form-ends"))
    wrote = code.find("write(job.Item1, first, to);")
    refusal = code.find('refused = "Nothing was changed. "')
    check(0 < code.find("GetAssociatedFamilyParameter(own)") < code.find("heldBy(form, i == 0)") < refusal < wrote,
          "#2213: what drives or holds an end is looked for before any form is changed")
    check(0 < code.find('problems.Add("Whether a family parameter drives "') < refusal
          and 'notRead.Add("what the locked or labelled dimension "' in code,
          "#2213: and a driver or a lock Revit would not say is refused or told, never taken for none")
    held = code[code.find("heldBy = (f, first) =>"):code.find("var jobs = new List<")]
    check(0 < held.find("var turns = f is Revolution;") < held.find("if (sketch == null && !turns) return null;")
          and "if (!turns && (face == null" in held,
          "#2213: a lock or a label on a revolve holds its angles, whichever face it is on")
    check(0 < code.find("if (turnsOver)") < refusal,
          "#2213: one end that passes the other is refused before any form is changed")
    check(code.find("var layAt = ") < wrote < code.find("stoodStill(before,") < code.find("var volumes = volumesSaid("),
          "#2213: where the form lies, and the volume of each join, are read before and after")
    check(0 < wrote < code.find("doc.Regenerate();") < code.find("joinedNow != joinedBefore")
          < code.find("moved with the form"),
          "#2213: and the ends, the cuts and the planes are read again after")

    code = re.sub(r"//[^\n]*", "", fragment("set-family-connector-roles"))
    apply_from = code.find("foreach (var set in takeOut)")
    check(0 < code.find("takeOut.Add(putAway());") < code.find("refused = \"Nothing was changed. \"") < apply_from,
          "row 5b-2251: every set is checked before any is written")
    check(code.count("foreach (var set in takeOut)") == 2,
          "row 5b-2251: and each is written, then read back, on its own connectors")
    state = re.search(r"Action nothingWanted = \(\) =>\s*\{(.*?)\n\};", code, re.S)
    cleared = re.findall(r"(\w+) = ", state.group(1)) if state else []
    away = re.search(r"Func<Action> putAway = \(\) =>\s*\{(.*?)\n\};", code, re.S)
    back = away.group(1)[away.group(1).find("return () =>"):] if away else ""
    unkept = [n for n in cleared if not re.search(r"\b%s = \w;" % n, back)]
    declared = set(re.findall(r"^\S.* ((?:want|asked|sizes|load)\w+) = ", code, re.M)) - {
        "wantPrimary", "asked"}
    check(cleared and not unkept and "targets" in back and not (declared - set(cleared)),
          "row 5b-2251: nothing asked for one set is left over for the next%s" % (
              "" if cleared and not unkept and not (declared - set(cleared))
              else " - %s" % ", ".join(unkept + sorted(declared - set(cleared)))))

    if asked:
        out, why = REGION.run("\n".join(["using System;", "using System.Collections.Generic;",
                                         "using System.Linq;"] + program) + "\n")
        if out is None:
            print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
            return 1 if REGION.failures else 3
        answers = dict((int(line.split("|", 2)[1]), line.split("|", 2)[2]) for line in out if line.startswith("RUN|"))
        if not answers:
            check(False, "the marked text compiles and runs on its own")
            print("\n".join(out))
        for index, (issue, name, wanted) in enumerate(asked):
            got = answers.get(index)
            check(got == wanted, "%s: %s%s" % (issue, name, "" if got == wanted else " - got %r" % (got,)))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
