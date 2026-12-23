using System;
using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Chooses the look of a portal from its public row and the time of the same world. The look depends on nothing else,
/// so a repeated state starts nothing again, and a player who joins late sees what everybody sees.
/// Only two clips exist here. The pack has more, but they would announce defenders or a retaliation.
/// </summary>
internal static class PortalStage
{
    /// <summary>How long the loop of a living portal takes.</summary>
    internal const long LoopMilliseconds = 2000;

    /// <summary>How long a destroyed portal breaks down until it is a ruin.</summary>
    internal const long DestructionMilliseconds = 7571;

    /// <summary>How many pieces of debris a badly damaged portal has.</summary>
    internal const int MostDebris = 13;

    /// <summary>Gets the names of the clips that may be drawn.</summary>
    internal static ImmutableArray<string> Clips { get; } = [Idle, Destruction];

    /// <summary>
    /// Gets the authored back and front of a living portal: the picture, its upper left corner in authored pixels from
    /// the foot, and its layer. The camp layer draws them from the map, and a flash lies over them.
    /// </summary>
    internal static ImmutableArray<(string part, int x, int y, int z)> Rocks { get; } =
            [("portal-back", -22, -70, 1), ("portal-front", -24, -70, 5)];

    /// <summary>
    /// Gets the look, or null for a maximum of 0 or below. <paramref name="elapsed"/> is the time of the public world,
    /// not the one of the drawn characters. A time of destruction wins over every health. A product with a share below
    /// 1 cannot overflow, whatever a host sends.
    /// </summary>
    internal static PortalLook? Of(decimal health, decimal maximum, long? destroyedAt, long elapsed)
    {
        if (maximum <= 0)
        {
            return null;
        }

        if (destroyedAt is { } since)
        {
            long age = Math.Max(val1: 0, val2: elapsed - since);
            return age < DestructionMilliseconds
                    ? new PortalLook { Stage = "Destroying", Clip = Destruction, Seconds = age / 1000.0 }
                    : new PortalLook { Stage = "Ruin" };
        }

        var living = new PortalLook
        {
            Stage = "Intact",
            Clip = Idle,
            Seconds = Math.Max(val1: 0, val2: elapsed) % LoopMilliseconds / 1000.0,
        };
        return health <= maximum * BadlyDamagedShare
                ? living with { Stage = "BadlyDamaged", Debris = MostDebris, Brightness = 0.5 }
                : health <= maximum * DamagedShare
                        ? living with { Stage = "Damaged", Debris = 6, Brightness = 0.75 } : living;
    }

    /// <summary>
    /// Gets how bright the loop is drawn. A badly damaged portal is darker in the first 100 ms of every 600 ms. A dark
    /// phase whose period began less than a second after the last flash is left out, so flash and flicker together
    /// never change more than three times in a second.
    /// </summary>
    internal static double Brightness(PortalLook look, long elapsed, long? lastFlash)
    {
        long since = Math.Max(val1: 0, val2: elapsed) % FlickerMilliseconds;
        bool dark = look.Stage is "BadlyDamaged" && since < DarkMilliseconds
                && (lastFlash is not { } flash || elapsed - since - flash >= FlashRestMilliseconds);
        return dark ? DarkBrightness : look.Brightness;
    }

    /// <summary>Gets the picture that shows: the last one whose time has come.</summary>
    internal static int Picture(ImmutableArray<double> times, double seconds)
    {
        int picture = 0;
        while (picture + 1 < times.Length && times[index: picture + 1] <= seconds + 0.000001)
        {
            picture++;
        }

        return picture;
    }

    /// <summary>
    /// Gets how far all pictures of a clip move, so that the last one stands on the ground. The packed places count
    /// from a point below the ground. The last picture of the destruction is the ruin and also moves to the middle of
    /// the portal, because the clip is as wide as its beam. A loop keeps its place beside the middle.
    /// </summary>
    internal static (double x, double y) Foot((double x, double y) last, (double width, double height) size, bool loop)
    {
        return (loop ? 0 : -last.x - (size.width / 2), -last.y - size.height);
    }

    /// <summary>Gets a public number as an exact one. A number that is far too large must not stop a frame.</summary>
    internal static decimal Amount(double value)
    {
        return (decimal)Math.Clamp(value: value, min: 0, max: 1e15);
    }

    private const string Idle = "portal_idle";
    private const string Destruction = "portal_permanent_destroy";
    private const decimal DamagedShare = 0.75m;
    private const decimal BadlyDamagedShare = 0.40m;
    private const long FlickerMilliseconds = 600;
    private const long DarkMilliseconds = 100;
    private const long FlashRestMilliseconds = 1000;
    private const double DarkBrightness = 0.35;
}
