// NOT STANDALONE. Assumes `doc`, `sourceView`, `targetViews` and
// `sunSettings` are in scope; leaves `viewsCopied`, `viewsPartly`, `sunCopied`, `readBack`,
// `blockedByTemplate`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry:
// the template made, the copy onto every view and the template's removal are
// all inside the caller's transaction.
//
// WHY A VIEW TEMPLATE. Cast Shadows, Show Ambient Shadows, Ambient Light and
// Photographic Exposure have no member on any release 2020 to 2027 - read off
// every release's RevitAPI.xml on 2026-10-24, and SET_GRAPHIC_DISPLAY_OPTIONS
// says the same. But a view template carries the settings of the Graphic
// Display Options dialog, and ApplyViewTemplateParameters copies what a
// template includes onto a view once, leaving no link. So the modeller ticks
// Cast Shadows once by hand and this spreads every tick in the dialog - those
// four included - to the rest.
//
// VERSION 2 (2026-12-28, row 5b-2706) - THE DIALOG IS SEVERAL SETTINGS IN A
// TEMPLATE, NOT ONE. Version 1 included GRAPHIC_DISPLAY_OPTIONS alone, which no
// template lists: on Revit 2024, from a 3D view with sun 80, transparency 20
// and a gradient onto another, not one value moved, and the answer was KEPT
// with "0 of 1 view(s) read back". A template lists Model Display, Shadows,
// Sketchy Lines, Lighting, Photographic Exposure, Background and Depth Cueing
// each on its own line. Now every one the template has is included. A target
// whose own template holds SOME of them keeps those and is asked for the rest;
// a view that takes only part is in `viewsPartly`; and when no view took
// anything the call is REFUSED, each view put back as it was.
//
// HOW. A source VIEW: CreateViewTemplate makes a template of it, its include
// list is narrowed to those settings, it is applied to each target, then
// deleted - no template is left behind. A source TEMPLATE (one the project
// already has) is used as it is: its include list is narrowed for the copy and
// put back afterwards, read back. A source view GOVERNED by a template that
// holds every one of them shows that template's settings, so that template is
// the source; one that holds only some, and the view itself is the source.
//
// A TARGET GOVERNED BY A TEMPLATE THAT HOLDS EVERY ONE OF THEM WILL NOT TAKE
// THEM - Revit applies only what the target's own template leaves free. Such
// views are NAMED with their template, never counted.
//
// READ BACK. What the API can read - the visual style, sun and shadow
// intensity, silhouettes, smooth lines, transparency, sketchy lines and the
// background type - is read on each target and compared with the source; a
// view counts only when every one it was asked for matches. The four with no
// member cannot be read: the answer says so and names the views to look at.
//
// THE SUN COMES TOO, UNLESS sunSettings IS "keep". The modeller asked on
// 2026-10-24 for every setting, the sun included. Whether a template carries
// a view's Sun Setting is not known from the API reference, so the source
// view's own sun is copied member by member - the study, its dates and times,
// sunrise to sunset, the interval, the angles, relative to view and the
// ground plane - and read back on each target. A template as the source has
// no sun of its own to give: said, not guessed.
//
// A TEMPLATE THAT CANNOT BE DELETED OR PUT BACK THROWS, so the caller's
// transaction rolls everything back - Article 8, nothing half-done kept.

var viewsCopied = 0;
var sunCopied = 0;
var readBack = "";
var blockedByTemplate = new List<string>();
string refused = null;
var findings = new List<string>();

// THE DIALOG'S SETTINGS AS A TEMPLATE LISTS THEM (version 2). A template holds
// one line for each, never one for the dialog; the dialog's own id is kept for
// a release or a kind of view that would list it. All nine are on 2020 to 2027.
// Show Hidden Lines is a setting of its own in a template and is not copied.
var displayOptionsId = new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS);
const string wholeDialog = "Graphic Display Options";
var displayParts = new Dictionary<ElementId, string>
{
    { displayOptionsId, wholeDialog },
    { new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_MODEL), "Model Display" },
    { new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_SHADOWS), "Shadows" },
    { new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_SKETCHY_LINES), "Sketchy Lines" },
    { new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_LIGHTING), "Lighting" },
    { new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_SS_INTENSITY), "Sun and Shadow Intensity" },
    { new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_PHOTO_EXPOSURE), "Photographic Exposure" },
    { new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_BACKGROUND), "Background" },
    { new ElementId(BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_FOG), "Depth Cueing" }
};
var viewsPartly = new List<string>();

// What the API can read of one view's Graphic Display Options: the setting it
// belongs to, its name, its value. Empty when Revit would not read them.
Func<View, List<string[]>> readable = v =>
{
    try
    {
        var model = v.GetViewDisplayModel();
        var sketchy = v.GetSketchyLines();
        return new List<string[]>
        {
            new[] { "Model Display", "style", v.DisplayStyle.ToString() },
            new[] { "Lighting", "sun", v.SunlightIntensity.ToString() },
            new[] { "Lighting", "shadow", v.ShadowIntensity.ToString() },
            new[] { "Model Display", "silhouettes", model.EnableSilhouettes ? "on" : "off" },
            new[] { "Model Display", "smooth lines", model.SmoothEdges ? "on" : "off" },
            new[] { "Model Display", "transparency", model.Transparency.ToString() },
            new[] { "Sketchy Lines", "sketchy", sketchy.EnableSketchyLines ? "on " + sketchy.Jitter + "/" + sketchy.Extension : "off" },
            new[] { "Background", "background", v.GetBackground().Type.ToString() }
        };
    }
    catch (Exception) { return new List<string[]>(); }
};
Func<List<string[]>, string> saidOf = read => read.Count == 0 ? "not readable"
    : string.Join(", ", read.Select(r => r[1] + " " + r[2]));
var copySun = (sunSettings ?? "").Trim().ToLowerInvariant() != "keep";

// The display settings a template HAS, ticked or not, and the ones it HOLDS -
// included, not left free. The whole dialog as one setting stands for them all.
Func<IEnumerable<ElementId>, List<string>> namesOf = ids =>
{
    var has = new HashSet<ElementId>(ids.Where(id => displayParts.ContainsKey(id)));
    return displayParts.Where(p => p.Value != wholeDialog && (has.Contains(p.Key) || has.Contains(displayOptionsId)))
        .Select(p => p.Value).ToList();
};
Func<View, List<string>> partsOf = t => t == null ? new List<string>() : namesOf(t.GetTemplateParameterIds());
Func<View, List<string>> heldBy = t =>
{
    if (t == null) return new List<string>();
    var leftFree = t.GetNonControlledTemplateParameterIds();
    return namesOf(t.GetTemplateParameterIds().Where(id => !leftFree.Contains(id)));
};
Func<View, bool> holdsThemAll = t => t != null && partsOf(t).Count > 0 && heldBy(t).Count == partsOf(t).Count;

// ---- the source ----
View template = null;
var madeTemplate = false;
var sourceWord = "";
if (sourceView == null) refused = "No source view was named, so NOTHING WAS CHANGED.";
else if (sourceView.IsTemplate)
{
    if (partsOf(sourceView).Count == 0)
        refused = "The view template '" + sourceView.Name + "' holds no Graphic Display Options. NOTHING WAS CHANGED.";
    else
    {
        template = sourceView;
        sourceWord = "the view template '" + sourceView.Name + "'";
    }
}
else if (!sourceView.HasDisplayStyle())
    refused = "'" + sourceView.Name + "' has no Graphic Display Options - Revit gives them to views with a visual style. "
        + "NOTHING WAS CHANGED.";
else
{
    var governing = doc.GetElement(sourceView.ViewTemplateId) as View;
    if (holdsThemAll(governing))
    {
        template = governing;
        sourceWord = "the view template '" + governing.Name + "', which governs '" + sourceView.Name + "'";
        findings.Add("'" + sourceView.Name + "' shows the Graphic Display Options of its view template '" + governing.Name
            + "', so those were copied");
    }
    else if (!sourceView.IsViewValidForTemplateCreation())
        refused = "Revit makes no view template from '" + sourceView.Name + "', so its Graphic Display Options cannot be "
            + "carried. NOTHING WAS CHANGED.";
    else sourceWord = "'" + sourceView.Name + "'";
}

// ---- the targets, each checked before anything is made ----
var targets = new List<View>();
if (refused == null)
{
    var skipped = new List<string>();
    foreach (var view in targetViews ?? new List<View>())
    {
        if (view == null) continue;
        if (view.Id == sourceView.Id || (template != null && view.Id == template.Id))
        {
            skipped.Add("'" + view.Name + "' is the source itself - name another view");
            continue;
        }
        if (view.IsTemplate) { skipped.Add("'" + view.Name + "' is a view template - name a view"); continue; }
        if (!view.HasDisplayStyle()) { skipped.Add("'" + view.Name + "' has no Graphic Display Options"); continue; }
        var own = doc.GetElement(view.ViewTemplateId) as View;
        if (holdsThemAll(own))
        {
            blockedByTemplate.Add("'" + view.Name + "' - its view template '" + own.Name + "' holds its Graphic Display "
                + "Options; copy onto that template's views by changing the template, or untick in it what should be copied: " + string.Join(", ", heldBy(own)));
            continue;
        }
        if (!targets.Any(t => t.Id == view.Id)) targets.Add(view);
    }
    if (skipped.Count > 0 && targets.Count > 0) findings.Add("Not copied to: " + string.Join("; ", skipped));
    if (targets.Count == 0)
        refused = "No view named can take Graphic Display Options from " + sourceWord
            + (blockedByTemplate.Count > 0 && skipped.Count == 0 ? " - every one is held by its own view template" : "")
            + (skipped.Count > 0 ? " - " + string.Join("; ", skipped.Take(10)) + (skipped.Count > 10 ? " and " + (skipped.Count - 10) + " more" : "") : "")
            + ". NOTHING WAS CHANGED.";
}

// ---- copy ----
if (refused == null)
{
    if (template == null)
    {
        template = sourceView.CreateViewTemplate();
        madeTemplate = true;
    }
    var wasFree = template.GetNonControlledTemplateParameterIds().ToList();
    var carried = partsOf(template);
    // A PROJECT TEMPLATE KEEPS A VALUE FOR A SETTING IT DOES NOT TICK. The whole
    // dialog of the source is what is copied, so that one goes too - and is said.
    var notTicked = carried.Except(heldBy(template)).ToList();
    if (!madeTemplate && notTicked.Count > 0)
        findings.Add("Not ticked in the view template '" + template.Name + "', and copied with the rest as it holds them: "
            + string.Join(", ", notTicked));
    template.SetNonControlledTemplateParameterIds(template.GetTemplateParameterIds()
        .Where(id => !displayParts.ContainsKey(id)).ToList());

    var want = readable(madeTemplate ? sourceView : template);

    // ---- the sun, member by member ----
    SunAndShadowSettings sourceSun = null;
    if (copySun && !sourceView.IsTemplate)
    {
        try { sourceSun = sourceView.SunAndShadowSettings; } catch (Exception) { sourceSun = null; }
    }
    if (copySun && sourceSun == null)
        findings.Add(sourceView.IsTemplate
            ? "A view template has no Sun Setting of its own, so the sun was not copied - name a view as the source for that"
            : "'" + sourceView.Name + "' gives Revit's API no sun settings, so the sun was not copied");
    // Returns null when every sun member reads back as the source's; else why not.
    Func<View, string> copySunTo = view =>
    {
        SunAndShadowSettings sun = null;
        try { sun = view.SunAndShadowSettings; } catch (Exception) { sun = null; }
        if (sun == null) return "'" + view.Name + "' gives Revit's API no sun settings - its sun was not copied";
        if (sun.Id == sourceSun.Id) return null;
        var refusedBits = new List<string>();
        Action<string, Action> attempt = (what, act) =>
        {
            try { act(); }
            catch (Exception ex) { refusedBits.Add(what + " (" + ex.Message + ")"); }
        };
        attempt("study", () => sun.SunAndShadowType = sourceSun.SunAndShadowType);
        attempt("start", () => sun.StartDateAndTime = DateTime.SpecifyKind(sourceSun.StartDateAndTime, DateTimeKind.Utc));
        attempt("end", () => sun.EndDateAndTime = DateTime.SpecifyKind(sourceSun.EndDateAndTime, DateTimeKind.Utc));
        attempt("sunrise to sunset", () => sun.SunriseToSunset = sourceSun.SunriseToSunset);
        if (sun.IsTimeIntervalValid(sourceSun.TimeInterval)) attempt("interval", () => sun.TimeInterval = sourceSun.TimeInterval);
        attempt("azimuth", () => sun.Azimuth = sourceSun.Azimuth);
        attempt("altitude", () => sun.Altitude = sourceSun.Altitude);
        attempt("relative to view", () => sun.RelativeToView = sourceSun.RelativeToView);
        attempt("ground plane", () =>
        {
            sun.UsesGroundPlane = sourceSun.UsesGroundPlane;
            if (sourceSun.UsesGroundPlane && sun.IsGroundPlaneLevelValid(sourceSun.GroundPlaneLevelId))
                sun.GroundPlaneLevelId = sourceSun.GroundPlaneLevelId;
        });
        var differs = new List<string>();
        if (sun.SunAndShadowType != sourceSun.SunAndShadowType) differs.Add("study");
        if (sun.StartDateAndTime != sourceSun.StartDateAndTime) differs.Add("start");
        if (sourceSun.SunAndShadowType != SunAndShadowType.StillImage && sourceSun.SunAndShadowType != SunAndShadowType.Lighting)
        {
            if (sun.EndDateAndTime != sourceSun.EndDateAndTime) differs.Add("end");
            if (sun.SunriseToSunset != sourceSun.SunriseToSunset) differs.Add("sunrise to sunset");
            if (sun.TimeInterval != sourceSun.TimeInterval) differs.Add("interval");
        }
        if (sourceSun.SunAndShadowType == SunAndShadowType.Lighting)
        {
            if (Math.Abs(sun.Azimuth - sourceSun.Azimuth) > 1e-6) differs.Add("azimuth");
            if (Math.Abs(sun.Altitude - sourceSun.Altitude) > 1e-6) differs.Add("altitude");
            if (sun.RelativeToView != sourceSun.RelativeToView) differs.Add("relative to view");
        }
        if (sun.UsesGroundPlane != sourceSun.UsesGroundPlane
            || (sourceSun.UsesGroundPlane && sun.GroundPlaneLevelId != sourceSun.GroundPlaneLevelId)) differs.Add("ground plane");
        if (differs.Count == 0 && refusedBits.Count == 0) return null;
        return "'" + view.Name + "' did not take the whole sun of '" + sourceView.Name + "'"
            + (differs.Count > 0 ? " - reads differently: " + string.Join(", ", differs) : "")
            + (refusedBits.Count > 0 ? " - Revit refused: " + string.Join("; ", refusedBits) : "");
    };
    // A sun as one line, only to tell whether a copy moved it.
    Func<View, string> sunLine = v =>
    {
        try
        {
            var s = v.SunAndShadowSettings;
            return s == null ? "" : s.SunAndShadowType + "|" + s.StartDateAndTime.Ticks + "|" + s.EndDateAndTime.Ticks + "|"
                + s.SunriseToSunset + "|" + s.TimeInterval + "|" + s.Azimuth + "|" + s.Altitude + "|" + s.RelativeToView + "|"
                + s.UsesGroundPlane + "|" + s.GroundPlaneLevelId;
        }
        catch (Exception) { return ""; }
    };
    var lines = new List<string>();
    var noneFree = 0;
    foreach (var view in carried.Count == 0 ? new List<View>() : targets)
    {
        // WHAT THIS VIEW'S OWN TEMPLATE HOLDS stays as it is (version 2): the
        // rest is copied, and the held settings are named and not compared.
        var held = heldBy(doc.GetElement(view.ViewTemplateId) as View).Where(p => carried.Contains(p)).ToList();
        var free = carried.Where(p => !held.Contains(p)).ToList();
        if (free.Count == 0)
        {
            noneFree++;
            blockedByTemplate.Add("'" + view.Name + "' - its view template '" + doc.GetElement(view.ViewTemplateId).Name
                + "' holds every display setting " + sourceWord + " has: " + string.Join(", ", held));
            continue;
        }
        if (held.Count > 0)
            findings.Add("'" + view.Name + "' keeps " + string.Join(", ", held) + " from its view template '"
                + doc.GetElement(view.ViewTemplateId).Name + "'; the rest was asked of it: " + string.Join(", ", free));

        var before = readable(view);
        var after = before;
        string applyRefused = null;
        var moved = new List<string>();
        var still = new List<string>();
        using (var trial = new SubTransaction(doc))
        {
            trial.Start();
            try { view.ApplyViewTemplateParameters(template); }
            catch (Exception ex) { applyRefused = ex.Message; }
            if (applyRefused == null)
            {
                doc.Regenerate();
                after = readable(view);
                for (var i = 0; i < want.Count; i++)
                {
                    if (!free.Contains(want[i][0]) || i >= after.Count) continue;
                    if (i >= before.Count || after[i][2] != before[i][2]) moved.Add(after[i][1]);
                    if (after[i][2] != want[i][2]) still.Add(after[i][1] + " " + after[i][2] + ", not " + want[i][2]);
                }
                if (want.Count == 0) still.Add("the source's display settings could not be read, so nothing can be compared");
                else if (after.Count != want.Count) still.Add("its display settings could not be read back");
            }
            // NOTHING THAT CAN BE READ CAME ACROSS: put back, so that "left as
            // it was" is true of the ones nobody can read too.
            if (applyRefused != null || (still.Count > 0 && moved.Count == 0)) trial.RollBack();
            else trial.Commit();
        }
        var tookDisplay = applyRefused == null && (still.Count == 0 || moved.Count > 0);

        var sunMoved = false;
        if (copySun && sourceSun != null)
        {
            var sunBefore = sunLine(view);
            var sunNote = copySunTo(view);
            if (sunNote == null) sunCopied++;
            else findings.Add(sunNote);
            sunMoved = sunLine(view) != sunBefore;
        }

        if (tookDisplay && still.Count == 0 && held.Count > 0)
            viewsPartly.Add("'" + view.Name + "' took " + string.Join(", ", free) + " and keeps " + string.Join(", ", held)
                + " from its own view template");
        else if (tookDisplay && still.Count == 0)
        {
            viewsCopied++;
            lines.Add("'" + view.Name + "': " + saidOf(after) + (moved.Count == 0 ? " (readable settings were already the same)" : ""));
        }
        else if (tookDisplay)
            viewsPartly.Add("'" + view.Name + "' took " + string.Join(", ", moved) + " and not the rest: " + string.Join("; ", still)
                + (sunMoved ? "; its sun changed too" : ""));
        else
        {
            findings.Add("'" + view.Name + "' did not take the display settings of " + sourceWord + (applyRefused != null
                ? " - Revit refused: " + applyRefused : ": " + string.Join("; ", still)) + ". They were left as they were");
            if (sunMoved) viewsPartly.Add("'" + view.Name + "' took ONLY THE SUN of '" + sourceView.Name + "', none of the display settings");
        }
    }

    // ---- leave nothing behind ----
    if (madeTemplate)
    {
        var madeId = template.Id;
        doc.Delete(madeId);
        if (doc.GetElement(madeId) != null)
            throw new InvalidOperationException("The working view template could not be removed, so the whole copy was "
                + "taken back. NOTHING WAS CHANGED.");
    }
    else
    {
        template.SetNonControlledTemplateParameterIds(wasFree);
        var nowFree = template.GetNonControlledTemplateParameterIds();
        if (nowFree.Count != wasFree.Count || wasFree.Any(id => !nowFree.Contains(id)))
            throw new InvalidOperationException("The view template '" + template.Name + "' could not be put back as it was, "
                + "so the whole copy was taken back. NOTHING WAS CHANGED.");
    }

    readBack = "From " + sourceWord + " (" + saidOf(want) + ") to " + viewsCopied + " of " + targets.Count + " view(s)"
        + (lines.Count > 0 ? ": " + string.Join("; ", lines) : "")
        + (viewsPartly.Count > 0 ? "; in part: " + string.Join("; ", viewsPartly) : "") + ". Sun "
        + (!copySun ? "left as each view had it (sunSettings keep)"
            : sourceSun == null ? "not copied" : "read back as the source's on " + sunCopied + " of " + targets.Count + " view(s)") + ".";
    if (viewsCopied + viewsPartly.Count == 0)
    {
        // VERSION 2: version 1 answered this KEPT, with "0 of 1 view(s) read
        // back" among its findings.
        refused = carried.Count == 0
            ? "The view template Revit makes of " + sourceWord + " lists no display setting, so there is nothing to carry. "
                + "NOTHING WAS CHANGED."
            : "Not one of the " + targets.Count + " view(s) took anything from " + sourceWord
            + (noneFree == targets.Count ? " - every one is held by its own view template" : "")
            + ". Each is as it was. NOTHING WAS CHANGED.";
    }
    else
    {
        findings.Add(viewsCopied + " of " + targets.Count + " view(s) read back as " + sourceWord
            + (viewsPartly.Count > 0 ? ", " + viewsPartly.Count + " took part of it (viewsPartly says which)" : "")
            + ". What the template carried: " + string.Join(", ", carried));
        if (viewsCopied > 0)
            findings.Add("Cast Shadows, Ambient Shadows, Ambient Light and Photographic Exposure go with Shadows, Lighting and "
                + "Photographic Exposure where those are in that list, and Revit's API cannot read them - look at the views "
                + "to see them. Show Hidden Lines and Depth Cueing's own on-off are not compared");
    }
}
if (blockedByTemplate.Count > 0) findings.Add(blockedByTemplate.Count + " view(s) held by their own view template");
if (refused != null) findings.Add(refused);
