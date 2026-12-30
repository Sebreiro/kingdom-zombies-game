using System;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>Brings the bodies of a run into the short states of a fight, which no snapshot can hold.</summary>
internal static class FightDriver
{
    /// <summary>Changes one body of a run in one publication and leaves everything else as it is.</summary>
    internal static void Change(FoundationSession session, string id, Func<RunSurvivor, RunSurvivor> edit)
    {
        RunPublication root = CampOrderTests.Root(session: session);
        RunSurvivor before = CampSafetyTests.Find(root: root, id: id);
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, population: root.Population.Replace(
                previous: before, current: edit(arg: before))).ShouldBeTrue();
    }

    /// <summary>Throws a body down now, as a strong blow does.</summary>
    internal static void Throw(FoundationSession session, string id)
    {
        decimal now = CampOrderTests.Root(session: session).ElapsedMilliseconds;
        ImpactDefinition rule = session.Definitions.Combat.Impact;
        Change(session: session, id: id, edit: row => RunPosture.Rest(survivor: row, now: now) with
        {
            DownAt = now,
            ActsAt = now + rule.Down + rule.Rise,
        });
    }

    /// <summary>Lets a body stagger from now on for a time.</summary>
    internal static void Stagger(FoundationSession session, string id, decimal milliseconds)
    {
        decimal now = CampOrderTests.Root(session: session).ElapsedMilliseconds;
        Change(session: session, id: id, edit: row => row with { StaggerUntil = now + milliseconds });
    }

    /// <summary>
    /// Ends every short state of a fight in one publication, as saving and loading the run does. A run that goes on can
    /// be compared with its loaded copy only after both of them did this.
    /// </summary>
    internal static void Calm(FoundationSession session)
    {
        RunPublication root = CampOrderTests.Root(session: session);
        RunPopulation population = root.Population.Survivors.Aggregate(seed: root.Population, func: (calm, row) =>
                calm.Replace(previous: row, current: row with
                {
                    LastHit = null,
                    StaggerUntil = null,
                    DownAt = null,
                    ActsAt = null,
                }));
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, population: population).ShouldBeTrue();
    }
}
