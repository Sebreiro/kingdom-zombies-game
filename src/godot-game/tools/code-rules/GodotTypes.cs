using System;
using Microsoft.CodeAnalysis;

namespace Sebreiro.CodeRules.Analyzers;

/// <summary>Symbol tests for the Godot types that the structure rules treat specially.</summary>
internal static class GodotTypes
{
    /// <summary>Gets whether a type has <c>Godot.GodotObject</c> among its base types.</summary>
    /// <param name="type">The type to test; the type itself does not count.</param>
    /// <returns>True when a base type is <c>Godot.GodotObject</c>.</returns>
    internal static bool DerivesFromGodotObject(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (IsGodotType(type: current, name: "GodotObject"))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets whether a type is a delegate that carries <c>Godot.SignalAttribute</c> and sits directly in a type that
    /// derives from <c>Godot.GodotObject</c>; Godot's generator needs such a delegate to be accessible.
    /// </summary>
    /// <param name="type">The type to test.</param>
    /// <returns>True for a Godot signal delegate.</returns>
    internal static bool IsSignalDelegate(INamedTypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Delegate || type.ContainingType is not { } container
                || !DerivesFromGodotObject(type: container))
        {
            return false;
        }

        foreach (AttributeData attribute in type.GetAttributes())
        {
            if (IsGodotType(type: attribute.AttributeClass, name: "SignalAttribute"))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets whether a type may be partial: it derives from <c>Godot.GodotObject</c> (the Godot generator completes
    /// it) or it contains, at any depth, a nested type that does (the generator needs the container partial too).
    /// </summary>
    /// <param name="type">The type to test.</param>
    /// <returns>True when <c>partial</c> is allowed on the type.</returns>
    internal static bool PartialAllowed(INamedTypeSymbol type)
    {
        if (DerivesFromGodotObject(type: type))
        {
            return true;
        }

        foreach (INamedTypeSymbol nested in type.GetTypeMembers())
        {
            if (PartialAllowed(type: nested))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsGodotType(INamedTypeSymbol? type, string name)
    {
        INamespaceSymbol? space = type?.ContainingNamespace;
        return type is not null
                && string.Equals(a: type.Name, b: name, comparisonType: StringComparison.Ordinal)
                && space is not null
                && string.Equals(a: space.Name, b: "Godot", comparisonType: StringComparison.Ordinal)
                && space.ContainingNamespace.IsGlobalNamespace;
    }
}
