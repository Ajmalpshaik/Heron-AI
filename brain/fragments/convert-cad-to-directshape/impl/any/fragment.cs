// NOT STANDALONE. Assumes `doc`, `elements` and `category` are in scope, and
// leaves `created`, `skippedSolids`, `noVolume`, `insideOut`, `unreadable`,
// `refusedByRevit`, `notAnImport`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One import, one undo.
//
// AN IMPORT'S SOLIDS ARE INSIDE A GEOMETRY INSTANCE.
//
// Reading the top level of an import's geometry finds no solids at all - just
// the instance that holds them. The walk below goes through it, and a version
// that stopped at the top would report a clean run over a file it never
// opened.
//
// ONLY REAL SOLIDS BECOME ELEMENTS, AND EACH SKIP IS COUNTED FOR ITS OWN REASON
// (version 2, row 5b-2073).
//
// Version 1 put every skip in one number. On a DWG of 91 solids it answered
// `skippedSolids 91` and nothing else - and that number joined four causes
// with four different remedies. So each has its own count now, and a line in
// `findings` saying what it means and what to do:
//
//   noVolume       no faces, or a volume of 0 - a surface or a degenerate
//                  shell. Re-export the file as solids.
//   insideOut      a volume BELOW 0 - a solid whose faces point inwards. Revit
//                  reads it as a solid turned inside out; it is not converted.
//   unreadable     reading its faces or volume threw. Revit's own message for
//                  the first few is in `findings`.
//   refusedByRevit read as a real solid, and Revit would not hold it in a
//                  direct shape.
//
// `skippedSolids` is still their total, so nothing that read it before breaks.
// The first few skipped pieces are read back in `findings` - faces and volume -
// so the next run says WHY, not only how many.
//
// A SHAPE REVIT REFUSES IS NOT LEFT BEHIND (version 2, row 5b-2073).
//
// A direct shape has to exist before Revit is asked whether it will hold a
// shape, so the element is made first, asked, and deleted again when the
// answer is no - or when setting the shape throws. Version 1 left it in the
// model, empty, named in no output; on a Keep it stayed. If even the delete
// fails, its id is said in `findings`, never kept quiet.
//
// NOTHING THE MODELLER HAD IS DELETED.
//
// The import stays. Converting is additive, and which of the two overlapping
// sets to keep is not a decision to make inside a conversion. The only thing
// this ever deletes is a direct shape it made itself, a moment before, that
// Revit would not fill.

var created = new List<ElementId>();
int skippedSolids = 0;
int noVolume = 0;
int insideOut = 0;
int unreadable = 0;
int refusedByRevit = 0;
var notAnImport = new List<ElementId>();
string refused = "";
var findings = new List<string>();

// Revit's internal volume is cubic feet; the reading back is in cubic metres.
const double cubicMetresPerCubicFoot = 0.028316846592;
const int piecesReadBack = 5;
var readBack = new List<string>();
var leftEmpty = new List<ElementId>();
string firstRefusal = "";

Func<double, string> cubicMetres = v => double.IsNaN(v) ? "not a number" : (v * cubicMetresPerCubicFoot).ToString("0.######", System.Globalization.CultureInfo.InvariantCulture) + " m3";

var categoryId = new ElementId(category);

// Asked once. A category that will not take one of these fails every solid
// identically, and finding that out a hundred times is a hundred identical
// rows in a report.
bool categoryTakesIt = false;
try { categoryTakesIt = DirectShape.IsValidCategoryId(categoryId, doc); } catch (Exception) { }

if (!categoryTakesIt)
{
    refused = "Category " + category.ToString() + " will not hold a direct shape. Every solid would " +
              "fail the same way, so nothing was attempted.";
    findings.Add(refused + " Generic Models takes one; pick that or another model category.");
}
else
{
    var geometryOptions = new Options();
    geometryOptions.ComputeReferences = false;
    geometryOptions.IncludeNonVisibleObjects = false;
    geometryOptions.DetailLevel = ViewDetailLevel.Fine;

    int importsRead = 0;

    foreach (var element in elements)
    {
        var import = element as ImportInstance;
        if (import == null)
        {
            if (element != null) notAnImport.Add(element.Id);
            continue;
        }
        importsRead++;

        var solids = new List<Solid>();
        GeometryElement geometry = null;
        try { geometry = import.get_Geometry(geometryOptions); } catch (Exception) { }

        if (geometry != null)
        {
            var pending = new Stack<GeometryElement>();
            pending.Push(geometry);
            while (pending.Count > 0)
            {
                var current = pending.Pop();
                foreach (GeometryObject item in current)
                {
                    var solid = item as Solid;
                    if (solid != null)
                    {
                        int faces = -1;
                        double volume = 0;
                        string error = null;
                        try
                        {
                            faces = solid.Faces.Size;
                            volume = solid.Volume;
                        }
                        catch (Exception ex) { error = ex.Message; }

                        string why = null;
                        if (error != null) { unreadable++; why = "could not be read - " + error; }
                        else if (faces <= 0 || volume == 0 || double.IsNaN(volume)) { noVolume++; why = "faces " + faces + ", volume " + cubicMetres(volume); }
                        else if (volume < 0) { insideOut++; why = "faces " + faces + ", volume " + cubicMetres(volume) + " (below 0)"; }
                        else { solids.Add(solid); }

                        if (why != null && readBack.Count < piecesReadBack)
                            readBack.Add("import " + import.Id + ": " + why);
                        continue;
                    }
                    var nested = item as GeometryInstance;
                    if (nested != null)
                    {
                        try { pending.Push(nested.GetInstanceGeometry()); } catch (Exception) { }
                    }
                }
            }
        }

        foreach (var solid in solids)
        {
            DirectShape shape = null;
            var geometryObjects = new List<GeometryObject>();
            geometryObjects.Add(solid);
            bool filled = false;
            try
            {
                shape = DirectShape.CreateElement(doc, categoryId);
                if (shape.IsValidShape(geometryObjects))
                {
                    shape.SetShape(geometryObjects);
                    filled = true;
                }
                else if (firstRefusal == "")
                {
                    firstRefusal = "Revit's check says this solid is not a valid direct-shape shape";
                }
            }
            catch (Exception ex)
            {
                if (firstRefusal == "") firstRefusal = ex.Message;
            }

            if (filled)
            {
                created.Add(shape.Id);
                continue;
            }

            refusedByRevit++;
            if (shape != null)
            {
                var emptyId = shape.Id;
                try { doc.Delete(emptyId); }
                catch (Exception) { leftEmpty.Add(emptyId); }
            }
        }
    }

    skippedSolids = noVolume + insideOut + unreadable + refusedByRevit;

    if (importsRead == 0)
    {
        findings.Add("None of what was handed in is an imported CAD file, so there was nothing to convert. " +
                     "Select the import itself in the model.");
    }
    else
    {
        findings.Add(string.Format("{0} import(s) read: {1} element(s) made, {2} piece(s) skipped.",
                                   importsRead, created.Count, skippedSolids));
        if (created.Count == 0 && skippedSolids == 0)
            findings.Add("No solid was found in the import at all - it is probably 2D linework. " +
                         "Extract its lines instead, or ask for the file as 3D solids.");
        if (noVolume > 0)
            findings.Add(noVolume + " piece(s) had no faces or no volume - surfaces, not solids. " +
                         "Ask for the file re-exported as 3D solids, not surfaces or meshes.");
        if (insideOut > 0)
            findings.Add(insideOut + " piece(s) read with a volume below 0 - a solid turned inside out. " +
                         "Ask for those to be fixed in the CAD program, or re-exported.");
        if (unreadable > 0)
            findings.Add(unreadable + " piece(s) could not be read by Revit at all - Revit's message for the " +
                         "first few is below. Ask for those pieces re-exported from the CAD program.");
        if (refusedByRevit > 0)
            findings.Add(refusedByRevit + " solid(s) Revit would not hold as a direct shape" +
                         (firstRefusal != "" ? " (Revit said: " + firstRefusal + ")" : "") +
                         ". Nothing was left behind for them. Ask for those pieces cleaned up in the " +
                         "CAD program.");
        if (readBack.Count > 0)
            findings.Add("The first skipped piece(s), as Revit read them: " + string.Join("; ", readBack) + ".");
        if (leftEmpty.Count > 0)
            findings.Add("Revit refused " + leftEmpty.Count + " shape(s) and then would not let the empty " +
                         "element be removed: " + string.Join(", ", leftEmpty) +
                         ". Discard this change, or delete those ids by hand after Keep.");
    }
    if (notAnImport.Count > 0)
        findings.Add(notAnImport.Count + " element(s) handed in are not CAD imports and were passed over.");
}
