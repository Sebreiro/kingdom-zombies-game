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
    internal static bool AtMainBuilding(RunPublication root, RunSurvivor survivor)
    {
        return RunCampSupplies.AtStash(world: root.World, survivor: survivor);
    }

    /// <summary>Encodes one survivor and role pair as the camp-role eligibility target.</summary>
    internal static string RoleTarget(string survivorId, string roleId)
    {
        return survivorId + "/" + roleId;
    }

    /// <summary>Buys one basic recruit at the visible price with the buyer's carried money (R08, D-12).</summary>
    internal static PreparedCampAction Recruit(RunPublication current, RunSurvivor actor,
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
    /// Changes the job of a survivor wherever that survivor is (specification 17.9, Job change anywhere); only the
    /// actor must stand at the main building. The price of the new job is charged once; the current job is free
    /// and has no effect (AC-14, D-08, D-12). The accepted change marks the survivor's job change and ends the
    /// running work of the old job through CampWorkStop in the same commit, so that Roles brings its cargo and
    /// obsolete role gear to the stash before any new duty (AC-15). A refused or unpaid change changes nothing.
    /// </summary>
    internal static PreparedCampAction ChangeRole(RunPublication current,
            RunSurvivor actor, JsonElement request)
    {
        RoleData terms = Parse<RoleData>(request: request);
        if (!RunCamp.ValidId(id: terms.Survivor) || !RunCamp.ValidId(id: terms.From)
                || !RunCamp.ValidId(id: terms.Role))
        {
            return new PreparedCampAction(status: CampActionStatus.InvalidAction, candidate: null);
        }

        CampActionStatus status = RoleTerms(current: current, actor: actor, terms: terms);
        if (status != CampActionStatus.Accepted || !current.Definitions.Camp.Jobs.TryGetRole(id: terms.Role,
                role: out JobRole? role))
        {
            return new PreparedCampAction(status: status, candidate: null);
        }

        RunSurvivor target = current.Population.Survivors.First(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: terms.Survivor));
        CampPeopleState people = CampWorkStop.End(
                state: RunCampPeople.WithJobChange(state: current.Camp.People, survivorId: target.Id),
                survivorId: target.Id,
                civilian: RunCampSafety.IsCivilian(definitions: current.Definitions, role: role.Id));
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
    internal static PreparedCampAction Sell(RunPublication current, RunSurvivor actor,
            JsonElement request)
    {
        SellData terms = Parse<SellData>(request: request);
        CampActionStatus status = SaleTerms(current: current, actor: actor, terms: terms);
        return status == CampActionStatus.Accepted
                ? SaleCandidate(current: current, actor: actor, food: terms.Food, quantity: (int)terms.Quantity,
                        unitPrice: terms.UnitPrice)
                : new PreparedCampAction(status: status, candidate: null);
    }

    internal static ImmutableArray<CampActionEligibility> EconomyEligibility(RunPublication root,
            RunSurvivor actor)
    {
        return
        [
            RecruitEligibility(root: root, actor: actor), .. RoleEligibility(root: root, actor: actor),
            .. SaleEligibility(root: root, actor: actor),
        ];
    }

    /// <summary>
    /// Checks reach, the visible price and the limit by places before any effect, so a block never charges.
    /// </summary>
    private static CampActionStatus RecruitBlock(RunPublication current, RunSurvivor actor,
            int price)
    {
        if (!AtMainBuilding(root: current, survivor: actor))
        {
            return CampActionStatus.OutOfReach;
        }

        return price != current.Definitions.Camp.Jobs.Recruitment.Price
                ? CampActionStatus.StaleQuote : Admission(root: current);
    }

    /// <summary>
    /// Refuses a recruit when the people have reached the limit by places (specification 17.9). Nobody is removed
    /// when the people are above the limit.
    /// </summary>
    private static CampActionStatus Admission(RunPublication root)
    {
        CampPeopleLimits counts = RunCampPeople.Counts(root: root);
        return counts.Population >= counts.PopulationCap
                ? CampActionStatus.PopulationLimit : CampActionStatus.Accepted;
    }

    /// <summary>
    /// Builds the recruit with the next canonical ID at the main-building fire, admits it in ordinal ID order and
    /// mints only the configured outfit into its slots; the starting stash is never rebuilt (B-17).
    /// </summary>
    private static PreparedCampAction RecruitCandidate(RunPublication current)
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
    private static RunSurvivor? NewRecruit(RunPublication current, string id)
    {
        WorldAnchor? stash = current.World.Anchors.Where(predicate: anchor =>
                anchor.Kind == WorldAccess.Stash && StringComparer.Ordinal.Equals(x: anchor.Id,
                        y: RunWorld.StashId)).Select(selector: anchor => (WorldAnchor?)anchor).FirstOrDefault();
        RunDefinitions definitions = current.Definitions;
        return stash is not { } fire ? null : new RunSurvivor(id: id,
                positionSubunits: checked(fire.Contact.X - current.World.Origin.X), facing: 1,
                health: definitions.MaximumHealth, stamina: definitions.MaximumStamina, role: definitions.InitialRole);
    }

    /// <summary>Checks the job change in the handler's fixed order. The price is the last check.</summary>
    private static CampActionStatus RoleTerms(RunPublication current, RunSurvivor actor,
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

        RunSurvivor? target = current.Population.Survivors.FirstOrDefault(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: terms.Survivor));
        if (target is null || target.Health <= 0)
        {
            return CampActionStatus.SurvivorGone;
        }

        CampActionStatus status = target.Hostile ? CampActionStatus.NotEligible
                : TargetStatus(root: current, target: target, from: terms.From, role: role);
        if (status != CampActionStatus.Accepted)
        {
            return status;
        }

        return terms.Price != role.Price ? CampActionStatus.StaleQuote : CampActionStatus.Accepted;
    }

    /// <summary>
    /// Reports Controlled, a job that changed since the actor saw it, the free current job or a full job for one
    /// ordinary target, in this order. The place of the target does not matter (specification 17.9, Job change
    /// anywhere). A job that belongs to a building is full by <see cref="CampJobLimits.Vacancy"/>.
    /// </summary>
    /// <param name="root">The run of now.</param>
    /// <param name="target">The living, ordinary survivor whose job would change.</param>
    /// <param name="from">The job the actor saw the survivor in. Another job by now refuses the change, so an old
    /// picture of the camp never pays twice for one survivor.</param>
    /// <param name="role">The new job.</param>
    private static CampActionStatus TargetStatus(RunPublication root, RunSurvivor target, string from,
            JobRole role)
    {
        if (root.Population.Leased(survivorId: target.Id))
        {
            return CampActionStatus.Controlled;
        }

        if (!StringComparer.Ordinal.Equals(x: target.Role, y: from))
        {
            return CampActionStatus.JobChanged;
        }

        return StringComparer.Ordinal.Equals(x: target.Role, y: role.Id)
                ? CampActionStatus.NotEligible : CampJobLimits.Vacancy(root: root, role: role);
    }

    /// <summary>Checks submitted terms against current reach, configured price and stash stock (D-14).</summary>
    private static CampActionStatus SaleTerms(RunPublication current, RunSurvivor actor,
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
    private static PreparedCampAction SaleCandidate(RunPublication current,
            RunSurvivor actor, string food, int quantity, int unitPrice)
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
    /// Reports the recruit purchase in the handler's order: reach, the limit by places, then the actor's carried
    /// money; it is the fixed People header's blocking reason (D-09).
    /// </summary>
    private static CampActionEligibility RecruitEligibility(RunPublication root,
            RunSurvivor actor)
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
    /// with the price of the role and the status the handler returns (D-08). The row of the survivor's current
    /// role carries the price of that role too, so a client knows the price of a job that every survivor holds.
    /// Nothing is charged for it: the handler never accepts a change to the current role.
    /// </summary>
    private static ImmutableArray<CampActionEligibility> RoleEligibility(RunPublication root,
            RunSurvivor actor)
    {
        bool near = AtMainBuilding(root: root, survivor: actor);
        long money = RunCampPayment.CarriedMoney(inventory: root.Inventory, definitions: root.Definitions,
                survivorId: actor.Id);
        return
        [
            .. root.Population.Ordinary().SelectMany(selector: survivor => root.Definitions.Camp.Jobs.Roles
                    .Select(selector: role => RoleRow(root: root, target: survivor, role: role,
                            terms: (near, money)))),
        ];
    }

    private static CampActionEligibility RoleRow(RunPublication root, RunSurvivor target,
            JobRole role, (bool near, long money) terms)
    {
        CampActionStatus status = terms.near ? TargetStatus(root: root, target: target, from: target.Role,
                role: role) : CampActionStatus.OutOfReach;
        if (status == CampActionStatus.Accepted && terms.money < role.Price)
        {
            status = CampActionStatus.InsufficientMoney;
        }

        return new CampActionEligibility(kind: "camp-role",
                targetId: RoleTarget(survivorId: target.Id, roleId: role.Id), price: role.Price, status: status);
    }

    /// <summary>Lists one camp-sell row per sale food in ordinal order; reach is checked before stock.</summary>
    private static ImmutableArray<CampActionEligibility> SaleEligibility(RunPublication root,
            RunSurvivor actor)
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

    private static CampActionStatus SaleStatus(RunPublication root, bool near, string food)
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

    /// <summary>
    /// The exact camp-role request: target survivor, the role the actor saw it in, destination role and the price the
    /// actor saw.
    /// </summary>
    private sealed class RoleData
    {
        public required string Survivor { get; init; }
        public required string From { get; init; }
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
