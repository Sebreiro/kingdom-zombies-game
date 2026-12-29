using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the rule of the shield on the host: who may raise it, what a raised shield stops and what that costs, when
/// it comes down by itself, what a character without a player does with it, and that a saved run holds none of it.
/// </summary>
[Trait("Tier", "1")]
public sealed class SurvivorsShieldTests
{
    /// <summary>
    /// A player raises the shield of the hand that holds it and lowers it again. Raising costs nothing. A free hand
    /// and a hand with a weapon are busy, a broken shield says so, and lowering is always taken.
    /// </summary>
    [Fact]
    public void Raise_NeedsAShieldThatWorksInThatHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand");
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.HandsBusy);
        Up(session: session).ShouldBe(expected: (false, false));
        Guard(session: session, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Up(session: session).ShouldBe(expected: (false, true));
        RunSurvivor raised = SurvivorsMeleeTests.Survivor(session: session);
        (raised.Stamina, raised.AttackAvailableAt, raised.StrikeAt, raised.LastStaminaSpend).ShouldBe(
                expected: (100, null, null, null));
        session.Inventory.Find(itemId: shield.Id).ShouldBeSameAs(expected: shield);
        FoundationSnapshot held = session.Snapshot;
        Guard(session: session, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Guard(session: session, hand: CombatHand.Left, raised: false).ShouldBe(expected: CombatStatus.Accepted);
        session.Snapshot.ShouldBeSameAs(expected: held);
        Up(session: session).ShouldBe(expected: (false, true));
        Guard(session: session, hand: CombatHand.Right, raised: false).ShouldBe(expected: CombatStatus.Accepted);
        Up(session: session).ShouldBe(expected: (false, false));
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand");
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.HandsBusy);
        Guard(session: session, hand: CombatHand.Both, raised: true).ShouldBe(expected: CombatStatus.Rejected);
        Guard(session: session, hand: null, raised: true).ShouldBe(expected: CombatStatus.Rejected);
        Guard(session: session, hand: CombatHand.Right, raised: true, sequence: 0).ShouldBe(
                expected: CombatStatus.StaleRequest);
        Up(session: session).ShouldBe(expected: (false, false));

        FoundationSession broken = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: broken, id: Shield, slot: "left-hand", condition: 0);
        Guard(session: broken, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.BrokenWeapon);
        Up(session: broken).ShouldBe(expected: (false, false));
        RunPublication root = CampSeamTests.Root(session: session);
        RunSurvivor inside = SurvivorsMeleeTests.Survivor(session: session) with { InsideId = "main" };
        RunShields.Hold(current: root, survivor: inside, hand: CombatHand.Right, raised: true).ShouldBe(
                expected: (CombatStatus.Rejected, null));
    }

    /// <summary>
    /// The hand with the shield never strikes: its attack is busy and costs nothing, up or down. The other hand
    /// strikes as usual and the shield stays up, and the attack of the whole body strikes with the other hand.
    /// </summary>
    [Fact]
    public void Attack_OfTheShieldHand_IsBusyAndTheOtherHandStrikes()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Attack(session: session, hand: CombatHand.Left, sequence: 1).Status.ShouldBe(expected: CombatStatus.HandsBusy);
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Attack(session: session, hand: CombatHand.Left, sequence: 2).Status.ShouldBe(expected: CombatStatus.HandsBusy);
        RunSurvivor idle = SurvivorsMeleeTests.Survivor(session: session);
        (idle.Stamina, idle.AttackAvailableAt, idle.LeftShieldUp).ShouldBe(expected: (100, null, true));
        Attack(session: session, hand: CombatHand.Right, sequence: 3).Hits.Select(selector: hit => hit.Raw)
                .ShouldBe(expected: [18m]);
        RunSurvivor struck = SurvivorsMeleeTests.Survivor(session: session);
        (struck.Stamina, struck.StrikeHand, struck.LeftShieldUp).ShouldBe(expected: (93, CombatHand.Right, true));
        session.Inventory.Find(itemId: club.Id)?.Condition.ShouldBe(expected: 149);
        session.Step(elapsedMilliseconds: 900);
        Attack(session: session, hand: null, sequence: 4).Hits.Select(selector: hit => hit.Raw)
                .ShouldBe(expected: [18m]);
        SurvivorsMeleeTests.Survivor(session: session).LeftShieldUp.ShouldBeTrue();
        Seen(session: session).LeftShieldUp.ShouldBeTrue();
    }

    /// <summary>
    /// An arrow from the front ends at the raised shield: no damage, no hit reaction and no arrow left. The stop costs
    /// the stamina and the durability of the shield row. Everybody sees an end of the kind Shield at the survivor.
    /// </summary>
    [Fact]
    public void Arrow_FromTheFront_IsStopped()
    {
        FoundationSession session = Archer();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        Face(session: session, side: 1);
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Fire(session: session, sequence: 1);
        int items = session.Inventory.Items.Length;
        int loot = session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Loot").GetArrayLength();
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Health, survivor.Stamina, survivor.FlinchAt, survivor.LeftShieldUp).ShouldBe(
                expected: (100, 95, null, true));
        survivor.LastStaminaSpend.ShouldNotBeNull();
        session.Inventory.Find(itemId: shield.Id)?.Condition.ShouldBe(expected: 99);
        CombatState combat = Combat(session: session);
        combat.Arrows.ShouldBeEmpty();
        combat.Impacts.ShouldBeEmpty();
        ProjectileMark mark = combat.Marks.ShouldHaveSingleItem();
        (mark.Stopped, mark.Kind, mark.TargetId, mark.Type).ShouldBe(expected: (true, ProjectileKind.Survivor,
                SurvivorsMeleeTests.Owner, ProjectileType.Arrow));
        survivor.LastStaminaSpend.ShouldBe(expected: mark.At);
        session.Inventory.Items.Length.ShouldBe(expected: items);
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        world.GetProperty(propertyName: "Loot").GetArrayLength().ShouldBe(expected: loot);
        world.GetProperty(propertyName: "Arrows").GetArrayLength().ShouldBe(expected: 0);
        EquipmentProjectionFrame frame = FoundationEquipmentProjection.Read(revision: 1, world: world);
        EquipmentProjectionImpact end = frame.Impacts.ShouldHaveSingleItem();
        (end.Kind, end.Target, end.Type).ShouldBe(expected: ("Shield", SurvivorsMeleeTests.Owner, "Arrow"));
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>An arrow from behind hits as if there were no shield, and the shield pays nothing.</summary>
    [Fact]
    public void Arrow_FromBehind_Hits()
    {
        FoundationSession session = Archer();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        Face(session: session, side: -1);
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Fire(session: session, sequence: 1);
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Health, survivor.Stamina, survivor.LeftShieldUp).ShouldBe(expected: (78, 100, true));
        survivor.FlinchAt.ShouldNotBeNull();
        session.Inventory.Find(itemId: shield.Id).ShouldBeSameAs(expected: shield);
        ProjectileImpact impact = Combat(session: session).Impacts.ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId, impact.Damage).ShouldBe(expected: (ProjectileKind.Survivor,
                SurvivorsMeleeTests.Owner, 22));
        Combat(session: session).Marks.ShouldHaveSingleItem().Stopped.ShouldBeFalse();
        FoundationEquipmentProjection.Read(revision: 1, world: session.ReadRunPublic().ShouldNotBeNull().world)
                .Impacts.ShouldHaveSingleItem().Kind.ShouldBe(expected: "Survivor");
    }

    /// <summary>A shield that is down stops nothing, also when the survivor faces the arrow.</summary>
    [Fact]
    public void Arrow_AtALoweredShield_Hits()
    {
        FoundationSession session = Archer();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        Face(session: session, side: 1);
        Fire(session: session, sequence: 1);
        session.Step(elapsedMilliseconds: 300);
        (SurvivorsMeleeTests.Survivor(session: session).Health, SurvivorsMeleeTests.Survivor(session: session).Stamina)
                .ShouldBe(expected: (78, 100));
        session.Inventory.Find(itemId: shield.Id).ShouldBeSameAs(expected: shield);
    }

    /// <summary>
    /// The stamina of a stop grows with the carried load by the same factor as the stamina of a strike.
    /// </summary>
    [Fact]
    public void Stop_UnderALoad_CostsMoreStamina()
    {
        FoundationSession session = Archer();
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        InventoryItem pack = SurvivorsMeleeTests.Equip(session: session, id: "IT-24", slot: "backpack");
        foreach (int column in new[] { 0, 1 })
        {
            ItemDefinition wood = session.Definitions.Items["IT-27"];
            var stack = new InventoryItem(id: session.Inventory.NextItemId, definitionId: wood.Id, quantity: 10,
                    condition: null, location: RunItemTransfer.Container(definition: wood, containerId: pack.Id,
                            x: column, y: 0), storageGrid: null);
            session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items:
                    inventory.Items.Add(item: stack), nextItemId: checked(stack.Id + 1))).ShouldBeTrue();
        }

        LocomotionBurden load = RunLocomotion.Load(inventory: session.Inventory, definitions: session.Definitions,
                survivorId: SurvivorsMeleeTests.Owner);
        load.ActionCost.ShouldBeInRange(from: 1.05m, to: 1.5m);
        Face(session: session, side: 1);
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Fire(session: session, sequence: 1);
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Health, survivor.Stamina).ShouldBe(expected: (100, 100 - 5 * load.ActionCost));
    }

    /// <summary>
    /// The last durability goes with a stop: the shield breaks, comes down at once and stays in the hand. The next
    /// arrow hits, and the broken shield cannot be raised.
    /// </summary>
    [Fact]
    public void Shield_AtZeroDurability_BreaksAndTheNextArrowHits()
    {
        FoundationSession session = Archer(arrows: 2);
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand",
                condition: 1);
        Face(session: session, side: 1);
        Guard(session: session, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Fire(session: session, sequence: 1);
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor first = SurvivorsMeleeTests.Survivor(session: session);
        (first.Health, first.Stamina, first.RightShieldUp).ShouldBe(expected: (100, 95, false));
        InventoryItem worn = session.Inventory.Find(itemId: shield.Id).ShouldNotBeNull();
        (worn.Condition, worn.Location).ShouldBe(expected: (0, shield.Location));
        Seen(session: session).Right.ShouldBe(expected: new EquipmentProjectionLayer(slot: "right", item: Shield,
                broken: true));
        Guard(session: session, hand: CombatHand.Right, raised: true, sequence: 2).ShouldBe(
                expected: CombatStatus.BrokenWeapon);
        session.Step(elapsedMilliseconds: 1500);
        Fire(session: session, sequence: 2);
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor second = SurvivorsMeleeTests.Survivor(session: session);
        (second.Health, second.RightShieldUp).ShouldBe(expected: (78, false));
        session.Inventory.Find(itemId: shield.Id)?.Condition.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A survivor without the stamina of a stop is hit, keeps its stamina, and the shield keeps its durability. With
    /// the stamina the shield stops the arrow. The survivor has the given stamina when the arrow arrives.
    /// </summary>
    [Theory]
    [InlineData(4.99, false)]
    [InlineData(5, true)]
    public void Stop_NeedsItsStamina(double stamina, bool stopped)
    {
        FoundationSession session = Archer();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        Face(session: session, side: 1);
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Fire(session: session, sequence: 1);
        RunPublication root = CampSeamTests.Root(session: session);
        RunSurvivor tired = SurvivorsMeleeTests.Survivor(session: session) with
        {
            Stamina = (decimal)stamina,
            LastStaminaSpend = 200,
        };
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, population: root.Population.Replace(
                previous: SurvivorsMeleeTests.Survivor(session: session), current: tired)).ShouldBeTrue();
        SurvivorsMeleeTests.Survivor(session: session).LeftShieldUp.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Health, survivor.LeftShieldUp, survivor.Stamina).ShouldBe(expected: (stopped ? 100 : 78, true,
                stopped ? 0 : (decimal)stamina));
        session.Inventory.Find(itemId: shield.Id)?.Condition.ShouldBe(expected: stopped ? 99 : 100);
        Combat(session: session).Marks.ShouldHaveSingleItem().Stopped.ShouldBe(expected: stopped);
    }

    /// <summary>A spit from the front ends at the raised shield like an arrow, for the same stamina and wear.</summary>
    [Fact]
    public void Spit_FromTheFront_IsStopped()
    {
        FoundationSession session = Archer();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand");
        Face(session: session, side: 1);
        Fire(session: session, sequence: 1);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject row = root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull().AsArray().Single()
                    .ShouldNotBeNull().AsObject();
            row["Type"] = (int)ProjectileType.Spit;
            row["Damage"] = 12;
        });
        Combat(session: session).Arrows.ShouldHaveSingleItem().Type.ShouldBe(expected: ProjectileType.Spit);
        Guard(session: session, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Health, survivor.Stamina, survivor.FlinchAt).ShouldBe(expected: (100, 95, null));
        session.Inventory.Find(itemId: shield.Id)?.Condition.ShouldBe(expected: 99);
        ProjectileMark mark = Combat(session: session).Marks.ShouldHaveSingleItem();
        (mark.Stopped, mark.Type).ShouldBe(expected: (true, ProjectileType.Spit));
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        EquipmentProjectionImpact end = FoundationEquipmentProjection.Read(revision: 1, world: world).Impacts
                .ShouldHaveSingleItem();
        (end.Kind, end.Type).ShouldBe(expected: ("Shield", "Spit"));
    }

    /// <summary>
    /// With two raised shields the one of the right hand takes the stop while it works. When it is down or broken, the
    /// one of the left hand takes it.
    /// </summary>
    [Fact]
    public void TwoShields_TheRightHandTakesTheStopFirst()
    {
        FoundationSession session = Archer(arrows: 3);
        InventoryItem left = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        InventoryItem right = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand",
                condition: 2);
        Face(session: session, side: 1);
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Guard(session: session, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Up(session: session).ShouldBe(expected: (true, true));
        var worn = new System.Collections.Generic.List<(decimal? left, decimal? right, bool leftUp, bool rightUp)>();
        foreach (long shot in new long[] { 1, 2, 3 })
        {
            Fire(session: session, sequence: shot);
            session.Step(elapsedMilliseconds: 300);
            (bool leftUp, bool rightUp) = Up(session: session);
            worn.Add(item: (session.Inventory.Find(itemId: left.Id)?.Condition,
                    session.Inventory.Find(itemId: right.Id)?.Condition, leftUp, rightUp));
            session.Step(elapsedMilliseconds: 1500);
        }

        worn.ShouldBe(expected: [(100, 1, true, true), (100, 0, true, false), (99, 0, true, false)]);
        SurvivorsMeleeTests.Survivor(session: session).Health.ShouldBe(expected: 100);

        FoundationSession lowered = Archer();
        InventoryItem other = SurvivorsMeleeTests.Equip(session: lowered, id: Shield, slot: "left-hand");
        InventoryItem down = SurvivorsMeleeTests.Equip(session: lowered, id: Shield, slot: "right-hand");
        Face(session: lowered, side: 1);
        Guard(session: lowered, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Fire(session: lowered, sequence: 1);
        lowered.Step(elapsedMilliseconds: 300);
        (lowered.Inventory.Find(itemId: other.Id)?.Condition, lowered.Inventory.Find(itemId: down.Id)?.Condition)
                .ShouldBe(expected: (99, 100));
    }

    /// <summary>
    /// Two arrows that arrive in one step are stopped one after the other. A shield with the durability and a survivor
    /// with the stamina for both stop both. When the first stop breaks the shield or takes the last stamina, the
    /// second arrow hits.
    /// </summary>
    [Theory]
    [InlineData(100, 100, 2)]
    [InlineData(1, 100, 1)]
    [InlineData(100, 5, 1)]
    public void Arrows_TwoInOneStep_AreStoppedOneAfterTheOther(int condition, int stamina, int stopped)
    {
        FoundationSession session = Archer();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand",
                condition: condition);
        Face(session: session, side: 1);
        Fire(session: session, sequence: 1);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject combat = root["Combat"].ShouldNotBeNull().AsObject();
            JsonArray arrows = combat["Arrows"].ShouldNotBeNull().AsArray();
            JsonObject second = arrows.Single().ShouldNotBeNull().DeepClone().AsObject();
            second["Id"] = 2;
            arrows.Add(item: second);
            combat["LastArrowId"] = 2;
        });
        Combat(session: session).Arrows.Length.ShouldBe(expected: 2);
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        RunPublication root = CampSeamTests.Root(session: session);
        RunSurvivor ready = SurvivorsMeleeTests.Survivor(session: session) with
        {
            Stamina = stamina,
            LastStaminaSpend = 200,
        };
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, population: root.Population.Replace(
                previous: SurvivorsMeleeTests.Survivor(session: session), current: ready)).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Health, survivor.Stamina, survivor.LeftShieldUp).ShouldBe(expected: (stopped == 2 ? 100 : 78,
                stamina - 5 * stopped, condition > stopped));
        session.Inventory.Find(itemId: shield.Id)?.Condition.ShouldBe(expected: condition - stopped);
        ProjectileMark[] marks = [.. Combat(session: session).Marks];
        marks.Length.ShouldBe(expected: 2);
        marks.Count(predicate: mark => mark.Stopped).ShouldBe(expected: stopped);
    }

    /// <summary>
    /// An arrow that falls straight down flies against no side: the raised shield does not stop it, whichever way the
    /// survivor looks, and pays nothing.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Arrow_FromStraightAbove_Hits(int side)
    {
        FoundationSession session = Archer();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        Face(session: session, side: side);
        Fire(session: session, sequence: 1);
        decimal place = SurvivorsMeleeTests.Survivor(session: session).PositionSubunitsExact;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject row = root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull().AsArray().Single()
                    .ShouldNotBeNull().AsObject();
            row["Position"] = new JsonObject { ["X"] = place, ["Y"] = 4000 };
            row["Velocity"] = new JsonObject { ["X"] = 0, ["Y"] = -20 };
        });
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Health, survivor.Stamina, survivor.LeftShieldUp).ShouldBe(expected: (78, 100, true));
        session.Inventory.Find(itemId: shield.Id)?.Condition.ShouldBe(expected: 100);
        ProjectileMark mark = Combat(session: session).Marks.ShouldHaveSingleItem();
        (mark.Stopped, mark.TargetId, mark.Velocity.x).ShouldBe(expected: (false, SurvivorsMeleeTests.Owner, 0));
    }

    /// <summary>A spit from behind hits as an arrow from behind does, and the shield pays nothing.</summary>
    [Fact]
    public void Spit_FromBehind_Hits()
    {
        FoundationSession session = Archer();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand");
        Face(session: session, side: -1);
        Fire(session: session, sequence: 1);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject row = root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull().AsArray().Single()
                    .ShouldNotBeNull().AsObject();
            row["Type"] = (int)ProjectileType.Spit;
            row["Damage"] = 12;
        });
        Guard(session: session, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 300);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Health, survivor.Stamina, survivor.RightShieldUp).ShouldBe(expected: (88, 100, true));
        session.Inventory.Find(itemId: shield.Id)?.Condition.ShouldBe(expected: 100);
        ProjectileMark mark = Combat(session: session).Marks.ShouldHaveSingleItem();
        (mark.Stopped, mark.Type).ShouldBe(expected: (false, ProjectileType.Spit));
    }

    /// <summary>
    /// A character without a player holds a shield that works up while a living enemy is at most 16 u away along the
    /// ground, and down otherwise. A strike of its other hand does not lower it. The same holds for a hostile body, and
    /// such a shield stops the arrow of a player.
    /// </summary>
    [Fact]
    public void CharacterWithoutAPlayer_RaisesItsShieldNearAnEnemy()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        const string Guardian = "survivor-02";
        decimal at = SurvivorsMeleeTests.Survivor(session: session, id: Guardian).PositionSubunitsExact;
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand",
                owner: Guardian);
        Raised(session: session, id: Guardian).ShouldBe(expected: (false, false));
        Seen(session: session, id: Guardian).LeftShieldUp.ShouldBeFalse();
        SurvivorsMeleeTests.Enemy(session: session, id: "far", x: at + 16_001);
        Raised(session: session, id: Guardian).ShouldBe(expected: (false, false));
        SurvivorsMeleeTests.Enemy(session: session, id: "edge", x: at - 16_000);
        Raised(session: session, id: Guardian).ShouldBe(expected: (true, false));
        Seen(session: session, id: Guardian).LeftShieldUp.ShouldBeTrue();
        Up(session: session, id: Guardian).ShouldBe(expected: (false, false));
        SurvivorsMeleeTests.Enemy(session: session, id: "near", x: at + 400);
        session.AttackUncontrolled(survivorId: Guardian, sequence: 1).Hits.ShouldNotBeEmpty();
        Raised(session: session, id: Guardian).ShouldBe(expected: (true, false));
        Seen(session: session, id: Guardian).LeftShieldUp.ShouldBeTrue();
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Replace(
                oldValue: shield, newValue: shield with { Condition = 0 }))).ShouldBeTrue();
        Raised(session: session, id: Guardian).ShouldBe(expected: (false, false));
        Seen(session: session, id: Guardian).LeftShieldUp.ShouldBeFalse();

        FoundationSession hunted = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: hunted, id: "bearer", x: -2000);
        InventoryItem held = SurvivorsMeleeTests.Equip(session: hunted, id: Shield, slot: "right-hand",
                owner: "bearer");
        Raised(session: hunted, id: "bearer").ShouldBe(expected: (false, true));
        Seen(session: hunted, id: "bearer").RightShieldUp.ShouldBeTrue();
        _ = SurvivorsMeleeTests.Equip(session: hunted, id: "IT-07", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: hunted, id: "IT-02", slot: "right-hand");
        BowShots.Loose(session: hunted, aim: new CombatAim(x: 10_000, y: SurvivorsMeleeTests.LevelAim)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        hunted.Step(elapsedMilliseconds: 400);
        RunSurvivor bearer = SurvivorsMeleeTests.Survivor(session: hunted, id: "bearer");
        (bearer.Health, bearer.Stamina).ShouldBe(expected: (100, 95));
        hunted.Inventory.Find(itemId: held.Id)?.Condition.ShouldBe(expected: 99);
        Combat(session: hunted).Marks.ShouldHaveSingleItem().Stopped.ShouldBeTrue();
    }

    /// <summary>
    /// A survivor with a shield up walks when the player asks for a sprint, and the sprint costs nothing. Jumping and
    /// walking go on. After the shield is down the sprint works again.
    /// </summary>
    [Fact]
    public void Sprint_WithAShieldUp_IsAWalk()
    {
        FoundationSession plain = SurvivorsMeleeTests.Start();
        Hold(session: plain, sequence: 1, input: new LocomotionInput(right: true, look: 1));
        plain.Step(elapsedMilliseconds: 1000);
        long walked = SurvivorsMeleeTests.Survivor(session: plain).PositionSubunits;

        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Hold(session: session, sequence: 1, input: new LocomotionInput(right: true, sprint: true, look: 1));
        session.Step(elapsedMilliseconds: 1000);
        RunSurvivor guarded = SurvivorsMeleeTests.Survivor(session: session);
        (guarded.PositionSubunits, guarded.Stamina, guarded.SprintBlock, guarded.MovementPose, guarded.LeftShieldUp)
                .ShouldBe(expected: (walked, 100, LocomotionBlock.None, "walk", true));
        walked.ShouldBeLessThan(expected: -3000);
        Hold(session: session, sequence: 2, input: new LocomotionInput(right: true, sprint: true, jump: true,
                look: 1));
        session.Step(elapsedMilliseconds: 100);
        SurvivorsMeleeTests.Survivor(session: session).JumpStartedAt.ShouldNotBeNull();
        session.Step(elapsedMilliseconds: 1000);
        Guard(session: session, hand: CombatHand.Left, raised: false).ShouldBe(expected: CombatStatus.Accepted);
        long before = SurvivorsMeleeTests.Survivor(session: session).PositionSubunits;
        session.Step(elapsedMilliseconds: 1000);
        RunSurvivor free = SurvivorsMeleeTests.Survivor(session: session);
        (free.PositionSubunits - before, free.MovementPose).ShouldBe(expected: (5000, "faster"));
        free.Stamina.ShouldBeLessThan(expected: 100);
    }

    /// <summary>
    /// The shield comes down when its item leaves the hand. A shield that goes to the other hand is down there, and a
    /// shield that takes the place of the raised one in the same move is down too: only the raised item was up, so a
    /// worn shield cannot be changed for a fresh one that is up already. Both can be raised anew.
    /// </summary>
    [Fact]
    public void Shield_WhoseItemLeavesTheHand_IsDown()
    {
        FoundationSession moved = SurvivorsMeleeTests.Start();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: moved, id: Shield, slot: "right-hand");
        Guard(session: moved, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Place(session: moved, moves: [(shield.Id, "left-hand")]);
        Up(session: moved).ShouldBe(expected: (false, false));
        Seen(session: moved).RightShieldUp.ShouldBeFalse();
        Seen(session: moved).LeftShieldUp.ShouldBeFalse();
        Guard(session: moved, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.HandsBusy);
        Guard(session: moved, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Up(session: moved).ShouldBe(expected: (true, false));

        FoundationSession swapped = SurvivorsMeleeTests.Start();
        InventoryItem worn = SurvivorsMeleeTests.Equip(session: swapped, id: Shield, slot: "right-hand", condition: 1);
        InventoryItem fresh = SurvivorsMeleeTests.Equip(session: swapped, id: Shield, slot: "left-hand");
        Guard(session: swapped, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        SurvivorsMeleeTests.Survivor(session: swapped).RightShield.ShouldBe(expected: worn.Id);
        Place(session: swapped, moves: [(worn.Id, "left-hand"), (fresh.Id, "right-hand")]);
        swapped.Inventory.Equipped(survivorId: SurvivorsMeleeTests.Owner, slot: "right-hand")?.Id.ShouldBe(
                expected: fresh.Id);
        Up(session: swapped).ShouldBe(expected: (false, false));
        Seen(session: swapped).RightShieldUp.ShouldBeFalse();
        Guard(session: swapped, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        SurvivorsMeleeTests.Survivor(session: swapped).RightShield.ShouldBe(expected: fresh.Id);

        FoundationSession dropped = SurvivorsMeleeTests.Start();
        InventoryItem gone = SurvivorsMeleeTests.Equip(session: dropped, id: Shield, slot: "left-hand");
        Guard(session: dropped, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        dropped.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Remove(
                item: inventory.Find(itemId: gone.Id).ShouldNotBeNull()))).ShouldBeTrue();
        Up(session: dropped).ShouldBe(expected: (false, false));
    }

    /// <summary>
    /// The shield comes down by itself when the survivor dies and when the player no longer leads the survivor. The
    /// end of the control lowers it at once. The settlement lowers it too, also beside an enemy, where a character
    /// without a player holds its shield up by its own rule. A survivor inside a building holds none up.
    /// </summary>
    [Fact]
    public void Shield_ComesDownByItself()
    {
        FoundationSession dead = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: dead, id: Shield, slot: "left-hand");
        Guard(session: dead, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        SurvivorsMeleeTests.Enemy(session: dead, id: "killer", x: -7500);
        dead.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 5, stamina: 100).ShouldBeTrue();
        Up(session: dead).ShouldBe(expected: (true, false));
        dead.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        Up(session: dead).ShouldBe(expected: (false, false));
        Guard(session: dead, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.AccessLost);

        FoundationSession left = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: left, id: Shield, slot: "left-hand");
        Guard(session: left, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        left.StopHeldMovement(bindingId: "local");
        Up(session: left).ShouldBe(expected: (false, false));

        FoundationSession free = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: free, id: Shield, slot: "left-hand");
        Guard(session: free, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        SurvivorsMeleeTests.Enemy(session: free, id: "near", x: -7500);
        RunPublication root = CampSeamTests.Root(session: free);
        RunSurvivor led = SurvivorsMeleeTests.Survivor(session: free);
        RunShields.Settle(population: root.Population, inventory: root.Inventory, rules: root.Definitions.Combat)
                .ShouldBeSameAs(expected: root.Population);
        RunPopulation released = root.Population.Release(bindingId: "local");
        released.Survivors.Single(predicate: row => row.Id is SurvivorsMeleeTests.Owner).ShouldBe(
                expected: led with { LeftShield = null });
        var orphaned = new RunPopulation(survivors: root.Population.Survivors, leases: released.Leases,
                issuedBindings: released.IssuedBindings, lastControlGeneration: released.LastControlGeneration);
        RunShields.Raised(population: orphaned, inventory: root.Inventory, rules: root.Definitions.Combat,
                survivor: led).ShouldBe(expected: (true, false));
        RunShields.Settle(population: orphaned, inventory: root.Inventory, rules: root.Definitions.Combat)
                .Survivors.Single(predicate: row => row.Id is SurvivorsMeleeTests.Owner).ShouldBe(expected: led with
                {
                    LeftShield = null,
                });
        RunPopulation sheltered = root.Population.Replace(previous: led, current: led with { InsideId = "main" });
        RunShields.Settle(population: sheltered, inventory: root.Inventory, rules: root.Definitions.Combat)
                .Survivors.Single(predicate: row => row.Id is SurvivorsMeleeTests.Owner).LeftShieldUp.ShouldBeFalse();
        RunShields.Raised(population: sheltered, inventory: root.Inventory, rules: root.Definitions.Combat,
                survivor: led with { InsideId = "main" }).ShouldBe(expected: (false, false));
    }

    /// <summary>
    /// A survivor whose player leaves goes at once to a player who waits for one. The shield that the first player
    /// held up is down then: the new player did not raise it.
    /// </summary>
    [Fact]
    public void Shield_OfASurvivorThatGoesToAWaitingPlayer_IsDown()
    {
        FoundationSession session = CampDefeatTests.Away();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        _ = SurvivorsDeathTests.Join(session: session, binding: "third");
        string freed = session.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        CampDefeatTests.Slay(session: session, victims: [.. CampDefeatTests.People(session: session).Where(
                predicate: id => id is not SurvivorsMeleeTests.Owner && !StringComparer.Ordinal.Equals(x: id,
                        y: freed))]);
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        long death = session.ReadSuccession(bindingId: "third").ShouldNotBeNull().DeathGeneration
                .GetValueOrDefault();
        session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "third",
                deathGeneration: death, sequence: 1)]).Single().Status.ShouldBe(expected: SuccessionStatus.Waiting);
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand", owner: freed);
        session.Postures.Guard(controller: guest, sequence: 1, hand: CombatHand.Left, raised: true).ShouldBe(
                expected: CombatStatus.Accepted);
        Up(session: session, id: freed).ShouldBe(expected: (true, false));
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        session.Population.FindLivingControl(bindingId: "third").ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: freed);
        Up(session: session, id: freed).ShouldBe(expected: (false, false));
        Seen(session: session, id: freed).LeftShieldUp.ShouldBeFalse();
    }

    /// <summary>
    /// A survivor that passes to a waiting player in the moment its own player leaves comes with its string let down
    /// and its bag closed: the new player holds nothing that it never began.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Posture_OfASurvivorThatGoesToAWaitingPlayer_Ends(bool bag)
    {
        FoundationSession session = CampDefeatTests.Away();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        _ = SurvivorsDeathTests.Join(session: session, binding: "third");
        string freed = session.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        CampDefeatTests.Slay(session: session, victims: [.. CampDefeatTests.People(session: session).Where(
                predicate: id => id is not SurvivorsMeleeTests.Owner && !StringComparer.Ordinal.Equals(x: id,
                        y: freed))]);
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        long death = session.ReadSuccession(bindingId: "third").ShouldNotBeNull().DeathGeneration
                .GetValueOrDefault();
        session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "third",
                deathGeneration: death, sequence: 1)]).Single().Status.ShouldBe(expected: SuccessionStatus.Waiting);
        if (bag)
        {
            session.Postures.Bag(controller: guest, open: true).ShouldBeTrue();
        }
        else
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: freed);
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: freed,
                    quantity: 9);
            session.Postures.Draw(controller: guest, sequence: 1, drawn: true, aim: new CombatAim(x: 10_000,
                    y: SurvivorsMeleeTests.LevelAim)).ShouldBe(expected: CombatStatus.Accepted);
        }

        RunSurvivor held = SurvivorsMeleeTests.Survivor(session: session, id: freed);
        (held.BagOpen, held.Draw is not null).ShouldBe(expected: (bag, !bag));
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        session.Population.FindLivingControl(bindingId: "third").ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: freed);
        RunSurvivor passed = SurvivorsMeleeTests.Survivor(session: session, id: freed);
        (passed.BagOpen, passed.Draw).ShouldBe(expected: (false, null));
    }

    /// <summary>
    /// The host lowers the shields of a survivor that opens its bag, as an opened bag lets the string down. Raising a
    /// shield closes the bag again.
    /// </summary>
    [Fact]
    public void Bag_Opened_LowersTheShields()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand");
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Guard(session: session, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Up(session: session).ShouldBe(expected: (true, true));
        session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeTrue();
        Up(session: session).ShouldBe(expected: (false, false));
        Seen(session: session).LeftShieldUp.ShouldBeFalse();
        Seen(session: session).RightShieldUp.ShouldBeFalse();
        SurvivorsMeleeTests.Survivor(session: session).BagOpen.ShouldBeTrue();
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Up(session: session).ShouldBe(expected: (true, false));
        SurvivorsMeleeTests.Survivor(session: session).BagOpen.ShouldBeFalse();
    }

    /// <summary>
    /// A raised shield is not saved: the file of a run with a shield up is the file of the same run with it down, but
    /// for the number of the revision, and a loaded run has every shield down.
    /// </summary>
    [Fact]
    public void Save_RaisedShield_IsNotInTheFile()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand");
        byte[] down = session.CaptureRunSnapshot();
        Guard(session: session, hand: CombatHand.Left, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Guard(session: session, hand: CombatHand.Right, raised: true).ShouldBe(expected: CombatStatus.Accepted);
        Up(session: session).ShouldBe(expected: (true, true));
        byte[] saved = session.CaptureRunSnapshot();
        System.Text.Encoding.UTF8.GetString(bytes: saved).ShouldNotContain(expected: "Shield");
        WithoutRevision(saved: saved).ShouldBe(expected: WithoutRevision(saved: down));
        FoundationSession loaded = SurvivorsMeleeTests.Start();
        loaded.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        Up(session: loaded).ShouldBe(expected: (false, false));
        Seen(session: loaded).LeftShieldUp.ShouldBeFalse();
        loaded.CaptureRunSnapshot().ShouldBe(expected: saved);
        session.TryRestoreRunSnapshot(data: saved, error: out string? again).ShouldBeTrue(customMessage: again);
        Up(session: session).ShouldBe(expected: (false, false));
    }

    /// <summary>
    /// The request "guard" names the hand as "left" or "right" and says whether the shield goes up. Lowering may leave
    /// the hand out and then lowers both. Every other shape is refused before anything happens.
    /// </summary>
    [Fact]
    public void Request_Guard_IsRefusedUnlessItsShapeIsExact()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand");
        FoundationSnapshot before = session.Snapshot;
        long sequence = 0;
        foreach (object invalid in new object[] { new { Raised = true }, new { Hand = (string?)null, Raised = true },
            new { Hand = "both", Raised = true }, new { Hand = "Left", Raised = true },
            new { Hand = "", Raised = false }, new { Hand = "up", Raised = false }, new { Hand = 1, Raised = true },
            new { Hand = "left" }, new { Hand = "left", Raised = 1 }, new { Hand = "left", Raised = "true" },
            new { Hand = "left", Raised = (bool?)null }, new { Hand = "left", Raised = true, AimX = 0 }, new { } })
        {
            SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "guard", request: invalid)
                    .ShouldBe(expected: "InvalidAction", customMessage: JsonSerializer.Serialize(value: invalid));
        }

        session.Snapshot.ShouldBeSameAs(expected: before);
        SurvivorsFacingTests.Submit(session: session, sequence: 0, kind: "guard",
                request: new { Hand = "left", Raised = true }).ShouldBe(expected: "StaleRequest");
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "guard",
                request: new { Hand = "left", Raised = true }).ShouldBe(expected: "Accepted");
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "guard",
                request: new { Hand = "right", Raised = true }).ShouldBe(expected: "Accepted");
        Up(session: session).ShouldBe(expected: (true, true));
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "guard",
                request: new { Hand = "right", Raised = false }).ShouldBe(expected: "Accepted");
        Up(session: session).ShouldBe(expected: (true, false));
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "guard",
                request: new { Hand = "right", Raised = true }).ShouldBe(expected: "Accepted");
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "guard",
                request: new { Raised = false }).ShouldBe(expected: "Accepted");
        Up(session: session).ShouldBe(expected: (false, false));
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "guard",
                request: new { Hand = (string?)null, Raised = false }).ShouldBe(expected: "Accepted");
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "attack",
                request: new { AimX = 0, AimY = 0, Hand = "left" }).ShouldBe(expected: "HandsBusy");
    }

    /// <summary>
    /// A guest raises its shield over the encoded wire: the host takes the request, the guest gets the answer and sees
    /// the raised shield on its own copy of the world, and the host sees it too. Then the guest lowers it.
    /// </summary>
    [Fact]
    public void GuestRequest_Guard_TraversesTheWire()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: room.Host);
        string survivor = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand", owner: survivor);
        guest.SubmitRunAction(kind: "guard", request: JsonSerializer.SerializeToElement(
                value: new { Hand = "left", Raised = true })).ShouldNotBeNull().status.ShouldBe(expected: "Pending");
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        guest.RunActionFeedback.ShouldNotBeNull().ShouldBe(expected: (1, "guard", "Accepted", false));
        Up(session: session, id: survivor).ShouldBe(expected: (true, false));
        EquipmentProjectionSubject seen = Copy(guest: guest, id: survivor);
        (seen.LeftShieldUp, seen.RightShieldUp, seen.Left.Item).ShouldBe(expected: (true, false, Shield));
        Seen(session: session, id: survivor).LeftShieldUp.ShouldBeTrue();
        guest.SubmitRunAction(kind: "guard", request: JsonSerializer.SerializeToElement(
                value: new { Hand = "right", Raised = true })).ShouldNotBeNull();
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        guest.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "HandsBusy");
        guest.ActionHudFeedback.ShouldBeNull();
        guest.SubmitRunAction(kind: "guard", request: JsonSerializer.SerializeToElement(
                value: new { Hand = (string?)null, Raised = false })).ShouldNotBeNull();
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        guest.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "Accepted");
        Up(session: session, id: survivor).ShouldBe(expected: (false, false));
        Copy(guest: guest, id: survivor).LeftShieldUp.ShouldBeFalse();
    }

    private const string Shield = "IT-31";

    /// <summary>Starts a run with an enemy archer 6 u to the right of the survivor of the player.</summary>
    private static FoundationSession Archer(int arrows = 1)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "archer", x: -2000);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: "archer");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: "archer",
                quantity: arrows);
        return session;
    }

    /// <summary>Lets the archer shoot level to the left, so the arrow reaches the survivor after 0.25 s.</summary>
    private static void Fire(FoundationSession session, long sequence)
    {
        session.AttackUncontrolled(survivorId: "archer", sequence: sequence, aim: new CombatAim(x: -10_000,
                y: SurvivorsMeleeTests.LevelAim)).Status.ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>Turns the survivor of the player to a side, as the pointer of the player does.</summary>
    private static void Face(FoundationSession session, int side, long sequence = 1)
    {
        session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                input: new LocomotionInput(look: side)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        SurvivorsMeleeTests.Survivor(session: session).Facing.ShouldBe(expected: side);
    }

    /// <summary>Puts items of the survivor of the player into other slots of its body in one change.</summary>
    private static void Place(FoundationSession session, (long item, string slot)[] moves)
    {
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items.Select(
                selector: item => moves.Where(predicate: move => move.item == item.Id).Select(selector: move => item
                        with
                {
                    Location = new Equipment(survivorId: SurvivorsMeleeTests.Owner, slot: move.slot),
                }).DefaultIfEmpty(defaultValue: item).Single())])).ShouldBeTrue();
    }

    /// <summary>Gets the text of a saved run without the number of its revision.</summary>
    private static string WithoutRevision(byte[] saved)
    {
        JsonObject root = JsonNode.Parse(utf8Json: saved).ShouldNotBeNull().AsObject();
        root.Remove(propertyName: "Revision").ShouldBeTrue();
        return root.ToJsonString();
    }

    private static void Hold(FoundationSession session, long sequence, LocomotionInput input)
    {
        session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: sequence, input: input)
                .accepted.ShouldBeTrue();
    }

    /// <summary>Gets which shields the rule says a character holds up now.</summary>
    private static (bool left, bool right) Raised(FoundationSession session, string id)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        return RunShields.Raised(population: root.Population, inventory: root.Inventory,
                rules: root.Definitions.Combat, survivor: SurvivorsMeleeTests.Survivor(session: session, id: id));
    }

    /// <summary>Gets a character as the guest sees it on its copy of the world.</summary>
    private static EquipmentProjectionSubject Copy(FoundationCoordinator guest, string id)
    {
        return FoundationEquipmentProjection.Read(revision: 1,
                world: guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull()).Actors.Single(
                        predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id, y: id));
    }

    private static CombatStatus Guard(FoundationSession session, CombatHand? hand, bool raised, long sequence = 1)
    {
        return session.Postures.Guard(controller: SurvivorsMeleeTests.Control(), sequence: sequence, hand: hand,
                raised: raised);
    }

    private static CombatOutcome Attack(FoundationSession session, CombatHand? hand, long sequence)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, aim: null, hand: hand);
    }

    private static (bool left, bool right) Up(FoundationSession session, string id = SurvivorsMeleeTests.Owner)
    {
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session, id: id);
        return (survivor.LeftShieldUp, survivor.RightShieldUp);
    }

    private static CombatState Combat(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: current => current?.Combat).ShouldNotBeNull();
    }

    private static EquipmentProjectionSubject Seen(FoundationSession session, string id = SurvivorsMeleeTests.Owner)
    {
        return FoundationEquipmentProjection.Read(revision: 1, world: session.ReadRunPublic().ShouldNotBeNull().world)
                .Actors.Single(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id, y: id));
    }
}
