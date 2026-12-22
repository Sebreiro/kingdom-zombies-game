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
    /// Opens or closes the bag; the same instance when nothing changes. Opening it lets the bow string down.
    /// </summary>
    internal static RunSurvivor WithBag(RunSurvivor survivor, bool open, decimal now)
    {
        return survivor.BagOpen == open ? survivor : survivor with
        {
            BagAt = now,
            BagOpen = open,
            Draw = open ? null : survivor.Draw,
        };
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
}
