using System;

namespace KingdomZombies.Core;

internal static partial class RunCampDuty
{
    /// <summary>
    /// Optional hauling for every ordinary NPC (owner 07-19): reservations through RunCampPeople, released
    /// automatically on interruption and lease, and delivery through the policy's Deposit. Until 07-19 fills it, it
    /// decides nothing and acts on nothing.
    /// </summary>
    internal static class Haul
    {
        /// <summary>Decides the survivor's hauling; null keeps its current activity.</summary>
        internal static RunCampPolicy.Outcome? Decide(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>Applies hauling in the post-tick action phase; returns the frame unchanged.</summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            return RunCampPolicy.Of(root: root);
        }
    }
}
