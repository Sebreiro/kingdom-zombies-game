using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Fight;

/// <summary>One ellipse to draw, in pixels of the world layer.</summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct FightMark
{
    internal required double X { get; init; }
    internal required double Y { get; init; }

    /// <summary>Gets half of the ellipse along its direction, and half of it across.</summary>
    internal required double Along { get; init; }
    internal required double Across { get; init; }

    /// <summary>Gets the direction as a vector of length 1.</summary>
    internal (double x, double y) Way { get; init; }

    internal required FightColour Colour { get; init; }
    internal required double Alpha { get; init; }

    /// <summary>Gets whether the edge is soft, as of a cloud, and not sharp, as of a drop.</summary>
    internal bool Soft { get; init; }
}
