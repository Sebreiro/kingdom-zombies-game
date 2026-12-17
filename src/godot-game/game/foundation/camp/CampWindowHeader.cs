using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the measured header positions in window-local pixels.</summary>
internal sealed record CampWindowHeader
{
    internal CampWindowHeader(float closeLeft, float stripLeft, ImmutableArray<float> tabLefts)
    {
        CloseLeft = closeLeft;
        StripLeft = stripLeft;
        TabLefts = tabLefts;
    }

    internal float CloseLeft { get; init; }
    internal float StripLeft { get; init; }
    internal ImmutableArray<float> TabLefts { get; init; }
}
