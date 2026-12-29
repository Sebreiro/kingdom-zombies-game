using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the game has one release number. The project file gives it to the running game, and the build properties
/// give it to the assemblies. A release changes both places.
/// </summary>
[Trait("Tier", "1")]
public sealed partial class ReleaseVersionTests
{
    /// <summary>The project file and the build properties hold the same release number.</summary>
    [Fact]
    public void ReleaseVersion_ProjectAndAssembly_AreEqual()
    {
        string assembly = XDocument.Load(uri: PathOf(file: "src/godot-game/Directory.Build.props"))
                .Descendants(name: "VersionPrefix").Single().Value;
        ApplicationVersion().ShouldBe(expected: assembly);
    }

    /// <summary>The release number is three whole numbers, and the project file names it once.</summary>
    [Fact]
    public void ReleaseVersion_HasThreeNumbers()
    {
        ProjectLines().Count(predicate: line => line.StartsWith(value: Key, comparisonType: StringComparison.Ordinal))
                .ShouldBe(expected: 1);
        ThreeNumbers().IsMatch(input: ApplicationVersion()).ShouldBeTrue(customMessage: ApplicationVersion());
    }

    private const string Key = "config/version=";

    private static string ApplicationVersion()
    {
        return ProjectLines().SkipWhile(predicate: line => line is not "[application]").Skip(count: 1)
                .TakeWhile(predicate: line => !line.StartsWith(value: '['))
                .Where(predicate: line => line.StartsWith(value: Key, comparisonType: StringComparison.Ordinal))
                .Select(selector: line => line[Key.Length..].Trim(trimChar: '"')).SingleOrDefault()
                .ShouldNotBeNull(customMessage: "The section [application] of project.godot has no config/version.");
    }

    private static string[] ProjectLines()
    {
        return System.IO.File.ReadAllLines(path: PathOf(file: "src/godot-game/game/project.godot"));
    }

    private static string PathOf(string file)
    {
        return System.IO.Path.Combine(path1: ProofProtocol.Root, path2: file);
    }

    [GeneratedRegex("^(0|[1-9][0-9]*)[.](0|[1-9][0-9]*)[.](0|[1-9][0-9]*)$", RegexOptions.ExplicitCapture
            | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ThreeNumbers();
}
