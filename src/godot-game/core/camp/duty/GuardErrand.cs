using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Says when a guard leaves its post for the stash, and for what (specification 7.2). The trip itself is one of the
/// ordinary stash trips of <see cref="UpkeepDuty"/>. Without this rule a guard would only go when it cannot do its duty
/// any more, because its post is out of the reach of the stash.
/// </summary>
internal static class GuardErrand
{
    /// <summary>
    /// Is true while a guard may leave its post: its side is not attacked, and no other warrior of the side is away on
    /// a stash trip or on the way back to the post. The caller has checked that no hostile is near.
    /// </summary>
    internal static bool MayLeave(CampPolicyContext context, RunSurvivor survivor)
    {
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        return !context.Board.Attacked(context: context, survivor: survivor)
                && Side(context: context, survivorId: survivor.Id) is { } side
                && !bundle.Population.Ordinary().Any(predicate: other =>
                        !StringComparer.Ordinal.Equals(x: other.Id, y: survivor.Id)
                                && !RunCampSafety.IsCivilian(definitions: definitions, role: other.Role)
                                && !bundle.Population.Leased(survivorId: other.Id)
                                && Away(bundle: bundle, survivor: other, side: side)
                                && Side(context: context, survivorId: other.Id) == side);
    }

    /// <summary>
    /// Gets the trip that a guard starts now, or null. <c>InPlace</c> is true when it carries better gear that it can
    /// put on where it stands; that comes first and needs no trip. Then comes better gear at the stash. Carried gear
    /// counts there too: a guard without a free cell for the old item can only change at the stash. Then come arrows
    /// for an archer with less than half of its reserve, then food for a guard without any. A trip is wanted only when
    /// the guard could take something at the stash. <c>Refused</c> is true when there is something for the guard that
    /// it can take neither way, so the caller can wait before it looks again. Only one guard tries in a step
    /// (<see cref="HaulBoard.TakeTrial"/>); another one that wants something gets null until its turn.
    /// </summary>
    internal static (CampActivityKind? kind, bool inPlace, bool refused) Choose(CampPolicyContext context,
            RunSurvivor survivor, ImmutableHashSet<long> cargo)
    {
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        RunInventory inventory = bundle.Inventory;
        ImmutableArray<EquipmentChange> carried = RunCampEquipment.Plan(inventory: inventory,
                definitions: definitions, survivor: survivor, cargo: cargo, includeStash: false);
        ImmutableArray<EquipmentChange> gear = RunCampEquipment.Plan(inventory: inventory,
                definitions: definitions, survivor: survivor, cargo: cargo, includeStash: true);
        bool arrows = 2 * RunCampSupplies.CarriedArrows(inventory: inventory, survivorId: survivor.Id, cargo: cargo)
                < RunCampSupplies.ArrowTarget(definitions: definitions, role: survivor.Role)
                && RunStash.StashQuantity(inventory: inventory, definitionId: RunCombatRefill.ArrowItem) > 0;
        bool food = RunCampSupplies.ReserveFood(inventory: inventory, definitions: definitions,
                survivorId: survivor.Id, cargo: cargo) == 0
                && RunCampSupplies.StashFood(inventory: inventory, definitions: definitions) > 0;
        if (carried.IsEmpty && gear.IsEmpty && !arrows && !food || !context.Board.TakeTrial())
        {
            return (null, false, false);
        }

        if (Fits(bundle: bundle, definitions: definitions, survivor: survivor, cargo: cargo, gear: carried,
                atStash: false))
        {
            return (null, true, false);
        }

        CampActivityKind? kind = Fits(bundle: bundle, definitions: definitions, survivor: survivor, cargo: cargo,
                gear: gear, atStash: true) ? CampActivityKind.CollectingEquipment
                : arrows && Fits(bundle: bundle, definitions: definitions, survivor: survivor, cargo: cargo,
                        definitionIds: [RunCombatRefill.ArrowItem]) ? CampActivityKind.RestockingArrows
                        : food && Fits(bundle: bundle, definitions: definitions, survivor: survivor, cargo: cargo,
                                definitionIds: [.. definitions.Food.Keys]) ? CampActivityKind.RestockingFood : null;
        return (kind, false, kind is null);
    }

    /// <summary>
    /// Is true while a survivor may go on with a stash trip. A warrior whose side is attacked goes on only for its
    /// first arrow. The trip of a hungry one for food goes on by itself, because <see cref="UpkeepDuty.NecessaryFood"/>
    /// comes before.
    /// </summary>
    internal static bool GoesOn(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        return !context.Board.Attacked(context: context, survivor: survivor)
                || activity.Kind == CampActivityKind.RestockingArrows && RunCampSupplies.CarriedArrows(
                        inventory: context.Candidate.Inventory, survivorId: survivor.Id,
                        cargo: RunCampSupplies.Cargo(activity: activity)) == 0;
    }

    private static SiteSide? Side(CampPolicyContext context, string survivorId)
    {
        return SideAllocation.SideOf(definitions: context.Interval.Definitions, campaign: context.Interval.Campaign,
                candidate: context.Candidate, survivorId: survivorId);
    }

    /// <summary>
    /// Is true for a warrior on a stash trip, also on one that only makes room (<see cref="RoomWalk"/>), and for one
    /// that is back from it and not yet at its post. A guard that stands somewhere else, because no way leads to the
    /// post, is not away.
    /// </summary>
    private static bool Away(CampBundle bundle, RunSurvivor survivor, SiteSide side)
    {
        CampActivity? activity = bundle.Camp.People.ActivityOf(survivorId: survivor.Id);
        CampActivityKind? kind = activity?.Kind;
        if (kind is CampActivityKind.CollectingEquipment or CampActivityKind.RestockingArrows
                or CampActivityKind.RestockingFood || RoomWalk.Is(activity: activity))
        {
            return true;
        }

        bool returns = kind == CampActivityKind.Guarding && bundle.Camp.IntentFor(survivorId: survivor.Id) is not null;
        return (returns || kind == CampActivityKind.Idle)
                && !RoleDuty.AtPost(bundle: bundle, survivor: survivor, side: side);
    }

    /// <summary>
    /// Is true when at least one of the changes would work now, at the stash or where the guard stands.
    /// </summary>
    private static bool Fits(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            ImmutableHashSet<long> cargo, ImmutableArray<EquipmentChange> gear, bool atStash)
    {
        return !gear.IsEmpty && !ReferenceEquals(objA: CampEquipmentTransfers.Execute(inventory: bundle.Inventory,
                definitions: definitions, population: bundle.Population, survivor: survivor, plan: gear, cargo: cargo,
                atStash: atStash), objB: bundle.Inventory);
    }

    /// <summary>Is true when the guard has room for at least one unit of the items.</summary>
    private static bool Fits(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            ImmutableHashSet<long> cargo, ImmutableArray<string> definitionIds)
    {
        return RunCampSupplies.Withdraw(inventory: bundle.Inventory, definitions: definitions,
                population: bundle.Population, survivorId: survivor.Id, definitionIds: definitionIds, quantity: 1,
                cargo: cargo).moved > 0;
    }
}
