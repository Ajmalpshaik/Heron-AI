// NOT STANDALONE. Assumes `doc`, `elements` and `collectionName` are in scope;
// leaves `sheetsMoved`, `moved`, `collectionMade`, `alreadySo`, `notASheet`,
// `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Every sheet, one undo.
//
// A SHEET COLLECTION IS A FOLDER OF THE PROJECT BROWSER, NEW IN REVIT 2025, and
// a sheet is in one collection or in none. It is not a View/Sheet Set, the
// saved list the Print dialog keeps (MANAGE_SHEET_SETS).
//
// "none" TAKES THE SHEETS OUT, back to directly under Sheets. A blank name is
// refused, never read as "none".
//
// A SHEET NUMBER IS ONCE PER COLLECTION, NOT ONCE PER MODEL. "The same Sheet
// Number value can be used once for all sheets directly in the model, and once
// for all sheets per Sheet Collection" (RevitAPI.xml 2025) - so two sheets
// numbered A101 may stand in two collections, and moving one onto the other is
// what fails. It is looked for here before anything is written, because Revit
// raises it only when the change is kept, and then the whole job goes.
//
// A NEW COLLECTION IS MADE ONLY FOR SHEETS THAT CAN GO IN. If Revit then takes
// none of them, the call throws, so the caller's transaction rolls back and no
// empty collection is left behind.
//
// NOT SEEN IN REVIT: that setting SheetCollectionId to no element takes a sheet
// out of its collection. What each sheet holds afterwards is read back, and only
// that counts.

var sheetsMoved = 0;
var moved = new List<string>();
var collectionMade = "";
var alreadySo = new List<string>();
var notASheet = 0;
var refused = new List<string>();
var findings = new List<string>();

var wanted = (collectionName ?? "").Trim();
var takeOut = string.Equals(wanted, "none", StringComparison.OrdinalIgnoreCase);
var go = true;

if (doc.IsFamilyDocument)
{
    refused.Add("The document in front is a family. Sheet collections are in a project. NOTHING WAS CHANGED.");
    go = false;
}
else if (wanted.Length == 0)
{
    refused.Add("No sheet collection was named. Give its name, or \"none\" to take the sheets out of theirs. NOTHING WAS "
        + "CHANGED.");
    go = false;
}
else if (elements == null || elements.Count == 0)
{
    refused.Add("No sheets were handed in, so NOTHING WAS CHANGED and no collection was made. Select the sheets, or find "
        + "them by number first.");
    go = false;
}

var sheets = new List<ViewSheet>();
if (go)
{
    var seen = new HashSet<ElementId>();
    foreach (var element in elements)
    {
        var sheet = element as ViewSheet;
        if (sheet == null || sheet.IsTemplate) { notASheet++; continue; }
        if (seen.Add(sheet.Id)) sheets.Add(sheet);
    }
    if (sheets.Count == 0)
    {
        refused.Add("None of the " + notASheet + " element(s) handed in is a sheet, so NOTHING WAS CHANGED and no collection "
            + "was made.");
        go = false;
    }
}

SheetCollection home = null;
var collections = new List<SheetCollection>();
if (go)
{
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(SheetCollection)))
    {
        var one = element as SheetCollection;
        if (one != null) collections.Add(one);
    }
    if (!takeOut)
    {
        // The name exactly first; then ignoring capitals when only one is meant.
        home = collections.FirstOrDefault(c => string.Equals(c.Name, wanted, StringComparison.Ordinal));
        if (home == null)
        {
            var near = collections.Where(c => string.Equals(c.Name, wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            if (near.Count == 1) home = near[0];
            else if (near.Count > 1)
            {
                refused.Add(near.Count + " collections are called '" + wanted + "' in different capitals: "
                    + string.Join(", ", near.Select(c => "'" + c.Name + "'").ToArray()) + ". NOTHING WAS CHANGED.");
                go = false;
            }
        }
    }
}

if (go)
{
    Func<ElementId, string> nameOf = id =>
    {
        if (id == null || id == ElementId.InvalidElementId) return "no collection";
        var one = doc.GetElement(id);
        return one == null ? "no collection" : "'" + one.Name + "'";
    };
    Func<ViewSheet, string> label = sheet =>
        sheet.SheetNumber + " - " + sheet.Name + (sheet.IsPlaceholder ? " (placeholder)" : "");

    // The numbers already standing where these sheets are going.
    var isNew = !takeOut && home == null;
    var targetId = takeOut ? ElementId.InvalidElementId : home == null ? null : home.Id;
    var taken = new Dictionary<string, string>(StringComparer.Ordinal);
    if (!isNew)
        foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)))
        {
            var there = element as ViewSheet;
            if (there == null || there.IsTemplate) continue;
            if ((there.SheetCollectionId ?? ElementId.InvalidElementId) == targetId) taken[there.SheetNumber] = label(there);
        }

    var goes = new List<ViewSheet>();
    foreach (var sheet in sheets)
    {
        var now = sheet.SheetCollectionId ?? ElementId.InvalidElementId;
        if (!isNew && now == targetId)
        {
            alreadySo.Add(label(sheet));
            continue;
        }
        if (sheet.IsAssemblyView)
        {
            refused.Add(label(sheet) + " is an assembly's sheet, which Revit does not put in a collection - left where it is.");
            continue;
        }
        string holder;
        if (taken.TryGetValue(sheet.SheetNumber, out holder))
        {
            refused.Add(label(sheet) + " was left in " + nameOf(now) + ": " + (takeOut ? "outside the collections" : "'" + wanted + "'")
                + " there is already a sheet with that number (" + holder + "), and a number stands once in each place. "
                + "Renumber one of them first.");
            continue;
        }
        taken[sheet.SheetNumber] = label(sheet);
        goes.Add(sheet);
    }

    ElementId madeId = null;
    if (goes.Count > 0 && isNew)
    {
        try
        {
            home = SheetCollection.Create(doc, wanted);
            madeId = home.Id;
            targetId = home.Id;
        }
        catch (Exception ex)
        {
            refused.Add("Revit would not make a sheet collection called '" + wanted + "': " + ex.Message
                + " NOTHING WAS CHANGED.");
            goes.Clear();
        }
    }

    foreach (var sheet in goes)
    {
        var before = sheet.SheetCollectionId ?? ElementId.InvalidElementId;
        try { sheet.SheetCollectionId = targetId; }
        catch (Exception ex)
        {
            refused.Add(label(sheet) + ": Revit refused - " + ex.Message + " Left in " + nameOf(before) + ".");
            continue;
        }
        var after = sheet.SheetCollectionId ?? ElementId.InvalidElementId;
        if (after == targetId)
        {
            sheetsMoved++;
            moved.Add(label(sheet) + ": was in " + nameOf(before) + ", now in " + nameOf(after));
        }
        else refused.Add(label(sheet) + ": still in " + nameOf(after) + " after the write.");
    }

    if (madeId != null)
    {
        if (sheetsMoved == 0)
            throw new InvalidOperationException("No sheet could go into the new collection '" + wanted + "': "
                + string.Join(" ", refused.ToArray()) + " NOTHING from this call was kept, the collection included.");
        collectionMade = home.Name;
        findings.Add("Made the sheet collection '" + collectionMade + "' - there was none of that name. "
            + (collections.Count == 0 ? "It is the first in this project."
                : "The others: " + string.Join(", ", collections.Select(c => "'" + c.Name + "'").OrderBy(n => n).ToArray()) + "."));
    }

    findings.Insert(0, sheetsMoved + " sheet(s) " + (takeOut ? "taken out of their collection" : "put in '" + wanted + "'") + ", "
        + alreadySo.Count + " already there, " + refused.Count + " refused"
        + (notASheet > 0 ? ", " + notASheet + " handed in and not a sheet." : "."));
}
