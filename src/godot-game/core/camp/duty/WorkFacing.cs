using System;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The side that a person at work looks to. A walk turns a survivor by itself, but one that is in reach of its work
/// already gets no walk, so without this it would work with its back to the building. The policy asks it at the one
/// place where every decision with a target is applied (<see cref="RunCampPolicy.Apply"/>), so a duty turns its
/// people itself only when its decision has another target or none: the hunter that shoots looks to the animal
/// (<see cref="HuntDuty.Act"/>), a worker past the last tree of a clearing looks back to that tree
/// (<see cref="WorkGround.Passed"/>), and a lumberjack that waits at a sawmill looks to it (<see cref="SawDuty"/>).
/// </summary>
internal static class WorkFacing
{
    /// <summary>
    /// Turns the survivor that stands in reach of its work toward it. The same bundle comes back when it looks there
    /// already, when it stands exactly on the target, and for every record that is no work at a thing: a guard, a
    /// fighter, a flight, a sleeper and a walk home keep the side that they have.
    /// </summary>
    internal static CampBundle Turned(CampBundle bundle, RunSurvivor survivor, CampActivity activity, long targetX)
    {
        ArgumentNullException.ThrowIfNull(argument: bundle);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        if (!Works(activity: activity))
        {
            return bundle;
        }

        RunSurvivor turned = RunLocomotion.Turn(survivor: survivor, side: Math.Sign(value: targetX
                - RunCampSafety.ContactX(world: bundle.World, survivor: survivor)));
        return ReferenceEquals(objA: turned, objB: survivor) ? bundle : bundle.WithPopulation(
                population: bundle.Population.Replace(previous: survivor, current: turned));
    }

    /// <summary>
    /// Is true for a record whose target is the thing that the survivor works at, loads, brings or takes. A hunter
    /// has one only at stage 2, at its carcass.
    /// </summary>
    private static bool Works(CampActivity activity)
    {
        return activity.Kind is CampActivityKind.Building or CampActivityKind.Repairing or CampActivityKind.Clearing
                or CampActivityKind.Gathering or CampActivityKind.Foraging or CampActivityKind.Crafting
                or CampActivityKind.Sawing or CampActivityKind.Hauling or CampActivityKind.Delivering
                or CampActivityKind.CollectingEquipment or CampActivityKind.RestockingFood
                or CampActivityKind.RestockingArrows
                || activity is { Kind: CampActivityKind.Hunting, Stage: 2 };
    }
}
