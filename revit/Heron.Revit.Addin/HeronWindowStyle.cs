// Heron-Agent:  HERON-REVIT-UI-022
// Heron-Step:   5
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// What every Heron window is made of - HERON-REVIT-UI-022.
    ///
    /// WHY THIS FILE EXISTS. Every Heron window is built here - Bridge
    /// Status, Settings and the question a switch asks - and the Commands and
    /// Activity panes take their colours and buttons from here too. The moment
    /// the second window was written, every colour, every font size and all
    /// three button templates existed in two places - and a palette in two
    /// places is a palette that will disagree, quietly, on whichever one
    /// somebody forgets. Same argument as HeronPaths: one place per fact.
    ///
    /// SO IS HOW A WINDOW BEHAVES. Never taller than its screen, only its
    /// middle scrolling, and a ring round the button the keyboard is on: until
    /// 2026-12-26 Settings alone did that, and on a laptop at 200 per cent
    /// Bridge Status put its buttons below the edge of the screen (row
    /// 5b-2381). Build does it for every window now.
    ///
    /// THE COLOURS ARE THE BRAND'S - D-149, docs/brand/README.md's table, and
    /// nothing else. Surface is the card, Ink the header and insets, text is
    /// Mist at the status design's three opacities (92, 72 and 55 per cent).
    /// What the accents MEAN: orange (Accent) is active and primary and never
    /// danger, Warning is a warning and nothing else, Error is danger and
    /// nothing else, Success is a rail that still holds, Mist at 55 per cent is
    /// the quiet default. Until 2026-11-07 these were the activity banner's
    /// blue-grey palette, copied to the byte; the banner follows the brand in
    /// its own change, from the designer's status-notification design.
    ///
    /// NOTHING HERE TOUCHES THE REVIT API, deliberately, and that is what
    /// lets every window built on it be compiled into a bare WPF host and
    /// LOOKED AT without closing Revit. The one thing that sounds like Revit
    /// - taking Revit's window as the owner - goes through
    /// Process.MainWindowHandle, which is Windows, not Autodesk.
    /// </summary>
    internal static class HeronWindowStyle
    {
        // Brand Surface, Ink, Ink.
        internal static readonly Color CardColour = Color.FromRgb(0x1B, 0x1B, 0x1F);
        internal static readonly Color HeaderColour = Color.FromRgb(0x0F, 0x0F, 0x10);
        internal static readonly Color InsetColour = Color.FromRgb(0x0F, 0x0F, 0x10);

        // Brand Mist at 92, 72 and 55 per cent - the status design's text levels.
        internal static readonly Color TextPrimary = Color.FromArgb(0xEB, 0xF7, 0xF5, 0xF2);
        internal static readonly Color TextSecondary = Color.FromArgb(0xB8, 0xF7, 0xF5, 0xF2);
        internal static readonly Color TextMuted = Color.FromArgb(0x8C, 0xF7, 0xF5, 0xF2);

        // Brand Accent, Warning, Error; the quiet default is Mist at 55 per cent.
        internal static readonly Color AccentColour = Color.FromRgb(0xFD, 0x64, 0x1A);
        internal static readonly Color WarnColour = Color.FromRgb(0xF5, 0xA5, 0x24);
        internal static readonly Color DangerColour = Color.FromRgb(0xFF, 0x5A, 0x4E);
        internal static readonly Color QuietColour = Color.FromArgb(0x8C, 0xF7, 0xF5, 0xF2);

        /// <summary>An outline that has to be seen - an OFF button's edge, the scroll bar. Mist at 36 per cent.</summary>
        internal static readonly Color EdgeColour = Color.FromArgb(0x5C, 0xF7, 0xF5, 0xF2);

        /// <summary>
        /// For a rail that HOLDS - the preview, the single undo. Brand Success.
        /// Green means "this still protects you", never "this is a good idea".
        /// </summary>
        internal static readonly Color SafeColour = Color.FromRgb(0x3E, 0xCF, 0x8E);

        /// <summary>The ring round the button the keyboard is on, in every dark window and pane.</summary>
        internal static readonly Style KeyboardRing = Ring(AccentColour, 11, -4);

        /// <summary>
        /// The same ring drawn just INSIDE, for what fills its scroller from
        /// edge to edge: there, a ring outside would be cut off.
        /// </summary>
        internal static readonly Style InsideRing = Ring(AccentColour, 8, 1);

        internal const double Gutter = 22;

        // What scrolls keeps at least this much, on a screen however small.
        private const double LeastRows = 120;

        internal const string BodyFont = "Segoe UI";

        /// <summary>
        /// Consolas for pipe names, process ids and paths. A proportional font
        /// makes "heron.2024.11908" and "l1llO0" genuinely ambiguous, and
        /// those are exactly the strings somebody reads out to somebody else
        /// when something has gone wrong.
        /// </summary>
        internal const string MonoFont = "Consolas";

        /// <summary>
        /// A finished Heron window: the card, its chrome, and the coloured
        /// strip along its top edge, which is the one part readable from far
        /// enough away to be taken in while walking back to the desk.
        ///
        /// The caller supplies the body and keeps hold of the strip, because
        /// what colour it should be is the caller's business and can change
        /// while the window is open.
        /// </summary>
        internal sealed class Shell
        {
            private readonly Action<string> _log;

            internal Window Window { get; private set; }
            internal Border AccentStrip { get; private set; }

            /// <summary>Everything under the title bar: the part that scrolls, then the part that never does.</summary>
            internal UIElement Body { get; private set; }

            internal ScrollViewer Scroll { get; private set; }

            internal Shell(Window window, Border strip, UIElement body, ScrollViewer scroll, Action<string> log)
            {
                Window = window;
                AccentStrip = strip;
                Body = body;
                Scroll = scroll;
                _log = log ?? delegate { };
            }

            /// <summary>
            /// The part that scrolls gets what the screen has left once the
            /// title and the part that never scrolls are drawn. Something that
            /// opens under a window already at the bottom of the screen lifts
            /// the window. Build calls it as the window opens; a window whose
            /// content changes size after that calls it again.
            /// </summary>
            internal void FitToScreen()
            {
                try
                {
                    var content = Window.Content as UIElement;
                    if (content == null) return;

                    var screen = Screen(Window);
                    Scroll.MaxHeight = double.PositiveInfinity;
                    content.Measure(new Size(Window.Width, double.PositiveInfinity));
                    var rest = content.DesiredSize.Height - Scroll.DesiredSize.Height;
                    Scroll.MaxHeight = Math.Max(LeastRows, screen.Height - rest);

                    if (!Window.IsLoaded) return;
                    Window.UpdateLayout();
                    if (Window.Top + Window.ActualHeight > screen.Bottom)
                        Window.Top = Math.Max(screen.Top, screen.Bottom - Window.ActualHeight);
                    if (Window.Top < screen.Top) Window.Top = screen.Top;
                }
                catch (Exception ex)
                {
                    // The window is still whole; it may only be taller than it should.
                    _log("A Heron window could not be fitted to the screen: " + ex.Message);
                }
            }

            internal void Close(Action<string> log)
            {
                try { Window.Close(); }
                catch (Exception ex)
                {
                    if (log != null) log("A Heron window would not close: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Builds the window around <paramref name="scrolls"/>, which scrolls
        /// when the screen is too short for it, and <paramref name="stays"/>
        /// under it - the buttons, and any message - which never does.
        ///
        /// <paramref name="subtitle"/> is the grey half of the title - "Bridge
        /// Status", "Changes". The bold half is always "Heron", because a
        /// person looking at a window needs to know which tool put it there
        /// before they need to know what it is about.
        /// </summary>
        internal static Shell Build(
            string subtitle, double cardWidth, UIElement scrolls, UIElement stays,
            Color accent, Action onClose, Action<string> log)
        {
            var strip = new Border
            {
                Height = 3,
                CornerRadius = new CornerRadius(14, 14, 0, 0),
                Background = new SolidColorBrush(accent),
            };

            var window = new Window
            {
                Width = cardWidth + 24,          // room for the shadow to fall
                SizeToContent = SizeToContent.Height,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,

                // Required by, not merely compatible with, WindowStyle.None
                // plus a transparent background: without it the rounded card
                // arrives inside a solid black rectangle and the shadow is a
                // grey smear. The same finding as the banner's.
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                FontFamily = new FontFamily(BodyFont),
                Title = "Heron",
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
            };

            var stack = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(strip, Dock.Top);
            stack.Children.Add(strip);

            // Not a Tab stop of its own: a button that Tab reaches scrolls
            // itself into sight.
            var scroll = Scroller(scrolls, EdgeColour, log);
            scroll.Focusable = false;

            var body = new StackPanel();
            body.Children.Add(scroll);
            body.Children.Add(stays);

            var content = new StackPanel();
            content.Children.Add(TitleBar(window, subtitle, onClose));
            content.Children.Add(body);
            stack.Children.Add(content);

            var card = new Border
            {
                Background = new SolidColorBrush(CardColour),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Child = stack,

                // The ONLY shadow in the window. One on the card reads as
                // depth; one on every row reads as mud, and on a software
                // -rendered transparent window it costs frames for nothing.
                Effect = new DropShadowEffect
                {
                    BlurRadius = 24,
                    ShadowDepth = 6,
                    Direction = 270,
                    Opacity = 0.5,
                    Color = Colors.Black,
                },
            };

            window.Content = new Border { Padding = new Thickness(12), Child = card };

            // Owned by Revit, so it centres on the Revit being used rather
            // than on the primary screen, and cannot be left behind when the
            // user alt-tabs away. Process.MainWindowHandle rather than
            // anything from the Revit API, because this file deliberately
            // references none of it.
            try
            {
                var host = Process.GetCurrentProcess().MainWindowHandle;
                if (host != IntPtr.Zero)
                    new WindowInteropHelper(window).Owner = host;
                else
                    window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            catch (Exception ex)
            {
                // An unowned window still works. It just centres on the wrong
                // screen, which is worth a log line and nothing more.
                if (log != null)
                    log("A Heron window could not take Revit as its owner: " + ex.Message);
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            // Esc closes. With WindowStyle.None there is no system menu and no
            // title bar of Revit's own, so the key every dialog in Windows
            // answers to has to be wired by hand or the window has exactly one
            // way out.
            window.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key != Key.Escape) return;
                if (onClose != null) onClose(); else window.Close();
            };

            // PAGE UP AND PAGE DOWN SCROLL IT. Bridge Status has nothing to Tab
            // to in the part that scrolls, so without these what is below the
            // edge could be reached with the mouse only.
            window.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.PageDown) scroll.PageDown();
                else if (e.Key == Key.PageUp) scroll.PageUp();
            };

            var shell = new Shell(window, strip, body, scroll, log);

            // THE SCREEN IS KNOWN ONCE WINDOWS HAS MADE THE WINDOW, and its
            // height must be settled before the first drawing.
            window.SourceInitialized += delegate { shell.FitToScreen(); };
            window.Loaded += delegate { shell.FitToScreen(); };
            return shell;
        }

        // THE HERON WINDOW NOW IN FRONT, shown by ShowModal on this thread -
        // Revit's one UI thread, since every Heron window is opened from a
        // command. Null when none is open.
        [ThreadStatic] private static Window _front;

        /// <summary>
        /// Shows a Heron window modally, and in front of the Heron window that
        /// opened it - row 5b-2019. What ShowDialog returns.
        ///
        /// WHY. Build makes every Heron window Revit's own. So the question
        /// that turning Changes on asks was the SETTINGS WINDOW'S SIBLING, not
        /// its child: both owned by Revit, both centred on Revit, and nothing
        /// kept the question above the window it came from. On Revit 2024
        /// Changes did not stay on twice - suspected, the question
        /// opened behind Settings, the modeller saw a window that would not
        /// answer, pressed Esc, and Esc answered the hidden question "leave it
        /// off". Owned by the window that opened it, the question cannot sit
        /// behind it: Windows keeps an owned window above its owner.
        ///
        /// Brought to the front once it has drawn, too - Activate, never
        /// Topmost, which would sit over every other program as well.
        /// </summary>
        internal static bool? ShowModal(Shell shell, Action<string> log)
        {
            var window = shell.Window;
            var below = _front;
            if (below != null && !ReferenceEquals(below, window) && below.IsVisible)
            {
                try
                {
                    // The same mechanism Build uses for Revit, so the last one
                    // set is the owner: this window, not Revit.
                    new WindowInteropHelper(window).Owner = new WindowInteropHelper(below).Handle;
                    window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }
                catch (Exception ex)
                {
                    // Still shown, owned by Revit as before - worth a line.
                    if (log != null)
                        log("A Heron window could not take the window that opened it as its owner: " + ex.Message);
                }
            }

            window.ContentRendered += delegate
            {
                try { window.Activate(); }
                catch (Exception) { /* shown is what matters; in front is the extra */ }
            };

            _front = window;
            try
            {
                return window.ShowDialog();
            }
            finally
            {
                _front = below;
            }
        }

        private static UIElement TitleBar(Window window, string subtitle, Action onClose)
        {
            var mark = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(AccentColour),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = "H",
                    FontFamily = new FontFamily(BodyFont),
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x0F, 0x10)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };

            var title = new TextBlock
            {
                Margin = new Thickness(11, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            title.Inlines.Add(new Run("Heron")
            {
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(TextPrimary),
            });
            title.Inlines.Add(new Run("     " + subtitle)
            {
                FontSize = 13,
                Foreground = new SolidColorBrush(TextMuted),
            });

            var left = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
            };
            // THE HERON ITSELF, where it can be drawn (D-149: logos come from
            // the brand) - the orange 3D heron the Heron button wears when
            // connected. The lettered tile stays as the fallback.
            UIElement badge = mark;
            try
            {
                var heron = new IconLoader(System.Reflection.Assembly.GetExecutingAssembly().Location)
                    .LoadSized("BridgeConnected.png", 64);
                if (heron != null)
                {
                    badge = new Image
                    {
                        Source = heron,
                        Width = 30,
                        Height = 30,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                }
            }
            catch (Exception) { /* the lettered tile is the fallback */ }

            left.Children.Add(badge);
            left.Children.Add(title);

            var close = new Button
            {
                Content = "✕",
                Width = 30,
                Height = 26,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(TextSecondary),
                FontSize = 12,
                Cursor = Cursors.Hand,
                Template = FlatButtonTemplate(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF), 7),
                FocusVisualStyle = KeyboardRing,
                ToolTip = "Close",
            };
            // A screen reader would say the sign on it, not what it does.
            AutomationProperties.SetName(close, "Close Heron's " + subtitle);
            close.Click += delegate
            {
                if (onClose != null) onClose(); else window.Close();
            };

            var bar = new Grid { Height = 54 };
            bar.Children.Add(left);
            bar.Children.Add(close);

            var host = new Border
            {
                Background = new SolidColorBrush(HeaderColour),
                Padding = new Thickness(Gutter, 0, 12, 0),
                Child = bar,
            };

            // A window with no title bar cannot be moved, and one that lands
            // over the very thing the user wanted to look at is worse than a
            // plain dialog. Dragging the header moves it.
            host.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                try { if (e.ButtonState == MouseButtonState.Pressed) window.DragMove(); }
                catch (InvalidOperationException) { /* released mid-drag; harmless */ }
            };

            return host;
        }

        // ------------------------------------------------------------------
        // Never larger than the screen, and scrolling inside it
        // ------------------------------------------------------------------

        /// <summary>
        /// What scrolls up and down, with a thin bar in Heron's look instead of
        /// Windows' white strip down a dark card.
        /// </summary>
        internal static ScrollViewer Scroller(UIElement content, Color bar, Action<string> log)
        {
            var scroll = new ScrollViewer
            {
                Content = content,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                FocusVisualStyle = InsideRing,
            };
            SlimBar(scroll, bar, log);
            return scroll;
        }

        /// <summary>
        /// The thin scroll bar, in <paramref name="colour"/>. The one piece
        /// written as markup, because a Track's thumb cannot be set from a
        /// factory. Without it the part still scrolls, with Windows' bar.
        /// </summary>
        internal static void SlimBar(ScrollViewer scroll, Color colour, Action<string> log)
        {
            const string Bar =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' "
                + "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>"
                + "<Setter Property='Width' Value='12'/><Setter Property='MinWidth' Value='12'/>"
                + "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>"
                + "<Track x:Name='PART_Track' IsDirectionReversed='True' Margin='0,8,4,8'>"
                + "<Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Focusable='False' "
                + "Opacity='0'/></Track.DecreaseRepeatButton>"
                + "<Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Focusable='False' "
                + "Opacity='0'/></Track.IncreaseRepeatButton>"
                + "<Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>"
                + "<Border CornerRadius='4' Background='COLOUR'/>"
                + "</ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track>"
                + "</ControlTemplate></Setter.Value></Setter></Style>";
            try
            {
                var style = (Style)XamlReader.Parse(Bar.Replace("COLOUR", colour.ToString()));
                scroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)] = style;
            }
            catch (Exception ex)
            {
                if (log != null) log("Heron's thin scroll bar could not be made: " + ex.Message);
            }
        }

        // How big the screen is - asked here so that a window can be drawn, and
        // measured, on a small one (tests/Heron.Banner.TestHost). Nothing in
        // the add-in sets it.
        private static Func<Window, Rect> Screen = WorkArea;

        [StructLayout(LayoutKind.Sequential)]
        private struct Box
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Monitor
        {
            public int Size;
            public Box All;
            public Box Work;
            public int Flags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr window, int otherwise);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref Monitor screen);

        /// <summary>
        /// The part of the screen THIS window is on that no taskbar covers, in
        /// the window's own units - so 200 per cent halves it. The main screen's
        /// when Windows will not say.
        /// </summary>
        private static Rect WorkArea(Window window)
        {
            const int Nearest = 2;                               // MONITOR_DEFAULTTONEAREST
            var helper = new WindowInteropHelper(window);
            var source = PresentationSource.FromVisual(window);

            // The owner's screen before this window has a place of its own.
            var which = window.IsLoaded || helper.Owner == IntPtr.Zero ? helper.Handle : helper.Owner;
            if (which == IntPtr.Zero || source == null || source.CompositionTarget == null)
                return SystemParameters.WorkArea;

            var screen = new Monitor { Size = Marshal.SizeOf(typeof(Monitor)) };
            if (!GetMonitorInfo(MonitorFromWindow(which, Nearest), ref screen)) return SystemParameters.WorkArea;

            var toUnits = source.CompositionTarget.TransformFromDevice;
            return new Rect(toUnits.Transform(new Point(screen.Work.Left, screen.Work.Top)),
                            toUnits.Transform(new Point(screen.Work.Right, screen.Work.Bottom)));
        }

        /// <summary>
        /// The ring Windows draws round the button the KEYBOARD is on, and
        /// never for the mouse. Without one a button wears Windows' thin black
        /// dots, which cannot be seen on a dark card - and somebody using Tab in
        /// "Turn Changes on?" could not tell which button Enter would press.
        /// <paramref name="gap"/> below zero draws it outside the button.
        /// </summary>
        internal static Style Ring(Color colour, double radius, double gap)
        {
            var brush = new SolidColorBrush(colour);
            brush.Freeze();
            var ring = new FrameworkElementFactory(typeof(Rectangle));
            ring.SetValue(Shape.StrokeProperty, brush);
            ring.SetValue(Shape.StrokeThicknessProperty, 2.0);
            ring.SetValue(Rectangle.RadiusXProperty, radius);
            ring.SetValue(Rectangle.RadiusYProperty, radius);
            ring.SetValue(FrameworkElement.MarginProperty, new Thickness(gap));
            ring.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
            var style = new Style(typeof(Control));
            style.Setters.Add(new Setter(Control.TemplateProperty,
                new ControlTemplate(typeof(Control)) { VisualTree = ring }));
            return style;
        }

        /// <summary>The strip along the bottom that the action buttons sit in.</summary>
        internal static Border Footer(UIElement content)
        {
            return new Border
            {
                Margin = new Thickness(0, 20, 0, 0),
                Padding = new Thickness(Gutter - 10, 13, Gutter, 13),
                Background = new SolidColorBrush(HeaderColour),
                CornerRadius = new CornerRadius(0, 0, 13, 13),
                Child = content,
            };
        }

        internal static TextBlock Caption(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily(BodyFont),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(TextMuted),
                Margin = new Thickness(2, 15, 0, 0),
            };
        }

        internal static TextBlock Body(string text, Color colour, double size)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily(BodyFont),
                FontSize = size,
                Foreground = new SolidColorBrush(colour),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = size + 7,
            };
        }

        /// <summary>A path or an identifier, in its own inset box.</summary>
        internal static UIElement PathLine(string path)
        {
            return new Border
            {
                Margin = new Thickness(0, 7, 0, 0),
                Padding = new Thickness(14, 10, 14, 10),
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(InsetColour),
                Child = new TextBlock
                {
                    Text = path,
                    FontFamily = new FontFamily(MonoFont),
                    FontSize = 11.5,
                    Foreground = new SolidColorBrush(TextSecondary),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 17,
                },
            };
        }

        internal static Button PrimaryButton(string label, Color fill)
        {
            return new Button
            {
                Content = label,
                FontFamily = new FontFamily(BodyFont),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,

                // Dark text (brand Ink) on a lit button, not white, as the status
                // design does. Both the orange and the
                // amber are light enough that white on them fails to separate
                // at 13px, and the amber is the one that matters - it is the
                // button that grants Heron permission to edit.
                Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x0F, 0x10)),
                Padding = new Thickness(18, 9, 18, 10),
                Margin = new Thickness(9, 0, 0, 0),
                Cursor = Cursors.Hand,
                Template = SolidButtonTemplate(fill),
                FocusVisualStyle = KeyboardRing,
            };
        }

        internal static Button GhostButton(string label)
        {
            return new Button
            {
                Content = label,
                FontFamily = new FontFamily(BodyFont),
                FontSize = 13,
                Foreground = new SolidColorBrush(TextSecondary),
                Padding = new Thickness(16, 9, 16, 10),
                Cursor = Cursors.Hand,
                Template = OutlineButtonTemplate(),
                FocusVisualStyle = KeyboardRing,
            };
        }

        internal static Button FlatButton(string label, double fontSize)
        {
            return new Button
            {
                Content = label,
                Foreground = new SolidColorBrush(TextSecondary),
                FontFamily = new FontFamily(BodyFont),
                FontSize = fontSize,
                Padding = new Thickness(10, 6, 10, 7),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Template = FlatButtonTemplate(Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF), 8),
                FocusVisualStyle = KeyboardRing,
            };
        }

        // ------------------------------------------------------------------
        // Button templates.
        //
        // Written out rather than themed, because Revit's own resources are in
        // scope here and a plain WPF Button inherits a grey 3D chrome that
        // belongs to no decade anybody wants. A ControlTemplate is the only
        // way to be certain what this draws, on every release from 2020 to
        // 2027, without shipping a resource dictionary.
        //
        // The triggers carry a TARGET NAME. A Setter in ControlTemplate.
        // Triggers with no TargetName applies to the templated Button, not to
        // the Border inside it - so a background setter without one silently
        // does nothing, which is the easy mistake here and it is invisible
        // until somebody hovers.
        // ------------------------------------------------------------------

        private const string TemplateRoot = "HeronButtonRoot";

        internal static ControlTemplate SolidButtonTemplate(Color fill)
        {
            var border = TemplateBorder(new SolidColorBrush(fill), 9);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };

            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(UIElement.OpacityProperty, 0.87));
            template.Triggers.Add(hover);

            var pressed = new Trigger
            {
                Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty,
                Value = true,
            };
            pressed.Setters.Add(new Setter(UIElement.OpacityProperty, 0.70));
            template.Triggers.Add(pressed);

            return template;
        }

        internal static ControlTemplate OutlineButtonTemplate()
        {
            var border = TemplateBorder(Brushes.Transparent, 9);
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BorderBrushProperty,
                new SolidColorBrush(Color.FromArgb(0x3A, 0xFF, 0xFF, 0xFF)));

            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };

            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF)), TemplateRoot));
            template.Triggers.Add(hover);

            return template;
        }

        internal static ControlTemplate FlatButtonTemplate(Color hoverColour, double radius)
        {
            var border = TemplateBorder(Brushes.Transparent, radius);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };

            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(hoverColour), TemplateRoot));
            template.Triggers.Add(hover);

            return template;
        }

        /// <summary>
        /// A whole-width row that is a button - a list entry the modeller
        /// clicks. FlatButtonTemplate centres its content; a row must stretch,
        /// or its text floats in the middle and a long name is cut short.
        /// </summary>
        internal static ControlTemplate RowButtonTemplate(Color hoverColour, double radius)
        {
            var border = TemplateBorder(Brushes.Transparent, radius);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            var content = border.FirstChild;
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);

            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(hoverColour), TemplateRoot));
            template.Triggers.Add(hover);

            var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
            focused.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(hoverColour), TemplateRoot));
            template.Triggers.Add(focused);

            return template;
        }

        private static FrameworkElementFactory TemplateBorder(Brush background, double radius)
        {
            var border = new FrameworkElementFactory(typeof(Border), TemplateRoot);
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            border.SetValue(Border.BackgroundProperty, background);
            border.SetValue(Border.PaddingProperty,
                new TemplateBindingExtension(Control.PaddingProperty));

            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);

            return border;
        }
    }
}
