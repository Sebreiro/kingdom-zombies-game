namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>One thing a gatherer can find: the item, the smallest and largest amount, and its weight.</summary>
internal sealed record ForageFind
{
    internal ForageFind(string itemId, int minimum, int maximum, int weight)
    {
        ItemId = itemId;
        Minimum = minimum;
        Maximum = maximum;
        Weight = weight;
    }

    internal string ItemId { get; }
    internal int Minimum { get; }
    internal int Maximum { get; }
    internal int Weight { get; }
}
