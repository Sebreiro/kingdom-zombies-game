using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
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
    internal const double SplashMilliseconds = 240;
    internal const double BurstMilliseconds = 600;

    /// <summary>How long a stain fades at the end of its lifetime.</summary>
    internal const double FadeMilliseconds = 3000;

    /// <summary>How opaque a burst is when it starts.</summary>
    internal const double BurstAlpha = 0.8;

    /// <summary>How opaque a stain is until it fades.</summary>
    internal const double StainAlpha = 0.5;

    /// <summary>
    /// Gets the lifetime of a stain in milliseconds and its radius in units from the packaged table of the zombies.
    /// </summary>
    internal static (double lifetime, double radius) Stain(JsonElement zombies)
    {
        JsonElement bloater = zombies.GetProperty(propertyName: "bloater");
        return (Positive(section: bloater, field: "lifetimeSeconds") * 1000,
                Positive(section: bloater, field: "radiusUnits"));
    }

    /// <summary>Gets what can have a picture in the drawn state. A row with a broken number is left out.</summary>
    internal static ImmutableArray<EffectSource> Read(CampaignViewFrame frame)
    {
        if (frame.Equipment is not { } drawn)
        {
            return [];
        }

        IEnumerable<EffectSource> spits = drawn.Arrows.Where(predicate: arrow => arrow.Type is "Spit")
                .Select(selector: Spit);
        IEnumerable<EffectSource> splashes = drawn.Impacts.Where(predicate: impact => impact.Type is "Spit")
                .Select(selector: Splash);
        IEnumerable<EffectSource> acid = drawn.Corpses.Where(predicate: body => body.Archetype is "bloater")
                .SelectMany(selector: body => Acid(body: body, ground: drawn.Ground));
        return [.. spits.Concat(second: splashes).Concat(second: acid).Where(predicate: Finite)];
    }

    /// <summary>Gets the pictures of the sources at a run time, in the order of kind and ID.</summary>
    internal static ImmutableArray<EffectPicture> Show(ImmutableArray<EffectSource> sources, long elapsed,
            (double lifetime, double radius) stain)
    {
        return [.. sources.Select(selector: source => Draw(source: source, elapsed: elapsed, stain: stain))
                .OfType<EffectPicture>().OrderBy(keySelector: picture => picture.Kind)
                .ThenBy(keySelector: picture => picture.Id, comparer: StringComparer.Ordinal)];
    }

    private static double Positive(JsonElement section, string field)
    {
        double value = section.GetProperty(propertyName: field).GetDouble();
        return double.IsFinite(d: value) && value > 0 ? value
                : throw new InvalidDataException(message: "bloater." + field + " must be above 0");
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

    private static EffectSource Splash(EquipmentProjectionImpact impact)
    {
        return new EffectSource
        {
            Kind = EffectKind.Splash,
            Id = Number(id: impact.Id),
            X = impact.At.x,
            Y = impact.At.y,
            At = impact.Time,
        };
    }

    /// <summary>A bloater bursts where it died, and its acid lies on the ground there.</summary>
    private static IEnumerable<EffectSource> Acid(EquipmentProjectionSubject body, long ground)
    {
        var burst = new EffectSource
        {
            Kind = EffectKind.Burst,
            Id = body.Id,
            X = body.At.x,
            Y = ground,
            At = body.DiedAt ?? double.NaN,
        };
        return [burst, burst with { Kind = EffectKind.Stain }];
    }

    /// <summary>Gets the picture of a source at its age, or null before its start and after its end.</summary>
    private static EffectPicture? Draw(EffectSource source, long elapsed, (double lifetime, double radius) stain)
    {
        double length = source.Kind switch
        {
            EffectKind.Splash => SplashMilliseconds,
            EffectKind.Burst => BurstMilliseconds,
            EffectKind.Stain => stain.lifetime,
            _ => double.PositiveInfinity,
        };
        double age = elapsed - source.At;
        if (age < 0 || age >= length)
        {
            return null;
        }

        var picture = new EffectPicture
        {
            Kind = source.Kind,
            Id = source.Id,
            X = source.X,
            Y = source.Y,
            Frame = (int)(age * SeriesPictures / length),
            Progress = age / length,
        };
        return source.Kind switch
        {
            EffectKind.Spit => picture with
            {
                Rotation = Math.Atan2(y: -source.VelocityY, x: source.VelocityX),
                Frame = (int)(elapsed / SpitPictureMilliseconds % SeriesPictures),
            },
            EffectKind.Burst => picture with
            {
                Alpha = BurstAlpha * (1 - picture.Progress),
                Radius = stain.radius * FoundationSpectator.PixelsPerUnit,
            },
            EffectKind.Stain => picture with
            {
                Alpha = StainAlpha * Math.Min(val1: 1, val2: (length - age) / FadeMilliseconds),
                Frame = 0,
                Radius = stain.radius * FoundationSpectator.PixelsPerUnit,
            },
            _ => picture,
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
