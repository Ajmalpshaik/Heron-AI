// NOT STANDALONE. Assumes `doc`, `app`, `sourceDocumentTitle` and
// `nameContains` are in scope, and leaves `created`, `clashed`, `weakened` and
// `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). The undo belongs to THIS
// document - the source project is only read, never written to.
//
// A LINE STYLE IS A SUBCATEGORY, NOT AN ELEMENT.
//
// There is nothing to CopyElements. Each style is built here with
// NewSubcategory and then given the source's weight, colour and pattern, which
// is why this fragment looks different from the other two transfer fragments
// despite doing the same kind of job.
//
// THE PATTERN IS A SEPARATE ELEMENT, AND IT IS WHERE THIS FAILS QUIETLY.
//
// A style whose pattern is missing here lands SOLID - present, correctly
// named, right colour, right weight, drawing the wrong thing, and discovered
// on an issued drawing. So the pattern is matched by NAME first, and brought
// over as an element when there is no match. If even that fails the style is
// still made, left solid, and named in `weakened` instead of `created`.
//
// AN EXISTING NAME IS NEVER OVERWRITTEN. Two projects can hold one name with
// different weights, and quietly replacing this project's standards with
// another's is worse than doing nothing.
//
// NO ElementId IS EVER TURNED INTO AN int - that value changed width at 2024.
// Ids are compared with ElementId.InvalidElementId and resolved with
// GetElement, which reads the same on every release.
//
// VERSION 2 (2026-12-21) - THE SOURCE IS NEVER A LINK, AND NEVER A GUESS. Same
// code as TRANSFER_OBJECT_STYLES_BETWEEN_DOCUMENTS version 2 (row 5b-1342).
// Version 1 took the LAST open project whose title contained the text, without
// a word when several did, and a loaded link was taken like any open project.
//
// VERSION 3 (2026-12-26, issue #2121) - A REFUSAL IS NOT A NAME CLASH. A style
// Revit would not make was listed in `clashed` by its bare name, which reads as
// "already here". It is still listed there, now saying it is not a clash and
// giving Revit's own words. And a weight or a colour Revit would not
// set is named in `weakened`: version 2 swallowed it and called the style made.

var created = new List<string>();
var clashed = new List<string>();
var weakened = new List<string>();
string refused = "";

string wantedTitle = (sourceDocumentTitle ?? "").Trim();
string filterText = (nameContains ?? "").Trim();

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
    // A LINKED model is in app.Documents too, under its own title, and is
    // never a source here.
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

var sourceLines = source == null ? null : Category.GetCategory(source, BuiltInCategory.OST_Lines);
var hereLines = Category.GetCategory(doc, BuiltInCategory.OST_Lines);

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
else if (sourceLines == null || hereLines == null)
{
    refused = "The Lines category could not be read in one of the two projects.";
}
else
{
    // What is already here, by name. Read once: this decides skip-or-build for
    // every style, and re-reading it inside the loop would miss the ones this
    // fragment has just made.
    var hereByName = new Dictionary<string, int>();
    foreach (Category existing in hereLines.SubCategories)
    {
        string existingName = "";
        try { existingName = existing.Name ?? ""; } catch { }
        if (existingName.Length > 0 && !hereByName.ContainsKey(existingName))
            hereByName.Add(existingName, 1);
    }

    // VERSION 4 (row 5b-2993): Revit calls the styles it ships "<Thin Lines>" and
    // shows them as Thin Lines, so a pair of < > round the whole name and capitals
    // are left aside - in the words typed, and in what counts as here already.
    Func<string, string> bareStyle = text =>
    {
        var t = (text ?? "").Trim();
        return t.Length > 2 && t[0] == '<' && t[t.Length - 1] == '>' ? t.Substring(1, t.Length - 2).Trim() : t;
    };

    // Line patterns already in this project, by name. Matching by NAME is the
    // whole point: the same pattern in two projects has two different ids, and
    // an id carried across from the source means nothing here.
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

    var wanted = new List<Category>();
    foreach (Category candidate in sourceLines.SubCategories)
    {
        string candidateName = "";
        try { candidateName = candidate.Name ?? ""; } catch { }
        if (candidateName.Length == 0) continue;
        if (filterText.Length > 0 &&
            candidateName.IndexOf(filterText, StringComparison.OrdinalIgnoreCase) < 0 &&
            bareStyle(candidateName).IndexOf(bareStyle(filterText), StringComparison.OrdinalIgnoreCase) < 0) continue;
        wanted.Add(candidate);
    }

    if (wanted.Count == 0)
    {
        refused = "No line styles in '" + source.Title + "'" +
                  (filterText.Length > 0 ? " matching '" + filterText + "'" : "") + ".";
    }
    else
    {
        var copyOptions = new CopyPasteOptions();

        foreach (var one in wanted)
        {
            string name = "";
            try { name = one.Name ?? ""; } catch { }

            if (hereByName.ContainsKey(name))
            {
                clashed.Add(name + " (already here, left as it was)");
                continue;
            }
            var hereAs = hereByName.Keys.FirstOrDefault(n => string.Equals(bareStyle(n), bareStyle(name), StringComparison.OrdinalIgnoreCase));
            if (hereAs != null)
            {
                clashed.Add(name + " (already here as '" + hereAs + "', left as it was)");
                continue;
            }

            try
            {
                var made = doc.Settings.Categories.NewSubcategory(hereLines, name);
                if (made == null)
                {
                    clashed.Add(name + " (Revit made nothing)");
                    continue;
                }

                // VERSION 3: what did not come across, for `weakened`.
                var lost = new List<string>();

                try
                {
                    int weight = one.GetLineWeight(GraphicsStyleType.Projection) ?? 1;
                    made.SetLineWeight(weight, GraphicsStyleType.Projection);
                }
                catch (Exception ex) { lost.Add("its line weight was not set: " + ex.Message); }

                try
                {
                    var colour = one.LineColor;
                    if (colour != null && colour.IsValid)
                        made.LineColor = new Color(colour.Red, colour.Green, colour.Blue);
                }
                catch (Exception ex) { lost.Add("its colour was not set: " + ex.Message); }

                // The pattern. A built-in one - solid - has no LinePatternElement
                // behind it in the source, so GetElement returns null and there is
                // nothing to carry: solid here is already solid there.
                string patternName = "";
                bool patternWanted = false;
                try
                {
                    var sourcePatternId = one.GetLinePatternId(GraphicsStyleType.Projection);
                    if (sourcePatternId != null && sourcePatternId != ElementId.InvalidElementId)
                    {
                        var sourcePattern = source.GetElement(sourcePatternId) as LinePatternElement;
                        if (sourcePattern != null)
                        {
                            patternWanted = true;
                            try { patternName = sourcePattern.Name ?? ""; } catch { }

                            ElementId here = ElementId.InvalidElementId;
                            if (patternName.Length > 0 && patternsHere.ContainsKey(patternName))
                            {
                                here = patternsHere[patternName];
                            }
                            else
                            {
                                var toCopy = new List<ElementId>();
                                toCopy.Add(sourcePatternId);
                                var arrived = ElementTransformUtils.CopyElements(
                                    source, toCopy, doc, Transform.Identity, copyOptions);
                                foreach (var id in arrived)
                                {
                                    var landed = doc.GetElement(id) as LinePatternElement;
                                    if (landed == null) continue;
                                    here = landed.Id;
                                    // Remember it: several styles usually share one
                                    // pattern, and copying it again would make a
                                    // second pattern with the same name.
                                    if (patternName.Length > 0 && !patternsHere.ContainsKey(patternName))
                                        patternsHere.Add(patternName, here);
                                    break;
                                }
                            }

                            if (here != ElementId.InvalidElementId)
                            {
                                made.SetLinePatternId(here, GraphicsStyleType.Projection);
                                patternWanted = false;
                            }
                        }
                    }
                }
                catch { }

                if (patternWanted)
                {
                    // Made, named right, and drawing solid when it should not be.
                    // Reported apart from `created` because this is precisely what
                    // gets found on an issued sheet rather than here.
                    lost.Add("pattern '" + patternName + "' could not be brought over - " +
                             "the style is here and draws SOLID");
                }

                if (lost.Count > 0)
                {
                    weakened.Add(name + " (" + string.Join("; ", lost.ToArray()) + ")");
                }
                else
                {
                    created.Add(name);
                }
            }
            catch (Exception ex)
            {
                // VERSION 3: a refusal is not a name clash - see the header.
                clashed.Add(name + " (NOT a name clash - Revit refused it: " + ex.Message + ")");
            }
        }
    }
}
