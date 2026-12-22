using System.IO;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the packaged texts of the campaign: map, rally point, clock, outcomes and activities (D-10 to D-12).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignHudTests
{
    /// <summary>A squad of one is one warrior; every other number has the plural, in both catalogs.</summary>
    [Fact]
    public void CampaignRally_SquadOut_UsesTheSingularForOne()
    {
        FoundationCampCopy english = English();
        FoundationCampCopy expanded = Expanded();
        (long Count, string Expected)[] forms =
        [
            (0, "Squad out: 0 warriors"), (1, "Squad out: 1 warrior"), (2, "Squad out: 2 warriors"),
            (8, "Squad out: 8 warriors"),
        ];
        foreach ((long count, string expected) in forms)
        {
            var squad = CampCopyArgument.Integer(name: "count", value: count);
            english.Format(id: "campaign.rally.out", arguments: [squad]).ShouldBe(expected: expected);
            string longer = expanded.Format(id: "campaign.rally.out", arguments: [squad]);
            longer.ShouldStartWith(expected: expected);
            longer.Length.ShouldBeGreaterThanOrEqualTo(expected: expected.Length * 2);
        }
    }

    private static FoundationCampCopy English()
    {
        return FoundationCampCopy.Parse(catalog: Packaged(file: "en.json"), catalogId: "TXT-01");
    }

    private static FoundationCampCopy Expanded()
    {
        return FoundationCampCopy.Parse(catalog: Packaged(file: "expanded.json"), catalogId: "TXT-02");
    }

    private static byte[] Packaged(string file)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/" + file));
    }
}
