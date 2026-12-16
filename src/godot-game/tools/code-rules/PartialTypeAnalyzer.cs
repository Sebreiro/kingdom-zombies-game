using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Sebreiro.CodeRules.Analyzers;

/// <summary>
/// SCR0014: only Godot types are partial. A type may carry <c>partial</c> when it derives from
/// <c>Godot.GodotObject</c> (the Godot source generator completes it, GD0001) or when it contains, at any depth, a
/// nested type that does (the generator needs the container partial, GD0002). Every other <c>partial</c> keyword is
/// reported. The rule runs only where <c>sebreiro_structure_rules</c> is true and skips generated code.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PartialTypeAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic ID of the rule.</summary>
    public const string DiagnosticId = "SCR0014";

    /// <summary>The descriptor of the rule.</summary>
    public static readonly DiagnosticDescriptor Rule = new(
            id: DiagnosticId,
            title: "Only Godot types are partial",
            messageFormat: "Type '{0}' is partial but neither derives from GodotObject nor contains a type that does",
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
        context.RegisterSyntaxNodeAction(
                action: AnalyzeNode,
                SyntaxKind.ClassDeclaration,
                SyntaxKind.StructDeclaration,
                SyntaxKind.InterfaceDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.RecordStructDeclaration);
    }

    private static void AnalyzeNode(SyntaxNodeAnalysisContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        int index = declaration.Modifiers.IndexOf(kind: SyntaxKind.PartialKeyword);
        if (index < 0)
        {
            return;
        }

        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(
                tree: context.Node.SyntaxTree);
        if (!StructureOptions.IsEnabled(options: options)
                || context.SemanticModel.GetDeclaredSymbol(
                        declaration: declaration,
                        cancellationToken: context.CancellationToken) is not INamedTypeSymbol symbol
                || GodotTypes.PartialAllowed(type: symbol))
        {
            return;
        }

        context.ReportDiagnostic(diagnostic: Diagnostic.Create(
                descriptor: Rule,
                location: declaration.Modifiers[index].GetLocation(),
                symbol.Name));
    }
}
