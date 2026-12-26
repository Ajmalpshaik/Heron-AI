// Heron-Agent:  HERON-INS-ORC-001
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Heron.Installer.App
{
    /// <summary>
    /// The installer window - one window, one list, two buttons.
    ///
    /// IT DECIDES NOTHING. Every rule about what a modeller is offered lives
    /// in InstallerScreen, which runs against a fake Revit on a machine with
    /// no Windows. This reads that model and draws it. If a rule ever appears
    /// in this file it has left the only place it could be checked.
    ///
    /// WPF, so it cannot be drawn where Heron is developed. It has been drawn
    /// and used on the owner's PC, first on 2026-09-21 -
    /// docs/needs-checking/group-ab.md; platform/README.md has the runs since.
    ///
    /// THE BRAND'S LOOK SINCE 2026-11-07 (D-149): the Heron logo at the top
    /// over a line of the brand's orange, Mist for the page, Ink for the
    /// words, the orange Install button and a quiet Close, the heron as the
    /// window's and the program's icon. The colours are the palette's own
    /// values, kept here because this project may reference neither the
    /// add-in nor Heron.Core; docs/brand/README.md holds the table. What it
    /// draws, and every rule behind it, is unchanged.
    /// </summary>
    public sealed class InstallerWindow : Window
    {
        // THE BRAND'S COLOURS - docs/brand/README.md, D-149.
        private static readonly Color Ink = Color.FromRgb(0x0F, 0x0F, 0x10);
        private static readonly Color Mist = Color.FromRgb(0xF7, 0xF5, 0xF2);
        private static readonly Color Accent = Color.FromRgb(0xFD, 0x64, 0x1A);
        private static readonly Color AccentLight = Color.FromRgb(0xFF, 0x9A, 0x5C);
        private static readonly Color White = Color.FromRgb(0xFF, 0xFF, 0xFF);

        private static Color At(Color colour, byte alpha)
        {
            return Color.FromArgb(alpha, colour.R, colour.G, colour.B);
        }

        private readonly InstallerScreen _screen;
        private readonly Dictionary<string, CheckBox> _productTicks =
            new Dictionary<string, CheckBox>(StringComparer.Ordinal);
        private readonly Dictionary<string, CheckBox> _releaseTicks =
            new Dictionary<string, CheckBox>(StringComparer.Ordinal);

        private readonly Button _install;
        private readonly Button _remove;      // null unless drawn - see OnRemove
        private readonly TextBlock _report;
        private readonly TextBlock _closeRevitFirst;
        private readonly ScrollViewer _scroll;
        private bool _closed;
        private bool _windowsIsEnding;

        /// <summary>
        /// Raised when Install is pressed, with what to install, where, and
        /// what to REMOVE. The window never installs and never deletes.
        ///
        /// THE THIRD ARGUMENT IS WHY THIS SIGNATURE CHANGED - R-21. Uninstall
        /// is this same window: a product that is on the machine and is no
        /// longer ticked comes off. What that list contains is
        /// InstallerScreen.ToRemove's decision, and it is confirmed with the
        /// user before this event is raised at all.
        /// </summary>
        public event Action<IReadOnlyList<string>, IReadOnlyList<string>,
                            IReadOnlyList<InstallStep>> InstallPressed;

        private readonly CheckBox _python;
        private readonly CheckBox _claude;    // null unless offered - see the constructor

        /// <summary>Whether "Set up Heron's AI side" is ticked. Read on the window's thread.</summary>
        public bool SetUpAiSide { get { return _python.IsChecked == true; } }

        /// <summary>Whether "Add Heron to Claude Code" is offered and ticked.</summary>
        public bool AddToClaude { get { return _claude != null && _claude.IsChecked == true; } }

        /// <param name="location">Where the files go, as
        /// InstallerScreen.InstallLocation read it from Heron's folder list.</param>
        public InstallerWindow(InstallerScreen screen, string version, string location,
                               bool offerClaude, string developerWarning)
        {
            if (screen == null) throw new ArgumentNullException("screen");
            _screen = screen;

            Title = "Heron Installer" + (string.IsNullOrEmpty(version) ? "" : "   " + version);
            Width = 620;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.CanMinimize;
            Background = new SolidColorBrush(Mist);
            Foreground = new SolidColorBrush(Ink);
            FontFamily = new FontFamily("Segoe UI");
            Icon = Picture("Heron.ico");

            var page = new StackPanel { Margin = new Thickness(22, 16, 22, 0) };
            page.Children.Add(Masthead(version));

            page.Children.Add(Heading("Revit versions found on this PC"));
            page.Children.Add(ReleaseList());

            page.Children.Add(Heading("Products"));
            page.Children.Add(ProductList());

            // ONE LINE, with the folder on hover - the owner's word of
            // 2026-11-07, "make it simple".
            page.Children.Add(Heading("Install location"));
            var where = Quiet("For your Windows user only - no administrator needed.");
            where.ToolTip = location + "  " + InstallerScreen.InstallLocationNote;
            page.Children.Add(where);

            // WHAT INSTALL ALSO DOES, BEFORE IT IS PRESSED - Q-39. Pressing
            // Install after reading this is the asking; the sentence is
            // PythonSetup's, so it says what PythonSetup really does.
            // SHORT, with the whole sentence on hover - the owner's word of
            // 2026-11-07, "make it simple". The short line still says what
            // Install also does and what it needs, so pressing Install after
            // reading it is still the asking (Q-39).
            //
            // A TICK SINCE 2026-11-16 (D-167, appended): the Setup opens this
            // window, and the Setup's two ticks came with it, both ON - the
            // owner's word. Unticked is heron-install's --no-python. What the
            // tick means is still the sentence on hover, PythonSetup's own; the
            // window only says whether it was ticked, and Program decides.
            page.Children.Add(Heading("Heron's AI side"));
            _python = Tick("Set up Heron's AI side too. Needs Python 3." + PythonSetup.OldestMinor +
                           " to 3." + PythonSetup.NewestMinor + " and the internet once.");
            _python.ToolTip = PythonSetup.WhatInstallAlsoDoes;
            page.Children.Add(_python);

            // HERON INTO CLAUDE CODE - only when the Setup opened this window
            // (Program says which). The words are ClaudeCodeEntry's, the doing
            // is Program's, after an install that worked.
            if (offerClaude)
            {
                _claude = Tick(ClaudeCodeEntry.TickWords);
                _claude.ToolTip = ClaudeCodeEntry.WhatTheTickDoes;
                page.Children.Add(_claude);
            }

            // A DEVELOPER'S PC - the line is DeveloperCopy's, and Program says
            // whether there is one. Drawn before Install, because pressing it
            // replaces the developer's add-in in Revit.
            if (developerWarning != null)
                page.Children.Add(Notice(developerWarning));

            // BEFORE Install, never after it fails - Stage 4 item 6. Kept, so
            // it can be drawn again once what is open has changed - 5b-1068.
            _closeRevitFirst = Notice(screen.CloseRevitFirst);
            page.Children.Add(_closeRevitFirst);

            if (screen.NothingFound != null)
                page.Children.Add(Notice(screen.NothingFound));

            _report = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 12, 0, 0),
            };
            page.Children.Add(_report);

            _install = new Button
            {
                Content = "Install",
                Width = 120,
                Height = 34,
                Margin = new Thickness(0, 0, 10, 0),
                IsEnabled = screen.AnythingToOffer,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink),
                Cursor = Cursors.Hand,
                Template = ButtonTemplate(Accent, AccentLight, null),
            };
            _install.Click += OnInstall;

            var close = new Button
            {
                Content = "Close",
                Width = 120,
                Height = 34,
                Foreground = new SolidColorBrush(Ink),
                Cursor = Cursors.Hand,
                Template = ButtonTemplate(Colors.Transparent, At(Ink, 0x0F), At(Ink, 0x40)),
            };
            close.Click += delegate { Close(); };

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(22, 18, 22, 20),
            };

            // REMOVE HERON, quiet like Close - only with no tick boxes, and
            // only when there is something here to take off. OnRemove.
            if (screen.OneChoice && screen.AnythingInstalled)
            {
                _remove = new Button
                {
                    Content = "Remove Heron",
                    Width = 120,
                    Height = 34,
                    Margin = new Thickness(0, 0, 10, 0),
                    Foreground = new SolidColorBrush(Ink),
                    Cursor = Cursors.Hand,
                    ToolTip = "Takes Heron out of every Revit on this PC. It asks first.",
                    Template = ButtonTemplate(Colors.Transparent, At(Ink, 0x0F), At(Ink, 0x40)),
                };
                _remove.Click += OnRemove;
                buttons.Children.Add(_remove);
            }

            buttons.Children.Add(_install);
            buttons.Children.Add(close);

            // THE BUTTONS STAY PUT AND THE PAGE SCROLLS ABOVE THEM - row
            // 5b-2379. Inside the page, a report longer than the screen took
            // Close and Install down with it.
            _scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = page,
            };
            var frame = new DockPanel();
            DockPanel.SetDock(buttons, Dock.Bottom);
            frame.Children.Add(buttons);
            frame.Children.Add(_scroll);
            Content = frame;

            Loaded += delegate { KeepInside(); };
            SizeChanged += delegate { KeepInside(); };
            Closed += delegate { _closed = true; };
        }

        /// <summary>
        /// The engine is about to touch the first file - its OnStarting. False
        /// when the window has already gone: he closed it while it was waiting,
        /// so the run must not begin.
        /// </summary>
        public bool Started(bool onlyRemoving)
        {
            if (_closed) return false;
            _screen.RunStarted(onlyRemoving);
            _report.Text = _screen.WorkingLine;
            return true;
        }

        /// <summary>Everything the press asked for is over, the report included.</summary>
        public void Finished()
        {
            _screen.RunEnded();
        }

        /// <summary>
        /// Windows is shutting down or signing out. No question then: nobody
        /// may be there, and a window that waits for an answer holds Windows up.
        /// </summary>
        public void WindowsIsEnding()
        {
            _windowsIsEnding = true;
        }

        /// <summary>
        /// ONE QUESTION BEFORE A RUN IS CUT SHORT - Close, the X and Alt+F4
        /// alike. Whether there is one, and its words, are InstallerScreen's;
        /// while the window only waits for Revit there is none. Yes closes it.
        /// </summary>
        protected override void OnClosing(CancelEventArgs e)
        {
            var question = _windowsIsEnding ? null : _screen.StopQuestion;
            if (question != null)
            {
                e.Cancel = MessageBox.Show(this, question, "Heron Installer",
                                           MessageBoxButton.YesNo,
                                           MessageBoxImage.Warning,
                                           MessageBoxResult.No) != MessageBoxResult.Yes;
            }
            base.OnClosing(e);
        }

        // ------------------------------------------------------------ screen

        /// <summary>
        /// Never taller than the screen it is on, and all of it on that screen.
        /// It was placed once and then grew downward with its report, so the
        /// buttons could end past the edge - row 5b-2379. Where the top goes is
        /// InstallerScreen.TopInside's; this reads the screen and moves it.
        /// </summary>
        private void KeepInside()
        {
            if (!IsLoaded || WindowState != WindowState.Normal) return;
            var work = WorkArea();
            if (MaxHeight != work.Height) MaxHeight = work.Height;
            var top = InstallerScreen.TopInside(Top, Math.Min(ActualHeight, work.Height),
                                                work.Top, work.Bottom);
            if (top != Top) Top = top;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Box
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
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
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo screen);

        /// <summary>
        /// The part of the screen THIS window is on that no taskbar covers, in
        /// the window's own units - 200 per cent halves it. The main screen's
        /// when Windows will not say. The add-in's Settings window reads it the
        /// same way; this project may not reference the add-in.
        /// </summary>
        private Rect WorkArea()
        {
            const int Nearest = 2;                               // MONITOR_DEFAULTTONEAREST
            var handle = new WindowInteropHelper(this).Handle;
            var source = PresentationSource.FromVisual(this);
            if (handle == IntPtr.Zero || source == null || source.CompositionTarget == null)
                return SystemParameters.WorkArea;

            var screen = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            if (!GetMonitorInfo(MonitorFromWindow(handle, Nearest), ref screen))
                return SystemParameters.WorkArea;

            var toUnits = source.CompositionTarget.TransformFromDevice;
            return new Rect(toUnits.Transform(new Point(screen.Work.Left, screen.Work.Top)),
                            toUnits.Transform(new Point(screen.Work.Right, screen.Work.Bottom)));
        }

        /// <summary>
        /// Said while the engine waits for a Revit to be closed.
        ///
        /// A SILENT WAIT IS INDISTINGUISHABLE FROM A HANG, and the one thing
        /// the user has to do - close Revit - is the one thing they will not
        /// think of unless the window says it while they are looking at it.
        /// </summary>
        public void Waiting(string why)
        {
            _report.Text = why;
        }

        /// <summary>
        /// The line above the report, drawn again from the screen - row
        /// 5b-1068. Drawn only once, it still said Revit 2026 was open after
        /// Revit had closed and the install had finished. What it says is
        /// InstallerScreen's; this only draws it.
        /// </summary>
        public void RedrawCloseRevitFirst()
        {
            _closeRevitFirst.Text = _screen.CloseRevitFirst ?? "";
        }

        /// <summary>
        /// One more line under the report - what adding Heron to Claude Code
        /// came to, said after the report because it runs after it. The words
        /// are the caller's; the window adds nothing to them.
        /// </summary>
        public void AlsoSay(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            _report.Text = string.IsNullOrEmpty(_report.Text)
                ? line
                : _report.Text + Environment.NewLine + Environment.NewLine + line;
            _scroll.ScrollToEnd();
        }

        /// <summary>
        /// Told what happened, once the engine - and Heron's Python side, when
        /// it ran - has finished. `python` is PythonSetup's own lines, empty
        /// when it did not run; the window adds nothing to them.
        /// </summary>
        public void Report(InstallReport report, IReadOnlyList<string> python)
        {
            if (report == null) return;

            var lines = new List<string>();
            if (report.Abandoned) lines.Add(report.AbandonedBecause);
            foreach (var result in report.Results) lines.Add(result.Message);
            if (report.Removed > 0)
                lines.Add("Restart Revit so the removed products stop loading.");
            foreach (var skipped in report.Skipped) lines.Add(skipped.Explanation);
            if (python != null) lines.AddRange(python);

            _report.Text = lines.Count == 0
                ? "Nothing was installed."
                : string.Join(Environment.NewLine, lines.ToArray());

            // THE REPORT IS THE LAST THING ON THE PAGE, so on a page longer
            // than the screen it is the part that would be out of sight.
            _scroll.ScrollToEnd();

            // PUT THE BUTTON BACK. An install that failed - a bad download,
            // a folder something still had open - is one the user should be
            // able to try again after fixing it. Leaving Install greyed
            // forces them to close the window and start over, and looks like
            // Heron has decided they are finished.
            _install.IsEnabled = _screen.AnythingToOffer;

            // BUT NOT REMOVE AFTER IT WORKED: the screen was read when the
            // window opened, so a second press asked to remove what had gone.
            // Installing again puts the button back.
            if (_remove != null) _remove.IsEnabled = report.Removed == 0 || report.Failed > 0;
        }

        // ------------------------------------------------------------ parts
        private UIElement ReleaseList()
        {
            var panel = new WrapPanel { Margin = new Thickness(12, 4, 0, 0) };

            foreach (var release in _screen.Releases)
            {
                var tick = new CheckBox
                {
                    Content = "Revit " + release.Release,
                    IsChecked = release.Chosen,
                    Margin = new Thickness(0, 4, 24, 4),
                    MinWidth = 120,

                    // GREYED WHEN THERE IS NOTHING TO PUT IN IT - R-10, and
                    // the screen model decided it, not this file. A release
                    // with no build on the PC could be ticked until
                    // 2026-09-21, and the only way to find out was to press
                    // Install and read the refusal.
                    IsEnabled = release.CanBeTicked,
                    ToolTip = release.WhyNot,
                };

                // AND A TOOLTIP ON A DISABLED CONTROL DOES NOT SHOW, which is
                // WPF's documented default and not a bug to be worked around:
                // ToolTipService.ShowOnDisabled is false unless somebody says
                // otherwise, so the line above would be invisible on exactly
                // the boxes it is for.
                //
                // NOT SEEN, AND SAID SO. This is read from the documentation,
                // not from a window - nothing here has been drawn. The
                // sentence printed under the list is what actually carries
                // R-10 either way; this only makes the tooltip agree with it.
                ToolTipService.SetShowOnDisabled(tick, true);

                _releaseTicks[release.Release] = tick;
                panel.Children.Add(tick);
            }

            if (_screen.Releases.Count == 0)
                panel.Children.Add(Quiet("None."));

            // THE REASONS GO UNDER THE WHOLE ROW, not beside each box. The
            // ticks sit in a WrapPanel so they flow across the window, and a
            // sentence dropped into that flow would land wherever the wrap put
            // it - next to the wrong release as soon as somebody has four
            // Revits. So the boxes wrap and the reasons are listed below them,
            // each naming its own release.
            //
            // PRINTED, NOT ONLY IN THE TOOLTIP. The tooltip above is for
            // somebody who hovers; R-10 is about somebody who does not.
            var block = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            block.Children.Add(panel);

            foreach (var release in _screen.Releases)
                if (release.WhyNot != null)
                    block.Children.Add(Small(release.WhyNot, 12));

            return block;
        }

        private UIElement ProductList()
        {
            var panel = new StackPanel { Margin = new Thickness(12, 4, 0, 10) };
            var headings = new List<ProductRow>();

            foreach (var row in _screen.Products)
            {
                // ONLY WHAT CAN BE INSTALLED - the owner's word of 2026-11-07:
                // "what we have in Heron, only that we need for the installation".
                // A product not offered yet (ComingSoon) is left out of the list,
                // UNLESS it is already on this PC: unticking is how it comes off
                // (R-21), so a row that is installed is never hidden.
                if (row.ComingSoon && (string.IsNullOrEmpty(row.State) || row.State == "--"))
                    continue;

                var line = new Grid { Margin = new Thickness(row.IsPiece ? 26 : 0, 3, 0, 3) };
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var tick = new CheckBox
                {
                    // A BARE STRING IN A CHECKBOX CLIPS, AND CLIPS SILENTLY.
                    // Found 2026-09-21 the first time this window was ever
                    // drawn - NEEDS-CHECKING AB1. The window is a fixed 620
                    // wide and ResizeMode.CanMinimize, so the AI Bridge row
                    // lost its last word - "The three buttons that exist
                    // today." rendered as "...that exist" - with no ellipsis
                    // to say so, and it still read as a finished sentence.
                    //
                    // NEITHER WAY OUT EXISTED: the window cannot be widened,
                    // and ToolTip below carries WhyNot, not the description.
                    //
                    // A TextBlock that wraps costs one object and NO width
                    // number. Widening to fit today's longest line would clip
                    // the next line that outgrows it, just as quietly - and
                    // R-3 says adding a product is a line in a file, never a
                    // change in here. Every other block in this file already
                    // wraps; this was the one that could not.
                    Content = new TextBlock { TextWrapping = TextWrapping.Wrap },
                    IsEnabled = row.CanBeTicked,

                    // WHAT IS ALREADY INSTALLED STARTS TICKED - R-21, and it
                    // is a safety property rather than a convenience. Since
                    // unticking a product uninstalls it, a window whose rows
                    // all started empty would turn "open it and press
                    // Install" into "remove everything I have".
                    IsChecked = row.Chosen,

                    // THE REASON IS ON THE ROW - R-10. A greyed tick box with
                    // no explanation is the same silence as leaving it out.
                    ToolTip = row.WhyNot ?? row.IfYouInstallAgain,
                };
                RowWords((TextBlock)tick.Content, row);

                if (_screen.OneChoice)
                {
                    // ONE CHOICE, NO TICK BOX - InstallerScreen.OneChoice, the
                    // owner's word of 2026-11-08. The same words are drawn on
                    // their own; Install installs the one product and the
                    // Remove button takes it off, so no box can be cleared by
                    // mistake and turn Install into an uninstall (R-21).
                    var words = (TextBlock)tick.Content;
                    tick.Content = null;
                    words.Margin = new Thickness(0, 1, 0, 1);
                    words.ToolTip = tick.ToolTip;
                    Grid.SetColumn(words, 0);
                    line.Children.Add(words);
                }
                else
                {
                    _productTicks[row.Id] = tick;
                    Grid.SetColumn(tick, 0);
                    line.Children.Add(tick);
                }

                // A LABEL, NOT A PARAGRAPH - the owner's word of 2026-11-07. The
                // state, or "Coming soon" for a product not offered yet; the
                // whole sentence stays on hover, on the row and on the label.
                var state = Quiet(row.ComingSoon ? "Coming soon"
                                  : row.State == "--" ? "" : row.State);
                state.HorizontalAlignment = HorizontalAlignment.Right;
                state.ToolTip = row.WhyNot ?? row.IfYouInstallAgain;
                ToolTipService.SetShowOnDisabled(state, true);
                Grid.SetColumn(state, 1);
                line.Children.Add(state);

                panel.Children.Add(line);
                if (row.IsHeading && _productTicks.ContainsKey(row.Id)) headings.Add(row);

                // A TOOLTIP IS NOT ENOUGH ON ITS OWN. Somebody who does not
                // hover never sees it, so the sentence is printed as well.
                // PRINTED only when it is not already said by the label: a
                // reason other than "coming soon" - a Revit release it does
                // not support - is still a sentence under the row (R-10).
                if (row.WhyNot != null && !row.ComingSoon)
                    panel.Children.Add(Small(row.WhyNot, row.IsPiece ? 46 : 20));
            }

            // AFTER THE WHOLE LIST, not while it is being built. A heading is
            // drawn before its pieces, so wiring it inside the loop above
            // found none of them and quietly did nothing - which is exactly
            // the kind of defect that survives a compile and a screenshot.
            foreach (var heading in headings) Follow(heading, _productTicks[heading.Id]);

            return panel;
        }

        /// <summary>
        /// A tab's tick moves the ticks of its pieces, and theirs move it
        /// back.
        ///
        /// WITHOUT THIS, ticking `Heron` would install the AI Bridge and the
        /// tools while both of their boxes sat empty on screen - which is
        /// correct (InstallerScreen.ToInstall resolves the roll-up) and looks
        /// wrong, and a user who cannot see what they are about to install
        /// has no way to change their mind.
        ///
        /// Unticking ONE piece leaves the other ticked and clears the tab.
        /// That is R-34 on screen: the tools without the AI connector is a
        /// supported install, not a half of one, and the tab box going empty
        /// must not read as "nothing from Heron".
        ///
        /// A GREYED PIECE IS NEVER MOVED. It cannot be installed, and
        /// ToInstall would drop it anyway; ticking it on screen would promise
        /// something that is not going to happen.
        /// </summary>
        private void Follow(ProductRow heading, CheckBox headingTick)
        {
            var pieces = new List<CheckBox>();
            foreach (var id in heading.Installs)
            {
                CheckBox piece;
                if (_productTicks.TryGetValue(id, out piece) && piece.IsEnabled)
                    pieces.Add(piece);
            }
            if (pieces.Count == 0) return;

            var moving = false;

            RoutedEventHandler fromHeading = delegate
            {
                if (moving) return;
                moving = true;
                foreach (var piece in pieces) piece.IsChecked = headingTick.IsChecked;
                moving = false;
            };
            headingTick.Checked += fromHeading;
            headingTick.Unchecked += fromHeading;

            RoutedEventHandler fromPiece = delegate
            {
                if (moving) return;
                moving = true;
                var all = true;
                foreach (var piece in pieces) if (piece.IsChecked != true) all = false;
                headingTick.IsChecked = all;
                moving = false;
            };
            foreach (var piece in pieces)
            {
                piece.Checked += fromPiece;
                piece.Unchecked += fromPiece;
            }
        }

        private void OnInstall(object sender, RoutedEventArgs e)
        {
            // NO TICK BOXES, EVERYTHING OFFERED - InstallerScreen.OneChoice.
            // ToRemove then finds nothing to take off: Install never removes.
            var ticked = _screen.OneChoice
                ? new List<string>(_screen.EverythingOffered())
                : new List<string>();
            foreach (var pair in _productTicks)
                if (pair.Value.IsChecked == true) ticked.Add(pair.Key);

            ReadReleaseTicks();

            // RESOLVED BY THE SCREEN MODEL, not here: a heading's tick becomes
            // its pieces, a greyed row installs nothing, and what comes OFF is
            // worked out from what is on the disk rather than from this list.
            var products = _screen.ToInstall(ticked);
            var releases = _screen.ChosenReleases();
            var removals = _screen.ToRemove(ticked);

            if (products.Count == 0 && removals.Count == 0)
            {
                _report.Text = "Nothing is ticked and nothing needs removing, so " +
                               "there is nothing to do.";
                return;
            }

            if (products.Count > 0 && releases.Count == 0)
            {
                _report.Text = "No Revit version is ticked, so there is nowhere to install to.";
                return;
            }

            // THE ONE DIALOG HERON IS ALLOWED TO SHOW, and it is a safety
            // gate rather than an information message: anything that deletes
            // confirms first, naming what will go. The sentence is the screen
            // model's, so what it says is checked where it can be run.
            //
            // NO IS A REAL ANSWER. Saying no changes nothing at all - not the
            // ticks, not the install, not one file - because a person who
            // steps back from a delete has not asked for the other half of
            // the press either.
            var confirm = InstallerScreen.WhatWillBeRemoved(removals);
            if (confirm != null)
            {
                var answer = MessageBox.Show(confirm, "Heron Installer",
                                             MessageBoxButton.YesNo,
                                             MessageBoxImage.Warning,
                                             MessageBoxResult.No);
                if (answer != MessageBoxResult.Yes)
                {
                    _report.Text = "Nothing was changed.";
                    return;
                }
            }

            _install.IsEnabled = false;
            if (_remove != null) _remove.IsEnabled = false;
            var handler = InstallPressed;
            if (handler != null) handler(products, releases, removals);
        }

        /// <summary>The Revit ticks, copied onto the screen model before a run.</summary>
        private void ReadReleaseTicks()
        {
            foreach (var release in _screen.Releases)
            {
                CheckBox tick;
                if (_releaseTicks.TryGetValue(release.Release, out tick))
                    release.Chosen = tick.IsChecked == true;
            }
        }

        /// <summary>
        /// Remove Heron - drawn only when there are no product tick boxes
        /// (InstallerScreen.OneChoice) and something is on this PC.
        ///
        /// EXACTLY WHAT UNTICKING EVERYTHING DID BEFORE 2026-11-08, as its own
        /// button: what comes off is InstallerScreen.ToRemove's decision with
        /// nothing ticked, worked out from what is on the disk, and it goes
        /// through the same Yes/No question naming what will go, No first.
        /// Nothing is installed by it.
        /// </summary>
        private void OnRemove(object sender, RoutedEventArgs e)
        {
            ReadReleaseTicks();
            var removals = _screen.ToRemove(new string[0]);

            var confirm = InstallerScreen.WhatWillBeRemoved(removals);
            if (confirm == null)
            {
                _report.Text = "Heron is not on this PC, so there is nothing to remove.";
                return;
            }

            var answer = MessageBox.Show(confirm, "Heron Installer",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning,
                                         MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes)
            {
                _report.Text = "Nothing was changed.";
                return;
            }

            _install.IsEnabled = false;
            _remove.IsEnabled = false;
            var handler = InstallPressed;
            if (handler != null) handler(new string[0], _screen.ChosenReleases(), removals);
        }

        // ------------------------------------------------------------ brand

        /// <summary>The product's name, then its line in a quieter colour.</summary>
        private static TextBlock RowWords(TextBlock words, ProductRow row)
        {
            words.Inlines.Add(new System.Windows.Documents.Run(row.Name) { FontWeight = FontWeights.SemiBold });
            if (!string.IsNullOrEmpty(row.Description))
            {
                words.Inlines.Add(new System.Windows.Documents.Run("    " + row.Description)
                {
                    Foreground = new SolidColorBrush(At(Ink, 0xAB)),
                });
            }
            return words;
        }

        /// <summary>
        /// The logo, the version beside it, and a line of the brand's orange
        /// under both - the first thing the window says is whose it is.
        /// </summary>
        private static UIElement Masthead(string version)
        {
            var bar = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var logo = Picture("heron-logo.png");
            if (logo != null)
            {
                bar.Children.Add(new Image
                {
                    Source = logo,
                    Height = 40,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    SnapsToDevicePixels = true,
                });
            }
            else
            {
                bar.Children.Add(new TextBlock { Text = "Heron AI", FontSize = 22, FontWeight = FontWeights.Bold });
            }

            var installer = new TextBlock
            {
                Text = "Installer" + (string.IsNullOrEmpty(version) ? "" : "   " + version),
                Foreground = new SolidColorBrush(At(Ink, 0x8C)),
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 4),
            };
            Grid.SetColumn(installer, 1);
            bar.Children.Add(installer);

            var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            stack.Children.Add(bar);
            stack.Children.Add(new Border { Height = 2, Background = new SolidColorBrush(Accent), CornerRadius = new CornerRadius(1) });
            return stack;
        }

        /// <summary>A picture packed inside the .exe, or null - a window with no logo still installs.</summary>
        private static BitmapSource Picture(string name)
        {
            try
            {
                var uri = new Uri("pack://application:,,,/HeronInstaller;component/Resources/" + name, UriKind.Absolute);
                var frame = BitmapFrame.Create(uri);
                frame.Freeze();
                return frame;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// A flat button with rounded corners: its fill, a fill under the
        /// mouse, and a border for the quiet one. Greyed when it cannot be
        /// pressed, so Install still says when there is nothing to offer.
        /// </summary>
        private static ControlTemplate ButtonTemplate(Color fill, Color hover, Color? border)
        {
            var template = new ControlTemplate(typeof(Button));
            var box = new FrameworkElementFactory(typeof(Border), "box");
            box.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            box.SetValue(Border.BackgroundProperty, new SolidColorBrush(fill));
            box.SetValue(Border.BorderThicknessProperty, new Thickness(border.HasValue ? 1 : 0));
            if (border.HasValue) box.SetValue(Border.BorderBrushProperty, new SolidColorBrush(border.Value));

            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            box.AppendChild(content);
            template.VisualTree = box;

            var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            over.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(hover), "box"));
            template.Triggers.Add(over);

            var off = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            off.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "box"));
            template.Triggers.Add(off);
            return template;
        }

        // ------------------------------------------------------------ small
        private static TextBlock Heading(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink),
                Margin = new Thickness(0, 12, 0, 3),
            };
        }

        private static TextBlock Quiet(string text)
        {
            return new TextBlock
            {
                Text = text ?? "",
                // Ink at 67 per cent - the brand's quiet text on Mist.
                Foreground = new SolidColorBrush(At(Ink, 0xAB)),
                Margin = new Thickness(12, 1, 0, 1),
                TextWrapping = TextWrapping.Wrap,
            };
        }

        /// <summary>
        /// A tick box that starts ticked, its words in a TextBlock that WRAPS -
        /// a bare string in a CheckBox clips without an ellipsis in this fixed
        /// 620-wide window, which is how AB1 lost a row's last word.
        /// </summary>
        private static CheckBox Tick(string words)
        {
            var tick = new CheckBox
            {
                Content = new TextBlock { Text = words, TextWrapping = TextWrapping.Wrap },
                IsChecked = true,
                Margin = new Thickness(12, 3, 0, 3),
            };
            ToolTipService.SetShowDuration(tick, 30000);
            return tick;
        }

        private static TextBlock Small(string text, double indent)
        {
            var block = Quiet(text);
            block.FontSize = 11;
            block.Margin = new Thickness(indent, 0, 0, 6);
            return block;
        }

        private static TextBlock Notice(string text)
        {
            return new TextBlock
            {
                Text = text ?? "",
                TextWrapping = TextWrapping.Wrap,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink),
                Margin = new Thickness(0, 14, 0, 0),
            };
        }
    }
}
