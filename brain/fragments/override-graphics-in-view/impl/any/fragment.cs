// NOT STANDALONE. Assumes `view`, `elements`, `overrides` and `linksOnly` are
// in scope, and leaves `overridden`, `skipped`, `wrapsFollowed`, `notALink`,
// `refused` and `appliedTo` behind.
//
// VERSION 4 (2026-12-28, row 5b-2973) - AN ELEMENT THE VIEW DOES NOT SHOW IS NAMED.
// The look was set on it and counted, nothing moved on screen, and nothing said so.
// It is still set; one line in `refused` gives the ids.
//
// VERSION 3 (2026-12-28, row 5b-2509) - EVERY ELEMENT IN `skipped` SAYS WHY, in
// `refused`. Version 2 left out an element of another model, and one that is not
// a link where links were asked for, with an id and no reason, and passed over
// insulation Revit would not take in silence. The elements with one reason are
// on one line, where version 2 wrote a line for each. What is set is unchanged.
//
// VERSION 2 (2026-11-01) - SET_LINK_GRAPHICS MERGED IN, on the owner's
// instruction ("make sure there is no duplicate tools"). A linked model is ONE
// element in the host, so one override on its instance covers everything
// inside it - this card's job, handed a link. What that card had that this
// lacked:
//
//   `linksOnly` - asked for a LINK, anything handed in that is not a link
//   instance is counted in `notALink` and NOT overridden. A model element
//   handed in by mistake must not be quietly greyed as though it were a link.
//   Left out it is false, and every element is overridden as version 1 did.
//
//   A VIEW TEMPLATE IS REFUSED BY NAME. An element override is set on a real
//   view; set on a template it would look as if it worked. A view that takes
//   no override at all is refused with its type named, and no view given is
//   said - in `refused`, beside every element in `skipped` as before.
//
//   A REVIT REFUSAL IS CAUGHT PER ELEMENT. Version 1 let SetElementOverrides
//   throw out of the fragment, which aborts the caller's transaction - work
//   this fragment never saw. Now the element is skipped, Revit's words are in
//   `refused`, and the rest go on.
//
//   A LINK'S OVERRIDE IS READ BACK, NAMED BY ITS FILE - the link TYPE's name,
//   the one a person recognises; two placements of one file are reported
//   separately - with the halftone and transparency the view now holds, in
//   `appliedTo`. What was sent is not evidence the view took it.
//
//   THE TEMPLATE WINS, AND THAT IS SAID. A view following a template that
//   controls V/G overrides keeps the template's look whatever is set here, so
//   after any override on such a view a sentence in `refused` names the view
//   and REPORT_VIEW_TEMPLATE_CONTROL.
//
//   WHAT A HOST CATEGORY OVERRIDE DOES TO A LINK (row 5b-2791). It reaches a link
//   shown By Host View - seen on Revit 2024, 2026-12-28: a link's walls took the
//   host's colour. SET_LINK_GRAPHICS said it never does. It does not reach a link
//   shown By Linked View or Custom with its own categories, from Revit's own dialog,
//   not looked at. The link's instance, here, greys it whole whichever way it is
//   shown. Overriding categories INSIDE a link is still not done - the collector it
//   needs is absent on Revit 2020.
//
// ASSUMES AN OPEN TRANSACTION. Golden Rule 16 - the TransactionGroup belongs to
// the operation, so a grayout of six categories is ONE undo entry.
//
// THE VIEW IS CHECKED ONCE, NOT PER ELEMENT, AND IT IS CHECKED FIRST.
//
// SetElementOverrides throws on a view that cannot carry overrides - a
// schedule, a sheet, or a view whose template controls V/G. Catching that
// per element would turn one answerable refusal into one exception per element
// and a half-applied view, which is the state hardest to explain and hardest
// to undo.
//
// So the view is asked once. If it cannot take overrides, NOTHING is attempted
// and every element is reported skipped - a clean refusal the caller can turn
// into a sentence about the view template, rather than a partial result.
//
// AreGraphicsOverridesAllowed() is the call that knows about all three cases at
// once, including the template one, which is the case that actually happens in
// real projects: the user asks for the grayout, the view has a template, and
// nothing appears to happen.
//
// THIS REPLACES THE ELEMENT'S WHOLE OVERRIDE. IT DOES NOT MERGE.
//
// `SetElementOverrides` writes the settings object wholesale, so anything the
// element already had that this object does not carry is GONE - a colour set
// last week disappears when somebody sets halftone today. Nothing warns.
//
// It is the CALLER that has to know this, because the settings arrive already
// built (see the compatibility note for why). To change one aspect and keep the
// rest, read the element's current overrides with `view.GetElementOverrides(id)`,
// modify that object, and pass it here. Building a fresh
// OverrideGraphicSettings and setting one property on it is the mistake, and it
// looks completely reasonable in the code that makes it.
//
// ===========================================================================
// INSULATION AND LINING TAKE THE LOOK OF THE RUN THEY WRAP.
// ===========================================================================
//
// The owner's standing rule, and HIGHLIGHT_VS_REST has followed it since it was
// written: make a duct red and leave its insulation alone, and the red sits
// inside a jacket of the old colour. Until 2026-09-23 this fragment overrode
// the run and not the wrap. Now every element it overrides passes the SAME
// settings to its own insulation and lining, where the view shows them.
//
// ONE DIRECTION ONLY: RUN TO WRAP, and that is deliberate. A look handed to
// the WRAPS alone - a grayout's quiet grey insulation layer is exactly that -
// must not drag the run along, so a wrap handed in never pulls in its run.
//
// SO THE ORDER NOW MATTERS IN A GRAYOUT. Bringing the services forward through
// this fragment brings their insulation forward with them, and an element
// override beats a category one. A job that wants the insulation to keep a
// look of its own gives the insulation that look AFTER the services, through
// this fragment - not before, and not by category.
//
// GetInsulationIds and GetLiningIds THROW for an element that cannot be
// wrapped, so catching per element IS the test, as in HIGHLIGHT_VS_REST. A wrap
// the view will not take is passed over rather than allowed to lose the rest.

var overridden = 0;
var skipped = new List<ElementId>();
var wrapsFollowed = 0;
var notALink = 0;
var refused = new List<string>();
var appliedTo = new List<string>();

// Grouped by the reason, so forty elements left for one thing are one line
// (version 3).
var reasons = new Dictionary<string, List<ElementId>>();
Action<ElementId, string> leave = (id, said) =>
{
    if (!reasons.ContainsKey(said)) reasons[said] = new List<ElementId>();
    reasons[said].Add(id);
};
Func<Exception, string> words = failure => (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.');

var viewProblem = "";
if (view == null || !view.IsValidObject)
    viewProblem = "no view was given, so no graphics were changed";
else if (view.IsTemplate)
    viewProblem = string.Format("'{0}' is a view template. An element override is set on a real view - set it "
        + "there, then capture the view as a template", view.Name);
else if (!view.AreGraphicsOverridesAllowed())
    viewProblem = string.Format("'{0}' ({1}) does not accept graphic overrides at all, so nothing was changed",
        view.Name, view.ViewType);

if (viewProblem.Length > 0)
{
    // Every element, so the caller's count still adds up and "nothing happened"
    // is reported as a fact rather than inferred from a zero.
    refused.Add(viewProblem);
    foreach (var element in elements) if (element != null) skipped.Add(element.Id);
}
else
{
    var document = view.Document;

    // What was handed in. A wrap that is here on its own takes the look as one
    // of the elements, and is counted there rather than as a follower.
    var handedIds = new HashSet<ElementId>();
    foreach (var element in elements) if (element != null) handedIds.Add(element.Id);

    // What the view shows, asked for once. A wrap outside the view has nothing to
    // override, and counting it would pad the report. VERSION 4: an element outside
    // it is still given the look, and is named.
    HashSet<ElementId> shownInView = null;
    var wrapsDone = new HashSet<ElementId>();
    var notShown = new List<ElementId>();
    var shownNotTold = new List<ElementId>();
    var viewNotListed = false;
    // 1 it is shown, 0 it is not, -1 it cannot be told. The rule of
    // DIMENSION_ELEMENT_FACES and TAG_ELEMENTS_IN_VIEW: a stacked wall, a curtain
    // wall, an assembly or a beam system is shown when a piece of it is; where the
    // view shows an element's PARTS it cannot be told.
    Func<Element, int> seenHere = lookedFor =>
    {
        if (shownInView == null)
        {
            shownInView = new HashSet<ElementId>();
            try
            {
                foreach (var shown in new FilteredElementCollector(document, view.Id).WhereElementIsNotElementType())
                    shownInView.Add(shown.Id);
            }
            catch (Exception) { viewNotListed = true; }
        }
        if (viewNotListed) return -1;
        if (shownInView.Contains(lookedFor.Id)) return 1;
        try
        {
            var piecesOfIt = new List<ElementId>();
            var asWall = lookedFor as Wall;
            if (asWall != null && asWall.IsStackedWall) piecesOfIt.AddRange(asWall.GetStackedWallMemberIds());
            if (asWall != null && asWall.CurtainGrid != null)
            {
                piecesOfIt.AddRange(asWall.CurtainGrid.GetPanelIds());
                piecesOfIt.AddRange(asWall.CurtainGrid.GetMullionIds());
            }
            if (lookedFor is AssemblyInstance) piecesOfIt.AddRange(((AssemblyInstance)lookedFor).GetMemberIds());
            if (lookedFor is BeamSystem) piecesOfIt.AddRange(((BeamSystem)lookedFor).GetBeamIds());
            if (piecesOfIt.Any(pieceId => shownInView.Contains(pieceId))) return 1;
            if (PartUtils.HasAssociatedParts(document, lookedFor.Id)
                && PartUtils.GetAssociatedParts(document, lookedFor.Id, true, true).Any(partId => shownInView.Contains(partId))) return -1;
        }
        catch (Exception) { return -1; }
        return 0;
    };

    foreach (var element in elements)
    {
        // An element from another document, or one already deleted, cannot be
        // overridden here. Reported rather than thrown: one bad id in a list of
        // four hundred must not lose the other three hundred and ninety-nine.
        if (element == null || !element.IsValidObject ||
            element.Document == null || !element.Document.Equals(view.Document))
        {
            if (element != null)
            {
                skipped.Add(element.Id);
                leave(element.Id, !element.IsValidObject || element.Document == null
                    ? "no longer in the model"
                    : "in another model, '" + element.Document.Title + "' - what is inside a link takes the link's own look here");
            }
            continue;
        }

        // ASKED FOR A LINK (version 2, from SET_LINK_GRAPHICS), anything else
        // is counted and left alone.
        var link = element as RevitLinkInstance;
        if (linksOnly && link == null)
        {
            notALink++;
            skipped.Add(element.Id);
            leave(element.Id, "not a linked model, and only links were asked for");
            continue;
        }

        // Named by the link TYPE - the file name a person recognises.
        var linkName = "";
        if (link != null)
        {
            linkName = "(a link whose file cannot be named)";
            try
            {
                var linkType = document.GetElement(link.GetTypeId()) as RevitLinkType;
                if (linkType != null) linkName = linkType.Name;
            }
            catch (Exception) { }
        }

        // A REVIT REFUSAL IS CAUGHT HERE (version 2): one element's problem,
        // never the caller's transaction.
        try
        {
            view.SetElementOverrides(element.Id, overrides);
        }
        catch (Exception ex)
        {
            skipped.Add(element.Id);
            leave(element.Id, (link != null ? "the link '" + linkName + "', and " : "") + "Revit refused the override: " + words(ex));
            continue;
        }
        overridden++;

        // SET, AND IS IT ON SCREEN (version 4). The look is kept either way: it
        // shows as soon as the view does.
        var seen = seenHere(element);
        if (seen == 0) notShown.Add(element.Id);
        else if (seen < 0) shownNotTold.Add(element.Id);

        // A LINK'S OVERRIDE, READ BACK OFF THE VIEW (version 2).
        if (link != null)
        {
            try
            {
                var after = view.GetElementOverrides(link.Id);
                if (after == null)
                    refused.Add(string.Format("'{0}' in '{1}' - the override was accepted and a read back finds "
                        + "none on the link", linkName, view.Name));
                else
                    appliedTo.Add(string.Format("'{0}' in '{1}': halftone {2}, transparency {3}%", linkName,
                        view.Name, after.Halftone, after.Transparency));
            }
            catch (Exception ex)
            {
                refused.Add(string.Format("'{0}' in '{1}' - overridden and could not be read back: {2}",
                    linkName, view.Name, ex.Message));
            }
        }

        // The run's insulation and lining take the same look. See the header.
        var wraps = new List<ElementId>();
        try { foreach (var wrapId in InsulationLiningBase.GetInsulationIds(document, element.Id)) wraps.Add(wrapId); }
        catch { }
        try { foreach (var wrapId in InsulationLiningBase.GetLiningIds(document, element.Id)) wraps.Add(wrapId); }
        catch { }

        foreach (var wrapId in wraps)
        {
            if (handedIds.Contains(wrapId) || !wrapsDone.Add(wrapId)) continue;

            if (!shownInView.Contains(wrapId)) continue;

            try
            {
                view.SetElementOverrides(wrapId, overrides);
                wrapsFollowed++;
            }
            catch (Exception ex)
            {
                leave(wrapId, "insulation or lining whose run took the look, and Revit refused the same on it: " + words(ex));
            }
        }
    }

    Func<List<ElementId>, string> tenOf = which => "id " + string.Join(", ", which.Take(10))
        + (which.Count > 10 ? " and " + (which.Count - 10) + " more" : "");
    if (notShown.Count > 0)
        refused.Add(string.Format("{0} of them {1} not shown in '{2}' now ({3}), so nothing changes on it there. The look is "
            + "set and shows when the view shows {4}", notShown.Count, notShown.Count == 1 ? "is" : "are", view.Name,
            tenOf(notShown), notShown.Count == 1 ? "it" : "them"));
    if (shownNotTold.Count > 0)
        refused.Add(string.Format("whether '{0}' shows {1} of them could not be told ({2}) - look at the view", view.Name,
            shownNotTold.Count, tenOf(shownNotTold)));
    foreach (var reason in reasons.Take(10))
        refused.Add(string.Format("{0} element(s) in '{1}' left as they were - {2}: id {3}{4}", reason.Value.Count,
            view.Name, reason.Key, string.Join(", ", reason.Value.Take(10)),
            reason.Value.Count > 10 ? " and " + (reason.Value.Count - 10) + " more" : ""));
    if (reasons.Count > 10)
        refused.Add(string.Format("and {0} more element(s), for {1} other reason(s)",
            reasons.Skip(10).Sum(r => r.Value.Count), reasons.Count - 10));
}

// THE TEMPLATE WINS, AND IT IS SAID (version 2, from SET_LINK_GRAPHICS). The
// write succeeds and the picture does not move, which is the hardest of these
// to diagnose from a result that only counts successes.
if (viewProblem.Length == 0 && overridden > 0 && view.ViewTemplateId != ElementId.InvalidElementId)
{
    refused.Add(string.Format("'{0}' follows a view template. If it still looks the same, that template controls "
        + "V/G overrides and wins over what was just set here - REPORT_VIEW_TEMPLATE_CONTROL says whether it does",
        view.Name));
}
