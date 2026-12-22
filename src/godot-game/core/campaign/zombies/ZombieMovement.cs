using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Says how a body without a player moves in the next step.</summary>
internal static class ZombieMovement
{
    /// <summary>
    /// Returns the intent, its generation and the place where the walk ends, in the coordinates of the exact survivor
    /// position. A row without a zombie record keeps the intent of the camp and has no such place.
    /// </summary>
    internal static (FoundationHeldIntent? intent, long generation, decimal? stopX) Control(RunPublication current,
            RunSurvivor survivor)
    {
        return (current.Camp.IntentFor(survivorId: survivor.Id), 0, null);
    }
}
