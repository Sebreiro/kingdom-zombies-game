using System.Collections.Immutable;
using System.Text.Json;

namespace KingdomZombies.Core;

/// <summary>Holds the construction, upgrade, repair and rebuild camp handlers.</summary>
internal static partial class RunCampActions
{
    /// <summary>Pays for and orders a new structure; the construction plan implements it.</summary>
    private static RunCamp.Prepared Build(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>Pays for and orders the next tier; the structure care plan implements it.</summary>
    private static RunCamp.Prepared Upgrade(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>Pays for and orders a repair to full health; the structure care plan implements it.</summary>
    private static RunCamp.Prepared Repair(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>Pays for and orders a destroyed structure's rebuild; the structure care plan implements it.</summary>
    private static RunCamp.Prepared Rebuild(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    private static ImmutableArray<Eligibility> BuildEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        _ = (root, actor);
        return
        [
            Unavailable(kind: "camp-build"), Unavailable(kind: "camp-upgrade"), Unavailable(kind: "camp-repair"),
            Unavailable(kind: "camp-rebuild"),
        ];
    }
}
