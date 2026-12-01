using System.Collections.Immutable;
using System.Text.Json;

namespace KingdomZombies.Core;

/// <summary>Holds the recruitment, job change and food sale camp handlers.</summary>
internal static partial class RunCampActions
{
    /// <summary>Recruits one survivor at the main building; the recruitment plan implements it.</summary>
    private static RunCamp.Prepared Recruit(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>Changes one survivor's job; the recruitment plan implements it.</summary>
    private static RunCamp.Prepared ChangeRole(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>Sells stash food at the visible quantity and unit price; the sales plan implements it.</summary>
    private static RunCamp.Prepared Sell(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    private static ImmutableArray<Eligibility> EconomyEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        _ = (root, actor);
        return [Unavailable(kind: "camp-recruit"), Unavailable(kind: "camp-role"), Unavailable(kind: "camp-sell")];
    }
}
