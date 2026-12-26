// Heron-Agent:  HERON-REVIT-CMP-021
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

namespace Heron.Revit.Addin
{
    /// <summary>
    /// What a fragment may assume is already imported. ONE list, in one place.
    ///
    /// THIS IS A CONTRACT WITH tools/check-fragments-compile.py, and the gate
    /// says so itself:
    ///
    ///     "THIS LIST IS A CONTRACT WITH UNBUILT WORK. It declares what a
    ///      fragment may assume is in scope, so D-28's in-process Roslyn
    ///      executor must supply the same set. A namespace added here and not
    ///      there compiles green and fails at the PC."
    ///
    /// The executor is now built, so the two halves of that sentence exist and
    /// can disagree. tests/test_fragment_imports.py compares them and fails if
    /// they ever do - because the failure it prevents is the worst kind: 343
    /// fragments passing a green gate and one of them throwing at the machine,
    /// for a reason no test on this side could see.
    ///
    /// ADDING A NAMESPACE IS A PROMISE, NOT A CONVENIENCE. Whatever is added
    /// here, the executor must supply and the gate must compile against. A
    /// namespace whose types a fragment could reach ANOTHER way does not
    /// belong - the Revit exceptions namespace was deliberately left out for
    /// exactly that reason.
    ///
    /// IT LIVES IN revit/ BECAUSE IT NAMES THE REVIT API, and the structure
    /// gate refused it anywhere else the moment it was written into platform/.
    /// That refusal is correct even though these are only strings: docs/16
    /// section 4 keeps the adapter boundary at the assembly, and a list of
    /// Revit namespaces is Revit knowledge wherever it is stored.
    /// </summary>
    public static class HeronFragmentImports
    {
        /// <summary>
        /// On every release. In the same order as the gate's own list, so a diff
        /// between the two reads as a diff rather than as a reordering.
        /// </summary>
        private static readonly string[] Always =
        {
            "System",
            "System.Collections.Generic",
            "System.Linq",
            "Autodesk.Revit.ApplicationServices",
            "Autodesk.Revit.DB",

            // Rooms live here - Room.IsPointInRoom is the API designed for the
            // question FILTER_ELEMENTS_IN_ROOM asks, and hand-rolling
            // point-in-polygon is how an L-shaped room gets answered wrongly.
            "Autodesk.Revit.DB.Architecture",
            "Autodesk.Revit.DB.Mechanical",
            "Autodesk.Revit.DB.Plumbing",
            "Autodesk.Revit.DB.Electrical",
            "Autodesk.Revit.DB.Structure",
            "Autodesk.Revit.UI",

            // Extensible storage - the data an add-in writes INTO the file,
            // invisible everywhere in Revit's own interface.
            "Autodesk.Revit.DB.ExtensibleStorage",

            // Revit's analysis visualisation - the gradient overlay with a
            // legend that a value per element is painted with.
            "Autodesk.Revit.DB.Analysis",

            // Revit's appearance assets - what a Realistic view and a
            // rendering draw a material with (D-146). Editing one needs its
            // edit scope, which lives nowhere else.
            "Autodesk.Revit.DB.Visual",

            // Point clouds - a linked scan's points are read through a filter,
            // and only the static factory in this namespace makes one
            // (PROPOSE_LEVELS_FROM_POINT_CLOUD, 2026-11-25).
            "Autodesk.Revit.DB.PointClouds",
        };

        /// <summary>
        /// Only where the RevitAPI that is loaded has a public type in it (row
        /// 5b-2352). An import that names nothing is a compile error in EVERY
        /// fragment, and a year is no proof that a part is there. The gate holds
        /// the same names and asks the compiler the same question.
        /// </summary>
        private static readonly string[] WhereThere =
        {
            // Fabrication - the fabrication parts and the settings they are
            // made from.
            "Autodesk.Revit.DB.Fabrication",

            // Coordination models linked into a project. Seen in the API of
            // 2026 and 2027, and in none before.
            "Autodesk.Revit.DB.ExternalData",
        };

        /// <summary>
        /// What the executor hands the compiler, asked of the loaded RevitAPI
        /// once. AFTER the two lists: static fields are set in the order written.
        /// </summary>
        public static readonly string[] Namespaces =
            HeronNamespaces.With(Always, WhereThere, typeof(Autodesk.Revit.DB.Document).Assembly);
    }
}
