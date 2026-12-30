using System;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;

namespace KingdomZombies.Core.Population;

/// <summary>
/// Keeps the postures a player holds, a drawn bow and an open bag, only while their survivor can hold them, and names
/// how long the short gestures show.
/// </summary>
internal static class RunPosture
{
    /// <summary>The time an eating gesture shows, in milliseconds.</summary>
    internal const long EatMilliseconds = 1000;

    /// <summary>The time a reaching gesture shows, in milliseconds.</summary>
    internal const long ReachMilliseconds = 600;

    /// <summary>
    /// Opens or closes the bag; the same instance when nothing changes. Opening it lets the bow string down and
    /// lowers the shields.
    /// </summary>
    internal static RunSurvivor WithBag(RunSurvivor survivor, bool open, decimal now)
    {
        return survivor.BagOpen == open ? survivor : survivor with
        {
            BagAt = now,
            BagOpen = open,
            Draw = open ? null : survivor.Draw,
            LeftShield = open ? null : survivor.LeftShield,
            RightShield = open ? null : survivor.RightShield,
        };
    }

    /// <summary>
    /// Ends everything that a player holds: the string goes down, the shields come down, the bag closes and a heavy
    /// blow in the air is cancelled. The same instance when the survivor holds nothing.
    /// </summary>
    internal static RunSurvivor Rest(RunSurvivor survivor, decimal now)
    {
        RunSurvivor closed = WithBag(survivor: survivor, open: false, now: now);
        return closed.Draw is null && !closed.ShieldUp && closed.LandsAt is null ? closed
                : closed with { Draw = null, LeftShield = null, RightShield = null, LandsAt = null };
    }

    /// <summary>
    /// Lets a survivor reach out when an inventory edit put more items on it than it carried before. The same
    /// population for every other edit, such as moving an own item.
    /// </summary>
    internal static RunPopulation PickUp(RunPopulation population, string? survivorId, RunInventory before,
            RunInventory after, decimal now)
    {
        bool picked = survivorId is not null && Carried(inventory: after, survivorId: survivorId)
                > Carried(inventory: before, survivorId: survivorId);
        return picked ? Reach(population: population, survivorId: survivorId ?? "", now: now) : population;
    }

    /// <summary>Lets a survivor reach out for the target of an accepted interaction.</summary>
    internal static RunPopulation Reach(RunPopulation population, string survivorId, decimal now)
    {
        RunSurvivor? survivor = population.Survivors.FirstOrDefault(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: survivorId));
        return survivor is null || survivor.ReachAt == now ? population
                : population.Replace(previous: survivor, current: survivor with { ReachAt = now });
    }

    /// <summary>
    /// Ends the postures of survivors that died or lost their player, and the draw of survivors whose hands no longer
    /// hold a usable bow with arrows. The same population when nothing changes.
    /// </summary>
    internal static RunPopulation Settle(RunPopulation population, RunInventory inventory, decimal now)
    {
        foreach (RunSurvivor survivor in population.Survivors)
        {
            if (survivor.Draw is null && !survivor.BagOpen)
            {
                continue;
            }

            bool controlled = survivor.Health > 0 && population.Leased(survivorId: survivor.Id);
            RunSurvivor settled = controlled ? survivor : WithBag(survivor: survivor, open: false, now: now);
            if (!controlled || !RunBowDraw.Ready(inventory: inventory, survivorId: survivor.Id))
            {
                settled = settled with { Draw = null };
            }

            population = population.Replace(previous: survivor, current: settled);
        }

        return population;
    }

    private static long Carried(RunInventory inventory, string survivorId)
    {
        return inventory.CarriedBy(survivorId: survivorId).Sum(selector: item => (long)item.Quantity);
    }
}
