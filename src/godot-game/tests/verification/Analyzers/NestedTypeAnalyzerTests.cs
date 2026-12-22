using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KingdomZombies.Verification.Tests.Verification;
using Xunit;

namespace KingdomZombies.Verification.Tests.Analyzers;

/// <summary>
/// In-memory proofs of SCR0015: a nested type is private, except a Godot signal delegate (a delegate that carries
/// <c>Godot.SignalAttribute</c> and sits directly in a type deriving from <c>Godot.GodotObject</c>). The rule runs
/// only where <c>sebreiro_structure_rules</c> is true and skips generated code.
/// </summary>
[Trait("Tier", "1")]
public sealed class NestedTypeAnalyzerTests
{
    /// <summary>Every accessibility but private is reported, with the type and its accessibility named.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_EveryAccessibility_ReportsAllButPrivate()
    {
        return VerifyAsync(
                source: """
                        public class Box
                        {
                            internal class {|SCR0015:A|}
                            {
                            }

                            public enum {|SCR0015:B|}
                            {
                                X,
                            }

                            protected internal class {|SCR0015:C|}
                            {
                            }

                            protected class {|SCR0015:H|}
                            {
                            }

                            private protected class {|SCR0015:I|}
                            {
                            }

                            private class D
                            {
                            }

                            class E
                            {
                            }

                            private delegate void F();

                            public delegate void {|SCR0015:G|}();
                        }
                        """,
                message: "Nested type 'A' is internal; a nested type must be private");
    }

    /// <summary>The message names the accessibility keyword of each non-private accessibility.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Analyze_ProtectedAccessibilities_NameTheKeyword()
    {
        const string Source = """
                public class Box
                {
                    protected internal class {|SCR0015:C|}
                    {
                    }

                    protected class {|SCR0015:H|}
                    {
                    }

                    private protected class {|SCR0015:I|}
                    {
                    }
                }
                """;
        await VerifyAsync(source: Source, message: "Nested type 'C' is protected internal; a nested type must be "
                + "private");
        await VerifyAsync(source: Source, message: "Nested type 'H' is protected; a nested type must be private");
        await VerifyAsync(source: Source, message: "Nested type 'I' is private protected; a nested type must be "
                + "private");
    }

    /// <summary>Every kind of nested type is reported when it is not private.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_EveryKind_Reports()
    {
        return VerifyAsync(source: """
                public class Box
                {
                    internal struct {|SCR0015:S|}
                    {
                    }

                    internal record {|SCR0015:R|}
                    {
                    }

                    internal record struct {|SCR0015:RS|}
                    {
                    }

                    internal interface {|SCR0015:I|}
                    {
                    }

                    internal enum {|SCR0015:E|}
                    {
                        X,
                    }

                    internal delegate void {|SCR0015:D|}();

                    private struct PrivateStruct
                    {
                    }
                }
                """);
    }

    /// <summary>A struct and an interface report their nested types; an interface member type is public.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_StructAndInterfaceContainers_Report()
    {
        return VerifyAsync(source: """
                public struct Holder
                {
                    internal class {|SCR0015:A|}
                    {
                    }

                    private class B
                    {
                    }
                }

                public interface IHolder
                {
                    class {|SCR0015:C|}
                    {
                    }

                    private class D
                    {
                    }
                }
                """);
    }

    /// <summary>Depth does not matter: a public type in a private type is reported, a private one is not.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_DeepAndTopLevelTypes_ReportOnlyNonPrivateNested()
    {
        return VerifyAsync(source: """
                public class Top
                {
                    private class Mid
                    {
                        public class {|SCR0015:Deep|}
                        {
                        }

                        private class Hidden
                        {
                        }
                    }
                }

                internal class Alone
                {
                }
                """);
    }

    /// <summary>A signal delegate in a Godot class is allowed under every spelling and accessibility.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_SignalDelegateInGodotClass_IsAllowed()
    {
        return VerifyAsync(
                source: """
                        using Godot;

                        public class Beacon : Node
                        {
                            [Signal]
                            public delegate void PulseEventHandler(int value);

                            [SignalAttribute]
                            public delegate void SecondEventHandler();

                            [Godot.Signal]
                            public delegate void ThirdEventHandler();

                            [Signal]
                            internal delegate void FourthEventHandler();
                        }

                        public class Deep : Beacon
                        {
                            [Signal]
                            public delegate void FifthEventHandler();
                        }
                        """,
                otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>A signal delegate is reported in a class that does not derive from the Godot object type.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_SignalDelegateInPlainClass_Reports()
    {
        return VerifyAsync(
                source: """
                        using Godot;

                        public class Plain
                        {
                            [Signal]
                            public delegate void {|SCR0015:PulseEventHandler|}(int value);
                        }
                        """,
                otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>A container that only holds a Godot class does not allow a signal delegate of its own.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_SignalDelegateInContainerOfGodotClass_Reports()
    {
        return VerifyAsync(
                source: """
                        using Godot;

                        public class Container
                        {
                            private class Inner : Node
                            {
                            }

                            [Signal]
                            public delegate void {|SCR0015:PulseEventHandler|}();
                        }
                        """,
                otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>
    /// A public delegate without the attribute, a lookalike attribute of another namespace and a signal-marked class
    /// are reported even in a Godot class.
    /// </summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_NonSignalShapesInGodotClass_Report()
    {
        return VerifyAsync(
                source: """
                        using Godot;

                        namespace Other
                        {
                            public sealed class SignalAttribute : System.Attribute
                            {
                            }
                        }

                        public class Beacon : Node
                        {
                            public delegate void {|SCR0015:Plain|}();

                            [Other.Signal]
                            public delegate void {|SCR0015:Lookalike|}();

                            [Signal]
                            public class {|SCR0015:Fake|}
                            {
                            }
                        }
                        """,
                otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>Without the gate key, with the key false and in generated code nothing is reported.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Analyze_GateOffOrGenerated_ReportsNothing()
    {
        const string Source = """
                public class Box
                {
                    public class Open
                    {
                    }
                }
                """;
        await InheritedAnalyzerVerifier.VerifyStructureAsync(analyzerType: "NestedTypeAnalyzer", source: Source);
        await InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "NestedTypeAnalyzer",
                source: Source,
                options: new Dictionary<string, string>(comparer: StringComparer.Ordinal)
                {
                    ["sebreiro_structure_rules"] = "false",
                });
        await VerifyAsync(source: Source.Replace(oldValue: "Open", newValue: "{|SCR0015:Open|}"));
        await InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "NestedTypeAnalyzer",
                source: Source,
                options: StructureRuleFixtures.Enabled,
                generated: true);
    }

    private static Task VerifyAsync(
            string source,
            IReadOnlyList<AnalyzerVerifier.SubjectFile>? otherFiles = null,
            string? message = null)
    {
        return InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "NestedTypeAnalyzer",
                source: source,
                options: StructureRuleFixtures.Enabled,
                otherFiles: otherFiles,
                message: message);
    }
}
