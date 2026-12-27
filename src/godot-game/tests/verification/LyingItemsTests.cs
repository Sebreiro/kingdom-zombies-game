using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies what the picture knows about the items that lie on the ground.</summary>
[Trait("Tier", "1")]
public sealed class LyingItemsTests
{
    /// <summary>
    /// What is there in the first state lies there; what comes later was dropped at that moment and stays the same item
    /// from then on.
    /// </summary>
    [Fact]
    public void Follow_ANewItem_HasJustBeenDropped()
    {
        var items = new LyingItems();
        items.Follow(world: World(("run.pile.1", ["IT-01"])), elapsed: 100);
        items.Current.ShouldHaveSingleItem().DroppedAt.ShouldBeNull();
        items.Follow(world: World(("run.pile.1", ["IT-01", "IT-03", "IT-01"])), elapsed: 200);
        items.Follow(world: World(("run.pile.1", ["IT-01", "IT-03", "IT-01"])), elapsed: 300);
        items.Current.Select(selector: item => (item.Key, item.DroppedAt)).ShouldBe(expected:
        [
            ("run.pile.1/IT-01/0", null), ("run.pile.1/IT-01/1", 200), ("run.pile.1/IT-03/0", 200),
        ], ignoreOrder: true);
        items.Current.ShouldAllBe(elementPredicate: item => item.At.x == 5000 && item.At.y == 0);
    }

    /// <summary>An item that somebody takes is gone, and the same kind falls again when it is dropped again.</summary>
    [Fact]
    public void Follow_ATakenItem_IsGoneAndFallsAgain()
    {
        var items = new LyingItems();
        items.Follow(world: World(("run.pile.1", ["IT-03"])), elapsed: 100);
        items.Follow(world: World(), elapsed: 200);
        items.Current.ShouldBeEmpty();
        items.Follow(world: World(("run.pile.1", ["IT-03"])), elapsed: 300);
        items.Current.ShouldHaveSingleItem().DroppedAt.ShouldBe(expected: 300);
    }

    /// <summary>
    /// The state names only the first items of a large pile. When one of them is taken, the next one was there all the
    /// time and does not fall.
    /// </summary>
    [Fact]
    public void Follow_AFullPile_ShowsTheNextItemAtRest()
    {
        string[] full = [.. Enumerable.Repeat(element: "IT-01", count: FoundationProtocol.MaximumLyingItems)];
        var items = new LyingItems();
        items.Follow(world: World(), elapsed: 100);
        items.Follow(world: World(("run.pile.1", full)), elapsed: 200);
        items.Follow(world: World(("run.pile.1", [.. full.Skip(count: 1), "IT-04"])), elapsed: 300);
        items.Current.Single(predicate: item => item.Definition is "IT-04").DroppedAt.ShouldBeNull();
        items.Follow(world: World(("run.pile.1", ["IT-04"])), elapsed: 400);
        items.Follow(world: World(("run.pile.1", ["IT-04", "IT-03"])), elapsed: 500);
        items.Current.Select(selector: item => (item.Definition, item.DroppedAt)).ShouldBe(
                expected: [("IT-04", null), ("IT-03", 500)]);
    }

    /// <summary>Only a state in which something is new, gone or moved asks for a new picture.</summary>
    [Fact]
    public void Follow_TheSameState_ChangesNothing()
    {
        var items = new LyingItems();
        items.Follow(world: World(("run.pile.1", ["IT-03"])), elapsed: 100).ShouldBeTrue();
        LyingItem before = items.Current.ShouldHaveSingleItem();
        items.Follow(world: World(("run.pile.1", ["IT-03"])), elapsed: 200).ShouldBeFalse();
        items.Current.ShouldHaveSingleItem().ShouldBeSameAs(expected: before);
        items.Follow(world: World(("run.pile.1", ["IT-04"])), elapsed: 300).ShouldBeTrue();
        items.Follow(world: World(), elapsed: 400).ShouldBeTrue();
        items.Follow(world: World(), elapsed: 500).ShouldBeFalse();
    }

    /// <summary>Another run begins with everything at rest.</summary>
    [Fact]
    public void Follow_AnotherRun_StartsAnew()
    {
        var items = new LyingItems();
        items.Follow(world: World(("run.pile.1", ["IT-03"])), elapsed: 9000);
        items.Follow(world: World(("run.pile.1", ["IT-03"]), ("run.pile.2", ["IT-04"])), elapsed: 50);
        items.Current.Select(selector: item => item.DroppedAt).ShouldBe(expected: [null, null]);
    }

    private static JsonElement World(params (string id, string[] items)[] piles)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Loot = piles.Select(selector: pile => new
            {
                Id = pile.id,
                X = 5000,
                Y = 0,
                Kind = "Pile",
                Items = pile.items,
            }).Append(element: new { Id = "stash", X = 0, Y = 0, Kind = "Stash", Items = Array.Empty<string>() }),
        });
    }
}
