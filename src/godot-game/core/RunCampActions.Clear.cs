using System.Collections.Immutable;
using System.Text.Json;

namespace KingdomZombies.Core;

/// <summary>Holds the tree clearing camp handler.</summary>
internal static partial class RunCampActions
{
    /// <summary>Pays for and orders a tree clearing; the clearing plan implements it.</summary>
    private static RunCamp.Prepared Clear(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    private static ImmutableArray<Eligibility> ClearEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        _ = (root, actor);
        return [Unavailable(kind: "camp-clear")];
    }
}
