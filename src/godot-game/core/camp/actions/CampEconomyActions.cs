using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Camp.Actions.RunCampActions;

namespace KingdomZombies.Core.Camp.Actions;

/// <summary>Holds the recruitment, job change and food sale camp handlers.</summary>
internal static class CampEconomyActions
{
    /// <summary>
    /// Reports whether the survivor stands within the main building's stash range: the one main-building reach rule
    /// of purchases, the People row and the camp scope header, which is the duties' stash reach
    /// (<see cref="RunCampSupplies.AtStash"/>; 07-29 2R1-IN-02).
    /// </summary>
    internal static bool AtMainBuilding(FoundationSession.RunPublication root, RunPopulation.Survivor survivor)
    {
        return RunCampSupplies.AtStash(world: root.World, survivor: survivor);
    }

    /// <summary>Encodes one survivor and role pair as the camp-role eligibility target.</summary>
    internal static string RoleTarget(string survivorId, string roleId)
    {
        return survivorId + "/" + roleId;
    }

    /// <summary>Buys one basic recruit at the visible price with the buyer's carried money (R08, D-12).</summary>
    internal static PreparedCampAction Recruit(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        RecruitData terms = Parse<RecruitData>(request: request);
        CampActionStatus status = RecruitBlock(current: current, actor: actor, price: terms.Price);
        return status == CampActionStatus.Accepted
                ? RunCampPayment.Charge(current: current, payer: actor,
                        price: current.Definitions.Camp.Jobs.Recruitment.Price,
                        prepared: RecruitCandidate(current: current))
                : new PreparedCampAction(status: status, candidate: null);
    }

    /// <summary>
    /// Changes the job of a survivor who stands at the main building with the actor, charging the destination
    /// role's price once; the current job is free and has no effect (AC-14, D-08, D-12). The accepted change also
    /// marks the survivor's job change in the same commit, so that Roles deposits its cargo and obsolete role gear
    /// before any new duty (AC-15).
    /// </summary>
    internal static PreparedCampAction ChangeRole(FoundationSession.RunPublication current,
            RunPopulation.Survivor actor, JsonElement request)
    {
        RoleData terms = Parse<RoleData>(request: request);
        if (!RunCamp.ValidId(id: terms.Survivor) || !RunCamp.ValidId(id: terms.Role))
        {
            return new PreparedCampAction(status: CampActionStatus.InvalidAction, candidate: null);
        }

        CampActionStatus status = RoleTerms(current: current, actor: actor, terms: terms);
        if (status != CampActionStatus.Accepted || !current.Definitions.Camp.Jobs.TryGetRole(id: terms.Role,
                role: out JobRole? role))
        {
            return new PreparedCampAction(status: status, candidate: null);
        }

        RunPopulation.Survivor target = current.Population.Survivors.First(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: terms.Survivor));
        CampPeopleState people = RunCampPeople.WithJobChange(state: current.Camp.People, survivorId: target.Id);
        RunCamp camp = current.Camp.WithPeople(people: people).WithEvent(kind: CampEventKind.JobAssigned,
                at: current.ElapsedMilliseconds, subject: target.Id);
        RunPopulation population = current.Population.Replace(previous: target, current: target with
        {
            Role = role.Id,
        });
        return RunCampPayment.Charge(current: current, payer: actor, price: role.Price,
                prepared: new PreparedCampAction(status: CampActionStatus.Accepted,
                        candidate: new CampCandidate(camp: camp, population: population)));
    }

    /// <summary>Sells direct stash food at the seller's quantity and unit price; proceeds go to the stash.</summary>
    internal static PreparedCampAction Sell(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        SellData terms = Parse<SellData>(request: request);
        CampActionStatus status = SaleTerms(current: current, actor: actor, terms: terms);
        return status == CampActionStatus.Accepted
                ? SaleCandidate(current: current, actor: actor, food: terms.Food, quantity: (int)terms.Quantity,
                        unitPrice: terms.UnitPrice)
                : new PreparedCampAction(status: status, candidate: null);
    }

    internal static ImmutableArray<CampActionEligibility> EconomyEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        return
        [
            RecruitEligibility(root: root, actor: actor), .. RoleEligibility(root: root, actor: actor),
            .. SaleEligibility(root: root, actor: actor),
        ];
    }

    /// <summary>Checks reach, the visible price and both limits before any effect, so a block never charges.</summary>
    private static CampActionStatus RecruitBlock(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            int price)
    {
        if (!AtMainBuilding(root: current, survivor: actor))
        {
            return CampActionStatus.OutOfReach;
        }

        return price != current.Definitions.Camp.Jobs.Recruitment.Price
                ? CampActionStatus.StaleQuote : Admission(root: current);
    }

    /// <summary>Applies the total cap first, because neither an upgrade nor a job change frees that place.</summary>
    private static CampActionStatus Admission(FoundationSession.RunPublication root)
    {
        CampPeopleLimits counts = RunCampPeople.Counts(root: root);
        if (counts.Population >= counts.PopulationCap)
        {
            return CampActionStatus.PopulationLimit;
        }

        return counts.Fireside >= counts.FiresideLimit ? CampActionStatus.FiresideFull : CampActionStatus.Accepted;
    }

    /// <summary>
    /// Builds the recruit with the next canonical ID at the main-building fire, admits it in ordinal ID order and
    /// mints only the configured outfit into its slots; the starting stash is never rebuilt (B-17).
    /// </summary>
    private static PreparedCampAction RecruitCandidate(FoundationSession.RunPublication current)
    {
        (string id, CampPeopleState people) = RunCampPeople.NextRecruit(state: current.Camp.People);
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
            return new PreparedCampAction(status: CampActionStatus.Rejected, candidate: null);
        }

        RunCamp camp = current.Camp.WithPeople(people: people).WithEvent(kind: CampEventKind.Recruited,
                at: current.ElapsedMilliseconds, subject: id);
        return new PreparedCampAction(status: CampActionStatus.Accepted,
                candidate: new CampCandidate(camp: camp, population: population, inventory: inventory));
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

    /// <summary>Checks the job change in the handler's fixed order; the price is checked before the fireside.</summary>
    private static CampActionStatus RoleTerms(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            RoleData terms)
    {
        if (!AtMainBuilding(root: current, survivor: actor))
        {
            return CampActionStatus.OutOfReach;
        }

        if (!current.Definitions.Camp.Jobs.TryGetRole(id: terms.Role, role: out JobRole? role))
        {
            return CampActionStatus.NotEligible;
        }

        RunPopulation.Survivor? target = current.Population.Survivors.FirstOrDefault(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: terms.Survivor));
        if (target is null || target.Health <= 0)
        {
            return CampActionStatus.SurvivorGone;
        }

        CampActionStatus status = target.Hostile ? CampActionStatus.NotEligible
                : TargetStatus(root: current, target: target, role: role);
        if (status != CampActionStatus.Accepted)
        {
            return status;
        }

        return terms.Price != role.Price ? CampActionStatus.StaleQuote : Unassignment(definitions: current.Definitions,
                role: role, counts: RunCampPeople.Counts(root: current));
    }

    /// <summary>Reports Controlled, NotAtMainBuilding or the free current job for one ordinary target.</summary>
    private static CampActionStatus TargetStatus(FoundationSession.RunPublication root, RunPopulation.Survivor target,
            JobRole role)
    {
        if (root.Population.Leased(survivorId: target.Id))
        {
            return CampActionStatus.Controlled;
        }

        if (!AtMainBuilding(root: root, survivor: target))
        {
            return CampActionStatus.NotAtMainBuilding;
        }

        return StringComparer.Ordinal.Equals(x: target.Role, y: role.Id)
                ? CampActionStatus.NotEligible : CampActionStatus.Accepted;
    }

    /// <summary>A voluntary unassignment needs a free fireside place; any other job change is allowed.</summary>
    private static CampActionStatus Unassignment(RunDefinitions definitions, JobRole role,
            CampPeopleLimits counts)
    {
        if (!StringComparer.Ordinal.Equals(x: role.Id, y: definitions.InitialRole))
        {
            return CampActionStatus.Accepted;
        }

        return counts.Fireside >= counts.FiresideLimit ? CampActionStatus.FiresideFull : CampActionStatus.Accepted;
    }

    /// <summary>Checks submitted terms against current reach, configured price and stash stock (D-14).</summary>
    private static CampActionStatus SaleTerms(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            SellData terms)
    {
        if (!RunCamp.ValidId(id: terms.Food))
        {
            return CampActionStatus.InvalidAction;
        }

        if (!AtMainBuilding(root: current, survivor: actor))
        {
            return CampActionStatus.OutOfReach;
        }

        if (!current.Definitions.Camp.Food.SalePrices.TryGetValue(key: terms.Food, value: out int price))
        {
            return CampActionStatus.NotEligible;
        }

        if (terms.Quantity < 1 || terms.Quantity != decimal.Truncate(d: terms.Quantity)
                || terms.Quantity > int.MaxValue)
        {
            return CampActionStatus.InvalidQuantity;
        }

        return terms.UnitPrice != price
                || RunStash.StashQuantity(inventory: current.Inventory, definitionId: terms.Food) < terms.Quantity
                ? CampActionStatus.StaleQuote : CampActionStatus.Accepted;
    }

    /// <summary>Removes the sold food and mints the exact proceeds into the stash inside one candidate.</summary>
    private static PreparedCampAction SaleCandidate(FoundationSession.RunPublication current,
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
            return new PreparedCampAction(status: CampActionStatus.Rejected, candidate: null);
        }

        RunCamp camp = current.Camp.WithEvent(kind: CampEventKind.SaleProceeds, at: current.ElapsedMilliseconds,
                subject: actor.Id);
        return new PreparedCampAction(status: CampActionStatus.Accepted,
                candidate: new CampCandidate(camp: camp, inventory: minted));
    }

    /// <summary>
    /// Reports the recruit purchase in the handler's order: reach, population cap, fireside limit, then the actor's
    /// carried money; it is the fixed People header's blocking reason (D-09).
    /// </summary>
    private static CampActionEligibility RecruitEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        int price = root.Definitions.Camp.Jobs.Recruitment.Price;
        CampActionStatus status = AtMainBuilding(root: root, survivor: actor) ? Admission(root: root)
                : CampActionStatus.OutOfReach;
        if (status == CampActionStatus.Accepted)
        {
            status = RunCampPayment.Funds(inventory: root.Inventory, definitions: root.Definitions,
                    survivorId: actor.Id, price: price);
        }

        return new CampActionEligibility(kind: "camp-recruit", targetId: null, price: price, status: status);
    }

    /// <summary>
    /// Lists one camp-role row per ordinary survivor and configured role, in survivor ID then authored role order,
    /// with the destination price (0 for the current role) and the status the handler returns (D-08).
    /// </summary>
    private static ImmutableArray<CampActionEligibility> RoleEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        bool near = AtMainBuilding(root: root, survivor: actor);
        long money = RunCampPayment.CarriedMoney(inventory: root.Inventory, definitions: root.Definitions,
                survivorId: actor.Id);
        CampPeopleLimits counts = RunCampPeople.Counts(root: root);
        return
        [
            .. root.Population.Ordinary().SelectMany(selector: survivor => root.Definitions.Camp.Jobs.Roles
                    .Select(selector: role => RoleRow(root: root, target: survivor, role: role,
                            terms: (near, money, counts)))),
        ];
    }

    private static CampActionEligibility RoleRow(FoundationSession.RunPublication root, RunPopulation.Survivor target,
            JobRole role, (bool near, long money, CampPeopleLimits counts) terms)
    {
        int price = StringComparer.Ordinal.Equals(x: target.Role, y: role.Id) ? 0 : role.Price;
        CampActionStatus status = terms.near ? TargetStatus(root: root, target: target, role: role)
                : CampActionStatus.OutOfReach;
        if (status == CampActionStatus.Accepted)
        {
            status = Unassignment(definitions: root.Definitions, role: role, counts: terms.counts);
        }

        if (status == CampActionStatus.Accepted && terms.money < price)
        {
            status = CampActionStatus.InsufficientMoney;
        }

        return new CampActionEligibility(kind: "camp-role",
                targetId: RoleTarget(survivorId: target.Id, roleId: role.Id), price: price, status: status);
    }

    /// <summary>Lists one camp-sell row per sale food in ordinal order; reach is checked before stock.</summary>
    private static ImmutableArray<CampActionEligibility> SaleEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        bool near = AtMainBuilding(root: root, survivor: actor);
        return
        [
            .. root.Definitions.Camp.Food.SalePrices
                    .OrderBy(keySelector: pair => pair.Key, comparer: StringComparer.Ordinal)
                    .Select(selector: pair => new CampActionEligibility(kind: "camp-sell", targetId: pair.Key,
                            price: pair.Value, status: SaleStatus(root: root, near: near, food: pair.Key))),
        ];
    }

    private static CampActionStatus SaleStatus(FoundationSession.RunPublication root, bool near, string food)
    {
        if (!near)
        {
            return CampActionStatus.OutOfReach;
        }

        return RunStash.StashQuantity(inventory: root.Inventory, definitionId: food) < 1
                ? CampActionStatus.NotEligible : CampActionStatus.Accepted;
    }

    /// <summary>The exact camp-recruit request: the recruit price the buyer saw.</summary>
    private sealed class RecruitData
    {
        public required int Price { get; init; }
    }

    /// <summary>The exact camp-role request: target survivor, destination role and the price the actor saw.</summary>
    private sealed class RoleData
    {
        public required string Survivor { get; init; }
        public required string Role { get; init; }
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
