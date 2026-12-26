using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Actions;

/// <summary>
/// Holds the actions of the works section of the camp and their eligibility rows: the bell of the main building and
/// the queue of a workshop, where a product goes in and comes out again.
/// </summary>
internal static class CampWorkActions
{
    /// <summary>
    /// Rings the bell of the main building (specification 17.9, Bell). The request must be an object without
    /// members, or the answer is InvalidAction. The actor must stand at the main building, or the answer is
    /// OutOfReach; the place is read from the host state and nothing in the request names it. The bell of a destroyed
    /// main building does not ring: the answer is Destroyed. A ring during an
    /// alarm answers AlarmActive and changes nothing. An accepted ring costs nothing: it starts the alarm at the
    /// time of the run, with the quiet time running from that moment unless a hostile is near the camp, keeps in
    /// the borrower list only the survivors that still carry a thing they owe the stash, and writes the event
    /// AlarmRung with the main building as its subject.
    /// </summary>
    internal static PreparedCampAction Bell(RunPublication current, RunSurvivor actor, JsonElement request)
    {
        if (request.ValueKind != JsonValueKind.Object || request.EnumerateObject().Any())
        {
            return new PreparedCampAction(status: CampActionStatus.InvalidAction, candidate: null);
        }

        CampActionStatus status = BellStatus(root: current, actor: actor);
        if (status != CampActionStatus.Accepted)
        {
            return new PreparedCampAction(status: status, candidate: null);
        }

        long now = current.ElapsedMilliseconds;
        bool near = AlarmWatch.Threatened(world: current.World, definitions: current.Definitions);
        CampWorksState works = current.Camp.Works
                .WithBorrowers(borrowers: AlarmReturn.Carriers(camp: current.Camp, population: current.Population,
                        inventory: current.Inventory, definitions: current.Definitions))
                .WithAlarm(alarm: new CampAlarm(rungAt: now, quietSince: near ? null : now));
        RunCamp camp = current.Camp.WithWorks(works: works).WithEvent(kind: CampEventKind.AlarmRung, at: now,
                subject: RunCampSites.MainId);
        return new PreparedCampAction(status: CampActionStatus.Accepted, candidate: new CampCandidate(camp: camp));
    }

    /// <summary>
    /// Puts one product at the end of the queue of a workshop (specification 17.9, Workshop). The request names the
    /// site and the product and nothing else, so no price, no wood and no recipe can come from a player. It costs no
    /// money and needs no master. The answers in their order: InvalidAction for a broken request or id, NotEligible
    /// for a site that is no workshop record, then the status of the click (<see cref="CraftStatus"/>).
    /// </summary>
    internal static PreparedCampAction Craft(RunPublication current, RunSurvivor actor, JsonElement request)
    {
        CraftData input = RunCampActions.Parse<CraftData>(request: request);
        if (!RunCamp.ValidId(id: input.Site) || !RunCamp.ValidId(id: input.Product))
        {
            return Refused(status: CampActionStatus.InvalidAction);
        }

        if (RunCampSites.Find(state: current.Camp.Sites, id: input.Site) is not { Kind: SiteKind.Workshop } workshop)
        {
            return Refused(status: CampActionStatus.NotEligible);
        }

        CampActionStatus status = CraftStatus(root: current, actor: actor, workshop: workshop,
                productId: input.Product);
        return status != CampActionStatus.Accepted ? Refused(status: status) : Changed(current: current,
                bench: WorkshopBench.Of(state: current.Camp.Works, siteId: workshop.Id)
                        .Queued(productId: input.Product));
    }

    /// <summary>
    /// Takes one product out of the queue of a workshop again. The request names the site, the position in the queue
    /// (0 is the product in work), the product that the player saw there and the counter of the queue at that moment
    /// (<see cref="CampWorksState.QueueMoves"/>). It charges nothing and gives nothing back: wood is used only when a
    /// product is finished, so all wood stays on the bench, and the product in work loses only the time worked on it.
    /// The answers in their order: InvalidAction for a broken request or id or a number below 0, NotEligible for a
    /// site that is no workshop record, then the status of the place (<see cref="PlaceStatus"/>), then NotEligible
    /// when a product left the queue after the player looked, or when the queue holds another product or none at the
    /// position. Without the counter two clicks on one axe could take away two axes that stand side by side.
    /// </summary>
    internal static PreparedCampAction Uncraft(RunPublication current, RunSurvivor actor, JsonElement request)
    {
        UncraftData input = RunCampActions.Parse<UncraftData>(request: request);
        if (!RunCamp.ValidId(id: input.Site) || !RunCamp.ValidId(id: input.Product) || input.Position < 0
                || input.Moves < 0)
        {
            return Refused(status: CampActionStatus.InvalidAction);
        }

        if (RunCampSites.Find(state: current.Camp.Sites, id: input.Site) is not { Kind: SiteKind.Workshop } workshop)
        {
            return Refused(status: CampActionStatus.NotEligible);
        }

        CampActionStatus status = PlaceStatus(root: current, actor: actor, workshop: workshop);
        if (status != CampActionStatus.Accepted)
        {
            return Refused(status: status);
        }

        var bench = WorkshopBench.Of(state: current.Camp.Works, siteId: workshop.Id);
        return input.Moves != current.Camp.Works.QueueMoves || input.Position >= bench.Queue.Length
                || !StringComparer.Ordinal.Equals(x: bench.Queue[input.Position], y: input.Product)
                ? Refused(status: CampActionStatus.NotEligible)
                : Changed(current: current, bench: bench.Unqueued(index: input.Position));
    }

    /// <summary>
    /// Lists the eligibility rows of the works actions for the actor: one row for the bell, with the main building
    /// as its target, no price and the status that a ring would get now, and the rows of the workshop that the actor
    /// stands at (<see cref="WorkshopRows"/>).
    /// </summary>
    internal static ImmutableArray<CampActionEligibility> WorkEligibility(RunPublication root, RunSurvivor actor)
    {
        return
        [
            new CampActionEligibility(kind: "camp-bell", targetId: RunCampSites.MainId, price: null,
                    status: BellStatus(root: root, actor: actor)),
            .. WorkshopRows(root: root, actor: actor),
        ];
    }

    /// <summary>
    /// Lists the rows of the first standing workshop, in ordinal id order, whose reach holds the actor: one row for
    /// each recipe, in the order of the recipes, with the product as its target and the status of a click, and one row
    /// with the workshop as its target, Accepted while a product can be taken out of the queue and NotEligible while
    /// the queue is empty. Away from a standing workshop there are none. It takes one workshop only, so that no pair
    /// of kind and target is there twice.
    /// </summary>
    private static ImmutableArray<CampActionEligibility> WorkshopRows(RunPublication root, RunSurvivor actor)
    {
        CampStructure? workshop = root.Camp.Sites.Structures
                .Where(predicate: site => site.Kind == SiteKind.Workshop
                        && PlaceStatus(root: root, actor: actor, workshop: site) == CampActionStatus.Accepted)
                .OrderBy(keySelector: site => site.Id, comparer: StringComparer.Ordinal).FirstOrDefault();
        if (workshop is null)
        {
            return [];
        }

        bool queued = !WorkshopBench.Of(state: root.Camp.Works, siteId: workshop.Id).Queue.IsEmpty;
        return
        [
            .. root.Definitions.Camp.Buildings.Recipes.Select(selector: recipe => new CampActionEligibility(
                    kind: "camp-craft", targetId: recipe.ProductId, price: null, status: CraftStatus(root: root,
                            actor: actor, workshop: workshop, productId: recipe.ProductId))),
            new CampActionEligibility(kind: "camp-uncraft", targetId: workshop.Id, price: null,
                    status: queued ? CampActionStatus.Accepted : CampActionStatus.NotEligible),
        ];
    }

    /// <summary>
    /// Gives the status of the actor's place at a workshop: OutOfReach away from it, Destroyed when it was destroyed,
    /// NotEligible when it is unbuilt or a frame, else Accepted.
    /// </summary>
    private static CampActionStatus PlaceStatus(RunPublication root, RunSurvivor actor, CampStructure workshop)
    {
        if (!RunCampSites.InReach(world: root.World, definitions: root.Definitions, survivor: actor,
                structure: workshop))
        {
            return CampActionStatus.OutOfReach;
        }

        if (CampBuildingSites.Capacity(world: root.World, definitions: root.Definitions, structure: workshop)
                is not null)
        {
            return CampActionStatus.Accepted;
        }

        return RunCampSites.DefenseOf(world: root.World, id: workshop.Id) is { Living: false }
                ? CampActionStatus.Destroyed : CampActionStatus.NotEligible;
    }

    /// <summary>
    /// Gives the status of a click on a product: the status of the place, then NotEligible for a product without a
    /// recipe or with a recipe that costs more wood than the workshop can store, then QueueFull at the queue limit,
    /// else Accepted. The action and its rows both ask this rule, so they cannot differ.
    /// </summary>
    private static CampActionStatus CraftStatus(RunPublication root, RunSurvivor actor, CampStructure workshop,
            string productId)
    {
        CampActionStatus place = PlaceStatus(root: root, actor: actor, workshop: workshop);
        if (place != CampActionStatus.Accepted)
        {
            return place;
        }

        BuildingCapacity? level = CampBuildingSites.Capacity(world: root.World, definitions: root.Definitions,
                structure: workshop);
        if (BenchWork.Recipe(definitions: root.Definitions, productId: productId) is not { } recipe
                || recipe.Wood > level?.WoodStore)
        {
            return CampActionStatus.NotEligible;
        }

        return WorkshopBench.Of(state: root.Camp.Works, siteId: workshop.Id).Queue.Length
                >= root.Definitions.Camp.Buildings.QueueLimit ? CampActionStatus.QueueFull : CampActionStatus.Accepted;
    }

    private static PreparedCampAction Refused(CampActionStatus status)
    {
        return new PreparedCampAction(status: status, candidate: null);
    }

    /// <summary>Accepts the action with this bench as its only change: no money, no item and no event.</summary>
    private static PreparedCampAction Changed(RunPublication current, WorkshopBench bench)
    {
        RunCamp camp = current.Camp.WithWorks(works: WorkshopBench.Put(state: current.Camp.Works, bench: bench));
        return new PreparedCampAction(status: CampActionStatus.Accepted, candidate: new CampCandidate(camp: camp));
    }

    /// <summary>
    /// Gives the status of a ring by the actor: OutOfReach away from the main building, Destroyed when the main
    /// building is destroyed, AlarmActive while an alarm is active, else Accepted. The action and its row both ask
    /// this rule, so they cannot differ.
    /// </summary>
    private static CampActionStatus BellStatus(RunPublication root, RunSurvivor actor)
    {
        if (!CampEconomyActions.AtMainBuilding(root: root, survivor: actor))
        {
            return CampActionStatus.OutOfReach;
        }

        if (RunCampSites.DefenseOf(world: root.World, id: RunCampSites.MainId) is { Living: false })
        {
            return CampActionStatus.Destroyed;
        }

        return root.Camp.Works.Alarm is not null ? CampActionStatus.AlarmActive : CampActionStatus.Accepted;
    }

    /// <summary>The request of a click on a product: the workshop site and the product id.</summary>
    private sealed class CraftData
    {
        public required string Site { get; init; }
        public required string Product { get; init; }
    }

    /// <summary>
    /// The request of a click on a queue entry: the workshop site, the position in the queue, the product there and
    /// the counter of the queue.
    /// </summary>
    private sealed class UncraftData
    {
        public required string Site { get; init; }
        public required int Position { get; init; }
        public required string Product { get; init; }
        public required int Moves { get; init; }
    }
}
