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

    /// <summary>How many stones lie at the foot of a badly damaged portal, and beside its ruin for ever.</summary>
    internal const int MostDebris = 13;

    /// <summary>
    /// The empty rows at the bottom of every packed picture of a portal, in authored pixels. The destruction and the
    /// ruin go down by them, so that what they show stands on the ground. The authored rocks have as many.
    /// </summary>
    internal const int PictureMargin = 2;

    /// <summary>
    /// The layer of the ruin and of the stones beside it: over the ground, and behind every animal, carcass pile and
    /// plant, which a player can still use there. Of two pictures on one layer the later node is in front, so a ruin
    /// on the layer of an animal would cover it.
    /// </summary>
    internal const int RuinLayer = 0;

    /// <summary>Gets the names of the clips that may be drawn.</summary>
    internal static ImmutableArray<string> Clips { get; } = [Idle, Destruction];

    /// <summary>
    /// Gets the authored back and front of a living portal: the picture, its upper left corner in authored pixels from
    /// the foot, and its layer. The camp layer draws them from the map, and a flash lies over them. After the
    /// destruction the campaign view draws them here while they fade.
    /// </summary>
    internal static ImmutableArray<(string part, int x, int y, int z)> Rocks { get; } =
            [("portal-back", -22, -70, 1), ("portal-front", -24, -70, 5)];

    /// <summary>
    /// Gets the layer of the stones. At a portal that stands or breaks down they lie over its loop or its clip and
    /// still behind its front. At a ruin they lie with it behind everything else on the ground.
    /// </summary>
    internal static int StoneLayer(PortalLook look)
    {
        return look.Stage is "Ruin" ? RuinLayer : ClipLayer;
    }

    /// <summary>Gets the layer of the moving picture: a loop lies behind the stones, a clip on their layer.</summary>
    internal static int MovingLayer(PortalLook look)
    {
        return look.Stage is "Destroying" ? ClipLayer : LoopLayer;
    }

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
            var stones = new PortalLook { Stage = "Ruin", Debris = MostDebris };
            return age >= DestructionMilliseconds ? stones : stones with
            {
                Stage = "Destroying",
                Clip = Destruction,
                Seconds = age / 1000.0,
                Rocks = Math.Max(val1: 0, val2: 1 - (age / (double)FadeMilliseconds)),
            };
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
                        ? living with { Stage = "Damaged", Debris = FirstDebris, Brightness = 0.75 } : living;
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
    /// Gets the upper left corner of a stone of the debris from the foot, in authored pixels. The first six lie over
    /// the whole foot and the other seven between and beside them. Every second one lies one pixel deeper in the
    /// ground.
    /// </summary>
    internal static (double x, double y) Stone(int index, (double width, double height) size)
    {
        int middle = index < FirstDebris ? -20 + (8 * index) : -24 + (8 * (index - FirstDebris));
        return (middle - (size.width / 2), PictureMargin - size.height + (index % 2));
    }

    /// <summary>
    /// Gets how far all pictures of a clip move. The packed places count from a point below the ground. The last
    /// picture of the destruction is the ruin: it stands on the ground in the middle of the portal, because the clip is
    /// as wide as its beam. A loop keeps its place beside the middle and ends where the authored rocks around it end.
    /// </summary>
    internal static (double x, double y) Foot((double x, double y) last, (double width, double height) size, bool loop)
    {
        return (loop ? 0 : -last.x - (size.width / 2), (loop ? Rocks[index: 0].y + RockHeight : PictureMargin) - last.y
                - size.height);
    }

    /// <summary>Gets a public number as an exact one. A number that is far too large must not stop a frame.</summary>
    internal static decimal Amount(double value)
    {
        return (decimal)Math.Clamp(value: value, min: 0, max: 1e15);
    }

    private const string Idle = "portal_idle";
    private const string Destruction = "portal_permanent_destroy";
    /// <summary>The height of both pictures of the rocks in authored pixels.</summary>
    private const int RockHeight = 70;

    /// <summary>The loop lies between the authored back and front and behind every character.</summary>
    private const int LoopLayer = 2;
    private const int ClipLayer = 3;

    /// <summary>How long the standing rocks fade after the destruction.</summary>
    private const long FadeMilliseconds = 1000;

    /// <summary>How many stones a damaged portal has.</summary>
    private const int FirstDebris = 6;
    private const decimal DamagedShare = 0.75m;
    private const decimal BadlyDamagedShare = 0.40m;
    private const long FlickerMilliseconds = 600;
    private const long DarkMilliseconds = 100;
    private const long FlashRestMilliseconds = 1000;
    private const double DarkBrightness = 0.35;
}
