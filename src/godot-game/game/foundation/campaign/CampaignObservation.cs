using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Holds what the campaign views show now. Each frame record has it as the block <c>campaign</c>. It holds only public
/// facts and what this player sees.
/// </summary>
internal sealed record CampaignObservation
{
    [JsonInclude]
    internal MapReport Map { get; init; } = new();

    /// <summary>Gets the prompt of the rally point, or null while none shows.</summary>
    [JsonInclude]
    internal RallyReport? Rally { get; init; }

    /// <summary>Gets what an interaction finds and the list of it.</summary>
    [JsonInclude]
    internal TargetReport Targets { get; init; } = new();

    [JsonInclude]
    internal OutcomeReport Outcome { get; init; } = new();

    [JsonInclude]
    internal SkyReport Sky { get; init; } = new();

    [JsonInclude]
    internal ImmutableArray<PortalReport> Portal { get; init; } = [];

    [JsonInclude]
    internal EffectReport Effect { get; init; } = new();

    [JsonInclude]
    internal CrowdReport Crowd { get; init; } = new();

    [JsonInclude]
    internal WireReport Wire { get; init; } = new();

    /// <summary>Gives the same views with the message that they show.</summary>
    internal CampaignObservation With(WireReport wire)
    {
        return this with { Wire = wire };
    }
}
