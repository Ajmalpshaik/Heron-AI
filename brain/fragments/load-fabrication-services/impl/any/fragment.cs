// NOT STANDALONE. Assumes `doc`, `services`, `unload` and `reloadFirst` are in
// scope; leaves `changedCount`, `changedServices`, `alreadySo`, `leftOut`,
// `loadedNow`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// SERVICES ONLY, NEVER THE CONFIGURATION ITSELF. Choosing or swapping a
// fabrication configuration is MEP Fabrication Settings' - with none chosen this
// says so and stops.
//
// A RELOAD IS ASKED FOR, NEVER TAKEN. Revit's API says a configuration has to be
// read again from its source before new services are loaded, and that reading
// touches the parts already drawn: it can leave them out of date or disconnected.
// So it is tried without, and when Revit wants the reload the answer says so and
// `reloadFirst` does it. One that disconnects anything is taken back whole.
//
// ASKED FOR, IT COMES FIRST. The services are read AFTER it, because a service
// just added to the source is not in the project's list until then. And a name
// not found without a reload says that none was made.
//
// NOT KNOWN: whether a rolled-back step undoes a reload inside Revit. The answer
// says to look, wherever one was taken back.
//
// A SERVICE PARTS ARE DRAWN IN IS NOT UNLOADED. It is asked before the call and
// named; the others go on. That holds for what is refused here: an error Revit
// posts itself when the job is kept takes everything back.

var findings = new List<string>();
var changedCount = 0;
var changedServices = "";
var alreadySo = "";
var leftOut = "";
var loadedNow = "";
string refused = null;

Func<IEnumerable<string>, string> listed = names => string.Join("  ||  ", names.ToArray());
var asked = (services ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
    .Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var verb = unload ? "unloaded" : "loaded";

var config = FabricationConfiguration.GetFabricationConfiguration(doc);
if (config == null || !config.HasValidConfiguration())
    refused = "This model has no fabrication configuration - choose one in Systems > Fabrication > MEP Fabrication "
        + "Settings first. This loads the services of one that is chosen.";
else if (asked.Count == 0)
    refused = "No service was named.";

if (refused == null)
{
    Func<List<FabricationService>> loaded = () =>
        (config.GetAllLoadedServices() ?? new List<FabricationService>()).Where(s => s != null).ToList();
    var already = new List<string>();
    var out_ = new List<string>();
    // (id, name) of each one to load or unload
    var todo = new List<Tuple<int, string>>();
    var notFound = 0;
    var reloaded = false;

    using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        string whyNot = null;
        try
        {
            if (reloadFirst)
            {
                var info = config.ReloadConfiguration();
                reloaded = true;
                if (info != null && info.Disconnects > 0)
                    whyNot = "reloading the configuration would disconnect " + info.Disconnects + " part connection(s) already drawn";
                else
                    findings.Add("The configuration was reloaded from its source first; nothing drawn was disconnected"
                        + (info != null && info.OutOfDatePartCount > 0
                            ? ", and Revit says " + info.OutOfDatePartCount + " part(s) drawn were out of date." : "."));
            }

            if (whyNot == null)
            {
                var all = (config.GetAllServices() ?? new List<FabricationService>()).Where(s => s != null).ToList();
                var before = new HashSet<int>(loaded().Select(s => s.ServiceId));
                var used = new HashSet<int>((config.GetAllUsedServices() ?? new List<FabricationService>())
                    .Where(s => s != null).Select(s => s.ServiceId));
                foreach (var text in asked)
                {
                    var hits = all.Where(s => string.Equals((s.Name ?? "").Trim(), text, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (hits.Count == 0)
                        hits = all.Where(s => string.Equals((s.Abbreviation ?? "").Trim(), text, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (hits.Count == 0)
                    {
                        notFound++;
                        var near = all.Where(s => (s.Name ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                            .Select(s => "'" + s.Name + "'").Take(20).ToList();
                        out_.Add("'" + text + "' is no service of this configuration"
                            + (near.Count == 0 ? "" : " - it has " + string.Join(", ", near.ToArray())));
                    }
                    else if (hits.Count > 1)
                        out_.Add("'" + text + "' names " + hits.Count + " services: "
                            + string.Join(", ", hits.Take(20).Select(s => "'" + s.Name + "'").ToArray()) + ". Say which by its full name");
                    else if (before.Contains(hits[0].ServiceId) != unload)
                        already.Add(hits[0].Name);
                    else if (unload && used.Contains(hits[0].ServiceId))
                        out_.Add("'" + hits[0].Name + "' has parts drawn in it, so it stays loaded");
                    else if (!todo.Any(t => t.Item1 == hits[0].ServiceId))
                        todo.Add(Tuple.Create(hits[0].ServiceId, hits[0].Name));
                }
                if (todo.Count > 0)
                {
                    var ids = todo.Select(t => t.Item1).ToList();
                    if (unload) config.UnloadServices(ids);
                    else config.LoadServices(ids);
                }
            }
        }
        catch (Exception ex)
        {
            whyNot = ex.Message + (reloadFirst ? ""
                : " If Revit is asking for a reload: that reads the configuration from its source again and may update parts "
                    + "already drawn. Ask again with reloadFirst if that is wanted");
        }

        if (whyNot != null || todo.Count == 0)
        {
            attempt.RollBack();
            if (whyNot != null)
            {
                findings.Clear();
                already.Clear();
                out_.Clear();
                refused = "Nothing was " + verb + ": " + whyNot + ".";
            }
            // Asked for so that a service could be loaded, and none was.
            if (reloaded)
            {
                findings.Clear();
                findings.Add("The configuration was reloaded from its source, and that was rolled back with the rest. Whether Revit takes "
                    + "a reload back is not known - look in MEP Fabrication Settings, and at the parts already drawn.");
            }
        }
        else
        {
            attempt.Commit();
            // READ BACK, one by one - the answer is what Revit holds now.
            var now = new HashSet<int>(loaded().Select(s => s.ServiceId));
            var done = todo.Where(t => now.Contains(t.Item1) != unload).ToList();
            foreach (var t in todo.Where(t => now.Contains(t.Item1) == unload))
                out_.Add("'" + t.Item2 + "' was not " + verb + " - Revit gave no reason");
            changedCount = done.Count;
            changedServices = listed(done.Select(t => t.Item2));
        }
    }
    alreadySo = listed(already);
    leftOut = listed(out_);
    loadedNow = listed(loaded().Select(s => s.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase));

    if (refused == null)
        findings.Insert(0, changedCount + " service(s) " + verb + (changedCount == 0 ? "" : ": " + changedServices) + ".");
    if (already.Count > 0) findings.Add("Already " + verb + ": " + alreadySo + ".");
    if (out_.Count > 0) findings.Add("Left out: " + leftOut + ".");
    if (notFound > 0 && !reloadFirst)
        findings.Add("The configuration was NOT reloaded from its source, so a service added to it since the last reload is not seen. "
            + "Ask again with reloadFirst to read it again - that may update parts already drawn.");
}
if (refused != null) findings.Add(refused);
