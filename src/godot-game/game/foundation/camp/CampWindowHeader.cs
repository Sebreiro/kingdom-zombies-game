using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds the measured header positions in screen pixels. A tab width below the measured one means that the tab is cut.
/// </summary>
internal sealed record CampWindowHeader
{
    internal CampWindowHeader(float closeLeft, ImmutableArray<float> tabLefts, ImmutableArray<float> tabWidths)
    {
        CloseLeft = closeLeft;
        TabLefts = tabLefts;
        TabWidths = tabWidths;
    }

    internal float CloseLeft { get; init; }
    internal ImmutableArray<float> TabLefts { get; init; }
    internal ImmutableArray<float> TabWidths { get; init; }
}
