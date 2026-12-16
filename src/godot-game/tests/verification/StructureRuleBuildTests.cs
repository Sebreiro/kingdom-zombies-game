using System;
using System.Text;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;
/// <summary>
/// Proves the runtime section of the root <c>.editorconfig</c> in a real strict build of the copied core project:
/// SCR0013 (21 methods against the limit of 20) and SCR0015 (a nested type must be private) report at their
/// identifiers, and the fixed source builds clean.
/// </summary>
public sealed class StructureRuleBuildTests
{
    /// <summary>A violating probe reports every enabled structure rule at its position; the fixed one builds.</summary>
    [Fact]
    public void Build_RuntimeStructureViolations_ReportEnabledRules()
    {
        var fixture = new BuildFixture();
        fixture.Restore();
        string violating = Probe(methods: 21, nested: "    internal enum Mode\n    {\n        Off,\n    }\n");
        fixture.Write(source: violating);
        (int Exit, string Output) failed = fixture.Build();
        (int line, int column) = PositionOf(source: violating, token: "Subject");
        BuildFixture.HasDiagnostic(result: failed, id: "SCR0013", line: line, column: column)
                .ShouldBeTrue(customMessage: failed.Output);
        failed.Output.ShouldContain(expected: "Type 'Subject' has 21 methods; the limit is 20");
        (line, column) = PositionOf(source: violating, token: "Mode");
        BuildFixture.HasDiagnostic(result: failed, id: "SCR0015", line: line, column: column)
                .ShouldBeTrue(customMessage: failed.Output);
        fixture.Write(source: Probe(methods: 20, nested: ""));
        (int Exit, string Output) fixedBuild = fixture.Build();
        fixedBuild.Exit.ShouldBe(expected: 0, customMessage: fixedBuild.Output);
    }

    private static string Probe(int methods, string nested)
    {
        var text = new StringBuilder(value: "namespace KingdomZombies.Core;\n\n");
        text.Append(value: "/// <summary>Structure rule probe.</summary>\ninternal static class Subject\n{\n");
        text.Append(value: "    internal static int Read()\n    {\n        return 1;\n    }\n");
        for (int index = 1; index < methods; index++)
        {
            text.Append(value: "\n    internal static int M").Append(value: index).Append(value: "()\n    {\n");
            text.Append(value: "        return ").Append(value: index).Append(value: ";\n    }\n");
        }

        return text.Append(value: nested.Length == 0 ? "" : "\n" + nested).Append(value: "}\n").ToString();
    }

    private static (int Line, int Column) PositionOf(string source, string token)
    {
        int index = source.IndexOf(value: token, comparisonType: StringComparison.Ordinal);
        index.ShouldBeGreaterThan(expected: -1);
        int lineStart = source.LastIndexOf(value: '\n', startIndex: index) + 1;
        int line = source.AsSpan(start: 0, length: index).Count(value: '\n') + 1;
        return (line, index - lineStart + 1);
    }
}
