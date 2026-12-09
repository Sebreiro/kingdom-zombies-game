using System.Collections.Immutable;

namespace KingdomZombies.Core.Content;

internal sealed record StartSettings
{
    internal StartSettings(int survivorCount, int playerLimit, string role, ImmutableArray<string> outfit,
            ImmutableArray<StartingStack> stash, decimal respawnDelay = 1000)
    {
        SurvivorCount = survivorCount;
        PlayerLimit = playerLimit;
        Role = role;
        Outfit = outfit;
        Stash = stash;
        RespawnDelay = respawnDelay;
    }

    internal int SurvivorCount { get; }
    internal int PlayerLimit { get; }
    internal string Role { get; }
    internal ImmutableArray<string> Outfit { get; }
    internal ImmutableArray<StartingStack> Stash { get; }
    internal decimal RespawnDelay { get; }
}
