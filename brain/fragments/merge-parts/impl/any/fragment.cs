// NOT STANDALONE. Assumes `doc` and `elements` are in scope; leaves `merged`,
// `mergedPart`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// ADJACENT PARTS MERGED BACK INTO ONE - Merge Parts. Revit's own test decides
// whether the set can merge: the parts must touch and share a material and
// source; a set that cannot is refused with the reason, nothing changed.
//
// READ BACK: the merge's part maker is looked up again after a regeneration;
// its id is what `mergedPart` returns - Revit's handle on the merged part.
//
// VERSION 2 (row 5b-2341): a merge that made nothing, and a test Revit could not
// answer, now say so in `refused`; a part given twice is one part.

var findings = new List<string>();
string refused = null;
var merged = 0;
ElementId mergedPart = ElementId.InvalidElementId;

var parts = new List<ElementId>();
foreach (var element in elements) if (element is Part && !parts.Contains(element.Id)) parts.Add(element.Id);

if (parts.Count < 2) refused = "Two parts or more are needed to merge. NOTHING WAS MERGED.";
else
{
    bool ok = false;
    string testFailed = null;
    try { ok = PartUtils.ArePartsValidForMerge(doc, parts); } catch (Exception ex) { testFailed = ex.Message; }
    if (testFailed != null) refused = "Revit could not say whether these parts can merge: " + testFailed + " NOTHING WAS MERGED.";
    else if (!ok) refused = "Revit will not merge these parts - they must touch and share a material and source. NOTHING WAS MERGED.";
}
if (refused == null)
{
    try
    {
        var maker = PartUtils.CreateMergedPart(doc, parts);
        doc.Regenerate();
        if (maker != null && doc.GetElement(maker.Id) != null)
        {
            merged = parts.Count;
            mergedPart = maker.Id;
            findings.Add(parts.Count + " part(s) merged into one, read back.");
        }
        else refused = "Revit took the merge and made no merged part, and gave no reason. NOTHING WAS MERGED.";
    }
    catch (Exception ex) { refused = "Revit refused the merge: " + ex.Message + ". NOTHING WAS MERGED."; }
}
if (refused != null) findings.Add(refused);
