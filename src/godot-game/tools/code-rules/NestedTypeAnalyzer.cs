using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Sebreiro.CodeRules.Analyzers;

/// <summary>
/// SCR0015: a nested type is private. The one exception is a nested delegate that carries <c>Godot.SignalAttribute</c>
/// and sits directly in a type deriving from <c>Godot.GodotObject</c>, because Godot's generator writes a public
/// event of the delegate's type next to it and a private delegate would not compile. The rule runs only where
/// <c>sebreiro_structure_rules</c> is true and skips generated code.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NestedTypeAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic ID of the rule.</summary>
    public const string DiagnosticId = "SCR0015";

    /// <summary>The descriptor of the rule.</summary>
    public static readonly DiagnosticDescriptor Rule = new(
            id: DiagnosticId,
            title: "Nested types are private",
            messageFormat: "Nested type '{0}' is {1}; a nested type must be private",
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
                SyntaxKind.EnumDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.RecordStructDeclaration,
                SyntaxKind.DelegateDeclaration);
    }

    private static void AnalyzeNode(SyntaxNodeAnalysisContext context)
    {
        if (context.Node.Parent is not TypeDeclarationSyntax)
        {
            return;
        }

        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(
                tree: context.Node.SyntaxTree);
        if (!StructureOptions.IsEnabled(options: options))
        {
            return;
        }

        ISymbol? declared = context.SemanticModel.GetDeclaredSymbol(
                declaration: context.Node,
                cancellationToken: context.CancellationToken);
        if (declared is not INamedTypeSymbol symbol || symbol.DeclaredAccessibility == Accessibility.Private
                || GodotTypes.IsSignalDelegate(type: symbol))
        {
            return;
        }

        context.ReportDiagnostic(diagnostic: Diagnostic.Create(
                descriptor: Rule,
                location: IdentifierOf(node: context.Node).GetLocation(),
                symbol.Name,
                Keyword(accessibility: symbol.DeclaredAccessibility)));
    }

    private static SyntaxToken IdentifierOf(SyntaxNode node)
    {
        return node is DelegateDeclarationSyntax declaration
                ? declaration.Identifier
                : ((BaseTypeDeclarationSyntax)node).Identifier;
    }

    private static string Keyword(Accessibility accessibility)
    {
        return accessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Internal => "internal",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            _ => "private",
        };
    }
}
