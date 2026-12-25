using System.Collections.Immutable;
using System.IO;
using System.Reflection;
using System.Text.Json;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Reads the camp samples of the inspection hub the way the hub does: the compiled hub makes the rows of a sample, and
/// the rows become the readback that the camp models of the game read.
/// </summary>
internal static class CampHubSamples
{
    /// <summary>Gets the bytes of the camp document of the hub.</summary>
    internal static byte[] Document()
    {
        return Content(file: "ui/camp-panels.json");
    }

    /// <summary>Gets the bytes of one content document of the game.</summary>
    internal static byte[] Content(string file)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/" + file));
    }

    /// <summary>Gets the rows of one sample from the compiled hub, which is a part of the game program.</summary>
    internal static string Wire(byte[] document, string id)
    {
        var assembly = Assembly.Load(rawAssembly: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/.godot/mono/temp/bin/Debug/KingdomZombies.dll")));
        MethodInfo method = assembly.GetType(name: "KingdomZombies.Inspection.Camp.CampJobWire", throwOnError: true)
                .ShouldNotBeNull().GetMethod(name: "Wire", bindingAttr: BindingFlags.NonPublic | BindingFlags.Static)
                .ShouldNotBeNull();
        return method.Invoke(obj: null, parameters: [document, id]).ShouldBeOfType<string>();
    }

    /// <summary>Makes the readback of the rows, as a guest has it for the acting player.</summary>
    internal static FoundationRunReadback Readback(JsonElement wire)
    {
        long epoch = Epoch(wire: wire);
        JsonElement camp = wire.GetProperty(propertyName: "Camp");
        var scope = new FoundationRunView(revision: 1, epoch: epoch, token: 0,
                header: camp.GetProperty(propertyName: "Header"),
                rows: [.. camp.GetProperty(propertyName: "Rows").EnumerateArray()]);
        var status = new FoundationRunView(revision: 1, epoch: epoch, token: 0,
                header: wire.GetProperty(propertyName: "Status"), rows: []);
        return new FoundationRunReadback(roster: Fixture.Base.Roster,
                world: wire.GetProperty(propertyName: "World"),
                views: ImmutableDictionary<string, FoundationRunView>.Empty.Add(key: Model.CampScope, value: scope)
                        .Add(key: "status", value: status), feedback: null);
    }

    /// <summary>Gets the control epoch of the rows.</summary>
    internal static long Epoch(JsonElement wire)
    {
        return wire.GetProperty(propertyName: "Epoch").GetInt64();
    }
}
