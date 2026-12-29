using System;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the sounds of bows and arrows, of the breath and of the moans.</summary>
[Trait("Tier", "1")]
public sealed class BowSoundTests
{
    /// <summary>A draw creaks from its start and stops at the shot, which is weak after a short draw.</summary>
    [Theory]
    [InlineData(300, "bow.release.weak")]
    [InlineData(800, "bow.release.full")]
    public void Bow_DrawnAndReleased_CreaksUntilTheShot(double drawn, string release)
    {
        var stage = new SoundStage();
        stage.Actors[SoundStage.Me] = Archer();
        _ = stage.Play();
        double start = stage.Elapsed + 200;
        stage.Actors[SoundStage.Me] = Archer(drawAt: start);
        _ = stage.Play(milliseconds: 200 + drawn);
        stage.After(cue: "bow.draw", moment: start).ShouldBeInRange(from: 0, to: 20);
        stage.Stopped.ShouldBeEmpty();
        string tag = stage.Heard.First(predicate: item => item.Play.Cue is "bow.draw").Play.Tag ?? "";
        _ = stage.Take();
        stage.Actors[SoundStage.Me] = Archer(shotAt: start + drawn);
        stage.Arrows.Add(item: new EquipmentProjectionArrow(id: 1, at: (900, 1_300), velocity: (30, 0)));
        _ = stage.Play();
        stage.Stopped.ShouldBe(expected: [tag]);
        stage.Take().ShouldBe(expected: [release]);
    }

    /// <summary>A draw that ends without a shot is let down.</summary>
    [Fact]
    public void Bow_LetDown_IsHeard()
    {
        var stage = new SoundStage();
        stage.Actors[SoundStage.Me] = Archer();
        _ = stage.Play();
        stage.Actors[SoundStage.Me] = Archer(drawAt: stage.Elapsed + 1);
        _ = stage.Play(milliseconds: 400);
        stage.Actors[SoundStage.Me] = Archer();
        _ = stage.Play();
        stage.Stopped.Count.ShouldBe(expected: 1);
        stage.Take().ShouldBe(expected: ["bow.draw", "bow.letdown"]);
    }

    /// <summary>
    /// The creak ends when the archer dies or leaves in mid-draw and after a jump in time, once and without the sound
    /// of a string that is let down.
    /// </summary>
    [Theory]
    [InlineData("dies")]
    [InlineData("leaves")]
    [InlineData("jumps ahead")]
    [InlineData("jumps back")]
    public void Bow_WhoseArcherIsGone_StopsCreaking(string way)
    {
        var stage = new SoundStage(local: null);
        stage.Actors[SoundStage.Me] = Archer();
        _ = stage.Play();
        stage.Actors[SoundStage.Me] = Archer(drawAt: stage.Elapsed + 1);
        _ = stage.Play(milliseconds: 300);
        string tag = stage.Heard.First(predicate: item => item.Play.Cue is "bow.draw").Play.Tag ?? "";
        _ = stage.Take();
        if (way is "dies" or "leaves")
        {
            _ = stage.Actors.Remove(key: SoundStage.Me);
            stage.Corpses.AddRange(collection: way is "dies" ? [SoundStage.Person(id: "corpse",
                    diedAt: stage.Elapsed + 1)] : []);
        }

        stage.Elapsed += way switch { "jumps ahead" => 20_000, "jumps back" => -20_000, _ => 0 };
        _ = stage.Play(milliseconds: 100);
        stage.Stopped.ShouldBe(expected: [tag]);
        stage.Take().ShouldNotContain(expected: "bow.letdown", comparer: StringComparer.Ordinal);
    }

    /// <summary>Every arrow ends with one sound for what it met.</summary>
    [Theory]
    [InlineData("Terrain", "ground", "arrow.hit.ground")]
    [InlineData("Terrain", "left.portal.1", "arrow.hit.metal")]
    [InlineData("Terrain", "rock", "arrow.hit.wood")]
    [InlineData("Defense", "wall-1", "arrow.hit.wood")]
    [InlineData("Survivor", "z", "arrow.hit.flesh")]
    [InlineData("Survivor", "plated", "arrow.hit.metal")]
    [InlineData("Shield", "z", "arrow.hit.wood")]
    [InlineData("Shield", "plated", "arrow.hit.wood")]
    [InlineData("Wildlife", "deer", "arrow.hit.flesh")]
    [InlineData("Portal", "right.portal.1", "arrow.hit.metal")]
    public void Arrow_ThatEnds_SoundsLikeItsTarget(string kind, string target, string cue)
    {
        var stage = new SoundStage();
        stage.Actors["z"] = SoundStage.Person(id: "z", hostile: true, body: "CH-02");
        stage.Actors["plated"] = SoundStage.Person(id: "plated", hostile: true, body: "CH-02", worn: ["IT-20"]);
        _ = stage.Play();
        _ = stage.Take();
        stage.Impacts.Add(item: new EquipmentProjectionImpact(id: 4, at: (500, 900), velocity: (30, 0), kind: kind,
                target: target, time: stage.Elapsed + 1));
        stage.Play(milliseconds: 900).Take().ShouldBe(expected: [cue]);
    }

    /// <summary>A guard's arrow brings its release, and one that flies close by is heard to pass, once.</summary>
    [Fact]
    public void Arrow_FlyingCloseBy_IsHeardOnce()
    {
        var stage = new SoundStage();
        _ = stage.Play();
        for (double x = -20_000; x < 20_000; x += 480)
        {
            stage.Arrows.Clear();
            stage.Arrows.Add(item: new EquipmentProjectionArrow(id: 9, at: (x, 2_000), velocity: (30, 0)));
            stage.Arrows.Add(item: new EquipmentProjectionArrow(id: 10, at: (x, 9_000), velocity: (30, 0)));
            _ = stage.Play();
        }

        stage.Take().ShouldBe(expected: ["bow.release.full", "arrow.pass"]);
    }

    /// <summary>
    /// An arrow that flies on over unexplored ground is only gone. Nobody hears an end.
    /// </summary>
    [Fact]
    public void Arrow_GoneWithoutAnEnd_IsSilent()
    {
        var stage = new SoundStage();
        _ = stage.Play();
        stage.Arrows.Add(item: new EquipmentProjectionArrow(id: 3, at: (9_000, 2_000), velocity: (30, 0)));
        stage.Play().Take().ShouldBe(expected: ["bow.release.full"]);
        stage.Arrows.Clear();
        stage.Play(milliseconds: 900).Take().ShouldBeEmpty();
    }

    /// <summary>
    /// In the last 1 u before the end of the explored ground an arrow has no row any more, but its end at a known
    /// target has one. The hit still sounds, and only once.
    /// </summary>
    [Theory]
    [InlineData("Portal", "right.portal.1", "arrow.hit.metal")]
    [InlineData("Survivor", "z", "arrow.hit.flesh")]
    public void Arrow_GoneBeforeItsEnd_StillSoundsAtTheTarget(string kind, string target, string cue)
    {
        var stage = new SoundStage();
        stage.Actors["z"] = SoundStage.Person(id: "z", hostile: true, body: "CH-02");
        _ = stage.Play().Take();
        stage.Arrows.Add(item: new EquipmentProjectionArrow(id: 3, at: (9_000, 2_000), velocity: (30, 0)));
        stage.Play().Take().ShouldBe(expected: ["bow.release.full"]);
        stage.Arrows.Clear();
        stage.Play().Take().ShouldBeEmpty();
        stage.Impacts.Add(item: new EquipmentProjectionImpact(id: 3, at: (9_900, 1_000), velocity: (30, 0), kind: kind,
                target: target, time: stage.Elapsed + 1));
        stage.Play().Take().ShouldBe(expected: [cue]);
        stage.Play().Take().ShouldBeEmpty();
    }

    /// <summary>
    /// A spit that appears, passes close by and ends has no sound of a bow or an arrow, only its splash. The arrow that
    /// does the same beside it has all of its own.
    /// </summary>
    [Theory]
    [InlineData("Spit")]
    [InlineData("Arrow")]
    public void Spit_IsNoArrow(string type)
    {
        var stage = new SoundStage();
        _ = stage.Play();
        for (double x = -20_000; x < 20_000; x += 480)
        {
            stage.Arrows.Clear();
            stage.Arrows.Add(item: new EquipmentProjectionArrow(id: 9, at: (x, 2_000), velocity: (30, 0))
            {
                Type = type,
            });
            _ = stage.Play();
        }

        stage.Arrows.Clear();
        stage.Impacts.Add(item: new EquipmentProjectionImpact(id: 9, at: (20_000, 0), velocity: (30, 0),
                kind: "Terrain", target: "ground", time: stage.Elapsed + 1)
        {
            Type = type,
        });
        _ = stage.Play();
        stage.Take().ShouldBe(expected: type is "Spit" ? ["spit.hit"]
                : ["bow.release.full", "arrow.pass", "arrow.hit.ground"]);
    }

    /// <summary>
    /// A spit splashes once at the place where it ends, whatever it met, and makes no sound of an arrow. One that is
    /// 600 ms old stays silent, and so does one of the first frame.
    /// </summary>
    [Theory]
    [InlineData("Survivor", SoundStage.Me)]
    [InlineData("Shield", SoundStage.Me)]
    [InlineData("Defense", "left.wall.1")]
    [InlineData("Terrain", "ground")]
    public void Spit_ThatEnds_SplashesOnce(string kind, string target)
    {
        var stage = new SoundStage();
        stage.Impacts.Add(item: Splash(id: 1, kind: kind, target: target, time: stage.Elapsed + 1));
        stage.Play(milliseconds: 100).Take().ShouldBeEmpty();
        stage.Impacts.Add(item: Splash(id: 2, kind: kind, target: target, time: stage.Elapsed + 1));
        _ = stage.Play();
        SoundPlay play = stage.Heard.ShouldHaveSingleItem().Play;
        (play.Cue, play.At, play.Follows, play.Own).ShouldBe(expected: ("spit.hit", (500, 900), false, false));
        _ = stage.Take();
        stage.Play(milliseconds: 900).Take().ShouldBeEmpty();
        stage.Impacts.Add(item: Splash(id: 3, kind: kind, target: target, time: stage.Elapsed
                + SoundStage.FrameMilliseconds - 600));
        stage.Play(milliseconds: 100).Take().ShouldBeEmpty();
        stage.Impacts.Add(item: Splash(id: 4, kind: kind, target: target, time: stage.Elapsed
                + SoundStage.FrameMilliseconds - 599));
        stage.Play(milliseconds: 100).Take().ShouldBe(expected: ["spit.hit"]);
    }

    /// <summary>Only the local survivor's breath is heard: with the steps in a run, hard and fast when tired.</summary>
    [Fact]
    public void Breath_OfTheLocalSurvivor_FollowsTheEffort()
    {
        var stage = new SoundStage();
        stage.Actors["friend"] = Tired(id: "friend", stamina: 0);
        _ = stage.Play();
        for (int step = 0; step < 20; step++)
        {
            _ = stage.Play(milliseconds: 320, (SoundStage.Me, RigBeatKind.StepRun, 1));
        }

        string[] run = Breaths(stage: stage);
        run.Length.ShouldBeInRange(from: 6, to: 8);
        run.Take(count: 2).ShouldBe(expected: ["breath.run.in", "breath.run.out"]);
        stage.Actors[SoundStage.Me] = Tired(id: SoundStage.Me, stamina: 0);
        _ = stage.Play(milliseconds: 10_000);
        double loud = stage.Heard.First(predicate: item => item.Play.Cue is "breath.tired.in").Play.Level;
        string[] empty = Breaths(stage: stage);
        stage.Actors[SoundStage.Me] = Tired(id: SoundStage.Me, stamina: 50);
        _ = stage.Play(milliseconds: 10_000);
        stage.Heard.First(predicate: item => item.Play.Cue is "breath.tired.in").Play.Level.ShouldBeLessThan(
                expected: loud);
        string[] better = Breaths(stage: stage);
        empty.Length.ShouldBeGreaterThan(expected: better.Length + 3);
        empty.Concat(second: better).ShouldAllBe(elementPredicate: cue => cue.StartsWith(value: "breath.tired.",
                comparisonType: StringComparison.Ordinal));
        stage.Actors[SoundStage.Me] = Tired(id: SoundStage.Me, stamina: 60);
        Breaths(stage: stage.Play(milliseconds: 60_000)).ShouldAllBe(elementPredicate: cue =>
                cue.StartsWith(value: "breath.calm.",
                        comparisonType: StringComparison.Ordinal));
    }

    /// <summary>A horde moans more often than one zombie, but the shared timer keeps it below one voice a second.
    /// </summary>
    [Fact]
    public void Moans_OfAHorde_StayBelowOneASecond()
    {
        int alone = Moans(zombies: 1);
        int horde = Moans(zombies: 40);
        alone.ShouldBeInRange(from: 4, to: 15);
        horde.ShouldBeGreaterThan(expected: alone * 3);
        horde.ShouldBeLessThanOrEqualTo(expected: 60_000 / (int)SoundMoans.ShortestMilliseconds);
        Moans(zombies: 0).ShouldBe(expected: 0);
    }

    private static EquipmentProjectionImpact Splash(long id, string kind, string target, double time)
    {
        return new EquipmentProjectionImpact(id: id, at: (500, 900), velocity: (-8, -1), kind: kind, target: target,
                time: time)
        {
            Type = "Spit",
        };
    }

    private static int Moans(int zombies)
    {
        var stage = new SoundStage();
        for (int index = 0; index < zombies; index++)
        {
            string id = "z" + index;
            stage.Actors[id] = SoundStage.Person(id: id, x: 500 * index, hostile: true, body: "CH-04");
        }

        return stage.Play(milliseconds: 60_000).Heard.Count(predicate: item => item.Play.Cue is "zombie.moan");
    }

    private static string[] Breaths(SoundStage stage)
    {
        string[] cues = [.. stage.Heard.Where(predicate: item => item.Play.Cue.StartsWith(value: "breath.",
                comparisonType: StringComparison.Ordinal)).Select(selector: item => item.Play.Cue)];
        _ = stage.Take();
        return cues;
    }

    private static EquipmentProjectionSubject Tired(string id, int stamina)
    {
        EquipmentProjectionSubject person = SoundStage.Person(id: id);
        return new EquipmentProjectionSubject(id: id, body: person.Body, at: person.At, facing: 1,
                layers: person.Layers, crowned: true, hostile: false, movement: "idle")
        {
            Stamina = stamina,
        };
    }

    private static EquipmentProjectionSubject Archer(double? drawAt = null, double? shotAt = null)
    {
        EquipmentProjectionSubject person = SoundStage.Person(id: SoundStage.Me, left: "IT-07", right: "IT-02");
        return new EquipmentProjectionSubject(id: person.Id, body: person.Body, at: person.At, facing: 1,
                layers: person.Layers, crowned: true, hostile: false, movement: "idle", strikeAt: shotAt,
                strikeUntil: shotAt + 1_200, aim: drawAt.HasValue || shotAt.HasValue ? (1, 0) : null,
                arrowReady: true)
        {
            DrawAt = drawAt,
            DrawUntil = drawAt + 800,
            Stamina = 100,
        };
    }
}
