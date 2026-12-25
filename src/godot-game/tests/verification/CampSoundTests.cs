using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks when the camp sounds and how much (specification 17.9): the saw with its picture, the bench of the workshop,
/// the hands of a forager and the alarm bell. The stage starts at 100000 ms, which is the start of a stroke, and draws
/// a frame every 16 ms. That a hand digs twice in a round is in <see cref="RigMotionTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampSoundTests
{
    /// <summary>
    /// Every full stroke of the saw has one sound, at its first picture. The variant follows from the number of the
    /// stroke, so all players hear the same one.
    /// </summary>
    [Fact]
    public void Saw_EveryStroke_HasOneSound()
    {
        foreach (ulong seed in (ulong[])[1, 9])
        {
            var stage = new SoundStage(seed: seed) { Camp = now => Work(now: now, saws: [(Near, 2_000, true)]) };
            (double At, SoundPlay Play)[] strokes = Cue(stage: stage.Play(milliseconds: 4_000), cue: Saw);
            strokes.Select(selector: stroke => stroke.At).ShouldBe(
                    expected: [100_800, 101_600, 102_400, 103_200, 104_000]);
            strokes.Select(selector: stroke => stroke.Play.Sample.Id).ShouldBe(expected:
                    ["saw.stroke.4", "saw.stroke.2", "saw.stroke.5", "saw.stroke.3", "saw.stroke.2"]);
            strokes.ShouldAllBe(elementPredicate: stroke => stroke.Play.Source == Near && !stroke.Play.Own
                    && !stroke.Play.Follows);
        }
    }

    /// <summary>
    /// The sound begins in the same frame as the moving picture. Work that begins or ends in the middle of a stroke
    /// changes both only at the next one.
    /// </summary>
    [Fact]
    public void Saw_WorkBeginsAndEnds_SoundFollowsThePicture()
    {
        var picture = new CampSawStrokes();
        var begins = new List<double>();
        bool before = false;
        long cycle = 0;
        var stage = new SoundStage();
        stage.Camp = now =>
        {
            bool works = now is >= 101_000 and < 103_000;
            bool runs = picture.Runs(id: Near, working: works, elapsed: now, cycleMilliseconds: 800);
            if (runs && (!before || now / 800 != cycle))
            {
                begins.Add(item: now);
            }

            (before, cycle) = (runs, now / 800);
            return Work(now: now, saws: [(Near, 2_000, works)]);
        };
        double[] sounds = [.. Cue(stage: stage.Play(milliseconds: 6_000), cue: Saw).Select(selector: item => item.At)];
        sounds.ShouldBe(expected: [101_600, 102_400]);
        begins.ShouldBe(expected: sounds);
    }

    /// <summary>
    /// A stroke that is first seen after its first picture, which takes 100 ms, stays silent. It is not made up for,
    /// and the next stroke sounds again.
    /// </summary>
    [Theory]
    [InlineData(100, 1)]
    [InlineData(101, 0)]
    [InlineData(700, 0)]
    public void Saw_LateStroke_StaysSilent(int late, int sounds)
    {
        var stage = new SoundStage { Camp = now => Work(now: now, saws: [(Near, 2_000, true)]) };
        _ = stage.Play();
        stage.Elapsed = 100_800 + late - SoundStage.FrameMilliseconds;
        Cue(stage: stage.Play(), cue: Saw).Length.ShouldBe(expected: sounds);
        _ = stage.Play(milliseconds: 800);
        Cue(stage: stage, cue: Saw).Length.ShouldBe(expected: sounds + 1);
    }

    /// <summary>
    /// The first frame of a run and a frame after a jump are silent. The saw goes on with the next full stroke.
    /// </summary>
    [Fact]
    public void Saw_AfterAJump_WaitsForTheNextStroke()
    {
        var stage = new SoundStage { Camp = now => Work(now: now, saws: [(Near, 2_000, true)]) };
        _ = stage.Play(milliseconds: 800);
        Cue(stage: stage, cue: Saw).Length.ShouldBe(expected: 1);
        stage.Heard.Clear();
        stage.Elapsed = 104_208 - SoundStage.FrameMilliseconds;
        Cue(stage: stage.Play(milliseconds: 800), cue: Saw).Select(selector: item => item.At)
                .ShouldBe(expected: [104_800]);
    }

    /// <summary>
    /// Two sawmills at once sound like one, the nearer one. A saw covers 0.7 of the hearing distance: 33.6 u.
    /// </summary>
    [Fact]
    public void Saw_TwoSawmills_TheNearerIsHeard()
    {
        (string, double, bool) near = (Near, 5_000, true);
        (string, double, bool) far = ("far", -20_000, true);
        foreach (ImmutableArray<(string, double, bool)> saws in
                (ImmutableArray<(string, double, bool)>[])[[near, far], [far, near]])
        {
            var stage = new SoundStage { Camp = now => Work(now: now, saws: saws) };
            SoundPlay play = Cue(stage: stage.Play(milliseconds: 800), cue: Saw).ShouldHaveSingleItem().Play;
            (play.Source, play.Reach, play.Rank).ShouldBe(expected: (Near, 0.7, 1));
        }

        foreach ((double x, int sounds) in new[] { (25_000d, 1), (33_600, 0) })
        {
            var stage = new SoundStage { Camp = now => Work(now: now, saws: [(Near, x, true)]) };
            Cue(stage: stage.Play(milliseconds: 800), cue: Saw).Length.ShouldBe(expected: sounds,
                    customMessage: "at " + x);
        }
    }

    /// <summary>
    /// The bench sounds every 1600 ms while the master works. It begins 480 ms after a stroke of the saw, so the two
    /// never begin together.
    /// </summary>
    [Fact]
    public void Bench_SoundsBetweenTheStrokes()
    {
        var stage = new SoundStage
        {
            Camp = now => Work(now: now, saws: [(Near, 2_000, true)]) with
            {
                Workshops = [("bench", -2_000, now < 104_000)],
            },
        };
        (double At, SoundPlay Play)[] bench = Cue(stage: stage.Play(milliseconds: 8_000), cue: "workshop.work");
        bench.Select(selector: item => item.At).ShouldBe(expected: [101_280, 102_880]);
        bench.Select(selector: item => item.Play.Sample.Id).ShouldBe(expected: ["workshop.work.1", "workshop.work.2"]);
        bench.ShouldAllBe(elementPredicate: item => item.Play.Source == "bench" && item.Play.Reach == 0.7);
        Cue(stage: stage, cue: Saw).Length.ShouldBe(expected: 10);
    }

    /// <summary>
    /// Five variants come in rounds that use each of them once, and no variant comes twice in a row. This holds for
    /// every odd number of variants. Two variants alternate, and a single one repeats.
    /// </summary>
    [Fact]
    public void Variant_FollowsTheTurn()
    {
        Enumerable.Range(start: 0, count: 25).Select(selector: turn => SoundTurn.Variant(turn: turn, count: 5))
                .ShouldBe(expected: [0, 3, 1, 4, 2, 1, 4, 2, 0, 3, 2, 0, 3, 1, 4, 3, 1, 4, 2, 0, 4, 2, 0, 3, 1]);
        foreach (int count in (int[])[3, 5, 7])
        {
            int[] turns = [.. Enumerable.Range(start: 0, count: count * 40).Select(selector: turn =>
                    SoundTurn.Variant(turn: turn, count: count))];
            turns.Zip(second: turns.Skip(count: 1)).ShouldAllBe(elementPredicate: pair => pair.First != pair.Second);
            turns.Chunk(size: count).ShouldAllBe(elementPredicate: round => round.Distinct().Count() == count);
        }

        Enumerable.Range(start: 0, count: 4).Select(selector: turn => SoundTurn.Variant(turn: turn, count: 2))
                .ShouldBe(expected: [0, 1, 0, 1]);
        SoundTurn.Variant(turn: 8, count: 1).ShouldBe(expected: 0);
        new SoundStage().Catalog.Cues[Saw].Samples.Length.ShouldBe(expected: 5);
    }

    /// <summary>
    /// The bell sounds once for each ring, at the main building, however long the world shows the ring. A ring that
    /// goes away and comes back is not a new one.
    /// </summary>
    [Fact]
    public void Bell_EachRing_IsHeardOnce()
    {
        var stage = new SoundStage
        {
            Camp = now => Rung(now: now, x: 6_000, rings: [.. new[] { (4L, 100_480L), (7L, 103_200L) }.Where(
                    predicate: ring => now >= ring.Item2 && now is not (> 101_000 and < 101_200))]),
        };
        (double At, SoundPlay Play)[] bells = Cue(stage: stage.Play(milliseconds: 8_000), cue: Bell);
        bells.Select(selector: item => item.At).ShouldBe(expected: [100_480, 103_200]);
        bells.ShouldAllBe(elementPredicate: item => item.Play.Source == "main" && item.Play.At.x == 6_000);
    }

    /// <summary>
    /// A player who joins, a frame after a jump, a ring that is 2 s old and a camp without a main building give no
    /// bell, also not later.
    /// </summary>
    [Fact]
    public void Bell_OldRing_StaysSilent()
    {
        var joined = new SoundStage { Camp = now => Rung(now: now, x: 0, rings: [(1, 100_010)]) };
        Cue(stage: joined.Play(milliseconds: 1_600), cue: Bell).ShouldBeEmpty();
        var jumped = new SoundStage
        {
            Camp = now => Rung(now: now, x: 0, rings: now < 105_000 ? [] : [(1, 105_000)]),
        };
        _ = jumped.Play();
        jumped.Elapsed = 105_000;
        Cue(stage: jumped.Play(milliseconds: 1_600), cue: Bell).ShouldBeEmpty();
        foreach ((long age, int sounds) in new[] { (1_999L, 1), (2_000, 0) })
        {
            var late = new SoundStage
            {
                Camp = now => Rung(now: now, x: 0, rings: now < 100_032 ? [] : [(1, 100_032 - age)]),
            };
            Cue(stage: late.Play(milliseconds: 1_600), cue: Bell).Length.ShouldBe(expected: sounds,
                    customMessage: "age " + age);
        }

        var ruin = new SoundStage
        {
            Camp = now => Rung(now: now, x: 0, rings: now < 100_032 ? [] : [(1, 100_032)]) with { Bell = null },
        };
        Cue(stage: ruin.Play(milliseconds: 1_600), cue: Bell).ShouldBeEmpty();
    }

    /// <summary>
    /// The bell carries over the whole map: 320 u away it still has a third of its volume. It is above every other
    /// sound, also above a wound of the local survivor.
    /// </summary>
    [Fact]
    public void Bell_FarAway_IsHeardAboveEverything()
    {
        var stage = new SoundStage
        {
            Camp = now => Rung(now: now, x: 320_000, rings: now < 100_032 ? [] : [(1, 100_032)]),
        };
        SoundPlay bell = Cue(stage: stage.Play(milliseconds: 160), cue: Bell).ShouldHaveSingleItem().Play;
        bell.Rank.ShouldBe(expected: 8);
        bell.Rank.ShouldBeGreaterThan(expected: SoundRank.Of(cue: "hurt") + SoundRank.Own);
        SoundSpace.Loudness(distance: 320_000, reach: bell.Reach, own: false).ShouldBeInRange(from: 0.3, to: 0.4);
        var voices = new SoundVoices();
        for (int voice = 0; voice < SoundVoices.Maximum; voice++)
        {
            voices.Admit(cue: "hurt." + voice, rank: 7, loudness: 1, now: voice, limit: SoundVoices.Maximum)
                    .ShouldNotBeNull();
        }

        voices.Admit(cue: Saw, rank: 1, loudness: 1, now: 30, limit: SoundVoices.Maximum).ShouldBeNull();
        voices.Admit(cue: Bell, rank: bell.Rank, loudness: 0.3, now: 30, limit: SoundVoices.Maximum)
                .ShouldNotBeNull();
        voices.Count.ShouldBe(expected: SoundVoices.Maximum);
    }

    /// <summary>
    /// Work is the least important sound, and only two of one kind sound at once: a third one takes the place of the
    /// quietest.
    /// </summary>
    [Fact]
    public void Work_HasTheLowestRankAndTwoVoices()
    {
        foreach (string cue in (string[])[Saw, "workshop.work", Dig])
        {
            (SoundRank.Of(cue: cue), SoundRank.Overlap(cue: cue)).ShouldBe(expected: (0, 2), customMessage: cue);
            var voices = new SoundVoices();
            _ = voices.Admit(cue: cue, rank: 0, loudness: 0.3, now: 0, limit: SoundVoices.Maximum);
            int? quiet = voices.Admit(cue: cue, rank: 0, loudness: 0.1, now: 1, limit: SoundVoices.Maximum);
            voices.Admit(cue: cue, rank: 0, loudness: 0.2, now: 2, limit: SoundVoices.Maximum)
                    .ShouldBe(expected: quiet, customMessage: cue);
            voices.Count.ShouldBe(expected: 2);
        }
    }

    /// <summary>
    /// While a zombie is near the player, work is 8 dB quieter: 0.4 of its volume. The bell keeps its volume.
    /// </summary>
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0.4)]
    public void Danger_MakesWorkQuieterButNotTheBell(bool danger, double share)
    {
        var stage = new SoundStage
        {
            Camp = now => Work(now: now, saws: [(Near, 2_000, true)]) with
            {
                Workshops = [("bench", -2_000, true)],
                Foragers = ["f"],
                Bell = ("main", 0),
                Alarms = now < 100_032 ? [] : [(1, 100_032)],
            },
        };
        stage.Actors["f"] = SoundStage.Person(id: "f", x: 1_000);
        if (danger)
        {
            stage.Actors["z"] = SoundStage.Person(id: "z", x: 6_000, hostile: true, body: "CH-03");
        }

        _ = stage.Play().Play(milliseconds: 2_000, ("f", RigBeatKind.Dig, 1));
        foreach ((string cue, double part) in new[] { (Saw, share), ("workshop.work", share), (Dig, share), (Bell, 1) })
        {
            double gain = stage.Catalog.Cues[cue].Gain * part;
            double spread = stage.Catalog.Cues[cue].Spread;
            (double At, SoundPlay Play)[] plays = Cue(stage: stage, cue: cue);
            plays.ShouldNotBeEmpty(customMessage: cue);
            plays.ShouldAllBe(elementPredicate: item => item.Play.Level > gain * (1 - spread) - 0.000_001
                    && item.Play.Level < gain + 0.000_001);
        }

        (20 * Math.Log10(d: 0.4)).ShouldBe(expected: -8, tolerance: 0.05);
    }

    /// <summary>
    /// A hand that goes into the ground sounds only for a survivor who forages and stands. When the forager walks,
    /// leaves the work or is gone, the last sound ends with it.
    /// </summary>
    [Fact]
    public void Dig_OnlyAStandingForager_IsHeard()
    {
        foreach (string end in (string[])["walks", "stops", "gone"])
        {
            bool forages = true;
            var stage = new SoundStage();
            stage.Camp = now => new SoundCampWorld { Elapsed = now, Foragers = forages ? ["f"] : [] };
            stage.Actors["f"] = SoundStage.Person(id: "f", x: 1_000);
            stage.Actors["other"] = SoundStage.Person(id: "other", x: 1_000);
            _ = stage.Play().Play(milliseconds: 1, ("other", RigBeatKind.Dig, 1));
            Cue(stage: stage, cue: Dig).ShouldBeEmpty();
            SoundPlay dig = Cue(stage: stage.Play(milliseconds: 1, ("f", RigBeatKind.Dig, 1)), cue: Dig)
                    .ShouldHaveSingleItem().Play;
            (dig.Source, dig.Follows, dig.Reach, dig.Tag).ShouldBe(expected: ("f", true, 0.5, "dig:f"));
            stage.Stopped.ShouldBeEmpty();
            if (end is "gone")
            {
                stage.Actors.Remove(key: "f").ShouldBeTrue();
            }
            else
            {
                forages = end is "walks";
                stage.Actors["f"] = SoundStage.Person(id: "f", x: 1_000, movement: forages ? "walk" : "idle");
                _ = stage.Play(milliseconds: 1, ("f", RigBeatKind.Dig, 1));
            }

            _ = stage.Play(milliseconds: 160);
            stage.Stopped.ShouldBe(expected: ["dig:f"], customMessage: end);
            Cue(stage: stage, cue: Dig).Length.ShouldBe(expected: 1, customMessage: end);
        }
    }

    private const string Saw = "saw.stroke";
    private const string Bell = "camp.bell";
    private const string Dig = "forage.dig";
    private const string Near = "near";

    private static (double At, SoundPlay Play)[] Cue(SoundStage stage, string cue)
    {
        return [.. stage.Heard.Where(predicate: item => StringComparer.Ordinal.Equals(x: item.Play.Cue, y: cue))];
    }

    private static SoundCampWorld Work(long now, ImmutableArray<(string Id, double X, bool Works)> saws)
    {
        return new SoundCampWorld { Elapsed = now, SawCycle = 800, WorkshopGap = 1_600, Sawmills = saws };
    }

    private static SoundCampWorld Rung(long now, double x, ImmutableArray<(long Id, long At)> rings)
    {
        return new SoundCampWorld { Elapsed = now, Bell = ("main", x), Alarms = rings };
    }
}
