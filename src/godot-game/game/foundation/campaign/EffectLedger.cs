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
/// The packed pictures name a limit for each effect. It holds for splash, burst and stain, which are only decoration.
/// A flying spit has no limit: a hidden one would still hurt, and arrows with the same number are all drawn too.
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

    /// <summary>How opaque a burst is until its last third, in which it fades.</summary>
    internal const double BurstAlpha = 0.8;

    /// <summary>How many splashes fly out of a dead bloater.</summary>
    internal const int BurstPieces = 6;

    /// <summary>The width and the height of one picture of a splash, in pixels of the world.</summary>
    internal const int SplashSize = 20;

    /// <summary>The height of a stain in pixels of the world.</summary>
    internal const double StainHeight = 12;

    /// <summary>
    /// How far the middle of a stain is above the ground in pixels of the world. The lowest fifth of its picture is
    /// empty, so its visible part ends exactly on the ground.
    /// </summary>
    internal const double StainRise = StainHeight * 0.3;

    /// <summary>How opaque a stain is until it fades.</summary>
    internal const double StainAlpha = 0.5;

    /// <summary>
    /// The layer of a stain. It lies over the ground, the walls and the trees of the clearings, which are the layers
    /// behind everybody. A ruin and its stones share the layer and may lie over or under a stain. Everything else on
    /// the ground is in front of it: stumps, animals, carcass piles, plants and living portals.
    /// </summary>
    internal const int StainLayer = 0;

    /// <summary>How many splashes, bursts or stains show, each kind for itself.</summary>
    internal const int MostOfAKind = 4;

    /// <summary>How many splashes, bursts and stains show together.</summary>
    internal const int MostTogether = 24;

    /// <summary>
    /// Gets the lifetime of a stain in milliseconds and its radius in units from the packaged table of the zombies.
    /// </summary>
    internal static (double lifetime, double radius) Stain(JsonElement zombies)
    {
        JsonElement bloater = zombies.GetProperty(propertyName: "bloater");
        return (Positive(section: bloater, field: "lifetimeSeconds") * 1000,
                Positive(section: bloater, field: "radiusUnits"));
    }

    /// <summary>
    /// Gets how far the middle of a piece of a burst is from the feet of the body, to the right and up, in pixels of
    /// the world. The pieces leave the middle of the body in a half circle, the first to the right and the last to the
    /// left, so no picture reaches below the ground.
    /// </summary>
    internal static (double x, double y) Piece(int index, double progress, double radius)
    {
        double angle = Math.PI * index / (BurstPieces - 1);
        double way = radius * progress;
        return (Math.Cos(d: angle) * way, Math.Max(val1: SplashSize / 2.0, val2: BodyMiddle + (Math.Sin(a: angle)
                * way)));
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

    /// <summary>
    /// Gets the pictures of the sources at a run time, in the order of kind and ID. The decoration nearest to the
    /// camera stays when there is too much of it.
    /// </summary>
    internal static ImmutableArray<EffectPicture> Show(ImmutableArray<EffectSource> sources, long elapsed,
            double cameraX, (double lifetime, double radius) stain)
    {
        EffectSource[] live = [.. sources.Where(predicate: source => Lives(age: elapsed - source.At,
                length: Length(kind: source.Kind, lifetime: stain.lifetime)))];
        IEnumerable<EffectSource> spits = live.Where(predicate: source => source.Kind is EffectKind.Spit);
        IEnumerable<EffectSource> decoration = live.Where(predicate: source => source.Kind is not EffectKind.Spit);
        return [.. spits.Concat(second: Nearest(decoration: decoration, cameraX: cameraX))
                .OrderBy(keySelector: source => source.Kind)
                .ThenBy(keySelector: source => source.Id, comparer: StringComparer.Ordinal)
                .Select(selector: source => Draw(source: source, elapsed: elapsed, stain: stain))];
    }

    /// <summary>The height of the middle of a standing bloater in pixels of the world.</summary>
    private const double BodyMiddle = 20;

    /// <summary>
    /// Keeps the decoration within its limits. Of two at the same distance the younger one stays, and of two that
    /// also started together the one with the smaller ID.
    /// </summary>
    private static List<EffectSource> Nearest(IEnumerable<EffectSource> decoration, double cameraX)
    {
        var kept = new List<EffectSource>();
        foreach (EffectSource source in decoration
                .OrderBy(keySelector: source => Math.Abs(value: source.X - cameraX))
                .ThenByDescending(keySelector: source => source.At)
                .ThenBy(keySelector: source => source.Id, comparer: StringComparer.Ordinal))
        {
            if (kept.Count < MostTogether && kept.Count(predicate: item => item.Kind == source.Kind) < MostOfAKind)
            {
                kept.Add(item: source);
            }
        }

        return kept;
    }

    /// <summary>Gets how long a source shows in milliseconds. A spit shows as long as its row exists.</summary>
    private static double Length(EffectKind kind, double lifetime)
    {
        return kind switch
        {
            EffectKind.Splash => SplashMilliseconds,
            EffectKind.Burst => BurstMilliseconds,
            EffectKind.Stain => lifetime,
            _ => double.PositiveInfinity,
        };
    }

    private static bool Lives(double age, double length)
    {
        return age >= 0 && age < length;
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

    /// <summary>Gets the picture of a source that shows at the run time.</summary>
    private static EffectPicture Draw(EffectSource source, long elapsed, (double lifetime, double radius) stain)
    {
        double length = Length(kind: source.Kind, lifetime: stain.lifetime);
        double age = elapsed - source.At;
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
                Alpha = BurstAlpha * Math.Min(val1: 1, val2: 3 * (1 - picture.Progress)),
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
