// NOT STANDALONE. Assumes `doc` and `elements` are in scope, and leaves
// `zones`, `spaceCounts`, `outdoorAir`, `settings`, `ignoredOutdoorAir`,
// `notZones` and `findings` behind.
//
// VERSION 2 (2026-12-03, the owner's answer on GitHub issue #922, row
// 5b-225): CHECK, NEVER SET. A zone that carries outdoor air of its own - per
// person, per area or as air changes - while its Space Outdoor Air Option is
// not "From Zone" is named in `ignoredOutdoorAir`, and its line says Revit
// ignores those figures until the option is From Zone. Nothing here changes
// the option: that is a separate request the modeller makes. The option is
// an integer, 0 From Space Type and 1 From Zone, as a probe read it in
// Project1 on 2026-09-25 (row 5b-225) - NEEDS-CHECKING Group RR (RR7) is the
// look on a real model that the reading holds.
//
// VERSION 3 (2026-12-21): THE ZONES OF REVIT 2026 AND 2027 ARE READ TOO. From
// 2026 an HVAC zone can be a system-zone - a GenericZone holding a list of
// spaces - and 2027 makes no other kind. It is not in the older zones' category,
// so version 2 never read one: "0 HVAC zone(s) read", or a selected one named as
// not a zone. They are read now beside the older ones, their spaces from the
// zone's own list; one drawn as a sketch holds no list and says so. All of it is
// reached by name, so nothing changes on 2020 to 2025. Whether an older zone
// also shows up as a GenericZone has not been seen in Revit; an element is read
// once whichever way it is found.
//
// VERSION 4 (2026-12-28, row 5b-2330): a space's number is said ONCE. Revit's own
// Name for a space has its number in it, so version 3 said "1 Office 1".
//
// READ ONLY. Opens no transaction and needs none. CREATE_HVAC_ZONE makes a
// zone; this only says what each one holds.
//
// THE ZONES READ are the HVAC zones among the elements given; with none given,
// every HVAC zone in the model. Anything else handed in is named in `notZones`.
//
// EVERY SETTING IS READ FROM THE ZONE'S OWN PARAMETERS, AS REVIT SHOWS THEM.
// Revit 2026 marked the zone's typed set points, outdoor air and load
// properties obsolete and 2027 removed them (tools/api-surface), so reading
// those properties would compile on six releases and not on the eighth. Every
// parameter the zone carries is read instead, by its name, with the value
// formatted the way the Properties palette formats it - the project's own
// units, Yes or No, a level by its name. That holds on every release, and it
// cannot pick a different meaning for a number than Revit does.
//
// THE OUTDOOR AIR OPTION is said on its own line for every zone: whether the
// zone's own outdoor air figures or the spaces' are the ones used is a setting,
// and a zone's figures written while it is set the other way are kept and not
// used (FRAGMENT-ISSUES row 5b-225). Its value is Revit's own wording, never a
// number turned into words here.
//
// THE SPACES IN EACH ZONE come from Zone.Spaces, present on every release (2027
// marks it obsolete and keeps it). The Default zone - every space no zone was
// given - is said as that; its flag is read BY NAME because Revit 2027 removed
// IsDefaultZone, as TAG_ELEMENTS_IN_VIEW reads it (row 5b-181).

var zones = new List<ElementId>();
var spaceCounts = new Dictionary<ElementId, int>();
var outdoorAir = new Dictionary<ElementId, string>();
var settings = new Dictionary<ElementId, string>();
var ignoredOutdoorAir = new List<ElementId>();
var notZones = new List<ElementId>();
var findings = new List<string>();
var lines = new List<string>();

// VERSION 3: the system-zones that hold a list of spaces - Revit 2026 and
// later. Reached by name, so one source compiles on every release and finds
// nothing before 2026. An electrical load area is a GenericZone as well and is
// left out by its domain.
var genericZone = typeof(Element).Assembly.GetType(typeof(Element).Namespace + ".Analysis.GenericZone");
var readSpaceIds = genericZone == null ? null : genericZone.GetMethod("GetSpaceIds", Type.EmptyTypes);
var readDomainData = genericZone == null ? null : genericZone.GetMethod("GetDomainData", Type.EmptyTypes);
Func<Element, bool> isSystemZone = element =>
{
    if (readSpaceIds == null || readDomainData == null || !genericZone.IsInstanceOfType(element)) return false;
    try
    {
        var domain = readDomainData.Invoke(element, null);
        return domain != null && domain.GetType().Name == "SystemZoneData";
    }
    catch (Exception) { return false; }
};

var zonesCategory = new ElementId(BuiltInCategory.OST_HVAC_Zones);
var toRead = new List<Element>();
if (elements == null || elements.Count == 0)
{
    toRead.AddRange(new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_HVAC_Zones)
        .WhereElementIsNotElementType()
        .ToElements());
    if (readSpaceIds != null)
    {
        try
        {
            foreach (var each in new FilteredElementCollector(doc).OfClass(genericZone).ToElements())
                if (isSystemZone(each) && !toRead.Any(already => already.Id == each.Id)) toRead.Add(each);
        }
        catch (Exception) { }
    }
}
else
{
    foreach (var element in elements)
    {
        if (element == null) continue;
        if ((element.Category != null && element.Category.Id == zonesCategory) || isSystemZone(element))
            toRead.Add(element);
        else
            notZones.Add(element.Id);
    }
}

// VERSION 4 (row 5b-2330): number, then the name alone. Where the Name parameter
// does not answer, Revit's own Name - which has the number in it already.
Func<Space, string> labelOf = one =>
{
    string alone = null;
    try
    {
        var nameParameter = one.get_Parameter(BuiltInParameter.ROOM_NAME);
        if (nameParameter != null) alone = nameParameter.AsString();
    }
    catch (Exception) { alone = null; }
    return (alone == null ? one.Name ?? "" : (one.Number ?? "") + " " + alone).Trim();
};

var defaultSpaces = -1;
foreach (var zone in toRead)
{
    zones.Add(zone.Id);

    bool isDefault = false;
    try
    {
        var flag = zone.GetType().GetProperty("IsDefaultZone");
        if (flag != null) isDefault = (bool)flag.GetValue(zone, null);
    }
    catch { }

    var spaceNames = new List<string>();
    var asZone = zone as Zone;
    try
    {
        if (asZone != null && asZone.Spaces != null)
            foreach (Space space in asZone.Spaces)
                if (space != null)
                    spaceNames.Add(labelOf(space));
    }
    catch { }
    // VERSION 3: a system-zone's spaces are in its own list.
    var systemZone = asZone == null && isSystemZone(zone);
    var noSpaceList = false;
    if (systemZone)
    {
        try
        {
            foreach (var id in (IEnumerable<ElementId>)readSpaceIds.Invoke(zone, null))
            {
                var space = doc.GetElement(id) as Space;
                if (space != null) spaceNames.Add(labelOf(space));
            }
        }
        catch (Exception) { noSpaceList = true; }
    }
    spaceCounts[zone.Id] = spaceNames.Count;
    if (isDefault) defaultSpaces = spaceNames.Count;

    var levelName = "";
    var level = doc.GetElement(zone.LevelId) as Level;
    if (level != null) levelName = level.Name;

    var option = "not carried by this zone";
    var optionParameter = zone.get_Parameter(BuiltInParameter.ZONE_SPACE_OUTDOOR_AIR_OPTION_PARAM);
    if (optionParameter != null && optionParameter.HasValue)
        option = optionParameter.AsValueString() ?? optionParameter.AsInteger().ToString();
    outdoorAir[zone.Id] = option;

    // VERSION 2: outdoor air the zone carries and Revit does not use. The
    // option read as its integer (1 From Zone); a zone with no option, or
    // with it From Zone, is never flagged.
    var ignoredNote = "";
    if (optionParameter != null && optionParameter.HasValue && optionParameter.StorageType == StorageType.Integer
        && optionParameter.AsInteger() != 1)
    {
        var carried = new List<string>();
        foreach (var bip in new[] { BuiltInParameter.ZONE_OUTSIDE_AIR_PER_PERSON_PARAM,
                                    BuiltInParameter.ZONE_OUTSIDE_AIR_PER_AREA_PARAM,
                                    BuiltInParameter.ZONE_OA_RATE_PER_ACH_PARAM })
        {
            try
            {
                var p = zone.get_Parameter(bip);
                if (p == null || !p.HasValue || p.StorageType != StorageType.Double || p.AsDouble() <= 0) continue;
                carried.Add(p.Definition.Name + " " + (p.AsValueString() ?? p.AsDouble().ToString("0.###")));
            }
            catch { }
        }
        if (carried.Count > 0)
        {
            ignoredOutdoorAir.Add(zone.Id);
            ignoredNote = string.Format(" REVIT IGNORES THIS ZONE'S OUTDOOR AIR ({0}) until the option is From Zone - "
                + "nothing was changed; setting the option is a separate request.", string.Join(", ", carried.ToArray()));
        }
    }

    var pairs = new List<string>();
    foreach (Parameter parameter in zone.Parameters)
    {
        if (parameter == null || parameter.Definition == null) continue;
        string value = null;
        try
        {
            if (!parameter.HasValue) value = "(blank)";
            else if (parameter.StorageType == StorageType.String) value = parameter.AsString();
            else if (parameter.StorageType == StorageType.ElementId)
            {
                var target = doc.GetElement(parameter.AsElementId());
                value = target != null ? target.Name : parameter.AsValueString();
            }
            else value = parameter.AsValueString();
            if (value == null && parameter.StorageType == StorageType.Double)
                value = parameter.AsDouble().ToString("0.###") + " (internal units)";
            if (value == null && parameter.StorageType == StorageType.Integer)
                value = parameter.AsInteger().ToString();
        }
        catch { }
        pairs.Add(parameter.Definition.Name + " = " + (string.IsNullOrEmpty(value) ? "(blank)" : value));
    }
    pairs.Sort(StringComparer.OrdinalIgnoreCase);
    settings[zone.Id] = string.Join("; ", pairs);

    lines.Add(string.Format("Zone '{0}' (id {1}){2}{3}: {4} space(s){5}. Outdoor air option: {6}.{8} Settings: {7}",
        zone.Name, zone.Id,
        isDefault ? " - the Default zone, every space no zone was given"
            : noSpaceList ? " - a system-zone drawn as a sketch, so Revit holds no list of its spaces"
            : systemZone ? " - a system-zone" : "",
        string.IsNullOrEmpty(levelName) ? "" : ", level '" + levelName + "'",
        spaceNames.Count,
        spaceNames.Count > 0 ? " - " + string.Join(", ", spaceNames) : "",
        option, settings[zone.Id], ignoredNote));
}

findings.Add(string.Format(
    "{0} HVAC zone(s) read{1}{2}{3}. Nothing was changed",
    zones.Count,
    ignoredOutdoorAir.Count > 0 ? string.Format("; {0} carry outdoor air Revit IGNORES because their outdoor air "
        + "option is not From Zone", ignoredOutdoorAir.Count) : "",
    defaultSpaces >= 0 ? string.Format("; {0} space(s) are in no zone of their own (the Default zone)", defaultSpaces) : "",
    notZones.Count > 0 ? string.Format("; {0} element(s) given are not HVAC zones and were not read", notZones.Count) : ""));
findings.AddRange(lines);
