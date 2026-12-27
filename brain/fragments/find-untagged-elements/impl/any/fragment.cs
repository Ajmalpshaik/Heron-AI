// NOT STANDALONE. Assumes `doc`, `view` and `elements` are in scope; leaves
// `elements` (the untagged ones this view shows), `alreadyTagged`, `notShown`,
// `hiddenTags` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// COLLECTED ONCE FOR THE VIEW, NOT ASKED PER ELEMENT. A view with two thousand
// elements would otherwise mean two thousand collector passes, and the cost of
// this check is what decides whether anybody runs it before issuing.
//
// THERE IS NO ONE ACCESSOR THAT SPANS 2020 TO 2027, AND THE COMPILER IS WHAT
// ESTABLISHED THAT RATHER THAN ANY DOCUMENTATION.
//
//   TaggedElementId            2020 to 2026. REMOVED IN 2027
//   GetTaggedLocalElementIds   ADDED IN 2022, with multi-reference tags
//
// The overlap is 2022-2026 and neither covers the whole span. The first
// version of this fragment used TaggedElementId for all eight releases,
// compiled clean on 2020 and 2022, and failed on 2027 - which is precisely the
// "worked in 2020, errors on the new one" class this gate exists to catch, and
// it would otherwise have been found by the owner mid-job.
//
// So the split is by compile symbol, which is this repository's existing
// pattern for a version difference (Directory.Build.props defines REVIT2020
// through REVIT2027).
//
// >> A NOTE FOR WHOEVER BUILDS THE EXECUTOR (D-28, unbuilt): this fragment
// >> REQUIRES the in-process Roslyn compilation to define the same REVIT20xx
// >> symbol that MSBuild does. It is the first fragment in the library to
// >> depend on one. A Roslyn host that defines no symbols will take the #else
// >> branch and fail to compile on 2020 and 2021 - silently, and only there.
//
// A TAG POINTING INTO A LINKED MODEL IS NOT A TAG ON THIS ELEMENT.
// `LinkElementId` carries both a host id and a linked id, and reading the host
// id blindly would credit a tag on a linked duct to a duct in this model that
// happens to share an id. The two id spaces are unrelated, so only tags whose
// host id is real are counted.
//
// VERSION 2 (2026-12-03, row 5b-213 - the owner's answer on GitHub issue
// #923: teach this read room tags, and space and area tags, rather than build
// a second one). A ROOM, SPACE OR AREA TAG IS NOT AN IndependentTag - it is a
// SpatialElementTag - so version 1 read every tagged room as untagged, and
// "which rooms are not tagged" was answered wrongly. The three are collected
// by CATEGORY in the same view and cast, which needs no assumption about
// which of these classes Revit's class filter accepts. A room tag on a room in a LINKED model
// has no local room (TaggedLocalRoomId is InvalidElementId) and is skipped,
// by the rule above. Space and area tags tag only this model's own.
//
// VERSION 3 (row 5b-2501). WHAT THE VIEW DOES NOT SHOW IS NOT MISSING A TAG.
// Every duct of a model asked about one plan came back as 1,016 without a tag,
// nearly all of them on other floors. What is handed on is now only what this
// view shows; the rest is counted in `notShown`, and `findings` says both
// numbers. Shown is what Revit's own collector for the view gives back. A room,
// a space, an area or a zone is also taken as shown on the plan of its own
// level, unless its category is turned off there. Version 3 counted them with
// the category off too, and on Revit 2024 that gave 7 of the 18 spaces a plan
// shows with it on - neither all nor none. Off is not shown, as for a duct.
// Something this view shows a tag on is tagged, as before. A space
// of a lower level whose height reaches the plan is shown there too, and counted:
// seen on Revit 2024, three of them on one plan.
//
// VERSION 4 (row 5b-2543). A TAG THE VIEW HIDES IS STILL A TAG. The view's own
// collector leaves out a tag whose category is turned off or that was hidden by
// hand, so its duct came back as untagged here while TAG_ELEMENTS_IN_VIEW, which
// also reads the tags the view owns, called it tagged. Both read the same now,
// and `findings` says how many tags are hidden, because the drawing looks bare.

var alreadyTagged = new List<ElementId>();
var remaining = new List<Element>();
var notShown = 0;
var hiddenTags = 0;
var findings = new List<string>();

// The working sets live inside this block, so they are not in the answer.
{
var tagged = new HashSet<ElementId>();
var withShownTag = new HashSet<ElementId>();

// VERSION 4: twice over the same three kinds of tag - the ones this view shows,
// then every one it owns, which adds only those it does not show.
foreach (var shownTags in new[] { true, false })
{
Func<FilteredElementCollector> tagsHere = () => shownTags
    ? new FilteredElementCollector(doc, view.Id)
    : new FilteredElementCollector(doc).WherePasses(new ElementOwnerViewFilter(view.Id));

foreach (var tag in tagsHere()
    .OfClass(typeof(IndependentTag))
    .Cast<IndependentTag>())
{
#if REVIT2020 || REVIT2021
    // The only accessor these two releases have. A tag into a link has
    // InvalidElementId as its HOST id: skipped rather than recorded, because
    // crediting it would report an element tagged when nothing in this model
    // points at it, and it would be issued untagged.
    var target = tag.TaggedElementId;
    if (target == null) continue;
    if (target.HostElementId == null) continue;
    if (target.HostElementId == ElementId.InvalidElementId) continue;

    tagged.Add(target.HostElementId);
#else
    // 2022 onwards. One tag can reference SEVERAL elements, so every id it
    // carries counts as tagged - a multi-reference tag genuinely tags all of
    // them, and taking only the first would report the rest untagged and have
    // somebody add a second tag on top of one that already reads correctly.
    // This accessor returns LOCAL ids only, so the linked-model case above is
    // handled by the API rather than needing the guard.
    foreach (var id in tag.GetTaggedLocalElementIds())
    {
        if (id == null || id == ElementId.InvalidElementId) continue;
        tagged.Add(id);
    }
#endif
}

// VERSION 2 (row 5b-213). Room, space and area tags, by category in this view.
foreach (var element in tagsHere()
    .OfCategory(BuiltInCategory.OST_RoomTags).WhereElementIsNotElementType())
{
    var roomTag = element as RoomTag;
    if (roomTag == null) continue;
    var roomId = roomTag.TaggedLocalRoomId;
    if (roomId == null || roomId == ElementId.InvalidElementId) continue;
    tagged.Add(roomId);
}

foreach (var element in tagsHere()
    .OfCategory(BuiltInCategory.OST_MEPSpaceTags).WhereElementIsNotElementType())
{
    var spaceTag = element as SpaceTag;
    if (spaceTag == null || spaceTag.Space == null) continue;
    tagged.Add(spaceTag.Space.Id);
}

foreach (var element in tagsHere()
    .OfCategory(BuiltInCategory.OST_AreaTags).WhereElementIsNotElementType())
{
    var areaTag = element as AreaTag;
    if (areaTag == null || areaTag.Area == null) continue;
    tagged.Add(areaTag.Area.Id);
}

if (shownTags) withShownTag.UnionWith(tagged);
}

// VERSION 3: everything this view shows, read once.
var shownHere = new HashSet<ElementId>(
    new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType().ToElementIds());

Level planLevel = null;
try { planLevel = view.GenLevel; } catch (Exception) { }
var plan = view as ViewPlan;

// A placed room, space, area or zone on this plan's own level - an area only on
// a plan of its own area scheme.
Func<Element, bool> onThisPlan = element =>
{
    if (planLevel == null || !(element is SpatialElement || element is Zone)) return false;
    try
    {
        if (element is SpatialElement && element.Location == null) return false;
        var area = element as Area;
        if (area != null && (plan == null || plan.AreaScheme == null || area.AreaScheme == null
            || plan.AreaScheme.Id != area.AreaScheme.Id)) return false;
        return element.LevelId == planLevel.Id;
    }
    catch (Exception) { return false; }
};

// VERSION 4: A CATEGORY TURNED OFF IN THIS VIEW IS NOT SHOWN, whatever its level,
// and it is named: asked once for each category.
var offHere = new List<string>();
var turnedOff = new Dictionary<ElementId, bool>();
Func<Element, bool> isOff = element =>
{
    if (element.Category == null) return false;
    bool off;
    if (turnedOff.TryGetValue(element.Category.Id, out off)) return off;
    try { off = view.GetCategoryHidden(element.Category.Id); }
    catch (Exception) { off = false; }
    turnedOff[element.Category.Id] = off;
    if (off) offHere.Add(element.Category.Name);
    return off;
};

// The untagged set REPLACES `elements`, which is deliberate: it is what the
// next step acts on, and it is the name every action in this library consumes.
// Read the incoming list first, then rebind - the two cannot be the same object
// while it is being walked.
foreach (var element in elements)
{
    if (element == null) continue;

    if (withShownTag.Contains(element.Id)) alreadyTagged.Add(element.Id);
    else if (!shownHere.Contains(element.Id) && (isOff(element) || !onThisPlan(element))) notShown++;
    else if (tagged.Contains(element.Id))
    {
        alreadyTagged.Add(element.Id);
        hiddenTags++;
    }
    else remaining.Add(element);
}

findings.Add(string.Format("{0} shown in '{1}' without a tag; {2} already tagged there{3}", remaining.Count, view.Name,
    alreadyTagged.Count,
    notShown > 0 ? string.Format("; {0} not shown in this view and not counted", notShown) : ""));
if (offHere.Count > 0)
    findings.Add(string.Format("Turned off in '{0}': {1}. None of these is shown there, so none is counted as missing a tag",
        view.Name, string.Join(", ", offHere)));
if (hiddenTags > 0)
    findings.Add(string.Format("{0} of those already tagged carry a tag that '{1}' does not show - its category is "
        + "turned off there or it was hidden - so they look untagged on the drawing", hiddenTags, view.Name));
}

elements = remaining;
