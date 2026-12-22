using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using KingdomZombies.Verification.Tests.Verification;
using Xunit;

namespace KingdomZombies.Verification.Tests.Analyzers;

/// <summary>
/// In-memory proofs of SCR0013: a file of 500 newlines passes and 501 fails; a type of 500 lines, 20 methods and 15
/// fields passes and one more fails; the counting follows the master plan's definition (the same shapes as the
/// structure tool's self-check); a Godot type of several hand-written parts is summed; generated code is not counted;
/// thresholds come from analyzer options; the rule is silent without the gate key.
/// </summary>
[Trait("Tier", "1")]
public sealed class SizeLimitAnalyzerTests
{
    /// <summary>A file of exactly 500 newlines passes, also with CRLF line ends.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task File_500Newlines_Passes()
    {
        await VerifyAsync(source: FileOfNewlines(newlines: 500));
        await VerifyAsync(source: FileOfNewlines(newlines: 500).Replace(oldValue: "\n", newValue: "\r\n",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>A file of 501 newlines fails on its first token, also with CRLF line ends.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task File_501Newlines_FailsOnFirstToken()
    {
        string source = FileOfNewlines(newlines: 501).Replace(oldValue: "public static", newValue:
                "{|SCR0013:public|} static", comparisonType: StringComparison.Ordinal);
        await VerifyAsync(source: source, message: "File 'Subject.cs' has 501 lines; the limit is 500");
        await VerifyAsync(source: source.Replace(oldValue: "\n", newValue: "\r\n",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>A text of 501 lines without a final newline has 500 newlines and passes.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task File_501LinesWithoutFinalNewline_Passes()
    {
        return VerifyAsync(source: FileOfNewlines(newlines: 500) + "// end");
    }

    /// <summary>A type of exactly 500 lines passes; the documentation comment above it is not counted.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Type_500Lines_Passes()
    {
        return VerifyAsync(source: BigType(typeLines: 500), options: _largeFiles);
    }

    /// <summary>A type of 501 lines fails on its identifier; the attribute line and nested types count.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Type_501Lines_FailsOnIdentifier()
    {
        return VerifyAsync(
                source: BigType(typeLines: 501).Replace(oldValue: "class Big", newValue: "class {|SCR0013:Big|}",
                        comparisonType: StringComparison.Ordinal),
                options: _largeFiles,
                message: "Type 'Big' has 501 lines; the limit is 500");
    }

    /// <summary>A nested type over the limit is reported itself and so is the type that contains it.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Type_NestedOver500Lines_ReportsNestedAndContainer()
    {
        return VerifyAsync(
                source: "public sealed class {|SCR0013:Outer|}\n{\n    private sealed class {|SCR0013:Inner|}\n"
                        + "    {\n" + Filler(count: 498, indent: 8) + "    }\n}\n",
                options: _largeFiles);
    }

    /// <summary>
    /// Twenty counted methods pass: a static constructor, a constructor, a finalizer, an operator, a conversion
    /// operator and an explicit interface implementation with a local function and a lambda count; accessors,
    /// events, the indexer and the two methods of a nested class do not.
    /// </summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Methods_20_Pass()
    {
        return VerifyAsync(source: Methods(regular: 14));
    }

    /// <summary>Twenty-one counted methods fail on the type identifier.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Methods_21_Fail()
    {
        return VerifyAsync(
                source: Methods(regular: 15).Replace(oldValue: "class Many", newValue: "class {|SCR0013:Many|}",
                        comparisonType: StringComparison.Ordinal),
                message: "Type 'Many' has 21 methods; the limit is 20");
    }

    /// <summary>Abstract and extern methods count like any other method.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Methods_AbstractAndExtern_Count()
    {
        await VerifyAsync(source: AbstractAndExtern(abstractMethods: 10, externMethods: 10));
        await VerifyAsync(source: AbstractAndExtern(abstractMethods: 11, externMethods: 10).Replace(
                oldValue: "class Mixed", newValue: "class {|SCR0013:Mixed|}",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// Fifteen counted fields pass: instance readonly, mutable static, volatile and each declarator of a multiple
    /// declaration count; <c>const</c>, <c>static readonly</c>, a field-like event and an auto-property do not.
    /// </summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Fields_15_Pass()
    {
        return VerifyAsync(source: Fields(extra: 9));
    }

    /// <summary>Sixteen counted fields fail on the type identifier.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Fields_16_Fail()
    {
        return VerifyAsync(
                source: Fields(extra: 10).Replace(oldValue: "class Store", newValue: "class {|SCR0013:Store|}",
                        comparisonType: StringComparison.Ordinal),
                message: "Type 'Store' has 16 fields; the limit is 15");
    }

    /// <summary>A struct and a record struct over the field limit fail; fifteen fields pass.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Fields_StructAndRecordStruct_AreChecked()
    {
        return VerifyAsync(source: "public struct Fifteen\n{\n" + FieldLines(count: 15)
                + "}\n\npublic struct {|SCR0013:Sixteen|}\n{\n" + FieldLines(count: 16)
                + "}\n\npublic record struct {|SCR0013:Recorded|}\n{\n" + FieldLines(count: 16) + "}\n");
    }

    /// <summary>An interface of 25 methods, an enum of 40 members and a delegate are checked for lines only.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task InterfaceEnumDelegate_ManyMembers_Pass()
    {
        var text = new StringBuilder(value: "public interface IWide\n{\n");
        for (int index = 0; index < 25; index++)
        {
            text.Append(value: "    void M").Append(value: index).Append(value: "();\n");
        }

        text.Append(value: "}\n\npublic enum Wide\n{\n");
        for (int index = 0; index < 40; index++)
        {
            text.Append(value: "    Member").Append(value: index).Append(value: ",\n");
        }

        text.Append(value: "}\n\npublic delegate void Handler();\n");
        return VerifyAsync(source: text.ToString());
    }

    /// <summary>A class of 25 auto-properties and nothing else is silent: properties are not counted.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Properties_25AutoProperties_Pass()
    {
        var text = new StringBuilder(value: "public class Audio\n{\n");
        for (int index = 0; index < 25; index++)
        {
            text.Append(value: "    public int P").Append(value: index).Append(value: " { get; set; }\n");
        }

        return VerifyAsync(source: text.Append(value: "}\n").ToString());
    }

    /// <summary>A record with one constructor counts one method; the members the compiler writes count none.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Methods_RecordWithOneConstructor_CountsOne()
    {
        return VerifyAsync(
                source: "public record Plain\n{\n    public Plain(int value)\n    {\n        Value = value;\n    }\n\n"
                        + "    public int Value { get; }\n}\n",
                options: StructureRuleFixtures.With(("sebreiro_max_type_methods", "1")));
    }

    /// <summary>A partial method declared in one part and implemented in another counts once.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Methods_PartialMethod_CountsOnce()
    {
        const string Pair = "public partial class P\n{\n    partial void Hook();\n}\n\npublic partial class P\n{\n"
                + "    partial void Hook()\n    {\n    }\n}\n";
        IReadOnlyDictionary<string, string> one = StructureRuleFixtures.With(("sebreiro_max_type_methods", "1"));
        await VerifyAsync(source: Pair, options: one);
        string second = "public partial class {|SCR0013:P|}\n{\n    partial void Hook();\n\n"
                + "    public void Other()\n    {\n    }";
        await VerifyAsync(
                source: Pair.Replace(oldValue: "public partial class P\n{\n    partial void Hook();",
                        newValue: second, comparisonType: StringComparison.Ordinal),
                options: one,
                message: "Type 'P' has 2 methods; the limit is 1");
    }

    /// <summary>Limits from the analyzer options override the defaults.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Limits_FromOptions_OverrideDefaults()
    {
        IReadOnlyDictionary<string, string> hundred = StructureRuleFixtures.With(("sebreiro_max_type_lines", "100"));
        await VerifyAsync(source: SmallType(typeLines: 100), options: hundred);
        await VerifyAsync(
                source: SmallType(typeLines: 101).Replace(oldValue: "class Small", newValue:
                        "class {|SCR0013:Small|}", comparisonType: StringComparison.Ordinal),
                options: hundred,
                message: "Type 'Small' has 101 lines; the limit is 100");
        await VerifyAsync(
                source: FileOfNewlines(newlines: 11).Replace(oldValue: "public static", newValue:
                        "{|SCR0013:public|} static", comparisonType: StringComparison.Ordinal),
                options: StructureRuleFixtures.With(("sebreiro_max_file_lines", "10")));
    }

    /// <summary>An invalid or zero limit falls back to the default of 500 lines.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Limits_InvalidValues_KeepDefault()
    {
        foreach (string invalid in new[] { "abc", "0", "-5", "" })
        {
            IReadOnlyDictionary<string, string> options = StructureRuleFixtures.With(
                    ("sebreiro_max_type_lines", invalid), ("sebreiro_max_file_lines", invalid));
            await VerifyAsync(source: FileOfNewlines(newlines: 500), options: options);
            await VerifyAsync(
                    source: FileOfNewlines(newlines: 501).Replace(oldValue: "public static", newValue:
                            "{|SCR0013:public|} static", comparisonType: StringComparison.Ordinal),
                    options: options);
        }
    }

    /// <summary>The hand-written parts of a Godot type are summed: 250 and 250 lines pass, 260 and 260 fail.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Parts_HandWrittenParts_AreSummed()
    {
        await VerifyAsync(source: Part(lines: 250), otherFiles: [StructureRuleFixtures.GodotStub, PartFile(
                path: "SubjectPart2.cs", lines: 250)], options: _largeFiles);
        await VerifyAsync(
                source: Part(lines: 260).Replace(oldValue: "class Wide", newValue: "class {|SCR0013:Wide|}",
                        comparisonType: StringComparison.Ordinal),
                otherFiles: [StructureRuleFixtures.GodotStub, PartFile(path: "SubjectPart2.cs", lines: 260)],
                options: _largeFiles,
                message: "Type 'Wide' has 520 lines; the limit is 500");
    }

    /// <summary>A part marked generated, named <c>.g.cs</c> or opening with a generated comment adds nothing.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Parts_GeneratedParts_AreNotCounted()
    {
        AnalyzerVerifier.SubjectFile second = PartFile(path: "SubjectPart2.cs", lines: 250);
        await VerifyAsync(
                source: Part(lines: 250),
                otherFiles: [StructureRuleFixtures.GodotStub, second, PartFile(path: "SubjectGenerated.cs",
                        lines: 260, generated: true)],
                options: _largeFiles);
        await VerifyAsync(
                source: Part(lines: 250),
                otherFiles: [StructureRuleFixtures.GodotStub, second, PartFile(path: "Subject.g.cs", lines: 260)],
                options: _largeFiles);
        await VerifyAsync(
                source: Part(lines: 250),
                otherFiles: [StructureRuleFixtures.GodotStub, second, new AnalyzerVerifier.SubjectFile(
                        path: "SubjectAuto.cs", text: "// <auto-generated/>\n" + Part(lines: 260))],
                options: _largeFiles);
    }

    /// <summary>Without the gate key, with the key false and in a generated tree nothing is reported.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Gate_OffOrGenerated_ReportsNothing()
    {
        string source = FileOfNewlines(newlines: 501);
        await InheritedAnalyzerVerifier.VerifyStructureAsync(analyzerType: "SizeLimitAnalyzer", source: source);
        await InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "SizeLimitAnalyzer",
                source: source,
                options: new Dictionary<string, string>(comparer: StringComparer.Ordinal)
                {
                    ["sebreiro_structure_rules"] = "false",
                });
        await InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "SizeLimitAnalyzer",
                source: source,
                options: StructureRuleFixtures.Enabled,
                generated: true);
    }

    private static readonly IReadOnlyDictionary<string, string> _largeFiles = StructureRuleFixtures.With(
            ("sebreiro_max_file_lines", "5000"));

    private static string Filler(int count, int indent)
    {
        var text = new StringBuilder();
        for (int index = 0; index < count; index++)
        {
            text.Append(value: ' ', repeatCount: indent).Append(value: "// filler\n");
        }

        return text.ToString();
    }

    private static string FileOfNewlines(int newlines)
    {
        return Filler(count: newlines - 3, indent: 0) + "public static class A\n{\n}\n";
    }

    private static string SmallType(int typeLines)
    {
        return "public class Small\n{\n" + Filler(count: typeLines - 3, indent: 4) + "}\n";
    }

    private static string BigType(int typeLines)
    {
        var text = new StringBuilder();
        for (int index = 0; index < 12; index++)
        {
            text.Append(value: index == 0 ? "/// <summary>\n" : index == 11 ? "/// </summary>\n"
                    : "/// documentation\n");
        }

        text.Append(value: "[System.Serializable]\npublic sealed class Big\n{\n");
        text.Append(value: "    private sealed class Inner\n    {\n").Append(value: Filler(count: 200, indent: 8));
        text.Append(value: "    }\n");
        text.Append(value: Filler(count: typeLines - (3 + 203 + 1), indent: 4)).Append(value: "}\n");
        return text.ToString();
    }

    private static string Part(int lines)
    {
        return "public partial class Wide : Godot.Node\n{\n" + Filler(count: lines - 3, indent: 4) + "}\n";
    }

    private static AnalyzerVerifier.SubjectFile PartFile(string path, int lines, bool generated = false)
    {
        return new AnalyzerVerifier.SubjectFile(path: path, text: Part(lines: lines), generated: generated);
    }

    private static string FieldLines(int count)
    {
        var text = new StringBuilder();
        for (int index = 0; index < count; index++)
        {
            text.Append(value: "    public int F").Append(value: index).Append(value: ";\n");
        }

        return text.ToString();
    }

    private static string Fields(int extra)
    {
        var text = new StringBuilder(value: "using System;\n\npublic class Store\n{\n");
        text.Append(value: "    public const int Constant = 1;\n    public static readonly int Shared = 1;\n");
        text.Append(value: "    public readonly int Fixed;\n    public int Mutable;\n    public static int Count;\n");
        text.Append(value: "    public volatile int Flag;\n    public int A, B;\n");
        text.Append(value: FieldLines(count: extra));
        text.Append(value: "    public event Action? Changed;\n\n    public int Auto { get; set; }\n\n");
        text.Append(value: "    public void Raise()\n    {\n        Changed?.Invoke();\n    }\n}\n");
        return text.ToString();
    }

    private static string Methods(int regular)
    {
        var text = new StringBuilder(value: "using System;\n\npublic class Many : IDisposable\n{\n");
        text.Append(value: "    static Many()\n    {\n    }\n\n    public Many()\n    {\n    }\n\n");
        text.Append(value: "    ~Many()\n    {\n    }\n\n");
        text.Append(value: "    public event Action? Changed\n    {\n        add { }\n        remove { }\n    }\n\n");
        text.Append(value: "    public int Value { get; set; }\n\n");
        text.Append(value: "    public int this[int index] { get => index; set { } }\n\n");
        text.Append(value: "    public static Many operator +(Many left, Many right) => left;\n\n");
        text.Append(value: "    public static explicit operator int(Many value) => 0;\n\n");
        text.Append(value: "    void IDisposable.Dispose()\n    {\n        int Local() => 1;\n");
        text.Append(value: "        Func<int> lambda = () => Local();\n        lambda();\n    }\n\n");
        for (int index = 0; index < regular; index++)
        {
            text.Append(value: "    public void M").Append(value: index).Append(value: "()\n    {\n    }\n\n");
        }

        text.Append(value: "    private sealed class Nested\n    {\n        public void N1()\n        {\n        }\n");
        text.Append(value: "\n        public void N2()\n        {\n        }\n    }\n}\n");
        return text.ToString();
    }

    private static string AbstractAndExtern(int abstractMethods, int externMethods)
    {
        var text = new StringBuilder(value: "public abstract class Mixed\n{\n");
        for (int index = 0; index < abstractMethods; index++)
        {
            text.Append(value: "    public abstract void A").Append(value: index).Append(value: "();\n");
        }

        for (int index = 0; index < externMethods; index++)
        {
            text.Append(value: "    [System.Runtime.InteropServices.DllImport(\"native\")]\n");
            text.Append(value: "    public static extern void E").Append(value: index).Append(value: "();\n");
        }

        return text.Append(value: "}\n").ToString();
    }

    private static Task VerifyAsync(
            string source,
            IReadOnlyDictionary<string, string>? options = null,
            IReadOnlyList<AnalyzerVerifier.SubjectFile>? otherFiles = null,
            string? message = null)
    {
        return InheritedAnalyzerVerifier.VerifyStructureAsync(
                analyzerType: "SizeLimitAnalyzer",
                source: source,
                options: options ?? StructureRuleFixtures.Enabled,
                otherFiles: otherFiles,
                message: message);
    }
}
