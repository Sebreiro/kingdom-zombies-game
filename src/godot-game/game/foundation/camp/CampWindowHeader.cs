using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the measured header positions in screen pixels.</summary>
internal sealed record CampWindowHeader
{
    internal CampWindowHeader(float closeLeft, ImmutableArray<float> tabLefts)
    {
        CloseLeft = closeLeft;
        TabLefts = tabLefts;
    }

    internal float CloseLeft { get; init; }
    internal ImmutableArray<float> TabLefts { get; init; }
}
