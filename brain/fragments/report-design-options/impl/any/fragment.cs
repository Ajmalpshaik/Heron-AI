// NOT STANDALONE. Assumes `doc` is in scope; leaves `findings`, `optionCount`,
// `activeOption` and `unresolvedElements` behind.
//
// VERSION 2 (2026-11-24, D-64, row 5b-1909, work-note item WN-7 of issue
// #1005) - AN ELEMENT THAT WILL NOT SAY ITS OPTION IS COUNTED. Version 1 passed
// over an element whose DesignOption threw without a word, so an option's
// "N element(s) inside" could be short with nothing saying so.
// `unresolvedElements` carries the count every time; the sentence naming it is
// added only when it is above 0, so every other answer reads as version 1's.
//
// VERSION 4 (2026-12-21) - THE PRIMARY OPTION IS NOT HIDDEN. Version 3 told the
// modeller that every option not being edited is "hidden from most views and
// from every schedule", the PRIMARY one included. Revit shows a set's primary
// option together with the Main Model; it steps aside only while another option
// of the same set is being edited, or in a view or schedule whose Design Options
// setting names another. Only the words changed - every count is version 3's.
//
// READ ONLY. Opens no transaction and needs none.
//
// A DESIGN OPTION CHANGES WHAT "ALL THE DUCTS" MEANS. Elements inside a
// secondary option are left out of most views and schedules. A count
// that disagrees with the screen, a short schedule, an element that will not
// delete - same cause, and none of them says so.
//
// THE ACTIVE OPTION CANNOT BE CHANGED FROM CODE ON ANY RELEASE HERE. There is a
// getter and no setter, and Element.DesignOption is read-only too - checked
// against the reference assemblies at both ends. The Revit interface is the only
// route, and saying that is more useful than leaving it to be discovered.

var findings = new List<string>();
var activeOption = "Main Model";
var unresolvedElements = 0;

var options = new List<Element>();
foreach (var element in new FilteredElementCollector(doc)
    .OfCategory(BuiltInCategory.OST_DesignOptions).WhereElementIsNotElementType())
{
    options.Add(element);
}

var optionCount = options.Count;

var activeId = DesignOption.GetActiveDesignOptionId(doc);
if (activeId != ElementId.InvalidElementId)
{
    var active = doc.GetElement(activeId);
    if (active != null) activeOption = active.Name;
}

if (optionCount == 0)
{
    findings.Add("this project has NO design options. Everything is in the Main Model, so nothing is "
        + "being hidden from a view or a schedule by one");
}
else
{
    // How much lives in each option. Counted in one pass rather than one query
    // per option.
    var countByOption = new Dictionary<ElementId, int>();
    foreach (var element in new FilteredElementCollector(doc).WhereElementIsNotElementType())
    {
        DesignOption option = null;
        try { option = element.DesignOption; }
        catch { unresolvedElements++; continue; }
        if (option == null) continue;
        countByOption[option.Id] = (countByOption.ContainsKey(option.Id) ? countByOption[option.Id] : 0) + 1;
    }

    foreach (var element in options)
    {
        var option = element as DesignOption;
        var primary = false;
        try { if (option != null) primary = option.IsPrimary; }
        catch { }

        var setName = "(unknown set)";
        var setParameter = element.get_Parameter(BuiltInParameter.OPTION_SET_ID);
        if (setParameter != null)
        {
            var setElement = doc.GetElement(setParameter.AsElementId());
            if (setElement != null) setName = setElement.Name;
        }

        var held = countByOption.ContainsKey(element.Id) ? countByOption[element.Id] : 0;
        var isActive = element.Id == activeId;

        findings.Add(string.Format("{0} / {1}{2}{3} - {4} element(s) inside{5}",
            setName, element.Name,
            primary ? " [primary]" : "",
            isActive ? " [ACTIVE]" : "",
            held,
            isActive || held == 0 ? ""
                : primary
                    ? ". As the primary option it shows with the Main Model - except while another option of "
                        + "this set is being edited, and in a view or schedule whose Design Options setting names "
                        + "another"
                    : ". Those are hidden from most views and schedules while this option is not active - all but "
                        + "the ones whose Design Options setting names it"));
    }

    // VERSION 2 (D-64): said only when an element was passed over.
    if (unresolvedElements > 0)
        findings.Add(string.Format("{0} element(s) would not say which design option they are in, so they "
            + "are in none of the counts above - those counts may be short", unresolvedElements));

    findings.Insert(0, string.Format("{0} design option(s). Currently editing: {1}. Elements in a "
        + "SECONDARY option that is not active are left out of most views and schedules - that is the usual "
        + "reason a count disagrees with the screen. A primary option shows with the Main Model", optionCount, activeOption));

    findings.Add("The active option CANNOT be changed from code on any release here, and an element "
        + "cannot be moved into an option from here either - both are read-only in the API. Use the "
        + "status bar in Revit, or Manage then Design Options");
}
