using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Core;

/// <summary>Holds the recruitment, job change and food sale camp handlers.</summary>
internal static partial class RunCampActions
{
    /// <summary>Reports whether the survivor stands within the main building's stash range.</summary>
    internal static bool AtMainBuilding(FoundationSession.RunPublication root, RunPopulation.Survivor survivor)
    {
        return root.World.Reachable(actor: root.World.ActorContact(survivor: survivor), kind: RunWorld.Access.Stash,
                id: RunWorld.StashId);
    }

    /// <summary>Buys one basic recruit at the visible price with the buyer's carried money (R08, D-12).</summary>
    private static RunCamp.Prepared Recruit(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        RecruitData terms = Parse<RecruitData>(request: request);
        RunCamp.Status status = RecruitBlock(current: current, actor: actor, price: terms.Price);
        return status == RunCamp.Status.Accepted
                ? RunCampPayment.Charge(current: current, payer: actor,
                        price: current.Definitions.Camp.Jobs.Recruitment.Price,
                        prepared: RecruitCandidate(current: current))
                : new RunCamp.Prepared(status: status, candidate: null);
    }

    /// <summary>Checks reach, the visible price and both limits before any effect, so a block never charges.</summary>
    private static RunCamp.Status RecruitBlock(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            int price)
    {
        if (!AtMainBuilding(root: current, survivor: actor))
        {
            return RunCamp.Status.OutOfReach;
        }

        return price != current.Definitions.Camp.Jobs.Recruitment.Price
                ? RunCamp.Status.StaleQuote : Admission(root: current);
    }

    /// <summary>Applies the total cap first, because neither an upgrade nor a job change frees that place.</summary>
    private static RunCamp.Status Admission(FoundationSession.RunPublication root)
    {
        RunCampPeople.Limits counts = RunCampPeople.Counts(root: root);
        if (counts.Population >= counts.PopulationCap)
        {
            return RunCamp.Status.PopulationLimit;
        }

        return counts.Fireside >= counts.FiresideLimit ? RunCamp.Status.FiresideFull : RunCamp.Status.Accepted;
    }

    /// <summary>
    /// Builds the recruit with the next canonical ID at the main-building fire, admits it in ordinal ID order and
    /// mints only the configured outfit into its slots; the starting stash is never rebuilt (B-17).
    /// </summary>
    private static RunCamp.Prepared RecruitCandidate(FoundationSession.RunPublication current)
    {
        (string id, RunCampPeople.State people) = RunCampPeople.NextRecruit(state: current.Camp.People);
        RunDefinitions definitions = current.Definitions;
        RunPopulation? population = NewRecruit(current: current, id: id) is { } recruit
                ? current.Population.Admit(survivor: recruit) : null;
        RunInventory? inventory = population is null ? null : current.Inventory;
        foreach (string item in definitions.StartingOutfit)
        {
            inventory = inventory is null || population is null || definitions.Items[item].Slot is not { } slot ? null
                    : RunStash.EquipNew(inventory: inventory, definitions: definitions, population: population,
                            survivorId: id, slot: slot, definitionId: item);
        }

        if (inventory is null || population is null)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.Rejected, candidate: null);
        }

        RunCamp camp = current.Camp.WithPeople(people: people).WithEvent(kind: RunCamp.EventKind.Recruited,
                at: current.ElapsedMilliseconds, subject: id);
        return new RunCamp.Prepared(status: RunCamp.Status.Accepted,
                candidate: new RunCamp.Candidate(camp: camp, population: population, inventory: inventory));
    }

    /// <summary>Creates the unassigned recruit at full vitals on the main-building fire, the stash anchor.</summary>
    private static RunPopulation.Survivor? NewRecruit(FoundationSession.RunPublication current, string id)
    {
        RunWorld.Anchor? stash = current.World.Anchors.Where(predicate: anchor =>
                anchor.Kind == RunWorld.Access.Stash && StringComparer.Ordinal.Equals(x: anchor.Id,
                        y: RunWorld.StashId)).Select(selector: anchor => (RunWorld.Anchor?)anchor).FirstOrDefault();
        RunDefinitions definitions = current.Definitions;
        return stash is not { } fire ? null : new RunPopulation.Survivor(id: id,
                positionSubunits: checked(fire.Contact.X - current.World.Origin.X), facing: 1,
                health: definitions.MaximumHealth, stamina: definitions.MaximumStamina, role: definitions.InitialRole);
    }

    /// <summary>Changes one survivor's job; the recruitment plan implements it.</summary>
    private static RunCamp.Prepared ChangeRole(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>Sells direct stash food at the seller's quantity and unit price; proceeds go to the stash.</summary>
    private static RunCamp.Prepared Sell(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        SellData terms = Parse<SellData>(request: request);
        RunCamp.Status status = SaleTerms(current: current, actor: actor, terms: terms);
        return status == RunCamp.Status.Accepted
                ? SaleCandidate(current: current, actor: actor, food: terms.Food, quantity: (int)terms.Quantity,
                        unitPrice: terms.UnitPrice)
                : new RunCamp.Prepared(status: status, candidate: null);
    }

    /// <summary>Checks submitted terms against current reach, configured price and stash stock (D-14).</summary>
    private static RunCamp.Status SaleTerms(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            SellData terms)
    {
        if (!RunCamp.ValidId(id: terms.Food))
        {
            return RunCamp.Status.InvalidAction;
        }

        if (!AtMainBuilding(root: current, survivor: actor))
        {
            return RunCamp.Status.OutOfReach;
        }

        if (!current.Definitions.Camp.Food.SalePrices.TryGetValue(key: terms.Food, value: out int price))
        {
            return RunCamp.Status.NotEligible;
        }

        if (terms.Quantity < 1 || terms.Quantity != decimal.Truncate(d: terms.Quantity)
                || terms.Quantity > int.MaxValue)
        {
            return RunCamp.Status.InvalidQuantity;
        }

        return terms.UnitPrice != price
                || RunStash.StashQuantity(inventory: current.Inventory, definitionId: terms.Food) < terms.Quantity
                ? RunCamp.Status.StaleQuote : RunCamp.Status.Accepted;
    }

    /// <summary>Removes the sold food and mints the exact proceeds into the stash inside one candidate.</summary>
    private static RunCamp.Prepared SaleCandidate(FoundationSession.RunPublication current,
            RunPopulation.Survivor actor, string food, int quantity, int unitPrice)
    {
        int proceeds = checked(quantity * unitPrice);
        RunInventory? removed = RunStash.RemoveFromStash(inventory: current.Inventory, definitionId: food,
                quantity: quantity);
        RunInventory? minted = removed is null ? null : RunStash.DepositNew(inventory: removed,
                definitions: current.Definitions, definitionId: current.Definitions.Camp.Jobs.MoneyItemId,
                quantity: proceeds);
        if (minted is null)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.Rejected, candidate: null);
        }

        RunCamp camp = current.Camp.WithEvent(kind: RunCamp.EventKind.SaleProceeds, at: current.ElapsedMilliseconds,
                subject: actor.Id);
        return new RunCamp.Prepared(status: RunCamp.Status.Accepted,
                candidate: new RunCamp.Candidate(camp: camp, inventory: minted));
    }

    private static ImmutableArray<Eligibility> EconomyEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        return
        [
            Unavailable(kind: "camp-recruit"), Unavailable(kind: "camp-role"),
            .. SaleEligibility(root: root, actor: actor),
        ];
    }

    /// <summary>Lists one camp-sell row per sale food in ordinal order; reach is checked before stock.</summary>
    private static ImmutableArray<Eligibility> SaleEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        bool near = AtMainBuilding(root: root, survivor: actor);
        return
        [
            .. root.Definitions.Camp.Food.SalePrices
                    .OrderBy(keySelector: pair => pair.Key, comparer: StringComparer.Ordinal)
                    .Select(selector: pair => new Eligibility(kind: "camp-sell", targetId: pair.Key,
                            price: pair.Value, status: SaleStatus(root: root, near: near, food: pair.Key))),
        ];
    }

    private static RunCamp.Status SaleStatus(FoundationSession.RunPublication root, bool near, string food)
    {
        if (!near)
        {
            return RunCamp.Status.OutOfReach;
        }

        return RunStash.StashQuantity(inventory: root.Inventory, definitionId: food) < 1
                ? RunCamp.Status.NotEligible : RunCamp.Status.Accepted;
    }

    /// <summary>The exact camp-recruit request: the recruit price the buyer saw.</summary>
    private sealed class RecruitData
    {
        public required int Price { get; init; }
    }

    /// <summary>The exact camp-sell request: food ID, whole quantity and the unit price the seller saw.</summary>
    private sealed class SellData
    {
        public required string Food { get; init; }
        public required decimal Quantity { get; init; }
        public required int UnitPrice { get; init; }
    }
}
