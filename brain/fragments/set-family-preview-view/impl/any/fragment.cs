// NOT STANDALONE. Assumes `doc` and `viewName` are in scope; leaves
// `previewView`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// THE VIEW A FAMILY'S PREVIEW PICTURE IS TAKEN FROM - the picture the family
// browser and Windows Explorer show - set to a named view of the family in
// front, and refreshed on every save. A clean 3D view, reference planes
// hidden, makes the picture people choose the family by.
//
// The picture itself is made by Revit when the family is saved: this sets
// where it comes from, and the next save draws it. SAVE_DOCUMENT saves.
//
// READ BACK: the preview view is read off the document's settings again.
//
// VERSION 2 (2026-12-28, FRAGMENT-ISSUES row 5b-2776): when it is already the
// view asked for, that is said, and `previewView` - what this call set - stays
// empty, so the outcome reads NOTHING CHANGED and not KEPT.

var findings = new List<string>();
string refused = null;
var previewView = "";

View view = null;
foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
{
    var v = element as View;
    if (v != null && !v.IsTemplate && string.Equals(v.Name, (viewName ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) { view = v; break; }
}

if (!doc.IsFamilyDocument) refused = "This is a project, not a family, so NOTHING WAS CHANGED. Open the family first.";
else if (view == null) refused = "No view is named \"" + viewName + "\" in this family. NOTHING WAS CHANGED.";

if (refused == null)
{
    var settings = doc.GetDocumentPreviewSettings();
    if (!settings.IsViewIdValidForPreview(view.Id))
        refused = "Revit will not take a preview from \"" + view.Name + "\". A plan, elevation or 3D view will do. NOTHING WAS CHANGED.";
    else
    {
        try
        {
            // VERSION 2: looked at before it is set. The refresh is asked for either way.
            // Whether it is KEPT is not this code's to say: Revit 2024 counts no
            // element in it, and D-160 rolls such a change back (row 5b-2776).
            var alreadySo = settings.PreviewViewId == view.Id;
            if (!alreadySo) settings.PreviewViewId = view.Id;
            settings.ForceViewUpdate(true);
            var back = doc.GetElement(doc.GetDocumentPreviewSettings().PreviewViewId) as View;
            if (!alreadySo) previewView = back == null ? "" : back.Name;
            if (alreadySo)
                findings.Add("The preview picture is ALREADY taken from \"" + view.Name + "\", so NOTHING WAS CHANGED.");
            else if (previewView == view.Name)
                findings.Add("The preview view was set to \"" + view.Name + "\" and read back. The outcome line says whether that was kept.");
            else refused = "Asked for \"" + view.Name + "\" and the preview reads back as \"" + previewView + "\".";
        }
        catch (Exception ex) { refused = "Revit refused: " + ex.Message + ". NOTHING WAS CHANGED."; }
    }
}
if (refused != null) findings.Add(refused);
