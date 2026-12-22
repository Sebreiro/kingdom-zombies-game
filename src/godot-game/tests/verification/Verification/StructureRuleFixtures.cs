using System;
using System.Collections.Generic;

namespace KingdomZombies.Verification.Tests.Verification;
/// <summary>Shared inputs of the structure-rule analyzer tests: the gate options and a Godot type stub.</summary>
internal static class StructureRuleFixtures
{
    /// <summary>Gets the options that switch the structure rules on and nothing else.</summary>
    internal static IReadOnlyDictionary<string, string> Enabled { get; } = new Dictionary<string, string>(
            comparer: StringComparer.Ordinal)
    {
        ["sebreiro_structure_rules"] = "true",
    };

    /// <summary>Gets a source file that declares the Godot base type, a node type and the signal attribute.</summary>
    internal static AnalyzerVerifier.SubjectFile GodotStub { get; } = new(
            path: "GodotStub.cs",
            text: """
                    namespace Godot
                    {
                        public class GodotObject
                        {
                        }

                        public class Node : GodotObject
                        {
                        }

                        [System.AttributeUsage(System.AttributeTargets.All)]
                        public sealed class SignalAttribute : System.Attribute
                        {
                        }
                    }
                    """);

    /// <summary>Gets the enabling options plus more keys; a repeated key takes the later value.</summary>
    /// <param name="more">The extra key and value pairs.</param>
    /// <returns>The combined options.</returns>
    internal static IReadOnlyDictionary<string, string> With(params (string Key, string Value)[] more)
    {
        var result = new Dictionary<string, string>(collection: Enabled, comparer: StringComparer.Ordinal);
        foreach ((string key, string value) in more)
        {
            result[key: key] = value;
        }

        return result;
    }
}
