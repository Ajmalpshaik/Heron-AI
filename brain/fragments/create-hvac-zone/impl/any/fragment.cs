// NOT STANDALONE. Assumes `doc`, `zoneName`, `level`, `phase`, `elements`,
// `zoneType` and `addToExisting` are in scope; leaves `zone`, `added`,
// `movedFromAnotherZone`, `refused` and `findings` behind.
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 5 (2026-12-28, row 5b-3055). NO SPACE TO ADD, NO ZONE. Given walls, version 4
// refused each one and still kept an empty zone (Revit 2024). What was given is looked
// at first now, and a zone no space went into is taken back: `zone` is empty and the
// answer reads REFUSED. AND A ZONE THAT IS THERE CAN TAKE THEM: with `addToExisting` true
// the spaces go into the zone of that name on the level and of the phase given; version
// 4 sent the modeller to Edit Zone. A space in it already is said to be, and one that
// leaves another zone is named with it, as before. How many went in is read back.
//
// VERSION 4 (2026-12-27, row 5b-2334). REVIT 2027 MAKES A ZONE TOO. It made
// nothing there: Revit 2027's own call makes a zone of a zone TYPE, and no input
// named one. `zoneType` does. Its call takes all the spaces at once, so a space
// it would turn away - on another level or phase, or not a Space - is left out
// and named first. What is in the new zone, and what left another one, is READ
// BACK. No zone type given, or a name the project has not got: nothing is made
// and the types there are named. A type is never made or picked here.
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
// both are reached BY NAME, resolved once here; 2027's own calls,
// GenericZone.CreateSpaceBased and GenericZone.AddSpaces, stand under their own #if.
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

// WHAT IS WORKED WITH STAYS IN THIS BLOCK; at the top of the script it was printed.
{
    var askedName = (zoneName ?? "").Trim();
    var askedPhase = phase as Phase;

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
    Func<Element, string> levelNameOf = candidate =>
    {
        var its = doc.GetElement(candidate.LevelId) as Level;
        return its == null ? "" : its.Name;
    };
    Func<Exception, string> reasonOf = failure =>
        ((failure.InnerException ?? failure).Message ?? "").Split('\n')[0].Trim().TrimEnd('.');

    // The spaces among what was given, each once. Looked at before anything is made.
    Func<List<Space>> spacesGiven = () =>
    {
        var spaces = new List<Space>();
        foreach (var element in elements)
        {
            if (element == null) continue;
            // `Space` comes from the mechanical namespace, which the wrapper imports -
            // naming it in full would cross the adapter boundary.
            var space = element as Space;
            if (space == null)
                refused.Add(string.Format("{0} (id {1}) is not a Space - a room is not a space, and only a "
                    + "space can go in a zone", element.Name, element.Id));
            else if (!spaces.Any(each => each.Id == space.Id)) spaces.Add(space);
        }
        return spaces;
    };
    Action<List<Space>, string> sayAlreadyIn = (inIt, name) =>
    {
        if (inIt.Count > 0)
            findings.Add(string.Format("{0} space(s) were in the zone '{1}' already and were left there: {2}{3}", inIt.Count, name,
                string.Join(", ", inIt.Take(10).Select(s => s.Name + " (id " + s.Id + ")")),
                inIt.Count > 10 ? " and " + (inIt.Count - 10) + " more" : ""));
    };

    // THE NAME IS THERE AND WAS NOT ASKED FOR AS SUCH: refused, with the way to use it.
    Action<Element> refuseTheName = there => refused.Add(string.Format("There is already an HVAC zone called '{0}' "
        + "(id {1}{2}), so no zone was made and no space was moved. Nothing was changed. Ask again with a name no zone "
        + "has, or with addToExisting=true to put these spaces in that zone", there.Name, there.Id,
        levelNameOf(there).Length > 0 ? ", on " + levelNameOf(there) : ""));

    // THE ZONE THAT IS TO TAKE THEM: of that name, on this level and of this phase, and one
    // only. `whyNot` says for one zone why it cannot, or nothing. Null, and why, when none does.
    Func<List<Element>, List<Element>, Func<Element, string>, Element> zoneToAddTo = (all, named, whyNot) =>
    {
        if (askedName.Length == 0)
            refused.Add("addToExisting needs the name of the zone in zoneName. Nothing was changed");
        else if (named.Count == 0)
        {
            var here = all.Where(z => z.LevelId == level.Id && !isTheDefaultZone(z)).Select(z => "'" + z.Name + "'")
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            refused.Add(string.Format("There is no HVAC zone called '{0}' to add these spaces to. {1}. Nothing was changed. "
                + "Leave addToExisting out to make a new zone of that name", askedName, here.Count == 0
                ? "No zone stands on " + level.Name
                : "The zones on " + level.Name + ": " + string.Join(", ", here.Take(20)) + (here.Count > 20 ? " and " + (here.Count - 20) + " more" : "")));
        }
        else
        {
            var able = named.Where(z => whyNot(z).Length == 0).ToList();
            if (able.Count == 1) return able[0];
            refused.Add(able.Count > 1
                ? string.Format("{0} zones on {1} are called '{2}' (id {3}), so which one is meant is not known. Nothing was changed",
                    able.Count, level.Name, askedName, string.Join(", ", able.Select(z => z.Id.ToString())))
                : string.Format("The zone '{0}' cannot take these spaces: {1}. Nothing was changed", askedName,
                    string.Join("; ", named.Take(10).Select(z => "id " + z.Id + " " + whyNot(z)))));
        }
        return null;
    };
    Func<Element, string> notOnThisLevel = candidate => candidate.LevelId == level.Id ? "" : "is on "
        + (levelNameOf(candidate).Length > 0 ? levelNameOf(candidate) : "a level that could not be read") + ", not on " + level.Name;

    var creationFactory = doc.Create;
    var newZoneMethod = creationFactory.GetType().GetMethod("NewZone",
        new[] { typeof(Level), typeof(Phase) });

    if (newZoneMethod == null)
    {
#if REVIT2027_OR_GREATER
        var askedType = (zoneType ?? "").Trim();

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
        var allZones = systemZones.Cast<Element>()
            .Concat(new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_HVAC_Zones)
                .WhereElementIsNotElementType())
            .GroupBy(z => z.Id).Select(z => z.First()).ToList();
        var sameNamed = allZones.Where(z => string.Equals((z.Name ?? "").Trim(), askedName,
            StringComparison.OrdinalIgnoreCase)).ToList();

        // The phase of a zone made of spaces is its spaces' own.
        Func<Element, string> whyNot = candidate =>
        {
            var made = candidate as GenericZone;
            if (made == null) return "is a zone of the older kind, which Revit 2027 adds no space to";
            if (made.GeometricDefinition != ZoneGeometricDefinition.Spaces) return "is drawn, and is not made of spaces";
            if (notOnThisLevel(candidate).Length > 0) return notOnThisLevel(candidate);
            foreach (var id in made.GetSpaceIds())
            {
                var held = doc.GetElement(id);
                var itsPhase = held == null ? null : held.get_Parameter(BuiltInParameter.ROOM_PHASE);
                if (itsPhase != null && itsPhase.AsElementId() != askedPhase.Id)
                    return "holds spaces of another phase than " + askedPhase.Name;
            }
            return "";
        };

        GenericZone target = null;
        if (askedName.Length == 0 && !addToExisting)
            refused.Add("Revit 2027 makes no zone without a name. Nothing was changed");
        else if (sameNamed.Count > 0 && !addToExisting)
            refuseTheName(sameNamed[0]);
        else if (askedPhase == null)
            refused.Add("the phase of the spaces is needed, and what was given is not one. Nothing was changed");
        else if (addToExisting && (target = zoneToAddTo(allZones, sameNamed, whyNot) as GenericZone) == null)
        {
            // Said by zoneToAddTo.
        }
        else if (target == null && askedType.Length == 0)
            refused.Add("On Revit 2027 a zone is made of a zone type, and none was named in zoneType. " + typeList
                + ". Nothing was changed");
        else if (target == null && chosen.Count != 1)
            refused.Add(string.Format("{0} called '{1}'. {2}. Nothing was changed", chosen.Count == 0
                ? "There is no zone type made of spaces" : "There is more than one zone type", askedType, typeList));
        else
        {
            // The call takes every space at once and turns all of them away for one
            // bad one, so each is looked at first.
            var going = new HashSet<ElementId>();
            var inItNow = new HashSet<ElementId>(target == null ? new List<ElementId>() : target.GetSpaceIds());
            var alreadyIn = new List<Space>();
            foreach (var space in spacesGiven())
            {
                if (inItNow.Contains(space.Id)) { alreadyIn.Add(space); continue; }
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

            if (going.Count == 0 && alreadyIn.Count == 0)
                refused.Add("None of what was given can go in the zone, so " + (target == null ? "no zone was made"
                    : "none was added to '" + target.Name + "'") + ". Nothing was changed");
            else if (going.Count > 0)
            {
                var heldBefore = systemZones.Where(z => z.GeometricDefinition == ZoneGeometricDefinition.Spaces
                        && (target == null || z.Id != target.Id))
                    .Select(z => new { Zone = z, Ids = z.GetSpaceIds().Where(id => going.Contains(id)).ToList() })
                    .Where(h => h.Ids.Count > 0).ToList();
                using (var attempt = new SubTransaction(doc))
                {
                    attempt.Start();
                    GenericZone made = target;
                    try
                    {
                        if (made == null)
                            made = GenericZone.CreateSpaceBased(doc, chosen[0].Id, askedName, SystemZoneData.Create(),
                                level.Id, going);
                        else made.AddSpaces(going);
                    }
                    catch (Exception ex)
                    {
                        refused.Add(string.Format("{0} - {1}. Nothing was changed", target == null ? "could not create the zone"
                            : "Revit would not add the spaces to '" + target.Name + "'", reasonOf(ex)));
                        made = null;
                    }

                    if (made == null) attempt.RollBack();
                    else
                    {
                        doc.Regenerate();
                        var inIt = new HashSet<ElementId>(made.GetSpaceIds());
                        added = going.Count(id => inIt.Contains(id));
                        foreach (var id in going.Where(one => !inIt.Contains(one)))
                            refused.Add(string.Format("{0} (id {1}) is NOT in the zone, though Revit said nothing",
                                doc.GetElement(id).Name, id));
                        if (added == 0)
                        {
                            attempt.RollBack();
                            refused.Add("no space went into the zone, so what was tried was taken back. Nothing was changed");
                        }
                        else
                        {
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
                            attempt.Commit();
                            zone = made;

                            findings.Add(target != null
                                ? string.Format("{0} space(s) added to the zone '{1}' that was there (id {2})", added, made.Name, made.Id)
                                : string.Format("{0} space(s) added to '{1}', of the zone type '{2}'", added, made.Name, chosen[0].Name));
                            if (movedFromAnotherZone.Count > 0)
                                findings.Add(string.Format("{0} space(s) were TAKEN OUT of another zone to be put in this one",
                                    movedFromAnotherZone.Count));
                            if (inBoth > 0)
                                findings.Add(string.Format("{0} time(s) a space of this zone is still in another zone as well",
                                    inBoth));
                        }
                    }
                }
            }
            if (target != null) sayAlreadyIn(alreadyIn, target.Name);
        }
#else
        refused.Add("this Revit has no call this tool can make a zone with. The zone has to be made through the "
            + "Revit interface, under Analyze, Spaces and Zones. Nothing was changed");
#endif
    }
    else
    {
        // VERSION 2: A NAME ANOTHER ZONE ALREADY HAS IS REFUSED BEFORE ANYTHING IS
        // MADE. On Revit 2020 a second zone took the asked name, so two zones shared
        // it and the only word was Revit's duplicate-name warning, which Heron
        // dismisses (row 5b-1654). Compared ignoring capitals, across the project:
        // Revit's warning is project-wide.
        var allZones = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_HVAC_Zones)
            .WhereElementIsNotElementType().ToElements().ToList();
        var sameNamed = askedName.Length == 0 ? new List<Element>() : allZones.Where(z => string.Equals((z.Name ?? "").Trim(),
            askedName, StringComparison.OrdinalIgnoreCase)).ToList();

        Func<Element, string> whyNot = candidate =>
        {
            var older = candidate as Zone;
            if (older == null) return "is of a kind this Revit gives no call to add a space to";
            if (isTheDefaultZone(candidate)) return "is the project's own Default zone, where Revit keeps every space no zone was given";
            if (notOnThisLevel(candidate).Length > 0) return notOnThisLevel(candidate);
            Phase its = null;
            try { its = older.Phase; } catch (Exception) { its = null; }
            if (its == null) return "gives no phase";
            return its.Id == askedPhase.Id ? "" : "is of the phase " + its.Name + ", not " + askedPhase.Name;
        };

        Element target = null;
        if (sameNamed.Count > 0 && !addToExisting)
            refuseTheName(sameNamed[0]);
        else if (askedPhase == null)
            refused.Add("a zone needs a Phase, and what was given is not one. The zone and its spaces must "
                + "share a phase - a mismatch is the usual reason a space is rejected");
        else if (addToExisting && (target = zoneToAddTo(allZones, sameNamed, whyNot)) == null)
        {
            // Said by zoneToAddTo.
        }
        else
        {
            var given = spacesGiven();
            // Where each is now, BEFORE the move - afterwards there is nothing left to read.
            // The name is empty for a space in no zone of its own.
            var leaves = new Dictionary<ElementId, string>();
            var alreadyIn = new List<Space>();
            foreach (var space in given)
            {
                leaves[space.Id] = "";
                try
                {
                    var before = space.Zone;
                    if (before == null) continue;
                    if (target != null && before.Id == target.Id) alreadyIn.Add(space);
                    else if (!isTheDefaultZone(before)) leaves[space.Id] = before.Name;
                }
                catch (Exception) { }
            }
            var going = given.Where(s => !alreadyIn.Contains(s)).ToList();

            if (going.Count == 0 && alreadyIn.Count == 0)
                refused.Add("None of what was given is a space, so " + (target == null ? "no zone was made"
                    : "none was added to '" + target.Name + "'") + ". Nothing was changed");
            else if (going.Count > 0)
            {
                using (var attempt = new SubTransaction(doc))
                {
                    attempt.Start();
                    var made = target;
                    if (made == null)
                    {
                        try { made = newZoneMethod.Invoke(creationFactory, new object[] { level, askedPhase }) as Element; }
                        catch (Exception ex) { refused.Add(string.Format("could not create the zone - {0}", reasonOf(ex))); }
                        if (made != null && askedName.Length > 0)
                        {
                            try { made.Name = zoneName; }
                            catch (Exception ex)
                            {
                                refused.Add(string.Format("Revit would not call the zone '{0}' - {1}. It is called '{2}'",
                                    zoneName, reasonOf(ex), made.Name));
                            }
                        }
                    }

                    var addSpaces = made == null ? null : made.GetType().GetMethod("AddSpaces", new[] { typeof(SpaceSet) });
                    if (made != null && addSpaces == null)
                        refused.Add("this Revit has removed the call that adds spaces to a zone. Add them through the "
                            + "Revit interface");

                    var sent = new List<Space>();
                    if (addSpaces != null)
                    {
                        foreach (var space in going)
                        {
                            try
                            {
                                var set = new SpaceSet();
                                set.Insert(space);
                                var took = addSpaces.Invoke(made, new object[] { set });
                                if (took is bool && !(bool)took) throw new InvalidOperationException("Revit did not take it");
                                sent.Add(space);
                            }
                            catch (Exception ex)
                            {
                                refused.Add(string.Format("{0} (id {1}) was rejected - {2}. A phase that does "
                                    + "not match the zone's is the usual cause", space.Name, space.Id, reasonOf(ex)));
                            }
                        }
                    }

                    // VERSION 5: READ BACK. One Revit took without a word and did not put in is said to be.
                    if (sent.Count > 0) doc.Regenerate();
                    foreach (var space in sent)
                    {
                        Element now = null;
                        try { now = space.Zone; } catch (Exception) { now = null; }
                        if (now == null || now.Id != made.Id)
                        {
                            refused.Add(string.Format("{0} (id {1}) is NOT in the zone, though Revit said nothing", space.Name, space.Id));
                            continue;
                        }
                        added++;
                        if (leaves[space.Id].Length > 0)
                            movedFromAnotherZone.Add(string.Format("{0} (id {1}) LEFT zone '{2}'", space.Name, space.Id, leaves[space.Id]));
                    }

                    if (added == 0)
                    {
                        attempt.RollBack();
                        refused.Add("no space went in, so " + (target == null ? "no zone was made" : "the zone '" + askedName
                            + "' is as it was") + ". Nothing was changed");
                    }
                    else
                    {
                        attempt.Commit();
                        zone = made;
                        findings.Add(target != null
                            ? string.Format("{0} space(s) added to the zone '{1}' that was there (id {2})", added, made.Name, made.Id)
                            : string.Format("{0} space(s) added. The zone's AREA reads zero until Revit recomputes it - do not "
                                + "report that zero as the answer; ask again in a later call", added));
                        if (movedFromAnotherZone.Count > 0)
                            findings.Add(string.Format("{0} space(s) were TAKEN OUT of another zone to be put in this "
                                + "one - Revit allows a space only one zone and moves it without asking",
                                movedFromAnotherZone.Count));
                        if (!string.IsNullOrWhiteSpace(zoneType))
                            findings.Add("zoneType was not used: only Revit 2027 makes a zone of a zone type");
                    }
                }
            }
            if (target != null) sayAlreadyIn(alreadyIn, target.Name);
        }
    }
}
