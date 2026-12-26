using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a character is heard as far as its sounds carry, with a figure or without one. It joins the distance of
/// the figures with the distance of the sounds, so nobody can change one of them alone (U-88).
/// </summary>
[Trait("Tier", "1")]
public sealed class CrowdStepsTests
{
    /// <summary>
    /// From the camera to behind the last sound a character makes the same sounds as one that always has a figure. A
    /// zombie is heard far outside the distance of the figures, and nothing at all where the sounds end.
    /// </summary>
    [Theory]
    [InlineData(true, "walk")]
    [InlineData(true, "jump")]
    [InlineData(false, "walk")]
    [InlineData(false, "faster")]
    [InlineData(false, "jump")]
    public void Sounds_EveryDistance_AreThoseOfAFigure(bool hostile, string movement)
    {
        var heard = new List<int>();
        for (int distance = 0; distance <= SoundSpace.Audible + 4000; distance += 1000)
        {
            foreach (int side in new[] { -1, 1 })
            {
                string[] sounds = Sounds(hostile: hostile, movement: movement, x: side * distance, figures: false);
                sounds.ShouldBe(expected: Sounds(hostile: hostile, movement: movement, x: side * distance,
                        figures: true), customMessage: distance.ToString(provider: CultureInfo.InvariantCulture));
                if (sounds.Length > 0)
                {
                    heard.Add(item: distance);
                }
            }
        }

        heard.ShouldContain(expected: 0);
        heard.Max().ShouldBeLessThan(expected: (int)SoundSpace.Audible);
        if (hostile || movement is "jump")
        {
            heard.Max().ShouldBeGreaterThan(expected: CrowdBudget.KeepSubunits);
        }
    }

    /// <summary>A zombie that comes nearer and gets its figure on the way loses or repeats at most one step.</summary>
    [Fact]
    public void Steps_OnTheWayToAFigure_GoOn()
    {
        var steps = new CrowdSteps(facts: _ => RigSamples.Facts());
        (RigMotion always, RigMotion figure) = (RigSamples.Motion(), RigSamples.Motion());
        var beats = new RigBeats();
        int expected = 0;
        for (int elapsed = 0; elapsed < 8000; elapsed += SoundStage.FrameMilliseconds)
        {
            EquipmentProjectionSubject zombie = SoundStage.Person(id: "z", x: 34_000 - (1.5 * elapsed), hostile: true,
                    movement: "walk");
            bool near = CrowdBudget.Near(x: zombie.At.x, camera: 0);
            expected += always.Advance(subject: zombie, elapsed: elapsed, cursor: null, work: null).Beats.Length;
            foreach (RigBeat beat in near ? figure.Advance(subject: zombie, elapsed: elapsed, cursor: null,
                    work: null).Beats : [])
            {
                beats.Add(actor: zombie, beat: beat);
            }

            steps.Advance(frame: Frame(elapsed: elapsed, actors: [zombie]), camera: 0, drawn: _ => near, beats: beats);
        }

        expected.ShouldBeGreaterThan(expected: 10);
        beats.Take().Count.ShouldBeInRange(from: expected - 1, to: expected + 1);
    }

    /// <summary>
    /// The figure and the far legs never follow a character at the same time, and nobody is followed where nothing can
    /// be heard.
    /// </summary>
    [Fact]
    public void Advance_FigureOrFarAway_IsNotFollowed()
    {
        var steps = new CrowdSteps(facts: _ => RigSamples.Facts());
        var beats = new RigBeats();
        EquipmentProjectionSubject[] zombies = [.. new[] { 5000, 35_000, 47_999, 48_000, -47_999, -60_000 }.Select(
                selector: x => SoundStage.Person(id: x.ToString(provider: CultureInfo.InvariantCulture), x: x,
                        hostile: true, movement: "walk"))];
        bool near = true;
        steps.Advance(frame: Frame(elapsed: 0, actors: zombies), camera: 0, drawn: subject => near
                && subject.At.x is 5000, beats: beats);
        steps.Count.ShouldBe(expected: 3);
        near = false;
        steps.Advance(frame: Frame(elapsed: 16, actors: zombies), camera: 0, drawn: _ => near, beats: beats);
        steps.Count.ShouldBe(expected: 4);
        steps.Advance(frame: Frame(elapsed: 32, actors: zombies), camera: 0, drawn: _ => true, beats: beats);
        steps.Count.ShouldBe(expected: 0);
        steps.Advance(frame: Frame(elapsed: 48, actors: []), camera: 0, drawn: _ => false, beats: beats);
        steps.Count.ShouldBe(expected: 0);
    }

    /// <summary>
    /// The largest crowd costs little: 300 walking zombies without a figure take at most 1 ms in a frame. The fastest
    /// of many equal frames counts, because work of other programs only makes a frame slower.
    /// </summary>
    [Fact]
    public void LargestCrowd_InAFrame_CostsLittle()
    {
        var steps = new CrowdSteps(facts: _ => RigSamples.Facts());
        var beats = new RigBeats();
        double best = double.PositiveInfinity;
        int sounded = 0;
        for (int index = 0; index < 200; index++)
        {
            EquipmentProjectionFrame frame = Frame(elapsed: index * 16, actors: [.. Enumerable.Range(start: 0,
                    count: 300).Select(selector: id => SoundStage.Person(id: "z" + id, x: 30_100 + id + (index * 24),
                            hostile: true, movement: "walk"))]);
            beats.Begin();
            long from = Stopwatch.GetTimestamp();
            steps.Advance(frame: frame, camera: 0, drawn: _ => false, beats: beats);
            best = Math.Min(val1: best, val2: Stopwatch.GetElapsedTime(startingTimestamp: from).TotalMilliseconds);
            steps.Count.ShouldBe(expected: 300);
            sounded += beats.Take().Count;
        }

        sounded.ShouldBeGreaterThan(expected: 300);
        TestContext.Current.TestOutputHelper?.WriteLine(message: FormattableString.Invariant(
                formattable: $"300 far zombies: {best:F3} ms in the fastest frame"));
        best.ShouldBeLessThanOrEqualTo(expected: 1);
    }

    /// <summary>
    /// Plays three seconds of one character around a place, with its moments from a figure at any distance or as the
    /// game finds them, and gets the sounds that were heard.
    /// </summary>
    private static string[] Sounds(bool hostile, string movement, int x, bool figures)
    {
        var stage = new SoundStage(local: null);
        stage.Actors.Clear();
        RigMotion motion = RigSamples.Motion();
        var steps = new CrowdSteps(facts: _ => RigSamples.Facts());
        var beats = new RigBeats();
        double speed = movement is "faster" ? 5 : 1.5;
        for (int frame = 0; frame < 190; frame++)
        {
            bool air = movement is "jump" && frame % 60 is >= 10 and < 40;
            EquipmentProjectionSubject actor = SoundStage.Person(id: "a", x: x + (speed * SoundStage.FrameMilliseconds
                    * (frame - 95)), hostile: hostile, body: hostile ? "CH-02" : "CH-01",
                    movement: movement is not "jump" ? movement : air ? "jump" : "idle", y: air ? 1500 : 0);
            stage.Actors["a"] = actor;
            bool drawn = figures || CrowdBudget.Near(x: x, camera: 0);
            foreach (RigBeat beat in drawn ? motion.Advance(subject: actor, elapsed: stage.Elapsed, cursor: null,
                    work: null).Beats : [])
            {
                beats.Add(actor: actor, beat: beat);
            }

            steps.Advance(frame: Frame(elapsed: stage.Elapsed, actors: [actor]), camera: 0, drawn: _ => drawn,
                    beats: beats);
            _ = stage.Play(beats: [.. beats.Take().Select(selector: moment => (moment.Actor.Id, moment.Beat.Kind,
                    moment.Beat.Strength))]);
        }

        return stage.Take();
    }

    private static EquipmentProjectionFrame Frame(long elapsed, EquipmentProjectionSubject[] actors)
    {
        return new EquipmentProjectionFrame(revision: elapsed, elapsed: elapsed, origin: 0, ground: 0,
                actors: [.. actors], corpses: [], arrows: [], impacts: []);
    }
}
