namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one product of the workshop: its item id, the items one recipe gives and its wood.</summary>
internal sealed record CampBuildingRecipe
{
    internal required string Product { get; init; }
    internal required int Quantity { get; init; }
    internal required int Wood { get; init; }
}
