using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves which arrows stay stuck, for how long and how they move.</summary>
[Trait("Tier", "1")]
public sealed class StuckArrowsTests
{
    /// <summary>
    /// An impact in the ground or a structure stays once, also after the host stopped publishing it; a hit body
    /// leaves nothing.
    /// </summary>
    [Fact]
    public void Follow_Impacts_StickOnce()
    {
        var stuck = new StuckArrows();
        stuck.Follow(frame: Frame(elapsed: 1000), now: 50_000);
        stuck.Current.ShouldBeEmpty();
        EquipmentProjectionImpact ground = Impact(id: 4, time: 1990);
        EquipmentProjectionImpact wall = Impact(id: 5, time: 1995, kind: "Defense", target: "left.wall.1");
        EquipmentProjectionFrame frame = Frame(elapsed: 2000, ground, Impact(id: 6, time: 1996, kind: "Survivor"),
                Impact(id: 7, time: 1997, kind: "Wildlife"), wall);
        stuck.Follow(frame: frame, now: 51_000);
        stuck.Follow(frame: frame, now: 51_016);
        stuck.Follow(frame: Frame(elapsed: 6000), now: 55_000);
        stuck.Current.Select(selector: arrow => arrow.Impact).ShouldBe(expected: [ground, wall]);
        stuck.Follow(frame: Frame(elapsed: 13_980), now: 62_989);
        stuck.Current.Count.ShouldBe(expected: 2);
        stuck.Follow(frame: Frame(elapsed: 13_991), now: 62_990);
        stuck.Current.Select(selector: arrow => arrow.Impact).ShouldBe(expected: [wall]);
        stuck.Follow(frame: Frame(elapsed: 13_996), now: 62_995);
        stuck.Current.ShouldBeEmpty();
    }

    /// <summary>A spit that ends in the ground or in a wall leaves no arrow there; an arrow beside it does.</summary>
    [Fact]
    public void Spit_IsNoArrow()
    {
        var stuck = new StuckArrows();
        stuck.Follow(frame: Frame(elapsed: 1000), now: 0);
        EquipmentProjectionImpact arrow = Impact(id: 3, time: 1990);
        stuck.Follow(frame: Frame(elapsed: 2000, Impact(id: 1, time: 1980) with { Type = "Spit" },
                Impact(id: 2, time: 1985, kind: "Defense", target: "left.wall.1") with { Type = "Spit" }, arrow),
                now: 1000);
        stuck.Current.Select(selector: item => item.Impact).ShouldBe(expected: [arrow]);
    }

    /// <summary>A player who joins sees the arrows of the last seconds at rest; later ones quiver.</summary>
    [Fact]
    public void Follow_FirstFrame_ShowsArrowsAtRest()
    {
        var stuck = new StuckArrows();
        EquipmentProjectionImpact old = Impact(id: 1, time: 9900);
        stuck.Follow(frame: Frame(elapsed: 10_000, old), now: 0);
        StuckArrow resting = stuck.Current.Single();
        (resting.StrikesAt, resting.EndsAt).ShouldBe(expected: (null, StuckArrow.VisibleMilliseconds - 100));
        stuck.Follow(frame: Frame(elapsed: 10_100, old, Impact(id: 2, time: 10_090), Impact(id: 3, time: 9000)),
                now: 100);
        stuck.Current.Select(selector: arrow => arrow.StrikesAt).ShouldBe(expected: [null, 100, null]);
    }

    /// <summary>Another run counts its arrows anew, so nothing of the old one stays.</summary>
    [Fact]
    public void Follow_NewRun_StartsWithoutArrows()
    {
        var stuck = new StuckArrows();
        stuck.Follow(frame: Frame(elapsed: 9000), now: 0);
        stuck.Follow(frame: Frame(elapsed: 9100, Impact(id: 1, time: 9090), Impact(id: 2, time: 9095)), now: 100);
        EquipmentProjectionImpact renewed = Impact(id: 1, time: 10);
        stuck.Follow(frame: Frame(elapsed: 50, renewed), now: 200);
        StuckArrow arrow = stuck.Current.Single();
        (arrow.Impact, arrow.StrikesAt).ShouldBe(expected: (renewed, null));
    }

    /// <summary>The number of arrows is bounded, and the oldest go first and do not come back.</summary>
    [Fact]
    public void Follow_ManyImpacts_KeepsTheNewest()
    {
        var stuck = new StuckArrows();
        for (int id = 1; id <= StuckArrows.Capacity + 5; id++)
        {
            EquipmentProjectionImpact[] published = [.. Enumerable.Range(start: Math.Max(val1: 1, val2: id - 23),
                    count: Math.Min(val1: 24, val2: id)).Select(selector: each => Impact(id: each, time: each))];
            stuck.Follow(frame: Frame(elapsed: id, impacts: published), now: id);
        }

        stuck.Current.Select(selector: arrow => arrow.Impact.Id).ShouldBe(expected:
                Enumerable.Range(start: 6, count: StuckArrows.Capacity).Select(selector: id => (long)id));
    }

    /// <summary>The arrow keeps the tilt of its flight, swings around it for a moment and fades at its end.</summary>
    [Fact]
    public void Arrow_Time_QuiversRestsAndFades()
    {
        var arrow = new StuckArrow(impact: Impact(id: 1, time: 0), endsAt: 12_000, strikesAt: 0);
        double still = Math.Atan2(y: 6, x: 25);
        double[] swings = [.. Enumerable.Range(start: 0, count: 250).Select(selector: now =>
                (arrow.Rotation(now: now) - still) * 180 / Math.PI)];
        swings[0].ShouldBe(expected: 0, tolerance: 0.0001);
        swings.Max().ShouldBeInRange(from: 6, to: StuckArrow.QuiverDegrees);
        swings.Min().ShouldBeInRange(from: -StuckArrow.QuiverDegrees, to: -4);
        swings[125..].Max(selector: Math.Abs).ShouldBeLessThan(expected: 2.5);
        arrow.Rotation(now: 250).ShouldBe(expected: still);
        new StuckArrow(impact: Impact(id: 1, time: 0), endsAt: 12_000, strikesAt: null).Rotation(now: 20)
                .ShouldBe(expected: still);
        arrow.Opacity(now: 0).ShouldBe(expected: 1);
        arrow.Opacity(now: 10_500).ShouldBe(expected: 1);
        arrow.Opacity(now: 11_250).ShouldBe(expected: 0.5);
        arrow.Opacity(now: 12_000).ShouldBe(expected: 0);
    }

    /// <summary>A structure that falls takes its arrows with it; arrows in the ground stay.</summary>
    [Fact]
    public void Release_FallenStructure_LetsItsArrowsGo()
    {
        var stuck = new StuckArrows();
        stuck.Follow(frame: Frame(elapsed: 100, Impact(id: 1, time: 90), Impact(id: 2, time: 91, kind: "Defense",
                target: "left.wall.1"), Impact(id: 3, time: 92, kind: "Defense", target: "right.wall.1")), now: 0);
        stuck.Release(world: World(leftLiving: true));
        stuck.Current.Count.ShouldBe(expected: 3);
        stuck.Release(world: World(leftLiving: false));
        stuck.Current.Select(selector: arrow => arrow.Impact.Id).ShouldBe(expected: [1L, 3L]);
        stuck.Release(world: JsonSerializer.SerializeToElement(value: new { }));
        stuck.Current.Count.ShouldBe(expected: 2);
    }

    private static JsonElement World(bool leftLiving)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Defenses = new[]
            {
                new { Id = "left.wall.1", Living = leftLiving },
                new { Id = "right.wall.1", Living = true },
            },
        });
    }

    private static EquipmentProjectionImpact Impact(long id, double time, string kind = "Terrain",
            string target = "ground")
    {
        return new EquipmentProjectionImpact(id: id, at: (id * 1000, 0), velocity: (25, -6), kind: kind, target: target,
                time: time);
    }

    private static EquipmentProjectionFrame Frame(long elapsed, params EquipmentProjectionImpact[] impacts)
    {
        return new EquipmentProjectionFrame(revision: elapsed, elapsed: elapsed, origin: 0, ground: 0, actors: [],
                corpses: [], arrows: [], impacts: [.. impacts]);
    }
}
