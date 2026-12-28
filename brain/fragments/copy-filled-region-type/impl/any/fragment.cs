// NOT STANDALONE. Assumes `doc`, `app`, `sourceDocumentTitle`, `typeName`,
// `newName` and `duplicateTypes` are in scope, and leaves `copiedTypeId`,
// `copiedType`, `alsoCopied`, `notAFamily`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). The undo belongs to THE FAMILY
// - the source project is only read: it is collected from and handed to
// CopyElements as the source, and nothing here writes to it.
//
// ONE FILLED REGION TYPE, FROM AN OPEN PROJECT INTO THE FAMILY IN FRONT. Revit's
// API has no FilledRegionType.Create, and DUPLICATE_TYPE needs a type to start
// from - so a family that holds NONE could draw no filled region at all.
//
// THE TYPE COMES ON A DRAWN REGION (version 2, row 5b-3152). Version 1 handed the
// type itself to CopyElements, document to document, and into a family Revit
// refuses that every time ("Copying one or more elements failed"; seen on Revit
// 2024, 2026-12-28, a detail item and a generic model, the type and its pattern
// alike). What Revit takes is a drawn region of that type, copied from its VIEW
// into a view of the family: the type arrives with it. The copy of the region is
// then deleted and the type stays.
//
// A 3D FAMILY HOLDS NO FILLED REGION TYPE. Revit offers a masking region alone
// there, and refused this copy too; it is refused here before anything is tried.
//
// THE NAME IS CHECKED FIRST. The name it will have here, and the source's own
// name, are both looked for in the family before anything is copied: either
// already here is refused. A copy onto a name already here would be mapped by
// Revit onto the family's own type and bring nothing.
//
// THE DUPLICATE TYPES BOX. The type brings its fill pattern, and a pattern of
// the same name already here may raise Revit's "Duplicate Types" question. The
// add-in's `duplicateTypes` answers it "use this family's" (D-228); without it,
// a declined box rolls the whole call back.
//
// READ BACK, ALL OR NOTHING. Anything that does not read back as asked throws,
// and the call is rolled back with nothing kept.
//
// NO ElementId IS EVER TURNED INTO AN int - that value changed width at 2024.

ElementId copiedTypeId = ElementId.InvalidElementId;
string copiedType = "";
var alsoCopied = new List<string>();
bool notAFamily = false;
string refused = "";
var findings = new List<string>();

// "Office Standard.rvt", "Office Standard" and "office standard" are one name;
// "Office" is not - the source is named EXACTLY, never by a part of it.
Func<string, string> plainTitle = delegate (string t)
{
    string s = (t ?? "").Trim();
    string lower = s.ToLowerInvariant();
    if (lower.EndsWith(".rvt") || lower.EndsWith(".rte")) s = s.Substring(0, s.Length - 4);
    return s.Trim().ToLowerInvariant();
};

Func<Element, string> nameOf = delegate (Element e)
{
    string n = "";
    try { n = e == null ? "" : (e.Name ?? ""); } catch { }
    return n;
};

// A pattern, said: its name and whether it is the solid fill.
Func<Document, ElementId, string> patternSaid = delegate (Document d, ElementId id)
{
    if (id == null || id == ElementId.InvalidElementId) return "none";
    var fp = d.GetElement(id) as FillPatternElement;
    if (fp == null) return "a pattern this document cannot find";
    bool solid = false;
    try { solid = fp.GetFillPattern().IsSolidFill; } catch { }
    return "\"" + nameOf(fp) + "\"" + (solid ? " (solid fill)" : "");
};

Func<Document, ElementId, bool> isSolid = delegate (Document d, ElementId id)
{
    if (id == null || id == ElementId.InvalidElementId) return false;
    var fp = d.GetElement(id) as FillPatternElement;
    if (fp == null) return false;
    try { return fp.GetFillPattern().IsSolidFill; } catch { return false; }
};

string wantedSource = plainTitle(sourceDocumentTitle);
string askedType = (typeName ?? "").Trim();
bool byDefault = askedType.Length == 0 || string.Equals(askedType, "solid fill", StringComparison.OrdinalIgnoreCase);
string askedNew = (newName ?? "").Trim();
if (string.Equals(askedNew, "none", StringComparison.OrdinalIgnoreCase)) askedNew = "";

// Characters Revit refuses in a type's name - refused here by name, before
// anything is copied, rather than by Revit half-way.
char[] forbidden = { '\\', ':', '{', '}', '[', ']', '|', ';', '<', '>', '?', '`', '~' };

if (doc == null || !doc.IsFamilyDocument)
{
    notAFamily = doc != null;
    refused = "This copies a filled region type into the FAMILY open in the Family Editor, and the document in " +
              "front is a project. Into a project, use TRANSFER_PROJECT_STANDARDS with kinds \"filled region types\". " +
              "NOTHING WAS COPIED.";
}
else if (wantedSource.Length == 0)
{
    refused = "Name the open project to copy the filled region type from. NOTHING WAS COPIED.";
}
else if (askedNew.Length > 0 && askedNew.IndexOfAny(forbidden) >= 0)
{
    refused = "\"" + askedNew + "\" cannot be a type's name in Revit - it may not hold any of \\ : { } [ ] | ; < > ? ` ~. " +
              "NOTHING WAS COPIED.";
}
else
{
    // THE SOURCE: another PROJECT open in this Revit, named exactly. A link is
    // never one, and a family of that name is said, not used.
    Document source = null;
    var openTitles = new List<string>();
    var matches = new List<string>();
    bool matchedFamily = false;
    bool matchedLink = false;
    foreach (Document candidate in app.Documents)
    {
        if (candidate == null) continue;
        if (candidate.Equals(doc)) continue;
        string title = "";
        string path = "";
        try { title = candidate.Title ?? ""; } catch { }
        try { path = candidate.PathName ?? ""; } catch { }
        bool isLink = false;
        try { isLink = candidate.IsLinked; } catch { }
        if (!isLink && !candidate.IsFamilyDocument) openTitles.Add(title);

        string fileName = "";
        try { fileName = System.IO.Path.GetFileName(path) ?? ""; } catch { }
        bool named = plainTitle(title) == wantedSource ||
                     (fileName.Length > 0 && plainTitle(fileName) == wantedSource);
        if (!named) continue;
        if (isLink) { matchedLink = true; continue; }
        if (candidate.IsFamilyDocument) { matchedFamily = true; continue; }
        source = candidate;
        matches.Add(title + (path.Length > 0 ? " (" + path + ")" : ""));
    }

    if (matches.Count > 1)
    {
        refused = "Two open projects carry the name '" + sourceDocumentTitle + "': " +
                  string.Join("; ", matches.ToArray()) + ". Close the one not meant. NOTHING WAS COPIED.";
        source = null;
    }
    else if (source == null)
    {
        refused = "No other open project is named '" + sourceDocumentTitle + "'" +
                  (matchedFamily ? " - a FAMILY of that name is open, and the type comes from a project here" : "") +
                  (matchedLink ? " - a LINK of that name is loaded, and a link is never the source" : "") +
                  ". The project has to be open in this Revit beside the family; open projects now: " +
                  (openTitles.Count == 0 ? "none" : string.Join(", ", openTitles.ToArray())) +
                  ". NOTHING WAS COPIED.";
    }

    if (source != null)
    {
        // The source's filled region types, by name - collector order is not
        // stable, so the default pick is made in name order.
        var sourceTypes = new FilteredElementCollector(source).OfClass(typeof(FilledRegionType))
            .Cast<FilledRegionType>().OrderBy(t => nameOf(t), StringComparer.OrdinalIgnoreCase).ToList();

        // The regions drawn in the source, in a flat view a copy can be taken from.
        Func<Document, ElementId, View> flatView = delegate (Document d, ElementId id)
        {
            var v = id == null || id == ElementId.InvalidElementId ? null : d.GetElement(id) as View;
            return v == null || v.IsTemplate || v is View3D || v is ViewSchedule ? null : v;
        };
        var drawn = new FilteredElementCollector(source).OfClass(typeof(FilledRegion)).ToElements()
            .Where(r => flatView(source, r.OwnerViewId) != null)
            .OrderBy(r => r.GroupId == ElementId.InvalidElementId ? 0 : 1).ToList();

        FilledRegionType chosen = null;
        string howChosen = "";
        if (askedType.Length > 0)
        {
            chosen = sourceTypes.FirstOrDefault(t => string.Equals(nameOf(t), askedType, StringComparison.Ordinal));
            if (chosen == null)
                chosen = sourceTypes.FirstOrDefault(t => string.Equals(nameOf(t), askedType, StringComparison.OrdinalIgnoreCase));
            if (chosen != null) howChosen = "by its name";
        }
        if (chosen == null && byDefault)
        {
            var solidOnes = sourceTypes.Where(t => !t.IsMasking && isSolid(source, t.ForegroundPatternId)).ToList();
            // Only a type drawn somewhere can come over, so one that is goes before one that is not.
            var drawnOnes = solidOnes.Where(t => drawn.Any(r => r.GetTypeId() == t.Id)).ToList();
            if (drawnOnes.Count > 0) solidOnes = drawnOnes;
            chosen = solidOnes.FirstOrDefault(t => string.Equals(nameOf(t), "Solid Black", StringComparison.OrdinalIgnoreCase));
            if (chosen != null) howChosen = "by default - \"Solid Black\", whose foreground is the solid fill";
            else if (solidOnes.Count > 0)
            {
                chosen = solidOnes[0];
                howChosen = "by default - the first type by name whose foreground is the solid fill (" +
                            solidOnes.Count + " such in '" + source.Title + "': " +
                            string.Join(", ", solidOnes.Select(t => nameOf(t)).Take(10)) + ")";
            }
        }

        string sourceList = sourceTypes.Count == 0 ? "none"
            : string.Join(", ", sourceTypes.Select(t => nameOf(t)).Take(30));

        // The family's own filled region types, read before anything is copied.
        var hereTypes = new FilteredElementCollector(doc).OfClass(typeof(FilledRegionType))
            .Cast<FilledRegionType>().ToList();
        var hereNames = new HashSet<string>(hereTypes.Select(t => nameOf(t)), StringComparer.OrdinalIgnoreCase);
        string hereList = hereTypes.Count == 0 ? "none"
            : string.Join(", ", hereTypes.Select(t => nameOf(t)).OrderBy(n => n).Take(30));

        if (chosen == null)
        {
            refused = (byDefault
                          ? "'" + source.Title + "' has no filled region type whose foreground is the solid fill, masking types left out."
                          : "'" + source.Title + "' has no filled region type called \"" + askedType + "\".") +
                      " It holds: " + sourceList + ". NOTHING WAS COPIED.";
        }
        else
        {
            string fromName = nameOf(chosen);
            string finalName = askedNew.Length > 0 ? askedNew : fromName;

            if (hereNames.Contains(finalName))
            {
                refused = "This family already has a filled region type called \"" + finalName + "\" - draw with it " +
                          "(DRAW_FAMILY_FILLED_REGION, regionType \"" + finalName + "\"), or make another from it with " +
                          "DUPLICATE_TYPE. The family holds: " + hereList + ". NOTHING WAS COPIED.";
            }
            else if (hereNames.Contains(fromName))
            {
                refused = "This family already has a filled region type called \"" + fromName + "\", the name it has in '" +
                          source.Title + "' - Revit would use the family's own and bring nothing. Make \"" + finalName +
                          "\" from it with DUPLICATE_TYPE instead. NOTHING WAS COPIED.";
            }
            else
            {
                bool sourceSolid = isSolid(source, chosen.ForegroundPatternId);
                int typesBefore = hereTypes.Count;

                // A 2D family is a detail item or an annotation, a title block with it.
                Category familyKind = null;
                try { familyKind = doc.OwnerFamily.FamilyCategory; } catch { }
                bool flatFamily = familyKind != null && (familyKind.CategoryType == CategoryType.Annotation ||
                                                         familyKind.Id == new ElementId(BuiltInCategory.OST_DetailComponents));
                var ofChosen = drawn.Where(r => r.GetTypeId() == chosen.Id).Take(5).ToList();
                // Where the region lands: the view in front if it is a flat one, else a plan, else any.
                var into = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
                    .Where(v => flatView(doc, v.Id) != null && v.ViewType != ViewType.ProjectBrowser &&
                                v.ViewType != ViewType.SystemBrowser && v.ViewType != ViewType.Internal && v.ViewType != ViewType.Undefined)
                    .OrderBy(v => doc.ActiveView != null && v.Id == doc.ActiveView.Id ? 0 : v is ViewPlan ? 1 : 2)
                    .ThenBy(v => nameOf(v), StringComparer.Ordinal).Take(4).ToList();

                if (!flatFamily && typesBefore == 0)
                    refused = "Revit keeps no filled region type in a 3D family" + (familyKind == null ? "" : " (this one is " + familyKind.Name + ")") +
                              ": it offers a masking region alone there, and refuses the copy. Put the fill in a Detail Item " +
                              "family, copy \"" + fromName + "\" into that one, and nest it in this family. NOTHING WAS COPIED.";
                else if (ofChosen.Count == 0)
                    refused = "\"" + fromName + "\" is in '" + source.Title + "' but no region of it is drawn there, and Revit " +
                              "brings a filled region type into a family only on a drawn region. Draw one small region of it in that " +
                              "project - DRAW_FAMILY_FILLED_REGION does it there too - then ask again, and delete it after. Types drawn there now: " +
                              (drawn.Count == 0 ? "none" : string.Join(", ", sourceTypes.Where(t => drawn.Any(r => r.GetTypeId() == t.Id)).Select(t => nameOf(t)).Take(30))) +
                              ". NOTHING WAS COPIED.";
                else if (into.Count == 0)
                    refused = "This family has no plan, sheet or other flat view for the region to land in. NOTHING WAS COPIED.";
                else
                {

                // The family's fill patterns before the copy. CopyElements hands
                // back the copies of the ids passed in, not what they drag along,
                // so what came with the type is found by the difference.
                var patternsBefore = new HashSet<ElementId>(
                    new FilteredElementCollector(doc).OfClass(typeof(FillPatternElement)).ToElementIds());

                // The line styles too: a region brings the style of its outline, and that stays.
                Func<List<string>> lineStyles = delegate
                {
                    var names = new List<string>();
                    try { foreach (Category s in doc.Settings.Categories.get_Item(BuiltInCategory.OST_Lines).SubCategories) names.Add(s.Name); } catch { }
                    return names;
                };
                var stylesBefore = lineStyles();

                var options = new CopyPasteOptions();
                if (duplicateTypes != null) options.SetDuplicateTypeNamesHandler(duplicateTypes);
                var typesHere = new HashSet<ElementId>(hereTypes.Select(t => t.Id));

                // One region after another, each into one view after another, until one arrives.
                // A try Revit refuses is rolled back on its own, so nothing of it stays.
                FilledRegionType landed = null;
                string viewTaken = "";
                string lastWords = "";
                foreach (var region in ofChosen)
                {
                    foreach (var view in into)
                    {
                        using (var attempt = new SubTransaction(doc))
                        {
                            attempt.Start();
                            try
                            {
                                var arrived = ElementTransformUtils.CopyElements(flatView(source, region.OwnerViewId),
                                    new List<ElementId> { region.Id }, view, Transform.Identity, options);
                                var copies = arrived.Where(id => doc.GetElement(id) is FilledRegion).ToList();
                                if (copies.Count > 0) doc.Delete(copies);
                                landed = new FilteredElementCollector(doc).OfClass(typeof(FilledRegionType)).Cast<FilledRegionType>()
                                    .FirstOrDefault(t => !typesHere.Contains(t.Id));
                                if (landed == null) lastWords = "the copy was made and no filled region type came with it";
                            }
                            catch (Exception ex)
                            {
                                if (ex.GetType().Name == "OperationCanceledException")
                                    throw new InvalidOperationException("Revit asked about a type name already in the family while " +
                                        "copying \"" + fromName + "\", and the question was declined - NOTHING IS KEPT.");
                                landed = null;
                                lastWords = ex.Message;
                            }
                            if (landed != null) { attempt.Commit(); viewTaken = nameOf(view); } else attempt.RollBack();
                        }
                        if (landed != null) break;
                    }
                    if (landed != null) break;
                }

                if (landed == null)
                    refused = "Revit would not copy a drawn region of \"" + fromName + "\" from '" + source.Title + "' into this family, in " +
                              ofChosen.Count + " region(s) and " + into.Count + " view(s) tried: " + lastWords + " NOTHING WAS COPIED.";
                else
                {
                foreach (var pid in new FilteredElementCollector(doc).OfClass(typeof(FillPatternElement)).ToElementIds())
                    if (!patternsBefore.Contains(pid)) alsoCopied.Add("fill pattern " + patternSaid(doc, pid));
                foreach (var style in lineStyles())
                    if (!stylesBefore.Contains(style)) alsoCopied.Add("line style \"" + style + "\"");

                if (askedNew.Length > 0 && !string.Equals(nameOf(landed), askedNew, StringComparison.Ordinal))
                {
                    try { landed.Name = askedNew; }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException("The type arrived as \"" + nameOf(landed) + "\" but Revit would not " +
                            "name it \"" + askedNew + "\": " + ex.Message + " NOTHING IS KEPT.");
                    }
                }

                // READ BACK in the family, by id.
                var readBack = doc.GetElement(landed.Id) as FilledRegionType;
                if (readBack == null)
                    throw new InvalidOperationException("The copied type could not be found again in this family. NOTHING IS KEPT.");
                string gotName = nameOf(readBack);
                if (!string.Equals(gotName, finalName, StringComparison.Ordinal))
                    throw new InvalidOperationException("The copied type reads back as \"" + gotName + "\", not \"" + finalName +
                        "\". NOTHING IS KEPT.");
                var fg = readBack.ForegroundPatternId;
                if (fg != null && fg != ElementId.InvalidElementId && !(doc.GetElement(fg) is FillPatternElement))
                    throw new InvalidOperationException("The copied type's foreground pattern is not a pattern in this family. " +
                        "NOTHING IS KEPT.");
                bool gotSolid = isSolid(doc, fg);
                if (gotSolid != sourceSolid)
                    throw new InvalidOperationException("\"" + fromName + "\" has " + (sourceSolid ? "" : "no ") + "solid " +
                        "foreground in '" + source.Title + "' but reads back " + (gotSolid ? "solid" : "not solid") +
                        " here. NOTHING IS KEPT.");
                int typesAfter = new FilteredElementCollector(doc).OfClass(typeof(FilledRegionType)).GetElementCount();
                if (typesAfter != typesBefore + 1)
                    throw new InvalidOperationException("The family held " + typesBefore + " filled region type(s) and now " +
                        "holds " + typesAfter + " - one more was asked for. NOTHING IS KEPT.");

                string colour = "not set";
                try
                {
                    var c = readBack.ForegroundPatternColor;
                    if (c != null && c.IsValid) colour = "RGB " + c.Red + "-" + c.Green + "-" + c.Blue;
                }
                catch { }
                int weight = 0;
                try { weight = readBack.LineWeight; } catch { }

                copiedTypeId = readBack.Id;
                copiedType = "\"" + gotName + "\": foreground " + patternSaid(doc, fg) + ", colour " + colour +
                             ", background " + patternSaid(doc, readBack.BackgroundPatternId) +
                             ", line weight " + weight + (readBack.IsMasking ? ", masking" : "");

                findings.Add("Copied \"" + fromName + "\" from '" + source.Title + "' into the family '" + doc.Title + "'" +
                             (askedNew.Length > 0 ? " as \"" + gotName + "\"" : "") + " - read back: " + copiedType + ".");
                findings.Add("Taken " + howChosen + ". It came on a region drawn there, copied into \"" + viewTaken + "\"; the copy of the region is deleted again.");
                findings.Add(alsoCopied.Count == 0
                    ? "No new fill pattern came with it - its foreground " + patternSaid(doc, fg) + " is one the family already had."
                    : "Came with it: " + string.Join(", ", alsoCopied.ToArray()) + ".");
                if (duplicateTypes != null)
                {
                    string asked = "";
                    try { asked = duplicateTypes.ToString(); } catch { }
                    if (asked.Length > 0 && !asked.StartsWith("not asked", StringComparison.OrdinalIgnoreCase))
                        findings.Add("Revit's Duplicate Types question: " + asked + " - nothing already in the family was overwritten.");
                }
                findings.Add("DRAW_FAMILY_FILLED_REGION can now draw with regionType \"" + gotName + "\". '" +
                             source.Title + "' was only read.");
                }
                }
            }
        }
    }
}

if (refused.Length > 0) findings.Add(refused);
