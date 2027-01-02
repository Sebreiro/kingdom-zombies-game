using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Opens the kept saves of the released formats for their test classes, in the way in which the game opens them for the
/// player who hosted the run.
/// </summary>
internal static class KeptSave
{
    /// <summary>Gets the bytes of a kept file.</summary>
    internal static byte[] Bytes(string name)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/tests/verification/saves", path3: name));
    }

    /// <summary>Proves that a kept file has the bytes that the game wrote.</summary>
    internal static void IsUnchanged(string name, string sum)
    {
        Convert.ToHexStringLower(inArray: SHA256.HashData(source: Bytes(name: name))).ShouldBe(expected: sum,
                customMessage: "this file never changes, and a new format gets a file of its own");
    }

    /// <summary>Gets the header of a kept file. The check of the game finds nothing wrong with the file.</summary>
    internal static SaveHeader Header(byte[] file)
    {
        (SaveHeader? found, SaveReason reason) = SaveContainer.Check(file: file, conversions: SaveConversions.Shipped);
        reason.ShouldBe(expected: SaveReason.None);
        return found.ShouldNotBeNull();
    }

    /// <summary>Gets the version that stands in the run part of the file itself, before any conversion.</summary>
    internal static int Version(byte[] file)
    {
        using var body = JsonDocument.Parse(utf8Json: SaveFileTests.Unpacked(packed: SaveFileTests.Parts(file: file)
                .packed));
        return body.RootElement.GetProperty(propertyName: "run").GetProperty(propertyName: "Version").GetInt32();
    }

    /// <summary>Reads a file with the conversions of the game.</summary>
    internal static SavedRun Read(byte[] file)
    {
        return SaveContainer.Read(file: file, conversions: SaveConversions.Shipped);
    }

    /// <summary>Opens the run as the player who hosted it.</summary>
    internal static FoundationSession Open(SavedRun saved)
    {
        string player = saved.Run.Participants.Single(predicate: row => StringComparer.Ordinal.Equals(
                x: row.BindingId, y: "local")).PlayerId;
        return RunResume.Open(saved: saved, sessionId: "kept-save", playerId: player, actorId: "actor", label: "Host");
    }

    /// <summary>Takes the present moment of an opened run as the content of its next save.</summary>
    internal static SavedRun Pin(FoundationSession session, RunSettings settings)
    {
        return RunPin.Take(session: session).ShouldNotBeNull().Build(settings: settings);
    }

    /// <summary>Saves a run in the present format and reads that file.</summary>
    internal static SavedRun Written(SaveHeader header, SavedRun run)
    {
        return Read(file: SaveContainer.Write(header: header, run: run));
    }

    /// <summary>Gets which survivor the run remembers for which player, in a fixed order.</summary>
    internal static string[] Links(SavedRun saved)
    {
        return [.. saved.Run.Links.Select(selector: row => row.PlayerId + " " + row.SurvivorId).Order(
                comparer: StringComparer.Ordinal)];
    }

    /// <summary>Proves that one changed byte in the body is found, so the other tests of the file can fail.</summary>
    internal static void ChangedIsRefused(byte[] file)
    {
        file[^(SaveFileTests.Parts(file: file).packed.Length / 2)] ^= 1;
        SaveContainer.Check(file: file).reason.ShouldBe(expected: SaveReason.Changed);
        Should.Throw<SaveException>(actual: () => Read(file: file)).Reason.ShouldBe(expected: SaveReason.Changed);
    }
}
