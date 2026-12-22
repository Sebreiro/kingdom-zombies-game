using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests.Analyzers;

/// <summary>
/// Builds a copy of the real game project to prove the two sides of the generated-code skip: the output of the Godot
/// source generator is skipped by the SCR analyzers and builds clean, while the hand-written part of the same
/// partial class is still analyzed and a deliberate violation in it is reported at its exact position.
/// </summary>
[Trait("Group", "rules")]
public sealed class GodotGeneratedCodeTests
{
    /// <summary>The real Godot generator output is part of the strict build of the game and is accepted.</summary>
    [Fact, Trait("Case", "rules.godot-companion-positive")]
    public void Build_GodotGeneratorOutput_IsAccepted()
    {
        var fixture = new BuildFixture(game: true);
        fixture.Restore();
        (int Exit, string Output) build = fixture.Build();
        build.Exit.ShouldBe(expected: 0, customMessage: build.Output);
        string generated = Directory
                .EnumerateFiles(path: Path.Combine(path1: fixture.DirectoryPath,
                        path2: "src/godot-game/game/.godot/mono/temp/obj"),
                        searchPattern: "GodotPlugins.Game.generated.cs",
                        searchOption: SearchOption.AllDirectories)
                .Single();
        File.ReadAllText(path: generated).ShouldContain(expected: "InitializeFromGameProject");
        ProofProtocol.Record(id: "rules.godot-companion-positive", diagnostic: "GODOT_GENERATED_ACCEPTED",
                location: generated);
    }

    /// <summary>A positional argument inserted into the hand-written <c>ProofScene</c> class is reported as
    /// SCR0001.</summary>
    [Fact, Trait("Case", "rules.godot-companion-negative")]
    public void Build_HandwrittenGodotClassBody_ReportsDiagnostic()
    {
        var fixture = new BuildFixture(game: true);
        fixture.Restore();
        string file = Path.Combine(path1: fixture.DirectoryPath, path2: "src/godot-game/game/proofs/ProofScene.cs");
        string original = File.ReadAllText(path: file);
        string eol = original.Contains(value: "\r\n", comparisonType: StringComparison.Ordinal) ? "\r\n" : "\n";
        int anchor = original.IndexOf(value: "WriteEvidence(assertion: \"ready\");",
                comparisonType: StringComparison.Ordinal);
        anchor.ShouldBeGreaterThan(expected: 0);
        int lineStart = original.LastIndexOf(value: '\n', startIndex: anchor) + 1;
        int line = original[..lineStart].Count(predicate: character => character == '\n') + 1;
        File.WriteAllText(path: file,
                contents: original.Insert(startIndex: lineStart, value: "        _ = System.Math.Abs(-1);" + eol));
        (int Exit, string Output) result = fixture.Build();
        BuildFixture.HasDiagnostic(result: result, id: "SCR0001", line: line, column: 29, file: "ProofScene.cs")
                .ShouldBeTrue(customMessage: result.Output);
        ProofProtocol.Record(id: "rules.godot-companion-negative", diagnostic: "GODOT_HANDWRITTEN_SCR0001",
                location: file + "(" + line.ToString(provider: CultureInfo.InvariantCulture) + ",29)");
    }
}
