using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace QuickStructure;

/// <summary>Names and identity keys of symbols that stay stable across compilations.</summary>
internal static class SymbolNames
{
    /// <summary>Namespace, top-level name, then `+Nested` per level; generic types carry their arity.</summary>
    public static string Display(INamedTypeSymbol type)
    {
        string space = Namespace(type: type);
        string chain = string.Join("+", Containers(type: type, includeSelf: true).ConvertAll(Simple));
        return space.Length == 0 ? chain : space + "." + chain;
    }

    /// <summary>The type chain from its top-level type down, joined with dots (no namespace).</summary>
    public static string Chain(INamedTypeSymbol type)
    {
        return string.Join(".", Containers(type: type, includeSelf: true).ConvertAll(item => item.Name));
    }

    /// <summary>The containing namespace, empty for the global namespace.</summary>
    public static string Namespace(INamedTypeSymbol type)
    {
        INamespaceSymbol? space = type.ContainingNamespace;
        return space is null || space.IsGlobalNamespace ? "" : space.ToDisplayString();
    }

    /// <summary>The containing types from the top-level type down, optionally with the type itself last.</summary>
    public static List<INamedTypeSymbol> Containers(INamedTypeSymbol type, bool includeSelf)
    {
        List<INamedTypeSymbol> chain = [];
        for (INamedTypeSymbol? current = includeSelf ? type : type.ContainingType; current is not null;
                current = current.ContainingType)
        {
            chain.Insert(0, current);
        }

        return chain;
    }

    /// <summary>The C# keyword text of an accessibility.</summary>
    public static string Keyword(Accessibility accessibility)
    {
        return accessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Internal => "internal",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            Accessibility.Private => "private",
            _ => "none",
        };
    }

    /// <summary>An identity key that compares equal for the same declared symbol seen from any compilation.</summary>
    public static string Key(ISymbol symbol)
    {
        ISymbol definition = symbol.OriginalDefinition;
        string id = definition.GetDocumentationCommentId() ?? definition.ToDisplayString();
        string assembly = definition.DeclaringSyntaxReferences.Length > 0 ? "" : definition.ContainingAssembly?.Name ?? "";
        return assembly + "|" + id;
    }

    private static string Simple(INamedTypeSymbol type)
    {
        return type.Arity == 0 ? type.Name : type.Name + "`" + type.Arity;
    }
}
