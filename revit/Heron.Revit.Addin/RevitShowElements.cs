// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Heron.Bridge;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// `show_elements` (D-163): select elements by id in the model on screen,
    /// and zoom to them when asked - the Activity pane's Select and Zoom.
    ///
    /// EXECUTE, AND FIXED CODE. It changes what is selected and what the view
    /// shows, never what exists: no transaction, so it runs with Changes OFF,
    /// like select_by_category. Selection and ShowElements need none.
    ///
    /// TOLERANT OF WHAT IS GONE. A change listed in the pane may be minutes
    /// old; elements deleted or undone since are skipped and counted, never a
    /// reason to select nothing. Types are skipped too - there is nothing to
    /// draw. Only when NONE remain is it refused.
    ///
    /// ONLY THE MODEL THE CHANGE WAS MADE IN, BY ITS FILE (row 5b-2397). The
    /// title alone was compared, so with two open files of one name the elements
    /// of the other one that share an id were selected. The rule is
    /// RevitPinnedModel's, the words HeronPicture's. A record from before it says
    /// no file: then the title decides, and two open models of that title are
    /// refused. One that names no model selects nothing.
    /// </summary>
    internal static class RevitShowElements
    {
        public static string Show(UIApplication app, string ids, bool zoom, string request)
        {
            var front = app == null ? null : app.ActiveUIDocument;
            var doc = front == null ? null : front.Document;
            if (doc == null)
                return Json.Error("no_document", "No model is open in Revit. Nothing was selected.");

            var document = Json.ReadString(request, "document");
            var file = Json.ReadString(request, "documentPath");
            string code = null;
            if (string.IsNullOrEmpty(document))
            {
                code = "wrong_document";
            }
            else
            {
                var refusal = RevitPinnedModel.NotInFront(app, request, "selected", (made, inFront) => made);
                if (refusal != null) code = Json.ReadString(refusal, "error");
                // MADE IN A MODEL WITH NO FILE, and the one of its name in front has
                // one: that model saved since, or another. Nothing here can tell.
                else if (file != null && file.Length == 0 && RevitPinnedModel.HasFile(doc))
                    code = "no_such_document";
            }
            if (code != null)
                return Json.Error(code, HeronPicture.ForAChange(code, document, file, doc.Title));

            var wanted = new HashSet<string>(StringComparer.Ordinal);
            foreach (var part in (ids ?? "").Split(','))
            {
                var trimmed = part.Trim();
                if (trimmed.Length > 0) wanted.Add(trimmed);
            }
            if (wanted.Count == 0)
                return Json.Error("bad_request_value", "No element ids were given. Nothing was selected.");

            // Found by the model's own ids - no ElementId is built from a number
            // here, so nothing depends on 2024's change from int to long.
            var found = new List<ElementId>();
            var types = 0;
            foreach (var id in new FilteredElementCollector(doc).WhereElementIsNotElementType().ToElementIds())
            {
                if (!wanted.Contains(id.ToString())) continue;
                found.Add(id);
                if (found.Count == wanted.Count) break;
            }
            foreach (var id in new FilteredElementCollector(doc).WhereElementIsElementType().ToElementIds())
            {
                if (wanted.Contains(id.ToString())) types++;
            }
            var gone = wanted.Count - found.Count - types;

            if (found.Count == 0)
            {
                return Json.Error("nothing_to_show",
                    "None of the " + wanted.Count + " element(s) of this change is in \"" + doc.Title
                    + "\" now - deleted or undone since. Nothing was selected.");
            }

            front.Selection.SetElementIds(found);
            if (zoom) front.ShowElements(found);

            var said = (zoom ? "Selected and zoomed to " : "Selected ") + found.Count + " element(s) in \""
                     + doc.Title + "\"."
                     + (gone > 0 ? " " + gone + " are no longer in the model." : "")
                     + (types > 0 ? " " + types + " were types, with nothing to draw." : "")
                     + " Nothing in the model changed.";
            return Json.Ok(
                Json.Num("selected", found.Count),
                Json.Num("gone", Math.Max(0, gone)),
                Json.Str("document", doc.Title),
                Json.Str("said", said));
        }
    }
}
