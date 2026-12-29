using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.OldLayoutTests;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what a player can do with one thing of an older save (<see cref="RunSavedLayout"/>): it stays in its place
/// until somebody touches it, it comes out, and then it follows the present rules. The runs are those of
/// <see cref="OldLayoutTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class OldLayoutItemTests
{
    /// <summary>
    /// A bow at the edge of a page stays there while nobody touches it. It does not go to a place where its present
    /// size does not fit, and then it keeps its mark. It goes to a free place, and then the mark is gone.
    /// </summary>
    [Fact]
    public void Player_TakesAMisfitOut()
    {
        FoundationSession session = WithLongBow(bow: out InventoryItem bow);
        session.Step(elapsedMilliseconds: 1000);
        SurvivorsInventoryTests.Find(session: session, id: bow.Id).ShouldBe(expected: bow);
        SurvivorsInventoryTests.Reject(session: session, edit: () => MovedTo(session: session, id: bow.Id, x: 0,
                y: 6));
        Marks(session: session).ShouldBe(expected: [bow.Id]);
        MovedTo(session: session, id: bow.Id, x: 0, y: 0).ShouldBeTrue();
        session.Inventory.SavedLayout.ShouldBeNull();
        SurvivorsInventoryTests.Find(session: session, id: bow.Id).Location.ShouldBeOfType<StashCell>().Footprint
                .Height.ShouldBe(expected: 5);
    }

    /// <summary>The place that the bow left takes it neither with the old size nor with the present one.</summary>
    [Fact]
    public void Player_CannotPutItBack()
    {
        FoundationSession session = WithLongBow(bow: out InventoryItem bow);
        MovedTo(session: session, id: bow.Id, x: 0, y: 0).ShouldBeTrue();
        InventoryItem moved = SurvivorsInventoryTests.Find(session: session, id: bow.Id);
        SurvivorsInventoryTests.Reject(session: session, edit: () => SurvivorsInventoryTests.Move(session: session,
                source: moved, target: bow.Location));
        SurvivorsInventoryTests.Reject(session: session, edit: () => MovedTo(session: session, id: bow.Id, x: 8,
                y: 6));
    }

    /// <summary>
    /// A backpack that was larger keeps its size while something is in it, and takes new things only inside of the
    /// present size. When the last thing is out it has the present size and no mark.
    /// </summary>
    [Fact]
    public void Container_Emptied_TakesThePresentSize()
    {
        FoundationSession session = WithSmallPack(pack: out long pack, money: out InventoryItem money);
        InventoryItem loose = Placed(session: session, id: "IT-01", x: 7);
        SurvivorsInventoryTests.Reject(session: session, edit: () => PutInto(session: session, id: loose.Id,
                container: pack, x: 2, y: 2));
        PutInto(session: session, id: loose.Id, container: pack, x: 1, y: 1).ShouldBeTrue();
        MovedTo(session: session, id: loose.Id, x: 6, y: 0).ShouldBeTrue();
        Marks(session: session).ShouldBe(expected: [pack]);
        MovedTo(session: session, id: money.Id, x: 5, y: 0).ShouldBeTrue();
        SurvivorsInventoryTests.Find(session: session, id: pack).StorageGrid.ShouldBe(expected: new GridSize(width: 2,
                height: 2));
        session.Inventory.SavedLayout.ShouldBeNull();
        SurvivorsInventoryTests.Reject(session: session, edit: () => PutInto(session: session, id: money.Id,
                container: pack, x: 3, y: 3));
        PutInto(session: session, id: money.Id, container: pack, x: 1, y: 1).ShouldBeTrue();
    }

    /// <summary>A full backpack that was larger goes to another place with everything in it.</summary>
    [Fact]
    public void Container_Filled_MovesAsAUnit()
    {
        FoundationSession session = WithSmallPack(pack: out long pack, money: out InventoryItem money);
        SurvivorsInventoryTests.Move(session: session, source: SurvivorsInventoryTests.Find(session: session,
                id: pack), target: new Equipment(survivorId: Third, slot: "backpack")).ShouldBeTrue();
        SurvivorsInventoryTests.Find(session: session, id: money.Id).ShouldBe(expected: money);
        SurvivorsInventoryTests.Find(session: session, id: pack).StorageGrid.ShouldBe(expected: new GridSize(width: 4,
                height: 4));
        Marks(session: session).ShouldBe(expected: [pack]);
    }

    /// <summary>
    /// A stack above the present limit takes nothing and gives only stacks inside of the limit. When it is inside of
    /// the limit itself, it is an ordinary stack.
    /// </summary>
    [Fact]
    public void Stack_AboveTheLimit_OnlyShrinks()
    {
        FoundationSession older = Older();
        long ten = Placed(session: older, id: "IT-08", quantity: 10).Id;
        long two = Placed(session: older, id: "IT-08", quantity: 2, x: 1).Id;
        FoundationSession session = Opened(older: older, present: Present(changes: Resized(id: "IT-08", stack: 4)));
        InventoryItem Stack(long id)
        {
            return SurvivorsInventoryTests.Find(session: session, id: id);
        }

        bool Split(int quantity)
        {
            return SurvivorsInventoryTests.Split(session: session, source: Stack(id: ten), quantity: quantity,
                    target: SurvivorsInventoryTests.Cell(session: session, item: Stack(id: ten), page: 0, x: 9,
                            y: quantity));
        }

        Marks(session: session).ShouldBe(expected: [ten, two]);
        SurvivorsInventoryTests.Reject(session: session, edit: () => SurvivorsInventoryTests.Merge(session: session,
                source: Stack(id: two), target: Stack(id: ten)));
        SurvivorsInventoryTests.Reject(session: session, edit: () => Split(quantity: 5));
        Split(quantity: 3).ShouldBeTrue();
        Marks(session: session).ShouldBe(expected: [ten, two]);
        Split(quantity: 4).ShouldBeTrue();
        Marks(session: session).ShouldBe(expected: [two]);
        SurvivorsInventoryTests.Merge(session: session, source: Stack(id: two), target: Stack(id: ten)).ShouldBeTrue();
        session.Inventory.SavedLayout.ShouldBeNull();
        (Stack(id: ten).Quantity, Stack(id: two).Quantity).ShouldBe(expected: (4, 1));
    }

    /// <summary>
    /// A pouch on the third level still takes goods when only two levels are allowed now. No container goes to the
    /// third level any more, and the pouch comes out.
    /// </summary>
    [Fact]
    public void Container_TooDeep_ComesOut()
    {
        FoundationSession older = Older();
        long pack = Placed(session: older, id: "IT-23").Id;
        long outer = Placed(session: older, id: "IT-22", x: 5).Id;
        long inner = Placed(session: older, id: "IT-22", x: 6).Id;
        long money = Placed(session: older, id: "IT-01", x: 7).Id;
        long other = Placed(session: older, id: "IT-22", x: 8).Id;
        PutInto(session: older, id: outer, container: pack, x: 0, y: 0).ShouldBeTrue();
        PutInto(session: older, id: inner, container: outer, x: 0, y: 0).ShouldBeTrue();
        FoundationSession session = Opened(older: older, present: Present(levels: 2));
        session.Inventory.SavedLayout.ShouldNotBeNull().MaximumContainerLevels.ShouldBe(expected: 3);
        PutInto(session: session, id: money, container: inner, x: 0, y: 0).ShouldBeTrue();
        SurvivorsInventoryTests.Reject(session: session, edit: () => PutInto(session: session, id: other,
                container: outer, x: 1, y: 0));
        PutInto(session: session, id: inner, container: pack, x: 2, y: 0).ShouldBeTrue();
        session.Inventory.SavedLayout.ShouldBeNull();
        SurvivorsInventoryTests.Reject(session: session, edit: () => PutInto(session: session, id: inner,
                container: outer, x: 0, y: 0));
    }

    private const string Third = "survivor-03";

    /// <summary>Opens a run whose one bow lies at the edge of a page, where the present bow has no room.</summary>
    private static FoundationSession WithLongBow(out InventoryItem bow)
    {
        FoundationSession older = Older();
        bow = Placed(session: older, id: "IT-07", x: 8, y: 6);
        return Opened(older: older, present: Present(changes: LongBow));
    }

    /// <summary>Opens a run whose one backpack has money in the last cell, outside of the present storage.</summary>
    private static FoundationSession WithSmallPack(out long pack, out InventoryItem money)
    {
        FoundationSession older = Older();
        pack = Placed(session: older, id: "IT-23").Id;
        long coins = Placed(session: older, id: "IT-01", x: 5).Id;
        PutInto(session: older, id: coins, container: pack, x: 3, y: 3).ShouldBeTrue();
        money = SurvivorsInventoryTests.Find(session: older, id: coins);
        return Opened(older: older, present: Present(changes: SmallPack));
    }

    /// <summary>Moves an item with its present size into a container.</summary>
    private static bool PutInto(FoundationSession session, long id, long container, int x, int y)
    {
        InventoryItem item = SurvivorsInventoryTests.Find(session: session, id: id);
        return SurvivorsInventoryTests.Move(session: session, source: item, target: RunItemTransfer.Container(
                definition: session.Definitions.Items[item.DefinitionId], containerId: container, x: x, y: y));
    }
}
