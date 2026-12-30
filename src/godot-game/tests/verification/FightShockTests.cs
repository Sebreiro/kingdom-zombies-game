using System;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Hud;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the hit pause of single actors and the kick of the drawn world.</summary>
[Trait("Tier", "1")]
public sealed class FightShockTests
{
    /// <summary>
    /// The drawn time stands still for the pause, then catches up without a jump and is the real one again. It never
    /// goes back, and other actors do not notice.
    /// </summary>
    [Fact]
    public void Drawn_HeldActor_StandsAndCatchesUpWithoutAJump()
    {
        var pause = new HitPause(length: 70);
        pause.Hold(actor: "a", at: 1000);
        long last = 990;
        for (long time = 990; time <= 1400; time++)
        {
            long drawn = pause.Drawn(actor: "a", elapsed: time);
            (drawn - last).ShouldBeInRange(from: 0, to: 2);
            (time - drawn).ShouldBeInRange(from: 0, to: 71);
            if (time is >= 1000 and <= 1070)
            {
                drawn.ShouldBe(expected: 1000);
            }

            pause.Drawn(actor: "b", elapsed: time).ShouldBe(expected: time);
            last = drawn;
        }

        last.ShouldBe(expected: 1400);
    }

    /// <summary>A body that a crowd hits all the time still moves on, never more than one pause behind.</summary>
    [Fact]
    public void Hold_HitAgainAndAgain_NeverStopsTheActor()
    {
        var pause = new HitPause(length: 70);
        long last = 0;
        for (long time = 1000; time <= 5000; time += 16)
        {
            pause.Hold(actor: "a", at: time);
            long drawn = pause.Drawn(actor: "a", elapsed: time);
            drawn.ShouldBeGreaterThanOrEqualTo(expected: last);
            (time - drawn).ShouldBeInRange(from: 0, to: 71);
            last = drawn;
        }
    }

    /// <summary>The pause holds a bounded number of actors, and none when it is off or cleared.</summary>
    [Fact]
    public void Hold_ManyActorsOffOrCleared_KeepsTheRealTime()
    {
        var pause = new HitPause(length: 70);
        for (int actor = 0; actor < 1000; actor++)
        {
            pause.Hold(actor: "a" + actor, at: 1000);
        }

        pause.Drawn(actor: "a0", elapsed: 1050).ShouldBe(expected: 1000);
        pause.Drawn(actor: "a999", elapsed: 1050).ShouldBe(expected: 1050);
        pause.Hold(actor: "late", at: 2000);
        pause.Drawn(actor: "late", elapsed: 2050).ShouldBe(expected: 2000);
        pause.On = false;
        pause.Drawn(actor: "late", elapsed: 2050).ShouldBe(expected: 2050);
        pause.On = true;
        pause.Clear();
        pause.Drawn(actor: "late", elapsed: 2050).ShouldBe(expected: 2050);
    }

    /// <summary>The world jumps against the blow and comes back ever slower, within the time of the kick.</summary>
    [Fact]
    public void Offset_AfterAKick_FallsToNothing()
    {
        KickNumbers numbers = FightSamples.Packaged().Kick;
        var kick = new CameraKick(numbers: numbers);
        kick.Offset(now: 500).ShouldBe(expected: (0, 0));
        kick.Kick(way: (3, 0), strength: 1, distance: 0, now: 1000);
        kick.Offset(now: 1000).ShouldBe(expected: (-numbers.Pixels, 0));
        double last = numbers.Pixels;
        for (double time = 1010; time < 1000 + numbers.Length; time += 10)
        {
            (double x, double y) = kick.Offset(now: time);
            (-x).ShouldBeInRange(from: 0, to: last - 0.001);
            y.ShouldBe(expected: 0);
            last = -x;
        }

        kick.Offset(now: 1000 + (numbers.Length / 2)).x.ShouldBe(expected: -numbers.Pixels / 4, tolerance: 0.001);
        kick.Offset(now: 1000 + numbers.Length).ShouldBe(expected: (0, 0));
        kick.Offset(now: 900).ShouldBe(expected: (0, 0));
    }

    /// <summary>A blow upwards never sinks the world below the hills; one downwards lifts it.</summary>
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(1, -1)]
    public void Kick_UpOrDown_NeverSinksTheWorld(double fall, int sign)
    {
        var kick = new CameraKick(numbers: FightSamples.Packaged().Kick);
        kick.Kick(way: (1, fall), strength: 1, distance: 0, now: 1000);
        (double x, double y) = kick.Offset(now: 1000);
        Math.Sign(value: y).ShouldBe(expected: sign);
        x.ShouldBeLessThan(expected: 0);
    }

    /// <summary>
    /// A kick starts as far after the last frame as its hit does. When the run time jumps after a stall it does not
    /// wait for the length of the jump, and without a frame before it starts at once.
    /// </summary>
    [Fact]
    public void Start_AfterAStall_IsWithinOneFrame()
    {
        CameraKick.Start(now: 5000, at: 1016, elapsed: 1000).ShouldBe(expected: 5016);
        CameraKick.Start(now: 5000, at: 990, elapsed: 1000).ShouldBe(expected: 4990);
        CameraKick.Start(now: 5000, at: 9000, elapsed: 1000).ShouldBe(expected: 5050);
        CameraKick.Start(now: 5000, at: 9000, elapsed: null).ShouldBe(expected: 5000);
    }

    /// <summary>A far or weak hit moves it less, and many hits together never more than one.</summary>
    [Fact]
    public void Kick_StrengthDistanceAndCrowd_BoundTheOffset()
    {
        KickNumbers numbers = FightSamples.Packaged().Kick;
        Moved(strength: 0.5, distance: 0).ShouldBe(expected: numbers.Pixels / 2, tolerance: 0.001);
        Moved(strength: 1, distance: (numbers.FullRange + numbers.Range) / 2).ShouldBe(expected: numbers.Pixels / 2,
                tolerance: 0.001);
        Moved(strength: 1, distance: numbers.Range).ShouldBe(expected: 0);
        Moved(strength: double.NaN, distance: 0).ShouldBe(expected: 0);
        Moved(strength: 9, distance: 0).ShouldBe(expected: numbers.Pixels, tolerance: 0.001);
        var crowd = new CameraKick(numbers: numbers);
        for (int hit = 0; hit < 500; hit++)
        {
            crowd.Kick(way: (hit % 2 == 0 ? 1 : -1, 0.2), strength: 1, distance: 0, now: hit * 5);
            (double x, double y) = crowd.Offset(now: hit * 5);
            Math.Sqrt(d: (x * x) + (y * y)).ShouldBeLessThanOrEqualTo(expected: numbers.Pixels + 0.001);
        }

        crowd.On = false;
        crowd.Offset(now: 2495).ShouldBe(expected: (0, 0));

        double Moved(double strength, double distance)
        {
            var kick = new CameraKick(numbers: numbers);
            kick.Kick(way: (1, 0), strength: strength, distance: distance, now: 0);
            return -kick.Offset(now: 0).x;
        }
    }

    /// <summary>
    /// The stored camera never changes: the frames of the game with kicks, which move the world only after everything
    /// read it and put it back before anything reads it again, smooth to the same place as those without.
    /// </summary>
    [Fact]
    public void Offset_ShownBetweenTwoFrames_LeavesTheStoredCamera()
    {
        var kick = new CameraKick(numbers: FightSamples.Packaged().Kick);
        double calm = WorldCamera.Offset(camera: 0).X;
        double stored = calm;
        bool moved = false;
        for (int frame = 0; frame < 120; frame++)
        {
            double now = frame * 16;
            kick.Kick(way: (1, 0), strength: 1, distance: 0, now: now);
            calm = Smooth(offset: calm);
            stored = Smooth(offset: stored);
            double drawn = stored + kick.Offset(now: now).x;
            moved |= drawn < stored;
            stored.ShouldBe(expected: calm);
        }

        moved.ShouldBeTrue();

        static double Smooth(double offset)
        {
            double shown = WorldCamera.At(worldOffsetX: offset);
            return WorldCamera.Offset(camera: shown + ((400 - shown) * 0.1)).X;
        }
    }
}
