using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using KingdomZombies.Phase1.Tests.Verification;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;
/// <summary>Checks declared numeric units and exact source thresholds without rounding or parser overflow.</summary>
public sealed class ThresholdTests
{
    /// <summary>Actual analyzers enforce nearest neighbors using declared line, space and UTF-16 units.</summary>
    [Fact, Trait("Case", "edge.rule-03.boundary")]
    public async Task Analyze_NumericSourceNeighbors_EnforcesDeclaredUnits()
    {
        DiagnosticAnalyzer line = Load(name: "LineLength");
        foreach (string sequence in _sequences)
        {
            foreach (int units in _lineUnits)
            {
                foreach (string newline in _newlines)
                {
                    await VerifyLineAsync(analyzer: line, units: units, sequence: sequence,
                            newline: newline);
                }
            }
        }

        DiagnosticAnalyzer body = Load(name: "BodyLength");
        foreach (int count in _bodyLines)
        {
            await VerifyBodyAsync(analyzer: body, count: count);
        }

        DiagnosticAnalyzer continuation = Load(name: "ContinuationIndent");
        foreach (int offset in _continuations)
        {
            await VerifyContinuationAsync(analyzer: continuation, offset: offset);
        }

        SourceFileFormat.RequireEditorSetting(source: "tab_width = 4\n", name: "tab_width", expected: "4");
        foreach (int width in new[] { 3, 5 })
        {
            Should.Throw<InvalidDataException>(actual: () => SourceFileFormat.RequireEditorSetting(
                    source: "tab_width = " + width.ToString(provider: System.Globalization.CultureInfo
                            .InvariantCulture),
                    name: "tab_width", expected: "4"));
        }

        ProofProtocol.Record(id: "edge.rule-03.boundary", diagnostic: "NUMERIC_SOURCE_NEIGHBORS_EXACT",
                location: "actual UTF-16 119/120/121 LF/CRLF; bodies 59/60/61; continuation 7/8/9; tab 3/4/5");
    }

    /// <summary>Invalid UTF-8 and byte-probe neighbors retain exact bytes without normalization.</summary>
    [Fact, Trait("Case", "edge.rule-03.encoding")]
    public void Decode_InvalidUtf8AndProbeNeighbors_PreservesExactUnits()
    {
        IReadOnlyList<string> invalid = SourceFileFormat.Check(path: "Subject.txt", content: [0xFF, (byte)'\n']);
        invalid.Count.ShouldBe(expected: 1);
        invalid[0].ShouldBe(expected: "R-02 FORMAT_UTF8 Subject.txt(byte 1)");
        "é".Length.ShouldBe(expected: 1);
        "é".Length.ShouldBe(expected: 2);
        "😀".Length.ShouldBe(expected: 2);
        foreach (int index in new[] { 7998, 7999, 8000 })
        {
            byte[] bytes = Encoding.UTF8.GetBytes(s: new string(c: 'a', count: 8001));
            bytes[index] = 0;
            SourceFileFormat.IsText(content: bytes).ShouldBe(expected: index >= 8000);
        }

        ProofProtocol.Record(id: "edge.rule-03.encoding", diagnostic: "NUMERIC_ENCODING_EXACT",
                location: "UTF-8 byte1; supplementary/combining UTF-16; NUL probe indices7998/7999/8000");
    }

    private static readonly string[] _sequences = ["a", "я", "😀", "é"];
    private static readonly string[] _newlines = ["\n", "\r\n"];
    private static readonly int[] _lineUnits = [119, 120, 121];
    private static readonly int[] _bodyLines = [59, 60, 61];
    private static readonly int[] _continuations = [7, 8, 9];

    private static DiagnosticAnalyzer Load(string name)
    {
        var assembly = Assembly.Load(rawAssembly: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/tools/code-rules/bin/Debug/netstandard2.0/Sebreiro.CodeRules.Analyzers.dll")));
        Type type = assembly.GetType(name: "Sebreiro.CodeRules.Analyzers." + name + "Analyzer")
                ?? throw new InvalidOperationException(message: "NUMERIC_ANALYZER_REQUIRED " + name);
        return Activator.CreateInstance(type: type) as DiagnosticAnalyzer
                ?? throw new InvalidOperationException(message: "NUMERIC_ANALYZER_REQUIRED " + name);
    }

    private static Task VerifyLineAsync(DiagnosticAnalyzer analyzer, int units, string sequence, string newline)
    {
        string source = "//" + string.Concat(values: Enumerable.Repeat(element: sequence,
                count: (units - 2) / sequence.Length));
        source += new string(c: 'a', count: units - source.Length);
        source.Length.ShouldBe(expected: units);
        AnalyzerVerifier.Expected[] expected = units <= 120 ? [] : [new AnalyzerVerifier.Expected(id: "SCR0007",
                severity: DiagnosticSeverity.Error, file: "Subject.cs", line: 1, column: 121, endLine: 1,
                endColumn: 122)];
        return AnalyzerVerifier.VerifyAsync(source: source + newline + "class C { }" + newline,
                expected: expected, analyzer: analyzer);
    }

    private static Task VerifyBodyAsync(DiagnosticAnalyzer analyzer, int count)
    {
        string source = "class C { private int _x; void M()\n{\n" + string.Join(separator: "\n",
                values: Enumerable.Repeat(element: "        _x++;", count: count)) + "\n} }";
        int column = source.IndexOf(value: "M()", comparisonType: StringComparison.Ordinal) + 1;
        AnalyzerVerifier.Expected[] expected = count <= 60 ? [] : [new AnalyzerVerifier.Expected(id: "SCR0006",
                severity: DiagnosticSeverity.Error, file: "Subject.cs", line: 1, column: column, endLine: 1,
                endColumn: column + 1)];
        return AnalyzerVerifier.VerifyAsync(source: source, expected: expected, analyzer: analyzer);
    }

    private static Task VerifyContinuationAsync(DiagnosticAnalyzer analyzer, int offset)
    {
        int spaces = 8 + offset;
        string source = "class C {\n    static int Echo(int value) { return value; }\n    static int Read() {\n"
                + "        return Echo(\n" + new string(c: ' ', count: spaces) + "value: 1);\n    }\n}\n";
        AnalyzerVerifier.Expected[] expected = offset == 8 ? [] : [new AnalyzerVerifier.Expected(id: "SCR0009",
                severity: DiagnosticSeverity.Error, file: "Subject.cs", line: 5, column: spaces + 1, endLine: 5,
                endColumn: spaces + 6)];
        return AnalyzerVerifier.VerifyAsync(source: source, expected: expected, analyzer: analyzer);
    }
}
