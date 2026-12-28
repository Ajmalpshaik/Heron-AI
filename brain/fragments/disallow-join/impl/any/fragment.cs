// NOT STANDALONE. Assumes `doc`, `elements`, `whichEnd` and `allowJoin` are in
// scope, and leaves `changed`, `wasPinned`, `unsupported`, `refused` and
// `refusedWhy` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// A PINNED ELEMENT REFUSES WITHOUT SAYING SO.
//
// The join calls do not throw on a pinned wall. They return normally and
// change nothing - so the script reports success and the model is untouched,
// which reads as a Revit bug rather than as a pin. Pinned elements are
// unpinned, changed, and pinned back, and the count is reported because
// otherwise nothing about this is visible.
//
// TWO FAMILIES OF CALL, NO SHARED ONE.
//
// Walls have their own join utilities and structural framing has different
// ones. There is no common method, so anything that is neither is named as
// unsupported. A mixed selection is the normal input, and "nothing happened"
// is not an answer to it.
//
// THE END NUMBERS ARE THE LOCATION CURVE'S, NOT THE SCREEN'S.
//
// End 0 is where the element was started and end 1 where it was finished.
// Which of those is the corner somebody is pointing at depends on how it was
// drawn, and nothing shows it - so both is the answer that matches what people
// mean.
//
// READ THE STATE BACK.
//
// Each end is asked afterwards whether the join is allowed, and only a state
// that actually matches what was asked for counts as changed.
//
// VERSION 2 (row 5b-2341) - AN END IT DOES NOT KNOW IS REFUSED. Any other word
// was taken as both ends, so "left" changed the far corner too. Empty is still
// both, as it was. Every id in `refused` has its reason in `refusedWhy`, and a
// pin that would not go back on is said there too.

// VERSION 5 (row 5b-2571): what is neither a wall nor framing has its reason in
// `refusedWhy`, and with nothing else handed in it is in `refused` as well.

int changed = 0;
var wasPinned = new List<ElementId>();
var unsupported = new List<ElementId>();
var refused = new List<ElementId>();

var reasons = new List<string>();
string ends = (whichEnd ?? "").Trim().ToLowerInvariant();
bool knownEnd = ends == "" || ends == "both" || ends == "both ends" || ends == "start" || ends == "end";
if (!knownEnd) reasons.Add("\"" + whichEnd + "\" is not start, end or both, so NOTHING WAS CHANGED");
bool doStart = ends != "end";
bool doFinish = ends != "start";

foreach (var element in elements)
{
    if (element == null) continue;
    if (!knownEnd) { refused.Add(element.Id); continue; }

    var wall = element as Wall;
    var framing = element as FamilyInstance;
    bool isFraming = false;
    if (wall == null && framing != null)
    {
        try
        {
            isFraming = framing.Category != null &&
                        framing.Category.Id == new ElementId(BuiltInCategory.OST_StructuralFraming);
        }
        catch { }
    }

    if (wall == null && !isFraming) { unsupported.Add(element.Id); continue; }

    bool pinned = false;
    try { pinned = element.Pinned; } catch { }
    // VERSION 4. Revit 2024 reads Pinned as true on a member of a group, and will
    // not unpin it. The group is asked first, so no pin is tried, listed or named.
    if (pinned && element.GroupId != null && !element.GroupId.Equals(ElementId.InvalidElementId))
    {
        refused.Add(element.Id);
        reasons.Add(element.Id + ": it is in a group (id " + element.GroupId + "), so change it in "
            + "Edit Group, or ungroup it (UNGROUP_ELEMENTS) and run this again");
        continue;
    }
    if (pinned)
    {
        wasPinned.Add(element.Id);
        try { element.Pinned = false; }
        catch (Exception ex)
        {
            refused.Add(element.Id);
            reasons.Add(element.Id + ": it is pinned and Revit would not unpin it - " + ex.Message);
            continue;
        }
    }

    bool everyEndTook = true;
    Action<int, string> endFailed = (end, why) =>
    {
        everyEndTook = false;
        reasons.Add(element.Id + " at its " + (end == 0 ? "start" : "end") + ": " + why);
    };

    for (int end = 0; end <= 1; end++)
    {
        if (end == 0 && !doStart) continue;
        if (end == 1 && !doFinish) continue;

        try
        {
            if (wall != null)
            {
                if (allowJoin) WallUtils.AllowWallJoinAtEnd(wall, end);
                else WallUtils.DisallowWallJoinAtEnd(wall, end);
            }
            else
            {
                if (allowJoin) StructuralFramingUtils.AllowJoinAtEnd(framing, end);
                else StructuralFramingUtils.DisallowJoinAtEnd(framing, end);
            }
        }
        catch (Exception ex) { endFailed(end, "Revit refused - " + ex.Message); continue; }

        // What the model says now, not what was asked for.
        bool allowedNow = true;
        try
        {
            allowedNow = wall != null
                ? WallUtils.IsWallJoinAllowedAtEnd(wall, end)
                : StructuralFramingUtils.IsJoinAllowedAtEnd(framing, end);
        }
        catch (Exception ex) { endFailed(end, "the join could not be read back - " + ex.Message); continue; }

        if (allowedNow != allowJoin) endFailed(end, "Revit took the change and the join still reads as it was");
    }

    // Back as it was found. A pin is somebody's decision and this is not the
    // fragment that revisits it.
    if (pinned)
    {
        try { element.Pinned = true; }
        catch (Exception ex) { reasons.Add(element.Id + ": it was pinned before and Revit would not pin it again - " + ex.Message); }
    }

    if (everyEndTook) changed++;
    else refused.Add(element.Id);
}

if (unsupported.Count > 0)
{
    reasons.Add(string.Join(", ", unsupported.Take(10)) + (unsupported.Count > 10 ? " and "
        + (unsupported.Count - 10) + " more" : "") + ": neither a wall nor structural framing, so it "
        + "has no end join to set");
    if (changed == 0 && refused.Count == 0) refused.AddRange(unsupported);
}

var refusedWhy = string.Join("  ||  ", reasons);
