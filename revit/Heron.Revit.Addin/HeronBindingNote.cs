// Heron-Agent:  none
// Heron-Step:   14
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System.Collections;
using System.Collections.Generic;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// How the binding note counts what a fragment was actually given.
    ///
    /// SPLIT OUT OF RevitFragment.cs SO IT CAN BE PROVED WITHOUT REVIT, the
    /// same move HeronStackGuard.cs and HeronActivityBanner.cs already make
    /// and for the reason Heron.StackGuard.TestHost's own project file gives:
    /// referencing the add-in would drag in RevitAPI.dll and make the one
    /// testable piece untestable on any machine without Revit. Nothing here
    /// touches an Autodesk type - it counts two collections - so it is linked
    /// BY SOURCE into a test host and there is exactly ONE copy of the rule.
    ///
    /// THE DEFECT IT EXISTS FOR IS FRAGMENT-ISSUES ROW 75. RevitFragment
    /// revives a carried value by walking each ElementId through
    /// doc.GetElement(id) on the HOST document, swallowing the miss and
    /// keeping what resolved. Zero survivors is handled honestly - the caller
    /// says "nothing usable survived". A PARTIAL revival was not: 1128 linked
    /// walls carried over, two ids happened to name real elements in the host
    /// document, and the note read "elements from select-from-link (2)",
    /// which is indistinguishable from a deliberate narrowing to two.
    /// </summary>
    internal static class HeronBindingNote
    {
        /// <summary>
        /// " (N)", or " (N of M)" when M were offered and N survived.
        ///
        /// IT REPORTS AND DOES NOT REFUSE. Elements recorded as another
        /// document's never reach it now - CarriedFromElsewhere refuses them
        /// first - so what it still names is a loss within one document, an
        /// element deleted between two fragments. Naming the loss is the half
        /// that cannot break a caller relying on today's behaviour.
        ///
        /// NO THRESHOLD, DELIBERATELY. "Refuse below some percentage" needs a
        /// floor, and R-60 says a floor is derived from a measurement or it is
        /// not set at all. Reporting both numbers needs neither.
        ///
        /// A non-collection answers "" exactly as before, so a scalar need
        /// gains no parenthesis it did not have.
        /// </summary>
        internal static string Size(object shaped, object before)
        {
            var list = shaped as ICollection;
            if (list == null) return "";

            var was = before as ICollection;
            if (was != null && was.Count != list.Count)
                return " (" + list.Count + " of " + was.Count + ")";

            return " (" + list.Count + ")";
        }

        /// <summary>
        /// What an ABSENT `source: request` need binds to, or null to refuse
        /// it as before.
        ///
        /// ONE CASE, AND IT IS D-59's. A switch a modeller did not mention is
        /// a switch left OFF - "include the links" not said means host only,
        /// which is what D-59 decided and what every proof of the fragments
        /// that take it measured. Until this existed the binder refused every
        /// request need that arrived without a value (FRAGMENT-ISSUES row
        /// 5b-227), so adding `includeLinks` to a fragment would have stopped
        /// it running for every caller who did not know the switch was there.
        ///
        /// A SECOND CASE SINCE 2026-10-22: A `View` DECLARED `optional: true`
        /// BINDS NULL (FRAGMENT-ISSUES row 5b-1320). SELECT_BY_CATEGORIES said
        /// "Null means the whole model" of its view and could not be asked
        /// for the whole model: left out, the need was refused as the
        /// caller's to supply, and nothing could hand the code the null it
        /// read. A view has no empty form but null, and every card that
        /// marks one optional reads null as the whole model - so null is not
        /// an invented value here, it is the one the card declared. Row
        /// 5b-227 had left this case open; CREATE_LINE's optional view, the
        /// case it named, binds null through this too.
        ///
        /// A THIRD CASE SINCE 2026-11-01: AN `IList<View>` DECLARED
        /// `optional: true` BINDS AN EMPTY LIST. PLACE_VIEW_ON_SHEET took in
        /// PLACE_VIEWS_ON_SHEET, whose views were HANDED ON as `elements` -
        /// FIND_UNPLACED_VIEWS' answer - and the keeper names them in `views`.
        /// It reads `elements` only when `views` names none, and could not be
        /// asked that way: an absent view list was refused as the caller's to
        /// supply. An empty list is the one value a list has for "none named",
        /// and the card that marks it optional is the one that says what it
        /// does then - so it is not invented here either. Only that spelling,
        /// and only when the card marks it; no card marked one before.
        ///
        /// A FOURTH CASE SINCE 2026-11-01: AN `Element` OR AN `MEPSystemType`
        /// DECLARED `optional: true` BINDS NULL. Three merges needed one tool
        /// to do two jobs, one of which has no such value: TRACE_CONNECTIVITY
        /// took in FIND_SYSTEM_ISLANDS, which partitions the whole set and has
        /// no `start`; ALIGN_ELEMENTS took in ALIGN_MEP_ELEVATION, whose typed
        /// height has no `reference`; CREATE_MEP_RUNS took in cable tray and
        /// conduit, and CREATE_MEP_SYSTEM electrical circuits, neither of which
        /// has a duct or piping system type. An element and a resolved type
        /// have no empty form but null, and the card that marks one optional
        /// is the one that says what null does - so it is not invented here
        /// either. Only those two spellings, and only when the card marks it;
        /// no card marked one before.
        /// AND A FIFTH, THE SAME DAY: AN `Element` DECLARED `optional:
        /// true` BINDS NULL, AND AN `IList<XYZ>` SO DECLARED BINDS AN EMPTY
        /// LIST. CREATE_OPENING took in CREATE_FAMILY_HOST_OPENING, whose
        /// opening goes in a family template's OWN wall or ceiling - found by
        /// the fragment, never named - drawn by a `shape` in millimetres. The
        /// keeper's `host` and `boundary` are a project's, and left out there
        /// they were refused as the caller's to supply, so the family half
        /// could not be asked at all. Null is an element's one value for "none
        /// named" and an empty list a list's, and the card that marks them
        /// optional reads them so: in a project it refuses them by name ("No
        /// host was given", "at least three boundary points") exactly as
        /// before. Only those spellings, and only when the card marks them; no
        /// card marked one before.
        ///
        /// NOTHING ELSE. A name or a number has no value that means "not
        /// asked", and inventing one is how a job runs against the wrong
        /// thing and reports success - so those still refuse, and so does a
        /// bool, a View, a view list, an element or a point list nobody marked optional. Row 5b-227's two string
        /// cards are refused exactly as they were. A card that NAMES what
        /// leaving a value out means is DeclaredAbsent's, asked first (row
        /// 5b-488).
        ///
        /// Returns the C# literal to bind, which the caller writes into the
        /// generated prologue. Nothing here touches an Autodesk type, so it is
        /// proved without Revit in Heron.BindingNote.TestHost.
        /// </summary>
        internal static string AbsentValue(string type, string optional)
        {
            if (!string.Equals((optional ?? "").Trim(), "true", System.StringComparison.OrdinalIgnoreCase))
                return null;

            var wanted = (type ?? "").Trim();
            if (wanted == "bool") return "false";
            if (wanted == "View") return "null";
            if (wanted == "IList<View>") return "new List<View>()";
            if (wanted == "Element") return "null";
            if (wanted == "MEPSystemType") return "null";
            // 2026-12-03: A CURTAIN WALL TYPE OR A CURTAIN SYSTEM TYPE MARKED
            // OPTIONAL BINDS NULL - REPORT_CURTAIN_WALL_TYPE version 3 reads
            // one of the two, and the other is left out (WN-67). A resolved
            // type's one value for "none named" is null, and the card that
            // marks it optional is the one that says what null does. Only
            // these two spellings, and only when the card marks them.
            if (wanted == "WallType") return "null";
            if (wanted == "CurtainSystemType") return "null";
            // 2026-12-22: A LEVEL MARKED OPTIONAL BINDS NULL - SET_VIEW_UNDERLAY
            // reads both its levels null as "clear the underlay", and "turn the
            // underlay off" could not be asked while the binder refused them.
            // Only this spelling, and only when the card marks it.
            if (wanted == "Level") return "null";
            // 2026-11-01: CREATE_OPENING's family half (see above).
            if (wanted == "IList<XYZ>") return "new List<XYZ>()";
            return null;
        }

        /// <summary>
        /// Is a value the caller GAVE to be read as one they left out?
        ///
        /// A VALUE LEFT EMPTY IS A VALUE LEFT OUT, when the card says it may
        /// be (FRAGMENT-ISSUES row 5b-1320). `inViewOnly=` with nothing after
        /// it reached OneView as a view named "" and was refused "No view
        /// called """ - the one answer the modeller could not have meant.
        /// True for an empty or blank text on a need marked `optional: true`;
        /// the binder then treats it exactly as absent - DeclaredAbsent, then
        /// AbsentValue - and where neither has a value for it, converts the
        /// empty text as it always did. False for a need the card does not
        /// mark optional: its empty text converts as before, and the type's
        /// own rule refuses it, because the card never said the value may be
        /// left out. A text that is not blank is never read as absent.
        /// </summary>
        internal static bool EmptyMeansAbsent(string given, string optional)
        {
            if (!string.Equals((optional ?? "").Trim(), "true", System.StringComparison.OrdinalIgnoreCase))
                return false;

            return (given ?? "").Trim().Length == 0;
        }

        /// <summary>
        /// The text an ABSENT `source: request` need is read as when its card
        /// SAYS what leaving it out means, or null when the card says nothing
        /// and AbsentValue decides, as before.
        ///
        /// THE CARD'S OWN WORD, NEVER THE BINDER'S. AbsentValue refuses an
        /// absent name or number because no value means "not asked" - and
        /// inventing one is how a job runs against the wrong thing. A card can
        /// know better for its own input: REPORT_FAMILY_FORMS' `which` left
        /// out means every form, the answer "all" gives (FRAGMENT-ISSUES row
        /// 5b-488; every call of a fixed-family build typed which=all). So a
        /// need marked `optional: true` that also carries `absent: <text>` is
        /// read as if the caller had typed that text - through the same
        /// conversion and the same refusals as a value given. Without
        /// `absent:` nothing changes, so row 5b-227's three cards are refused
        /// exactly as they were.
        ///
        /// Both keys or neither: `absent:` on a need not marked optional is
        /// ignored, because the card has not said the value may be left out.
        /// The text is as written on the card, unquoted.
        ///
        /// AN EMPTY `absent: ""` IS EMPTY TEXT, NOT "NOTHING SAID" (FRAGMENT-
        /// ISSUES row 5b-1841, the owner's answer A on 2026-11-20). Seven
        /// cards write `absent: ""` beside words saying what left out means -
        /// REPORT_PATHS_OF_TRAVEL's `room`, "left out, every path in the plan"
        /// - and until then an empty text here returned null, so the need fell
        /// to AbsentValue, which binds no string, and the value the card said
        /// could be left out was refused as the caller's to supply. Now the
        /// card's empty text is bound, as if the caller had typed "". Only a
        /// card with NO `absent:` (null here) still leaves it to AbsentValue.
        /// heron_fragment.need_absent_text answers the same.
        /// </summary>
        internal static string DeclaredAbsent(string optional, string absent)
        {
            if (!string.Equals((optional ?? "").Trim(), "true", System.StringComparison.OrdinalIgnoreCase))
                return null;

            return absent == null ? null : absent.Trim();
        }

        /// <summary>
        /// Is this the CARD saying a number was not given - `absent: NaN` on a
        /// double?
        ///
        /// A TYPED NaN IS REFUSED AND A CARD'S IS NOT (2026-12-22). A NaN
        /// arriving from a caller is a calculation that did not work out, and
        /// every comparison with it is false, so the binder refuses it. A card
        /// that writes `absent: NaN` means "nobody said", and its C# asks
        /// double.IsNaN to know. Commit c4eb67e4c read the card's word through
        /// the caller's refusal, and CREATE_FLOOR, ALIGN_ELEMENTS and four more
        /// could not run with the value left out.
        ///
        /// `declared` is what DeclaredAbsent answered, so it is null for every
        /// value a caller typed: "NaN" typed is still refused. Only a double,
        /// and only that spelling - an infinity on a card is refused as before.
        /// </summary>
        internal static bool CardSaysNotGiven(string type, string declared)
        {
            var wanted = (type ?? "").Trim();
            return (wanted == "double" || wanted == "Double") && declared == "NaN";
        }

        /// <summary>
        /// The one generated line a need is bound by. `absent` is the literal
        /// for a need that was left out, from AbsentValue or EmptyWhenAbsent, or
        /// null when it cannot be.
        ///
        /// THE SAME LINE GIVEN OR NOT, because a compiled tool is kept by its
        /// whole text (row 5b-1110). An optional need used to be bound by its
        /// value when it was given and by the literal when it was not, so one
        /// tool asked both ways was compiled twice - a third of a second to two
        /// seconds of Revit's time for the same code. The caller takes the name
        /// out of `__heron` when nothing was given.
        /// </summary>
        internal static string Line(string type, string name, string absent)
        {
            var given = "(" + type + ")__heron[\"" + name + "\"]";
            return type + " " + name + " = "
                 + (absent == null ? given
                                   : "__heron.ContainsKey(\"" + name + "\") ? " + given + " : " + absent)
                 + ";\n";
        }

        /// <summary>
        /// What an element list the MODEL would fill binds to when nothing
        /// fills it - no chain, no selection, no creator's output - or null
        /// to refuse it as needs_unbound, as before.
        ///
        /// ONE CASE: A READ OF THE WHOLE PROJECT THAT CAN ALSO BE POINTED AT A
        /// SELECTION. REPORT_LOCATION version 4 answers "where is this
        /// project" - the site, True North - and, for whatever is selected,
        /// where each element is. Asked with nothing selected it was refused
        /// before it ran, "elements was never supplied", which is right for a
        /// tool whose whole answer is about the elements and wrong for one
        /// whose answer is the project. The owner chose, on 2026-10-06, to
        /// widen that tool rather than add a second reader of the site.
        ///
        /// ONLY AN ELEMENT LIST THE CARD MARKS `optional: true`, and only
        /// once the chain, the selection and a creator's output have all been
        /// asked - so it never wins over a real value. Every other unfilled
        /// need still refuses: a fragment that had not said "nothing is a
        /// fine answer" would report 0 results, which reads as "there was
        /// nothing to find" rather than "nobody was asked". A list of
        /// ElementId is not an element list here, as in IsElementList.
        ///
        /// A SECOND CASE SINCE 2026-11-01: A LIST OF CURVES THE CARD MARKS
        /// `optional: true` BINDS EMPTY. SET_VIEW_CROP took in
        /// SET_VIEW_CROP_TO_SHAPE, whose `boundary` loop is handed on from
        /// READ_ROOM_GEOMETRY - a shaped crop when a loop is handed on, the
        /// rectangle round the elements when none is. Left unfilled, the need
        /// was refused, so the rectangle could no longer be asked for at all.
        /// An empty list is the one value a list has for "none handed on", and
        /// the card that marks it optional says what it does then. Only those
        /// spellings, only when marked, and only after the chain was asked.
        ///
        /// Returns the C# expression to bind, which the caller writes into the
        /// generated prologue. Nothing here touches an Autodesk type, so it is
        /// proved without Revit in Heron.BindingNote.TestHost.
        /// </summary>
        internal static string EmptyWhenAbsent(string type, string optional)
        {
            if (!string.Equals((optional ?? "").Trim(), "true", System.StringComparison.OrdinalIgnoreCase))
                return null;

            var shape = (type ?? "").Replace(" ", "");
            // ONE MORE CASE, 2026-11-01: A QUANTITY PER ELEMENT THE CARD MARKS
            // OPTIONAL BINDS NULL. GROUP_AND_COUNT version 2 (SUM_BY_GROUP merged
            // in) counts when no measuring fragment handed `quantities` on and
            // totals when one did - and tells "nobody handed any on" (null) from
            // "handed on empty" (every element missing a quantity). An empty
            // dictionary here would erase exactly that difference, so it is null.
            if (shape == "IDictionary<ElementId,double>") return "null";
            if (shape.IndexOf("ElementId", System.StringComparison.Ordinal) >= 0) return null;
            switch (shape)
            {
                case "IList<Element>":
                case "List<Element>":
                case "ICollection<Element>":
                case "IEnumerable<Element>":
                    return "new List<Element>()";
                case "IList<Curve>":
                case "List<Curve>":
                case "ICollection<Curve>":
                case "IEnumerable<Curve>":
                    return "new List<Curve>()";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Whether TEXT names a family type as "Family: Type".
        ///
        /// FRAGMENT-ISSUES ROW 5b-292: SELECT_TYPES prints a type as
        /// "M_Single-Flush : 0915 x 2134mm", with a space each side of the
        /// colon, and the binder matched only "Family: Type" exactly - so the
        /// name one tool handed out was refused six times by the next. Revit
        /// allows no colon in a family or type name, so the first colon is the
        /// divider and the spaces round it carry nothing: either spelling, or
        /// none, names the same type. Each half must still match exactly,
        /// capitals included.
        ///
        /// Nothing here touches an Autodesk type, so it is proved without
        /// Revit in Heron.BindingNote.TestHost.
        /// </summary>
        internal static bool TypeNameMatches(string family, string typeName, string text)
        {
            if (string.IsNullOrEmpty(family) || typeName == null || text == null) return false;
            var colon = text.IndexOf(':');
            if (colon < 0) return false;
            return string.Equals(text.Substring(0, colon).Trim(), family, System.StringComparison.Ordinal)
                && string.Equals(text.Substring(colon + 1).Trim(), typeName, System.StringComparison.Ordinal);
        }

        /// <summary>
        /// What the chain writes down about where one carried element came
        /// from: its document's name when that is NOT the document the
        /// fragment ran against, or null when it is.
        ///
        /// FRAGMENT-ISSUES ROW 75. An element is carried to the next fragment
        /// as its id, and an id means something only inside its own document.
        /// `select-from-link` hands back elements that live in a LINK, and
        /// their ids were looked up in the HOST: on Snowdon-scratch 2 of 1128
        /// linked wall ids happened to name real host elements, and those two
        /// were bound in place of the linked walls. So the carry now records,
        /// element by element, whether it is the target's own. Whether two
        /// documents are one is Revit's question and the add-in asks it; this
        /// says what is written down.
        ///
        /// A DOCUMENT WITH NO READABLE NAME IS STILL RECORDED, never dropped.
        /// Dropping it would turn "came from somewhere else" back into "came
        /// from here", which is the bind this exists to stop.
        /// </summary>
        internal static string OtherDocument(bool sameDocument, string title)
        {
            if (sameDocument) return null;
            var name = (title ?? "").Trim();
            return name.Length == 0 ? UnnamedDocument : name;
        }

        /// <summary>What a carried element's document is called when Revit gave it no name.</summary>
        internal const string UnnamedDocument = "a model whose name could not be read";

        /// <summary>
        /// What the chain writes down about a carried list of IDS whose ids
        /// name an element in the model they were left in AND do not - or
        /// null to record nothing, as before.
        ///
        /// FRAGMENT-ISSUES ROW 75, PART (2), 2026-11-21. A list a fragment
        /// leaves as ElementIds, not Elements, carries no document, so
        /// OtherDocument cannot be asked of it. What can be asked, when the
        /// chain keeps it, is how many of its ids name an element in `target`
        /// - the model the step ran in. A list of one model's ids names
        /// everything there or, if they are all gone, nothing; some of each
        /// is a list holding another model's ids beside this one's, or ids
        /// Revit happened to give an unrelated element here too. That is the
        /// 2-of-1128 bind, and it is refused whole, as a linked element list
        /// is.
        ///
        /// ONLY THE MIXED LIST. All naming something here binds as before. All
        /// naming nothing binds nothing wrong: an element-list need finds none
        /// ("nothing usable survived") and an id-list need is handed numbers
        /// that name nothing here. An id that names no element by design - a
        /// built-in category, InvalidElementId - is never counted by the
        /// caller. A list of ONE linked id that collides is not seen at all:
        /// a number alone cannot say whose it is.
        ///
        /// NO QUOTE IN THE WORDS: CarriedFromElsewhere tells this record from a
        /// model's name by its first words, and quotes neither.
        /// </summary>
        internal static string IdsFromElsewhere(int namedHere, int namedNothing)
        {
            if (namedHere <= 0 || namedNothing <= 0) return null;
            return MixedIds + namedNothing + " of " + (namedHere + namedNothing)
                 + " named no element in the model they were left in";
        }

        /// <summary>How IdsFromElsewhere's record begins, so the binder can tell it from a model's name.</summary>
        internal const string MixedIds = "ids from more than one model: ";

        /// <summary>
        /// The refusal for a need the chain would fill with elements recorded
        /// as ANOTHER document's, or null to bind it as before.
        ///
        /// ROW 75's SMALLEST HONEST STOP, NOT ITS WHOLE REPAIR. The repair the
        /// row asks for is a carried value that can be read in the document it
        /// came from, and nothing here can carry a link or hand one to a
        /// fragment. What this does instead is refuse: a need whose carried
        /// elements came from somewhere else is not bound at all, rather than
        /// revived by id against the host - where the safe outcome ("nothing
        /// usable survived") and the dangerous one (two unrelated host walls,
        /// bound and reported like a narrowing) differed only by whether an id
        /// number happened to be in use twice.
        ///
        /// THE WHOLE NEED, EVEN WHEN ONLY SOME OF ITS ELEMENTS ARE FOREIGN.
        /// Binding the host's share and dropping the rest is the partial
        /// revival this row is about, moved one step along.
        ///
        /// WHATEVER THE NEED'S TYPE. A list of ids is handed over as it was
        /// carried rather than revived, and the fragment that reads it looks
        /// the numbers up in its own document all the same.
        ///
        /// Names are sorted, so two identical carries refuse identically.
        /// Nothing here touches an Autodesk type, so it is proved without
        /// Revit in Heron.BindingNote.TestHost.
        /// </summary>
        internal static string CarriedFromElsewhere(string need, string type, string origin,
                                                    ICollection<string> documents, string target)
        {
            if (documents == null || documents.Count == 0) return null;

            // A MIXED ID LIST (row 75 (2)) is recorded in words, not as a
            // model's name: it cannot say whose its ids are.
            var names = new List<string>();
            var mixed = new List<string>();
            foreach (var document in documents)
            {
                if (document != null && document.StartsWith(MixedIds, System.StringComparison.Ordinal))
                {
                    if (!mixed.Contains(document)) mixed.Add(document);
                    continue;
                }
                var name = string.IsNullOrEmpty(document) ? UnnamedDocument : document;
                if (!names.Contains(name)) names.Add(name);
            }
            names.Sort(System.StringComparer.Ordinal);
            mixed.Sort(System.StringComparer.Ordinal);

            var here = string.IsNullOrEmpty(target) ? "the model being read" : "'" + target + "'";
            var filled = "Cannot run: '" + need + "' (" + type + ") would be filled "
                       + (string.IsNullOrEmpty(origin) ? "from the chain" : origin);

            if (names.Count == 0)
            {
                var counted = new List<string>();
                foreach (var one in mixed) counted.Add(one.Substring(MixedIds.Length));
                return filled + ", and that list holds ids from more than one model: "
                     + string.Join("; ", counted.ToArray()) + ", " + here + ", which this "
                     + "fragment reads. An id means something only inside its own model, so "
                     + "the ones that do name an element in " + here + " may be unrelated "
                     + "elements that happen to share the number - the list most likely holds a "
                     + "linked model's ids, or ids of elements that step deleted. NOTHING WAS "
                     + "BOUND and no fragment ran. Read what is needed in the step that found "
                     + "them; handing a linked model's ids on to another step is not built yet.";
            }

            var said = filled
                 + ", and those elements belong to '" + string.Join("', '", names.ToArray()) + "'"
                 + ", not to " + here + ", which this fragment reads - a linked model, most "
                 + "likely. They are carried as element ids, and an id means something only "
                 + "inside its own model: looked up in " + here + " it finds nothing, or an "
                 + "unrelated element that happens to share the number. NOTHING WAS BOUND and "
                 + "no fragment ran. Read what is needed off the linked elements in the step "
                 + "that found them; handing them on to another step is not built yet.";
            foreach (var one in mixed)
                said += " Beside them it carried " + one + ".";
            return said;
        }

        /// <summary>The contract word a need carries to take a linked model's elements (Q-111).</summary>
        internal const string LinkedWord = "linked";

        /// <summary>The value of LinkedWord on the element-list need that reads them.</summary>
        internal const string LinkedRead = "read";

        /// <summary>The value of LinkedWord on a Transform need the link's placement fills.</summary>
        internal const string LinkedPlacement = "placement";

        /// <summary>
        /// Whether a need may be filled with elements the chain recorded as a
        /// LINKED model's - OPEN-QUESTIONS Q-111, answered (a) by the owner
        /// 2026-12-03: only a reading tool whose card says so.
        ///
        /// ALL THREE, OR THE OLD REFUSAL. The need says `linked: read`; the run
        /// is on the read path, so nothing it is handed can be changed; and the
        /// need is a list of elements, which is the one shape the binder looks
        /// up in the link's own model. A card that says nothing - every card
        /// but the ones that opted in - keeps CarriedFromElsewhere's refusal
        /// word for word. heron_fragment.linked_problems refuses the word on
        /// a card that is not READ, so the run's path is a second lock, not the
        /// only one.
        /// </summary>
        internal static bool TakesLinked(string word, bool reading, bool elementList)
        {
            return reading && elementList && word != null
                && string.Equals(word.Trim(), LinkedRead, System.StringComparison.Ordinal);
        }

        /// <summary>
        /// The refusal for a carried need recorded as another model's, or null
        /// when it may be read in that model (Q-111).
        ///
        /// A NEED THAT DID NOT OPT IN IS REFUSED EXACTLY AS BEFORE -
        /// CarriedFromElsewhere, unchanged. One that did is refused in words of
        /// its own when the link could not be opened (`unusable` says why: the
        /// model was placed twice and nothing said which, the link is not
        /// loaded now, it holds another model now). Null - bind from the link -
        /// only when it opted in and nothing stood in the way.
        /// </summary>
        internal static string LinkedRefusal(string need, string type, string origin,
                                             ICollection<string> documents, string target,
                                             bool optsIn, string unusable)
        {
            if (!optsIn) return CarriedFromElsewhere(need, type, origin, documents, target);
            if (string.IsNullOrEmpty(unusable)) return null;

            var names = new List<string>();
            if (documents != null)
                foreach (var document in documents)
                {
                    var name = string.IsNullOrEmpty(document) ? UnnamedDocument : document;
                    if (!names.Contains(name)) names.Add(name);
                }
            names.Sort(System.StringComparer.Ordinal);

            return "Cannot run: '" + need + "' (" + type + ") would be filled "
                 + (string.IsNullOrEmpty(origin) ? "from the chain" : origin)
                 + " with elements of '" + string.Join("', '", names.ToArray()) + "'. This "
                 + "fragment can read a linked model's elements, but " + unusable + ". "
                 + "NOTHING WAS BOUND and no fragment ran.";
        }

        /// <summary>
        /// Why a list of one linked model's elements has no placement to be
        /// read through, or null when exactly one placement was found.
        ///
        /// ONE FILE PLACED TWICE IS ONE MODEL AND TWO PLACEMENTS, and an
        /// element of it does not say which (Q-111). A placement whose total
        /// transform matches the one the producing step handed on
        /// (`linkTransform` from select-from-link) names it; anything else is
        /// refused rather than guessed. `matching` is how many of the
        /// `placed` placements matched that transform, or -1 when the step
        /// handed on none, or more than one.
        /// </summary>
        internal static string NoPlacement(int placed, int matching)
        {
            if (placed == 1) return null;
            if (placed <= 0)
                return "this model holds no loaded link of that file - it may be a link "
                     + "nested inside another link, which is not read this way";
            if (matching == 1) return null;
            return "that file is linked here " + placed + " times and the step that found "
                 + "them did not say which placement" + (matching > 1
                     ? " (more than one sits at the same place)" : "")
                 + " - read them in the step that found them, or name one placement there";
        }

        /// <summary>
        /// How a run was TAKEN BACK, in the words the chain keeps beside what
        /// it left - or null when what it left stands in the model.
        ///
        /// OPEN-QUESTIONS Q-89, decided 2026-11-15 on the owner's delegation:
        /// as built - every run replaces what is carried - and Heron also
        /// refuses any attempt to use what a run that was taken back left.
        /// Elements Revit no longer has can never be handed on to a real change.
        ///
        ///   a read                    null - it opens nothing to take back
        ///   a change Revit kept       null
        ///   a keep Revit counted      null - D-160 rolls it back so no empty
        ///     nothing in                undo entry is left, and the model holds
        ///                               exactly what the run reported
        ///   the modeller was asked    a Discard (D-126) - or Escape, or the box
        ///     and did not keep it       closed, which are the same answer
        ///   anything else             a run sent without `apply`: a dry run
        ///                               (D-155) or a proof's trial (D-55)
        ///
        /// Nothing here touches an Autodesk type, so it is proved without Revit
        /// in Heron.BindingNote.TestHost.
        /// </summary>
        internal static string TakenBack(bool writing, bool kept, bool asked, bool keptNothing)
        {
            if (!writing || kept || keptNothing) return null;
            return asked
                ? "a change the modeller did not keep in Revit (Discard)"
                : "a run sent without apply - a dry run or a proof's trial - and rolled back";
        }

        /// <summary>
        /// FRAGMENT-ISSUES ROW 5b-1743: how the chain reads once a new request
        /// finds it still marked as left inside a write's open group - the
        /// words TakenBack keeps for a run that stopped before its end, so
        /// Q-89's refusals hand none of it on. TAKENBACK already set is kept:
        /// it says how that run ended, and it is the more exact account. Not
        /// left inside an open group: TAKENBACK unchanged, null or not.
        ///
        /// An arrangement step commits inside the fragment's own group so the
        /// fragment after it can bind what it made. A run that throws, trips
        /// its clock, meets a dialog or a refusal later on returns with the
        /// group rolled back and never reaches the Remember that would say
        /// so - which is the case this names.
        /// </summary>
        internal static string StoppedPartWay(bool leftInsideOpenGroup, string takenBack)
        {
            if (!leftInsideOpenGroup || !string.IsNullOrEmpty(takenBack)) return takenBack;
            return "a run that stopped before its end, whose group Revit rolled back with "
                 + "everything its arrangement steps made";
        }

        /// <summary>
        /// The refusal for an expectation met by what a run that was taken
        /// back left (Q-89): what was taken back, and what to run instead.
        ///
        /// WHATEVER THE CALLER EXPECTS. When it names the run that was taken
        /// back, what it wants is of a change Revit no longer holds - the ids
        /// of anything that run made among it. When it names an earlier run,
        /// that run's values were replaced by the one taken back, as every run
        /// replaces them (the half of Q-89 kept as built), so it is run again.
        /// Both are said under this name rather than as a mismatch, because
        /// what to do next is the same: run something again, and keep it.
        /// </summary>
        internal static string CarriedFromTakenBack(string wanted, string by, string how,
                                                    string target)
        {
            var leftBy = string.IsNullOrEmpty(by) ? "(unknown)" : by;
            var again = string.Equals(wanted, by, System.StringComparison.OrdinalIgnoreCase)
                ? "Run '" + wanted + "' again and keep it - only when the modeller says "
                  + "to - then send this."
                : "Run '" + wanted + "' again, then send this.";

            return "This request expects values left by '" + wanted + "', and what is "
                 + "carried for this chat on '" + target + "' was left by '" + leftBy + "', "
                 + (string.IsNullOrEmpty(how) ? "a run that was taken back" : how) + ". "
                 + "What a run that was taken back left - the ids of anything it made among "
                 + "it - is of a change Revit no longer holds, and Heron never hands it on. "
                 + again + " NOTHING WAS BOUND and no fragment ran.";
        }

        /// <summary>
        /// The element ids a caller TYPED for `elementIds`, as text, or null
        /// when the text is not a list of ids - a name, the word `selected`,
        /// a blank - and the binder's other rules decide it as before.
        ///
        /// FRAGMENT-ISSUES ROW 5b-441. On 2026-10-12 (Revit 2020)
        /// PLACE_FAMILY_INSTANCES answered with the ids of three new units,
        /// and nothing would take them back: FILTER_ELEMENTS_BY_ID refused
        /// any number, so each unit was selected by drawing SELECT_IN_REGION
        /// round a spot only it stood in, just so ROTATE_ELEMENTS and
        /// MIRROR_ELEMENTS could act on one at a time.
        ///
        /// TEXT, NEVER A NUMBER. Nothing here parses an id, and the binder
        /// never builds an ElementId from one: `new ElementId(int)` became
        /// `long` at Revit 2024, and this add-in carries no version #if
        /// (D-05). Each typed id is compared, as text, with what Revit's own
        /// ElementId.ToString() prints - the same text Heron prints an id
        /// with, so an id copied out of an answer is matched exactly.
        ///
        /// DIGITS ONLY, '0' TO '9', and every part or none. A list mixing an
        /// id with a name is refused rather than half bound; an id typed
        /// twice is refused, because an element bound twice is turned or
        /// mirrored twice by whatever uses it.
        ///
        /// ROW 5b-2276: OR THE LONG UNIQUE ID. On 2026-12-17 (Revit 2024, a
        /// gate valve family) REPORT_FAMILY_FORMS printed each form by its
        /// unique id - "921d522a-...-00001944" - and FILTER_ELEMENTS_BY_ID
        /// refused it, digits only. A part shaped like Revit's unique id (a
        /// GUID, a hyphen, hex digits - see IsUniqueId) now counts as an id
        /// too, and one list may mix the two. It is kept as text as well, and
        /// looked up by Document.GetElement(string), which builds no id.
        ///
        /// Nothing here touches an Autodesk type, so it is proved without
        /// Revit in Heron.BindingNote.TestHost.
        /// </summary>
        internal static List<string> TypedIds(string text, out string problem)
        {
            problem = null;

            var parts = new List<string>();
            foreach (var piece in (text ?? "").Split(','))
            {
                var trimmed = piece.Trim();
                if (trimmed.Length > 0) parts.Add(trimmed);
            }
            if (parts.Count == 0) return null;

            var digits = 0;
            string other = null;
            foreach (var part in parts)
            {
                if (AllDigits(part) || IsUniqueId(part)) digits++;
                else if (other == null) other = part;
            }

            if (digits == 0) return null;

            if (other != null)
            {
                problem = "\"" + other + "\" is not an element id, and the rest of the list is. "
                        + "Type the ids as Revit shows them - digits only, comma separated - "
                        + "or as the long unique id a Heron answer prints "
                        + "(\"921d522a-...-00001944\"), with nothing else in the same list. "
                        + "NOTHING WAS BOUND.";
                return null;
            }

            var seen = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (var part in parts)
            {
                if (seen.Add(part)) continue;
                problem = part + " is typed more than once. An element bound twice is acted on "
                        + "twice by whatever uses it - turned twice, mirrored twice - so type "
                        + "each id once. NOTHING WAS BOUND.";
                return null;
            }

            return parts;
        }

        /// <summary>
        /// A `name=value; name=value` list split into its entries, in the
        /// order typed - or null, with the reason in PROBLEM.
        ///
        /// FRAGMENT-ISSUES ROW 5b-1994. Every IDictionary need the binder
        /// takes - SET_FAMILY_TYPE_VALUES' `values` above all - was split on
        /// EVERY semicolon, so a text value holding one could not be written as
        /// given. On 2026-11-23 (Revit 2020) a filter's efficiency, "... 70 %
        /// ASHRAE 52/76; design 81 % / 91 %", was refused with "design 81 % /
        /// 91 %" is not an entry, and the owner's text had to be rewritten with
        /// commas.
        ///
        /// A VALUE WRITTEN WHOLE IN DOUBLE QUOTES KEEPS ITS SEMICOLONS AND ITS
        /// SPACES - `Note="a; b"` is one entry, `prefix=" L1"` keeps its space,
        /// `""` is blank - and \" inside it is a quote. Only a value that
        /// BEGINS with a quote, after the equals sign and any spaces, is read
        /// this way: the rule revit_change's own lines already follow (rows
        /// 5b-215 and 5b-1475). A backslash before anything else is kept, so a
        /// path reads as typed.
        ///
        /// AN UNQUOTED LIST SPLITS EXACTLY AS BEFORE: every semicolon ends an
        /// entry, each is trimmed, an empty one is skipped, everything after
        /// the FIRST equals sign is the value, and a quote anywhere but at the
        /// start of a value is text - 12" duct.
        ///
        /// A QUOTE OPENED AND NEVER CLOSED IS REFUSED, and so is text after a
        /// closing quote. Either way where the value ends cannot be told, and a
        /// guess would write the rest of the list into one parameter.
        ///
        /// Nothing here touches an Autodesk type, so it is proved without
        /// Revit in Heron.BindingNote.TestHost. NEED and SHOWN only word the
        /// refusal: the need's name, and an example list.
        /// </summary>
        internal static List<KeyValuePair<string, string>> NamedEntries(
            string text, string need, string shown, out string problem)
        {
            problem = null;
            text = text ?? "";

            var entries = new List<KeyValuePair<string, string>>();
            var at = 0;
            while (at < text.Length)
            {
                var start = at;
                while (at < text.Length && text[at] != '=' && text[at] != ';') at++;

                var key = text.Substring(start, at - start).Trim();
                if (at >= text.Length || text[at] == ';' || key.Length == 0)
                {
                    // NO EQUALS SIGN, OR NOTHING NAMED IN FRONT OF IT - the piece
                    // up to the next semicolon, refused in the words it always was.
                    var end = text.IndexOf(';', at);
                    if (end < 0) end = text.Length;
                    var piece = text.Substring(start, end - start).Trim();
                    at = end + 1;
                    if (piece.Length == 0) continue;

                    problem = "\"" + piece + "\" is not an entry for '" + need + "'. Each one "
                            + "is a name, an equals sign and a value, and several are separated "
                            + "with semicolons - " + shown + ". A value that holds a semicolon "
                            + "goes in double quotes: Note=\"a; b\".";
                    return null;
                }

                at++;   // past the equals sign
                var first = at;
                while (first < text.Length && char.IsWhiteSpace(text[first])) first++;

                if (first < text.Length && text[first] == '"')
                {
                    var value = new System.Text.StringBuilder();
                    var close = -1;
                    for (var i = first + 1; i < text.Length; i++)
                    {
                        if (text[i] == '\\' && i + 1 < text.Length && text[i + 1] == '"')
                        {
                            value.Append('"');
                            i++;
                            continue;
                        }
                        if (text[i] == '"') { close = i; break; }
                        value.Append(text[i]);
                    }

                    if (close < 0)
                    {
                        problem = "'" + key + "' in '" + need + "' opens a double quote and never "
                                + "closes it, so where its value ends cannot be told and nothing "
                                + "was taken from the list. Close the quote - " + key
                                + "=\"text; with semicolons\" - and write a quote that belongs "
                                + "to the text as \\\".";
                        return null;
                    }

                    var next = close + 1;
                    while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
                    if (next < text.Length && text[next] != ';')
                    {
                        var rest = text.IndexOf(';', next);
                        if (rest < 0) rest = text.Length;
                        problem = "'" + key + "' in '" + need + "' has text after its closing "
                                + "quote - \"" + text.Substring(next, rest - next).Trim()
                                + "\". Put the whole value inside the quotes, and write a quote "
                                + "that belongs to the text as \\\": " + key + "=\"12\\\" duct\".";
                        return null;
                    }

                    entries.Add(new KeyValuePair<string, string>(key, value.ToString()));
                    at = next + 1;
                    continue;
                }

                var stop = text.IndexOf(';', at);
                if (stop < 0) stop = text.Length;
                entries.Add(new KeyValuePair<string, string>(
                    key, text.Substring(at, stop - at).Trim()));
                at = stop + 1;
            }

            return entries;
        }

        /// <summary>
        /// True when TEXT is shaped like a Revit element's unique id: a GUID
        /// written 8-4-4-4-12 in hex, then a hyphen and 1 to 16 hex digits (the
        /// element's own id, eight digits on every model seen; up to sixteen so
        /// a 64-bit id from Revit 2024 on is not turned away). Row 5b-2276.
        /// The shape only - whether it names an element is the model's answer.
        /// </summary>
        internal static bool IsUniqueId(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length < 38 || text.Length > 53) return false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                var hyphenHere = i == 8 || i == 13 || i == 18 || i == 23 || i == 36;
                if (hyphenHere) { if (c != '-') return false; continue; }
                var hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        /// <summary>
        /// Row 5b-2276: two typed ids - a number and a unique id - that name
        /// the SAME element. The text check in TypedIds cannot see it; the
        /// lookup can, and it is refused for the reason a number typed twice
        /// is: an element bound twice is acted on twice.
        /// </summary>
        internal static string TypedIdsSameElement(string first, string second)
        {
            return first + " and " + second + " name the same element. An element bound twice "
                 + "is acted on twice by whatever uses it, so type each element once. "
                 + "NOTHING WAS BOUND.";
        }

        /// <summary>Whether TEXT is one or more of the ten ASCII digits and nothing else.</summary>
        private static bool AllDigits(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (var c in text)
                if (c < '0' || c > '9') return false;
            return true;
        }

        /// <summary>
        /// The refusal when typed ids name no element in the model being read.
        ///
        /// EVERY ONE IS NAMED, AND NOTHING IS BOUND. Binding the ids that were
        /// found and dropping the rest would hand the next step a shorter list
        /// with no reason for it - the failure FILTER_ELEMENTS_BY_ID's own
        /// `missing` exists to prevent. Its `missing` cannot hold a typed id
        /// that names nothing, because that would mean building an ElementId
        /// from a number; so the refusal holds them instead.
        /// </summary>
        internal static string TypedIdsNotFound(IList<string> missing, int typed, string target)
        {
            if (missing == null || missing.Count == 0) return null;

            var here = string.IsNullOrEmpty(target) ? "the model being read" : "'" + target + "'";
            return missing.Count + " of the " + typed + " element id(s) typed name no element in " + here + ": "
                 + string.Join(", ", ToArray(missing)) + ". An id belongs to one model - "
                 + "it names nothing, or something else, in another one, a copy included - "
                 + "and it is gone once its element is deleted or the change that made it "
                 + "is undone. NOTHING WAS BOUND. Take the ids - the number or the long "
                 + "unique id - from the answer that gave them, for this model, or from "
                 + "Revit's Manage > IDs of Selection.";
        }

        /// <summary>
        /// The refusal when ids are typed for a run that CHANGES the model.
        ///
        /// A TYPED ID IS ONLY EVER MATCHED ON A READ, so what each one is -
        /// category, family, type - is in front of somebody before anything
        /// is changed with it. A digit typed wrong names a different element
        /// with nothing about it looking wrong; on a write that is a confident
        /// change to the wrong thing. No change declares `elementIds` today,
        /// so this is the rule for the next one that does.
        /// </summary>
        internal static string TypedIdsOnAWrite(string need)
        {
            return "'" + need + "' was typed as element ids, and this run CHANGES the model. "
                 + "Typed ids are matched only on a read, so what each one is - category, "
                 + "family, type - is seen before anything uses it. Run FILTER_ELEMENTS_BY_ID "
                 + "with these ids first, then this with expect_from=\"filter-elements-by-id "
                 + "where elementIds=<the same ids>\". NOTHING WAS BOUND.";
        }

        /// <summary>
        /// Who left one carried name - rows 5b-2056 and 5b-2025.
        ///
        /// THE NAME'S OWN PRODUCER, NOT THE CHAIN'S NEWEST. A chain keeps the
        /// names an earlier run left beside the ones a later run writes, and
        /// it held one `By` - the newest. So four Levels an earlier read left
        /// under `elements` read "elements from create-text-note (4)" once a
        /// setup step had run, and the binding note, which a proof is judged
        /// on, named the wrong source. `madeBy` is recorded per name when it
        /// is kept; a name with no record falls back to the chain's `By`, as
        /// before.
        /// </summary>
        internal static string LeftBy(IDictionary<string, string> madeBy, string name, string chainBy)
        {
            string by;
            if (madeBy != null && name != null && madeBy.TryGetValue(name, out by)
                && !string.IsNullOrEmpty(by))
                return by;
            return string.IsNullOrEmpty(chainBy) ? "the previous fragment" : chainBy;
        }

        /// <summary>
        /// Whether what THIS run's own setup made comes before the Revit
        /// selection - row 5b-2025.
        ///
        /// A creator leaves `created` and a consumer asks for `elements`, and
        /// that hand-over was asked AFTER the selection. So a selection left in
        /// Revit by an earlier job - 61 furniture pieces - was moved instead of
        /// the one note the setup had just made, and only the next phase, after
        /// the rollback cleared the selection, bound the note. A setup step is
        /// the arrangement a run is built on; what it made inside this run's
        /// own group is the case, and a selection from before it is not.
        ///
        /// ONLY INSIDE THE RUN WHOSE SETUP MADE IT: `openGroup` is the chain's
        /// mark that a setup step of the run in progress left what is there,
        /// and `createdBySetup` that `created` is one of those names. A
        /// `created` an earlier request left still comes after the selection,
        /// exactly as before.
        /// </summary>
        internal static bool CreatedBeforeSelection(bool openGroup, bool createdBySetup)
        {
            return openGroup && createdBySetup;
        }

        /// <summary>
        /// Whether what a setup step made is only families or types - row
        /// 5b-2165. MADE is how many elements its `created` names in the model,
        /// TYPESORFAMILIES how many of them are a family or a type.
        ///
        /// A setup that LOADS a family leaves the family as `created`, and
        /// since row 5b-2025 that came before the Revit selection - so a proof
        /// that selected ten ducts and loaded a damper handed the card the
        /// damper's family, and read POSITIVE EMPTY. A family or a type is not
        /// what a run is made on; when that is all the setup made, the
        /// selection keeps its place. Nothing made, or anything placed among
        /// it, and the rule of row 5b-2025 stands as it was.
        /// </summary>
        internal static bool SetupMadeOnlyTypes(int made, int typesOrFamilies)
        {
            return made > 0 && typesOrFamilies >= made;
        }

        /// <summary>
        /// The binding note's line when the selection was kept over a setup
        /// step's `created` because that held only families or types - row
        /// 5b-2165. Said beside "elements from the selection (N)", so a proof
        /// judged on the note sees why the setup's output was passed over.
        /// </summary>
        internal static string SelectionOverTypes(string need, string madeBy, int types)
        {
            return need + " - the selection was used, not 'created' from "
                 + (string.IsNullOrEmpty(madeBy) ? "the setup" : madeBy)
                 + ": it holds " + types + (types == 1 ? " family or type" : " families or types")
                 + ", not elements to run on (row 5b-2165)";
        }

        /// <summary>
        /// A value's refusal with the INPUT it is about in front - row 5b-2614.
        ///
        /// A tool that takes two lists of points was answered "No points were
        /// given" with its `points` typed in full: `toRoomAt` was the empty
        /// one, and nothing said so. Points, lines, numbers, colours,
        /// categories and names each word their own refusal, and most of them
        /// never knew which input they were reading, so the name is put in
        /// here, once, for every type. PROBLEM is kept word for word behind
        /// it, and one that already names the input in quotes is left alone.
        /// CARDSOWN is a value the card itself gave for one left out.
        /// </summary>
        internal static string WhichInput(string need, string given, bool cardsOwn, string problem)
        {
            if (string.IsNullOrEmpty(problem)) return problem;
            if (problem.IndexOf("'" + need + "'", System.StringComparison.Ordinal) >= 0) return problem;
            if (cardsOwn)
                return "'" + need + "' was left out, and this tool's own default for it cannot be used: " + problem;
            return "'" + need + "'" + ((given ?? "").Trim().Length == 0 ? " was given empty: " : ": ") + problem;
        }

        /// <summary>
        /// Why a list of elements was not filled when Revit's selection gave
        /// none of THIS model's elements - row 5b-2612.
        ///
        /// It said "Nothing is selected in Revit" of a door picked inside a
        /// link, which the modeller sees highlighted: Selection.GetElementIds
        /// leaves such a pick out. INLINKS is how many are picked in each
        /// linked model, by its name. COULDNOTASK is a model with links on a
        /// Revit that cannot say (2020 to 2022 have no Selection.GetReferences):
        /// the words then claim nothing about the links. Neither, and nothing
        /// is selected: the old words, letter for letter.
        /// </summary>
        internal static string NothingToTake(IDictionary<string, int> inLinks, bool couldNotAsk)
        {
            const string noEarlier = "no earlier fragment in this session left a value of that name.";
            const string whatToDo = LinkedWays;

            if (inLinks != null && inLinks.Count > 0)
            {
                return "What is selected in Revit is inside a linked model, not in this one: "
                     + InLinks(inLinks) + ". This tool takes from the selection only what is in this "
                     + "model itself, and " + noEarlier + " " + whatToDo;
            }

            if (couldNotAsk)
            {
                return "Revit gives Heron nothing selected in this model itself, and cannot tell it "
                     + "whether something inside a linked model is, and " + noEarlier
                     + " If you picked something inside a link: " + whatToDo;
            }

            return "Nothing is selected in Revit, and " + noEarlier;
        }

        /// <summary>
        /// The binding note's line for what the selection holds inside linked
        /// models, beside what NEED was given from it - or was not, for a card
        /// that runs without one (row 5b-2612). Null when it holds none.
        /// </summary>
        internal static string LinkedLeftOut(string need, IDictionary<string, int> inLinks)
        {
            if (inLinks == null || inLinks.Count == 0) return null;
            return need + " - left out of the selection, as inside a linked model and not in this one: "
                 + InLinks(inLinks);
        }

        /// <summary>What can be done about something picked inside a link.</summary>
        private const string LinkedWays = "SELECT_FROM_LINK lists what is in a link by category, for the "
            + "reading tools that take it, COPY_FROM_LINK brings a copy into this model, and what "
            + "is in the linked model itself is changed with that model open.";

        /// <summary>
        /// Why the word WORD - "selected" - names nothing when this model's own
        /// selection is empty but something inside a link is picked, or may be
        /// (row 5b-2613). Null when neither: the old words stand.
        /// </summary>
        internal static string WordForLinked(string word, IDictionary<string, int> inLinks, bool couldNotAsk)
        {
            word = (word ?? "").Trim();
            if (inLinks != null && inLinks.Count > 0)
                return "\"" + word + "\" means what is selected in this model itself, and what is selected in "
                     + "Revit is inside a linked model: " + InLinks(inLinks) + ". " + LinkedWays;
            if (couldNotAsk)
                return "\"" + word + "\" means what is selected in this model itself, and nothing is. Revit "
                     + "cannot tell Heron whether something inside a linked model is. If you picked "
                     + "something inside a link: " + LinkedWays + " Else select it in this model and run this again.";
            return null;
        }

        /// <summary>
        /// Why a move of CATEGORY in TITLE is refused when all that is picked
        /// is inside linked models - or null when nothing is picked there. The
        /// move then took every one in the active view: the modeller saw a
        /// linked duct lit up, said "move this", and was offered this model's
        /// own ducts (row 5b-2613).
        /// </summary>
        internal static string MoveOfLinked(IDictionary<string, int> inLinks, string category, string title)
        {
            if (inLinks == null || inLinks.Count == 0) return null;
            return "What is selected in Revit is inside a linked model, not in " + title + ": " + InLinks(inLinks)
                 + ". A move takes only what is in " + title + " itself. Select the " + category + " of that model to "
                 + "move, or clear the selection to move the " + category + " in the active view. What is in the "
                 + "linked model is moved with that model open. Nothing was changed.";
        }

        /// <summary>
        /// What the preview of a move adds when it took the active view and Revit
        /// could not say whether something inside a link is picked (2020 to 2022).
        /// </summary>
        internal const string MoveMayMissLinked = " (nothing in this model itself is selected; this Revit cannot tell "
            + "Heron whether something inside a linked model is, and a move never takes that)";

        /// <summary>"1 element in 'Architecture', 3 elements in 'Structure'", by name.</summary>
        private static string InLinks(IDictionary<string, int> inLinks)
        {
            var names = new List<string>(inLinks.Keys);
            names.Sort(System.StringComparer.OrdinalIgnoreCase);
            var said = new List<string>();
            foreach (var name in names)
                said.Add(inLinks[name] + (inLinks[name] == 1 ? " element" : " elements")
                         + " in '" + name + "'");
            return string.Join(", ", said.ToArray());
        }

        /// <summary>
        /// A comma list split into its items, in the order typed - or null,
        /// with the reason in PROBLEM. RevitFragment.Parts asks this for every
        /// list the binder takes.
        ///
        /// FRAGMENT-ISSUES ROW 5b-1364, ITEMS 2 AND 3. Every list was split on
        /// EVERY comma, with no way to keep one inside an item: a view filter
        /// called "Smith, John" bound as the two names "Smith" and "John", and
        /// CREATE_VIEW_FILTER had to divide its values itself to get round it.
        ///
        /// AN ITEM WRITTEN WHOLE IN DOUBLE QUOTES KEEPS ITS COMMAS AND ITS
        /// SPACES - "Smith, John", Level 2 is two items - and \" inside it is a
        /// quote. Only an item that BEGINS with a quote, after any spaces, is
        /// read this way: the rule NamedEntries keeps for a semicolon list (row
        /// 5b-1994), and the one CREATE_VIEW_FILTER's own values follow. A
        /// backslash before anything else is kept, so a path reads as typed.
        ///
        /// AN UNQUOTED LIST SPLITS EXACTLY AS BEFORE: every comma ends an item,
        /// each is trimmed, an empty one is dropped ("Ducts,,Pipes" is a typing
        /// slip), and a quote anywhere but at the start of an item is text -
        /// 12" duct, 24" x 24" grille.
        ///
        /// A QUOTED ITEM THAT HOLDS NOTHING IS DROPPED TOO, for the reason the
        /// empty one is: a blank name resolves to nothing useful in any list the
        /// binder fills.
        ///
        /// A QUOTE OPENED AND NEVER CLOSED IS REFUSED, and so is text after a
        /// closing quote. Either way where the item ends cannot be told, and a
        /// guess would bind the rest of the list as one name.
        ///
        /// Nothing here touches an Autodesk type, so it is proved without
        /// Revit in Heron.BindingNote.TestHost.
        /// </summary>
        internal static List<string> ListParts(string text, out string problem)
        {
            problem = null;
            text = text ?? "";

            var parts = new List<string>();
            var at = 0;
            while (at <= text.Length)
            {
                var first = at;
                while (first < text.Length && char.IsWhiteSpace(text[first])) first++;

                if (first < text.Length && text[first] == '"')
                {
                    var item = new System.Text.StringBuilder();
                    var close = -1;
                    for (var i = first + 1; i < text.Length; i++)
                    {
                        if (text[i] == '\\' && i + 1 < text.Length && text[i + 1] == '"')
                        {
                            item.Append('"');
                            i++;
                            continue;
                        }
                        if (text[i] == '"') { close = i; break; }
                        item.Append(text[i]);
                    }

                    if (close < 0)
                    {
                        problem = "An item in the list opens a double quote and never closes "
                                + "it, so where it ends cannot be told and NOTHING WAS BOUND. "
                                + "Close the quote - \"Smith, John\", Level 2 - and write a "
                                + "quote that belongs to the name as \\\".";
                        return null;
                    }

                    var next = close + 1;
                    while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
                    if (next < text.Length && text[next] != ',')
                    {
                        var rest = text.IndexOf(',', next);
                        if (rest < 0) rest = text.Length;
                        problem = "\"" + item + "\" in the list has text after its closing "
                                + "quote - \"" + text.Substring(next, rest - next).Trim()
                                + "\". Put the whole item inside the quotes, and write a quote "
                                + "that belongs to the name as \\\": \"12\\\" duct\". "
                                + "NOTHING WAS BOUND.";
                        return null;
                    }

                    if (item.Length > 0) parts.Add(item.ToString());
                    at = next + 1;
                    continue;
                }

                var stop = text.IndexOf(',', at);
                if (stop < 0) stop = text.Length;
                var trimmed = text.Substring(at, stop - at).Trim();
                if (trimmed.Length > 0) parts.Add(trimmed);
                at = stop + 1;
            }

            return parts;
        }

        private static string[] ToArray(IList<string> items)
        {
            var copy = new string[items.Count];
            items.CopyTo(copy, 0);
            return copy;
        }
    }
}
