// Heron-Agent:  HERON-REVIT-UI-022
// Heron-Step:   6
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// One switch as the Settings window shows it - D-150. The words and the
    /// delegates; the window decides how it is drawn, and the command that
    /// opens the window decides what each one does.
    /// </summary>
    internal sealed class HeronSetting
    {
        /// <summary>"Changes", "Admin", "Publish", "Ask to Keep", "Companion".</summary>
        internal string Name { get; set; }

        /// <summary>
        /// The words over the card this switch stands in. Switches with the
        /// same words, one after another, share a card. Null is a card with no
        /// words over it.
        /// </summary>
        internal string Group { get; set; }

        /// <summary>The one short line under the name: what ON lets happen.</summary>
        internal Func<string> Line { get; set; }

        /// <summary>The setting as it is NOW, read fresh every time the row is drawn.</summary>
        internal Func<bool> IsOn { get; set; }

        /// <summary>
        /// True for the three padlocks and for Remember my switches (D-253),
        /// whose ON is the state to notice (Error, D-149) and which ask before
        /// they go on. False for Ask to Keep and Ask to Delete, whose ON is the
        /// safe side (Success), and for the Companion, whose ON only shows a
        /// page (Success too).
        /// </summary>
        internal bool OnIsRisky { get; set; }

        /// <summary>The picture beside the name - the padlock the ribbon used to carry.</summary>
        internal Func<string> Icon { get; set; }

        /// <summary>
        /// Runs the switch's own toggle - the same command, and the same
        /// question, as the ribbon button it replaces. Null when it went
        /// through or was declined; otherwise the sentence to show.
        /// </summary>
        internal Func<string> Toggle { get; set; }
    }

    /// <summary>
    /// Heron's Settings window - D-150, the owner's word of 2026-11-07: the four
    /// switches leave the ribbon and live here, each one's state being its own
    /// button. Changes, Admin, Publish and Ask to Keep - and the Companion's,
    /// which joined them on 2026-11-08 (D-150's amendment), so the ribbon's
    /// Companion is one push button with no arrow. Ask to Delete (D-197) and
    /// Remember my switches (D-253) came after.
    ///
    /// KEPT SIMPLE ON PURPOSE - "very simple, understandable": per switch its
    /// padlock picture, its name, ONE short line and the state button, in three
    /// groups that say what each kind is for. The detail the ribbon tooltips
    /// used to carry lives in the question each switch asks on the way to its
    /// risky side, which is unchanged.
    ///
    /// A SWITCH THAT LETS HERON DO MORE IS TOLD APART BY MORE THAN COLOUR: a
    /// warning sign beside its name, on or off, and a line under the rows that
    /// says what the sign means.
    ///
    /// IT DECIDES NOTHING. Pressing a state runs the switch's own command - the
    /// same question on the way on (or, for Ask to Keep, on the way off), the
    /// same "a window that cannot draw is asked again plainly", the same file -
    /// and then every row is read again. One switch's answer can change
    /// another's line, and the note under them (Remember my switches), so all
    /// of them are read again, never just the one pressed.
    ///
    /// ONLY THE ROWS SCROLL. The title, a notice and Close stay where they are,
    /// and the window is never taller than the screen it is on: at 200 per cent
    /// a small laptop has under 400 units of height.
    ///
    /// IT TOUCHES NO REVIT API. It is shown modally from SettingsCommand, so a
    /// toggle it runs is on Revit's own thread, inside that command, exactly as
    /// a ribbon press was. That is also why it is TOLD whether Revit is light.
    /// </summary>
    internal sealed class HeronSettingsWindow
    {
        private const double CardWidth = 590;
        private const double StateWidth = 68;
        private const double StateHeight = 34;
        private const double LeastRows = 120;
        private const int IconSize = 32;

        private const string RiskSign = "\u26A0";
        private const string RiskSignMeans =
            "marks a switch to turn on with care. It asks you first.";

        private readonly IList<HeronSetting> _settings;
        private readonly Func<string> _note;
        private readonly string _word;
        private readonly IconLoader _icons;
        private readonly Look _look;
        private readonly Action<string> _log;
        private readonly List<Row> _rows = new List<Row>();
        private HeronWindowStyle.Shell _shell;
        private ScrollViewer _scroll;
        private TextBlock _noteLine;
        private Border _notice;
        private TextBlock _noticeSign;
        private TextBlock _noticeText;

        // How big the screen is - asked here so a picture of a small one can be taken.
        private Func<Window, Rect> _screen = WorkArea;

        private HeronSettingsWindow(
            IList<HeronSetting> settings, Func<string> note, string word, IconLoader icons, bool light,
            Action<string> log)
        {
            _settings = settings;
            _note = note;
            _word = word;
            _icons = icons;
            _look = light ? Look.Light : Look.Dark;
            _log = log ?? delegate { };
        }

        /// <summary>
        /// Shows the window until it is closed. FALSE when it could not be
        /// shown at all, so the caller can say so some other way.
        ///
        /// <paramref name="note"/> is the line under the rows, asked again after
        /// every press. <paramref name="word"/> is something the modeller has
        /// not been told yet: it stands in the notice until the first press.
        /// Null for nothing. <paramref name="light"/> draws the window on the
        /// brand's light background, for a Revit that is light itself.
        /// </summary>
        internal static bool Show(
            IList<HeronSetting> settings, Func<string> note, string word, IconLoader icons, bool light,
            Action<string> log)
        {
            if (settings == null) return false;
            var window = new HeronSettingsWindow(settings, note, word, icons, light, log);
            try
            {
                window.Build();
                window._log("Settings window opened.");
                // ShowModal, so the question a switch asks is owned by this
                // window and opens in front of it - row 5b-2019.
                HeronWindowStyle.ShowModal(window._shell, window._log);
                return true;
            }
            catch (Exception ex)
            {
                window._log("The Settings window failed to open: " + ex);
                return false;
            }
        }

        private void Build()
        {
            var body = new StackPanel();
            body.Children.Add(Rows());
            body.Children.Add(Notice());
            body.Children.Add(Footer());

            _shell = HeronWindowStyle.Build(
                "Settings", CardWidth, body, HeronWindowStyle.AccentColour,
                delegate { _shell.Close(_log); },
                _log);

            Dress(_shell.Window.Content as DependencyObject, body);
            Say(_word, HeronWindowStyle.WarnColour);
            Refresh();

            // THE SCREEN IS KNOWN ONCE WINDOWS HAS MADE THE WINDOW, and its
            // height must be settled before the first drawing.
            _shell.Window.SourceInitialized += delegate { FitToScreen(); };
            _shell.Window.Loaded += delegate { FitToScreen(); };
        }

        // ------------------------------------------------------------------
        // The rows, in their groups
        // ------------------------------------------------------------------

        private UIElement Rows()
        {
            var all = new StackPanel { Margin = new Thickness(HeronWindowStyle.Gutter, 0, HeronWindowStyle.Gutter, 4) };
            StackPanel card = null;
            string group = null;
            foreach (var setting in _settings)
            {
                if (card == null || !string.Equals(group, setting.Group, StringComparison.Ordinal))
                {
                    group = setting.Group;
                    card = new StackPanel();
                    all.Children.Add(Heading(group));
                    all.Children.Add(new Border
                    {
                        Padding = new Thickness(14, 3, 12, 3),
                        CornerRadius = new CornerRadius(10),
                        Background = Brush(_look.Inset),
                        BorderThickness = new Thickness(1),
                        BorderBrush = Brush(_look.Line),
                        Child = card,
                    });
                }
                else
                {
                    card.Children.Add(new Border { Height = 1, Background = Brush(_look.Line) });
                }
                var row = new Row(this, setting);
                _rows.Add(row);
                card.Children.Add(row.Element);
            }

            var sign = HeronWindowStyle.Body("", _look.Quiet, 12);
            sign.Margin = new Thickness(2, 12, 0, 0);
            sign.Inlines.Add(new Run(RiskSign + "  ") { Foreground = Brush(_look.Text) });
            sign.Inlines.Add(new Run(RiskSignMeans));
            all.Children.Add(sign);

            _noteLine = HeronWindowStyle.Body("", _look.Quiet, 12);
            _noteLine.Margin = new Thickness(2, 4, 0, 0);
            all.Children.Add(_noteLine);

            _scroll = new ScrollViewer
            {
                Content = all,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,

                // Tab goes from switch to switch, and a switch it reaches
                // scrolls itself into sight; the list is not a stop of its own.
                Focusable = false,
            };
            SlimBar();
            return _scroll;
        }

        /// <summary>
        /// A thin scroll bar in this window's look: Windows' own is a white
        /// strip down a dark card. The one piece written as markup, because a
        /// Track's thumb cannot be set from a factory. Without it the list
        /// still scrolls, with Windows' bar.
        /// </summary>
        private void SlimBar()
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
                var style = (Style)XamlReader.Parse(Bar.Replace("COLOUR", _look.Edge.ToString()));
                _scroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)] = style;
            }
            catch (Exception ex)
            {
                _log("Settings: the thin scroll bar could not be made: " + ex.Message);
            }
        }

        private UIElement Heading(string text)
        {
            return new TextBlock
            {
                Text = text ?? "",
                FontFamily = new FontFamily(HeronWindowStyle.BodyFont),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brush(_look.Text),
                Margin = new Thickness(2, 12, 0, 5),
                Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible,
            };
        }

        /// <summary>
        /// One switch: picture, name, line and state. Made once and CHANGED IN
        /// PLACE after a press - drawn afresh, the row would lose the keyboard's
        /// place, and Tab would start again from the top.
        /// </summary>
        private sealed class Row
        {
            private readonly HeronSettingsWindow _window;
            private readonly HeronSetting _setting;
            private readonly Image _picture;
            private readonly TextBlock _line;
            private readonly Button _state;
            private readonly Run _sign;

            internal UIElement Element { get; private set; }

            internal Row(HeronSettingsWindow window, HeronSetting setting)
            {
                _window = window;
                _setting = setting;
                var look = window._look;

                _picture = new Image
                {
                    Width = IconSize,
                    Height = IconSize,
                    Margin = new Thickness(0, 0, 12, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                };

                var name = new TextBlock
                {
                    FontFamily = new FontFamily(HeronWindowStyle.BodyFont),
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brush(look.Strong),
                };
                name.Inlines.Add(new Run(setting.Name));
                if (setting.OnIsRisky)
                {
                    _sign = new Run("  " + RiskSign) { FontSize = 12, FontWeight = FontWeights.Normal };
                    name.Inlines.Add(_sign);
                }

                _line = HeronWindowStyle.Body("", look.Text, 12);
                _line.Margin = new Thickness(0, 1, 0, 0);

                var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                words.Children.Add(name);
                words.Children.Add(_line);

                // THE STATE IS THE BUTTON. Lit when on - Error for a switch
                // that lets Heron do more, Success for the rest - and an
                // outline when off. The word is on it either way.
                _state = new Button
                {
                    FontFamily = new FontFamily(HeronWindowStyle.BodyFont),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Width = StateWidth,
                    Height = StateHeight,
                    Padding = new Thickness(0, 0, 0, 1),
                    Margin = new Thickness(14, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand,
                    FocusVisualStyle = look.Ring,
                };
                _state.Click += delegate { _window.Press(_setting); };

                var row = new Grid { Margin = new Thickness(0, 7, 0, 8) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                Grid.SetColumn(_picture, 0);
                Grid.SetColumn(words, 1);
                Grid.SetColumn(_state, 2);
                row.Children.Add(_picture);
                row.Children.Add(words);
                row.Children.Add(_state);
                Element = row;
            }

            /// <summary>The setting read again, and the row said and coloured to match.</summary>
            internal void Refresh()
            {
                bool on;
                try { on = _setting.IsOn(); }
                catch (Exception ex)
                {
                    _window._log("Settings: " + _setting.Name + " could not be read: " + ex.Message);
                    on = false;
                }

                var look = _window._look;
                BitmapSource icon = null;

                // Twice the size it is shown at, so it is sharp at 200 per cent.
                try { icon = _window._icons == null ? null : _window._icons.LoadSized(_setting.Icon(), IconSize * 2); }
                catch (Exception) { /* a row with no picture still works */ }
                _picture.Source = icon;

                var line = SafeLine(_setting);
                _line.Text = line;
                if (_sign != null) _sign.Foreground = Brush(on ? HeronWindowStyle.DangerColour : look.Quiet);

                _state.Content = on ? "ON" : "OFF";
                _state.Foreground = Brush(on ? HeronWindowStyle.HeaderColour : look.Text);
                _state.Template = !on
                    ? StateTemplate(Colors.Transparent, look.Edge, look.Hover)
                    : Lit(_setting.OnIsRisky ? HeronWindowStyle.DangerColour : HeronWindowStyle.SafeColour);
                _state.ToolTip = "Click to turn " + _setting.Name + (on ? " off" : " on");

                // For a screen reader, which sees neither the row nor its colour.
                AutomationProperties.SetName(_state, _setting.Name + ", " + (on ? "on" : "off"));
                AutomationProperties.SetHelpText(_state, line);
            }
        }

        private void Refresh()
        {
            foreach (var row in _rows) row.Refresh();
            try { _noteLine.Text = _note == null ? "" : _note() ?? ""; }
            catch (Exception ex)
            {
                _log("Settings: the note under the switches could not be written: " + ex.Message);
                _noteLine.Text = "";
            }
        }

        /// <summary>The setting as it is now; null when it cannot be read.</summary>
        private static bool? SafeIsOn(HeronSetting setting)
        {
            try { return setting.IsOn(); }
            catch (Exception) { return null; }
        }

        private static string SafeLine(HeronSetting setting)
        {
            try { return setting.Line(); }
            catch (Exception) { return ""; }
        }

        private void Press(HeronSetting setting)
        {
            var before = SafeIsOn(setting);
            string problem;
            try { problem = setting.Toggle(); }
            catch (Exception ex)
            {
                _log("Settings: " + setting.Name + " toggle threw: " + ex);
                problem = "Could not change " + setting.Name + ", so it is as it was. " + ex.Message;
            }

            // A PRESS THAT CHANGED NOTHING IS SAID - row 5b-2019. Its question
            // was closed without the answer that changes it - Esc, the X,
            // Leave off - or the switch is held off. Before this, the row
            // simply drew OFF again, and on Revit 2024 a modeller who believed
            // Changes was on found out only when two changes were refused.
            // Warning, not Error: nothing went wrong, and nothing changed.
            var notice = problem;
            var colour = HeronWindowStyle.DangerColour;
            if (string.IsNullOrEmpty(problem) && before.HasValue && SafeIsOn(setting) == before)
            {
                var state = before.Value ? "ON" : "OFF";
                notice = setting.Name + " is still " + state + " - nothing changed. To change it, press "
                       + state + " again and answer the question that opens in front of this window.";
                colour = HeronWindowStyle.WarnColour;
                _log("Settings: " + setting.Name + " pressed; still " + (before.Value ? "on" : "off") + ".");
            }

            Say(notice, colour);

            // Every row again, from the settings read back - one answer can
            // change another switch's line.
            Refresh();
            FitToScreen();
        }

        // ------------------------------------------------------------------
        // The notice and the footer, which never scroll out of sight
        // ------------------------------------------------------------------

        private void Say(string notice, Color colour)
        {
            _noticeText.Text = notice ?? "";
            _noticeSign.Foreground = Brush(colour);
            _notice.BorderBrush = Brush(colour);
            _notice.Visibility = string.IsNullOrEmpty(notice) ? Visibility.Collapsed : Visibility.Visible;
        }

        private UIElement Notice()
        {
            // THE WORDS IN THE TEXT COLOUR, the meaning in the edge and the
            // sign: Warning's amber cannot be read as text on Mist.
            _noticeSign = new TextBlock
            {
                Text = RiskSign,
                FontSize = 14,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Top,
            };
            _noticeText = HeronWindowStyle.Body("", _look.Strong, 12);

            var line = new DockPanel();
            DockPanel.SetDock(_noticeSign, Dock.Left);
            line.Children.Add(_noticeSign);
            line.Children.Add(_noticeText);

            _notice = new Border
            {
                Margin = new Thickness(HeronWindowStyle.Gutter, 12, HeronWindowStyle.Gutter, 0),
                Padding = new Thickness(12, 9, 12, 10),
                BorderThickness = new Thickness(3, 0, 0, 0),
                Background = Brush(_look.Inset),
                Child = line,
                Visibility = Visibility.Collapsed,
            };
            return _notice;
        }

        private UIElement Footer()
        {
            var close = new Button
            {
                Content = "Close",
                FontFamily = new FontFamily(HeronWindowStyle.BodyFont),
                FontSize = 13,
                Foreground = Brush(_look.Text),
                Padding = new Thickness(18, 7, 18, 8),
                Cursor = Cursors.Hand,
                Template = StateTemplate(Colors.Transparent, _look.Edge, _look.Hover),
                FocusVisualStyle = _look.Ring,
            };
            close.Click += delegate { _shell.Close(_log); };

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            buttons.Children.Add(close);
            var footer = HeronWindowStyle.Footer(buttons);
            footer.Margin = new Thickness(0, 12, 0, 0);
            footer.Padding = new Thickness(HeronWindowStyle.Gutter, 10, HeronWindowStyle.Gutter, 10);
            footer.Background = Brush(_look.Bar);
            return footer;
        }

        // ------------------------------------------------------------------
        // Never larger than the screen
        // ------------------------------------------------------------------

        /// <summary>
        /// The rows get what the screen has left once the title, a notice and
        /// Close are drawn, and scroll inside it. A notice that opens under a
        /// window already at the bottom of the screen lifts the window.
        /// </summary>
        private void FitToScreen()
        {
            try
            {
                var window = _shell.Window;
                var content = window.Content as UIElement;
                if (content == null) return;

                var screen = _screen(window);
                _scroll.MaxHeight = double.PositiveInfinity;
                content.Measure(new Size(window.Width, double.PositiveInfinity));
                var rest = content.DesiredSize.Height - _scroll.DesiredSize.Height;
                _scroll.MaxHeight = Math.Max(LeastRows, screen.Height - rest);

                if (!window.IsLoaded) return;
                window.UpdateLayout();
                if (window.Top + window.ActualHeight > screen.Bottom)
                    window.Top = Math.Max(screen.Top, screen.Bottom - window.ActualHeight);
                if (window.Top < screen.Top) window.Top = screen.Top;
            }
            catch (Exception ex)
            {
                // The window is still whole; it may only be taller than it should.
                _log("Settings: the window could not be fitted to the screen: " + ex.Message);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Box
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Screen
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
        private static extern bool GetMonitorInfo(IntPtr monitor, ref Screen screen);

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

            var screen = new Screen { Size = Marshal.SizeOf(typeof(Screen)) };
            if (!GetMonitorInfo(MonitorFromWindow(which, Nearest), ref screen)) return SystemParameters.WorkArea;

            var toUnits = source.CompositionTarget.TransformFromDevice;
            return new Rect(toUnits.Transform(new Point(screen.Work.Left, screen.Work.Top)),
                            toUnits.Transform(new Point(screen.Work.Right, screen.Work.Bottom)));
        }

        // ------------------------------------------------------------------
        // Light and dark, from the brand's table and nothing else (D-149)
        // ------------------------------------------------------------------

        /// <summary>
        /// The brand on its two backgrounds. Dark is what every Heron window
        /// wears; light is Ink on Mist, with White for a card. Quiet text is a
        /// step stronger on light: Ink at 55 per cent is too faint to read on
        /// Mist at this size.
        /// </summary>
        private sealed class Look
        {
            internal static readonly Look Dark = new Look
            {
                Card = HeronWindowStyle.CardColour,
                Bar = HeronWindowStyle.HeaderColour,
                Inset = HeronWindowStyle.InsetColour,
                Strong = HeronWindowStyle.TextPrimary,
                Text = HeronWindowStyle.TextSecondary,
                Quiet = HeronWindowStyle.TextMuted,
                Line = Color.FromArgb(0x24, 0xF7, 0xF5, 0xF2),
                Edge = Color.FromArgb(0x5C, 0xF7, 0xF5, 0xF2),
                Hover = Color.FromArgb(0x14, 0xF7, 0xF5, 0xF2),
                Ring = RingStyle(HeronWindowStyle.AccentColour),
            };

            internal static readonly Look Light = new Look
            {
                Card = Color.FromRgb(0xF7, 0xF5, 0xF2),
                Bar = Color.FromRgb(0xFF, 0xFF, 0xFF),
                Inset = Color.FromRgb(0xFF, 0xFF, 0xFF),
                Strong = Color.FromArgb(0xEB, 0x0F, 0x0F, 0x10),
                Text = Color.FromArgb(0xB8, 0x0F, 0x0F, 0x10),
                Quiet = Color.FromArgb(0xB8, 0x0F, 0x0F, 0x10),
                Line = Color.FromArgb(0x24, 0x0F, 0x0F, 0x10),
                Edge = Color.FromArgb(0x8C, 0x0F, 0x0F, 0x10),
                Hover = Color.FromArgb(0x14, 0x0F, 0x0F, 0x10),

                // Not Accent: orange on White is under the 3 to 1 a mark needs.
                Ring = RingStyle(Color.FromRgb(0x0F, 0x0F, 0x10)),
            };

            internal Color Card, Bar, Inset, Strong, Text, Quiet, Line, Edge, Hover;
            internal Style Ring;

            /// <summary>The ring Windows draws round the button the KEYBOARD is on, and never for the mouse.</summary>
            private static Style RingStyle(Color colour)
            {
                var ring = new FrameworkElementFactory(typeof(Rectangle));
                ring.SetValue(Shape.StrokeProperty, Brush(colour));
                ring.SetValue(Shape.StrokeThicknessProperty, 2.0);
                ring.SetValue(Rectangle.RadiusXProperty, 11.0);
                ring.SetValue(Rectangle.RadiusYProperty, 11.0);
                ring.SetValue(FrameworkElement.MarginProperty, new Thickness(-4));
                ring.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
                var style = new Style(typeof(Control));
                style.Setters.Add(new Setter(Control.TemplateProperty,
                    new ControlTemplate(typeof(Control)) { VisualTree = ring }));
                return style;
            }
        }

        /// <summary>
        /// The part HeronWindowStyle draws - card, title bar, X - in this
        /// window's look. That file draws dark and is every Heron window's, so
        /// its colours are changed here, on this window alone. The body is left
        /// out: it was drawn in the look already.
        /// </summary>
        private void Dress(DependencyObject element, UIElement body)
        {
            if (element == null || ReferenceEquals(element, body)) return;

            var border = element as Border;
            if (border != null)
            {
                border.Background = Swap(border.Background);
                border.BorderBrush = ReferenceEquals(_look, Look.Light) && border.BorderBrush != null
                    ? Brush(_look.Line) : border.BorderBrush;
            }
            var run = element as Run;
            if (run != null) run.Foreground = Swap(run.Foreground);

            var x = element as Button;
            if (x != null)
            {
                x.Foreground = Swap(x.Foreground);
                x.Template = HeronWindowStyle.FlatButtonTemplate(_look.Hover, 7);
                x.FocusVisualStyle = _look.Ring;
                x.ToolTip = "Close";
                AutomationProperties.SetName(x, "Close Heron's Settings");

                // LAST for Tab, though it is drawn first: the first stop is the
                // first switch.
                x.TabIndex = int.MaxValue;
                KeyboardNavigation.SetTabIndex(body, 0);
                KeyboardNavigation.SetTabNavigation(body, KeyboardNavigationMode.Local);
                return;
            }
            foreach (var child in LogicalTreeHelper.GetChildren(element))
                Dress(child as DependencyObject, body);
        }

        private Brush Swap(Brush brush)
        {
            var solid = brush as SolidColorBrush;
            if (solid == null) return brush;
            var from = Look.Dark;
            if (solid.Color == from.Card) return Brush(_look.Card);
            if (solid.Color == from.Bar) return Brush(_look.Bar);
            if (solid.Color == from.Strong) return Brush(_look.Strong);
            if (solid.Color == from.Text) return Brush(_look.Text);
            if (solid.Color == from.Quiet) return Brush(_look.Quiet);
            return brush;
        }

        private static SolidColorBrush Brush(Color colour)
        {
            var brush = new SolidColorBrush(colour);
            brush.Freeze();
            return brush;
        }

        private static ControlTemplate Lit(Color fill)
        {
            return HeronWindowStyle.SolidButtonTemplate(fill);
        }

        /// <summary>
        /// An outlined button in this window's look. HeronWindowStyle's own is
        /// drawn in White, which cannot be seen on a light card. The setter
        /// names its target for the reason written there.
        /// </summary>
        private static ControlTemplate StateTemplate(Color fill, Color edge, Color hover)
        {
            const string Root = "HeronStateRoot";
            var border = new FrameworkElementFactory(typeof(Border), Root);
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
            border.SetValue(Border.BackgroundProperty, Brush(fill));
            border.SetValue(Border.BorderBrushProperty, Brush(edge));
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

            var words = new FrameworkElementFactory(typeof(ContentPresenter));
            words.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            words.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(words);

            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            over.Setters.Add(new Setter(Border.BackgroundProperty, Brush(hover), Root));
            template.Triggers.Add(over);
            return template;
        }
    }
}
