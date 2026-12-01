using System;

namespace KingdomZombies.Core;

internal static partial class RunCampDuty
{
    /// <summary>
    /// Survivor upkeep (owner 07-15): necessary food, eaten through RunFood.Prepare on the frame root in the action
    /// phase with the NPC cooldown; essential arrow restocking with its fallback; and stash equipment visits. Every
    /// exterior target goes through the policy's Apply and Permit. Until 07-15 fills it, it decides nothing.
    /// </summary>
    internal static class Upkeep
    {
        /// <summary>Decides the necessary-food override; null keeps the current activity.</summary>
        internal static RunCampPolicy.Outcome? NecessaryFood(RunCampPolicy.Context context,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>Decides the essential-restocking override; null keeps the current activity.</summary>
        internal static RunCampPolicy.Outcome? EssentialRestocking(RunCampPolicy.Context context,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>Decides a stash equipment visit; null keeps the current activity.</summary>
        internal static RunCampPolicy.Outcome? Equipment(RunCampPolicy.Context context,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>Applies eating and restocking in the post-tick action phase; returns the frame unchanged.</summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            return RunCampPolicy.Of(root: root);
        }
    }
}
