using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the first save opens (D-06). The game itself wrote the tracked file at the first dawn of a LAN run with
/// four players and changed run settings. Every later release must open it too. Nobody fought in this run;
/// <see cref="FirstFormatFightTests"/> has the kept save of a fight.
/// </summary>
[Trait("Tier", "1")]
public sealed class FirstFormatTests
{
    /// <summary>
    /// The file has the bytes that the game wrote. Nobody may ever write it again, also not to get a red test green: a
    /// release that cannot open it cannot open the saves of the players. A new format gets a file of its own.
    /// </summary>
    [Fact]
    public void FirstFormat_File_IsUnchanged()
    {
        KeptSave.IsUnchanged(name: Name, sum: "38dc578c48a80da9e89a045abcd2f5e64695d250a583f6dae9a3eaa54b39ce43");
    }

    /// <summary>The list shows the facts of the file, and its run part has the first inner version.</summary>
    [Fact]
    public void FirstFormat_Check_HasItsHeader()
    {
        byte[] file = KeptSave.Bytes(name: Name);
        SaveHeader header = KeptSave.Header(file: file);
        (header.Format, header.Compatibility, header.Release).ShouldBe(expected: (1, 1, "0.1.0"));
        (header.RunId, header.RunName).ShouldBe(expected: ("e9534805578e440f920336c564a4d487", "Case camp"));
        (header.Kind, header.Sequence, header.Day).ShouldBe(expected: (SaveKind.Dawn, 1, 2));
        (header.Night, header.Victory).ShouldBe(expected: (false, false));
        (header.Elapsed, header.SavedAt).ShouldBe(expected: (780_115, 1_798_764_272));
        KeptSave.Version(file: file).ShouldBe(expected: 3);
    }

    /// <summary>
    /// The run opens for its host and has the saved people, goods and known ground. The links are asked of the file
    /// too: all guests of this run still take part, so a run that lost its links would make the same ones again.
    /// </summary>
    [Fact]
    public void FirstFormat_Read_OpensTheRun()
    {
        SavedRun saved = KeptSave.Read(file: KeptSave.Bytes(name: Name));
        saved.Settings.ShouldBe(expected: _settings);
        KeptSave.Links(saved: saved).ShouldBe(expected: _links);
        FoundationSession session = KeptSave.Open(saved: saved);
        Facts(session: session).ShouldBe(expected: _facts);
        KeptSave.Links(saved: KeptSave.Pin(session: session, settings: saved.Settings)).ShouldBe(expected: _links);
    }

    /// <summary>The opened run is saved in the present format and opened once more. It is still the same run.</summary>
    [Fact]
    public void FirstFormat_Write_ReadsAgain()
    {
        byte[] file = KeptSave.Bytes(name: Name);
        SavedRun saved = KeptSave.Read(file: file);
        SavedRun again = KeptSave.Written(header: KeptSave.Header(file: file), run: KeptSave.Pin(
                session: KeptSave.Open(saved: saved), settings: saved.Settings));
        again.Settings.ShouldBe(expected: _settings);
        KeptSave.Links(saved: again).ShouldBe(expected: _links);
        Facts(session: KeptSave.Open(saved: again)).ShouldBe(expected: _facts);
    }

    /// <summary>One changed byte in the body is found, so the other tests can fail.</summary>
    [Fact]
    public void FirstFormat_Changed_IsRefused()
    {
        KeptSave.ChangedIsRefused(file: KeptSave.Bytes(name: Name));
    }

    private const string Name = "first-format.kzsave";

    /// <summary>The day, the living survivors, the rows of the stash, the known ground and the player links.</summary>
    private static readonly (int day, int living, int stash, long explored, int links) _facts = (2, 6, 141, 74_118, 3);

    /// <summary>The players of the three guests, each with the survivor that it had.</summary>
    private static readonly string[] _links =
    [
        "297b54d4278e760cc0fb56ff2523aa00 survivor-05",
        "56e5880fad10a5a0626fdcdaf0e4479b survivor-06",
        "90a0f373f27765c750193d8824714356 survivor-03",
    ];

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

    private static (int day, int living, int stash, long explored, int links) Facts(FoundationSession session)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        return (root.Camp.Clock.Day, root.Population.Survivors.Count(predicate: row => row.EligibleForControl),
                session.Inventory.InStash.Length,
                root.Campaign.Explored.Sum(selector: span => span.To - span.From),
                session.Persistence.Links.Capture().Length);
    }
}
