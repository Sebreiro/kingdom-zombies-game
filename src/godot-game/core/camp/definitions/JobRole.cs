using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>One assignable role with its price, required items and work kinds.</summary>
internal sealed record JobRole
{
    internal JobRole(string id, int price, ImmutableArray<string> requiredItems, ImmutableArray<string> work)
    {
        Id = id;
        Price = price;
        RequiredItems = requiredItems;
        Work = work;
    }

    internal string Id { get; }
    internal int Price { get; }
    internal ImmutableArray<string> RequiredItems { get; }
    internal ImmutableArray<string> Work { get; }
}
