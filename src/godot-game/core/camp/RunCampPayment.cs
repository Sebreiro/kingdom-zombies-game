using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Spends exact integer prices from the acting survivor's carried physical money. It is the single payment entry
/// for every paid camp handler: recruit and job change, construction, upgrade, repair, rebuild and clearing.
/// </summary>
internal static class RunCampPayment
{
    /// <summary>Sums the money items the survivor carries, the same items the HUD Money value reads.</summary>
    internal static long CarriedMoney(RunInventory inventory, RunDefinitions definitions, string survivorId)
    {
        long total = 0;
        foreach (RunInventory.Item item in Money(inventory: inventory, definitions: definitions,
                survivorId: survivorId))
        {
            total = checked(total + item.Quantity);
        }

        return total;
    }

    /// <summary>Reports whether the survivor's carried money covers a positive integer price.</summary>
    internal static RunCamp.Status Funds(RunInventory inventory, RunDefinitions definitions, string survivorId,
            int price)
    {
        if (price < 1)
        {
            return RunCamp.Status.InvalidAction;
        }

        return CarriedMoney(inventory: inventory, definitions: definitions, survivorId: survivorId) < price
                ? RunCamp.Status.InsufficientMoney : RunCamp.Status.Accepted;
    }

    /// <summary>Takes exactly the price from the survivor's carried money stacks in ascending ID order.</summary>
    internal static RunInventory? Spend(RunInventory inventory, RunDefinitions definitions, string survivorId,
            int price)
    {
        return Funds(inventory: inventory, definitions: definitions, survivorId: survivorId, price: price)
                != RunCamp.Status.Accepted ? null : RunStash.TakeInIdOrder(inventory: inventory,
                        sources: Money(inventory: inventory, definitions: definitions, survivorId: survivorId),
                        quantity: price);
    }

    /// <summary>Charges the lease-resolved payer for an accepted preparation; anything else is never charged.</summary>
    internal static RunCamp.Prepared Charge(FoundationSession.RunPublication current, RunPopulation.Survivor payer,
            int price, RunCamp.Prepared prepared)
    {
        if (prepared.Status != RunCamp.Status.Accepted || prepared.Candidate is not { } candidate)
        {
            return prepared;
        }

        RunInventory inventory = candidate.Inventory ?? current.Inventory;
        RunInventory? paid = Spend(inventory: inventory, definitions: current.Definitions, survivorId: payer.Id,
                price: price);
        if (paid is null)
        {
            RunCamp.Status status = Funds(inventory: inventory, definitions: current.Definitions,
                    survivorId: payer.Id, price: price);
            return new RunCamp.Prepared(status: status == RunCamp.Status.Accepted ? RunCamp.Status.Rejected : status,
                    candidate: null);
        }

        RunCamp camp = candidate.Camp.WithEvent(kind: RunCamp.EventKind.Payment, at: current.ElapsedMilliseconds,
                subject: payer.Id);
        return new RunCamp.Prepared(status: RunCamp.Status.Accepted, candidate: new RunCamp.Candidate(camp: camp,
                population: candidate.Population, inventory: paid, world: candidate.World));
    }

    private static IEnumerable<RunInventory.Item> Money(RunInventory inventory, RunDefinitions definitions,
            string survivorId)
    {
        string money = definitions.Camp.Jobs.MoneyItemId;
        return inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.DefinitionId, y: money));
    }
}
