using System.IO;
using System.Text;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;
/// <summary>
/// Proves the runtime section of the root <c>.editorconfig</c> in real strict builds: a namespace must follow its
/// feature folder (IDE0130) and every namespace segment must be PascalCase (IDE1006).
/// </summary>
[Trait("Group", "rules")]
public sealed class NamespaceRuleTests
{
    /// <summary>A game file in <c>foundation/session/</c> must declare the matching namespace.</summary>
    [Fact, Trait("Case", "rules.build-namespace-folder")]
    public void Build_GameNamespaceOutsideFolder_ReportsIde0130()
    {
        var fixture = new BuildFixture(game: true);
        fixture.Restore();
        WriteProbe(fixture: fixture, relative: "src/godot-game/game/foundation/session/NamespaceProbe.cs",
                name: "KingdomZombies.Foundation");
        (int Exit, string Output) outside = fixture.Build();
        BuildFixture.HasDiagnostic(result: outside, id: "IDE0130", line: 1, column: 11, file: "NamespaceProbe.cs")
                .ShouldBeTrue(customMessage: outside.Output);
        WriteProbe(fixture: fixture, relative: "src/godot-game/game/foundation/session/NamespaceProbe.cs",
                name: "KingdomZombies.Foundation.Session");
        (int Exit, string Output) matching = fixture.Build();
        matching.Exit.ShouldBe(expected: 0, customMessage: matching.Output);
        ProofProtocol.Record(id: "rules.build-namespace-folder", diagnostic: "IDE0130",
                location: "namespace of a game file in a strict build");
    }

    /// <summary>A lowercase namespace segment fails even where IDE0130, which ignores case, accepts it.</summary>
    [Fact, Trait("Case", "rules.build-namespace-case")]
    public void Build_LowercaseNamespaceSegment_ReportsNamingError()
    {
        var fixture = new BuildFixture();
        fixture.Restore();
        WriteProbe(fixture: fixture, relative: "src/godot-game/core/session/NamespaceProbe.cs",
                name: "KingdomZombies.Core.session");
        (int Exit, string Output) lowercase = fixture.Build();
        BuildFixture.HasDiagnostic(result: lowercase, id: "IDE1006", line: 1, column: 31,
                file: "NamespaceProbe.cs").ShouldBeTrue(customMessage: lowercase.Output);
        lowercase.Output.ShouldNotContain(expected: "error IDE0130:", customMessage: lowercase.Output);
        WriteProbe(fixture: fixture, relative: "src/godot-game/core/session/NamespaceProbe.cs",
                name: "KingdomZombies.Core.Session");
        (int Exit, string Output) pascal = fixture.Build();
        pascal.Exit.ShouldBe(expected: 0, customMessage: pascal.Output);
        ProofProtocol.Record(id: "rules.build-namespace-case", diagnostic: "IDE1006",
                location: "namespace segment in a strict core build");
    }

    private static void WriteProbe(BuildFixture fixture, string relative, string name)
    {
        string source = "namespace " + name + ";\n\n/// <summary>Namespace rule probe.</summary>\n"
                + "internal static class NamespaceProbe\n{\n    internal static int Read()\n    {\n"
                + "        return 1;\n    }\n}\n";
        File.WriteAllText(path: Path.Combine(path1: fixture.DirectoryPath, path2: relative), contents: source,
                encoding: new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
