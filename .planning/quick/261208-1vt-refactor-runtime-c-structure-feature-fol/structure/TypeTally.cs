using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace QuickStructure;

/// <summary>Accumulates the hand-written parts of one type.</summary>
internal sealed class TypeTally
{
    private readonly HashSet<string> _methods = new(StringComparer.Ordinal);
    private readonly List<string> _parts = [];
    private int _lines;
    private int _fields;
    private int _anonymousMethods;
    private bool _partial;
    private string _kind = "";

    public TypeTally(INamedTypeSymbol symbol)
    {
        Symbol = symbol;
    }

    public INamedTypeSymbol Symbol { get; }

    public bool CountsMethods => Symbol.TypeKind is not (TypeKind.Interface or TypeKind.Enum or TypeKind.Delegate);

    public bool CountsFields => Symbol.TypeKind is not (TypeKind.Enum or TypeKind.Interface or TypeKind.Delegate);

    public void Add(MemberDeclarationSyntax node, SemanticModel model, string path)
    {
        _parts.Add(path);
        FileLinePositionSpan span = node.SyntaxTree.GetLineSpan(node.Span);
        _lines += span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
        _kind = KindOf(node: node);
        if (node is BaseTypeDeclarationSyntax declaration
                && declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword)))
        {
            _partial = true;
        }

        if (node is not TypeDeclarationSyntax type)
        {
            return;
        }

        foreach (MemberDeclarationSyntax member in type.Members)
        {
            switch (member)
            {
                case MethodDeclarationSyntax method:
                    AddMethod(symbol: model.GetDeclaredSymbol(method) is IMethodSymbol declared
                            ? declared.PartialDefinitionPart ?? declared
                            : null);
                    break;
                case ConstructorDeclarationSyntax or OperatorDeclarationSyntax
                        or ConversionOperatorDeclarationSyntax or DestructorDeclarationSyntax:
                    AddMethod(symbol: model.GetDeclaredSymbol(member) as IMethodSymbol);
                    break;
                case FieldDeclarationSyntax field:
                    _fields += CountedDeclarators(field: field);
                    break;
            }
        }
    }

    public MeasuredType ToMeasured()
    {
        return new MeasuredType
        {
            Type = SymbolNames.Display(type: Symbol),
            Kind = _kind,
            Accessibility = SymbolNames.Keyword(accessibility: Symbol.DeclaredAccessibility),
            Partial = _partial,
            Nested = Symbol.ContainingType is not null,
            Lines = _lines,
            Methods = CountsMethods ? _methods.Count + _anonymousMethods : 0,
            Fields = CountsFields ? _fields : 0,
            Parts = [.. _parts.Order(StringComparer.Ordinal)],
        };
    }

    private static int CountedDeclarators(FieldDeclarationSyntax field)
    {
        bool constant = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword));
        bool staticReadonly = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword))
                && field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword));
        return constant || staticReadonly ? 0 : field.Declaration.Variables.Count;
    }

    private static string KindOf(MemberDeclarationSyntax node)
    {
        return node switch
        {
            RecordDeclarationSyntax record => record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword)
                    ? "record struct"
                    : "record",
            ClassDeclarationSyntax => "class",
            StructDeclarationSyntax => "struct",
            InterfaceDeclarationSyntax => "interface",
            EnumDeclarationSyntax => "enum",
            DelegateDeclarationSyntax => "delegate",
            _ => "type",
        };
    }

    private void AddMethod(IMethodSymbol? symbol)
    {
        if (symbol is null)
        {
            _anonymousMethods++;
            return;
        }

        _methods.Add(SymbolNames.Key(symbol: symbol) + "|" + symbol.ToDisplayString());
    }
}
