using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Lets the zombies strike.</summary>
internal static class ZombieStrikes
{
    /// <summary>
    /// Runs in each step after the people of the camp acted and before deaths apply, so a kill of this rule counts in
    /// the same step. The root holds the state after the acts of the people.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        return RunCampPolicy.Of(root: root);
    }
}
