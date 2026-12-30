using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigFightSamples;
using static KingdomZombies.Verification.Tests.RigSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the drawn blows that need time: the wind-up of a zombie, the heavy blow of a player and the kick.
/// </summary>
[Trait("Tier", "1")]
public sealed class RigWindUpTests
{
    /// <summary>
    /// The arm of a zombie goes up and back during the whole wind-up, the drawn contact is at the landing time of the
    /// host for the quick and for the slow kinds, and the swing follows.
    /// </summary>
    [Theory]
    [InlineData(250)]
    [InlineData(450)]
    [InlineData(700)]
    public void WindUp_OfAZombie_LandsWhenTheHostSays(int lands)
    {
        Dictionary<long, RigFrame> frames = Show(hostile: true, fight: _ => Fighter(hostile: true, strike: Start,
                windUp: WindUp(lands: lands)));
        frames[Start].WindUp.ShouldBe(expected: 0, tolerance: 0.01);
        frames[Start].ActSeek.ShouldBe(expected: 0, tolerance: 0.01);
        RigFrame top = frames[Start + ((lands - 80) / 10 * 10)];
        top.WindUp.ShouldBeGreaterThan(expected: 0.9);
        top.ActSeek.ShouldBeLessThanOrEqualTo(expected: 0.1);
        double[] rise = [.. frames.Where(predicate: frame => frame.Key >= Start && frame.Key <= Start + (lands * 0.6))
                .Select(selector: frame => frame.Value.WindUp)];
        rise.ShouldBeInOrder();
        frames[Start + lands].ActSeek.ShouldBe(expected: 0.18, tolerance: 0.001);
        frames[Start + lands - 10].ActSeek.ShouldBeLessThan(expected: 0.18);
        frames[Start + lands + 200].ActSeek.ShouldBeGreaterThan(expected: 0.18);
        frames[Start + lands + 200].WindUp.ShouldBe(expected: 0);
    }

    /// <summary>A wind-up that the host ends without a blow never reaches the contact; the arm sinks.</summary>
    [Fact]
    public void WindUp_OfAZombieThatIsCancelled_SinksWithoutABlow()
    {
        Dictionary<long, RigFrame> frames = Show(hostile: true, fight: time => Fighter(hostile: true, strike: Start,
                windUp: time < Start + 300 ? WindUp(lands: 450) : null));
        frames.Values.Max(selector: frame => frame.ActSeek).ShouldBeLessThanOrEqualTo(expected: 0.1);
        double[] sink = [.. Enumerable.Range(start: 29, count: 30)
                .Select(selector: step => frames[Start + (step * 10)].FullMix)];
        sink.ShouldBeInOrder(expectedSortDirection: SortDirection.Descending);
        sink.Zip(second: sink.Skip(count: 1)).ShouldAllBe(elementPredicate: pair => pair.First - pair.Second < 0.1);
        sink[^1].ShouldBe(expected: 0);
        frames[Start + 600].WindUp.ShouldBe(expected: 0);
    }

    /// <summary>
    /// The heavy blow follows the published hand and the style of its weapon, holds its wind-up until shortly before
    /// the landing, lands with the host, and comes back to the guard.
    /// </summary>
    [Theory]
    [InlineData("right", "heavy_right_swing")]
    [InlineData("left", "heavy_left_thrust")]
    public void HeavyBlow_HoldsAndLandsWhenTheHostSays(string hand, string clip)
    {
        Dictionary<long, RigFrame> frames = Show(fight: _ => Fighter(right: Bat, left: Knife, strike: Start,
                heavy: true, hand: (hand, 1), windUp: WindUp(lands: 600, hand: hand)));
        frames[Start + 100].Act.ShouldBe(expected: clip);
        frames[Start + 250].ActSeek.ShouldBeInRange(from: 0.2, to: 0.32);
        frames[Start + 500].ActSeek.ShouldBeInRange(from: 0.2, to: 0.32);
        frames[Start + 600].ActSeek.ShouldBe(expected: 0.4, tolerance: 0.001);
        frames[Start + 800].ActSeek.ShouldBe(expected: 0.6, tolerance: 0.001);
        frames[Start + 1900].FullMix.ShouldBe(expected: 0);
        frames[Start + 1900].IdleBlend.ShouldBe(expected: 1);
    }

    /// <summary>A heavy blow that is cancelled fades out of its wind-up and never lands.</summary>
    [Fact]
    public void HeavyBlow_ThatIsCancelled_Relaxes()
    {
        Dictionary<long, RigFrame> frames = Show(fight: time => Fighter(right: Bat, strike: time < Start + 300 ? Start
                : null, heavy: time < Start + 300, hand: ("right", 1),
                windUp: time < Start + 300 ? WindUp(lands: 400, hand: "right") : null));
        frames.Values.Max(selector: frame => frame.ActSeek).ShouldBeLessThanOrEqualTo(expected: 0.32);
        frames[Start + 310].FullMix.ShouldBeInRange(from: 0.8, to: 0.99);
        frames[Start + 600].FullMix.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A strike of the other hand shows during the wind-up, and the heavy blow is back for its landing.
    /// </summary>
    [Fact]
    public void HeavyBlow_LetsTheOtherHandStrike()
    {
        Dictionary<long, RigFrame> frames = Show(fight: time => Fighter(right: Bat, left: Knife,
                strike: time < Start + 100 ? Start : Start + 100, heavy: time < Start + 100,
                hand: time < Start + 100 ? ("right", 1) : ("left", 1), windUp: WindUp(lands: 600, hand: "right")));
        frames[Start + 90].Act.ShouldBe(expected: "heavy_right_swing");
        frames[Start + 150].Act.ShouldBe(expected: "strike_left_thrust_a");
        frames[Start + 150].ActSeek.ShouldBe(expected: 0.18, tolerance: 0.001);
        frames[Start + 600].Act.ShouldBe(expected: "heavy_right_swing");
        frames[Start + 600].ActSeek.ShouldBe(expected: 0.4, tolerance: 0.001);
    }

    /// <summary>
    /// The leg is out at once: the clip begins at the raised knee and meets the target 50 ms later. A kick at a walk
    /// is shorter, and the whole body shows both.
    /// </summary>
    [Theory]
    [InlineData("idle", 640, 660)]
    [InlineData("walk", 320, 340)]
    public void Kick_IsOutAtOnce(string movement, int shown, int over)
    {
        Dictionary<long, RigFrame> frames = Show(fight: _ => Fighter(movement: movement, shove: Start));
        frames[Start].Act.ShouldBe(expected: "kick");
        frames[Start].ActSeek.ShouldBe(expected: 0.07, tolerance: 0.001);
        frames[Start + 50].ActSeek.ShouldBe(expected: 0.14, tolerance: 0.001);
        frames[Start + 50].FullMix.ShouldBe(expected: 1);
        frames[Start + 50].UpperMix.ShouldBe(expected: 0);
        frames[Start + shown].FullMix.ShouldBe(expected: 1);
        frames[Start + over].FullMix.ShouldBeLessThan(expected: 1);
        frames[Start + 1000].FullMix.ShouldBe(expected: 0);
    }

    /// <summary>A machine whose clock is a little behind the published start shows the start and no error.</summary>
    [Fact]
    public void Blows_BeforeTheirStart_ShowNothingWrong()
    {
        RigFrame frame = Motion().Advance(subject: Fighter(hostile: true, strike: Start, windUp: WindUp(lands: 450)),
                elapsed: Start - 30, cursor: null, work: null);
        frame.ActSeek.ShouldBe(expected: 0);
        frame.WindUp.ShouldBe(expected: 0);
        Motion().Advance(subject: Fighter(shove: Start), elapsed: Start - 30, cursor: null, work: null).Act
                .ShouldBeNull();
    }
}
