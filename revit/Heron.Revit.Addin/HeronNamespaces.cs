// Heron-Agent:  HERON-REVIT-CMP-021
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Reflection;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Which namespaces a fragment is compiled with, asked of the API that is
    /// really loaded (row 5b-2352).
    ///
    /// AN IMPORT THAT NAMES NOTHING IS A COMPILE ERROR IN EVERY FRAGMENT, not
    /// only in one that uses it. A year does not say whether a part is there:
    /// an update can add one, so a release without that update has its number
    /// and not the part. So the assembly is asked, once.
    ///
    /// NO REVIT TYPE IS NAMED HERE, so tests/Heron.StackGuard.TestHost builds
    /// this file from source and compiles a script with what it answers. The
    /// lists are HeronFragmentImports'.
    /// </summary>
    internal static class HeronNamespaces
    {
        /// <summary>ALWAYS, then each of WHERETHERE that has a public type in API.</summary>
        internal static string[] With(string[] always, string[] whereThere, Assembly api)
        {
            var there = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in PublicTypes(api))
                if (type != null && type.IsPublic && type.Namespace != null) there.Add(type.Namespace);

            var names = new List<string>(always);
            foreach (var name in whereThere)
                if (there.Contains(name)) names.Add(name);
            return names.ToArray();
        }

        /// <summary>
        /// What can be read of them. An assembly that will not say costs the
        /// names asked of it, and every fragment that needs none still compiles.
        /// </summary>
        private static Type[] PublicTypes(Assembly api)
        {
            if (api == null) return Type.EmptyTypes;
            try { return api.GetExportedTypes(); }
            catch (Exception) { }
            try { return api.GetTypes(); }
            catch (ReflectionTypeLoadException some) { return some.Types ?? Type.EmptyTypes; }
            catch (Exception) { return Type.EmptyTypes; }
        }
    }
}
