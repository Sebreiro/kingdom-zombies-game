using System;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves what the inventory asks the text catalog for, with the shipped catalog.</summary>
[Trait("Tier", "1")]
public sealed class InventoryTextsTests
{
    /// <summary>
    /// A long name has a short one for the tile. An item that the catalog does not know, for example of a newer host,
    /// shows its id, so the inventory opens with it.
    /// </summary>
    [Theory]
    [InlineData("IT-04", "Wooden club", "Club")]
    [InlineData("IT-19", "Improvised body armor", "Light armor")]
    [InlineData("IT-03", "Knife", "Knife")]
    [InlineData("IT-99", "IT-99", "IT-99")]
    [InlineData("", "", "")]
    public void Name_AnyItem_IsNeverMissing(string id, string name, string tile)
    {
        _texts.Name(definition: id).ShouldBe(expected: name);
        _texts.Short(definition: id).ShouldBe(expected: tile);
    }

    /// <summary>Every slot of a survivor has its name.</summary>
    [Fact]
    public void Slot_EverySlot_HasItsName()
    {
        FoundationInventoryInteraction.Slots.Order(comparer: StringComparer.Ordinal).Select(selector: _texts.Slot)
                .ShouldBe(expected: ["Backpack", "Belt", "Body armor", "Boots", "Cloak", "Face", "Gloves", "Headwear",
                    "Left hand", "Legs", "Right hand", "Torso clothing"]);
    }

    /// <summary>An action that was done says nothing. Each refusal has its text, also an unknown one.</summary>
    [Theory]
    [InlineData("Ready", null)]
    [InlineData("Accepted", null)]
    [InlineData("Applied", null)]
    [InlineData("Consumed", null)]
    [InlineData("StaleItem", "That item moved. Choose an item from the updated inventory.")]
    [InlineData("StaleRequest", "That item moved. Choose an item from the updated inventory.")]
    [InlineData("StaleFood", "That item moved. Choose an item from the updated inventory.")]
    [InlineData("AccessLost", "Move closer to a reachable inventory.")]
    [InlineData("Occupied", "Unequip the current item before replacing it.")]
    [InlineData("Capacity", "No room in this storage. Make space or choose another stack.")]
    [InlineData("InvalidPage", "That stash page is unavailable. Choose a page from the updated inventory.")]
    [InlineData("Cycle", "A container cannot hold itself. Choose another container.")]
    [InlineData("Nesting", "Container nesting limit reached. Choose a shallower grid.")]
    [InlineData("Cooldown", "Food cooling down.")]
    [InlineData("NoFreeSlot", "No free slot for this item.")]
    [InlineData("NoDestination", "Nothing to move this item to.")]
    [InlineData("Rejected", "Knocked down. Wait until you stand.")]
    [InlineData("Shape", "Item does not fit. Rotate it or choose another grid.")]
    [InlineData("anything else", "Item does not fit. Rotate it or choose another grid.")]
    public void Blocked_AnyStatus_HasItsText(string reason, string? text)
    {
        _texts.Blocked(reason: reason).ShouldBe(expected: text);
    }

    private static readonly InventoryTexts _texts = new(copy: Fixture.English);
}
