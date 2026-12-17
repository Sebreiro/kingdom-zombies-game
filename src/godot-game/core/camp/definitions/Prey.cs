namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>One prey species with its health, flee speed and meat yield.</summary>
internal sealed record Prey
{
    internal Prey(string id, decimal health, decimal fleeSpeedUnitsPerSecond, int meat)
    {
        Id = id;
        Health = health;
        FleeSpeedUnitsPerSecond = fleeSpeedUnitsPerSecond;
        Meat = meat;
    }

    internal string Id { get; }
    internal decimal Health { get; }
    internal decimal FleeSpeedUnitsPerSecond { get; }
    internal int Meat { get; }
}
