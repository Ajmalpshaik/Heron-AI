// NOT STANDALONE. Assumes `doc`, `symbol`, `points`, `level`,
// `structuralType`, `topLevelName`, `topOffset`, `workPlane` and
// `rotationDegrees` are in scope, and leaves `placed`, `failed`, `readBack`,
// `tops`, `instanceId`, `refused` and `findings` behind.
//
// VERSION 10 (2026-12-12) - A NESTED FAMILY ON A REFERENCE LINE'S OWN PLANE.
// `workPlane` may be "Reference Line <its unique id> End" - or Start, Flat,
// Upright - the names CREATE_FAMILY_REFERENCE_LINE gives back, found as
// CREATE_FAMILY_FORMS version 6 finds them, and the Work Plane-Based family is
// hosted on that plane's REFERENCE so it can turn with the line (an elbow's
// thread band and leg line following its Angle). On Flat or Upright its own X
// runs along the line. Each copy's facing, its X and its host are read back. Every other workPlane is found as before.
//
// VERSION 9 (2026-12-03) - A WALL-HOSTED FAMILY IS REFUSED IN A PROJECT, NAMING
// PLACE_HOSTED_FAMILY (row 5b-211, the owner's answer on issue #917). A door
// at a point on a wall's centreline went in free-standing and was reported as
// placed. Read off the family - hosted, Host setting Wall - before anything is
// placed. A floor-, ceiling- or roof-hosted family, and a nested placement in
// a family, are placed as before.
//
// VERSION 8 (2026-11-21) - A NESTED FAMILY KEPT UPRIGHT ON A PLANE THAT IS NOT
// LEVEL SAYS SO (row 5b-1883 part 2, issue #902). On Revit 2020 an Always
// Vertical part nested on the vertical plane `JB Front` was read back "nested
// on "JB Front" ... - read back" while it lay flat across the plane, and
// FLIP_ELEMENTS then could not flip its work plane. The read-back now compares
// each instance's own Z with the plane's normal and, where they part, says it
// is kept upright and does not stand on the plane, naming Always Vertical and
// SET_FAMILY_SETTINGS always vertical=no. Nothing about where it is placed
// changed.
//
// VERSION 7 (2026-11-20) - A NESTED FAMILY'S OWN OFFSET IS NOT A FAILURE
// (FRAGMENT-ISSUES row 5b-301). Found 2026-10-03, Revit 2024, in a family:
// the Work Plane-Based `Round void : HWC 10 cm` placed on Ref. Level at
// 0,-1000,0 came in at 0,-1000,-200 - 200 mm below its plane, where the
// nested family's own offset puts it - and version 6's read-back called that
// "stands at ... not ..." and rolled the call back. Now, in the family being
// edited, each one is read back at its point, as before, OR at its point
// moved along the plane's normal by the offset it carries itself: a Work
// Plane-Based one's Offset from Host (on a level with none, its Elevation from
// Level), a level-based one's Elevation from Level - read off its own
// parameter set by built-in id. `readBack` then says so: "sits 200 mm below
// "Ref. Level": the family's own offset". Anywhere else - off within the
// plane, or off it by anything but that offset - still fails the whole call,
// as before. A project's layout is unchanged.
//
// VERSION 6 (2026-11-16) - TWO GAPS FROM Ajmalpshaik/Heron-AI#853 (Revit 2024,
// `villa 2`), both in a project's layout; a nested placement is unchanged.
//
//   AN ARCHITECTURAL COLUMN TAKES A TOP LEVEL (FRAGMENT-ISSUES row 5b-1704).
//   Version 5 knew a column only by the Structural Columns category, so
//   `topLevelName` on *M_Rectangular Column* (Columns) was refused unless it
//   was asked as `structuralType=column` - which placed it as a structural
//   column. A Columns-category family now takes `topLevelName` and
//   `topOffset` placed non-structurally, with no structural type said: the
//   same built-in Top Level and Top Offset, the same checks before anything is
//   placed, the same read-back, and its height above the level is its Base
//   Offset, as a structural column's is.
//
//   A ROTATION IN THE SAME JOB (row 5b-1706). `rotationDegrees` turns every
//   instance placed about a vertical axis through its own insertion point -
//   positive anticlockwise seen from above, as Revit's Rotate turns - so
//   furniture placed to face a wall is one undo entry, not two. Each one's
//   facing is read before and after, and one that did not turn by the angle
//   asked undoes the whole layout (Article 8), as every other read-back here
//   does; the read-back of where each stands runs after the turn, so a turn
//   that moved one is caught too. Not a number, or given for a nested
//   placement in a family: refused before anything is placed.
//
// VERSION 5 (2026-11-01) - PLACE_NESTED_FAMILY MERGED IN. In the FAMILY being
// edited, a type of a family loaded into it is placed in it - a nested
// component: a motor in an air handler, a handle on a valve - by the family's
// own creation object, because the project's throws in a family document.
// That card's rules, moved whole:
//
//   HOW IT SITS IS THE NESTED FAMILY'S OWN KIND, never a guess. A Work
//   Plane-Based one sits on the reference plane `workPlane` names - or, left
//   out, on `level` - and moves with it; each point must lie ON that plane, or
//   the call is refused. A level-based one sits on `level`, its Z the level's
//   own height (its offset is a parameter of the placed family); the API
//   places one inside a family only from Revit 2024, found by reflection, and
//   on an earlier release the answer says to make it Work Plane-Based and load
//   it again. Any other kind is refused by name.
//
//   NON-STRUCTURAL ONLY, as PLACE_NESTED_FAMILY placed every one. A column or
//   footing asked in a family is refused; a Structural Columns or Foundations
//   family is still refused until "non-structural" is said (version 4's rule).
//
//   READ BACK, ALL OR NOTHING: each one's type, and where it stands, to half a
//   millimetre. A null from Revit THROWS here - PLACE_NESTED_FAMILY's rule -
//   where a project's layout counts it in `failed`. `instanceId` is the first
//   one's unique id, what PLACE_NESTED_FAMILY gave back, so every later step
//   written for it - LOCK_NESTED_FAMILY_TO_PLANES, LINK_FAMILY_PARAMETER -
//   binds unchanged. `workPlane` given in a project is refused: a project's
//   family goes on its level.
//
// VERSION 4 (2026-11-01) - PLACE_STRUCTURAL_FAMILY MERGED IN. Every point-
// based placement is this one tool now; what that card had, and its rules
// made safer:
//
//   THE STRUCTURAL TYPE IS AN INPUT, NEVER INFERRED (D-33). `structuralType`
//   "column", "footing" or "non-structural" - left out ("none") is version 3
//   exactly, NonStructural. Anything else is refused, naming what Revit knows.
//   Asked as a column or a footing, the family goes in through Revit's call
//   for a point on a level with that structural type.
//
//   A STRUCTURAL FAMILY GOES IN ONLY AS ITS OWN KIND. A Structural Columns
//   family is placed only as a column, a Structural Foundations one only as a
//   footing - or non-structural when that is SAID. Left out, either is refused
//   and asked which: placing a column non-structurally because nobody said is
//   the defect PLACE_STRUCTURAL_FAMILY was written for.
//
//   A BEAM OR A BRACE IS REFUSED. It is driven by the line between its two
//   ends and a point gives it none: asked as one, or a Structural Framing
//   family asked as anything, is refused before anything is placed, naming
//   PLACE_LINE_BASED_FAMILY (5b-1201).
//
//   A COLUMN'S TOP - `topLevelName` (the whole name, exactly) and `topOffset`
//   (millimetres). Left out ("none"), the top is as Revit placed it, and the
//   answer says so. No such level, two of that name, an offset with no level,
//   a top at or below the base, or a top asked of anything but a column: all
//   refused before anything is placed. Set on the built-in Top Level and Top
//   Offset, never a parameter found by name, and READ BACK after a
//   regenerate, in `tops`, with the top of its geometry as a second reading.
//
//   ONE INSTANCE LANDING WRONG UNDOES THE WHOLE LAYOUT (Article 8) - the
//   safer rule, and this card's own since version 2. PLACE_STRUCTURAL_FAMILY
//   removed a bad one and kept the rest: a column whose family has no
//   settable top, a top that reads back more than 1 mm out or on another
//   level, and - whenever a structural type was asked - a placement Revit
//   leaves with no solid geometry. Each of those now THROWS, naming every one,
//   and nothing is kept.
//
//   A POINT'S Z IS ITS HEIGHT IN THE MODEL for a structural member too - this
//   card's rule. A column or footing asked at its level's own height stands on
//   the level; one asked higher has its Base Offset or Elevation from Level
//   written, and is read back like every other kind. Where Revit's call puts
//   a column's or a footing's height from the point is NEEDS REAL REVIT.
//
// ASSUMES AN OPEN TRANSACTION. Golden Rule 16 - one layout is one undo entry,
// so the TransactionGroup belongs to the operation and not to this fragment.
//
// ACTIVATE THE SYMBOL FIRST. THIS IS THE WHOLE REASON THIS IS A FRAGMENT.
//
// A FamilySymbol that has never been placed in this document is INACTIVE. Ask
// NewFamilyInstance for one anyway and it throws, or on some releases returns
// an instance that is not really there. Either way the caller sees a failure
// with no obvious cause, in code that looks correct, and the fix is one line
// that is only obvious once somebody has lost an afternoon to it.
//
// Activate() must also be followed by Regenerate() before the symbol is used -
// the activation is not visible to the rest of the API until the document has
// regenerated. Doing it once, outside the loop, rather than per point.
//
// POINTS ARE IN INTERNAL FEET. No conversion here (D-20): whoever worked out
// the spacing in millimetres converted once, where the user was.
//
// A POINT'S Z IS ITS HEIGHT IN THE MODEL, like every other point Heron is
// handed - the space Level.ProjectElevation is in. "x, y, 6700" on a level at
// 4000 mm stands 2700 mm above it. REVIT'S OWN CALL FOR A POINT ON A LEVEL
// READS A LEVEL-BASED FAMILY'S Z THE OTHER WAY, as its height above the level:
// measured 2026-10-06 in a scratch project, a fan coil unit asked at 6700 on
// that level came in with Elevation from Level 6700 - at 10700 mm, the level
// counted twice. Version 2 reads every placement back and writes the height
// where Revit put it somewhere else, so every kind ends where it was asked.
//
// HOW A FAMILY IS PUT DOWN DEPENDS ON THE FAMILY, NEVER ON A GUESS (version 2,
// FRAGMENT-ISSUES 5b-334). Measured on six of Revit's own families, 2026-10-06:
//
//   WORK PLANE-BASED - and face-based, which Revit's API names the same way -
//   goes ON THE LEVEL'S OWN PLANE, the way Revit puts one when it is placed by
//   hand in that level's plan: its Host is the level, its Schedule Level the
//   level, and its height is its "Offset from Host". Version 1 sent these
//   through the call for a point on a level as well, which gives them no host
//   and an absolute height: three ceiling diffusers asked at 3000 mm came in at
//   0 mm - on the floor - and the answer said `placed 3`.
//
//   ONE THAT CARRIES NO "Offset from Host" ON A LEVEL'S PLANE CANNOT BE LIFTED
//   OFF IT, AND IS REFUSED ABOVE IT. M_Supply Diffuser - Circular - Round Neck -
//   Ceiling Mounted is one: there it has only Elevation from Level, read-only;
//   moved, it stays. Families like it are made to sit on a ceiling's face. Asked
//   for any height but 0 above the level, the layout is refused and nothing is
//   kept - never placed on the floor and counted.
//
//   LEVEL-BASED, AND EVERY OTHER KIND - the call for a point on a level, as
//   version 1 made, with "Elevation from Level" written wherever Revit has not
//   put it at the height asked - on any level but one at 0 mm, every time.
//
// A PARAMETER ASKED FOR BY ITS ID IS NOT PROOF THE ELEMENT CARRIES IT. On that
// ceiling diffuser get_Parameter(INSTANCE_FREE_HOST_OFFSET_PARAM) answers with
// a parameter that takes a value, says true, and keeps nothing - and the same
// call for FAMILY_LEVEL_PARAM answers "no level" where the element has none
// (FRAGMENT-ISSUES 5b-335). Only the element's own parameter set says what it
// carries, so `carried` looks there.
//
// WHERE A FAMILY STANDS IS WHERE ITS OWN LEVEL STANDS, NOT ITS INSERTION POINT
// (version 3, FRAGMENT-ISSUES 5b-590). Elevation from Level and Offset from
// Host both measure to the family's own Ref. Level, and that is where the
// instance's transform puts the family's origin. The INSERTION POINT -
// LocationPoint - followed the family's "Defines Origin" planes on the family
// measured, and a family may tick that on a plane that is not its level.
// Measured 2026-10-17, Revit 2020, a scratch project:
// TRG_GEN_CutOut_Rectangular_HVAC ticks it on the plane at the BOTTOM of its
// opening, which moves with Object Height. With Elevation from Level 2152 its
// centre stood at 2152 and its insertion point at 2002 (Object Height 250),
// 1827 (600) and 1627 (1000). Version 2 measured the insertion point, so on
// 2026-10-15 a real job asked for 2152 was refused
// "2014.5 mm above" and nothing was kept, with the cut-out where it was wanted.
// Revit's own call reads the height the same way: given no level, it put that
// family's own level at the point's Z, not its insertion point. So the height
// here is the transform's, everywhere; plan is still read off the insertion
// point, as version 2 read it; and where the two heights differ `readBack` says
// so. On a family whose origin is its level - every family version 2 was proven
// on - the two are one point and nothing reads differently.
//
// EVERY ONE IS READ BACK, after the model is rebuilt - where it stands, and the
// level it is on by the rule FILTER_ELEMENTS_BY_CATEGORY finds levels with, so
// the next step that looks for it on that level finds it. One that does not
// read back at its point, on the level asked, THROWS: the layout is rolled back
// whole rather than counted. `readBack` says how each kind ended up, in the
// names Revit's Properties palette shows - a count of what was placed is not a
// check of where it went.
//
// WHAT HAPPENS WHEN REVIT REFUSES ONE POINT, AND WHY THERE IS NO try/catch.
//
// A null return is counted - that costs nothing and loses nothing. A refusal
// that THROWS is deliberately left to propagate, and this is a real decision
// rather than an omission:
//
//   Golden Rule 16 and Phase 1's own definition of done say a failed operation
//   LEAVES THE MODEL UNTOUCHED. The operation above owns the TransactionGroup,
//   so an exception here rolls the whole layout back and the user gets a clean
//   model and a reason. Swallowing it here would quietly convert that into a
//   partial layout - 37 sprinklers placed, 3 missing, nothing rolled back and
//   no transaction aware anything went wrong.
//
//   WHETHER A LAYOUT SHOULD BE PARTIAL OR ALL-OR-NOTHING IS THE OWNER'S CALL,
//   not this fragment's. A modeller may well prefer 37 and a list of 3. That is
//   a question to ask, not to answer here by choosing which exceptions to hide.
//
// It also keeps this file to UNQUALIFIED type names, as every other fragment
// here does. Catching Revit's own exception type needs its full namespace, and
// that namespace outside revit/ trips the adapter boundary check - which fired
// on the first draft of this fragment, and then fired again on the COMMENT that
// explained why, exactly as it once did on the checker itself.

var placed = new List<ElementId>();
var failed = 0;
var readBack = "";
// VERSION 4, from PLACE_STRUCTURAL_FAMILY.
var tops = new List<string>();
// VERSION 5, from PLACE_NESTED_FAMILY: the first placed one's unique id.
var instanceId = "";
string refused = null;
var findings = new List<string>();

// ---- VERSION 4: WHAT IS ASKED, JUDGED BEFORE ANYTHING IS PLACED.
Func<string, bool> notAsked = text =>
{
    var word = (text ?? "").Trim().ToLowerInvariant();
    return word.Length == 0 || word == "none";
};

var askedKind = notAsked(structuralType) ? "" : structuralType.Trim().ToLowerInvariant();
var wanted = StructuralType.NonStructural;
var understood = true;
if (askedKind == "") wanted = StructuralType.NonStructural;
else if (askedKind == "column") wanted = StructuralType.Column;
else if (askedKind == "footing") wanted = StructuralType.Footing;
else if (askedKind == "beam") wanted = StructuralType.Beam;
else if (askedKind == "brace") wanted = StructuralType.Brace;
else if (askedKind == "nonstructural" || askedKind == "non-structural") wanted = StructuralType.NonStructural;
else understood = false;
var structural = wanted == StructuralType.Column || wanted == StructuralType.Footing;

var isColumn = false;
var isFraming = false;
var isFoundation = false;
// VERSION 6 (row 5b-1704): an ARCHITECTURAL column - the Columns category.
var isArchColumn = false;
if (symbol != null && symbol.Category != null)
{
    var category = symbol.Category.Id;
    isArchColumn = category.Equals(new ElementId(BuiltInCategory.OST_Columns));
    isColumn = category.Equals(new ElementId(BuiltInCategory.OST_StructuralColumns));
    isFraming = category.Equals(new ElementId(BuiltInCategory.OST_StructuralFraming));
    isFoundation = category.Equals(new ElementId(BuiltInCategory.OST_StructuralFoundation));
}
var familyWords = symbol == null ? "" : string.Format("'{0}: {1}'", symbol.FamilyName, symbol.Name);
var lineTool = "Ask PLACE_LINE_BASED_FAMILY instead, with `curves` as start;end pairs in millimetres "
    + "and a pipe between lines - \"0,0,0; 5000,0,0 | 5000,0,0; 5000,3000,4000\". Nothing was placed";

// THE TOP ASKED FOR - columns only: a structural column asked as a column, or
// (version 6) an architectural column placed non-structurally.
var takesTop = wanted == StructuralType.Column || (isArchColumn && wanted == StructuralType.NonStructural);
var topName = notAsked(topLevelName) ? "" : topLevelName.Trim();
var offsetText = notAsked(topOffset) ? "" : topOffset.Trim();
Level topLevel = null;
var offsetFeet = 0.0;

if (symbol == null)
    refused = "No family type was given. Nothing was placed";
else if (!understood)
    refused = string.Format("'{0}' is not a structural type Revit knows. Say column, footing or "
        + "non-structural - or leave it out for a non-structural placement - and a beam or a brace goes "
        + "along a line, which is PLACE_LINE_BASED_FAMILY. Nothing was placed", structuralType);
else if (isFraming)
    refused = string.Format("{0} is a Structural Framing family, which is placed along a line between its "
        + "two ends, and a point gives it no line - Revit would place it with no length and then delete its "
        + "geometry. {1}", familyWords, lineTool);
else if ((wanted == StructuralType.Beam || wanted == StructuralType.Brace) && !isColumn && !isFoundation)
    refused = string.Format("A {0} is placed along a line between its two ends, and a point gives it no "
        + "line - Revit would place it with no length and then delete its geometry. {1}", askedKind, lineTool);
else if ((isColumn || isFoundation) && askedKind == "")
    refused = string.Format("{0} is a {1} family. Say whether it goes in as {2} or non-structural - which "
        + "one changes what every structural schedule and analytical model counts, and it is not guessed. "
        + "Nothing was placed", familyWords, symbol.Category.Name, isColumn ? "a column" : "a footing");
else if ((isColumn || isFoundation) && wanted != StructuralType.NonStructural
         && !((isColumn && wanted == StructuralType.Column) || (isFoundation && wanted == StructuralType.Footing)))
    refused = string.Format("{0} is a {1} family and was asked to go in as '{2}', which Revit would accept "
        + "and place anyway. Ask for it as {3}. Nothing was placed", familyWords, symbol.Category.Name,
        structuralType, isColumn ? "column" : "footing");
else if (topName.Length == 0 && offsetText.Length > 0)
    refused = "A top offset of " + offsetText + " mm was given with no top level, and which level it is "
        + "measured from is not guessed. Nothing was placed";
else if (topName.Length > 0)
{
    double offsetMm = 0;
    if (offsetText.Length > 0
        && !double.TryParse(offsetText, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out offsetMm))
        refused = "'" + offsetText + "' is not a top offset. Give it in millimetres - 300 or -150 - or leave "
            + "it out for none. Nothing was placed";
    else if (!takesTop)
        refused = "A top level is set only on columns - a Structural Columns family asked as a column, or a "
            + "Columns family - and this was " + familyWords + " asked as '"
            + (askedKind == "" ? "non-structural" : structuralType) + "'. Nothing was placed";
    else
    {
        offsetFeet = offsetMm / 304.8;
        var matches = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>()
            .Where(candidate => candidate != null && string.Equals(candidate.Name, topName, StringComparison.Ordinal))
            .ToList();
        if (matches.Count == 0)
            refused = "No level is named '" + topName + "' exactly, so the top is not guessed. Nothing was placed";
        else if (matches.Count > 1)
            refused = matches.Count + " levels are named '" + topName + "', so which one is the top is not "
                + "guessed. Nothing was placed";
        else if (matches[0].Id == level.Id || matches[0].ProjectElevation <= level.ProjectElevation)
            refused = string.Format("The top level '{0}' at {1:0} mm is not above the base level '{2}' at "
                + "{3:0} mm. Nothing was placed", matches[0].Name, matches[0].ProjectElevation * 304.8,
                level.Name, level.ProjectElevation * 304.8);
        else if (matches[0].ProjectElevation + offsetFeet <= level.ProjectElevation)
            refused = string.Format("'{0}' with a {1:0} mm offset puts the top at or below the base level "
                + "'{2}'. Nothing was placed", matches[0].Name, offsetMm, level.Name);
        else topLevel = matches[0];
    }
}

// ---- VERSION 6: A ROTATION, JUDGED BEFORE ANYTHING IS PLACED (row 5b-1706).
var nestedHere = doc.IsFamilyDocument;
var rotationText = notAsked(rotationDegrees) ? "" : rotationDegrees.Trim();
var turnDegrees = 0.0;
if (refused == null && rotationText.Length > 0)
{
    if (!double.TryParse(rotationText, System.Globalization.NumberStyles.Float,
                         System.Globalization.CultureInfo.InvariantCulture, out turnDegrees)
        || double.IsNaN(turnDegrees) || double.IsInfinity(turnDegrees))
    {
        turnDegrees = 0.0;
        refused = "'" + rotationText + "' is not a rotation. Give it in degrees - 90, or -45 to turn clockwise "
            + "seen from above - or leave it out for none. Nothing was placed";
    }
    else if (nestedHere)
        refused = "rotationDegrees turns what a PROJECT's layout places. In the family being edited a nested "
            + "family's direction is its plane's - leave rotationDegrees out. Nothing was placed";
}
// A whole turn, or none, turns nothing and is not attempted. The remainder is
// kept inside the test, so it is never printed as if it were the turn (the
// lesson of ROTATE_ELEMENTS' row 5b-1708).
Func<double, bool> noTurnIn = degrees =>
{
    var left = Math.Abs(degrees % 360.0);
    return left < 1e-6 || Math.Abs(left - 360.0) < 1e-6;
};
var turnAsked = refused == null && !noTurnIn(turnDegrees);

// ---- VERSION 5: A NESTED COMPONENT, IN THE FAMILY BEING EDITED --------------
var planeName = notAsked(workPlane) ? "" : workPlane.Trim();
if (refused == null && !nestedHere && planeName.Length > 0)
    refused = "workPlane names the plane a NESTED family sits on, in the family being edited. In a project a "
        + "family goes on its level - leave workPlane out. Nothing was placed";
// ---- VERSION 9: A WALL-HOSTED FAMILY IS REFUSED IN A PROJECT (row 5b-211).
// A door placed at a point on a wall's line went in FREE-STANDING, cut nothing,
// and was counted as placed (Project4, Revit 2024, 2026-09-22). Placed at a
// point it has no wall, so it is refused before anything is placed, naming
// PLACE_HOSTED_FAMILY, which finds the wall at each point and puts it in. The
// kind is read off the family - hosted, and its Host setting Wall - as
// PLACE_HOSTED_FAMILY reads it; never guessed from the category or the name.
// A family whose Host setting cannot be read is placed as before.
if (refused == null && !nestedHere && symbol.Family != null)
{
    var wallHostKind = FamilyPlacementType.Invalid;
    try { wallHostKind = symbol.Family.FamilyPlacementType; } catch { wallHostKind = FamilyPlacementType.Invalid; }
    int? wallHostSetting = null;
    try
    {
        var hostParameter = symbol.Family.get_Parameter(BuiltInParameter.FAMILY_HOSTING_BEHAVIOR);
        if (hostParameter != null && hostParameter.StorageType == StorageType.Integer)
            wallHostSetting = hostParameter.AsInteger();
    }
    catch { wallHostSetting = null; }
    if (wallHostKind == FamilyPlacementType.OneLevelBasedHosted
        && wallHostSetting == (int)FamilyHostingBehavior.Wall)
        refused = familyWords + " is a wall-hosted family - a door or a window goes INTO a wall, and placed at a "
            + "point here it would stand free with no wall cut. Ask PLACE_HOSTED_FAMILY instead: it finds the "
            + "wall at each point and puts it in. Nothing was placed";
}
if (refused == null && nestedHere && structural)
    refused = "In the family being edited a nested component is placed non-structurally, as Revit's family "
        + "creation call places it - a column or a footing is a project's. Say non-structural, or leave the "
        + "structural type out. Nothing was placed";
if (refused == null && nestedHere)
{
    var nestMm = 304.8;
    var halfMm = 0.5 / nestMm;
    var culture = System.Globalization.CultureInfo.InvariantCulture;
    Func<double, string> mmText = feet => Math.Round(feet * nestMm, 2).ToString(culture);
    Func<XYZ, string> whereAt = p => mmText(p.X) + ", " + mmText(p.Y) + ", " + mmText(p.Z) + " mm";
    Func<ReferencePlane, string> planeOwnName = rp =>
    {
        var named = rp.get_Parameter(BuiltInParameter.DATUM_TEXT);
        var text = named == null ? null : named.AsString();
        return string.IsNullOrEmpty(text) ? "" : text;
    };
    var nestProblems = new List<string>();
    var nestedFamily = symbol.Family;
    var nestedKind = nestedFamily == null ? FamilyPlacementType.Invalid : nestedFamily.FamilyPlacementType;
    var nestedName = (nestedFamily == null ? "" : nestedFamily.Name + " : ") + symbol.Name;
    if (nestedFamily != null && doc.OwnerFamily != null && nestedFamily.Id == doc.OwnerFamily.Id)
        nestProblems.Add("\"" + nestedName + "\" is the family being edited itself, not one loaded into it.");

    // THE PLANE IT SITS ON: the reference plane named, or the level - or,
    // VERSION 10, a reference line's own plane, "Reference Line <id> End" (or
    // Start, Flat, Upright), the names CREATE_FAMILY_REFERENCE_LINE gives
    // back. Found as CREATE_FAMILY_FORMS version 6 finds it: among the line's
    // written references `<id>:<n>:SURFACE`, each tried by making a sketch
    // plane on it in a SubTransaction rolled back, chosen by where it lies and
    // which way it faces, never by its number. The family is then hosted on
    // that REFERENCE, so it turns with the line.
    Element sitsOn = level;
    var sitsOnName = level == null ? "" : level.Name;
    Reference lineReference = null;
    Plane lineSurface = null;
    // On the line's Flat or Upright plane the family's own X runs ALONG the line,
    // so a part drawn along its X - a leg's single line - follows the leg.
    XYZ lineAlong = null;
    var lineSaid = System.Text.RegularExpressions.Regex.Match(planeName,
        @"^\s*reference\s+line\s+(\S+)\s+(start|end|flat|upright)\s*$",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    if (lineSaid.Success)
    {
        sitsOn = null;
        var lineIdText = lineSaid.Groups[1].Value;
        var lineWord = char.ToUpperInvariant(lineSaid.Groups[2].Value[0])
            + lineSaid.Groups[2].Value.Substring(1).ToLowerInvariant();
        sitsOnName = "Reference Line " + lineIdText + " " + lineWord;
        var lineElement = doc.GetElement(lineIdText) as CurveElement;
        if (lineElement == null)
            lineElement = new FilteredElementCollector(doc).OfClass(typeof(CurveElement)).Cast<CurveElement>()
                .FirstOrDefault(c => c.Id.ToString() == lineIdText);
        var lineModel = lineElement as ModelCurve;
        if (lineModel == null || !lineModel.IsReferenceLine)
            nestProblems.Add("\"" + lineIdText + "\" is not a reference line of this family - give the id "
                + "CREATE_FAMILY_REFERENCE_LINE gave back.");
        else
        {
            var lineCurve = lineModel.GeometryCurve;
            var lineFirst = lineCurve.GetEndPoint(0);
            var lineLast = lineCurve.GetEndPoint(1);
            var lineRuns = (lineLast - lineFirst).Normalize();
            var lineFine = 0.01 / nestMm;
            for (var index = 0; index <= 40 && lineSurface == null; index++)
            {
                Reference candidate;
                try { candidate = Reference.ParseFromStableRepresentation(doc, lineModel.UniqueId + ":" + index + ":SURFACE"); }
                catch (Exception) { continue; }
                if (candidate == null) continue;
                Plane surface = null;
                using (var trial = new SubTransaction(doc))
                {
                    trial.Start();
                    try { surface = SketchPlane.Create(doc, candidate).GetPlane(); }
                    catch (Exception) { surface = null; }
                    trial.RollBack();
                }
                if (surface == null) continue;
                var facing = surface.Normal;
                string kindOfPlane = null;
                if (Math.Abs(facing.Z) > 0.9999) kindOfPlane = "Flat";
                else if (Math.Abs(facing.DotProduct(lineRuns)) < 0.0001 && Math.Abs(facing.Z) < 0.0001) kindOfPlane = "Upright";
                else if (Math.Abs(facing.DotProduct(lineRuns)) > 0.9999)
                {
                    if (Math.Abs((surface.Origin - lineFirst).DotProduct(lineRuns)) < lineFine) kindOfPlane = "Start";
                    else if (Math.Abs((surface.Origin - lineLast).DotProduct(lineRuns)) < lineFine) kindOfPlane = "End";
                }
                if (kindOfPlane != lineWord) continue;
                lineReference = candidate;
                if (lineWord == "Flat" || lineWord == "Upright") lineAlong = lineRuns;
                lineSurface = surface;
            }
            if (lineSurface == null)
                nestProblems.Add("Revit gave no " + lineWord + " plane for the reference line " + lineModel.UniqueId
                    + " on Revit " + doc.Application.VersionNumber + ", so nothing can be placed on it by name.");
            else sitsOn = lineModel;
        }
    }
    else if (planeName.Length > 0)
    {
        sitsOn = null;
        foreach (var rp in new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>())
            if (string.Equals(planeOwnName(rp), planeName, StringComparison.OrdinalIgnoreCase))
            {
                if (sitsOn != null) { nestProblems.Add("\"" + planeName + "\" names two planes - rename one first."); break; }
                sitsOn = rp;
            }
        foreach (var lv in new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>())
            if (string.Equals(lv.Name, planeName, StringComparison.OrdinalIgnoreCase))
            {
                if (sitsOn != null) { nestProblems.Add("\"" + planeName + "\" names more than one plane or level."); break; }
                sitsOn = lv;
            }
        if (sitsOn == null) nestProblems.Add("No reference plane or level is called \"" + planeName + "\".");
        sitsOnName = planeName;
    }

    var pointCount = points == null ? 0 : points.Count;
    if (pointCount == 0) nestProblems.Add("No point was given - X,Y,Z in millimetres from the family's origin.");
    if (points != null && points.Any(p => p == null)) nestProblems.Add("A point could not be read.");

    if (nestProblems.Count == 0)
    {
        if (nestedKind == FamilyPlacementType.WorkPlaneBased)
        {
            Plane surface = lineSurface != null ? lineSurface
                : sitsOn is ReferencePlane ? ((ReferencePlane)sitsOn).GetPlane()
                : Plane.CreateByNormalAndOrigin(XYZ.BasisZ, new XYZ(0, 0, ((Level)sitsOn).Elevation));
            foreach (var p in points)
            {
                var off = (p - surface.Origin).DotProduct(surface.Normal);
                if (Math.Abs(off) > halfMm)
                    nestProblems.Add("The point " + whereAt(p) + " is " + mmText(Math.Abs(off)) + " mm off \"" + sitsOnName
                        + "\" - a Work Plane-Based family sits ON its plane. Give a point on it.");
            }
        }
        else if (nestedKind == FamilyPlacementType.OneLevelBased)
        {
            if (!(sitsOn is Level))
                nestProblems.Add("\"" + nestedName + "\" is level-based, so it sits on a LEVEL - name one, such as Ref. "
                    + "Level, not the reference plane \"" + sitsOnName + "\".");
            else
                foreach (var p in points)
                    if (Math.Abs(p.Z - ((Level)sitsOn).Elevation) > halfMm)
                        nestProblems.Add("A level-based family is placed ON its level, and Z " + mmText(p.Z) + " mm is "
                            + "not \"" + sitsOnName + "\" at " + mmText(((Level)sitsOn).Elevation) + " mm. Give Z at the "
                            + "level; its offset is a parameter of the placed family.");
        }
        else
            nestProblems.Add("\"" + nestedName + "\" is placed " + nestedKind + " - a nested family is placed here only "
                + "Work Plane-Based or level-based.");
    }

    if (nestProblems.Count > 0)
    {
        refused = "Nothing was placed. " + string.Join(" ", nestProblems.Distinct());
    }
    else
    {
        if (!symbol.IsActive)
        {
            symbol.Activate();
            doc.Regenerate();
        }
        var nestedMade = new List<Tuple<FamilyInstance, XYZ>>();
        var how = "";
        foreach (var p in points)
        {
            FamilyInstance one = null;
            try
            {
                if (nestedKind == FamilyPlacementType.WorkPlaneBased)
                {
                    var reference = lineReference != null ? lineReference
                        : sitsOn is ReferencePlane ? ((ReferencePlane)sitsOn).GetReference()
                        : ((Level)sitsOn).GetPlaneReference();
                    var normal = lineSurface != null ? lineSurface.Normal
                        : sitsOn is ReferencePlane ? ((ReferencePlane)sitsOn).Normal : XYZ.BasisZ;
                    // A direction IN the plane for the family's own X - the
                    // model's X unless the plane faces along it; on a reference
                    // line's Flat or Upright plane, the line's own direction.
                    var across = lineAlong != null ? lineAlong
                        : Math.Abs(normal.X) > 0.9999 ? XYZ.BasisY : XYZ.BasisX;
                    across = (across - normal * across.DotProduct(normal)).Normalize();
                    one = doc.FamilyCreate.NewFamilyInstance(reference, p, across, symbol);
                    how = "on \"" + sitsOnName + "\"";
                }
                else
                {
                    var onLevel = (Level)sitsOn;
                    // From 2024 a family's creation object takes a level; before,
                    // only the project's did. Reached by reflection so 2020 to
                    // 2023 compile.
                    var withLevel = doc.FamilyCreate.GetType().GetMethod("NewFamilyInstance",
                        new[] { typeof(XYZ), typeof(FamilySymbol), typeof(Level), typeof(StructuralType) });
                    if (withLevel != null)
                    {
                        one = (FamilyInstance)withLevel.Invoke(doc.FamilyCreate,
                            new object[] { p, symbol, onLevel, StructuralType.NonStructural });
                        how = "on the level \"" + onLevel.Name + "\"";
                    }
                    else
                    {
                        one = doc.FamilyCreate.NewFamilyInstance(p, symbol, StructuralType.NonStructural);
                        how = "at the point, with no level (this release has no family call that takes one)";
                    }
                }
            }
            catch (Exception ex)
            {
                var inner = ex is System.Reflection.TargetInvocationException && ex.InnerException != null
                    ? ex.InnerException : ex;
                throw new InvalidOperationException("Revit would not place \"" + nestedName + "\" at " + whereAt(p) + ": "
                    + inner.Message + (nestedKind == FamilyPlacementType.OneLevelBased
                        ? " A level-based family is placed inside a family through the API only from Revit 2024. Make "
                          + "the nested family Work Plane-Based (Family Category and Parameters, in that family), load "
                          + "it again, and place it on a plane."
                        : "") + " The call failed, and Heron rolls the whole call back.");
            }
            if (one == null)
                throw new InvalidOperationException("Revit placed nothing at " + whereAt(p) + ". The call failed, and "
                    + "Heron rolls the whole call back.");
            nestedMade.Add(Tuple.Create(one, p));
        }

        doc.Regenerate();

        // VERSION 7 (row 5b-301): THE PLANE IT IS HOSTED ON, and the offset
        // from it the nested family carries of its own - read off the
        // instance's own parameter set by its built-in id, never by name.
        Plane hostPlane = lineSurface != null ? lineSurface
            : sitsOn is ReferencePlane ? ((ReferencePlane)sitsOn).GetPlane()
            : Plane.CreateByNormalAndOrigin(XYZ.BasisZ, new XYZ(0, 0, ((Level)sitsOn).Elevation));
        var hostLevelLike = Math.Abs(hostPlane.Normal.Z) > 0.9999;
        Func<Element, BuiltInParameter, Parameter> carriedOn = (element, id) =>
        {
            foreach (Parameter parameter in element.Parameters)
            {
                var definition = parameter.Definition as InternalDefinition;
                if (definition != null && definition.BuiltInParameter == id) return parameter;
            }
            return null;
        };
        // A Work Plane-Based family's is its Offset from Host - or, on a level
        // with none, its Elevation from Level; a level-based one's is its
        // Elevation from Level. Each is measured along the plane's normal.
        var offsetIds = nestedKind == FamilyPlacementType.WorkPlaneBased
            ? (sitsOn is Level
                ? new[] { BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM, BuiltInParameter.INSTANCE_ELEVATION_PARAM }
                : new[] { BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM })
            : new[] { BuiltInParameter.INSTANCE_ELEVATION_PARAM };
        Func<XYZ, string> sideWord = d =>
        {
            if (hostLevelLike) return d.Z < 0 ? "below \"" + sitsOnName + "\"" : "above \"" + sitsOnName + "\"";
            var towards = Math.Abs(d.X) >= Math.Abs(d.Y) && Math.Abs(d.X) >= Math.Abs(d.Z)
                ? (d.X > 0 ? "right (+X)" : "left (-X)")
                : Math.Abs(d.Y) >= Math.Abs(d.Z) ? (d.Y > 0 ? "back (+Y)" : "front (-Y)") : (d.Z > 0 ? "up" : "down");
            return "off \"" + sitsOnName + "\", to its " + towards + " side";
        };

        // READ BACK: the type, and where each stands.
        var stood = new List<string>();
        foreach (var m in nestedMade)
        {
            if (m.Item1.Symbol == null || m.Item1.Symbol.Id != symbol.Id)
                throw new InvalidOperationException("The placed family is not of the type \"" + symbol.Name + "\". The "
                    + "call failed, and Heron rolls the whole call back.");
            var location = m.Item1.Location as LocationPoint;
            if (location == null)
                throw new InvalidOperationException("The placed family has no point to read back. The call failed, and "
                    + "Heron rolls the whole call back.");

            // VERSION 7: where its own offset puts it - its point on the plane,
            // moved along the plane's normal by the offset it carries. A Work
            // Plane-Based family's offset runs along its own Z, so the normal
            // is taken the way the instance faces.
            Parameter ownOffset = null;
            foreach (var id in offsetIds)
            {
                var held = carriedOn(m.Item1, id);
                if (held != null && held.StorageType == StorageType.Double && held.HasValue) { ownOffset = held; break; }
            }
            var offsetBy = ownOffset == null ? 0.0 : ownOffset.AsDouble();
            var offsetAlong = hostPlane.Normal;
            if (ownOffset != null && ((InternalDefinition)ownOffset.Definition).BuiltInParameter
                    == BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM)
            {
                if (m.Item1.GetTransform().BasisZ.DotProduct(offsetAlong) < 0) offsetAlong = offsetAlong.Negate();
            }
            else if (ownOffset != null) offsetAlong = XYZ.BasisZ;
            var byOffset = offsetAlong.Multiply(offsetBy);
            var offsetCounts = Math.Abs(offsetBy) > halfMm;

            // AT ITS POINT, as before - or, where the family carries an offset of
            // its own, exactly that offset from its point, and nowhere else. Off
            // within the plane, or off it by anything but that offset, still
            // fails the whole call.
            var atPoint = location.Point.DistanceTo(m.Item2) <= halfMm;
            var atOffset = offsetCounts && location.Point.DistanceTo(m.Item2 + byOffset) <= halfMm;
            if (!atPoint && !atOffset)
                throw new InvalidOperationException("The placed family stands at " + whereAt(location.Point) + ", not "
                    + whereAt(m.Item2) + (offsetCounts
                        ? " - nor " + whereAt(m.Item2 + byOffset) + ", where its own " + ownOffset.Definition.Name + " of "
                          + mmText(offsetBy) + " mm would put it"
                        : "") + ". The call failed, and Heron rolls the whole call back.");
            placed.Add(m.Item1.Id);
            stood.Add(atPoint ? whereAt(location.Point)
                : whereAt(location.Point) + " - its point on \"" + sitsOnName + "\" is " + whereAt(m.Item2) + ", and it sits "
                  + mmText(Math.Abs(offsetBy)) + " mm " + sideWord(byOffset) + ": the family's own offset ("
                  + ownOffset.Definition.Name + " " + mmText(offsetBy) + " mm)");
        }

        // VERSION 8 (row 5b-1883): KEPT UPRIGHT ON A PLANE THAT IS NOT LEVEL.
        // An Always Vertical family - the generic templates' default - is
        // hosted on a vertical plane and kept level, so it lies flat across
        // it and has no work plane to flip. Judged from what each instance
        // reads back - its own Z against the plane's normal - never assumed
        // from the family's settings. A level plane asks nothing.
        var keptUpright = 0;
        if (nestedKind == FamilyPlacementType.WorkPlaneBased && !hostLevelLike)
        {
            foreach (var m in nestedMade)
            {
                var alongNormal = Math.Abs(m.Item1.GetTransform().BasisZ.DotProduct(hostPlane.Normal));
                if (alongNormal < 0.9999) keptUpright++;
            }
        }

        // VERSION 10: ON A REFERENCE LINE'S PLANE, WHICH WAY EACH ONE FACES and
        // what Revit says hosts it - read off each instance, so a flex of the
        // line's angle can be checked against it.
        if (lineSurface != null)
        {
            Func<XYZ, string> way = v => "(" + Math.Round(v.X, 3).ToString(culture) + ", "
                + Math.Round(v.Y, 3).ToString(culture) + ", " + Math.Round(v.Z, 3).ToString(culture) + ")";
            var facings = new List<string>();
            foreach (var m in nestedMade)
            {
                var placedFrame = m.Item1.GetTransform();
                string hostWords;
                try
                {
                    var hostElement = m.Item1.Host;
                    hostWords = hostElement == null ? "Revit names no host"
                        : hostElement.Id == sitsOn.Id ? "hosted on the reference line " + sitsOn.UniqueId
                        : "hosted on element " + hostElement.UniqueId + ", not the line";
                }
                catch (Exception) { hostWords = "its host could not be read"; }
                facings.Add(m.Item1.UniqueId + " faces " + way(placedFrame.BasisZ) + ", its X along "
                    + way(placedFrame.BasisX) + ", " + hostWords);
            }
            findings.Add("On \"" + sitsOnName + "\", which faces " + way(hostPlane.Normal) + " now: "
                + string.Join("; ", facings) + ". FLEX_FAMILY on the line's angle parameter shows whether it turns "
                + "with the line.");
        }

        instanceId = nestedMade[0].Item1.UniqueId;
        readBack = nestedMade.Count + " x \"" + nestedName + "\" nested " + how + " at " + string.Join("; ", stood)
            + " - read back. The first one's id is " + instanceId + ".";
        findings.Add(readBack);
        if (keptUpright > 0) findings.Add(keptUpright + " of " + nestedMade.Count + " \"" + nestedName + "\" "
            + (keptUpright == 1 ? "is" : "are") + " hosted on \"" + sitsOnName + "\" but kept upright - its own Z "
            + "is still the model's, not the plane's - so it does not stand on \"" + sitsOnName + "\", it lies across "
            + "it, and it has no work plane to flip. That is what a family set Always Vertical does on a plane that is "
            + "not level. To have it stand on the plane, open \"" + nestedName + "\" and set SET_FAMILY_SETTINGS always "
            + "vertical=no (REPORT_FAMILY_TEMPLATE reads the setting), save and load it again, then place it.");
        findings.Add("Next: LOCK_NESTED_FAMILY_TO_PLANES locks its own reference planes to this family's, so it moves "
            + "with them; LINK_FAMILY_PARAMETER links its instance parameters and, with family= and type=, its type's.");
    }
}
if (refused != null) findings.Add(refused);

if (refused == null && !nestedHere)
{

const double MillimetresPerFoot = 304.8;

// How far a placement may stand from its point and still be at it: half a
// millimetre - nothing anybody draws, and far above Revit's rounding.
const double CloseEnough = 0.5 / MillimetresPerFoot;

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => (feet * MillimetresPerFoot).ToString("0.#", invariant) + " mm";

if (!symbol.IsActive)
{
    symbol.Activate();
    doc.Regenerate();
}

var named = symbol.Family == null ? symbol.Name : symbol.Family.Name + ": " + symbol.Name;
var placement = symbol.Family == null ? FamilyPlacementType.Invalid : symbol.Family.FamilyPlacementType;
var onLevelPlane = placement == FamilyPlacementType.WorkPlaneBased;

// The level's height in the model - ProjectElevation, not Elevation, which
// follows the level type's Elevation Base (CREATE_ROOF carries what the other
// one cost).
var levelZ = level.ProjectElevation;
var levelPlane = onLevelPlane ? level.GetPlaneReference() : null;

// What the element really carries, read off its own parameter set.
Func<Element, BuiltInParameter, Parameter> carried = (element, id) =>
{
    foreach (Parameter parameter in element.Parameters)
    {
        var definition = parameter.Definition as InternalDefinition;
        if (definition != null && definition.BuiltInParameter == id) return parameter;
    }
    return null;
};

// Where each kind keeps its height above the level.
// VERSION 6: an architectural column keeps it in Base Offset, as a structural
// column does - it has no Elevation from Level.
var columnBase = wanted == StructuralType.Column || (isArchColumn && !onLevelPlane);
var heightId = onLevelPlane && !structural
    ? BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM
    : columnBase
        ? BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM
        : BuiltInParameter.INSTANCE_ELEVATION_PARAM;
var heightWord = columnBase ? "Base Offset" : "Elevation from Level";
// A structural member goes through Revit's call for a point on a level with
// its structural type (version 4), never onto the level's plane.
if (structural) onLevelPlane = false;

// The height its own level stands at - see "WHERE A FAMILY STANDS" above.
Func<FamilyInstance, double> standsAt = instance => instance.GetTransform().Origin.Z;

var made = new List<FamilyInstance>();
var askedAt = new List<XYZ>();
// VERSION 11 (row 5b-2509): which points took none, and why - `failed` counts them.
var tookNone = new List<string>();
var pointNumber = 0;

foreach (var point in points)
{
    pointNumber++;
    if (point == null) { failed++; tookNone.Add("point " + pointNumber + " - it holds no place"); continue; }

    // On the level's plane at the point's place on plan, the height to follow
    // as the offset; or Revit's call for a point on a level, which reads the
    // point's Z as the height above it - put right below.
    var instance = onLevelPlane
        ? doc.Create.NewFamilyInstance(levelPlane, new XYZ(point.X, point.Y, levelZ), XYZ.BasisX, symbol)
        : doc.Create.NewFamilyInstance(point, symbol, level, wanted);

    // A null return is not an exception and is not a placement. Counted as a
    // failure rather than added as an id nothing can resolve.
    if (instance == null)
    {
        failed++;
        tookNone.Add(string.Format("point {0} ({1:0}, {2:0}) - Revit gave nothing back and no reason",
            pointNumber, point.X * 304.8, point.Y * 304.8));
        continue;
    }

    placed.Add(instance.Id);
    made.Add(instance);
    askedAt.Add(point);
}

if (made.Count > 0) doc.Regenerate();

// THE HEIGHT, where Revit did not put it already - written to the parameter
// the element carries, or the layout refused when it carries none.
//
// VERSION 11 (row 5b-2448): WHY IT CANNOT BE WRITTEN IS SAID AS IT IS. Version 10
// had one sentence - "it carries no Elevation from Level" - for a height that is
// not there and for one that is there and read-only, and sent a modeller to look
// for a parameter they could see.
// ---- RUN ALONE: begin
Func<bool, bool, string, string> whyNotHeight = (carries, readOnly, word) =>
    !carries ? "it carries no " + word + " to correct that with"
    : readOnly ? "its " + word + " is read-only - this family stays on its level"
    : "its " + word + " does not hold a length";
// ---- RUN ALONE: end
for (var i = 0; i < made.Count; i++)
{
    var stands = made[i].Location as LocationPoint;
    if (stands != null && Math.Abs(standsAt(made[i]) - askedAt[i].Z) <= CloseEnough) continue;

    var height = carried(made[i], heightId);
    if (height == null || height.IsReadOnly || height.StorageType != StorageType.Double)
        throw new InvalidOperationException(onLevelPlane
            ? string.Format(
                "'{0}' is work plane-based and "
                + (height == null ? "carries no Offset from Host" : "its Offset from Host cannot be written")
                + " on a level's plane, so it "
                + "cannot stand {1} above '{2}' - it sits on the plane it is placed on. Place it on the "
                + "ceiling's face in Revit (Place on Face), use a hosted version of the family, which "
                + "carries the offset, or ask for it at the level's own height to put it on '{2}'. "
                + "Nothing this layout did is kept", named, mm(askedAt[i].Z - levelZ), level.Name)
            : string.Format(
                "Revit put '{0}' {1} above '{2}' where {3} above it was asked, and {4}. "
                + "Nothing this layout did is kept", named,
                stands == null ? "somewhere it gives back no point" : mm(standsAt(made[i]) - levelZ),
                level.Name, mm(askedAt[i].Z - levelZ),
                whyNotHeight(height != null, height != null && height.IsReadOnly, heightWord)));

    // The height above the level, which is what both of these parameters hold.
    height.Set(askedAt[i].Z - levelZ);
}

// VERSION 6: THE TURN ASKED FOR, about a vertical axis through each one's own
// insertion point, and read back by its facing (row 5b-1706). Revit's rotate
// returns normally and turns nothing in some cases (ROTATE_ELEMENTS measured
// it on grouped terminals), so only the facing read back counts.
var turnedFrom = new List<XYZ>();
if (turnAsked)
{
    var radians = turnDegrees * Math.PI / 180.0;
    for (var i = 0; i < made.Count; i++)
    {
        turnedFrom.Add(made[i].GetTransform().BasisX);
        var at = made[i].Location as LocationPoint;
        if (at == null)
            throw new InvalidOperationException(string.Format("'{0}' at point {1} gives back no insertion point "
                + "to turn it about, so the turn asked is not guessed. Nothing this layout did is kept", named, i + 1));
        try
        {
            ElementTransformUtils.RotateElement(doc, made[i].Id,
                Line.CreateBound(at.Point, at.Point + XYZ.BasisZ), radians);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(string.Format("Revit would not turn '{0}' at point {1}: {2}. "
                + "Nothing this layout did is kept", named, i + 1, ex.Message));
        }
    }
    doc.Regenerate();

    // The turn each one made, signed about the vertical, against the turn asked
    // brought into one turn either way.
    var wantedTurn = Math.Atan2(Math.Sin(radians), Math.Cos(radians));
    var notTurned = new List<string>();
    for (var i = 0; i < made.Count; i++)
    {
        var was = turnedFrom[i];
        var now = made[i].GetTransform().BasisX;
        var turnMade = Math.Atan2(was.X * now.Y - was.Y * now.X, was.X * now.X + was.Y * now.Y);
        var gap = Math.Abs(Math.Atan2(Math.Sin(turnMade - wantedTurn), Math.Cos(turnMade - wantedTurn)));
        if (gap > 0.01 * Math.PI / 180.0)
            notTurned.Add(string.Format("point {0} turned {1:0.##} degrees", i + 1, turnMade * 180.0 / Math.PI));
    }
    if (notTurned.Count > 0)
        throw new InvalidOperationException(string.Format("A turn of {0} degrees was asked and {1} placement(s) "
            + "read back otherwise: {2}. Nothing this layout did is kept",
            turnDegrees.ToString("0.##", invariant), notTurned.Count, string.Join("; ", notTurned)));
}

// VERSION 4: A COLUMN'S TOP - the built-ins only, never a parameter found by
// name. A family with no settable top, or a top Revit will not take, undoes
// the whole layout (Article 8): PLACE_STRUCTURAL_FAMILY removed that one and
// kept the rest.
if (topLevel != null)
{
    var noTop = new List<string>();
    for (var i = 0; i < made.Count; i++)
    {
        var topParameter = made[i].get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM);
        var offsetParameter = made[i].get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM);
        if (topParameter == null || topParameter.IsReadOnly || topParameter.StorageType != StorageType.ElementId
            || offsetParameter == null || offsetParameter.IsReadOnly || offsetParameter.StorageType != StorageType.Double)
        {
            noTop.Add(string.Format("point {0} - its family has no settable Top Level and Top Offset", i + 1));
            continue;
        }
        if (!topParameter.Set(topLevel.Id) || !offsetParameter.Set(offsetFeet))
            noTop.Add(string.Format("point {0} - Revit returned false for the top level or the top offset", i + 1));
    }
    if (noTop.Count > 0)
        throw new InvalidOperationException(string.Format("A top was asked for '{0}' + {1:0} mm and {2} "
            + "column(s) could not take it: {3}. Nothing this layout did is kept", topLevel.Name,
            offsetFeet * 304.8, noTop.Count, string.Join("; ", noTop)));
}

if (made.Count > 0) doc.Regenerate();

// THE LEVEL, FOUND THE WAY FILTER_ELEMENTS_BY_CATEGORY FINDS IT - LevelId,
// then the first of these that names a level.
var levelParameterOrder = new[]
{
    BuiltInParameter.FAMILY_LEVEL_PARAM,
    // Version 4: a column's base level.
    BuiltInParameter.FAMILY_BASE_LEVEL_PARAM,
    BuiltInParameter.SCHEDULE_LEVEL_PARAM,
    BuiltInParameter.LEVEL_PARAM,
    BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM,
    BuiltInParameter.RBS_START_LEVEL_PARAM,
};

Func<Element, ElementId> levelOf = e =>
{
    if (e.LevelId != ElementId.InvalidElementId) return e.LevelId;
    foreach (var candidate in levelParameterOrder)
    {
        var p = e.get_Parameter(candidate);
        if (p == null || !p.HasValue || p.StorageType != StorageType.ElementId) continue;
        var held = p.AsElementId();
        if (held == null || held == ElementId.InvalidElementId) continue;
        if (e.Document.GetElement(held) is Level) return held;
    }
    return ElementId.InvalidElementId;
};

// HOW IT ENDED UP, in the names the Properties palette shows.
var kindWords = onLevelPlane
    ? string.Format("work plane-based, on '{0}''s own plane", level.Name)
    : placement == FamilyPlacementType.OneLevelBased
        ? string.Format("level-based, on '{0}'", level.Name)
        : string.Format("{0}, on '{1}'", placement, level.Name);

Func<FamilyInstance, string> described = instance =>
{
    var parts = new List<string>();
    if (onLevelPlane)
        parts.Add(instance.Host == null ? "Host none" : string.Format("Host '{0}'", instance.Host.Name));
    foreach (var id in new[] { BuiltInParameter.FAMILY_LEVEL_PARAM, BuiltInParameter.SCHEDULE_LEVEL_PARAM,
                               BuiltInParameter.INSTANCE_SCHEDULE_ONLY_LEVEL_PARAM })
    {
        var parameter = carried(instance, id);
        if (parameter == null || parameter.StorageType != StorageType.ElementId) continue;
        var held = doc.GetElement(parameter.AsElementId());
        var line = string.Format("{0} '{1}'", parameter.Definition.Name, held == null ? "none" : held.Name);
        if (!parts.Contains(line)) parts.Add(line);
    }
    var height = carried(instance, heightId);
    if (height != null && height.StorageType == StorageType.Double)
        parts.Add(string.Format("{0} {1}", height.Definition.Name, mm(height.AsDouble())));
    return string.Join(", ", parts);
};

var tally = new SortedDictionary<string, int>(StringComparer.Ordinal);
for (var i = 0; i < made.Count; i++)
{
    var instance = made[i];
    var point = askedAt[i];
    var stands = instance.Location as LocationPoint;
    var foundOn = levelOf(instance);

    var off = stands == null ? double.NaN
        : Math.Sqrt(Math.Pow(stands.Point.X - point.X, 2) + Math.Pow(stands.Point.Y - point.Y, 2));
    var rise = stands == null ? double.NaN : standsAt(instance) - levelZ;

    if (stands == null || off > CloseEnough || Math.Abs(standsAt(instance) - point.Z) > CloseEnough
        || foundOn != level.Id)
        throw new InvalidOperationException(string.Format(
            "Revit put '{0}' {1}{2}, where it was asked {3} above '{4}', on it. Nothing this layout "
            + "did is kept", named,
            stands == null ? "where it gives back no point"
                : string.Format("{0} above '{1}' and {2} off on plan", mm(rise), level.Name, mm(off)),
            foundOn == level.Id ? ""
                : foundOn == ElementId.InvalidElementId ? ", on NO level"
                : ", on '" + doc.GetElement(foundOn).Name + "'",
            mm(point.Z - levelZ), level.Name));

    var said = string.Format("{0}, standing {1} above it - {2}", kindWords, mm(rise), described(instance));

    // Its insertion point, said only where it is not where the family stands.
    var insertionGap = stands.Point.Z - standsAt(instance);
    if (Math.Abs(insertionGap) > CloseEnough)
        said += string.Format(", its insertion point {0} {1} that", mm(Math.Abs(insertionGap)),
            insertionGap < 0 ? "below" : "above");
    int had;
    tally[said] = tally.TryGetValue(said, out had) ? had + 1 : 1;
}

// VERSION 4: WHAT REVIT LEFT WITH NO SOLID GEOMETRY UNDOES THE LAYOUT, when a
// structural type was asked (5b-1201). After "Line is too short" or "Can't
// create sweep" Revit leaves an instance with no solid; PLACE_STRUCTURAL_FAMILY
// removed it and counted it failed. Now every one is named and nothing kept.
if (askedKind != "" && made.Count > 0)
{
    var options = new Options();
    options.DetailLevel = ViewDetailLevel.Fine;
    var hollow = new List<string>();
    for (var i = 0; i < made.Count; i++)
    {
        var instance = made[i];
        var hasSolid = false;
        if (instance != null && instance.IsValidObject)
        {
            try
            {
                var geometry = instance.get_Geometry(options);
                if (geometry != null)
                {
                    foreach (var item in geometry)
                    {
                        var solid = item as Solid;
                        if (solid != null && solid.Volume > 0) { hasSolid = true; break; }
                        var nested = item as GeometryInstance;
                        if (nested == null) continue;
                        foreach (var inner in nested.GetInstanceGeometry())
                        {
                            var innerSolid = inner as Solid;
                            if (innerSolid != null && innerSolid.Volume > 0) { hasSolid = true; break; }
                        }
                        if (hasSolid) break;
                    }
                }
            }
            catch { hasSolid = false; }
        }
        if (!hasSolid)
            hollow.Add(string.Format("point {0} ({1:0}, {2:0})", i + 1, askedAt[i].X * 304.8, askedAt[i].Y * 304.8));
    }
    if (hollow.Count > 0)
        throw new InvalidOperationException(string.Format("Revit left {0} placement(s) with no solid geometry "
            + "- {1}. A structural member with no solid is not one, so nothing this layout did is kept",
            hollow.Count, string.Join("; ", hollow)));
}

// VERSION 4: THE TOP, READ BACK - the level and offset each column now
// carries, as an elevation, beside what was asked, and its geometry's top.
// One more than 1 mm out, or on another level, undoes the layout.
if (topLevel != null)
{
    var askedMm = (topLevel.ProjectElevation + offsetFeet) * 304.8;
    var wrong = new List<string>();
    for (var i = 0; i < made.Count; i++)
    {
        var label = string.Format("point {0} ({1:0}, {2:0})", i + 1, askedAt[i].X * 304.8, askedAt[i].Y * 304.8);
        Level readLevel = null;
        var readMm = double.NaN;
        var readTop = made[i].get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM);
        var readOffset = made[i].get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM);
        if (readTop != null) readLevel = doc.GetElement(readTop.AsElementId()) as Level;
        if (readLevel != null && readOffset != null)
            readMm = (readLevel.ProjectElevation + readOffset.AsDouble()) * 304.8;
        var box = made[i].get_BoundingBox(null);
        var geometryTop = box == null ? "" : string.Format(", its geometry reaches {0:0} mm", box.Max.Z * 304.8);
        var reads = double.IsNaN(readMm) ? "nothing" : string.Format("'{0}' + offset = {1:0} mm", readLevel.Name, readMm);
        tops.Add(string.Format("{0} - top asked '{1}' + {2:0} mm = {3:0} mm, reads {4}{5}",
            label, topLevel.Name, offsetFeet * 304.8, askedMm, reads, geometryTop));
        if (readLevel == null || readLevel.Id != topLevel.Id || double.IsNaN(readMm) || Math.Abs(readMm - askedMm) > 1.0)
            wrong.Add(string.Format("{0} reads {1}", label, reads));
    }
    if (wrong.Count > 0)
        throw new InvalidOperationException(string.Format("A top was asked at {0:0} mm on '{1}' and {2} "
            + "column(s) read back otherwise: {3}. Nothing this layout did is kept", askedMm, topLevel.Name,
            wrong.Count, string.Join("; ", wrong)));
}

findings.Add(string.Format("{0} placed{1} on '{2}', {3} point(s) could not take one", placed.Count,
    askedKind == "" ? "" : " as " + wanted, level.Name, failed)
    + (tookNone.Count == 0 ? "" : ": " + string.Join("; ", tookNone.Take(10))
        + (tookNone.Count > 10 ? "; and " + (tookNone.Count - 10) + " more" : "")));
if (turnAsked && made.Count > 0)
    findings.Add(string.Format("Each one turned {0} degrees {1} seen from above, about its own insertion point - "
        + "read back on all {2}", Math.Abs(turnDegrees).ToString("0.##", invariant),
        turnDegrees < 0 ? "clockwise" : "anticlockwise", made.Count));
else if (rotationText.Length > 0 && made.Count > 0)
    findings.Add("A rotation of " + rotationText + " degrees is no turn at all, so none was made");
if (takesTop)
    findings.Add(topLevel != null
        ? string.Format("Top asked for: '{0}' + {1:0} mm. Read back as asked on all {2}", topLevel.Name,
            offsetFeet * 304.8, made.Count)
        : "No top level was asked for, so every top was left as Revit placed it");

readBack = made.Count == 0
    ? "Nothing was placed, so nothing was read back"
    : string.Join(" | ", tally.Select(p => p.Value + " x " + p.Key));
}
