// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using Heron.Revit.Addin;

namespace Heron.Picture.TestHost
{
    /// <summary>
    /// The two rules a picture of a view keeps (FRAGMENT-ISSUES row 5b-1890),
    /// checked without Revit: a picture taller than the width asked is taken
    /// again fitted on its height, and in a family a model element that was
    /// not asked for and reaches out of the section box is hidden. Whether
    /// Revit then exports and hides as told is the PC's to prove, NEEDS-CHECKING
    /// Group PM.
    /// </summary>
    internal static class Program
    {
        private static int _checks;
        private static readonly List<string> Failures = new List<string>();

        private static void Check(bool condition, string what)
        {
            _checks++;
            Console.WriteLine((condition ? "  ok    " : "  FAIL  ") + what);
            if (!condition) Failures.Add(what);
        }

        /// <summary>
        /// The first 24 bytes of a PNG of WIDE x HIGH, and some bytes after -
        /// the signature, the IHDR chunk's length and type, then its width and
        /// height, most significant first (PNG specification 11.2.2).
        /// </summary>
        private static byte[] Png(long wide, long high)
        {
            var bytes = new List<byte> { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
                                         0x00, 0x00, 0x00, 0x0D, (byte)'I', (byte)'H', (byte)'D', (byte)'R' };
            foreach (var value in new[] { wide, high })
            {
                bytes.Add((byte)((value >> 24) & 0xFF));
                bytes.Add((byte)((value >> 16) & 0xFF));
                bytes.Add((byte)((value >> 8) & 0xFF));
                bytes.Add((byte)(value & 0xFF));
            }
            bytes.AddRange(new byte[] { 8, 6, 0, 0, 0 });
            return bytes.ToArray();
        }

        private static double Dot(double[] a, double[] b)
        {
            return a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
        }

        private static bool Near(double a, double b)
        {
            return Math.Abs(a - b) < 1e-9;
        }

        private static string Say(double[] v)
        {
            return "(" + v[0].ToString("0.###") + ", " + v[1].ToString("0.###") + ", " + v[2].ToString("0.###") + ")";
        }

        /// <summary>A white picture of WIDE x HIGH with each box - left, top, width, height - drawn grey.</summary>
        private static HeronDrawnPart Drawn(int wide, int high, params int[][] boxes)
        {
            var part = new HeronDrawnPart(wide, high);
            for (var y = 0; y < high; y++)
            {
                // Read from the middle of a longer strip, as the pictures are.
                var row = new byte[8 + wide * 4];
                for (var at = 8; at < row.Length; at++) row[at] = 255;
                foreach (var box in boxes)
                {
                    if (y < box[1] || y >= box[1] + box[3]) continue;
                    for (var x = box[0]; x < box[0] + box[2]; x++)
                        row[8 + x * 4] = row[9 + x * 4] = row[10 + x * 4] = 120;
                }
                part.Row(row, 8);
            }
            return part;
        }

        private static string Parts(int[] cut) { return cut == null ? "whole" : string.Join(",", cut); }

        /// <summary>How much of a 3D view's picture is drawn, and what is told of it - row 5b-3110.</summary>
        private static void WhatIsDrawn()
        {
            // The two pictures seen on Revit 2024: level lines and a speck, and
            // a camera's window in the corner.
            var speck = Drawn(1280, 758, new[] { 4, 16, 58, 2 }, new[] { 4, 20, 58, 2 }, new[] { 1257, 738, 10, 10 });
            Check(speck.MostlyEmpty, "two lines in one corner and a ten pixel building in the other are mostly empty");
            Check(speck.Cut() == null && HeronDrawnPart.Bigger(1280, speck) == 1280,
                  "and nothing can be cut there, as the two lie in opposite corners: what reaches out must go first");
            var window = Drawn(1002, 1280, new[] { 577, 950, 405, 330 });
            Check(Parts(window.Cut()) == "569,942,421,338", "a camera's window is cut out with a little paper round it ("
                  + Parts(window.Cut()) + ")");
            Check(HeronDrawnPart.Bigger(1280, window) == 3892 && 421 * 3892 / 1280 >= 1280,
                  "and is asked for so much larger that the cut comes out as wide as was asked");
            Check(HeronDrawnPart.Bigger(2400, window) == HeronDrawnPart.Most
                  && HeronDrawnPart.Bigger(1280, Drawn(1280, 1280, new[] { 0, 0, 20, 20 })) == HeronDrawnPart.Most,
                  "but never past the most asked of Revit");

            var good = Drawn(1280, 900, new[] { 100, 100, 1080, 700 });
            Check(!good.MostlyEmpty, "a building that fills its picture is not mostly empty");
            Check(!Drawn(1280, 960, new[] { 400, 300, 480, 360 }).MostlyEmpty,
                  "nor one that takes a third of it each way");
            var full = Drawn(1280, 900, new[] { 0, 0, 1280, 900 });
            Check(full.Cut() == null && full.Share == 1.0, "a view with a sky behind it has no paper to cut");
            var blank = Drawn(640, 480);
            Check(blank.Cut() == null && blank.MostlyEmpty && HeronDrawnPart.Bigger(1280, blank) == 1280,
                  "a picture with nothing in it is not cut, and asked for no larger");
            Check(HeronDrawnPart.Bigger(1280, null) == 1280, "nor one that was not read");
            Check(Parts(Drawn(200, 200, new[] { 0, 190, 10, 10 }).Cut()) == "0,186,14,14",
                  "a cut stops at the picture's own edge");
            Check(Drawn(7, 5, new[] { 6, 4, 1, 1 }).Share > 0, "a picture smaller than the parts it is judged in is read whole");
            Check(Near(HeronDrawnPart.Smaller(1280, 1300, 2560), 0.5) && Near(HeronDrawnPart.Smaller(1280, 600, 400), 1.0),
                  "a cut longer than was asked is made smaller, and one shorter is never blown up");

            var told = new HeronDrawnPart.Told();
            Check(HeronDrawnPart.Words(told).Count == 0, "nothing done, nothing said");
            Check(!told.SomethingUnknown, "a long thin thing alone in its section box is no reason to doubt the picture");
            told.LeftOut.Put("Levels", "Level 1");
            told.LeftOut.Put("Levels", "Level 2");
            var words = string.Join(" ", HeronDrawnPart.Words(told));
            Check(words.Contains("section box") && words.Contains("Levels Level 1 and Level 2") && !words.Contains("crop"),
                  "a level left out is named, against the section box: " + words);
            var boxes = new HeronDrawnPart.Told();
            boxes.LeftOut.Put("Scope Boxes", "Tower A");
            boxes.LeftOut.Put("Scope Boxes", "Tower B");
            words = string.Join(" ", HeronDrawnPart.Words(boxes));
            Check(words.Contains("Scope Boxes Tower A and Tower B") && words.Contains("The view itself is not changed"),
                  "scope boxes, what stretched the pictures seen, are told by name: " + words);
            boxes.Whole.Add("Scope Boxes");
            Check(string.Join(" ", HeronDrawnPart.Words(boxes)).Contains("so none of the Scope Boxes is in this picture"),
                  "and when all of them had to go, that is said");
            boxes.NothingLeftOut();
            Check(HeronDrawnPart.Words(boxes).Count == 0, "a picture sent with everything in it says nothing was left out");
            told.NoBox.Put("Text Notes", null);
            told.Wider = true;
            words = string.Join(" ", HeronDrawnPart.Words(told));
            Check(told.SomethingUnknown && words.Contains("still mostly empty") && words.Contains("Text Notes (1)"),
                  "and a picture that still holds more says so, with what may be to blame");

            var camera = new HeronDrawnPart.Told { Crop = true, Cut = true, Wider = true, NoCopy = "Revit cannot copy the view" };
            words = string.Join(" ", HeronDrawnPart.Words(camera));
            Check(words.Contains("may still hold more than the crop, or less") && words.Contains("cut to what is drawn")
                  && words.Contains("(Revit cannot copy the view)") && !words.Contains("section box"),
                  "a camera's says the same of its crop: " + words);
            var link = new HeronDrawnPart.Told { Crop = true };
            link.WithLink.Add("Levels");
            link.WithLink.Add("Grids");
            Check(string.Join(" ", HeronDrawnPart.Words(link)).Contains("Levels and Grids. A linked model's own"),
                  "with a linked model the two categories go whole, and that is said");
        }

        /// <summary>What the worksets and families reads count by - row 5b-2344.</summary>
        private static void Reads()
        {
            var all = HeronReadRules.Evenly(5, 250);
            Check(string.Join(",", all) == "0,1,2,3,4", "a model that fits is asked whole, each element once");
            var spread = HeronReadRules.Evenly(100000, 2000);
            var steps = true;
            for (var i = 1; i < spread.Length; i++) steps &= spread[i] - spread[i - 1] == 50;
            Check(spread.Length == 2000 && spread[0] == 0 && spread[1999] == 99950 && steps,
                  "a larger one is asked at places spread evenly, to its end and never only its start");
            var uneven = HeronReadRules.Evenly(2001, 2000);
            var rising = uneven.Length == 2000 && uneven[1999] < 2001;
            for (var i = 1; i < uneven.Length; i++) rising &= uneven[i] > uneven[i - 1];
            Check(rising, "one more than fits: no element twice, none past the end");
            Check(HeronReadRules.Evenly(2000000000, 2000)[1999] == 1999000000,
                  "a very large count does not wrap round");
            Check(HeronReadRules.Evenly(0, 10).Length == 0 && HeronReadRules.Evenly(10, 0).Length == 0,
                  "nothing to ask, nothing asked");

            Check(HeronReadRules.FamilyKey("Doors", "Standard") != HeronReadRules.FamilyKey("Windows", "Standard")
                  && HeronReadRules.FamilyKey("Doors", "Standard") == HeronReadRules.FamilyKey("Doors", "Standard")
                  && HeronReadRules.FamilyKey(null, "Standard") != HeronReadRules.FamilyKey("Doors", "Standard"),
                  "two families of one name in two categories are two, and one is one");
            Check(HeronReadRules.Unused(0, false), "a type placed nowhere that no type names is unused");
            Check(!HeronReadRules.Unused(0, true) && !HeronReadRules.Unused(3, false),
                  "one another type names is not, and neither is one that is placed");
        }

        /// <summary>What a family's picture may say it left out - row 5b-2610.</summary>
        private static void OnlyWhatIsGone()
        {
            List<string> gone, still, unlisted;
            HeronPicture.Judge(new[] { "1", "2", "3" }, new[] { "1", "2", "9" }, new[] { "2", "9" },
                               out gone, out still, out unlisted);
            Check(string.Join(",", gone) == "1", "listed before and not now: gone");
            Check(string.Join(",", still) == "2", "listed now: still drawn");
            Check(string.Join(",", unlisted) == "3", "never listed: its absence says nothing");

            // AS SEEN ON REVIT 2024: the hide threw nothing and hid nothing.
            var reaching = new Dictionary<string, string>
            {
                { "2916", "2916 (form)" }, { "3814", "3814 (Pipe Fittings)" },
            };
            var connectors = new[] { "3801", "3802" };
            var before = new[] { "2916", "3814", "3801", "3802", "77" };
            var notes = new List<string>();
            var said = HeronPicture.Settled(reaching, connectors, before, before, notes);
            var text = string.Join(" ", notes.ToArray());
            Check(said == null, "a hide that did nothing is never said to have hidden anything - got " + said);
            Check(notes.Count == 1 && text.Contains("Not asked for and still drawn")
                  && text.Contains("2916 (form); 3814 (Pipe Fittings); 3801 (connector); 3802 (connector)"),
                  "and each part still drawn is named, a connector too - got " + text);

            notes.Clear();
            said = HeronPicture.Settled(reaching, connectors, before, new[] { "77" }, notes);
            text = string.Join(" ", notes.ToArray());
            Check(said == "2916 (form); 3814 (Pipe Fittings)", "what is truly gone is named - got " + said);
            Check(text == "Connectors not asked for are not drawn: 3801, 3802.",
                  "and a connector left out is said - got " + text);

            notes.Clear();
            said = HeronPicture.Settled(reaching, connectors, before, new[] { "77", "3814", "3802" }, notes);
            text = string.Join(" ", notes.ToArray());
            Check(said == "2916 (form)" && text.Contains("still drawn")
                  && text.Contains("3814 (Pipe Fittings); 3802 (connector).")
                  && text.Contains("not drawn: 3801."), "a part of them each way is told each way - got " + text);

            notes.Clear();
            said = HeronPicture.Settled(new Dictionary<string, string>(), connectors, new[] { "77" },
                                        new[] { "77" }, notes);
            text = string.Join(" ", notes.ToArray());
            Check(said == null && text.Contains("cannot tell whether") && text.Contains("3801, 3802")
                  && !text.Contains("not drawn"), "one Revit never listed is not said to be gone - got " + text);

            notes.Clear();
            said = HeronPicture.Settled(new Dictionary<string, string>(), new string[0], before, before, notes);
            Check(said == null && notes.Count == 0, "a family with nothing to hide says nothing");

            var many = new List<string>();
            for (var i = 1; i <= 15; i++) many.Add(i.ToString());
            Check(HeronPicture.ConnectorWords(many, new List<string>())[0].EndsWith("11, 12 and 3 more."),
                  "a long list says how many more");

            var region = new HeronRegionNotes(false);
            region.Also.Add("Connectors not asked for are not drawn: 3801.");
            Check(string.Join(" ", region.Sentences().ToArray()).Contains("not drawn: 3801")
                  && region.PlacesUnsure() == null,
                  "a region says it too, and it makes no place on the picture unsure");
            region.Still.Put("Connectors", "3802");
            Check(string.Join(" ", region.Sentences().ToArray()).Contains("would not hide them: Connectors 3802.")
                  && region.PlacesUnsure() != null, "one still drawn is named there and does");
        }

        // Issues #2169 and #2209: what a region's picture does with a line that
        // runs past the crop, and what it says of it.
        private static void KeptToTheCrop()
        {
            var low = new[] { 0.0, 0.0 };
            var high = new[] { 10.0, 6.0 };
            double from, to;

            Check(HeronPicture.Clip(low, high, new[] { 2.0, 1.0 }, new[] { 2.0, 5.0 }, 0.01, out from, out to)
                  == HeronPicture.Reach.Inside, "a grid wholly inside the region is left alone");
            Check(HeronPicture.Clip(low, high, new[] { 0.0, 3.0 }, new[] { 10.005, 3.0 }, 0.01, out from, out to)
                  == HeronPicture.Reach.Inside, "and one that ends on the edge, give or take a rounding");
            Check(HeronPicture.Clip(low, high, new[] { 4.0, -6.0 }, new[] { 4.0, 18.0 }, 0.01, out from, out to)
                  == HeronPicture.Reach.Crosses && Math.Abs(from - 0.25) < 1e-9 && Math.Abs(to - 0.5) < 1e-9,
                  "a grid across the region is drawn from edge to edge - got " + from + " to " + to);
            Check(HeronPicture.Clip(low, high, new[] { 4.0, 3.0 }, new[] { 4.0, 9.0 }, 0.01, out from, out to)
                  == HeronPicture.Reach.Crosses && from == 0 && Math.Abs(to - 0.5) < 1e-9,
                  "one that ends inside keeps that end");
            Check(HeronPicture.Clip(low, high, new[] { -4.0, 0.0 }, new[] { 12.0, 8.0 }, 0.01, out from, out to)
                  == HeronPicture.Reach.Crosses && Math.Abs(from - 0.25) < 1e-9 && Math.Abs(to - 0.75) < 1e-9,
                  "a slanting one is cut where it leaves");
            Check(HeronPicture.Clip(low, high, new[] { 12.0, -6.0 }, new[] { 12.0, 18.0 }, 0.01, out from, out to)
                  == HeronPicture.Reach.Outside, "one beside the region is outside it");
            Check(HeronPicture.Clip(low, high, new[] { -9.0, 0.0 }, new[] { 0.0, 9.0 }, 0.01, out from, out to)
                  == HeronPicture.Reach.Outside, "and so is a slanting one that passes its corner");

            Check(HeronPicture.BoxReach(low, high, new[] { 2.0, 1.0 }, new[] { 9.0, 6.005 }, 0.01)
                  == HeronPicture.Reach.Inside, "an arc grid whose box lies inside is left alone");
            Check(HeronPicture.BoxReach(low, high, new[] { 2.0, 1.0 }, new[] { 9.0, 8.0 }, 0.01)
                  == HeronPicture.Reach.Crosses, "one whose box reaches past the edge is not");
            Check(HeronPicture.BoxReach(low, high, new[] { 2.0, 7.0 }, new[] { 9.0, 8.0 }, 0.01)
                  == HeronPicture.Reach.Outside, "and one beside the region is outside it");

            Check(HeronPicture.SameShape(Header(1200, 785), 1410, 922), "a picture of the region's shape is kept");
            Check(!HeronPicture.SameShape(Header(377, 1200), 1410, 922),
                  "the 377 x 1200 px picture of a 1410 x 922 mm region is seen to be stretched");
            Check(HeronPicture.SameShape(new byte[0], 1410, 922), "one whose size cannot be read is not judged");

            var tally = new Dictionary<string, List<string>>
            {
                { "Grids", new List<string> { "3", "4", "B" } },
                { "Dimensions", new List<string> { null, null } },
                { "Levels", new List<string> { "Level 1" } },
            };
            Check(HeronPicture.Counted(tally) == "Dimensions (2); Grids 3, 4 and B; Levels Level 1",
                  "grids and levels are named, the rest counted - got " + HeronPicture.Counted(tally));
            var many = new List<string>();
            for (var i = 1; i <= 15; i++) many.Add(i.ToString());
            Check(HeronPicture.Counted(new Dictionary<string, List<string>> { { "Grids", many } })
                      .EndsWith("11, 12 and 3 more"), "and a long list says how many more");
        }

        // The shared model's rule, and the words that go with the picture sent.
        private static void WhatARegionSays()
        {
            Check(!HeronRegionNotes.MayWriteDatums(true), "no grid of a shared model is written to for a picture");
            Check(!HeronRegionNotes.MayWriteDatums(null), "nor when Revit will not say whether it is shared");
            Check(HeronRegionNotes.MayWriteDatums(false), "one of a model that is not shared may be");

            var shared = new HeronRegionNotes(true);
            shared.Crossing.Put("Grids", "3");
            shared.Crossing.Put("Grids", "B");
            var text = string.Join(" ", shared.Sentences());
            Check(text.Contains("Crossing this region and not drawn: Grids 3 and B.")
                  && text.Contains("This is a shared model") && text.Contains("borrow"),
                  "in a shared model the grids are named, and why they are not drawn is said - got " + text);
            var own = new HeronRegionNotes(false);
            own.Crossing.Put("Grids", "3");
            Check(!string.Join(" ", own.Sentences()).Contains("shared"), "elsewhere that reason is not given");
            Check(new HeronRegionNotes(true).Sentences().Count == 0, "and a picture nothing crosses says nothing");

            // THE SECOND GO: said only of a picture taken after it.
            var notes = Region();
            notes.Later(new List<string> { "Grids" }, Of("Levels", "L1"), new HeronRegionNotes.Tally());
            notes.SecondFailed = "no room on the disk";
            text = string.Join(" ", notes.Sentences());
            Check(!text.Contains("In this region and not drawn") && !text.Contains("without a bubble")
                  && text.Contains("edges: Grids 3; Reference Planes (1).") && text.Contains("no room on the disk"),
                  "a second picture that failed leaves the first one's words - got " + text);
            notes.SecondIsSent();
            text = string.Join(" ", notes.Sentences());
            Check(text.Contains("In this region and not drawn: Grids 5 and 3.")
                  && text.Contains("Drawn without a bubble: Levels L1.")
                  && text.Contains("edges: Reference Planes (1).") && !text.Contains("no room on the disk"),
                  "once it is sent its own words are said, and a shortened reference plane is still named - got " + text);
            var threw = Region();
            threw.SecondFailed = "refused";
            threw.SecondIsSent();
            Check(string.Join(" ", threw.Sentences()).Contains("refused"),
                  "a second go that changed nothing is still said to have failed");
            var linked = new HeronRegionNotes(false) { Linked = true };
            linked.Later(new List<string> { "Grids" }, new HeronRegionNotes.Tally(), new HeronRegionNotes.Tally());
            linked.SecondIsSent();
            Check(string.Join(" ", linked.Sentences()).Contains("A linked model's grids and levels are not drawn"),
                  "a link's grids are said to be gone when the model had none of its own there");

            var stays = new HeronRegionNotes(false);
            stays.BubbleStays.Put("Grids", "7");
            text = string.Join(" ", stays.Sentences());
            Check(text.Contains("Still with a bubble, as Revit would not hide it: Grids 7.")
                  && !text.Contains("without a bubble"), "a bubble Revit would not hide is not said to be gone");

            Check(new HeronRegionNotes(false).PlacesUnsure() == null, "nothing is said against a clean picture's places");
            Check((linked.PlacesUnsure() ?? "").Contains("linked model"), "a link drawn makes its places unsure");
            var sizeless = new HeronRegionNotes(false);
            sizeless.NoBox.Put("Text Notes", null);
            Check((sizeless.PlacesUnsure() ?? "").Contains("Text Notes (1)"), "and so does what has no size");
        }

        private static HeronRegionNotes Region()
        {
            var notes = new HeronRegionNotes(false);
            notes.Inside.Put("Grids", "5");
            notes.Inside.Put("Levels", "L1");
            notes.Shortened.Put("Grids", "3");
            notes.Shortened.Put("Reference Planes", null);
            return notes;
        }

        private static HeronRegionNotes.Tally Of(string category, string name)
        {
            var tally = new HeronRegionNotes.Tally();
            tally.Put(category, name);
            return tally;
        }

        private static byte[] Header(int wide, int high)
        {
            var png = new byte[33];
            new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52 }
                .CopyTo(png, 0);
            for (var i = 0; i < 4; i++)
            {
                png[16 + i] = (byte)(wide >> (24 - 8 * i));
                png[20 + i] = (byte)(high >> (24 - 8 * i));
            }
            return png;
        }

        /// <summary>
        /// A chat on a model never saved, or one whose id is known (row 5b-2398). An
        /// empty path is "this model had no file"; null is a chat that does not say.
        /// </summary>
        private static void NeverSaved()
        {
            HeronPicture.OpenModel found;
            string message;
            Func<string, string, string, bool, HeronPicture.OpenModel> model =
                (title, path, id, front) => new HeronPicture.OpenModel(title, path, front, id);
            Func<string, string, HeronPicture.OpenModel[], HeronPicture.PinState> asked =
                (path, id, open) => HeronPicture.Pinned("Tower", path, open, out found, id);
            const string file = @"C:\jobs\Tower.rvt";
            var saved = model("Tower", file, null, true);
            var savedMine = model("Tower", file, "A1", true);
            var savedOther = model("Tower", file, "B2", true);
            var draft = model("Tower", "", null, false);
            var draftMine = model("Tower", "", "A1", false);

            Check(asked("", null, new[] { saved }) == HeronPicture.PinState.NotOpen
                  && asked("", "A1", new[] { saved }) == HeronPicture.PinState.NotOpen
                  && asked("", "A1", new[] { savedOther }) == HeronPicture.PinState.NotOpen,
                  "a saved model is never taken for one that had no file");
            Check(asked("", "a1", new[] { savedMine }) == HeronPicture.PinState.InFront,
                  "but the same model saved since is, by its own id");
            Check(asked("", null, new[] { draft }) == HeronPicture.PinState.Behind
                  && asked("", "A1", new[] { draft }) == HeronPicture.PinState.Behind,
                  "and the model still with no file is found, also where Revit gives no id");
            Check(asked("", null, new[] { draft, saved }) == HeronPicture.PinState.Ambiguous,
                  "both open and no id to tell them apart: refused, as before");
            Check(asked("", "A1", new[] { draftMine, savedOther }) == HeronPicture.PinState.Behind
                  && asked("", "A1", new[] { draftMine, savedMine }) == HeronPicture.PinState.Ambiguous,
                  "with ids the other project does not count, and two copies of one id stay refused");
            Check(asked(file, "A1", new[] { savedOther }) == HeronPicture.PinState.NotOpen
                  && asked(null, "A1", new[] { savedOther }) == HeronPicture.PinState.NotOpen
                  && asked(file, "A1", new[] { saved }) == HeronPicture.PinState.InFront
                  && asked(file, "A1", new[] { savedMine }) == HeronPicture.PinState.InFront,
                  "another id refuses under the same file and name too; an id that is not known does not");
            Check(asked(null, null, new[] { saved }) == HeronPicture.PinState.InFront
                  && asked(null, null, new[] { savedOther }) == HeronPicture.PinState.InFront,
                  "a request that says neither goes by the title, as before");

            Check(HeronPicture.Refusal("Tower", "", new[] { saved }, "Tower", "read", null, out found,
                                       out message) == "no_such_document"
                  && message.Contains("had no file") && message.Contains("NOTHING was read")
                  && message.Contains("use this model") && !message.Contains("No open model"),
                  "the refusal says the open one has a file, and what to do: " + message);
            Check(HeronPicture.Refusal("Tower", file, new[] { savedOther }, "Tower", "read", null, out found,
                                       out message, "A1") == "no_such_document"
                  && message.Contains("another model") && message.Contains("use this model")
                  && !message.Contains("No open model"),
                  "and that a file now holds another model: " + message);
            Check(HeronPicture.Refusal("Tower", "", new[] { model("Annexe", "", null, true) }, "Annexe", "read",
                                       null, out found, out message) == "no_such_document"
                  && message.Contains("No open model called \"Tower\""),
                  "a model that is simply closed is said to be that");
        }

        /// <summary>
        /// Why a request that names its model cannot be answered - one rule for
        /// the picture, Select by Category and every list (row 5b-2389).
        /// </summary>
        private static void WhyNot(IList<HeronPicture.OpenModel> open)
        {
            HeronPicture.OpenModel found;
            string message;
            var family = open[0];
            Check(HeronPicture.Refusal(family.Title, family.Path, open, "Tower", "read", null,
                                       out found, out message) == null
                  && found == family && message == null,
                  "a list is not refused while another model is in front: the named one is found");
            Check(HeronPicture.Refusal(family.Title, family.Path, open, "Tower", "selected",
                                       HeronPicture.BehindSelection, out found, out message)
                  == "document_not_in_front"
                  && message.Contains("\"" + family.Title + "\"") && message.Contains("\"Tower\"")
                  && message.Contains("NOTHING was selected")
                  && message.Contains("Bring \"" + family.Title + "\" to the front"),
                  "a selection is, and says nothing was selected and which model to bring forward");
            message = HeronPicture.BehindSelection("Tower", "Tower");
            Check(message.Contains("another file of the same name is in front")
                  && message.Contains("Bring the other \"Tower\" to the front"),
                  "and of two files of one name, it says the other one");
            foreach (var done in new[] { "isolated", "hidden", "reset" })
            {
                message = HeronPicture.BehindView("Tower", "Annexe", done);
                Check(message.Contains("NOTHING was " + done) && message.Contains("\"Annexe\"")
                      && message.Contains("Bring \"Tower\" to the front")
                      && !message.Contains("selected"),
                      "a view behind another model is refused in its own words: " + done);
            }
            message = HeronPicture.BehindMove("Tower", "Annexe");
            Check(message.Contains("NOTHING was moved") && message.Contains("nothing to approve")
                  && message.Contains("Bring \"Tower\" to the front"),
                  "and so is a move, with nothing left to say yes to");
            Check(HeronPicture.BehindMove("Tower", "Tower").Contains("Bring the other \"Tower\"")
                  && HeronPicture.BehindView("Tower", "Tower", "reset").Contains("Bring the other \"Tower\""),
                  "both say the other one, of two files of one name");
            // THE ACTIVITY PANE'S SELECT AND ZOOM (row 5b-2397): nobody there can
            // say "use this model", so its words are its own.
            var said = new[]
            {
                HeronPicture.ForAChange("document_not_in_front", "Tower", @"C:\A\Tower.rvt", "Annexe"),
                HeronPicture.ForAChange("document_not_in_front", "Tower", @"C:\A\Tower.rvt", "Tower"),
                HeronPicture.ForAChange("no_such_document", "Tower", @"C:\A\Tower.rvt", "Tower"),
                HeronPicture.ForAChange("no_such_document", "Tower", null, "Annexe"),
                HeronPicture.ForAChange("no_such_document", "Tower", "", "Tower"),
                HeronPicture.ForAChange("ambiguous_document", "Tower", null, "Tower"),
                HeronPicture.ForAChange("ambiguous_document", "Tower", "", "Tower"),
                HeronPicture.ForAChange("wrong_document", "", null, "Tower"),
            };
            foreach (var one in said)
                Check(one.Contains("Nothing was selected") && !one.Contains("use this model")
                      && !one.Contains("chat"), "a change's elements are not shown, and it says so: " + one);
            Check(said[0].Contains("Bring \"Tower\" to the front") && said[0].Contains("\"Annexe\"")
                  && said[1].Contains("Bring the other \"Tower\" to the front"),
                  "which model to bring forward, also of two of one name");
            Check(said[2].Contains(@"C:\A\Tower.rvt") && said[3].Contains("not open")
                  && said[4].Contains("no file") && said[5].Contains("More than one open model"),
                  "a file that is not open, a model that is not open, one that had no file, and two of one name");
            Check(HeronPicture.Refusal("Old", @"C:\gone\Old.rvt", open, "Tower", "read", null,
                                       out found, out message) == "no_such_document"
                  && message.Contains(@"C:\gone\Old.rvt") && message.Contains(family.Title)
                  && message.Contains("NOTHING was read"),
                  "a model that is not open is refused by its file, with what is open");
            var twins = new List<HeronPicture.OpenModel>
                { new HeronPicture.OpenModel("Draft", "", false), new HeronPicture.OpenModel("Draft", "", true) };
            Check(HeronPicture.Refusal("Draft", "", twins, "Draft", "read", null, out found, out message)
                  == "ambiguous_document" && found == null && message.Contains("NOTHING was read"),
                  "and two of one name are refused, one of them in front or not");
            Check(HeronPicture.Refusal(null, null, open, "Tower", "read", null, out found, out message)
                  == null && found == null,
                  "naming none refuses nothing and finds none: the caller takes the one in front");
        }

        private static int Main()
        {
            Console.WriteLine("A picture's longest side is the width asked, and a family's frame is its parts");
            Console.WriteLine();

            // 1. THE SIZE, FROM THE HEADER. The field report's picture.
            int w, h;
            Check(HeronPicture.Size(Png(1000, 5159), out w, out h) && w == 1000 && h == 5159,
                  "a PNG's width and height are read from its header - " + w + " x " + h);
            Check(HeronPicture.Size(Png(1, 1), out w, out h) && w == 1 && h == 1,
                  "a one-pixel picture reads 1 x 1");
            Check(HeronPicture.Size(Png(70000, 300), out w, out h) && w == 70000 && h == 300,
                  "a width past 65535 reads whole - four bytes, not two");

            // ...AND NOTHING THAT IS NOT ONE IS BELIEVED.
            var jpeg = Png(10, 10);
            jpeg[0] = 0xFF;
            Check(!HeronPicture.Size(jpeg, out w, out h) && w == 0 && h == 0,
                  "bytes without the PNG signature are not read, and say 0 x 0");
            var other = Png(10, 10);
            other[12] = (byte)'X';
            Check(!HeronPicture.Size(other, out w, out h), "a PNG whose first chunk is not IHDR is not read");
            Check(!HeronPicture.Size(new byte[23], out w, out h) && !HeronPicture.Size(null, out w, out h),
                  "too few bytes, or none, are not read - and nothing throws");
            Check(!HeronPicture.Size(Png(0, 10), out w, out h) && !HeronPicture.Size(Png(10, 0), out w, out h),
                  "a zero width or height is not a header");
            Check(!HeronPicture.Size(Png(0x80000000L, 10), out w, out h),
                  "a width past 2^31 - 1, which the specification forbids, is not believed");

            // 2. TAKEN AGAIN ONLY WHEN TALLER THAN THE WIDTH ASKED.
            Check(HeronPicture.TooTall(1000, 1000, 5159),
                  "the rod hanger's 1000 x 5159 at 1000 asked is taken again, fitted on its height");
            Check(!HeronPicture.TooTall(1280, 1280, 720) && !HeronPicture.TooTall(1280, 1280, 1280),
                  "a wide picture, or a square one, is sent as it came");
            Check(HeronPicture.TooTall(1280, 1280, 1281),
                  "one pixel taller than the width asked is taken again");
            Check(!HeronPicture.TooTall(1280, 0, 0) && !HeronPicture.TooTall(0, 1000, 5159),
                  "a size not read, or no width asked, never takes it again");

            // 3. WHAT REACHES OUT OF THE BOX. A box 0..10 each way, in feet.
            var low = new[] { 0.0, 0.0, 0.0 };
            var high = new[] { 10.0, 10.0, 10.0 };
            const double tolerance = 0.003;
            Check(!HeronPicture.ReachesOut(low, high, new[] { 2.0, 2.0, 2.0 }, new[] { 3.0, 3.0, 3.0 }, tolerance),
                  "a part wholly inside the box stays - it is the parts' context");
            Check(HeronPicture.ReachesOut(low, high, new[] { -40.0, 4.0, 4.0 }, new[] { 50.0, 6.0, 5.0 }, tolerance),
                  "a context slab running past two faces of the box reaches out");
            for (var axis = 0; axis < 3; axis++)
            {
                var a = new[] { 2.0, 2.0, 2.0 };
                var b = new[] { 3.0, 3.0, 3.0 };
                b[axis] = 10.5;
                Check(HeronPicture.ReachesOut(low, high, a, b, tolerance),
                      "past the high face on axis " + "xyz"[axis] + " reaches out");
                a = new[] { 2.0, 2.0, 2.0 };
                b = new[] { 3.0, 3.0, 3.0 };
                a[axis] = -0.5;
                Check(HeronPicture.ReachesOut(low, high, a, b, tolerance),
                      "past the low face on axis " + "xyz"[axis] + " reaches out");
            }
            Check(!HeronPicture.ReachesOut(low, high, new[] { -0.002, 0.0, 0.0 }, new[] { 10.002, 10.0, 10.0 }, tolerance),
                  "an extent within the tolerance of the faces does not - a rounding in a box is not reaching out");
            Check(!HeronPicture.ReachesOut(low, high, null, high, tolerance)
                  && !HeronPicture.ReachesOut(low, high, new[] { 1.0, 1.0 }, high, tolerance)
                  && !HeronPicture.ReachesOut(low, high, new[] { double.NaN, 1.0, 1.0 }, new[] { 50.0, 1.0, 1.0 }, tolerance),
                  "an extent not given, short, or not a number never reaches out - the element is left as it was");

            // 3b. THE SPACE ROUND THE FRAME (issue #2208), in mm.
            Check(HeronPicture.MarginMm(1000, false) == 304.8 && HeronPicture.MarginMm(3048, false) == 304.8
                  && HeronPicture.MarginMm(20000, false) == 2000,
                  "a project keeps a foot or a tenth, whichever is more - as it was");
            Check(HeronPicture.MarginMm(100, true) == 10 && HeronPicture.MarginMm(780, true) == 78
                  && HeronPicture.MarginMm(12, true) == 10,
                  "a family keeps a tenth, and never less than 10 mm");
            var reach = 100 + HeronPicture.MarginMm(100, true);
            Check(HeronPicture.ReachesOut(new[] { -10.0, -10.0, -10.0 }, new[] { reach, reach, reach },
                                          new[] { 0.0, 0.0, 90.0 }, new[] { 400.0, 100.0, 95.0 }, tolerance),
                  "so a 400 mm plate beside a 100 mm bracket reaches out, where a foot held it whole");

            // 4. A SCALE FITTED TO THE FRAME (row 5b-2099). The field report's
            // 780 mm pump in its frame, a small bracket, a whole building.
            Check(HeronPicture.FitScale(1390) == 10,
                  "the 780 mm pump's frame, 1390 mm with its margins, is drawn at 1:10 - "
                  + HeronPicture.FitScale(1390));
            Check(HeronPicture.FitScale(1000) == 5 && HeronPicture.FitScale(250) == 1
                  && HeronPicture.FitScale(251) == 2,
                  "the finest common scale that draws it at 250 mm or under: 1:5, 1:1, 1:2");
            Check(HeronPicture.FitScale(50000) == 200 && HeronPicture.FitScale(50001) == 250,
                  "a 50 m frame is 1:200, a hair more 1:250");
            Check(HeronPicture.FitScale(0) == 0 && HeronPicture.FitScale(-5) == 0
                  && HeronPicture.FitScale(double.NaN) == 0 && HeronPicture.FitScale(double.PositiveInfinity) == 0
                  && HeronPicture.FitScale(5000 * 250 + 1) == 0,
                  "no length, a wrong one, or one past 1:5000 sets no scale - the view keeps its own");

            // 5. THE SIDE WORDS (row 5b-2099).
            Check(HeronPicture.SideKey("") == "" && HeronPicture.SideKey("  ") == "" && HeronPicture.SideKey(null) == "",
                  "no side keeps Revit's own isometric");
            Check(HeronPicture.SideKey("Front") == "front" && HeronPicture.SideKey("REAR") == "back"
                  && HeronPicture.SideKey("front left") == "front-left" && HeronPicture.SideKey("Back_Right") == "back-right"
                  && HeronPicture.SideKey("rear-left") == "back-left",
                  "a side is read whatever its case, spaces, hyphens or underscores, rear as back");
            Check(HeronPicture.SideKey("top") == null && HeronPicture.SideKey("north") == null
                  && HeronPicture.SideKey("frontback") == null,
                  "a word that is not a side is refused, never guessed");

            // 6. WHERE EACH SIDE LOOKS FROM - the family's own faces, Front
            // looking from -Y, Right from +X - and an up square to the look.
            var sides = new[] { "front", "back", "left", "right", "front-left", "front-right", "back-left", "back-right" };
            var expect = new[,] { { 0, -1 }, { 0, 1 }, { -1, 0 }, { 1, 0 }, { -1, -1 }, { 1, -1 }, { -1, 1 }, { 1, 1 } };
            for (var i = 0; i < sides.Length; i++)
            {
                double[] eye, up;
                var ok = HeronPicture.SideView(sides[i], out eye, out up);
                Check(ok && eye != null && up != null, sides[i] + " gives a look");
                if (!ok || eye == null || up == null) continue;
                Check(Math.Sign(Math.Round(eye[0], 9)) == expect[i, 0] && Math.Sign(Math.Round(eye[1], 9)) == expect[i, 1]
                      && eye[2] > 0,
                      sides[i] + " stands out of that side and above: " + Say(eye));
                Check(Near(Dot(eye, eye), 1) && Near(Dot(up, up), 1) && Near(Dot(eye, up), 0) && up[2] > 0,
                      sides[i] + ": both unit, up square to the look and skywards: up " + Say(up));
                // Right in the picture, up x toEye, lies flat.
                var right = new[] { up[1] * eye[2] - up[2] * eye[1], up[2] * eye[0] - up[0] * eye[2], up[0] * eye[1] - up[1] * eye[0] };
                Check(Near(right[2], 0), sides[i] + ": the picture's right is level, so it is not tilted");
            }
            double[] front, frontUp;
            HeronPicture.SideView("front", out front, out frontUp);
            var frontRight = new[] { frontUp[1] * front[2] - frontUp[2] * front[1], frontUp[2] * front[0] - frontUp[0] * front[2], frontUp[0] * front[1] - frontUp[1] * front[0] };
            Check(frontRight[0] > 0.99,
                  "from the front, +X is to the right of the picture - the Right elevation's side: " + Say(frontRight));
            double[] corner, cornerUp;
            HeronPicture.SideView("back-right", out corner, out cornerUp);
            Check(Near(corner[0], corner[1]) && Near(corner[1], corner[2]) && Near(corner[0], 1 / Math.Sqrt(3)),
                  "a corner is Revit's own isometric angle, (1, 1, 1): " + Say(corner));
            double[] none, noneUp;
            Check(!HeronPicture.SideView("top", out none, out noneUp) && none == null && noneUp == null
                  && !HeronPicture.SideView(null, out none, out noneUp),
                  "anything else gives no look");

            Console.WriteLine();
            Console.WriteLine("The model a request is pinned to, among the open ones (Constitution 12b)");
            var family = new HeronPicture.OpenModel("TB_A0_Sheet", @"C:\fam\TB_A0_Sheet.rfa", false);
            var project = new HeronPicture.OpenModel("Tower-HVAC-M3D_R00", @"C:\job\Tower-HVAC.rvt", true);
            var open = new List<HeronPicture.OpenModel> { family, project };
            HeronPicture.OpenModel found;
            Check(HeronPicture.Pinned(null, null, open, out found) == HeronPicture.PinState.NoPin
                  && found == null && HeronPicture.Pinned("", "", open, out found) == HeronPicture.PinState.NoPin,
                  "nothing named: no pin, the model in front is taken as before");
            Check(HeronPicture.Pinned("TB_A0_Sheet", @"C:\fam\TB_A0_Sheet.rfa", open, out found)
                  == HeronPicture.PinState.Behind && found == family,
                  "pinned to the family while the project is in front: BEHIND, and the family is the one found");
            Check(HeronPicture.Pinned("Tower-HVAC-M3D_R00", @"C:\job\Tower-HVAC.rvt", open, out found)
                  == HeronPicture.PinState.InFront && found == project,
                  "pinned to the project that is in front: in front");
            Check(HeronPicture.Pinned("tb_a0_sheet", null, open, out found) == HeronPicture.PinState.Behind
                  && found == family,
                  "with no path, a model is found by its title alone, case ignored");
            Check(HeronPicture.Pinned("Old", @"C:\gone\Old.rvt", open, out found) == HeronPicture.PinState.NotOpen
                  && found == null,
                  "a pinned model that is not open is NotOpen, never swapped for the one in front");
            Check(HeronPicture.Pinned("Tower-HVAC-M3D_R00", @"C:\other\Same.rvt", open, out found)
                  == HeronPicture.PinState.NotOpen,
                  "the path decides alone: the right title with another file's path is not the pinned model");
            var twin = new HeronPicture.OpenModel("Project1", "", false);
            var twin2 = new HeronPicture.OpenModel("Project1", "", true);
            Check(HeronPicture.Pinned("Project1", null, new List<HeronPicture.OpenModel> { twin, twin2 }, out found)
                  == HeronPicture.PinState.Ambiguous && found == null,
                  "two unsaved models of one title are Ambiguous, never decided by order");
            Check(HeronPicture.Pinned("Project1", @"C:\a\P.rvt",
                                      new List<HeronPicture.OpenModel>
                                      { new HeronPicture.OpenModel("Project1", @"C:\a\P.rvt", false),
                                        new HeronPicture.OpenModel("Project1", @"C:\b\P.rvt", true) },
                                      out found) == HeronPicture.PinState.Behind,
                  "two of one title are told apart by their paths");
            var said = HeronPicture.BehindSentence("TB_A0_Sheet", "Tower-HVAC-M3D_R00");
            Check(said.Contains("\"TB_A0_Sheet\"") && said.Contains("\"Tower-HVAC-M3D_R00\"")
                  && said.Contains("NOTHING was pictured") && said.Contains("Bring \"TB_A0_Sheet\" to the front"),
                  "the refusal names both models, says nothing was pictured, and says how to fix it");
            WhyNot(open);
            NeverSaved();

            Reads();
            KeptToTheCrop();
            OnlyWhatIsGone();
            WhatARegionSays();
            WhatIsDrawn();
            var tag = HeronPicture.TagWords("1201", new List<string> { "1100" });
            Check(tag.Contains("the tag 1201") && tag.Contains("round what it tags, 1100"),
                  "a tag with no size says what the picture is round (5b-2428) - got " + tag);
            Check(HeronPicture.TagWords("1201", new List<string>()).Contains("not round what it tags"),
                  "and says when what it tags could not be taken");

            Console.WriteLine();
            if (Failures.Count > 0)
            {
                Console.WriteLine("FAILED - " + Failures.Count + " of " + _checks);
                return 1;
            }
            Console.WriteLine("PASSED - " + _checks + " checks.");
            return 0;
        }
    }
}
