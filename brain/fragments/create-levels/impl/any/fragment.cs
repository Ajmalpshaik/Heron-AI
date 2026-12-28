// NOT STANDALONE. Assumes `doc`, `elevations` and `names` are in scope, and
// leaves `created`, `namedAs`, `elevationOf`, `nameRefused`, `alreadyThere`,
// `skipped`, `refused`, `noViewsMade` and `findings` behind.
//
// VERSION 4 (2026-12-28, FRAGMENT-ISSUES row 5b-2648) - EACH LEVEL HAS ITS OWN
// REASON, AND ITS HEIGHT IN MILLIMETRES. Seen on Revit 2024: with two heights and
// one name the second level took Revit's own next name and no sentence said so;
// a level skipped for its HEIGHT was told as skipped for its name; and
// `alreadyThere` was printed in feet. `skipped` holds both kinds with the level in
// the way, `findings` says what each level made is called, who named it and how
// high it stands, and `alreadyThere` is in millimetres.
//
// VERSION 3 (2026-11-26, D-207, row 5b-1879 item 4) - A NAME ALREADY TAKEN IS
// SKIPPED, THE REST ARE MADE, AND THE ANSWER SAYS WHICH AND WHY. The owner's
// rule for all three datum makers - levels, grids and project reference
// planes - in his words: "Skip it, make the rest, and the skipped one needs to
// inform the user that we skipped because of this." A level whose name a level
// in the project already has, or an earlier level in this same call, is NOT
// made, and `skipped` holds one line for it - the name, the height and which
// level holds the name - in CREATE_PROJECT_REFERENCE_PLANES' words. Version 2
// refused the whole call on one clash. A skipped level is still never made
// first and named after, which is the reason version 2 checked first.
// `refused` now says only that NOTHING was made because every level asked for
// was skipped; null whenever anything was made.
//
// VERSION 2 (2026-11-01) - CREATE_LEVEL MERGED IN, AND THE THREE RULES IT HAD
// THAT VERSION 1 LACKED:
//
//   A NAME ALREADY TAKEN IS REFUSED BEFORE ANYTHING IS CREATED. Every name asked
//   for is checked against the project's levels, and against the other names in
//   the same call, IGNORING CAPITALS - Revit's own rule, so "level 2" clashes
//   with "Level 2". One clash and NOTHING is created, and `refused` says which
//   name, at which height, clashed with which level. Version 1 created the level
//   first and named it second, so a clash left a real level in the model under a
//   name nobody asked for, reported in `nameRefused` afterwards. A level that is
//   never made needs no reporting.
//
//   A LEVEL REVIT WILL NOT MAKE IS NEVER DROPPED. Version 1 wrapped Level.Create
//   in a catch that swallowed the refusal and went on, so four asked for could
//   come back three with nothing said. Now a throw and a null - "Revit declined"
//   - are each recorded against the height asked for, the rest are still tried
//   so every refusal is named, and then the whole job THROWS: nothing is kept,
//   one request is one change, whole or not at all (Article 8).
//
//   NO VIEWS ARE MADE, AND `noViewsMade` SAYS SO. Revit's Level TOOL makes a
//   floor plan and a ceiling plan beside the level; Level.Create makes the
//   level alone. The modeller looks in the Project Browser, finds nothing and
//   concludes it failed. It did not. CREATE_PLAN_VIEW makes the plans.
//
//   NOT CARRIED: CREATE_LEVEL measured a shift between Elevation and
//   ProjectElevation off an existing level and took it off the height before
//   Level.Create. Which of the two is measured from where is FRAGMENT-ISSUES
//   row 5b-180, OPEN and waiting for a real Revit, so this card keeps its own
//   reading below - the height in millimetres straight to Level.Create, read
//   back as ProjectElevation - until that row is settled.
//
// ASSUMES AN OPEN TRANSACTION. It does not start one - Golden Rule 16.
//
// THE NAME CLASH IS THE INTERESTING PART.
//
// A level is CREATED first and NAMED second, so a name Revit refuses leaves a
// real level in the model carrying whatever Revit called it - "Level 7" when
// "Level 3" was asked for. A count hides that completely: the number is right
// and the Project Browser is wrong. Since version 2 a name already taken is
// refused before anything is made (above); a name refused for another reason -
// a character Revit does not allow - still can only be found afterwards, so
// `namedAs` returns what each one is actually called and `nameRefused` names
// the ones that did not take.
//
// READ BACK AS ProjectElevation.
//
// That is the one in the same space as everything else in the model.
// `Elevation` is measured from whatever the level type's base says, so reading
// it back would confirm a number that was never in doubt and miss a survey
// offset entirely.
//
// AN ELEVATION THAT ALREADY HAS A LEVEL IS SKIPPED.
//
// Two levels at the same height is legal and almost never wanted - it makes
// every view range and every "which level is this on" answer ambiguous. It is
// also exactly the shape a RE-RUN of this job takes if nothing guards it.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
// `elevations` is left as it was typed (version 4): the reply prints it back.
var askedMm = elevations == null ? new List<double>() : elevations.ToList();
var heights = askedMm.Select(v => v / MillimetresPerFoot).ToList();

var created = new List<ElementId>();
var namedAs = new Dictionary<ElementId, string>();
var elevationOf = new Dictionary<ElementId, double>();
var nameRefused = new List<ElementId>();
// In MILLIMETRES (version 4), as they were asked for.
var alreadyThere = new List<double>();
// Each level not made, with its own reason: the name taken (version 3, D-207)
// or the height (version 4).
var skipped = new List<string>();
string refused = null;
// Version 4: every level made, its name and its height in millimetres.
var findings = new List<string>();
// Always true, and there to be said out loud (version 2, from CREATE_LEVEL).
var noViewsMade = true;

// Half a millimetre in feet. Two levels closer together than this are the same
// level with rounding on it, not two storeys.
const double SameHeight = 0.0005 / 0.3048;

var existing = new List<double>();
var existingNames = new List<string>();
foreach (var level in new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>())
{
    if (level == null) continue;
    existing.Add(level.ProjectElevation);
    existingNames.Add(level.Name ?? "");
}

// FIRST, EVERYTHING IS DECIDED AND NOTHING IS MADE (version 2). Which heights
// already have a level, and whether any name asked for is taken - by a level in
// the project or by an earlier name in this same call - ignoring capitals.
var planned = new List<int>();
var plannedNames = new List<string>();

for (int i = 0; i < heights.Count; i++)
{
    double wanted = heights[i];

    string standsThere = null;
    for (int e = 0; e < existing.Count && standsThere == null; e++)
    {
        if (Math.Abs(existing[e] - wanted) <= SameHeight) standsThere = "level \"" + existingNames[e] + "\"";
    }
    // A height asked for twice in one call is a level made once.
    foreach (var j in planned)
    {
        if (standsThere == null && Math.Abs(heights[j] - wanted) <= SameHeight)
            standsThere = "another level in this same request";
    }
    if (standsThere != null)
    {
        alreadyThere.Add(askedMm[i]);
        skipped.Add(string.Format("{0} at {1} mm - {2} already stands at that height; not made",
            names == null || i >= names.Count || string.IsNullOrWhiteSpace(names[i])
                ? "A level" : "\"" + names[i].Trim() + "\"",
            Math.Round(askedMm[i], 1), standsThere));
        continue;
    }

    planned.Add(i);

    if (names == null || i >= names.Count || string.IsNullOrWhiteSpace(names[i])) continue;
    var name = names[i].Trim();

    string holder = null;
    foreach (var other in existingNames)
    {
        if (string.Equals(other, name, StringComparison.OrdinalIgnoreCase)) { holder = "level \"" + other + "\""; break; }
    }
    if (holder == null)
    {
        foreach (var other in plannedNames)
        {
            if (string.Equals(other, name, StringComparison.OrdinalIgnoreCase)) { holder = "another level in this same request"; break; }
        }
    }
    if (holder != null)
    {
        // SKIPPED, NEVER MADE (version 3, D-207): the level is taken out of the
        // plan, so its height does not block a later level asked at it either.
        planned.RemoveAt(planned.Count - 1);
        skipped.Add(string.Format("\"{0}\" at {1} mm - {2} already has that name; not made",
            name, Math.Round(askedMm[i], 1), holder));
        continue;
    }
    plannedNames.Add(name);
}

if (skipped.Count > 0 && planned.Count == 0)
{
    // EVERY LEVEL ASKED FOR WAS SKIPPED - so nothing is made, and the answer
    // gives each its own reason: its height, or its name (version 4; version 3
    // said "because its name is taken" of all of them).
    refused = string.Format(
        "NO LEVEL WAS CREATED: every level asked for was skipped - {0}. "
        + "Two levels cannot have one name, capitals or not, and a second level at one height is not made here.",
        string.Join("; ", skipped));
}
else
{
    var declined = new List<string>();

    foreach (var i in planned)
    {
        double wanted = heights[i];

        // A LEVEL REVIT WILL NOT MAKE IS RECORDED, NEVER DROPPED (version 2).
        // Version 1 swallowed the throw here and went on to the next height.
        Level level = null;
        try { level = Level.Create(doc, wanted); }
        catch (Exception failure)
        {
            declined.Add(string.Format("at {0} mm Revit refused: {1}",
                Math.Round(askedMm[i], 1), failure.Message));
            continue;
        }
        if (level == null)
        {
            declined.Add(string.Format("at {0} mm Revit declined to create the level",
                Math.Round(askedMm[i], 1)));
            continue;
        }

        created.Add(level.Id);

        // Read back the height rather than echoing what was asked for.
        var standsAt = "a height that could not be read back";
        try
        {
            elevationOf[level.Id] = level.ProjectElevation;
            standsAt = Math.Round(level.ProjectElevation * MillimetresPerFoot, 1) + " mm";
        }
        catch { }

        if (names == null || i >= names.Count || string.IsNullOrWhiteSpace(names[i]))
        {
            // A NAME NOBODY GAVE IS SAID (version 4): Revit counts on from the
            // last name it holds, which looks like one that was asked for.
            string own = null;
            try { own = level.Name; } catch { }
            if (own != null) namedAs[level.Id] = own;
            findings.Add("Made a level at " + standsAt + " with NO NAME GIVEN for it, so Revit called it "
                + (own == null ? "something that could not be read back" : "\"" + own + "\"") + ".");
            continue;
        }

        var name = names[i].Trim();
        try { level.Name = name; } catch { }

        // Read the name back too. A name that passed the clash check can still
        // be refused for a character Revit does not allow in a name, and a
        // refused name does not throw on every release; either way the level is
        // already in the model under a different one.
        string actual = null;
        try { actual = level.Name; } catch { }
        if (actual != null) namedAs[level.Id] = actual;
        if (actual != name) nameRefused.Add(level.Id);
        findings.Add(actual == name
            ? "Made \"" + name + "\" at " + standsAt + "."
            : "Made a level at " + standsAt + ", but Revit would not take the name \"" + name + "\": it is called "
                + (actual == null ? "something that could not be read back" : "\"" + actual + "\"") + ".");
    }

    if (names != null && names.Count > askedMm.Count)
        findings.Add((names.Count - askedMm.Count) + " name(s) had no height beside them and were not used: "
            + string.Join(", ", names.Skip(askedMm.Count).Select(each => "\"" + each + "\"")) + ".");

    if (declined.Count > 0)
    {
        // ALL OR NOTHING (Article 8). Every height was tried, so every refusal
        // is named; the levels that were made go back with the rest.
        throw new InvalidOperationException(string.Format(
            "Revit would not create {0} of the {1} level(s) asked for, so NOTHING WAS KEPT - one "
            + "request is one change, whole or not at all (Article 8): {2}",
            declined.Count, planned.Count, string.Join("; ", declined)));
    }
}
