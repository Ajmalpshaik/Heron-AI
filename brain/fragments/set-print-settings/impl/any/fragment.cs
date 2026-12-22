// NOT STANDALONE. Assumes `doc`, `paperSizeName`, `orientation`, `zoomToFit`
// and `saveAsName` are in scope, and leaves `availableSizes`, `applied`,
// `savedAs` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) for the document side.
//
// THE PAPER SIZES BELONG TO THE DRIVER.
//
// Revit offers what the CURRENT printer offers. A size on the PDF writer may
// not exist on the plotter down the corridor, and asking for a missing one
// fails in a way that reads as a Revit fault. What the driver actually has is
// always reported, so a refusal can be read against the list.
//
// AND THE PRINT MANAGER IS NOT TRANSACTIONAL.
//
// These settings are application state as much as document state: an undo does
// not reliably put the previous paper size back.
//
// EVERY ASSIGNMENT IS GUARDED ON ITS OWN.
//
// Some drivers throw on a paper size rather than refusing it, and one that
// throws must not cost the orientation and the fit as well. What was not taken
// is named in `refused`, and a setting that would not hold it is not saved.

var availableSizes = new List<string>();
var applied = new List<string>();
string savedAs = "";
string refused = "";

PrintManager printManager = null;
try { printManager = doc.PrintManager; }
catch { refused = "The print manager could not be opened."; }

if (printManager != null)
{
    PaperSize wantedSize = null;
    try
    {
        foreach (PaperSize size in printManager.PaperSizes)
        {
            if (size == null) continue;
            string sizeName = "";
            try { sizeName = size.Name ?? ""; } catch { }
            availableSizes.Add(sizeName);
            if (sizeName.Length > 0 &&
                string.Equals(sizeName, (paperSizeName ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                wantedSize = size;
        }
    }
    catch { }

    if (!string.IsNullOrEmpty((paperSizeName ?? "").Trim()) && wantedSize == null)
        refused = "This print driver has no paper size called '" + paperSizeName +
                  "'. What it does have is in availableSizes - the sizes come from the driver, " +
                  "not from Revit.";

    // VERSION 2: EVERYTHING ASKED IS CHECKED BEFORE ANYTHING IS SET. Version 1
    // set the size, the orientation and the fit and only then found the save
    // name taken, and it set the fit even when nothing had been asked for.
    string wantedOrientation = (orientation ?? "").Trim().ToLowerInvariant();
    string name = (saveAsName ?? "").Trim();
    bool nothingAsked = wantedSize == null && wantedOrientation.Length == 0 && name.Length == 0 && !zoomToFit;

    if (refused.Length == 0 && wantedOrientation.Length > 0
        && wantedOrientation != "portrait" && wantedOrientation != "landscape")
        refused = "'" + orientation + "' is not an orientation - say portrait or landscape. Nothing was set.";

    if (refused.Length == 0 && name.Length > 0)
    {
        // A name already in use is refused rather than overwritten: quietly
        // replacing the setting another drawing set prints with is worse than
        // saying no.
        foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(PrintSetting)))
        {
            string existing = "";
            try { existing = element.Name ?? ""; } catch { }
            if (!string.Equals(existing, name, StringComparison.OrdinalIgnoreCase)) continue;
            refused = "A print setting called '" + name + "' already exists, and overwriting " +
                      "one another drawing set prints with is not what 'save as' means. Nothing was set.";
            break;
        }
    }

    if (refused.Length == 0 && !nothingAsked)
    {
        PrintSetup setup = null;
        try { setup = printManager.PrintSetup; } catch { }

        IPrintSetting setting = null;
        try { setting = setup.CurrentPrintSetting; } catch { }

        PrintParameters parameters = null;
        try { parameters = setting.PrintParameters; } catch { }

        if (parameters == null)
            refused = "The current print setting has no parameters to change.";
        else
        {
            // What the driver would not take, said rather than passed over.
            var notTaken = new List<string>();
            if (wantedSize != null)
            {
                try { parameters.PaperSize = wantedSize; applied.Add("paper size"); }
                catch (Exception ex) { notTaken.Add("the paper size '" + paperSizeName + "' (" + ex.Message + ")"); }
            }

            if (wantedOrientation.Length > 0)
            {
                try
                {
                    parameters.PageOrientation = wantedOrientation == "portrait"
                        ? PageOrientationType.Portrait
                        : PageOrientationType.Landscape;
                    applied.Add("orientation");
                }
                catch (Exception ex) { notTaken.Add("the orientation " + wantedOrientation + " (" + ex.Message + ")"); }
            }

            try
            {
                parameters.ZoomType = zoomToFit ? ZoomType.FitToPage : ZoomType.Zoom;
                applied.Add("fit");
            }
            catch (Exception ex) { notTaken.Add("the fit (" + ex.Message + ")"); }

            if (notTaken.Count > 0)
                refused = "The print driver would not take " + string.Join(", nor ", notTaken) + "."
                        + (name.Length > 0 ? " '" + name + "' was not saved, because it would not hold what was asked." : "");
            else if (name.Length > 0)
            {
                try { setup.SaveAs(name); savedAs = name; }
                catch (Exception ex) { refused = "Revit refused to save the print setting '" + name + "': " + ex.Message; }
            }
        }
    }
}
