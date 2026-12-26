using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>
/// What the rally of one side offers now: its place, the squad that would go, the target and the price. The row of a
/// player, the command and the public row all read this one offer.
/// </summary>
internal sealed record RallyOffer
{
    public required string Id { get; init; }
    public required SiteSide Side { get; init; }

    /// <summary>World x in subunits.</summary>
    public required long X { get; init; }

    /// <summary>
    /// The number of living warriors of this side that are at home: on no order, or back from a returning one. With
    /// <see cref="Out"/> and <see cref="OnTheWay"/> it always gives the whole side.
    /// </summary>
    public required int Stationed { get; init; }

    /// <summary>
    /// The number of stationed warriors that could go now, armed or not. A member of a returning order can go only when
    /// the order is over.
    /// </summary>
    public required int Ready { get; init; }

    /// <summary>The number of warriors that a squad needs.</summary>
    public required int Needed { get; init; }

    /// <summary>The price of a squad in carried money.</summary>
    public required int Price { get; init; }

    /// <summary>
    /// The IDs of the warriors that would go, in ordinal order. It has fewer than needed when too few are ready.
    /// </summary>
    public required ImmutableArray<string> Squad { get; init; }

    /// <summary>The number of squad members with the gear of a melee warrior.</summary>
    public required int Melee { get; init; }

    /// <summary>The number of squad members with the gear of an archer.</summary>
    public required int Archers { get; init; }

    /// <summary>The number of squad members without the gear of their role.</summary>
    public required int Unarmed { get; init; }

    /// <summary>
    /// The next living portal of this side. Null when there is none, and also while it is unexplored, so the offer
    /// never tells that an unknown portal exists.
    /// </summary>
    public required string? Next { get; init; }

    /// <summary>The order that keeps this side busy, or null.</summary>
    public required AssaultOrder? Order { get; init; }

    /// <summary>What the squad of this side does now.</summary>
    public RallyState State => Order is null ? RallyState.None
            : Order.Phase == AssaultPhase.Returning ? RallyState.Returning : RallyState.Out;

    /// <summary>The portal of the current order, or null.</summary>
    public string? Target => Order?.PortalId;

    /// <summary>The number of members of an order that is on its way out or fights.</summary>
    public int Out => Order?.Phase == AssaultPhase.Outbound ? Order.Members.Length : 0;

    /// <summary>
    /// The number of members of a returning order that are not back yet. The ones that are back wait for the others,
    /// and the order ends when nobody is on the way.
    /// </summary>
    public required int OnTheWay { get; init; }

    /// <summary>
    /// The first reason that blocks a send, without the two that depend on the player: the reach and the money.
    /// </summary>
    public required CampActionStatus Status { get; init; }

    /// <summary>The ID of the rally on the left side of the camp.</summary>
    internal const string LeftId = "left.rally";

    /// <summary>The ID of the rally on the right side of the camp.</summary>
    internal const string RightId = "right.rally";

    /// <summary>Gets the side of a rally, or null for an ID that names no rally.</summary>
    internal static SiteSide? SideOf(string id)
    {
        return id switch
        {
            LeftId => SiteSide.Left,
            RightId => SiteSide.Right,
            _ => null,
        };
    }

    /// <summary>
    /// Gets the world x of a rally: the rally distance inside the wall that the warriors of the side guard, or the post
    /// at the edge of the refuge without a wall.
    /// </summary>
    internal static long PlaceOf(RunPublication root, SiteSide side)
    {
        WarriorPost post = RoleDuty.GuardPost(sites: root.Camp.Sites, world: root.World, side: side);
        if (post.Id is not { } wall || RunCampSites.DefenseOf(world: root.World, id: wall) is not { } guarded)
        {
            return post.X;
        }

        long inside = root.Definitions.Campaign.Assault.InsideWall;
        return guarded.Contact.X + (side == SiteSide.Left ? inside : -inside);
    }

    /// <summary>Gets the offer of a side, or null for a run without an authored camp.</summary>
    internal static RallyOffer? For(RunPublication root, SiteSide side)
    {
        if (root.Campaign.IsEmpty)
        {
            return null;
        }

        AssaultSettings rules = root.Definitions.Campaign.Assault;
        long x = PlaceOf(root: root, side: side);
        CampBundle camp = RunCampPolicy.Of(root: root);
        ImmutableArray<RunSurvivor> unordered = SideAllocation.Stationed(definitions: root.Definitions,
                campaign: root.Campaign, candidate: camp, side: side);
        ImmutableArray<RunSurvivor> ready = [.. unordered.Where(predicate: survivor => Free(root: root,
                survivorId: survivor.Id))];
        ImmutableArray<RunSurvivor> squad = Choose(root: root, ready: ready, x: x);
        KnownPortal? next = KnownPortals.Next(campaign: root.Campaign, territory: root.Camp.Territory, side: side);
        string? target = next is { Explored: true } ? next.Id : null;
        AssaultOrder? order = root.Campaign.Orders.FirstOrDefault(predicate: row => row.Side == side);
        ImmutableArray<string> returning = order?.Phase == AssaultPhase.Returning ? order.Members : [];
        int back = returning.Count(predicate: id => AssaultProgress.Back(candidate: camp, side: side,
                survivorId: id));
        ImmutableArray<RunSurvivor> armed = [.. squad.Where(predicate: survivor => Armed(root: root,
                survivor: survivor))];
        int archers = armed.Count(predicate: survivor => Archer(definitions: root.Definitions, survivor: survivor));
        return new RallyOffer
        {
            Id = side == SiteSide.Left ? LeftId : RightId,
            Side = side,
            X = x,
            Stationed = unordered.Length + back,
            Ready = ready.Length,
            Needed = rules.SquadSize,
            Price = rules.Price,
            Squad = [.. squad.Select(selector: survivor => survivor.Id).Order(comparer: StringComparer.Ordinal)],
            Melee = armed.Length - archers,
            Archers = archers,
            Unarmed = squad.Length - armed.Length,
            Next = target,
            Order = order,
            OnTheWay = returning.Length - back,
            Status = order is null ? Vacant(target: target, enough: ready.Length >= rules.SquadSize)
                    : order.Phase == AssaultPhase.Returning ? CampActionStatus.SquadReturning
                            : CampActionStatus.SquadOut,
        };
    }

    /// <summary>Gets the status of a side without an order: the target counts before the number of warriors.</summary>
    private static CampActionStatus Vacant(string? target, bool enough)
    {
        return target is null ? CampActionStatus.NoTarget
                : enough ? CampActionStatus.Accepted : CampActionStatus.NotEnoughReady;
    }

    /// <summary>
    /// Chooses the squad. Healthy warriors with the gear of their role come first: the preferred number of melee
    /// warriors and archers, then the rest of them. Injured and unarmed ones only fill what is still empty. In each
    /// group the nearest to the rally goes first, then the lower ID.
    /// </summary>
    private static ImmutableArray<RunSurvivor> Choose(RunPublication root, ImmutableArray<RunSurvivor> ready, long x)
    {
        AssaultSettings rules = root.Definitions.Campaign.Assault;
        RunSurvivor[] near = [.. ready.OrderBy(keySelector: survivor => Math.Abs(value: RunCampSafety.ContactX(
                world: root.World, survivor: survivor) - x))
                .ThenBy(keySelector: survivor => survivor.Id, comparer: StringComparer.Ordinal)];
        RunSurvivor[] fit = [.. near.Where(predicate: survivor => survivor.Health >= ActorProfile.Of(
                definitions: root.Definitions, survivor: survivor).MaximumHealth && Armed(root: root,
                        survivor: survivor))];
        IEnumerable<RunSurvivor> preferred = fit.Where(predicate: survivor => !Archer(definitions: root.Definitions,
                survivor: survivor)).Take(count: rules.PreferredMelee)
                .Concat(second: fit.Where(predicate: survivor => Archer(definitions: root.Definitions,
                        survivor: survivor)).Take(count: rules.PreferredArchers));
        return [.. preferred.Concat(second: fit).Concat(second: near).DistinctBy(keySelector: survivor =>
                survivor.Id, comparer: StringComparer.Ordinal).Take(count: rules.SquadSize)];
    }

    /// <summary>
    /// Is true for a stationed warrior that can leave now: without a player, not in a fight, without a job change that
    /// still owes the stash, and not at the call of the bell. A survivor that answered the bell and then got a guard
    /// job defends the camp until the alarm ends.
    /// </summary>
    private static bool Free(RunPublication root, string survivorId)
    {
        CampPeopleState people = root.Camp.People;
        return !root.Population.Leased(survivorId: survivorId)
                && people.ActivityOf(survivorId: survivorId)?.Kind is not (CampActivityKind.Defending
                        or CampActivityKind.Mustering)
                && !RunCampPeople.Changing(state: people, survivorId: survivorId);
    }

    private static bool Armed(RunPublication root, RunSurvivor survivor)
    {
        return RoleEssentials.Missing(inventory: root.Inventory, definitions: root.Definitions, survivor: survivor)
                .IsEmpty;
    }

    private static bool Archer(RunDefinitions definitions, RunSurvivor survivor)
    {
        return RunCampSupplies.BowRole(definitions: definitions, role: survivor.Role);
    }
}
