using System;
using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using static KingdomZombies.Core.Camp.RunCampPolicy;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Runs the post-tick action phase of the camp policy (C-03): each Defending survivor strikes, then the duty actions
/// run in order.
/// </summary>
internal static class CampActionPhase
{
    /// <summary>
    /// Runs the post-tick action phase over one candidate root (C-03): each Defending survivor turns in place toward
    /// the nearest living hostile in its reach and strikes with its real equipment or fists through RunCombat.Prepare,
    /// then the duty actions run in order; nothing publishes, and an unauthored territory acts on nothing.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        if (!RunCampTerritory.Authored(state: root.Camp.Territory))
        {
            return Of(root: root);
        }

        RunPublication frame = root;
        foreach (RunSurvivor survivor in root.Population.Ordinary())
        {
            if (!root.Population.Leased(survivorId: survivor.Id)
                    && frame.Camp.People.ActivityOf(survivorId: survivor.Id)?.Kind
                            == CampActivityKind.Defending)
            {
                frame = Strike(frame: frame, survivorId: survivor.Id);
            }
        }

        frame = Frame(root: frame, bundle: UpkeepDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: AssaultDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: RoleDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: GatherDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: HuntDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: HaulDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: BuildDuty.Act(root: frame, interval: interval));
        return Of(root: frame);
    }

    /// <summary>
    /// Turns one defender toward the nearest living hostile that it answers (<see cref="SideAllocation.Threat"/>) and
    /// strikes. Its first target may have died in the same step, and the next one may be too far away. The aim is the
    /// middle of the target body, 1 u above its feet contact, so an arrow released from 1.6 u flies close to level. A
    /// melee strike ignores it.
    /// </summary>
    private static RunPublication Strike(RunPublication frame, string survivorId)
    {
        RunSurvivor? attacker = frame.Population.Survivors.FirstOrDefault(predicate: row =>
                row.Health > 0 && StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
        CampBundle bundle = Of(root: frame);
        if (attacker is null || SideAllocation.Threat(definitions: frame.Definitions, bundle: bundle,
                survivor: attacker) is not { } target)
        {
            return frame;
        }

        (decimal x, decimal y) from = RunCombat.Contact(world: frame.World, survivor: attacker);
        (decimal x, decimal y) to = RunCombat.Contact(world: frame.World, survivor: target);
        RunSurvivor turned = attacker with
        {
            Facing = to.x > from.x ? 1 : to.x < from.x ? -1 : attacker.Facing,
        };
        frame = Frame(root: frame, bundle: new CampBundle(camp: frame.Camp,
                population: frame.Population.Replace(previous: attacker, current: turned), inventory: frame.Inventory,
                world: frame.World, combat: frame.Combat));
        (CombatStatus status, CombatCandidate? candidate) = RunCombat.Prepare(current: frame, attacker: turned,
                aim: new CombatAim(x: (double)to.x, y: (double)(to.y + RunTrajectoryContact.CentreSubunits)));
        return status != CombatStatus.Accepted || candidate is null ? frame : Frame(root: frame,
                bundle: new CampBundle(camp: frame.Camp, population: candidate.Population,
                        inventory: candidate.Inventory, world: frame.World, combat: candidate.Combat));
    }
}
