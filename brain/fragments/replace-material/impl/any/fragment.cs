// NOT STANDALONE. Assumes `doc`, `elements`, `findMaterial`, `replaceMaterial`
// and `leaveOut` are in scope; leaves `layersChanged`, `parametersChanged`,
// `typesTouched`, `putBack`, `skippedInGroup`, `leftOut`, `refused` and `findings`
// behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// ===========================================================================
// A MATERIAL HIDES IN MORE THAN ONE PLACE, AND MISSING ONE IS THE DEFECT.
// ===========================================================================
//
//   LAYERS      walls, floors, roofs. The material is on each LAYER of the
//               TYPE's compound structure. The structure that comes back is a
//               COPY - it has to be set back onto the type to change anything.
//
//   PARAMETERS  any parameter holding a material, on the instance or its type.
//
// A swap that covers one and not the other leaves the old material half in use,
// where it then refuses to purge and nobody can see why.
//
// "<BY CATEGORY>" IS NOT "NO MATERIAL". It is an invalid element id. Reading it
// as empty is how a swap quietly misses everything set by category, so a
// parameter is recognised by its DEFINITION where that can be read, and only
// falls back to what it currently holds when it cannot.
//
// EDITING A TYPE CHANGES EVERY ELEMENT OF THAT TYPE. Two walls of one type are
// one type. That is Revit working correctly and it still surprises people, so
// types touched are counted separately and each is done once.
//
// VERSION 2 (2026-12-21) - TWO THINGS THE CARD SAID AND THE CODE DID NOT DO.
//   "N TYPE(s) were edited" counted the types LOOKED AT, so asked to replace a
//   material nothing uses it changed nothing and still said a type was edited.
//   It counts the types that changed now; `typesTouched` is the types reached,
//   as its note in the contract says.
//   The type's own material PARAMETERS were passed over on a wall, floor, roof
//   or ceiling type - only its layers were done - so a material parameter added
//   to those types kept the old material and said nothing. Both are done now.
//
// VERSION 7 (2026-12-27, row 5b-2458) - NEVER SetLayers. Versions 1 to 5 handed
//   the layers back with it, and Revit's own note on it is "completely resets this
//   CompoundStructure": every layer becomes core, the variable layer and the
//   structural material are unset, and a wall split into regions is flattened. A
//   wall type lost its core with a material swap and the answer said nothing.
//   Now one layer's material is set at a time, and everything else about the
//   structure is read before and after: what is not as it was puts the type back.
//
// A GROUPED ELEMENT IS SKIPPED FOR INSTANCE PARAMETERS unless the parameter
// really does vary across groups. Otherwise the write is either refused or
// applied to EVERY instance of that group in the model, and neither outcome
// announces itself.
//
// THREE FAMILIES ARE SKIPPED BY NAME - curtain wall, sloped glazing, basic
// ceiling. They report a compound structure that is not a real layer stack.

var layersChanged = 0;
var parametersChanged = 0;
var typesTouched = new List<ElementId>();
var skippedInGroup = new List<ElementId>();
// VERSION 6. Why nothing was looked at: a leaveOut that names nothing.
var refused = "";
var findings = new List<string>();

// Whichever of the two exists on this release - see the compatibility note.
// Neither name may appear in source that compiles on 2020 AND on 2027.
var definitionType = typeof(Definition);
var dataTypeMethod = definitionType.GetMethod("GetDataType", Type.EmptyTypes);
var parameterTypeProperty = definitionType.GetProperty("ParameterType");

Func<Parameter, bool> holdsAMaterial = parameter =>
{
    try
    {
        if (dataTypeMethod != null)
        {
            var kind = dataTypeMethod.Invoke(parameter.Definition, null);
            if (kind != null && kind.ToString().IndexOf("material", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        else if (parameterTypeProperty != null)
        {
            var kind = parameterTypeProperty.GetValue(parameter.Definition);
            if (kind != null && kind.ToString() == "Material") return true;
        }
    }
    catch { }

    // Last resort: it is holding one right now. This cannot recognise a
    // material parameter currently set to "<By Category>", which is exactly why
    // the definition is asked first.
    try
    {
        var held = parameter.AsElementId();
        return held != ElementId.InvalidElementId && doc.GetElement(held) is Material;
    }
    catch { return false; }
};

Func<Element, bool> alreadyDone = element =>
{
    foreach (var id in typesTouched) if (id == element.Id) return true;
    return false;
};

// VERSION 7 - ALL A STRUCTURE HOLDS, as words: what it is, and what it reads. Layers
// are counted from 1 at the outside or top face, as REPORT_COMPOUND_STRUCTURE does.
// Regions and segments are written by where they lie, never by their ids.
var putBack = new List<ElementId>();
var sweepsHolding = 0;
// VERSION 8: the types looked at whose layers are By Category and hold no material.
var byCategory = new List<string>();
const string Unread = "could not be read";
var culture = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> sayMm = feet => (feet * 304.8).ToString("0.###", culture);
Func<UV, string> sayUv = at => at == null ? "none" : sayMm(at.U) + "," + sayMm(at.V);
Func<int, string> sayLayer = index => index < 0 ? "none" : "layer " + (index + 1);
// Newer releases only, so asked for by name.
var priorityOf = typeof(CompoundStructure).GetMethod("GetLayerPriority", new[] { typeof(int) });
Func<CompoundStructure, bool, Dictionary<string, string>> factsOf = (s, isWall) =>
{
    var facts = new Dictionary<string, string>();
    Action<string, Func<string>> note = (what, read) =>
    {
        try { facts[what] = read(); }
        catch (Exception) { facts[what] = Unread; }
    };
    note("the number of layers", () => s.LayerCount.ToString(culture));
    note("the number of layers outside or above the core", () => s.GetNumberOfShellLayers(ShellLayerType.Exterior).ToString(culture));
    note("the number of layers inside or below the core", () => s.GetNumberOfShellLayers(ShellLayerType.Interior).ToString(culture));
    note("the first core layer", () => sayLayer(s.GetFirstCoreLayerIndex()));
    note("the last core layer", () => sayLayer(s.GetLastCoreLayerIndex()));
    note("the variable layer", () => sayLayer(s.VariableLayerIndex));
    note("the structural material's layer", () => sayLayer(s.StructuralMaterialIndex));
    for (var i = 0; i < s.LayerCount; i++)
    {
        var index = i;
        var name = "layer " + (index + 1) + "'s ";
        note(name + "function", () => s.GetLayerFunction(index).ToString());
        note(name + "thickness", () => sayMm(s.GetLayerWidth(index)) + " mm");
        note(name + "material", () => s.GetMaterialId(index).ToString());
        note(name + "wrapping", () => s.ParticipatesInWrapping(index) ? "on" : "off");
        note(name + "deck profile", () => s.GetDeckProfileId(index).ToString());
        note(name + "deck use", () => s.GetDeckEmbeddingType(index).ToString());
        if (priorityOf != null) note(name + "priority", () => priorityOf.Invoke(s, new object[] { index }).ToString());
    }
    if (!isWall) return facts;

    note("the wrapping at ends", () => s.EndCap.ToString());
    note("the wrapping at inserts", () => s.OpeningWrapping.ToString());
    foreach (var each in new[] { WallSweepType.Sweep, WallSweepType.Reveal })
    {
        var kind = each;
        note(kind == WallSweepType.Sweep ? "its sweeps" : "its reveals", () => string.Join("; ", s.GetWallSweepsInfo(kind)
            .Select(w => string.Join(" ", new[] { w.Id.ToString(culture), w.ProfileId.ToString(), w.MaterialId.ToString(),
                w.WallSide.ToString(), w.DistanceMeasuredFrom.ToString(), sayMm(w.Distance), sayMm(w.WallOffset),
                sayMm(w.DefaultSetback), w.CutsWall.ToString(), w.IsCutByInserts.ToString(), w.IsProfileFlipped.ToString(),
                w.IsFixed.ToString(), w.IsVertical.ToString() }))
            .OrderBy(text => text, StringComparer.Ordinal)));
    }
    var split = false;
    note("whether it is split into regions", () => { split = s.IsVerticallyCompound; return split ? "yes" : "no"; });
    if (!split) return facts;

    note("the height its cut-off stands at", () => sayMm(s.CutoffHeight));
    note("the height its sample is drawn at", () => sayMm(s.SampleHeight));
    Func<int, string> whereRegion = region =>
    {
        var box = s.GetRegionEnvelope(region);
        return sayLayer(s.GetLayerAssociatedToRegion(region)) + " from " + sayUv(box.Min) + " to " + sayUv(box.Max);
    };
    note("its split regions", () => string.Join("; ", s.GetRegionIds().Select(whereRegion).OrderBy(text => text, StringComparer.Ordinal)));
    note("the regions free to grow at the top", () => string.Join("; ", s.GetExtendableRegionIds(true).Select(whereRegion)
        .OrderBy(text => text, StringComparer.Ordinal)));
    note("the regions free to grow at the bottom", () => string.Join("; ", s.GetExtendableRegionIds(false).Select(whereRegion)
        .OrderBy(text => text, StringComparer.Ordinal)));
    note("the lines between its regions", () => string.Join("; ", s.GetSegmentIds().Select(segment =>
        s.GetSegmentOrientation(segment) + " " + string.Join(" + ", s.GetAdjacentRegions(segment).Select(region =>
        {
            UV from, to;
            s.GetSegmentEndPoints(segment, region, out from, out to);
            return sayUv(from) + " to " + sayUv(to);
        }).OrderBy(text => text, StringComparer.Ordinal))).OrderBy(text => text, StringComparer.Ordinal)));
    return facts;
};

var skipFamilies = new[] { "Curtain Wall", "Sloped Glazing", "Basic Ceiling" };
var refusals = 0;
// VERSION 2: types something was changed ON - not the types looked at.
var typesEdited = 0;
// VERSION 3: a material replaced by itself is nothing to do. Version 2 counted
// every layer and parameter holding it as changed.
var sameMaterial = findMaterial.Id == replaceMaterial.Id;

// VERSION 4 (row 5b-2341): each element is done once, however often it is handed
// in. A write Revit accepted and did nothing with leaves the old material there, so
// a second visit tried it again and `refusals` counted one refusal as two.
var seen = new HashSet<ElementId>();

// VERSION 5 (issue #2187): TYPES LEFT OUT. Revit says "Can't keep elements
// joined" when the job is KEPT, after this has ended, so it cannot be caught
// here and the whole swap is rolled back. `leaveOut` is the way on: the ids Revit
// named, or type names. The types behind them, and every element of those types,
// are left alone and the rest is swapped. Every word in it must be found BEFORE
// anything is changed. Left out, nothing here runs.
// ---- RUN ALONE: begin (tests/test_wall_floor_room_tools.py)
// Pieces parted by ";". One of digits, commas and spaces only is ids; any other
// is one type's name, commas and all. {"id", text} or {"name", text}.
Func<string, List<string[]>> leftOutWords = text =>
{
    var words = new List<string[]>();
    if (string.Equals((text ?? "").Trim(), "none", StringComparison.OrdinalIgnoreCase)) return words;
    foreach (var piece in (text ?? "").Split(';'))
    {
        var one = piece.Trim();
        if (one.Length == 0) continue;
        if (one.All(c => (c >= '0' && c <= '9') || c == ',' || c == ' ' || c == '\t'))
            foreach (var id in one.Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                words.Add(new[] { "id", id });
        else words.Add(new[] { "name", one });
    }
    return words;
};
// ---- RUN ALONE: end
var leftOut = new List<ElementId>();
var leftOutElements = 0;
var leaveOutWhy = new List<string>();
var asksToLeave = leftOutWords(leaveOut);
if (asksToLeave.Count > 0)
{
    var idsAsked = new HashSet<string>(asksToLeave.Where(w => w[0] == "id").Select(w => w[1]));
    var idsFound = new Dictionary<string, Element>();
    if (idsAsked.Count > 0)
    {
        // As TEXT, each element's own id against what was typed (D-05).
        foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsNotElementType())
            if (idsAsked.Contains(candidate.Id.ToString())) idsFound[candidate.Id.ToString()] = candidate;
        foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsElementType())
            if (idsAsked.Contains(candidate.Id.ToString())) idsFound[candidate.Id.ToString()] = candidate;
    }
    var typesHere = new List<Element>();
    foreach (var element in elements)
    {
        // A type can be handed in itself, and then it is the type meant.
        var itsType = element == null ? null : element is ElementType ? element : doc.GetElement(element.GetTypeId());
        if (itsType != null && !typesHere.Any(t => t.Id == itsType.Id)) typesHere.Add(itsType);
    }
    foreach (var word in asksToLeave)
    {
        var behind = new List<Element>();
        if (word[0] == "id")
        {
            if (!idsFound.ContainsKey(word[1])) { leaveOutWhy.Add("no element with the id " + word[1] + " is in this model"); continue; }
            var named = idsFound[word[1]];
            var itsType = named is ElementType ? named : doc.GetElement(named.GetTypeId());
            if (itsType == null) { leaveOutWhy.Add("the element with the id " + word[1] + " has no type"); continue; }
            behind.Add(itsType);
        }
        else
        {
            behind.AddRange(typesHere.Where(t => string.Equals(t.Name, word[1], StringComparison.OrdinalIgnoreCase)));
            if (behind.Count == 0)
            {
                leaveOutWhy.Add("no element handed in is of a type called \"" + word[1] + "\" - their types are "
                    + string.Join(", ", typesHere.Take(8).Select(t => "\"" + t.Name + "\""))
                    + (typesHere.Count > 8 ? " and " + (typesHere.Count - 8) + " more" : ""));
                continue;
            }
        }
        foreach (var itsType in behind) if (!leftOut.Contains(itsType.Id)) leftOut.Add(itsType.Id);
    }
}

foreach (var element in elements)
{
    if (element == null || !seen.Add(element.Id)) continue;
    if (sameMaterial || leaveOutWhy.Count > 0) break;
    if (leftOut.Contains(element.Id)) { leftOutElements++; continue; }

    var typeElement = doc.GetElement(element.GetTypeId());
    if (typeElement != null && leftOut.Contains(typeElement.Id)) { leftOutElements++; continue; }
    var firstLook = typeElement != null && !alreadyDone(typeElement);
    var typeChanged = false;
    var typePutBack = false;

    // ---- the layers, which live on the TYPE ----
    var host = typeElement as HostObjAttributes;
    if (host != null && firstLook)
    {
        string family = null;
        try { family = host.FamilyName; } catch { }

        if (family != null && skipFamilies.Contains(family))
        {
            typesTouched.Add(typeElement.Id);
            findings.Add(string.Format("'{0}' is a {1} - its compound structure is not a real layer "
                + "stack and was left alone", typeElement.Name, family));
        }
        else
        {
            try
            {
                var structure = host.GetCompoundStructure();
                if (structure != null)
                {
                    var asked = Enumerable.Range(0, structure.LayerCount)
                        .Where(i => structure.GetMaterialId(i) == findMaterial.Id).ToList();
                    var touched = asked.Count;

                    // VERSION 8 (row 5b-2593): a layer left By Category holds no material,
                    // and "0 layer(s) changed" alone read as if the material was not there.
                    if (touched == 0)
                    {
                        var none = Enumerable.Range(0, structure.LayerCount)
                            .Count(i => structure.GetMaterialId(i) == ElementId.InvalidElementId);
                        if (none > 0)
                        {
                            Material shown = null;
                            try { shown = host.Category == null ? null : host.Category.Material; } catch (Exception) { }
                            byCategory.Add(string.Format("'{0}' ({1} of {2} layer(s){3})", typeElement.Name, none,
                                structure.LayerCount, shown != null && shown.Id == findMaterial.Id
                                    ? ", which show '" + findMaterial.Name + "' because their category has it in Object Styles" : ""));
                        }
                    }

                    if (touched > 0)
                    {
                        // VERSION 7: one layer's material at a time - see the header. The
                        // type goes back as it was if anything but a material moved.
                        var isWall = host is WallType;
                        var was = factsOf(structure, isWall);
                        using (var attempt = new SubTransaction(doc))
                        {
                            attempt.Start();
                            string why = null;
                            Dictionary<string, string> reads = null;
                            try
                            {
                                foreach (var i in asked) structure.SetMaterialId(i, replaceMaterial.Id);
                                host.SetCompoundStructure(structure);
                                // READ IT BACK off the type, not off the copy.
                                reads = factsOf(host.GetCompoundStructure(), isWall);
                            }
                            catch (Exception ex) { why = "Revit refused it - " + ex.Message; }

                            var materialKeys = asked.Select(i => "layer " + (i + 1) + "'s material").ToList();
                            if (why == null)
                            {
                                var moved = was.Keys.Union(reads.Keys).Where(key => !materialKeys.Contains(key))
                                    .Where(key => !was.ContainsKey(key) || !reads.ContainsKey(key) || was[key] != reads[key])
                                    .Select(key => key + " was " + (was.ContainsKey(key) ? was[key] : "not there") + " and would be "
                                        + (reads.ContainsKey(key) ? reads[key] : "gone")).ToList();
                                if (moved.Count > 0)
                                    why = "more than the material would have changed: " + string.Join("; ", moved.Take(6))
                                        + (moved.Count > 6 ? "; and " + (moved.Count - 6) + " more" : "");
                            }

                            if (why != null)
                            {
                                attempt.RollBack();
                                typePutBack = true;
                                putBack.Add(typeElement.Id);
                                findings.Add(string.Format("'{0}' WAS PUT BACK AS IT WAS and still holds '{1}': {2}",
                                    typeElement.Name, findMaterial.Name, why));
                            }
                            else
                            {
                                attempt.Commit();
                                // VERSION 3 (row 5b-2341): counted from the read-back, layer by
                                // layer. Version 2 counted the layers asked for.
                                var wanted = replaceMaterial.Id.ToString();
                                var took = materialKeys.Count(key => reads[key] == wanted);
                                var stuck = reads.Count(one => one.Key.EndsWith("'s material") && one.Value == wanted);
                                layersChanged += took;
                                if (took > 0) typeChanged = true;
                                var blind = was.Where(one => one.Value == Unread).Select(one => one.Key).ToList();
                                findings.Add(string.Format("'{0}': {1} layer(s) changed, {2} now carry '{3}'",
                                    typeElement.Name, took, stuck, replaceMaterial.Name)
                                    + (took == touched ? "" : string.Format(" - {0} more did NOT take", touched - took))
                                    + ". Its core, thicknesses and wrapping read back as they were"
                                    + (blind.Count == 0 ? "" : ", but Revit would not say " + string.Join(", ", blind.Take(4))
                                        + (blind.Count > 4 ? " and " + (blind.Count - 4) + " more" : "") + " - look at those"));
                            }
                        }
                    }

                    // A wall type's own sweeps and reveals hold a material each. It is
                    // not swapped here, so it is said rather than left to be found.
                    if (host is WallType)
                    {
                        try
                        {
                            sweepsHolding += new[] { WallSweepType.Sweep, WallSweepType.Reveal }
                                .Sum(kind => structure.GetWallSweepsInfo(kind).Count(w => w.MaterialId == findMaterial.Id));
                        }
                        catch (Exception) { }
                    }
                }
            }
            catch (Exception ex)
            {
                findings.Add(string.Format("'{0}': its layers could not be changed - {1}",
                    typeElement.Name, ex.Message));
            }
        }
    }

    // ---- material parameters, on the instance and on its type ----
    var inGroup = element.GroupId != null && element.GroupId != ElementId.InvalidElementId;

    foreach (Parameter parameter in element.Parameters)
    {
        if (parameter.StorageType != StorageType.ElementId || parameter.IsReadOnly) continue;
        if (!holdsAMaterial(parameter)) continue;
        if (parameter.AsElementId() != findMaterial.Id) continue;

        if (inGroup)
        {
            // VariesAcrossGroups lives on InternalDefinition, NOT on Definition -
            // checked against the reference assemblies at both ends. Reading it
            // off `parameter.Definition` does not compile on any release.
            var varies = false;
            var internalDefinition = parameter.Definition as InternalDefinition;
            if (internalDefinition != null)
            {
                try { varies = internalDefinition.VariesAcrossGroups; } catch { }
            }
            if (!varies)
            {
                // Refused, or applied to every instance of the group. Neither
                // announces itself, so it is not attempted.
                if (!skippedInGroup.Contains(element.Id)) skippedInGroup.Add(element.Id);
                continue;
            }
        }

        try
        {
            parameter.Set(replaceMaterial.Id);
            // READ IT BACK. A write that returns is not a write that took.
            if (parameter.AsElementId() == replaceMaterial.Id) parametersChanged++;
            else refusals++;
        }
        catch { refusals++; }
    }

    // VERSION 2: a wall, floor, roof or ceiling type's parameters too. The
    // families skipped by name above are already in `typesTouched`.
    if (firstLook && !alreadyDone(typeElement))
    {
        // VERSION 7: a type that was put back stays whole - its parameters too.
        foreach (Parameter parameter in typeElement.Parameters)
        {
            if (typePutBack) break;
            if (parameter.StorageType != StorageType.ElementId || parameter.IsReadOnly) continue;
            if (!holdsAMaterial(parameter)) continue;
            if (parameter.AsElementId() != findMaterial.Id) continue;

            try
            {
                parameter.Set(replaceMaterial.Id);
                if (parameter.AsElementId() == replaceMaterial.Id) { parametersChanged++; typeChanged = true; }
                else refusals++;
            }
            catch { refusals++; }
        }
        typesTouched.Add(typeElement.Id);
    }
    if (typeChanged) typesEdited++;
}

if (leaveOutWhy.Count > 0)
{
    leftOut.Clear();
    refused = "leaveOut could not be read as asked: " + string.Join("; ", leaveOutWhy) + ". It takes the ids Revit "
        + "named, or the names of types to leave alone, parted by \";\". NOTHING WAS CHANGED";
    findings.Add(refused);
}
else if (sameMaterial)
    findings.Add(string.Format("'{0}' is both the material to find and the one to put in its place, so there is "
        + "nothing to change. NOTHING WAS CHANGED", findMaterial.Name));
else findings.Add(string.Format(
    "'{0}' replaced by '{1}': {2} layer(s) and {3} parameter(s) changed; {4} type(s) looked at",
    findMaterial.Name, replaceMaterial.Name, layersChanged, parametersChanged, typesTouched.Count));

if (typesEdited > 0)
    findings.Add(string.Format("{0} TYPE(s) were edited, which changes EVERY element of those types in "
        + "the model and not only the ones handed in", typesEdited));

if (putBack.Count > 0)
{
    var stillHeld = string.Format("{0} type(s) were NOT changed and still hold '{1}' - why is said beside each name above. Change "
        + "the material in Edit Type > Structure > Edit", putBack.Count, findMaterial.Name);
    findings.Add(stillHeld);
    if (layersChanged == 0 && parametersChanged == 0)
        refused = string.Format("{0} type(s) were NOT changed and still hold '{1}': {2}. NOTHING WAS CHANGED; the findings say "
            + "why", putBack.Count, findMaterial.Name, string.Join(", ", putBack.Take(5).Select(id => "'" + doc.GetElement(id).Name + "'"))
            + (putBack.Count > 5 ? " and " + (putBack.Count - 5) + " more" : ""));
}

if (byCategory.Count > 0)
    findings.Add("These layers are By Category, so they have no material of their own and there was nothing to replace on "
        + "them: " + string.Join("; ", byCategory.Take(8)) + (byCategory.Count > 8 ? "; and " + (byCategory.Count - 8)
        + " more type(s)" : "") + ". To give one a material, pick it in Edit Type > Structure > Edit");

if (sweepsHolding > 0)
    findings.Add(string.Format("{0} sweep(s) or reveal(s) built into the wall types hold '{1}' and were left alone - change "
        + "them in Edit Type > Structure > Edit, under Sweeps and Reveals", sweepsHolding, findMaterial.Name));

if (leftOut.Count > 0)
    findings.Add(string.Format("LEFT OUT, as asked: {0} type(s) - {1} - and with them {2} of what was handed in. They "
        + "still hold what they held, '{3}' among it where they had it", leftOut.Count,
        string.Join(", ", leftOut.Select(id => "'" + doc.GetElement(id).Name + "'")), leftOutElements,
        findMaterial.Name));

if (skippedInGroup.Count > 0)
    findings.Add(string.Format("{0} element(s) inside groups were left alone - the parameter does not "
        + "vary across groups, so the write would either be refused or applied to every instance of "
        + "that group", skippedInGroup.Count));

if (refusals > 0)
    findings.Add(string.Format("{0} write(s) were accepted and did nothing - usually a material locked "
        + "by a family formula", refusals));
