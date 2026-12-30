using System;
using System.Linq;
using KingdomZombies.Foundation.Fight;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves how the stains of bodies and weapons rise, mix, fade and stay bounded.</summary>
[Trait("Tier", "1")]
public sealed class StainMemoryTests
{
    /// <summary>Each hit adds its share up to a full stain, and time takes it away again.</summary>
    [Fact]
    public void Of_HitsAndTime_RiseAndFade()
    {
        StainNumbers numbers = Numbers;
        var stains = new StainMemory(numbers: numbers);
        stains.Of(key: "a", elapsed: 0).Level.ShouldBe(expected: 0);
        stains.Body(actor: "a", damage: 20, colour: _red, at: 1000);
        double once = stains.Of(key: "a", elapsed: 1000).Level;
        once.ShouldBe(expected: 20 * numbers.BodyPerDamage, tolerance: 1e-9);
        stains.Body(actor: "a", damage: 20, colour: _red, at: 1000);
        stains.Of(key: "a", elapsed: 1000).Level.ShouldBe(expected: once * 2, tolerance: 1e-9);
        stains.Of(key: "a", elapsed: 1000 + (once * numbers.Length)).Level.ShouldBe(expected: once, tolerance: 1e-9);
        stains.Of(key: "a", elapsed: 2000 + (2 * once * numbers.Length)).Level.ShouldBe(expected: 0);
        stains.Body(actor: "a", damage: 100_000, colour: _red, at: 2000);
        stains.Of(key: "a", elapsed: 2000).Level.ShouldBe(expected: 1);
    }

    /// <summary>A blow without a loss stains nothing, and each weapon of an actor has its own stain.</summary>
    [Fact]
    public void Weapon_EachItem_HasItsOwnStain()
    {
        var stains = new StainMemory(numbers: Numbers);
        stains.Body(actor: "a", damage: 0, colour: _red, at: 0);
        stains.Body(actor: "a", damage: double.NaN, colour: _red, at: 0);
        stains.Weapon(actor: "a", item: "IT-03", damage: 10, colour: _red, at: 0);
        stains.Count.ShouldBe(expected: 1);
        stains.Of(key: StainMemory.Weapon(actor: "a", item: "IT-03"), elapsed: 0).Level.ShouldBeGreaterThan(
                expected: 0);
        stains.Of(key: StainMemory.Weapon(actor: "a", item: "IT-06"), elapsed: 0).Level.ShouldBe(expected: 0);
        stains.Of(key: "a", elapsed: 0).Level.ShouldBe(expected: 0);
    }

    /// <summary>A weapon that hit a person and then as hard a zombie carries the blood of both.</summary>
    [Fact]
    public void Of_TwoColours_MixesThem()
    {
        var dark = new FightColour { Red = 0, Green = 0, Blue = 0 };
        var stains = new StainMemory(numbers: Numbers);
        stains.Weapon(actor: "a", item: "x", damage: 10, colour: _red, at: 0);
        stains.Weapon(actor: "a", item: "x", damage: 10, colour: dark, at: 0);
        stains.Of(key: StainMemory.Weapon(actor: "a", item: "x"), elapsed: 0).Colour.Red.ShouldBe(expected: 0.5,
                tolerance: 1e-9);
    }

    /// <summary>A long run keeps a bounded number of stains, and none shows with blood off.</summary>
    [Fact]
    public void Body_ManyActorsOrOff_StaysBoundedAndHidden()
    {
        var stains = new StainMemory(numbers: Numbers);
        for (int actor = 0; actor < 2000; actor++)
        {
            stains.Body(actor: "a" + actor, damage: 30, colour: _red, at: actor * 10);
        }

        stains.Count.ShouldBeLessThanOrEqualTo(expected: 256);
        stains.Of(key: "a1999", elapsed: 19_990).Level.ShouldBeGreaterThan(expected: 0);
        stains.Of(key: "a0", elapsed: 19_990).Level.ShouldBe(expected: 0);
        stains.On = false;
        stains.Of(key: "a1999", elapsed: 19_990).Level.ShouldBe(expected: 0);
        stains.On = true;
        stains.Clear();
        stains.Count.ShouldBe(expected: 0);
    }

    /// <summary>A stain that faded away is forgotten, so that nobody asks for blood after the last one.</summary>
    [Fact]
    public void Fade_StainsThatAreOver_LeaveTheMemory()
    {
        StainNumbers numbers = Numbers;
        var stains = new StainMemory(numbers: numbers);
        stains.Body(actor: "a", damage: 20, colour: _red, at: 1000);
        stains.Weapon(actor: "b", item: "IT-03", damage: 100_000, colour: _red, at: 1000);
        double over = 1001 + (20 * numbers.BodyPerDamage * numbers.Length);
        stains.Fade(elapsed: 1000);
        stains.Count.ShouldBe(expected: 2);
        stains.Fade(elapsed: over);
        stains.Count.ShouldBe(expected: 1);
        stains.Of(key: StainMemory.Weapon(actor: "b", item: "IT-03"), elapsed: over).Level.ShouldBeGreaterThan(
                expected: 0);
        stains.Fade(elapsed: 1001 + numbers.Length);
        stains.Count.ShouldBe(expected: 0);
    }

    /// <summary>
    /// After the first blood of a run three hundred clean bodies ask for their stains in every frame, and it allocates
    /// nothing. Another weapon or another actor still gets its own keys.
    /// </summary>
    [Fact]
    public void Keys_OfCleanBodies_CostNothing()
    {
        var stains = new StainMemory(numbers: Numbers);
        stains.Body(actor: "somebody", damage: 20, colour: _red, at: 0);
        string[] actors = [.. Enumerable.Range(start: 0, count: 300).Select(selector: body => "z" + body)];
        StainKeys[] keys = [.. actors.Select(selector: _ => new StainKeys())];
        _ = Frame();
        long before = GC.GetAllocatedBytesForCurrentThread();
        double level = 0;
        for (int frame = 0; frame < 60; frame++)
        {
            level += Frame();
        }

        (GC.GetAllocatedBytesForCurrentThread() - before).ShouldBe(expected: 0);
        level.ShouldBe(expected: 0);

        StainKeys one = keys[0];
        one.Follow(actor: "z0", right: "IT-03", left: "");
        one.Weapon(right: true).ShouldBe(expected: StainMemory.Weapon(actor: "z0", item: "IT-03"));
        one.Weapon(right: false).ShouldBe(expected: StainMemory.Weapon(actor: "z0", item: ""));
        one.Follow(actor: "z1", right: "IT-03", left: "");
        one.Weapon(right: true).ShouldBe(expected: StainMemory.Weapon(actor: "z1", item: "IT-03"));
        one.Fist(right: false).ShouldBe(expected: StainMemory.Weapon(actor: "z1", item: StainMemory.Fist(
                right: false)));

        double Frame()
        {
            double sum = 0;
            stains.Fade(elapsed: 0);
            for (int body = 0; body < actors.Length; body++)
            {
                keys[body].Follow(actor: actors[body], right: "IT-06", left: "");
                sum += stains.Of(key: actors[body], elapsed: 0).Level
                        + stains.Of(key: keys[body].Weapon(right: true), elapsed: 0).Level
                        + stains.Of(key: keys[body].Fist(right: true), elapsed: 0).Level;
            }

            return sum;
        }
    }

    private static readonly FightColour _red = new() { Red = 1, Green = 0, Blue = 0 };

    private static StainNumbers Numbers => FightSamples.Packaged().Stains;
}
