// NOT STANDALONE. Assumes `doc`, `app`, `sourceDocumentTitle`,
// `nameContains` and `subcategoryContains` are in scope, and leaves
// `changed`, `created`, `skipped`, `weakened` and `refused` behind.
//
// VERSION 2 (2026-10-28, row 5b-1342). `nameContains` is matched against the
// TOP-LEVEL category's name only, and a match takes the category AND EVERY
// subcategory under it. Asked to copy one subcategory - "Generic Annotations
// : Signature", a pen-ink blue the owner set in one project of five - the
// only way to reach it was nameContains=Generic Annotations, which would have
// restyled the category and all 194 other subcategories of a real project
// and created every one it lacked. `subcategoryContains` narrows it: given,
// only subcategories whose name contains it are styled or made, and the
// category itself is NOT restyled. Absent, or "all", is version 1 exactly.
//
// AND A PARTIAL TITLE NO LONGER PICKS ONE OF SEVERAL SOURCES IN SILENCE, AND
// A LINKED MODEL IS NEVER ONE - version 1's purpose said so, its code did not.
// Version 1 kept the LAST open project whose title contained the text, so
// with five models of one job open - 4355-...-BL001A, -BL001B ... - "BL001"
// read whichever Revit listed last. An exact title (".rvt" or not) wins; a
// partial one is taken only when exactly one project matches, and otherwise
// the call refuses, naming every match.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). The undo belongs to THIS
// document, and it matters more here than anywhere else in this library: this
// is the fragment that changes how the whole model draws, and one Ctrl+Z has
// to put all of it back.
//
// THIS ONE OVERWRITES. Every other transfer skips a name that is already here,
// because arriving twice is a mistake. Walls exists in both projects always,
// and the whole job is to change what Walls looks like here.
//
// SO NOTHING IS TOUCHED UNLESS IT DIFFERS, and everything touched is named
// with what moved. A transfer that restyles two hundred categories and reports
// a number is not something anybody can check.
//
// THE MATERIAL AND THE LINE PATTERN ARE THE TWO THAT GO QUIET. Both are
// separate elements matched BY NAME - the same thing in two projects has two
// different ids. A missing pattern is brought over. A missing MATERIAL is not:
// carrying a material drags its appearance asset and its own patterns behind
// it, which is TRANSFER_MATERIALS_BETWEEN_DOCUMENTS's job and not a side
// effect of styling a category. That category keeps the material it had and
// says so.
//
// NO ElementId IS TURNED INTO AN int, and no category is resolved through
// BuiltInCategory - that would mean an int, and that value changed width at
// 2024. Categories are matched by name: both documents are in the same Revit
// and therefore the same language.
//
// VERSION 3 (2026-12-21) - SOLID IS CARRIED TOO. Revit's solid line is no
// LinePatternElement: it is a built-in id, the same in every project, that
// GetElement answers with null. Version 2 looked for the element only, so a
// category that is solid in the source stayed dashed here, and nothing said so.
//
// VERSION 4 (2026-12-26, issue #2121) - WHAT WAS NOT CARRIED IS SAID. A weight,
// colour, pattern or material Revit refused to set was swallowed and the
// category read as done; it is named in `weakened` with Revit's words. And a
// category with NO material in the source, over one that has a material here,
// is named in `skipped`: its material is kept, because clearing one is not
// something this was asked to do.

var changed = new List<string>();
var created = new List<string>();
var skipped = new List<string>();
var weakened = new List<string>();
string refused = "";

string wantedTitle = (sourceDocumentTitle ?? "").Trim();
string filterText = (nameContains ?? "").Trim();
string subText = (subcategoryContains ?? "").Trim();
if (subText.Equals("all", StringComparison.OrdinalIgnoreCase)) subText = "";
bool subOnly = subText.Length > 0;

Document source = null;
var openTitles = new List<string>();
var exact = new List<Document>();
var partial = new List<Document>();
Func<string, string> bare = text =>
{
    var t = (text ?? "").Trim();
    return t.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase) ? t.Substring(0, t.Length - 4) : t;
};
foreach (Document candidate in app.Documents)
{
    if (candidate == null || candidate.IsFamilyDocument) continue;
    // A LINKED model is open in app.Documents too, under its own title, and is
    // never a source here (version 2, measured 2026-10-28: with
    // 4355-BHVD-3D-21S10-BL001A open, its seven links were listed as open
    // projects, and an exact link title would have been taken as the source).
    bool linked = false;
    try { linked = candidate.IsLinked; } catch { }
    if (linked) continue;
    string title = "";
    try { title = candidate.Title ?? ""; } catch { }
    openTitles.Add(title);
    if (candidate.Equals(doc)) continue;
    if (wantedTitle.Length == 0) continue;
    if (bare(title).Equals(bare(wantedTitle), StringComparison.OrdinalIgnoreCase))
        exact.Add(candidate);
    else if (title.IndexOf(wantedTitle, StringComparison.OrdinalIgnoreCase) >= 0)
        partial.Add(candidate);
}
if (exact.Count == 1) source = exact[0];
else if (exact.Count == 0 && partial.Count == 1) source = partial[0];

if (source == null && exact.Count + partial.Count > 1)
{
    var named = new List<string>();
    foreach (var d in exact) { try { named.Add(d.Title); } catch { } }
    foreach (var d in partial) { try { named.Add(d.Title); } catch { } }
    refused = "'" + sourceDocumentTitle + "' matches " + named.Count + " open projects - " +
              string.Join(", ", named.ToArray()) + " - and nothing was copied. Give the source's " +
              "whole title.";
}
else if (source == null)
{
    refused = "No open project matching '" + sourceDocumentTitle + "'. Both projects have to be open " +
              "in the same Revit - open now: " + string.Join(", ", openTitles.ToArray()) + ".";
}
else
{
    // Line patterns here, by name. Rebuilt as patterns are brought over so one
    // pattern shared by twenty categories is copied once.
    var patternsHere = new Dictionary<string, ElementId>();
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(LinePatternElement)))
    {
        var pattern = element as LinePatternElement;
        if (pattern == null) continue;
        string patternName = "";
        try { patternName = pattern.Name ?? ""; } catch { }
        if (patternName.Length > 0 && !patternsHere.ContainsKey(patternName))
            patternsHere.Add(patternName, pattern.Id);
    }

    // Materials here, by name. Never created from here - see the header.
    var materialsHere = new Dictionary<string, Material>();
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(Material)))
    {
        var material = element as Material;
        if (material == null) continue;
        string materialName = "";
        try { materialName = material.Name ?? ""; } catch { }
        if (materialName.Length > 0 && !materialsHere.ContainsKey(materialName))
            materialsHere.Add(materialName, material);
    }

    var copyOptions = new CopyPasteOptions();

    // VERSION 4: a setting Revit turned down while it was being WRITTEN is named
    // in `weakened`. One that merely cannot be read has nothing to carry.
    Action<string, string, Exception> notCarried = (label, setting, ex) =>
    {
        if (setting.Length > 0)
            weakened.Add(label + " (" + setting + " not carried over - Revit refused: " + ex.Message + ")");
    };

    // Applies one source category's settings onto one here, and reports only
    // what actually moved. Returns the "what moved" text, or "" for no change.
    Func<Category, Category, string, string> applyTo = (from, onto, label) =>
    {
        var moved = new List<string>();
        string trying = "";

        try
        {
            int? fromWeight = from.GetLineWeight(GraphicsStyleType.Projection);
            int? ontoWeight = onto.GetLineWeight(GraphicsStyleType.Projection);
            if (fromWeight.HasValue && fromWeight != ontoWeight)
            {
                trying = "projection weight";
                onto.SetLineWeight(fromWeight.Value, GraphicsStyleType.Projection);
                moved.Add("projection weight " +
                          (ontoWeight.HasValue ? ontoWeight.Value.ToString() : "-") +
                          " to " + fromWeight.Value.ToString());
            }
        }
        catch (Exception ex) { notCarried(label, trying, ex); }

        // Cut weight only where the category can be cut. Asking elsewhere
        // returns nothing useful on any release.
        trying = "";
        try
        {
            bool cuttable = false;
            try { cuttable = from.IsCuttable && onto.IsCuttable; } catch { }
            if (cuttable)
            {
                int? fromCut = from.GetLineWeight(GraphicsStyleType.Cut);
                int? ontoCut = onto.GetLineWeight(GraphicsStyleType.Cut);
                if (fromCut.HasValue && fromCut != ontoCut)
                {
                    trying = "cut weight";
                    onto.SetLineWeight(fromCut.Value, GraphicsStyleType.Cut);
                    moved.Add("cut weight " +
                              (ontoCut.HasValue ? ontoCut.Value.ToString() : "-") +
                              " to " + fromCut.Value.ToString());
                }
            }
        }
        catch (Exception ex) { notCarried(label, trying, ex); }

        trying = "";
        try
        {
            var fromColour = from.LineColor;
            var ontoColour = onto.LineColor;
            bool differs = fromColour != null && fromColour.IsValid &&
                           (ontoColour == null || !ontoColour.IsValid ||
                            ontoColour.Red != fromColour.Red ||
                            ontoColour.Green != fromColour.Green ||
                            ontoColour.Blue != fromColour.Blue);
            if (differs)
            {
                trying = "colour";
                onto.LineColor = new Color(fromColour.Red, fromColour.Green, fromColour.Blue);
                moved.Add("colour");
            }
        }
        catch (Exception ex) { notCarried(label, trying, ex); }

        trying = "";
        try
        {
            var fromPatternId = from.GetLinePatternId(GraphicsStyleType.Projection);
            var ontoPatternId = onto.GetLinePatternId(GraphicsStyleType.Projection);
            // VERSION 3: solid first - it has no LinePatternElement to find below.
            var solidPatternId = LinePatternElement.GetSolidPatternId();
            if (fromPatternId != null && fromPatternId == solidPatternId)
            {
                if (ontoPatternId != solidPatternId)
                {
                    trying = "line pattern Solid";
                    onto.SetLinePatternId(solidPatternId, GraphicsStyleType.Projection);
                    moved.Add("line pattern Solid");
                }
            }
            else if (fromPatternId != null && fromPatternId != ElementId.InvalidElementId)
            {
                var fromPattern = source.GetElement(fromPatternId) as LinePatternElement;
                if (fromPattern != null)
                {
                    string patternName = "";
                    try { patternName = fromPattern.Name ?? ""; } catch { }
                    trying = "line pattern '" + patternName + "'";

                    ElementId here = ElementId.InvalidElementId;
                    if (patternName.Length > 0 && patternsHere.ContainsKey(patternName))
                    {
                        here = patternsHere[patternName];
                    }
                    else
                    {
                        var toCopy = new List<ElementId>();
                        toCopy.Add(fromPatternId);
                        var arrived = ElementTransformUtils.CopyElements(
                            source, toCopy, doc, Transform.Identity, copyOptions);
                        foreach (var id in arrived)
                        {
                            var landedPattern = doc.GetElement(id) as LinePatternElement;
                            if (landedPattern == null) continue;
                            here = landedPattern.Id;
                            if (patternName.Length > 0 && !patternsHere.ContainsKey(patternName))
                                patternsHere.Add(patternName, here);
                            break;
                        }
                    }

                    if (here == ElementId.InvalidElementId)
                    {
                        weakened.Add(label + " (" + trying + " could not be brought over - " +
                                     "the category keeps the pattern it had)");
                    }
                    else if (here != ontoPatternId)
                    {
                        onto.SetLinePatternId(here, GraphicsStyleType.Projection);
                        moved.Add("line pattern " + patternName);
                    }
                }
            }
        }
        catch (Exception ex) { notCarried(label, trying, ex); }

        trying = "";
        try
        {
            var fromMaterial = from.Material;
            if (fromMaterial == null)
            {
                // VERSION 4: a difference that stays. Clearing the material here
                // is not something anybody asked for, so it is said, not done.
                var kept = onto.Material;
                if (kept != null)
                    skipped.Add(label + " (has no material in the source - the category keeps '" +
                                 kept.Name + "' here)");
            }
            else
            {
                string materialName = "";
                try { materialName = fromMaterial.Name ?? ""; } catch { }
                if (materialName.Length > 0)
                {
                    if (materialsHere.ContainsKey(materialName))
                    {
                        var ontoMaterial = onto.Material;
                        string ontoMaterialName = "";
                        try { ontoMaterialName = ontoMaterial == null ? "" : (ontoMaterial.Name ?? ""); }
                        catch { }
                        if (ontoMaterialName != materialName)
                        {
                            trying = "material '" + materialName + "'";
                            onto.Material = materialsHere[materialName];
                            moved.Add("material " + materialName);
                        }
                    }
                    else
                    {
                        // Kept, not created. Carrying a material drags its
                        // appearance asset behind it and that is the materials
                        // transfer's job, run before this one.
                        weakened.Add(label + " (material '" + materialName + "' is not in this project - " +
                                     "the category keeps the material it had. Run " +
                                     "TRANSFER_MATERIALS_BETWEEN_DOCUMENTS first)");
                    }
                }
            }
        }
        catch (Exception ex) { notCarried(label, trying, ex); }

        return moved.Count == 0 ? "" : string.Join(", ", moved.ToArray());
    };

    // Destination categories by name, top level.
    var hereByName = new Dictionary<string, Category>();
    foreach (Category here in doc.Settings.Categories)
    {
        string hereName = "";
        try { hereName = here.Name ?? ""; } catch { }
        if (hereName.Length > 0 && !hereByName.ContainsKey(hereName))
            hereByName.Add(hereName, here);
    }

    int looked = 0;
    foreach (Category from in source.Settings.Categories)
    {
        string name = "";
        try { name = from.Name ?? ""; } catch { }
        if (name.Length == 0) continue;
        if (filterText.Length > 0 &&
            name.IndexOf(filterText, StringComparison.OrdinalIgnoreCase) < 0) continue;

        // With a subcategory asked for, a category with no subcategory of that
        // name in the SOURCE is not part of the job at all.
        if (subOnly)
        {
            bool any = false;
            try
            {
                foreach (Category fromSub in from.SubCategories)
                {
                    string subName = "";
                    try { subName = fromSub.Name ?? ""; } catch { }
                    if (subName.IndexOf(subText, StringComparison.OrdinalIgnoreCase) >= 0) { any = true; break; }
                }
            }
            catch { }
            if (!any) continue;
        }
        looked++;

        if (!hereByName.ContainsKey(name))
        {
            // The set of top-level categories is Revit's, not a project's.
            skipped.Add(name + " (no such category in this project, and a top-level category cannot be made)");
            continue;
        }

        var onto = hereByName[name];
        // The category itself is restyled only when no subcategory was asked
        // for (version 2): asking for one sub-style must not move its parent.
        if (!subOnly)
        {
            string what = applyTo(from, onto, name);
            if (what.Length > 0) changed.Add(name + ": " + what);
        }

        // Subcategories. A firm's own sub-style is made here if it is missing.
        Dictionary<string, Category> subsHere = new Dictionary<string, Category>();
        try
        {
            foreach (Category sub in onto.SubCategories)
            {
                string subName = "";
                try { subName = sub.Name ?? ""; } catch { }
                if (subName.Length > 0 && !subsHere.ContainsKey(subName)) subsHere.Add(subName, sub);
            }
        }
        catch { }

        try
        {
            foreach (Category fromSub in from.SubCategories)
            {
                string subName = "";
                try { subName = fromSub.Name ?? ""; } catch { }
                if (subName.Length == 0) continue;
                if (subOnly && subName.IndexOf(subText, StringComparison.OrdinalIgnoreCase) < 0) continue;
                string label = name + " : " + subName;

                Category ontoSub = null;
                if (subsHere.ContainsKey(subName))
                {
                    ontoSub = subsHere[subName];
                }
                else
                {
                    bool canAdd = false;
                    try { canAdd = onto.CanAddSubcategory; } catch { }
                    if (!canAdd)
                    {
                        skipped.Add(label + " (this category takes no subcategories here)");
                        continue;
                    }
                    try
                    {
                        ontoSub = doc.Settings.Categories.NewSubcategory(onto, subName);
                        if (ontoSub != null) created.Add(label);
                    }
                    catch { ontoSub = null; }
                    if (ontoSub == null)
                    {
                        skipped.Add(label + " (Revit would not make it)");
                        continue;
                    }
                }

                string subWhat = applyTo(fromSub, ontoSub, label);
                if (subWhat.Length > 0) changed.Add(label + ": " + subWhat);
            }
        }
        catch { }
    }

    if (looked == 0)
    {
        refused = "No categories in '" + source.Title + "'" +
                  (filterText.Length > 0 ? " matching '" + filterText + "'" : "") +
                  (subOnly ? " with a subcategory matching '" + subText + "'" : "") + ".";
    }
}
