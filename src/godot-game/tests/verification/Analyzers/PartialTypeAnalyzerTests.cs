using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KingdomZombies.Verification.Tests.Verification;
using Xunit;

namespace KingdomZombies.Verification.Tests.Analyzers;

/// <summary>
/// In-memory proofs of SCR0014: <c>partial</c> is allowed on a type that derives from <c>Godot.GodotObject</c> and on
/// a type that contains, at any depth, a nested type that does; every other <c>partial</c> keyword is reported. The
/// rule runs only where <c>sebreiro_structure_rules</c> is true and skips generated code.
/// </summary>
[Trait("Tier", "1")]
public sealed class PartialTypeAnalyzerTests
{
    /// <summary>Every kind of type with no Godot ancestor is reported on its <c>partial</c> keyword.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_PartialTypesWithoutGodotAncestor_Report()
    {
        return VerifyAsync(source: PlainKinds);
    }

    /// <summary>The same types are reported when the Godot stub is part of the compilation.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_PartialTypesWithGodotStubPresent_StillReport()
    {
        return VerifyAsync(source: PlainKinds, otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>The message names the type and says what is missing.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_Message_NamesTheType()
    {
        return VerifyAsync(
                source: "{|SCR0014:partial|} class Lone\n{\n}\n",
                message: "Type 'Lone' is partial but neither derives from GodotObject nor contains a type that does");
    }

    /// <summary>A type deriving from the Godot object type, directly or indirectly, may be partial.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_GodotDerivedTypes_AreAllowed()
    {
        return VerifyAsync(
                source: """
                        using Godot;

                        public partial class Direct : Node
                        {
                        }

                        public partial class Indirect : Direct
                        {
                        }

                        public partial class Root : GodotObject
                        {
                        }
                        """,
                otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>
    /// A container of a Godot type may be partial at depth one and at depth three; a sibling with no Godot type
    /// below it stays reported.
    /// </summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_ContainersOfGodotTypes_AreAllowed()
    {
        return VerifyAsync(
                source: """
                        using Godot;

                        public partial class Holder
                        {
                            private partial class View : Node
                            {
                            }
                        }

                        public partial class Outer
                        {
                            public partial class Mid
                            {
                                public partial class Deep
                                {
                                    private class Leaf : Node
                                    {
                                    }
                                }
                            }
                        }

                        internal {|SCR0014:partial|} class Plain
                        {
                        }

                        public {|SCR0014:partial|} class Sibling
                        {
                            public {|SCR0014:partial|} class Inner
                            {
                            }
                        }
                        """,
                otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>A type without the <c>partial</c> modifier is never reported.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_NonPartialTypes_AreSilent()
    {
        return VerifyAsync(source: """
                public class A
                {
                    public class B
                    {
                    }
                }

                public struct S
                {
                }

                public interface I
                {
                }

                public record R
                {
                }

                public record struct RS
                {
                }
                """);
    }

    /// <summary>Two non-Godot parts in two files are reported once each, on their own keyword.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_TwoPartsInTwoFiles_ReportEachKeyword()
    {
        return VerifyAsync(
                source: "public {|SCR0014:partial|} class Split\n{\n}\n",
                otherFiles:
                [
                    new AnalyzerVerifier.SubjectFile(
                            path: "SubjectPart2.cs",
                            text: "public {|SCR0014:partial|} class Split\n{\n    public void M()\n    {\n    }\n}\n"),
                ]);
    }

    /// <summary>Without the gate key, with the key false and in generated code nothing is reported.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Analyze_GateOffOrGenerated_ReportsNothing()
    {
        const string Source = "public partial class Lone\n{\n}\n";
        await InheritedAnalyzerVerifier.VerifyStructureAsync(analyzerType: "PartialTypeAnalyzer", source: Source);
        await InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "PartialTypeAnalyzer",
                source: Source,
                options: new Dictionary<string, string>(comparer: StringComparer.Ordinal)
                {
                    ["sebreiro_structure_rules"] = "false",
                });
        await InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "PartialTypeAnalyzer",
                source: Source,
                options: StructureRuleFixtures.Enabled,
                generated: true);
    }

    private const string PlainKinds = """
            public {|SCR0014:partial|} class A
            {
            }

            public {|SCR0014:partial|} struct B
            {
            }

            public {|SCR0014:partial|} interface C
            {
            }

            public {|SCR0014:partial|} record D
            {
            }

            public {|SCR0014:partial|} record struct E
            {
            }
            """;

    private static Task VerifyAsync(
            string source,
            IReadOnlyList<AnalyzerVerifier.SubjectFile>? otherFiles = null,
            string? message = null)
    {
        return InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "PartialTypeAnalyzer",
                source: source,
                options: StructureRuleFixtures.Enabled,
                otherFiles: otherFiles,
                message: message);
    }
}
