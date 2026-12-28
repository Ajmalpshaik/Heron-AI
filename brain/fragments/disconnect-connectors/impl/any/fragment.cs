// NOT STANDALONE. Assumes `doc`, `elements` and `withinSelectionOnly` are in
// scope; leaves `disconnected`, `pairs`, `untouched`, `nothingToDisconnect` and
// `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// IT DELETES NOTHING. Disconnecting an elbow leaves the elbow there, connected
// to nothing. That looks untidy and it is correct: deciding a fitting is rubbish
// is a judgement about the design, and DELETE_ELEMENTS is where that is made.
//
// A LOGICAL CONNECTION IS NOT A PHYSICAL ONE. Connector references include
// system membership as well as end-to-end joints. Breaking a system reference
// would quietly remove elements from their system with nothing on the drawing
// to show it, so only physical joints are touched.
//
// A TAP IS A JOINT TOO (version 2, row 5b-2332). A tap or a takeoff joins an END
// to a point part-way along the main, which Revit calls a CURVE connector.
// Version 1 looked at ends only, on both sides, so a branch tapped into a main
// was passed over with no word and still moved with it. An end and a curve
// connector are both read now, as TRACE_CONNECTIVITY reads them. A joint to a
// FACE (conduit on a panel) is not broken here, and it is named.
//
// THE PARTNERS ARE LISTED BEFORE ANYTHING IS BROKEN. A main's curve connector is
// there because of its tap and may be gone once the tap is let go, so nothing is
// read from it afterwards.
//
// NOTHING IS PASSED OVER IN SILENCE. An element with no connectors, or with none
// joined to anything, is named in `nothingToDisconnect`.

var pairs = new List<string>();
var untouched = new List<string>();
var nothingToDisconnect = new List<string>();
var findings = new List<string>();
var disconnected = 0;

var selected = new HashSet<ElementId>();
foreach (var element in elements)
{
    if (element != null && element.IsValidObject) selected.Add(element.Id);
}

if (selected.Count == 0)
{
    findings.Add("No elements were handed in, so NOTHING WAS DISCONNECTED. "
        + "Run the filter or the selection first.");
}
else
{
    // Every element a joint was found on, broken or left. The far side of a joint
    // already broken from here has nothing left to find when its turn comes.
    var hadAJoint = new HashSet<ElementId>();
    var looked = new HashSet<ElementId>();
    var noConnectors = new HashSet<ElementId>();

    foreach (var element in elements)
    {
        if (element == null || !element.IsValidObject) continue;
        if (!looked.Add(element.Id)) continue;   // handed in twice

        ConnectorManager manager = null;

        var curve = element as MEPCurve;
        if (curve != null) manager = curve.ConnectorManager;

        if (manager == null)
        {
            var instance = element as FamilyInstance;
            if (instance != null && instance.MEPModel != null) manager = instance.MEPModel.ConnectorManager;
        }

        // A fabrication part is neither, and carries its connectors itself.
        if (manager == null)
        {
            var part = element as FabricationPart;
            if (part != null) manager = part.ConnectorManager;
        }

        if (manager == null || manager.Connectors == null || manager.Connectors.Size == 0)
        {
            noConnectors.Add(element.Id);
            continue;
        }

        // Copied out before disconnecting: AllRefs describes a live relationship,
        // and breaking one while walking it is how a loop ends up skipping the
        // connection after the one it just undid. The whole element is listed
        // first, because a curve connector can go with its tap.
        // ConnectorSet is not generic, so the loop variables carry their type.
        var joints = new List<Tuple<Connector, Connector, ElementId>>();
        foreach (Connector mine in manager.Connectors)
        {
            if (mine == null) continue;
            // An end, a tap's place along a run, or a face. Never a logical
            // connector: IsConnected throws on one, and it is not a joint.
            var onAFace = mine.ConnectorType == ConnectorType.Surface;
            if (mine.ConnectorType != ConnectorType.End && mine.ConnectorType != ConnectorType.Curve
                && !onAFace) continue;
            if (!mine.IsConnected) continue;
            if (mine.AllRefs == null) continue;

            foreach (Connector other in mine.AllRefs)
            {
                if (other == null) continue;
                var toAFace = other.ConnectorType == ConnectorType.Surface;
                if (other.ConnectorType != ConnectorType.End && other.ConnectorType != ConnectorType.Curve
                    && !toAFace) continue;
                if (other.Owner == null || !other.Owner.IsValidObject) continue;
                if (other.Owner.Id == element.Id) continue;          // itself

                hadAJoint.Add(element.Id);
                hadAJoint.Add(other.Owner.Id);

                if (onAFace || toAFace)
                {
                    if (looked.Contains(other.Owner.Id)) continue;   // said from its side already
                    untouched.Add(element.Id + " to " + other.Owner.Id
                        + " - joined to a face, not end to end or by a tap, and this does not break that");
                    continue;
                }
                joints.Add(Tuple.Create(mine, other, other.Owner.Id));
            }
        }

        foreach (var joint in joints)
        {
            var mine = joint.Item1;
            var other = joint.Item2;
            var partnerId = joint.Item3;

            if (withinSelectionOnly && !selected.Contains(partnerId))
            {
                // The far side was never selected. Breaking it is a much
                // larger act than was asked for, so it is recorded rather
                // than done.
                untouched.Add(element.Id + " to " + partnerId
                    + " - the far side was not in the selection");
                continue;
            }

            try
            {
                // Only break what is really joined. IsConnectedTo is the pair
                // question; IsConnected above only says "joined to something".
                if (!mine.IsValidObject || !other.IsValidObject || !mine.IsConnectedTo(other))
                {
                    untouched.Add(element.Id + " to " + partnerId
                        + " - Revit lists the two together but says they are not joined now");
                    continue;
                }
                mine.DisconnectFrom(other);

                // READ IT BACK. A connector that went with its tap is a joint
                // broken; two that still say they are joined are not.
                if (mine.IsValidObject && other.IsValidObject && mine.IsConnectedTo(other))
                {
                    untouched.Add(element.Id + " to " + partnerId
                        + " - Revit took the disconnect and the two are still joined");
                    continue;
                }
                disconnected++;
                pairs.Add(element.Id + " to " + partnerId);
            }
            catch (Exception ex)
            {
                untouched.Add(element.Id + " to " + partnerId + " - Revit refused: " + ex.Message);
            }
        }
    }

    foreach (var id in looked)
    {
        if (noConnectors.Contains(id))
            nothingToDisconnect.Add(id + " - no connectors were found on it");
        else if (!hadAJoint.Contains(id))
            nothingToDisconnect.Add(id + " - it is joined to nothing");
    }

    findings.Add("Broke " + disconnected + " joint(s)"
        + (withinSelectionOnly ? " between the elements given" : " on the elements given, including to things outside the selection")
        + ". NOTHING WAS DELETED - every fitting is still there, now with an open end.");

    if (disconnected > 0)
    {
        findings.Add("Breaking a joint can split one system into two or orphan the far side. "
            + "That is what was asked for. TRACE_CONNECTIVITY shows the shape that resulted.");
    }
}

if (nothingToDisconnect.Count > 0)
{
    findings.Add(nothingToDisconnect.Count + " element(s) had nothing to disconnect: "
        + string.Join("; ", nothingToDisconnect.ToArray()));
}

if (untouched.Count > 0)
{
    findings.Add(untouched.Count + " connection(s) were left alone: "
        + string.Join("; ", untouched.ToArray()));
}

// Why no joint was broken, in words (version 3, row 5b-2744) - only when none of
// the elements was free already.
var refused = disconnected == 0 && !nothingToDisconnect.Any(n => n.EndsWith("it is joined to nothing"))
    ? string.Join(" ", findings) : "";
