using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core;
using KingdomZombies.Core.Campaign.Loadout;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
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
                    SpawnRandom.For(seed: wave, contract: ReplayRandom.PinnedRuntimeContract, waveId: Wave,
                            index: index))];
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

    /// <summary>The wave and seed of every zombie that a test makes.</summary>
    private const string Wave = "wave.regular.4.left.portal.1";
    private const int Seed = 8071;

    private static readonly ImmutableArray<(string quality, int lowest, int highest)> _money =
            [("Q0", 1, 3), ("Q1", 2, 5), ("Q2", 3, 7), ("Q3", 4, 9), ("Q4", 5, 12)];

    private static RunDefinitions Packaged => RunDefinitions.Default;

    private static string Zombie(int number)
    {
        return FormattableString.Invariant(formattable: $"zombie-{number:D6}");
    }

    private static ReplayRandom Stream(int index)
    {
        return SpawnRandom.For(seed: Seed, contract: ReplayRandom.PinnedRuntimeContract, waveId: Wave, index: index);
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
