using System;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Sebreiro.CodeRules.Analyzers;

/// <summary>
/// The analyzer options of the structure rules SCR0013 to SCR0015. The rules run only for a syntax tree whose analyzer
/// options say <c>sebreiro_structure_rules = true</c>; the runtime section of the root <c>.editorconfig</c> says it.
/// </summary>
internal static class StructureOptions
{
    /// <summary>The <c>.editorconfig</c> key that switches the structure rules on for a tree.</summary>
    internal const string GateKey = "sebreiro_structure_rules";

    /// <summary>Gets whether the options of a tree switch the structure rules on.</summary>
    /// <param name="options">The analyzer configuration options of one syntax tree.</param>
    /// <returns>True when the gate key is present and equals <c>true</c>, ignoring case.</returns>
    internal static bool IsEnabled(AnalyzerConfigOptions options)
    {
        return options.TryGetValue(key: GateKey, value: out string? value)
                && string.Equals(a: value, b: "true", comparisonType: StringComparison.OrdinalIgnoreCase);
    }
}
