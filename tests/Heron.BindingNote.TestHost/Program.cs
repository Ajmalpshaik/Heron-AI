// Heron-Agent:  none
// Heron-Step:   14
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Reflection;
using Heron.Revit.Addin;

namespace Heron.BindingNote.TestHost
{
    /// <summary>
    /// The binding note's counting, checked on the case it was written for.
    ///
    /// FRAGMENT-ISSUES row 75: a carried IList of ElementId partially revives
    /// against the HOST document, and the note used to print "(2)" where 1128
    /// were offered - indistinguishable from a deliberate narrowing to two.
    /// The formatter is now the ONLY thing that tells those apart, and a
    /// compiler cannot catch a regression in its wording or in the order of
    /// its two arguments. That is what this checks.
    ///
    /// EVERY CASE HERE FAILS AGAINST THE PREVIOUS IMPLEMENTATION or holds it
    /// unchanged, deliberately: the old body ignored what was offered and
    /// always printed the survivor count, so the partial case is the one that
    /// moves and the other three must not.
    /// </summary>
    internal static class Program
    {
        private static int _checks;
        private static readonly List<string> Failures = new List<string>();

        private static void Check(bool condition, string what)
        {
            _checks++;
            Console.WriteLine((condition ? "  ok    " : "  FAIL  ") + what);
            if (!condition) Failures.Add(what);
        }

        private static int Main()
        {
            Console.WriteLine("The binding note counts what was OFFERED, not just what survived");
            Console.WriteLine();

            var offered = new List<int>();
            for (var i = 0; i < 1128; i++) offered.Add(i);
            var survived = new List<int> { 1, 2 };

            // THE ROW'S OWN NUMBERS. This is the case that fails against the
            // previous implementation, which printed " (2)".
            var partial = HeronBindingNote.Size(survived, offered);
            Check(partial == " (2 of 1128)",
                  "1128 offered and 2 survived reads \" (2 of 1128)\", not \" (2)\" - got \""
                  + partial + "\"");

            // ARGUMENT ORDER, which a compiler cannot catch because both are
            // object. Swapped, this would read " (1128 of 2)".
            Check(partial.IndexOf(" (2 of ", StringComparison.Ordinal) == 0,
                  "the SURVIVOR count comes first and the offered count second");

            // EQUAL COUNTS ARE UNCHANGED, so a need that lost nothing gains no
            // second number and every existing note reads as it did.
            var whole = HeronBindingNote.Size(survived, new List<int> { 7, 9 });
            Check(whole == " (2)",
                  "nothing lost reads \" (2)\" with no \"of\" - got \"" + whole + "\"");

            // NO CARRIED VALUE TO COMPARE AGAINST is the as-given path, and it
            // must read exactly as it always did.
            Check(HeronBindingNote.Size(survived, null) == " (2)",
                  "no offered collection reads \" (2)\"");

            // A SCALAR GAINS NO PARENTHESIS IT DID NOT HAVE.
            Check(HeronBindingNote.Size("a duct", offered) == "",
                  "a non-collection answers \"\", whatever it is compared with");
            Check(HeronBindingNote.Size(null, offered) == "",
                  "and so does null");

            // THE ZERO CASE NEVER REACHES THIS FORMATTER - Shape() returns
            // null and the caller says "nothing usable survived" - but if it
            // ever did, it must not read as a clean empty narrowing.
            Check(HeronBindingNote.Size(new List<int>(), offered) == " (0 of 1128)",
                  "an empty survivor list against 1128 offered still names both");

            // FRAGMENT-ISSUES row 5b-252: WHAT AN ABSENT REQUEST NEED BINDS.
            // D-59's switch left out is a switch left off, and nothing else
            // gains a value it was not given.
            Check(HeronBindingNote.AbsentValue("bool", "true") == "false",
                  "an absent bool marked optional binds false");
            Check(HeronBindingNote.AbsentValue("bool", " True ") == "false",
                  "\"optional\" is read however the card spells true");
            Check(HeronBindingNote.AbsentValue("bool", null) == null,
                  "a bool NOT marked optional is still refused");
            Check(HeronBindingNote.AbsentValue("bool", "false") == null,
                  "and so is one marked optional: false");
            // FRAGMENT-ISSUES row 5b-1320: A VIEW MARKED OPTIONAL BINDS NULL,
            // which is the fragment's own "whole model". Row 5b-227 left the
            // case open because nothing read the word; the binder reads it
            // now, for a View alone - a view has no empty form but null, and
            // every card that marks one optional reads null as the whole
            // model. Nothing else gains a value it was not given.
            Check(HeronBindingNote.AbsentValue("View", "true") == "null",
                  "an absent View marked optional binds null - the whole model (row 5b-1320)");
            Check(HeronBindingNote.AbsentValue("View", " True ") == "null",
                  "however the card spells true");
            Check(HeronBindingNote.AbsentValue("View", null) == null,
                  "a View NOT marked optional is still refused - the view is the caller's to name");
            Check(HeronBindingNote.AbsentValue("View", "false") == null,
                  "and so is one marked optional: false");
            // 2026-11-01: AN OPTIONAL VIEW LIST BINDS EMPTY, so PLACE_VIEW_ON_SHEET
            // can take its views handed on as `elements` when none is named.
            Check(HeronBindingNote.AbsentValue("IList<View>", "true") == "new List<View>()",
                  "an absent IList<View> marked optional binds an empty list");
            Check(HeronBindingNote.AbsentValue(" IList<View> ", " True ") == "new List<View>()",
                  "however the card spells it");
            Check(HeronBindingNote.AbsentValue("IList<View>", null) == null,
                  "a view list NOT marked optional is still refused - the views are the caller's to name");
            Check(HeronBindingNote.AbsentValue("IList<View>", "false") == null,
                  "and so is one marked optional: false");
            // 2026-11-01: AN OPTIONAL ELEMENT BINDS NULL AND AN OPTIONAL POINT
            // LIST EMPTY, so CREATE_OPENING's family half - the template's own
            // wall or ceiling, found by the fragment - can be asked at all.
            Check(HeronBindingNote.AbsentValue("Element", "true") == "null",
                  "an absent Element marked optional binds null");
            Check(HeronBindingNote.AbsentValue(" Element ", " True ") == "null",
                  "however the card spells it");
            Check(HeronBindingNote.AbsentValue("Element", null) == null,
                  "an Element NOT marked optional is still refused - the element is the caller's to name");
            Check(HeronBindingNote.AbsentValue("IList<XYZ>", "true") == "new List<XYZ>()",
                  "an absent IList<XYZ> marked optional binds an empty list");
            Check(HeronBindingNote.AbsentValue("IList<XYZ>", "false") == null,
                  "and a point list marked optional: false is still refused");
            Check(HeronBindingNote.AbsentValue("XYZ", "true") == null,
                  "an optional single point is still refused - no point means 'not asked'");
            Check(HeronBindingNote.AbsentValue("IList<Element>", "true") == null,
                  "an element list is EmptyWhenAbsent's case, never this one");
            Check(HeronBindingNote.AbsentValue("IList<string>", "true") == null,
                  "and an optional list of names is still refused");
            Check(HeronBindingNote.AbsentValue("string", "true") == null,
                  "an optional string is still refused - row 5b-227's other two");
            Check(HeronBindingNote.AbsentValue("double", "true") == null,
                  "an optional number is still refused - no number means 'not asked'");
            // 2026-12-22: AN OPTIONAL LEVEL BINDS NULL, so SET_VIEW_UNDERLAY can
            // be asked to clear the underlay - both levels left out.
            Check(HeronBindingNote.AbsentValue("Level", "true") == "null",
                  "an absent Level marked optional binds null");
            Check(HeronBindingNote.AbsentValue("Level", null) == null,
                  "a Level NOT marked optional is still refused - the level is the caller's to name");
            Check(HeronBindingNote.AbsentValue("Level", "false") == null,
                  "and so is one marked optional: false");
            Check(HeronBindingNote.AbsentValue("IList<Level>", "true") == null,
                  "and an optional list of levels is still refused");
            // 2026-11-01: ONE ELEMENT OR ONE DUCT-OR-PIPE SYSTEM TYPE MARKED
            // OPTIONAL BINDS NULL - TRACE_CONNECTIVITY with no start, ALIGN_ELEMENTS
            // with a typed height and no reference, CREATE_MEP_RUNS drawing cable
            // tray, CREATE_MEP_SYSTEM making a circuit. Only when marked.
            Check(HeronBindingNote.AbsentValue("Element", "true") == "null",
                  "an absent Element marked optional binds null");
            Check(HeronBindingNote.AbsentValue(" Element ", " True ") == "null",
                  "however the card spells it");
            Check(HeronBindingNote.AbsentValue("Element", null) == null,
                  "an Element NOT marked optional is still refused - it is the caller's to name");
            Check(HeronBindingNote.AbsentValue("MEPSystemType", "true") == "null",
                  "an absent MEPSystemType marked optional binds null");
            Check(HeronBindingNote.AbsentValue("MEPSystemType", "false") == null,
                  "and one marked optional: false is still refused");
            Check(HeronBindingNote.AbsentValue("MechanicalSystemType", "true") == null,
                  "a narrower system type is not one of the two spellings, so still refused");
            Check(HeronBindingNote.AbsentValue("FamilyInstance", "true") == null,
                  "and neither is a family instance - its blank is the resolver's own");
            // 2026-12-03 (WN-67): A CURTAIN WALL TYPE OR A CURTAIN SYSTEM TYPE
            // MARKED OPTIONAL BINDS NULL - REPORT_CURTAIN_WALL_TYPE version 3
            // reads one of the two. Only when marked, and only those two.
            Check(HeronBindingNote.AbsentValue("WallType", "true") == "null",
                  "an absent WallType marked optional binds null");
            Check(HeronBindingNote.AbsentValue("CurtainSystemType", "true") == "null",
                  "an absent CurtainSystemType marked optional binds null");
            Check(HeronBindingNote.AbsentValue("WallType", null) == null,
                  "a WallType NOT marked optional is still refused - CREATE_WALL's is the caller's to name");
            Check(HeronBindingNote.AbsentValue("FloorType", "true") == null,
                  "and a floor type is not one of the two spellings, so still refused");

            // FRAGMENT-ISSUES row 5b-1320, the other half: A VALUE LEFT EMPTY
            // IS A VALUE LEFT OUT, when the card says it may be. inViewOnly=
            // with nothing after it was looked up as a view named "" and
            // refused "No view called """; the binder now asks this before
            // converting, and reads yes as absent. A need the card does not
            // mark optional converts its empty text as before, and is refused
            // by the type's own rule. Asked by reflection so that the method's
            // absence is ONE clean failure here rather than a host that will
            // not build (heron-ship 2a).
            var empty = typeof(HeronBindingNote).GetMethod("EmptyMeansAbsent",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Check(empty != null, "HeronBindingNote has EmptyMeansAbsent at all (row 5b-1320)");
            Func<string, string, bool> emptyMeansAbsent = (given, optional) =>
                empty != null && (bool)empty.Invoke(null, new object[] { given, optional });
            Check(emptyMeansAbsent("", "true"),
                  "an empty value on a need marked optional is read as absent");
            Check(emptyMeansAbsent("   ", " True "),
                  "so is a blank one, however the card spells true");
            Check(emptyMeansAbsent(null, "true"),
                  "and a null one");
            Check(empty != null && !emptyMeansAbsent("", null),
                  "an empty value on a need NOT marked optional is converted as typed - the type's own refusal");
            Check(empty != null && !emptyMeansAbsent("", "false"),
                  "and so with optional: false");
            Check(empty != null && !emptyMeansAbsent("Level 1", "true"),
                  "a value actually given is never read as absent");

            // FRAGMENT-ISSUES row 5b-488: A CARD MAY NAME WHAT LEAVING A VALUE
            // OUT MEANS. `absent:` beside `optional: true` is read as typed;
            // without both, nothing is invented.
            Check(HeronBindingNote.DeclaredAbsent("true", "all") == "all",
                  "an optional need whose card says absent: all is read as \"all\"");
            Check(HeronBindingNote.DeclaredAbsent(" True ", "  all ") == "all",
                  "however the card spells true and spaces the text");
            Check(HeronBindingNote.DeclaredAbsent(null, "all") == null,
                  "absent: on a need NOT marked optional is ignored - the card never said it may be left out");
            Check(HeronBindingNote.DeclaredAbsent("false", "all") == null,
                  "and so is one marked optional: false");
            Check(HeronBindingNote.DeclaredAbsent("true", null) == null,
                  "an optional need with no absent: is AbsentValue's to decide, as before");
            // Row 5b-1841, the owner's answer A (2026-11-20): an EMPTY
            // `absent: ""` is the empty text, bound as if "" were typed - it
            // returned null until then, and the seven cards that write it
            // were refused for the value they say may be left out.
            Check(HeronBindingNote.DeclaredAbsent("true", "") == "",
                  "an optional need whose card says absent: \"\" is read as the empty text (row 5b-1841)");
            Check(HeronBindingNote.DeclaredAbsent("true", "   ") == "",
                  "and a blank absent: is the empty text too, once trimmed");
            Check(HeronBindingNote.DeclaredAbsent(null, "") == null,
                  "an empty absent: on a need NOT marked optional is still ignored");

            // 2026-12-22: A CARD'S OWN `absent: NaN` IS "NOT GIVEN". Since
            // 2026-12-21 a NaN is refused as a typed number, and a card's own
            // default is read the same way - so six tools refused to run with
            // the value left out. By reflection: on the code before the fix
            // the rule is missing and these fail as checks.
            var notGivenRule = typeof(HeronBindingNote).GetMethod("CardSaysNotGiven",
                BindingFlags.NonPublic | BindingFlags.Static);
            Check(notGivenRule != null, "the binder has a rule for a card's own absent: NaN");
            Func<string, string, bool?> notGiven = (type, word) =>
                notGivenRule == null ? (bool?)null
                                     : (bool)notGivenRule.Invoke(null, new object[] { type, word });
            Check(notGiven("double", "NaN") == true,
                  "a number the card says is NaN when left out is not given");
            Check(notGiven(" Double ", "NaN") == true, "however the card spells the type");
            Check(notGiven("double", null) == false,
                  "a value the caller TYPED is never excused - NaN typed is still refused");
            Check(notGiven("double", "0") == false, "a card's real number is converted as typed");
            Check(notGiven("double", "Infinity") == false, "and an infinity on a card is still refused");
            Check(notGiven("int", "NaN") == false, "a whole number has no NaN");
            Check(notGiven("string", "NaN") == false, "and a text of NaN is that text");
            Check(notGiven("IList<double>", "NaN") == false, "a list of numbers is not one number");

            // FRAGMENT-ISSUES row 5b-322: WHAT AN UNFILLED ELEMENT LIST BINDS.
            // A card that says nothing selected is a fine answer gets an empty
            // list; every other unfilled need is still refused.
            // Row 5b-1110: one line whether an optional need is given or not.
            Check(HeronBindingNote.Line("double", "size", null) == "double size = (double)__heron[\"size\"];\n",
                  "a need that cannot be left out is bound by its value, as it always was");
            Check(HeronBindingNote.Line("View", "view", HeronBindingNote.AbsentValue("View", "true"))
                      == "View view = __heron.ContainsKey(\"view\") ? (View)__heron[\"view\"] : null;\n",
                  "one that can takes the value when it is there, and the card's own meaning when it is not");
            Check(HeronBindingNote.EmptyWhenAbsent("IList<Element>", "true") == "new List<Element>()",
                  "an element list marked optional binds an empty list");
            Check(HeronBindingNote.EmptyWhenAbsent("IList< Element >", " True ") == "new List<Element>()",
                  "however the card spaces the type and spells true");
            Check(HeronBindingNote.EmptyWhenAbsent("IEnumerable<Element>", "true") == "new List<Element>()",
                  "an IEnumerable of elements too");
            Check(HeronBindingNote.EmptyWhenAbsent("IList<Element>", null) == null,
                  "an element list NOT marked optional is still refused - nobody was asked");
            Check(HeronBindingNote.EmptyWhenAbsent("IList<Element>", "false") == null,
                  "and so is one marked optional: false");
            Check(HeronBindingNote.EmptyWhenAbsent("IList<ElementId>", "true") == null,
                  "a list of ids is not an element list here, as in IsElementList");
            // 2026-11-01, GROUP_AND_COUNT v2: an optional quantity per element
            // binds null - "nobody handed one on" - never an empty dictionary.
            Check(HeronBindingNote.EmptyWhenAbsent("IDictionary<ElementId, double>", "true") == "null",
                  "a quantity per element marked optional binds null");
            Check(HeronBindingNote.EmptyWhenAbsent("IDictionary<ElementId, double>", null) == null,
                  "and NOT marked optional it is still refused");
            Check(HeronBindingNote.EmptyWhenAbsent("IDictionary<ElementId, string>", "true") == null,
                  "a dictionary of text is not that case");
            Check(HeronBindingNote.EmptyWhenAbsent("Element", "true") == null,
                  "one element has no empty value, so it is still refused");
            Check(HeronBindingNote.EmptyWhenAbsent("bool", "true") == null,
                  "a bool is AbsentValue's case, not this one");
            // 2026-11-01: A CURVE LIST MARKED OPTIONAL BINDS EMPTY, so
            // SET_VIEW_CROP crops to a rectangle when no loop is handed on.
            Check(HeronBindingNote.EmptyWhenAbsent("IList<Curve>", "true") == "new List<Curve>()",
                  "a curve list marked optional binds an empty list");
            Check(HeronBindingNote.EmptyWhenAbsent(" IList< Curve > ", " True ") == "new List<Curve>()",
                  "however the card spaces it");
            Check(HeronBindingNote.EmptyWhenAbsent("IList<Curve>", null) == null,
                  "a curve list NOT marked optional is still refused - nothing was handed on");
            Check(HeronBindingNote.EmptyWhenAbsent("Curve", "true") == null,
                  "one curve has no empty value, so it is still refused");

            // FRAGMENT-ISSUES row 5b-292: the name SELECT_TYPES prints must be
            // a name the binder takes.
            Check(HeronBindingNote.TypeNameMatches("M_Single-Flush", "0915 x 2134mm",
                      "M_Single-Flush : 0915 x 2134mm"),
                  "\"Family : Type\", as SELECT_TYPES prints it, names the type");
            Check(HeronBindingNote.TypeNameMatches("Basic Wall", "Generic - 200mm",
                      "Basic Wall: Generic - 200mm"),
                  "\"Family: Type\", as the Properties palette writes it, still does");
            Check(HeronBindingNote.TypeNameMatches("Basic Wall", "Generic - 200mm",
                      "Basic Wall:Generic - 200mm"),
                  "and so does no space at all");
            Check(!HeronBindingNote.TypeNameMatches("Basic Wall", "Generic - 200mm",
                      "basic wall: Generic - 200mm"),
                  "capitals still count");
            Check(!HeronBindingNote.TypeNameMatches("Basic Wall", "Generic - 200mm",
                      "Generic - 200mm"),
                  "a type name alone is ElementsNamed's other spelling, not this one");
            Check(!HeronBindingNote.TypeNameMatches("", "Generic - 200mm", ": Generic - 200mm"),
                  "and an element with no family never matches");

            Foreign();
            MixedIds();
            Typed();
            NamedList();
            CommaList();
            Parts();
            RoutingRules();
            TakenBack();
            StoppedPartWay();
            SetupFirst();
            SetupMadeTypes();
            PickedInsideALink();
            TheInputIsNamed();
            RevisionsAndNearNames();
            RoomsByAnyName();
            LinkedRead();

            Console.WriteLine();
            if (Failures.Count > 0)
            {
                Console.WriteLine("FAILED - " + Failures.Count + " of " + _checks);
                return 1;
            }
            Console.WriteLine("PASSED - " + _checks + " checks. A partial revival no longer");
            Console.WriteLine("reads like a deliberate narrowing.");
            return 0;
        }

        /// <summary>
        /// OPEN-QUESTIONS Q-111, answered (a) on 2026-12-03: a reading tool
        /// whose card says `linked: read` takes elements a step found in a
        /// linked model; every other need keeps the row-75 refusal word for
        /// word. By reflection, for Foreign's reason: against the code before
        /// this, none of these rules exists and every check below fails.
        /// </summary>
        private static void LinkedRead()
        {
            Console.WriteLine();
            Console.WriteLine("Only a reading tool that says so takes a linked model's elements (Q-111)");
            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var takesRule = typeof(HeronBindingNote).GetMethod("TakesLinked", Rule);
            var refuseRule = typeof(HeronBindingNote).GetMethod("LinkedRefusal", Rule);
            var placementRule = typeof(HeronBindingNote).GetMethod("NoPlacement", Rule);
            var oldRule = typeof(HeronBindingNote).GetMethod("CarriedFromElsewhere", Rule);
            Check(takesRule != null && refuseRule != null && placementRule != null,
                  "the binder has rules for a need that opts in to a linked model's elements");

            Func<string, bool, bool, bool> takes = (word, reading, list) =>
                takesRule != null && (bool)takesRule.Invoke(null, new object[] { word, reading, list });

            // WHO MAY TAKE THEM: the word, on a read, on an element list.
            Check(takes("read", true, true), "`linked: read` on a read of an element list opts in");
            Check(takes(" read ", true, true), "spaces round the word do not matter");
            Check(!takes(null, true, true), "a need that says nothing does not opt in");
            Check(!takes("", true, true), "nor one that says it empty");
            Check(!takes("Read", true, true), "the word is spelt one way only");
            Check(!takes("placement", true, true), "`placement` is not `read`");
            Check(!takes("read", false, true),
                  "the WRITE path never opts in, whatever the card says");
            Check(!takes("read", true, false),
                  "an id list never opts in - its tool would look the ids up in this model");

            const string Link = "Snowdon Towers Sample Structural";
            const string Host = "Snowdon-scratch_ajmal.al";
            var documents = new List<string> { Link };
            Func<bool, string, string> refuse = (optsIn, unusable) =>
                refuseRule == null ? null : (string)refuseRule.Invoke(null, new object[]
                {
                    "elements", "IList<Element>", "from select-from-link", documents, Host,
                    optsIn, unusable,
                });
            var before = oldRule == null ? null : (string)oldRule.Invoke(null, new object[]
            {
                "elements", "IList<Element>", "from select-from-link", documents, Host,
            });

            // EVERY CARD THAT DID NOT OPT IN: the old refusal, word for word.
            var kept = refuse(false, null);
            Check(kept != null && before != null && kept == before,
                  "a need that did not opt in is refused exactly as before");

            // OPTED IN, AND THE LINK COULD BE OPENED: bound, not refused.
            Check(refuseRule != null && refuse(true, null) == null,
                  "a need that opted in, with its link open, is not refused");

            // OPTED IN, AND THE LINK COULD NOT BE OPENED: refused in its own words.
            var twice = refuse(true, "that file is linked here 2 times") ?? "";
            Check(twice.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                  "an opted-in need whose link cannot be opened is still refused - nothing bound");
            Check(twice.IndexOf("linked here 2 times", StringComparison.Ordinal) >= 0
                  && twice.IndexOf("'" + Link + "'", StringComparison.Ordinal) >= 0,
                  "and says why, naming the linked model - got \"" + twice + "\"");
            Check(twice != before, "in words of its own, not the old refusal's");

            // WHICH PLACEMENT.
            Func<int, int, string> placement = (placed, matching) =>
                placementRule == null ? "no rule" : (string)placementRule.Invoke(null, new object[] { placed, matching });
            Check(placement(1, -1) == null, "a file placed once names its placement");
            Check(placement(2, 1) == null,
                  "a file placed twice is named by the one placement the step's transform matches");
            var two = placement(2, -1) ?? "";
            Check(two.IndexOf("2 times", StringComparison.Ordinal) >= 0,
                  "placed twice with no transform handed on is refused, counted - got \"" + two + "\"");
            Check(!string.IsNullOrEmpty(placement(2, 2)),
                  "and so is placed twice with both at the same place");
            Check(!string.IsNullOrEmpty(placement(2, 0)),
                  "and placed twice with neither matching");
            Check(!string.IsNullOrEmpty(placement(0, -1)),
                  "a model this one does not link directly (a nested link) names none");
        }

        /// <summary>
        /// FRAGMENT-ISSUES row 75, part (2), 2026-11-21: a list a fragment left
        /// as IDS carries no document, so the chain counts, when it keeps one,
        /// how many of its ids name an element in the model they were left in.
        /// Some that do and some that do not is a list holding another model's
        /// ids beside this one's - the 2-of-1128 bind - and it is refused whole.
        /// By reflection, for Foreign's reason.
        /// </summary>
        private static void MixedIds()
        {
            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var recordRule = typeof(HeronBindingNote).GetMethod("IdsFromElsewhere", Rule);
            var refuseRule = typeof(HeronBindingNote).GetMethod("CarriedFromElsewhere", Rule);

            Check(recordRule != null,
                  "the chain has a rule for a carried list of IDS that names elements here and not here (row 75 (2))");

            Func<int, int, string> record = (here, nothing) =>
                recordRule == null ? null : (string)recordRule.Invoke(null, new object[] { here, nothing });
            Func<ICollection<string>, string> refuse = documents =>
                refuseRule == null ? null : (string)refuseRule.Invoke(null, new object[]
                {
                    "elements", "IList<ElementId>", "from report-door-room-links", documents,
                    "Snowdon-scratch_ajmal.al",
                });

            // WHAT IS RECORDED. Only a MIXED list - the one that binds wrong.
            Check(recordRule != null && record(1128, 0) == null,
                  "every id naming an element here records nothing - it binds as before");
            Check(recordRule != null && record(0, 1128) == null,
                  "no id naming anything here records nothing either - nothing wrong can bind from it");
            Check(recordRule != null && record(0, 0) == null,
                  "an empty list, or one of built-in ids only, records nothing");
            var mixed = record(2, 1126) ?? "";
            Check(mixed.Length > 0,
                  "2 ids naming something here and 1126 naming nothing - the row's walls, as ids - IS recorded");
            Check(mixed.IndexOf("1126 of 1128", StringComparison.Ordinal) >= 0,
                  "with how many of how many named nothing - got \"" + mixed + "\"");
            Check(mixed.IndexOf("'", StringComparison.Ordinal) < 0,
                  "in words with no quote of their own, so the refusal quoting them reads cleanly");

            // WHAT THE BINDER SAYS. Refused whole, in words for an id list.
            var said = mixed.Length == 0 ? "" : (refuse(new List<string> { mixed }) ?? "");
            Check(said.Length > 0,
                  "a mixed id list carried into the next step is REFUSED, not handed on");
            Check(said.IndexOf("'elements'", StringComparison.Ordinal) >= 0
                  && said.IndexOf("from report-door-room-links", StringComparison.Ordinal) >= 0,
                  "naming the need and the step that left it - got \"" + said + "\"");
            Check(said.IndexOf("1126 of 1128", StringComparison.Ordinal) >= 0
                  && said.IndexOf("'Snowdon-scratch_ajmal.al'", StringComparison.Ordinal) >= 0,
                  "and how many named nothing in the model being read, by name");
            Check(said.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                  "and says nothing was bound, as the chain's other refusals do");
            Check(said.IndexOf("belong to '", StringComparison.Ordinal) < 0,
                  "never 'belong to' a model it cannot name - an id list does not say whose it is");

            // A link's elements AND a mixed id list in one record: both said.
            var both = mixed.Length == 0 ? ""
                : (refuse(new List<string> { "Structural", mixed }) ?? "");
            Check(both.IndexOf("'Structural'", StringComparison.Ordinal) >= 0
                  && both.IndexOf("1126 of 1128", StringComparison.Ordinal) >= 0,
                  "a record naming a link beside a mixed id list says both");
        }

        /// <summary>
        /// FRAGMENT-ISSUES 5b-441: element ids TYPED as digits for
        /// `elementIds`, kept as TEXT and refused whole when any part is wrong.
        /// Row 5b-2276: or as the long unique id.
        ///
        /// By reflection for Foreign's reason: on the code before the row the
        /// rules do not exist, and these fail as checks, not as a build error.
        /// </summary>
        private static void Typed()
        {
            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var typedRule = typeof(HeronBindingNote).GetMethod("TypedIds", Rule);
            var notFoundRule = typeof(HeronBindingNote).GetMethod("TypedIdsNotFound", Rule);
            var writeRule = typeof(HeronBindingNote).GetMethod("TypedIdsOnAWrite", Rule);

            Check(typedRule != null, "the binder has a rule for ids typed as digits");
            Check(notFoundRule != null, "and a refusal naming every typed id that names nothing");
            Check(writeRule != null, "and a refusal for typed ids on a write");
            if (typedRule == null || notFoundRule == null || writeRule == null) return;

            Func<string, Tuple<List<string>, string>> typed = text =>
            {
                var args = new object[] { text, null };
                var ids = (List<string>)typedRule.Invoke(null, args);
                return Tuple.Create(ids, (string)args[1]);
            };

            // THE ROW'S OWN CASE - the three ids PLACE_FAMILY_INSTANCES gave.
            var three = typed("8453537, 8453556,8453557");
            Check(three.Item2 == null && three.Item1 != null && three.Item1.Count == 3
                  && three.Item1[0] == "8453537" && three.Item1[2] == "8453557",
                  "three ids typed are three TEXTS, in the order typed, spaces trimmed");
            var wide = typed("2147483648");
            Check(wide.Item2 == null && wide.Item1 != null && wide.Item1[0] == "2147483648",
                  "an id past int's range is kept as text - nothing is parsed (Revit 2024's long ids)");

            // NOT AN ID LIST - the binder's other rules decide, as before.
            Check(typed("selected").Item1 == null && typed("selected").Item2 == null,
                  "`selected` is not typed ids and is not refused here");
            Check(typed("").Item1 == null && typed("  ").Item2 == null,
                  "a blank is not typed ids - it binds an empty list as before");
            Check(typed("Level 1").Item1 == null && typed("Level 1").Item2 == null,
                  "a name is left to OneIdNamed, which refuses it as before");

            // REFUSED WHOLE.
            var mixed = typed("8453537, Level 1");
            Check(mixed.Item1 == null && mixed.Item2 != null
                  && mixed.Item2.IndexOf("\"Level 1\"", StringComparison.Ordinal) >= 0,
                  "an id beside a name is refused, naming the name - got \"" + mixed.Item2 + "\"");
            Check(typed("-1").Item1 == null && typed("-1").Item2 == null,
                  "a minus sign is not an id - InvalidElementId is never typed in");
            Check(typed("8453537, -1").Item2 != null,
                  "and beside a real id it refuses the list");
            Check(typed("٣٤").Item1 == null,
                  "digits other than 0-9 are not an id");
            var twice = typed("8453537, 8453537");
            Check(twice.Item1 == null && twice.Item2 != null
                  && twice.Item2.IndexOf("8453537", StringComparison.Ordinal) >= 0,
                  "an id typed twice is refused - an element bound twice is turned twice");

            // EVERY ONE NOT FOUND IS NAMED, AND NOTHING IS BOUND.
            var gone = (string)notFoundRule.Invoke(null, new object[]
                { new List<string> { "99999999", "88888888" }, 3, "Project1" }) ?? "";
            Check(gone.IndexOf("99999999", StringComparison.Ordinal) >= 0
                  && gone.IndexOf("88888888", StringComparison.Ordinal) >= 0,
                  "both ids that name nothing are named - got \"" + gone + "\"");
            Check(gone.IndexOf("2 of the 3", StringComparison.Ordinal) >= 0,
                  "and how many of how many");
            Check(gone.IndexOf("'Project1'", StringComparison.Ordinal) >= 0,
                  "and the model they were looked for in");
            Check(gone.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                  "and that nothing was bound - the found one is not bound alone");
            Check(notFoundRule.Invoke(null, new object[] { new List<string>(), 3, "Project1" }) == null,
                  "nothing missing is no refusal");

            // ROW 5b-2276: THE LONG UNIQUE ID the family form tools print is an
            // id too, kept as text, and may sit beside a number in one list.
            const string Unique = "921d522a-3b4c-4d5e-8f60-718293a4b5c6-00001944";
            var unique = typed(Unique);
            Check(unique.Item2 == null && unique.Item1 != null && unique.Item1.Count == 1
                  && unique.Item1[0] == Unique,
                  "a unique id typed is one TEXT, as typed - got \"" + unique.Item2 + "\"");
            var both = typed("8453537, " + Unique);
            Check(both.Item2 == null && both.Item1 != null && both.Item1.Count == 2,
                  "a number and a unique id in one list are two ids - got \"" + both.Item2 + "\"");
            Check(typed(Unique + ", Level 1").Item2 != null,
                  "a unique id beside a name refuses the list, as a number does");
            Check(typed("921d522a-3b4c-4d5e-8f60").Item1 == null
                  && typed("921d522a-3b4c-4d5e-8f60").Item2 == null,
                  "a part of a unique id is not one - left to the other rules");
            Check(typed("921d522g-3b4c-4d5e-8f60-718293a4b5c6-00001944").Item1 == null,
                  "a letter past 'f' is not hex - not a unique id");
            Check(typed(Unique + ", " + Unique).Item2 != null,
                  "a unique id typed twice is refused");
            var sameRule = typeof(HeronBindingNote).GetMethod("TypedIdsSameElement", Rule);
            Check(sameRule != null, "and a refusal for a number and a unique id naming one element");
            if (sameRule != null)
            {
                var same = (string)sameRule.Invoke(null, new object[] { "6900", Unique }) ?? "";
                Check(same.IndexOf("6900", StringComparison.Ordinal) >= 0
                      && same.IndexOf(Unique, StringComparison.Ordinal) >= 0
                      && same.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                      "it names both and says nothing was bound - got \"" + same + "\"");
            }

            var write = (string)writeRule.Invoke(null, new object[] { "elementIds" }) ?? "";
            Check(write.IndexOf("FILTER_ELEMENTS_BY_ID", StringComparison.Ordinal) >= 0
                  && write.IndexOf("expect_from", StringComparison.Ordinal) >= 0
                  && write.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                  "a write is sent to the read first, then expect_from - got \"" + write + "\"");
        }

        /// <summary>
        /// FRAGMENT-ISSUES row 5b-1994: a `name=value; name=value` list - the
        /// `values` of SET_FAMILY_TYPE_VALUES, and every other need typed as an
        /// IDictionary - was split on EVERY semicolon, so a text value that held
        /// one could not be written as the owner gave it. On 2026-11-23 (Revit
        /// 2020) a filter's efficiency, "...ASHRAE 52/76; design 81 % / 91 %",
        /// was refused with `"design 81 % / 91 %" is not an entry for 'values'`,
        /// and the only way round was to rewrite it with commas.
        ///
        /// A VALUE IN DOUBLE QUOTES KEEPS ITS SEMICOLONS AND ITS SPACES, and
        /// \" inside it is a quote. An unquoted list splits exactly as before.
        ///
        /// By reflection for Foreign's reason: on the code before the row the
        /// rule does not exist, and these fail as checks, not as a build error.
        /// </summary>
        private static void NamedList()
        {
            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var rule = typeof(HeronBindingNote).GetMethod("NamedEntries", Rule);
            Check(rule != null, "the binder has ONE rule for splitting a name=value; list (row 5b-1994)");
            if (rule == null) return;

            const string Shown = "\"view=*-Mech*; sheet=A-*\"";
            Func<string, Tuple<List<KeyValuePair<string, string>>, string>> split = text =>
            {
                var args = new object[] { text, "values", Shown, null };
                var entries = (List<KeyValuePair<string, string>>)rule.Invoke(null, args);
                return Tuple.Create(entries, (string)args[3]);
            };
            Func<List<KeyValuePair<string, string>>, string> said = entries =>
            {
                if (entries == null) return "(null)";
                var parts = new List<string>();
                foreach (var e in entries) parts.Add("[" + e.Key + "]=[" + e.Value + "]");
                return string.Join(" ", parts.ToArray());
            };

            // THE ROW'S OWN TEXT, quoted. It was refused; now it is two entries.
            var row = split("Filter_Efficiency=\"92-94 % (EN 779 mod.), 70 % ASHRAE 52/76; "
                            + "design 81 % / 91 %\"; Filter_Cell=Bag, G4");
            Check(row.Item2 == null && row.Item1 != null && row.Item1.Count == 2
                  && row.Item1[0].Key == "Filter_Efficiency"
                  && row.Item1[0].Value == "92-94 % (EN 779 mod.), 70 % ASHRAE 52/76; design 81 % / 91 %"
                  && row.Item1[1].Key == "Filter_Cell" && row.Item1[1].Value == "Bag, G4",
                  "a quoted value keeps its semicolon, and the entry after it is its own - got "
                  + said(row.Item1) + " / " + row.Item2);

            // THE SAME TEXT UNQUOTED IS STILL REFUSED, in the words it was.
            var bare = split("Filter_Efficiency=70 % ASHRAE 52/76; design 81 % / 91 %");
            Check(bare.Item1 == null && bare.Item2 != null
                  && bare.Item2.IndexOf("\"design 81 % / 91 %\" is not an entry for 'values'",
                                        StringComparison.Ordinal) >= 0,
                  "unquoted, the second half is still not an entry - got \"" + bare.Item2 + "\"");
            Check(bare.Item2 != null && bare.Item2.IndexOf("double quotes", StringComparison.Ordinal) >= 0,
                  "and the refusal says a value holding a semicolon goes in double quotes");

            // UNQUOTED LISTS SPLIT EXACTLY AS BEFORE.
            var plain = split("  Width = 600 ;Depth=600;; Name=a=b ; ");
            Check(plain.Item2 == null && said(plain.Item1) == "[Width]=[600] [Depth]=[600] [Name]=[a=b]",
                  "an unquoted list: trimmed, empty pieces skipped, the first = splits - got "
                  + said(plain.Item1));
            var inch = split("Size=12\" duct; Note=it's \"fine\"");
            Check(inch.Item2 == null && said(inch.Item1) == "[Size]=[12\" duct] [Note]=[it's \"fine\"]",
                  "a quote that does not OPEN the value is text, as before - got " + said(inch.Item1));
            Check(split("").Item2 == null && split("").Item1 != null && split("").Item1.Count == 0
                  && split(null).Item1 != null && split(" ; ").Item1.Count == 0,
                  "an empty list is no entries, not a refusal");
            var noKey = split("=5");
            Check(noKey.Item1 == null && noKey.Item2 != null
                  && noKey.Item2.IndexOf("\"=5\" is not an entry", StringComparison.Ordinal) >= 0,
                  "a value with no name is refused as before - got \"" + noKey.Item2 + "\"");

            // QUOTED: SPACES KEPT, A BLANK, AN ESCAPED QUOTE, A BACKSLASH.
            var spaces = split("prefix=\" L1 - \"; blank=\"\"; size=\"12\\\" duct\"; path=\"C:\\temp\"");
            Check(spaces.Item2 == null && spaces.Item1 != null && spaces.Item1.Count == 4
                  && spaces.Item1[0].Value == " L1 - " && spaces.Item1[1].Value == ""
                  && spaces.Item1[2].Value == "12\" duct" && spaces.Item1[3].Value == "C:\\temp",
                  "quoted: spaces kept, \"\" is blank, \\\" is a quote, a lone backslash stays - got "
                  + said(spaces.Item1));
            var tail = split("a=\"x; y\"   ; b=1");
            Check(tail.Item2 == null && said(tail.Item1) == "[a]=[x; y] [b]=[1]",
                  "spaces between the closing quote and the semicolon are allowed - got " + said(tail.Item1));
            var last = split("a=1; b=\"x;y\"");
            Check(last.Item2 == null && said(last.Item1) == "[a]=[1] [b]=[x;y]",
                  "a quoted value can be the last entry - got " + said(last.Item1));

            // REFUSED, IN WORDS: A QUOTE NEVER CLOSED, OR TEXT AFTER IT.
            var open = split("Filter_Efficiency=\"92 %; design 81 %; Filter_Cell=G4");
            Check(open.Item1 == null && open.Item2 != null
                  && open.Item2.IndexOf("'Filter_Efficiency'", StringComparison.Ordinal) >= 0
                  && open.Item2.IndexOf("never closes", StringComparison.Ordinal) >= 0,
                  "a quote opened and never closed is refused, naming the entry - got \"" + open.Item2 + "\"");
            var after = split("Size=\"12\" duct; b=1");
            Check(after.Item1 == null && after.Item2 != null
                  && after.Item2.IndexOf("'Size'", StringComparison.Ordinal) >= 0
                  && after.Item2.IndexOf("after its closing quote", StringComparison.Ordinal) >= 0,
                  "text after a closing quote is refused, not guessed at - got \"" + after.Item2 + "\"");
        }

        /// <summary>
        /// FRAGMENT-ISSUES row 5b-1364, items 2 and 3: every comma list the
        /// binder takes was split on EVERY comma, so a name holding one - a view
        /// filter called "Smith, John" - bound as two names, and nothing could
        /// keep it whole.
        ///
        /// AN ITEM IN DOUBLE QUOTES KEEPS ITS COMMAS AND ITS SPACES, and \"
        /// inside it is a quote - NamedEntries' rule, on a comma list. An
        /// unquoted list splits exactly as before.
        ///
        /// By reflection for Foreign's reason: on the code before the row the
        /// rule does not exist, and these fail as checks, not as a build error.
        /// </summary>
        private static void CommaList()
        {
            Console.WriteLine();
            Console.WriteLine("A comma list keeps a comma inside double quotes (row 5b-1364)");

            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var rule = typeof(HeronBindingNote).GetMethod("ListParts", Rule);
            Check(rule != null, "the binder has ONE rule for splitting a comma list (row 5b-1364)");
            if (rule == null) return;

            Func<string, Tuple<List<string>, string>> split = text =>
            {
                var args = new object[] { text, null };
                var items = (List<string>)rule.Invoke(null, args);
                return Tuple.Create(items, (string)args[1]);
            };
            Func<List<string>, string> said = items =>
            {
                if (items == null) return "(null)";
                var parts = new List<string>();
                foreach (var item in items) parts.Add("[" + item + "]");
                return string.Join(" ", parts.ToArray());
            };

            // THE ROW'S OWN CASE. Every comma split it; quoted, it is one name.
            var row = split("\"Smith, John\", Level 2");
            Check(row.Item2 == null && said(row.Item1) == "[Smith, John] [Level 2]",
                  "a quoted name keeps its comma, and the item after it is its own - got "
                  + said(row.Item1) + " / " + row.Item2);
            var alone = split("\"Smith, John\"");
            Check(alone.Item2 == null && said(alone.Item1) == "[Smith, John]",
                  "one quoted name alone is one item - got " + said(alone.Item1));

            // UNQUOTED LISTS SPLIT EXACTLY AS BEFORE.
            var bare = split("Smith, John");
            Check(bare.Item2 == null && said(bare.Item1) == "[Smith] [John]",
                  "unquoted, every comma still splits - got " + said(bare.Item1));
            var plain = split("  Ducts ,,Pipes , ");
            Check(plain.Item2 == null && said(plain.Item1) == "[Ducts] [Pipes]",
                  "trimmed, and an empty item dropped as a typing slip - got " + said(plain.Item1));
            var inch = split("12\" duct, 24\" x 24\" grille");
            Check(inch.Item2 == null && said(inch.Item1) == "[12\" duct] [24\" x 24\" grille]",
                  "a quote that does not OPEN an item is text, as before - got " + said(inch.Item1));
            Check(split("").Item2 == null && split("").Item1 != null && split("").Item1.Count == 0
                  && split(null).Item1 != null && split(null).Item1.Count == 0
                  && split(" , ").Item1 != null && split(" , ").Item1.Count == 0,
                  "an empty list is no items, not a refusal, as before");
            var numbers = split("5000, 3000, 2800");
            Check(numbers.Item2 == null && said(numbers.Item1) == "[5000] [3000] [2800]",
                  "a point's three numbers still split at each comma - got " + said(numbers.Item1));

            // QUOTED: SPACES KEPT, A BLANK DROPPED, AN ESCAPED QUOTE, A BACKSLASH.
            var kept = split("\" L1 \", \"\", \"12\\\" duct\", \"C:\\temp\"");
            Check(kept.Item2 == null && said(kept.Item1) == "[ L1 ] [12\" duct] [C:\\temp]",
                  "quoted: spaces kept, \"\" dropped, \\\" is a quote, a lone backslash stays - got "
                  + said(kept.Item1));
            var tail = split("\"a, b\"   , c");
            Check(tail.Item2 == null && said(tail.Item1) == "[a, b] [c]",
                  "spaces between the closing quote and the comma are allowed - got " + said(tail.Item1));
            var last = split("a, \"b,c\"");
            Check(last.Item2 == null && said(last.Item1) == "[a] [b,c]",
                  "a quoted item can be the last one - got " + said(last.Item1));

            // REFUSED, IN WORDS: A QUOTE NEVER CLOSED, OR TEXT AFTER IT.
            var open = split("\"Smith, John, Level 2");
            Check(open.Item1 == null && open.Item2 != null
                  && open.Item2.IndexOf("never closes", StringComparison.Ordinal) >= 0
                  && open.Item2.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                  "a quote opened and never closed is refused, not bound as one long name - got \""
                  + open.Item2 + "\"");
            var after = split("\"12\" duct, b");
            Check(after.Item1 == null && after.Item2 != null
                  && after.Item2.IndexOf("after its closing quote", StringComparison.Ordinal) >= 0
                  && after.Item2.IndexOf("\"duct\"", StringComparison.Ordinal) >= 0,
                  "text after a closing quote is refused, naming it - got \"" + after.Item2 + "\"");
        }

        /// <summary>
        /// FRAGMENT-ISSUES row 5b-1120: SET_ROUTING_PREFERENCE found a fitting
        /// by its TYPE NAME alone, so "Standard" - the type name of a mitred
        /// elbow and of a balancing damper in the row's project - bound
        /// whichever the collector met first, and "Family: Type" was not a
        /// name it took.
        ///
        /// THE RULE ASKED HERE IS THE FRAGMENT'S OWN TEXT. A fragment is
        /// compiled on its own inside Revit and cannot call HeronBindingNote,
        /// so tests/test_binding_note.py copies the lines between the
        /// fragment's two PART NAMES markers, unchanged, into
        /// FragmentPartNames and the project file compiles that in. One copy:
        /// what is checked here is what runs in Revit.
        ///
        /// BY REFLECTION, for Foreign's reason. Built without the fragment's
        /// block - the fragment as it stood before the row has none - the
        /// first check fails and VERSION 1'S RULE STANDS IN, the first part
        /// whose own name is the name asked for. So the checks below still
        /// run, and the ones that fail are exactly what version 1 got wrong.
        ///
        /// WHAT THIS CANNOT SEE: which parts a project holds, and that the
        /// fragment binds only when ONE fits. The suite reads the second off
        /// the fragment's code; the first needs a Revit. The same goes for
        /// the swap rule at the end: what it answers is checked here, that
        /// the fragment commits on nothing else is read by the suite, and
        /// what Revit does to the rules needs a Revit.
        /// </summary>
        private static void Parts()
        {
            Console.WriteLine();
            Console.WriteLine("SET_ROUTING_PREFERENCE names a fitting as Family: Type (row 5b-1120)");

            var handed = Type.GetType("Heron.BindingNote.TestHost.FragmentPartNames");
            var rule = handed == null
                ? null
                : handed.GetMethod("Named", BindingFlags.NonPublic | BindingFlags.Static);
            Check(rule != null,
                  "the fragment's own part-name rule was handed over and compiled in");

            Func<IList<string>, IList<string>, string, List<int>> fits = (inFamilies, inNames, wanted) =>
            {
                if (rule != null)
                    return (List<int>)rule.Invoke(null, new object[] { inFamilies, inNames, wanted });

                // VERSION 1, kept only so the checks below run without the
                // block: the first part whose own name is the one asked for.
                var first = new List<int>();
                for (var i = 0; i < inNames.Count; i++)
                {
                    if (!string.Equals(inNames[i], wanted, StringComparison.OrdinalIgnoreCase)) continue;
                    first.Add(i);
                    break;
                }
                return first;
            };
            Func<List<int>, int, bool> only = (answer, at) =>
                answer != null && answer.Count == 1 && answer[0] == at;

            // THE ROW'S OWN PROJECT: two loaded families with a type called
            // "Standard", and a third whose type name nothing else has.
            const string Elbow = "M_Rectangular Elbow - Mitered";
            const string Damper = "M_Balancing Damper - Rectangular";
            const string Radius = "M_Rectangular Elbow - Radius";
            var families = new List<string> { Elbow, Damper, Radius };
            var names = new List<string> { "Standard", "Standard", "1.5 W" };

            Check(fits(families, names, "Standard").Count == 2,
                  "\"Standard\" fits BOTH families that have that type, so the fragment refuses - "
                  + "version 1 took the first");
            Check(only(fits(families, names, Elbow + ": Standard"), 0),
                  "\"Family: Type\" names the elbow, and only the elbow");
            Check(only(fits(families, names, Damper + ": Standard"), 1),
                  "and the damper is named the same way");
            Check(only(fits(families, names, Elbow + " : Standard"), 0),
                  "\"Family : Type\", as SELECT_TYPES prints it, names it too");
            Check(only(fits(families, names, Elbow + ":Standard"), 0),
                  "and so does no space at all");
            Check(only(fits(families, names, "m_rectangular elbow - mitered: STANDARD"), 0),
                  "capitals do not count in either half, as they never did for a name alone");
            Check(only(fits(families, names, "1.5 W"), 2),
                  "a type name only ONE family has still names it alone");
            Check(only(fits(families, names, "1.5 w"), 2),
                  "capitals aside");
            Check(fits(families, names, Elbow).Count == 0,
                  "a family's name alone names no type - the fragment lists what came close");
            Check(fits(families, names, "M_Round Elbow: Standard").Count == 0,
                  "a family that is not loaded names nothing, whatever its type is called");
            Check(fits(families, names, Elbow + ": 1.5 W").Count == 0,
                  "and nor does a loaded family with another family's type");
            Check(fits(families, names, ": Standard").Count == 0,
                  "a colon with no family before it names nothing");

            // SEGMENTS HAVE NO FAMILY, and are found as before.
            var none = new List<string> { "", "", "" };
            var segments = new List<string> { "Copper - K", "Copper - L", "Carbon Steel - Schedule 40" };
            Check(only(fits(none, segments, "Copper - K"), 0),
                  "a segment is still named by its own name");
            Check(only(fits(none, segments, "copper - l"), 1),
                  "capitals aside, as before");
            Check(fits(none, segments, "Copper").Count == 0,
                  "part of a name is still not the name - \"Copper\" is not \"Copper - K\"");
            Check(fits(none, segments, "Pipe: Copper - K").Count == 0,
                  "and a segment has no family to be named with");

            // WHAT THE BINDER TAKES FOR A TYPE, THIS TAKES FOR A FITTING - the
            // name one Heron tool hands out is never refused by this one.
            var agree = true;
            for (var i = 0; i < families.Count; i++)
            {
                foreach (var spelling in new[] { ": ", " : ", ":" })
                {
                    var text = families[i] + spelling + names[i];
                    if (!HeronBindingNote.TypeNameMatches(families[i], names[i], text)
                        || !only(fits(families, names, text), i))
                        agree = false;
                }
            }
            Check(agree,
                  "every spelling HeronBindingNote.TypeNameMatches takes for a type names that "
                  + "one fitting here");

            // ROW 5b-1549, THE SWAP THAT IS KEPT. The old rule is removed and
            // the new one added at the same index. A review of that change
            // found the read-back asked only which part the rule AT THAT INDEX
            // pointed at: where AddRule added nothing and the next rule
            // already pointed at the part asked for, that reads as asked with
            // one rule deleted. The fragment's rule now takes the count too,
            // and it is the fragment's own line that is asked here. Without
            // it, the part alone stands in - the rule as it first stood.
            var heldRule = handed == null
                ? null
                : handed.GetMethod("Held", BindingFlags.NonPublic | BindingFlags.Static);
            Check(heldRule != null,
                  "the fragment's own rule for keeping a swap was handed over and compiled in");
            Func<int, int, bool, bool> held = (rulesBefore, rulesAfter, pointsAtWanted) =>
                heldRule != null
                    ? (bool)heldRule.Invoke(null, new object[] { rulesBefore, rulesAfter, pointsAtWanted })
                    : pointsAtWanted;

            Check(held(3, 3, true),
                  "a rule that reads back as asked, in a group of as many rules as before, is kept");
            Check(!held(3, 2, true),
                  "ONE RULE FEWER is not kept, though the rule at the index reads as asked - "
                  + "the next rule already pointed there");
            Check(!held(1, 0, true) && !held(3, 4, true),
                  "nor is a group left empty, or one rule longer");
            Check(!held(3, -1, true),
                  "a count that could not be read is not a count that held");
            Check(!held(3, 3, false),
                  "and the right count with the wrong part is still not kept");
        }

        /// <summary>
        /// FRAGMENT-ISSUES rows 5b-2227 and 5b-2228, issue #1995:
        /// SET_ROUTING_PREFERENCE version 3 adds a rule and sets a rule's size
        /// range. What a modeller TYPES - the job, the group, a size, a range,
        /// a position - is decided by plain-text rules in the fragment's PART
        /// NAMES block, handed over the same way as the name rule above, and
        /// asked here with the field build's own values: threaded 15 - 50 mm
        /// above grooved 65 - 300 mm, the empty Flange row, a segment rule
        /// taken to 300 mm.
        ///
        /// BY REFLECTION, for Parts' reason: built from a fragment with no
        /// such rules - version 2 has none - the first check of each fails and
        /// the rest fail as checks, never as a build error.
        ///
        /// WHAT THIS CANNOT SEE: what Revit does with the rule. That a rule is
        /// added at the position, that its range reads back, and whether Revit
        /// itself refuses an overlap, need a Revit - NEEDS-CHECKING Group SU.
        /// </summary>
        private static void RoutingRules()
        {
            Console.WriteLine();
            Console.WriteLine("SET_ROUTING_PREFERENCE version 3 reads what is asked (rows 5b-2227, 5b-2228)");

            var handed = Type.GetType("Heron.BindingNote.TestHost.FragmentPartNames");
            Func<string, MethodInfo> rule = name => handed == null
                ? null
                : handed.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);

            var mode = rule("Mode");
            var groupKey = rule("GroupKey");
            var groupLabel = rule("GroupLabel");
            var size = rule("Size");
            var rangeProblem = rule("RangeProblem");
            var overlap = rule("Overlap");
            var position = rule("PositionFits");
            var expected = rule("Expected");
            var junction = rule("Junction");
            Check(junction != null,
                  "the fragment's own rule for the junction type - Tee or Tap - was handed over too");
            Check(mode != null && groupKey != null && groupLabel != null && size != null
                  && rangeProblem != null && overlap != null && position != null && expected != null,
                  "the fragment's own rules for the job, the group, a size, a range, an overlap, "
                  + "a position and the rule count were handed over and compiled in");

            Func<string, string> modeOf = said =>
                mode == null ? "<missing>" : (string)mode.Invoke(null, new object[] { said });
            Func<string, string> keyOf = said =>
                groupKey == null ? "<missing>" : (string)groupKey.Invoke(null, new object[] { said });
            Func<string, string> labelOf = key =>
                groupLabel == null ? "<missing>" : (string)groupLabel.Invoke(null, new object[] { key });
            Func<string, double> sizeOf = said =>
                size == null ? -2 : (double)size.Invoke(null, new object[] { said });
            Func<double, double, string> problemOf = (low, high) =>
                rangeProblem == null ? "<missing>" : (string)rangeProblem.Invoke(null, new object[] { low, high });
            Func<double, double, double, double, bool> overlaps = (lowA, highA, lowB, highB) =>
                overlap != null && (bool)overlap.Invoke(null, new object[] { lowA, highA, lowB, highB });
            Func<string, int, int, bool> fits = (job, at, count) =>
                position != null && (bool)position.Invoke(null, new object[] { job, at, count });
            Func<int, string, int> rulesAfter = (before, job) =>
                expected == null ? -2 : (int)expected.Invoke(null, new object[] { before, job });
            Func<string, string> junctionOf = said =>
                junction == null ? "<missing>" : (string)junction.Invoke(null, new object[] { said });

            // THE JOB. Empty is version 2's swap, so every caller that never
            // says `mode` gets exactly what it got before.
            Check(modeOf("") == "swap" && modeOf(null) == "swap" && modeOf("swap") == "swap",
                  "no mode is swap - version 2's job, unchanged for every caller that never says one");
            Check(modeOf("add") == "add" && modeOf(" Add ") == "add" && modeOf("insert") == "add",
                  "add, in any capitals and spacing, is add");
            Check(modeOf("size") == "size" && modeOf("range") == "size" && modeOf("Size Range") == "size",
                  "size and range are the size job");
            Check(modeOf("change") == null && modeOf("edit") == null,
                  "a word that could mean the part or the range - change - is refused, as is one "
                  + "that names no job");
            Check(modeOf("remove") == "remove" && modeOf("Delete") == "remove",
                  "remove and delete are the remove job");
            Check(modeOf("move") == "move" && modeOf("reorder") == "move",
                  "move and reorder are the move job");
            Check(modeOf("junction") == "junction" && modeOf("Junction Type") == "junction"
                  && modeOf("preferred junction type") == "junction",
                  "the dialog's Preferred Junction Type is the junction job");

            // THE GROUP, IN THE MODELLER'S WORDS (row 5b-2237's half for this card).
            Check(keyOf("") == "Segments" && keyOf("Pipe Segments") == "Segments",
                  "no group is Segments, as before, and the dialog's Pipe Segments is too");
            Check(keyOf("Flange") == "MechanicalJoints" && keyOf("flanges") == "MechanicalJoints"
                  && keyOf("MechanicalJoints") == "MechanicalJoints"
                  && keyOf("Mechanical Joints") == "MechanicalJoints",
                  "Flange, as Revit's dialog writes it, is the API's MechanicalJoints - and the API's "
                  + "name still works");
            Check(keyOf("Elbow") == "Elbows" && keyOf("unions") == "Unions" && keyOf("Cap") == "Caps",
                  "singular or plural, capitals aside");
            Check(keyOf("Tees") == null && keyOf("Undefined") == null,
                  "a word that names no group, and Revit's placeholder, name nothing");
            Check(labelOf("MechanicalJoints") == "Flange" && labelOf("Elbows") == "Elbows",
                  "an answer calls that group Flange, and every other by its own name");

            // A SIZE, AS TYPED.
            Check(sizeOf("65") == 65 && sizeOf("65 mm") == 65 && sizeOf("65mm") == 65
                  && sizeOf("DN65") == 65 && sizeOf(" dn 65 ") == 65,
                  "65, 65 mm, 65mm and DN65 are all 65 millimetres");
            Check(sizeOf("12.5") == 12.5,
                  "a decimal point is read as one");
            Check(double.IsNaN(sizeOf("")) && double.IsNaN(sizeOf(null)) && double.IsNaN(sizeOf("  ")),
                  "nothing typed is not a size of 0 - it is a side not given");
            Check(double.IsPositiveInfinity(sizeOf("All")) && double.IsPositiveInfinity(sizeOf("all")),
                  "All is Revit's own range end, kept apart from any number");
            Check(sizeOf("-50") == -1 && sizeOf("fifty") == -1 && sizeOf("50,5") == -1
                  && sizeOf("1e3") == -1,
                  "a negative number, a word, a comma and an exponent are refused as not sizes");

            // A RANGE.
            Check(problemOf(15, 50) == null && problemOf(65, 300) == null && problemOf(50, 50) == null,
                  "15 - 50, 65 - 300 and a one-size 50 - 50 are ranges");
            var backwards = problemOf(300, 65);
            Check(backwards != null && backwards.IndexOf("300", StringComparison.Ordinal) >= 0
                  && backwards.IndexOf("65", StringComparison.Ordinal) >= 0,
                  "a minimum above its maximum is refused, naming both - got '" + backwards + "'");

            // AN OVERLAP - the field build's own values.
            Check(!overlaps(15, 50, 65, 300) && !overlaps(65, 300, 15, 50),
                  "threaded 15 - 50 beside grooved 65 - 300 do not overlap, whichever is asked first");
            Check(overlaps(15, 80, 65, 300) && overlaps(65, 300, 15, 80),
                  "15 - 80 beside 65 - 300 overlaps, both ways round");
            Check(overlaps(15, 50, 50, 65),
                  "ranges that only touch overlap - both take 50 mm");
            Check(overlaps(20, 40, 15, 300) && overlaps(15, 300, 20, 40),
                  "a range inside another overlaps it");
            Check(overlaps(15, 50, 15, 50),
                  "and so does the same range twice");

            // A POSITION.
            Check(fits("add", 0, 0),
                  "an empty group - the empty Flange row - takes a new rule at position 0");
            Check(fits("add", 0, 1) && fits("add", 1, 1) && !fits("add", 2, 1) && !fits("add", -1, 1),
                  "with one rule, an add goes above it (0) or below it (1), and nowhere else");
            Check(fits("swap", 0, 1) && !fits("swap", 1, 1) && !fits("size", 1, 1) && !fits("size", 0, 0),
                  "a swap or a size change takes only a rule that is there - never one past the last, "
                  + "never in an empty group");

            // THE COUNT A CHANGE IS KEPT ON.
            Check(rulesAfter(1, "add") == 2 && rulesAfter(0, "add") == 1,
                  "after an add the group should hold one rule more");
            Check(rulesAfter(3, "swap") == 3 && rulesAfter(3, "size") == 3 && rulesAfter(3, "move") == 3,
                  "after a swap, a size change or a move, as many as before");
            Check(rulesAfter(2, "remove") == 1,
                  "after a remove, one rule fewer");

            // A MOVE'S DESTINATION is a rule that is there, as a swap's is.
            Check(fits("move", 1, 2) && !fits("move", 2, 2) && fits("remove", 0, 1) && !fits("remove", 0, 0),
                  "a move goes to a position that is there, and a remove takes a rule that is there");

            // THE JUNCTION TYPE, as the dialog lists it.
            Check(junctionOf("Tee") == "Tee" && junctionOf("tee") == "Tee" && junctionOf(" TAP ") == "Tap",
                  "Tee and Tap, in any capitals, are the two junction types");
            Check(junctionOf("") == null && junctionOf("Wye") == null && junctionOf("T") == null,
                  "nothing, or a word that is neither, is refused rather than guessed");
        }

        /// <summary>
        /// FRAGMENT-ISSUES row 75: a linked element carried to the next
        /// fragment is refused by name, not bound as a host element id.
        ///
        /// ASKED BY REFLECTION, NOT CALLED, and on purpose: against the code
        /// as it stood these two rules did not exist, and a direct call would
        /// stop the host COMPILING - one build error in place of every check
        /// below. Looked up by name, a missing rule is one clean failure and
        /// the rest still run and fail, which is what shows they test the fix.
        /// </summary>
        private static void Foreign()
        {
            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var otherRule = typeof(HeronBindingNote).GetMethod("OtherDocument", Rule);
            var refuseRule = typeof(HeronBindingNote).GetMethod("CarriedFromElsewhere", Rule);

            Check(otherRule != null,
                  "the chain has a rule for WHICH document a carried element came from");
            Check(refuseRule != null,
                  "the binder has a rule for a carry that came from another document");

            Func<bool, string, string> other = (same, title) =>
                otherRule == null ? null : (string)otherRule.Invoke(null, new object[] { same, title });
            Func<ICollection<string>, string> refuse = documents =>
                refuseRule == null ? null : (string)refuseRule.Invoke(null, new object[]
                {
                    "elements", "IList<Element>", "from select-from-link", documents,
                    "Snowdon-scratch_ajmal.al",
                });

            const string Link = "Snowdon Towers Sample Architectural";

            // WHAT THE CARRY WRITES DOWN.
            Check(other(true, "Snowdon-scratch_ajmal.al") == null,
                  "an element of the document being read records nothing - it binds as before");
            Check(other(false, Link) == Link,
                  "an element of a LINK records the link's name");
            Check(other(false, "  " + Link + " ") == Link,
                  "trimmed, so one link is one name");
            var unnamed = other(false, null);
            Check(!string.IsNullOrEmpty(unnamed),
                  "a document with no readable name is STILL recorded - dropping it would read as 'came from here'");
            Check(!string.IsNullOrEmpty(other(false, "  ")),
                  "and so is a blank one");

            // WHAT THE BINDER DOES WITH IT. Nothing recorded binds as before.
            Check(refuse(null) == null && refuseRule != null,
                  "nothing recorded is not refused");
            Check(refuse(new List<string>()) == null && refuseRule != null,
                  "an empty record is not refused");

            // THE ROW'S OWN CASE: walls from the Architectural link, carried
            // into a fragment reading Snowdon-scratch.
            var said = refuse(new List<string> { Link }) ?? "";
            Check(said.Length > 0,
                  "linked walls carried into the host are REFUSED, not looked up there");
            Check(said.IndexOf("'" + Link + "'", StringComparison.Ordinal) >= 0,
                  "the refusal names the linked document - got \"" + said + "\"");
            Check(said.IndexOf("'elements'", StringComparison.Ordinal) >= 0,
                  "and the need it would not fill");
            Check(said.IndexOf("'Snowdon-scratch_ajmal.al'", StringComparison.Ordinal) >= 0,
                  "and the model being read, so the two are told apart");
            Check(said.IndexOf("from select-from-link", StringComparison.Ordinal) >= 0,
                  "and which step left them");
            Check(said.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                  "and says nothing was bound, as the chain's other refusals do");

            // SEVERAL LINKS, in a fixed order, each named once.
            var two = refuse(new List<string> { "Structural", Link, "Structural" }) ?? "";
            var a = two.IndexOf("'" + Link + "'", StringComparison.Ordinal);
            var s = two.IndexOf("'Structural'", StringComparison.Ordinal);
            Check(a >= 0 && s >= 0 && a < s,
                  "two links are both named, sorted, so one carry always refuses the same way");
            Check(s >= 0 && two.IndexOf("'Structural'", s + 1, StringComparison.Ordinal) < 0,
                  "and a link named twice is named once");

            // A record that is there but blank still refuses - see above.
            Check(!string.IsNullOrEmpty(refuse(new List<string> { "" })),
                  "a recorded document with no name still refuses");
        }

        /// <summary>
        /// OPEN-QUESTIONS Q-89, decided 2026-11-15: what a run that was taken
        /// back left is never handed on. TakenBack says, from how a run ended,
        /// whether it was - a dry run, a proof's trial, a Discard - and in what
        /// words; CarriedFromTakenBack is the binder's refusal. Each kind of
        /// run that was taken back is asked, and each that was not.
        ///
        /// By reflection for Foreign's reason: on the code before Q-89 was
        /// built neither rule exists, and these fail as checks, not as a build
        /// error.
        /// </summary>
        private static void TakenBack()
        {
            Console.WriteLine();
            Console.WriteLine("What a run that was taken back left is never handed on (Q-89)");

            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var howRule = typeof(HeronBindingNote).GetMethod("TakenBack", Rule);
            var refuseRule = typeof(HeronBindingNote).GetMethod("CarriedFromTakenBack", Rule);

            Check(howRule != null,
                  "the chain has a rule for whether the run that left it was taken back");
            Check(refuseRule != null,
                  "the binder has a refusal for what a run that was taken back left");

            // (writing, kept, asked, keptNothing)
            Func<bool, bool, bool, bool, string> how = (writing, kept, asked, nothing) =>
                howRule == null ? "(no rule)"
                    : (string)howRule.Invoke(null, new object[] { writing, kept, asked, nothing });
            Func<string, string, string, string> refuse = (wanted, by, words) =>
                refuseRule == null ? ""
                    : (string)refuseRule.Invoke(null, new object[]
                    {
                        wanted, by, words, "Project1",
                    }) ?? "";

            // EACH KIND OF RUN THAT WAS TAKEN BACK.
            var dry = how(true, false, false, false);
            Check(!string.IsNullOrEmpty(dry) && howRule != null,
                  "a change sent without apply - a DRY RUN, or a PROOF's trial - is taken back");
            Check((dry ?? "").IndexOf("dry run", StringComparison.Ordinal) >= 0
                  && (dry ?? "").IndexOf("proof", StringComparison.Ordinal) >= 0,
                  "and the words say it was one or the other - got \"" + dry + "\"");
            var discard = how(true, false, true, false);
            Check(!string.IsNullOrEmpty(discard) && howRule != null,
                  "a change the modeller was asked about and did not keep - a DISCARD - is taken back");
            Check((discard ?? "").IndexOf("Discard", StringComparison.Ordinal) >= 0,
                  "and the words say the modeller did not keep it - got \"" + discard + "\"");

            // AND EACH THAT WAS NOT, so what it left is still handed on.
            Check(how(true, true, false, false) == null,
                  "a change Revit kept is not taken back - what it left is handed on");
            Check(how(true, true, true, false) == null,
                  "nor one the modeller kept when asked");
            Check(how(true, false, false, true) == null,
                  "nor a keep Revit counted nothing in (D-160) - the model holds what it reported");
            Check(how(false, false, false, false) == null,
                  "nor a read, which opens nothing to take back");

            // THE REFUSAL, naming what was taken back and what to run instead.
            var own = refuse("rename-views", "rename-views", dry ?? "");
            Check(own.Length > 0,
                  "an expectation naming the run that was taken back is REFUSED");
            Check(own.IndexOf("'rename-views'", StringComparison.Ordinal) >= 0
                  && own.IndexOf("'Project1'", StringComparison.Ordinal) >= 0
                  && own.IndexOf(dry ?? "(none)", StringComparison.Ordinal) >= 0,
                  "and it says which run it was, on which model, and how it was taken back - got \""
                  + own + "\"");
            Check(own.IndexOf("no longer holds", StringComparison.Ordinal) >= 0,
                  "and why: it is of a change Revit no longer holds");
            Check(own.IndexOf("again and keep it", StringComparison.Ordinal) >= 0,
                  "and what to run instead: that run again, kept");
            Check(own.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                  "and that nothing was bound, as the chain's other refusals say");

            var earlier = refuse("find-views", "rename-views", discard ?? "");
            Check(earlier.IndexOf("'find-views' again, then send this", StringComparison.Ordinal) >= 0
                  && earlier.IndexOf("again and keep it", StringComparison.Ordinal) < 0,
                  "an expectation naming an EARLIER run is told to run THAT again - the run "
                  + "taken back replaced what it left - got \"" + earlier + "\"");
            Check(refuse("Rename-Views", "rename-views", dry ?? "")
                      .IndexOf("again and keep it", StringComparison.Ordinal) >= 0,
                  "and the run is matched however the expectation spells its case, as the binder matches it");
            Check(refuse("rename-views", null, "").IndexOf("(unknown)", StringComparison.Ordinal) >= 0
                  && refuse("rename-views", null, "")
                      .IndexOf("taken back", StringComparison.Ordinal) >= 0,
                  "a run with no name, or no words, is still refused, and says so");
        }

        /// <summary>
        /// FRAGMENT-ISSUES ROW 5b-1743, 2026-11-23: what an arrangement step
        /// left inside a write's own group, when that run stopped before its
        /// end, reads as taken back to the next request - so Q-89's refusal
        /// hands none of it on. By reflection, as TakenBack: on the code
        /// before the row was built the rule is missing, and these fail as
        /// checks rather than as a build error.
        /// </summary>
        private static void StoppedPartWay()
        {
            Console.WriteLine();
            Console.WriteLine("What a run that stopped inside its group left is never handed on (5b-1743)");

            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var rule = typeof(HeronBindingNote).GetMethod("StoppedPartWay", Rule);
            Check(rule != null,
                  "the chain has a rule for what a run that stopped inside its group left");
            Func<bool, string, string> after = (open, takenBack) =>
                rule == null ? "(no rule)"
                    : (string)rule.Invoke(null, new object[] { open, takenBack });

            var stopped = after(true, null);
            Check(!string.IsNullOrEmpty(stopped) && rule != null,
                  "left inside an open group by a run that never reached its end: TAKEN BACK");
            Check((stopped ?? "").IndexOf("stopped before its end", StringComparison.Ordinal) >= 0
                  && (stopped ?? "").IndexOf("arrangement steps", StringComparison.Ordinal) >= 0,
                  "and the words say the run stopped and its arrangement steps went with the "
                  + "group - got \"" + stopped + "\"");
            Check(after(true, "a change the modeller did not keep in Revit (Discard)")
                      == "a change the modeller did not keep in Revit (Discard)",
                  "a run's own account of how it was taken back is kept - it is the more exact");
            Check(after(false, null) == null,
                  "not left inside an open group: nothing is said - what a kept run left stands");
            Check(after(false, "x") == "x",
                  "and a mark already there is left as it was");

            // And the binder's refusal reads it as any run taken back.
            var refuseRule = typeof(HeronBindingNote).GetMethod("CarriedFromTakenBack", Rule);
            var refused = refuseRule == null || rule == null ? ""
                : (string)refuseRule.Invoke(null, new object[]
                  {
                      "find-overlapping-lines", "create-line", stopped, "Project1",
                  }) ?? "";
            Check(refused.IndexOf(stopped ?? "(none)", StringComparison.Ordinal) >= 0
                  && refused.IndexOf("NOTHING WAS BOUND", StringComparison.Ordinal) >= 0,
                  "the next request expecting the step's values is refused in those words, "
                  + "and binds nothing - got \"" + refused + "\"");
        }

        /// <summary>
        /// ROWS 5b-2025 AND 5b-2056, 2026-12-01: what a run's own setup made
        /// comes before a selection an earlier job left, and every carried
        /// name is labelled with the fragment that really left it. By
        /// reflection, as TakenBack: on the code before the rows were fixed
        /// both rules are missing, and these fail as checks rather than as a
        /// build error. That RevitFragment.cs asks them, where, is
        /// tests/test_setup_chain_reset.py's to read.
        /// </summary>
        private static void SetupFirst()
        {
            Console.WriteLine();
            Console.WriteLine("A run binds what its own setup made, and names who left each value (5b-2025, 5b-2056)");

            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var first = typeof(HeronBindingNote).GetMethod("CreatedBeforeSelection", Rule);
            Check(first != null, "the binder has a rule for what this run's setup made against the selection");
            Func<bool, bool, bool?> before = (open, bySetup) =>
                first == null ? (bool?)null : (bool)first.Invoke(null, new object[] { open, bySetup });

            Check(before(true, true) == true,
                  "`created` a setup step of THIS run left comes before the selection (5b-2025)");
            Check(before(false, true) == false,
                  "not once the run that made it has ended - an earlier request's `created` "
                  + "still comes after the selection, as before");
            Check(before(true, false) == false,
                  "nor a `created` an earlier run left, while this run's setup made something else");
            Check(before(false, false) == false, "and nothing changes with no setup at all");

            var left = typeof(HeronBindingNote).GetMethod("LeftBy", Rule);
            Check(left != null, "the binder has a rule for who left one carried name");
            Func<IDictionary<string, string>, string, string, string> by = (made, name, chainBy) =>
                left == null ? "(no rule)" : (string)left.Invoke(null, new object[] { made, name, chainBy });

            var made = new Dictionary<string, string>
            {
                { "elements", "report-level-elevations" },
                { "created", "create-text-note" },
            };
            Check(by(made, "elements", "create-text-note") == "report-level-elevations",
                  "four Levels an earlier read left are labelled with that read, not with the "
                  + "setup step that ran last (5b-2056) - got \"" + by(made, "elements", "create-text-note") + "\"");
            Check(by(made, "created", "create-text-note") == "create-text-note",
                  "and what the setup step made, with the setup step");
            Check(by(made, "values", "create-text-note") == "create-text-note",
                  "a name with no record falls back to the chain's newest, as before");
            Check(by(null, "elements", null) == "the previous fragment",
                  "and with nothing recorded at all the words are the old ones");
        }

        /// <summary>
        /// ROW 5b-3071, 2026-12-28: a room was found by its name and number
        /// together and by neither alone.
        /// </summary>
        private static void RoomsByAnyName()
        {
            Console.WriteLine();
            Console.WriteLine("A room by its id, its name and number, its number or its name (5b-3071)");

            Func<string, string, string, string, string, HeronNearNames.RoomRow> row = (id, kind, name, number, level) =>
                new HeronNearNames.RoomRow { Id = id, Kind = kind, Name = name, Number = number, Level = level,
                                             Full = name + " " + number };
            var rows = new List<HeronNearNames.RoomRow>
            {
                row("5001", "Room", "Hall", "SP-1", "Level 1"), row("5002", "Room", "Store", "102", "Level 1"),
                row("5003", "Room", "Store", "202", "Level 2"), row("5004", "Room", "102", "9", "Level 1"),
                row("5005", "Room", "Lobby", "7", "Level 1"), row("5006", "Space", "Lobby", "7", "Level 1"),
                row("5007", "Room", "Spare", "300", null), new HeronNearNames.RoomRow { Id = "5008" }
            };
            Func<string, string> said = text =>
            {
                string by;
                var hits = HeronNearNames.RoomsSaid(text, rows, out by);
                return string.Join(",", hits.ConvertAll(i => rows[i].Id).ToArray()) + (by == null ? "" : " by " + by);
            };

            Check(said("Hall SP-1") == "5001 by name and number", "the two together, as before");
            Check(said("SP-1") == "5001 by number" && said("Hall") == "5001 by name", "either alone, when one room has it");
            Check(said("5002") == "5002 by id" && said(" Hall ") == "5001 by name", "its id, and a space at the end does no harm");
            Check(said("102") == "5002 by number", "a room NAMED 102 does not hide the one NUMBERED 102");
            Check(said("Store") == "5002,5003 by name" && said("Lobby 7") == "5005,5006 by name and number",
                  "a name two rooms have, and a room and a space of one name and number, are more than one");
            Check(said("hall") == "" && said("Hal") == "" && said("") == "" && said(null) == "",
                  "capitals count, and half a name is no name");

            string how;
            Func<string, string> words = text =>
            {
                var hits = HeronNearNames.RoomsSaid(text, rows, out how);
                return HeronNearNames.WhichRoom(text, rows, hits, how, "Project1");
            };
            var stores = words("Store");
            Check(stores.Contains("2 rooms, spaces or areas") && stores.Contains("number 102, on Level 1, id 5002")
                  && stores.Contains("number 202, on Level 2, id 5003") && stores.EndsWith("Type the number, or the id."),
                  "more than one: each with its number, its level and its id - got \"" + stores + "\"");
            var lobby = words("Lobby 7");
            Check(lobby.Contains("room \"Lobby\"") && lobby.Contains("space \"Lobby\"") && lobby.EndsWith("Type the id."),
                  "a room and a space are told apart, and only the id does it - got \"" + lobby + "\"");
            var none = words("Hal");
            Check(none.Contains("No room, space or area in Project1") && none.Contains("\"Hall SP-1\""),
                  "none: what can be typed, and the nearest there are - got \"" + none + "\"");
            var same = new List<HeronNearNames.RoomRow>();
            for (var i = 0; i < 14; i++) same.Add(row("60" + i, "Room", "Office", "" + i, null));
            var many = HeronNearNames.WhichRoom("Office", same, HeronNearNames.RoomsSaid("Office", same, out how), how, "Project1");
            Check(many.Contains("14 rooms") && many.Contains("; and 4 more") && many.Contains("not placed on a level"),
                  "a long list is cut and counted, and one that is not placed says so");
        }

        /// <summary>
        /// ROW 5b-2615, 2026-12-28: a revision was found by its full name
        /// alone, and a name not found did not say which names there are.
        /// </summary>
        private static void RevisionsAndNearNames()
        {
            Console.WriteLine();
            Console.WriteLine("A revision by the words a modeller has for it, and the names there are (5b-2615)");

            Func<int, string, string, string, HeronNearNames.RevisionRow> row = (seq, printed, what, date) =>
                new HeronNearNames.RevisionRow { Sequence = seq, Printed = printed, Description = what, Date = date,
                                                 Name = "Seq. " + seq + " - " + what, Id = (9000 + seq).ToString() };
            var rows = new List<HeronNearNames.RevisionRow>
            {
                row(1, "A", "Tender", "2026-01-10"), row(2, "B", "For issue", "2026-02-20"),
                row(3, "4", "Tender", "2026-03-30"), row(4, "C", "As built", "2026-04-04"),
                row(12, null, "", "")
            };
            Func<string, string> said = text =>
                string.Join(",", HeronNearNames.RevisionsSaid(text, rows).ConvertAll(i => "" + rows[i].Sequence).ToArray());

            Check(said("For issue") == "2" && said("for ISSUE ") == "2", "by its description, capitals or not");
            Check(said("2") == "2" && said("Seq. 2") == "2" && said("seq 2") == "2"
                  && said("revision 2") == "2" && said("Rev. 2") == "2" && said("rev 2") == "2",
                  "by its number: 2, Seq. 2, revision 2, rev 2");
            Check(said("2026-02-20") == "2" && said("Seq. 2 - For issue") == "2" && said("9002") == "2",
                  "by its date, its full name, its element id");
            Check(said("b") == "2" && said("rev B") == "2", "by the number it prints");
            Check(said("Tender") == "1,3", "two of one description: both, so it is refused with both named");
            Check(said("4") == "3,4", "4 is a sequence and another's printed number: both");
            Check(said("Seq. 4") == "4", "and Seq. 4 is the sequence alone");
            Check(said("1") == "1", "1 is not 12");
            Check(said("") == "" && said("  ") == "" && said(null) == "",
                  "nothing said is no revision, not the one with no description");
            Check(said("Issue") == "" && said("Seq.") == "" && said("revision") == "",
                  "a part of a description, or the word alone, names none");
            var words = new List<HeronNearNames.RevisionRow> { row(1, "1", "Revision 2", ""), row(2, "2", "x", "") };
            Check(string.Join(",", HeronNearNames.RevisionsSaid("Revision 2", words)
                      .ConvertAll(i => "" + words[i].Sequence).ToArray()) == "1,2",
                  "a description that reads as another's number: both, never a guess");
            Check(rows[1].Label == "Seq. 2 'For issue' 2026-02-20", "and each is named as the dialog shows it");

            Check(HeronNearNames.There("x", new string[0]) == " There are none here.", "no names at all is said");
            Check(HeronNearNames.There("level 2", new[] { "Roof", "Level 2", "Level 1" })
                      == " There are: \"Level 2\", \"Level 1\", \"Roof\".",
                  "few names: all of them, the one with other capitals first - got "
                  + HeronNearNames.There("level 2", new[] { "Roof", "Level 2", "Level 1" }));
            var many = new List<string>();
            for (var i = 10; i < 40; i++) many.Add("Storey " + i);
            many.Add("Basement"); many.Add("Basement");
            var listed = HeronNearNames.There("Basment", many);
            Check(listed.StartsWith(" The nearest of the 31 there are: \"Basement\", ", StringComparison.Ordinal)
                  && listed.EndsWith(", and 21 more.", StringComparison.Ordinal)
                  && listed.Split('"').Length - 1 == 20,
                  "many: ten of them, a slip of the keys first, one name once, and how many more - got " + listed);
        }

        /// <summary>
        /// ROW 5b-2614, 2026-12-28: `points` typed and `toRoomAt` empty was
        /// answered "No points were given". By reflection, as the two below:
        /// on the code before the row the rule is missing and these fail as
        /// checks. That the binder asks it is test_binding_note.py's to read.
        /// </summary>
        private static void TheInputIsNamed()
        {
            Console.WriteLine();
            Console.WriteLine("A value's refusal names the input it is about (5b-2614)");

            var rule = typeof(HeronBindingNote).GetMethod("WhichInput", BindingFlags.NonPublic | BindingFlags.Static);
            Check(rule != null, "the binder has a rule that names the input");
            Func<string, string, bool, string, string> say = (need, given, own, problem) =>
                rule == null ? "" : (string)rule.Invoke(null, new object[] { need, given, own, problem }) ?? "";
            const string points = "No points were given. Separate them with semicolons.";

            Check(say("toRoomAt", "", false, points) == "'toRoomAt' was given empty: " + points,
                  "an empty list says which input, and keeps the advice word for word");
            Check(say("toRoomAt", "  ", false, points).StartsWith("'toRoomAt' was given empty: ", StringComparison.Ordinal),
                  "and so does one of blanks only");
            Check(say("count", "", false, "\"\" is not a whole number.") == "'count' was given empty: \"\" is not a whole number.",
                  "an empty number the same");
            Check(say("points", "1,2", false, "\"1,2\" is not a point.") == "'points': \"1,2\" is not a point.",
                  "a value that is typed and wrong is named, and never called empty");
            Check(say("points", ";", false, points) == "'points': " + points,
                  "separators alone are not called empty either");
            Check(say("host", "x", false, "'host' means one particular element.") == "'host' means one particular element.",
                  "a refusal that names its input already is left as it is");
            Check(say("which", "", true, points).IndexOf("given empty", StringComparison.Ordinal) < 0
                  && say("which", "", true, points).StartsWith("'which' was left out", StringComparison.Ordinal),
                  "the card's own default is never called something the caller gave");
        }

        /// <summary>
        /// ROW 5b-2612, 2026-12-28: a door picked inside a link was answered
        /// "Nothing is selected in Revit" while the modeller sees it highlighted.
        /// By reflection, as SetupMadeTypes: on the code before the row both
        /// rules are missing and these fail as checks. That the binder asks
        /// Revit and them is test_binding_note.py's to read.
        /// </summary>
        private static void PickedInsideALink()
        {
            Console.WriteLine();
            Console.WriteLine("What is picked inside a link is said to be there (5b-2612)");

            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var words = typeof(HeronBindingNote).GetMethod("NothingToTake", Rule);
            Check(words != null, "the binder has words for a selection that gave no element of this model");
            Func<IDictionary<string, int>, bool, string> say = (links, unasked) =>
                words == null ? "" : (string)words.Invoke(null, new object[] { links, unasked }) ?? "";
            const string old = "Nothing is selected in Revit, and no earlier fragment in this "
                             + "session left a value of that name.";
            var none = new Dictionary<string, int>();

            Check(say(none, false) == old, "nothing selected at all: the old words, letter for letter");
            Check(say(null, false) == old, "and with nothing to go by the same");

            var door = say(new Dictionary<string, int> { { "Architecture", 1 } }, false);
            Check(door.IndexOf("Nothing is selected", StringComparison.Ordinal) < 0
                  && door.IndexOf("inside a linked model", StringComparison.Ordinal) >= 0
                  && door.IndexOf("1 element in 'Architecture'", StringComparison.Ordinal) >= 0,
                  "one linked door: never 'Nothing is selected', and how many in which model - got \"" + door + "\"");
            Check(door.IndexOf("only what is in this model itself", StringComparison.Ordinal) >= 0
                  && door.IndexOf("SELECT_FROM_LINK", StringComparison.Ordinal) >= 0
                  && door.IndexOf("COPY_FROM_LINK", StringComparison.Ordinal) >= 0
                  && door.IndexOf("with that model open", StringComparison.Ordinal) >= 0,
                  "and what the tool takes, with the three things that can be done");

            var two = new Dictionary<string, int> { { "Structure", 3 }, { "Architecture", 1 } };
            Check(say(two, false).IndexOf("1 element in 'Architecture', 3 elements in 'Structure'",
                                          StringComparison.Ordinal) >= 0,
                  "two links: each with its own count, by name");

            var unknown = say(none, true);
            Check(unknown.IndexOf("Nothing is selected", StringComparison.Ordinal) < 0
                  && unknown.IndexOf("cannot tell", StringComparison.Ordinal) >= 0
                  && unknown.IndexOf("If you picked something inside a link", StringComparison.Ordinal) >= 0,
                  "Revit cannot be asked: nothing is claimed about the links - got \"" + unknown + "\"");

            var note = typeof(HeronBindingNote).GetMethod("LinkedLeftOut", Rule);
            Check(note != null, "the binder has a line for the linked part of a mixed selection");
            Func<IDictionary<string, int>, string> left = links =>
                note == null ? "" : (string)note.Invoke(null, new object[] { "elements", links });
            Check((left(two) ?? "").StartsWith("elements - left out of the selection", StringComparison.Ordinal)
                  && (left(two) ?? "").IndexOf("3 elements in 'Structure'", StringComparison.Ordinal) >= 0,
                  "own and linked together: the linked ones are said to be left out");
            Check(left(none) == null && left(null) == null, "and with none linked the note has no such line");

            // ROW 5b-2613: the word `selected`, and a move.
            Func<string, object[], string> ask = (name, given) =>
            {
                var rule = typeof(HeronBindingNote).GetMethod(name, Rule);
                return rule == null ? "no such rule" : (string)rule.Invoke(null, given);
            };
            var one = new Dictionary<string, int> { { "Architecture", 1 } };
            var word = ask("WordForLinked", new object[] { " selected", one, false }) ?? "";
            Check(word.StartsWith("\"selected\" means", StringComparison.Ordinal)
                  && word.Contains("1 element in 'Architecture'") && word.Contains("SELECT_FROM_LINK"),
                  "`selected` with a linked door picked says where it is, and what can be done - got \"" + word + "\"");
            Check(ask("WordForLinked", new object[] { "selected", none, false }) == null
                  && ask("WordForLinked", new object[] { "selected", null, false }) == null,
                  "with nothing picked anywhere the old words stand");
            Check((ask("WordForLinked", new object[] { "selected", none, true }) ?? "").Contains("cannot tell"),
                  "and where Revit cannot say, nothing is claimed about the links");
            var move = ask("MoveOfLinked", new object[] { two, "Ducts", "Project1" }) ?? "";
            Check(move.Contains("1 element in 'Architecture', 3 elements in 'Structure'")
                  && move.Contains("Select the Ducts") && move.EndsWith("Nothing was changed.", StringComparison.Ordinal),
                  "a move of linked things names each link and what to select - got \"" + move + "\"");
            Check(ask("MoveOfLinked", new object[] { none, "Ducts", "Project1" }) == null
                  && ask("MoveOfLinked", new object[] { null, "Ducts", "Project1" }) == null,
                  "and with nothing picked in one, the active view is taken as before");
        }

        /// <summary>
        /// ROW 5b-2165, 2026-12-04: a setup step that LOADS a family leaves the
        /// family as `created`, and since 5b-2025 that outranked the selection -
        /// ten selected ducts lost to one loaded damper family, POSITIVE EMPTY.
        /// The selection keeps its place when the setup made only families or
        /// types, and the note says so. By reflection, as SetupFirst: on the
        /// code before the row was fixed both rules are missing and these fail
        /// as checks. That rule 2 asks them is test_setup_chain_reset.py's to read.
        /// </summary>
        private static void SetupMadeTypes()
        {
            Console.WriteLine();
            Console.WriteLine("A family or type a setup loaded does not outrank the selection (5b-2165)");

            const BindingFlags Rule = BindingFlags.NonPublic | BindingFlags.Static;
            var only = typeof(HeronBindingNote).GetMethod("SetupMadeOnlyTypes", Rule);
            Check(only != null, "the binder has a rule for a setup that made only families or types");
            Func<int, int, bool?> types = (made, typed) =>
                only == null ? (bool?)null : (bool)only.Invoke(null, new object[] { made, typed });

            Check(types(1, 1) == true,
                  "one loaded family is only a type - the selection keeps its place (5b-2165)");
            Check(types(3, 3) == true, "and so are three duplicated types");
            Check(types(1, 0) == false,
                  "one text note a setup placed still comes before the selection (5b-2025)");
            Check(types(4, 1) == false,
                  "a type beside placed elements does not hand the run to the selection");
            Check(types(0, 0) == false,
                  "and a `created` that names nothing here changes nothing - rule 3 refuses it as before");

            var note = typeof(HeronBindingNote).GetMethod("SelectionOverTypes", Rule);
            Check(note != null, "the binder has words for why the selection was kept");
            var said = note == null ? "" :
                (string)note.Invoke(null, new object[] { "elements", "load-family", 1 }) ?? "";
            Check(said.StartsWith("elements - the selection was used", StringComparison.Ordinal)
                  && said.IndexOf("load-family", StringComparison.Ordinal) >= 0
                  && said.IndexOf("1 family or type", StringComparison.Ordinal) >= 0
                  && said.IndexOf("5b-2165", StringComparison.Ordinal) >= 0,
                  "the note names the need, the step that loaded it and how many - got \"" + said + "\"");
            var many = note == null ? "" :
                (string)note.Invoke(null, new object[] { "elements", null, 2 }) ?? "";
            Check(many.IndexOf("'created' from the setup", StringComparison.Ordinal) >= 0
                  && many.IndexOf("2 families or types", StringComparison.Ordinal) >= 0,
                  "with no step recorded it says 'the setup', and counts in the plural - got \"" + many + "\"");
        }
    }
}
