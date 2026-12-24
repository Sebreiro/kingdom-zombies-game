namespace KingdomZombies.Core.Content;

internal sealed record ItemDefinition
{
    /// <summary>The id of the wood item, which the sawmill makes and the workshop uses.</summary>
    internal const string WoodId = "IT-27";

    internal ItemDefinition(string id, GridSize footprint, int maxStack, decimal weightKilograms, bool rotatable,
            string? slot, GridSize? storage, decimal? maximumCondition, ItemAppearance appearance)
    {
        Id = id;
        Footprint = footprint;
        MaxStack = maxStack;
        WeightKilograms = weightKilograms;
        Rotatable = rotatable;
        Slot = slot;
        Storage = storage;
        MaximumCondition = maximumCondition;
        Appearance = appearance;
    }

    internal string Id { get; }
    internal GridSize Footprint { get; }
    internal int MaxStack { get; }
    internal decimal WeightKilograms { get; }
    internal bool Rotatable { get; }
    internal string? Slot { get; }
    internal GridSize? Storage { get; }
    internal decimal? MaximumCondition { get; }
    internal ItemAppearance Appearance { get; }
    internal bool IsFood => Id is "IT-08" or "IT-09" or "IT-10" or "IT-28";
}
