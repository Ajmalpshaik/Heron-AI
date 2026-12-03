// NOT STANDALONE. Assumes `doc` is in scope; leaves `printerName`,
// `paperSizes`, `sizeCount`, `currentPaper`, `unnamedSizes` and `findings`
// behind.
//
// READ ONLY. Opens no transaction and needs none. Nothing is set, saved or
// printed - setting a paper size is SET_PRINT_SETTINGS' job, and that is a
// change (row 158, issue #954: "what paper sizes can i print" was declared on
// it, so a question was handed a write).
//
// THE PAPER SIZES BELONG TO THE PRINTER, NOT TO THE PROJECT. Revit offers what
// the printer File > Print has selected offers: the PDF writer and the plotter
// down the corridor give different lists. So the printer is named with the
// list, and the list is given in the order the driver gives it - the order
// File > Print > Setup shows.
//
// THE CURRENT PRINT SETTING'S PAPER is read too, because "can I print A1" is
// usually asked beside "what is it set to now".
//
// A SIZE WITH NO NAME is counted in `unnamedSizes`, never dropped without a
// word (D-64).

var printerName = "";
var paperSizes = "";
var sizeCount = 0;
var currentPaper = "";
var unnamedSizes = 0;
var findings = new List<string>();

PrintManager printManager = null;
try { printManager = doc.PrintManager; } catch (Exception) { printManager = null; }

if (printManager == null)
{
    findings.Add("Revit would not open its print manager for this document, so no printer or paper size "
        + "could be read. File > Print shows what this computer offers.");
}
else
{
    try { printerName = printManager.PrinterName ?? ""; } catch (Exception) { printerName = ""; }

    var names = new List<string>();
    var listThrew = false;
    try
    {
        foreach (PaperSize size in printManager.PaperSizes)
        {
            if (size == null) { unnamedSizes++; continue; }
            var name = "";
            try { name = size.Name ?? ""; } catch (Exception) { name = ""; }
            if (name.Trim().Length == 0) { unnamedSizes++; continue; }
            names.Add(name);
        }
    }
    catch (Exception) { listThrew = true; }
    sizeCount = names.Count;
    paperSizes = string.Join("\n", names.ToArray());

    try
    {
        var setting = printManager.PrintSetup.CurrentPrintSetting;
        if (setting != null && setting.PrintParameters != null && setting.PrintParameters.PaperSize != null)
            currentPaper = setting.PrintParameters.PaperSize.Name ?? "";
    }
    catch (Exception) { currentPaper = ""; }

    var printerText = printerName.Length > 0 ? "'" + printerName + "'" : "the selected printer (Revit gave no name)";
    if (listThrew && sizeCount == 0)
    {
        findings.Add("The driver of " + printerText + " would not give its paper sizes. Choose the printer in "
            + "File > Print and ask again - the sizes come from the driver, not from Revit.");
    }
    else if (sizeCount == 0)
    {
        findings.Add(printerText + " offers no paper size Revit can name. Choose another printer in File > Print "
            + "and ask again.");
    }
    else
    {
        findings.Add(string.Format("{0} offers {1} paper size(s), listed in the order its driver gives them. "
            + "Another printer offers another list.", printerText, sizeCount)
            + (listThrew ? " The driver stopped part way, so the list may be short." : ""));
    }
    findings.Add(currentPaper.Length > 0
        ? "The current print setting prints on " + currentPaper + "."
        : "The current print setting's paper size could not be read.");
    if (unnamedSizes > 0)
        findings.Add(unnamedSizes + " paper size(s) the driver gave with no name were passed over.");
}
