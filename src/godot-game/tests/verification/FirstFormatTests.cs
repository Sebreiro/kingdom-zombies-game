using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the first save opens (D-06). The game itself wrote the tracked file at the first dawn of a LAN run with
/// four players and changed run settings. Every later release must open it too.
/// </summary>
[Trait("Tier", "1")]
public sealed class FirstFormatTests
{
    /// <summary>
    /// The file has the bytes that the game wrote. Nobody may ever write it again, also not to get a red test green: a
    /// release that cannot open it cannot open the saves of the players. A new format gets a second file beside it.
    /// </summary>
    [Fact]
    public void FirstFormat_File_IsUnchanged()
    {
        Convert.ToHexStringLower(inArray: SHA256.HashData(source: Saved())).ShouldBe(
                expected: "38dc578c48a80da9e89a045abcd2f5e64695d250a583f6dae9a3eaa54b39ce43",
                customMessage: "this file never changes, and a new format gets a second file");
    }

    /// <summary>The list shows the facts of the file, and its run part has the first inner version.</summary>
    [Fact]
    public void FirstFormat_Check_HasItsHeader()
    {
        byte[] file = Saved();
        (SaveHeader? found, SaveReason reason) = SaveContainer.Check(file: file, conversions: SaveConversions.Shipped);
        reason.ShouldBe(expected: SaveReason.None);
        SaveHeader header = found.ShouldNotBeNull();
        (header.Format, header.Compatibility, header.Release).ShouldBe(expected: (1, 1, "0.1.0"));
        (header.RunId, header.RunName).ShouldBe(expected: ("e9534805578e440f920336c564a4d487", "Case camp"));
        (header.Kind, header.Sequence, header.Day).ShouldBe(expected: (SaveKind.Dawn, 1, 2));
        using var body = JsonDocument.Parse(utf8Json: SaveFileTests.Unpacked(packed: SaveFileTests.Parts(file: file)
                .packed));
        body.RootElement.GetProperty(propertyName: "run").GetProperty(propertyName: "Version").GetInt32()
                .ShouldBe(expected: 3);
    }

    /// <summary>The run opens for its host and has the saved people, goods and known ground.</summary>
    [Fact]
    public void FirstFormat_Read_OpensTheRun()
    {
        SavedRun saved = Read(file: Saved());
        saved.Settings.ShouldBe(expected: _settings);
        Facts(session: Open(saved: saved)).ShouldBe(expected: _facts);
    }

    /// <summary>The opened run is saved in the present format and opened once more. It is still the same run.</summary>
    [Fact]
    public void FirstFormat_Write_ReadsAgain()
    {
        SavedRun saved = Read(file: Saved());
        SaveHeader header = SaveContainer.Check(file: Saved()).header.ShouldNotBeNull();
        SavedRun pinned = RunPin.Take(session: Open(saved: saved)).ShouldNotBeNull().Build(settings: saved.Settings);
        SavedRun again = Read(file: SaveContainer.Write(header: header, run: pinned));
        again.Settings.ShouldBe(expected: _settings);
        Facts(session: Open(saved: again)).ShouldBe(expected: _facts);
    }

    /// <summary>One changed byte in the body is found, so the other tests can fail.</summary>
    [Fact]
    public void FirstFormat_Changed_IsRefused()
    {
        byte[] file = Saved();
        file[^(SaveFileTests.Parts(file: file).packed.Length / 2)] ^= 1;
        SaveContainer.Check(file: file).reason.ShouldBe(expected: SaveReason.Changed);
        Should.Throw<SaveException>(actual: () => Read(file: file)).Reason.ShouldBe(expected: SaveReason.Changed);
    }

    private const string Name = "src/godot-game/tests/verification/saves/first-format.kzsave";
    private const string Host = "local";

    /// <summary>The day, the living survivors, the rows of the stash, the known ground and the player links.</summary>
    private static readonly (int day, int living, int stash, long explored, int links) _facts = (2, 6, 141, 74_118, 3);

    /// <summary>The settings that the host typed. None of them is the shipped one.</summary>
    private static readonly RunSettings _settings = new()
    {
        StartNight = 3,
        DaySeconds = 540,
        NightSeconds = 240,
        StageDays = 4,
        NightWavePercent = 90,
        RetaliationPercent = 120,
    };

    private static byte[] Saved()
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: Name));
    }

    private static SavedRun Read(byte[] file)
    {
        return SaveContainer.Read(file: file, conversions: SaveConversions.Shipped);
    }

    /// <summary>Opens the run as the player who hosted it.</summary>
    private static FoundationSession Open(SavedRun saved)
    {
        string player = saved.Run.Participants.Single(predicate: row => StringComparer.Ordinal.Equals(
                x: row.BindingId, y: Host)).PlayerId;
        return RunResume.Open(saved: saved, sessionId: "first-format", playerId: player, actorId: "actor",
                label: "Host");
    }

    private static (int day, int living, int stash, long explored, int links) Facts(FoundationSession session)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        return (root.Camp.Clock.Day, root.Population.Survivors.Count(predicate: row => row.EligibleForControl),
                session.Inventory.InStash.Length,
                root.Campaign.Explored.Sum(selector: span => span.To - span.From),
                session.Persistence.Links.Capture().Length);
    }
}
