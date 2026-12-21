// NOT STANDALONE. Assumes `doc` and `view` are in scope, and leaves
// `tagTargets`, `linkedTags`, `orphanTags`, `multiTags`, `tagCount` and
// `unresolvedTags` behind.
//
// VERSION 2 (2026-11-24, D-64, row 5b-1909, work-note item WN-7 of issue
// #1005) - A TAG THAT WILL NOT SAY WHAT IT TAGS IS COUNTED, NEVER CALLED AN
// ORPHAN. Version 1 read a target read that threw as no target, so the tag was
// listed in `orphanTags` - "pointing at nothing" - a failed read answered as a
// no (D-52). `unresolvedTags` lists each such tag instead, in neither
// `orphanTags` nor `tagTargets`. On a model where every read answers, every
// output reads as version 1's.
//
// VERSION 3 (2026-12-21) - ROOM, SPACE AND AREA TAGS ARE READ TOO. They are not
// IndependentTags - each is a SpatialElementTag - so versions 1 and 2 never saw
// one: a room tag on a linked room, or one left showing a question mark, was in
// no output at all. FIND_UNTAGGED_ELEMENTS learned the same. A room tag names its
// room and its link (RoomTag.TaggedRoomId); a space or area tag only ever tags
// this model. IsOrphaned is Revit's own word that a tag has lost its target.
//
// READ ONLY. Opens no transaction and needs none.
//
// THE LINK-AWARE ACCESSOR, NOT THE LOCAL ONE.
//
// The local accessor returns only targets in THIS document. On an MEP job the
// architecture is a link, so every room tag and door tag comes back as an
// empty set - not an error, just nothing - and the report says the sheet has
// no tags on the very elements a coordination sheet exists to annotate. The
// link-aware form carries the pair (which link, which element inside it),
// which is what makes a linked target reportable at all.
//
// THE VERSION SPLIT IS A COMPILE-TIME ONE AND HAS TO BE.
//
// Before 2022 a tag pointed at exactly one element and the API was a property.
// From 2022 it can point at several and that property was REMOVED. Naming
// either directly picks a side and stops the fragment compiling on the other -
// and a try/catch cannot help, because a missing member fails the compile, not
// the run.
//
// HOW A LINKED TARGET IS TOLD FROM A LOCAL ONE.
//
// The pair carries an invalid link id when the target is in this document.
// That is the only reliable test: the two id spaces are unrelated, so reading
// the host id of a linked pair credits the tag to whatever element in this
// model happens to share that number.

var tagTargets = new Dictionary<ElementId, IList<ElementId>>();
var linkedTags = new Dictionary<ElementId, string>();
var orphanTags = new List<ElementId>();
var multiTags = new List<ElementId>();
// VERSION 2 (D-64): tags whose targets Revit would not give.
var unresolvedTags = new List<ElementId>();

var tags = new FilteredElementCollector(doc, view.Id)
    .OfClass(typeof(IndependentTag))
    .WhereElementIsNotElementType()
    .Cast<IndependentTag>()
    .ToList();

// The other family of tags (version 3) - rooms, spaces and areas.
var spatialTags = new List<SpatialElementTag>();
foreach (var category in new[] { BuiltInCategory.OST_RoomTags, BuiltInCategory.OST_MEPSpaceTags,
                                 BuiltInCategory.OST_AreaTags })
    foreach (var element in new FilteredElementCollector(doc, view.Id)
        .OfCategory(category).WhereElementIsNotElementType())
    {
        var spatialTag = element as SpatialElementTag;
        if (spatialTag != null) spatialTags.Add(spatialTag);
    }

int tagCount = tags.Count + spatialTags.Count;

// Link names resolved once. A report that says "the target is in link 418291"
// is not a report anybody can act on.
var linkNames = new Dictionary<ElementId, string>();
foreach (var link in new FilteredElementCollector(doc)
             .OfClass(typeof(RevitLinkInstance))
             .WhereElementIsNotElementType())
{
    string name = "(unnamed link)";
    try { if (!string.IsNullOrEmpty(link.Name)) name = link.Name; } catch { }
    linkNames[link.Id] = name;
}

foreach (var tag in tags)
{
    var targets = new List<ElementId>();
    var links = new List<string>();

#if REVIT2020 || REVIT2021
    // One target, one property. The pair still has to be split, because a tag
    // into a link is exactly as common here as it is later.
    LinkElementId pair = null;
    try { pair = tag.TaggedElementId; } catch { unresolvedTags.Add(tag.Id); continue; }
    if (pair != null)
    {
        ElementId linkId = pair.LinkInstanceId;
        ElementId targetId = pair.LinkedElementId != ElementId.InvalidElementId
            ? pair.LinkedElementId
            : pair.HostElementId;

        if (targetId != null && targetId != ElementId.InvalidElementId)
        {
            targets.Add(targetId);
            if (linkId != null && linkId != ElementId.InvalidElementId)
                links.Add(linkNames.ContainsKey(linkId) ? linkNames[linkId] : "(unknown link)");
        }
    }
#else
    // 2022 onwards. Several targets are legitimate and every one of them is a
    // real annotation - taking the first would report the rest as untagged and
    // have somebody add a second tag over one that already reads correctly.
    ICollection<LinkElementId> pairs = null;
    try { pairs = tag.GetTaggedElementIds(); } catch { unresolvedTags.Add(tag.Id); continue; }
    if (pairs != null)
    {
        foreach (var pair in pairs)
        {
            if (pair == null) continue;
            ElementId linkId = pair.LinkInstanceId;
            ElementId targetId = pair.LinkedElementId != ElementId.InvalidElementId
                ? pair.LinkedElementId
                : pair.HostElementId;

            if (targetId == null || targetId == ElementId.InvalidElementId) continue;
            targets.Add(targetId);
            if (linkId != null && linkId != ElementId.InvalidElementId)
                links.Add(linkNames.ContainsKey(linkId) ? linkNames[linkId] : "(unknown link)");
        }
    }
#endif

    if (targets.Count == 0)
    {
        // Still drawing on the sheet, pointing at nothing. This is the finding.
        orphanTags.Add(tag.Id);
        continue;
    }

    tagTargets[tag.Id] = targets;
    if (targets.Count > 1) multiTags.Add(tag.Id);
    if (links.Count > 0) linkedTags[tag.Id] = string.Join(", ", links.Distinct().ToArray());
}

foreach (var spatialTag in spatialTags)
{
    ElementId targetId = ElementId.InvalidElementId;
    ElementId linkId = ElementId.InvalidElementId;
    try
    {
        if (!spatialTag.IsOrphaned)
        {
            var roomTag = spatialTag as RoomTag;
            var spaceTag = spatialTag as SpaceTag;
            var areaTag = spatialTag as AreaTag;
            if (roomTag != null)
            {
                var pair = roomTag.TaggedRoomId;
                if (pair != null)
                {
                    linkId = pair.LinkInstanceId;
                    targetId = pair.LinkedElementId != ElementId.InvalidElementId
                        ? pair.LinkedElementId
                        : pair.HostElementId;
                }
            }
            else if (spaceTag != null && spaceTag.Space != null) targetId = spaceTag.Space.Id;
            else if (areaTag != null && areaTag.Area != null) targetId = areaTag.Area.Id;
        }
    }
    catch { unresolvedTags.Add(spatialTag.Id); continue; }

    if (targetId == null || targetId == ElementId.InvalidElementId)
    {
        orphanTags.Add(spatialTag.Id);
        continue;
    }

    tagTargets[spatialTag.Id] = new List<ElementId> { targetId };
    if (linkId != null && linkId != ElementId.InvalidElementId)
        linkedTags[spatialTag.Id] = linkNames.ContainsKey(linkId) ? linkNames[linkId] : "(unknown link)";
}
