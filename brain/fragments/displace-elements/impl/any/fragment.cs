// NOT STANDALONE. Assumes `doc`, `elements`, `view`, `offset` and `putBack` are in
// scope; leaves `displaced`, `putBackIds`, `sets`, `report`, `leftOut` and
// `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// NOTHING IN THE MODEL MOVES. Revit draws the elements away from where they are,
// in ONE 3D view, through an element of its own called a displacement set. Every
// other view, every schedule and every clash still has them where they are.
//
// `offset` IS FROM THE REAL PLACE, not from where they stand now, so the same
// call twice gives the same picture. Elements already displaced as one set have
// that set moved; an element that is only part of a set is left out, because
// moving the set would move others nobody asked about.
//
// WHAT HANGS ON AN ELEMENT GOES WITH IT - the door in a wall, as Revit does when
// it is done by hand - and is counted in the answer. A part that cannot go, one
// already displaced in another set, and one that is not in the set when the set
// is moved again would stand apart from their host: each is named.
//
// PUTTING BACK removes the elements from their set, and deletes the set when none
// is left in it: Revit does not allow an empty one. Only the set is deleted, and
// what Revit says it deleted is checked to hold no element of the model handed in.

var displaced = new List<ElementId>();
var putBackIds = new List<ElementId>();
var sets = new List<ElementId>();
var report = new List<string>();
var leftOut = new List<string>();
var refused = "";

var back = (putBack ?? "").Trim().ToLowerInvariant();
if (back == "no" || back == "false" || back == "none") back = "";
if (back == "yes" || back == "true") back = "these";
// An element of a linked model has an id of ITS model: used here it would name
// some other element of this one. So it is set aside before any id is read.
Func<Element, bool> isOurs = e => e.Document != null && e.Document.Equals(doc);
var handed = elements == null ? new List<Element>()
    : elements.Where(e => e != null && isOurs(e)).GroupBy(e => e.Id).Select(g => g.First()).ToList();
if (elements != null && elements.Any(e => e != null && !isOurs(e)))
    leftOut.Add(string.Format("{0} element(s) are inside a linked model", elements.Count(e => e != null && !isOurs(e))));
var far = offset ?? XYZ.Zero;
var tiny = 0.01 / 304.8;
Func<XYZ, string> inMm = v => string.Join(", ", new[] { v.X, v.Y, v.Z }.Select(n => Math.Round(n * 304.8, 1)
    .ToString("0.#", System.Globalization.CultureInfo.InvariantCulture))) + " mm";

string holder = null;
if (doc.IsFamilyDocument)
    refused = "This is a family. Elements are displaced in a project's 3D view.";
else if (view == null || view.IsTemplate || !(view is View3D))
    refused = string.Format("{0} is not a 3D view. Revit displaces elements in a 3D view only.",
        view == null ? "Nothing" : "'" + view.Name + "'" + (view.IsTemplate ? " is a view template, and" : ""));
else if (back.Length > 0 && back != "these" && back != "all")
    refused = string.Format("putBack is '{0}'. Say these - the elements handed in - or all of this view.", putBack);
else if (back.Length > 0 && far.GetLength() > tiny)
    refused = "Say an offset or putBack, not both. Nothing was changed.";
else if (back != "all" && handed.Count == 0)
    refused = leftOut.Count > 0 ? "Nothing was changed: " + leftOut[0] + ", and no other was handed in."
        : "No element was handed in, so nothing was changed.";
else if (back.Length == 0 && far.GetLength() <= tiny)
    refused = "The offset is zero, so nothing would move. Say how far, in millimetres, such as 0,0,3000 - or putBack "
        + "to put displaced elements back.";
else if (doc.IsWorkshared && WorksharingUtils.GetCheckoutStatus(doc, view.Id, out holder) == CheckoutStatus.OwnedByOtherUser)
    refused = string.Format("'{0}' is borrowed by {1}. Nothing was changed.", view.Name, holder);
else if (back.Length == 0 && far.GetLength() < 30.0 / 304.8)
{
    // Metres typed for millimetres: 3 for 3000, up to 30 m. Refused only when it
    // is under a hundredth of EVERY element handed in, so nobody could see it.
    // 5 mm on a bolt is real and passes; so is 100 mm on a long pipe.
    var sizes = handed.Select(e => e.get_BoundingBox(null)).Where(b => b != null)
        .Select(b => (b.Max - b.Min).GetLength()).Where(s => s > 0).ToList();
    if (sizes.Count > 0 && far.GetLength() < sizes.Min() / 100.0)
        refused = string.Format("The offset is {0}, too small to be seen on elements of this size. It is typed in "
            + "millimetres: 3 metres up is 0,0,3000. Nothing was changed.", inMm(far));
}

// The family instances of this view by the element each is hosted on, read once.
// VERSION 3 (row 5b-2835): the braces keep `byHost` out of the reply, which prints
// every top-level variable: one line for each host in the view, 48 for one wall.
var hangingNotRead = new List<string>();
Func<ElementId, List<ElementId>> hostedOn;
{
Dictionary<ElementId, List<ElementId>> byHost = null;
hostedOn = id =>
{
    if (byHost == null)
    {
        byHost = new Dictionary<ElementId, List<ElementId>>();
        foreach (var instance in new FilteredElementCollector(doc, view.Id).OfClass(typeof(FamilyInstance))
            .Cast<FamilyInstance>())
        {
            Element on;
            try { on = instance.Host; }
            catch (Exception) { hangingNotRead.Add("id " + instance.Id + " (its host)"); continue; }
            if (on == null) continue;
            List<ElementId> parts;
            if (!byHost.TryGetValue(on.Id, out parts)) byHost[on.Id] = parts = new List<ElementId>();
            parts.Add(instance.Id);
        }
    }
    List<ElementId> found;
    return byHost.TryGetValue(id, out found) ? found : new List<ElementId>();
};
}

// The elements that hang on one: what Revit names for a displacement, what is
// inserted in it, and the instances hosted on it. VERSION 2: Revit 2024 named
// NOTHING for a wall with a door, so its own list alone left the door behind. One
// that will not answer is named: what hangs on it may have stayed behind.
Func<ElementId, IEnumerable<ElementId>> hanging = id =>
{
    var parts = new List<ElementId>();
    try { parts.AddRange(DisplacementElement.GetAdditionalElementsToDisplace(doc, view, id)); }
    catch (Exception) { hangingNotRead.Add("id " + id); }
    var host = doc.GetElement(id) as HostObject;
    if (host != null)
    {
        // The last is false: true would name what sits in a wall JOINED to this one.
        try { parts.AddRange(host.FindInserts(true, false, true, false)); }
        catch (Exception) { hangingNotRead.Add("id " + id); }
    }
    parts.AddRange(hostedOn(id));
    return parts.Where(part => part != id).Distinct().ToList();
};

// A part that hangs on an element and does not go with it, once each. An opening is
// a hole in its host: it is drawn wherever the host is, so it never stays behind.
var behind = new HashSet<ElementId>();
Action<Element, ElementId, string> staysBehind = (part, host, why) =>
{
    if (!(part is Opening) && behind.Add(part.Id))
        leftOut.Add(string.Format("id {0} ({1}) hangs on id {2} and does not go with it: {3}", part.Id,
            part.Category == null ? part.GetType().Name : part.Category.Name, host, why));
};

if (refused.Length == 0)
{
    // After a failed rebuild the model may not even be read: the whole call stops.
    var rebuildFailed = false;
    Action rebuild = () =>
    {
        try { doc.Regenerate(); }
        catch (Exception) { rebuildFailed = true; throw; }
    };

    using (var step = new SubTransaction(doc))
    {
        step.Start();
        try
        {
            // What is drawn in this view - path lines, tags, dimensions - by name,
            // while it can be read. Whatever goes with a set is said afterwards.
            var drawnHere = new Dictionary<ElementId, string>();
            foreach (var one in new FilteredElementCollector(doc).WherePasses(new ElementOwnerViewFilter(view.Id))
                .Concat(new FilteredElementCollector(doc).OfClass(typeof(DisplacementPath))))
                if (!(one is DisplacementElement))
                    drawnHere[one.Id] = one is DisplacementPath ? "displacement path line"
                        : one.Category == null ? one.GetType().Name : one.Category.Name;

            // ---- who is in which set now ---------------------------------------
            var loose = new List<ElementId>();
            var cameWith = new Dictionary<ElementId, ElementId>();   // a part taken along, by what it hangs on
            var inSet = new Dictionary<ElementId, HashSet<ElementId>>();
            if (back == "all")
            {
                foreach (var setId in DisplacementElement.GetDisplacementElementIds(view))
                {
                    var set = doc.GetElement(setId) as DisplacementElement;
                    if (set != null) inSet[setId] = new HashSet<ElementId>(set.GetDisplacedElementIds());
                }
                if (inSet.Count == 0) throw new InvalidOperationException("nothing is displaced in '" + view.Name + "'");
            }
            else
            {
                var asked = new HashSet<ElementId>(handed.Select(e => e.Id));
                foreach (var element in handed)
                {
                    var label = "id " + element.Id;
                    if (DisplacementElement.IsElementDisplacedInView(view, element.Id))
                    {
                        var setId = DisplacementElement.GetDisplacementElementId(view, element.Id);
                        HashSet<ElementId> members;
                        if (!inSet.TryGetValue(setId, out members)) inSet[setId] = members = new HashSet<ElementId>();
                        members.Add(element.Id);
                        var inThatSet = new HashSet<ElementId>(
                            ((DisplacementElement)doc.GetElement(setId)).GetDisplacedElementIds());
                        foreach (var id in hanging(element.Id))
                        {
                            members.Add(id);
                            // Drawn elsewhere than the element it hangs on, before and
                            // after: said, never passed over. Put back, one that was
                            // never displaced is where it belongs.
                            var part = doc.GetElement(id);
                            if (part == null || inThatSet.Contains(id) || asked.Contains(id)) continue;
                            if (DisplacementElement.IsElementDisplacedInView(view, id))
                                staysBehind(part, element.Id, "it is displaced in another set, which was not touched");
                            else if (back.Length == 0)
                                staysBehind(part, element.Id, !DisplacementElement.IsAllowedAsDisplacedElement(part)
                                    ? "Revit does not displace that kind of element"
                                    : "it is not in the set. Put the set back and displace them again to take it along");
                        }
                    }
                    else if (back.Length > 0) leftOut.Add(label + " is not displaced in this view");
                    else if (!DisplacementElement.IsAllowedAsDisplacedElement(element))
                        leftOut.Add(string.Format("{0} ({1}) is a kind of element Revit does not displace", label,
                            element.Category == null ? "no category" : element.Category.Name));
                    else
                    {
                        if (!loose.Contains(element.Id)) loose.Add(element.Id);
                        foreach (var id in hanging(element.Id))
                        {
                            var along = doc.GetElement(id);
                            if (along == null || loose.Contains(id) || asked.Contains(id)) continue;
                            if (!DisplacementElement.IsAllowedAsDisplacedElement(along))
                                staysBehind(along, element.Id, "Revit does not displace that kind of element");
                            else if (DisplacementElement.IsElementDisplacedInView(view, id))
                                staysBehind(along, element.Id, "it is displaced already, in another set");
                            else { loose.Add(id); cameWith[id] = element.Id; }
                        }
                    }
                }
            }

            // ---- put back --------------------------------------------------------
            // A set inside another set goes first, so its parent is free to go.
            if (back.Length > 0)
            {
                var toDo = inSet.Keys.ToList();
                while (toDo.Count > 0)
                {
                    var next = toDo.FirstOrDefault(id => !((DisplacementElement)doc.GetElement(id)).GetChildren()
                        .Any(child => toDo.Contains(child.Id)));
                    if (next == null) next = toDo[0];
                    toDo.Remove(next);
                    var set = (DisplacementElement)doc.GetElement(next);
                    var members = new HashSet<ElementId>(set.GetDisplacedElementIds());
                    var leaving = members.Where(id => inSet[next].Contains(id)).ToList();
                    if (leaving.Count < members.Count)
                    {
                        foreach (var id in leaving) set.RemoveDisplacedElement(doc.GetElement(id));
                    }
                    else if (set.GetChildren().Count > 0)
                    {
                        leftOut.Add(string.Format("the set of {0} element(s), id {1}, has other displaced sets hanging on "
                            + "it - put those back too, or all of this view", members.Count, next));
                        continue;
                    }
                    else
                    {
                        var gone = doc.Delete(next);
                        if (gone.Any(id => members.Contains(id)))
                            throw new InvalidOperationException("taking the set away would delete elements of the model");
                    }
                    putBackIds.AddRange(leaving);
                }
                rebuild();
                var still = putBackIds.Count(id => DisplacementElement.IsElementDisplacedInView(view, id));
                if (still > 0) throw new InvalidOperationException(still + " element(s) are still displaced afterwards");
                if (putBackIds.Count > 0)
                    report.Add(string.Format("{0} element(s) are drawn where they really are again in '{1}', read back",
                        putBackIds.Count, view.Name));
            }

            // ---- displaced ---------------------------------------------------------
            else
            {
                foreach (var pair in inSet)
                {
                    var set = (DisplacementElement)doc.GetElement(pair.Key);
                    var others = set.GetDisplacedElementIds().Count(id => !pair.Value.Contains(id));
                    if (others > 0 || set.GetChildren().Count > 0)
                    {
                        leftOut.Add(string.Format("id {0} is displaced together with {1}. Hand in the whole set, or put "
                            + "it back first", string.Join(", ", pair.Value.Where(id => handed.Any(e => e.Id == id))),
                            others > 0 ? others + " other element(s)" : "other sets that hang on it"));
                        continue;
                    }
                    // What its parent sets add stays; the rest is made up to `offset`.
                    var fromParents = set.GetAbsoluteDisplacement() - set.GetRelativeDisplacement();
                    set.SetRelativeDisplacement(far - fromParents);
                    sets.Add(set.Id);
                }
                if (loose.Count > 0)
                {
                    // What came along may not stop what was asked for: when Revit takes
                    // the elements asked for but not all of these together, each part is
                    // tried with them in turn, and one it will not take is named.
                    if (cameWith.Count > 0 && !DisplacementElement.CanElementsBeDisplaced(view, loose))
                    {
                        var together = loose.Where(id => !cameWith.ContainsKey(id)).ToList();
                        if (DisplacementElement.CanElementsBeDisplaced(view, together))
                        {
                            foreach (var id in loose.Where(id => cameWith.ContainsKey(id)))
                            {
                                together.Add(id);
                                if (DisplacementElement.CanElementsBeDisplaced(view, together)) continue;
                                together.Remove(id);
                                staysBehind(doc.GetElement(id), cameWith[id], "Revit does not displace it together with it");
                            }
                            loose = together;
                        }
                    }
                    if (!DisplacementElement.CanElementsBeDisplaced(view, loose))
                        throw new InvalidOperationException("Revit says these cannot be displaced together in this view");
                    var set = DisplacementElement.Create(doc, loose, far, view, null);
                    if (set == null) throw new InvalidOperationException("Revit made no displacement set");
                    sets.Add(set.Id);
                }
                rebuild();

                foreach (var setId in sets)
                {
                    var set = (DisplacementElement)doc.GetElement(setId);
                    var stands = set.GetAbsoluteDisplacement();
                    if ((stands - far).GetLength() > tiny)
                        throw new InvalidOperationException(string.Format("Revit drew them {0} away where {1} was asked",
                            inMm(stands), inMm(far)));
                    displaced.AddRange(set.GetDisplacedElementIds());
                }
                if (displaced.Count > 0)
                {
                    var along = displaced.Count(id => !handed.Any(e => e.Id == id));
                    report.Add(string.Format("{0} element(s) are drawn {1} from where they are, in '{2}' only, read back. "
                        + "Nothing in the model moved{3}", displaced.Count, inMm(far), view.Name, along == 0 ? ""
                            : string.Format(". {0} of them hang on the others and went with them", along)));
                }
            }
            var lost = drawnHere.Where(d => doc.GetElement(d.Key) == null).ToList();
            if (lost.Count > 0)
                report.Add(string.Format("WENT WITH IT in '{0}': {1}. One Undo brings them back", view.Name,
                    string.Join(", ", lost.GroupBy(d => d.Value).OrderBy(g => g.Key).Select(g => g.Count() + " " + g.Key))));
            // A tag or a dimension on what now stands elsewhere, in this view.
            var hangsOn = new LogicalOrFilter(new ElementClassFilter(typeof(Dimension)),
                new ElementClassFilter(typeof(IndependentTag)));
            var marked = displaced.Concat(putBackIds).Select(id => doc.GetElement(id)).Where(e => e != null)
                .SelectMany(e => e.GetDependentElements(hangsOn)).Distinct().Count(id => drawnHere.ContainsKey(id));
            if (marked > 0)
                report.Add(string.Format("{0} tag(s) and dimension(s) in this view are on them - look at where those stand "
                    + "now", marked));
            if (hangingNotRead.Count > 0 && displaced.Count + putBackIds.Count > 0)
                report.Add("NOT READ: what hangs on " + string.Join(", ", hangingNotRead.Distinct())
                    + ", so a door or another hosted part may stand apart from it - look at it");
            step.Commit();
            if (displaced.Count == 0 && putBackIds.Count == 0)
                refused = "Nothing was changed. " + string.Join(". ", leftOut) + ".";
        }
        catch (Exception thrown)
        {
            if (rebuildFailed)
                throw new InvalidOperationException("Revit could not rebuild the model after the elements were displaced "
                    + "or put back, so the whole call was stopped and nothing is kept.", thrown);
            if (step.GetStatus() == TransactionStatus.Started) step.RollBack();
            displaced.Clear();
            putBackIds.Clear();
            sets.Clear();
            report.Clear();
            refused = "Nothing was changed in '" + view.Name + "': " + thrown.Message.TrimEnd('.') + ".";
        }
    }
}
