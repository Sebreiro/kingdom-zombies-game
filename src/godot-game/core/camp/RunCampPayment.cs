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
/// for every paid camp handler: recruit and job change, construction, upgrade, repair, rebuild, clearing and sending
/// a squad.
/// </summary>
internal static class RunCampPayment
{
    /// <summary>Sums the money items the survivor carries, the same items the HUD Money value reads.</summary>
    internal static long CarriedMoney(RunInventory inventory, RunDefinitions definitions, string survivorId)
    {
        long total = 0;
        foreach (InventoryItem item in Money(inventory: inventory, definitions: definitions,
                survivorId: survivorId))
        {
            total = checked(total + item.Quantity);
        }

        return total;
    }

    /// <summary>Reports whether the survivor's carried money covers a positive integer price.</summary>
    internal static CampActionStatus Funds(RunInventory inventory, RunDefinitions definitions, string survivorId,
            int price)
    {
        if (price < 1)
        {
            return CampActionStatus.InvalidAction;
        }

        return CarriedMoney(inventory: inventory, definitions: definitions, survivorId: survivorId) < price
                ? CampActionStatus.InsufficientMoney : CampActionStatus.Accepted;
    }

    /// <summary>Takes exactly the price from the survivor's carried money stacks in ascending ID order.</summary>
    internal static RunInventory? Spend(RunInventory inventory, RunDefinitions definitions, string survivorId,
            int price)
    {
        return Funds(inventory: inventory, definitions: definitions, survivorId: survivorId, price: price)
                != CampActionStatus.Accepted ? null : RunStash.TakeInIdOrder(inventory: inventory,
                        sources: Money(inventory: inventory, definitions: definitions, survivorId: survivorId),
                        quantity: price);
    }

    /// <summary>
    /// Charges the lease-resolved payer for an accepted preparation; anything else is never charged. A price of 0
    /// charges nothing: the accepted preparation comes back as it is, no money is taken and no Payment event is
    /// added. Only a free job has this price. A negative price is invalid.
    /// </summary>
    internal static PreparedCampAction Charge(RunPublication current, RunSurvivor payer,
            int price, PreparedCampAction prepared)
    {
        if (prepared.Status != CampActionStatus.Accepted || prepared.Candidate is not { } candidate)
        {
            return prepared;
        }

        if (price == 0)
        {
            return prepared;
        }

        RunInventory inventory = candidate.Inventory ?? current.Inventory;
        RunInventory? paid = Spend(inventory: inventory, definitions: current.Definitions, survivorId: payer.Id,
                price: price);
        if (paid is null)
        {
            CampActionStatus status = Funds(inventory: inventory, definitions: current.Definitions,
                    survivorId: payer.Id, price: price);
            return new PreparedCampAction(
                    status: status == CampActionStatus.Accepted ? CampActionStatus.Rejected : status,
                    candidate: null);
        }

        RunCamp camp = candidate.Camp.WithEvent(kind: CampEventKind.Payment, at: current.ElapsedMilliseconds,
                subject: payer.Id);
        return new PreparedCampAction(status: CampActionStatus.Accepted, candidate: new CampCandidate(camp: camp,
                population: candidate.Population, inventory: paid, world: candidate.World,
                campaign: candidate.Campaign));
    }

    private static IEnumerable<InventoryItem> Money(RunInventory inventory, RunDefinitions definitions,
            string survivorId)
    {
        string money = definitions.Camp.Jobs.MoneyItemId;
        return inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.DefinitionId, y: money));
    }
}
