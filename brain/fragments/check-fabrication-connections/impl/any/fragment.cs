// NOT STANDALONE. Assumes `doc` and `elements` are in scope; leaves `badJoints`,
// `badJointCount`, `badPartIds`, `jointsChecked`, `openEnds`, `sizesDiffer`,
// `revitWarnings`, `notFabrication`, `unread` and `findings` behind.
//
// READ ONLY - opens no transaction and needs none. Revit 2025's
// CheckConnectionsForAllFabricationParts posts warnings into the model, so it is
// not called.
//
// WHAT IS JOINED IS WHAT ANOTHER ELEMENT'S END IS REALLY ON. The partners come
// from AllRefs, keeping only ends that belong to another element and are not a
// system - as REPORT_CONNECTORS does, whose card says why IsConnected is not
// trusted.
//
// TWO ANSWERS PER JOINT. Revit is asked whether the two ends go together
// "directly without couplings", and the joint is measured: a gap over 1 mm, ends
// not facing each other within 1 degree, a change of shape. Only end to end is
// measured - a tap sits on the side of a straight, where neither rule holds.
// Sizes that differ are listed apart and NOT called bad: how a fabrication
// part's end reads its size has not been seen in Revit.
//
// A NUMBER OF FAULTS IS NOTHING WITHOUT A NUMBER OF JOINTS. A model with no
// joint at all also has no bad one, so the joints looked at are always said.

var badJointCount = 0;
var badPartIds = new List<ElementId>();
var jointsChecked = 0;
var openEnds = new List<string>();
var sizesDiffer = new List<string>();
var revitWarnings = new List<string>();
var notFabrication = new List<string>();
var unread = 0;
var findings = new List<string>();
var badLines = new List<string>();

Func<Element, string> label = e => (e.Category == null ? "Element" : e.Category.Name) + " " + e.Id;

// ---- which parts ------------------------------------------------------------
var parts = new List<FabricationPart>();
var handedIn = 0;
var inScope = new HashSet<ElementId>();
if (elements != null)
    foreach (var element in elements)
    {
        if (element == null || !element.IsValidObject || !inScope.Add(element.Id)) continue;
        handedIn++;
        var part = element as FabricationPart;
        if (part != null) parts.Add(part);
        else notFabrication.Add(label(element));
    }
if (handedIn == 0)
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(FabricationPart)).WhereElementIsNotElementType())
    {
        var part = element as FabricationPart;
        if (part == null) continue;
        parts.Add(part);
        inScope.Add(part.Id);
    }

System.Reflection.MethodInfo validate = null;
var utilities = typeof(FabricationPart).Assembly.GetType(typeof(FabricationPart).Namespace + ".Fabrication.FabricationUtils");
if (utilities != null)
    validate = utilities.GetMethod("ValidateConnectivity", new[] { typeof(Document), typeof(Connector), typeof(Connector) });

// ---- each end, and what is on it ---------------------------------------------
Func<Connector, bool> physical = c => ((int)c.ConnectorType & (int)ConnectorType.Physical) != 0;
Func<Connector, string> size = c =>
{
    if (c.Shape == ConnectorProfileType.Round) return Math.Round(c.Radius * 2 * 304.8) + " dia";
    if (c.Shape == ConnectorProfileType.Rectangular || c.Shape == ConnectorProfileType.Oval)
        return Math.Round(c.Width * 304.8) + "x" + Math.Round(c.Height * 304.8);
    return "";
};

var done = new HashSet<string>();
var bad = new HashSet<ElementId>();
var measuredOnly = 0;
string revitError = null;
foreach (var part in parts)
{
    var hanger = false;
    try { hanger = part.IsAHanger(); } catch (Exception) { }
    if (hanger) continue;

    ConnectorManager manager = null;
    try { manager = part.ConnectorManager; } catch (Exception) { }
    if (manager == null) { unread++; continue; }

    var open = 0;
    foreach (Connector end in manager.Connectors)
    {
        var partners = new List<Connector>();
        try
        {
            if (!physical(end)) continue;
            foreach (Connector other in end.AllRefs)
                if (other.Owner != null && other.Owner.Id != part.Id && !(other.Owner is MEPSystem) && physical(other)
                    && !(other.Owner is FabricationPart && ((FabricationPart)other.Owner).IsAHanger()))
                    partners.Add(other);
        }
        catch (Exception) { unread++; continue; }

        if (partners.Count == 0)
        {
            if (end.ConnectorType == ConnectorType.End) open++;
            continue;
        }

        foreach (var other in partners)
        {
            var mine = part.Id + "/" + end.Id;
            var theirs = other.Owner.Id + "/" + other.Id;
            if (!done.Add(string.CompareOrdinal(mine, theirs) < 0 ? mine + "|" + theirs : theirs + "|" + mine)) continue;

            var reasons = new List<string>();
            var answered = false;
            if (other.Owner is FabricationPart && validate != null)
            {
                try
                {
                    answered = true;
                    if (!(bool)validate.Invoke(null, new object[] { doc, end, other }))
                        reasons.Add("Revit says these two ends do not go together without a coupling");
                }
                catch (System.Reflection.TargetInvocationException wrapped)
                {
                    answered = false;
                    revitError = (wrapped.InnerException ?? wrapped).Message;
                }
            }

            var measured = false;
            try
            {
                if (end.ConnectorType == ConnectorType.End && other.ConnectorType == ConnectorType.End)
                {
                    var gap = end.Origin.DistanceTo(other.Origin) * 304.8;
                    if (gap > 1.0) reasons.Add("the ends are " + gap.ToString("0.#") + " mm apart");
                    var off = 180.0 - end.CoordinateSystem.BasisZ.AngleTo(other.CoordinateSystem.BasisZ) * 180.0 / Math.PI;
                    if (off > 1.0) reasons.Add("the ends are " + off.ToString("0.#") + " degrees out of line");
                    if (end.Shape != other.Shape) reasons.Add(end.Shape + " joined to " + other.Shape);
                    else if (size(end) != size(other))
                        sizesDiffer.Add(label(part) + " (" + size(end) + ") and " + label(other.Owner) + " (" + size(other) + ")");
                    measured = true;
                }
            }
            catch (Exception) { }

            if (!answered && !measured) { unread++; continue; }
            if (!answered) measuredOnly++;
            jointsChecked++;
            if (reasons.Count == 0) continue;
            badJointCount++;
            badLines.Add(label(part) + " and " + label(other.Owner) + ": " + string.Join("; ", reasons.ToArray()));
            if (bad.Add(part.Id)) badPartIds.Add(part.Id);
            if (bad.Add(other.Owner.Id)) badPartIds.Add(other.Owner.Id);
        }
    }
    if (open > 0) openEnds.Add(label(part) + ": " + open + " open end(s)");
}

// ---- Revit's own check of the whole project, 2025 and later ------------------
var revitChecked = false;
#if REVIT2025_OR_GREATER
if (parts.Count > 0)
{
    try
    {
        var configuration = FabricationConfiguration.GetFabricationConfiguration(doc);
        if (configuration != null)
        {
            // false: no straight is stretched to close a gap.
            var info = configuration.ValidateConnectionsForAllFabricationParts(false);
            for (var i = 0; info != null && i < info.ManyWarnings(); i++)
            {
                var warning = info.GetWarning(i);
                var about = warning.GetParts();
                if (!about.Any(id => inScope.Contains(id))) continue;
                revitWarnings.Add((warning.Reason == ConnectionWarning.Alignment ? "Gap or out of line"
                    : warning.Reason == ConnectionWarning.Size ? "Sizes do not match"
                    : warning.Reason == ConnectionWarning.Shape ? "Shapes do not match"
                    : warning.Reason == ConnectionWarning.Connectivity ? "The ends do not go together" : "No reason given")
                    + ": " + string.Join(" and ", about.Select(id => doc.GetElement(id) == null ? id.ToString() : label(doc.GetElement(id))).ToArray()));
            }
            revitChecked = info != null;
        }
    }
    catch (Exception ex) { findings.Add("Revit's own project-wide check gave no answer from a read: " + ex.Message); }
}
#endif

var badJoints = string.Join("\n", badLines.Take(100).ToArray())
    + (badLines.Count > 100 ? "\nand " + (badLines.Count - 100) + " more" : "");

if (parts.Count == 0)
    findings.Insert(0, handedIn == 0 ? "This model has no fabrication part, so NOTHING WAS CHECKED."
        : "None of the " + handedIn + " element(s) handed in is a fabrication part, so NOTHING WAS CHECKED.");
else
{
    findings.Insert(0, badJointCount + " bad joint(s) of " + jointsChecked + " looked at, between "
        + (handedIn == 0 ? "all " + parts.Count + " fabrication parts of the model" : "the " + parts.Count + " fabrication part(s) handed in")
        + " and what they are joined to." + (jointsChecked == 0 ? " NO JOINT WAS FOUND, so this says nothing about them." : ""));
    if (openEnds.Count > 0)
        findings.Add(openEnds.Count + " part(s) have an end joined to nothing. The last piece of a run has one; look at the rest.");
    if (sizesDiffer.Count > 0)
        findings.Add(sizesDiffer.Count + " joint(s) read a different size on each side - look at them. First: " + sizesDiffer[0] + ".");
    if (revitChecked)
        findings.Add("Revit's own project-wide check has " + revitWarnings.Count + " warning(s) about these parts"
            + (revitWarnings.Count == 0 ? "." : ". First: " + revitWarnings[0] + "."));
    if (measuredOnly > 0)
        findings.Add(measuredOnly + " joint(s) were measured only - Revit was not asked, or did not say, whether the ends go together"
            + (revitError == null ? "." : ": " + revitError));
    if (unread > 0) findings.Add(unread + " could not be read, and are in no count.");
}
if (notFabrication.Count > 0 && parts.Count > 0)
    findings.Add("Not fabrication parts, not checked, " + notFabrication.Count + ": " + string.Join("; ", notFabrication.Take(10).ToArray()) + ".");
