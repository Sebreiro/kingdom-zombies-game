using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that every bow in the hands of a zombie shoots counted arrows, takes more only from what the zombie carries,
/// and gives way to a melee weapon or to fists when the arrows or the bow are gone. All places are world places.
/// </summary>
[Trait("Tier", "1")]
public sealed class ZombieAmmunitionTests
{
    /// <summary>
    /// An archer with one arrow in the hand and 24 in the trousers shoots, has an empty hand, moves the whole stack
    /// into it after the interval of the bow, and shoots on. The bow wears by one for each arrow.
    /// </summary>
    [Fact]
    public void Phase08_E037_LastArrowThenTheReserve()
    {
        FoundationSession session = Archer(at: 30_000, hand: 1, person: 20_000);
        InventoryItem reserve = CampSaleTests.Carry(session: session, definitionId: Arrow, quantity: 24, owner: First,
                slot: "legs");
        decimal condition = Bow(session: session).ShouldNotBeNull().Condition ?? 0;
        (Carried(session: session), Hand(session: session)).ShouldBe(expected: (25, 1));
        (long step, int carried, int hand, int shots)[] times =
        [
            (16, 24, 0, 1), (1199, 24, 0, 1), (1, 24, 24, 1), (16, 23, 23, 2), (1199, 23, 23, 2), (1, 22, 22, 3),
        ];
        foreach ((long step, int carried, int hand, int shots) in times)
        {
            session.Step(elapsedMilliseconds: step);
            (Carried(session: session), Hand(session: session)).ShouldBe(expected: (carried, hand));
            Combat(session: session).LastArrowId.ShouldBe(expected: shots);
            Bow(session: session).ShouldNotBeNull().Condition.ShouldBe(expected: condition - shots);
            CampOrderTests.RoundTrip(session: session);
        }

        session.Inventory.Equipped(survivorId: First, slot: Other).ShouldNotBeNull().Id.ShouldBe(expected: reserve.Id);
        SpitAndAcidTests.Standing(session: session).ShouldBe(expected: 30_000);
        SpitAndAcidTests.Body(session: session, id: SpitAndAcidTests.Person).Health.ShouldBe(expected: 100 - 44);
    }

    /// <summary>
    /// The arrows in the hand go first. Then the stack with the lower item ID comes, although the other one lies in the
    /// first cell, and at last the other one.
    /// </summary>
    [Fact]
    public void Phase08_E038_HandThenTheLowerStack()
    {
        FoundationSession session = Archer(at: Wall + 12_000, hand: 2);
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        InventoryItem lower = CampSaleTests.Carry(session: session, definitionId: Arrow, quantity: 1, owner: First,
                slot: "legs", x: 1);
        InventoryItem higher = CampSaleTests.Carry(session: session, definitionId: Arrow, quantity: 1, owner: First,
                slot: "legs", x: 0);
        long hand = session.Inventory.Equipped(survivorId: First, slot: Other).ShouldNotBeNull().Id;
        List<long> order = [hand];
        for (int step = 0; step < 100 && Carried(session: session) > 0; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            if (session.Inventory.Equipped(survivorId: First, slot: Other) is { } held && held.Id != order[^1])
            {
                order.Add(item: held.Id);
            }
        }

        order.ShouldBe(expected: [hand, lower.Id, higher.Id]);
        Combat(session: session).LastArrowId.ShouldBe(expected: 4);
        Carried(session: session).ShouldBe(expected: 0);
    }

    /// <summary>
    /// Without arrows an archer takes the usable melee weapon it carries, or it fights with its fists. The stash, a
    /// tower and a corpse beside it are full of arrows, and nobody takes one.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Phase08_E039_NoArrowMeansMeleeAndNoForeignItem(bool armed)
    {
        FoundationSession session = Archer(at: 14_000, hand: 1, person: 13_000);
        long carried = armed ? Pack(session: session, weapon: "IT-05").Id : 0;
        long stash = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, _) => inventory.WithItems(items: inventory.Items.Add(
                item: new InventoryItem(id: stash, definitionId: Arrow, quantity: 30, condition: null,
                        location: RunItemTransfer.Stash(definition: definitions.Items[Arrow], page: 0, x: 0, y: 0),
                        storageGrid: null)), nextItemId: stash + 1)).ShouldBeTrue();
        string dead = SpitAndAcidTests.Add(session: session, archetype: "archer", at: 12_250);
        Arm(session: session, owner: dead, arrows: 20);
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: dead)["Health"] = 1);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 12_250, y: 1000))
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        string corpse = CampOrderTests.Root(session: session).Loot.Deaths[dead].CorpseId;
        ImmutableArray<InventoryItem> loot = session.Inventory.LootOf(id: corpse);
        Quantity(items: loot).ShouldBe(expected: 20);
        SpitAndAcidTests.Place(session: session, id: SpitAndAcidTests.Person, at: -40_000);
        decimal left = 42_000 - SpitAndAcidTests.Raise(session: session, id: "right.tower.1", at: 21_000);
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: First)["Health"] = 1000);
        for (int step = 0; step < 28; step++)
        {
            session.Step(elapsedMilliseconds: 250);
        }

        SpitAndAcidTests.Body(session: session).Strikes.ShouldBeGreaterThan(expected: 0);
        CampOrderTests.Defense(session: session, id: "right.tower.1").ShouldNotBeNull().Living.ShouldBeTrue();
        Combat(session: session).Arrows.ShouldNotContain(elementPredicate: row => CampOrderTests.Same(
                left: row.SourceId, right: First));
        Carried(session: session).ShouldBe(expected: 0);
        session.Inventory.Equipped(survivorId: First, slot: "right-hand").ShouldBe(
                expected: armed ? session.Inventory.Find(itemId: carried) : null);
        Bow(session: session).ShouldBeNull();
        SpitAndAcidTests.Standing(session: session).ShouldBe(expected: left - (armed ? 1500 : 1100));
        session.Inventory.Find(itemId: stash).ShouldNotBeNull().Quantity.ShouldBe(expected: 30);
        session.Inventory.LootOf(id: corpse).ShouldBe(expected: loot);
    }

    /// <summary>
    /// An attack that is refused for the cooldown, the stamina, a broken bow or a bad aim gives no candidate, so no
    /// arrow, condition or stamina is spent. In a step the zombie then keeps everything it has.
    /// </summary>
    [Fact]
    public void Phase08_E040_RefusedShotCostsNothing()
    {
        FoundationSession session = Archer(at: 30_000, hand: 5, person: 20_000);
        byte[] baseline = session.CaptureRunSnapshot();
        var good = new CombatAim(x: 20_000, y: 1000);
        foreach ((string member, decimal value, CombatAim aim, CombatStatus status) in new[]
        {
            ("AttackAvailableAt", 1m, good, CombatStatus.Cooldown),
            ("Stamina", 5.999m, good, CombatStatus.InsufficientStamina),
            ("Stamina", 100m, new CombatAim(x: double.NaN, y: 0), CombatStatus.InvalidAim),
            ("Stamina", 100m, new CombatAim(x: 30_000, y: 1600), CombatStatus.InvalidAim),
        })
        {
            session.TryRestoreRunSnapshot(data: baseline, error: out string? error).ShouldBeTrue(customMessage: error);
            CampOrderTests.Seed(session: session, edit: root =>
                    CampSafetyTests.Survivor(root: root, id: First)[member] = value);
            RunPublication root = CampOrderTests.Root(session: session);
            RunCombat.Prepare(current: root, attacker: SpitAndAcidTests.Body(session: session), aim: aim).ShouldBe(
                    expected: (status, null));
            if (aim == good)
            {
                SpitAndAcidTests.Acted(session: session).Inventory.ShouldBeSameAs(expected: root.Inventory);
                SpitAndAcidTests.Acted(session: session).Population.ShouldBeSameAs(expected: root.Population);
            }
        }

        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: First)["Stamina"] = 6);
        SpitAndAcidTests.Shots(session: session).ShouldBe(expected: 1);
        FoundationSession broken = Archer(at: 30_000, hand: 5, person: 20_000, condition: 0);
        RunCombat.Prepare(current: CampOrderTests.Root(session: broken), attacker: SpitAndAcidTests.Body(
                session: broken), aim: good).ShouldBe(expected: (CombatStatus.BrokenWeapon, null));
        SpitAndAcidTests.Choice(session: broken).stop.ShouldBe(expected: 21_100);
        broken.Step(elapsedMilliseconds: 3000);
        broken.Step(elapsedMilliseconds: 3000);
        (Carried(session: broken), Combat(session: broken).LastArrowId).ShouldBe(expected: (5, 0));
    }

    /// <summary>
    /// A bow with condition 1 shoots once more, also at a survivor in contact, and has exactly 0 afterwards. The corpse
    /// of the archer holds the same bow and the other arrows.
    /// </summary>
    [Fact]
    public void Phase08_E041_BowBreaksAtExactlyZero()
    {
        FoundationSession session = Archer(at: 20_900, hand: 7, person: 20_000, condition: 1);
        long bow = Bow(session: session).ShouldNotBeNull().Id;
        session.Step(elapsedMilliseconds: 16);
        (Bow(session: session)?.Condition, Carried(session: session)).ShouldBe(expected: (0, 6));
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: First)["Health"] = 1);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 20_900, y: 1000))
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        ImmutableArray<InventoryItem> loot = session.Inventory.LootOf(id: CampOrderTests.Root(session: session)
                .Loot.Deaths[First].CorpseId);
        loot.Single(predicate: item => item.Id == bow).Condition.ShouldBe(expected: 0);
        Quantity(items: loot).ShouldBe(expected: 6);
        session.Step(elapsedMilliseconds: 3000);
        Combat(session: session).LastArrowId.ShouldBe(expected: 1);
        SpitAndAcidTests.Body(session: session, id: SpitAndAcidTests.Person).Health.ShouldBe(expected: 78);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A repeated attack sequence of a player gives the old answer and no second arrow. Whatever an arrow hits, a
    /// zombie, the ground or a wall, it never becomes an item again.
    /// </summary>
    [Fact]
    public void Phase08_E042_RepeatedSequenceReleasesOneArrow()
    {
        foreach (int target in new[] { 23_000, 0 })
        {
            FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
            CampSafetyTests.Threat(session: session, id: "stand-in", x: SpitAndAcidTests.Local(at: 23_000));
            Arm(session: session, owner: SpitAndAcidTests.Person, arrows: 5);
            var aim = new CombatAim(x: target, y: 1000);
            CombatOutcome first = BowShots.Loose(session: session, aim: aim);
            first.ArrowId.ShouldBe(expected: 1);
            first.Status.ShouldBe(expected: CombatStatus.Accepted);
            string items = CampGuardTests.Items(session: session);
            CombatOutcome again = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: aim);
            (again.Status, again.Replayed).ShouldBe(expected: (first.Status, true));
            CampGuardTests.Items(session: session).ShouldBe(expected: items);
            Combat(session: session).LastArrowId.ShouldBe(expected: 1);
            for (int step = 0; step < 100; step++)
            {
                session.Step(elapsedMilliseconds: 100);
            }

            Combat(session: session).Arrows.ShouldBeEmpty();
            SpitAndAcidTests.Body(session: session, id: "stand-in").Health.ShouldBe(expected: target > 0 ? 78 : 100);
            CampGuardTests.Items(session: session).ShouldBe(expected: items);
            All(session: session).ShouldBe(expected: 4);
        }

        FoundationSession wall = Archer(at: Wall + 12_000, hand: 3);
        SpitAndAcidTests.Build(session: wall, defenses: [SpitAndAcidTests.Wall()]);
        long next = wall.Inventory.NextItemId;
        for (int step = 0; step < 100; step++)
        {
            wall.Step(elapsedMilliseconds: 100);
        }

        CampOrderTests.Defense(session: wall, id: "right.wall.1").ShouldNotBeNull()
                .Health.ShouldBeLessThan(expected: 250 - 65);
        (All(session: wall), wall.Inventory.NextItemId).ShouldBe(expected: (0, next));
    }

    /// <summary>
    /// Two camp archers without arrows go for the last stack of the stash. The one with the lower ID gets all of it.
    /// The other one puts its bow away and fights without it when a threat comes. No arrow appears or gets lost.
    /// </summary>
    [Fact]
    public void Phase08_E043_LastStackHasOneOwner()
    {
        FoundationSession session = CampReservesTests.Start(stash: [new StartingStack(itemId: Arrow, quantity: 20,
                count: 1)]);
        foreach (string id in new[] { CampReservesTests.Worker, CampReservesTests.Third })
        {
            CampReservesTests.Place(session: session, survivorId: id, x: -10_000, role: "warrior-archer");
            _ = CampReservesTests.Wear(session: session, survivorId: id, slot: "left-hand", definitionId: "IT-07");
        }

        for (int step = 0; step < 60 && Carried(session: session, id: CampReservesTests.Worker) == 0; step++)
        {
            Carried(session: session, id: CampReservesTests.Third).ShouldBe(expected: 0);
            All(session: session).ShouldBe(expected: 20);
            session.Step(elapsedMilliseconds: 250);
        }

        (Carried(session: session, id: CampReservesTests.Worker), Carried(session: session,
                id: CampReservesTests.Third), All(session: session)).ShouldBe(expected: (20, 0, 20));
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: decimal.Truncate(
                d: CampSafetyTests.Position(session: session, id: CampReservesTests.Third)) - 2000);
        for (int step = 0; step < 8; step++)
        {
            session.Step(elapsedMilliseconds: 250);
        }

        int shot = (int)Combat(session: session).LastArrowId;
        shot.ShouldBeGreaterThan(expected: 0);
        (Carried(session: session, id: CampReservesTests.Worker), All(session: session)).ShouldBe(
                expected: (20 - shot, 20 - shot));
        CampRefillTests.Hands(inventory: session.Inventory, id: CampReservesTests.Third).ShouldBe(
                expected: [null, null]);
        CampReservesTests.Survivor(session: session, id: CampReservesTests.Third).Strikes.ShouldBeGreaterThan(
                expected: 0);
    }

    /// <summary>
    /// AC-09: a brute with a bow follows the same rules as an archer. Each arrow does 22 x 1.35 = 29.7 raw damage. It
    /// refills once and fights with its hands after the last arrow.
    /// </summary>
    [Fact]
    public void Ammo_NonArcherWithBow_FollowsTheSameRules()
    {
        FoundationSession session = Archer(at: Wall + 12_000, hand: 1, archetype: "brute");
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        _ = CampSaleTests.Carry(session: session, definitionId: Arrow, quantity: 2, owner: First, slot: "legs");
        for (int step = 0; step < 50; step++)
        {
            session.Step(elapsedMilliseconds: 100);
        }

        CampOrderTests.Defense(session: session, id: "right.wall.1").ShouldNotBeNull()
                .Health.ShouldBe(expected: 250 - (3 * 29.7m));
        (Carried(session: session), Combat(session: session).LastArrowId).ShouldBe(expected: (0, 3));
        Bow(session: session).ShouldBeNull();
        SpitAndAcidTests.Standing(session: session).ShouldBeLessThan(expected: Wall + 12_000);

        FoundationSession person = Archer(at: 30_000, hand: 15, person: 20_000, archetype: "brute");
        person.Step(elapsedMilliseconds: 16);
        person.Step(elapsedMilliseconds: 600);
        Combat(session: person).Impacts.ShouldHaveSingleItem().Hit.ShouldNotBeNull().Raw.ShouldBe(expected: 29.7m);
    }

    /// <summary>
    /// U-21: an archer stops 12 u before the wall in its way, and as far from the main building, and shoots its arrows
    /// at it. The last arrow gone, it walks to contact and strikes. The archers of a tower remember who hit it.
    /// </summary>
    [Fact]
    public void Archer_AtAStructure_ShootsUntilTheArrowsAreGone()
    {
        FoundationSession session = Archer(at: 45_000, hand: 2);
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        session.Step(elapsedMilliseconds: 0);
        SpitAndAcidTests.Choice(session: session).ShouldBe(expected: ("right.wall.1", -1, Wall + 12_000));
        List<(decimal health, long arrows, decimal at)> attacks = [(250, 0, 0)];
        for (int step = 0; step < 400 && WallHealth(session: session) > 250 - 44 - 6; step++)
        {
            session.Step(elapsedMilliseconds: 50);
            (decimal health, long arrows, decimal at) now = (WallHealth(session: session),
                    Combat(session: session).LastArrowId, SpitAndAcidTests.Standing(session: session));
            if ((now.health, now.arrows) != (attacks[^1].health, attacks[^1].arrows))
            {
                attacks.Add(item: now);
            }
        }

        attacks.Select(selector: row => (row.health, row.arrows)).ShouldBe(expected:
                [(250, 0), (250, 1), (228, 1), (228, 2), (206, 2), (200, 2)]);
        (attacks[1].at, attacks[3].at, attacks[5].at).ShouldBe(expected: (Wall + 12_000, Wall + 12_000, Wall + 1100));
        (Carried(session: session), SpitAndAcidTests.Body(session: session).Strikes).ShouldBe(expected: (0, 1));

        FoundationSession main = Archer(at: 12_250, hand: 1);
        decimal full = CampOrderTests.Defense(session: main, id: RunCampSites.MainId).ShouldNotBeNull().Health;
        main.Step(elapsedMilliseconds: 0);
        SpitAndAcidTests.Choice(session: main).ShouldBe(expected: (RunCampSites.MainId, 0, null));
        main.Step(elapsedMilliseconds: 16);
        main.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Defense(session: main, id: RunCampSites.MainId).ShouldNotBeNull()
                .Health.ShouldBe(expected: full - 22);

        FoundationSession tower = Archer(at: 100_000, hand: 1);
        decimal side = SpitAndAcidTests.Raise(session: tower, id: "right.tower.1", at: 21_000);
        SpitAndAcidTests.Place(session: tower, id: First, at: side + 12_000);
        tower.Step(elapsedMilliseconds: 0);
        tower.Step(elapsedMilliseconds: 16);
        tower.Step(elapsedMilliseconds: 600);
        CampOrderTests.Root(session: tower).Camp.Guards.Attackers.Select(selector: pair => (pair.StructureId,
                pair.SurvivorId)).ShouldBe(expected: [("right.tower.1", First)]);
        CampGuardTests.Slots(session: tower).ShouldHaveSingleItem().TargetId.ShouldBe(expected: First);
    }

    /// <summary>
    /// The bow breaks with the first arrow, and the club after one strike. Then nothing usable is left in the hands and
    /// the zombie strikes with its fists.
    /// </summary>
    [Fact]
    public void Fallback_NoWeaponLeft_UsesFists()
    {
        FoundationSession session = Archer(at: Wall + 1400, hand: 3, condition: 1);
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        InventoryItem club = Pack(session: session, weapon: "IT-04");
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Replace(
                oldValue: club, newValue: club with { Condition = 1 }))).ShouldBeTrue();
        foreach (decimal health in new[] { 250m - 22, 250 - 22 - 18, 250 - 22 - 18 - 6, 250 - 22 - 18 - 12 })
        {
            for (int step = 0; step < 100 && WallHealth(session: session) > health; step++)
            {
                session.Step(elapsedMilliseconds: 50);
            }

            WallHealth(session: session).ShouldBe(expected: health);
        }

        RunCombatRefill.Hands.Select(selector: hand => session.Inventory.Equipped(survivorId: First, slot: hand))
                .OfType<InventoryItem>().ShouldAllBe(elementPredicate: item => item.Condition == 0
                        || RunCombatRefill.IsArrow(item: item));
        session.Inventory.Find(itemId: club.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 0);
        (Carried(session: session), SpitAndAcidTests.Standing(session: session)).ShouldBe(expected: (2, Wall + 1100));
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A zombie in contact whose only weapon is broken takes the usable one it carries before it strikes again. With
    /// two broken weapons and nothing else it frees a hand and strikes with its fist.
    /// </summary>
    [Theory]
    [InlineData(true, 18)]
    [InlineData(false, 8)]
    public void Contact_BrokenWeapon_IsReplaced(bool spare, int damage)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        _ = SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 21_000);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-05", slot: "right-hand", owner: First, condition: 0);
        if (spare)
        {
            _ = Pack(session: session, weapon: "IT-04");
        }
        else
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand", owner: First,
                    condition: 0);
        }

        session.Step(elapsedMilliseconds: 16);
        SpitAndAcidTests.Body(session: session, id: SpitAndAcidTests.Person).Health.ShouldBe(expected: 100);
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        SpitAndAcidTests.Body(session: session, id: SpitAndAcidTests.Person).Health.ShouldBe(expected: 100 - damage);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A zombie that has nothing to take keeps the same inventory for fifty steps. One that cannot even put its empty
    /// bow away tries again only after the interval of its fists. This wait is no strike, so it keeps no place at
    /// what the zombie struck before, and its last blow or shot does not show again.
    /// </summary>
    [Fact]
    public void Refill_NothingToTake_DoesNotRepeatEachStep()
    {
        FoundationSession session = Archer(at: 60_000, hand: 1);
        CampOrderTests.Seed(session: session, edit: root => root["Combat"].ShouldNotBeNull()["LastArrowId"] = 5);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.RemoveAll(
                match: RunCombatRefill.IsArrow))).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 16);
        Bow(session: session).ShouldBeNull();
        RunInventory kept = session.Inventory;
        for (int step = 0; step < 50; step++)
        {
            session.Step(elapsedMilliseconds: 16);
            session.Inventory.ShouldBeSameAs(expected: kept);
        }

        string stuck = string.Concat(values: Enumerable.Repeat(element: "z", count: 126));
        FoundationSession full = SpitAndAcidTests.Field(person: -30_000);
        CampSafetyTests.Threat(session: full, id: stuck, x: 50_000);
        CampOrderTests.Seed(session: full, edit: root =>
                CampSafetyTests.Survivor(root: root, id: stuck)["Role"] = "brute");
        _ = SurvivorsMeleeTests.Equip(session: full, id: "IT-07", slot: "right-hand", owner: stuck);
        RunPublication root = CampOrderTests.Root(session: full);
        RunSurvivor body = SpitAndAcidTests.Body(session: full, id: stuck);
        RunSurvivor struck = body with { StruckId = "right.wall.1" };
        RunPublication before = RunCampPolicy.Frame(root: root, bundle: new CampBundle(camp: root.Camp,
                population: root.Population.Replace(previous: body, current: struck), inventory: root.Inventory,
                world: root.World, combat: root.Combat));
        RunPublication after = ZombieShots.Act(frame: before, body: struck, targetId: RunCampSites.MainId);
        after.Inventory.ShouldBeSameAs(expected: before.Inventory);
        RunSurvivor waiting = after.Population.Survivors.Single(predicate: row => CampOrderTests.Same(left: row.Id,
                right: stuck));
        (waiting.AttackAvailableAt, waiting.StruckId).ShouldBe(expected: (before.ElapsedMilliseconds + 1600, null));
        ZombieShots.Act(frame: after, body: waiting, targetId: RunCampSites.MainId).ShouldBeSameAs(expected: after);

        RunSurvivor landed = body with { StruckId = "right.wall.1", StrikeAt = 0, LandedAt = 0 };
        RunSurvivor shot = body with { StrikeAt = 0, StrikeAim = new CombatAim(x: 1, y: 1) };
        foreach (RunSurvivor old in new[] { landed, shot })
        {
            RunPublication frame = ZombieShots.Act(frame: RunCampPolicy.Frame(root: root, bundle: new CampBundle(
                    camp: root.Camp, population: root.Population.Replace(previous: body, current: old),
                    inventory: root.Inventory, world: root.World, combat: root.Combat)), body: old,
                    targetId: RunCampSites.MainId);
            RunSurvivor row = frame.Population.Survivors.Single(predicate: item => CampOrderTests.Same(
                    left: item.Id, right: stuck));
            (row.StrikeAt, row.StrikeAim, row.LandedAt, row.StruckId).ShouldBe(expected: (null, null, null, null),
                    customMessage: "the last blow does not show again while the zombie waits");
        }
    }

    private const string First = SpitAndAcidTests.First;
    private const string Arrow = "IT-02";
    private const string Other = "left-hand";

    /// <summary>The side of the first right wall that looks away from the camp.</summary>
    private const long Wall = 27_000;

    /// <summary>
    /// Gives an authored run with one zombie that has trousers, a bow in the right hand and arrows in the left one. It
    /// has made no choice yet when the person is far away.
    /// </summary>
    private static FoundationSession Archer(decimal at, int hand, decimal person = -30_000,
            string archetype = "archer", decimal? condition = null)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: person);
        SpitAndAcidTests.Add(session: session, archetype: archetype, at: at).ShouldBe(expected: First);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-12", slot: "legs", owner: First);
        Arm(session: session, owner: First, arrows: hand, condition: condition);
        SpitAndAcidTests.Face(session: session).ShouldBe(expected: Wall);
        session.Step(elapsedMilliseconds: 0);
        return session;
    }

    private static void Arm(FoundationSession session, string owner, int arrows, decimal? condition = null)
    {
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: owner,
                condition: condition);
        _ = SurvivorsMeleeTests.Equip(session: session, id: Arrow, slot: Other, owner: owner, quantity: arrows);
    }

    /// <summary>Gives the zombie a backpack with one melee weapon in it.</summary>
    private static InventoryItem Pack(FoundationSession session, string weapon)
    {
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack", owner: First);
        return CampSaleTests.Carry(session: session, definitionId: weapon, quantity: 1, owner: First,
                slot: "backpack");
    }

    private static CombatState Combat(FoundationSession session)
    {
        return SpitAndAcidTests.Combat(session: session);
    }

    private static InventoryItem? Bow(FoundationSession session)
    {
        return RunBowDraw.Held(inventory: session.Inventory, survivorId: First)?.bow;
    }

    private static decimal WallHealth(FoundationSession session)
    {
        return CampOrderTests.Defense(session: session, id: "right.wall.1").ShouldNotBeNull().Health;
    }

    /// <summary>Counts the arrows in the hand beside the bow.</summary>
    private static int Hand(FoundationSession session)
    {
        return session.Inventory.Equipped(survivorId: First, slot: Other)?.Quantity ?? 0;
    }

    private static int Carried(FoundationSession session, string id = First)
    {
        return CampRefillTests.CarriedArrows(inventory: session.Inventory, id: id);
    }

    /// <summary>Counts all arrows of the world that are items.</summary>
    private static int All(FoundationSession session)
    {
        return Quantity(items: session.Inventory.Items);
    }

    private static int Quantity(ImmutableArray<InventoryItem> items)
    {
        return items.Where(predicate: RunCombatRefill.IsArrow).Sum(selector: item => item.Quantity);
    }
}
