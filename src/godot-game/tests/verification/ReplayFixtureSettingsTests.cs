using System;
using System.Security.Cryptography;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;
/// <summary>
/// Proves the settings a historical producer replay restores: the exact game <c>.editorconfig</c> bytes of 13a969f0
/// and one generated <c>global using</c> line per core or multiplayer-abstractions sub-namespace.
/// </summary>
[Trait("Tier", "1")]
public sealed class ReplayFixtureSettingsTests
{
    /// <summary>The restored game <c>.editorconfig</c> is byte for byte the 33-byte file of 13a969f0.</summary>
    [Fact]
    public void HistoricalGameEditorConfig_Bytes_MatchRecordedHash()
    {
        byte[] bytes = ReplayFixtureSettings.HistoricalGameEditorConfig;
        bytes.Length.ShouldBe(expected: 33);
        Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes)).ShouldBe(
                expected: "3b2c749c8a940905a08f727d8be9017c9568a12421c0aee7e37e9543b3751b1b");
    }

    /// <summary>Sources that declare only the two project root namespaces need no generated file.</summary>
    [Fact]
    public void GlobalUsings_RootNamespacesOnly_ReturnsNull()
    {
        ReplayFixtureSettings.GlobalUsings(sources: []).ShouldBeNull();
        ReplayFixtureSettings.GlobalUsings(sources: ["namespace KingdomZombies.Core;\ninternal sealed class A\n{\n}\n",
            "namespace KingdomZombies.Multiplayer.Abstractions;\npublic interface IB\n{\n}\n",
            "internal sealed class Global\n{\n}\n"]).ShouldBeNull();
    }

    /// <summary>One sub-namespace yields one line with LF line ends and a final newline.</summary>
    [Fact]
    public void GlobalUsings_OneSubNamespace_ReturnsOneLine()
    {
        ReplayFixtureSettings.GlobalUsings(sources: ["namespace KingdomZombies.Core;\n",
            "namespace KingdomZombies.Core.Session;\ninternal sealed class Move\n{\n}\n"]).ShouldBe(
                    expected: "global using KingdomZombies.Core.Session;\n");
    }

    /// <summary>Several sub-namespaces in unsorted, repeated input come out once each, in ordinal order.</summary>
    [Fact]
    public void GlobalUsings_UnsortedDuplicates_ReturnsDistinctOrdinal()
    {
        ReplayFixtureSettings.GlobalUsings(sources: ["namespace KingdomZombies.Core.World;\n",
            "namespace KingdomZombies.Multiplayer.Abstractions.Lan;\n", "namespace KingdomZombies.Core.Camp.Duty;\n",
            "namespace KingdomZombies.Core.World;\n", "namespace KingdomZombies.Core.Camp;\n"]).ShouldBe(
                    expected: "global using KingdomZombies.Core.Camp;\nglobal using KingdomZombies.Core.Camp.Duty;\n"
                            + "global using KingdomZombies.Core.World;\n"
                            + "global using KingdomZombies.Multiplayer.Abstractions.Lan;\n");
    }

    /// <summary>Block-scoped namespaces count, nested ones with their full name.</summary>
    [Fact]
    public void GlobalUsings_BlockScopedNamespaces_ReturnsFullNames()
    {
        ReplayFixtureSettings.GlobalUsings(sources: ["namespace KingdomZombies.Core.Snapshot\n{\n"
                + "    internal sealed class A\n    {\n    }\n}\n",
            "namespace KingdomZombies.Core\n{\n    namespace Inventory\n    {\n    }\n}\n"]).ShouldBe(
                    expected: "global using KingdomZombies.Core.Inventory;\n"
                            + "global using KingdomZombies.Core.Snapshot;\n");
    }

    /// <summary>A namespace named only in a comment, a string or a using directive is not declared.</summary>
    [Fact]
    public void GlobalUsings_CommentsAndStrings_AreIgnored()
    {
        ReplayFixtureSettings.GlobalUsings(sources: ["// namespace KingdomZombies.Core.Hidden;\n"
                + "using KingdomZombies.Core.Imported;\n\nnamespace KingdomZombies.Core;\n\n"
                + "/// <summary>namespace KingdomZombies.Core.Doc;</summary>\ninternal static class A\n{\n"
                + "    internal const string Text = \"namespace KingdomZombies.Core.Quoted;\";\n}\n"
                + "/* namespace KingdomZombies.Core.Block; */\n"]).ShouldBeNull();
    }
}
