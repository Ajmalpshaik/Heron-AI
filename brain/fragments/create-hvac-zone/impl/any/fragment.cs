// NOT STANDALONE. Assumes `doc`, `zoneName`, `level`, `phase`, `elements` and
// `zoneType` are in scope; leaves `zone`, `added`, `movedFromAnotherZone`,
// `refused` and `findings` behind.
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 4 (2026-12-27, row 5b-2334). REVIT 2027 MAKES A ZONE TOO. It made
// nothing there: Revit 2027's own call makes a zone of a zone TYPE, and no input
// named one. `zoneType` does. Its call takes all the spaces at once, so a space
// it would turn away - on another level or phase, or not a Space - is left out
// and named first. What is in the new zone, and what left another one, is READ
// BACK. No zone type given, or a name the project has not got: nothing is made
// and the types there are named. A type is never made or picked here.
// Revit 2020 to 2026 is version 3's to the letter.
//
// VERSION 3 (2026-12-26, row 5b-2334). THE DEFAULT ZONE IS NOT ANOTHER ZONE. Every
// space no zone was given sits in the project's own Default zone, so version 2
// said each new space was TAKEN OUT of a zone. It is left out now; its flag is
// read by name, because Revit 2027 removed it. And WHAT WAS DONE IS IN
// `findings`: "33 space(s) added" stood in `refused`, so a run that worked read as
// refused.
//
// REVIT 2027 REMOVES THE TWO CALLS THE OLDER RELEASES USE. Checked against
// 2027's own assembly, not assumed: the creation factory has no zone method
// left, and Zone.AddSpaces is gone from the Zone class - while Zone itself,
// Zone.Spaces and Zone.Area remain. Naming either vanished call directly would
// break the 2027 BUILD, and a try/catch does not help because it never runs. So
// both are reached BY NAME, resolved once here; 2027's own call,
// GenericZone.CreateSpaceBased, stands under its own #if.
//
// A SPACE BELONGS TO ONE ZONE AND REVIT MOVES IT WITHOUT ASKING. A space already
// in another zone silently leaves it. Reported per space, because the damage is
// to a zone nobody was looking at.
//
// A NEW ZONE REPORTS ZERO AREA. Revit computes it later, so this reports what
// was ADDED and never the zone's area - anything wanting that must ask again in
// a later call.

Element zone = null;
var added = 0;
var movedFromAnotherZone = new List<string>();
var refused = new List<string>();
var findings = new List<string>();

// The project's own Default zone: every space no zone was given.
Func<Element, bool> isTheDefaultZone = candidate =>
{
    try
    {
        var flag = candidate.GetType().GetProperty("IsDefaultZone");
        return flag != null && (bool)flag.GetValue(candidate, null);
    }
    catch (Exception) { return false; }
};

var creationFactory = doc.Create;
var newZoneMethod = creationFactory.GetType().GetMethod("NewZone",
    new[] { typeof(Level), typeof(Phase) });

if (newZoneMethod == null)
{
#if REVIT2027_OR_GREATER
    var newName = (zoneName ?? "").Trim();
    var askedType = (zoneType ?? "").Trim();
    var askedPhase = phase as Phase;

    // Only a type whose zones are made of spaces. The other kind is drawn.
    var spaceTypes = new FilteredElementCollector(doc).OfClass(typeof(SystemZoneElementType))
        .Cast<SystemZoneElementType>()
        .Where(t => t.GeometricDefinition == ZoneGeometricDefinition.Spaces)
        .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
    var typeList = spaceTypes.Count == 0
        ? "This project has no zone type that is made of spaces: make one in Revit first"
        : "The zone types made of spaces here: "
            + string.Join(", ", spaceTypes.Take(20).Select(t => "\"" + t.Name + "\"").ToArray())
            + (spaceTypes.Count > 20 ? ", … and " + (spaceTypes.Count - 20) + " more" : "");
    var chosen = spaceTypes.Where(t => string.Equals((t.Name ?? "").Trim(), askedType,
        StringComparison.OrdinalIgnoreCase)).ToList();

    // Every zone in the project, of both kinds: the names, and which spaces the
    // space-made ones hold now.
    var systemZones = new FilteredElementCollector(doc).OfClass(typeof(GenericZone)).Cast<GenericZone>()
        .Where(z => z.GetDomainData() is SystemZoneData).ToList();
    var sameName = systemZones.Cast<Element>()
        .Concat(new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_HVAC_Zones)
            .WhereElementIsNotElementType())
        .FirstOrDefault(z => string.Equals((z.Name ?? "").Trim(), newName, StringComparison.OrdinalIgnoreCase));

    if (newName.Length == 0)
        refused.Add("Revit 2027 makes no zone without a name. Nothing was changed");
    else if (sameName != null)
        refused.Add(string.Format("There is already an HVAC zone called '{0}' (id {1}), so no zone was made and "
            + "no space was moved. Nothing was changed. Ask again with a name no zone has", sameName.Name, sameName.Id));
    else if (askedPhase == null)
        refused.Add("the phase of the spaces is needed, and what was given is not one. Nothing was changed");
    else if (askedType.Length == 0)
        refused.Add("On Revit 2027 a zone is made of a zone type, and none was named in zoneType. " + typeList
            + ". Nothing was changed");
    else if (chosen.Count != 1)
        refused.Add(string.Format("{0} called '{1}'. {2}. Nothing was changed", chosen.Count == 0
            ? "There is no zone type made of spaces" : "There is more than one zone type", askedType, typeList));
    else
    {
        // The call takes every space at once and turns all of them away for one
        // bad one, so each is looked at first.
        var going = new HashSet<ElementId>();
        foreach (var element in elements)
        {
            var space = element as Space;
            if (space == null)
            {
                refused.Add(string.Format("{0} (id {1}) is not a Space - a room is not a space, and only a "
                    + "space can go in a zone", element.Name, element.Id));
                continue;
            }
            if (space.LevelId != level.Id)
            {
                refused.Add(string.Format("{0} (id {1}) was left out - it is not on {2}, and a zone's spaces "
                    + "are all on its level", space.Name, space.Id, level.Name));
                continue;
            }
            var itsPhase = space.get_Parameter(BuiltInParameter.ROOM_PHASE);
            if (itsPhase != null && itsPhase.AsElementId() != askedPhase.Id)
            {
                refused.Add(string.Format("{0} (id {1}) was left out - it is not in the phase {2}",
                    space.Name, space.Id, askedPhase.Name));
                continue;
            }
            going.Add(space.Id);
        }

        if (going.Count == 0)
            refused.Add("None of what was given can go in the zone, so no zone was made. Nothing was changed");
        else
        {
            var heldBefore = systemZones.Where(z => z.GeometricDefinition == ZoneGeometricDefinition.Spaces)
                .Select(z => new { Zone = z, Ids = z.GetSpaceIds().Where(id => going.Contains(id)).ToList() })
                .Where(h => h.Ids.Count > 0).ToList();
            GenericZone made = null;
            try
            {
                made = GenericZone.CreateSpaceBased(doc, chosen[0].Id, newName, SystemZoneData.Create(),
                    level.Id, going);
            }
            catch (Exception ex)
            {
                refused.Add(string.Format("could not create the zone - {0}. Nothing was changed", ex.Message));
            }

            if (made != null)
            {
                doc.Regenerate();
                zone = made;
                var inIt = new HashSet<ElementId>(made.GetSpaceIds());
                added = going.Count(id => inIt.Contains(id));
                foreach (var id in going.Where(one => !inIt.Contains(one)))
                    refused.Add(string.Format("{0} (id {1}) is NOT in the new zone, though Revit said nothing",
                        doc.GetElement(id).Name, id));

                // Read back, never assumed: does the old zone still hold it?
                var inBoth = 0;
                foreach (var held in heldBefore)
                {
                    var still = new HashSet<ElementId>(held.Zone.GetSpaceIds());
                    foreach (var id in held.Ids)
                    {
                        if (still.Contains(id)) inBoth++;
                        else movedFromAnotherZone.Add(string.Format("{0} (id {1}) LEFT zone '{2}'",
                            doc.GetElement(id).Name, id, held.Zone.Name));
                    }
                }

                findings.Add(string.Format("{0} space(s) added to '{1}', of the zone type '{2}'",
                    added, made.Name, chosen[0].Name));
                if (movedFromAnotherZone.Count > 0)
                    findings.Add(string.Format("{0} space(s) were TAKEN OUT of another zone to be put in this one",
                        movedFromAnotherZone.Count));
                if (inBoth > 0)
                    findings.Add(string.Format("{0} time(s) a space of this zone is still in another zone as well",
                        inBoth));
            }
        }
    }
#else
    refused.Add("this Revit has no call this tool can make a zone with. The zone has to be made through the "
        + "Revit interface, under Analyze, Spaces and Zones. Nothing was changed");
#endif
}
else
{
    var asPhase = phase as Phase;

    // VERSION 2: A NAME ANOTHER ZONE ALREADY HAS IS REFUSED BEFORE ANYTHING IS
    // MADE. On Revit 2020 a second zone took the asked name, so two zones shared
    // it and the only word was Revit's duplicate-name warning, which Heron
    // dismisses (row 5b-1654). Compared ignoring capitals, across the project:
    // Revit's warning is project-wide.
    Element takenBy = null;
    var askedName = (zoneName ?? "").Trim();
    if (askedName.Length > 0)
    {
        foreach (var existingZone in new FilteredElementCollector(doc)
            .OfCategory(BuiltInCategory.OST_HVAC_Zones).WhereElementIsNotElementType())
        {
            if (string.Equals((existingZone.Name ?? "").Trim(), askedName, StringComparison.OrdinalIgnoreCase))
            {
                takenBy = existingZone;
                break;
            }
        }
    }

    if (takenBy != null)
    {
        var takenLevel = doc.GetElement(takenBy.LevelId) as Level;
        refused.Add(string.Format("There is already an HVAC zone called '{0}' (id {1}{2}), so no zone was "
            + "made and no space was moved. Nothing was changed. Ask again with a name no zone has - or, "
            + "to put these spaces in that zone, add them to it in Revit (Analyze > Zone > Edit Zone): "
            + "this tool only makes new zones",
            takenBy.Name, takenBy.Id, takenLevel != null ? ", on " + takenLevel.Name : ""));
    }
    else if (asPhase == null)
    {
        refused.Add("a zone needs a Phase, and what was given is not one. The zone and its spaces must "
            + "share a phase - a mismatch is the usual reason a space is rejected");
    }
    else
    {
        try
        {
            zone = newZoneMethod.Invoke(creationFactory, new object[] { level, asPhase }) as Element;
        }
        catch (Exception ex)
        {
            var reason = ex.InnerException == null ? ex.Message : ex.InnerException.Message;
            refused.Add(string.Format("could not create the zone - {0}", reason));
        }

        if (zone != null)
        {
            if (!string.IsNullOrEmpty(zoneName))
            {
                try { zone.Name = zoneName; }
                catch
                {
                    refused.Add(string.Format("'{0}' is already a zone name here - the zone was created "
                        + "as '{1}'", zoneName, zone.Name));
                }
            }

            var addSpaces = zone.GetType().GetMethod("AddSpaces", new[] { typeof(SpaceSet) });

            if (addSpaces == null)
            {
                refused.Add("the zone was created, but this Revit version has removed the call that "
                    + "adds spaces to it. Add them through the Revit interface");
            }
            else
            {
                foreach (var element in elements)
                {
                    // `Space` comes from the mechanical namespace, which the wrapper imports -
                    // naming it in full would cross the adapter boundary.
                    var space = element as Space;
                    if (space == null)
                    {
                        refused.Add(string.Format("{0} (id {1}) is not a Space - a room is not a space, "
                            + "and only a space can go in a zone", element.Name, element.Id));
                        continue;
                    }

                    // Where it is now, BEFORE the move - afterwards there is
                    // nothing left to read.
                    string previous = null;
                    try
                    {
                        var existing = space.Zone;
                        if (existing != null && existing.Id != zone.Id && !isTheDefaultZone(existing))
                            previous = existing.Name;
                    }
                    catch { }

                    try
                    {
                        var set = new SpaceSet();
                        set.Insert(space);
                        addSpaces.Invoke(zone, new object[] { set });
                        added++;

                        if (previous != null)
                        {
                            movedFromAnotherZone.Add(string.Format("{0} (id {1}) LEFT zone '{2}'",
                                space.Name, space.Id, previous));
                        }
                    }
                    catch (Exception ex)
                    {
                        var reason = ex.InnerException == null ? ex.Message : ex.InnerException.Message;
                        refused.Add(string.Format("{0} (id {1}) was rejected - {2}. A phase that does "
                            + "not match the zone's is the usual cause",
                            space.Name, space.Id, reason));
                    }
                }
            }

            if (movedFromAnotherZone.Count > 0)
            {
                findings.Add(string.Format("{0} space(s) were TAKEN OUT of another zone to be put in this "
                    + "one - Revit allows a space only one zone and moves it without asking",
                    movedFromAnotherZone.Count));
            }

            findings.Insert(0, string.Format("{0} space(s) added. The zone's AREA reads zero until Revit "
                + "recomputes it - do not report that zero as the answer; ask again in a later call",
                added));
            if (!string.IsNullOrWhiteSpace(zoneType))
                findings.Add("zoneType was not used: only Revit 2027 makes a zone of a zone type");
        }
    }
}
