using System;
using System.Text;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;
/// <summary>
/// Proves the runtime section of the root <c>.editorconfig</c> in a real strict build of the copied core project:
/// CA1502 reports a method of cyclomatic complexity 26 at the method identifier and stays silent at 25, the
/// documented default limit, with no metrics config file.
/// </summary>
[Trait("Group", "rules")]
public sealed class ComplexityRuleBuildTests
{
    /// <summary>A method of complexity 26 reports CA1502 at its identifier; one of complexity 25 builds.</summary>
    [Fact, Trait("Case", "rules.build-complexity")]
    public void Build_RuntimeComplexMethod_ReportsCA1502AboveTheDefault()
    {
        var fixture = new BuildFixture();
        fixture.Restore();
        string violating = Probe(branches: 25);
        fixture.Write(source: violating);
        (int Exit, string Output) failed = fixture.Build();
        (int line, int column) = PositionOf(source: violating, token: "Branchy");
        BuildFixture.HasDiagnostic(result: failed, id: "CA1502", line: line, column: column)
                .ShouldBeTrue(customMessage: failed.Output);
        failed.Output.ShouldContain(expected: "cyclomatic complexity of '26'");
        fixture.Write(source: Probe(branches: 24));
        (int Exit, string Output) fixedBuild = fixture.Build();
        fixedBuild.Exit.ShouldBe(expected: 0, customMessage: fixedBuild.Output);
        ProofProtocol.Record(id: "rules.build-complexity", diagnostic: "CA1502",
                location: "method identifier in a strict core build");
    }

    private static string Probe(int branches)
    {
        var text = new StringBuilder(value: "namespace KingdomZombies.Core;\n\n");
        text.Append(value: "/// <summary>Complexity rule probe.</summary>\ninternal static class Subject\n{\n");
        text.Append(value: "    internal static int Read()\n    {\n        return 1;\n    }\n");
        text.Append(value: "\n    internal static int Branchy(int value)\n    {\n        int count = 0;\n");
        for (int index = 1; index <= branches; index++)
        {
            text.Append(value: "        if (value == ").Append(value: index).Append(value: ") { count++; }\n");
        }

        return text.Append(value: "        return count;\n    }\n}\n").ToString();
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
