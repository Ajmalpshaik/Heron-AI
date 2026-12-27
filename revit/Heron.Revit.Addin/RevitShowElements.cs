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
    /// draw. Only when NONE remain is it refused, in words that say which.
    ///
    /// ONLY THE MODEL THE CHANGE WAS MADE IN, BY ITS FILE (row 5b-2397). The
    /// title alone was compared, so with two open files of one name the elements
    /// of the other one that share an id were selected. The rule is
    /// RevitPinnedModel's, the words HeronPicture's. A record from before it says
    /// no file: then the title decides, and two open models of that title are
    /// refused. One that names no model selects nothing.
    ///
    /// ONLY WHAT A MODELLER COULD PICK BY HAND (row 5b-2401). Revit counts
    /// things beside a change that nobody can click: one new wall came with an
    /// element of no category, so Properties said "Multiple Categories Selected"
    /// and never showed the wall. CannotBePicked leaves those out and the answer
    /// counts them. Hidden in this view is no reason: it can be shown again.
    ///
    /// A ZOOM NO OPEN VIEW CAN SHOW IS SAID IN THE PANE'S WORDS (row 5b-2401).
    /// Revit asks whether to search the closed views and the dialog watch still
    /// answers Cancel: Heron opens no view here. The refusal is written here, so
    /// HeronDialogNote.Attach leaves its message alone and only adds what Revit
    /// asked. A dialog Heron could not close keeps the general words.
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

            // After `gone` is counted: what is left out is in the model.
            var leftOut = found.RemoveAll(id => CannotBePicked(doc.GetElement(id), doc.IsFamilyDocument));

            if (found.Count == 0)
                return Json.Error("nothing_to_show",
                    HeronActivity.NothingWords(wanted.Count, doc.Title, gone, types, leftOut));

            front.Selection.SetElementIds(found);
            if (zoom)
            {
                front.ShowElements(found);
                if (NoViewShowsThem())
                    return Json.Error("not_in_open_view", HeronActivity.NotZoomedWords(found.Count,
                        found.FindAll(id => doc.GetElement(id) is View).Count, leftOut));
            }

            return Json.Ok(
                Json.Num("selected", found.Count),
                Json.Num("gone", Math.Max(0, gone)),
                Json.Num("leftOut", leftOut),
                Json.Str("document", doc.Title),
                Json.Str("said", HeronActivity.ShownWords(zoom, found.Count, doc.Title, gone, types, leftOut)));
        }

        /// <summary>
        /// Is this something no modeller can pick, in a view or in the Project
        /// Browser? Only what is certain: an element with NO CATEGORY, and a
        /// view template. All else stays, a view and an element hidden here too.
        ///
        /// NOT IN THE FAMILY EDITOR FOR WHAT IS DRAWN THERE. A form, a line and
        /// a label there can read no category and are picked by hand every day -
        /// measured, and MOVE_ELEMENTS keeps the same rule (rows 5b-2046 and
        /// 5b-2311). Model text and a flip control are kept with them.
        ///
        /// NOT Revit's SelectableInViewFilter: its own notes say it is not
        /// reliable for an element the view does not show, which is most of what
        /// is asked for here.
        /// </summary>
        private static bool CannotBePicked(Element element, bool inFamily)
        {
            if (element == null) return true;
            var view = element as View;
            if (view != null) return view.IsTemplate;
            if (element.Category != null) return false;
            return !(inFamily && (element is GenericForm || element is CurveElement || element is TextElement
                                  || element is ModelText || element is Control));
        }

        /// <summary>
        /// Did Revit ask something instead of zooming, and take Heron's Cancel?
        /// False while a dialog is still open: that one is not put in small words.
        /// </summary>
        private static bool NoViewShowsThem()
        {
            if (!HeronDialogWatch.Refused) return false;
            foreach (var met in HeronDialogWatch.Armed.Dialogs)
                if (met.Answer == 0) return false;
            return true;
        }
    }
}
