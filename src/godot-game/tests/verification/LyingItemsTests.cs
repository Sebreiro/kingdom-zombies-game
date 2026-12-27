using System;
using System.Linq;
using System.Text.Json;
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
    /// The meat of a dead animal is what its drawing shows. Something that a player drops there lies beside it.
    /// </summary>
    [Fact]
    public void Follow_ACarcass_ShowsOnlyWhatIsAdded()
    {
        var items = new LyingItems();
        items.Follow(world: World(), elapsed: 100);
        items.Follow(world: World(("carcass.a.d1.deer.1", ["IT-08"])), elapsed: 200);
        items.Current.ShouldBeEmpty();
        items.Follow(world: World(("carcass.a.d1.deer.1", ["IT-08", "IT-04"])), elapsed: 300);
        items.Current.ShouldHaveSingleItem().Definition.ShouldBe(expected: "IT-04");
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
