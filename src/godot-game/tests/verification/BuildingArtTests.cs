using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the packaged pictures of the barracks, the sawmill and the workshop (specification 17.9): each level has all
/// its states, every picture stands on the ground, and a working sawmill plays eight frames in 800 ms. The refusals of
/// a wrong document are in <see cref="BuildingArtReaderTests"/>. How a building chooses a picture by its health is in
/// <see cref="CampWorldCueTests.WorldArt_Structures_SelectTierStatePart"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class BuildingArtTests
{
    /// <summary>
    /// The pack has exactly the parts that the game can show: six states for each of the seven levels, one marker for
    /// each kind and eight working frames for each level of the sawmill. That is 69 parts.
    /// </summary>
    [Fact]
    public void Pack_HasExactlyThePartsOfTheGame()
    {
        CampArtCatalog art = CampWorldCueTests.Packaged();
        var keys = new List<string>();
        foreach ((string kind, int levels) in _kinds)
        {
            keys.Add(item: "site-" + kind);
            foreach (string level in Enumerable.Range(start: 1, count: levels).Select(selector: number =>
                    Invariant(text: $"{kind}-{number}")))
            {
                keys.AddRange(collection: ((string[])["", "-damage-light", "-damage-heavy", "-destroyed", "-frame",
                    "-frame-damaged"]).Select(selector: state => level + state));
                keys.AddRange(collection: Enumerable.Range(start: 0, count: kind is "sawmill" ? 8 : 0)
                        .Select(selector: frame => Invariant(text: $"{level}-working-{frame}")));
            }
        }

        keys.Count.ShouldBe(expected: 69);
        Parts(art: art).Keys.Order(comparer: StringComparer.Ordinal).ShouldBe(expected: keys.Order(
                comparer: StringComparer.Ordinal));
    }

    /// <summary>
    /// A picture has the size of its level in every state, and its anchor is the middle of its lower edge, so the
    /// building stands on the ground in the middle of its site. The pack is drawn at half of its size.
    /// </summary>
    [Theory]
    [InlineData("barracks-1", 52, 50, 16)]
    [InlineData("barracks-2", 60, 54, 20)]
    [InlineData("barracks-3", 64, 60, 24)]
    [InlineData("sawmill-1", 54, 40, 16)]
    [InlineData("sawmill-2", 58, 46, 20)]
    [InlineData("sawmill-3", 58, 56, 24)]
    [InlineData("workshop-1", 60, 50, 22)]
    public void Picture_HasTheSizeOfItsLevelAndStandsOnTheGround(string level, int width, int height, int ruin)
    {
        CampArtCatalog art = CampWorldCueTests.Packaged();
        foreach (string state in (string[])["", "-damage-light", "-damage-heavy", "-frame", "-frame-damaged"])
        {
            Placed(art: art, key: level + state).ShouldBe(expected: (width, height, width / 2, height),
                    customMessage: state);
            CampArtScale.Of(pack: CampBuildingArt.Pack, key: level + state).ShouldBe(expected: 0.5);
        }

        Placed(art: art, key: level + "-destroyed").ShouldBe(expected: (width, ruin, width / 2, ruin));
    }

    /// <summary>The marker of a site stands on the ground like the building.</summary>
    [Theory]
    [InlineData("site-barracks", 52, 18)]
    [InlineData("site-sawmill", 54, 16)]
    [InlineData("site-workshop", 60, 20)]
    public void Marker_StandsOnTheGround(string key, int width, int height)
    {
        Placed(art: CampWorldCueTests.Packaged(), key: key).ShouldBe(expected: (width, height, width / 2, height));
    }

    /// <summary>
    /// The eight working frames of a level have one size and one anchor, so the saw does not jump. They lie inside the
    /// picture of the level and end at the ground.
    /// </summary>
    [Theory]
    [InlineData(1, 26, 30, 23)]
    [InlineData(2, 28, 32, 25)]
    [InlineData(3, 28, 34, 23)]
    public void WorkingFrames_CoverThePlaceOfTheSaw(int level, int width, int height, int anchor)
    {
        CampArtCatalog art = CampWorldCueTests.Packaged();
        string sawmill = Invariant(text: $"sawmill-{level}");
        (int full, int top, int middle, int _) = Placed(art: art, key: sawmill);
        ImmutableArray<string> frames = art.Buildings.ShouldNotBeNull().WorkingFrames[("sawmill", level)];
        frames.ShouldBe(expected: Enumerable.Range(start: 0, count: 8).Select(selector: frame =>
                Invariant(text: $"{sawmill}-working-{frame}")));
        foreach (string frame in frames)
        {
            Placed(art: art, key: frame).ShouldBe(expected: (width, height, anchor, height), customMessage: frame);
        }

        anchor.ShouldBeLessThanOrEqualTo(expected: middle);
        (width - anchor).ShouldBeLessThanOrEqualTo(expected: full - middle);
        height.ShouldBeLessThanOrEqualTo(expected: top);
    }

    /// <summary>No two pictures share a place on the sheet, so none shows a piece of another one.</summary>
    [Fact]
    public void Sheet_PicturesDoNotOverlap()
    {
        KeyValuePair<string, Rect>[] parts = [.. Parts(art: CampWorldCueTests.Packaged())];
        for (int first = 0; first < parts.Length; first++)
        {
            for (int second = first + 1; second < parts.Length; second++)
            {
                parts[first].Value.Intersects(other: parts[second].Value).ShouldBeFalse(
                        customMessage: parts[first].Key + " " + parts[second].Key);
            }
        }
    }

    /// <summary>
    /// The frame of a working sawmill is the place of the world clock in a cycle of 800 ms, 100 ms for each. So every
    /// player sees the same frame. Before the start of the clock it is the first one.
    /// </summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(99, 0)]
    [InlineData(100, 1)]
    [InlineData(400, 4)]
    [InlineData(799, 7)]
    [InlineData(800, 0)]
    [InlineData(80_000_350, 3)]
    [InlineData(-5, 0)]
    public void WorkingFrame_FollowsTheWorldClock(long elapsed, int frame)
    {
        CampBuildingArt art = CampWorldCueTests.Packaged().Buildings.ShouldNotBeNull();
        for (int level = 1; level <= 3; level++)
        {
            CampArtPart part = art.Working(site: Site(kind: "Sawmill", tier: level), working: true, elapsed: elapsed)
                    .ShouldNotBeNull();
            (part.Pack, part.Key, part.Scaffold).ShouldBe(expected: ("camp-buildings",
                    Invariant(text: $"sawmill-{level}-working-{frame}"), false));
        }
    }

    /// <summary>
    /// Only a finished sawmill that works has a working frame. During an upgrade it has the frame of the old level.
    /// </summary>
    [Fact]
    public void WorkingFrame_IsOnlyForAWorkingSawmill()
    {
        CampBuildingArt art = CampWorldCueTests.Packaged().Buildings.ShouldNotBeNull();
        art.Working(site: Site(kind: "Sawmill", tier: 1), working: false, elapsed: 0).ShouldBeNull();
        foreach (string state in (string[])["Unbuilt", "Frame", "Destroyed"])
        {
            art.Working(site: Site(kind: "Sawmill", tier: 1, state: state), working: true, elapsed: 0)
                    .ShouldBeNull(customMessage: state);
        }

        foreach (string kind in (string[])["Barracks", "Workshop", "Main", "Wall"])
        {
            art.Working(site: Site(kind: kind, tier: 1), working: true, elapsed: 0).ShouldBeNull(customMessage: kind);
        }

        art.Working(site: Site(kind: "Sawmill", tier: 1, order: "Upgrade", target: 2), working: true, elapsed: 0)
                .ShouldNotBeNull().Key.ShouldBe(expected: "sawmill-1-working-0");
    }

    /// <summary>
    /// Every level of each kind has its picture, with the scaffold only during an upgrade or a repair. A frame shows
    /// the level that is being built, a level that the pack does not have shows nothing, and the pack has no picture
    /// for the other structures.
    /// </summary>
    [Fact]
    public void Structure_EveryLevel_HasItsPicture()
    {
        CampBuildingArt art = CampWorldCueTests.Packaged().Buildings.ShouldNotBeNull();
        foreach ((string kind, int levels) in _kinds)
        {
            string name = char.ToUpperInvariant(c: kind[0]) + kind[1..];
            for (int level = 1; level <= levels; level++)
            {
                string key = Invariant(text: $"{kind}-{level}");
                foreach ((string? order, bool scaffold) in new[]
                        { ((string?)null, false), ("Upgrade", true), ("Repair", true) })
                {
                    CampArtPart part = art.Structure(site: Site(kind: name, tier: level, order: order))
                            .ShouldNotBeNull(customMessage: key);
                    (part.Key, part.Scaffold).ShouldBe(expected: (key, scaffold), customMessage: order);
                }

                art.Structure(site: Site(kind: name, tier: 0, state: "Frame", order: "Construction", target: level))
                        .ShouldNotBeNull().Key.ShouldBe(expected: key + "-frame");
                art.Structure(site: Site(kind: name, tier: level, state: "Destroyed")).ShouldNotBeNull().Key
                        .ShouldBe(expected: key + "-destroyed");
            }

            art.Structure(site: Site(kind: name, tier: levels + 1)).ShouldBeNull(customMessage: name);
        }

        foreach (string kind in (string[])["Main", "Wall", "Tower", "Clearing"])
        {
            art.Structure(site: Site(kind: kind, tier: 1)).ShouldBeNull(customMessage: kind);
        }
    }

    private static readonly ImmutableArray<(string kind, int levels)> _kinds =
            [("barracks", 3), ("sawmill", 3), ("workshop", 1)];

    private static Dictionary<string, Rect> Parts(CampArtCatalog art)
    {
        return art.Model.Rects.Where(predicate: row => row.Key.Pack is CampBuildingArt.Pack).ToDictionary(
                keySelector: row => row.Key.Key, elementSelector: row => row.Value, comparer: StringComparer.Ordinal);
    }

    private static (int width, int height, int x, int y) Placed(CampArtCatalog art, string key)
    {
        Rect rect = art.Region(pack: CampBuildingArt.Pack, key: key).ShouldNotBeNull(customMessage: key);
        (int x, int y) = art.Buildings.ShouldNotBeNull().Anchors[key];
        return (rect.Width, rect.Height, x, y);
    }

    private static CampCueSite Site(string kind, int tier, string state = "Completed", string? order = null,
            int? target = null)
    {
        return new CampCueSite(id: "site", kind: kind, side: "Left", x: 0, tier: tier, state: state, health: 1000,
                maximum: 1000, order: order, orderTier: target, workDone: 0, workTotal: 20, workers: 0, waiting: null);
    }

    private static string Invariant(FormattableString text)
    {
        return FormattableString.Invariant(formattable: text);
    }
}
