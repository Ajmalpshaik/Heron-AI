// Heron-Agent:  HERON-REVIT-VIE-013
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
    /// What was done in a region's temporary copy so its picture keeps to the
    /// region, and what the reply says of it (issues #2169 and #2209).
    ///
    /// NO REVIT TYPE IS NAMED HERE, so tests/Heron.Picture.TestHost builds this
    /// file from source and runs it. RevitCapture fills it in.
    ///
    /// THE WORDS BELONG TO THE PICTURE THAT IS SENT. A second go at a stretched
    /// picture changes the copy first and pictures it after, and the picture can
    /// fail: what the second go did waits in Later until SecondIsSent.
    /// </summary>
    internal class HeronRegionNotes
    {
        /// <summary>By category: names of grids and levels, a null for anything else.</summary>
        internal sealed class Tally : Dictionary<string, List<string>>
        {
            internal Tally() : base(StringComparer.Ordinal) { }

            internal void Put(string category, string name)
            {
                List<string> names;
                if (!TryGetValue(category, out names)) this[category] = names = new List<string>();
                names.Add(name);
            }

            internal void MoveTo(Tally other, string category)
            {
                List<string> names;
                if (!TryGetValue(category, out names)) return;
                foreach (var name in names) other.Put(category, name);
                Remove(category);
            }
        }

        /// <summary>Wholly inside the region, and drawn as they are.</summary>
        internal readonly Tally Inside = new Tally();
        internal readonly Tally Shortened = new Tally();
        internal readonly Tally NoBubble = new Tally();
        internal readonly Tally BubbleStays = new Tally();
        internal readonly Tally Crossing = new Tally();
        internal readonly Tally Hidden = new Tally();
        internal readonly Tally Together = new Tally();
        internal readonly Tally Still = new Tally();
        internal readonly Tally NoBox = new Tally();

        /// <summary>What went wrong, as whole sentences.</summary>
        internal readonly List<string> Said = new List<string>();

        /// <summary>
        /// What else is told of a picture that is as it should be, as whole
        /// sentences: a family's connectors (row 5b-2610). Nothing against its places.
        /// </summary>
        internal readonly List<string> Also = new List<string>();

        internal bool Linked;
        internal bool LinkedHidden;
        internal bool Stretched;

        /// <summary>Why the second go gave no picture, or null.</summary>
        internal string SecondFailed;

        private readonly bool _shared;

        internal HeronRegionNotes(bool? workshared) { _shared = !MayWriteDatums(workshared); }

        /// <summary>
        /// Whether a grid, a level or a reference plane may be written to for a
        /// picture. NOT ONE OF A WORKSHARED MODEL, and not when Revit would not
        /// say: a datum is the model's own, not the copy's, and an edit of it may
        /// borrow it from the central model at once. A rollback gives no borrow
        /// back, so colleagues would be kept out by a picture that says it
        /// changed nothing. Not known either way until a PC has looked.
        /// </summary>
        internal static bool MayWriteDatums(bool? workshared) { return workshared == false; }

        internal bool DatumsMayBeWritten { get { return !_shared; } }

        // ---------------------------------------------------- the second go

        private List<string> _laterCategories;
        private Tally _laterNoBubble;
        private Tally _laterStays;

        /// <summary>
        /// What the second go did to the copy: whole CATEGORIES hidden with a
        /// link's, and the bubbles of what lies inside. Said only once a picture
        /// of it is the one sent.
        /// </summary>
        internal void Later(List<string> categories, Tally noBubble, Tally stays)
        {
            _laterCategories = categories;
            _laterNoBubble = noBubble;
            _laterStays = stays;
        }

        /// <summary>A picture taken after the second go is the one sent.</summary>
        internal void SecondIsSent()
        {
            if (_laterCategories == null) return;
            SecondFailed = null;
            foreach (var category in new List<string>(_laterNoBubble.Keys)) _laterNoBubble.MoveTo(NoBubble, category);
            foreach (var category in new List<string>(_laterStays.Keys)) _laterStays.MoveTo(BubbleStays, category);
            foreach (var category in _laterCategories)
            {
                LinkedHidden = true;
                Inside.MoveTo(Together, category);
                Shortened.MoveTo(Together, category);
                Still.MoveTo(Together, category);
                NoBox.Remove(category);
                NoBubble.Remove(category);
                BubbleStays.Remove(category);
            }
            _laterCategories = null;
        }

        // -------------------------------------------------------- the words

        internal List<string> Sentences()
        {
            var said = new List<string>(Said);
            if (SecondFailed != null)
                said.Add("Heron could not try again to keep the picture to the region (" + SecondFailed + ").");
            if (Shortened.Count > 0)
                said.Add("Drawn only as far as the region's edges: " + HeronPicture.Counted(Shortened) + ".");
            if (NoBubble.Count > 0)
                said.Add("Drawn without a bubble: " + HeronPicture.Counted(NoBubble) + ".");
            if (BubbleStays.Count > 0)
                said.Add("Still with a bubble, as Revit would not hide it: "
                         + HeronPicture.Counted(BubbleStays) + ".");
            if (Crossing.Count > 0)
            {
                said.Add("Crossing this region and not drawn: " + HeronPicture.Counted(Crossing) + ".");
                if (_shared)
                    said.Add("This is a shared model: drawing a grid or level shorter might borrow it from "
                             + "the central model, so Heron leaves it out of the temporary copy instead.");
            }
            if (Together.Count > 0)
                said.Add("In this region and not drawn: " + HeronPicture.Counted(Together)
                         + ". A linked model may draw its own past the region, and Revit hides "
                         + "both together.");
            else if (LinkedHidden)
                said.Add("A linked model's grids and levels are not drawn: they may run past the "
                         + "region's edges.");
            if (Hidden.Count > 0)
                said.Add("Not drawn, as they reach past the region's edges: "
                         + HeronPicture.Counted(Hidden) + ".");
            if (Still.Count > 0)
                said.Add("Still drawn past the region's edges, as Revit would not hide them: "
                         + HeronPicture.Counted(Still) + ".");
            said.AddRange(Also);
            if (Stretched)
                said.Add("The picture is not the region's shape, so something is still drawn past "
                         + "the region's edges"
                         + (NoBox.Count > 0 ? " - it may be one of these, which Revit gives no "
                                              + "size for: " + HeronPicture.Counted(NoBox) : "")
                         + (_shared && Inside.Count > 0 ? " - or it is a bubble, which Heron does not hide in "
                                                          + "a shared model" : "")
                         + (Linked ? " - or a linked model may draw it" : "") + ".");
            return said;
        }

        /// <summary>
        /// Why a place read off this picture may be wrong although the picture
        /// has the region's shape, or null when nothing is known against it.
        /// WHAT REACHES OUT BY THE SAME SHARE BOTH WAYS keeps the shape and moves
        /// every place, and the shape cannot show it.
        /// </summary>
        internal string PlacesUnsure()
        {
            var why = new List<string>();
            if (Linked) why.Add("a linked model is drawn, and Heron cannot see whether its grids or notes "
                                + "run past the region");
            if (NoBox.Count > 0) why.Add("Revit gives no size for " + HeronPicture.Counted(NoBox));
            if (Still.Count > 0) why.Add("past its edges are still drawn " + HeronPicture.Counted(Still));
            if (BubbleStays.Count > 0) why.Add("a bubble is still drawn on " + HeronPicture.Counted(BubbleStays));
            if (Said.Count > 0) why.Add("not all that passes its edges could be taken away");
            return why.Count == 0 ? null : string.Join("; ", why.ToArray());
        }
    }
}
