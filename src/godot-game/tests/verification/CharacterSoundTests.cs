using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Ground;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which sound every action of a character makes and when it starts, and that joining, resyncs and pauses make
/// no burst of old sounds.
/// </summary>
[Trait("Tier", "1")]
public sealed class CharacterSoundTests
{
    /// <summary>Every beat of the drawn motion has its sound, on the surface under the foot.</summary>
    [Theory]
    [InlineData(nameof(RigBeatKind.StepWalk), 0.3, 0, "step.ground.walk")]
    [InlineData(nameof(RigBeatKind.StepRun), 1.0, 0, "step.ground.run")]
    [InlineData(nameof(RigBeatKind.StepBack), 0.2, 0, "step.ground.back")]
    [InlineData(nameof(RigBeatKind.StepWalk), 0.3, 10_000, "step.wood.walk")]
    [InlineData(nameof(RigBeatKind.StepRun), 1.0, 20_000, "step.metal.run")]
    [InlineData(nameof(RigBeatKind.StepWalk), 0.3, 30_000, "step.stone.walk")]
    [InlineData(nameof(RigBeatKind.StepWalk), 0.3, 40_000, "step.ground.walk")]
    [InlineData(nameof(RigBeatKind.Takeoff), 1.0, 0, "jump.takeoff")]
    [InlineData(nameof(RigBeatKind.Land), 0.3, 0, "land.light")]
    [InlineData(nameof(RigBeatKind.Land), 0.9, 0, "land.heavy")]
    [InlineData(nameof(RigBeatKind.Turn), 1.0, 0, "turn.scuff")]
    [InlineData(nameof(RigBeatKind.Skid), 1.0, 0, "turn.skid")]
    public void Beat_OfASurvivor_PlaysItsSoundOnItsSurface(string kind, double strength, double x, string cue)
    {
        using var world = JsonDocument.Parse(json: """
                {"Sites":[
                  {"Id":"main","Kind":"Main","Tier":2,"State":"Completed","X":10000},
                  {"Id":"wall","Kind":"Wall","Tier":3,"State":"Completed","X":20000},
                  {"Id":"ruin","Kind":"Wall","Tier":1,"State":"Destroyed","X":40000}],
                 "Portals":[{"Id":"left","X":30000,"Active":true}],"CampLeft":-5000,"CampRight":25000,
                 "Clock":{"Night":true}}
                """);
        var stage = new SoundStage { Terrain = SoundTerrain.Read(world: world.RootElement) };
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, x: x);
        _ = stage.Play().Play(milliseconds: 1, (SoundStage.Me, Enum.Parse<RigBeatKind>(value: kind),
                strength));
        stage.Take().ShouldContain(expected: cue, comparer: StringComparer.Ordinal);
        stage.Terrain.Night.ShouldBeTrue();
        stage.Terrain.Camp.ShouldBe(expected: (-5_000, 25_000));
        stage.Terrain.Structure(id: "wall").ShouldBe(expected: "metal");
    }

    /// <summary>
    /// Outside every structure a step sounds like the kind of ground the map has there. The ground counts from the
    /// middle of the map, and a structure still comes first.
    /// </summary>
    [Theory]
    [InlineData(0, "step.ground.walk")]
    [InlineData(20_000, "step.grass.walk")]
    [InlineData(50_000, "step.leaves.walk")]
    [InlineData(37_000, "step.gravel.walk")]
    [InlineData(-170_000, "step.mud.walk")]
    [InlineData(-95_000, "step.ash.walk")]
    [InlineData(100_000, "step.stone.walk")]
    [InlineData(-25_000, "step.wood.walk")]
    public void Step_OnTheMap_SoundsLikeTheGroundThere(double x, string cue)
    {
        const double Origin = 500_000;
        using var world = JsonDocument.Parse(json: """
                {"OriginX":500000,"Sites":[
                  {"Id":"wall","Kind":"Wall","Tier":1,"State":"Completed","X":475000}],"Portals":[]}
                """);
        GroundMap ground = GroundReader.Parse(bytes: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game", path3: GroundReader.DocumentPath)));
        var stage = new SoundStage { Terrain = SoundTerrain.Read(world: world.RootElement, ground: ground) };
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, x: Origin + x);
        _ = stage.Play().Play(milliseconds: 1, (SoundStage.Me, RigBeatKind.StepWalk, 0.3));
        stage.Take().ShouldContain(expected: cue, comparer: StringComparer.Ordinal);
    }

    /// <summary>A zombie drags its feet, and armour or a pack rattles instead of plain cloth.</summary>
    [Fact]
    public void Steps_OfAZombieAndOfALoadedSurvivor_SoundDifferent()
    {
        var stage = new SoundStage();
        stage.Actors["z"] = SoundStage.Person(id: "z", hostile: true, body: "CH-03");
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, worn: ["IT-20", "IT-24"]);
        _ = stage.Play();
        for (int step = 0; step < 40; step++)
        {
            _ = stage.Play(milliseconds: 400, ("z", RigBeatKind.StepWalk, 0.3),
                    (SoundStage.Me, RigBeatKind.StepRun, 1));
        }

        string[] zombie = [.. stage.Heard.Where(predicate: item => item.Play.Source is "z").Select(
                selector: item => item.Play.Cue).Distinct(comparer: StringComparer.Ordinal)];
        zombie.ShouldBe(expected: ["zombie.step", "zombie.moan"], ignoreOrder: true);
        string[] own = stage.Take();
        own.Count(predicate: cue => cue is "step.ground.run").ShouldBe(expected: 40);
        own.Count(predicate: cue => cue is "gear.move").ShouldBeInRange(from: 5, to: 25);
        own.Count(predicate: cue => cue is "cloth.move").ShouldBeInRange(from: 1, to: 20);
    }

    /// <summary>A blow is heard when it is drawn to land: the swing first, then the hit, then the cry.</summary>
    [Theory]
    [InlineData("Empty", "swing.fist.", "hit.flesh.fist", 700)]
    [InlineData("IT-03", "swing.knife.right", "hit.flesh.blade", 500)]
    [InlineData("IT-04", "swing.club.right", "hit.flesh.blunt", 900)]
    [InlineData("IT-05", "swing.machete.right", "hit.flesh.blade", 750)]
    [InlineData("IT-06", "swing.bat.right", "hit.flesh.blunt", 1_100)]
    [InlineData("IT-25", "swing.club.right", "hit.flesh.blunt", 800)]
    [InlineData("IT-26", "swing.machete.right", "hit.flesh.blade", 1_000)]
    public void Strike_WithAWeapon_SwingsThenHitsAtTheDrawnContact(string item, string swing, string hit,
            double interval)
    {
        var stage = new SoundStage(seed: 5);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02");
        _ = stage.Play(milliseconds: 200);
        _ = stage.Take();
        double start = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: item, strikeAt: start,
                interval: interval);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02", flinchAt: start);
        _ = stage.Play(milliseconds: interval);
        string full = stage.Heard.Select(selector: heard => heard.Play.Cue).First(predicate: cue =>
                cue.StartsWith(value: "swing.", comparisonType: StringComparison.Ordinal));
        full.ShouldStartWith(expected: swing);
        stage.After(cue: hit, moment: start).ShouldBeInRange(from: 48, to: 66);
        stage.After(cue: full, moment: start).ShouldBeLessThan(expected: 17);
        stage.Heard.First(predicate: heard => string.Equals(a: heard.Play.Cue, b: full,
                comparisonType: StringComparison.Ordinal)).Play.Skip.ShouldBeInRange(from: 0.02, to: 0.13);
        stage.Heard.Count(predicate: heard => string.Equals(a: heard.Play.Cue, b: hit,
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A second hand that joins the blow of the first one adds its own swing and its own hit and repeats nothing. Each
    /// hand is heard once: the right hand at the first contact, and the left hand at the second one unless it struck
    /// first and was heard already.
    /// </summary>
    [Theory]
    [InlineData("right", 16)]
    [InlineData("right", 48)]
    [InlineData("left", 32)]
    public void Strike_JoinedByTheOtherHand_SoundsOncePerHand(string first, int gap)
    {
        var stage = new SoundStage(seed: 5);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02");
        _ = stage.Play(milliseconds: 200);
        _ = stage.Take();
        double start = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-04", strikeAt: start,
                interval: 900, hand: first);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02", flinchAt: start);
        _ = stage.Play(milliseconds: gap);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-04", strikeAt: start,
                interval: 900, hand: "both");
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02",
                flinchAt: start + gap);
        _ = stage.Play(milliseconds: 900 - gap);
        string[] heard = [.. stage.Heard.Select(selector: item => item.Play.Cue)];
        heard.Where(predicate: cue => cue.StartsWith(value: "swing.", comparisonType: StringComparison.Ordinal))
                .ShouldBe(expected: ["swing.club.right", "swing.fist.left"], ignoreOrder: true);
        heard.Count(predicate: cue => cue is "hit.flesh.blunt").ShouldBe(expected: 1);
        heard.Count(predicate: cue => cue is "hit.flesh.fist").ShouldBe(expected: 1);
        stage.After(cue: "hit.flesh.blunt", moment: start).ShouldBeInRange(from: 48, to: 66);
        double second = first is "left" ? 0 : 140;
        stage.After(cue: "hit.flesh.fist", moment: start).ShouldBeInRange(from: 48 + second, to: 66 + second);
    }

    /// <summary>
    /// A zombie that strikes a structure is heard on its boards or plates when its blow lands, once for each blow,
    /// also when the structure falls by it and when the news of the loss comes a little before or after the strike.
    /// </summary>
    [Theory]
    [InlineData(1, "hit.wall.wood", 0, 180, 1_500)]
    [InlineData(3, "hit.wall.metal", 0, 180, 3_600)]
    [InlineData(1, "hit.wall.wood", 0, 0, -3_600)]
    [InlineData(1, "hit.wall.wood", -100, 180, 3_100)]
    [InlineData(3, "hit.wall.metal", 100, 180, 1_500)]
    public void Blow_OnAWall_SoundsLikeItsMaterial(int tier, string cue, int strikeAfter, int health, double x)
    {
        SoundStage stage = AtTheWall(tier: tier, x: x);
        double start = stage.Elapsed + 1 + strikeAfter;
        if (strikeAfter <= 0)
        {
            Swing(stage: stage, start: start, x: x);
        }

        stage.Terrain = Walls(tier: tier, health: health);
        _ = stage.Play(milliseconds: Math.Max(val1: 0, val2: strikeAfter));
        Swing(stage: stage, start: start, x: x);
        _ = stage.Play(milliseconds: 600);
        stage.Heard.Count(predicate: heard => string.Equals(a: heard.Play.Cue, b: cue,
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 1);
        stage.After(cue: cue, moment: start).ShouldBeInRange(from: 0, to: strikeAfter < 0 ? 120
                : strikeAfter > 0 ? 28 : 16);
        stage.Heard.ShouldNotContain(elementPredicate: heard => heard.Play.Cue.StartsWith(value: "hit.flesh",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// A structure stays silent when it is repaired, when an arrow or anything else than a blow takes its health, when
    /// the zombie beside it wounds a survivor instead, and when the zombie is too far away.
    /// </summary>
    [Theory]
    [InlineData(220, true, false, 1_500)]
    [InlineData(180, false, false, 1_500)]
    [InlineData(180, true, true, 1_500)]
    [InlineData(180, true, false, 4_500)]
    public void Wall_WithoutABlow_StaysSilent(int health, bool strikes, bool wounds, double x)
    {
        SoundStage stage = AtTheWall(tier: 1, x: x);
        double start = stage.Elapsed + 1;
        if (strikes)
        {
            Swing(stage: stage, start: start, x: x);
        }

        if (wounds)
        {
            stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: start);
        }

        stage.Terrain = Walls(tier: 1, health: health);
        _ = stage.Play(milliseconds: 600);
        stage.Take().ShouldNotContain(elementPredicate: cue => cue.StartsWith(value: "hit.wall",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// A strike that met a survivor stays with it: a wall that loses health right after is silent, also when another
    /// zombie has wounded the same survivor in between.
    /// </summary>
    [Fact]
    public void Wall_AfterAWoundThatAnotherHides_StaysSilent()
    {
        SoundStage stage = AtTheWall(tier: 1);
        double start = stage.Elapsed + 1;
        Swing(stage: stage, start: start);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: start);
        _ = stage.Play(milliseconds: 100);
        stage.Actors["far"] = SoundStage.Person(id: "far", x: -5_000, hostile: true, body: "CH-02",
                landsAt: stage.Elapsed + 1);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: stage.Elapsed + 1);
        _ = stage.Play(milliseconds: 100);
        stage.Terrain = Walls(tier: 1, health: 180);
        _ = stage.Play(milliseconds: 600);
        stage.Take().ShouldNotContain(elementPredicate: cue => cue.StartsWith(value: "hit.wall",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// A guest can miss the state in which a strike met a survivor, because the next one already shows the wound of
    /// another zombie. The first strike stays with the survivor as well, also when the guest has drawn the time of
    /// the strike before it hears of it.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(SoundStage.FrameMilliseconds)]
    [InlineData(3 * SoundStage.FrameMilliseconds)]
    public void Wall_AfterAWoundThatAGuestMissed_StaysSilent(int late)
    {
        SoundStage stage = AtTheWall(tier: 1);
        double start = stage.Elapsed + 1;
        _ = stage.Play(milliseconds: late);
        double next = start + late + 8;
        Swing(stage: stage, start: start);
        stage.Actors["far"] = SoundStage.Person(id: "far", x: -5_000, hostile: true, body: "CH-02", landsAt: next);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: next);
        _ = stage.Play(milliseconds: 100);
        stage.Terrain = Walls(tier: 1, health: 180);
        _ = stage.Play(milliseconds: 600);
        stage.Take().ShouldNotContain(elementPredicate: cue => cue.StartsWith(value: "hit.wall",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>A blow on a wall is heard although another zombie wounds a survivor elsewhere at the same time.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Blow_AtTheTimeOfAWoundElsewhere_StillSounds(bool deadly)
    {
        SoundStage stage = AtTheWall(tier: 1);
        double start = stage.Elapsed + 1;
        Swing(stage: stage, start: start);
        stage.Actors["far"] = SoundStage.Person(id: "far", x: 51_000, hostile: true, body: "CH-02", landsAt: start);
        if (deadly)
        {
            stage.Corpses.Add(item: SoundStage.Person(id: "corpse", x: 50_000, diedAt: start));
        }
        else
        {
            stage.Actors["friend"] = SoundStage.Person(id: "friend", x: 50_000, flinchAt: start);
        }

        stage.Terrain = Walls(tier: 1, health: 180);
        _ = stage.Play(milliseconds: 600);
        stage.Take().Count(predicate: cue => string.Equals(a: cue, b: "hit.wall.wood",
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// The campfire and boxes of the first main building and an unfinished frame take blows on wood, but nobody
    /// steps on their boards. A frame that is finished has not lost anything.
    /// </summary>
    [Theory]
    [InlineData("Main", 1, "Completed")]
    [InlineData("Wall", 0, "Frame")]
    [InlineData("Tower", 3, "Frame")]
    public void Blow_OnAStructureWithoutBoards_SoundsLikeWood(string kind, int tier, string state)
    {
        SoundStage stage = AtTheWall(tier: 1);
        stage.Terrain = Walls(tier: tier, health: 200, kind: kind, state: state);
        _ = stage.Play(milliseconds: 600);
        stage.Terrain.Under(x: 0).ShouldBe(expected: "ground");
        _ = stage.Take();
        Swing(stage: stage, start: stage.Elapsed + 1);
        stage.Terrain = Walls(tier: tier, health: 180, kind: kind, state: state);
        _ = stage.Play(milliseconds: 600);
        stage.Take().Count(predicate: cue => string.Equals(a: cue, b: "hit.wall.wood",
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 1);
        Swing(stage: stage, start: stage.Elapsed + 1);
        stage.Terrain = Walls(tier: 1, health: 800, kind: kind);
        _ = stage.Play(milliseconds: 600);
        stage.Take().ShouldNotContain(elementPredicate: cue => cue.StartsWith(value: "hit.wall",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>One strike sounds once, also on a guest that hears of two losses around it.</summary>
    [Fact]
    public void Blow_BetweenTwoLosses_SoundsOnce()
    {
        SoundStage stage = AtTheWall(tier: 1);
        stage.Terrain = Walls(tier: 1, health: 180);
        _ = stage.Play(milliseconds: 100);
        Swing(stage: stage, start: stage.Elapsed + 1);
        _ = stage.Play(milliseconds: 330);
        stage.Terrain = Walls(tier: 1, health: 160);
        _ = stage.Play(milliseconds: 600);
        stage.Take().Count(predicate: cue => string.Equals(a: cue, b: "hit.wall.wood",
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A survivor at a portal hears the swing and then the metal in the moment of the drawn blow, also for the blow
    /// that destroys it, and also when the news of the loss comes 100 ms before or after the strike.
    /// </summary>
    [Theory]
    [InlineData(0, 180, -1_500)]
    [InlineData(0, 0, -1_500)]
    [InlineData(100, 180, -1_500)]
    [InlineData(-100, 180, -1_500)]
    [InlineData(100, 0, -1_500)]
    [InlineData(-100, 0, -1_500)]
    [InlineData(0, 180, -3_000)]
    public void Blow_AtAPortal_SoundsLikeMetal(int strikeAfter, int health, double x)
    {
        SoundStage stage = AtThePortal(x: x);
        double start = stage.Elapsed + 1 + Math.Max(val1: 0, val2: strikeAfter);
        if (strikeAfter > 0)
        {
            stage.Terrain = Portal(health: health);
            _ = stage.Play(milliseconds: strikeAfter);
        }

        stage.Actors[SoundStage.Me] = Striker(x: x, start: start);
        _ = stage.Play(milliseconds: Math.Max(val1: 0, val2: -strikeAfter));
        stage.Terrain = Portal(health: health);
        _ = stage.Play(milliseconds: 600);
        stage.After(cue: "hit.wall.metal", moment: start).ShouldBeInRange(from: 48, to: strikeAfter < 0 ? 128 : 66);
        SoundPlay blow = stage.Heard.Single(predicate: heard => heard.Play.Cue is "hit.wall.metal").Play;
        (blow.Source, blow.At.x).ShouldBe(expected: ("right.portal.1", -1_000));
        stage.Take().Where(predicate: cue => cue is not "effort.strike").ShouldBe(expected: ["swing.club.right",
            "hit.wall.metal"]);
    }

    /// <summary>Two weapons land one after the other, and a second loss brings no third sound.</summary>
    [Fact]
    public void Blow_AtAPortal_WithTwoWeapons_LandsTwice()
    {
        SoundStage stage = AtThePortal(x: -1_500);
        double start = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, x: -1_500, right: "IT-04", left: "IT-03",
                strikeAt: start);
        stage.Terrain = Portal(health: 180);
        _ = stage.Play(milliseconds: 300);
        stage.Terrain = Portal(health: 160);
        _ = stage.Play(milliseconds: 600);
        double[] blows = [.. stage.Heard.Where(predicate: heard => heard.Play.Cue is "hit.wall.metal")
                .Select(selector: heard => heard.At - start)];
        blows.Length.ShouldBe(expected: 2);
        blows[0].ShouldBeInRange(from: 48, to: 66);
        blows[1].ShouldBeInRange(from: 188, to: 206);
    }

    /// <summary>
    /// A hand that joins the blow of the other hand at a portal lands with its own sound, and the first hand is not
    /// heard again.
    /// </summary>
    [Fact]
    public void Blow_AtAPortal_JoinedByTheOtherHand_LandsOncePerHand()
    {
        SoundStage stage = AtThePortal(x: -1_500);
        double start = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, x: -1_500, right: "IT-04", left: "IT-03",
                strikeAt: start, hand: "right");
        stage.Terrain = Portal(health: 180);
        _ = stage.Play(milliseconds: 32);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, x: -1_500, right: "IT-04", left: "IT-03",
                strikeAt: start, hand: "both");
        stage.Terrain = Portal(health: 170);
        _ = stage.Play(milliseconds: 600);
        double[] blows = [.. stage.Heard.Where(predicate: heard => heard.Play.Cue is "hit.wall.metal")
                .Select(selector: heard => heard.At - start)];
        blows.Length.ShouldBe(expected: 2);
        blows[0].ShouldBeInRange(from: 48, to: 66);
        blows[1].ShouldBeInRange(from: 188, to: 206);
        string[] swings = [.. stage.Heard.Select(selector: heard => heard.Play.Cue).Where(predicate: cue =>
                cue.StartsWith(value: "swing.", comparisonType: StringComparison.Ordinal))];
        swings.ShouldBe(expected: ["swing.club.right", "swing.knife.left"], ignoreOrder: true);
    }

    /// <summary>
    /// Nothing at a portal sounds like a blow on it without a survivor who strikes at it from its reach in the moment
    /// in which it loses health. A blow that meets a zombie beside it is heard on the body only.
    /// </summary>
    [Theory]
    [InlineData("too far")]
    [InlineData("turned away")]
    [InlineData("no loss")]
    [InlineData("no strike")]
    [InlineData("a shot")]
    [InlineData("a zombie strikes")]
    [InlineData("the own wall")]
    [InlineData("destroyed before")]
    [InlineData("explored now")]
    [InlineData("on a body")]
    [InlineData("on a dying body")]
    public void Blow_AtNothing_StaysASwing(string way)
    {
        double x = way switch { "too far" => -3_001, "turned away" => 1_500, _ => -1_500 };
        SoundStage stage = AtThePortal(x: x, terrain: way switch
        {
            "the own wall" => Walls(tier: 3, health: 200),
            "destroyed before" => Portal(health: 0),
            "explored now" => SoundTerrain.Soil,
            _ => Portal(health: 200),
        });
        stage.Actors["z"] = SoundStage.Person(id: "z", x: -500, hostile: true, body: "CH-02");
        _ = stage.Play();
        double start = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = way is "no strike" or "a zombie strikes" ? SoundStage.Person(id: SoundStage.Me,
                x: x) : Striker(x: x, start: start, aim: way is "a shot" ? (1, 0) : null);
        if (way is "a zombie strikes" or "on a body")
        {
            stage.Actors["z"] = SoundStage.Person(id: "z", x: -500, hostile: true, body: "CH-02",
                    landsAt: way is "a zombie strikes" ? start : null, flinchAt: way is "on a body" ? start : null);
        }
        else if (way is "on a dying body")
        {
            _ = stage.Actors.Remove(key: "z");
            stage.Corpses.Add(item: SoundStage.Person(id: "corpse", x: -500, hostile: true, body: "CH-02",
                    diedAt: start));
        }

        stage.Terrain = way switch
        {
            "the own wall" => Walls(tier: 3, health: 180),
            "destroyed before" => Portal(health: 0),
            "no loss" => Portal(health: 200),
            _ => Portal(health: 180),
        };
        string[] cues = stage.Play(milliseconds: 900).Take();
        cues.ShouldNotContain(elementPredicate: cue => cue.StartsWith(value: "hit.wall",
                comparisonType: StringComparison.Ordinal));
        cues.Contains(value: "swing.club.right", comparer: StringComparer.Ordinal).ShouldBe(
                expected: way is not ("no strike" or "a zombie strikes" or "a shot"));
        cues.Contains(value: "hit.flesh.blunt", comparer: StringComparer.Ordinal).ShouldBe(
                expected: way is "on a body" or "on a dying body");
    }

    /// <summary>An arrow that ends at a structure never takes the material of a portal.</summary>
    [Fact]
    public void Structure_WithTheIdOfAPortal_IsUnknown()
    {
        SoundTerrain terrain = Portal(health: 200);
        terrain.Walls.ShouldHaveSingleItem().Surface.ShouldBe(expected: "metal");
        terrain.Structure(id: "right.portal.1").ShouldBe(expected: "wood");
        Portal(health: 0).Walls.ShouldBeEmpty();
    }

    /// <summary>Sixty zombies that strike a wall in one step are one sound on the wall.</summary>
    [Fact]
    public void Blows_OfACrowd_BecomeOneSound()
    {
        SoundStage stage = AtTheWall(tier: 1);
        double start = stage.Elapsed + 1;
        Crowd(stage: stage, zombies: 60, survivors: 0, corpses: 0, start: null);
        _ = stage.Play();
        Crowd(stage: stage, zombies: 60, survivors: 0, corpses: 0, start: start);
        stage.Terrain = Walls(tier: 1, health: 180);
        _ = stage.Play(milliseconds: 900);
        stage.Take().Count(predicate: cue => cue is "hit.wall.wood").ShouldBe(expected: 1);
    }

    /// <summary>
    /// A frame in which 300 zombies strike at a wall that loses health, beside 100 survivors and 200 bodies, is heard
    /// in at most 4 ms. The fastest of 40 such frames counts, after 20 that warm up: slow code is slow in each of them,
    /// while another program on the PC only makes some of them slower.
    /// </summary>
    [Fact]
    public void Blows_OfTheLargestCrowd_AreHeardInTime()
    {
        SoundStage stage = AtTheWall(tier: 1);
        List<double> costs = [];
        for (int strike = 0; strike < 60; strike++)
        {
            Crowd(stage: stage, zombies: 300, survivors: 100, corpses: 200, start: stage.Elapsed + 1);
            stage.Terrain = Walls(tier: 1, health: 199 - strike);
            long from = Stopwatch.GetTimestamp();
            _ = stage.Play();
            costs.Add(item: Stopwatch.GetElapsedTime(startingTimestamp: from).TotalMilliseconds);
            stage.Elapsed += 900;
            stage.Now += 900;
        }

        stage.Take().Count(predicate: cue => cue is "hit.wall.wood").ShouldBeGreaterThanOrEqualTo(expected: 40);
        double best = costs.Skip(count: 20).Min();
        TestContext.Current.TestOutputHelper?.WriteLine(message: FormattableString.Invariant(
                formattable: $"one heard frame with 300 striking zombies: {best:F2} ms"));
        best.ShouldBeLessThanOrEqualTo(expected: 4);
    }

    /// <summary>Two weapons strike in one motion, right then left; one weapon strikes with its own hand.</summary>
    [Fact]
    public void Hands_OfAStrike_FollowTheDrawnMotion()
    {
        Hands(right: "IT-05", left: "IT-03").ShouldBe(expected: ["right machete 50", "left knife 190"]);
        Hands(right: "IT-07", left: "IT-04").ShouldBe(expected: ["left club 50"]);
        Hands(right: "IT-04!", left: "IT-06").ShouldBe(expected: ["left bat 50"]);
        Hands(right: "IT-25", left: "IT-26").ShouldBe(expected: ["right club 50", "left machete 190"]);
        Hands(right: "IT-08", left: "Empty").ShouldBe(expected: ["left fist 50"]);
        Hands(right: "Empty", left: "IT-07").ShouldBe(expected: ["right fist 50"]);
        Hands(right: "Empty", left: "Empty", strikes: 1).ShouldBe(expected: ["right fist 50"]);
        Hands(right: "Empty", left: "Empty", strikes: 2).ShouldBe(expected: ["left fist 50"]);
        Hands(right: "Empty", left: "Empty", strikes: 3).ShouldBe(expected: ["right fist 50"]);
        Hands(right: "Empty", left: "Empty", strikes: 4).ShouldBe(expected: ["left fist 50"]);
    }

    /// <summary>
    /// The strike of a player names its hand: that hand strikes alone with what it holds or with its fist, and hands
    /// that struck together strike one after the other, right then left, also with a fist among them.
    /// </summary>
    [Fact]
    public void Hands_OfAPlayersStrike_FollowTheNamedHand()
    {
        Hands(right: "IT-05", left: "IT-03", hand: "right").ShouldBe(expected: ["right machete 50"]);
        Hands(right: "IT-05", left: "IT-03", hand: "left").ShouldBe(expected: ["left knife 50"]);
        Hands(right: "IT-05", left: "IT-03", hand: "both").ShouldBe(expected: ["right machete 50",
            "left knife 190"]);
        Hands(right: "Empty", left: "IT-04", hand: "right").ShouldBe(expected: ["right fist 50"]);
        Hands(right: "IT-07", left: "Empty", hand: "left").ShouldBe(expected: ["left fist 50"]);
        Hands(right: "IT-04!", left: "IT-06", hand: "right").ShouldBe(expected: ["right fist 50"]);
        Hands(right: "Empty", left: "Empty", hand: "both").ShouldBe(expected: ["right fist 50", "left fist 190"]);
        Hands(right: "IT-04", left: "Empty", hand: "both").ShouldBe(expected: ["right club 50", "left fist 190"]);
        Hands(right: "Empty", left: "Empty", strikes: 2, hand: "right").ShouldBe(expected: ["right fist 50"]);
    }

    /// <summary>Armour answers a blow with its own sound, unless it is broken.</summary>
    [Theory]
    [InlineData("IT-20", "hit.armor.plate")]
    [InlineData("IT-19", "hit.armor.light")]
    [InlineData("IT-20!", "zombie.claw")]
    [InlineData("IT-11", "zombie.claw")]
    public void Hit_OnAWearer_SoundsLikeTheArmor(string worn, string cue)
    {
        var stage = new SoundStage();
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02");
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, worn: [worn]);
        _ = stage.Play();
        double start = stage.Elapsed + 1 + SoundStage.ZombieWindUp;
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02", landsAt: start,
                interval: 1_000);
        _ = stage.Play(milliseconds: SoundStage.ZombieWindUp);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: start, worn: [worn]);
        string[] cues = stage.Play(milliseconds: 1_000).Take();
        cues.ShouldContain(expected: cue, comparer: StringComparer.Ordinal);
        cues.ShouldContain(expected: "zombie.attack", comparer: StringComparer.Ordinal);
        cues.ShouldContain(expected: "hurt", comparer: StringComparer.Ordinal);
    }

    /// <summary>The acid bloater gurgles and hits wetly, and its body bursts when it dies.</summary>
    [Fact]
    public void Bloater_AttackAndDeath_SoundWetAndBurst()
    {
        var stage = new SoundStage();
        stage.Actors["b"] = SoundStage.Person(id: "b", x: 900, hostile: true, body: "CH-08");
        _ = stage.Play();
        double start = stage.Elapsed + 1 + SoundStage.ZombieWindUp;
        stage.Actors["b"] = SoundStage.Person(id: "b", x: 900, hostile: true, body: "CH-08", landsAt: start,
                interval: 1_500);
        _ = stage.Play(milliseconds: SoundStage.ZombieWindUp);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: start);
        string[] blow = stage.Play(milliseconds: 1_500).Take();
        blow.Where(predicate: cue => !cue.StartsWith(value: "swing.", comparisonType: StringComparison.Ordinal))
                .ShouldBe(expected: ["spit.gather", "zombie.claw", "spit.hit", "blood.splat", "hurt"],
                        ignoreOrder: true);
        _ = stage.Actors.Remove(key: "b");
        stage.Corpses.Add(item: SoundStage.Person(id: "corpse-b", x: 900, hostile: true, body: "CH-08",
                diedAt: stage.Elapsed + 1));
        string[] cues = stage.Play(milliseconds: 1_000).Take();
        cues.ShouldBe(expected: ["blood.splat", "zombie.death", "zombie.burst", "death.fall"], ignoreOrder: true);
    }

    /// <summary>
    /// A zombie that aims without a bow spits. The spit leaves the mouth, flies and splashes where it meets the
    /// survivor, who cries right after. Each comes once, also when a second spitter strikes in the moment of the hit.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Spit_AtASurvivor_LeavesTheMouthAndSplashes(bool second)
    {
        var stage = new SoundStage();
        stage.Actors["s"] = SoundStage.Person(id: "s", x: 6_000, hostile: true, body: "CH-06");
        if (second)
        {
            stage.Actors["t"] = SoundStage.Person(id: "t", x: 6_500, hostile: true, body: "CH-06");
        }

        _ = stage.Play();
        double start = stage.Elapsed + 1;
        stage.Actors["s"] = SoundStage.Person(id: "s", x: 6_000, hostile: true, body: "CH-06", strikeAt: start,
                interval: 3_000, aim: (-1, 0));
        _ = stage.Play(milliseconds: 400);
        stage.After(cue: "spit.release", moment: start).ShouldBeInRange(from: 48, to: 66);
        stage.Take().ShouldBe(expected: ["spit.release"]);
        double hit = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: hit);
        stage.Impacts.Add(item: new EquipmentProjectionImpact(id: 7, at: (300, 1_300), velocity: (-8, 0),
                kind: "Survivor", target: SoundStage.Me, time: hit)
        {
            Type = "Spit",
        });
        if (second)
        {
            stage.Actors["t"] = SoundStage.Person(id: "t", x: 6_500, hostile: true, body: "CH-06", strikeAt: hit,
                    interval: 3_000, aim: (-1, 0));
        }

        _ = stage.Play(milliseconds: 1_000);
        stage.After(cue: "spit.hit", moment: hit).ShouldBeInRange(from: 0, to: 16);
        stage.After(cue: "hurt", moment: hit).ShouldBeInRange(from: 40, to: 64);
        stage.Take().ShouldBe(expected: second ? ["blood.splat", "spit.hit", "hurt", "spit.release"]
                : ["blood.splat", "spit.hit", "hurt"]);
    }

    /// <summary>A death is heard once, when it happens, with the blow that caused it.</summary>
    [Fact]
    public void Death_ThatHappensNow_IsHeardOnce()
    {
        var stage = new SoundStage(seed: 3);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02");
        stage.Corpses.Add(item: SoundStage.Person(id: "old", x: 100, diedAt: stage.Elapsed - 200));
        _ = stage.Play();
        stage.Take().ShouldBeEmpty();
        double start = stage.Elapsed + 1;
        _ = stage.Actors.Remove(key: "z");
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-05", strikeAt: start,
                interval: 750);
        stage.Corpses.Add(item: SoundStage.Person(id: "new", x: 900, hostile: true, body: "CH-02", diedAt: start));
        stage.Corpses.Add(item: SoundStage.Person(id: "late", x: 900, diedAt: start - 5_000));
        _ = stage.Play(milliseconds: 1_000);
        stage.After(cue: "death.fall", moment: start).ShouldBeInRange(from: 330, to: 380);
        string[] cues = stage.Take();
        cues.ShouldContain(expected: "hit.flesh.blade", comparer: StringComparer.Ordinal);
        cues.Count(predicate: cue => cue is "zombie.death").ShouldBe(expected: 1);
        cues.ShouldNotContain(expected: "death.breath", comparer: StringComparer.Ordinal);
        stage.Play(milliseconds: 1_000).Take().ShouldBeEmpty();
    }

    /// <summary>The bag opens, is searched while it is open and closes; without a pack it is the pockets.</summary>
    [Theory]
    [InlineData("IT-23", "bag")]
    [InlineData("IT-11", "pocket")]
    public void Bag_FromOpenToClosed_IsSearchedMeanwhile(string worn, string place)
    {
        var stage = new SoundStage();
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, worn: [worn]);
        _ = stage.Play();
        double at = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = Bagged(worn: worn, at: at, open: true);
        string[] open = stage.Play(milliseconds: 8_000).Take();
        open[0].ShouldBe(expected: place + ".open");
        open.Skip(count: 1).ShouldAllBe(elementPredicate: cue => cue == place + ".search");
        open.Length.ShouldBeInRange(from: 4, to: 11);
        stage.Actors[SoundStage.Me] = Bagged(worn: worn, at: stage.Elapsed + 1, open: false);
        stage.Play(milliseconds: 3_000).Take().ShouldBe(expected: [place + ".close"]);
    }

    /// <summary>Taking, eating, dressing and breaking are heard, a whole outfit as one rustle.</summary>
    [Fact]
    public void Belongings_EveryChange_HasItsSound()
    {
        var stage = new SoundStage();
        _ = stage.Play();
        EquipmentProjectionSubject still = SoundStage.Person(id: SoundStage.Me);
        stage.Actors[SoundStage.Me] = With(source: still, reach: stage.Elapsed + 1);
        stage.Play(milliseconds: 600).Take().ShouldBe(expected: ["hand.grab"]);
        stage.Actors[SoundStage.Me] = With(source: still, eat: stage.Elapsed + 1);
        stage.Play(milliseconds: 1_000).Take().ShouldBe(expected: ["eat.bite", "eat.chew", "eat.chew",
            "eat.swallow"]);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-05",
                worn: ["IT-11", "IT-12", "IT-20"]);
        stage.Play().Take().ShouldBe(expected: ["equip.cloth", "equip.armor", "equip.weapon"], ignoreOrder: true);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-05!",
                worn: ["IT-11!", "IT-12", "IT-20"]);
        stage.Play().Take().ShouldBe(expected: ["break.cloth", "break.metal"], ignoreOrder: true);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, worn: ["IT-12", "IT-20"]);
        stage.Play().Take().ShouldBe(expected: ["equip.cloth"]);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, left: "IT-04", worn: ["IT-12", "IT-20"]);
        _ = stage.Play();
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, left: "IT-04!", worn: ["IT-12", "IT-20"]);
        _ = stage.Take();
        stage.Play().Take().ShouldBe(expected: ["break.wood"]);
        foreach (string tool in new[] { "IT-25", "IT-26" })
        {
            stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, worn: ["IT-12", "IT-20"]);
            _ = stage.Play();
            _ = stage.Take();
            stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: tool, worn: ["IT-12", "IT-20"]);
            stage.Play().Take().ShouldBe(expected: ["equip.weapon"], customMessage: tool);
            stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: tool + "!",
                    worn: ["IT-12", "IT-20"]);
            stage.Play().Take().ShouldBe(expected: ["break.wood"], customMessage: tool);
        }
    }

    /// <summary>The belt and both packs sound like gear and not like clothes, as the generated document says.</summary>
    [Theory]
    [InlineData("belt", "IT-21", "equip.armor")]
    [InlineData("backpack", "IT-23", "equip.armor")]
    [InlineData("backpack", "IT-24", "equip.armor")]
    [InlineData("headwear", "IT-18", "equip.armor")]
    [InlineData("headwear", "IT-14", "equip.cloth")]
    [InlineData("hands", "IT-16", "equip.cloth")]
    [InlineData("cloak", "IT-30", "equip.cloth")]
    public void Equip_OfWornGear_SoundsAsTheDocumentSays(string slot, string item, string cue)
    {
        SoundWear.Equip(slot: slot, item: item).ShouldBe(expected: cue);
        SoundWear.Loaded(actor: SoundStage.Person(id: SoundStage.Me, worn: ["IT-21"])).ShouldBeFalse();
    }

    /// <summary>
    /// While the run stands still, as for a guest that waits for the host, no step is heard again and nobody goes on
    /// searching a bag; both go on with the run.
    /// </summary>
    [Fact]
    public void Run_StandingStill_RepeatsNoStepAndNoSearch()
    {
        var stage = new SoundStage();
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, worn: ["IT-23"]);
        _ = stage.Play();
        stage.Actors[SoundStage.Me] = Bagged(worn: "IT-23", at: stage.Elapsed + 1, open: true);
        _ = stage.Play(milliseconds: 1, (SoundStage.Me, RigBeatKind.StepWalk, 0.3));
        stage.Take().ShouldContain(expected: "step.ground.walk", comparer: StringComparer.Ordinal);
        stage.Wait(milliseconds: 20_000);
        stage.Take().Length.ShouldBeLessThanOrEqualTo(expected: 1);
        stage.Play(milliseconds: 4_000).Take().ShouldContain(expected: "bag.search",
                comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Of several characters who do the same thing in the same instant the nearest is heard, whatever their order
    /// and even when a distant one was a frame earlier.
    /// </summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Together_NearAndFar_TheNearestIsHeard(bool farFirst, bool frameApart)
    {
        var stage = new SoundStage();
        foreach (string id in farFirst ? new[] { "far", "near" } : ["near", "far"])
        {
            stage.Actors[id] = SoundStage.Person(id: id, x: id is "far" ? 25_000 : 1_000);
        }

        _ = stage.Play();
        (string, RigBeatKind, double)[] steps = [.. stage.Actors.Keys.Where(predicate: id => id is not SoundStage.Me)
                .Select(selector: id => (id, RigBeatKind.StepWalk, 0.3))];
        _ = frameApart ? stage.Play(milliseconds: 1, beats: steps[0]).Play(milliseconds: 1, beats: steps[1])
                : stage.Play(milliseconds: 1, beats: steps);
        string[] sources = [.. stage.Heard.Where(predicate: item => item.Play.Cue is "step.ground.walk").Select(
                selector: item => item.Play.Source)];
        sources.ShouldBe(expected: frameApart ? ["far", "near"] : ["near"]);
        _ = stage.Take();
        _ = stage.Play(milliseconds: 200).Play(milliseconds: 1, ("near", RigBeatKind.StepWalk, 0.3))
                .Play(milliseconds: 1, ("far", RigBeatKind.StepWalk, 0.3));
        stage.Heard.Where(predicate: item => item.Play.Cue is "step.ground.walk").Select(selector: item =>
                item.Play.Source).ShouldBe(expected: ["near"]);
    }

    /// <summary>The hit of the own blow is heard at its victim, not at a distant fight in the same instant.</summary>
    [Fact]
    public void Together_OwnBlowAndADistantOne_TheOwnHitIsHeard()
    {
        var stage = new SoundStage();
        EquipmentProjectionSubject Fighter(string id, double x, double? at)
        {
            return SoundStage.Person(id: id, x: x, right: "IT-04", strikeAt: at, interval: 900);
        }

        EquipmentProjectionSubject Victim(string id, double x, double? at)
        {
            return SoundStage.Person(id: id, x: x, hostile: true, body: "CH-02", flinchAt: at);
        }

        stage.Actors.Clear();
        double start = stage.Elapsed + SoundStage.FrameMilliseconds + 1;
        foreach (double? at in new double?[] { null, start })
        {
            stage.Actors["a-victim"] = Victim(id: "a-victim", x: 24_900, at: at);
            stage.Actors["friend"] = Fighter(id: "friend", x: 24_000, at: at);
            stage.Actors[SoundStage.Me] = Fighter(id: SoundStage.Me, x: 0, at: at);
            stage.Actors["z-victim"] = Victim(id: "z-victim", x: 900, at: at);
            _ = stage.Play();
        }

        _ = stage.Play(milliseconds: 300);
        stage.Heard.Where(predicate: item => item.Play.Cue is "hit.flesh.blunt").Select(selector: item =>
                item.Play.Source).ShouldBe(expected: ["z-victim"]);
    }

    /// <summary>A joined run, a resync, a jump in time and a cleared scene start silent.</summary>
    [Fact]
    public void Frames_AfterABreak_PlayNothingOld()
    {
        var stage = new SoundStage();
        Busy(stage: stage);
        _ = stage.Play();
        stage.Take().ShouldBeEmpty();
        stage.Elapsed += 5_000;
        Busy(stage: stage);
        _ = stage.Play();
        stage.Take().ShouldBeEmpty();
        stage.Elapsed -= 60_000;
        Busy(stage: stage);
        _ = stage.Play();
        stage.Take().ShouldBeEmpty();
        stage.Sounds.Clear();
        Busy(stage: stage);
        _ = stage.Play();
        stage.Take().ShouldBeEmpty();
        Busy(stage: stage);
        stage.Play().Take().ShouldNotBeEmpty();
    }

    /// <summary>A sound that waits for its moment is dropped when its character is gone by then.</summary>
    [Fact]
    public void Delay_OfACharacterThatLeft_StaysSilent()
    {
        var stage = new SoundStage(local: null);
        _ = stage.Play();
        stage.Actors[SoundStage.Me] = With(source: SoundStage.Person(id: SoundStage.Me), eat: stage.Elapsed + 1);
        stage.Play().Take().ShouldBe(expected: ["eat.bite"]);
        _ = stage.Actors.Remove(key: SoundStage.Me);
        stage.Play(milliseconds: 1_500).Take().ShouldBeEmpty();
    }

    /// <summary>The same seed gives the same sounds, and no variant plays twice in a row.</summary>
    [Fact]
    public void Variants_OfOneSeed_RepeatExactlyAndNeverTwiceInARow()
    {
        string[] first = Walk(seed: 7);
        first.ShouldBe(expected: Walk(seed: 7));
        first.ShouldNotBe(expected: Walk(seed: 8));
        first.Zip(second: first.Skip(count: 1)).ShouldAllBe(elementPredicate: pair => pair.First != pair.Second);
        first.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 6);
    }

    /// <summary>A sound of another character fades with the distance and is not played beyond hearing; the local
    /// survivor's own does not depend on the camera.</summary>
    [Fact]
    public void Loudness_WithDistance_FallsToSilence()
    {
        double[] levels = [.. Enumerable.Range(start: 0, count: 49).Select(selector: unit => SoundSpace.Loudness(
                distance: unit * 1_000, reach: 1, own: false))];
        levels.Zip(second: levels.Skip(count: 1)).ShouldAllBe(elementPredicate: pair => pair.First > pair.Second);
        levels[^1].ShouldBe(expected: 0);
        SoundSpace.Loudness(distance: 30_000, reach: 0.35, own: false).ShouldBe(expected: 0);
        SoundSpace.Loudness(distance: 30_000, reach: 0.35, own: true).ShouldBe(expected: 1);
        var stage = new SoundStage(local: null);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, x: 47_000);
        _ = stage.Play().Play(milliseconds: 1, (SoundStage.Me, RigBeatKind.StepRun, 1));
        stage.Take().ShouldBeEmpty();
    }

    private static string[] Walk(ulong seed)
    {
        var stage = new SoundStage(seed: seed);
        _ = stage.Play();
        for (int step = 0; step < 60; step++)
        {
            _ = stage.Play(milliseconds: 400, (SoundStage.Me, RigBeatKind.StepWalk, 0.3));
        }

        return [.. stage.Heard.Where(predicate: item => item.Play.Cue is "step.ground.walk").Select(
                selector: item => item.Play.Sample.Id)];
    }

    private static string[] Hands(string right, string left, int strikes = 1, string? hand = null)
    {
        EquipmentProjectionSubject person = SoundStage.Person(id: SoundStage.Me, right: right, left: left);
        var actor = new EquipmentProjectionSubject(id: person.Id, body: person.Body, at: person.At, facing: 1,
                layers: person.Layers, crowned: true, hostile: false, movement: "idle", strikeAt: 2_100,
                strikeUntil: 2_800)
        {
            Strike = strikes,
            StrikeHand = hand,
            StrikeTurn = hand is null ? null : 1,
        };
        return [.. SoundHands.Blows(actor: actor).Select(selector: blow => FormattableString.Invariant(
                formattable: $"{(blow.Right ? "right" : "left")} {blow.Weapon} {blow.Contact}"))];
    }

    private static EquipmentProjectionSubject Bagged(string worn, double at, bool open)
    {
        EquipmentProjectionSubject person = SoundStage.Person(id: SoundStage.Me, worn: [worn]);
        return new EquipmentProjectionSubject(id: person.Id, body: person.Body, at: person.At, facing: 1,
                layers: person.Layers, crowned: true, hostile: false, movement: "idle")
        {
            BagAt = at,
            BagOpen = open,
            Stamina = 100,
        };
    }

    private static EquipmentProjectionSubject With(EquipmentProjectionSubject source, double? reach = null,
            double? eat = null)
    {
        return new EquipmentProjectionSubject(id: source.Id, body: source.Body, at: source.At, facing: 1,
                layers: source.Layers, crowned: true, hostile: false, movement: "idle")
        {
            ReachAt = reach,
            EatAt = eat,
            Stamina = 100,
        };
    }

    private static void Busy(SoundStage stage)
    {
        double now = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-05", strikeAt: now,
                flinchAt: now);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, hostile: true, body: "CH-02", landsAt: now,
                flinchAt: now);
        stage.Corpses.Clear();
        stage.Corpses.Add(item: SoundStage.Person(id: "corpse-" + now, x: 900, diedAt: now));
        stage.Impacts.Clear();
        stage.Impacts.Add(item: new EquipmentProjectionImpact(id: (long)now, at: (0, 0), velocity: (1, 0),
                kind: "Terrain", target: "ground", time: now));
    }

    /// <summary>A stage with a zombie beside a wall at 0 that has 200 health.</summary>
    private static SoundStage AtTheWall(int tier, double x = 1_500)
    {
        var stage = new SoundStage(seed: 5) { Terrain = Walls(tier: tier, health: 200) };
        stage.Actors["z"] = SoundStage.Person(id: "z", x: x, right: "IT-04", hostile: true, body: "CH-02");
        _ = stage.Play(milliseconds: 200);
        _ = stage.Take();
        return stage;
    }

    private static void Swing(SoundStage stage, double start, double x = 1_500)
    {
        stage.Actors["z"] = SoundStage.Person(id: "z", x: x, right: "IT-04", hostile: true, body: "CH-02",
                landsAt: start, interval: 900);
    }

    /// <summary>A stage with a survivor beside a portal at 0 that has 200 health, or beside another place.</summary>
    private static SoundStage AtThePortal(double x, SoundTerrain? terrain = null)
    {
        var stage = new SoundStage(seed: 5) { Terrain = terrain ?? Portal(health: 200) };
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, x: x, right: "IT-04");
        _ = stage.Play(milliseconds: 200);
        _ = stage.Take();
        return stage;
    }

    /// <summary>Gives the own survivor in a strike with a club. It looks to the right.</summary>
    private static EquipmentProjectionSubject Striker(double x, double start, (double x, double y)? aim = null)
    {
        return SoundStage.Person(id: SoundStage.Me, x: x, right: "IT-04", strikeAt: start, interval: 900, aim: aim);
    }

    private static SoundTerrain Portal(int health)
    {
        using var world = JsonDocument.Parse(json: JsonSerializer.Serialize(value: new
        {
            Portals = new[]
            {
                new
                {
                    Id = "right.portal.1",
                    X = 0,
                    Health = health,
                    Maximum = 2_500,
                    DestroyedAt = health > 0 ? null : (long?)90_000,
                },
            },
        }));
        return SoundTerrain.Read(world: world.RootElement);
    }

    /// <summary>
    /// Puts zombies in one crowd at the wall, survivors behind it and bodies before it. The zombies strike at the given
    /// time and nobody is hurt.
    /// </summary>
    private static void Crowd(SoundStage stage, int zombies, int survivors, int corpses, double? start)
    {
        for (int index = 0; index < zombies; index++)
        {
            string id = "crowd-" + index;
            stage.Actors[id] = SoundStage.Person(id: id, x: 1_500 + index, right: "IT-04", hostile: true,
                    body: "CH-02", landsAt: start, interval: 900);
        }

        for (int index = 0; index < survivors; index++)
        {
            string id = "friend-" + index;
            stage.Actors[id] = SoundStage.Person(id: id, x: -4_000 - index, right: "IT-04");
        }

        stage.Corpses.Clear();
        stage.Corpses.AddRange(collection: Enumerable.Range(start: 0, count: corpses).Select(selector: index =>
                SoundStage.Person(id: "body-" + index, x: 3_000 + index, hostile: true, body: "CH-02", diedAt: 1_000)));
    }

    private static SoundTerrain Walls(int tier, int health, string kind = "Wall", string state = "Completed")
    {
        using var world = JsonDocument.Parse(json: JsonSerializer.Serialize(value: new
        {
            Sites = new[]
            {
                new
                {
                    Id = "wall",
                    Kind = kind,
                    X = 0,
                    Tier = tier,
                    State = health > 0 ? state : "Destroyed",
                    Health = health,
                },
            },
        }));
        return SoundTerrain.Read(world: world.RootElement);
    }
}
