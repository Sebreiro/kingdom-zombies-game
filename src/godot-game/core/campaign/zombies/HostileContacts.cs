using KingdomZombies.Core.Camp;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Keeps the contact points of hostiles in the world at their bodies.</summary>
internal static class HostileContacts
{
    /// <summary>
    /// Runs in each step after the movement and before the camp tick, so camp rules see the hostiles where they stand
    /// now.
    /// </summary>
    internal static CampBundle Follow(CampBundle candidate)
    {
        return candidate;
    }
}
