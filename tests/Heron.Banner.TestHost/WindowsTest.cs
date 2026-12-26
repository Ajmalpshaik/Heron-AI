// Heron-Agent:  HERON-REVIT-UI-022
// Heron-Step:   6
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Heron.Revit.Addin;

namespace Heron.Banner.TestHost
{
    /// <summary>
    /// Bridge Status, Settings, a switch's question and the Commands pane,
    /// built by their own code and measured as Windows lays them out on a
    /// small work area. Prints "ok" or "FAIL" for each thing;
    /// tests/test_windows_fit.py reads that, and says what each one is for.
    ///
    /// NOTHING IS SHOWN TO ANYBODY. Every window opens far off the left of the
    /// screen and is never activated, so running this takes no keyboard from
    /// whoever is working.
    ///
    /// PRIVATE PARTS ARE REACHED BY NAME, so that this file also builds
    /// against an older copy of the windows (HeronAddinSource) and says FAIL
    /// there instead of refusing to build. That is how each check was seen to
    /// fail before the windows were put right.
    /// </summary>
    internal static class WindowsTest
    {
        private const double Away = -9000;
        private const string Held = "Held off on this PC by its administrator.";
        private const string LongReason =
            "The pipe name is already in use by another Revit on this PC, so nothing was connected. "
            + "Close the other Revit or press Free this model there, then press Connect again.";

        private static string _out;

        internal static async Task Run(string folder)
        {
            _out = folder;

            // 200 per cent on a small laptop, a middle one, and a desktop.
            foreach (var screen in new[] { new Size(960, 400), new Size(960, 500), new Size(1920, 1040) })
            {
                await Fits("status-connected", Status(true, null), screen);
                await Fits("status-off", Status(false, null), screen);
                await Fits("settings-dark", Settings(false, false), screen);
                await Fits("settings-light", Settings(true, false), screen);
                await Fits("question", Question(), screen);
            }
            await Message();
            await HeldOff();
#if HERON_PANE
            await PaneTest.Run(folder);
#endif
        }

        // ------------------------------------------------------------ the windows

        private static object Status(bool connected, string heldOff)
        {
            var status = new HeronBridgeStatus
            {
                State = connected ? HeronBridgeState.Connected : HeronBridgeState.NotConnected,
            };
            foreach (var property in typeof(HeronBridgeStatus).GetProperties())
                if (property.PropertyType == typeof(string) && property.CanWrite)
                    property.SetValue(status, "Example value " + property.Name, null);
            Set(status, "WriteHeldOff", heldOff);
            Func<HeronBridgeStatus> read = () => status;
            Action toggle = () => { throw new InvalidOperationException(LongReason); };
            return Make(typeof(HeronBridgeStatusWindow), read, toggle, Log());
        }

        private static object Settings(bool light, bool held)
        {
            // The rows and the note as Commands.cs gives them, all switches at
            // Revit's own start. That file needs Revit, so its words stand here too.
            var rows = new List<HeronSetting>();
            foreach (var one in new[]
            {
                new[] { "Changes", "What Heron may do", "Lets Heron change your model when you ask." },
                new[] { "Admin", "What Heron may do", "Lets Heron add parameters, worksets and new families." },
                new[] { "Publish", "What Heron may do", "Lets Heron export, print, save and sync with central." },
                new[] { "Ask to Keep", "When Revit asks you first",
                        "Makes Revit ask Keep or Discard before a change is kept." },
                new[] { "Ask to Delete", "When Revit asks you first",
                        "Revit asks before a delete, and before a tool being tried once is kept." },
                new[] { "Companion", "Heron itself",
                        "A page in your browser that shows what Heron is doing. It never changes your model." },
            })
            {
                var words = one;
                var on = words[0] == "Ask to Delete" || words[0] == "Companion";
                var setting = new HeronSetting
                {
                    Name = words[0],
                    Group = words[1],
                    Line = () => words[2],
                    Icon = () => "WriteLocked.png",
                    IsOn = () => on,
                    OnIsRisky = words[1] == "What Heron may do",
                    Toggle = () => null,
                };
                if (held) Set(setting, "HeldOff", (Func<string>)(() => Held));
                rows.Add(setting);
            }
            Func<string> note = () => "Admin and Publish work only while Changes is on.\n"
                + "Heron keeps your switches. When Revit starts, Changes, Admin and Publish are off and Ask to "
                + "Delete is on, until you press Heron on the ribbon to connect. Then they come back as you left "
                + "them, unless a chat has already worked in that Revit. Connecting from Bridge Status brings "
                + "nothing back. Ask to Keep and the Companion stay as you leave them.";
            return Make(typeof(HeronSettingsWindow), rows, note, null, Icons(), light, Log());
        }

        private static object Question()
        {
            return Make(typeof(HeronSwitchWindow), new HeronSwitchQuestion
            {
                Name = "Changes",
                Icon = "WriteLocked.png",
                Headline = "Turn Changes on?",
                What = "Heron may move, edit and create elements in this model.",
                Promises = new[] { "Every change is one Ctrl+Z.", "Nothing is saved or synced." },
                Caution = "A change can touch many elements at once.",
                TurnOn = "Turn on",
            }, Log());
        }

        internal static IconLoader Icons()
        {
            return new IconLoader(Assembly.GetExecutingAssembly().Location);
        }

        internal static Action<string> Log()
        {
            return words => Console.WriteLine("[log] " + words);
        }

        // ------------------------------------------------------------ what is checked

        private static async Task Fits(string name, object made, Size screen)
        {
            var at = name + " on " + screen.Width + "x" + screen.Height;
            var window = await Show(made, screen);
            Check(window.ActualHeight <= screen.Height + 0.5,
                at + ": the window is no taller than the screen (" + Math.Round(window.ActualHeight) + ")");
            Check(window.Top >= -0.5 && window.Top + window.ActualHeight <= screen.Height + 0.5,
                at + ": the whole window is on the screen");

            var buttons = All<Button>(window).Where(b => b.IsVisible).ToList();
            var foot = buttons.Where(b => !Inside<ScrollViewer>(b)).ToList();
            Check(foot.Count >= 2 && foot.All(b => Bottom(b, window) <= Math.Min(window.ActualHeight, screen.Height)),
                at + ": the X and the buttons under the rows are in sight without scrolling");

            if (screen.Height > 500)
            {
                var bare = buttons.Where(b => !HasRing(b)).Select(Name).ToArray();
                Check(bare.Length == 0, name + ": the keyboard's button wears Heron's ring - without it: "
                    + (bare.Length == 0 ? "none" : string.Join(", ", bare)));
                var x = buttons.FirstOrDefault(b => "\u2715".Equals(b.Content as string));
                Check(x != null && "Close".Equals(x.ToolTip as string)
                      && (AutomationProperties.GetName(x) ?? "").StartsWith("Close Heron's "),
                    name + ": the X says Close to a screen reader and under the mouse");
            }
            else if (screen.Height < 450 && name.StartsWith("status"))
            {
                var scroll = All<ScrollViewer>(window).FirstOrDefault();
                var before = scroll == null ? 0 : scroll.VerticalOffset;
                window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,
                    PresentationSource.FromVisual(window), 0, Key.PageDown) { RoutedEvent = Keyboard.KeyDownEvent });
                await Settle();
                Check(scroll != null && scroll.VerticalOffset > before,
                    at + ": Page Down brings the rest into sight");
            }
            Picture(window, name + "-" + screen.Width + "x" + screen.Height, 1);
            if (screen.Height > 500) Picture(window, name + "-200-rings", 2, true);
            window.Close();
        }

        private static async Task Message()
        {
            var made = Status(false, null);
            var screen = new Size(960, 700);
            var window = await Show(made, screen);
            Call(made, "Toggle");
            await Settle();

            var note = (TextBlock)Get(made, "_note");
            var whole = new TextBlock
            {
                Text = note.Text, FontFamily = note.FontFamily, FontSize = note.FontSize,
                LineHeight = note.LineHeight, TextWrapping = TextWrapping.Wrap,
            };
            whole.Measure(new Size(note.ActualWidth, double.PositiveInfinity));
            Check(note.Text.Contains(LongReason) && note.IsVisible
                  && note.ActualHeight >= whole.DesiredSize.Height - 0.5,
                "a failure in Bridge Status is shown whole, reason and all");
            Check(Get(made, "_noteTimer") == null, "and stays until the next press");
            Check(window.Top + window.ActualHeight <= screen.Height + 0.5, "and the window still fits");
            Picture(window, "status-failed", 1);

            Call(made, "Invoke", (Action)(() => { }));
            await Settle();
            Check(note.Text.Length == 0, "the next press takes it away");
            window.Close();
        }

        private static async Task HeldOff()
        {
            var made = Settings(false, true);
            var window = await Show(made, new Size(960, 700));
            var rows = (IList<HeronSetting>)Get(made, "_settings");
            Call(made, "Press", rows[0]);
            await Settle();
            var said = ((TextBlock)Get(made, "_noticeText")).Text;
            Check(said.Contains("Changes is still OFF") && said.Contains(Held) && !said.Contains("answer the question"),
                "a switch the policy holds off says so, and names no question: " + said);
            Picture(window, "settings-held", 1);
            window.Close();

            made = Settings(false, false);
            window = await Show(made, new Size(960, 700));
            rows = (IList<HeronSetting>)Get(made, "_settings");
            Call(made, "Press", rows[0]);
            said = ((TextBlock)Get(made, "_noticeText")).Text;
            Check(said.Contains("press OFF again and answer the question"),
                "one that nothing holds still says to answer the question");
            window.Close();

            foreach (var held in new[] { Held, null })
            {
                made = Status(false, held);
                window = await Show(made, new Size(960, 700));
                said = ((TextBlock)Get(made, "_writeExplain")).Text;
                Check(said.Contains(Held) == (held != null) && said.Contains("Settings turns it on") == (held == null),
                    "Bridge Status says what holds Changes off, or where to turn it on: " + said);
                window.Close();
            }
        }

        // ------------------------------------------------------------ helpers

        internal static void Check(bool good, string what)
        {
            Console.WriteLine((good ? "  ok    " : "  FAIL  ") + what);
            if (!good) Environment.ExitCode = 1;
        }

        internal static async Task<Window> Show(object made, Size screen)
        {
            Func<Window, Rect> small = w => new Rect(Away, 0, screen.Width, screen.Height);
            var shared = typeof(HeronWindowStyle).GetField("Screen", BindingFlags.NonPublic | BindingFlags.Static);
            if (shared != null) shared.SetValue(null, small);
            var own = made.GetType().GetField("_screen", BindingFlags.NonPublic | BindingFlags.Instance);
            if (own != null) own.SetValue(made, small);

            // As its own ShowInternal does it.
            if (made is HeronBridgeStatusWindow)
                made.GetType().GetField("_status", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(made, ((Func<HeronBridgeStatus>)Get(made, "_read"))());
            Call(made, "Build");
            if (made is HeronBridgeStatusWindow) Call(made, "Render");
            var shell = Get(made, "_shell");
            var window = (Window)shell.GetType()
                .GetProperty("Window", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shell, null);
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.ShowActivated = false;
            window.Left = Away;
            window.Top = 60;
            window.Show();
            await Settle();
            return window;
        }

        internal static async Task Settle()
        {
            await Dispatcher.CurrentDispatcher.InvokeAsync(delegate { }, DispatcherPriority.ApplicationIdle);
        }

        private static object Make(Type type, params object[] with)
        {
            var made = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            return made.Single(c => c.GetParameters().Length == with.Length).Invoke(with);
        }

        internal static object Get(object from, string field)
        {
            return from.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(from);
        }

        internal static object Call(object on, string method, params object[] with)
        {
            return on.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(on, with);
        }

        private static void Set(object on, string property, object value)
        {
            var found = on.GetType().GetProperty(property,
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (found != null) found.SetValue(on, value, null);
        }

        internal static IEnumerable<T> All<T>(DependencyObject under) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(under); i++)
            {
                var child = VisualTreeHelper.GetChild(under, i);
                if (child is T) yield return (T)child;
                foreach (var deeper in All<T>(child)) yield return deeper;
            }
        }

        private static bool Inside<T>(DependencyObject what) where T : DependencyObject
        {
            for (var up = VisualTreeHelper.GetParent(what); up != null; up = VisualTreeHelper.GetParent(up))
                if (up is T) return true;
            return false;
        }

        private static double Bottom(FrameworkElement what, Visual window)
        {
            return what.TransformToAncestor(window).Transform(new Point(0, what.ActualHeight)).Y;
        }

        private static string Name(Button button)
        {
            var words = AutomationProperties.GetName(button);
            return string.IsNullOrEmpty(words) ? Convert.ToString(button.Content) : words;
        }

        /// <summary>A solid line two units thick, not Windows' thin black dots.</summary>
        internal static bool HasRing(Control control)
        {
            if (control.FocusVisualStyle == null) return false;
            foreach (var setter in control.FocusVisualStyle.Setters.OfType<Setter>())
            {
                var template = setter.Value as ControlTemplate;
                if (template != null && !template.IsSealed) template.Seal();
                var line = template == null ? null : template.LoadContent() as Rectangle;
                if (line != null && line.StrokeThickness >= 2 && line.StrokeDashArray.Count == 0) return true;
            }
            return false;
        }

        /// <summary>
        /// The window as it is drawn - and, asked for, with the ring of every
        /// button on it at once. Windows draws one ring, and only for a window
        /// that has the keyboard, which these never do.
        /// </summary>
        internal static void Picture(FrameworkElement window, string name, double scale, bool rings = false)
        {
            var bitmap = new RenderTargetBitmap(
                (int)Math.Ceiling(window.ActualWidth * scale), (int)Math.Ceiling(window.ActualHeight * scale),
                96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(window);
            if (rings)
            {
                var over = new Canvas { Width = window.ActualWidth, Height = window.ActualHeight };
                foreach (var button in All<Button>(window).Where(b => b.IsVisible && b.FocusVisualStyle != null))
                {
                    var at = button.TransformToAncestor(window).Transform(new Point());
                    var ring = new Control
                    {
                        Style = button.FocusVisualStyle, Width = button.ActualWidth, Height = button.ActualHeight,
                    };
                    Canvas.SetLeft(ring, at.X);
                    Canvas.SetTop(ring, at.Y);
                    over.Children.Add(ring);
                }
                over.Measure(new Size(over.Width, over.Height));
                over.Arrange(new Rect(0, 0, over.Width, over.Height));
                over.UpdateLayout();
                bitmap.Render(over);
            }
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(System.IO.Path.Combine(_out, name + ".png"))) encoder.Save(file);
        }
    }
}
