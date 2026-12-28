// NOT STANDALONE. Assumes `doc`, `elements`, `newTypeName` and `typeName` are
// in scope; leaves `findings`, `createdTypeId`, `sourceTypeName`, `noType`
// and `refused` behind.
//
// VERSION 2 (2026-11-16, FRAGMENT-ISSUES row 5b-1705) - A TYPE IS DUPLICATED
// FROM THE TYPE ITSELF. Version 1 asked each element handed in for its type,
// and a TYPE answers that with no type - so a door type picked by SELECT_TYPES
// landed in `noType`, and each new door size cost a seed instance placed only
// to be duplicated from (Ajmalpshaik/Heron-AI#853, Revit 2024, item B7). Now:
//   - an element handed in that IS a type is that type;
//   - `typeName` names one with nothing selected - "Family: Type" as the
//     Project Browser shows it ("M_Single-Flush: 0915 x 2134mm"), or a type
//     name alone when exactly one type in the project has it. Typed wins over
//     the selection, and the answer says the selection was not used. A name
//     that matches no type, or a bare name more than one family has, is
//     refused with what it found - never the first match (D-54).
// Everything after the source type is found is version 1's, unchanged.
//
// VERSION 3 (2026-12-20, FRAGMENT-ISSUES row 5b-2320) - A NAME THAT MATCHES NO
// TYPE IS REFUSED WITH THE TYPES IT DOES HAVE. Found in the title block session
// (Revit 2024): typeName="Solid Black" in a family whose only filled region
// type is "Filled region 1" answered NOTHING CHANGED with only "Name it as
// Family: Type". It now lists the types of the family typed before a colon, or
// types sharing a word with the name, or the kinds of type the document holds -
// capped, and nothing is chosen for the modeller (D-54).
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// MORE THAN ONE SOURCE TYPE IS A REFUSAL, NOT A LOOP. Revit requires type names
// to be unique, so one literal name applied to several distinct types succeeds
// on the first and fails on the rest - a batch that reports success and half
// happened. The types are counted first and named in the refusal, which is the
// information the user needed in order to narrow the selection.
//
// FORTY INSTANCES OF ONE TYPE GIVE ONE NEW TYPE. The types are de-duplicated by
// id before anything is created.
//
// AN ELEMENT WITH NO RESOLVABLE TYPE IS REPORTED, NOT SKIPPED. It is usually a
// sign the selection contains something that is not what the user thinks it is.
//
// NOTHING IS SET ON THE NEW TYPE AND NO INSTANCE IS MOVED ONTO IT. A duplicate
// is an exact copy; making it different is WRITE_ELEMENT_PARAMETERS, and moving
// instances is CHANGE_ELEMENT_TYPE. Doing either here would be deciding on
// somebody's behalf that their existing elements should change.

var findings = new List<string>();
var createdTypeId = ElementId.InvalidElementId;
var sourceTypeName = "";
var noType = new List<ElementId>();

var sources = new List<ElementType>();

// VERSION 4 (row 5b-2690): why no type was made, filled only when none was, so
// the answer's first lines read REFUSED.
var refused = "";

// VERSION 2: the type typed by name, when one is. Everything from here to the
// last finding sits in one block, so its working values - the name typed, the
// selection echoed back - are not handed back beside the answer (the lesson of
// ROTATE_ELEMENTS' row 5b-1708).
{
var typedName = (typeName ?? "").Trim();
var byName = typedName.Length > 0 && !string.Equals(typedName, "none", StringComparison.OrdinalIgnoreCase);
var handedIn = elements ?? new List<Element>();
string refusal = null;

if (byName)
{
    Func<ElementType, string> familyOf = t =>
    {
        try { return t.FamilyName ?? ""; } catch (Exception) { return ""; }
    };
    var allTypes = new FilteredElementCollector(doc).WhereElementIsElementType()
        .OfType<ElementType>().ToList();

    var colon = typedName.IndexOf(':');
    List<ElementType> hits;
    if (colon > 0)
    {
        var family = typedName.Substring(0, colon).Trim();
        var type = typedName.Substring(colon + 1).Trim();
        hits = allTypes.Where(t => string.Equals(familyOf(t), family, StringComparison.OrdinalIgnoreCase)
            && string.Equals(t.Name ?? "", type, StringComparison.OrdinalIgnoreCase)).ToList();
        // A type whose own name holds a colon is still found by that whole name.
        if (hits.Count == 0)
            hits = allTypes.Where(t => string.Equals(t.Name ?? "", typedName, StringComparison.OrdinalIgnoreCase))
                .ToList();
    }
    else
    {
        hits = allTypes.Where(t => string.Equals(t.Name ?? "", typedName, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    if (hits.Count == 1)
    {
        sources.Add(hits[0]);
        if (handedIn.Count > 0)
            findings.Add(string.Format("The type was named, so the {0} element(s) selected were not used",
                handedIn.Count));
    }
    else if (hits.Count == 0)
    {
        // VERSION 3 (2026-12-20, row 5b-2320): SAY WHAT IT DOES HAVE. The refusal
        // used to stop at "Name it as Family: Type", which sent a modeller
        // typing "Solid Black" into a family whose one filled region type is
        // "Filled region 1" back to the Project Browser to find out. Nothing is
        // picked for them (D-54): the types are listed, capped, and the call
        // stays refused. The types of the FAMILY named before the colon when
        // that family exists, else the types whose name shares a word with the
        // name typed, else the kinds of type the document holds with a few
        // names each.
        var found = new List<string>();
        var offered = "";
        if (colon > 0)
        {
            var wantedFamily = typedName.Substring(0, colon).Trim();
            var sameFamily = allTypes.Where(t => string.Equals(familyOf(t), wantedFamily,
                StringComparison.OrdinalIgnoreCase)).ToList();
            if (sameFamily.Count > 0)
            {
                found = sameFamily.Select(t => "'" + t.Name + "'").Distinct().ToList();
                offered = string.Format("The family '{0}' has {1} type(s): ", wantedFamily, sameFamily.Count);
            }
        }
        if (found.Count == 0)
        {
            var lookedFor = typedName.Substring(colon > 0 ? colon + 1 : 0)
                .Split(new[] { ' ', '-', '_', ',', ':' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 3).Select(w => w.ToLowerInvariant()).Distinct().ToList();
            var near = allTypes.Where(t => !string.IsNullOrEmpty(t.Name)
                && lookedFor.Any(w => (t.Name + " " + familyOf(t)).ToLowerInvariant().Contains(w))).ToList();
            if (near.Count > 0)
            {
                found = near.Select(t => "'" + familyOf(t) + ": " + t.Name + "'").Distinct().ToList();
                offered = "Types with a word in common with it: ";
            }
        }
        var otherKinds = "";
        if (found.Count == 0)
        {
            // VERSION 3, found running Group TO's TO5 on Revit 2024 (2026-12-20):
            // a list cut at 12 kinds, A to Z, stopped before "Filled Region", the
            // very kind asked about. So: the kinds whose name shares a word with
            // the name typed (or with "region", "type") come first, the first
            // twelve carry a few names each, and every kind after them is still
            // NAMED (with its count), up to 80, so the asked kind is never cut.
            var words = typedName.Split(new[] { ' ', '-', '_', ',', ':' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 3).Select(w => w.ToLowerInvariant()).ToList();
            var kinds = allTypes.Where(t => !string.IsNullOrEmpty(familyOf(t)))
                .GroupBy(t => familyOf(t))
                .OrderBy(g => words.Any(w => g.Key.ToLowerInvariant().Contains(w)) ? 0 : 1)
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase).ToList();
            found = kinds.Take(12).Select(g => "'" + g.Key + "' (" + g.Count() + ": "
                + string.Join(", ", g.Take(3).Select(t => "'" + t.Name + "'")) + (g.Count() > 3 ? ", ..." : "")
                + ")").ToList();
            // A kind with 3 types or fewer is listed with its type names even past the
            // twelfth (a family's "Filled region 1" is then named, TO5 re-run 2026-12-20).
            var rest = kinds.Skip(12).Select(g => g.Count() <= 3
                ? "'" + g.Key + "' (" + g.Count() + ": " + string.Join(", ", g.Select(t => "'" + t.Name + "'")) + ")"
                : "'" + g.Key + "' (" + g.Count() + ")").ToList();
            if (rest.Count > 0)
                otherKinds = " Other kinds: " + string.Join(", ", rest.Take(80))
                    + (rest.Count > 80 ? string.Format(", and {0} more", rest.Count - 80) : "") + ".";
            offered = "It holds these kinds of type, with how many each and a few names: ";
        }
        var shown = string.Join(", ", found.Take(12))
            + (found.Count > 12 ? string.Format(", and {0} more", found.Count - 12) : "");
        var whereWord = doc.IsFamilyDocument ? "this family" : "this project";
        refusal = string.Format("No type in {3} is called '{0}'. Name it as the Project Browser "
            + "shows it, \"Family: Type\" - \"M_Single-Flush: 0915 x 2134mm\". {1}{2}.{4} NOTHING was created",
            typedName, offered.Length > 0 ? offered : "", found.Count > 0 ? shown : "It has no types at all",
            whereWord, otherKinds);
    }
    else
    {
        refusal = string.Format("'{0}' is the name of {1} types, so it does not say which one. Name it as "
            + "\"Family: Type\" - one of: {2}. NOTHING was created", typedName, hits.Count,
            string.Join(", ", hits.Take(10).Select(t => "'" + familyOf(t) + ": " + t.Name + "'")));
    }
}

foreach (var element in (byName ? new List<Element>() : handedIn))
{
    if (element == null) continue;

    // VERSION 2: a type handed in is the type to duplicate - SELECT_TYPES
    // hands types, and a type has no type of its own to ask for.
    var itself = element as ElementType;
    if (itself != null)
    {
        if (!sources.Any(t => t.Id == itself.Id)) sources.Add(itself);
        continue;
    }

    var typeId = element.GetTypeId();
    if (typeId == ElementId.InvalidElementId) { noType.Add(element.Id); continue; }

    var type = doc.GetElement(typeId) as ElementType;
    if (type == null) { noType.Add(element.Id); continue; }

    // Compared as ElementId to ElementId. Never as a number - that is what
    // broke at Revit 2024.
    if (!sources.Any(t => t.Id == type.Id)) sources.Add(type);
}

if (refusal != null)
{
    refused = refusal;
    findings.Add(refused);
}
else if (sources.Count == 0)
{
    refused = handedIn.Count == 0
        ? "Nothing was selected and no type was named, so there is nothing to duplicate. Select an element "
          + "or a type, or name the type as \"Family: Type\""
        : "Nothing in the selection resolves to a type, so there is nothing to duplicate";
    findings.Add(refused);
}
else if (sources.Count > 1)
{
    refused = string.Format(
        "The selection sits on {0} different types, and one name cannot serve them all - Revit needs type "
        + "names to be unique. NOTHING was created. The types are: {1}",
        sources.Count, string.Join(", ", sources.Select(t => "'" + t.Name + "'")));
    findings.Add(refused);
}
else
{
    var source = sources[0];
    sourceTypeName = source.Name ?? "";

    try
    {
        var made = source.Duplicate(newTypeName);
        if (made == null)
        {
            refused = string.Format("Duplicating '{0}' returned nothing and no type was made", sourceTypeName);
            findings.Add(refused);
        }
        else
        {
            createdTypeId = made.Id;

            // READ IT BACK. The name Revit ended up with is the answer, not the
            // name that was asked for.
            var back = doc.GetElement(createdTypeId) as ElementType;
            var actual = back == null ? null : back.Name;

            findings.Add(string.Format("'{0}' duplicated as '{1}'{2}. It is an EXACT copy - set what makes "
                + "it different before using it, and nothing has been moved onto it",
                sourceTypeName, actual ?? newTypeName,
                (actual != null && actual != newTypeName)
                    ? string.Format(" (asked for '{0}', Revit named it '{1}')", newTypeName, actual)
                    : ""));
        }
    }
    catch (Exception ex)
    {
        // A name already in use is the usual cause, and it is a question for
        // the user rather than something to work around by inventing a name.
        var why = string.Format("Could not duplicate '{0}' as '{1}': {2}",
            sourceTypeName, newTypeName, ex.Message);
        findings.Add(why);
        if (createdTypeId == ElementId.InvalidElementId) refused = why;
    }
}

}

if (noType.Count > 0)
    findings.Add(string.Format("{0} element(s) in the selection have no type that could be resolved",
        noType.Count));
