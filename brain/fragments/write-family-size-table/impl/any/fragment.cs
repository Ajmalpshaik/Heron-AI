// NOT STANDALONE. Assumes `doc`, `csvPath` and `tableName` are in scope;
// leaves `imported`, `rowsBefore`, `rowsAfter`, `tableCreated`, `problem`,
// `notAFamily` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16).
//
// IT REPLACES, IT DOES NOT MERGE. Revit's import overwrites the whole table
// of that name, so a CSV holding five rows leaves a table of five rows. That
// is why `rowsBefore` is read and reported beside `rowsAfter` - a table that
// shrank is the failure worth seeing, and nothing else would show it.
//
// THE HEADER FORMAT IS REVIT'S. Each column reads `Name##type##unit`, the
// first column is the unnamed key. A header Revit cannot parse is refused,
// and the row, column and text that failed are reported rather than
// swallowed: an import that quietly does nothing looks exactly like one that
// worked.
//
// A FAMILY WITH NO MANAGER GETS ONE. A first import into a family that never
// had a lookup table is legitimate, so the manager is created rather than
// refused - and that is said out loud, because gaining a table is a bigger
// change than gaining a row.
//
// VERSION 2 (2026-12-21) - THE CSV'S FILE NAME IS THE TABLE'S NAME. Revit names
// the table after the file and takes no other name, so a `tableName` the file
// does not carry made a SECOND table and left the one meant as it was, while
// this read that one before and after and answered "'X' imported ... 9 row(s)
// before, 9 after" (measured 2026-09-16, see tests/cases.yaml). It is refused
// now, before anything is touched.
//
// VERSION 3 (2026-12-26, issue #2156) - A COLUMN'S TYPE IS SAID. A column headed
// ##OTHER## was imported without a word, and a formula looking a plain number up
// in it was then refused by Revit with no word of the column. Its header is read
// from the CSV and such columns are named, with the header a number needs. And A
// REFUSED IMPORT LEAVES NOTHING: a manager made for it is rolled back with it,
// where version 2 left an empty one behind.

var findings = new List<string>();
var imported = false;
var rowsBefore = 0;
var rowsAfter = 0;
var tableCreated = false;
var problem = "";
var notAFamily = false;

var wantedCsv = (csvPath ?? "").Trim();

// ---- RUN WITHOUT REVIT: begin (tests/test_size_table_columns.py compiles the
// text between these markers, as it is, with no Revit type in it.)
// The columns of a CSV's first line, each {name, type, unit}. Revit's separators
// are a comma, a semicolon, a colon and a pipe; the first column has no type.
Func<string, List<string[]>> headerColumns = line =>
    System.Text.RegularExpressions.Regex.Matches(line ?? "", @"([^,;:|""#]*)##([^,;:|""#]*)##([^,;:|""#]*)")
        .Cast<System.Text.RegularExpressions.Match>()
        .Select(m => new[] { m.Groups[1].Value.Trim(), m.Groups[2].Value.Trim(), m.Groups[3].Value.Trim() }).ToList();

// What to say of the columns no number can be looked up in, or nothing.
Func<List<string[]>, string> otherSaid = columns =>
{
    var other = columns.Where(c => string.Equals(c[1], "OTHER", StringComparison.OrdinalIgnoreCase))
        .Select(c => c[0]).ToList();
    if (other.Count == 0) return "";
    return "Headed ##OTHER##: " + string.Join(", ", other) + ". That is right for a text column. For a number, Revit "
        + "refuses the size_lookup of a Number parameter in it (seen on Revit 2024): head a plain number \"" + other[0]
        + "##NUMBER##GENERAL\", a length ##LENGTH##MILLIMETERS, an angle ##ANGLE##DEGREES, and import again.";
};

// The answer's first line. A refused import changed no row, and says so.
Func<bool, int, int, string> headline = (done, before, after) =>
    done ? "imported; " + before + " row(s) before, " + after + " after"
        : "NOTHING was imported; " + (before > 0 ? "the table still has its " + before + " row(s)" : "no table was changed");
// ---- RUN WITHOUT REVIT: end

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    findings.Add("The document in front is a project, not a family being edited. A lookup table "
        + "belongs to the family - open the family for editing and run this again.");
}
else if (wantedCsv.Length == 0)
{
    findings.Add("No CSV was named. This imports a file over the table, so there is nothing to "
        + "default to.");
}
else
{
    // The name Revit will use is the CSV's filename, whatever is given.
    var slash = wantedCsv.LastIndexOfAny(new char[] { '\\', '/' });
    var leaf = slash >= 0 ? wantedCsv.Substring(slash + 1) : wantedCsv;
    var dot = leaf.LastIndexOf('.');
    var fileTable = dot > 0 ? leaf.Substring(0, dot) : leaf;

    var wantedTable = (tableName ?? "").Trim();
    if (wantedTable.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        wantedTable = wantedTable.Substring(0, wantedTable.Length - 4);
    if (wantedTable.Length == 0) wantedTable = fileTable;

    FamilySizeTableManager manager = null;
    var nameDiffers = wantedTable != fileTable;
    if (nameDiffers)
    {
        // VERSION 2: see the header.
        problem = string.Format("Revit names a lookup table after its CSV file, so this file would "
            + "make or replace the table '{0}', not '{1}'. Rename the file to '{1}.csv', or leave "
            + "tableName out to write '{0}'.", fileTable, wantedTable);
        findings.Add(problem + " No table was touched.");
    }
    else
    {
        try { manager = FamilySizeTableManager.GetFamilySizeTableManager(doc, doc.OwnerFamily.Id); }
        catch (Exception) { manager = null; }
    }

    // VERSION 3: the manager made for a first import and the import itself, kept
    // or rolled back together.
    var whole = new SubTransaction(doc);
    if (!nameDiffers) whole.Start();

    if (manager == null && !nameDiffers)
    {
        // See the header - a first import is legitimate.
        try
        {
            FamilySizeTableManager.CreateFamilySizeTableManager(doc, doc.OwnerFamily.Id);
            manager = FamilySizeTableManager.GetFamilySizeTableManager(doc, doc.OwnerFamily.Id);
            tableCreated = manager != null;
        }
        catch (Exception error)
        {
            problem = error.Message;
            findings.Add(string.Format("This family has no lookup table and one could not be "
                + "created: {0}", error.Message));
        }
    }

    if (manager == null && !nameDiffers)
    {
        if (problem.Length == 0)
        {
            problem = "This family has no lookup table and Revit made none, with no reason given.";
            findings.Add(problem);
        }
        whole.RollBack();
    }

    if (manager != null)
    {
        // BEFORE, so a replacement that shrank the table is visible.
        try
        {
            if (manager.HasSizeTable(wantedTable))
            {
                var existing = manager.GetSizeTable(wantedTable);
                if (existing != null) rowsBefore = existing.NumberOfRows;
            }
        }
        catch (Exception) { rowsBefore = 0; }

        var errorInfo = new FamilySizeTableErrorInfo();
        var ok = false;
        try
        {
            ok = manager.ImportSizeTable(doc, wantedCsv, errorInfo);
        }
        catch (Exception error)
        {
            problem = error.Message;
            ok = false;
        }

        if (!ok)
        {
            // REVIT'S OWN WORDS, WITH WHERE IT FAILED. See the header.
            var detail = "";
            try
            {
                detail = string.Format("{0}; row {1}, column {2}, header text '{3}', file '{4}'",
                    errorInfo.FamilySizeTableErrorType, errorInfo.InvalidRowIndex,
                    errorInfo.InvalidColumnIndex, errorInfo.InvalidHeaderText, errorInfo.FilePath);
            }
            catch (Exception) { }

            if (problem.Length == 0) problem = detail;
            else if (detail.Length > 0) problem = problem + " | " + detail;

            whole.RollBack();
            findings.Add(string.Format("The import was REFUSED and {0}: {1}",
                tableCreated ? "the family still has no lookup table" : "the table is unchanged", problem));
            tableCreated = false;
            // Rolled back, so what was there before is there now.
            rowsAfter = rowsBefore;
        }
        else
        {
            whole.Commit();
            imported = true;
            try
            {
                if (manager.HasSizeTable(wantedTable))
                {
                    var after = manager.GetSizeTable(wantedTable);
                    if (after != null) rowsAfter = after.NumberOfRows;
                }
            }
            catch (Exception) { rowsAfter = 0; }

            findings.Add(string.Format("'{0}' imported from {1}: {2} row(s) before, {3} after.",
                wantedTable, wantedCsv, rowsBefore, rowsAfter));

            // THE IMPORT REPLACES. A table that shrank is not automatically
            // wrong - it is only wrong if nobody meant it - so it is named
            // rather than refused.
            if (rowsBefore > rowsAfter)
            {
                findings.Add(string.Format("The table SHRANK from {0} row(s) to {1}. An import "
                    + "replaces rather than merges, so any row not in the CSV is gone - check "
                    + "that was meant.", rowsBefore, rowsAfter));
            }

            if (tableCreated)
            {
                findings.Add("This family had NO lookup table before and now has one. That is a "
                    + "bigger change than a new row - the family now looks its dimensions up "
                    + "rather than taking them from its own parameters.");
            }

            // Last: a list is cut short in an answer, and a table that shrank
            // matters more.
            try
            {
                var other = otherSaid(headerColumns(System.IO.File.ReadLines(wantedCsv).FirstOrDefault()));
                if (other.Length > 0) findings.Add(other);
            }
            catch (Exception)
            {
                findings.Add("The CSV's first line could not be read again, so its column types were not checked.");
            }
        }
    }
}

findings.Insert(0, headline(imported, rowsBefore, rowsAfter));
