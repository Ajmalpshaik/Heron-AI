// NOT STANDALONE. Assumes `elements` and `pinned` are in scope; leaves
// `changed`, `alreadySet`, `refused` and `refusedWhy` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 2 (2026-12-28, row 5b-2509) - EACH REFUSED ELEMENT SAYS WHY, in
// `refusedWhy`: the elements with one reason on one line, in Revit's own words
// where Revit refused. Version 1 gave the ids alone. What is pinned is unchanged.
//
// WHY `alreadySet` IS A SEPARATE NUMBER AND NOT PART OF THE TOTAL.
//
// Setting Pinned to the value it already holds is accepted by Revit and does
// nothing. Counting those would produce "pinned 40" on a batch where 38 were
// already pinned and 2 actually changed - true as English, useless as an
// answer, and the precise shape of the failure this project keeps meeting:
// the number ASKED FOR reported as the number that HAPPENED.
//
// So the state is read FIRST. After the write there is no way to tell an
// element this call changed from one that arrived that way.
//
// NOT EVERYTHING CAN BE PINNED. Revit throws on some elements rather than
// returning false, and a throw part-way abandons the rest of the batch. Each
// one is set individually and a refusal is recorded and stepped over, so a
// batch of two hundred does not end at the eleventh with nothing reported.
// The catch is deliberately narrow in what it DOES - it records the id and
// Revit's words, it never decides the operation succeeded.

var changed = 0;
var alreadySet = 0;
var refused = new List<ElementId>();
var refusedWhy = new List<string>();

// Grouped by the reason, so forty elements refused for one thing are one line.
var reasons = new Dictionary<string, List<ElementId>>();
Action<ElementId, string> refuse = (id, said) =>
{
    refused.Add(id);
    if (!reasons.ContainsKey(said)) reasons[said] = new List<ElementId>();
    reasons[said].Add(id);
};
Func<Exception, string> words = failure => (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.');

foreach (var element in elements)
{
    if (element == null) continue;

    bool was;
    try
    {
        was = element.Pinned;
    }
    catch (Exception failure)
    {
        // Cannot even be READ, so it certainly cannot be set. Refused rather
        // than assumed unpinned - a guess here would be reported as a change.
        refuse(element.Id, "Revit would not say if it is pinned: " + words(failure));
        continue;
    }

    if (was == pinned)
    {
        alreadySet++;
        continue;
    }

    try
    {
        element.Pinned = pinned;
    }
    catch (Exception failure)
    {
        refuse(element.Id, "Revit refused it: " + words(failure));
        continue;
    }

    // READ BACK. The set threw nothing, which is not the same as it having
    // taken - the whole reason MOVE_ELEMENTS now probes positions is that
    // Revit's silence is not evidence. Two reads of the same property.
    if (element.Pinned == pinned) changed++;
    else refuse(element.Id, "Revit took it and it is still " + (pinned ? "not pinned" : "pinned")
        + " when it is read back");
}

foreach (var reason in reasons.Take(10))
    refusedWhy.Add(string.Format("{0} element(s) not {1} - {2}: id {3}{4}", reason.Value.Count,
        pinned ? "pinned" : "unpinned", reason.Key, string.Join(", ", reason.Value.Take(10)),
        reason.Value.Count > 10 ? " and " + (reason.Value.Count - 10) + " more" : ""));
if (reasons.Count > 10)
    refusedWhy.Add(string.Format("and {0} more element(s), for {1} other reason(s)",
        reasons.Skip(10).Sum(r => r.Value.Count), reasons.Count - 10));
