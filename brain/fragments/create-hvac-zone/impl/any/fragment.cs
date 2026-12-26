// NOT STANDALONE. Assumes `doc`, `zoneName`, `level`, `phase` and `elements` are
// in scope; leaves `zone`, `added`, `movedFromAnotherZone`, `refused` and
// `findings` behind.
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 3 (2026-12-26, row 5b-2334). THE DEFAULT ZONE IS NOT ANOTHER ZONE. Every
// space no zone was given sits in the project's own Default zone, so version 2
// said each new space was TAKEN OUT of a zone. It is left out now; its flag is
// read by name, because Revit 2027 removed it. And WHAT WAS DONE IS IN
// `findings`: "33 space(s) added" stood in `refused`, so a run that worked read as
// refused.
//
// REVIT 2027 REMOVES THE TWO CALLS THIS USES. Checked against 2027's own
// assembly, not assumed: the creation factory has no zone method left, and
// Zone.AddSpaces is gone from the Zone class - while Zone itself, Zone.Spaces
// and Zone.Area remain. Naming either vanished call directly would break the
// 2027 BUILD, and a try/catch does not help because it never runs. So both are
// reached BY NAME, resolved once here. One source, eight releases, and a plain
// reason on 2027. Its newer call, Analysis.GenericZone.CreateSpaceBased, needs a
// zone type that no input here names, so it is not used.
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
    refused.Add("this Revit version has removed the call this tool makes a zone with, and the newer call "
        + "is not used here. The zone has to be made through the Revit interface, under Analyze, "
        + "Spaces and Zones. Nothing was changed");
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
        }
    }
}
