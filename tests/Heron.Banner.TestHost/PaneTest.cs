// Heron-Agent:  HERON-REVIT-UI-022
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

#if HERON_PANE
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Heron.Core;
using Heron.Revit.Addin;

namespace Heron.Banner.TestHost
{
    /// <summary>
    /// The Commands pane when the chat saves the open command again. Built
    /// only when tests/test_windows_fit.py hands over a stand-in for the few
    /// Revit names the pane carries, and run on a folder of its own making.
    /// </summary>
    internal static class PaneTest
    {
        internal static async Task Run(string folder)
        {
            var home = Environment.GetEnvironmentVariable("HERON_DATA");
            if (string.IsNullOrEmpty(home) || !HeronPaths.CommandsPersonal.StartsWith(home, StringComparison.OrdinalIgnoreCase))
            {
                WindowsTest.Check(false, "the pane is tested on a folder of the test's own");
                return;
            }
            Directory.CreateDirectory(HeronPaths.CommandsPersonal);
            Save("Level", "Level 1", "Offset", "250");
            var pane = new HeronCommandsPane(WindowsTest.Log());
            var root = (Grid)WindowsTest.Get(pane, "_root");
            var window = new Window
            {
                Content = root, Width = 300, Height = 620, Left = -9000, Top = 0, ShowActivated = false,
                ShowInTaskbar = false, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
            };
            window.Show();
            await WindowsTest.Settle();
            WindowsTest.Picture(root, "pane-list", 2, true);
            WindowsTest.Check(WindowsTest.All<Button>(root).Where(b => b.IsVisible).All(WindowsTest.HasRing),
                "every button on the list of saved commands wears Heron's ring");

            WindowsTest.Call(pane, "Open", ((List<SavedCommand>)WindowsTest.Get(pane, "_commands"))[0]);
            await WindowsTest.Settle();
            var words = WindowsTest.All<TextBlock>(root).First(t => t.Text.StartsWith("Kept at once."));
            var right = words.TransformToAncestor(root).Transform(new Point(words.ActualWidth, 0)).X;
            WindowsTest.Check(right <= root.ActualWidth && words.ActualHeight > 1.5 * words.LineHeight,
                "in a narrow pane the words beside CHANGES wrap and end inside it ("
                + Math.Round(right) + " of " + Math.Round(root.ActualWidth) + ")");

            var boxes = (Dictionary<string, TextBox>)WindowsTest.Get(pane, "_boxes");
            boxes["Level"].Text = "Level 7";
            WindowsTest.Picture(root, "pane-command", 2, true);

            // SAVED AGAIN UNCHANGED: the very same boxes, so nothing under a
            // hand that is typing is taken away.
            var same = boxes["Level"];
            WindowsTest.Call(pane, "Reload");
            WindowsTest.Check(ReferenceEquals(same, boxes["Level"]), "a save that changes nothing leaves the page alone");

            Save("Level", "Level 1", "Offset", "300", "System", "Supply Air");
            WindowsTest.Call(pane, "Reload");
            await WindowsTest.Settle();
            Func<string, string> box = name => boxes.ContainsKey(name) ? boxes[name].Text : "(no box)";
            var now = box("Level") + ", " + box("Offset") + ", " + box("System");
            WindowsTest.Check(now == "Level 7, 300, Supply Air",
                "saved again with other inputs, the page shows them and keeps what was typed: " + now);
            var sends = pane.GetType().GetMethod("Typed",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var sent = sends == null ? "(cannot be asked)" : string.Join(", ",
                ((List<KeyValuePair<string, string>>)sends.Invoke(pane, new[] { WindowsTest.Get(pane, "_open") }))
                .Select(one => one.Key + "=" + one.Value).ToArray());
            WindowsTest.Check(sent == "Level=Level 7, Offset=300, System=Supply Air", "and Run sends the same: " + sent);
            WindowsTest.Picture(root, "pane-saved-again", 1);
            window.Close();
        }

        private static void Save(params string[] inputs)
        {
            var rows = new List<string>();
            for (var i = 0; i < inputs.Length; i += 2)
                rows.Add("{\"name\": \"" + inputs[i] + "\", \"label\": \"" + inputs[i] + "\", \"default\": \""
                         + inputs[i + 1] + "\"}");
            File.WriteAllText(Path.Combine(HeronPaths.CommandsPersonal, "example.json"),
                "{\"heron-command\": 1, \"name\": \"Example command\", \"description\": \"What it does in a line.\", "
                + "\"capability\": \"EXAMPLE\", \"tool\": \"change\", \"inputs\": [" + string.Join(", ", rows.ToArray())
                + "]}", new UTF8Encoding(false));
        }
    }
}
#endif
