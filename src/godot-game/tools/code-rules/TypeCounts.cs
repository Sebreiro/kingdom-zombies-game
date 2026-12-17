using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sebreiro.CodeRules.Analyzers;

/// <summary>
/// The counts of SCR0013 for one type: lines, methods and fields over the hand-written declarations of its symbol. The
/// definitions are the master plan's and those of the structure tool: a line count runs from the first token of the
/// declaration (attributes in, documentation comment out) to its closing brace; methods are method, constructor,
/// operator, conversion operator and finalizer declarations; fields are the declarators except <c>const</c> and
/// <c>static readonly</c> ones. The methods use symbols and syntax references only, never a semantic model.
/// </summary>
internal static class TypeCounts
{
    /// <summary>Sums the lines of declarations, each from its first token to its last token inclusive.</summary>
    /// <param name="references">The declaring syntax references, one per hand-written part.</param>
    /// <returns>The summed line count.</returns>
    internal static int Lines(IEnumerable<SyntaxReference> references)
    {
        int total = 0;
        foreach (SyntaxReference reference in references)
        {
            FileLinePositionSpan span = reference.SyntaxTree.GetLineSpan(span: reference.Span);
            total += span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
        }

        return total;
    }

    /// <summary>Counts the methods a type declares, a partial method once.</summary>
    /// <param name="symbol">The type.</param>
    /// <param name="handWritten">Tells whether a syntax tree is hand-written.</param>
    /// <returns>The number of method, constructor, operator, conversion and finalizer declarations.</returns>
    internal static int Methods(INamedTypeSymbol symbol, Func<SyntaxTree, bool> handWritten)
    {
        int count = 0;
        foreach (ISymbol member in symbol.GetMembers())
        {
            if (member is IMethodSymbol { IsImplicitlyDeclared: false } method && IsCountedKind(kind: method.MethodKind)
                    && HasHandWrittenDeclaration(method: method, handWritten: handWritten))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Counts the fields a type declares, each declarator once, without const and static readonly.</summary>
    /// <param name="symbol">The type.</param>
    /// <param name="handWritten">Tells whether a syntax tree is hand-written.</param>
    /// <returns>The number of counted field declarators.</returns>
    internal static int Fields(INamedTypeSymbol symbol, Func<SyntaxTree, bool> handWritten)
    {
        int count = 0;
        foreach (ISymbol member in symbol.GetMembers())
        {
            if (member is IFieldSymbol { IsImplicitlyDeclared: false, AssociatedSymbol: null, IsConst: false } field
                    && !(field.IsStatic && field.IsReadOnly)
                    && HasHandWrittenDeclarator(field: field, handWritten: handWritten))
            {
                count++;
            }
        }

        return count;
    }

    private static bool IsCountedKind(MethodKind kind)
    {
        return kind is MethodKind.Ordinary or MethodKind.Constructor or MethodKind.StaticConstructor
                or MethodKind.Destructor or MethodKind.UserDefinedOperator or MethodKind.Conversion
                or MethodKind.ExplicitInterfaceImplementation;
    }

    private static bool HasHandWrittenDeclaration(IMethodSymbol method, Func<SyntaxTree, bool> handWritten)
    {
        foreach (SyntaxReference reference in method.DeclaringSyntaxReferences)
        {
            if (IsMethodDeclaration(reference: reference, handWritten: handWritten))
            {
                return true;
            }
        }

        foreach (SyntaxReference reference in method.PartialImplementationPart?.DeclaringSyntaxReferences ?? [])
        {
            if (IsMethodDeclaration(reference: reference, handWritten: handWritten))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMethodDeclaration(SyntaxReference reference, Func<SyntaxTree, bool> handWritten)
    {
        SyntaxNode node = reference.GetSyntax();
        return node is MethodDeclarationSyntax or ConstructorDeclarationSyntax or OperatorDeclarationSyntax
                or ConversionOperatorDeclarationSyntax or DestructorDeclarationSyntax
                && node.Parent is TypeDeclarationSyntax
                && handWritten(arg: reference.SyntaxTree);
    }

    private static bool HasHandWrittenDeclarator(IFieldSymbol field, Func<SyntaxTree, bool> handWritten)
    {
        foreach (SyntaxReference reference in field.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax declaration }
                    && declaration.Parent is TypeDeclarationSyntax && handWritten(arg: reference.SyntaxTree))
            {
                return true;
            }
        }

        return false;
    }
}
