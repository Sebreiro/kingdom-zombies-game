using System;

namespace KingdomZombies.Core;

internal static partial class RunCampDuty
{
    /// <summary>
    /// Role duties (owner 07-14): cargo-first after a job change (walk to the main building and deposit), Waiting for
    /// equipment, and warrior guarding and engagement with real equipment beyond immediate self-defense. Until 07-14
    /// fills it, it decides nothing and acts on nothing.
    /// </summary>
    internal static class Roles
    {
        /// <summary>Decides the survivor's role duty; null keeps its current activity.</summary>
        internal static RunCampPolicy.Outcome? Decide(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>Applies the role effects in the post-tick action phase; returns the frame unchanged.</summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            return RunCampPolicy.Of(root: root);
        }
    }
}
