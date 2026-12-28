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
    /// How much of a picture is drawn, and what is done about a 3D view's picture
    /// that is nearly all white - FRAGMENT-ISSUES row 5b-3110.
    ///
    /// NO REVIT TYPE IS NAMED HERE, so tests/Heron.Picture.TestHost builds this
    /// file from source and runs it. HeronPictureCut reads a picture's rows into
    /// it and cuts; RevitCapture takes the pictures.
    ///
    /// WHY (seen on Revit 2024, 2026-12-28, four views). Revit fits an exported
    /// picture to all that is drawn, and a SCOPE BOX is drawn past the section
    /// box: with Scope Boxes switched off in one of those views, and nothing else
    /// then, its building went from ten pixels to the whole picture. Whether a
    /// level's or a grid's line does it alone was not tried. A 9 m building came
    /// back a speck in one corner of 1280 x 758; a camera's window came back
    /// 405 x 330 px in the corner of 1002 x 1280. The chat is told to LOOK at
    /// such pictures, and there was nothing to see.
    ///
    /// NOT DRAWN MEANS NEARLY WHITE, or see-through. A view with a sky, a colour
    /// or a gradient behind it has no blank part, so nothing of it is ever cut.
    /// </summary>
    internal sealed class HeronDrawnPart
    {
        /// <summary>Each of red, green and blue at or over this is paper.</summary>
        private const byte Paper = 250;

        /// <summary>The picture is judged in this many parts each way.</summary>
        private const int Parts = 32;

        /// <summary>Below this share of the parts holding anything, it is mostly empty.</summary>
        private const double LeastShare = 0.05;

        /// <summary>
        /// The most pixels asked of Revit on the longest side, so a small window
        /// can be cut out of a big picture without the picture itself being too
        /// much for a PC that has a model open: 4000 x 4000 is 64 MB unpacked.
        /// </summary>
        internal const int Most = 4000;

        internal readonly int Wide;
        internal readonly int High;

        private readonly bool[] _drawn = new bool[Parts * Parts];
        private int _row;
        private int _left = int.MaxValue;
        private int _right = -1;
        private int _top = int.MaxValue;
        private int _bottom = -1;

        internal HeronDrawnPart(int wide, int high)
        {
            Wide = wide;
            High = high;
        }

        /// <summary>
        /// The next row, from the top: four bytes a pixel - blue, green, red and
        /// how solid it is - from AT in PIXELS.
        /// </summary>
        internal void Row(byte[] pixels, int at)
        {
            var part = Math.Min(Parts - 1, (int)((long)_row * Parts / High)) * Parts;
            for (var x = 0; x < Wide; x++, at += 4)
            {
                if (pixels[at + 3] == 0) continue;
                if (pixels[at] >= Paper && pixels[at + 1] >= Paper && pixels[at + 2] >= Paper) continue;
                if (x < _left) _left = x;
                if (x > _right) _right = x;
                if (_row < _top) _top = _row;
                _bottom = _row;
                _drawn[part + (int)((long)x * Parts / Wide)] = true;
            }
            _row++;
        }

        /// <summary>The share of the picture's parts that hold anything, 0 to 1.</summary>
        internal double Share
        {
            get
            {
                var held = 0;
                foreach (var one in _drawn) if (one) held++;
                return (double)held / _drawn.Length;
            }
        }

        /// <summary>
        /// Two lines in one corner and a speck in the other, say. A picture whose
        /// building fills it holds something in far more of its parts, and one of
        /// a long thin thing - a pipe, a rail - may not: so this only ever sends
        /// Heron to look for what reaches out, and never by itself cuts anything.
        /// </summary>
        internal bool MostlyEmpty { get { return Share < LeastShare; } }

        /// <summary>
        /// The part that is drawn with a little paper round it, as left, top,
        /// width and height in pixels; null when nothing is drawn, or when the
        /// drawn part is so nearly the whole that cutting would tell nothing.
        /// </summary>
        internal int[] Cut()
        {
            if (_right < 0) return null;
            var paper = Math.Max(4, Math.Max(_right - _left + 1, _bottom - _top + 1) / 50);
            var left = Math.Max(0, _left - paper);
            var top = Math.Max(0, _top - paper);
            var wide = Math.Min(Wide, _right + 1 + paper) - left;
            var high = Math.Min(High, _bottom + 1 + paper) - top;
            return (double)wide * high > 0.9 * Wide * High ? null : new[] { left, top, wide, high };
        }

        /// <summary>
        /// The longest side to ask of Revit so that what is drawn comes out about
        /// ASKED pixels long, never under ASKED and never over Most.
        /// </summary>
        internal static int Bigger(int asked, HeronDrawnPart first)
        {
            var cut = first == null ? null : first.Cut();
            if (cut == null) return asked;
            var due = (double)asked * Math.Max(first.Wide, first.High) / Math.Max(cut[2], cut[3]);
            return Math.Max(asked, (int)Math.Min(Most, Math.Ceiling(due)));
        }

        /// <summary>What a cut picture CUTWIDE x CUTHIGH is made smaller by, so its longest side is ASKED; 1 at most.</summary>
        internal static double Smaller(int asked, int cutWide, int cutHigh)
        {
            var longest = Math.Max(cutWide, cutHigh);
            return longest <= asked || asked <= 0 ? 1.0 : (double)asked / longest;
        }

        // -------------------------------------------------------- the words

        /// <summary>What was done for one 3D view's picture.</summary>
        internal sealed class Told
        {
            /// <summary>The view's crop is on; else its section box is.</summary>
            internal bool Crop;
            internal readonly HeronRegionNotes.Tally LeftOut = new HeronRegionNotes.Tally();
            internal readonly HeronRegionNotes.Tally Still = new HeronRegionNotes.Tally();
            /// <summary>Marks Revit gives no size for, so where they lie is not known.</summary>
            internal readonly HeronRegionNotes.Tally NoBox = new HeronRegionNotes.Tally();
            /// <summary>Whole categories, hidden because a linked model is drawn.</summary>
            internal readonly List<string> WithLink = new List<string>();
            /// <summary>Switched off whole, as Revit would not hide one of them by itself.</summary>
            internal readonly List<string> Whole = new List<string>();
            /// <summary>Why nothing could be left out, or null.</summary>
            internal string NoCopy;
            /// <summary>Why there is no second picture, or null.</summary>
            internal string NoSecond;
            internal bool Cut;
            /// <summary>The picture sent is still not the crop's shape, or still mostly empty.</summary>
            internal bool Wider;

            /// <summary>The picture sent holds all the view shows, whatever was tried.</summary>
            internal void NothingLeftOut()
            {
                LeftOut.Clear();
                WithLink.Clear();
                Whole.Clear();
            }

            /// <summary>
            /// Whether a mostly empty picture of a section box may be so because
            /// something is still drawn past it. When nothing is, it is only the
            /// picture of something long and thin.
            /// </summary>
            internal bool SomethingUnknown
            {
                get
                {
                    return Still.Count > 0 || NoBox.Count > 0 || WithLink.Count > 0
                        || NoCopy != null || NoSecond != null;
                }
            }
        }

        internal static List<string> Words(Told told)
        {
            var edge = told.Crop ? "crop" : "section box";
            var said = new List<string>();
            if (told.LeftOut.Count > 0)
                said.Add("Not drawn in this picture, as they reach past the view's " + edge
                         + " and make the building small in it: " + HeronPicture.Counted(told.LeftOut)
                         + ". The view itself is not changed.");
            if (told.Whole.Count > 0)
                said.Add("Revit would not hide those one by one, so none of the " + string.Join(" or ", told.Whole.ToArray())
                         + " is in this picture.");
            if (told.WithLink.Count > 0)
                said.Add("Not drawn in this picture at all: " + string.Join(" and ", told.WithLink.ToArray())
                         + ". A linked model's own may run past the view's " + edge
                         + ", and Revit hides both together.");
            if (told.Still.Count > 0)
                said.Add("Still drawn past the view's " + edge + ", as Revit would not hide them: "
                         + HeronPicture.Counted(told.Still) + ".");
            if (told.NoCopy != null)
                said.Add("Heron could not leave out what reaches past the view's " + edge + " ("
                         + told.NoCopy + ").");
            if (told.NoSecond != null)
                said.Add("Heron could not take the picture again (" + told.NoSecond + ").");
            if (told.Cut)
                said.Add("The picture is cut to what is drawn, as the rest of it was empty paper.");
            if (told.Wider)
                said.Add((told.Crop ? "The picture does not have the shape of the view's crop, so it may "
                                      + (told.Cut ? "still hold more than the crop, or less where the crop's own edge is empty"
                                                  : "hold more than the crop")
                                    : "The picture is still mostly empty, so something may be drawn past the view's "
                                      + "section box")
                         + (told.NoBox.Count > 0 ? " - it may be one of these, which Revit gives no size for: "
                                                   + HeronPicture.Counted(told.NoBox) : "")
                         + ", and the building can look small in it. Do not judge a size or a gap from it; "
                         + "picture the elements by their ids for a close look.");
            return said;
        }
    }
}
