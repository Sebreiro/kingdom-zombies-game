using System.Collections.Immutable;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// One world's projection for the camp world presenter (FoundationCampWorld): its origin, ground and elapsed time, at
/// 16 px per unit.
/// </summary>
internal sealed record CampWorldScene
{
    internal const float Ground = WorldCamera.GroundWorldPixels;

    internal CampWorldScene(decimal origin, decimal ground, long elapsed)
    {
        Origin = origin;
        GroundY = ground;
        Elapsed = elapsed;
    }

    internal decimal Origin { get; }
    internal decimal GroundY { get; }
    internal long Elapsed { get; }

    /// <summary>Gets the Works rows of the world: which building works now.</summary>
    internal ImmutableArray<CampWorksRow> Works { get; init; } = [];

    internal float Local(decimal x)
    {
        return (float)((x - Origin) * FoundationSpectator.PixelsPerUnit / 1000);
    }

    internal float Height(decimal y)
    {
        return Ground - (float)((y - GroundY) * FoundationSpectator.PixelsPerUnit / 1000);
    }
}
