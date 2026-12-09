using System;
using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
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
    /// the nearest living hostile and strikes with its real equipment or fists through RunCombat.Prepare, then the
    /// duty actions run in order; nothing publishes, and an unauthored territory acts on nothing.
    /// </summary>
    internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
    {
        if (!RunCampTerritory.Authored(state: root.Camp.Territory))
        {
            return Of(root: root);
        }

        FoundationSession.RunPublication frame = root;
        foreach (RunPopulation.Survivor survivor in root.Population.Ordinary())
        {
            if (!root.Population.Leased(survivorId: survivor.Id)
                    && frame.Camp.People.ActivityOf(survivorId: survivor.Id)?.Kind
                            == CampActivityKind.Defending)
            {
                frame = Strike(frame: frame, survivorId: survivor.Id);
            }
        }

        frame = Frame(root: frame, bundle: UpkeepDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: RoleDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: GatherDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: HuntDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: HaulDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: BuildDuty.Act(root: frame, interval: interval));
        return Of(root: frame);
    }

    private static FoundationSession.RunPublication Strike(FoundationSession.RunPublication frame, string survivorId)
    {
        RunPopulation.Survivor? attacker = frame.Population.Survivors.FirstOrDefault(predicate: row =>
                row.Health > 0 && StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
        RunCamp.Bundle bundle = Of(root: frame);
        if (attacker is null || NearestHostile(bundle: bundle, survivor: attacker) is not { } target)
        {
            return frame;
        }

        (decimal x, decimal y) from = RunCombat.Contact(world: frame.World, survivor: attacker);
        (decimal x, decimal y) to = RunCombat.Contact(world: frame.World, survivor: target);
        RunPopulation.Survivor turned = attacker with
        {
            Facing = to.x > from.x ? 1 : to.x < from.x ? -1 : attacker.Facing,
        };
        frame = Frame(root: frame, bundle: new RunCamp.Bundle(camp: frame.Camp,
                population: frame.Population.Replace(previous: attacker, current: turned), inventory: frame.Inventory,
                world: frame.World, combat: frame.Combat));
        (RunCombat.Status status, RunCombat.Candidate? candidate) = RunCombat.Prepare(current: frame, attacker: turned,
                aim: new RunCombat.Aim(x: (double)to.x, y: (double)to.y));
        return status != RunCombat.Status.Accepted || candidate is null ? frame : Frame(root: frame,
                bundle: new RunCamp.Bundle(camp: frame.Camp, population: candidate.Population,
                        inventory: candidate.Inventory, world: frame.World, combat: candidate.Combat));
    }
}
