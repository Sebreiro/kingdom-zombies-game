using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which effect pictures show for a drawn state and a time: the spit in flight, its splash, and the burst and
/// the stain of a bloater.
/// </summary>
[Trait("Tier", "1")]
public sealed class EffectLedgerTests
{
    /// <summary>
    /// A row of the public world becomes one picture at the place of the spit, whose number is not the one of the
    /// arrow beside it. The arrow gives none.
    /// </summary>
    [Fact]
    public void EffectTracer_SpitRow_ShowsOnePictureAtItsPlace()
    {
        using var world = JsonDocument.Parse(json: """
                {"Elapsed":2000,"OriginX":8000,"Ground":0,"Actors":[],"Hostiles":[],"Corpses":[],"Bodies":[],
                "Arrows":[{"Id":3,"X":9000,"Y":1400,"VelocityX":25,"VelocityY":1}],
                "Spits":[{"Id":7,"X":19201.436,"Y":1552.086,"VelocityX":-7.986,"VelocityY":-0.479}],"Impacts":[]}
                """);
        var frame = new CampaignViewFrame
        {
            Equipment = FoundationEquipmentProjection.Read(revision: 1, world: world.RootElement),
            Elapsed = 2000,
        };
        EffectSource source = EffectLedger.Read(frame: frame).ShouldHaveSingleItem();
        (source.Kind, source.Id, source.X, source.Y).ShouldBe(expected: (EffectKind.Spit, "7", 19201.436, 1552.086));
        EffectPicture picture = Show(frame: frame).ShouldHaveSingleItem();
        (picture.Kind, picture.Id, picture.X, picture.Y, picture.Alpha).ShouldBe(expected: (EffectKind.Spit, "7",
                19201.436, 1552.086, 1));
        EffectLedger.Read(frame: new CampaignViewFrame { Elapsed = 2000 }).ShouldBeEmpty(
                customMessage: "nothing is drawn before the first state");
    }

    /// <summary>The angles count clockwise on the screen, so a rising spit has a negative one.</summary>
    [Fact]
    public void Spit_Flight_TurnsAlongItsVelocity()
    {
        (double X, double Y, double Angle)[] flights = [(1000, 0, 0), (0, 1000, -Math.PI / 2), (0, -1000, Math.PI / 2)];
        foreach ((double x, double y, double angle) in flights)
        {
            Show(frame: Frame(elapsed: 0, arrows: [Spit(id: 1, velocity: (x, y))])).ShouldHaveSingleItem().Rotation
                    .ShouldBe(expected: angle, tolerance: 1e-9);
        }

        double back = Show(frame: Frame(elapsed: 0, arrows: [Spit(id: 1, velocity: (-1000, 0))]))
                .ShouldHaveSingleItem().Rotation;
        Math.Abs(value: back).ShouldBe(expected: Math.PI, tolerance: 1e-9);
    }

    /// <summary>The eight pictures of the spit follow the game time and start again after one second.</summary>
    [Fact]
    public void Spit_Frames_FollowTheGameTime()
    {
        new[] { 0L, 124, 125, 999, 1000 }.Select(selector: elapsed => Show(frame: Frame(elapsed: elapsed,
                arrows: [Spit(id: 1)])).ShouldHaveSingleItem().Frame).ShouldBe(expected: [0, 0, 1, 7, 0]);
    }

    /// <summary>A spit shows no longer than its row.</summary>
    [Fact]
    public void Spit_RowGone_ShowsNothing()
    {
        Show(frame: Frame(elapsed: 100, arrows: [Spit(id: 1), Spit(id: 2)])).Select(selector: picture => picture.Id)
                .ShouldBe(expected: ["1", "2"]);
        Show(frame: Frame(elapsed: 116, arrows: [Spit(id: 2)])).ShouldHaveSingleItem().Id.ShouldBe(expected: "2");
        Show(frame: Frame(elapsed: 132)).ShouldBeEmpty();
    }

    /// <summary>A place or a velocity that is no number gives nothing to draw.</summary>
    [Fact]
    public void Read_BrokenNumber_GivesNoSource()
    {
        foreach (double broken in new[] { double.NaN, double.PositiveInfinity })
        {
            EffectLedger.Read(frame: Frame(elapsed: 100, arrows: [Spit(id: 1), Spit(id: 2, x: broken),
                Spit(id: 3, velocity: (broken, 0)), Spit(id: 4, velocity: (0, broken))]))
                    .Select(selector: source => source.Id).ShouldBe(expected: ["1"]);
        }
    }

    private static ImmutableArray<EffectPicture> Show(CampaignViewFrame frame)
    {
        return EffectLedger.Show(sources: EffectLedger.Read(frame: frame), elapsed: frame.Elapsed);
    }

    private static CampaignViewFrame Frame(long elapsed, EquipmentProjectionArrow[]? arrows = null,
            EquipmentProjectionImpact[]? impacts = null, EquipmentProjectionSubject[]? corpses = null)
    {
        return View(drawn: State(elapsed: elapsed, arrows: arrows, impacts: impacts, corpses: corpses));
    }

    /// <summary>Gets what a view reads when this state is drawn, as RootCampaign fills it.</summary>
    private static CampaignViewFrame View(EquipmentProjectionFrame drawn)
    {
        return new CampaignViewFrame { Equipment = drawn, Elapsed = drawn.Elapsed };
    }

    private static EquipmentProjectionFrame State(long elapsed, EquipmentProjectionArrow[]? arrows = null,
            EquipmentProjectionImpact[]? impacts = null, EquipmentProjectionSubject[]? corpses = null)
    {
        return new EquipmentProjectionFrame(revision: elapsed, elapsed: elapsed, origin: 8000, ground: 100,
                actors: [], corpses: [.. corpses ?? []], arrows: [.. arrows ?? []], impacts: [.. impacts ?? []]);
    }

    private static EquipmentProjectionArrow Spit(long id, double x = 0, (double x, double y)? velocity = null)
    {
        return new EquipmentProjectionArrow(id: id, at: (x, 1500), velocity: velocity ?? (8, 0)) { Type = "Spit" };
    }
}
