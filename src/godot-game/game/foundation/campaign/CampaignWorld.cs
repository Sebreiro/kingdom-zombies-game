using System.Text.Json;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reads the public world typed for the campaign views. A row that is missing gives an empty value.</summary>
internal sealed record CampaignWorld
{
    /// <summary>Gets whether a public world has arrived.</summary>
    internal bool Exists { get; init; }

    /// <summary>Gets the time of this world, which on a guest is a little later than the drawn one.</summary>
    internal long Elapsed { get; init; }

    /// <summary>Gets the X of the world origin; every other X counts from the same zero.</summary>
    internal double Origin { get; init; }

    /// <summary>Gets whether the run is lost. The campaign rows of the host will say it.</summary>
    internal bool Defeated { get; init; }

    /// <summary>Gets whether the victory card shows now.</summary>
    internal bool VictoryShown { get; init; }

    /// <summary>Reads the newest public world of the readback.</summary>
    internal static CampaignWorld Read(FoundationRunReadback? readback)
    {
        if (readback?.World is not { ValueKind: JsonValueKind.Object } world)
        {
            return new CampaignWorld();
        }

        return new CampaignWorld
        {
            Exists = true,
            Elapsed = (long)(Number(row: world, name: "Elapsed") ?? 0),
            Origin = Number(row: world, name: "OriginX") ?? 0,
        };
    }

    private static double? Number(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) && value.ValueKind is JsonValueKind.Number ? value.GetDouble() : null;
    }
}
