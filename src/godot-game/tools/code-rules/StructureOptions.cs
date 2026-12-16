using System;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Sebreiro.CodeRules.Analyzers;

/// <summary>
/// The analyzer options of the structure rules SCR0013 to SCR0015. The rules run only for a syntax tree whose analyzer
/// options say <c>sebreiro_structure_rules = true</c>; the runtime section of the root <c>.editorconfig</c> says it
/// and also holds the four size limits. A missing or invalid limit falls back to the number written here.
/// </summary>
internal static class StructureOptions
{
    /// <summary>The <c>.editorconfig</c> key that switches the structure rules on for a tree.</summary>
    internal const string GateKey = "sebreiro_structure_rules";

    /// <summary>The key of the largest number of newline characters in a file.</summary>
    internal const string MaxFileLinesKey = "sebreiro_max_file_lines";

    /// <summary>The key of the largest number of lines of a type declaration.</summary>
    internal const string MaxTypeLinesKey = "sebreiro_max_type_lines";

    /// <summary>The key of the largest number of methods of a type.</summary>
    internal const string MaxTypeMethodsKey = "sebreiro_max_type_methods";

    /// <summary>The key of the largest number of fields of a type.</summary>
    internal const string MaxTypeFieldsKey = "sebreiro_max_type_fields";

    /// <summary>The file line limit used when the key is missing or invalid.</summary>
    internal const int DefaultMaxFileLines = 500;

    /// <summary>The type line limit used when the key is missing or invalid.</summary>
    internal const int DefaultMaxTypeLines = 500;

    /// <summary>The method limit used when the key is missing or invalid.</summary>
    internal const int DefaultMaxTypeMethods = 20;

    /// <summary>The field limit used when the key is missing or invalid.</summary>
    internal const int DefaultMaxTypeFields = 15;

    /// <summary>Gets whether the options of a tree switch the structure rules on.</summary>
    /// <param name="options">The analyzer configuration options of one syntax tree.</param>
    /// <returns>True when the gate key is present and equals <c>true</c>, ignoring case.</returns>
    internal static bool IsEnabled(AnalyzerConfigOptions options)
    {
        return options.TryGetValue(key: GateKey, value: out string? value)
                && string.Equals(a: value, b: "true", comparisonType: StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Reads one size limit.</summary>
    /// <param name="options">The analyzer configuration options of one syntax tree.</param>
    /// <param name="key">The limit key.</param>
    /// <param name="fallback">The number to use when the key is missing, not an integer or below one.</param>
    /// <returns>The configured limit or the fallback.</returns>
    internal static int Limit(AnalyzerConfigOptions options, string key, int fallback)
    {
        if (options.TryGetValue(key: key, value: out string? text)
                && int.TryParse(s: text, style: NumberStyles.Integer, provider: CultureInfo.InvariantCulture,
                        result: out int parsed)
                && parsed >= 1)
        {
            return parsed;
        }

        return fallback;
    }

    /// <summary>
    /// Gets whether a syntax tree is hand-written. The option <c>generated_code</c> decides when it is set; otherwise
    /// a file name ending in <c>.g.cs</c>, <c>.g.i.cs</c>, <c>.designer.cs</c> or <c>.generated.cs</c>, a name
    /// starting with <c>TemporaryGeneratedFile_</c> or a first comment holding <c>&lt;auto-generated</c> marks it
    /// generated, the same test the compiler applies.
    /// </summary>
    /// <param name="tree">The syntax tree.</param>
    /// <param name="provider">The analyzer configuration options provider of the compilation.</param>
    /// <returns>True for a hand-written tree.</returns>
    internal static bool IsHandWritten(SyntaxTree tree, AnalyzerConfigOptionsProvider provider)
    {
        if (provider.GetOptions(tree: tree).TryGetValue(key: "generated_code", value: out string? flag))
        {
            if (string.Equals(a: flag, b: "true", comparisonType: StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (string.Equals(a: flag, b: "false", comparisonType: StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return !HasGeneratedName(path: tree.FilePath) && !HasGeneratedHeader(tree: tree);
    }

    private static bool HasGeneratedName(string path)
    {
        string name = path.Substring(startIndex: path.LastIndexOfAny(anyOf: ['/', '\\']) + 1);
        return name.StartsWith(value: "TemporaryGeneratedFile_", comparisonType: StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(value: ".g.cs", comparisonType: StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(value: ".g.i.cs", comparisonType: StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(value: ".designer.cs", comparisonType: StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(value: ".generated.cs", comparisonType: StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasGeneratedHeader(SyntaxTree tree)
    {
        foreach (SyntaxTrivia trivia in tree.GetRoot().GetLeadingTrivia())
        {
            if (trivia.IsKind(kind: SyntaxKind.SingleLineCommentTrivia)
                    || trivia.IsKind(kind: SyntaxKind.MultiLineCommentTrivia))
            {
                string comment = trivia.ToString();
                return Contains(text: comment, value: "<auto-generated")
                        || Contains(text: comment, value: "<autogenerated");
            }
        }

        return false;
    }

    private static bool Contains(string text, string value)
    {
        return text.IndexOf(value: value, comparisonType: StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
