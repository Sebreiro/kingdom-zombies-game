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
}
