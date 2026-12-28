// NOT STANDALONE. Assumes `doc`, `elements`, `duplicateOption`, `newName`,
// `copyTemplates` and `templateName` are in scope, and leaves `newViewIds`,
// `duplicated`, `notDuplicated`, `newNames`, `templateCopyIds`, `copyName`,
// `findings` and `refused` behind.
//
// VERSION 6 (row 5b-2504) - WHAT WAS NOT DUPLICATED SAYS WHY. A duct handed in
// answered "1 not duplicated" and nothing more. Each thing that is not a view
// is now named with its category and id, a view Revit will not copy that way
// says so, and one Revit throws on gives Revit's own words. When NOTHING handed
// in is a view, or the way to duplicate is none of the three, `refused` holds
// the sentence. What is copied, and how, is version 5's.
//
// VERSION 5 (2026-12-27, issue #2167) - ONE TEMPLATE COPIED TAKES `newName`.
// Version 4 left the copy under Revit's own name and sent the modeller to a
// second call, so one job was two Undo steps. The name is put on the copy here
// and read back inside the open change - NOT after it is kept, and version 4 held
// that a template's name settles only then, so the answer says what was read and
// when. ALL OR NOTHING: a name another template has, or one Revit does
// not allow, is refused with nothing copied - the copy is made inside a
// sub-transaction and taken back when the name does not stick. With several
// copies in one call a template still keeps the name Revit gives it, and that is said.
// Where version 3's note below says `newName` is not put on a template copy,
// this replaces it. Without `newName` everything is as version 4 did it.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16), so forty views is one undo.
//
// WHY THE OPTION IS ASKED ABOUT PER VIEW.
//
// `CanViewBeDuplicated` takes the OPTION, not just the view, and the answer
// genuinely differs between them: a view can be duplicable plainly and refuse
// to become a dependent. Checking "can this be duplicated" without saying how
// answers a question nobody asked and turns a clean skip into an exception.
//
// WHY EACH VIEW IS TRIED ON ITS OWN.
//
// The version this was re-authored from wrapped the whole loop in one try and
// rolled the transaction back on any failure, so one awkward view discarded
// thirty-nine good duplicates. Here the transaction belongs to the CALLER, and
// an exception let out of this fragment would abort work it never saw - a
// rollback of somebody else's decision. So each view is tried alone and a
// failure is reported by id.
//
// WHY THE NEW ID IS RESOLVED BEFORE IT IS COUNTED.
//
// `Duplicate` hands back an ElementId. That is a better starting point than the
// move or the template case, where nothing at all comes back - but an id is
// still not a view until the document says so. Resolving it costs one lookup
// and keeps this fragment honest with the rest: what is counted is what
// happened, never what was asked for.
//
// VERSION 2 (2026-11-01) - DUPLICATE_VIEW MERGED IN, AND ITS GUARD WITH IT.
//
// A VIEW TEMPLATE IS NOT DUPLICATED ON THE PLAIN PATH. A template handed in
// with the views is reported in `notDuplicated` and never copied by accident.
// And a null in the set is skipped rather than read for an id it has not got.
//
// VERSION 3 (2026-11-01) - CREATE_LEGEND_VIEW AND DUPLICATE_VIEW_TEMPLATE
// MERGED IN, on the owner's instruction ("make sure there is no duplicate
// tools"). What each had that this lacked:
//
//   FROM CREATE_LEGEND_VIEW - `newName`. ONE view copied is renamed to it and
//   the name READ BACK, because Revit decides what a view ends up called; a
//   name Revit refuses (usually one already in use) is SAID, and the copy
//   keeps the name Revit gave it. With several views copied the name is not
//   applied - one name cannot go on two views - and EDIT_TEXT_VALUES is named.
//   A legend copied is told it is on no sheet yet and that a legend can sit on
//   many sheets at once, so placing it beats copying it again. And when
//   NOTHING is handed in and the project has no legend at all, the answer says
//   plainly that Revit's API cannot make the FIRST legend on any release - one
//   drawn by hand once unblocks every copy after it.
//
//   FROM DUPLICATE_VIEW_TEMPLATE - a VIEW TEMPLATE COPIED, ONLY WHEN ASKED.
//   `View.Duplicate` cannot copy a template and `CanViewBeDuplicated` answers
//   false for every template on every option, so a template is copied through
//   `ElementTransformUtils.CopyElements`, which works - verified on a real
//   template that came across carrying its scale and detail level. It is asked
//   for one of two ways: `templateName`, the template looked for by name among
//   the model's templates (a name that is not one is refused with every
//   template listed), or `copyTemplates` true, which copies the templates
//   handed in with `elements`. Neither said, a template handed in is refused
//   exactly as version 2 refused it - THE PLAIN DUPLICATE PATH STILL NEVER
//   COPIES A TEMPLATE. Template names must be unique, so Revit auto-suffixes
//   the copy ('Mechanical Plan' becomes 'Mechanical Plan1'); the name is READ
//   BACK, never predicted, and `newName` is NOT put on a template copy -
//   renaming it is EDIT_TEXT_VALUES, a separate call after the commit, with the
//   id handed back here. What comes back is checked to be a template.
//
//   `duplicateOption` LEFT OUT reads "none" - no way at all - so views handed
//   in are NOT duplicated and are all named in `notDuplicated`, exactly as an
//   unrecognised word was always treated. Never a default. A template copy
//   needs no option, which is why it may now be left out.

var option = ViewDuplicateOption.WithDetailing;
bool optionRecognised = true;

// Matched by name so that the caller needs no enum reference, and so an
// unfamiliar word is REPORTED rather than quietly becoming a default. Silently
// duplicating with detailing when somebody asked for a dependent view is the
// kind of wrong that only shows up much later.
var askedFor = (duplicateOption ?? "").Trim();
if (string.Equals(askedFor, "Duplicate", StringComparison.OrdinalIgnoreCase))
    option = ViewDuplicateOption.Duplicate;
else if (string.Equals(askedFor, "AsDependent", StringComparison.OrdinalIgnoreCase))
    option = ViewDuplicateOption.AsDependent;
else if (string.Equals(askedFor, "WithDetailing", StringComparison.OrdinalIgnoreCase))
    option = ViewDuplicateOption.WithDetailing;
else
    optionRecognised = false;

var newViewIds = new List<ElementId>();
var notDuplicated = new List<ElementId>();
int duplicated = 0;
var newNames = new List<string>();
var templateCopyIds = new List<ElementId>();
var copyName = "";
var findings = new List<string>();
var refused = "";

Func<string, bool> given = text =>
{
    var t = (text ?? "").Trim();
    return t.Length > 0 && !string.Equals(t, "none", StringComparison.OrdinalIgnoreCase);
};
var wantedName = given(newName) ? newName.Trim() : "";
var wantedTemplate = given(templateName) ? templateName.Trim() : "";
var handed = new List<Element>();
if (elements != null) foreach (var element in elements) if (element != null) handed.Add(element);

// ---- VIEWS AND TEMPLATES HANDED IN ----------------------------------------

var plainViews = new List<View>();
var templatesToCopy = new List<View>();
foreach (var element in handed)
{
    var view = element as View;
    if (view != null && view.IsTemplate)
    {
        // THE PLAIN PATH NEVER COPIES A TEMPLATE (version 2). Only an explicit
        // copyTemplates sends one to the template copy below (version 3).
        if (copyTemplates) templatesToCopy.Add(view);
        else
        {
            notDuplicated.Add(element.Id);
            findings.Add(string.Format("'{0}' is a view TEMPLATE and was not duplicated - a template is copied "
                + "only when asked: name it in templateName, or set copyTemplates", view.Name));
        }
        continue;
    }
    if (view == null)
    {
        // Not a view - a duct, a level. Its id, never a guess at what was meant.
        notDuplicated.Add(element.Id);
        continue;
    }
    plainViews.Add(view);
}

// VERSION 6: what each of those was. By category, so a whole selection of
// ducts is one sentence.
foreach (var kindGiven in handed.Where(e => !(e is View))
    .GroupBy(e => e.Category != null ? e.Category.Name : e.GetType().Name))
    findings.Add(string.Format("{0}: {1} handed in, and {2} not a view - {3}{4}", kindGiven.Key, kindGiven.Count(),
        kindGiven.Count() == 1 ? "it is" : "they are",
        string.Join(", ", kindGiven.Take(5).Select(e => string.Format("'{0}' (id {1})", e.Name, e.Id))),
        kindGiven.Count() > 5 ? ", ..." : ""));

if (plainViews.Count > 0 && !optionRecognised)
{
    // Nothing is touched. Every view is reported as not duplicated, which is
    // exactly true, and the caller can tell this from a per-view refusal
    // because ALL of them are in the list and none was made.
    foreach (var view in plainViews) notDuplicated.Add(view.Id);
    findings.Add(string.Format("'{0}' is not one of the three ways to duplicate - Duplicate, WithDetailing or "
        + "AsDependent - so no view was duplicated", askedFor));
}
else
{
    foreach (var view in plainViews)
    {
        // Revit says not this way. Reported by id rather than counted away,
        // because the caller needs to know WHICH.
        if (!view.CanViewBeDuplicated(option))
        {
            notDuplicated.Add(view.Id);
            findings.Add(string.Format("Revit does not let '{0}' (a {1}) be duplicated as {2}", view.Name,
                view.ViewType, askedFor));
            continue;
        }

        ElementId madeId;
        try
        {
            madeId = view.Duplicate(option);
        }
        catch (Exception notMade)
        {
            // Revit accepted the question and refused the act. One view's
            // problem, and it must not cost the others.
            notDuplicated.Add(view.Id);
            findings.Add(string.Format("Revit refused to duplicate '{0}': {1}", view.Name, notMade.Message));
            continue;
        }

        // THE READ-BACK. An id is not a view until the document agrees.
        var made = madeId != ElementId.InvalidElementId ? doc.GetElement(madeId) as View : null;
        if (made == null)
        {
            notDuplicated.Add(view.Id);
            findings.Add(string.Format("Revit took the call for '{0}' and gave back no view", view.Name));
            continue;
        }

        newViewIds.Add(madeId);
        duplicated++;

        // A LEGEND (version 3, from CREATE_LEGEND_VIEW): the one view that can
        // sit on many sheets at once.
        if (view.ViewType == ViewType.Legend)
            findings.Add(string.Format("Legend '{0}' copied, carrying {1}. It is on no sheet yet - a legend can sit "
                + "on many sheets at once, so place it rather than copying it again", view.Name,
                option == ViewDuplicateOption.Duplicate ? "no contents - Revit's API can place no NEW legend "
                    + "component, so filling it stays a manual job" : "the source's contents"));
    }

    // THE NAME, ON ONE COPY ONLY (version 3, from CREATE_LEGEND_VIEW), and
    // READ BACK: Revit decides what a view ends up called.
    if (wantedName.Length > 0 && newViewIds.Count == 1)
    {
        var made = doc.GetElement(newViewIds[0]) as View;
        var namedOk = true;
        try { made.Name = wantedName; }
        catch (Exception) { namedOk = false; }
        var nowCalled = (doc.GetElement(newViewIds[0]) as View).Name;
        if (!namedOk || !string.Equals(nowCalled, wantedName, StringComparison.Ordinal))
            findings.Add(string.Format("The name '{0}' was refused, usually because it is already in use - the "
                + "copy is called '{1}'", wantedName, nowCalled));
        else findings.Add(string.Format("The copy is called '{0}' - read back", nowCalled));
    }
    else if (wantedName.Length > 0 && newViewIds.Count > 1)
    {
        findings.Add(string.Format("{0} views were copied and one name cannot go on all of them, so '{1}' was "
            + "not applied - EDIT_TEXT_VALUES, field Name, names them, with the ids handed back", newViewIds.Count, wantedName));
    }

    foreach (var madeId in newViewIds)
    {
        var made = doc.GetElement(madeId) as View;
        newNames.Add(made == null ? "" : made.Name);
    }
}

// ---- A TEMPLATE COPIED, ONLY WHEN ASKED (version 3, DUPLICATE_VIEW_TEMPLATE) ----

if (wantedTemplate.Length > 0)
{
    View source = null;
    var available = new List<string>();
    foreach (var candidate in new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>())
    {
        if (!candidate.IsTemplate) continue;
        available.Add(candidate.Name);
        if (source == null && string.Equals(candidate.Name, wantedTemplate, StringComparison.OrdinalIgnoreCase))
            source = candidate;
    }
    if (source == null)
    {
        refused = string.Format("No view template is called '{0}'. This model has: {1}", wantedTemplate,
            available.Count == 0 ? "none" : string.Join(", ", available.ToArray()));
        findings.Add(refused);
    }
    else if (!templatesToCopy.Any(t => t.Id == source.Id))
        templatesToCopy.Add(source);
}

// VERSION 5: `newName` belongs to the template only when it is the ONE thing
// this call copies. Beside a view that is copied it stays the view's, as before.
// A view handed in with no way to duplicate it named - the view that happened to
// be selected - is not copied, so it does not take the name from the template.
var nameTheTemplate = wantedName.Length > 0 && templatesToCopy.Count == 1
    && (plainViews.Count == 0 || !optionRecognised);
if (nameTheTemplate)
{
    // Asked BEFORE anything is copied. A template already so called is named by
    // its id, so the modeller can go and look at it.
    var holder = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
        .FirstOrDefault(v => v.IsTemplate && string.Equals(v.Name, wantedName, StringComparison.Ordinal));
    if (holder != null)
        refused = string.Format("A view template is already called '{0}' (id {1}), so '{2}' was not copied. "
            + "Say another name for the copy", wantedName, holder.Id, templatesToCopy[0].Name);
    else if (!NamingUtils.IsValidName(wantedName))
        refused = string.Format("Revit does not allow the name '{0}' - it holds a character a name cannot have, "
            + "such as \\ : {{ }} [ ] | ; < > ? ` ~ - so '{1}' was not copied", wantedName, templatesToCopy[0].Name);
    if (refused.Length > 0)
    {
        notDuplicated.Add(templatesToCopy[0].Id);
        findings.Add(refused);
        templatesToCopy.Clear();
    }
}

// After a failed rebuild the model may not even be read: the whole call stops.
var rebuildFailed = false;
Action rebuild = () =>
{
    try { doc.Regenerate(); }
    catch (Exception) { rebuildFailed = true; throw; }
};

foreach (var source in templatesToCopy)
{
    if (nameTheTemplate)
    {
        // THE COPY AND ITS NAME ARE ONE STEP: a copy whose name did not stick
        // is taken back, never left behind under a name nobody asked for.
        using (var step = new SubTransaction(doc))
        {
            step.Start();
            try
            {
                var madeIds = ElementTransformUtils.CopyElements(doc, new List<ElementId> { source.Id }, XYZ.Zero);
                var named = madeIds == null || madeIds.Count == 0 ? null : doc.GetElement(madeIds.First()) as View;
                if (named == null || !named.IsTemplate)
                    refused = string.Format("Copying the template '{0}' gave back no view template", source.Name);
                else
                {
                    rebuild();
                    named.Name = wantedName;
                    rebuild();
                    var readBack = named.Name;
                    if (string.Equals(readBack, wantedName, StringComparison.Ordinal))
                    {
                        step.Commit();
                        templateCopyIds.Add(named.Id);
                        copyName = readBack;
                        findings.Add(string.Format("The template '{0}' was copied and the copy reads '{1}' (id {2}). "
                            + "That was read before the change was kept, and whether Revit alters a template's name "
                            + "when it is kept is NOT KNOWN - look at it once in View Templates", source.Name, readBack,
                            named.Id));
                    }
                    else refused = string.Format("The copy of '{0}' came out as '{1}' and not as '{2}'", source.Name,
                        readBack, wantedName);
                }
            }
            catch (Exception ex)
            {
                if (rebuildFailed)
                    throw new InvalidOperationException("Revit could not rebuild the model after the view template was "
                        + "copied, so the whole call was stopped and no copy is kept.", ex);
                refused = string.Format("Revit would not make the copy of '{0}' under the name '{1}': {2}", source.Name,
                    wantedName, ex.Message);
            }
            if (refused.Length > 0)
            {
                if (step.GetStatus() == TransactionStatus.Started) step.RollBack();
                refused = refused.TrimEnd('.') + ". Nothing was copied";
                notDuplicated.Add(source.Id);
                findings.Add(refused);
            }
        }
        continue;
    }

    try
    {
        // View.Duplicate CANNOT COPY A TEMPLATE, AND THE GUARD LIES TOO:
        // CanViewBeDuplicated is false for every template on every option.
        var made = ElementTransformUtils.CopyElements(doc, new List<ElementId> { source.Id }, XYZ.Zero);
        if (made == null || made.Count == 0)
        {
            notDuplicated.Add(source.Id);
            findings.Add(string.Format("Copying the template '{0}' returned nothing. Nothing was created", source.Name));
            continue;
        }

        var copyId = made.First();
        var copy = doc.GetElement(copyId) as View;
        var called = copy == null ? "" : copy.Name;
        templateCopyIds.Add(copyId);
        copyName = copyName.Length == 0 ? called : copyName + ", " + called;

        findings.Add(string.Format("The template '{0}' was copied. Revit named the copy '{1}' (id {2}), read before the "
            + "change was kept - template names must be unique, so it adds a suffix of its own. {3}EDIT_TEXT_VALUES, field Name, renames it "
            + "after the commit, using that id", source.Name,
            string.IsNullOrEmpty(called) ? "(name not readable yet)" : called, copyId, wantedName.Length == 0
                ? "To copy one template under a name of your own in one step, give newName. "
                : string.Format("'{0}' was not put on it, because this call copies more than the one template and "
                    + "one name cannot go on all of them. ", wantedName)));

        if (copy != null && !copy.IsTemplate)
            findings.Add("What came back is NOT a template. That should not happen through this route, and the copy "
                + "should be looked at before it is used");
    }
    catch (Exception ex)
    {
        notDuplicated.Add(source.Id);
        findings.Add(string.Format("Copying the template '{0}' failed: {1}. View.Duplicate is not an alternative "
            + "here - it cannot copy a template at all", source.Name, ex.Message));
    }
}

// ---- NOTHING HANDED IN ------------------------------------------------------

if (handed.Count == 0 && wantedTemplate.Length == 0)
{
    // THE FIRST LEGEND (version 3, from CREATE_LEGEND_VIEW). Said only when
    // the project really has none.
    var anyLegend = false;
    foreach (var candidate in new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>())
    {
        if (!candidate.IsTemplate && candidate.ViewType == ViewType.Legend) { anyLegend = true; break; }
    }
    findings.Add(anyLegend
        ? "No view was handed in, so nothing was duplicated"
        : "No view was handed in, so nothing was duplicated - and this project has NO LEGEND. Revit's API cannot "
          + "create the FIRST legend on any release: one has to be drawn by hand once (View, then Legends), and "
          + "every copy after that can come from here");
    // VERSION 7 (row 5b-3094): asked to copy and handed nothing is a refusal.
    refused = findings[findings.Count - 1] + ". Hand in views - FIND_VIEWS finds them by name or kind - or name "
        + "a view template in templateName";
}
else if (wantedName.Length > 0 && newViewIds.Count == 0 && !nameTheTemplate && refused.Length == 0)
{
    findings.Add(string.Format("No view was duplicated, so the name '{0}' was not used", wantedName));
}

// VERSION 6: A CALL THAT COULD COPY NOTHING IS A REFUSAL. Set only here, after
// the template copies, which read `refused` as their own.
if (refused.Length == 0 && newViewIds.Count == 0 && templateCopyIds.Count == 0 && handed.Count > 0)
{
    if (!handed.Any(e => e is View))
        refused = "Nothing handed in is a view, so nothing was duplicated. " + string.Join(". ", findings)
            + ". Hand in views - FIND_VIEWS finds them by name or kind";
    else if (plainViews.Count > 0 && !optionRecognised)
        refused = string.Format("duplicateOption is '{0}', and the three ways to duplicate a view are Duplicate, "
            + "WithDetailing and AsDependent. No view was duplicated", askedFor);
}

findings.Insert(0, string.Format("{0} view(s) duplicated, {1} view template(s) copied, {2} not duplicated",
    duplicated, templateCopyIds.Count, notDuplicated.Count));
