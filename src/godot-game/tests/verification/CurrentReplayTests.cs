using System;
using System.IO;
using System.Linq;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;
/// <summary>
/// Proves the current producer replay keeps every historical input that was not recorded as removed and only appends
/// new ones.
/// </summary>
public sealed class CurrentReplayTests
{
    /// <summary>Added inputs follow the historical ones and are carried with every changed historical input.</summary>
    [Fact]
    public void ReplaySnapshotPaths_AddedInputsAfterHistorical_CarriesChangedAndAdded()
    {
        EngineGeneratedTests.ReplaySnapshotPaths(recorded: [("a.cs", "1"), ("b.cs", "9"), ("c.cs", "3"),
            ("d.cs", "4"), ("e.cs", "5")], historical: _historical).ShouldBe(expected: ["b.cs", "d.cs", "e.cs"]);
        EngineGeneratedTests.ReplaySnapshotPaths(recorded: _historical, historical: _historical).ShouldBeEmpty();
    }

    /// <summary>Dropping any historical input fails, wherever it was and whatever is added instead.</summary>
    [Fact]
    public void ReplaySnapshotPaths_MissingHistoricalInput_Rejects()
    {
        foreach ((string Path, string Sha256)[] recorded in new (string Path, string Sha256)[][]
        {
            [("a.cs", "1"), ("c.cs", "3")],
            [("a.cs", "1"), ("b.cs", "2")],
            [("b.cs", "2"), ("c.cs", "3"), ("d.cs", "4")],
            [("a.cs", "1"), ("c.cs", "3"), ("d.cs", "4")],
        })
        {
            Should.Throw<ShouldAssertException>(actual: () => EngineGeneratedTests.ReplaySnapshotPaths(
                    recorded: recorded, historical: _historical)).Message.ShouldContain(
                            expected: "REPLAY_HISTORICAL_INPUTS");
        }
    }

    /// <summary>Reordering historical inputs, or moving one among the added inputs, fails.</summary>
    [Fact]
    public void ReplaySnapshotPaths_ReorderedHistoricalInputs_Rejects()
    {
        foreach ((string Path, string Sha256)[] recorded in new (string Path, string Sha256)[][]
        {
            [("b.cs", "2"), ("a.cs", "1"), ("c.cs", "3")],
            [("a.cs", "1"), ("c.cs", "3"), ("b.cs", "2")],
            [("a.cs", "1"), ("c.cs", "3"), ("d.cs", "4"), ("b.cs", "2")],
        })
        {
            Should.Throw<ShouldAssertException>(actual: () => EngineGeneratedTests.ReplaySnapshotPaths(
                    recorded: recorded, historical: _historical)).Message.ShouldContain(
                            expected: "REPLAY_HISTORICAL_INPUTS");
        }
    }

    /// <summary>Added inputs may not repeat a historical path, repeat each other or appear out of order.</summary>
    [Fact]
    public void ReplaySnapshotPaths_InvalidAddedInputs_Rejects()
    {
        foreach ((string Path, string Sha256)[] added in new (string Path, string Sha256)[][]
        {
            [("b.cs", "2")],
            [("d.cs", "4"), ("d.cs", "4")],
            [("e.cs", "5"), ("d.cs", "4")],
        })
        {
            Should.Throw<ShouldAssertException>(actual: () => EngineGeneratedTests.ReplaySnapshotPaths(
                    recorded: [.. _historical, .. added], historical: _historical)).Message.ShouldContain(
                            expected: "REPLAY_ADDED_INPUTS");
        }
    }

    /// <summary>A removed historical input leaves the prefix; changed remaining and added inputs are carried.</summary>
    [Fact, Trait("Tier", "1")]
    public void ReplaySnapshotPaths_RemovedHistoricalInput_AcceptsShorterPrefix()
    {
        EngineGeneratedTests.ReplaySnapshotPaths(recorded: [("a.cs", "1"), ("c.cs", "8"), ("d.cs", "4")],
                historical: _historical, removed: ["b.cs"]).ShouldBe(expected: ["c.cs", "d.cs"]);
        EngineGeneratedTests.ReplaySnapshotPaths(recorded: [("b.cs", "2")], historical: _historical,
                removed: ["a.cs", "c.cs"]).ShouldBeEmpty();
        EngineGeneratedTests.ReplaySnapshotPaths(recorded: _historical, historical: _historical, removed: [])
                .ShouldBeEmpty();
    }

    /// <summary>Removed inputs out of ordinal order, repeated, or not historical at all fail.</summary>
    [Fact, Trait("Tier", "1")]
    public void ReplaySnapshotPaths_InvalidRemovedInputs_Rejects()
    {
        foreach (string[] removed in new string[][]
        {
            ["c.cs", "a.cs"],
            ["b.cs", "b.cs"],
            ["d.cs"],
            ["a.cs", "z.cs"],
        })
        {
            (string Path, string Sha256)[] remaining = [.. _historical.Where(predicate: row => !removed.Contains(
                    value: row.Path, comparer: StringComparer.Ordinal))];
            Should.Throw<ShouldAssertException>(actual: () => EngineGeneratedTests.ReplaySnapshotPaths(
                    recorded: remaining, historical: _historical, removed: removed)).Message.ShouldContain(
                            expected: "REPLAY_REMOVED_INPUTS");
        }
    }

    /// <summary>A prefix that still lists a removed input, or drops another one, fails; so does re-adding it.</summary>
    [Fact, Trait("Tier", "1")]
    public void ReplaySnapshotPaths_PrefixListsRemovedInput_Rejects()
    {
        foreach ((string Path, string Sha256)[] recorded in new (string Path, string Sha256)[][]
        {
            _historical,
            [("a.cs", "1"), ("b.cs", "2")],
            [("c.cs", "3")],
        })
        {
            Should.Throw<ShouldAssertException>(actual: () => EngineGeneratedTests.ReplaySnapshotPaths(
                    recorded: recorded, historical: _historical, removed: ["b.cs"])).Message.ShouldContain(
                            expected: "REPLAY_HISTORICAL_INPUTS");
        }

        Should.Throw<ShouldAssertException>(actual: () => EngineGeneratedTests.ReplaySnapshotPaths(
                recorded: [("a.cs", "1"), ("c.cs", "3"), ("b.cs", "2")], historical: _historical,
                removed: ["b.cs"])).Message.ShouldContain(expected: "REPLAY_ADDED_INPUTS");
    }

    /// <summary>A removed input that still exists under the root fails; an absent one passes.</summary>
    [Fact, Trait("Tier", "1")]
    public void RequireRemovedAbsent_ExistingRemovedInput_Rejects()
    {
        string root = WorkspacePaths.Temp(purpose: "current-replay-" + Guid.NewGuid().ToString(format: "N"));
        try
        {
            string present = Path.Combine(path1: root, path2: "src/godot-game/game/foundation/Present.cs");
            Directory.CreateDirectory(path: Path.GetDirectoryName(path: present) ?? root);
            File.WriteAllText(path: present, contents: "class Present {}\n");
            EngineGeneratedTests.RequireRemovedAbsent(removed: ["src/godot-game/foundation/Gone.cs"], root: root);
            Should.Throw<ShouldAssertException>(actual: () => EngineGeneratedTests.RequireRemovedAbsent(
                    removed: ["src/godot-game/foundation/Gone.cs", "src/godot-game/foundation/Present.cs"],
                    root: root)).Message.ShouldContain(expected: "REPLAY_REMOVED_INPUTS");
        }
        finally
        {
            Directory.Delete(path: root, recursive: true);
        }
    }

    private static readonly (string Path, string Sha256)[] _historical = [("a.cs", "1"), ("b.cs", "2"),
        ("c.cs", "3")];
}
