using System;

namespace KingdomZombies.Core;

/// <summary>Holds one nested duty per later owner plan; the camp policy calls every hook in DT-07 order.</summary>
internal static partial class RunCampDuty
{
    /// <summary>
    /// Unassigned paid work (owner 07-22): construction, upgrade, repair, rebuild and clearing. It decides from the
    /// candidate bundle, gates every exterior target through <see cref="RunCampSafety"/> Permit and acts only through
    /// pure operations; until 07-22 fills it, it decides nothing and acts on nothing.
    /// </summary>
    internal static class Build
    {
        /// <summary>Decides the survivor's paid work; null keeps its current activity.</summary>
        internal static RunCampPolicy.Outcome? Decide(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>Applies the work effects in the post-tick action phase; returns the frame unchanged.</summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            return RunCampPolicy.Of(root: root);
        }
    }
}
