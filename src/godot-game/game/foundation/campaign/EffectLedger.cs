using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Lists the effect pictures of one drawn state at its time. The list depends on nothing else, so a repeated state
/// starts no effect again, and a player who joins late sees what everybody sees.
/// </summary>
internal static class EffectLedger
{
    /// <summary>How many pictures a series has, for the spit and for the splash.</summary>
    internal const int SeriesPictures = 8;

    /// <summary>How long one picture of a flying spit stays. The whole series takes one second.</summary>
    internal const long SpitPictureMilliseconds = 125;

    /// <summary>Gets what can have a picture in the drawn state. A row with a broken number is left out.</summary>
    internal static ImmutableArray<EffectSource> Read(CampaignViewFrame frame)
    {
        if (frame.Equipment is not { } drawn)
        {
            return [];
        }

        IEnumerable<EffectSource> spits = drawn.Arrows.Where(predicate: arrow => arrow.Type is "Spit")
                .Select(selector: Spit);
        return [.. spits.Where(predicate: Finite)];
    }

    /// <summary>Gets the pictures of the sources at a run time, in the order of kind and ID.</summary>
    internal static ImmutableArray<EffectPicture> Show(ImmutableArray<EffectSource> sources, long elapsed)
    {
        return [.. sources.Select(selector: source => Flying(source: source, elapsed: elapsed))
                .OrderBy(keySelector: picture => picture.Kind)
                .ThenBy(keySelector: picture => picture.Id, comparer: StringComparer.Ordinal)];
    }

    private static EffectSource Spit(EquipmentProjectionArrow spit)
    {
        return new EffectSource
        {
            Kind = EffectKind.Spit,
            Id = Number(id: spit.Id),
            X = spit.At.x,
            Y = spit.At.y,
            VelocityX = spit.Velocity.x,
            VelocityY = spit.Velocity.y,
        };
    }

    private static EffectPicture Flying(EffectSource source, long elapsed)
    {
        return new EffectPicture
        {
            Kind = source.Kind,
            Id = source.Id,
            X = source.X,
            Y = source.Y,
            Rotation = Math.Atan2(y: -source.VelocityY, x: source.VelocityX),
            Frame = (int)(elapsed / SpitPictureMilliseconds % SeriesPictures),
        };
    }

    private static string Number(long id)
    {
        return id.ToString(provider: CultureInfo.InvariantCulture);
    }

    private static bool Finite(EffectSource source)
    {
        return double.IsFinite(d: source.X) && double.IsFinite(d: source.Y) && double.IsFinite(d: source.VelocityX)
                && double.IsFinite(d: source.VelocityY) && double.IsFinite(d: source.At);
    }
}
