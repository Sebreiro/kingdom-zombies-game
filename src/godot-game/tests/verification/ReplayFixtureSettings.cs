using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace KingdomZombies.Phase1.Tests;
/// <summary>
/// Settings a historical producer replay restores so frozen game sources compile as they did when they were
/// recorded, independent of later namespace moves and of rules the live checkout turns on.
/// </summary>
internal static class ReplayFixtureSettings
{
    /// <summary>
    /// Gets the exact 33 bytes of the game <c>.editorconfig</c> at revision 13a969f0. Its <c>root = true</c> keeps
    /// every rule of the root <c>.editorconfig</c> (root style rules, IDE0130 and the runtime section) away from the
    /// frozen game sources, which were produced under this file; the live build keeps every rule.
    /// </summary>
    internal static byte[] HistoricalGameEditorConfig => "root = true\n\n[*]\ncharset = utf-8\n"u8.ToArray();

    /// <summary>
    /// Returns the text of the replay's generated <c>ReplayNamespaces.cs</c>: one <c>global using</c> line per
    /// namespace the sources declare (file-scoped or block, nested ones by full name) other than the core and
    /// multiplayer-abstractions root namespaces, distinct, in ordinal order, LF line ends and a final newline; or
    /// null when there is none. Frozen sources import only the root namespaces, so types that later move into a
    /// feature sub-namespace stay visible to them.
    /// </summary>
    internal static string? GlobalUsings(IEnumerable<string> sources)
    {
        string[] names = [.. sources.SelectMany(selector: source => CSharpSyntaxTree.ParseText(text: source,
                cancellationToken: TestContext.Current.CancellationToken).GetRoot(
                        cancellationToken: TestContext.Current.CancellationToken).DescendantNodes()
                .OfType<BaseNamespaceDeclarationSyntax>()).Select(selector: FullName).Where(predicate: name =>
                        !_roots.Contains(value: name, comparer: StringComparer.Ordinal))
                .Distinct(comparer: StringComparer.Ordinal).Order(comparer: StringComparer.Ordinal)];
        return names.Length == 0 ? null : string.Concat(values: names.Select(selector: name =>
                "global using " + name + ";\n"));
    }

    private static readonly string[] _roots = ["KingdomZombies.Core", "KingdomZombies.Multiplayer.Abstractions"];
    private static string FullName(BaseNamespaceDeclarationSyntax declaration)
    {
        return string.Join(separator: ".", values: declaration.AncestorsAndSelf()
                .OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(selector: item => item.Name.ToString()));
    }
}
