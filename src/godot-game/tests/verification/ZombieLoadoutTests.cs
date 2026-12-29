using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Loadout;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the belongings of new zombies: the rolls, the places, the batch insert, death and restore.</summary>
[Trait("Tier", "1")]
public sealed class ZombieLoadoutTests
{
    /// <summary>Every archer has money in the trousers, a usable bow, and arrows in the other hand first.</summary>
    [Fact]
    public void ZombieBelongings_Archer_HoldsBowArrowsAndMoney()
    {
        foreach ((string quality, int lowest, int highest) in _money)
        {
            ImmutableArray<InventoryItem>[] lots = [.. Enumerable.Range(start: 0, count: 200).Select(
                    selector: index => Generate(archetype: "archer", quality: quality, index: index,
                            zombieId: Zombie(number: index)))];
            foreach ((int index, ImmutableArray<InventoryItem> lot) in lots.Index())
            {
                InventoryItem trousers = Worn(lot: lot, slot: "legs").ShouldNotBeNull();
                trousers.DefinitionId.ShouldBe(expected: "IT-12");
                InventoryItem money = lot.First(predicate: item => item.DefinitionId is "IT-01");
                money.Quantity.ShouldBeInRange(from: lowest, to: highest);
                ((ContainerCell)money.Location).ContainerId.ShouldBe(expected: trousers.Id);
                InventoryItem bow = Worn(lot: lot, slot: "right-hand").ShouldNotBeNull();
                bow.DefinitionId.ShouldBe(expected: "IT-07");
                bow.Condition.ShouldNotBeNull().ShouldBeGreaterThan(expected: 0);
                InventoryItem held = Worn(lot: lot, slot: "left-hand").ShouldNotBeNull();
                held.DefinitionId.ShouldBe(expected: "IT-02");
                int arrows = Drawn(quality: quality, index: index)[RollKind.ArcherArrows];
                arrows.ShouldBeInRange(from: 24, to: 48);
                held.Quantity.ShouldBe(expected: Math.Min(val1: arrows, val2: 30));
                if (arrows > 30)
                {
                    (lot[4].DefinitionId, lot[4].Quantity).ShouldBe(expected: ("IT-02", arrows - 30));
                    ((ContainerCell)lot[4].Location).ContainerId.ShouldBe(expected: trousers.Id);
                }
            }

            RunInventory inventory = Insert(lots: lots);
            RunInventoryRules.IsValid(inventory: inventory, definitions: Packaged,
                    population: People(count: lots.Length)).ShouldBeTrue();
        }
    }

    /// <summary>Two lots get their own numbers and containers, and every older item stays the same object.</summary>
    [Fact]
    public void InventoryBatch_TwoLots_GetTheirOwnNumbers()
    {
        RunInventory before = Start();
        ImmutableArray<InventoryItem>[] lots = [.. Enumerable.Range(start: 0, count: 2).Select(selector: index =>
                Generate(archetype: "archer", quality: "Q2", index: index, zombieId: Zombie(number: index)))];
        RunInventory after = Insert(lots: lots, before: before);
        int old = before.Items.Length;
        after.Items.Length.ShouldBe(expected: old + lots[0].Length + lots[1].Length);
        for (int index = 0; index < old; index++)
        {
            after.Items[index].ShouldBeSameAs(expected: before.Items[index]);
        }

        after.Items.Skip(count: old).Select(selector: item => item.Id).ShouldBe(expected: Enumerable.Range(start: 0,
                count: after.Items.Length - old).Select(selector: index => before.NextItemId + index));
        after.NextItemId.ShouldBe(expected: before.NextItemId + lots[0].Length + lots[1].Length);
        for (int index = 0; index < 2; index++)
        {
            long trousers = after.Equipped(survivorId: Zombie(number: index), slot: "legs").ShouldNotBeNull().Id;
            after.InContainer(containerId: trousers).Select(selector: item => item.DefinitionId)
                    .First().ShouldBe(expected: "IT-01");
            after.CarriedBy(survivorId: Zombie(number: index)).Select(selector: Describe).ShouldBe(
                    expected: lots[index].Select(selector: Describe));
        }

        RunInventoryRules.IsValid(inventory: after, definitions: Packaged, population: People(count: 2))
                .ShouldBeTrue();
        InventoryBatch.Insert(inventory: before, lots: [], definitions: Packaged, population: People(count: 0))
                .ShouldBeSameAs(expected: before);
    }

    /// <summary>
    /// A lot with a foreign container, a second owner, a wrong number or a known owner is refused, and so is an owner
    /// that does not live or an ID counter at its end.
    /// </summary>
    [Fact]
    public void InventoryBatch_WrongLot_IsRefused()
    {
        ImmutableArray<InventoryItem> lot = Generate(archetype: "archer", quality: "Q0", index: 0,
                zombieId: Zombie(number: 0));
        InventoryItem money = lot[1];
        var cell = (ContainerCell)money.Location;
        InventoryLocation[] places =
        [
            Cell(container: 0, x: cell.X), Cell(container: lot.Length + 1, x: cell.X), Cell(container: 3, x: cell.X),
            Cell(container: 1, x: 2), new Ground(pileId: "run.pile.1"),
            new StashCell(page: 0, x: 0, y: 0, rotated: false, footprint: cell.Footprint),
            new Equipment(survivorId: Zombie(number: 1), slot: "belt"),
            new Equipment(survivorId: "survivor-01", slot: "belt"),
        ];
        foreach (InventoryLocation place in places)
        {
            Refused(lots: [lot.SetItem(index: 1, item: money with { Location = place })]);
        }

        Refused(lots: [lot.SetItem(index: 1, item: new InventoryItem(id: 1, definitionId: money.DefinitionId,
                quantity: 1, condition: null, location: money.Location, storageGrid: null))]);
        Refused(lots: [lot.RemoveAt(index: 0)]);
        Refused(lots: [lot, lot]);
        Refused(lots: [lot, [Belt(id: 1, zombie: 0)]]);
        Refused(lots: [[]]);
        Refused(lots: [default]);
        Refused(lots: [Generate(archetype: "archer", quality: "Q0", index: 0, zombieId: Zombie(number: 2))]);
        Refused(lots: [lot], before: Insert(lots: [[lot[0]]]));
        RunInventory start = Start();
        Refused(lots: [lot], before: start.WithItems(items: start.Items, nextItemId: long.MaxValue - lot.Length));
        InventoryBatch.Insert(inventory: start.WithItems(items: start.Items, nextItemId: long.MaxValue - lot.Length
                - 1), lots: [lot], definitions: Packaged, population: People(count: 1)).NextItemId.ShouldBe(
                        expected: long.MaxValue - 1);
    }

    /// <summary>
    /// A lot that would be legal in the whole inventory is refused when it reaches into another lot, wears items of
    /// two zombies or counts its items in another order.
    /// </summary>
    [Fact]
    public void InventoryBatch_LotsThatTouchEachOther_AreRefused()
    {
        Insert(lots: [[Belt(id: 1, zombie: 0)], [Belt(id: 1, zombie: 1), Money(id: 2, container: 1)]]).Items.Length
                .ShouldBe(expected: Start().Items.Length + 3);
        Refused(lots: [[Belt(id: 1, zombie: 0)], [Belt(id: 1, zombie: 1), Money(id: 2, container: 0)]]);
        Refused(lots: [[Belt(id: 1, zombie: 0), Money(id: 2, container: 3)], [Belt(id: 1, zombie: 1)]]);
        Refused(lots: [[Belt(id: 1, zombie: 0), Belt(id: 2, zombie: 1)], [Belt(id: 1, zombie: 2)]], people: 3);
        Refused(lots: [[Money(id: 2, container: 1), Belt(id: 1, zombie: 0)]]);
    }

    /// <summary>
    /// The zombies of one wave draw independently: for each draw, the ten zombies of a wave spread over five equal
    /// parts of the range like ten independent numbers. The mean of the chi-square value is then 4.
    /// </summary>
    [Fact]
    public void SpawnRandom_NeighboursInAWave_DrawIndependently()
    {
        const int Waves = 400;
        double[] totals = new double[Enum.GetValues<RollKind>().Length];
        for (int wave = 0; wave < Waves; wave++)
        {
            ReplayRandom[] streams = [.. Enumerable.Range(start: 0, count: 10).Select(selector: index =>
                    SpawnRandom.For(secret: Zombie(number: wave), contract: ReplayRandom.PinnedRuntimeContract,
                            waveId: Wave, index: index))];
            for (int draw = 0; draw < totals.Length; draw++)
            {
                int[] parts = new int[5];
                foreach (ReplayRandom stream in streams)
                {
                    parts[SpawnRandom.Below(random: stream, limit: 5)]++;
                }

                totals[draw] += parts.Sum(selector: count => (count - 2) * (count - 2) / 2.0);
            }
        }

        totals.ShouldAllBe(elementPredicate: total => total / Waves > 3.4 && total / Waves < 4.6);
    }

    /// <summary>
    /// E030: each roll reaches the lowest and the highest number of its range, and a chance of p percent holds for the
    /// roll p - 1 and not for p.
    /// </summary>
    [Fact]
    public void Phase08_E030_LowestAndHighestRoll_GiveTheEdgesOfEveryRange()
    {
        for (int index = 0; index < 5; index++)
        {
            string quality = _money[index].quality;
            LoadoutRolls[] drawn = [.. Enumerable.Range(start: 0, count: 2000).Select(selector: number =>
                    Drawn(quality: quality, index: number))];
            foreach (RollKind kind in Enum.GetValues<RollKind>())
            {
                (drawn.Min(selector: rolls => rolls[kind]), drawn.Max(selector: rolls => rolls[kind])).ShouldBe(
                        expected: Range(kind: kind, index: index), customMessage: quality + " " + kind);
            }

            foreach ((RollKind kind, int[] percents, string item, (RollKind, int)[] others) in Chances())
            {
                int percent = percents[index];
                string message = quality + " " + kind;
                Count(lot: Make(quality: quality, changes: [.. others, (kind, percent)]), item: item).ShouldBe(
                        expected: 0, customMessage: message);
                if (percent > 0)
                {
                    Count(lot: Make(quality: quality, changes: [.. others, (kind, percent - 1)]), item: item).ShouldBe(
                            expected: 1, customMessage: message);
                }
            }

            (int lowest, int highest) = (_money[index].lowest, _money[index].highest);
            Count(lot: Make(quality: quality, changes: (RollKind.Money, lowest)), item: "IT-01").ShouldBe(
                    expected: lowest);
            Count(lot: Make(quality: quality, changes: (RollKind.Money, highest)), item: "IT-01").ShouldBe(
                    expected: highest);
        }

        foreach ((RollKind kind, int amount, int held, int stored) in new[]
        {
            (RollKind.ArcherArrows, 24, 24, 0), (RollKind.ArcherArrows, 48, 30, 18),
            (RollKind.BowArrows, 15, 15, 0), (RollKind.BowArrows, 30, 30, 0),
        })
        {
            ImmutableArray<InventoryItem> lot = Make(archetype: kind is RollKind.ArcherArrows ? "archer" : "runner",
                    quality: "Q0", changes: [(RollKind.Weapon, 99), (kind, amount)]);
            Worn(lot: lot, slot: "right-hand").ShouldNotBeNull().DefinitionId.ShouldBe(expected: "IT-07");
            Worn(lot: lot, slot: "left-hand").ShouldNotBeNull().Quantity.ShouldBe(expected: held);
            Count(lot: lot, item: "IT-02").ShouldBe(expected: held + stored);
        }

        foreach ((RollKind kind, RollKind amount, int[] edges, string item) in new[]
        {
            (RollKind.ExtraArrows, RollKind.ExtraArrowsAmount, new[] { 8, 20 }, "IT-02"),
            (RollKind.Food, RollKind.FoodAmount, new[] { 1, 2 }, "IT-08"),
        })
        {
            foreach (int edge in edges)
            {
                Count(lot: Make(quality: "Q0", changes: [(kind, 0), (amount, edge)]), item: item).ShouldBe(
                        expected: edge);
            }
        }
    }

    /// <summary>
    /// E031: an optional item never takes a slot from another one. A helmet keeps the cap away, arrows keep a second
    /// weapon away, fists take no second weapon, and the armored type wears one armor, whatever the general roll says.
    /// </summary>
    [Fact]
    public void Phase08_E031_TakenSlot_SkipsTheOptionalItem()
    {
        ImmutableArray<InventoryItem> covered = Make(quality: "Q4", changes: [(RollKind.Helmet, 0),
            (RollKind.Cap, 0)]);
        Worn(lot: covered, slot: "headwear").ShouldNotBeNull().DefinitionId.ShouldBe(expected: "IT-18");
        Count(lot: covered, item: "IT-14").ShouldBe(expected: 0);
        foreach (string archetype in (string[])["archer", "runner"])
        {
            ImmutableArray<InventoryItem> bow = Make(archetype: archetype, quality: "Q4",
                    changes: [(RollKind.Weapon, 99), (RollKind.SecondWeapon, 0)]);
            Describe(lot: bow).ShouldBe(expected: Describe(lot: Make(archetype: archetype, quality: "Q4",
                    changes: (RollKind.Weapon, 99))));
        }

        Describe(lot: Make(quality: "Q4", changes: (RollKind.SecondWeapon, 0))).ShouldBe(expected: Describe(
                lot: Make(quality: "Q4")));
        ImmutableArray<InventoryItem> pair = Make(quality: "Q4", changes: [(RollKind.Weapon, 15),
            (RollKind.SecondWeapon, 0), (RollKind.SecondWeaponPick, 10)]);
        Worn(lot: pair, slot: "right-hand").ShouldNotBeNull().DefinitionId.ShouldBe(expected: "IT-04");
        Worn(lot: pair, slot: "left-hand").ShouldNotBeNull().DefinitionId.ShouldBe(expected: "IT-03");
        foreach ((int general, int plated, string armor) in new[] { (0, 79, "IT-20"), (99, 80, "IT-19") })
        {
            ImmutableArray<InventoryItem> lot = Make(archetype: "armored", quality: "Q4",
                    changes: [(RollKind.BodyArmor, general), (RollKind.BodyArmorPlated, plated)]);
            Worn(lot: lot, slot: "body-armor").ShouldNotBeNull().DefinitionId.ShouldBe(expected: armor);
            (Count(lot: lot, item: "IT-19") + Count(lot: lot, item: "IT-20")).ShouldBe(expected: 1);
        }

        foreach (string archetype in Packaged.Campaign.Zombies.Order)
        {
            (RollKind, int)[] mandatory = [(RollKind.Money, 12), (RollKind.Weapon, 15), (RollKind.ArcherArrows, 48)];
            string[] few = Describe(lot: Make(archetype: archetype, quality: "Q4", changes: mandatory));
            Describe(lot: Make(archetype: archetype, quality: "Q4", changes: [.. mandatory, .. EveryHit()]))
                    .Take(count: few.Length).ShouldBe(expected: few, customMessage: archetype);
        }
    }

    /// <summary>
    /// E032: an item without a free cell is left out and nothing else changes. Without a place for a guarantee, the
    /// table is refused, and the generator stops instead of leaving the item out.
    /// </summary>
    [Fact]
    public void Phase08_E032_NoFreeCell_SkipsOnlyThatItem()
    {
        string[] few = Describe(lot: Make(archetype: "archer", quality: "Q0", changes: (RollKind.ArcherArrows, 48)));
        (RollKind, int)[] hits = [(RollKind.ArcherArrows, 48), (RollKind.Pouch, 0), (RollKind.ExtraArrows, 0),
            (RollKind.Food, 0), (RollKind.SpareWeapon, 0), (RollKind.SpareArmor, 0)];
        Describe(lot: Make(archetype: "archer", quality: "Q0", changes: [.. hits, (RollKind.FoodPick, 2)])).ShouldBe(
                expected: few);
        Describe(lot: Make(archetype: "archer", quality: "Q0", changes: [.. hits, (RollKind.FoodPick, 0)])).ShouldBe(
                expected: [.. few, "IT-08|1||1:0,1,False"]);
        Should.Throw<InvalidDataException>(actual: () => CampWildlifeTests.Configured(edits: (LootPath, "        48",
                "        200"))).Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + LootPath
                        + ": guarantees.archer.arrows, value 200, does not fit an empty body: archer with quality Q0");
        Should.Throw<InvalidDataException>(actual: () => Make(archetype: "archer", quality: "Q0",
                changes: (RollKind.ArcherArrows, 200))).Message.ShouldBe(
                        expected: "RUN_LOADOUT_GUARANTEE archer IT-02");
    }

    /// <summary>
    /// Stored items fill the trousers, the shirt, the belt and the backpack before the pouch. The pouch itself needs a
    /// level that the nesting limit allows.
    /// </summary>
    [Fact]
    public void ZombieBelongings_StoredItems_FillTheContainersInOrder()
    {
        (RollKind, int)[] hits = [(RollKind.ArcherArrows, 48), (RollKind.Torso, 0), (RollKind.Pouch, 0),
            (RollKind.ExtraArrows, 0), (RollKind.Food, 0)];
        Places(lot: Make(archetype: "archer", quality: "Q0", changes: hits)).ShouldBe(expected:
                ["IT-01 in IT-12", "IT-02 in IT-12", "IT-22 in IT-11", "IT-02 in IT-22", "IT-08 in IT-12"]);
        Places(lot: Make(archetype: "archer", quality: "Q0", changes: [.. hits, (RollKind.Belt, 0),
            (RollKind.Backpack, 0), (RollKind.SpareWeapon, 0), (RollKind.SpareArmor, 0)])).ShouldBe(expected:
                ["IT-01 in IT-12", "IT-02 in IT-12", "IT-22 in IT-11", "IT-02 in IT-21", "IT-08 in IT-12",
                    "IT-04 in IT-21", "IT-19 in IT-23"]);
        RunDefinitions flat = CampWildlifeTests.Configured(edits: ("content/config/inventory.json",
                "\"maximumLevels\": 3", "\"maximumLevels\": 1"));
        Places(lot: Make(archetype: "archer", quality: "Q0", definitions: flat, changes: hits)).ShouldBe(expected:
                ["IT-01 in IT-12", "IT-02 in IT-12", "IT-02 in IT-11", "IT-08 in IT-12"]);
    }

    /// <summary>
    /// E034: a condition is the exact share of the maximum, from the minimum of the quality to all of it. An item
    /// without a condition gets none.
    /// </summary>
    [Fact]
    public void Phase08_E034_Condition_IsAnExactShareOfTheMaximum()
    {
        Worn(lot: Make(quality: "Q4", changes: [(RollKind.Weapon, 25), (RollKind.WeaponCondition, 73)]),
                slot: "right-hand").ShouldNotBeNull().Condition.ShouldBe(expected: 87.6m);
        int[] minimum = [60, 65, 70, 80, 90];
        for (int index = 0; index < 5; index++)
        {
            string quality = _money[index].quality;
            for (int percent = minimum[index]; percent <= 100; percent++)
            {
                int club = Packaged.Campaign.Loot.Qualities[quality].WeaponWeights.Weights[0];
                ImmutableArray<InventoryItem> lot = Make(archetype: "armored", quality: quality, changes:
                [
                    (RollKind.Weapon, club), (RollKind.WeaponCondition, percent),
                    (RollKind.BodyArmorCondition, percent), (RollKind.Backpack, 0), (RollKind.SpareArmor, 0),
                    (RollKind.SpareArmorCondition, percent), (RollKind.Belt, 0), (RollKind.SpareWeapon, 0),
                    (RollKind.SpareWeaponCondition, percent),
                ]);
                lot.Where(predicate: item => item.Condition is not null).Select(selector: item => (item.DefinitionId,
                        item.Condition)).ShouldBe(expected: [("IT-19", percent), ("IT-04", percent * 1.5m),
                            ("IT-04", percent * 1.5m), ("IT-19", percent)]);
            }
        }

        ImmutableArray<InventoryItem> rich = Make(quality: "Q4", changes: [(RollKind.Weapon, 25),
            (RollKind.SecondWeapon, 0), (RollKind.SecondWeaponPick, 64), (RollKind.SecondWeaponCondition, 91),
            (RollKind.Helmet, 0), (RollKind.HelmetCondition, 97)]);
        Worn(lot: rich, slot: "left-hand").ShouldNotBeNull().Condition.ShouldBe(expected: 200.2m);
        Worn(lot: rich, slot: "headwear").ShouldNotBeNull().Condition.ShouldBe(expected: 97);
    }

    /// <summary>
    /// Every archetype of every quality carries a legal set. All items of the game appear but the five of the camp
    /// buildings: tools, wood, potatoes and metal scraps are no zombie loot (specification 17.9).
    /// </summary>
    [Fact]
    public void ZombieBelongings_SevenArchetypesFiveQualities_AreAlwaysValid()
    {
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        Packaged.Campaign.Zombies.Order.Length.ShouldBe(expected: 7);
        foreach (string archetype in Packaged.Campaign.Zombies.Order)
        {
            foreach ((string quality, int lowest, int highest) in _money)
            {
                ImmutableArray<InventoryItem>[] lots = [.. Enumerable.Range(start: 0, count: 100).Select(
                        selector: index => Generate(archetype: archetype, quality: quality, index: index,
                                zombieId: Zombie(number: index)))];
                RunInventoryRules.IsValid(inventory: Insert(lots: lots), definitions: Packaged,
                        population: People(count: lots.Length)).ShouldBeTrue();
                foreach (ImmutableArray<InventoryItem> lot in lots)
                {
                    Worn(lot: lot, slot: "legs").ShouldNotBeNull();
                    Count(lot: lot, item: "IT-01").ShouldBeInRange(from: lowest, to: highest);
                    if (archetype is "armored")
                    {
                        Worn(lot: lot, slot: "body-armor").ShouldNotBeNull().Condition.ShouldNotBeNull()
                                .ShouldBeGreaterThan(expected: 0);
                    }

                    if (Worn(lot: lot, slot: "right-hand")?.DefinitionId is "IT-07")
                    {
                        InventoryItem held = Worn(lot: lot, slot: "left-hand").ShouldNotBeNull();
                        held.DefinitionId.ShouldBe(expected: "IT-02");
                        held.Quantity.ShouldBeInRange(from: archetype is "archer" ? 24 : 15, to: 30);
                    }

                    seen.UnionWith(other: lot.Select(selector: item => item.DefinitionId));
                }
            }
        }

        string[] camp = ["IT-25", "IT-26", "IT-27", "IT-28", "IT-29", "IT-30", "IT-31"];
        Packaged.Items.Keys.Intersect(second: camp, comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 7);
        seen.Order(comparer: StringComparer.Ordinal).ShouldBe(expected: Packaged.Items.Keys.Except(second: camp,
                comparer: StringComparer.Ordinal).Order(comparer: StringComparer.Ordinal));
    }

    /// <summary>
    /// Over all numbers of a weapon roll, each weapon comes up exactly as often as its weight says. The second weapon
    /// uses the same weights of the melee weapons, and the spare weapon those of all weapons without fists.
    /// </summary>
    [Fact]
    public void ZombieBelongings_Shares_FollowTheTable()
    {
        (string quality, int[] weights)[] table =
        [
            ("Q0", [55, 25, 15, 0, 0, 5]), ("Q1", [40, 25, 20, 8, 2, 5]), ("Q2", [25, 20, 20, 15, 10, 10]),
            ("Q3", [20, 15, 15, 20, 15, 15]), ("Q4", [15, 10, 10, 25, 20, 20]),
        ];
        string[] pool = ["fists", "IT-04", "IT-03", "IT-05", "IT-06", "IT-07"];
        foreach ((string quality, int[] weights) in table)
        {
            Shares(rolls: 100, pick: roll => Worn(lot: Make(quality: quality, changes: (RollKind.Weapon, roll)),
                    slot: "right-hand")).ShouldBe(expected: Rows(ids: pool, weights: weights));
            Shares(rolls: weights[1..].Sum(), pick: roll => Make(quality: quality, changes: [(RollKind.Backpack, 0),
                (RollKind.SpareWeapon, 0), (RollKind.SpareWeaponPick, roll)])[^1]).ShouldBe(
                        expected: Rows(ids: pool[1..], weights: weights[1..]));
            if (quality is "Q2" or "Q3" or "Q4")
            {
                Shares(rolls: weights[1..5].Sum(), pick: roll => Worn(lot: Make(quality: quality,
                        changes: [(RollKind.Weapon, weights[0]), (RollKind.SecondWeapon, 0),
                            (RollKind.SecondWeaponPick, roll)]), slot: "left-hand")).ShouldBe(
                                    expected: Rows(ids: pool[1..5], weights: weights[1..5]));
            }
        }

        Shares(rolls: 3, pick: roll => Make(quality: "Q0", changes: [(RollKind.Food, 0),
            (RollKind.FoodPick, roll)])[^1]).ShouldBe(expected: Rows(ids: ["IT-08", "IT-09", "IT-10"],
                    weights: [1, 1, 1]));
    }

    /// <summary>A quality that knows only fists draws as many numbers as any other and gives no weapon.</summary>
    [Fact]
    public void ZombieBelongings_PoolWithoutWeights_UsesItsDrawAndGivesNothing()
    {
        var unarmed = new QualitySettings(id: "Q0", money: (1, 1), weaponWeights: new WeightTable(
                weights: [100, 0, 0, 0, 0, 0]), bodyArmorPercent: 0, platedSharePercent: 0, helmetPercent: 0,
                backpackPercent: 100, minimumConditionPercent: 60, coatSharePercent: 0, fieldBackpackSharePercent: 100,
                secondMeleePercent: 100);
        ReplayRandom random = Stream(index: 0);
        var rolls = LoadoutRolls.Draw(definitions: Packaged, quality: unarmed, random: random);
        random.DrawPosition.ShouldBe(expected: 34);
        (rolls[RollKind.SecondWeaponPick], rolls[RollKind.SpareWeaponPick]).ShouldBe(expected: (0, 0));
        ZombieBelongings.Build(definitions: Packaged, archetypeId: "archer", quality: unarmed, rolls: Rolls(
                quality: unarmed, changes: [(RollKind.SpareWeapon, 0), (RollKind.SecondWeapon, 0)]),
                zombieId: Zombie(number: 0)).Select(selector: item => item.DefinitionId).ShouldBe(
                        expected: ["IT-12", "IT-01", "IT-07", "IT-02", "IT-24"]);
    }

    /// <summary>
    /// A restored wave can name a quality that the table no longer has. The closest earlier quality takes its place.
    /// </summary>
    [Theory]
    [InlineData("Q9", "Q4")]
    [InlineData("Q2+", "Q2")]
    [InlineData("A", "Q0")]
    public void ZombieBelongings_UnknownQuality_UsesTheClosestEarlierOne(string unknown, string used)
    {
        for (int index = 0; index < 20; index++)
        {
            Generate(archetype: "runner", quality: unknown, index: index).ShouldBe(expected: Generate(
                    archetype: "runner", quality: used, index: index));
        }
    }

    /// <summary>
    /// E033: the 34 rolls have one order, and every zombie uses all of them. A death moves the same items to the
    /// corpse: worn items into its slots, stored items stay in their cells.
    /// </summary>
    [Fact]
    public void Phase08_E033_FixedRollOrder_AndDeathMovesTheSameItems()
    {
        string[] order =
        [
            "Money", "Weapon", "WeaponCondition", "ArcherArrows", "BowArrows", "BodyArmor", "BodyArmorPlated",
            "BodyArmorCondition", "Helmet", "HelmetCondition", "Torso", "TorsoCoat", "Boots", "Cap", "Gloves", "Face",
            "Belt", "Backpack", "BackpackField", "Pouch", "SecondWeapon", "SecondWeaponPick", "SecondWeaponCondition",
            "ExtraArrows", "ExtraArrowsAmount", "Food", "FoodPick", "FoodAmount", "SpareWeapon", "SpareWeaponPick",
            "SpareWeaponCondition", "SpareArmor", "SpareArmorPlated", "SpareArmorCondition",
        ];
        Enum.GetNames<RollKind>().ShouldBe(expected: order);
        LoadoutRolls rolls = Drawn(quality: "Q3", index: 5);
        ReplayRandom plain = Stream(index: 5);
        foreach (RollKind kind in Enum.GetValues<RollKind>())
        {
            (int lowest, int highest) = Range(kind: kind, index: 3);
            rolls[kind].ShouldBe(expected: lowest + (int)(plain.Draw() % (highest - lowest + 1)));
        }

        foreach (string archetype in Packaged.Campaign.Zombies.Order)
        {
            foreach ((string quality, _, _) in _money)
            {
                ReplayRandom random = Stream(index: 3);
                _ = ZombieBelongings.Generate(definitions: Packaged, archetypeId: archetype, quality: quality,
                        random: random, zombieId: Zombie(number: 0));
                random.DrawPosition.ShouldBe(expected: 34);
            }
        }

        foreach (ImmutableArray<InventoryItem> lot in Lots())
        {
            FoundationSession session = Spawned(lot: lot);
            InventoryItem[] before = [.. session.Inventory.Items.OrderBy(keySelector: item => item.Id)];
            long next = session.Inventory.NextItemId;
            _ = Kill(session: session);
            string corpse = CampSeamTests.Root(session: session).Loot.Deaths[Zombie(number: 0)].CorpseId;
            Sorted(session: session).ShouldBe(expected: before.Select(selector: item => OnCorpse(item: item,
                    corpse: corpse)));
            session.Inventory.NextItemId.ShouldBe(expected: next);
            session.Inventory.LootOf(id: corpse).Select(selector: Describe).ShouldBe(
                    expected: lot.Select(selector: Describe));
        }
    }

    /// <summary>
    /// E035: the same fatal hit again, a restore before the death and a restore after it create no item, use no number
    /// and change no row.
    /// </summary>
    [Fact]
    public void Phase08_E035_RepeatedDeathOrRestore_CreatesNothing()
    {
        foreach (ImmutableArray<InventoryItem> lot in Lots())
        {
            FoundationSession session = Spawned(lot: lot);
            FoundationSession restored = CampSeamTests.Load(data: session.CaptureRunSnapshot());
            Same(first: restored, second: session);
            DamageHit hit = Kill(session: session);
            InventoryItem[] dead = Sorted(session: session);
            session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Replayed.ShouldBeTrue();
            RunPublication root = CampSeamTests.Root(session: session);
            LootFrame again = RunDeathAndLoot.ApplyDeaths(world: root.World, population: root.Population,
                    inventory: root.Inventory, state: root.Loot, hits: [hit]);
            again.Inventory.ShouldBeSameAs(expected: root.Inventory);
            again.Loot.ShouldBeSameAs(expected: root.Loot);
            Sorted(session: session).ShouldBe(expected: dead);
            _ = Kill(session: restored);
            Same(first: restored, second: session);
            Same(first: CampSeamTests.Load(data: session.CaptureRunSnapshot()), second: session);
        }
    }

    /// <summary>
    /// E036: two zombies that come at the same instant from two portals own different items. The death of one, the same
    /// death again, a restore and a looter leave every item once, with the same kind, quantity and condition.
    /// </summary>
    [Fact]
    public void Phase08_E036_JointSpawnsOwnDisjointItems()
    {
        RunPublication root = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: RegularWaveTests.Dusk - 1),
                now: RegularWaveTests.Dusk);
        ImmutableArray<InventoryItem> first = root.Inventory.CarriedBy(survivorId: "zombie-000001");
        ImmutableArray<InventoryItem> second = root.Inventory.CarriedBy(survivorId: "zombie-000002");
        (first.IsEmpty, second.IsEmpty).ShouldBe(expected: (false, false));
        first.Select(selector: item => item.Id).Intersect(second: second.Select(selector: item => item.Id))
                .ShouldBeEmpty();
        string[] before = Goods(inventory: root.Inventory);
        root.Inventory.Items.Select(selector: item => item.Id).ShouldBeUnique();
        decimal health = root.Population.Survivors.Single(predicate: row => row.Id is "zombie-000001").Health;
        var hit = new DamageHit(sourceId: "survivor-02", targetId: "zombie-000001", raw: health, damage: health,
                healthBefore: health, healthAfter: 0, at: root.ElapsedMilliseconds);
        RunPopulation people = root.Population;
        var wounded = new RunPopulation(survivors: [.. people.Survivors.Select(selector: row =>
                row.Id is "zombie-000001" ? row with { Health = 0 } : row)], leases: people.Leases,
                issuedBindings: people.IssuedBindings, lastControlGeneration: people.LastControlGeneration);
        LootFrame dead = RunDeathAndLoot.ApplyDeaths(world: root.World, population: wounded,
                inventory: root.Inventory, state: root.Loot, hits: [hit]);
        LootFrame again = RunDeathAndLoot.ApplyDeaths(world: dead.World, population: dead.Population,
                inventory: dead.Inventory, state: dead.Loot, hits: [hit]);
        again.Inventory.ShouldBeSameAs(expected: dead.Inventory);
        Goods(inventory: dead.Inventory).ShouldBe(expected: before);
        dead.Inventory.CarriedBy(survivorId: "zombie-000002").ShouldBe(expected: second);

        CampaignFrame frame = new CampaignFrame(moment: ReleaseQueueTests.MomentOf(root: root,
                now: root.ElapsedMilliseconds)).WithLoot(loot: again.Loot).WithCandidate(candidate: new CampBundle(
                        camp: root.Camp, population: again.Population, inventory: again.Inventory, world: again.World,
                        combat: root.Combat.WithHits(hits: [hit])));
        RunPublication restored = ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(
                root: ReleaseQueueTests.Publish(root: root, frame: frame, now: root.ElapsedMilliseconds)));
        Goods(inventory: restored.Inventory).ShouldBe(expected: before);
        string corpse = restored.Loot.Deaths["zombie-000001"].CorpseId;
        InventoryItem money = restored.Inventory.LootOf(id: corpse).Single(predicate: item =>
                item.DefinitionId is "IT-01");
        RunInventory looted = RunItemTransfer.Move(inventory: restored.Inventory,
                expected: restored.Inventory.PathTo(itemId: money.Id), destination: new Equipment(
                        survivorId: "survivor-02", slot: "left-hand")).ShouldNotBeNull();
        looted.CarriedBy(survivorId: "survivor-02").ShouldContain(elementPredicate: item => item.Id == money.Id);
        looted.LootOf(id: corpse).ShouldNotContain(elementPredicate: item => item.Id == money.Id);
        Goods(inventory: looted).ShouldBe(expected: before);
    }

    /// <summary>
    /// The first twelve zombies of a run with a fixed secret. The draws of a zombie have a fixed order, so a change
    /// of that order changes these rows, and an accepted run would get other zombies after a restore.
    /// </summary>
    [Fact]
    public void Spawn_AcceptedRun_LocksGoldenZombies()
    {
        RunPublication root = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: RegularWaveTests.Dusk - 1),
                now: RegularWaveTests.Dusk + 75_000);
        root.Campaign.Zombies.Select(selector: record => root.Population.Survivors.Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: record.Id)).Role + ": " + string.Join(separator: ' ',
                        values: root.Inventory.CarriedBy(survivorId: record.Id).OrderBy(keySelector: item => item.Id)
                                .Select(selector: item => item.DefinitionId))).ShouldBe(expected:
        [
            "runner: IT-12 IT-01 IT-04 IT-11",
            "shambler: IT-12 IT-01 IT-03 IT-11 IT-21 IT-02",
            "shambler: IT-12 IT-01 IT-22 IT-02 IT-10",
            "archer: IT-12 IT-01 IT-07 IT-02 IT-02 IT-11 IT-17 IT-21",
            "archer: IT-12 IT-01 IT-07 IT-02 IT-02 IT-11 IT-02",
            "shambler: IT-12 IT-01 IT-03 IT-17 IT-21",
            "shambler: IT-12 IT-01 IT-04 IT-11 IT-09",
            "runner: IT-12 IT-01 IT-03 IT-11 IT-22",
            "runner: IT-12 IT-01 IT-19 IT-11 IT-21",
            "shambler: IT-12 IT-01 IT-04 IT-11",
            "runner: IT-12 IT-01 IT-11 IT-23",
            "runner: IT-12 IT-01 IT-04 IT-16 IT-02",
        ]);
    }

    /// <summary>One key always gives the same belongings; another secret, wave or index gives another stream.</summary>
    [Fact]
    public void SpawnRandom_SameKey_GivesTheSameStream()
    {
        for (int index = 0; index < 20; index++)
        {
            Generate(archetype: "brute", quality: "Q4", index: index).ShouldBe(expected: Generate(archetype: "brute",
                    quality: "Q4", index: index));
        }

        (string secret, string wave, int index)[] keys =
        [
            ("1", "wave.regular.1.x", 12), ("1", "wave.regular.1.x1", 2), ("1", "wave.regular.1.x", 2),
            ("1", "wave.regular.1.y", 12), ("2", "wave.regular.1.x", 12), ("11", "wave.regular.1.x", 12),
            ("1w", "ave.regular.1.x", 12),
        ];
        long[] First((string secret, string wave, int index) key)
        {
            ReplayRandom random = SpawnRandom.For(secret: key.secret, contract: ReplayRandom.PinnedRuntimeContract,
                    waveId: key.wave, index: key.index);
            random.DrawPosition.ShouldBe(expected: 0);
            return [random.Draw(), random.Draw(), random.Draw()];
        }

        keys.Select(selector: key => string.Join(separator: ",", values: First(key: key))).Distinct(
                comparer: StringComparer.Ordinal).Count().ShouldBe(expected: keys.Length);
        foreach ((string secret, string wave, int index) key in keys)
        {
            First(key: key).ShouldBe(expected: First(key: key));
        }

        Should.Throw<ArgumentException>(actual: () => SpawnRandom.For(secret: "1", contract: "dotnet-9/other",
                waveId: Wave, index: 0));
        Should.Throw<ArgumentException>(actual: () => SpawnRandom.For(secret: string.Empty,
                contract: ReplayRandom.PinnedRuntimeContract, waveId: Wave, index: 0));
    }

    /// <summary>
    /// Once the campaign cut its secret down to 32 bits, so a guest could try all of them until the zombies fitted. Two
    /// secrets that gave one such number now give two different nights. A run that is restored in the middle of the
    /// night, also into a session with the other secret, gets the zombies of its own.
    /// </summary>
    [Fact]
    public void Night_OfTwoSecretsWithOneOldSeed_HasOtherZombies()
    {
        const string First = "run-549599";
        const string Second = "run-712382";
        OldSeed(secret: Second).ShouldBe(expected: OldSeed(secret: First));
        FoundationSession[] runs = [Dusk(secret: First), Dusk(secret: First), Dusk(secret: Second)];
        foreach (FoundationSession run in runs)
        {
            Pass(run: run, seconds: 15);
        }

        FoundationSession restored = Dusk(secret: Second);
        restored.TryRestoreRunSnapshot(data: runs[0].CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        int before = Zombies(run: restored).Length;
        foreach (FoundationSession run in runs.Append(element: restored))
        {
            Pass(run: run, seconds: 60);
        }

        string[] zombies = Zombies(run: runs[0]);
        zombies.Length.ShouldBeGreaterThan(expected: before);
        before.ShouldBeGreaterThan(expected: 0);
        Zombies(run: runs[1]).ShouldBe(expected: zombies);
        Zombies(run: runs[2]).Length.ShouldBe(expected: zombies.Length);
        Zombies(run: runs[2]).ShouldNotBe(expected: zombies);
        restored.CaptureRunSnapshot().ShouldBe(expected: runs[0].CaptureRunSnapshot());
    }

    /// <summary>
    /// The start of a stream has 32 bits, so somebody could find the one of a zombie. It says nothing about the others:
    /// in these two campaigns the first zombie of a wave has the same start, and every other start is different.
    /// </summary>
    [Fact]
    public void Stream_OfOneZombie_TellsNothingAboutTheOthers()
    {
        string[] secrets = [CampSeamTests.Root(session: Dusk(secret: "run-8717")).Campaign.Secret,
            CampSeamTests.Root(session: Dusk(secret: "run-39284")).Campaign.Secret];
        int[] Starts(string waveId, int index)
        {
            return [.. secrets.Select(selector: secret => SpawnRandom.For(secret: secret,
                    contract: ReplayRandom.PinnedRuntimeContract, waveId: waveId, index: index).Seed)];
        }

        Starts(waveId: "wave.regular.1.left.portal.1", index: 0).Distinct().ShouldHaveSingleItem();
        for (int index = 1; index < 40; index++)
        {
            Starts(waveId: "wave.regular.1.left.portal.1", index: index).ShouldBeUnique();
            Starts(waveId: FormattableString.Invariant(formattable: $"wave.regular.{index + 1}.left.portal.1"),
                    index: 0).ShouldBeUnique();
        }
    }

    /// <summary>A bounded draw gives every number below the limit and no other.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(100)]
    public void SpawnRandom_Below_CoversEveryValue(int limit)
    {
        ReplayRandom random = Stream(index: limit);
        Enumerable.Range(start: 0, count: limit * 20).Select(selector: _ => SpawnRandom.Below(random: random,
                limit: limit)).Distinct().Order().ShouldBe(expected: Enumerable.Range(start: 0, count: limit));
        Should.Throw<ArgumentOutOfRangeException>(actual: () => SpawnRandom.Below(random: random, limit: 0));
    }

    /// <summary>The wave and the secret of every zombie that a test makes.</summary>
    private const string Wave = "wave.regular.4.left.portal.1";
    private const string Secret = "8071";
    private const string LootPath = "content/config/zombie-loot.json";

    private static readonly ImmutableArray<(string quality, int lowest, int highest)> _money =
            [("Q0", 1, 3), ("Q1", 2, 5), ("Q2", 3, 7), ("Q3", 4, 9), ("Q4", 5, 12)];

    private static RunDefinitions Packaged => RunDefinitions.Default;

    private static string Zombie(int number)
    {
        return FormattableString.Invariant(formattable: $"zombie-{number:D6}");
    }

    /// <summary>Gives the number that a campaign once kept instead of its secret.</summary>
    private static uint OldSeed(string secret)
    {
        return ("campaign:" + secret).Aggregate(seed: 2166136261, func: (hash, unit) =>
                unchecked((hash ^ unit) * 16777619));
    }

    /// <summary>Starts an ordinary run with this secret, 1 s before its first night.</summary>
    private static FoundationSession Dusk(string secret)
    {
        var run = new FoundationSession(sessionId: "night", playerId: "host", actorId: "actor", secret: secret,
                world: RunWorld.Foundation, definitions: Packaged, authoredCamp: true);
        ZombieRetreatTests.SetClock(session: run, at: RegularWaveTests.Dusk - 1000);
        return run;
    }

    private static void Pass(FoundationSession run, int seconds)
    {
        for (int second = 0; second < seconds; second++)
        {
            run.Step(elapsedMilliseconds: 1000);
        }
    }

    /// <summary>Gives a row for each zombie of a run with its type and its items.</summary>
    private static string[] Zombies(FoundationSession run)
    {
        RunPublication root = CampSeamTests.Root(session: run);
        return [.. root.Campaign.Zombies.Select(selector: record => record.Id + " " + root.Population.Survivors.Single(
                predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: record.Id)).Role + ": " + string.Join(
                        separator: ' ', values: root.Inventory.CarriedBy(survivorId: record.Id).OrderBy(keySelector:
                                item => item.Id).Select(selector: item => item.DefinitionId)))];
    }

    private static ReplayRandom Stream(int index)
    {
        return SpawnRandom.For(secret: Secret, contract: ReplayRandom.PinnedRuntimeContract, waveId: Wave,
                index: index);
    }

    private static ImmutableArray<InventoryItem> Generate(string archetype, string quality, int index,
            string? zombieId = null)
    {
        return ZombieBelongings.Generate(definitions: Packaged, archetypeId: archetype, quality: quality,
                random: Stream(index: index), zombieId: zombieId ?? Zombie(number: 0));
    }

    private static LoadoutRolls Drawn(string quality, int index)
    {
        return LoadoutRolls.Draw(definitions: Packaged, quality: Packaged.Campaign.Loot.Qualities[quality],
                random: Stream(index: index));
    }

    private static RunPopulation People(int count)
    {
        var start = RunPopulation.Create(definitions: Packaged, sessionId: "loot", playerId: "host");
        return new RunPopulation(survivors: [.. start.Survivors, .. Enumerable.Range(start: 0, count: count)
                .Select(selector: index => new RunSurvivor(id: Zombie(number: index), positionSubunits: 0, facing: 1,
                        health: 1, stamina: 1, role: "hostile") { Hostile = true })], leases: start.Leases,
                issuedBindings: start.IssuedBindings, lastControlGeneration: start.LastControlGeneration);
    }

    private static RunInventory Start()
    {
        return RunInventory.Create(definitions: Packaged, population: People(count: 0));
    }

    private static RunInventory Insert(IReadOnlyList<ImmutableArray<InventoryItem>> lots, RunInventory? before = null,
            int? people = null)
    {
        return InventoryBatch.Insert(inventory: before ?? Start(), lots: lots, definitions: Packaged,
                population: People(count: people ?? lots.Count));
    }

    private static void Refused(IReadOnlyList<ImmutableArray<InventoryItem>> lots, RunInventory? before = null,
            int? people = null)
    {
        Should.Throw<InvalidDataException>(actual: () => Insert(lots: lots, before: before, people: people)).Message
                .ShouldBe(expected: "RUN_INVENTORY_BATCH");
    }

    private static InventoryItem Belt(long id, int zombie)
    {
        return new InventoryItem(id: id, definitionId: "IT-21", quantity: 1, condition: null, location: new Equipment(
                survivorId: Zombie(number: zombie), slot: "belt"), storageGrid: Packaged.Items["IT-21"].Storage);
    }

    private static InventoryItem Money(long id, long container)
    {
        return new InventoryItem(id: id, definitionId: "IT-01", quantity: 1, condition: null,
                location: Cell(container: container, x: 0), storageGrid: null);
    }

    private static ContainerCell Cell(long container, int x)
    {
        return new ContainerCell(containerId: container, x: x, y: 0, rotated: false,
                footprint: new GridSize(width: 1, height: 1));
    }

    private static InventoryItem? Worn(ImmutableArray<InventoryItem> lot, string slot)
    {
        return lot.SingleOrDefault(predicate: item => item.Location is Equipment place
                && StringComparer.Ordinal.Equals(x: place.Slot, y: slot));
    }

    private static (int lowest, int highest) Range(RollKind kind, int index)
    {
        return kind switch
        {
            RollKind.Money => (_money[index].lowest, _money[index].highest),
            RollKind.ArcherArrows => (24, 48),
            RollKind.BowArrows => (15, 30),
            RollKind.ExtraArrowsAmount => (8, 20),
            RollKind.FoodAmount => (1, 2),
            RollKind.FoodPick => (0, 2),
            RollKind.SecondWeaponPick => (0, ((int[])[40, 55, 65, 65, 65])[index] - 1),
            RollKind.SpareWeaponPick => (0, ((int[])[45, 60, 75, 80, 85])[index] - 1),
            RollKind.WeaponCondition or RollKind.BodyArmorCondition or RollKind.HelmetCondition
                    or RollKind.SecondWeaponCondition or RollKind.SpareWeaponCondition
                    or RollKind.SpareArmorCondition => (((int[])[60, 65, 70, 80, 90])[index], 100),
            _ => (0, 99),
        };
    }

    /// <summary>
    /// Every chance and share: its percent for Q0 to Q4, the item it gives, and the other rolls that it needs.
    /// </summary>
    private static (RollKind kind, int[] percents, string item, (RollKind, int)[] others)[] Chances()
    {
        int[] plated = [0, 10, 30, 60, 80];
        return
        [
            (RollKind.BodyArmor, [5, 15, 30, 45, 55], "IT-19", []),
            (RollKind.BodyArmorPlated, plated, "IT-20", [(RollKind.BodyArmor, 0)]),
            (RollKind.Helmet, [0, 5, 10, 20, 25], "IT-18", []),
            (RollKind.Torso, [70, 70, 70, 70, 70], "IT-11", []),
            (RollKind.TorsoCoat, [0, 10, 25, 40, 50], "IT-13", [(RollKind.Torso, 0)]),
            (RollKind.Boots, [30, 30, 30, 30, 30], "IT-17", []),
            (RollKind.Cap, [10, 10, 10, 10, 10], "IT-14", []),
            (RollKind.Gloves, [10, 10, 10, 10, 10], "IT-16", []),
            (RollKind.Face, [10, 10, 10, 10, 10], "IT-15", []),
            (RollKind.Belt, [15, 15, 15, 15, 15], "IT-21", []),
            (RollKind.Backpack, [10, 15, 20, 25, 30], "IT-23", []),
            (RollKind.BackpackField, [0, 0, 25, 50, 75], "IT-24", [(RollKind.Backpack, 0)]),
            (RollKind.Pouch, [10, 10, 10, 10, 10], "IT-22", []),
            (RollKind.SecondWeapon, [0, 0, 5, 10, 15], "IT-06", [(RollKind.Weapon, 55), (RollKind.SecondWeaponPick,
                    60)]),
            (RollKind.ExtraArrows, [35, 35, 35, 35, 35], "IT-02", [(RollKind.ExtraArrowsAmount, 1)]),
            (RollKind.Food, [25, 25, 25, 25, 25], "IT-08", []),
            (RollKind.SpareWeapon, [10, 10, 10, 10, 10], "IT-04", [(RollKind.Backpack, 0)]),
            (RollKind.SpareArmor, [5, 5, 5, 5, 5], "IT-19", [(RollKind.Backpack, 0)]),
            (RollKind.SpareArmorPlated, plated, "IT-20", [(RollKind.Backpack, 0), (RollKind.SpareArmor, 0)]),
        ];
    }

    /// <summary>Every optional item at once.</summary>
    private static (RollKind kind, int value)[] EveryHit()
    {
        return [.. Chances().Select(selector: chance => (chance.kind, 0)).Where(predicate: roll => roll.kind
                is not (RollKind.BodyArmorPlated or RollKind.TorsoCoat or RollKind.BackpackField
                        or RollKind.SpareArmorPlated))];
    }

    /// <summary>The rolls of a zombie with fists, whole items, the lowest amounts and no hit, with changes.</summary>
    private static LoadoutRolls Rolls(QualitySettings quality, params (RollKind kind, int value)[] changes)
    {
        int[] values = new int[Enum.GetValues<RollKind>().Length];
        foreach ((RollKind kind, _, _, _) in Chances())
        {
            values[(int)kind] = 99;
        }

        (RollKind kind, int value)[] standard =
        [
            (RollKind.Money, quality.Money.lowest), (RollKind.ArcherArrows, 24), (RollKind.BowArrows, 15),
            (RollKind.ExtraArrowsAmount, 8), (RollKind.FoodAmount, 1), (RollKind.WeaponCondition, 100),
            (RollKind.BodyArmorCondition, 100), (RollKind.HelmetCondition, 100), (RollKind.SecondWeaponCondition, 100),
            (RollKind.SpareWeaponCondition, 100), (RollKind.SpareArmorCondition, 100),
        ];
        foreach ((RollKind kind, int value) in standard.Concat(second: changes))
        {
            values[(int)kind] = value;
        }

        return new LoadoutRolls(values: [.. values]);
    }

    private static ImmutableArray<InventoryItem> Make(string quality, string archetype = "shambler",
            RunDefinitions? definitions = null, params (RollKind kind, int value)[] changes)
    {
        QualitySettings row = Packaged.Campaign.Loot.Qualities[quality];
        return ZombieBelongings.Build(definitions: definitions ?? Packaged, archetypeId: archetype, quality: row,
                rolls: Rolls(quality: row, changes: changes), zombieId: Zombie(number: 0));
    }

    private static int Count(ImmutableArray<InventoryItem> lot, string item)
    {
        return lot.Where(predicate: row => StringComparer.Ordinal.Equals(x: row.DefinitionId, y: item)).Sum(
                selector: row => row.Quantity);
    }

    private static string[] Places(ImmutableArray<InventoryItem> lot)
    {
        return [.. lot.Where(predicate: item => item.Location is ContainerCell).Select(selector: item =>
                item.DefinitionId + " in " + lot[(int)((ContainerCell)item.Location).ContainerId - 1].DefinitionId)];
    }

    /// <summary>Counts what each number from 0 to rolls - 1 gives.</summary>
    private static string[] Shares(int rolls, Func<int, InventoryItem?> pick)
    {
        return [.. Enumerable.Range(start: 0, count: rolls).Select(selector: roll => pick(arg: roll)?.DefinitionId
                ?? "fists").CountBy(keySelector: id => id, keyComparer: StringComparer.Ordinal).Select(
                        selector: row => row.Key + " " + row.Value).Order(comparer: StringComparer.Ordinal)];
    }

    private static string[] Rows(string[] ids, int[] weights)
    {
        return [.. ids.Zip(second: weights).Where(predicate: row => row.Second > 0).Select(selector: row => row.First
                + " " + row.Second).Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Describes a lot with the local ID of each container.</summary>
    private static string[] Describe(ImmutableArray<InventoryItem> lot)
    {
        return [.. lot.Select(selector: item => item.Location is ContainerCell cell ? FormattableString.Invariant(
                formattable: $"{item.DefinitionId}|{item.Quantity}|{item.Condition}|{cell.ContainerId}:{cell.X},")
                + FormattableString.Invariant(formattable: $"{cell.Y},{cell.Rotated}") : Describe(item: item))];
    }

    /// <summary>
    /// Zombies whose death changes no item: a rich archer, and the first runner and bow user of the best quality that
    /// wear no armor, because a hit wears armor down.
    /// </summary>
    private static ImmutableArray<InventoryItem>[] Lots()
    {
        ImmutableArray<InventoryItem>[] rolled = [.. Enumerable.Range(start: 0, count: 100).Select(selector: index =>
                Generate(archetype: "runner", quality: "Q4", index: index)).Where(predicate: lot =>
                        lot.All(predicate: item => item is not { Location: Equipment { Slot: "body-armor" } }
                                and not { Location: Equipment { Slot: "headwear" }, Condition: not null }))];
        ImmutableArray<InventoryItem> rich = Make(archetype: "archer", quality: "Q4", changes:
        [
            .. EveryHit().Where(predicate: roll => roll.kind is not (RollKind.BodyArmor or RollKind.Helmet)),
            (RollKind.ArcherArrows, 48), (RollKind.WeaponCondition, 91), (RollKind.SpareWeaponCondition, 93),
            (RollKind.SpareArmorCondition, 97),
        ]);
        rich.Count(predicate: item => item.Location is ContainerCell).ShouldBe(expected: 7);
        return [rich, rolled[0], rolled.First(predicate: lot => Worn(lot: lot, slot: "right-hand")?.DefinitionId
                is "IT-07")];
    }

    /// <summary>A run with one zombie beside the player: its row, its contact and its belongings.</summary>
    private static FoundationSession Spawned(ImmutableArray<InventoryItem> lot)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        RunPublication root = CampSeamTests.Root(session: session);
        var zombie = new RunSurvivor(id: Zombie(number: 0), positionSubunits: 0, facing: -1, health: 1,
                stamina: root.Definitions.MaximumStamina, role: "hostile")
        {
            Hostile = true,
            PositionSubunitsExact = -7500,
        };
        RunPopulation population = root.Population.Add(survivor: zombie);
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, world: root.World.WithHostiles(
                hostiles: root.World.Hostiles.Add(item: new WorldHostile(id: zombie.Id,
                        contact: root.World.ActorContact(survivor: zombie)))), population: population,
                inventory: InventoryBatch.Insert(inventory: root.Inventory, lots: [lot], definitions: root.Definitions,
                        population: population)).ShouldBeTrue();
        return session;
    }

    private static InventoryItem OnCorpse(InventoryItem item, string corpse)
    {
        bool worn = item.Location is Equipment place && StringComparer.Ordinal.Equals(x: place.SurvivorId,
                y: Zombie(number: 0));
        return worn ? item with
        {
            Location = new CorpseEquipment(corpseId: corpse, slot: ((Equipment)item.Location).Slot),
        } : item;
    }

    private static DamageHit Kill(FoundationSession session)
    {
        DamageHit hit = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Hits.Single();
        (hit.TargetId, hit.Lethal).ShouldBe(expected: (Zombie(number: 0), true));
        return hit;
    }

    /// <summary>Lists every item with its number, kind, quantity and condition, but not its place.</summary>
    private static string[] Goods(RunInventory inventory)
    {
        return [.. inventory.Items.OrderBy(keySelector: item => item.Id).Select(selector: item =>
                FormattableString.Invariant(
                        formattable: $"{item.Id}|{item.DefinitionId}|{item.Quantity}|{item.Condition}"))];
    }

    private static InventoryItem[] Sorted(FoundationSession session)
    {
        return [.. session.Inventory.Items.OrderBy(keySelector: item => item.Id)];
    }

    private static void Same(FoundationSession first, FoundationSession second)
    {
        Sorted(session: first).ShouldBe(expected: Sorted(session: second));
        first.Inventory.NextItemId.ShouldBe(expected: second.Inventory.NextItemId);
    }

    /// <summary>Describes an item without its own number and the number of its container.</summary>
    private static string Describe(InventoryItem item)
    {
        string place = item.Location switch
        {
            Equipment worn => worn.Slot,
            CorpseEquipment worn => worn.Slot,
            ContainerCell cell => FormattableString.Invariant(formattable: $"{cell.X},{cell.Y},{cell.Rotated}"),
            _ => "?",
        };
        return FormattableString.Invariant(
                formattable: $"{item.DefinitionId}|{item.Quantity}|{item.Condition}|{place}");
    }
}
