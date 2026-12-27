// Heron-Agent:  none
// Heron-Step:   1
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.IO;
using System.Threading;
using Heron.Core;

using Heron.Revit.Addin;
using OpenModel = Heron.Revit.Addin.HeronPicture.OpenModel;

namespace Heron.Bridge.TestHost
{
    /// <summary>
    /// Pretends to be Revit, so the bridge can be proven without it.
    ///
    /// Everything below the Revit API - the pipe, the per-process naming, the
    /// discovery file, the framing, ping - is exercised here. If this works
    /// and the real add-in does not, the fault is in the add-in, not the
    /// bridge. That is the point of keeping Heron.Bridge Revit-free.
    ///
    ///     dotnet run --project tests/Heron.Bridge.TestHost -- 2024
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            var revitVersion = args.Length > 0 ? args[0] : "2024";
            var seconds = 0;
            if (args.Length > 1) int.TryParse(args[1], out seconds);

            // "cycle" exercises the ribbon toggle without Revit: connect,
            // disconnect, connect again. Stop() clears the listener threads and
            // removes the discovery file, so a second Start() has to rebuild
            // both - the path a user takes every time they press the button
            // twice, and the one most likely to be left broken.
            var cycle = args.Length > 2 &&
                        string.Equals(args[2], "cycle", StringComparison.OrdinalIgnoreCase);

            var identity = new BridgeIdentity(revitVersion, "0.1.0-testhost");
            using (var bridge = new BridgeServer(identity, Console.WriteLine))
            {
                // WHO HOLDS THE MODEL IN FRONT (row 5b-1645): the add-in tells the
                // bridge how to ask HeronModelHold, and `info` says it. This host
                // stands in for the add-in - a model held by the conversation
                // "holding-chat" - so the suite reads the fields off the wire.
                BridgeActiveModel.Key = "test-model-key";
                BridgeActiveModel.HoldOf = (model, conversation) => new BridgeModelHold
                {
                    Held = model == "test-model-key",
                    Mine = conversation == "holding-chat",
                    SecondsRemaining = 90,
                };

                // "test_wait" stands in for Revit working on a request: it
                // answers after `ms` milliseconds, so the suite can connect a
                // newer chat while an answer is still owed - the case that lost
                // a chat's answer about walls already built (FRAGMENT-ISSUES
                // section 5b, row 458). Every other operation gets what the
                // bridge says with no handler at all.
                bridge.RequestHandler = request =>
                {
                    // "test_model_in_use" stands in for the add-in's model hold
                    // (D-141) refusing a call after the bridge took the lease -
                    // row 5b-1662.
                    if (Json.ReadString(request, "op") == "test_model_in_use")
                        return Json.Error("model_in_use",
                            "Model 'Test' is in use by another chat. Nothing was sent to the model.");
                    // "test_awaiting_modeller" stands in for a job that puts a
                    // Keep or Discard box up and waits `ms` for the modeller -
                    // row 5b-1745: it holds the lease for the request's own
                    // client, as the add-in's AwaitingModeller does, and lets
                    // it go as the job ends, as Execute does.
                    if (Json.ReadString(request, "op") == "test_awaiting_modeller")
                        return AwaitingModeller(request);
                    // "test_big" stands in for a read whose answer is larger
                    // than Heron passes back in one answer - row 5b-1167: it
                    // answers `bytes` bytes of padding, with a run record named
                    // when `run` is sent, and the bridge must refuse it whole.
                    if (Json.ReadString(request, "op") == "test_big")
                    {
                        long bytes;
                        long.TryParse(Json.ReadString(request, "bytes"), out bytes);
                        var pad = new string('x', (int)Math.Max(0, Math.Min(bytes, 64L * 1024 * 1024)));
                        var run = Json.ReadString(request, "run");
                        return Json.Ok(Json.Str("pad", pad),
                                       string.IsNullOrEmpty(run) ? null : Json.Str("run", run));
                    }
                    // "test_pinned_read" and "test_pinned_select" stand in for a
                    // list reader and Select by Category in a Revit with several
                    // models open - row 5b-2389.
                    var named = Json.ReadString(request, "op");
                    if (named == "test_pinned_read" || named == "test_pinned_select")
                        return OfTheOpenModels(request, named == "test_pinned_select");
                    if (Json.ReadString(request, "op") != "test_wait")
                        return Json.Error("unknown_op",
                            "No handler for that here. This host answers ping, info, test_wait, " +
                            "test_big, test_model_in_use, test_awaiting_modeller, test_pinned_read " +
                            "and test_pinned_select.");
                    int ms;
                    int.TryParse(Json.ReadString(request, "ms"), out ms);
                    // SAID AS IT STARTS (row 5b-2293): the suite connects its
                    // newer chat once this line is out, not a fixed time after
                    // sending - on a loaded runner the job had sometimes not
                    // started yet, and the older chat was dropped as idle.
                    Console.WriteLine("  test_wait: working");
                    Thread.Sleep(Math.Max(0, Math.Min(ms, 10000)));
                    return Json.Ok(Json.Num("waitedMs", ms));
                };

                if (cycle)
                {
                    bridge.Start();
                    Console.WriteLine("  cycle: started   running=" + bridge.IsRunning +
                                      "  announced=" + File.Exists(identity.DiscoveryFilePath));
                    bridge.Stop();
                    Console.WriteLine("  cycle: stopped   running=" + bridge.IsRunning +
                                      "  announced=" + File.Exists(identity.DiscoveryFilePath));
                }

                bridge.Start();
                if (cycle)
                {
                    Console.WriteLine("  cycle: restarted running=" + bridge.IsRunning +
                                      "  announced=" + File.Exists(identity.DiscoveryFilePath));
                }

                Console.WriteLine();
                Console.WriteLine("  Pretending to be Revit " + revitVersion);
                Console.WriteLine("  Pipe       " + identity.PipeName);
                Console.WriteLine("  Token      " + identity.Token);
                Console.WriteLine("  Process    " + identity.ProcessId);
                Console.WriteLine("  Announced  " + identity.DiscoveryFilePath);
                Console.WriteLine();
                Console.WriteLine("  Now run:   python mcp\\client\\heron_bridge_client.py ping");
                Console.WriteLine();

                if (seconds > 0)
                {
                    Console.WriteLine("  Exiting in " + seconds + "s.");
                    Thread.Sleep(seconds * 1000);
                }
                else
                {
                    Console.WriteLine("  Ctrl+C to stop.");
                    var stop = new ManualResetEvent(false);
                    Console.CancelKeyPress += delegate (object s, ConsoleCancelEventArgs e)
                    {
                        e.Cancel = true;
                        stop.Set();
                    };
                    stop.WaitOne();
                }

                Console.WriteLine("Stopping.");
            }

            return 0;
        }

        /// <summary>
        /// The models this pretend Revit has open: the last one is in front, the
        /// first two share a name, and the third and fourth were never saved.
        /// </summary>
        private static readonly OpenModel[] Open =
        {
            new OpenModel("Tower", @"C:\jobs\Tower.rvt", false),
            new OpenModel("Draft", "", false),
            new OpenModel("Draft", "", false),
            new OpenModel("Tower", @"C:\backup\Tower.rvt", true),
        };

        /// <summary>The file a selection was last made in, or none.</summary>
        private static string selectedIn = "";

        /// <summary>
        /// A list, or a selection, of the model the request names - decided by the
        /// add-in's own HeronPicture.Refusal, as RevitPinnedModel does it.
        /// </summary>
        private static string OfTheOpenModels(string request, bool select)
        {
            var front = Open[Open.Length - 1];
            OpenModel found;
            string message;
            var code = HeronPicture.Refusal(
                Json.ReadString(request, "document"), Json.ReadString(request, "documentPath"),
                Open, front.Title, select ? "selected" : "read",
                select ? HeronPicture.BehindSelection : (Func<string, string, string>)null,
                out found, out message);
            if (code != null) return Json.Error(code, message);
            var model = found ?? front;
            if (select) selectedIn = model.Path;
            return Json.Ok(Json.Str("document", model.Title), Json.Str("documentPath", model.Path),
                           Json.Bool("wasActiveDocument", model.InFront),
                           Json.Str("selectedIn", selectedIn));
        }

        /// <summary>
        /// The stand-in for a job waiting on the modeller: the lease held for
        /// the request's client for `ms`, then let go. `held` says whether a
        /// hold was taken.
        ///
        /// BY REFLECTION, so this host still builds against a lease from before
        /// row 5b-1745, which has no hold - and tests/test_bridge_roundtrip.py
        /// then fails as checks, not as a host that will not build.
        /// </summary>
        private static string AwaitingModeller(string request)
        {
            var hold = typeof(HeronLease).GetMethod("Hold", new[] { typeof(string) });
            var end = typeof(HeronLease).GetMethod("EndHold", new[] { typeof(long) });
            var ticket = hold == null
                ? 0L
                : (long)hold.Invoke(null, new object[] { Json.ReadString(request, "client") });

            int ms;
            int.TryParse(Json.ReadString(request, "ms"), out ms);

            // `until` - a file the suite makes once it has checked what it
            // came to check - is the modeller answering (row 5b-2293). A fixed
            // wait ran out before chat B's request was looked at on a busy
            // runner, 2 runs in 150; the wait now lasts until the suite says,
            // with `ms` only as the ceiling if it never does - timed by a
            // stopwatch, which a change to the machine's clock cannot cut short.
            var until = Json.ReadString(request, "until");
            var ceiling = Math.Max(0, Math.Min(ms, string.IsNullOrEmpty(until) ? 10000 : 120000));
            var waited = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                // SAID ONCE THE HOLD IS TAKEN (row 5b-2293): the suite sends
                // chat B's request after this line, not a fixed half second
                // after sending this job - once on CI chat B got in first.
                Console.WriteLine("  test_awaiting_modeller: holding");
                if (string.IsNullOrEmpty(until))
                    Thread.Sleep(ceiling);
                else
                    while (!File.Exists(until) && waited.ElapsedMilliseconds < ceiling)
                        Thread.Sleep(20);
            }
            finally
            {
                if (ticket != 0 && end != null) end.Invoke(null, new object[] { ticket });
            }
            return Json.Ok(Json.Bool("held", ticket != 0),
                           Json.Num("waitedMs", waited.ElapsedMilliseconds));
        }
    }
}
