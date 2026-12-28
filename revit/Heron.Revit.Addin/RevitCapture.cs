// Heron-Agent:  HERON-REVIT-VIE-013
// Heron-Step:   6
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Heron.Bridge;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// A picture of one view, handed back to the chat - capture_view, D-123.
    ///
    /// ========================== RUN, IN PART ===========================
    /// Named views were pictured in Revit 2024 and 2027 and elements in Revit
    /// 2020 (NEEDS-CHECKING Group ER, rows 5b-1327, 5b-1328 and 5b-1890). A
    /// part that has not been run says so where it is written, with the group
    /// that owes it. This banner said NEVER RUN until 2026-12-21.
    /// ===================================================================
    ///
    /// WHAT IT IS FOR. A chat that has just placed a duct, built a family or
    /// filled a sheet can count what it made, and cannot SEE it. A count says
    /// 12 sprinklers; a picture says they are all in one corner. So this
    /// takes the picture and the MCP tool revit_view_image hands it to the
    /// chat as an image, for the chat to look at its own work.
    ///
    /// TWO WAYS TO SAY WHAT TO PICTURE
    /// --------------------------------
    ///   A VIEW, BY NAME. Exported as it stands: its template, its crop, its
    ///   filters, exactly what the modeller sees. No name means the view in
    ///   front. Nothing about the view is changed. A 3D view whose crop or
    ///   section box is a speck in the picture is pictured again from a
    ///   temporary copy, without what reaches past it (row 5b-3110). See
    ///   Tidied3D.
    ///
    ///   ELEMENTS, BY ID - Revit's number, or the long UniqueId the family
    ///   form tools answer with (5b-1314), the two mixed as the chat has
    ///   them. A temporary isometric 3D view, a section box round
    ///   the elements and a margin, and nothing in it but the model - every
    ///   annotation category and every datum hidden, because a level line
    ///   across a picture of three ducts is noise. Datums and link instances
    ///   given as ids are LEFT OUT OF THE BOX rather than refused: a level's
    ///   box runs the whole width of the model, and framing it would picture
    ///   the building instead of the elements.
    ///
    ///   A REGION OF A PLAN (row 5b-1710, added 2026-11-16) - `around`: the
    ///   plan, named or in front, cropped to some elements or to a box in mm,
    ///   in a temporary COPY of the plan the same rolled-back group takes
    ///   away. The plan itself is never touched. See OfRegion.
    ///
    ///   A NAMED PLAN ALSO SAYS WHERE IT SITS (row 5b-1481, added 2026-11-09):
    ///   its scale, whether its crop and annotation crop are on, and the
    ///   crop's four corners in model mm, so the chat can turn a size tag's
    ///   pixel into a size@x,y hint. Read only; see PlanFrame.
    ///
    ///   IN A PROJECT, the floors, ceilings and roofs lying wholly above the
    ///   elements are hidden in that view, and named in the answer: an
    ///   isometric looks down, and a slab inside the margin over three ducts
    ///   was the picture, not the ducts (row 5b-1328). See HideCoversAbove.
    ///
    ///   IN A FAMILY, its forms are framed the same way, by their extents -
    ///   a form at the family's own subcategory has no category, and is
    ///   framed all the same (row 5b-1311, NEEDS-CHECKING Group IO). Every
    ///   connector not among the ids framed is hidden, element by element:
    ///   their symbols drew past the section box and the picture was fitted
    ///   to them (row 5b-1327). See Connectors. And since 2026-11-21 any other
    ///   model element not asked for whose extent reaches out of the section
    ///   box is hidden and named too - a context slab crossing it was the
    ///   frame, not the parts (row 5b-1890). See ReachingOut. Both are hidden
    ///   TEMPORARILY, the one way Revit hides anything in a family, and said
    ///   to be hidden only once the view no longer lists them (row 5b-2610).
    ///   See HideInFamily.
    ///
    ///   THE LONGEST SIDE IS THE WIDTH ASKED (row 5b-1890, 2026-11-21): a
    ///   picture that comes back taller than that is taken again fitted on its
    ///   height, its shape the view's. HeronPicture holds both rules, proved
    ///   without Revit; NEEDS-CHECKING Group PM is their run.
    ///
    /// WHY IT IS ANALYZE AND OPENS A TRANSACTION
    /// -------------------------------------------
    /// The second way needs a new view, and Revit makes nothing outside a
    /// transaction. Every other Analyze operation opens none, and the read
    /// executor's guarantee is exactly that. This one's guarantee is a
    /// different one, and it is said here rather than implied: the
    /// TransactionGroup around the work is ALWAYS ROLLED BACK. There is no
    /// apply flag - nothing a request carries can keep the view - and the
    /// rollback sits in a finally a reviewer can read in one screen. That is
    /// why it is fixed C# here and not a fragment: a fragment's rollback is
    /// the executor's default, and the executor also knows how to keep.
    ///
    /// The first way opens a group too, though it makes nothing: if an export
    /// ever changed something in the document, the group would put it back.
    /// A read-only document cannot start one, so there it exports without.
    ///
    /// WHERE THE PICTURE GOES
    /// -----------------------
    /// Revit can only export to a file. The file goes in its own folder under
    /// HeronPaths.Captures - Heron's own Derived folder, never a place anybody
    /// else reads - is read back, and the folder is deleted before this
    /// answers. The picture travels as base64 IN THE REPLY, never as a path:
    /// under the Microsoft Store Claude app, Python and Revit see different
    /// AppData folders (FRAGMENT-ISSUES 5b-416 to 5b-419), so a path written
    /// by one is not found by the other.
    ///
    /// AND THE EMERGENCY STOP STILL STOPS IT. Stopped means Heron opens no
    /// transaction, so the elements way is refused while stopped; a named
    /// view opens nothing that writes and is still answered.
    /// </summary>
    internal static class RevitCapture
    {
        /// <summary>The width asked for when none is, in pixels.</summary>
        private const int DefaultWidth = 1280;
        private const int NarrowestWidth = 320;
        private const int WidestWidth = 2400;

        /// <summary>
        /// The largest picture sent back, in bytes before base64. Base64 is
        /// four characters for every three bytes, so this keeps the encoded
        /// image under 5 MB - the per-image limit the Claude API documents. A
        /// picture over it is refused with the width to ask for instead,
        /// rather than sent and dropped by the host with no reason given.
        /// </summary>
        private const int LargestPicture = 3750000;

        /// <summary>
        /// The space round a frame LONGEST feet long, in feet. Without a margin
        /// the section box cuts through the very faces the picture is meant to
        /// show. HeronPicture decides, and is proved without Revit: at least a
        /// foot in a project, far less in a family (issue #2208).
        /// </summary>
        private static double Margin(double longest, bool family)
        {
            return HeronPicture.MarginMm(longest * MmPerFoot, family) / MmPerFoot;
        }

        /// <summary>
        /// How far below the framed elements' top a floor, ceiling or roof may
        /// reach and still count as lying over them, in feet - under a
        /// millimetre, so a slab drawn hard on the ducts' top is not kept over
        /// them by a rounding in its box (row 5b-1328).
        /// </summary>
        private const double Touching = 0.003;

        private const string Label = "Heron: a picture for the chat (always undone)";

        public static string Capture(UIApplication app, string request)
        {
            var uiDoc = app == null ? null : app.ActiveUIDocument;
            var doc = uiDoc == null ? null : uiDoc.Document;
            if (doc == null)
            {
                return Json.Error("no_document",
                    "No model is open in Revit. Open one and ask again. Nothing was pictured.");
            }

            // THE PINNED MODEL, BEFORE ANYTHING IS MADE (Constitution 12b).
            // The chat names the model it works on by title and path, and a
            // picture follows THAT model - never the window the modeller last
            // clicked. Revit exports an image of the model in front only, so a
            // pinned model that is open behind another is refused here,
            // naming both, rather than its view being looked for in the wrong
            // model ("There is no view called 'Sheet' in <the project>" when
            // the chat was pinned to a family). Nothing named means this chat
            // has not pinned a model yet: the one in front, as before.
            var pinRefusal = RevitPinnedModel.NotInFront(app, request, "pictured",
                                                         HeronPicture.BehindSentence);
            if (pinRefusal != null) return pinRefusal;

            // THE PIN, BEFORE ANYTHING IS MADE - the same guard and the same
            // reason as select_by_category: a refusal that arrives after the
            // act is a description. Empty means this chat has not pinned a
            // model yet, and there is nothing to compare.
            var otherProject = RevitPinnedModel.OtherProject(app, doc, request, "pictured");
            if (otherProject != null) return otherProject;

            var viewName = (Json.ReadString(request, "view") ?? "").Trim();
            var idText = (Json.ReadString(request, "elementIds") ?? "").Trim();
            if (viewName.Length > 0 && idText.Length > 0)
            {
                return Json.Error("both_given",
                    "Give a view name OR element ids, not both - one picture is one of the "
                    + "two. Nothing was pictured.");
            }

            // A REGION OF A PLAN (row 5b-1710) frames the plan, never a 3D
            // view, so it cannot go with `elementIds` - the plan is `view`.
            var aroundText = (Json.ReadString(request, "around") ?? "").Trim();
            if (aroundText.Length > 0 && idText.Length > 0)
            {
                return Json.Error("both_given",
                    "Give `around` OR element ids, not both: `around` crops a plan to some "
                    + "elements or a box, element ids picture them in a 3D view. Nothing was "
                    + "pictured.");
            }

            // THE SIDE THE TEMPORARY 3D VIEW LOOKS FROM (row 5b-2099): only the
            // elements way makes one, so a side beside a named view or a region
            // would be a word nothing reads - refused, never ignored.
            var sideText = (Json.ReadString(request, "side") ?? "").Trim();
            var side = HeronPicture.SideKey(sideText);
            if (sideText.Length > 0 && idText.Length == 0)
            {
                return Json.Error("side_without_elements",
                    "`side` turns the temporary 3D view of `elements`, and no element ids "
                    + "were given. Give the ids too, or leave `side` out. Nothing was pictured.");
            }
            if (side == null)
            {
                return Json.Error("bad_side",
                    "'" + sideText + "' is not a side. Say front, back, left, right, front-left, "
                    + "front-right, back-left or back-right - the family's own faces, Front "
                    + "looking from -Y - or leave it out for Revit's own isometric. Nothing was "
                    + "pictured.");
            }

            var asked = Json.ReadLong(request, "pixelWidth");
            var width = asked.HasValue ? (int)Math.Max(NarrowestWidth,
                                         Math.Min(WidestWidth, asked.Value)) : DefaultWidth;
            var clamped = asked.HasValue && asked.Value != width;

            if (aroundText.Length > 0)
                return OfRegion(uiDoc, doc, viewName, aroundText, width, clamped);
            return idText.Length > 0
                ? OfElements(doc, idText, width, clamped, side)
                : OfView(uiDoc, doc, viewName, width, clamped);
        }

        // ------------------------------------------------- a region of a plan

        /// <summary>
        /// A plan pictured cropped to a region - row 5b-1710, issue #853: a
        /// floor plan exported whole is its crop and annotation extent, so a
        /// house in the middle of a large plan was a small patch, and nothing
        /// could frame a part of it.
        ///
        /// THE REGION IS ONE OF TWO THINGS. Element ids, as OfElements reads
        /// them - each element's extent IN THE PLAN, and a margin round them
        /// all - or a box, "x1,y1;x2,y2", two corners in mm from Revit's
        /// internal origin: the numbers the picture-to-model line gives, so a
        /// region seen on one picture can be asked for on the next. A
        /// semicolon is never in a list of ids, so the two cannot be mistaken.
        ///
        /// THE PLAN ITSELF IS NEVER TOUCHED. A copy of it is made - with its
        /// detailing, so tags and dimensions come too, or without where Revit
        /// will not copy them, and said - and only the COPY is cropped: its
        /// scope box and crop shape taken off, its crop on, its annotation
        /// crop off, its crop box set round the region in the box's own axes.
        /// The copy is made inside the same always-rolled-back group as the
        /// elements way's 3D view, so it is gone before the answer is sent.
        /// Regions were pictured in Revit 2024 in December 2026, and came back
        /// stretched (issues #2169, #2209); KeepToCrop is the answer to that
        /// and has not been run: NEEDS-CHECKING Group OD.
        /// </summary>
        private static string OfRegion(UIDocument uiDoc, Document doc, string name,
                                       string aroundText, int width, bool clamped)
        {
            if (HeronStop.IsStopped)
            {
                return Json.Error("stopped", HeronStop.Message);
            }

            if (doc.IsReadOnly)
            {
                return Json.Error("read_only",
                    "\"" + doc.Title + "\" is open read-only, and picturing a region needs a "
                    + "temporary copy of the plan Revit will not make there. Picture the whole "
                    + "view instead. Nothing was pictured.");
            }

            string problem = null;
            var view = name.Length == 0 ? uiDoc.ActiveView : ViewNamed(doc, name, out problem);
            if (name.Length > 0 && view == null) return problem;
            if (view == null)
            {
                return Json.Error("no_view",
                    "Revit has no view in front to picture. Name a plan, and try again.");
            }
            // A PLAN, AN ELEVATION OR A SECTION (row 5b-2099): a family's
            // Front elevation pictured whole is its whole view extent, and a
            // 780 mm pump was a few pixels high. An elevation or a section is
            // cropped round its elements the same way, on a copy.
            var plan = view is ViewPlan;
            if (!(plan || view is ViewSection) || view.IsTemplate)
            {
                return Json.Error("not_a_plan",
                    "'" + view.Name + "' is a " + view.ViewType + ", and a region is pictured "
                    + "from a plan, an elevation or a section. Name one, or picture the view "
                    + "whole without `around`. Nothing was pictured.");
            }

            XYZ low = null, high = null;
            var left = new List<string>();
            var asked = new List<Element>();
            var past = new PastCrop(doc);
            var shown = 0;
            string regionSaid;

            double[] corners;
            problem = BoxInMm(aroundText, out corners);
            if (problem != null) return Json.Error("bad_region", problem);
            if (corners != null && !plan)
            {
                return Json.Error("bad_region",
                    "A box in mm frames a plan, and '" + view.Name + "' is a " + view.ViewType
                    + ". Give the ids of the elements to frame instead. Nothing was pictured.");
            }
            if (corners != null)
            {
                low = new XYZ(Math.Min(corners[0], corners[2]) / MmPerFoot,
                              Math.Min(corners[1], corners[3]) / MmPerFoot, 0);
                high = new XYZ(Math.Max(corners[0], corners[2]) / MmPerFoot,
                               Math.Max(corners[1], corners[3]) / MmPerFoot, 0);
                if (high.X - low.X < 1e-6 || high.Y - low.Y < 1e-6)
                {
                    return Json.Error("bad_region",
                        "The box '" + aroundText + "' has no width or no depth - give two "
                        + "opposite corners. Nothing was pictured.");
                }
                regionSaid = "the box " + Mm(corners[0]) + "," + Mm(corners[1]) + " to "
                           + Mm(corners[2]) + "," + Mm(corners[3]) + " mm";
            }
            else
            {
                var typed = new List<string>();
                var unique = new List<string>();
                problem = SplitIds(aroundText, typed, unique);
                if (problem != null) return Json.Error("bad_ids", problem);

                // THE BINDER'S OWN READING - digits, each once - matched in one
                // pass against each element's own id text, as OfElements does,
                // never built into an ElementId (that constructor changed at
                // 2024, D-05).
                var wanted = new Dictionary<string, bool>(StringComparer.Ordinal);
                foreach (var id in typed) wanted[id] = false;
                var framed = new List<Element>();
                if (typed.Count > 0)
                {
                    foreach (var element in new FilteredElementCollector(doc).WhereElementIsNotElementType())
                    {
                        var key = element.Id.ToString();
                        if (!wanted.ContainsKey(key) || wanted[key]) continue;
                        wanted[key] = true;
                        framed.Add(element);
                        if (framed.Count == typed.Count) break;
                    }
                }
                var missing = new List<string>();
                foreach (var id in typed) if (!wanted[id]) missing.Add(id);
                foreach (var id in unique)
                {
                    Element element = null;
                    try { element = doc.GetElement(id); }
                    catch (Exception) { element = null; }
                    if (element == null || element is ElementType) { missing.Add(id); continue; }
                    if (!framed.Exists(e => e.Id.Equals(element.Id))) framed.Add(element);
                }
                if (framed.Count == 0)
                {
                    return Json.Error("no_such_elements",
                        "None of the " + missing.Count + " id(s) names a placed element in \""
                        + doc.Title + "\": " + string.Join(", ", missing.ToArray())
                        + ". Nothing was pictured.");
                }
                Skipped(missing, left);

                // A DATUM OR A LINK RUNS THE WIDTH OF THE BUILDING, so it is
                // left out of the region and named. Annotation is kept: in a
                // plan a tag or a dimension is a place, unlike in a 3D view.
                foreach (var element in framed)
                {
                    string why = null;
                    if (element is RevitLinkInstance) why = "is a linked model";
                    else if (element.Category != null)
                    {
                        foreach (var datum in Datums)
                            if (element.Category.Id.Equals(new ElementId(datum)))
                                why = "is a datum (" + element.Category.Name + ")";
                    }
                    BoundingBoxXYZ box = null;
                    if (why == null)
                    {
                        box = element.get_BoundingBox(view) ?? element.get_BoundingBox(null);
                        if (box == null)
                        {
                            // A TAG REVIT GIVES NO BOX (row 5b-2428) is still a
                            // place: its head, and what it tags.
                            string place;
                            if (TagPlace(doc, view, element, ref low, ref high, out place))
                            {
                                past.Also.Add(place);
                                asked.Add(element);
                                shown++;
                                continue;
                            }
                            why = "has no extent in the plan";
                        }
                    }
                    if (why != null) { left.Add(element.Id + " " + why); continue; }
                    Grow(box, ref low, ref high);
                    asked.Add(element);
                    shown++;
                }
                if (shown == 0)
                {
                    return Json.Error("nothing_to_frame",
                        "None of the " + framed.Count + " element(s) gives a region: "
                        + string.Join("; ", left.ToArray()) + ". Give the ids of elements in "
                        + "the view" + (plan ? ", or a box in mm" : "") + ". Nothing was pictured.");
                }
                regionSaid = "round " + shown + " element(s)";
            }

            // A PLAN'S SPAN IS ITS WIDTH AND DEPTH, as before; an elevation's or
            // a section's takes the height in too, since it is drawn upright.
            var span = Math.Max(high.X - low.X, high.Y - low.Y);
            if (!plan) span = Math.Max(span, high.Z - low.Z);
            var margin = Margin(span, doc.IsFamilyDocument);
            var planName = view.Name;
            var fitScale = 0;

            // WHETHER REVIT WILL COPY IT is a read, asked before any group is
            // started - so a refusal here has nothing to roll back. With its
            // detailing first; without, and said, where Revit will not.
            var how = ViewDuplicateOption.WithDetailing;
            var detailing = true;
            if (!view.CanViewBeDuplicated(how))
            {
                how = ViewDuplicateOption.Duplicate;
                detailing = false;
            }
            if (!view.CanViewBeDuplicated(how))
            {
                return Json.Error("cannot_copy_plan",
                    "Revit will not copy '" + planName + "', and a region is pictured from a "
                    + "copy so the view itself is never changed. Picture the view whole. "
                    + "Nothing was pictured, and nothing was made.");
            }

            // WHICH STEP FAILED, SAID (issue #1058 A1, row 5b-1914). On a Revit
            // 2020 floor plan `around` answered only .NET's "Object reference
            // not set to an instance of an object" - nothing said what was
            // missing, or where. The cause is not found here (no Revit); each
            // step now names itself, a missing copy or crop box is named in
            // words, and a null still thrown says the step and the call it came
            // from, so the run on the owner's PC can pin it.
            var step = "starting the temporary group";
            HeronRollbackWitness.Outcome after = null;
            using (var watch = RevitFragment.Watch(doc, Label, Label))
            using (var group = new TransactionGroup(doc, Label))
            {
                try
                {
                    group.Start();

                    View copy;
                    using (var transaction = new Transaction(doc, Label))
                    {
                        step = "starting the copy's transaction";
                        transaction.Start();
                        var options = transaction.GetFailureHandlingOptions();
                        options.SetFailuresPreprocessor(new DismissWarnings());
                        options.SetClearAfterRollback(true);
                        transaction.SetFailureHandlingOptions(options);

                        step = "copying the view (" + (detailing ? "with detailing" : "without detailing") + ")";
                        var copyId = view.Duplicate(how);
                        copy = copyId == null || copyId == ElementId.InvalidElementId
                            ? null : doc.GetElement(copyId) as View;
                        if (copy == null)
                            throw new InvalidOperationException("Revit made no copy of the view to crop");
                        step = "cropping the copy round the region";
                        CropTo(copy, low, high, margin);
                        // IN A FAMILY, A SCALE FITTED TO THE FRAME (row 5b-2099),
                        // on the copy only. A project's copy keeps its plan's.
                        if (doc.IsFamilyDocument)
                        {
                            step = "fitting the copy's scale to the region";
                            fitScale = FitScale(copy, span + 2 * margin);
                        }
                        step = "regenerating the cropped copy";
                        doc.Regenerate();
                        step = "keeping in the copy to what is inside the crop";
                        try { KeepToCrop(doc, copy, asked, past); }
                        catch (Exception ex)
                        {
                            // WHATEVER IT IS, it costs the hiding and is said: the
                            // region was pictured before anything was hidden in it.
                            past.Said.Add("Not all that is drawn past the region's edges could be taken "
                                          + "away (" + ex.Message + ").");
                        }
                        doc.Regenerate();

                        if (transaction.Commit() != TransactionStatus.Committed)
                        {
                            after = RevitFragment.RollBackAndCheck(group, doc, watch);
                            return Json.Error("capture_failed",
                                "Revit would not make the temporary copy of '" + planName + "'. "
                                + Undone(after));
                        }
                    }

                    // A family's, read off the copy AS IT IS EXPORTED: what was
                    // hidden is said only once the committed copy leaves it out.
                    step = "reading what the copy still shows";
                    if (past.AfterCommit != null) past.AfterCommit();

                    step = "picturing the cropped copy";
                    return Exported(doc, copy, width, clamped, "region",
                                    string.Join("; ", left.ToArray()), null, shown,
                                    ref after, group, watch,
                                    planName, regionSaid, detailing, fitScale: fitScale, past: past);
                }
                catch (Exception ex)
                {
                    after = RevitFragment.RollBackAndCheck(group, doc, watch);
                    var said = ex is NullReferenceException
                        ? "something Revit should have handed back was missing while " + step
                          + (ex.TargetSite == null ? "" : " (in " + ex.TargetSite.Name + ")")
                        : ex.Message + " - while " + step;
                    return Json.Error("capture_failed",
                        "Revit could not picture that region of '" + planName + "': " + said
                        + ". Picture the view whole without `around` meanwhile. " + Undone(after));
                }
            }
        }

        /// <summary>
        /// "x1,y1;x2,y2" read as two corners in mm into CORNERS, null with a
        /// null answer when TEXT has no semicolon (it is then a list of ids),
        /// or the refusal when it has one and is not two pairs of numbers.
        /// </summary>
        private static string BoxInMm(string text, out double[] corners)
        {
            corners = null;
            if (text.IndexOf(';') < 0) return null;
            var halves = text.Split(';');
            var read = new List<double>();
            foreach (var half in halves)
            {
                var pair = half.Split(',');
                if (halves.Length != 2 || pair.Length != 2)
                    return "'" + text + "' is not a box. Give two corners in mm from Revit's "
                         + "internal origin as x1,y1;x2,y2 - or element ids, comma separated. "
                         + "Nothing was pictured.";
                foreach (var part in pair)
                {
                    double value;
                    if (!double.TryParse(part.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture,
                                         out value) || double.IsNaN(value) || double.IsInfinity(value))
                        return "'" + part.Trim() + "' in the box '" + text + "' is not a number of "
                             + "mm. Nothing was pictured.";
                    read.Add(value);
                }
            }
            corners = read.ToArray();
            return null;
        }

        /// <summary>
        /// The COPY's crop set round LOW-HIGH (model feet) and a margin: its
        /// scope box and crop shape taken off, because either drives the crop
        /// and refuses a box set by hand; the crop on and the annotation crop
        /// off, so the picture's edges are the crop's (the one case the
        /// picture-to-model line maps, row 5b-1481). The box keeps the copy's
        /// own Transform, and the region is taken into it corner by corner, so
        /// a plan whose crop is rotated is cropped square to its own picture.
        /// </summary>
        private static void CropTo(View copy, XYZ low, XYZ high, double margin)
        {
            if (low == null || high == null)
                throw new InvalidOperationException("no region was worked out to crop to");
            var scope = copy.get_Parameter(BuiltInParameter.VIEWER_VOLUME_OF_INTEREST_CROP);
            if (scope != null && !scope.IsReadOnly && scope.AsElementId() != ElementId.InvalidElementId)
                scope.Set(ElementId.InvalidElementId);

            var shapes = copy.GetCropRegionShapeManager();
            if (shapes != null)
            {
                if (shapes.Split) shapes.RemoveSplit();
                if (shapes.ShapeSet) shapes.RemoveCropRegionShape();
            }

            copy.CropBoxActive = true;
            var annotation = copy.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE);
            if (annotation != null && !annotation.IsReadOnly) annotation.Set(0);

            var current = copy.CropBox;
            if (current == null)
                throw new InvalidOperationException("Revit gave the copy of the plan no crop box");
            var transform = current.Transform ?? Transform.Identity;
            var inverse = transform.Inverse;
            double minX = double.MaxValue, minY = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue;
            // ALL EIGHT CORNERS (row 5b-2099), so an elevation's or a section's
            // crop takes in the region's height. A plan's box lies flat - its
            // X and Y are the plan's - so the height moves none of its corners
            // and a plan is cropped exactly as before.
            foreach (var x in new[] { low.X, high.X })
            foreach (var y in new[] { low.Y, high.Y })
            foreach (var z in new[] { low.Z, high.Z })
            {
                var p = inverse.OfPoint(new XYZ(x, y, z));
                minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y);
                maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y);
            }

            var box = new BoundingBoxXYZ();
            box.Transform = transform;
            box.Min = new XYZ(minX - margin, minY - margin, current.Min.Z);
            box.Max = new XYZ(maxX + margin, maxY + margin, current.Max.Z);
            copy.CropBox = box;
        }

        /// <summary>HeronRegionNotes, and the datums the second go may need again.</summary>
        private sealed class PastCrop : HeronRegionNotes
        {
            internal PastCrop(Document doc) : base(Workshared(doc)) { }

            internal readonly List<DatumPlane> Whole = new List<DatumPlane>();
            internal double CropWide;
            internal double CropHigh;

            /// <summary>What is told only of the committed copy, in a family; null in a project.</summary>
            internal Action AfterCommit;

            /// <summary>Null when Revit will not say, which counts as shared.</summary>
            private static bool? Workshared(Document doc)
            {
                try { return doc.IsWorkshared; }
                catch (Autodesk.Revit.Exceptions.ApplicationException) { return null; }
            }
        }

        private static void Put(HeronRegionNotes.Tally tally, Element element)
        {
            var named = element is Grid || element is Level
                     || element.Category.Id.Equals(new ElementId(BuiltInCategory.OST_VolumeOfInterest));
            tally.Put(element.Category.Name, named ? element.Name : null);
        }

        /// <summary>
        /// Keep COPY's picture to its crop, by the least that does it, and note
        /// what was done.
        ///
        /// WHY (issues #2169 and #2209). CropTo turns the annotation crop off,
        /// so the crop cuts the model and nothing else: a grid line, a level
        /// line, a section mark or a long dimension is drawn past it, and
        /// FitToPage fits the picture to all that is drawn. A region 1410 x 922
        /// mm came back 377 x 1200 px with its grid lines running far beyond it,
        /// and a family's forms a few pixels beside its level line.
        ///
        /// A GRID, A LEVEL OR A REFERENCE PLANE IS SHORTENED, NOT HIDDEN, so
        /// positions can still be read off it: its extent in THIS VIEW ALONE is
        /// set to the part inside the crop (DatumPlane.SetCurveInView with
        /// DatumExtentType.ViewSpecific, on every release 2020 to 2027), and its
        /// bubbles, which stand outside the line's ends, are hidden. NOT IN A
        /// WORKSHARED MODEL: there none is written to, and one that crosses is
        /// hidden in the copy and named. One Revit
        /// will not shorten is hidden and named. One lying wholly inside is left
        /// alone, and so is everything else that does. HeronPicture.Clip and
        /// BoxReach decide, in the crop's own X and Y, proved without Revit.
        ///
        /// A LINKED MODEL'S GRIDS cannot be shortened from here. They are left
        /// in the first picture, and only if that is stretched does ClearLinked
        /// hide the categories - measured, not assumed.
        ///
        /// A FAMILY'S CONNECTORS NOT ASKED FOR GO TOO (row 5b-2610). Their
        /// category is a model one, so the crop was trusted to cut them, and it
        /// does not: on Revit 2024 three connector symbols filled the picture of
        /// a small part framed in Front. See Connectors.
        ///
        /// ON THE COPY ONLY, inside the group that is rolled back, so the view
        /// the modeller looks at keeps its grids, its crop and its template.
        /// Never run in Revit: NEEDS-CHECKING Group OD.
        /// </summary>
        private static void KeepToCrop(Document doc, View copy, List<Element> asked, PastCrop past)
        {
            var viewers = new ElementId(BuiltInCategory.OST_Viewers).ToString();
            var datums = new HashSet<string>(StringComparer.Ordinal);
            foreach (var datum in Datums) datums.Add(new ElementId(datum).ToString());
            var crop = copy.CropBox;
            var toCrop = (crop.Transform ?? Transform.Identity).Inverse;
            var cropLow = new[] { crop.Min.X, crop.Min.Y, 0.0 };
            var cropHigh = new[] { crop.Max.X, crop.Max.Y, 0.0 };

            // READ WHOLE BEFORE ANYTHING IS SET: the view's own collector is not
            // walked while what it shows is being changed.
            var shown = new List<Element>();
            foreach (var element in new FilteredElementCollector(doc, copy.Id)
                                        .WhereElementIsNotElementType()) shown.Add(element);

            var hide = new List<Element>();
            var crossing = new HashSet<string>(StringComparer.Ordinal);
            // Wholly beside the region: nothing of the region goes with one, so
            // it is said only when Revit would not hide it.
            var beside = new HashSet<string>(StringComparer.Ordinal);
            foreach (var element in shown)
            {
                if (element is RevitLinkInstance) { past.Linked = true; continue; }
                if (element is ConnectorElement) continue;
                Category category = null;
                try { category = element.Category; }
                catch (Autodesk.Revit.Exceptions.InvalidOperationException) { category = null; }
                if (category == null) continue;

                var plane = element as DatumPlane;
                if (plane != null)
                {
                    // One this view cannot show is not drawn, so there is nothing
                    // to take away and nothing to say.
                    if (!plane.CanBeVisibleInView(copy)) continue;
                    bool read;
                    var reach = Shorten(plane, copy, past, toCrop, cropLow, cropHigh, out read);
                    if (read && reach == HeronPicture.Reach.Inside)
                    {
                        past.Whole.Add(plane);
                        Put(past.Inside, element);
                        continue;
                    }
                    if (read && reach == HeronPicture.Reach.Crosses)
                    {
                        Put(past.Shortened, element);
                        continue;
                    }
                    if (reach != HeronPicture.Reach.Unknown)
                    {
                        (reach == HeronPicture.Reach.Outside ? beside : crossing).Add(element.Id.ToString());
                        hide.Add(element);
                        continue;
                    }
                    // UNKNOWN: judged by its box below, like anything else, so one
                    // that lies inside stays and none is said to cross unmeasured.
                }

                // The copy's own frame is one of these marks, named as the copy.
                var key = category.Id.ToString();
                if (key == viewers ? element.Name == copy.Name
                                   : category.CategoryType != CategoryType.Annotation
                                     && !datums.Contains(key)) continue;
                if (asked.Exists(e => e.Id.Equals(element.Id))) continue;

                var box = element.get_BoundingBox(copy);
                if (box == null) { Put(past.NoBox, element); continue; }
                XYZ low = null, high = null;
                Grow(box, ref low, ref high);
                var inCrop = new BoundingBoxXYZ { Transform = toCrop, Min = low, Max = high };
                low = null;
                high = null;
                Grow(inCrop, ref low, ref high);
                var lies = HeronPicture.BoxReach(cropLow, cropHigh, new[] { low.X, low.Y },
                                                 new[] { high.X, high.Y }, Touching);
                if (lies == HeronPicture.Reach.Inside)
                {
                    if (plane == null) continue;
                    past.Whole.Add(plane);
                    Put(past.Inside, element);
                    continue;
                }
                hide.Add(element);
                if (lies == HeronPicture.Reach.Outside) beside.Add(element.Id.ToString());
            }

            var able = new List<ElementId>();
            foreach (var element in hide) if (element.CanBeHidden(copy)) able.Add(element.Id);
            var gone = new HashSet<string>(StringComparer.Ordinal);
            Action tell = () =>
            {
                foreach (var element in hide)
                {
                    var id = element.Id.ToString();
                    if (!gone.Contains(id)) Put(past.Still, element);
                    else if (!beside.Contains(id)) Put(crossing.Contains(id) ? past.Crossing : past.Hidden, element);
                }
            };
            if (!doc.IsFamilyDocument)
            {
                foreach (var id in Hide(able, copy.HideElements)) gone.Add(id.ToString());
                tell();
                return;
            }

            // IN A FAMILY nothing is told until the copy is committed: each of
            // these was in SHOWN, so one no longer listed there is truly gone.
            var before = new HashSet<string>(StringComparer.Ordinal);
            foreach (var element in shown) before.Add(element.Id.ToString());
            var askedIds = new List<ElementId>();
            foreach (var element in asked) askedIds.Add(element.Id);
            var connectors = Connectors(doc, copy, askedIds, able);
            HideInFamily(doc, copy, able);
            past.AfterCommit = () =>
            {
                var now = Shown(doc, copy);
                foreach (var element in hide)
                    if (!now.Contains(element.Id.ToString())) gone.Add(element.Id.ToString());
                tell();
                List<string> notDrawn, still, unlisted;
                HeronPicture.Judge(connectors, before, now, out notDrawn, out still, out unlisted);
                foreach (var id in still) past.Still.Put("Connectors", id);
                past.Also.AddRange(HeronPicture.ConnectorWords(notDrawn, unlisted));
            };
        }

        /// <summary>
        /// Set DATUM's extent in COPY alone to the part of its line inside the
        /// crop, when it runs past it, and answer where it lies: Unknown when it
        /// is no single straight line - an arc, a grid of several - or Revit
        /// would not say. READ is false too when it crosses and is not shortened:
        /// Revit would not take the shorter line, or the model is WORKSHARED and
        /// no datum of it is written to (HeronRegionNotes.MayWriteDatums).
        /// </summary>
        private static HeronPicture.Reach Shorten(DatumPlane datum, View copy, PastCrop past, Transform toCrop,
                                                  double[] cropLow, double[] cropHigh, out bool read)
        {
            read = false;
            var reach = HeronPicture.Reach.Unknown;
            try
            {
                var ends = new[] { DatumEnds.End0, DatumEnds.End1 };
                var type = DatumExtentType.Model;
                foreach (var end in ends)
                    if (datum.GetDatumExtentTypeInView(end, copy) == DatumExtentType.ViewSpecific)
                        type = DatumExtentType.ViewSpecific;

                double from, to;
                var line = LineOf(datum, type, copy);
                reach = ReachOf(line, toCrop, cropLow, cropHigh, out from, out to);
                if (reach != HeronPicture.Reach.Crosses) { read = true; return reach; }
                if (!past.DatumsMayBeWritten) return reach;

                // The line is asked again once it is this view's own: Revit takes
                // a shorter one only where it lies on the one it has there.
                foreach (var end in ends) datum.SetDatumExtentType(end, copy, DatumExtentType.ViewSpecific);
                line = LineOf(datum, DatumExtentType.ViewSpecific, copy);
                if (ReachOf(line, toCrop, cropLow, cropHigh, out from, out to) != HeronPicture.Reach.Crosses)
                    return reach;
                var first = line.GetEndPoint(0);
                var along = line.GetEndPoint(1).Subtract(first);
                var inside = Line.CreateBound(first.Add(along.Multiply(from)), first.Add(along.Multiply(to)));
                if (!datum.IsCurveValidInView(DatumExtentType.ViewSpecific, copy, inside)) return reach;
                datum.SetCurveInView(DatumExtentType.ViewSpecific, copy, inside);
                HideBubbles(datum, copy, past, past.NoBubble, past.BubbleStays);
                read = true;
                return reach;
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return reach; }
        }

        /// <summary>The one straight line DATUM is drawn as in COPY, or null: an arc, or several.</summary>
        private static Line LineOf(DatumPlane datum, DatumExtentType type, View copy)
        {
            var curves = datum.GetCurvesInView(type, copy);
            var line = curves == null || curves.Count != 1 ? null : curves[0] as Line;
            return line != null && line.IsBound ? line : null;
        }

        private static HeronPicture.Reach ReachOf(Line line, Transform toCrop, double[] cropLow,
                                                  double[] cropHigh, out double from, out double to)
        {
            from = 0;
            to = 1;
            if (line == null) return HeronPicture.Reach.Unknown;
            var p = toCrop.OfPoint(line.GetEndPoint(0));
            var q = toCrop.OfPoint(line.GetEndPoint(1));
            return HeronPicture.Clip(cropLow, cropHigh, new[] { p.X, p.Y }, new[] { q.X, q.Y },
                                     Touching, out from, out to);
        }

        /// <summary>
        /// DATUM's bubbles hidden in COPY; which had one, and whose stayed, go in
        /// the two tallies. A reference plane has none, and a WORKSHARED model's
        /// datum is not touched (HeronRegionNotes.MayWriteDatums).
        /// </summary>
        private static void HideBubbles(DatumPlane datum, View copy, PastCrop past,
                                        HeronRegionNotes.Tally hid, HeronRegionNotes.Tally stays)
        {
            if (!past.DatumsMayBeWritten) return;
            bool some = false, refused = false;
            foreach (var end in new[] { DatumEnds.End0, DatumEnds.End1 })
            {
                try { if (!datum.HasBubbleInView(end, copy) || !datum.IsBubbleVisibleInView(end, copy)) continue; }
                catch (Autodesk.Revit.Exceptions.ApplicationException) { continue; }
                try
                {
                    datum.HideBubbleInView(end, copy);
                    some = true;
                }
                catch (Autodesk.Revit.Exceptions.ApplicationException) { refused = true; }
            }
            if (refused) Put(stays, datum);
            else if (some) Put(hid, datum);
        }

        /// <summary>
        /// The second go, only for a picture that came back stretched: the
        /// bubbles of the grids and levels lying inside, and - where a linked
        /// model is drawn - the two categories whole, the one way to take a
        /// link's away. A link set to show By Linked View may keep them, which
        /// the picture's shape then says. True when something was hidden; what,
        /// is said once a picture of it is the one sent (SecondIsSent).
        /// </summary>
        private static bool ClearLinked(Document doc, View copy, PastCrop past)
        {
            using (var transaction = new Transaction(doc, Label))
            {
                transaction.Start();
                var options = transaction.GetFailureHandlingOptions();
                options.SetFailuresPreprocessor(new DismissWarnings());
                options.SetClearAfterRollback(true);
                transaction.SetFailureHandlingOptions(options);

                var hid = new HeronRegionNotes.Tally();
                var stays = new HeronRegionNotes.Tally();
                foreach (var plane in past.Whole) HideBubbles(plane, copy, past, hid, stays);
                var together = new List<string>();
                if (past.Linked)
                {
                    // A template can refuse a category, and Revit leaves the view
                    // looking as the template had it when it is taken off.
                    if (copy.ViewTemplateId != ElementId.InvalidElementId)
                        copy.ViewTemplateId = ElementId.InvalidElementId;
                    foreach (var datum in new[] { BuiltInCategory.OST_Grids, BuiltInCategory.OST_Levels })
                    {
                        var id = new ElementId(datum);
                        if (copy.GetCategoryHidden(id) || !copy.CanCategoryBeHidden(id)) continue;
                        copy.SetCategoryHidden(id, true);
                        together.Add(Category.GetCategory(doc, id).Name);
                    }
                }
                if (hid.Count == 0 && together.Count == 0) return false;
                if (transaction.Commit() != TransactionStatus.Committed) return false;
                past.Later(together, hid, stays);
                return true;
            }
        }

        /// <summary>
        /// PICTURE, or a second one taken after ClearLinked when it is not the
        /// shape of VIEW's crop: what is drawn past a crop stretches the picture,
        /// so its shape says whether anything is. Whatever goes wrong here, the
        /// first picture is still a true one and is sent, with its own words.
        /// </summary>
        private static byte[] KeptToRegion(Document doc, View view, string folder, int width,
                                           byte[] picture, PastCrop past)
        {
            var crop = view.CropBox;
            past.CropWide = crop.Max.X - crop.Min.X;
            past.CropHigh = crop.Max.Y - crop.Min.Y;
            if (HeronPicture.SameShape(picture, past.CropWide, past.CropHigh)) return picture;
            try
            {
                if (!ClearLinked(doc, view, past)) return picture;
                foreach (var old in Directory.GetFiles(folder)) File.Delete(old);
                var again = ExportOnce(doc, view, folder, width, FitDirectionType.Horizontal);
                if (again != null)
                {
                    past.SecondIsSent();
                    return again;
                }
                past.SecondFailed = "Revit wrote no second picture";
            }
            catch (Exception ex) { past.SecondFailed = ex.Message; }
            return picture;
        }

        /// <summary>
        /// Widen LOW and HIGH to take in the head of the tag ELEMENT and the
        /// boxes of what it tags, and say so in PLACE; false for anything that is
        /// no tag, or a tag Revit gives no head for. Row 5b-2428.
        ///
        /// WHY. On Revit 2024 a tag that prints in its plan gave no box, with the
        /// plan and without, so a picture round its id was refused.
        ///
        /// ROUND THE HEAD, ten millimetres of paper each way at the view's scale,
        /// so the words are in the picture and not on its edge. What it tags
        /// inside a LINKED model is not taken: a link is as large as its building.
        /// </summary>
        private static bool TagPlace(Document doc, View view, Element element, ref XYZ low, ref XYZ high,
                                     out string place)
        {
            place = null;
            var tag = element as IndependentTag;
            var spatial = element as SpatialElementTag;
            if (tag == null && spatial == null) return false;

            XYZ head = null;
            var hosts = new List<Element>();
            try
            {
                head = tag != null ? tag.TagHeadPosition : spatial.TagHeadPosition;
                if (tag != null) hosts.AddRange(Tagged(doc, tag));
                else
                {
                    var room = spatial as Autodesk.Revit.DB.Architecture.RoomTag;
                    var space = spatial as Autodesk.Revit.DB.Mechanical.SpaceTag;
                    var area = spatial as AreaTag;
                    hosts.Add(room != null ? room.Room : space != null ? space.Space
                                           : area != null ? (Element)area.Area : null);
                }
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { }
            if (head == null) return false;

            var reach = HeadPaperMm * Math.Max(1, view.Scale) / MmPerFoot;
            Grow(new BoundingBoxXYZ { Min = new XYZ(head.X - reach, head.Y - reach, head.Z - reach),
                                      Max = new XYZ(head.X + reach, head.Y + reach, head.Z + reach) },
                 ref low, ref high);

            var ids = new List<string>();
            foreach (var host in hosts)
            {
                // Its box is in its own model's measure: another model's is no place here.
                if (host == null || host is RevitLinkInstance || !doc.Equals(host.Document)) continue;
                var box = host.get_BoundingBox(view) ?? host.get_BoundingBox(null);
                if (box == null) continue;
                Grow(box, ref low, ref high);
                ids.Add(host.Id.ToString());
            }
            place = HeronPicture.TagWords(element.Id.ToString(), ids);
            return true;
        }

        /// <summary>Paper round a tag's head, each way, in mm.</summary>
        private const double HeadPaperMm = 10;

        /// <summary>
        /// What TAG tags in this model. A tag may tag several since Revit 2022,
        /// and the member that gives one was taken away after it, so both are
        /// asked BY NAME and one code stands on every release.
        /// </summary>
        private static List<Element> Tagged(Document doc, IndependentTag tag)
        {
            var found = new List<Element>();
            try
            {
                var several = typeof(IndependentTag).GetMethod("GetTaggedLocalElementIds", Type.EmptyTypes);
                if (several != null)
                {
                    foreach (var id in (IEnumerable<ElementId>)several.Invoke(tag, null)) found.Add(doc.GetElement(id));
                    return found;
                }
                var one = typeof(IndependentTag).GetMethod("GetTaggedLocalElement", Type.EmptyTypes);
                if (one != null) found.Add(one.Invoke(tag, null) as Element);
            }
            catch (System.Reflection.TargetInvocationException) { }
            return found;
        }

        // ------------------------------------------- a 3D view's own picture

        /// <summary>
        /// PICTURE of the 3D view VIEW, or a second one that shows its crop or
        /// its section box and not a speck in a corner - row 5b-3110.
        ///
        /// WHY. Revit fits an exported picture to all that is drawn, and a
        /// section box cuts the model but not a SCOPE BOX. Seen on Revit 2024,
        /// 2026-12-28, on a building standing kilometres from the origin: with
        /// Levels, Site, Section Boxes and Grids switched off in turn it stayed
        /// ten pixels long; with Scope Boxes off as well it filled the picture.
        /// A level's or a grid's line may do the same and is left out alike;
        /// that was not tried alone. A camera's window filled a tenth of its
        /// picture, and what stretched that one was not looked at.
        ///
        /// ONLY WHEN THE PICTURE SAYS SO. With a crop on, its shape is held
        /// against the crop's; with a section box alone, it is asked whether the
        /// picture is mostly empty. One that is as it should be is sent as it
        /// was, level lines, scope boxes and all. One of a view with neither is too: there is
        /// nothing to say what of it was wanted.
        ///
        /// THEN ONCE MORE, and never a third time: what reaches out is left out
        /// of a temporary copy (LeavingOut), the copy is pictured - larger, where
        /// the first picture held a small window in much white - and if that is
        /// still not right, the picture is cut to what is drawn. SO IT IS RIGHT
        /// WHICHEVER OF THE TWO STRETCHED IT: what makes a CAMERA's picture larger
        /// than its window is not known from here, and the cut needs no reason.
        ///
        /// Whatever goes wrong, the first picture is still a true one and is
        /// sent, with what went wrong beside it. Never run in Revit:
        /// NEEDS-CHECKING Group VZ.
        /// </summary>
        private static byte[] Tidied3D(Document doc, View3D view, string folder, int width,
                                       byte[] picture, bool mayCopy, List<string> notes)
        {
            var told = new HeronDrawnPart.Told();
            try
            {
                told.Crop = view.CropBoxActive;
                if (!told.Crop && !view.IsSectionBoxActive) return picture;
                var crop = told.Crop ? view.CropBox : null;
                double wide = crop == null ? 0 : crop.Max.X - crop.Min.X;
                double high = crop == null ? 0 : crop.Max.Y - crop.Min.Y;
                if (told.Crop && HeronPicture.SameShape(picture, wide, high)) return picture;
                var first = HeronPictureCut.Drawn(picture);
                if (!told.Crop && !first.MostlyEmpty) return picture;

                View3D copy = null;
                if (!mayCopy)
                    told.NoCopy = HeronStop.IsStopped ? "Heron is stopped, so it makes no temporary copy"
                                                      : "the file is read only";
                else if (view.IsTemporaryHideIsolateActive())
                    told.NoCopy = "the view has a temporary hide or isolate, which a copy would not keep";
                else
                {
                    try { copy = LeavingOut(doc, view, told); }
                    catch (Exception ex)
                    {
                        told.NoCopy = ex.Message;
                        told.NothingLeftOut();
                    }
                }

                // THE LONGEST SIDE IS ASKED FOR: of the crop's shape, which the
                // copy's picture should have; else of the first picture's.
                var tall = told.Crop && copy != null ? high > wide : first.High > first.Wide;
                byte[] again = null;
                try
                {
                    foreach (var old in Directory.GetFiles(folder)) File.Delete(old);
                    again = ExportOnce(doc, copy ?? view, folder, HeronDrawnPart.Bigger(width, first),
                                       tall ? FitDirectionType.Vertical : FitDirectionType.Horizontal);
                    if (again == null) told.NoSecond = "Revit wrote no second picture";
                }
                catch (Exception ex) { told.NoSecond = ex.Message; }

                var sent = again ?? picture;
                if (again == null)
                {
                    // Nothing of the copy is in the picture sent.
                    told.NothingLeftOut();
                }
                var drawn = again == null ? first : HeronPictureCut.Drawn(again);
                var right = told.Crop ? HeronPicture.SameShape(sent, wide, high)
                                      : !drawn.MostlyEmpty || !told.SomethingUnknown;
                var part = right ? null : drawn.Cut();
                sent = HeronPictureCut.Cut(sent, part, width);
                told.Cut = part != null;
                told.Wider = told.Crop ? !HeronPicture.SameShape(sent, wide, high)
                                       : !right && part == null;
                notes.AddRange(HeronDrawnPart.Words(told));
                return sent;
            }
            catch (Exception ex)
            {
                told.NoSecond = ex.Message;
                told.NothingLeftOut();
                told.Wider = true;
                notes.AddRange(HeronDrawnPart.Words(told));
                return picture;
            }
        }

        /// <summary>
        /// A temporary copy of VIEW with everything hidden that marks a place or a
        /// size and reaches past its crop or section box; null when nothing does,
        /// or the view cannot be copied - TOLD says which.
        ///
        /// ON A COPY, never on the modeller's own view, inside the group that is
        /// always rolled back: a setting of the view itself may borrow it from a
        /// central model, and a rollback gives no borrow back.
        ///
        /// A LINKED MODEL'S LEVELS AND GRIDS go by their two categories, the one
        /// way Revit has, as ClearLinked does for a region.
        /// </summary>
        private static View3D LeavingOut(Document doc, View3D view, HeronDrawnPart.Told told)
        {
            var how = view.CanViewBeDuplicated(ViewDuplicateOption.WithDetailing)
                ? ViewDuplicateOption.WithDetailing : ViewDuplicateOption.Duplicate;
            if (!view.CanViewBeDuplicated(how))
            {
                told.NoCopy = "Revit cannot copy the view";
                return null;
            }

            using (var transaction = new Transaction(doc, Label))
            {
                transaction.Start();
                var options = transaction.GetFailureHandlingOptions();
                options.SetFailuresPreprocessor(new DismissWarnings());
                options.SetClearAfterRollback(true);
                transaction.SetFailureHandlingOptions(options);

                var copy = doc.GetElement(view.Duplicate(how)) as View3D;
                if (copy == null)
                {
                    told.NoCopy = "Revit gave no copy of the view";
                    return null;
                }
                doc.Regenerate();

                bool linked;
                var reaching = Reaching3D(doc, copy, told, out linked);
                var able = new List<ElementId>();
                foreach (var element in reaching) if (element.CanBeHidden(copy)) able.Add(element.Id);
                var gone = new HashSet<string>(StringComparer.Ordinal);
                if (doc.IsFamilyDocument)
                {
                    // Gone is what the copy lists no more (row 5b-2610).
                    HideInFamily(doc, copy, able);
                    var now = Shown(doc, copy);
                    foreach (var element in reaching)
                        if (!now.Contains(element.Id.ToString())) gone.Add(element.Id.ToString());
                }
                else foreach (var id in Hide(able, copy.HideElements)) gone.Add(id.ToString());

                // THE WHOLE CATEGORY, for one Revit would not hide by itself: with
                // Scope Boxes switched off the picture was seen to come right, and
                // hiding one scope box has not been tried.
                foreach (var past in DrawnPast)
                {
                    var left = reaching.FindAll(e => e.Category.Id.Equals(new ElementId(past))
                                                     && !gone.Contains(e.Id.ToString()));
                    if (left.Count == 0 || !SwitchedOff(copy, past)) continue;
                    foreach (var element in left) gone.Add(element.Id.ToString());
                    told.Whole.Add(left[0].Category.Name);
                }

                if (linked)
                {
                    foreach (var datum in new[] { BuiltInCategory.OST_Levels, BuiltInCategory.OST_Grids })
                        if (SwitchedOff(copy, datum))
                            told.WithLink.Add(Category.GetCategory(doc, new ElementId(datum)).Name);
                }

                foreach (var element in reaching)
                    Put(gone.Contains(element.Id.ToString()) ? told.LeftOut : told.Still, element);
                foreach (var category in told.WithLink)
                {
                    told.LeftOut.Remove(category);
                    told.Still.Remove(category);
                    told.NoBox.Remove(category);
                }
                if (told.LeftOut.Count == 0 && told.WithLink.Count == 0) return null;

                doc.Regenerate();
                if (transaction.Commit() == TransactionStatus.Committed) return copy;
                told.NothingLeftOut();
                told.NoCopy = "Revit would not keep the temporary copy";
                return null;
            }
        }

        /// <summary>PAST switched off in COPY, Heron's own; false when it was off, or Revit will not.</summary>
        private static bool SwitchedOff(View3D copy, BuiltInCategory past)
        {
            var id = new ElementId(past);
            if (copy.GetCategoryHidden(id)) return false;
            // A template can refuse a category; without it the view looks as it did.
            if (copy.ViewTemplateId != ElementId.InvalidElementId) copy.ViewTemplateId = ElementId.InvalidElementId;
            if (!copy.CanCategoryBeHidden(id)) return false;
            copy.SetCategoryHidden(id, true);
            return true;
        }

        /// <summary>What Revit may draw past a section box. Scope boxes were seen to.</summary>
        private static readonly BuiltInCategory[] DrawnPast =
        {
            BuiltInCategory.OST_VolumeOfInterest,
            BuiltInCategory.OST_Levels,
            BuiltInCategory.OST_Grids,
            BuiltInCategory.OST_ProjectBasePoint,
            BuiltInCategory.OST_SharedBasePoint,
        };

        /// <summary>
        /// What COPY shows that marks a place or a size - a scope box, a level, a
        /// grid, a reference plane, a base point, a note, a tag, a dimension - and
        /// is not known to lie wholly within its crop or section box. The model
        /// itself is never taken: Revit cuts it.
        ///
        /// WHAT IS DRAWN PAST THE BOX IS LOOKED FOR IN THE WHOLE MODEL, not in
        /// what the copy lists: RevitAPI.xml says of an active section box that
        /// "elements outside the active section box will not be returned" by the
        /// view's own collector, and it is those that stretch the picture. One
        /// whose category or self the view hides is passed over. Its extent is
        /// asked without a view, as one asked in the view may be cut to the box.
        ///
        /// A CROP is asked in its own X and Y, a SECTION BOX in its own axes. A
        /// CAMERA's crop is asked nothing: how far off a thing stands changes where
        /// it falls in the window, so each level, grid and plane it lists counts as
        /// reaching out. SO DOES ONE REVIT GIVES NO BOX FOR: its line may be a mile
        /// long. A note without one is left, and TOLD keeps it, as the reason the
        /// picture may still hold more.
        ///
        /// NOTHING IS SHORTENED, as a region of a plan shortens a grid: a level's
        /// extent in a 3D view is the model's own.
        /// </summary>
        private static List<Element> Reaching3D(Document doc, View3D copy, HeronDrawnPart.Told told, out bool linked)
        {
            linked = false;
            var datums = new HashSet<string>(StringComparer.Ordinal);
            foreach (var datum in Datums) datums.Add(new ElementId(datum).ToString());
            var ownBox = new ElementId(BuiltInCategory.OST_SectionBox).ToString();

            var frame = copy.IsSectionBoxActive ? copy.GetSectionBox() : null;
            var flat = copy.CropBoxActive && !copy.IsPerspective;
            if (flat) frame = copy.CropBox;
            var toFrame = frame == null ? null : (frame.Transform ?? Transform.Identity).Inverse;

            var shown = new List<Element>();
            foreach (var element in new FilteredElementCollector(doc, copy.Id)
                                        .WhereElementIsNotElementType()) shown.Add(element);
            var listed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var element in shown) listed.Add(element.Id.ToString());
            foreach (var past in DrawnPast)
            {
                if (copy.GetCategoryHidden(new ElementId(past))) continue;
                foreach (var element in new FilteredElementCollector(doc).OfCategory(past)
                                            .WhereElementIsNotElementType())
                    if (!listed.Contains(element.Id.ToString()) && !element.IsHidden(copy)) shown.Add(element);
            }

            var reaching = new List<Element>();
            foreach (var element in shown)
            {
                if (element is RevitLinkInstance) { linked = true; continue; }
                if (element is ConnectorElement) continue;
                Category category = null;
                try { category = element.Category; }
                catch (Autodesk.Revit.Exceptions.InvalidOperationException) { category = null; }
                if (category == null) continue;
                var key = category.Id.ToString();
                var plane = element as DatumPlane;
                var marksAPlace = plane != null || datums.Contains(key);
                if (key == ownBox || (!marksAPlace && category.CategoryType != CategoryType.Annotation)) continue;
                if (plane != null && !plane.CanBeVisibleInView(copy)) continue;

                var box = toFrame == null ? null : element.get_BoundingBox(marksAPlace ? null : copy);
                if (box == null)
                {
                    if (marksAPlace) reaching.Add(element);
                    else if (toFrame != null) Put(told.NoBox, element);
                    continue;
                }
                XYZ low = null, high = null;
                Grow(box, ref low, ref high);
                var inFrame = new BoundingBoxXYZ { Transform = toFrame, Min = low, Max = high };
                low = null;
                high = null;
                Grow(inFrame, ref low, ref high);
                var within = flat
                    ? HeronPicture.BoxReach(new[] { frame.Min.X, frame.Min.Y }, new[] { frame.Max.X, frame.Max.Y },
                                            new[] { low.X, low.Y }, new[] { high.X, high.Y }, Touching)
                      == HeronPicture.Reach.Inside
                    : !HeronPicture.ReachesOut(new[] { frame.Min.X, frame.Min.Y, frame.Min.Z },
                                               new[] { frame.Max.X, frame.Max.Y, frame.Max.Z },
                                               new[] { low.X, low.Y, low.Z }, new[] { high.X, high.Y, high.Z },
                                               Touching);
                if (!within) reaching.Add(element);
            }
            return reaching;
        }

        // ------------------------------------------------------- a named view

        private static string OfView(UIDocument uiDoc, Document doc, string name,
                                     int width, bool clamped)
        {
            string problem = null;
            var view = name.Length == 0 ? uiDoc.ActiveView : ViewNamed(doc, name, out problem);
            if (name.Length > 0 && view == null) return problem;
            if (view == null)
            {
                return Json.Error("no_view",
                    "Revit has no view in front to picture. Name a view, and try again.");
            }

            if (view.IsTemplate || !view.CanBePrinted)
            {
                return Json.Error("not_printable",
                    "'" + view.Name + "' cannot be exported as a picture - "
                    + (view.IsTemplate ? "it is a view template" : "Revit cannot print a view of that kind")
                    + ". Name a plan, section, elevation, 3D view or sheet. Nothing was pictured.");
            }

            // NO GROUP ON A READ-ONLY DOCUMENT, because Revit will not start
            // one there - and nothing here makes anything a group would need
            // to undo. See the class summary.
            //
            // AND WATCHED WHERE THERE IS ONE, like every write job's group: a
            // capture is never kept, but its rollback must not take the last
            // kept job's elements with it any more than a preview's may - see
            // RevitFragment.RollBackAndCheck, which every rollback here goes
            // through.
            //
            // THE NAME IS READ BEFORE THE GROUP, because the catch below runs
            // after Exported has rolled it back, and nothing here reads an
            // element after a rollback (5b-1090).
            var viewName = view.Name;
            using (var watch = doc.IsReadOnly ? null : RevitFragment.Watch(doc, Label, Label))
            {
                var group = doc.IsReadOnly ? null : new TransactionGroup(doc, Label);
                HeronRollbackWitness.Outcome after = null;
                try
                {
                    if (group != null) group.Start();
                    return Exported(doc, view, width, clamped, "view", null, null, 0,
                                    ref after, group, watch);
                }
                catch (Exception ex)
                {
                    // Exported rolls the group back in its own finally before an
                    // exception leaves it; asked again, the helper gives the same
                    // answer, and a group Start never began counts as undone.
                    if (group != null) after = RevitFragment.RollBackAndCheck(group, doc, watch);
                    return Json.Error("capture_failed",
                        "Revit could not picture '" + viewName + "': " + ex.Message + ". "
                        + Undone(after));
                }
                finally
                {
                    if (group != null) group.Dispose();
                }
            }
        }

        /// <summary>
        /// The view with this name, or null and the refusal to give back.
        ///
        /// Revit lets a floor plan and a ceiling plan share a name, so a name
        /// that matches two is refused with each one written the second way
        /// this accepts - "CeilingPlan: Level 1", the view type as Revit spells
        /// it - so the chat can copy one back exactly. Templates are never a
        /// match: a template is a set of settings, not something to look at.
        ///
        /// A SHEET ALSO ANSWERS TO ITS NUMBER, AND ANY VIEW TO ITS ELEMENT ID
        /// (row 5b-2015), read only when no view carries the text as its name.
        /// On Revit 2020, 2026-11-24, three sheets of one model
        /// were all "Unnamed", and the refusal offered "DrawingSheet: Unnamed"
        /// three times - none of them usable. Sheets are listed by number now,
        /// "Sheet A101 - Unnamed", which is read back. The binder's OneView
        /// reads the same three ways through the same helpers.
        /// </summary>
        private static View ViewNamed(Document doc, string name, out string problem)
        {
            problem = null;
            var exact = new List<View>();
            var anyCase = new List<View>();
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
            {
                var view = element as View;
                if (view == null || view.IsTemplate) continue;

                var typed = view.ViewType.ToString() + ": " + view.Name;
                if (string.Equals(view.Name, name, StringComparison.Ordinal)
                    || string.Equals(typed, name, StringComparison.Ordinal))
                    exact.Add(view);
                else if (string.Equals(view.Name, name, StringComparison.OrdinalIgnoreCase)
                         || string.Equals(typed, name, StringComparison.OrdinalIgnoreCase))
                    anyCase.Add(view);
            }

            var found = exact.Count > 0 ? exact : anyCase;
            if (found.Count == 1) return found[0];

            if (found.Count == 0)
            {
                // Row 5b-2015: a sheet's number, or a view's element id - the
                // text naming two different views that way is refused.
                var sheet = RevitFragment.SheetNumbered(doc, name);
                var byId = RevitFragment.ViewWithId(doc, name);
                if (byId != null && byId.IsTemplate) byId = null;
                if (sheet != null && byId != null && !sheet.Id.Equals(byId.Id))
                {
                    problem = Json.Error("ambiguous_view",
                        "'" + name + "' is the number of " + RevitFragment.ViewLabel(sheet)
                        + " and the element id of " + RevitFragment.ViewLabel(byId)
                        + ". Write '" + RevitFragment.ViewLabel(sheet) + "' for the sheet. "
                        + "Nothing was pictured.");
                    return null;
                }
                if (sheet != null) return sheet;
                if (byId != null) return byId;

                problem = Json.Error("no_such_view",
                    "There is no view called '" + name + "' in \"" + doc.Title + "\", and no "
                    + "sheet numbered that. revit_views names the view in front; the Project "
                    + "Browser has the rest. A sheet is named by its number too - 'A101' or "
                    + "'Sheet A101 - Plans' - and any view by its element id. Nothing was pictured.");
                return null;
            }

            var names = new List<string>();
            foreach (var view in found)
                names.Add(view is ViewSheet ? RevitFragment.ViewLabel(view)
                                            : view.ViewType.ToString() + ": " + view.Name);
            names.Sort(StringComparer.Ordinal);
            problem = Json.Error("ambiguous_view",
                found.Count + " views are called '" + name + "'. Name one exactly as written "
                + "here: " + string.Join(", ", names.ToArray()) + ". Nothing was pictured.");
            return null;
        }

        // ---------------------------------------------------- elements, by id

        private static string OfElements(Document doc, string idText, int width, bool clamped,
                                         string side)
        {
            if (HeronStop.IsStopped)
            {
                return Json.Error("stopped", HeronStop.Message);
            }

            if (doc.IsReadOnly)
            {
                return Json.Error("read_only",
                    "\"" + doc.Title + "\" is open read-only, and picturing elements needs a "
                    + "temporary 3D view Revit will not make there. Name a view instead. "
                    + "Nothing was pictured.");
            }

            // TWO SHAPES OF ID, EACH READ ITS OWN WAY (5b-1314). Revit's
            // number goes through the binder's own reading of typed ids -
            // digits, each once - so an id copied out of any Heron answer reads
            // the same here as it does there. The UniqueId the family form
            // tools answer with is looked up by Revit itself, below. Neither
            // is ever built into an ElementId: that constructor changed from
            // int to long at Revit 2024 (D-05), and a UniqueId needs none.
            var typed = new List<string>();
            var unique = new List<string>();
            var problem = SplitIds(idText, typed, unique);
            if (problem != null) return Json.Error("bad_ids", problem);

            var wanted = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var id in typed) wanted[id] = false;

            var framed = new List<Element>();
            if (typed.Count > 0)
            {
                foreach (var element in new FilteredElementCollector(doc).WhereElementIsNotElementType())
                {
                    var key = element.Id.ToString();
                    if (!wanted.ContainsKey(key) || wanted[key]) continue;
                    wanted[key] = true;
                    framed.Add(element);
                    if (framed.Count == typed.Count) break;
                }
            }

            var missing = new List<string>();
            foreach (var id in typed) if (!wanted[id]) missing.Add(id);

            // A UNIQUEID IS REVIT'S OWN LOOKUP, Document.GetElement(string), as
            // REPORT_FAMILY_FORMS reads the same ids. One that names nothing
            // here - another family's form, a project in front, a typing slip -
            // or names an element type, which the collector above never
            // matches either, is named with the numbers that name nothing. An
            // element named both ways is framed once.
            foreach (var id in unique)
            {
                Element element = null;
                try { element = doc.GetElement(id); }
                catch (Exception) { element = null; }

                if (element == null || element is ElementType)
                {
                    missing.Add(id);
                    continue;
                }
                if (!framed.Exists(e => e.Id.Equals(element.Id))) framed.Add(element);
            }

            if (framed.Count == 0)
            {
                return Json.Error("no_such_elements",
                    "None of the " + missing.Count + " id(s) names a placed element in \""
                    + doc.Title + "\": " + string.Join(", ", missing.ToArray())
                    + ". An id belongs to one model, or one family, and is gone once its element "
                    + "is deleted. Nothing was pictured.");
            }

            // THE BOX ROUND WHAT IS LEFT ONCE DATUMS, LINKS AND ANNOTATION ARE
            // TAKEN OUT - each one taken out is named, so a picture that shows
            // fewer things than were asked for says why.
            var left = new List<string>();
            var notes = new List<string>();
            Skipped(missing, left);
            XYZ low = null, high = null;
            var shown = 0;
            var inFrame = new List<ElementId>();
            foreach (var element in framed)
            {
                var why = LeftOut(element);
                var box = why == null ? element.get_BoundingBox(null) : null;
                if (why == null && box == null) why = "has no extent in the model";
                if (why != null)
                {
                    left.Add(element.Id + " " + why);
                    continue;
                }

                Grow(box, ref low, ref high);
                shown++;
                inFrame.Add(element.Id);
            }

            if (shown == 0)
            {
                return Json.Error("nothing_to_frame",
                    "None of the " + framed.Count + " element(s) can be framed in 3D: "
                    + string.Join("; ", left.ToArray()) + ". Give the ids of model elements, "
                    + "or name a view. Nothing was pictured.");
            }

            var threeD = IsometricType(doc);
            if (threeD == null)
            {
                return Json.Error("no_isometric_type",
                    "\"" + doc.Title + "\" has no 3D view type to make a temporary view from. "
                    + "Name an existing view instead. Nothing was pictured.");
            }

            var margin = Margin(Math.Max(high.X - low.X, Math.Max(high.Y - low.Y, high.Z - low.Z)),
                                doc.IsFamilyDocument);
            var section = new BoundingBoxXYZ();
            section.Min = new XYZ(low.X - margin, low.Y - margin, low.Z - margin);
            section.Max = new XYZ(high.X + margin, high.Y + margin, high.Z + margin);

            HeronRollbackWitness.Outcome after = null;
            using (var watch = RevitFragment.Watch(doc, Label, Label))
            using (var group = new TransactionGroup(doc, Label))
            {
                try
                {
                    group.Start();

                    View3D view;
                    string hidden = null;
                    string crossing = null;
                    // A family's: what is to be hidden, and what the view listed
                    // before it was - so what is said of it can be read back.
                    Dictionary<string, string> reaching = null;
                    List<string> connectors = null;
                    HashSet<string> before = null;
                    var fitScale = 0;
                    using (var transaction = new Transaction(doc, Label))
                    {
                        transaction.Start();
                        var options = transaction.GetFailureHandlingOptions();
                        options.SetFailuresPreprocessor(new DismissWarnings());
                        options.SetClearAfterRollback(true);
                        transaction.SetFailureHandlingOptions(options);

                        view = View3D.CreateIsometric(doc, threeD.Id);
                        Prepare(doc, view, section);

                        // ROW 5b-2099. The side asked for, or Revit's own
                        // isometric; and in a family a scale fitted to the
                        // frame, so a small family's edges are not drawn at a
                        // building's line weight. A project keeps today's.
                        if (side.Length > 0) LookFrom(view, section, side);
                        if (doc.IsFamilyDocument)
                            fitScale = FitScale(view, Math.Max(section.Max.X - section.Min.X,
                                Math.Max(section.Max.Y - section.Min.Y, section.Max.Z - section.Min.Z)));
                        doc.Regenerate();

                        // WHAT LIES OVER THEM, hidden and named now - while
                        // every element is still in the model, never after the
                        // rollback (5b-1090). A family keeps today's picture.
                        if (!doc.IsFamilyDocument)
                        {
                            hidden = HideCoversAbove(doc, view, section, high.Z, framed);
                            if (hidden != null) doc.Regenerate();
                        }
                        else
                        {
                            // IN A FAMILY, WHAT REACHES OUT OF THE BOX (row
                            // 5b-1890) - a context slab crossing it was the
                            // frame, not the parts asked for - and every
                            // connector not asked for (row 5b-1327). Hidden
                            // together, in one go (row 5b-2610).
                            before = Shown(doc, view);
                            var ids = new List<ElementId>();
                            reaching = ReachingOut(doc, view, section, framed, ids);
                            connectors = Connectors(doc, view, inFrame, ids);
                            HideInFamily(doc, view, ids);
                        }

                        // COMMITTED INSIDE THE GROUP, so Revit has drawn the
                        // view before it is asked to export it - and the
                        // group, rolled back below, still takes it away.
                        if (transaction.Commit() != TransactionStatus.Committed)
                        {
                            after = RevitFragment.RollBackAndCheck(group, doc, watch);
                            return Json.Error("capture_failed",
                                "Revit would not make the temporary 3D view. "
                                + Undone(after));
                        }
                    }

                    // READ OFF THE COMMITTED VIEW, the one that is exported: what
                    // it no longer lists is named as hidden, and what it still
                    // does as still drawn - never what Heron only asked for.
                    if (before != null)
                        crossing = HeronPicture.Settled(reaching, connectors, before,
                                                        Shown(doc, view), notes);

                    return Exported(doc, view, width, clamped, "elements",
                                    string.Join("; ", left.ToArray()), hidden, shown,
                                    ref after, group, watch,
                                    fitScale: fitScale, side: side, notes: notes, crossing: crossing);
                }
                catch (Exception ex)
                {
                    after = RevitFragment.RollBackAndCheck(group, doc, watch);
                    return Json.Error("capture_failed",
                        "Revit could not picture those elements: " + ex.Message + ". "
                        + Undone(after));
                }
            }
        }

        /// <summary>
        /// The typed ids sorted by shape into Revit's numbers and UniqueIds,
        /// or the refusal to give back (5b-1314).
        ///
        /// A FORM HAS NO NUMBER IN ANY HERON ANSWER. CREATE_FAMILY_FORMS and
        /// REPORT_FAMILY_FORMS name a form by its
        /// UniqueId and nothing else, so a list of digits only could never
        /// picture one form out of a family the chat had just built.
        ///
        /// THE NUMBERS STILL GO THROUGH HeronBindingNote.TypedIds, so they
        /// read exactly as they did - each once, digits only. A part that is
        /// neither shape refuses the whole list, named, rather than being
        /// dropped: a picture of fewer things than were asked for with no
        /// reason given is the failure the refusals here exist to prevent.
        ///
        /// SHARED WITH THE TEMPORARY HIDE/ISOLATE (row 5b-2024), so a form's
        /// long id reads the same there as it does here. `notDone` is the word
        /// its refusals end with - "pictured" here, "hidden" or "isolated" there.
        /// </summary>
        internal static string SplitIds(string text, List<string> typed, List<string> unique,
                                        string notDone = "pictured")
        {
            var numbers = new List<string>();
            foreach (var piece in text.Split(','))
            {
                var part = piece.Trim();
                if (part.Length == 0) continue;

                if (UniqueIdShaped(part))
                {
                    if (unique.Contains(part))
                        return part + " is typed more than once - type each id once. "
                             + "Nothing was " + notDone + ".";
                    unique.Add(part);
                }
                else if (Digits(part)) numbers.Add(part);
                else
                    return "\"" + part + "\" is not an element id. Give the ids as Heron's "
                         + "answers print them - Revit's number, digits only, or the long id "
                         + "the family form tools give back - comma separated, with nothing "
                         + "else in the list. Nothing was " + notDone + ".";
            }

            if (numbers.Count == 0 && unique.Count == 0)
                return "'" + text + "' is not a list of element ids. Type them as Heron's "
                     + "answers print them, comma separated. Nothing was " + notDone + ".";
            if (numbers.Count == 0) return null;

            string problem;
            var read = HeronBindingNote.TypedIds(string.Join(",", numbers.ToArray()), out problem);
            if (read == null)
                return problem ?? "'" + text + "' is not a list of element ids. Type them as "
                     + "Revit shows them - digits only, comma separated. Nothing was " + notDone + ".";
            typed.AddRange(read);
            return null;
        }

        /// <summary>
        /// Whether TEXT has the shape of a Revit UniqueId: a GUID - eight,
        /// four, four, four and twelve hex digits, hyphens between - then a
        /// hyphen and hex digits, as in bfa50ce5-...-00000b71. The shape
        /// only; whether the document has it is Document.GetElement's answer.
        /// ONE RULE (row 5b-2276): the binder's HeronBindingNote.IsUniqueId,
        /// so the two ways an id is typed cannot drift apart.
        /// </summary>
        private static bool UniqueIdShaped(string text)
        {
            return HeronBindingNote.IsUniqueId(text);
        }

        /// <summary>Whether TEXT is one or more of the ten ASCII digits and nothing else.</summary>
        private static bool Digits(string text)
        {
            foreach (var c in text)
                if (c < '0' || c > '9') return false;
            return text.Length > 0;
        }

        /// <summary>
        /// Name in LEFT each id that names no placed element, and picture the
        /// rest (row 5b-2245): one deleted element among forty refused the
        /// whole picture. Nothing is skipped unsaid, and a list where NO id
        /// names one is still refused.
        /// </summary>
        private static void Skipped(List<string> missing, List<string> left)
        {
            foreach (var id in missing)
                left.Add(id + " names no placed element in this model and was skipped");
        }

        /// <summary>
        /// Why an element given by id is left out of the box, or null to frame
        /// it. A datum or a link frames the whole building, and annotation
        /// has no place in a 3D picture.
        /// </summary>
        private static string LeftOut(Element element)
        {
            if (element is RevitLinkInstance) return "is a linked model";

            // A FORM IN A FAMILY IS FRAMED BY ITS BOX, WHATEVER ITS CATEGORY.
            // Left at the family's own subcategory a form's Category is null,
            // and given one it is that subcategory (row 5b-370, measured), so
            // asking the category first refused every form nobody had given a
            // subcategory - "2829 has no category" (row 5b-1311). A form is
            // what the family is made of, never a datum or annotation. Never
            // run in Revit: NEEDS-CHECKING Group IO.
            if (element is GenericForm && element.Document.IsFamilyDocument) return null;

            var category = element.Category;
            if (category == null) return "has no category";
            foreach (var datum in Datums)
                if (category.Id.Equals(new ElementId(datum))) return "is a datum (" + category.Name + ")";
            if (category.CategoryType != CategoryType.Model)
                return "is not a model element (" + category.Name + ")";
            return null;
        }

        /// <summary>The categories that mark a place rather than make a thing.</summary>
        private static readonly BuiltInCategory[] Datums =
        {
            BuiltInCategory.OST_Levels,
            BuiltInCategory.OST_Grids,
            BuiltInCategory.OST_ProjectBasePoint,
            BuiltInCategory.OST_SharedBasePoint,
            BuiltInCategory.OST_CLines,
            BuiltInCategory.OST_VolumeOfInterest,
        };

        /// <summary>
        /// Widen LOW and HIGH to take in all eight corners of BOX, in model
        /// coordinates - a box's Min and Max are in its own Transform, which is
        /// not promised to be the identity.
        /// </summary>
        private static void Grow(BoundingBoxXYZ box, ref XYZ low, ref XYZ high)
        {
            var transform = box.Transform ?? Transform.Identity;
            foreach (var x in new[] { box.Min.X, box.Max.X })
            foreach (var y in new[] { box.Min.Y, box.Max.Y })
            foreach (var z in new[] { box.Min.Z, box.Max.Z })
            {
                var p = transform.OfPoint(new XYZ(x, y, z));
                low = low == null ? p : new XYZ(Math.Min(low.X, p.X), Math.Min(low.Y, p.Y), Math.Min(low.Z, p.Z));
                high = high == null ? p : new XYZ(Math.Max(high.X, p.X), Math.Max(high.Y, p.Y), Math.Max(high.Z, p.Z));
            }
        }

        private static ViewFamilyType IsometricType(Document doc)
        {
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)))
            {
                var type = element as ViewFamilyType;
                if (type != null && type.ViewFamily == ViewFamily.ThreeDimensional) return type;
            }
            return null;
        }

        /// <summary>
        /// The temporary view, made to show the elements and nothing else.
        ///
        /// ITS TEMPLATE IS TAKEN OFF FIRST. A 3D view type can carry a default
        /// template, and a view under one refuses every setting below. Each
        /// setting after that is on its own: a category Revit will not hide,
        /// or a style it will not set, costs that one setting and never the
        /// picture.
        ///
        /// A family's connectors are not hidden here: see Connectors.
        /// </summary>
        private static void Prepare(Document doc, View3D view, BoundingBoxXYZ section)
        {
            view.ViewTemplateId = ElementId.InvalidElementId;
            view.SetSectionBox(section);
            view.IsSectionBoxActive = true;

            try { view.DetailLevel = ViewDetailLevel.Fine; }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { }
            catch (InvalidOperationException) { }
            try { view.DisplayStyle = DisplayStyle.ShadingWithEdges; }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { }
            catch (InvalidOperationException) { }

            var datums = new List<ElementId>();
            foreach (var datum in Datums) datums.Add(new ElementId(datum));

            var hide = new List<ElementId>();
            foreach (Category category in doc.Settings.Categories)
            {
                if (category == null) continue;
                if (category.CategoryType == CategoryType.Model && !datums.Contains(category.Id))
                    continue;
                hide.Add(category.Id);
            }

            foreach (var category in hide)
            {
                try
                {
                    if (view.CanCategoryBeHidden(category))
                        view.SetCategoryHidden(category, true);
                }
                catch (Autodesk.Revit.Exceptions.ArgumentException) { }
                catch (Autodesk.Revit.Exceptions.InvalidOperationException) { }
            }
        }

        /// <summary>
        /// A family's connectors that are not among ASKED, by id; each one Revit
        /// lets be hidden in VIEW is added to IDS. The hide is HideInFamily's.
        ///
        /// IN A FAMILY, EVERY CONNECTOR NOT ASKED FOR IS HIDDEN, BY ELEMENT AND
        /// NOT BY CATEGORY (row 5b-1327). Seen on Revit 2020 on 2026-10-22: a CCTV
        /// family's three electrical connectors drew their symbols at the same
        /// pixels in every picture, outside a section box that could not hold
        /// them, and FitToPage fitted the picture to them, so the form asked
        /// for came out small. A connector in ASKED stays - hiding the thing
        /// being framed would picture an empty box - and the others still go,
        /// so they cannot pull the fit out again. A connector id left out of
        /// the frame (no extent) is hidden like the rest, and named in leftOut.
        ///
        /// BY ELEMENT, BECAUSE REVIT REFUSES THE CATEGORY - measured on Revit
        /// 2020 on 2026-10-23 (NEEDS-CHECKING IV0), in that CCTV family: the
        /// connectors' category, "Connector Element", is a MODEL category that
        /// doc.Settings.Categories has not got, Category.GetCategory returns
        /// null for it, and View.CanCategoryBeHidden says false - so the loop
        /// in Prepare never meets it, and naming it outright was skipped (IV2, the
        /// circles still there). Element.CanBeHidden said true for each of the
        /// three. ConnectorElement occurs in families only, so a project has
        /// none to hide.
        ///
        /// NOTHING ELSE IN A FAMILY IS HIDDEN WITH THEM. A reference line is a
        /// ModelCurve (IsReferenceLine) - model geometry, which the section
        /// box cuts as it cuts a form. A light source is an element of
        /// OST_LightingFixtureSource, and nothing in the API or in any picture
        /// says it draws past the box. Hiding either would be a guess; one
        /// seen doing what the connectors did is a row of its own.
        /// </summary>
        private static List<string> Connectors(Document doc, View view, ICollection<ElementId> asked,
                                               List<ElementId> ids)
        {
            var connectors = new List<string>();
            foreach (var connector in new FilteredElementCollector(doc).OfClass(typeof(ConnectorElement)))
            {
                if (asked.Contains(connector.Id)) continue;
                connectors.Add(connector.Id.ToString());
                // Not guarded: the API documents it throwing only for a null
                // view, and a throw would end the capture with its reason.
                if (connector.CanBeHidden(view)) ids.Add(connector.Id);
            }
            return connectors;
        }

        /// <summary>
        /// A temporary view's scale set to the one HeronPicture.FitScale picks
        /// for a frame LONGESTFEET long (model feet), and that scale answered -
        /// or 0 when none was set: a length past what 1:5000 draws, or a scale
        /// Revit refuses, which costs the scale and never the picture.
        ///
        /// ROW 5b-2099. Only a view Heron made for this picture is ever given
        /// one - the elements way's 3D view, a region's copy - and only in a
        /// family, where the thick edges were seen. Both are taken away by the
        /// group's rollback. View.Scale is read and set on every release 2020
        /// to 2027 (tools/check-api-surface.py). Never run in Revit:
        /// NEEDS-CHECKING Group RQ.
        /// </summary>
        private static int FitScale(View view, double longestFeet)
        {
            var scale = HeronPicture.FitScale(longestFeet * MmPerFoot);
            if (scale <= 0) return 0;
            try
            {
                view.Scale = scale;
                return view.Scale == scale ? scale : 0;
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return 0; }
            catch (InvalidOperationException) { return 0; }
        }

        /// <summary>
        /// The temporary 3D view turned to look from SIDE - a word as
        /// HeronPicture.SideKey writes it - at the centre of SECTION, down at
        /// Revit's isometric angle. ROW 5b-2099: CreateIsometric always gave
        /// the same corner, so the front (service) face of a unit facing -Y
        /// was never in the picture, and nothing could ask for another.
        ///
        /// THE FAMILY'S OWN FACES, as its template's views name them: Front
        /// looks from -Y, Right from +X. In a project the same axes, Revit's
        /// internal ones. The eye stands back the box's diagonal from its
        /// centre, outside the box; in an isometric view that only places the
        /// view, never its size - FitToPage sizes the picture.
        ///
        /// A SIDE REVIT WILL NOT TAKE ENDS THE PICTURE, said: a picture from
        /// another side, sent as if it were the one asked for, would show a
        /// face the chat reads as the front. View3D.SetOrientation and the
        /// ViewOrientation3D constructor are on every release 2020 to 2027.
        /// Never run in Revit: NEEDS-CHECKING Group RQ.
        /// </summary>
        private static void LookFrom(View3D view, BoundingBoxXYZ section, string side)
        {
            double[] toEye, up;
            if (!HeronPicture.SideView(side, out toEye, out up))
                throw new InvalidOperationException("'" + side + "' is not a side Heron can look from");

            var centre = section.Min.Add(section.Max).Divide(2);
            var reach = section.Max.Subtract(section.Min).GetLength();
            var eyeward = new XYZ(toEye[0], toEye[1], toEye[2]);
            var eye = centre.Add(eyeward.Multiply(reach));
            try
            {
                view.SetOrientation(new ViewOrientation3D(eye, new XYZ(up[0], up[1], up[2]),
                                                          eyeward.Negate()));
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException ex)
            {
                throw new InvalidOperationException(
                    "Revit would not turn the temporary 3D view to look from the " + side
                    + " (" + ex.Message + ")", ex);
            }
        }

        /// <summary>
        /// Hide in VIEW the floors, ceilings and roofs lying wholly above the
        /// framed elements and inside the section box, and answer what was
        /// hidden - "id (Category)", "; " between - or null for nothing.
        ///
        /// WHY (row 5b-1328). The margin is at least a foot on every side, so
        /// a slab just over ducts is inside the box, and an isometric looks
        /// down on it. Seen on Revit 2020 on 2026-10-22 in a copy of its
        /// rme_basic_sample_project: three ducts at about 3.16 m came out as
        /// the top of the slab over them, the ducts only dark rectangles where
        /// the box cut them. Of the three ways the row named, this one leaves
        /// the box, the camera and everything else as it was:
        ///   - A SMALLER MARGIN ABOVE moves the top of every picture's box, and
        ///     a slab hard on the ducts is inside any margin that still keeps
        ///     their own top faces whole.
        ///   - A VIEW FROM BELOW pictures ducts above a ceiling as the ceiling.
        ///   - THIS hides only what lies over them, and the answer names it, so
        ///     a modeller checking a clearance is never told the slab is gone.
        ///
        /// WHOLLY ABOVE: its lowest point at or above TOP, the framed
        /// elements' own top before the margin. A floor the ducts pass through,
        /// a ceiling under them, a roof whose eave comes down among them - each
        /// reaches below TOP, and stays. An id asked for is never hidden. Only
        /// these three categories: a beam over the ducts still shows, and one
        /// seen covering them is a row of its own. A floor in a linked model
        /// stays too: the collector reads this model alone.
        ///
        /// FROM THE VIEW'S OWN COLLECTOR, the elements Revit says the view
        /// shows, so one it does not show is never named as hidden. An element
        /// Revit will not hide is passed over; a hide Revit refuses costs the
        /// hide, never the picture, and names nothing.
        /// </summary>
        private static string HideCoversAbove(Document doc, View3D view, BoundingBoxXYZ section,
                                              double top, List<Element> framed)
        {
            var covers = new ElementMulticategoryFilter(new List<BuiltInCategory>
            {
                BuiltInCategory.OST_Floors,
                BuiltInCategory.OST_Ceilings,
                BuiltInCategory.OST_Roofs,
            });
            var inBox = new BoundingBoxIntersectsFilter(new Outline(section.Min, section.Max));

            var ids = new List<ElementId>();
            var named = new List<string>();
            foreach (var element in new FilteredElementCollector(doc, view.Id)
                         .WhereElementIsNotElementType().WherePasses(covers).WherePasses(inBox))
            {
                if (framed.Exists(e => e.Id.Equals(element.Id))) continue;
                var box = element.get_BoundingBox(null);
                if (box == null) continue;

                XYZ low = null, high = null;
                Grow(box, ref low, ref high);
                if (low.Z < top - Touching) continue;
                if (!element.CanBeHidden(view)) continue;

                ids.Add(element.Id);
                named.Add(element.Id + " (" + element.Category.Name + ")");
            }
            if (ids.Count == 0) return null;

            try { view.HideElements(ids); }
            catch (Autodesk.Revit.Exceptions.ArgumentException) { return null; }
            catch (Autodesk.Revit.Exceptions.InvalidOperationException) { return null; }
            return string.Join("; ", named.ToArray());
        }

        /// <summary>
        /// IN A FAMILY, every model element VIEW lists that was not asked for
        /// and whose extent reaches out past a face of the section box, by id:
        /// "id (Category)", a form at the family's own subcategory named
        /// "form". Each one Revit lets be hidden is added to IDS; the hide is
        /// HideInFamily's, and what is said of it HeronPicture.Settled's.
        ///
        /// WHY (row 5b-1890, issue #1051 item A5). Seen 2026-11-19 on Revit
        /// 2020: given `elements=` for a hanger's small parts, the frame zoomed
        /// out to a context slab crossing the section box, and the parts could
        /// not be shown close up. The connectors' symbols did the same (row
        /// 5b-1327), and every connector not asked for is hidden; this is the
        /// same move for the rest of the family's model elements.
        ///
        /// ONLY WHAT REACHES OUT. An element lying wholly inside the box stays
        /// - it is the parts' context, and the box was drawn round them. An id
        /// asked for is never hidden. HeronPicture.ReachesOut decides, with the
        /// same tolerance as the covers above, and is proved without Revit.
        ///
        /// ONLY IN A FAMILY, where it was seen. In a project the floors,
        /// ceilings and roofs over the elements are HideCoversAbove's, and a
        /// wall or a pipe through the box is the elements' setting; hiding it
        /// there was not asked for, and whether it zooms a project's picture
        /// out is not measured (NEEDS-CHECKING Group PM).
        ///
        /// FROM THE VIEW'S OWN COLLECTOR, crossed with the box, so an element
        /// the view does not show is never named. Connectors are listed apart; a
        /// category that is not a model one is hidden by category already.
        ///
        /// ONE REVIT WILL NOT HIDE COSTS ITSELF AND IS SAID (issue #2208): the
        /// rest are hidden, and each still drawn is named in the reply.
        /// </summary>
        private static Dictionary<string, string> ReachingOut(Document doc, View3D view,
                                                              BoundingBoxXYZ section,
                                                              List<Element> framed, List<ElementId> ids)
        {
            var inBox = new BoundingBoxIntersectsFilter(new Outline(section.Min, section.Max));
            var boxLow = new[] { section.Min.X, section.Min.Y, section.Min.Z };
            var boxHigh = new[] { section.Max.X, section.Max.Y, section.Max.Z };

            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var element in new FilteredElementCollector(doc, view.Id)
                         .WhereElementIsNotElementType().WherePasses(inBox))
            {
                if (framed.Exists(e => e.Id.Equals(element.Id))) continue;
                if (element is ConnectorElement) continue;

                Category category = null;
                try { category = element.Category; }
                catch (Autodesk.Revit.Exceptions.InvalidOperationException) { category = null; }
                if (category != null && category.CategoryType != CategoryType.Model) continue;

                var box = element.get_BoundingBox(null);
                if (box == null) continue;
                XYZ low = null, high = null;
                Grow(box, ref low, ref high);
                if (!HeronPicture.ReachesOut(boxLow, boxHigh, new[] { low.X, low.Y, low.Z },
                                             new[] { high.X, high.Y, high.Z }, Touching))
                    continue;

                names[element.Id.ToString()] = element.Id + " ("
                    + (category == null ? "form" : category.Name) + ")";
                if (element.CanBeHidden(view)) ids.Add(element.Id);
            }
            return names;
        }

        /// <summary>
        /// Hide IDS with CALL - one of the two hides of a view Heron made for this
        /// picture, never one of the modeller's - and answer the ones Revit TOOK.
        /// In one call; Revit takes or refuses a list whole, so a refused list is
        /// tried one by one, and an element refused then costs itself, never the
        /// picture. In a family "took" is not "hid": see HideInFamily.
        /// </summary>
        private static List<ElementId> Hide(List<ElementId> ids, Action<ICollection<ElementId>> call)
        {
            var hidden = new List<ElementId>();
            if (ids.Count == 0) return hidden;
            try
            {
                call(ids);
                return ids;
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException) { }
            catch (Autodesk.Revit.Exceptions.InvalidOperationException) { }

            foreach (var id in ids)
            {
                try
                {
                    call(new List<ElementId> { id });
                    hidden.Add(id);
                }
                catch (Autodesk.Revit.Exceptions.ArgumentException) { }
                catch (Autodesk.Revit.Exceptions.InvalidOperationException) { }
            }
            return hidden;
        }

        /// <summary>
        /// Hide IDS in VIEW - Heron's own, in a FAMILY - and draw it again.
        ///
        /// TEMPORARILY, BECAUSE THAT IS THE ONLY HIDE A FAMILY HAS (row 5b-2610).
        /// RevitAPI.xml of 2024, 2026 and 2027 says of View.HideElements that
        /// "elements cannot be hidden in Revit family documents (but they can be
        /// hidden temporarily ...)", and Element.CanBeHidden the same. Seen on
        /// Revit 2024 on 2026-12-28: HideElements throws nothing and hides
        /// nothing there, so Heron named parts as hidden that were drawn.
        ///
        /// THE LASTING HIDE IS STILL TRIED FOR WHAT IS LEFT. The 2020 file has no
        /// such sentence, and on Revit 2020 it did take a family's connectors out
        /// of the picture (NEEDS-CHECKING IV2, 2026-10-23). On 2024 it is a call
        /// that does nothing, made only when something is still listed.
        ///
        /// NOTHING IS ANSWERED, on purpose: Element.IsHidden is about the lasting
        /// hide only, so what is gone is read off the view once it is committed.
        /// The mode is this view's own, set inside the group that is rolled back.
        ///
        /// REVIT'S COLOURED FRAME round a view in this mode is part of its window.
        /// The API's documentation does not say whether an exported picture has
        /// it; in pictures of a view in that mode, seen 2026-11-26 on Revit 2020
        /// (NEEDS-CHECKING QI1), it was not there.
        ///
        /// Never run in Revit as it stands: NEEDS-CHECKING Group UW.
        /// </summary>
        private static void HideInFamily(Document doc, View view, List<ElementId> ids)
        {
            if (ids.Count == 0) return;
            Hide(ids, view.HideElementsTemporary);
            doc.Regenerate();

            var shown = Shown(doc, view);
            var rest = ids.FindAll(id => shown.Contains(id.ToString()));
            if (rest.Count == 0) return;
            Hide(rest, view.HideElements);
            doc.Regenerate();
        }

        /// <summary>The ids of what VIEW shows, as its own collector lists them.</summary>
        private static HashSet<string> Shown(Document doc, View view)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var element in new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType())
                ids.Add(element.Id.ToString());
            return ids;
        }

        // -------------------------------------------------- the export itself

        /// <summary>
        /// Export VIEW into a folder of its own, read the picture back, delete
        /// the folder, roll the group back, and answer.
        ///
        /// THE FILE NAME IS NOT PREDICTED. Revit adds the view type and name
        /// to the stem it is given, so the folder is this capture's alone and
        /// whatever picture lands in it is the one.
        /// </summary>
        private static string Exported(Document doc, View view, int width, bool clamped,
                                       string mode, string leftOut, string hidden, int shown,
                                       ref HeronRollbackWitness.Outcome after,
                                       TransactionGroup group,
                                       HeronRollbackWitness.Watch watch,
                                       string regionOf = null, string regionSaid = null,
                                       bool detailing = true, string crossing = null,
                                       int fitScale = 0, string side = null,
                                       PastCrop past = null, List<string> notes = null)
        {
            // READ OFF THE VIEW NOW, while it is still in the model. Given
            // element ids, VIEW is the temporary 3D view, and the rollback in
            // the finally below takes it away: read after that, Revit throws
            // "The referenced object is not valid" and the finished picture is
            // thrown away with it (FRAGMENT-ISSUES 5b-1090). Nothing below the
            // finally touches `view`.
            var viewName = view.Name;
            var viewType = view.ViewType.ToString();
            // WHICH VIEW, BY ID AND - FOR A SHEET - NUMBER (row 5b-2015), so a
            // view in front that shares its name can be named back exactly.
            // A named view only: the elements way's 3D view and a region's copy
            // are temporary, and their ids are gone once the group rolls back.
            string viewId = null;
            string sheetNumber = null;
            if (mode == "view")
            {
                viewId = view.Id.ToString();
                var sheet = view as ViewSheet;
                if (sheet != null)
                {
                    try { sheetNumber = sheet.SheetNumber; } catch { sheetNumber = null; }
                }
            }

            // WHERE THE PICTURE SITS IN THE MODEL, for a named plan only - the
            // temporary 3D view of the elements way has none to give (row
            // 5b-1481). Read here, before the export and the rollback, and it
            // only reads: nothing about the view is set.
            // A REGION's copy is a plan too, cropped with its annotation crop
            // off, so its frame is read the same way (row 5b-1710).
            var frame = mode == "view" || mode == "region" ? PlanFrame(view) : null;

            var folder = Path.Combine(HeronPaths.Captures, Guid.NewGuid().ToString("N"));
            byte[] picture = null;
            var deleted = false;
            string failure = null;
            var fittedOn = "width";
            string refitFailed = null;
            var seen = new List<string>();
            try
            {
                Directory.CreateDirectory(folder);

                picture = ExportOnce(doc, view, folder, width, FitDirectionType.Horizontal);
                if (picture == null) failure = "Revit exported the view and wrote no picture.";
                else if (past != null) picture = KeptToRegion(doc, view, folder, width, picture, past);
                else if (mode == "view" && view is View3D)
                    picture = Tidied3D(doc, (View3D)view, folder, width, picture,
                                       group != null && !HeronStop.IsStopped, seen);

                // THE LONGEST SIDE IS THE WIDTH ASKED (row 5b-1890). Fitted on
                // its width, a view taller than it is wide comes back taller
                // than that - 1000 x 5159 px for a rod hanger's View 1 - and
                // the chat shrinks it before reading it, so the rest is bytes
                // nobody sees. Taken again fitted on its height, in the same
                // folder and the same group; its shape is the view's still.
                // HeronPicture decides, and is proved without Revit.
                int wide, high;
                if (picture != null && HeronPicture.Size(picture, out wide, out high)
                    && HeronPicture.TooTall(width, wide, high))
                {
                    try
                    {
                        foreach (var old in Directory.GetFiles(folder)) File.Delete(old);
                        var again = ExportOnce(doc, view, folder, width, FitDirectionType.Vertical);
                        if (again != null)
                        {
                            picture = again;
                            fittedOn = "height";
                            // Of the copy as it is now, so after any second go.
                            if (past != null) past.SecondIsSent();
                        }
                        else refitFailed = "Revit wrote no picture fitted on its height";
                    }
                    catch (Exception refit)
                    {
                        // THE FIRST PICTURE IS STILL A TRUE ONE, so it is sent,
                        // and why it is tall is said - never a refusal for size.
                        refitFailed = refit.Message;
                    }
                }
                if (past != null && picture != null)
                    past.Stretched = !HeronPicture.SameShape(picture, past.CropWide, past.CropHigh);
            }
            finally
            {
                deleted = DeleteFolder(folder);

                // THE PROMISE OF THIS FILE: whatever happened above, the group
                // is undone before anything is said about it.
                if (group != null) after = RevitFragment.RollBackAndCheck(group, doc, watch);
            }

            if (failure != null)
            {
                return Json.Error("capture_failed", failure + " "
                    + Undone(after));
            }

            if (picture.Length > LargestPicture)
            {
                return Json.Error("picture_too_large",
                    "The picture of '" + viewName + "' came to "
                    + (picture.Length / 1000).ToString(CultureInfo.InvariantCulture)
                    + " KB at " + width.ToString(CultureInfo.InvariantCulture)
                    + " px wide, too large to hand to the chat. Ask again with a smaller "
                    + "width. " + Undone(after));
            }

            // WHAT IS DRAWN OTHERWISE THAN IN THE VIEW, as sentences of their own:
            // under "left out" they would say the opposite of what they mean.
            var pictureNotes = new List<string>();
            if (notes != null) pictureNotes.AddRange(notes);
            pictureNotes.AddRange(seen);
            if (past != null) pictureNotes.AddRange(past.Sentences());

            // THE PICTURE'S OWN SIZE, read from its header (row 5b-1890), so
            // the words say what was sent - left out when it cannot be read.
            int pictureWidth, pictureHeight;
            var sized = HeronPicture.Size(picture, out pictureWidth, out pictureHeight);

            return Json.Ok(
                Json.Str("mode", mode),
                Json.Str("view", viewName),
                Json.Str("viewType", viewType),
                Json.Str("viewId", viewId),
                Json.Str("sheetNumber", string.IsNullOrEmpty(sheetNumber) ? null : sheetNumber),
                Json.Num("pixelWidth", width),
                Json.Bool("widthClamped", clamped),
                sized ? Json.Num("pictureWidth", pictureWidth) : null,
                sized ? Json.Num("pictureHeight", pictureHeight) : null,
                Json.Str("fittedOn", fittedOn),
                Json.Str("refitFailed", refitFailed),
                Json.Num("bytes", picture.Length),
                Json.Num("shown", shown),
                Json.Str("leftOut", string.IsNullOrEmpty(leftOut) ? null : leftOut),
                past == null ? null : Json.Bool("keptToRegion", true),
                Json.Str("placesUnsure", past == null ? null : past.PlacesUnsure()),
                Json.Str("pictureNotes", pictureNotes.Count == 0
                                             ? null : string.Join(" ", pictureNotes.ToArray())),
                // IN THE FRAME AND NOT IN THE PICTURE - said, so a modeller
                // checking a clearance is never shown a slab as not there.
                Json.Str("hiddenAbove", string.IsNullOrEmpty(hidden) ? null : hidden),
                // IN A FAMILY, NOT ASKED FOR AND REACHING OUT OF THE BOX (row
                // 5b-1890) - said for the same reason.
                Json.Str("hiddenCrossing", string.IsNullOrEmpty(crossing) ? null : crossing),
                // A REGION OF A PLAN (row 5b-1710): the plan's own name - `view`
                // is the temporary copy's - what the region was, and whether
                // the copy carries the plan's tags and dimensions.
                Json.Str("regionOf", regionOf),
                Json.Str("region", regionSaid),
                mode == "region" ? Json.Bool("detailingCopied", detailing) : null,
                // ROW 5b-2099: the scale a family's temporary view was drawn at
                // (5 for 1:5), left out when none was set; and the side the
                // temporary 3D view looked from, "default" for Revit's own -
                // always sent by the elements way, so the server can tell an
                // add-in that read `side` from one that did not.
                fitScale > 0 ? Json.Num("fitScale", fitScale) : null,
                mode == "elements" ? Json.Str("side", string.IsNullOrEmpty(side) ? "default" : side) : null,
                // A PLAN'S SCALE, CROP AND CORNERS - several fields in one
                // string, left out (null) for anything but a named plan.
                frame,
                // HELD, AS FAR AS IT WAS CHECKED: Revit's status, and the
                // temporary view counted back (RevitFragment.RollBackAndCheck).
                // `keptLost` and `rollbackNote` say what the rollback took from
                // the job kept before this one, so the chat never says "nothing
                // was changed" over a loss.
                Json.Bool("rolledBack", after == null || after.Held),
                Json.Num("keptLost", after == null ? 0 : after.Lost),
                Json.Str("rollbackNote", after == null || after.Also().Length == 0
                                             ? null : after.Also()),
                Json.Bool("fileDeleted", deleted),
                Json.Str("document", doc.Title),
                Json.Str("documentPath", string.IsNullOrEmpty(doc.PathName) ? null : doc.PathName),
                Json.Str("projectKey", RevitOperations.ProjectKey(doc)),
                Json.Str("creationGuid", RevitOperations.CreationGuid(doc)),
                Json.Str("png", Convert.ToBase64String(picture)));
        }

        /// <summary>
        /// One export of VIEW into FOLDER, fitted on its width or its height to
        /// SIZE pixels, and the picture it wrote - or null for none. FOLDER is
        /// this capture's own, so whatever PNG lands in it is the one; a second
        /// export into it is made only once the first is deleted (row 5b-1890).
        /// </summary>
        private static byte[] ExportOnce(Document doc, View view, string folder, int size,
                                         FitDirectionType fit)
        {
            var options = new ImageExportOptions();
            options.FilePath = Path.Combine(folder, "capture");
            options.ExportRange = ExportRange.SetOfViews;
            options.HLRandWFViewsFileType = ImageFileType.PNG;
            options.ShadowViewsFileType = ImageFileType.PNG;
            options.ZoomType = ZoomFitType.FitToPage;
            options.FitDirection = fit;
            options.PixelSize = size;
            options.SetViewsAndSheets(new List<ElementId> { view.Id });

            // HERON'S OWN EXPORT, into its own folder, so the run guard
            // armed round this job lets it through - a fragment that
            // exports is still cancelled. See HeronRunGuard.HeronExports.
            using (HeronRunGuard.HeronExports())
            {
                doc.ExportImage(options);
            }

            var written = Directory.GetFiles(folder, "*.png");
            return written.Length == 0 ? null : File.ReadAllBytes(written[0]);
        }

        /// <summary>Millimetres in a foot, Revit's internal unit (D-20).</summary>
        private const double MmPerFoot = 304.8;

        /// <summary>
        /// A named PLAN's scale, crop and the crop's four corners in the model,
        /// as reply fields ready to join the answer - or null for any other
        /// view, or when Revit will not say. Row 5b-1481: the chat reads size
        /// tags off the picture, and these turn a pixel into a model position
        /// for DRAW_MEP_FROM_CAD's size@x,y hints.
        ///
        /// IT ONLY READS. View.Scale; View.CropBoxActive; the annotation crop's
        /// state (VIEWER_ANNOTATION_CROP_ACTIVE); whether the crop is a plain
        /// rectangle, shaped or split (ViewCropRegionShapeManager); and
        /// View.CropBox's corners through the box's own Transform. The API
        /// says of CropBox: "The X direction of the box is right on screen; Y
        /// is up" - so the picture's top-left is (Min.X, Max.Y), and a crop
        /// rotated in the plan comes out rotated in the corners. That is
        /// trusted only where the box's BasisX and BasisY ARE the view's
        /// RightDirection and UpDirection; otherwise (a reflected ceiling plan
        /// may be one) `cropCornersWhyNot` says so and no corner is sent.
        /// Every member read with tools/api-surface --members on 2026-11-09:
        /// present 2020 to 2027 with these signatures, so there is no version
        /// branch. The annotation crop's offsets were sent in ed899b5 and
        /// dropped after its review: nothing read them, and their units were
        /// not verified.
        ///
        /// MILLIMETRES FROM REVIT'S INTERNAL ORIGIN (D-20, feet x 304.8) - the
        /// numbers EXTRACT_CAD_CURVES and DRAW_MEP_FROM_CAD's runsFound give.
        /// Corners top-left, top-right, bottom-right, bottom-left, as the
        /// picture is seen, "x,y; x,y; x,y; x,y".
        ///
        /// WHAT IT CANNOT KNOW: whether Revit's picture covers the crop exactly,
        /// edge to edge. FitToPage is documented only as "fit the whole view
        /// into a specific image size". So the server holds the picture's shape
        /// against the crop's before it gives a mapping, and NEEDS-CHECKING MX19
        /// measures the rest on a real plan.
        ///
        /// A FIELD REVIT WILL NOT GIVE IS LEFT OUT, never guessed - and a throw
        /// costs the fields, never the picture: it is answered "planFrame":
        /// "unavailable" with the exception's type, so the server can tell it
        /// from an add-in too old to send any of this.
        /// </summary>
        private static string PlanFrame(View view)
        {
            if (!(view is ViewPlan)) return null;
            try
            {
                var fields = new List<string>();
                fields.Add(Json.Num("viewScale", view.Scale));
                fields.Add(Json.Bool("cropActive", view.CropBoxActive));

                var annotation = view.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE);
                if (annotation != null && annotation.HasValue)
                    fields.Add(Json.Bool("annotationCropActive", annotation.AsInteger() != 0));

                var shape = view.GetCropRegionShapeManager();
                if (shape != null)
                {
                    fields.Add(Json.Str("cropShape",
                        shape.Split ? "split" : shape.ShapeSet ? "shaped" : "rectangle"));
                }

                // THE CORNERS ONLY WHEN THE BOX'S AXES ARE THE VIEW'S OWN
                // right and up - the picture's left-to-right and bottom-to-top.
                // A reflected ceiling plan, or any view whose box is set up
                // otherwise, would put the corners in the wrong places; the
                // reason is sent instead, and the server gives no mapping.
                var box = view.CropBox;
                if (box != null)
                {
                    var transform = box.Transform ?? Transform.Identity;
                    if (!transform.BasisX.IsAlmostEqualTo(view.RightDirection)
                        || !transform.BasisY.IsAlmostEqualTo(view.UpDirection))
                    {
                        fields.Add(Json.Str("cropCornersWhyNot",
                            "the crop box's axes are not the view's right and up"));
                    }
                    else
                    {
                        var corners = new[]
                        {
                            new XYZ(box.Min.X, box.Max.Y, box.Min.Z),
                            new XYZ(box.Max.X, box.Max.Y, box.Min.Z),
                            new XYZ(box.Max.X, box.Min.Y, box.Min.Z),
                            new XYZ(box.Min.X, box.Min.Y, box.Min.Z),
                        };
                        var said = new List<string>();
                        foreach (var corner in corners)
                        {
                            var p = transform.OfPoint(corner);
                            said.Add(Mm(p.X * MmPerFoot) + "," + Mm(p.Y * MmPerFoot));
                        }
                        fields.Add(Json.Str("cropCornersMm", string.Join("; ", said.ToArray())));
                    }
                }
                return string.Join(", ", fields.ToArray());
            }
            // SAID, NEVER SILENT (review of ed899b5): a reply with no crop
            // fields read as an older add-in. The exception's type only - no
            // message, no stack.
            catch (Autodesk.Revit.Exceptions.ApplicationException ex) { return Unavailable(ex); }
            catch (InvalidOperationException ex) { return Unavailable(ex); }
        }

        /// <summary>The reply's fields when PlanFrame could not read the plan.</summary>
        private static string Unavailable(Exception ex)
        {
            return Json.Str("planFrame", "unavailable") + ", "
                 + Json.Str("planFrameError", ex.GetType().Name);
        }

        /// <summary>A length in mm to three places, never culture-dependent.</summary>
        private static string Mm(double mm)
        {
            return mm.ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Delete this capture's folder, never throwing, and say whether it
        /// went. A folder left behind is in Derived and safe to delete; the
        /// answer still says so rather than leaving a picture of somebody's
        /// model on disk unannounced.
        /// </summary>
        private static bool DeleteFolder(string folder)
        {
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                return !Directory.Exists(folder);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        // THIS FILE'S OWN SafeRollBack LIVED HERE until 2026-10-17. Every
        // rollback here now goes through RevitFragment.RollBackAndCheck, and
        // the one SafeRollBack it calls carries this one's rule: a group that
        // never started counts as undone, because Start is the line that
        // failed and nothing was made inside it.

        /// <summary>
        /// What the rollback left, in the words a capture's refusal ends on:
        /// nothing kept - said only when Revit confirmed it AND the temporary
        /// view was counted back gone - then what the rollback took from the
        /// job kept before this one, if anything. No group, nothing to say.
        /// </summary>
        private static string Undone(HeronRollbackWitness.Outcome after)
        {
            var said = after == null || after.Held ? "Nothing was kept in the model." : NotConfirmed;
            var also = after == null ? "" : after.Also();
            return also.Length == 0 ? said : said + " " + also;
        }

        private const string NotConfirmed =
            "Revit did not confirm the temporary view was taken away. Look under 3D Views "
            + "in the Project Browser, and at Undo, before going on.";

        /// <summary>
        /// Warnings dismissed, so a temporary view can never put a dialog in
        /// front of the modeller; an error rolls the transaction back, and the
        /// capture says it failed.
        /// </summary>
        private sealed class DismissWarnings : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor accessor)
            {
                foreach (var message in accessor.GetFailureMessages())
                {
                    if (message.GetSeverity() >= FailureSeverity.Error)
                        return FailureProcessingResult.ProceedWithRollBack;
                }
                foreach (var message in accessor.GetFailureMessages())
                {
                    if (message.GetSeverity() == FailureSeverity.Warning)
                        accessor.DeleteWarning(message);
                }
                return FailureProcessingResult.Continue;
            }
        }
    }
}
