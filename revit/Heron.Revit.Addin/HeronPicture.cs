// Heron-Agent:  none
// Heron-Step:   6
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Two rules RevitCapture keeps for a picture of a view, with nothing
    /// Revit-shaped in them - FRAGMENT-ISSUES row 5b-1890, issue #1112.
    ///
    /// SPLIT OUT OF RevitCapture.cs SO IT CAN BE PROVED WITHOUT REVIT, the
    /// move HeronFailureNote.cs makes: this file names no Autodesk type, so
    /// tests/Heron.Picture.TestHost links it BY SOURCE and there is ONE copy
    /// of each rule. RevitCapture reads the picture and the boxes and does
    /// what this decides.
    ///
    /// WHY (seen 2026-11-19 on Revit 2020, issue #1051 item A5). A rod hanger
    /// about 760 x 140 mm, pictured as its View 1, came back 1000 x 5159 px:
    /// the export fits the width asked and lets the height follow the view.
    /// The chat scales any picture down to its own size before it reads it,
    /// so the pixels past the width are bytes nobody sees. And with
    /// `elements=` the frame zoomed out to a context slab crossing the
    /// section box, so the small parts could not be shown close up.
    ///
    ///   THE LONGEST SIDE IS THE WIDTH ASKED. A picture that comes back
    ///   taller than that is taken again fitted on its height - Revit's own
    ///   FitDirectionType.Vertical, "fit a specific number of pixels in
    ///   vertical direction" (RevitAPI.xml, on every release since 2011). Its
    ///   shape is the view's; only its size changes.
    ///
    ///   IN A FAMILY, WHAT REACHES OUT OF THE BOX IS NOT THE PICTURE. A model
    ///   element that was not asked for and whose extent passes a face of
    ///   the section box is hidden in the temporary view and named - the
    ///   move already made for connectors (row 5b-1327), whose symbols drew
    ///   past the box and the picture was fitted to them. What lies wholly
    ///   inside the box stays as context. `Judge` says which of them are truly
    ///   gone, from what the view lists before and after (row 5b-2610).
    ///
    ///   A PICTURE FOLLOWS THE PINNED MODEL, NEVER THE WINDOW IN FRONT
    ///   (Constitution 12b, issue session-20261220 S3). Revit exports an
    ///   image of the model in front, so a chat pinned to a family whose
    ///   modeller clicked the project was searched in the PROJECT: "There is
    ///   no view called 'Sheet' in <the project>". `Pinned` names which open
    ///   model the chat meant and where it stands; RevitCapture refuses,
    ///   naming both models, when it is not the one in front.
    ///
    /// `Refusal` is asked by RevitPinnedModel for every request that names its
    /// model, the lists and Select by Category too (row 5b-2389).
    /// </summary>
    internal static class HeronPicture
    {
        /// <summary>One open model, as the pin rule needs it - no Revit type.</summary>
        internal sealed class OpenModel
        {
            internal OpenModel(string title, string path, bool inFront, string id = null)
            {
                Title = title ?? "";
                Path = path ?? "";
                InFront = inFront;
                Id = id;
            }

            internal readonly string Title;
            internal readonly string Path;
            internal readonly bool InFront;
            /// <summary>Document.CreationGUID, or null: before Revit 2024, and for a family.</summary>
            internal readonly string Id;
        }

        /// <summary>Where the model a chat is pinned to stands among the open ones.</summary>
        internal enum PinState
        {
            /// <summary>The request named no model: take the one in front, as before.</summary>
            NoPin,
            /// <summary>The pinned model is the one in front.</summary>
            InFront,
            /// <summary>The pinned model is open, and another is in front.</summary>
            Behind,
            /// <summary>No open model matches the pin.</summary>
            NotOpen,
            /// <summary>Two open models share the pinned title and no path told them apart.</summary>
            Ambiguous,
        }

        /// <summary>
        /// Which open model a request's `document` (title) and `documentPath`
        /// name, and whether it is the one in front. The same matching
        /// RevitFragment.Run does for a write: a saved model's path decides
        /// alone (case-insensitive); with no path the title does, and two of
        /// one title are ambiguous rather than a tie broken by order. `found`
        /// is the matching model, or null.
        ///
        /// AN EMPTY PATH IS AN ANSWER, null is none (row 5b-2398): the chat's
        /// model had no file. See HasAFileNow, and OtherModel for the ID.
        /// </summary>
        internal static PinState Pinned(string title, string path,
                                        System.Collections.Generic.IList<OpenModel> open,
                                        out OpenModel found, string id = null)
        {
            found = null;
            var hasPath = !string.IsNullOrEmpty(path);
            if (!hasPath && string.IsNullOrEmpty(title)) return PinState.NoPin;

            var matches = 0;
            foreach (var one in open)
            {
                if (one == null) continue;
                var same = hasPath
                    ? one.Path.Length > 0
                      && string.Equals(one.Path, path, StringComparison.OrdinalIgnoreCase)
                    : string.Equals(one.Title, title, StringComparison.OrdinalIgnoreCase);
                if (!same || OtherModel(id, one.Id)) continue;
                matches++;
                if (HasAFileNow(path, id, one.Path, one.Id)) continue;
                found = one;
            }

            if (matches > 1)
            {
                found = null;
                return PinState.Ambiguous;
            }
            if (found == null) return PinState.NotOpen;
            return found.InFront ? PinState.InFront : PinState.Behind;
        }

        /// <summary>
        /// Are these the ids of two different models? Both must be known. An id
        /// only ever rules a model out: every copy of a project carries the same
        /// one, so it never says which of two open models was meant.
        /// </summary>
        internal static bool OtherModel(string wantedId, string id)
        {
            return !string.IsNullOrEmpty(wantedId) && !string.IsNullOrEmpty(id)
                && !string.Equals(wantedId, id, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The chat's model had NO FILE and this one has. It is that model saved
        /// since, which only the same id shows, or another one of its title: then
        /// it is not taken, and still counts as a second one of the name.
        /// </summary>
        internal static bool HasAFileNow(string wantedPath, string wantedId, string path, string id)
        {
            return wantedPath != null && wantedPath.Length == 0 && !string.IsNullOrEmpty(path)
                && (string.IsNullOrEmpty(wantedId)
                    || !string.Equals(wantedId, id, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Why an open model of that file or title was not taken.</summary>
        internal static string NotTaken(string title, bool otherModel)
        {
            return otherModel
                ? "The \"" + title + "\" that is open is another model than the one this chat works on"
                : "The \"" + title + "\" this chat works on had no file, and the one open now has. Heron "
                  + "cannot tell whether it is the same model, saved since";
        }

        /// <summary>
        /// The refusal for a pinned model that is open but not in front: names
        /// the pinned model and the one in front, and the two ways out.
        /// </summary>
        internal static string BehindSentence(string pinned, string front)
        {
            return "This chat is pinned to \"" + pinned + "\", and \"" + front + "\" is the model in "
                 + "front in Revit now. Revit can only take a picture of the model in front, and "
                 + "Heron will not look for the view in \"" + front + "\" instead of the one this chat "
                 + "works on (Constitution 12b). NOTHING was pictured. Bring \"" + pinned + "\" to the "
                 + "front in Revit and ask again - or, to work on \"" + front + "\", say 'use this "
                 + "model' first.";
        }

        /// <summary>
        /// The same refusal for Select by Category (row 5b-2389). A selection
        /// belongs to the window in front, and Heron never brings another window
        /// there by itself, so the modeller is told to.
        /// </summary>
        internal static string BehindSelection(string pinned, string front)
        {
            return Behind(pinned, front, "A selection shows only in the model in front",
                          "NOTHING was selected, and what was selected is as it was");
        }

        /// <summary>
        /// And for isolate, hide and reset, which act in the view on the screen
        /// (row 5b-2395). DONE is the word for what was not done.
        /// </summary>
        internal static string BehindView(string pinned, string front, string done)
        {
            return Behind(pinned, front, "This works in the view on the screen",
                          "NOTHING was " + done + ", and that view is as it was");
        }

        /// <summary>And for a move, which takes what is selected or shown in front.</summary>
        internal static string BehindMove(string pinned, string front)
        {
            return Behind(pinned, front, "A move takes what is selected or shown in the model in front",
                          "NOTHING was moved, and there is nothing to approve");
        }

        /// <summary>
        /// One sentence for the three: which model is where, WHY the window is
        /// needed, what was NOT done, and the two ways out.
        /// </summary>
        private static string Behind(string pinned, string front, string why, string notDone)
        {
            // TWO FILES OF ONE NAME: "bring Tower forward, Tower is in front" says
            // nothing, so the names give way to which file is meant.
            var twins = string.Equals(pinned, front, StringComparison.OrdinalIgnoreCase);
            return (twins
                    ? "This chat is pinned to one open file called \"" + pinned + "\", and another file of "
                      + "the same name is in front in Revit now"
                    : "This chat is pinned to \"" + pinned + "\", and \"" + front + "\" is the model in "
                      + "front in Revit now")
                 + ". " + why + ", and Heron does not switch windows by itself. " + notDone + ". Bring "
                 + (twins ? "the other \"" + pinned + "\"" : "\"" + pinned + "\"")
                 + " to the front in Revit and ask again - or, to work on the one in front, say 'use "
                 + "this model' first.";
        }

        /// <summary>
        /// Refusal's codes in the words of the Activity pane's Select and Zoom (row
        /// 5b-2397), which show the elements of a change made earlier. The modeller
        /// reads them beside the button, with no chat to say 'use this model' to.
        /// PATH is the file the change was made in, "" when the model had none,
        /// null when its record does not say.
        /// </summary>
        internal static string ForAChange(string code, string title, string path, string front)
        {
            const string nothing = " Nothing was selected.";
            if (string.IsNullOrEmpty(title))
                return "This change's record does not say which model it was made in." + nothing;

            var made = "This change was made in \"" + title + "\"";
            if (code == "document_not_in_front")
            {
                var twins = string.Equals(title, front, StringComparison.OrdinalIgnoreCase);
                return made + (twins ? ", and another file of the same name is in front."
                                     : ", and the model in front is \"" + front + "\".")
                     + nothing + " Bring " + (twins ? "the other " : "") + "\"" + title + "\" to the front.";
            }
            if (code == "ambiguous_document")
            {
                return made + ". More than one open model is called that, and "
                     + (path == null ? "its record does not say which file it was."
                                     : "it had no file then to tell them apart by.") + nothing;
            }
            if (!string.IsNullOrEmpty(path))
            {
                return "This change was made in the file \"" + path + "\", and that file is not open."
                     + nothing + " If the model was saved under another name or place since, Heron does not "
                     + "guess which one it is now.";
            }
            return path != null && string.Equals(title, front, StringComparison.OrdinalIgnoreCase)
                ? made + " when it had no file, and the \"" + front + "\" in front has one, so it may be "
                  + "another model." + nothing
                : made + ", which is not open in Revit now." + nothing;
        }

        /// <summary>
        /// Why a request that names its model cannot be answered from it, as the
        /// refusal's CODE and MESSAGE - or null when it can, or names none.
        ///
        /// ONE COPY, for the picture, Select by Category, every list reader (row
        /// 5b-2389), isolate, hide, reset and a move (row 5b-2395). BEHIND is what
        /// the caller says when the model is open and another is in front: all but
        /// a list need the window, so they pass their sentence; a list needs only
        /// the model, so it passes null and is let through. NOTHING is the word
        /// for what was not done - "read", "selected", "pictured". FOUND is the model named, FRONT the
        /// title of the one in front.
        /// </summary>
        internal static string Refusal(string title, string path,
                                       System.Collections.Generic.IList<OpenModel> open, string front,
                                       string nothing, Func<string, string, string> behind,
                                       out OpenModel found, out string message, string id = null)
        {
            message = null;
            switch (Pinned(title, path, open, out found, id))
            {
                case PinState.Behind:
                    if (behind == null) return null;
                    message = behind(found.Title, front);
                    return "document_not_in_front";
                case PinState.NotOpen:
                    var titles = new List<string>();
                    string notTaken = null;
                    foreach (var one in open)
                    {
                        if (one == null) continue;
                        titles.Add(one.Title);
                        if (string.Equals(string.IsNullOrEmpty(path) ? one.Title : one.Path,
                                          string.IsNullOrEmpty(path) ? title : path,
                                          StringComparison.OrdinalIgnoreCase))
                            notTaken = NotTaken(one.Title, OtherModel(id, one.Id));
                    }
                    message = (notTaken
                               ?? (string.IsNullOrEmpty(path)
                                   ? "No open model called \"" + title + "\""
                                   : "No open model saved at \"" + path + "\""))
                        + ". Open: "
                        + (titles.Count == 0 ? "(none)" : string.Join(", ", titles.ToArray()))
                        + ". NOTHING was " + nothing + ". Say 'use this model' to move this chat onto "
                        + "the one in front.";
                    return "no_such_document";
                case PinState.Ambiguous:
                    message = "More than one open model is called \"" + title + "\", so naming it "
                        + "cannot say which was meant. NOTHING was " + nothing + ". Save them so their "
                        + "file paths tell them apart.";
                    return "ambiguous_document";
                default:
                    return null;
            }
        }

        /// <summary>
        /// The eight bytes every PNG starts with, then the IHDR chunk, whose
        /// first two fields are the width and the height, four bytes each,
        /// most significant first (the PNG specification, section 11.2.2).
        /// </summary>
        private static readonly byte[] Signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        /// <summary>
        /// The picture's width and height in pixels, read from its PNG header -
        /// or false, both 0, when the bytes are not a PNG whose header can be
        /// read. Never throws: a picture whose size cannot be read is sent as
        /// it came, never refused for it.
        /// </summary>
        internal static bool Size(byte[] png, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (png == null || png.Length < 24) return false;
            for (var i = 0; i < Signature.Length; i++)
            {
                if (png[i] != Signature[i]) return false;
            }
            if (png[12] != (byte)'I' || png[13] != (byte)'H' || png[14] != (byte)'D' || png[15] != (byte)'R')
                return false;

            var w = BigEndian(png, 16);
            var h = BigEndian(png, 20);
            // The specification allows 1 to 2^31 - 1. Anything else is not a
            // header, and is not believed.
            if (w <= 0 || h <= 0 || w > int.MaxValue || h > int.MaxValue) return false;
            width = (int)w;
            height = (int)h;
            return true;
        }

        /// <summary>
        /// Whether a picture asked for at WIDTH and come back WIDE x HIGH must
        /// be taken again fitted on its height: true only when it is taller
        /// than the width asked. A picture whose size could not be read (0) is
        /// never taken again - there is nothing to judge it by.
        /// </summary>
        internal static bool TooTall(int asked, int wide, int high)
        {
            return asked > 0 && wide > 0 && high > asked;
        }

        /// <summary>
        /// Whether an element's extent, LOW to HIGH, passes any face of the
        /// section box BOXLOW to BOXHIGH by more than TOLERANCE - the same
        /// units on both sides (Revit's feet). Each is three numbers, x, y, z.
        /// An extent not given, or not three numbers, never reaches out: the
        /// element is left as it was.
        /// </summary>
        internal static bool ReachesOut(double[] boxLow, double[] boxHigh,
                                        double[] low, double[] high, double tolerance)
        {
            if (!Three(boxLow) || !Three(boxHigh) || !Three(low) || !Three(high)) return false;
            for (var axis = 0; axis < 3; axis++)
            {
                if (low[axis] < boxLow[axis] - tolerance) return true;
                if (high[axis] > boxHigh[axis] + tolerance) return true;
            }
            return false;
        }

        // ------------------------------------------------- row 5b-2610

        /// <summary>
        /// Which of IDS a hide took out of a view, from the ids the view listed
        /// BEFORE it and lists NOW. STILL: listed now. GONE: listed before, and
        /// not now. UNLISTED: never listed, so its absence says nothing - the box
        /// may have left it out, and a symbol may be drawn past the box.
        ///
        /// WHY. In a family on Revit 2024 the hide threw nothing and hid nothing,
        /// and the reply named three elements as hidden that were in the picture.
        /// A call that came back is not a thing done.
        /// </summary>
        internal static void Judge(IEnumerable<string> ids, ICollection<string> before,
                                   ICollection<string> now, out List<string> gone,
                                   out List<string> still, out List<string> unlisted)
        {
            gone = new List<string>();
            still = new List<string>();
            unlisted = new List<string>();
            foreach (var id in ids)
                (now.Contains(id) ? still : before.Contains(id) ? gone : unlisted).Add(id);
        }

        /// <summary>
        /// What a family's elements picture says of what was not asked for:
        /// REACHING, by id the words for each that reached out of the box, and
        /// CONNECTORS, ids. The answer is the words of those truly gone, or null;
        /// everything else goes into NOTES as whole sentences.
        /// </summary>
        internal static string Settled(IDictionary<string, string> reaching, IList<string> connectors,
                                       ICollection<string> before, ICollection<string> now,
                                       List<string> notes)
        {
            List<string> gone, still, unlisted, notDrawn, drawn, unknown;
            Judge(reaching.Keys, before, now, out gone, out still, out unlisted);
            Judge(connectors, before, now, out notDrawn, out drawn, out unknown);

            var left = new List<string>();
            foreach (var id in still) left.Add(reaching[id]);
            foreach (var id in unlisted) left.Add(reaching[id]);
            foreach (var id in drawn) left.Add(id + " (connector)");
            if (left.Count > 0)
                notes.Add("Not asked for and still drawn, as Revit would not hide them, so the picture "
                          + "may show more than was asked for: " + string.Join("; ", left.ToArray()) + ".");
            notes.AddRange(ConnectorWords(notDrawn, unknown));

            if (gone.Count == 0) return null;
            var named = new List<string>();
            foreach (var id in gone) named.Add(reaching[id]);
            return string.Join("; ", named.ToArray());
        }

        /// <summary>
        /// The sentences for a family's connectors that were hidden, and for the
        /// ones Revit listed neither before the hide nor after it.
        /// </summary>
        internal static List<string> ConnectorWords(List<string> notDrawn, List<string> unlisted)
        {
            var said = new List<string>();
            if (notDrawn.Count > 0)
                said.Add("Connectors not asked for are not drawn: " + Some(notDrawn) + ".");
            if (unlisted.Count > 0)
                said.Add("Revit does not list these connectors in the view, so Heron cannot tell whether "
                         + "one is still drawn: " + Some(unlisted) + ".");
            return said;
        }

        /// <summary>Up to twelve of IDS, and how many more there are.</summary>
        private static string Some(List<string> ids)
        {
            return ids.Count <= 12
                ? string.Join(", ", ids.ToArray())
                : string.Join(", ", ids.GetRange(0, 12).ToArray()) + " and " + (ids.Count - 12) + " more";
        }

        /// <summary>
        /// The space left round a frame LONGESTMM long, in mm: a tenth of it,
        /// and never less than one foot in a project or 10 mm in a family.
        ///
        /// A FAMILY'S PARTS ARE SMALL (issue #2208). With a foot on every side
        /// round a 100 mm bracket, the frame was 710 mm and held the whole of a
        /// small family - each other part wholly inside, so nothing reached out
        /// and nothing was hidden, and the picture was the family and not the
        /// parts asked for. A project's margin is as it was.
        /// </summary>
        internal static double MarginMm(double longestMm, bool family)
        {
            var least = family ? 10.0 : 304.8;
            return Math.Max(least, 0.10 * longestMm);
        }

        /// <summary>What a region round a tag with no box of its own is taken round - row 5b-2428.</summary>
        internal static string TagWords(string tag, IList<string> hosts)
        {
            return "Revit gives no size for the tag " + tag + ", so the picture is round its head"
                 + (hosts == null || hosts.Count == 0
                        ? ", and not round what it tags: Revit names nothing in this model with a size"
                        : " and round what it tags, " + Some(new List<string>(hosts)))
                 + ".";
        }

        // ------------------------------------------ issues #2169 and #2209

        /// <summary>Where a line lies against a crop.</summary>
        internal enum Reach { Unknown, Inside, Crosses, Outside }

        /// <summary>
        /// The same of a box, for what is no single straight line: a dimension,
        /// a mark, an arc grid. Its corners may reach where the thing itself does
        /// not, so Crosses is only "reaches past the edge" here.
        /// </summary>
        internal static Reach BoxReach(double[] low, double[] high, double[] boxLow, double[] boxHigh,
                                       double tolerance)
        {
            var inside = true;
            for (var axis = 0; axis < 2; axis++)
            {
                if (boxHigh[axis] < low[axis] || boxLow[axis] > high[axis]) return Reach.Outside;
                if (boxLow[axis] < low[axis] - tolerance || boxHigh[axis] > high[axis] + tolerance) inside = false;
            }
            return inside ? Reach.Inside : Reach.Crosses;
        }

        /// <summary>
        /// Where the line A to B lies against the crop LOW to HIGH, x and y of
        /// each in the crop's own axes, and - for one that crosses - the part of
        /// it inside, FROM and TO as shares of its length. One within TOLERANCE
        /// of the crop is inside: a rounding is not reaching out.
        /// </summary>
        internal static Reach Clip(double[] low, double[] high, double[] a, double[] b,
                                   double tolerance, out double from, out double to)
        {
            from = 0;
            to = 1;
            var inside = true;
            for (var axis = 0; axis < 2; axis++)
                foreach (var end in new[] { a[axis], b[axis] })
                    if (end < low[axis] - tolerance || end > high[axis] + tolerance) inside = false;
            if (inside) return Reach.Inside;

            for (var axis = 0; axis < 2; axis++)
            {
                var run = b[axis] - a[axis];
                if (run == 0)
                {
                    if (a[axis] < low[axis] || a[axis] > high[axis]) return Reach.Outside;
                    continue;
                }
                var enters = (low[axis] - a[axis]) / run;
                var leaves = (high[axis] - a[axis]) / run;
                from = Math.Max(from, Math.Min(enters, leaves));
                to = Math.Min(to, Math.Max(enters, leaves));
            }
            return from < to ? Reach.Crosses : Reach.Outside;
        }

        /// <summary>
        /// Whether PNG has the shape of a crop CROPWIDE by CROPHIGH, within a
        /// twentieth or two pixels. A picture stretched by a grid line beside a
        /// small region is out by far more. One whose size cannot be read is
        /// taken as it is: there is nothing to judge it by.
        /// </summary>
        internal static bool SameShape(byte[] png, double cropWide, double cropHigh)
        {
            int wide, high;
            if (!Size(png, out wide, out high) || !(cropWide > 0) || !(cropHigh > 0)) return true;
            var due = wide * cropHigh / cropWide;
            return Math.Abs(high - due) <= Math.Max(2.0, 0.05 * due);
        }

        /// <summary>
        /// "Grids 3, 4 and B; Dimensions (2)": each category with the names
        /// given, or with how many where none is. In order of the category, and
        /// no more than twelve names of one, the rest counted.
        /// </summary>
        internal static string Counted(IDictionary<string, List<string>> tally)
        {
            var categories = new List<string>(tally.Keys);
            categories.Sort(StringComparer.Ordinal);
            var said = new List<string>();
            foreach (var category in categories)
            {
                var names = new List<string>();
                foreach (var name in tally[category])
                    if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
                if (names.Count == 0)
                {
                    said.Add(category + " (" + tally[category].Count + ")");
                    continue;
                }
                if (names.Count > 12)
                {
                    var more = names.Count - 12;
                    names.RemoveRange(12, more);
                    names.Add(more + " more");
                }
                var last = names[names.Count - 1];
                names.RemoveAt(names.Count - 1);
                said.Add(category + " " + (names.Count == 0 ? last
                                           : string.Join(", ", names.ToArray()) + " and " + last));
            }
            return string.Join("; ", said.ToArray());
        }

        // ------------------------------------------------- row 5b-2099

        /// <summary>
        /// The scales a temporary family view may be given, finest first - the
        /// common ones on a drawing, so the answer names a scale a modeller
        /// recognises.
        /// </summary>
        private static readonly int[] Scales = { 1, 2, 5, 10, 20, 25, 50, 100, 200, 250, 500, 1000, 2000, 5000 };

        /// <summary>
        /// The paper length, in mm, the frame's longest side is drawn at or
        /// under - about an A4 page's width.
        /// </summary>
        internal const double PaperMm = 250;

        /// <summary>
        /// The scale - 5 for 1:5 - that draws a frame LONGESTMM long (in the
        /// model, mm) at PaperMm or under on paper: the finest of Scales that
        /// does. 0, and the view's own scale is kept, for a length not given
        /// or past what 1:5000 draws.
        ///
        /// WHY (row 5b-2099, Revit 2020, 2026-11-29). Every picture of two
        /// small mechanical families came back with each edge a very thick
        /// outline, so bolts, fins and fan blades vanished under it. A line's
        /// weight is a PAPER thickness at the view's scale. A 780 mm pump in a
        /// temporary view at a building scale is a few mm on paper, so the
        /// picture, fitted to its width in pixels, blows that thickness up
        /// with it. Drawn at a scale fitted to its frame, the same pen is a
        /// small share of the picture. That this is the cause is not proved
        /// here - NEEDS-CHECKING Group RQ is the run that says so.
        /// </summary>
        internal static int FitScale(double longestMm)
        {
            if (double.IsNaN(longestMm) || double.IsInfinity(longestMm) || longestMm <= 0) return 0;
            foreach (var scale in Scales)
            {
                if (longestMm / scale <= PaperMm) return scale;
            }
            return 0;
        }

        /// <summary>
        /// The side words a temporary 3D view may look from, squashed (no
        /// case, spaces, hyphens or underscores), and the one each means.
        /// The family's own faces, as the family template's views name them:
        /// Front looks from -Y, Back from +Y, Left from -X, Right from +X -
        /// left and right as you stand at the front and face it.
        /// </summary>
        private static readonly string[,] SideWords =
        {
            { "front", "front" }, { "back", "back" }, { "rear", "back" },
            { "left", "left" }, { "right", "right" },
            { "frontleft", "front-left" }, { "frontright", "front-right" },
            { "backleft", "back-left" }, { "rearleft", "back-left" },
            { "backright", "back-right" }, { "rearright", "back-right" },
        };

        /// <summary>
        /// The side TEXT names, written the one way - "front-left" for "Front
        /// Left" - or "" for no text (Revit's own isometric is kept), or null
        /// for a word that is not a side.
        /// </summary>
        internal static string SideKey(string text)
        {
            if (text == null) return "";
            var squashed = new System.Text.StringBuilder();
            foreach (var c in text.Trim().ToLowerInvariant())
            {
                if (c == ' ' || c == '-' || c == '_') continue;
                squashed.Append(c);
            }
            if (squashed.Length == 0) return "";
            var key = squashed.ToString();
            for (var i = 0; i < SideWords.GetLength(0); i++)
            {
                if (SideWords[i, 0] == key) return SideWords[i, 1];
            }
            return null;
        }

        /// <summary>
        /// How far the eye rises for each unit it stands back in plan:
        /// 1/sqrt(2), so a corner is Revit's own isometric angle - (1, 1, 1) -
        /// and a straight side looks down at the same angle.
        /// </summary>
        private const double Rise = 0.70710678118654752;

        /// <summary>
        /// For a side as SideKey writes it: TOEYE, the unit direction from the
        /// model to the eye - out of that side and up - and UP, the unit
        /// direction that is up in the picture, square to TOEYE and pointing
        /// skywards. False, both null, for anything else. Three numbers each,
        /// x, y, z, in the family's own axes.
        /// </summary>
        internal static bool SideView(string side, out double[] toEye, out double[] up)
        {
            toEye = null;
            up = null;
            double x, y;
            switch (side)
            {
                case "front":       x = 0;  y = -1; break;
                case "back":        x = 0;  y = 1;  break;
                case "left":        x = -1; y = 0;  break;
                case "right":       x = 1;  y = 0;  break;
                case "front-left":  x = -1; y = -1; break;
                case "front-right": x = 1;  y = -1; break;
                case "back-left":   x = -1; y = 1;  break;
                case "back-right":  x = 1;  y = 1;  break;
                default: return false;
            }

            var plan = Math.Sqrt(x * x + y * y);
            var eye = Unit(new[] { x / plan, y / plan, Rise });

            // Forward is the eye's look, -eye. Right in the picture is forward
            // x Z, which lies flat; up is right x forward.
            var f = new[] { -eye[0], -eye[1], -eye[2] };
            var right = Unit(new[] { f[1], -f[0], 0.0 });
            var upward = Unit(new[]
            {
                right[1] * f[2] - right[2] * f[1],
                right[2] * f[0] - right[0] * f[2],
                right[0] * f[1] - right[1] * f[0],
            });

            toEye = eye;
            up = upward;
            return true;
        }

        private static double[] Unit(double[] v)
        {
            var length = Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]);
            return new[] { v[0] / length, v[1] / length, v[2] / length };
        }

        private static bool Three(double[] point)
        {
            if (point == null || point.Length != 3) return false;
            foreach (var value in point)
            {
                if (double.IsNaN(value) || double.IsInfinity(value)) return false;
            }
            return true;
        }

        private static long BigEndian(byte[] bytes, int at)
        {
            return ((long)bytes[at] << 24) | ((long)bytes[at + 1] << 16)
                 | ((long)bytes[at + 2] << 8) | bytes[at + 3];
        }
    }
}
