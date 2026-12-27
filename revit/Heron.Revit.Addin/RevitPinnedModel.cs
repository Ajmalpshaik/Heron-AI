// Heron-Agent:  none
// Heron-Step:   4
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
    /// Which open model a request is about, for the picture, Select by Category
    /// and every list reader - FRAGMENT-ISSUES row 5b-2389, issue #2297 - and for
    /// isolate, hide, reset and a move, row 5b-2395.
    ///
    /// THE CHAT'S OWN MODEL, NEVER THE WINDOW IN FRONT (Constitution 12b). A
    /// request names it the way a write does: `document`, its title, and
    /// `documentPath` when it was saved. The list readers asked for the model in
    /// front instead, so a chat whose model was open behind another was refused
    /// until the modeller brought it forward - and Select by Category had by then
    /// made its selection in the other file.
    ///
    /// THE RULE IS HeronPicture'S, proved without Revit: the path decides alone,
    /// else a title only one open model has. This file only lists what is open and
    /// hands back the model. Not open, or two of one title, is a refusal and never
    /// the model in front.
    ///
    /// A REQUEST THAT NAMES NO MODEL gets the one in front, as before: the first
    /// request of a chat, which is what pins, and every request of a chat older
    /// than this. An add-in older than this reads the front whatever is named, and
    /// the chat's own pin refuses that answer, as before.
    ///
    /// AND WHAT TELLS TWO OF ONE TITLE APART (row 5b-2398): `documentPath` sent
    /// EMPTY is a model that had no file, and `creationGuid` is the model's own
    /// id where Revit has one. RevitFragment.Run and RevitOperations.HoldTarget
    /// ask the same two questions of HeronPicture.
    ///
    /// Never run in Revit: NEEDS-CHECKING Group UE.
    /// </summary>
    internal static class RevitPinnedModel
    {
        /// <summary>
        /// The model to READ, whether or not another is in front - or null, with
        /// the refusal to send back.
        /// </summary>
        internal static Document ToRead(UIApplication app, string request, out string refusal)
        {
            var front = RevitOperations.ActiveDocument(app);
            Document named;
            refusal = Refused(app, front, request, "read", null, out named);
            if (refusal != null) return null;

            var doc = named ?? front;
            if (doc == null)
            {
                refusal = Json.Error("no_document",
                    "No model is open in Revit. Open one and ask again.");
                return null;
            }

            refusal = OtherProject(app, doc, request, "read");
            return refusal == null ? doc : null;
        }

        /// <summary>
        /// The refusal when the model the request names is not the one IN FRONT -
        /// for a job that needs its window: a selection, a picture, a temporary
        /// isolate, the preview of a move. Null when it is in front, or none is
        /// named, or nothing is in front, which the caller says in its own words.
        /// </summary>
        internal static string NotInFront(UIApplication app, string request, string nothing,
                                          Func<string, string, string> behind)
        {
            var front = RevitOperations.ActiveDocument(app);
            if (front == null) return null;
            Document named;
            return Refused(app, front, request, nothing, behind, out named);
        }

        /// <summary>
        /// The refusal when DOC does not carry the project id the request expects
        /// (`expectProject`), or null. All a chat older than the names sends, and a
        /// second look for one that sends them: another project can be open under
        /// the pinned one's title. Empty means nothing is pinned yet.
        /// </summary>
        internal static string OtherProject(UIApplication app, Document doc, string request, string nothing)
        {
            var expected = Json.ReadString(request, "expectProject");
            if (string.IsNullOrEmpty(expected) || RevitOperations.ProjectKey(doc) == expected) return null;
            return Json.Error("wrong_document",
                "This chat has been working on another model, and the one "
                + (IsInFront(app, doc) ? "in front of Revit now" : "open under its name now")
                + " is \"" + doc.Title + "\". NOTHING was " + nothing
                + ". Say so explicitly if you meant to change model.");
        }

        /// <summary>Is this the model whose window is in front?</summary>
        internal static bool IsInFront(UIApplication app, Document doc)
        {
            return Same(doc, RevitOperations.ActiveDocument(app));
        }

        /// <summary>
        /// The view on the screen, when DOC is the model in front - else null. A
        /// model behind another has no view on the screen: Revit's own
        /// `Document.ActiveView` gives the one last used in it, and to call that
        /// "the active view" would say the modeller is looking at it.
        /// </summary>
        internal static View ViewInFront(UIApplication app, Document doc)
        {
            if (!IsInFront(app, doc)) return null;
            try { return doc.ActiveView; }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return null; }
        }

        private static string Refused(UIApplication app, Document front, string request, string nothing,
                                      Func<string, string, string> behind, out Document named)
        {
            named = null;
            var title = Json.ReadString(request, "document");
            var path = Json.ReadString(request, "documentPath");
            var id = Json.ReadString(request, "creationGuid");
            if (app == null || (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(path))) return null;

            var docs = new List<Document>();
            var open = new List<HeronPicture.OpenModel>();
            foreach (Document candidate in app.Application.Documents)
            {
                // A link is reached through its instance, not named here.
                if (candidate == null || candidate.IsLinked) continue;
                docs.Add(candidate);
                open.Add(new HeronPicture.OpenModel(candidate.Title, PathOf(candidate),
                                                    Same(candidate, front), IdOf(candidate)));
            }
            if (docs.Count == 0) return null;

            HeronPicture.OpenModel found;
            string message;
            var code = HeronPicture.Refusal(title, path, open, front == null ? "" : front.Title,
                                            nothing, behind, out found, out message, id);
            if (code != null) return Json.Error(code, message);
            named = docs[open.IndexOf(found)];
            return null;
        }

        /// <summary>
        /// One open model, or two? Revit hands back a new wrapper each time, so by
        /// title and path when the objects differ.
        /// </summary>
        private static bool Same(Document one, Document other)
        {
            if (one == null || other == null) return false;
            return ReferenceEquals(one, other)
                || (string.Equals(one.Title, other.Title, StringComparison.Ordinal)
                    && string.Equals(PathOf(one), PathOf(other), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The model's own id, or null where Revit gives none.</summary>
        internal static string IdOf(Document doc)
        {
            try { return RevitOperations.CreationGuid(doc); } catch (Exception) { return null; }
        }

        internal static string PathOf(Document doc)
        {
            try { return doc.PathName ?? ""; } catch (Exception) { return ""; }
        }
    }
}
