using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Places the sun and the moon, blends the authored light and moves the backdrop, all as pure functions of the clock
/// of the host and of the camera. The same time always gives the same look, so nothing replays after a restore, a jump
/// or a late arrival (UA-8).
/// </summary>
internal static class SkyCycle
{
    internal const string Sun = "sun";
    internal const string Moon = "moon";
    internal const string Clouds = "clouds";

    internal static SkyLayer Hills { get; } = new() { Id = "hills", Factor = 0.12, Period = 2688, Scale = 3 };
    internal static SkyLayer Middle { get; } = new() { Id = "middle-forest", Factor = 0.35, Period = 450, Scale = 1.5 };
    internal static SkyLayer Near { get; } = new() { Id = "near-forest", Factor = 0.7, Period = 1120, Scale = 2 };

    /// <summary>
    /// Gets the layers from the back to the front. The clouds are nearer than the sun and the moon, so they pass in
    /// front of both.
    /// </summary>
    internal static ImmutableArray<string> Order { get; } = [Sun, Moon, Clouds, Hills.Id, Middle.Id, Near.Id];

    /// <summary>
    /// Gets the look at a time. The sun crosses the width in the daylight and the moon in the night, each from the left
    /// to the right edge, over the published length of the phase. Without a phase, or with an empty one, the day look
    /// shows.
    /// </summary>
    internal static SkyLook At(bool night, long started, long? ends, long elapsed, double width,
            ImmutableArray<SkyKey> keys)
    {
        double? passed = ends is { } end && end > started
                ? Math.Clamp(value: (elapsed - started) / (double)(end - started), min: 0, max: 1) : null;
        bool moon = night && passed.HasValue;
        double progress = passed ?? DayLookProgress;
        ((double, double, double) sky, (double, double, double) tint) = Light(place: moon
                ? DaylightShare + (progress * (1 - DaylightShare)) : progress * DaylightShare, keys: keys);
        return new SkyLook
        {
            Body = moon ? Moon : Sun,
            X = width * progress,
            Y = Horizon - (Rise * Math.Sin(a: Math.PI * progress)),
            Sky = sky,
            Tint = tint,
        };
    }

    /// <summary>
    /// Reads the light keys of the parsed <c>content/world/map.json</c>. They go from 0 to 1 and never back.
    /// </summary>
    internal static ImmutableArray<SkyKey> Keys(JsonElement map)
    {
        ImmutableArray<SkyKey> keys = [.. map.GetProperty(propertyName: "lighting").EnumerateArray()
                .Select(selector: key => new SkyKey
                {
                    Time = key.GetProperty(propertyName: "time").GetDouble(),
                    Sky = Colour(value: key.GetProperty(propertyName: "sky")),
                    Tint = Colour(value: key.GetProperty(propertyName: "tint")),
                })];
        bool rising = keys.Zip(second: keys.Skip(count: 1), resultSelector: (left, right) => right.Time > left.Time)
                .All(predicate: later => later);
        return keys is [{ Time: 0 }, .., { Time: 1 }] && rising ? keys
                : throw new InvalidDataException(message: "lighting");
    }

    /// <summary>
    /// Gets the left edges of the copies of one repeated row for a camera place in units. The copies cover the width
    /// with at least one period to spare on both sides. Their number depends on the width only.
    /// </summary>
    internal static ImmutableArray<double> Repeat(double camera, double factor, double period, double width)
    {
        double shift = -camera * PixelsPerUnit * factor;
        double first = shift - (Math.Floor(d: shift / period) * period) - (2 * period);
        int copies = (int)Math.Ceiling(a: width / period) + 3;
        return [.. Enumerable.Range(start: 0, count: copies).Select(selector: index => first + (index * period))];
    }

    /// <summary>
    /// Whether the light of the day falls on a direct child of the world. The names of the players, the marker of the
    /// target, the flight preview of the bow and the acid stay readable at night.
    /// </summary>
    internal static bool Tinted(string node)
    {
        return node is not ("Player" or "NearbySelection" or "ArrowPreview" or "CampaignEffects")
                && !node.StartsWith(value: "Actor_", comparisonType: StringComparison.Ordinal);
    }

    /// <summary>The part of the cycle that the daylight takes; the night takes the rest.</summary>
    private const double DaylightShare = 2.0 / 3;

    /// <summary>The way of the sun in the day look: the place of the authored key <c>day</c>.</summary>
    private const double DayLookProgress = 3.0 / 8;

    /// <summary>The screen row in which a body rises and sets, always as far above the ground line.</summary>
    private const double Horizon = WorldCamera.GroundScreenPixels - 100;

    /// <summary>How far a body stands above that row at its highest place.</summary>
    private const double Rise = 240;

    private static double PixelsPerUnit => FoundationSpectator.PixelsPerUnit * WorldCamera.Zoom;

    /// <summary>Blends the two nearest keys in a straight line.</summary>
    private static ((double r, double g, double b) sky, (double r, double g, double b) tint) Light(double place,
            ImmutableArray<SkyKey> keys)
    {
        int next = 1;
        while (next < keys.Length - 1 && keys[index: next].Time < place)
        {
            next++;
        }

        SkyKey left = keys[index: next - 1];
        SkyKey right = keys[index: next];
        double share = (place - left.Time) / (right.Time - left.Time);
        return (Blend(left: left.Sky, right: right.Sky, share: share),
                Blend(left: left.Tint, right: right.Tint, share: share));
    }

    private static (double r, double g, double b) Blend((double r, double g, double b) left,
            (double r, double g, double b) right, double share)
    {
        return (double.Lerp(value1: left.r, value2: right.r, amount: share),
                double.Lerp(value1: left.g, value2: right.g, amount: share),
                double.Lerp(value1: left.b, value2: right.b, amount: share));
    }

    private static (double r, double g, double b) Colour(JsonElement value)
    {
        return (value[index: 0].GetDouble(), value[index: 1].GetDouble(), value[index: 2].GetDouble());
    }
}
