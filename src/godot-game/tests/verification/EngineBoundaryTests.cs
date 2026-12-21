using System;
using System.IO;
using System.Linq;
using KingdomZombies.Core;
using Microsoft.CodeAnalysis;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;
/// <summary>Proves that core state and snapshots run without loading engine bindings.</summary>
[Trait("Group", "engine")]
public sealed class EngineBoundaryTests
{
    /// <summary>Runs real state and snapshots without loading native engine bindings into this host.</summary>
    [Fact, Trait("Case", "engine.core-independence")]
    public void Run_CoreState_PreservesEngineIndependence()
    {
        AppDomain.CurrentDomain.GetAssemblies().Any(predicate: assembly => StringComparer.Ordinal.Equals(
                x: assembly.GetName().Name, y: "GodotSharp")).ShouldBeFalse();
        ExampleState state = SnapshotProofData.State();
        ExampleState restored = SnapshotCodec.Decode(document: SnapshotCodec.Encode(state: state));
        SnapshotProofData.Equal(actual: restored, expected: state);
        TypeBoundaryScanner.Validate(assembly: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/core/bin/Debug/net10.0/KingdomZombies.Core.dll"),
                expectedType: "KingdomZombies.Core.ExampleState", boundary: "core").ShouldBeEmpty();
        AppDomain.CurrentDomain.GetAssemblies().Any(predicate: assembly => StringComparer.Ordinal.Equals(
                x: assembly.GetName().Name, y: "GodotSharp")).ShouldBeFalse();
        ProofProtocol.Record(id: "engine.core-independence", diagnostic: "CORE_ENGINE_INDEPENDENT",
                location: "actual Core state/snapshot operations, compiled metadata and loaded-assembly inventory");
    }

}
