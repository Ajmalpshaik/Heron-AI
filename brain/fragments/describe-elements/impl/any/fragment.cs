// NOT STANDALONE. Assumes `elements` is in scope; leaves `described` and
// `noType` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// THE TYPE IS THE SOURCE, NOT THE INSTANCE NAME. `Element.Name` on an instance
// is sometimes the type name, sometimes a mark, and on a system family neither.
// Reading the ElementType gives an answer that survives somebody renaming
// things, which is the standing rule here: names describe intent.
//
// THE ID IS FORMATTED, NEVER READ AS A NUMBER. `ElementId.IntegerValue` became
// a 64-bit `Value` in 2024 and the old property is deprecated - a fragment that
// reached for the number would compile on 2020 and rot. `ToString()` is stable
// across every release and is the only thing an id is wanted for here.
//
// NO TYPE IS A REPORTABLE ANSWER, NOT A SKIP. A detail line, a group, a view
// has no ElementType. Dropping them would answer about fewer elements than were
// asked about, and a caller comparing counts is the only one who would notice.
//
// VERSION 2 (2026-12-27, issue #2148) - A VIEW'S OWN NAME, AT THE END OF ITS
// LINE. Every floor plan read "Views | Floor Plan : Floor Plan | id N", so the
// ids of forty views could not be told apart. The rule above still holds: a
// view's name is not a type name or a mark, it is what the Project Browser
// shows. A sheet gives its number and its name. It goes LAST so the old line is
// still the whole start of the new one, and only a view gets it.

var described = new Dictionary<ElementId, string>();
var noType = new List<ElementId>();

Func<Element, string> ownViewName = one =>
{
    var asView = one as View;
    if (asView == null) return "";
    var asSheet = one as ViewSheet;
    if (asSheet != null && !asSheet.IsTemplate)
        return " | sheet '" + asSheet.SheetNumber + " - " + asSheet.Name + "'";
    return (asView.IsTemplate ? " | view template '" : " | view '") + asView.Name + "'";
};

foreach (var element in elements)
{
    if (element == null) continue;
    if (described.ContainsKey(element.Id)) continue;

    var category = element.Category != null ? element.Category.Name : "(no category)";

    // VERSION 3 (row 5b-3141): a type is named as one. It has no type of its own,
    // so forty types read "(no type)" and could not be told apart.
    var itself = element as ElementType;
    if (itself != null)
    {
        described[element.Id] = string.Format("{0} | type {1} : {2} | id {3}",
                                              category, itself.FamilyName, itself.Name,
                                              element.Id.ToString());
        continue;
    }

    var typeId = element.GetTypeId();
    if (typeId == null || typeId == ElementId.InvalidElementId)
    {
        noType.Add(element.Id);
        described[element.Id] = string.Format("{0} | (no type) | id {1}",
                                              category, element.Id.ToString()) + ownViewName(element);
        continue;
    }

    var type = element.Document.GetElement(typeId) as ElementType;
    if (type == null)
    {
        noType.Add(element.Id);
        described[element.Id] = string.Format("{0} | (no type) | id {1}",
                                              category, element.Id.ToString()) + ownViewName(element);
        continue;
    }

    described[element.Id] = string.Format("{0} | {1} : {2} | id {3}",
                                          category, type.FamilyName, type.Name,
                                          element.Id.ToString()) + ownViewName(element);
}
