// Heron-Agent:  none
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.IO;
using System.Text.Json.Nodes;
using Heron.Installer;

namespace Heron.Installer.TestHost
{
    /// <summary>
    /// What the Setup of D-167 added to the engine and the command line, against
    /// text and a temporary folder - no Claude, no Revit.
    ///
    /// WHAT THIS PROVES: Heron's entry in Claude Code's settings is added with
    /// nothing else in the file touched; an entry pointing somewhere else is left
    /// alone; a file that is not JSON is never rewritten; removing takes out only
    /// an entry that points into this Heron folder; and --uninstall and
    /// --add-to-claude refuse every flag that would choose or install.
    ///
    /// WHAT IT CANNOT PROVE: that Claude Code reads the entry and /mcp lists
    /// Heron, or that the Setup's uninstaller shows the sentence. Those are
    /// NEEDS-CHECKING Group OA, on the owner's PC.
    /// </summary>
    internal static class SetupChecks
    {
        internal static void Run(Action<bool, string> check, Func<string, string[], bool> names)
        {
            var heron = Path.Combine(Path.GetTempPath(), "Heron AI " + Guid.NewGuid().ToString("N"));
            var other = Path.Combine(Path.GetTempPath(), "some-other-heron");
            var script = Path.Combine(heron, "mcp", "server", "heron_mcp_server.py");

            Console.WriteLine();
            Console.WriteLine("D-167 - HERON IN CLAUDE CODE'S SETTINGS, ONE KEY AND NOTHING ELSE");

            const string Theirs = "{\n  \"numStartups\": 41,\n  \"projects\": { \"D:/work\": { \"allowedTools\": [] } },\n" +
                                  "  \"mcpServers\": { \"github\": { \"type\": \"http\", \"url\": \"https://example.test/mcp\" } }\n}";
            string why;
            var added = ClaudeCodeEntry.Add(Theirs, heron, "someone-pc", out why);
            check(added != null && why == null, "an ordinary settings file takes Heron's entry");
            var root = JsonNode.Parse(added).AsObject();
            check((int)root["numStartups"] == 41 && root["projects"]?["D:/work"] != null,
                  "  and every other key is still there, unchanged");
            check(root["mcpServers"]?["github"]?["url"]?.ToString() == "https://example.test/mcp",
                  "  and the server that was there already is untouched");
            var entry = root["mcpServers"]?["heron"]?.AsObject();
            check(entry != null && entry["command"]?.ToString() == "python",
                  "  and 'heron' is started with the plain command python, as .mcp.json does");
            check(entry != null && entry["args"]?[0]?.ToString() == script,
                  "  with the ABSOLUTE path to the server, since a chat starts in its own folder");
            check(entry != null && entry["env"]?["HERON_CLIENT_ID"]?.ToString() == "someone-pc",
                  "  and the client id it was given - one person, one id (D-22)");
            check(entry != null && ClaudeCodeEntry.PointsInto(entry, heron),
                  "  and it points into the Heron folder");
            check(entry != null && !ClaudeCodeEntry.PointsInto(entry, other),
                  "  and not into another one");

            var again = ClaudeCodeEntry.Add(added, heron, "someone-pc", out why);
            check(again != null, "adding it twice replaces Heron's own entry rather than refusing");

            var empty = ClaudeCodeEntry.Add("", heron, null, out why);
            check(empty != null && JsonNode.Parse(empty)?["mcpServers"]?["heron"] != null,
                  "a PC with no settings file yet gets one holding Heron alone");
            check(JsonNode.Parse(empty)?["mcpServers"]?["heron"]?["env"] == null,
                  "  and with no client id known, no env is invented");

            Console.WriteLine();
            Console.WriteLine("  somebody else's 'heron', and a damaged file, are left exactly as they are");
            var someoneElses = ClaudeCodeEntry.Add(added, other, null, out why);
            check(someoneElses == null, "a 'heron' entry pointing at ANOTHER folder is not replaced");
            check(names(why, new[] { "already", "claude mcp remove" }),
                  "  and the sentence says it was left, and how to remove it: " + why);
            var broken = ClaudeCodeEntry.Add("{ \"numStartups\": 4", heron, null, out why);
            check(broken == null && names(why, new[] { "left it exactly as it is" }),
                  "a file that is not JSON is never rewritten: " + why);
            var oddServers = ClaudeCodeEntry.Add("{ \"mcpServers\": [1, 2] }", heron, null, out why);
            check(oddServers == null, "'mcpServers' that is not a list of servers is left alone");

            Console.WriteLine();
            Console.WriteLine("  removing takes out only an entry that points into THIS Heron folder");
            bool removed;
            var gone = ClaudeCodeEntry.Remove(added, heron, out removed, out why);
            check(removed && gone != null && JsonNode.Parse(gone)?["mcpServers"]?["heron"] == null,
                  "this folder's entry comes out");
            check(JsonNode.Parse(gone)?["mcpServers"]?["github"] != null && (int)JsonNode.Parse(gone)["numStartups"] == 41,
                  "  and everything else stays");
            var kept = ClaudeCodeEntry.Remove(added, other, out removed, out why);
            check(!removed && kept == added, "another folder's uninstall leaves it, and the text unchanged");
            var none = ClaudeCodeEntry.Remove(Theirs, heron, out removed, out why);
            check(!removed && none == Theirs, "a file with no Heron entry is handed back unchanged");

            Console.WriteLine();
            Console.WriteLine("  the client id is read from the Heron folder's own .mcp.json");
            check(ClaudeCodeEntry.ClientIdIn("{ \"mcpServers\": { \"heron\": { \"env\": { \"HERON_CLIENT_ID\": \"a-pc\" } } } }") == "a-pc",
                  "the id .mcp.json carries is the one used");
            check(ClaudeCodeEntry.ClientIdIn(null) == null && ClaudeCodeEntry.ClientIdIn("not json") == null,
                  "  and no file, or a damaged one, gives none rather than a guess");

            // ANOTHER PROGRAM HOLDING CLAUDE'S SETTINGS. This runs after the
            // add-in is in Revit, so a throw here closed the window on an
            // install that had worked.
            Console.WriteLine();
            Console.WriteLine("  a settings file Windows will not open is said, never a crash");
            var held = Path.Combine(Path.GetTempPath(), "heron-held-" + Guid.NewGuid().ToString("N"));
            var configured = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
            try
            {
                Directory.CreateDirectory(held);
                Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", held);
                var settings = ClaudeCodeEntry.SettingsPath();
                File.WriteAllText(settings, added);

                string unsaid = null;
                ClaudeStep step = null, left = null;
                using (new FileStream(settings, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    try
                    {
                        left = ClaudeCodeEntry.Withdraw(heron);
                        step = ClaudeCodeEntry.Apply(heron);
                    }
                    catch (Exception e) { unsaid = e.GetType().Name; }
                }
                check(unsaid == null, "neither adding nor taking out throws" + (unsaid == null ? "" : ": " + unsaid));
                check(left != null && left.Left &&
                      names(left.Said, new[] { "may still be there", settings, "claude mcp remove" }),
                      "  taking out names the file and the command that does it by hand");
                // A Claude open on the machine running this is refused first,
                // and a developer's note is asked before that. Both are said.
                check(step != null && !step.Added && names(step.Said, new[] { "NOT added" }),
                      "  adding says it was NOT added: " + (step == null ? "nothing" : step.Said));
                check(File.ReadAllText(settings) == added && Directory.GetFiles(held).Length == 1,
                      "  and the file is as it was, with no second copy beside it");
            }
            finally
            {
                Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", configured);
                try { Directory.Delete(held, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }

            // CLAUDE OPEN AT AN UNINSTALL - row 5b-2378. The rule is given the
            // file's text and a count, so this never reads anybody's real
            // settings or their running programs.
            Console.WriteLine();
            Console.WriteLine("  an uninstall asks for Claude to be closed, and only when Heron's entry is there");
            var close = ClaudeCodeEntry.InTheWay(added, heron, 2);
            check(names(close, new[] { "Close Claude first", "Nothing was changed", ClaudeCodeEntry.ByHand }),
                  "Heron's entry and an open Claude: close it, or the one command that does it by hand");
            check(ClaudeCodeEntry.InTheWay(added, heron, 0) == null, "  Claude closed: not in the way");
            check(ClaudeCodeEntry.InTheWay(Theirs, heron, 2) == null,
                  "  no Heron entry: nobody is asked to close anything");
            check(ClaudeCodeEntry.InTheWay(added, other, 2) == null, "  another folder's entry: the same");
            check(ClaudeCodeEntry.InTheWay("{ not json", heron, 2) == null,
                  "  a damaged settings file never stops an uninstall");
            check(ClaudeCodeEntry.InTheWay(gone, heron, 2) == null,
                  "  and once the entry is taken out by hand, an open Claude stops nothing");

            // AND AT AN UPDATE - row 5b-2385: the same rule, its own words.
            var update = ClaudeCodeEntry.InTheWayOfUpdate(added, heron, 1);
            check(names(update, new[] { "Claude is open", "the folder this update replaces", "Close every Claude window",
                                        "Nothing was changed" }),
                  "an update asks too, saying what an open chat runs from that folder");
            check(!names(update, new[] { "taken out" }) && !names(update, new[] { ClaudeCodeEntry.ByHand }),
                  "  and never speaks of taking the entry out - an update keeps it");
            foreach (var way in new[]
            {
                new { Json = added, Folder = heron, Open = 0, What = "Claude closed" },
                new { Json = Theirs, Folder = heron, Open = 2, What = "no Heron entry" },
                new { Json = added, Folder = other, Open = 2, What = "another folder's entry" },
                new { Json = "{ not json", Folder = heron, Open = 2, What = "a damaged settings file" },
            })
                check((ClaudeCodeEntry.InTheWayOfUpdate(way.Json, way.Folder, way.Open) == null)
                      && (ClaudeCodeEntry.InTheWay(way.Json, way.Folder, way.Open) == null),
                      "  " + way.What + ": not in the way of either");

            // A DEVELOPER'S PC - D-167, amended 2026-11-16: "for me only it will
            // from the project". The note is the Python side's; this reads it
            // by the same rule, against folders made here and nowhere else.
            Console.WriteLine();
            Console.WriteLine("D-167 - ON A DEVELOPER'S PC THE INSTALLED HERON STEPS ASIDE");
            var dev = Path.Combine(Path.GetTempPath(), "heron-dev-" + Guid.NewGuid().ToString("N"));
            try
            {
                var home = Path.Combine(dev, "home");
                var checkout = Path.Combine(dev, "Heron Ai");
                var installed = Path.Combine(dev, "Programs", "Heron AI");
                var worktree = Path.Combine(dev, "worktree");
                Directory.CreateDirectory(home);
                Directory.CreateDirectory(Path.Combine(checkout, ".git"));
                Directory.CreateDirectory(Path.Combine(checkout, "brain", "fragments"));
                Directory.CreateDirectory(installed);
                Directory.CreateDirectory(worktree);
                File.WriteAllText(Path.Combine(worktree, ".git"), "gitdir: ../Heron Ai/.git/worktrees/w");
                var note = Path.Combine(home, DeveloperCopy.NoteName);

                check(DeveloperCopy.StepsAsideFor(installed, home) == null,
                      "no note - a modeller's PC - and the installed Heron is their Heron");
                File.WriteAllText(note, new JsonObject { ["checkout"] = checkout }.ToJsonString());
                check(DeveloperCopy.StepsAsideFor(installed, home) == checkout,
                      "a note naming a git checkout, and the installed Heron steps aside for it");
                check(DeveloperCopy.StepsAsideFor(checkout, home) == null,
                      "  but never the checkout itself");
                check(DeveloperCopy.StepsAsideFor(worktree, home) == null,
                      "  and never a worktree - that is the developer's own work");
                File.WriteAllText(note, new JsonObject { ["checkout"] = Path.Combine(dev, "moved") }.ToJsonString());
                check(DeveloperCopy.StepsAsideFor(installed, home) == null,
                      "a note naming a folder that is gone is forgotten, not followed");
                File.WriteAllText(note, new JsonObject { ["checkout"] = installed }.ToJsonString());
                check(DeveloperCopy.StepsAsideFor(installed, home) == null,
                      "  and so is one naming a folder that is not a git checkout");
                File.WriteAllText(note, "{ \"checkout\": ");
                check(DeveloperCopy.StepsAsideFor(installed, home) == null,
                      "  and one that does not read as JSON");
                check(names(DeveloperCopy.Warning(checkout), new[] { checkout, "Revit", "deploy", "Claude Code" }),
                      "the window's line names the checkout, Revit, deploying again and Claude Code");
                check(names(DeveloperCopy.NotAddedToClaude(checkout), new[] { "NOT added", checkout, "Nothing was changed" }),
                      "  and Claude's refusal names the checkout and that nothing changed");
            }
            finally
            {
                try { Directory.Delete(dev, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }

            // THE WORDS BESIDE THE WINDOW'S TICK - D-167, appended 2026-11-16.
            // Ticking is the asking, so the line itself names what a modeller
            // must do first, and the hover names what it writes and how it
            // comes out again.
            Console.WriteLine();
            Console.WriteLine("  the window's Claude tick says what it needs, and the hover what it does");
            check(names(ClaudeCodeEntry.TickWords, new[] { "Claude Code", "any folder", "Close Claude first" }),
                  "the tick's own line names Claude Code, any folder, and closing Claude first");
            check(ClaudeCodeEntry.TickWords.Length <= 90,
                  "  and it is short - one line in a 620-wide window, the owner's 'make it simple'");
            check(names(ClaudeCodeEntry.WhatTheTickDoes,
                        new[] { ".claude.json", "Claude must be closed", "changes nothing", "Installed apps" }),
                  "  and the hover names the file, the closed Claude, the no-change refusal and the way out");

            Console.WriteLine();
            Console.WriteLine("D-167 - --uninstall CHOOSES NOTHING, AND --add-to-claude INSTALLS NOTHING");
            var un = Heron.Installer.Cli.Arguments.Read(new[] { "--uninstall" });
            check(un.Problem == null && un.Uninstall, "--uninstall alone is read");
            var unList = Heron.Installer.Cli.Arguments.Read(new[] { "--uninstall", "--list" });
            check(unList.Problem == null && unList.Uninstall && unList.ListOnly,
                  "  and with --list, to say what would go and change nothing");
            foreach (var choosing in new[]
            {
                new[] { "--uninstall", "--products", "heron-doc" },
                new[] { "--uninstall", "--releases", "2024" },
                new[] { "--uninstall", "--from", "x" },
                new[] { "--uninstall", "--add-to-claude" },
            })
            {
                var r = Heron.Installer.Cli.Arguments.Read(choosing);
                check(r.Problem != null && names(r.Problem, new[] { "--uninstall" }),
                      "  refused, never half-honoured: " + string.Join(" ", choosing));
            }
            var claude = Heron.Installer.Cli.Arguments.Read(new[] { "--add-to-claude" });
            check(claude.Problem == null && claude.AddToClaude, "--add-to-claude alone is read");
            var claudeInstall = Heron.Installer.Cli.Arguments.Read(new[] { "--add-to-claude", "--from", "x" });
            check(claudeInstall.Problem != null, "  and beside an install it is refused");
            var asks = Heron.Installer.Cli.Arguments.Read(new[] { "--check-claude" });
            check(asks.Problem == null && asks.CheckClaude && !asks.Uninstall, "--check-claude alone is read");
            foreach (var beside in new[] { "--uninstall", "--list", "--add-to-claude", "--no-python" })
                check(names(Heron.Installer.Cli.Arguments.Read(new[] { "--check-claude", beside }).Problem,
                            new[] { "--check-claude", "used alone" }),
                      "  and refused beside " + beside);
            var before = Heron.Installer.Cli.Arguments.Read(new[] { "--before-update", heron });
            check(before.Problem == null && before.BeforeUpdate == heron && !before.CheckClaude,
                  "--before-update takes the folder an update replaces");
            check(names(Heron.Installer.Cli.Arguments.Read(new[] { "--before-update" }).Problem, new[] { "--before-update needs" }),
                  "  and is refused without one");
            check(names(Heron.Installer.Cli.Arguments.Read(new[] { "--before-update", heron, "--uninstall" }).Problem,
                        new[] { "--before-update", "used alone" }), "  or beside another flag");
            var once = Heron.Installer.Cli.Arguments.Read(new[] { "--uninstall", "--no-wait" });
            check(once.Problem == null && once.Uninstall && once.NoWait
                  && !Heron.Installer.Cli.Arguments.Read(new[] { "--uninstall" }).NoWait,
                  "--no-wait goes with --uninstall, which waits without it as before");
            check(names(Heron.Installer.Cli.Arguments.Read(new[] { "--no-wait" }).Problem, new[] { "--no-wait goes with --uninstall" }),
                  "  and an install is never told not to wait");
            check(names(Heron.Installer.Cli.Arguments.Usage(), new[] { "--no-wait", "--before-update" }), "  both in the help");
            check(names(Heron.Installer.Cli.Arguments.Usage(), new[] { "--uninstall", "--add-to-claude", "--check-claude" }),
                  "the help names all three");
        }
    }
}
