// Heron-Agent:  none
// Heron-Step:   14
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Whether what a tool threw is the tool's own refusal - its plain words
    /// for why it will not do this - or a fault (issue #2266).
    ///
    /// BOTH ARRIVE AS InvalidOperationException, and .NET throws that type by
    /// itself too (an empty list asked for its first item), so the type
    /// decides nothing. The mark does: HeronStackGuard puts it on the one
    /// `throw` the tool wrote for the purpose, before the tool is compiled.
    ///
    /// NO MARK IS A FAULT. A null reference, whatever Revit or .NET throws
    /// from inside a call, a tool throwing over something it caught, and a
    /// tool the guard could not rewrite all read as they always did. So a
    /// refusal can still be told as a fault, and a fault is never told as a
    /// refusal.
    ///
    /// NAMES NO REVIT TYPE, so tests/Heron.StackGuard.TestHost links it by
    /// source and runs it on what the guard really makes.
    /// </summary>
    internal static class HeronToolRefusal
    {
        /// <summary>What the guard writes into the exception's Data.</summary>
        internal const string Key = "Heron.ToolRefusal";

        /// <summary>
        /// The tool's own words, or null when this is not its refusal. The
        /// exception itself and never one inside it: a refusal wrapped in
        /// another exception was caught and thrown again by something else.
        /// </summary>
        internal static string Words(Exception thrown)
        {
            if (thrown == null || thrown.GetType() != typeof(InvalidOperationException)) return null;
            if (thrown.InnerException != null || !thrown.Data.Contains(Key)) return null;
            return string.IsNullOrWhiteSpace(thrown.Message) ? null : thrown.Message;
        }
    }
}
