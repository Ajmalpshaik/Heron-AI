// Heron-Agent:  none
// Heron-Step:   6
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Read what of a PNG is drawn, and cut a part out of one - row 5b-3110.
    /// The Windows half of HeronDrawnPart, which decides. No Revit type, and no
    /// file: bytes in, bytes out.
    ///
    /// IN STRIPS, never the whole picture unpacked at once: this runs inside the
    /// modeller's Revit, beside an open model.
    /// </summary>
    internal static class HeronPictureCut
    {
        private const int StripRows = 64;

        /// <summary>What of PNG is drawn. Throws on what is not a picture.</summary>
        internal static HeronDrawnPart Drawn(byte[] png)
        {
            var picture = Opened(png);
            int wide = picture.PixelWidth, high = picture.PixelHeight, stride = wide * 4;
            var drawn = new HeronDrawnPart(wide, high);
            var strip = new byte[stride * StripRows];
            for (var top = 0; top < high; top += StripRows)
            {
                var rows = Math.Min(StripRows, high - top);
                picture.CopyPixels(new Int32Rect(0, top, wide, rows), strip, stride, 0);
                for (var row = 0; row < rows; row++) drawn.Row(strip, row * stride);
            }
            return drawn;
        }

        /// <summary>
        /// PNG's part PART - left, top, width, height, or null for all of it -
        /// made smaller so its longest side is ASKED pixels at most. Never larger.
        /// </summary>
        internal static byte[] Cut(byte[] png, int[] part, int asked)
        {
            var picture = Opened(png);
            int wide = part == null ? picture.PixelWidth : part[2], high = part == null ? picture.PixelHeight : part[3];
            var by = HeronDrawnPart.Smaller(asked, wide, high);
            if (part == null && by >= 1.0) return png;

            var cut = part == null ? picture
                                   : new CroppedBitmap(picture, new Int32Rect(part[0], part[1], wide, high));
            if (by < 1.0) cut = new TransformedBitmap(cut, new ScaleTransform(by, by));

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(cut));
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        private static BitmapSource Opened(byte[] png)
        {
            var frame = new PngBitmapDecoder(new MemoryStream(png), BitmapCreateOptions.PreservePixelFormat,
                                             BitmapCacheOption.OnDemand).Frames[0];
            return new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        }
    }
}
