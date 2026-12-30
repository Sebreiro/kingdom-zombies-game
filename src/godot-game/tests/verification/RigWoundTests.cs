using System.Collections.Generic;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigFightSamples;
using static KingdomZombies.Verification.Tests.RigSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies how a drawn body shows that little health is left.</summary>
[Trait("Tier", "1")]
public sealed class RigWoundTests
{
    /// <summary>A hurt zombie limps and never holds its side; a healthy one does not limp.</summary>
    [Fact]
    public void Zombie_Limps()
    {
        RigFrame hurt = Show(hostile: true, fight: _ => Fighter(hostile: true, hurt: true, movement: "walk"))[2000];
        (hurt.Limp, hurt.PressLeft, hurt.PressRight, hurt.Hurt).ShouldBe(expected: (1, 0, 0, 0));
        Show(hostile: true, fight: _ => Fighter(hostile: true, movement: "walk"))[2000].Limp.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A hurt survivor bends and presses an empty hand on its side, the right one first; full hands press nothing.
    /// </summary>
    [Theory]
    [InlineData(false, false, 0, 1)]
    [InlineData(true, false, 1, 0)]
    [InlineData(false, true, 0, 1)]
    [InlineData(true, true, 0, 0)]
    public void Survivor_PressesAFreeHand(bool right, bool left, int pressLeft, int pressRight)
    {
        EquipmentProjectionLayer? near = right ? Bat : null;
        EquipmentProjectionLayer? far = left ? Knife : null;
        Dictionary<long, RigFrame> frames = Show(fight: _ => Fighter(hurt: true, right: near, left: far));
        frames[Start].Hurt.ShouldBeInRange(from: 0.01, to: 0.1);
        (frames[2000].Hurt, frames[2000].PressLeft, frames[2000].PressRight, frames[2000].Limp)
                .ShouldBe(expected: (1, pressLeft, pressRight, 0));
    }

    /// <summary>The hand leaves the wound for its own strike and stays there for one of the other hand.</summary>
    [Theory]
    [InlineData("left", 0)]
    [InlineData("right", 1)]
    public void Survivor_NeedsTheHandForItsStrike(string hand, int pressed)
    {
        Dictionary<long, RigFrame> frames = Show(fight: time => Fighter(hurt: true, right: Bat,
                strike: time < 2000 ? null : 2000, hand: time < 2000 ? null : (hand, 1)));
        frames[1990].PressLeft.ShouldBe(expected: 1);
        frames[2100].PressLeft.ShouldBe(expected: pressed);
        frames[2020].Hurt.ShouldBe(expected: 0);
        frames[2100].Hurt.ShouldBe(expected: 0);
    }

    /// <summary>A body on the ground shows neither the bend nor the hand, and a wound that heals fades.</summary>
    [Fact]
    public void Wounds_MakeWay()
    {
        RigFrame lying = Show(fight: _ => Fighter(hurt: true, fall: Fall()))[Start + 500];
        (lying.Hurt, lying.PressRight).ShouldBe(expected: (0, 0));
        Dictionary<long, RigFrame> healed = Show(fight: time => Fighter(hurt: time < 2000));
        healed[2050].Hurt.ShouldBeInRange(from: 0.5, to: 0.95);
        healed[2500].Hurt.ShouldBe(expected: 0);
    }

    /// <summary>The wounds change no speed of the legs.</summary>
    [Fact]
    public void Wounds_KeepTheStep()
    {
        List<RigFrame> hurt = Play(motion: Motion(), from: 0, until: 2000, actor: time => Fighter(hurt: true,
                movement: "walk", x: time * 1.5));
        List<RigFrame> well = Play(motion: Motion(), from: 0, until: 2000, actor: time => Fighter(movement: "walk",
                x: time * 1.5));
        hurt[^1].LocoSeek.ShouldBe(expected: well[^1].LocoSeek);
    }
}
