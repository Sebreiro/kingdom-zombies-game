using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Camp;

internal sealed record CampInterval
{
    internal CampInterval(long previous, long now, RunDefinitions definitions)
    {
        Previous = previous;
        Now = now;
        Definitions = definitions;
    }

    internal long Previous { get; }
    internal long Now { get; }
    internal RunDefinitions Definitions { get; }
}
