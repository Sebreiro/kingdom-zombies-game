using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The shove of a player's survivor: a kick that drives the nearest enemies in front of it back. It needs no hand,
/// takes no health and wears nothing. Camp people without a player and zombies never shove.
/// </summary>
internal static class RunShove
{
    /// <summary>
    /// Prepares one shove toward the aim. An accepted one costs its stamina and starts its own wait, also when it hits
    /// nobody; it ends a running draw, closes an open bag and leaves the shields and the hands as they are. A refused
    /// one costs nothing.
    /// </summary>
    internal static (CombatStatus status, CombatCandidate? candidate) Prepare(RunPublication current,
            RunSurvivor survivor, CombatAim aim)
    {
        if (survivor.InsideId is not null || !current.Population.Leased(survivorId: survivor.Id))
        {
            return (CombatStatus.Rejected, null);
        }

        if (RunImpact.Refusal(survivor: survivor, now: current.ElapsedMilliseconds) is { } held)
        {
            return (held, null);
        }

        if (!aim.Valid)
        {
            return (CombatStatus.InvalidAim, null);
        }

        if (current.ElapsedMilliseconds < ReadyAt(definitions: current.Definitions, survivor: survivor))
        {
            return (CombatStatus.Cooldown, null);
        }

        ShoveDefinition rule = current.Definitions.Combat.Impact.Shove;
        LocomotionBurden load = RunLocomotion.Load(inventory: current.Inventory, definitions: current.Definitions,
                survivorId: survivor.Id);
        if (RunVitals.Spend(survivor: survivor, amount: rule.Stamina * load.ActionCost,
                now: current.ElapsedMilliseconds) is not { } paid)
        {
            return (CombatStatus.InsufficientStamina, null);
        }

        RunSurvivor kicking = RunPosture.WithBag(survivor: RunCombat.TurnToAim(world: current.World, survivor: paid,
                aim: aim), open: false, now: current.ElapsedMilliseconds) with
        {
            Draw = null,
            ShoveAt = current.ElapsedMilliseconds,
        };
        return (CombatStatus.Accepted, Kick(current: current, original: survivor, kicking: kicking, rule: rule));
    }

    /// <summary>Gets when the survivor can shove again, or null when it did not shove yet.</summary>
    internal static decimal? ReadyAt(RunDefinitions definitions, RunSurvivor survivor)
    {
        return survivor.ShoveAt + definitions.Combat.Impact.Shove.Interval;
    }

    private static CombatCandidate Kick(RunPublication current, RunSurvivor original, RunSurvivor kicking,
            ShoveDefinition rule)
    {
        Blow[] kicks = [.. MeleeTargets.Bodies(world: current.World, population: current.Population,
                attacker: kicking, reach: rule.Reach).Take(count: rule.Targets)
                .Select(selector: target => new Blow(targetId: target.Id, by: RunImpact.Kick, force: rule.Force))];
        (RunPopulation population, RunWorld world) = RunImpact.Act(current: current,
                population: current.Population.Replace(previous: original, current: kicking), attacker: kicking,
                blows: kicks, throws: false);
        return new CombatCandidate(world: world, population: population, inventory: current.Inventory,
                state: current.Combat, hits: []);
    }
}
