using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Network;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies what everybody learns about the items that lie on the ground.</summary>
[Trait("Tier", "1")]
public sealed class LootProjectionTests
{
    /// <summary>
    /// A dropped item lies on the ground below the character and has its kind in the public world. Taken out of the
    /// opened pile, as from a dead body, it is in the hand and no longer on the ground.
    /// </summary>
    [Fact]
    public void Loot_ADroppedItem_LiesThereUntilItIsTaken()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController controller = SurvivorsMeleeTests.Control();
        InventoryItem shirt = session.Inventory.Items[0];
        InventoryItem pants = session.Inventory.Items[1];
        Drop(session: session, item: shirt, sequence: 1);
        Drop(session: session, item: pants, sequence: 2);
        JsonElement pile = Piles(session: session).ShouldHaveSingleItem();
        Kinds(row: pile).ShouldBe(expected: [shirt.DefinitionId, pants.DefinitionId]);
        RunWorld world = CampSeamTests.Root(session: session).World;
        pile.GetProperty(propertyName: "Y").GetInt64().ShouldBe(expected: world.Origin.Y
                + world.GroundContactSubunits);

        string id = pile.GetProperty(propertyName: "Id").GetString().ShouldNotBeNull();
        ItemActionOutcome opened = session.ItemActions.Submit(controller: controller, sequence: 3,
                request: new SelectTargetRequest(target: new ExternalAccessTarget(kind: WorldAccess.Pile, id: id)));
        opened.Status.ShouldBe(expected: ItemActionStatus.Ready);
        opened.View.ShouldNotBeNull().External.Select(selector: item => item.Id).ShouldBe(
                expected: [shirt.Id, pants.Id]);
        session.ItemActions.Submit(controller: controller, sequence: 4, request: new PlaceItemRequest(
                expected: session.Inventory.PathTo(itemId: shirt.Id).ShouldNotBeNull(), token: 3,
                destination: new Equipment(survivorId: SurvivorsMeleeTests.Owner, slot: "torso-clothing"))).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
        Kinds(row: Piles(session: session).ShouldHaveSingleItem()).ShouldBe(expected: [pants.DefinitionId]);
    }

    /// <summary>
    /// The meat of a dead animal is what its drawing shows, also for somebody who joins later. What a player drops
    /// there has a name of its own.
    /// </summary>
    [Fact]
    public void Loot_ACarcass_NamesEverythingButTheMeat()
    {
        FoundationSession session = CampSafetyTests.Plain();
        string meat = session.Definitions.Camp.Wildlife.MeatItemId;
        CampHaulTests.Pile(session: session, pileId: CampWildlifeResources.CarcassId(animalId: "a.d1.deer.1"),
                x: -9000, items: [(meat, 3), ("IT-01", 5)]);
        CampHaulTests.Pile(session: session, pileId: "pile.meat", x: -8000, items: [(meat, 3)]);
        Piles(session: session).Select(selector: row => string.Join(separator: ",", values: Kinds(row: row)))
                .ShouldBe(expected: ["IT-01", meat], ignoreOrder: true);
    }

    /// <summary>A pile names no more items than a row may hold, and every other place of loot names none.</summary>
    [Fact]
    public void Loot_ManyItems_AreNamedUpToTheLimit()
    {
        LootProjections.MostItems.ShouldBe(expected: FoundationProtocol.MaximumLyingItems);
        FoundationSession session = SurvivorsMeleeTests.Start();
        Drop(session: session, item: session.Inventory.Items[0], sequence: 1);
        InventoryItem first = session.Inventory.Items.Single(predicate: item => item.Location is Ground);
        long next = session.Inventory.NextItemId;
        InventoryItem[] more = [.. Enumerable.Range(start: 0, count: 60).Select(selector: number =>
                new InventoryItem(id: next + number, definitionId: first.DefinitionId, quantity: first.Quantity,
                        condition: first.Condition, location: first.Location, storageGrid: first.StorageGrid))];
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.AddRange(
                items: more), nextItemId: next + more.Length)).ShouldBeTrue();
        JsonElement[] rows = Rows(session: session);
        Kinds(row: Piles(session: session).ShouldHaveSingleItem()).Length.ShouldBe(
                expected: LootProjections.MostItems);
        rows.Where(predicate: row => row.GetProperty(propertyName: "Kind").GetString() is not "Pile")
                .ShouldAllBe(elementPredicate: row => row.GetProperty(propertyName: "Items").GetArrayLength() == 0);
        foreach (JsonElement row in rows)
        {
            FoundationProtocol.ValidatePublicRow(collection: "Loot", row: row);
        }
    }

    /// <summary>A row whose items are too many, too long or no names is refused.</summary>
    [Fact]
    public void Loot_WrongItems_AreRefused()
    {
        string longest = "".PadLeft(totalWidth: 32, paddingChar: 'a');
        foreach (object items in new object[]
        {
            Many(count: 24), new[] { longest }, Array.Empty<string>(),
        })
        {
            FoundationProtocol.ValidatePublicRow(collection: "Loot", row: Row(items: items));
        }

        foreach (object? items in new object?[]
        {
            Many(count: 25), new[] { longest + "a" }, new[] { "" }, new[] { 5 }, "IT-01", null,
        })
        {
            Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.ValidatePublicRow(
                    collection: "Loot", row: Row(items: items))).Message.ShouldBe(expected: "WIRE_LOOT_ITEMS");
        }
    }

    private static string[] Many(int count)
    {
        return [.. Enumerable.Repeat(element: "IT-01", count: count)];
    }

    private static JsonElement Row(object? items)
    {
        var row = new Dictionary<string, object?>(comparer: StringComparer.Ordinal)
        {
            ["Id"] = "pile",
            ["X"] = 0,
            ["Y"] = 0,
            ["Kind"] = "Pile",
            ["Items"] = items,
        };
        return JsonSerializer.SerializeToElement(value: row);
    }

    private static JsonElement[] Rows(FoundationSession session)
    {
        return [.. session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Loot").EnumerateArray()];
    }

    private static ImmutableArray<JsonElement> Piles(FoundationSession session)
    {
        return [.. Rows(session: session).Where(predicate: row =>
                row.GetProperty(propertyName: "Kind").GetString() is "Pile")];
    }

    private static string?[] Kinds(JsonElement row)
    {
        return [.. row.GetProperty(propertyName: "Items").EnumerateArray().Select(selector: kind =>
                kind.GetString())];
    }

    private static void Drop(FoundationSession session, InventoryItem item, long sequence)
    {
        session.ItemActions.Submit(controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                request: new DropItemRequest(expected: session.Inventory.PathTo(itemId: item.Id).ShouldNotBeNull()))
                .Status.ShouldBe(expected: ItemActionStatus.Applied);
    }
}
