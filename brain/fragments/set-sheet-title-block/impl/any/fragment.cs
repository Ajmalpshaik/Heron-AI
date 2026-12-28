// NOT STANDALONE. Assumes `doc`, `elements` and `symbol` are in scope; leaves
// `swappedInPlace`, `familyChanged`, `replaced`, `notASheet`, `alreadyCarried`,
// `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16).
//
// VERSION 3 (2026-12-28, row 5b-2703) - THE TYPE IS CHANGED ON THE TITLE BLOCK
// THAT IS THERE, WHATEVER ITS FAMILY. Version 2 deleted the old title block and
// placed a new one whenever the new type was of another family. Revit does not
// need that: on Revit 2024 a title block of one family took a type of another
// with its element id unchanged. So the type change is asked first, of the
// same family and of another (Element.IsValidType, then ChangeTypeId), and read
// back off the same instance. DELETE AND PLACE IS KEPT for a sheet whose title
// block Revit will not change, with Revit's reason, and a sheet with no title
// block has one placed. Every sheet says which road it went:
//
//   swappedInPlace   the same family, another type
//   familyChanged    another family, the same title block element
//   replaced         the old one DELETED and a new one placed, or none was there
//
// WHAT CANNOT BE CARRIED IS NAMED. A value typed into the title block lives on
// a parameter of its FAMILY; where the new family has no such parameter, the
// value has nowhere to show. Every value the old one held is read before the
// change, and the ones the new one has no parameter for, or reads differently,
// are named with what they were. Revit does not tell a typed value from the
// family's own starting value, so both are named. Built-in and read-only
// parameters are not: those are Revit's own, or the sheet's.
//
// WHAT WENT FROM THE SHEET IS COUNTED. Row 5b-1343 records a real Revit 2020
// model where a change of title block type on five sheets made Revit count 40
// elements deleted. So the elements on the sheet are listed before and after,
// and any that is gone is said by category. "In place" is never called
// "nothing lost" here without that read.
//
// SHEET PARAMETERS ARE NOT AT RISK EITHER WAY. Sheet Number, Sheet Name and the
// issue date live on the SHEET.
//
// A TYPE THAT IS NOT A TITLE BLOCK IS REFUSED. Revit will place almost anything
// on a sheet, and the result is a drawing with a door on it.
//
// ONE COLLECTOR, NOT ONE PER SHEET. The title block instances are gathered once
// and keyed by the sheet they sit on (OwnerViewId) BEFORE anything is deleted -
// a collector inside the loop is the same query run fifty times, and a list
// walked again on every sheet reaches the title blocks earlier sheets already
// deleted.
//
// NOTHING LEFT HALF DONE ON A SHEET. Each road runs in a sub-transaction of its
// own: a type change that does not hold is rolled back before the other road is
// tried, and a delete whose new title block will not place is rolled back too,
// so the sheet keeps its old border instead of losing it.
//
// READ FIRST, WRITE, READ BACK. Every count is what a second read found.

var swappedInPlace = 0;
var familyChanged = new List<string>();
var replaced = new List<string>();
var notASheet = 0;
var alreadyCarried = 0;
var refused = new List<string>();
var findings = new List<string>();

// The values a title block holds on its FAMILY's own parameters: key, name,
// value. A shared parameter is keyed by its GUID, so a renamed one still meets.
Func<Element, List<string[]>> valuesOn = block =>
{
    var values = new List<string[]>();
    foreach (Parameter p in block.Parameters)
    {
        try
        {
            if (p == null || p.Definition == null || p.IsReadOnly || !p.HasValue) continue;
            var inside = p.Definition as InternalDefinition;
            if (inside != null && inside.BuiltInParameter != BuiltInParameter.INVALID) continue;
            var value = p.StorageType == StorageType.String ? p.AsString() : p.AsValueString();
            if (string.IsNullOrWhiteSpace(value)) continue;
            values.Add(new[] { p.IsShared ? p.GUID.ToString() : p.Definition.Name, p.Definition.Name, value });
        }
        catch (Exception) { }
    }
    return values;
};
// The same parameters, held or empty, to tell "no such parameter" from "empty".
Func<Element, Dictionary<string, string>> parametersOn = block =>
{
    var all = new Dictionary<string, string>();
    foreach (Parameter p in block.Parameters)
    {
        try
        {
            if (p == null || p.Definition == null) continue;
            var key = p.IsShared ? p.GUID.ToString() : p.Definition.Name;
            all[key] = (p.StorageType == StorageType.String ? p.AsString() : p.AsValueString()) ?? "";
        }
        catch (Exception) { }
    }
    return all;
};
// What stands on a sheet: id and category. A revision schedule that is part of a
// title block's own family stands on the sheet as an element too, goes with the
// old family, and is marked so that it is not said as a schedule somebody lost.
const string InsideTheBlock = "\u0001";
Func<ViewSheet, Dictionary<ElementId, string>> standingOn = onSheet =>
{
    var there = new Dictionary<ElementId, string>();
    try
    {
        foreach (var each in new FilteredElementCollector(doc, onSheet.Id).WhereElementIsNotElementType())
        {
            var placedSchedule = each as ScheduleSheetInstance;
            there[each.Id] = placedSchedule != null && placedSchedule.IsTitleblockRevisionSchedule ? InsideTheBlock
                : each.Category != null ? each.Category.Name : each.GetType().Name;
        }
    }
    catch (Exception) { }
    return there;
};
// Sheets whose title block changed family, compared once at the end: the new
// block, the values the old one held, and what stood on the sheet.
var toCompare = new List<Tuple<string, ElementId, List<string[]>, Dictionary<ElementId, string>, ElementId>>();

if (symbol == null || !symbol.IsValidObject)
{
    refused.Add("no title block type was given, so no sheet was changed");
}
else
{
    // Is this actually a title block? Compared as ElementId to ElementId.
    var isTitleBlock = false;
    try
    {
        var titleBlocks = Category.GetCategory(doc, BuiltInCategory.OST_TitleBlocks);
        isTitleBlock = symbol.Category != null && titleBlocks != null
            && symbol.Category.Id == titleBlocks.Id;
    }
    catch (Exception) { }

    if (!isTitleBlock)
    {
        refused.Add(string.Format("'{0}' is not a title block type. Revit will place it on a sheet "
            + "and the result is a drawing with the wrong thing on it", symbol.Name));
    }
    else
    {
        try
        {
            if (!symbol.IsActive) { symbol.Activate(); doc.Regenerate(); }
        }
        catch (Exception ex)
        {
            refused.Add(string.Format("'{0}' could not be made ready for placing: {1}", symbol.Name,
                ex.Message));
        }

        if (refused.Count == 0)
        {
            // Gathered ONCE and KEYED BY SHEET before the first delete. Version 1
            // kept a list and walked all of it for every sheet, so the second
            // sheet of a cross-family replace read OwnerViewId off the first
            // sheet's title block, already deleted - Revit's "The referenced
            // object is not valid" - and the whole call threw (row 5b-1343).
            var blockOnSheet = new Dictionary<ElementId, FamilyInstance>();
            var blocksOnSheet = new Dictionary<ElementId, int>();
            foreach (var element in new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .WhereElementIsNotElementType())
            {
                var instance = element as FamilyInstance;
                if (instance == null || !instance.IsValidObject) continue;
                var ownerId = instance.OwnerViewId;
                if (ownerId == null) continue;
                if (!blockOnSheet.ContainsKey(ownerId)) { blockOnSheet[ownerId] = instance; blocksOnSheet[ownerId] = 0; }
                blocksOnSheet[ownerId] = blocksOnSheet[ownerId] + 1;
            }

            var newName = symbol.Family.Name + " : " + symbol.Name;
            foreach (var element in elements)
            {
                var sheet = element as ViewSheet;
                if (sheet == null || !sheet.IsValidObject) { notASheet++; continue; }
                var sheetSaid = "sheet " + sheet.SheetNumber + " - " + sheet.Name;

                FamilyInstance onThisSheet = null;
                blockOnSheet.TryGetValue(sheet.Id, out onThisSheet);

                var sameFamily = false;
                var wasCalled = "(no title block)";
                var held = new List<string[]>();
                var stoodThere = new Dictionary<ElementId, string>();
                if (onThisSheet != null)
                {
                    // READ BEFORE THE WRITE, because after it `onThisSheet` IS
                    // the new type - the same instance, re-pointed.
                    try
                    {
                        wasCalled = onThisSheet.Symbol.Family.Name + " : " + onThisSheet.Symbol.Name;
                        sameFamily = onThisSheet.Symbol.Family.Id == symbol.Family.Id;
                    }
                    catch (Exception) { }

                    if (blocksOnSheet.ContainsKey(sheet.Id) && blocksOnSheet[sheet.Id] > 1)
                        findings.Add(sheetSaid + ": carries " + blocksOnSheet[sheet.Id] + " title blocks, and only one, id "
                            + onThisSheet.Id + " '" + wasCalled + "', was looked at. The others stay");

                    // A SWAP THAT WOULD SWAP NOTHING IS NOT A SWAP: the sheet is
                    // on this exact type already, so nothing is written.
                    if (onThisSheet.GetTypeId() == symbol.Id) { alreadyCarried++; continue; }

                    if (!sameFamily) held = valuesOn(onThisSheet);
                    stoodThere = standingOn(sheet);

                    // ---- THE FIRST ROAD: the type changed on the block there ----
                    string whyNot = null;
                    FamilyInstance changed = null;
                    using (var trial = new SubTransaction(doc))
                    {
                        trial.Start();
                        try
                        {
                            if (!onThisSheet.IsValidType(symbol.Id)) whyNot = "Revit does not offer it that type";
                            else
                            {
                                // Invalid means the same element was changed.
                                var otherId = onThisSheet.ChangeTypeId(symbol.Id);
                                changed = otherId == null || otherId == ElementId.InvalidElementId
                                    ? onThisSheet : doc.GetElement(otherId) as FamilyInstance;
                                if (changed == null || !changed.IsValidObject || changed.GetTypeId() != symbol.Id)
                                    whyNot = "Revit took the change and the title block does not read back as that type";
                            }
                        }
                        catch (Exception ex) { whyNot = ex.Message; }
                        if (whyNot == null) trial.Commit(); else trial.RollBack();
                    }

                    if (whyNot == null)
                    {
                        blockOnSheet[sheet.Id] = changed;
                        if (sameFamily) swappedInPlace++;
                        else familyChanged.Add(sheetSaid + ": '" + wasCalled + "' changed to '" + newName
                            + (changed.Id == onThisSheet.Id ? "' in place, the same title block, id " + changed.Id
                                : "', and Revit gave it a new id, " + changed.Id));
                        toCompare.Add(Tuple.Create(sheetSaid, changed.Id, held, stoodThere, onThisSheet.Id));
                        continue;
                    }
                    findings.Add(sheetSaid + ": the type could not be changed in place - " + whyNot);
                }

                // ---- THE SECOND ROAD: none there, or Revit would not change it ----
                FamilyInstance placed = null;
                string placeRefused = null;
                var oldId = onThisSheet == null ? ElementId.InvalidElementId : onThisSheet.Id;
                using (var trial = new SubTransaction(doc))
                {
                    trial.Start();
                    try
                    {
                        if (onThisSheet != null) doc.Delete(oldId);
                        placed = doc.Create.NewFamilyInstance(XYZ.Zero, symbol, sheet);
                        if (placed == null || placed.GetTypeId() != symbol.Id || placed.OwnerViewId != sheet.Id)
                            placeRefused = "a read back does not find '" + newName + "' on the sheet";
                    }
                    catch (Exception ex) { placeRefused = ex.Message; }
                    if (placeRefused == null) trial.Commit(); else trial.RollBack();
                }
                if (placeRefused != null)
                {
                    refused.Add(sheetSaid + ": " + placeRefused + (onThisSheet == null ? "" : ". It keeps '" + wasCalled + "'"));
                    // The held instance is read off the sheet again if this one comes twice.
                    blockOnSheet[sheet.Id] = onThisSheet == null ? null : doc.GetElement(oldId) as FamilyInstance;
                    continue;
                }
                blockOnSheet[sheet.Id] = placed;

                if (onThisSheet == null)
                {
                    // NOTHING WAS DELETED, SO IT MUST NOT SAY SO. A sheet that
                    // never had a border and a sheet that lost its data are
                    // different outcomes and only one of them needs checking
                    // afterwards - cases.yaml names this distinction itself.
                    replaced.Add(string.Format("sheet {0} - had NO title block, and '{1}' was "
                        + "placed on it. Nothing was lost; there was nothing there",
                        sheet.SheetNumber, newName));
                }
                else
                {
                    replaced.Add(string.Format("sheet {0} - '{1}' was DELETED and replaced. Anything "
                        + "typed into that title block instance is gone{2}; the sheet's own number, "
                        + "name and dates are not", sheet.SheetNumber, wasCalled, held.Count == 0 ? ""
                        : " - it held " + string.Join(", ", held.Select(v => v[1] + " '" + v[2] + "'"))));
                    toCompare.Add(Tuple.Create(sheetSaid, placed.Id, new List<string[]>(), stoodThere, oldId));
                }
            }

            // ---- WHAT DID NOT COME ACROSS, read once for every sheet ----
            if (toCompare.Count > 0) doc.Regenerate();
            foreach (var one in toCompare)
            {
                var block = doc.GetElement(one.Item2) as FamilyInstance;
                if (block == null || block.GetTypeId() != symbol.Id)
                    throw new InvalidOperationException(one.Item1 + ": the title block does not read back as '" + newName
                        + "' once the sheets were redrawn. The call failed, and Heron rolls the whole call back.");
                if (one.Item3.Count > 0)
                {
                    var nowOn = parametersOn(block);
                    var noPlace = one.Item3.Where(v => !nowOn.ContainsKey(v[0])).ToList();
                    var differs = one.Item3.Where(v => nowOn.ContainsKey(v[0]) && nowOn[v[0]] != v[2]).ToList();
                    if (noPlace.Count > 0)
                        findings.Add(one.Item1 + ": the new title block has no parameter for " + string.Join(", ",
                            noPlace.Select(v => v[1] + " '" + v[2] + "'")) + ", so it cannot show them. Typed, or the old "
                            + "family's own starting value - Revit does not say which");
                    if (differs.Count > 0)
                        findings.Add(one.Item1 + ": reads differently in the new title block: " + string.Join(", ",
                            differs.Select(v => v[1] + " was '" + v[2] + "', now '" + nowOn[v[0]] + "'")));
                }
                var wentWithIt = one.Item4.Where(s => s.Key != one.Item5 && doc.GetElement(s.Key) == null).ToList();
                var gone = wentWithIt.Where(s => s.Value != InsideTheBlock)
                    .GroupBy(s => s.Value).Select(g => g.Count() + " " + g.Key).ToList();
                if (gone.Count > 0)
                    findings.Add(one.Item1 + ": gone from the sheet with the old title block: " + string.Join(", ", gone));
                var itsOwn = wentWithIt.Count(s => s.Value == InsideTheBlock);
                if (itsOwn > 0)
                    findings.Add(one.Item1 + ": the old title block's own revision schedule (" + itsOwn + ") went with it - part of "
                        + "that title block family, not a schedule placed on the sheet. The new one shows its own, if its family has one");
            }
        }
    }
}
