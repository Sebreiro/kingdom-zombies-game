using System;

namespace KingdomZombies.Core;

internal static partial class RunCampDuty
{
    /// <summary>
    /// Food gathering (owner 07-16): 3 s per item into real carried storage, with RunCampSafety Permit checked before
    /// collecting at a spot and exterior work accrued only until the context's NightfallAt. Until 07-16 fills it, it
    /// decides nothing and acts on nothing.
    /// </summary>
    internal static class Gather
    {
        /// <summary>Decides the survivor's gathering; null keeps its current activity.</summary>
        internal static RunCampPolicy.Outcome? Decide(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>Applies gathering in the post-tick action phase; returns the frame unchanged.</summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            return RunCampPolicy.Of(root: root);
        }
    }
}
