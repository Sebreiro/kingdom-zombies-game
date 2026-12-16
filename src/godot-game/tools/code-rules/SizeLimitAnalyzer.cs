using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Sebreiro.CodeRules.Analyzers;

/// <summary>
/// SCR0013: files and types stay within the size limits. A file holds at most 500 newline characters; a type
/// declaration, nested types inside, spans at most 500 lines, a Godot type of several hand-written parts summed; a
/// class, struct or record declares at most 20 methods (method, constructor, operator, conversion operator and
/// finalizer declarations) and at most 15 fields (declarators, <c>const</c> and <c>static readonly</c> excluded).
/// The limits are the <c>sebreiro_max_*</c> keys of <c>.editorconfig</c>; the rule runs only where
/// <c>sebreiro_structure_rules</c> is true and skips generated code. A type is reported once, on the identifier of its
/// first hand-written part.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SizeLimitAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic ID of the rule.</summary>
    public const string DiagnosticId = "SCR0013";

    /// <summary>The descriptor of the rule.</summary>
    public static readonly DiagnosticDescriptor Rule = new(
            id: DiagnosticId,
            title: "Files and types stay within the size limits",
            messageFormat: "{0} has {1} {2}; the limit is {3}",
            category: "Sebreiro.CodeRules",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(analysisMode: GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(action: AnalyzeTree);
        context.RegisterSyntaxNodeAction(
                action: AnalyzeType,
                SyntaxKind.ClassDeclaration,
                SyntaxKind.StructDeclaration,
                SyntaxKind.InterfaceDeclaration,
                SyntaxKind.EnumDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.RecordStructDeclaration,
                SyntaxKind.DelegateDeclaration);
    }

    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        AnalyzerConfigOptionsProvider provider = context.Options.AnalyzerConfigOptionsProvider;
        AnalyzerConfigOptions options = provider.GetOptions(tree: context.Tree);
        if (!StructureOptions.IsEnabled(options: options)
                || !StructureOptions.IsHandWritten(tree: context.Tree, provider: provider))
        {
            return;
        }

        int limit = StructureOptions.Limit(
                options: options,
                key: StructureOptions.MaxFileLinesKey,
                fallback: StructureOptions.DefaultMaxFileLines);
        int lines = CountNewlines(text: context.Tree.GetText(cancellationToken: context.CancellationToken));
        if (lines > limit)
        {
            string path = context.Tree.FilePath;
            string file = path.Substring(startIndex: path.LastIndexOfAny(anyOf: ['/', '\\']) + 1);
            SyntaxToken first = context.Tree.GetRoot(cancellationToken: context.CancellationToken)
                    .GetFirstToken(includeZeroWidth: true);
            context.ReportDiagnostic(diagnostic: Diagnostic.Create(
                    descriptor: Rule,
                    location: first.GetLocation(),
                    "File '" + file + "'",
                    lines,
                    "lines",
                    limit));
        }
    }

    private static int CountNewlines(SourceText text)
    {
        int count = 0;
        foreach (char character in text.ToString())
        {
            if (character == '\n')
            {
                count++;
            }
        }

        return count;
    }

    private static void AnalyzeType(SyntaxNodeAnalysisContext context)
    {
        AnalyzerConfigOptionsProvider provider = context.Options.AnalyzerConfigOptionsProvider;
        AnalyzerConfigOptions options = provider.GetOptions(tree: context.Node.SyntaxTree);
        if (!StructureOptions.IsEnabled(options: options)
                || context.SemanticModel.GetDeclaredSymbol(
                        declaration: context.Node,
                        cancellationToken: context.CancellationToken) is not INamedTypeSymbol symbol)
        {
            return;
        }

        SyntaxReference[] parts = HandWrittenParts(symbol: symbol, provider: provider);
        if (parts.Length == 0 || parts[0].SyntaxTree != context.Node.SyntaxTree
                || parts[0].Span != context.Node.Span)
        {
            return;
        }

        SyntaxToken identifier = IdentifierOf(node: context.Node);
        string name = "Type '" + symbol.Name + "'";
        Check(context: context, identifier: identifier, name: name, count: TypeCounts.Lines(references: parts),
                unit: "lines", limit: StructureOptions.Limit(options: options,
                        key: StructureOptions.MaxTypeLinesKey, fallback: StructureOptions.DefaultMaxTypeLines));
        if (symbol.TypeKind is not (TypeKind.Class or TypeKind.Struct))
        {
            return;
        }

        Func<SyntaxTree, bool> handWritten = tree => StructureOptions.IsHandWritten(tree: tree, provider: provider);
        Check(context: context, identifier: identifier, name: name,
                count: TypeCounts.Methods(symbol: symbol, handWritten: handWritten), unit: "methods",
                limit: StructureOptions.Limit(options: options, key: StructureOptions.MaxTypeMethodsKey,
                        fallback: StructureOptions.DefaultMaxTypeMethods));
        Check(context: context, identifier: identifier, name: name,
                count: TypeCounts.Fields(symbol: symbol, handWritten: handWritten), unit: "fields",
                limit: StructureOptions.Limit(options: options, key: StructureOptions.MaxTypeFieldsKey,
                        fallback: StructureOptions.DefaultMaxTypeFields));
    }

    private static SyntaxReference[] HandWrittenParts(INamedTypeSymbol symbol, AnalyzerConfigOptionsProvider provider)
    {
        return
        [
            .. symbol.DeclaringSyntaxReferences
                    .Where(predicate: reference => StructureOptions.IsHandWritten(
                            tree: reference.SyntaxTree,
                            provider: provider))
                    .OrderBy(keySelector: reference => reference.SyntaxTree.FilePath, comparer: StringComparer.Ordinal)
                    .ThenBy(keySelector: reference => reference.Span.Start),
        ];
    }

    private static void Check(
            SyntaxNodeAnalysisContext context,
            SyntaxToken identifier,
            string name,
            int count,
            string unit,
            int limit)
    {
        if (count > limit)
        {
            context.ReportDiagnostic(diagnostic: Diagnostic.Create(
                    descriptor: Rule,
                    location: identifier.GetLocation(),
                    name,
                    count,
                    unit,
                    limit));
        }
    }

    private static SyntaxToken IdentifierOf(SyntaxNode node)
    {
        return node is DelegateDeclarationSyntax declaration
                ? declaration.Identifier
                : ((BaseTypeDeclarationSyntax)node).Identifier;
    }
}
