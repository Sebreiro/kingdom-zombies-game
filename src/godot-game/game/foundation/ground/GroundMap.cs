using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Ground;

/// <summary>
/// The ground of the whole map: which kind lies where, and the pictures that show it. It is only what a computer draws
/// and plays; no rule, save or message knows it. <see cref="GroundReader"/> makes it.
/// </summary>
internal sealed record GroundMap
{
    /// <summary>Gets the resource path of the sheet with every picture.</summary>
    internal required string Atlas { get; init; }

    /// <summary>Gets the colour of the earth below the pictures, like <c>#211a17</c>.</summary>
    internal required string Deep { get; init; }

    /// <summary>Gets the stretches from the left edge of the map to the right edge, without a gap.</summary>
    internal required ImmutableArray<GroundStretch> Stretches { get; init; }

    /// <summary>Gets the pictures in the order in which they are drawn.</summary>
    internal required ImmutableArray<GroundPiece> Pieces { get; init; }

    /// <summary>Gets the pictures beyond both edges of the map. A wide view shows those on the right.</summary>
    internal required ImmutableArray<GroundPiece> Margins { get; init; }

    /// <summary>
    /// Gets the stretch under a place in subunits from the middle of the map, which is <c>X - OriginX</c> of the public
    /// world. A border belongs to the stretch on its right, and a place beyond an edge to the nearest stretch.
    /// </summary>
    internal GroundStretch At(double x)
    {
        for (int index = Stretches.Length - 1; index > 0; index--)
        {
            if (x >= Stretches[index: index].From * SubunitsPerUnit)
            {
                return Stretches[index: index];
            }
        }

        return Stretches[index: 0];
    }

    /// <summary>Gets the surface name of a step at a place, see <see cref="At"/>.</summary>
    internal string StepAt(double x)
    {
        return At(x: x).Kind.Step;
    }

    private const double SubunitsPerUnit = 1000;
}
