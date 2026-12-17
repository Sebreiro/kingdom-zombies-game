using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace QuickStructure;

/// <summary>
/// The master plan's counting definition over the hand-written documents of the runtime projects.
/// File lines: `\n` count. Type lines: the declaration span (attributes in, leading trivia such as the documentation
/// comment out), summed over hand-written parts, nested types inside their container. Methods: methods (a partial
/// method once), constructors, operators, conversion operators and finalizers declared directly in the type;
/// interfaces skipped. Fields: each declarator except `const` and `static readonly`; enums skipped. PARTIAL: `partial`
/// on a type that neither derives from Godot.GodotObject nor contains such a type at any depth. NESTED: a nested type
/// whose declared accessibility is not private, except a delegate with Godot.SignalAttribute directly in a type that
/// derives from Godot.GodotObject (Godot's generator emits a public event of the delegate's type, so it cannot be
/// private).
/// </summary>
internal static class Measure
{
    /// <summary>The rules in report order.</summary>
    public static readonly ImmutableArray<string> Rules =
            ["SIZE_FILE_LINES", "SIZE_TYPE_LINES", "SIZE_METHODS", "SIZE_FIELDS", "PARTIAL", "NESTED"];

    private const int MaxLines = 500;
    private const int MaxMethods = 20;
    private const int MaxFields = 15;

    /// <summary>Measures the runtime projects of a workspace for the given scopes (empty: everything).</summary>
    public static MeasureReport Run(RuntimeWorkspace workspace, IReadOnlyList<string> scopes)
    {
        List<(string Path, int Lines)> files = [];
        Dictionary<string, TypeTally> tallies = new(StringComparer.Ordinal);
        HashSet<string> seenFiles = new(StringComparer.Ordinal);
        foreach (ProjectModel project in workspace.Projects.Where(project => project.Runtime))
        {
            CSharpCompilation compilation = workspace.Compilations[project.Name];
            foreach (string path in project.Documents)
            {
                string text = workspace.Texts[path];
                if (RuntimeWorkspace.IsGenerated(path: path, text: text) || !seenFiles.Add(path))
                {
                    continue;
                }

                files.Add((path, text.Count(character => character == '\n')));
                SyntaxTree tree = workspace.Tree(project: project, path: path);
                SemanticModel model = compilation.GetSemanticModel(tree);
                foreach (MemberDeclarationSyntax node in tree.GetRoot().DescendantNodes()
                        .OfType<MemberDeclarationSyntax>()
                        .Where(node => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax))
                {
                    if (model.GetDeclaredSymbol(node) is not INamedTypeSymbol symbol)
                    {
                        continue;
                    }

                    string name = SymbolNames.Display(type: symbol);
                    if (!tallies.TryGetValue(name, out TypeTally? tally))
                    {
                        tally = new TypeTally(symbol: symbol);
                        tallies[name] = tally;
                    }

                    tally.Add(node: node, model: model, path: path);
                }
            }
        }

        List<MeasuredType> types = [.. tallies.Values.Select(tally => tally.ToMeasured())
                .Where(type => type.Parts.Any(part => InScope(path: part, scopes: scopes)))
                .OrderBy(type => type.Type, StringComparer.Ordinal)];
        List<(string Path, int Lines)> scopedFiles = [.. files.Where(file => InScope(path: file.Path, scopes: scopes))
                .OrderBy(file => file.Path, StringComparer.Ordinal)];
        List<MeasureViolation> violations = [];
        foreach ((string path, int lines) in scopedFiles.Where(file => file.Lines > MaxLines))
        {
            violations.Add(new MeasureViolation
            {
                Rule = "SIZE_FILE_LINES", Type = null, Path = path, Paths = [path], Value = lines, Limit = MaxLines,
            });
        }

        foreach (MeasuredType type in types)
        {
            TypeTally tally = tallies[type.Type];
            if (type.Lines > MaxLines)
            {
                violations.Add(Violation(rule: "SIZE_TYPE_LINES", type: type, value: type.Lines, limit: MaxLines));
            }

            if (tally.CountsMethods && type.Methods > MaxMethods)
            {
                violations.Add(Violation(rule: "SIZE_METHODS", type: type, value: type.Methods, limit: MaxMethods));
            }

            if (tally.CountsFields && type.Fields > MaxFields)
            {
                violations.Add(Violation(rule: "SIZE_FIELDS", type: type, value: type.Fields, limit: MaxFields));
            }

            if (type.Partial && !GodotPartialAllowed(type: tally.Symbol))
            {
                violations.Add(Violation(rule: "PARTIAL", type: type, value: type.Parts.Length, limit: "godot-only"));
            }

            if (type.Nested && tally.Symbol.DeclaredAccessibility != Accessibility.Private
                    && !IsGodotSignalDelegate(type: tally.Symbol))
            {
                violations.Add(Violation(rule: "NESTED", type: type, value: type.Accessibility, limit: "private"));
            }
        }

        ImmutableArray<MeasureViolation> sorted = [.. violations
                .OrderBy(violation => violation.Rule, StringComparer.Ordinal)
                .ThenBy(violation => violation.Type ?? violation.Path, StringComparer.Ordinal)];
        return new MeasureReport
        {
            Scope = [.. scopes],
            Files = [.. scopedFiles],
            Types = [.. types],
            Violations = sorted,
            Totals = [.. Rules.Select(rule => (rule, sorted.Count(violation => violation.Rule == rule)))],
        };
    }

    /// <summary>Is true when the path is a scope path or lies under one; no scope means everything.</summary>
    public static bool InScope(string path, IReadOnlyList<string> scopes)
    {
        return scopes.Count == 0 || scopes.Any(scope =>
        {
            string trimmed = scope.TrimEnd('/');
            return path == trimmed || path.StartsWith(trimmed + "/", StringComparison.Ordinal);
        });
    }

    /// <summary>Is true for a type deriving from Godot.GodotObject or containing such a type at any depth.</summary>
    public static bool GodotPartialAllowed(INamedTypeSymbol type)
    {
        return DerivesFromGodotObject(type: type) || type.GetTypeMembers().Any(GodotPartialAllowedByDerivation);
    }

    private static bool GodotPartialAllowedByDerivation(INamedTypeSymbol type)
    {
        return GodotPartialAllowed(type: type);
    }

    private static bool DerivesFromGodotObject(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.ToDisplayString() == "Godot.GodotObject")
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsGodotSignalDelegate(INamedTypeSymbol type)
    {
        return type.TypeKind == TypeKind.Delegate
                && type.GetAttributes().Any(attribute =>
                        attribute.AttributeClass?.ToDisplayString() == "Godot.SignalAttribute")
                && type.ContainingType is { } container
                && DerivesFromGodotObject(type: container);
    }

    private static MeasureViolation Violation(string rule, MeasuredType type, object value, object limit)
    {
        return new MeasureViolation
        {
            Rule = rule, Type = type.Type, Path = type.Parts[0], Paths = type.Parts, Value = value, Limit = limit,
        };
    }
}
