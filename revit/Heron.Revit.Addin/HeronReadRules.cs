// Heron-Agent:  HERON-REVIT-WRK-014, HERON-REVIT-FAM-012
// Heron-Step:   4
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Three small rules RevitWorksets and RevitFamilies count by, with nothing
    /// Revit-shaped in them (FRAGMENT-ISSUES row 5b-2344), so they are proved
    /// without Revit: tests/Heron.Picture.TestHost links this file BY SOURCE.
    /// </summary>
    internal static class HeronReadRules
    {
        /// <summary>
        /// Which of TOTAL things, in order, to look at when no more than MOST
        /// may be: all of them when they fit, else MOST places spread evenly
        /// from the first on. The first MOST in a row are the oldest elements
        /// of a model, and what somebody works on today is the newest.
        /// </summary>
        internal static int[] Evenly(int total, int most)
        {
            if (total <= 0 || most <= 0) return new int[0];
            var count = total < most ? total : most;
            var places = new int[count];
            for (var i = 0; i < count; i++) places[i] = (int)((long)i * total / count);
            return places;
        }

        /// <summary>
        /// One family's own key: its category and its name. Revit lets a door
        /// family and a window family both be called "Standard", and by name
        /// alone the two were one row with the first one's category.
        /// </summary>
        internal static string FamilyKey(string category, string name)
        {
            return (category ?? "") + "\n" + (name ?? "");
        }

        /// <summary>
        /// Whether a type is used by nothing: nothing of it is placed AND no
        /// other type names it. A stair type's run, a curtain wall's panel and
        /// the elbow in a duct type's routing are each placed nowhere of their
        /// own, and none is spare.
        /// </summary>
        internal static bool Unused(long placed, bool namedByAnotherType)
        {
            return placed <= 0 && !namedByAnotherType;
        }
    }
}
