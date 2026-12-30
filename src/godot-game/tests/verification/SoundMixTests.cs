using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Foundation.Sound.Library;
using KingdomZombies.Foundation.Sound.Music;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the limits on voices, the cross-fades of the music and of the outdoor beds, and their choice.
/// </summary>
[Trait("Tier", "1")]
public sealed class SoundMixTests
{
    /// <summary>
    /// Forty zombies and four survivors in a fight never sound more than 24 voices at once nor one effect more than
    /// four times, and the survivor's own steps and hits get through.
    /// </summary>
    [Fact]
    public void Voices_InAFightWithFortyZombies_StayInsideBothLimits()
    {
        var stage = new SoundStage(seed: 11);
        var voices = new SoundVoices();
        var ends = new Dictionary<int, (string Cue, double End)>();
        for (int index = 0; index < 40; index++)
        {
            string id = "z" + index;
            stage.Actors[id] = SoundStage.Person(id: id, x: -8_000 + 400 * index, hostile: true, body: "CH-04");
        }

        _ = stage.Play();
        (int most, int same, int own, int heard) = (0, 0, 0, 0);
        for (int frame = 1; frame < 1_200; frame++)
        {
            string zombie = "z" + frame % 40;
            double now = stage.Elapsed + 1;
            stage.Actors[zombie] = SoundStage.Person(id: zombie, x: -8_000 + 400 * (frame % 40), hostile: true,
                    body: "CH-04", strikeAt: now, interval: 640, flinchAt: now);
            if (frame % 20 == 0)
            {
                stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-05", strikeAt: now,
                        flinchAt: now);
            }

            _ = stage.Play(milliseconds: 1, (zombie, RigBeatKind.StepWalk, 0.4),
                    ("z" + (frame + 20) % 40, RigBeatKind.StepWalk, 0.4),
                    (SoundStage.Me, frame % 20 == 0 ? RigBeatKind.StepRun : RigBeatKind.Turn, 1));
            foreach (int slot in ends.Where(predicate: voice => voice.Value.End <= stage.Now).Select(
                    selector: voice => voice.Key).ToArray())
            {
                voices.Release(slot: slot);
                _ = ends.Remove(key: slot);
            }

            foreach (SoundPlay play in stage.Sounds.Plays)
            {
                bool step = play is { Own: true, Cue: "step.ground.run" };
                own += step ? 1 : 0;
                if (voices.Admit(cue: play.Cue, rank: play.Rank, loudness: play.Level, now: stage.Now,
                        limit: SoundVoices.Maximum) is { } slot)
                {
                    ends[slot] = (play.Cue, stage.Now + play.Sample.Seconds * 1_000);
                    heard += step ? 1 : 0;
                }
            }

            voices.Count.ShouldBe(expected: ends.Count);
            most = Math.Max(val1: most, val2: voices.Count);
            same = Math.Max(val1: same, val2: ends.Values.GroupBy(keySelector: voice => voice.Cue,
                    comparer: StringComparer.Ordinal).Max(selector: group => group.Count()));
        }

        most.ShouldBe(expected: 24);
        same.ShouldBe(expected: 4);
        heard.ShouldBe(expected: own);
        own.ShouldBeGreaterThan(expected: 50);
    }

    /// <summary>A full table lets in what matters more, refuses what matters less, and gives way to a lower limit.
    /// </summary>
    [Fact]
    public void Voices_WhenFull_KeepTheImportantOnes()
    {
        var voices = new SoundVoices();
        for (int index = 0; index < SoundVoices.Maximum; index++)
        {
            voices.Admit(cue: "step." + index / 4, rank: 1, loudness: 0.5, now: index, limit: 24).ShouldBe(
                    expected: index);
        }

        voices.Admit(cue: "cloth.move", rank: 0, loudness: 1, now: 30, limit: 24).ShouldBeNull();
        voices.Admit(cue: "hit.flesh.blade", rank: 4, loudness: 0.1, now: 31, limit: 24).ShouldBe(expected: 0);
        voices.Admit(cue: "step.9", rank: 1, loudness: 0.1, now: 32, limit: 24).ShouldBeNull();
        voices.Admit(cue: "step.5", rank: 1, loudness: 0.6, now: 33, limit: 24).ShouldBe(expected: 20);
        voices.Count.ShouldBe(expected: 24);
        int ended = 0;
        while (voices.Excess(limit: 5) is { } slot)
        {
            voices.Release(slot: slot);
            ended++;
        }

        ended.ShouldBe(expected: 19);
        voices.Admit(cue: "hurt", rank: 7, loudness: 1, now: 40, limit: 0).ShouldNotBeNull();
        voices.Count.ShouldBe(expected: 5);
    }

    /// <summary>A fifth instance of one effect takes the place of the weakest of the four.</summary>
    [Fact]
    public void Voices_OfOneEffect_AreFourAtMost()
    {
        var voices = new SoundVoices();
        for (int index = 0; index < 4; index++)
        {
            _ = voices.Admit(cue: "hit.flesh.fist", rank: 4, loudness: 0.4 + index * 0.1, now: index, limit: 24);
        }

        voices.Admit(cue: "hit.flesh.fist", rank: 4, loudness: 0.2, now: 9, limit: 24).ShouldBeNull();
        voices.Admit(cue: "hit.flesh.fist", rank: 5, loudness: 0.2, now: 9, limit: 24).ShouldBe(expected: 0);
        voices.Count.ShouldBe(expected: 4);
        foreach (string cue in SoundCues.All)
        {
            SoundRank.Overlap(cue: cue).ShouldBeLessThanOrEqualTo(expected: 4);
        }
    }

    /// <summary>In a full fight a landed kick counts as much as a hit, a heavy swing as much as a swing, getting up
    /// less, and blood least of all.</summary>
    [Theory]
    [InlineData("kick.hit", 4, 4)]
    [InlineData("kick.swing", 3, 4)]
    [InlineData("heavy.club.right", 3, 4)]
    [InlineData("fall.body", 3, 4)]
    [InlineData("effort.rise", 2, 4)]
    [InlineData("zombie.rise", 2, 4)]
    [InlineData("blood.splat", 0, 2)]
    public void Rank_OfTheSoundsOfAFight_FollowsWhatMatters(string cue, int rank, int overlap)
    {
        SoundCues.All.Contains(value: cue, comparer: StringComparer.Ordinal).ShouldBeTrue();
        SoundRank.Of(cue: cue).ShouldBe(expected: rank);
        SoundRank.Overlap(cue: cue).ShouldBe(expected: overlap);
    }

    /// <summary>A cross-fade keeps the power of the sum, so the music never dips or swells between two pieces.
    /// </summary>
    [Fact]
    public void Fader_BetweenTwoLoops_KeepsThePower()
    {
        var fader = new SoundFader(loops: ["a", "b"]);
        fader.Advance(target: "a", fade: 1, delta: 1);
        fader.Gain(loop: "a").ShouldBe(expected: 1, tolerance: 1e-9);
        for (int step = 0; step < 40; step++)
        {
            fader.Advance(target: "b", fade: 1, delta: 0.025);
            double power = Math.Pow(x: fader.Gain(loop: "a"), y: 2) + Math.Pow(x: fader.Gain(loop: "b"), y: 2);
            power.ShouldBe(expected: 1, tolerance: 1e-6);
        }

        fader.Gain(loop: "a").ShouldBe(expected: 0, tolerance: 1e-6);
        fader.Advance(target: null, fade: 1, delta: 2);
        fader.Gain(loop: "b").ShouldBe(expected: 0);
    }

    /// <summary>Danger brings the tense piece fast; it leaves slowly and only after some calm seconds.</summary>
    [Fact]
    public void Music_WithDanger_TurnsTenseFastAndCalmSlowly()
    {
        var director = new MusicDirector();
        Run(director: director, seconds: 8, night: false, danger: false);
        Gains(director: director).ShouldBe(expected: "1.00 0.00 0.00 | 1.00 0.00");
        Run(director: director, seconds: 2.6, night: false, danger: true);
        Gains(director: director).ShouldBe(expected: "0.00 0.00 1.00 | 1.00 0.00");
        Run(director: director, seconds: 5.5, night: false, danger: false);
        director.Music.Target.ShouldBe(expected: SoundCues.MusicTension);
        Run(director: director, seconds: 0.2, night: false, danger: true);
        Run(director: director, seconds: 5.5, night: false, danger: false);
        director.Music.Target.ShouldBe(expected: SoundCues.MusicTension);
        Run(director: director, seconds: 1, night: false, danger: false);
        director.Music.Target.ShouldBe(expected: SoundCues.MusicDay);
        director.Music.Gain(loop: SoundCues.MusicTension).ShouldBeGreaterThan(expected: 0.9);
        Run(director: director, seconds: 7, night: false, danger: false);
        Gains(director: director).ShouldBe(expected: "1.00 0.00 0.00 | 1.00 0.00");
    }

    /// <summary>Night changes the music and the outdoor bed together without a gap; the menu has only calm music.
    /// </summary>
    [Fact]
    public void Music_FromMenuToNight_ChangesCleanly()
    {
        var director = new MusicDirector();
        for (int step = 0; step < 40; step++)
        {
            director.Advance(moment: MusicMoment.Menu, delta: 0.1);
        }

        Gains(director: director).ShouldBe(expected: "0.00 1.00 0.00 | 0.00 0.00");
        Run(director: director, seconds: 9, night: false, danger: false);
        Run(director: director, seconds: 4, night: true, danger: false);
        double bed = Math.Pow(x: director.Ambience.Gain(loop: SoundCues.AmbienceDay), y: 2)
                + Math.Pow(x: director.Ambience.Gain(loop: SoundCues.AmbienceNight), y: 2);
        bed.ShouldBe(expected: 1, tolerance: 0.001);
        director.Ambience.Gain(loop: SoundCues.AmbienceNight).ShouldBeInRange(from: 0.5, to: 0.9);
        Run(director: director, seconds: 5, night: true, danger: false);
        Gains(director: director).ShouldBe(expected: "0.00 1.00 0.00 | 0.00 1.00");
    }

    /// <summary>A zombie that comes near, one at the camp and a fresh wound are danger; a distant one is not.</summary>
    [Theory]
    [InlineData(6_000, "idle", null, true)]
    [InlineData(12_000, "idle", null, false)]
    [InlineData(12_000, "walk", null, true)]
    [InlineData(30_000, "walk", null, false)]
    [InlineData(-60_000, "idle", null, true)]
    [InlineData(30_000, "walk", 1_000.0, true)]
    [InlineData(30_000, "walk", 9_000.0, false)]
    public void Danger_ForTheListener_ComesFromNearZombiesAndBlows(double x, string movement, double? woundAge,
            bool danger)
    {
        var stage = new SoundStage();
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: stage.Elapsed - woundAge);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: x, hostile: true, body: "CH-02", movement: movement);
        MusicDanger.Of(scene: new SoundScene
        {
            Frame = new Foundation.Inventory.EquipmentProjectionFrame(revision: 1, elapsed: stage.Elapsed, origin: 0,
                    ground: 0, actors: [.. stage.Actors.Values], corpses: [], arrows: []),
            Local = SoundStage.Me,
            Listener = (0, 0),
            Now = 0,
            Terrain = new SoundTerrain(patches: [], walls: [], camp: (-70_000, -50_000), night: false),
        }).ShouldBe(expected: danger);
    }

    private static void Run(MusicDirector director, double seconds, bool night, bool danger)
    {
        for (double left = seconds; left > 0.001; left -= 0.1)
        {
            director.Advance(moment: new MusicMoment { Running = true, Night = night, Danger = danger },
                    delta: Math.Min(val1: left, val2: 0.1));
        }
    }

    private static string Gains(MusicDirector director)
    {
        return string.Join(separator: " | ", values: new[] { director.Music, director.Ambience }.Select(
                selector: fader => string.Join(separator: ' ', values: fader.Loops.Select(selector: loop =>
                        FormattableString.Invariant(formattable: $"{fader.Gain(loop: loop):0.00}")))));
    }
}
