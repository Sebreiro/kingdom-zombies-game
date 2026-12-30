using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The heavy blow of one hand of a player's survivor. <see cref="RunCombat.Prepare"/> accepts and pays it, and it hits
/// what stands in front of the survivor when it lands, with what its hand held at the press. Camp people without a
/// player and zombies never strike so.
/// </summary>
internal static class RunHeavyBlow
{
    /// <summary>Is true when the attacker may ask for a heavy blow: a player leads it, and one hand is named.</summary>
    internal static bool Allowed(RunPublication current, RunSurvivor attacker, CombatHand? hand)
    {
        return hand is CombatHand.Left or CombatHand.Right && current.Population.Leased(survivorId: attacker.Id);
    }

    /// <summary>Puts the blow of the paid and turned attacker into the air. It hits nobody yet.</summary>
    internal static CombatCandidate Begin(RunPublication current, RunSurvivor original, RunSurvivor attacker,
            CombatHand? hand)
    {
        RunPopulation population = current.Population.Replace(previous: original, current: attacker with
        {
            HeavyHand = hand,
            LandedAt = null,
            LandsAt = current.ElapsedMilliseconds + current.Definitions.Combat.Impact.Heavy.WindUp,
        });
        return new CombatCandidate(world: current.World, population: population, inventory: current.Inventory,
                state: current.Combat, hits: []);
    }

    /// <summary>
    /// Lands every heavy blow whose wind-up is over, in ordinal ID order, so a later one sees what the earlier ones
    /// did. It runs in each step after the movement and before anybody else strikes. The same frame comes back when
    /// none is due.
    /// </summary>
    internal static RunPublication LandAll(RunPublication frame)
    {
        foreach (RunSurvivor survivor in frame.Population.Survivors.Where(predicate: row => !row.Hostile
                && row.LandsAt <= frame.ElapsedMilliseconds)
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal).ToArray())
        {
            CombatCandidate landed = RunCombat.StrikeTargets(current: frame, original: survivor,
                    attacker: survivor with { LandsAt = null, LandedAt = survivor.LandsAt },
                    strikes: Strikes(frame: frame, survivor: survivor));
            frame = RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: frame.Camp,
                    population: landed.Population, inventory: landed.Inventory, world: landed.World,
                    combat: landed.Combat));
        }

        return frame;
    }

    /// <summary>
    /// Gets the last strike of the hand of the last heavy blow, or null. While the blow is in the air this is the blow
    /// itself, as the press paid it.
    /// </summary>
    internal static HandStrike? Blow(RunSurvivor survivor)
    {
        return survivor.HeavyHand switch
        {
            CombatHand.Left => survivor.LeftStrike,
            CombatHand.Right => survivor.RightStrike,
            _ => null,
        };
    }

    /// <summary>
    /// Gets the blow of the hand. None is left when the survivor cannot strike any more, when the hand no longer holds
    /// what it held at the press, or when that is broken now.
    /// </summary>
    private static ImmutableArray<Strike> Strikes(RunPublication frame, RunSurvivor survivor)
    {
        bool free = survivor is { Health: > 0, InsideId: null }
                && Allowed(current: frame, attacker: survivor, hand: survivor.HeavyHand)
                && RunImpact.Refusal(survivor: survivor, now: frame.ElapsedMilliseconds) is null
                && Kept(inventory: frame.Inventory, survivor: survivor);
        return !free ? [] : [.. RunCombat.HandStrikes(definitions: frame.Definitions, inventory: frame.Inventory,
                survivor: survivor, hand: survivor.HeavyHand).Select(selector: strike => strike.Heavier(
                        heavy: frame.Definitions.Combat.Impact.Heavy))];
    }

    /// <summary>
    /// Is true while the hand of the blow holds the same item as at the press, or still nothing. The press paid for
    /// that, so no other weapon may land the blow.
    /// </summary>
    private static bool Kept(RunInventory inventory, RunSurvivor survivor)
    {
        string slot = survivor.HeavyHand is CombatHand.Left ? "left-hand" : "right-hand";
        return Blow(survivor: survivor)?.Item == inventory.Equipped(survivorId: survivor.Id, slot: slot)?.Id;
    }
}
